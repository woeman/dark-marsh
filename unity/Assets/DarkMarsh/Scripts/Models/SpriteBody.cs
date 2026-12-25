using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The fire sprite locked inside every machine: a thin burning figure with black eyes and a screaming mouth, about 1 unit tall.
    /// Its parts are added to the machine that holds it, so one design serves every size.
    /// </summary>
    public sealed class SpriteBody
    {
        public readonly Part Root, Chest, Head, Jaw;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Flames = new Part[3];
        readonly Vector3 home;
        readonly float size;

        public struct Pose
        {
            public float Time;
            /// <summary>0 for tired pacing, 1 for throwing itself at the bars.</summary>
            public float Fury;
            /// <summary>1 when it is out and flying.</summary>
            public float Free;
        }

        static Vector2 V(float x, float y) => new Vector2(x, y);

        public SpriteBody(Rig rig, Part parent, Vector3 position, float size)
        {
            home = position;
            this.size = size;
            Part Add(string name, Part to, Vector3 at) => rig.Add(name, to, at * (to == parent ? 1f : size));
            Root = Add("Fire sprite", parent, position);
            Chest = Add("Sprite chest", Root, new Vector3(0f, 0.12f, 0f));
            Head = Add("Sprite head", Chest, new Vector3(0f, 0.24f, 0.015f));
            Jaw = Add("Sprite jaw", Head, new Vector3(0f, 0.055f, 0.01f));
            Shape S(Part part, Slot slot) => part[slot].Place(Vector3.zero, Vector3.zero, size);

            // No legs: below the waist it is only fire.
            S(Root, Slot.Sprite).Sweep(Curve.Through(12, new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0.04f, 0.01f), new Vector3(0.02f, -0.14f, -0.02f), new Vector3(-0.04f, -0.32f, 0.03f), new Vector3(0.05f, -0.52f, -0.02f)),
                Curve.Radii(12, V(0.068f, 0.054f), V(0.086f, 0.066f), V(0.10f, 0.082f), V(0.058f, 0.056f), V(0.005f, 0.005f)), Vector3.right, 12, 3f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, wide = 0.062f + (i % 3) * 0.024f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                S(Root, Slot.Sprite).Tube(Curve.Through(8, out_ * 0.055f, out_ * (wide + 0.07f) + Vector3.down * 0.16f, out_ * wide + Vector3.down * (0.32f + i % 4 * 0.055f)), Curve.Taper(8, 0.036f, 0.004f), 7);
            }
            S(Chest, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.1f, 0.015f), new Vector3(0f, 0.19f, 0f), new Vector3(0f, 0.28f, 0.006f)), Curve.Radii(9, V(0.068f, 0.052f), V(0.112f, 0.076f), V(0.122f, 0.062f), V(0.034f, 0.034f)), Vector3.right, 14, 3f);
            // Ribs show through as darker lines.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                    S(Chest, Slot.Furnace).Tube(Curve.Through(6, new Vector3(s * 0.014f, 0.17f - k * 0.034f, 0.078f), new Vector3(s * 0.068f, 0.162f - k * 0.036f, 0.066f), new Vector3(s * 0.108f, 0.176f - k * 0.036f, 0.012f)), Curve.Taper(6, 0.008f, 0.005f), 5);

            // Head: gaunt agonized burning skull with pitch-black hollowed eye sockets and a wide screaming maw.
            S(Head, Slot.Sprite).Sweep(Curve.Through(10, new Vector3(0f, 0.045f, 0.014f), new Vector3(0f, 0.105f, 0.01f), new Vector3(0f, 0.175f, 0f), new Vector3(0f, 0.235f, -0.015f)), Curve.Radii(10, V(0.048f, 0.056f), V(0.080f, 0.082f), V(0.082f, 0.088f), V(0.022f, 0.022f)), Vector3.right, 16, 3f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Deep pitch-black hollowed skull eye sockets angled slightly inward so they read sharply against the burning face!
                S(Head, Slot.Pupil).Place(new Vector3(s * 0.036f, 0.130f, 0.076f), new Vector3(0f, s * 14f, -s * 14f))
                    .Blob(Vector3.zero, new Vector3(0.024f, 0.028f, 0.016f), 0.08f, 5 + (int)s, 7, 10);
                S(Head, Slot.Pupil).ResetPlace();
            }
            S(Head, Slot.Pupil).Blob(new Vector3(0f, 0.088f, 0.080f), new Vector3(0.009f, 0.018f, 0.011f), 0f, 0, 5, 7);
            S(Head, Slot.Pupil).Blob(new Vector3(0f, 0.036f, 0.064f), new Vector3(0.037f, 0.052f, 0.020f), 0.10f, 2, 8, 12);
            S(Jaw, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(-0.052f, 0f, 0f), new Vector3(-0.042f, -0.054f, 0.044f), new Vector3(0f, -0.076f, 0.070f), new Vector3(0.042f, -0.054f, 0.044f), new Vector3(0.052f, 0f, 0f)), Curve.Radii(9, V(0.014f, 0.014f), V(0.017f, 0.014f), V(0.014f, 0.014f)), Vector3.up, 8, 3f);
            for (int f = 0; f < 3; f++)
            {
                Part flame = Flames[f] = Add("Sprite flame " + (f + 1), Head, new Vector3(0f, 0.16f, -0.01f));
                for (int i = 0; i < 6; i++)
                {
                    float a = (i * 3 + f) * 0.349f, reach = 0.062f, high = 0.21f + (i * 5 + f * 3) % 7 * 0.028f;
                    var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) - 0.22f);
                    S(flame, Slot.Sprite).Tube(Curve.Through(9, out_ * reach, out_ * (reach + 0.042f) + Vector3.up * high * 0.4f, out_ * 0.06f + Vector3.up * high * 0.72f, out_ * 0.088f + Vector3.up * high), Curve.Taper(9, 0.032f, 0.003f), 7);
                }
            }

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Arms[i] = Add("Sprite arm", Chest, new Vector3(s * 0.118f, 0.20f, 0f));
                Forearms[i] = Add("Sprite forearm", Arms[i], new Vector3(s * 0.014f, -0.21f, 0f));
                S(Arms[i], Slot.Sprite).Sweep(Curve.Through(7, Vector3.zero, new Vector3(s * 0.012f, -0.105f, 0f), new Vector3(s * 0.014f, -0.21f, 0f)), Curve.Radii(7, V(0.036f, 0.034f), V(0.028f, 0.026f), V(0.022f, 0.022f)), Vector3.forward, 9, 3f);
                S(Forearms[i], Slot.Sprite).Sweep(Curve.Through(8, Vector3.zero, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.22f, 0f)), Curve.Radii(8, V(0.024f, 0.024f), V(0.027f, 0.024f), V(0.023f, 0.016f)), Vector3.forward, 9, 3f);
                for (int f = 0; f < 5; f++)
                {
                    float z = (f - 2f) * 0.013f;
                    S(Forearms[i], Slot.Sprite).Tube(Curve.Through(6, new Vector3(0f, -0.21f, z), new Vector3(s * 0.005f, -0.27f, z * 2.1f), new Vector3(-s * 0.026f, -0.32f, z * 2.4f)), Curve.Taper(6, 0.0095f, 0.0025f), 6);
                }
            }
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
                // Hands flat at its sides, facing dead forward, flames completely frozen.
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
                // Paces slowly inside the cage and keeps looking up toward the sky.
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

            // Spiteful: throws itself hard at the bars, jaw wide, eyes locked forward watching the hunter.
            float surge = 0.55f + 0.45f * Mathf.Clamp01(Mathf.Sin(time * 2.8f) + 0.5f * Mathf.Sin(time * 5.7f + 1.2f));
            float slam = Mathf.Abs(Mathf.Sin(time * 10.5f)) * surge;
            Root.Position = home + new Vector3(Mathf.Sin(time * 3.1f) * 0.04f * paceScale, 0.02f + slam * 0.03f, (0.09f + surge * 0.08f + slam * 0.04f)) * size;
            Root.Euler = new Vector3(17f + slam * 6f, Mathf.Sin(time * 1.9f) * 5f, Mathf.Sin(time * 8.3f) * 5f);
            Chest.Euler = new Vector3(11f + slam * 8f, Mathf.Sin(time * 4.5f) * 6f, 0f);
            // Head stays locked dead ahead watching the hunter through the bars.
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
        public FreeSprite(float size) => Body = new SpriteBody(this, Add("Freed sprite", null, Vector3.zero), Vector3.zero, size);
    }
}
