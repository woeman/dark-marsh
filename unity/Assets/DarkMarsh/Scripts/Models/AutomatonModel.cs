using UnityEngine;

namespace DarkMarsh
{
    public enum AutomatonKind { Crawler, Warden }

    /// <summary>
    /// The smaller machines. A crawler is a chest-high cage on six legs; a warden is a three-metre walking suit of armour with a
    /// cleaver for a hand. Each one has a single burning eye and a fire sprite locked in its body. Origin at the feet.
    /// </summary>
    public sealed class AutomatonModel : MachineRig
    {
        public readonly AutomatonKind Kind;
        public readonly Part Root, Body, Head;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2];
        public readonly SpriteBody Sprite;
        readonly Part[] legs, shins;

        public struct Pose
        {
            public float Time, Stride, StrideAmount;
            /// <summary>Degrees the head is turned from the body.</summary>
            public float Look;
            public float Anger, Flinch, Broken;
            /// <summary>0 at rest, 1 raised, 2 landed.</summary>
            public float Strike;
            public bool Empty;
        }

        bool Small => Kind == AutomatonKind.Crawler;
        public Vector3 CageMiddle => Small ? new Vector3(0f, 0f, 0f) : new Vector3(0f, 0.52f, 0f);
        public float CageRadius => Small ? 0.24f : 0.36f;

        public AutomatonModel(AutomatonKind kind) : base(kind == AutomatonKind.Crawler ? 19 : 23)
        {
            Kind = kind;
            Root = Add(kind.ToString(), null, Vector3.zero);
            Body = Add("Body", Root, new Vector3(0f, Small ? 0.62f : 1.32f, 0f));
            legs = new Part[Small ? 6 : 2];
            shins = new Part[legs.Length];
            Head = Add("Head", Body, Small ? new Vector3(0f, 0.27f, 0.02f) : new Vector3(0f, 1.16f, 0.12f));
            Sprite = new SpriteBody(this, Body, CageMiddle + new Vector3(0f, -0.01f, Small ? 0.1f : 0.14f), Small ? 0.42f : 0.64f);
            if (Small) BuildCrawler();
            else BuildWarden();
            Apply(default);
        }

        /// <summary>An oval iron body with a round hole in the front for the cage, covered in lapped slabs.</summary>
        void Shell(Vector3 middle, Vector3 radii, float hole, int rows, int columns, float bolt)
        {
            Vector3 On(float turn, float high, float lift)
            {
                float a = turn * Mathf.Deg2Rad, p = high * Mathf.PI;
                return middle + new Vector3(Mathf.Sin(p) * Mathf.Sin(a) * (radii.x + lift), -Mathf.Cos(p) * (radii.y + lift), Mathf.Sin(p) * Mathf.Cos(a) * (radii.z + lift));
            }
            bool Solid(Vector3 p) => p.z < 0f || (p.x * p.x + (p.y - CageMiddle.y) * (p.y - CageMiddle.y)) > hole * hole;
            Body[Slot.DarkMetal].Surface(44, 22, true, (u, v) => On(u * 360f, v, 0f), middle, Solid, 3f, 1.4f);
            for (int row = 0; row < rows; row++)
                for (int i = 0; i < columns; i++)
                {
                    float turn = (i + row % 2 * 0.5f) * 360f / columns, low = 0.1f + row * 0.8f / rows, tall = 0.95f / rows, wide = 360f / columns * 1.12f, lift = radii.x * (0.045f + rng.Next() * 0.03f);
                    Vector3 At(float u, float v, float more) => On(turn + (u - 0.5f) * wide, Mathf.Min(0.97f, low + v * tall), lift * (1.5f - v) + more);
                    Body[Slot.OldBrass].Surface(7, 6, false, (u, v) => At(u, v, Mathf.Min(u, 1f - u) < 0.05f || Mathf.Min(v, 1f - v) < 0.05f ? -radii.x * 0.05f : 0f), middle, Solid, 0.6f, 0.5f);
                    Vector3 rivet = At(0.5f, 0.2f, bolt * 0.2f);
                    if (Solid(rivet)) Body[Slot.DarkMetal].Blob(rivet, Vector3.one * bolt, 0f, 0, 5, 7);
                }
            float Face(float x, float y)
            {
                float a = x / radii.x, b = (y + CageMiddle.y - middle.y) / radii.y;
                return middle.z - CageMiddle.z + radii.z * Mathf.Sqrt(Mathf.Max(0.04f, 1f - a * a - b * b));
            }
            Cage(Body, CageMiddle, hole, Face, 5);
        }

