using UnityEngine;

namespace DarkMarsh
{
    /// <summary>How the hunter moves through ankle-deep, waist-deep and swimming water, and what the fog does to them.</summary>
    public sealed class HunterMotion
    {
        public const float WalkSpeed = 2.6f, RunSpeed = 5.2f, SneakSpeed = 1.7f;

        public Vector3 Position = new Vector3(MarshMap.Start.x, 1f, MarshMap.Start.z);
        public float Yaw;
        public HunterModel.Pose Pose;
        Vector3 velocity, knock;

        public float Depth => Mathf.Max(0f, -MarshMap.Floor(Position));
        public float Speed => Mathf.Sqrt(velocity.x * velocity.x + velocity.z * velocity.z);

        /// <summary>What the creatures can make out. Reeds only hide someone who is down in them.</summary>
        public Presence Presence
        {
            get
            {
                bool low = Pose.Crouch > 0.6f || Pose.Swim > 0.5f;
                return new Presence { Position = Position, Low = low, Hidden = Pose.Crouch > 0.6f && MarshMap.InReeds(Position), Loud = Speed > 3.2f };
            }
        }

        public static float SpeedInWater(float depth)
        {
            if (depth <= 0.15f) return 1f;
            if (depth < MarshMap.WaistDepth) return Mathf.Lerp(1f, 0.72f, (depth - 0.15f) / (MarshMap.WaistDepth - 0.15f));
            return Mathf.Lerp(0.6f, 0.4f, (depth - MarshMap.WaistDepth) / (MarshMap.SwimDepth - MarshMap.WaistDepth));
        }

        public void Knock(Vector3 from)
        {
            Vector3 away = Position - from;
            away.y = 0f;
            knock = away.normalized * 9f;
            Pose.Stagger = 1f;
        }

        public void PlaceAt(Vector3 position)
        {
            position.y = 3f;
            position.y = MarshMap.Floor(position);
            Position = position;
            velocity = knock = Vector3.zero;
        }

        public void Tick(float dt, float time, Vector3 wish, bool run, in FogRing ring, bool aiming = false, float aimYaw = 0f, bool sneak = false)
        {
            float depth = Depth;
            bool swimming = depth > MarshMap.SwimDepth;
            sneak &= !swimming;
            run &= !aiming && !sneak;
            Vector3 target = Vector3.ClampMagnitude(wish, 1f) * (run && !swimming ? RunSpeed : sneak ? SneakSpeed : WalkSpeed) * SpeedInWater(depth) * (1f - Pose.Stagger * 0.7f) * (aiming ? 0.62f : 1f);
            velocity = Vector3.MoveTowards(velocity, target, dt * (swimming ? 5f : 16f));
            Vector3 step = ring.Bend(Position, velocity, time) + knock;
            knock = Vector3.MoveTowards(knock, Vector3.zero, dt * 18f);

            Vector3 next = Position + new Vector3(step.x, 0f, step.z) * dt;
            next = MarshMap.PushOut(next, 0.32f);
            float floor = MarshMap.Floor(next);
            float rest = Mathf.Max(floor, -MarshMap.SwimDepth);
            next.y = next.y > rest + 0.6f ? Mathf.Max(rest, next.y - dt * 7f) : Mathf.Lerp(next.y, rest, 1f - Mathf.Exp(-dt * 14f));
            Position = next;

            if (aiming) Yaw = Mathf.MoveTowardsAngle(Yaw, aimYaw, 720f * dt);
            else if (Speed > 0.2f) Yaw = Mathf.MoveTowardsAngle(Yaw, Mathf.Atan2(velocity.x, velocity.z) * Mathf.Rad2Deg, 540f * dt);
            Pose.Time = time;
            Pose.Speed = Speed;
            // Legs run backwards when the hunter backs away with the bow up.
            float ahead = velocity.x * Mathf.Sin(Yaw * Mathf.Deg2Rad) + velocity.z * Mathf.Cos(Yaw * Mathf.Deg2Rad);
            Pose.Aim = Mathf.MoveTowards(Pose.Aim, aiming ? 1f : 0f, dt * 4.5f);
            Pose.Stride += (ahead < -0.1f ? -dt : dt) * (2.2f + Speed * 1.7f) * Mathf.Clamp01(Speed);
            Pose.Crouch = Mathf.MoveTowards(Pose.Crouch, sneak ? 1f : 0f, dt * 4.5f);
            Pose.Swim = Mathf.MoveTowards(Pose.Swim, swimming ? 1f : 0f, dt * 2.5f);
            Pose.Stagger = Mathf.MoveTowards(Pose.Stagger, 0f, dt * 0.8f);
        }
    }
}
