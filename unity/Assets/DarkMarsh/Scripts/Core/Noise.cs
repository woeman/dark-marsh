using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Small deterministic noise and random source, so the marsh is the same on every machine.</summary>
    public static class Noise
    {
        static uint Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)z * 2147483647u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return h ^ (h >> 16);
            }
        }

        static float Corner(int x, int y, int z) => (Hash(x, y, z) & 0xffffff) / (float)0xffffff;

        static float Ease(float t) => t * t * (3f - 2f * t);

        /// <summary>Value noise from 0 to 1.</summary>
        public static float Value(float x, float y, float z = 0f)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y), zi = Mathf.FloorToInt(z);
            float fx = Ease(x - xi), fy = Ease(y - yi), fz = Ease(z - zi);
            float a = Mathf.Lerp(Mathf.Lerp(Corner(xi, yi, zi), Corner(xi + 1, yi, zi), fx),
                Mathf.Lerp(Corner(xi, yi + 1, zi), Corner(xi + 1, yi + 1, zi), fx), fy);
            float b = Mathf.Lerp(Mathf.Lerp(Corner(xi, yi, zi + 1), Corner(xi + 1, yi, zi + 1), fx),
                Mathf.Lerp(Corner(xi, yi + 1, zi + 1), Corner(xi + 1, yi + 1, zi + 1), fx), fy);
            return Mathf.Lerp(a, b, fz);
        }

        /// <summary>Layered noise from 0 to 1.</summary>
        public static float Fbm(float x, float y, float z = 0f, int octaves = 4)
        {
            float sum = 0f, amplitude = 0.5f, total = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * Value(x, y, z + i * 17.3f);
                total += amplitude;
                amplitude *= 0.5f;
                x *= 2.03f; y *= 2.03f; z *= 2.03f;
            }
            return sum / total;
        }

        /// <summary>Noise that repeats every <paramref name="period"/> units, for tiling textures.</summary>
        public static float Tiling(float x, float y, int period, int seed)
        {
            int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
            float fx = Ease(x - xi), fy = Ease(y - yi);
            int x0 = Wrap(xi, period), x1 = Wrap(xi + 1, period), y0 = Wrap(yi, period), y1 = Wrap(yi + 1, period);
            return Mathf.Lerp(Mathf.Lerp(Corner(x0, y0, seed), Corner(x1, y0, seed), fx),
                Mathf.Lerp(Corner(x0, y1, seed), Corner(x1, y1, seed), fx), fy);
        }

        static int Wrap(int value, int period) => ((value % period) + period) % period;
    }

    public sealed class Rng
    {
        uint state;

        public Rng(int seed) { state = (uint)seed * 2654435769u + 1u; }

        public float Next()
        {
            unchecked
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state & 0xffffff) / (float)0x1000000;
            }
        }

        public float Range(float min, float max) => min + (max - min) * Next();
        public float Signed() => Next() * 2f - 1f;
    }
}
