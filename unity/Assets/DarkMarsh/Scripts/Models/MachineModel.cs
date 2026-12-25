using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The largest of the [MACHINE-GIANTS]: a cathedral that something has learned to wear. Nine metres to the hunched
    /// shoulders and nearly eleven to the organ pipes, on legs like bundled piers, with a bare spine for a waist, arms that
    /// reach the ground and a neck with too many bones. Its face is a small weeping mask far back in a stone cowl.
    /// A fire sprite burns behind the pointed arch in its chest. Built at 1 : <see cref="Size"/>.
    /// </summary>
    public sealed class MachineModel : MachineRig
    {
        public const float BuriedDepth = 10.5f, Size = 1.28f;
        const float LegLength = 1.8f, AnkleHeight = 0.40f, HipHeight = 3.95f, UpperArm = 2.2f, Forearm = 2.15f, BellLength = 1.92f;
        /// <summary>How far the giant walks in one full turn of Stride, in model units, so that a planted foot does not slide.</summary>
        const float StepCycle = 2f * Mathf.PI / 0.9f / Size;

        public readonly Part Root, Hips, Waist, Chest, Head, Jaw;
        public readonly Part[] Neck = new Part[4];
        public readonly Part[] Thighs = new Part[2], Shins = new Part[2], Feet = new Part[2];
        public readonly Part HammerArm, HammerFore, HammerHead, ClawArm, ClawFore, Palm;
        /// <summary>The sprite's furnace heat coming up the throat. Goes dark when the throat is broken.</summary>
        public readonly Part Throat;
        public readonly Part[] Talons = new Part[5];
        public readonly SpriteBody Sprite;

        readonly Part[] fingertips = new Part[4];
        readonly Part maskLeft, maskRight, cageBars, censer, coals, shroud, mantle;

        /// <summary>The middle of the pointed-arch chest cage, in chest space.</summary>
        public static readonly Vector3 CageMiddle = new Vector3(0f, 0.94f, -0.10f);
        public const float CageRadius = 0.74f, SpriteSize = 1.34f;
        const float ArchHalfW = 0.62f, ArchBot = -0.74f, ArchSpring = 0.20f, ArchApex = 0.98f;

        /// <summary>Steam vents in chest space: the broken mouths of the organ pipes on its back.</summary>
        public static readonly Vector3[] Vents =
        {
            new Vector3(-0.62f, 3.02f, -1.62f),
            new Vector3(0.50f, 2.86f, -1.60f),
            new Vector3(-0.30f, 3.52f, -1.70f),
            new Vector3(0.14f, 3.34f, -1.72f),
            new Vector3(-0.02f, 2.62f, -2.02f)
        };

        /// <summary>Torso outline by height: (height, half width, half depth), and how far each level sits forward.</summary>
        static readonly Vector3[] Nave =
        {
            new Vector3(-0.10f, 0.40f, 0.36f),
            new Vector3(0.16f, 0.88f, 0.78f),
            new Vector3(0.90f, 1.10f, 0.96f),
            new Vector3(1.50f, 1.28f, 1.02f),
            new Vector3(1.98f, 1.16f, 0.98f),
            new Vector3(2.34f, 0.74f, 0.72f),
            new Vector3(2.52f, 0.12f, 0.14f)
        };
        static readonly float[] NaveLean = { 0f, 0.02f, 0f, -0.12f, -0.34f, -0.56f, -0.62f };

        static readonly Vector3 NeckBase = new Vector3(-0.04f, 1.92f, 0.34f), NeckJoint = new Vector3(0f, 1.02f, -0.50f);

        static Vector3 Shell(float angleDeg, float y, float lift = 0f)
        {
            int i = 0;
            while (i < Nave.Length - 2 && y > Nave[i + 1].x) i++;
            float t = Mathf.Clamp01((y - Nave[i].x) / (Nave[i + 1].x - Nave[i].x)), a = angleDeg * Mathf.Deg2Rad;
            float bend = Mathf.SmoothStep(0f, 1f, t);
            return new Vector3(Mathf.Sin(a) * (Mathf.Lerp(Nave[i].y, Nave[i + 1].y, bend) + lift), y,
                Mathf.Cos(a) * (Mathf.Lerp(Nave[i].z, Nave[i + 1].z, bend) + lift) + Mathf.Lerp(NaveLean[i], NaveLean[i + 1], bend));
        }

        /// <summary>Forward depth of the torso at (x, y) from <see cref="CageMiddle"/>.</summary>
        static float ShellFace(float x, float y)
        {
            float level = Mathf.Clamp(y + CageMiddle.y, 0.16f, 1.98f);
            Vector3 side = Shell(90f, level), front = Shell(0f, level);
            float across = Mathf.Clamp(x / side.x, -0.96f, 0.96f);
            return side.z + (front.z - side.z) * Mathf.Sqrt(1f - across * across) - CageMiddle.z;
        }

        public MachineModel() : base(77)
        {
            Root = Add("Machine giant", null, Vector3.zero);
            Hips = Add("Hips", Root, new Vector3(0f, HipHeight, -0.22f));
            shroud = Add("Hanging shroud", Hips, new Vector3(0f, 0.05f, 0f));
            BuildHips();
            Waist = Add("Bare spine", Hips, new Vector3(0f, 0.16f, -0.08f));
            BuildWaist();
            Chest = Add("Cathedral nave", Waist, new Vector3(0f, 0.68f, 0f));
            cageBars = Add("Cage bars", Chest, Vector3.zero);
            coals = Add("Furnace coals", Chest, Vector3.zero);
            mantle = Add("Mantle", Chest, new Vector3(0f, 2.05f, -0.30f));
            BuildNave();
            BuildCage();
            Sprite = new SpriteBody(this, Chest, CageMiddle + new Vector3(0f, -0.06f, 0.56f), SpriteSize);
            BuildBelfryAndOrgan();

            for (int i = 0; i < Neck.Length; i++) BuildNeck(i);
            Head = Add("Cowl", Chest, new Vector3(0f, 1.2f, 2.4f));
            maskLeft = Add("Mask left", Head, FaceAt + new Vector3(-0.31f, 0.62f, 0.10f));
            maskRight = Add("Mask right", Head, FaceAt + new Vector3(0.31f, 0.62f, 0.10f));
            Jaw = Add("Jaw", Head, FaceAt + new Vector3(0f, 0.36f, 0.02f));
            Throat = Add("Throat fire", Head, Vector3.zero);
            BuildCowl();
            BuildInside();
            BuildMask();

            for (int i = 0; i < 2; i++) BuildLeg(i);

            HammerArm = Add("Bell arm", Chest, new Vector3(1.36f, 1.76f, -0.14f));
            HammerFore = Add("Bell forearm", HammerArm, new Vector3(0f, -UpperArm, 0f));
            BuildArm(HammerArm, HammerFore, 1f);
            HammerHead = Add("Siege bell", HammerFore, new Vector3(0f, -Forearm, 0f));
            BuildSiegeBell();

            ClawArm = Add("Claw arm", Chest, new Vector3(-1.30f, 1.62f, -0.10f));
            ClawFore = Add("Claw forearm", ClawArm, new Vector3(0f, -UpperArm, 0f));
            BuildArm(ClawArm, ClawFore, -1f);
            censer = Add("Chained censer", ClawFore, new Vector3(-0.10f, -1.30f, 0.16f));
            BuildCenser();
            Palm = Add("Hand", ClawFore, new Vector3(0f, -Forearm, 0f));
            BuildHand();

            foreach (Part part in Parts)
                GothicCraft.ProjectPart(part, part == Head ? 0.90f : part == maskLeft || part == maskRight || part == Jaw ? 1.3f : 0.65f);
            Apply(new Pose { Rise = 1f });
        }

        // Shared pieces

        /// <summary>A bundled gothic pier: thin shafts gathered round a core, with worn joints between the drums.</summary>
        static void Pier(Shape shape, Vector3 from, Vector3 to, float thick, float thin, int shafts, int seed, int down = 10)
        {
            Vector3 along = (to - from).normalized, east = Vector3.Cross(along, Mathf.Abs(along.z) > 0.9f ? Vector3.up : Vector3.forward).normalized, north = Vector3.Cross(east, along);
            shape.Surface(shafts * 4, down, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, lobe = Mathf.Abs(Mathf.Cos(a * shafts * 0.5f));
                float worn = Noise.Fbm(Mathf.Cos(a) * 1.7f + seed, v * 6f, Mathf.Sin(a) * 1.7f + seed, 3) - 0.5f;
                float r = Mathf.Lerp(thick, thin, v) * (0.80f + 0.26f * lobe + worn * 0.24f);
                return Vector3.Lerp(from, to, v) + (east * Mathf.Cos(a) + north * Mathf.Sin(a)) * r;
            }, (from + to) * 0.5f, null, 3f, 2f);
        }

        /// <summary>Rubble that has come loose but is still held on.</summary>
        void Rubble(Part part, Vector3 at, float reach, float size, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Shape stone = part[Slot.Stone].Place(at + new Vector3(rng.Signed(), rng.Signed() * 0.6f, rng.Signed()) * reach, new Vector3(rng.Signed() * 40f, rng.Next() * 180f, rng.Signed() * 40f));
                stone.Box(Vector3.zero, new Vector3(rng.Range(0.6f, 1.2f), rng.Range(0.4f, 0.8f), rng.Range(0.6f, 1.1f)) * size, rng.Range(0.6f, 0.95f));
            }
            part[Slot.Stone].ResetPlace();
        }

        /// <summary>Strips of rotten shroud, each hanging its own length.</summary>
        void Tatters(Part part, Vector3 from, Vector3 to, Vector3 outward, float length, int count, float width)
        {
            for (int i = 0; i < count; i++)
            {
                float t = count == 1 ? 0.5f : i / (count - 1f), fall = length * rng.Range(0.45f, 1.1f), wide = width * rng.Range(0.6f, 1.2f), turn = rng.Signed() * 0.5f, phase = rng.Next() * 9f;
                Vector3 top = Vector3.Lerp(from, to, t), across = ((to - from).normalized + outward * turn).normalized;
                part[Slot.Shroud].Surface(4, 9, false, (u, v) =>
                {
                    float torn = 1f - Noise.Value(u * 5f + phase, i * 3.7f) * 0.45f * v, s = u * 2f - 1f;
                    float narrow = Mathf.Lerp(1f, 0.35f, v * v);
                    return top + across * (s * wide * 0.5f * narrow + Mathf.Sin(v * 5f + phase) * 0.05f * v) + Vector3.down * (fall * v * torn)
                        + outward * (Mathf.Cos(s * 2.6f + phase) * wide * 0.16f + Mathf.Sin(v * 4f + phase) * 0.06f * v);
                }, top - outward * 5f + Vector3.down * fall * 0.5f, null, 0.5f, 1.6f);
            }
        }

        // The weeping face, in metres at human size like Face

        const float FaceSize = 4.9f;
        static readonly Vector3 FaceAt = new Vector3(0f, 0.34f, 0.10f), FaceStretch = new Vector3(0.90f, 1.18f, 1f) * FaceSize;

        /// <summary>Under 1 inside the eye hole on that side. The holes droop outward, and one has broken wider than the other.</summary>
        static float EyeHole(float x, float y)
        {
            float wide = Mathf.Abs(x), out_ = wide - Face.EyeSpread, up = y - 0.1125f + out_ * 0.62f, big = x < 0f ? 1.16f : 1f;
            return Mathf.Pow(out_ / (0.0160f * big), 2f) + Mathf.Pow(up / ((up > 0f ? 0.0098f : 0.0125f) * big), 2f);
        }

        /// <summary>Under 1 inside the mouth, which is pulled down at both ends.</summary>
        static float MouthHole(float x, float y, float open) =>
            Mathf.Pow(x / (0.0170f - open * 0.002f), 2f) + Mathf.Pow((y - Face.MouthHeight + x * x * 26f - 0.002f + open * 0.008f) / (0.0042f + open * 0.0145f), 2f);

        /// <summary>A grieving face with nothing behind the holes.</summary>
        static Vector3 Weeping(Vector3 direction, float open, float lift)
        {
            Vector3 p = Face.Point(direction, 1f) + direction * lift;
            if (direction.z < 0.05f) return p;
            float x = p.x, y = p.y, wide = Mathf.Abs(x);
            float Bump(float cx, float cy, float sx, float sy) => Mathf.Exp(-(Mathf.Pow((wide - cx) / sx, 2f) + Mathf.Pow((y - cy) / sy, 2f)) * 0.5f);
            // Brows lifted in the middle, cheeks sunk, deep folds from the nose to the mouth.
            p.z += 0.0060f * Bump(0.013f, 0.141f, 0.007f, 0.006f) - 0.0040f * Bump(0.034f, 0.139f, 0.012f, 0.005f);
            p.z -= 0.0085f * Bump(0.037f, 0.068f, 0.011f, 0.017f) + 0.0032f * Bump(0.021f + (0.07f - y) * 0.25f, 0.058f, 0.0028f, 0.014f);
            float eye = 1f - Mathf.SmoothStep(0f, 1f, (EyeHole(x, y) - 0.72f) / 0.5f), mouth = 1f - Mathf.SmoothStep(0f, 1f, (MouthHole(x, y, open) - 0.72f) / 0.6f);
            p.z -= eye * 0.034f + mouth * (0.020f + open * 0.016f);
            return p;
        }

        /// <summary>The weeping face, or part of it. The holes are drawn in black so they stay empty in any light.</summary>
        static void WeepingFace(Part part, Slot skin, Vector3 at, Vector3 euler, Vector3 stretch, float open, int across, int down, Func<Vector3, bool> keep = null)
        {
            bool Black(Vector3 p) { float x = p.x / stretch.x, y = p.y / stretch.y; return p.z > 0f && (EyeHole(x, y) < 0.98f || MouthHole(x, y, open) < 0.98f); }
            Vector3 At(float u, float v)
            {
                if (v <= 0f || v >= 1f) u = 0.5f;
                return Vector3.Scale(Weeping(Face.Direction(Mathf.Lerp(0.10f, 0.90f, u), v), open, 0f), stretch);
            }
            Vector3 inside = Vector3.Scale(new Vector3(0f, 0.118f, 0f), stretch);
            part[skin].Place(at, euler).Surface(across, down, false, At, inside, p => p.z > -0.004f * stretch.z && !Black(p) && (keep == null || keep(p)));
            part[Slot.Pupil].Place(at, euler).Surface(across, down, false, At, inside, p => Black(p) && (keep == null || keep(p)));
            part[skin].ResetPlace();
            part[Slot.Pupil].ResetPlace();
        }

        void BuildHips()
        {
            // A cracked stone bridge from hip to hip, with the spine rising from its crown.
            Hips[Slot.Stone].Sweep(Curve.Through(13, new Vector3(-0.70f, -0.20f, 0f), new Vector3(-0.42f, 0.04f, 0f), new Vector3(0f, 0.16f, -0.04f), new Vector3(0.42f, 0.04f, 0f), new Vector3(0.70f, -0.20f, 0f)),
                Curve.Radii(13, V(0.26f, 0.30f), V(0.24f, 0.36f), V(0.30f, 0.38f), V(0.24f, 0.36f), V(0.26f, 0.30f)), Vector3.forward, 14, 0.6f);
            Hips[Slot.DarkMetal].Sweep(Curve.Through(11, new Vector3(-0.60f, -0.16f, 0.30f), new Vector3(0f, 0.12f, 0.36f), new Vector3(0.60f, -0.16f, 0.30f)), Curve.Radii(11, V(0.07f, 0.05f), V(0.09f, 0.05f), V(0.07f, 0.05f)), Vector3.up, 7, 0.8f);
            for (int s = -1; s <= 1; s += 2)
            {
                Hips[Slot.Stone].Blob(new Vector3(s * 0.62f, -0.10f, 0f), new Vector3(0.34f, 0.34f, 0.36f), 0.14f, 4 + s, 9, 14);
                // Pointed iliac wings, like the ends of a broken pew.
                Hips[Slot.Stone].Sweep(Curve.Through(8, new Vector3(s * 0.50f, 0.02f, 0.10f), new Vector3(s * 0.74f, 0.22f, 0.02f), new Vector3(s * 0.62f, s > 0 ? 0.42f : 0.30f, -0.10f)),
                    Curve.Radii(8, V(0.24f, 0.12f), V(0.22f, 0.09f), V(0.04f, 0.03f)), Vector3.forward, 9, 0.6f);
            }
            GothicCraft.ChainLinks(Hips[Slot.DarkMetal], new[] { new Vector3(-0.72f, 0.20f, 0.20f), new Vector3(-0.30f, -0.34f, 0.46f), new Vector3(0.24f, -0.30f, 0.46f), new Vector3(0.70f, 0.26f, 0.18f) }, 0.075f);
            GothicCraft.ChainLinks(Hips[Slot.DarkMetal], new[] { new Vector3(0.44f, 0.04f, 0.34f), new Vector3(0.46f, -0.60f, 0.42f), new Vector3(0.44f, -1.30f, 0.40f) }, 0.065f);

            // The skirts of its shroud, long and torn, on their own part so they can lag behind the walk.
            GothicCraft.PleatedDrape(shroud, new Vector3(0.05f, 0.02f, -0.34f), Vector3.left, Vector3.back, 1.15f, 1.75f, 2.7f, 6, 0.11f, 0.34f, 37, giltBorders: false);
            GothicCraft.PleatedDrape(shroud, new Vector3(-0.72f, 0.02f, -0.04f), Vector3.back, Vector3.left, 0.62f, 0.95f, 2.0f, 4, 0.08f, 0.18f, 23, giltBorders: false);
            Tatters(shroud, new Vector3(-0.46f, 0.0f, 0.34f), new Vector3(0.40f, 0.02f, 0.36f), Vector3.forward, 2.3f, 6, 0.30f);
            Tatters(shroud, new Vector3(0.80f, 0.04f, 0.18f), new Vector3(0.80f, 0.04f, -0.30f), Vector3.right, 1.5f, 3, 0.28f);
            Rags(shroud, new Vector3(0f, -0.10f, 0.20f), 0.55f, 9, 1.5f);
        }

        void BuildWaist()
        {
            // Too narrow for what it carries: a few stone vertebrae, and wet cords holding them together.
            for (int i = 0; i < 4; i++)
            {
                float y = 0.02f + i * 0.20f, size = 1f + (i == 1 ? -0.08f : i * 0.05f);
                Vertebra(Waist, new Vector3(i % 2 * 0.03f, y, -0.02f), new Vector3(0f, i * 7f - 8f, i % 2 * 5f - 2f), 0.20f * size, 0.13f);
            }
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.898f + 0.3f;
                Vector3 out_ = new Vector3(Mathf.Cos(a) * 0.24f, 0f, Mathf.Sin(a) * 0.20f);
                Waist[Slot.Flesh].Tube(Curve.Through(9, out_ * 1.5f + Vector3.down * 0.14f, out_ * 0.86f + Vector3.up * 0.28f, out_ * 1.6f + Vector3.up * 0.80f), Curve.Taper(9, 0.055f + i % 3 * 0.018f, 0.05f), 7, 0.3f, i);
            }
        }

        /// <summary>One bone of the spine, standing on Y with its long thorn pointing back.</summary>
        static void Vertebra(Part part, Vector3 at, Vector3 euler, float radius, float height)
        {
            Shape bone = part[Slot.OldBone].Place(at, euler);
            bone.Sweep(new[] { Vector3.down * height * 0.5f, Vector3.down * height * 0.32f, Vector3.zero, Vector3.up * height * 0.32f, Vector3.up * height * 0.5f },
                new[] { V(radius * 0.8f, radius * 0.72f), V(radius, radius * 0.9f), V(radius * 0.76f, radius * 0.7f), V(radius, radius * 0.9f), V(radius * 0.8f, radius * 0.72f) }, Vector3.right, 12, 2f);
            bone.Sweep(new[] { new Vector3(0f, 0f, -radius * 0.6f), new Vector3(0f, -height * 0.25f, -radius * 1.7f), new Vector3(0f, -height * 0.9f, -radius * 2.5f) },
                new[] { V(radius * 0.26f, height * 0.42f), V(radius * 0.18f, height * 0.36f), V(radius * 0.05f, height * 0.12f) }, Vector3.right, 7, 2f);
            for (int s = -1; s <= 1; s += 2)
                bone.Sweep(new[] { new Vector3(s * radius * 0.6f, 0f, -radius * 0.3f), new Vector3(s * radius * 1.3f, height * 0.15f, -radius * 0.6f), new Vector3(s * radius * 1.75f, -height * 0.1f, -radius * 0.95f) },
                    new[] { V(radius * 0.30f, height * 0.34f), V(radius * 0.20f, height * 0.26f), V(radius * 0.08f, height * 0.14f) }, Vector3.forward, 6, 2f);
            bone.ResetPlace();
        }

        void BuildNave()
        {
            bool Doorway(Vector3 p, float margin) => p.z > 0f && GothicCraft.InArch(p.x, p.y - CageMiddle.y, ArchHalfW, ArchBot, ArchSpring, ArchApex, margin);
            // A piece of the left side has fallen away. Whatever wears the building shows through it.
            bool Breach(Vector3 p)
            {
                float turn = Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg, dy = p.y - 1.46f, wide = (turn + 104f) / 34f;
                return wide * wide + dy * dy / 0.24f < 0.78f + (Noise.Value(turn * 0.13f + 40f, p.y * 5f) - 0.5f) * 1.1f;
            }
            Vector3 middle = new Vector3(0f, 1.2f, -0.2f);
            Chest[Slot.Flesh].Surface(30, 16, true, (u, v) => Shell(u * 360f, Mathf.Lerp(-0.08f, 2.46f, v), -0.13f + (Noise.Fbm(u * 24f, v * 9f, 3f, 3) - 0.5f) * 0.10f), middle, p => !Doorway(p, 0.10f), 4f, 2f);
            Chest[Slot.Stone].Surface(72, 36, true, (u, v) =>
            {
                float a = u * 360f, y = Mathf.Lerp(-0.10f, 2.51f, v), c = Mathf.Cos(a * Mathf.Deg2Rad), s = Mathf.Sin(a * Mathf.Deg2Rad);
                // Ribs that are half vault and half ribcage: they slope down toward the front.
                float rib = Mathf.Pow(Mathf.Abs(Mathf.Sin((y + c * 0.16f) * Mathf.PI * 2.6f)), 5f) * 0.075f * Mathf.Clamp01(Mathf.Abs(s) * 1.6f);
                float worn = (Noise.Fbm(s * 2.2f + 4f, y * 1.6f, c * 2.2f + 7f, 4) - 0.5f) * 0.15f;
                return Shell(a, y, 0.02f + rib + worn);
            }, middle, p => !Doorway(p, 0.07f) && !Breach(p), 4f, 2f);

            // Ribs across the breach.
            for (int r = 0; r < 4; r++)
            {
                float y = 1.08f + r * 0.21f;
                var path = new Vector3[8];
                for (int k = 0; k < 8; k++) path[k] = Shell(-Mathf.Lerp(62f, r == 1 ? 104f : 146f, k / 7f), y + k * 0.024f, 0.03f + Mathf.Sin(k / 7f * Mathf.PI) * 0.05f);
                Chest[Slot.OldBone].Tube(path, Curve.Taper(8, 0.050f, r == 1 ? 0.012f : 0.042f), 7);
            }
            Rubble(Chest, Shell(-104f, 0.92f, 0.02f), 0.14f, 0.13f, 6);

            // Below the last course the ribs carry on without the wall, and rags hang between them.
            for (int k = 0; k < 11; k++)
            {
                float turn = 48f + k * 26.4f, fall = 0.34f + (k * 7 % 5) * 0.09f;
                if (k == 5) continue;
                Vector3 top = Shell(turn, 0.34f, 0.03f), out_ = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                Chest[k % 3 == 0 ? Slot.Stone : Slot.OldBone].Tube(Curve.Through(8, top, top + new Vector3(out_.x * 0.05f, -fall * 0.6f, out_.z * 0.05f), top + new Vector3(-out_.x * 0.16f, -fall * 1.25f, -out_.z * 0.16f)), Curve.Taper(8, 0.066f, 0.012f), 7);
                Vector3 along = Vector3.Cross(Vector3.up, out_) * 0.16f;
                Tatters(Chest, top + Vector3.down * 0.10f - along, top + Vector3.down * 0.10f + along, out_, 0.75f, 1, 0.30f);
            }

            coals[Slot.Furnace].Blob(CageMiddle + new Vector3(0f, ArchBot + 0.03f, 0.48f), new Vector3(0.50f, 0.09f, 0.32f), 0.4f, 3, 7, 14);

            // Flying buttresses: bare stone ribs standing off its back, one of them snapped.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 3; k++)
                {
                    float turn = s * (112f + k * 23f);
                    bool snapped = s < 0 && k == 1;
                    Vector3 low = Shell(turn, 0.30f, 0.04f), high = Shell(turn, 1.98f, 0.0f), away = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                    Vector3 knee = Shell(turn, 1.08f, 0.40f + k * 0.05f), peak = Shell(turn, 1.72f, 0.30f + k * 0.05f);
                    Vector3[] arc = Curve.Through(12, low, Vector3.Lerp(low, knee, 0.55f) + away * 0.14f, knee, peak, high);
                    if (snapped) Array.Resize(ref arc, 7);
                    Chest[Slot.Stone].Sweep(arc, Curve.Radii(arc.Length, V(0.075f, 0.13f), V(0.060f, 0.10f), V(0.070f, 0.12f)), Vector3.Cross(Vector3.up, away), 7, 0.7f);
                    if (!snapped)
                        Chest[Slot.Stone].Sweep(new[] { peak + Vector3.down * 0.08f, peak + away * 0.05f + Vector3.up * 0.24f, peak + away * 0.09f + Vector3.up * (0.46f + k * 0.08f) }, new[] { V(0.075f, 0.075f), V(0.060f, 0.060f), V(0.006f, 0.006f) }, away, 5, 0.7f);
                }

            // The spine shows between them, up the whole back and over the hunch to the neck.
            for (int i = 0; i < 9; i++)
            {
                float y = 0.10f + i * 0.265f;
                Vector3 at = Shell(180f, y, 0.02f), next = Shell(180f, y + 0.1f, 0.02f);
                float lean = Mathf.Atan2(next.z - at.z, next.y - at.y) * Mathf.Rad2Deg;
                Vertebra(Chest, at, new Vector3(lean, rng.Signed() * 4f, rng.Signed() * 5f), 0.17f + Mathf.Sin(i * 0.35f) * 0.05f, 0.19f);
            }

            // Faces in the stone, all sizes, all turned the wrong way.
            WeepingFace(Chest, Slot.OldBone, Shell(52f, 1.40f, -0.16f), new Vector3(-8f, 48f, 22f), new Vector3(1.9f, 2.5f, 2.1f), 1f, 34, 30);
            WeepingFace(Chest, Slot.Stone, Shell(-47f, 0.58f, -0.13f), new Vector3(10f, -44f, -160f), new Vector3(1.5f, 1.9f, 1.8f), 0.7f, 30, 26);
            WeepingFace(Chest, Slot.OldBone, Shell(-38f, 1.62f, -0.14f), new Vector3(-14f, -34f, -14f), new Vector3(1.3f, 1.7f, 1.6f), 0.2f, 30, 26);
            WeepingFace(Chest, Slot.Stone, Shell(76f, 0.62f, -0.12f), new Vector3(4f, 78f, 74f), new Vector3(1.3f, 1.7f, 1.6f), 1f, 28, 24);
            WeepingFace(Chest, Slot.OldBone, Shell(152f, 1.34f, -0.12f), new Vector3(6f, 152f, -30f), new Vector3(1.6f, 2.1f, 1.9f), 0.8f, 30, 26);

            // A ragged mantle over the high shoulders, longer on the left. It has its own part so that it hangs down when the body bends.
            Vector3 pin = mantle.RestPosition;
            GothicCraft.PleatedDrape(mantle, new Vector3(-0.86f, 2.16f, -0.62f) - pin, new Vector3(0.2f, 0f, 1f), new Vector3(-1f, 0.1f, -0.1f), 1.15f, 1.5f, 2.35f, 5, 0.09f, 0.26f, 51, giltBorders: false);
            GothicCraft.PleatedDrape(mantle, new Vector3(0.86f, 2.18f, -0.86f) - pin, new Vector3(-0.4f, 0f, 1f), new Vector3(1f, 0.1f, -0.4f), 0.80f, 0.95f, 1.35f, 4, 0.08f, 0.20f, 58, giltBorders: false);
            Tatters(mantle, new Vector3(-0.62f, 2.04f, 0.42f) - pin, new Vector3(-0.98f, 1.96f, 0.10f) - pin, new Vector3(-0.3f, 0f, 0.9f), 1.3f, 3, 0.30f);
            Tatters(mantle, new Vector3(0.46f, 2.02f, 0.46f) - pin, new Vector3(0.94f, 1.98f, 0.20f) - pin, new Vector3(0.3f, 0f, 0.9f), 0.8f, 3, 0.24f);
            GothicCraft.ChainLinks(mantle[Slot.DarkMetal], new[] { new Vector3(-0.90f, 2.02f, 0.30f) - pin, new Vector3(-0.98f, 1.10f, 0.86f) - pin, new Vector3(-0.72f, 0.28f, 0.92f) - pin }, 0.110f);
            GothicCraft.ChainLinks(mantle[Slot.DarkMetal], new[] { new Vector3(0.88f, 2.10f, 0.20f) - pin, new Vector3(0.92f, 1.20f, 0.90f) - pin, new Vector3(0.96f, -0.30f, 0.80f) - pin }, 0.105f);
            GothicCraft.ChainLinks(mantle[Slot.DarkMetal], new[] { new Vector3(1.04f, 1.96f, -0.90f) - pin, new Vector3(1.12f, 0.90f, -1.10f) - pin, new Vector3(1.04f, -0.55f, -1.00f) - pin }, 0.105f);
            Rags(Chest, new Vector3(0f, 0.10f, -0.50f), 0.6f, 9, 1.1f);

            // The root of the neck, and a broken collar where a head of stone used to sit.
            Chest[Slot.Flesh].Sweep(Curve.Through(7, new Vector3(0f, 1.62f, -0.10f), new Vector3(-0.02f, 1.86f, 0.16f), NeckBase + new Vector3(0f, 0.08f, 0.12f)), Curve.Radii(7, V(0.52f, 0.40f), V(0.38f, 0.32f), V(0.22f, 0.20f)), Vector3.right, 14, 1.1f);
            for (int i = 0; i < 9; i++)
            {
                float a = Mathf.Lerp(-118f, 118f, i / 8f) * Mathf.Deg2Rad, tall = i == 2 || i == 6 ? 0.14f : rng.Range(0.26f, 0.46f);
                Vector3 out_ = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)), at = new Vector3(0f, 1.90f, 0.10f) + new Vector3(out_.x * 0.60f, -Mathf.Clamp01(out_.z) * 0.10f, out_.z * 0.52f);
                Chest[Slot.Stone].Place(at + out_ * 0.05f, new Vector3(out_.z * 24f, a * Mathf.Rad2Deg * 0.2f, -out_.x * 24f)).Box(Vector3.zero, new Vector3(0.22f, tall, 0.18f), 0.55f);
            }
            Chest[Slot.Stone].ResetPlace();
        }

        void BuildCage()
        {
            Vector3 On(float x, float y, float lift) => CageMiddle + new Vector3(x, y, ShellFace(x, y) + lift);
            // A black apse behind the sprite, so that the flame stands out against nothing.
            Chest[Slot.Shroud].Surface(20, 12, false, (u, v) =>
            {
                float x = Mathf.Sin((u - 0.5f) * Mathf.PI) * ArchHalfW * 1.12f, y = Mathf.Lerp(ArchBot - 0.06f, GothicCraft.ArchTop(x, ArchHalfW * 1.12f, ArchSpring, ArchApex + 0.06f), v);
                return On(x, y, -0.10f - Mathf.Cos((u - 0.5f) * Mathf.PI) * Mathf.Sin(Mathf.Lerp(0.18f, 0.82f, v) * Mathf.PI) * 1.0f);
            }, CageMiddle + Vector3.back * 5f, null, 2f, 2f);
            Chest[Slot.Stone].Surface(28, 3, false, (u, v) =>
            {
                Vector2 p = GothicCraft.ArchOutline(u, ArchHalfW, ArchBot, ArchSpring, ArchApex);
                return On(p.x, p.y, Mathf.Lerp(-0.50f, 0.10f, v));
            }, CageMiddle + Vector3.forward * 0.6f, null, 3f, 0.6f);
            // Three orders of stone, each set further out, like the west door of a church.
            GothicCraft.PointedArch(Chest[Slot.Stone], CageMiddle, ArchHalfW * 1.05f, ArchBot, ArchSpring, ArchApex + 0.05f, ShellFace, 0.10f, V(0.075f, 0.085f), 26, 8);
            GothicCraft.PointedArch(Chest[Slot.Gilt], CageMiddle, ArchHalfW * 1.17f, ArchBot, ArchSpring, ArchApex + 0.14f, ShellFace, 0.13f, V(0.030f, 0.035f), 26, 6);
            GothicCraft.PointedArch(Chest[Slot.Stone], CageMiddle, ArchHalfW * 1.30f, ArchBot - 0.04f, ArchSpring, ArchApex + 0.26f, ShellFace, 0.10f, V(0.095f, 0.11f), 28, 8);
            Chest[Slot.Stone].Sweep(Curve.Through(9, On(-ArchHalfW * 1.34f, ArchBot - 0.05f, 0.06f), On(0f, ArchBot - 0.05f, 0.12f), On(ArchHalfW * 1.34f, ArchBot - 0.05f, 0.06f)), Curve.Radii(9, V(0.12f, 0.12f), V(0.13f, 0.14f), V(0.12f, 0.12f)), Vector3.up, 8, 0.8f);
            // Rib ends close over the door like fingers.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                {
                    float y = -0.50f + k * 0.30f, reach = k == 2 && s > 0 ? 0.95f : 0.64f - k * 0.02f;
                    Chest[Slot.OldBone].Tube(Curve.Through(8, On(s * 0.98f, y + 0.12f, 0.06f), On(s * 0.80f, y + 0.02f, 0.22f), On(s * reach, y - 0.05f, 0.17f)), Curve.Taper(8, 0.052f, 0.014f), 7);
                }

            // Thin iron, bent outward from the inside. The middle stays open so the sprite can be seen.
            float[] bars = { -0.74f, -0.40f, 0.40f, 0.74f };
            for (int i = 0; i < bars.Length; i++)
            {
                float x = bars[i] * ArchHalfW, top = GothicCraft.ArchTop(x, ArchHalfW, ArchSpring, ArchApex), bow = i == 2 ? 0.30f : i == 1 ? 0.17f : 0.07f, lean = i == 2 ? 0.09f : i == 1 ? -0.04f : 0f;
                (i == 1 || i == 2 ? cageBars : Chest)[Slot.DarkMetal].Tube(Curve.Through(11, On(x, ArchBot, 0.03f), On(x + lean, Mathf.Lerp(ArchBot, top, 0.36f), bow), On(x + lean, Mathf.Lerp(ArchBot, top, 0.66f), bow * 0.8f), On(x, top, 0.03f)), Curve.Taper(11, 0.030f, 0.027f), 7);
            }
            Chest[Slot.DarkMetal].Sweep(Curve.Through(9, On(-ArchHalfW, -0.42f, 0.04f), On(0f, -0.44f, 0.15f), On(ArchHalfW, -0.42f, 0.04f)), Curve.Radii(9, V(0.036f, 0.022f), V(0.036f, 0.022f)), Vector3.up, 6, 0.8f);
            GothicCraft.ChainLinks(Chest[Slot.OldBrass], new[] { On(-0.80f, 0.02f, 0.12f), On(-0.36f, -0.42f, 0.20f), On(0.04f, -0.54f, 0.22f), On(0.42f, -0.40f, 0.20f), On(0.80f, 0.10f, 0.12f) }, 0.066f);
            Chest[Slot.DarkMetal].Box(On(0.04f, -0.62f, 0.23f), new Vector3(0.20f, 0.22f, 0.10f), 0.9f);
        }

        void BuildBelfryAndOrgan()
        {
            // The case the pipes stand in, grown into the hunch.
            Chest[Slot.Stone].Sweep(Curve.Through(9, new Vector3(-0.92f, 1.56f, -1.20f), new Vector3(-0.05f, 1.72f, -1.48f), new Vector3(0.80f, 1.60f, -1.20f)), Curve.Radii(9, V(0.24f, 0.24f), V(0.34f, 0.32f), V(0.24f, 0.24f)), Vector3.up, 12, 0.6f);
            var pipes = new (Vector3 foot, Vector3 top, float r)[]
            {
                (new Vector3(-0.54f, 1.62f, -1.40f), Vents[0], 0.135f),
                (new Vector3(0.44f, 1.62f, -1.40f), Vents[1], 0.135f),
                (new Vector3(-0.24f, 1.66f, -1.46f), Vents[2], 0.155f),
                (new Vector3(0.12f, 1.66f, -1.46f), Vents[3], 0.155f),
                (new Vector3(-0.04f, 1.56f, -1.72f), Vents[4], 0.140f),
                (new Vector3(-0.80f, 1.52f, -1.30f), new Vector3(-0.98f, 2.72f, -1.56f), 0.110f),
                (new Vector3(-0.38f, 1.54f, -1.66f), new Vector3(-0.46f, 2.86f, -1.96f), 0.110f),
                (new Vector3(0.32f, 1.54f, -1.64f), new Vector3(0.44f, 2.40f, -1.90f), 0.110f),
                (new Vector3(0.68f, 1.56f, -1.30f), new Vector3(0.92f, 2.30f, -1.62f), 0.105f)
            };
            foreach (var p in pipes) GothicCraft.OrganPipe(Chest, p.foot, p.top, p.r, new Vector3(p.top.x * 0.25f, 0f, -1f), rng);
            Chest[Slot.DarkMetal].Sweep(Curve.Through(7, new Vector3(-0.98f, 2.10f, -1.52f), new Vector3(-0.05f, 2.22f, -1.92f), new Vector3(0.88f, 2.02f, -1.50f)), Curve.Radii(7, V(0.05f, 0.035f), V(0.05f, 0.035f)), Vector3.up, 7, 0.8f);

            // What is left of the belfry, leaning over the right shoulder. The left one is a stump.
            Vector3 foot = new Vector3(0.80f, 2.02f, -0.62f);
            var tilt = new Vector3(-13f, 12f, -11f);
            Frame tower = Frame.At(foot, tilt);
            void Block(Vector3 at, Vector3 size, float taper) => Chest[Slot.Stone].Place(tower.Point(at), tilt).Box(Vector3.zero, size, taper);
            Block(new Vector3(0f, -0.05f, 0f), new Vector3(0.74f, 0.62f, 0.74f), 0.90f);
            Block(new Vector3(0f, 0.30f, 0f), new Vector3(0.78f, 0.09f, 0.78f), 0.92f);
            float[] posts = { 0.98f, 0.92f, 0.98f, 0.50f };
            for (int k = 0; k < 4; k++)
            {
                float x = (k & 1) == 0 ? -0.27f : 0.27f, z = (k & 2) == 0 ? 0.27f : -0.27f;
                Block(new Vector3(x, 0.30f + posts[k] * 0.5f, z), new Vector3(0.15f, posts[k], 0.15f), 0.86f);
                if (k < 3) Block(new Vector3(x, 0.30f + posts[k] + 0.16f, z), new Vector3(0.14f, 0.34f - k * 0.06f, 0.14f), 0.08f);
            }
            for (int side = 0; side < 3; side++)
            {
                float turn = side * 90f - 90f;
                var arch = new Vector3[13];
                for (int i = 0; i < 13; i++)
                {
                    Vector2 p = GothicCraft.ArchOutline(Mathf.Lerp(0.16f, 0.84f, i / 12f), 0.22f, 0.30f, 0.82f, 1.20f);
                    arch[i] = tower.Point(Frame.At(Vector3.zero, new Vector3(0f, turn, 0f)).Point(new Vector3(p.x, p.y, 0.27f)));
                }
                Chest[Slot.Stone].Sweep(arch, Curve.Radii(13, V(0.055f, 0.055f), V(0.055f, 0.055f)), Vector3.up, 6, 1f);
            }
            Block(new Vector3(-0.06f, 1.30f, 0.10f), new Vector3(0.66f, 0.10f, 0.50f), 0.85f);
            Block(new Vector3(-0.12f, 1.52f, 0.14f), new Vector3(0.40f, 0.44f, 0.34f), 0.10f);
            Chest[Slot.Stone].ResetPlace();
            // A small bell still hangs in it.
            Chest[Slot.OldBrass].Place(tower.Point(new Vector3(0f, 0.68f, 0f)), new Vector3(-22f, 0f, 4f)).Lathe(12, false, V(0.17f, -0.02f), V(0.13f, 0.08f), V(0.10f, 0.24f), V(0.05f, 0.32f), V(0.02f, 0.40f));
            Chest[Slot.OldBrass].ResetPlace();
            Rubble(Chest, tower.Point(new Vector3(0.18f, 0.36f, -0.24f)), 0.12f, 0.13f, 5);
            GothicCraft.LancetWindow(Chest, tower.Point(new Vector3(0.40f, -0.02f, 0f)), tower.X, tower.Y, 0.11f, 0.24f, 0.035f);
            GothicCraft.LancetWindow(Chest, Shell(112f, 1.02f, 0.05f), new Vector3(1f, 0f, -0.4f), Vector3.up, 0.13f, 0.34f, 0.045f);

            GothicCraft.LancetWindow(Chest, Shell(-152f, 1.02f, 0.05f), new Vector3(-0.45f, 0f, -1f), Vector3.up, 0.12f, 0.30f, 0.045f);

            Vector3 stump = new Vector3(-0.74f, 2.06f, -0.66f);
            Chest[Slot.Stone].Place(stump, new Vector3(-10f, -14f, 13f)).Box(Vector3.zero, new Vector3(0.62f, 0.50f, 0.62f), 0.90f);
            for (int k = 0; k < 5; k++)
                Chest[Slot.Stone].Place(stump + new Vector3(rng.Signed() * 0.22f - 0.04f, 0.28f, rng.Signed() * 0.22f), new Vector3(rng.Signed() * 14f - 8f, rng.Next() * 90f, rng.Signed() * 14f + 12f)).Box(Vector3.zero, new Vector3(0.20f, rng.Range(0.20f, 0.58f), 0.18f), 0.6f);
            Chest[Slot.Stone].ResetPlace();
            GothicCraft.CandleCluster(Chest, stump + new Vector3(-0.12f, 0.26f, 0.22f), 0.60f, 4, rng);
            GothicCraft.ChainLinks(Chest[Slot.DarkMetal], new[] { tower.Point(new Vector3(-0.30f, 1.10f, 0.26f)), new Vector3(0.02f, 2.44f, -0.52f), stump + new Vector3(0.20f, 0.20f, 0f) }, 0.070f);
        }

        /// <summary>A quarter of the neck, running along Z. The cords are longer than the bones so that it can stretch.</summary>
        void BuildNeck(int i)
        {
            Part part = Neck[i] = Add("Neck " + (i + 1), Chest, NeckBase + new Vector3(0f, 0.1f, 0.4f * i));
            float size = 1f - i * 0.05f;
            for (int k = 0; k < 2; k++) Vertebra(part, new Vector3((k - 0.5f) * 0.03f, 0f, 0.14f + k * 0.29f), new Vector3(90f, rng.Signed() * 5f, 0f), 0.185f * size, 0.20f);
            for (int c = 0; c < 5; c++)
            {
                float a = (c * 72f - 90f) * Mathf.Deg2Rad;
                Vector3 out_ = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (0.150f * size);
                part[Slot.Flesh].Tube(Curve.Through(7, out_ * 1.1f + Vector3.back * 0.14f, out_ * 0.72f + Vector3.forward * 0.28f, out_ * 1.1f + Vector3.forward * 0.78f), Curve.Taper(7, 0.070f, 0.064f), 7, 0.25f, c + i * 7);
            }
            if (i == 1) Tatters(part, new Vector3(0.06f, -0.10f, 0.05f), new Vector3(-0.06f, -0.12f, 0.50f), Vector3.right, 0.95f, 3, 0.20f);
            if (i == 2) GothicCraft.ChainLinks(part[Slot.DarkMetal], new[] { new Vector3(-0.17f, 0.06f, 0.1f), new Vector3(-0.10f, -0.62f, 0.3f), new Vector3(0.16f, 0.04f, 0.42f) }, 0.055f);
            Rags(part, new Vector3(0f, -0.10f, 0.25f), 0.14f, 3, 0.8f);
        }

        /// <summary>A point on the front of the mask, in head space.</summary>
        static Vector3 OnMask(float x, float y, float lift)
        {
            float nx = x / 0.0735f, ny = (y - 0.118f) / 0.118f;
            var direction = new Vector3(nx, ny, Mathf.Sqrt(Mathf.Max(0.03f, 1f - nx * nx - ny * ny))).normalized;
            return FaceAt + Vector3.Scale(Weeping(direction, 0f, lift), FaceStretch);
        }

        /// <summary>How far the front edge of the cowl is broken back at this place on its arch, -1 at its left foot to 1 at its right.</summary>
        static float EdgeLoss(float s) => 0.34f * Mathf.Exp(-Mathf.Pow((s + 0.36f) / 0.15f, 2f)) + 0.12f * Mathf.Exp(-Mathf.Pow((s - 0.62f) / 0.08f, 2f)) + (Noise.Fbm(s * 7f + 9f, 3f, 5f, 3) - 0.5f) * 0.14f;

        static Vector3 CowlPoint(float u, float v, float lift)
        {
            float s = u * 2f - 1f, abs = Mathf.Abs(s), angle = s * Mathf.PI * 0.68f, open = Mathf.Lerp(0.36f, 1f, Mathf.Pow(v, 0.55f));
            float peak = Mathf.Pow(1f - abs, 1.7f) * Mathf.Lerp(0.02f, 0.36f, v), rib = Mathf.Pow(Mathf.Abs(Mathf.Sin(v * Mathf.PI * 4.5f)), 6f) * 0.045f;
            open *= 1f - 0.14f * Mathf.SmoothStep(0f, 1f, (v - 0.66f) / 0.34f);
            float r = open + (lift + (lift >= 0f ? rib : 0f)) / 0.7f;
            return new Vector3(Mathf.Sin(angle) * 0.66f * r, 0.98f + Mathf.Cos(angle) * 0.80f * r + peak - (1f - v) * 0.04f, Mathf.Lerp(-0.66f, Mathf.Lerp(1.12f, 0.46f, Mathf.Pow(abs, 1.5f)) - EdgeLoss(s), v));
        }

        void BuildCowl()
        {
            Vector3 middle = new Vector3(0f, 0.95f, 0.2f);
            Head[Slot.Stone].Surface(44, 18, false, (u, v) => CowlPoint(u, v, 0.03f + (Noise.Fbm(u * 9f, v * 6f, 2f, 3) - 0.5f) * 0.07f), middle, null, 2.2f, 1.4f);
            // The inside is lined in black cloth, so the face sits in the dark.
            Head[Slot.Shroud].Surface(30, 10, false, (u, v) => CowlPoint(u, v * 0.985f, -0.05f), new Vector3(0f, 6f, 0.2f), null, 2f, 2f);
            var rim = new Vector3[29];
            for (int i = 0; i < 29; i++) rim[i] = CowlPoint(i / 28f, 1f, 0f);
            Head[Slot.Stone].Sweep(rim, Curve.Radii(29, V(0.055f, 0.06f), V(0.070f, 0.085f), V(0.055f, 0.06f)), Vector3.forward, 8, 0.8f);
            for (int i = 0; i < 29; i++) rim[i] = CowlPoint(i / 28f, 0.84f, 0.06f);
            Head[Slot.Stone].Sweep(rim, Curve.Radii(29, V(0.045f, 0.04f), V(0.05f, 0.05f), V(0.045f, 0.04f)), Vector3.forward, 7, 0.8f);
            // A roof ridge of broken pinnacles.
            for (int k = 0; k < 5; k++)
            {
                Vector3 at = CowlPoint(0.5f, 0.26f + k * 0.17f, 0.02f);
                float tall = k == 1 || k == 4 ? 0.12f : 0.34f - k * 0.03f;
                Head[Slot.Stone].Place(at + Vector3.up * tall * 0.4f, new Vector3(-16f - k * 3f, 0f, rng.Signed() * 9f)).Box(Vector3.zero, new Vector3(0.12f, tall, 0.13f), tall < 0.2f ? 0.7f : 0.12f);
            }
            Head[Slot.Stone].ResetPlace();
            WeepingFace(Head, Slot.Stone, CowlPoint(0.80f, 0.56f, -0.09f), new Vector3(-6f, 82f, -18f), new Vector3(1.4f, 1.8f, 1.7f), 1f, 28, 24);

            // Shroud hanging out of the cowl on both sides and trailing far below the chin, with a torn veil over one eye.
            Tatters(Head, new Vector3(-0.60f, 0.70f, -0.20f), new Vector3(-0.60f, 0.66f, 0.40f), Vector3.left, 1.35f, 5, 0.34f);
            Tatters(Head, new Vector3(0.60f, 0.70f, -0.20f), new Vector3(0.60f, 0.66f, 0.36f), Vector3.right, 0.95f, 4, 0.32f);
            Tatters(Head, new Vector3(-0.52f, 1.42f, 0.62f), new Vector3(-0.22f, 1.80f, 0.98f), Vector3.forward, 1.25f, 3, 0.20f);
            Tatters(Head, new Vector3(0.30f, 1.74f, 0.96f), new Vector3(0.56f, 1.34f, 0.60f), Vector3.forward, 0.62f, 3, 0.15f);
            GothicCraft.ChainLinks(Head[Slot.DarkMetal], new[] { new Vector3(0.60f, 0.72f, 0.34f), new Vector3(0.54f, 0.20f, 0.36f), new Vector3(0.55f, -0.32f, 0.32f) }, 0.050f);

            // The throat is bare: a harp of cords from the jaw to the neck, with the heat coming up between them.
            for (int k = 0; k < 9; k++)
            {
                float x = (k - 4) * 0.040f, slack = 0.05f * Mathf.Sin(k * 2.3f);
                Head[k % 4 == 1 ? Slot.OldBone : Slot.Flesh].Tube(Curve.Through(12, new Vector3(x * 1.1f, 0.44f, 0.36f - x * x * 4f), new Vector3(x * 1.25f, 0.20f + slack, 0.24f - x * x * 3f), new Vector3(x, 0.26f + slack, -0.04f), new Vector3(x * 0.7f, 0.82f, -0.44f)), Curve.Taper(12, 0.019f + k % 3 * 0.005f, 0.034f), 6, 0.2f, k);
            }
            for (int k = 0; k < 3; k++)
                Throat[Slot.Furnace].Tube(Curve.Through(9, new Vector3((k - 1) * 0.07f, 0.48f, 0.27f), new Vector3((k - 1) * 0.08f, 0.29f, 0.17f), new Vector3((k - 1) * 0.05f, 0.42f, -0.10f)), new[] { 0.004f, 0.022f, 0.034f, 0.030f, 0.036f, 0.028f, 0.026f, 0.016f, 0.004f }, 7, 0.4f, k);
            Throat[Slot.Furnace].Blob(new Vector3(0f, 0.90f, 0.00f), new Vector3(0.20f, 0.40f, 0.09f), 0.35f, 6, 9, 14);
        }

        /// <summary>What the mask is for: it hides a choir of smaller faces, all with their mouths open.</summary>
        void BuildInside()
        {
            Head[Slot.Flesh].Surface(26, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Mathf.Lerp(0.02f, 1f, v), fold = (Noise.Fbm(Mathf.Cos(a) * 2f + 4f, r * 5f, Mathf.Sin(a) * 2f + 4f, 3) - 0.5f) * 0.16f;
                return new Vector3(Mathf.Cos(a) * r * 0.33f, 1.02f + Mathf.Sin(a) * r * 0.62f, -0.12f + r * r * 0.16f + fold * 0.6f);
            }, new Vector3(0f, 1f, 5f), null, 3f, 2f);
            var choir = new (Vector3 at, Vector3 turn, float size, float open)[]
            {
                (new Vector3(-0.03f, 0.74f, 0.17f), new Vector3(-4f, 3f, 7f), 2.1f, 1f),
                (new Vector3(-0.155f, 0.96f, 0.10f), new Vector3(-8f, -16f, 16f), 1.8f, 1f),
                (new Vector3(0.150f, 0.92f, 0.10f), new Vector3(-6f, 14f, -12f), 1.9f, 0.9f),
                (new Vector3(-0.02f, 1.17f, 0.12f), new Vector3(-14f, -4f, -5f), 1.8f, 1f),
                (new Vector3(-0.115f, 0.60f, 0.09f), new Vector3(6f, -14f, 24f), 1.3f, 1f),
                (new Vector3(0.115f, 0.58f, 0.09f), new Vector3(6f, 14f, -22f), 1.3f, 1f),
                (new Vector3(-0.11f, 1.54f, 0.08f), new Vector3(-10f, -10f, 160f), 1.2f, 0.7f)
            };
            foreach (var one in choir) WeepingFace(Head, Slot.OldBone, one.at, one.turn, new Vector3(0.92f, 1.12f, 1.05f) * one.size, one.open, 24, 22);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f + 0.2f;
                Head[Slot.Flesh].Tube(Curve.Through(7, new Vector3(Mathf.Cos(a) * 0.29f, 1.02f + Mathf.Sin(a) * 0.55f, 0.06f), new Vector3(Mathf.Cos(a + 0.2f) * 0.21f, 1.0f + Mathf.Sin(a + 0.2f) * 0.42f, 0.15f), new Vector3(Mathf.Cos(a + 0.5f) * 0.10f, 0.98f + Mathf.Sin(a + 0.5f) * 0.26f, 0.12f)), Curve.Taper(7, 0.034f, 0.014f), 6, 0.2f, i);
            }
        }

        void BuildMask()
        {
            Vector3 s = FaceStretch;
            float Seam(float y) => 0.0040f * Mathf.Sin(y * 70f) + (Noise.Value(y * 160f, 3f) - 0.5f) * 0.0050f;
            float Lip(float x) => Face.MouthHeight - x * x * 26f + 0.002f;
            // A shard has dropped out of the brow.
            bool Gone(float x, float y)
            {
                float dx = (x - 0.029f) / 0.0165f, dy = (y - 0.168f) / 0.0195f, a = Mathf.Atan2(dy, dx);
                return dx * dx + dy * dy < 0.72f + 0.42f * Mathf.Abs(Mathf.Sin(a * 2.5f + 0.6f));
            }
            for (int k = 0; k < 3; k++)
            {
                Part part = k == 0 ? maskLeft : k == 1 ? maskRight : Jaw;
                Vector3 at = FaceAt - part.RestPosition;
                int which = k;
                bool Keep(Vector3 p)
                {
                    float x = p.x / s.x, y = p.y / s.y;
                    if (p.z < 0.004f * s.z || y < 0.004f || Gone(x, y)) return false;
                    bool low = y < Lip(x);
                    return which == 2 ? low : !low && x < Seam(y) == (which == 0);
                }
                WeepingFace(part, Slot.OldBone, at, Vector3.zero, s, 0f, 94, 80, Keep);
                part[Slot.Shroud].Place(at).Surface(34, 30, false, (u, v) => Vector3.Scale(Weeping(Face.Direction(Mathf.Lerp(0.12f, 0.88f, u), Mathf.Clamp(v, 0.01f, 0.99f)), 0f, -0.0065f), s), new Vector3(0f, 0.118f * s.y, 4f), Keep);
                part[Slot.Shroud].ResetPlace();
            }

            void Line(Part part, Slot slot, float thick, float thin, float lift, params Vector2[] way)
            {
                var keys = new Vector3[way.Length];
                for (int i = 0; i < way.Length; i++) keys[i] = OnMask(way[i].x, way[i].y, lift) - part.RestPosition;
                int count = way.Length * 4;
                part[slot].Tube(Curve.Through(count, keys), Curve.Taper(count, thick, thin), 5);
            }
            Line(maskLeft, Slot.Pupil, 0.010f, 0.003f, -0.0008f, V(-0.036f, 0.121f), V(-0.031f, 0.143f), V(-0.041f, 0.160f), V(-0.030f, 0.184f), V(-0.035f, 0.205f));
            Line(maskLeft, Slot.Pupil, 0.006f, 0.002f, -0.0006f, V(-0.041f, 0.160f), V(-0.052f, 0.166f), V(-0.058f, 0.158f));
            Line(maskLeft, Slot.Pupil, 0.007f, 0.002f, -0.0006f, V(-0.046f, 0.098f), V(-0.050f, 0.082f), V(-0.041f, 0.070f), V(-0.045f, 0.056f));
            Line(maskRight, Slot.Pupil, 0.010f, 0.003f, -0.0008f, V(0.030f, 0.152f), V(0.022f, 0.138f), V(0.027f, 0.122f));
            Line(maskRight, Slot.Pupil, 0.008f, 0.002f, -0.0006f, V(0.044f, 0.170f), V(0.054f, 0.150f), V(0.052f, 0.128f), V(0.061f, 0.112f));
            Line(maskRight, Slot.Pupil, 0.006f, 0.002f, -0.0006f, V(0.010f, 0.078f), V(0.022f, 0.074f), V(0.028f, 0.060f));
            Line(Jaw, Slot.Pupil, 0.008f, 0.003f, -0.0006f, V(0.006f, 0.036f), V(0.013f, 0.026f), V(0.008f, 0.012f));

            // Black tears that have run for a very long time, over the cheeks, past the mouth and off the chin.
            for (int side = -1; side <= 1; side += 2)
            {
                Part door = side < 0 ? maskLeft : maskRight;
                Line(door, Slot.Pupil, 0.030f, 0.013f, 0.0004f, V(side * 0.0290f, 0.104f), V(side * 0.0300f, 0.092f), V(side * 0.0272f, 0.078f), V(side * 0.0285f, 0.062f), V(side * 0.0262f, 0.046f), V(side * 0.0270f, 0.034f));
                if (side < 0) Line(door, Slot.Pupil, 0.016f, 0.004f, 0.0002f, V(-0.0225f, 0.106f), V(-0.0215f, 0.094f), V(-0.0235f, 0.080f), V(-0.0225f, 0.071f));
                Line(door, Slot.Pupil, 0.015f, 0.004f, 0.0002f, V(side * 0.0400f, 0.102f), V(side * 0.0425f, 0.090f), V(side * 0.0405f, 0.076f), V(side * 0.0430f, side < 0 ? 0.050f : 0.066f));
                Line(Jaw, Slot.Pupil, 0.013f, 0.011f, 0.0003f, V(side * 0.0268f, 0.026f), V(side * 0.0255f, 0.017f), V(side * 0.022f, 0.008f));
                Vector3 chin = OnMask(side * 0.022f, 0.008f, 0f) - Jaw.RestPosition;
                float fall = side < 0 ? 0.62f : 0.34f;
                Jaw[Slot.Pupil].Tube(Curve.Through(7, chin, chin + new Vector3(0.01f, -fall * 0.5f, 0.01f), chin + new Vector3(-0.01f, -fall, 0f)), new[] { 0.011f, 0.007f, 0.005f, 0.004f, 0.005f, 0.009f, 0.003f }, 5);
                // Small flat teeth down the inside of each half: the whole face is a mouth.
                for (int t = 0; t < 10; t++)
                {
                    float y = 0.060f + t * 0.0145f;
                    Vector3 root = FaceAt + Vector3.Scale(new Vector3(side * 0.010f, y, 0.068f - Mathf.Pow((y - 0.10f) / 0.13f, 2f) * 0.034f), s) - door.RestPosition;
                    door[Slot.OldBone].Sweep(new[] { root + new Vector3(side * 0.05f, 0f, 0f), root, root + new Vector3(-side * rng.Range(0.035f, 0.055f), rng.Signed() * 0.008f, -0.012f) }, new[] { V(0.020f, 0.032f), V(0.018f, 0.032f), V(0.008f, 0.024f) }, Vector3.forward, 6, 3f);
                }
                door[Slot.Flesh].Tube(Curve.Through(9, FaceAt + Vector3.Scale(new Vector3(side * 0.020f, 0.056f, 0.058f), s) - door.RestPosition, FaceAt + Vector3.Scale(new Vector3(side * 0.021f, 0.12f, 0.066f), s) - door.RestPosition, FaceAt + Vector3.Scale(new Vector3(side * 0.018f, 0.196f, 0.042f), s) - door.RestPosition), Curve.Taper(9, 0.036f, 0.026f), 7, 0.3f, side + 4);
            }
            for (int t = 0; t < 9; t++)
            {
                float x = (t - 4) * 0.0062f;
                Vector3 root = FaceAt + Vector3.Scale(new Vector3(x, 0.030f, 0.078f - x * x * 22f), s) - Jaw.RestPosition;
                Jaw[Slot.OldBone].Sweep(new[] { root, root + Vector3.up * 0.04f, root + new Vector3(rng.Signed() * 0.008f, rng.Range(0.055f, 0.075f), -0.01f) }, new[] { V(0.016f, 0.013f), V(0.016f, 0.012f), V(0.012f, 0.005f) }, Vector3.right, 6, 3f);
            }
            // One living eye, wide open, behind the missing shard.
            Vector3 eye = FaceAt + Vector3.Scale(new Vector3(0.027f, 0.1665f, 0.052f), s), look = new Vector3(0.10f, -0.16f, 1f).normalized;
            Head[Slot.Flesh].Blob(eye + new Vector3(-0.01f, -0.03f, -0.075f), new Vector3(0.092f, 0.095f, 0.100f), 0.2f, 3, 7, 10);
            Head[Slot.EyeWhite].Blob(eye, Vector3.one * 0.066f, 0f, 0, 12, 18);
            Head[Slot.Iris].Place(eye + look * 0.0575f, Frame.Facing(Vector3.zero, look, Vector3.up).Euler).Blob(Vector3.zero, new Vector3(0.031f, 0.031f, 0.012f), 0f, 0, 6, 14);
            Head[Slot.Pupil].Place(eye + look * 0.0665f, Frame.Facing(Vector3.zero, look, Vector3.up).Euler).Blob(Vector3.zero, new Vector3(0.021f, 0.021f, 0.005f), 0f, 0, 5, 12);
            for (int lid = -1; lid <= 1; lid += 2)
                Head[Slot.Flesh].Tube(Curve.Through(8, eye + new Vector3(-0.074f, 0.004f, 0.012f), eye + new Vector3(0f, lid * 0.050f, 0.056f), eye + new Vector3(0.074f, -0.006f, 0.012f)), new[] { 0.014f, 0.020f, 0.024f, 0.026f, 0.026f, 0.024f, 0.020f, 0.014f }, 7);
            Head[Slot.Iris].ResetPlace();
            Head[Slot.Pupil].ResetPlace();
        }

        void BuildLeg(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Part thigh = Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 0.62f, -0.10f, 0f));
            Pier(thigh[Slot.Stone], new Vector3(0f, 0.06f, 0f), new Vector3(0f, -LegLength + 0.12f, 0f), 0.27f, 0.185f, 7, 11 + i * 5, 12);
            foreach (float f in new[] { 0.30f, 0.80f }) Collar(thigh[Slot.Stone], new Vector3(0f, -LegLength * f, 0f), Vector3.up, V(0.265f, 0.265f) * (1.06f - f * 0.22f), 0.09f, Vector3.right);
            for (int k = 0; k < 2; k++)
                thigh[Slot.Flesh].Tube(Curve.Through(9, new Vector3(-s * 0.16f + k * s * 0.30f, 0f, -0.18f), new Vector3(-s * 0.10f + k * s * 0.18f, -0.9f, -0.27f), new Vector3(-s * 0.06f + k * s * 0.10f, -LegLength - 0.06f, -0.18f)), Curve.Taper(9, 0.075f, 0.045f), 7, 0.3f, k + i * 3);

            Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", thigh, new Vector3(0f, -LegLength, 0f));
            // The knee is a capital, worn round, with a face where the leaves were.
            shin[Slot.Stone].Blob(Vector3.zero, new Vector3(0.25f, 0.24f, 0.25f), 0.12f, 6 + i, 8, 14);
            shin[Slot.Stone].Sweep(new[] { new Vector3(0f, 0.30f, 0.17f), new Vector3(0f, 0.10f, 0.27f), new Vector3(0f, -0.26f, 0.19f) }, new[] { V(0.05f, 0.04f), V(0.21f, 0.10f), V(0.08f, 0.06f) }, Vector3.right, 9, 0.7f);
            WeepingFace(shin, Slot.Stone, new Vector3(0f, -0.13f, 0.16f), new Vector3(-8f, s * 6f, i == 0 ? 8f : -174f), new Vector3(1.5f, 1.7f, 2.0f), 1f, 30, 26);
            Pier(shin[Slot.Stone], new Vector3(0f, -0.10f, 0f), new Vector3(0f, -LegLength - 0.04f, 0f), 0.165f, 0.205f, 6, 31 + i * 5, 12);
            shin[Slot.OldBone].Tube(Curve.Through(10, new Vector3(s * 0.10f, -0.10f, -0.16f), new Vector3(s * 0.20f, -0.85f, -0.20f), new Vector3(s * 0.12f, -LegLength + 0.05f, -0.14f)), Curve.Taper(10, 0.062f, 0.050f), 8);
            Collar(shin[Slot.OldBrass], new Vector3(0f, -LegLength * 0.62f, 0f), Vector3.up, V(0.235f, 0.235f), 0.10f, Vector3.right);
            Tatters(shin, new Vector3(-0.18f, -0.10f, -0.16f), new Vector3(0.18f, -0.10f, -0.18f), Vector3.back, 0.9f, 3, 0.20f);
            if (i == 1) GothicCraft.ChainLinks(shin[Slot.DarkMetal], new[] { new Vector3(0.24f, -1.10f, 0f), new Vector3(0f, -1.18f, 0.27f), new Vector3(-0.26f, -1.10f, 0f), new Vector3(-0.30f, -1.60f, -0.18f) }, 0.055f);

            Part foot = Feet[i] = Add(i == 0 ? "Right foot" : "Left foot", shin, new Vector3(0f, -LegLength, 0f));
            foot[Slot.Stone].Box(new Vector3(0f, -0.26f, -0.02f), new Vector3(0.62f, 0.28f, 0.66f), 0.82f);
            foot[Slot.Stone].Box(new Vector3(0f, -0.08f, -0.02f), new Vector3(0.48f, 0.12f, 0.50f), 0.88f);
            for (int t = 0; t < 4; t++)
            {
                float turn = (t < 3 ? (t - 1) * 24f : 180f) * Mathf.Deg2Rad, reach = t == 3 ? 0.55f : t == 1 ? 1.08f : 0.94f;
                var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
                foot[Slot.Stone].Sweep(Curve.Through(10, new Vector3(0f, -0.16f, 0f) + way * 0.20f, new Vector3(0f, -0.10f, 0f) + way * reach * 0.52f, new Vector3(0f, -0.29f, 0f) + way * reach * 0.82f, new Vector3(0f, -0.375f, 0f) + way * reach),
                    Curve.Radii(10, V(0.13f, 0.14f), V(0.115f, 0.115f), V(0.095f, 0.09f), V(0.02f, 0.02f)), Vector3.Cross(Vector3.up, way), 9, 0.7f);
            }
        }

        void BuildArm(Part upper, Part fore, float s)
        {
            // Shoulders: small broken vaults, high and narrow, with pinnacles.
            upper[Slot.Stone].Blob(new Vector3(s * 0.02f, 0.04f, 0f), new Vector3(0.34f, 0.34f, 0.38f), 0.18f, 15 + (int)s, 10, 16);
            for (int k = -1; k <= 1; k++)
                upper[Slot.Stone].Sweep(Curve.Through(9, new Vector3(-s * 0.10f, 0.36f, k * 0.15f), new Vector3(s * 0.26f, 0.30f, k * 0.22f), new Vector3(s * 0.40f, -0.06f, k * 0.27f), new Vector3(s * 0.34f, -0.46f, k * 0.24f)), Curve.Radii(9, V(0.055f, 0.06f), V(0.065f, 0.07f), V(0.02f, 0.02f)), Vector3.forward, 7, 0.8f);
            for (int k = 0; k < (s > 0f ? 2 : 3); k++)
                upper[Slot.Stone].Place(new Vector3(s * (0.10f + k * 0.13f), 0.46f - k * 0.07f, 0.10f - k * 0.13f), new Vector3(k * 6f - 8f, 0f, -s * (12f + k * 11f))).Box(Vector3.zero, new Vector3(0.13f, 0.46f - k * 0.08f, 0.13f), 0.10f);
            upper[Slot.Stone].ResetPlace();

            Pier(upper[Slot.Stone], new Vector3(0f, -0.10f, 0f), new Vector3(0f, -UpperArm + 0.10f, 0f), 0.185f, 0.135f, 6, 51 + (int)s, 12);
            foreach (float f in new[] { 0.44f, 0.86f }) Collar(upper[Slot.OldBrass], new Vector3(0f, -UpperArm * f, 0f), Vector3.up, V(0.19f, 0.19f) * (1.08f - f * 0.2f), 0.10f, Vector3.right);
            upper[Slot.Flesh].Tube(Curve.Through(9, new Vector3(-s * 0.16f, -0.12f, 0.12f), new Vector3(-s * 0.18f, -1.1f, 0.15f), new Vector3(-s * 0.06f, -UpperArm - 0.05f, 0.12f)), Curve.Taper(9, 0.08f, 0.05f), 7, 0.3f, 71 + (int)s);
            Tatters(upper, new Vector3(s * 0.22f, -0.20f, 0.24f), new Vector3(s * 0.24f, -0.24f, -0.26f), new Vector3(s, 0f, 0f), 1.4f, 4, 0.30f);
            Tatters(upper, new Vector3(-0.02f, -1.30f, -0.14f), new Vector3(0.02f, -UpperArm + 0.1f, -0.13f), Vector3.right, 0.9f, 3, 0.26f);

            // Two thin bones with nothing between them but a cord.
            fore[Slot.Stone].Blob(Vector3.zero, new Vector3(0.20f, 0.19f, 0.21f), 0.14f, 25 + (int)s, 8, 13);
            fore[Slot.OldBone].Sweep(new[] { new Vector3(0f, -0.10f, -0.08f), new Vector3(0f, 0.08f, -0.22f), new Vector3(0f, 0.22f, -0.32f) }, new[] { V(0.12f, 0.12f), V(0.08f, 0.09f), V(0.012f, 0.012f) }, Vector3.right, 8, 1f);
            Pier(fore[Slot.Stone], new Vector3(s * 0.07f, -0.06f, 0f), new Vector3(s * 0.04f, -Forearm + 0.04f, 0f), 0.118f, 0.125f, 5, 81 + (int)s, 12);
            fore[Slot.OldBone].Sweep(Curve.Through(11, new Vector3(-s * 0.08f, -0.06f, -0.03f), new Vector3(-s * 0.20f, -1.0f, -0.04f), new Vector3(-s * 0.08f, -Forearm + 0.05f, 0f)), Curve.Radii(11, V(0.085f, 0.075f), V(0.052f, 0.050f), V(0.080f, 0.070f)), Vector3.forward, 9, 1f);
            fore[Slot.Flesh].Tube(Curve.Through(9, new Vector3(-s * 0.02f, -0.1f, 0.10f), new Vector3(-s * 0.07f, -1.0f, 0.02f), new Vector3(0f, -Forearm, 0.08f)), Curve.Taper(9, 0.048f, 0.038f), 6, 0.3f, 91 + (int)s);
            Collar(fore[Slot.OldBrass], new Vector3(0f, -Forearm + 0.10f, 0f), Vector3.up, V(0.20f, 0.18f), 0.16f, Vector3.right);
            Tatters(fore, new Vector3(0f, -0.12f, -0.12f), new Vector3(0f, -1.30f, -0.10f), Vector3.right, 1.0f, 4, 0.30f);
            if (s > 0f)
                GothicCraft.ChainLinks(fore[Slot.DarkMetal], new[] { new Vector3(0.20f, -1.02f, 0f), new Vector3(0f, -1.16f, 0.20f), new Vector3(-0.27f, -1.30f, 0f), new Vector3(0f, -1.44f, -0.20f), new Vector3(0.21f, -1.58f, 0f), new Vector3(0f, -1.72f, 0.20f), new Vector3(-0.20f, -1.90f, 0f) }, 0.070f);
        }

        void BuildSiegeBell()
        {
            HammerHead[Slot.Stone].Box(new Vector3(0f, -0.12f, 0f), new Vector3(0.66f, 0.22f, 0.34f), 0.86f);
            for (int s = -1; s <= 1; s += 2)
                HammerHead[Slot.DarkMetal].Tube(Curve.Through(8, new Vector3(s * 0.27f, -0.04f, 0.10f), new Vector3(s * 0.31f, -0.28f, 0f), new Vector3(s * 0.12f, -0.44f, 0f)), Curve.Taper(8, 0.050f, 0.060f), 7);

            static float Radius(float v) => v < 0.16f ? Mathf.Lerp(0.20f, 0.46f, Mathf.Sin(v / 0.16f * Mathf.PI * 0.5f)) : v < 0.70f ? Mathf.Lerp(0.46f, 0.60f, (v - 0.16f) / 0.54f) : Mathf.Lerp(0.60f, 0.86f, Mathf.Pow((v - 0.70f) / 0.30f, 1.5f));
            // Cracked from the lip most of the way to the crown.
            static bool Whole(Vector3 p)
            {
                if (p.z < 0f || p.y > -0.82f) return true;
                float u = (-0.82f - p.y) / 1.1f, line = 0.20f + Mathf.Sin(u * 11f) * 0.06f + (Noise.Value(u * 18f, 7f) - 0.5f) * 0.08f;
                return Mathf.Abs(p.x - line) > Mathf.Lerp(0.010f, 0.075f, u * u);
            }
            Vector3 middle = new Vector3(0f, -1.1f, 0f);
            HammerHead[Slot.OldBrass].Surface(60, 22, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, bite = Mathf.Max(0f, Noise.Value(Mathf.Cos(a) * 2.4f + 9f, Mathf.Sin(a) * 2.4f + 3f) - 0.62f) * 0.7f * Mathf.Clamp01((v - 0.8f) * 5f);
                float r = Radius(v) + (Noise.Fbm(Mathf.Cos(a) * 2f + 5f, v * 4f, Mathf.Sin(a) * 2f + 5f, 3) - 0.5f) * 0.05f + (Mathf.Abs(v - 0.24f) < 0.03f || Mathf.Abs(v - 0.80f) < 0.03f ? 0.025f : 0f);
                return new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(-0.36f, -BellLength, v) + bite, Mathf.Cos(a) * r);
            }, middle, Whole, 4f, 2f);
            HammerHead[Slot.DarkMetal].Surface(36, 10, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, r = Radius(v) - 0.07f;
                return new Vector3(Mathf.Sin(a) * r, Mathf.Lerp(-0.42f, -BellLength + 0.02f, v), Mathf.Cos(a) * r);
            }, new Vector3(0f, -1.1f, 40f), Whole, 3f, 1.5f);
            // Mourners cast into the bronze, all the way round.
            for (int k = 0; k < 5; k++)
            {
                float turn = k * 72f - 28f, a = turn * Mathf.Deg2Rad;
                WeepingFace(HammerHead, Slot.OldBrass, new Vector3(Mathf.Sin(a) * 0.36f, -1.42f, Mathf.Cos(a) * 0.36f), new Vector3(-7f, turn, k % 2 * 8f - 4f), new Vector3(2.6f, 3.1f, 2.6f), 1f, 28, 26);
            }
            HammerHead[Slot.DarkMetal].Tube(new[] { new Vector3(0f, -0.44f, 0f), new Vector3(0.05f, -1.3f, 0.03f), new Vector3(0.09f, -1.72f, 0.05f) }, new[] { 0.05f, 0.05f, 0.07f }, 7);
            HammerHead[Slot.DarkMetal].Blob(new Vector3(0.09f, -1.78f, 0.05f), new Vector3(0.17f, 0.15f, 0.17f), 0.1f, 17, 8, 10);
            Tatters(HammerHead, new Vector3(-0.30f, -0.22f, 0.18f), new Vector3(0.30f, -0.22f, 0.18f), Vector3.forward, 0.85f, 4, 0.22f);
            GothicCraft.ChainLinks(HammerHead[Slot.DarkMetal], new[] { new Vector3(-0.30f, -0.20f, -0.12f), new Vector3(-0.68f, -0.90f, -0.26f), new Vector3(-0.80f, -1.62f, -0.34f) }, 0.060f);
        }

        void BuildCenser()
        {
            GothicCraft.ChainLinks(censer[Slot.DarkMetal], new[] { Vector3.zero, new Vector3(-0.01f, -0.40f, 0f), new Vector3(0f, -0.80f, 0f) }, 0.045f);
            censer[Slot.OldBrass].Lathe(9, true, V(0.02f, -1.22f), V(0.10f, -1.14f), V(0.17f, -1.02f), V(0.17f, -0.96f));
            censer[Slot.OldBrass].Lathe(9, true, V(0.16f, -0.90f), V(0.10f, -0.80f), V(0.03f, -0.70f));
            censer[Slot.Furnace].Blob(new Vector3(0f, -0.94f, 0f), new Vector3(0.13f, 0.07f, 0.13f), 0.3f, 9, 6, 10);
        }

        void BuildHand()
        {
            // Fingers hang along -Y, the palm faces +Z and the thumb is on -X.
            Palm[Slot.OldBone].Sweep(Curve.Through(7, new Vector3(0f, 0.04f, 0f), new Vector3(0f, -0.26f, -0.03f), new Vector3(0f, -0.52f, 0f)), Curve.Radii(7, V(0.14f, 0.12f), V(0.24f, 0.10f), V(0.29f, 0.085f)), Vector3.right, 12, 1f);
            for (int k = 0; k < 4; k++)
                Palm[Slot.Flesh].Tube(new[] { new Vector3((k - 1.5f) * 0.04f, 0.06f, -0.12f), new Vector3((k - 1.5f) * 0.11f, -0.26f, -0.14f), new Vector3((k - 1.5f) * 0.165f, -0.54f, -0.08f) }, new[] { 0.032f, 0.030f, 0.024f }, 6);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                float size = thumb ? 0.92f : f == 0 ? 0.92f : f == 3 ? 0.84f : 1.06f, first = 0.66f * size, second = 0.72f * size;
                Part talon = Talons[f] = Add(thumb ? "Thumb" : "Finger " + (f + 1), Palm, thumb ? new Vector3(-0.17f, -0.16f, 0.03f) : new Vector3((f - 1.5f) * 0.165f, -0.52f, 0f));
                Bone(talon, Vector3.zero, new Vector3(0f, -first, 0f), 0.075f * size, 0.060f * size);
                Part tip = talon;
                Vector3 joint = new Vector3(0f, -first, 0f);
                if (!thumb) { tip = fingertips[f] = Add("Fingertip " + (f + 1), talon, joint); joint = Vector3.zero; }
                Bone(tip, joint, joint + new Vector3(0f, -second * 0.55f, 0.02f), 0.062f * size, 0.048f * size);
                tip[Slot.Stone].Sweep(Curve.Through(7, joint + new Vector3(0f, -second * 0.50f, 0.02f), joint + new Vector3(0f, -second * 0.80f, 0.05f), joint + new Vector3(0f, -second * 1.05f, 0.13f)), Curve.Radii(7, V(0.054f, 0.050f), V(0.042f, 0.036f), V(0.005f, 0.005f)), Vector3.right, 7, 1f);
            }
        }

        static void Bone(Part part, Vector3 from, Vector3 to, float thick, float thin)
        {
            part[Slot.OldBone].Sweep(Curve.Through(8, from, to), Curve.Radii(8, V(thick, thick) * 1.25f, V(thick, thick) * 0.72f, V(thin, thin) * 0.8f, V(thin, thin) * 1.35f), Vector3.right, 9, 1f);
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
            /// <summary>0 for its usual calm/searching state, 1 for the split-mask scream.</summary>
            public float Scream;
            /// <summary>1 when an arrow bites, fading to 0.</summary>
            public float Flinch;
            /// <summary>The cage is cracked, and the sprite is fighting harder to get out.</summary>
            public bool CageCracked;
            public bool ThroatOut;
            /// <summary>The machine is dead and the sprite has gone.</summary>
            public bool Empty;
            /// <summary>0 while it searches (mask closed), 1 when it is hunting (mask parted).</summary>
            public float Anger;
            /// <summary>1 when it has lost the hunter and has bent down to put its face to the reeds.</summary>
            public float Peer;
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        /// <summary>Holds still, snaps to a new angle, overshoots a little and corrects. From -1 to 1.</summary>
        static float Tick(float time, float seed, float every)
        {
            float Pick(float n) { float h = Mathf.Repeat(Mathf.Sin(Mathf.Repeat(n, 997f) * 12.9898f + seed * 78.233f) * 4375.85f, 1f) * 2f - 1f; return h * Mathf.Abs(h); }
            float cell = Mathf.Floor(time / every), into = time - cell * every, snap = Smooth(into / 0.15f);
            return Mathf.Lerp(Pick(cell - 1f), Pick(cell) * (1f + 0.45f * Mathf.Exp(-into * 5f)), snap);
        }

        /// <summary>A frame whose Y axis is exact and whose Z is as near as it can be to the one asked for.</summary>
        static Frame Upright(Vector3 origin, Vector3 y, Vector3 z)
        {
            y = y.normalized;
            Vector3 x = Vector3.Cross(y, z).normalized;
            return new Frame(x, y, Vector3.Cross(x, y), origin);
        }

        /// <summary>Bends a two-part limb so that its end reaches a point, and returns the end's place. The joint goes toward <paramref name="pole"/>.</summary>
        static Frame Reach(Part upper, Part lower, Frame body, float a, float b, Vector3 goal, Vector3 pole, float front)
        {
            Vector3 from = body.Point(upper.Position), way = goal - from;
            float length = Mathf.Clamp(way.magnitude, 0.4f, (a + b) * 0.999f);
            way = way.normalized;
            Vector3 aside = (pole - way * Vector3.Dot(pole, way)).normalized;
            float cos = Mathf.Clamp((a * a + length * length - b * b) / (2f * a * length), -1f, 1f);
            Vector3 joint = from + way * (a * cos) + aside * (a * Mathf.Sqrt(1f - cos * cos)), end = from + way * length;
            Frame first = Upright(from, from - joint, aside * front), second = Upright(joint, joint - end, aside * front);
            upper.Euler = body.Local(first).Euler;
            lower.Euler = first.Local(second).Euler;
            return new Frame(second.X, second.Y, second.Z, end);
        }

        static void Set(Part part, Frame parent, Frame frame) { Frame local = parent.Local(frame); part.Position = local.Origin; part.Euler = local.Euler; }

        /// <summary>A foot's path through one stride: planted and sliding back under the body, then lifted slowly forward.</summary>
        static Vector3 Step(float phase, out float pitch)
        {
            const float planted = 0.55f, reach = StepCycle * planted * 0.5f;
            float c = Mathf.Repeat(phase / (2f * Mathf.PI), 1f);
            pitch = 0f;
            if (c < planted) return new Vector3(0f, 0f, reach - 2f * reach * c / planted);
            float t = (c - planted) / (1f - planted), high = Mathf.Sin(t * Mathf.PI);
            pitch = high * 24f * (1f - t * 1.4f);
            return new Vector3(0f, high * high * 0.62f, Mathf.Lerp(-reach, reach, Smooth(t)));
        }

        public void Apply(in Pose pose)
        {
            float time = pose.Time, broken = Smooth(pose.Broken), alive = 1f - broken, rise = Smooth(pose.Rise), haul = Mathf.Sin(Mathf.Clamp01(pose.Rise) * Mathf.PI) * alive;
            float up = Smooth(pose.Hammer), down = Mathf.Clamp01(pose.Hammer - 1f), gait = pose.StrideAmount * alive, scream = Smooth(pose.Scream) * alive, flinch = pose.Flinch * alive;
            down *= down;
            float lift = up * (1f - down);
            // It bends in order: the hand goes down first, then the body, and the neck comes out last.
            float peer = pose.Peer * alive, plant = Smooth(peer * 1.55f), bow = Smooth(peer * 1.15f), stretch = Smooth((peer - 0.22f) / 0.78f);
            float ground = BuriedDepth * (1f - rise), breath = Mathf.Sin(time * 0.8f) * alive, shudder = Mathf.Sin(time * 33f) * (pose.Choked * 0.5f + scream * 1.1f + lift * 0.35f) * alive;

            Throat.Hidden = pose.ThroatOut || pose.Broken >= 1f;
            Sprite.Root.Hidden = coals.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = time, Fury = Mathf.Clamp01(Mathf.Max(pose.Anger, pose.Scream) * 0.7f + (pose.CageCracked ? 0.65f : 0f) + pose.Flinch) });
            float rattle = pose.CageCracked && !pose.Empty ? Mathf.Sin(time * 27f) * 0.018f : 0f;
            cageBars.Position = new Vector3(0f, 0f, (pose.CageCracked ? 0.10f : 0f) + rattle);
            cageBars.Euler = new Vector3(pose.CageCracked ? -4f + rattle * 90f : 0f, 0f, 0f);

            // The body. The weight goes over the planted foot, and the chest follows the hips late.
            float sway = Mathf.Sin(pose.Stride) * gait, late = Mathf.Sin(pose.Stride - 0.7f) * gait, drop = Mathf.Cos(pose.Stride * 2f) * gait;
            float shift = Mathf.Sin(time * 0.31f) * (1f - gait) * alive;
            Root.Position = new Vector3(0f, -ground, 0f);
            Hips.Position = Hips.RestPosition + new Vector3(sway * 0.17f + shift * 0.07f + broken * 0.10f + bow * 0.12f,
                breath * 0.02f - gait * 0.27f - drop * 0.07f - haul * 0.35f - down * 0.55f - bow * 1.02f - broken * 1.92f + scream * 0.04f - pose.Choked * 0.10f,
                -bow * 0.72f + down * 0.42f - lift * 0.15f - broken * 0.10f - scream * 0.12f);
            Hips.Euler = new Vector3(4f + haul * 8f + bow * 18f + down * 10f + broken * 12f - lift * 6f, sway * 7f - lift * 9f + down * 7f, -sway * 3f + shift * 1.5f + broken * 8f + bow * 3f);
            Waist.Euler = new Vector3(7f + breath * 0.8f + haul * 14f + bow * 22f + down * 13f + broken * 16f - lift * 9f - scream * 10f - flinch * 6f + pose.Choked * 5f, -late * 6f - lift * 10f + down * 5f, late * 3f - 3f + broken * 7f);
            Chest.Euler = new Vector3(10f + breath * 1.6f + haul * 10f + bow * 27f + down * 14f + broken * 16f - lift * 12f - scream * 16f - flinch * 9f + pose.Choked * 9f, -late * 5f - lift * 8f + down * 6f + flinch * 7f, late * 2f + 2f + shudder * 0.3f + broken * 6f);
            Frame hips = Frame.At(Hips.Position, Hips.Euler), waist = hips.Then(Frame.At(Waist.Position, Waist.Euler)), chest = waist.Then(Frame.At(Chest.Position, Chest.Euler));
            float tip = Hips.Euler.x + Waist.Euler.x + Chest.Euler.x - 21f;
            mantle.Euler = new Vector3(-tip * 0.62f + Mathf.Sin(time * 0.6f) * 1.2f - gait * 2f, 0f, -late * 3f);
            shroud.Euler = new Vector3(-Hips.Euler.x * 0.9f + Mathf.Sin(time * 0.7f) * 1.5f - gait * 5f, Mathf.Sin(pose.Stride - 1.2f) * 6f * gait, -Hips.Euler.z + Mathf.Sin(time * 0.53f) * 1.5f);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Vector3 step = Step(pose.Stride + i * Mathf.PI, out float pitch);
                Vector3 ankle = Vector3.Lerp(new Vector3(i == 0 ? 0.74f : -0.68f, 0f, i == 0 ? 0.20f : -0.12f), new Vector3(s * 0.52f, step.y, step.z - 0.05f), gait);
                ankle += new Vector3(s * bow * 0.22f, AnkleHeight, (i == 0 ? -0.10f : 0.20f) * bow + down * (i == 0 ? 0.35f : -0.45f));
                ankle = Vector3.Lerp(ankle, new Vector3(s * 0.80f, AnkleHeight + 0.38f, i == 0 ? -1.25f : -1.05f), broken);
                Frame end = Reach(Thighs[i], Shins[i], hips, LegLength, LegLength, ankle, new Vector3(s * (0.18f + broken * 0.55f + bow * 0.25f), 0.05f, 1f), 1f);
                Feet[i].Euler = end.Local(Frame.At(end.Origin, new Vector3(pitch * gait + broken * 28f, s * (11f + bow * 8f), 0f))).Euler;
            }

            // The head hangs off the chest, then reaches for its own place near the ground. It always gets there after the body.
            float tick = Tick(time, 1f, 2.3f) * alive, nod = Tick(time + 0.8f, 5f, 3.1f) * alive, look = pose.Look * alive, turn = look * Mathf.Deg2Rad;
            Vector3 hang = chest.Point(new Vector3(-0.42f, 1.02f, 2.66f));
            hang += new Vector3(Mathf.Sin(turn) * 0.95f - Mathf.Sin(pose.Stride - 1.3f) * 0.20f * gait, -0.05f * nod + Mathf.Cos(pose.Stride * 2f - 1.2f) * 0.10f * gait + Mathf.Sin(time * 0.8f - 0.9f) * 0.05f * alive, (Mathf.Cos(turn) - 1f) * 0.9f);
            hang += new Vector3(flinch * 0.45f, scream * 0.35f + lift * 0.25f + flinch * 0.20f + haul * 0.4f - pose.Choked * 0.30f + down * 0.95f, -flinch * 0.35f - lift * 0.25f + down * 0.45f);
            var hangTurn = new Vector3(13f + nod * 4f + breath * 1.2f - scream * 34f - flinch * 16f + pose.Choked * 9f - lift * 4f - haul * 18f, look + tick * 5f + flinch * 18f + shudder * 0.8f, 7f + tick * 13f + shudder - flinch * 20f + Mathf.Sin(pose.Stride - 1.3f) * 4f * gait);
            float creep = Mathf.Sin(time * 0.47f);
            Vector3 low = new Vector3(-0.08f, 0.62f + creep * 0.09f, 1.15f) + new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * (1.72f + Mathf.Sin(time * 0.29f + 1f) * 0.13f);
            var lowTurn = new Vector3(5f + creep * 3f + nod * 5f, look + tick * 3f, -11f + tick * 17f + Mathf.Sin(time * 0.23f) * 5f);
            Vector3 place = Vector3.Lerp(hang, low, stretch) + Vector3.up * (Mathf.Sin(stretch * Mathf.PI) * 0.25f), angles = Vector3.Lerp(hangTurn, lowTurn, stretch);
            place = Vector3.Lerp(place, new Vector3(0.35f, 0.72f, 2.35f), broken);
            angles = Vector3.Lerp(angles, new Vector3(34f, 24f, 52f), broken);
            Frame head = Frame.At(place, angles);
            Set(Head, chest, head);

            // The neck is laid along a curve from the chest to the back of the cowl, so it bends and stretches to fit.
            Vector3 start = chest.Point(NeckBase), finish = head.Point(NeckJoint);
            float span = (finish - start).magnitude;
            Vector3 leave = chest.Direction(new Vector3(0f, 0.62f, 0.78f)) * span * 1.25f, arrive = head.Direction(new Vector3(0f, -0.10f, 1f)) * span * 1.05f;
            Vector3 Along(float t) => start * ((1f + 2f * t) * (1f - t) * (1f - t)) + leave * (t * (1f - t) * (1f - t)) + finish * (t * t * (3f - 2f * t)) + arrive * (t * t * (t - 1f));
            for (int i = 0; i < Neck.Length; i++)
            {
                Vector3 from = Along(i / 4f), to = Along((i + 1) / 4f);
                Set(Neck[i], chest, Frame.Facing(from, to - from, Vector3.Lerp(chest.Y - chest.Z * 0.6f, head.Y, (i + 0.5f) / 4f)));
            }

            // Closed, the mask is only sad. Hunting parts it; the scream throws it open. One half always moves first.
            float threat = Mathf.Clamp01(pose.Anger * 0.46f + scream + lift * 0.35f + haul * 0.25f + pose.Flinch * 0.5f + peer * (0.17f + 0.05f * creep));
            float flutter = threat * Mathf.Max(0f, Tick(time * 1.7f, 9f, 1.1f)) * 9f * alive;
            float leftOpen = Smooth(threat * 1.12f) * 62f + flutter + broken * 38f, rightOpen = Smooth(threat * 1.12f - 0.05f) * 54f + broken * 12f;
            maskLeft.Position = maskLeft.RestPosition + new Vector3(-leftOpen * 0.0012f, 0f, leftOpen * 0.0010f);
            maskRight.Position = maskRight.RestPosition + new Vector3(rightOpen * 0.0012f, -rightOpen * 0.0006f, rightOpen * 0.0010f);
            maskLeft.Euler = new Vector3(0f, -leftOpen, -leftOpen * 0.10f);
            maskRight.Euler = new Vector3(0f, rightOpen, rightOpen * 0.16f);
            float gape = Smooth(threat) * 40f + pose.Choked * 9f + peer * (5f + Tick(time * 1.3f, 3f, 0.9f) * 4f) + broken * 26f;
            Jaw.Position = Jaw.RestPosition + new Vector3(0f, -gape * 0.0032f, 0f);
            Jaw.Euler = new Vector3(gape, Tick(time, 13f, 1.9f) * 3f * alive, broken * 16f + scream * 4f + shudder * 0.4f);

            // The bell arm: dragged, swung overhead, then brought down on the spot the story hurts.
            Vector3 strike = new Vector3(Mathf.Sin(Story.HammerAngle * Mathf.Deg2Rad), 0f, Mathf.Cos(Story.HammerAngle * Mathf.Deg2Rad)) * (Story.HammerReach / Size);
            Vector3 bellRest = new Vector3(1.78f + Hips.Position.x * 0.5f, BellLength + 0.17f + breath * 0.03f + Mathf.Abs(sway) * 0.10f, 0.72f - late * 0.75f);
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.05f, BellLength + 0.02f, 0.55f), bow);
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.45f, 3.4f, 1.15f), scream);
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.1f, ground + BellLength + 0.2f, 1.6f), Smooth(haul * 1.6f)) + Vector3.forward * (2.4f * Mathf.Sin(Mathf.PI * Smooth(haul * 1.6f)));
            bellRest = Vector3.Lerp(bellRest, new Vector3(2.15f, 1.12f, 1.55f), broken) + Vector3.up * (0.9f * Mathf.Sin(broken * Mathf.PI));
            Vector3 bellUp = new Vector3(Mathf.Cos(time * 1.3f) * 0.03f * alive + scream * 0.25f, 1f, Mathf.Sin(time * 1.05f) * 0.035f * alive + Mathf.Sin(pose.Stride - 1.9f) * 0.16f * gait);
            bellUp = Vector3.Lerp(bellUp, new Vector3(-0.55f, 0.12f, -0.75f), broken);
            Vector3 raised = new Vector3(1.75f, 8.7f, -0.55f), raisedUp = new Vector3(-0.22f, -0.42f, 0.86f), strikeUp = new Vector3(-0.05f, 0.99f, -0.14f).normalized;
            Vector3 wrist = Vector3.Lerp(bellRest, raised, up) + new Vector3(0.5f, 0f, 2.1f) * Mathf.Sin(up * Mathf.PI), bellY = Vector3.Lerp(bellUp.normalized, raisedUp, up);
            wrist = Vector3.Lerp(wrist, strike + strikeUp * (BellLength - 0.03f), down) + new Vector3(0f, 1.2f, 1.3f) * Mathf.Sin(down * Mathf.PI);
            bellY = Vector3.Lerp(bellY, strikeUp, down);
            HammerArm.Position = HammerArm.RestPosition + new Vector3(0f, lift * 0.22f - late * 0.05f, down * 0.25f);
            Frame bellArm = Reach(HammerArm, HammerFore, chest, UpperArm, Forearm, wrist, new Vector3(0.75f, 0.10f + lift * 0.4f, -0.70f), -1f);
            HammerHead.Euler = bellArm.Local(Upright(bellArm.Origin, bellY, new Vector3(0.25f, 0.1f, 1f))).Euler;

            // The hand: hangs, pulls it out of the ground, or is set down in the reeds to take its weight.
            Vector3 handRest = new Vector3(-1.72f + Hips.Position.x * 0.5f, 2.02f + breath * 0.05f + shift * 0.05f, 0.95f + late * 0.95f);
            handRest = Vector3.Lerp(handRest, new Vector3(-2.75f, 4.5f, 2.0f), scream);
            handRest = Vector3.Lerp(handRest, new Vector3(-1.95f, 3.3f, 1.7f), lift);
            Vector3 handDown = new Vector3(-1.72f, 1.10f, 1.95f);
            float grip = Smooth(pose.Rise * 6f) * (1f - Smooth((pose.Rise - 0.72f) / 0.28f)) * alive;
            Vector3 hand = Vector3.Lerp(handRest, handDown, plant) + new Vector3(-0.35f, 0.75f, 0.35f) * Mathf.Sin(plant * Mathf.PI);
            hand = Vector3.Lerp(hand, new Vector3(-1.75f, ground + 0.80f, 1.9f), grip);
            hand = Vector3.Lerp(hand, new Vector3(-1.75f, 0.34f, 1.9f), broken);
            float flat = Mathf.Max(plant, grip) * alive;
            Vector3 palmY = Vector3.Lerp(new Vector3(0.05f, 1f, -0.12f - scream * 1.2f - lift * 0.5f), new Vector3(0.18f, 0.42f, -0.90f), flat), palmZ = Vector3.Lerp(new Vector3(1f, 0f, -0.35f + scream * 1.2f), new Vector3(0.05f, -0.90f, -0.42f), flat);
            palmY = Vector3.Lerp(palmY, new Vector3(0.10f, 0.12f, -1f), broken);
            palmZ = Vector3.Lerp(palmZ, new Vector3(0.1f, 1f, 0.1f), broken);
            ClawArm.Position = ClawArm.RestPosition + new Vector3(0f, late * 0.05f + scream * 0.12f + bow * 0.10f, bow * 0.15f);
            Frame clawArm = Reach(ClawArm, ClawFore, chest, UpperArm, Forearm, hand, new Vector3(-0.80f, 0.25f + bow * 0.75f + grip * 0.4f, -0.55f), -1f);
            Palm.Euler = clawArm.Local(Upright(clawArm.Origin, palmY, palmZ)).Euler;
            Frame fore = clawArm;
            censer.Euler = fore.Local(Upright(fore.Origin, new Vector3(Mathf.Sin(time * 1.7f) * 0.10f * alive, 1f, Mathf.Sin(time * 1.3f) * 0.08f * alive + Mathf.Sin(pose.Stride - 1.5f) * 0.25f * gait), new Vector3(0f, 0f, 1f))).Euler;

            // The fingers are never still. Each keeps its own time, and now and then one taps.
            for (int f = 0; f < 5; f++)
            {
                float own = Mathf.Sin(time * (1.1f + f * 0.23f) + f * 1.9f) * 7f + Mathf.Sin(time * (2.7f - f * 0.31f) + f) * 4f, tap = Mathf.Max(0f, Tick(time + f * 0.37f, 20f + f, 0.8f + f * 0.17f)) * 16f;
                own = (own + tap) * alive;
                float spread = (f - 1.5f) * (3f + flat * 9f + scream * 9f + broken * 6f);
                if (f == 4) { Talons[f].Euler = new Vector3(-24f - own * 0.6f + flat * 6f, 0f, -38f - flat * 14f - scream * 16f); continue; }
                float curl = Mathf.Lerp(-16f + scream * 22f, 22f, flat) - broken * 26f, bend = Mathf.Lerp(-26f + scream * 6f, -58f, flat) - broken * 34f;
                Talons[f].Euler = new Vector3(curl - own * (1f - flat * 0.55f), 0f, spread);
                fingertips[f].Euler = new Vector3(bend - own * 0.8f * (1f - flat * 0.3f), 0f, 0f);
            }
        }
    }
}
