using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What an arrow can hit on the machine: rounded blocks that follow its parts. The three fires are the weak points.</summary>
    public sealed class MachineBody
    {
        struct Block { public Part Part; public Vector3 From, To; public float Radius; public WeakPoint? Weak; public Vector3 WorldFrom, WorldTo; }

        const float Reach = 11f;
        readonly MachineModel model;
        readonly Block[] blocks;
        Frame root = Frame.Identity;
        bool standing;

        public MachineBody(MachineModel model)
        {
            this.model = model;
            var list = new List<Block>();
            void Add(Part part, Vector3 from, Vector3 to, float radius, WeakPoint? weak = null) => list.Add(new Block { Part = part, From = from, To = to, Radius = radius, Weak = weak });
            static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

            // Weak points come first, so they win where they overlap the armour around them.
            Add(model.Head, P(0f, 0.1f, 0.3f), P(0f, 0.2f, 0.42f), 0.3f, WeakPoint.Throat);
            Add(model.Chest, P(-0.14f, 0.42f, 0.66f), P(0.14f, 0.42f, 0.66f), 0.52f, WeakPoint.Furnace);
            Add(model.Chest, P(-0.85f, 3.35f, -1.2f), P(0.85f, 3.45f, -1.2f), 0.52f, WeakPoint.Pipes);
            Add(model.Chest, P(0f, 2.3f, -1.75f), P(0f, 2.9f, -1.8f), 0.6f, WeakPoint.Pipes);

            Add(model.Head, P(0f, 0.72f, 0f), P(0f, 0.8f, 0f), 0.42f);
            Add(model.Chest, P(0f, 1.1f, -0.2f), P(0f, 2.1f, -0.2f), 0.88f);
            Add(model.Chest, P(0f, 0.4f, -0.1f), P(0f, 0.4f, 0f), 0.55f);
            Add(model.Chest, P(-1.6f, 2.5f, -0.15f), P(-0.9f, 2.6f, -0.2f), 0.52f);
            Add(model.Chest, P(0.9f, 2.6f, -0.2f), P(1.6f, 2.5f, -0.15f), 0.52f);
            Add(model.Hips, P(-0.7f, 0f, 0f), P(0.7f, 0f, 0f), 0.4f);
            for (int i = 0; i < 2; i++)
            {
                Add(model.Thighs[i], Vector3.zero, model.Shins[i].RestPosition, 0.32f);
                Add(model.Shins[i], Vector3.zero, model.Feet[i].RestPosition, 0.28f);
                Add(model.Feet[i], P(0f, -0.2f, -0.3f), P(0f, -0.25f, 0.7f), 0.26f);
            }
            Add(model.HammerArm, Vector3.zero, model.HammerFore.RestPosition, 0.34f);
            Add(model.HammerFore, Vector3.zero, model.HammerHead.RestPosition, 0.38f);
            Add(model.HammerHead, P(0f, -0.5f, 0f), P(0f, -0.8f, 0f), 0.64f);
            Add(model.ClawArm, Vector3.zero, model.ClawFore.RestPosition, 0.3f);
            Add(model.ClawFore, Vector3.zero, model.Palm.RestPosition, 0.32f);
            Add(model.Palm, Vector3.zero, P(0f, -0.7f, 0f), 0.35f);
            blocks = list.ToArray();
        }

        /// <summary>Call once the model has its pose for this frame.</summary>
        public void Place(Vector3 position, float yaw, bool up)
        {
            root = Frame.At(position, new Vector3(0f, yaw, 0f));
            standing = up;
            if (!up) return;
            for (int i = 0; i < blocks.Length; i++)
            {
                Frame frame = FrameOf(blocks[i].Part);
                blocks[i].WorldFrom = frame.Point(blocks[i].From);
                blocks[i].WorldTo = frame.Point(blocks[i].To);
            }
        }

        public Frame FrameOf(Part part) => root.Then(model.FrameOf(part));

        public bool Hit(Vector3 point, out Part part, out WeakPoint? weak)
        {
            part = null;
            weak = null;
            if (!standing || (point - root.Origin).sqrMagnitude > Reach * Reach) return false;
            foreach (Block block in blocks)
            {
                Vector3 along = block.WorldTo - block.WorldFrom;
                float t = Mathf.Clamp01(Vector3.Dot(point - block.WorldFrom, along) / Mathf.Max(0.0001f, along.sqrMagnitude));
                if ((block.WorldFrom + along * t - point).sqrMagnitude > block.Radius * block.Radius) continue;
                part = block.Part;
                weak = block.Weak;
                return true;
            }
            return false;
        }

        /// <summary>The middle of a weak point, for effects and tests.</summary>
        public Vector3 Centre(WeakPoint weak)
        {
            foreach (Block block in blocks) if (block.Weak == weak) return (block.WorldFrom + block.WorldTo) * 0.5f;
            return root.Origin;
        }
    }
}
