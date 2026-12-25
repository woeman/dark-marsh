using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DarkMarsh
{
    /// <summary>Sky, sun, mist, exposure, the water surface and the black fog, all set through HDRP.</summary>
    public sealed class Atmosphere
    {
        readonly Light sun;
        readonly Exposure exposure;
        readonly GradientSky sky;
        readonly Fog fog;
        readonly Transform ring;
        readonly Transform[] banks;
        readonly float[] bankAngles;
        float shownDawn = -1f;

        public DawnLight Now { get; private set; }

        public Atmosphere(Transform parent)
        {
            var volumeObject = new GameObject("Dawn volume");
            volumeObject.transform.SetParent(parent, false);
            var volume = volumeObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.sharedProfile = profile;

            var environment = profile.Add<VisualEnvironment>(true);
            environment.skyType.value = (int)SkyType.Gradient;
            environment.cloudType.value = 0;
            environment.skyAmbientMode.value = SkyAmbientMode.Dynamic;

            sky = profile.Add<GradientSky>();
            sky.top.overrideState = sky.middle.overrideState = sky.bottom.overrideState = true;
            sky.gradientDiffusion.Override(1.6f);
            sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            sky.multiplier.overrideState = true;

            exposure = profile.Add<Exposure>();
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.overrideState = true;

            fog = profile.Add<Fog>();
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.colorMode.Override(FogColorMode.SkyColor);
            fog.meanFreePath.overrideState = fog.albedo.overrideState = true;
            fog.baseHeight.Override(2f);
            fog.maximumHeight.Override(26f);
            fog.maxFogDistance.Override(600f);
            fog.depthExtent.Override(130f);
            fog.anisotropy.Override(0.35f);

            profile.Add<WaterRendering>().enable.Override(true);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.22f);
            bloom.threshold.Override(0f);
            var occlusion = profile.Add<ScreenSpaceAmbientOcclusion>();
            occlusion.intensity.Override(1.1f);
            occlusion.radius.Override(3f);
            profile.Add<Vignette>().intensity.Override(0.26f);
            profile.Add<HDShadowSettings>().maxShadowDistance.Override(140f);

            sun = new GameObject("Dawn light").AddComponent<Light>();
            sun.gameObject.SetActive(false);
            sun.transform.SetParent(parent, false);
            sun.type = LightType.Directional;
            sun.shadows = LightShadows.Soft;
            sun.gameObject.AddComponent<HDAdditionalLightData>().SetShadowResolution(2048);
            sun.lightUnit = LightUnit.Lux;
            sun.gameObject.SetActive(true);

            BuildWater(parent);
            ring = new GameObject("Black fog").transform;
            ring.SetParent(parent, false);
            (banks, bankAngles) = BuildBlackFog();
        }

        static void BuildWater(Transform parent)
        {
            var water = new GameObject("Marsh water");
            water.SetActive(false);
            water.transform.SetParent(parent, false);
            water.transform.localScale = new Vector3(420f, 1f, 420f);
            var surface = water.AddComponent<WaterSurface>();
            surface.surfaceType = WaterSurfaceType.OceanSeaLake;
            surface.geometryType = WaterGeometryType.InstancedQuads;
            // Still, heavy water: barely a swell, small ripples.
            surface.repetitionSize = 90f;
            surface.largeWindSpeed = 3f;
            surface.largeChaos = 1f;
            surface.ripples = true;
            surface.ripplesWindSpeed = 2.5f;
            surface.ripplesChaos = 0.9f;
            surface.startSmoothness = 0.96f;
            surface.endSmoothness = 0.9f;
            // Peat-stained: murky brown-green that hides the bottom past knee depth.
            surface.refractionColor = new Color(0.16f, 0.13f, 0.07f);
            surface.absorptionDistance = 0.9f;
            surface.maxRefractionDistance = 0.4f;
            surface.scatteringColor = new Color(0.018f, 0.024f, 0.016f);
            surface.ambientScattering = 0.25f;
            surface.caustics = false;
            surface.foam = false;
            surface.underWater = false;
            water.SetActive(true);
        }

        /// <summary>
        /// Volumetric banks make the edge soft up close. Torn black curtains behind them keep it solid beyond the range
        /// of the volumetric grid. The curtains ignore the pale mist, which would otherwise wash them grey.
        /// </summary>
        (Transform[], float[]) BuildBlackFog()
        {
            const int count = 34;
            var made = new Transform[count];
            var angles = new float[count];
            for (int i = 0; i < count; i++)
            {
                float angle = angles[i] = i / (float)count * Mathf.PI * 2f;
                var bank = new GameObject("Fog bank " + (i + 1));
                bank.transform.SetParent(ring, false);
                var parameters = new LocalVolumetricFogArtistParameters(new Color(0.004f, 0.004f, 0.006f), 1.4f, 0f)
                {
                    size = new Vector3(18f, 20f, 21f),
                    positiveFade = new Vector3(0.2f, 0.55f, 0.15f),
                    negativeFade = new Vector3(0.45f, 0.05f, 0.15f),
                    distanceFadeStart = 110f,
                    distanceFadeEnd = 130f,
                    falloffMode = LocalVolumetricFogFalloffMode.Exponential
                };
                bank.AddComponent<LocalVolumetricFog>().parameters = parameters;
                bank.transform.localEulerAngles = new Vector3(0f, -angle * Mathf.Rad2Deg, 0f);
                made[i] = bank.transform;
            }
            for (int shell = 0; shell < 3; shell++)
            {
                var shape = new Shape();
                const int steps = 120;
                float push = 5f + shell * 7f, height = 21f + shell * 13f;
                for (int i = 0; i <= steps; i++)
                {
                    float angle = i / (float)steps * Mathf.PI * 2f, radius = FogRing.Rest.RadiusAt(angle) + push;
                    var foot = new Vector3(Mathf.Cos(angle) * radius, -4f, Mathf.Sin(angle) * radius);
                    float u = i / (float)steps * 6f + shell * 0.37f;
                    shape.Vertex(foot, new Vector2(u, 0f));
                    shape.Vertex(foot + Vector3.up * (height + 4f), new Vector2(u, 1f));
                    if (i == 0) continue;
                    int b = shape.Vertices.Count - 4;
                    shape.Triangle(b, b + 1, b + 2);
                    shape.Triangle(b + 1, b + 3, b + 2);
                }
                var curtain = new GameObject("Fog curtain " + (shell + 1));
                curtain.transform.SetParent(ring, false);
                curtain.AddComponent<MeshFilter>().sharedMesh = RigView.ToMesh(shape);
                var renderer = curtain.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = Materials.SeeThrough("Black fog", Materials.FogWall(shell * 10 + 3), new Color(0.003f, 0.003f, 0.005f, 0.96f), -10 - shell, true);
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            return (made, angles);
        }

        public void Tick(float dawn, in FogRing edge, float dread = 0f)
        {
            ring.localPosition = edge.Centre;
            ring.localScale = new Vector3(edge.Scale, 1f, edge.Scale);
            for (int i = 0; i < banks.Length; i++)
            {
                Vector3 point = (edge.EdgePoint(bankAngles[i]) - edge.Centre) / edge.Scale;
                banks[i].localPosition = point + point.normalized * (8f / edge.Scale) + Vector3.up * 7f;
            }

            if (Mathf.Abs(dawn - shownDawn) < 0.0005f) return;
            shownDawn = dawn;
            DawnLight now = Now = DawnLight.At(dawn);
            sky.top.value = now.SkyTop;
            sky.middle.value = now.SkyHorizon;
            sky.bottom.value = now.SkyBottom;
            sky.multiplier.value = now.Nits;
            exposure.fixedExposure.value = now.Exposure;
            fog.meanFreePath.value = now.FogDistance;
            fog.albedo.value = now.Fog;
            sun.color = now.Sun;
            sun.intensity = now.SunStrength * now.Nits * Mathf.PI;
            // The sun comes up behind the King, so it stands against the light.
            sun.transform.eulerAngles = new Vector3(now.SunHeight, 206f, 0f);
        }
    }
}
