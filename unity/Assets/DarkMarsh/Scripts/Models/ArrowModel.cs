using UnityEngine;

namespace DarkMarsh
{
    /// <summary>One arrow. Origin at the nock, point along +Z.</summary>
    public sealed class ArrowModel : Rig
    {
        public const float Length = 0.74f;

        public ArrowModel() => Build(Add("Arrow", null, Vector3.zero));

        public static void Build(Part part)
        {
            part[Slot.Thatch].Tube(new[] { new Vector3(0f, 0f, 0.008f), new Vector3(0f, 0f, Length - 0.05f) }, new[] { 0.004f, 0.004f }, 7);
            part[Slot.Bone].Tube(new[] { new Vector3(0f, 0f, -0.006f), new Vector3(0f, 0f, 0.012f) }, new[] { 0.0046f, 0.0044f }, 7);
            part[Slot.DarkMetal].Tube(new[] { new Vector3(0f, 0f, Length - 0.055f), new Vector3(0f, 0f, Length - 0.045f), new Vector3(0f, 0f, Length) }, new[] { 0.005f, 0.0095f, 0.0006f }, 4);
            for (int i = 0; i < 3; i++)
            {
                float turn = i * 2.094f + 0.5f;
                var vane = new Vector3(Mathf.Cos(turn), Mathf.Sin(turn), 0f);
                part[Slot.Feather].Leaf(new Vector3(0f, 0f, 0.014f) + vane * 0.009f, Vector3.forward + vane * 0.04f, Vector3.Cross(Vector3.forward, vane), 0.1f, 0.026f);
            }
        }
    }
}
