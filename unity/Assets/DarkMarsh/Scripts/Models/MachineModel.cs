using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// One of the [MACHINE-GIANTS]: a digging engine about 7 m tall with a diving-bell body, a furnace behind a grille,
    /// a pile hammer and a clamshell claw. Its look is a stand-in until the design gets its own identity.
    /// </summary>
    public sealed class MachineModel : Rig
    {
        public const float BuriedDepth = 8.4f;

        public readonly Part Root, Hips, Chest, Head;
        public readonly Part[] Thighs = new Part[2], Shins = new Part[2], Feet = new Part[2];
        public readonly Part HammerArm, HammerFore, HammerHead, ClawArm, ClawFore;
        public readonly Part[] Jaws = new Part[2];

        /// <summary>Steam vents in chest space.</summary>
        public static readonly Vector3[] Vents = { new Vector3(-0.75f, 2.75f, -1.05f), new Vector3(0.75f, 2.75f, -1.05f), new Vector3(0f, 0.9f, 1.55f) };

        public MachineModel()
        {
            Root = Add("Machine giant", null, Vector3.zero);
            Hips = Add("Hips", Root, new Vector3(0f, 3.05f, 0f));
            Hips[Slot.DarkMetal].Lathe(16, true, new Vector2(0.55f, -0.4f), new Vector2(0.95f, -0.15f), new Vector2(0.95f, 0.2f), new Vector2(0.6f, 0.45f));
            Hips[Slot.Brass].Lathe(20, true, new Vector2(1.02f, -0.06f), new Vector2(1.08f, 0f), new Vector2(1.08f, 0.1f), new Vector2(1.02f, 0.16f));
            for (int s = -1; s <= 1; s += 2) Axle(Hips, Slot.Brass, new Vector3(s * 0.95f, -0.1f, 0f), 0.42f, 0.4f);

            Chest = Add("Boiler", Hips, new Vector3(0f, 0.35f, 0f));
            BuildChest();
            Head = Add("Mask", Chest, new Vector3(0f, 2.75f, 0.25f));
            BuildHead();

            for (int i = 0; i < 2; i++) BuildLeg(i);

            HammerArm = Add("Hammer arm", Chest, new Vector3(1.75f, 2.05f, 0f));
            Shoulder(HammerArm, 1f);
            Piston(HammerArm, new Vector3(0.25f, -0.2f, 0f), new Vector3(0.45f, -1.75f, 0.1f), 0.3f);
            HammerFore = Add("Hammer forearm", HammerArm, new Vector3(0.45f, -1.8f, 0.1f));
            Axle(HammerFore, Slot.Brass, Vector3.zero, 0.42f, 0.7f);
            HammerFore[Slot.Brass].Place(new Vector3(0f, -1.7f, 0f)).Lathe(14, true, new Vector2(0.34f, 0f), new Vector2(0.46f, 0.15f), new Vector2(0.46f, 1.15f), new Vector2(0.28f, 1.5f));
            HammerHead = Add("Pile hammer", HammerFore, new Vector3(0f, -1.7f, 0f));
            HammerHead[Slot.DarkMetal].Lathe(12, true, new Vector2(0.62f, -1.1f), new Vector2(0.78f, -0.95f), new Vector2(0.78f, -0.3f), new Vector2(0.5f, -0.1f), new Vector2(0.24f, -0.05f), new Vector2(0.24f, 0.4f));
            HammerHead[Slot.Brass].Lathe(12, true, new Vector2(0.8f, -0.75f), new Vector2(0.86f, -0.7f), new Vector2(0.86f, -0.5f), new Vector2(0.8f, -0.45f));

            ClawArm = Add("Claw arm", Chest, new Vector3(-1.75f, 2.05f, 0f));
            Shoulder(ClawArm, -1f);
            Piston(ClawArm, new Vector3(-0.25f, -0.2f, 0f), new Vector3(-0.45f, -1.75f, 0.1f), 0.28f);
            ClawFore = Add("Claw forearm", ClawArm, new Vector3(-0.45f, -1.8f, 0.1f));
            Axle(ClawFore, Slot.Brass, Vector3.zero, 0.4f, 0.65f);
            ClawFore[Slot.Brass].Place(new Vector3(0f, -1.6f, 0f)).Lathe(14, true, new Vector2(0.42f, 0f), new Vector2(0.5f, 0.12f), new Vector2(0.36f, 0.9f), new Vector2(0.26f, 1.4f));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Part jaw = Jaws[i] = Add(i == 0 ? "Claw jaw A" : "Claw jaw B", ClawFore, new Vector3(0f, -1.6f, s * 0.2f));
                for (int f = -1; f <= 1; f++)
                    jaw[Slot.DarkMetal].Tube(new[] { new Vector3(f * 0.28f, 0f, 0f), new Vector3(f * 0.34f, -0.55f, s * 0.45f), new Vector3(f * 0.3f, -1.1f, s * 0.38f), new Vector3(f * 0.2f, -1.55f, s * 0.05f) },
                        new[] { 0.15f, 0.17f, 0.12f, 0.02f }, 7, 0f, 0, true);
                jaw[Slot.Brass].Box(new Vector3(0f, -0.42f, s * 0.36f), new Vector3(0.9f, 0.42f, 0.1f));
            }
        }

        static void Axle(Part part, Slot slot, Vector3 centre, float radius, float width)
        {
            part[slot].Place(centre + new Vector3(width * 0.5f, 0f, 0f), new Vector3(0f, 0f, 90f))
                .Lathe(16, true, new Vector2(radius * 0.7f, 0f), new Vector2(radius, width * 0.12f), new Vector2(radius, width * 0.88f), new Vector2(radius * 0.7f, width));
        }

        static void Gear(Part part, Vector3 centre, float radius, float width, int teeth)
        {
            Axle(part, Slot.Brass, centre, radius * 0.82f, width);
            Shape shape = part[Slot.Brass];
            for (int i = 0; i < teeth; i++)
            {
                float angle = i * 360f / teeth;
                Frame turn = Frame.At(centre, new Vector3(angle, 0f, 0f));
                shape.Place(turn.Point(new Vector3(0f, radius * 0.9f, 0f)), new Vector3(angle, 0f, 0f)).Box(Vector3.zero, new Vector3(width * 0.8f, radius * 0.3f, radius * 0.24f), 0.7f);
            }
        }

        static void Piston(Part part, Vector3 from, Vector3 to, float radius)
        {
            Vector3 middle = Vector3.Lerp(from, to, 0.55f);
            part[Slot.Brass].Tube(new[] { from, middle }, new[] { radius, radius }, 14, 0f, 0, true);
            part[Slot.DarkMetal].Tube(new[] { middle, to }, new[] { radius * 0.6f, radius * 0.6f }, 12, 0f, 0, true);
            for (int s = -1; s <= 1; s += 2)
            {
                var offset = new Vector3(0f, 0f, s * radius * 1.35f);
                part[Slot.DarkMetal].Tube(new[] { from + offset, to + offset * 0.8f }, new[] { radius * 0.22f, radius * 0.22f }, 8, 0f, 0, true);
            }
        }

        static void Shoulder(Part part, float side)
        {
            part[Slot.Brass].Place(new Vector3(side * 0.05f, 0.05f, 0f), new Vector3(0f, 0f, -side * 24f))
                .Lathe(18, true, new Vector2(1.02f, -0.45f), new Vector2(1.12f, -0.38f), new Vector2(1.08f, -0.05f), new Vector2(0.86f, 0.35f), new Vector2(0.45f, 0.62f), new Vector2(0.12f, 0.7f));
            part[Slot.DarkMetal].Place(new Vector3(side * 0.05f, 0.05f, 0f), new Vector3(0f, 0f, -side * 24f));
            Rivets(part.Shapes[Slot.DarkMetal], 1.1f, -0.22f, 12);
            Gear(part, new Vector3(side * 0.3f, -0.45f, 0f), 0.55f, 0.35f, 12);
        }

        static void Rivets(Shape shape, float radius, float y, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = i / (float)count * Mathf.PI * 2f;
                shape.Blob(new Vector3(Mathf.Cos(angle) * radius, y, Mathf.Sin(angle) * radius), Vector3.one * 0.055f, 0f, 0, 4, 6);
            }
        }

        void BuildChest()
        {
            Chest[Slot.Brass].Lathe(28, true, new Vector2(0.75f, 0f), new Vector2(1.15f, 0.25f), new Vector2(1.5f, 0.8f), new Vector2(1.62f, 1.4f),
                new Vector2(1.55f, 1.95f), new Vector2(1.25f, 2.4f), new Vector2(0.8f, 2.68f), new Vector2(0.62f, 2.72f));
            foreach (float y in new[] { 0.82f, 1.42f, 1.98f })
            {
                float radius = y < 1f ? 1.53f : y < 1.5f ? 1.64f : 1.57f;
                Chest[Slot.DarkMetal].Lathe(28, true, new Vector2(radius - 0.03f, y - 0.09f), new Vector2(radius + 0.05f, y - 0.07f), new Vector2(radius + 0.05f, y + 0.07f), new Vector2(radius - 0.03f, y + 0.09f));
                Rivets(Chest[Slot.DarkMetal], radius + 0.06f, y, 22);
            }
            // Furnace mouth and grille.
            Chest[Slot.Furnace].Blob(new Vector3(0f, 1.1f, 1.38f), new Vector3(0.55f, 0.42f, 0.2f), 0f, 0, 8, 16);
            Chest[Slot.DarkMetal].Place(new Vector3(0f, 1.1f, 1.36f), new Vector3(90f, 0f, 0f))
                .Lathe(18, true, new Vector2(0.62f, 0f), new Vector2(0.76f, 0.05f), new Vector2(0.76f, 0.26f), new Vector2(0.6f, 0.3f), new Vector2(0.58f, 0.22f));
            for (int i = -3; i <= 3; i++) Chest[Slot.DarkMetal].Box(new Vector3(i * 0.17f, 1.1f, 1.63f), new Vector3(0.05f, 1.1f - Mathf.Abs(i) * 0.12f, 0.06f));
            // Pipes and stacks on the back.
            for (int s = -1; s <= 1; s += 2)
            {
                Chest[Slot.DarkMetal].Tube(new[] { new Vector3(s * 0.4f, 0.6f, -1.2f), new Vector3(s * 0.75f, 1.2f, -1.75f), new Vector3(s * 0.8f, 2.2f, -1.55f), new Vector3(s * 0.75f, 2.75f, -1.1f) }, new[] { 0.17f, 0.2f, 0.2f, 0.24f }, 12, 0f, 0, true);
                Chest[Slot.Brass].Place(new Vector3(s * 0.75f, 2.55f, -1.15f)).Lathe(12, true, new Vector2(0.25f, 0f), new Vector2(0.34f, 0.15f), new Vector2(0.34f, 0.3f), new Vector2(0.24f, 0.34f));
            }
            Gear(Chest, new Vector3(0f, 1.3f, -1.65f), 0.7f, 0.25f, 16);
        }

        void BuildHead()
        {
            Head[Slot.DarkMetal].Lathe(18, true, new Vector2(0.6f, -0.12f), new Vector2(0.66f, 0f), new Vector2(0.52f, 0.12f));
            Head[Slot.Brass].Lathe(18, true, new Vector2(0.5f, 0.05f), new Vector2(0.64f, 0.28f), new Vector2(0.66f, 0.62f), new Vector2(0.5f, 0.95f), new Vector2(0.2f, 1.12f), new Vector2(0.05f, 1.14f));
            // A blank faceplate with two narrow slits.
            Head[Slot.DarkMetal].Box(new Vector3(0f, 0.5f, 0.6f), new Vector3(0.78f, 0.95f, 0.2f), 0.72f);
            for (int s = -1; s <= 1; s += 2) Head[Slot.Furnace].Box(new Vector3(s * 0.18f, 0.6f, 0.71f), new Vector3(0.2f, 0.06f, 0.03f));
            for (int i = -1; i <= 1; i++) Head[Slot.Brass].Box(new Vector3(i * 0.17f, 0.24f, 0.71f), new Vector3(0.06f, 0.34f, 0.05f));
            Head[Slot.Brass].Box(new Vector3(0f, 1.02f, 0.02f), new Vector3(0.12f, 0.55f, 0.95f), 0.5f);
        }

        void BuildLeg(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 0.98f, -0.12f, 0f));
            Piston(Thighs[i], new Vector3(s * 0.12f, 0f, 0f), new Vector3(s * 0.16f, -1.25f, 0.12f), 0.36f);
            Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", Thighs[i], new Vector3(s * 0.16f, -1.3f, 0.12f));
            Gear(Shins[i], Vector3.zero, 0.48f, 0.5f, 12);
            Shins[i][Slot.Brass].Place(new Vector3(0f, -1.3f, -0.05f)).Lathe(14, true, new Vector2(0.42f, 0f), new Vector2(0.52f, 0.12f), new Vector2(0.44f, 0.75f), new Vector2(0.26f, 1.15f));
            Feet[i] = Add(i == 0 ? "Right foot" : "Left foot", Shins[i], new Vector3(0f, -1.32f, -0.05f));
            Feet[i][Slot.DarkMetal].Box(new Vector3(0f, -0.12f, 0.22f), new Vector3(1.05f, 0.36f, 1.5f), 0.74f);
            for (int t = -1; t <= 1; t++) Feet[i][Slot.Brass].Box(new Vector3(t * 0.33f, -0.18f, 1.02f), new Vector3(0.24f, 0.24f, 0.4f), 0.7f);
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
        }

        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

        public void Apply(in Pose pose)
        {
            float rise = Smooth(pose.Rise), haul = Mathf.Sin(Mathf.Clamp01(pose.Rise) * Mathf.PI), broken = Smooth(pose.Broken);
            float shudder = Mathf.Sin(pose.Time * 31f) * (0.4f + pose.Choked * 1.6f) * (1f - broken);
            float gait = pose.StrideAmount * (1f - broken);
            float up = Smooth(Mathf.Clamp01(pose.Hammer)), down = Mathf.Clamp01(pose.Hammer - 1f), lift = up - down;

            Root.Position = new Vector3(0f, -BuriedDepth * (1f - rise), 0f);
            float crouch = haul * 0.7f + broken * 1.9f + down * 0.35f;
            Hips.Position = Hips.RestPosition + new Vector3(0f, -crouch + Mathf.Abs(Mathf.Cos(pose.Stride)) * 0.12f * gait, 0f);
            Hips.Euler = new Vector3(broken * 24f, Mathf.Sin(pose.Stride) * 6f * gait, Mathf.Sin(pose.Stride) * 3f * gait + broken * 17f);
            Chest.Euler = new Vector3(haul * 26f - 10f * lift + 20f * down + 6f + broken * 34f + pose.Choked * 14f, -Mathf.Sin(pose.Stride) * 8f * gait - 14f * lift, shudder * 0.35f);
            Head.Euler = new Vector3(-haul * 18f + broken * 30f, Mathf.Sin(pose.Time * 0.8f) * 9f * (1f - broken), shudder * 0.6f);

            float bend = Mathf.Clamp(crouch * 34f, 0f, 66f);
            for (int i = 0; i < 2; i++)
            {
                float phase = pose.Stride + i * Mathf.PI, swing = Mathf.Sin(phase) * 24f * gait, knee = Mathf.Max(0f, Mathf.Cos(phase)) * 32f * gait;
                Thighs[i].Euler = new Vector3(-swing - bend - knee * 0.5f, 0f, 0f);
                Shins[i].Euler = new Vector3(bend * 1.9f + knee, 0f, 0f);
                Feet[i].Euler = new Vector3(swing - bend * 0.9f - knee * 0.5f, 0f, 0f);
            }
            float swingArm = Mathf.Sin(pose.Stride) * 14f * gait;
            HammerArm.Euler = new Vector3(swingArm - 118f * lift - 22f * down - haul * 72f + broken * 10f, 0f, 8f + 8f * lift);
            HammerFore.Euler = new Vector3(-24f - 34f * lift + 8f * down - haul * 14f, 0f, 0f);
            HammerHead.Position = HammerHead.RestPosition + new Vector3(0f, -0.28f * down, 0f);
            ClawArm.Euler = new Vector3(-swingArm - haul * 84f - 16f * lift + broken * 22f, 0f, -10f);
            ClawFore.Euler = new Vector3(-30f - haul * 22f, 0f, 0f);
            float grip = 16f + Mathf.Sin(pose.Time * 2.1f) * 12f * (1f - broken);
            Jaws[0].Euler = new Vector3(-grip, 0f, 0f);
            Jaws[1].Euler = new Vector3(grip, 0f, 0f);
        }
    }
}
