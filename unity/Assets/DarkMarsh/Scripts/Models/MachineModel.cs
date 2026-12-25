using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The largest of the [MACHINE-GIANTS]: a horned, armoured brute about 9 m tall, driven by a fire sprite chained behind the
    /// bars of its chest. Built at 1 : <see cref="Size"/>; whoever places it scales it up.
    /// </summary>
    public sealed class MachineModel : MachineRig
    {
        public const float BuriedDepth = 10.5f, Size = 1.28f;
        const float FaceSize = 6f, LegLength = 1.42f, AnkleHeight = 0.42f;

        public readonly Part Root, Hips, Chest, Head, Jaw;
        public readonly Part[] Thighs = new Part[2], Shins = new Part[2], Feet = new Part[2];
        public readonly Part HammerArm, HammerFore, HammerHead, ClawArm, ClawFore, Palm;
        /// <summary>The sprite's heat coming up its throat. Goes dark when the throat is broken.</summary>
        public readonly Part Throat, Tongue;
        public readonly Part[] Talons = new Part[5];
        public readonly SpriteBody Sprite;

        /// <summary>The middle of the cage, in chest space.</summary>
        public static readonly Vector3 CageMiddle = new Vector3(0f, 1.42f, 0f);
        public const float CageRadius = 0.98f, SpriteSize = 2.05f;

        /// <summary>Steam vents in chest space: the mouths of the broken pipes on its back.</summary>
        public static readonly Vector3[] Vents = { new Vector3(-0.75f, 4.05f, -1.5f), new Vector3(0.8f, 4.25f, -1.4f), new Vector3(-1.45f, 3.7f, -1.15f), new Vector3(0.1f, 3.75f, -2.1f), new Vector3(1.5f, 3.6f, -1.2f) };

        static readonly Vector3[] Spine =
        {
            new Vector3(0f, -0.1f, -0.25f), new Vector3(0f, 0.75f, -0.72f), new Vector3(0f, 1.65f, -1.02f), new Vector3(0f, 2.45f, -0.95f), new Vector3(0f, 2.95f, -0.5f), new Vector3(0f, 3.02f, 0.1f)
        };

        /// <summary>Barrel outline by height: half width, half depth.</summary>
        static readonly Vector3[] Barrel =
        {
            new Vector3(0.05f, 0.98f, 0.82f), new Vector3(0.7f, 1.3f, 1.08f), new Vector3(1.45f, 1.6f, 1.24f), new Vector3(2.2f, 1.78f, 1.22f), new Vector3(2.7f, 1.55f, 1.05f), new Vector3(3.0f, 0.95f, 0.7f)
        };

        static Vector3 Shell(float angle, float y, float lift = 0f)
        {
            int i = 0;
            while (i < Barrel.Length - 2 && y > Barrel[i + 1].x) i++;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((y - Barrel[i].x) / (Barrel[i + 1].x - Barrel[i].x))), a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * (Mathf.Lerp(Barrel[i].y, Barrel[i + 1].y, t) + lift), y, Mathf.Cos(a) * (Mathf.Lerp(Barrel[i].z, Barrel[i + 1].z, t) + lift) - 0.06f);
        }

        /// <summary>How far forward the barrel comes at a point in front of the cage.</summary>
        static float ShellFace(float x, float y)
        {
            Vector3 side = Shell(90f, y + CageMiddle.y), front = Shell(0f, y + CageMiddle.y);
            float across = Mathf.Clamp(x / side.x, -0.98f, 0.98f);
            return (front.z + 0.06f) * Mathf.Sqrt(1f - across * across) - 0.06f;
        }

        public MachineModel() : base(77)
        {
            Root = Add("Machine giant", null, Vector3.zero);
            Hips = Add("Hips", Root, new Vector3(0f, 2.75f, 0f));
            BuildHips();
            Chest = Add("Barrel", Hips, new Vector3(0f, 0.35f, 0f));
            BuildBarrel();
            Cage(Chest, CageMiddle, CageRadius, ShellFace, 6);
            Sprite = new SpriteBody(this, Chest, new Vector3(0f, 0.74f, 0.5f), SpriteSize);
            BuildPipes();
            Head = Add("Death mask", Chest, new Vector3(0f, 2.98f, 1.2f));
            Jaw = Add("Jaw", Head, new Vector3(0f, 0.078f, 0.006f) * FaceSize);
            Throat = Add("Throat fire", Head, Vector3.zero);
            Tongue = Add("Jaw fire", Jaw, Vector3.zero);
            BuildHead();
            for (int i = 0; i < 2; i++) BuildLeg(i);

            HammerArm = Add("Hammer arm", Chest, new Vector3(2.12f, 2.32f, -0.1f));
            HammerFore = Add("Hammer forearm", HammerArm, new Vector3(0.2f, -1.78f, 0f));
            BuildArm(HammerArm, HammerFore, 1f, 1.55f, 1.12f);
            HammerHead = Add("Pile hammer", HammerFore, new Vector3(0f, -1.6f, 0f));
            BuildHammer();

            ClawArm = Add("Claw arm", Chest, new Vector3(-2.12f, 2.32f, -0.1f));
            ClawFore = Add("Claw forearm", ClawArm, new Vector3(-0.2f, -1.78f, 0f));
            BuildArm(ClawArm, ClawFore, -1f, 1.65f, 1f);
            Palm = Add("Claw", ClawFore, new Vector3(0f, -1.72f, 0f));
            BuildClaw();
            Apply(new Pose { Rise = 1f });
        }

        void BuildHips()
        {
            Hips[Slot.DarkMetal].Sweep(Curve.Through(13, new Vector3(-1.12f, -0.08f, 0f), new Vector3(0f, 0.12f, 0f), new Vector3(1.12f, -0.08f, 0f)), Curve.Radii(13, V(0.42f, 0.42f), V(0.56f, 0.62f), V(0.42f, 0.42f)), Vector3.up, 18, 0.5f);
            // A skirt of hanging slabs.
            for (int row = 1; row >= 0; row--)
                for (int i = 0; i < 12; i++)
                {
                    float a = (i + row * 0.5f) * 30f, wide = 0.66f;
                    Vector3 out_ = Quarter(a), at = new Vector3(out_.x * 1.2f, 0.14f - row * 0.34f, out_.z * 0.78f), across = Vector3.Cross(Vector3.up, out_);
                    Hips[Slot.OldBrass].Surface(6, 5, false, (u, v) => at + across * ((u - 0.5f) * wide * (1f - v * 0.12f)) + Vector3.down * (v * (0.78f + row * 0.12f)) + out_ * (0.05f + v * 0.2f + (Mathf.Min(u, 1f - u) < 0.05f || v > 0.95f ? -0.06f : 0f)), Vector3.zero, null, 0.8f, 0.8f);
                    for (int s = -1; s <= 1; s += 2) Hips[Slot.DarkMetal].Blob(at + across * s * 0.22f + out_ * 0.09f + Vector3.down * 0.12f, Vector3.one * 0.06f, 0f, 0, 5, 7);
                }
            var belt = new Vector3[33];
            for (int i = 0; i <= 32; i++) { Vector3 a = Quarter(i % 32 * 11.25f); belt[i] = new Vector3(a.x * 1.2f, 0.24f, a.z * 0.88f); }
            Hips[Slot.DarkMetal].Sweep(belt, Curve.Radii(33, V(0.15f, 0.1f), V(0.15f, 0.1f)), Vector3.up, 10, 0.5f, false, false);
            Rags(Hips, new Vector3(0f, -0.4f, 0.5f), 0.7f, 12, 1.2f);
            Rags(Hips, new Vector3(0f, -0.3f, -0.6f), 0.8f, 12, 1.3f);
        }

        void BuildBarrel()
        {
            bool Solid(Vector3 p, float margin) => p.z < 0f || p.x * p.x + (p.y - CageMiddle.y) * (p.y - CageMiddle.y) > (CageRadius + margin) * (CageRadius + margin);
            Chest[Slot.DarkMetal].Surface(72, 34, true, (u, v) => Shell(u * 360f, Mathf.Lerp(0.05f, 3f, v)), new Vector3(0f, 1.5f, 0f), p => Solid(p, 0f), 5f, 1.6f);
            // The furnace wall behind the sprite, burnt black so the sprite stands out against it.
            Chest[Slot.Pupil].Surface(30, 14, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, p = Mathf.Lerp(0.5f, 1f, v) * Mathf.PI;
                return CageMiddle + new Vector3(Mathf.Cos(a) * Mathf.Sin(p) * 1.06f, Mathf.Sin(a) * Mathf.Sin(p) * 1.06f, 0.72f + Mathf.Cos(p) * 1.35f);
            }, CageMiddle + Vector3.forward * 0.4f, null, 3f, 2f);
            Chest[Slot.Furnace].Blob(new Vector3(0f, 0.62f, 0.3f), new Vector3(0.62f, 0.16f, 0.4f), 0.4f, 3, 10, 18);

            // Armour slabs over the barrel, lapped upward and riveted.
            const int rows = 6, columns = 13;
            for (int row = 0; row < rows; row++)
                for (int i = 0; i < columns; i++)
                {
                    float middle = (i + row % 2 * 0.5f) * 360f / columns, low = 0.02f + row * 0.47f, tall = 0.6f, wide = 360f / columns * 1.16f, lift = 0.05f + rng.Next() * 0.05f;
                    Vector3 At(float u, float v, float more) => Shell(middle + (u - 0.5f) * wide, Mathf.Min(2.98f, low + v * tall), lift * (1.5f - v) + more);
                    Chest[Slot.OldBrass].Surface(8, 7, false, (u, v) => At(u, v, Mathf.Min(Mathf.Min(u, 1f - u) * 1.4f, Mathf.Min(v, 1f - v)) < 0.05f ? -0.07f : (Noise.Value(u * 3f + i * 5f, v * 3f + row * 9f) - 0.5f) * 0.06f), new Vector3(0f, 1.5f, 0f), p => Solid(p, 0.02f), 0.9f, 0.7f);
                    for (int k = 0; k < 4; k++)
                    {
                        Vector3 rivet = At(k % 2 == 0 ? 0.12f : 0.88f, k < 2 ? 0.12f : 0.55f, 0.01f);
                        if (Solid(rivet, 0.14f)) Chest[Slot.DarkMetal].Blob(rivet, Vector3.one * 0.05f, 0f, 0, 5, 7);
                    }
                }
            // The gorget: a wall of iron the head sits down behind.
            var rim = new Vector3[41];
            for (int i = 0; i <= 40; i++)
            {
                Vector3 a = Quarter(i % 40 * 9f);
                float back = Mathf.Clamp01(-a.z * 0.6f + 0.45f);
                rim[i] = new Vector3(a.x * 1.12f, 2.5f + back * 0.84f, a.z * 0.95f + 0.22f);
            }
            Chest[Slot.OldBrass].Sweep(rim, Curve.Radii(41, V(0.3f, 0.12f), V(0.3f, 0.12f)), Vector3.up, 12, 0.6f, false, false);
            for (int i = 0; i < 20; i++) Chest[Slot.DarkMetal].Blob(rim[i * 2] + (rim[i * 2] - new Vector3(0f, rim[i * 2].y, 0.22f)).normalized * 0.12f + Vector3.up * 0.18f, Vector3.one * 0.065f, 0f, 0, 5, 7);
            for (int i = 2; i < 40; i += 4)
                if (rim[i].z < 0.5f) Chest[Slot.DarkMetal].Tube(new[] { rim[i] + Vector3.up * 0.25f, rim[i] + Vector3.up * 0.55f + new Vector3(rim[i].x, 0f, rim[i].z - 0.2f) * 0.1f, rim[i] + Vector3.up * 0.95f + new Vector3(rim[i].x, 0f, rim[i].z - 0.2f) * 0.32f }, new[] { 0.11f, 0.075f, 0.008f }, 8);
            // Boiler across the back.
            Chest[Slot.DarkMetal].Sweep(Curve.Through(11, new Vector3(-1.25f, 2.15f, -1.05f), new Vector3(0f, 2.3f, -1.4f), new Vector3(1.25f, 2.15f, -1.05f)), Curve.Radii(11, V(0.42f, 0.4f), V(0.66f, 0.6f), V(0.42f, 0.4f)), Vector3.up, 18, 0.5f);
            foreach (float x in new[] { -0.8f, 0f, 0.8f }) Collar(Chest[Slot.OldBrass], new Vector3(x, 2.3f - x * x * 0.12f, -1.4f + x * x * 0.2f), new Vector3(1f, -x * 0.2f, x * 0.35f), V(0.7f, 0.65f) * (1f - x * x * 0.24f), 0.18f, Vector3.up);
            for (int s = -1; s <= 1; s += 2)
            {
                Chain(Chest[Slot.DarkMetal], new[] { new Vector3(s * 1.5f, 2.75f, 0.6f), new Vector3(s * 1.45f, 1.9f, 1.05f), new Vector3(s * 1.72f, 1.1f, 0.6f), new Vector3(s * 1.4f, 0.6f, -0.6f) }, 0.13f);
                Rags(Chest, new Vector3(s * 1.3f, 2.4f, 0.75f), 0.4f, 7, 0.8f);
            }
            for (int i = 0; i < 16; i++) Rags(Chest, new Vector3(rng.Signed() * 1.3f, rng.Range(1.5f, 2.7f), -1.35f), 0.15f, 2, rng.Range(1f, 1.9f));
        }

        void BuildPipes()
        {
            foreach (Vector3 vent in Vents) Pipe(vent, 0.24f);
            foreach (Vector3 end in new[] { new Vector3(0.45f, 2.95f, -2.3f), new Vector3(-0.45f, 2.3f, -2.15f), new Vector3(-0.2f, 3.65f, -1.75f), new Vector3(0.95f, 2.9f, -1.65f), new Vector3(-1.0f, 2.9f, -1.6f), new Vector3(0.3f, 1.8f, -2.15f), new Vector3(-0.95f, 3.7f, -1.1f), new Vector3(1.05f, 3.75f, -0.95f) }) Pipe(end, 0.16f);

            void Pipe(Vector3 end, float radius)
            {
                float t = Mathf.Clamp(Mathf.InverseLerp(0f, 4.6f, end.y), 0.2f, 0.82f);
                Vector3 root = Curve.At(Spine, t) + new Vector3(end.x * 0.72f, 0f, 0f), out_ = (end - root).normalized;
                Vector3 elbow = Vector3.Lerp(root, end, 0.5f) + new Vector3(0f, -0.12f, -0.16f);
                Vector3[] path = Curve.Through(12, root, elbow, end);
                Chest[Slot.DarkMetal].Tube(path, Curve.Taper(12, radius, radius * 0.86f), 11, 0f, 0, false, false);
                Vector3 mouth = (path[11] - path[10]).normalized;
                Collar(Chest[Slot.OldBrass], end - mouth * 0.12f, mouth, V(radius, radius) * 1.09f, 0.08f, Vector3.right);
                Collar(Chest[Slot.OldBrass], path[6], path[7] - path[5], V(radius, radius) * 1.16f, 0.1f, Vector3.right);
                // A torn lip instead of a clean end.
                for (int i = 0; i < 6; i++)
                {
                    Vector3 side = Vector3.Cross(mouth, Mathf.Abs(mouth.y) > 0.9f ? Vector3.right : Vector3.up).normalized, other = Vector3.Cross(mouth, side), around = side * Mathf.Cos(i * 1.047f) + other * Mathf.Sin(i * 1.047f);
                    Chest[Slot.OldBrass].Leaf(end + around * radius, mouth + around * rng.Range(-0.2f, 0.25f), around, rng.Range(0.05f, 0.2f), radius * rng.Range(0.7f, 1.3f));
                }
            }
        }

        void BuildHead()
        {
            const float mouth = Face.MouthHeight;
            float grain = 6f;
            // A crack from the crown, through the left eye and down the cheek.
            static float Crack(Vector3 p)
            {
                float path = -0.024f + Mathf.Sin(p.y * 70f) * 0.004f + (Noise.Value(p.y * 190f, 4f) - 0.5f) * 0.011f + (p.y - 0.12f) * 0.13f;
                float branch = p.y > 0.15f ? Mathf.Abs(p.x - (path + (p.y - 0.15f) * 0.9f + (Noise.Value(p.y * 230f, 8f) - 0.5f) * 0.009f)) : 1f;
                return p.z < 0f ? 1f : Mathf.Min(Mathf.Abs(p.x - path), branch * 1.4f);
            }
            Shape Mask(Part part, Slot slot, Vector3 offset) => part[slot].Place(offset, Vector3.zero, FaceSize);
            Vector3 hinge = Jaw.RestPosition;

            Face.Skin(Mask(Head, Slot.OldBrass, Vector3.zero), 0.12f, 0f, 170, 150, grain, p =>
                p.y > mouth + (p.z < 0.03f ? Mathf.Clamp01((0.03f - p.z) / 0.05f) * 0.03f : 0f) && Crack(p) > 0.0016f + Mathf.Clamp01((p.y - 0.09f) * 9f) * 0.0011f);
            // Dark skull behind the mask, so the crack and the mouth are not see-through.
            Mask(Head, Slot.DarkMetal, Vector3.zero).Blob(new Vector3(0f, 0.135f, 0.002f), new Vector3(0.0655f, 0.09f, 0.08f), 0f, 0, 16, 24);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                // Blackened lids drawn down at the middle. The eyes behind them never close.
                Face.Eye(Mask(Head, Slot.Eye, Vector3.zero), Mask(Head, Slot.DarkMetal, Vector3.zero), null, null, s, 0.12f, 32f, 9f);
            }
            Face.Skin(Mask(Jaw, Slot.OldBrass, -hinge), 0.12f, 0f, 170, 150, grain, p => p.y < mouth && p.z > 0.004f && p.y > 0.0015f);
            Mask(Jaw, Slot.DarkMetal, -hinge).Sweep(Curve.Through(11, new Vector3(-0.054f, 0.07f, 0f), new Vector3(-0.049f, 0.026f, 0.03f), new Vector3(0f, 0.012f, 0.072f), new Vector3(0.049f, 0.026f, 0.03f), new Vector3(0.054f, 0.07f, 0f)), Curve.Radii(11, V(0.009f, 0.006f), V(0.0105f, 0.007f), V(0.0105f, 0.007f), V(0.0105f, 0.007f), V(0.009f, 0.006f)), Vector3.up, 10, 4f);

            // Teeth: long, uneven and too many.
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 15; i++)
                {
                    float x = (i - 7) * 0.0059f, z = 0.0855f - x * x * 13f, tall = rng.Range(0.012f, 0.0185f) * (Mathf.Abs(i - 7) is 3 or 4 ? 1.35f : 1f);
                    bool missing = row == 0 ? i == 4 : i == 9 || i == 12;
                    if (missing) continue;
                    var at = new Vector3(x, mouth + (row == 0 ? 0.004f : -0.005f), z - 0.004f);
                    Vector3 way = row == 0 ? Vector3.down : Vector3.up;
                    Shape shape = row == 0 ? Mask(Head, Slot.Fang, Vector3.zero) : Mask(Jaw, Slot.Fang, -hinge);
                    shape.Sweep(new[] { at - way * 0.005f, at + way * tall * 0.55f, at + way * tall + new Vector3(rng.Signed() * 0.0012f, 0f, -0.0015f) }, new[] { V(0.0029f, 0.0032f), V(0.0026f, 0.0028f), V(0.0008f, 0.0008f) }, Vector3.right, 7, 5f);
                }
            // The throat.
            Mask(Throat, Slot.Furnace, Vector3.zero).Blob(new Vector3(0f, 0.034f, 0.02f), new Vector3(0.028f, 0.032f, 0.03f), 0.3f, 6, 12, 16);
            Mask(Tongue, Slot.Furnace, -hinge).Blob(new Vector3(0f, 0.024f, 0.045f), new Vector3(0.03f, 0.006f, 0.028f), 0.3f, 2, 8, 14);

            for (int s = -1; s <= 1; s += 2)
            {
                // Jaw hinge, piston and torn cheek straps that stretch when the mouth opens.
                Collar(Head[Slot.DarkMetal], new Vector3(s * 0.068f, 0.078f, 0.006f) * FaceSize, Vector3.right, V(0.16f, 0.16f), 0.16f, Vector3.up);
                Jaw[Slot.DarkMetal].Tube(Curve.Through(7, new Vector3(s * 0.35f, -0.03f, 0.05f), new Vector3(s * 0.33f, -0.2f, 0.2f), new Vector3(s * 0.22f, -0.32f, 0.36f)), Curve.Taper(7, 0.05f, 0.035f), 8);
                Rags(Jaw, new Vector3(s * 0.2f, -0.36f, 0.2f), 0.14f, 6, 0.8f);
                Rags(Head, new Vector3(s * 0.33f, 0.55f, -0.1f), 0.1f, 5, 0.9f);
            }
            // Cables torn out of the skull and trailing back over the shoulders like wet hair.
            for (int i = 0; i < 26; i++)
            {
                float a = (180f + (i - 12.5f) * 8.6f) * Mathf.Deg2Rad, high = rng.Range(0.1f, 0.75f);
                Vector3 way = new Vector3(Mathf.Sin(a), high, Mathf.Cos(a)).normalized, from = Face.Point(way, 0.12f) * FaceSize, outward = new Vector3(way.x, 0.2f, way.z);
                float fall = rng.Range(0.9f, 1.7f);
                Head[i % 3 == 0 ? Slot.DarkMetal : i % 3 == 1 ? Slot.Rot : Slot.WetBark].Tube(Curve.Through(10, from - outward * 0.06f, from + outward * 0.16f + Vector3.down * 0.04f, from + outward * 0.2f + new Vector3(rng.Signed() * 0.1f, -fall * 0.55f, -0.06f), from + outward * 0.14f + new Vector3(rng.Signed() * 0.16f, -fall, -0.1f)), Curve.Taper(10, rng.Range(0.028f, 0.05f), 0.01f), 6);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Horns, bolted through the skull.
                Vector3[] horn = Curve.Through(22, new Vector3(s * 0.3f, 0.98f, 0f), new Vector3(s * 0.86f, 1.16f, -0.08f), new Vector3(s * 1.34f, 1.5f, 0.24f), new Vector3(s * 1.3f, 1.98f, 0.72f), new Vector3(s * 1.02f, 2.22f, 1.04f));
                var thick = new float[22];
                for (int i = 0; i < 22; i++) thick[i] = Mathf.Lerp(0.2f, 0.012f, Mathf.Pow(i / 21f, 1.25f)) * (1f + 0.07f * (i % 2));
                Head[Slot.DarkMetal].Tube(horn, thick, 12, 0.12f, 5 + s);
                foreach (int i in new[] { 3, 7 }) Collar(Head[Slot.OldBrass], horn[i], horn[i + 1] - horn[i - 1], V(thick[i], thick[i]) * 1.18f, 0.12f, Vector3.up);
            }
            // A riveted brow, so it always glares.
            Head[Slot.DarkMetal].Sweep(Curve.Through(13, new Vector3(-0.42f, 0.86f, 0.18f), new Vector3(-0.2f, 0.83f, 0.47f), new Vector3(0f, 0.75f, 0.56f), new Vector3(0.2f, 0.83f, 0.47f), new Vector3(0.42f, 0.86f, 0.18f)), Curve.Radii(13, V(0.06f, 0.05f), V(0.085f, 0.06f), V(0.075f, 0.07f), V(0.085f, 0.06f), V(0.06f, 0.05f)), Vector3.up, 9, 0.6f);
        }

        void BuildLeg(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Part thigh = Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 1.05f, -0.1f, 0f));
            thigh[Slot.DarkMetal].Blob(Vector3.zero, new Vector3(0.52f, 0.52f, 0.54f), 0f, 0, 12, 18);
            Bar(thigh[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -LegLength, 0f), V(0.42f, 0.42f), V(0.32f, 0.32f), Vector3.forward, 12 + i);
            Plates(thigh, new Vector3(0f, -0.12f, 0.02f), new Vector3(0f, -LegLength + 0.2f, 0.02f), 0.58f, 0.46f, 3);
            for (int k = -1; k <= 1; k += 2) Bar(thigh[Slot.DarkMetal], new Vector3(k * 0.4f, -0.2f, -0.42f), new Vector3(k * 0.28f, -1.3f, -0.36f), V(0.11f, 0.11f), V(0.07f, 0.07f), Vector3.right, 15 + k);

            Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", thigh, new Vector3(0f, -LegLength, 0f));
            Collar(shin[Slot.DarkMetal], Vector3.zero, Vector3.right, V(0.44f, 0.44f), 0.86f, Vector3.up);
            shin[Slot.OldBrass].Blob(new Vector3(0f, 0.04f, 0.3f), new Vector3(0.42f, 0.5f, 0.28f), 0.1f, 31 + i, 14, 20);
            shin[Slot.DarkMetal].Tube(new[] { new Vector3(0f, 0.08f, 0.5f), new Vector3(0f, 0.2f, 0.72f), new Vector3(0f, 0.42f, 0.92f) }, new[] { 0.14f, 0.1f, 0.01f }, 9);
            Bar(shin[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -LegLength, 0f), V(0.36f, 0.36f), V(0.36f, 0.36f), Vector3.forward, 21 + i);
            Plates(shin, new Vector3(0f, -0.26f, 0f), new Vector3(0f, -LegLength + 0.1f, 0f), 0.47f, 0.56f, 3);
            Rags(shin, new Vector3(0f, -0.6f, 0f), 0.42f, 8, 0.7f);

            Part foot = Feet[i] = Add(i == 0 ? "Right foot" : "Left foot", shin, new Vector3(0f, -LegLength, 0f));
            foot[Slot.DarkMetal].Sweep(Curve.Through(8, new Vector3(0f, -0.14f, -0.62f), new Vector3(0f, -0.04f, 0f), new Vector3(0f, -0.2f, 0.66f)), Curve.Radii(8, V(0.34f, 0.24f), V(0.56f, 0.36f), V(0.62f, 0.2f)), Vector3.right, 16, 0.6f);
            for (int t = 0; t < 5; t++)
            {
                float turn = t == 4 ? 180f : (t - 1.5f) * 19f;
                Vector3 way = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad)), at = new Vector3(0f, -0.16f, 0.1f) + way * 0.5f;
                foot[Slot.OldBrass].Sweep(Curve.Through(10, at, at + way * 0.34f + Vector3.up * 0.1f, at + way * 0.62f + Vector3.down * 0.02f, at + way * 0.86f + Vector3.down * 0.24f), Curve.Radii(10, V(0.18f, 0.17f), V(0.18f, 0.18f), V(0.13f, 0.13f), V(0.015f, 0.015f)), Vector3.Cross(Vector3.up, way), 11, 0.6f);
            }
        }

        void BuildArm(Part upper, Part fore, float s, float length, float bulk)
        {
            Vector3 elbow = fore.RestPosition, wrist = new Vector3(0f, -length, 0f), middle = new Vector3(s * 0.05f, 0.06f, 0f);
            // Shoulder: three great lapped plates over an iron ball, with spikes driven through them.
            upper[Slot.DarkMetal].Blob(middle, new Vector3(0.78f, 0.78f, 0.82f), 0f, 0, 14, 22);
            for (int layer = 2; layer >= 0; layer--)
            {
                float size = 0.98f + layer * 0.07f, reach = 0.36f + layer * 0.15f;
                upper[Slot.OldBrass].Place(middle + new Vector3(s * layer * 0.03f, 0.1f - layer * 0.2f, 0f), new Vector3(0f, 0f, -s * (24f + layer * 9f))).Surface(46, 12, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, p = v * Mathf.PI * reach, dent = 1f + (Noise.Fbm(Mathf.Cos(a) * 2f + 5f, Mathf.Sin(a) * 2f + 5f, v * 3f + s + layer * 4f, 3) - 0.5f) * 0.16f, lip = v > 0.92f ? 0.94f : 1f;
                    return new Vector3(Mathf.Sin(p) * Mathf.Cos(a) * 0.95f, Mathf.Cos(p) * 0.86f, Mathf.Sin(p) * Mathf.Sin(a) * 1.02f) * (size * dent * lip);
                }, Vector3.zero, null, 5f, 2f);
            }
            for (int k = 0; k < 7; k++)
            {
                float a = k * 51.4f * Mathf.Deg2Rad, p = k == 0 ? 0f : 0.72f;
                var away = new Vector3(Mathf.Sin(p) * Mathf.Cos(a) + s * 0.42f, Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(a)).normalized;
                Vector3 root = middle + away * 0.92f;
                float tall = k == 0 ? 0.8f : 0.52f;
                Collar(upper[Slot.DarkMetal], root + away * 0.03f, away, V(0.19f, 0.19f), 0.1f, Vector3.forward);
                upper[Slot.DarkMetal].Tube(new[] { root, root + away * tall * 0.5f, root + away * tall + Vector3.up * 0.05f }, new[] { 0.15f, 0.1f, 0.006f }, 9);
            }
            Bar(upper[Slot.DarkMetal], Vector3.zero, elbow, V(0.42f, 0.4f) * bulk, V(0.36f, 0.34f) * bulk, Vector3.forward, 31 + (int)s);
            Plates(upper, elbow * 0.36f, elbow * 0.9f, 0.54f * bulk, 0.47f * bulk, 2);
            for (int k = -1; k <= 1; k += 2) Bar(upper[Slot.DarkMetal], new Vector3(s * 0.1f, -0.5f, k * 0.5f * bulk), elbow + new Vector3(0f, 0.1f, k * 0.42f * bulk), V(0.11f, 0.11f), V(0.075f, 0.075f), Vector3.right, 36 + k);
            Rags(upper, new Vector3(s * 0.2f, -0.6f, 0f), 0.5f, 8, 0.9f);

            Collar(fore[Slot.DarkMetal], Vector3.zero, Vector3.right, V(0.46f, 0.46f) * bulk, 0.9f * bulk, Vector3.up);
            fore[Slot.DarkMetal].Tube(new[] { new Vector3(0f, 0f, -0.4f), new Vector3(0f, 0.16f, -0.72f), new Vector3(0f, 0.5f, -0.98f) }, new[] { 0.18f, 0.12f, 0.01f }, 9);
            Bar(fore[Slot.DarkMetal], Vector3.zero, wrist, V(0.4f, 0.4f) * bulk, V(0.44f, 0.44f) * bulk, Vector3.forward, 41);
            // The forearm swells toward the fist, like a gauntlet.
            Plates(fore, new Vector3(0f, -0.3f, 0f), wrist * 0.96f, 0.54f * bulk, 0.66f * bulk, 3, 0.065f);
            Chain(fore[Slot.DarkMetal], new[] { new Vector3(0.6f, -0.5f, 0.1f) * bulk, new Vector3(0f, -0.72f, 0.72f) * bulk, new Vector3(-0.66f, -0.95f, 0f) * bulk, new Vector3(0f, -1.1f, -0.74f) * bulk, new Vector3(0.68f, -1.25f, 0f) * bulk }, 0.12f);
        }

        void BuildHammer()
        {
            Collar(HammerHead[Slot.OldBrass], new Vector3(0f, 0.02f, 0f), Vector3.up, V(0.62f, 0.62f), 0.36f, Vector3.right);
            // A bundle of iron rams, worn to different lengths.
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    float tall = 1.3f - 0.16f * rng.Next() - (x != 0 && z != 0 ? 0.14f : 0f), size = 0.56f;
                    var at = new Vector3(x * 0.54f, -0.12f - tall * 0.5f, z * 0.54f);
                    HammerHead[Slot.DarkMetal].Box(at, new Vector3(size, tall, size) * 0.96f, 1f);
                    for (int k = 0; k < 4; k++) HammerHead[Slot.DarkMetal].Box(at + new Vector3((k % 2 - 0.5f) * 0.26f, -tall * 0.5f - 0.07f, (k / 2 - 0.5f) * 0.26f), new Vector3(0.2f, 0.18f, 0.2f), 1.5f);
                }
            for (int k = 0; k < 2; k++) HammerHead[Slot.OldBrass].Box(new Vector3(0f, -0.4f - k * 0.52f, 0f), new Vector3(1.74f, 0.16f, 1.74f));
            Rags(HammerHead, new Vector3(0f, -0.3f, 0f), 0.8f, 10, 0.8f);
        }

        void BuildClaw()
        {
            Collar(Palm[Slot.OldBrass], new Vector3(0f, 0.02f, 0f), Vector3.up, V(0.54f, 0.52f), 0.34f, Vector3.forward);
            Palm[Slot.DarkMetal].Sweep(Curve.Through(8, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.3f, 0f), new Vector3(0f, -0.6f, 0f)), Curve.Radii(8, V(0.46f, 0.4f), V(0.62f, 0.36f), V(0.62f, 0.27f)), Vector3.forward, 14, 0.6f);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                float z = thumb ? 0.44f : (f - 1.5f) * 0.36f, size = thumb ? 0.74f : f == 0 || f == 3 ? 0.84f : 0.95f;
                Part talon = Talons[f] = Add(thumb ? "Thumb talon" : "Talon " + (f + 1), Palm, thumb ? new Vector3(0.2f, -0.2f, 0.48f) : new Vector3(0f, -0.56f, z));
                // The palm faces the body, so the hooks curve toward +X.
                Vector3[] path = Curve.Through(20, Vector3.zero, new Vector3(-0.14f, -0.4f, z * 0.1f) * size, new Vector3(-0.08f, -0.86f, z * 0.16f) * size, new Vector3(0.24f, -1.3f, z * 0.12f) * size, new Vector3(0.7f, -1.52f, 0f) * size);
                talon[Slot.OldBrass].Sweep(path, Curve.Radii(20, V(0.185f, 0.18f), V(0.19f, 0.18f), V(0.16f, 0.14f), V(0.11f, 0.085f), V(0.005f, 0.005f)), Vector3.right, 12, 0.8f);
                foreach (int k in new[] { 0, 5, 10 }) talon[Slot.DarkMetal].Blob(path[k], Vector3.one * (0.225f - k * 0.005f), 0f, 0, 9, 12);
            }
        }

        public struct Pose
        {
            /// <summary>0 under the marsh floor, 1 standing on it.</summary>
            public float Rise;
            public float Stride, StrideAmount, Time;
            /// <summary>0 at rest, 1 raised, 2 driven down.</summary>
            public float Hammer;
            /// <summary>0 whole, 1 collapsed.</summary>
            public float Broken;
            /// <summary>0 running, 1 vents choked with mud.</summary>
            public float Choked;
            /// <summary>Degrees the mask turns to keep facing the hunter.</summary>
            public float Look;
            /// <summary>0 for its usual slack jaw, 1 for the scream.</summary>
            public float Scream;
            /// <summary>1 when an arrow bites, fading to 0.</summary>
            public float Flinch;
            /// <summary>The cage is cracked, and the sprite is fighting harder to get out.</summary>
            public bool CageCracked;
            public bool ThroatOut;
            /// <summary>The machine is dead and the sprite has gone.</summary>
            public bool Empty;
            /// <summary>0 while it searches, 1 when it is hunting.</summary>
            public float Anger;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Still most of the time, then a sudden jerk.</summary>
        static float Twitch(float time, float offset) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.9f + offset + Mathf.Sin(time * 0.37f + offset) * 2.2f)), 40f);

        public void Apply(in Pose pose)
        {
            float rise = Smooth(pose.Rise), haul = Mathf.Sin(Mathf.Clamp01(pose.Rise) * Mathf.PI), broken = Smooth(pose.Broken), alive = 1f - broken;
            float shudder = Mathf.Sin(pose.Time * 31f) * (0.4f + pose.Choked * 1.6f + pose.Scream * 2.4f) * alive;
            float gait = pose.StrideAmount * alive, twitch = Twitch(pose.Time, 0f) * alive;
            float up = Smooth(Mathf.Clamp01(pose.Hammer)), down = Mathf.Clamp01(pose.Hammer - 1f), lift = up - down;

            Throat.Hidden = Tongue.Hidden = pose.ThroatOut || pose.Broken >= 1f;
            Sprite.Root.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.Time, Fury = Mathf.Clamp01(Mathf.Max(pose.Anger, pose.Scream) * 0.7f + (pose.CageCracked ? 0.6f : 0f) + pose.Flinch) });
            Root.Position = new Vector3(0f, -BuriedDepth * (1f - rise), 0f);
            float crouch = haul * 0.5f + broken * 1.25f + down * 0.62f - pose.Scream * 0.15f;
            Hips.Position = Hips.RestPosition + new Vector3(0f, -crouch + Mathf.Abs(Mathf.Cos(pose.Stride)) * 0.1f * gait, 0f);
            Hips.Euler = new Vector3(broken * 14f, Mathf.Sin(pose.Stride) * 7f * gait, Mathf.Sin(pose.Stride) * 4f * gait + broken * 11f);
            float breath = Mathf.Sin(pose.Time * 0.9f) * 1.6f * alive;
            Chest.Euler = new Vector3(8f + breath + haul * 22f - 13f * lift + 13f * down + broken * 34f + pose.Choked * 12f - pose.Scream * 14f - pose.Flinch * 11f, -Mathf.Sin(pose.Stride) * 9f * gait - 14f * lift, shudder * 0.35f - Mathf.Sin(pose.Stride) * 3f * gait);
            Head.Euler = new Vector3(-4f - breath - haul * 24f - 14f * down + broken * 26f - pose.Scream * 12f, pose.Look * alive + twitch * 9f, shudder * 0.5f + twitch * 24f + broken * 19f + pose.Flinch * 17f);
            // Slack, never quite shut, and wide open when it strikes or screams.
            float gape = 25f + breath * 1.5f + Twitch(pose.Time, 2f) * 11f + pose.Choked * Mathf.Abs(Mathf.Sin(pose.Time * 17f)) * 9f;
            gape = Mathf.Lerp(gape, 40f, Mathf.Clamp01(lift + haul * 0.7f + pose.Scream + broken));
            Jaw.Euler = new Vector3(gape, 0f, broken * 13f + shudder * 0.4f);
            Jaw.Position = Jaw.RestPosition + new Vector3(0f, -gape * 0.0042f, 0f);

            // Legs bend by exactly as much as the hips have dropped.
            float hip = Mathf.Max(0.8f, Hips.Position.y - 0.1f - AnkleHeight), bend = Mathf.Acos(Mathf.Clamp01(hip / (2f * LegLength))) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                float phase = pose.Stride + i * Mathf.PI, swing = Mathf.Sin(phase) * 21f * gait, knee = Mathf.Max(0f, Mathf.Cos(phase)) * 27f * gait;
                Thighs[i].Euler = new Vector3(-swing - bend - knee * 0.5f - broken * 14f, 0f, (i == 0 ? 1f : -1f) * (3f + broken * 9f));
                Shins[i].Euler = new Vector3(bend * 2f + knee, 0f, 0f);
                Feet[i].Euler = new Vector3(swing - bend - knee * 0.5f, 0f, (i == 0 ? -1f : 1f) * 3f);
            }
            float swingArm = Mathf.Sin(pose.Stride) * 13f * gait;
            HammerArm.Euler = new Vector3(swingArm - 26f - 104f * lift - 19f * down - haul * 62f - pose.Scream * 6f + broken * 6f, 0f, 13f + 9f * lift - 25f * down + pose.Scream * 26f);
            HammerFore.Euler = new Vector3(-20f - 42f * lift + 6f * down - haul * 14f, 0f, -4f);
            HammerHead.Position = HammerHead.RestPosition + new Vector3(0f, -0.5f * down, 0f);
            ClawArm.Euler = new Vector3(-swingArm - 28f - haul * 78f - 18f * lift - pose.Scream * 10f + broken * 8f, 0f, -14f - pose.Scream * 30f);
            ClawFore.Euler = new Vector3(-24f - haul * 20f - 16f * lift, 0f, 5f);
            Palm.Euler = new Vector3(8f, 28f, Mathf.Sin(pose.Time * 0.7f) * 5f * alive);
            for (int f = 0; f < 5; f++)
            {
                // Each talon flexes on its own, one after another, like fingers drumming.
                float drum = Mathf.Sin(pose.Time * 2.3f - f * 0.75f) * 9f * alive, open = pose.Scream * 26f + lift * 14f + haul * 20f;
                Talons[f].Euler = f == 4 ? new Vector3(-34f - open * 0.5f, 60f, 20f + drum * 0.5f) : new Vector3((1.5f - f) * (5f + open * 0.35f), 0f, 4f + drum - open + broken * 22f);
            }
        }
    }
}
