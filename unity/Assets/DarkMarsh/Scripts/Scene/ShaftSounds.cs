using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Pure managed 44.1 kHz procedural audio synthesis for the Shaft: cathedral pipes breathing in turn down the wall,
    /// water falling into a bottomless void, a chest-felt sub-bass note, thousands of patient distant hammers far below,
    /// the cracked bell, root bridge pulse, candle snuff, and hollow door knocks.
    /// </summary>
    public static class ShaftWave
    {
        public const int Rate = 44100;

        static int Samples(float seconds) => (int)(seconds * Rate);

        static float Smooth(float a, float b, float t)
        {
            t = Mathf.Clamp01((t - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        struct Band
        {
            float a, b, gain, y1, y2, x1, x2;
            public Band(float freq, float width) { a = b = gain = y1 = y2 = x1 = x2 = 0f; Tune(freq, width); }
            public void Tune(float freq, float width)
            {
                float r = Mathf.Exp(-Mathf.PI * width / Rate);
                a = 2f * r * Mathf.Cos(2f * Mathf.PI * freq / Rate);
                b = r * r;
                gain = (1f - b) * 0.5f;
            }
            public float Step(float x)
            {
                float y = gain * (x - x2) + a * y1 - b * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        static void Ring(float[] dst, float start, float freq, float level, float decay, float phase = 0f, bool wrap = false)
        {
            int n = dst.Length, from = Samples(start);
            int count = decay <= 0f ? n - from : Samples(7f / decay);
            if (!wrap) count = Mathf.Min(count, n - from);
            double w = 2.0 * Math.PI * freq / Rate, r = Math.Exp(-decay / Rate), k = 2.0 * r * Math.Cos(w), rr = r * r;
            double y1 = level * Math.Sin(phase - w) / r, y2 = level * Math.Sin(phase - 2.0 * w) / rr;
            for (int i = 0, at = from % n; i < count; i++)
            {
                double y = k * y1 - rr * y2;
                dst[at] += (float)y;
                y2 = y1; y1 = y;
                if (++at == n) at = 0;
            }
        }

        static void Thump(float[] dst, float start, float low, float drop, float speed, float level, float decay, bool wrap = false)
        {
            int n = dst.Length, from = Samples(start), count = Samples(6.5f / decay);
            if (!wrap) count = Mathf.Min(count, n - from);
            double turns = 0.0;
            float fallen = 1f, loud = level, fall = Mathf.Exp(-speed / Rate), die = Mathf.Exp(-decay / Rate);
            for (int i = 0, at = from % n; i < count; i++)
            {
                turns += (low + drop * fallen) / Rate;
                dst[at] += Mathf.Sin((float)(turns * 2.0 * Math.PI)) * loud * Mathf.Min(1f, i / 80f);
                fallen *= fall; loud *= die;
                if (++at == n) at = 0;
            }
        }

        /// <summary>Removes DC offset, soft-clips and normalizes; seamless loops settle filters around the wrap.</summary>
        static float[] Finish(float[] s, float peak, bool loop, float drive = 1.35f)
        {
            int n = s.Length;
            float x1 = 0f, y1 = 0f;
            const float keep = 0.9978f;
            if (loop)
                for (int i = n - Rate; i < n; i++) { float x = s[(i + n) % n]; y1 = x - x1 + keep * y1; x1 = x; }
            float most = 1e-6f;
            for (int i = 0; i < n; i++)
            {
                float x = s[i];
                y1 = x - x1 + keep * y1; x1 = x;
                s[i] = y1;
                most = Mathf.Max(most, Mathf.Abs(y1));
            }
            float gain = drive / most, level = peak * (1f + drive * drive * 0.25f) / drive;
            int fade = Samples(0.035f);
            for (int i = 0; i < n; i++)
            {
                float x = s[i] * gain;
                x = x / (1f + 0.25f * x * x) * level;
                if (!loop) x *= Mathf.Min(1f, i / 50f) * Mathf.Min(1f, (n - 1 - i) / (float)fade);
                s[i] = x;
            }
            return s;
        }

        /// <summary>Seamless loop of one cathedral organ pipe tier breathing airy hollow fifths down the wall.</summary>
        public static float[] PipeBreath(int tier)
        {
            const float len = 6f;
            var s = new float[Samples(len)];
            var rng = new Rng(110 + tier * 17);
            var noise = new float[s.Length];
            for (int i = 0; i < noise.Length; i++) noise[i] = rng.Signed();

            // Whole cycles per 6-second loop so ends join seamlessly with zero click.
            float[] bases = { 98f, 87f, 73.5f, 65.5f };
            float f0 = bases[Mathf.Clamp(tier, 0, bases.Length - 1)];
            float f1 = Mathf.Round(f0 * 1.498f * len) / len;
            float f2 = Mathf.Round(f0 * 2.008f * len) / len;
            Band flue = new Band(f0 * 2f, 22f), air = new Band(520f + tier * 60f, 340f), stone = new Band(f0 * 3f, 38f);
            const int settle = Rate / 4;
            for (int i = -settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                double t = at / (double)Rate;
                float x = noise[at];
                float flutter = 0.86f + 0.14f * Mathf.Sin((float)(t * 2.0 * Math.PI * 1.5));
                float body = (Mathf.Sin((float)(t * 2.0 * Math.PI * f0)) * 0.55f
                    + Mathf.Sin((float)(t * 2.0 * Math.PI * f1)) * 0.28f
                    + Mathf.Sin((float)(t * 2.0 * Math.PI * f2)) * 0.16f) * flutter;
                float breath = flue.Step(x) * 5.2f + stone.Step(x) * 2.4f + air.Step(x) * 0.48f;
                if (i >= 0) s[i] = body * 0.52f + breath * 0.48f;
            }
            return Finish(s, 0.72f, true, 1.2f);
        }

        /// <summary>Seamless loop of thin rim water spilling into a bottomless 140 m hollow stone cylinder.</summary>
        public static float[] WaterAbyss()
        {
            const float len = 8f;
            var s = new float[Samples(len)];
            var rng = new Rng(202);
            var noise = new float[s.Length];
            for (int i = 0; i < noise.Length; i++) noise[i] = rng.Signed();
            Band mist = new Band(1450f, 1100f), sheet = new Band(640f, 480f), shaft = new Band(168f, 62f);
            const int settle = Rate / 4;
            for (int i = -settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                double t = at / (double)Rate;
                float x = noise[at];
                float swell = 0.82f + 0.18f * Mathf.Sin((float)(t * 2.0 * Math.PI / 4.0));
                float v = (mist.Step(x) * 0.55f + sheet.Step(x) * 0.85f + shaft.Step(x) * 1.35f) * swell;
                if (i >= 0) s[i] = v;
            }
            // Sparse echoing water drops catching the hollow cylinder resonance, never hitting a close floor.
            for (int k = 0; k < 28; k++)
            {
                float start = rng.Range(0f, len - 0.05f);
                float tone = rng.Range(680f, 1650f);
                Ring(s, start, tone, rng.Range(0.05f, 0.14f), rng.Range(14f, 28f), 0f, true);
                // Distant cavern echo 0.34 s later.
                Ring(s, (start + 0.34f) % len, tone * 0.94f, rng.Range(0.02f, 0.06f), 11f, 0.5f, true);
            }
            return Finish(s, 0.65f, true, 1.15f);
        }

        /// <summary>Very low seamless note that is felt in the chest more than heard: 27.5 Hz beating sub-harmonic.</summary>
        public static float[] SubNote()
        {
            const float len = 8f;
            var s = new float[Samples(len)];
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate;
                // Exact multiples of 1/8 Hz so the 8 s loop closes with zero discontinuity.
                float subA = Mathf.Sin((float)(t * 2.0 * Math.PI * 27.5));
                float subB = Mathf.Sin((float)(t * 2.0 * Math.PI * 27.875));
                float fifth = Mathf.Sin((float)(t * 2.0 * Math.PI * 41.25));
                float oct = Mathf.Sin((float)(t * 2.0 * Math.PI * 55.0));
                float slow = 0.78f + 0.22f * Mathf.Sin((float)(t * 2.0 * Math.PI * 0.25));
                s[i] = (subA * 0.52f + subB * 0.44f + fifth * 0.24f + oct * 0.14f) * slow;
            }
            return Finish(s, 0.78f, true, 1.05f);
        }

        /// <summary>
        /// Far below, work: regular, patient, thousands of small hammers echoing up from a living subterranean city.
        /// Silences completely for 11 seconds when the great bell tolls.
        /// </summary>
        public static float[] DeepHammers()
        {
            const float len = 8f;
            var s = new float[Samples(len)];
            var rng = new Rng(303);
            // Primary hypnotic 16-beat grid across 8 s (120 BPM) + dense interlocking distant micro-hammers.
            for (int beat = 0; beat < 32; beat++)
            {
                float tBase = (beat + 0.5f) * (len / 32f);
                // Lead anvil strike on every quarter beat (patient, utterly regular).
                if (beat % 2 == 0)
                {
                    float pitch = (beat % 8 == 0) ? 1180f : 1420f;
                    Ring(s, tBase, pitch, 0.18f, 16f, 0f, true);
                    Ring(s, tBase, pitch * 2.13f, 0.09f, 24f, 0.4f, true);
                    // Cavern double-echo rising up the Shaft.
                    Ring(s, (tBase + 0.19f) % len, pitch * 0.99f, 0.06f, 12f, 1f, true);
                }
                // Cluster of 7 distant smaller hammers answering around each rhythmic tick.
                for (int h = 0; h < 7; h++)
                {
                    float offset = (h * 0.031f + rng.Next() * 0.014f);
                    float f = rng.Range(1550f, 3150f);
                    float amp = rng.Range(0.025f, 0.075f);
                    Ring(s, (tBase + offset) % len, f, amp, rng.Range(26f, 48f), rng.Range(0f, 3f), true);
                }
            }
            // Low cavernous machine hum bed underneath the distant hammers.
            for (int i = 0; i < s.Length; i++)
            {
                double t = i / (double)Rate;
                s[i] += (Mathf.Sin((float)(t * 2.0 * Math.PI * 110.0)) * 0.05f + Mathf.Sin((float)(t * 2.0 * Math.PI * 165.0)) * 0.03f)
                    * (0.7f + 0.3f * Mathf.Sin((float)(t * 2.0 * Math.PI * 2.0)));
            }
            return Finish(s, 0.68f, true, 1.3f);
        }

        /// <summary>The Great Cracked Bell tolling over the 140 m drop: split beating bronze partials and crack rattle.</summary>
        public static float[] GreatBell()
        {
            const float len = 9.0f;
            var s = new float[Samples(len)];
            var rng = new Rng(404);
            float[] ratios = { 0.5f, 1f, 1.189f, 1.502f, 2.00f, 2.51f, 3.01f, 4.14f };
            float[] levels = { 0.40f, 0.52f, 0.38f, 0.28f, 0.30f, 0.16f, 0.12f, 0.07f };
            const float f0 = 62f;
            for (int i = 0; i < ratios.Length; i++)
            {
                float tone = f0 * ratios[i], decay = 0.28f + i * 0.14f;
                Ring(s, 0f, tone, levels[i], decay);
                // The jagged crack splits every bronze partial slightly sharp so it beats slowly across the chasm.
                Ring(s, 0f, tone * (1f + 0.012f / (1f + i * 0.3f)), levels[i] * 0.85f, decay * 1.08f, i * 0.7f);
            }
            Thump(s, 0f, 34f, 68f, 18f, 1.15f, 4.5f);
            Band crackBand = new Band(1140f, 380f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float rattle = Mathf.Max(0f, Mathf.Abs(s[i]) - 0.28f) * Mathf.Exp(-t * 1.4f);
                s[i] += crackBand.Step(rng.Signed() * rattle) * 2.6f;
            }
            return Finish(s, 0.94f, false, 1.6f);
        }

        /// <summary>Living double-thump of the Root Bridge pulse as it locks onto the hunter's heartbeat.</summary>
        public static float[] RootPulse()
        {
            var s = new float[Samples(0.75f)];
            Thump(s, 0f, 36f, 42f, 30f, 1.05f, 13f);
            Thump(s, 0.21f, 42f, 44f, 36f, 0.72f, 16f);
            Ring(s, 0.01f, 92f, 0.22f, 24f);
            Ring(s, 0.22f, 108f, 0.15f, 28f);
            return Finish(s, 0.85f, false, 1.25f);
        }

        /// <summary>Faint cold whisper-breath as a single Wax Chapel candle goes out behind the hunter.</summary>
        public static float[] CandleSnuff()
        {
            var s = new float[Samples(0.55f)];
            var rng = new Rng(505);
            Band puff = new Band(1680f, 920f), hiss = new Band(3400f, 1400f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                float env = Smooth(0f, 0.04f, t) * Mathf.Exp(-t * 8.5f);
                s[i] = (puff.Step(x) * 1.4f + hiss.Step(x) * 0.75f) * env;
            }
            return Finish(s, 0.55f, false, 1.15f);
        }

        /// <summary>Dry knuckle knock against the stone hands of the Sealed Door.</summary>
        public static float[] PlayerKnock()
        {
            var s = new float[Samples(0.32f)];
            Thump(s, 0f, 135f, 190f, 55f, 0.9f, 28f);
            Ring(s, 0f, 420f, 0.35f, 42f);
            Ring(s, 0f, 760f, 0.18f, 55f);
            return Finish(s, 0.75f, false, 1.3f);
        }

        /// <summary>Colossal echoing knock from the far side of three storeys of stone and bronze.</summary>
        public static float[] DoorReplyKnock()
        {
            var s = new float[Samples(1.45f)];
            var rng = new Rng(606);
            Thump(s, 0f, 38f, 84f, 20f, 1.25f, 5.2f);
            Ring(s, 0.01f, 112f, 0.42f, 4.8f);
            Ring(s, 0.01f, 186f, 0.26f, 6.2f);
            Ring(s, 0.02f, 314f, 0.14f, 8.5f);
            Band dust = new Band(420f, 300f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] += dust.Step(rng.Signed()) * Mathf.Exp(-t * 9f) * 0.5f;
            }
            return Finish(s, 0.92f, false, 1.55f);
        }

        /// <summary>Hollow carved-stone stair footstep.</summary>
        public static float[] StepStone()
        {
            var s = new float[Samples(0.24f)];
            var rng = new Rng(707);
            Thump(s, 0f, 88f, 120f, 48f, 0.75f, 30f);
            Band grit = new Band(1100f, 700f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                s[i] += grit.Step(rng.Signed()) * Mathf.Exp(-t * 28f) * 0.45f;
            }
            return Finish(s, 0.6f, false, 1.2f);
        }

        /// <summary>Damp woody footstep on the living Root Bridge.</summary>
        public static float[] StepRoot()
        {
            var s = new float[Samples(0.28f)];
            Thump(s, 0f, 62f, 75f, 36f, 0.9f, 22f);
            Ring(s, 0f, 165f, 0.28f, 28f);
            return Finish(s, 0.65f, false, 1.2f);
        }

        /// <summary>Seamless loop of cold grey rain pattering over the top marsh and misting into the upper Shaft.</summary>
        public static float[] RainAbove()
        {
            const float len = 6f;
            var s = new float[Samples(len)];
            var rng = new Rng(777);
            var noise = new float[s.Length];
            for (int i = 0; i < noise.Length; i++) noise[i] = rng.Signed();
            Band hiss = new Band(1320f, 820f), patter = new Band(660f, 440f), wash = new Band(260f, 160f);
            const int settle = Rate / 4;
            for (int i = -settle; i < s.Length; i++)
            {
                int at = (i + s.Length) % s.Length;
                double t = at / (double)Rate;
                float x = noise[at];
                float gust = 0.84f + 0.16f * Mathf.Sin((float)(t * 2.0 * Math.PI / 3.0));
                float v = (hiss.Step(x) * 0.42f + patter.Step(x) * 0.85f + wash.Step(x) * 0.80f) * gust;
                if (i >= 0) s[i] = v;
            }
            for (int d = 0; d < 42; d++)
            {
                float start = rng.Range(0.15f, len - 0.15f);
                Ring(s, start, rng.Range(1100f, 2600f), rng.Range(0.025f, 0.065f), rng.Range(28f, 52f), 0f, true);
            }
            return Finish(s, 0.56f, true, 1.15f);
        }

        /// <summary>Papery echoing rush of dozens of pale wings scattering through the Shaft when the bell tolls.</summary>
        public static float[] WingScatter()
        {
            var s = new float[Samples(2.4f)];
            var rng = new Rng(788);
            Band vane = new Band(720f, 520f), whoosh = new Band(260f, 180f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                float flutter = 0.55f + 0.45f * Mathf.Sin(t * 2f * Mathf.PI * 11.5f) * Mathf.Sin(t * 2f * Mathf.PI * 7.3f);
                float env = Smooth(0f, 0.14f, t) * Mathf.Exp(-t * 1.45f);
                s[i] = (vane.Step(x) * 1.15f + whoosh.Step(x) * 1.4f) * flutter * env;
            }
            return Finish(s, 0.62f, false, 1.25f);
        }

        /// <summary>Taut hemp rope straining over a wet bronze pulley as something far below slowly winds it in.</summary>
        public static float[] RopeCreak()
        {
            var s = new float[Samples(1.35f)];
            var rng = new Rng(799);
            Band strain = new Band(340f, 120f), fiber = new Band(980f, 420f);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate, x = rng.Signed();
                float groan = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * (3.2f + t * 1.4f))), 3f);
                float env = Smooth(0f, 0.12f, t) * (1f - Smooth(0.95f, 1.32f, t));
                s[i] = (strain.Step(x) * 1.6f + fiber.Step(x) * 0.55f) * (0.35f + 0.65f * groan) * env;
            }
            // Faint distant iron ratchet pawl click far down the Shaft.
            Ring(s, 0.22f, 520f, 0.22f, 22f);
            Ring(s, 0.22f, 890f, 0.14f, 32f);
            return Finish(s, 0.60f, false, 1.25f);
        }

        /// <summary>Arrow clanging against carved stone or bronze in the hollow Shaft.</summary>
        public static float[] ArrowClang()
        {
            var s = new float[Samples(0.75f)];
            Ring(s, 0f, 1120f, 0.36f, 9f);
            Ring(s, 0f, 1785f, 0.22f, 12f);
            Ring(s, 0f, 2940f, 0.14f, 16f);
            return Finish(s, 0.7f, false, 1.35f);
        }
    }

