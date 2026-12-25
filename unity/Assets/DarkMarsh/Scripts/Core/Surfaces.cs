using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What each material looks like, and the small painted textures it uses. Plain arrays, so tools can check them outside Unity.</summary>
    public static class Surfaces
    {
        public const int Size = 256;

        public struct Look
        {
            public string Surface;
            public Color Colour;
            public float Smooth, Metal, Bump, Tile;
        }

        public static Look For(Slot slot)
        {
            Look L(string surface, float r, float g, float b, float smooth, float metal = 0f, float bump = 1f, float tile = 1f) =>
                new Look { Surface = surface, Colour = new Color(r, g, b), Smooth = smooth, Metal = metal, Bump = bump, Tile = tile };
            switch (slot)
            {
                case Slot.Mud: return L("mud", 0.20f, 0.17f, 0.13f, 0.62f, 0f, 1f);
                case Slot.Bark: return L("bark", 0.34f, 0.29f, 0.23f, 0.22f, 0f, 1.6f);
                case Slot.WetBark: return L("bark", 0.17f, 0.145f, 0.12f, 0.68f, 0f, 1.6f);
                case Slot.Moss: return L("moss", 0.26f, 0.33f, 0.14f, 0.12f, 0f, 1.4f, 2f);
                case Slot.HangingMoss: return L("strands", 0.36f, 0.40f, 0.25f, 0.1f);
                case Slot.Leaves: return L("leaves", 0.20f, 0.29f, 0.13f, 0.3f);
                case Slot.Reed: return L("plain", 0.33f, 0.36f, 0.17f, 0.3f);
                case Slot.DeadReed: return L("plain", 0.60f, 0.55f, 0.42f, 0.12f);
                case Slot.Brass: return L("metal", 0.72f, 0.50f, 0.25f, 0.62f, 1f, 0.5f);
                case Slot.DarkMetal: return L("metal", 0.23f, 0.21f, 0.20f, 0.5f, 1f, 0.7f);
                case Slot.Timber: return L("bark", 0.40f, 0.32f, 0.23f, 0.25f, 0f, 0.8f);
                case Slot.Thatch: return L("bark", 0.52f, 0.44f, 0.28f, 0.1f, 0f, 1.2f, 2f);
                case Slot.Rope: return L("plain", 0.50f, 0.43f, 0.31f, 0.1f);
                case Slot.Bone: return L("plain", 0.78f, 0.73f, 0.62f, 0.35f);
                case Slot.Cloth: return L("weave", 0.30f, 0.25f, 0.20f, 0.16f, 0f, 0.7f);
                case Slot.Leather: return L("leather", 0.27f, 0.165f, 0.10f, 0.42f, 0f, 0.8f);
                case Slot.Skin: return L("skin", 0.60f, 0.41f, 0.30f, 0.38f, 0f, 0.14f);
                case Slot.OldBrass: return L("patina", 1f, 1f, 1f, 0.52f, 0.85f, 0.8f);
                case Slot.Rot: return L("strands", 0.085f, 0.095f, 0.065f, 0.62f);
                case Slot.Cloak: return L("weave", 0.17f, 0.215f, 0.125f, 0.14f, 0f, 0.8f);
                case Slot.LeafGreen: return L("tooled", 0.23f, 0.29f, 0.13f, 0.34f, 0f, 1f);
                case Slot.LeafBrown: return L("tooled", 0.30f, 0.165f, 0.09f, 0.36f, 0f, 1f);
                case Slot.Hair: return L("hair", 0.40f, 0.13f, 0.045f, 0.5f, 0f, 0.9f);
                case Slot.Paint: return L("skin", 0.075f, 0.135f, 0.07f, 0.25f, 0f, 0.35f);
                case Slot.EyeWhite: return L("plain", 0.66f, 0.62f, 0.54f, 0.85f);
                case Slot.Iris: return L("plain", 0.80f, 0.43f, 0.06f, 0.9f);
                case Slot.Pupil: return L("plain", 0.02f, 0.018f, 0.016f, 0.9f);
                case Slot.Feather: return L("feather", 0.17f, 0.17f, 0.18f, 0.3f, 0f, 0.8f);
                case Slot.Fang: return L("leather", 0.62f, 0.53f, 0.36f, 0.45f, 0f, 0.4f);
                case Slot.Furnace: return L("ember", 0.05f, 0.04f, 0.03f, 0.2f, 0f, 1f, 2f);
                case Slot.Sprite: return L("flame", 0.05f, 0.04f, 0.03f, 0.1f);
                default: return L("plain", 0.05f, 0.04f, 0.03f, 0.8f);
            }
        }

        /// <summary>Light given off, in screen terms. The furnace also uses its texture, so it looks like coals instead of a lamp.</summary>
        public static Color Glow(Slot slot) => slot == Slot.Eye ? new Color(5.5f, 2.1f, 0.25f) : slot == Slot.Furnace ? new Color(4.2f, 3.2f, 2.2f)
            : slot == Slot.Sprite ? new Color(4.4f, 3.4f, 2.4f) : slot == Slot.Lantern ? new Color(5f, 2.8f, 1f) : Color.black;

        /// <summary>The glow follows the texture instead of being even.</summary>
        public static bool GlowTextured(Slot slot) => slot == Slot.Furnace || slot == Slot.Sprite;

        public static bool Cutout(Slot slot) => slot == Slot.Leaves || slot == Slot.HangingMoss || slot == Slot.Rot;

        public static bool TwoSided(Slot slot) => Cutout(slot) || slot == Slot.Reed || slot == Slot.DeadReed || slot == Slot.Cloth || slot == Slot.Cloak
            || slot == Slot.LeafGreen || slot == Slot.LeafBrown || slot == Slot.Feather || slot == Slot.OldBrass || slot == Slot.Hair || slot == Slot.Paint;

        /// <summary>Paints a tiling texture. Returns false when the surface needs no normal map.</summary>
        public static bool Paint(string kind, out Color32[] pixels, out Color32[] normals)
        {
            var heights = new float[Size * Size];
            pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size, height = 0.5f, shade = 1f, alpha = 1f;
                    float broad = Noise.Tiling(u * 4f, v * 4f, 4, 1), fine = Noise.Tiling(u * 32f, v * 32f, 32, 2), mid = Noise.Tiling(u * 12f, v * 12f, 12, 3);
                    var tint = new Vector3(1f, 1f, 1f);
                    switch (kind)
                    {
                        case "bark":
                            float bend = (broad - 0.5f) * 1.6f;
                            float ridge = Mathf.Abs(Noise.Tiling(u * 14f + bend, v * 3f, 14, 4) * 2f - 1f), thin = Noise.Tiling(u * 40f + bend * 2f, v * 6f, 40, 5);
                            height = ridge * 0.7f + thin * 0.3f;
                            shade = 0.45f + height * 0.75f + (fine - 0.5f) * 0.15f;
                            break;
                        case "mud":
                            height = broad * 0.4f + mid * 0.4f + fine * 0.2f;
                            shade = 0.7f + height * 0.5f;
                            break;
                        case "moss":
                            height = mid * 0.4f + fine * 0.6f;
                            shade = 0.5f + height * 0.9f;
                            break;
                        case "metal":
                            float pit = Mathf.Clamp01((mid * 0.6f + fine * 0.4f - 0.55f) * 4f);
                            height = 1f - pit * 0.6f;
                            shade = Mathf.Lerp(1f, 0.42f, pit) * (0.85f + broad * 0.25f);
                            break;
                        case "patina":
                            // Dull old bronze, stained by long green runs, with silt only in the deepest pits.
                            float speck = Noise.Tiling(u * 64f, v * 64f, 64, 6), run = Noise.Tiling(u * 26f, v * 4f, 26, 7), scratch = Noise.Tiling(u * 9f, v * 70f, 70, 13);
                            float corroded = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((broad * 0.45f + mid * 0.2f + run * 0.35f - 0.36f) * 3.2f)), filth = Mathf.Clamp01((fine * 0.55f + mid * 0.3f + run * 0.15f - 0.56f) * 5f);
                            tint = Vector3.Lerp(new Vector3(0.43f, 0.355f, 0.225f), new Vector3(0.215f, 0.25f, 0.195f), corroded * (0.6f + speck * 0.4f));
                            tint = Vector3.Lerp(tint, new Vector3(0.12f, 0.105f, 0.08f), filth * 0.8f);
                            shade = 0.62f + speck * 0.3f + broad * 0.3f + Mathf.Clamp01((scratch - 0.72f) * 5f) * 0.35f;
                            height = 0.8f - filth * 0.35f - corroded * 0.08f + speck * 0.14f;
                            break;
                        case "ember":
                            // Coals: white-hot seams between crusts that have gone dark. Used as the glow, so black gives no light.
                            float seam = 1f - Mathf.Abs(Noise.Tiling(u * 9f, v * 9f, 9, 14) - 0.5f) * 2f, heat = Mathf.Clamp01(Mathf.Pow(seam, 5f) * 0.85f + (broad - 0.5f) * 0.9f + (fine - 0.5f) * 0.25f);
                            tint = new Vector3(Mathf.Clamp01(heat * 1.7f + 0.05f), Mathf.Clamp01(heat * heat * 1.1f), Mathf.Clamp01(heat * heat * heat * 0.5f));
                            height = 1f - heat;
                            break;
                        case "flame":
                            // Tongues of fire running up the body, from deep orange to nearly white.
                            float lick = Noise.Tiling(u * 7f, v * 3f + broad * 1.2f, 7, 15) * 0.65f + mid * 0.35f, hot = Mathf.Clamp01((lick - 0.3f) * 2.1f);
                            tint = new Vector3(1f, Mathf.Lerp(0.3f, 0.86f, hot), Mathf.Lerp(0.03f, 0.42f, hot * hot));
                            shade = Mathf.Lerp(0.5f, 1f, hot);
                            break;
                        case "leather":
                            // Creased hide: narrow dark lines between soft cells.
                            float crease = Mathf.Abs(Noise.Tiling(u * 20f, v * 20f, 20, 8) - 0.5f) * 2f, across = Mathf.Abs(Noise.Tiling(u * 34f, v * 34f, 34, 9) - 0.5f) * 2f;
                            height = Mathf.Clamp01(Mathf.Min(crease, across) * 3.2f) * 0.7f + fine * 0.3f;
                            shade = 0.55f + height * 0.4f + broad * 0.3f;
                            break;
                        case "weave":
                            float warp = Mathf.Sin(u * Mathf.PI * 2f * 48f), weft = Mathf.Sin(v * Mathf.PI * 2f * 48f);
                            height = 0.5f + (warp * Mathf.Sign(weft) * 0.25f + weft * 0.2f) * 0.8f + (mid - 0.5f) * 0.3f;
                            shade = 0.55f + height * 0.3f + broad * 0.4f;
                            break;
                        case "tooled":
                            // One leaf: a centre rib, slanting veins and rubbed edges.
                            float edge = Mathf.Abs(u - 0.5f) * 2f, slant = Mathf.Repeat(v * 9f - edge * 2.2f, 1f), vein = Mathf.Clamp01(1f - Mathf.Abs(slant - 0.5f) * 9f) * Mathf.Clamp01(edge * 6f);
                            float rib = Mathf.Clamp01(1f - edge * 11f);
                            height = 0.55f - vein * 0.4f + rib * 0.4f + (fine - 0.5f) * 0.18f;
                            shade = 0.62f + broad * 0.35f + mid * 0.15f - vein * 0.22f + rib * 0.12f + Mathf.Clamp01((edge - 0.8f) * 5f) * 0.3f - Mathf.Clamp01((0.18f - v) * 5f) * 0.35f;
                            break;
                        case "hair":
                            float strands = Noise.Tiling(u * 40f, v * 3f, 40, 10) * 0.6f + Noise.Tiling(u * 90f, v * 5f, 90, 11) * 0.4f;
                            height = strands;
                            shade = 0.4f + strands * 0.85f;
                            break;
                        case "skin":
                            float pores = Noise.Tiling(u * 80f, v * 80f, 80, 12);
                            height = 0.5f + (pores - 0.5f) * 0.5f + (fine - 0.5f) * 0.3f;
                            tint = Vector3.Lerp(new Vector3(1f, 0.97f, 0.94f), new Vector3(0.93f, 0.8f, 0.74f), Mathf.Clamp01(mid * 0.6f + broad * 0.5f - 0.2f));
                            shade = 0.88f + pores * 0.12f;
                            break;
                        case "feather":
                            float off = Mathf.Abs(u - 0.5f) * 2f, barb = Mathf.Sin((v * 60f - off * 14f) * Mathf.PI);
                            height = 0.5f + barb * 0.22f + Mathf.Clamp01(1f - off * 14f) * 0.4f;
                            shade = 0.6f + barb * 0.14f + broad * 0.35f + (Mathf.Repeat(v * 4f + broad, 1f) < 0.45f ? 0.45f : 0f);
                            break;
                        case "leaves":
                            alpha = LeafSpray(u, v, out shade);
                            break;
                        case "strands":
                            float strand = Noise.Value(u * 22f, v * 1.5f, 3f), border = 1f - Mathf.Abs(u * 2f - 1f);
                            alpha = strand * 1.2f * Mathf.Clamp01(border * 3f) > 0.35f + (1f - v) * 0.45f ? 1f : 0f;
                            shade = 0.6f + strand * 0.6f;
                            break;
                    }
                    heights[y * Size + x] = height;
                    pixels[y * Size + x] = new Color32(Byte(tint.x * shade), Byte(tint.y * shade), Byte(tint.z * shade), Byte(alpha));
                }
            bool bumpy = kind != "plain" && kind != "leaves" && kind != "flame" && kind != "strands";
            normals = bumpy ? Normals(heights) : null;
            return bumpy;
        }

        static byte Byte(float value) => (byte)(Mathf.Clamp01(value) * 255f);

        /// <summary>A spray of pointed leaves on a card.</summary>
        static float LeafSpray(float u, float v, out float shade)
        {
            shade = 0.8f;
            for (int i = 0; i < 26; i++)
            {
                float angle = i * 2.4f, reach = 0.09f + 0.29f * Mathf.Sqrt(i / 26f);
                float cx = 0.5f + Mathf.Cos(angle) * reach, cy = 0.5f + Mathf.Sin(angle) * reach, turn = angle + (i % 3 - 1) * 0.6f;
                float dx = u - cx, dy = v - cy;
                float along = (dx * Mathf.Cos(turn) + dy * Mathf.Sin(turn)) / 0.105f, across = (-dx * Mathf.Sin(turn) + dy * Mathf.Cos(turn)) / 0.036f;
                if (Mathf.Abs(along) > 1f || Mathf.Abs(across) > (1f - along * along) * (1f - along * 0.35f)) continue;
                shade = 0.6f + (i * 7 % 10) * 0.045f - (Mathf.Abs(across) < 0.1f ? 0.15f : 0f);
                return 1f;
            }
            return 0f;
        }

        static Color32[] Normals(float[] heights)
        {
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float left = heights[y * Size + (x + Size - 1) % Size], right = heights[y * Size + (x + 1) % Size];
                    float below = heights[(y + Size - 1) % Size * Size + x], above = heights[(y + 1) % Size * Size + x];
                    Vector3 n = new Vector3((left - right) * 3f, (below - above) * 3f, 1f).normalized;
                    pixels[y * Size + x] = new Color32((byte)(n.x * 127f + 128f), (byte)(n.y * 127f + 128f), (byte)(n.z * 127f + 128f), 255);
                }
            return pixels;
        }
    }
}
