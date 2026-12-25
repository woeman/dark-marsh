using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The shape of the Hollow. Water level is y = 0; the marsh floor is given by <see cref="Height"/>.</summary>
    public static class MarshMap
    {
        public const float WaistDepth = 0.45f, SwimDepth = 1.35f;
        public const float HalfSize = 130f;

        public static readonly Vector3 Start = new Vector3(4f, 0f, -58f);
        public static readonly Vector3 Camp = new Vector3(27f, 0f, -10f);
        public static readonly Vector3 MachineRise = new Vector3(5f, 0f, 12f);
        public static readonly Vector3 KingRest = new Vector3(-6f, 0f, 52f);
        public static readonly Vector3 WayOut = new Vector3(56f, 0f, -22f);

        /// <summary>Soft mud that swallows a machine's feet. The hunter can lead one in.</summary>
        public static readonly Vector4[] MudPools = { new Vector4(-14f, 0f, 2f, 8f), new Vector4(20f, 0f, 20f, 7f) };

        public static Vector3 TracksEnd => FogRing.Rest.EdgePoint(Mathf.PI * 1.13f);

        static Vector3[] trail;

        /// <summary>The shallow way through: start, the tracks into the fog, the stilt camp, the way out.</summary>
        public static IReadOnlyList<Vector3> Trail => trail ??= new[]
        {
            Start, new Vector3(-6f, 0f, -44f), new Vector3(-30f, 0f, -34f), TracksEnd * 0.95f,
            new Vector3(-30f, 0f, -34f), new Vector3(-8f, 0f, -26f), new Vector3(12f, 0f, -20f), Camp, WayOut
        };

        public static float DistanceToTrail(float x, float z)
        {
            float best = float.MaxValue;
            for (int i = 0; i < Trail.Count - 1; i++)
            {
                Vector3 a = Trail[i], b = Trail[i + 1];
                float dx = b.x - a.x, dz = b.z - a.z;
                float t = Mathf.Clamp01(((x - a.x) * dx + (z - a.z) * dz) / Mathf.Max(0.01f, dx * dx + dz * dz));
                float px = a.x + dx * t - x, pz = a.z + dz * t - z;
                best = Mathf.Min(best, px * px + pz * pz);
            }
            return Mathf.Sqrt(best);
        }

        static float Flat(Vector3 a, float x, float z) => Mathf.Sqrt((a.x - x) * (a.x - x) + (a.z - z) * (a.z - z));

        static float Smooth(float from, float to, float value)
        {
            float t = Mathf.Clamp01((value - from) / (to - from));
            return t * t * (3f - 2f * t);
        }

        public static float Height(float x, float z)
        {
            float broad = Noise.Fbm(x * 0.028f + 40f, z * 0.028f + 40f, 3f);
            float fine = Noise.Fbm(x * 0.22f + 10f, z * 0.22f + 10f, 8f, 3) - 0.5f;

            float open = Mathf.Lerp(-3.4f, -0.35f, Smooth(0.3f, 0.62f, broad));
            float trailDepth = -0.22f + fine * 0.35f;
            float height = Mathf.Lerp(trailDepth, open, Smooth(2.5f, 15f, DistanceToTrail(x, z)));

            float hummock = Noise.Fbm(x * 0.085f + 90f, z * 0.085f + 90f, 21f, 3);
            height += Smooth(0.6f, 0.75f, hummock) * 1.3f;
            height += fine * 0.35f;

            height = Mathf.Lerp(0.55f + fine * 0.4f, height, Smooth(4f, 12f, Flat(Start, x, z)));
            height = Mathf.Lerp(0.18f + fine * 0.3f, height, Smooth(5f, 13f, Flat(Camp, x, z)));
            height = Mathf.Lerp(-0.65f + fine * 0.3f, height, Smooth(9f, 20f, Flat(MachineRise, x, z)));
            height = Mathf.Lerp(-0.9f, height, Smooth(24f, 40f, Flat(KingRest, x, z)));
            foreach (Vector4 pool in MudPools)
            {
                float d = Flat(pool, x, z);
                height = Mathf.Lerp(-1.05f, height, Smooth(pool.w * 0.6f, pool.w * 1.4f, d));
            }
            return height;
        }

        public static float DepthAt(Vector3 position) => Mathf.Max(0f, -Height(position.x, position.z));

        public const float DeckHeight = 1.76f;

        /// <summary>What the hunter stands on: the marsh floor, the camp's ramp or its deck.</summary>
        public static float Floor(Vector3 position)
        {
            float x = position.x - Camp.x, z = position.z - Camp.z, ground = Height(position.x, position.z);
            if (x > -3.4f && x < -1.4f && z > -8.2f && z < -3.3f) return Mathf.Max(ground, Mathf.Min(DeckHeight, 0.79f + (z + 5.6f) * 0.445f));
            return Mathf.Abs(x) < 4.5f && Mathf.Abs(z) < 3.6f && position.y > 1f ? DeckHeight : ground;
        }

        /// <summary>True for someone standing on the camp deck.</summary>
        public static bool OnDeck(Vector3 position) => Mathf.Abs(position.x - Camp.x) < 4.7f && Mathf.Abs(position.z - Camp.z) < 3.8f && position.y > 1.4f;

        /// <summary>The lit poles that lead along the way: each can be seen from the one before. The last two stand at the way out.</summary>
        public static readonly Vector3[] Lamps =
        {
            new Vector3(-0.5f, 0f, -49f), new Vector3(-10f, 0f, -41f), new Vector3(-24f, 0f, -37.5f), new Vector3(-39f, 0f, -32f), new Vector3(-54f, 0f, -30.5f),
            new Vector3(-18f, 0f, -28.5f), new Vector3(-4f, 0f, -23f), new Vector3(9f, 0f, -18f), new Vector3(39f, 0f, -13f),
            new Vector3(56f, 0f, -18.5f), new Vector3(55f, 0f, -25.5f)
        };

        static List<Spot> trees;

        /// <summary>Keeps a walker of the given radius out of tree trunks, the hut and the space under the camp deck.</summary>
        public static Vector3 PushOut(Vector3 position, float radius)
        {
            trees ??= Trees();
            foreach (Spot tree in trees) position = PushFrom(position, tree.Position, 0.65f * tree.Size + radius);
            float x = position.x - Camp.x, z = position.z - Camp.z;
            if (position.y > 1f) return PushFrom(position, Camp + new Vector3(1.6f, 0f, 1f), 1.9f + radius);
            bool ramp = x > -3.4f && x < -1.4f && z < -3.2f;
            float outX = 4.6f + radius - Mathf.Abs(x), outZ = 3.7f + radius - Mathf.Abs(z);
            if (ramp || outX <= 0f || outZ <= 0f) return position;
            if (outX < outZ) position.x += outX * Mathf.Sign(x);
            else position.z += outZ * Mathf.Sign(z);
            return position;
        }

        /// <summary>True inside a tree trunk or the camp's hut, for things that fly.</summary>
        public static bool Timber(Vector3 point)
        {
            trees ??= Trees();
            foreach (Spot tree in trees)
            {
                float radius = 0.45f * tree.Size;
                if (point.y < 8f * tree.Size && (point.x - tree.Position.x) * (point.x - tree.Position.x) + (point.z - tree.Position.z) * (point.z - tree.Position.z) < radius * radius) return true;
            }
            return point.y > DeckHeight && point.y < 4.2f && Flat(Camp + new Vector3(1.6f, 0f, 1f), point.x, point.z) < 1.8f;
        }

        /// <summary>How far a level line of sight gets before a trunk or the camp's hut stops it.</summary>
        public static float Sight(Vector3 from, Vector3 way, float range)
        {
            trees ??= Trees();
            foreach (Spot tree in trees) range = Cut(from, way, range, tree.Position, 0.5f * tree.Size);
            return Cut(from, way, range, Camp + new Vector3(1.6f, 0f, 1f), 1.9f);
        }

        static float Cut(Vector3 from, Vector3 way, float range, Vector3 centre, float radius)
        {
            float x = centre.x - from.x, z = centre.z - from.z, along = x * way.x + z * way.z, square = x * x + z * z - along * along;
            if (along <= 0f || along - radius > range || square > radius * radius) return range;
            return Mathf.Min(range, Mathf.Max(0f, along - Mathf.Sqrt(radius * radius - square)));
        }

        static List<Spot> reeds;

        /// <summary>True where reeds are thick enough to hide someone crouching.</summary>
        public static bool InReeds(Vector3 position)
        {
            reeds ??= Reeds();
            foreach (Spot reed in reeds) if (Flat(reed.Position, position.x, position.z) < 1.3f) return true;
            return false;
        }

        static float[] ground;

        /// <summary>The height of whatever light falls on, water included. Rounded to a one-metre grid, so it is cheap to ask for often.</summary>
        public static float Surface(float x, float z)
        {
            const int count = (int)(HalfSize * 2f) + 1;
            if (ground == null)
            {
                ground = new float[count * count];
                for (int row = 0; row < count; row++)
                    for (int column = 0; column < count; column++) ground[row * count + column] = Mathf.Max(0f, Height(column - HalfSize, row - HalfSize));
            }
            x = Mathf.Clamp(x + HalfSize, 0f, count - 1.001f);
            z = Mathf.Clamp(z + HalfSize, 0f, count - 1.001f);
            int i = (int)x, k = (int)z;
            return Mathf.Lerp(Mathf.Lerp(ground[k * count + i], ground[k * count + i + 1], x - i), Mathf.Lerp(ground[(k + 1) * count + i], ground[(k + 1) * count + i + 1], x - i), z - k);
        }

        static Vector3 PushFrom(Vector3 position, Vector3 centre, float radius)
        {
            float x = position.x - centre.x, z = position.z - centre.z, d = Mathf.Sqrt(x * x + z * z);
            if (d >= radius || d < 0.001f) return position;
            return new Vector3(centre.x + x / d * radius, position.y, centre.z + z / d * radius);
        }

        /// <summary>1 in the middle of a mud pool, 0 outside it.</summary>
        public static float Mud(Vector3 position)
        {
            float most = 0f;
            foreach (Vector4 pool in MudPools) most = Mathf.Max(most, 1f - Smooth(pool.w * 0.55f, pool.w, Flat(pool, position.x, position.z)));
            return most;
        }

        public static Shape Ground(float cell = 1.3f)
        {
            var shape = new Shape();
            int count = Mathf.CeilToInt(HalfSize * 2f / cell);
            for (int row = 0; row <= count; row++)
                for (int column = 0; column <= count; column++)
                {
                    float x = -HalfSize + column * cell, z = -HalfSize + row * cell;
                    shape.Vertex(new Vector3(x, Height(x, z), z), new Vector2(x, z) * 0.25f);
                }
            for (int row = 0; row < count; row++)
                for (int column = 0; column < count; column++)
                {
                    int a = row * (count + 1) + column, b = a + 1, c = a + count + 1, d = c + 1;
                    shape.Triangle(a, c, b);
                    shape.Triangle(b, c, d);
                }
            return shape;
        }

        public struct Spot { public Vector3 Position; public float Turn, Size; public int Kind; }

        static bool KeepClear(float x, float z, float margin)
        {
            return Flat(Start, x, z) < 7f + margin || Flat(Camp, x, z) < 11f + margin || Flat(MachineRise, x, z) < 13f + margin
                || Flat(KingRest, x, z) < 27f + margin || DistanceToTrail(x, z) < 2f + margin
                || Flat(new Vector3(0f, 0f, 30f), x, z) < 12f + margin;
        }

        /// <summary>Drowned trees: sparse in the open, crowded at the black fog.</summary>
        public static List<Spot> Trees()
        {
            var rng = new Rng(11);
            var spots = new List<Spot>();
            FogRing ring = FogRing.Rest;
            for (int i = 0; i < 1500 && spots.Count < 150; i++)
            {
                float x = rng.Range(-105f, 105f), z = rng.Range(-105f, 105f);
                var position = new Vector3(x, 0f, z);
                float inside = ring.Inside(position);
                float chance = inside > 14f ? 0.16f : inside > -6f ? 0.9f : 0.3f;
                if (rng.Next() > chance || KeepClear(x, z, 1.5f)) continue;
                bool crowded = false;
                foreach (Spot other in spots) crowded |= (other.Position - position).sqrMagnitude < 20f;
                if (crowded) continue;
                position.y = Height(x, z) - 0.4f;
                spots.Add(new Spot { Position = position, Turn = rng.Range(0f, 360f), Size = rng.Range(0.75f, 1.35f), Kind = (int)(rng.Next() * 5f) });
            }
            return spots;
        }

        /// <summary>Reed clumps. Kind 1 is dead: every clump near the black fog.</summary>
        public static List<Spot> Reeds()
        {
            var rng = new Rng(29);
            var spots = new List<Spot>();
            FogRing ring = FogRing.Rest;
            for (int i = 0; i < 9000 && spots.Count < 1300; i++)
            {
                float x = rng.Range(-88f, 88f), z = rng.Range(-88f, 88f);
                float height = Height(x, z);
                if (height < -0.95f || height > 0.5f || Flat(MachineRise, x, z) < 11f || Flat(KingRest, x, z) < 24f || DistanceToTrail(x, z) < 1.1f) continue;
                var position = new Vector3(x, height, z);
                float inside = ring.Inside(position);
                if (inside < -7f) continue;
                bool dead = inside < 11f;
                float patch = Noise.Fbm(x * 0.09f + 3f, z * 0.09f + 3f, 55f, 3);
                if (!dead && patch < 0.5f) continue;
                spots.Add(new Spot { Position = position, Turn = rng.Range(0f, 360f), Size = rng.Range(0.7f, 1.3f), Kind = dead ? 1 : 0 });
            }
            return spots;
        }
    }
}
