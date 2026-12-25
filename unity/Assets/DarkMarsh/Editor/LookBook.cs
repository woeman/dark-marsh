using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace DarkMarsh.EditorTools
{
    /// <summary>
    /// Captures 12 moments from the Hollow in watch mode and writes a frame-time and Console report to docs/notes/look-book/.
    /// Start from the menu ("Dark Marsh > Look book") or via -executeMethod DarkMarsh.EditorTools.LookBook.RunFromCommandLine.
    /// </summary>
    [InitializeOnLoad]
    public static partial class LookBook
    {
        const string ActiveKey = "DarkMarsh.LookBook.Active";
        const string QuitKey = "DarkMarsh.LookBook.Quit";
        const string ExitCodeKey = "DarkMarsh.LookBook.ExitCode";
        const int CaptureWidth = 1280, CaptureHeight = 720;

        static LookBook()
        {
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        [MenuItem("Dark Marsh/Look book")]
        public static void Run() => Start(false);

        /// <summary>Entry point for Unity -executeMethod without -batchmode or -nographics.</summary>
        public static void RunFromCommandLine() => Start(true);

        static void Start(bool quitWhenDone)
        {
            if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
            HollowSetup.Open();
            SessionState.SetBool(ActiveKey, true);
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
            else if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(ActiveKey, false))
            {
                bool quit = SessionState.GetBool(QuitKey, false);
                int code = SessionState.GetInt(ExitCodeKey, 0);
                SessionState.SetBool(ActiveKey, false);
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
    }
}
