using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The giant's hit blocks: throat, cage and pipes are its weak points, the rest is armour.</summary>
    public sealed class MachineBody : HitBody
    {
        public Story Story;

        public MachineBody(MachineModel model) : base(model, MachineModel.Size, 14f)
        {
            // The split bag of skin under the chin, the pointed arch in the chest, and the organ on the hunched back.
            Add(model.Head, P(0f, 0.18f, 0.30f), P(0f, 0.46f, 0.42f), 0.34f, WeakPoint.Throat);
            Add(model.Chest, P(0f, 0.58f, 0.52f), P(0f, 1.42f, 0.46f), 0.60f, WeakPoint.Cage);
            Add(model.Chest, P(-0.10f, 2.40f, -1.74f), P(-0.10f, 3.36f, -1.72f), 0.44f, WeakPoint.Pipes);
            Add(model.Chest, P(-0.72f, 2.42f, -1.56f), P(0.62f, 2.36f, -1.56f), 0.42f, WeakPoint.Pipes);

            Add(model.Head, P(0f, 1.00f, 0.02f), P(0f, 1.10f, 0.38f), 0.62f);
            for (int i = 0; i < model.Neck.Length; i++) Add(model.Neck[i], Vector3.zero, P(0f, 0f, 0.55f), 0.24f);
            Add(model.Chest, P(0f, 0.62f, -0.18f), P(0f, 1.00f, -0.22f), 0.80f);
            Add(model.Chest, P(-0.36f, 1.62f, -0.30f), P(0.36f, 1.62f, -0.30f), 0.88f);
            Add(model.Chest, P(0.78f, 2.30f, -0.66f), P(0.68f, 2.80f, -0.78f), 0.32f);
            Add(model.Waist, Vector3.zero, P(0f, 0.68f, 0f), 0.26f);
            Add(model.Hips, P(-0.52f, 0f, 0f), P(0.52f, 0f, 0f), 0.36f);
            for (int i = 0; i < 2; i++)
            {
                Add(model.Thighs[i], Vector3.zero, model.Shins[i].RestPosition, 0.29f);
                Add(model.Shins[i], Vector3.zero, model.Feet[i].RestPosition, 0.27f);
                Add(model.Feet[i], P(0f, -0.20f, -0.20f), P(0f, -0.24f, 0.72f), 0.26f);
            }
            Add(model.HammerArm, Vector3.zero, Vector3.zero, 0.42f);
            Add(model.HammerArm, Vector3.zero, model.HammerFore.RestPosition, 0.23f);
            Add(model.HammerFore, Vector3.zero, model.HammerHead.RestPosition, 0.23f);
            Add(model.HammerHead, P(0f, -0.70f, 0f), P(0f, -1.40f, 0f), 0.62f);
            Add(model.ClawArm, Vector3.zero, Vector3.zero, 0.42f);
            Add(model.ClawArm, Vector3.zero, model.ClawFore.RestPosition, 0.23f);
            Add(model.ClawFore, Vector3.zero, model.Palm.RestPosition, 0.23f);
            Add(model.Palm, Vector3.zero, P(0f, -1.10f, 0f), 0.32f);
        }

        public override bool CanWound(WeakPoint weak) => Story.CanWound(weak);
        public override void Wound(WeakPoint weak, float force) => Story.Wound(weak, force);
    }
}
