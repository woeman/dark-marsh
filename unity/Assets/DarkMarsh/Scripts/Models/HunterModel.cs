using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The hunter: a wood elf archer, 1.77 m tall, in leaf-cut leather with a longbow, a quiver and a belt lantern.
    /// Follows assets/art/hunter.jpg. Origin at the feet.
    /// </summary>
    public sealed class HunterModel : Rig
    {
        const float Gaunt = 0.9f;

        public readonly Part Hips, Torso, Head, Mane, CapeTop, CapeTail, SkirtBack, LanternPart, BowHold, Bow, Nocked;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Thighs = new Part[2], Shins = new Part[2], Skirts = new Part[2], Limbs = new Part[2], Strings = new Part[2], QuiverArrows = new Part[QuiverSize];
        public const int QuiverSize = 11;
        readonly Rng rng = new Rng(41);

        /// <summary>Body outline by height above the waist: half width, half depth.</summary>
        static readonly (float y, float x, float z)[] Outline =
        {
            (-0.16f, 0.165f, 0.115f), (-0.06f, 0.16f, 0.112f), (0.04f, 0.137f, 0.096f), (0.12f, 0.132f, 0.093f), (0.24f, 0.158f, 0.108f),
            (0.35f, 0.18f, 0.115f), (0.43f, 0.165f, 0.1f), (0.485f, 0.1f, 0.07f), (0.52f, 0.058f, 0.056f)
        };

        /// <summary>A point on the body. Angle 0 is the front, positive is the hunter's right.</summary>
        static Vector3 Body(float angle, float y, float lift = 0f)
        {
            int i = 0;
            while (i < Outline.Length - 2 && y > Outline[i + 1].y) i++;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((y - Outline[i].y) / (Outline[i + 1].y - Outline[i].y)));
            float a = angle * Mathf.Deg2Rad, x = Mathf.Lerp(Outline[i].x, Outline[i + 1].x, t) + lift, z = Mathf.Lerp(Outline[i].z, Outline[i + 1].z, t) + lift;
            return new Vector3(Mathf.Sin(a) * x, y, Mathf.Cos(a) * z);
        }

        static Vector3 Out(float angle) => new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad), 0f, Mathf.Cos(angle * Mathf.Deg2Rad));

        static Vector2 V(float x, float y) => new Vector2(x, y);

        Slot AnyLeaf(float brown = 0.22f) => rng.Next() < brown ? Slot.LeafBrown : rng.Next() < 0.4f ? Slot.Cloak : Slot.LeafGreen;

        public HunterModel()
        {
            Hips = Add("Hunter", null, new Vector3(0f, 0.92f, 0f));
            Torso = Add("Torso", Hips, new Vector3(0f, 0.08f, 0f));
            BuildTorso();
            BuildBelt();
            CapeTop = Add("Cape", Torso, new Vector3(0f, 0.4f, -0.07f));
            CapeTail = Add("Cape tail", CapeTop, new Vector3(0f, -0.4f, -0.035f));
            BuildCape();
            BuildQuiver();
            Head = Add("Head", Torso, new Vector3(0f, 0.53f, 0.012f));
            Mane = Add("Hair", Head, new Vector3(0f, 0.158f, -0.088f));
            BuildHead();
            BuildHair();
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                BuildArm(i, s);
                BuildLeg(i, s);
                Skirts[i] = Add(i == 0 ? "Right skirt" : "Left skirt", Hips, new Vector3(0f, 0.06f, 0f));
                BuildSkirt(Skirts[i], s * 48f, 48f, 0.3f);
            }
            SkirtBack = Add("Back skirt", Hips, new Vector3(0f, 0.06f, 0f));
            BuildSkirt(SkirtBack, 180f, 84f, 0.34f);
            LanternPart = Add("Lantern", Hips, new Vector3(-0.178f, 0.02f, 0.105f));
            BuildLantern(LanternPart);
            // The outer part points the bow; the inner one rolls it, which keeps the string clear of the arm.
            BowHold = Add("Bow hold", Forearms[1], new Vector3(0.022f, -0.319f, 0.004f));
            Bow = Add("Bow", BowHold, Vector3.zero);
            BuildBow();
            Nocked = Add("Nocked arrow", Bow, Vector3.zero);
            ArrowModel.Build(Nocked);
            Apply(default);
        }

        void BuildTorso()
        {
            Torso[Slot.LeafBrown].Surface(28, 18, true, (u, v) => Body(u * 360f, Mathf.Lerp(-0.14f, 0.52f, v)), new Vector3(0f, 0.2f, 0f), null, 6f, 4f);
            // Leaf scales, laid like roof tiles from the bottom up.
            for (int row = 0; row < 9; row++)
            {
                float y = 0.08f + row * 0.044f;
                int count = 20;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + (row % 2) * 0.5f) * 360f / count;
                    Vector3 root = Body(angle, y, 0.006f), below = Body(angle, y - 0.05f, 0.012f);
                    Torso[rng.Next() < 0.2f ? Slot.LeafBrown : Slot.LeafGreen].Leaf(root, below - root, Out(angle), 0.082f, 0.056f, 0.05f);
                }
            }
            // Laces crossing down the chest.
            for (int i = 0; i < 6; i++)
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 a = Body(s * 9f, 0.41f - i * 0.05f, 0.017f), b = Body(-s * 9f, 0.36f - i * 0.05f, 0.017f);
                    Torso[Slot.Rope].Tube(new[] { a, (a + b) * 0.5f + Vector3.forward * 0.004f, b }, new[] { 0.0028f, 0.0028f, 0.0028f }, 5);
                }
            // Neck.
            Torso[Slot.Skin].Sweep(Curve.Through(6, new Vector3(0f, 0.46f, -0.012f), new Vector3(0f, 0.52f, -0.008f), new Vector3(0f, 0.6f, -0.004f)),
                Curve.Radii(6, V(0.062f, 0.058f), V(0.049f, 0.05f), V(0.05f, 0.056f)), Vector3.right, 14, 4f, false, false);
            for (int s = -1; s <= 1; s += 2)
                Torso[Slot.Skin].Tube(new[] { new Vector3(s * 0.016f, 0.478f, 0.047f), new Vector3(s * 0.03f, 0.53f, 0.04f), new Vector3(s * 0.05f, 0.59f, 0f) }, new[] { 0.008f, 0.01f, 0.008f }, 5);

            // Leaf-cut mantle over the shoulders, short at the throat and long at the sides and back.
            Vector3 Mantle(float angle, float t, float lift)
            {
                float reach = t * Mathf.Lerp(0.5f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Mathf.Abs(Mathf.DeltaAngle(0f, angle)) - 12f) / 55f)));
                float a = angle * Mathf.Deg2Rad, spread = Mathf.Pow(reach, 0.75f), fold = Mathf.Sin(a * 9f) * 0.007f * reach;
                return new Vector3(Mathf.Sin(a) * (Mathf.Lerp(0.074f, 0.282f, spread) + lift + fold), Mathf.Lerp(0.5f, 0.27f, Mathf.Pow(reach, 1.9f)) + lift * 0.6f, Mathf.Cos(a) * (Mathf.Lerp(0.07f, 0.168f, spread) + lift + fold) - 0.01f);
            }
            Torso[Slot.Cloak].Surface(42, 9, true, (u, v) => Mantle(u * 360f, v, 0f), new Vector3(0f, 0.2f, 0f), null, 7f, 1.5f);
            for (int row = 4; row >= 0; row--)
            {
                float t = 0.98f - row * 0.18f;
                int count = 30 - row * 3;
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + (row % 2) * 0.5f + rng.Signed() * 0.2f) * 360f / count;
                    Vector3 root = Mantle(angle, t - 0.12f, 0.006f), next = Mantle(angle, t + 0.02f, 0.01f);
                    Torso[AnyLeaf()].Leaf(root, next - root, Out(angle) + Vector3.up * 0.9f, rng.Range(0.085f, 0.115f), rng.Range(0.045f, 0.062f), -0.12f, true);
                }
            }
            // The hood, thrown back.
            Torso[Slot.Cloak].Surface(30, 10, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, back = Mathf.Clamp01(-Mathf.Cos(a)), b = v * Mathf.PI * 2f, thick = 0.02f + back * 0.024f + 0.004f * Mathf.Sin(a * 7f + 1f);
                float ring = 0.083f + back * 0.012f + Mathf.Cos(b) * thick;
                return new Vector3(Mathf.Sin(a) * ring * 1.06f, 0.497f - back * 0.018f + Mathf.Sin(b) * thick * 0.95f, Mathf.Cos(a) * ring - 0.004f);
            }, new Vector3(0f, 0.3f, 0f), null, 5f, 1f);
            Vector3 hood = new Vector3(0f, 0.425f, -0.15f);
            Torso[Slot.Cloak].Surface(28, 20, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, p = v * Mathf.PI, x = Mathf.Sin(p) * Mathf.Sin(a), y = Mathf.Cos(p), z = Mathf.Sin(p) * Mathf.Cos(a);
                // Drooping folds, deepest in the middle.
                float fold = 1f + 0.07f * Mathf.Sin(y * 13f + x * x * 9f) * (1f - y * y);
                return hood + new Vector3(x * 0.112f * (1f - y * 0.12f), y * 0.098f + x * x * 0.02f, z * 0.046f) * fold;
            }, hood, null, 3f, 1.5f);
            Torso[Slot.Bone].Tube(new[] { new Vector3(-0.026f, 0.468f, 0.108f), new Vector3(0f, 0.463f, 0.116f), new Vector3(0.026f, 0.468f, 0.108f) }, new[] { 0.004f, 0.007f, 0.003f }, 8, 0f, 0, true);
        }

        void BuildBelt()
        {
            void Belt(float y, float tilt, float width)
            {
                var path = new Vector3[29];
                var radii = new Vector2[29];
                for (int i = 0; i <= 28; i++)
                {
                    float angle = i % 28 * (360f / 28f);
                    path[i] = Body(angle, y + Mathf.Sin(angle * Mathf.Deg2Rad) * tilt, 0.033f) + new Vector3(0f, 0.08f, 0f);
                    radii[i] = V(width, 0.006f);
                }
                Hips[Slot.Leather].Sweep(path, radii, Vector3.up, 6, 8f, false, false);
            }
            Belt(-0.035f, 0f, 0.026f);
            Belt(-0.06f, 0.03f, 0.015f);
            Belt(-0.065f, -0.028f, 0.013f);
            Hips[Slot.Brass].Box(Body(4f, -0.035f, 0.04f) + Vector3.up * 0.08f, new Vector3(0.05f, 0.058f, 0.008f), 0.95f);
            Hips[Slot.DarkMetal].Box(Body(4f, -0.035f, 0.045f) + Vector3.up * 0.08f, new Vector3(0.03f, 0.036f, 0.006f));
            foreach (float angle in new[] { 62f, 100f, 236f })
            {
                Vector3 at = Body(angle, -0.075f, 0.06f) + Vector3.up * 0.08f;
                float big = angle == 100f ? 1.15f : 0.95f;
                Hips[Slot.Leather].Place(at, new Vector3(0f, angle, 0f), big).Sweep(Curve.Through(7, new Vector3(0f, -0.055f, 0f), new Vector3(0f, -0.02f, 0.004f), new Vector3(0f, 0.035f, 0f)), Curve.Radii(7, V(0.03f, 0.018f), V(0.042f, 0.028f), V(0.034f, 0.018f)), Vector3.right, 14, 9f);
                Hips[Slot.LeafBrown].Place(at, new Vector3(0f, angle, 0f), big).Leaf(new Vector3(0f, 0.04f, 0.012f), new Vector3(0f, -1f, 0.32f), Vector3.forward, 0.074f, 0.088f, -0.2f);
                Hips[Slot.Bone].Place(at, new Vector3(0f, angle, 0f), big).Blob(new Vector3(0f, -0.022f, 0.034f), new Vector3(0.0065f, 0.0065f, 0.005f), 0f, 0, 5, 8);
            }
            // Knife, on the left beside the lantern.
            Vector3 hip = Body(-30f, -0.08f, 0.05f) + Vector3.up * 0.08f;
            Hips[Slot.Leather].Place(hip, new Vector3(-6f, -30f, 9f)).Sweep(Curve.Through(6, new Vector3(0f, 0.03f, 0f), new Vector3(0.002f, -0.08f, 0f), new Vector3(0.008f, -0.175f, 0f)), Curve.Radii(6, V(0.019f, 0.01f), V(0.017f, 0.008f), V(0.004f, 0.003f)), Vector3.right, 10, 9f);
            Hips[Slot.Bone].Place(hip, new Vector3(-6f, -30f, 9f)).Tube(new[] { new Vector3(0f, 0.03f, 0f), new Vector3(-0.002f, 0.08f, 0f), new Vector3(-0.008f, 0.13f, 0f) }, new[] { 0.01f, 0.0115f, 0.014f }, 9);
            Hips[Slot.DarkMetal].Place(hip, new Vector3(-6f, -30f, 9f)).Box(new Vector3(0f, 0.035f, 0f), new Vector3(0.052f, 0.01f, 0.018f));
            // Seat of the trousers.
            Hips[Slot.Cloth].Surface(28, 8, true, (u, v) => Body(u * 360f, Mathf.Lerp(-0.16f, -0.02f, v), -0.004f) + Vector3.up * 0.08f, Vector3.zero, null, 5f, 1f);
        }

        void BuildSkirt(Part part, float middle, float spread, float length)
        {
            Vector3 Hang(float angle, float t, float lift) => Body(angle, -0.06f, 0.014f + t * 0.05f + lift + Mathf.Sin(angle * 0.16f) * 0.008f * t) + Vector3.up * (0.08f - t * length);
            part[Slot.Cloak].Surface(18, 6, false, (u, v) => Hang(middle + Mathf.Lerp(-spread, spread, u), v * 0.82f, 0f), new Vector3(0f, -0.1f, 0f), null, 3f, 1.5f);
            for (int row = 3; row >= 0; row--)
            {
                int count = Mathf.RoundToInt(spread / 7f);
                for (int i = 0; i <= count; i++)
                {
                    float angle = middle + Mathf.Lerp(-spread, spread, (i + (row % 2) * 0.5f) / (count + 0.5f)), t = 0.72f - row * 0.22f;
                    Vector3 root = Hang(angle, t, 0.004f), next = Hang(angle, t + 0.2f, 0.01f);
                    part[AnyLeaf(0.38f)].Leaf(root, next - root, Out(angle), rng.Range(0.1f, 0.16f), rng.Range(0.045f, 0.065f), 0.05f, true);
                }
            }
        }

        void BuildCape()
        {
            Vector3 Fall(float angle, float t, float lift)
            {
                float a = (180f + angle) * Mathf.Deg2Rad, fold = Mathf.Sin(angle * 0.17f + 0.6f) * Mathf.Lerp(0.004f, 0.02f, t) + lift;
                return new Vector3(Mathf.Sin(a) * (Mathf.Lerp(0.215f, 0.285f, t) + fold), -t * 0.82f, Mathf.Cos(a) * (Mathf.Lerp(0.085f, 0.145f, t) + fold));
            }
            void Half(Part part, float from, float to, Vector3 offset, int rows)
            {
                part[Slot.Cloak].Surface(26, 8, false, (u, v) => Fall(Mathf.Lerp(-84f, 84f, u), Mathf.Lerp(from, to, v), 0f) - offset, new Vector3(0f, -0.2f, 0.4f), null, 6f, 4f);
                for (int row = rows - 1; row >= 0; row--)
                {
                    int count = 13;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = Mathf.Lerp(-84f, 84f, (i + (row % 2) * 0.5f + rng.Signed() * 0.2f + 0.25f) / count), t = Mathf.Lerp(from, to, (row + 0.35f) / rows);
                        Vector3 root = Fall(angle, t, 0.006f), next = Fall(angle, t + 0.1f, 0.013f);
                        part[AnyLeaf(0.2f + t * 0.2f)].Leaf(root - offset, next - root, Out(180f + angle), rng.Range(0.12f, 0.17f), rng.Range(0.06f, 0.085f), 0.05f, true);
                    }
                }
            }
            Half(CapeTop, 0f, 0.5f, Vector3.zero, 5);
            Half(CapeTail, 0.47f, 0.93f, new Vector3(0f, -0.4f, -0.035f), 5);
        }

        void BuildQuiver()
        {
            Vector3 foot = new Vector3(-0.115f, 0.03f, -0.27f), mouth = new Vector3(0.125f, 0.47f, -0.262f), along = (mouth - foot).normalized;
            Torso[Slot.Leather].Sweep(Curve.Through(12, foot, Vector3.Lerp(foot, mouth, 0.5f) + new Vector3(0f, 0f, -0.006f), mouth), Curve.Radii(12, V(0.036f, 0.03f), V(0.05f, 0.04f), V(0.058f, 0.046f)), Vector3.right, 18, 8f, true, false);
            Torso[Slot.Pupil].Sweep(new[] { mouth - along * 0.03f, mouth - along * 0.025f }, new[] { V(0.055f, 0.043f), V(0.055f, 0.043f) }, Vector3.right, 18);
            foreach (float t in new[] { 0.06f, 0.34f, 0.7f, 0.98f })
            {
                Vector3 at = Vector3.Lerp(foot, mouth, t) + new Vector3(0f, 0f, -0.006f * Mathf.Sin(t * Mathf.PI));
                Vector2 size = Curve.Radii(21, V(0.036f, 0.03f), V(0.05f, 0.04f), V(0.058f, 0.046f))[Mathf.RoundToInt(t * 20f)] + V(0.004f, 0.004f);
                Torso[Slot.LeafBrown].Sweep(new[] { at - along * 0.012f, at - along * 0.009f, at + along * 0.009f, at + along * 0.012f }, new[] { size - V(0.003f, 0.003f), size, size, size - V(0.003f, 0.003f) }, Vector3.right, 18, 8f);
            }
            Vector3 back = Vector3.Cross(along, Vector3.right).normalized;
            if (back.z > 0f) back = -back;
            Vector3 sideways = Vector3.Cross(back, along);
            for (int i = 0; i < 5; i++) Torso[i % 2 == 0 ? Slot.LeafGreen : Slot.LeafBrown].Leaf(Vector3.Lerp(foot, mouth, 0.92f - i * 0.1f) + back * 0.05f, -along + sideways * (i % 2 == 0 ? 0.25f : -0.25f), back, 0.1f, 0.05f, 0.02f);
            for (int i = 0; i < QuiverSize; i++)
            {
                Part arrow = QuiverArrows[i] = Add("Quiver arrow", Torso, Vector3.zero);
                float spin = i * 2.4f, reach = 0.036f * Mathf.Sqrt(i / 11f);
                Vector3 lean = (along + sideways * Mathf.Cos(spin) * reach * 1.6f + back * Mathf.Sin(spin) * reach * 1.2f).normalized;
                Vector3 start = mouth - along * 0.05f + sideways * Mathf.Cos(spin) * reach + back * Mathf.Sin(spin) * reach * 0.75f, end = start + lean * rng.Range(0.2f, 0.245f);
                arrow[Slot.Thatch].Tube(new[] { start, end }, new[] { 0.0034f, 0.0034f }, 6);
                arrow[Slot.Bone].Tube(new[] { end, end + lean * 0.01f }, new[] { 0.0042f, 0.0036f }, 6);
                for (int f = 0; f < 3; f++)
                {
                    float turn = f * 2.094f + i;
                    Vector3 vane = sideways * Mathf.Cos(turn) + back * Mathf.Sin(turn);
                    arrow[Slot.Feather].Leaf(end - lean * 0.012f + vane * 0.008f, -lean + vane * 0.05f, Vector3.Cross(lean, vane), 0.092f, 0.024f);
                }
            }
            // The strap, over the right shoulder and down to the left hip.
            var strap = new Vector3[16];
            for (int i = 0; i < 16; i++)
            {
                float t = i / 15f;
                strap[i] = t < 0.15f ? Vector3.Lerp(new Vector3(0.12f, 0.475f, -0.14f), Body(28f, 0.475f, 0.05f), t / 0.15f) : Body(Mathf.Lerp(34f, -70f, (t - 0.15f) / 0.85f), Mathf.Lerp(0.46f, 0.02f, (t - 0.15f) / 0.85f), Mathf.Lerp(0.045f, 0.022f, Mathf.Clamp01(t * 2f)));
            }
            Torso[Slot.Leather].Sweep(strap, Curve.Radii(16, V(0.017f, 0.004f), V(0.017f, 0.004f)), Vector3.Cross(Vector3.forward, new Vector3(-0.6f, -0.8f, 0f)), 8, 9f);
        }

        void BuildHead()
        {
            Face.Skin(Head[Slot.Skin], Gaunt, 0f, 52, 46, 4f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Face.Eye(Head[Slot.EyeWhite], Head[Slot.Paint], Head[Slot.Iris], Head[Slot.Pupil], s, Gaunt, 29f, 5f);
                // Eyebrow, slanting up and out.
                Head[Slot.Hair].Sweep(Curve.Through(6, Lift(s * 0.013f, 0.1275f), Lift(s * 0.031f, 0.136f), Lift(s * 0.049f, 0.139f)), Curve.Radii(6, V(0.0036f, 0.0022f), V(0.0032f, 0.002f), V(0.0008f, 0.0008f)), Vector3.up, 5);
                BuildEar(s);
            }
            // Lips sit just above the skin so they can have their own colour.
            Face.Skin(Head[Slot.Paint], Gaunt, 0.0007f, 104, 90, 4f, p =>
            {
                if (p.z < 0.02f) return false;
                float wide = Mathf.Abs(p.x), torn = (Noise.Fbm(p.x * 190f + 40f, p.y * 90f + 40f, 3f, 3) - 0.5f) * 0.016f;
                bool band = p.y > 0.1f + torn + wide * 0.02f && p.y < 0.129f + torn * 0.7f + wide * 0.09f && wide > 0.009f;
                bool streak = wide > 0.029f && wide < 0.041f + torn && p.y > 0.066f + Mathf.Abs(torn) * 2f && p.y < 0.105f && Mathf.Repeat(wide * 1000f, 6f) < 3.8f;
                return band || streak;
            });

            static Vector3 Lift(float x, float y) => Face.Front(x, y, Gaunt) + new Vector3(0f, 0f, 0.0012f);
        }

        void BuildEar(float s)
        {
            Vector3 root = new Vector3(s * 0.0665f, 0.098f, -0.004f), tip = new Vector3(s * 0.136f, 0.178f, -0.062f);
            Vector3[] path = Curve.Through(14, root + new Vector3(0f, -0.022f, 0.004f), root + new Vector3(s * 0.012f, 0.012f, -0.006f), Vector3.Lerp(root, tip, 0.55f) + new Vector3(s * 0.002f, 0.002f, -0.004f), tip);
            var flat = new Vector3(s * 0.62f, -0.5f, 0.6f);
            Head[Slot.Skin].Sweep(path, Curve.Radii(14, V(0.009f, 0.005f), V(0.026f, 0.0055f), V(0.0165f, 0.004f), V(0.001f, 0.001f)), flat, 14);
            // The rolled rim, and the hollow it surrounds.
            var rim = new Vector3[14];
            var hollow = new Vector3[14];
            Vector2[] width = Curve.Radii(14, V(0.009f, 0f), V(0.026f, 0f), V(0.0165f, 0f), V(0.001f, 0f));
            for (int i = 0; i < 14; i++)
            {
                Vector3 forward = (path[Mathf.Min(i + 1, 13)] - path[Mathf.Max(i - 1, 0)]).normalized, across = (flat - forward * Vector3.Dot(flat, forward)).normalized, face = Vector3.Cross(forward, across) * s;
                if (face.x * s < 0f) face = -face;
                rim[i] = path[i] - across * width[i].x * 0.9f + face * 0.003f;
                hollow[i] = path[i] + across * width[i].x * 0.12f + face * 0.0036f;
            }
            Head[Slot.Skin].Tube(rim, Curve.Taper(14, 0.0042f, 0.0012f), 7);
            Head[Slot.LeafBrown].Sweep(new[] { hollow[3], hollow[5], hollow[7], hollow[9] }, new[] { V(0.002f, 0.0016f), V(0.0085f, 0.0022f), V(0.0055f, 0.002f), V(0.001f, 0.001f) }, flat, 8);
            for (int i = 0; i < 2; i++) Head[Slot.Brass].Tube(new[] { path[8 + i * 2] - Vector3.up * 0.0165f, path[8 + i * 2] + Vector3.up * 0.0005f }, new[] { 0.0022f, 0.0022f }, 6);
        }

        void BuildHair()
        {
            // Where the hair starts: a peak at the front, back past the temples and round behind the ears.
            static float Line(float turn)
            {
                float a = Mathf.Abs(turn);
                return a < 40f ? Mathf.Lerp(0.18f, 0.189f, a / 40f) : a < 78f ? Mathf.Lerp(0.189f, 0.142f, (a - 40f) / 38f) : a < 112f ? Mathf.Lerp(0.142f, 0.128f, (a - 78f) / 34f) : Mathf.Lerp(0.128f, 0.05f, Mathf.Clamp01((a - 112f) / 30f));
            }
            Face.Skin(Head[Slot.Hair], Gaunt, 0.0045f, 52, 44, 5f, p => p.y > Line(Mathf.Atan2(p.x, p.z) * Mathf.Rad2Deg) + 0.009f + 0.005f * Mathf.Sin(p.x * 900f));
            Vector3 knot = Mane.RestPosition;
            for (int i = 0; i < 108; i++)
            {
                float turn = Mathf.Lerp(-172f, 172f, (i + rng.Next() * 0.8f) / 108f), high = Line(turn) + rng.Range(-0.001f, 0.016f), a = turn * Mathf.Deg2Rad;
                Vector3 from = new Vector3(Mathf.Sin(a) * 0.075f, high - 0.118f, Mathf.Cos(a) * 0.09f).normalized, to = (knot - new Vector3(0f, 0.118f, 0f)).normalized;
                float loft = rng.Range(0.006f, 0.0125f);
                var path = new Vector3[7];
                for (int k = 0; k < 7; k++)
                {
                    float t = k / 6f;
                    Vector3 direction = Vector3.Lerp(from, to, t);
                    // Go over the crown instead of cutting through it.
                    direction = (direction + Vector3.up * Mathf.Sin(t * Mathf.PI) * Mathf.Lerp(0.55f, 0.12f, Mathf.Clamp01(Mathf.Abs(turn) / 120f))).normalized;
                    path[k] = Face.Point(direction, Gaunt) + direction * (loft * Mathf.Clamp01(t * 6f + 0.3f));
                }
                Head[Slot.Hair].Sweep(path, Curve.Radii(7, V(0.003f, 0.0018f), V(0.0076f, 0.0038f), V(0.0048f, 0.0034f)), Vector3.Cross(Vector3.up, from), 5, 9f);
            }
            // The long tail, on its own part so it can sway.
            for (int i = 0; i < 54; i++)
            {
                float spin = i * 2.4f, reach = Mathf.Sqrt(i / 54f), length = rng.Range(0.26f, 0.42f) * (1f - reach * 0.18f), x = Mathf.Cos(spin) * reach, z = Mathf.Sin(spin) * reach;
                Mane[Slot.Hair].Sweep(Curve.Through(7, new Vector3(x * 0.014f, z * 0.012f, 0.008f), new Vector3(x * 0.03f, -0.012f + z * 0.018f, -0.034f - z * 0.012f), new Vector3(x * 0.052f, -0.13f, -0.092f - z * 0.022f), new Vector3(x * 0.07f + rng.Signed() * 0.014f, -length, -0.128f - z * 0.026f + rng.Signed() * 0.012f)),
                    Curve.Radii(7, V(0.0042f, 0.0034f), V(0.0088f, 0.0048f), V(0.0078f, 0.0042f), V(0.0008f, 0.0008f)), Vector3.right, 5, 9f, false, false);
            }
            Mane[Slot.Leather].Sweep(new[] { new Vector3(0f, 0.004f, 0.004f), new Vector3(0f, -0.004f, -0.018f) }, new[] { V(0.021f, 0.019f), V(0.023f, 0.021f) }, Vector3.right, 10, 9f);
            for (int s = -1; s <= 1; s += 2)
            {
                Braid(Head, new Vector3(s * 0.064f, 0.158f, 0.03f), new Vector3(s * 0.082f, 0.09f, 0.036f), new Vector3(s * 0.079f, -0.005f, 0.05f), new Vector3(s * 0.084f, -0.085f, 0.072f));
                Braid(Mane, new Vector3(s * 0.022f, -0.01f, -0.035f), new Vector3(s * 0.05f, -0.12f, -0.12f), new Vector3(s * 0.062f, -0.25f, -0.145f), new Vector3(s * 0.07f, -0.36f, -0.155f));
            }
        }

        static void Braid(Part part, params Vector3[] keys)
        {
            const int count = 20;
            Vector3[] core = Curve.Through(count, keys);
            for (int strand = 0; strand < 3; strand++)
            {
                var path = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float phase = i * 1.05f + strand * 2.094f;
                    path[i] = core[i] + new Vector3(Mathf.Cos(phase) * 0.0048f, 0f, Mathf.Sin(phase * 2f) * 0.0028f);
                }
                part[Slot.Hair].Tube(path, Curve.Taper(count, 0.0048f, 0.0036f), 5);
            }
            foreach (int i in new[] { 8, 18 })
                part[i == 8 ? Slot.Bone : Slot.Brass].Tube(new[] { core[i - 1], core[i], core[i + 1] }, new[] { 0.0078f, 0.0085f, 0.0078f }, 7, 0f, 0, true);
        }

        void BuildArm(int i, float s)
        {
            Arms[i] = Add(i == 0 ? "Right arm" : "Left arm", Torso, new Vector3(s * 0.182f, 0.405f, -0.004f));
            var elbow = new Vector3(s * 0.035f, -0.285f, 0f);
            Arms[i][Slot.Skin].Blob(new Vector3(s * 0.004f, -0.012f, 0f), new Vector3(0.047f, 0.05f, 0.049f), 0f, 0, 8, 12);
            Arms[i][Slot.Skin].Sweep(Curve.Through(10, Vector3.zero, new Vector3(s * 0.017f, -0.1f, 0.004f), new Vector3(s * 0.026f, -0.19f, 0.002f), elbow),
                Curve.Radii(10, V(0.045f, 0.043f), V(0.048f, 0.042f), V(0.045f, 0.039f), V(0.035f, 0.033f)), Vector3.forward, 12);
            Arms[i][Slot.Leather].Sweep(new[] { new Vector3(s * 0.0205f, -0.15f, 0.003f), new Vector3(s * 0.0225f, -0.172f, 0.003f) }, new[] { V(0.05f, 0.044f), V(0.049f, 0.043f) }, Vector3.forward, 12, 8f);
            for (int leaf = 0; leaf < 9; leaf++)
            {
                float angle = s * 90f + (leaf % 3 - 1) * 42f;
                Vector3 outward = Out(angle);
                Arms[i][AnyLeaf()].Leaf(new Vector3(s * 0.004f, 0.045f - leaf / 3 * 0.032f, 0f) + outward * (0.044f + leaf / 3 * 0.008f), Vector3.down + outward * 0.22f, outward + Vector3.up * 0.2f, 0.12f, 0.07f, -0.04f, true);
            }

            Part fore = Forearms[i] = Add(i == 0 ? "Right forearm" : "Left forearm", Arms[i], elbow);
            fore[Slot.Skin].Blob(Vector3.zero, new Vector3(0.0345f, 0.036f, 0.0355f), 0f, 0, 7, 10);
            fore[Slot.Skin].Sweep(Curve.Through(9, Vector3.zero, new Vector3(0f, -0.08f, 0.002f), new Vector3(0f, -0.235f, 0f)), Curve.Radii(9, V(0.035f, 0.034f), V(0.041f, 0.037f), V(0.026f, 0.021f)), Vector3.forward, 12);
            // Laced bracer.
            Vector2[] sleeve = Curve.Radii(9, V(0.048f, 0.044f), V(0.044f, 0.04f), V(0.034f, 0.03f));
            fore[Slot.Leather].Sweep(Curve.Through(9, new Vector3(0f, -0.045f, 0.002f), new Vector3(0f, -0.225f, 0f)), sleeve, Vector3.forward, 12, 8f);
            for (int turn = 0; turn < 2; turn++)
            {
                var lace = new Vector3[24];
                for (int k = 0; k < 24; k++)
                {
                    float t = k / 23f, a = t * Mathf.PI * 8f * (turn == 0 ? 1f : -1f);
                    Vector2 r = Vector2.Lerp(V(0.0515f, 0.0475f), V(0.0385f, 0.0345f), t);
                    lace[k] = new Vector3(Mathf.Cos(a) * r.y, Mathf.Lerp(-0.055f, -0.215f, t), Mathf.Sin(a) * r.x);
                }
                fore[Slot.Rope].Tube(lace, Curve.Taper(24, 0.0024f, 0.0024f), 4);
            }
            foreach (float y in new[] { -0.05f, -0.22f })
            {
                float r = y > -0.1f ? 0.049f : 0.0365f;
                fore[Slot.LeafBrown].Sweep(new[] { new Vector3(0f, y + 0.008f, 0.001f), new Vector3(0f, y - 0.008f, 0.001f) }, new[] { V(r + 0.002f, r - 0.002f), V(r + 0.002f, r - 0.002f) }, Vector3.forward, 12, 8f);
            }
            for (int leaf = 0; leaf < 3; leaf++) fore[Slot.LeafGreen].Leaf(new Vector3(s * (0.036f + 0.004f * (2 - leaf)), -0.17f + leaf * 0.045f, 0f), new Vector3(s * 0.22f, 1f, 0f), new Vector3(s, 0f, 0f), 0.09f, 0.056f, 0.03f);
            BuildHand(fore, s, i == 0 ? 24f : 68f);
        }

        void BuildHand(Part part, float s, float curl)
        {
            part[Slot.Skin].Sweep(Curve.Through(9, new Vector3(0f, -0.225f, 0f), new Vector3(0f, -0.262f, 0.002f), new Vector3(0f, -0.312f, 0.003f)), Curve.Radii(9, V(0.026f, 0.02f), V(0.037f, 0.0165f), V(0.038f, 0.0125f)), Vector3.forward, 14);
            float[] lengths = { 0.031f, 0.0355f, 0.0335f, 0.026f };
            for (int f = 0; f < 4; f++)
            {
                Vector3 at = new Vector3(s * 0.001f, -0.308f + Mathf.Abs(f - 1.2f) * -0.0015f + (f == 3 ? 0.007f : 0f), 0.0295f - f * 0.0182f);
                Finger(part, at, Vector3.down, new Vector3(-s, 0f, 0f), lengths[f], f == 3 ? 0.0075f : 0.0088f, curl + f * 3f);
                part[Slot.Skin].Blob(at + new Vector3(s * 0.004f, 0.003f, 0f), new Vector3(0.009f, 0.01f, 0.0095f), 0f, 0, 7, 10);
            }
            bool grips = curl > 50f;
            Finger(part, new Vector3(-s * 0.006f, -0.264f, 0.027f), grips ? new Vector3(-s, -0.45f, 0.25f) : new Vector3(-s * 0.3f, -0.85f, 0.42f), grips ? new Vector3(0f, -1f, -0.25f) : new Vector3(-s, 0f, -0.35f), 0.03f, 0.0105f, grips ? 42f : 12f);
        }

        /// <summary>Three joints, each bent a little further toward the palm.</summary>
        static void Finger(Part part, Vector3 at, Vector3 along, Vector3 palm, float length, float radius, float curl)
        {
            along = along.normalized;
            palm = (palm - along * Vector3.Dot(palm, along)).normalized;
            var path = new Vector3[10];
            path[0] = at;
            float bend = curl * 0.35f;
            for (int k = 1; k < 10; k++)
            {
                if (k == 4 || k == 7) bend += curl;
                float a = (bend + (k % 3 == 0 ? curl * 0.4f : 0f)) * Mathf.Deg2Rad;
                path[k] = path[k - 1] + (along * Mathf.Cos(a) + palm * Mathf.Sin(a)) * (length * (k < 4 ? 1f : k < 7 ? 0.72f : 0.58f) / 3f);
            }
            part[Slot.Skin].Sweep(path, Curve.Radii(10, V(1f, 0.95f) * radius, V(0.95f, 0.9f) * radius, V(0.88f, 0.82f) * radius, V(0.55f, 0.5f) * radius), Vector3.Cross(along, palm), 6);
        }

        void BuildLeg(int i, float s)
        {
            Part thigh = Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 0.088f, -0.02f, 0f));
            var knee = new Vector3(s * 0.006f, -0.43f, 0.004f);
            var folds = new Vector2[14];
            for (int k = 0; k < 14; k++)
            {
                float t = k / 13f;
                folds[k] = Vector2.Lerp(V(0.092f, 0.084f), V(0.058f, 0.057f), Mathf.SmoothStep(0f, 1f, t)) * (1f + 0.035f * Mathf.Sin(k * 2.9f + i) * (0.3f + t));
            }
            thigh[Slot.Cloth].Sweep(Curve.Through(14, new Vector3(0f, 0.02f, 0f), new Vector3(s * 0.006f, -0.2f, 0.012f), knee), folds, Vector3.forward, 14, 5f);
            thigh[Slot.Cloth].Blob(knee, new Vector3(0.056f, 0.058f, 0.058f), 0.05f, i, 7, 12);

            Part shin = Shins[i] = Add(i == 0 ? "Right boot" : "Left boot", thigh, knee);
            Vector3[] calf = Curve.Through(12, new Vector3(0f, 0.01f, 0f), new Vector3(s * 0.003f, -0.11f, -0.014f), new Vector3(0f, -0.25f, -0.008f), new Vector3(0f, -0.4f, 0f));
            Vector2[] boot = Curve.Radii(12, V(0.057f, 0.054f), V(0.064f, 0.056f), V(0.05f, 0.046f), V(0.044f, 0.04f));
            shin[Slot.Leather].Sweep(calf, boot, Vector3.forward, 14, 7f);
            // Cross-wrapped straps, thicker toward the knee.
            for (int turn = 0; turn < 2; turn++)
            {
                var wrap = new Vector3[40];
                for (int k = 0; k < 40; k++)
                {
                    float t = k / 39f, a = t * Mathf.PI * 13f * (turn == 0 ? 1f : -1f) + i, row = Mathf.Lerp(1f, 10.5f, t);
                    int r = (int)row;
                    Vector3 middle = Vector3.Lerp(calf[r], calf[r + 1], row - r);
                    Vector2 size = Vector2.Lerp(boot[r], boot[r + 1], row - r) + V(0.004f, 0.004f);
                    wrap[k] = middle + new Vector3(Mathf.Cos(a) * size.y, 0f, Mathf.Sin(a) * size.x);
                }
                shin[Slot.LeafBrown].Sweep(wrap, Curve.Radii(40, V(0.0085f, 0.003f), V(0.007f, 0.003f)), Vector3.up, 5, 9f);
            }
            // Leaf knee guard.
            for (int leaf = 0; leaf < 5; leaf++)
            {
                float angle = (leaf - 2) * 30f;
                shin[leaf % 2 == 0 ? Slot.LeafGreen : Slot.LeafBrown].Leaf(new Vector3(0f, -0.075f, 0f) + Out(angle) * 0.063f, Vector3.up + Out(angle) * 0.16f, Out(angle), 0.135f - Mathf.Abs(leaf - 2) * 0.015f, 0.062f, 0f);
                shin[Slot.LeafGreen].Leaf(new Vector3(0f, -0.04f, 0f) + Out(angle) * 0.066f, Vector3.down + Out(angle) * 0.05f, Out(angle), 0.105f, 0.05f, 0.04f);
            }
            shin[Slot.Leather].Sweep(Curve.Through(12, new Vector3(0f, -0.398f, -0.064f), new Vector3(0f, -0.385f, -0.012f), new Vector3(s * 0.002f, -0.405f, 0.066f), new Vector3(s * 0.004f, -0.422f, 0.135f), new Vector3(s * 0.002f, -0.432f, 0.182f)),
                Curve.Radii(12, V(0.026f, 0.03f), V(0.039f, 0.055f), V(0.043f, 0.042f), V(0.044f, 0.026f), V(0.022f, 0.012f)), Vector3.right, 12, 7f);
            shin[Slot.Leather].Sweep(Curve.Through(9, new Vector3(0f, -0.438f, -0.084f), new Vector3(s * 0.001f, -0.441f, 0.02f), new Vector3(s * 0.004f, -0.44f, 0.12f), new Vector3(s * 0.002f, -0.436f, 0.196f)), Curve.Radii(9, V(0.024f, 0.017f), V(0.04f, 0.018f), V(0.048f, 0.017f), V(0.02f, 0.012f)), Vector3.right, 9);
            foreach (float z in new[] { 0.03f, 0.075f })
                shin[Slot.LeafBrown].Sweep(Curve.Through(9, new Vector3(-0.046f, -0.44f, z), new Vector3(0f, -0.352f + (z - 0.03f) * -0.35f, z - 0.01f), new Vector3(0.046f, -0.44f, z)), Curve.Radii(9, V(0.009f, 0.003f), V(0.009f, 0.003f)), Vector3.forward, 6, 9f);
        }

        static void BuildLantern(Part part)
        {
            part[Slot.Brass].Tube(new[] { new Vector3(0f, 0.028f, -0.004f), new Vector3(0.018f, 0.004f, 0f), new Vector3(0f, -0.028f, 0f), new Vector3(-0.018f, 0.004f, 0f), new Vector3(0f, 0.028f, -0.004f) }, Curve.Taper(5, 0.0028f, 0.0028f), 6);
            part[Slot.Brass].Lathe(20, false, V(0.03f, -0.19f), V(0.046f, -0.182f), V(0.047f, -0.17f), V(0.037f, -0.158f));
            part[Slot.Brass].Lathe(20, false, V(0.036f, -0.082f), V(0.046f, -0.072f), V(0.043f, -0.06f), V(0.026f, -0.044f), V(0.013f, -0.038f), V(0.012f, -0.026f), V(0.004f, -0.022f));
            for (int i = 0; i < 6; i++)
            {
                Vector3 outward = Out(i * 60f);
                part[Slot.Brass].Tube(new[] { outward * 0.038f + Vector3.down * 0.162f, outward * 0.047f + Vector3.down * 0.12f, outward * 0.038f + Vector3.down * 0.078f }, Curve.Taper(3, 0.0026f, 0.0026f), 6);
            }
            part[Slot.Lantern].Lathe(16, false, V(0.031f, -0.16f), V(0.038f, -0.12f), V(0.031f, -0.08f));
        }

        /// <summary>A strung recurve in its own space: limbs along Y, the archer on the -Z side.</summary>
        void BuildBow()
        {
            const float brace = -Brace;
            for (int s = -1; s <= 1; s += 2)
            {
                // Each limb bends at the grip. The string is hung from its tip in two halves that meet at the arrow.
                Part part = Limbs[s > 0 ? 0 : 1] = Add(s > 0 ? "Upper limb" : "Lower limb", Bow, Vector3.zero), cord = Strings[s > 0 ? 0 : 1] = Add("Bowstring", part, new Vector3(0f, s * StringHalf, brace));
                Vector3[] limb = Curve.Through(18, new Vector3(0f, 0f, 0f), new Vector3(0f, s * 0.13f, 0.012f), new Vector3(0f, s * 0.3f, -0.018f), new Vector3(0f, s * 0.47f, -0.088f), new Vector3(0f, s * 0.6f, -0.158f), new Vector3(0f, s * 0.68f, -0.158f), new Vector3(0f, s * 0.735f, -0.108f));
                var size = Curve.Radii(18, V(0.013f, 0.0165f), V(0.0165f, 0.0125f), V(0.0165f, 0.0095f), V(0.0125f, 0.0075f), V(0.0088f, 0.0068f), V(0.0075f, 0.007f));
                part[Slot.Timber].Sweep(limb, size, Vector3.right, 9, 7f);
                // A vine carved along the limb, with small leaves.
                var vine = new Vector3[13];
                for (int k = 0; k < 13; k++) vine[k] = limb[k + 3] + new Vector3(Mathf.Sin(k * 1.3f) * 0.011f, 0f, 0.0105f);
                part[Slot.LeafBrown].Tube(vine, Curve.Taper(13, 0.0034f, 0.002f), 5);
                for (int k = 1; k < 12; k += 2) part[Slot.LeafGreen].Leaf(vine[k], new Vector3(k % 2 == 0 ? 0.5f : -0.5f, s, 0f), Vector3.forward, 0.036f, 0.015f, 0.1f);
                // Antler tip and its spur.
                part[Slot.Bone].Tube(Curve.Through(7, limb[16], new Vector3(0f, s * 0.745f, -0.1f), new Vector3(0f, s * 0.785f, -0.05f), new Vector3(0f, s * 0.8f, 0.005f)), Curve.Taper(7, 0.0098f, 0.0022f), 7, 0f, 0, true);
                part[Slot.Bone].Tube(new[] { new Vector3(0f, s * 0.752f, -0.092f), new Vector3(0f, s * 0.79f, -0.105f), new Vector3(0f, s * 0.815f, -0.1f) }, new[] { 0.0065f, 0.0045f, 0.001f }, 6);
                foreach (int k in new[] { 3, 9, 14 })
                    part[Slot.Leather].Sweep(new[] { limb[k] - (limb[k + 1] - limb[k]) * 0.4f, limb[k] + (limb[k + 1] - limb[k]) * 0.4f }, new[] { size[k] + V(0.003f, 0.003f), size[k] + V(0.003f, 0.003f) }, Vector3.right, 9, 9f);
                cord[Slot.Rope].Tube(new[] { Vector3.zero, new Vector3(0f, -s * (StringHalf - 0.05f), 0f), new Vector3(0f, -s * StringHalf, 0f) }, new[] { 0.0018f, 0.0024f, 0.0034f }, 5);
            }
            for (int k = -5; k <= 5; k++) Bow[Slot.Leather].Blob(new Vector3(0f, k * 0.0125f, 0.0015f), new Vector3(0.0165f, 0.0078f, 0.0195f), 0f, 0, 5, 10);
            Limbs[0][Slot.Feather].Leaf(new Vector3(0.006f, 0.6f, -0.15f), new Vector3(0.3f, -1f, 0.1f), Vector3.right, 0.11f, 0.024f, 0.1f);
        }

        public struct Pose
        {
            public float Stride, Speed, Swim, Stagger, Time;
            /// <summary>How far the bow is up, how far the string is back, and how steeply the arrow points, in degrees above level.</summary>
            public float Aim, Draw, AimPitch;
            /// <summary>0 upright, 1 low to the ground.</summary>
            public float Crouch;
            /// <summary>0 to 1: how far into the sprint stroke, and how far under water.</summary>
            public float Sprint, Dive;
            /// <summary>Degrees the free arm has swung through its overarm stroke.</summary>
            public float Stroke;
            public bool HasArrow;
            /// <summary>Arrows used up, so an untouched pose shows a full quiver.</summary>
            public int Spent;
            /// <summary>Horizontal pull on the belt lantern in hunter local space (x right, y forward): toward a freed sprite, away from a Blank one.</summary>
            public Vector2 LanternLean;
        }

        public void Apply(in Pose pose)
        {
            float gait = Mathf.Clamp01(pose.Speed / 5f), swing = Mathf.Sin(pose.Stride) * 34f * gait, breath = Mathf.Sin(pose.Time * 1.4f);
            Hips.Position = Hips.RestPosition + new Vector3(0f, Mathf.Abs(Mathf.Cos(pose.Stride)) * 0.04f * gait - 0.02f, 0f);
            // Swimming leans forward, sprinting lies flat along the surface and diving points slightly down on the way under.
            float flat = Mathf.Max(pose.Sprint, pose.Dive) * pose.Swim, tilt = pose.Swim * 48f + pose.Sprint * pose.Swim * (1f - pose.Dive) * 30f + pose.Dive * 42f;
            Hips.Position += new Vector3(0f, 0.33f * pose.Sprint * pose.Swim * (1f - pose.Dive), 0f);
            Hips.Euler = new Vector3(tilt + pose.Stagger * 30f, 0f, pose.Stagger * Mathf.Sin(pose.Time * 7f) * 9f);
            Torso.Euler = new Vector3(3f + gait * 9f + breath, Mathf.Sin(pose.Stride) * 6f * gait, 0f);
            Head.Euler = new Vector3(-pose.Swim * 40f - flat * 18f - gait * 6f - breath * 0.6f, Mathf.Sin(pose.Time * 0.43f) * 7f * (1f - gait), 0f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, kick = Mathf.Sin(pose.Stride * (1.3f + pose.Sprint) + i * Mathf.PI) * 24f * pose.Swim, thigh = -swing * s * (1f - pose.Swim) + kick;
                Thighs[i].Euler = new Vector3(thigh - 2f, 0f, s * 2f);
                Shins[i].Euler = new Vector3((Mathf.Max(0f, Mathf.Cos(pose.Stride + i * Mathf.PI)) * 46f * gait + 4f) * (1f - pose.Swim) + 12f * pose.Swim, 0f, 0f);
                // The skirt lifts ahead of the thigh so the leg does not cut through it.
                Skirts[i].Euler = new Vector3(Mathf.Min(0f, thigh * 0.8f) + breath * 0.5f, 0f, 0f);
            }
            SkirtBack.Euler = new Vector3(Mathf.Abs(swing) * 0.62f + breath * 0.5f, 0f, 0f);

            if (pose.Crouch > 0f)
            {
                // Down on a bent front leg with the back knee trailing, chest low and eyes up.
                float c = Mathf.SmoothStep(0f, 1f, pose.Crouch) * (1f - pose.Swim), step = Mathf.Sin(pose.Stride) * 17f * Mathf.Clamp01(pose.Speed);
                Hips.Position += new Vector3(0f, -0.27f * c, 0f);
                Torso.Euler += new Vector3(34f * c * (1f - pose.Aim * 0.7f), 0f, 0f);
                Head.Euler += new Vector3(-30f * c * (1f - pose.Aim * 0.7f), 0f, 0f);
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f, lead = i == 1 ? 1f : 0f;
                    Thighs[i].Euler = Vector3.Lerp(Thighs[i].Euler, new Vector3(Mathf.Lerp(4f, -64f, lead) - step * s, 0f, s * 5f), c);
                    Shins[i].Euler = Vector3.Lerp(Shins[i].Euler, new Vector3(Mathf.Lerp(63f, 67f, lead) + step * s * 0.5f, 0f, 0f), c);
                    Skirts[i].Euler = Vector3.Lerp(Skirts[i].Euler, new Vector3(lead * -56f - step * s * 0.6f, 0f, 0f), c);
                }
            }

            Arms[0].Euler = new Vector3(swing * 0.8f - 4f - pose.Swim * (70f + Mathf.Sin(pose.Stride) * 40f * (1f - pose.Sprint)) + pose.Stroke, 0f, 11f);
            Forearms[0].Euler = new Vector3(-14f - gait * 34f, 0f, -4f);
            // The bow arm swings less, and holds the bow clear of the water when swimming. Lying flat, the bow points ahead to cut the water.
            Arms[1].Euler = new Vector3(4f - swing * 0.35f - pose.Swim * 100f, 0f, -13f);
            Forearms[1].Euler = new Vector3(-20f - gait * 14f - pose.Swim * 20f, 0f, 4f);
            Bow.Euler = new Vector3(0f, 62f, 0f);
            BowHold.Euler = new Vector3(128f - gait * 10f - pose.Swim * 60f - flat * 72f, 0f, 0f);

            for (int i = 0; i < QuiverSize; i++) QuiverArrows[i].Hidden = i >= QuiverSize - pose.Spent - (pose.HasArrow ? 1 : 0);
            Nocked.Hidden = !pose.HasArrow;
            float back = Brace + pose.Draw * FullDraw;
            BendBow(back);
            if (pose.Aim > 0f) AimBow(pose, back);

            float trail = (gait * 15f + pose.Swim * 12f) * (1f - flat * 0.85f), flutter = Mathf.Sin(pose.Stride * 2f) * 4f * gait;
            CapeTop.Euler = new Vector3(trail * 0.6f + flutter * 0.5f + breath * 0.8f, 0f, Mathf.Sin(pose.Stride) * 2.5f * gait);
            CapeTail.Euler = new Vector3(trail + flutter + Mathf.Sin(pose.Time * 1.1f) * 1.4f, 0f, Mathf.Sin(pose.Stride - 0.7f) * 4f * gait);
            Mane.Euler = new Vector3(gait * 14f + Mathf.Sin(pose.Stride * 2f - 0.6f) * 5f * gait + breath, 0f, Mathf.Sin(pose.Stride - 0.5f) * 6f * gait);
            Vector2 pull = pose.LanternLean.sqrMagnitude > 1f ? pose.LanternLean.normalized : pose.LanternLean;
            float shiver = pull.sqrMagnitude > 0.01f ? Mathf.Sin(pose.Time * 9.5f) * 2.2f * pull.magnitude : 0f;
            LanternPart.Euler = new Vector3(
                -tilt - gait * 6f + Mathf.Sin(pose.Stride * 2f - 0.8f) * 9f * gait - pull.y * 34f + shiver,
                0f,
                Mathf.Sin(pose.Stride - 0.8f) * 8f * gait - pull.x * 34f);
        }

        const float Brace = 0.165f, StringHalf = 0.655f, FullDraw = 0.455f;

        /// <summary>Turns the limbs so a string that never stretches can reach back to the arrow.</summary>
        void BendBow(float back)
        {
            float reach = Mathf.Sqrt(StringHalf * StringHalf + Brace * Brace), rest = Mathf.Atan2(Brace, StringHalf);
            float tip = Mathf.Asin((reach * reach + back * back - StringHalf * StringHalf) / (2f * back * reach)), bend = tip - rest;
            float slant = Mathf.Asin(Mathf.Clamp((back - reach * Mathf.Sin(tip)) / StringHalf, -1f, 1f));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Limbs[i].Euler = new Vector3(-s * bend * Mathf.Rad2Deg, 0f, 0f);
                Strings[i].Euler = new Vector3(s * (slant + bend) * Mathf.Rad2Deg, 0f, 0f);
            }
            Nocked.Position = new Vector3(0f, 0.01f, -back);
            // The arrow lies against the left side of the grip.
            Nocked.Euler = new Vector3(0f, -Mathf.Atan2(0.021f, back) * Mathf.Rad2Deg, 0f);
        }

        /// <summary>Side-on stance: left arm out along the arrow, right hand back to the jaw, eyes down the shaft.</summary>
        void AimBow(in Pose pose, float back)
        {
            float w = Mathf.SmoothStep(0f, 1f, pose.Aim), pitch = pose.AimPitch * Mathf.Deg2Rad, draw = Mathf.SmoothStep(0f, 1f, pose.Draw), still = 1f - Mathf.Clamp01(pose.Speed);
            var line = new Vector3(0f, Mathf.Sin(pitch), Mathf.Cos(pitch));
            Hips.Euler += new Vector3(0f, Mathf.Lerp(8f, 24f, draw) * w, 0f);
            Thighs[1].Euler += new Vector3(-9f, 0f, -3f) * (w * still);
            Thighs[0].Euler += new Vector3(8f, 0f, 3f) * (w * still);

            Frame hips = FrameOf(Hips), rest = hips.Then(Frame.At(Torso.Position, Torso.Euler));
            float turn = Mathf.Lerp(18f, 62f, draw) * Mathf.Deg2Rad, lean = pitch * 0.3f;
            Frame torso = Frame.Facing(rest.Origin, new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)), new Vector3(0f, Mathf.Cos(lean), -Mathf.Sin(lean)));
            Set(Torso, hips, torso, w);
            torso = FrameOf(Torso);
            Set(Head, torso, Frame.Facing(Vector3.zero, line + new Vector3(0.05f, 0f, 0f), new Vector3(0.1f, 1f, 0f)), w);

            Vector3 jaw = torso.Point(new Vector3(0f, 0.565f, 0.01f)) + new Vector3(0.082f, 0f, 0.045f), up = new Vector3(0.2f, 1f, 0f);
            Vector3 grip = jaw + line * Mathf.Lerp(0.5f, Brace + FullDraw, draw);
            Frame bow = Frame.Facing(grip, line, up);
            Reach(1, torso, grip, new Vector3(-0.8f, -0.6f, 0f), bow.Y, w);
            Reach(0, torso, grip - line * (back + 0.012f), new Vector3(0.9f, 0.3f, -0.7f), bow.Y, w);
            Set(BowHold, FrameOf(Forearms[1]), bow, w);
            Bow.Euler *= 1f - w;
        }

        /// <summary>Moves a part's angles toward a frame given in model space.</summary>
        static void Set(Part part, Frame parent, Frame goal, float weight) => part.Euler = Frame.Blend(Frame.At(Vector3.zero, part.Euler), parent.Local(goal), weight).Euler;

        /// <summary>Bends an arm so its palm meets a point, with the elbow toward the pole.</summary>
        void Reach(int i, Frame torso, Vector3 target, Vector3 pole, Vector3 thumb, float weight)
        {
            Vector3 upper = Forearms[i].RestPosition, lower = new Vector3(i == 0 ? -0.022f : 0.022f, -0.319f, 0.004f), shoulder = torso.Point(Arms[i].RestPosition);
            float a = upper.magnitude, b = lower.magnitude, far = Mathf.Clamp((target - shoulder).magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f);
            Vector3 way = (target - shoulder).normalized, side = (pole - way * Vector3.Dot(pole, way)).normalized;
            float along = (a * a + far * far - b * b) / (2f * far);
            Vector3 elbow = way * along + side * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Frame arm = Frame.Matching(shoulder, upper, Vector3.forward, elbow, thumb);
            Frame fore = Frame.Matching(arm.Point(upper), lower, Vector3.forward, way * far - elbow, thumb);
            Set(Arms[i], torso, arm, weight);
            Set(Forearms[i], arm, fore, weight);
        }
    }
}
