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
        /// <summary>One-frame events.</summary>
        public bool Landed, Broke;
        public Vector3 ImpactPoint;

        readonly Vector3[] route;
        readonly float walk, chase, reach, windUp;
        int next;
        float pause, strike;

        public bool Broken => Health <= 0f;
        public float SpriteSize => Kind == AutomatonKind.Crawler ? 0.42f : 0.64f;
        public Vector3 Root => new Vector3(Position.x, MarshMap.Height(Position.x, Position.z), Position.z);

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

        public void Wound(float force, Vector3 from)
        {
            if (Broken) return;
            Pose.Flinch = 1f;
            Health = Mathf.Max(0f, Health - force);
            if (Health < 0.05f) Health = 0f;
            strike = 0f;
            Gaze.Hear(from, 5f);
            if (!Broken) return;
            Broke = Pose.Empty = true;
            Gaze.Open = false;
            Gaze.Calm();
        }

        public void Tick(float dt, in Presence hunter)
        {
            Landed = Broke = false;
            Pose.Flinch = Mathf.MoveTowards(Pose.Flinch, 0f, dt * 2.5f);
            if (Broken)
            {
                Pose.Broken = Mathf.MoveTowards(Pose.Broken, 1f, dt / 0.9f);
                return;
            }
            Pose.Time += dt;
            Gaze.Eye = Position;
            Gaze.Yaw = Yaw + Pose.Look;
            Gaze.Tick(dt, hunter);
            Pose.Anger = Mathf.MoveTowards(Pose.Anger, Gaze.Hunting ? 1f : 0f, dt * 2f);

            float speed = 0f, look = Mathf.Sin(Pose.Time * 0.7f) * 16f;
            if (strike > 0f || Gaze.Hunting && Gaze.Seeing && Gaze.Flat(Position, hunter.Position) < reach + 0.3f)
            {
                strike += dt;
                Pose.Strike = strike < windUp ? strike / windUp : strike < windUp + 0.14f ? 1f + (strike - windUp) / 0.14f : strike < windUp + 0.5f ? 2f : 0f;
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
            Pose.Stride += dt * speed * (Kind == AutomatonKind.Crawler ? 3.2f : 2f);
            if (speed <= 0f) return;
            Vector3 step = Position + Gaze.Forward(Yaw) * speed * dt;
            // It stays out of water deep enough to reach its fire, which makes deep water a way to escape.
            if (MarshMap.DepthAt(step) < 1f || MarshMap.DepthAt(step) < MarshMap.DepthAt(Position)) Position = MarshMap.PushOut(new Vector3(step.x, 0f, step.z), 0.7f);
        }

        public void Calm()
        {
            strike = Pose.Strike = 0f;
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
            bool small = machine.Kind == AutomatonKind.Crawler;
            Add(model.Body, cage + P(0f, 0f, small ? 0.16f : 0.26f), cage + P(0f, 0f, small ? 0.16f : 0.26f), model.CageRadius * 1.15f, WeakPoint.Cage);
            Add(model.Head, small ? P(0f, 0.1f, 0f) : P(0f, 0.1f, 0f), small ? P(0f, 0.1f, 0.05f) : P(0f, 0.45f, 0f), small ? 0.2f : 0.28f);
            Add(model.Body, cage + P(0f, 0f, -0.06f), cage + P(0f, small ? 0f : 0.1f, -0.06f), small ? 0.32f : 0.56f);
            if (small) return;
            for (int i = 0; i < 2; i++)
            {
                Add(model.Arms[i], Vector3.zero, P(0f, -0.62f, 0f), 0.24f);
                Add(model.Forearms[i], Vector3.zero, P(0f, -0.7f, 0f), 0.22f);
            }
            Add(model.Body, P(-0.34f, -0.3f, 0f), P(-0.34f, -1.1f, 0f), 0.24f);
            Add(model.Body, P(0.34f, -0.3f, 0f), P(0.34f, -1.1f, 0f), 0.24f);
        }

        public override bool CanWound(WeakPoint weak) => !Machine.Broken;
        public override void Wound(WeakPoint weak, float force) => Machine.Wound(force, Shooter);
    }
}
