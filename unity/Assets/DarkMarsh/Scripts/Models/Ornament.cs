using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Raised carving that is laid over a finished shape: tracery, crockets, beading, skulls, reaching hands, wax and script.
    /// Most of it follows a <see cref="Skin"/>, so the same arcade can wrap a leg, a pipe or a bell.
    /// </summary>
    public static class Ornament
    {
        /// <summary>A point on a surface. u goes once around from 0 to 1, v goes along from 0 to 1, lift stands off the surface.</summary>
        public delegate Vector3 Skin(float u, float v, float lift);

        /// <summary>The skin of a round or oval limb along a path. Wide is the side the first radius points to, where u is 0.</summary>
        public static Skin Limb(IReadOnlyList<Vector3> path, IReadOnlyList<Vector2> radii, Vector3 wide)
        {
            return (u, v, lift) =>
            {
                float at = Mathf.Clamp01(v) * (path.Count - 1);
                int i = Mathf.Min((int)at, path.Count - 2);
                float t = at - i, angle = u * Mathf.PI * 2f;
                Vector3 forward = (path[Mathf.Min(i + 2, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = (wide - forward * Vector3.Dot(wide, forward)).normalized, other = Vector3.Cross(forward, side);
                Vector2 radius = Vector2.Lerp(radii[i], radii[i + 1], t);
                return Vector3.Lerp(path[i], path[i + 1], t) + side * (Mathf.Cos(angle) * (radius.x + lift)) + other * (Mathf.Sin(angle) * (radius.y + lift));
            };
        }

        /// <summary>A ridge that follows points of the skin.</summary>
        static void Rib(Shape shape, Skin skin, Func<float, Vector2> at, int steps, float thick, int sides = 5)
        {
            var path = new Vector3[steps + 1];
            for (int i = 0; i <= steps; i++) { Vector2 p = at(i / (float)steps); path[i] = skin(p.x, p.y, thick * 0.25f); }
            shape.Tube(path, Curve.Taper(steps + 1, thick, thick), sides);
        }

        /// <summary>A row of pointed niches with cusped heads and a small rose above each pier. From and to are u, so a side can be left bare. V may run downward.</summary>
        public static void Arcade(Shape shape, Skin skin, int bays, float bottom, float top, float thick, float from = 0f, float to = 1f, bool cusps = true)
        {
            float width = (to - from) / bays, spring = Mathf.Lerp(bottom, top, 0.56f);
            for (int b = 0; b < bays; b++)
            {
                float middle = from + (b + 0.5f) * width, half = width * 0.42f;
                Vector2 Arch(float t, float scale)
                {
                    Vector2 p = GothicCraft.ArchOutline(t, half * scale, 0f, 0.56f, 1f);
                    return new Vector2(middle + p.x, Mathf.LerpUnclamped(bottom, top, p.y * Mathf.Lerp(1f, scale, 0.4f)));
                }
                Rib(shape, skin, t => Arch(t, 1f), 14, thick);
                Rib(shape, skin, t => Arch(t, 0.66f), 12, thick * 0.55f, 4);
                if (!cusps) continue;
                // Two cusps turn the head of each niche into a trefoil.
                for (int s = -1; s <= 1; s += 2)
                    Rib(shape, skin, t => new Vector2(middle + s * half * Mathf.Lerp(0.95f, 0.12f, Mathf.Sin(t * Mathf.PI * 0.5f)), Mathf.LerpUnclamped(spring, top, Mathf.Sin(t * Mathf.PI) * 0.22f + t * 0.12f)), 5, thick * 0.6f, 4);
            }
            Rib(shape, skin, t => new Vector2(Mathf.Lerp(from, to, t), bottom), bays * 4, thick * 1.25f);
        }

        /// <summary>A moulding round the limb, with beads on it if wanted.</summary>
        public static void Band(Shape shape, Skin skin, float v, float thick, int beads = 0, Shape beadShape = null, float from = 0f, float to = 1f)
        {
            Rib(shape, skin, t => new Vector2(Mathf.Lerp(from, to, t), v), 24, thick, 6);
            for (int i = 0; i < beads; i++) (beadShape ?? shape).Blob(skin(Mathf.Lerp(from, to, (i + 0.5f) / beads), v, thick * 1.1f), Vector3.one * (thick * 0.75f), 0f, i, 4, 6);
        }

        /// <summary>A twisted rib up a shaft, as on a barley-sugar column.</summary>
        public static void Twist(Shape shape, Skin skin, int strands, float turns, float bottom, float top, float thick)
        {
            for (int k = 0; k < strands; k++) Rib(shape, skin, t => new Vector2(k / (float)strands + t * turns, Mathf.Lerp(bottom, top, t)), 18, thick, 5);
        }

        /// <summary>Curling leaf hooks along an edge, as on the gables of a cathedral.</summary>
        public static void Crockets(Shape shape, IReadOnlyList<Vector3> edge, Vector3 outward, int count, float size)
        {
            Vector3[] keys = Curve.Through(count + 1, System.Linq.Enumerable.ToArray(edge));
            for (int i = 0; i < count; i++)
            {
                Vector3 root = (keys[i] + keys[i + 1]) * 0.5f, along = (keys[i + 1] - keys[i]).normalized, outer = (outward - along * Vector3.Dot(outward, along)).normalized;
                shape.Tube(Curve.Through(7, root - outer * (size * 0.1f), root + outer * (size * 0.55f) - along * (size * 0.15f), root + outer * size + along * (size * 0.2f), root + outer * (size * 0.8f) + along * (size * 0.55f)),
                    new[] { size * 0.34f, size * 0.27f, size * 0.22f, size * 0.24f, size * 0.29f, size * 0.24f, size * 0.08f }, 6);
            }
        }

        /// <summary>A tapering spire with crocketed edges and a bud on top.</summary>
        public static void Spire(Shape shape, Shape bud, Vector3 foot, Vector3 up, Vector3 forward, float width, float height)
        {
            Frame frame = Frame.Facing(foot, forward, up);
            Vector3 At(float x, float y, float z) => frame.Point(new Vector3(x, y, z));
            shape.Tube(new[] { At(0f, 0f, 0f), At(0f, height * 0.16f, 0f), At(0f, height * 0.17f, 0f), At(0f, height, 0f) }, new[] { width * 0.72f, width * 0.72f, width * 0.55f, width * 0.05f }, 4);
            for (int s = 0; s < 4; s++)
            {
                float angle = (s + 0.5f) * Mathf.PI * 0.5f;
                Vector3 outer = frame.X * Mathf.Cos(angle) + frame.Z * Mathf.Sin(angle);
                Crockets(shape, new[] { At(0f, height * 0.2f, 0f) + outer * (width * 0.36f), At(0f, height * 0.9f, 0f) + outer * (width * 0.08f) }, outer, 5, width * 0.34f);
            }
            bud.Blob(At(0f, height * 1.02f, 0f), Vector3.one * (width * 0.17f), 0f, 0, 5, 7);
        }

        /// <summary>A small human skull facing along the frame's z, about one size tall. Jaw is 0 shut to 1 wide open.</summary>
        public static void Skull(Part part, Frame frame, float size, float jaw = 0.2f, bool lower = true, int seed = 0)
        {
            Shape bone = part[Slot.OldBone], dark = part[Slot.Pupil];
            float lean = Noise.Value(seed * 3.7f, 0.5f) - 0.5f;
            Vector3 At(float x, float y, float z) => frame.Point(new Vector3(x * (1f + lean * 0.12f), y, z) * size);
            // Brow, sockets, cheekbones and nose come from pushing a smooth head in and out.
            bone.Surface(14, 11, true, (u, v) =>
            {
                float angle = u * Mathf.PI * 2f, polar = v * Mathf.PI, ring = Mathf.Sin(polar);
                float x = Mathf.Sin(angle) * ring, y = Mathf.Cos(polar), z = Mathf.Cos(angle) * ring;
                float face = Mathf.Clamp01(z * 1.6f), low = Mathf.Clamp01(-y);
                float push = 0f;
                for (int s = -1; s <= 1; s += 2)
                {
                    push -= 0.36f * face * Bump(x - s * 0.4f, y + 0.16f, 0.25f);
                    push += 0.14f * face * Bump(x - s * 0.6f, y + 0.5f, 0.2f);
                }
                push += 0.1f * face * Bump(x * 0.35f, y - 0.14f, 0.13f) - 0.16f * face * Bump(x * 1.3f, y + 0.36f, 0.13f);
                float narrow = 1f - low * low * 0.4f;
                return At(x * 0.36f * narrow * (1f + push), 0.12f + y * 0.44f, (z * (z < 0f ? 0.5f : 0.42f) * (1f - low * 0.12f)) * (1f + push));
            }, At(0f, 0.12f, 0f));
            for (int s = -1; s <= 1; s += 2) dark.Place(At(s * 0.135f, 0.05f, 0.262f), frame.Euler).Blob(Vector3.zero, new Vector3(0.105f, 0.095f, 0.06f) * size, 0f, 0, 5, 8);
            dark.Place(At(0f, -0.085f, 0.3f), frame.Euler).Blob(Vector3.zero, new Vector3(0.042f, 0.065f, 0.04f) * size, 0f, 0, 4, 5);
            dark.ResetPlace();
            float drop = -0.27f - jaw * 0.2f;
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3) * 0.33f, x = Mathf.Sin(a) * 0.2f, z = 0.1f + Mathf.Cos(a) * 0.24f;
                bone.Tube(new[] { At(x, -0.2f, z), At(x, -0.3f, z + 0.005f) }, new[] { 0.03f * size, 0.018f * size }, 4);
                if (lower && i > 0 && i < 6) bone.Tube(new[] { At(x * 0.95f, drop - 0.06f, z - 0.02f), At(x * 0.95f, drop + 0.03f, z - 0.01f) }, new[] { 0.027f * size, 0.016f * size }, 4);
            }
            if (!lower) return;
            bone.Tube(Curve.Through(11, At(-0.26f, -0.04f, 0.02f), At(-0.22f, drop, 0.06f), At(-0.09f, drop - 0.08f, 0.31f), At(0.09f, drop - 0.08f, 0.31f), At(0.22f, drop, 0.06f), At(0.26f, -0.04f, 0.02f)),
                Curve.Taper(11, 0.05f * size, 0.05f * size), 6);
        }

        static float Bump(float x, float y, float width) => Mathf.Exp(-(x * x + y * y) / (width * width));

        /// <summary>Skulls set side by side round a limb, looking out.</summary>
        public static void SkullBand(Part part, Skin skin, float v, int count, float size, Vector3 up, float from = 0f, float to = 1f, int seed = 0)
        {
            var rng = new Rng(900 + seed);
            for (int i = 0; i < count; i++)
            {
                float u = Mathf.Lerp(from, to, (i + 0.5f) / count);
                Vector3 root = skin(u, v, -size * 0.12f), outward = (skin(u, v, 1f) - skin(u, v, 0f)).normalized;
                Vector3 tilted = up + Vector3.Cross(up, outward) * (rng.Signed() * 0.22f);
                Skull(part, Frame.Facing(root, outward + up * (rng.Signed() * 0.2f - 0.1f), tilted), size * rng.Range(0.88f, 1.08f), rng.Next() * 0.7f, rng.Next() > 0.25f, seed * 31 + i);
            }
        }

        /// <summary>
        /// A thin hand and wrist reaching out from inside. The frame's z is the way it reaches and y is the back of the hand.
        /// About one size long from wrist to fingertip. Curl is 0 stretched to 1 clutching.
        /// </summary>
        public static void Hand(Shape shape, Frame frame, float size, float curl, int seed = 0)
        {
            var rng = new Rng(700 + seed);
            Vector3 At(float x, float y, float z) => frame.Point(new Vector3(x, y, z) * size);
            shape.Sweep(new[] { At(0f, 0f, -0.45f), At(0f, 0f, -0.1f), At(0f, 0.015f, 0.02f), At(0f, 0.02f, 0.2f), At(0f, 0.01f, 0.4f) },
                new[] { new Vector2(0.09f, 0.075f) * size, new Vector2(0.07f, 0.055f) * size, new Vector2(0.09f, 0.05f) * size, new Vector2(0.17f, 0.05f) * size, new Vector2(0.18f, 0.045f) * size }, frame.X, 6);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                float x = thumb ? -0.12f : -0.135f + f * 0.09f, reach = (thumb ? 0.42f : new[] { 0.5f, 0.6f, 0.57f, 0.44f }[f]) * rng.Range(0.95f, 1.1f), bend = curl * rng.Range(0.75f, 1.2f), spread = thumb ? -1.1f : (f - 1.5f) * 0.16f;
                Vector3 at = At(x, 0.02f, thumb ? 0.1f : 0.38f), prior = at;
                float pitch = thumb ? 0.2f : -0.1f;
                var path = new Vector3[7];
                path[0] = at;
                for (int j = 0; j < 3; j++)
                {
                    pitch += bend * 0.95f + 0.06f;
                    Vector3 way = frame.Direction(new Vector3(Mathf.Sin(spread), -Mathf.Sin(pitch), Mathf.Cos(spread) * Mathf.Cos(pitch)));
                    Vector3 next = at + way * (reach * size * (0.44f - j * 0.09f));
                    path[j * 2 + 1] = Vector3.Lerp(at, next, 0.5f);
                    path[j * 2 + 2] = at = next;
                }
                // Swollen knuckles, thin between them, and a long nail.
                shape.Tube(path, new[] { 0.042f * size, 0.027f * size, 0.036f * size, 0.022f * size, 0.03f * size, 0.02f * size, 0.006f * size }, 5);
            }
        }

        /// <summary>Lines of raised letters nobody can read, set round the skin.</summary>
        public static void Script(Shape shape, Skin skin, int letters, float bottom, float top, float thick, int seed, float from = 0f, float to = 1f)
        {
            var rng = new Rng(500 + seed);
            float step = (to - from) / letters;
            for (int i = 0; i < letters; i++)
            {
                float u = from + (i + 0.5f) * step, half = step * 0.3f;
                float V(float t) => Mathf.Lerp(bottom, top, t);
                shape.Tube(new[] { skin(u, V(0f), 0f), skin(u, V(rng.Range(0.8f, 1f)), 0f) }, new[] { thick, thick }, 4);
                int kind = (int)(rng.Next() * 4f);
                float y = rng.Range(0.3f, 0.8f), s = rng.Next() < 0.5f ? -1f : 1f;
                if (kind != 0) shape.Tube(new[] { skin(u, V(y), 0f), skin(u + s * half, V(y + 0.2f), 0f) }, new[] { thick, thick * 0.6f }, 4);
                if (kind > 1) shape.Tube(new[] { skin(u, V(y - 0.25f), 0f), skin(u - s * half, V(y), 0f) }, new[] { thick, thick * 0.6f }, 4);
                if (kind == 3) shape.Blob(skin(u + s * half, V(0.1f), 0f), Vector3.one * (thick * 1.3f), 0f, 0, 4, 5);
            }
        }

        /// <summary>Old wax that ran down from a point and set. Down need not be straight down.</summary>
        public static void WaxRuns(Shape shape, Vector3 from, Vector3 across, Vector3 down, Vector3 outward, int runs, float width, float length, int seed)
        {
            var rng = new Rng(300 + seed);
            for (int i = 0; i < runs; i++)
            {
                float x = (i + 0.5f) / runs - 0.5f, drop = length * rng.Range(0.35f, 1f), thick = width / runs * rng.Range(0.45f, 0.75f);
                Vector3 root = from + across * (x * width), foot = root + down * drop + outward * (thick * 0.4f);
                shape.Tube(new[] { root, Vector3.Lerp(root, foot, 0.4f) + across * (rng.Signed() * thick * 0.5f), Vector3.Lerp(root, foot, 0.85f), foot, foot + down * (thick * 1.1f) }, new[] { thick, thick * 0.7f, thick * 0.6f, thick * 0.95f, thick * 0.2f }, 6);
            }
        }

        /// <summary>A string of beads hanging along a curve, with a tooth every fifth bead.</summary>
        public static void Beads(Part part, Vector3[] keys, float bead, Slot slot = Slot.OldBone)
        {
            float length = 0f;
            for (int i = 1; i < keys.Length; i++) length += (keys[i] - keys[i - 1]).magnitude;
            int count = Mathf.Max(3, Mathf.RoundToInt(length / (bead * 2.3f)));
            Vector3[] path = Curve.Through(count, keys);
            part[Slot.Rope].Tube(path, Curve.Taper(count, bead * 0.22f, bead * 0.22f), 4);
            for (int i = 0; i < count; i++)
            {
                if (i % 5 == 4) part[Slot.OldBone].Tube(new[] { path[i], path[i] + Vector3.down * (bead * 2.6f), path[i] + Vector3.down * (bead * 4f) }, new[] { bead * 0.9f, bead * 0.6f, bead * 0.08f }, 5);
                else part[slot].Blob(path[i], Vector3.one * bead, 0.1f, i, 3, 5);
            }
        }

        /// <summary>Iron staples across a split, as if something had been closed up from outside.</summary>
        public static void Staples(Shape shape, Skin skin, Func<float, Vector2> split, int count, float width, float thick)
        {
            for (int i = 0; i < count; i++)
            {
                Vector2 at = split((i + 0.5f) / count);
                shape.Tube(new[] { skin(at.x - width, at.y, -thick), skin(at.x - width, at.y, thick * 1.6f), skin(at.x + width, at.y, thick * 1.6f), skin(at.x + width, at.y, -thick) }, Curve.Taper(4, thick, thick), 5);
            }
        }
    }
}
