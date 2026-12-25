using UnityEngine;

namespace DarkMarsh
{
    /// <summary>How the hunter moves through ankle-deep, waist-deep and swimming water, and what the fog does to them.</summary>
    public sealed class HunterMotion
    {
        public const float WalkSpeed = 2.6f, RunSpeed = 5.2f, SneakSpeed = 1.7f;
        public const float SwimSpeed = 1.8f, SprintSpeed = 3f, DiveSpeed = 2.2f;
        /// <summary>Depth needed to start a dive, and to stay in one, so an uneven bottom does not end it early.</summary>
        public const float DiveWater = 1.8f, DiveWaterLeast = 1.6f;
        /// <summary>Seconds a full breath lasts at each, and seconds to get it back.</summary>
        public const float SprintBreath = 6f, DiveBreath = 10f, BreathRefill = 4f;
        /// <summary>After running out, how much breath it takes before another sprint or dive.</summary>
        public const float SecondWind = 0.3f;
        const float DiveDrop = 0.77f, StrokeRate = 420f, HandEntry = 250f;

        public Vector3 Position = new Vector3(MarshMap.Start.x, 1f, MarshMap.Start.z);
        public float Yaw;
        public HunterModel.Pose Pose;
        Vector3 velocity, knock;

        /// <summary>1 is a full breath. The sprint stroke and the dive share it.</summary>
        public float Breath { get; private set; } = 1f;
        /// <summary>Out of breath, until some of it comes back.</summary>
        public bool Winded { get; private set; }
        public bool Sprinting { get; private set; }
        public bool Diving { get; private set; }
        /// <summary>One-frame events: a hand hits the water, the hunter goes under, comes up, or comes up gasping.</summary>
        public bool Stroked, WentUnder, CameUp, Gasped;
        /// <summary>One-frame event: a foot comes down.</summary>
        public bool Stepped;
        /// <summary>Where the crocodile's jaws are holding the hunter, if they are.</summary>
        public Vector3? Held;

        public bool Swimming => Depth > MarshMap.SwimDepth;
        /// <summary>Deep enough under that no light reaches.</summary>
        public bool Submerged => Pose.Dive > 0.6f;
        /// <summary>How far a dive has taken the hunter below the swimming position, in metres.</summary>
        public float Sunk => DiveDrop * Mathf.SmoothStep(0f, 1f, Pose.Dive);
        public float Depth => Mathf.Max(0f, -MarshMap.Floor(Position));
        public float Speed => Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);

        /// <summary>What the creatures can make out. Reeds only hide someone who is down in them. Deep water hides a diver, and a sprint stroke splashes.</summary>
        public Presence Presence
        {
            get
            {
                bool low = Pose.Crouch > 0.6f || Pose.Swim > 0.5f && !Sprinting;
                bool hidden = Submerged || Pose.Crouch > 0.6f && MarshMap.InReeds(Position);
                return new Presence { Position = Position, Low = low, Stir = Stir, Hidden = hidden, Loud = !Submerged && (Speed > 3.2f || Sprinting) || Gasped };
            }
        }

        /// <summary>
        /// How far away the crocodile feels the hunter, in metres. It does not use sight: a sprint stroke calls it from across
        /// a pool, a calm swim carries a little way, and a diver or someone keeping still is hard to find.
        /// </summary>
        public float Stir
        {
            get
            {
                float depth = Depth;
                if (depth < 0.1f) return 0f;
                if (Gasped || Sprinting) return 24f;
                if (Submerged) return 3f;
                if (depth > MarshMap.SwimDepth) return Mathf.Lerp(4f, 11f, Speed / SwimSpeed);
                return Speed * Mathf.Lerp(1f, 4f, depth / 0.8f);
            }
        }

        public static float SpeedInWater(float depth)
        {
            if (depth <= 0.15f) return 1f;
            if (depth < MarshMap.WaistDepth) return Mathf.Lerp(1f, 0.72f, (depth - 0.15f) / (MarshMap.WaistDepth - 0.15f));
            return Mathf.Lerp(0.6f, 0.5f, (depth - MarshMap.WaistDepth) / (MarshMap.SwimDepth - MarshMap.WaistDepth));
        }

        /// <summary>Walking is never slower than swimming, so the hunter does not slow down when their feet touch the bottom.</summary>
        public static float SpeedOnFoot(float depth, bool run, bool sneak)
        {
            float slowed = SpeedInWater(depth);
            return run ? RunSpeed * slowed : sneak ? SneakSpeed * slowed : Mathf.Max(SwimSpeed, WalkSpeed * slowed);
        }

        /// <summary>Goes under, or comes back up. False if the water is too shallow or there is no breath for it.</summary>
        public bool ToggleDive()
        {
            if (!Diving && (Depth < DiveWater || Winded || Pose.Stagger > 0.5f)) return false;
            Diving = !Diving;
            if (Diving) WentUnder = true;
            return true;
        }

        /// <summary>Spends or regains breath, and brings the hunter up when it runs out or the bottom does.</summary>
        void Breathe(float dt, float depth)
        {
            CameUp = Gasped = false;
            if (Diving || Sprinting)
            {
                Breath = Mathf.Max(0f, Breath - dt / (Diving ? DiveBreath : SprintBreath));
                if (Breath <= 0f)
                {
                    Winded = true;
                    Gasped = Diving;
                    Diving = Sprinting = false;
                }
            }
            // Nobody breathes in until their head is out.
            else if (Pose.Dive < 0.2f) Breath = Mathf.Min(1f, Breath + dt / BreathRefill);
            if (Breath >= SecondWind) Winded = false;
            if (depth < DiveWaterLeast) Diving = false;
            float before = Pose.Dive;
            Pose.Dive = Mathf.MoveTowards(Pose.Dive, Diving ? 1f : 0f, dt / 0.6f);
            CameUp = before >= 0.3f && Pose.Dive < 0.3f;
        }

