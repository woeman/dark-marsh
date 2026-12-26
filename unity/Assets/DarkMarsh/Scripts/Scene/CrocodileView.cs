using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The crocodile in the scene: its body, its wake and what it sounds like from where it lies.</summary>
    public sealed class CrocodileView
    {
        readonly CrocodileModel model = new CrocodileModel();
        readonly RigView view;
        readonly Light eyeGlow;
        readonly AudioSource voice;
        readonly AudioClip bellow, hiss, snap, splash;
        readonly AudioClip[] lap = new AudioClip[2];
        readonly Ripples ripples;
        readonly Puffs puffs;
        CrocodileBody body;
        Crocodile crocodile;
        float wake, froth;
        int laps;
        bool toldBeast, toldShore;

        /// <summary>How hard its last blow should shake the view.</summary>
        public float Shake { get; private set; }
        /// <summary>Something worth telling the player, once.</summary>
        public string News { get; private set; }

        public CrocodileView(Transform world, Ripples ripples, Puffs puffs)
        {
            this.ripples = ripples;
            this.puffs = puffs;
            view = new RigView(model, world);
            eyeGlow = Hollow.AddLamp(view[model.Head], new Vector3(0f, 0.24f, 0.45f), 0f, 8f, new Color(1f, 0.56f, 0.14f));
            voice = view.Root.gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 1f;
            voice.dopplerLevel = 0f;
            voice.minDistance = 5f;
            voice.maxDistance = 60f;
            voice.playOnAwake = false;
            bellow = WaterVoice.Clip("Bellow", WaterWaves.Bellow());
            hiss = WaterVoice.Clip("Hiss", WaterWaves.Hiss(Crocodile.CoilTime));
            snap = WaterVoice.Clip("Jaws", WaterWaves.Snap());
            splash = WaterVoice.Clip("Lunge", WaterWaves.Splash(7));
            for (int i = 0; i < lap.Length; i++) lap[i] = WaterVoice.Clip("Wake", WaterWaves.Lap(8 + i));
        }

        /// <summary>Starts over with a new story. Returns what arrows can hit.</summary>
        public CrocodileBody Follow(Crocodile fresh)
        {
            crocodile = fresh;
            toldBeast = toldShore = false;
            voice.Stop();
            ripples.Clear();
            Pose();
            return body = new CrocodileBody(model, fresh);
        }

        void Pose()
        {
            model.Apply(crocodile.Pose);
            view.Root.SetPositionAndRotation(crocodile.Root, Quaternion.Euler(0f, crocodile.Yaw, 0f));
            view.Sync();
            eyeGlow.enabled = crocodile.EyesLit > 0f && !crocodile.Dead;
            eyeGlow.intensity = eyeGlow.enabled ? Mathf.Clamp01(crocodile.EyesLit / 4f) * 9f : 0f;
        }

        public void Tick(float dt, Vector3 hunter)
        {
            Shake = 0f;
            News = null;
            Pose();
            body.Place(crocodile.Root, crocodile.Yaw, true);
            if (dt <= 0f) return;
            Vector3 surface = Flat(crocodile.Position), jaws = Flat(crocodile.Jaws);
            float close = 1f / (1f + Vector3.Distance(crocodile.Position, hunter) * 0.12f);

            if (crocodile.Woke) voice.PlayOneShot(bellow, 1f);
            if (crocodile.Coiled)
            {
                voice.PlayOneShot(hiss, 0.9f);
                if (!toldBeast) News = "It strikes at the surface. Dive, or get out of the water";
                toldBeast = true;
            }
            if (crocodile.Lunged) Burst(surface, 1f, 1.6f, 9);
            if (crocodile.Snapped) { voice.PlayOneShot(snap, 1f); Shake = Mathf.Max(Shake, 0.9f * close); }
            if (crocodile.Bit) Burst(jaws, 0.9f, 1.8f, 10);
            if (crocodile.Stuck)
            {
                Burst(jaws, 0.8f, 1.4f, 8);
                if (!toldShore) News = "It is aground, and its mouth is open. Shoot";
                toldShore = true;
            }
            if (crocodile.Freed) Burst(surface, 0.7f, 1.2f, 6);
            if (crocodile.Died) { voice.PlayOneShot(bellow, 0.8f); News = "The crocodile is dead"; }

            void Burst(Vector3 at, float volume, float strength, int count)
            {
                voice.PlayOneShot(splash, volume);
                ripples.Splash(at, 3f + strength);
                puffs.Spray(at + Vector3.up * 0.1f, strength, count);
                Shake = Mathf.Max(Shake, 0.6f * close);
            }

            // The only sign of it under water is what it does to the surface.
            wake -= dt;
            froth -= dt;
            Crocodile.Mood now = crocodile.Now;
            if (wake <= 0f && now != Crocodile.Mood.Dead)
            {
                bool hunting = now == Crocodile.Mood.Stalk;
                wake = now == Crocodile.Mood.Coil ? 0.16f : hunting || now == Crocodile.Mood.Slip ? 0.38f : now == Crocodile.Mood.Aground ? 0.3f : 1.5f;
                // Coiled, small quick rings shiver over its head.
                ripples.Add(now == Crocodile.Mood.Coil ? jaws : Flat(crocodile.Position + Gaze.Forward(crocodile.Yaw) * 1.8f), now == Crocodile.Mood.Coil ? 0.9f : hunting ? 2.2f : 1.7f, hunting || now == Crocodile.Mood.Coil ? 1f : 0.6f);
                if (hunting || now == Crocodile.Mood.Drift) voice.PlayOneShot(lap[laps++ % lap.Length], hunting ? 0.45f : 0.25f);
            }
            if (froth > 0f) return;
            froth = 0.11f;
            if (now == Crocodile.Mood.Coil) puffs.Bubble(jaws + Vector3.up * 0.05f);
            if (now == Crocodile.Mood.Hold || now == Crocodile.Mood.Aground && Random.value < 0.35f) puffs.Spray(jaws, now == Crocodile.Mood.Hold ? 1f : 0.6f, 2);
        }

        public void SetDistance(float distance, float hideBeyond, float shadowBeyond) => view.SetDistance(distance, hideBeyond, shadowBeyond);

        static Vector3 Flat(Vector3 point) => new Vector3(point.x, 0f, point.z);
    }
}
