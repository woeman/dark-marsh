using UnityEngine;

namespace DarkMarsh
{
    /// <summary>What comes out when a cage breaks. Designer-facing: never name these on screen.</summary>
    public enum SoulKind { Rising, Spiteful, Blank }

    public enum SpritePhase { Bursting, Ascending, Hunting, WindingUp, Striking, Reeling, Returning, Fading }

    /// <summary>What a hunter can read on a machine before breaking it.</summary>
    public struct SoulTells
    {
        /// <summary>Candle flames: 0 dead still, 1 guttering wildly.</summary>
        public float Flicker;
        /// <summary>Puffs from the vents each second, and how uneven they are: 0 like a clock, 1 ragged.</summary>
        public float VentRate, VentRagged;
        /// <summary>How far the mask hangs to one side, in degrees.</summary>
        public float MaskTilt;

        public static SoulTells Of(SoulKind kind)
        {
            switch (kind)
            {
                case SoulKind.Rising: return new SoulTells { Flicker = 0.35f, VentRate = 0.3f, VentRagged = 0.3f, MaskTilt = 0f };
                case SoulKind.Spiteful: return new SoulTells { Flicker = 1f, VentRate = 1.4f, VentRagged = 1f, MaskTilt = 11f };
                default: return new SoulTells { Flicker = 0f, VentRate = 0.8f, VentRagged = 0f, MaskTilt = 0f };
            }
        }
    }

    /// <summary>One freed sprite, as the scene needs to draw it.</summary>
    public struct FreedSprite
    {
        public int Id;
        public SoulKind Kind;
        public SpritePhase Phase;
        public Vector3 Position;
        /// <summary>Yaw in degrees. PhaseShare runs 0 to 1 through the phase. Heat is 1 when fresh and 0 when it goes out.</summary>
        public float Yaw, Size, Age, PhaseShare, Heat;
    }
}
