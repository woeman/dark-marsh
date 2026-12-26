using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DarkMarsh
{
    /// <summary>
    /// Builds the Shaft when Play starts and runs its HDRP violet upwelling light, layered volumetric haze,
    /// cold-white stained glass, existing HunterModel and Crawler, input without mouse, slow P tour and procedural audio.
    /// Zero explanatory text ever appears on screen.
    /// </summary>
    public sealed class ShaftScene : MonoBehaviour
    {
        [SerializeField] float keyLookSpeed = 105f;
        [SerializeField] float mouseSensitivity = 0.11f;

        ShaftModel shaft;
        RigView shaftView;
        HunterModel hunter;
        RigView hunterView;
        AutomatonModel crawler;
        RigView crawlerView;
        ShaftWalker walker;
        ShaftStory story;
        ShaftSounds sounds;
        Puffs puffs;
        Camera view;

        Light crawlerSpot, chapelFill, rootPulseLight, skySun;
        Exposure exposure;
        Material coldGlassMat, violetGlowMat, cityLightMat, waterCurtainMat, coldStoneMat, candleFlameMat, paleWingMat, wingBodyMat, wingLightMat;
        Renderer rootVeinRenderer;
        readonly MaterialPropertyBlock veinBlock = new MaterialPropertyBlock();
        readonly List<Transform> arrowRoots = new List<Transform>();
        ArrowModel arrowModel;

        Vector2 keyLook;
        float tourHintTimer, restartHeld, shake;
        bool paused, showKeys = true;
        GUIStyle style;

        static readonly int EmissiveId = Shader.PropertyToID("_EmissiveColor");

        void Awake()
        {
            var world = new GameObject("The Shaft").transform;
            BuildShaftMaterials();

            // Build the Shaft geometry and apply cold-violet / cold-white HDRP material variants.
            shaft = new ShaftModel();
            shaftView = BuildShaftView(shaft, world);
            rootVeinRenderer = shaftView[shaft.RootVeins].GetComponentInChildren<MeshRenderer>();

            // Build top 25 m drowned marsh trees using the existing Props.Tree generator.
            BuildMarshTrees(world);

            // Existing HunterModel and lone wall-climbing Crawler.
            hunterView = new RigView(hunter = new HunterModel(), world);
            crawlerView = new RigView(crawler = new AutomatonModel(AutomatonKind.Crawler), world);
            arrowModel = new ArrowModel();

            // Camera with HDRP TAA and deep far clip for the 190 m drop and 3-layer city.
            view = Camera.main;
            if (view == null) view = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            if (!view.TryGetComponent(out AudioListener _)) view.gameObject.AddComponent<AudioListener>();
            if (!view.TryGetComponent(out HDAdditionalCameraData camData)) camData = view.gameObject.AddComponent<HDAdditionalCameraData>();
            camData.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            camData.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            view.fieldOfView = 60f;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 450f;

            BuildAtmosphereAndLights(world);
            puffs = new Puffs(96, world);
            sounds = new ShaftSounds(view.transform);

            Restart();
        }

        void Restart()
        {
            walker = new ShaftWalker();
            story = new ShaftStory();
            paused = false;
            tourHintTimer = 0f;
            shake = 0f;
            SyncVisuals(0f);
        }

        void BuildShaftMaterials()
        {
            // Clone existing HDRP Lit materials so Hollow materials stay untouched while the Shaft is cold, violet, still.
            coldStoneMat = new Material(Materials.Get(Slot.Stone)) { name = "ShaftColdStone" };
            coldStoneMat.SetColor("_BaseColor", new Color(0.36f, 0.37f, 0.45f));
            coldStoneMat.SetFloat("_Smoothness", 0.22f);
            HDMaterial.ValidateMaterial(coldStoneMat);

            coldGlassMat = new Material(Materials.Get(Slot.Glass)) { name = "ShaftColdWhiteGlass" };
            coldGlassMat.SetColor("_BaseColor", new Color(0.84f, 0.90f, 1.0f));
            coldGlassMat.SetColor(EmissiveId, new Color(2.2f, 2.65f, 3.6f));
            coldGlassMat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(coldGlassMat);

            violetGlowMat = new Material(Materials.Get(Slot.Sprite)) { name = "ShaftVioletBiolum" };
            violetGlowMat.SetColor("_BaseColor", new Color(0.26f, 0.12f, 0.52f));
            violetGlowMat.SetColor(EmissiveId, new Color(1.65f, 0.72f, 4.4f));
            violetGlowMat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(violetGlowMat);

            cityLightMat = new Material(Materials.Get(Slot.Lantern)) { name = "ShaftCityLight" };
            cityLightMat.SetColor("_BaseColor", new Color(0.95f, 0.91f, 1.0f));
            cityLightMat.SetColor(EmissiveId, new Color(6.4f, 5.4f, 9.8f));
            cityLightMat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(cityLightMat);

            candleFlameMat = new Material(Materials.Get(Slot.Lantern)) { name = "ShaftStillCandle" };
            candleFlameMat.SetColor("_BaseColor", new Color(1.0f, 0.93f, 0.76f));
            candleFlameMat.SetColor(EmissiveId, new Color(4.2f, 3.1f, 1.55f));
            candleFlameMat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(candleFlameMat);

            waterCurtainMat = Materials.SeeThrough("ShaftWaterCurtain", Texture2D.whiteTexture, new Color(0.68f, 0.74f, 0.92f, 0.18f), 8, true);

            // Delicate gossamer translucent wing membrane, dark-ivory bone body/veins, and dim soft chest heart-light.
            paleWingMat = Materials.SeeThrough("ShaftWingMembrane", Texture2D.whiteTexture, new Color(0.84f, 0.84f, 0.96f, 0.28f), 10, true);

            wingBodyMat = new Material(Materials.Get(Slot.OldBone)) { name = "ShaftWingBody" };
            wingBodyMat.SetColor("_BaseColor", new Color(0.26f, 0.24f, 0.32f));
            wingBodyMat.SetFloat("_Smoothness", 0.38f);
            wingBodyMat.SetColor(EmissiveId, new Color(0.02f, 0.015f, 0.05f));
            wingBodyMat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(wingBodyMat);

            wingLightMat = new Material(Materials.Get(Slot.Lantern)) { name = "ShaftWingLight" };
            wingLightMat.SetColor("_BaseColor", new Color(0.98f, 0.93f, 0.86f));
            wingLightMat.SetColor(EmissiveId, new Color(1.65f, 1.45f, 1.25f));
            wingLightMat.SetFloat("_EmissiveExposureWeight", 0f);
            HDMaterial.ValidateMaterial(wingLightMat);
        }

        RigView BuildShaftView(ShaftModel model, Transform parent)
        {
            var rigView = new RigView(model, parent);
            for (int i = 0; i < model.Parts.Count; i++)
            {
                Part p = model.Parts[i];
                Transform tr = rigView[p];
                bool isWater = p == model.WaterLip || p.Name.StartsWith("ShaftWaterDrop") || p.Name.StartsWith("ShaftRain");
                bool isWinged = p.Name.StartsWith("ShaftWinged");
                bool isCityLight = p.Name.StartsWith("CityLight");
                bool isCandle = p.Name.StartsWith("ChapelFlame");
                foreach (MeshRenderer mr in tr.GetComponentsInChildren<MeshRenderer>())
                {
                    if (isWater) { mr.sharedMaterial = waterCurtainMat; mr.shadowCastingMode = ShadowCastingMode.Off; continue; }
                    if (isWinged)
                    {
                        mr.shadowCastingMode = ShadowCastingMode.Off;
                        if (mr.gameObject.name.EndsWith(" Wax")) mr.sharedMaterial = paleWingMat;
                        else if (mr.gameObject.name.EndsWith(" Sprite")) mr.sharedMaterial = wingLightMat;
                        else if (mr.gameObject.name.EndsWith(" OldBone")) mr.sharedMaterial = wingBodyMat;
                        continue;
                    }
                    if (isCityLight) { mr.sharedMaterial = cityLightMat; mr.shadowCastingMode = ShadowCastingMode.Off; continue; }
                    if (isCandle) { mr.sharedMaterial = candleFlameMat; mr.shadowCastingMode = ShadowCastingMode.Off; continue; }
                    if (mr.gameObject.name.EndsWith(" Glass")) mr.sharedMaterial = coldGlassMat;
                    else if (mr.gameObject.name.EndsWith(" Sprite")) mr.sharedMaterial = violetGlowMat;
                    else if (mr.gameObject.name.EndsWith(" Stone")) mr.sharedMaterial = coldStoneMat;
                }
            }
            return rigView;
        }

        static void BuildMarshTrees(Transform world)
        {
            var templates = new List<(Slot slot, Mesh mesh)>[Props.TreeKinds];
            for (int k = 0; k < templates.Length; k++)
            {
                templates[k] = new List<(Slot, Mesh)>();
                foreach (KeyValuePair<Slot, Shape> kv in Props.Tree(k).Parts[0].Shapes)
                    templates[k].Add((kv.Key, RigView.ToMesh(kv.Value)));
            }
            var forest = new GameObject("Shaft Rim Trees").transform;
            forest.SetParent(world, false);
            foreach (MarshMap.Spot spot in ShaftMap.MarshTrees())
            {
                var tree = new GameObject("Tree").transform;
                tree.SetParent(forest, false);
                tree.localPosition = spot.Position;
                tree.localEulerAngles = new Vector3(0f, spot.Turn, 0f);
                tree.localScale = Vector3.one * spot.Size;
                foreach ((Slot slot, Mesh mesh) in templates[spot.Kind % templates.Length])
                    RigView.Renderer(slot.ToString(), mesh, slot, tree);
            }
        }

        void BuildAtmosphereAndLights(Transform world)
        {
            // Global HDRP Volume: first grey light sky above, violet volumetric depth haze below, ACES, SSAO, bloom.
            var volObj = new GameObject("Shaft Atmosphere");
            volObj.transform.SetParent(world, false);
            var vol = volObj.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 12f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            vol.sharedProfile = profile;

            var env = profile.Add<VisualEnvironment>(true);
            env.skyType.value = (int)SkyType.Gradient;
            env.cloudType.value = 0;
            env.skyAmbientMode.value = SkyAmbientMode.Dynamic;

            var sky = profile.Add<GradientSky>();
            sky.top.Override(new Color(0.08f, 0.10f, 0.15f));
            sky.middle.Override(new Color(0.24f, 0.27f, 0.32f));
            sky.bottom.Override(new Color(0.06f, 0.04f, 0.12f));
            sky.gradientDiffusion.Override(1.5f);
            sky.skyIntensityMode.Override(SkyIntensityMode.Multiplier);
            sky.multiplier.Override(1.25f);

            exposure = profile.Add<Exposure>();
            exposure.mode.Override(ExposureMode.Fixed);
            exposure.fixedExposure.Override(0.4f);

            var fog = profile.Add<Fog>();
            fog.enabled.Override(true);
            fog.enableVolumetricFog.Override(true);
            fog.colorMode.Override(FogColorMode.ConstantColor);
            fog.albedo.Override(new Color(0.16f, 0.12f, 0.28f));
            fog.meanFreePath.Override(88f);
            fog.baseHeight.Override(-145f);
            fog.maximumHeight.Override(18f);
            fog.maxFogDistance.Override(320f);
            fog.depthExtent.Override(190f);
            fog.anisotropy.Override(0.42f);

            profile.Add<WaterRendering>().enable.Override(true);
            profile.Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.28f);
            bloom.threshold.Override(0.6f);
            var ao = profile.Add<ScreenSpaceAmbientOcclusion>();
            ao.intensity.Override(1.25f);
            ao.radius.Override(3.2f);
            profile.Add<HDShadowSettings>().maxShadowDistance.Override(120f);

            // First grey light directional sky softly grazing the top 25 m drowned marsh.
            skySun = new GameObject("First Grey Light").AddComponent<Light>();
            skySun.gameObject.SetActive(false);
            skySun.transform.SetParent(world, false);
            skySun.type = LightType.Directional;
            skySun.color = new Color(0.76f, 0.82f, 0.94f);
            skySun.shadows = LightShadows.Soft;
            skySun.gameObject.AddComponent<HDAdditionalLightData>().SetShadowResolution(2048);
            skySun.lightUnit = LightUnit.Lux;
            skySun.intensity = 1.6f;
            skySun.transform.eulerAngles = new Vector3(19f, 208f, 0f);
            skySun.gameObject.SetActive(true);

            // Top marsh water sheet at y = 0 (thin dark peat water spilling over the sinkhole rim).
            var water = new GameObject("Shaft Marsh Water");
            water.SetActive(false);
            water.transform.SetParent(world, false);
            water.transform.localScale = new Vector3(120f, 1f, 120f);
            var ws = water.AddComponent<WaterSurface>();
            ws.surfaceType = WaterSurfaceType.OceanSeaLake;
            ws.geometryType = WaterGeometryType.InstancedQuads;
            ws.repetitionSize = 60f;
            ws.largeWindSpeed = 1.6f;
            ws.ripples = true;
            ws.ripplesWindSpeed = 1.8f;
            ws.startSmoothness = 0.95f;
            ws.refractionColor = new Color(0.10f, 0.09f, 0.12f);
            ws.scatteringColor = new Color(0.014f, 0.016f, 0.024f);
            ws.caustics = false;
            ws.foam = false;
            ws.underWater = false;
            water.SetActive(true);

            // Layered violet volumetric haze strata from Y = -24 m down to Y = -156 m so depth reads in distinct curtains.
            float[] hazeY = { -24f, -56f, -88f, -122f, -156f };
            float[] hazeMfp = { 62f, 48f, 36f, 28f, 22f };
            Color[] hazeCols =
            {
                new Color(0.18f, 0.16f, 0.28f),
                new Color(0.22f, 0.14f, 0.38f),
                new Color(0.28f, 0.15f, 0.50f),
                new Color(0.32f, 0.16f, 0.58f),
                new Color(0.24f, 0.12f, 0.48f)
            };
            for (int i = 0; i < hazeY.Length; i++)
            {
                var slab = new GameObject("Violet Haze Layer " + (i + 1));
                slab.transform.SetParent(world, false);
                slab.transform.localPosition = new Vector3(0f, hazeY[i], 0f);
                float span = i < 2 ? 44f : i < 3 ? 68f : 120f;
                var parms = new LocalVolumetricFogArtistParameters(hazeCols[i], hazeMfp[i], 0f)
                {
                    size = new Vector3(span, 24f, span),
                    positiveFade = new Vector3(0.2f, 0.4f, 0.2f),
                    negativeFade = new Vector3(0.2f, 0.4f, 0.2f),
                    distanceFadeStart = 200f,
                    distanceFadeEnd = 260f,
                    falloffMode = LocalVolumetricFogFalloffMode.Linear
                };
                slab.AddComponent<LocalVolumetricFog>().parameters = parms;
            }

            // VIOLET BIOLUMINESCENT UPWELLING LIGHTS FROM BELOW (NO TORCHES ANYWHERE).
            Hollow.AddLamp(world, new Vector3(0f, -166f, 0f), 14000f, 150f, new Color(0.46f, 0.24f, 1.0f));
            Hollow.AddLamp(world, new Vector3(16f, -132f, -12f), 6500f, 110f, new Color(0.56f, 0.34f, 1.0f));
            Hollow.AddLamp(world, new Vector3(-16f, -132f, 14f), 6500f, 110f, new Color(0.48f, 0.28f, 1.0f));
            Hollow.AddLamp(world, new Vector3(0f, -94f, 0f), 4200f, 95f, new Color(0.62f, 0.46f, 1.0f));
            Hollow.AddLamp(world, new Vector3(0f, -52f, 0f), 1200f, 65f, new Color(0.58f, 0.44f, 0.96f));
            // Cold-white stained glass bounce fills inside the upper wall tiers.
            Hollow.AddLamp(world, new Vector3(0f, -16f, 0f), 180f, 40f, new Color(0.74f, 0.80f, 0.98f));

            // Wax Chapel still candle glow (scales down subtly as individual candles go out).
            chapelFill = Hollow.AddLamp(world, new Vector3(19.0f, ShaftMap.ChapelY + 1.8f, 0f), 42f, 16f, new Color(1.0f, 0.86f, 0.62f));
            // Root Bridge living violet pulse light.
            rootPulseLight = Hollow.AddLamp(world, new Vector3(0f, ShaftMap.RootY + 0.8f, 0f), 18f, 18f, new Color(0.62f, 0.38f, 1.0f));

            // Lone Wall Crawler's narrow roving light (its primary visual tell on the dark Shaft wall).
            var spotObj = new GameObject("Crawler Light");
            spotObj.SetActive(false);
            spotObj.transform.SetParent(world, false);
            crawlerSpot = spotObj.AddComponent<Light>();
            crawlerSpot.type = LightType.Spot;
            crawlerSpot.spotAngle = 36f;
            crawlerSpot.innerSpotAngle = 16f;
            crawlerSpot.range = 24f;
            crawlerSpot.color = new Color(1.0f, 0.56f, 0.16f);
            spotObj.AddComponent<HDAdditionalLightData>();
            crawlerSpot.lightUnit = LightUnit.Candela;
            crawlerSpot.intensity = 160f;
            spotObj.SetActive(true);
        }

        void Update()
        {
            Keyboard keys = Keyboard.current;
            Gamepad pad = Gamepad.current;
            Mouse mouse = Mouse.current;

            bool pausePress = keys != null && keys.escapeKey.wasPressedThisFrame || pad != null && pad.startButton.wasPressedThisFrame;
            bool tourPress = keys != null && keys.pKey.wasPressedThisFrame || pad != null && pad.selectButton.wasPressedThisFrame;
            if (pausePress)
            {
                paused = !paused;
                Time.timeScale = paused ? 0f : 1f;
                AudioListener.pause = paused;
            }
            if (tourPress)
            {
                if (paused) { paused = false; Time.timeScale = 1f; AudioListener.pause = false; }
                walker.SetTouring(!walker.Touring);
                tourHintTimer = walker.Touring ? 4.5f : 0f;
            }
            if (paused)
            {
                if (keys != null && keys.rKey.wasPressedThisFrame) { Time.timeScale = 1f; AudioListener.pause = false; Restart(); }
                return;
            }

            if (keys != null)
            {
                if (keys.f1Key.wasPressedThisFrame) showKeys = !showKeys;
                restartHeld = keys.rKey.isPressed ? restartHeld + Time.deltaTime : 0f;
                if (restartHeld >= 1f) { restartHeld = float.NegativeInfinity; Restart(); return; }
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            ShaftWalker.Input input = ReadInput(dt, keys, pad, mouse);

            // Moving, jumping or sneaking during the slow P tour seamlessly returns control to the player.
            if (walker.Touring && (input.Move.sqrMagnitude > 0.08f || input.JumpPressed || input.SneakToggle || input.AimHeld))
                walker.SetTouring(false);

            walker.Tick(dt, Time.time, input);

            Vector3 camFwd = Quaternion.Euler(walker.RenderedCameraPitch, walker.RenderedCameraYaw, 0f) * Vector3.forward;
            bool knock = input.KnockPressed || walker.TourKnock;
            if (walker.TourShootBell) story.StrikeBell(1.05f);

            story.Tick(dt, walker.Position, walker.HorizontalSpeed, walker.Shouldering, camFwd,
                walker.HeartbeatRateHz, input.AimHeld, input.AimCancel, knock, walker.CameraPosition);

            // Mirror bow draw/aim into HunterModel.Pose.
            walker.Pose.Draw = story.BowDraw;
            walker.Pose.Aim = Mathf.MoveTowards(walker.Pose.Aim, story.BowAiming ? 1f : 0f, dt * 5f);
            walker.Pose.AimPitch = -walker.RenderedCameraPitch;
            walker.Pose.HasArrow = story.BowAiming && story.Quiver > 0;
            walker.Pose.Spent = HunterModel.QuiverSize - story.Quiver;

            TriggerEvents(dt);
            SyncVisuals(dt);
            sounds.Tick(dt, walker.Position, story);
            if (walker.Touring) tourHintTimer = Mathf.Max(0f, tourHintTimer - dt);
        }

        ShaftWalker.Input ReadInput(float dt, Keyboard keys, Gamepad pad, Mouse mouse)
        {
            var inp = new ShaftWalker.Input();
            Vector2 move = Vector2.zero;
            Vector2 look = Vector2.zero;
            if (keys != null)
            {
                move.x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
                move.y = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
                inp.Run = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
                inp.SneakToggle = keys.cKey.wasPressedThisFrame;
                inp.JumpPressed = keys.spaceKey.wasPressedThisFrame;
                inp.AimHeld = keys.fKey.isPressed || keys.enterKey.isPressed;
                inp.AimCancel = keys.qKey.wasPressedThisFrame;
                inp.KnockPressed = keys.eKey.wasPressedThisFrame;

                var held = new Vector2((keys.lKey.isPressed ? 1f : 0f) - (keys.jKey.isPressed ? 1f : 0f), (keys.kKey.isPressed ? 1f : 0f) - (keys.iKey.isPressed ? 1f : 0f));
                keyLook = Vector2.MoveTowards(keyLook, held, dt * 7f);
                look += new Vector2(keyLook.x, keyLook.y * 0.72f) * keyLookSpeed * dt;
            }
            if (pad != null)
            {
                move += pad.leftStick.ReadValue();
                Vector2 rStick = pad.rightStick.ReadValue();
                look += new Vector2(rStick.x, -rStick.y) * 145f * dt;
                inp.Run |= pad.leftShoulder.isPressed || pad.leftStickButton.isPressed;
                inp.SneakToggle |= pad.rightStickButton.wasPressedThisFrame;
                inp.JumpPressed |= pad.buttonSouth.wasPressedThisFrame;
                inp.AimHeld |= pad.rightTrigger.isPressed;
                inp.AimCancel |= pad.buttonEast.wasPressedThisFrame;
                inp.KnockPressed |= pad.buttonWest.wasPressedThisFrame;
            }
            // Mouse works optionally if clicked, but is never required.
            if (mouse != null)
            {
                if (mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    Cursor.visible = false;
                }
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    Vector2 d = mouse.delta.ReadValue() * mouseSensitivity;
                    look += new Vector2(d.x, -d.y);
                    inp.AimHeld |= mouse.leftButton.isPressed;
                    inp.AimCancel |= mouse.rightButton.wasPressedThisFrame;
                }
            }
            inp.Move = Vector2.ClampMagnitude(move, 1f);
            inp.CameraYawDelta = look.x;
            inp.CameraPitchDelta = look.y;
            return inp;
        }

        void TriggerEvents(float dt)
        {
            if (walker.Stepped) sounds.Footstep(walker.Position, walker.Running, walker.Sneaking);
            if (walker.Landed) sounds.Footstep(walker.Position, true, false);
            if (story.BellTolledThisFrame) { sounds.Bell(); shake = Mathf.Max(shake, 0.55f); }
            if (story.WingedScatteredThisFrame) sounds.WingScatter();
            if (story.RopeWinchCreakedThisFrame)
            {
                float dCamp = Vector3.Distance(walker.Position, ShaftMap.CampPulleyPos);
                if (dCamp < 14f) sounds.RopeCreak(1f - dCamp / 14f);
            }
            if (story.RootBeatThisFrame && Vector3.Distance(walker.Position, new Vector3(0f, ShaftMap.RootY, 0f)) < 22f)
                sounds.RootBeat(story.RootSync);
            if (story.CandleSnuffedIndex >= 0)
            {
                sounds.CandleSnuff();
                puffs.Steam(story.CandleSnuffedPos + Vector3.up * 0.1f, Vector3.up * 0.5f, 0.18f);
            }
            if (story.PlayerKnockedThisFrame) sounds.PlayerKnock();
            if (story.DoorReplyKnockedThisFrame) { sounds.DoorReplyKnock(); shake = Mathf.Max(shake, story.DoorShake); }
            if (story.BowDrawBeganThisFrame) sounds.BowCreak();
            if (story.BowLoosedThisFrame) sounds.BowLoose();
            if (story.ArrowHitStoneThisFrame) sounds.ArrowClang();
            if (story.CrawlerChitteredThisFrame) sounds.CrawlerChitter();
            shake = Mathf.MoveTowards(shake, 0f, dt * 1.1f);
        }

        void SyncVisuals(float dt)
        {
            // Great Bell pendulum swing.
            shaft.GreatBell.Euler = new Vector3(0f, 0f, story.BellAngle);

            // Falling water drops, weather rain from above (evaporating before the bottom), and 120 city lights.
            ShaftLife.PoseFallingDrops(shaft.FallingDrops, story.Time);
            ShaftLife.PoseRain(shaft.Rain, story.Time);
            for (int i = 0; i < shaft.Rain.Length; i++)
            {
                Part rp = shaft.Rain[i];
                float fade = Mathf.Clamp01(Mathf.InverseLerp(ShaftLife.RainVanishY + 2f, -42f, rp.Position.y));
                shaftView[rp].localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1f, fade), 1f);
            }
            ShaftLife.PoseCityLights(shaft.CityLights, story.StreetClock);
            ShaftLife.PoseWingedFlock(shaft.WingedFlock, story.WingedPositions, story.WingedEulers, story.WingedFlaps);
            ShaftLife.PoseMooringRope(shaft.MooringRope, story.MooringRopePaidOut, story.MooringRollerDeg);

            // Wax Chapel 240 still flames (never flicker; individual extinguished candles disappear permanently).
            for (int i = 0; i < shaft.ChapelFlames.Length && i < story.CandleLit.Length; i++)
                shaft.ChapelFlames[i].Hidden = !story.CandleLit[i];
            chapelFill.intensity = 42f * (story.LitCandleCount / (float)Mathf.Max(1, story.CandleLit.Length));

            // Root Bridge living violet pulse veins.
            float pulse = story.RootPulseGlow;
            rootPulseLight.intensity = 10f + pulse * 46f;
            if (rootVeinRenderer != null)
            {
                veinBlock.SetColor(EmissiveId, new Color(0.55f, 0.25f, 1.0f) * (1.2f + pulse * 4.5f));
                rootVeinRenderer.SetPropertyBlock(veinBlock);
            }

            // Subtle organ pipe breath expansion down the wall.
            for (int i = 0; i < shaft.PipeRanks.Length; i++)
            {
                float b = story.PipeBreath[i];
                shaft.PipeRanks[i].Position = Vector3.up * (b * 0.08f);
            }

            shaftView.Sync();

            // Hunter rig.
            hunter.Apply(walker.Pose);
            hunterView.Root.SetPositionAndRotation(walker.Position, Quaternion.Euler(0f, walker.Yaw, 0f));
            hunterView.Sync();

            // Lone wall-climbing Crawler & its narrow roving light.
            crawler.Apply(story.CrawlerPose);
            Quaternion crawlRot = Quaternion.LookRotation(story.CrawlerForward.sqrMagnitude > 0.01f ? story.CrawlerForward : Vector3.up, story.CrawlerUp);
            crawlerView.Root.SetPositionAndRotation(story.CrawlerPosition, crawlRot);
            crawlerView.Sync();
            crawlerSpot.enabled = !story.CrawlerBroken;
            if (crawlerSpot.enabled)
            {
                crawlerSpot.transform.SetPositionAndRotation(story.CrawlerPosition + story.CrawlerUp * 0.55f, Quaternion.LookRotation(story.CrawlerLightDir));
                crawlerSpot.color = story.CrawlerProvoked ? new Color(1.0f, 0.16f, 0.08f) : new Color(1.0f, 0.56f, 0.16f);
                crawlerSpot.intensity = story.CrawlerProvoked ? 240f : 165f;
            }

            // Loose arrows.
            while (arrowRoots.Count < story.Arrows.Count)
                arrowRoots.Add(new RigView(arrowModel, shaftView.Root).Root);
            for (int i = 0; i < arrowRoots.Count; i++)
            {
                bool active = i < story.Arrows.Count;
                arrowRoots[i].gameObject.SetActive(active);
                if (!active) continue;
                ShaftArrow a = story.Arrows[i];
                arrowRoots[i].SetPositionAndRotation(a.Tip - a.Direction * ArrowModel.Length, Quaternion.LookRotation(a.Direction));
            }

            // Smooth camera framing with subtle impact shake and depth-adaptive exposure.
            Quaternion camRot = Quaternion.Euler(walker.RenderedCameraPitch, walker.RenderedCameraYaw, 0f);
            float t = Time.time * 24f;
            Vector3 jolt = new Vector3(Mathf.PerlinNoise(t, 2f) - 0.5f, Mathf.PerlinNoise(2f, t) - 0.5f, 0f) * (shake * 0.35f);
            view.transform.SetPositionAndRotation(walker.CameraPosition + camRot * jolt, camRot * Quaternion.Euler(jolt.y * 4f, jolt.x * 4f, 0f));
            float depth = Mathf.Clamp01(-walker.Position.y / 42f);
            exposure.fixedExposure.value = Mathf.Lerp(0.55f, -0.35f, depth);

            puffs.Tick(dt, camRot, new Color(0.56f, 0.52f, 0.68f));
        }

        void OnDisable()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnGUI()
        {
            float unit = Screen.height / 1080f;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };

            // Fall-into-haze fade to black (no text — pure atmosphere).
            if (walker != null && walker.FadeAlpha > 0.005f)
            {
                GUI.color = new Color(0.02f, 0.01f, 0.04f, walker.FadeAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            if (paused)
            {
                GUI.color = new Color(0f, 0f, 0f, 0.58f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                DrawLine("Paused", 420f, 48, 0.95f, unit);
                DrawLine("Esc   carry on", 520f, 26, 0.85f, unit);
                DrawLine("P   tour", 568f, 26, 0.85f, unit);
                DrawLine("R   restart", 616f, 26, 0.85f, unit);
                return;
            }

            // During the slow P tour: zero text after the first few seconds.
            if (walker != null && walker.Touring)
            {
                if (tourHintTimer > 0f) DrawLine("Move to take over", 970f, 22, Mathf.Clamp01(tourHintTimer) * 0.68f, unit);
                return;
            }

            // Minimal bow crosshair only while drawing.
            if (story != null && story.BowAiming)
            {
                float gap = Mathf.Lerp(32f, 8f, story.BowDraw) * unit;
                float len = 10f * unit, thick = 2.5f * unit;
                float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;
                GUI.color = new Color(0.9f, 0.9f, 0.95f, story.BowDraw >= 0.95f ? 0.9f : 0.55f);
                GUI.DrawTexture(new Rect(cx - gap - len, cy - thick * 0.5f, len, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx + gap, cy - thick * 0.5f, len, thick), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy - gap - len, thick, len), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(cx - thick * 0.5f, cy + gap, thick, len), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }

            // Purely mechanical control legend (never explains what the place is); hidden with F1.
            if (showKeys)
                DrawLine("WASD move   Shift run   C sneak   Space jump   IJKL look   F bow   E knock   P tour   F1 hide", 1005f, 20, 0.65f, unit);
        }

        void DrawLine(string text, float y, int size, float alpha, float unit)
        {
            style.fontSize = Mathf.RoundToInt(size * unit);
            style.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.75f);
            GUI.Label(new Rect(0f, (y + 2f) * unit, Screen.width, 64f * unit), text, style);
            style.normal.textColor = new Color(0.88f, 0.88f, 0.94f, alpha);
            GUI.Label(new Rect(0f, y * unit, Screen.width, 64f * unit), text, style);
        }
    }
}
