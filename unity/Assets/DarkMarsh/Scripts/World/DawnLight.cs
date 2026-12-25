using UnityEngine;

namespace DarkMarsh
{
    /// <summary>The light at one moment of the opening. Brightness is in screen terms at the chosen exposure.</summary>
    public struct DawnLight
    {
        public Color SkyTop, SkyHorizon, SkyBottom, Sun, Fog, Steam;
        public float SunStrength, SunHeight, Exposure, FogDistance;

        /// <summary>Turns screen brightness into nits (or lux) at this exposure, as HDRP's fixed exposure does.</summary>
        public float Nits => 1.2f * Mathf.Pow(2f, Exposure);

        static DawnLight Blend(DawnLight a, DawnLight b, float t)
        {
            return new DawnLight
            {
                SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, t), SkyHorizon = Color.Lerp(a.SkyHorizon, b.SkyHorizon, t),
                SkyBottom = Color.Lerp(a.SkyBottom, b.SkyBottom, t), Sun = Color.Lerp(a.Sun, b.Sun, t),
                Fog = Color.Lerp(a.Fog, b.Fog, t), Steam = Color.Lerp(a.Steam, b.Steam, t),
                SunStrength = Mathf.Lerp(a.SunStrength, b.SunStrength, t), SunHeight = Mathf.Lerp(a.SunHeight, b.SunHeight, t),
                Exposure = Mathf.Lerp(a.Exposure, b.Exposure, t), FogDistance = Mathf.Lerp(a.FogDistance, b.FogDistance, t)
            };
        }

        static readonly DawnLight[] Keys =
        {
            // Pale darkness: blue-grey, shapes only.
            new DawnLight { SkyTop = new Color(0.030f, 0.043f, 0.066f), SkyHorizon = new Color(0.105f, 0.135f, 0.165f), SkyBottom = new Color(0.03f, 0.04f, 0.045f),
                Sun = new Color(0.62f, 0.76f, 1f), SunStrength = 0.22f, SunHeight = 24f, Exposure = -1f, FogDistance = 48f,
                Fog = new Color(0.62f, 0.72f, 0.80f), Steam = new Color(0.16f, 0.18f, 0.20f) },
            // First grey light: colours returning.
            new DawnLight { SkyTop = new Color(0.10f, 0.135f, 0.18f), SkyHorizon = new Color(0.34f, 0.38f, 0.40f), SkyBottom = new Color(0.08f, 0.09f, 0.09f),
                Sun = new Color(0.86f, 0.90f, 1f), SunStrength = 0.65f, SunHeight = 16f, Exposure = 2f, FogDistance = 62f,
                Fog = new Color(0.72f, 0.76f, 0.78f), Steam = new Color(0.40f, 0.42f, 0.44f) },
            // Sunrise: low gold through the mist.
            new DawnLight { SkyTop = new Color(0.20f, 0.27f, 0.38f), SkyHorizon = new Color(0.95f, 0.66f, 0.42f), SkyBottom = new Color(0.16f, 0.13f, 0.10f),
                Sun = new Color(1f, 0.67f, 0.38f), SunStrength = 3.4f, SunHeight = 9f, Exposure = 6f, FogDistance = 85f,
                Fog = new Color(0.85f, 0.78f, 0.70f), Steam = new Color(0.86f, 0.74f, 0.62f) },
            // Morning: the marsh opens up.
            new DawnLight { SkyTop = new Color(0.30f, 0.43f, 0.62f), SkyHorizon = new Color(0.95f, 0.88f, 0.76f), SkyBottom = new Color(0.20f, 0.19f, 0.16f),
                Sun = new Color(1f, 0.87f, 0.68f), SunStrength = 4.6f, SunHeight = 22f, Exposure = 8f, FogDistance = 190f,
                Fog = new Color(0.9f, 0.9f, 0.88f), Steam = new Color(0.92f, 0.90f, 0.86f) }
        };

        /// <summary>0 is pale darkness, 1/3 grey light, 2/3 sunrise, 1 morning.</summary>
        public static DawnLight At(float progress)
        {
            float scaled = Mathf.Clamp01(progress) * (Keys.Length - 1);
            int index = Mathf.Min((int)scaled, Keys.Length - 2);
            return Blend(Keys[index], Keys[index + 1], scaled - index);
        }
    }
}
