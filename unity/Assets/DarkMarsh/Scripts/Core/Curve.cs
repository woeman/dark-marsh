using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Smooth paths through a few key points.</summary>
    public static class Curve
    {
        static float Spline(float a, float b, float c, float d, float t) =>
            0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t * t + (3f * b - a - 3f * c + d) * t * t * t);

        public static Vector3 At(Vector3[] keys, float t)
        {
            float x = Mathf.Clamp01(t) * (keys.Length - 1);
            int i = Mathf.Min((int)x, keys.Length - 2);
            Vector3 a = keys[Mathf.Max(i - 1, 0)], b = keys[i], c = keys[i + 1], d = keys[Mathf.Min(i + 2, keys.Length - 1)];
            float f = x - i;
            return new Vector3(Spline(a.x, b.x, c.x, d.x, f), Spline(a.y, b.y, c.y, d.y, f), Spline(a.z, b.z, c.z, d.z, f));
        }

        public static Vector3[] Through(int count, params Vector3[] keys)
        {
            var path = new Vector3[count];
            for (int i = 0; i < count; i++) path[i] = At(keys, i / (count - 1f));
            return path;
        }

        /// <summary>Radii spread evenly along a path, blended smoothly.</summary>
        public static Vector2[] Radii(int count, params Vector2[] keys)
        {
            var radii = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float x = i / (count - 1f) * (keys.Length - 1);
                int k = Mathf.Min((int)x, keys.Length - 2);
                radii[i] = Vector2.Lerp(keys[k], keys[k + 1], Mathf.SmoothStep(0f, 1f, x - k));
            }
            return radii;
        }

        public static float[] Taper(int count, float from, float to)
        {
            var radii = new float[count];
            for (int i = 0; i < count; i++) radii[i] = Mathf.Lerp(from, to, i / (count - 1f));
            return radii;
        }
    }
}
