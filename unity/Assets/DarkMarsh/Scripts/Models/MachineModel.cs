using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// One of the [MACHINE-GIANTS]: a starved, hunched digging engine about 7.5 m tall. A calm bronze death mask with a jaw
    /// that drops far too wide, open ribs around a furnace, a pile hammer and long hooked talons.
    /// Follows assets/art/machine-giant.jpg.
    /// </summary>
    public sealed class MachineModel : Rig
    {
        public const float BuriedDepth = 9.2f;
        const float FaceSize = 5.6f, LegLength = 1.42f, AnkleHeight = 0.42f;

        public readonly Part Root, Hips, Chest, Head, Jaw;
        public readonly Part[] Thighs = new Part[2], Shins = new Part[2], Feet = new Part[2];
        public readonly Part HammerArm, HammerFore, HammerHead, ClawArm, ClawFore, Palm;
        /// <summary>The fires. Each goes dark when its weak point is broken.</summary>
        public readonly Part Throat, Tongue, Belly;
        public readonly Part[] Talons = new Part[5];
        readonly Rng rng = new Rng(77);

        /// <summary>Steam vents in chest space: the mouths of the broken pipes on its back.</summary>
        public static readonly Vector3[] Vents = { new Vector3(-0.62f, 3.75f, -1.35f), new Vector3(0.66f, 3.95f, -1.2f), new Vector3(-1.25f, 3.45f, -0.9f), new Vector3(0.12f, 3.35f, -2.05f), new Vector3(1.3f, 3.3f, -0.95f) };

        static readonly Vector3[] Spine =
        {
            new Vector3(0f, -0.1f, -0.25f), new Vector3(0f, 0.75f, -0.72f), new Vector3(0f, 1.65f, -1.02f), new Vector3(0f, 2.45f, -0.88f), new Vector3(0f, 2.95f, -0.35f), new Vector3(0f, 3.02f, 0.25f)
        };

        static Vector2 V(float x, float y) => new Vector2(x, y);

        public MachineModel()
        {
            Root = Add("Machine giant", null, Vector3.zero);
            Hips = Add("Hips", Root, new Vector3(0f, 2.75f, 0f));
            BuildHips();
            Chest = Add("Ribcage", Hips, new Vector3(0f, 0.35f, 0f));
            Belly = Add("Furnace fire", Chest, Vector3.zero);
            BuildSpine();
            BuildRibs();
            BuildFurnace();
            BuildPipes();
            Head = Add("Death mask", Chest, new Vector3(0f, 2.62f, 0.72f));
            Jaw = Add("Jaw", Head, new Vector3(0f, 0.078f, 0.006f) * FaceSize);
            Throat = Add("Throat fire", Head, Vector3.zero);
            Tongue = Add("Jaw fire", Jaw, Vector3.zero);
            BuildHead();
            for (int i = 0; i < 2; i++) BuildLeg(i);

            HammerArm = Add("Hammer arm", Chest, new Vector3(1.72f, 2.42f, -0.12f));
            HammerFore = Add("Hammer forearm", HammerArm, new Vector3(0.28f, -2.0f, 0f));
            BuildArm(HammerArm, HammerFore, 1f, 1.7f, 1.15f);
            HammerHead = Add("Pile hammer", HammerFore, new Vector3(0f, -1.72f, 0f));
            BuildHammer();

            ClawArm = Add("Claw arm", Chest, new Vector3(-1.72f, 2.42f, -0.12f));
            ClawFore = Add("Claw forearm", ClawArm, new Vector3(-0.28f, -2.0f, 0f));
            BuildArm(ClawArm, ClawFore, -1f, 1.85f, 0.92f);
            Palm = Add("Claw", ClawFore, new Vector3(0f, -1.9f, 0f));
            BuildClaw();
            Apply(new Pose { Rise = 1f });
        }

        /// <summary>A plate-covered bar with rough, dented sides.</summary>
        static void Bar(Shape shape, Vector3 from, Vector3 to, Vector2 thick, Vector2 thin, Vector3 wide, int seed)
        {
            const int count = 13;
            var path = new Vector3[count];
            var radii = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (count - 1f), dent = 1f + (Noise.Value(i * 0.9f, seed * 3.1f) - 0.5f) * 0.16f;
                path[i] = Vector3.Lerp(from, to, t);
                radii[i] = Vector2.Lerp(thick, thin, t) * dent;
            }
            shape.Sweep(path, radii, wide, 14, 0.5f);
        }

        static void Collar(Shape shape, Vector3 at, Vector3 along, Vector2 size, float height, Vector3 wide)
        {
            along = along.normalized * height * 0.5f;
            shape.Sweep(new[] { at - along, at - along * 0.7f, at + along * 0.7f, at + along }, new[] { size * 0.9f, size, size, size * 0.9f }, wide, 16, 0.5f);
        }

        /// <summary>Torn rope, roots and marsh weed hanging from the metal.</summary>
        void Rags(Part part, Vector3 at, float reach, int count, float length)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 from = at + new Vector3(rng.Signed() * reach, rng.Signed() * 0.08f, rng.Signed() * reach * 0.6f);
                float fall = length * rng.Range(0.45f, 1.15f);
                if (i % 3 == 0) part[Slot.Rot].Card(from + Vector3.down * fall * 0.5f, Quarter(rng.Next() * 180f) * rng.Range(0.12f, 0.22f), Vector3.up * fall * 0.5f);
                else part[i % 3 == 1 ? Slot.Rot : Slot.WetBark].Tube(Curve.Through(6, from, from + new Vector3(rng.Signed() * 0.07f, -fall * 0.5f, rng.Signed() * 0.07f), from + new Vector3(rng.Signed() * 0.1f, -fall, rng.Signed() * 0.1f)), Curve.Taper(6, rng.Range(0.018f, 0.038f), 0.004f), 5);
            }
        }

        static Vector3 Quarter(float turn) => new Vector3(Mathf.Cos(turn * Mathf.Deg2Rad), 0f, Mathf.Sin(turn * Mathf.Deg2Rad));

        void BuildHips()
        {
            Hips[Slot.DarkMetal].Sweep(Curve.Through(13, new Vector3(-0.95f, -0.12f, 0f), new Vector3(-0.45f, 0.12f, -0.06f), new Vector3(0f, 0.02f, -0.1f), new Vector3(0.45f, 0.12f, -0.06f), new Vector3(0.95f, -0.12f, 0f)),
                Curve.Radii(13, V(0.28f, 0.27f), V(0.42f, 0.3f), V(0.3f, 0.32f), V(0.42f, 0.3f), V(0.28f, 0.27f)), Vector3.up, 16, 0.5f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Hip blades, like a pelvis.
                Hips[Slot.OldBrass].Sweep(Curve.Through(12, new Vector3(s * 0.16f, -0.32f, 0.26f), new Vector3(s * 0.62f, -0.1f, 0.42f), new Vector3(s * 0.98f, 0.34f, 0.12f), new Vector3(s * 0.62f, 0.52f, -0.34f)), Curve.Radii(12, V(0.09f, 0.06f), V(0.26f, 0.07f), V(0.3f, 0.07f), V(0.1f, 0.05f)), Vector3.up, 12, 0.6f);
                Rags(Hips, new Vector3(s * 0.55f, 0f, 0.25f), 0.42f, 13, 1.25f);
            }
            Rags(Hips, new Vector3(0f, -0.1f, 0.3f), 0.4f, 12, 1.5f);
            Rags(Hips, new Vector3(0f, 0f, -0.35f), 0.6f, 12, 1.5f);
        }

        void BuildSpine()
        {
            const int bones = 17;
            for (int i = 0; i < bones; i++)
            {
                float t = i / (bones - 1f), size = Mathf.Lerp(1f, 0.72f, Mathf.Abs(t - 0.45f) * 1.6f);
                Vector3 at = Curve.At(Spine, t), next = Curve.At(Spine, t + 0.03f) - Curve.At(Spine, t - 0.03f), back = Vector3.Cross(next, Vector3.right).normalized;
                if (back.z > 0f && t < 0.6f || back.y < 0f && t >= 0.6f) back = -back;
                Collar(Chest[Slot.DarkMetal], at, next, V(0.24f, 0.2f) * size, 0.17f, Vector3.right);
                Chest[Slot.OldBrass].Sweep(new[] { at + back * 0.12f, at + back * 0.32f * size, at + back * (0.55f * size) - next.normalized * 0.1f }, new[] { V(0.1f, 0.055f), V(0.075f, 0.04f), V(0.012f, 0.01f) }, next, 8, 0.6f);
            }
            for (int c = 0; c < 6; c++)
            {
                // Cables running up the spine into the skull.
                float side = (c - 2.5f) * 0.13f;
                var cable = new Vector3[22];
                for (int i = 0; i < 22; i++)
                {
                    float t = i / 21f;
                    cable[i] = Curve.At(Spine, 0.2f + t * 0.8f) + new Vector3(side * (1f + 0.6f * Mathf.Sin(t * 5f + c)), 0.05f * Mathf.Sin(t * 9f + c * 2f), 0.16f * (1f - t));
                }
                cable[21] = new Vector3(side * 0.7f, 3.1f, 0.65f);
                Chest[c % 2 == 0 ? Slot.DarkMetal : Slot.Rot].Tube(cable, Curve.Taper(22, 0.05f, 0.04f), 7);
            }
        }

        void BuildRibs()
        {
            float[] wide = { 0.86f, 1.08f, 1.24f, 1.34f, 1.38f, 1.34f, 1.2f, 0.98f };
            for (int k = 0; k < wide.Length; k++)
                for (int s = -1; s <= 1; s += 2)
                {
                    float y = 0.92f + k * 0.235f, w = wide[k];
                    Vector3 root = Curve.At(Spine, Mathf.InverseLerp(-0.1f, 3.05f, y) * 0.86f + 0.02f);
                    root.y = y;
                    bool broken = k == 2 && s > 0 || k == 5 && s < 0;
                    var keys = new[] { root, new Vector3(s * w * 0.72f, y + 0.16f, root.z + 0.22f), new Vector3(s * w, y - 0.02f, -0.05f), new Vector3(s * w * 0.8f, y - 0.24f, 0.62f), new Vector3(s * 0.17f, y - 0.36f, 0.98f - k * 0.02f) };
                    // Two ribs have been torn open from the inside.
                    if (broken) { keys[3] = new Vector3(s * w * 1.12f, y - 0.2f, 0.6f); keys[4] = new Vector3(s * w * 1.22f, y - 0.1f, 1.12f); }
                    Vector3[] path = Curve.Through(26, keys);
                    Chest[Slot.OldBrass].Sweep(path, Curve.Radii(26, V(0.07f, 0.055f), V(0.105f, 0.05f), V(0.1f, 0.045f), V(0.085f, 0.04f), broken ? V(0.008f, 0.008f) : V(0.055f, 0.035f)), Vector3.up, 10, 0.6f);
                    for (int r = 6; r < 24; r += 6) Chest[Slot.DarkMetal].Blob(path[r] + new Vector3(s * 0.045f, 0.01f, 0.02f), Vector3.one * 0.045f, 0f, 0, 5, 7);
                    if (k % 2 == 0) Rags(Chest, path[17], 0.18f, 5, 0.75f);
                }
            Bar(Chest[Slot.DarkMetal], new Vector3(0f, 2.28f, 0.86f), new Vector3(0f, 0.95f, 1.03f), V(0.15f, 0.07f), V(0.1f, 0.06f), Vector3.right, 4);

            // What burns inside: a caged column of embers, seen only through the ribs.
            Belly[Slot.Furnace].Blob(new Vector3(0f, 1.55f, -0.1f), new Vector3(0.3f, 0.8f, 0.26f), 0.35f, 9, 14, 16);
            for (int i = 0; i < 9; i++)
            {
                Vector3 around = Quarter(i * 40f);
                Chest[Slot.DarkMetal].Tube(Curve.Through(8, new Vector3(0f, 0.6f, -0.1f) + around * 0.24f, new Vector3(0f, 1.1f, -0.1f) + around * 0.42f, new Vector3(0f, 1.95f, -0.1f) + around * 0.42f, new Vector3(0f, 2.45f, -0.2f) + around * 0.16f), Curve.Taper(8, 0.06f, 0.05f), 7);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                // Collar bones and torn shoulder plates.
                Bar(Chest[Slot.DarkMetal], new Vector3(s * 0.12f, 2.66f, -0.45f), new Vector3(s * 1.62f, 2.5f, -0.15f), V(0.2f, 0.17f), V(0.17f, 0.15f), Vector3.up, 6 + s);
                Bar(Chest[Slot.OldBrass], new Vector3(s * 0.16f, 2.36f, 0.72f), new Vector3(s * 1.5f, 2.62f, 0.02f), V(0.1f, 0.08f), V(0.09f, 0.07f), Vector3.up, 9 + s);
                Rags(Chest, new Vector3(s * 0.8f, 2.45f, 0.35f), 0.5f, 9, 1.0f);
            }
            // Weed and wreckage matted over the back.
            for (int i = 0; i < 30; i++)
            {
                float t = rng.Range(0.3f, 0.78f), side = rng.Signed() * 1.25f;
                Vector3 at = Curve.At(Spine, t) + new Vector3(side, 0.12f - side * side * 0.12f, 0.02f + side * side * 0.32f - 0.12f);
                Rags(Chest, at, 0.1f, 2, rng.Range(1.1f, 2f));
            }
            for (int i = 0; i < 5; i++)
                Chest[Slot.Timber].Place(Curve.At(Spine, 0.36f + i * 0.08f) + new Vector3(rng.Signed() * 0.6f, 0.05f, -0.3f), new Vector3(-24f + i * 9f, rng.Signed() * 20f, 62f * (i % 2 == 0 ? 1f : -1f) + rng.Signed() * 16f)).Box(Vector3.zero, new Vector3(0.24f, rng.Range(1.1f, 1.9f), 0.05f), 0.72f);
        }

        void BuildFurnace()
        {
            // The belly is an open grate. Its bars are bent outward.
            Vector3 middle = new Vector3(0f, 0.42f, 0.56f);
            var ring = new Vector3[33];
            for (int i = 0; i <= 32; i++) { Vector3 a = Quarter(i % 32 * 11.25f); ring[i] = middle + new Vector3(a.x * 0.66f, a.z * 0.58f, 0.03f - Mathf.Abs(a.x) * 0.12f); }
            Chest[Slot.OldBrass].Tube(ring, Curve.Taper(33, 0.095f, 0.095f), 10, 0f, 0, false, false);
            for (int i = 0; i < 16; i++) Chest[Slot.DarkMetal].Blob(ring[i * 2] + new Vector3(0f, 0f, 0.085f), Vector3.one * 0.05f, 0f, 0, 5, 7);
            Chest[Slot.DarkMetal].Surface(30, 12, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, p = Mathf.Lerp(0.5f, 1f, v) * Mathf.PI;
                return middle + new Vector3(Mathf.Cos(a) * Mathf.Sin(p) * 0.68f, Mathf.Sin(a) * Mathf.Sin(p) * 0.6f, Mathf.Cos(p) * 0.75f);
            }, middle, null, 3f, 2f);
            Belly[Slot.Furnace].Blob(middle + new Vector3(0f, -0.16f, -0.16f), new Vector3(0.5f, 0.32f, 0.2f), 0.4f, 3, 12, 18);
            for (int i = 0; i < 9; i++)
            {
                float x = (i - 4) * 0.105f, tall = 0.62f - Mathf.Abs(i - 4) * 0.1f + rng.Range(-0.1f, 0.1f);
                Vector3 root = middle + new Vector3(x, -0.2f, -0.06f);
                Belly[Slot.Furnace].Tube(Curve.Through(6, root, root + new Vector3(rng.Signed() * 0.07f, tall * 0.5f, 0f), root + new Vector3(rng.Signed() * 0.09f, tall, -0.02f)), Curve.Taper(6, 0.075f, 0.004f), 7);
            }
            for (int i = 0; i < 7; i++)
            {
                float x = (i - 3) * 0.17f, high = Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / 0.42f)) * 0.54f, out_ = 0.1f + rng.Next() * 0.12f;
                Chest[Slot.DarkMetal].Tube(Curve.Through(8, middle + new Vector3(x, -high, 0.06f), middle + new Vector3(x * 1.05f, -high * 0.3f, out_), middle + new Vector3(x + rng.Signed() * 0.07f, high * (i % 3 == 1 ? 0.12f : 0.95f), i % 3 == 1 ? out_ + 0.22f : 0.08f)), Curve.Taper(8, 0.034f, i % 3 == 1 ? 0.01f : 0.03f), 7);
            }
            Rags(Chest, middle + new Vector3(0f, -0.62f, 0f), 0.5f, 14, 0.9f);
        }

        void BuildPipes()
        {
            foreach (Vector3 vent in Vents) Pipe(vent, 0.17f);
            foreach (Vector3 end in new[] { new Vector3(0.35f, 2.65f, -2.2f), new Vector3(-0.45f, 2.3f, -2.15f), new Vector3(-0.2f, 3.65f, -1.75f), new Vector3(0.95f, 2.9f, -1.65f), new Vector3(-1.0f, 2.9f, -1.6f), new Vector3(0.3f, 1.8f, -2.15f), new Vector3(-0.95f, 3.7f, -1.1f), new Vector3(1.05f, 3.75f, -0.95f) }) Pipe(end, 0.115f);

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
                // Blackened lids, one hanging lower, with a slit of light under each.
                Face.Eye(Mask(Head, Slot.Eye, Vector3.zero), Mask(Head, Slot.DarkMetal, Vector3.zero), null, null, s, 0.12f, s < 0f ? 17f : 8f, -3f);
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
                Collar(Head[Slot.DarkMetal], new Vector3(s * 0.068f, 0.078f, 0.006f) * FaceSize, Vector3.right, V(0.13f, 0.13f), 0.14f, Vector3.up);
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
            Rags(Jaw, new Vector3(0f, -0.4f, 0.4f), 0.16f, 7, 0.7f);
        }

        void BuildLeg(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Part thigh = Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 0.92f, -0.1f, 0f));
            Collar(thigh[Slot.OldBrass], Vector3.zero, Vector3.right, V(0.36f, 0.36f), 0.46f, Vector3.up);
            Bar(thigh[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -LegLength, 0f), V(0.2f, 0.18f), V(0.15f, 0.14f), Vector3.forward, 12 + i);
            Plates(thigh, new Vector3(0f, -0.2f, 0.04f), new Vector3(0f, -LegLength + 0.22f, 0.03f), 0.29f, 0.21f, 5);
            for (int k = -1; k <= 1; k += 2) Bar(thigh[Slot.OldBrass], new Vector3(k * 0.24f, -0.15f, -0.2f), new Vector3(k * 0.16f, -1.24f, -0.16f), V(0.08f, 0.08f), V(0.05f, 0.05f), Vector3.right, 15 + k);
            Rags(thigh, new Vector3(0f, -0.4f, 0f), 0.3f, 8, 1f);

            Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", thigh, new Vector3(0f, -LegLength, 0f));
            Collar(shin[Slot.OldBrass], Vector3.zero, Vector3.right, V(0.27f, 0.27f), 0.42f, Vector3.up);
            shin[Slot.OldBrass].Blob(new Vector3(0f, 0.04f, 0.17f), new Vector3(0.27f, 0.34f, 0.19f), 0.12f, 31 + i, 14, 20);
            Bar(shin[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -LegLength, 0f), V(0.18f, 0.16f), V(0.13f, 0.12f), Vector3.forward, 21 + i);
            Plates(shin, new Vector3(0f, -0.24f, 0.02f), new Vector3(0f, -LegLength + 0.15f, 0f), 0.23f, 0.17f, 5);
            Rags(shin, new Vector3(0f, -0.35f, 0f), 0.26f, 9, 0.95f);

            Part foot = Feet[i] = Add(i == 0 ? "Right foot" : "Left foot", shin, new Vector3(0f, -LegLength, 0f));
            Collar(foot[Slot.OldBrass], Vector3.zero, Vector3.right, V(0.2f, 0.2f), 0.4f, Vector3.up);
            foot[Slot.DarkMetal].Sweep(Curve.Through(8, new Vector3(0f, -0.2f, -0.42f), new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.24f, 0.45f)), Curve.Radii(8, V(0.16f, 0.13f), V(0.29f, 0.22f), V(0.38f, 0.13f)), Vector3.right, 14, 0.6f);
            for (int t = 0; t < 4; t++)
            {
                float turn = t == 3 ? 180f : (t - 1) * 24f;
                Vector3 way = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad)), at = new Vector3(0f, -0.2f, 0.1f) + way * 0.32f;
                foot[Slot.OldBrass].Sweep(Curve.Through(10, at, at + way * 0.36f + Vector3.up * 0.08f, at + way * 0.62f + Vector3.down * 0.06f, at + way * 0.74f + Vector3.down * 0.2f), Curve.Radii(10, V(0.13f, 0.11f), V(0.12f, 0.12f), V(0.085f, 0.085f), V(0.012f, 0.012f)), Vector3.Cross(Vector3.up, way), 10, 0.6f);
            }
            Rags(foot, new Vector3(0f, 0.05f, 0f), 0.3f, 8, 0.35f);
        }

        /// <summary>Overlapping bent plates around a limb, with gaps where some have been lost.</summary>
        void Plates(Part part, Vector3 from, Vector3 to, float thick, float thin, int rows)
        {
            Vector3 down = (to - from).normalized;
            float length = (to - from).magnitude;
            for (int row = rows - 1; row >= 0; row--)
                for (int k = 0; k < 5; k++)
                {
                    if (rng.Next() < 0.13f) continue;
                    float t = (row + 0.1f) / rows, radius = Mathf.Lerp(thick, thin, t);
                    Vector3 around = Quarter(k * 72f + row * 31f + rng.Signed() * 8f), side = Vector3.Cross(around, down);
                    Vector3 root = Vector3.Lerp(from, to, t);
                    float tall = length / rows * 1.45f, flare = rng.Range(0.02f, 0.09f);
                    part[Slot.OldBrass].Surface(5, 4, false, (u, v) =>
                    {
                        float a = (u - 0.5f) * 1.7f, r = radius * (1f + flare * v * 2f);
                        float ragged = v > 0.9f ? (Noise.Value(u * 5f + row * 7f, k * 3.3f) - 0.5f) * 0.14f : 0f;
                        return root + (around * Mathf.Cos(a) + side * Mathf.Sin(a)) * r + down * (tall * v + ragged);
                    }, root + down * tall * 0.5f, null, radius * 1.2f, tall * 0.6f);
                    part[Slot.DarkMetal].Blob(root + around * radius * 1.02f + down * 0.06f, Vector3.one * 0.035f, 0f, 0, 4, 6);
                }
        }

        void BuildArm(Part upper, Part fore, float s, float length, float bulk)
        {
            Vector3 elbow = fore.RestPosition, wrist = new Vector3(0f, -length, 0f);
            // Shoulder: a cracked dome with a torn rim.
            Vector3 middle = new Vector3(s * 0.06f, 0f, 0f);
            upper[Slot.OldBrass].Place(middle, new Vector3(0f, 0f, -s * 30f)).Surface(44, 16, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, p = v * Mathf.PI * 0.6f, rim = v > 0.85f ? (Noise.Value(u * 14f, s * 5f + 9f) - 0.4f) * 0.22f * (v - 0.85f) / 0.15f : 0f;
                float dent = 1f + (Noise.Fbm(Mathf.Cos(a) * 2f + 5f, Mathf.Sin(a) * 2f + 5f, v * 3f + s, 3) - 0.5f) * 0.42f;
                return new Vector3(Mathf.Sin(p) * Mathf.Cos(a) * 0.58f, Mathf.Cos(p) * 0.52f - rim, Mathf.Sin(p) * Mathf.Sin(a) * 0.62f) * dent;
            }, Vector3.zero, p => Mathf.Abs(p.z - 0.12f * Mathf.Sin(p.x * 11f + s) - (Noise.Value(p.x * 16f + 30f, 2f) - 0.5f) * 0.12f) > 0.022f || p.y < 0.1f, 4f, 2f);
            upper[Slot.DarkMetal].Blob(middle, new Vector3(0.46f, 0.46f, 0.5f), 0f, 0, 12, 18);
            // Broken plates hammered on top of it, their edges lifting.
            for (int k = 0; k < 15; k++)
            {
                float a = (k * 137.5f) * Mathf.Deg2Rad, p = Mathf.Lerp(0.25f, 1.45f, k / 14f);
                var away = new Vector3(Mathf.Sin(p) * Mathf.Cos(a) + s * 0.3f, Mathf.Cos(p), Mathf.Sin(p) * Mathf.Sin(a)).normalized;
                Vector3 fall = (Vector3.down + away * (0.9f * away.y)).normalized;
                upper[Slot.OldBrass].Leaf(middle + Vector3.Scale(away, new Vector3(0.6f, 0.55f, 0.64f)) - fall * 0.16f, fall + away * rng.Range(0.05f, 0.4f), away, rng.Range(0.42f, 0.62f), rng.Range(0.34f, 0.5f), -0.1f, k % 2 == 0);
                upper[Slot.DarkMetal].Blob(middle + Vector3.Scale(away, new Vector3(0.64f, 0.59f, 0.68f)) - fall * 0.1f, Vector3.one * 0.04f, 0f, 0, 5, 7);
            }
            for (int k = 0; k < 3; k++)
            {
                Vector3 root = middle + new Vector3(s * (0.22f + k * 0.16f), 0.5f - k * 0.15f, -0.12f + k * 0.12f);
                upper[Slot.DarkMetal].Tube(Curve.Through(7, root, root + new Vector3(s * 0.12f, 0.24f, -0.08f), root + new Vector3(s * 0.3f, 0.42f, -0.22f)), Curve.Taper(7, 0.085f, 0.03f), 8);
            }
            Bar(upper[Slot.DarkMetal], Vector3.zero, elbow, V(0.24f, 0.2f) * bulk, V(0.17f, 0.15f) * bulk, Vector3.forward, 31 + (int)s);
            Plates(upper, elbow * 0.2f, elbow * 0.88f, 0.29f * bulk, 0.23f * bulk, 6);
            for (int k = -1; k <= 1; k += 2) Bar(upper[Slot.DarkMetal], new Vector3(s * 0.08f, -0.3f, k * 0.34f * bulk), elbow * 0.96f + new Vector3(0f, 0f, k * 0.24f * bulk), V(0.07f, 0.07f), V(0.045f, 0.045f), Vector3.right, 36 + k);
            Rags(upper, new Vector3(s * 0.1f, -0.45f, 0f), 0.32f, 13, 1.35f);

            Collar(fore[Slot.OldBrass], Vector3.zero, Vector3.right, V(0.25f, 0.25f) * bulk, 0.46f * bulk, Vector3.up);
            fore[Slot.OldBrass].Leaf(new Vector3(0f, -0.25f, -0.24f), new Vector3(0f, 1f, -0.3f), Vector3.back, 0.95f, 0.34f, 0.12f);
            Bar(fore[Slot.DarkMetal], new Vector3(s * 0.09f, 0f, 0f), wrist + new Vector3(s * 0.08f, 0f, 0f), V(0.15f, 0.12f) * bulk, V(0.12f, 0.1f) * bulk, Vector3.forward, 41);
            Bar(fore[Slot.DarkMetal], new Vector3(-s * 0.11f, 0f, 0.05f), wrist + new Vector3(-s * 0.09f, 0f, 0.03f), V(0.12f, 0.1f) * bulk, V(0.1f, 0.09f) * bulk, Vector3.forward, 43);
            Plates(fore, new Vector3(0f, -0.28f, 0f), wrist * 0.92f, 0.31f * bulk, 0.22f * bulk, 6);
            Rags(fore, new Vector3(0f, -0.35f, 0f), 0.3f, 12, 1.3f);
        }

        void BuildHammer()
        {
            Collar(HammerHead[Slot.OldBrass], new Vector3(0f, 0.02f, 0f), Vector3.up, V(0.42f, 0.42f), 0.3f, Vector3.right);
            // A bundle of iron rams, worn to different lengths.
            for (int x = -1; x <= 1; x++)
                for (int z = -1; z <= 1; z++)
                {
                    float tall = 1.12f - 0.16f * rng.Next() - (x != 0 && z != 0 ? 0.14f : 0f), size = 0.4f;
                    var at = new Vector3(x * 0.39f, -0.12f - tall * 0.5f, z * 0.39f);
                    HammerHead[Slot.DarkMetal].Box(at, new Vector3(size, tall, size) * 0.96f, 1f);
                    HammerHead[Slot.OldBrass].Box(at + Vector3.up * (tall * 0.12f), new Vector3(size * 1.03f, 0.12f, size * 1.03f));
                    for (int k = 0; k < 2; k++) HammerHead[Slot.DarkMetal].Blob(at + new Vector3((k - 0.5f) * 0.2f, -tall * 0.5f, 0f), new Vector3(0.09f, 0.07f, 0.09f), 0.2f, k + x * 3 + z, 6, 8);
                }
            for (int k = 0; k < 2; k++) HammerHead[Slot.OldBrass].Box(new Vector3(0f, -0.35f - k * 0.45f, 0f), new Vector3(1.26f, 0.11f, 1.26f));
            Rags(HammerHead, new Vector3(0f, -0.3f, 0f), 0.62f, 14, 0.9f);
        }

        void BuildClaw()
        {
            Collar(Palm[Slot.OldBrass], new Vector3(0f, 0.02f, 0f), Vector3.up, V(0.27f, 0.24f), 0.24f, Vector3.forward);
            Palm[Slot.DarkMetal].Sweep(Curve.Through(8, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.26f, 0f), new Vector3(0f, -0.55f, 0f)), Curve.Radii(8, V(0.24f, 0.2f), V(0.4f, 0.2f), V(0.42f, 0.14f)), Vector3.forward, 14, 0.6f);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                float z = thumb ? 0.3f : (f - 1.5f) * 0.235f, size = thumb ? 0.8f : f == 0 || f == 3 ? 0.92f : 1.06f;
                Part talon = Talons[f] = Add(thumb ? "Thumb talon" : "Talon " + (f + 1), Palm, thumb ? new Vector3(0.14f, -0.22f, 0.32f) : new Vector3(0f, -0.52f, z));
                // The palm faces the body, so the hooks curve toward +X.
                Vector3[] path = Curve.Through(20, Vector3.zero, new Vector3(-0.12f, -0.42f, z * 0.12f) * size, new Vector3(-0.08f, -0.92f, z * 0.2f) * size, new Vector3(0.2f, -1.4f, z * 0.16f) * size, new Vector3(0.62f, -1.66f, 0f) * size);
                talon[Slot.OldBrass].Sweep(path, Curve.Radii(20, V(0.1f, 0.095f), V(0.105f, 0.1f), V(0.09f, 0.075f), V(0.062f, 0.045f), V(0.004f, 0.004f)), Vector3.right, 12, 0.8f);
                foreach (int k in new[] { 0, 5, 10 }) talon[Slot.DarkMetal].Blob(path[k], Vector3.one * (0.135f - k * 0.0035f), 0f, 0, 9, 12);
                for (int k = 1; k < 10; k += 4) talon[Slot.OldBrass].Leaf(path[k] + new Vector3(-0.09f, 0f, 0f), path[k + 3] - path[k], Vector3.left, 0.42f, 0.2f, 0.06f);
            }
            Rags(Palm, new Vector3(0f, -0.2f, 0f), 0.3f, 13, 0.95f);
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
            public bool ThroatOut, FurnaceOut;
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
            Belly.Hidden = pose.FurnaceOut || pose.Broken >= 1f;
            Root.Position = new Vector3(0f, -BuriedDepth * (1f - rise), 0f);
            float crouch = haul * 0.5f + broken * 1.25f + down * 0.35f - pose.Scream * 0.15f;
            Hips.Position = Hips.RestPosition + new Vector3(0f, -crouch + Mathf.Abs(Mathf.Cos(pose.Stride)) * 0.1f * gait, 0f);
            Hips.Euler = new Vector3(broken * 14f, Mathf.Sin(pose.Stride) * 7f * gait, Mathf.Sin(pose.Stride) * 4f * gait + broken * 11f);
            float breath = Mathf.Sin(pose.Time * 0.9f) * 1.6f * alive;
            Chest.Euler = new Vector3(15f + breath + haul * 22f - 13f * lift + 13f * down + broken * 34f + pose.Choked * 12f - pose.Scream * 14f - pose.Flinch * 11f, -Mathf.Sin(pose.Stride) * 9f * gait - 14f * lift, shudder * 0.35f - Mathf.Sin(pose.Stride) * 3f * gait);
            Head.Euler = new Vector3(-13f - breath - haul * 24f - 14f * down + broken * 26f - pose.Scream * 12f, pose.Look * alive + twitch * 9f, shudder * 0.5f + twitch * 24f + broken * 19f + pose.Flinch * 17f);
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
            HammerArm.Euler = new Vector3(swingArm - 26f - 104f * lift - 19f * down - haul * 62f - pose.Scream * 6f + broken * 6f, 0f, 9f + 9f * lift - 17f * down + pose.Scream * 26f);
            HammerFore.Euler = new Vector3(-20f - 42f * lift + 6f * down - haul * 14f, 0f, -4f);
            HammerHead.Position = HammerHead.RestPosition + new Vector3(0f, -0.32f * down, 0f);
            ClawArm.Euler = new Vector3(-swingArm - 28f - haul * 78f - 18f * lift - pose.Scream * 10f + broken * 8f, 0f, -11f - pose.Scream * 30f);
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
