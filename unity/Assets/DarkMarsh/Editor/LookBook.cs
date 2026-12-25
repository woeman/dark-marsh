using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.SceneManagement;

namespace DarkMarsh.EditorTools
{
    /// <summary>
    /// Captures 12 moments from the Hollow in watch mode and provides the standalone Sprite stage ("Dark Marsh > Sprite stage")
    /// to test every machine and sprite fate without external dependencies and save before/after picture sheets.
    /// </summary>
    [InitializeOnLoad]
    public static partial class LookBook
    {
        const string ActiveKey = "DarkMarsh.LookBook.Active";
        const string QuitKey = "DarkMarsh.LookBook.Quit";
        const string ExitCodeKey = "DarkMarsh.LookBook.ExitCode";
        const string StageKey = "DarkMarsh.SpriteStage.Active";
        const string StageSheetKey = "DarkMarsh.SpriteStage.AutoSheet";
        const int CaptureWidth = 1280, CaptureHeight = 720;

        static LookBook()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Dark Marsh/Look book")]
        public static void Run() => Start(false);

        /// <summary>Entry point for Unity -executeMethod without -batchmode or -nographics.</summary>
        public static void RunFromCommandLine() => Start(true);

        [MenuItem("Dark Marsh/Sprite stage")]
        public static void OpenSpriteStage() => StartStage(false, false);

        /// <summary>Entry point for Unity -executeMethod to open the Sprite stage, save before/after sheets, and exit.</summary>
        public static void RunSpriteStageFromCommandLine() => StartStage(true, true);

        static void Start(bool quitWhenDone)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            HollowSetup.Open();
            SessionState.SetBool(StageKey, false);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(QuitKey, quitWhenDone);
            EditorApplication.isPlaying = true;
        }

