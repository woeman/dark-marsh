using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace DarkMarsh
{
    /// <summary>Builds the Hollow when Play starts and runs it: input, camera, giants, light and sound.</summary>
    public sealed partial class Hollow : MonoBehaviour
    {
        [Tooltip("Degrees turned per pixel of mouse movement")]
        [SerializeField] float mouseSensitivity = 0.12f;
        [Tooltip("Degrees turned per second by the I, J, K and L keys")]
        [SerializeField] float keyLookSpeed = 110f;
        [Tooltip("Metres from the hunter to the camera")]
        [SerializeField] float cameraDistance = 5.2f;

        Story story;
        HunterMotion motion;
        HunterModel hunter;
        MachineModel machine;
        MachineBody machineBody;
        Archery archery;
        ArrowViews arrowViews;
        KingModel king;
        AutomatonModel[] smallModels;
        AutomatonBody[] smallBodies;
        RigView[] smallViews;
        Light[] smallLamps;
        GazeViews gazeViews;
        EscapeViews escapeViews;
        SpriteViews spriteViews;
        readonly List<MachineRig.SteamBreath> tellBreaths = new List<MachineRig.SteamBreath>();
        MournerModel mourner;
        MournerBody mournerBody;
        RigView mournerView;
        Light mournerLamp;
        Haunting haunting;
        Ripples ripples;
        WaterVoice waterVoice;
        CrocodileView crocodile;
        RigView hunterView, machineView, kingView;
        Atmosphere atmosphere;
        Puffs puffs;
        Sounds sounds;
        Camera view;
        Light furnaceLamp, throatLamp, lantern, kingLamp;
        readonly List<Light> worldLamps = new List<Light>();
        readonly List<(Vector3 center, MeshRenderer cast, MeshRenderer noCast)> treeChunks = new List<(Vector3, MeshRenderer, MeshRenderer)>();
        readonly List<(Vector3 center, MeshRenderer renderer)> reedChunks = new List<(Vector3, MeshRenderer)>();
        Vector2 keyLook;
        float yaw, pitch = 8f, shake, lookIdle, blackout, steamTimer, bubbleTimer, restartHeld, hurtFlash, noteTimer = 9f, zoom, aim, hitTimer, statueReverence;
        string note;
        Beat announced;
        bool showHelp = true, mouseReady, sneaking, hunted, toldLights, toldSprites, toldMourner, toldSwim, toldJournal;
        GUIStyle style;
        Texture2D edges;

        /// <summary>Live state read by editor capture tools.</summary>
        public Story ActiveStory => story;
        public Camera ActiveCamera => view;
        public HunterMotion ActiveMotion => motion;
        public bool IsWatching => watching;
        public void EnterWatchMode() { if (!watching) SetWatching(true); }

        void Awake()
        {
            var world = new GameObject("The Hollow").transform;
            BuildMarsh(world);
            hunterView = new RigView(hunter = new HunterModel(), world);
            machineView = new RigView(machine = new MachineModel(), world);
            machineView.Root.localScale = Vector3.one * MachineModel.Size;
            machineBody = new MachineBody(machine);
            arrowViews = new ArrowViews(world);
            gazeViews = new GazeViews(world);
            escapeViews = new EscapeViews(world);
            BuildSmallMachines(world);
            mournerView = new RigView(mourner = new MournerModel(), world);
            mournerLamp = AddLamp(mournerView[mourner.Body], mourner.CageMiddle + new Vector3(0f, 0f, mourner.CageRadius * 1.3f), 0f, 8f, new Color(1f, 0.45f, 0.15f));
            kingView = new RigView(king = new KingModel(), world);
            lantern = AddLamp(hunterView[hunter.LanternPart], new Vector3(-0.05f, -0.12f, 0.05f), LanternCandela, 15f, new Color(1f, 0.68f, 0.36f));
            furnaceLamp = AddLamp(machineView[machine.Chest], MachineModel.CageMiddle + new Vector3(0f, 0.06f, 1.18f), FurnaceCandela, 20f, new Color(1f, 0.42f, 0.14f));
            throatLamp = AddLamp(machineView[machine.Head], new Vector3(0f, 0.36f, 0.88f), 0f, 9f, new Color(1f, 0.45f, 0.16f));
            kingLamp = AddLamp(kingView[king.Head], KingModel.EyeOffset + new Vector3(0f, 0f, 4f), 500f, 40f, new Color(1f, 0.55f, 0.16f));

            view = Camera.main;
            if (view == null) view = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            if (!view.TryGetComponent(out AudioListener _)) view.gameObject.AddComponent<AudioListener>();
            if (!view.TryGetComponent(out HDAdditionalCameraData data)) data = view.gameObject.AddComponent<HDAdditionalCameraData>();
            data.antialiasing = HDAdditionalCameraData.AntialiasingMode.TemporalAntialiasing;
            data.clearColorMode = HDAdditionalCameraData.ClearColorMode.Sky;
            view.fieldOfView = 58f;
            view.nearClipPlane = 0.1f;
            view.farClipPlane = 700f;

            atmosphere = new Atmosphere(world);
            edges = Materials.Edges();
            puffs = new Puffs(220, world);
            sounds = new Sounds(view.transform);
            haunting = new Haunting(world, view.transform);
            ripples = new Ripples(72, world);
            waterVoice = new WaterVoice(view.transform, ripples, puffs);
            crocodile = new CrocodileView(world, ripples, puffs);
            spriteViews = new SpriteViews(world, view.transform, puffs, ripples);
            spriteViews.RegisterMachine(machine, machineView.Root, MachineModel.CageMiddle, MachineModel.Size);
            spriteViews.RegisterMachine(mourner, mournerView.Root, mourner.CageMiddle, 1f);
            for (int i = 0; i < smallModels.Length; i++)
                spriteViews.RegisterMachine(smallModels[i], smallViews[i].Root, smallModels[i].CageMiddle, 1f);
            Restart();
        }

        void Restart()
        {
            story = new Story();
            motion = new HunterMotion();
            machineBody.Story = story;
            var targets = new HitBody[smallModels.Length + 2];
            targets[0] = machineBody;
            for (int i = 0; i < smallModels.Length; i++) targets[i + 1] = smallBodies[i] = new AutomatonBody(smallModels[i], story.Automatons[i]);
            targets[smallModels.Length + 1] = mournerBody = new MournerBody(mourner, story.Mourner);
            archery = new Archery(targets);
            archery.Include(crocodile.Follow(story.Crocodile));
            gazeViews.Clear();
            escapeViews.Clear();
            spriteViews.Clear();
            machine.ResetCage();
            mourner.ResetCage();
            foreach (AutomatonModel m in smallModels) m.ResetCage();
            sneaking = hunted = toldLights = toldSprites = toldMourner = toldSwim = toldJournal = false;
            announced = Beat.SettingOut;
            aim = hitTimer = hurtFlash = statueReverence = 0f;
            motion.PlaceAt(MarshMap.Start);
            yaw = -36f;
            pitch = 8f;
            noteTimer = 9f;
            showHelp = true;
            LockCursor(true);
            if (watching) NewPilot();
            Step(0f);
        }

        static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        const float FurnaceCandela = 44f, LanternCandela = 7f;

        public static Light AddLamp(Transform parent, Vector3 offset, float candela, float range, Color colour)
        {
            var lamp = new GameObject("Lamp");
            lamp.SetActive(false);
            lamp.transform.SetParent(parent, false);
            lamp.transform.localPosition = offset;
            var light = lamp.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = colour;
            light.range = range;
            lamp.AddComponent<HDAdditionalLightData>();
            light.lightUnit = LightUnit.Candela;
            light.intensity = candela;
            lamp.SetActive(true);
            return light;
        }

        void BuildSmallMachines(Transform world)
        {
            Automaton[] all = new Story().Automatons;
            smallModels = new AutomatonModel[all.Length];
            smallBodies = new AutomatonBody[all.Length];
            smallViews = new RigView[all.Length];
            smallLamps = new Light[all.Length];
            RigView crawlerShared = null, wardenShared = null;
            for (int i = 0; i < all.Length; i++)
            {
                AutomatonModel model = smallModels[i] = new AutomatonModel(all[i].Kind);
                RigView source = all[i].Kind == AutomatonKind.Crawler ? crawlerShared : wardenShared;
                smallViews[i] = new RigView(model, world, source);
                if (all[i].Kind == AutomatonKind.Crawler && crawlerShared == null) crawlerShared = smallViews[i];
                if (all[i].Kind == AutomatonKind.Warden && wardenShared == null) wardenShared = smallViews[i];
                smallLamps[i] = AddLamp(smallViews[i][model.Body], model.CageMiddle + new Vector3(0f, 0f, model.CageRadius * 0.9f), 0f, model.CageRadius * 26f, new Color(1f, 0.45f, 0.15f));
            }
        }

        /// <summary>Poses the machines and their hit blocks from the story.</summary>
        void PoseMachines(float dt)
        {
            machine.Apply(story.Machine);
            machine.TickCooling(dt, story.MachineBroken);
            if (Story.SoulsOn && !story.MachineBroken && story.Machine.Rise > 0.3f)
            {
                machine.Show(story.GiantTells, dt);
                DrainTellBreaths(machine, machineView, MachineModel.Size);
            }
            machineBody.Place(story.MachineRoot, story.MachineYaw, story.Machine.Rise > 0f);
            for (int i = 0; i < smallModels.Length; i++)
            {
                Automaton small = story.Automatons[i];
                AutomatonModel model = smallModels[i];
                model.Apply(small.Pose);
                model.TickCooling(dt, small.Broken);
                if (Story.SoulsOn && !small.Broken)
                {
                    SoulTells tells = small.Raised ? SoulTells.Of(SoulKind.Blank) : story.TellsOf(i);
                    model.Show(tells, dt);
                    DrainTellBreaths(model, smallViews[i], 1f);
                }
                smallBodies[i].Shooter = motion.Position;
                smallBodies[i].Place(small.Root, small.Yaw, true);
                smallViews[i].Root.SetPositionAndRotation(small.Root, Quaternion.Euler(0f, small.Yaw, 0f));
                smallViews[i].Sync();
                if (model.DrainCoolingTick()) sounds.CoolingTick(Vector3.Distance(small.Root, motion.Position), model.StoneWarmth);
                // Folded up, only a glint of its candles shows on the water. Broken machines keep warm stone glowing and cooling.
                if (small.Broken)
                {
                    float w = model.StoneWarmth;
                    smallLamps[i].color = Color.Lerp(new Color(0.75f, 0.14f, 0.03f), new Color(1f, 0.36f, 0.08f), w);
                    smallLamps[i].intensity = w * w * (small.Kind == AutomatonKind.Crawler ? 3.2f : 6.2f);
                }
                else
                {
                    smallLamps[i].color = small.Raised ? new Color(0.65f, 0.48f, 1f) : new Color(1f, 0.45f, 0.15f);
                    float flicker = small.Raised ? 1f : Mathf.Lerp(0.7f, 1.2f, Mathf.PerlinNoise(Time.time * 8f, i * 5f));
                    smallLamps[i].intensity = Mathf.Lerp(1f, 0.12f, small.Pose.Folded) * (small.Kind == AutomatonKind.Crawler ? 5f : 11f) * flicker * (1f + small.Pose.Anger);
                }
                gazeViews.Show(small.Gaze, smallBodies[i].FrameOf(model.Head).Point(small.Kind == AutomatonKind.Crawler ? new Vector3(0f, 0.15f, 0.28f) : new Vector3(0f, 0.34f, 0.36f)), dt, Time.time);
            }
            Mourner statue = story.Mourner;
            float nearRising = Story.SoulsOn ? spriteViews.RisingNear(statue.Root) : escapeViews.RisingNear(statue.Root);
            statueReverence = Mathf.MoveTowards(statueReverence, nearRising, dt * 0.9f);
            MournerModel.Pose statuePose = statue.Pose;
            statuePose.Reverence = statueReverence;
            mourner.Apply(statuePose);
            mourner.TickCooling(dt, statue.Broken);
            if (Story.SoulsOn && !statue.Broken)
            {
                SoulTells statueTells = statue.Raised ? SoulTells.Of(SoulKind.Blank) : story.StatueTells;
                mourner.Show(statueTells, dt);
                DrainTellBreaths(mourner, mournerView, 1f);
            }
            mournerBody.Shooter = motion.Position;
            mournerBody.Place(statue.Root, statue.Yaw, true);
            mournerView.Root.SetPositionAndRotation(statue.Root, Quaternion.Euler(0f, statue.Yaw, 0f));
            mournerView.Sync();
            if (mourner.DrainCoolingTick()) sounds.CoolingTick(Vector3.Distance(statue.Root, motion.Position), mourner.StoneWarmth);
            // Its fire is low until it starts to breathe; once broken, its stone stays warm and cools.
            if (statue.Broken)
            {
                float w = mourner.StoneWarmth;
                mournerLamp.color = Color.Lerp(new Color(0.75f, 0.14f, 0.03f), new Color(1f, 0.36f, 0.08f), w);
                mournerLamp.intensity = w * w * 5.2f;
            }
            else
            {
                mournerLamp.color = statue.Raised ? new Color(0.65f, 0.48f, 1f) : new Color(1f, 0.45f, 0.15f);
                float flicker = statue.Raised ? 1f : Mathf.Lerp(0.6f, 1.2f, Mathf.PerlinNoise(Time.time * 9f, 77f));
                mournerLamp.intensity = Mathf.Lerp(1.2f, 9f, Mathf.Max(statue.Pose.Reach * 0.4f, statue.Breath)) * flicker;
            }
            gazeViews.Show(story.MachineGaze, machineBody.FrameOf(machine.Head).Point(new Vector3(0f, 0.96f, 0.76f) * MachineModel.Size), dt, Time.time);
        }

        void DrainTellBreaths(MachineRig rig, RigView rigView, float scale)
        {
            tellBreaths.Clear();
            rig.DrainBreaths(tellBreaths);
            for (int i = 0; i < tellBreaths.Count; i++)
            {
                Transform host = rigView[tellBreaths[i].Host];
                puffs.Steam(host.TransformPoint(tellBreaths[i].LocalPoint), host.TransformDirection(tellBreaths[i].LocalDirection), tellBreaths[i].Size * scale);
            }
        }

        void BuildMarsh(Transform world)
        {
            RigView.Renderer("Marsh floor", RigView.ToMesh(MarshMap.Ground()), Slot.Mud, world);

            // Precompute tree templates and their smooth-group normals, then merge trees into spatial chunks for culling.
            var treeTemplates = new List<(Slot slot, Shape shape, Vector3[] normals)>[Props.TreeKinds];
            for (int kind = 0; kind < treeTemplates.Length; kind++)
            {
                treeTemplates[kind] = new List<(Slot, Shape, Vector3[])>();
                foreach (KeyValuePair<Slot, Shape> piece in Props.Tree(kind).Parts[0].Shapes)
                    if (piece.Value.Triangles.Count > 0) treeTemplates[kind].Add((piece.Key, piece.Value, piece.Value.Normals()));
            }
            var forest = new GameObject("Drowned trees").transform;
            forest.SetParent(world, false);
            var chunks = new Dictionary<(int, int), (SortedDictionary<Slot, RigView.Bucket> cast, SortedDictionary<Slot, RigView.Bucket> noCast)>();
            foreach (MarshMap.Spot spot in MarshMap.Trees())
            {
                var key = (Mathf.FloorToInt(spot.Position.x / 45f), Mathf.FloorToInt(spot.Position.z / 45f));
                if (!chunks.TryGetValue(key, out var group))
                    chunks[key] = group = (new SortedDictionary<Slot, RigView.Bucket>(), new SortedDictionary<Slot, RigView.Bucket>());
                Frame at = Frame.At(spot.Position, new Vector3(0f, spot.Turn, 0f));
                foreach ((Slot slot, Shape shape, Vector3[] norms) in treeTemplates[spot.Kind % treeTemplates.Length])
                {
                    SortedDictionary<Slot, RigView.Bucket> map = RigView.NoShadow(slot) ? group.noCast : group.cast;
                    if (!map.TryGetValue(slot, out RigView.Bucket bucket)) map[slot] = bucket = new RigView.Bucket();
                    RigView.AppendShape(shape, bucket, at, spot.Size, norms);
                }
            }
            foreach (var kv in chunks)
            {
                MeshRenderer cast = RigView.AttachGroup(forest, $"Trees {kv.Key.Item1},{kv.Key.Item2}", kv.Value.cast, true);
                MeshRenderer noCast = RigView.AttachGroup(forest, $"Moss {kv.Key.Item1},{kv.Key.Item2}", kv.Value.noCast, false);
                var center = new Vector3((kv.Key.Item1 + 0.5f) * 45f, 4f, (kv.Key.Item2 + 0.5f) * 45f);
                treeChunks.Add((center, cast, noCast));
            }

            // Reeds are merged per tile (both live and dead submeshes together) so out-of-fog tiles cost nothing.
            var patches = new Dictionary<(int, int), SortedDictionary<Slot, Shape>>();
            var rng = new Rng(5);
            foreach (MarshMap.Spot spot in MarshMap.Reeds())
            {
                var key = (Mathf.FloorToInt(spot.Position.x / 30f), Mathf.FloorToInt(spot.Position.z / 30f));
                if (!patches.TryGetValue(key, out SortedDictionary<Slot, Shape> tile)) patches[key] = tile = new SortedDictionary<Slot, Shape>();
                Slot slot = spot.Kind == 1 ? Slot.DeadReed : Slot.Reed;
                if (!tile.TryGetValue(slot, out Shape patch)) tile[slot] = patch = new Shape();
                Props.ReedClump(patch, spot, rng);
            }
            var reeds = new GameObject("Reeds").transform;
            reeds.SetParent(world, false);
            foreach (var kv in patches)
            {
                var pieces = new List<(Slot, Shape)>(kv.Value.Count);
                foreach (KeyValuePair<Slot, Shape> s in kv.Value) pieces.Add((s.Key, s.Value));
                Mesh mesh = RigView.ToMultiMesh(pieces, out Slot[] slots);
                var go = new GameObject($"Reeds {kv.Key.Item1},{kv.Key.Item2}");
                go.transform.SetParent(reeds, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                var mats = new Material[slots.Length];
                for (int i = 0; i < slots.Length; i++) mats[i] = Materials.Get(slots[i]);
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                reedChunks.Add((new Vector3((kv.Key.Item1 + 0.5f) * 30f, 0.5f, (kv.Key.Item2 + 0.5f) * 30f), mr));
            }

            RigView.StaticMerged(Props.Camp(), world, MarshMap.Camp, 0f);
            RigView.StaticMerged(Props.Boat(false), world, MarshMap.Start + new Vector3(3.6f, -0.35f, -5.5f), 24f);
            RigView.StaticMerged(Props.Boat(true), world, MarshMap.Camp + new Vector3(-11f, 0.02f, 5f), 105f, 28f);
            Vector3 tracks = MarshMap.TracksEnd * 0.9f;
            tracks.y = MarshMap.Height(tracks.x, tracks.z);
            RigView.StaticMerged(Props.Tracks(), world, tracks, 40f);
            RigView.StaticMerged(Props.DragMarks(), world, Vector3.zero, 0f, 0f, false);

            var poleCast = new SortedDictionary<Slot, RigView.Bucket>();
            var poleGlow = new SortedDictionary<Slot, RigView.Bucket>();
            for (int i = 0; i < MarshMap.Lamps.Length; i++)
            {
                Vector3 foot = MarshMap.Lamps[i];
                foot.y = MarshMap.Height(foot.x, foot.z);
                RigView.AppendRig(Props.LampPole(i), Frame.At(foot, new Vector3(0f, i * 137f, 0f)), 1f, poleCast, poleGlow);
                // The two at the way out burn brighter, to be seen from the camp.
                bool exit = i >= MarshMap.Lamps.Length - 2;
                worldLamps.Add(AddLamp(world, foot + Quaternion.Euler(0f, i * 137f, 0f) * Props.LampSpot, exit ? 20f : 7f, exit ? 20f : 11f, new Color(1f, 0.66f, 0.34f)));
            }
            RigView.AttachGroup(world, "Lantern poles", poleCast, true);
            RigView.AttachGroup(world, "Lantern glow", poleGlow, false);
            worldLamps.Add(AddLamp(world, MarshMap.Camp + Props.LanternSpot + new Vector3(0f, -0.35f, 0f), 22f, 24f, new Color(1f, 0.66f, 0.34f)));
        }

        void Update()
        {
            if (Menu()) return;
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.f1Key.wasPressedThisFrame) showHelp = !showHelp;
                if (keys.cKey.wasPressedThisFrame) GoLow();
                // For testing. Out of reach of the camera hand, and not in the help line.
                if (keys.f9Key.wasPressedThisFrame) story.Skip();
                // A held key, so a slip of the finger cannot throw the game away.
                restartHeld = keys.rKey.isPressed ? restartHeld + Time.deltaTime : 0f;
                if (restartHeld >= 1f) { restartHeld = float.NegativeInfinity; Restart(); return; }
            }
            if (Gamepad.current != null && Gamepad.current.rightStickButton.wasPressedThisFrame) GoLow();
            Mouse mouse = Mouse.current;
            // The click that takes the mouse back is not also a shot.
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { LockCursor(true); mouseReady = false; }
            if (mouse != null && !mouse.leftButton.isPressed) mouseReady = true;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Step(dt);
            if (watching) TickWatching(dt);
        }

        /// <summary>One button for getting out of sight: sneak on foot, dive in deep water.</summary>
        void GoLow()
        {
            if (!motion.Swimming && !motion.Diving) { sneaking = !sneaking; return; }
            if (blackout > 0f || motion.ToggleDive()) return;
            Note(motion.Winded ? "Catch your breath first" : "Too shallow to dive", 1.6f);
        }

        void Step(float dt)
        {
            ReadInput(dt, out Vector3 wish, out bool run);
            // Running stands the hunter up again.
            if (run && wish.sqrMagnitude > 0.1f) sneaking = false;
            motion.Held = blackout > 0f ? null : story.Crocodile.Grip;
            motion.Tick(dt, Time.time, blackout > 0f ? Vector3.zero : wish, run, story.Ring, archery.Aiming, Mathf.Atan2(archery.Launch.x, archery.Launch.z) * Mathf.Rad2Deg, sneaking);
            motion.Position = story.KeepOut(motion.Position);
            Presence presence = motion.Presence;
            // Nothing goes after a hunter who is already down.
            if (blackout > 0f) { presence.Hidden = true; presence.Stir = 0f; }
            // What is in the picture. The weeping statue only moves outside it.
            presence.View = view.transform.position;
            presence.ViewYaw = yaw;
            presence.ViewHalf = Mathf.Atan(Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect) * Mathf.Rad2Deg;
            ReadBow(out bool hold, out bool cancel);
            story.BowDown = !archery.Aiming && (!hold || cancel);
            story.Tick(dt, presence);
            PoseMachines(dt);
            crocodile.Tick(dt, motion.Position);
            archery.Tick(dt, motion.Position, hold, cancel, blackout <= 0f && motion.Pose.Swim < 0.3f && motion.Pose.Stagger < 0.5f, view.transform.position, view.transform.forward, story);
            story.BowDown = !archery.Aiming;
            motion.Pose.Draw = archery.Draw;
            motion.Pose.AimPitch = Mathf.Asin(Mathf.Clamp(archery.Launch.y, -1f, 1f)) * Mathf.Rad2Deg;
            motion.Pose.HasArrow = archery.ArrowReady;
            motion.Pose.Spent = HunterModel.QuiverSize - archery.Quiver;
            Vector2 wantLean = Story.SoulsOn ? spriteViews.LanternLeanFor(motion.Position, motion.Yaw) : escapeViews.LanternLeanFor(motion.Position, motion.Yaw);
            motion.Pose.LanternLean = Vector2.Lerp(motion.Pose.LanternLean, wantLean, 1f - Mathf.Exp(-dt * 6f));
            if (story.Beat != announced) { announced = story.Beat; OnBeat(); }
            if (story.Finished && !toldJournal)
            {
                toldJournal = true;
                string line = SpriteJournal.Session.AfterRun();
                if (line != null) Note(line, 9f);
            }
            React(dt);
            ReactToWater(dt);
            arrowViews.Tick(archery.Arrows);

            hunter.Apply(motion.Pose);
            hunterView.Root.SetPositionAndRotation(motion.Position, Quaternion.Euler(0f, motion.Yaw, 0f));
            hunterView.Sync();
            machineView.Root.SetPositionAndRotation(story.MachineRoot, Quaternion.Euler(0f, story.MachineYaw, 0f));
            machineView.Sync();
            if (machine.DrainCoolingTick()) sounds.CoolingTick(Vector3.Distance(story.MachineRoot, motion.Position), machine.StoneWarmth);
            // The fire flickers, flares when it screams and cools in the broken cage stone.
            float flicker = Mathf.Lerp(0.72f, 1.15f, Mathf.PerlinNoise(Time.time * 7f, 0.3f)) * (1f - story.Machine.Choked * 0.5f) * (1f - story.Machine.Broken * 0.9f);
            if (story.MachineBroken)
            {
                float w = machine.StoneWarmth;
                furnaceLamp.color = Color.Lerp(new Color(0.75f, 0.14f, 0.03f), new Color(1f, 0.36f, 0.08f), w);
                furnaceLamp.intensity = w * w * FurnaceCandela * 0.42f;
            }
            else
            {
                furnaceLamp.color = new Color(1f, 0.42f, 0.14f);
                furnaceLamp.intensity = FurnaceCandela * flicker * (story.Machine.CageCracked ? 1.7f : 1f) * (story.Machine.Empty ? 0f : 1f) * (1f + story.Machine.Scream);
            }
            throatLamp.intensity = 9f * flicker * (story.Machine.ThroatOut ? 0f : 1f) * (1f + story.Machine.Scream * 4f);
            king.Apply(story.King);
            kingView.Root.SetPositionAndRotation(new Vector3(story.KingPosition.x, -1f, story.KingPosition.z), Quaternion.Euler(0f, story.KingYaw, 0f));
            kingView.Sync();
            gazeViews.Show(story.KingGaze, kingView[king.Head].TransformPoint(KingModel.EyeOffset + new Vector3(0f, 0f, 3f)), dt, Time.time);
            if (Story.SoulsOn) spriteViews.Tick(story.Freed, dt, motion.Position);
            else escapeViews.Tick(dt, puffs);

            MoveCamera(dt);
            atmosphere.Tick(story.Dawn, story.Ring, story.Dread, view.transform.position);
            DimLights();
            CullScene(view.transform.position);
            float quiet = Story.SoulsOn ? spriteViews.QuietFactor : 0f;
            haunting.Tick(dt, story, motion.Position, story.Ring.Inside(motion.Position), quiet);
            puffs.Tick(dt, view.transform.rotation, atmosphere.Now.Steam);
            float digging = Mathf.Max(story.Machine.Rise > 0f && story.Machine.Rise < 1f ? 0.7f : 0f, story.King.Rise > 0f && story.King.Rise < 1f ? 1f : 0f);
            shake = Mathf.Max(shake, digging * 0.35f);
            sounds.Tick(dt, story.Ring.Inside(motion.Position), digging, story.Dawn, motion.Pose.Dive, story.Dread, quiet);
        }

        /// <summary>The lantern shrinks as dread rises and burns brighter under the dark water. Every fire goes out for a moment when the statue moves in plain sight.</summary>
        void DimLights()
        {
            bool dark = story.LightsOut > 0f;
            lantern.intensity = dark ? 0f : LanternCandela * Mathf.Lerp(1f, 4f, motion.Pose.Dive) * Mathf.Lerp(1f, 0.45f + 0.5f * Mathf.PerlinNoise(Time.time * 11f, 3f), story.Dread);
            if (!dark) return;
            furnaceLamp.intensity = throatLamp.intensity = mournerLamp.intensity = 0f;
            foreach (Light lamp in smallLamps) lamp.intensity = 0f;
        }

        /// <summary>Skips rendering, shadows and point lights that are buried deep in the marsh fog.</summary>
        void CullScene(Vector3 camPos)
        {
            float fog = Mathf.Clamp(atmosphere.Now.FogDistance, 22f, 150f);
            float actorHide = fog * 1.65f + 18f, shadowCut = Mathf.Min(58f, fog * 1.25f + 8f);
            for (int i = 0; i < smallViews.Length; i++)
            {
                float d = Vector3.Distance(camPos, story.Automatons[i].Root);
                smallViews[i].SetDistance(d, actorHide, shadowCut);
                smallLamps[i].enabled = smallLamps[i].intensity > 0.001f && d < smallLamps[i].range + fog * 1.2f;
            }
            float mDist = Vector3.Distance(camPos, story.Mourner.Root);
            mournerView.SetDistance(mDist, actorHide, shadowCut);
            mournerLamp.enabled = mournerLamp.intensity > 0.001f && mDist < mournerLamp.range + fog * 1.2f;
            if (story.Machine.Rise > 0f)
            {
                float gDist = Vector3.Distance(camPos, story.MachineRoot);
                machineView.SetDistance(gDist, actorHide + 40f, shadowCut + 24f);
                furnaceLamp.enabled = furnaceLamp.intensity > 0.001f && gDist < furnaceLamp.range + fog * 1.4f;
                throatLamp.enabled = throatLamp.intensity > 0.001f && gDist < throatLamp.range + fog * 1.4f;
            }
            else
            {
                machineView.SetDistance(float.PositiveInfinity, actorHide + 40f, shadowCut + 24f);
                furnaceLamp.enabled = throatLamp.enabled = false;
            }
            float cDist = Vector3.Distance(camPos, story.Crocodile.Root);
            crocodile.SetDistance(cDist, actorHide, shadowCut * 0.65f);
            float kDist = Vector3.Distance(camPos, story.KingPosition);
            kingView.SetDistance(kDist, 420f, 140f);
            kingLamp.enabled = story.King.EyeOpen > 0.01f && kDist < 240f;
            lantern.enabled = lantern.intensity > 0.001f;

            float treeHide = fog * 1.45f + 30f, treeShadow = shadowCut + 20f;
            for (int i = 0; i < treeChunks.Count; i++)
            {
                var c = treeChunks[i];
                float d = Vector3.Distance(camPos, c.center);
                bool show = d <= treeHide;
                if (c.cast != null)
                {
                    if (c.cast.enabled != show) c.cast.enabled = show;
                    if (show) c.cast.shadowCastingMode = d <= treeShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
                if (c.noCast != null && c.noCast.enabled != show) c.noCast.enabled = show;
            }
            float reedHide = fog * 1.15f + 22f;
            for (int i = 0; i < reedChunks.Count; i++)
            {
                var r = reedChunks[i];
                bool show = Vector3.Distance(camPos, r.center) <= reedHide;
                if (r.renderer.enabled != show) r.renderer.enabled = show;
            }
            for (int i = 0; i < worldLamps.Count; i++)
            {
                Light lamp = worldLamps[i];
                float d = Vector3.Distance(camPos, lamp.transform.position);
                lamp.enabled = d < lamp.range + fog * 1.15f;
            }
        }

        void ReadInput(float dt, out Vector3 wish, out bool run)
        {
            Vector2 move = Vector2.zero, look = Vector2.zero;
            run = false;
            Keyboard keys = Keyboard.current;
            if (keys != null)
            {
                move.x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
                move.y = (keys.wKey.isPressed || keys.upArrowKey.isPressed ? 1f : 0f) - (keys.sKey.isPressed || keys.downArrowKey.isPressed ? 1f : 0f);
                run = keys.leftShiftKey.isPressed;
            }
            if (Mouse.current != null && Cursor.lockState == CursorLockMode.Locked) look = Mouse.current.delta.ReadValue() * mouseSensitivity;
            Gamepad pad = Gamepad.current;
            if (keys != null)
            {
                var held = new Vector2((keys.lKey.isPressed ? 1f : 0f) - (keys.jKey.isPressed ? 1f : 0f), (keys.iKey.isPressed ? 1f : 0f) - (keys.kKey.isPressed ? 1f : 0f));
                // A short ease in and out, so tapping a key nudges the view instead of jerking it.
                keyLook = Vector2.MoveTowards(keyLook, held, dt * (archery.Aiming && held.sqrMagnitude > 0.1f ? 2.5f : 7f));
                look += new Vector2(keyLook.x, keyLook.y * 0.7f) * keyLookSpeed * dt;
            }
            if (pad != null)
            {
                move += pad.leftStick.ReadValue();
                look += pad.rightStick.ReadValue() * 150f * dt;
                run |= pad.leftStickButton.isPressed || pad.leftShoulder.isPressed;
            }
            // Slower while aiming, so small corrections are easy on keys as well as a mouse.
            look *= Mathf.Lerp(1f, 0.42f, aim) * (archery.Marked.HasValue && archery.Aiming ? 0.5f : 1f);
            lookIdle = archery.Aiming || look.sqrMagnitude > 0.01f ? 0f : lookIdle + dt;
            yaw += look.x;
            pitch = Mathf.Clamp(pitch - look.y, -38f, 60f);
            wish = Quaternion.Euler(0f, yaw, 0f) * new Vector3(move.x, 0f, move.y);
            if (watching) Steer(dt, look.sqrMagnitude > 0.01f, out wish, out run);
        }

        void ReadBow(out bool hold, out bool cancel)
        {
            if (lowerBow) { hold = cancel = true; lowerBow = false; return; }
            if (watching) { hold = pilot.Hold; cancel = pilot.Cancel; return; }
            Keyboard keys = Keyboard.current;
            Mouse mouse = Mouse.current;
            Gamepad pad = Gamepad.current;
            hold = keys != null && keys.spaceKey.isPressed || mouse != null && mouseReady && Cursor.lockState == CursorLockMode.Locked && mouse.leftButton.isPressed || pad != null && pad.rightTrigger.isPressed;
            cancel = keys != null && keys.qKey.isPressed || mouse != null && mouse.rightButton.isPressed || pad != null && pad.buttonEast.isPressed;
        }

        void Note(string text, float seconds = 2.6f)
        {
            note = text;
            hitTimer = seconds;
        }

        static string Name(WeakPoint weak) => weak == WeakPoint.Throat ? "Throat" : weak == WeakPoint.Cage ? "Cage" : "Pipes";

        void ReactToArrows()
        {
            if (archery.DrawBegan) sounds.Creak();
            if (archery.Loosed) sounds.Loose();
            foreach (Strike strike in archery.Strikes)
            {
                float far = Vector3.Distance(strike.Point, motion.Position);
                if (strike.What == Struck.Water) { waterVoice.Arrow(strike.Point, far); story.Crocodile.Hear(strike.Point); }
                else sounds.Land(strike.What, far);
                if (strike.What != Struck.WeakPoint) story.Hear(strike.Point, 16f);
                if (strike.What == Struck.WeakPoint) for (int i = 0; i < 5; i++) puffs.Steam(strike.Point, strike.Direction * -2.5f, 0.45f);
                else if (strike.What != Struck.King) puffs.Spray(strike.Point, strike.What == Struck.Water ? 1f : 0.5f, 4);
            }
            if (story.Interrupted) Note("You stopped its swing");
            if (!story.Burst.HasValue) return;
            WeakPoint weak = story.Burst.Value;
            sounds.Burst();
            shake = Mathf.Max(shake, 0.8f);
            for (int i = 0; i < 26; i++) puffs.Steam(machineBody.Centre(weak), Random.insideUnitSphere * 4f, 1f);
            Note(story.MachineBroken ? "It falls" : weak == WeakPoint.Throat ? "Throat broken. Its scream is gone" : weak == WeakPoint.Cage ? "Cage cracked. The sprite is fighting it, and its blows are slower" : "Pipes broken. It can barely walk");
        }

        void ReactToGazes()
        {
            foreach (Story.Escape escape in story.Escapes)
            {
                float distance = Vector3.Distance(escape.From, motion.Position);
                if (!Story.SoulsOn)
                {
                    escapeViews.Add(escape);
                    sounds.Burst();
                    sounds.Escape(distance);
                }
                for (int i = 0; i < 10; i++) puffs.Steam(escape.From, Random.insideUnitSphere * 3f, escape.Size);
                shake = Mathf.Max(shake, 0.5f / (1f + distance * 0.1f));
                if (!toldSprites) Note("The fire sprite trapped inside breaks free", 5f);
                toldSprites = true;
            }
            foreach (Automaton small in story.Automatons)
            {
                if (small.Landed) { sounds.Hammer(Vector3.Distance(small.ImpactPoint, motion.Position) + 14f); puffs.Spray(small.ImpactPoint, 1.4f, 5); }
                if (toldLights || Gaze.Flat(small.Position, motion.Position) > 24f) continue;
                toldLights = true;
                Note("Its light is what it sees. Stay out of it, or press C to sneak", 7f);
            }
            foreach (Vector3 at in story.Unfolds) puffs.Spray(at, 1.8f, 8);
            foreach (Vector3 at in story.Tolls) shake = Mathf.Max(shake, 0.5f / (1f + Vector3.Distance(at, motion.Position) * 0.1f));
            if (story.LightsOut > 0f) shake = Mathf.Max(shake, 0.35f);
            if (story.Mourner.Startled)
            {
                shake = Mathf.Max(shake, 0.3f);
                if (!toldMourner) Note("It only moves when you look away", 6f);
                toldMourner = true;
            }
            if (story.Hunted && !hunted) sounds.Alert();
            hunted = story.Hunted;
        }

        void ReactToWater(float dt)
        {
            waterVoice.Tick(dt, motion);
            ripples.Tick(dt, atmosphere.Now.Steam);
            shake = Mathf.Max(shake, crocodile.Shake);
            if (crocodile.News != null) Note(crocodile.News, 5f);
            var surface = new Vector3(motion.Position.x, 0.05f, motion.Position.z);
            Vector3 ahead = Quaternion.Euler(0f, motion.Yaw, 0f) * Vector3.forward;
            if (motion.Swimming && !toldSwim && motion.Pose.Swim > 0.5f)
            {
                toldSwim = true;
                if (hitTimer <= 0f) Note("Shift to sprint. C to dive out of sight", 5f);
            }
            if (motion.Stroked) { puffs.Spray(surface + ahead * 0.9f, 0.7f, 3); }
            if (motion.WentUnder) { puffs.Spray(surface, 1f, 5); }
            motion.WentUnder = false;
            if (motion.Gasped) sounds.Gasp();
            if (motion.CameUp) { puffs.Spray(surface, 0.8f, 4); }
            // The water is too dark to see into, so bubbles mark the way.
            bubbleTimer -= dt;
            if (!motion.Submerged || bubbleTimer > 0f || dt <= 0f) return;
            bubbleTimer = 0.09f;
            puffs.Bubble(surface);
            puffs.Glow(surface + Vector3.up * 0.1f);
        }

        void OnBeat()
        {
            noteTimer = 8f;
            if (story.Beat == Beat.TheMarshFloorMoves) puffs.Spray(story.MachinePosition, 5f, 24);
            if (story.Beat == Beat.TheHillOpensItsEye) sounds.Groan();
        }

        void React(float dt)
        {
            hitTimer -= dt;
            hurtFlash = Mathf.Max(0f, hurtFlash - dt);
            ReactToArrows();
            ReactToGazes();
            if (story.HammerLanded)
            {
                float distance = Vector3.Distance(story.ImpactPoint, motion.Position);
                sounds.Bell(distance);
                puffs.Spray(story.ImpactPoint, 3f, 12);
                shake = Mathf.Max(shake, 1f / (1f + distance * 0.12f));
            }
            if (story.MachineScreamed)
            {
                sounds.Scream(Vector3.Distance(story.MachinePosition, motion.Position));
                shake = 0.9f;
            }
            if (story.KingLanded)
            {
                sounds.Slam();
                puffs.Spray(story.ImpactPoint, 9f, 34);
                shake = 1.3f;
            }
            if (story.HunterHit)
            {
                // The giant's blow throws a hunter right off the camp deck.
                if (story.DeckStruck) motion.Knock(story.MachinePosition, 17f);
                else motion.Knock(story.ImpactPoint);
                sounds.Hurt();
                hurtFlash = 0.4f;
                shake = Mathf.Max(shake, 0.7f);
                sneaking = false;
                if (story.Health <= 0) blackout = 2.4f;
            }
            if (blackout > 0f && (blackout -= dt) <= 0f)
            {
                motion.PlaceAt(story.WakePoint);
                story.Recover();
                spriteViews.Clear();
                escapeViews.Clear();
                sneaking = false;
            }

            noteTimer -= dt;
            steamTimer -= dt;
            if (steamTimer > 0f || dt <= 0f) return;
            steamTimer = 0.1f;
            float rise = story.Machine.Rise;
            if (rise > 0.2f && story.Machine.Broken < 1f && Random.value > story.Machine.Choked * 0.8f)
            {
                Vector3 vent = MachineModel.Vents[Random.Range(0, MachineModel.Vents.Length)];
                Transform chest = machineView[machine.Chest];
                puffs.Steam(chest.TransformPoint(vent), chest.TransformDirection(new Vector3(vent.x * 0.4f, 1.6f, -0.7f)), story.Machine.Broken > 0f || story.Broken(WeakPoint.Pipes) ? 2.2f : 0.9f);
            }
            if (rise > 0f && rise < 1f) puffs.Spray(story.MachinePosition + Random.insideUnitSphere * 2f, 2.4f, 1);
            if (story.King.Rise > 0f && story.King.Rise < 1f)
                puffs.Spray(story.KingPosition + Quaternion.Euler(0f, Random.value * 360f, 0f) * Vector3.forward * Random.Range(12f, 22f), 6f, 2);
            if (story.King.Rise > 0.3f)
            {
                Transform body = kingView[king.Body];
                puffs.BlackBreath(body.TransformPoint(new Vector3(Random.Range(-8f, 8f), -3f, Random.Range(-14f, 12f))), Vector3.down * 2f, 6f);
            }
        }

        void MoveCamera(float dt)
        {
            // Show the hill waking, unless the player is steering the camera.
            if (story.Beat == Beat.TheHillOpensItsEye && story.BeatTime < 16f && lookIdle > 0.6f)
            {
                Vector3 to = story.KingPosition - motion.Position;
                float ease = 1f - Mathf.Exp(-dt * 1.6f);
                yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, ease);
                pitch = Mathf.Lerp(pitch, Mathf.Lerp(0f, -14f, story.King.Rise), ease);
            }
            // Pull back when something enormous is close.
            float near = Mathf.Min(story.King.Rise > 0.5f ? Vector3.Distance(story.KingPosition, motion.Position) * 0.5f : 99f, story.Machine.Rise > 0f ? Vector3.Distance(story.MachinePosition, motion.Position) : 99f);
            aim = Mathf.MoveTowards(aim, archery.Aiming ? 1f : 0f, dt * 4f);
            float close = Mathf.SmoothStep(0f, 1f, aim);
            view.fieldOfView = Mathf.Lerp(58f, 44f, close);
            zoom = Mathf.MoveTowards(zoom, near < 26f ? 2.6f : 0f, dt * 1.5f);

            Quaternion turn = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = motion.Position + Vector3.up * (Mathf.Lerp(1.55f, 1.75f, motion.Pose.Swim) - 0.35f * motion.Pose.Crouch * (1f - close) + motion.Sunk);
            Vector3 place = focus + turn * new Vector3(Mathf.Lerp(0.55f, 0.62f, close), Mathf.Lerp(0.15f, 0.22f, close), -Mathf.Lerp(cameraDistance + zoom, 2.2f, close));
            place.y = Mathf.Max(place.y, Mathf.Max(0.35f, MarshMap.Height(place.x, place.z) + 0.4f));
            shake = Mathf.MoveTowards(shake, 0f, dt * 0.9f);
            float t = Time.time * 23f;
            var jolt = new Vector3(Mathf.PerlinNoise(t, 1f) - 0.5f, Mathf.PerlinNoise(1f, t) - 0.5f, 0f) * shake;
            view.transform.SetPositionAndRotation(place + turn * jolt * 0.5f, turn * Quaternion.Euler(jolt.y * 3f, jolt.x * 3f, 0f));
        }

        void OnGUI()
        {
            float unit = Screen.height / 1080f;
            style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
            if (paused) { DrawPause(); return; }
            if (watching) { DrawWatching(); return; }
            void Text(string text, float y, int size, float alpha)
            {
                style.fontSize = Mathf.RoundToInt(size * unit);
                var area = new Rect(Screen.width * 0.15f, y * unit, Screen.width * 0.7f, 90f * unit);
                style.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.8f);
                GUI.Label(new Rect(area.x + 2f * unit, area.y + 2f * unit, area.width, area.height), text, style);
                style.normal.textColor = new Color(0.92f, 0.9f, 0.84f, alpha);
                GUI.Label(area, text, style);
            }
            if (blackout > 0f)
            {
                GUI.color = new Color(0f, 0f, 0f, Mathf.Clamp01(2.6f - Mathf.Abs(blackout - 1.2f) * 2f));
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = Color.white;
                Text(story.Beat > Beat.TheEdge ? "You wake at the camp, half drowned" : "You wake in the shallows, half drowned", 495f, 34, 1f);
                return;
            }
            void Bar(float x, float y, float width, float height, Color colour)
            {
                GUI.color = colour;
                GUI.DrawTexture(new Rect(x, y, width * unit, height * unit), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (hurtFlash > 0f)
            {
                GUI.color = new Color(0.32f, 0.01f, 0.01f, Mathf.Clamp01(hurtFlash / 0.4f) * 0.9f);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), edges);
                GUI.color = Color.white;
            }
            float midX = Screen.width * 0.5f, midY = Screen.height * 0.5f;
            if (archery.Aiming)
            {
                // Four ticks that close in as the string comes back. Amber means a weak point is under them.
                float gap = Mathf.Lerp(34f, 9f, archery.Draw) * unit, thick = 3f * unit, length = 11f * unit;
                Color tick = archery.Marked.HasValue ? new Color(1f, 0.62f, 0.15f, 0.95f) : new Color(0.92f, 0.9f, 0.84f, archery.Draw >= 1f ? 0.9f : 0.55f);
                Bar(midX - gap - length, midY - thick * 0.5f, 11f, 3f, tick);
                Bar(midX + gap, midY - thick * 0.5f, 11f, 3f, tick);
                Bar(midX - thick * 0.5f, midY - gap - length, 3f, 11f, tick);
                Bar(midX - thick * 0.5f, midY + gap, 3f, 11f, tick);
                Bar(midX - thick * 0.5f, midY - thick * 0.5f, 3f, 3f, tick);
            }
            if (hitTimer > 0f) Text(note, 610f, 26, Mathf.Clamp01(hitTimer));
            {
                // One plain answer to "can it see me?", above a bar that fills while it makes up its mind.
                bool hidden = motion.Presence.Hidden;
                string state = story.Crocodile.Hunting ? "Something is moving under the water" : story.Hunted ? "Seen. Run, or break its line of sight" : story.Watched ? "Something is looking at you" : motion.Submerged ? "Hidden under the water" : hidden ? "Hidden in the reeds" : sneaking && !motion.Swimming ? "Sneaking" : null;
                Color colour = story.Hunted ? new Color(1f, 0.22f, 0.12f, 0.95f) : new Color(1f, 0.66f, 0.24f, 0.95f);
                if (state != null) Text(state, 112f, 26, story.Hunted || story.Watched || story.Crocodile.Hunting ? 1f : 0.6f);
                if (story.Notice > 0.01f)
                {
                    Bar(midX - 130f * unit, 196f * unit, 260f, 8f, new Color(0f, 0f, 0f, 0.55f));
                    Bar(midX - 130f * unit * story.Notice, 196f * unit, 260f * story.Notice, 8f, colour);
                }
            }
            if (motion.Breath < 1f)
            {
                // Breath: pale while there is some, amber once it is nearly gone or spent.
                Color air = motion.Winded || motion.Breath < 0.25f ? new Color(1f, 0.62f, 0.15f, 0.95f) : new Color(0.72f, 0.86f, 0.88f, 0.85f);
                Bar(midX - 90f * unit, 800f * unit, 180f, 5f, new Color(0f, 0f, 0f, 0.5f));
                Bar(midX - 90f * unit, 800f * unit, 180f * motion.Breath, 5f, air);
            }
            if (story.Machine.Rise >= 1f && !story.MachineBroken)
            {
                for (int i = 0; i < 3; i++)
                {
                    float left = midX + (i - 1) * 190f * unit - 70f * unit, full = Story.WeakHealth[i];
                    for (int k = 0; k < (int)full; k++)
                    {
                        float width = 140f / full - 6f, x = left + k * 140f / full * unit;
                        Bar(x, 66f * unit, width, 7f, new Color(0f, 0f, 0f, 0.55f));
                        Bar(x, 66f * unit, width * Mathf.Clamp01(story.Weak[i] - k), 7f, new Color(1f, 0.55f, 0.16f, 0.9f));
                    }
                    style.fontSize = Mathf.RoundToInt(20f * unit);
                    style.normal.textColor = new Color(0.92f, 0.9f, 0.84f, story.Broken((WeakPoint)i) ? 0.35f : 0.85f);
                    GUI.Label(new Rect(left, 30f * unit, 140f * unit, 32f * unit), Name((WeakPoint)i), style);
                }
            }
            if (archery.Aiming || archery.Quiver < HunterModel.QuiverSize) Text(archery.Quiver == 0 ? "No arrows. Pick some up, or go to the camp" : "Arrows " + archery.Quiver, 815f, 22, 0.8f);
            Text(story.Objective, 900f, 30, Mathf.Clamp01(noteTimer) * 0.6f + 0.4f);
            if (story.Health < Story.HunterHealth) Text(story.Health == 1 ? "Badly hurt" : "Hurt", 850f, 24, 0.9f);
            if (showHelp) Text("WASD move   Shift run or sprint   C sneak or dive   Mouse or IJKL look   Hold Space or click to draw, let go to shoot   Q cancel   Hold R to restart   Esc pause   P watch   F1 hide this", 990f, 22, 0.75f);
        }
    }
}
