using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What an arrow can hit on a machine: rounded blocks that follow its parts.</summary>
    public abstract class HitBody
    {
        struct Block { public Part Part; public Vector3 From, To; public float Radius; public WeakPoint? Weak; public Vector3 WorldFrom, WorldTo; }

        readonly Rig rig;
        readonly float size, reach;
        readonly List<Block> blocks = new List<Block>();
        Frame root = Frame.Identity;
        bool standing;

        protected HitBody(Rig rig, float size, float reach) { this.rig = rig; this.size = size; this.reach = reach; }

        /// <summary>What an arrow that does no harm sounds like when it hits.</summary>
        public virtual Struck Shell => Struck.Armour;

        public abstract bool CanWound(WeakPoint weak);
        public abstract void Wound(WeakPoint weak, float force);

        protected static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Earlier blocks win where blocks overlap, so weak points go first. Sizes are the model's own, before scaling.</summary>
        protected void Add(Part part, Vector3 from, Vector3 to, float radius, WeakPoint? weak = null) =>
            blocks.Add(new Block { Part = part, From = from * size, To = to * size, Radius = radius * size, Weak = weak });

        /// <summary>Call once the model has its pose for this frame.</summary>
        public void Place(Vector3 position, float yaw, bool up)
        {
            root = Frame.At(position, new Vector3(0f, yaw, 0f));
            standing = up;
            if (!up) return;
            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];
                Frame frame = FrameOf(block.Part);
                block.WorldFrom = frame.Point(block.From);
                block.WorldTo = frame.Point(block.To);
                blocks[i] = block;
            }
        }

        /// <summary>A part's place in the world, in metres.</summary>
        public Frame FrameOf(Part part)
        {
            Frame frame = rig.FrameOf(part);
            return root.Then(new Frame(frame.X, frame.Y, frame.Z, frame.Origin * size));
        }

        public bool Hit(Vector3 point, out Part part, out WeakPoint? weak)
        {
            part = null;
            weak = null;
            if (!standing || (point - root.Origin).sqrMagnitude > reach * reach) return false;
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
