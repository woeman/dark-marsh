using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The giant's hit blocks: throat, cage and pipes are its weak points, the rest is armour.</summary>
    public sealed class MachineBody : HitBody
    {
        public Story Story;

        public MachineBody(MachineModel model) : base(model, MachineModel.Size, 14f)
        {
            // Weak points matched to the gothic cathedral giant: split throat, pointed-arch cage, dorsal organ pipes.
            Add(model.Head, P(0f, 0.24f, 0.26f), P(0f, 0.44f, 0.44f), 0.38f, WeakPoint.Throat);
            Add(model.Chest, P(0f, 1.16f, 0.56f), P(0f, 1.88f, 0.56f), 0.84f, WeakPoint.Cage);
            Add(model.Chest, P(-1.15f, 3.85f, -1.55f), P(1.15f, 3.85f, -1.55f), 0.72f, WeakPoint.Pipes);
            Add(model.Chest, P(0f, 2.45f, -1.78f), P(0f, 4.15f, -1.72f), 0.76f, WeakPoint.Pipes);

            Add(model.Head, P(0f, 0.96f, -0.04f), P(0f, 1.32f, -0.04f), 0.56f);
            Add(model.Chest, P(0f, 0.92f, -0.1f), P(0f, 0.92f, 0f), 1.04f);
            Add(model.Chest, P(-0.58f, 1.92f, -0.1f), P(0.58f, 1.92f, -0.1f), 1.24f);
            Add(model.Chest, P(-0.62f, 2.58f, 0f), P(0.62f, 2.58f, 0f), 0.88f);
            Add(model.Hips, P(-0.72f, 0f, 0f), P(0.72f, 0f, 0f), 0.76f);
            for (int i = 0; i < 2; i++)
            {
                Add(model.Thighs[i], Vector3.zero, model.Shins[i].RestPosition, 0.56f);
                Add(model.Shins[i], Vector3.zero, model.Feet[i].RestPosition, 0.52f);
                Add(model.Feet[i], P(0f, -0.15f, -0.3f), P(0f, -0.2f, 0.8f), 0.38f);
            }
            Add(model.HammerArm, Vector3.zero, Vector3.zero, 0.98f);
            Add(model.HammerArm, Vector3.zero, model.HammerFore.RestPosition, 0.56f);
            Add(model.HammerFore, Vector3.zero, model.HammerHead.RestPosition, 0.64f);
            Add(model.HammerHead, P(0f, -0.45f, 0f), P(0f, -1.55f, 0f), 0.96f);
            Add(model.ClawArm, Vector3.zero, Vector3.zero, 0.98f);
            Add(model.ClawArm, Vector3.zero, model.ClawFore.RestPosition, 0.52f);
            Add(model.ClawFore, Vector3.zero, model.Palm.RestPosition, 0.60f);
            Add(model.Palm, Vector3.zero, P(0f, -0.95f, 0f), 0.52f);
        }

        public override bool CanWound(WeakPoint weak) => Story.CanWound(weak);
        public override void Wound(WeakPoint weak, float force) => Story.Wound(weak, force);
    }
}
