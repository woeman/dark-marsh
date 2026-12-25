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
        public const int DropStreamCount = 48;
        public const int CityLightCount = 84;

        /// <summary>Builds the thin circular ring of marsh water pouring continuously over the 34 m sinkhole lip.</summary>
        public static void BuildWaterLip(Part waterLip)
        {
            const int slices = 72, rows = 10;
            // Thin parabolic falling water sheet curling over the uneven coping lip and tapering into mist by Y = -14 m.
            waterLip[Slot.Glass].Surface(slices, rows, true, (u, v) =>
            {
                float rad = u * Mathf.PI * 2f;
                float deg = rad * Mathf.Rad2Deg;
                // Part slightly at the South stair entry throat so the player does not wade through a wall of water entering Flight 1.
                float entryGap = Mathf.Exp(-Mathf.Pow(Mathf.DeltaAngle(deg, -90f) / 11f, 2f));
                float rim = ShaftMap.RimRadius(rad);
                float fall = v * v * 15.5f * (1f - entryGap * 0.85f);
                float inward = Mathf.Lerp(-0.35f, 1.35f, Mathf.Pow(v, 0.62f)) + Mathf.Sin(u * Mathf.PI * 26f + v * 4f) * 0.08f;
                float r = rim - inward;
                float y = -0.04f - fall;
                return new Vector3(Mathf.Cos(rad) * r, y, Mathf.Sin(rad) * r);
            }, Vector3.zero, p =>
            {
                float deg = Mathf.Atan2(p.z, p.x) * Mathf.Rad2Deg;
                return Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) > 9f || p.y > -0.6f;
            }, 18f, 3f);

            // Delicate glistening vertical water threads & spray curtains descending from the lip edges.
            var rng = new Rng(8100);
            for (int i = 0; i < 36; i++)
            {
                float deg = i * 10f + rng.Signed() * 2.5f;
                if (Mathf.Abs(Mathf.DeltaAngle(deg, -90f)) < 11f) continue;
                float rad = deg * Mathf.Deg2Rad;
                float r = ShaftMap.RimRadius(rad) - rng.Range(0.75f, 1.45f);
                float dropLen = rng.Range(14f, 44f);
                Vector3 top = new Vector3(Mathf.Cos(rad) * r, -0.4f, Mathf.Sin(rad) * r);
                Vector3 bot = new Vector3(Mathf.Cos(rad) * (r - 0.55f), -0.4f - dropLen, Mathf.Sin(rad) * (r - 0.55f));
                waterLip[Slot.Glass].Tube(new[] { top, Vector3.Lerp(top, bot, 0.5f), bot }, new[] { 0.045f, 0.028f, 0.008f }, 4);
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

        /// <summary>Builds the 84 ordered moving street-light carriers across the three city depth layers.</summary>
        public static Part[] BuildCityLights(Rig rig, Part cityRoot)
        {
            var lights = new Part[CityLightCount];
            for (int i = 0; i < CityLightCount; i++)
            {
                Part l = lights[i] = rig.Add("CityLight " + i, cityRoot, Vector3.zero);
                // Scale slightly larger in deeper layers so distant moving street lights remain readable from 140 m above.
                float size = i < 18 ? 0.42f : i < 60 ? 0.54f : 0.68f;
                l[Slot.Lantern].Blob(Vector3.zero, new Vector3(size, size * 0.7f, size), 0f, 0, 4, 6);
            }
            return lights;
        }

        /// <summary>Computes the exact position of city processional light index i at simulation street clock t.</summary>
        public static Vector3 CityLightPosition(int index, float streetClock)
        {
            // Layer 1 (0..17): 18 lights gliding steadily along the three upper sky-viaduct bridges (Y ~ -103.5 m).
            if (index < 18)
            {
                int bridge = index / 6;
                int slot = index % 6;
                float angle = (bridge == 0 ? 18f : bridge == 1 ? 134f : 252f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                Vector3 perp = new Vector3(-dir.z, 0f, dir.x);
                float offset = bridge == 0 ? 9.5f : bridge == 1 ? -9.5f : 10.2f;
                float u = ((slot / 6f) + streetClock * 0.018f * (bridge % 2 == 0 ? 1f : -1f)) % 1f;
                if (u < 0f) u += 1f;
                float along = Mathf.Lerp(-36f, 36f, u);
                return dir * along + perp * offset + Vector3.up * (ShaftMap.CityLayer1Y + 2.4f);
            }

            // Layer 2 (18..59): 42 lights moving in perfect geometric order along two concentric ring avenues and 6 radiating boulevards.
            if (index < 60)
            {
                int k = index - 18;
                if (k < 18)
                {
                    // Inner circular avenue (r = 12 m), clockwise parade.
                    float a = (k / 18f + streetClock * 0.012f) * Mathf.PI * 2f;
                    return new Vector3(Mathf.Cos(a) * 12.2f, ShaftMap.CityLayer2Y + 1.5f, Mathf.Sin(a) * 12.2f);
                }
                if (k < 30)
                {
                    // Outer circular avenue (r = 25.5 m), counter-clockwise parade.
                    float a = ((k - 18) / 12f - streetClock * 0.0085f) * Mathf.PI * 2f;
                    return new Vector3(Mathf.Cos(a) * 25.5f, ShaftMap.CityLayer2Y + 1.5f, Mathf.Sin(a) * 25.5f);
                }
                // Six radiating grand avenues (2 lights per avenue moving steadily inward/outward).
                int spoke = (k - 30) / 2;
                int sub = (k - 30) % 2;
                float sa = (spoke * 60f + 30f) * Mathf.Deg2Rad;
                float u = (sub * 0.5f + streetClock * 0.016f * (spoke % 2 == 0 ? 1f : -1f)) % 1f;
                if (u < 0f) u += 1f;
                float dist = Mathf.Lerp(9.5f, 44f, u);
                return new Vector3(Mathf.Cos(sa) * dist, ShaftMap.CityLayer2Y + 1.6f, Mathf.Sin(sa) * dist);
            }

            // Layer 3 (60..83): 24 distant lights marching along the deep abyssal bioluminescent canals (Y ~ -169 m).
            int d = index - 60;
            if (d < 12)
            {
                float a = (d / 12f + streetClock * 0.009f) * Mathf.PI * 2f;
                return new Vector3(Mathf.Cos(a) * 18.2f, ShaftMap.CityLayer3Y + 2.2f, Mathf.Sin(a) * 18.2f);
            }
            float a2 = ((d - 12) / 12f - streetClock * 0.0065f) * Mathf.PI * 2f;
            return new Vector3(Mathf.Cos(a2) * 34.5f, ShaftMap.CityLayer3Y + 2.2f, Mathf.Sin(a2) * 34.5f);
        }

        /// <summary>Updates all 84 city light carrier Parts from the story's current street clock.</summary>
        public static void PoseCityLights(Part[] lights, float streetClock)
        {
            if (lights == null) return;
            for (int i = 0; i < lights.Length; i++)
                lights[i].Position = CityLightPosition(i, streetClock);
        }
    }
}