        void BuildCrawler()
        {
            Shell(Vector3.zero, new Vector3(0.36f, 0.31f, 0.36f), CageRadius, 4, 9, 0.018f);
            // A turret with one great eye.
            Head[Slot.DarkMetal].Lathe(20, false, V(0.2f, -0.02f), V(0.21f, 0.04f), V(0.17f, 0.06f));
            Head[Slot.OldBrass].Blob(new Vector3(0f, 0.08f, 0f), new Vector3(0.19f, 0.17f, 0.2f), 0.06f, 3, 12, 18);
            Head[Slot.DarkMetal].Tube(new[] { new Vector3(0f, 0.1f, 0.1f), new Vector3(0f, 0.1f, 0.25f) }, new[] { 0.115f, 0.105f }, 16, 0f, 0, false, false);
            Head[Slot.Eye].Blob(new Vector3(0f, 0.1f, 0.19f), new Vector3(0.09f, 0.09f, 0.05f), 0f, 0, 10, 16);
            Head[Slot.Pupil].Box(new Vector3(0f, 0.1f, 0.243f), new Vector3(0.016f, 0.13f, 0.008f));
            Head[Slot.DarkMetal].Sweep(Curve.Through(9, new Vector3(-0.14f, 0.2f, 0.12f), new Vector3(0f, 0.17f, 0.27f), new Vector3(0.14f, 0.2f, 0.12f)), Curve.Radii(9, V(0.02f, 0.035f), V(0.028f, 0.04f), V(0.02f, 0.035f)), Vector3.up, 8, 1f);
            for (int s = -1; s <= 1; s += 2)
            {
                Head[Slot.DarkMetal].Tube(Curve.Through(8, new Vector3(s * 0.12f, 0.18f, -0.02f), new Vector3(s * 0.24f, 0.28f, -0.02f), new Vector3(s * 0.26f, 0.42f, 0.09f)), Curve.Taper(8, 0.038f, 0.003f), 8);
                // Digging hooks at the front.
                Part arm = Arms[s > 0 ? 0 : 1] = Add("Hook", Body, new Vector3(s * 0.2f, -0.14f, 0.27f));
                arm[Slot.DarkMetal].Blob(Vector3.zero, Vector3.one * 0.05f, 0f, 0, 7, 10);
                arm[Slot.OldBrass].Sweep(Curve.Through(12, Vector3.zero, new Vector3(s * 0.12f, 0.04f, 0.14f), new Vector3(s * 0.08f, 0f, 0.3f), new Vector3(-s * 0.06f, -0.06f, 0.38f)), Curve.Radii(12, V(0.03f, 0.03f), V(0.045f, 0.03f), V(0.035f, 0.022f), V(0.003f, 0.003f)), Vector3.up, 9, 2f);
            }
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, turn = (90f + (i / 2 - 1) * 48f) * s;
                Vector3 out_ = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad)), knee = out_ * 0.36f + Vector3.up * 0.26f, foot = out_ * 0.24f + Vector3.down * 0.8f;
                Part leg = legs[i] = Add("Leg " + (i + 1), Body, out_ * 0.3f + Vector3.down * 0.08f);
                leg[Slot.DarkMetal].Blob(Vector3.zero, Vector3.one * 0.07f, 0f, 0, 7, 10);
                Bar(leg[Slot.DarkMetal], Vector3.zero, knee, V(0.05f, 0.045f), V(0.036f, 0.036f), out_, 3 + i);
                leg[Slot.OldBrass].Leaf(knee * 0.1f + Vector3.up * 0.05f, knee, Vector3.up, 0.42f, 0.13f, 0.05f);
                Part shin = shins[i] = Add("Shin " + (i + 1), leg, knee);
                shin[Slot.OldBrass].Blob(Vector3.zero, Vector3.one * 0.06f, 0f, 0, 7, 10);
                shin[Slot.DarkMetal].Sweep(Curve.Through(9, Vector3.zero, foot * 0.35f + out_ * 0.06f, foot), Curve.Radii(9, V(0.045f, 0.04f), V(0.05f, 0.035f), V(0.005f, 0.005f)), out_, 8, 1f);
            }
        }

        void BuildWarden()
        {
            Shell(new Vector3(0f, 0.52f, 0f), new Vector3(0.66f, 0.72f, 0.52f), CageRadius, 5, 11, 0.03f);
            Body[Slot.DarkMetal].Sweep(Curve.Through(9, new Vector3(-0.42f, -0.14f, 0f), new Vector3(0f, -0.08f, 0f), new Vector3(0.42f, -0.14f, 0f)), Curve.Radii(9, V(0.2f, 0.22f), V(0.26f, 0.32f), V(0.2f, 0.22f)), Vector3.up, 14, 0.8f);
            for (int i = 0; i < 9; i++)
            {
                Vector3 out_ = Quarter(i * 40f + 10f), at = new Vector3(out_.x * 0.5f, 0f, out_.z * 0.36f), across = Vector3.Cross(Vector3.up, out_);
                Body[Slot.OldBrass].Surface(5, 4, false, (u, v) => at + across * ((u - 0.5f) * 0.4f) + Vector3.down * (v * 0.46f) + out_ * (0.03f + v * 0.12f), Vector3.zero, null, 0.5f, 0.5f);
            }
            // Helm: a closed bucket with one burning slit, and a broken crown.
            Head[Slot.DarkMetal].Lathe(20, false, V(0.34f, -0.12f), V(0.37f, -0.02f), V(0.3f, 0.06f));
            Head[Slot.OldBrass].Surface(36, 14, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, wide = v < 0.7f ? Mathf.Lerp(0.25f, 0.27f, v / 0.7f) : 0.27f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow((v - 0.7f) / 0.3f, 2f)));
                return new Vector3(Mathf.Sin(a) * wide, 0.02f + v * 0.56f, Mathf.Cos(a) * wide * 1.12f + (Mathf.Cos(a) > 0.8f ? (Mathf.Cos(a) - 0.8f) * 0.28f * (1f - v) : 0f));
            }, new Vector3(0f, 0.25f, 0f), p => p.z < 0.1f || p.y < 0.27f || p.y > 0.35f + Mathf.Abs(p.x) * 0.16f, 2f, 1f);
            Head[Slot.Pupil].Blob(new Vector3(0f, 0.3f, 0f), new Vector3(0.22f, 0.2f, 0.22f), 0f, 0, 10, 16);
            Head[Slot.Eye].Blob(new Vector3(0f, 0.31f, 0.18f), new Vector3(0.1f, 0.055f, 0.08f), 0f, 0, 9, 14);
            for (int k = 0; k < 6; k++) Head[Slot.Pupil].Box(new Vector3((k % 3 - 1) * 0.06f, 0.16f - k / 3 * 0.06f, 0.325f - Mathf.Abs(k % 3 - 1) * 0.02f), new Vector3(0.024f, 0.036f, 0.03f));
            for (int k = 0; k < 7; k++)
            {
                Vector3 out_ = Quarter(k * 51.4f + 12f);
                Head[Slot.DarkMetal].Tube(new[] { out_ * 0.25f + Vector3.up * 0.42f, out_ * 0.31f + Vector3.up * 0.55f, out_ * 0.33f + Vector3.up * (0.68f + k % 3 * 0.07f) }, new[] { 0.045f, 0.035f, 0.003f }, 7);
            }
            foreach (float x in new[] { -0.28f, 0.3f })
            {
                Vector3 mouth = new Vector3(x * 1.4f, 1.5f, -0.6f);
                Body[Slot.DarkMetal].Tube(Curve.Through(9, new Vector3(x, 0.7f, -0.42f), new Vector3(x * 1.1f, 1f, -0.62f), mouth), Curve.Taper(9, 0.1f, 0.085f), 11, 0f, 0, false, false);
                Collar(Body[Slot.OldBrass], mouth, Vector3.up, V(0.11f, 0.11f), 0.06f, Vector3.right);
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Part arm = Arms[i] = Add(i == 0 ? "Cleaver arm" : "Fist arm", Body, new Vector3(s * 0.78f, 0.86f, 0f));
                arm[Slot.DarkMetal].Blob(Vector3.zero, Vector3.one * 0.25f, 0f, 0, 10, 14);
                for (int layer = 1; layer >= 0; layer--)
                    arm[Slot.OldBrass].Place(new Vector3(s * 0.02f, 0.03f - layer * 0.1f, 0f), new Vector3(0f, 0f, -s * (26f + layer * 9f))).Surface(26, 9, true, (u, v) =>
                    {
                        float a = u * Mathf.PI * 2f, p = v * Mathf.PI * (0.4f + layer * 0.14f);
                        return new Vector3(Mathf.Sin(p) * Mathf.Cos(a) * 0.33f, Mathf.Cos(p) * 0.31f, Mathf.Sin(p) * Mathf.Sin(a) * 0.36f) * (1f + layer * 0.07f);
                    }, Vector3.zero, null, 2f, 1f);
                arm[Slot.DarkMetal].Tube(new[] { new Vector3(s * 0.12f, 0.28f, 0f), new Vector3(s * 0.2f, 0.44f, 0f), new Vector3(s * 0.3f, 0.6f, 0f) }, new[] { 0.07f, 0.045f, 0.003f }, 8);
                Vector3 elbow = new Vector3(s * 0.08f, -0.62f, 0f);
                Bar(arm[Slot.DarkMetal], Vector3.zero, elbow, V(0.14f, 0.14f), V(0.12f, 0.12f), Vector3.forward, 5 + i);
                Plates(arm, elbow * 0.42f, elbow * 0.92f, 0.18f, 0.17f, 2, 0.022f);
                Part fore = Forearms[i] = Add(i == 0 ? "Cleaver forearm" : "Fist forearm", arm, elbow);
                Collar(fore[Slot.DarkMetal], Vector3.zero, Vector3.right, V(0.16f, 0.16f), 0.34f, Vector3.up);
                Bar(fore[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -0.58f, 0f), V(0.13f, 0.13f), V(0.15f, 0.15f), Vector3.forward, 7 + i);
                Plates(fore, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.58f, 0f), 0.18f, 0.23f, 2, 0.024f);
                if (i == 0)
                {
                    // The blade is bolted on where a hand should be.
                    fore[Slot.DarkMetal].Sweep(Curve.Through(12, new Vector3(0f, -0.5f, 0.02f), new Vector3(0f, -0.9f, 0.1f), new Vector3(0f, -1.3f, 0.06f), new Vector3(0f, -1.52f, -0.14f)), Curve.Radii(12, V(0.11f, 0.035f), V(0.24f, 0.03f), V(0.27f, 0.022f), V(0.02f, 0.006f)), Vector3.forward, 10, 0.8f);
                    for (int k = 0; k < 4; k++) fore[Slot.OldBrass].Blob(new Vector3(0f, -0.62f - k * 0.1f, 0.02f), new Vector3(0.05f, 0.025f, 0.025f), 0f, 0, 6, 8);
                }
                else
                {
                    fore[Slot.DarkMetal].Blob(new Vector3(0f, -0.72f, 0f), new Vector3(0.17f, 0.18f, 0.2f), 0f, 0, 9, 12);
                    for (int f = 0; f < 4; f++)
                        fore[Slot.OldBrass].Sweep(Curve.Through(8, new Vector3(-0.08f, -0.76f, (f - 1.5f) * 0.1f), new Vector3(-0.1f, -0.98f, (f - 1.5f) * 0.11f), new Vector3(0.08f, -1.08f, (f - 1.5f) * 0.1f)), Curve.Radii(8, V(0.05f, 0.05f), V(0.045f, 0.045f), V(0.004f, 0.004f)), Vector3.forward, 8, 1f);
                }
                Rags(arm, new Vector3(0f, -0.2f, 0f), 0.16f, 4, 0.4f);

                Part leg = legs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Body, new Vector3(s * 0.36f, -0.18f, 0f));
                var knee = new Vector3(0f, -0.54f, 0f);
                Bar(leg[Slot.DarkMetal], Vector3.zero, knee, V(0.17f, 0.17f), V(0.14f, 0.14f), Vector3.forward, 9 + i);
                Plates(leg, knee * 0.2f, knee * 0.9f, 0.21f, 0.18f, 2, 0.022f);
                Part shin = shins[i] = Add(i == 0 ? "Right shin" : "Left shin", leg, knee);
                shin[Slot.OldBrass].Blob(new Vector3(0f, 0.02f, 0.1f), new Vector3(0.16f, 0.19f, 0.12f), 0.05f, i, 9, 14);
                Bar(shin[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -0.54f, 0f), V(0.15f, 0.15f), V(0.15f, 0.15f), Vector3.forward, 11 + i);
                Plates(shin, new Vector3(0f, -0.12f, 0f), new Vector3(0f, -0.5f, 0f), 0.18f, 0.23f, 2, 0.022f);
                shin[Slot.DarkMetal].Sweep(Curve.Through(7, new Vector3(0f, -0.54f, -0.2f), new Vector3(0f, -0.5f, 0f), new Vector3(0f, -0.56f, 0.34f)), Curve.Radii(7, V(0.13f, 0.07f), V(0.2f, 0.12f), V(0.16f, 0.05f)), Vector3.right, 12, 1f);
            }
        }

        public void Apply(in Pose pose)
        {
            float t = pose.Time, alive = 1f - pose.Broken, fall = Mathf.SmoothStep(0f, 1f, pose.Broken), gait = pose.StrideAmount * alive, up = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(pose.Strike)), down = Mathf.Clamp01(pose.Strike - 1f), lift = up - down;
            Sprite.Root.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = t * 1.15f, Fury = Mathf.Clamp01(pose.Anger + pose.Flinch) });
            Head.Euler = new Vector3(fall * 34f - pose.Flinch * 20f, pose.Look * alive, fall * 16f + Mathf.Sin(t * 23f) * pose.Anger * 2f);
            if (Small)
            {
                Body.Position = Body.RestPosition + new Vector3(0f, Mathf.Sin(t * 2.1f) * 0.012f + Mathf.Abs(Mathf.Sin(pose.Stride * 2f)) * 0.025f * gait + lift * 0.1f - fall * 0.36f, down * 0.16f);
                Body.Euler = new Vector3(-lift * 22f + down * 18f - pose.Flinch * 16f, 0f, fall * 24f + Mathf.Sin(pose.Stride) * 3f * gait);
                for (int i = 0; i < 6; i++)
                {
                    float phase = pose.Stride * 2f + (i / 2 + i % 2) % 2 * Mathf.PI, s = i % 2 == 0 ? 1f : -1f, raise = Mathf.Max(0f, Mathf.Cos(phase)) * 13f * gait;
                    legs[i].Euler = new Vector3(0f, -Mathf.Sin(phase) * 15f * gait * s, s * (raise + fall * 34f));
                    shins[i].Euler = new Vector3(0f, 0f, -s * (raise * 0.6f + fall * 42f));
                }
                for (int i = 0; i < 2; i++) Arms[i].Euler = new Vector3(-lift * 40f + down * 16f, (i == 0 ? 1f : -1f) * (lift * 26f + Mathf.Sin(t * (4f + pose.Anger * 9f)) * 7f), 0f);
                return;
            }
            const float bone = 0.54f;
            float drop = 0.05f + Mathf.Abs(Mathf.Sin(pose.Stride)) * 0.03f * gait + fall * 0.42f + down * 0.12f, bend = Mathf.Acos(Mathf.Clamp01((2f * bone - drop) / (2f * bone))) * Mathf.Rad2Deg;
            Body.Position = Body.RestPosition + new Vector3(0f, -drop, 0f);
            Body.Euler = new Vector3(4f + Mathf.Sin(t * 1.1f) * 1.2f - lift * 8f + down * 20f + fall * 26f - pose.Flinch * 13f, Mathf.Sin(pose.Stride) * 6f * gait - lift * 22f + down * 16f, Mathf.Sin(pose.Stride) * 2.5f * gait + fall * 13f);
            for (int i = 0; i < 2; i++)
            {
                float phase = pose.Stride + i * Mathf.PI, swing = Mathf.Sin(phase) * 24f * gait, knee = Mathf.Max(0f, Mathf.Cos(phase)) * 30f * gait;
                legs[i].Euler = new Vector3(-swing - bend - knee * 0.5f - Body.Euler.x, 0f, (i == 0 ? 1f : -1f) * (4f + fall * 10f));
                shins[i].Euler = new Vector3(bend * 2f + knee, 0f, 0f);
            }
            float arm = Mathf.Sin(pose.Stride) * 16f * gait;
            Arms[0].Euler = new Vector3(arm - 10f - lift * 128f - down * 52f, 0f, 14f + lift * 10f - down * 14f);
            Forearms[0].Euler = new Vector3(-22f - lift * 34f + down * 8f, 0f, 0f);
            Arms[1].Euler = new Vector3(-arm - 12f - pose.Anger * 16f, 0f, -15f);
            Forearms[1].Euler = new Vector3(-26f - pose.Anger * 22f, 0f, 0f);
        }
    }
}
