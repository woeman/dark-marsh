using UnityEngine;

namespace DarkMarsh
{
    /// <summary>One small machine on patrol: walks its route, looks where its light points, and chases only what it has clearly seen.</summary>
    public sealed class Automaton
    {
        public readonly AutomatonKind Kind;
        public readonly Gaze Gaze;
        public Vector3 Position;
        public float Yaw, Health;
        public AutomatonModel.Pose Pose;
        /// <summary>True for one frame.</summary>
        public bool Landed;
        /// <summary>Stay true until the story has passed them on, since an arrow can set them between ticks.</summary>
        public bool Broke, Tolled, Unfolded;
        public Vector3 ImpactPoint;

        readonly Vector3[] route;
        readonly float walk, chase, reach, windUp;
        int next;
        float pause, strike, toll, tollRest, summoned;
        bool unfolding;
        bool rang;
        Vector3 summons;

        /// <summary>How long a warden stands and tolls before it gives chase. The hunter's head start.</summary>
        public const float TollTime = 1.3f;
        const float UnfoldTime = 1.5f, WakeReach = 6f, WakeReachLow = 3.2f;

        /// <summary>Folded up in the water with its light out. It cannot see, but it feels someone come close.</summary>
        public bool Asleep => Pose.Folded >= 1f && !unfolding;

        public bool Broken => Health <= 0f;
        /// <summary>A blank sprite has already climbed back in once. The cage stays empty after that.</summary>
        public bool Raised { get; private set; }
        public float SpriteSize => Kind == AutomatonKind.Crawler ? 0.42f : 0.64f;
        public Vector3 Root => new Vector3(Position.x, MarshMap.Height(Position.x, Position.z), Position.z);
        /// <summary>The empty cage a blank sprite can climb into. Each machine can be raised only once.</summary>
        public bool Hollow => Broken && !Raised;

        public Automaton(AutomatonKind kind, params Vector3[] route)
        {
            Kind = kind;
            this.route = route;
            bool small = kind == AutomatonKind.Crawler;
            Gaze = new Gaze(0f, small ? 10f : 14f, small ? 24f : 20f) { Open = true };
            Health = small ? 1f : 2f;
            walk = small ? 1.3f : 1.1f;
            // Slower than a running hunter, so running away always works.
            chase = small ? 3.6f : 2.9f;
            reach = small ? 1.3f : 2.1f;
            windUp = small ? 0.7f : 1f;
            Position = route[0];
            next = 1 % route.Length;
            Yaw = Gaze.YawTo(route[0], route[next]);
            Pose.Time = route[0].x;
        }

        /// <summary>Lies in the water with its light out until something wakes it.</summary>
        public Automaton Sleeping()
        {
            Pose.Folded = 1f;
            Gaze.Open = false;
            return this;
        }

        public void Wake()
        {
            if (Broken || !Asleep) return;
            unfolding = Unfolded = true;
        }

        /// <summary>A warden's toll. The machine wakes and comes to look, but has not seen anything yet.</summary>
        public void Summon(Vector3 point)
        {
            if (Broken) return;
            Wake();
            summons = point;
            summoned = 9f;
        }

        public void Wound(float force, Vector3 from)
        {
            if (Broken) return;
            Wake();
            Pose.Flinch = 1f;
            Health = Mathf.Max(0f, Health - force);
            if (Health < 0.05f) Health = 0f;
            strike = toll = Pose.Toll = 0f;
            Gaze.Hear(from, 5f);
            if (!Broken) return;
            Broke = Pose.Empty = true;
            Gaze.Open = false;
            Gaze.Calm();
        }

