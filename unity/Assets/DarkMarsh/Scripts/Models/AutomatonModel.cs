using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    public enum AutomatonKind { Crawler, Warden }

    /// <summary>
    /// The smaller machines. A warden (3.4 m) is a verger in torn vestments, far too tall and thin, whose right arm is long enough
    /// to drag its shears along the ground behind it; its feet hang toes down like a hanged man's, and a broken china face is wired
    /// over the jaw it really has. A crawler (1.4 m) is a little shrine carried on six long limbs that end in human hands, with a wax
    /// face hung upside down over its door and a second mouth where the brow should be.
    /// Each has a fire sprite shut behind a pointed arch in its chest. Origin at the feet.
    /// </summary>
    public sealed class AutomatonModel : MachineRig
    {
        public readonly AutomatonKind Kind;
        public readonly Part Root, Body, Head;
        /// <summary>The two striking limbs, right first. A crawler's are its front pair.</summary>
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2];
        /// <summary>A warden's thighs and shins.</summary>
        public readonly Part[] Legs = new Part[2], Shins = new Part[2];
        public readonly SpriteBody Sprite;
        readonly Part jaw, mask, skirt, bell, blade, panes;
        Part barsLeft, barsRight;
        readonly Part[] uppers = new Part[6], lowers = new Part[6], hands = new Part[6];
        Vector3 baseCrawlerMaskEuler, baseHeadEuler;

        public struct Pose
        {
            public float Time, Stride, StrideAmount;
            /// <summary>Degrees the head is turned from the body.</summary>
            public float Look;
            public float Anger, Flinch, Broken;
            /// <summary>0 at rest, 1 raised, 2 landed.</summary>
            public float Strike;
            /// <summary>1 while a crawler lies folded up in the water with only its candles showing.</summary>
            public float Folded;
            /// <summary>1 at the height of a warden's toll, head thrown back and pipes sounding.</summary>
            public float Toll;
            public bool Empty;
        }

        bool Small => Kind == AutomatonKind.Crawler;
        public Vector3 CageMiddle => Small ? new Vector3(0f, 0.02f, 0f) : new Vector3(0f, 0.56f, 0.02f);
        public float CageRadius => Small ? 0.22f : 0.3f;

        // A crawler's upper limb, lower limb and the height its wrists are carried at.
        const float Upper = 0.74f, Lower = 1.16f, Wrist = 0.115f;
        // A warden's hip height, leg bones, arm bones and the reach from its right elbow to the tip of the shears.
        const float Hip = 1.53f, Thigh = 0.80f, Shin = 0.83f, ArmBone = 0.80f, ShearReach = 1.98f, ShortArm = 0.56f, ShortFore = 0.52f;
        const float ShearTurn = 58f, Pivot = 1.02f;
        static readonly Vector3 ShearTip = new Vector3(0f, -ShearReach, 0f);

        public AutomatonModel(AutomatonKind kind) : base(kind == AutomatonKind.Crawler ? 19 : 23)
        {
            Kind = kind;
            Root = Add(kind.ToString(), null, Vector3.zero);
            Body = Add("Body", Root, new Vector3(0f, Small ? 0.72f : Hip, 0f));
            Head = Add("Head", Body, Small ? new Vector3(0f, 0.29f, 0.04f) : new Vector3(0f, 1.05f, 0.10f));
            Sprite = new SpriteBody(this, Body, CageMiddle + (Small ? new Vector3(0f, -0.05f, 0.13f) : new Vector3(0f, -0.05f, 0.01f)), Small ? 0.32f : 0.42f);
            if (Small)
            {
                mask = Add("Mask", Head, new Vector3(0f, 0.15f, 0.28f));
                jaw = Add("Jaw", mask, Vector3.zero);
                // The windows are a part of their own, so that they can go dark.
                panes = Add("Windows", Body, Vector3.zero);
                BuildCrawler();
            }
            else
            {
                mask = Add("Mask", Head, new Vector3(0f, 0.44f, 0.21f));
                jaw = Add("Jaw", Head, new Vector3(-0.13f, 0.27f, 0.11f));
                skirt = Add("Shroud", Body, Vector3.zero);
                bell = Add("Bell", Body, new Vector3(-0.33f, 1.13f, -0.30f));
                BuildWarden();
                blade = Add("Upper blade", Forearms[0], new Vector3(0f, -Pivot, 0f));
                ShearBlade(blade, Vector3.zero, 1f);
            }
            foreach (Part part in Parts) GothicCraft.ProjectPart(part, Small ? 1.8f : 1.15f);
            Apply(default);
        }

        // ---- shared craft ----

        /// <summary>A long bone with swollen ends.</summary>
        static void LongBone(Shape shape, Vector3 from, Vector3 to, float radius, Vector3 bow, int sides = 6)
        {
            Vector3 middle = (from + to) * 0.5f + bow;
            shape.Sweep(Curve.Through(7, from, Vector3.Lerp(from, middle, 0.5f) + bow * 0.25f, middle, Vector3.Lerp(to, middle, 0.5f) + bow * 0.25f, to),
                Curve.Radii(7, V(1.35f, 1.35f) * radius, V(1.05f, 0.95f) * radius, V(0.72f, 0.66f) * radius, V(1.0f, 0.95f) * radius, V(1.5f, 1.35f) * radius), Vector3.right, Mathf.Min(sides, 6), 1.4f);
        }

        /// <summary>A finger bone: two knobs and a thin waist.</summary>
        static void Phalanx(Shape shape, Vector3 from, Vector3 to, float radius, int sides = 5)
        {
            shape.Tube(new[] { from, Vector3.Lerp(from, to, 0.45f), Vector3.Lerp(from, to, 0.86f), to },
                new[] { radius * 1.2f, radius * 0.66f, radius * 1.25f, radius * 0.9f }, sides, 0f, 0, false, true, 1.4f);
        }

        /// <summary>Strands of bone, sinew and iron wound round each other along a limb.</summary>
        static void Braid(Part part, Vector3 from, Vector3 to, float radius, float turns, int steps, params (Slot slot, float thick)[] strands)
        {
            steps = Mathf.Max(5, (steps * 3 + 2) / 4);
            Vector3 along = (to - from).normalized, east = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, north = Vector3.Cross(east, along);
            for (int k = 0; k < strands.Length; k++)
            {
                var path = new Vector3[steps + 1];
                var radii = new float[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps, a = (k / (float)strands.Length + t * turns) * Mathf.PI * 2f, wide = radius * (0.45f + 0.55f * Mathf.Sin(t * Mathf.PI)) * (1f + 0.15f * Mathf.Sin(t * 17f + k * 2f));
                    path[i] = Vector3.Lerp(from, to, t) + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * wide;
                    radii[i] = strands[k].thick * (0.85f + 0.3f * Noise.Value(t * 9f, k * 3f + 2f));
                }
                part[strands[k].slot].Tube(path, radii, 4, 0f, 0, false, true, 1.4f);
            }
        }

        /// <summary>A band of metal clamped round a limb.</summary>
        static void Clamp(Shape shape, Vector3 at, Vector3 along, float radius, float thick, int sides = 9)
        {
            along = along.normalized * thick;
            shape.Tube(new[] { at - along, at - along * 0.7f, at + along * 0.7f, at + along }, new[] { radius * 0.92f, radius + thick * 0.6f, radius + thick * 0.6f, radius * 0.92f }, sides);
        }

        /// <summary>A strip of grave linen wound round a limb.</summary>
        static void Wrap(Shape shape, Vector3 from, Vector3 to, float radius, int turns, float width)
        {
            Vector3 along = (to - from).normalized, east = Vector3.Cross(along, Mathf.Abs(along.y) > 0.9f ? Vector3.forward : Vector3.up).normalized, north = Vector3.Cross(east, along);
            int count = turns * 7;
            shape.Surface(count, 2, false, (u, v) =>
            {
                float a = u * turns * Mathf.PI * 2f, w = (v - 0.5f) * width, slack = 1f + 0.12f * Mathf.Sin(a * 2.3f);
                return Vector3.Lerp(from, to, u) + along * w + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * (radius * slack * (v == 0.5f ? 1.08f : 1f));
            }, (from + to) * 0.5f, null, turns * 1.5f, 0.3f);
        }

        /// <summary>A ragged strip of cloth, thin at its torn end.</summary>
        static void Tatter(Shape shape, Vector3 root, Vector3 across, Vector3 fall, float width, int seed)
        {
            Vector3 out_ = Vector3.Cross(across, fall).normalized;
            shape.Surface(2, 6, false, (u, v) =>
            {
                float edge = 1f - 0.75f * v * v - 0.4f * Noise.Value(v * 7f + seed, u * 2f + seed * 1.7f) * v, sway = Mathf.Sin(v * 5f + seed) * 0.05f * v;
                return root + fall * (v * (1f - 0.12f * Mathf.Abs(u - 0.5f))) + across * ((u - 0.5f) * width * edge + sway) + out_ * (Mathf.Sin(v * 4f + seed * 2f + u * 2f) * width * 0.35f * v);
            }, root + fall * 0.5f - out_ * 5f, null, 0.5f, 1.2f);
        }

        /// <summary>Thin church candles of uneven height, standing in the wax they have lost, with individual animated flames.</summary>
        void Candles(Part part, Vector3 at, Vector2 spread, int count, float height, float thick)
        {
            part[Slot.Wax].Blob(at, new Vector3(spread.x * 1.1f, thick * 1.3f, spread.y * 1.15f), 0.4f, count, 6, 10);
            int maxFlames = count <= 4 ? count : 4;
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f, far = i == 0 ? 0f : Mathf.Sqrt(i / (float)count);
                Vector3 root = at + new Vector3(Mathf.Cos(a) * spread.x * far, 0f, Mathf.Sin(a) * spread.y * far), tip = root + new Vector3(rng.Signed() * 0.015f, height * rng.Range(0.35f, 1f), rng.Signed() * 0.015f);
                float r = thick * rng.Range(0.75f, 1.15f);
                part[Slot.Wax].Tube(new[] { root, Vector3.Lerp(root, tip, 0.3f), Vector3.Lerp(root, tip, 0.8f), tip }, new[] { r * 1.7f, r * 1.05f, r, r * 1.12f }, 7, 0.2f, i + 3);
                if (i % 3 == 0) part[Slot.Wax].Blob(Vector3.Lerp(tip, root, 0.25f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.9f, new Vector3(r * 0.4f, (tip.y - root.y) * 0.26f, r * 0.4f), 0f, 0, 4, 5);
                if (i < maxFlames) AddFlame(part, tip + Vector3.up * (thick * 0.45f), Mathf.Max(0.088f, height * 0.48f), thick * 1.25f);
            }
        }

        /// <summary>
        /// The bones of a human hand from the wrist at the origin, fingers along +z and back of the hand up, every bone apart and
        /// strung on sinew, with long dark nails. Drop is how far the fingertips fall below the wrist.
        /// </summary>
        static void BoneHand(Part part, Vector3 at, Vector3 euler, float length, float drop, float spread, float side)
        {
            Frame frame = Frame.At(at, euler);
            Shape bone = part[Slot.OldBone], sinew = part[Slot.Flesh], nail = part[Slot.Pupil];
            bone.Place(at, euler).Blob(new Vector3(0f, 0f, 0.01f * length), new Vector3(0.10f, 0.065f, 0.075f) * length, 0.25f, 3, 5, 8);
            bone.ResetPlace();
            sinew.Place(at, euler).Blob(new Vector3(0f, -0.006f * length, 0.12f * length), new Vector3(0.080f, 0.022f, 0.14f) * length, 0.3f, 5, 4, 7);
            sinew.ResetPlace();
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 0;
                float turn = (thumb ? -58f : (f - 2.4f) * 15f) * spread * side * Mathf.Deg2Rad, long_ = length * (thumb ? 0.66f : f == 1 ? 0.95f : f == 2 ? 1.06f : f == 3 ? 1f : 0.8f);
                Vector3 out_ = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), root = new Vector3((thumb ? -0.08f : (f - 2.4f) * 0.045f) * side, 0f, 0.05f) * length;
                // Palm bone, two finger joints and the nail bone, arched so that only the tip touches.
                Vector3 k = root + out_ * long_ * (thumb ? 0.18f : 0.27f) + Vector3.up * (0.045f * length - drop * 0.05f), a = root + out_ * long_ * 0.52f + Vector3.up * (0.085f * length - drop * 0.14f), b = root + out_ * long_ * 0.74f + Vector3.up * (0.09f * length - drop * 0.27f), c = root + out_ * long_ * 0.90f + Vector3.up * (-drop * 0.62f), d = root + out_ * long_ * 0.97f + Vector3.down * drop;
                float r = length * (thumb ? 0.036f : 0.032f);
                Vector3 P(Vector3 p) => frame.Point(p);
                Phalanx(bone, P(root), P(k), r * 0.95f);
                Phalanx(bone, P(k), P(a), r * 1.12f, 6);
                Phalanx(bone, P(a), P(b), r);
                Phalanx(bone, P(b), P(c), r * 0.85f);
                nail.Tube(new[] { P(Vector3.Lerp(b, c, 0.9f)), P(Vector3.Lerp(c, d, 0.45f) + Vector3.up * r * 0.3f), P(d) }, new[] { r * 0.75f, r * 0.62f, r * 0.12f }, 5);
                Vector3 up = Vector3.up * r * 1.15f;
                sinew.Tube(new[] { P(up * 0.6f), P(Vector3.Lerp(root, k, 0.6f) + up), P(k + up * 1.1f), P(Vector3.Lerp(k, a, 0.6f) + up * 0.6f) }, new[] { r * 0.34f, r * 0.28f, r * 0.36f, r * 0.1f }, 4);
            }
        }

        /// <summary>A small old skull for joints, bands and belts, facing along the frame's z.</summary>
        static void Relic(Part part, Frame frame, float size, int seed)
        {
            Shape bone = part[Slot.OldBone], dark = part[Slot.Pupil];
            float lean = (Noise.Value(seed * 3.7f, 0.5f) - 0.5f) * 0.3f;
            Vector3 At(float x, float y, float z) => frame.Point(new Vector3(x + lean * y, y, z) * size);
            static float Near(float x, float y, float w) => Mathf.Exp(-(x * x + y * y) / (w * w));
            bone.Surface(10, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, polar = v * Mathf.PI, ring = Mathf.Sin(polar), x = Mathf.Sin(a) * ring, y = Mathf.Cos(polar), z = Mathf.Cos(a) * ring, front = Mathf.Clamp01(z * 1.6f), low = Mathf.Clamp01(-y), wide = Mathf.Abs(x);
                float push = 1f + front * (0.16f * Near(wide - 0.62f, y + 0.46f, 0.22f) - 0.36f * Near(wide - 0.4f, y + 0.14f, 0.24f) + 0.14f * Near(x * 0.35f, y - 0.14f, 0.14f) - 0.20f * Near(wide - 0.55f, y + 0.78f, 0.22f));
                return At(x * 0.36f * (1f - low * low * 0.42f) * push, 0.12f + y * (y < 0f ? 0.52f : 0.42f), z * (z < 0f ? 0.5f : 0.42f) * push);
            }, At(0f, 0.12f, 0f));
            for (int s = -1; s <= 1; s += 2) dark.Place(At(s * 0.135f, 0.055f, 0.265f), frame.Euler).Blob(Vector3.zero, new Vector3(0.088f, 0.070f, 0.05f) * size, 0f, 0, 4, 6);
            dark.Place(At(0f, -0.09f, 0.31f), frame.Euler).Blob(Vector3.zero, new Vector3(0.042f, 0.07f, 0.04f) * size, 0f, 0, 3, 5);
            dark.Place(At(0f, -0.31f, 0.17f), frame.Euler).Blob(Vector3.zero, new Vector3(0.18f, 0.05f, 0.13f) * size, 0f, 0, 3, 7);
            dark.ResetPlace();
            for (int i = 0; i < 6; i++)
            {
                if (i == seed % 6) continue;
                float a = (i - 2.5f) * 0.36f;
                bone.Tube(new[] { At(Mathf.Sin(a) * 0.2f, -0.25f, 0.1f + Mathf.Cos(a) * 0.23f), At(Mathf.Sin(a) * 0.19f, -0.42f, 0.08f + Mathf.Cos(a) * 0.24f) }, new[] { 0.036f * size, 0.024f * size }, 4);
            }
        }

        /// <summary>A leaf hook, as grows along the gables of a cathedral.</summary>
        static void Crocket(Shape shape, Vector3 root, Vector3 outward, Vector3 along, float size)
        {
            shape.Tube(new[] { root - outward * size * 0.1f, root + outward * size * 0.6f - along * size * 0.1f, root + outward * size * 1.0f + along * size * 0.3f, root + outward * size * 0.66f + along * size * 0.74f },
                new[] { size * 0.36f, size * 0.17f, size * 0.29f, size * 0.03f }, 4, 0f, 0, false, false);
        }

        /// <summary>A pinnacle: a panelled shaft, four small gables and a hooked spire with a gilt bud.</summary>
        static void Pinnacle(Part part, Vector3 foot, Vector3 up, Vector3 outward, float width, float height)
        {
            Frame f = Frame.Facing(foot, outward, up);
            Shape stone = part[Slot.Stone];
            Vector3 P(float x, float y, float z) => f.Point(new Vector3(x * width, y * height, z * width));
            stone.Tube(new[] { P(0f, 0f, 0f), P(0f, 0.36f, 0f), P(0f, 0.37f, 0f), P(0f, 0.43f, 0f), P(0f, 0.44f, 0f), P(0f, 1f, 0f) }, new[] { width * 0.60f, width * 0.56f, width * 0.78f, width * 0.78f, width * 0.46f, width * 0.05f }, 4);
            for (int k = 0; k < 4; k++)
            {
                float a = (k + 0.5f) * Mathf.PI * 0.5f;
                Vector3 o = f.X * Mathf.Cos(a) + f.Z * Mathf.Sin(a), side = f.X * -Mathf.Sin(a) + f.Z * Mathf.Cos(a), m = f.Point(Vector3.up * height * 0.40f) + o * width * 0.44f;
                stone.Tube(new[] { m - side * width * 0.5f, m + f.Y * height * 0.17f, m + side * width * 0.5f }, new[] { width * 0.09f, width * 0.10f, width * 0.09f }, 4);
                for (int j = 0; j < 3; j++)
                {
                    float t = 0.54f + j * 0.14f, r = Mathf.Lerp(0.46f, 0.05f, (t - 0.44f) / 0.56f) * width * 0.9f, b = a + (j % 2) * Mathf.PI * 0.25f;
                    Vector3 hook = f.X * Mathf.Cos(b) + f.Z * Mathf.Sin(b);
                    Crocket(stone, f.Point(Vector3.up * t * height) + hook * r * 0.8f, hook, f.Y, width * (0.36f - j * 0.06f));
                }
            }
            part[Slot.Gilt].Blob(P(0f, 1.02f, 0f), new Vector3(0.15f, 0.20f, 0.15f) * width, 0f, 0, 4, 6);
        }

        /// <summary>A slender shaft with a moulded base, a ring at its middle and a leaf capital.</summary>
        static void Colonnette(Shape shape, Func<float, Vector3> at, float radius)
        {
            float[] t = { 0f, 0.035f, 0.05f, 0.44f, 0.455f, 0.49f, 0.505f, 0.88f, 0.90f, 0.96f, 1f }, r = { 1.8f, 1.7f, 1f, 0.9f, 1.4f, 1.4f, 0.9f, 0.95f, 1.3f, 1.9f, 2f };
            var path = new Vector3[t.Length];
            for (int i = 0; i < t.Length; i++) { path[i] = at(t[i]); r[i] *= radius; }
            shape.Tube(path, r, 7, 0f, 0, true);
        }

        /// <summary>
        /// Somebody's face pressed out through cloth or stone from inside, mouth open. Sheet gives the undisturbed stuff at so many
        /// metres across and up from the middle of the face, so the edge of the patch lies on it. The frame's z is outward.
        /// </summary>
        static void PressedFace(Shape shape, Func<float, float, Vector3> sheet, Frame frame, float size, float scream, int seed)
        {
            shape.Surface(13, 15, false, (u, v) =>
            {
                float x = (u - 0.5f) * 0.25f, y = Mathf.Lerp(0.29f, -0.07f, v), e = new Vector2(x / 0.080f, (y - 0.112f) / 0.135f).magnitude, wide = Mathf.Abs(x);
                float on = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1.42f - e) / 0.72f));
                float Pit(float cx, float cy, float w, float h) { float dx = (wide - cx) / w, dy = (y - cy) / h; return Mathf.Exp(-dx * dx - dy * dy); }
                float z = Mathf.Max(0.02f, Face.Front(x, y, 0.8f).z) - 0.024f * Pit(Face.EyeSpread, 0.112f, 0.019f, 0.013f) - scream * 0.052f * Pit(0f, 0.034f, 0.021f, 0.026f) + scream * 0.006f * Pit(0.026f, 0.036f, 0.009f, 0.03f);
                // The stuff is stretched, so folds run off the brow and the jaw.
                float fold = Mathf.Sin(Mathf.Atan2(y - 0.1f, x) * 9f + seed) * 0.006f * Mathf.Clamp01(e - 0.55f) * on;
                return Vector3.Lerp(sheet(x * size, (y - 0.112f) * size) + frame.Z * 0.0015f, frame.Point(new Vector3(x, y - 0.112f, z - 0.018f) * size), on) + frame.Z * fold;
            }, frame.Point(Vector3.back), null, 1f, 1f);
        }

        /// <summary>Letters nobody can read, scratched or sewn along a skin. Each is a stave with one or two strokes.</summary>
        static void Runes(Shape shape, Ornament.Skin skin, int letters, float bottom, float top, float thick, int seed, float from = 0f, float to = 1f)
        {
            float step = (to - from) / letters;
            for (int i = 0; i < letters; i++)
            {
                float u = from + (i + 0.5f) * step, a = Noise.Value(i * 1.71f, seed * 2.3f), b = Noise.Value(i * 2.37f + 5f, seed * 1.9f), s = a < 0.5f ? -1f : 1f, half = step * 0.34f;
                Vector3 P(float x, float y) => skin(u + x * half, Mathf.LerpUnclamped(bottom, top, y), 0f);
                void Stroke(Vector3 p, Vector3 q, float end) => shape.Tube(new[] { p, q }, new[] { thick, thick * end }, 3, 0f, 0, false, false);
                Stroke(P(0f, a > 0.6f ? -0.12f : 0f), P(0f, 0.8f + b * 0.3f), 0.7f);
                Stroke(P(0f, 0.35f + b * 0.4f), P(s, 0.62f + b * 0.45f), 0.5f);
                if (b > 0.42f) Stroke(P(0f, 0.55f - a * 0.3f), P(-s, 0.70f - a * 0.7f), 0.5f);
                if (a > 0.55f) Stroke(P(-0.7f, 0.02f), P(0.7f, 0.02f), 1f);
            }
        }

        /// <summary>A row of plain pointed arches, one inside another. Cheap enough for small things.</summary>
        static void Arches(Shape shape, Ornament.Skin skin, int bays, float bottom, float top, float thick, float from, float to)
        {
            float width = (to - from) / bays;
            for (int b = 0; b < bays; b++)
                foreach (float size in new[] { 1f, 0.6f })
                {
                    var path = new Vector3[8];
                    for (int i = 0; i < 8; i++) { Vector2 p = GothicCraft.ArchOutline(i / 7f, width * 0.45f * size, 0f, 0.5f, 1f); path[i] = skin(from + (b + 0.5f) * width + p.x, Mathf.Lerp(bottom, top, p.y * Mathf.Lerp(0.75f, 1f, (size - 0.6f) * 2.5f)), 0f); }
                    shape.Tube(path, Curve.Taper(8, thick * size, thick * size), 4);
                }
        }

        /// <summary>A grave key with a ringed bow and cut teeth, hanging from its bow.</summary>
        static void Key(Shape shape, Vector3 top, Vector3 across, float size)
        {
            var bow = new Vector3[8];
            for (int i = 0; i < 8; i++) { float a = i % 7 / 7f * Mathf.PI * 2f; bow[i] = top + (Vector3.up * (Mathf.Cos(a) * 0.13f - 0.13f) + across * (Mathf.Sin(a) * 0.12f)) * size; }
            shape.Tube(bow, Curve.Taper(8, 0.032f * size, 0.032f * size), 4, 0f, 0, false, false);
            shape.Tube(new[] { top + Vector3.down * 0.26f * size, top + Vector3.down * 0.31f * size, top + Vector3.down * 0.35f * size, top + Vector3.down * size }, new[] { 0.04f * size, 0.065f * size, 0.036f * size, 0.034f * size }, 5);
            for (int i = 0; i < 3; i++) shape.Tube(new[] { top + Vector3.down * (0.80f + i * 0.075f) * size, top + (Vector3.down * (0.80f + i * 0.075f) + across * (0.20f - i % 2 * 0.07f)) * size }, new[] { 0.034f * size, 0.030f * size }, 4);
        }

        static void LittleBell(Part part, Vector3 at, float size)
        {
            Vector3 D(float y) => at + Vector3.down * y * size;
            part[Slot.OldBrass].Tube(new[] { D(0f), D(0.12f), D(0.22f), D(0.55f), D(0.85f), D(1f) }, new[] { 0.06f * size, 0.10f * size, 0.27f * size, 0.34f * size, 0.42f * size, 0.52f * size }, 9, 0f, 0, true, false);
            part[Slot.Pupil].Blob(D(0.98f), new Vector3(0.40f, 0.10f, 0.40f) * size, 0f, 0, 3, 7);
            part[Slot.OldBone].Blob(D(1.08f), Vector3.one * 0.12f * size, 0f, 0, 4, 5);
        }

        /// <summary>
        /// The arched door in front of the sprite: a carved and hooked arch, dark behind, four bars of which two are bent out and one
        /// has snapped. Face gives the depth of the front at x and y from the middle.
        /// </summary>
        void Door(Part part, Vector3 middle, float halfW, float bottom, float spring, float apex, float scale, Func<float, float, float> face)
        {
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, face(x, y) + lift);
            GothicCraft.PointedArch(part[Slot.Stone], middle, halfW * 1.16f, bottom, spring, apex + 0.10f * scale, face, 0f, V(0.10f, 0.13f) * scale, 22, 6);
            GothicCraft.PointedArch(part[Slot.Gilt], middle, halfW * 1.02f, bottom, spring, apex, face, 0.07f * scale, V(0.035f, 0.045f) * scale, 22, 5);
            // Teeth set in the hollow of the arch, all the way round. They were not always stone.
            for (int i = 0; i < 24; i++)
            {
                float t = (i + 0.5f) / 24f;
                Vector2 p = GothicCraft.ArchOutline(t, halfW * 1.15f, bottom, spring, apex + 0.09f * scale), q = GothicCraft.ArchOutline(t, halfW * 1.05f, bottom, spring, apex + 0.02f * scale);
                part[Slot.Fang].Tube(new[] { On(p.x, p.y, 0.105f * scale), On(q.x, q.y, (0.120f + i * 7 % 5 * 0.006f) * scale) }, new[] { (0.021f + i * 3 % 4 * 0.002f) * scale, 0.006f * scale }, 4);
            }
            // Leaf hooks climb the outside of the arch to a bud.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 6; k++)
                {
                    float t = Mathf.Lerp(0.25f, 0.475f, k / 5f);
                    Vector2 p = GothicCraft.ArchOutline(t, halfW * 1.24f, bottom, spring, apex + 0.17f * scale), q = GothicCraft.ArchOutline(t + 0.02f, halfW * 1.24f, bottom, spring, apex + 0.17f * scale);
                    Vector3 along = On(q.x, q.y, 0f) - On(p.x, p.y, 0f), root = On(p.x, p.y, 0.03f * scale);
                    if (s > 0) { along = Vector3.Scale(along, new Vector3(-1f, 1f, 1f)); root.x = 2f * middle.x - root.x; }
                    along = along.normalized;
                    Vector3 outward = Vector3.Cross(along, Vector3.forward).normalized * -s;
                    if (outward.x * s < 0f) outward = -outward;
                    Crocket(part[Slot.Stone], root, (outward + Vector3.forward * 0.35f).normalized, along, 0.115f * scale);
                }
            Vector3 top_ = On(0f, apex + 0.20f * scale, 0.05f * scale);
            part[Slot.Gilt].Tube(new[] { top_, top_ + Vector3.up * 0.07f * scale, top_ + Vector3.up * 0.12f * scale, top_ + Vector3.up * 0.24f * scale }, new[] { 0.05f * scale, 0.035f * scale, 0.075f * scale, 0.01f * scale }, 6);
            barsLeft = Add("Cage bars left", part, On(-halfW, 0f, 0f));
            barsRight = Add("Cage bars right", part, On(halfW, 0f, 0f));
            for (int i = 0; i < 4; i++)
            {
                Part host = i < 2 ? barsLeft : barsRight;
                Vector3 pin = host.RestPosition;
                Vector3 Local(float lx, float ly, float llift) => On(lx, ly, llift) - pin;
                float x = new[] { -0.74f, -0.36f, 0.36f, 0.74f }[i] * halfW, top = GothicCraft.ArchTop(x, halfW, spring, apex), bend = i == 1 ? -0.16f * halfW : i == 2 ? 0.10f * halfW : 0f, push = (i == 1 ? 0.22f : i == 2 ? 0.13f : 0.03f) * scale;
                Vector3[] path = Curve.Through(9, Local(x, bottom, 0f), Local(x + bend, Mathf.Lerp(bottom, top, 0.4f), push), Local(x + bend * 0.7f, Mathf.Lerp(bottom, top, 0.7f), push * 0.8f), Local(x, top, 0f));
                if (i == 1)
                {
                    // The snapped bar leaves a gap, and its lower half is bent out towards you.
                    host[Slot.DarkMetal].Tube(new[] { path[0], path[1], path[2], path[3] + new Vector3(-0.03f, 0f, 0.16f) * scale }, new[] { 0.034f * scale, 0.034f * scale, 0.032f * scale, 0.010f * scale }, 6);
                    host[Slot.DarkMetal].Tube(new[] { path[8], path[7], path[6] }, new[] { 0.034f * scale, 0.034f * scale, 0.012f * scale }, 6);
                }
                else host[Slot.DarkMetal].Tube(path, Curve.Taper(9, 0.034f * scale, 0.034f * scale), 6);
            }
            Vector3 Sill(float u, float y, float lift) => On(Mathf.Lerp(-1.3f, 1.3f, u) * halfW, bottom, 0.03f * scale + (0.05f + lift) * scale * Mathf.Sin(u * Mathf.PI)) + Vector3.up * y * scale;
            part[Slot.Stone].Sweep(Curve.Through(9, Sill(0f, 0f, 0f), Sill(0.3f, 0f, 0f), Sill(0.7f, 0f, 0f), Sill(1f, 0f, 0f)), Curve.Radii(9, V(0.09f, 0.10f) * scale, V(0.10f, 0.12f) * scale, V(0.09f, 0.10f) * scale), Vector3.up, 8, 0.8f);
            Runes(part[Slot.Gilt], (u, v, lift) => On(Mathf.Lerp(-1.1f, 1.1f, u) * halfW, bottom, (0.155f + 0.05f * Mathf.Sin(u * Mathf.PI)) * scale) + new Vector3(0f, (v - 0.5f) * 0.11f * scale, lift), 11, 0f, 1f, 0.009f * scale, 3);
        }

        // ---- false faces ----

        /// <summary>The face from <see cref="Face"/>, bent out of true and set somewhere in a part. Points are at human size, chin at 0.</summary>
        sealed class Visage
        {
            readonly Func<Vector3, Vector3> bend;
            readonly float gaunt;
            public readonly float Scale;
            public Vector3 Chin, Euler;

            public Visage(Func<Vector3, Vector3> bend, float gaunt, float scale, Vector3 euler) { this.bend = bend; this.gaunt = gaunt; Scale = scale; Euler = euler; }

            /// <summary>A point of the skin by angle round from the front and angle down from the crown.</summary>
            public Vector3 Skin(float turn, float polar) => bend(Face.Point(new Vector3(Mathf.Sin(polar) * Mathf.Sin(turn), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(turn)), gaunt));
            public Vector3 Front(float x, float y) => bend(Face.Front(x, y, gaunt));
            public Vector3 Out(Vector3 p) => Frame.At(Chin, Euler).Point(p * Scale);
            public Vector3 On(float x, float y, float lift) => Out(Front(x, y) + Vector3.forward * lift);

            /// <summary>The angle down the face at which a line across it is reached.</summary>
            public float Cut(float turn, Func<float, float> line)
            {
                float above = 0.05f, below = 3.05f;
                for (int i = 0; i < 14; i++) { float half = (above + below) * 0.5f; Vector3 p = Skin(turn, half); if (p.y > line(p.x)) above = half; else below = half; }
                return above;
            }

            /// <summary>A hairline crack, or a black tear, along points of the skin.</summary>
            public void Line(Shape shape, float thick, params Vector2[] keys)
            {
                var path = new Vector3[keys.Length * 3 - 2];
                for (int i = 0; i < path.Length; i++)
                {
                    int k = Mathf.Min(i / 3, keys.Length - 2);
                    Vector2 q = Vector2.Lerp(keys[k], keys[k + 1], i / 3f - k) + V(Noise.Value(i * 1.9f, keys[0].x * 900f) - 0.5f, Noise.Value(i * 2.3f, keys[0].y * 700f) - 0.5f) * 0.0035f;
                    path[i] = On(q.x, q.y, 0f);
                }
                shape.Tube(path, Curve.Taper(path.Length, thick * Scale, thick * 0.35f * Scale), 3);
            }
        }

        static float Hump(float dx, float dy) => Mathf.Exp(-dx * dx - dy * dy);

        /// <summary>A pointed almond slot: inside when below 1.</summary>
        static float Almond(Vector3 p, Vector3 eye, float wide, float high)
        {
            float dx = Mathf.Abs(p.x - eye.x) / wide, dy = Mathf.Abs(p.y - eye.y) / high;
            return dx * dx * 0.86f + dy + 0.14f * dx;
        }

        /// <summary>Moves a point of a sheet that lies near the edge of an eye slot on to the edge, so the hole is cut clean.</summary>
        static Vector3 Trimmed(Vector3 p, Vector3 eye, float wide, float high)
        {
            if (p.z < 0f) return p;
            float near = Almond(p, eye, wide, high);
            if (near < 0.55f || near > 1.5f) return p;
            for (int i = 0; i < 4; i++) { float k = 1f / Mathf.Sqrt(Almond(p, eye, wide, high)); p.x = eye.x + (p.x - eye.x) * k; p.y = eye.y + (p.y - eye.y) * k; }
            return p;
        }

        /// <summary>The edge of an eye slot and what looks out through it. Lit eyes burn, the others are wet and too wide.</summary>
        static void LookOut(Part part, Slot rim, Visage face, Vector2 eye, float wide, float high, bool lit, Vector2 stare)
        {
            Vector3 middle = face.Front(eye.x, eye.y);
            for (int lid = -1; lid <= 1; lid += 2)
            {
                // A lid with a crease above it.
                var edge = new Vector3[11];
                var crease = new Vector3[11];
                for (int i = 0; i < 11; i++)
                {
                    float x = i / 5f - 1f, y = (1f - 0.86f * x * x - 0.14f * Mathf.Abs(x)) * high * lid;
                    edge[i] = face.On(eye.x + x * wide, eye.y + y, 0.0002f);
                    crease[i] = face.On(eye.x + x * wide * 1.22f, eye.y + y * 1.35f + lid * 0.0030f, -0.0004f);
                }
                part[rim].Tube(edge, Curve.Taper(11, 0.0013f * face.Scale, 0.0013f * face.Scale), 5);
                part[rim].Tube(crease, new[] { 0.0002f, 0.0010f, 0.0015f, 0.0018f, 0.0020f, 0.0020f, 0.0020f, 0.0018f, 0.0015f, 0.0010f, 0.0002f }, 5);
            }
            Vector3 deep = middle + new Vector3(0f, -high * 0.1f, -0.0125f);
            Vector3 Size(float x, float y, float z) => new Vector3(x, y, z) * face.Scale;
            part[Slot.Pupil].Place(face.Out(deep + Vector3.back * 0.007f), face.Euler).Blob(Vector3.zero, Size(wide * 1.5f, high * 2.2f, 0.010f), 0f, 0, 6, 10);
            if (lit)
            {
                part[Slot.Eye].Place(face.Out(middle + Vector3.back * 0.0030f), face.Euler).Blob(Vector3.zero, Size(0.0056f, 0.0056f, 0.0040f), 0f, 0, 6, 9);
                return;
            }
            part[Slot.EyeWhite].Place(face.Out(deep), face.Euler).Blob(Vector3.zero, Size(1f, 1f, 1f) * 0.0125f, 0f, 0, 9, 13);
            Vector3 way = new Vector3(stare.x, stare.y, 1f).normalized;
            part[Slot.Pupil].Place(face.Out(deep + way * 0.0112f), face.Euler).Blob(Vector3.zero, Size(0.0036f, 0.0036f, 0.0020f), 0f, 0, 5, 9);
            for (int i = 0; i < 5; i++)
            {
                // Burst veins.
                float a = i * 1.3f + 0.4f;
                Vector3 Vein(float r) => face.Out(deep + (way + new Vector3(Mathf.Cos(a + r), Mathf.Sin(a + r), 0f) * r).normalized * 0.0126f);
                part[Slot.Flesh].Tube(new[] { Vein(0.45f), Vein(0.8f), Vein(1.3f) }, new[] { 0.0001f * face.Scale, 0.0003f * face.Scale, 0.0006f * face.Scale }, 3);
            }
        }

        /// <summary>One tooth, flat like a person's.</summary>
        static void Tooth(Shape shape, Vector3 root, Vector3 tip, Vector3 across, float wide, float deep)
        {
            shape.Sweep(new[] { root, Vector3.Lerp(root, tip, 0.55f), tip }, new[] { V(wide * 0.75f, deep), V(wide, deep), V(wide * 0.82f, deep * 0.45f) }, across, 5, 4f, false);
        }

        // ---- the warden's face ----

        /// <summary>A calm china face that has slipped: one side hangs lower than the other.</summary>
        static Vector3 Slipped(Vector3 p)
        {
            float low = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.006f - p.x) / 0.030f)), front = Mathf.Clamp01(p.z * 25f), y = p.y;
            p.z -= 0.0060f * front * (Hump((Mathf.Abs(p.x) - Face.EyeSpread) / 0.022f, (y - 0.110f) / 0.017f) + 0.8f * Hump((Mathf.Abs(p.x) - 0.044f) / 0.014f, (y - 0.060f) / 0.022f));
            p.x += 0.0040f * front * Hump(p.x / 0.02f, (y - 0.074f) / 0.022f);
            p.y = Face.EyeHeight + (y - Face.EyeHeight) * (y < Face.EyeHeight ? 1.20f : 1.06f) - 0.0150f * low * Hump(0f, (y - 0.108f) / 0.045f);
            return p;
        }

        /// <summary>
        /// A china death mask wired and stapled over the thing that wears it. A third of it has broken away, and there you see what is
        /// under it: raw muscle and a jaw with far too many teeth, running back to the ear. The china stays calm when the jaw drops.
        /// </summary>
        void WardenFace(Vector3 eyeAt)
        {
            var face = new Visage(Slipped, 0.22f, 1.42f, new Vector3(4f, 10f, 8f));
            Vector3 lit = face.Front(Face.EyeSpread, 0.112f), dead = face.Front(-Face.EyeSpread, 0.112f);
            face.Chin = eyeAt - Frame.At(Vector3.zero, face.Euler).Direction((lit + Vector3.back * 0.003f) * face.Scale);
            var maskFace = new Visage(Slipped, 0.22f, 1.42f, face.Euler) { Chin = face.Chin - mask.RestPosition };
            Vector3 jawChin = face.Chin - jaw.RestPosition;
            // Where the china ends: whole down to the chin on one side, gone from the cheekbone down on the other.
            float Broken(float x) => Mathf.Lerp(-0.08f, 0.060f, Mathf.SmoothStep(0f, 1f, (x - 0.004f) / 0.014f)) + Mathf.Max(0f, x - 0.030f) * 0.55f + (Noise.Value(x * 150f + 9f, 4f) - 0.5f) * 0.013f;
            // A piece is out of the brow as well, five sided.
            Vector2 hole = V(-0.028f, 0.172f);
            float Side(float a) => 0.0125f / Mathf.Cos(Mathf.Repeat(a + 0.3f, 1.2566f) - 0.6283f) * (1f + 0.25f * Mathf.Sin(a * 2f + 1f));
            float Chip(Vector3 p) => p.z < 0f ? 9f : V(p.x - hole.x, p.y - hole.y).magnitude / Side(Mathf.Atan2(p.y - hole.y, p.x - hole.x));
            const int across = 38;
            float Turn(float u) { float x = u * 2f - 1f; return (x * 0.66f + x * x * x * 0.34f) * 1.72f; }
            var cut = new float[across + 1];
            for (int i = 0; i <= across; i++) cut[i] = face.Cut(Turn(i / (float)across), Broken);
            const float litW = 0.0140f, litH = 0.0068f, deadW = 0.0170f, deadH = 0.0120f;
            Vector3 Whole(Vector3 p)
            {
                p = Trimmed(Trimmed(p, lit, litW, litH), dead, deadW, deadH);
                float near = Chip(p);
                return near > 0.7f && near < 1.35f ? new Vector3(hole.x + (p.x - hole.x) / near, hole.y + (p.y - hole.y) / near, p.z) : p;
            }
            // The skin at a place given after bending, near the chip, where the bend is only a stretch upward.
            Vector3 OnBend(Vector2 q) { Vector3 p = face.Front(q.x, Face.EyeHeight + (q.y - Face.EyeHeight) / 1.06f); return new Vector3(q.x, q.y, p.z); }
            mask[Slot.Bone].Place(maskFace.Chin, maskFace.Euler, maskFace.Scale).Surface(across, 26, false, (u, v) => Whole(maskFace.Skin(Turn(u), v < 0.64f ? Mathf.Lerp(0.02f, 1.62f, v / 0.64f) : Mathf.Lerp(1.62f, cut[Mathf.RoundToInt(u * across)], (v - 0.64f) / 0.36f))), new Vector3(0f, 0.1f, 0f),
                p => Almond(p, lit, litW, litH) > 1f && Almond(p, dead, deadW, deadH) > 1f && Chip(p) > 1f);
            // The china is thick where it has broken.
            var edge = new List<Vector3>();
            for (int i = 0; i <= across; i++) { Vector3 p = maskFace.Skin(Turn(i / (float)across), cut[i]); if (p.x > 0.002f) edge.Add(maskFace.Out(p + new Vector3(0f, 0f, -0.0012f))); }
            mask[Slot.Bone].Tube(edge, Curve.Taper(edge.Count, 0.0026f, 0.0026f), 4);
            var ragged = new Vector3[13];
            for (int i = 0; i < 13; i++) { float a = i % 12 / 12f * Mathf.PI * 2f; Vector2 q = hole + V(Mathf.Cos(a), Mathf.Sin(a)) * Side(a); ragged[i] = maskFace.Out(OnBend(q) + Vector3.back * 0.0010f); }
            mask[Slot.Bone].Tube(ragged, Curve.Taper(13, 0.0017f, 0.0017f), 4, 0f, 0, false, false);
            LookOut(mask, Slot.Bone, maskFace, V(Face.EyeSpread, 0.112f), litW, litH, true, Vector2.zero);
            LookOut(mask, Slot.Bone, maskFace, V(-Face.EyeSpread, 0.112f), deadW, deadH, false, V(0.42f, 0.16f));

            // What wears it.
            Head[Slot.Flesh].Place(face.Chin, face.Euler, face.Scale).Surface(18, 12, false, (u, v) =>
            {
                float turn = Mathf.Lerp(-1.9f, 1.9f, u), cord = Mathf.Sin(turn * 26f + v * 5f) * 0.0018f;
                Vector3 p = face.Skin(turn, Mathf.Lerp(0.3f, 1.98f, v));
                return new Vector3(p.x * 0.88f, p.y, p.z * 0.88f + (p.z > 0f ? cord - 0.004f : 0f));
            }, new Vector3(0f, 0.1f, 0f), p => Almond(p, lit, 0.024f, 0.017f) > 1f && Almond(p, dead, 0.024f, 0.017f) > 1f);
            Shape dark = Head[Slot.Pupil];
            dark.Place(face.Out(new Vector3(0f, 0.030f, 0.020f)), face.Euler).Blob(Vector3.zero, new Vector3(0.040f, 0.040f, 0.044f) * face.Scale, 0f, 0, 7, 12);
            dark.ResetPlace();
            // Two rows of teeth in each jaw, from ear to ear.
            Vector3 Arc(float t, float y, float inset) { float a = t * 122f * Mathf.Deg2Rad, r = 1f - inset; return new Vector3(Mathf.Sin(Mathf.Clamp(a, -1.571f, 1.571f)) * (t < 0f ? 0.0370f : 0.0470f) * r, y, 0.034f + Mathf.Cos(a) * 0.054f * r); }
            float Bite(float t) => 0.030f + t * 0.005f + 0.010f * t * t;
            Vector3 Jaw(Vector3 p) => Frame.At(jawChin, face.Euler).Point(p * face.Scale);
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 23 - row * 6; i++)
                {
                    float t = (i + 0.5f) / (23f - row * 6f) * 2f - 1f, y = Bite(t), inset = row * 0.24f, tall = 0.0165f - 0.006f * t * t + i * 7 % 5 * 0.0010f, slip = (Noise.Value(i * 1.7f, row + 2f) - 0.5f) * 0.004f;
                    Vector3 root = Arc(t, y + tall, inset + 0.05f), side = Arc(t + 0.04f, y, inset) - Arc(t - 0.04f, y, inset);
                    if (i != 15) Tooth(Head[Slot.Fang], face.Out(root), face.Out(Arc(t + slip, y - 0.001f + slip * 0.4f, inset)), Frame.At(Vector3.zero, face.Euler).Direction(side), 0.0050f, 0.0036f);
                    Tooth(jaw[Slot.Fang], Jaw(Arc(t, y - tall * 0.95f, inset + 0.22f)), Jaw(Arc(t - slip, y - 0.0005f + slip * 0.4f, inset + 0.05f)), Frame.At(Vector3.zero, face.Euler).Direction(side), 0.0048f, 0.0034f);
                }
            var gum = new Vector3[17];
            var lowGum = new Vector3[17];
            var bone = new Vector3[17];
            var thick = new Vector2[17];
            for (int i = 0; i < 17; i++)
            {
                float t = i / 8f - 1f, back = Mathf.Max(0f, Mathf.Abs(t) - 0.72f) / 0.28f;
                gum[i] = face.Out(Arc(t, Bite(t) + 0.0175f, 0.07f));
                lowGum[i] = Jaw(Arc(t, Bite(t) - 0.0150f, 0.26f));
                bone[i] = Jaw(Arc(t, 0.004f - 0.009f * (1f - t * t) + back * 0.050f, 0.33f) + new Vector3(0f, 0f, -0.012f * back));
                thick[i] = V(0.0115f + back * 0.004f, 0.0070f) * face.Scale;
            }
            Head[Slot.Flesh].Tube(gum, Curve.Taper(17, 0.0075f, 0.0075f), 6);
            jaw[Slot.Flesh].Tube(lowGum, Curve.Taper(17, 0.0080f, 0.0080f), 6);
            jaw[Slot.OldBone].Sweep(bone, thick, Vector3.up, 7, 1.4f);
            jaw[Slot.Flesh].Place(Jaw(new Vector3(0f, 0.010f, 0.040f)), face.Euler).Blob(Vector3.zero, new Vector3(0.026f, 0.011f, 0.040f) * face.Scale, 0.25f, 8, 6, 10);
            // Strings of muscle in the open cheek, some still holding.
            for (int k = 0; k < 5; k++)
            {
                float z = 0.052f - k * 0.013f;
                Head[Slot.Flesh].Tube(new[] { face.Out(new Vector3(0.046f, 0.072f, z)), face.Out(new Vector3(0.049f, 0.052f, z - 0.003f)), face.Out(new Vector3(0.048f, 0.030f - k % 2 * 0.012f, z - 0.007f)) }, new[] { 0.0060f, 0.0038f, 0.0012f }, 5);
                jaw[Slot.Flesh].Tube(new[] { Jaw(new Vector3(0.042f, 0.000f, z - 0.010f)), Jaw(new Vector3(0.047f, 0.022f, z - 0.007f)), Jaw(new Vector3(0.047f, 0.040f + k % 2 * 0.010f, z - 0.004f)) }, new[] { 0.0060f, 0.0038f, 0.0010f }, 5);
            }

            // Cracks out of the chip and the low eye, black tears, and the crazing of old glaze (on the wired china mask part).
            Shape maskDark = mask[Slot.Pupil];
            maskFace.Line(maskDark, 0.0011f, V(-0.022f, 0.158f), V(-0.015f, 0.148f), V(-0.021f, 0.138f), V(-0.018f, 0.126f));
            maskFace.Line(maskDark, 0.0009f, V(-0.046f, 0.094f), V(-0.054f, 0.078f), V(-0.046f, 0.058f), V(-0.052f, 0.040f), V(-0.042f, 0.022f));
            maskFace.Line(maskDark, 0.0008f, V(-0.016f, 0.176f), V(-0.004f, 0.184f), V(0.010f, 0.178f), V(0.030f, 0.188f));
            maskFace.Line(maskDark, 0.0007f, V(0.010f, 0.178f), V(0.018f, 0.162f), V(0.036f, 0.154f), V(0.048f, 0.136f));
            maskFace.Line(maskDark, 0.0008f, V(0.040f, 0.066f), V(0.034f, 0.082f), V(0.046f, 0.094f));
            maskFace.Line(maskDark, 0.0007f, V(-0.014f, 0.044f), V(-0.028f, 0.036f), V(-0.030f, 0.020f), V(-0.044f, 0.014f));
            for (int k = 0; k < 5; k++) maskFace.Line(maskDark, 0.0019f - k % 2 * 0.0008f, V(-0.043f + k * 0.0058f, 0.103f), V(-0.044f + k * 0.0060f, 0.086f), V(-0.043f + k * 0.0062f, 0.074f - k % 3 * 0.014f));
            maskFace.Line(maskDark, 0.0012f, V(0.030f, 0.105f), V(0.031f, 0.090f), V(0.029f, 0.080f));
            Vector3 OnSkin(float x, float y, float lift) => maskFace.On(x, y, lift / maskFace.Scale);
            Ornament.Staples(mask[Slot.DarkMetal], OnSkin, t => t < 0.4f ? V(-0.018f, 0.142f) : Vector2.Lerp(V(-0.051f, 0.080f), V(-0.048f, 0.030f), t * 1.67f - 0.67f), 5, 0.0058f, 0.0012f);
            // Wires hold it on, twisted through holes in its edge and away into the hood.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                {
                    if (s > 0 && k == 3) continue;
                    Vector3 eyelet = maskFace.Skin(s * 1.38f, 0.80f + k * 0.36f), at = maskFace.Out(eyelet), off = at + new Vector3(s * 0.020f, 0.008f, 0.006f), far = new Vector3(s * 0.150f - 0.035f, at.y + mask.RestPosition.y + 0.055f - k * 0.030f, 0.07f - k * 0.01f) - mask.RestPosition;
                    mask[Slot.DarkMetal].Tube(Curve.Through(6, at + new Vector3(-s * 0.012f, 0f, 0.012f), off, Vector3.Lerp(off, far, 0.5f) + Vector3.down * 0.008f, far), Curve.Taper(6, 0.0024f, 0.0024f), 4);
                    mask[Slot.DarkMetal].Blob(at + new Vector3(-s * 0.012f, 0f, 0.011f), Vector3.one * 0.0062f, 0f, 0, 4, 6);
                }
        }

        // ---- the crawler's face ----

        /// <summary>A wax face with its lower half drawn out and its brow pressed short.</summary>
        static Vector3 Softened(Vector3 p)
        {
            float low = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((0.006f - p.x) / 0.030f)), front = Mathf.Clamp01(p.z * 25f), y = p.y, wide = Mathf.Abs(p.x);
            p.z -= 0.0090f * front * (Hump((wide - Face.EyeSpread) / 0.022f, (y - 0.110f) / 0.017f) + 0.8f * Hump((wide - 0.044f) / 0.014f, (y - 0.060f) / 0.022f));
            // The brow swells where the mouth has opened in it.
            p.z += 0.010f * front * Hump(p.x / 0.05f, (y - 0.172f) / 0.028f);
            p.y = Face.EyeHeight + (y - Face.EyeHeight) * (y < Face.EyeHeight ? 1.26f : 0.98f) + 0.0120f * low * Hump(0f, (y - 0.108f) / 0.030f);
            return p;
        }

        /// <summary>
        /// A wax face hung upside down. Its own mouth is sewn shut, and another has opened across its brow, which is where you would
        /// look for one: from far off the thing seems to be the right way up. The crown of the head is the jaw.
        /// </summary>
        void CrawlerFace(float tilt)
        {
            var face = new Visage(Softened, 0.75f, 1.7f, new Vector3(0f, 0f, tilt));
            Vector3 lit = face.Front(Face.EyeSpread, 0.112f), dead = face.Front(-Face.EyeSpread, 0.112f);
            // The lit eye sits on the middle line, where the beam starts, so the face itself hangs a little to one side.
            face.Chin = -Frame.At(Vector3.zero, face.Euler).Direction((lit + Vector3.back * 0.003f) * face.Scale);
            float Mouth(float x) => 0.1745f - 5.2f * x * x - x * 0.05f + (Noise.Value(x * 90f + 9f, 4f) - 0.5f) * 0.004f;
            const int across = 32;
            float Turn(float u) { float x = u * 2f - 1f; return (x * 0.66f + x * x * x * 0.34f) * 1.95f; }
            var cut = new float[across + 1];
            for (int i = 0; i <= across; i++) cut[i] = face.Cut(Turn(i / (float)across), Mouth);
            float Gap(float turn) => 0.050f * Mathf.Clamp01(1.15f - Mathf.Abs(turn)) + 0.004f;
            const float litW = 0.0135f, litH = 0.0072f, deadW = 0.0165f, deadH = 0.0120f;
            mask[Slot.Wax].Place(face.Chin, face.Euler, face.Scale).Surface(across, 24, false, (u, v) => Trimmed(Trimmed(face.Skin(Turn(u), Mathf.Lerp(cut[Mathf.RoundToInt(u * across)] + Gap(Turn(u)), 3.08f, v)), lit, litW, litH), dead, deadW, deadH), new Vector3(0f, 0.1f, 0f),
                p => Almond(p, lit, litW, litH) > 1f && Almond(p, dead, deadW, deadH) > 1f);
            jaw[Slot.Wax].Place(face.Chin, face.Euler, face.Scale).Surface(across, 9, false, (u, v) => face.Skin(Turn(u), Mathf.Lerp(0.03f, cut[Mathf.RoundToInt(u * across)] - Gap(Turn(u)), v)), new Vector3(0f, 0.17f, 0f));
            LookOut(mask, Slot.Wax, face, V(Face.EyeSpread, 0.112f), litW, litH, true, Vector2.zero);
            LookOut(mask, Slot.Wax, face, V(-Face.EyeSpread, 0.112f), deadW, deadH, false, V(0.35f, -0.12f));

            // Lips, gums and teeth of the wrong mouth.
            var upper = new Vector3[17];
            var under = new Vector3[17];
            for (int i = 0; i < 17; i++)
            {
                float turn = Mathf.Lerp(-1.22f, 1.22f, i / 16f), at = face.Cut(turn, Mouth);
                upper[i] = face.Out(face.Skin(turn, at + Gap(turn) + 0.012f));
                under[i] = face.Out(face.Skin(turn, at - Gap(turn) - 0.012f));
            }
            mask[Slot.Flesh].Tube(upper, Curve.Taper(17, 0.0052f, 0.0052f), 5);
            jaw[Slot.Flesh].Tube(under, Curve.Taper(17, 0.0060f, 0.0060f), 5);
            for (int i = 0; i < 19; i++)
            {
                float turn = Mathf.Lerp(-1.12f, 1.12f, i / 18f), at = face.Cut(turn, Mouth), jut = 0.018f + (i * 5 % 4) * 0.004f;
                Vector3 In(float polar, float k) { Vector3 p = face.Skin(turn, polar); return new Vector3(p.x * k, p.y, p.z * k); }
                Vector3 side = Frame.At(Vector3.zero, face.Euler).Direction(face.Skin(turn + 0.05f, at) - face.Skin(turn - 0.05f, at));
                Tooth(mask[Slot.Fang], face.Out(In(at + 0.115f, 0.90f)), face.Out(In(at + 0.012f - jut * 0.4f, 0.935f)), side, 0.0072f, 0.0046f);
                if (i != 5 && i != 12) Tooth(jaw[Slot.Fang], face.Out(In(at - 0.115f, 0.90f)), face.Out(In(at - 0.006f + jut * 0.3f, 0.92f)), side, 0.0070f, 0.0044f);
            }
            mask[Slot.Pupil].Place(face.Out(new Vector3(0f, 0.150f, 0.022f)), face.Euler).Blob(Vector3.zero, new Vector3(0.052f, 0.034f, 0.050f) * face.Scale, 0f, 0, 7, 12);
            jaw[Slot.Flesh].Place(face.Out(new Vector3(0.004f, 0.184f, 0.038f)), face.Euler).Blob(Vector3.zero, new Vector3(0.026f, 0.010f, 0.036f) * face.Scale, 0.25f, 8, 6, 10);

            // The mouth it was born with, sewn up.
            Shape thread = mask[Slot.Rope];
            for (int i = 0; i < 10; i++)
            {
                float x = (i - 4.5f) * 0.0050f, slant = (Noise.Value(i * 1.3f, 2f) - 0.5f) * 0.008f;
                thread.Tube(new[] { face.On(x - slant, 0.0530f, -0.002f), face.On(x - slant * 0.5f, 0.0490f, 0.0014f), face.On(x + slant * 0.5f, 0.0400f, 0.0014f), face.On(x + slant, 0.0360f, -0.002f) }, new[] { 0.0012f, 0.0013f, 0.0013f, 0.0012f }, 4);
            }
            thread.Tube(new[] { face.On(0.027f, 0.036f, 0.002f), face.Out(face.Front(0.034f, 0.032f) + new Vector3(0.004f, 0.012f, 0.008f)), face.Out(face.Front(0.034f, 0.032f) + new Vector3(0.006f, 0.040f, 0.007f)) }, new[] { 0.0020f, 0.0018f, 0.0014f }, 5);
            Shape dark = mask[Slot.Pupil];
            face.Line(dark, 0.0012f, V(-0.012f, 0.028f), V(-0.020f, 0.046f), V(-0.014f, 0.064f), V(-0.026f, 0.082f), V(-0.024f, 0.098f));
            face.Line(dark, 0.0008f, V(-0.020f, 0.046f), V(-0.036f, 0.050f), V(-0.044f, 0.068f), V(-0.058f, 0.074f));
            face.Line(dark, 0.0010f, V(0.042f, 0.120f), V(0.050f, 0.134f), V(0.044f, 0.146f), V(0.052f, 0.158f));
            face.Line(dark, 0.0008f, V(0.010f, 0.020f), V(0.022f, 0.030f), V(0.040f, 0.028f), V(0.050f, 0.046f));
            // Its tears run down, which on this face is up over the brow.
            for (int k = 0; k < 5; k++) face.Line(dark, 0.0019f - k % 2 * 0.0008f, V(-0.043f + k * 0.0056f, 0.122f), V(-0.044f + k * 0.0056f, 0.136f), V(-0.043f + k * 0.0052f, 0.152f - k % 3 * 0.007f));
            face.Line(dark, 0.0013f, V(0.029f, 0.119f), V(0.028f, 0.134f), V(0.030f, 0.148f));

            // A veil hangs off what is now the top, torn open over the face, and a strip has blown across the low eye.
            Vector3 middle = face.Out(new Vector3(0f, 0.085f, 0f));
            Vector3 Veil(float u, float v)
            {
                // u runs from one edge of the opening round the back to the other.
                float open = Mathf.Lerp(8f, 50f, Mathf.Clamp01(v * 1.7f)) * Mathf.Deg2Rad, turn = Mathf.Lerp(open, Mathf.PI * 2f - open, u);
                float over = Mathf.Sin(Mathf.Clamp01(v * 2.2f) * Mathf.PI * 0.5f), fold = (Mathf.Sin(turn * 9f + Mathf.Sin(turn * 3f) * 2f) * 0.030f + (Noise.Value(turn * 2f, v * 4f) - 0.5f) * 0.04f) * v;
                float torn = 1.1f - 0.75f * Noise.Value(turn * 3.5f + 2f, 3f) - 0.2f * Noise.Value(turn * 13f, 5f), rear = Mathf.Max(0f, -Mathf.Cos(turn));
                return middle + new Vector3(Mathf.Sin(turn) * (0.135f * over + fold), 0.235f - 0.10f * over * over - Mathf.Max(0f, v - 0.25f) * 0.72f * torn, Mathf.Cos(turn) * (0.150f * over + fold) + 0.03f - rear * v * 0.08f);
            }
            mask[Slot.Cloth].Surface(28, 9, false, Veil, middle, null, 3f, 1.5f);
            for (int k = 0; k < 5; k++)
            {
                // Rags of it stick to the wax.
                Vector3 top = middle + new Vector3((k - 2f) * 0.040f - 0.012f, 0.205f - Mathf.Abs(k - 2f) * 0.022f, 0.085f - Mathf.Abs(k - 2f) * 0.014f);
                Tatter(mask[Slot.Cloth], top, Vector3.right, new Vector3((k - 2f) * 0.012f, k == 1 ? -0.17f : -0.11f - k * 3 % 4 * 0.03f, k == 1 ? 0.085f : 0.075f), 0.048f, k + 44);
            }
            // A broken brass ring behind the head, wired on by whoever thought it holy.
            for (int r = 0; r < 2; r++)
            {
                var ring = new Vector3[21];
                for (int i = 0; i < 21; i++) { float a = Mathf.Lerp(-96f + r * 22f, 58f - r * 9f, i / 20f) * Mathf.Deg2Rad; ring[i] = middle + new Vector3(Mathf.Sin(a) * (0.176f + r * 0.030f), 0.045f + Mathf.Cos(a) * (0.206f + r * 0.030f), -0.030f - 0.02f * Mathf.Abs(a)); }
                mask[Slot.OldBrass].Tube(ring, Curve.Taper(21, 0.0050f - r * 0.001f, 0.0050f - r * 0.001f), 5, 0f, 0, true);
            }
            Runes(mask[Slot.OldBrass], (u, v, lift) => { float a = Mathf.Lerp(-72f, 46f, u) * Mathf.Deg2Rad; return middle + new Vector3(Mathf.Sin(a) * (0.176f + v * 0.030f), 0.045f + Mathf.Cos(a) * (0.206f + v * 0.030f), -0.030f - 0.02f * Mathf.Abs(a)); }, 15, 0f, 1f, 0.0030f, 17);
        }

        // ---- crawler ----

        static float LimbTurn(int i) => (i / 2 == 0 ? 34f : i / 2 == 1 ? 88f : 142f) * (i % 2 == 0 ? 1f : -1f);
        static Vector3 Around(float turn) => new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));

        void BuildCrawler()
        {
            const float wide = 0.245f, front = 0.30f, back = -0.36f, floor = -0.22f, eaves = 0.10f, ridge = 0.42f;
            Vector3 middle = new Vector3(0f, 0f, -0.03f);
            // Seen from the end the shrine is one tall pointed arch, narrow at the foot like a coffin.
            float Wide(float y) => y < eaves ? Mathf.Lerp(0.185f, wide, Mathf.Pow(Mathf.Clamp01((y - floor) / (eaves - floor)), 0.7f)) : wide * (1f - Mathf.Pow(Mathf.Clamp01((y - eaves) / (ridge - eaves)), 1.7f));
            float Sag(float z) => Mathf.Sin(Mathf.InverseLerp(back, front, z) * Mathf.PI) * 0.035f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = s * wide;
                Body[Slot.Stone].Surface(10, 5, false, (u, v) => { float y = Mathf.Lerp(floor, eaves, v); return new Vector3(s * (Wide(y) + (Noise.Value(u * 5f, v * 4f + s) - 0.5f) * 0.012f), y, Mathf.Lerp(back, front, u)); }, middle, null, 1f, 1f);
                Body[Slot.OldBrass].Surface(24, 10, false, (u, v) =>
                {
                    // Rows of round-ended tiles, each lifting over the one below, sagging along the ridge.
                    int line = Mathf.Min(9, Mathf.RoundToInt(v * 10f)), course = line / 2;
                    float lip = line % 2 == 1 ? 0.016f : 0f, scallop = Mathf.Abs(Mathf.Sin((u * 10f + course % 2 * 0.5f) * Mathf.PI)), z = Mathf.Lerp(back - 0.04f, front + 0.05f, u), y = Mathf.Lerp(eaves - 0.03f, ridge, v) - (line % 2 == 0 ? 0f : 0.012f * (1f - scallop));
                    return new Vector3(s * (Wide(y) + 0.030f * (1f - v) + 0.006f + lip * scallop), y + 0.012f - Sag(z) * v, z);
                }, middle, null, 3f, 1.5f);
                Body[Slot.Stone].Sweep(new[] { new Vector3(x * 1.10f, eaves - 0.02f, back - 0.03f), new Vector3(x * 1.10f, eaves - 0.025f, 0f), new Vector3(x * 1.10f, eaves - 0.02f, front + 0.03f) }, Curve.Radii(3, V(0.022f, 0.022f), V(0.022f, 0.022f)), Vector3.up, 6, 1f);
                Vector3 lean = new Vector3(s, -0.17f, 0f).normalized;
                Vector3 Wall(float y, float z, float lift) => new Vector3(s * Wide(y), y, z) + lean * lift;
                for (int k = 0; k < 2; k++)
                {
                    // A lit window, and somebody's hand flat on the inside of the glass.
                    float z = 0.185f - k * 0.170f;
                    Vector3 Pane(float px, float py, float lift) => Wall(-0.060f + py, z + px, lift);
                    const float half = 0.048f, tall = 0.115f, springing = 0.030f;
                    panes[Slot.Glass].Surface(6, 6, false, (u, v) => { float px = Mathf.Lerp(-half, half, u); return Pane(px, Mathf.Lerp(-tall, GothicCraft.ArchTop(px, half, springing, tall), v), 0.017f); }, Pane(0f, 0f, -1f), null, 1.2f, 2f);
                    var frame = new Vector3[19];
                    for (int i = 0; i < 19; i++) { Vector2 p = GothicCraft.ArchOutline(i / 18f, half * 1.04f, -tall, springing, tall * 1.06f); frame[i] = Pane(p.x, p.y, 0.014f); }
                    Body[Slot.Stone].Tube(frame, Curve.Taper(19, 0.0115f, 0.0115f), 6);
                    Body[Slot.Stone].Tube(new[] { Pane(-half * 1.3f, -tall, 0.016f), Pane(half * 1.3f, -tall, 0.016f) }, new[] { 0.0150f, 0.0150f }, 5, 0f, 0, true);
                    // The mullion forks into two small lights and a round one.
                    for (int side = -1; side <= 1; side += 2) Body[Slot.Stone].Tube(new[] { Pane(0f, -tall, 0.019f), Pane(0f, springing * 0.6f, 0.019f), Pane(side * half * 0.45f, springing * 1.9f, 0.019f), Pane(side * half * 0.78f, springing * 1.3f, 0.019f) }, new[] { 0.0050f, 0.0045f, 0.0040f, 0.0035f }, 4);
                    if (k == 0) Ornament.Hand(panes[Slot.Pupil], Frame.Facing(Wall(-0.105f, z + 0.006f, 0.021f), new Vector3(0f, 1f, -s * 0.10f), lean), 0.115f, 0.02f, k + s + 4);
                }
                for (int k = 0; k < 3; k++)
                {
                    // Piers between the windows, their feet on the floor line and their pinnacles above the eaves.
                    float z = 0.272f - k * 0.170f;
                    Body[Slot.Stone].Tube(new[] { Wall(floor - 0.015f, z, 0.012f), Wall(-0.17f, z, 0.012f), Wall(-0.165f, z, 0.004f), Wall(-0.04f, z, 0.004f), Wall(-0.035f, z, -0.004f), Wall(eaves, z, 0.002f) }, new[] { 0.034f, 0.032f, 0.026f, 0.025f, 0.021f, 0.022f }, 6, 0f, 0, true);
                    if (k < 2) Pinnacle(Body, new Vector3(s * (wide + 0.034f), eaves - 0.01f, z), new Vector3(s * 0.10f, 1f, 0f), new Vector3(s, 0f, 0f), 0.040f, k == 0 ? 0.25f : 0.17f);
                }
                Runes(Body[Slot.Gilt], (u, v, lift) => new Vector3(s * (wide * 1.10f + 0.022f + lift), eaves - 0.040f + v * 0.030f, Mathf.Lerp(0.27f, -0.12f, u)), 13, 0f, 1f, 0.0025f, 11 + s);
                // A soaked pall has been thrown over the back and hangs down past the floor in tongues.
                Body[Slot.Shroud].Surface(14, 9, false, (u, v) =>
                {
                    float z = Mathf.Lerp(back - 0.07f, -0.13f - 0.05f * Noise.Value(v * 6f, s + 3f), u), fold = Mathf.Sin(u * 17f + s) * 0.5f + Mathf.Sin(u * 7f) * 0.5f, torn = 1f - 0.60f * Noise.Value(u * 7f + s * 3f, 2f) - 0.25f * Noise.Value(u * 19f, 7f);
                    float over = Mathf.Clamp01(v / 0.5f), fall = Mathf.Max(0f, v - 0.5f) / 0.5f, y = Mathf.Lerp(ridge, eaves - 0.02f, Mathf.Pow(over, 1.4f));
                    return new Vector3(s * (Wide(y) + 0.060f * over + 0.016f + fold * 0.012f * over + fall * (0.03f * fold - 0.01f)), y + 0.026f - Sag(z) * (1f - over) - fall * 0.60f * torn, z + fall * 0.03f * Mathf.Sin(u * 13f));
                }, middle, null, 2f, 2f);
                // Ribs have grown out over the roof from the backbone, and hold it shut.
                for (int k = 0; k < 5; k++)
                {
                    float z = 0.215f - k * 0.120f;
                    var rib = new Vector3[10];
                    for (int i = 0; i < 10; i++) { float v = i / 9f, y = Mathf.Lerp(ridge - 0.01f, -0.10f - k % 2 * 0.05f, Mathf.Pow(v, 1.3f)); rib[i] = new Vector3(s * (Wide(y) + 0.050f + 0.030f * Mathf.Sin(v * Mathf.PI) - 0.035f * Mathf.Max(0f, v - 0.75f) * 4f), y + 0.02f * (1f - v), z + 0.05f * v); }
                    Body[Slot.OldBone].Tube(rib, new[] { 0.016f, 0.012f, 0.010f, 0.011f, 0.010f, 0.012f, 0.010f, 0.011f, 0.008f, 0.003f }, 5);
                }
                // The front gable has a hooked and gilded edge.
                Vector3 Verge(float t, float lift) { float y = Mathf.Lerp(eaves - 0.02f, ridge - 0.05f, t); return new Vector3(s * (Wide(y) + 0.030f * (1f - t) + 0.004f + lift), y + 0.012f + lift * 0.4f, front + 0.006f); }
                var verge = new Vector3[11];
                var trim = new Vector3[11];
                for (int i = 0; i < 11; i++) { verge[i] = Verge(i / 10f, 0f); trim[i] = Verge(i / 10f, -0.020f) + Vector3.forward * 0.013f; }
                Body[Slot.Stone].Sweep(verge, Curve.Radii(11, V(0.026f, 0.020f), V(0.026f, 0.020f)), Vector3.forward, 6, 1f);
                Body[Slot.Gilt].Tube(trim, Curve.Taper(11, 0.0065f, 0.0065f), 5);
                for (int i = 0; i < 7; i++)
                {
                    float t = (i + 0.7f) / 9.5f;
                    Vector3 along = (Verge(t + 0.05f, 0f) - Verge(t, 0f)).normalized, outward = Vector3.Cross(along, Vector3.forward);
                    Crocket(Body[Slot.Stone], Verge(t, 0.010f), outward.x * s < 0f ? -outward : outward, along, 0.040f);
                }
                // Clustered shafts at the front corners.
                for (int k = 0; k < 2; k++) Colonnette(Body[Slot.Stone], t => new Vector3(s * (Mathf.Lerp(0.196f, 0.224f, t) + k * 0.017f), Mathf.Lerp(floor + 0.01f, 0.075f, t), front + 0.022f - k * 0.014f), 0.0075f);
                // Hands have come round the corner and from under the sill to hold on to the frame.
                Ornament.Hand(Body[Slot.OldBone], Frame.Facing(new Vector3(s * 0.258f, s * 0.045f - 0.045f, 0.225f), new Vector3(-s * 0.10f, 0.12f, 1f), new Vector3(s, 0.1f, 0f)), 0.150f, 0.80f, 5 + s);
                if (s < 0) continue;
                Ornament.Hand(Body[Slot.OldBone], Frame.Facing(new Vector3(s * 0.100f - 0.015f, -0.325f, front + 0.055f), new Vector3(s * 0.12f, 1f, 0.10f), new Vector3(0f, 0f, 1f)), 0.135f, 0.70f, 8 + s);
                // That one has an arm, bent back under the floor.
                Phalanx(Body[Slot.OldBone], new Vector3(0.040f, -0.240f, 0.150f), new Vector3(0.076f, -0.372f, 0.345f), 0.013f, 6);
                Body[Slot.Flesh].Tube(new[] { new Vector3(0.030f, -0.240f, 0.160f), new Vector3(0.050f, -0.315f, 0.245f), new Vector3(0.078f, -0.380f, 0.348f), new Vector3(0.080f, -0.340f, 0.354f) }, new[] { 0.014f, 0.008f, 0.010f, 0.004f }, 5);
            }
            bool Hole(Vector3 p, float margin) => GothicCraft.InArch(p.x, p.y - CageMiddle.y, 0.150f, -0.185f, 0.0f, 0.195f, margin);
            Vector3 Gable(float u, float v, float z, float size) { float y = Mathf.Lerp(floor, ridge * size, v), w = Wide(y); return new Vector3((u * 2f - 1f) * w * size, y, z); }
            Body[Slot.Stone].Surface(16, 14, false, (u, v) => Gable(u, v, front, 1f), middle, p => !Hole(p, 0.012f), 1f, 1f);
            Body[Slot.Stone].Surface(4, 8, false, (u, v) => Gable(u, v, back, 1f), middle, null, 1f, 1f);
            // Someone is behind the end wall too, and the stone has taken the shape of the face.
            PressedFace(Body[Slot.Stone], (x, y) => new Vector3(-x + 0.01f, y + 0.08f, back), Frame.Facing(new Vector3(0.01f, 0.08f, back + 0.012f), new Vector3(0f, -0.1f, -1f), new Vector3(0.15f, 1f, 0f)), 1.25f, 1f, 4);
            GothicCraft.PointedArch(Body[Slot.Stone].Place(new Vector3(0f, 0.04f, back), new Vector3(0f, 180f, 0f)), Vector3.zero, 0.165f, -0.23f, 0.08f, 0.29f, (x, y) => 0.010f, 0f, V(0.020f, 0.026f), 20, 6);
            // The dark room behind the door.
            Body[Slot.Shroud].Surface(14, 8, false, (u, v) =>
            {
                float a = Mathf.Lerp(-90f, 90f, u) * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * 0.178f, Mathf.Lerp(floor + 0.01f, 0.27f, v), front - 0.01f - Mathf.Cos(a) * 0.36f);
            }, new Vector3(0f, 0f, 3f), null, 1f, 1f);
            Body[Slot.Shroud].Box(new Vector3(0f, floor + 0.01f, 0.08f), new Vector3(0.36f, 0.02f, 0.42f));
            Body[Slot.Furnace].Blob(CageMiddle + new Vector3(0f, -0.21f, 0.17f), new Vector3(0.13f, 0.030f, 0.09f), 0.35f, 3, 5, 9);
            Door(Body, CageMiddle, 0.150f, -0.185f, 0.0f, 0.195f, 0.26f, (x, y) => front + 0.012f);
            // A backbone lies along the ridge, and runs on into the neck of the mask.
            for (int k = 0; k < 11; k++)
            {
                float z = Mathf.Lerp(back - 0.02f, front - 0.09f, k / 10f);
                Vector3 at = new Vector3(0f, ridge - Sag(z) + 0.012f, z);
                Body[Slot.OldBone].Blob(at, new Vector3(0.030f, 0.026f, 0.022f), 0.15f, k, 5, 8);
                Body[Slot.OldBone].Tube(new[] { at, at + new Vector3(0f, 0.035f, -0.010f), at + new Vector3(0f, 0.060f, -0.026f) }, new[] { 0.013f, 0.008f, 0.004f }, 5);
                for (int s = -1; s <= 1; s += 2) Body[Slot.OldBone].Tube(new[] { at, at + new Vector3(s * 0.045f, 0.012f, -0.006f) }, new[] { 0.011f, 0.005f }, 4);
            }
            // Candles along the back of the roof, their wax run down over the tiles.
            Candles(Body, new Vector3(0f, ridge - 0.02f, -0.19f), new Vector2(0.075f, 0.13f), 7, 0.24f, 0.016f);
            Candles(Body, new Vector3(0.155f, 0.32f, -0.03f), new Vector2(0.04f, 0.07f), 3, 0.17f, 0.014f);
            Candles(Body, new Vector3(-0.165f, 0.31f, -0.20f), new Vector2(0.04f, 0.07f), 3, 0.15f, 0.015f);
            for (int k = 0; k < 11; k++)
            {
                float s = k % 2 == 0 ? 1f : -1f, z = -0.33f + k * 0.037f, down = rng.Range(0.45f, 1.05f);
                Vector3 On(float v) => new Vector3(s * (Wide(Mathf.Lerp(ridge, eaves, v)) + 0.05f * v + 0.026f), Mathf.Lerp(ridge, eaves, v) + 0.014f, z);
                Body[Slot.Wax].Tube(new[] { On(0f), On(down * 0.4f), On(down * 0.85f), On(down), On(down) + new Vector3(0f, -0.022f, 0f) }, new[] { 0.016f, 0.010f, 0.007f, 0.011f, 0.002f }, 6);
            }
            // Under the floor, the wet thing that wears the shrine, and what hangs out of it.
            Body[Slot.Flesh].Blob(new Vector3(0f, -0.235f, -0.04f), new Vector3(0.25f, 0.085f, 0.32f), 0.30f, 7, 10, 16);
            for (int k = 0; k < 5; k++)
            {
                Vector3 at = new Vector3((k % 3 - 1) * 0.11f, -0.29f, 0.10f - k / 3 * 0.24f);
                Body[Slot.Flesh].Tube(Curve.Through(7, at, at + new Vector3(0.02f * (k % 2), -0.07f, 0.02f), at + new Vector3(-0.02f, -0.13f - k % 4 * 0.03f, 0.01f)), Curve.Taper(7, 0.022f, 0.004f), 6, 0.2f, k);
            }
            for (int s = -1; s <= 1; s += 2) Ornament.Hand(Body[Slot.OldBone], Frame.Facing(new Vector3(s * 0.07f, -0.33f, -0.08f - s * 0.09f), new Vector3(s * 0.2f, -1f, 0.15f), new Vector3(s, 0.2f, 0f)), 0.15f, 0.45f, 20 + s);
            for (int k = 0; k < 5; k++)
                Tatter(Body[Slot.Cloth], new Vector3((k - 2) * 0.09f, -0.27f, -0.18f + k % 3 * 0.13f), Quarter(k * 40f), Vector3.down * (0.14f + k % 3 * 0.07f), 0.07f, 3 + k);

            // The mask hangs upside down on a stalk of neck bones that comes out from under the gable.
            for (int k = 0; k < 6; k++)
            {
                float v = k / 5f;
                Vector3 at = new Vector3(0f, Mathf.Lerp(0.05f, 0.17f, v), Mathf.Lerp(0.04f, 0.21f, v));
                Head[Slot.OldBone].Blob(at, new Vector3(0.036f, 0.022f, 0.026f), 0.2f, k, 5, 7);
                for (int s = -1; s <= 1; s += 2) Head[Slot.OldBone].Tube(new[] { at, at + new Vector3(s * 0.052f, 0.010f, -0.012f) }, new[] { 0.012f, 0.004f }, 4);
            }
            for (int k = 0; k < 4; k++)
            {
                float a = k * 1.6f + 0.5f;
                Vector3 off = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f, 0f) * 0.034f;
                Head[Slot.Flesh].Tube(Curve.Through(7, new Vector3(0f, 0.0f, -0.02f) + off * 1.4f, new Vector3(0f, 0.10f, 0.10f) + off, new Vector3(0f, 0.17f, 0.23f) + off * 0.8f), Curve.Taper(7, 0.016f, 0.011f), 6, 0.1f, k);
            }
            // Steam breath vents tucked under the rear eaves.
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 root = new Vector3(s * 0.21f, 0.16f, -0.22f), mouth = new Vector3(s * 0.27f, 0.27f, -0.28f);
                Body[Slot.OldBrass].Tube(new[] { root, mouth }, new[] { 0.024f, 0.018f }, 6);
                Body[Slot.Pupil].Blob(mouth, Vector3.one * 0.015f, 0f, 0, 3, 5);
                AddVent(Body, mouth, new Vector3(s * 0.45f, 1f, -0.45f), 0.34f);
            }
            // Iron suspension wires holding the hanging wax mask onto the neck.
            for (int s = -1; s <= 1; s += 2)
                Head[Slot.DarkMetal].Tube(new[] { new Vector3(s * 0.06f, 0.18f, 0.12f), new Vector3(s * 0.11f, 0.15f, 0.22f), new Vector3(s * 0.08f, 0.09f, 0.27f) }, new[] { 0.0026f, 0.0026f, 0.0026f }, 4);
            CrawlerFace(168f);

            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                Vector3 out_ = Around(LimbTurn(i));
                Part upper = uppers[i] = Add("Limb " + (i + 1), Body, new Vector3(s * (0.235f + 0.03f * Mathf.Abs(out_.x)), -0.20f, out_.z * 0.30f - 0.04f));
                Part lower = lowers[i] = Add("Forelimb " + (i + 1), upper, new Vector3(0f, -Upper, 0f));
                Part hand = hands[i] = Add("Hand " + (i + 1), lower, new Vector3(0f, -Lower, 0f));
                if (i < 2) { Arms[i] = upper; Forearms[i] = lower; }
                // An arm made of other arms, bound with sinew and a rod of iron.
                upper[Slot.Flesh].Tube(new[] { new Vector3(0f, 0.03f, 0f), new Vector3(0f, -0.05f, 0f), new Vector3(0f, -0.13f, 0f), new Vector3(0f, -0.22f, 0f) }, new[] { 0.050f, 0.050f, 0.036f, 0.016f }, 9, 0.25f, i);
                Braid(upper, new Vector3(0f, -0.05f, 0f), new Vector3(0f, -Upper, 0f), 0.030f, i % 2 == 0 ? 1.1f : -1.1f, 10, (Slot.OldBone, 0.0170f), (Slot.Flesh, 0.0080f), (Slot.OldBone, 0.0140f), (Slot.DarkMetal, 0.0085f));
                Clamp(upper[Slot.DarkMetal], new Vector3(0f, -0.15f, 0f), Vector3.up, 0.040f, 0.013f);
                Clamp(upper[Slot.DarkMetal], new Vector3(0f, -Upper + 0.075f, 0f), Vector3.up, 0.030f, 0.010f);
                Wrap(upper[Slot.Cloth], new Vector3(0f, -0.34f - i % 3 * 0.06f, 0f), new Vector3(0f, -0.46f - i % 3 * 0.06f, 0f), 0.046f, 3, 0.055f);
                if (i % 3 != 1) Tatter(upper[Slot.Cloth], new Vector3(0f, -0.42f - i % 3 * 0.06f, 0f), Vector3.right, new Vector3(0.02f, -0.20f, -0.06f), 0.05f, i + 60);
                // The lower half is one enormous finger: three long bones, each joint swollen, with the cords still on it.
                float[] joint = { 0f, 0.43f, 0.82f, Lower };
                Vector3 Joint(int k) => new Vector3(k == 0 || k == 3 ? 0f : (k == 1 ? 0.012f : -0.010f) * s, -joint[k], k == 1 ? 0.016f : 0f);
                for (int k = 0; k < 3; k++)
                {
                    float r = 0.0225f - k * 0.0030f;
                    Vector3 a = Joint(k), b = Joint(k + 1), aside = new Vector3(-s * 0.022f, 0f, -0.008f);
                    Phalanx(lower[Slot.OldBone], a, b, r * 1.10f, 8);
                    if (k < 2) Phalanx(lower[Slot.OldBone], a + aside * 0.8f + Vector3.down * 0.03f, b + aside * 0.7f + Vector3.up * 0.03f, r * 0.50f, 5);
                    lower[Slot.OldBone].Blob(a, new Vector3(0.036f, 0.034f, 0.034f) * (1f - k * 0.16f), 0.22f, i + k * 5, 5, 8);
                }
                Braid(lower, new Vector3(0f, 0.01f, 0.012f), new Vector3(0f, -Lower + 0.02f, 0.008f), 0.027f, i % 2 == 0 ? 0.8f : -0.8f, 12, (Slot.Flesh, 0.0060f), (Slot.DarkMetal, 0.0036f), (Slot.Flesh, 0.0048f));
                Clamp(lower[Slot.DarkMetal], new Vector3(0f, -0.20f - i % 3 * 0.03f, 0.008f), Vector3.up, 0.027f, 0.0085f);
                Clamp(lower[Slot.DarkMetal], new Vector3(0f, -1.06f, 0f), Vector3.up, 0.023f, 0.0080f);
                if (i % 2 == 0) Wrap(lower[Slot.Cloth], new Vector3(0f, -0.62f, 0.006f), new Vector3(0f, -0.76f, 0.002f), 0.036f, 3, 0.060f);
                BoneHand(hand, Vector3.zero, Vector3.zero, i < 2 ? 0.34f : 0.30f, Wrist, 1f, s);
            }
        }

        // ---- warden ----

        /// <summary>The oval of a warden's chest at a height above its hips.</summary>
        static Vector2 ChestSize(float y)
        {
            float v = Mathf.Clamp01((y - 0.12f) / 0.86f);
            return new Vector2(Mathf.Lerp(0.16f, 0.265f, Mathf.Sin(v * Mathf.PI * 0.62f)) * (1f - 0.35f * Mathf.Pow(v, 6f)), Mathf.Lerp(0.13f, 0.215f, Mathf.Sin(v * Mathf.PI * 0.7f)));
        }

        /// <summary>One blade of the shears, from the pivot down. Side is which way its back faces.</summary>
        static void ShearBlade(Part part, Vector3 at, float side)
        {
            const float length = ShearReach - Pivot;
            float Wide(float v) => Mathf.Lerp(0.062f, 0.135f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(v * 3.2f))) * Mathf.Pow(1f - Mathf.Pow(v, 3.2f), 0.8f) + 0.001f;
            // Where it has met bone and stone: how far along, and how deep.
            var notch = side > 0f ? new[] { V(0.24f, 0.022f), V(0.41f, 0.034f), V(0.47f, 0.016f), V(0.66f, 0.028f), V(0.83f, 0.014f) } : new[] { V(0.31f, 0.028f), V(0.52f, 0.020f), V(0.58f, 0.036f), V(0.76f, 0.020f) };
            float Bite(float v) { float d = 0f; foreach (Vector2 n in notch) d = Mathf.Max(d, n.y - Mathf.Abs(v - n.x) * 1.1f); return Mathf.Min(d, Wide(v) * 0.5f); }
            Frame turn = Frame.At(at, new Vector3(0f, ShearTurn, 0f));
            float Line(float v) => -side * v * v * 0.02f;
            part[Slot.DarkMetal].Place(at, new Vector3(0f, ShearTurn, 0f)).Surface(8, 30, true, (u, v) =>
            {
                // A thick rounded back, a long hollow, and a ground edge with old notches.
                float wide = Wide(v), bite = Bite(v);
                Vector2 p = new[] { V(0.0130f, 0.02f), V(0.0085f, 0.20f), V(0.0090f, 0.62f), V(0f, 1f), V(-0.0090f, 0.62f), V(-0.0085f, 0.20f), V(-0.0130f, 0.02f), V(0f, -0.07f) }[Mathf.RoundToInt(u * 8f) % 8];
                float z = side * (p.y * wide - (p.y >= 1f ? bite : p.y > 0.5f ? bite * 0.45f : 0f));
                return new Vector3(p.x * (1f - v * 0.75f) + side * 0.011f, -length * v, z + Line(v));
            }, new Vector3(side * 0.011f, -length * 0.5f, side * 0.04f), null, 1f, 3f);
            // The outer face is carved like a church wall: an arcade along the back, then writing towards the point.
            Vector3 Face(float across, float v, float lift) => turn.Point(new Vector3(side * (0.011f + 0.0088f * (1f - v * 0.75f) + lift), -length * v, side * across * Wide(v) + Line(v)));
            Arches(part[Slot.OldBrass], (u, v, lift) => Face(v, u, lift), 5, 0.10f, 0.66f, 0.0032f, 0.08f, 0.47f);
            Runes(part[Slot.OldBrass], (u, v, lift) => Face(v, u, lift), 9, 0.18f, 0.55f, 0.0028f, side > 0f ? 5 : 6, 0.49f, 0.80f);
            var rim = new Vector3[13];
            for (int i = 0; i < 13; i++) rim[i] = Face(0.05f, 0.03f + i / 12f * 0.82f, 0.001f);
            part[Slot.OldBrass].Tube(rim, Curve.Taper(13, 0.0050f, 0.0030f), 5);
            for (int i = 0; i < 6; i++) Crocket(part[Slot.DarkMetal], turn.Point(new Vector3(side * 0.011f, -length * (0.06f + i * 0.055f), Line(0f))), turn.Direction(new Vector3(0f, 0f, -side)), Vector3.up, 0.034f - i * 0.002f);
        }

        void BuildWarden()
        {
            // Spine and pelvis, bare between the shroud and the ribs.
            for (int k = 0; k < 13; k++)
            {
                float y = -0.02f + k * 0.088f;
                Vector3 at = new Vector3(0f, y, Mathf.Lerp(-0.02f, -0.185f, Mathf.Sin(Mathf.Clamp01(y / 0.9f) * Mathf.PI * 0.75f)));
                Body[Slot.OldBone].Blob(at, new Vector3(0.045f, 0.030f, 0.045f), 0.15f, k, 5, 8);
                Body[Slot.OldBone].Tube(new[] { at, at + new Vector3(0f, -0.012f, -0.055f), at + new Vector3(0f, -0.040f, -0.090f) }, new[] { 0.018f, 0.011f, 0.006f }, 5);
                for (int s = -1; s <= 1; s += 2) Body[Slot.OldBone].Tube(new[] { at, at + new Vector3(s * 0.075f, 0.006f, -0.020f) }, new[] { 0.014f, 0.006f }, 5);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Hip bones, flared like the wings of a stall.
                Body[Slot.OldBone].Surface(8, 7, false, (u, v) =>
                {
                    float a = Mathf.Lerp(-150f, 62f, u) * Mathf.Deg2Rad, r = Mathf.Lerp(0.105f, 0.165f, v) + 0.012f * Mathf.Sin(u * Mathf.PI);
                    return new Vector3(s * (0.02f + Mathf.Cos(a) * r), Mathf.Lerp(-0.05f, 0.085f - 0.05f * (u - 0.4f) * (u - 0.4f) * 4f, v), Mathf.Sin(a) * r * 0.75f);
                }, new Vector3(0f, 0.02f, 0f));
            }
            Body[Slot.DarkMetal].Sweep(Curve.Through(7, new Vector3(-0.17f, 0f, 0f), new Vector3(0f, -0.05f, 0.01f), new Vector3(0.17f, 0f, 0f)), Curve.Radii(7, V(0.045f, 0.05f), V(0.06f, 0.075f), V(0.045f, 0.05f)), Vector3.up, 9, 0.8f);
            for (int k = 0; k < 7; k++)
                Body[Slot.Flesh].Tube(Curve.Through(7, new Vector3((k - 3f) * 0.044f, 0.24f, 0.07f - Mathf.Abs(k - 3f) * 0.012f), new Vector3((k - 3f) * 0.026f, 0.12f, 0.04f + k % 2 * 0.022f), new Vector3((k - 3f) * 0.040f, -0.05f, 0.02f)), Curve.Taper(7, 0.021f - k % 3 * 0.004f, 0.013f), 5, 0.2f, k);

            // A narrow rib cage that parts in front into a pointed arch. Darkness inside.
            const float halfW = 0.165f, bottom = -0.30f, spring = 0.05f, apex = 0.33f;
            Vector3 On(float turn, float y, float lift) { Vector2 r = ChestSize(y); float a = turn * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(a) * (r.x + lift), y, Mathf.Cos(a) * (r.y + lift)); }
            float Front(float x, float y) { Vector2 r = ChestSize(y + CageMiddle.y); float n = Mathf.Clamp(x / r.x, -0.93f, 0.93f); return Mathf.Sqrt(1f - n * n) * r.y - CageMiddle.z; }
            Vector3 inside = new Vector3(0f, 0.56f, 0f);
            Body[Slot.Shroud].Surface(28, 11, true, (u, v) => On(u * 360f, Mathf.Lerp(0.18f, 0.99f, v), -0.014f), inside, p => p.z < 0f || !GothicCraft.InArch(p.x, p.y - CageMiddle.y, halfW, bottom, spring, apex, 0.012f), 1f, 1f);
            Body[Slot.Shroud].Surface(14, 7, false, (u, v) => On(Mathf.Lerp(64f, 296f, u), Mathf.Lerp(0.18f, 0.99f, v), -0.03f), new Vector3(0f, 0.56f, 6f), null, 1f, 1f);
            Body[Slot.Shroud].Place(new Vector3(0f, 0.205f, 0f)).Lathe(14, false, V(0.02f, 0f), V(0.15f, 0.004f), V(0.02f, 0.01f));
            Body[Slot.Furnace].Blob(new Vector3(0f, 0.225f, 0.06f), new Vector3(0.13f, 0.035f, 0.09f), 0.35f, 3, 5, 9);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int r = 0; r < 9; r++)
                {
                    float y = 0.25f + r * 0.082f, jamb = y - CageMiddle.y, open = 0f;
                    // Each rib springs from the shafts beside the arch like the rib of a vault, except two that never grew back.
                    for (float x = halfW * 1.26f; x > 0f; x -= 0.01f) if (GothicCraft.InArch(x, jamb, halfW * 1.26f, bottom, spring, apex + 0.05f)) { open = x; break; }
                    float end = Mathf.Asin(Mathf.Clamp(open / ChestSize(y).x, 0f, 0.97f)) * Mathf.Rad2Deg + (s > 0 && r == 6 ? 40f : s < 0 && r == 2 ? 52f : 0f);
                    var path = new Vector3[11];
                    var cord = new Vector3[11];
                    for (int k = 0; k <= 10; k++)
                    {
                        float t = k / 10f, turn = Mathf.Lerp(174f, end, t), high = y + Mathf.Sin(t * Mathf.PI) * 0.045f - t * 0.05f;
                        path[k] = On(s * turn, high, 0.014f);
                        cord[k] = On(s * turn, high - 0.020f - 0.018f * Mathf.Sin(t * Mathf.PI), 0.002f);
                    }
                    Body[Slot.OldBone].Sweep(path, Curve.Radii(11, V(0.015f, 0.013f), V(0.021f, 0.011f), V(0.015f, 0.012f), V(0.020f, 0.015f)), Vector3.up, 6, 1.4f);
                    if (r % 2 == 0) Body[Slot.Flesh].Tube(cord, Curve.Taper(11, 0.012f, 0.007f), 4, 0.3f, r);
                }
                // Three clustered shafts each side of the arch.
                for (int k = 0; k < 3; k++)
                {
                    float x = s * (halfW * 1.16f + 0.022f + k * 0.0165f), high = 0.63f - k * 0.055f;
                    Colonnette(Body[Slot.Stone], t => { float y = Mathf.Lerp(0.235f, high, t); return new Vector3(x, y, Front(x, y - CageMiddle.y) + CageMiddle.z + 0.022f - k * 0.004f); }, k == 1 ? 0.0095f : 0.0075f);
                }
                // Skulls bricked in between the ribs where the wall is thickest.
                for (int k = 0; k < 2; k++) { float turn = s * (92f + k * 24f), y = 0.38f + k * 0.21f + (s > 0 ? 0.05f : 0f); Relic(Body, Frame.Facing(On(turn, y, 0.004f), Around(turn) + Vector3.down * 0.15f, Vector3.up + Around(turn + 90f) * (k - 0.5f) * 0.35f), 0.100f, k + s * 3 + 7); }
            }
            // People are inside the wall. Their hands have come out between the ribs and hold the frame from the sides.
            void Reach(float turn, float y, float toFront, float rise, float size, float curl, int seed)
            {
                Vector3 outward = Around(turn), across = Around(turn - Mathf.Sign(turn) * 90f);
                Ornament.Hand(Body[Slot.Wax], Frame.Facing(On(turn, y, 0.022f), across * toFront + outward * 0.22f + Vector3.up * rise, outward), size, curl, seed);
            }
            Reach(84f, 0.475f, 1f, 0.30f, 0.170f, 0.62f, 1);
            Reach(-79f, 0.400f, 1f, 0.10f, 0.180f, 0.55f, 2);
            Reach(-82f, 0.640f, 1f, -0.35f, 0.170f, 0.62f, 3);
            Reach(73f, 0.735f, 1f, -0.20f, 0.165f, 0.50f, 4);
            Reach(-150f, 0.420f, 0.3f, -1f, 0.180f, 0.30f, 6);
            Door(Body, CageMiddle, halfW, bottom, spring, apex, 0.32f, (x, y) => Front(x, y) + 0.022f);
            // Neck: cords and bones running up into the dark of the hood.
            Body[Slot.Pupil].Tube(Curve.Through(6, new Vector3(0f, 0.92f, -0.07f), new Vector3(0f, 1.03f, 0.00f), new Vector3(0f, 1.14f, 0.09f)), Curve.Taper(6, 0.055f, 0.045f), 8);
            for (int k = 0; k < 7; k++)
            {
                float a = (k - 3f) * 0.55f;
                Vector3 off = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * 0.056f;
                Body[k == 3 ? Slot.OldBone : Slot.Flesh].Tube(Curve.Through(7, new Vector3(0f, 0.90f, -0.02f) + off * 1.5f, new Vector3(0f, 1.03f, 0.02f) + off, new Vector3(0f, 1.15f, 0.10f) + off * 0.9f), new[] { 0.013f, 0.016f, 0.011f, 0.016f, 0.011f, 0.015f, 0.012f }, 6, 0.15f, k);
            }

            // The mantle: soaked cloth over the shoulders, open down the front, torn long at the back.
            Vector3 Mantle(float u, float v, float lift)
            {
                float turn = Mathf.Lerp(26f, 334f, u) * Mathf.Deg2Rad, side = Mathf.Abs(Mathf.Sin(turn)), rear = Mathf.Max(0f, -Mathf.Cos(turn));
                float fold = Mathf.Sin(turn * 11f + Mathf.Sin(turn * 3f)) * 0.020f * v + (Noise.Value(turn * 2f, v * 3f) - 0.5f) * 0.05f * v;
                float over = Mathf.Sin(Mathf.Clamp01(v * 2.1f) * Mathf.PI * 0.5f), torn = 1f - 0.40f * Noise.Value(turn * 4.5f, 3f) - 0.12f * Noise.Value(turn * 17f, 5f);
                float x = Mathf.Lerp(0.12f, 0.37f, over) + fold + lift, z = Mathf.Lerp(0.11f, 0.25f, over) + fold + 0.05f * rear * v + lift;
                float y = 1.10f - 0.11f * Mathf.Pow(over, 2f) - Mathf.Pow(Mathf.Max(0f, v - 0.28f) / 0.72f, 1.1f) * Mathf.Lerp(0.34f, 0.85f, rear) * torn * (0.75f + 0.25f * side) + lift * (1f - over);
                return new Vector3(Mathf.Sin(turn) * x, y, Mathf.Cos(turn) * z - 0.02f);
            }
            Body[Slot.Shroud].Surface(40, 10, false, (u, v) => Mantle(u, v, 0f), new Vector3(0f, 0.7f, 0f), null, 3f, 1.5f);
            // A shorter cape over it, with an embroidered band nobody can read any more.
            float Hem(float u) => 0.50f - 0.14f * Noise.Value(u * 23f, 8f) - 0.16f * Mathf.Pow(Noise.Value(u * 9f, 4f), 3f);
            Body[Slot.Cloth].Surface(40, 4, false, (u, v) => Mantle(u, v * Hem(u), 0.014f), new Vector3(0f, 0.7f, 0f), null, 3f, 0.8f);
            void Trim(Part part, Func<float, Vector3> at, int steps, float thick, Slot slot)
            {
                var path = new Vector3[steps + 1];
                for (int i = 0; i <= steps; i++) path[i] = at(i / (float)steps);
                part[slot].Tube(path, Curve.Taper(steps + 1, thick, thick), 3);
            }
            Trim(Body, u => Mantle(u, 0.215f, 0.018f), 28, 0.0055f, Slot.Gilt);
            Trim(Body, u => Mantle(u, 0.325f, 0.018f), 28, 0.0055f, Slot.Gilt);
            Runes(Body[Slot.Gilt], (u, v, lift) => Mantle(u, Mathf.Lerp(0.235f, 0.305f, v), 0.018f + lift), 34, 0f, 1f, 0.0036f, 21);
            // Under the back of it a face, as if someone had been sewn in.
            Vector3 pressed = Mantle(0.610f, 0.60f, 0f);
            PressedFace(Body[Slot.Shroud], (x, y) => Mantle(0.610f + x / 1.75f, Mathf.Clamp(0.60f - y / 0.72f, 0.02f, 1f), 0f), Frame.Facing(pressed, Around(214f), new Vector3(-0.15f, 1f, 0f)), 1.1f, 1f, 2);

            // A carved collar under the hood, from shoulder to shoulder, with a row of real teeth hanging from it.
            Vector3[] yoke = Curve.Through(15, new Vector3(-0.22f, 1.045f, 0.10f), new Vector3(-0.12f, 0.985f, 0.215f), new Vector3(0f, 0.962f, 0.245f), new Vector3(0.12f, 0.985f, 0.215f), new Vector3(0.22f, 1.045f, 0.10f));
            Body[Slot.Stone].Sweep(yoke, Curve.Radii(15, V(0.020f, 0.012f), V(0.026f, 0.014f), V(0.020f, 0.012f)), Vector3.up, 7, 1f);
            for (int s = -1; s <= 1; s += 2) Trim(Body, t => Curve.Through(15, yoke)[Mathf.RoundToInt(t * 14f)] + new Vector3(0f, s * 0.024f, 0.007f), 14, 0.0050f, Slot.Gilt);
            Runes(Body[Slot.Gilt], (u, v, lift) => { float at = Mathf.Clamp(u * 14f, 0f, 13.99f); int i = (int)at; return Vector3.Lerp(yoke[i], yoke[i + 1], at - i) + new Vector3(0f, (v - 0.5f) * 0.030f, 0.0145f); }, 15, 0f, 1f, 0.0030f, 25, 0.12f, 0.88f);
            for (int k = 0; k < 17; k++)
            {
                float at = 2f + k * 10f / 16f;
                Vector3 root = Vector3.Lerp(yoke[(int)at], yoke[Mathf.Min(14, (int)at + 1)], at - (int)at) + new Vector3(0f, -0.022f, 0.004f);
                Body[Slot.Fang].Tube(new[] { root, root + new Vector3(0f, -0.018f, 0.004f), root + new Vector3(0f, -0.030f - k * 5 % 4 * 0.004f, 0.002f) }, new[] { 0.0062f, 0.0058f, 0.0014f }, 5);
            }
            // Candles have been stood on both shoulders and left to burn down over the cloth.
            Candles(Body, new Vector3(0.245f, 1.03f, -0.035f), new Vector2(0.060f, 0.055f), 6, 0.22f, 0.0155f);
            Candles(Body, new Vector3(-0.245f, 1.035f, 0.015f), new Vector2(0.045f, 0.045f), 3, 0.21f, 0.015f);
            for (int k = 0; k < 8; k++)
            {
                float u = 0.115f + k * 0.031f, end = 0.36f + 0.16f * Noise.Value(k * 1.7f, 3f);
                Body[Slot.Wax].Tube(new[] { Mantle(u, 0.15f, 0.016f), Mantle(u, 0.24f, 0.020f), Mantle(u, end * 0.92f, 0.020f), Mantle(u, end, 0.020f), Mantle(u, end + 0.03f, 0.016f) }, new[] { 0.0110f, 0.0060f, 0.0040f, 0.0065f, 0.0012f }, 6);
            }

            BuildShroud();
            BuildHood();
            WardenFace(new Vector3(0f, 0.34f, 0.215f));
            OrganPipes();

            // A bell on a crook, with a crown of teeth and a shin bone for a clapper.
            Vector3[] crook = Curve.Through(13, new Vector3(-0.16f, 0.66f, -0.27f), new Vector3(-0.21f, 1.08f, -0.33f), new Vector3(-0.27f, 1.27f, -0.32f), new Vector3(-0.34f, 1.25f, -0.30f), new Vector3(-0.33f, 1.13f, -0.30f));
            Body[Slot.DarkMetal].Tube(crook, Curve.Taper(13, 0.017f, 0.012f), 7);
            Vector2[] profile = { V(0.084f, -0.195f), V(0.086f, -0.188f), V(0.074f, -0.172f), V(0.060f, -0.135f), V(0.054f, -0.128f), V(0.048f, -0.075f), V(0.044f, -0.050f), V(0.034f, -0.030f), V(0.012f, -0.02f) };
            bell[Slot.OldBrass].Lathe(16, false, profile);
            Vector3 OnBell(float u, float v, float lift) { float r = Mathf.Lerp(0.0605f, 0.0485f, v) + lift; return new Vector3(Mathf.Cos(u * Mathf.PI * 2f) * r, Mathf.Lerp(-0.128f, -0.075f, v), Mathf.Sin(u * Mathf.PI * 2f) * r); }
            Runes(bell[Slot.OldBrass], OnBell, 11, 0.12f, 0.88f, 0.0026f, 9);
            for (int k = 0; k < 7; k++) bell[Slot.OldBone].Tube(new[] { Around(k * 51.4f) * 0.080f + Vector3.down * 0.186f, Around(k * 51.4f) * 0.082f + Vector3.down * 0.226f }, new[] { 0.0080f, 0.0015f }, 4);
            bell[Slot.DarkMetal].Tube(new[] { new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.03f, 0f) }, new[] { 0.010f, 0.014f }, 6);
            LongBone(bell[Slot.OldBone], new Vector3(0f, -0.12f, 0f), new Vector3(0.01f, -0.255f, 0f), 0.012f, Vector3.zero, 6);

            BuildWardenLimbs();
        }

        /// <summary>The skirts of the shroud hang from their own part, so they stay upright when the body stoops.</summary>
        void BuildShroud()
        {
            Vector3 Skirt(float turn, float v, float lift, float far)
            {
                turn *= Mathf.Deg2Rad;
                float rear = Mathf.Max(0f, -Mathf.Cos(turn));
                float fold = Mathf.Sin(turn * 10f + Mathf.Sin(turn * 2f) * 1.5f) * 0.030f * (0.25f + v) + (Noise.Value(turn * 2.2f + 7f, v * 2.5f) - 0.5f) * 0.08f * v;
                float torn = 1f - 0.34f * Noise.Value(turn * 4f + 11f, 1f) - 0.12f * Noise.Value(turn * 19f, 2f) - 0.42f * Mathf.Pow(Noise.Value(turn * 9f + 3f, 6f), 5f);
                float length = Mathf.Lerp(1.10f, 1.56f, Mathf.Clamp01(rear * 1.4f)) * far * Mathf.Lerp(1f, torn, v * v * (rear > 0.6f ? 0.45f : 1f));
                float x = Mathf.Lerp(0.135f, 0.31f, Mathf.Pow(v, 0.7f)) + fold + lift, z = Mathf.Lerp(0.105f, 0.27f, Mathf.Pow(v, 0.8f)) + fold + lift + rear * v * v * 0.34f;
                return new Vector3(Mathf.Sin(turn) * x, 0.13f - length * v, Mathf.Cos(turn) * z);
            }
            Vector3 inner = new Vector3(0f, -0.6f, 0f);
            skirt[Slot.Shroud].Surface(46, 11, false, (u, v) => Skirt(Mathf.Lerp(24f, 336f, u), v, 0f, 1f), inner, null, 4f, 3f);
            skirt[Slot.Cloth].Surface(24, 7, false, (u, v) => Skirt(Mathf.Lerp(24f, 336f, u), v, -0.022f - 0.045f * v, 0.80f), inner, null, 3f, 2f);
            for (int k = 0; k < 9; k++)
            {
                float turn = (k * 37f + 30f) % 300f + 30f;
                Tatter(skirt[k % 3 == 0 ? Slot.Cloth : Slot.Shroud], Skirt(turn, 0.62f + k % 4 * 0.06f, -0.004f, 1f), Around(turn + 90f), new Vector3(0f, -0.42f - k % 3 * 0.09f, 0f) + Around(turn) * 0.05f, 0.10f, k + 5);
            }
            // Three embroidered stoles over it, edged with gilt, letters running down them, each ending in a torn fringe.
            foreach (Vector3 stole in new[] { new Vector3(-37f, 0.60f, 1f), new Vector3(41f, 0.50f, 2f), new Vector3(183f, 0.62f, 3f) })
            {
                Vector3 On(float along, float across, float lift) => Skirt(stole.x + (across - 0.5f) * 25f * (1f - along * 0.25f), 0.03f + along * stole.y, 0.022f + lift, 1f);
                skirt[Slot.Cloth].Surface(5, 10, false, (u, v) => On(v * (1f - 0.10f * Noise.Value(u * 9f, stole.z) * v), u, 0f), inner, null, 0.6f, 3f);
                for (int s = 0; s < 2; s++)
                {
                    var edge = new Vector3[13];
                    for (int i = 0; i < 13; i++) edge[i] = On(i / 12f * 0.93f, s == 0 ? 0.04f : 0.96f, 0.003f);
                    skirt[Slot.Gilt].Tube(edge, Curve.Taper(13, 0.0050f, 0.0050f), 4);
                }
                Runes(skirt[Slot.Gilt], (u, v, lift) => On(u, v, 0.003f + lift), 12, 0.22f, 0.78f, 0.0036f, 40 + (int)stole.z, 0.10f, 0.88f);
                for (int i = 0; i < 6; i++) { Vector3 at = On(0.90f, (i + 0.5f) / 6f, 0f); skirt[Slot.Rope].Tube(new[] { at, at + new Vector3(0.004f * (i % 3 - 1), -0.11f, 0f), at + new Vector3(0.010f * (i % 3 - 1), -0.17f - i % 2 * 0.05f, 0.01f) }, new[] { 0.0065f, 0.0045f, 0.0020f }, 4); }
            }
            // Faces in the cloth, at the height where hands would hold on to it.
            foreach (Vector4 face in new[] { new Vector4(88f, 0.36f, 1.05f, 1f), new Vector4(150f, 0.52f, 1.2f, 0.9f), new Vector4(-106f, 0.46f, 1.15f, 1f) })
            {
                Vector3 at = Skirt(face.x, face.y, 0f, 1f);
                Vector3 Cloth(float x, float y) => Skirt(face.x + x * 205f, face.y - y / 1.25f, 0f, 1f);
                PressedFace(skirt[Slot.Shroud], Cloth, Frame.Facing(at, Around(face.x) + Vector3.up * 0.15f, Vector3.up + Around(face.x + 90f) * 0.15f), face.z, face.w, (int)face.x);
            }

            // A rope belt with the keys of every grave it has dug, and hands of wax given to it by people who hoped.
            for (int k = 0; k < 3; k++)
            {
                var strand = new Vector3[29];
                for (int i = 0; i < 29; i++) { float a = i % 28 * (360f / 28f), twist = i % 28 * (12f * Mathf.PI / 28f) + k * 2.0944f; Vector3 p = Around(a); float r = 0.011f * Mathf.Cos(twist); strand[i] = new Vector3(p.x * (0.166f + r), 0.062f - 0.03f * p.z + 0.011f * Mathf.Sin(twist), p.z * (0.134f + r)); }
                skirt[Slot.Rope].Tube(strand, Curve.Taper(29, 0.0095f, 0.0095f), 4, 0f, 0, false, false);
            }
            Relic(skirt, Frame.Facing(new Vector3(0f, 0.030f, 0.150f), Vector3.forward, new Vector3(0.12f, 1f, 0f)), 0.088f, 50);
            Vector3 keys = new Vector3(-0.055f, -0.30f, 0.235f);
            skirt[Slot.Rope].Tube(Curve.Through(8, new Vector3(-0.055f, 0.045f, 0.130f), new Vector3(-0.070f, -0.14f, 0.205f), keys), Curve.Taper(8, 0.008f, 0.006f), 5);
            var hoop = new Vector3[11];
            for (int i = 0; i < 11; i++) hoop[i] = keys + new Vector3(Mathf.Sin(i % 10 * 0.6283f) * 0.045f, Mathf.Cos(i % 10 * 0.6283f) * 0.045f - 0.045f, 0f);
            skirt[Slot.OldBrass].Tube(hoop, Curve.Taper(11, 0.0055f, 0.0055f), 5, 0f, 0, false, false);
            for (int k = 0; k < 6; k++) Key(skirt[Slot.OldBrass], keys + new Vector3((k - 2.5f) * 0.014f, -0.080f - Mathf.Abs(k - 2.5f) * -0.008f, 0.004f + (k % 3 - 1) * 0.010f), Quarter(k * 55f), 0.150f + k * 5 % 4 * 0.022f);
            for (int k = 0; k < 2; k++)
            {
                float turn = 68f + k * 24f, drop = 0.10f + k * 3 % 4 * 0.055f;
                Vector3 from = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad) * 0.172f, 0.05f, Mathf.Cos(turn * Mathf.Deg2Rad) * 0.140f), to = Skirt(turn, 0.10f + drop * 0.7f, 0.030f, 1f);
                skirt[Slot.Rope].Tube(new[] { from, to }, new[] { 0.0035f, 0.0035f }, 4);
                Ornament.Hand(skirt[Slot.Wax], Frame.Facing(to + Vector3.down * 0.030f, Vector3.down, Around(turn)), 0.105f, 0.12f + k * 0.1f, 30 + k);
            }
            for (int k = 0; k < 3; k++)
            {
                float turn = 212f + k * 30f;
                Vector3 from = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad) * 0.172f, 0.05f, Mathf.Cos(turn * Mathf.Deg2Rad) * 0.140f), to = Skirt(turn, 0.09f + k % 2 * 0.07f, 0.034f, 1f);
                skirt[Slot.Rope].Tube(new[] { from, to }, new[] { 0.0035f, 0.0035f }, 4);
                LittleBell(skirt, to, 0.075f);
            }
            Vector3 Sway(float turn, float v) => Skirt(turn, v, 0.034f, 1f);
            Ornament.Beads(skirt, new[] { new Vector3(0.03f, 0.03f, 0.145f), Sway(33f, 0.22f), Sway(58f, 0.27f), Sway(88f, 0.15f), new Vector3(0.172f, 0.05f, 0f) }, 0.0100f);
        }

        /// <summary>A tall hood that leans back and to one side, open in a narrow arch with a carved rim.</summary>
        void BuildHood()
        {
            float Open(float y) => y < 0.02f ? 34f : y < 0.36f ? Mathf.Lerp(34f, 50f, (y - 0.02f) / 0.34f) : 50f * Mathf.Pow(Mathf.Clamp01((0.60f - y) / 0.24f), 0.55f);
            Vector3 Hood(float u, float v, float lift)
            {
                float y = Mathf.Lerp(-0.13f, 0.84f, v), up = Mathf.Clamp01((y - 0.34f) / 0.50f), low = Mathf.Clamp01((0.1f - y) / 0.23f), open = Open(y), turn = Mathf.Lerp(open, 360f - open, u) * Mathf.Deg2Rad;
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn), wide = 0.180f * Mathf.Pow(1f - up, 0.80f) + 0.05f * low + 0.004f, fore = 0.325f * Mathf.Pow(1f - up, 1.05f) - 0.09f * low + 0.004f, aft = 0.17f * Mathf.Pow(1f - up, 0.9f) + 0.05f * low + 0.004f;
                float fold = 1f + (Noise.Value(turn * 2.5f, y * 5f + 20f) - 0.5f) * 0.20f + Mathf.Sin(turn * 9f) * 0.03f * low;
                return new Vector3(Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), 0.8f) * (wide + lift) * fold - 0.04f * (1f - low) + 0.09f * up * up, y, Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), cos > 0f ? 0.42f : 0.9f) * (cos > 0f ? fore + lift : aft + lift) * (cos > 0f ? 1f : fold) - 0.17f * Mathf.Pow(up, 1.6f));
            }
            Head[Slot.Shroud].Surface(28, 18, false, (u, v) => Hood(u, v, 0f), new Vector3(0f, 0.3f, 0f), null, 3f, 2f);
            // The rim is an arch of stone with a gilt line inside it and leaf hooks outside, heavy enough to bow the head.
            var rim = new Vector3[25];
            var line = new Vector3[25];
            for (int i = 0; i <= 24; i++)
            {
                float v = i <= 12 ? i / 12f : (24 - i) / 12f;
                rim[i] = Hood(i <= 12 ? 0f : 1f, Mathf.Lerp(0.03f, 0.785f, v), 0.004f);
                line[i] = rim[i] + new Vector3(i <= 12 ? -0.013f : 0.013f, i == 12 ? -0.016f : 0f, 0.012f);
            }
            Head[Slot.Stone].Tube(rim, Curve.Taper(25, 0.0190f, 0.0190f), 6, 0.10f, 5, true, true);
            Head[Slot.Gilt].Tube(line, Curve.Taper(25, 0.0050f, 0.0050f), 4);
            for (int s = 0; s < 2; s++)
            {
                for (int k = 0; k < 6; k++)
                {
                    int i = s == 0 ? 2 + k * 2 : 22 - k * 2, next = s == 0 ? i + 1 : i - 1;
                    Vector3 along = (rim[next] - rim[i]).normalized;
                    Crocket(Head[Slot.Stone], rim[i], new Vector3(s == 0 ? 1f : -1f, 0.35f, 0.15f).normalized, along, 0.040f - k * 0.002f);
                }
                Runes(Head[Slot.Gilt], (u, v, lift) => Hood(s == 0 ? v : 1f - v, u, 0.0035f + lift), 15, 0.030f, 0.062f, 0.0028f, 60 + s, 0.10f, 0.66f);
            }
            Vector3 peak = rim[12];
            Head[Slot.Gilt].Tube(new[] { peak + new Vector3(0f, -0.01f, 0.01f), peak + new Vector3(0f, 0.035f, 0.016f), peak + new Vector3(0f, 0.050f, 0.018f), peak + new Vector3(0f, 0.095f, 0.016f) }, new[] { 0.012f, 0.010f, 0.019f, 0.002f }, 6);
        }

        void OrganPipes()
        {
            for (int k = 0; k < 3; k++)
            {
                float r = 0.044f - k * 0.006f;
                Vector3 foot = new Vector3(0.02f + k * 0.085f, 0.36f + k * 0.06f, -0.27f), top = foot + new Vector3(0.05f + k * 0.035f, 1.02f - k * 0.21f, -0.13f - k * 0.02f), along = (top - foot).normalized;
                AddVent(Body, top, along, 0.44f);
                Body[Slot.OldBrass].Tube(new[] { foot, foot + along * 0.10f, foot + along * 0.13f, Vector3.Lerp(foot, top, 0.6f), top }, new[] { r * 0.4f, r * 0.95f, r, r, r * 0.97f }, 12, 0f, 0, true, false);
                Body[Slot.Pupil].Blob(top - along * 0.012f, new Vector3(r * 0.9f, 0.012f, r * 0.9f), 0f, 0, 4, 9);
                // The mouth of the pipe, cut like lips, with teeth in it.
                Body[Slot.Pupil].Blob(foot + along * 0.19f + Vector3.back * r * 0.86f, new Vector3(r * 0.62f, r * 0.42f, r * 0.25f), 0f, 0, 5, 8);
                for (int s = -1; s <= 1; s += 2) Body[Slot.OldBrass].Blob(foot + along * (0.19f + s * r * 0.48f) + Vector3.back * r * 0.92f, new Vector3(r * 0.72f, r * 0.16f, r * 0.24f), 0f, 0, 5, 8);
                for (int i = 0; i < 5; i++) { Vector3 at = foot + along * (0.19f + r * 0.42f) + new Vector3((i - 2f) * r * 0.24f, 0f, -r * 1.02f); Body[Slot.Fang].Tube(new[] { at, at - along * r * 0.42f }, new[] { r * 0.10f, r * 0.05f }, 4); }
                foreach (float t in new[] { 0.34f, 0.66f, 0.97f }) Clamp(Body[Slot.DarkMetal], Vector3.Lerp(foot, top, t), along, r, r * 0.22f, 9);
                Vector3 east = Vector3.Cross(along, Vector3.back).normalized, north = Vector3.Cross(along, east);
                for (int i = 0; i < 6; i++) { float a = i * 1.0472f; Vector3 o = east * Mathf.Cos(a) + north * Mathf.Sin(a); Crocket(Body[Slot.OldBrass], top + o * r * 0.9f - along * 0.006f, o * 0.35f + along, o, r * (0.75f + 0.35f * (i * 3 % 4) / 3f)); }
            }
            foreach (float y in new[] { 0.60f, 0.86f })
                Body[Slot.Rope].Tube(Curve.Through(9, new Vector3(-0.16f, y, -0.20f), new Vector3(0f, y, -0.33f), new Vector3(0.16f, y - 0.01f, -0.36f), new Vector3(0.27f, y, -0.30f), new Vector3(0.25f, y, -0.12f)), Curve.Taper(9, 0.012f, 0.012f), 5, 0.3f, 7);
        }

        void BuildWardenLimbs()
        {
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, upper = i == 0 ? ArmBone : ShortArm, fore = i == 0 ? 0.80f : ShortFore;
                Part arm = Arms[i] = Add(i == 0 ? "Shear arm" : "Withered arm", Body, new Vector3(s * 0.285f, 0.93f, -0.02f));
                Part lower = Forearms[i] = Add(i == 0 ? "Shear forearm" : "Withered forearm", arm, new Vector3(0f, -upper, 0f));
                arm[Slot.OldBone].Blob(Vector3.zero, new Vector3(0.060f, 0.066f, 0.060f), 0.15f, i, 7, 10);
                float bulk = i == 0 ? 0.036f : 0.029f;
                // Bone, with a cage of iron and the last of the muscle wound round it.
                LongBone(arm[Slot.OldBone], Vector3.zero, new Vector3(0f, -upper, 0f), bulk * 0.92f, new Vector3(0f, 0f, 0.012f), 8);
                Braid(arm, new Vector3(0f, -0.02f, 0.006f), new Vector3(0f, -upper + 0.03f, 0.004f), bulk * 1.18f, s * 0.9f, 12, (Slot.Flesh, bulk * 0.44f), (Slot.DarkMetal, 0.0075f), (Slot.Flesh, bulk * 0.32f), (Slot.DarkMetal, 0.0075f));
                foreach (float t in new[] { 0.10f, 0.40f, 0.90f }) Clamp(arm[Slot.DarkMetal], new Vector3(0f, -upper * t, 0.006f), Vector3.up, bulk * 1.32f, 0.011f, 10);
                Wrap(arm[Slot.Cloth], new Vector3(0f, -upper * 0.50f, 0.012f), new Vector3(0f, -upper * 0.78f, 0.010f), bulk * 1.42f, 4, 0.070f);
                // Loose sleeve ends blow about at the shoulder.
                for (int k = 0; k < 3; k++) Tatter(arm[Slot.Shroud], Around(k * 110f + 40f) * 0.045f + Vector3.down * 0.02f, Around(k * 110f + 130f), Vector3.down * (0.34f + k * 0.06f), 0.10f, k + 20 + i);
                // The elbow is somebody else's head.
                lower[Slot.OldBone].Blob(Vector3.zero, new Vector3(0.044f, 0.054f, 0.046f), 0.12f, i, 7, 9);
                Relic(lower, Frame.Facing(new Vector3(0f, 0.004f, -0.030f), new Vector3(s * 0.35f, 0.05f, -1f), new Vector3(0.1f, 1f, 0f)), 0.105f, 80 + i);
                LongBone(lower[Slot.OldBone], new Vector3(0.018f, -0.02f, 0f), new Vector3(0.018f, -fore, 0f), 0.024f, new Vector3(0.010f, 0f, 0.014f), 8);
                LongBone(lower[Slot.OldBone], new Vector3(-0.018f, -0.02f, -0.006f), new Vector3(-0.018f, -fore, 0f), 0.018f, new Vector3(-0.012f, 0f, -0.006f));
                Braid(lower, new Vector3(0f, 0.01f, 0.010f), new Vector3(0f, -fore + 0.02f, 0.008f), 0.034f, -s * 0.7f, 11, (Slot.Flesh, 0.0095f), (Slot.Flesh, 0.0060f), (Slot.DarkMetal, 0.0042f));
                foreach (float t in new[] { 0.24f, 0.86f }) Clamp(lower[Slot.OldBrass], new Vector3(0f, -fore * t, 0f), Vector3.up, 0.040f, 0.0095f, 11);
                Tatter(lower[Slot.Cloth], new Vector3(0f, -fore * 0.30f, -0.03f), Vector3.right, new Vector3(0.02f, -0.24f, -0.05f), 0.06f, 90 + i);
                if (i == 0)
                {
                    // The hand is bound to the shears, which it will never put down.
                    BoneHand(lower, new Vector3(0f, -fore, 0f), new Vector3(78f, ShearTurn, 0f), 0.24f, 0.10f, 0.45f, 1f);
                    Wrap(lower[Slot.Cloth], new Vector3(0f, -fore + 0.05f, 0f), new Vector3(0f, -fore - 0.12f, 0.01f), 0.052f, 4, 0.05f);
                    Frame turn = Frame.At(new Vector3(0f, -Pivot, 0f), new Vector3(0f, ShearTurn, 0f));
                    foreach (float side in new[] { 1f, -1f })
                    {
                        // Two bowed handles meet at the pivot, each ridged like a horn.
                        var bow = new Vector3[17];
                        var thick = new float[17];
                        for (int k = 0; k < 17; k++) { float a = k / 16f; bow[k] = turn.Point(new Vector3(0f, a * 0.30f, side * Mathf.Sin(a * Mathf.PI) * 0.075f)); thick[k] = Mathf.Lerp(0.0165f, 0.0120f, a) * (k % 2 == 0 ? 1.12f : 0.88f); }
                        lower[Slot.DarkMetal].Tube(bow, thick, 7);
                        if (side > 0f) Relic(lower, new Frame(turn.Z * -side, turn.Y, turn.X * side, turn.Point(new Vector3(side * 0.034f, 0.004f, 0f))), 0.074f, 95 + (int)side);
                    }
                    lower[Slot.OldBrass].Place(new Vector3(0f, -Pivot, 0f), new Vector3(0f, ShearTurn, 90f)).Lathe(12, false, V(0.030f, -0.034f), V(0.044f, -0.030f), V(0.040f, -0.022f), V(0.036f, 0f), V(0.040f, 0.022f), V(0.044f, 0.030f), V(0.030f, 0.034f));
                    ShearBlade(lower, new Vector3(0f, -Pivot, 0f), -1f);
                }
                else BoneHand(lower, new Vector3(0f, -fore, 0f), new Vector3(90f, -100f, 0f), 0.36f, 0.085f, 0.6f, 1f);

                Part leg = Legs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Body, new Vector3(s * 0.12f, -0.03f, 0f));
                Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", leg, new Vector3(0f, -Thigh, 0f));
                LongBone(leg[Slot.OldBone], Vector3.zero, new Vector3(0f, -Thigh, 0f), 0.038f, new Vector3(0f, 0f, 0.02f), 8);
                Braid(leg, new Vector3(0f, -0.04f, 0.010f), new Vector3(0f, -Thigh + 0.05f, 0.008f), 0.044f, s * 0.8f, 11, (Slot.Flesh, 0.0140f), (Slot.DarkMetal, 0.0070f), (Slot.Flesh, 0.0100f));
                foreach (float t in new[] { 0.55f, 0.88f }) Clamp(leg[Slot.DarkMetal], new Vector3(0f, -Thigh * t, 0.010f), Vector3.up, 0.048f, 0.012f, 10);
                // Each knee is capped with a skull that has worn smooth.
                shin[Slot.OldBone].Blob(new Vector3(0f, 0f, 0.004f), new Vector3(0.044f, 0.056f, 0.046f), 0.12f, i, 7, 9);
                Relic(shin, Frame.Facing(new Vector3(0f, 0.004f, 0.030f), new Vector3(s * 0.12f, 0.05f, 1f), new Vector3(s * 0.12f, 1f, 0f)), 0.112f, 85 + i);
                float ankle = -Shin + 0.27f;
                LongBone(shin[Slot.OldBone], new Vector3(0f, -0.02f, 0f), new Vector3(0f, ankle, 0f), 0.032f, new Vector3(0f, 0f, 0.018f), 8);
                LongBone(shin[Slot.OldBone], new Vector3(s * 0.030f, -0.05f, -0.012f), new Vector3(s * 0.026f, ankle, -0.008f), 0.015f, new Vector3(s * 0.008f, 0f, 0f), 6);
                Braid(shin, new Vector3(0f, -0.05f, 0.012f), new Vector3(0f, ankle + 0.02f, 0.004f), 0.036f, -s * 0.8f, 9, (Slot.Flesh, 0.0080f), (Slot.DarkMetal, 0.0045f));
                Wrap(shin[Slot.Cloth], new Vector3(0f, -0.26f - i * 0.08f, 0.010f), new Vector3(0f, ankle + 0.10f, 0f), 0.047f, 4 - i, 0.07f);
                Clamp(shin[Slot.DarkMetal], new Vector3(0f, ankle + 0.035f, 0f), Vector3.up, 0.043f, 0.012f, 10);
                Tatter(shin[Slot.Cloth], new Vector3(0f, ankle + 0.08f, -0.045f), Vector3.right, new Vector3(0.02f, -0.24f, -0.05f), 0.06f, 9 + i);
                // Toes down, only just touching.
                shin[Slot.OldBone].Blob(new Vector3(0f, ankle - 0.015f, -0.012f), new Vector3(0.038f, 0.040f, 0.050f), 0.15f, i, 6, 8);
                shin[Slot.Flesh].Tube(new[] { new Vector3(0f, ankle + 0.02f, -0.046f), new Vector3(0f, ankle - 0.06f, -0.030f), new Vector3(0f, ankle - 0.13f, 0.004f) }, new[] { 0.013f, 0.010f, 0.005f }, 5);
                for (int f = 0; f < 5; f++)
                {
                    float x = (f - 2f) * 0.021f, end = -Shin + (f == 0 || f == 4 ? 0.035f : f == 2 ? 0f : 0.012f);
                    Vector3 instep = new Vector3(x * 1.1f, ankle - 0.13f, 0.030f), ball = new Vector3(x * 1.4f, end + 0.062f, 0.022f), tip = new Vector3(x * 1.45f, end + 0.022f, 0.004f);
                    Phalanx(shin[Slot.OldBone], new Vector3(x * 0.6f, ankle, 0f), instep, 0.0105f);
                    Phalanx(shin[Slot.OldBone], instep, ball, 0.0100f);
                    Phalanx(shin[Slot.OldBone], ball, tip, 0.0085f);
                    shin[Slot.Pupil].Tube(new[] { Vector3.Lerp(ball, tip, 0.7f) + Vector3.forward * 0.004f, tip + new Vector3(0f, -0.004f, 0.004f), new Vector3(x * 1.45f, end, -0.002f) }, new[] { 0.0060f, 0.0055f, 0.0012f }, 5);
                }
            }
        }

        // ---- posing ----

        /// <summary>
        /// Bends a two-bone limb so that a point on its lower half reaches a target, with the joint towards pole. Limbs are built
        /// hanging down with their joint to the front. Returns the lower half's frame.
        /// </summary>
        static Frame Bend(Frame body, Part upper, Part lower, Vector3 end, Vector3 target, Vector3 pole)
        {
            Vector3 hip = body.Point(upper.Position), to = target - hip;
            float a = lower.RestPosition.magnitude, b = end.magnitude, far = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            Vector3 dir = to.normalized, out_ = (pole - dir * Vector3.Dot(pole, dir)).normalized, across = Vector3.Cross(dir, out_);
            float along = (a * a + far * far - b * b) / (2f * far), high = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 knee = hip + dir * along + out_ * high, thigh = knee - hip, shin = hip + dir * far - knee;
            Frame top = Frame.Matching(hip, lower.RestPosition, Vector3.forward, thigh, Vector3.Cross(across, thigh));
            Frame low = Frame.Matching(knee, end, Vector3.forward, shin, Vector3.Cross(across, shin));
            upper.Euler = body.Local(top).Euler;
            lower.Euler = top.Local(low).Euler;
            return low;
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        /// <summary>How far through a window of time, 0 to 1.</summary>
        static float Span(float t, float from, float to) => Mathf.Clamp01((t - from) / (to - from));
        /// <summary>A value that holds still, then snaps to a new one. Between -1 and 1.</summary>
        static float Tick(float t, float seed)
        {
            float step = Mathf.Floor(t), a = Noise.Value(step * 1.7f + 0.5f, seed), b = Noise.Value((step + 1f) * 1.7f + 0.5f, seed);
            return Mathf.Lerp(a, b, Ease((t - step - 0.9f) * 10f)) * 2f - 1f;
        }

        public void Apply(in Pose pose)
        {
            Sprite.Root.Hidden = pose.Empty || Small && pose.Folded > 0.62f;
            if (Small) panes.Hidden = Sprite.Root.Hidden;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.Time * 1.15f, Fury = Mathf.Clamp01(pose.Anger + pose.Flinch + pose.Toll) });
            if (Small) PoseCrawler(pose);
            else PoseWarden(pose);
            ReapplyTells();
            ApplyCageOpen(EffectiveCageOpen(pose.Broken));
        }

        protected override void ApplyMaskTilt(float tiltDegrees, float clock)
        {
            bool crooked = Mathf.Abs(tiltDegrees) > 1f;
            bool rising = !crooked && currentTells.Flicker > 0.1f;
            float sway = crooked ? Mathf.Sin(clock * 3.4f) * 3.8f + Mathf.Sin(clock * 8.1f) * 1.9f : 0f;
            // Exaggerate the crooked wire-hang (~28-32 deg) so Spiteful reads immediately from 12 m, Rising gazes softly upward, Blank stays dead-plumb.
            float tilt = crooked ? tiltDegrees * 2.65f + sway : 0f;
            float rad = tilt * Mathf.Deg2Rad;
            if (Small)
            {
                float skyLift = rising ? -18f : 0f;
                mask.Euler = new Vector3(skyLift + Mathf.Abs(tilt) * 0.30f, tilt * 0.25f, tilt);
                mask.Position = mask.RestPosition + new Vector3(Mathf.Sin(rad) * 0.085f, -Mathf.Abs(Mathf.Sin(rad)) * 0.048f + (rising ? 0.015f : 0f), crooked ? 0.025f : 0f);
                Head.Euler = new Vector3(baseHeadEuler.x + (rising ? -14f : crooked ? 8f : 0f), baseHeadEuler.y, crooked ? tilt * 0.32f : 0f);
            }
            else
            {
                float skyLift = rising ? -16f : 0f;
                mask.Euler = new Vector3(skyLift + Mathf.Abs(tilt) * 0.34f, tilt * 0.42f, tilt);
                mask.Position = mask.RestPosition + new Vector3(Mathf.Sin(rad) * 0.072f, -Mathf.Abs(Mathf.Sin(rad)) * 0.062f + (rising ? 0.015f : 0f), crooked ? 0.032f : 0f);
                Head.Euler = new Vector3(baseHeadEuler.x + (rising ? -14f : crooked ? 10f : 0f), baseHeadEuler.y, crooked ? tilt * 0.38f : 0f);
            }
        }

        protected override void ApplySpriteTell(SoulTells tells, float clock)
        {
            if (Sprite.Root.Hidden) return;
            Sprite.Show(tells, clock, 1f);
        }

        protected override void ApplyCageOpen(float open)
        {
            if (barsLeft == null || barsRight == null) return;
            barsLeft.Euler = new Vector3(open * 14f, -open * 68f, open * 11f);
            barsRight.Euler = new Vector3(open * 14f, open * 68f, -open * 11f);
            barsLeft.Position = barsLeft.RestPosition + new Vector3(-open * 0.03f, 0f, open * 0.05f);
            barsRight.Position = barsRight.RestPosition + new Vector3(open * 0.03f, 0f, open * 0.05f);
        }

        void PoseCrawler(in Pose pose)
        {
            const float cycle = 3.6f, perStride = 0.3125f, step = cycle * 0.5f * perStride;
            float t = pose.Time, alive = 1f - pose.Broken, fall = Ease(pose.Broken), anger = pose.Anger * alive, risen = 1f - pose.Folded, gait = pose.StrideAmount * alive * risen;
            float up = Ease(pose.Strike), down = Mathf.Clamp01(pose.Strike - 1f), lift = up * (1f - down);

            // The body moves in bursts and stops dead between them, though the machine as a whole keeps its pace.
            float half = Mathf.Repeat(pose.Stride / (cycle * 0.5f), 1f), surge = (Ease(half / 0.5f) - half - 0.14f) * step * gait;
            // Getting up: four heaves, each falling back a little.
            float rise = 0f;
            for (int k = 0; k < 4; k++) { float h = Span(risen, 0.44f + k * 0.12f, 0.50f + k * 0.12f); rise += 0.25f * (Ease(h) + 0.35f * Mathf.Sin(h * Mathf.PI)); }
            float stand = rise * (1f - fall);
            float high = Mathf.Lerp(0.27f, 0.72f, stand) - anger * 0.10f * risen + lift * 0.14f - down * 0.11f + Mathf.Sin(t * 1.3f) * 0.006f * stand;
            Body.Position = new Vector3(Mathf.Sin(risen * 40f) * 0.03f * stand * (1f - rise), high, surge - lift * 0.16f + down * 0.24f - pose.Flinch * 0.12f);
            Body.Euler = new Vector3((1f - rise) * 14f + fall * 12f - anger * 5f * (1f - up) - lift * 32f + down * 16f - pose.Flinch * 18f, (1f - rise) * 8f, (1f - rise) * -9f + fall * 17f + Mathf.Sin(risen * 26f) * 9f * rise * (1f - rise) + Tick(t * 0.6f, 3f) * 2f * stand);
            Frame body = Frame.At(Body.Position, Body.Euler);

            // The mask is face down until the very end, then turns to the front.
            float face = Ease(Span(risen, 0.80f, 0.94f)), spin = Ease(Span(risen, 0.90f, 1f)), limp = fall;
            Head.Position = Head.RestPosition + new Vector3(0f, -0.13f, 0.10f) * (1f - face);
            baseHeadEuler = Head.Euler = new Vector3((1f - face) * 82f + limp * 40f - pose.Flinch * 25f + down * 8f + lift * 24f, pose.Look * alive * face, Tick(t * 1.1f, 5f) * 5f * alive);
            // Seen from the front it ticks round like the hand of a clock, and shivers when it hunts.
            baseCrawlerMaskEuler = new Vector3(0f, 0f, (1f - spin) * 200f + Tick(t * 0.45f, 9f) * 16f * alive * (1f - anger) + anger * (Tick(t * 3f, 2f) * 26f + Mathf.Sin(t * 37f) * 2.5f));
            mask.Euler = baseCrawlerMaskEuler;
            mask.Position = mask.RestPosition;
            float gape = Mathf.Clamp01(anger * 0.45f + lift + down * 0.7f + pose.Flinch * 0.6f);
            // The jaw is the crown of the upside-down head, so it drops like anyone's.
            jaw.Position = new Vector3(0f, -gape * 0.030f, gape * 0.012f);
            jaw.Euler = new Vector3(gape * 20f, 0f, gape * -9f);

            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, turn = LimbTurn(i), late = i / 2 * 0.03f;
                Vector3 out_ = Around(turn);
                // Where the hand stands, wrist above its fingertips.
                float reach = 1.16f - (i / 2 == 1 ? 0.06f : 0f) + (Noise.Value(i * 3.7f, 1f) - 0.5f) * 0.16f;
                Vector3 wrist = new Vector3(out_.x * reach, Wrist, out_.z * reach * 0.92f - 0.02f);
                // Three hands go forward at once, in the first quarter of the cycle. They are planted for the rest.
                float phase = Mathf.Repeat(pose.Stride / cycle + ((i / 2 + i % 2) % 2 == 0 ? 0f : 0.5f) - late, 1f), swing = Mathf.Clamp01(phase / 0.25f), held = Mathf.Clamp01((phase - 0.25f) / 0.75f);
                const float stance = cycle * 0.75f * perStride;
                wrist.z += (phase < 0.25f ? Mathf.Lerp(-0.5f, 0.5f, Ease(swing)) : 0.5f - held) * stance * gait;
                float air = Mathf.Sin(swing * Mathf.PI) * (phase < 0.25f ? 1f : 0f) * gait;
                // Standing still, one hand at a time feels about.
                float idle = (1f - gait) * alive * risen * (1f - up), beat = Mathf.Repeat(t * 0.37f + i * 0.61803f, 1f), feel = Mathf.Sin(Span(beat, 0.90f, 1f) * Mathf.PI) * idle;
                wrist += new Vector3(0f, air * 0.24f + feel * 0.10f, 0f);
                Vector3 pole = Vector3.up + out_ * 0.25f, point = out_;
                float flat = air * 0.5f + feel * 0.25f;
                if (i < 2)
                {
                    // The front pair rises, spread like a preacher's, and comes down together.
                    Vector3 raised = new Vector3(s * 0.62f, 1.92f, 0.62f), landed = new Vector3(s * 0.15f, Wrist, 1.06f);
                    wrist = Vector3.Lerp(wrist, raised, up);
                    wrist = Vector3.Lerp(wrist, landed, down * down);
                    pole = Vector3.Lerp(pole, new Vector3(s * 1.2f, 0.5f, -0.2f), lift);
                    point = Vector3.Lerp(point, Vector3.forward, up);
                    flat = Mathf.Lerp(flat, -0.9f, lift);
                }

                // Folded, the limbs lie woven round the shrine. Each hand comes out in its own time and slaps down.
                float start = new[] { 0.02f, 0.26f, 0.34f, 0.10f, 0.18f, 0.42f }[i], move = Span(risen, start, start + 0.20f), curl = (1f - Mathf.Lerp(Ease(move), move * move * move, 0.4f)) * (1f - fall);
                Vector3 elbow = Around(turn + 58f) * 0.80f + Vector3.up * (0.09f + i % 3 * 0.045f), tucked = Around(turn + 150f) * 0.80f + Vector3.up * (0.08f + i % 2 * 0.05f);
                float thrown = Mathf.Sin((1f - curl) * Mathf.PI) * (1f - fall);
                wrist = Vector3.Lerp(wrist, tucked, curl) + (out_ * 0.35f + Vector3.up * 0.62f) * thrown;
                pole = Vector3.Lerp(pole, elbow - body.Point(uppers[i].Position), curl) + Vector3.up * (thrown * 1.5f);
                point = Vector3.Lerp(point, Around(turn + 195f), curl);
                flat -= thrown * 0.8f;
                // Broken, they draw up over it.
                wrist = Vector3.Lerp(wrist, out_ * (0.62f + i % 3 * 0.10f) + Vector3.up * (0.13f + i % 2 * 0.05f), fall);

                Frame lower = Bend(body, uppers[i], lowers[i], hands[i].RestPosition, wrist, pole);
                // The hand lies flat whatever the limb does, and droops from the wrist in the air.
                Frame hand = Frame.At(Vector3.zero, new Vector3(flat * 62f + curl * 14f, Mathf.Atan2(point.x, point.z) * Mathf.Rad2Deg, curl * s * 30f));
                hands[i].Euler = lower.Local(new Frame(hand.X, hand.Y, hand.Z, lower.Origin)).Euler;
            }
        }

        void PoseWarden(in Pose pose)
        {
            const float cycle = 3.6f, perStride = 0.5f, standing = 0.6f;
            float t = pose.Time, alive = 1f - pose.Broken, fall = Ease(pose.Broken), toll = pose.Toll * alive, anger = pose.Anger * alive * (1f - toll), gait = pose.StrideAmount * alive * (1f - toll);
            float up = Ease(pose.Strike), down = Mathf.Clamp01(pose.Strike - 1f), lift = up * (1f - down);
            float shake = toll * toll * (Mathf.Sin(t * 71f) + 0.6f * Mathf.Sin(t * 53f + 1f));

            // It glides, held level, but catches once in every step as if on a chain.
            float half = Mathf.Repeat(pose.Stride / (cycle * 0.5f), 1f), hitch = half < 0.72f ? -half * 0.10f : Mathf.Lerp(-0.072f, 0f, Ease((half - 0.72f) / 0.16f));
            float dip = Mathf.Sin(Span(half, 0.66f, 0.92f) * Mathf.PI) * gait;
            Body.Position = new Vector3(shake * 0.006f, Hip - anger * 0.17f * (1f - up) - down * 0.22f - dip * 0.022f - fall * 0.80f, (hitch + 0.036f) * gait * 1.4f - anger * 0.10f + down * 0.22f - lift * 0.12f - fall * 0.10f - pose.Flinch * 0.10f);
            Body.Euler = new Vector3(5f + anger * 34f * (1f - up * 0.6f) - lift * 20f + down * 32f - toll * 13f + fall * 30f - pose.Flinch * 16f + Mathf.Sin(t * 0.8f) * 0.8f * alive, lift * 20f - down * 24f, 2.5f + dip * 2.5f + shake * 1.3f + fall * 11f - lift * 6f);
            Frame body = Frame.At(Body.Position, Body.Euler);

            // Whatever the body does, the hood stays level and on what it is looking at.
            float cock = Tick(t * 0.5f, 5f) * 9f * alive * (1f - toll) + anger * Tick(t * 2.6f, 8f) * 15f;
            Frame gaze = Frame.At(Vector3.zero, new Vector3(anger * 4f - toll * 56f + fall * 62f - pose.Flinch * 30f - lift * 6f + down * 14f + shake * 3f, pose.Look * alive + Tick(t * 0.7f, 2f) * 3f * alive, cock + shake * 4f + fall * 24f));
            Head.Position = Head.RestPosition + new Vector3(0f, -0.17f, 0.20f) * anger * (1f - up * 0.7f) + new Vector3(0f, 0.05f, -0.02f) * toll;
            baseHeadEuler = Head.Euler = body.Local(gaze).Euler;
            float gape = Mathf.Clamp01(toll + anger * 0.30f + (lift + down) * 0.5f + pose.Flinch * 0.4f + fall * 0.5f);
            jaw.Position = jaw.RestPosition + new Vector3(0.01f, -0.095f, 0.02f) * gape;
            jaw.Euler = new Vector3(gape * 26f + shake * 5f, -gape * 10f, -gape * 24f);

            float trail = anger * 12f + fall * 6f;
            skirt.Euler = body.Local(Frame.At(Vector3.zero, new Vector3(trail + hitch * -40f * gait + down * 10f, 0f, Mathf.Sin(t * 0.9f) * 1.2f * alive + shake))).Euler;
            // The bell hangs straight, swings with the step and is flung about by the toll.
            bell.Euler = body.Local(Frame.At(Vector3.zero, new Vector3(Mathf.Sin(t * 2.2f) * 3f * alive + dip * 16f + toll * Mathf.Sin(t * 19f) * 38f, 0f, Mathf.Sin(t * 1.7f) * 3f * alive + toll * Mathf.Sin(t * 23f) * 14f + pose.Flinch * 30f))).Euler;

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, phase = Mathf.Repeat(pose.Stride / cycle + i * 0.5f, 1f), travel = cycle * standing * perStride, swing = Mathf.Clamp01((phase - standing) / (1f - standing));
                // The foot is still on the ground for six tenths of the cycle, then is drawn through low.
                float z = phase < standing ? 0.5f - phase / standing : Mathf.Lerp(-0.5f, 0.5f, Ease(swing));
                float rest = (i == 0 ? -0.10f : 0.10f) - anger * s * 0.10f + up * (i == 0 ? -0.16f : 0.30f);
                Vector3 foot = new Vector3(s * (0.105f + anger * 0.07f + up * 0.05f), Mathf.Sin(swing * Mathf.PI) * 0.10f * gait, Mathf.Lerp(rest, z * travel, gait * (1f - up)));
                foot = Vector3.Lerp(foot, new Vector3(s * 0.20f, 0.02f, -0.42f), fall);
                Bend(body, Legs[i], Shins[i], new Vector3(0f, -Shin, 0f), foot, new Vector3(s * (0.10f + anger * 0.5f), 0f, 1f));
            }

            // The shears trail on the ground behind. To strike, the whole arm goes back and over like a bell wheel.
            Vector3 shoulder = body.Point(Arms[0].Position), tip = new Vector3(0.42f + anger * 0.14f + Mathf.Sin(pose.Stride * 2f / cycle * Mathf.PI) * 0.05f * gait, 0.02f, -0.72f - anger * 0.52f);
            tip = Vector3.Lerp(tip, new Vector3(0.42f, 0.02f, -0.30f), toll);
            Vector3 blow = new Vector3(0.10f, 0.04f, 2.1f), from = tip - shoulder, onto = blow - shoulder;
            float rest_ = Mathf.Atan2(from.z, -from.y), over = -3.35f, land = Mathf.Atan2(onto.z, -onto.y) - Mathf.PI * 2f, fallen = down * down;
            float wheel = Mathf.Lerp(Mathf.Lerp(rest_, over, up), land, fallen), far = Mathf.Lerp(Mathf.Lerp(V(from.y, from.z).magnitude, 2.62f, up), V(onto.y, onto.z).magnitude, fallen);
            if (up > 0f) tip = shoulder + new Vector3(Mathf.Lerp(Mathf.Lerp(from.x, 0.10f, up), onto.x, fallen), -Mathf.Cos(wheel) * far, Mathf.Sin(wheel) * far);
            tip = Vector3.Lerp(tip, new Vector3(0.75f, 0.02f, 1.05f), fall);
            Vector3 back = new Vector3(0.55f, 0.1f, -1f), away = up > 0f ? new Vector3(0.8f, Mathf.Sin(wheel), Mathf.Cos(wheel)) : back;
            Bend(body, Arms[0], Forearms[0], ShearTip, tip, Vector3.Lerp(back, away, up));
            // The shears open and shut on nothing.
            float snip = Mathf.Max(0f, Mathf.Sin(t * (3f + anger * 9f)) * Tick(t * 0.8f, 6f)) * (0.35f + anger * 0.9f);
            blade.Euler = Frame.At(Vector3.zero, new Vector3(0f, ShearTurn, 0f)).Then(Frame.At(Vector3.zero, new Vector3(-Mathf.Max(2f + snip * 13f, lift * 30f) * alive, 0f, 0f))).Then(Frame.At(Vector3.zero, new Vector3(0f, -ShearTurn, 0f))).Euler;

            // The short arm is held to its chest like something hurt, until it wants you.
            Vector3 wrist = body.Point(new Vector3(-0.20f, 0.13f, 0.30f)) + new Vector3(0f, Tick(t * 0.9f, 4f) * 0.02f, 0f);
            wrist = Vector3.Lerp(wrist, body.Point(new Vector3(-0.30f, 0.62f, 0.86f)) + new Vector3(Tick(t * 3f, 1f) * 0.05f, Tick(t * 3.4f, 7f) * 0.06f, 0f), anger);
            Vector3 left = body.Point(Arms[1].Position);
            wrist = Vector3.Lerp(wrist, left + new Vector3(-0.05f, -1.05f, 0.05f), toll);
            wrist = Vector3.Lerp(wrist, left + new Vector3(-0.35f, -0.6f, 0.55f), up);
            wrist = Vector3.Lerp(wrist, new Vector3(-0.42f, 0.16f, 0.62f), fall);
            Bend(body, Arms[1], Forearms[1], new Vector3(0f, -ShortFore, 0f), wrist, new Vector3(-0.8f, -0.2f, -1f));
        }
    }
}
