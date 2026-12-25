using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The fire sprite locked inside every machine: a thin burning figure with black eyes and a screaming mouth, about 1 unit tall.
    /// Its parts are added to the machine that holds it, so one design serves every size.
    /// </summary>
    public sealed class SpriteBody
    {
        public readonly Part Root;
        readonly Part chest, head, jaw;
        readonly Part[] arms = new Part[2], forearms = new Part[2], flames = new Part[3];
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
            chest = Add("Sprite chest", Root, new Vector3(0f, 0.12f, 0f));
            head = Add("Sprite head", chest, new Vector3(0f, 0.24f, 0.015f));
            jaw = Add("Sprite jaw", head, new Vector3(0f, 0.055f, 0.01f));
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
            S(chest, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.1f, 0.015f), new Vector3(0f, 0.19f, 0f), new Vector3(0f, 0.28f, 0.006f)), Curve.Radii(9, V(0.068f, 0.052f), V(0.112f, 0.076f), V(0.122f, 0.062f), V(0.034f, 0.034f)), Vector3.right, 14, 3f);
            // Ribs show through as darker lines.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                    S(chest, Slot.Furnace).Tube(Curve.Through(6, new Vector3(s * 0.014f, 0.17f - k * 0.034f, 0.078f), new Vector3(s * 0.068f, 0.162f - k * 0.036f, 0.066f), new Vector3(s * 0.108f, 0.176f - k * 0.036f, 0.012f)), Curve.Taper(6, 0.008f, 0.005f), 5);

            // Head: gaunt agonized burning skull with pitch-black hollowed eye sockets and a wide screaming maw.
            S(head, Slot.Sprite).Sweep(Curve.Through(10, new Vector3(0f, 0.045f, 0.014f), new Vector3(0f, 0.105f, 0.01f), new Vector3(0f, 0.175f, 0f), new Vector3(0f, 0.235f, -0.015f)), Curve.Radii(10, V(0.048f, 0.056f), V(0.080f, 0.082f), V(0.082f, 0.088f), V(0.022f, 0.022f)), Vector3.right, 16, 3f);
            for (int s = -1; s <= 1; s += 2)
            {
                // Deep pitch-black hollowed skull eye sockets angled slightly inward so they read sharply against the burning face!
                S(head, Slot.Pupil).Place(new Vector3(s * 0.036f, 0.130f, 0.076f), new Vector3(0f, s * 14f, -s * 14f))
                    .Blob(Vector3.zero, new Vector3(0.024f, 0.028f, 0.016f), 0.08f, 5 + (int)s, 7, 10);
                S(head, Slot.Pupil).ResetPlace();
            }
            S(head, Slot.Pupil).Blob(new Vector3(0f, 0.088f, 0.080f), new Vector3(0.009f, 0.018f, 0.011f), 0f, 0, 5, 7);
            S(head, Slot.Pupil).Blob(new Vector3(0f, 0.036f, 0.064f), new Vector3(0.037f, 0.052f, 0.020f), 0.10f, 2, 8, 12);
            S(jaw, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(-0.052f, 0f, 0f), new Vector3(-0.042f, -0.054f, 0.044f), new Vector3(0f, -0.076f, 0.070f), new Vector3(0.042f, -0.054f, 0.044f), new Vector3(0.052f, 0f, 0f)), Curve.Radii(9, V(0.014f, 0.014f), V(0.017f, 0.014f), V(0.014f, 0.014f)), Vector3.up, 8, 3f);
            for (int f = 0; f < 3; f++)
            {
                Part flame = flames[f] = Add("Sprite flame " + (f + 1), head, new Vector3(0f, 0.16f, -0.01f));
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
                arms[i] = Add("Sprite arm", chest, new Vector3(s * 0.118f, 0.20f, 0f));
                forearms[i] = Add("Sprite forearm", arms[i], new Vector3(s * 0.014f, -0.21f, 0f));
                S(arms[i], Slot.Sprite).Sweep(Curve.Through(7, Vector3.zero, new Vector3(s * 0.012f, -0.105f, 0f), new Vector3(s * 0.014f, -0.21f, 0f)), Curve.Radii(7, V(0.036f, 0.034f), V(0.028f, 0.026f), V(0.022f, 0.022f)), Vector3.forward, 9, 3f);
                S(forearms[i], Slot.Sprite).Sweep(Curve.Through(8, Vector3.zero, new Vector3(0f, -0.1f, 0f), new Vector3(0f, -0.22f, 0f)), Curve.Radii(8, V(0.024f, 0.024f), V(0.027f, 0.024f), V(0.023f, 0.016f)), Vector3.forward, 9, 3f);
                for (int f = 0; f < 5; f++)
                {
                    float z = (f - 2f) * 0.013f;
                    S(forearms[i], Slot.Sprite).Tube(Curve.Through(6, new Vector3(0f, -0.21f, z), new Vector3(s * 0.005f, -0.27f, z * 2.1f), new Vector3(-s * 0.026f, -0.32f, z * 2.4f)), Curve.Taper(6, 0.0095f, 0.0025f), 6);
                }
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
            chest.Euler = new Vector3(6f + jolt * 9f - pose.Free * 16f, Mathf.Sin(t * 3.1f) * 9f, 0f);
            head.Euler = new Vector3(-6f - rush * 16f + jolt * 10f - pose.Free * 24f, Mathf.Sin(t * 2.4f + 0.7f) * 22f * (1f - rush * 0.7f), Mathf.Sin(t * 5.3f) * 9f * rush);
            jaw.Euler = new Vector3(10f + rush * 22f + pose.Free * 8f, 0f, 0f);
            for (int f = 0; f < 3; f++) flames[f].Euler = new Vector3(Mathf.Sin(t * (6f + f) + f * 2f) * 13f - 8f, 0f, Mathf.Sin(t * (7.3f - f) + f) * 15f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, pound = Mathf.Max(0f, Mathf.Sin(t * 8.5f + i * Mathf.PI)) * rush;
                // Hands on the bars at chest height, or flung wide once it is out.
                arms[i].Euler = Vector3.Lerp(new Vector3(-62f - rush * 28f - pound * 26f, 0f, s * (20f - rush * 6f)), new Vector3(-20f + Mathf.Sin(t * 5f + i) * 10f, 0f, s * 118f), pose.Free);
                forearms[i].Euler = Vector3.Lerp(new Vector3(-34f + rush * 16f + pound * 30f, 0f, -s * 6f), new Vector3(-12f, 0f, s * 14f), pose.Free);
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
