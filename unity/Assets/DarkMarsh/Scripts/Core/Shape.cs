using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    public enum Slot
    {
        Mud, Bark, WetBark, Moss, HangingMoss, Leaves, Reed, DeadReed, Brass, DarkMetal, Furnace, Eye,
        Timber, Thatch, Rope, Bone, Cloth, Leather, Skin, Lantern,
        OldBrass, Rot, Cloak, LeafGreen, LeafBrown, Hair, Paint, EyeWhite, Iris, Pupil, Fang, Sprite, Feather,
        Stone, Gilt, Flesh, Shroud, Wax, Glass, OldBone,
        Hide, Belly
    }

    /// <summary>Rotation in Unity's Euler order, in managed code so shapes can be checked outside Unity.</summary>
    public readonly struct Frame
    {
        public readonly Vector3 X, Y, Z, Origin;

        public Frame(Vector3 x, Vector3 y, Vector3 z, Vector3 origin) { X = x; Y = y; Z = z; Origin = origin; }

        public static readonly Frame Identity = new Frame(Vector3.right, Vector3.up, Vector3.forward, Vector3.zero);

        public static Frame At(Vector3 origin, Vector3 euler)
        {
            return new Frame(Turn(Vector3.right, euler), Turn(Vector3.up, euler), Turn(Vector3.forward, euler), origin);
        }

        static Vector3 Turn(Vector3 v, Vector3 euler)
        {
            float x = euler.x * Mathf.Deg2Rad, y = euler.y * Mathf.Deg2Rad, z = euler.z * Mathf.Deg2Rad;
            v = new Vector3(v.x * Mathf.Cos(z) - v.y * Mathf.Sin(z), v.x * Mathf.Sin(z) + v.y * Mathf.Cos(z), v.z);
            v = new Vector3(v.x, v.y * Mathf.Cos(x) - v.z * Mathf.Sin(x), v.y * Mathf.Sin(x) + v.z * Mathf.Cos(x));
            return new Vector3(v.x * Mathf.Cos(y) + v.z * Mathf.Sin(y), v.y, -v.x * Mathf.Sin(y) + v.z * Mathf.Cos(y));
        }

        public Vector3 Direction(Vector3 v) => X * v.x + Y * v.y + Z * v.z;
        public Vector3 Point(Vector3 v) => Origin + Direction(v);
        public Vector3 LocalDirection(Vector3 v) => new Vector3(Vector3.Dot(X, v), Vector3.Dot(Y, v), Vector3.Dot(Z, v));
        public Vector3 LocalPoint(Vector3 v) => LocalDirection(v - Origin);
        /// <summary>The same frame, seen from inside this one.</summary>
        public Frame Local(Frame other) => new Frame(LocalDirection(other.X), LocalDirection(other.Y), LocalDirection(other.Z), LocalPoint(other.Origin));

        /// <summary>The angles that <see cref="At"/> would need to make this frame.</summary>
        public Vector3 Euler => new Vector3(-Mathf.Asin(Mathf.Clamp(Z.y, -1f, 1f)), Mathf.Atan2(Z.x, Z.z), Mathf.Atan2(X.y, Y.y)) * Mathf.Rad2Deg;

        public static Frame Facing(Vector3 origin, Vector3 forward, Vector3 up)
        {
            Vector3 z = forward.normalized, x = Vector3.Cross(up, z).normalized;
            return new Frame(x, Vector3.Cross(z, x), z, origin);
        }

        /// <summary>Turns one direction onto another, and a second one as near as it can.</summary>
        public static Frame Matching(Vector3 origin, Vector3 from, Vector3 fromSide, Vector3 to, Vector3 toSide)
        {
            Vector3 a = from.normalized, c = Vector3.Cross(a, fromSide).normalized, b = Vector3.Cross(c, a);
            Vector3 p = to.normalized, r = Vector3.Cross(p, toSide).normalized, q = Vector3.Cross(r, p);
            return new Frame(p * a.x + q * b.x + r * c.x, p * a.y + q * b.y + r * c.y, p * a.z + q * b.z + r * c.z, origin);
        }

        public static Frame Blend(Frame a, Frame b, float t) => t <= 0f ? a : t >= 1f ? b : Facing(Vector3.Lerp(a.Origin, b.Origin, t), Vector3.Lerp(a.Z, b.Z, t), Vector3.Lerp(a.Y, b.Y, t));

        public Frame Then(Frame child) => new Frame(Direction(child.X), Direction(child.Y), Direction(child.Z), Point(child.Origin));
    }

    /// <summary>Triangles for one material. Holds no engine objects.</summary>
    public sealed class Shape
    {
        public readonly List<Vector3> Vertices = new List<Vector3>();
        public readonly List<Vector2> Uvs = new List<Vector2>();
        public readonly List<int> Triangles = new List<int>();
        readonly List<int> groups = new List<int>();
        int group;
        Frame frame = Frame.Identity;
        float scale = 1f;

        public Shape Place(Vector3 position, Vector3 euler = default, float scale = 1f)
        {
            frame = Frame.At(position, euler);
            this.scale = scale;
            return this;
        }

        public void ResetPlace()
        {
            frame = Frame.Identity;
            scale = 1f;
        }

        public int Vertex(Vector3 position, Vector2 uv)
        {
            Vertices.Add(frame.Point(position * scale));
            Uvs.Add(uv);
            groups.Add(group);
            return Vertices.Count - 1;
        }

        public void NextGroup() => group++;

        public void Triangle(int a, int b, int c)
        {
            Triangles.Add(a); Triangles.Add(b); Triangles.Add(c);
        }

        /// <summary>Adds a triangle facing away from a point given in local space.</summary>
        void TriangleAwayFrom(int a, int b, int c, Vector3 inside)
        {
            Vector3 pa = Vertices[a], pb = Vertices[b], pc = Vertices[c];
            Vector3 normal = Vector3.Cross(pb - pa, pc - pa);
            if (Vector3.Dot(normal, (pa + pb + pc) / 3f - frame.Point(inside * scale)) >= 0f) Triangle(a, b, c);
            else Triangle(a, c, b);
        }

        /// <summary>A tapering tube along a path. Ridge adds bark-like lengthwise folds.</summary>
        public Shape Tube(IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, float ridge = 0f, int seed = 0,
            bool capStart = false, bool capEnd = true, float uvScale = 0.35f)
        {
            NextGroup();
            Vector3 side = Vector3.zero;
            float along = 0f;
            int first = Vertices.Count;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 forward = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i == 0) side = Vector3.Cross(forward, Mathf.Abs(forward.y) > 0.9f ? Vector3.right : Vector3.up);
                else along += (path[i] - path[i - 1]).magnitude;
                side = (side - forward * Vector3.Dot(side, forward)).normalized;
                Vector3 other = Vector3.Cross(forward, side);
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s % sides / (float)sides * Mathf.PI * 2f;
                    float cos = Mathf.Cos(angle), sin = Mathf.Sin(angle);
                    float radius = radii[i];
                    if (ridge > 0f)
                    {
                        float fold = Noise.Value(cos * 2.6f + 9f, sin * 2.6f + 9f, seed + along * 0.09f) - 0.5f;
                        float lump = Noise.Fbm(cos * 1.3f + 5f, sin * 1.3f + 5f, seed * 3f + along * 0.35f, 3) - 0.5f;
                        radius *= 1f + ridge * (fold * 1.4f + lump);
                    }
                    Vertex(path[i] + (side * cos + other * sin) * radius,
                        new Vector2(s / (float)sides * Mathf.Max(1f, Mathf.Round(radii[0] * 6.28f * uvScale)), along * uvScale));
                }
            }
            int ring = sides + 1;
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 inside = (path[i] + path[i + 1]) * 0.5f;
                for (int s = 0; s < sides; s++)
                {
                    int a = first + i * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    TriangleAwayFrom(a, b, c, inside);
                    TriangleAwayFrom(b, d, c, inside);
                }
            }
            if (capStart) Cap(path[0], first, sides, path[1]);
            if (capEnd) Cap(path[path.Count - 1], first + (path.Count - 1) * ring, sides, path[path.Count - 2]);
            return this;
        }

        /// <summary>A limb with an oval section. Radii are (along the wide axis, across it).</summary>
        public Shape Sweep(IReadOnlyList<Vector3> path, IReadOnlyList<Vector2> radii, Vector3 wide, int sides, float uvScale = 4f, bool capStart = true, bool capEnd = true)
        {
            NextGroup();
            int first = Vertices.Count, ring = sides + 1;
            float along = 0f, around = Mathf.Max(1f, Mathf.Round((radii[radii.Count / 2].x + radii[radii.Count / 2].y) * Mathf.PI * uvScale));
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 forward = (path[Mathf.Min(i + 1, path.Count - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
                if (i > 0) along += (path[i] - path[i - 1]).magnitude;
                Vector3 side = (wide - forward * Vector3.Dot(wide, forward)).normalized, other = Vector3.Cross(forward, side);
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s % sides / (float)sides * Mathf.PI * 2f;
                    Vertex(path[i] + side * (Mathf.Cos(angle) * radii[i].x) + other * (Mathf.Sin(angle) * radii[i].y), new Vector2(s / (float)sides * around, along * uvScale));
                }
            }
            for (int i = 0; i < path.Count - 1; i++)
            {
                Vector3 inside = (path[i] + path[i + 1]) * 0.5f;
                for (int s = 0; s < sides; s++)
                {
                    int a = first + i * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    TriangleAwayFrom(a, b, c, inside);
                    TriangleAwayFrom(b, d, c, inside);
                }
            }
            if (capStart) Cap(path[0], first, sides, path[1]);
            if (capEnd) Cap(path[path.Count - 1], first + (path.Count - 1) * ring, sides, path[path.Count - 2]);
            return this;
        }

        /// <summary>A sheet from a function of u and v, facing away from a point. Cells can be left out to make cracks and torn edges.</summary>
        public Shape Surface(int across, int down, bool closed, Func<float, float, Vector3> at, Vector3 inside, Func<Vector3, bool> keep = null, float uvAcross = 1f, float uvDown = 1f)
        {
            NextGroup();
            int ring = across + 1;
            var points = new Vector3[ring * (down + 1)];
            for (int j = 0; j <= down; j++)
                for (int i = 0; i <= across; i++) points[j * ring + i] = at((closed ? i % across : i) / (float)across, j / (float)down);

            // One facing for the whole sheet, so creases such as a mouth cannot flip single triangles.
            var cells = new List<int>();
            float facing = 0f;
            void Add(int a, int b, int c)
            {
                if (points[a] == points[b] || points[b] == points[c] || points[a] == points[c]) return;
                Vector3 middle = (points[a] + points[b] + points[c]) / 3f;
                if (keep != null && !keep(middle)) return;
                facing += Vector3.Dot(Vector3.Cross(points[b] - points[a], points[c] - points[a]), middle - inside);
                cells.Add(a); cells.Add(b); cells.Add(c);
            }
            for (int j = 0; j < down; j++)
                for (int i = 0; i < across; i++)
                {
                    int a = j * ring + i;
                    Add(a, a + 1, a + ring);
                    Add(a + 1, a + ring + 1, a + ring);
                }
            var used = new Dictionary<int, int>();
            int Use(int i)
            {
                if (!used.TryGetValue(i, out int index)) used[i] = index = Vertex(points[i], new Vector2(i % ring / (float)across * uvAcross, i / ring / (float)down * uvDown));
                return index;
            }
            for (int i = 0; i < cells.Count; i += 3)
            {
                int a = Use(cells[i]), b = Use(cells[i + 1]), c = Use(cells[i + 2]);
                if (facing >= 0f) Triangle(a, b, c);
                else Triangle(a, c, b);
            }
            return this;
        }

        /// <summary>A pointed leaf plate with a raised rib. The material draws both sides.</summary>
        public Shape Leaf(Vector3 root, Vector3 along, Vector3 outward, float length, float width, float curl = 0f, bool toothed = false)
        {
            NextGroup();
            along = along.normalized;
            outward = (outward - along * Vector3.Dot(outward, along)).normalized;
            Vector3 side = Vector3.Cross(outward, along);
            int rows = toothed ? 8 : 5, first = Vertices.Count;
            for (int r = 0; r <= rows; r++)
            {
                float t = r / (float)rows, half = width * 0.5f * (t < 0.35f ? Mathf.Lerp(0.6f, 1f, t / 0.35f) : 1f - Mathf.Pow((t - 0.35f) / 0.65f, 1.5f));
                if (toothed && r % 2 == 1) half *= 0.74f;
                Vector3 middle = root + along * (length * t) + outward * (curl * length * t * t);
                Vertex(middle - side * half, new Vector2(0f, t));
                Vertex(middle + outward * (width * 0.13f * (1f - t)), new Vector2(0.5f, t));
                Vertex(middle + side * half, new Vector2(1f, t));
            }
            Vector3 inside = root + along * (length * 0.5f) - outward * 10f;
            for (int r = 0; r < rows; r++)
                for (int k = 0; k < 2; k++)
                {
                    int a = first + r * 3 + k, b = a + 1, c = a + 3, d = c + 1;
                    TriangleAwayFrom(a, b, c, inside);
                    if (r < rows - 1) TriangleAwayFrom(b, d, c, inside);
                }
            return this;
        }

        void Cap(Vector3 centre, int ringStart, int sides, Vector3 inside)
        {
            int middle = Vertex(centre, new Vector2(0.5f, 0.5f));
            for (int s = 0; s < sides; s++) TriangleAwayFrom(middle, ringStart + s, ringStart + s + 1, inside);
        }

        /// <summary>A turned profile around Y. Points are (radius, height), bottom to top.</summary>
        public Shape Lathe(int sides, bool hardEdges, params Vector2[] profile)
        {
            float bottom = profile[0].y, top = profile[profile.Length - 1].y;
            NextGroup();
            for (int i = 0; i < profile.Length - 1; i++)
            {
                if (hardEdges) NextGroup();
                int first = Vertices.Count;
                for (int row = 0; row < 2; row++)
                    for (int s = 0; s <= sides; s++)
                    {
                        float angle = s % sides / (float)sides * Mathf.PI * 2f;
                        Vector2 p = profile[i + row];
                        Vertex(new Vector3(Mathf.Cos(angle) * p.x, p.y, Mathf.Sin(angle) * p.x),
                            new Vector2(s / (float)sides * 4f, p.y * 0.8f + p.x * 0.3f));
                    }
                Vector2 low = profile[i], high = profile[i + 1];
                // The surface normal of a profile segment, so inward-stepping rims also face the right way.
                Vector2 outward = new Vector2(high.y - low.y, low.x - high.x);
                if (outward.sqrMagnitude < 1e-8f) continue;
                for (int s = 0; s < sides; s++)
                {
                    float angle = (s + 0.5f) / sides * Mathf.PI * 2f;
                    Vector3 facing = new Vector3(Mathf.Cos(angle) * outward.x, outward.y, Mathf.Sin(angle) * outward.x).normalized;
                    Vector3 middle = new Vector3(Mathf.Cos(angle) * (low.x + high.x) * 0.5f, (low.y + high.y) * 0.5f,
                        Mathf.Sin(angle) * (low.x + high.x) * 0.5f);
                    int a = first + s, b = a + 1, c = a + sides + 1, d = c + 1;
                    TriangleAwayFrom(a, b, c, middle - facing * 10f);
                    TriangleAwayFrom(b, d, c, middle - facing * 10f);
                }
            }
            Disc(profile[0], sides, Vector3.up * (top + 1f));
            Disc(profile[profile.Length - 1], sides, Vector3.up * (bottom - 1f));
            return this;
        }

        void Disc(Vector2 edge, int sides, Vector3 inside)
        {
            if (edge.x < 0.001f) return;
            NextGroup();
            int middle = Vertex(new Vector3(0f, edge.y, 0f), new Vector2(0.5f, 0.5f));
            for (int s = 0; s <= sides; s++)
            {
                float angle = s / (float)sides * Mathf.PI * 2f;
                Vertex(new Vector3(Mathf.Cos(angle) * edge.x, edge.y, Mathf.Sin(angle) * edge.x),
                    new Vector2(0.5f + Mathf.Cos(angle) * 0.5f, 0.5f + Mathf.Sin(angle) * 0.5f));
            }
            for (int s = 0; s < sides; s++) TriangleAwayFrom(middle, middle + 1 + s, middle + 2 + s, inside);
        }

        public Shape Box(Vector3 centre, Vector3 size, float taper = 1f)
        {
            Vector3 half = size * 0.5f;
            Vector3 Corner(int i)
            {
                float y = (i & 2) != 0 ? 1f : -1f, shrink = y > 0f ? taper : 1f;
                return centre + new Vector3(((i & 1) != 0 ? half.x : -half.x) * shrink, half.y * y, ((i & 4) != 0 ? half.z : -half.z) * shrink);
            }
            int[] faces = { 0, 1, 2, 3, 4, 5, 6, 7, 0, 1, 4, 5, 2, 3, 6, 7, 0, 2, 4, 6, 1, 3, 5, 7 };
            for (int f = 0; f < 24; f += 4)
            {
                NextGroup();
                Vector3 a = Corner(faces[f]), b = Corner(faces[f + 1]), c = Corner(faces[f + 2]), d = Corner(faces[f + 3]);
                float u = (b - a).magnitude * 0.7f, v = (c - a).magnitude * 0.7f;
                int ia = Vertex(a, Vector2.zero), ib = Vertex(b, new Vector2(u, 0f));
                int ic = Vertex(c, new Vector2(0f, v)), id = Vertex(d, new Vector2(u, v));
                TriangleAwayFrom(ia, ib, ic, centre);
                TriangleAwayFrom(ib, id, ic, centre);
            }
            return this;
        }

        public Shape Blob(Vector3 centre, Vector3 radii, float rough = 0f, int seed = 0, int rings = 10, int sides = 16)
        {
            NextGroup();
            int first = Vertices.Count;
            for (int r = 0; r <= rings; r++)
            {
                float polar = r / (float)rings * Mathf.PI;
                for (int s = 0; s <= sides; s++)
                {
                    float angle = s % sides / (float)sides * Mathf.PI * 2f;
                    var direction = new Vector3(Mathf.Sin(polar) * Mathf.Cos(angle), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(angle));
                    float bump = 1f + rough * (Noise.Fbm(direction.x * 2.2f + 7f, direction.y * 2.2f + 7f, direction.z * 2.2f + seed, 3) - 0.5f) * 2f;
                    Vertex(centre + Vector3.Scale(direction * bump, radii), new Vector2(s / (float)sides * 3f, r / (float)rings * 2f));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int s = 0; s < sides; s++)
                {
                    int a = first + r * (sides + 1) + s, b = a + 1, c = a + sides + 1, d = c + 1;
                    if (r > 0) TriangleAwayFrom(a, b, c, centre);
                    if (r < rings - 1) TriangleAwayFrom(b, d, c, centre);
                }
            return this;
        }

        /// <summary>A flat double-use quad for leaves. The material draws both sides.</summary>
        public Shape Card(Vector3 centre, Vector3 right, Vector3 up)
        {
            NextGroup();
            int a = Vertex(centre - right - up, new Vector2(0f, 0f)), b = Vertex(centre + right - up, new Vector2(1f, 0f));
            int c = Vertex(centre - right + up, new Vector2(0f, 1f)), d = Vertex(centre + right + up, new Vector2(1f, 1f));
            Triangle(a, c, b);
            Triangle(b, c, d);
            return this;
        }

        public Shape Blade(Vector3 root, Vector3 lean, float height, float width, float turn)
        {
            NextGroup();
            var side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * width * 0.5f;
            Vector3 middle = root + Vector3.up * height * 0.55f + lean * 0.3f, tip = root + Vector3.up * height + lean;
            int a = Vertex(root - side, new Vector2(0f, 0f)), b = Vertex(root + side, new Vector2(1f, 0f));
            int c = Vertex(middle - side * 0.8f, new Vector2(0f, 0.55f)), d = Vertex(middle + side * 0.8f, new Vector2(1f, 0.55f));
            int e = Vertex(tip, new Vector2(0.5f, 1f));
            Triangle(a, c, b);
            Triangle(b, c, d);
            Triangle(c, e, d);
            return this;
        }

        /// <summary>Box-projects UVs by each triangle's dominant axis so carved stone, gilt, flesh and bone keep an even grain.</summary>
        public Shape Project(float scale = 1f)
        {
            var axisOf = new int[Vertices.Count];
            for (int i = 0; i < axisOf.Length; i++) axisOf[i] = -1;
            var copies = new Dictionary<(int, int), int>();
            Vector2 Uv(Vector3 p, int axis) => axis == 1 ? new Vector2(p.x, p.z) * scale : axis == 0 ? new Vector2(p.z, p.y) * scale : new Vector2(p.x, p.y) * scale;
            for (int t = 0; t < Triangles.Count; t += 3)
            {
                Vector3 a = Vertices[Triangles[t]], b = Vertices[Triangles[t + 1]], c = Vertices[Triangles[t + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                int axis = ay >= ax && ay >= az ? 1 : ax >= az ? 0 : 2;
                for (int k = 0; k < 3; k++)
                {
                    int v = Triangles[t + k];
                    if (axisOf[v] == -1)
                    {
                        axisOf[v] = axis;
                        Uvs[v] = Uv(Vertices[v], axis);
                    }
                    else if (axisOf[v] != axis)
                    {
                        var key = (v, axis);
                        if (!copies.TryGetValue(key, out int copy))
                        {
                            copy = Vertices.Count;
                            Vertices.Add(Vertices[v]);
                            Uvs.Add(Uv(Vertices[v], axis));
                            groups.Add(groups[v]);
                            copies[key] = copy;
                        }
                        Triangles[t + k] = copy;
                    }
                }
            }
            return this;
        }

        /// <summary>Normals averaged inside each smooth group, including across texture seams.</summary>
        public Vector3[] Normals()
        {
            var sums = new Dictionary<(int, int, int, int), Vector3>();
            (int, int, int, int) Key(int i)
            {
                Vector3 p = Vertices[i];
                return (groups[i], Mathf.RoundToInt(p.x * 2000f), Mathf.RoundToInt(p.y * 2000f), Mathf.RoundToInt(p.z * 2000f));
            }
            for (int t = 0; t < Triangles.Count; t += 3)
            {
                Vector3 a = Vertices[Triangles[t]];
                Vector3 normal = Vector3.Cross(Vertices[Triangles[t + 1]] - a, Vertices[Triangles[t + 2]] - a);
                for (int k = 0; k < 3; k++)
                {
                    var key = Key(Triangles[t + k]);
                    sums.TryGetValue(key, out Vector3 sum);
                    sums[key] = sum + normal;
                }
            }
            var normals = new Vector3[Vertices.Count];
            for (int i = 0; i < normals.Length; i++)
                normals[i] = sums.TryGetValue(Key(i), out Vector3 sum) && sum.sqrMagnitude > 1e-30f ? (sum / Mathf.Sqrt(sum.sqrMagnitude)) : Vector3.up;
            return normals;
        }
    }

    /// <summary>One moving piece of a model.</summary>
    public sealed class Part
    {
        public string Name;
        public int Parent;
        public Vector3 RestPosition, Position, Euler;
        public bool Hidden;
        public readonly SortedDictionary<Slot, Shape> Shapes = new SortedDictionary<Slot, Shape>();

        public Shape this[Slot slot]
        {
            get
            {
                if (!Shapes.TryGetValue(slot, out Shape shape)) Shapes[slot] = shape = new Shape();
                shape.ResetPlace();
                return shape;
            }
        }
    }

    /// <summary>A model made of nested parts. Poses move the parts; the scene copies them to transforms.</summary>
    public class Rig
    {
        public readonly List<Part> Parts = new List<Part>();

        public Part Add(string name, Part parent, Vector3 position)
        {
            var part = new Part
            {
                Name = name, Parent = parent == null ? -1 : Parts.IndexOf(parent), RestPosition = position, Position = position
            };
            Parts.Add(part);
            return part;
        }

        /// <summary>A part's place relative to the model root.</summary>
        public Frame FrameOf(Part part)
        {
            Frame local = Frame.At(part.Position, part.Euler);
            return part.Parent < 0 ? local : FrameOf(Parts[part.Parent]).Then(local);
        }
    }
}