        public void Knock(Vector3 from, float force = 9f)
        {
            Diving = false;
            Vector3 away = Position - from;
            away.y = 0f;
            knock = away.normalized * force;
            Pose.Stagger = 1f;
        }

        public void PlaceAt(Vector3 position)
        {
            position.y = 3f;
            position.y = MarshMap.Floor(position);
            Position = position;
            velocity = knock = Vector3.zero;
            Breath = 1f;
            Held = null;
            Diving = Sprinting = Winded = false;
            Pose.Dive = Pose.Sprint = Pose.Stroke = 0f;
        }

        public void Tick(float dt, float time, Vector3 wish, bool run, in FogRing ring, bool aiming = false, float aimYaw = 0f, bool sneak = false)
        {
            if (Held.HasValue) { BeDragged(dt, time); return; }
            float depth = Depth;
            bool swimming = depth > MarshMap.SwimDepth;
            Sprinting = swimming && run && !Diving && !Winded && Pose.Dive < 0.3f && wish.sqrMagnitude > 0.1f;
            Breathe(dt, depth);
            sneak &= !swimming;
            run &= !aiming && !sneak;
            Vector3 target = Vector3.ClampMagnitude(wish, 1f) * (swimming ? Diving ? DiveSpeed : Sprinting ? SprintSpeed : SwimSpeed : SpeedOnFoot(depth, run, sneak)) * (1f - Pose.Stagger * 0.7f) * (aiming ? 0.62f : 1f);
            velocity = Vector3.MoveTowards(velocity, target, dt * (swimming ? 5f : 16f));
            Vector3 step = ring.Bend(Position, velocity, time) + knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, dt * 18f);

            Vector3 next = Position + new Vector3(step.x, 0f, step.z) * dt;
            next = MarshMap.PushOut(next, 0.32f);
            float floor = MarshMap.Floor(next);
            float rest = Mathf.Max(floor, -MarshMap.SwimDepth) - Sunk;
            next.y = next.y > rest + 0.6f ? Mathf.Max(rest, next.y - dt * 7f) : Mathf.Lerp(next.y, rest, 1f - Mathf.Exp(-dt * 14f));
            Position = next;

            if (aiming) Yaw = Mathf.MoveTowardsAngle(Yaw, aimYaw, 720f * dt);
            else if (Speed > 0.2f) Yaw = Mathf.MoveTowardsAngle(Yaw, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg, 540f * dt);
            Pose.Time = time;
            Pose.Speed = Speed;
            // Legs run backwards when the hunter backs away with the bow up.
            float ahead = velocity.x * Mathf.Sin(Yaw * Mathf.Deg2Rad) + velocity.z * Mathf.Cos(Yaw * Mathf.Deg2Rad);
            Pose.Aim = Mathf.MoveTowards(Pose.Aim, aiming ? 1f : 0f, dt * 4.5f);
            float beat = Footfalls(Pose.Stride);
            Pose.Stride += (ahead < -0.1f ? -dt : dt) * (2.2f + Speed * 1.7f) * Mathf.Clamp01(Speed);
            Stepped = !swimming && beat != Footfalls(Pose.Stride);
            Pose.Crouch = Mathf.MoveTowards(Pose.Crouch, sneak ? 1f : 0f, dt * 4.5f);
            Pose.Swim = Mathf.MoveTowards(Pose.Swim, swimming ? 1f : 0f, dt * 2.5f);
            Pose.Sprint = Mathf.MoveTowards(Pose.Sprint, Sprinting ? 1f : 0f, dt * 4f);
            Reach(dt);
            Pose.Stagger = Mathf.MoveTowards(Pose.Stagger, 0f, dt * 0.8f);
        }

        /// <summary>Counts steps. The front foot lands where the thigh is furthest forward.</summary>
        static float Footfalls(float stride) => Mathf.Floor(stride / Mathf.PI - 0.5f);

        /// <summary>In the crocodile's jaws: pulled along and under, with no say in it.</summary>
        void BeDragged(float dt, float time)
        {
            Stepped = Stroked = CameUp = Gasped = Diving = Sprinting = false;
            velocity = knock = Vector3.zero;
            Vector3 next = Vector3.Lerp(Position, Held.Value, 1f - Mathf.Exp(-dt * 12f));
            bool deep = MarshMap.DepthAt(next) > MarshMap.SwimDepth;
            Pose.Dive = Mathf.MoveTowards(Pose.Dive, deep ? 1f : 0f, dt * 2.5f);
            Pose.Swim = Mathf.MoveTowards(Pose.Swim, 1f, dt * 4f);
            Pose.Sprint = Pose.Aim = Pose.Crouch = Pose.Stroke = 0f;
            Pose.Stagger = 1f;
            Pose.Time = time;
            Pose.Speed = 0f;
            Breath = Mathf.Max(0.35f, Breath - dt * 0.5f);
            next.y = Mathf.Max(MarshMap.Floor(next), -MarshMap.SwimDepth) - Sunk;
            Position = next;
        }

        /// <summary>Swings the free arm over. A stroke that has begun is always finished, so the arm never snaps back.</summary>
        void Reach(float dt)
        {
            Stroked = false;
            if (!Sprinting && Pose.Stroke <= 0f) return;
            float before = Pose.Stroke, now = before + StrokeRate * dt;
            Stroked = Sprinting && before < HandEntry && now >= HandEntry;
            Pose.Stroke = now < 360f ? now : Sprinting ? now - 360f : 0f;
        }
    }
}
