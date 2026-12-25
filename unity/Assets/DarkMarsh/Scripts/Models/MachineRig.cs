using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The metalwork every machine shares: bars, collars, riveted plates, chains, hanging weed and the cage.</summary>
    public abstract class MachineRig : Rig
    {
        protected readonly Rng rng;

        protected MachineRig(int seed) => rng = new Rng(seed);

        protected static Vector2 V(float x, float y) => new Vector2(x, y);

        protected static Vector3 Quarter(float turn) => new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), 0f, Mathf.Sin(turn * Mathf.Deg2Rad));

        /// <summary>A bar with rough, dented sides.</summary>
        protected static void Bar(Shape shape, Vector3 from, Vector3 to, Vector2 thick, Vector2 thin, Vector3 wide, int seed)
        {
            const int count = 11;
            var path = new Vector3[count];
            var radii = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f), dent = 1f + (Noise.Value(i * 0.9f, seed * 3.1f + 40f) - 0.5f) * 0.16f;
                path[i] = Vector3.Lerp(from, to, t);
                radii[i] = Vector2.Lerp(thick, thin, t) * dent;
            }
            shape.Sweep(path, radii, wide, 14, 0.5f);
        }

        protected static void Collar(Shape shape, Vector3 at, Vector3 along, Vector2 size, float height, Vector3 wide)
        {
            along = along.normalized * height * 0.5f;
            shape.Sweep(new[] { at - along, at - along * 0.7f, at + along * 0.7f, at + along }, new[] { size * 0.9f, size, size, size * 0.9f }, wide, 18, 0.5f);
        }

        /// <summary>Torn rope, roots and marsh weed hanging from the metal.</summary>
        protected void Rags(Part part, Vector3 at, float reach, int count, float length)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 from = at + new Vector3(rng.Signed() * reach, rng.Signed() * 0.08f, rng.Signed() * reach * 0.6f);
                float fall = length * rng.Range(0.45f, 1.15f);
                if (i % 3 == 0) part[Slot.Rot].Card(from + Vector3.down * fall * 0.5f, Quarter(rng.Next() * 180f) * rng.Range(0.12f, 0.22f), Vector3.up * fall * 0.5f);
                else part[i % 3 == 1 ? Slot.Rot : Slot.WetBark].Tube(Curve.Through(6, from, from + new Vector3(rng.Signed() * 0.07f, -fall * 0.5f, rng.Signed() * 0.07f), from + new Vector3(rng.Signed() * 0.1f, -fall, rng.Signed() * 0.1f)), Curve.Taper(6, rng.Range(0.018f, 0.038f), 0.004f), 5);
            }
        }

        /// <summary>Heavy bent plates laid over a limb like roof tiles, each with a raised edge and a pair of rivets.</summary>
        protected void Plates(Part part, Vector3 from, Vector3 to, float thick, float thin, int rows, float bolt = 0.055f)
        {
            Vector3 down = (to - from).normalized, spare = Mathf.Abs(down.y) > 0.9f ? Vector3.right : Vector3.up, east = Vector3.Cross(down, spare).normalized, north = Vector3.Cross(east, down);
            float length = (to - from).magnitude, tall = length / rows * 1.3f;
            for (int row = rows - 1; row >= 0; row--)
                for (int k = 0; k < 4; k++)
                {
                    float t = (row + 0.05f) / rows, radius = Mathf.Lerp(thick, thin, t) * rng.Range(0.98f, 1.05f), turn = (k * 90f + row * 45f + rng.Signed() * 5f) * Mathf.Deg2Rad;
                    Vector3 root = Vector3.Lerp(from, to, t);
                    Vector3 At(float a, float v, float lift) => root + (east * Mathf.Cos(turn + a) + north * Mathf.Sin(turn + a)) * (radius * (1f + v * 0.09f) + lift) + down * (tall * v);
                    part[Slot.OldBrass].Surface(9, 5, false, (u, v) =>
                    {
                        // Rolled edges give the plate visible thickness.
                        float edge = Mathf.Min(Mathf.Min(u, 1f - u) * 1.5f, Mathf.Min(v, 1f - v));
                        return At((u - 0.5f) * 1.72f, v, edge < 0.05f ? -radius * 0.09f : (Noise.Value(u * 3f + row * 5f, v * 3f + k * 7f) - 0.5f) * radius * 0.07f);
                    }, root + down * tall * 0.5f, null, radius * 1.4f, tall * 0.7f);
                    for (int s = -1; s <= 1; s += 2) part[Slot.DarkMetal].Blob(At(s * 0.62f, 0.8f, 0f), Vector3.one * bolt, 0f, 0, 5, 7);
                }
        }

        /// <summary>Linked iron rings along a path.</summary>
        protected static void Chain(Shape shape, Vector3[] keys, float link)
        {
            float length = 0f;
            for (int i = 1; i < keys.Length; i++) length += (keys[i] - keys[i - 1]).magnitude;
            int count = Mathf.Max(3, Mathf.RoundToInt(length / (link * 1.45f)));
            Vector3[] path = Curve.Through(count + 1, keys);
            for (int i = 0; i < count; i++)
            {
                Vector3 along = (path[i + 1] - path[i]).normalized, side = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized;
                if (i % 2 == 1) side = Vector3.Cross(along, side);
                var ring = new Vector3[11];
                for (int k = 0; k <= 10; k++)
                {
                    float a = k % 10 * 0.6283f;
                    ring[k] = (path[i] + path[i + 1]) * 0.5f + along * (Mathf.Cos(a) * link) + side * (Mathf.Sin(a) * link * 0.55f);
                }
                shape.Tube(ring, Curve.Taper(11, link * 0.2f, link * 0.2f), 6, 0f, 0, false, false);
            }
        }

        /// <summary>
        /// The round barred window the sprite is held behind. <paramref name="face"/> gives the surface depth at x, y from the
        /// middle. Some bars have been bent outward, but none has given way.
        /// </summary>
        protected void Cage(Part part, Vector3 middle, float radius, Func<float, float, float> face, int bars)
        {
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, face(x, y) + lift);
            var ring = new Vector3[41];
            for (int i = 0; i <= 40; i++) { float a = i % 40 * 9f * Mathf.Deg2Rad; ring[i] = On(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, radius * 0.03f); }
            part[Slot.DarkMetal].Tube(ring, Curve.Taper(41, radius * 0.135f, radius * 0.135f), 12, 0f, 0, false, false);
            for (int i = 0; i < 16; i++) part[Slot.OldBrass].Blob(ring[i * 5 / 2] + Vector3.forward * radius * 0.12f, Vector3.one * radius * 0.055f, 0f, 0, 6, 9);
            for (int i = 0; i < bars; i++)
            {
                float x = ((i + 0.5f) / bars * 2f - 1f) * radius * 0.94f, high = Mathf.Sqrt(Mathf.Max(0.02f, radius * radius - x * x)), push = radius * (0.12f + (i % 3 == 1 ? 0.2f : 0.05f)), lean = (i % 3 == 1 ? 0.09f : 0f) * radius * (i % 2 == 0 ? 1f : -1f);
                part[Slot.DarkMetal].Tube(Curve.Through(12, On(x, -high, 0f), On(x + lean, -high * 0.25f, push), On(x + lean, high * 0.3f, push * 1.1f), On(x, high, 0f)), Curve.Taper(12, radius * 0.062f, radius * 0.062f), 9);
            }
            foreach (float y in new[] { -0.42f, 0.45f })
            {
                float wide = Mathf.Sqrt(1f - y * y) * radius;
                part[Slot.DarkMetal].Sweep(Curve.Through(13, On(-wide, y * radius, 0f), On(-wide * 0.4f, y * radius, radius * 0.24f), On(wide * 0.4f, y * radius, radius * 0.24f), On(wide, y * radius, 0f)), Curve.Radii(13, V(0.06f, 0.03f) * radius, V(0.06f, 0.03f) * radius), Vector3.up, 8, 0.6f);
            }
            // Chained shut from the outside.
            for (int s = -1; s <= 1; s += 2)
                Chain(part[Slot.OldBrass], new[] { On(-s * radius * 1.12f, radius * 0.86f, radius * 0.1f), On(-s * radius * 0.62f, radius * 0.1f, radius * 0.32f), On(s * radius * 0.12f, -radius * 0.56f, radius * 0.34f), On(s * radius * 1.12f, -radius * 0.8f, radius * 0.1f) }, radius * 0.115f);
            Vector3 lock_ = On(0f, -radius * 0.6f, radius * 0.34f);
            part[Slot.DarkMetal].Box(lock_, new Vector3(0.36f, 0.32f, 0.15f) * radius, 0.94f);
            part[Slot.OldBrass].Tube(Curve.Through(9, lock_ + new Vector3(-0.1f, 0.14f, 0f) * radius, lock_ + new Vector3(-0.09f, 0.32f, 0f) * radius, lock_ + new Vector3(0.09f, 0.32f, 0f) * radius, lock_ + new Vector3(0.1f, 0.14f, 0f) * radius), Curve.Taper(9, 0.035f * radius, 0.035f * radius), 8);
            part[Slot.Pupil].Blob(lock_ + new Vector3(0f, 0f, 0.075f) * radius, new Vector3(0.03f, 0.055f, 0.012f) * radius, 0f, 0, 6, 8);
        }
    }
}
