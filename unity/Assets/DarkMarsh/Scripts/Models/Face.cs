using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// A sculpted head, chin at the origin and looking along Z, in metres at human size. The hunter wears it as skin and
    /// the [MACHINE-GIANTS] as a bronze death mask, which is why the mask looks wrong on something so big.
    /// </summary>
    public static class Face
    {
        public const float Height = 0.236f, EyeHeight = 0.114f, EyeSpread = 0.0315f, MouthHeight = 0.0445f;
        static readonly Vector3 Middle = new Vector3(0f, 0.118f, 0f);

        static float Bump(float x, float y, float cx, float cy, float sx, float sy)
        {
            float dx = (x - cx) / sx, dy = (y - cy) / sy;
            return Mathf.Exp(-(dx * dx + dy * dy) * 0.5f);
        }

        /// <summary>Turns u and v into a direction, with more detail at the front.</summary>
        public static Vector3 Direction(float u, float v)
        {
            float x = u * 2f - 1f, turn = Mathf.PI * (x * 0.5f + x * x * x * 0.5f), polar = v * Mathf.PI;
            return new Vector3(Mathf.Sin(polar) * Mathf.Sin(turn), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(turn));
        }

        /// <param name="gaunt">0 for a full, calm face, 1 for sharp cheekbones and a lean jaw.</param>
        public static Vector3 Point(Vector3 direction, float gaunt)
        {
            Vector3 p = Middle + Vector3.Scale(direction, new Vector3(0.0735f, 0.118f, 0.094f));
            float x = p.x, y = p.y, wide = Mathf.Abs(x);
            float front = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(direction.z * 1.6f + 0.1f));
            float lower = Mathf.Clamp01((0.095f - y) / 0.095f);
            // Bring the muzzle and chin forward of the plain egg shape, and tuck the skull in above the neck.
            p.z += front * lower * 0.036f * Bump(x, 0f, 0f, 0f, 0.034f, 1f);
            if (direction.z < 0f) p.z *= 1f - 0.34f * lower;
            float push = 0f;
            push += 0.0055f * Bump(wide, y, 0.027f, 0.1335f, 0.017f, 0.0062f);
            push -= 0.0125f * Bump(wide, y, EyeSpread, EyeHeight, 0.0145f, 0.0095f);
            push -= 0.004f * Bump(wide, y, 0.012f, 0.12f, 0.006f, 0.012f);
            // Nose: bridge, tip and wings.
            float down = Mathf.Clamp01((0.126f - y) / 0.052f), bridge = Mathf.Clamp01((y - 0.066f) / 0.006f) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.15f - y) / 0.026f));
            push += bridge * Mathf.Lerp(0.006f, 0.0215f, down * down * 0.55f + down * 0.45f) * Mathf.Exp(-x * x / (2f * Mathf.Pow(Mathf.Lerp(0.0058f, 0.0072f, down), 2f)));
            push += 0.0075f * Bump(wide, y, 0.0108f, 0.0715f, 0.0042f, 0.0046f);
            push -= 0.003f * Bump(wide, y, 0.018f, 0.0725f, 0.004f, 0.008f);
            push += Mathf.Lerp(0.004f, 0.0085f, gaunt) * Bump(wide, y, 0.046f, 0.091f, 0.014f, 0.0085f);
            push -= Mathf.Lerp(0.001f, 0.0085f, gaunt) * Bump(wide, y, 0.043f, 0.058f, 0.012f, 0.015f);
            // Lips, the line between them and the groove above.
            float lip = Mathf.Exp(-Mathf.Pow(wide / 0.021f, 4f));
            push += lip * (0.0048f * Bump(0f, y, 0f, 0.0492f, 1f, 0.0034f) + 0.006f * Bump(0f, y, 0f, 0.0395f, 1f, 0.0038f) - 0.0052f * Bump(0f, y, 0f, MouthHeight, 1f, 0.0014f));
            push -= 0.003f * Bump(wide, y, 0.024f, 0.0445f, 0.004f, 0.005f);
            push -= 0.0016f * Bump(x, y, 0f, 0.058f, 0.0032f, 0.005f);
            push -= 0.0042f * Bump(x, y, 0f, 0.0295f, 0.017f, 0.0045f);
            push += Mathf.Lerp(0.004f, 0.0075f, gaunt) * Bump(x, y, 0f, 0.0135f, 0.0135f, 0.0095f);
            p.z += push * front;
            // Side planes: temples in, cheekbones and jaw corners out.
            float sideways = Mathf.Sign(x) * Mathf.Clamp01(wide / 0.03f);
            p.x += sideways * (-0.0045f * Bump(p.z, y, 0.045f, 0.145f, 0.03f, 0.016f) + 0.0045f * gaunt * Bump(p.z, y, 0.045f, 0.09f, 0.025f, 0.009f)
                - 0.006f * gaunt * Bump(p.z, y, 0.045f, 0.055f, 0.025f, 0.014f) + 0.004f * Bump(p.z, y, 0.005f, 0.036f, 0.018f, 0.012f));
            return p;
        }

        /// <summary>All or part of the head. Lift raises it above the skin for hair and paint.</summary>
        public static void Skin(Shape shape, float gaunt, float lift, int across, int down, float uvScale, Func<Vector3, bool> keep = null)
        {
            shape.Surface(across, down, true, (u, v) =>
            {
                if (v <= 0f || v >= 1f) u = 0.5f;
                Vector3 direction = Direction(u, v);
                return Point(direction, gaunt) + direction * lift;
            }, Middle, keep, 0.46f * uvScale, 0.36f * uvScale);
        }

        /// <summary>Where a point on the front of the face sits, given how far across and up it is.</summary>
        public static Vector3 Front(float x, float y, float gaunt)
        {
            float ny = (y - Middle.y) / 0.118f, nx = x / 0.0735f;
            var direction = new Vector3(nx, ny, Mathf.Sqrt(Mathf.Max(0.02f, 1f - nx * nx - ny * ny)));
            return Point(direction.normalized, gaunt);
        }

        /// <summary>An eyeball with two lids. Open is the gap in degrees; tilt lifts the outer corner.</summary>
        public static void Eye(Shape ball, Shape lids, Shape iris, Shape pupil, float side, float gaunt, float open, float tilt)
        {
            const float radius = 0.0125f;
            Vector3 centre = Front(side * EyeSpread, EyeHeight, gaunt) + new Vector3(0f, 0f, -0.0078f);
            ball.Blob(centre, Vector3.one * radius, 0f, 0, 14, 20);
            iris?.Blob(centre + new Vector3(-side * 0.0008f, 0f, radius - 0.0013f), new Vector3(0.0058f, 0.0058f, 0.0019f), 0f, 0, 8, 16);
            pupil?.Blob(centre + new Vector3(-side * 0.0008f, 0f, radius + 0.0001f), new Vector3(0.0025f, 0.0027f, 0.0009f), 0f, 0, 6, 12);
            for (int lid = -1; lid <= 1; lid += 2)
                lids.Surface(18, 7, false, (u, v) =>
                {
                    float turn = Mathf.Lerp(-82f, 82f, u), gap = open * 0.5f * Mathf.Cos(turn * 1.06f * Mathf.Deg2Rad) * (lid > 0 ? 1.15f : 0.85f) + turn * side * tilt / 82f * lid;
                    float lift = Mathf.Lerp(gap, 84f, v) * lid * Mathf.Deg2Rad, across = turn * Mathf.Deg2Rad;
                    float r = radius + Mathf.Lerp(0.0014f, 0.0026f, v);
                    return centre + new Vector3(Mathf.Sin(across) * Mathf.Cos(lift), Mathf.Sin(lift), Mathf.Cos(across) * Mathf.Cos(lift)) * r;
                }, centre, null, 0.2f, 0.1f);
        }
    }
}
