using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace DarkMarsh
{
    /// <summary>Puts a <see cref="Rig"/> in the scene and copies its pose to transforms.</summary>
    public sealed class RigView
    {
        public readonly Transform Root;
        readonly Rig rig;
        readonly Transform[] parts;

        public RigView(Rig rig, Transform parent)
        {
            this.rig = rig;
            Root = new GameObject(rig.Parts[0].Name).transform;
            Root.SetParent(parent, false);
            parts = new Transform[rig.Parts.Count];
            for (int i = 0; i < parts.Length; i++)
            {
                Part part = rig.Parts[i];
                Transform node = parts[i] = new GameObject(part.Name).transform;
                node.SetParent(part.Parent < 0 ? Root : parts[part.Parent], false);
                foreach (KeyValuePair<Slot, Shape> piece in part.Shapes) Renderer(part.Name + " " + piece.Key, ToMesh(piece.Value), piece.Key, node);
            }
            Sync();
        }

        public void Sync()
        {
            for (int i = 0; i < parts.Length; i++)
            {
                parts[i].localPosition = rig.Parts[i].Position;
                parts[i].localEulerAngles = rig.Parts[i].Euler;
                if (parts[i].gameObject.activeSelf == rig.Parts[i].Hidden) parts[i].gameObject.SetActive(!rig.Parts[i].Hidden);
            }
        }

        public Transform this[Part part] => parts[rig.Parts.IndexOf(part)];

        public static Mesh ToMesh(Shape shape)
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(shape.Vertices);
            mesh.SetUVs(0, shape.Uvs);
            mesh.SetNormals(shape.Normals());
            mesh.SetTriangles(shape.Triangles, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static MeshRenderer Renderer(string name, Mesh mesh, Slot slot, Transform parent)
        {
            var piece = new GameObject(name);
            piece.transform.SetParent(parent, false);
            piece.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = piece.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = Materials.Get(slot);
            if (slot == Slot.Lantern || slot == Slot.Reed || slot == Slot.DeadReed) renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }
    }
}
