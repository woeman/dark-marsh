using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace DarkMarsh
{
    /// <summary>HDRP materials and the small procedural textures they use.</summary>
    public static class Materials
    {
        static readonly Dictionary<Slot, Material> lit = new Dictionary<Slot, Material>();
        static readonly Dictionary<string, (Texture2D colour, Texture2D normal)> surfaces = new Dictionary<string, (Texture2D, Texture2D)>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { lit.Clear(); surfaces.Clear(); }

        /// <summary>The first-open setup saves template materials in Resources so player builds keep the shaders.</summary>
        static Material New(string template, string shader)
        {
            var saved = Resources.Load<Material>(template);
            return saved != null ? new Material(saved) : new Material(Shader.Find(shader));
        }

        public static Material Get(Slot slot)
        {
            if (lit.TryGetValue(slot, out Material material) && material != null) return material;
            Surfaces.Look look = Surfaces.For(slot);
            bool cutout = Surfaces.Cutout(slot);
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
            if (Surfaces.TwoSided(slot)) material.SetFloat("_DoubleSidedEnable", 1f);
            if (cutout)
            {
                material.SetFloat("_AlphaCutoffEnable", 1f);
                material.SetFloat("_AlphaCutoff", 0.45f);
            }
            material.SetColor("_EmissiveColor", Surfaces.Glow(slot));
            if (Surfaces.GlowTextured(slot))
            {
                material.SetTexture("_EmissiveColorMap", colour);
                material.SetTextureScale("_EmissiveColorMap", Vector2.one * look.Tile);
            }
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
            material.enableInstancing = true;
            HDMaterial.SetSurfaceType(material, true);
            HDMaterial.ValidateMaterial(material);
            return material;
        }

        /// <summary>Shared emissive HDRP/Lit material for flames, columns and freed-sprite variations.</summary>
        public static Material GlowLit(string name, Color baseColour, Color emission, float smooth = 0.1f, bool twoSided = true)
        {
            Material material = New("HollowLit", "HDRP/Lit");
            material.name = name;
            material.SetColor("_BaseColor", baseColour);
            material.SetFloat("_Smoothness", smooth);
            material.SetFloat("_Metallic", 0f);
            if (twoSided) material.SetFloat("_DoubleSidedEnable", 1f);
            material.SetColor("_EmissiveColor", emission);
            material.SetFloat("_EmissiveExposureWeight", 0f);
            material.enableInstancing = true;
            HDMaterial.ValidateMaterial(material);
            return material;
        }

        static (Texture2D, Texture2D) Surface(string kind)
        {
            if (surfaces.TryGetValue(kind, out var made) && made.colour != null) return made;
            bool bumpy = Surfaces.Paint(kind, out Color32[] pixels, out Color32[] bumps);
            int size = Surfaces.Resolution(kind);
            Texture2D colour = Load(kind, size, pixels, false);
            return surfaces[kind] = (colour, bumpy ? Load(kind + " normal", size, bumps, true) : null);
        }

        static Texture2D Load(string name, int size, Color32[] pixels, bool linear)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true, linear) { name = name, anisoLevel = 8 };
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

        /// <summary>Clear in the middle and solid at the edges of the screen, for the moment of being hurt.</summary>
        public static Texture2D Edges()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f) * 2f - 1f, v = y / (size - 1f) * 2f - 1f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.SmoothStep(0f, 1f, (Mathf.Sqrt(u * u + v * v) - 0.55f) / 0.8f) * 255f));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "edges", wrapMode = TextureWrapMode.Clamp };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>A pool of light: soft inside, with a clear line at its sides and far end so nobody has to guess where it stops.</summary>
        public static Texture2D Wedge()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (size - 1f), v = y / (size - 1f), side = Mathf.Min(u, 1f - u), edge = Mathf.Min(side * 1.6f, 1f - v);
                    float line = Mathf.Clamp01(1f - Mathf.Abs(edge - 0.03f) / 0.025f), alpha = Mathf.Lerp(0.62f, 0.36f, v) * Mathf.Clamp01(edge * 25f) + line * 0.5f;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha * Mathf.Clamp01(v * 9f)) * 255f));
                }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "wedge", wrapMode = TextureWrapMode.Clamp };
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
