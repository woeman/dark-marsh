using System;
using System.Threading.Tasks;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// What the machines sound like: every one is heard from where it stands, before it is seen. A warden drags iron, a
    /// crawler ticks, the giant breathes through its pipes and the statue scrapes until it is looked at. A sound that stops is a warning too.
    /// </summary>
    public sealed class Haunting
    {
        /// <summary>One place a sound comes from.</summary>
        sealed class Mouth
        {
            public readonly AudioSource Source;
            readonly Transform at;
            readonly AudioLowPassFilter veil;
            readonly float far;
            float clear = 1f;
            /// <summary>Where it is in the marsh.</summary>
            public Vector3 Point;

            /// <param name="near">Full strength within this many metres.</param>
            /// <param name="far">Nothing at all beyond this.</param>
            public Mouth(Transform parent, string name, float near, float far, int priority)
            {
                var place = new GameObject(name);
                at = place.transform;
                at.SetParent(parent, false);
                this.far = far;
                Source = place.AddComponent<AudioSource>();
                Source.playOnAwake = false;
                Source.spatialBlend = 1f;
                Source.dopplerLevel = 0f;
                Source.spread = 20f;
                Source.priority = priority;
                Source.minDistance = near;
                Source.maxDistance = far;
                Source.rolloffMode = AudioRolloffMode.Custom;
                Source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Falloff(near, far));
                veil = place.AddComponent<AudioLowPassFilter>();
                veil.cutoffFrequency = Brightest;
            }

            const float Brightest = 20000f, Dullest = 2400f;

            /// <summary>Slower than real air, so it can be heard coming, but it ends in true silence.</summary>
            static AnimationCurve Falloff(float near, float far)
            {
                const int count = 24;
                var keys = new Keyframe[count + 1];
                float Level(float share) => Mathf.Pow(Mathf.Min(1f, near / Mathf.Max(near, share * far)), 0.65f) * (1f - share * share * share);
                for (int i = 0; i <= count; i++)
                {
                    float share = i / (float)count, before = Mathf.Max(0f, share - 0.5f / count), after = Mathf.Min(1f, share + 0.5f / count), slope = (Level(after) - Level(before)) / (after - before);
                    keys[i] = new Keyframe(share, Level(share), slope, slope);
                }
                return new AnimationCurve(keys);
            }

            public void Loop(AudioClip clip, float from)
            {
                Source.clip = clip;
                Source.loop = true;
                Source.volume = 0f;
                Source.Play();
                Source.time = clip.length * Mathf.Repeat(from, 1f);
            }

            /// <summary>Heard with the hunter's ears, turned the way the player looks. Behind and far away are both duller.</summary>
            public void Place(Vector3 ears, Vector3 camera, Vector3 looking, float blend)
            {
                Vector3 way = Point - ears;
                at.position = camera + way;
                float distance = way.magnitude, ahead = distance > 0.5f ? Vector3.Dot(way, looking) / distance : 1f;
                float target = Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(-0.6f, 0.25f, ahead)) * Mathf.Lerp(1f, 0.45f, distance / far);
                clear = Mathf.Lerp(clear, target, blend);
                veil.cutoffFrequency = Mathf.Lerp(Dullest, Brightest, clear * clear);
            }
        }

        /// <summary>One small machine: what it does without stopping, and what it does once.</summary>
        sealed class Small
        {
            public Mouth Body, Voice;
            public AutomatonKind Kind;
            public int Step;
            public float Stride, Pace, NextCry;
            public bool Hunting;
        }

        /// <summary>Leaves room for several machines at once without the sum breaking up.</summary>
        const float Loudness = 0.62f;

        readonly Transform world, listener;
        readonly AudioClip wardenStep, wardenScrape, wardenToll, crawlerTicks, crawlerUnfold, crawlerChitter, giantStep, statueSting, statueLunge, heartbeat;
        readonly Mouth giantFeet, giantLungs, giantFace, statueBase, statueMouth, statueCry;
        readonly Mouth[] tolls = new Mouth[3], unfolds = new Mouth[3];
        readonly AudioSource drone, heart;
        readonly Rng rng = new Rng(77);
        Small[] smalls = Array.Empty<Small>();
        Story current;
        int giantStride, tollNext, unfoldNext;
        float dragging, hush = 1f, open = 1f, air, beat;
        bool lunging, breathing, dark;

        public Haunting(Transform world, Transform listener)
        {
            this.listener = listener;
            this.world = new GameObject("Machine voices").transform;
            this.world.SetParent(world, false);

            // The sums touch nothing in the engine, so they can share the cores while Play starts.
            var makers = new Func<float[]>[]
            {
                Voices.WardenStep, Voices.WardenScrape, Voices.WardenToll, Voices.CrawlerTicks, Voices.CrawlerUnfold, Voices.CrawlerChitter, Voices.GiantStep, Voices.GiantBreath,
                Voices.GiantWhisper, Voices.StatueDrag, Voices.StatueBreath, Voices.StatueSting, Voices.StatueLunge, Voices.DreadDrone, Voices.Heartbeat
            };
            var made = new float[makers.Length][];
            Parallel.For(0, makers.Length, i => made[i] = makers[i]());
            int next = 0;
            AudioClip Clip(string name)
            {
                float[] samples = made[next++];
                var clip = AudioClip.Create(name, samples.Length, 1, Voices.Rate, false);
                clip.SetData(samples, 0);
                return clip;
            }
            // In the order they were made.
            wardenStep = Clip("Warden step"); wardenScrape = Clip("Warden scrape"); wardenToll = Clip("Warden toll");
            crawlerTicks = Clip("Crawler ticks"); crawlerUnfold = Clip("Crawler unfolding"); crawlerChitter = Clip("Crawler chitter");
            giantStep = Clip("Giant step");
            AudioClip giantBreath = Clip("Giant breath"), giantWhisper = Clip("Giant whisper"), statueDrag = Clip("Statue drag"), statueBreath = Clip("Statue breath");
            statueSting = Clip("Statue sting"); statueLunge = Clip("Statue lunge");
            AudioClip dread = Clip("Dread");
            heartbeat = Clip("Heartbeat");

            giantFeet = new Mouth(this.world, "Giant feet", 12f, 120f, 40);
            giantLungs = new Mouth(this.world, "Giant lungs", 9f, 65f, 60);
            giantFace = new Mouth(this.world, "Giant face", 8f, 48f, 30);
            statueBase = new Mouth(this.world, "Statue base", 5f, 46f, 20);
            statueMouth = new Mouth(this.world, "Statue mouth", 7f, 18f, 10);
            statueCry = new Mouth(this.world, "Statue cry", 14f, 70f, 10);
            for (int i = 0; i < tolls.Length; i++) tolls[i] = new Mouth(this.world, "Toll", 14f, 100f, 30);
            for (int i = 0; i < unfolds.Length; i++) unfolds[i] = new Mouth(this.world, "Unfolding", 6f, 40f, 30);
            giantLungs.Loop(giantBreath, 0f);
            giantFace.Loop(giantWhisper, 0f);
            statueBase.Loop(statueDrag, 0.3f);
            statueMouth.Loop(statueBreath, 0f);

            AudioSource Inside(string name)
            {
                var place = new GameObject(name);
                place.transform.SetParent(this.world, false);
                var source = place.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.priority = 5;
                return source;
            }
            heart = Inside("Heart");
            drone = Inside("Dread");
            drone.clip = dread;
            drone.loop = true;
            drone.volume = 0f;
            drone.Play();
        }

        /// <summary>A foot is flat on the ground each time a stride passes a quarter turn. The models lift and plant by the same sum.</summary>
        static int StepOf(float stride) => Mathf.FloorToInt(stride / Mathf.PI + 0.5f);

        /// <summary>A new story after a restart: same marsh, new machines, and nothing left over from the last one.</summary>
        void Meet(Story story)
        {
            current = story;
            if (smalls.Length != story.Automatons.Length) Array.Resize(ref smalls, story.Automatons.Length);
            for (int i = 0; i < smalls.Length; i++)
            {
                Automaton machine = story.Automatons[i];
                bool warden = machine.Kind == AutomatonKind.Warden;
                Small small = smalls[i];
                if (small == null || small.Kind != machine.Kind)
                {
                    if (small != null) { small.Body.Source.Stop(); small.Voice.Source.Stop(); }
                    small = smalls[i] = new Small { Kind = machine.Kind };
                    small.Body = new Mouth(world, warden ? "Warden shears" : "Crawler hands", warden ? 4f : 3.5f, warden ? 40f : 32f, 70);
                    small.Voice = new Mouth(world, warden ? "Warden feet" : "Crawler voice", 5f, 44f, 50);
                    // Two of a kind never move in step.
                    small.Body.Loop(warden ? wardenScrape : crawlerTicks, i * 0.382f);
                }
                small.Body.Source.volume = 0f;
                small.Voice.Source.Stop();
                small.Stride = machine.Pose.Stride;
                small.Step = StepOf(small.Stride);
                small.Pace = small.NextCry = 0f;
                small.Hunting = false;
            }
            foreach (Mouth mouth in tolls) mouth.Source.Stop();
            foreach (Mouth mouth in unfolds) mouth.Source.Stop();
            giantFeet.Source.Stop();
            statueCry.Source.Stop();
            giantLungs.Source.volume = giantFace.Source.volume = statueBase.Source.volume = statueMouth.Source.volume = drone.volume = 0f;
            giantStride = StepOf(story.Machine.Stride);
            dragging = beat = 0f;
            hush = 1f;
            lunging = breathing = dark = false;
        }

        public void Tick(float dt, Story story, Vector3 hunter, float insideFogEdge, float quiet = 0f)
        {
            if (story != current) Meet(story);
            // When every light goes out, or a Blank sprite walks nearby, the marsh falls silent.
            float wantHush = story.LightsOut > 0f ? 0f : 1f - Mathf.Clamp01(quiet);
            hush = Mathf.MoveTowards(hush, wantHush, dt * (wantHush < hush ? 12f : 0.7f));
            // By then the statue is somewhere else, so its cry must not follow it there.
            if (story.LightsOut > 0f && !dark) statueCry.Source.Stop();
            dark = story.LightsOut > 0f;
            // The black fog swallows everything.
            open = Mathf.MoveTowards(open, Mathf.Lerp(0.12f, 1f, Mathf.Clamp01((insideFogEdge + 2f) / 6f)), dt * 1.5f);
            air = hush * open * Loudness;

            for (int i = 0; i < smalls.Length; i++)
            {
                if (smalls[i].Kind == AutomatonKind.Warden) Warden(dt, smalls[i], story.Automatons[i]);
                else Crawler(dt, smalls[i], story.Automatons[i]);
            }
            foreach (Vector3 at in story.Tolls) Sound(tolls, ref tollNext, wardenToll, at + Vector3.up * 2.4f);
            foreach (Vector3 at in story.Unfolds) Sound(unfolds, ref unfoldNext, crawlerUnfold, at + Vector3.up * 0.5f);
            Giant(dt, story);
            Statue(dt, story.Mourner);
            // On the last hit the heart does not settle.
            Fear(dt, story.Health == 1 ? Mathf.Max(story.Dread, 0.65f) : story.Dread);

            Vector3 ears = hunter + Vector3.up * 1.6f, camera = listener.position, looking = listener.forward;
            float blend = 1f - Mathf.Exp(-dt * 9f);
            foreach (Small small in smalls) { small.Body.Place(ears, camera, looking, blend); small.Voice.Place(ears, camera, looking, blend); }
            foreach (Mouth mouth in tolls) { mouth.Source.volume = air; mouth.Place(ears, camera, looking, blend); }
            foreach (Mouth mouth in unfolds) { mouth.Source.volume = air; mouth.Place(ears, camera, looking, blend); }
            giantFeet.Place(ears, camera, looking, blend);
            giantLungs.Place(ears, camera, looking, blend);
            giantFace.Place(ears, camera, looking, blend);
            statueBase.Place(ears, camera, looking, blend);
            statueMouth.Place(ears, camera, looking, blend);
            statueCry.Place(ears, camera, looking, blend);
        }

        void Sound(Mouth[] mouths, ref int next, AudioClip clip, Vector3 at)
        {
            Mouth mouth = mouths[next];
            next = (next + 1) % mouths.Length;
            mouth.Point = at;
            // Two woken by the same bell must not crack in unison.
            mouth.Source.pitch = rng.Range(0.93f, 1.05f);
            mouth.Source.PlayOneShot(clip, 1f);
        }

        /// <summary>Eases a loop to a level, before the hush and the fog take their share.</summary>
        void Ease(Mouth mouth, float level, float step) => mouth.Source.volume = Mathf.MoveTowards(mouth.Source.volume, level * air, step);

        void Warden(float dt, Small small, Automaton machine)
        {
            small.Voice.Point = machine.Root + Vector3.up * 0.2f;
            small.Body.Point = machine.Root + Vector3.up * 0.8f;
            small.Voice.Source.volume = air;
            float gait = machine.Broken ? 0f : machine.Pose.StrideAmount;
            // The shears only drag while it walks. When it stops to look, the scrape stops.
            Ease(small.Body, gait * Mathf.Lerp(0.5f, 0.8f, machine.Pose.Anger), dt * 5f);
            small.Body.Source.pitch = Mathf.Lerp(0.92f, 1.22f, machine.Pose.Anger);
            int step = StepOf(machine.Pose.Stride);
            if (step == small.Step) return;
            small.Step = step;
            if (gait < 0.3f) return;
            small.Voice.Source.pitch = rng.Range(0.92f, 1.05f) + machine.Pose.Anger * 0.1f;
            small.Voice.Source.PlayOneShot(wardenStep, gait * rng.Range(0.75f, 0.95f));
        }

        void Crawler(float dt, Small small, Automaton machine)
        {
            small.Voice.Point = small.Body.Point = machine.Root + Vector3.up * 0.5f;
            small.Voice.Source.volume = air;
            float moved = machine.Pose.Stride - small.Stride;
            small.Stride = machine.Pose.Stride;
            // Played as fast as the hands land, up to where bone would turn to a whistle.
            if (dt > 0f && moved > 0f) small.Pace = Mathf.Lerp(small.Pace, moved / dt * 2f / Mathf.PI / Voices.CrawlerStepsPerSecond, 1f - Mathf.Exp(-dt * 10f));
            float level = machine.Broken || machine.Pose.Folded > 0f ? 0f : machine.Pose.StrideAmount * Mathf.Lerp(0.6f, 0.95f, machine.Pose.Anger), pitch = Mathf.Clamp(small.Pace, 0.8f, 1.9f);
            // Asleep, it still drums its fingers, slowly, just loud enough to be found by someone listening.
            if (machine.Asleep && !machine.Broken) { level = 0.17f; pitch = 0.5f; }
            Ease(small.Body, level, dt * 5f);
            small.Body.Source.pitch = pitch;

            bool hunting = machine.Gaze.Hunting && !machine.Broken;
            if (hunting && !small.Hunting) small.NextCry = 0f;
            small.Hunting = hunting;
            if (!hunting || (small.NextCry -= dt) > 0f) return;
            small.NextCry = rng.Range(1.7f, 3.4f);
            small.Voice.Source.pitch = rng.Range(0.85f, 1.12f);
            small.Voice.Source.PlayOneShot(crawlerChitter, 0.9f);
        }

        void Giant(float dt, Story story)
        {
            MachineModel.Pose pose = story.Machine;
            Vector3 root = story.MachineRoot;
            float peer = Mathf.SmoothStep(0f, 1f, pose.Peer), alive = 1f - pose.Broken;
            giantFeet.Point = root;
            giantLungs.Point = root + Vector3.up * 5f;
            giantFace.Point = root + Gaze.Forward(story.MachineYaw + pose.Look) * Mathf.Lerp(1f, 4f, peer) + Vector3.up * Mathf.Lerp(8f, 2f, peer);
            giantFeet.Source.volume = air;

            int step = StepOf(pose.Stride);
            if (step != giantStride && pose.StrideAmount > 0.3f && alive >= 1f)
            {
                giantFeet.Source.pitch = rng.Range(0.92f, 1.04f);
                giantFeet.Source.PlayOneShot(giantStep, Mathf.Lerp(0.6f, 0.85f, pose.StrideAmount));
            }
            giantStride = step;

            // Mud chokes it and broken pipes leak. It holds its breath to scream, and to listen.
            bool leaking = story.Broken(WeakPoint.Pipes);
            float breath = Mathf.InverseLerp(0.4f, 1f, pose.Rise) * alive * (1f - peer) * (1f - pose.Scream) * (leaking ? 0.55f : 0.85f);
            Ease(giantLungs, breath, dt * 1.6f);
            giantLungs.Source.pitch = (1f + 0.22f * pose.Anger - 0.2f * pose.Choked) * (leaking ? 0.84f : 1f) * Mathf.Lerp(0.5f, 1f, alive);
            if (story.MachinePeered) giantFace.Source.time = 0f;
            Ease(giantFace, peer * alive * 0.95f, dt * 2.5f);
        }

        void Statue(float dt, Mourner statue)
        {
            statueBase.Point = statue.Root + Vector3.up * 0.2f;
            statueMouth.Point = statue.Root + Vector3.up * 1.7f;
            statueCry.Point = statueMouth.Point;
            statueCry.Source.volume = open * Loudness * 1.2f;
            bool stone = statue.Seen || statue.Broken;

            // It moves in small starts at walking pace, so the scrape carries over the gaps. Being looked at cuts it dead.
            dragging = stone ? 0f : statue.Moving ? 0.18f : Mathf.Max(0f, dragging - dt);
            if (stone) statueBase.Source.volume = 0f;
            else Ease(statueBase, dragging > 0f ? 0.9f : 0f, dt * 9f);

            bool breathes = !stone && statue.Breath > 0f;
            // Always from the start, so the first thing heard is the breath going in.
            if (breathes && !breathing) statueMouth.Source.time = 0f;
            breathing = breathes;
            if (stone) statueMouth.Source.volume = 0f;
            else Ease(statueMouth, breathes ? Mathf.Lerp(0.45f, 1f, statue.Breath) : 0f, dt * 6f);
            statueMouth.Source.pitch = Mathf.Lerp(0.95f, 1.3f, statue.Breath * statue.Breath);

            if (statue.Startled && !statue.Lunging) statueCry.Source.PlayOneShot(statueSting, 0.9f);
            if (statue.Lunging && !lunging) statueCry.Source.PlayOneShot(statueLunge, 1f);
            lunging = statue.Lunging;
        }

        void Fear(float dt, float dread)
        {
            drone.volume = Mathf.MoveTowards(drone.volume, 0.42f * Mathf.Pow(dread, 1.4f) * hush, dt * (hush < 1f ? 25f : 1f));
            beat -= dt;
            float fear = Mathf.InverseLerp(0.38f, 1f, dread);
            if (fear <= 0f || beat > 0f) return;
            beat = Mathf.Lerp(1.1f, 0.48f, fear);
            heart.PlayOneShot(heartbeat, Mathf.Lerp(0.12f, 0.55f, fear));
        }
    }
}
