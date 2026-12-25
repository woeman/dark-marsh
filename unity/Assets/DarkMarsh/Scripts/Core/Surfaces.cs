using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What each material looks like, and the small painted textures it uses. Plain arrays, so tools can check them outside Unity.</summary>
    public static class Surfaces
    {
        public const int Size = 256;

        /// <summary>Stone, gilt, flesh and leaded glass paint at 512 so masonry, filigree and veins hold up close.</summary>
        public static int Resolution(string kind) => kind == "stone" || kind == "gilt" || kind == "flesh" || kind == "glass" ? 512 : Size;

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
                case Slot.DarkMetal: return L("metal", 0.16f, 0.15f, 0.15f, 0.36f, 0.88f, 0.75f);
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
                case Slot.Stone: return L("stone", 0.92f, 0.925f, 0.88f, 0.24f, 0f, 1.65f);
                case Slot.Gilt: return L("gilt", 0.90f, 0.72f, 0.34f, 0.60f, 0.92f, 1.0f);
                case Slot.Flesh: return L("flesh", 0.60f, 0.30f, 0.29f, 0.68f, 0f, 1.40f);
                case Slot.Shroud: return L("shroud", 0.16f, 0.12f, 0.135f, 0.12f, 0f, 1.10f, 2f);
                case Slot.Wax: return L("wax", 0.86f, 0.77f, 0.56f, 0.55f, 0f, 0.75f);
                case Slot.Glass: return L("glass", 0.16f, 0.10f, 0.06f, 0.88f, 0.12f, 0.9f);
                case Slot.OldBone: return L("oldbone", 0.80f, 0.745f, 0.64f, 0.38f, 0f, 1.5f);
                case Slot.Hide: return L("hide", 0.150f, 0.158f, 0.105f, 0.66f, 0f, 1.5f);
                case Slot.Belly: return L("hide", 0.40f, 0.37f, 0.26f, 0.6f, 0f, 0.7f);
                default: return L("plain", 0.05f, 0.04f, 0.03f, 0.8f);
            }
        }

        /// <summary>Light given off, in screen terms. The furnace, sprite and glass also use their texture.</summary>
        public static Color Glow(Slot slot) => slot == Slot.Eye ? new Color(5.5f, 2.1f, 0.25f) : slot == Slot.Furnace ? new Color(4.6f, 2.8f, 1.1f)
            : slot == Slot.Sprite ? new Color(5.8f, 3.2f, 0.95f) : slot == Slot.Glass ? new Color(3.0f, 1.45f, 0.48f)
            : slot == Slot.Lantern ? new Color(5f, 2.8f, 1f) : Color.black;

        /// <summary>The glow follows the texture instead of being even.</summary>
        public static bool GlowTextured(Slot slot) => slot == Slot.Furnace || slot == Slot.Sprite || slot == Slot.Glass;

        public static bool Cutout(Slot slot) => slot == Slot.Leaves || slot == Slot.HangingMoss || slot == Slot.Rot;

        public static bool TwoSided(Slot slot) => Cutout(slot) || slot == Slot.Reed || slot == Slot.DeadReed || slot == Slot.Cloth || slot == Slot.Cloak
            || slot == Slot.LeafGreen || slot == Slot.LeafBrown || slot == Slot.Feather || slot == Slot.OldBrass || slot == Slot.Hair || slot == Slot.Paint
            || slot == Slot.Shroud || slot == Slot.Gilt || slot == Slot.Stone;

        /// <summary>Paints a tiling texture. Returns false when the surface needs no normal map.</summary>
        public static bool Paint(string kind, out Color32[] pixels, out Color32[] normals)
        {
            int size = Resolution(kind);
            var heights = new float[size * size];
            pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size, v = y / (float)size, height = 0.5f, shade = 1f, alpha = 1f;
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
                            float pit = Mathf.Clamp01((mid * 0.55f + fine * 0.45f - 0.58f) * 3.2f);
                            float forge = Noise.Tiling(u * 48f, v * 48f, 48, 19);
                            height = 0.82f - pit * 0.45f + (forge - 0.5f) * 0.14f;
                            shade = Mathf.Lerp(0.95f, 0.58f, pit) * (0.82f + broad * 0.22f + (forge - 0.5f) * 0.12f);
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
                            // Fierce furnace tongues of fire: blazing orange-gold into white-hot seams.
                            float lick = Noise.Tiling(u * 7f, v * 3f + broad * 1.2f, 7, 15) * 0.65f + mid * 0.35f, hot = Mathf.Clamp01((lick - 0.28f) * 2.2f);
                            tint = new Vector3(1f, Mathf.Lerp(0.24f, 0.82f, hot), Mathf.Lerp(0.01f, 0.28f, hot * hot));
                            shade = Mathf.Lerp(0.55f, 1.0f, hot);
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
                        case "hide":
                            // Rows of square belly-to-back scales, each a low dome, with silt in the seams and pale scars.
                            float scaleY = v * 10f, scaleX = u * 10f + (Mathf.FloorToInt(scaleY) % 2) * 0.5f + (mid - 0.5f) * 0.35f;
                            float sx = Mathf.Abs(Mathf.Repeat(scaleX, 1f) - 0.5f) * 2f, sy = Mathf.Abs(Mathf.Repeat(scaleY + (broad - 0.5f) * 0.4f, 1f) - 0.5f) * 2f;
                            float seamed = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Max(sx, sy) - 0.72f) * 4f));
                            float scar = Mathf.Clamp01((Noise.Tiling(u * 5f, v * 26f, 26, 61) - 0.78f) * 6f);
                            height = (1f - Mathf.Max(sx * sx, sy * sy) * 0.55f) * (1f - seamed * 0.55f) + (fine - 0.5f) * 0.15f;
                            tint = Vector3.Lerp(new Vector3(1f, 1f, 1f), new Vector3(0.72f, 0.86f, 0.62f), Mathf.Clamp01(broad * 1.6f - 0.5f));
                            shade = (0.55f + height * 0.5f + (mid - 0.5f) * 0.35f) * (1f - seamed * 0.45f) + scar * 0.35f;
                            break;
                        case "leaves":
                            alpha = LeafSpray(u, v, out shade);
                            break;
                        case "strands":
                            float strand = Noise.Value(u * 22f, v * 1.5f, 3f), border = 1f - Mathf.Abs(u * 2f - 1f);
                            alpha = strand * 1.2f * Mathf.Clamp01(border * 3f) > 0.35f + (1f - v) * 0.45f ? 1f : 0f;
                            shade = 0.6f + strand * 0.6f;
                            break;
                        case "stone":
                            // Weathered cathedral ashlar masonry: dressed stone blocks, recessed mortar, chisel grain, rain streaks and lichen.
                            float courseY = v * 6f;
                            int rowIdx = Mathf.FloorToInt(courseY);
                            float blockX = u * 3f + (rowIdx % 2) * 0.5f;
                            float fx = Mathf.Repeat(blockX, 1f), fy = Mathf.Repeat(courseY, 1f);
                            float stoneWarp = (Noise.Tiling(u * 18f, v * 18f, 18, 21) - 0.5f) * 0.035f;
                            float edgeX = Mathf.Min(fx, 1f - fx) + stoneWarp, edgeY = Mathf.Min(fy, 1f - fy) + stoneWarp;
                            float mortar = 1f - Mathf.SmoothStep(0.012f, 0.042f, Mathf.Min(edgeX * 1.6f, edgeY));
                            float grit = Noise.Tiling(u * 64f, v * 64f, 64, 22), stonePit = Mathf.Clamp01((Noise.Tiling(u * 24f, v * 24f, 24, 23) - 0.62f) * 4f);
                            float rain = Noise.Tiling(u * 16f, v * 3f, 16, 24), blockTone = Noise.Tiling(Mathf.Floor(blockX) * 0.33f, rowIdx * 0.16f, 6, 25);
                            float chisel = Mathf.Abs(Mathf.Sin((u * 38f + v * 14f + broad * 1.5f) * Mathf.PI));
                            float damp = Mathf.Clamp01((rain * 0.65f + broad * 0.35f - 0.48f) * 2.8f);
                            tint = Vector3.Lerp(new Vector3(0.95f, 0.94f, 0.91f), new Vector3(0.68f, 0.74f, 0.66f), damp * 0.55f);
                            tint = Vector3.Lerp(tint, new Vector3(0.45f, 0.43f, 0.40f), mortar * 0.75f);
                            // Long dark cracks, soot, and pale lime where water has run for centuries.
                            float split = Mathf.Pow(1f - Mathf.Abs(Noise.Tiling(u * 7f + mid * 0.5f, v * 5f, 7, 28) - 0.5f) * 2f, 26f), lime = Mathf.Clamp01((Noise.Tiling(u * 30f, v * 3f, 30, 29) - 0.66f) * 4f);
                            tint = Vector3.Lerp(tint, new Vector3(1.12f, 1.12f, 1.05f), lime * 0.7f);
                            height = Mathf.Clamp01(0.78f - split * 0.5f - mortar * 0.52f - stonePit * 0.25f + (grit - 0.5f) * 0.2f + (chisel - 0.5f) * 0.06f);
                            shade = (0.64f + blockTone * 0.24f + grit * 0.18f - stonePit * 0.25f - damp * 0.24f + lime * 0.22f) * (1f - split * 0.7f) * (1f - mortar * 0.58f);
                            break;
                        case "gilt":
                            // Antique hammered cathedral gold leaf: organic beaten relief, subtle gothic rib fluting and blackened patina crevices.
                            float flute = Mathf.Pow(Mathf.Abs(Mathf.Sin((u * 12f + (broad - 0.5f) * 0.35f) * Mathf.PI)), 2.5f);
                            float scroll = Mathf.Abs(Noise.Tiling(u * 16f + broad * 0.5f, v * 16f - mid * 0.4f, 16, 26) - 0.5f) * 2f;
                            float chase = Mathf.SmoothStep(0.15f, 0.72f, scroll * 0.65f + flute * 0.35f);
                            float hammer = Noise.Tiling(u * 54f, v * 54f, 54, 27);
                            float tarnish = Mathf.Clamp01((broad * 0.55f + mid * 0.45f - 0.35f) * 2.4f);
                            float grime = Mathf.Clamp01((1f - chase) * (0.42f + tarnish * 0.58f));
                            tint = Vector3.Lerp(new Vector3(1.06f, 0.90f, 0.60f), new Vector3(0.36f, 0.30f, 0.18f), grime * 0.76f);
                            height = Mathf.Clamp01(0.34f + chase * 0.48f + (hammer - 0.5f) * 0.22f - tarnish * 0.08f);
                            shade = 0.56f + chase * 0.46f + hammer * 0.14f - grime * 0.30f;
                            break;
                        case "flesh":
                            // Wet veined eldritch flesh: fibrous pale-bruised tissue cut by dark branching veins and clammy pores.
                            float wx = (Noise.Tiling(u * 6f, v * 6f, 6, 30) - 0.5f) * 0.18f, wy = (Noise.Tiling(u * 6f, v * 6f, 6, 31) - 0.5f) * 0.18f;
                            float vein1 = 1f - Mathf.Abs(Noise.Tiling((u + wx) * 10f, (v + wy) * 10f, 10, 32) - 0.5f) * 2f;
                            float vein2 = 1f - Mathf.Abs(Noise.Tiling((u - wy) * 22f, (v + wx) * 22f, 22, 33) - 0.5f) * 2f;
                            float veins = Mathf.Clamp01(Mathf.Pow(vein1, 7f) * 1.15f + Mathf.Pow(vein2, 9f) * 0.75f);
                            float sinew = Noise.Tiling(u * 28f + wx * 3f, v * 6f + wy * 2f, 28, 34);
                            float pore = Noise.Tiling(u * 72f, v * 72f, 72, 35);
                            float bruise = Mathf.SmoothStep(0.3f, 0.75f, broad * 0.6f + mid * 0.4f);
                            tint = Vector3.Lerp(new Vector3(0.95f, 0.76f, 0.70f), new Vector3(0.58f, 0.26f, 0.32f), bruise);
                            tint = Vector3.Lerp(tint, new Vector3(0.24f, 0.06f, 0.11f), veins * 0.88f);
                            height = Mathf.Clamp01(0.42f + sinew * 0.28f + veins * 0.26f + (pore - 0.5f) * 0.14f);
                            shade = 0.66f + sinew * 0.26f + pore * 0.1f - veins * 0.34f;
                            break;
                        case "shroud":
                            // Heavy funerary burial weave: soot-darkened cloth with coarse threads, damp blotches and threadbare stripes.
                            float sw = Mathf.Sin(u * Mathf.PI * 2f * 64f), sf = Mathf.Sin(v * Mathf.PI * 2f * 64f);
                            float twill = Mathf.Sin((u * 56f + v * 56f) * Mathf.PI);
                            float fray = Noise.Tiling(u * 14f, v * 4f, 14, 37);
                            float soot = Mathf.SmoothStep(0.35f, 0.8f, broad * 0.6f + fray * 0.4f);
                            tint = Vector3.Lerp(new Vector3(1f, 0.9f, 0.88f), new Vector3(0.45f, 0.42f, 0.44f), soot * 0.65f);
                            height = Mathf.Clamp01(0.5f + (sw * 0.16f + sf * 0.16f + twill * 0.14f) + (mid - 0.5f) * 0.25f);
                            shade = 0.54f + height * 0.34f + broad * 0.26f - soot * 0.18f;
                            break;
                        case "wax":
                            // Melted tallow wax: vertical drip lobes with warm translucent-looking pooling.
                            float drip = Noise.Tiling(u * 14f, v * 2f, 14, 41);
                            float runW = Noise.Tiling(u * 26f, v * 4f + drip * 0.6f, 26, 42);
                            height = Mathf.Clamp01(0.45f + drip * 0.35f + runW * 0.2f);
                            tint = Vector3.Lerp(new Vector3(0.86f, 0.74f, 0.54f), new Vector3(1.04f, 0.98f, 0.84f), height);
                            shade = 0.76f + height * 0.28f;
                            break;
                        case "glass":
                            // Gothic leaded stained glass: black lead diamond quarries & vertical mullions around glowing amber-ruby panes.
                            float d1 = Mathf.Abs(Mathf.Repeat((u * 8f + v * 4f), 1f) - 0.5f) * 2f;
                            float d2 = Mathf.Abs(Mathf.Repeat((u * 8f - v * 4f), 1f) - 0.5f) * 2f;
                            float mullion = Mathf.Abs(Mathf.Repeat(u * 4f, 1f) - 0.5f) * 2f;
                            float came = Mathf.Clamp01(1f - Mathf.Min(Mathf.Min(d1, d2) * 1.4f, mullion) * 13f);
                            float paneSeed = Noise.Tiling(Mathf.Floor((u * 8f + v * 4f)) * 0.125f, Mathf.Floor((u * 8f - v * 4f)) * 0.125f, 8, 45);
                            float mottle = Noise.Tiling(u * 20f, v * 20f, 20, 46);
                            Vector3 amber = new Vector3(1.0f, 0.70f, 0.22f), ruby = new Vector3(0.95f, 0.22f, 0.12f), pale = new Vector3(1.0f, 0.88f, 0.58f);
                            Vector3 pane = paneSeed < 0.45f ? Vector3.Lerp(ruby, amber, paneSeed / 0.45f) : Vector3.Lerp(amber, pale, (paneSeed - 0.45f) / 0.55f);
                            float bubble = 0.7f + mottle * 0.4f;
                            tint = Vector3.Lerp(pane * bubble, new Vector3(0.03f, 0.03f, 0.035f), came);
                            height = Mathf.Clamp01(0.32f + came * 0.62f + (mottle - 0.5f) * 0.12f);
                            shade = Mathf.Lerp(0.95f, 0.12f, came);
                            break;
                        case "oldbone":
                            // Ancient carved funerary ivory & catacomb bone: smooth aged patina, fine marrow grain and subtle hairline cracks.
                            float grainB = Noise.Tiling(u * 42f, v * 6f, 42, 50);
                            float crackB = 1f - Mathf.Abs(Noise.Tiling(u * 10f + broad * 0.35f, v * 3f, 10, 51) - 0.5f) * 2f;
                            float fissure = Mathf.Pow(crackB, 22f);
                            float stain = Mathf.SmoothStep(0.32f, 0.82f, broad * 0.65f + mid * 0.35f);
                            tint = Vector3.Lerp(new Vector3(1.0f, 0.96f, 0.89f), new Vector3(0.46f, 0.36f, 0.25f), stain * 0.85f);
                            tint = Vector3.Lerp(tint, new Vector3(0.12f, 0.085f, 0.06f), fissure * 0.8f);
                            height = Mathf.Clamp01(0.64f + (grainB - 0.5f) * 0.12f - fissure * 0.28f - fine * 0.06f);
                            shade = 0.74f + grainB * 0.24f - stain * 0.2f - fissure * 0.3f;
                            break;
                    }
                    heights[y * size + x] = height;
                    pixels[y * size + x] = new Color32(Byte(tint.x * shade), Byte(tint.y * shade), Byte(tint.z * shade), Byte(alpha));
                }
            bool bumpy = kind != "plain" && kind != "leaves" && kind != "flame" && kind != "strands";
            normals = bumpy ? Normals(heights, size) : null;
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

        static Color32[] Normals(float[] heights, int size)
        {
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float left = heights[y * size + (x + size - 1) % size], right = heights[y * size + (x + 1) % size];
                    float below = heights[(y + size - 1) % size * size + x], above = heights[(y + 1) % size * size + x];
                    Vector3 n = new Vector3((left - right) * 3f, (below - above) * 3f, 1f).normalized;
                    pixels[y * size + x] = new Color32((byte)(n.x * 127f + 128f), (byte)(n.y * 127f + 128f), (byte)(n.z * 127f + 128f), 255);
                }
            return pixels;
        }
    }
}
