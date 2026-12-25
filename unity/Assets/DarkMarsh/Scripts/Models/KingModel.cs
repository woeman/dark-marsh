using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The Drowned King: a walking mass of trunk and root, about 50 m tall, with a forest and abandoned homes on its back.
    /// Asleep, everything below its back is under the marsh, so it reads as a wooded hill.
    /// </summary>
    public sealed class KingModel : Rig
    {
        public const float SunkDepth = 27f;
        public const int LegCount = 6;

        public readonly Part Root, Body, Head, Jaw, Lid;
        public readonly Part[] Legs = new Part[LegCount], Shins = new Part[LegCount];
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2];

        /// <summary>The eye in head space, and the club in forearm space.</summary>
        public static readonly Vector3 EyeOffset = new Vector3(0.6f, 1.8f, 8.4f);
        public static readonly Vector3 FistOffset = new Vector3(0f, -13.5f, 5f);

        readonly Rng rng = new Rng(77);

        public KingModel()
        {
            Root = Add("Drowned King", null, Vector3.zero);
            Body = Add("Body", Root, new Vector3(0f, 24f, 0f));
            BuildBody();
            Head = Add("Head", Body, new Vector3(0f, 0.5f, 13f));
            Jaw = Add("Jaw", Head, new Vector3(0f, -2.6f, 2f));
            Lid = Add("Eyelid", Head, EyeOffset);
            BuildHead();
            for (int i = 0; i < LegCount; i++) BuildLeg(i);
            for (int i = 0; i < 2; i++) BuildArm(i);
            BuildForest();
            BuildSettlement();
        }

        static Vector3[] Curve(params Vector3[] points)
        {
            var result = new List<Vector3>();
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 p0 = points[Mathf.Max(i - 1, 0)], p1 = points[i], p2 = points[i + 1], p3 = points[Mathf.Min(i + 2, points.Length - 1)];
                for (int s = 0; s < 5; s++)
                {
                    float t = s / 5f;
                    result.Add(0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t * t + (3f * p1 - p0 - 3f * p2 + p3) * t * t * t));
                }
            }
            result.Add(points[points.Length - 1]);
            return result.ToArray();
        }

        static float[] Taper(int count, params float[] radii)
        {
            var result = new float[count];
            for (int i = 0; i < count; i++)
            {
                float scaled = i / (float)(count - 1) * (radii.Length - 1);
                int low = Mathf.Min((int)scaled, radii.Length - 2);
                result[i] = Mathf.Lerp(radii[low], radii[low + 1], scaled - low);
            }
            return result;
        }

        void Limb(Part part, Slot slot, Vector3[] path, float[] radii, int sides, float ridge)
        {
            part[slot].Tube(path, radii, sides, ridge, (int)(rng.Next() * 90f), true, true, 0.16f);
        }

        void BuildBody()
        {
            Vector3[] spine = Curve(new Vector3(0f, -4f, -19f), new Vector3(0f, 0f, -12f), new Vector3(0f, 3f, -3f), new Vector3(0f, 3f, 6f), new Vector3(0f, 0.5f, 14f));
            Limb(Body, Slot.Bark, spine, Taper(spine.Length, 3f, 8f, 11f, 10f, 6f), 40, 0.42f);

            // Fused trunks and roots wrapped over the main mass.
            for (int i = 0; i < 22; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, turn = rng.Range(0.1f, 2.4f), z = rng.Range(-13f, 6f), length = rng.Range(9f, 17f);
                Vector3 On(float dz, float twist, float lift)
                {
                    float angle = turn + twist;
                    float radius = Mathf.Lerp(10.8f, 6.8f, Mathf.Abs(z + dz + 1f) / 17f) + lift;
                    return new Vector3(side * Mathf.Sin(angle) * radius, 2.2f + Mathf.Cos(angle) * radius, z + dz);
                }
                Vector3[] path = Curve(On(0f, -0.2f, -1.2f), On(length * 0.33f, 0.2f, 0.5f), On(length * 0.66f, 0.5f, 0.3f), On(length, 0.95f, -1.4f));
                float thick = rng.Range(0.7f, 1.7f);
                Limb(Body, i % 5 == 0 ? Slot.Moss : Slot.Bark, path, Taper(path.Length, thick, thick * 1.1f, thick * 0.4f), 10, 0.35f);
            }

            // Roots and weed hanging from the belly, still dripping.
            for (int i = 0; i < 60; i++)
            {
                float z = rng.Range(-15f, 11f), x = rng.Signed() * 8.5f, drop = rng.Range(3f, 11f);
                float top = -4f + Mathf.Abs(x) * 0.35f + Mathf.Abs(z) * 0.12f;
                Vector3[] path = Curve(new Vector3(x, top + 2f, z), new Vector3(x + rng.Signed(), top - drop * 0.5f, z + rng.Signed()),
                    new Vector3(x + rng.Signed() * 1.6f, top - drop, z + rng.Signed() * 1.6f));
                Limb(Body, i % 3 == 0 ? Slot.Moss : Slot.WetBark, path, Taper(path.Length, rng.Range(0.12f, 0.42f), 0.03f), 6, 0.2f);
            }

            // The turf of the "hill": a mossy crust along the back.
            for (int i = 0; i < 26; i++)
            {
                float z = rng.Range(-15f, 8f), x = rng.Signed() * 6.5f;
                float y = 13.2f - x * x * 0.075f - (z + 1f) * (z + 1f) * 0.03f;
                Body[Slot.Moss].Blob(new Vector3(x, y - 1f, z), new Vector3(rng.Range(2.2f, 4.2f), rng.Range(0.9f, 1.7f), rng.Range(2.2f, 4.4f)), 0.35f, i, 8, 14);
            }
        }

        void BuildHead()
        {
            Vector3[] skull = Curve(new Vector3(0f, 0f, -4f), new Vector3(0f, 0.8f, 1f), new Vector3(0f, 0.6f, 5f), new Vector3(0f, -0.6f, 8.2f));
            Limb(Head, Slot.Bark, skull, Taper(skull.Length, 6f, 6f, 5f, 2.3f), 30, 0.38f);

            // Brow ridges sweep over the one eye like a split trunk.
            for (int i = 0; i < 5; i++)
            {
                float x = -4.4f + i * 2.2f;
                Vector3[] brow = Curve(new Vector3(x * 1.15f, 3.4f, -1f), new Vector3(x + 0.4f, 5.6f, 3.4f), new Vector3(x * 0.8f + 0.7f, 4.4f, 7.4f), new Vector3(x * 0.6f + 1f, 2.9f, 9.3f));
                Limb(Head, Slot.Bark, brow, Taper(brow.Length, 1.3f, 1.3f, 0.9f, 0.3f), 10, 0.35f);
            }
            // A knotted socket around the eye.
            for (int i = 0; i < 9; i++)
            {
                float a = i / 9f * Mathf.PI * 2f, b = a + 1.1f;
                Vector3 On(float angle, float radius, float z) => EyeOffset + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * 0.85f, z);
                Vector3[] knot = Curve(On(a, 3f, -0.9f), On(a + 0.45f, 2.7f, 0.7f), On(b, 2.6f, 0.3f), On(b + 0.4f, 3f, -1.1f));
                Limb(Head, Slot.WetBark, knot, Taper(knot.Length, 0.35f, 0.62f, 0.3f), 8, 0.3f);
            }
            Head[Slot.Eye].Blob(EyeOffset + new Vector3(0f, 0f, 0.35f), new Vector3(2.1f, 1.8f, 1.35f), 0f, 0, 14, 22);

            Lid[Slot.Bark].Blob(new Vector3(0f, 0f, 0.6f), new Vector3(2.4f, 2.1f, 1.4f), 0.25f, 5, 10, 16);

            // Broken wood for teeth, above and below.
            for (int i = 0; i < 13; i++)
            {
                float x = (i - 6) * 0.72f, z = 8.4f - Mathf.Abs(x) * 0.75f;
                Head[Slot.WetBark].Tube(new[] { new Vector3(x, -1.4f, z), new Vector3(x * 1.05f, -2.9f - rng.Next() * 1.6f, z + 0.5f) }, new[] { 0.42f, 0.03f }, 6, 0f);
                Jaw[Slot.WetBark].Tube(new[] { new Vector3(x * 0.9f, 0f, z - 3f), new Vector3(x * 0.95f, 1.3f + rng.Next() * 1.3f, z - 2.4f) }, new[] { 0.4f, 0.03f }, 6, 0f);
            }
            Vector3[] jaw = Curve(new Vector3(0f, 0.2f, -4f), new Vector3(0f, -1f, 0f), new Vector3(0f, -0.9f, 5.2f));
            Limb(Jaw, Slot.Bark, jaw, Taper(jaw.Length, 3.6f, 3.8f, 1.8f), 18, 0.4f);

            // A beard of roots.
            for (int i = 0; i < 34; i++)
            {
                float x = rng.Signed() * 3.4f, z = rng.Range(-2f, 5f), drop = rng.Range(3f, 9f);
                Vector3[] path = Curve(new Vector3(x, -1.6f, z), new Vector3(x * 1.1f, -2f - drop * 0.5f, z + rng.Signed() * 0.6f), new Vector3(x * 1.2f + rng.Signed(), -2f - drop, z + rng.Signed()));
                Limb(Jaw, i % 3 == 0 ? Slot.Moss : Slot.WetBark, path, Taper(path.Length, rng.Range(0.12f, 0.36f), 0.03f), 6, 0.2f);
            }
            // A crown of dead limbs.
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * 1.15f;
                Vector3[] antler = Curve(new Vector3(x, 4f, 0f), new Vector3(x * 1.6f, 8f + rng.Next() * 2f, 1.2f), new Vector3(x * 2.4f + rng.Signed(), 11f + rng.Next() * 5f, 0.5f + rng.Signed() * 2f));
                Limb(Head, Slot.Bark, antler, Taper(antler.Length, 0.8f, 0.45f, 0.05f), 8, 0.3f);
                Vector3 fork = antler[antler.Length / 2];
                Limb(Head, Slot.Bark, new[] { fork, fork + new Vector3(rng.Signed() * 2.5f, 2.6f, rng.Signed() * 2f) }, new[] { 0.3f, 0.03f }, 6, 0.1f);
            }
        }

        void BuildLeg(int i)
        {
            float side = i % 2 == 0 ? 1f : -1f;
            int row = i / 2;
            float z = 8f - row * 10.5f, splay = row == 0 ? 3.5f : row == 1 ? 0f : -4.5f;
            Part leg = Legs[i] = Add($"Leg {i + 1}", Body, new Vector3(side * 6.8f, 0f, z));
            var knee = new Vector3(side * 8.2f, -7.5f, splay);
            Vector3[] thigh = Curve(new Vector3(-side * 3f, 1.5f, 0f), new Vector3(side * 3.4f, 1f, splay * 0.3f), new Vector3(side * 7.4f, -2.6f, splay * 0.75f), knee);
            Limb(leg, Slot.Bark, thigh, Taper(thigh.Length, 4.2f, 3.7f, 2.9f, 2.3f), 20, 0.42f);

            Part shin = Shins[i] = Add($"Root foot {i + 1}", leg, knee);
            shin[Slot.Bark].Blob(Vector3.zero, new Vector3(2.75f, 2.6f, 2.75f), 0.45f, 40 + i, 12, 18);
            Vector3[] lower = Curve(new Vector3(0f, 0.8f, 0f), new Vector3(side * 1f, -5f, 0.4f), new Vector3(side * 0.4f, -11f, 0f), new Vector3(side * 0.8f, -16.5f, 0.3f));
            Limb(shin, Slot.WetBark, lower, Taper(lower.Length, 2.5f, 2.1f, 1.8f, 2.4f), 18, 0.42f);
            for (int r = 0; r < 3; r++)
            {
                float turn = rng.Range(0f, 6.28f);
                Vector3[] wrap = Curve(new Vector3(Mathf.Cos(turn) * 1.6f, 0f, Mathf.Sin(turn) * 1.6f), new Vector3(Mathf.Cos(turn + 1f) * 2.1f + side, -6f, Mathf.Sin(turn + 1f) * 2.1f), new Vector3(Mathf.Cos(turn + 2f) * 2.2f, -13f, Mathf.Sin(turn + 2f) * 2.2f));
                Limb(shin, Slot.Bark, wrap, Taper(wrap.Length, 0.8f, 0.7f, 0.4f), 8, 0.3f);
            }
            for (int toe = 0; toe < 7; toe++)
            {
                float turn = toe / 7f * 6.28f + rng.Signed() * 0.25f, reach = rng.Range(4f, 7f);
                var direction = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Vector3[] root = Curve(new Vector3(side * 0.7f, -13.8f, 0.2f), direction * reach * 0.45f + Vector3.down * 14.8f, direction * reach + Vector3.down * 17.2f);
                Limb(shin, Slot.WetBark, root, Taper(root.Length, 1.4f, 0.95f, 0.15f), 10, 0.35f);
            }
        }

        void BuildArm(int i)
        {
            float side = i == 0 ? 1f : -1f;
            Part arm = Arms[i] = Add(i == 0 ? "Right limb" : "Left limb", Body, new Vector3(side * 6f, 3f, 11f));
            var elbow = new Vector3(side * 7.5f, -4f, 5f);
            Vector3[] upper = Curve(new Vector3(-side * 3f, 0f, -2f), new Vector3(side * 3f, 1.5f, 1f), new Vector3(side * 6.8f, -0.5f, 3.6f), elbow);
            Limb(arm, Slot.Bark, upper, Taper(upper.Length, 3.2f, 2.8f, 2.2f, 1.9f), 18, 0.42f);
            Part fore = Forearms[i] = Add(i == 0 ? "Right club" : "Left club", arm, elbow);
            fore[Slot.Bark].Blob(Vector3.zero, new Vector3(2.35f, 2.3f, 2.35f), 0.45f, 50 + i, 12, 18);
            Vector3[] lower = Curve(new Vector3(0f, 0.6f, 0f), new Vector3(side * 0.6f, -5f, 2f), FistOffset);
            Limb(fore, Slot.Bark, lower, Taper(lower.Length, 2f, 2f, 2.6f), 18, 0.42f);
            fore[Slot.WetBark].Blob(FistOffset, new Vector3(3.2f, 3.4f, 3.2f), 0.5f, 30 + i, 12, 18);
            for (int f = 0; f < 9; f++)
            {
                var out_ = new Vector3(rng.Signed(), rng.Range(-1f, 0.3f), rng.Signed()).normalized;
                Vector3[] finger = Curve(FistOffset + out_ * 1.6f, FistOffset + out_ * 3.6f + Vector3.down * 0.6f, FistOffset + out_ * 4.8f + Vector3.down * 2.6f);
                Limb(fore, Slot.WetBark, finger, Taper(finger.Length, 0.95f, 0.65f, 0.06f), 8, 0.3f);
            }
        }

        /// <summary>Height of the turf on its back, in body space.</summary>
        static float BackHeight(float x, float z) => 13f - x * x * 0.085f - (z + 1f) * (z + 1f) * 0.032f;

        void BuildForest()
        {
            Vector2[] places =
            {
                new Vector2(-3.8f, -12f), new Vector2(3.4f, -10f), new Vector2(-6f, -5f), new Vector2(0.6f, -5.5f), new Vector2(6.2f, -3f),
                new Vector2(-3.2f, 1.5f), new Vector2(3.8f, 3.4f), new Vector2(-6.4f, 5f), new Vector2(0.4f, 7.2f), new Vector2(6.4f, 8f)
            };
            for (int i = 0; i < places.Length; i++)
            {
                float x = places[i].x, z = places[i].y, height = rng.Range(9f, 16f);
                var foot = new Vector3(x, BackHeight(x, z) - 1f, z);
                var top = foot + new Vector3(x * 0.35f + rng.Signed(), height, -height * 0.12f + rng.Signed());
                Vector3[] trunk = Curve(foot, Vector3.Lerp(foot, top, 0.5f) + new Vector3(rng.Signed(), 0f, rng.Signed()), top);
                Limb(Body, Slot.Bark, trunk, Taper(trunk.Length, rng.Range(1.1f, 1.7f), 0.6f, 0.16f), 12, 0.35f);
                for (int b = 0; b < 8; b++)
                {
                    float t = 0.35f + b * 0.085f, turn = b * 2.4f + i;
                    Vector3 from = Vector3.Lerp(foot, top, t);
                    float reach = Mathf.Lerp(6f, 2.4f, (t - 0.35f) / 0.65f);
                    Vector3 to = from + new Vector3(Mathf.Cos(turn) * reach, rng.Range(0.6f, 2f), Mathf.Sin(turn) * reach);
                    Limb(Body, Slot.Bark, new[] { from, Vector3.Lerp(from, to, 0.5f) + Vector3.up * 0.4f, to }, new[] { 0.32f, 0.2f, 0.05f }, 6, 0.15f);
                    Leaves(Body, to, 2.5f, 5);
                    Leaves(Body, Vector3.Lerp(from, to, 0.6f), 1.8f, 3);
                    // Hanging moss.
                    if (b % 2 == 0) Body[Slot.HangingMoss].Card(to + Vector3.down * 1.9f, new Vector3(0.45f, 0f, 0.2f), Vector3.up * 1.9f);
                }
                Leaves(Body, top, 2.6f, 8);
            }
        }

        void Leaves(Part part, Vector3 centre, float size, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 offset = new Vector3(rng.Signed(), rng.Signed() * 0.45f, rng.Signed()) * size * 0.6f;
                float turn = rng.Range(0f, 6.28f), tilt = rng.Range(-0.7f, 0.7f), half = size * rng.Range(0.45f, 0.75f);
                var right = new Vector3(Mathf.Cos(turn), tilt * 0.4f, Mathf.Sin(turn)) * half;
                var up = new Vector3(-Mathf.Sin(turn) * tilt, 1f - Mathf.Abs(tilt) * 0.5f, Mathf.Cos(turn) * tilt) * half;
                part[Slot.Leaves].Card(centre + offset, right, up);
            }
        }

        void BuildSettlement()
        {
            var huts = new[] { new Vector3(-8.6f, 9.5f, -2f), new Vector3(8.8f, 8.8f, 1.5f), new Vector3(-2.6f, 16.5f, -8.5f), new Vector3(2.6f, 17.5f, 1f), new Vector3(-7.6f, 10.5f, 8f) };
            for (int i = 0; i < huts.Length; i++) Props.Hut(Body, huts[i], new Vector3(rng.Signed() * 7f, i * 71f, rng.Signed() * 9f), 1.25f, i % 2 == 0);
            Props.RopeBridge(Body, huts[0] + new Vector3(1.5f, 0.2f, 0.6f), huts[4] + new Vector3(0.5f, 0.2f, -2f), 14, false);
            Props.RopeBridge(Body, huts[2] + new Vector3(1f, 0.2f, 2f), huts[3] + new Vector3(-1f, 0.2f, -2f), 14, false);
            Props.RopeBridge(Body, huts[3] + new Vector3(2f, 0f, 0f), huts[1] + new Vector3(-1f, 0.6f, 0f), 12, true);
            // Bone charms still hanging where people left them.
            for (int i = 0; i < 18; i++)
            {
                float x = rng.Signed() * 9f, z = rng.Range(-11f, 9f), length = rng.Range(1.6f, 4f);
                var top = new Vector3(x, 10.5f - Mathf.Abs(x) * 0.35f, z);
                Body[Slot.Rope].Tube(new[] { top, top + Vector3.down * length }, new[] { 0.035f, 0.035f }, 4);
                Body[Slot.Bone].Blob(top + Vector3.down * (length + 0.2f), new Vector3(0.16f, 0.3f, 0.12f), 0.1f, i, 6, 8);
            }
        }

        public struct Pose
        {
            /// <summary>0 asleep under the marsh, 1 standing.</summary>
            public float Rise;
            public float EyeOpen, Stride, StrideAmount, Time;
            /// <summary>Per limb: 0 at rest, 1 raised, 2 fully brought down.</summary>
            public float StrikeRight, StrikeLeft;
            public float Look;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public void Apply(in Pose pose)
        {
            float rise = Smooth(pose.Rise);
            float strain = Mathf.Sin(Mathf.Clamp01(pose.Rise) * Mathf.PI);
            float breath = Mathf.Sin(pose.Time * 0.55f) * 0.35f * rise;
            float gait = pose.StrideAmount * rise;
            float bob = Mathf.Abs(Mathf.Sin(pose.Stride)) * 0.9f * gait;

            Body.Position = Body.RestPosition + new Vector3(0f, -SunkDepth * (1f - rise) + breath + bob, 0f);
            Body.Euler = new Vector3(-9f * strain + Mathf.Sin(pose.Time * 0.4f) * 0.8f * rise, 0f, Mathf.Sin(pose.Stride) * 2.4f * gait + strain * 5f);

            Head.Euler = new Vector3(Mathf.Lerp(16f, 4f, rise) - strain * 8f + Mathf.Sin(pose.Time * 0.5f) * 1.6f, Mathf.Clamp(pose.Look, -35f, 35f) * rise, -strain * 6f);
            Jaw.Euler = new Vector3(Mathf.Lerp(-6f, 7f, rise) + strain * 20f + Mathf.Max(pose.StrikeRight, pose.StrikeLeft) * 5f, 0f, 0f);
            // The lid is a knot of bark that slides up under the brow.
            Lid.Position = Lid.RestPosition + new Vector3(0f, 3.6f, -1.8f) * Smooth(pose.EyeOpen);

            for (int i = 0; i < LegCount; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                float phase = pose.Stride + ((i + i / 2) % 2) * Mathf.PI;
                float swing = Mathf.Sin(phase) * 13f * gait, lift = Mathf.Max(0f, Mathf.Cos(phase)) * 14f * gait;
                float fold = (1f - rise) * 38f;
                Legs[i].Euler = new Vector3(-swing, 0f, side * (lift + fold));
                Shins[i].Euler = new Vector3(swing * 0.5f, 0f, -side * (lift + fold) * 0.9f);
            }
            SetArm(0, pose.StrikeRight, rise, pose.Time);
            SetArm(1, pose.StrikeLeft, rise, pose.Time + 2f);
        }

        void SetArm(int i, float strike, float rise, float time)
        {
            float side = i == 0 ? 1f : -1f;
            float up = Mathf.Clamp01(strike), down = Mathf.Clamp01(strike - 1f);
            float lift = Smooth(up) - down;
            Arms[i].Euler = new Vector3(-62f * lift + 14f * down + Mathf.Sin(time * 0.45f) * 2.5f, -side * 16f * up, side * (10f * (1f - rise) + 12f * lift));
            Forearms[i].Euler = new Vector3(-30f * lift - 38f * down + Mathf.Sin(time * 0.6f) * 3f, 0f, -side * 8f * lift);
        }

        /// <summary>Where a limb lands when it is brought down, relative to the King's feet.</summary>
        public const float StrikeReach = 27f;
    }
}
