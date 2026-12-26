using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The fire sprite locked inside every machine or freed into the marsh: a thin burning figure with black eyes and a mouth,
    /// about 1 unit tall. Freed sprites also carry sculpted variants for the calm human face, blank oval face, unmoving fire
    /// pillar, and final burning hand.
    /// </summary>
    public sealed class SpriteBody
    {
        public readonly Part Root, Chest, Head, Jaw;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Flames = new Part[3];
        /// <summary>Optional parts built only for freed sprites (null inside caged machines).</summary>
        public readonly Part Tail, Ribs, SkullFace, CalmFace, BlankFace, StillPillar, FinalHand, RisingVeil, SpiteAura, BlankCrown;
        readonly Vector3 home;
        readonly float size;

        static float SmoothRange(float edge0, float edge1, float x)
        {
            float t = Mathf.Clamp01((x - edge0) / (edge1 - edge0));
            return t * t * (3f - 2f * t);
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

            // Lower body: flickering tongues of fire (on its own Tail part when freed so Blank can swap to an unmoving pillar).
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

            // Torso & inner ribs.
            S(Chest, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.1f, 0.015f), new Vector3(0f, 0.19f, 0f), new Vector3(0f, 0.28f, 0.006f)), Curve.Radii(9, V(0.068f, 0.052f), V(0.112f, 0.076f), V(0.122f, 0.062f), V(0.034f, 0.034f)), Vector3.right, 14, 3f);
            // Organic burning deltoid flares bridging chest into shoulders so raised arms never detach with hard caps.
            for (int s = -1; s <= 1; s += 2)
                S(Chest, Slot.Sprite).Blob(new Vector3(s * 0.105f, 0.205f, 0f), new Vector3(0.048f, 0.044f, 0.044f), 0.12f, s + 3, 7, 10);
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

            // Crown flames.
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

            // Arms & long gaunt fingers (overlapped smoothly into shoulder and elbow so raised/bent poses show zero gaps).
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

            // --- Rising's 1-second calm human face: pure 3D gothic sculptural relief (brow, nose bridge, recessed orbital hollows, closed eyelids, serene lips — zero cartoon lines!) ---
            CalmFace = Add("Sprite calm face", Head, new Vector3(0f, -0.025f, 0.008f));
            CalmFace.Hidden = true;
            CalmFace[Slot.Sprite].Place(Vector3.zero, Vector3.zero, size * 1.22f).Surface(42, 34, true, (u, v) =>
            {
                Vector3 d = Face.Direction(u, v);
                Vector3 p = Face.Point(d, 0.18f);
                float wide = Mathf.Abs(p.x), front = SmoothRange(0.10f, 0.58f, d.z);
                // Deepen classical sculptural planes so directional golden light models brow, cheekbones, closed lids and lips naturally.
                float browRidge = Mathf.Exp(-Mathf.Pow((p.y - 0.136f) / 0.011f, 2f)) * SmoothRange(0.062f, 0.015f, wide);
                float socket = Mathf.Exp(-(Mathf.Pow((wide - Face.EyeSpread) / 0.017f, 2f) + Mathf.Pow((p.y - 0.114f) / 0.011f, 2f)));
                float lid = Mathf.Exp(-(Mathf.Pow((wide - Face.EyeSpread) / 0.011f, 2f) + Mathf.Pow((p.y - 0.113f) / 0.0055f, 2f)));
                float bow = (wide - Face.EyeSpread) / 0.014f, lash = 0.107f + 0.0032f * bow * bow;
                float lashCrease = Mathf.Exp(-Mathf.Pow((p.y - lash) / 0.0018f, 2f)) * SmoothRange(1.15f, 0.55f, Mathf.Abs(bow));
                float noseBridge = Mathf.Exp(-(Mathf.Pow(p.x / 0.009f, 2f) + Mathf.Pow((p.y - 0.095f) / 0.028f, 2f)));
                float lipFull = Mathf.Exp(-(Mathf.Pow(p.x / 0.020f, 2f) + Mathf.Pow((p.y - 0.044f) / 0.007f, 2f)));
                float lipPart = Mathf.Exp(-(Mathf.Pow(p.x / 0.017f, 2f) + Mathf.Pow((p.y - 0.043f) / 0.0018f, 2f)));
                float chin = Mathf.Exp(-(Mathf.Pow(p.x / 0.016f, 2f) + Mathf.Pow((p.y - 0.016f) / 0.011f, 2f)));
                p.z += front * (0.0085f * browRidge - 0.0135f * socket + 0.0110f * lid - 0.0045f * lashCrease
                    + 0.0095f * noseBridge + 0.0065f * lipFull - 0.0042f * lipPart + 0.0055f * chin);
                return p;
            }, new Vector3(0f, 0.118f, 0f), null, 2f, 2f);
            CalmFace[Slot.Sprite].ResetPlace();

            // --- Rising's delicate silky fire wisps trailing gracefully downward-back from shoulders and waist ---
            RisingVeil = Add("Sprite rising veil", Chest, Vector3.zero);
            RisingVeil.Hidden = true;
            for (int s = -1; s <= 1; s += 2)
                for (int r = 0; r < 2; r++)
                {
                    float lift = 0.17f - r * 0.09f, outX = 0.11f + r * 0.04f;
                    S(RisingVeil, Slot.Furnace).Tube(Curve.Through(9,
                        new Vector3(s * 0.07f, lift, -0.04f),
                        new Vector3(s * (outX + 0.04f), lift - 0.16f, -0.10f),
                        new Vector3(s * (outX + 0.09f), lift - 0.38f, -0.14f),
                        new Vector3(s * (outX + 0.05f), lift - 0.62f, -0.16f)),
                        Curve.Taper(9, 0.014f - r * 0.003f, 0.0018f), 6);
                }

            // --- Spiteful's ragged, asymmetric predatory crimson dorsal crest and wild swept-back spine tongues (never symmetrical wings) ---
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

            // --- Blank's smooth featureless face (no eyes, no nose, no mouth) ---
            BlankFace = Add("Sprite blank face", Head, new Vector3(0f, 0.115f, 0.006f));
            BlankFace.Hidden = true;
            S(BlankFace, Slot.Sprite).Lathe(20, false,
                V(0.018f, -0.105f),
                V(0.056f, -0.080f),
                V(0.078f, -0.020f),
                V(0.084f, 0.042f),
                V(0.072f, 0.095f),
                V(0.036f, 0.125f),
                V(0.006f, 0.135f));

            // --- Blank's smooth fluted motionless gothic flame crest (fire frozen vertically like cold violet glass — zero gaps or spiky pins) ---
            BlankCrown = Add("Sprite blank crown", Head, new Vector3(0f, 0.175f, 0f));
            BlankCrown.Hidden = true;
            S(BlankCrown, Slot.Sprite).Lathe(18, false,
                V(0.072f, 0f),
                V(0.074f, 0.055f),
                V(0.066f, 0.125f),
                V(0.048f, 0.195f),
                V(0.024f, 0.245f),
                V(0.004f, 0.270f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * (Mathf.PI * 2f / 6f);
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                S(BlankCrown, Slot.Furnace).Tube(
                    new[] { d * 0.068f + Vector3.up * 0.01f, d * 0.062f + Vector3.up * 0.13f, d * 0.018f + Vector3.up * 0.255f },
                    new[] { 0.012f, 0.010f, 0.003f }, 5);
            }

            // --- Blank's continuous unmoving upright fire pillar merging seamlessly up into the torso (zero waist seam) ---
            StillPillar = Add("Sprite still pillar", Root, Vector3.zero);
            StillPillar.Hidden = true;
            S(StillPillar, Slot.Sprite).Lathe(20, false,
                V(0.070f, 0.24f),
                V(0.084f, 0.12f),
                V(0.098f, -0.04f),
                V(0.112f, -0.26f),
                V(0.122f, -0.58f),
                V(0.128f, -0.86f),
                V(0.096f, -0.96f),
                V(0.024f, -1.00f));
            for (int i = 0; i < 8; i++)
            {
                float a = i * (Mathf.PI * 2f / 8f);
                Vector3 out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                S(StillPillar, Slot.Furnace).Tube(
                    new[] { out_ * 0.076f + Vector3.up * 0.20f, out_ * 0.106f + Vector3.down * 0.34f, out_ * 0.122f + Vector3.down * 0.92f },
                    new[] { 0.012f, 0.018f, 0.008f }, 6);
            }

            // --- Spiteful's gaunt skeletal-fire hand left behind at burnout (incandescent bony core with organic curling crimson fire licks) ---
            FinalHand = Add("Sprite final hand", Root, new Vector3(0f, 0.08f, 0f));
            FinalHand.Hidden = true;
            // Slender hollowed wrist and gaunt bony metacarpal palm
            S(FinalHand, Slot.Sprite).Sweep(
                Curve.Through(9, new Vector3(0f, -0.26f, -0.02f), new Vector3(0f, -0.10f, 0f), new Vector3(0f, 0.03f, 0.01f), new Vector3(0f, 0.12f, 0.015f)),
                Curve.Radii(9, V(0.014f, 0.012f), V(0.034f, 0.024f), V(0.074f, 0.025f), V(0.070f, 0.021f)),
                Vector3.right, 14, 2f);
            // Soft organic curling crimson flame wisps dissolving off the wrist and curling gently around the palm silhouette
            for (int w = 0; w < 6; w++)
            {
                float a = w * 1.047f;
                Vector3 wp = new Vector3(Mathf.Cos(a) * 0.032f, -0.13f, Mathf.Sin(a) * 0.022f);
                S(FinalHand, Slot.Furnace).Tube(Curve.Through(8,
                    wp + Vector3.up * 0.06f,
                    wp + new Vector3(Mathf.Cos(a + 0.5f) * 0.048f, -0.06f, Mathf.Sin(a + 0.5f) * 0.028f),
                    wp + new Vector3(Mathf.Cos(a - 0.4f) * 0.032f, -0.16f, -0.02f),
                    wp + new Vector3(Mathf.Cos(a + 0.8f) * 0.012f, -0.24f, -0.04f)),
                    Curve.Taper(8, 0.015f, 0.002f), 6);
            }
            // Four slender gaunt grasping fingers (curling naturally inward) with sinuous curling crimson flame tongues licking smoothly off the knuckles
            float[] fx = { -0.058f, -0.020f, 0.020f, 0.058f };
            float[] fl = { 0.21f, 0.26f, 0.24f, 0.18f };
            float[] fan = { -0.042f, -0.012f, 0.016f, 0.046f };
            for (int f = 0; f < 4; f++)
            {
                Vector3 k0 = new Vector3(fx[f], 0.11f, 0.012f);
                Vector3 k1 = new Vector3(fx[f] + fan[f] * 0.45f, 0.11f + fl[f] * 0.46f, 0.048f);
                Vector3 k2 = new Vector3(fx[f] + fan[f] * 0.82f, 0.11f + fl[f] * 0.82f, 0.102f);
                Vector3 tip = new Vector3(fx[f] + fan[f] * 0.68f, 0.11f + fl[f] * 0.68f, 0.148f);
                S(FinalHand, Slot.Sprite).Tube(Curve.Through(10, k0, k1, k2, tip), Curve.Taper(10, 0.0145f, 0.0055f), 8);
                // Sinuous flame wisp curling smoothly along the finger's outer edge and lifting off in a gentle S-curve (zero stiff straight spikes!)
                float wave = (f % 2 == 0 ? 1f : -1f) * 0.022f;
                S(FinalHand, Slot.Furnace).Tube(Curve.Through(9,
                    k0 + Vector3.back * 0.012f,
                    k1 + new Vector3(wave * 0.5f, 0.01f, -0.014f),
                    k2 + new Vector3(-wave * 0.7f, 0.028f, -0.018f),
                    k2 + new Vector3(wave * 1.1f, 0.072f, -0.032f)),
                    Curve.Taper(9, 0.014f, 0.002f), 6);
            }
            // Natural curving gaunt thumb with gentle crimson flame lick along outer knuckle
            Vector3 t0 = new Vector3(-0.066f, 0.01f, 0.018f);
            Vector3 t1 = new Vector3(-0.120f, 0.075f, 0.068f);
            Vector3 t2 = new Vector3(-0.108f, 0.145f, 0.120f);
            S(FinalHand, Slot.Sprite).Tube(Curve.Through(9, t0, t1, t2), Curve.Taper(9, 0.017f, 0.006f), 8);
            S(FinalHand, Slot.Furnace).Tube(Curve.Through(8,
                t0 + new Vector3(-0.012f, -0.01f, -0.01f),
                t1 + new Vector3(-0.018f, 0.015f, -0.015f),
                t2 + new Vector3(-0.022f, 0.045f, -0.025f)),
                Curve.Taper(8, 0.014f, 0.002f), 6);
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
                Root.Position = home;
                Root.Euler = Vector3.zero;
                Chest.Euler = Vector3.zero;
                Head.Euler = Vector3.zero;
                Jaw.Euler = Vector3.zero;
                for (int f = 0; f < 3; f++) Flames[f].Euler = Vector3.zero;
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    Arms[i].Euler = new Vector3(0f, 0f, s * 5f);
                    Forearms[i].Euler = Vector3.zero;
                }
                return;
            }
            if (kind == SoulKind.Rising)
            {
                float pace = Mathf.Sin(time * 0.72f) * 0.14f * paceScale;
                float turn = Mathf.Cos(time * 0.72f) * 18f;
                float breath = Mathf.Sin(time * 1.4f);
                Root.Position = home + new Vector3(pace, 0.03f + breath * 0.025f, -0.02f) * size;
                Root.Euler = new Vector3(-6f, turn, Mathf.Sin(time * 0.72f) * 4f);
                Chest.Euler = new Vector3(-10f + breath * 2f, turn * 0.25f, 0f);
                Head.Euler = new Vector3(-34f + Mathf.Sin(time * 0.9f) * 6f, -turn * 0.35f + Mathf.Sin(time * 0.55f) * 9f, Mathf.Sin(time * 0.45f) * 4f);
                Jaw.Euler = new Vector3(5f + Mathf.Max(0f, breath) * 4f, 0f, 0f);
                for (int f = 0; f < 3; f++) Flames[f].Euler = new Vector3(Mathf.Sin(time * (3.2f + f * 0.5f) + f * 2f) * 8f - 4f, 0f, Mathf.Sin(time * (3.8f - f * 0.4f) + f) * 9f);
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    float sway = Mathf.Sin(time * 1.1f + i * 2.1f) * 8f;
                    Arms[i].Euler = new Vector3(-42f + sway, 0f, s * (34f + breath * 5f));
                    Forearms[i].Euler = new Vector3(-36f - sway * 0.6f, 0f, -s * 12f);
                }
                return;
            }

            float surge = 0.55f + 0.45f * Mathf.Clamp01(Mathf.Sin(time * 2.8f) + 0.5f * Mathf.Sin(time * 5.7f + 1.2f));
            float slam = Mathf.Abs(Mathf.Sin(time * 10.5f)) * surge;
            Root.Position = home + new Vector3(Mathf.Sin(time * 3.1f) * 0.04f * paceScale, 0.02f + slam * 0.03f, (0.09f + surge * 0.08f + slam * 0.04f)) * size;
            Root.Euler = new Vector3(17f + slam * 6f, Mathf.Sin(time * 1.9f) * 5f, Mathf.Sin(time * 8.3f) * 5f);
            Chest.Euler = new Vector3(11f + slam * 8f, Mathf.Sin(time * 4.5f) * 6f, 0f);
            Head.Euler = new Vector3(-16f - surge * 8f, Mathf.Sin(time * 1.3f) * 4f, Mathf.Sin(time * 9.7f) * 8f * surge);
            Jaw.Euler = new Vector3(36f + surge * 14f + slam * 8f, 0f, 0f);
            for (int f = 0; f < 3; f++) Flames[f].Euler = new Vector3(Mathf.Sin(time * (9.5f + f * 1.7f) + f * 2f) * 26f - 10f, 0f, Mathf.Sin(time * (11.2f - f * 1.3f) + f) * 28f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                float pound = Mathf.Max(0f, Mathf.Sin(time * 11f + i * Mathf.PI)) * surge;
                Arms[i].Euler = new Vector3(-92f - surge * 18f - pound * 26f, 0f, s * (16f - surge * 6f));
                Forearms[i].Euler = new Vector3(-18f + pound * 32f, 0f, -s * 8f);
            }
        }

        /// <summary>
        /// Poses a freed sprite by kind and phase. Shape and movement carry the meaning first: Bursting is identical across all
        /// three kinds, Rising unfolds with a 1-second calm human face, Spiteful bends like a drawn bow with an over-wide jaw
        /// and leaves only a hand at burnout, and Blank walks upright on unmoving fire with a smooth featureless face.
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
            if (SkullFace != null) SkullFace.Hidden = blank || calm;
            if (CalmFace != null) CalmFace.Hidden = !calm;
            if (BlankFace != null) BlankFace.Hidden = !blank;
            if (Ribs != null) Ribs.Hidden = blank;
            if (RisingVeil != null) RisingVeil.Hidden = !rising;
            if (SpiteAura != null) SpiteAura.Hidden = !spiteful;
            if (BlankCrown != null) BlankCrown.Hidden = !blank;
            Jaw.Hidden = blank || calm;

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
                // Unfolds gracefully upward, arms open wide like benediction, serene posture.
                float unfold = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(p * 2.2f));
                float drift = Mathf.Sin(t * 1.4f);
                if (Tail != null) Tail.Euler = new Vector3(drift * 4f, 0f, 0f);
                Root.Position = new Vector3(0f, drift * 0.05f, 0f) * size;
                Root.Euler = new Vector3(Mathf.Lerp(10f, -8f, unfold), Mathf.Sin(t * 0.6f) * 8f, drift * 3f);
                Chest.Euler = new Vector3(Mathf.Lerp(12f, -16f, unfold) + drift * 2f, 0f, 0f);
                Head.Euler = new Vector3(calm ? -12f + drift * 3f : -26f + drift * 4f, Mathf.Sin(t * 0.5f) * 6f, 0f);
                Jaw.Euler = new Vector3(4f, 0f, 0f);
                for (int f = 0; f < 3; f++)
                {
                    Flames[f].Hidden = false;
                    Flames[f].Euler = new Vector3(Mathf.Sin(t * (3.1f + f * 0.4f) + f * 2f) * 7f - 12f, 0f, Mathf.Sin(t * (3.5f - f * 0.3f) + f) * 8f);
                }
                for (int i = 0; i < 2; i++)
                {
                    float s = i == 0 ? 1f : -1f;
                    Arms[i].Euler = new Vector3(Mathf.Lerp(-36f, -14f, unfold) + Mathf.Sin(t * 1.8f + i) * 6f, 0f, s * Mathf.Lerp(26f, 128f, unfold));
                    Forearms[i].Euler = new Vector3(Mathf.Lerp(-30f, -8f, unfold), 0f, s * Mathf.Lerp(-6f, 22f, unfold));
                }
                return;
            }

            if (sprite.Kind == SoulKind.Spiteful)
            {
                // Jagged, hunting, mouth opening far too wide; folds back like a drawn bow before each dart.
                float gapePulse = 50f + 26f * (0.5f + 0.5f * Mathf.Sin(t * 7.5f));
                if (sprite.Phase == SpritePhase.WindingUp)
                {
                    // Drawn bow: spine & chest arch sharply back while lower tail sweeps forward and head cranes at its prey with gaping maw.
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
                    // Hunting crouch, snapping forward, jaw hanging far too open.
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

            // Blank: upright, rigid, smooth featureless face, unmoving vertical fire pillar, razor-straight crown, zero flame flicker.
            float stepBob = sprite.Phase == SpritePhase.Returning ? 0f : Mathf.Abs(Mathf.Sin(t * 2.4f)) * 0.020f;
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
                Arms[i].Euler = new Vector3(0f, 0f, s * 5f);
                Forearms[i].Euler = Vector3.zero;
            }
        }

        /// <summary>Paces, then rushes the bars and beats on them. Never still.</summary>
        public void Apply(in Pose pose)
        {
            float t = pose.Time, held = 1f - pose.Free;
            // A few slow waves out of step, so the rushes never fall into a rhythm.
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
                // Hands on the bars at chest height, or flung wide once it is out.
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
