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

        /// <summary>
        /// The space around a sound: slow echoes that lose their brightness at every turn, as if the marsh were a flooded crypt.
        /// </summary>
        static float[] Drown(float[] dry, float tail, float amount, float dark = 420f)
        {
            float[] made = Make(dry.Length / (float)Rate + tail);
            dry.CopyTo(made, 0);
            // Lengths that share no rhythm, so the echoes blur instead of ticking.
            foreach (float delay in new[] { 0.0613f, 0.0871f, 0.1127f, 0.1493f })
            {
                var line = new float[(int)(delay * Rate)];
                float back = Mathf.Pow(10f, -2.2f * delay / tail), keep = 1f - Mathf.Exp(-2f * Mathf.PI * dark / Rate), low = 0f, lower = 0f;
                for (int i = 0; i < made.Length; i++)
                {
                    int at = i % line.Length;
                    low += (line[at] - low) * keep;
                    lower += (low - lower) * keep;
                    line[at] = (i < dry.Length ? dry[i] : 0f) + lower * back;
                    made[i] += lower * amount;
                }
            }
            return made;
        }

        /// <summary>Something large and far down answering: a sinking tone whose second voice is slightly wrong.</summary>
        static void Moan(float[] into, float start, float length, float from, float to, float gain)
        {
            float phase = 0f;
            int first = (int)(start * Rate), count = Mathf.Min(into.Length - first, (int)(length * Rate));
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)count, swell = Mathf.Sin(Mathf.PI * Mathf.Sqrt(t));
                phase += 2f * Mathf.PI * Mathf.Lerp(from, to, t) / Rate;
                into[first + i] += (Mathf.Sin(phase) + 0.6f * Mathf.Sin(phase * 1.06f) + 0.45f * Mathf.Sin(phase * 2.03f) + 0.25f * Mathf.Sin(phase * 3.1f)) * swell * swell * gain;
            }
        }

        /// <summary>Ankle deep: a heavy foot on drowned ground, and drops that fall a long way.</summary>
        public static float[] ShallowStep(int seed)
        {
            var rng = new Rng(100 + seed);
            float[] made = Make(0.5f);
            Thud(made, 0f, rng.Range(82f, 94f), 70f, 0.17f, 0.75f);
            Wash(made, rng, 0f, 0.008f, 0.2f, 1700f, 260f, 0.75f);
            Bubbles(made, rng, 5, 0.06f, 0.4f, 240f, 620f, 0.2f);
            return Finish(Drown(made, 0.9f, 0.3f, 600f));
        }

        /// <summary>Knee to waist: the leg pushes in, and the water closes over the hole it leaves.</summary>
        public static float[] WadeStep(int seed)
        {
            var rng = new Rng(200 + seed);
            float[] made = Make(0.85f);
            Thud(made, 0.03f, rng.Range(60f, 68f), 40f, 0.3f, 0.6f);
            Wash(made, rng, 0f, 0.07f, 0.34f, 720f, 150f, 0.9f);
            Wash(made, rng, 0.26f + rng.Next() * 0.06f, 0.1f, 0.34f, 480f, 130f, 0.5f);
            Bubbles(made, rng, 11, 0.08f, 0.6f, 120f, 380f, 0.3f);
            return Finish(Drown(made, 1.1f, 0.32f));
        }

        /// <summary>Chest deep: a slow black surge, with something under it that is not the hunter.</summary>
        public static float[] DeepStep(int seed)
        {
            var rng = new Rng(300 + seed);
            float[] made = Make(1.2f);
            Wash(made, rng, 0f, 0.2f, 0.6f, 270f, 85f, 0.9f);
            Moan(made, 0.05f, 1.1f, rng.Range(80f, 92f), rng.Range(48f, 56f), 0.3f);
            Bubbles(made, rng, 9, 0.15f, 0.85f, 75f, 210f, 0.35f);
            return Finish(Drown(made, 1.4f, 0.36f, 300f));
        }

        /// <summary>One arm coming over and pulling the water back.</summary>
        public static float[] Stroke(int seed)
        {
            var rng = new Rng(800 + seed);
            float[] made = Make(0.75f);
            Thud(made, 0f, 72f, 60f, 0.2f, 0.55f);
            Wash(made, rng, 0f, 0.02f, 0.4f, 1100f, 140f, 0.9f);
            Bubbles(made, rng, 8, 0.08f, 0.5f, 130f, 420f, 0.25f);
            return Finish(Drown(made, 0.9f, 0.3f));
        }

        /// <summary>Going under: the surface shuts, and everything sinks in pitch.</summary>
        public static float[] Plunge()
        {
            var rng = new Rng(810);
            float[] made = Make(1.6f);
            Thud(made, 0f, 44f, 80f, 0.5f, 0.8f);
            Wash(made, rng, 0f, 0.02f, 0.7f, 1300f, 90f, 0.9f);
            Moan(made, 0.15f, 1.4f, 96f, 41f, 0.35f);
            Bubbles(made, rng, 22, 0.1f, 1.2f, 90f, 420f, 0.25f);
            return Finish(Drown(made, 1.6f, 0.36f, 320f));
        }

        /// <summary>A body or a tail hitting deep water, and the weight of it coming down again.</summary>
        public static float[] Splash(int seed)
        {
            var rng = new Rng(400 + seed);
            float[] made = Make(2f);
            Thud(made, 0f, 46f, 95f, 0.55f, 0.9f);
            Wash(made, rng, 0f, 0.012f, 0.65f, 3200f, 150f, 1f);
            Wash(made, rng, 0.3f, 0.2f, 1f, 1100f, 220f, 0.5f);
            Bubbles(made, rng, 45, 0.1f, 1.5f, 90f, 700f, 0.2f);
            return Finish(Drown(made, 2f, 0.34f));
        }

        /// <summary>One small thing going in, and how far down it goes.</summary>
        public static float[] Plop(int seed)
        {
            var rng = new Rng(500 + seed);
            float[] made = Make(0.6f);
            Bubbles(made, rng, 1, 0.012f, 0.012f, 170f, 215f, 1f);
            Bubbles(made, rng, 4, 0.08f, 0.4f, 200f, 480f, 0.3f);
            Wash(made, rng, 0f, 0.006f, 0.09f, 1500f, 300f, 0.4f);
            return Finish(Drown(made, 1.3f, 0.4f, 500f));
        }

        /// <summary>Slow water moving against something. Quiet enough to doubt.</summary>
        public static float[] Lap(int seed)
        {
            var rng = new Rng(600 + seed);
            float[] made = Make(1.1f);
            Wash(made, rng, 0f, 0.28f, 0.45f, 380f, 110f, 0.7f);
            Bubbles(made, rng, 6, 0.2f, 0.8f, 100f, 300f, 0.4f);
            return Finish(Drown(made, 1.1f, 0.36f));
        }

        /// <summary>What deep water sounds like when nothing moves in it. Eight seconds, and it loops without a seam.</summary>
        public static float[] Undertow()
        {
            const int seconds = 8;
            var rng = new Rng(820);
            float[] made = Make(seconds), noise = Make(seconds);
            for (int i = 0; i < noise.Length; i++) noise[i] = rng.Signed();
            float low = 0f, lower = 0f;
            // The first lap only settles the filter, so the end meets the beginning.
            for (int i = 0; i < noise.Length * 2; i++)
            {
                float t = i % noise.Length / (float)Rate, breath = 0.5f - 0.5f * Mathf.Cos(2f * Mathf.PI * t / 4f), keep = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Lerp(70f, 170f, breath) / Rate);
                low += (noise[i % noise.Length] - low) * keep;
                lower += (low - lower) * keep;
                if (i < noise.Length) continue;
                // Whole numbers of turns in the loop. Each pair sits an eighth of a hertz or more apart, so it slowly beats.
                float Tone(float hertz) => Mathf.Sin(2f * Mathf.PI * hertz * t);
                float drone = Tone(41f) + Tone(41.25f) + 0.7f * (Tone(82.5f) + Tone(83.125f)) + 0.4f * (Tone(116.5f) + Tone(117.25f));
                made[i - noise.Length] = lower * (4f + 6f * breath) + drone * 0.09f;
            }
            float most = 0.0001f;
            foreach (float sample in made) most = Mathf.Max(most, Mathf.Abs(sample));
            for (int i = 0; i < made.Length; i++) made[i] *= Peak / most;
            return made;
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
