using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The giant crocodile, 7.4 m from snout to tail and very old: ridged, scarred, hung with weed, and still carrying the
    /// spears of hunters who tried before.
    /// </summary>
    public sealed class CrocodileModel : Rig
    {
        public struct Pose
        {
            public float Stride, Time;
            /// <summary>0 to 1: how hard it swims, how tightly it is coiled, how much it thrashes aground, how open its jaws are.</summary>
            public float Effort, Coil, Thrash, Jaw;
            /// <summary>Degrees nose down, and rolled over.</summary>
            public float Pitch, Roll;
            public float Flinch, Dead;
        }

        const int TailCount = 5;
        const float TailPiece = 0.52f, SkullLength = 1.86f;

        public readonly Part Root, Body, Head, Jaw;
        public readonly Part[] Tail = new Part[TailCount], Thighs = new Part[4], Shins = new Part[4];
        readonly Rng rng = new Rng(41);

        public CrocodileModel()
        {
            Root = Add("Crocodile", null, Vector3.zero);
            Body = Add("Body", Root, Vector3.zero);
            BuildBody();
            Head = Add("Head", Body, new Vector3(0f, 0.06f, 1.62f));
            Jaw = Add("Jaw", Head, new Vector3(0f, -0.1f, 0.02f));
            BuildHead();
            BuildJaw();
            BuildTail();
            for (int i = 0; i < 4; i++) BuildLeg(i);
            BuildOldWounds();
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        /// <summary>Half the width and height of the trunk and tail along its length.</summary>
        static Vector2 Girth(float z)
        {
            if (z > -1.4f) return Vector2.Lerp(V(0.66f, 0.44f), V(0.42f, 0.32f), Mathf.Pow(Mathf.Clamp01(Mathf.Abs(z) / 1.75f), 2.2f));
            float t = Mathf.Clamp01((-1.4f - z) / 2.6f);
            return V(Mathf.Lerp(0.5f, 0.035f, Mathf.Pow(t, 0.8f)), Mathf.Lerp(0.357f, 0.075f, t));
        }

        /// <summary>A length of trunk: flat-backed, wide-bellied, with a pale underside.</summary>
        void Trunk(Part part, float from, float to, float origin, int rows)
        {
            Vector3 At(float turn, float z)
            {
                Vector2 girth = Girth(z);
                float cos = Mathf.Cos(turn), sin = Mathf.Sin(turn);
                return new Vector3(Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), 0.8f) * girth.x, Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), sin > 0f ? 0.75f : 0.9f) * girth.y, z - origin);
            }
            var middle = new Vector3(0f, 0f, (from + to) * 0.5f - origin);
            // Back and flanks, then the belly, meeting low on the side.
            part[Slot.Hide].Surface(26, rows, false, (u, v) => At(Mathf.Lerp(-0.42f, Mathf.PI + 0.42f, u), Mathf.Lerp(from, to, v)), middle, null, 2.2f, (to - from) * 1.1f);
            part[Slot.Belly].Surface(14, rows, false, (u, v) => At(Mathf.Lerp(Mathf.PI + 0.42f, Mathf.PI * 2f - 0.42f, u), Mathf.Lerp(from, to, v)), middle, null, 1.2f, (to - from) * 1.1f);
        }

        /// <summary>One bony plate: a low keel that leans back.</summary>
        void Scute(Part part, Vector3 at, float size, float tall)
        {
            Shape shape = part[Slot.Hide];
            shape.NextGroup();
            Vector2 uv = V(rng.Next(), rng.Next());
            int a = shape.Vertex(at + new Vector3(-size * 0.5f, -0.02f, 0f), uv), b = shape.Vertex(at + new Vector3(size * 0.5f, -0.02f, 0f), uv + V(0.1f, 0f));
            int front = shape.Vertex(at + new Vector3(0f, -0.02f, size * 0.85f), uv + V(0.05f, 0.1f)), back = shape.Vertex(at + new Vector3(0f, -0.01f, -size * 0.6f), uv + V(0.05f, 0f));
            int top = shape.Vertex(at + new Vector3(0f, tall, -size * 0.35f), uv + V(0.05f, 0.05f));
            shape.Triangle(a, front, top);
            shape.Triangle(front, b, top);
            shape.Triangle(b, back, top);
            shape.Triangle(back, a, top);
        }

        void Ridges(Part part, float from, float to, float origin)
        {
            for (float z = from; z > to; z -= 0.17f)
            {
                Vector2 girth = Girth(z);
                for (int k = 0; k < 6; k++)
                {
                    float across = (k - 2.5f) / 2.5f * 0.72f, lift = Mathf.Pow(1f - across * across, 0.375f);
                    float tall = (k == 1 || k == 4 ? 0.1f : 0.06f) * rng.Range(0.75f, 1.2f);
                    Scute(part, new Vector3(across * girth.x, girth.y * lift, z - origin + rng.Signed() * 0.015f), Mathf.Min(0.17f, girth.x * 0.42f), tall);
                }
            }
        }

        void BuildBody()
        {
            Trunk(Body, 1.78f, -1.55f, 0f, 24);
            Ridges(Body, 1.35f, -1.5f, 0f);
            // The gullet closes the front of the trunk, with loose skin under the hinge.
            Body[Slot.Flesh].Blob(new Vector3(0f, 0.02f, 1.66f), new Vector3(0.41f, 0.31f, 0.24f), 0.08f, 2, 12, 18);
            Body[Slot.Belly].Blob(new Vector3(0f, -0.15f, 1.52f), new Vector3(0.36f, 0.18f, 0.42f), 0.1f, 4, 12, 18);
            // Weed it has collected lying still.
            for (int i = 0; i < 9; i++)
            {
                float z = rng.Range(-1.3f, 1f), side = i % 2 == 0 ? 1f : -1f;
                Vector2 girth = Girth(z);
                Body[Slot.Rot].Card(new Vector3(side * girth.x * 0.93f, -0.02f, z), new Vector3(0f, 0f, rng.Range(0.12f, 0.24f)), new Vector3(side * 0.06f, 0.3f, 0f));
            }
        }

        /// <summary>Half the width of the skull: broad at the hinge, narrowing, with a notch behind a bulging nose.</summary>
        static float SkullWide(float t) => Mathf.Lerp(0.42f, 0.2f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.25f))) + 0.045f * Mathf.Exp(-Mathf.Pow((t - 0.93f) / 0.07f, 2f)) + 0.022f * Mathf.Sin(t * 16f) * Mathf.Clamp01(t * 3f);

        static float SkullHigh(float t) => Mathf.Lerp(0.3f, 0.115f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.5f))) + 0.05f * Mathf.Exp(-Mathf.Pow((t - 0.93f) / 0.06f, 2f));

        static float End(float t) => Mathf.Sqrt(Mathf.Clamp01((1f - t) / 0.09f));

        /// <summary>The wavy line where the jaws meet. The long smile is what a crocodile is.</summary>
        static float Lip(float t) => -0.035f + 0.032f * Mathf.Sin(t * 13f + 0.6f) * (1f - t * 0.4f) + 0.07f * Mathf.Pow(1f - t, 3f);

        void BuildHead()
        {
            Vector3 Top(float u, float t)
            {
                float turn = u * Mathf.PI, end = End(t);
                return new Vector3(Mathf.Cos(turn) * SkullWide(t) * end, Lip(t) + Mathf.Pow(Mathf.Sin(turn), 0.62f) * (SkullHigh(t) - Lip(t)) * Mathf.Lerp(0.35f, 1f, end) + (Noise.Fbm(u * 9f, t * 14f, 4f, 3) - 0.5f) * 0.03f * Mathf.Sin(turn), t * SkullLength - 0.12f * (1f - t));
            }
            Head[Slot.Hide].Surface(28, 40, false, Top, new Vector3(0f, 0f, 0.8f), null, 1.6f, 2.6f);
            // The roof of the mouth.
            Head[Slot.Flesh].Surface(10, 30, false, (u, t) => new Vector3((u * 2f - 1f) * SkullWide(t) * End(t) * 0.985f, Lip(t) + 0.045f * Mathf.Sin(u * Mathf.PI), t * SkullLength), new Vector3(0f, 0.5f, 0.8f), null, 1f, 2.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Eyes on raised knobs at the very top, so everything else can stay under.
                var eye = new Vector3(s * 0.185f, 0.315f, 0.3f);
                Head[Slot.Hide].Blob(eye + new Vector3(0f, -0.045f, -0.03f), new Vector3(0.115f, 0.115f, 0.19f), 0.12f, 3 + s, 10, 14);
                Head[Slot.Hide].Blob(eye + new Vector3(s * 0.005f, 0.055f, -0.005f), new Vector3(0.095f, 0.04f, 0.13f), 0.15f, 8 + s, 8, 12);
                Head[Slot.Eye].Blob(eye + new Vector3(s * 0.062f, 0.005f, 0.045f), new Vector3(0.05f, 0.05f, 0.056f), 0f, 0, 10, 14);
                Head[Slot.Pupil].Blob(eye + new Vector3(s * 0.108f, 0.005f, 0.066f), new Vector3(0.01f, 0.043f, 0.011f), 0f, 0, 8, 8);
                Head[Slot.Hide].Blob(new Vector3(s * 0.075f, SkullHigh(0.93f) + 0.005f, SkullLength * 0.925f), new Vector3(0.05f, 0.035f, 0.07f), 0.1f, 5, 8, 10);
                Head[Slot.Pupil].Blob(new Vector3(s * 0.08f, SkullHigh(0.93f) + 0.034f, SkullLength * 0.935f), new Vector3(0.016f, 0.01f, 0.034f), 0f, 0, 6, 8);
                // Ridges from the eyes down the snout.
                Vector3 On(float t, float x) => new Vector3(s * x, SkullHigh(t) * 0.97f, t * SkullLength);
                Head[Slot.Hide].Tube(Curve.Through(12, On(0.2f, 0.16f), On(0.36f, 0.12f), On(0.52f, 0.09f), On(0.68f, 0.07f)), Curve.Taper(12, 0.035f, 0.012f), 8);
                Teeth(Head, s, 17, -1f);
            }
            for (int row = 0; row < 2; row++)
                for (int k = 0; k < 4; k++) Scute(Head, new Vector3((k - 1.5f) * 0.14f, 0.27f - Mathf.Abs(k - 1.5f) * 0.03f, -0.02f - row * 0.18f), 0.15f, 0.1f);
        }

        /// <summary>Uneven teeth along one side. They lean out, and the long ones show even with the mouth shut.</summary>
        void Teeth(Part part, float side, int count, float way)
        {
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.Lerp(0.2f, 0.975f, (i + (way > 0f ? 0.5f : 0f)) / count), big = i % 5 == 3 || t > 0.9f ? 1.55f : 1f;
                // An old animal: some are gone.
                if (rng.Next() < 0.09f && big < 1.5f) continue;
                float tall = 0.075f * big * rng.Range(0.8f, 1.25f), wide = SkullWide(t) * End(t) * (way > 0f ? 0.9f : 0.96f);
                var root = new Vector3(side * wide, Lip(t) - way * 0.012f, t * SkullLength);
                if (way > 0f) root -= Jaw.RestPosition;
                part[Slot.Fang].Tube(Curve.Through(5, root, root + new Vector3(side * 0.014f, way * tall * 0.55f, 0.004f), root + new Vector3(side * 0.006f, way * tall, -0.012f)), Curve.Taper(5, 0.02f * Mathf.Sqrt(big), 0.002f), 7);
            }
        }

        void BuildJaw()
        {
            Vector3 hinge = Jaw.RestPosition;
            Vector3 Under(float u, float t)
            {
                float turn = u * Mathf.PI, end = End(t);
                float deep = Mathf.Lerp(0.23f, 0.1f, Mathf.SmoothStep(0f, 1f, t * 1.3f));
                return new Vector3(Mathf.Cos(turn) * SkullWide(t) * 0.94f * end, Lip(t) - Mathf.Pow(Mathf.Sin(turn), 0.7f) * deep * Mathf.Lerp(0.3f, 1f, end), t * SkullLength * 0.985f - 0.1f * (1f - t)) - hinge;
            }
            Jaw[Slot.Belly].Surface(22, 34, false, Under, new Vector3(0f, 0f, 0.8f), null, 1.2f, 2.4f);
            Jaw[Slot.Flesh].Surface(10, 30, false, (u, t) => new Vector3((u * 2f - 1f) * SkullWide(t) * 0.925f * End(t), Lip(t) - 0.05f * Mathf.Sin(u * Mathf.PI), t * SkullLength * 0.98f) - hinge, new Vector3(0f, -0.5f, 0.8f), null, 1f, 2.5f);
            Jaw[Slot.Flesh].Sweep(Curve.Through(10, new Vector3(0f, 0.04f, 0.1f), new Vector3(0f, 0.06f, 0.7f), new Vector3(0f, 0.045f, 1.35f)), Curve.Radii(10, V(0.2f, 0.05f), V(0.15f, 0.04f), V(0.05f, 0.015f)), Vector3.right, 12, 2f);
            for (int s = -1; s <= 1; s += 2) Teeth(Jaw, s, 15, 1f);
        }

        void BuildTail()
        {
            Part parent = Body;
            for (int i = 0; i < TailCount; i++)
            {
                float from = -1.4f - i * TailPiece, to = from - TailPiece;
                Part piece = Tail[i] = Add("Tail " + (i + 1), parent, new Vector3(0f, 0f, i == 0 ? from : -TailPiece));
                // Each piece starts inside the one before, so a bend never opens a gap.
                Trunk(piece, from + 0.12f, to, from, 7);
                for (float z = from; z > to; z -= 0.13f)
                {
                    Vector2 girth = Girth(z);
                    // Two crests that join into one tall blade.
                    float t = Mathf.Clamp01((-1.4f - z) / 2.6f), apart = Mathf.Max(0f, 0.62f - t * 1.25f) * girth.x;
                    for (int s = apart > 0.01f ? -1 : 1; s <= 1; s += 2) Scute(piece, new Vector3(s * apart, girth.y * 0.93f, z - from), 0.15f, Mathf.Lerp(0.1f, 0.21f, t) * (t > 0.9f ? 0.6f : 1f));
                }
                parent = piece;
            }
            Tail[TailCount - 1][Slot.Hide].Blob(new Vector3(0f, 0.02f, -TailPiece), new Vector3(0.036f, 0.08f, 0.16f), 0f, 0, 8, 10);
        }

        void BuildLeg(int i)
        {
            float side = i % 2 == 0 ? 1f : -1f, big = i < 2 ? 0.85f : 1.1f;
            Part thigh = Thighs[i] = Add("Thigh " + (i + 1), Body, new Vector3(side * (i < 2 ? 0.44f : 0.5f), -0.14f, i < 2 ? 1.05f : -0.98f));
            var knee = new Vector3(side * 0.4f * big, -0.05f, -0.1f * big);
            thigh[Slot.Hide].Sweep(Curve.Through(9, new Vector3(-side * 0.12f, 0.04f, 0f), knee * 0.5f, knee), Curve.Radii(9, V(0.2f, 0.17f) * big, V(0.16f, 0.13f) * big, V(0.1f, 0.09f) * big), Vector3.forward, 14, 2f);
            Part shin = Shins[i] = Add("Shin " + (i + 1), thigh, knee);
            var foot = new Vector3(side * 0.1f, -0.2f, 0.2f * big);
            shin[Slot.Hide].Sweep(Curve.Through(7, Vector3.zero, foot * 0.6f, foot), Curve.Radii(7, V(0.105f, 0.09f) * big, V(0.075f, 0.065f) * big, V(0.085f, 0.04f) * big), Vector3.right, 12, 2f);
            for (int k = 0; k < 4; k++)
            {
                float fan = (k - 1.5f) * 0.34f;
                var toe = new Vector3(Mathf.Sin(fan + side * 0.3f), -0.12f, Mathf.Cos(fan + side * 0.3f)) * (0.24f * big);
                shin[Slot.Hide].Tube(Curve.Through(5, foot, foot + toe * 0.6f, foot + toe), Curve.Taper(5, 0.035f * big, 0.022f * big), 8);
                shin[Slot.Pupil].Tube(Curve.Through(4, foot + toe * 0.95f, foot + toe * 1.15f, foot + toe * 1.28f + Vector3.down * 0.03f), Curve.Taper(4, 0.018f * big, 0.002f), 6);
            }
        }

        /// <summary>Two broken spears and a trailing rope.</summary>
        void BuildOldWounds()
        {
            Vector3 first = new Vector3(0.24f, 0.36f, 0.35f), second = new Vector3(-0.3f, 0.34f, -0.7f);
            Body[Slot.Timber].Tube(Curve.Through(8, first, first + new Vector3(0.17f, 0.36f, -0.24f), first + new Vector3(0.36f, 0.76f, -0.5f)), Curve.Taper(8, 0.024f, 0.021f), 8);
            Body[Slot.Timber].Tube(Curve.Through(6, second, second + new Vector3(-0.1f, 0.24f, -0.12f), second + new Vector3(-0.19f, 0.46f, -0.24f)), Curve.Taper(6, 0.024f, 0.021f), 8);
            foreach (Vector3 at in new[] { first, second }) Body[Slot.Flesh].Blob(at, new Vector3(0.075f, 0.03f, 0.085f), 0.3f, 6, 8, 12);
            Vector3 knot = first + new Vector3(0.12f, 0.25f, -0.17f);
            for (int i = 0; i < 3; i++) Body[Slot.Rope].Blob(knot + new Vector3(0.012f, 0.028f, -0.018f) * i, new Vector3(0.042f, 0.018f, 0.042f), 0.1f, i, 6, 10);
            Body[Slot.Rope].Tube(Curve.Through(26, knot, new Vector3(0.44f, 0.5f, -0.1f), new Vector3(0.56f, 0.3f, -0.4f), new Vector3(0.68f, 0.02f, -0.75f), new Vector3(0.74f, -0.16f, -1.3f), new Vector3(0.7f, -0.2f, -1.8f)), Curve.Taper(26, 0.017f, 0.014f), 7);
        }

        public void Apply(in Pose pose)
        {
            float alive = 1f - pose.Dead, thrash = pose.Thrash * alive, roll = pose.Roll + pose.Dead * 158f;
            Body.Position = new Vector3(0f, pose.Dead * 0.06f, 0f);
            float sway = Mathf.Sin(pose.Stride);
            Body.Euler = new Vector3(pose.Pitch - pose.Flinch * 6f, sway * (2f + pose.Effort * 4f) * alive + Mathf.Sin(pose.Time * 7f) * 9f * thrash, roll + Mathf.Sin(pose.Time * 5.3f) * 7f * thrash);
            // Closed is 0. The skull does most of the lifting, because the ground is in the way of the jaw.
            float gape = pose.Jaw * 30f + pose.Dead * 4f;
            Head.Euler = new Vector3(-gape - pose.Flinch * 14f - pose.Pitch * 0.4f, -sway * (2f + pose.Effort * 3f) * alive - Mathf.Sin(pose.Time * 7f + 0.6f) * 12f * thrash, 0f);
            Jaw.Euler = new Vector3(gape * 1.22f + pose.Flinch * 6f, 0f, 0f);
            for (int i = 0; i < TailCount; i++)
            {
                // A wave that grows toward the tip. Coiled, the tail is drawn hard to one side like a bow.
                float wave = Mathf.Sin(pose.Stride - (i + 1) * 0.75f) * (5f + pose.Effort * 11f) * (0.6f + i * 0.22f) * alive;
                Tail[i].Euler = new Vector3(pose.Dead * 3f, Mathf.Lerp(wave, 21f + Mathf.Sin(pose.Time * 31f) * 1.2f, pose.Coil) + Mathf.Sin(pose.Time * 7f - i * 0.8f) * 22f * thrash, 0f);
            }
            for (int i = 0; i < 4; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, claw = Mathf.Sin(pose.Time * 8f + i * 1.9f) * 28f * thrash;
                // Legs fold back along the body to swim, and dig in when it is aground.
                float fold = (1f - pose.Thrash) * alive;
                Thighs[i].Euler = new Vector3(0f, side * (fold * 52f + claw), side * (-fold * 14f + pose.Dead * 24f));
                Shins[i].Euler = new Vector3(fold * 58f, side * claw * 0.6f, 0f);
            }
        }
    }
}
