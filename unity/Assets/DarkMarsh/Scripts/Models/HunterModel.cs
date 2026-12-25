using UnityEngine;

namespace DarkMarsh
{
    /// <summary>A stand-in hunter, 1.8 m tall: wide hat, oiled coat, lantern and a broken spear. Origin at the feet.</summary>
    public sealed class HunterModel : Rig
    {
        public readonly Part Hips, Torso, Head, LanternPart;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Thighs = new Part[2], Shins = new Part[2];

        public HunterModel()
        {
            Hips = Add("Hunter", null, new Vector3(0f, 0.92f, 0f));
            Hips[Slot.Leather].Lathe(12, false, new Vector2(0.17f, -0.06f), new Vector2(0.18f, 0.04f), new Vector2(0.16f, 0.12f));
            // Coat skirt.
            Hips[Slot.Cloth].Lathe(14, false, new Vector2(0.27f, -0.42f), new Vector2(0.24f, -0.25f), new Vector2(0.19f, -0.02f), new Vector2(0.165f, 0.1f));
            Torso = Add("Torso", Hips, new Vector3(0f, 0.08f, 0f));
            Torso[Slot.Cloth].Lathe(14, false, new Vector2(0.165f, 0f), new Vector2(0.18f, 0.16f), new Vector2(0.21f, 0.34f), new Vector2(0.17f, 0.46f), new Vector2(0.07f, 0.52f));
            Torso[Slot.Leather].Box(new Vector3(0f, 0.27f, -0.21f), new Vector3(0.3f, 0.34f, 0.16f), 0.9f);
            Torso[Slot.Rope].Tube(new[] { new Vector3(-0.16f, 0.02f, 0.16f), new Vector3(0.02f, 0.26f, 0.215f), new Vector3(0.17f, 0.46f, 0.08f) }, new[] { 0.022f, 0.022f, 0.022f }, 6);
            // The broken spear, carried across the back.
            Torso[Slot.Timber].Tube(new[] { new Vector3(-0.42f, -0.12f, -0.33f), new Vector3(0.36f, 0.78f, -0.33f) }, new[] { 0.021f, 0.019f }, 7, 0f, 0, true);
            Torso[Slot.DarkMetal].Tube(new[] { new Vector3(0.36f, 0.78f, -0.33f), new Vector3(0.42f, 0.85f, -0.33f), new Vector3(0.53f, 0.98f, -0.33f) }, new[] { 0.025f, 0.05f, 0.004f }, 6);
            Head = Add("Head", Torso, new Vector3(0f, 0.53f, 0.01f));
            Head[Slot.Skin].Blob(new Vector3(0f, 0.12f, 0.02f), new Vector3(0.095f, 0.125f, 0.105f));
            Head[Slot.Cloth].Lathe(12, false, new Vector2(0.1f, -0.05f), new Vector2(0.125f, 0.0f), new Vector2(0.105f, 0.07f));
            Head[Slot.Leather].Place(new Vector3(0f, 0.2f, 0.01f), new Vector3(-5f, 0f, 2f))
                .Lathe(18, false, new Vector2(0.27f, -0.02f), new Vector2(0.26f, 0f), new Vector2(0.13f, 0.02f), new Vector2(0.115f, 0.1f), new Vector2(0.06f, 0.15f), new Vector2(0.01f, 0.155f));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Arms[i] = Add(i == 0 ? "Right arm" : "Left arm", Torso, new Vector3(s * 0.21f, 0.42f, 0f));
                Arms[i][Slot.Cloth].Tube(new[] { Vector3.zero, new Vector3(s * 0.05f, -0.29f, 0f) }, new[] { 0.072f, 0.058f }, 10, 0f, 0, true);
                Forearms[i] = Add(i == 0 ? "Right forearm" : "Left forearm", Arms[i], new Vector3(s * 0.05f, -0.29f, 0f));
                Forearms[i][Slot.Cloth].Tube(new[] { Vector3.zero, new Vector3(0f, -0.23f, 0f) }, new[] { 0.058f, 0.05f }, 10, 0f, 0, true);
                Forearms[i][Slot.Leather].Blob(new Vector3(0f, -0.27f, 0.01f), new Vector3(0.042f, 0.06f, 0.05f), 0f, 0, 6, 8);
                Thighs[i] = Add(i == 0 ? "Right thigh" : "Left thigh", Hips, new Vector3(s * 0.095f, -0.02f, 0f));
                Thighs[i][Slot.Leather].Tube(new[] { Vector3.zero, new Vector3(0f, -0.44f, 0f) }, new[] { 0.09f, 0.066f }, 10, 0f, 0, true);
                Shins[i] = Add(i == 0 ? "Right boot" : "Left boot", Thighs[i], new Vector3(0f, -0.44f, 0f));
                Shins[i][Slot.Leather].Tube(new[] { Vector3.zero, new Vector3(0f, -0.38f, 0f) }, new[] { 0.07f, 0.062f }, 10, 0f, 0, true);
                Shins[i][Slot.Leather].Box(new Vector3(0f, -0.42f, 0.045f), new Vector3(0.105f, 0.085f, 0.27f), 0.85f);
            }
            LanternPart = Add("Lantern", Forearms[1], new Vector3(0f, -0.33f, 0.05f));
            LanternPart[Slot.DarkMetal].Lathe(8, true, new Vector2(0.055f, -0.2f), new Vector2(0.06f, -0.18f), new Vector2(0.05f, -0.16f));
            LanternPart[Slot.DarkMetal].Lathe(8, true, new Vector2(0.055f, -0.04f), new Vector2(0.045f, -0.01f), new Vector2(0.01f, 0.02f));
            LanternPart[Slot.Lantern].Lathe(8, false, new Vector2(0.038f, -0.16f), new Vector2(0.044f, -0.1f), new Vector2(0.038f, -0.04f));
        }

