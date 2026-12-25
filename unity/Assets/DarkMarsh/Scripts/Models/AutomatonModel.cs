using UnityEngine;

namespace DarkMarsh
{
    public enum AutomatonKind { Crawler, Warden }

    /// <summary>
    /// The smaller machines in the same gothic-eldritch cathedral language as the [MACHINE-GIANTS]:
    /// a crawler (~1.3 m) is a six-legged stone-and-bronze reliquary apse with a cracked saint turret eye;
    /// a warden (~3.1 m) is a hooded cathedral executioner with a notched greatshear cleaver, twin back organ pipes
    /// and a weeping split faceplate. Each cages a fighting fire sprite behind a pointed gothic arch. Origin at the feet.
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
            /// <summary>1 while a crawler lies folded up in the water with only its candles showing.</summary>
            public float Folded;
            /// <summary>1 at the height of a warden's toll, head thrown back and pipes sounding.</summary>
            public float Toll;
            public bool Empty;
        }

        bool Small => Kind == AutomatonKind.Crawler;
        public Vector3 CageMiddle => Small ? new Vector3(0f, 0.02f, 0f) : new Vector3(0f, 0.56f, 0f);
        public float CageRadius => Small ? 0.25f : 0.36f;

        public AutomatonModel(AutomatonKind kind) : base(kind == AutomatonKind.Crawler ? 19 : 23)
        {
            Kind = kind;
            Root = Add(kind.ToString(), null, Vector3.zero);
            Body = Add("Body", Root, new Vector3(0f, Small ? 0.62f : 1.32f, 0f));
            legs = new Part[Small ? 6 : 2];
            shins = new Part[legs.Length];
            Head = Add("Head", Body, Small ? new Vector3(0f, 0.29f, 0.04f) : new Vector3(0f, 1.18f, 0.14f));
            Sprite = new SpriteBody(this, Body, CageMiddle + new Vector3(0f, Small ? -0.02f : -0.04f, Small ? 0.13f : 0.19f), Small ? 0.36f : 0.56f);
            if (Small) BuildCrawler();
            else BuildWarden();

            foreach (Part part in Parts) GothicCraft.ProjectPart(part, Small ? 1.8f : 1.15f);
            Apply(default);
        }

        /// <summary>Carved gothic stone-and-bronze reliquary hull with a pointed-arch opening for the fire sprite.</summary>
        void GothicShell(Vector3 middle, Vector3 radii, float halfW, float botY, float springY, float apexY, float cageScale)
        {
            Vector3 On(float turn, float high, float lift)
            {
                float a = turn * Mathf.Deg2Rad, p = high * Mathf.PI;
                float rib = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4f)), 5f) * radii.x * 0.075f;
                return middle + new Vector3(Mathf.Sin(p) * Mathf.Sin(a) * (radii.x + lift + rib), -Mathf.Cos(p) * (radii.y + lift), Mathf.Sin(p) * Mathf.Cos(a) * (radii.z + lift));
            }
            bool Solid(Vector3 p, float margin) => p.z < 0f || !GothicCraft.InArch(p.x, p.y - CageMiddle.y, halfW, botY, springY, apexY, margin);
            Body[Slot.DarkMetal].Surface(34, 18, true, (u, v) => On(u * 360f, v, -radii.x * 0.04f), middle, p => Solid(p, 0.01f), 3f, 1.4f);
            Body[Slot.Stone].Surface(40, 20, true, (u, v) => On(u * 360f, v, radii.x * 0.04f), middle, p => Solid(p, 0.025f), 3f, 1.6f);
            // Riveted tarnished bronze girth bands binding the stone reliquary hull.
            for (int r = 0; r < 2; r++)
            {
                float v = r == 0 ? 0.32f : 0.70f;
                var band = new Vector3[21];
                for (int k = 0; k <= 20; k++) band[k] = On(Mathf.Lerp(45f, 315f, k / 20f), v, radii.x * 0.08f);
                Body[Slot.OldBrass].Sweep(band, Curve.Radii(21, V(radii.x * 0.08f, radii.x * 0.05f), V(radii.x * 0.08f, radii.x * 0.05f)), Vector3.up, 6, 0.9f);
            }
            float FaceDepth(float x, float y)
            {
                float a = Mathf.Clamp(x / radii.x, -0.92f, 0.92f), b = Mathf.Clamp((y + CageMiddle.y - middle.y) / radii.y, -0.92f, 0.92f);
                return middle.z - CageMiddle.z + radii.z * Mathf.Sqrt(Mathf.Max(0.06f, 1f - a * a * 0.85f - b * b * 0.85f));
            }
            GothicCraft.GothicCage(Body, null, CageMiddle, halfW, botY, springY, apexY, FaceDepth, cageScale, rng);
            // Low ember bed right on the sill under the sprite.
            Body[Slot.Furnace].Blob(CageMiddle + new Vector3(0f, botY + 0.04f * cageScale, radii.z * 0.36f), new Vector3(halfW * 0.72f, 0.045f, halfW * 0.55f), 0.35f, 3, 6, 10);
        }

        void BuildCrawler()
        {
            // Compact domed stone-and-bronze reliquary apse with pointed gothic front cage.
            GothicShell(Vector3.zero, new Vector3(0.39f, 0.33f, 0.40f), 0.21f, -0.20f, 0.05f, 0.26f, 0.29f);
            // Wet fleshy eldritch core & bone ribs underneath the stone dome.
            Body[Slot.Flesh].Blob(new Vector3(0f, -0.24f, -0.02f), new Vector3(0.28f, 0.16f, 0.28f), 0.22f, 7, 7, 10);
            for (int s = -1; s <= 1; s += 2)
                for (int r = 0; r < 2; r++)
                    Body[Slot.OldBone].Tube(Curve.Through(6, new Vector3(s * 0.18f, -0.24f, -0.14f + r * 0.20f), new Vector3(s * 0.38f, -0.16f, -0.10f + r * 0.20f), new Vector3(s * 0.34f, 0.04f, -0.12f + r * 0.20f)), Curve.Taper(6, 0.026f, 0.015f), 5);
            // Glowing rear stained-glass lancet & tiny melted wax candles on the back dome!
            GothicCraft.LancetWindow(Body, new Vector3(0f, 0.06f, -0.41f), Vector3.back, Vector3.up, 0.10f, 0.17f, 0.028f);
            GothicCraft.CandleCluster(Body, new Vector3(-0.18f, 0.26f, -0.18f), 0.30f, 3, rng);
            GothicCraft.CandleCluster(Body, new Vector3(0.18f, 0.26f, -0.18f), 0.28f, 3, rng);
            // Miniature rear bronze organ exhaust pipe.
            GothicCraft.OrganPipe(Body, new Vector3(0f, 0.14f, -0.32f), new Vector3(0f, 0.62f, -0.44f), 0.055f, Vector3.back, rng, splitTip: true);

            // Gothic turret head: pointed stone cowl, split pale saint faceplate, ONE large staring wet-lidded amber eldritch eye!
            Head[Slot.DarkMetal].Lathe(14, false, V(0.21f, -0.02f), V(0.22f, 0.04f), V(0.18f, 0.06f));
            Head[Slot.Stone].Surface(20, 10, false, (u, v) =>
            {
                float s = u * 2f - 1f, abs = Mathf.Abs(s), angle = s * Mathf.PI * 0.64f;
                float peak = Mathf.Pow(1f - abs, 1.5f) * Mathf.Lerp(0.03f, 0.14f, v);
                float depth = Mathf.Lerp(-0.22f, 0.22f, v);
                float r = Mathf.Lerp(0.16f, 0.21f, v);
                return new Vector3(Mathf.Sin(angle) * r, 0.13f + Mathf.Cos(angle) * r + peak, depth);
            }, new Vector3(0f, 0.12f, 0f), null, 1.6f, 1.2f);
            Head[Slot.Gilt].Tube(Curve.Through(9, new Vector3(-0.20f, 0.04f, 0.22f), new Vector3(-0.15f, 0.25f, 0.23f), new Vector3(0f, 0.44f, 0.24f), new Vector3(0.15f, 0.25f, 0.23f), new Vector3(0.20f, 0.04f, 0.22f)), Curve.Taper(9, 0.019f, 0.019f), 6);
            // Sculpted curved pale bone cheek plates flanking the single glaring eldritch eye.
            for (int s = -1; s <= 1; s += 2)
                Head[Slot.OldBone].Place(new Vector3(s * 0.11f, 0.15f, 0.15f), new Vector3(0f, s * 28f, 0f)).Blob(Vector3.zero, new Vector3(0.055f, 0.125f, 0.052f), 0.06f, 7 + (int)s, 7, 10);
            Head[Slot.OldBone].ResetPlace();
            Head[Slot.Flesh].Blob(new Vector3(0f, 0.14f, 0.06f), new Vector3(0.13f, 0.14f, 0.14f), 0.15f, 9, 8, 12);
            GothicCraft.EldritchEye(Head, new Vector3(0f, 0.15f, 0.18f), Vector3.forward, Vector3.up, 0.080f, 0.76f);
            // Compact iron reliquary finial atop the crawler's pointed hood (total height ~1.35 m).
            Head[Slot.Gilt].Tube(new[] { new Vector3(0f, 0.38f, 0.02f), new Vector3(0f, 0.48f, 0.02f) }, new[] { 0.018f, 0.004f }, 5);
            Head[Slot.Gilt].Box(new Vector3(0f, 0.44f, 0.02f), new Vector3(0.085f, 0.018f, 0.018f));

            // Twin front bone-and-iron liturgical grasping mandibles + fleshy sockets.
            for (int s = -1; s <= 1; s += 2)
            {
                Part arm = Arms[s > 0 ? 0 : 1] = Add("Hook", Body, new Vector3(s * 0.22f, -0.14f, 0.28f));
                arm[Slot.Flesh].Blob(Vector3.zero, Vector3.one * 0.062f, 0.18f, 5 + (int)s, 6, 8);
                arm[Slot.OldBone].Sweep(Curve.Through(10, Vector3.zero, new Vector3(s * 0.13f, 0.04f, 0.15f), new Vector3(s * 0.08f, 0f, 0.31f), new Vector3(-s * 0.07f, -0.06f, 0.39f)),
                    Curve.Radii(10, V(0.032f, 0.030f), V(0.044f, 0.028f), V(0.032f, 0.020f), V(0.004f, 0.004f)), Vector3.up, 8, 2f);
                Collar(arm[Slot.Gilt], new Vector3(s * 0.11f, 0.03f, 0.14f), new Vector3(s * 0.3f, 0f, 1f), V(0.048f, 0.042f), 0.032f, Vector3.up);
            }

            // Six gothic iron-and-bone articulated spider legs with stone thigh spurs & fleshy sockets.
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f, turn = (90f + (i / 2 - 1) * 48f) * s;
                Vector3 out_ = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                Vector3 knee = out_ * 0.38f + Vector3.up * 0.27f, foot = out_ * 0.25f + Vector3.down * 0.81f;
                Part leg = legs[i] = Add("Leg " + (i + 1), Body, out_ * 0.32f + Vector3.down * 0.08f);
                leg[Slot.Flesh].Blob(Vector3.zero, Vector3.one * 0.075f, 0.16f, 11 + i, 6, 8);
                Bar(leg[Slot.DarkMetal], Vector3.zero, knee, V(0.052f, 0.046f), V(0.038f, 0.038f), out_, 3 + i);
                leg[Slot.Stone].Leaf(knee * 0.12f + Vector3.up * 0.05f, knee, Vector3.up, 0.42f, 0.14f, 0.05f);
                Part shin = shins[i] = Add("Shin " + (i + 1), leg, knee);
                shin[Slot.Gilt].Blob(Vector3.zero, Vector3.one * 0.062f, 0f, 0, 6, 8);
                shin[Slot.OldBone].Sweep(Curve.Through(9, Vector3.zero, foot * 0.36f + out_ * 0.06f, foot), Curve.Radii(9, V(0.046f, 0.042f), V(0.048f, 0.034f), V(0.006f, 0.006f)), out_, 7, 1.4f);
            }
        }

        void BuildWarden()
        {
            // Broad gothic cathedral breastplate with pointed-arch chest cage housing the fire sprite.
            GothicShell(new Vector3(0f, 0.56f, 0f), new Vector3(0.68f, 0.74f, 0.54f), 0.34f, -0.34f, 0.10f, 0.46f, 0.44f);
            // Flanking miniature stone buttress pilasters & glowing side stained-glass lancets.
            for (int s = -1; s <= 1; s += 2)
            {
                GothicCraft.ButtressPier(Body, new Vector3(s * 0.52f, 0.08f, 0.24f), new Vector3(s * 0.38f, 0f, 0.92f), Vector3.up, 0.22f, 0.24f, 0.98f, pinnacle: true);
                GothicCraft.LancetWindow(Body, new Vector3(s * 0.70f, 0.56f, -0.02f), new Vector3(s, 0f, 0.15f), Vector3.up, 0.12f, 0.26f, 0.032f);
            }
            // Waist girder, gilt belt, parted pleated tattered Shroud vestments & two coiled suckered eldritch tentacles!
            Body[Slot.DarkMetal].Sweep(Curve.Through(9, new Vector3(-0.44f, -0.14f, 0f), new Vector3(0f, -0.08f, 0f), new Vector3(0.44f, -0.14f, 0f)), Curve.Radii(9, V(0.20f, 0.22f), V(0.27f, 0.33f), V(0.20f, 0.22f)), Vector3.up, 12, 0.8f);
            Body[Slot.Flesh].Blob(new Vector3(0f, -0.22f, 0.02f), new Vector3(0.32f, 0.20f, 0.24f), 0.22f, 17, 7, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                GothicCraft.PleatedDrape(Body, new Vector3(s * 0.44f, -0.04f, 0.26f), new Vector3(s * 0.65f, 0f, -0.75f), new Vector3(s * 0.75f, 0f, 0.65f), 0.36f, 0.48f, 0.68f, 3, 0.045f, 0.10f, 15 + s, giltBorders: true);
                Vector3[] tPath = Curve.Through(10, new Vector3(s * 0.14f, -0.24f, 0.16f), new Vector3(s * 0.18f, -0.52f, 0.24f), new Vector3(s * 0.08f, -0.76f, 0.32f), new Vector3(-s * 0.04f, -0.86f, 0.36f));
                GothicCraft.Tentacle(Body, tPath, 0.085f, 0.016f, Vector3.forward, 8, 7);
            }
            GothicCraft.PleatedDrape(Body, new Vector3(0f, -0.04f, -0.38f), Vector3.left, Vector3.back, 0.76f, 0.94f, 0.86f, 4, 0.06f, 0.12f, 29, giltBorders: true);

            // Pointed gothic penitent cowl / mitre-helm housing a sculpted split pale weeping saint mask & glaring eldritch eye (height ~3.2 m)!
            Head[Slot.Stone].Lathe(16, false, V(0.35f, -0.10f), V(0.38f, 0f), V(0.30f, 0.08f));
            Head[Slot.Stone].Surface(24, 12, false, (u, v) =>
            {
                float s = u * 2f - 1f, abs = Mathf.Abs(s), angle = s * Mathf.PI * 0.62f;
                float depth = Mathf.Lerp(-0.30f, 0.30f, v);
                float backTaper = Mathf.Lerp(0.70f, 1f, Mathf.Sqrt(v));
                float peak = Mathf.Pow(1f - abs, 1.5f) * Mathf.Lerp(0.06f, 0.25f, v);
                return new Vector3(Mathf.Sin(angle) * 0.32f * backTaper, 0.28f + Mathf.Cos(angle) * 0.32f * backTaper + peak, depth);
            }, new Vector3(0f, 0.25f, 0f), null, 2f, 1.4f);
            Head[Slot.Gilt].Tube(Curve.Through(11, new Vector3(-0.31f, 0.08f, 0.30f), new Vector3(-0.25f, 0.40f, 0.31f), new Vector3(0f, 0.71f, 0.32f), new Vector3(0.25f, 0.40f, 0.31f), new Vector3(0.31f, 0.08f, 0.30f)), Curve.Taper(11, 0.026f, 0.026f), 6);
            // Split sculpted pale saint mask halves (curved Face.Skin cheek shells!) + exposed crimson flesh + glaring amber slit eye + fangs!
            Head[Slot.Flesh].Blob(new Vector3(0f, 0.29f, 0.04f), new Vector3(0.18f, 0.21f, 0.20f), 0.16f, 21, 8, 12);
            GothicCraft.EldritchEye(Head, new Vector3(0f, 0.33f, 0.20f), Vector3.forward, Vector3.up, 0.084f, 0.74f);
            for (int s = -1; s <= 1; s += 2)
            {
                Face.Skin(Head[Slot.OldBone].Place(new Vector3(s * 0.09f, 0.04f, 0.06f), new Vector3(0f, s * 36f, 0f), 2.15f), 0.12f, 0.005f, 34, 28, 3f, p => s < 0 ? p.x <= -0.008f && p.z > -0.01f : p.x >= 0.008f && p.z > -0.01f);
                Head[Slot.Flesh].Tube(new[] { new Vector3(s * 0.16f, 0.33f, 0.25f), new Vector3(s * 0.17f, 0.15f, 0.24f) }, new[] { 0.012f, 0.006f }, 5);
            }
            Head[Slot.OldBone].ResetPlace();
            for (int k = 0; k < 5; k++)
                Head[Slot.OldBone].Tube(new[] { new Vector3((k - 2) * 0.042f, 0.19f, 0.21f), new Vector3((k - 2) * 0.040f, 0.10f, 0.22f) }, new[] { 0.014f, 0.003f }, 5);
            // Compact iron thorn-crown halo behind the penitent hood.
            for (int k = 0; k < 7; k++)
            {
                float a = Mathf.Lerp(-100f, 100f, k / 6f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), -0.1f).normalized;
                Vector3 r = new Vector3(Mathf.Sin(a) * 0.34f, 0.36f + Mathf.Cos(a) * 0.36f, -0.16f);
                Head[k % 2 == 0 ? Slot.Gilt : Slot.DarkMetal].Tube(new[] { r, r + dir * 0.26f }, new[] { 0.022f, 0.003f }, 5);
            }

            // Twin miniature bronze cathedral organ pipes rising from the back!
            foreach (float x in new[] { -0.28f, 0.28f })
                GothicCraft.OrganPipe(Body, new Vector3(x, 0.68f, -0.44f), new Vector3(x * 1.32f, 1.56f, -0.62f), 0.095f, Vector3.back, rng, splitTip: true);
            Body[Slot.Stone].Box(new Vector3(0f, 0.96f, -0.50f), new Vector3(0.76f, 0.32f, 0.28f), 0.88f);
            GothicCraft.LancetWindow(Body, new Vector3(0f, 0.56f, -0.56f), Vector3.back, Vector3.up, 0.14f, 0.26f, 0.032f);

            // Arms & Legs: gothic stone-and-bronze shoulder vaults, notched executioner greatshear cleaver, bone-talon reliquary claw.
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Part arm = Arms[i] = Add(i == 0 ? "Cleaver arm" : "Fist arm", Body, new Vector3(s * 0.82f, 0.88f, 0f));
                arm[Slot.DarkMetal].Blob(Vector3.zero, Vector3.one * 0.25f, 0f, 0, 8, 12);
                arm[Slot.Stone].Place(new Vector3(s * 0.04f, 0.04f, 0f), new Vector3(0f, 0f, -s * 24f)).Surface(22, 9, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f, p = v * Mathf.PI * 0.50f;
                    float rib = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4f)), 4f) * 0.12f;
                    return new Vector3(Mathf.Sin(p) * Mathf.Cos(a) * 0.38f, Mathf.Cos(p) * 0.36f, Mathf.Sin(p) * Mathf.Sin(a) * 0.40f) * (1f + rib);
                }, Vector3.zero, null, 2f, 1f);
                arm[Slot.Stone].ResetPlace();
                arm[Slot.Gilt].Tube(new[] { new Vector3(s * 0.12f, 0.30f, 0f), new Vector3(s * 0.22f, 0.56f, 0f) }, new[] { 0.048f, 0.005f }, 6);
                if (i == 0) GothicCraft.CandleCluster(arm, new Vector3(0.24f, 0.32f, 0.14f), 0.34f, 3, rng);
                else
                {
                    arm[Slot.Flesh].Blob(new Vector3(-0.18f, 0.18f, 0.22f), new Vector3(0.16f, 0.16f, 0.16f), 0.22f, 31, 6, 8);
                    arm[Slot.OldBone].Tube(new[] { new Vector3(-0.10f, 0.18f, 0.24f), new Vector3(-0.34f, 0.24f, 0.34f) }, new[] { 0.036f, 0.006f }, 5);
                }

                Vector3 elbow = new Vector3(s * 0.08f, -0.62f, 0f);
                Bar(arm[Slot.DarkMetal], Vector3.zero, elbow, V(0.14f, 0.14f), V(0.12f, 0.12f), Vector3.forward, 5 + i);
                arm[Slot.Stone].Surface(14, 5, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    return Vector3.Lerp(elbow * 0.38f, elbow * 0.92f, v) + new Vector3(Mathf.Cos(a) * 0.19f, 0f, Mathf.Sin(a) * 0.19f);
                }, elbow * 0.65f, null, 2f, 1f);

                Part fore = Forearms[i] = Add(i == 0 ? "Cleaver forearm" : "Fist forearm", arm, elbow);
                Collar(fore[Slot.OldBrass], Vector3.zero, Vector3.right, V(0.17f, 0.17f), 0.34f, Vector3.up);
                Bar(fore[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -0.58f, 0f), V(0.13f, 0.13f), V(0.15f, 0.15f), Vector3.forward, 7 + i);
                fore[Slot.OldBrass].Surface(16, 6, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    float r = Mathf.Lerp(0.17f, 0.23f, v);
                    return Vector3.Lerp(new Vector3(0f, -0.10f, 0f), new Vector3(0f, -0.58f, 0f), v) + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                }, new Vector3(0f, -0.34f, 0f), null, 2f, 1f);
                Collar(fore[Slot.Gilt], new Vector3(0f, -0.52f, 0f), Vector3.up, V(0.24f, 0.24f), 0.07f, Vector3.right);

                if (i == 0)
                {
                    // Heavy notched gothic cathedral executioner's cleaver / bell-metal greatshear!
                    fore[Slot.DarkMetal].Sweep(Curve.Through(12, new Vector3(0f, -0.50f, 0.02f), new Vector3(0f, -0.92f, 0.11f), new Vector3(0f, -1.32f, 0.07f), new Vector3(0f, -1.56f, -0.14f)),
                        Curve.Radii(12, V(0.12f, 0.036f), V(0.27f, 0.032f), V(0.30f, 0.022f), V(0.02f, 0.006f)), Vector3.forward, 10, 0.8f);
                    // Embossed gilt liturgical cross-spine & bronze rivets along the cleaver back.
                    fore[Slot.Gilt].Tube(new[] { new Vector3(0f, -0.56f, -0.08f), new Vector3(0f, -1.34f, -0.16f) }, new[] { 0.032f, 0.018f }, 6);
                    fore[Slot.Gilt].Box(new Vector3(0f, -0.86f, 0.03f), new Vector3(0.08f, 0.045f, 0.34f));
                }
                else
                {
                    fore[Slot.Flesh].Blob(new Vector3(0.06f, -0.68f, 0.04f), new Vector3(0.16f, 0.18f, 0.18f), 0.20f, 41, 7, 10);
                    fore[Slot.Stone].Blob(new Vector3(-0.04f, -0.70f, 0f), new Vector3(0.16f, 0.18f, 0.20f), 0.08f, 42, 7, 10);
                    for (int f = 0; f < 4; f++)
                        fore[Slot.OldBone].Sweep(Curve.Through(8, new Vector3(-0.08f, -0.76f, (f - 1.5f) * 0.10f), new Vector3(-0.10f, -0.99f, (f - 1.5f) * 0.11f), new Vector3(0.09f, -1.10f, (f - 1.5f) * 0.10f)),
                            Curve.Radii(8, V(0.048f, 0.046f), V(0.042f, 0.040f), V(0.005f, 0.005f)), Vector3.forward, 7, 1.2f);
                }

                Part leg = legs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Body, new Vector3(s * 0.36f, -0.18f, 0f));
                var knee = new Vector3(0f, -0.54f, 0f);
                Bar(leg[Slot.DarkMetal], Vector3.zero, knee, V(0.17f, 0.17f), V(0.14f, 0.14f), Vector3.forward, 9 + i);
                leg[Slot.Stone].Surface(16, 6, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    float r = Mathf.Lerp(0.22f, 0.19f, v);
                    return Vector3.Lerp(knee * 0.18f, knee * 0.92f, v) + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                }, knee * 0.55f, null, 2f, 1f);
                Part shin = shins[i] = Add(i == 0 ? "Right shin" : "Left shin", leg, knee);
                shin[Slot.Stone].Box(new Vector3(0f, 0.03f, 0.12f), new Vector3(0.28f, 0.32f, 0.18f), 0.78f);
                shin[Slot.Gilt].Tube(new[] { new Vector3(0f, 0.16f, 0.18f), new Vector3(0f, 0.28f, 0.20f) }, new[] { 0.03f, 0.005f }, 5);
                Bar(shin[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -0.54f, 0f), V(0.15f, 0.15f), V(0.15f, 0.15f), Vector3.forward, 11 + i);
                shin[Slot.Stone].Surface(16, 6, true, (u, v) =>
                {
                    float a = u * Mathf.PI * 2f;
                    float r = Mathf.Lerp(0.19f, 0.24f, v);
                    return Vector3.Lerp(new Vector3(0f, -0.10f, 0f), new Vector3(0f, -0.52f, 0f), v) + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                }, new Vector3(0f, -0.32f, 0f), null, 2f, 1f);
                Collar(shin[Slot.OldBrass], new Vector3(0f, -0.44f, 0f), Vector3.up, V(0.24f, 0.24f), 0.07f, Vector3.right);
                shin[Slot.DarkMetal].Sweep(Curve.Through(7, new Vector3(0f, -0.54f, -0.20f), new Vector3(0f, -0.50f, 0f), new Vector3(0f, -0.56f, 0.36f)), Curve.Radii(7, V(0.14f, 0.07f), V(0.21f, 0.12f), V(0.17f, 0.05f)), Vector3.right, 10, 1f);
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
