using System;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What the hunter does to the water: steps at three depths, splashes and the rings they leave.</summary>
    public sealed class WaterVoice
    {
        /// <summary>Where a step stops being a slap, and where it stops being a wade.</summary>
        const float Ankle = 0.3f, Waist = 0.8f;
        const int Takes = 4;

        readonly AudioSource near, undertow;
        readonly AudioClip[] shallow, wade, deep, splash, plop, lap, stroke, plunge;
        readonly Ripples ripples;
        readonly Puffs puffs;
        int take;
        float wake, height;

        public WaterVoice(Transform listener, Ripples ripples, Puffs puffs)
        {
            this.ripples = ripples;
            this.puffs = puffs;
            near = listener.gameObject.AddComponent<AudioSource>();
            near.spatialBlend = 0f;
            near.playOnAwake = false;
            shallow = Clips("Ankle step", Takes, WaterWaves.ShallowStep);
            wade = Clips("Wading step", Takes, WaterWaves.WadeStep);
            deep = Clips("Deep step", Takes, WaterWaves.DeepStep);
            splash = Clips("Splash", 2, WaterWaves.Splash);
            plop = Clips("Plop", 3, WaterWaves.Plop);
            lap = Clips("Lapping", 3, WaterWaves.Lap);
            stroke = Clips("Stroke", 3, WaterWaves.Stroke);
            plunge = new[] { Clip("Going under", WaterWaves.Plunge()) };
            undertow = listener.gameObject.AddComponent<AudioSource>();
            undertow.clip = Clip("Undertow", WaterWaves.Undertow());
            undertow.spatialBlend = 0f;
            undertow.loop = true;
            undertow.volume = 0f;
            undertow.Play();
        }

        public static AudioClip Clip(string name, float[] samples)
        {
            var clip = AudioClip.Create(name, samples.Length, 1, WaterWaves.Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static AudioClip[] Clips(string name, int count, Func<int, float[]> make)
        {
            var clips = new AudioClip[count];
            for (int i = 0; i < count; i++) clips[i] = Clip(name + " " + (i + 1), make(i));
            return clips;
        }

        /// <summary>Each take in turn, so no sound plays twice running.</summary>
        void Play(AudioClip[] takes, float volume) => near.PlayOneShot(takes[take++ % takes.Length], volume);

        /// <summary>An arrow going in.</summary>
        public void Arrow(Vector3 at, float distance)
        {
            Play(plop, 0.7f / (1f + distance * 0.05f));
            ripples.Splash(at, 1.3f);
        }

        /// <summary>Something heavy hitting the water nearby.</summary>
        public void Heavy(Vector3 at, float reach, float distance)
        {
            Play(splash, 1f / (1f + distance * 0.05f));
            ripples.Splash(at, reach);
        }

        public void Tick(float dt, HunterMotion motion)
        {
            float depth = motion.Depth, pace = Mathf.Clamp01(motion.Speed / HunterMotion.RunSpeed), fall = height - motion.Position.y;
            height = motion.Position.y;
            if (dt <= 0f) return;
            // The deeper the hunter stands, the more of the marsh can be heard under them.
            float below = motion.Position.y < 0f ? Mathf.InverseLerp(Ankle, 2.5f, depth) * 0.4f + motion.Pose.Dive * 0.35f : 0f;
            undertow.volume = Mathf.MoveTowards(undertow.volume, below, dt * 0.4f);
            var surface = new Vector3(motion.Position.x, 0f, motion.Position.z);
            Vector3 ahead = Gaze.Forward(motion.Yaw);

            if (motion.Stepped && depth > 0.02f)
            {
                // Sneaking is slow, and slow feet are quiet.
                float loud = Mathf.Lerp(0.14f, 0.75f, pace) * (1f - 0.45f * motion.Pose.Crouch);
                Play(depth < Ankle ? shallow : depth < Waist ? wade : deep, loud);
                ripples.Add(surface + ahead * 0.25f, Mathf.Lerp(0.6f, 1.7f, pace), Mathf.Lerp(0.6f, 1f, pace));
                if (pace > 0.55f) puffs.Spray(surface + ahead * 0.3f + Vector3.up * 0.05f, Mathf.Lerp(0.35f, 0.75f, pace), 2);
            }
            // Off the deck or a bank and into the water.
            if (fall > 3.5f * dt && depth > 0.3f && motion.Position.y < 0f && motion.Position.y + fall >= 0f)
            {
                Play(splash, 0.6f);
                ripples.Splash(surface, 2.6f);
                puffs.Spray(surface, 1.2f, 7);
            }
            if (motion.Stroked) { Play(stroke, 0.6f); ripples.Add(surface + ahead * 0.9f, 1.5f); }
            if (motion.WentUnder) Play(plunge, 0.8f);
            if (motion.CameUp) Play(stroke, 0.45f);
            if (motion.WentUnder || motion.CameUp) ripples.Splash(surface, 2.4f);

            // Moving through deeper water trails rings, and even keeping still is not quite silent.
            wake -= dt * (motion.Submerged ? 0f : motion.Swimming ? Mathf.Lerp(0.35f, 1.5f, motion.Speed / HunterMotion.SprintSpeed) : depth > Waist ? pace * 1.5f : 0f);
            if (wake > 0f) return;
            wake = 0.75f;
            ripples.Add(surface, Mathf.Lerp(0.9f, 1.8f, motion.Speed / HunterMotion.SprintSpeed), 0.7f);
            if (motion.Swimming && !motion.Sprinting) Play(lap, Mathf.Lerp(0.1f, 0.3f, motion.Speed / HunterMotion.SwimSpeed));
        }
    }
}
