using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>Freed fire sprites: each one bursts out of its broken machine, spirals up into the fog and is gone.</summary>
    public sealed class EscapeViews
    {
        const float Life = 6.5f;

        sealed class Flight { public FreeSprite Model; public RigView View; public Light Lamp; public Vector3 From; public float Age, Size; }

        readonly List<Flight> flights = new List<Flight>();
        readonly Transform parent;
        readonly Dictionary<int, RigView> cachedBySize = new Dictionary<int, RigView>();

        public EscapeViews(Transform parent) => this.parent = parent;

        public void Add(Story.Escape escape)
        {
            var model = new FreeSprite(escape.Size);
            int key = Mathf.RoundToInt(escape.Size * 100f);
            cachedBySize.TryGetValue(key, out RigView template);
            var view = new RigView(model, parent, template);
            if (template == null) cachedBySize[key] = view;
            flights.Add(new Flight { Model = model, View = view, Lamp = Hollow.AddLamp(view.Root, Vector3.zero, 0f, 6f + escape.Size * 7f, new Color(1f, 0.5f, 0.16f)), From = escape.From, Size = escape.Size });
        }

        public void Clear()
        {
            foreach (Flight flight in flights) Object.Destroy(flight.View.Root.gameObject);
            flights.Clear();
            cachedBySize.Clear();
        }

        public void Tick(float dt, Puffs puffs)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                flight.Age += dt;
                float t = flight.Age / Life, turn = flight.Age * 2.6f, wide = (0.4f + flight.Age * 0.5f) * Mathf.Clamp01(flight.Age), left = Mathf.Clamp01((1f - t) * 3f);
                if (t >= 1f)
                {
                    Object.Destroy(flight.View.Root.gameObject);
                    flights.RemoveAt(i);
                    continue;
                }
                flight.Model.Body.Apply(new SpriteBody.Pose { Time = flight.Age * 1.6f, Fury = 0f, Free = Mathf.Clamp01(flight.Age * 2f) });
                flight.View.Sync();
                Vector3 at = flight.From + new Vector3(Mathf.Sin(turn) * wide, 1.2f * flight.Age + 0.75f * flight.Age * flight.Age, Mathf.Cos(turn) * wide);
                flight.View.Root.SetPositionAndRotation(at, Quaternion.Euler(0f, turn * Mathf.Rad2Deg + 90f, 0f));
                flight.View.Root.localScale = Vector3.one * Mathf.Max(0.02f, left);
                flight.Lamp.intensity = 40f * flight.Size * left * Mathf.Lerp(0.8f, 1.15f, Mathf.PerlinNoise(flight.Age * 8f, i));
                if (Random.value < dt * 9f) puffs.Steam(at, Vector3.up, flight.Size * 0.5f);
            }
        }

        /// <summary>Fallback lantern lean toward any escaping sprite while EscapeViews is active.</summary>
        public Vector2 LanternLeanFor(Vector3 hunterPos, float hunterYaw, float maxRange = 28f)
        {
            Vector2 worldPull = Vector2.zero;
            for (int i = 0; i < flights.Count; i++)
            {
                Vector3 at = flights[i].View.Root.position;
                Vector2 delta = new Vector2(at.x - hunterPos.x, at.z - hunterPos.z);
                float dist = delta.magnitude;
                if (dist < 0.05f || dist > maxRange) continue;
                float t = Mathf.Clamp01(1f - (dist - 4f) / (maxRange - 4f));
                worldPull += (delta / dist) * (t * t * (3f - 2f * t));
            }
            if (worldPull.sqrMagnitude < 1e-5f) return Vector2.zero;
            float rad = hunterYaw * Mathf.Deg2Rad, sin = Mathf.Sin(rad), cos = Mathf.Cos(rad);
            var local = new Vector2(worldPull.x * cos - worldPull.y * sin, worldPull.x * sin + worldPull.y * cos);
            return local.sqrMagnitude > 1f ? local.normalized : local;
        }

        /// <summary>Fallback proximity check when any escaping sprite rises near a point.</summary>
        public float RisingNear(Vector3 point, float radius = 26f)
        {
            float best = 0f;
            for (int i = 0; i < flights.Count; i++)
            {
                Vector3 at = flights[i].View.Root.position;
                float flat = Vector2.Distance(new Vector2(at.x, at.z), new Vector2(point.x, point.z));
                float t = Mathf.Clamp01(1f - (flat - 5f) / (radius - 5f));
                best = Mathf.Max(best, t * t * (3f - 2f * t));
            }
            return best;
        }
    }
}
