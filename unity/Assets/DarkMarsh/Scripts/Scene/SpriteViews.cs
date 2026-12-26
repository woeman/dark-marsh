using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMarsh
{
    /// <summary>
    /// Pure-C# procedural voices for freed fire sprites: an identical iron-and-flame burst followed by silence,
    /// Rising's held low choir note opening into a chord, and Spiteful's raspy breath drawn in and never let out.
    /// Blank makes no sound of its own.
    /// </summary>
    public static class SpriteVoices
    {
        public const int Rate = 44100;

        /// <summary>Iron bars wrenching open and one hard fiery flash, followed by a dead beat of silence.</summary>
        public static float[] BurstFlash()
        {
            const float length = 1.45f;
            int count = (int)(length * Rate);
            var data = new float[count];
            var rng = new Rng(401);
            float lp = 0f, metal = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                if (t >= 0.36f) { data[i] = 0f; continue; }
                float cut = Mathf.Clamp01((0.36f - t) / 0.06f);
                // Wrenching cage iron (0..0.11s)
                float ironEnv = Mathf.Exp(-t * 28f);
                float clang = (Mathf.Sin(t * 2f * Mathf.PI * 512f) * 0.45f
                    + Mathf.Sin(t * 2f * Mathf.PI * 877f) * 0.35f
                    + Mathf.Sin(t * 2f * Mathf.PI * 1429f) * 0.22f) * ironEnv;
                // Hard orange flash thump + fiery rush (0.01..0.34s)
                float noise = rng.Signed();
                lp += (noise - lp) * 0.16f;
                metal += (noise - metal) * 0.55f;
                float boom = Mathf.Sin(t * 2f * Mathf.PI * (38f + 92f * Mathf.Exp(-t * 16f))) * Mathf.Exp(-t * 8.5f) * 0.68f;
                float flash = (lp * 0.62f + (metal - lp) * 0.25f) * Mathf.Clamp01(t * 95f) * Mathf.Exp(-t * 9.2f);
                data[i] = Mathf.Clamp((clang * 0.34f + boom + flash) * cut * 0.92f, -0.96f, 0.96f);
            }
            return data;
        }

        /// <summary>One held low choir note (D3) that slowly opens into a luminous cathedral chord.</summary>
        public static float[] RisingChoir()
        {
            const float length = 6.8f;
            int count = (int)(length * Rate);
            var data = new float[count];
            // Choir voices: root D3 held from the start, then fifth A3, octave D4, open ninth E4, third F#4, upper fifth A4, halo D5.
            float[] freqs = { 146.83f, 220.00f, 293.66f, 329.63f, 369.99f, 440.00f, 587.33f };
            float[] starts = { 0.00f, 1.45f, 2.05f, 2.55f, 2.85f, 3.35f, 3.80f };
            float[] ramps = { 0.75f, 1.35f, 1.45f, 1.50f, 1.55f, 1.50f, 1.45f };
            float[] gains = { 0.38f, 0.24f, 0.22f, 0.14f, 0.20f, 0.12f, 0.08f };
            float[] phaseA = new float[freqs.Length];
            float[] phaseB = new float[freqs.Length];
            var rng = new Rng(409);
            float breathLp = 0f, airLp = 0f;
            const float dt = 1f / Rate;
            const float twoPi = 2f * Mathf.PI;

            for (int i = 0; i < count; i++)
            {
                float t = i * dt;
                float tail = Smooth(6.8f, 5.2f, t);
                float open = Smooth(1.3f, 4.2f, t);
                // Vowel shifts from hushed "oo" (low harmonics) to open cathedral "ah" as the chord blooms.
                float f1 = Mathf.Lerp(320f, 680f, open);
                float f2 = Mathf.Lerp(780f, 1220f, open);
                float sum = 0f;
                for (int v = 0; v < freqs.Length; v++)
                {
                    float env = Smooth(starts[v], starts[v] + ramps[v], t) * tail;
                    if (env <= 0.0001f) continue;
                    float vib = 1f + 0.0038f * Mathf.Sin(twoPi * (4.6f + v * 0.23f) * t + v * 1.1f);
                    float fA = freqs[v] * vib * (1f - 0.0022f);
                    float fB = freqs[v] * vib * (1f + 0.0024f);
                    phaseA[v] += twoPi * fA * dt;
                    phaseB[v] += twoPi * fB * dt;
                    if (phaseA[v] > twoPi) phaseA[v] -= twoPi;
                    if (phaseB[v] > twoPi) phaseB[v] -= twoPi;

                    float voice = 0f;
                    for (int h = 1; h <= 5; h++)
                    {
                        float hf = freqs[v] * h;
                        float form1 = Mathf.Exp(-Mathf.Pow((hf - f1) / (170f + open * 90f), 2f));
                        float form2 = 0.55f * Mathf.Exp(-Mathf.Pow((hf - f2) / 280f, 2f));
                        float weight = (0.36f / h + form1 * 0.65f + form2 * 0.40f) / (1f + h * 0.35f);
                        voice += (Mathf.Sin(phaseA[v] * h) + Mathf.Sin(phaseB[v] * h)) * 0.5f * weight;
                    }
                    sum += voice * gains[v] * env;
                }
                // Soft airy choir breath halo
                float n = rng.Signed();
                breathLp += (n - breathLp) * 0.08f;
                airLp += (breathLp - airLp) * 0.08f;
                float halo = (breathLp - airLp) * 0.14f * Smooth(0.2f, 2.2f, t) * tail;
                data[i] = Mathf.Clamp((sum + halo) * 1.12f, -0.94f, 0.94f);
            }
            return data;
        }

        /// <summary>A tight, desperate breath drawn in that climbs in pitch and constriction, then cuts off with never an exhale.</summary>
        public static float[] SpitefulInhale()
        {
            const float length = 3.85f;
            const float cutAt = 3.62f;
            int count = (int)(length * Rate);
            var data = new float[count];
            var rng = new Rng(419);
            const float dt = 1f / Rate;
            const float twoPi = 2f * Mathf.PI;
            // Two resonant biquad-like state-variable filters for climbing throat/mouth formants.
            float bp1 = 0f, lp1 = 0f, bp2 = 0f, lp2 = 0f, glotPhase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i * dt;
                if (t >= cutAt) { data[i] = 0f; continue; }
                float u = t / cutAt;
                // Steadily rising tension from start right up to the hard cut; jagged catches in the throat.
                float climb = Mathf.Pow(Smooth(0f, 0.96f, u), 1.15f);
                float catchTremor = 0.84f + 0.16f * Mathf.Sin(twoPi * (7.5f + u * 11f) * t) * Mathf.Sin(twoPi * 2.1f * t);
                float hardStop = t > cutAt - 0.018f ? (cutAt - t) / 0.018f : 1f;
                float env = (0.14f + 0.86f * climb) * Smooth(0f, 0.09f, t) * catchTremor * hardStop;

                // Glottal ingressive scrape: tight irregular pulses rising 175 -> 330 Hz.
                float glotFreq = Mathf.Lerp(175f, 330f, u * u) + Mathf.Sin(t * 31f) * 14f;
                glotPhase += twoPi * glotFreq * dt;
                if (glotPhase > twoPi) glotPhase -= twoPi;
                float scrape = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(glotPhase), 5f) * 2f - 0.35f;

                float raw = rng.Signed() * (0.78f + 0.25f * scrape) + scrape * 0.24f * climb;

                // Lower vocal tract formant rising 620 -> 1680 Hz (narrowing airway drawing air inward).
                float freq1 = Mathf.Lerp(620f, 1680f, Mathf.Pow(u, 1.25f));
                float f1 = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * freq1 * dt), 0.01f, 0.85f);
                float q1 = Mathf.Lerp(0.28f, 0.14f, u);
                float hp1 = raw - lp1 - q1 * bp1;
                bp1 += f1 * hp1;
                lp1 += f1 * bp1;

                // Upper dry throat hiss rising 2300 -> 3750 Hz.
                float freq2 = Mathf.Lerp(2300f, 3750f, u);
                float f2 = Mathf.Clamp(2f * Mathf.Sin(Mathf.PI * freq2 * dt), 0.01f, 0.95f);
                float q2 = 0.22f;
                float hp2 = raw - lp2 - q2 * bp2;
                bp2 += f2 * hp2;
                lp2 += f2 * bp2;

                float sample = (bp1 * 0.58f + bp2 * 0.42f + scrape * 0.16f * climb) * env;
                float scaled = sample * 0.58f;
                data[i] = scaled / (1f + 0.45f * Mathf.Abs(scaled));
            }
            return data;
        }

        /// <summary>A single crisp mineral tick of hot kiln stone cooling and contracting in a broken machine cage.</summary>
        public static float[] CoolingTick()
        {
            const float length = 0.14f;
            int count = (int)(length * Rate);
            var data = new float[count];
            var rng = new Rng(431);
            const float twoPi = 2f * Mathf.PI;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Rate;
                float crack = rng.Signed() * Mathf.Exp(-t * 360f) * 0.55f;
                float ring = (Mathf.Sin(twoPi * 1840f * t) * 0.42f
                    + Mathf.Sin(twoPi * 2970f * t) * 0.34f
                    + Mathf.Sin(twoPi * 4310f * t) * 0.24f) * Mathf.Exp(-t * 62f);
                float body = Mathf.Sin(twoPi * 640f * t) * Mathf.Exp(-t * 48f) * 0.16f;
                data[i] = Mathf.Clamp((crack + ring * 0.65f + body) * Mathf.Clamp01(t * 2400f), -0.85f, 0.85f);
            }
            return data;
        }

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }

    /// <summary>
    /// Draws every freed fire sprite each frame across its three fates: an identical orange burst with a beat of silence,
    /// Rising's pale-gold light column with bowing reeds, water rings, rising ash and 1-second calm human face, Spiteful's
    /// white-core crimson-edge hunt with drawn-bow darts, 10-second burning handprints and final hand, and Blank's cold
    /// silent violet walk back into an empty cage whose bars close and candles relight one by one.
    /// </summary>
    public sealed class SpriteViews
    {
        sealed class MachineEntry
        {
            public MachineRig Rig;
            public Transform Root;
            public Vector3 CageLocal;
            public float Scale;
        }

        struct SurfaceEntry
        {
            public Vector3 Center;
            public Vector3 Normal;
            public float Radius;
            public bool IsBark;
        }

        sealed class AshFleck
        {
            public Transform Node;
            public MeshRenderer Renderer;
            public float Angle, Radius, Height, Speed, Spin, Scale, Seed;
        }

        sealed class Moth
        {
            public Transform Root, LeftWing, RightWing;
            public float Angle, OuterRadius, InnerRadius, Radius, Height, TargetHeight, OrbitSpeed, FlapRate, Phase, Scale;
        }

        sealed class WaterRing
        {
            public Transform Node;
            public MeshRenderer Renderer;
            public float Age, Life, MaxRadius;
        }

        sealed class Handprint
        {
            public Transform Node;
            public MeshRenderer Renderer;
            public float Age, Scale;
            public bool Active;
        }

        sealed class ActiveSprite
        {
            public int Id;
            public SoulKind Kind;
            public SpritePhase LastPhase;
            public Vector3 LastPosition;
            public float LastHeat;
            public FreeSprite Model;
            public RigView View;
            public Material CoreMat, EdgeMat;
            public Light Lamp, FlashLamp;
            public Transform FlashHalo;
            public MeshRenderer FlashHaloRenderer;
            public AudioSource Voice;
            public bool BurstPlayed, KindVoicePlayed;
            public float AscendTime, HandprintTimer, RippleTimer, LastSize;
            public Vector3 BurstOrigin;
            public MachineEntry BoundMachine, OriginMachine;
            // Rising-specific scenery attached to this column
            public Transform ColumnRoot, InnerBeam, OuterBeam;
            public MeshRenderer InnerBeamRenderer, OuterBeamRenderer;
            public Transform[] BowReeds;
            public Vector3[] BowReedDirs;
            public AshFleck[] Ash;
            public Moth[] Moths;
            public WaterRing[] Rings;
            public int NextRing;
            public float ColumnOpen;
        }

        const float HandprintLife = 10f;
        const int MaxHandprints = 24;
        const int AshCount = 32;
        const int MothCount = 18;
        const int BowReedCount = 14;
        const int ColumnRingCount = 5;

        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        static readonly int EmissiveColorId = Shader.PropertyToID("_EmissiveColor");
        static readonly int UnlitColorId = Shader.PropertyToID("_UnlitColor");

        static readonly Color BurstBase = new Color(1f, 0.44f, 0.10f);
        static readonly Color BurstGlow = new Color(9.0f, 3.3f, 0.7f);
        static readonly Color BurstEdgeBase = new Color(1f, 0.28f, 0.06f);
        static readonly Color BurstEdgeGlow = new Color(6.5f, 1.8f, 0.3f);

        static readonly Color RisingBase = new Color(0.98f, 0.86f, 0.54f);
        static readonly Color RisingGlow = new Color(1.65f, 1.18f, 0.42f);
        static readonly Color RisingEdgeBase = new Color(1.0f, 0.84f, 0.36f);
        static readonly Color RisingEdgeGlow = new Color(4.6f, 3.35f, 1.18f);

        static readonly Color SpitefulBase = new Color(1f, 0.99f, 0.96f);
        static readonly Color SpitefulGlow = new Color(9.6f, 9.4f, 9.0f);
        static readonly Color SpitefulEdgeBase = new Color(0.74f, 0.006f, 0.002f);
        static readonly Color SpitefulEdgeGlow = new Color(3.8f, 0.018f, 0.004f);

        static readonly Color HandCoreBase = new Color(1.0f, 0.36f, 0.03f);
        static readonly Color HandCoreGlow = new Color(9.2f, 1.95f, 0.08f);
        static readonly Color HandEmberBase = new Color(0.85f, 0.05f, 0.005f);
        static readonly Color HandEmberGlow = new Color(5.8f, 0.26f, 0.01f);

        // Darker midnight-violet sculpted outer folds (near-zero ambient washout so deep pleats cast true indigo shadows!) + deep royal-violet inner frozen fire.
        static readonly Color BlankBase = new Color(0.042f, 0.009f, 0.135f);
        static readonly Color BlankGlow = new Color(0.022f, 0.004f, 0.095f);
        static readonly Color BlankEdgeBase = new Color(0.22f, 0.04f, 0.65f);
        static readonly Color BlankEdgeGlow = new Color(0.55f, 0.10f, 2.65f);

        static float SmoothRange(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        readonly Transform root, listener;
        readonly Puffs puffs;
        readonly Ripples ripples;
        readonly Dictionary<int, ActiveSprite> active = new Dictionary<int, ActiveSprite>();
        readonly List<int> staleIds = new List<int>();
        readonly List<MachineEntry> machines = new List<MachineEntry>();
        readonly List<SurfaceEntry> surfaces = new List<SurfaceEntry>();
        readonly Handprint[] handprints = new Handprint[MaxHandprints];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly Rng rng = new Rng(907);

        readonly Mesh beamInnerMesh, beamOuterMesh, haloMesh, ashMesh, reedMesh, ringMesh, handprintMesh, mothBodyMesh, mothWingLeftMesh, mothWingRightMesh;
        readonly Material beamMat, haloMat, ashMat, ringMat, handprintMat, mothMat;
        readonly AudioClip burstClip, risingClip, spitefulClip;
        int nextHandprint;
        bool seenAnyTreeCache;
        readonly List<SurfaceEntry> marshTreeSurfaces = new List<SurfaceEntry>();

        /// <summary>0 normally, up to 1 during the Bursting beat of silence or whenever a Blank sprite walks nearby.</summary>
        public float QuietFactor { get; private set; }

        /// <summary>0..1 intensity of the current orange burst flash illuminating the marsh.</summary>
        public float BurstFlashLevel { get; private set; }

        /// <summary>World point of the active orange burst flash.</summary>
        public Vector3 BurstFlashPoint { get; private set; }

        public SpriteViews(Transform world, Transform listener, Puffs puffs = null, Ripples ripples = null)
        {
            this.listener = listener;
            this.puffs = puffs;
            this.ripples = ripples;
            root = new GameObject("Freed sprites").transform;
            root.SetParent(world, false);

            beamInnerMesh = RigView.ToMesh(BuildColumnShape(0.42f, 1.15f, 34f, 16));
            beamOuterMesh = RigView.ToMesh(BuildColumnShape(1.18f, 3.9f, 34f, 18));
            haloMesh = RigView.ToMesh(BuildHaloShape(1f));
            ashMesh = RigView.ToMesh(BuildAshShape());
            reedMesh = RigView.ToMesh(BuildBowingReedClump());
            ringMesh = RigView.ToMesh(new Shape().Card(Vector3.zero, Vector3.right, Vector3.forward));
            handprintMesh = RigView.ToMesh(new Shape().Card(Vector3.zero, Vector3.right * 0.22f, Vector3.up * 0.28f));
            mothBodyMesh = RigView.ToMesh(BuildMothBodyShape());
            mothWingLeftMesh = RigView.ToMesh(BuildMothWingShape(-1f));
            mothWingRightMesh = RigView.ToMesh(BuildMothWingShape(1f));

            beamMat = Materials.SeeThrough("Rising beam", BeamTexture(), new Color(1f, 0.93f, 0.70f, 0.42f), 14, true);
            haloMat = Materials.SeeThrough("Burst flash", HaloTexture(), new Color(1f, 0.52f, 0.14f, 0.85f), 22, true);
            ashMat = Materials.GlowLit("Rising ash", new Color(1f, 0.94f, 0.72f), new Color(7.5f, 5.8f, 2.6f));
            ringMat = Materials.SeeThrough("Rising ring", RingTexture(), new Color(1f, 0.93f, 0.74f, 0.55f), 6, true);
            handprintMat = Materials.SeeThrough("Burning handprint", HandprintTexture(), new Color(1f, 0.35f, 0.08f, 0.95f), 16, true);
            mothMat = Materials.GlowLit("Rising moth", new Color(0.92f, 0.87f, 0.74f), new Color(0.55f, 0.45f, 0.24f), 0.15f, true);

            burstClip = MakeClip("Sprite burst", SpriteVoices.BurstFlash());
            risingClip = MakeClip("Sprite rising choir", SpriteVoices.RisingChoir());
            spitefulClip = MakeClip("Sprite spiteful inhale", SpriteVoices.SpitefulInhale());

            InitHandprintPool();
        }

        /// <summary>Registers a machine so Bursting bends its bars outward and Blank Returning closes its bars and relights candles in order.</summary>
        public void RegisterMachine(MachineRig rig, Transform machineRoot, Vector3 cageLocal, float scale = 1f)
        {
            if (rig == null || machineRoot == null) return;
            machines.Add(new MachineEntry { Rig = rig, Root = machineRoot, CageLocal = cageLocal, Scale = scale });
        }

        public void ClearMachines() => machines.Clear();

        /// <summary>Registers a bark trunk or stone surface where Spiteful can leave 10-second burning handprints.</summary>
        public void RegisterSurface(Vector3 center, Vector3 outwardNormal, float radius, bool isBark)
        {
            Vector3 n = outwardNormal.sqrMagnitude > 0.001f ? outwardNormal.normalized : Vector3.forward;
            surfaces.Add(new SurfaceEntry { Center = center, Normal = n, Radius = radius, IsBark = isBark });
        }

        public void ClearSurfaces() => surfaces.Clear();

        public void Clear()
        {
            foreach (ActiveSprite s in active.Values) DestroyEntry(s);
            active.Clear();
            for (int i = 0; i < handprints.Length; i++)
            {
                handprints[i].Active = false;
                handprints[i].Age = HandprintLife;
                handprints[i].Renderer.enabled = false;
            }
            QuietFactor = 0f;
            BurstFlashLevel = 0f;
        }

        /// <summary>Updates all active freed sprites, columns, bowing reeds, water rings, ash, handprints and spatial voices.</summary>
        public void Tick(IReadOnlyList<FreedSprite> freed, float dt, Vector3 hunterPosition)
        {
            float step = Mathf.Clamp(dt, 0f, 0.1f);
            float quiet = 0f;
            float flashLevel = 0f;
            Vector3 flashAt = Vector3.zero;

            var seen = new HashSet<int>();
            if (freed != null)
            {
                for (int i = 0; i < freed.Count; i++)
                {
                    FreedSprite fs = freed[i];
                    seen.Add(fs.Id);
                    if (!active.TryGetValue(fs.Id, out ActiveSprite entry))
                        active[fs.Id] = entry = CreateEntry(fs);

                    UpdateEntry(entry, fs, step, hunterPosition, ref quiet, ref flashLevel, ref flashAt);
                }
            }

            staleIds.Clear();
            foreach (int id in active.Keys)
                if (!seen.Contains(id)) staleIds.Add(id);
            for (int i = 0; i < staleIds.Count; i++)
            {
                DestroyEntry(active[staleIds[i]]);
                active.Remove(staleIds[i]);
            }

            TickHandprints(step);
            QuietFactor = Mathf.Clamp01(quiet);
            BurstFlashLevel = Mathf.Clamp01(flashLevel);
            BurstFlashPoint = flashAt;
        }

        ActiveSprite CreateEntry(in FreedSprite fs)
        {
            float size = Mathf.Max(0.35f, fs.Size);
            var model = new FreeSprite(size, true);
            var view = new RigView(model, root);
            Material core = Materials.GlowLit("Sprite core " + fs.Id, BurstBase, BurstGlow);
            Material edge = Materials.GlowLit("Sprite edge " + fs.Id, BurstEdgeBase, BurstEdgeGlow);
            view.SetSlotMaterial(Slot.Sprite, core);
            view.SetSlotMaterial(Slot.Furnace, edge);

            Light lamp = Hollow.AddLamp(view.Root, Vector3.up * (0.25f * size), 32f, 18f + size * 8f, BurstBase);
            Light flashLamp = Hollow.AddLamp(view.Root, Vector3.up * (0.2f * size), 0f, 52f, new Color(1f, 0.50f, 0.14f));

            var haloGo = new GameObject("Burst flash halo");
            haloGo.transform.SetParent(view.Root, false);
            haloGo.AddComponent<MeshFilter>().sharedMesh = haloMesh;
            var haloMr = haloGo.AddComponent<MeshRenderer>();
            haloMr.sharedMaterial = haloMat;
            haloMr.shadowCastingMode = ShadowCastingMode.Off;
            haloMr.enabled = false;

            var voiceGo = new GameObject("Sprite voice " + fs.Id);
            voiceGo.transform.SetParent(view.Root, false);
            var source = voiceGo.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.minDistance = 8f;
            source.maxDistance = 65f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;

            var entry = new ActiveSprite
            {
                Id = fs.Id,
                Kind = fs.Kind,
                LastPhase = fs.Phase,
                Model = model,
                View = view,
                CoreMat = core,
                EdgeMat = edge,
                Lamp = lamp,
                FlashLamp = flashLamp,
                FlashHalo = haloGo.transform,
                FlashHaloRenderer = haloMr,
                Voice = source,
                LastSize = size,
                BurstOrigin = fs.Position,
                BoundMachine = FindNearestMachine(fs.Position, 11f),
                OriginMachine = FindNearestMachine(fs.Position, 11f),
                HandprintTimer = 0.25f,
                RippleTimer = 0.1f
            };
            return entry;
        }

        void DestroyEntry(ActiveSprite entry)
        {
            if (entry.Voice != null) entry.Voice.Stop();
            if (entry.Lamp != null) entry.Lamp.enabled = false;
            if (entry.FlashLamp != null) entry.FlashLamp.enabled = false;
            if (entry.View != null && entry.View.Root != null) UnityEngine.Object.Destroy(entry.View.Root.gameObject);
            if (entry.ColumnRoot != null) UnityEngine.Object.Destroy(entry.ColumnRoot.gameObject);
            if (entry.CoreMat != null) UnityEngine.Object.Destroy(entry.CoreMat);
            if (entry.EdgeMat != null) UnityEngine.Object.Destroy(entry.EdgeMat);
        }

        void UpdateEntry(ActiveSprite entry, in FreedSprite fs, float dt, Vector3 hunterPosition, ref float quiet, ref float flashLevel, ref Vector3 flashAt)
        {
            entry.Kind = fs.Kind;
            float p = Mathf.Clamp01(fs.PhaseShare);
            float heat = Mathf.Clamp01(fs.Heat);
            float dist = Vector3.Distance(fs.Position, hunterPosition);
            bool risingLook = fs.Kind == SoulKind.Rising || fs.Phase == SpritePhase.Ascending;

            // Place the sprite cleanly; Blank moves ramrod upright on its pillar.
            entry.View.Root.SetPositionAndRotation(fs.Position, Quaternion.Euler(0f, fs.Yaw, 0f));
            float sizeScale = fs.Size > 0.05f ? fs.Size / entry.LastSize : 1f;
            entry.View.Root.localScale = Vector3.one * Mathf.Clamp(sizeScale, 0.25f, 3.5f);

            if (fs.Phase == SpritePhase.Bursting)
            {
                UpdateBursting(entry, fs, p, dist, ref quiet, ref flashLevel, ref flashAt);
            }
            else
            {
                entry.FlashLamp.intensity = 0f;
                entry.FlashLamp.enabled = false;
                entry.FlashHaloRenderer.enabled = false;

                if (risingLook) UpdateRising(entry, fs, dt, p, heat);
                else if (fs.Kind == SoulKind.Spiteful) UpdateSpiteful(entry, fs, dt, p, heat);
                else UpdateBlank(entry, fs, dt, p, heat, dist, ref quiet);
            }

            // Pose the body (Rising calm face for exact 1.0s during Ascending, or at PhaseShare 0.40..0.62 on static shots).
            bool showCalm = risingLook && fs.Phase != SpritePhase.Bursting &&
                ((entry.AscendTime >= 1.2f && entry.AscendTime <= 2.2f) || (entry.AscendTime <= 0.05f && p >= 0.40f && p <= 0.62f));
            entry.Model.Body.ApplyFreed(fs, showCalm);
            entry.View.Sync();
            entry.LastPhase = fs.Phase;
            entry.LastPosition = fs.Position;
            entry.LastHeat = heat;
        }

        /// <summary>
        /// Computes horizontal pull on the hunter's belt lantern in hunter local space (x right, y forward):
        /// leans toward any freed sprite and recoils away from a Blank one.
        /// </summary>
        public Vector2 LanternLeanFor(Vector3 hunterPos, float hunterYaw, float maxRange = 28f)
        {
            Vector2 worldPull = Vector2.zero;
            foreach (ActiveSprite s in active.Values)
            {
                if (s.LastHeat <= 0.02f) continue;
                Vector2 delta = new Vector2(s.LastPosition.x - hunterPos.x, s.LastPosition.z - hunterPos.z);
                float dist = delta.magnitude;
                if (dist < 0.05f || dist > maxRange) continue;
                float weight = SmoothRange(maxRange, 4f, dist) * Mathf.Clamp01(s.LastHeat * 1.4f);
                bool blank = s.Kind == SoulKind.Blank && s.LastPhase != SpritePhase.Bursting;
                worldPull += (delta / dist) * (blank ? -weight * 1.15f : weight);
            }
            if (worldPull.sqrMagnitude < 1e-5f) return Vector2.zero;
            float rad = hunterYaw * Mathf.Deg2Rad;
            float sin = Mathf.Sin(rad), cos = Mathf.Cos(rad);
            // Hunter forward is (sin, cos), hunter right is (cos, -sin).
            var local = new Vector2(worldPull.x * cos - worldPull.y * sin, worldPull.x * sin + worldPull.y * cos);
            return local.sqrMagnitude > 1f ? local.normalized : local;
        }

        /// <summary>Returns 0..1 strength when any Rising sprite is ascending within <paramref name="radius"/> metres of a point.</summary>
        public float RisingNear(Vector3 point, float radius = 26f)
        {
            float best = 0f;
            foreach (ActiveSprite s in active.Values)
            {
                bool rising = s.Kind == SoulKind.Rising || s.LastPhase == SpritePhase.Ascending;
                if (!rising || s.LastPhase == SpritePhase.Bursting || s.LastHeat <= 0.02f) continue;
                float flat = Vector2.Distance(new Vector2(s.LastPosition.x, s.LastPosition.z), new Vector2(point.x, point.z));
                best = Mathf.Max(best, SmoothRange(radius, 5f, flat) * Mathf.Clamp01(s.LastHeat * 1.4f));
            }
            return best;
        }

        void UpdateBursting(ActiveSprite entry, in FreedSprite fs, float p, float dist, ref float quiet, ref float flashLevel, ref Vector3 flashAt)
        {
            // All three kinds look and sound identical while Bursting so the player cannot read the kind yet.
            SetMaterials(entry, BurstBase, BurstGlow, BurstEdgeBase, BurstEdgeGlow, 1f);

            if (entry.BoundMachine != null)
            {
                float bend = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 2.4f));
                entry.BoundMachine.Rig.SetCageOpen(bend);
            }

            if (!entry.BurstPlayed)
            {
                entry.BurstPlayed = true;
                if (entry.Voice != null && burstClip != null) entry.Voice.PlayOneShot(burstClip, 0.95f);
                if (puffs != null)
                    for (int k = 0; k < 8; k++) puffs.Steam(fs.Position, UnityEngine.Random.insideUnitSphere * 3.2f, fs.Size * 0.9f);
            }

            // One hard orange flash illuminating the marsh, decaying sharply before the beat of silence.
            float flash = p < 0.07f ? Mathf.SmoothStep(0f, 1f, p / 0.07f) : Mathf.Pow(Mathf.Clamp01(1f - (p - 0.07f) / 0.34f), 2.2f);
            entry.FlashLamp.enabled = flash > 0.01f;
            entry.FlashLamp.intensity = 420f * flash * Mathf.Max(0.7f, fs.Size);
            entry.Lamp.color = BurstBase;
            entry.Lamp.intensity = Mathf.Lerp(55f, 160f, flash) * Mathf.Max(0.6f, fs.Size);

            entry.FlashHaloRenderer.enabled = flash > 0.015f;
            if (entry.FlashHaloRenderer.enabled)
            {
                float radius = Mathf.Lerp(0.8f, 5.4f, Mathf.Clamp01(p / 0.42f)) * Mathf.Max(0.8f, fs.Size);
                if (listener != null) entry.FlashHalo.rotation = listener.rotation;
                entry.FlashHalo.localScale = Vector3.one * radius;
                block.SetColor(UnlitColorId, new Color(1f, 0.56f, 0.16f, flash * 0.78f));
                entry.FlashHaloRenderer.SetPropertyBlock(block);
            }

            if (flash > flashLevel) { flashLevel = flash; flashAt = fs.Position; }

            // Beat of silence right after the flash (PhaseShare 0.34..0.96).
            if (p >= 0.34f && p <= 0.96f)
            {
                float silenceEnv = SmoothRange(0.34f, 0.44f, p) * SmoothRange(0.96f, 0.84f, p);
                float near = SmoothRange(44f, 12f, dist);
                quiet = Mathf.Max(quiet, silenceEnv * near * 0.96f);
            }
        }

        void UpdateRising(ActiveSprite entry, in FreedSprite fs, float dt, float p, float heat)
        {
            entry.AscendTime += dt;
            if (!entry.KindVoicePlayed)
            {
                entry.KindVoicePlayed = true;
                if (entry.Voice != null && risingClip != null) entry.Voice.PlayOneShot(risingClip, 0.9f);
            }

            // Flame turns from orange to pale gold.
            float gold = Mathf.SmoothStep(0f, 1f, Mathf.Max(Mathf.Clamp01(entry.AscendTime / 1.4f), Mathf.Clamp01(p * 2.5f)));
            float fade = fs.Phase == SpritePhase.Fading ? Mathf.Clamp01(1f - p) : Mathf.Clamp01(heat * 1.4f);
            Color cBase = Color.Lerp(BurstBase, RisingBase, gold);
            Color cGlow = Color.Lerp(BurstGlow, RisingGlow, gold);
            Color eBase = Color.Lerp(BurstEdgeBase, RisingEdgeBase, gold);
            Color eGlow = Color.Lerp(BurstEdgeGlow, RisingEdgeGlow, gold);
            SetMaterials(entry, cBase, cGlow, eBase, eGlow, fade);

            entry.Lamp.color = Color.Lerp(new Color(1f, 0.58f, 0.22f), new Color(1f, 0.94f, 0.72f), gold);
            entry.Lamp.range = 34f;
            entry.Lamp.intensity = Mathf.Lerp(65f, 125f, gold) * fade * (0.94f + 0.06f * Mathf.Sin(fs.Age * 2.4f));

            // Column of light opening through the fog above it, bowing reeds, water rings, ash falling upward.
            if (entry.ColumnRoot == null) CreateRisingColumn(entry, fs.Position);
            entry.ColumnOpen = Mathf.MoveTowards(entry.ColumnOpen, fs.Phase == SpritePhase.Fading ? 0f : 1f, dt * 0.95f);
            float open = Mathf.Max(entry.ColumnOpen, entry.AscendTime <= 0.05f ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 2f)) : 0f) * fade;
            UpdateRisingColumn(entry, fs, dt, open, gold);
        }

        void UpdateSpiteful(ActiveSprite entry, in FreedSprite fs, float dt, float p, float heat)
        {
            if (!entry.KindVoicePlayed)
            {
                entry.KindVoicePlayed = true;
                if (entry.Voice != null && spitefulClip != null)
                {
                    entry.Voice.clip = spitefulClip;
                    entry.Voice.loop = true;
                    entry.Voice.volume = 0.85f;
                    entry.Voice.Play();
                }
            }
            if (entry.Voice != null && entry.Voice.isPlaying)
                entry.Voice.volume = fs.Phase == SpritePhase.Fading ? Mathf.Clamp01(1f - p) * 0.6f : 0.88f;

            // White-hot core and fierce red edges; at burnout the charred FinalHand glows molten orange-amber from inside.
            bool handOnly = fs.Phase == SpritePhase.Fading && p > 0.35f || heat < 0.24f;
            float intensity = fs.Phase == SpritePhase.Fading ? Mathf.Lerp(1f, 0.28f, p) : Mathf.Lerp(0.35f, 1.15f, heat);
            if (fs.Phase == SpritePhase.WindingUp) intensity *= 1.25f;
            else if (fs.Phase == SpritePhase.Striking) intensity *= 1.45f;
            if (handOnly) SetMaterials(entry, HandCoreBase, HandCoreGlow, HandEmberBase, HandEmberGlow, Mathf.Max(0.42f, intensity));
            else SetMaterials(entry, SpitefulBase, SpitefulGlow, SpitefulEdgeBase, SpitefulEdgeGlow, intensity);

            float twitch = 0.72f + 0.56f * Mathf.PerlinNoise(fs.Age * 17f, entry.Id * 3.1f);
            entry.Lamp.color = fs.Phase == SpritePhase.Striking ? new Color(1f, 0.92f, 0.86f) : new Color(1f, 0.24f, 0.12f);
            entry.Lamp.range = 24f;
            entry.Lamp.intensity = 82f * intensity * twitch;

            // Stamp burning handprints on nearby bark and stone (fading over 10 seconds).
            entry.HandprintTimer -= dt;
            if (entry.HandprintTimer <= 0f && fs.Phase != SpritePhase.Fading)
            {
                if (TryStampHandprint(fs.Position, fs.Size))
                    entry.HandprintTimer = fs.Phase == SpritePhase.Striking ? 0.35f : 0.95f;
                else
                    entry.HandprintTimer = 0.35f;
            }
        }

        void UpdateBlank(ActiveSprite entry, in FreedSprite fs, float dt, float p, float heat, float dist, ref float quiet)
        {
            // Blank has NO sound of its own, and the marsh goes quiet around it.
            if (entry.Voice != null && entry.Voice.isPlaying) entry.Voice.Stop();
            float nearSilence = SmoothRange(32f, 14f, dist);
            quiet = Mathf.Max(quiet, nearSilence);

            // Cold, even violet — zero flicker!
            float fade = fs.Phase == SpritePhase.Fading ? Mathf.Clamp01(1f - p) : 1f;
            SetMaterials(entry, BlankBase, BlankGlow, BlankEdgeBase, BlankEdgeGlow, fade);

            entry.Lamp.color = new Color(0.42f, 0.18f, 0.96f);
            entry.Lamp.range = 22f;
            entry.Lamp.intensity = 48f * fade;

            // Returning into an empty cage: as Blank enters, bars close by themselves and candles light one by one, in order.
            if (fs.Phase == SpritePhase.Returning)
            {
                MachineEntry target = FindNearestMachine(fs.Position, 4.2f, entry.OriginMachine)
                    ?? (Vector3.Distance(fs.Position, entry.BurstOrigin) < 1.8f ? entry.OriginMachine : null);
                if (target != null)
                {
                    entry.BoundMachine = target;
                    Vector3 cageWorld = target.Root.TransformPoint(target.CageLocal * target.Scale);
                    float d = Vector3.Distance(fs.Position, cageWorld);
                    float progress = target == entry.OriginMachine ? p : Mathf.Max(SmoothRange(4.0f, 1.1f, d), p * 0.4f);
                    float close = SmoothRange(0.30f, 0.72f, progress);
                    target.Rig.SetCageOpen(1f - close);
                    int total = target.Rig.FlameCount;
                    int lit = progress < 0.48f ? 0 : Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(0.48f, 0.96f, progress) * total) + 1, 0, total);
                    target.Rig.SetLitCandles(lit);
                    target.Rig.Show(SoulTells.Of(SoulKind.Blank), dt);
                }
            }
        }

        void SetMaterials(ActiveSprite entry, Color coreBase, Color coreGlow, Color edgeBase, Color edgeGlow, float scale)
        {
            entry.CoreMat.SetColor(BaseColorId, coreBase);
            entry.CoreMat.SetColor(EmissiveColorId, coreGlow * scale);
            entry.EdgeMat.SetColor(BaseColorId, edgeBase);
            entry.EdgeMat.SetColor(EmissiveColorId, edgeGlow * scale);
        }

        void CreateRisingColumn(ActiveSprite entry, Vector3 at)
        {
            float groundY = MarshMap.Height(at.x, at.z);
            Vector3 foot = new Vector3(at.x, Mathf.Max(0.02f, groundY), at.z);
            var col = new GameObject("Rising column " + entry.Id).transform;
            col.SetParent(root, false);
            col.position = foot;
            entry.ColumnRoot = col;

            // Two concentric soft tapered shafts opening upward into the fog.
            var innerGo = new GameObject("Inner beam");
            innerGo.transform.SetParent(col, false);
            innerGo.AddComponent<MeshFilter>().sharedMesh = beamInnerMesh;
            entry.InnerBeamRenderer = innerGo.AddComponent<MeshRenderer>();
            entry.InnerBeamRenderer.sharedMaterial = beamMat;
            entry.InnerBeamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            entry.InnerBeam = innerGo.transform;

            var outerGo = new GameObject("Outer beam");
            outerGo.transform.SetParent(col, false);
            outerGo.AddComponent<MeshFilter>().sharedMesh = beamOuterMesh;
            entry.OuterBeamRenderer = outerGo.AddComponent<MeshRenderer>();
            entry.OuterBeamRenderer.sharedMaterial = beamMat;
            entry.OuterBeamRenderer.shadowCastingMode = ShadowCastingMode.Off;
            entry.OuterBeam = outerGo.transform;

            // Bowing reeds in an organic ring around the column's foot.
            entry.BowReeds = new Transform[BowReedCount];
            entry.BowReedDirs = new Vector3[BowReedCount];
            Material reedMat = Materials.Get(Slot.Reed);
            for (int i = 0; i < BowReedCount; i++)
            {
                float a = (i + rng.Range(-0.22f, 0.22f)) * (Mathf.PI * 2f / BowReedCount);
                float dist = rng.Range(1.35f, 3.85f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var clump = new GameObject("Bowing reeds");
                clump.transform.SetParent(col, false);
                clump.transform.localPosition = dir * dist + Vector3.down * 0.14f;
                clump.transform.localScale = Vector3.one * rng.Range(0.85f, 1.25f);
                clump.AddComponent<MeshFilter>().sharedMesh = reedMesh;
                var mr = clump.AddComponent<MeshRenderer>();
                mr.sharedMaterial = reedMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                entry.BowReeds[i] = clump.transform;
                entry.BowReedDirs[i] = dir;
            }

            // Ash flecks falling upward in a serene spiral.
            entry.Ash = new AshFleck[AshCount];
            for (int i = 0; i < AshCount; i++)
            {
                var fleck = new GameObject("Rising ash");
                fleck.transform.SetParent(col, false);
                fleck.AddComponent<MeshFilter>().sharedMesh = ashMesh;
                var mr = fleck.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ashMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                entry.Ash[i] = new AshFleck
                {
                    Node = fleck.transform,
                    Renderer = mr,
                    Angle = rng.Range(0f, Mathf.PI * 2f),
                    Radius = rng.Range(0.28f, 2.35f),
                    Height = rng.Range(0.2f, 14f),
                    Speed = rng.Range(0.85f, 1.95f),
                    Spin = rng.Range(-1.4f, 1.4f),
                    Scale = rng.Range(0.65f, 1.55f),
                    Seed = rng.Range(0f, 10f)
                };
            }

            // Pale marsh moths drawn in from the dark reeds to flutter up the golden light column.
            entry.Moths = new Moth[MothCount];
            for (int i = 0; i < MothCount; i++)
            {
                var mothGo = new GameObject("Marsh moth " + (i + 1));
                mothGo.transform.SetParent(col, false);
                mothGo.AddComponent<MeshFilter>().sharedMesh = mothBodyMesh;
                var bmr = mothGo.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = mothMat;
                bmr.shadowCastingMode = ShadowCastingMode.Off;

                Transform MakeWing(string wName, Mesh mesh)
                {
                    var w = new GameObject(wName);
                    w.transform.SetParent(mothGo.transform, false);
                    w.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var wmr = w.AddComponent<MeshRenderer>();
                    wmr.sharedMaterial = mothMat;
                    wmr.shadowCastingMode = ShadowCastingMode.Off;
                    return w.transform;
                }

                float outerR = rng.Range(5.2f, 10.8f);
                float startH = rng.Range(0.55f, 2.2f);
                entry.Moths[i] = new Moth
                {
                    Root = mothGo.transform,
                    LeftWing = MakeWing("Left wing", mothWingLeftMesh),
                    RightWing = MakeWing("Right wing", mothWingRightMesh),
                    Angle = rng.Range(0f, Mathf.PI * 2f),
                    OuterRadius = outerR,
                    InnerRadius = rng.Range(0.45f, 1.85f),
                    Radius = outerR,
                    Height = startH,
                    TargetHeight = rng.Range(1.4f, 6.2f),
                    OrbitSpeed = (i % 2 == 0 ? 1f : -1f) * rng.Range(0.65f, 1.55f),
                    FlapRate = rng.Range(11f, 16.5f),
                    Phase = rng.Range(0f, Mathf.PI * 2f),
                    Scale = rng.Range(0.75f, 1.35f)
                };
            }

            // Expanding luminous rings on the water surface beneath the column.
            entry.Rings = new WaterRing[ColumnRingCount];
            for (int i = 0; i < ColumnRingCount; i++)
            {
                var ringGo = new GameObject("Water ring");
                ringGo.transform.SetParent(col, false);
                ringGo.AddComponent<MeshFilter>().sharedMesh = ringMesh;
                var mr = ringGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ringMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.enabled = false;
                entry.Rings[i] = new WaterRing { Node = ringGo.transform, Renderer = mr, Age = 10f, Life = 2.6f, MaxRadius = 5.4f };
            }
        }

        void UpdateRisingColumn(ActiveSprite entry, in FreedSprite fs, float dt, float open, float gold)
        {
            Vector3 colPos = entry.ColumnRoot.position;
            colPos.x = Mathf.Lerp(colPos.x, fs.Position.x, Mathf.Clamp01(dt * 2f));
            colPos.z = Mathf.Lerp(colPos.z, fs.Position.z, Mathf.Clamp01(dt * 2f));
            entry.ColumnRoot.position = colPos;

            float pulse = 0.90f + 0.10f * Mathf.Sin(fs.Age * 2.1f);
            float hScale = Mathf.Lerp(0.18f, 1f, open);
            float wScale = Mathf.Lerp(0.45f, 1f, open);
            entry.InnerBeam.localScale = new Vector3(wScale, hScale, wScale);
            entry.OuterBeam.localScale = new Vector3(wScale, hScale, wScale);
            entry.InnerBeam.localEulerAngles = new Vector3(0f, fs.Age * 7f, 0f);
            entry.OuterBeam.localEulerAngles = new Vector3(0f, -fs.Age * 4f, 0f);

            Color innerCol = Color.Lerp(new Color(1f, 0.70f, 0.30f, 0.44f), new Color(1f, 0.96f, 0.78f, 0.56f), gold);
            innerCol.a *= open * pulse;
            block.SetColor(UnlitColorId, innerCol);
            entry.InnerBeamRenderer.SetPropertyBlock(block);

            Color outerCol = Color.Lerp(new Color(1f, 0.62f, 0.24f, 0.20f), new Color(1f, 0.92f, 0.68f, 0.28f), gold);
            outerCol.a *= open * pulse;
            block.SetColor(UnlitColorId, outerCol);
            entry.OuterBeamRenderer.SetPropertyBlock(block);

            // Reeds bow gracefully outward away from the golden light column.
            float bowAngle = Mathf.SmoothStep(0f, 1f, open) * 48f;
            for (int i = 0; i < entry.BowReeds.Length; i++)
            {
                Vector3 dir = entry.BowReedDirs[i];
                float sway = Mathf.Sin(fs.Age * 1.4f + i * 0.9f) * 3.5f;
                Vector3 axis = Vector3.Cross(Vector3.up, dir);
                entry.BowReeds[i].localRotation = Quaternion.AngleAxis(bowAngle + sway, axis);
            }

            // Ash drifts upward in a quiet golden spiral.
            for (int i = 0; i < entry.Ash.Length; i++)
            {
                AshFleck f = entry.Ash[i];
                f.Height += f.Speed * dt;
                f.Angle += f.Spin * 0.35f * dt;
                if (f.Height > 16f) f.Height -= 15.8f;
                float hNorm = f.Height / 16f;
                float r = f.Radius * (0.75f + hNorm * 0.95f);
                f.Node.localPosition = new Vector3(Mathf.Cos(f.Angle) * r, f.Height, Mathf.Sin(f.Angle) * r);
                f.Node.localEulerAngles = new Vector3(fs.Age * 45f + f.Seed * 30f, f.Angle * Mathf.Rad2Deg, fs.Age * 32f);
                float vis = Mathf.Clamp01(hNorm * 6f) * Mathf.Clamp01((1f - hNorm) * 4f) * open;
                f.Node.localScale = Vector3.one * (f.Scale * Mathf.Max(0.01f, vis));
                f.Renderer.enabled = vis > 0.03f;
            }

            // Marsh moths spiral inward from the dark perimeter and flutter upward inside the golden light column.
            for (int i = 0; i < entry.Moths.Length; i++)
            {
                Moth m = entry.Moths[i];
                bool show = open > 0.04f;
                if (m.Root.gameObject.activeSelf != show) m.Root.gameObject.SetActive(show);
                if (!show) continue;
                float drawIn = Mathf.Clamp01(entry.AscendTime / 3.8f);
                float targetR = Mathf.Lerp(m.OuterRadius, m.InnerRadius, SmoothRange(0f, 1f, drawIn)) + Mathf.Sin(fs.Age * 2.1f + m.Phase) * 0.25f;
                m.Radius = dt > 0f ? Mathf.Lerp(m.Radius, targetR, 1f - Mathf.Exp(-dt * 1.4f)) : targetR;
                m.Angle += m.OrbitSpeed * dt;
                float wantH = Mathf.Lerp(m.Height, m.TargetHeight + Mathf.Sin(fs.Age * 1.3f + m.Phase) * 0.55f, Mathf.Clamp01(dt * 0.65f));
                m.Height = dt > 0f ? wantH : Mathf.Lerp(m.Height, m.TargetHeight, drawIn);
                float flutterY = Mathf.Sin(fs.Age * 5.2f + m.Phase) * 0.08f;
                Vector3 pos = new Vector3(Mathf.Cos(m.Angle) * m.Radius, m.Height + flutterY, Mathf.Sin(m.Angle) * m.Radius);
                float yaw = (-m.Angle * Mathf.Rad2Deg) + (m.OrbitSpeed >= 0f ? 0f : 180f);
                m.Root.localPosition = pos;
                m.Root.localEulerAngles = new Vector3(Mathf.Sin(fs.Age * 3.1f + m.Phase) * 14f - 10f, yaw, Mathf.Sin(fs.Age * 2.7f + m.Phase) * 18f);
                m.Root.localScale = Vector3.one * (m.Scale * Mathf.Clamp01(open * 1.6f));
                float flap = Mathf.Sin(fs.Age * m.FlapRate * Mathf.PI * 2f + m.Phase) * 54f;
                m.LeftWing.localEulerAngles = new Vector3(0f, 0f, flap);
                m.RightWing.localEulerAngles = new Vector3(0f, 0f, -flap);
            }

            // Rings spread steadily outward on the water surface.
            entry.RippleTimer -= dt;
            if (entry.RippleTimer <= 0f && open > 0.15f)
            {
                entry.RippleTimer = 0.55f;
                ripples?.Add(new Vector3(colPos.x, 0.05f, colPos.z), 5.2f, 0.95f * open);
                WaterRing ring = entry.Rings[entry.NextRing++ % entry.Rings.Length];
                ring.Age = 0f;
                ring.Life = 2.6f;
                ring.MaxRadius = 5.4f;
            }
            for (int i = 0; i < entry.Rings.Length; i++)
            {
                WaterRing ring = entry.Rings[i];
                ring.Age += dt;
                bool show = ring.Age >= 0f && ring.Age < ring.Life && open > 0.05f;
                ring.Renderer.enabled = show;
                if (!show) continue;
                float t = ring.Age / ring.Life;
                float rad = Mathf.Lerp(0.45f, ring.MaxRadius, 1f - (1f - t) * (1f - t));
                ring.Node.localPosition = new Vector3(0f, 0.07f - colPos.y, 0f);
                ring.Node.localScale = new Vector3(rad, 1f, rad);
                Color rc = new Color(1f, 0.94f, 0.74f, 0.52f * open * Mathf.Clamp01(t * 7f) * (1f - t) * (1f - t));
                block.SetColor(UnlitColorId, rc);
                ring.Renderer.SetPropertyBlock(block);
            }
        }

        void InitHandprintPool()
        {
            var holder = new GameObject("Burning handprints").transform;
            holder.SetParent(root, false);
            for (int i = 0; i < MaxHandprints; i++)
            {
                var go = new GameObject("Handprint " + (i + 1));
                go.transform.SetParent(holder, false);
                go.AddComponent<MeshFilter>().sharedMesh = handprintMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = handprintMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.enabled = false;
                handprints[i] = new Handprint { Node = go.transform, Renderer = mr, Age = HandprintLife, Scale = 1f, Active = false };
            }
        }

        bool TryStampHandprint(Vector3 spritePos, float spriteSize)
        {
            if (!seenAnyTreeCache)
            {
                seenAnyTreeCache = true;
                foreach (MarshMap.Spot spot in MarshMap.Trees())
                    marshTreeSurfaces.Add(new SurfaceEntry { Center = spot.Position + Vector3.up * 1.9f, Normal = Vector3.up, Radius = 0.72f * spot.Size, IsBark = true });
            }

            float bestDist = 7.5f;
            Vector3 stampPos = Vector3.zero, stampNormal = Vector3.forward;
            bool found = false;

            // Check explicitly registered bark/stone surfaces (machines, stage props, carved stones).
            for (int i = 0; i < surfaces.Count; i++)
            {
                SurfaceEntry s = surfaces[i];
                Vector3 toSprite = spritePos - s.Center;
                float d = toSprite.magnitude;
                if (d >= bestDist) continue;
                bestDist = d;
                Vector3 flat = new Vector3(toSprite.x, 0f, toSprite.z);
                Vector3 n = s.IsBark && flat.sqrMagnitude > 0.01f ? flat.normalized : s.Normal;
                stampPos = s.Center + n * (s.Radius + 0.03f) + new Vector3(0f, rng.Range(-0.22f, 0.35f), 0f);
                stampNormal = n;
                found = true;
            }

            // Also check drowned tree trunks across the marsh.
            for (int i = 0; i < marshTreeSurfaces.Count; i++)
            {
                SurfaceEntry s = marshTreeSurfaces[i];
                Vector3 delta = spritePos - s.Center;
                float d = Mathf.Sqrt(delta.x * delta.x + delta.z * delta.z);
                if (d >= bestDist) continue;
                bestDist = d;
                Vector3 n = d > 0.01f ? new Vector3(delta.x / d, 0f, delta.z / d) : Vector3.forward;
                float y = Mathf.Clamp(spritePos.y + rng.Range(-0.3f, 0.3f), 0.7f, 2.8f);
                stampPos = new Vector3(s.Center.x, y, s.Center.z) + n * (s.Radius + 0.03f);
                stampNormal = n;
                found = true;
            }

            if (!found) return false;
            Handprint hp = handprints[nextHandprint++ % MaxHandprints];
            hp.Active = true;
            hp.Age = 0f;
            hp.Scale = Mathf.Clamp(spriteSize, 0.85f, 1.55f) * rng.Range(0.95f, 1.25f);
            hp.Node.position = stampPos;
            hp.Node.rotation = Quaternion.LookRotation(stampNormal, Vector3.up) * Quaternion.Euler(0f, 0f, rng.Range(-28f, 28f));
            hp.Node.localScale = Vector3.one * hp.Scale;
            hp.Renderer.enabled = true;
            return true;
        }

        void TickHandprints(float dt)
        {
            for (int i = 0; i < handprints.Length; i++)
            {
                Handprint hp = handprints[i];
                if (!hp.Active) continue;
                hp.Age += dt;
                if (hp.Age >= HandprintLife)
                {
                    hp.Active = false;
                    hp.Renderer.enabled = false;
                    continue;
                }
                float t = hp.Age / HandprintLife;
                // White-hot fresh burn -> blazing crimson -> dying dark ember, fading over exact 10 seconds.
                Color col = t < 0.18f
                    ? Color.Lerp(new Color(2.4f, 1.85f, 1.45f, 1f), new Color(1.9f, 0.24f, 0.05f, 0.96f), t / 0.18f)
                    : Color.Lerp(new Color(1.9f, 0.24f, 0.05f, 0.96f), new Color(0.28f, 0.02f, 0.01f, 0f), (t - 0.18f) / 0.82f);
                col.a = Mathf.Clamp01(1f - t * t);
                block.SetColor(UnlitColorId, col);
                hp.Renderer.SetPropertyBlock(block);
            }
        }

        MachineEntry FindNearestMachine(Vector3 point, float maxDist, MachineEntry exclude = null)
        {
            MachineEntry best = null;
            float bestD = maxDist;
            for (int i = 0; i < machines.Count; i++)
            {
                MachineEntry m = machines[i];
                if (m == exclude || m.Root == null) continue;
                Vector3 cageWorld = m.Root.TransformPoint(m.CageLocal * m.Scale);
                float d = Vector3.Distance(point, cageWorld);
                if (d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        static AudioClip MakeClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, SpriteVoices.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        /// <summary>Open-ended flared column using Surface() so UVs run cleanly 0..1 vertically with zero end-caps or horizontal banding.</summary>
        static Shape BuildColumnShape(float bottomRadius, float topRadius, float height, int sides)
        {
            var s = new Shape();
            s.Surface(sides, 14, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float r = Mathf.Lerp(bottomRadius, topRadius, Mathf.Pow(v, 1.35f));
                return new Vector3(Mathf.Cos(a) * r, height * v, Mathf.Sin(a) * r);
            }, new Vector3(0f, height * 0.5f, 0f), null, 1f, 1f);
            return s;
        }

        static Shape BuildHaloShape(float radius) => new Shape().Card(Vector3.zero, Vector3.right * radius, Vector3.up * radius);

        static Shape BuildAshShape()
        {
            var s = new Shape();
            s.Blade(Vector3.zero, new Vector3(0.010f, 0f, 0.005f), 0.052f, 0.011f, 0.4f);
            return s;
        }

        static Shape BuildMothBodyShape()
        {
            var s = new Shape();
            s.Sweep(new[] { new Vector3(0f, 0f, -0.028f), Vector3.zero, new Vector3(0f, 0.002f, 0.024f) },
                new[] { new Vector2(0.004f, 0.004f), new Vector2(0.008f, 0.007f), new Vector2(0.005f, 0.005f) },
                Vector3.right, 6, 1f);
            return s;
        }

        /// <summary>Sculpted pale lunar marsh moth wing (forewing + trailing hindwing) hinged at the thorax.</summary>
        static Shape BuildMothWingShape(float side)
        {
            var s = new Shape();
            // Swept forewing + graceful lower hindwing lobe.
            s.Leaf(new Vector3(side * 0.004f, 0f, 0.006f), new Vector3(side * 0.94f, 0.14f, 0.30f), Vector3.up, 0.088f, 0.054f, 0.08f);
            s.Leaf(new Vector3(side * 0.004f, 0f, -0.008f), new Vector3(side * 0.72f, -0.05f, -0.68f), Vector3.up, 0.068f, 0.042f, -0.06f);
            return s;
        }

        static Shape BuildBowingReedClump()
        {
            var s = new Shape();
            var r = new Rng(511);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, d = r.Range(0.05f, 0.28f);
                Vector3 rootPos = new Vector3(Mathf.Cos(a) * d, 0f, Mathf.Sin(a) * d);
                Vector3 lean = new Vector3(Mathf.Cos(a) * 0.25f + r.Signed() * 0.15f, 0f, Mathf.Sin(a) * 0.25f + r.Signed() * 0.15f);
                s.Blade(rootPos, lean, r.Range(1.2f, 2.15f), r.Range(0.032f, 0.058f), r.Range(0f, 3.14f));
            }
            return s;
        }

        /// <summary>Vertical light column texture: luminous mist striations, soft fade at foot and top into fog.</summary>
        static Texture2D BeamTexture()
        {
            const int w = 128, h = 256;
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = y / (h - 1f);
                float vert = SmoothRange(0f, 0.10f, v) * SmoothRange(1f, 0.20f, v);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float streak = 0.60f + 0.40f * Noise.Tiling(u * 8f, v * 2.2f, 8, 21);
                    float fine = 0.78f + 0.22f * Noise.Tiling(u * 21f, v * 5.5f, 21, 37);
                    float a = Mathf.Clamp01(vert * streak * fine);
                    pixels[y * w + x] = new Color32(255, 246, 208, (byte)(a * 255f));
                }
            }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = "rising beam", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        static Texture2D HaloTexture()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    float r2 = u * u + v * v;
                    float angle = Mathf.Atan2(v, u);
                    float rays = 0.82f + 0.18f * Mathf.Sin(angle * 7f) * Mathf.Cos(angle * 11f + 0.8f);
                    float core = Mathf.Exp(-r2 * 6.5f) + 0.35f * Mathf.Exp(-r2 * 2.6f) * rays;
                    float edge = SmoothRange(1.0f, 0.55f, Mathf.Sqrt(r2));
                    float a = Mathf.Clamp01(core * edge);
                    pixels[y * size + x] = new Color32(255, (byte)(Mathf.Lerp(145f, 245f, a)), (byte)(Mathf.Lerp(45f, 195f, a * a)), (byte)(a * 255f));
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "burst halo", wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        static Texture2D RingTexture()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float ring = Mathf.Exp(-Mathf.Pow((r - 0.86f) / 0.022f, 2f)) + 0.38f * Mathf.Exp(-Mathf.Pow((r - 0.68f) / 0.020f, 2f));
                    float broken = 0.65f + 0.35f * Noise.Fbm(u * 4.5f + 3f, v * 4.5f + 3f, 2f, 2);
                    pixels[y * size + x] = new Color32(255, 244, 206, (byte)(Mathf.Clamp01(ring * broken * 0.72f) * 255f));
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "rising ring", wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }

        /// <summary>Procedural 5-finger burning handprint with a hot palm core and splayed charred claws against transparent edges.</summary>
        public static Texture2D HandprintTexture()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            Vector2[] bases = { new Vector2(-0.34f, -0.18f), new Vector2(-0.22f, 0.12f), new Vector2(-0.04f, 0.18f), new Vector2(0.15f, 0.14f), new Vector2(0.30f, 0.04f) };
            Vector2[] tips = { new Vector2(-0.74f, 0.16f), new Vector2(-0.44f, 0.72f), new Vector2(-0.05f, 0.86f), new Vector2(0.28f, 0.74f), new Vector2(0.58f, 0.48f) };
            float[] widths = { 0.095f, 0.068f, 0.070f, 0.064f, 0.056f };

            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f;
                    float v = y / (size - 1f) * 2f - 1f;
                    float palmDist = Mathf.Sqrt(Mathf.Pow(u / 0.32f, 2f) + Mathf.Pow((v + 0.18f) / 0.34f, 2f));
                    float shape = SmoothRange(1.18f, 0.60f, palmDist);

                    for (int f = 0; f < 5; f++)
                    {
                        Vector2 ab = tips[f] - bases[f];
                        float proj = Mathf.Clamp01(Vector2.Dot(new Vector2(u, v) - bases[f], ab) / ab.sqrMagnitude);
                        Vector2 closest = bases[f] + ab * proj;
                        float d = Vector2.Distance(new Vector2(u, v), closest);
                        float rad = Mathf.Lerp(widths[f] * 1.12f, widths[f] * 0.48f, proj);
                        float finger = SmoothRange(rad * 1.38f, rad * 0.45f, d);
                        shape = Mathf.Max(shape, finger);
                    }
                    float charNoise = 0.75f + 0.40f * Noise.Fbm(u * 5.2f + 11f, v * 5.2f + 7f, 4f, 3);
                    float alpha = Mathf.Clamp01(shape * charNoise);
                    float hot = SmoothRange(0.35f, 0.90f, shape);
                    byte r = (byte)(Mathf.Clamp01(Mathf.Lerp(0.95f, 1f, hot)) * 255f);
                    byte g = (byte)(Mathf.Clamp01(Mathf.Lerp(0.10f, 0.85f, hot)) * 255f);
                    byte b = (byte)(Mathf.Clamp01(Mathf.Lerp(0.02f, 0.58f, hot * hot)) * 255f);
                    pixels[y * size + x] = new Color32(r, g, b, (byte)(alpha * 255f));
                }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "burning handprint", wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(pixels);
            tex.Apply(true, true);
            return tex;
        }
    }
}
