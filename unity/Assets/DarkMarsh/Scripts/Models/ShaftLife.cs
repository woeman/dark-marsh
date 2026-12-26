using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Living and moving visual elements of the Shaft: thin waterfall curtain over the rim lip,
    /// gleaming falling water drop streams, 240 still Wax Chapel candle flames, and the three-layer
    /// ordered city street lights.
    /// </summary>
    public static class ShaftLife
    {
        public const int DropStreamCount = 54;
        public const int CityLightCount = 120;
        public const int RainCount = 64;
        public const float RainTopY = 20f;
        public const float RainVanishY = -62f;
        public const int WingedCount = 11;
        public const float WingedOrbitY = -80f;

        /// <summary>One pale many-winged creature rig slice (body + left/right triple-wing banks).</summary>
        public readonly struct WingedThing
        {
            public readonly Part Body, LeftWings, RightWings;
            public WingedThing(Part body, Part leftWings, Part rightWings) { Body = body; LeftWings = leftWings; RightWings = rightWings; }
        }

        /// <summary>Builds the thin delicate ring of marsh water spilling over the sinkhole lip and breaking into slender streams.</summary>
        public static void BuildWaterLip(Part waterLip)
        {
            const int slices = 72, rows = 6;
            // Short, delicate translucent water lip curling 2.6 m over the stone edge before breaking into fine falling threads!
            waterLip[Slot.Glass].Surface(slices, rows, true, (u, v) =>
            {
                float rad = u * Mathf.PI * 2f;
                float rim = ShaftMap.RimRadius(rad);
                float wave = 0.65f + 0.35f * Mathf.Sin(u * Mathf.PI * 38f) * Mathf.Cos(u * Mathf.PI * 14f);
                float fall = v * v * 2.6f * wave;
                float inward = Mathf.Lerp(-0.25f, 0.72f, Mathf.Pow(v, 0.65f));
                float r = rim - inward;
                return new Vector3(Mathf.Cos(rad) * r, -0.02f - fall, Mathf.Sin(rad) * r);
            }, Vector3.zero, p =>
            {
                float deg = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
                return Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) > 11f;
            }, 24f, 1.5f);

            // Sixty fine glistening water threads pouring over the edge and breaking into spray down the Shaft.
            var rng = new Rng(8100);
            for (int i = 0; i < 60; i++)
            {
                float deg = i * 6f + rng.Signed() * 2f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) < 12f) continue;
                float rad = deg * Mathf.Deg2Rad;
                float r = ShaftMap.RimRadius(rad) - rng.Range(0.55f, 1.15f);
                float dropLen = rng.Range(10f, 36f);
                Vector3 top = new Vector3(Mathf.Cos(rad) * r, -0.35f, Mathf.Sin(rad) * r);
                Vector3 bot = new Vector3(Mathf.Cos(rad) * (r - 0.65f), -0.35f - dropLen, Mathf.Sin(rad) * (r - 0.65f));
                waterLip[Slot.Glass].Tube(new[] { top, Vector3.Lerp(top, bot, 0.5f), bot }, new[] { 0.026f, 0.014f, 0.005f }, 4);
            }
            // Extra shimmering curtain of falling water threads directly across the mouth of the hidden Southwest camp (-120 deg).
            for (int i = 0; i < 16; i++)
            {
                float deg = ShaftMap.CampDeg + Mathf.Lerp(-9.5f, 9.5f, i / 15f) + rng.Signed() * 0.35f;
                float rad = deg * Mathf.Deg2Rad;
                float r = ShaftMap.RimRadius(rad) - 0.85f;
                Vector3 top = new Vector3(Mathf.Cos(rad) * r, -0.15f, Mathf.Sin(rad) * r);
                Vector3 bot = new Vector3(Mathf.Cos(rad) * (r - 0.35f), -12.5f - rng.Range(0f, 8f), Mathf.Sin(rad) * (r - 0.35f));
                waterLip[Slot.Glass].Tube(new[] { top, Vector3.Lerp(top, bot, 0.5f), bot }, new[] { 0.028f, 0.018f, 0.006f }, 4);
            }
        }

        /// <summary>Builds a bank of elongated gleaming water droplets that fall slowly through the violet light.</summary>
        public static Part[] BuildFallingDrops(Rig rig, Part root)
        {
            var drops = new Part[DropStreamCount];
            var rng = new Rng(8200);
            for (int i = 0; i < DropStreamCount; i++)
            {
                Part p = drops[i] = rig.Add("ShaftWaterDrop " + i, root, Vector3.zero);
                // Each falling stream part carries a vertical cluster of 4 elongated gleaming teardrop beads.
                for (int k = 0; k < 4; k++)
                {
                    Vector3 offset = new Vector3(rng.Signed() * 0.45f, -k * rng.Range(3.2f, 6.5f), rng.Signed() * 0.45f);
                    float len = rng.Range(0.32f, 0.72f);
                    float w = rng.Range(0.025f, 0.048f);
                    p[Slot.Glass].Blob(offset, new Vector3(w, len, w), 0f, 0, 4, 5);
                }
            }
            return drops;
        }

        /// <summary>Updates falling water drop positions; drops drift ~135 m down over ~9 seconds before resetting to the lip.</summary>
        public static void PoseFallingDrops(Part[] drops, float time)
        {
            if (drops == null) return;
            for (int i = 0; i < drops.Length; i++)
            {
                float seed = i * 0.618034f;
                float deg = (i * (360f / drops.Length) + 17f) % 360f;
                float rad = deg * Mathf.Deg2Rad;
                float period = 8.2f + (i % 7) * 0.55f;
                float phase = ((time / period) + seed) % 1f;
                // Terminal-velocity viscous fall curve: accelerates smoothly over top 15 m then drifts slowly into the haze.
                float fall = Mathf.Pow(phase, 1.32f) * 132f;
                float driftIn = 0.9f + phase * 1.4f + Mathf.Sin(time * 0.4f + i) * 0.25f;
                float r = ShaftMap.RimRadius(rad) - driftIn;
                drops[i].Position = new Vector3(Mathf.Cos(rad) * r, -1.2f - fall, Mathf.Sin(rad) * r);
            }
        }

        /// <summary>Builds all 240 still candle flames as individually hideable Parts above the Wax Chapel candles.</summary>
        public static Part[] BuildChapelFlames(Rig rig, Part chapelRoot)
        {
            Vector3[] tips = ShaftMap.ChapelCandles();
            var flames = new Part[tips.Length];
            for (int i = 0; i < tips.Length; i++)
            {
                Part f = flames[i] = rig.Add("ChapelFlame " + i, chapelRoot, tips[i] + Vector3.up * 0.068f);
                // Crisp, slender, utterly still teardrop flame (no flicker).
                f[Slot.Lantern].Blob(Vector3.zero, new Vector3(0.024f, 0.068f, 0.024f), 0f, 0, 4, 5);
            }
            return flames;
        }

        /// <summary>Builds the 120 crisp ordered moving street-light carriers across the three city depth layers.</summary>
        public static Part[] BuildCityLights(Rig rig, Part cityRoot)
        {
            var lights = new Part[CityLightCount];
            for (int i = 0; i < CityLightCount; i++)
            {
                Part l = lights[i] = rig.Add("CityLight " + i, cityRoot, Vector3.zero);
                // Crisp dainty living processional lanterns (smooth spheres, never chunky glowing hexagons).
                float size = i < 24 ? 0.24f : i < 84 ? 0.34f : 0.44f;
                l[Slot.Lantern].Blob(Vector3.zero, new Vector3(size, size * 0.72f, size), 0f, 0, 6, 10);
            }
            return lights;
        }

        /// <summary>Computes the exact position of city processional light index i at simulation street clock t.</summary>
        public static Vector3 CityLightPosition(int index, float streetClock)
        {
            // Layer 1 (0..23): 24 lights gliding steadily in pairs along the three upper sky-viaduct bridges (Y ~ -103.5 m).
            if (index < 24)
            {
                int bridge = index / 8;
                int slot = index % 8;
                float angle = (bridge == 0 ? 18f : bridge == 1 ? 134f : 252f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                float offset = bridge == 0 ? 9.5f : bridge == 1 ? -9.5f : 10.2f;
                float lane = (slot % 2 == 0 ? 0.85f : -0.85f);
                float u = ((slot / 8f) + streetClock * 0.018f * (bridge % 2 == 0 ? 1f : -1f)) % 1f;
                if (u < 0f) u += 1f;
                float along = Mathf.Lerp(-36f, 36f, u);
                return dir * along + perp * (offset + lane) + Vector3.up * (ShaftMap.CityLayer1Y + 2.45f);
            }

            // Layer 2 (24..83): 60 lights marching in exact geometric cadence along two concentric ring avenues & 6 radiating streets.
            if (index < 84)
            {
                int k = index - 24;
                if (k < 24)
                {
                    float a = (k / 24f + streetClock * 0.012f) * Mathf.PI * 2f;
                    float laneR = 12.2f + (k % 2 == 0 ? 0.6f : -0.6f);
                    return new Vector3(Mathf.Cos(a) * laneR, ShaftMap.CityLayer2Y + 1.55f, Mathf.Sin(a) * laneR);
                }
                if (k < 42)
                {
                    float a = ((k - 24) / 18f - streetClock * 0.0085f) * Mathf.PI * 2f;
                    return new Vector3(Mathf.Cos(a) * 25.5f, ShaftMap.CityLayer2Y + 1.55f, Mathf.Sin(a) * 25.5f);
                }
                int spoke = (k - 42) / 3;
                int sub = (k - 42) % 3;
                float sa = (spoke * 60f + 30f) * Mathf.Deg2Rad;
                float u = (sub / 3f + streetClock * 0.016f * (spoke % 2 == 0 ? 1f : -1f)) % 1f;
                if (u < 0f) u += 1f;
                float dist = Mathf.Lerp(9.5f, 44f, u);
                return new Vector3(Mathf.Cos(sa) * dist, ShaftMap.CityLayer2Y + 1.65f, Mathf.Sin(sa) * dist);
            }

            // Layer 3 (84..119): 36 distant lights gliding along the deep abyssal bioluminescent canals (Y ~ -169 m).
            int d = index - 84;
            if (d < 18)
            {
                float a = (d / 18f + streetClock * 0.009f) * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(a) * 18.2f, ShaftMap.CityLayer3Y + 2.2f, Mathf.Sin(a) * 18.2f);
            }
            float a2 = ((d - 18) / 18f - streetClock * 0.0065f) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(a2) * 34.5f, ShaftMap.CityLayer3Y + 2.2f, Mathf.Sin(a2) * 34.5f);
        }

        /// <summary>Updates all 120 city light carrier Parts from the story's current street clock.</summary>
        public static void PoseCityLights(Part[] lights, float streetClock)
        {
            if (lights == null) return;
            for (int i = 0; i < lights.Length; i++)
                lights[i].Position = CityLightPosition(i, streetClock);
        }

        /// <summary>Builds slender raindrop streak clusters that fall from the grey sky above and evaporate high above the city.</summary>
        public static Part[] BuildRain(Rig rig, Part root)
        {
            var rain = new Part[RainCount];
            var rng = new Rng(8400);
            for (int i = 0; i < RainCount; i++)
            {
                Part p = rain[i] = rig.Add("ShaftRain " + i, root, Vector3.zero);
                p.Euler = new Vector3(4.5f, 0f, -6.0f);
                for (int k = 0; k < 4; k++)
                {
                    Vector3 off = new Vector3(rng.Signed() * 1.4f, -k * rng.Range(1.4f, 3.1f), rng.Signed() * 1.4f);
                    float len = rng.Range(0.45f, 0.92f);
                    p[Slot.Glass].Blob(off, new Vector3(0.011f, len, 0.011f), 0f, 0, 3, 4);
                }
            }
            return rain;
        }

        /// <summary>
        /// Moves rain streaks downward from the overcast sky past the hunter; interior Shaft rain slows in the dry
        /// violet updraft and vanishes cleanly above Y = -62 m so it never reaches the city or bottom.
        /// </summary>
        public static void PoseRain(Part[] rain, float time)
        {
            if (rain == null) return;
            for (int i = 0; i < rain.Length; i++)
            {
                bool onMarsh = i < 24;
                float seed = (i * 0.754877f) % 1f;
                float angle = (i * 2.399963f) % (Mathf.PI * 2f);
                float r = onMarsh
                    ? Mathf.Lerp(17.8f, 35.0f, (i % 12) / 11f)
                    : Mathf.Lerp(1.6f, 15.0f, Mathf.Sqrt(((i - 24) + 0.5f) / 40f));
                float period = onMarsh ? 1.45f + (i % 5) * 0.14f : 4.8f + (i % 7) * 0.32f;
                float phase = ((time / period) + seed) % 1f;
                if (phase < 0f) phase += 1f;

                float y;
                bool vanished;
                if (onMarsh)
                {
                    y = Mathf.Lerp(RainTopY, 0.2f, phase);
                    vanished = false;
                }
                else
                {
                    // Decelerates slightly as it meets the warm rising Shaft mist and evaporates completely before RainVanishY.
                    float dropFrac = 1f - Mathf.Pow(1f - phase, 1.38f);
                    y = Mathf.Lerp(RainTopY, RainVanishY + 2f, dropFrac);
                    vanished = phase > 0.88f || y <= RainVanishY + 4f;
                }

                float drift = (RainTopY - y) * 0.055f;
                float x = Mathf.Cos(angle) * r + drift;
                float z = Mathf.Sin(angle) * r - drift * 0.45f;
                // Keep interior rain strictly inside the Shaft throat.
                if (!onMarsh)
                {
                    float rr = Mathf.Sqrt(x * x + z * z);
                    if (rr > 15.2f) { float s = 15.2f / rr; x *= s; z *= s; }
                }
                rain[i].Position = new Vector3(x, y, z);
                rain[i].Hidden = vanished;
            }
        }

        /// <summary>
        /// Builds 11 delicate smaller pale creatures with gaunt sculpted moth-seraph bodies, dim bioluminescent chest organs,
        /// and six thin veined translucent wings (broad arched fore-wings, curved mid-wings, long swallowtail hind-wings).
        /// </summary>
        public static WingedThing[] BuildWingedFlock(Rig rig, Part root)
        {
            var flock = new WingedThing[WingedCount];
            var rng = new Rng(8600);
            for (int i = 0; i < WingedCount; i++)
            {
                // Small and delicate against the 34 m abyssal city (~1.2 to 1.7 m wingspan).
                float scale = rng.Range(0.32f, 0.46f);
                Part body = rig.Add("ShaftWinged " + i, root, Vector3.zero);
                Part left = rig.Add("ShaftWingedLeft " + i, body, Vector3.zero);
                Part right = rig.Add("ShaftWingedRight " + i, body, Vector3.zero);

                // Pronounced gaunt eldritch body: sculpted head, arched thorax ribcage, long slender segmented abdomen & trailing tails!
                Vector3[] spine =
                {
                    new Vector3(0f, 0.06f, 0.98f) * scale,
                    new Vector3(0f, 0.14f, 0.58f) * scale,
                    new Vector3(0f, 0.16f, 0.14f) * scale,
                    new Vector3(0f, 0.06f, -0.34f) * scale,
                    new Vector3(0f, -0.04f, -0.96f) * scale,
                    new Vector3(0f, -0.14f, -1.72f) * scale,
                    new Vector3(0f, -0.24f, -2.55f) * scale
                };
                body[Slot.OldBone].Sweep(spine, new[]
                {
                    new Vector2(0.072f, 0.066f) * scale,
                    new Vector2(0.145f, 0.118f) * scale,
                    new Vector2(0.175f, 0.138f) * scale,
                    new Vector2(0.110f, 0.095f) * scale,
                    new Vector2(0.082f, 0.070f) * scale,
                    new Vector2(0.046f, 0.040f) * scale,
                    new Vector2(0.014f, 0.014f) * scale
                }, Vector3.right, 8, 1.4f);

                // Distinct crested pale head with dark eye hollows and long sweeping moth antennae.
                body[Slot.OldBone].Blob(new Vector3(0f, 0.07f, 1.04f) * scale, new Vector3(0.105f, 0.085f, 0.155f) * scale, 0.08f, i + 1, 6, 8);
                for (int s = -1; s <= 1; s += 2)
                {
                    body[Slot.Pupil].Blob(new Vector3(s * 0.062f, 0.085f, 1.10f) * scale, new Vector3(0.028f, 0.026f, 0.032f) * scale, 0f, 0, 4, 6);
                    body[Slot.OldBone].Tube(new[]
                    {
                        new Vector3(s * 0.042f, 0.11f, 1.12f) * scale,
                        new Vector3(s * 0.18f, 0.22f, 1.36f) * scale,
                        new Vector3(s * 0.34f, 0.16f, 1.56f) * scale
                    }, new[] { 0.022f * scale, 0.014f * scale, 0.005f * scale }, 4);
                    // External curved ribs cradling the dim glowing chest organ.
                    for (int r = 0; r < 4; r++)
                    {
                        float rz = (0.46f - r * 0.22f) * scale;
                        body[Slot.OldBone].Tube(new[]
                        {
                            new Vector3(s * 0.05f * scale, 0.16f * scale, rz),
                            new Vector3(s * 0.20f * scale, 0.05f * scale, rz - 0.05f * scale),
                            new Vector3(s * 0.07f * scale, -0.07f * scale, rz - 0.08f * scale)
                        }, new[] { 0.020f * scale, 0.016f * scale, 0.012f * scale }, 4);
                    }
                    // Long twin trailing moth-tail filaments.
                    body[Slot.OldBone].Tube(new[]
                    {
                        new Vector3(s * 0.06f, -0.06f, -0.96f) * scale,
                        new Vector3(s * 0.22f, -0.16f, -1.85f) * scale,
                        new Vector3(s * 0.14f, -0.28f, -2.85f) * scale
                    }, new[] { 0.022f * scale, 0.013f * scale, 0.005f * scale }, 4);
                }

                // Dim soft pale-lavender bioluminescent glow nestled inside the dark thorax ribcage & subtle abdomen lantern!
                body[Slot.Sprite].Blob(new Vector3(0f, 0.01f, 0.18f) * scale, new Vector3(0.118f, 0.098f, 0.30f) * scale, 0.06f, i + 7, 6, 8);
                body[Slot.Sprite].Blob(new Vector3(0f, -0.02f, -0.34f) * scale, new Vector3(0.062f, 0.055f, 0.16f) * scale, 0.06f, i + 19, 5, 7);

                // THREE TIERED PAIRS OF ORGANIC, ROUNDED, VEINED MOTH-SERAPH WINGS (NEVER pointy star/palm leaves!).
                BuildTripleWings(left, -1f, scale);
                BuildTripleWings(right, 1f, scale);
                flock[i] = new WingedThing(body, left, right);
            }
            return flock;
        }

        static void BuildTripleWings(Part bank, float side, float scale)
        {
            // Distinctly tiered wing silhouette: broad rounded lunar fore-wings, softer mid-wings, slender sweeping swallowtail hind-wings!
            float[] rootZ = { 0.50f, 0.06f, -0.38f };
            float[] spanX = { 1.72f, 1.24f, 0.76f };
            float[] sweepZ = { 0.34f, -0.28f, -1.22f };
            float[] dihedralY = { 0.24f, 0.05f, -0.14f };
            float[] chord = { 0.78f, 0.50f, 0.42f };

            for (int w = 0; w < 3; w++)
            {
                float rz = rootZ[w] * scale, sx = spanX[w] * scale, sz = sweepZ[w] * scale, dy = dihedralY[w] * scale, ch = chord[w] * scale;

                Vector3 WingPoint(float u, float v)
                {
                    // Rounded organic wingtip: slight x curve near u=1 so wings have gentle curved moth apexes instead of sharp needles!
                    float tipCurve = 1f - 0.12f * v * u * u;
                    float x = side * Mathf.Lerp(0.11f * scale, sx * tipCurve, u);
                    float bowLead = Mathf.Sin(Mathf.Pow(u, 0.78f) * Mathf.PI) * 0.24f * scale * (w == 0 ? 1.15f : 0.75f);
                    float leadZ = rz + sz * Mathf.Pow(u, 1.12f) + bowLead;
                    // Full broad rounded moth lobe (wide through mid-outer wing, smoothly rounded tip at u=1).
                    float lobe = Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI), 0.58f);
                    float outerFull = 0.62f + 0.58f * Mathf.Sin(u * Mathf.PI * 0.85f);
                    float scallop = 1f - 0.08f * Mathf.Pow(Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)), 2f);
                    float trail = ch * lobe * outerFull * scallop;
                    float z = leadZ - v * trail;
                    float archY = Mathf.Sin(u * Mathf.PI) * 0.12f * scale - v * v * 0.07f * scale;
                    float y = dy * u + archY;
                    return new Vector3(x, y, z);
                }

                // 1. Curved dark-bone leading costa vein & trailing margin frame.
                var leadPath = new Vector3[8];
                for (int k = 0; k <= 7; k++) leadPath[k] = WingPoint(k / 7f, 0f);
                bank[Slot.OldBone].Tube(leadPath, Curve.Taper(8, 0.028f * scale, 0.007f * scale), 4);

                // 2. Five crisp branching radial wing-veins sweeping from the thorax & costa across the translucent wing!
                float[] veinStartU = { 0.04f, 0.16f, 0.32f, 0.50f, 0.68f };
                float[] veinEndU = { 0.24f, 0.44f, 0.64f, 0.82f, 0.94f };
                for (int vn = 0; vn < 5; vn++)
                {
                    float u0 = veinStartU[vn], u1 = veinEndU[vn];
                    bank[Slot.OldBone].Tube(new[]
                    {
                        WingPoint(u0, 0.02f),
                        WingPoint(Mathf.Lerp(u0, u1, 0.42f), 0.36f),
                        WingPoint(Mathf.Lerp(u0, u1, 0.78f), 0.72f),
                        WingPoint(u1, 0.98f)
                    }, new[] { 0.015f * scale, 0.011f * scale, 0.0075f * scale, 0.0045f * scale }, 3);
                }
                // Two curved cross-vein arcs linking the wing cells so insect/seraph venation reads crisply!
                bank[Slot.OldBone].Tube(new[]
                {
                    WingPoint(0.18f, 0.42f), WingPoint(0.40f, 0.48f), WingPoint(0.62f, 0.46f), WingPoint(0.80f, 0.38f)
                }, new[] { 0.008f * scale, 0.0075f * scale, 0.0065f * scale, 0.005f * scale }, 3);
                bank[Slot.OldBone].Tube(new[]
                {
                    WingPoint(0.26f, 0.74f), WingPoint(0.50f, 0.78f), WingPoint(0.74f, 0.72f)
                }, new[] { 0.0065f * scale, 0.006f * scale, 0.005f * scale }, 3);

                // 3. Ultra-thin gossamer translucent membrane framed by the dark-ivory vein network!
                bank[Slot.Wax].Surface(10, 5, false, (u, v) => WingPoint(u, v) + Vector3.down * (0.003f * scale), new Vector3(0f, -5f, 0f), null, 1f, 1f);
            }
        }

        /// <summary>Applies positions, banking rotations and wingbeats from ShaftStory onto the 11 winged creatures.</summary>
        public static void PoseWingedFlock(WingedThing[] flock, Vector3[] positions, Vector3[] eulers, float[] flaps)
        {
            if (flock == null || positions == null) return;
            for (int i = 0; i < flock.Length && i < positions.Length; i++)
            {
                flock[i].Body.Position = positions[i];
                flock[i].Body.Euler = eulers[i];
                float f = flaps[i];
                flock[i].LeftWings.Euler = new Vector3(0f, 0f, -f);
                flock[i].RightWings.Euler = new Vector3(0f, 0f, f);
            }
        }

        /// <summary>Parts for the hidden fifth ledge's taut mooring rope slowly being wound down into the violet haze.</summary>
        public readonly struct MooringRig
        {
            public readonly Part Line, Knots, Roller;
            public MooringRig(Part line, Part knots, Part roller) { Line = line; Knots = knots; Roller = roller; }
        }

        public const float MooringKnotSpacing = 4.5f;

        /// <summary>
        /// Builds the heavy bronze mooring roller at the hidden fifth ledge lip and the 110 m taut braided rope
        /// with depth-knots dropping straight down into the abyssal haze.
        /// </summary>
        public static MooringRig BuildMooringRope(Rig rig, Part root)
        {
            Vector3 pulley = ShaftMap.CampPulleyPos;
            Vector3 inward = ShaftStone.Inward(ShaftMap.CampDeg);
            Frame pf = Frame.Facing(pulley, inward, Vector3.up);

            // Grooved tarnished-bronze pulley drum rotating around the tangential X axis as the rope creeps down.
            Part roller = rig.Add("ShaftMooringRoller", root, pulley);
            roller.Euler = pf.Euler;
            roller[Slot.OldBrass].Place(Vector3.zero, new Vector3(0f, 0f, 90f))
                .Lathe(12, false, new Vector2(0.22f, -0.18f), new Vector2(0.14f, -0.08f), new Vector2(0.14f, 0.08f), new Vector2(0.22f, 0.18f));
            roller[Slot.OldBrass].ResetPlace();

            // Taut vertical mooring rope dropping 110 m from the roller lip straight down into the violet mist.
            Vector3 dropTop = pulley + inward * 0.24f;
            Part line = rig.Add("ShaftMooringLine", root, Vector3.zero);
            var segs = new Vector3[24];
            for (int i = 0; i < segs.Length; i++)
            {
                float t = i / (segs.Length - 1f);
                float sway = Mathf.Sin(t * Mathf.PI) * 0.35f;
                segs[i] = dropTop + Vector3.down * (t * 112f) + inward * (0.18f * t + sway);
            }
            line[Slot.Rope].Tube(segs, Curve.Taper(segs.Length, 0.048f, 0.036f), 6);

            // Repeating hemp tally-knots & bronze depth tags sliding slowly downward along the rope as something winds it in!
            Part knots = rig.Add("ShaftMooringKnots", root, Vector3.zero);
            for (int k = 0; k < 24; k++)
            {
                float dist = k * MooringKnotSpacing;
                Vector3 at = dropTop + Vector3.down * dist + inward * (0.18f * (dist / 112f));
                knots[Slot.Rope].Blob(at, new Vector3(0.085f, 0.11f, 0.085f), 0.22f, k + 7, 4, 5);
                if (k % 2 == 0)
                    knots[Slot.OldBrass].Blob(at + Vector3.down * 0.13f, new Vector3(0.065f, 0.045f, 0.065f), 0f, 0, 4, 5);
            }
            return new MooringRig(line, knots, roller);
        }

        /// <summary>Slides the mooring rope knots downward and turns the bronze edge roller as something far below reels it in.</summary>
        public static void PoseMooringRope(MooringRig mooring, float paidOutMeters, float rollerSpinDeg)
        {
            if (mooring.Knots == null) return;
            float slide = paidOutMeters % MooringKnotSpacing;
            mooring.Knots.Position = Vector3.down * slide;
            Frame pf = Frame.Facing(ShaftMap.CampPulleyPos, ShaftStone.Inward(ShaftMap.CampDeg), Vector3.up);
            mooring.Roller.Euler = new Vector3(rollerSpinDeg % 360f, pf.Euler.y, 0f);
        }
    }
}
