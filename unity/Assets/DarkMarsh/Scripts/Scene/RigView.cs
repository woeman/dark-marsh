using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMarsh
{
    /// <summary>
    /// Puts a <see cref="Rig"/> in the scene and copies its pose to transforms. Combines each part's material slots into
    /// one multi-submesh mesh, shares meshes between identical rigs, and skips shadows or rendering at distance.
    /// </summary>
    public sealed class RigView
    {
        public readonly Transform Root;
        readonly Rig rig;
        readonly Transform[] parts;
        readonly Vector3[] lastPos, lastEuler, lastScale;
        readonly bool[] lastHidden;
        readonly MachineRig machineRig;
        readonly List<MeshRenderer> shadowCasters = new List<MeshRenderer>();
        readonly List<(MeshRenderer renderer, Slot[] slots, Material[] materials)> slotRenderers = new List<(MeshRenderer, Slot[], Material[])>();
        readonly Mesh[][] partMeshes;
        readonly Slot[][][] partSlots;
        bool visible = true, shadowsOn = true;

        /// <summary>Accumulates transformed vertices and precomputed normals for static mesh merging without losing smoothing groups.</summary>
        public sealed class Bucket
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<int> Triangles = new List<int>();
        }

        /// <summary>Slots that glow or are thin foliage and should never cast shadows.</summary>
        public static bool NoShadow(Slot slot) =>
            slot == Slot.Lantern || slot == Slot.Reed || slot == Slot.DeadReed || slot == Slot.Sprite
            || slot == Slot.Furnace || slot == Slot.Glass || slot == Slot.HangingMoss;

        public RigView(Rig rig, Transform parent, RigView sharedSource = null)
        {
            this.rig = rig;
            Root = new GameObject(rig.Parts[0].Name).transform;
            Root.SetParent(parent, false);
            int count = rig.Parts.Count;
            parts = new Transform[count];
            lastPos = new Vector3[count];
            lastEuler = new Vector3[count];
            lastScale = new Vector3[count];
            lastHidden = new bool[count];
            machineRig = rig as MachineRig;
            partMeshes = new Mesh[count][];
            partSlots = new Slot[count][][];

            bool share = sharedSource != null && sharedSource.partMeshes.Length == count;
            for (int i = 0; i < count; i++)
            {
                Part part = rig.Parts[i];
                Transform node = parts[i] = new GameObject(part.Name).transform;
                node.SetParent(part.Parent < 0 ? Root : parts[part.Parent], false);
                lastPos[i] = new Vector3(float.NaN, float.NaN, float.NaN);
                lastEuler[i] = new Vector3(float.NaN, float.NaN, float.NaN);
                lastScale[i] = Vector3.one;

                if (share)
                {
                    partMeshes[i] = sharedSource.partMeshes[i];
                    partSlots[i] = sharedSource.partSlots[i];
                }
                else BuildPartMeshes(part, out partMeshes[i], out partSlots[i]);

                AttachPartRenderers(node, part.Name, partMeshes[i], partSlots[i]);
            }
            Sync();
        }

        static void BuildPartMeshes(Part part, out Mesh[] meshes, out Slot[][] slots)
        {
            var castShapes = new List<(Slot slot, Shape shape)>();
            var noCastShapes = new List<(Slot slot, Shape shape)>();
            foreach (KeyValuePair<Slot, Shape> kv in part.Shapes)
            {
                if (kv.Value.Triangles.Count == 0) continue;
                if (NoShadow(kv.Key)) noCastShapes.Add((kv.Key, kv.Value));
                else castShapes.Add((kv.Key, kv.Value));
            }
            if (castShapes.Count == 0 && noCastShapes.Count == 0)
            {
                meshes = System.Array.Empty<Mesh>();
                slots = System.Array.Empty<Slot[]>();
                return;
            }
            if (castShapes.Count > 0 && noCastShapes.Count > 0)
            {
                meshes = new[] { ToMultiMesh(castShapes, out Slot[] s0), ToMultiMesh(noCastShapes, out Slot[] s1) };
                slots = new[] { s0, s1 };
            }
            else
            {
                var list = castShapes.Count > 0 ? castShapes : noCastShapes;
                meshes = new[] { ToMultiMesh(list, out Slot[] s0) };
                slots = new[] { s0 };
            }
        }

        void AttachPartRenderers(Transform node, string partName, Mesh[] meshes, Slot[][] slots)
        {
            for (int k = 0; k < meshes.Length; k++)
            {
                Mesh mesh = meshes[k];
                Slot[] group = slots[k];
                bool noCast = NoShadow(group[0]) || mesh.bounds.extents.magnitude < 0.24f;
                GameObject host = k == 0 ? node.gameObject : new GameObject(partName + " glow");
                if (k > 0) host.transform.SetParent(node, false);
                host.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = host.AddComponent<MeshRenderer>();
                Material[] mats = MaterialsFor(group);
                renderer.sharedMaterials = mats;
                renderer.shadowCastingMode = noCast ? ShadowCastingMode.Off : ShadowCastingMode.On;
                slotRenderers.Add((renderer, group, mats));
                if (!noCast) shadowCasters.Add(renderer);
            }
        }

        static Material[] MaterialsFor(Slot[] slots)
        {
            var mats = new Material[slots.Length];
            for (int i = 0; i < slots.Length; i++) mats[i] = Materials.Get(slots[i]);
            return mats;
        }

        public void Sync()
        {
            if (!visible) return;
            for (int i = 0; i < parts.Length; i++)
            {
                Part part = rig.Parts[i];
                if (part.Hidden != lastHidden[i])
                {
                    lastHidden[i] = part.Hidden;
                    parts[i].gameObject.SetActive(!part.Hidden);
                }
                if (part.Hidden) continue;
                if (part.Position != lastPos[i])
                {
                    lastPos[i] = part.Position;
                    parts[i].localPosition = part.Position;
                }
                if (part.Euler != lastEuler[i])
                {
                    lastEuler[i] = part.Euler;
                    parts[i].localEulerAngles = part.Euler;
                }
                if (machineRig != null)
                {
                    Vector3 scale = machineRig.ScaleOf(part);
                    if (scale != lastScale[i])
                    {
                        lastScale[i] = scale;
                        parts[i].localScale = scale;
                    }
                }
            }
        }

        /// <summary>Skips rendering beyond fog range and skips shadow casting at medium distance.</summary>
        public void SetDistance(float distance, float hideBeyond, float shadowBeyond)
        {
            bool wantVisible = distance <= hideBeyond;
            if (wantVisible != visible)
            {
                visible = wantVisible;
                Root.gameObject.SetActive(visible);
            }
            if (!visible) return;
            bool wantShadow = distance <= shadowBeyond;
            if (wantShadow == shadowsOn) return;
            shadowsOn = wantShadow;
            ShadowCastingMode mode = shadowsOn ? ShadowCastingMode.On : ShadowCastingMode.Off;
            for (int i = 0; i < shadowCasters.Count; i++) shadowCasters[i].shadowCastingMode = mode;
        }

        public Transform this[Part part] => parts[rig.Parts.IndexOf(part)];

        /// <summary>Replaces the shared material used by every submesh of a given slot across this rig.</summary>
        public void SetSlotMaterial(Slot slot, Material material)
        {
            if (material == null) return;
            for (int i = 0; i < slotRenderers.Count; i++)
            {
                var entry = slotRenderers[i];
                bool changed = false;
                for (int s = 0; s < entry.slots.Length; s++)
                {
                    if (entry.slots[s] != slot || entry.materials[s] == material) continue;
                    entry.materials[s] = material;
                    changed = true;
                }
                if (changed) entry.renderer.sharedMaterials = entry.materials;
            }
        }

        /// <summary>Merges a static rig whose parts never move apart into one or two multi-submesh renderers.</summary>
        public static Transform StaticMerged(Rig rig, Transform parent, Vector3 position, float turn, float roll = 0f, bool castShadows = true)
        {
            var root = new GameObject(rig.Parts[0].Name).transform;
            root.SetParent(parent, false);
            root.localPosition = position;
            root.localEulerAngles = new Vector3(0f, turn, roll);
            var castBuckets = new SortedDictionary<Slot, Bucket>();
            var noCastBuckets = new SortedDictionary<Slot, Bucket>();
            AppendRig(rig, Frame.Identity, 1f, castBuckets, noCastBuckets);
            AttachGroup(root, rig.Parts[0].Name, castBuckets, castShadows);
            AttachGroup(root, rig.Parts[0].Name + " glow", noCastBuckets, false);
            return root;
        }

        /// <summary>Copies all visible geometry of a rig into per-slot buckets at a world frame, preserving exact normals.</summary>
        public static void AppendRig(Rig rig, Frame world, float scale, SortedDictionary<Slot, Bucket> castBuckets, SortedDictionary<Slot, Bucket> noCastBuckets)
        {
            var hidden = new HashSet<int>();
            for (int p = 0; p < rig.Parts.Count; p++)
            {
                Part part = rig.Parts[p];
                if (part.Hidden || part.Parent >= 0 && hidden.Contains(part.Parent)) { hidden.Add(p); continue; }
                Frame frame = world.Then(ScaleFrame(rig.FrameOf(part), scale));
                foreach (KeyValuePair<Slot, Shape> kv in part.Shapes)
                {
                    if (kv.Value.Triangles.Count == 0) continue;
                    SortedDictionary<Slot, Bucket> map = NoShadow(kv.Key) ? noCastBuckets : castBuckets;
                    if (!map.TryGetValue(kv.Key, out Bucket bucket)) map[kv.Key] = bucket = new Bucket();
                    AppendShape(kv.Value, bucket, frame, scale);
                }
            }
        }

        /// <summary>Copies one shape into a bucket using precomputed smooth-group normals.</summary>
        public static void AppendShape(Shape source, Bucket target, Frame frame, float scale, Vector3[] cachedNormals = null)
        {
            int offset = target.Vertices.Count;
            Vector3[] norms = cachedNormals ?? source.Normals();
            for (int i = 0; i < source.Vertices.Count; i++)
            {
                target.Vertices.Add(frame.Point(source.Vertices[i] * scale));
                target.Normals.Add(frame.Direction(norms[i]).normalized);
                target.Uvs.Add(source.Uvs[i]);
            }
            for (int i = 0; i < source.Triangles.Count; i++) target.Triangles.Add(offset + source.Triangles[i]);
        }

        static Frame ScaleFrame(Frame f, float scale) => new Frame(f.X, f.Y, f.Z, f.Origin * scale);

        /// <summary>Attaches a multi-submesh MeshRenderer for a dictionary of buckets onto a parent transform.</summary>
        public static MeshRenderer AttachGroup(Transform parent, string name, SortedDictionary<Slot, Bucket> buckets, bool castShadows)
        {
            if (buckets.Count == 0) return null;
            var list = new List<(Slot slot, Bucket bucket)>(buckets.Count);
            foreach (KeyValuePair<Slot, Bucket> kv in buckets)
                if (kv.Value.Triangles.Count > 0) list.Add((kv.Key, kv.Value));
            if (list.Count == 0) return null;

            int totalVerts = 0;
            for (int i = 0; i < list.Count; i++) totalVerts += list[i].bucket.Vertices.Count;
            var verts = new Vector3[totalVerts];
            var norms = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];
            var subTris = new int[list.Count][];
            var slots = new Slot[list.Count];
            int cursor = 0;
            for (int i = 0; i < list.Count; i++)
            {
                slots[i] = list[i].slot;
                Bucket b = list[i].bucket;
                int vCount = b.Vertices.Count;
                for (int v = 0; v < vCount; v++)
                {
                    verts[cursor + v] = b.Vertices[v];
                    norms[cursor + v] = b.Normals[v];
                    uvs[cursor + v] = b.Uvs[v];
                }
                var tris = new int[b.Triangles.Count];
                for (int t = 0; t < tris.Length; t++) tris[t] = b.Triangles[t] + cursor;
                subTris[i] = tris;
                cursor += vCount;
            }
            var mesh = new Mesh { indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = list.Count;
            for (int i = 0; i < list.Count; i++) mesh.SetTriangles(subTris[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = MaterialsFor(slots);
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return renderer;
        }

        public static Mesh ToMultiMesh(List<(Slot slot, Shape shape)> pieces, out Slot[] slots)
        {
            slots = new Slot[pieces.Count];
            if (pieces.Count == 1)
            {
                slots[0] = pieces[0].slot;
                return ToMesh(pieces[0].shape);
            }
            int totalVerts = 0;
            for (int i = 0; i < pieces.Count; i++) totalVerts += pieces[i].shape.Vertices.Count;
            var verts = new Vector3[totalVerts];
            var uvs = new Vector2[totalVerts];
            var norms = new Vector3[totalVerts];
            var subTris = new int[pieces.Count][];
            int cursor = 0;
            for (int i = 0; i < pieces.Count; i++)
            {
                slots[i] = pieces[i].slot;
                Shape s = pieces[i].shape;
                int vCount = s.Vertices.Count;
                Vector3[] n = s.Normals();
                for (int v = 0; v < vCount; v++)
                {
                    verts[cursor + v] = s.Vertices[v];
                    uvs[cursor + v] = s.Uvs[v];
                    norms[cursor + v] = n[v];
                }
                var tris = new int[s.Triangles.Count];
                for (int t = 0; t < tris.Length; t++) tris[t] = s.Triangles[t] + cursor;
                subTris[i] = tris;
                cursor += vCount;
            }
            var mesh = new Mesh { indexFormat = totalVerts > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetNormals(norms);
            mesh.subMeshCount = pieces.Count;
            for (int i = 0; i < pieces.Count; i++) mesh.SetTriangles(subTris[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static Mesh ToMesh(Shape shape)
        {
            var mesh = new Mesh { indexFormat = shape.Vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(shape.Vertices);
            mesh.SetUVs(0, shape.Uvs);
            mesh.SetNormals(shape.Normals());
            mesh.SetTriangles(shape.Triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            mesh.UploadMeshData(true);
            return mesh;
        }

        public static MeshRenderer Renderer(string name, Mesh mesh, Slot slot, Transform parent)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Materials.Get(slot);
            if (NoShadow(slot)) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }
    }
}
