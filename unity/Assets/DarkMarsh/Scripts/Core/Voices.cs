using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The machines' voices as plain sums: mono samples at 44.1 kHz, made once when Play starts. Nothing here is in tune.
    /// Partials miss each other by a hair so they beat, and the throats have the wrong lengths. Loops join without a seam.
    /// </summary>
    public static class Voices
    {
        public const int Rate = 44100;
        /// <summary>Footfalls per second at which <see cref="CrawlerTicks"/> was made, so it can be played in time with the legs.</summary>
        public const float CrawlerStepsPerSecond = 2.65f;

        const int TableSize = 4096;
        static readonly float[] Pure = Wave(1f);

        /// <summary>One turn of a tone with the given harmonics, to be read instead of adding sines for every sample.</summary>
        static float[] Wave(params float[] harmonics)
        {
            var wave = new float[TableSize + 2];
            for (int i = 0; i < wave.Length; i++)
                for (int h = 0; h < harmonics.Length; h++) if (harmonics[h] != 0f) wave[i] += harmonics[h] * Mathf.Sin(i % TableSize * (h + 1) % TableSize * 2f * Mathf.PI / TableSize);
            return wave;
        }

        static float Read(float[] wave, double turns)
        {
            double at = (turns - (long)turns) * TableSize;
            if (at < 0.0) at += TableSize;
            int i = (int)at;
            float here = wave[i];
            return here + (wave[i + 1] - here) * (float)(at - i);
        }

        /// <summary>A sine by turns instead of radians.</summary>
        static float Sine(double turns) => Read(Pure, turns);

        static int Samples(float seconds) => (int)(seconds * Rate);

        static float Smooth(float from, float to, float t) { t = Mathf.Clamp01((t - from) / (to - from)); return t * t * (3f - 2f * t); }

        /// <summary>Rises over the first part of a stretch of time, holds, and falls over the last part.</summary>
        static float Swell(float t, float from, float to, float rise, float fall) => Smooth(from, from + rise, t) * (1f - Smooth(to - fall, to, t));

        /// <summary>A two-pole resonator: noise or pulses go in, a ringing tone or a vowel comes out.</summary>
        struct Band
        {
            float a, b, gain, y1, y2, x1, x2;

            public Band(float tone, float width) { a = b = gain = y1 = y2 = x1 = x2 = 0f; Tune(tone, width); }

            /// <summary>Peak gain is 1 whatever the width.</summary>
            public void Tune(float tone, float width)
            {
                float r = Mathf.Exp(-Mathf.PI * width / Rate);
                a = 2f * r * Sine(tone / Rate + 0.25);
                b = r * r;
                gain = (1f - b) * 0.5f;
            }

            public float Step(float x)
            {
                float y = gain * (x - x2) + a * y1 - b * y2;
                x2 = x1; x1 = x;
                y2 = y1; y1 = y;
                return y;
            }
        }

        /// <summary>Adds one struck partial that rings and dies. A decay of 0 holds it for ever.</summary>
        static void Ring(float[] into, float start, float tone, float level, float decay, float phase = 0f, bool wrap = false)
        {
            int n = into.Length, from = Samples(start);
            // Quieter than a thousandth is as good as over.
            int count = decay <= 0f ? n - from : Samples(7f / decay);
            if (!wrap) count = Mathf.Min(count, n - from);
            double w = 2.0 * Math.PI * tone / Rate, r = Math.Exp(-decay / Rate), k = 2.0 * r * Math.Cos(w), rr = r * r;
            double y1 = level * Math.Sin(phase - w) / r, y2 = level * Math.Sin(phase - 2.0 * w) / rr;
            for (int i = 0, at = from % n; i < count; i++)
            {
                double y = k * y1 - rr * y2;
                into[at] += (float)y;
                y2 = y1; y1 = y;
                if (++at == n) at = 0;
            }
        }

        /// <summary>A thump whose pitch falls as it lands.</summary>
        static void Thump(float[] into, float start, float low, float drop, float speed, float level, float decay, bool wrap = false)
        {
            int n = into.Length, from = Samples(start), count = Samples(7f / decay);
            if (!wrap) count = Mathf.Min(count, n - from);
            double turns = 0.0;
            float fallen = 1f, loud = level, fall = Mathf.Exp(-speed / Rate), die = Mathf.Exp(-decay / Rate);
            for (int i = 0, at = from % n; i < count; i++)
            {
                turns += (low + drop * fallen) / Rate;
                into[at] += Sine(turns) * loud * Mathf.Min(1f, i / 90f);
                fallen *= fall; loud *= die;
                if (++at == n) at = 0;
            }
        }

        /// <summary>A short burst of grit through one resonator: a crack, a click or a pebble.</summary>
        static void Crack(float[] into, Rng rng, float start, float tone, float width, float level, float decay, bool wrap = false)
        {
            int n = into.Length, from = Samples(start), count = Samples(6f / decay);
            if (!wrap) count = Mathf.Min(count, n - from);
            var band = new Band(tone, width);
            float loud = level * 6f, die = Mathf.Exp(-decay / Rate);
            for (int i = 0, at = from % n; i < count; i++)
            {
                into[at] += band.Step(rng.Signed() * loud) * Mathf.Min(1f, i / 24f);
                loud *= die;
                if (++at == n) at = 0;
            }
        }

        /// <summary>White noise that has already gone round once, so filters fed from it can be settled before the loop starts.</summary>
        static float[] Grit(int length, int seed)
        {
            var rng = new Rng(seed);
            var noise = new float[length];
            for (int i = 0; i < length; i++) noise[i] = rng.Signed();
            return noise;
        }

        /// <summary>Uneven slow movement from 0 to 1 that repeats after <paramref name="period"/> steps.</summary>
        static float Drift(float at, int period, int seed) => Noise.Tiling(at, 0.5f, period, seed);

        /// <summary>Filters need this long to forget how they started.</summary>
        const int Settle = Rate / 4;

        /// <summary>Takes out any offset, softens the peaks and sets the level.</summary>
        static float[] Finish(float[] s, float peak, bool loop, float drive = 1.4f)
        {
            int n = s.Length;
            // A gentle cut below 18 Hz. A loop runs it once round first so that its ends still meet.
            float x1 = 0f, y1 = 0f;
            const float keep = 0.99744f;
            if (loop) for (int i = n - Rate; i < n; i++) { float x = s[(i + n) % n]; y1 = x - x1 + keep * y1; x1 = x; }
            float most = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                float x = s[i];
                y1 = x - x1 + keep * y1; x1 = x;
                s[i] = y1;
                most = Mathf.Max(most, Mathf.Abs(y1));
            }
            float gain = drive / most, level = peak * (1f + drive * drive * 0.28f) / drive;
            int fade = Samples(0.04f);
            for (int i = 0; i < n; i++)
            {
                float x = s[i] * gain;
                x = x / (1f + 0.28f * x * x) * level;
                if (!loop) x *= Mathf.Min(1f, i / 60f) * Mathf.Min(1f, (n - 1 - i) / (float)fade);
                s[i] = x;
            }
            return s;
        }

        // The warden: iron, mud and a cracked bell.

        /// <summary>One foot comes down in the mud and is dragged after it.</summary>
        public static float[] WardenStep()
        {
            var s = new float[Samples(1.15f)];
            var rng = new Rng(11);
            Band mud = new Band(420f, 260f), drag = new Band(230f, 120f), iron = new Band(690f, 60f);
            float slip = 0f, grip = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                if ((i & 63) == 0) mud.Tune(260f + 900f * Smooth(0.03f, 0.22f, t) - 500f * Smooth(0.22f, 0.4f, t), 240f);
                // It catches and lets go about twenty times a second, never evenly.
                slip += (17f + 9f * grip) / Rate;
                if (slip >= 1f) { slip -= 1f; grip = rng.Next(); }
                float caught = (1f - slip) * (1f - slip) * (0.4f + grip);
                s[i] = mud.Step(x) * 3.4f * Swell(t, 0.015f, 0.4f, 0.03f, 0.3f) + (drag.Step(x) * 7f + iron.Step(x) * 2.6f) * caught * Swell(t, 0.24f, 1.1f, 0.12f, 0.5f);
            }
            Thump(s, 0f, 43f, 70f, 34f, 1.1f, 9f);
            Thump(s, 0.055f, 61f, 40f, 40f, 0.45f, 13f);
            // Loose plates knock after the weight has landed.
            Ring(s, 0.03f, 337f, 0.13f, 13f); Ring(s, 0.03f, 521f, 0.09f, 15f); Ring(s, 0.085f, 883f, 0.05f, 19f);
            return Finish(s, 0.85f, false);
        }

        /// <summary>Long shears drawn over stone. Two slow strokes to a loop.</summary>
        public static float[] WardenScrape()
        {
            var s = new float[Samples(4f)];
            float[] grit = Grit(s.Length, 12);
            var bands = new[] { new Band(173f, 60f), new Band(611f, 34f), new Band(947f, 30f), new Band(1483f, 46f), new Band(2217f, 90f) };
            float[] levels = { 4.5f, 5f, 3.6f, 1.7f, 0.5f };
            for (int i = -Settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                float t = at / (float)Rate, stroke = t * 0.5f;
                // The blade chatters at an uneven rate as it catches.
                float chatter = 0.5f + 0.5f * Sine(27.0 * t + 1.4 * Drift(t * 3f, 12, 5) + 2.0);
                float press = Mathf.Pow(Drift(t * 5f, 20, 7), 1.5f), push = Mathf.Pow(0.5f - 0.5f * Sine(stroke + 0.25), 1.4f);
                float x = grit[at] * (0.12f + push) * (0.25f + chatter * chatter) * (0.3f + 1.2f * press), sum = 0f;
                if ((i & 127) == 0) { float bend = 1f + 0.05f * Sine(stroke); for (int b = 1; b < 5; b++) bands[b].Tune(b == 1 ? 611f * bend : b == 2 ? 947f / bend : b == 3 ? 1483f * bend : 2217f, b == 4 ? 90f : 26f + b * 6f); }
                for (int b = 0; b < 5; b++) sum += bands[b].Step(x) * levels[b];
                if (i >= 0) s[i] = sum;
            }
            return Finish(s, 0.7f, true);
        }

        /// <summary>A cracked bell, then a sour chord from its pipes that sags as the bellows empty.</summary>
        public static float[] WardenToll()
        {
            var s = new float[Samples(5.6f)];
            var rng = new Rng(13);
            float[] ratios = { 0.5f, 1f, 1.183f, 1.506f, 2f, 2.514f, 2.662f, 3.011f, 4.166f, 5.43f };
            float[] levels = { 0.30f, 0.42f, 0.34f, 0.24f, 0.30f, 0.16f, 0.15f, 0.12f, 0.07f, 0.035f };
            for (int i = 0; i < ratios.Length; i++)
            {
                float tone = 104f * ratios[i], decay = 0.55f + i * 0.21f;
                // The crack splits every partial in two, a beat or so apart.
                Ring(s, 0f, tone, levels[i], decay);
                Ring(s, 0f, tone * (1f + 0.011f / (1f + i * 0.35f)), levels[i] * 0.8f, decay * 1.1f, 0.6f * i);
            }
            Thump(s, 0f, 52f, 120f, 30f, 0.8f, 8f);
            // The two sides of the crack rattle on each other while it swings hard.
            Band edge = new Band(1310f, 420f), reed = new Band(640f, 380f), air = new Band(900f, 700f);
            double turns = 0.0;
            float[] chord = { 1f, 1.0595f, 1.498f, 2.119f }, pipe = Wave(1f, 0.25f, 0.42f, 0f, 0.2f, 0f, 0.12f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                float rattle = Mathf.Max(0f, s[i] - 0.25f) * Mathf.Exp(-t * 1.6f);
                s[i] += edge.Step(x * rattle) * 3.2f;
                float breath = Swell(t, 0.12f, 5.5f, 0.75f, 3.2f);
                if (breath <= 0f) continue;
                turns += 98.0 * (1f - 0.055f * Smooth(1.6f, 5.6f, t)) / Rate;
                float pipes = 0f;
                for (int k = 0; k < 4; k++)
                {
                    double at = turns * chord[k] + 0.012 * Sine(t * (4.1 + k * 0.7));
                    pipes += Read(pipe, at) + 0.4f * Sine(at * 2.004);
                }
                s[i] += (pipes * 0.14f + reed.Step(pipes) * 0.16f + air.Step(x) * 0.5f) * breath * (0.85f + 0.15f * Sine(t * 5.7));
            }
            return Finish(s, 0.9f, false, 1.7f);
        }

        // The crawler: bone hands, wet joints and a child's voice at the wrong speed.

        /// <summary>Bone hands walking: eight landings to a loop, each a scatter of finger ends.</summary>
        public static float[] CrawlerTicks()
        {
            const int landings = 8;
            var s = new float[Samples(landings / CrawlerStepsPerSecond)];
            var rng = new Rng(21);
            for (int step = 0; step < landings; step++)
            {
                float start = step / CrawlerStepsPerSecond, weight = step % 2 == 0 ? 1f : 0.72f;
                for (int hand = 0; hand < 3; hand++)
                {
                    float at = start + hand * 0.021f + rng.Next() * 0.012f, bone = rng.Range(0.86f, 1.16f);
                    // The palm is a hollow knock under the fingers.
                    Ring(s, at, 236f * bone, 0.20f * weight, 55f, 0f, true);
                    Ring(s, at, 411f * bone, 0.12f * weight, 70f, 0f, true);
                    int fingers = 3 + (int)(rng.Next() * 2.99f);
                    for (int f = 0; f < fingers; f++)
                    {
                        float tap = at + 0.006f + f * rng.Range(0.009f, 0.022f), tone = rng.Range(820f, 1750f), level = weight * rng.Range(0.10f, 0.30f);
                        Ring(s, tap, tone, level, 190f, 0f, true);
                        Ring(s, tap, tone * 1.71f, level * 0.45f, 260f, 0f, true);
                        Crack(s, rng, tap, tone * 2.3f, 900f, level * 0.16f, 520f, true);
                    }
                }
                // One finger always comes down late.
                Ring(s, start + 0.19f + rng.Next() * 0.05f, rng.Range(560f, 690f), 0.13f, 120f, 0f, true);
            }
            return Finish(s, 0.75f, true);
        }

        /// <summary>It comes up out of the water one wet joint at a time.</summary>
        public static float[] CrawlerUnfold()
        {
            var s = new float[Samples(1.95f)];
            var rng = new Rng(22);
            Band flesh = new Band(500f, 300f), water = new Band(300f, 200f), creak = new Band(740f, 110f), throat = new Band(1180f, 160f);
            float pulse = 0f, blob = 0f, next = 0f, size = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                // Bubbles open one after another; each bends upward as it does.
                blob += 1f / Rate;
                if (blob > next) { blob = 0f; next = rng.Range(0.03f, 0.11f); size = rng.Range(0.3f, 1f); }
                if ((i & 31) == 0) { flesh.Tune(320f + 1100f * size * blob / next, 180f); water.Tune(170f + 420f * Smooth(0f, 1.2f, t), 200f); }
                float open = blob / next, wet = open * (1f - open) * 4f * size;
                // Stretched sinew: slow pulses that hurry together until it is standing.
                pulse += (13f + 58f * t * t) / Rate;
                float tug = 0f;
                if (pulse >= 1f) { pulse -= 1f; tug = 10f * (0.5f + rng.Next()); }
                float strain = Swell(t, 0.25f, 1.8f, 0.5f, 0.35f);
                s[i] = flesh.Step(x) * wet * 4.2f * Swell(t, 0f, 1.9f, 0.05f, 0.7f) + water.Step(x) * 2.6f * Swell(t, 0f, 1.5f, 0.12f, 1.1f) + (creak.Step(tug * strain) + throat.Step(tug * strain) * 0.6f) * 2.2f;
            }
            // Joints go in ones and twos, then all together.
            for (int k = 0; k < 30; k++)
            {
                float t = 0.06f + 1.6f * Mathf.Pow(k / 30f, 0.8f) + rng.Next() * 0.05f, big = rng.Next();
                if (k > 21) t = 1.18f + rng.Next() * 0.24f;
                Crack(s, rng, t, rng.Range(620f, 2100f), 520f, 0.25f + 0.55f * big * big, rng.Range(110f, 260f));
                Ring(s, t, rng.Range(130f, 270f), 0.22f + 0.3f * big, 46f);
            }
            return Finish(s, 0.85f, false, 1.8f);
        }

        /// <summary>What it says when it has found someone: fast wet clicks through a small throat, nearly a giggle.</summary>
        public static float[] CrawlerChitter()
        {
            var s = new float[Samples(1.35f)];
            var rng = new Rng(23);
            Band low = new Band(620f, 110f), mid = new Band(1340f, 150f), high = new Band(2450f, 260f), breath = new Band(1700f, 700f);
            double turns = 0.0;
            float beat = 0f, tilt = 1f, last = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                beat += (15f + 13f * Smooth(0.1f, 0.75f, t) - 15f * Smooth(0.8f, 1.35f, t)) / Rate;
                if (beat >= 1f) { beat -= 1f; tilt = rng.Range(0.82f, 1.22f); }
                float open = Mathf.Exp(-beat * 5f) * Mathf.Min(1f, beat * 25f);
                turns += (290f + 120f * Smooth(0f, 0.6f, t) - 170f * Smooth(0.7f, 1.3f, t)) * tilt * (1f + 0.25f * open) / Rate;
                // Two throats a tritone apart, both cut off sharply.
                float saw = (float)(turns - (long)turns) + (float)(turns * 1.414 - (long)(turns * 1.414)) - 1f, edge = saw - last;
                last = saw;
                if ((i & 31) == 0) { low.Tune((560f + 330f * open) * tilt, 110f); mid.Tune((1220f + 520f * open) * tilt, 150f); }
                float voice = (edge * 5f + saw * 0.25f + x * 0.12f) * open;
                s[i] = (low.Step(voice) * 3f + mid.Step(voice) * 2.3f + high.Step(voice) * 0.7f + breath.Step(x) * 0.5f * open) * Swell(t, 0f, 1.33f, 0.05f, 0.5f);
            }
            return Finish(s, 0.75f, false, 1.7f);
        }

        // The giant: a drowned cathedral that walks.

        /// <summary>A footstep felt first, then stone settling, then every pipe on its back answering.</summary>
        public static float[] GiantStep()
        {
            var s = new float[Samples(2.6f)];
            var rng = new Rng(31);
            Band crush = new Band(210f, 260f), slosh = new Band(330f, 240f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                if ((i & 63) == 0) slosh.Tune(180f + 460f * Smooth(0.1f, 0.6f, t) - 380f * Smooth(0.6f, 2.2f, t), 220f);
                s[i] = crush.Step(x) * 3.2f * Mathf.Exp(-t * 9f) + slosh.Step(x) * 1.7f * Swell(t, 0.1f, 2.4f, 0.3f, 1.8f) * (0.6f + 0.4f * Sine(t * 3.3));
            }
            Thump(s, 0f, 31f, 62f, 16f, 1.3f, 4.2f);
            Thump(s, 0.09f, 47f, 36f, 22f, 0.6f, 6f);
            foreach (float tone in new[] { 61.2f, 62.1f, 91.7f, 97.3f, 138.4f, 196.1f, 207.8f }) Ring(s, 0.05f, tone, 7.5f / (tone + 30f), 1.5f + tone * 0.004f, tone);
            for (int k = 0; k < 14; k++) Crack(s, rng, 0.04f + rng.Next() * rng.Next() * 0.9f, rng.Range(240f, 900f), 200f, rng.Range(0.08f, 0.35f), rng.Range(50f, 120f));
            return Finish(s, 0.95f, false, 1.8f);
        }

        /// <summary>One breath in and one out through broken organ pipes. The two breaths are different chords.</summary>
        public static float[] GiantBreath()
        {
            const float length = 8f;
            var s = new float[Samples(length)];
            float[] grit = Grit(s.Length, 32);
            // Whole and half cycles per loop, so each pipe ends where it began.
            float[] tones = { 55f, 58.25f, 82.375f, 110.625f, 65.375f, 92.5f, 98.125f, 139.25f }, pipe = Wave(0.8f, 0.38f, 0.2f, 0.09f);
            var pipes = new Band[8];
            var upper = new Band[8];
            for (int k = 0; k < 8; k++) { pipes[k] = new Band(tones[k] * 2f, 9f); upper[k] = new Band(tones[k] * 5.03f, 26f); }
            Band wind = new Band(420f, 380f), rasp = new Band(1150f, 500f);
            for (int i = -Settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                float t = at / (float)Rate, x = grit[at], sum = 0f;
                float draw = Swell(t, 0.1f, 3.3f, 1.7f, 0.7f), push = Swell(t, 3.9f, 7.8f, 0.5f, 2.9f);
                // Wet lungs: the outward breath flutters.
                float flutter = 0.75f + 0.25f * Sine(t * 11.0 + 0.8 * Drift(t * 2f, 16, 3));
                for (int k = 0; k < 8; k++)
                {
                    float air = k < 4 ? push * flutter : draw * 0.7f;
                    // A pipe with no air left in it costs nothing.
                    if (i >= 0 && (k < 4 ? t < 3.8f : t > 4.5f)) continue;
                    sum += pipes[k].Step(x * air) * 9f + upper[k].Step(x * air) * 2.2f;
                    if (i < 0) continue;
                    sum += Read(pipe, (double)tones[k] * at / Rate) * air * 0.42f;
                }
                sum += wind.Step(x * (draw * 0.5f + push)) * 1.5f + rasp.Step(x * (draw + push * 0.35f)) * 0.55f;
                if (i >= 0) s[i] = sum;
            }
            return Finish(s, 0.8f, true);
        }

        /// <summary>It has put its face to the reeds and is asking them something. Several mouths, no words.</summary>
        public static float[] GiantWhisper()
        {
            var s = new float[Samples(6f)];
            float[] grit = Grit(s.Length, 33);
            var rng = new Rng(34);
            for (int mouth = 0; mouth < 2; mouth++)
            {
                float at = mouth * 0.47f, end = at + 6f - 0.3f;
                Band a = new Band(500f, 120f), b = new Band(1400f, 160f), c = new Band(2300f, 260f), chest = new Band(150f, 60f);
                float a0 = 500f, b0 = 1400f;
                while (at < end)
                {
                    float length = Mathf.Min(rng.Range(0.11f, 0.42f), end - at + 0.05f), a1 = rng.Range(330f, 860f), b1 = rng.Range(900f, 1950f), loud = rng.Range(0.35f, 1f), hiss = rng.Next() < 0.3f ? 1f : 0.15f;
                    // Every so often it stops to listen.
                    bool listens = rng.Next() < 0.27f;
                    int from = Samples(at), count = Samples(length);
                    for (int i = 0; i < count && !listens; i++)
                    {
                        float t = i / (float)count, shape = Mathf.Min(1f, t * 6f) * (1f - t) * loud * 1.6f;
                        int n = (from + i) % s.Length;
                        if ((i & 63) == 0) { a.Tune(Mathf.Lerp(a0, a1, t * 2f), 110f); b.Tune(Mathf.Lerp(b0, b1, t * 2f), 150f); }
                        float x = grit[(n + mouth * 9973) % s.Length] * shape;
                        s[n] += a.Step(x) * 2.6f + b.Step(x) * 2.4f + c.Step(x) * (0.5f + hiss) + chest.Step(x) * 3f;
                    }
                    a0 = a1; b0 = b1;
                    at += length + (listens ? 0.25f : 0f);
                }
            }
            // Under it, the chest it comes from.
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate;
                s[i] += (Sine(t * 49.0) + 0.7f * Sine(t * 49.5) + 0.35f * Sine(t * 98.5) + 0.2f * Sine(t * 147.0)) * (0.09f + 0.05f * Sine(t / 3.0));
            }
            return Finish(s, 0.75f, true);
        }

        // The statue: stone, a held breath, and nothing at all when it is watched.

        /// <summary>A plinth dragged through wet gravel, catching as it comes.</summary>
        public static float[] StatueDrag()
        {
            var s = new float[Samples(3.2f)];
            float[] grit = Grit(s.Length, 41);
            Band body = new Band(112f, 40f), hollow = new Band(176f, 34f), stone = new Band(263f, 50f), face = new Band(437f, 90f), sand = new Band(1250f, 900f);
            const int catches = 32;
            for (int i = -Settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                float t = at / (float)s.Length * catches, x = grit[at];
                // The time between catches is uneven, and so is how hard it holds.
                float along = t + 0.45f * Drift(t, catches, 9), slip = along - Mathf.Floor(along), heavy = 0.35f + 0.9f * Drift(Mathf.Floor(along) % catches * 0.71f, catches, 4);
                float push = Mathf.Min(1f, slip * 30f) * (1f - slip) * (1f - slip) * heavy, y = x * (0.13f + push * 1.5f);
                float sum = body.Step(y) * 7f + hollow.Step(y) * 6f + stone.Step(y) * 4.5f + face.Step(y) * 2.2f + sand.Step(x * (0.1f + push * push)) * 1.1f;
                if (i >= 0) s[i] = sum;
            }
            var rng = new Rng(42);
            for (int k = 0; k < 20; k++) Crack(s, rng, rng.Next() * 3.19f, rng.Range(500f, 1500f), 260f, rng.Range(0.04f, 0.16f), rng.Range(80f, 200f), true);
            return Finish(s, 0.8f, true);
        }

        /// <summary>Two breaths through a mouth that was carved shut. The second is held a little too long.</summary>
        public static float[] StatueBreath()
        {
            var s = new float[Samples(4.6f)];
            float[] grit = Grit(s.Length, 43);
            Band low = new Band(470f, 90f), mid = new Band(1190f, 130f), high = new Band(2080f, 240f), chest = new Band(190f, 60f);
            float rattle = 0f, knock = 0f;
            var rng = new Rng(44);
            for (int i = -Settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                float t = at / (float)Rate, x = grit[at];
                float draw = Swell(t, 0.05f, 0.85f, 0.55f, 0.12f) + Swell(t, 2.3f, 3.0f, 0.5f, 0.08f), push = Swell(t, 0.95f, 2.15f, 0.12f, 0.95f) + Swell(t, 3.35f, 4.5f, 0.06f, 1f);
                if ((i & 63) == 0) { low.Tune(470f + 260f * push - 90f * draw, 90f); mid.Tune(1190f + 420f * draw - 180f * push, 130f); }
                // Loose grit clicks in its throat as it lets go.
                rattle += (24f + 9f * Drift(t * 5f, 23, 6)) / Rate;
                if (rattle >= 1f) { rattle -= 1f; knock = rng.Range(0.4f, 1.3f); }
                float click = Mathf.Exp(-rattle * 7f) * knock, y = x * (draw * 0.6f + push * (0.35f + 0.9f * click));
                float sum = low.Step(y) * 4.2f + mid.Step(y) * 2.8f + high.Step(y) * 1.1f + chest.Step(y * push) * 5f;
                if (i >= 0) s[i] = sum;
            }
            return Finish(s, 0.75f, true);
        }

        /// <summary>It is closer than it was. A struck cluster over a blow to the chest.</summary>
        public static float[] StatueSting()
        {
            var s = new float[Samples(2.6f)];
            var rng = new Rng(45);
            float[] tones = { 146.8f, 155.6f, 220f, 233.1f, 311.1f, 329.6f, 440f, 466.2f, 622.3f, 659.3f };
            float[] gut = Wave(1f, 0.5f, 0.33f, 0.2f, 0.12f);
            var turns = new double[tones.Length];
            Band bow = new Band(900f, 600f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, sum = 0f;
                // Every string slides, half of them the wrong way.
                float slide = 0.03f * Smooth(0.1f, 2.2f, t), shiver = 1f + 0.006f * Sine(t * 6.3);
                for (int k = 0; k < tones.Length; k++)
                {
                    turns[k] += tones[k] * (k % 2 == 0 ? 1f - slide * 1.6f : 1f + slide * 0.5f) * shiver / Rate;
                    sum += Read(gut, turns[k]) / (1f + k * 0.12f);
                }
                s[i] = (sum * 0.3f + bow.Step(rng.Signed()) * 0.7f) * Mathf.Min(1f, t * 160f) * (0.75f * Mathf.Exp(-t * 3.4f) + 0.25f * Mathf.Exp(-t * 1.3f));
            }
            Thump(s, 0f, 38f, 95f, 24f, 0.95f, 4.6f);
            Crack(s, rng, 0f, 780f, 500f, 0.7f, 60f);
            return Finish(s, 0.9f, false, 1.9f);
        }

        /// <summary>Its breath turns into a roar as it comes.</summary>
        public static float[] StatueLunge()
        {
            var s = new float[Samples(1.25f)];
            var rng = new Rng(46);
            Band low = new Band(540f, 130f), mid = new Band(1010f, 170f), high = new Band(2350f, 420f), rush = new Band(300f, 260f);
            double turns = 0.0;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed(), near = Smooth(0f, 0.55f, t);
                if ((i & 31) == 0) { low.Tune(430f + 420f * near, 130f); mid.Tune(900f + 520f * near, 170f); rush.Tune(240f + 900f * near, 260f); }
                turns += (62f + 74f * near) * (1f + 0.05f * Sine(t * 31.0)) / Rate;
                double other = turns * 1.071;
                float cords = (float)(turns - (long)turns) + (float)(other - (long)other) - 1f, voice = cords * 0.9f + x * 0.55f;
                s[i] = (low.Step(voice) * 3f + mid.Step(voice) * 2.4f + high.Step(voice) * 0.9f + rush.Step(x) * 1.5f) * Swell(t, 0f, 1.24f, 0.4f, 0.62f);
            }
            Thump(s, 0.02f, 41f, 55f, 7f, 0.8f, 4f);
            return Finish(s, 0.92f, false, 2.1f);
        }

        // The hunter's own fear.

        /// <summary>Something under hearing, and a choir that never opens its mouth all the way.</summary>
        public static float[] DreadDrone()
        {
            const int length = 12;
            var s = new float[Samples(length)];
            // Every pitch is a whole number of cycles in the loop.
            float[] notes = { 110f, 116.5f, 164.75f, 174.75f };
            // A hum, and what is added to it to make an "ah".
            float[] hum = Wave(1f, 0.62f, 0.2f, 0.07f, 0.03f, 0.02f, 0.015f, 0.01f), ah = Wave(-0.25f, -0.02f, 0.42f, 0.43f, 0.39f, 0.18f, 0.105f, 0.09f);
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate;
                float slow = Sine(t / length), sum = 0f;
                for (int k = 0; k < 4; k++)
                {
                    // The singers come forward one after another, so the chord is never whole.
                    float near = 0.5f + 0.5f * Sine(t / length + 0.25 * k);
                    float mouth = near * near * (0.6f + 0.4f * Sine(t * 2.0 / length + 0.3 * k));
                    double turn = notes[k] * t + 0.05 * Sine(t * (4.25 + 0.25 * k));
                    sum += (Read(hum, turn) + Read(ah, turn) * mouth) * (0.12f + 0.5f * near);
                }
                float sub = Sine(t * 36.75) + 0.8f * Sine(t * 37.25) + 0.6f * Sine(t * 55.0) + 0.45f * Sine(t * 73.75) + 0.4f * Sine(t * 77.75);
                s[i] = sum * 0.45f + sub * (0.4f + 0.1f * slow);
            }
            return Finish(s, 0.8f, true, 1.2f);
        }

        /// <summary>One beat, both halves.</summary>
        public static float[] Heartbeat()
        {
            var s = new float[Samples(0.6f)];
            Thump(s, 0f, 44f, 46f, 40f, 1f, 17f);
            Thump(s, 0.19f, 52f, 50f, 46f, 0.66f, 22f);
            // Enough above the bass to be heard on small speakers.
            Ring(s, 0.004f, 128f, 0.2f, 42f); Ring(s, 0.194f, 151f, 0.14f, 50f);
            return Finish(s, 0.85f, false);
        }
    }
}
