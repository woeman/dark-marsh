using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The weeping statue by the drag marks. It has no light and never moves while the player can see it. Once the hunter has
    /// walked past, it follows whenever it is out of the picture, stops just behind them and breathes. Someone who does not
    /// turn round in time is taken. Looking at it is the whole defence.
    /// </summary>
    public sealed class Mourner
    {
        /// <summary>Faster than a walk and slower than a run.</summary>
        public const float Speed = 3.2f;
        /// <summary>Seconds it breathes behind the hunter before it lunges.</summary>
        public const float BreathTime = 3.5f;
        public const float Follow = 46f, Tether = 36f, StandOff = 7f, BreathReach = 9.2f, FullHealth = 3f;
        const float LungeSpeed = 15f, HalfWidth = 1.45f, Wade = 1f;

        public readonly Vector3 Home;
        public Vector3 Position;
        public float Yaw, Health = FullHealth;
        public MournerModel.Pose Pose;

        /// <summary>It has let go of its face and is following.</summary>
        public bool Awake { get; private set; }
        /// <summary>Some part of it is in the picture, so it is stone.</summary>
        public bool Seen { get; private set; }
        /// <summary>It is dragging itself through the marsh this frame. The scrape is the only warning.</summary>
        public bool Moving { get; private set; }
        /// <summary>0 to 1: how close it is to lunging.</summary>
        public float Breath { get; private set; }
        public bool Lunging => lunge > 0f;
        public bool Broken => Health <= 0f;
        /// <summary>A blank sprite has already climbed back in once. The cage stays empty after that.</summary>
        public bool Raised { get; private set; }
        /// <summary>The empty cage a blank sprite can climb into. Each machine can be raised only once.</summary>
        public bool Hollow => Broken && !Raised;

        /// <summary>True for one frame. Startled: the player has just found it standing much closer than before.</summary>
        public bool Landed, Startled;
        /// <summary>Stay true until the story has passed them on. Blinked: every light goes out and it has moved.</summary>
        public bool Broke, Blinked;

        bool passed;
        float lunge, rest, lastSeenAt = 99f;

        public Vector3 Root => new Vector3(Position.x, MarshMap.Height(Position.x, Position.z), Position.z);

        public Mourner(Vector3 home, float yaw)
        {
            Home = Position = home;
            Yaw = yaw;
        }

        /// <summary>True when any part of it could be on screen. Trunks and the hut hide it.</summary>
        public bool InView(in Presence hunter)
        {
            float distance = Gaze.Flat(hunter.View, Position), yaw = Gaze.YawTo(hunter.View, Position);
            // Right behind the camera it is out of the picture, however close.
            if (distance < 0.5f) return true;
            float half = Mathf.Atan2(HalfWidth, distance) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(hunter.ViewYaw, yaw)) > hunter.ViewHalf + half + 2f) return false;
            for (int i = -1; i <= 1; i++) if (MarshMap.Sight(hunter.View, Gaze.Forward(yaw + i * half), distance) >= distance - 0.6f) return true;
            return false;
        }

        public void Wound(float force, Vector3 from)
        {
            if (Broken || !Awake) return;
            Health = Mathf.Max(0f, Health - force);
            if (Health < 0.05f) Health = 0f;
            Breath = 0f;
            if (Broken) { Broke = Pose.Empty = true; return; }
            // The lights go out for a moment, and it is nearer.
            float gap = Gaze.Flat(Position, from) - StandOff;
            if (force < 0.5f || gap < 0.5f) return;
            Vector3 next = Position + Gaze.Forward(Gaze.YawTo(Position, from)) * Mathf.Min(3.5f, gap);
            if (!CanStand(next)) return;
            Position = MarshMap.PushOut(next, 0.8f);
            Blinked = true;
            Shape(from);
        }

        bool CanStand(Vector3 point) => MarshMap.DepthAt(point) < Wade && Gaze.Flat(point, Home) < Tether;

        /// <summary>Each time the player looks away it settles into a worse pose. It is never seen changing.</summary>
        void Shape(Vector3 hunter)
        {
            float distance = Gaze.Flat(Position, hunter);
            Pose.Reach = Mathf.Clamp01(1f - (distance - StandOff) / 16f);
            Yaw = Gaze.YawTo(Position, hunter);
        }

        /// <param name="calm">Nothing attacks: the hunter is down, or the scene is won.</param>
        public void Tick(float dt, in Presence hunter, bool calm)
        {
            Landed = Moving = Startled = false;
            Pose.SpriteTime += dt;
            if (Broken)
            {
                Seen = false;
                Pose.Broken = Mathf.MoveTowards(Pose.Broken, 1f, dt / 1.6f);
                return;
            }
            float distance = Gaze.Flat(Position, hunter.Position);
            bool seen = InView(hunter);
            bool found = seen && !Seen;
            Seen = seen;
            if (!Awake)
            {
                passed |= distance < 13f;
                // It waits until the hunter has gone by and is looking the other way.
                if (passed && distance > 14f && !Seen && !calm) Awake = true;
                return;
            }
            if (found)
            {
                Startled = distance < 16f && distance < lastSeenAt - 3f;
                lastSeenAt = distance;
            }
            if (lunge > 0f)
            {
                lunge -= dt;
                Pose.Lunge = Mathf.MoveTowards(Pose.Lunge, 1f, dt * 6f);
                Yaw = Gaze.YawTo(Position, hunter.Position);
                Position += Gaze.Forward(Yaw) * Mathf.Min(LungeSpeed * dt, Mathf.Max(0f, distance - 1.3f));
                if (Gaze.Flat(Position, hunter.Position) < 1.7f) { Landed = true; Vanish(); }
                else if (lunge <= 0f) Vanish();
                return;
            }
            rest = Mathf.Max(0f, rest - dt);
            bool dry = MarshMap.DepthAt(hunter.Position) < Wade, prey = !calm && !hunter.Hidden && dry && rest <= 0f;
            if (Seen) { Breath = Mathf.Max(0f, Breath - dt * 1.6f); return; }

            Pose.Time += dt;
            if (prey && distance < BreathReach)
            {
                Shape(hunter.Position);
                Breath += dt / BreathTime;
                if (Breath >= 1f) { Breath = 0f; lunge = 0.75f; Pose.Reach = 1f; }
            }
            else Breath = Mathf.Max(0f, Breath - dt * 0.8f);
            bool follow = prey && distance < Follow && Gaze.Flat(hunter.Position, Home) < Tether + StandOff;
            Vector3 goal = follow ? hunter.Position : Home;
            float gap = Gaze.Flat(Position, goal);
            if (gap <= (follow ? StandOff : 0.6f)) return;
            Vector3 next = MarshMap.PushOut(Position + Gaze.Forward(Gaze.YawTo(Position, goal)) * Mathf.Min(Speed * (Raised ? 1.45f : 1f) * dt, gap), 0.8f);
            next.y = 0f;
            if (MarshMap.DepthAt(next) >= Wade && MarshMap.DepthAt(next) >= MarshMap.DepthAt(Position)) return;
            Position = next;
            Moving = true;
            Shape(follow ? hunter.Position : hunter.View);
        }

        /// <summary>After it has taken its toll the lights blink and it is back where it wept.</summary>
        void Vanish()
        {
            lunge = 0f;
            rest = 12f;
            Pose.Lunge = Pose.Reach = Breath = 0f;
            Position = Home;
            lastSeenAt = 99f;
            Blinked = true;
        }

        public void Calm()
        {
            if (!Broken && Awake) Vanish();
            Blinked = false;
        }

        /// <summary>A blank sprite takes the empty cage. One arrow of health, and a faster walk.</summary>
        public void Raise()
        {
            if (!Hollow) return;
            Raised = true;
            Health = 1f;
            Broke = Pose.Empty = false;
            Pose.Broken = 0f;
            Awake = true;
        }
    }

    /// <summary>The statue's hit blocks. Its caged sprite is the only weak point, and its hands cover it until it wakes.</summary>
    public sealed class MournerBody : HitBody
    {
        public readonly Mourner Machine;
        public Vector3 Shooter;

        public MournerBody(MournerModel model, Mourner machine) : base(model, 1f, 5f)
        {
            Machine = machine;
            Vector3 cage = model.CageMiddle;
            // The arms come first: while it weeps they are in front of the arch.
            for (int i = 0; i < 2; i++)
            {
                Add(model.Arms[i], Vector3.zero, model.Middles[i].RestPosition, 0.12f);
                Add(model.Middles[i], Vector3.zero, model.Forearms[i].RestPosition, 0.1f);
                Add(model.Forearms[i], Vector3.zero, model.Hands[i].RestPosition, 0.07f);
                Add(model.Hands[i], P(0f, -0.04f, 0f), P(0f, -0.3f, 0.03f), 0.08f);
            }
            Add(model.Body, cage + P(0f, -0.12f, 0.09f), cage + P(0f, 0.18f, 0.08f), 0.2f, WeakPoint.Cage);
            Add(model.Head, P(0f, 0.08f, 0.01f), P(0f, 0.26f, 0.01f), 0.18f);
            Add(model.Body, P(0f, 0f, -0.05f), P(0f, 0.85f, -0.07f), 0.24f);
            Add(model.Waist, P(0f, -0.1f, 0f), P(0f, 0.5f, 0f), 0.26f);
            Add(model.Skirt, P(0f, 0.35f, -0.04f), P(0f, 1.1f, 0f), 0.34f);
        }

        public override bool CanWound(WeakPoint weak) => Machine.Awake && !Machine.Broken;
        public override void Wound(WeakPoint weak, float force) => Machine.Wound(force, Shooter);
    }
}
