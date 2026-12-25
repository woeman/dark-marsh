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
            S(Root, Slot.Sprite).Sweep(Curve.Through(12, new Vector3(0f, 0.17f, 0f), new Vector3(0f, 0.04f, 0.01f), new Vector3(0.02f, -0.14f, -0.02f), new Vector3(-0.04f, -0.32f, 0.03f), new Vector3(0.05f, -0.5f, -0.02f)),
                Curve.Radii(12, V(0.055f, 0.045f), V(0.07f, 0.055f), V(0.085f, 0.075f), V(0.05f, 0.05f), V(0.004f, 0.004f)), Vector3.right, 12, 3f);
            for (int i = 0; i < 9; i++)
            {
                float a = i * 0.698f, wide = 0.05f + (i % 3) * 0.02f;
                var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                S(Root, Slot.Sprite).Tube(Curve.Through(8, out_ * 0.045f, out_ * (wide + 0.06f) + Vector3.down * 0.16f, out_ * wide + Vector3.down * (0.3f + i % 4 * 0.05f)), Curve.Taper(8, 0.03f, 0.003f), 7);
            }
            S(chest, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.1f, 0.012f), new Vector3(0f, 0.18f, 0f), new Vector3(0f, 0.27f, 0.005f)), Curve.Radii(9, V(0.055f, 0.042f), V(0.088f, 0.062f), V(0.095f, 0.05f), V(0.026f, 0.026f)), Vector3.right, 14, 3f);
            // Ribs show through as darker lines.
            for (int s = -1; s <= 1; s += 2)
                for (int k = 0; k < 4; k++)
                    S(chest, Slot.Furnace).Tube(Curve.Through(6, new Vector3(s * 0.012f, 0.16f - k * 0.032f, 0.066f), new Vector3(s * 0.055f, 0.152f - k * 0.034f, 0.055f), new Vector3(s * 0.088f, 0.166f - k * 0.034f, 0.01f)), Curve.Taper(6, 0.006f, 0.004f), 5);

            // Head: long skull, black hollow eyes, a mouth that never closes.
            S(head, Slot.Sprite).Sweep(Curve.Through(10, new Vector3(0f, 0.045f, 0.012f), new Vector3(0f, 0.1f, 0.008f), new Vector3(0f, 0.16f, 0f), new Vector3(0f, 0.215f, -0.01f)), Curve.Radii(10, V(0.044f, 0.05f), V(0.066f, 0.068f), V(0.07f, 0.072f), V(0.02f, 0.02f)), Vector3.right, 16, 3f);
            for (int s = -1; s <= 1; s += 2)
                S(head, Slot.Pupil).Blob(new Vector3(s * 0.029f, 0.128f, 0.062f), new Vector3(0.017f, 0.021f, 0.014f), 0f, 0, 8, 12);
            S(head, Slot.Pupil).Blob(new Vector3(0f, 0.034f, 0.047f), new Vector3(0.027f, 0.043f, 0.013f), 0f, 0, 9, 12);
            S(jaw, Slot.Sprite).Sweep(Curve.Through(9, new Vector3(-0.044f, 0f, 0f), new Vector3(-0.034f, -0.045f, 0.035f), new Vector3(0f, -0.062f, 0.055f), new Vector3(0.034f, -0.045f, 0.035f), new Vector3(0.044f, 0f, 0f)), Curve.Radii(9, V(0.012f, 0.012f), V(0.014f, 0.012f), V(0.012f, 0.012f)), Vector3.up, 8, 3f);
            for (int f = 0; f < 3; f++)
            {
                Part flame = flames[f] = Add("Sprite flame " + (f + 1), head, new Vector3(0f, 0.15f, -0.01f));
                for (int i = 0; i < 6; i++)
                {
                    float a = (i * 3 + f) * 0.349f, reach = 0.05f, high = 0.17f + (i * 5 + f * 3) % 7 * 0.024f;
                    var out_ = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a) - 0.25f);
                    S(flame, Slot.Sprite).Tube(Curve.Through(9, out_ * reach, out_ * (reach + 0.035f) + Vector3.up * high * 0.4f, out_ * 0.05f + Vector3.up * high * 0.72f, out_ * 0.075f + Vector3.up * high), Curve.Taper(9, 0.026f, 0.002f), 7);
                }
            }

            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                arms[i] = Add("Sprite arm", chest, new Vector3(s * 0.092f, 0.19f, 0f));
                forearms[i] = Add("Sprite forearm", arms[i], new Vector3(s * 0.012f, -0.2f, 0f));
                S(arms[i], Slot.Sprite).Sweep(Curve.Through(7, Vector3.zero, new Vector3(s * 0.01f, -0.1f, 0f), new Vector3(s * 0.012f, -0.2f, 0f)), Curve.Radii(7, V(0.028f, 0.026f), V(0.021f, 0.02f), V(0.016f, 0.016f)), Vector3.forward, 9, 3f);
                S(forearms[i], Slot.Sprite).Sweep(Curve.Through(8, Vector3.zero, new Vector3(0f, -0.09f, 0f), new Vector3(0f, -0.21f, 0f)), Curve.Radii(8, V(0.017f, 0.017f), V(0.02f, 0.018f), V(0.017f, 0.012f)), Vector3.forward, 9, 3f);
                for (int f = 0; f < 5; f++)
                {
                    float z = (f - 2f) * 0.0105f;
                    S(forearms[i], Slot.Sprite).Tube(Curve.Through(6, new Vector3(0f, -0.2f, z), new Vector3(s * 0.004f, -0.25f, z * 2f), new Vector3(-s * 0.02f, -0.295f, z * 2.3f)), Curve.Taper(6, 0.0075f, 0.002f), 6);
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