        public void Tick(float dt, in Presence hunter)
        {
            Landed = false;
            Pose.Flinch = Mathf.MoveTowards(Pose.Flinch, 0f, dt * 2.5f);
            if (Broken)
            {
                Pose.Broken = Mathf.MoveTowards(Pose.Broken, 1f, dt / 0.9f);
                return;
            }
            Pose.Time += dt;
            if (Pose.Folded > 0f)
            {
                Gaze.Eye = Position;
                if (Asleep && !hunter.Hidden && Gaze.Flat(Position, hunter.Position) < (hunter.Low ? WakeReachLow : WakeReach)) Wake();
                if (unfolding) Pose.Folded = Mathf.Max(0f, Pose.Folded - dt / UnfoldTime);
                if (Pose.Folded > 0f) return;
                unfolding = false;
                Gaze.Open = true;
                // It comes up facing whatever woke it.
                Gaze.Hear(summoned > 0f ? summons : hunter.Position);
            }
            tollRest -= dt;
            summoned = Gaze.Hunting ? 0f : Mathf.Max(0f, summoned - dt);
            Gaze.Eye = Position;
            Gaze.Yaw = Yaw + Pose.Look;
            Gaze.Tick(dt, hunter);
            Pose.Anger = Mathf.MoveTowards(Pose.Anger, Gaze.Hunting ? 1f : 0f, dt * 2f);

            if (Gaze.Found && Kind == AutomatonKind.Warden && tollRest <= 0f) { toll = TollTime; tollRest = 14f; }
            float speed = 0f, look = Mathf.Sin(Pose.Time * 0.7f) * 16f;
            if (toll > 0f)
            {
                toll = Mathf.Max(0f, toll - dt);
                float done = 1f - toll / TollTime;
                Tolled |= done >= 0.4f && !rang;
                rang = done >= 0.4f && toll > 0f;
                Pose.Toll = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(done / 0.4f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((1f - done) / 0.25f));
                look = 0f;
            }
            else if (strike > 0f || Gaze.Hunting && Gaze.Seeing && Gaze.Flat(Position, hunter.Position) < reach + 0.3f)
            {
                strike += dt;
                Pose.Strike = strike < windUp ? strike / windUp : strike < windUp + 0.14f ? 1f + (strike - windUp) / 0.14f : Mathf.Max(0f, 2f - Mathf.Max(0f, strike - windUp - 0.5f) / 0.45f);
                if (strike >= windUp + 0.14f && strike - dt < windUp + 0.14f)
                {
                    Landed = true;
                    ImpactPoint = Position + Gaze.Forward(Yaw) * reach;
                }
                if (strike > windUp + 1.5f) strike = 0f;
                look = 0f;
            }
            else if (Gaze.Hunting)
            {
                Yaw = Mathf.MoveTowardsAngle(Yaw, Gaze.YawTo(Position, Gaze.LastSeen), 150f * dt);
                look = Mathf.Clamp(Mathf.DeltaAngle(Yaw, Gaze.YawTo(Position, Gaze.LastSeen)), -60f, 60f);
                if (Gaze.Flat(Position, Gaze.LastSeen) > reach * 0.8f) speed = chase;
            }
            else if (summoned > 0f && !Gaze.Suspicious && Gaze.Flat(Position, summons) > 3.5f)
            {
                Yaw = Mathf.MoveTowardsAngle(Yaw, Gaze.YawTo(Position, summons), 110f * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(Yaw, Gaze.YawTo(Position, summons))) < 40f) speed = walk * 1.7f;
            }
            else if (Gaze.Curious || Gaze.Suspicious)
            {
                // Something is there: it stops and turns to it before it is sure.
                float to = Gaze.YawTo(Position, Gaze.Suspicious ? Gaze.LastSeen : Gaze.Noise);
                Yaw = Mathf.MoveTowardsAngle(Yaw, to, (Gaze.Suspicious ? 22f : 45f) * dt);
                look = Mathf.Clamp(Mathf.DeltaAngle(Yaw, to), -45f, 45f);
            }
            else if (pause > 0f) pause -= dt;
            else if (route.Length > 1)
            {
                float turn = Gaze.YawTo(Position, route[next]);
                Yaw = Mathf.MoveTowardsAngle(Yaw, turn, 50f * dt);
                if (Mathf.Abs(Mathf.DeltaAngle(Yaw, turn)) < 25f) speed = walk;
                if (Gaze.Flat(Position, route[next]) < 0.7f) { next = (next + 1) % route.Length; pause = 2.2f; }
            }
            Pose.Look = Mathf.MoveTowards(Pose.Look, look, dt * 60f);
            Pose.StrideAmount = Mathf.MoveTowards(Pose.StrideAmount, speed > 0f ? 1f : 0f, dt * 4f);
            if (Raised) speed *= 1.45f;
            Pose.Stride += dt * speed * (Kind == AutomatonKind.Crawler ? 3.2f : 2f);
            if (speed <= 0f) return;
            Vector3 step = Position + Gaze.Forward(Yaw) * speed * dt;
            // It stays out of water deep enough to reach its fire, which makes deep water a way to escape.
            if (MarshMap.DepthAt(step) < 1f || MarshMap.DepthAt(step) < MarshMap.DepthAt(Position)) Position = MarshMap.PushOut(new Vector3(step.x, 0f, step.z), 0.7f);
        }

