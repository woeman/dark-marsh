using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What a creature could notice about the hunter this frame.</summary>
    public struct Presence
    {
        public Vector3 Position;
        /// <summary>Crouched, or swimming with only the head above water.</summary>
        public bool Low;
        /// <summary>How many metres the hunter can be felt through the water. Only the crocodile cares.</summary>
        public float Stir;
        /// <summary>Crouched in reeds. Nothing can see the hunter.</summary>
        public bool Hidden;
        public bool Loud;
        /// <summary>Where the player is looking from, which way, and half the width of the picture in degrees.</summary>
        public Vector3 View;
        public float ViewYaw, ViewHalf;
    }

    /// <summary>
    /// One creature's sight: a wedge of light on the ground. The hunter can only be seen inside it, trunks and the hut cut it
    /// short, and it takes a moment to be noticed. The scene draws exactly this shape.
    /// </summary>
    public sealed class Gaze
    {
        public const float NoticeTime = 2.5f, NoticeTimeLow = 5f, ForgetTime = 1.6f, GiveUpTime = 3f;

        public readonly float Near, Range, HalfAngle;
        public Vector3 Eye;
        public float Yaw;
        public bool Open;

        /// <summary>0 unaware, 1 certain.</summary>
        public float Notice { get; private set; }
        public bool Seeing { get; private set; }
        public bool Hunting { get; private set; }
        /// <summary>True for the one frame the hunter is found.</summary>
        public bool Found { get; private set; }
        public Vector3 LastSeen { get; private set; }
        /// <summary>Half sure. It turns to look, so there is time to step out of the light before that.</summary>
        public bool Suspicious => Seeing && Notice > 0.5f;
        /// <summary>A noise it is looking toward.</summary>
        public bool Curious => curiosity > 0f && !Hunting;
        public Vector3 Noise { get; private set; }
        float unseen, curiosity;

        public Gaze(float near, float range, float halfAngle) { Near = near; Range = range; HalfAngle = halfAngle; }

        public static float YawTo(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        public static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));

        public static Vector3 Forward(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        /// <summary>Where the light stops in one direction.</summary>
        public float Reach(float yaw) => MarshMap.Sight(Eye, Forward(yaw), Range);

        public bool Covers(Vector3 point)
        {
            float distance = Flat(Eye, point), yaw = YawTo(Eye, point);
            return Open && distance >= Near && distance <= Range && Mathf.Abs(Mathf.DeltaAngle(Yaw, yaw)) <= HalfAngle && Reach(yaw) >= distance;
        }

        public void Tick(float dt, in Presence hunter)
        {
            Found = false;
            curiosity = Mathf.Max(0f, curiosity - dt);
            Seeing = !hunter.Hidden && Covers(hunter.Position);
            if (Seeing)
            {
                Notice = Mathf.Min(1f, Notice + dt / (hunter.Low ? NoticeTimeLow : NoticeTime));
                LastSeen = hunter.Position;
                unseen = 0f;
                if (Notice >= 1f && !Hunting) Hunting = Found = true;
                return;
            }
            unseen += dt;
            // While it hunts it only gives up once it has lost the hunter for a few seconds.
            if (Hunting && unseen < GiveUpTime) return;
            Hunting = false;
            Notice = Mathf.Max(0f, Notice - dt / ForgetTime);
        }

        /// <summary>Makes it look somewhere for a few seconds, without knowing what is there.</summary>
        public void Hear(Vector3 point, float seconds = 3.5f)
        {
            if (Hunting) return;
            Noise = point;
            curiosity = seconds;
        }

        public void Calm()
        {
            Notice = curiosity = 0f;
            Hunting = Seeing = Found = false;
        }
    }
}