        public struct Pose { public float Stride, Speed, Swim, Stagger, Time; }

        public void Apply(in Pose pose)
        {
            float gait = Mathf.Clamp01(pose.Speed / 5f), swing = Mathf.Sin(pose.Stride) * 34f * gait;
            Hips.Position = Hips.RestPosition + new Vector3(0f, Mathf.Abs(Mathf.Cos(pose.Stride)) * 0.04f * gait - 0.02f, 0f);
            Hips.Euler = new Vector3(pose.Swim * 48f + pose.Stagger * 30f, 0f, pose.Stagger * Mathf.Sin(pose.Time * 7f) * 9f);
            Torso.Euler = new Vector3(4f + gait * 8f + Mathf.Sin(pose.Time * 1.4f), Mathf.Sin(pose.Stride) * 6f * gait, 0f);
            Head.Euler = new Vector3(-pose.Swim * 40f - gait * 5f, 0f, 0f);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f, kick = Mathf.Sin(pose.Stride * 1.3f + i * Mathf.PI) * 24f * pose.Swim;
                Thighs[i].Euler = new Vector3(-swing * s * (1f - pose.Swim) + kick, 0f, 0f);
                Shins[i].Euler = new Vector3((Mathf.Max(0f, Mathf.Cos(pose.Stride + i * Mathf.PI)) * 46f * gait + 5f) * (1f - pose.Swim) + 12f * pose.Swim, 0f, 0f);
            }
            Arms[0].Euler = new Vector3(swing * 0.8f - pose.Swim * (70f + Mathf.Sin(pose.Stride) * 40f), 0f, 7f);
            Forearms[0].Euler = new Vector3(-18f - gait * 22f, 0f, 0f);
            // The lantern arm is held out in front, high when swimming.
            Arms[1].Euler = new Vector3(-28f - swing * 0.2f - pose.Swim * 95f, 0f, -9f);
            Forearms[1].Euler = new Vector3(-52f + pose.Swim * 40f, 0f, 0f);
            LanternPart.Euler = new Vector3(80f - pose.Swim * 30f + Mathf.Sin(pose.Stride) * 8f * gait, 0f, 0f);
        }
    }
}