        public void Calm()
        {
            strike = Pose.Strike = toll = Pose.Toll = summoned = 0f;
            Gaze.Calm();
        }

        /// <summary>A blank sprite takes the empty cage. One arrow of health, and a faster walk.</summary>
        public void Raise()
        {
            if (!Hollow) return;
            Raised = true;
            Health = 1f;
            Broke = Pose.Empty = false;
            Pose.Broken = 0f;
            Pose.Folded = 0f;
            unfolding = false;
            Gaze.Open = true;
            Gaze.Calm();
        }
    }

    /// <summary>A small machine's hit blocks. The caged sprite is its only weak point.</summary>
    public sealed class AutomatonBody : HitBody
    {
        public readonly Automaton Machine;
        /// <summary>Where arrows come from, so a wounded machine turns to the archer.</summary>
        public Vector3 Shooter;

        public AutomatonBody(AutomatonModel model, Automaton machine) : base(model, 1f, 4f)
        {
            Machine = machine;
            Vector3 cage = model.CageMiddle;
            if (machine.Kind == AutomatonKind.Crawler)
            {
                Add(model.Body, cage + P(0f, -0.05f, 0.13f), cage + P(0f, 0.05f, 0.13f), 0.25f, WeakPoint.Cage);
                Add(model.Head, P(0f, 0.10f, 0.16f), P(0f, 0.20f, 0.16f), 0.13f);
                Add(model.Body, P(0f, 0.02f, -0.18f), P(0f, 0.12f, -0.18f), 0.27f);
                return;
            }
            // The arch is tall and narrow, so its block is too.
            Add(model.Body, cage + P(0f, -0.15f, 0.06f), cage + P(0f, 0.14f, 0.06f), 0.27f, WeakPoint.Cage);
            Add(model.Head, P(0f, 0.12f, 0.06f), P(0f, 0.42f, 0.02f), 0.19f);
            Add(model.Body, P(0f, 0.35f, -0.10f), P(0f, 0.92f, -0.10f), 0.24f);
            for (int i = 0; i < 2; i++)
            {
                Add(model.Arms[i], Vector3.zero, model.Forearms[i].RestPosition, 0.09f);
                Add(model.Forearms[i], Vector3.zero, P(0f, i == 0 ? -1.9f : -0.75f, 0f), 0.09f);
                Add(model.Legs[i], Vector3.zero, model.Shins[i].RestPosition, 0.12f);
                Add(model.Shins[i], Vector3.zero, P(0f, -0.75f, 0f), 0.10f);
            }
        }

        public override bool CanWound(WeakPoint weak) => !Machine.Broken;
        public override void Wound(WeakPoint weak, float force) => Machine.Wound(force, Shooter);
    }
}
