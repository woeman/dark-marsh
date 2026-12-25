using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The largest of the [MACHINE-GIANTS]: a hunched gothic cathedral-reliquary about 9 m tall (just over 10 m to its
    /// dorsal organ pipes and belfry spires), occupied by something wet, fanged and many-eyed beneath a pale weeping saint's
    /// mask. One arm carries a cracked toothed siege bell; the other ends in a reliquary claw and swinging censer.
    /// A fire sprite fights behind the pointed gothic archway in its chest. Built at 1 : <see cref="Size"/>.
    /// </summary>
    public sealed class MachineModel : MachineRig
    {
        public const float BuriedDepth = 10.5f, Size = 1.28f;
        const float FaceSize = 7.2f, LegLength = 1.38f, AnkleHeight = 0.40f;

        public readonly Part Root, Hips, Chest, Head, Jaw;
        public readonly Part[] Thighs = new Part[2], Shins = new Part[2], Feet = new Part[2];
        public readonly Part HammerArm, HammerFore, HammerHead, ClawArm, ClawFore, Palm;
        /// <summary>The sprite's furnace heat coming up the split throat. Goes dark when the throat is broken.</summary>
        public readonly Part Throat, Tongue;
        public readonly Part[] Talons = new Part[5];
        public readonly SpriteBody Sprite;

        // Articulated gothic-eldritch parts: hinged pale saint mask doors, rattling inner cage bars, writhing tentacles, swinging censer, dying coals.
        readonly Part maskLeft, maskRight, cageBars, censer, coals;
        readonly Part[] tentacles = new Part[4];

        /// <summary>The middle of the pointed-arch chest cage, in chest space.</summary>
        public static readonly Vector3 CageMiddle = new Vector3(0f, 1.48f, 0f);
        public const float CageRadius = 0.96f, SpriteSize = 1.66f;
        const float ArchHalfW = 0.86f, ArchBot = -0.90f, ArchSpring = 0.24f, ArchApex = 1.18f;

        /// <summary>Steam vents in chest space: the jagged mouths of the cathedral organ pipes on its back.</summary>
        public static readonly Vector3[] Vents =
        {
            new Vector3(-0.70f, 4.38f, -1.56f),
            new Vector3(0.70f, 4.38f, -1.56f),
            new Vector3(-0.25f, 4.66f, -1.66f),
            new Vector3(0.25f, 4.66f, -1.66f),
            new Vector3(0f, 4.04f, -1.98f)
        };

        /// <summary>Heavy cathedral torso outline by height: (y, halfWidth, halfDepth). Broad shoulders tapering into a deep nave.</summary>
        static readonly Vector3[] Nave =
        {
            new Vector3(0.05f, 1.10f, 0.90f),
            new Vector3(0.72f, 1.46f, 1.16f),
            new Vector3(1.48f, 1.76f, 1.34f),
            new Vector3(2.26f, 2.04f, 1.38f),
            new Vector3(2.80f, 1.78f, 1.18f),
            new Vector3(3.12f, 1.20f, 0.86f)
        };

        static Vector3 Shell(float angleDeg, float y, float lift = 0f)
        {
            int i = 0;
            while (i < Nave.Length - 2 && y > Nave[i + 1].x) i++;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((y - Nave[i].x) / (Nave[i + 1].x - Nave[i].x)));
            float a = angleDeg * Mathf.Deg2Rad;
            float sx = Mathf.Sin(a), cz = Mathf.Cos(a);
            float square = 1f + 0.08f * Mathf.Pow(Mathf.Sin(2f * a), 2f);
            float w = (Mathf.Lerp(Nave[i].y, Nave[i + 1].y, t) + lift) * square;
            float d = (Mathf.Lerp(Nave[i].z, Nave[i + 1].z, t) + lift) * (cz > 0f ? 0.96f : 1.04f);
            return new Vector3(sx * w, y, cz * d - 0.08f);
        }

        /// <summary>Forward Z of the nave face in front of the chest portal at (x, y) relative to CageMiddle.</summary>
        static float ShellFace(float x, float y)
        {
            float cy = Mathf.Clamp(y + CageMiddle.y, 0.05f, 3.12f);
            Vector3 side = Shell(90f, cy), front = Shell(0f, cy);
            float across = Mathf.Clamp(x / Mathf.Max(0.1f, side.x), -0.96f, 0.96f);
            return (front.z + 0.08f) * Mathf.Sqrt(1f - across * across * 0.85f) - 0.08f;
        }

        public MachineModel() : base(77)
        {
            Root = Add("Machine giant", null, Vector3.zero);
            Hips = Add("Hips", Root, new Vector3(0f, 2.74f, 0f));
            BuildHips();

            Chest = Add("Cathedral nave", Hips, new Vector3(0f, 0.35f, 0f));
            cageBars = Add("Cage bars", Chest, Vector3.zero);
            coals = Add("Furnace coals", Chest, Vector3.zero);
            BuildNave();
            GothicCraft.GothicCage(Chest, cageBars, CageMiddle, ArchHalfW, ArchBot, ArchSpring, ArchApex, ShellFace, 1f, rng);
            // Fire sprite sits squarely in the centre of the pointed gothic doorway, flames cleanly below the apex and tail above the sill.
            Sprite = new SpriteBody(this, Chest, new Vector3(0f, 1.34f, 0.56f), SpriteSize);
            BuildTowersAndOrgan();

            Head = Add("Saint cowl", Chest, new Vector3(0f, 2.96f, 1.26f));
            maskLeft = Add("Mask left", Head, new Vector3(-0.48f, 0.86f, 0.14f));
            maskRight = Add("Mask right", Head, new Vector3(0.48f, 0.86f, 0.14f));
            Jaw = Add("Jaw", Head, new Vector3(0f, 0.074f, 0.006f) * FaceSize);
            Throat = Add("Throat fire", Head, Vector3.zero);
            Tongue = Add("Jaw fire", Jaw, Vector3.zero);
            BuildHead();

            for (int i = 0; i < 2; i++) BuildLeg(i);

            HammerArm = Add("Bell arm", Chest, new Vector3(2.26f, 2.38f, -0.06f));
            HammerFore = Add("Bell forearm", HammerArm, new Vector3(0.18f, -1.72f, 0f));
            BuildArm(HammerArm, HammerFore, 1f, 1.50f, 1.14f, crackedFlesh: false);
            HammerHead = Add("Siege bell", HammerFore, new Vector3(0f, -1.48f, 0f));
            BuildSiegeBell();

            ClawArm = Add("Claw arm", Chest, new Vector3(-2.26f, 2.38f, -0.06f));
            ClawFore = Add("Claw forearm", ClawArm, new Vector3(-0.18f, -1.72f, 0f));
            BuildArm(ClawArm, ClawFore, -1f, 1.64f, 1.04f, crackedFlesh: true);
            censer = Add("Chained censer", ClawFore, new Vector3(-0.62f, -1.16f, 0.16f));
            BuildCenser();
            Palm = Add("Reliquary claw", ClawFore, new Vector3(0f, -1.66f, 0f));
            BuildClaw();

            // Call UV projection once on each finished gothic shape for even 512 grain.
            foreach (Part part in Parts)
                if (part != Head && part != maskLeft && part != maskRight && part != Jaw)
                    GothicCraft.ProjectPart(part, 0.65f);
            GothicCraft.ProjectPart(Head, 0.90f);
            GothicCraft.ProjectPart(maskLeft, 1.05f);
            GothicCraft.ProjectPart(maskRight, 1.05f);
            GothicCraft.ProjectPart(Jaw, 1.05f);

            Apply(new Pose { Rise = 1f });
        }

        void BuildHips()
        {
            // Heavy stone & dark-iron pelvis girder with wet flesh erupting from the underside.
            Hips[Slot.DarkMetal].Sweep(Curve.Through(11, new Vector3(-1.18f, -0.08f, 0f), new Vector3(0f, 0.12f, 0f), new Vector3(1.18f, -0.08f, 0f)),
                Curve.Radii(11, V(0.46f, 0.44f), V(0.62f, 0.68f), V(0.46f, 0.44f)), Vector3.up, 14, 0.5f);
            Hips[Slot.Flesh].Blob(new Vector3(0f, -0.28f, 0.04f), new Vector3(0.88f, 0.48f, 0.66f), 0.24f, 19, 10, 14);
            // Carved octagonal gothic stone waist cornice + gilt liturgical cincture.
            var belt = new Vector3[29];
            for (int i = 0; i <= 28; i++)
            {
                Vector3 a = Quarter(i % 28 * (360f / 28f));
                belt[i] = new Vector3(a.x * 1.30f, 0.24f, a.z * 0.98f);
            }
            Hips[Slot.Stone].Sweep(belt, Curve.Radii(29, V(0.24f, 0.18f), V(0.24f, 0.18f)), Vector3.up, 8, 0.6f, false, false);
            for (int i = 0; i <= 28; i++) belt[i].y += 0.14f;
            Hips[Slot.Gilt].Sweep(belt, Curve.Radii(29, V(0.07f, 0.07f), V(0.07f, 0.07f)), Vector3.up, 7, 0.8f, false, false);
            // Reliquary buckle: gothic gilt cross & diamond quatrefoil clasp (crisp architectural focal point).
            Hips[Slot.Gilt].Box(new Vector3(0f, 0.24f, 1.04f), new Vector3(0.56f, 0.40f, 0.16f), 0.84f);
            Hips[Slot.DarkMetal].Box(new Vector3(0f, 0.24f, 1.09f), new Vector3(0.40f, 0.26f, 0.10f), 0.84f);
            Hips[Slot.Gilt].Box(new Vector3(0f, 0.24f, 1.14f), new Vector3(0.10f, 0.36f, 0.08f));
            Hips[Slot.Gilt].Box(new Vector3(0f, 0.24f, 1.14f), new Vector3(0.42f, 0.09f, 0.08f));

            // Deeply pleated, parted gothic liturgical vestments: swept wide around the outer hips so the massive legs & tentacles show clearly!
            for (int s = -1; s <= 1; s += 2)
            {
                // Outer-front hanging liturgical stole banner sweeping outward over the outer thigh.
                GothicCraft.PleatedDrape(Hips, new Vector3(s * 1.18f, 0.18f, 0.56f),
                    new Vector3(s * 0.64f, 0f, -0.77f), new Vector3(s * 0.77f, 0f, 0.64f),
                    0.82f, 1.16f, 1.82f, 4, 0.12f, 0.28f, 11 + s * 3, giltBorders: true);
                // Side hip layered banner & gothic stone tasset buttress.
                GothicCraft.PleatedDrape(Hips, new Vector3(s * 1.30f, 0.14f, -0.18f),
                    new Vector3(0f, 0f, -s), new Vector3(s, 0f, 0f),
                    0.98f, 1.28f, 1.72f, 4, 0.12f, 0.32f, 23 + s * 5, giltBorders: true);
                GothicCraft.ButtressPier(Hips, new Vector3(s * 1.16f, -0.34f, 0.02f), new Vector3(s, 0f, 0.12f), Vector3.up, 0.64f, 0.34f, 0.72f, pinnacle: false);
            }
            // Deeply pleated rear chasuble set cleanly back at z = -1.04 so rear tentacles never poke through the cloth.
            GothicCraft.PleatedDrape(Hips, new Vector3(0f, 0.20f, -1.04f),
                Vector3.left, Vector3.back, 2.04f, 2.48f, 2.08f, 6, 0.16f, 0.34f, 37, giltBorders: true);
            // Short ragged central liturgical tongue above the tentacle mass.
            GothicCraft.PleatedDrape(Hips, new Vector3(0f, 0.10f, 0.94f),
                Vector3.right, Vector3.forward, 0.42f, 0.30f, 0.86f, 3, 0.07f, 0.12f, 41, giltBorders: true);

            // Four animated, thick, wet, suckered eldritch tentacles emerging beneath the waist & coiling dynamically between and beside the thighs!
            for (int i = 0; i < 4; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                bool front = i < 2;
                Vector3 rootPos = front ? new Vector3(s * 0.36f, -0.34f, 0.42f) : new Vector3(s * 0.56f, -0.36f, -0.22f);
                Part tent = tentacles[i] = Add("Tentacle " + (i + 1), Hips, rootPos);
                Vector3[] path = front
                    ? Curve.Through(14,
                        Vector3.zero,
                        new Vector3(s * 0.12f, -0.58f, 0.38f),
                        new Vector3(s * 0.44f, -1.16f, 0.20f),
                        new Vector3(s * 0.14f, -1.66f, 0.58f),
                        new Vector3(-s * 0.16f, -1.94f, 0.86f),
                        new Vector3(s * 0.06f, -1.78f, 1.02f))
                    : Curve.Through(14,
                        Vector3.zero,
                        new Vector3(s * 0.38f, -0.58f, -0.18f),
                        new Vector3(s * 0.68f, -1.14f, 0.18f),
                        new Vector3(s * 0.48f, -1.68f, 0.46f),
                        new Vector3(s * 0.78f, -1.94f, 0.14f));
                GothicCraft.Tentacle(tent, path, front ? 0.24f : 0.21f, 0.038f, front ? Vector3.forward : new Vector3(s, 0f, 0.5f), 10, 10);
            }
            // Two static coiled rear tentacles hanging cleanly INSIDE/BELOW the rear chasuble hem (z >= -0.78 -> never clips cloth!).
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3[] backPath = Curve.Through(12,
                    new Vector3(s * 0.30f, -0.38f, -0.44f),
                    new Vector3(s * 0.50f, -1.04f, -0.68f),
                    new Vector3(s * 0.24f, -1.68f, -0.62f),
                    new Vector3(s * 0.52f, -2.02f, -0.82f));
                GothicCraft.Tentacle(Hips, backPath, 0.19f, 0.036f, Vector3.back, 9, 8);
            }
        }

        void BuildNave()
        {
            // Margin 0.06 keeps jagged shell cutout teeth cleanly behind GothicCage's smooth recessed stone arch jambs!
            bool Solid(Vector3 p, float margin) => p.z < 0f || !GothicCraft.InArch(p.x, p.y - CageMiddle.y, ArchHalfW, ArchBot, ArchSpring, ArchApex, margin);

            // Inner iron boiler core backing the cathedral shell.
            Chest[Slot.DarkMetal].Surface(44, 22, true, (u, v) => Shell(u * 360f, Mathf.Lerp(0.05f, 3.10f, v), -0.05f), new Vector3(0f, 1.55f, 0f), p => Solid(p, 0.04f), 4f, 1.6f);
            // Main weathered gothic limestone cathedral torso shell with deep carved ribs & stringcourses.
            Chest[Slot.Stone].Surface(58, 28, true, (u, v) =>
            {
                float a = u * 360f, y = Mathf.Lerp(0.05f, 3.12f, v);
                float rib = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 6f * Mathf.Deg2Rad)), 6f) * 0.09f;
                float course = Mathf.Abs(Mathf.Sin(v * Mathf.PI * 5f)) < 0.09f ? 0.06f : 0f;
                float chip = (Noise.Fbm(Mathf.Cos(a * Mathf.Deg2Rad) * 2.4f + 4f, y * 1.4f, Mathf.Sin(a * Mathf.Deg2Rad) * 2.4f + 7f, 3) - 0.5f) * 0.07f;
                return Shell(a, y, 0.05f + rib + course + chip);
            }, new Vector3(0f, 1.55f, 0f), p => Solid(p, 0.07f), 4f, 2f);

            // Low ember coal bed right on the bottom stone sill beneath the fire sprite; goes out once the sprite escapes.
            coals[Slot.Furnace].Blob(new Vector3(0f, 0.56f, 0.44f), new Vector3(0.68f, 0.14f, 0.44f), 0.36f, 3, 8, 14);

            // Stepped architectural gothic buttress piers flanking the chest portal + sculpted pale weeping saint reliefs!
            for (int s = -1; s <= 1; s += 2)
            {
                GothicCraft.ButtressPier(Chest, new Vector3(s * 1.32f, 0.24f, 0.72f), new Vector3(s * 0.36f, 0f, 0.93f), Vector3.up, 0.58f, 0.64f, 2.52f, pinnacle: true);
                // Sculpted pale weeping saint statue mounted cleanly in a gothic tabernacle canopy on each chest pier!
                GothicCraft.CarvedSaintRelief(Chest, new Vector3(s * 1.48f, 1.66f, 1.28f), new Vector3(s * 0.36f, 0f, 0.93f), Vector3.up, 0.54f, halo: true);

                // Heavy riveted tarnished-bronze structural straps binding the cathedral stonework.
                for (int r = 0; r < 3; r++)
                {
                    float y = 0.68f + r * 0.88f;
                    var strap = new Vector3[13];
                    for (int k = 0; k <= 12; k++)
                    {
                        float a = s * Mathf.Lerp(40f, 152f, k / 12f);
                        strap[k] = Shell(a, y, 0.14f);
                    }
                    Chest[Slot.OldBrass].Sweep(strap, Curve.Radii(13, V(0.09f, 0.05f), V(0.11f, 0.058f), V(0.09f, 0.05f)), Vector3.up, 7, 0.8f);
                }

                // Glowing stained-glass lancet window on each side flank of the nave.
                GothicCraft.LancetWindow(Chest, new Vector3(s * 1.82f, 1.52f, -0.02f), new Vector3(s, 0.05f, 0.18f), Vector3.up, 0.28f, 0.64f, 0.075f);

                // Eldritch rib-breach on the lower flanks: wet veined flesh & pale curved bone ribs bursting through fractured masonry!
                Chest[Slot.Flesh].Blob(new Vector3(s * 1.34f, 0.70f, 0.34f), new Vector3(0.42f, 0.44f, 0.52f), 0.28f, 7 + s, 8, 12);
                for (int rib = 0; rib < 3; rib++)
                {
                    float ry = 0.46f + rib * 0.24f;
                    Chest[Slot.OldBone].Tube(Curve.Through(8,
                        new Vector3(s * 1.06f, ry + 0.04f, 0.72f),
                        new Vector3(s * 1.58f, ry - 0.04f, 0.48f),
                        new Vector3(s * 1.64f, ry - 0.12f, -0.05f),
                        new Vector3(s * 1.34f, ry - 0.04f, -0.58f)),
                        Curve.Taper(8, 0.076f, 0.055f), 7);
                }

                // Heavy iron chains draped over the cathedral collar down the flanks.
                GothicCraft.ChainLinks(Chest[Slot.DarkMetal], new[]
                {
                    new Vector3(s * 1.48f, 2.92f, 0.52f),
                    new Vector3(s * 1.82f, 2.05f, 0.76f),
                    new Vector3(s * 1.96f, 1.05f, 0.26f),
                    new Vector3(s * 1.50f, 0.40f, -0.64f)
                }, 0.12f);
            }

            // Heavy carved stone collar vault with a front throat-notch so the dropping lower jaw opens completely clear of the masonry!
            var collar = new Vector3[33];
            for (int i = 0; i <= 32; i++)
            {
                Vector3 a = Quarter(i % 32 * (360f / 32f));
                float backLift = Mathf.Clamp01(-a.z * 0.65f + 0.42f);
                float frontDip = Mathf.Pow(Mathf.Clamp01(a.z), 2f) * 0.30f;
                collar[i] = new Vector3(a.x * 1.34f, 2.74f + backLift * 0.72f - frontDip, a.z * 1.04f + 0.14f);
            }
            Chest[Slot.Stone].Sweep(collar, Curve.Radii(33, V(0.28f, 0.18f), V(0.28f, 0.18f)), Vector3.up, 9, 0.6f, false, false);
            for (int i = 0; i <= 32; i++) collar[i].y += 0.18f;
            Chest[Slot.Gilt].Sweep(collar, Curve.Radii(33, V(0.075f, 0.065f), V(0.075f, 0.065f)), Vector3.up, 7, 0.8f, false, false);

            // Solid dark carved masonry shoulder-deck sealing the neck collar so bowing/broken poses never reveal a hollow chest pipe!
            Chest[Slot.Stone].Blob(new Vector3(0f, 2.74f, 0.14f), new Vector3(1.16f, 0.24f, 0.92f), 0.08f, 17, 8, 12);
            // Wet eldritch flesh neck-stalk well above the chest arch.
            Chest[Slot.Flesh].Sweep(Curve.Through(7, new Vector3(0f, 2.80f, 0.46f), new Vector3(0f, 3.06f, 0.88f), new Vector3(0f, 3.30f, 1.18f)),
                Curve.Radii(7, V(0.46f, 0.42f), V(0.42f, 0.38f), V(0.36f, 0.36f)), Vector3.right, 12, 1.1f);
            // Draped tattered shroud mantle cascading over the upper hunch and shoulders.
            for (int s = -1; s <= 1; s += 2)
                GothicCraft.PleatedDrape(Chest, new Vector3(s * 1.08f, 3.04f, -0.22f),
                    new Vector3(s * 0.8f, 0f, 0.6f), new Vector3(s * 0.45f, 0.35f, -0.82f),
                    0.96f, 1.38f, 1.85f, 4, 0.10f, 0.22f, 51 + s * 4, giltBorders: true);
        }

        void BuildTowersAndOrgan()
        {
            // Heavy rear stone-and-bronze cathedral boiler vault housing the pipe organ manifold.
            Chest[Slot.OldBrass].Sweep(Curve.Through(11, new Vector3(-1.46f, 2.06f, -1.16f), new Vector3(0f, 2.22f, -1.58f), new Vector3(1.46f, 2.06f, -1.16f)),
                Curve.Radii(11, V(0.48f, 0.46f), V(0.74f, 0.68f), V(0.48f, 0.46f)), Vector3.up, 14, 0.6f);
            foreach (float x in new[] { -0.92f, -0.32f, 0.32f, 0.92f })
                Collar(Chest[Slot.Stone], new Vector3(x, 2.22f - x * x * 0.10f, -1.58f + x * x * 0.22f), new Vector3(1f, -x * 0.18f, x * 0.32f), V(0.78f, 0.72f) * (1f - x * x * 0.16f), 0.18f, Vector3.up);
            // Twin lower stone buttress piers supporting the boiler across the lower back + central gothic rose-grate & bone spine!
            for (int s = -1; s <= 1; s += 2)
            {
                GothicCraft.ButtressPier(Chest, new Vector3(s * 0.96f, 0.32f, -1.04f), new Vector3(s * 0.22f, 0f, -0.97f), Vector3.up, 0.56f, 0.48f, 1.95f, pinnacle: false);
                // Wet fleshy conduits pulsing out of the spine into the boiler manifold.
                Chest[Slot.Flesh].Tube(Curve.Through(8, new Vector3(s * 0.44f, 1.48f, -1.12f), new Vector3(s * 0.68f, 1.80f, -1.86f), new Vector3(s * 0.52f, 2.38f, -1.96f), new Vector3(s * 0.34f, 2.66f, -1.56f)),
                    Curve.Taper(8, 0.19f, 0.13f), 9, 0.12f, 81 + s);
            }
            // Central lower-back gothic stained-glass rose-lancet flanked by exposed bone vertebrae so the rear silhouette is rich head-to-toe!
            GothicCraft.LancetWindow(Chest, new Vector3(0f, 1.06f, -1.36f), Vector3.back, Vector3.up, 0.34f, 0.52f, 0.08f);
            for (int v = 0; v < 4; v++)
                Chest[Slot.OldBone].Box(new Vector3(0f, 0.44f + v * 0.26f, -1.30f - v * 0.03f), new Vector3(0.28f, 0.12f, 0.24f), 0.75f);

            // Twin squat, heavy Gothic Stone Belfry Buttress Towers flanking the organ pipes (compact height ~10.3m world).
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 baseAt = new Vector3(s * 1.18f, 2.90f, -1.14f);
                Chest[Slot.Stone].Box(baseAt, new Vector3(0.86f, 1.64f, 0.88f), 0.88f);
                Chest[Slot.Stone].Box(baseAt + Vector3.up * 0.80f, new Vector3(1.02f, 0.18f, 1.02f), 1.05f);
                // Stepped gothic spire & tarnished gilt cross finial.
                Chest[Slot.Stone].Box(baseAt + Vector3.up * 1.18f, new Vector3(0.82f, 0.66f, 0.82f), 0.08f);
                Chest[Slot.Gilt].Tube(new[] { baseAt + Vector3.up * 1.46f, baseAt + Vector3.up * 1.82f }, new[] { 0.052f, 0.01f }, 6);
                Chest[Slot.Gilt].Box(baseAt + Vector3.up * 1.66f, new Vector3(0.26f, 0.052f, 0.052f));
                // Glowing stained-glass lancets on rear and outer faces of each belfry tower.
                GothicCraft.LancetWindow(Chest, baseAt + new Vector3(0f, 0.10f, -0.45f), Vector3.back, Vector3.up, 0.21f, 0.46f, 0.06f);
                GothicCraft.LancetWindow(Chest, baseAt + new Vector3(s * 0.44f, 0.10f, 0f), new Vector3(s, 0f, 0f), Vector3.up, 0.20f, 0.44f, 0.06f);
                // Melted tallow church candles perched on the upper belfry cornice!
                GothicCraft.CandleCluster(Chest, baseAt + new Vector3(s * 0.18f, 0.88f, 0.26f), 0.90f, 4, rng);
            }

            // Great Cathedral Pipe Organ Rank (THE PIPES WEAK POINT): 9 thick bronze & gilt steam organ pipes!
            var ventSpecs = new (Vector3 foot, Vector3 top, float r)[]
            {
                (new Vector3(-0.62f, 2.22f, -1.42f), Vents[0], 0.21f),
                (new Vector3( 0.62f, 2.22f, -1.42f), Vents[1], 0.21f),
                (new Vector3(-0.24f, 2.26f, -1.48f), Vents[2], 0.24f),
                (new Vector3( 0.24f, 2.26f, -1.48f), Vents[3], 0.24f),
                (new Vector3( 0.00f, 1.94f, -1.68f), Vents[4], 0.22f),
            };
            foreach (var p in ventSpecs)
                GothicCraft.OrganPipe(Chest, p.foot, p.top, p.r, new Vector3(p.top.x * 0.25f, 0f, -1f), rng, splitTip: true);

            var extraPipes = new (Vector3 foot, Vector3 top, float r)[]
            {
                (new Vector3(-1.38f, 2.08f, -1.36f), new Vector3(-1.56f, 3.74f, -1.46f), 0.16f),
                (new Vector3( 1.38f, 2.08f, -1.36f), new Vector3( 1.56f, 3.74f, -1.46f), 0.16f),
                (new Vector3(-0.48f, 1.94f, -1.76f), new Vector3(-0.56f, 3.56f, -1.98f), 0.16f),
                (new Vector3( 0.48f, 1.94f, -1.76f), new Vector3( 0.56f, 3.56f, -1.98f), 0.16f),
            };
            foreach (var p in extraPipes)
                GothicCraft.OrganPipe(Chest, p.foot, p.top, p.r, Vector3.back, rng, splitTip: true);

            // Gothic carved stone & gilt organ-case fretwork rail bracing the pipes across the back.
            Chest[Slot.DarkMetal].Box(new Vector3(0f, 3.26f, -1.62f), new Vector3(2.96f, 0.16f, 0.22f));
            Chest[Slot.Gilt].Box(new Vector3(0f, 3.26f, -1.74f), new Vector3(2.88f, 0.075f, 0.06f));
        }

        void BuildHead()
        {
            const float mouth = Face.MouthHeight;
            Shape On(Part part, Slot slot, Vector3 offset) => part[slot].Place(offset, Vector3.zero, FaceSize);
            Vector3 leftHinge = maskLeft.RestPosition, rightHinge = maskRight.RestPosition, jawHinge = Jaw.RestPosition;

            // === 1. POINTED GOTHIC CATHEDRAL COWL / HOOD & COMPACT IRON RELIQUARY NIMBUS (on Head) ===
            // Swept, organic-architectural dark stone gothic hood tapering backward cleanly into the shoulders (not a flat box in side profile!).
            Head[Slot.Stone].Surface(30, 14, false, (u, v) =>
            {
                float s = u * 2f - 1f, abs = Mathf.Abs(s);
                float angle = s * Mathf.PI * 0.62f;
                float depth = Mathf.Lerp(-0.76f, 0.78f, v);
                float backTaper = Mathf.Lerp(0.66f, 1.0f, Mathf.Sqrt(v));
                float peak = Mathf.Pow(1f - abs, 1.55f) * Mathf.Lerp(0.06f, 0.54f, v);
                float wide = 0.90f * backTaper * (1f - 0.12f * (1f - abs) * v);
                float tall = 0.94f * backTaper;
                float dropBack = (1f - v) * (1f - v) * 0.32f;
                return new Vector3(Mathf.Sin(angle) * wide, 0.86f + Mathf.Cos(angle) * tall + peak - dropBack, depth + Mathf.Cos(angle) * 0.12f * v);
            }, new Vector3(0f, 0.78f, 0.05f), null, 2.2f, 1.4f);
            // Gilt gothic pointed arch brow-molding & stone crockets crowning the front edge of the cowl.
            var hoodRim = new Vector3[21];
            for (int i = 0; i <= 20; i++)
            {
                float s = i / 20f * 2f - 1f, abs = Mathf.Abs(s), angle = s * Mathf.PI * 0.60f;
                float peak = Mathf.Pow(1f - abs, 1.55f) * 0.56f;
                hoodRim[i] = new Vector3(Mathf.Sin(angle) * 0.92f, 0.86f + Mathf.Cos(angle) * 0.96f + peak, 0.79f + Mathf.Cos(angle) * 0.12f);
            }
            Head[Slot.Gilt].Sweep(hoodRim, Curve.Radii(21, V(0.062f, 0.072f), V(0.086f, 0.086f), V(0.062f, 0.072f)), Vector3.forward, 8, 0.8f);
            // Draped dark shroud hood sides falling down onto the stone collar.
            for (int s = -1; s <= 1; s += 2)
                GothicCraft.PleatedDrape(Head, new Vector3(s * 0.68f, 1.24f, 0.20f),
                    new Vector3(0f, 0f, -s), new Vector3(s * 0.92f, 0.22f, 0.12f),
                    0.96f, 1.18f, 1.38f, 3, 0.07f, 0.14f, 67 + s * 2, giltBorders: true);

            // Compact, sinister wrought-iron & gilt thorned nimbus tight behind the hood (never steals focus from the mask!).
            var halo = new Vector3[25];
            for (int i = 0; i <= 24; i++)
            {
                float a = Mathf.Lerp(-122f, 122f, i / 24f) * Mathf.Deg2Rad;
                halo[i] = new Vector3(Mathf.Sin(a) * 0.98f, 0.98f + Mathf.Cos(a) * 1.04f, -0.34f);
            }
            Head[Slot.DarkMetal].Tube(halo, Curve.Taper(25, 0.055f, 0.055f), 7);
            for (int i = 0; i < 11; i++)
            {
                float a = Mathf.Lerp(-105f, 105f, i / 10f) * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), -0.06f).normalized;
                Vector3 root = new Vector3(Mathf.Sin(a) * 0.98f, 0.98f + Mathf.Cos(a) * 1.04f, -0.34f);
                float len = i % 2 == 0 ? 0.54f : 0.32f;
                Head[i % 2 == 0 ? Slot.Gilt : Slot.DarkMetal].Tube(new[] { root, root + dir * (len * 0.55f), root + dir * len }, new[] { 0.045f, 0.028f, 0.004f }, 5);
            }

            // === 2. ELDRITCH LIVING HORROR RECESSED CLEANLY INSIDE THE SKULL (100% hidden when closed, terrifying when open!) ===
            Head[Slot.Flesh].Blob(new Vector3(0f, 0.94f, -0.04f), new Vector3(0.41f, 0.56f, 0.42f), 0.18f, 13, 12, 18);
            Head[Slot.Shroud].Blob(new Vector3(0f, 0.38f, 0.08f), new Vector3(0.32f, 0.30f, 0.34f), 0f, 0, 8, 12);
            On(Throat, Slot.Furnace, Vector3.zero).Blob(new Vector3(0f, 0.045f, 0.022f), new Vector3(0.036f, 0.036f, 0.032f), 0.30f, 6, 10, 14);
            On(Tongue, Slot.Furnace, -jawHinge).Blob(new Vector3(0f, 0.028f, 0.036f), new Vector3(0.028f, 0.010f, 0.026f), 0.28f, 2, 7, 12);

            // FIVE ASYMMETRICAL, ORGANICALLY CLUSTERED WET-LIDDED ELDRITCH EYES (lovecraftian mismatch, never a neat grid!):
            // Giant cyclopean upper eye slightly off-centre + staggered fierce socket eyes + smaller lower squinting eyes:
            GothicCraft.EldritchEye(Head, new Vector3(0.04f, 1.24f, 0.35f), new Vector3(0.05f, 0.06f, 1f), Vector3.up, 0.145f, 0.80f);
            GothicCraft.EldritchEye(Head, new Vector3(-0.24f, 0.98f, 0.35f), new Vector3(-0.24f, 0.02f, 0.97f), Vector3.up, 0.128f, 0.74f);
            GothicCraft.EldritchEye(Head, new Vector3(0.24f, 0.88f, 0.35f), new Vector3(0.26f, -0.02f, 0.96f), Vector3.up, 0.114f, 0.70f);
            GothicCraft.EldritchEye(Head, new Vector3(-0.14f, 0.68f, 0.34f), new Vector3(-0.16f, -0.06f, 0.98f), Vector3.up, 0.092f, 0.66f);
            GothicCraft.EldritchEye(Head, new Vector3(0.19f, 0.62f, 0.33f), new Vector3(0.24f, -0.08f, 0.96f), Vector3.up, 0.082f, 0.62f);

            // Wet sinewy flesh tendons & bone brow arches inside the inner cranium.
            for (int s = -1; s <= 1; s += 2)
            {
                Head[Slot.Flesh].Tube(Curve.Through(7, new Vector3(s * 0.30f, 1.32f, 0.18f), new Vector3(s * 0.35f, 0.92f, 0.32f), new Vector3(s * 0.28f, 0.48f, 0.34f)), Curve.Taper(7, 0.058f, 0.040f), 7);
                Head[Slot.OldBone].Tube(Curve.Through(6, new Vector3(s * 0.06f, 1.42f, 0.34f), new Vector3(s * 0.28f, 1.24f, 0.36f), new Vector3(s * 0.38f, 0.88f, 0.24f)), Curve.Taper(6, 0.046f, 0.028f), 6);
            }

            // === 3. PALE CARVED WEEPING SAINT FUNERARY MASK (MaskLeft + MaskRight + Jaw) ===
            Face.Skin(On(maskLeft, Slot.OldBone, -leftHinge), 0.05f, 0.015f, 128, 108, 5f, p => p.x <= 0.0004f && p.y >= mouth - 0.0006f && p.z > -0.022f);
            Face.Skin(On(maskRight, Slot.OldBone, -rightHinge), 0.05f, 0.015f, 128, 108, 5f, p => p.x >= -0.0004f && p.y >= mouth - 0.0006f && p.z > -0.022f);
            Face.Skin(On(Jaw, Slot.OldBone, -jawHinge), 0.05f, 0.015f, 96, 72, 5f, p => p.y <= mouth + 0.0006f && p.z > 0.005f && p.y > 0.002f);

            for (int sideIdx = 0; sideIdx < 2; sideIdx++)
            {
                float s = sideIdx == 0 ? -1f : 1f;
                Part door = sideIdx == 0 ? maskLeft : maskRight;
                Vector3 h = sideIdx == 0 ? leftHinge : rightHinge;

                // Calm, downcast closed saint eyelid + dark dried-blood weeping tears down the smooth pale marble cheeks!
                Vector3 eyeDir = (Face.Front(s * Face.EyeSpread, Face.EyeHeight, 0.05f) - new Vector3(0f, 0.118f, 0f)).normalized;
                Vector3 eyeC = (Face.Front(s * Face.EyeSpread, Face.EyeHeight, 0.05f) + eyeDir * 0.015f) * FaceSize - h;
                door[Slot.OldBone].Blob(eyeC + new Vector3(0f, 0.015f, 0.005f), new Vector3(0.115f, 0.055f, 0.045f), 0f, 0, 6, 9);
                door[Slot.Shroud].Tube(Curve.Through(7, eyeC + new Vector3(-s * 0.10f, 0.005f, 0.032f), eyeC + new Vector3(0f, -0.024f, 0.050f), eyeC + new Vector3(s * 0.105f, 0.004f, 0.024f)),
                    new[] { 0.012f, 0.017f, 0.021f, 0.021f, 0.019f, 0.015f, 0.010f }, 6);
                // Weeping crimson-dark tear tracks running smoothly down the pale cheeks!
                door[Slot.Flesh].Tube(Curve.Through(8,
                    eyeC + new Vector3(-s * 0.045f, -0.02f, 0.048f),
                    eyeC + new Vector3(-s * 0.035f, -0.20f, 0.054f),
                    eyeC + new Vector3(-s * 0.052f, -0.39f, 0.040f),
                    eyeC + new Vector3(-s * 0.032f, -0.56f, 0.005f)),
                    Curve.Taper(8, 0.021f, 0.008f), 6);

                // Serene gothic pointed tiara/diadem crest arching high across the saint's UPPER forehead, meeting cleanly at midline!
                var tiara = new Vector3[7];
                for (int k = 0; k <= 6; k++)
                {
                    float u = k / 6f;
                    float fx = s * Mathf.Lerp(0.0004f, 0.056f, u);
                    float fy = Mathf.Lerp(0.204f, 0.168f, u * u);
                    Vector3 fp = Face.Front(fx, fy, 0.05f);
                    Vector3 fd = (fp - new Vector3(0f, 0.118f, 0f)).normalized;
                    tiara[k] = (fp + fd * 0.017f) * FaceSize - h;
                }
                door[Slot.Gilt].Tube(tiara, Curve.Taper(7, 0.030f, 0.018f), 6);
                // Thick bevelled gilt-and-iron shutter edge lining the inner split seam so opened doors look thick & architectural (no jagged thin paper!).
                var edgeBevel = new Vector3[11];
                for (int k = 0; k <= 10; k++)
                {
                    float fy = Mathf.Lerp(mouth + 0.003f, Face.Height - 0.012f, k / 10f);
                    Vector3 fp = Face.Front(s * 0.002f, fy, 0.05f);
                    Vector3 fd = (fp - new Vector3(0f, 0.118f, 0f)).normalized;
                    edgeBevel[k] = (fp + fd * 0.010f) * FaceSize - h - Vector3.forward * 0.035f;
                }
                door[Slot.Gilt].Sweep(edgeBevel, Curve.Radii(11, V(0.018f, 0.048f), V(0.020f, 0.056f), V(0.016f, 0.042f)), Vector3.right, 6, 1f);

                // Heavy wrought-iron door hinges at the temples.
                Collar(Head[Slot.DarkMetal], h + new Vector3(s * 0.04f, 0.12f, 0f), Vector3.up, V(0.082f, 0.082f), 0.24f, Vector3.right);
                Collar(Head[Slot.DarkMetal], h + new Vector3(s * 0.04f, -0.22f, 0f), Vector3.up, V(0.082f, 0.082f), 0.24f, Vector3.right);

                // VERTICAL SPLIT FANGS tucked cleanly BEHIND the stone mask rim so ZERO poke out when closed, then bloom outward when opened!
                for (int f = 0; f < 6; f++)
                {
                    float fy = Mathf.Lerp(mouth + 0.022f, Face.Height - 0.052f, f / 5f);
                    Vector3 basePt = Face.Front(s * 0.016f, fy, 0.05f) * FaceSize - h - Vector3.forward * 0.16f;
                    float len = rng.Range(0.13f, 0.21f) * (f is 2 or 3 ? 1.22f : 1f);
                    door[Slot.OldBone].Sweep(new[] { basePt, basePt + new Vector3(-s * len * 0.55f, -0.02f, -0.04f), basePt + new Vector3(-s * len, -0.04f, -0.06f) },
                        new[] { V(0.030f, 0.032f), V(0.023f, 0.025f), V(0.005f, 0.005f) }, Vector3.up, 6, 3f);
                }
                door[Slot.Flesh].Blob(new Vector3(-s * 0.24f, 0.05f, 0.24f), new Vector3(0.18f, 0.38f, 0.07f), 0.18f, 44 + sideIdx, 7, 10);
            }

            // Recessed upper palate & lower jaw fangs (z pulled back cleanly behind the closed lips!).
            for (int row = 0; row < 2; row++)
                for (int i = 0; i < 13; i++)
                {
                    float x = (i - 6) * 0.0064f, z = 0.074f - x * x * 12f;
                    float tall = rng.Range(0.015f, 0.024f) * (Mathf.Abs(i - 6) is 2 or 3 ? 1.38f : 1f);
                    if (row == 0 && i == 3 || row == 1 && i == 9) continue;
                    var at = new Vector3(x, mouth + (row == 0 ? 0.008f : -0.008f), z - 0.010f);
                    Vector3 way = row == 0 ? Vector3.down : Vector3.up;
                    Shape shape = row == 0 ? On(Head, Slot.OldBone, Vector3.zero) : On(Jaw, Slot.OldBone, -jawHinge);
                    shape.Sweep(new[] { at - way * 0.006f, at + way * (tall * 0.55f), at + way * tall + new Vector3(rng.Signed() * 0.0012f, 0f, -0.002f) },
                        new[] { V(0.0035f, 0.0038f), V(0.0029f, 0.0031f), V(0.0007f, 0.0007f) }, Vector3.right, 6, 5f);
                }
            // Dark iron lower-jaw collar frame & recessed wet flesh tendons inside the jaw.
            On(Jaw, Slot.DarkMetal, -jawHinge).Sweep(Curve.Through(9, new Vector3(-0.054f, 0.070f, -0.004f), new Vector3(-0.048f, 0.024f, 0.024f), new Vector3(0f, 0.010f, 0.066f), new Vector3(0.048f, 0.024f, 0.024f), new Vector3(0.054f, 0.070f, -0.004f)),
                Curve.Radii(9, V(0.008f, 0.006f), V(0.010f, 0.007f), V(0.010f, 0.007f), V(0.010f, 0.007f), V(0.008f, 0.006f)), Vector3.up, 8, 4f);
            for (int s = -1; s <= 1; s += 2)
                Jaw[Slot.Flesh].Tube(Curve.Through(6, new Vector3(s * 0.30f, -0.04f, 0.12f), new Vector3(s * 0.27f, -0.20f, 0.22f), new Vector3(s * 0.16f, -0.32f, 0.32f)), Curve.Taper(6, 0.048f, 0.032f), 7);
        }

        void BuildLeg(int i)
        {
            float s = i == 0 ? 1f : -1f;
            Part thigh = Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 1.08f, -0.10f, 0f));
            thigh[Slot.DarkMetal].Blob(Vector3.zero, new Vector3(0.52f, 0.52f, 0.54f), 0f, 0, 10, 14);
            Bar(thigh[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -LegLength, 0f), V(0.42f, 0.42f), V(0.35f, 0.35f), Vector3.forward, 12 + i);
            // Monumental bundled gothic stone column cuisses with carved vertical ribs & gilt banding.
            thigh[Slot.Stone].Surface(24, 10, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(-0.10f, -LegLength + 0.12f, v);
                float r = Mathf.Lerp(0.62f, 0.52f, v) * (1f + 0.10f * Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 3f)), 3f));
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * 1.05f);
            }, new Vector3(0f, -LegLength * 0.5f, 0f), null, 3f, 1.5f);
            foreach (float f in new[] { 0.28f, 0.72f })
                Collar(thigh[Slot.OldBrass], new Vector3(0f, -LegLength * f, 0f), Vector3.up, V(0.60f, 0.62f) * (1f - f * 0.12f), 0.16f, Vector3.right);
            thigh[Slot.Flesh].Tube(Curve.Through(7, new Vector3(-s * 0.36f, -0.14f, 0.26f), new Vector3(-s * 0.44f, -0.72f, 0.34f), new Vector3(-s * 0.32f, -1.24f, 0.20f)), Curve.Taper(7, 0.18f, 0.14f), 8);

            Part shin = Shins[i] = Add(i == 0 ? "Right shin" : "Left shin", thigh, new Vector3(0f, -LegLength, 0f));
            Collar(shin[Slot.DarkMetal], Vector3.zero, Vector3.right, V(0.46f, 0.46f), 0.88f, Vector3.up);
            // Sculpted gothic stone knee shrine with pale weeping saint boss!
            shin[Slot.Stone].Box(new Vector3(0f, 0.06f, 0.34f), new Vector3(0.78f, 0.88f, 0.48f), 0.82f);
            GothicCraft.CarvedSaintRelief(shin, new Vector3(0f, 0.08f, 0.56f), Vector3.forward, Vector3.up, 0.46f, halo: false);
            shin[Slot.Gilt].Tube(new[] { new Vector3(0f, 0.48f, 0.56f), new Vector3(0f, 0.78f, 0.62f) }, new[] { 0.075f, 0.01f }, 6);

            // Flared gothic cathedral-pillar greave with sharp front buttress crest.
            Bar(shin[Slot.DarkMetal], Vector3.zero, new Vector3(0f, -LegLength, 0f), V(0.38f, 0.38f), V(0.38f, 0.38f), Vector3.forward, 21 + i);
            shin[Slot.Stone].Surface(24, 10, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(-0.22f, -LegLength + 0.06f, v);
                float fin = Mathf.Sin(a) > 0.65f ? (Mathf.Sin(a) - 0.65f) * 0.44f : 0f;
                float r = Mathf.Lerp(0.49f, 0.64f, v) + fin;
                return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            }, new Vector3(0f, -LegLength * 0.5f, 0f), null, 3f, 1.5f);
            foreach (float f in new[] { 0.34f, 0.76f })
                Collar(shin[Slot.OldBrass], new Vector3(0f, -LegLength * f, 0f), Vector3.up, V(0.56f + f * 0.1f, 0.58f + f * 0.1f), 0.16f, Vector3.right);
            GothicCraft.PleatedDrape(shin, new Vector3(0f, -0.42f, -0.46f), Vector3.left, Vector3.back, 0.68f, 0.84f, 0.96f, 3, 0.07f, 0.14f, 91 + i, giltBorders: false);

            // Massive plinth-shod foot landing squarely at y = -AnkleHeight (-0.40) -> world y = 0.00!
            Part foot = Feet[i] = Add(i == 0 ? "Right foot" : "Left foot", shin, new Vector3(0f, -LegLength, 0f));
            foot[Slot.Stone].Box(new Vector3(0f, -0.20f, 0.08f), new Vector3(1.08f, 0.40f, 1.34f), 0.80f);
            foot[Slot.OldBrass].Box(new Vector3(0f, -0.06f, 0.12f), new Vector3(1.14f, 0.14f, 1.40f), 0.88f);
            for (int t = 0; t < 4; t++)
            {
                float turn = t == 3 ? 180f : (t - 1f) * 26f;
                Vector3 way = new Vector3(Mathf.Sin(turn * Mathf.Deg2Rad), 0f, Mathf.Cos(turn * Mathf.Deg2Rad));
                Vector3 at = new Vector3(0f, -0.22f, 0.10f) + way * 0.54f;
                foot[Slot.DarkMetal].Sweep(Curve.Through(8, at, at + way * 0.30f + Vector3.up * 0.06f, at + way * 0.58f + Vector3.down * 0.04f, at + way * 0.76f + Vector3.down * 0.17f),
                    Curve.Radii(8, V(0.20f, 0.18f), V(0.19f, 0.17f), V(0.14f, 0.13f), V(0.02f, 0.02f)), Vector3.Cross(Vector3.up, way), 9, 0.6f);
            }
        }

        void BuildArm(Part upper, Part fore, float s, float length, float bulk, bool crackedFlesh)
        {
            Vector3 elbow = fore.RestPosition, wrist = new Vector3(0f, -length, 0f), middle = new Vector3(s * 0.08f, 0.08f, 0f);

            // === MONUMENTAL GOTHIC CATHEDRAL BUTTRESS-VAULT PAULDRON ===
            upper[Slot.DarkMetal].Blob(middle, new Vector3(0.84f, 0.82f, 0.86f), 0f, 0, 10, 14);
            // Multi-tiered ribbed gothic stone shoulder vault.
            for (int layer = 1; layer >= 0; layer--)
            {
                float size = 1.06f + layer * 0.11f, reach = 0.42f + layer * 0.14f;
                upper[Slot.Stone].Place(middle + new Vector3(s * (0.04f + layer * 0.05f), 0.14f - layer * 0.25f, 0f), new Vector3(0f, 0f, -s * (22f + layer * 10f)))
                    .Surface(32, 12, true, (u, v) =>
                    {
                        float a = u * Mathf.PI * 2f, p = v * Mathf.PI * reach;
                        float rib = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 4f)), 4f) * 0.14f;
                        float step = v > 0.72f ? 0.06f : 0f;
                        return new Vector3(Mathf.Sin(p) * Mathf.Cos(a) * 0.96f, Mathf.Cos(p) * 0.90f, Mathf.Sin(p) * Mathf.Sin(a) * 1.04f) * (size * (1f + rib + step));
                    }, Vector3.zero, null, 3.5f, 1.8f);
            }
            upper[Slot.Stone].ResetPlace();

            // Bold gilt gothic arch ribs & riveted bronze lower lame framing the massive stone vault.
            var rim = new Vector3[17];
            for (int k = 0; k <= 16; k++)
            {
                float a = Mathf.Lerp(-125f, 125f, k / 16f) * Mathf.Deg2Rad;
                rim[k] = middle + new Vector3(s * 0.44f + Mathf.Cos(a) * 0.54f * s, -0.22f + Mathf.Cos(a) * 0.34f, Mathf.Sin(a) * 1.08f);
            }
            upper[Slot.OldBrass].Sweep(rim, Curve.Radii(17, V(0.14f, 0.08f), V(0.18f, 0.10f), V(0.14f, 0.08f)), Vector3.up, 7, 0.8f);
            for (int k = 0; k <= 16; k++) rim[k] += new Vector3(s * 0.04f, 0.18f, 0f);
            upper[Slot.Gilt].Sweep(rim, Curve.Radii(17, V(0.06f, 0.055f), V(0.075f, 0.065f), V(0.06f, 0.055f)), Vector3.up, 6, 0.8f);

            // Architectural stepped stone buttress belfry-gable on the crown of each shoulder + PROUD stained-glass lancets & gilt ribs!
            GothicCraft.ButtressPier(upper, middle + new Vector3(s * 0.24f, 0.58f, -0.06f), new Vector3(s * 0.78f, 0.18f, 0.60f), Vector3.up, 0.66f, 0.58f, 0.92f, pinnacle: true);
            // Proud forward-3/4 glowing stained-glass lancet window set OUTSIDE the stone dome so warm sanctuary light shows clearly from front!
            GothicCraft.LancetWindow(upper, middle + new Vector3(s * 0.56f, 0.16f, 1.04f), new Vector3(s * 0.42f, 0.20f, 0.89f), Vector3.up, 0.26f, 0.44f, 0.065f);
            // Proud outer-side stained-glass lancet window.
            GothicCraft.LancetWindow(upper, middle + new Vector3(s * 1.16f, 0.14f, 0.06f), new Vector3(s * 0.96f, 0.22f, 0.12f), Vector3.up, 0.24f, 0.46f, 0.065f);
            // Proud rear-3/4 stained-glass lancet & bronze buttress strap so the shoulders read richly sculpted from behind too!
            GothicCraft.LancetWindow(upper, middle + new Vector3(s * 0.54f, 0.16f, -1.04f), new Vector3(s * 0.42f, 0.20f, -0.89f), Vector3.up, 0.24f, 0.42f, 0.065f);
            // Bold raised gothic stone & gilt vault ribs crossing over the shoulder dome.
            for (int r = -1; r <= 1; r++)
            {
                float rz = r * 0.48f;
                upper[Slot.Gilt].Tube(Curve.Through(7,
                    middle + new Vector3(s * 0.05f, 0.96f, rz * 0.6f),
                    middle + new Vector3(s * 0.78f, 0.72f, rz),
                    middle + new Vector3(s * 1.18f, -0.06f, rz * 1.05f)),
                    new[] { 0.048f, 0.058f, 0.048f, 0.056f, 0.056f, 0.052f, 0.042f }, 6);
            }
            // Melted tallow church candles perched on the shoulder stone ledge!
            GothicCraft.CandleCluster(upper, middle + new Vector3(s * 0.56f, 0.80f, 0.36f), 0.90f, 4, rng);

            if (crackedFlesh)
            {
                // Left pauldron has an eldritch breach: wet crimson flesh & pale bone ribs bursting violently out of the stonework!
                upper[Slot.Flesh].Blob(middle + new Vector3(-0.34f, 0.48f, 0.68f), new Vector3(0.46f, 0.44f, 0.44f), 0.28f, 55, 8, 12);
                for (int k = 0; k < 3; k++)
                    upper[Slot.OldBone].Tube(Curve.Through(7, middle + new Vector3(-0.18f, 0.26f + k * 0.22f, 0.64f), middle + new Vector3(-0.66f, 0.44f + k * 0.22f, 0.94f), middle + new Vector3(-1.02f, 0.24f + k * 0.16f, 0.72f)),
                        Curve.Taper(7, 0.088f, 0.015f), 6);
            }

            // Heavy gothic pillar upper arm + wet flesh tendons bulging at the inner elbow.
            Bar(upper[Slot.DarkMetal], Vector3.zero, elbow, V(0.44f, 0.42f) * bulk, V(0.38f, 0.36f) * bulk, Vector3.forward, 31 + (int)s);
            upper[Slot.Stone].Surface(20, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                Vector3 pos = Vector3.Lerp(elbow * 0.32f, elbow * 0.92f, v);
                float r = Mathf.Lerp(0.58f, 0.50f, v) * bulk * (1f + 0.09f * Mathf.Abs(Mathf.Cos(a * 3f)));
                return pos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }, elbow * 0.62f, null, 2.5f, 1.2f);
            upper[Slot.Flesh].Tube(Curve.Through(7, new Vector3(-s * 0.26f, -0.60f, 0.28f), elbow + new Vector3(-s * 0.34f, 0.38f, 0.36f), elbow + new Vector3(-s * 0.22f, -0.02f, 0.28f)), Curve.Taper(7, 0.16f * bulk, 0.14f * bulk), 7);
            GothicCraft.PleatedDrape(upper, new Vector3(s * 0.38f, -0.45f, -0.22f), new Vector3(0f, 0f, -s), new Vector3(s, 0f, -0.25f), 0.78f, 0.96f, 1.15f, 3, 0.07f, 0.16f, 73 + (int)s, giltBorders: false);

            // Forearm: gothic carved stone elbow cop + riveted old-bronze gauntlet vambrace swelling toward the weapon/claw.
            Collar(fore[Slot.OldBrass], Vector3.zero, Vector3.right, V(0.48f, 0.48f) * bulk, 0.92f * bulk, Vector3.up);
            fore[Slot.Stone].Blob(new Vector3(0f, 0.04f, -0.24f), new Vector3(0.52f, 0.48f, 0.44f) * bulk, 0.08f, 15 + (int)s, 8, 12);
            fore[Slot.Stone].Tube(new[] { new Vector3(0f, 0.04f, -0.44f), new Vector3(0f, 0.24f, -0.82f), new Vector3(0f, 0.58f, -1.10f) }, new[] { 0.20f, 0.13f, 0.015f }, 7);
            Bar(fore[Slot.DarkMetal], Vector3.zero, wrist, V(0.42f, 0.42f) * bulk, V(0.46f, 0.46f) * bulk, Vector3.forward, 41);
            fore[Slot.OldBrass].Surface(22, 8, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                Vector3 pos = Vector3.Lerp(new Vector3(0f, -0.20f, 0f), wrist * 0.96f, v);
                float r = Mathf.Lerp(0.54f, 0.68f, v) * bulk * (1f + 0.08f * Mathf.Abs(Mathf.Cos(a * 4f)));
                return pos + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
            }, wrist * 0.5f, null, 3f, 1.5f);
            Collar(fore[Slot.Gilt], wrist * 0.88f, Vector3.up, V(0.72f, 0.72f) * bulk, 0.18f, Vector3.right);
            if (crackedFlesh)
                fore[Slot.Flesh].Blob(new Vector3(0.32f, -0.90f, 0.42f) * bulk, new Vector3(0.28f, 0.46f, 0.30f) * bulk, 0.25f, 61, 7, 10);
            GothicCraft.ChainLinks(fore[Slot.DarkMetal], new[]
            {
                new Vector3(0.64f, -0.44f, 0.12f) * bulk,
                new Vector3(0f, -0.68f, 0.76f) * bulk,
                new Vector3(-0.68f, -0.92f, 0f) * bulk,
                new Vector3(0f, -1.10f, -0.76f) * bulk,
                new Vector3(0.70f, -1.26f, 0f) * bulk
            }, 0.115f);
        }

        void BuildSiegeBell()
        {
            // Heavy wrought-iron headstock yoke & gothic stone cross-beam mounting the cracked bell directly to the right wrist.
            Collar(HammerHead[Slot.OldBrass], new Vector3(0f, 0.02f, 0f), Vector3.up, V(0.68f, 0.68f), 0.32f, Vector3.right);
            HammerHead[Slot.Stone].Box(new Vector3(0f, -0.14f, 0f), new Vector3(1.26f, 0.30f, 0.90f), 0.90f);
            for (int s = -1; s <= 1; s += 2)
                HammerHead[Slot.DarkMetal].Tube(Curve.Through(7, new Vector3(s * 0.56f, -0.14f, 0f), new Vector3(s * 0.50f, -0.38f, 0f), new Vector3(s * 0.28f, -0.50f, 0f)), Curve.Taper(7, 0.11f, 0.095f), 7);

            // Compact, brutally thick cathedral siege bell profile (y = -0.32 .. -1.80) so rest clears y=0 & Hammer=2 hits y=0 cleanly!
            static float BellRadius(float v)
            {
                if (v < 0.18f) return Mathf.Lerp(0.34f, 0.68f, Mathf.SmoothStep(0f, 1f, v / 0.18f));
                if (v < 0.68f) return Mathf.Lerp(0.68f, 0.86f, (v - 0.18f) / 0.50f);
                return Mathf.Lerp(0.86f, 1.18f, Mathf.Pow((v - 0.68f) / 0.32f, 1.32f));
            }
            static bool NotCracked(Vector3 p)
            {
                if (p.z < 0.15f || p.y > -0.74f) return true;
                float u = Mathf.Clamp01((-0.74f - p.y) / 1.06f);
                float crackX = 0.26f + Mathf.Sin(u * 13f) * 0.08f + (Noise.Value(u * 18f, 7f) - 0.5f) * 0.09f;
                float halfGap = Mathf.Lerp(0.015f, 0.098f, u * u);
                return Mathf.Abs(p.x - crackX) > halfGap;
            }

            // Outer cast bronze bell wall.
            HammerHead[Slot.OldBrass].Surface(42, 18, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = Mathf.Lerp(-0.32f, -1.80f, v);
                float r = BellRadius(v) + (Noise.Value(Mathf.Cos(a) * 3f + 5f, v * 5f, Mathf.Sin(a) * 3f + 5f) - 0.5f) * 0.035f;
                return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
            }, new Vector3(0f, -1.06f, 0f), NotCracked, 4f, 2f);
            // Dark recessed interior wall of the hollow bell.
            HammerHead[Slot.DarkMetal].Surface(32, 12, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f, y = Mathf.Lerp(-0.42f, -1.78f, v);
                float r = Mathf.Max(0.18f, BellRadius(v) - 0.14f);
                return new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
            }, new Vector3(0f, -1.06f, 0f), NotCracked, 3f, 1.5f);
            // Heavy rim lip bridging outer & inner walls.
            var rimRing = new Vector3[33];
            for (int i = 0; i <= 32; i++)
            {
                float a = i % 32 / 32f * Mathf.PI * 2f;
                rimRing[i] = new Vector3(Mathf.Sin(a) * 1.12f, -1.78f, Mathf.Cos(a) * 1.12f);
            }
            HammerHead[Slot.DarkMetal].Sweep(rimRing, Curve.Radii(33, V(0.11f, 0.09f), V(0.11f, 0.09f)), Vector3.up, 7, 0.8f, false, false);

            // Embossed Gilt liturgical inscription collars + cast gothic pointed-arch relief frieze around the bell waist!
            foreach (float vBand in new[] { 0.22f, 0.42f, 0.78f, 0.94f })
            {
                float y = Mathf.Lerp(-0.32f, -1.80f, vBand), r = BellRadius(vBand) + 0.03f;
                var band = new Vector3[29];
                for (int i = 0; i <= 28; i++)
                {
                    float a = i % 28 / 28f * Mathf.PI * 2f;
                    band[i] = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
                }
                HammerHead[Slot.Gilt].Sweep(band, Curve.Radii(29, V(0.052f, 0.042f), V(0.052f, 0.042f)), Vector3.up, 6, 1.2f, false, false);
            }
            // Cast gothic pointed blind-arches ringing the waist of the bell!
            for (int k = 0; k < 8; k++)
            {
                float a0 = k / 8f * Mathf.PI * 2f, aMid = (k + 0.5f) / 8f * Mathf.PI * 2f, a1 = (k + 1f) / 8f * Mathf.PI * 2f;
                float rBot = BellRadius(0.76f) + 0.035f, rTop = BellRadius(0.44f) + 0.035f;
                Vector3 p0 = new Vector3(Mathf.Sin(a0) * rBot, -1.44f, Mathf.Cos(a0) * rBot);
                Vector3 pApex = new Vector3(Mathf.Sin(aMid) * rTop, -0.96f, Mathf.Cos(aMid) * rTop);
                Vector3 p1 = new Vector3(Mathf.Sin(a1) * rBot, -1.44f, Mathf.Cos(a1) * rBot);
                HammerHead[Slot.Gilt].Tube(new[] { p0, Vector3.Lerp(p0, pApex, 0.6f) * 1.02f, pApex, Vector3.Lerp(p1, pApex, 0.6f) * 1.02f, p1 },
                    new[] { 0.038f, 0.038f, 0.045f, 0.038f, 0.038f }, 5);
            }
            // Wet crimson flesh & glowing furnace seam wedged inside the jagged lightning crack!
            HammerHead[Slot.Flesh].Tube(Curve.Through(7, new Vector3(0.26f, -0.78f, 0.72f), new Vector3(0.30f, -1.12f, 0.79f), new Vector3(0.24f, -1.46f, 0.90f), new Vector3(0.32f, -1.74f, 1.02f)),
                Curve.Taper(7, 0.055f, 0.095f), 6);
            HammerHead[Slot.Furnace].Tube(Curve.Through(5, new Vector3(0.26f, -0.96f, 0.68f), new Vector3(0.27f, -1.36f, 0.80f), new Vector3(0.30f, -1.68f, 0.92f)),
                Curve.Taper(5, 0.032f, 0.048f), 5);

            // SERRATED TOOTHED RIM: 14 forged-iron & stained-bone liturgical spikes ringing the flared bell mouth!
            const int teeth = 14;
            for (int k = 0; k < teeth; k++)
            {
                float a = k / (float)teeth * Mathf.PI * 2f;
                Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
                Vector3 basePt = dir * 1.10f + new Vector3(0f, -1.76f, 0f);
                float len = (k % 2 == 0 ? 0.32f : 0.22f) + rng.Range(-0.02f, 0.03f);
                HammerHead[k % 2 == 0 ? Slot.DarkMetal : Slot.OldBone].Tube(
                    new[] { basePt, basePt + Vector3.down * (len * 0.55f) + dir * 0.04f, basePt + Vector3.down * len - dir * 0.06f },
                    new[] { 0.115f, 0.072f, 0.008f }, 6);
            }
            // Heavy iron-and-skull pendulum clapper tucked just inside the toothed rim (tip at y = -2.02).
            HammerHead[Slot.DarkMetal].Tube(new[] { new Vector3(0f, -0.44f, 0f), new Vector3(0.04f, -1.24f, 0.04f), new Vector3(0.07f, -1.72f, 0.06f) }, new[] { 0.09f, 0.08f, 0.11f }, 8);
            HammerHead[Slot.OldBone].Blob(new Vector3(0.07f, -1.80f, 0.06f), new Vector3(0.24f, 0.25f, 0.24f), 0.14f, 17, 8, 10);
            HammerHead[Slot.DarkMetal].Tube(new[] { new Vector3(0.07f, -1.96f, 0.06f), new Vector3(0.07f, -2.06f, 0.06f) }, new[] { 0.08f, 0.01f }, 6);
            // Tattered liturgical banner ribbon trailing from the rear of the bell yoke.
            GothicCraft.PleatedDrape(HammerHead, new Vector3(0f, -0.24f, -0.64f), Vector3.left, Vector3.back, 0.86f, 1.04f, 1.18f, 3, 0.07f, 0.16f, 83, giltBorders: true);
        }

        void BuildCenser()
        {
            // Prominent swinging gothic reliquary thurible / skull-censer suspended from the outer left wrist cuff!
            GothicCraft.ChainLinks(censer[Slot.DarkMetal], new[] { Vector3.zero, new Vector3(-0.08f, -0.42f, 0f), new Vector3(-0.14f, -0.84f, 0f) }, 0.088f);
            Vector3 body = new Vector3(-0.14f, -1.16f, 0f);
            censer[Slot.Gilt].Place(new Vector3(-0.14f, 0f, 0f)).Lathe(8, true, V(0.04f, -0.80f), V(0.30f, -0.96f), V(0.38f, -1.08f), V(0.34f, -1.28f), V(0.18f, -1.48f), V(0.03f, -1.70f));
            censer[Slot.Gilt].ResetPlace();
            censer[Slot.Furnace].Blob(body, new Vector3(0.25f, 0.23f, 0.25f), 0.25f, 9, 7, 10);
            for (int k = 0; k < 6; k++)
            {
                float a = k * (Mathf.PI * 2f / 6f);
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                censer[Slot.DarkMetal].Tube(new[] { body + dir * 0.30f + Vector3.up * 0.26f, body + dir * 0.40f, body + dir * 0.28f + Vector3.down * 0.28f }, new[] { 0.04f, 0.044f, 0.036f }, 5);
            }
        }

        void BuildClaw()
        {
            Collar(Palm[Slot.Gilt], new Vector3(0f, 0.02f, 0f), Vector3.up, V(0.56f, 0.54f), 0.32f, Vector3.forward);
            Palm[Slot.Stone].Sweep(Curve.Through(7, new Vector3(0f, 0f, 0f), new Vector3(0f, -0.32f, 0f), new Vector3(0f, -0.64f, 0f)),
                Curve.Radii(7, V(0.48f, 0.42f), V(0.66f, 0.38f), V(0.66f, 0.30f)), Vector3.forward, 12, 0.6f);
            Palm[Slot.Flesh].Blob(new Vector3(0.22f, -0.36f, 0f), new Vector3(0.34f, 0.36f, 0.52f), 0.22f, 29, 7, 10);
            for (int f = 0; f < 5; f++)
            {
                bool thumb = f == 4;
                float z = thumb ? 0.46f : (f - 1.5f) * 0.38f;
                float size = thumb ? 0.78f : f == 0 || f == 3 ? 0.88f : 1.02f;
                Part talon = Talons[f] = Add(thumb ? "Thumb talon" : "Talon " + (f + 1), Palm, thumb ? new Vector3(0.22f, -0.22f, 0.50f) : new Vector3(0f, -0.58f, z));
                Vector3[] path = Curve.Through(16,
                    Vector3.zero,
                    new Vector3(-0.14f, -0.44f, z * 0.10f) * size,
                    new Vector3(-0.08f, -0.94f, z * 0.16f) * size,
                    new Vector3(0.26f, -1.42f, z * 0.12f) * size,
                    new Vector3(0.76f, -1.66f, 0f) * size);
                talon[Slot.OldBone].Sweep(path, Curve.Radii(16, V(0.18f, 0.17f), V(0.17f, 0.16f), V(0.14f, 0.12f), V(0.095f, 0.075f), V(0.006f, 0.006f)), Vector3.right, 10, 0.9f);
                foreach (int k in new[] { 0, 5, 10 })
                {
                    talon[Slot.DarkMetal].Blob(path[k], Vector3.one * (0.21f - k * 0.005f), 0f, 0, 6, 8);
                    if (k > 0) Collar(talon[Slot.Gilt], path[k], path[k + 1] - path[k - 1], V(0.20f, 0.19f) * (1f - k * 0.025f), 0.08f, Vector3.right);
                }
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

        /// <summary>Still most of the time, then a sudden jerk.</summary>
        static float Twitch(float time, float offset) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 0.9f + offset + Mathf.Sin(time * 0.37f + offset) * 2.2f)), 40f);

        public void Apply(in Pose pose)
        {
            float rise = Smooth(pose.Rise), haul = Mathf.Sin(Mathf.Clamp01(pose.Rise) * Mathf.PI), broken = Smooth(pose.Broken), alive = 1f - broken;
            float shudder = Mathf.Sin(pose.Time * 31f) * (0.4f + pose.Choked * 1.6f + pose.Scream * 2.6f) * alive;
            float gait = pose.StrideAmount * alive, twitch = Twitch(pose.Time, 0f) * alive;
            float up = Smooth(Mathf.Clamp01(pose.Hammer)), down = Mathf.Clamp01(pose.Hammer - 1f), lift = up - down;

            Throat.Hidden = Tongue.Hidden = pose.ThroatOut || pose.Broken >= 1f;
            Sprite.Root.Hidden = coals.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.Time, Fury = Mathf.Clamp01(Mathf.Max(pose.Anger, pose.Scream) * 0.7f + (pose.CageCracked ? 0.65f : 0f) + pose.Flinch) });

            float rattle = pose.CageCracked && !pose.Empty ? Mathf.Sin(pose.Time * 27f) * 0.022f : 0f;
            cageBars.Position = new Vector3(0f, 0f, (pose.CageCracked ? 0.14f : 0f) + rattle);
            cageBars.Euler = new Vector3(pose.CageCracked ? -4f + rattle * 90f : 0f, 0f, 0f);

            Root.Position = new Vector3(0f, -BuriedDepth * (1f - rise), 0f);
            float crouch = haul * 0.5f + broken * 1.38f + down * 0.64f - pose.Scream * 0.14f;
            Hips.Position = Hips.RestPosition + new Vector3(0f, -crouch + Mathf.Abs(Mathf.Cos(pose.Stride)) * 0.10f * gait, 0f);
            Hips.Euler = new Vector3(broken * 10f, Mathf.Sin(pose.Stride) * 7f * gait, Mathf.Sin(pose.Stride) * 4f * gait + broken * 9f);

            float breath = Mathf.Sin(pose.Time * 0.9f) * 1.6f * alive;
            Chest.Euler = new Vector3(9f + breath + haul * 22f - 13f * lift + 14f * down + broken * 18f + pose.Choked * 12f - pose.Scream * 15f - pose.Flinch * 11f,
                -Mathf.Sin(pose.Stride) * 8f * gait - 14f * lift,
                shudder * 0.35f - Mathf.Sin(pose.Stride) * 3f * gait + broken * 8f);
            Head.Euler = new Vector3(-5f - breath - haul * 24f - 14f * down + broken * 24f - pose.Scream * 14f,
                pose.Look * alive + twitch * 8f + broken * 12f,
                shudder * 0.5f + twitch * 22f + broken * 26f + pose.Flinch * 16f);

            // === WEEPING SAINT MASK SPLIT ANIMATION ===
            // Searching (Anger=0, Scream=0): completely closed & eerily serene (0 deg split, 0 deg jaw — ZERO interior poke-through!).
            // Hunting (Anger=1): doors swing partway open (34 deg) & jaw drops (26 deg) so threat is obvious from hunter distance.
            // Screaming (Scream=1): doors fling WIDE open (64 deg) & slide slightly apart + jaw unhinges (50 deg), exposing all 5 eyes, fangs, flesh & furnace throat!
            float threat = Mathf.Clamp01(pose.Anger * 0.58f + pose.Scream * 0.96f + lift * 0.55f + haul * 0.45f + pose.Flinch * 0.5f);
            float openAmt = Smooth(threat);
            float split = Mathf.Lerp(0f, 64f, openAmt) + (pose.Anger > 0.1f ? Twitch(pose.Time, 2f) * 7f * alive : 0f) + broken * 30f;
            float spread = openAmt * 0.085f + broken * 0.04f;
            maskLeft.Position = maskLeft.RestPosition + new Vector3(-spread, 0f, 0f);
            maskRight.Position = maskRight.RestPosition + new Vector3(spread, 0f, 0f);
            maskLeft.Euler = new Vector3(0f, -split, -split * 0.08f);
            maskRight.Euler = new Vector3(0f, split, split * 0.08f);
            float gape = Mathf.Lerp(0f, 50f, Smooth(Mathf.Clamp01(threat * 1.05f + pose.Choked * 0.22f))) + broken * 34f;
            Jaw.Euler = new Vector3(gape, 0f, broken * 14f + shudder * 0.4f);
            Jaw.Position = Jaw.RestPosition + new Vector3(0f, -gape * 0.0048f, 0f);

            for (int i = 0; i < tentacles.Length; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                float speed = 1.4f + pose.Anger * 1.8f + pose.Scream * 2.2f;
                float sway = Mathf.Sin(pose.Time * speed + i * 1.7f) * (10f + pose.Anger * 10f) * alive;
                float curl = Mathf.Cos(pose.Time * (speed * 0.78f) + i * 2.3f) * (8f + pose.Scream * 10f) * alive;
                tentacles[i].Euler = new Vector3(curl + broken * 18f, sway * 0.6f, s * (4f + sway * 0.5f));
            }

            float hip = Mathf.Max(0.8f, Hips.Position.y - 0.10f - AnkleHeight);
            float bend = Mathf.Acos(Mathf.Clamp01(hip / (2f * LegLength))) * Mathf.Rad2Deg;
            for (int i = 0; i < 2; i++)
            {
                float phase = pose.Stride + i * Mathf.PI, swing = Mathf.Sin(phase) * 20f * gait, knee = Mathf.Max(0f, Mathf.Cos(phase)) * 26f * gait;
                Thighs[i].Euler = new Vector3(-swing - bend - knee * 0.5f - broken * 14f, 0f, (i == 0 ? 1f : -1f) * (3f + broken * 9f));
                Shins[i].Euler = new Vector3(bend * 2f + knee, 0f, 0f);
                Feet[i].Euler = new Vector3(swing - bend - knee * 0.5f, 0f, (i == 0 ? -1f : 1f) * 3f);
            }

            float swingArm = Mathf.Sin(pose.Stride) * 12f * gait;
            // Right arm with cracked cathedral siege bell: clears y=0 cleanly at rest, slams right onto Story.HammerReach (4.7m, 15deg) on Hammer=2!
            HammerArm.Euler = new Vector3(swingArm - 20f - 106f * lift - 30f * down - haul * 62f - pose.Scream * 6f + broken * 6f, 0f, 12f + 9f * lift - 30f * down + pose.Scream * 26f);
            HammerFore.Euler = new Vector3(-22f - 40f * lift - 2f * down - haul * 14f, 0f, -4f);
            HammerHead.Position = HammerHead.RestPosition + new Vector3(0f, -0.14f * down, 0f);
            HammerHead.Euler = new Vector3(Mathf.Sin(pose.Time * 1.5f) * 3f * alive - 14f * lift + 18f * down, 0f, Mathf.Cos(pose.Time * 1.1f) * 2.5f * alive);

            ClawArm.Euler = new Vector3(-swingArm - 26f - haul * 78f - 18f * lift - pose.Scream * 12f + broken * 8f, 0f, -13f - pose.Scream * 30f);
            ClawFore.Euler = new Vector3(-24f - haul * 20f - 16f * lift, 0f, 5f);
            censer.Euler = new Vector3(20f + Mathf.Sin(pose.Time * 2.2f) * (9f + gait * 12f) * alive, 0f, -14f + Mathf.Cos(pose.Time * 1.7f) * 10f * alive);
            Palm.Euler = new Vector3(8f, 28f, Mathf.Sin(pose.Time * 0.7f) * 5f * alive);
            for (int f = 0; f < 5; f++)
            {
                float drum = Mathf.Sin(pose.Time * 2.3f - f * 0.75f) * 9f * alive, open = pose.Scream * 26f + lift * 14f + haul * 20f;
                Talons[f].Euler = f == 4
                    ? new Vector3(-34f - open * 0.5f, 60f, 20f + drum * 0.5f)
                    : new Vector3((1.5f - f) * (5f + open * 0.35f), 0f, 4f + drum - open + broken * 22f);
            }
        }
    }
}
