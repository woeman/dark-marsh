using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The giant's hit blocks: throat, cage and pipes are its weak points, the rest is armour.</summary>
    public sealed class MachineBody : HitBody
    {
        public Story Story;

        public MachineBody(MachineModel model) : base(model, MachineModel.Size, 14f)
        {
            Add(model.Head, P(0f, 0.12f, 0.3f), P(0f, 0.2f, 0.42f), 0.34f, WeakPoint.Throat);
            Add(model.Chest, P(-0.2f, MachineModel.CageMiddle.y, 0.45f), P(0.2f, MachineModel.CageMiddle.y, 0.45f), 0.84f, WeakPoint.Cage);
            Add(model.Chest, P(-1.05f, 3.5f, -1.3f), P(1.15f, 3.6f, -1.3f), 0.62f, WeakPoint.Pipes);
            Add(model.Chest, P(0f, 2.2f, -1.95f), P(0f, 3.3f, -2f), 0.7f, WeakPoint.Pipes);

            Add(model.Head, P(0f, 0.72f, 0f), P(0f, 0.85f, 0f), 0.46f);
            Add(model.Chest, P(0f, 0.9f, -0.1f), P(0f, 0.9f, 0f), 1f);
            Add(model.Chest, P(-0.55f, 1.9f, -0.1f), P(0.55f, 1.9f, -0.1f), 1.2f);
            Add(model.Chest, P(-0.6f, 2.55f, 0f), P(0.6f, 2.55f, 0f), 0.85f);
            Add(model.Hips, P(-0.7f, 0f, 0f), P(0.7f, 0f, 0f), 0.72f);
            for (int i = 0; i < 2; i++)
            {
                Add(model.Thighs[i], Vector3.zero, model.Shins[i].RestPosition, 0.54f);
                Add(model.Shins[i], Vector3.zero, model.Feet[i].RestPosition, 0.5f);
                Add(model.Feet[i], P(0f, -0.15f, -0.3f), P(0f, -0.2f, 0.8f), 0.36f);
            }
            Add(model.HammerArm, Vector3.zero, Vector3.zero, 0.95f);
            Add(model.HammerArm, Vector3.zero, model.HammerFore.RestPosition, 0.56f);
            Add(model.HammerFore, Vector3.zero, model.HammerHead.RestPosition, 0.64f);
            Add(model.HammerHead, P(0f, -0.5f, 0f), P(0f, -0.95f, 0f), 0.88f);
            Add(model.ClawArm, Vector3.zero, Vector3.zero, 0.95f);
            Add(model.ClawArm, Vector3.zero, model.ClawFore.RestPosition, 0.52f);
            Add(model.ClawFore, Vector3.zero, model.Palm.RestPosition, 0.6f);
            Add(model.Palm, Vector3.zero, P(0f, -0.9f, 0f), 0.5f);
        }

        public override bool CanWound(WeakPoint weak) => Story.CanWound(weak);
        public override void Wound(WeakPoint weak, float force) => Story.Wound(weak, force);
    }
}
