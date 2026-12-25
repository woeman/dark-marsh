using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The weeping statue: a tall grave figure in a carved veil, bent over its hands. The veil lies on the face like wet cloth
    /// and is drawn into the open mouth. Each arm has a second elbow, and the head is a pod that something inside can open.
    /// About 3.6 m. Origin at the feet.
    /// </summary>
    public sealed class MournerModel : MachineRig
    {
        public readonly Part Root, Skirt, Waist, Body, Head;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Hands = new Part[2];
        /// <summary>The length between the two elbows.</summary>
        public readonly Part[] Middles = new Part[2];
        public readonly SpriteBody Sprite;
        readonly Part neck, inside;
        readonly Part[] shards = new Part[3], halves = new Part[2], thumbs = new Part[2];
        readonly Part[,] fingers = new Part[2, 3], tips = new Part[2, 3];

        public struct Pose
        {
            /// <summary>Time only passes while nobody is looking.</summary>
            public float Time;
            /// <summary>The sprite's own clock. It is the one thing that never stops moving.</summary>
            public float SpriteTime;
            /// <summary>0 weeping into its hands, 0.3 hands lowered, 0.6 upright with the head tilted, 1 arms open and face split.</summary>
            public float Reach;
            /// <summary>1 while it throws itself at the hunter.</summary>
            public float Lunge;
            public float Broken;
            public bool Empty;
        }

        public readonly Vector3 CageMiddle = new Vector3(0f, 0.44f, 0f);
        public const float SpriteSize = 0.46f;
        public float CageRadius => 0.27f;

        /// <summary>Shoulder to first elbow, first to second elbow, second elbow to wrist.</summary>
        public const float UpperLength = 0.70f, MiddleLength = 0.64f, ForearmLength = 0.70f;
        const float WaistHeight = 1.3f, FaceSize = 1.62f;
        const float ArchWide = 0.158f, ArchBottom = -0.27f, ArchSpring = 0.1f, ArchTop = 0.43f;
        static readonly Vector3 FaceAt = new Vector3(0f, -0.03f, 0.045f);

        public MournerModel() : base(31)
        {
            Root = Add("Mourner", null, Vector3.zero);
            for (int i = 0; i < 3; i++) shards[i] = Add("Plinth shard", Root, Quarter(ShardTurn(i)) * 0.5f);
            Skirt = Add("Skirt", Root, Vector3.zero);
            Waist = Add("Waist", Skirt, new Vector3(0f, WaistHeight, 0f));
            Body = Add("Body", Waist, new Vector3(0f, 0.6f, 0f));
            neck = Add("Neck", Body, new Vector3(0f, 1.06f, -0.03f));
            Head = Add("Head", neck, new Vector3(0f, 0.15f, 0.03f));
            inside = Add("Inside", Head, FaceAt);
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                halves[i] = Add("Veil half", Head, new Vector3(s * 0.05f, 0.12f, -0.1f));
                Arms[i] = Add("Arm", Body, new Vector3(s * 0.245f, 0.9f, -0.02f));
                Middles[i] = Add("Middle arm", Arms[i], new Vector3(0f, -UpperLength, 0f));
                Forearms[i] = Add("Forearm", Middles[i], new Vector3(0f, -MiddleLength, 0f));
                Hands[i] = Add("Hand", Forearms[i], new Vector3(0f, -ForearmLength, 0f));
                for (int f = 0; f < 3; f++)
                {
                    fingers[i, f] = Add("Finger", Hands[i], new Vector3(-s * (0.036f - f * 0.034f), -0.158f + f * f * 0.006f, 0.002f));
                    tips[i, f] = Add("Fingertip", fingers[i, f], new Vector3(0f, -FingerLength(f), 0f));
                }
                thumbs[i] = Add("Thumb", Hands[i], new Vector3(-s * 0.04f, -0.05f, 0.012f));
            }
            Sprite = new SpriteBody(this, Body, CageMiddle + new Vector3(0f, -0.03f, -0.07f), SpriteSize);

            BuildPlinth();
            BuildRobe();
            BuildBody();
            BuildCage();
            BuildHead();
            for (int i = 0; i < 2; i++) { BuildHalf(i); BuildArm(i); BuildHand(i); }
            foreach (Part part in Parts) if (part.Name.StartsWith("Sprite") || part == Sprite.Root) continue; else GothicCraft.ProjectPart(part, 1.9f);
            Apply(default);
        }

        static float Side(int i) => i == 0 ? 1f : -1f;
        static float ShardTurn(int i) => i == 0 ? 62f : i == 1 ? 158f : 300f;
        static float FingerLength(int f) => f == 1 ? 0.15f : f == 0 ? 0.136f : 0.13f;
        static float Smooth(float from, float to, float x) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((x - from) / (to - from)));

        // ---------------------------------------------------------------- cloth

        /// <summary>Carved folds round a body: rounded crests with narrow, deep valleys that wander and join. 0 in a valley, 1 on a crest.</summary>
        static float Fold(float turn, float y, int count, int seed, float wander = 1f)
        {
            float x = Mathf.Sin(turn), z = Mathf.Cos(turn);
            float drift = (Noise.Value(x * 1.6f + 7f, z * 1.6f + 7f, y * 1.1f + seed) - 0.5f) * 3.2f * wander;
            float deep = 0.45f + 0.55f * Noise.Value(x * 2.3f + 3f, z * 2.3f + 3f, y * 0.7f + seed * 2.7f);
            float crest = Mathf.Pow(Mathf.Abs(Mathf.Sin(turn * count * 0.5f + drift)), 0.75f);
            return 1f - deep * (1f - crest);
        }

        /// <summary>Half widths across x and z and the middle's z, read from evenly spaced keys.</summary>
        static Vector3 Section(Vector3[] keys, float t) => Curve.At(keys, t);

        static float Ragged(float turn, int seed) => Noise.Fbm(Mathf.Sin(turn) * 2.4f + 9f, Mathf.Cos(turn) * 2.4f + 9f, seed, 3) - 0.5f;

        // ---------------------------------------------------------------- base and robe

        void BuildPlinth()
        {
            // The broken monument base it drags with it.
            for (int step = 0; step < 2; step++)
            {
                float outer = 0.7f - step * 0.08f, low = step == 0 ? -0.25f : 0.09f, high = step == 0 ? 0.09f : 0.17f;
                Root[Slot.Stone].Surface(48, 6, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, corner = Mathf.Cos(Mathf.Repeat(a + 0.3927f, 0.7854f) - 0.3927f);
                    float chipped = Mathf.Max(0f, Ragged(a, 4 + step) - 0.08f) * 0.75f;
                    float r = outer / corner - chipped, y = v < 0.55f ? Mathf.Lerp(low, high, v / 0.55f) : high + Ragged(a, 11) * 0.03f * (1f - v);
                    if (v >= 0.6f) r *= Mathf.Lerp(0.95f, 0.2f, (v - 0.6f) / 0.4f);
                    return new Vector3(Mathf.Sin(a) * r, y - chipped * 0.35f, Mathf.Cos(a) * r - 0.03f);
                }, new Vector3(0f, -0.3f, 0f));
            }
            for (int i = 0; i < 3; i++)
            {
                Shape stone = shards[i][Slot.Stone];
                stone.Place(new Vector3(0f, 0.02f, 0f), new Vector3(rng.Signed() * 14f, 40f + i * 77f, 12f + rng.Signed() * 14f)).Blob(Vector3.zero, new Vector3(0.24f, 0.12f, 0.15f), 0.55f, i * 5 + 2, 6, 8);
                stone.Place(new Vector3(0.14f, 0f, 0.1f), new Vector3(20f, i * 50f, -24f)).Box(Vector3.zero, new Vector3(0.2f, 0.1f, 0.16f), 0.7f);
            }
        }

        static readonly Vector3[] SkirtKeys = { new Vector3(0.56f, 0.55f, -0.07f), new Vector3(0.43f, 0.41f, -0.04f), new Vector3(0.345f, 0.32f, -0.02f), new Vector3(0.29f, 0.265f, -0.01f), new Vector3(0.24f, 0.22f, 0f) };
        static readonly Vector3[] WaistKeys = { new Vector3(0.345f, 0.32f, -0.015f), new Vector3(0.295f, 0.265f, 0f), new Vector3(0.25f, 0.22f, 0f), new Vector3(0.215f, 0.19f, 0f) };

        void BuildRobe()
        {
            Skirt[Slot.Stone].Surface(96, 22, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = Mathf.Lerp(0.05f, 1.5f, v);
                Vector3 r = Section(SkirtKeys, v);
                float train = Mathf.Pow(1f - v, 3f) * Mathf.Max(0f, -Mathf.Cos(a)) * 0.3f, pool = Mathf.Pow(1f - v, 6f) * 0.09f;
                float scale = 1f + pool - (1f - Fold(a, y, 19, 3)) * Mathf.Lerp(0.42f, 0.26f, v);
                return new Vector3(Mathf.Sin(a) * r.x * scale, y + Ragged(a, 6) * 0.06f * (1f - v), Mathf.Cos(a) * (r.y + train) * scale + r.z);
            }, new Vector3(0f, 0.7f, 0f));
            // A shorter robe over it, with a torn hem that keeps the bend at the hips closed.
            Waist[Slot.Stone].Surface(80, 13, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = Mathf.Lerp(-0.42f + Ragged(a, 21) * 0.34f, 0.72f, v);
                Vector3 r = Section(WaistKeys, v);
                float scale = 1.03f - (1f - Fold(a, y + 3f, 17, 8)) * Mathf.Lerp(0.3f, 0.16f, v);
                return new Vector3(Mathf.Sin(a) * r.x * scale, y, Mathf.Cos(a) * r.y * scale + r.z);
            }, Vector3.zero);
            // What is under the stone at the waist. It only shows when the statue breaks.
            Waist[Slot.Flesh].Tube(Curve.Through(7, new Vector3(0f, 0.2f, 0f), new Vector3(0f, 0.5f, -0.02f), new Vector3(0f, 0.8f, 0f)), Curve.Taper(7, 0.15f, 0.13f), 10, 0.2f, 5);
            for (int i = 0; i < 6; i++) Waist[Slot.OldBone].Blob(new Vector3(0f, 0.3f + i * 0.075f, -0.13f), new Vector3(0.045f, 0.028f, 0.04f), 0.2f, i, 5, 7);
        }

        // ---------------------------------------------------------------- chest

        // From 0.5 below the waist joint to 1.2 above it.
        const float BodyLow = -0.42f, BodyHigh = 1.18f;
        static readonly Vector3[] BodyKeys =
        {
            new Vector3(0.275f, 0.25f, 0.01f), new Vector3(0.225f, 0.2f, 0.01f), new Vector3(0.22f, 0.205f, 0.01f), new Vector3(0.245f, 0.225f, 0f),
            new Vector3(0.262f, 0.225f, -0.015f), new Vector3(0.225f, 0.185f, -0.03f), new Vector3(0.1f, 0.1f, -0.02f)
        };

        static float Front(float x, float y)
        {
            Vector3 r = Section(BodyKeys, (y - BodyLow) / (BodyHigh - BodyLow));
            return r.z + r.y * Mathf.Sqrt(Mathf.Max(0.05f, 1f - x * x / (r.x * r.x)));
        }

        float CageFront(float x, float y) => Front(x, y + CageMiddle.y);

        static bool InWound(Vector3 p, float x = -0.185f) => p.z > 0f && Mathf.Pow((p.x - x) / 0.075f, 2f) + Mathf.Pow((p.y - 0.33f) / 0.2f, 2f) + (Noise.Value(p.x * 21f + 4f, p.y * 21f + 9f) - 0.5f) * 1.1f < 1f;

        void BuildBody()
        {
            // The dress across the front, pulled tight over the ribs, with the arch cut through it.
            Body[Slot.Stone].Surface(70, 34, false, (u, v) =>
            {
                float a = Mathf.Lerp(-2.1f, 2.1f, u), y = Mathf.Lerp(BodyLow, BodyHigh, v);
                Vector3 r = Section(BodyKeys, v);
                float x = Mathf.Sin(a) * r.x, near = Mathf.Clamp01((Mathf.Abs(x) - 0.12f) / 0.08f), below = 1f - Smooth(-0.1f, 0.25f, y);
                float ribs = y > 0.2f && y < 0.85f ? Mathf.Sin((y + Mathf.Abs(x) * 0.7f) * 75f) * 0.008f * near : 0f;
                float scale = 1f - (1f - Fold(a, y + 5f, 21, 14, 0.7f)) * Mathf.Lerp(0.09f * near + 0.03f, 0.24f, below) + ribs / r.x;
                return new Vector3(x * scale, y + (1f - v) * Ragged(a, 31) * 0.3f, Mathf.Cos(a) * r.y * scale + r.z);
            }, Vector3.zero, p => !(p.z > 0f && GothicCraft.InArch(p.x, p.y - CageMiddle.y, ArchWide, ArchBottom, ArchSpring, ArchTop, 0.012f)) && !InWound(p));

            // One side of the ribs has lost its stone.
            Body[Slot.Flesh].Surface(12, 14, false, (u, v) =>
            {
                float x = Mathf.Lerp(-0.25f, -0.09f, u), y = Mathf.Lerp(0.08f, 0.58f, v);
                return new Vector3(x, y, Front(Mathf.Max(x, -0.215f), y) - 0.035f - Mathf.Max(0f, -x - 0.21f) * 1.5f + (Noise.Fbm(x * 17f + 5f, y * 17f + 5f, 3f, 3) - 0.5f) * 0.035f);
            }, new Vector3(0f, 0.3f, -1f));
            for (int k = 0; k < 5; k++)
            {
                float y = 0.17f + k * 0.082f;
                Vector3 Rib(float x, float drop) => new Vector3(x, y - drop, Front(Mathf.Max(x, -0.21f), y) - 0.02f - Mathf.Max(0f, -x - 0.2f));
                Body[Slot.OldBone].Tube(Curve.Through(7, Rib(-0.245f, -0.035f), Rib(-0.19f, 0f), Rib(-0.12f, 0.035f)), Curve.Taper(7, 0.014f, 0.01f), 7, 0.2f, k);
            }

            // The mantle: over the shoulders and down the back, hanging open either side of the arch.
            Body[Slot.Stone].Surface(84, 22, false, (u, v) =>
            {
                float open = Mathf.Lerp(0.95f, 0.72f, v) + Mathf.Sin(v * 9f) * 0.04f, a = Mathf.Lerp(open, Mathf.PI * 2f - open, u);
                float y = Mathf.Lerp(-0.85f + Ragged(a, 41) * 0.55f, 1.19f, v);
                Vector3 r = Section(BodyKeys, Mathf.Clamp01((y - BodyLow) / (BodyHigh - BodyLow)));
                float low = Mathf.Max(0f, BodyLow - y), out_ = 0.035f + 0.07f * (1f - v) + low * 0.16f, shoulder = Mathf.Exp(-Mathf.Pow((y - 0.93f) / 0.2f, 2f));
                float hump = Mathf.Max(0f, -Mathf.Cos(a)) * Mathf.Exp(-Mathf.Pow((y - 0.9f) / 0.26f, 2f)) * 0.07f;
                float scale = 1f - (1f - Fold(a, y + 9f, 23, 27)) * Mathf.Lerp(0.4f, 0.2f, v), edge = Mathf.Min(u, 1f - u) < 0.02f ? 0.035f : 0f;
                return new Vector3(Mathf.Sin(a) * (r.x + out_ + shoulder * 0.05f - edge) * scale, y, Mathf.Cos(a) * (r.y + out_ + hump - edge) * scale + r.z);
            }, new Vector3(0f, 0.3f, 0f), p => !InWound(p, -0.225f));

            // Throat: stone at the back, cords and windpipe in front.
            neck[Slot.Stone].Surface(20, 6, false, (u, v) =>
            {
                float a = Mathf.Lerp(0.7f, Mathf.PI * 2f - 0.7f, u) ;
                return new Vector3(Mathf.Sin(a) * 0.078f, Mathf.Lerp(-0.1f, 0.24f, v), Mathf.Cos(a) * 0.078f) * (1f + (Noise.Value(u * 9f, v * 5f) - 0.5f) * 0.1f);
            }, Vector3.zero);
            neck[Slot.Flesh].Tube(Curve.Through(8, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.08f, 0.01f), new Vector3(0f, 0.25f, 0.01f)), Curve.Taper(8, 0.066f, 0.06f), 10, 0.3f, 7);
            for (int k = -1; k <= 1; k++) neck[Slot.Flesh].Tube(Curve.Through(6, new Vector3(k * 0.02f, -0.1f, 0.05f), new Vector3(k * 0.036f, 0.08f, 0.064f), new Vector3(k * 0.056f, 0.24f, 0.04f)), Curve.Taper(6, 0.015f, 0.013f), 6);
        }

        void BuildCage()
        {
            Vector3 middle = CageMiddle;
            Vector3 On(float x, float y, float lift) => middle + new Vector3(x, y, CageFront(x, y) + lift);
            Body[Slot.Shroud].Surface(14, 10, false, (u, v) =>
            {
                float x = Mathf.Lerp(-1f, 1f, u) * 0.185f, top = ArchTop + 0.05f, y = Mathf.Lerp(ArchBottom - 0.04f, top, v);
                float bowl = Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(u * 2f - 1f, 4f))) * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(v * 2f - 1f, 6f)));
                return middle + new Vector3(x * (0.6f + 0.4f * bowl), y, Mathf.Lerp(CageFront(x * 0.6f, y) - 0.02f, -0.175f, bowl));
            }, middle + Vector3.back * 5f);
            GothicCraft.PointedArch(Body[Slot.Stone], middle, ArchWide * 1.16f, ArchBottom - 0.02f, ArchSpring, ArchTop + 0.055f, CageFront, 0.008f, V(0.028f, 0.024f), 28, 8);
            GothicCraft.PointedArch(Body[Slot.Gilt], middle, ArchWide, ArchBottom, ArchSpring, ArchTop, CageFront, 0.012f, V(0.012f, 0.011f), 28, 6);
            Body[Slot.Stone].Sweep(new[] { On(-0.2f, ArchBottom - 0.02f, 0.01f), On(-0.1f, ArchBottom - 0.02f, 0.025f), On(0f, ArchBottom - 0.02f, 0.03f), On(0.1f, ArchBottom - 0.02f, 0.025f), On(0.2f, ArchBottom - 0.02f, 0.01f) },
                Curve.Radii(5, V(0.026f, 0.035f), V(0.03f, 0.04f), V(0.026f, 0.035f)), Vector3.up, 8);
            // Thin bars, set wide at the middle so the sprite can be seen between them.
            foreach (float x in new[] { -0.112f, -0.062f, 0.062f, 0.112f })
            {
                float top = GothicCraft.ArchTop(x, ArchWide, ArchSpring, ArchTop) - 0.01f, bend = Mathf.Abs(x) < 0.1f ? 0.022f : 0.006f;
                Body[Slot.DarkMetal].Tube(Curve.Through(8, On(x, ArchBottom, 0f), On(x * 1.08f, -0.08f, bend), On(x * 1.05f, 0.1f, bend), On(x, top, 0f)), Curve.Taper(8, 0.0085f, 0.0075f), 6);
            }
            foreach (float y in new[] { -0.13f, 0.17f })
                Body[Slot.DarkMetal].Tube(Curve.Through(7, On(-ArchWide * 0.96f, y, 0f), On(0f, y, 0.018f), On(ArchWide * 0.96f, y, 0f)), Curve.Taper(7, 0.007f, 0.007f), 5);
        }

        // ---------------------------------------------------------------- head

        /// <summary>A direction on the head, with turn 0 at the face and 180 at the back.</summary>
        static Vector3 FaceDirection(float turn, float polar) => new Vector3(Mathf.Sin(polar) * Mathf.Sin(turn), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(turn));

        static float Dent(float x, float y, float cx, float cy, float sx, float sy) => Mathf.Exp(-(Mathf.Pow((x - cx) / sx, 2f) + Mathf.Pow((y - cy) / sy, 2f)) * 0.5f);

        /// <summary>The face as wet cloth would show it: hollow eyes, the nose, and the cloth sucked into an open mouth. In head space.</summary>
        static Vector3 VeiledFace(Vector3 direction)
        {
            Vector3 p = Face.Point(direction, 1f);
            float x = p.x, y = p.y, wide = Mathf.Abs(x), front = Smooth(0.1f, 0.6f, direction.z);
            // The jaw hangs open and drags the lower face down with it.
            float jaw = Smooth(0.062f, 0.02f, y) * front;
            p.y -= jaw * 0.026f;
            p.z -= front * (0.02f * Dent(wide, y, Face.EyeSpread, 0.111f, 0.0145f, 0.0135f) + 0.05f * Mathf.Exp(-Mathf.Pow(Mathf.Pow(x / 0.0165f, 2f) + Mathf.Pow((y - 0.034f) / 0.0225f, 2f), 1.6f)));
            p.z += front * 0.004f * Dent(wide, y, 0.03f, 0.137f, 0.02f, 0.006f);
            // Fine folds that run down from the crown, pinch at the eyes and gather at the mouth.
            float along = x * (1f + Mathf.Pow((y - 0.12f) * 5f, 2f)), calm = Dent(wide, y, 0f, 0.085f, 0.036f, 0.05f), pull = (0.0022f + 0.0024f * Mathf.Abs(y - 0.1f) / 0.1f) * (1f - calm * 0.8f);
            float crease = Mathf.Abs(Mathf.Sin(along * 170f + Noise.Value(x * 30f + 7f, y * 14f + 3f) * 4f));
            p += direction * (0.003f + pull * (crease - 0.5f));
            return FaceAt + p * FaceSize;
        }

        /// <summary>Below the chin the cloth hangs free in long folds, torn off at the throat.</summary>
        static Vector3 Veil(float across, float t)
        {
            Vector3 chin = VeiledFace(FaceDirection(across * 1.6f, 2.5f));
            float fold = Mathf.Abs(Mathf.Sin(across * 11f + Noise.Value(across * 3f + 5f, t * 2f) * 2f)), long_ = 0.25f + (Noise.Value(across * 5f + 11f, 2f) - 0.5f) * 0.17f;
            var loose = new Vector3(across * Mathf.Lerp(0.115f, 0.15f, t), chin.y - 0.01f - t * long_, Mathf.Lerp(0.105f, 0.075f, t) * Mathf.Sqrt(Mathf.Max(0f, 1f - across * across * 0.8f)) + 0.03f + fold * 0.022f);
            return Vector3.Lerp(chin, loose, Smooth(0f, 0.5f, t));
        }

        static bool InCheek(Vector3 p) => p.x > 0f && Mathf.Pow((p.x - 0.075f) / 0.034f, 2f) + Mathf.Pow((p.y - 0.055f) / 0.055f, 2f) + (Noise.Value(p.x * 45f, p.y * 45f) - 0.5f) * 0.9f < 1f;

        void BuildHead()
        {
            // The veil down the back of the head and over the shoulders.
            Head[Slot.Stone].Surface(52, 20, false, (u, v) => Hood(Mathf.Lerp(1.5f, Mathf.PI * 2f - 1.5f, u), v), new Vector3(0f, 0.1f, 0f));
            // The hollow it opens on.
            Head[Slot.Flesh].Surface(14, 10, false, (u, v) =>
            {
                float a = Mathf.Lerp(-1.75f, 1.75f, u), polar = Mathf.Lerp(0.25f, 2.75f, v);
                Vector3 d = new Vector3(Mathf.Sin(polar) * Mathf.Sin(a), Mathf.Cos(polar), -Mathf.Sin(polar) * Mathf.Cos(a));
                float vein = Noise.Fbm(d.x * 5f + 9f, d.y * 5f + 9f, d.z * 5f, 3) - 0.5f;
                return new Vector3(0f, 0.17f, 0.0f) + Vector3.Scale(d, new Vector3(0.115f, 0.2f, 0.125f)) * (1f - vein * 0.2f);
            }, new Vector3(0f, 0.17f, 3f));

            // A small old face with its mouth open, a long way in.
            Vector3 deep = new Vector3(0f, 0.08f, -0.05f), nod = new Vector3(10f, 0f, 0f);
            Face.Skin(inside[Slot.OldBone].Place(deep, nod, 0.96f), 0.35f, 0f, 24, 22, 3f, p => p.z > 0.012f && Mathf.Pow(p.x / 0.0165f, 2f) + Mathf.Pow((p.y - 0.036f) / 0.023f, 2f) > 1f && Mathf.Pow((Mathf.Abs(p.x) - 0.031f) / 0.0165f, 2f) + Mathf.Pow((p.y - 0.113f) / 0.0135f, 2f) > 1f);
            inside[Slot.Pupil].Place(deep, nod, 0.96f).Blob(new Vector3(0f, 0.09f, 0.02f), new Vector3(0.058f, 0.085f, 0.055f), 0f, 0, 7, 9);
            // Wet skin is gathered round it in creases, like a second veil.
            inside[Slot.Flesh].Surface(54, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, x = Mathf.Sin(a), y = Mathf.Cos(a), drift = Noise.Value(x * 2f + 5f, y * 2f + 5f, 3f);
                float crease = Mathf.Abs(Mathf.Sin(a * 6.5f + drift * 5f + v * 0.8f)), pull = 1f + (drift - 0.5f) * 0.3f * (1f - v);
                float rim = Mathf.Sin(v * Mathf.PI) * 0.022f;
                return new Vector3(x * Mathf.Lerp(0.048f, 0.125f, v) * pull, 0.182f + y * Mathf.Lerp(0.078f, 0.2f, v) * pull, Mathf.Lerp(0.0f, 0.02f, v) + rim + crease * 0.022f * (0.35f + v));
            }, new Vector3(0f, 0.18f, -3f));
            // Its fingers, hooked over the edges of the split. They are set for the open pose.
            for (int i = 0; i < 2; i++)
                for (int k = 0; k < 4; k++)
                {
                    float s = Side(i), y = 0.09f + k * 0.05f + (i == 0 ? 0.017f : 0f);
                    Vector3 In(float x, float up, float z) => new Vector3(s * x, y + up, z);
                    inside[Slot.OldBone].Tube(Curve.Through(10, In(0.085f, -0.05f, -0.03f), In(0.11f, -0.015f, 0.055f), In(0.143f, 0.004f, 0.108f), In(0.182f, 0.004f, 0.1f), In(0.207f, -0.004f, 0.062f)), new[] { 0.009f, 0.0085f, 0.0085f, 0.0095f, 0.0085f, 0.0075f, 0.009f, 0.007f, 0.006f, 0.003f }, 6);
                }
        }

        /// <summary>The outer veil. Turn 0 is the face, v runs from the crown to the hem on the shoulders. In head space.</summary>
        static Vector3 Hood(float turn, float v)
        {
            float x = Mathf.Sin(turn), z = Mathf.Cos(turn), back = Mathf.Max(0f, -z), rx, y, rz;
            if (v < 0.42f)
            {
                float a = v / 0.42f * Mathf.PI * 0.5f;
                rx = 0.158f * Mathf.Pow(Mathf.Sin(a), 0.85f); rz = 0.205f * Mathf.Pow(Mathf.Sin(a), 0.85f); y = 0.17f + 0.255f * Mathf.Cos(a);
            }
            else
            {
                float t = (v - 0.42f) / 0.58f;
                rx = Mathf.Lerp(0.158f, 0.29f, t * t); rz = Mathf.Lerp(0.205f, 0.225f + 0.085f * back, t * t); y = 0.17f - t * (0.46f + 0.3f * back) + Ragged(turn, 51) * 0.1f * t;
            }
            float fold = (1f - Fold(turn, y * 1.6f + 13f, 21, 33, 0.8f)) * Mathf.Lerp(0.02f, 0.26f, Smooth(0.1f, 1f, v));
            return new Vector3(x * rx * (1f - fold), y, z * rz * (1f - fold) + 0.02f - 0.02f * v);
        }

        /// <summary>Half of the face and half of the hood over it. The two halves meet down the middle until something parts them.</summary>
        void BuildHalf(int i)
        {
            float s = Side(i);
            Part half = halves[i];
            Vector3 origin = half.RestPosition;
            // The seam wanders like a crack, the same way on both halves.
            float Seam(float y) => (Noise.Value(y * 26f + 3f, 8f) - 0.5f) * 0.016f;
            half[Slot.OldBone].Surface(24, 44, false, (u, v) =>
            {
                Vector3 p = v < 0.76f ? VeiledFace(FaceDirection(s * Mathf.Pow(u, 1.25f) * 1.6f, Mathf.Lerp(0.12f, 2.5f, v / 0.76f))) : Veil(s * Mathf.Pow(u, 1.25f), (v - 0.76f) / 0.24f);
                p.x += Seam(p.y) * Mathf.Pow(1f - u, 4f);
                return p - origin;
            }, new Vector3(0f, 0.16f, 0f) - origin, p => s < 0f || !InCheek(p + origin));
            half[Slot.Stone].Surface(14, 18, false, (u, v) =>
            {
                float peak = 0.94f * Smooth(0.05f, 0.42f, v), a = Mathf.Lerp(peak * Mathf.Lerp(1f, 0.82f, v), 1.62f, u);
                Vector3 p = Hood(s * a, v);
                // The front edge is rolled, and pulled forward so that it shades the eyes.
                p.z += (1f - u) * (1f - u) * 0.045f * Smooth(0.15f, 0.4f, v) * (1f - v * 0.6f);
                if (u < 0.05f) p += new Vector3(s * 0.006f, 0f, -0.028f);
                return p - origin;
            }, new Vector3(0f, 0.1f, 0f) - origin);
            if (i == 0)
            {
                // The cheek has broken out. There are teeth behind it.
                half[Slot.Flesh].Blob(new Vector3(0.05f, 0.06f, 0.075f) - origin, new Vector3(0.042f, 0.07f, 0.075f), 0.2f, 4, 8, 10);
                for (int row = 0; row < 2; row++)
                    for (int k = 0; k < 5; k++)
                        half[Slot.OldBone].Blob(new Vector3(0.087f - k * 0.0055f, 0.05f + row * 0.024f, 0.055f + k * 0.0165f) - origin, new Vector3(0.0075f, 0.0125f, 0.0082f), 0.1f, k, 5, 6);
            }
        }

        // ---------------------------------------------------------------- arms

        void BuildArm(int i)
        {
            float s = Side(i);
            // Upper arm: a heavy sleeve, open at the elbow.
            Arms[i][Slot.Stone].Surface(40, 14, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, t = Mathf.Lerp(-0.12f, 1.06f, v), hang = Mathf.Max(0f, -Mathf.Cos(a)) * Smooth(0.45f, 1f, v);
                float r = Mathf.Lerp(0.08f, 0.108f, v) + 0.016f * Mathf.Sin(v * 3.1f), scale = 1f - (1f - Fold(a + t * 1.6f * s, t * 1.5f, 11, 60 + i)) * 0.36f;
                if (v <= 0f) scale *= 0.2f;
                return new Vector3(Mathf.Sin(a) * r * scale, -t * UpperLength + Ragged(a, 71 + i) * 0.06f * v, Mathf.Cos(a) * (r + hang * 0.08f) * scale);
            }, new Vector3(0f, -0.35f, 0f));

            // Between the elbows: thin stone, with the sleeve's long end hanging from it.
            Bone(Middles[i][Slot.OldBone], MiddleLength, 0.056f, 0.045f, 5 + i);
            Middles[i][Slot.Stone].Surface(34, 12, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, t = Mathf.Lerp(-0.06f, 0.74f, v), under = Mathf.Pow(Mathf.Max(0f, -Mathf.Cos(a)), 1.5f);
                float r = Mathf.Lerp(0.078f, 0.086f, v), scale = 1f - (1f - Fold(a, t * 2f, 11, 80 + i)) * 0.32f;
                return new Vector3(Mathf.Sin(a) * r * scale * (1f - under * 0.4f * v), -t * MiddleLength + Ragged(a, 91 + i) * 0.09f * v, Mathf.Cos(a) * (r + under * Mathf.Lerp(0.03f, 0.2f, v)) * scale);
            }, new Vector3(0f, -0.3f, 0f));

            Bone(Forearms[i][Slot.OldBone], ForearmLength, 0.05f, 0.032f, 15 + i);
            // The elbow that should not be there: split stone over a wet joint.
            Forearms[i][Slot.Flesh].Blob(Vector3.zero, new Vector3(0.05f, 0.062f, 0.05f), 0.25f, 3 + i, 8, 10);
            Forearms[i][Slot.OldBone].Blob(new Vector3(0f, 0.012f, -0.032f), new Vector3(0.03f, 0.038f, 0.032f), 0.15f, i, 7, 9);
            for (int k = -1; k <= 1; k += 2) Forearms[i][Slot.Flesh].Tube(Curve.Through(6, new Vector3(k * 0.02f, 0.035f, 0.02f), new Vector3(k * 0.044f, -0.005f, 0.022f), new Vector3(k * 0.034f, -0.1f, 0.018f)), Curve.Taper(6, 0.012f, 0.01f), 6);
        }

        /// <summary>A gaunt stone limb with two long bones showing under the surface, broken open at both ends.</summary>
        static void Bone(Shape shape, float length, float thick, float thin, int seed)
        {
            shape.Surface(16, 13, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, t = Mathf.Lerp(0.03f, 1.02f, v);
                float muscle = 1f + 0.2f * Mathf.Exp(-Mathf.Pow((v - 0.28f) / 0.18f, 2f)) + 0.18f * Mathf.Exp(-Mathf.Pow((v - 1f) / 0.06f, 2f));
                float groove = 1f - 0.2f * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 6f) - 0.07f * Noise.Value(Mathf.Sin(a) * 3f + 4f, v * 7f, seed);
                float r = Mathf.Lerp(thick, thin, v) * muscle * groove, jag = (Noise.Value(Mathf.Sin(a) * 3f + 9f, Mathf.Cos(a) * 3f + 9f, seed) - 0.3f) * 0.12f * Mathf.Pow(1f - v, 4f);
                return new Vector3(Mathf.Sin(a) * r * 1.12f, -(t + jag) * length, Mathf.Cos(a) * r * 0.92f);
            }, new Vector3(0f, -length * 0.5f, 0f));
        }

        /// <summary>The palm faces +Z and the fingers run down -Y.</summary>
        void BuildHand(int i)
        {
            float s = Side(i);
            Part hand = Hands[i];
            hand[Slot.OldBone].Sweep(Curve.Through(8, new Vector3(0f, 0.02f, 0f), new Vector3(0f, -0.05f, 0f), new Vector3(0f, -0.12f, 0.002f), new Vector3(s * 0.004f, -0.175f, 0.004f)),
                Curve.Radii(8, V(0.031f, 0.028f), V(0.043f, 0.026f), V(0.06f, 0.025f), V(0.058f, 0.019f)), Vector3.right, 12);
            // Tendons over the back of the hand.
            for (int k = 0; k < 4; k++)
            {
                float x = -s * (0.036f - k * 0.025f);
                hand[Slot.OldBone].Tube(Curve.Through(5, new Vector3(x * 0.35f, -0.02f, -0.025f), new Vector3(x * 0.8f, -0.09f, -0.024f), new Vector3(x, -0.165f, -0.016f)), Curve.Taper(5, 0.004f, 0.006f), 5);
            }
            for (int f = 0; f < 3; f++)
                for (int k = 0; k < (f == 2 ? 2 : 1); k++)
                {
                    // The ring and little fingers move together.
                    float x = k * s * 0.026f, less = 1f - k * 0.16f, long_ = FingerLength(f) * less, r = 0.0165f * less;
                    Finger(fingers[i, f], new Vector3(x, 0.018f + k * 0.012f, 0f), new Vector3(x * 1.12f, -long_, 0f), r);
                    bool bare = f == (i == 0 ? 1 : 2) && k == 0;
                    Vector3 knuckle = new Vector3(x * 1.12f, FingerLength(f) - long_, 0f), next = knuckle + new Vector3(0f, -long_ * 0.62f, long_ * 0.13f), end = next + new Vector3(0f, -long_ * 0.62f, long_ * 0.26f);
                    if (bare)
                    {
                        // One fingertip is worn down to the bone.
                        tips[i, f][Slot.OldBone].Tube(new[] { knuckle, Vector3.Lerp(knuckle, next, 0.25f), Vector3.Lerp(knuckle, next, 0.8f), next, Vector3.Lerp(next, end, 0.25f), Vector3.Lerp(next, end, 0.75f), end }, new[] { 0.0115f, 0.007f, 0.007f, 0.01f, 0.006f, 0.005f, 0.002f }, 7, 0f, 0, true);
                        tips[i, f][Slot.Flesh].Blob(knuckle, Vector3.one * 0.013f, 0.2f, 2, 5, 7);
                    }
                    else { Finger(tips[i, f], knuckle, next, r * 0.92f); Finger(tips[i, f], next, end, r * 0.84f, true); }
                }
            Vector3 joint = new Vector3(-s * 0.045f, -0.075f, 0.03f);
            Finger(thumbs[i], Vector3.zero, joint, 0.021f);
            Finger(thumbs[i], joint, joint + new Vector3(-s * 0.018f, -0.085f, 0.022f), 0.0165f, true);
        }

        /// <summary>One length of a finger. The joints are only a little thicker, as on a carved hand.</summary>
        static void Finger(Part part, Vector3 from, Vector3 to, float r, bool nail = false)
        {
            Vector3 past = (to - from).normalized * r * 0.35f;
            part[Slot.OldBone].Tube(new[] { from - past, from, Vector3.Lerp(from, to, 0.3f), Vector3.Lerp(from, to, 0.7f), to, to + past }, nail
                ? new[] { r * 0.7f, r, r * 0.95f, r * 0.74f, r * 0.34f, r * 0.08f } : new[] { r * 0.7f, r, r * 0.9f, r * 0.87f, r * 0.95f, r * 0.66f }, 7, 0f, 0, true);
        }

        // ---------------------------------------------------------------- poses

        /// <summary>One composition. Arms are given for the +x side in body space and mirrored; Skew moves the other arm.</summary>
        struct Stage
        {
            public float At;
            public Vector3 Waist, Body, Neck, Head, Elbow, Wrist, Bend, Reach, Palm, Skew;
            /// <summary>Finger curl at the knuckle and beyond, and how far they fan out, in degrees.</summary>
            public Vector3 Fingers;

            public static Stage Blend(in Stage a, in Stage b, float t) => new Stage
            {
                Waist = Vector3.Lerp(a.Waist, b.Waist, t), Body = Vector3.Lerp(a.Body, b.Body, t), Neck = Vector3.Lerp(a.Neck, b.Neck, t),
                Head = Vector3.Lerp(a.Head, b.Head, t), Elbow = Vector3.Lerp(a.Elbow, b.Elbow, t), Wrist = Vector3.Lerp(a.Wrist, b.Wrist, t), Bend = Vector3.Lerp(a.Bend, b.Bend, t),
                Reach = Vector3.Lerp(a.Reach, b.Reach, t), Palm = Vector3.Lerp(a.Palm, b.Palm, t), Skew = Vector3.Lerp(a.Skew, b.Skew, t), Fingers = Vector3.Lerp(a.Fingers, b.Fingers, t)
            };
        }

        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Stage[] Stages =
        {
            // Weeping. The wrists are set from the head, so that the hands stay on the face.
            new Stage { At = 0f, Waist = P(5f, 0f, 0f), Body = P(13f, 0f, 2f), Neck = P(22f, 0f, 0f), Head = P(20f, 0f, -4f), Elbow = P(0.12f, -1f, 0.22f), Bend = P(-0.9f, -0.35f, 0.75f),
                Reach = P(-0.12f, 1f, 0.25f), Palm = P(-0.1f, 0.25f, -1f), Fingers = P(12f, 10f, 3f) },
            // The hands have come away, and it looks into them.
            new Stage { At = 0.3f, Waist = P(4f, 0f, 0f), Body = P(11f, 0f, -2f), Neck = P(20f, 0f, 0f), Head = P(18f, 0f, 7f), Elbow = P(0.22f, -1f, 0.1f), Wrist = P(0.2f, 0.62f, 0.56f), Bend = P(0.6f, -1f, 0.2f),
                Reach = P(-0.12f, 0.75f, 0.5f), Palm = P(-0.35f, 0.5f, -0.75f), Skew = P(0f, 0.08f, -0.04f), Fingers = P(20f, 26f, 9f) },
            // Upright, the head laid over, the arms let down to their full length.
            new Stage { At = 0.6f, Waist = P(-2f, 0f, 2f), Body = P(1f, 0f, -5f), Neck = P(4f, 0f, 17f), Head = P(9f, 5f, 25f), Elbow = P(0.2f, -1f, 0f), Wrist = P(0.5f, -1.04f, 0.14f), Bend = P(0.4f, 0f, -1f),
                Reach = P(0.02f, -1f, 0.1f), Palm = P(-0.6f, 0.1f, 0.6f), Skew = P(0.02f, 0.02f, 0.1f), Fingers = P(8f, 12f, 6f) },
            // Leaning over the viewer with both arms open.
            new Stage { At = 1f, Waist = P(13f, 0f, 0f), Body = P(17f, 0f, 3f), Neck = P(6f, 0f, -3f), Head = P(4f, 0f, -8f), Elbow = P(0.8f, 0.5f, 0.2f), Wrist = P(0.8f, 1.02f, 1.02f), Bend = P(0.8f, 1f, -0.1f),
                Reach = P(-0.2f, -0.1f, 1f), Palm = P(-0.45f, -0.9f, -0.1f), Skew = P(0.08f, 0.24f, -0.1f), Fingers = P(6f, 24f, 15f) }
        };

        static Stage At(float reach)
        {
            int k = reach < 0.3f ? 0 : reach < 0.6f ? 1 : 2;
            return Stage.Blend(Stages[k], Stages[k + 1], Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((reach - Stages[k].At) / (Stages[k + 1].At - Stages[k].At))));
        }

        /// <summary>Points a limb's -Y along a direction with its +Z as near as it can to another, and returns its frame in body space.</summary>
        static Frame Aim(Part part, Frame parent, Vector3 along, Vector3 face)
        {
            Frame made = Frame.Matching(parent.Point(part.RestPosition), Vector3.down, Vector3.forward, along, face);
            part.Euler = parent.Local(made).Euler;
            return made;
        }

        /// <summary>Turns steadily from one frame to another about a single axis, so that nothing flips on the way.</summary>
        static Frame Swing(Frame from, Frame to, float t)
        {
            if (t <= 0f) return from;
            if (t >= 1f) return to;
            Vector3 twice = Vector3.Cross(from.X, to.X) + Vector3.Cross(from.Y, to.Y) + Vector3.Cross(from.Z, to.Z);
            float turn = Mathf.Atan2(twice.magnitude, Vector3.Dot(from.X, to.X) + Vector3.Dot(from.Y, to.Y) + Vector3.Dot(from.Z, to.Z) - 1f) * t;
            Vector3 axis = twice.normalized;
            Vector3 Turned(Vector3 v) => v * Mathf.Cos(turn) + Vector3.Cross(axis, v) * Mathf.Sin(turn) + axis * (Vector3.Dot(axis, v) * (1f - Mathf.Cos(turn)));
            return new Frame(Turned(from.X), Turned(from.Y), Turned(from.Z), from.Origin);
        }

        public void Apply(in Pose pose)
        {
            Sprite.Root.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.SpriteTime, Fury = pose.Reach });
            // The arch is narrow, so it paces less than it does in the big cages.
            Sprite.Root.Position.x *= 0.5f;

            float lunge = Mathf.SmoothStep(0f, 1f, pose.Lunge), reach = Mathf.Lerp(Mathf.Clamp01(pose.Reach), 1f, lunge), t = pose.Time;
            float drop = Smooth(0.12f, 0.75f, pose.Broken), fold = Smooth(0.3f, 1f, pose.Broken), crack = Smooth(0f, 0.3f, pose.Broken), slack = Smooth(0.2f, 0.9f, pose.Broken);
            Stage now = At(reach);
            // However far it leant, it falls the same way.
            Stage upright = Stages[2];
            now.Waist = Vector3.Lerp(now.Waist, upright.Waist, fold);
            now.Body = Vector3.Lerp(now.Body, upright.Body, fold);
            now.Neck = Vector3.Lerp(now.Neck, upright.Neck, fold);
            now.Head = Vector3.Lerp(now.Head, upright.Head, fold);
            // Small changes between one look and the next. Slow waves out of step.
            float a = Mathf.Sin(t * 0.61f), b = Mathf.Sin(t * 0.37f + 1.3f), c = Mathf.Sin(t * 0.83f + 2.1f), loose = Smooth(0f, 0.5f, reach);

            Skirt.Position = new Vector3(0f, -0.92f * drop, -0.1f * drop);
            Skirt.Euler = new Vector3(crack * 3f - 9f * drop, 0f, crack * 4f - drop * 2f);
            Waist.Euler = now.Waist + new Vector3(lunge * 12f + fold * 41f, 0f, 0f);
            Body.Euler = now.Body + new Vector3(lunge * 8f + fold * 44f, b * 4f * loose, a * 1.5f * loose + crack * 5f);
            neck.Euler = now.Neck + new Vector3(fold * 24f - lunge * 12f, 0f, a * 5f * loose);
            Head.Euler = now.Head + new Vector3(b * 3f * loose + fold * 18f - lunge * 8f, c * 7f * loose, b * 5f * loose - fold * 14f);
            Head.Position = Head.RestPosition + new Vector3(0f, 0.05f * Smooth(0.35f, 0.6f, reach), 0f);

            float open = Mathf.Max(Smooth(0.7f, 0.86f, reach) * (0.78f + 0.22f * lunge), fold * 0.4f);
            inside.Position = inside.RestPosition + new Vector3(0f, 0f, 0.035f * open);
            inside.Euler = new Vector3(0f, 0f, c * 6f);
            inside.Hidden = open < 0.3f;
            for (int i = 0; i < 3; i++)
            {
                Vector3 out_ = Quarter(ShardTurn(i));
                shards[i].Position = shards[i].RestPosition + out_ * (0.34f * crack) + Vector3.up * (Mathf.Sin(crack * Mathf.PI) * 0.12f);
                shards[i].Euler = new Vector3(out_.z, 0f, -out_.x) * (34f * crack);
            }

            Frame body = Frame.Identity, neckAt = Frame.At(neck.Position, neck.Euler), head = neckAt.Then(Frame.At(Head.Position, Head.Euler));
            float onFace = 1f - Smooth(0f, 0.3f, reach);
            for (int i = 0; i < 2; i++)
            {
                float s = Side(i);
                Vector3 M(Vector3 v) => new Vector3(v.x * s, v.y, v.z);
                halves[i].Position = halves[i].RestPosition + new Vector3(s * 0.055f * open, 0f, 0f);
                halves[i].Euler = new Vector3(-open * 4f, s * 33f * open, -s * 10f * open);

                Vector3 wristAt = M(now.Wrist) + (i == 1 ? M(now.Skew) : Vector3.zero) + new Vector3(a * 0.02f, c * 0.03f, b * 0.03f) * loose;
                if (onFace > 0f) wristAt = Vector3.Lerp(M(Stages[1].Wrist) + (i == 1 ? M(Stages[1].Skew) : Vector3.zero), head.Point(new Vector3(s * 0.085f, -0.1f, 0.24f)), onFace);
                wristAt = Vector3.Lerp(wristAt, new Vector3(s * 0.2f, 0.5f + s * 0.06f, 1.3f), lunge * 0.9f);
                wristAt = Vector3.Lerp(wristAt, new Vector3(s * 0.42f, 0.72f + s * 0.1f, 0.88f), slack);
                Vector3 elbow = Vector3.Lerp(M(now.Elbow), new Vector3(s * 0.5f, -0.1f, 0.9f), slack).normalized, bend = M(now.Bend) + (i == 0 ? new Vector3(0f, 0f, 0.22f * onFace) : Vector3.zero);
                bend = Vector3.Lerp(bend, new Vector3(s, 0.2f, -0.2f), slack);
                Vector3 hang = Vector3.Lerp(Vector3.up, Vector3.forward, Smooth(0.35f, 0.6f, reach) * (1f - Smooth(0.6f, 0.9f, reach)));

                Frame arm = Aim(Arms[i], body, elbow, hang + new Vector3(0f, 0f, 0.3f));
                Vector3 e1 = arm.Point(Middles[i].RestPosition), gap = wristAt - e1;
                float far = Mathf.Clamp(gap.magnitude, 0.12f, (MiddleLength + ForearmLength) * 0.997f);
                Vector3 to = gap.normalized, side = (bend - to * Vector3.Dot(bend, to)).normalized;
                float along = (far * far + MiddleLength * MiddleLength - ForearmLength * ForearmLength) / (2f * far);
                Vector3 e2 = e1 + to * along + side * Mathf.Sqrt(Mathf.Max(0f, MiddleLength * MiddleLength - along * along));
                Frame middle = Aim(Middles[i], arm, e2 - e1, hang);
                Frame forearm = Aim(Forearms[i], middle, e1 + to * far - e2, -side);
                Vector3 fingersTo = Vector3.Lerp(M(now.Reach), new Vector3(-s * 0.5f, 0.1f, 1f), lunge), palm = Vector3.Lerp(M(now.Palm), new Vector3(-s, -0.1f, -0.2f), lunge);
                if (onFace > 0f) { fingersTo = Vector3.Lerp(fingersTo, head.Direction(new Vector3(-s * 0.16f, 1f, -0.12f)), onFace); palm = Vector3.Lerp(palm, head.Direction(new Vector3(-s * 0.35f, 0f, -1f)), onFace); }
                Vector3 wrist = forearm.Point(Hands[i].RestPosition);
                Frame held = Frame.Matching(wrist, Vector3.down, Vector3.forward, fingersTo, palm), limp = Frame.Matching(wrist, Vector3.down, Vector3.forward, new Vector3(-s * 0.15f, 1f, 0.12f), new Vector3(0f, -0.1f, 1f));
                Hands[i].Euler = forearm.Local(Swing(held, limp, slack)).Euler;

                for (int f = 0; f < 3; f++)
                {
                    float stir = Mathf.Sin(t * (0.9f + f * 0.23f) + f * 1.9f + i * 2.4f) * 9f * loose;
                    fingers[i, f].Euler = new Vector3(-(now.Fingers.x + stir + lunge * 34f + slack * 20f + f * 4f * loose), 0f, -s * (1f - f) * now.Fingers.z);
                    tips[i, f].Euler = new Vector3(-(now.Fingers.y + stir * 0.7f + lunge * 30f + slack * 24f), 0f, 0f);
                }
                thumbs[i].Euler = new Vector3(-lunge * 30f, 0f, -s * (now.Fingers.z * 1.6f - 6f));
            }
        }
    }
}
