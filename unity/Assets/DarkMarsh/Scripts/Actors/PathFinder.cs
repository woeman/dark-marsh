using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Finds a way across the Hollow for the hunter who plays by itself: round trunks and the camp, quicker in the shallows,
    /// and out of every light and reach that would cost it.
    /// </summary>
    public sealed class PathFinder
    {
        const float Cell = 1.5f, Half = 78f;
        const int Count = (int)(Half * 2f / Cell) + 1;
        const float Body = 0.34f;

        static bool[] blocked, deep;
        static float[] slow;
        readonly float[] cost = new float[Count * Count], danger = new float[Count * Count];
        readonly int[] from = new int[Count * Count];
        readonly bool[] done = new bool[Count * Count];
        readonly List<(float cost, int cell)> open = new List<(float, int)>();

        /// <summary>Takes the deep water where it can, which the machines cannot follow into.</summary>
        public bool ByWater;

        /// <summary>The way found last, from the next point to the goal.</summary>
        public readonly List<Vector3> Way = new List<Vector3>();

        static Vector3 At(int cell) => new Vector3(cell % Count * Cell - Half, 0f, cell / Count * Cell - Half);

        static int CellAt(Vector3 point)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt((point.x + Half) / Cell), 0, Count - 1), z = Mathf.Clamp(Mathf.RoundToInt((point.z + Half) / Cell), 0, Count - 1);
            return z * Count + x;
        }

        static void Survey()
        {
            if (blocked != null) return;
            var solid = new bool[Count * Count];
            slow = new float[Count * Count];
            deep = new bool[Count * Count];
            for (int i = 0; i < solid.Length; i++)
            {
                Vector3 point = At(i);
                solid[i] = (MarshMap.PushOut(point, Body) - point).sqrMagnitude > 0.0001f;
                float depth = MarshMap.DepthAt(point);
                deep[i] = depth > MarshMap.SwimDepth;
                slow[i] = deep[i] ? HunterMotion.WalkSpeed / HunterMotion.SwimSpeed : HunterMotion.WalkSpeed / HunterMotion.SpeedOnFoot(depth, false, false);
            }
            blocked = solid;
        }

        /// <summary>True when nothing solid is on the straight line between two points.</summary>
        static bool Clear(Vector3 a, Vector3 b)
        {
            float length = Gaze.Flat(a, b);
            for (float t = 0f; t < length; t += 0.4f)
            {
                Vector3 point = Vector3.Lerp(a, b, t / length);
                point.y = 0f;
                if ((MarshMap.PushOut(point, Body) - point).sqrMagnitude > 0.0001f) return false;
            }
            return true;
        }

        /// <param name="threat">Extra cost of one metre at a point. 0 is safe.</param>
        /// <returns>False if there is no way at all.</returns>
        public bool Find(Vector3 start, Vector3 goal, Func<Vector3, float> threat)
        {
            Survey();
            Way.Clear();
            open.Clear();
            for (int i = 0; i < cost.Length; i++) { cost[i] = float.MaxValue; danger[i] = -1f; done[i] = false; }
            int first = CellAt(start), last = CellAt(goal);
            cost[first] = 0f;
            from[first] = -1;
            Push(0f, first);
            while (open.Count > 0)
            {
                int cell = Pop();
                if (done[cell]) continue;
                done[cell] = true;
                if (cell == last) break;
                int column = cell % Count, row = cell / Count;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int x = column + dx, z = row + dz, next = z * Count + x;
                        if (dx == 0 && dz == 0 || x < 0 || z < 0 || x >= Count || z >= Count || done[next]) continue;
                        if (blocked[next] && next != last) continue;
                        // No squeezing between two trunks that touch at the corners.
                        if (dx != 0 && dz != 0 && (blocked[row * Count + x] || blocked[z * Count + column])) continue;
                        if (danger[next] < 0f) danger[next] = threat(At(next));
                        float reached = cost[cell] + (dx != 0 && dz != 0 ? 1.414f : 1f) * Cell * ((ByWater && deep[next] ? 0.75f : slow[next]) + danger[next]);
                        if (reached >= cost[next]) continue;
                        cost[next] = reached;
                        from[next] = cell;
                        Push(reached + Gaze.Flat(At(next), goal) * 0.75f, next);
                    }
            }
            if (!done[last]) return false;
            for (int cell = last; cell != first && cell >= 0; cell = from[cell]) Way.Add(At(cell));
            Way.Reverse();
            if (Way.Count > 0) Way[Way.Count - 1] = goal;
            else Way.Add(goal);
            return true;
        }

        /// <summary>The furthest point along the way that can be walked to in a straight line without cutting through danger.</summary>
        public Vector3 Next(Vector3 position)
        {
            while (Way.Count > 1 && Gaze.Flat(position, Way[0]) < Cell) Way.RemoveAt(0);
            int best = 0;
            for (int i = 1; i < Way.Count && i < 5; i++)
            {
                float most = 0f;
                for (int k = 0; k <= i; k++) most = Mathf.Max(most, danger[CellAt(Way[k])]);
                if (danger[CellAt(Vector3.Lerp(position, Way[i], 0.5f))] > most + 0.01f || !Clear(position, Way[i])) break;
                best = i;
            }
            return Way[best];
        }

        void Push(float value, int cell)
        {
            open.Add((value, cell));
            int i = open.Count - 1;
            while (i > 0 && open[(i - 1) / 2].cost > open[i].cost)
            {
                (open[i], open[(i - 1) / 2]) = (open[(i - 1) / 2], open[i]);
                i = (i - 1) / 2;
            }
        }

        int Pop()
        {
            int top = open[0].cell;
            open[0] = open[open.Count - 1];
            open.RemoveAt(open.Count - 1);
            for (int i = 0; ;)
            {
                int child = i * 2 + 1;
                if (child >= open.Count) return top;
                if (child + 1 < open.Count && open[child + 1].cost < open[child].cost) child++;
                if (open[i].cost <= open[child].cost) return top;
                (open[i], open[child]) = (open[child], open[i]);
                i = child;
            }
        }
    }
}
