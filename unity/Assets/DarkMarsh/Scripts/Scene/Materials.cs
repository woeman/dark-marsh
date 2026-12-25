using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace DarkMarsh
{
    /// <summary>HDRP materials and the small procedural textures they use.</summary>
    public static class Materials
    {
        const int Size = 256;
        static readonly Dictionary<Slot, Material> lit = new Dictionary<Slot, Material>();
        static readonly Dictionary<string, (Texture2D colour, Texture2D normal)> surfaces = new Dictionary<string, (Texture2D, Texture2D)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { lit.Clear(); surfaces.Clear(); }

        struct Look
        {
            public string Surface;
            public Color Colour;
            public float Smooth, Metal, Bump, Tile;
        }

        static Look For(Slot slot)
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
                case Slot.Cloth: return L("mud", 0.30f, 0.25f, 0.20f, 0.2f, 0f, 0.4f, 3f);
                case Slot.Leather: return L("mud", 0.24f, 0.17f, 0.11f, 0.42f, 0f, 0.5f, 3f);
                case Slot.Skin: return L("plain", 0.55f, 0.38f, 0.28f, 0.35f);
                default: return L("plain", 0.05f, 0.04f, 0.03f, 0.8f);
            }
        }

        /// <summary>The first-open setup saves template materials in Resources so player builds keep the shaders.</summary>
        static Material New(string template, string shader)
        {
            var saved = Resources.Load<Material>(template);
            return saved != null ? new Material(saved) : new Material(Shader.Find(shader));
        }

        public static Material Get(Slot slot)
        {
            if (lit.TryGetValue(slot, out Material material) && material != null) return material;
            Look look = For(slot);
            bool cutout = slot == Slot.Leaves || slot == Slot.HangingMoss;
            bool twoSided = cutout || slot == Slot.Reed || slot == Slot.DeadReed || slot == Slot.Cloth;
            material = New("HollowLit", "HDRP/Lit");
            material.name = slot.ToString();
            var (colour, normal) = Surface(look.Surface);
            material.SetColor("_BaseColor", look.Colour);
            material.SetTexture("_BaseColorMap", colour);
            material.SetTextureScale("_BaseColorMap", Vector2.one * look.Tile);
            if (normal != null)
            {
                material.SetTexture("_NormalMap", normal);
                material.SetFloat("_NormalScale", look.Bump);
            }
            material.SetFloat("_Smoothness", look.Smooth);
            material.SetFloat("_Metallic", look.Metal);
            if (twoSided) material.SetFloat("_DoubleSidedEnable", 1f);
            if (cutout)
            {
                material.SetFloat("_AlphaCutoffEnable", 1f);
                material.SetFloat("_AlphaCutoff", 0.45f);
            }
            Color glow = slot == Slot.Eye ? new Color(5.5f, 2.1f, 0.25f) : slot == Slot.Furnace ? new Color(6f, 1.7f, 0.25f)
                : slot == Slot.Lantern ? new Color(5f, 2.8f, 1f) : Color.black;
            material.SetColor("_EmissiveColor", glow);
            // Weight 0 keeps glows at the same screen brightness whatever the exposure.
            material.SetFloat("_EmissiveExposureWeight", 0f);
            material.enableInstancing = true;
            HDMaterial.ValidateMaterial(material);
            return lit[slot] = material;
        }

        /// <summary>Unlit see-through material. Its colour is in screen terms, so callers follow the dawn themselves.</summary>
        public static Material SeeThrough(string name, Texture2D texture, Color colour, int order, bool twoSided)
        {
            Material material = New("HollowUnlit", "HDRP/Unlit");
            material.name = name;
            material.SetColor("_UnlitColor", colour);
            material.SetTexture("_UnlitColorMap", texture);
            material.SetFloat("_TransparentSortPriority", order);
            material.SetFloat("_EnableFogOnTransparent", 0f);
            if (twoSided) material.SetFloat("_DoubleSidedEnable", 1f);
            HDMaterial.SetSurfaceType(material, true);
            return material;
        }

        static (Texture2D, Texture2D) Surface(string kind)
        {
            if (surfaces.TryGetValue(kind, out var made) && made.colour != null) return made;
            var heights = new float[Size * Size];
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++)
                {
                    float u = x / (float)Size, v = y / (float)Size, height = 0.5f, shade = 1f, alpha = 1f;
                    float broad = Noise.Tiling(u * 4f, v * 4f, 4, 1), fine = Noise.Tiling(u * 32f, v * 32f, 32, 2), mid = Noise.Tiling(u * 12f, v * 12f, 12, 3);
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
                        case "leaves":
                            alpha = LeafSpray(u, v, out shade);
                            break;
                        case "strands":
                            float strand = Noise.Value(u * 22f, v * 1.5f, 3f), edge = 1f - Mathf.Abs(u * 2f - 1f);
                            alpha = strand * 1.2f * Mathf.Clamp01(edge * 3f) > 0.35f + (1f - v) * 0.45f ? 1f : 0f;
                            shade = 0.6f + strand * 0.6f;
                            break;
                    }
                    heights[y * Size + x] = height;
                    byte value = (byte)(Mathf.Clamp01(shade) * 255f);
                    pixels[y * Size + x] = new Color32(value, value, value, (byte)(alpha * 255f));
                }
            var colour = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = kind, anisoLevel = 8 };
            colour.SetPixels32(pixels);
            colour.Apply(true, true);
            bool bumpy = kind == "bark" || kind == "mud" || kind == "moss" || kind == "metal";
            return surfaces[kind] = (colour, bumpy ? NormalMap(kind, heights) : null);
        }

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

        static Texture2D NormalMap(string kind, float[] heights)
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
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, true) { name = kind + " normal", anisoLevel = 8 };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>Soft round smoke for steam and spray.</summary>
        public static Texture2D Puff()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    float round = Mathf.Clamp01(1f - Mathf.Sqrt(u * u + v * v));
                    float alpha = round * round * (3f - 2f * round) * Mathf.Lerp(0.35f, 1.1f, Noise.Fbm(u * 2.4f + 5f, v * 2.4f + 5f, 2f));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "puff", wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>Solid at the bottom, torn into wisps at the top. Tiles sideways.</summary>
        public static Texture2D FogWall(int seed)
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (size - 1f);
                    float n = Noise.Tiling(u * 5f, v * 3f, 5, seed) * 0.55f + Noise.Tiling(u * 13f, v * 8f, 13, seed + 1) * 0.3f + Noise.Tiling(u * 31f, v * 19f, 31, seed + 2) * 0.15f;
                    float alpha = Mathf.Clamp01((1.05f - v * 1.35f + (n - 0.5f) * 1.1f) * 2.2f) * Mathf.Clamp01((1f - v) * 6f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "fog wall", wrapModeU = TextureWrapMode.Repeat, wrapModeV = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }
    }
}
