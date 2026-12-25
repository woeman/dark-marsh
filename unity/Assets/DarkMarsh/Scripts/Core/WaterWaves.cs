using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Synthesised water, as plain samples so tools can check them outside Unity. Splashing is noise that darkens as it
    /// settles, and the wetness comes from small bubbles: short tones that rise as each one nears the surface.
    /// </summary>
    public static class WaterWaves
    {
        public const int Rate = 44100;

        /// <summary>Loudest sample of every sound here, so callers only set the mix.</summary>
        const float Peak = 0.85f;

        static float[] Make(float seconds) => new float[(int)(seconds * Rate)];

        /// <summary>Noise through a falling low-pass, with a soft start and a dying end. Cutoffs are in hertz.</summary>
        static void Wash(float[] into, Rng rng, float start, float rise, float fall, float bright, float dark, float gain, float thin = 0f)
        {
            float low = 0f, lower = 0f, slow = 0f;
            for (int i = (int)(start * Rate); i < into.Length; i++)
            {
                float t = i / (float)Rate - start, cutoff = Mathf.Lerp(dark, bright, Mathf.Exp(-t * 2.5f / fall));
                float keep = 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / Rate);
                low += (rng.Signed() - low) * keep;
                lower += (low - lower) * keep;
                // Taking away the slowest part leaves the thin slap of shallow water.
                slow += (lower - slow) * thin;
                float envelope = Mathf.Clamp01(t / rise) * Mathf.Exp(-Mathf.Max(0f, t - rise) * 3f / fall);
                // A darker noise is also a quieter one, so it is lifted to match.
                into[i] += (thin > 0f ? lower - slow : lower) * envelope * gain * Mathf.Sqrt(Rate / (2f * cutoff)) * 0.4f;
            }
        }

        static void Bubbles(float[] into, Rng rng, int count, float from, float to, float low, float high, float gain)
        {
            for (int n = 0; n < count; n++)
            {
                float start = Mathf.Lerp(from, to, Mathf.Pow(rng.Next(), 1.4f)), pitch = low * Mathf.Pow(high / low, rng.Next()), loud = gain * rng.Range(0.3f, 1f);
                // Big bubbles ring longer.
                float decay = 0.13f * pitch + 0.0011f * Mathf.Pow(pitch, 1.5f), climb = rng.Range(0.5f, 2.6f), phase = 0f;
                int first = (int)(start * Rate), last = Mathf.Min(into.Length, first + (int)(7f / decay * Rate));
                for (int i = first; i < last; i++)
                {
                    float t = (i - first) / (float)Rate;
                    phase += 2f * Mathf.PI * pitch * (1f + climb * decay * 0.12f * t) / Rate;
                    into[i] += Mathf.Sin(phase) * Mathf.Exp(-t * decay) * Mathf.Clamp01(t * 900f) * loud;
                }
            }
        }

        static void Thud(float[] into, float start, float pitch, float drop, float fall, float gain)
        {
            float phase = 0f;
            for (int i = (int)(start * Rate); i < into.Length; i++)
            {
                float t = i / (float)Rate - start;
                phase += 2f * Mathf.PI * (pitch + drop * Mathf.Exp(-t * 18f)) / Rate;
                into[i] += Mathf.Sin(phase) * Mathf.Clamp01(t * 300f) * Mathf.Exp(-t * 3f / fall) * gain;
            }
        }

        static float[] Finish(float[] made)
        {
            float most = 0.0001f;
            foreach (float sample in made) most = Mathf.Max(most, Mathf.Abs(sample));
            int tail = Rate / 50;
            for (int i = 0; i < made.Length; i++) made[i] *= Peak / most * Mathf.Clamp01((made.Length - 1 - i) / (float)tail);
            return made;
        }

        /// <summary>Ankle deep: a flat slap and a few bright drops.</summary>
        public static float[] ShallowStep(int seed)
        {
            var rng = new Rng(100 + seed);
            float[] made = Make(0.42f);
            Wash(made, rng, 0f, 0.004f, 0.11f, 7000f, 1800f, 0.8f, 0.09f);
            Wash(made, rng, 0.07f + rng.Next() * 0.03f, 0.02f, 0.16f, 4200f, 1500f, 0.3f, 0.09f);
            Bubbles(made, rng, 9, 0.03f, 0.3f, 1100f, 3200f, 0.2f);
            return Finish(made);
        }

        /// <summary>Knee to waist: the leg pushes in, water closes behind it.</summary>
        public static float[] WadeStep(int seed)
        {
            var rng = new Rng(200 + seed);
            float[] made = Make(0.75f);
            Wash(made, rng, 0f, 0.05f, 0.26f, 2300f, 500f, 0.8f, 0.012f);
            Wash(made, rng, 0.2f + rng.Next() * 0.06f, 0.07f, 0.3f, 1500f, 420f, 0.5f, 0.012f);
            Bubbles(made, rng, 16, 0.05f, 0.5f, 420f, 1300f, 0.28f);
            return Finish(made);
        }

        /// <summary>Chest deep: a slow heavy surge, more felt than heard.</summary>
        public static float[] DeepStep(int seed)
        {
            var rng = new Rng(300 + seed);
            float[] made = Make(1.05f);
            Wash(made, rng, 0f, 0.16f, 0.5f, 620f, 170f, 0.9f);
            Bubbles(made, rng, 12, 0.12f, 0.75f, 170f, 520f, 0.3f);
            return Finish(made);
        }

        /// <summary>A body or a tail hitting deep water, and the spray coming down after it.</summary>
        public static float[] Splash(int seed)
        {
            var rng = new Rng(400 + seed);
            float[] made = Make(1.9f);
            Thud(made, 0f, 58f, 70f, 0.2f, 0.28f);
            Wash(made, rng, 0f, 0.012f, 0.5f, 6000f, 500f, 1f);
            Wash(made, rng, 0.28f, 0.16f, 0.9f, 5200f, 1700f, 0.32f, 0.05f);
            Bubbles(made, rng, 60, 0.1f, 1.45f, 260f, 2400f, 0.2f);
            return Finish(made);
        }

        /// <summary>One small thing going in: an arrow, or an eye going under.</summary>
        public static float[] Plop(int seed)
        {
            var rng = new Rng(500 + seed);
            float[] made = Make(0.4f);
            Bubbles(made, rng, 1, 0.012f, 0.012f, 420f, 520f, 1f);
            Bubbles(made, rng, 5, 0.05f, 0.25f, 800f, 2100f, 0.3f);
            Wash(made, rng, 0f, 0.003f, 0.05f, 6000f, 2500f, 0.35f, 0.09f);
            return Finish(made);
        }

        /// <summary>Small waves touching something. Quiet enough to doubt.</summary>
        public static float[] Lap(int seed)
        {
            var rng = new Rng(600 + seed);
            float[] made = Make(0.9f);
            Wash(made, rng, 0f, 0.2f, 0.35f, 1100f, 320f, 0.6f, 0.008f);
            Bubbles(made, rng, 7, 0.15f, 0.65f, 300f, 900f, 0.4f);
            return Finish(made);
        }

        /// <summary>The crocodile, sure of you: slow beats too low to place, that shake the water.</summary>
        public static float[] Bellow()
        {
            var rng = new Rng(701);
            float[] made = Make(3f);
            float rough = 0f, phase = 0f;
            for (int i = 0; i < made.Length; i++)
            {
                float t = i / (float)Rate, envelope = Mathf.Clamp01(t * 2f) * Mathf.Clamp01((3f - t) * 1.1f), pitch = 39f - 5f * t;
                phase += 2f * Mathf.PI * pitch / Rate;
                rough += (rng.Signed() - rough) * 0.02f;
                float beat = Mathf.Pow(0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 11f * t), 2f), sum = 0f;
                // Small speakers lose the lowest tone, so its overtones carry it.
                for (int h = 1; h <= 10; h++) sum += Mathf.Sin(phase * h + h * h) / Mathf.Pow(h, 0.3f);
                made[i] = (sum * 0.5f + rough * 3f) * envelope * Mathf.Lerp(0.25f, 1f, beat);
            }
            return Finish(made);
        }

        /// <summary>The breath before the lunge. It swells until the moment it comes.</summary>
        public static float[] Hiss(float seconds)
        {
            var rng = new Rng(702);
            float[] made = Make(seconds);
            float low = 0f, slow = 0f, growl = 0f;
            for (int i = 0; i < made.Length; i++)
            {
                float t = i / (float)made.Length, s = i / (float)Rate;
                low += (rng.Signed() - low) * Mathf.Lerp(0.1f, 0.4f, t);
                slow += (low - slow) * 0.05f;
                growl += 2f * Mathf.PI * Mathf.Lerp(44f, 71f, t) / Rate;
                float rattle = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (24f + 14f * t) * s);
                made[i] = ((low - slow) * rattle * 0.8f + (Mathf.Sin(growl) + 0.6f * Mathf.Sin(growl * 2f) + 0.4f * Mathf.Sin(growl * 3f)) * 0.25f) * t * Mathf.Sqrt(t) * Mathf.Clamp01((1f - t) * 25f);
            }
            return Finish(made);
        }

        /// <summary>The jaws closing: bone on bone, with weight behind it.</summary>
        public static float[] Snap()
        {
            var rng = new Rng(703);
            float[] made = Make(0.55f);
            Thud(made, 0f, 62f, 190f, 0.16f, 1f);
            for (int i = 0; i < made.Length; i++)
            {
                float t = i / (float)Rate;
                made[i] += (rng.Signed() * Mathf.Exp(-t * 170f) * 0.9f + (Mathf.Sin(t * 2f * Mathf.PI * 780f) + 0.6f * Mathf.Sin(t * 2f * Mathf.PI * 1270f)) * Mathf.Exp(-t * 75f) * 0.45f) * Mathf.Clamp01(t * 1500f);
            }
            return Finish(made);
        }
    }
}