        static void StartStage(bool autoSheet, bool quitWhenDone)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(StageKey, true);
            SessionState.SetBool(StageSheetKey, autoSheet);
            SessionState.SetBool(QuitKey, quitWhenDone);
            EditorApplication.isPlaying = true;
        }

        static void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false))
            {
                var host = new GameObject("LookBookRunner");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<LookBookRunner>().Begin(SessionState.GetBool(QuitKey, false));
            }
            else if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(StageKey, false))
            {
                var host = new GameObject("SpriteStageRunner");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<SpriteStageRunner>().Begin(SessionState.GetBool(StageSheetKey, false), SessionState.GetBool(QuitKey, false));
            }
            else if (state == PlayModeStateChange.EnteredEditMode && (SessionState.GetBool(ActiveKey, false) || SessionState.GetBool(StageKey, false)))
            {
                bool quit = SessionState.GetBool(QuitKey, false);
                int code = SessionState.GetInt(ExitCodeKey, 0);
                SessionState.SetBool(ActiveKey, false);
                SessionState.SetBool(StageKey, false);
                SessionState.SetBool(StageSheetKey, false);
                SessionState.SetBool(QuitKey, false);
                SessionState.SetInt(ExitCodeKey, 0);
                if (quit) EditorApplication.Exit(code);
            }
        }

        static string OutputFolder()
        {
            string repo = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
            string folder = Path.Combine(repo, "docs", "notes", "look-book");
            Directory.CreateDirectory(folder);
            return folder;
        }

        /// <summary>Renders a camera directly into a 1280-wide sRGB JPG, independent of Editor Game View size.</summary>
        internal static void CaptureCamera(Camera cam, string filePath, int width = CaptureWidth, int height = CaptureHeight)
        {
            if (cam == null) return;
            var prev = cam.targetTexture;
            var prevActive = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                byte[] jpg = ImageConversion.EncodeToJPG(tex, 88);
                File.WriteAllBytes(filePath, jpg);
            }
            finally
            {
                cam.targetTexture = prev;
                RenderTexture.active = prevActive;
                rt.Release();
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        sealed class LookBookRunner : MonoBehaviour
        {
            struct Moment
            {
                public string File;
                public string Note;
                public Func<Hollow, float, bool> Ready;
                public float FallbackAt;
                public bool Taken;
                public float TakenAt;
            }

            readonly List<string> errors = new List<string>();
            readonly List<string> warnings = new List<string>();
            readonly Queue<(float time, float dt)> window = new Queue<(float, float)>();
            Moment[] moments;
            Hollow hollow;
            bool quitWhenDone, done, sawEscape;
            float elapsed, frameSum, worstSingleMs, slowestSecondMs, slowestSecondAt;
            int frames, warmup = 15;

            public void Begin(bool quit)
            {
                quitWhenDone = quit;
                Application.logMessageReceived += OnLog;
                moments = BuildMoments();
                StartCoroutine(RunLoop());
            }

            void OnDestroy() => Application.logMessageReceived -= OnLog;

            void OnLog(string message, string stack, LogType type)
            {
                if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                    errors.Add($"[{type} @ {elapsed:0.0}s] {message}\n{stack}");
                else if (type == LogType.Warning)
                    warnings.Add($"[Warning @ {elapsed:0.0}s] {message}");
            }

            Moment[] BuildMoments() => new[]
            {
                new Moment { File = "01-setting-out.jpg", Note = "Start in pale darkness", FallbackAt = 3f, Ready = (h, t) => t >= 2.2f },
                new Moment { File = "02-first-crawler.jpg", Note = "First patrolling crawler", FallbackAt = 16f, Ready = (h, t) => NearSmall(h, AutomatonKind.Crawler, 19f) },
                new Moment { File = "03-weeping-statue.jpg", Note = "Weeping statue beside the trail", FallbackAt = 28f, Ready = (h, t) => Vector3.Distance(h.ActiveMotion.Position, h.ActiveStory.Mourner.Position) < 16f },
                new Moment { File = "04-black-fog-edge.jpg", Note = "Wall of black fog", FallbackAt = 40f, Ready = (h, t) => h.ActiveStory.Beat >= Beat.TheEdge },
                new Moment { File = "05-warden-patrol.jpg", Note = "Warden patrolling", FallbackAt = 58f, Ready = (h, t) => NearSmall(h, AutomatonKind.Warden, 22f) },
                new Moment { File = "06-stilt-camp.jpg", Note = "Stilt camp lantern", FallbackAt = 74f, Ready = (h, t) => Vector3.Distance(h.ActiveMotion.Position, MarshMap.Camp) < 22f },
                new Moment { File = "07-giant-rising.jpg", Note = "Giant rising from the marsh floor", FallbackAt = 90f, Ready = (h, t) => h.ActiveStory.Beat >= Beat.TheMarshFloorMoves && h.ActiveStory.Machine.Rise > 0.35f },
                new Moment { File = "08-giant-combat.jpg", Note = "Giant standing and searching", FallbackAt = 108f, Ready = (h, t) => h.ActiveStory.Beat >= Beat.TheMarshFloorMoves && h.ActiveStory.Machine.Rise >= 1f && h.ActiveStory.BeatTime > 12f },
                new Moment { File = "09-sprite-escape.jpg", Note = "Sprite breaking free or machine falling", FallbackAt = 130f, Ready = (h, t) => sawEscape || h.ActiveStory.MachineBroken },
                new Moment { File = "10-king-waking.jpg", Note = "Hill standing up at sunrise", FallbackAt = 150f, Ready = (h, t) => h.ActiveStory.Beat >= Beat.TheHillOpensItsEye && h.ActiveStory.King.Rise > 0.35f },
                new Moment { File = "11-two-giants.jpg", Note = "Two giants at dawn", FallbackAt = 172f, Ready = (h, t) => h.ActiveStory.Beat >= Beat.TwoGiants && h.ActiveStory.BeatTime > 3f },
                new Moment { File = "12-way-out.jpg", Note = "Way out between the two lamps", FallbackAt = 195f, Ready = (h, t) => h.ActiveStory.Beat >= Beat.TheWayOut && h.ActiveStory.BeatTime > 2f }
            };

            static bool NearSmall(Hollow h, AutomatonKind kind, float within)
            {
                Vector3 me = h.ActiveMotion.Position;
                foreach (Automaton a in h.ActiveStory.Automatons)
                    if (a.Kind == kind && !a.Broken && Vector3.Distance(me, a.Position) < within) return true;
                return false;
            }

            void Update()
            {
                if (done || hollow == null) return;
                if (hollow.ActiveStory != null && hollow.ActiveStory.Escapes.Count > 0) sawEscape = true;
                float dt = Time.unscaledDeltaTime;
                elapsed += dt;
                if (warmup > 0) { warmup--; return; }
                frames++;
                frameSum += dt;
                float ms = dt * 1000f;
                if (ms > worstSingleMs) worstSingleMs = ms;
                window.Enqueue((elapsed, dt));
                while (window.Count > 0 && elapsed - window.Peek().time > 1f) window.Dequeue();
                if (elapsed > 2f && window.Count > 0)
                {
                    float sum = 0f;
                    foreach (var sample in window) sum += sample.dt;
                    float avgMs = sum / window.Count * 1000f;
                    if (avgMs > slowestSecondMs) { slowestSecondMs = avgMs; slowestSecondAt = elapsed; }
                }
            }

            IEnumerator RunLoop()
            {
                yield return null;
                yield return null;
                hollow = UnityEngine.Object.FindAnyObjectByType<Hollow>();
                if (hollow == null)
                {
                    errors.Add("[LookBook] Could not find Hollow in active scene.");
                    Finish();
                    yield break;
                }
                hollow.EnterWatchMode();
                string folder = OutputFolder();
                int next = 0;
                float stallGuard = 240f;
                while (next < moments.Length && elapsed < stallGuard)
                {
                    // If watch mode has not reached the next beat by its fallback time, advance the beat so all 12 shots complete.
                    if (elapsed >= moments[next].FallbackAt && !moments[next].Ready(hollow, elapsed))
                    {
                        if (next >= 3 && hollow.ActiveStory.Beat < Beat.TheWayOut) hollow.ActiveStory.Skip();
                    }
                    if (moments[next].Ready(hollow, elapsed) || elapsed >= moments[next].FallbackAt + 2f)
                    {
                        yield return new WaitForEndOfFrame();
                        string path = Path.Combine(folder, moments[next].File);
                        CaptureCamera(hollow.ActiveCamera, path);
                        moments[next].Taken = true;
                        moments[next].TakenAt = elapsed;
                        next++;
                    }
                    yield return null;
                }
                Finish();
            }

            void Finish()
            {
                done = true;
                string folder = OutputFolder();
                var sb = new StringBuilder();
                float avgMs = frames > 0 ? frameSum / frames * 1000f : 0f;
                float avgFps = avgMs > 0.001f ? 1000f / avgMs : 0f;
                float slowFps = slowestSecondMs > 0.001f ? 1000f / slowestSecondMs : 0f;
                int renderers = 0, activeRenderers = 0;
                long triangles = 0;
                foreach (MeshRenderer mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include))
                {
                    renderers++;
                    if (!mr.enabled || !mr.gameObject.activeInHierarchy) continue;
                    activeRenderers++;
                    if (mr.TryGetComponent(out MeshFilter mf) && mf.sharedMesh != null)
                    {
                        Mesh mesh = mf.sharedMesh;
                        for (int s = 0; s < mesh.subMeshCount; s++) triangles += mesh.GetIndexCount(s) / 3;
                    }
                }
                sb.AppendLine("Dark Marsh Look Book Report");
                sb.AppendLine($"Captured: {DateTime.UtcNow:yyyy-MM-dd HH:mm:ss} UTC");
                sb.AppendLine($"Scene: {SceneManager.GetActiveScene().path}");
                sb.AppendLine($"Frames measured: {frames} over {elapsed:0.1}s");
                sb.AppendLine($"Average frame time: {avgMs:0.2} ms ({avgFps:0.1} fps)");
                sb.AppendLine($"Slowest second: {slowestSecondMs:0.2} ms ({slowFps:0.1} fps) at {slowestSecondAt:0.1}s");
                sb.AppendLine($"Worst single frame: {worstSingleMs:0.2} ms");
                sb.AppendLine($"Renderers: {renderers} total, {activeRenderers} active, {triangles:N0} active triangles");
                sb.AppendLine();
                sb.AppendLine("Shots:");
                foreach (Moment m in moments)
                    sb.AppendLine($"  {(m.Taken ? "ok  " : "MISS")} {m.File,-24} @ {m.TakenAt,5:0.1}s  {m.Note}");
                sb.AppendLine();
                sb.AppendLine($"Console errors ({errors.Count}):");
                if (errors.Count == 0) sb.AppendLine("  (none)");
                foreach (string e in errors) sb.AppendLine("  " + e);
                sb.AppendLine();
                sb.AppendLine($"Console warnings ({warnings.Count}):");
                if (warnings.Count == 0) sb.AppendLine("  (none)");
                foreach (string w in warnings) sb.AppendLine("  " + w);
                File.WriteAllText(Path.Combine(folder, "report.txt"), sb.ToString());
                Debug.Log($"LookBook finished: {avgMs:0.1} ms avg ({avgFps:0.1} fps), {errors.Count} errors, {warnings.Count} warnings.");
                SessionState.SetInt(ExitCodeKey, errors.Count > 0 ? 1 : 0);
                EditorApplication.isPlaying = false;
            }
        }

        /// <summary>
        /// Standalone dark mud-and-water inspection stage: keys 1-4 choose machine, 5-7 choose kind, B breaks the cage,
        /// IJKL orbits the camera, and P saves before/after 4x3 picture sheets driven purely by synthetic FreedSprite values.
        /// </summary>
        sealed class SpriteStageRunner : MonoBehaviour
        {
            static readonly string[] MachineNames = { "Crawler", "Warden", "Statue", "Giant" };
            static readonly Vector3 TreeAt = new Vector3(-3.3f, -0.08f, 1.35f);
            static readonly Vector3 StoneAt = new Vector3(3.15f, 0.25f, 1.45f);

            readonly MachineRig[] rigs = new MachineRig[4];
            readonly RigView[] views = new RigView[4];
            readonly Light[] cageLamps = new Light[4];
            readonly Vector3[] cageOffsets = new Vector3[4];
            readonly float[] machineScales = { 1f, 1f, 1f, MachineModel.Size };
            readonly float[] spriteSizes = { 0.72f, 0.86f, 0.92f, 2.25f };
            readonly List<MachineRig.SteamBreath> breaths = new List<MachineRig.SteamBreath>();
            readonly List<FreedSprite> freed = new List<FreedSprite>();

            Transform world;
            Camera cam;
            Atmosphere atmosphere;
            Puffs puffs;
            Ripples ripples;
            Sounds sounds;
            SpriteViews spriteViews;
            FogRing stageRing;

            int machineIndex = 1, kindIndex, spriteSeq = 1;
            bool broken, autoSheet, quitWhenDone, capturingSheet;
            float clock, breakAge, camYaw = 18f, camPitch = 11f, camDist = 7.6f;
            string statusNote = "";
            GUIStyle guiStyle;

            public void Begin(bool captureSheetNow, bool quit)
            {
                autoSheet = captureSheetNow;
                quitWhenDone = quit;
                BuildStage();
                SelectMachine(machineIndex);
                if (autoSheet) StartCoroutine(CaptureSheetsRoutine());
            }

            void BuildStage()
            {
                world = new GameObject("Sprite Stage").transform;
                cam = new GameObject("Stage Camera") { tag = "MainCamera" }.AddComponent<Camera>();
                cam.gameObject.AddComponent<AudioListener>();
                var hd = cam.gameObject.AddComponent<HDAdditionalCameraData>();
                hd.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
                hd.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
                cam.fieldOfView = 46f;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 450f;

                stageRing = new FogRing();
                atmosphere = new Atmosphere(world);
                puffs = new Puffs(160, world);
                ripples = new Ripples(48, world);
                sounds = new Sounds(cam.transform);
                spriteViews = new SpriteViews(world, cam.transform, puffs, ripples);

                BuildMudBankAndProps();
                BuildMachines();
            }

            void BuildMudBankAndProps()
            {
                // Sloped dark mud bank emerging gently from dark reflective marsh water (dry bank <= +0.20m under the machine, water in front).
                var bank = new Shape();
                bank.Surface(28, 28, false, (u, v) =>
                {
                    float x = (u - 0.5f) * 34f, z = (v - 0.5f) * 34f;
                    float bankT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.8f, -2.2f, z));
                    float bankH = Mathf.Lerp(-0.36f, 0.16f, bankT);
                    float hump = Mathf.Exp(-(x * x * 0.045f + (z + 0.8f) * (z + 0.8f) * 0.055f)) * 0.08f;
                    float rough = (Noise.Fbm(x * 0.35f + 4f, z * 0.35f + 7f, 1.5f, 3) - 0.5f) * 0.07f;
                    return new Vector3(x, bankH + hump + rough, z);
                }, Vector3.down * 4f, null, 7f, 7f);
                RigView.Renderer("Mud bank", RigView.ToMesh(bank), Slot.Mud, world);

                // Marsh reeds framing the waterline.
                var reedShape = new Shape();
                var rng = new Rng(613);
                for (int i = 0; i < 24; i++)
                {
                    float a = (i / 24f) * Mathf.PI * 2f;
                    float dist = rng.Range(4.8f, 10.5f);
                    Vector3 p = new Vector3(Mathf.Cos(a) * dist, -0.05f, Mathf.Sin(a) * dist);
                    if (Mathf.Abs(p.x) < 2.2f && p.z > 2.5f) continue;
                    Props.ReedClump(reedShape, new MarshMap.Spot { Position = p, Size = rng.Range(0.75f, 1.25f), Kind = i % 5 == 0 ? 1 : 0 }, rng);
                }
                RigView.Renderer("Stage reeds", RigView.ToMesh(reedShape), Slot.Reed, world);

                // Drowned tree trunk (bark) and carved gothic stone monolith (stone) beside the bank for Spiteful handprints.
                RigView.StaticMerged(Props.Tree(0), world, TreeAt, 32f);
                spriteViews.RegisterSurface(TreeAt + Vector3.up * 1.45f, Vector3.right, 0.68f, true);

                var monolith = new Rig();
                Part stone = monolith.Add("Carved stone", null, Vector3.zero);
                stone[Slot.Stone].Sweep(
                    Curve.Through(8, new Vector3(0f, -0.3f, 0f), new Vector3(0f, 0.9f, 0.04f), new Vector3(0.05f, 2.1f, -0.02f), new Vector3(0.02f, 2.85f, 0f)),
                    Curve.Radii(8, new Vector2(0.58f, 0.42f), new Vector2(0.52f, 0.36f), new Vector2(0.38f, 0.28f), new Vector2(0.14f, 0.12f)),
                    Vector3.right, 12, 0.6f);
                GothicCraft.PointedArch(stone[Slot.Stone], new Vector3(0f, 1.3f, 0f), 0.36f, -0.55f, 0.25f, 0.65f, (_, __) => 0.34f, 0.04f, new Vector2(0.06f, 0.06f), 16, 6);
                RigView.StaticMerged(monolith, world, StoneAt, -28f);
                spriteViews.RegisterSurface(StoneAt + Vector3.up * 1.35f, new Vector3(-0.6f, 0.05f, 0.8f).normalized, 0.45f, false);

                // Soft moonlit rim lantern so wet stone & mud read cleanly without washing out the dark marsh mood.
                Hollow.AddLamp(world, new Vector3(-5.5f, 4.2f, 6.5f), 16f, 26f, new Color(0.58f, 0.72f, 0.92f));
            }

            void BuildMachines()
            {
                var crawler = new AutomatonModel(AutomatonKind.Crawler);
                var warden = new AutomatonModel(AutomatonKind.Warden);
                var statue = new MournerModel();
                var giant = new MachineModel();

                rigs[0] = crawler; cageOffsets[0] = crawler.CageMiddle + Vector3.up * 0.45f;
                rigs[1] = warden; cageOffsets[1] = warden.CageMiddle + Vector3.up * 1.15f;
                rigs[2] = statue; cageOffsets[2] = statue.CageMiddle + Vector3.up * 1.15f;
                rigs[3] = giant; cageOffsets[3] = MachineModel.CageMiddle + Vector3.up * 2.4f;

                float[] lampRanges = { 10f, 13f, 12f, 28f };
                for (int i = 0; i < 4; i++)
                {
                    views[i] = new RigView(rigs[i], world);
                    views[i].Root.localScale = Vector3.one * machineScales[i];
                    views[i].Root.position = new Vector3(0f, 0.18f, -0.35f);
                    cageLamps[i] = Hollow.AddLamp(views[i].Root, cageOffsets[i], 10f * machineScales[i], lampRanges[i], new Color(1f, 0.48f, 0.16f));
                    spriteViews.RegisterMachine(rigs[i], views[i].Root, cageOffsets[i], machineScales[i]);
                }
            }

            void SelectMachine(int idx)
            {
                machineIndex = Mathf.Clamp(idx, 0, 3);
                ResetBreak();
                for (int i = 0; i < 4; i++) views[i].Root.gameObject.SetActive(i == machineIndex);
                camDist = machineIndex == 3 ? 19.5f : machineIndex == 0 ? 6.8f : 7.8f;
            }

            void SelectKind(int idx)
            {
                kindIndex = Mathf.Clamp(idx, 0, 2);
                ResetBreak();
            }

            void ResetBreak()
            {
                broken = false;
                breakAge = 0f;
                freed.Clear();
                spriteViews.Clear();
                for (int i = 0; i < 4; i++)
                {
                    rigs[i].ResetCage();
                    rigs[i].SetLitCandles(-1);
                }
            }

            void TriggerBreak()
            {
                if (broken) { ResetBreak(); return; }
                broken = true;
                breakAge = 0f;
                spriteSeq++;
                // Blank Returning lights candles from 0 one by one; empty cage dims candles until return.
                if (ActiveKind == SoulKind.Blank) rigs[machineIndex].SetLitCandles(0);
            }

            SoulKind ActiveKind => (SoulKind)kindIndex;

            void Update()
            {
                if (capturingSheet) return;
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                ReadKeys(dt);
                StepStage(dt);
            }

            void ReadKeys(float dt)
            {
                Keyboard k = Keyboard.current;
                if (k == null) return;
                if (k.digit1Key.wasPressedThisFrame) SelectMachine(0);
                if (k.digit2Key.wasPressedThisFrame) SelectMachine(1);
                if (k.digit3Key.wasPressedThisFrame) SelectMachine(2);
                if (k.digit4Key.wasPressedThisFrame) SelectMachine(3);
                if (k.digit5Key.wasPressedThisFrame) SelectKind(0);
                if (k.digit6Key.wasPressedThisFrame) SelectKind(1);
                if (k.digit7Key.wasPressedThisFrame) SelectKind(2);
                if (k.bKey.wasPressedThisFrame) TriggerBreak();
                if (k.pKey.wasPressedThisFrame) StartCoroutine(CaptureSheetsRoutine());

                float turn = (k.lKey.isPressed ? 1f : 0f) - (k.jKey.isPressed ? 1f : 0f);
                float tilt = (k.iKey.isPressed ? 1f : 0f) - (k.kKey.isPressed ? 1f : 0f);
                camYaw += turn * 85f * dt;
                camPitch = Mathf.Clamp(camPitch + tilt * 55f * dt, -12f, 48f);
            }

            void StepStage(float dt)
            {
                clock += dt;
                PoseActiveMachine(dt);
                UpdateSyntheticFreed(dt);
                PositionCamera();

                spriteViews.Tick(freed, dt, cam.transform.position);
                // Re-sync machine after SpriteViews may have bent/closed its cage bars or relit candles one by one.
                views[machineIndex].Sync();

                atmosphere.Tick(0.08f, stageRing, 0f, cam.transform.position);
                puffs.Tick(dt, cam.transform.rotation, atmosphere.Now.Steam);
                ripples.Tick(dt, atmosphere.Now.Steam);
                sounds.Tick(dt, 14f, 0f, 0.08f, 0f, 0f, spriteViews.QuietFactor);
            }

            void PoseActiveMachine(float dt)
            {
                float b = broken ? Mathf.Clamp01(breakAge * 1.8f) : 0f;
                switch (machineIndex)
                {
                    case 0: ((AutomatonModel)rigs[0]).Apply(new AutomatonModel.Pose { Time = clock, Folded = 0f, Broken = b, Empty = broken }); break;
                    case 1: ((AutomatonModel)rigs[1]).Apply(new AutomatonModel.Pose { Time = clock, Broken = b, Empty = broken }); break;
                    case 2: ((MournerModel)rigs[2]).Apply(new MournerModel.Pose { Time = clock, SpriteTime = clock, Reach = 0.28f, Broken = b, Empty = broken }); break;
                    case 3: ((MachineModel)rigs[3]).Apply(new MachineModel.Pose { Rise = 1f, Time = clock, Broken = b, Empty = broken }); break;
                }
                if (!broken)
                {
                    SoulTells tells = SoulTells.Of(ActiveKind);
                    rigs[machineIndex].Show(tells, dt);
                    breaths.Clear();
                    rigs[machineIndex].DrainBreaths(breaths);
                    for (int i = 0; i < breaths.Count; i++)
                    {
                        Transform host = views[machineIndex][breaths[i].Host];
                        puffs.Steam(host.TransformPoint(breaths[i].LocalPoint), host.TransformDirection(breaths[i].LocalDirection), breaths[i].Size * machineScales[machineIndex]);
                    }
                    float f = tells.Flicker;
                    float lampMod = f <= 0.01f ? 1f : Mathf.Lerp(1f - 0.55f * f, 1f + 0.35f * f, Mathf.PerlinNoise(clock * (5f + f * 12f), machineIndex * 3f));
                    cageLamps[machineIndex].color = new Color(1f, 0.48f, 0.16f);
                    cageLamps[machineIndex].intensity = (machineIndex == 3 ? 42f : 11f) * lampMod;
                }
                else
                {
                    rigs[machineIndex].TickCooling(dt, true);
                    if (rigs[machineIndex].DrainCoolingTick()) sounds.CoolingTick(camDist, rigs[machineIndex].StoneWarmth);
                    float w = rigs[machineIndex].StoneWarmth;
                    cageLamps[machineIndex].color = Color.Lerp(new Color(0.75f, 0.14f, 0.03f), new Color(1f, 0.36f, 0.08f), w);
                    cageLamps[machineIndex].intensity = w * w * (machineIndex == 3 ? 18f : 5.5f);
                }
            }

            void UpdateSyntheticFreed(float dt)
            {
                freed.Clear();
                if (!broken) return;
                breakAge += dt;
                Vector3 cageWorld = views[machineIndex].Root.TransformPoint(cageOffsets[machineIndex]);
                float sz = spriteSizes[machineIndex];
                FreedSprite fs = SyntheticSprite(spriteSeq, ActiveKind, cageWorld, sz, breakAge);
                if (fs.Heat > 0f) freed.Add(fs);
            }

            /// <summary>Builds a made-up FreedSprite timeline so the stage exercises every phase of SpriteViews without Grok's branch.</summary>
            static FreedSprite SyntheticSprite(int id, SoulKind kind, Vector3 origin, float size, float age)
            {
                const float burstLen = 1.6f;
                if (age < burstLen)
                {
                    float p = age / burstLen;
                    return new FreedSprite
                    {
                        Id = id, Kind = kind, Phase = SpritePhase.Bursting,
                        Position = origin + new Vector3(0f, p * 0.35f, p * 0.95f),
                        Yaw = 0f, Size = size, Age = age, PhaseShare = p, Heat = 1f
                    };
                }

                float t = age - burstLen;
                if (kind == SoulKind.Rising)
                {
                    if (t < 8.0f)
                    {
                        float p = t / 8.0f;
                        return new FreedSprite
                        {
                            Id = id, Kind = kind, Phase = SpritePhase.Ascending,
                            Position = origin + new Vector3(Mathf.Sin(t * 0.7f) * 0.45f, 0.4f + t * 0.85f, 1.0f + Mathf.Cos(t * 0.5f) * 0.35f),
                            Yaw = Mathf.Sin(t * 0.4f) * 22f, Size = size, Age = age, PhaseShare = p, Heat = 1f
                        };
                    }
                    float f = Mathf.Clamp01((t - 8.0f) / 1.8f);
                    return new FreedSprite
                    {
                        Id = id, Kind = kind, Phase = SpritePhase.Fading,
                        Position = origin + new Vector3(0f, 7.2f + f * 1.5f, 1.0f),
                        Yaw = 0f, Size = size, Age = age, PhaseShare = f, Heat = 1f - f
                    };
                }

                if (kind == SoulKind.Spiteful)
                {
                    // Hunts toward bark & stone, coils like a bow, darts, then burns out leaving only a hand.
                    if (t < 2.4f)
                    {
                        float p = t / 2.4f;
                        Vector3 pos = Vector3.Lerp(origin + Vector3.forward * 1.0f, Vector3.Lerp(TreeAt, StoneAt, 0.18f) + Vector3.up * 1.45f, Mathf.SmoothStep(0f, 1f, p));
                        return new FreedSprite { Id = id, Kind = kind, Phase = SpritePhase.Hunting, Position = pos, Yaw = -32f, Size = size, Age = age, PhaseShare = p, Heat = 1f };
                    }
                    if (t < 4.0f)
                    {
                        float p = (t - 2.4f) / 1.6f;
                        return new FreedSprite { Id = id, Kind = kind, Phase = SpritePhase.WindingUp, Position = origin + new Vector3(-0.7f, 0.55f, 1.65f), Yaw = 12f, Size = size, Age = age, PhaseShare = p, Heat = 0.92f };
                    }
                    if (t < 5.4f)
                    {
                        float p = (t - 4.0f) / 1.4f;
                        Vector3 pos = Vector3.Lerp(origin + new Vector3(-0.7f, 0.55f, 1.65f), StoneAt + new Vector3(-0.7f, 1.35f, 0.55f), Mathf.SmoothStep(0f, 1f, p));
                        return new FreedSprite { Id = id, Kind = kind, Phase = SpritePhase.Striking, Position = pos, Yaw = 48f, Size = size, Age = age, PhaseShare = p, Heat = 0.80f };
                    }
                    if (t < 6.8f)
                    {
                        float p = (t - 5.4f) / 1.4f;
                        return new FreedSprite { Id = id, Kind = kind, Phase = SpritePhase.Reeling, Position = origin + new Vector3(1.1f, 0.45f, 2.0f), Yaw = -18f, Size = size, Age = age, PhaseShare = p, Heat = 0.55f };
                    }
                    float f = Mathf.Clamp01((t - 6.8f) / 2.8f);
                    return new FreedSprite
                    {
                        Id = id, Kind = kind, Phase = SpritePhase.Fading,
                        Position = origin + new Vector3(0.4f, 0.45f, 2.2f),
                        Yaw = 0f, Size = size, Age = age, PhaseShare = f, Heat = Mathf.Clamp01(0.55f * (1f - f))
                    };
                }

                // Blank: walks upright on unmoving violet fire, then returns to climb into the empty cage.
                if (t < 3.6f)
                {
                    float p = t / 3.6f;
                    Vector3 pos = Vector3.Lerp(origin + Vector3.forward * 0.9f, new Vector3(0.6f, 0.95f, 2.8f), Mathf.SmoothStep(0f, 1f, p));
                    return new FreedSprite { Id = id, Kind = kind, Phase = SpritePhase.Hunting, Position = pos, Yaw = 8f, Size = size, Age = age, PhaseShare = p, Heat = 1f };
                }
                float r = Mathf.Clamp01((t - 3.6f) / 5.2f);
                Vector3 retPos = Vector3.Lerp(new Vector3(0.6f, 0.95f, 2.8f), origin, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.36f, r)));
                return new FreedSprite
                {
                    Id = id, Kind = kind, Phase = SpritePhase.Returning,
                    Position = retPos, Yaw = r < 0.36f ? 180f : 0f, Size = size, Age = age, PhaseShare = r, Heat = r >= 0.99f ? 0f : 1f
                };
            }

            void PositionCamera()
            {
                float focusY = machineIndex == 3 ? 5.6f : machineIndex == 0 ? 1.1f : 1.75f;
                Vector3 focus = new Vector3(0f, focusY, 0.25f);
                Quaternion rot = Quaternion.Euler(camPitch, camYaw, 0f);
                Vector3 pos = focus + rot * new Vector3(0f, 0f, camDist);
                pos.y = Mathf.Max(0.45f, pos.y);
                cam.transform.position = pos;
                cam.transform.LookAt(focus);
            }

            IEnumerator CaptureSheetsRoutine()
            {
                capturingSheet = true;
                string folder = OutputFolder();
                statusNote = "Saving before/after picture sheets...";
                yield return CaptureSheet(Path.Combine(folder, "stage-sheet-before.jpg"), false);
                yield return CaptureSheet(Path.Combine(folder, "stage-sheet-after.jpg"), true);
                statusNote = "Saved stage-sheet-before.jpg and stage-sheet-after.jpg";
                capturingSheet = false;
                if (quitWhenDone) EditorApplication.isPlaying = false;
            }

            IEnumerator CaptureSheet(string outPath, bool afterBreak)
            {
                const int cols = 3, rows = 4, gap = 4;
                const int cellW = (CaptureWidth - gap * (cols - 1)) / cols;
                const int cellH = (CaptureHeight - gap * (rows - 1)) / rows;
                var sheet = new Texture2D(CaptureWidth, CaptureHeight, TextureFormat.RGB24, false, false);
                var bg = new Color32[CaptureWidth * CaptureHeight];
                for (int i = 0; i < bg.Length; i++) bg[i] = new Color32(10, 12, 14, 255);
                sheet.SetPixels32(bg);
                var rt = new RenderTexture(cellW, cellH, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                var cell = new Texture2D(cellW, cellH, TextureFormat.RGB24, false, false);
                var prev = cam.targetTexture;
                var prevActive = RenderTexture.active;

                try
                {
                    for (int m = 0; m < rows; m++)
                    {
                        for (int k = 0; k < cols; k++)
                        {
                            SelectMachine(m);
                            SelectKind(k);
                            camYaw = 14f;
                            camPitch = m == 3 ? 6f : 10f;
                            if (!afterBreak)
                            {
                                for (int s = 0; s < 20; s++) StepStage(0.1f);
                            }
                            else
                            {
                                TriggerBreak();
                                float targetAge = k == 0 ? 4.4f : k == 1 ? 5.2f : 4.2f;
                                for (float t = 0f; t < targetAge; t += 0.1f) StepStage(0.1f);
                            }
                            yield return new WaitForEndOfFrame();
                            cam.targetTexture = rt;
                            cam.Render();
                            RenderTexture.active = rt;
                            cell.ReadPixels(new Rect(0, 0, cellW, cellH), 0, 0);
                            cell.Apply();
                            int dstX = k * (cellW + gap);
                            int dstY = (rows - 1 - m) * (cellH + gap);
                            sheet.SetPixels(dstX, dstY, cellW, cellH, cell.GetPixels());
                        }
                    }
                    sheet.Apply();
                    File.WriteAllBytes(outPath, ImageConversion.EncodeToJPG(sheet, 88));
                    Debug.Log("Saved Sprite stage sheet: " + outPath);
                }
                finally
                {
                    cam.targetTexture = prev;
                    RenderTexture.active = prevActive;
                    rt.Release();
                    UnityEngine.Object.DestroyImmediate(rt);
                    UnityEngine.Object.DestroyImmediate(cell);
                    UnityEngine.Object.DestroyImmediate(sheet);
                }
            }

            void OnGUI()
            {
                if (capturingSheet) return;
                guiStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 15, alignment = TextAnchor.UpperLeft };
                guiStyle.normal.textColor = new Color(0.92f, 0.90f, 0.84f, 0.92f);
                string header = $"Machine: {MachineNames[machineIndex]}   Kind: {kindIndex + 1}   State: {(broken ? "Cage broken" : "Caged")}";
                string controls = "1-4 Machine   5-7 Kind   B Break / Reset   IJKL Camera   P Save sheets";
                GUI.Label(new Rect(18f, 14f, Screen.width - 36f, 28f), header, guiStyle);
                GUI.Label(new Rect(18f, 38f, Screen.width - 36f, 28f), controls, guiStyle);
                if (!string.IsNullOrEmpty(statusNote))
                    GUI.Label(new Rect(18f, 64f, Screen.width - 36f, 28f), statusNote, guiStyle);
            }
        }
    }
}
