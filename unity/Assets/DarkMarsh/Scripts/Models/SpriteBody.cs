using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The fire sprite locked inside every machine or freed into the marsh: a thin burning figure with black eyes and a mouth,
    /// about 1 unit tall. Freed sprites also carry sculpted variants for Rising's half-flame tired human face and sculpted arms,
    /// Blank's still faceless figure in deep folds of frozen violet fire, and Spiteful's thin charred ember-breaking final hand.
    /// </summary>
    public sealed class SpriteBody
    {
        public readonly Part Root, Chest, Head, Jaw;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Flames = new Part[3];
        /// <summary>Optional parts built only for freed sprites (null inside caged machines).</summary>
        public readonly Part CoreChest, Tail, Ribs, SkullFace, CalmFace, BlankFace, StillPillar, FinalHand, RisingVeil, RisingTorso, SpiteAura, BlankCrown, BlankTorso;
        public readonly Part[] RisingArms = new Part[2], RisingForearms = new Part[2], BlankArms = new Part[2];
        readonly Vector3 home;
        readonly float size;

        static float SmoothRange(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
        }

        static float Bump(float x, float y, float cx, float cy, float sx, float sy)
        {
            float dx = (x - cx) / sx, dy = (y - cy) / sy;
            return Mathf.Exp(-(dx * dx + dy * dy) * 0.5f);
        }

        public struct Pose
        {
            public float Time;
            /// <summary>0 for tired pacing, 1 for throwing itself at the bars.</summary>
            public float Fury;
            /// <summary>1 when it is out and flying.</summary>
            public float Free;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        public SpriteBody(Rig rig, Part parent, Vector3 position, float size, bool freed = false)
        {
            home = position;
            this.size = size;
            Part Add(string name, Part to, Vector3 at) => rig.Add(name, to, at * (to == parent ? 1f : size));
            Root = Add("Fire sprite", parent, position);
            Chest = Add("Sprite chest", Root, new Vector3(0f, 0.12f, 0f));
            Head = Add("Sprite head", Chest, new Vector3(0f, 0.24f, 0.015f));
            Jaw = Add("Sprite jaw", Head, new Vector3(0f, 0.055f, 0.01f));
            Shape S(Part part, Slot slot) => part[slot].Place(Vector3.zero, Vector3.zero, size);

            // Lower body: flickering tongues of fire (on its own Tail part when freed so Blank can swap to frozen fire folds).
            Part tailHost = freed ? (Tail = Add("Sprite tail", Root, Vector3.zero)) : Root;
            S(tailHost, Slot.Sprite).Sweep(Curve.Through(12, new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0.04f, 0.01f), new Vector3(0.02f, -0.14f, -0.02f), new Vector3(-0.04f, -0.32f, 0.03f), new Vector3(0.05f, -0.52f, -0.02f)),
                Curve.Radii(12, V(0.068f, 0.054f), V(0.086f, 0.066f), V(0.10f, 0.082f), V(0.058f, 0.056f), V(0.005f, 0.005f)), Vector3.right, 12, 3f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, wide = 0.062f + (i % 3) * 0.024f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Slot tongueSlot = freed && i % 2 == 1 ? Slot.Furnace : Slot.Sprite;
                S(tailHost, tongueSlot).Tube(Curve.Through(8, out_ * 0.055f, out_ * (wide + 0.07f) + Vector3.down * 0.16f, out_ * wide + Vector3.down * (0.32f + i % 4 * 0.055f)), Curve.Taper(8, 0.036f, 0.004f), 7);
            }

            // Default torso & inner ribs (isolated onto CoreChest when freed so Rising & Blank can wear sculpted human forms cleanly).
            Part chestHost = freed ? (CoreChest = Add("Sprite core chest", Chest, Vector3.zero)) : Chest;
            S(chestHost, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.1f, 0.015f), new Vector3(0f, 0.19f, 0f), new Vector3(0f, 0.28f, 0.006f)), Curve.Radii(9, V(0.068f, 0.052f), V(0.112f, 0.076f), V(0.122f, 0.062f), V(0.034f, 0.034f)), Vector3.right, 14, 3f);
            for (int s = -1; s <= 1; s += 2)
                S(chestHost, Slot.Sprite).Blob(new Vector3(s * 0.105f, 0.205f, 0f), new Vector3(0.048f, 0.044f, 0.044f), 0.12f, s + 3, 7, 10);
            Part ribHost = freed ? (Ribs = Add("Sprite ribs", Chest, Vector3.zero)) : Chest;
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                    S(ribHost, Slot.Furnace).Tube(Curve.Through(6, new Vector3(s * 0.014f, 0.17f - k * 0.034f, 0.078f), new Vector3(s * 0.068f, 0.162f - k * 0.036f, 0.066f), new Vector3(s * 0.108f, 0.176f - k * 0.036f, 0.012f)), Curve.Taper(6, 0.008f, 0.005f), 5);

            // Head: gaunt agonized burning skull with pitch-black hollowed eye sockets and a screaming mouth.
            Part faceHost = freed ? (SkullFace = Add("Sprite skull face", Head, Vector3.zero)) : Head;
            S(faceHost, Slot.Sprite).Sweep(Curve.Through(10, new Vector3(0f, 0.045f, 0.014f), new Vector3(0f, 0.105f, 0.01f), new Vector3(0f, 0.175f, 0f), new Vector3(0f, 0.235f, -0.015f)), Curve.Radii(10, V(0.048f, 0.056f), V(0.080f, 0.082f), V(0.082f, 0.088f), V(0.022f, 0.022f)), Vector3.right, 16, 3f);
            for (int s = -1; s <= 1; s += 2)
            {
                S(faceHost, Slot.Pupil).Place(new Vector3(s * 0.036f, 0.130f, 0.076f) * size, new Vector3(0f, s * 14f, -s * 14f))
                    .Blob(Vector3.zero, new Vector3(0.024f, 0.028f, 0.016f) * size, 0.08f, 5 + (int)s, 7, 10);
                faceHost[Slot.Pupil].ResetPlace();
            }
            S(faceHost, Slot.Pupil).Blob(new Vector3(0f, 0.088f, 0.080f), new Vector3(0.009f, 0.018f, 0.011f), 0f, 0, 5, 7);
            S(faceHost, Slot.Pupil).Blob(new Vector3(0f, 0.032f, 0.066f), new Vector3(0.042f, 0.060f, 0.022f), 0.10f, 2, 8, 12);
            S(Jaw, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(-0.054f, 0f, 0f), new Vector3(-0.045f, -0.062f, 0.046f), new Vector3(0f, -0.088f, 0.074f), new Vector3(0.045f, -0.062f, 0.046f), new Vector3(0.054f, 0f, 0f)), Curve.Radii(9, V(0.014f, 0.014f), V(0.018f, 0.014f), V(0.014f, 0.014f)), Vector3.up, 8, 3f);
            if (freed)
                S(Jaw, Slot.Furnace).Sweep(Curve.Through(9, new Vector3(-0.058f, -0.012f, 0.008f), new Vector3(-0.048f, -0.072f, 0.052f), new Vector3(0f, -0.102f, 0.082f), new Vector3(0.048f, -0.072f, 0.052f), new Vector3(0.058f, -0.012f, 0.008f)), Curve.Radii(9, V(0.012f, 0.012f), V(0.018f, 0.014f), V(0.012f, 0.012f)), Vector3.up, 7, 3f);

            // Crown flames (for caged, bursting and Spiteful sprites).
            for (int f = 0; f < 3; f++)
            {
                Part flame = Flames[f] = Add("Sprite flame " + (f + 1), Head, new Vector3(0f, 0.16f, -0.01f));
                for (int i = 0; i < 6; i++)
                {
                    float a = (i * 3 + f) * 0.349f, reach = 0.062f, high = 0.21f + (i * 5 + f * 3) % 7 * 0.028f;
                    var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) - 0.22f);
                    Slot crownSlot = freed && (i + f) % 2 == 0 ? Slot.Furnace : Slot.Sprite;
                    S(flame, crownSlot).Tube(Curve.Through(9, out_ * reach, out_ * (reach + 0.042f) + Vector3.up * high * 0.4f, out_ * 0.06f + Vector3.up * high * 0.72f, out_ * 0.088f + Vector3.up * high), Curve.Taper(9, 0.032f, 0.003f), 7);
                }
            }

            // Default gaunt limbs (for caged, bursting and Spiteful sprites).
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Arms[i] = Add("Sprite arm", Chest, new Vector3(s * 0.112f, 0.20f, 0f));
                Forearms[i] = Add("Sprite forearm", Arms[i], new Vector3(s * 0.014f, -0.205f, 0f));
                S(Arms[i], Slot.Sprite).Sweep(Curve.Through(8, new Vector3(-s * 0.018f, 0.018f, 0f), new Vector3(s * 0.008f, -0.095f, 0f), new Vector3(s * 0.014f, -0.215f, 0f)), Curve.Radii(8, V(0.036f, 0.034f), V(0.027f, 0.026f), V(0.024f, 0.023f)), Vector3.forward, 10, 3f);
                S(Forearms[i], Slot.Sprite).Sweep(Curve.Through(8, new Vector3(0f, 0.018f, 0f), new Vector3(0f, -0.095f, 0f), new Vector3(0f, -0.22f, 0f)), Curve.Radii(8, V(0.025f, 0.024f), V(0.026f, 0.023f), V(0.021f, 0.015f)), Vector3.forward, 10, 3f);
                for (int f = 0; f < 5; f++)
                {
                    float z = (f - 2f) * 0.013f;
                    S(Forearms[i], freed ? Slot.Furnace : Slot.Sprite).Tube(Curve.Through(6, new Vector3(0f, -0.21f, z), new Vector3(s * 0.005f, -0.27f, z * 2.1f), new Vector3(-s * 0.026f, -0.32f, z * 2.4f)), Curve.Taper(6, 0.0095f, 0.0025f), 6);
                }
            }

            if (!freed) return;

            // =========================================================================
            // 1. RISING: Tired, kind, particular human face HALF MADE OF FLAME + real sculpted human torso, arms & hands
            // =========================================================================
            CalmFace = Add("Sprite calm face", Head, new Vector3(0f, -0.015f, 0.006f));
            CalmFace.Hidden = true;
            BuildRisingCalmFace(CalmFace, size);

            RisingTorso = Add("Sprite rising torso", Chest, Vector3.zero);
            RisingTorso.Hidden = true;
            BuildRisingTorso(RisingTorso, size);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                RisingArms[i] = Add("Sprite rising arm " + i, Chest, new Vector3(s * 0.116f, 0.202f, 0f));
                RisingForearms[i] = Add("Sprite rising forearm " + i, RisingArms[i], new Vector3(s * 0.008f, -0.210f, 0f));
                RisingArms[i].Hidden = true;
                RisingForearms[i].Hidden = true;
                BuildRisingArm(RisingArms[i], RisingForearms[i], s, size);
            }

            // Delicate silky pale-gold fire wisps trailing gracefully from the flame-side shoulder and lower robe.
            RisingVeil = Add("Sprite rising veil", Chest, Vector3.zero);
            RisingVeil.Hidden = true;
            for (int s = -1; s <= 1; s += 2)
                for (int r = 0; r < 3; r++)
                {
                    float lift = 0.20f - r * 0.085f, outX = 0.095f + r * 0.036f;
                    S(RisingVeil, Slot.Furnace).Tube(Curve.Through(11,
                        new Vector3(s * 0.068f, lift, -0.035f),
                        new Vector3(s * (outX + 0.035f), lift - 0.15f, -0.085f),
                        new Vector3(s * (outX + 0.075f), lift - 0.36f, -0.115f),
                        new Vector3(s * (outX + 0.032f), lift - 0.62f, -0.145f)),
                        Curve.Taper(11, 0.011f - r * 0.002f, 0.0014f), 7);
                }

            // =========================================================================
            // 2. SPITEFUL: Predatory asymmetric dorsal spine tongues + thin charred ember-breaking FinalHand
            // =========================================================================
            SpiteAura = Add("Sprite spite aura", Chest, Vector3.zero);
            SpiteAura.Hidden = true;
            for (int i = 0; i < 11; i++)
            {
                float y = -0.06f + i * 0.034f;
                float asym = Mathf.Sin(i * 2.17f) * 0.085f;
                float reach = 0.18f + ((i * 5) % 4) * 0.075f;
                S(SpiteAura, Slot.Furnace).Tube(Curve.Through(8,
                    new Vector3(asym * 0.35f, y, -0.045f),
                    new Vector3(asym * 1.1f, y + 0.05f + (i % 3) * 0.02f, -0.14f - reach * 0.45f),
                    new Vector3(asym * 0.6f, y + 0.14f + (i % 2) * 0.05f, -0.24f - reach)),
                    Curve.Taper(8, 0.032f, 0.003f), 6);
            }
            for (int i = 0; i < 6; i++)
            {
                float s = i % 2 == 0 ? 1f : -1f;
                float y = 0.01f + i * 0.048f;
                float sweep = 0.12f + (i % 3) * 0.05f;
                S(SpiteAura, Slot.Furnace).Tube(Curve.Through(7,
                    new Vector3(s * 0.075f, y, 0.01f),
                    new Vector3(s * (0.12f + sweep * 0.45f), y + 0.06f, -0.10f),
                    new Vector3(s * (0.09f + sweep * 0.65f), y + 0.18f, -0.24f - (i % 3) * 0.05f)),
                    Curve.Taper(7, 0.026f, 0.0025f), 6);
            }

            FinalHand = Add("Sprite final hand", Root, new Vector3(0f, 0.06f, 0f));
            FinalHand.Hidden = true;
            BuildCharredFinalHand(FinalHand, size);

            // =========================================================================
            // 3. BLANK: Still, faceless human outline in darker violet with deep sculpted folds of frozen fire
            // =========================================================================
            BlankFace = Add("Sprite blank face", Head, new Vector3(0f, 0.105f, 0.004f));
            BlankFace.Hidden = true;
            BuildBlankFace(BlankFace, size);

            BlankCrown = Add("Sprite blank crown", Head, new Vector3(0f, 0.165f, -0.012f));
            BlankCrown.Hidden = true;
            BuildBlankCrown(BlankCrown, size);

            BlankTorso = Add("Sprite blank torso", Chest, Vector3.zero);
            BlankTorso.Hidden = true;
            BuildBlankTorso(BlankTorso, size);

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                BlankArms[i] = Add("Sprite blank arm " + i, Chest, new Vector3(s * 0.118f, 0.194f, 0f));
                BlankArms[i].Hidden = true;
                BuildBlankArm(BlankArms[i], s, size);
            }

            StillPillar = Add("Sprite still pillar", Root, Vector3.zero);
            StillPillar.Hidden = true;
            BuildBlankStillPillar(StillPillar, size);
        }

        // ---- Sculpted Rising Face, Torso & Human Arms ----

        static void BuildRisingCalmFace(Part part, float size)
        {
            // High-resolution tired, kind, particular human face: both quiet eyes, brows, nose & compassionate lips 100% intact,
            // while the outer left temple, cheek edge, hairline & crown seamlessly dissolve into rising pale-gold flame!
            part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size * 1.18f).Surface(58, 48, true, (u, v) =>
            {
                if (v <= 0f || v >= 1f) u = 0.5f;
                Vector3 d = Face.Direction(u, v);
                Vector3 p = Face.Point(d, 0.46f);
                float wide = Mathf.Abs(p.x), front = SmoothRange(0.05f, 0.52f, d.z);
                float y = p.y;

                // Subtle human asymmetry so this reads as one particular tired soul, never a symmetric dummy.
                float asymBrow = p.x > 0f ? 0.0022f : -0.0014f;
                float asymSmile = p.x > 0f ? 0.0036f : 0.0016f;

                // Gentle inner-lifted weary brow arch drooping softly toward the temples.
                float browY = 0.1365f + asymBrow + 0.0058f * Bump(wide, 0f, 0.015f, 0f, 0.011f, 1f) - 0.0048f * SmoothRange(0.025f, 0.055f, wide);
                float browRidge = Bump(wide, y, 0.028f, browY, 0.019f, 0.0062f);

                // Deep restful orbital sockets + heavy tired closed eyelids + crisp lash parting shadow + weary tear-troughs.
                float socket = Bump(wide, y, Face.EyeSpread, 0.114f, 0.0170f, 0.0120f);
                float upperLid = Bump(wide, y, Face.EyeSpread, 0.1155f, 0.0122f, 0.0054f);
                float lidFold = Bump(wide, y, Face.EyeSpread, 0.1235f, 0.0128f, 0.0022f);
                float dxEye = (wide - Face.EyeSpread) / 0.0145f;
                float lashY = 0.1072f - 0.0024f * SmoothRange(0.15f, 1.1f, dxEye) + 0.0018f * dxEye * dxEye;
                float lashCrease = Mathf.Exp(-Mathf.Pow((y - lashY) / 0.0015f, 2f)) * SmoothRange(1.22f, 0.45f, Mathf.Abs(dxEye));
                float lowerLid = Bump(wide, y, Face.EyeSpread, 0.1020f, 0.0112f, 0.0034f);
                float tearTrough = Bump(wide, y, Face.EyeSpread - 0.002f, 0.0945f, 0.0160f, 0.0044f);

                // Particular slender slightly-aquiline nose bridge, sculpted tip, alar wings, dark under-nose shadow & philtrum.
                float noseBridge = Bump(p.x, y, 0f, 0.100f, 0.0064f, 0.022f) + 0.65f * Bump(p.x, y, 0f, 0.076f, 0.0080f, 0.0072f);
                float nostrilWing = Bump(wide, y, 0.0122f, 0.072f, 0.0046f, 0.0046f);
                float underNose = Bump(p.x, y, 0f, 0.0640f, 0.0145f, 0.0036f);
                float philtrum = Bump(p.x, y, 0f, 0.0565f, 0.0032f, 0.0055f);

                // Compassionate, tired lips with gentle forgiving half-smile and quiet shadow between lips.
                float lipX = wide / 0.0235f;
                float mouthLineY = 0.0445f + (0.0042f + asymSmile * 0.5f) * SmoothRange(0.25f, 1.0f, lipX);
                float upperLip = Bump(p.x, y, 0f, mouthLineY + 0.0046f, 0.0165f, 0.0036f) * (1f - 0.25f * Bump(p.x, y, 0f, mouthLineY + 0.0068f, 0.0036f, 0.0028f));
                float lowerLip = Bump(p.x, y, 0f, mouthLineY - 0.0050f, 0.0150f, 0.0044f);
                float lipPart = Mathf.Exp(-Mathf.Pow((y - mouthLineY) / 0.0015f, 2f)) * SmoothRange(1.08f, 0.45f, lipX);
                float cornerDimple = Bump(wide, y, 0.024f, mouthLineY + 0.0018f, 0.0042f, 0.0044f);
                float nasolabial = Bump(wide, y, 0.028f + (0.072f - y) * 0.22f, 0.060f, 0.0065f, 0.015f) * SmoothRange(0.040f, 0.075f, y);
                float cheekBone = Bump(wide, y, 0.044f, 0.088f, 0.016f, 0.010f);
                float cheekHollow = Bump(wide, y, 0.041f, 0.056f, 0.013f, 0.014f);
                float chinHollow = Bump(p.x, y, 0f, 0.0285f, 0.015f, 0.0045f);
                float chin = Bump(p.x, y, 0f, 0.0140f, 0.0145f, 0.010f);

                // Keep BOTH eyes, brows, nose & mouth 100% clear; dissolve ONLY the outer left temple, cheek edge & crown into flame!
                float flameSide = SmoothRange(0.036f, 0.078f, -p.x + (y - 0.168f) * 0.56f) * SmoothRange(0.065f, 0.145f, y);
                float crownZone = SmoothRange(0.172f, 0.228f, y);
                float flameZone = Mathf.Clamp01(Mathf.Max(flameSide, crownZone));

                p.z += front * (1f - flameZone * 0.55f) * (
                    0.0115f * browRidge - 0.0180f * socket + 0.0138f * upperLid - 0.0054f * lidFold
                    - 0.0085f * lashCrease + 0.0060f * lowerLid - 0.0054f * tearTrough
                    + 0.0148f * noseBridge + 0.0056f * nostrilWing - 0.0088f * underNose - 0.0042f * philtrum
                    + 0.0086f * upperLip + 0.0098f * lowerLip - 0.0086f * lipPart - 0.0050f * cornerDimple
                    + 0.0030f * nasolabial + 0.0074f * cheekBone - 0.0055f * cheekHollow - 0.0060f * chinHollow + 0.0076f * chin);

                // Subtle receding ripple on the outer flame-edge & crown (sweeps backward & upward smoothly — never blobs over the eyes!).
                if (flameZone > 0.001f)
                {
                    float ang = Mathf.Atan2(p.x, p.z);
                    float wave = Mathf.Sin(ang * 8f + y * 30f) * 0.5f + 0.5f;
                    p.y += flameZone * (0.018f + 0.020f * wave);
                    p.z -= flameZone * (0.012f + 0.008f * (1f - wave));
                    p.x -= flameSide * 0.008f;
                }
                return p;
            }, new Vector3(0f, 0.118f, 0f), null, 2f, 2f);
            part[Slot.Sprite].ResetPlace();

            // Delicate silky living pale-gold flame ribbons peeling organically off the left temple, left cheek edge, hairline & crown!
            Shape flame = part[Slot.Furnace].Place(Vector3.zero, Vector3.zero, size * 1.18f);
            Vector3[] origins =
            {
                new Vector3(-0.056f, 0.148f, 0.036f),
                new Vector3(-0.062f, 0.112f, 0.026f),
                new Vector3(-0.052f, 0.076f, 0.018f),
                new Vector3(-0.048f, 0.174f, 0.042f),
                new Vector3(-0.028f, 0.194f, 0.044f),
                new Vector3(-0.006f, 0.208f, 0.036f),
                new Vector3( 0.020f, 0.210f, 0.022f),
                new Vector3( 0.048f, 0.190f, 0.004f),
                new Vector3(-0.068f, 0.136f, -0.002f),
                new Vector3(-0.060f, 0.168f, -0.024f),
                new Vector3(-0.036f, 0.202f, -0.030f),
                new Vector3(-0.008f, 0.216f, -0.032f),
                new Vector3( 0.024f, 0.206f, -0.036f),
                new Vector3( 0.054f, 0.168f, -0.026f),
                new Vector3(-0.064f, 0.095f, -0.022f),
                new Vector3(-0.044f, 0.188f, 0.014f),
                new Vector3( 0.004f, 0.220f, 0.002f),
                new Vector3(-0.058f, 0.128f, 0.018f),
                new Vector3(-0.032f, 0.198f, 0.022f),
                new Vector3( 0.038f, 0.192f, -0.014f),
            };
            for (int i = 0; i < origins.Length; i++)
            {
                Vector3 o = origins[i];
                float tall = 0.088f + (i % 5) * 0.032f + (o.x < -0.01f ? 0.046f : 0f);
                float curl = (i % 2 == 0 ? 1f : -1f) * 0.018f;
                float driftX = o.x * 0.36f - 0.018f;
                Vector3 p1 = o + new Vector3(driftX * 0.34f + curl * 0.5f, tall * 0.34f, -0.016f);
                Vector3 p2 = o + new Vector3(driftX * 0.70f - curl * 0.5f, tall * 0.70f, -0.038f);
                Vector3 p3 = o + new Vector3(driftX + curl * 0.3f, tall, -0.054f);
                float baseR = 0.0125f + (i % 3) * 0.0032f;
                flame.Tube(Curve.Through(12, o, p1, p2, p3), Curve.Taper(12, baseR, 0.0012f), 8);
            }
            part[Slot.Furnace].ResetPlace();
        }

        static void BuildRisingTorso(Part part, float size)
        {
            Shape body = part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size);
            // Graceful sculpted human torso: slender waist, ribcage, sculpted collarbones, rounded shoulder sockets & slender neck!
            body.Surface(34, 24, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(-0.03f, 0.305f, v);
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float rx, rz;
                if (y < 0.165f)
                {
                    float t = (y + 0.03f) / 0.195f;
                    rx = Mathf.Lerp(0.068f, 0.122f, SmoothRange(0f, 1f, t));
                    rz = Mathf.Lerp(0.050f, 0.072f, SmoothRange(0f, 1f, t));
                }
                else if (y < 0.238f)
                {
                    float t = (y - 0.165f) / 0.073f;
                    rx = Mathf.Lerp(0.126f, 0.052f, SmoothRange(0.20f, 1f, t));
                    rz = Mathf.Lerp(0.072f, 0.050f, t);
                }
                else
                {
                    float t = (y - 0.238f) / 0.067f;
                    rx = Mathf.Lerp(0.052f, 0.045f, t);
                    rz = Mathf.Lerp(0.050f, 0.047f, t);
                }
                float front = SmoothRange(0.1f, 0.8f, sa);
                float collar = Bump(Mathf.Abs(ca * rx), y, 0.052f, 0.214f, 0.036f, 0.0080f);
                float throatDip = Bump(ca * rx, y, 0f, 0.216f, 0.015f, 0.011f);
                float sternum = Bump(ca * rx, y, 0f, 0.155f, 0.012f, 0.044f);
                float chestPlane = Bump(Mathf.Abs(ca * rx), y, 0.055f, 0.150f, 0.038f, 0.032f);
                float zOff = front * (0.0072f * collar - 0.0075f * throatDip - 0.0038f * sternum + 0.0085f * chestPlane);
                return new Vector3(ca * rx, y, sa * rz + zOff);
            }, new Vector3(0f, 0.14f, 0f), null, 2f, 2f);
            // Smooth rounded deltoid-socket transition globes on both shoulders so raised arms NEVER leave an armpit seam!
            for (int s = -1; s <= 1; s += 2)
                body.Blob(new Vector3(s * 0.114f, 0.200f, 0f), new Vector3(0.044f, 0.042f, 0.042f), 0f, 0, 10, 14);
            part[Slot.Sprite].ResetPlace();

            // Delicate living flame ribbons rising smoothly along the left collar and torso edge.
            Shape wisps = part[Slot.Furnace].Place(Vector3.zero, Vector3.zero, size);
            for (int i = 0; i < 6; i++)
            {
                float x0 = -0.102f + i * 0.020f;
                float y0 = 0.02f + (i % 3) * 0.045f;
                wisps.Tube(Curve.Through(10,
                    new Vector3(x0, y0, 0.042f - i * 0.005f),
                    new Vector3(x0 - 0.024f, y0 + 0.095f, 0.032f),
                    new Vector3(x0 - 0.016f, y0 + 0.185f, 0.010f)),
                    Curve.Taper(10, 0.0085f, 0.0012f), 6);
            }
            part[Slot.Furnace].ResetPlace();
        }

        static void BuildRisingArm(Part upper, Part forearm, float s, float size)
        {
            // Seamless human upper arm: deltoid sphere tucked smoothly inside shoulder + continuous rounded elbow dome!
            Shape uShape = upper[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size);
            uShape.Blob(new Vector3(-s * 0.006f, 0.002f, 0f), new Vector3(0.042f, 0.041f, 0.040f), 0f, 0, 12, 16);
            uShape.Sweep(
                Curve.Through(12,
                    new Vector3(-s * 0.006f, 0.004f, 0f),
                    new Vector3(s * 0.003f, -0.045f, 0.003f),
                    new Vector3(s * 0.006f, -0.108f, 0.005f),
                    new Vector3(s * 0.008f, -0.172f, 0.002f),
                    new Vector3(s * 0.008f, -0.214f, 0f)),
                Curve.Radii(12,
                    V(0.041f, 0.040f),
                    V(0.037f, 0.036f),
                    V(0.033f, 0.032f),
                    V(0.028f, 0.027f),
                    V(0.026f, 0.026f)),
                Vector3.forward, 14, 2f);
            uShape.Blob(new Vector3(s * 0.008f, -0.210f, 0f), new Vector3(0.027f, 0.027f, 0.027f), 0f, 0, 10, 14);
            upper[Slot.Furnace].Place(Vector3.zero, Vector3.zero, size).Tube(
                Curve.Through(9,
                    new Vector3(s * 0.020f, -0.03f, -0.024f),
                    new Vector3(s * 0.038f, -0.10f, -0.044f),
                    new Vector3(s * 0.046f, -0.19f, -0.062f)),
                Curve.Taper(9, 0.0080f, 0.0012f), 6);
            upper[Slot.Sprite].ResetPlace();
            upper[Slot.Furnace].ResetPlace();

            // Seamless human forearm: starts +0.014 inside elbow dome so any bend stays crease-free, tapering smoothly into a cupped palm!
            Shape fShape = forearm[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size);
            fShape.Blob(Vector3.zero, new Vector3(0.027f, 0.027f, 0.026f), 0f, 0, 10, 14);
            fShape.Sweep(
                Curve.Through(14,
                    new Vector3(0f, 0.014f, 0f),
                    new Vector3(s * 0.002f, -0.044f, 0.004f),
                    new Vector3(0f, -0.125f, 0.003f),
                    new Vector3(0f, -0.198f, 0.003f),
                    new Vector3(-s * 0.002f, -0.228f, 0.006f),
                    new Vector3(-s * 0.003f, -0.258f, 0.011f),
                    new Vector3(-s * 0.002f, -0.278f, 0.015f)),
                Curve.Radii(14,
                    V(0.026f, 0.025f),
                    V(0.029f, 0.026f),
                    V(0.021f, 0.018f),
                    V(0.0165f, 0.0125f),
                    V(0.0235f, 0.0130f),
                    V(0.0285f, 0.0120f),
                    V(0.0245f, 0.0095f)),
                Vector3.forward, 14, 2f);
            // Soft anatomical thenar thumb-base pad integrated smoothly into inner palm.
            fShape.Blob(new Vector3(-s * 0.014f, -0.236f, 0.012f), new Vector3(0.013f, 0.021f, 0.011f), 0f, 0, 8, 12);

            // Four naturally proportioned, softly curved graceful human fingers rooted seamlessly inside the cupped palm!
            float[] fx = { -0.0185f, -0.0060f, 0.0060f, 0.0175f };
            float[] fl = { 0.064f, 0.073f, 0.068f, 0.052f };
            float[] curlIn = { 0.024f, 0.030f, 0.038f, 0.044f };
            float[] fanOut = { -0.004f, -0.001f, 0.003f, 0.008f };
            for (int f = 0; f < 4; f++)
            {
                float x0 = s * fx[f], xFan = s * fanOut[f], len = fl[f], c = curlIn[f];
                Vector3 p0 = new Vector3(x0, -0.268f, 0.013f);
                Vector3 p1 = new Vector3(x0 + xFan * 0.35f, -0.268f - len * 0.42f, 0.017f + c * 0.32f);
                Vector3 p2 = new Vector3(x0 + xFan * 0.72f, -0.268f - len * 0.76f, 0.019f + c * 0.78f);
                Vector3 p3 = new Vector3(x0 + xFan, -0.268f - len * 0.96f, 0.018f + c * 1.18f);
                float rBase = f == 3 ? 0.0056f : 0.0066f;
                fShape.Tube(Curve.Through(10, p0, p1, p2, p3), Curve.Taper(10, rBase, rBase * 0.52f), 8);
                fShape.Blob(p3, Vector3.one * (rBase * 0.52f), 0f, 0, 5, 7);
            }
            // Soft natural opposable human thumb curving tenderly alongside the cupped palm.
            Vector3 t0 = new Vector3(-s * 0.015f, -0.230f, 0.011f);
            Vector3 t1 = new Vector3(-s * 0.029f, -0.252f, 0.020f);
            Vector3 t2 = new Vector3(-s * 0.034f, -0.275f, 0.030f);
            Vector3 t3 = new Vector3(-s * 0.028f, -0.292f, 0.038f);
            fShape.Tube(Curve.Through(10, t0, t1, t2, t3), Curve.Taper(10, 0.0080f, 0.0048f), 8);
            fShape.Blob(t3, Vector3.one * 0.0046f, 0f, 0, 5, 7);

            forearm[Slot.Furnace].Place(Vector3.zero, Vector3.zero, size).Tube(
                Curve.Through(8,
                    new Vector3(s * 0.014f, -0.04f, -0.015f),
                    new Vector3(s * 0.026f, -0.12f, -0.034f),
                    new Vector3(s * 0.018f, -0.20f, -0.048f)),
                Curve.Taper(8, 0.0060f, 0.0010f), 6);
            forearm[Slot.Sprite].ResetPlace();
            forearm[Slot.Furnace].ResetPlace();
        }

        // ---- Spiteful's Thin, Charred, Internally Glowing, Ember-Breaking Final Hand ----

        static void BuildCharredFinalHand(Part part, float size)
        {
            Shape core = part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size);
            Shape ember = part[Slot.Furnace].Place(Vector3.zero, Vector3.zero, size);
            Shape charred = part[Slot.Shroud].Place(Vector3.zero, Vector3.zero, size);

            // 1. Thin, gaunt glowing inner core (molten incandescent bone-palm & tendons burning from inside).
            core.Sweep(
                Curve.Through(9, new Vector3(0f, -0.24f, -0.018f), new Vector3(0f, -0.09f, 0f), new Vector3(0f, 0.03f, 0.008f), new Vector3(0f, 0.112f, 0.012f)),
                Curve.Radii(9, V(0.006f, 0.005f), V(0.021f, 0.011f), V(0.053f, 0.012f), V(0.048f, 0.010f)),
                Vector3.right, 12, 2f);

            // 2. Jagged blackened charred outer shell plates wrapping wrist, palm AND metacarpal knuckle-bridges
            //    leaving irregular diagonal molten cracks glowing fiercely out from INSIDE the hand!
            for (int side = -1; side <= 1; side += 2)
            {
                for (int face = -1; face <= 1; face += 2)
                {
                    float zFace = face * 0.0165f;
                    charred.Surface(7, 8, false, (u, v) =>
                    {
                        // Irregular jagged central crack that weaves diagonally rather than a straight line!
                        float crackW = 0.006f + 0.007f * Mathf.Abs(Mathf.Sin(v * 11f + side * 1.4f));
                        float outerW = 0.066f * Mathf.Lerp(0.38f, 1.0f, SmoothRange(0f, 0.52f, v)) * (1f - 0.10f * SmoothRange(0.75f, 1f, v));
                        float x = side * Mathf.Lerp(crackW, outerW, u) + 0.006f * Mathf.Sin(v * 6f);
                        float y = Mathf.Lerp(-0.16f, 0.118f + 0.014f * Mathf.Sin(u * 9f + side), v);
                        float zCurve = zFace * (1f - 0.32f * u * u) + 0.004f * Mathf.Sin(v * 9f + u * 6f);
                        return new Vector3(x, y, zCurve + 0.008f * v);
                    }, new Vector3(0f, 0f, -face * 2f), null, 1f, 1f);
                }
                // Crumbling blackened charred wrist strips breaking off at the base.
                charred.Tube(Curve.Through(7,
                    new Vector3(side * 0.021f, -0.08f, side * 0.006f),
                    new Vector3(side * 0.017f, -0.17f, -0.008f),
                    new Vector3(side * 0.009f, -0.26f, -0.020f)),
                    Curve.Taper(7, 0.011f, 0.0028f), 6);
            }
            // Charred outer edges wrapping the palm sides so no bright white rim cuts straight across the knuckles.
            for (int side = -1; side <= 1; side += 2)
                charred.Tube(Curve.Through(7,
                    new Vector3(side * 0.025f, -0.11f, 0f),
                    new Vector3(side * 0.060f, 0.02f, 0.006f),
                    new Vector3(side * 0.056f, 0.11f, 0.012f)),
                    Curve.Taper(7, 0.011f, 0.0085f), 6);

            // Charred diagonal island bridges breaking up the central palm fissure into branching lava-like cracks!
            charred.Blob(new Vector3(0.002f, 0.048f, 0.017f), new Vector3(0.022f, 0.016f, 0.007f), 0.35f, 51, 5, 7);
            charred.Blob(new Vector3(-0.005f, -0.038f, 0.016f), new Vector3(0.019f, 0.014f, 0.007f), 0.35f, 57, 5, 7);
            charred.Blob(new Vector3(0.003f, 0.048f, -0.016f), new Vector3(0.022f, 0.016f, 0.007f), 0.35f, 61, 5, 7);

            // Molten crimson-orange glowing fracture veins along the cracked palm & tendons.
            for (int v = -1; v <= 1; v++)
                ember.Tube(Curve.Through(8,
                    new Vector3(v * 0.016f, -0.22f, -0.005f),
                    new Vector3(v * 0.020f + 0.005f, -0.03f, 0.014f),
                    new Vector3(v * 0.034f, 0.106f, 0.017f)),
                    Curve.Taper(8, 0.0062f, 0.0032f), 6);

            // 3. Five thin, gaunt, skeletal charred fingers glowing molten orange-red through cracked joints & crumbling charred tips!
            float[] fx = { -0.050f, -0.017f, 0.017f, 0.050f };
            float[] fl = { 0.200f, 0.244f, 0.226f, 0.172f };
            float[] fan = { -0.034f, -0.009f, 0.013f, 0.038f };
            for (int f = 0; f < 4; f++)
            {
                Vector3 k0 = new Vector3(fx[f], 0.106f, 0.010f);
                Vector3 k1 = new Vector3(fx[f] + fan[f] * 0.42f, 0.106f + fl[f] * 0.44f, 0.038f);
                Vector3 k2 = new Vector3(fx[f] + fan[f] * 0.78f, 0.106f + fl[f] * 0.78f, 0.092f);
                Vector3 tip = new Vector3(fx[f] + fan[f] * 0.72f, 0.106f + fl[f] * 0.66f, 0.142f);

                // Blazing thin inner core + molten ember knuckle glow (tapers sharply to ember points at tips — never fat white sticks!).
                core.Tube(Curve.Through(10, k0, k1, k2, tip), Curve.Taper(10, 0.0072f, 0.0018f), 7);
                ember.Blob(k0, new Vector3(0.0105f, 0.0095f, 0.0095f), 0.18f, f + 1, 6, 8);
                ember.Blob(k1, new Vector3(0.0090f, 0.0090f, 0.0090f), 0.18f, f + 5, 6, 8);
                ember.Blob(k2, new Vector3(0.0076f, 0.0076f, 0.0076f), 0.18f, f + 9, 5, 7);

                // Charred cracked outer finger husks across proximal, middle AND scorched crumbling distal tips!
                charred.Tube(new[] { Vector3.Lerp(k0, k1, 0.04f), Vector3.Lerp(k0, k1, 0.48f), Vector3.Lerp(k0, k1, 0.86f) },
                    new[] { 0.0120f, 0.0094f, 0.0106f }, 6, 0.22f, f + 11);
                charred.Tube(new[] { Vector3.Lerp(k1, k2, 0.14f), Vector3.Lerp(k1, k2, 0.54f), Vector3.Lerp(k1, k2, 0.88f) },
                    new[] { 0.0094f, 0.0076f, 0.0086f }, 6, 0.22f, f + 21);
                // Cracked charred distal finger shell leaving glowing molten tip cracks & burnt edge!
                charred.Tube(new[] { Vector3.Lerp(k2, tip, 0.12f), Vector3.Lerp(k2, tip, 0.56f), Vector3.Lerp(k2, tip, 0.88f) },
                    new[] { 0.0076f, 0.0062f, 0.0038f }, 5, 0.24f, f + 29);
            }

            // Thin gaunt grasping thumb with charred sleeve split at the glowing knuckle.
            Vector3 t0 = new Vector3(-0.054f, 0.006f, 0.014f);
            Vector3 t1 = new Vector3(-0.108f, 0.066f, 0.058f);
            Vector3 t2 = new Vector3(-0.102f, 0.132f, 0.110f);
            core.Tube(Curve.Through(9, t0, t1, t2), Curve.Taper(9, 0.0088f, 0.0032f), 7);
            ember.Blob(t1, new Vector3(0.0105f, 0.0105f, 0.0105f), 0.18f, 33, 6, 8);
            charred.Tube(new[] { Vector3.Lerp(t0, t1, 0.06f), Vector3.Lerp(t0, t1, 0.82f) }, new[] { 0.0132f, 0.0110f }, 6, 0.18f, 35);
            charred.Tube(new[] { Vector3.Lerp(t1, t2, 0.16f), Vector3.Lerp(t1, t2, 0.72f) }, new[] { 0.0100f, 0.0068f }, 6, 0.18f, 37);

            // 4. Breaking into embers: 46 small irregular glowing ember chips, molten flakes & charred ash fragments drifting upward!
            //    (Uses sculpted tiny rough Blobs — NEVER Shape.Blade with a unit vector!)
            var erng = new Rng(773);
            for (int e = 0; e < 46; e++)
            {
                bool fromWrist = e >= 34;
                Vector3 origin;
                float distFade;
                if (fromWrist)
                {
                    origin = new Vector3(erng.Signed() * 0.058f, erng.Range(-0.29f, -0.02f), erng.Signed() * 0.042f);
                    distFade = 0.85f;
                }
                else
                {
                    int f = e % 4;
                    float lift = erng.Range(0.015f, 0.26f);
                    distFade = Mathf.Lerp(1.15f, 0.45f, lift / 0.26f);
                    origin = new Vector3(
                        fx[f] + fan[f] * 0.82f + erng.Signed() * (0.024f + lift * 0.45f),
                        0.12f + fl[f] * 0.72f + lift,
                        0.085f + erng.Signed() * (0.052f + lift * 0.28f));
                }
                float rx = erng.Range(0.0028f, 0.0085f) * distFade;
                float ry = erng.Range(0.0042f, 0.0135f) * distFade;
                float rz = erng.Range(0.0022f, 0.0062f) * distFade;
                Shape target = e % 5 == 0 ? charred : e % 3 == 0 ? core : ember;
                target.Blob(origin, new Vector3(rx, ry, rz), 0.42f, 900 + e, 4, 6);
            }
            part[Slot.Sprite].ResetPlace();
            part[Slot.Furnace].ResetPlace();
            part[Slot.Shroud].ResetPlace();
        }

        // ---- Blank: Still, Faceless Human Outline in Darker Violet Folds of Frozen Fire ----

        static void BuildBlankFace(Part part, float size)
        {
            // Refined elongated human skull proportion with a completely smooth, silent featureless void where the face belongs.
            part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size).Surface(30, 24, true, (u, v) =>
            {
                if (v <= 0f || v >= 1f) u = 0.5f;
                float a = u * Mathf.PI * 2f, polar = v * Mathf.PI;
                float sr = Mathf.Sin(polar), ca = Mathf.Cos(a), sa = Mathf.Sin(a), cy = Mathf.Cos(polar);
                float lower = SmoothRange(0.0f, -0.85f, cy);
                float rx = 0.070f * (1f - 0.34f * lower * lower);
                float ry = 0.112f;
                float rz = 0.084f * (1f - 0.24f * lower);
                float x = sa * sr * rx;
                float y = cy * ry;
                float z = ca * sr * rz;
                if (z > 0f) z *= 0.84f;
                return new Vector3(x, y, z);
            }, Vector3.zero, null, 1f, 1f);
            part[Slot.Sprite].ResetPlace();
        }

        static void BuildBlankCrown(Part part, float size)
        {
            // Subtle dark-violet sculpted flame crest rising cleanly behind the smooth faceless head (zero spiky white pins!).
            Shape outer = part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size);
            for (int i = 0; i < 9; i++)
            {
                float frac = (i / 8f) * 2f - 1f;
                float ang = Mathf.PI + frac * 1.25f;
                float tall = 0.21f * (1f - 0.58f * frac * frac) + (i % 2 == 0 ? 0.028f : 0f);
                Vector3 rad = new Vector3(Mathf.Sin(ang), 0f, Mathf.Cos(ang));
                Vector3 root = rad * 0.056f + new Vector3(0f, -0.025f, -0.010f);
                outer.Sweep(
                    new[] { root, root + Vector3.up * (tall * 0.48f) + rad * 0.004f, root + Vector3.up * tall },
                    new[] { V(0.022f, 0.008f), V(0.015f, 0.0055f), V(0.002f, 0.0018f) },
                    rad, 6, 1f);
            }
            part[Slot.Sprite].ResetPlace();
        }

        static void BuildBlankTorso(Part part, float size)
        {
            // Seamless human upper body & waist: slender neck, sleek sloping shoulders (zero protruding shoulder bumps!), quiet pleated torso!
            part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size).Surface(56, 26, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(-0.04f, 0.305f, v);
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float rx, rz;
                if (y < 0.165f)
                {
                    float t = (y + 0.04f) / 0.205f;
                    rx = Mathf.Lerp(0.068f, 0.124f, SmoothRange(0f, 1f, t));
                    rz = Mathf.Lerp(0.054f, 0.072f, SmoothRange(0f, 1f, t));
                }
                else if (y < 0.236f)
                {
                    float t = (y - 0.165f) / 0.071f;
                    rx = Mathf.Lerp(0.124f, 0.045f, SmoothRange(0.12f, 1f, t));
                    rz = Mathf.Lerp(0.072f, 0.045f, t);
                }
                else
                {
                    rx = 0.043f;
                    rz = 0.044f;
                }
                // Match StillPillar's exact 5.5f fold frequency seamlessly across the waist so ZERO horizontal seam ever appears!
                float pleatMask = SmoothRange(0.205f, 0.060f, y);
                float foldA = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 5.5f)), 0.45f);
                float foldB = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 3.0f + 0.7f)), 0.70f);
                float mod = 1f - pleatMask * 0.20f * (1f - (foldA * 0.75f + foldB * 0.25f));
                return new Vector3(ca * rx * mod, y, sa * rz * mod);
            }, new Vector3(0f, 0.14f, 0f), null, 2f, 2f);
            part[Slot.Sprite].ResetPlace();
        }

        static void BuildBlankArm(Part arm, float s, float size)
        {
            // Sleek motionless human arm tucked smoothly inside the sloping shoulder (zero round knob sticking above shoulder!).
            Shape outer = arm[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size);
            outer.Blob(new Vector3(-s * 0.010f, -0.008f, 0f), new Vector3(0.029f, 0.025f, 0.029f), 0f, 0, 8, 12);
            outer.Sweep(
                Curve.Through(11,
                    new Vector3(-s * 0.010f, -0.008f, 0f),
                    new Vector3(s * 0.005f, -0.065f, 0f),
                    new Vector3(s * 0.008f, -0.20f, 0.002f),
                    new Vector3(s * 0.006f, -0.35f, 0.004f),
                    new Vector3(s * 0.004f, -0.44f, 0.005f)),
                Curve.Radii(11,
                    V(0.029f, 0.027f),
                    V(0.028f, 0.026f),
                    V(0.024f, 0.023f),
                    V(0.019f, 0.017f),
                    V(0.0145f, 0.011f)),
                Vector3.forward, 12, 2f);
            outer.Sweep(
                Curve.Through(6,
                    new Vector3(s * 0.004f, -0.435f, 0.005f),
                    new Vector3(s * 0.003f, -0.475f, 0.008f),
                    new Vector3(s * 0.002f, -0.515f, 0.009f)),
                Curve.Radii(6,
                    V(0.0145f, 0.011f),
                    V(0.022f, 0.010f),
                    V(0.019f, 0.008f)),
                Vector3.forward, 10, 2f);
            for (int f = 0; f < 4; f++)
            {
                float z = (f - 1.5f) * 0.0085f;
                float len = 0.062f + (f == 1 || f == 2 ? 0.012f : 0f);
                outer.Tube(new[] { new Vector3(s * 0.002f, -0.508f, 0.008f + z), new Vector3(s * 0.001f, -0.508f - len, 0.009f + z) },
                    new[] { 0.0054f, 0.0036f }, 6);
            }
            outer.Tube(new[] { new Vector3(-s * 0.004f, -0.460f, 0.018f), new Vector3(-s * 0.006f, -0.515f, 0.024f) },
                new[] { 0.0068f, 0.0042f }, 6);
            arm[Slot.Sprite].ResetPlace();
        }

        static void BuildBlankStillPillar(Part part, float size)
        {
            // Deep gothic vertical cathedral folds of frozen dark-violet fire flowing UNBROKEN from chest/waist straight down to the water!
            part[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size).Surface(64, 32, true, (u, v) =>
            {
                float a = u * Mathf.PI * 2f;
                float y = Mathf.Lerp(0.16f, -1.00f, v);
                float hip = 0.032f * Mathf.Exp(-Mathf.Pow((v - 0.26f) / 0.17f, 2f));
                float baseR = Mathf.Lerp(0.067f, 0.175f, Mathf.Pow(v, 0.74f)) + hip;
                float footPinch = 1f - 0.24f * SmoothRange(0.90f, 1.0f, v);
                float rx = baseR * 1.12f * footPinch;
                float rz = baseR * 0.88f * footPinch;

                // Exact same 5.5f + 3.0f fold harmonics as BlankTorso so folds flow seamlessly down with ZERO waist seam!
                float foldA = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * 5.5f)), 0.42f);
                float foldB = Mathf.Pow(Mathf.Abs(Mathf.Cos(a * 3.0f + 0.7f)), 0.70f);
                float depth = Mathf.Lerp(0.20f, 0.46f, SmoothRange(0.02f, 0.48f, v));
                float mod = 1f - depth * (1f - (foldA * 0.75f + foldB * 0.25f));

                float hem = y + SmoothRange(0.84f, 1.0f, v) * (foldA - 0.5f) * 0.065f;
                return new Vector3(Mathf.Cos(a) * rx * mod, hem, Mathf.Sin(a) * rz * mod);
            }, new Vector3(0f, -0.45f, 0f), null, 2f, 2f);
            part[Slot.Sprite].ResetPlace();

            // Inner glowing frozen-violet core recessed inside the hollowed lower base.
            Shape inner = part[Slot.Furnace].Place(Vector3.zero, Vector3.zero, size);
            inner.Lathe(18, false,
                V(0.044f, -0.66f),
                V(0.068f, -0.84f),
                V(0.084f, -0.95f),
                V(0.052f, -1.00f),
                V(0.012f, -1.03f));
            part[Slot.Furnace].ResetPlace();
        }

        /// <summary>Maps machine clues back to the temperament of the caged sprite.</summary>
        public static SoulKind Classify(SoulTells tells)
        {
            if (tells.Flicker <= 0.05f && tells.VentRagged <= 0.05f) return SoulKind.Blank;
            if (tells.Flicker >= 0.72f || Mathf.Abs(tells.MaskTilt) >= 3f || tells.VentRagged >= 0.7f) return SoulKind.Spiteful;
            return SoulKind.Rising;
        }

        /// <summary>Poses a caged sprite to match its kind: Rising paces looking up, Spiteful throws itself at the bars, Blank stands rigid.</summary>
        public void Show(SoulTells tells, float time, float paceScale = 1f)
        {
            SoulKind kind = Classify(tells);
            if (kind == SoulKind.Blank)
            {
                // Dead-still vertical column set slightly back inside the cage, arms pinned straight down, zero flicker.
                Root.Position = home + new Vector3(0f, -0.02f, -0.05f) * size;
                Root.Euler = Vector3.zero;
                Chest.Euler = Vector3.zero;
                Head.Euler = Vector3.zero;
                Jaw.Euler = Vector3.zero;
                for (int f = 0; f < 3; f++) Flames[f].Euler = Vector3.zero;
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    Arms[i].Euler = new Vector3(0f, 0f, s * 4f);
                    Forearms[i].Euler = Vector3.zero;
                }
                return;
            }
            if (kind == SoulKind.Rising)
            {
                // Lifted high in the arch, gazing skyward with arms raised gracefully upward toward the apex.
                float pace = Mathf.Sin(time * 0.72f) * 0.14f * paceScale;
                float turn = Mathf.Cos(time * 0.72f) * 18f;
                float breath = Mathf.Sin(time * 1.4f);
                Root.Position = home + new Vector3(pace, 0.08f + breath * 0.025f, -0.01f) * size;
                Root.Euler = new Vector3(-10f, turn, Mathf.Sin(time * 0.72f) * 4f);
                Chest.Euler = new Vector3(-16f + breath * 2f, turn * 0.25f, 0f);
                Head.Euler = new Vector3(-46f + Mathf.Sin(time * 0.9f) * 6f, -turn * 0.35f + Mathf.Sin(time * 0.55f) * 9f, Mathf.Sin(time * 0.45f) * 4f);
                Jaw.Euler = new Vector3(4f + Mathf.Max(0f, breath) * 3f, 0f, 0f);
                for (int f = 0; f < 3; f++) Flames[f].Euler = new Vector3(Mathf.Sin(time * (3.2f + f * 0.5f) + f * 2f) * 8f - 4f, 0f, Mathf.Sin(time * (3.8f - f * 0.4f) + f) * 9f);
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    float sway = Mathf.Sin(time * 1.1f + i * 2.1f) * 8f;
                    Arms[i].Euler = new Vector3(-28f + sway, 0f, s * (132f + breath * 6f));
                    Forearms[i].Euler = new Vector3(-22f - sway * 0.6f, 0f, s * 14f);
                }
                return;
            }

            // Spiteful: slammed aggressively forward right against the bars, claws grabbing outward, wide screaming jaw!
            float surge = 0.65f + 0.35f * Mathf.Clamp01(Mathf.Sin(time * 2.8f) + 0.5f * Mathf.Sin(time * 5.7f + 1.2f));
            float slam = Mathf.Abs(Mathf.Sin(time * 10.5f)) * surge;
            Root.Position = home + new Vector3(Mathf.Sin(time * 3.1f) * 0.04f * paceScale, -0.02f + slam * 0.03f, (0.14f + surge * 0.10f + slam * 0.04f)) * size;
            Root.Euler = new Vector3(24f + slam * 6f, Mathf.Sin(time * 1.9f) * 5f, Mathf.Sin(time * 8.3f) * 6f);
            Chest.Euler = new Vector3(16f + slam * 8f, Mathf.Sin(time * 4.5f) * 6f, 0f);
            Head.Euler = new Vector3(-22f - surge * 10f, Mathf.Sin(time * 1.3f) * 4f, Mathf.Sin(time * 9.7f) * 9f * surge);
            Jaw.Euler = new Vector3(44f + surge * 16f + slam * 8f, 0f, 0f);
            for (int f = 0; f < 3; f++) Flames[f].Euler = new Vector3(Mathf.Sin(time * (9.5f + f * 1.7f) + f * 2f) * 28f - 10f, 0f, Mathf.Sin(time * (11.2f - f * 1.3f) + f) * 30f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                float pound = Mathf.Max(0f, Mathf.Sin(time * 11f + i * Mathf.PI)) * surge;
                Arms[i].Euler = new Vector3(-104f - surge * 16f - pound * 24f, 0f, s * (14f - surge * 6f));
                Forearms[i].Euler = new Vector3(-14f + pound * 30f, 0f, -s * 8f);
            }
        }

        /// <summary>
        /// Poses a freed sprite by kind and phase. Shape and movement carry the meaning first: Bursting is identical across all
        /// three kinds, Rising unfolds with a 1-second half-flame tired kind human face and sculpted human arms, Spiteful bends
        /// like a drawn bow with an over-wide jaw and leaves only a charred ember-breaking hand at burnout, and Blank walks
        /// upright in deep dark-violet folds of frozen fire with a clear motionless human silhouette and featureless face.
        /// </summary>
        public void ApplyFreed(in FreedSprite sprite, bool showCalmFace)
        {
            float t = sprite.Age, p = Mathf.Clamp01(sprite.PhaseShare);
            bool handOnly = sprite.Kind == SoulKind.Spiteful && sprite.Phase != SpritePhase.Ascending && (sprite.Phase == SpritePhase.Fading && p > 0.35f || sprite.Heat < 0.24f);

            if (FinalHand != null) FinalHand.Hidden = !handOnly;
            Chest.Hidden = handOnly;
            if (Tail != null) Tail.Hidden = handOnly || sprite.Kind == SoulKind.Blank && sprite.Phase != SpritePhase.Bursting;
            if (StillPillar != null) StillPillar.Hidden = handOnly || sprite.Kind != SoulKind.Blank || sprite.Phase == SpritePhase.Bursting;

            if (handOnly)
            {
                Root.Position = Vector3.zero;
                Root.Euler = Vector3.zero;
                float curl = Mathf.Clamp01((p - 0.35f) / 0.65f);
                FinalHand.Position = new Vector3(0f, 0.14f - curl * 0.08f, 0f) * size;
                FinalHand.Euler = new Vector3(10f + curl * 26f, Mathf.Sin(t * 2.5f) * 14f, Mathf.Sin(t * 3.1f) * 9f);
                return;
            }

            bool blank = sprite.Kind == SoulKind.Blank && sprite.Phase != SpritePhase.Bursting;
            bool rising = (sprite.Kind == SoulKind.Rising || sprite.Phase == SpritePhase.Ascending) && sprite.Phase != SpritePhase.Bursting;
            bool spiteful = sprite.Kind == SoulKind.Spiteful && !rising && sprite.Phase != SpritePhase.Bursting;
            bool calm = rising && showCalmFace;

            if (CoreChest != null) CoreChest.Hidden = rising || blank;
            if (RisingTorso != null) RisingTorso.Hidden = !rising;
            if (BlankTorso != null) BlankTorso.Hidden = !blank;
            if (SkullFace != null) SkullFace.Hidden = blank || calm;
            if (CalmFace != null) CalmFace.Hidden = !calm;
            if (BlankFace != null) BlankFace.Hidden = !blank;
            if (Ribs != null) Ribs.Hidden = blank || rising;
            if (RisingVeil != null) RisingVeil.Hidden = !rising;
            if (SpiteAura != null) SpiteAura.Hidden = !spiteful;
            if (BlankCrown != null) BlankCrown.Hidden = !blank;
            Jaw.Hidden = blank || calm;

            bool useDefaultArms = !rising && !blank;
            for (int i = 0; i < 2; i++)
            {
                Arms[i].Hidden = !useDefaultArms;
                Forearms[i].Hidden = !useDefaultArms;
                if (RisingArms[i] != null) RisingArms[i].Hidden = !rising;
                if (RisingForearms[i] != null) RisingForearms[i].Hidden = !rising;
                if (BlankArms[i] != null) BlankArms[i].Hidden = !blank;
            }

            if (sprite.Phase == SpritePhase.Bursting)
            {
                // All three kinds burst identically so the player cannot read the kind yet.
                float open = Mathf.SmoothStep(0f, 1f, p);
                if (Tail != null) Tail.Euler = Vector3.zero;
                Root.Position = new Vector3(0f, (open - 0.4f) * 0.15f, open * 0.22f) * size;
                Root.Euler = new Vector3(Mathf.Lerp(26f, -12f, open), 0f, Mathf.Sin(t * 18f) * 6f * (1f - open));
                Chest.Euler = new Vector3(Mathf.Lerp(24f, -18f, open), 0f, 0f);
                Head.Euler = new Vector3(Mathf.Lerp(12f, -26f, open), 0f, 0f);
                Jaw.Euler = new Vector3(Mathf.Lerp(18f, 38f, open), 0f, 0f);
                for (int f = 0; f < 3; f++)
                {
                    Flames[f].Hidden = false;
                    Flames[f].Euler = new Vector3(Mathf.Sin(t * (11f + f) + f) * 20f - 10f, 0f, Mathf.Sin(t * (12f - f)) * 22f);
                }
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    Arms[i].Euler = new Vector3(Mathf.Lerp(-76f, -18f, open), 0f, s * Mathf.Lerp(14f, 96f, open));
                    Forearms[i].Euler = new Vector3(Mathf.Lerp(-44f, -10f, open), 0f, s * Mathf.Lerp(-8f, 18f, open));
                }
                return;
            }

            if (rising)
            {
                // Unfolds gracefully upward, sculpted human arms opening wide in quiet benediction; CalmFace carries its own silky flame ribbons!
                float unfold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 2.2f));
                float drift = Mathf.Sin(t * 1.4f);
                if (Tail != null) Tail.Euler = new Vector3(drift * 4f, 0f, 0f);
                Root.Position = new Vector3(0f, drift * 0.05f, 0f) * size;
                Root.Euler = new Vector3(Mathf.Lerp(8f, -6f, unfold), Mathf.Sin(t * 0.6f) * 6f, drift * 2.5f);
                Chest.Euler = new Vector3(Mathf.Lerp(10f, -12f, unfold) + drift * 2f, 0f, 0f);
                Head.Euler = new Vector3(calm ? -8f + drift * 2.5f : -22f + drift * 4f, Mathf.Sin(t * 0.5f) * 5f, calm ? 3f : 0f);
                Jaw.Euler = new Vector3(4f, 0f, 0f);
                for (int f = 0; f < 3; f++)
                {
                    // Hide clunky jagged skull-crown flames while the delicate half-flame human face is revealed!
                    Flames[f].Hidden = calm;
                    Flames[f].Euler = new Vector3(Mathf.Sin(t * (3.1f + f * 0.4f) + f * 2f) * 7f - 12f, 0f, Mathf.Sin(t * (3.5f - f * 0.3f) + f) * 8f);
                }
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    Part ua = RisingArms[i] ?? Arms[i];
                    Part fa = RisingForearms[i] ?? Forearms[i];
                    // Tender, graceful human gesture: softly open arms, gentle elbow bend, palms turned warmly upward/open.
                    ua.Euler = new Vector3(Mathf.Lerp(-30f, -18f, unfold) + Mathf.Sin(t * 1.5f + i) * 4f, s * 14f, s * Mathf.Lerp(26f, 84f, unfold));
                    fa.Euler = new Vector3(Mathf.Lerp(-24f, -32f, unfold), -s * 18f, s * Mathf.Lerp(8f, 28f, unfold));
                }
                return;
            }

            if (sprite.Kind == SoulKind.Spiteful)
            {
                // Jagged, hunting, mouth opening far too wide; folds back like a drawn bow before each dart.
                float gapePulse = 50f + 26f * (0.5f + 0.5f * Mathf.Sin(t * 7.5f));
                if (sprite.Phase == SpritePhase.WindingUp)
                {
                    float bow = Mathf.SmoothStep(0f, 1f, p);
                    Root.Position = new Vector3(0f, 0.08f * bow, -0.30f * bow) * size;
                    Root.Euler = new Vector3(-42f * bow, Mathf.Sin(t * 14f) * 3f * bow, Mathf.Sin(t * 17f) * 4f * bow);
                    Chest.Euler = new Vector3(-44f * bow, 0f, 0f);
                    if (Tail != null) Tail.Euler = new Vector3(48f * bow, 0f, 0f);
                    Head.Euler = new Vector3(54f * bow, -18f * bow, Mathf.Sin(t * 19f) * 6f);
                    Jaw.Euler = new Vector3(Mathf.Lerp(54f, 84f, bow), 0f, 0f);
                    for (int i = 0; i < 2; i++)
                    {
                        float s = i == 0 ? 1f : -1f;
                        Arms[i].Euler = new Vector3(Mathf.Lerp(-55f, 76f, bow), 0f, s * Mathf.Lerp(24f, 64f, bow));
                        Forearms[i].Euler = new Vector3(Mathf.Lerp(-26f, -78f, bow), 0f, -s * 16f);
                    }
                }
                else if (sprite.Phase == SpritePhase.Striking)
                {
                    float snap = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 3f));
                    Root.Position = new Vector3(0f, 0f, 0.24f * snap) * size;
                    Root.Euler = new Vector3(Mathf.Lerp(-24f, 44f, snap), 0f, Mathf.Sin(t * 24f) * 5f);
                    Chest.Euler = new Vector3(Mathf.Lerp(-24f, 26f, snap), 0f, 0f);
                    if (Tail != null) Tail.Euler = new Vector3(-34f * snap, 0f, 0f);
                    Head.Euler = new Vector3(-36f * snap, 0f, 0f);
                    Jaw.Euler = new Vector3(84f, 0f, 0f);
                    for (int i = 0; i < 2; i++)
                    {
                        float s = i == 0 ? 1f : -1f;
                        Arms[i].Euler = new Vector3(Mathf.Lerp(40f, -112f, snap), 0f, s * 14f);
                        Forearms[i].Euler = new Vector3(-8f, 0f, -s * 6f);
                    }
                }
                else if (sprite.Phase == SpritePhase.Reeling)
                {
                    float recoil = Mathf.Sin(p * Mathf.PI);
                    Root.Position = new Vector3(Mathf.Sin(t * 16f) * 0.08f, -0.05f * recoil, -0.18f * recoil) * size;
                    Root.Euler = new Vector3(-22f * recoil, 18f * recoil, 24f * recoil);
                    Chest.Euler = new Vector3(-14f * recoil, -12f * recoil, 14f * recoil);
                    if (Tail != null) Tail.Euler = Vector3.zero;
                    Head.Euler = new Vector3(16f * recoil, -18f * recoil, -20f * recoil);
                    Jaw.Euler = new Vector3(72f, 0f, 0f);
                    for (int i = 0; i < 2; i++)
                    {
                        float s = i == 0 ? 1f : -1f;
                        Arms[i].Euler = new Vector3(-35f, 0f, s * (70f + recoil * 35f));
                        Forearms[i].Euler = new Vector3(-42f, 0f, 0f);
                    }
                }
                else
                {
                    Root.Position = new Vector3(Mathf.Sin(t * 4.5f) * 0.05f, Mathf.Sin(t * 6.2f) * 0.04f, 0.06f) * size;
                    Root.Euler = new Vector3(24f, Mathf.Sin(t * 3.2f) * 10f, Mathf.Sin(t * 5.7f) * 7f);
                    Chest.Euler = new Vector3(16f + Mathf.Sin(t * 8f) * 5f, Mathf.Sin(t * 4.2f) * 8f, 0f);
                    if (Tail != null) Tail.Euler = new Vector3(-16f, 0f, 0f);
                    Head.Euler = new Vector3(-28f, Mathf.Sin(t * 2.9f) * 8f, Mathf.Sin(t * 7.1f) * 10f);
                    Jaw.Euler = new Vector3(gapePulse, 0f, 0f);
                    for (int i = 0; i < 2; i++)
                    {
                        float s = i == 0 ? 1f : -1f;
                        Arms[i].Euler = new Vector3(-76f + Mathf.Sin(t * 8f + i * 3.14f) * 16f, 0f, s * 28f);
                        Forearms[i].Euler = new Vector3(-34f + Mathf.Cos(t * 8f + i * 3.14f) * 14f, 0f, -s * 10f);
                    }
                }
                for (int f = 0; f < 3; f++)
                {
                    Flames[f].Hidden = false;
                    Flames[f].Euler = new Vector3(Mathf.Sin(t * (12f + f * 2.1f) + f) * 28f - 12f, 0f, Mathf.Sin(t * (14f - f * 1.7f) + f) * 30f);
                }
                return;
            }

            // Blank: dead-upright, zero sway, smooth featureless face, quiet human silhouette with motionless arms slightly clear of the pleated frozen-fire waist!
            float stepBob = sprite.Phase == SpritePhase.Returning ? 0f : Mathf.Abs(Mathf.Sin(t * 2.4f)) * 0.014f;
            Root.Position = new Vector3(0f, stepBob, 0f) * size;
            Root.Euler = Vector3.zero;
            Chest.Euler = Vector3.zero;
            Head.Euler = Vector3.zero;
            if (Tail != null) Tail.Euler = Vector3.zero;
            for (int f = 0; f < 3; f++)
            {
                Flames[f].Hidden = BlankCrown != null;
                Flames[f].Euler = Vector3.zero;
            }
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                if (BlankArms[i] != null) BlankArms[i].Euler = new Vector3(0f, 0f, s * 10.5f);
                Arms[i].Euler = new Vector3(0f, 0f, s * 10f);
                Forearms[i].Euler = Vector3.zero;
            }
        }

        /// <summary>Paces, then rushes the bars and beats on them. Never still.</summary>
        public void Apply(in Pose pose)
        {
            float t = pose.Time, held = 1f - pose.Free;
            float rush = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Sin(t * 1.3f) + 0.55f * Mathf.Sin(t * 2.9f + 1f) + pose.Fury * 1.4f - 0.1f)) * held;
            float side = Mathf.Sin(t * 0.83f) + 0.4f * Mathf.Sin(t * 2.1f + 2f), jolt = Mathf.Abs(Mathf.Sin(t * 8.5f)) * rush;
            Root.Position = home + new Vector3(side * 0.13f * held, Mathf.Sin(t * 2.3f) * 0.03f + 0.03f * rush, (-0.04f + rush * 0.13f + jolt * 0.035f) * held) * size;
            Root.Euler = new Vector3(rush * 14f - pose.Free * 6f, side * 26f * (1f - rush * 0.6f) * held, Mathf.Sin(t * 1.7f) * 7f);
            Chest.Euler = new Vector3(6f + jolt * 9f - pose.Free * 16f, Mathf.Sin(t * 3.1f) * 9f, 0f);
            Head.Euler = new Vector3(-6f - rush * 16f + jolt * 10f - pose.Free * 24f, Mathf.Sin(t * 2.4f + 0.7f) * 22f * (1f - rush * 0.7f), Mathf.Sin(t * 5.3f) * 9f * rush);
            Jaw.Euler = new Vector3(10f + rush * 22f + pose.Free * 8f, 0f, 0f);
            for (int f = 0; f < 3; f++) Flames[f].Euler = new Vector3(Mathf.Sin(t * (6f + f) + f * 2f) * 13f - 8f, 0f, Mathf.Sin(t * (7.3f - f) + f) * 15f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, pound = Mathf.Max(0f, Mathf.Sin(t * 8.5f + i * Mathf.PI)) * rush;
                Arms[i].Euler = Vector3.Lerp(new Vector3(-62f - rush * 28f - pound * 26f, 0f, s * (20f - rush * 6f)), new Vector3(-20f + Mathf.Sin(t * 5f + i) * 10f, 0f, s * 118f), pose.Free);
                Forearms[i].Euler = Vector3.Lerp(new Vector3(-34f + rush * 16f + pound * 30f, 0f, -s * 6f), new Vector3(-12f, 0f, s * 14f), pose.Free);
            }
        }
    }

    /// <summary>A sprite on its own, once its machine is broken.</summary>
    public sealed class FreeSprite : Rig
    {
        public readonly SpriteBody Body;
        public FreeSprite(float size, bool freedVariants = false) => Body = new SpriteBody(this, Add("Freed sprite", null, Vector3.zero), Vector3.zero, size, freedVariants);
    }
}
