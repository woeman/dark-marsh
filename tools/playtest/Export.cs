using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using DarkMarsh;
using UnityEngine;

/// <summary>Writes posed models and their painted textures to one file that render.py can draw.</summary>
static class Export
{
    /// <summary>One model: kind@x,z,yaw{Field=value,...}, for example warden@2,0,180{Anger=1,Toll=1}. Fields are the model's own Pose fields.</summary>
    static (Rig rig, float size, Vector3 at, float yaw) Read(string spec)
    {
        string pose = "";
        int brace = spec.IndexOf('{');
        if (brace >= 0) { pose = spec.Substring(brace + 1).TrimEnd('}'); spec = spec.Substring(0, brace); }
        string[] halves = spec.Split('@');
        float[] n = halves.Length > 1 ? Array.ConvertAll(halves[1].Split(','), Number) : new float[3];
        var at = new Vector3(n[0], 0f, n[1]);
        T Fill<T>() where T : struct
        {
            object made = default(T);
            foreach (string pair in pose.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] sides = pair.Split('=');
                FieldInfo field = typeof(T).GetField(sides[0]) ?? throw new Exception($"{typeof(T).DeclaringType.Name}.Pose has no {sides[0]}");
                field.SetValue(made, field.FieldType == typeof(bool) ? sides[1] == "1" : field.FieldType == typeof(int) ? (object)(int)Number(sides[1]) : Number(sides[1]));
            }
            return (T)made;
        }
        switch (halves[0])
        {
            case "giant": { var m = new MachineModel(); var p = Fill<MachineModel.Pose>(); if (!pose.Contains("Rise")) p.Rise = 1f; m.Apply(p); return (m, MachineModel.Size, at, n[2]); }
            case "crawler": { var m = new AutomatonModel(AutomatonKind.Crawler); m.Apply(Fill<AutomatonModel.Pose>()); return (m, 1f, at, n[2]); }
            case "warden": { var m = new AutomatonModel(AutomatonKind.Warden); m.Apply(Fill<AutomatonModel.Pose>()); return (m, 1f, at, n[2]); }
            case "mourner": { var m = new MournerModel(); m.Apply(Fill<MournerModel.Pose>()); return (m, 1f, at, n[2]); }
            case "crocodile": { var m = new CrocodileModel(); m.Apply(Fill<CrocodileModel.Pose>()); at.y = n.Length > 3 ? n[3] : 0.45f; return (m, 1f, at, n[2]); }
            case "hunter": { var m = new HunterModel(); m.Apply(Fill<HunterModel.Pose>()); return (m, 1f, at, n[2]); }
            case "king": { var m = new KingModel(); m.Apply(Fill<KingModel.Pose>()); return (m, 1f, at, n[2]); }
            case "tree": return (Props.Tree(n.Length > 3 ? (int)n[3] : 0), 1f, at, n[2]);
            case "lamp": return (Props.LampPole(n.Length > 3 ? (int)n[3] : 0), 1f, at, n[2]);
            case "marks": return (Props.DragMarks(), 1f, at, n[2]);
            case "sampler": return (Sampler.Build(), 1f, at, n[2]);
            default: throw new Exception("Unknown model " + halves[0]);
        }
    }

    static float Number(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    public static void Run(string path, IEnumerable<string> specs)
    {
        var slots = new SortedSet<Slot>();
        using var w = new BinaryWriter(File.Create(path));
        void Text(string s) { byte[] b = Encoding.UTF8.GetBytes(s); w.Write(b.Length); w.Write(b); }
        var pieces = new List<Action>();
        var hidden = new HashSet<Part>();
        foreach (string spec in specs)
        {
            var (rig, size, at, yaw) = Read(spec);
            Frame root = Frame.At(at, new Vector3(0f, yaw, 0f));
            int triangles = 0;
            foreach (Part part in rig.Parts)
            {
                if (part.Hidden || part.Parent >= 0 && hidden.Contains(rig.Parts[part.Parent])) { hidden.Add(part); continue; }
                Frame frame = rig.FrameOf(part);
                foreach (KeyValuePair<Slot, Shape> piece in part.Shapes)
                {
                    slots.Add(piece.Key);
                    triangles += piece.Value.Triangles.Count / 3;
                    string name = spec.Split('@', '{')[0] + "/" + part.Name;
                    pieces.Add(() =>
                    {
                        Text(name);
                        Text(piece.Key.ToString());
                        Shape shape = piece.Value;
                        Vector3[] normals = shape.Normals();
                        w.Write(shape.Vertices.Count);
                        for (int i = 0; i < normals.Length; i++)
                        {
                            Vector3 p = root.Point(frame.Point(shape.Vertices[i]) * size), n = root.Direction(frame.Direction(normals[i]));
                            foreach (float f in new[] { p.x, p.y, p.z, n.x, n.y, n.z, shape.Uvs[i].x, shape.Uvs[i].y }) w.Write(f);
                        }
                        w.Write(shape.Triangles.Count);
                        foreach (int i in shape.Triangles) w.Write(i);
                    });
                }
            }
            Console.WriteLine($"{spec}: {rig.Parts.Count} parts, {triangles} triangles");
        }
        w.Write(pieces.Count);
        foreach (Action piece in pieces) piece();

        var kinds = new SortedSet<string>();
        w.Write(slots.Count);
        foreach (Slot slot in slots)
        {
            Surfaces.Look look = Surfaces.For(slot);
            Color glow = Surfaces.Glow(slot);
            kinds.Add(look.Surface);
            Text(slot.ToString());
            Text(look.Surface);
            foreach (float f in new[] { look.Colour.r, look.Colour.g, look.Colour.b, look.Smooth, look.Metal, look.Bump, look.Tile, glow.r, glow.g, glow.b, Surfaces.GlowTextured(slot) ? 1f : 0f, Surfaces.Cutout(slot) ? 1f : 0f }) w.Write(f);
        }
        w.Write(kinds.Count);
        foreach (string kind in kinds)
        {
            bool bumpy = Surfaces.Paint(kind, out Color32[] pixels, out Color32[] bumps);
            Text(kind);
            w.Write(Surfaces.Resolution(kind));
            w.Write(bumpy);
            foreach (Color32 c in pixels) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
            if (bumpy) foreach (Color32 c in bumps) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
        }
    }
}
