using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The weeping statue. Placeholder body until its real model is built. Origin at the feet.</summary>
    public sealed class MournerModel : MachineRig
    {
        public readonly Part Root, Body, Head;
        public readonly Part[] Arms = new Part[2], Forearms = new Part[2], Hands = new Part[2];
        public readonly SpriteBody Sprite;

        public struct Pose
        {
            /// <summary>Time only passes while nobody is looking.</summary>
            public float Time;
            /// <summary>The sprite's own clock. It is the one thing that never stops moving.</summary>
            public float SpriteTime;
            /// <summary>0 weeping into its hands, about 0.5 hands lowered and head tilted, 1 arms open and mask split.</summary>
            public float Reach;
            /// <summary>1 while it throws itself at the hunter.</summary>
            public float Lunge;
            public float Broken;
            public bool Empty;
        }

        public readonly Vector3 CageMiddle = new Vector3(0f, 0.42f, 0f);
        public const float SpriteSize = 0.6f;
        public float CageRadius => 0.3f;

        public MournerModel() : base(31)
        {
            Root = Add("Mourner", null, Vector3.zero);
            Body = Add("Body", Root, new Vector3(0f, 1.9f, 0f));
            Head = Add("Head", Body, new Vector3(0f, 1.05f, 0.1f));
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? 1f : -1f;
                Arms[i] = Add("Arm", Body, new Vector3(s * 0.38f, 0.85f, 0f));
                Forearms[i] = Add("Forearm", Arms[i], new Vector3(0f, -0.85f, 0f));
                Hands[i] = Add("Hand", Forearms[i], new Vector3(0f, -0.9f, 0f));
            }
            Sprite = new SpriteBody(this, Body, CageMiddle + new Vector3(0f, 0f, 0.1f), SpriteSize);
            Apply(default);
        }

        public void Apply(in Pose pose)
        {
            Sprite.Root.Hidden = pose.Empty;
            Sprite.Apply(new SpriteBody.Pose { Time = pose.SpriteTime, Fury = pose.Reach });
        }
    }
}
