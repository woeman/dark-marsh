using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The edge of the black fog: an uneven ring around the Hollow. The same maths drives the fog volumes,
    /// the wall behind them, the dead reeds, the sound cut-off and the push on the hunter.
    /// </summary>
    public struct FogRing
    {
        public Vector3 Centre;
        public float Scale;

        /// <summary>How far past the edge the hunter gets before being fully turned back.</summary>
        public const float TurnBackDepth = 5f;

        public static FogRing Rest => new FogRing { Centre = Vector3.zero, Scale = 1f };

        public float RadiusAt(float angle)
        {
            return Scale * (72f + 6f * Mathf.Sin(2f * angle - 1.2f) + 3.5f * Mathf.Sin(3f * angle + 0.5f) + 1.5f * Mathf.Sin(7f * angle));
        }

        public Vector3 EdgePoint(float angle)
        {
            float radius = RadiusAt(angle);
            return Centre + new Vector3(Mathf.Cos(angle) * radius, 0f, Mathf.Sin(angle) * radius);
        }

        /// <summary>Metres inside the edge. Negative means the point is in the fog.</summary>
        public float Inside(Vector3 position)
        {
            float x = position.x - Centre.x, z = position.z - Centre.z;
            return RadiusAt(Mathf.Atan2(z, x)) - Mathf.Sqrt(x * x + z * z);
        }

        /// <summary>
        /// What the fog does to a hunter's intended velocity: slows it, swings it off course and, deeper in, walks it back out.
        /// </summary>
        public Vector3 Bend(Vector3 position, Vector3 velocity, float time)
        {
            float depth = Mathf.Clamp01(-Inside(position) / TurnBackDepth);
            if (depth <= 0f) return velocity;
            Vector3 home = Centre - position;
            home.y = 0f;
            home = home.normalized;
            float swing = Mathf.Sin(time * 1.7f) * 1.2f * depth;
            var turned = new Vector3(velocity.x * Mathf.Cos(swing) - velocity.z * Mathf.Sin(swing), velocity.y,
                velocity.x * Mathf.Sin(swing) + velocity.z * Mathf.Cos(swing));
            float outward = Mathf.Min(0f, Vector3.Dot(turned, home));
            turned -= home * outward * depth;
            float slow = Mathf.Lerp(1f, 0.35f, depth);
            return new Vector3(turned.x * slow, turned.y, turned.z * slow) + home * 2.4f * depth;
        }
    }
}
