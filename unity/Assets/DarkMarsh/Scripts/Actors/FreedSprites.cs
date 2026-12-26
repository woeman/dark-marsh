using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Sprites that have left a broken cage: they burst, then rise, hunt, or go back to work.</summary>
    public sealed class FreedSprites
    {
        public const float BurstTime = 0.8f, RiseTime = 6f, RiseReach = 25f;
        public const float DartSpeed = 6f, WindUp = 0.7f, ReelTime = 1.5f, SpiteLife = 14f;
        public const float BlankDrift = 2f, FollowSpeed = 2.6f, Touch = 1.2f, DeepWater = 1.15f;
        public const int SmallHost = 0, StatueHost = 5, GiantHost = 6;

        public readonly List<HitBody> Hits = new List<HitBody>();

        readonly List<Sprite> live = new List<Sprite>();
        readonly Story story;
        int nextId = 1;

        public FreedSprites(Story story) => this.story = story;

        public void Clear()
        {
            live.Clear();
            Hits.Clear();
        }

        /// <summary>A cage has broken. The sprite always bursts first, so the hunter has time to react.</summary>
        public void Free(int host, SoulKind kind, Vector3 from, float size)
        {
            var sprite = new Sprite(nextId++, host, kind, from, size);
            live.Add(sprite);
            if (kind != SoulKind.Rising) Hits.Add(sprite.Body);
        }

        public void Tick(float dt, in Presence hunter)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Sprite sprite = live[i];
                sprite.Tick(dt, hunter, story, this);
                if (!sprite.Gone && sprite.Position.y < 1.4f && story.Crocodile.TakeSprite(sprite.Position)) sprite.Taken();
                if (!sprite.Gone) continue;
                Hits.Remove(sprite.Body);
                live.RemoveAt(i);
            }
            Place();
        }

        /// <summary>A warden's toll calls every Blank sprite toward it.</summary>
        public void Toll(Vector3 at)
        {
            foreach (Sprite sprite in live) sprite.HearToll(at);
        }

        public void Place()
        {
            foreach (Sprite sprite in live) sprite.Body.Place(sprite.Position, sprite.Yaw, sprite.Hittable);
        }

        public void CopyTo(List<FreedSprite> drawn)
        {
            drawn.Clear();
            foreach (Sprite sprite in live) drawn.Add(sprite.Drawn);
        }

        /// <summary>A rising sprite still climbing, if any. Small machines look at it and their lights go out.</summary>
        public bool Rising(out Vector3 at)
        {
            foreach (Sprite sprite in live)
                if ((sprite.Kind == SoulKind.Rising || sprite.Phase == SpritePhase.Ascending) && sprite.Phase == SpritePhase.Ascending)
                {
                    at = sprite.Position;
                    return true;
                }
            at = Vector3.zero;
            return false;
        }

        /// <summary>The nearest empty cage other than the one this sprite left, or -1.</summary>
        public int CageFor(int host, Vector3 from)
        {
            int best = -1;
            float away = 999f;
            for (int i = 0; i < story.Automatons.Length; i++)
            {
                if (i == host || !story.Automatons[i].Hollow) continue;
                float d = Gaze.Flat(from, story.Automatons[i].Position);
                if (d >= away) continue;
                away = d;
                best = i;
            }
            if (host != StatueHost && story.Mourner.Hollow)
            {
                float d = Gaze.Flat(from, story.Mourner.Position);
                if (d < away) best = StatueHost;
            }
            return best;
        }

        public Vector3 CageAt(int host)
        {
            if (host == StatueHost) return story.Mourner.Root + Vector3.up * 2.3f;
            Automaton machine = story.Automatons[host];
            return machine.Root + Vector3.up * (machine.Kind == AutomatonKind.Crawler ? 0.7f : 1.9f);
        }

        public void Raise(int host)
        {
            if (host == StatueHost) story.Mourner.Raise();
            else if (host >= 0 && host < story.Automatons.Length) story.Automatons[host].Raise();
        }

        /// <summary>One freed sprite and the body an arrow can hit.</summary>
        internal sealed class Sprite
        {
            public readonly int Id, Host;
            public readonly SoulKind Kind;
            public readonly SpriteHit Body;
            public Vector3 Position;
            public float Yaw, Size, Age, Heat = 1f, Health;
            public SpritePhase Phase = SpritePhase.Bursting;
            public bool Gone;

            readonly Vector3 from;
            float phaseAge, huntAge, reel, wind, dart;
            int arrows, cage = -1;
            bool healed, struck, mercy;
            int stillBurst, burstFrames;
            Vector3 heading;

            public Sprite(int id, int host, SoulKind kind, Vector3 from, float size)
            {
                Id = id;
                Host = host;
                Kind = kind;
                Size = size;
                this.from = Position = from;
                Health = kind == SoulKind.Spiteful ? 2f : 1f;
                Body = new SpriteHit(this);
                heading = Vector3.forward;
            }

            public bool Hittable => !Gone && Kind != SoulKind.Rising && !mercy && Phase != SpritePhase.Bursting && Phase != SpritePhase.Fading;

            public FreedSprite Drawn => new FreedSprite
            {
                Id = Id, Kind = Kind, Phase = Phase, Position = Position,
                Yaw = Yaw, Size = Size, Age = Age, PhaseShare = Share, Heat = Heat
            };

            float Share
            {
                get
                {
                    float span = Phase == SpritePhase.Bursting ? BurstTime : Phase == SpritePhase.Ascending ? RiseTime
                        : Phase == SpritePhase.WindingUp ? WindUp : Phase == SpritePhase.Reeling ? ReelTime
                        : Phase == SpritePhase.Fading ? 0.8f : Mathf.Max(0.01f, Kind == SoulKind.Spiteful ? SpiteLife : 8f);
                    return Mathf.Clamp01(phaseAge / span);
                }
            }

            public void Wound(float force)
            {
                if (!Hittable || force < 0.97f) return;
                arrows++;
                if (Kind == SoulKind.Blank || arrows >= 2) { Fade(); return; }
                Health = 1f;
                Reel();
            }

            public void Taken() => Fade();

            public void HearToll(Vector3 at)
            {
                if (Kind != SoulKind.Blank || Gone) return;
                toll = at;
                tollLeft = 6f;
            }

            Vector3 toll;
            float tollLeft;

            public void Tick(float dt, in Presence hunter, Story story, FreedSprites flock)
            {
                Age += dt;
                phaseAge += dt;
                if (Phase == SpritePhase.Bursting) { Burst(dt, story); return; }
                if (Phase == SpritePhase.Fading) { Heat = Mathf.Max(0f, Heat - dt / 0.8f); if (phaseAge >= 0.8f) Gone = true; return; }
                if (Kind == SoulKind.Rising || mercy) Climb(dt, story);
                else if (Kind == SoulKind.Spiteful) Hunt(dt, hunter, story);
                else Work(dt, hunter, story, flock);
            }

            void Burst(float dt, Story story)
            {
                Position = from + Vector3.up * (phaseAge / BurstTime) * 0.7f;
                Heat = 1f;
                burstFrames++;
                if (story.HunterStill && story.BowDown) stillBurst++;
                if (phaseAge < BurstTime) return;
                phaseAge = 0f;
                // Standing still with the bow down for the whole burst: one Spiteful sprite in four hesitates, then rises.
                bool stood = burstFrames > 1 && stillBurst >= burstFrames - 1;
                if (Kind == SoulKind.Spiteful && stood && (story.Seed + Id) % 4 == 0) { mercy = true; Enter(SpritePhase.Ascending); return; }
                if (Kind == SoulKind.Rising || mercy) Enter(SpritePhase.Ascending);
                else if (Kind == SoulKind.Spiteful) Enter(SpritePhase.Hunting);
                else Enter(SpritePhase.Returning);
            }

            void Climb(float dt, Story story)
            {
                if (!healed) { story.Mend(); healed = true; }
                Position += Vector3.up * (8f * dt);
                Heat = 1f - Share;
                if (phaseAge >= RiseTime) Fade();
            }

            void Hunt(float dt, in Presence hunter, Story story)
            {
                huntAge += dt;
                Heat = Mathf.Clamp01(1f - huntAge / SpiteLife);
                if (huntAge >= SpiteLife) { Fade(); return; }
                if (MarshMap.DepthAt(Position) >= DeepWater) { Fade(); return; }
                bool under = hunter.Hidden && MarshMap.DepthAt(hunter.Position) >= HunterMotion.DiveWaterLeast;
                bool spare = story.Spared(hunter) || under;
                if (Phase == SpritePhase.Reeling)
                {
                    reel -= dt;
                    if (reel <= 0f) Enter(SpritePhase.Hunting);
                    return;
                }
                Vector3 prey = hunter.Position;
                float away = Gaze.Flat(Position, prey);
                if (Phase == SpritePhase.WindingUp)
                {
                    wind += dt;
                    Yaw = Gaze.YawTo(Position, prey);
                    if (wind >= WindUp) { Enter(SpritePhase.Striking); dart = 0f; struck = false; }
                    return;
                }
                if (Phase == SpritePhase.Striking)
                {
                    dart += dt;
                    Step(Gaze.Forward(Yaw) * DartSpeed * dt);
                    if (!struck && Bait(story)) { struck = true; Reel(); return; }
                    if (!spare && !struck && Gaze.Flat(Position, prey) < Touch) { story.CatchSprite(Position); struck = true; Reel(); return; }
                    if (dart > 0.55f) Enter(SpritePhase.Hunting);
                    story.Hear(Position, 7f);
                    return;
                }
                if (spare) return;
                Yaw = Gaze.YawTo(Position, prey);
                if (away > 2.4f) Step(Gaze.Forward(Yaw) * DartSpeed * dt);
                else { Enter(SpritePhase.WindingUp); wind = 0f; }
                story.Hear(Position, 7f);
            }

            void Work(float dt, in Presence hunter, Story story, FreedSprites flock)
            {
                Heat = 1f;
                tollLeft = Mathf.Max(0f, tollLeft - dt);
                if (tollLeft > 0f)
                {
                    Yaw = Gaze.YawTo(Position, toll);
                    Step(Gaze.Forward(Yaw) * BlankDrift * dt);
                    return;
                }
                if (cage < 0 || !StillHollow(cage, story)) cage = flock.CageFor(Host, Position);
                if (cage >= 0)
                {
                    Enter(SpritePhase.Returning);
                    Vector3 goal = flock.CageAt(cage);
                    Yaw = Gaze.YawTo(Position, goal);
                    Vector3 flat = goal - Position;
                    flat.y = 0f;
                    if (flat.sqrMagnitude > 0.0001f) heading = flat.normalized;
                    Step(heading * BlankDrift * dt);
                    Position = new Vector3(Position.x, Mathf.MoveTowards(Position.y, goal.y, BlankDrift * dt), Position.z);
                    if (Gaze.Flat(Position, goal) < 1.1f) { flock.Raise(cage); Gone = true; }
                    return;
                }
                Enter(SpritePhase.Hunting);
                Vector3 prey = hunter.Position;
                Yaw = Gaze.YawTo(Position, prey);
                if (!story.Spared(hunter) && Gaze.Flat(Position, prey) > 1.4f) Step(Gaze.Forward(Yaw) * FollowSpeed * dt);
                if (!story.Spared(hunter) && Gaze.Flat(Position, prey) < Touch) story.CatchSprite(Position);
            }

            static bool StillHollow(int host, Story story) =>
                host == StatueHost ? story.Mourner.Hollow : host >= 0 && host < story.Automatons.Length && story.Automatons[host].Hollow;

            void Step(Vector3 delta)
            {
                Vector3 next = Position + delta;
                Vector3 pushed = MarshMap.PushOut(new Vector3(next.x, 0f, next.z), 0.38f);
                Position = new Vector3(pushed.x, next.y, pushed.z);
            }

            /// <summary>A dart that meets a living machine spends itself on the cage instead of the hunter.</summary>
            bool Bait(Story story)
            {
                foreach (Automaton machine in story.Automatons)
                {
                    if (machine.Broken || Gaze.Flat(Position, machine.Position) > Touch + 0.5f) continue;
                    machine.Wound(1f, Position);
                    return true;
                }
                if (!story.Mourner.Broken && story.Mourner.Awake && Gaze.Flat(Position, story.Mourner.Position) < Touch + 0.7f)
                {
                    story.Mourner.Wound(1f, Position);
                    return true;
                }
                return false;
            }

            void Reel()
            {
                Enter(SpritePhase.Reeling);
                reel = ReelTime;
            }

            void Fade()
            {
                Enter(SpritePhase.Fading);
                Heat = Mathf.Min(Heat, 0.4f);
            }

            void Enter(SpritePhase phase)
            {
                Phase = phase;
                phaseAge = 0f;
            }
        }
    }

    /// <summary>A hostile sprite's hit body, so arrows reach it the same way as a machine.</summary>
    public sealed class SpriteHit : HitBody
    {
        static readonly Rig Shared = Make();
        static readonly Part Core = Shared.Parts[0];
        readonly FreedSprites.Sprite sprite;

        internal SpriteHit(FreedSprites.Sprite sprite) : base(Shared, 1f, 3.2f)
        {
            this.sprite = sprite;
            Add(Core, Vector3.zero, Vector3.up * 0.2f, 0.42f, WeakPoint.Cage);
        }

        static Rig Make()
        {
            var rig = new Rig();
            rig.Add("Sprite", null, Vector3.zero);
            return rig;
        }

        public override bool CanWound(WeakPoint weak) => sprite.Hittable;
        public override void Wound(WeakPoint weak, float force) => sprite.Wound(force);
    }
}
