using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Synthesised placeholder sound. Insects and water die away at the black fog, which is its warning.</summary>
    public sealed class Sounds
    {
        const int Rate = 44100;
        readonly AudioSource insects, water, rumble, silence, shots;
        readonly AudioClip hammer, slam, groan, scream;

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
            hammer = Clip("Hammer", 1.2f, (t, i) => (Mathf.Sin(t * 2f * Mathf.PI * (52f + 90f * Mathf.Exp(-t * 22f))) + Mathf.Sin(t * 2f * Mathf.PI * 613f) * 0.25f * Mathf.Exp(-t * 7f) + rng.Signed() * 0.35f * Mathf.Exp(-t * 14f)) * Mathf.Exp(-t * 5f) * 0.7f);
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
            groan = Clip("Groan", 6f, (t, i) =>
            {
                float pitch = 41f + 9f * Mathf.Sin(t * 0.9f) + 3f * Mathf.Sin(t * 5.3f), envelope = Mathf.Clamp01(t * 1.2f) * Mathf.Clamp01((6f - t) * 0.6f), sum = 0f;
                for (int h = 1; h <= 7; h++) sum += Mathf.Sin(t * 2f * Mathf.PI * pitch * h + h) / h;
                return (sum * 0.3f + rng.Signed() * 0.05f * Mathf.Max(0f, Mathf.Sin(t * 37f))) * envelope;
            });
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
        public void Slam() => shots.PlayOneShot(slam, 1f);
        public void Scream(float distance) => shots.PlayOneShot(scream, 1f / (1f + distance * 0.02f));
        public void Groan() => shots.PlayOneShot(groan, 0.9f);

        public void Tick(float dt, float insideFogEdge, float digging, float dawn)
        {
            float alive = Mathf.Clamp01((insideFogEdge - 2f) / 13f), step = dt * 0.8f;
            insects.volume = Mathf.MoveTowards(insects.volume, alive * Mathf.Lerp(0.55f, 0.15f, dawn) * (1f - digging), step);
            water.volume = Mathf.MoveTowards(water.volume, alive * 0.5f, step);
            silence.volume = Mathf.MoveTowards(silence.volume, (1f - alive) * 0.5f, step);
            rumble.volume = Mathf.MoveTowards(rumble.volume, digging * 0.8f, step);
        }
    }
}
