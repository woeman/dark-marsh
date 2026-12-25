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
    }
}