#if !SHAFT_HEADLESS
    /// <summary>Runtime Unity audio controller for the Shaft: looping pipes, falling water, sub-note, distant hammers and event one-shots.</summary>
    public sealed class ShaftSounds
    {
        readonly AudioSource[] pipeLoops = new AudioSource[4];
        readonly AudioSource waterLoop, rainLoop, subLoop, hammersLoop, crawlerLoop, shots;
        readonly AudioClip bellClip, pulseClip, snuffClip, playerKnockClip, replyKnockClip, stepStoneClip, stepRootClip, stepWetClip, creakClip, looseClip, clangClip, chitterClip, wingScatterClip, ropeCreakClip;

        public ShaftSounds(Transform listener)
        {
            AudioSource MakeLoop(string name, float[] samples)
            {
                var src = listener.gameObject.AddComponent<AudioSource>();
                src.clip = ToClip(name, samples);
                src.loop = true;
                src.volume = 0f;
                src.spatialBlend = 0f;
                src.Play();
                return src;
            }

            for (int i = 0; i < 4; i++)
                pipeLoops[i] = MakeLoop("ShaftPipe " + i, ShaftWave.PipeBreath(i));
            waterLoop = MakeLoop("ShaftWater", ShaftWave.WaterAbyss());
            rainLoop = MakeLoop("ShaftRain", ShaftWave.RainAbove());
            subLoop = MakeLoop("ShaftSubNote", ShaftWave.SubNote());
            hammersLoop = MakeLoop("ShaftHammers", ShaftWave.DeepHammers());
            crawlerLoop = MakeLoop("ShaftCrawlerTicks", Voices.CrawlerTicks());

            shots = listener.gameObject.AddComponent<AudioSource>();
            bellClip = ToClip("ShaftGreatBell", ShaftWave.GreatBell());
            pulseClip = ToClip("ShaftRootPulse", ShaftWave.RootPulse());
            snuffClip = ToClip("ShaftCandleSnuff", ShaftWave.CandleSnuff());
            playerKnockClip = ToClip("ShaftPlayerKnock", ShaftWave.PlayerKnock());
            replyKnockClip = ToClip("ShaftReplyKnock", ShaftWave.DoorReplyKnock());
            stepStoneClip = ToClip("ShaftStepStone", ShaftWave.StepStone());
            stepRootClip = ToClip("ShaftStepRoot", ShaftWave.StepRoot());
            stepWetClip = ToClip("ShaftStepWet", WaterWaves.ShallowStep(0));
            creakClip = ToClip("ShaftBowCreak", BuildCreak());
            looseClip = ToClip("ShaftBowLoose", BuildLoose());
            clangClip = ToClip("ShaftArrowClang", ShaftWave.ArrowClang());
            chitterClip = ToClip("ShaftCrawlerChitter", Voices.CrawlerChitter());
            wingScatterClip = ToClip("ShaftWingScatter", ShaftWave.WingScatter());
            ropeCreakClip = ToClip("ShaftRopeCreak", ShaftWave.RopeCreak());
        }

        static AudioClip ToClip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, ShaftWave.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float[] BuildCreak()
        {
            var s = new float[(int)(0.55f * ShaftWave.Rate)];
            var rng = new Rng(811);
            float g = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)ShaftWave.Rate;
                g += (rng.Signed() - g) * 0.2f;
                s[i] = g * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * t * 90f + t * 55f)), 10f) * 0.5f;
            }
            return s;
        }

        static float[] BuildLoose()
        {
            var s = new float[(int)(0.38f * ShaftWave.Rate)];
            var rng = new Rng(812);
            float a = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)ShaftWave.Rate;
                a += (rng.Signed() - a) * 0.35f;
                s[i] = Mathf.Sin(t * 2f * Mathf.PI * (165f - 60f * t)) * Mathf.Exp(-t * 16f) * 0.45f + a * Mathf.Exp(-t * 12f) * 0.4f;
            }
            return s;
        }

        public void Bell() => shots.PlayOneShot(bellClip, 0.95f);
        public void RootBeat(float sync) => shots.PlayOneShot(pulseClip, Mathf.Lerp(0.32f, 0.78f, sync));
        public void CandleSnuff() => shots.PlayOneShot(snuffClip, 0.42f);
        public void PlayerKnock() => shots.PlayOneShot(playerKnockClip, 0.65f);
        public void DoorReplyKnock() => shots.PlayOneShot(replyKnockClip, 0.92f);
        public void BowCreak() => shots.PlayOneShot(creakClip, 0.4f);
        public void BowLoose() => shots.PlayOneShot(looseClip, 0.65f);
        public void ArrowClang() => shots.PlayOneShot(clangClip, 0.55f);
        public void CrawlerChitter() => shots.PlayOneShot(chitterClip, 0.75f);
        public void WingScatter() => shots.PlayOneShot(wingScatterClip, 0.58f);
        public void RopeCreak(float prox) => shots.PlayOneShot(ropeCreakClip, Mathf.Clamp01(prox) * 0.52f);

        public void Footstep(Vector3 pos, bool running, bool sneaking)
        {
            float vol = running ? 0.52f : sneaking ? 0.16f : 0.34f;
            AudioClip clip = pos.y > -0.8f ? stepWetClip : ShaftMap.OnRootBridge(pos) ? stepRootClip : stepStoneClip;
            shots.PlayOneShot(clip, vol);
        }

        /// <summary>Mixes breathing wall pipes, falling water, felt sub-note, and distant city hammers each frame.</summary>
        public void Tick(float dt, Vector3 hunterPos, ShaftStory story)
        {
            float depth = Mathf.Clamp01(-hunterPos.y / 42f);
            float inShaft = Mathf.Clamp01(1f - (Mathf.Sqrt(hunterPos.x * hunterPos.x + hunterPos.z * hunterPos.z) - ShaftMap.Radius) / 14f);
            float step = dt * 1.4f;

            // Four organ-pipe tiers breathing in turn down the wall, loudest at each tier's depth.
            float[] tierY = { -8f, -20f, -34f, -52f };
            for (int i = 0; i < 4; i++)
            {
                float prox = 1f / (1f + Mathf.Abs(hunterPos.y - tierY[i]) * 0.045f);
                float target = story.PipeBreath[i] * prox * inShaft * 0.34f;
                pipeLoops[i].volume = Mathf.MoveTowards(pipeLoops[i].volume, target, step);
            }

            // Thin waterfall pouring over the lip into nothingness.
            float nearRim = 1f / (1f + Mathf.Abs(hunterPos.y) * 0.032f);
            waterLoop.volume = Mathf.MoveTowards(waterLoop.volume, Mathf.Lerp(0.14f, 0.42f, nearRim) * Mathf.Lerp(0.55f, 1f, inShaft), step);

            // Rain falling from the overcast sky above — clearly audible at the rim and upper stair, fading as rain vanishes below -45 m.
            float rainFade = Mathf.Clamp01(Mathf.InverseLerp(-58f, -4f, hunterPos.y));
            rainLoop.volume = Mathf.MoveTowards(rainLoop.volume, Mathf.Lerp(0.03f, 0.28f, rainFade), step);

            // Very low sub-note felt more than heard, deepening as you descend.
            subLoop.volume = Mathf.MoveTowards(subLoop.volume, Mathf.Lerp(0.16f, 0.48f, depth) * Mathf.Lerp(0.4f, 1f, inShaft), step);

            // Far below, regular patient hammering — drops to uncanny silence for 11 seconds when the bell tolls!
            float hammerTarget = story.CityLightsPaused ? 0f : Mathf.Lerp(0.10f, 0.36f, depth) * inShaft;
            hammersLoop.volume = Mathf.MoveTowards(hammersLoop.volume, hammerTarget, dt * (story.CityLightsPaused ? 6f : 1.5f));

            // Lone wall crawler's faint bone-hand ticks when climbing nearby.
            float crawlDist = Vector3.Distance(hunterPos, story.CrawlerPosition);
            float crawlVol = story.CrawlerBroken ? 0f : Mathf.Clamp01(1f - crawlDist / 26f) * 0.42f;
            crawlerLoop.volume = Mathf.MoveTowards(crawlerLoop.volume, crawlVol, step);
        }
    }
#endif
}
