using DarkMarsh;
using UnityEngine;

/// <summary>One of each carving in <see cref="Ornament"/>, side by side, to judge them up close.</summary>
static class Sampler
{
    public static Rig Build()
    {
        var rig = new Rig();
        Part part = rig.Add("Sampler", null, Vector3.zero);
        for (int k = 0; k < 2; k++)
        {
            var path = new[] { new Vector3(-1.6f + k * 1.1f, 0f, 0f), new Vector3(-1.6f + k * 1.1f, 1f, 0f), new Vector3(-1.6f + k * 1.1f, 2f, 0f) };
            var radii = new[] { new Vector2(0.36f, 0.36f), new Vector2(0.32f, 0.32f), new Vector2(0.28f, 0.28f) };
            part[Slot.Stone].Sweep(path, radii, Vector3.right, 24, 0.4f);
            Ornament.Skin skin = Ornament.Limb(path, radii, Vector3.right);
            if (k == 0) { Ornament.Arcade(part[Slot.Stone], skin, 8, 0.08f, 0.45f, 0.018f); Ornament.Band(part[Slot.Gilt], skin, 0.5f, 0.03f, 20, part[Slot.OldBone]); Ornament.SkullBand(part, skin, 0.62f, 7, 0.3f, Vector3.up); Ornament.Script(part[Slot.Gilt], skin, 26, 0.76f, 0.86f, 0.008f, 1); }
            else { Ornament.Twist(part[Slot.Stone], skin, 5, 0.6f, 0.05f, 0.6f, 0.03f); Ornament.Staples(part[Slot.DarkMetal], skin, t => new Vector2(0.75f, 0.65f + t * 0.3f), 6, 0.04f, 0.012f); Ornament.WaxRuns(part[Slot.Wax], skin(0.75f, 0.62f, 0f), Vector3.right, Vector3.down, Vector3.back, 7, 0.4f, 0.7f, 1); }
        }
        Ornament.Skull(part, Frame.Facing(new Vector3(0.45f, 1.5f, 0f), Vector3.back, Vector3.up), 0.7f, 0.6f);
        Ornament.Hand(part[Slot.OldBone], Frame.Facing(new Vector3(0.35f, 0.6f, 0f), new Vector3(0f, 0.6f, -0.8f), new Vector3(0f, 1f, 1f)), 0.6f, 0.35f);
        Ornament.Hand(part[Slot.OldBone], Frame.Facing(new Vector3(0.85f, 0.5f, 0f), new Vector3(0.2f, 1f, -0.3f), new Vector3(0f, 0f, 1f)), 0.6f, 0.8f, 3);
        Ornament.Spire(part[Slot.Stone], part[Slot.Gilt], new Vector3(1.5f, 0f, 0f), Vector3.up, Vector3.back, 0.5f, 2f);
        Ornament.Beads(part, new[] { new Vector3(-0.1f, 2.1f, -0.2f), new Vector3(0.5f, 1.95f, -0.3f), new Vector3(1.2f, 2.1f, -0.2f) }, 0.025f);
        return rig;
    }
}
