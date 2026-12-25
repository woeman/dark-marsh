using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Synthesised placeholder sound. Insects and water die away at the black fog, which is its warning.</summary>
    public sealed class Sounds
    {
        const int Rate = 44100;
        const float OpenAir = 22000f, UnderWater = 700f;
        readonly AudioSource insects, water, rumble, silence, shots;
        readonly AudioClip hammer, bell, slam, groan, scream, creak, loose, clang, thunk, pierce, burst, alert, escape, gasp, coolTick;
        readonly AudioLowPassFilter muffle;

        public Sounds(Transform listener)
        {
            AudioSource Loop(string name, AudioClip clip)
            {
                var source = listener.gameObject.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.volume = 0f;
                source.spatialBlend = 0f;
                source.Play();
                return source;
            }
            var rng = new Rng(3);
            insects = Loop("Insects", Clip("Insects", 6f, (t, i) =>
            {
                float a = Mathf.Sin(t * 27000f) * Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 14f)) * (Mathf.Sin(t * 2f * Mathf.PI * 0.5f) > 0f ? 1f : 0.2f);
                float b = Mathf.Sin(t * 19500f) * Mathf.Max(0f, Mathf.Sin(t * 2f * Mathf.PI * 9f));
                return a * 0.05f + b * 0.035f;
            }));
            float low = 0f;
            water = Loop("Water", Clip("Water", 6f, (t, i) => (low += (rng.Signed() - low) * 0.03f) * (0.8f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI / 3f))));
            float deep = 0f;
            rumble = Loop("Rumble", Clip("Rumble", 4f, (t, i) => (deep += (rng.Signed() - deep) * 0.012f) * 3f + Mathf.Sin(t * 2f * Mathf.PI * 31f) * 0.2f));
            silence = Loop("Fog hum", Clip("Fog hum", 4f, (t, i) => Mathf.Sin(t * 2f * Mathf.PI * 46f) * 0.16f + Mathf.Sin(t * 2f * Mathf.PI * 46.5f) * 0.16f));
            shots = listener.gameObject.AddComponent<AudioSource>();
            muffle = listener.gameObject.AddComponent<AudioLowPassFilter>();
            muffle.cutoffFrequency = OpenAir;
            hammer = Clip("Hammer", 1.2f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * (52f + 90f * Mathf.Exp(-t * 22f))) + Mathf.Sin(t * 2f * Mathf.PI * 613f) * 0.25f * Mathf.Exp(-t * 7f) + rng.Signed() * 0.35f * Mathf.Exp(-t * 14f)) * Mathf.Exp(-t * 5f) * 0.7f);
            // Cracked cathedral siege bell: heavy impact thud layered with detuned minor-third bronze partials that beat and ring across the marsh.
            bell = Clip("Bell toll", 3.8f, (t, i) =>
            {
                float thud = (Mathf.Sin(t * 2f * Mathf.PI * (46f + 85f * Mathf.Exp(-t * 20f))) + rng.Signed() * 0.32f * Mathf.Exp(-t * 18f)) * Mathf.Exp(-t * 5.5f) * 0.55f;
                float f0 = 92f;
                float ring = Mathf.Sin(t * 2f * Mathf.PI * f0) * 0.34f * Mathf.Exp(-t * 0.75f)
                    + Mathf.Sin(t * 2f * Mathf.PI * (f0 * 2.00f)) * 0.28f * Mathf.Exp(-t * 0.95f)
                    + Mathf.Sin(t * 2f * Mathf.PI * (f0 * 2.025f)) * 0.20f * Mathf.Exp(-t * 1.05f)
                    + Mathf.Sin(t * 2f * Mathf.PI * (f0 * 2.41f)) * 0.22f * Mathf.Exp(-t * 1.25f)
                    + Mathf.Sin(t * 2f * Mathf.PI * (f0 * 3.06f)) * 0.14f * Mathf.Exp(-t * 1.65f)
                    + Mathf.Sin(t * 2f * Mathf.PI * (f0 * 4.13f)) * 0.11f * Mathf.Exp(-t * 2.2f);
                return (thud + ring * 0.65f) * Mathf.Clamp01((3.8f - t) * 2.5f);
            });
            float body = 0f;
            slam = Clip("Slam", 2.4f, (t, i) => ((body += (rng.Signed() - body) * 0.05f) * 2.4f + Mathf.Sin(t * 2f * Mathf.PI * (28f + 40f * Mathf.Exp(-t * 9f)))) * Mathf.Exp(-t * 2.2f) * 0.8f);
            // Torn metal: sliding tones that never agree, over a low growl.
            float hiss = 0f;
            scream = Clip("Scream", 3.2f, (t, i) =>
            {
                float envelope = Mathf.Clamp01(t * 7f) * Mathf.Clamp01((3.2f - t) * 0.9f), bend = 1f + 0.55f * Mathf.Sin(Mathf.Min(t * 1.1f, 1.57f)) - 0.12f * t, wobble = 5.5f * Mathf.Sin(t * 2f * Mathf.PI * 27f), sum = 0f;
                foreach (float tone in new[] { 233f, 311f, 427f, 659f, 1103f }) sum += Mathf.Sin(t * 2f * Mathf.PI * tone * bend + wobble * tone / 420f) * (120f / (tone * 0.35f + 60f));
                hiss += (rng.Signed() - hiss) * 0.45f;
                float growl = Mathf.Sin(t * 2f * Mathf.PI * 47f + 3f * Mathf.Sin(t * 2f * Mathf.PI * 23f));
                return (sum * 0.22f + hiss * 0.3f + growl * 0.3f) * envelope;
            });
            float grain = 0f, air = 0f, jet = 0f;
            // Ticks of bending wood that come faster as the bow tightens.
            creak = Clip("Bow creak", 0.85f, (t, i) => (grain += (rng.Signed() - grain) * 0.2f) * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * t * 95f + t * 60f)), 12f) * (0.4f + t) * 0.8f);
            loose = Clip("Bow loose", 0.5f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * (165f - 60f * t)) * Mathf.Exp(-t * 16f) * 0.6f) + (air += (rng.Signed() - air) * 0.35f) * Mathf.Exp(-t * 11f) * 0.7f);
            clang = Clip("Arrow on armour", 0.8f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * 1270f) + Mathf.Sin(t * 2f * Mathf.PI * 1913f) * 0.7f + Mathf.Sin(t * 2f * Mathf.PI * 3307f) * 0.5f) * Mathf.Exp(-t * 9f) * 0.25f + rng.Signed() * Mathf.Exp(-t * 90f) * 0.4f);
            thunk = Clip("Arrow in mud or wood", 0.3f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * (95f + 120f * Mathf.Exp(-t * 60f))) + rng.Signed() * 0.3f) * Mathf.Exp(-t * 24f) * 0.6f);
            pierce = Clip("Arrow in a weak point", 0.9f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * (74f + 160f * Mathf.Exp(-t * 30f))) * 0.7f + Mathf.Sin(t * 2f * Mathf.PI * 421f) * 0.25f) * Mathf.Exp(-t * 6f) + rng.Signed() * 0.25f * Mathf.Exp(-t * 5f));
            burst = Clip("Fire bursting", 2.2f, (t, i) => ((jet += (rng.Signed() - jet) * 0.55f) * 0.7f * Mathf.Exp(-t * 1.7f) + Mathf.Sin(t * 2f * Mathf.PI * (38f + 70f * Mathf.Exp(-t * 14f))) * Mathf.Exp(-t * 4f) * 0.8f) * Mathf.Clamp01((2.2f - t) * 3f));
            // Two rising notes of struck metal: something has seen you.
            alert = Clip("Seen", 0.9f, (t, i) => { float n = t < 0.18f ? 0f : 1f, s = t - n * 0.18f, tone = n > 0f ? 740f : 494f; return (Mathf.Sin(s * 2f * Mathf.PI * tone) + 0.5f * Mathf.Sin(s * 2f * Mathf.PI * tone * 2.76f)) * Mathf.Exp(-s * 7f) * 0.45f; });
            escape = Clip("Sprite escaping", 3f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * (420f + 260f * t) + 5f * Mathf.Sin(t * 2f * Mathf.PI * 11f)) * 0.3f + rng.Signed() * 0.12f) * Mathf.Clamp01(t * 6f) * Mathf.Exp(-t * 1.1f));
            float inhale = 0f;
            // Water breaking, then one hard breath in.
            gasp = Clip("Gasp", 1.1f, (t, i) => { inhale += (rng.Signed() - inhale) * 0.6f; float air2 = Mathf.Clamp01((t - 0.12f) * 9f) * Mathf.Clamp01((0.85f - t) * 4f); return inhale * (Mathf.Exp(-t * 12f) * 0.7f + air2 * (0.35f + 0.15f * Mathf.Sin(t * 2f * Mathf.PI * 31f))); });
            groan = Clip("Groan", 6f, (t, i) =>
            {
                float pitch = 41f + 9f * Mathf.Sin(t * 0.9f) + 3f * Mathf.Sin(t * 5.3f), envelope = Mathf.Clamp01(t * 1.2f) * Mathf.Clamp01((6f - t) * 0.6f), sum = 0f;
                for (int h = 1; h <= 7; h++) sum += Mathf.Sin(t * 2f * Mathf.PI * pitch * h + h) / h;
                return (sum * 0.3f + rng.Signed() * 0.05f * Mathf.Max(0f, Mathf.Sin(t * 37f))) * envelope;
            });
            float[] tickData = SpriteVoices.CoolingTick();
            coolTick = AudioClip.Create("Cooling stone tick", tickData.Length, 1, SpriteVoices.Rate, false);
            coolTick.SetData(tickData, 0);
        }

        static AudioClip Clip(string name, float seconds, Func<float, int, float> wave)
        {
            var samples = new float[(int)(seconds * Rate)];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Clamp(wave(i / (float)Rate, i), -1f, 1f);
            var clip = AudioClip.Create(name, samples.Length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        public void Hammer(float distance) => shots.PlayOneShot(hammer, 1f / (1f + distance * 0.05f));
        public void Bell(float distance) => shots.PlayOneShot(bell, 1f / (1f + distance * 0.035f));
        public void Slam() => shots.PlayOneShot(slam, 1f);
        public void Scream(float distance) => shots.PlayOneShot(scream, 1f / (1f + distance * 0.02f));
        public void Creak() => shots.PlayOneShot(creak, 0.45f);
        public void Loose() => shots.PlayOneShot(loose, 0.7f);
        public void Alert() => shots.PlayOneShot(alert, 0.8f);
        public void Escape(float distance) => shots.PlayOneShot(escape, 1f / (1f + distance * 0.03f));
        public void Burst() => shots.PlayOneShot(burst, 1f);
        /// <summary>A weak point sounds clear at any range, so a good shot is never in doubt.</summary>
        public void Land(Struck what, float distance) => shots.PlayOneShot(what == Struck.WeakPoint ? pierce : what == Struck.Armour ? clang : thunk, what == Struck.WeakPoint ? 0.9f : 0.6f / (1f + distance * 0.05f));
        public void Gasp() => shots.PlayOneShot(gasp, 0.8f);
        /// <summary>A dull blow and the breath knocked out of the hunter.</summary>
        public void Hurt() { shots.PlayOneShot(thunk, 1f); shots.PlayOneShot(hammer, 0.55f); shots.PlayOneShot(gasp, 0.9f); }
        public void Groan() => shots.PlayOneShot(groan, 0.9f);
        /// <summary>Quiet crisp tick of warm stone cooling inside a broken machine's open cage.</summary>
        public void CoolingTick(float distance, float warmth)
        {
            float vol = Mathf.Clamp01(0.32f * (0.4f + 0.6f * warmth) / (1f + distance * 0.14f));
            if (vol < 0.015f) return;
            shots.pitch = 0.88f + (distance * 0.37f % 0.28f);
            shots.PlayOneShot(coolTick, vol);
            shots.pitch = 1f;
        }

        public void Tick(float dt, float insideFogEdge, float digging, float dawn, float under, float dread, float quiet = 0f)
        {
            muffle.cutoffFrequency = Mathf.Lerp(OpenAir, UnderWater, Mathf.Sqrt(under));
            float alive = Mathf.Clamp01((insideFogEdge - 2f) / 13f), step = dt * 0.8f;
            float hush = 1f - Mathf.Clamp01(quiet);
            float hushStep = quiet > 0.05f ? dt * 3.5f : step;
            // Something hunts nearby: the insects stop well before it is close, and then even the water seems to hold still.
            float insectsLeft = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 0.45f, dread)), waterLeft = 1f - 0.7f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.2f, 0.9f, dread));
            insects.volume = Mathf.MoveTowards(insects.volume, alive * Mathf.Lerp(0.55f, 0.15f, dawn) * (1f - digging) * insectsLeft * hush, hushStep);
            water.volume = Mathf.MoveTowards(water.volume, alive * 0.5f * waterLeft * hush, hushStep);
            silence.volume = Mathf.MoveTowards(silence.volume, (1f - alive) * 0.5f * hush, hushStep);
            rumble.volume = Mathf.MoveTowards(rumble.volume, digging * 0.8f * hush, hushStep);
        }
    }
}
