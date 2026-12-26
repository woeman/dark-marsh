using System;
using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    public enum Beat { SettingOut, TheEdge, TheMarshFloorMoves, TheHillOpensItsEye, TwoGiants, TheWayOut }

    /// <summary>
    /// The opening of the Hollow as plain logic: which beat it is, where the giants are and what they do to the hunter.
    /// It never touches the scene, so tools can run it without Unity.
    /// </summary>
    public sealed class Story
    {
        public const float MachineSpeed = 2.5f, KingSpeed = 3.2f, HammerReach = 4.7f, HammerAngle = 15f, ScreamTime = 2.6f;
        /// <summary>How near the camp the giant comes, and how far its blow is felt by someone standing on the deck.</summary>
        public const float CampReach = 7f, DeckShake = 7.5f;
        public const int HunterHealth = 3, MachineHealth = 3;

        /// <summary>Off means a broken cage only lets its sprite fly away, as before.</summary>
        public static bool SoulsOn = true;

        /// <summary>The bow is lowered. Mercy reads this with a still hunter during a burst.</summary>
        public bool BowDown;
        /// <summary>The hunter has not moved this frame.</summary>
        public bool HunterStill { get; private set; }
        Vector3 lastStill;

        public Beat Beat { get; private set; }
        public float BeatTime { get; private set; }
        /// <summary>Drives the light. It follows progress, never a clock.</summary>
        public float Dawn { get; private set; }
        public FogRing Ring = FogRing.Rest;
        public bool TouchedFog { get; private set; }
        public bool Finished { get; private set; }
        public int Health { get; private set; } = HunterHealth;

        public Vector3 MachinePosition = MarshMap.MachineRise, KingPosition = MarshMap.KingRest;
        public float MachineYaw = 180f, KingYaw = 180f;
        public MachineModel.Pose Machine;
        public KingModel.Pose King;
        public int MachineDamage { get; private set; }

        /// <summary>Full-strength arrows each weak point still needs, in the order of <see cref="WeakPoint"/>.</summary>
        public static readonly float[] WeakHealth = { 2f, 3f, 2f };
        public readonly float[] Weak = { WeakHealth[0], WeakHealth[1], WeakHealth[2] };
        /// <summary>The weak point broken this frame, if any.</summary>
        public WeakPoint? Burst { get; private set; }

        /// <summary>One-frame events for sound, spray and camera shake.</summary>
        public bool HammerLanded, KingLanded, HunterHit, BeatChanged, MachineScreamed, Interrupted;
        public Vector3 ImpactPoint;

        /// <summary>The giant's light, and the King's, which only searches once the machine is down.</summary>
        public readonly Gaze MachineGaze = new Gaze(0f, 27f, 17f), KingGaze = new Gaze(14f, 62f, 9f);

        /// <summary>The small machines, each on a short route across the way through.</summary>
        public readonly Automaton[] Automatons =
        {
            new Automaton(AutomatonKind.Crawler, new Vector3(-20f, 0f, -40f), new Vector3(-20f, 0f, -24f)),
            new Automaton(AutomatonKind.Warden, new Vector3(-2f, 0f, -14f), new Vector3(0f, 0f, -28f)),
            // These two lie in the water on either side of the way, with only their candles showing.
            new Automaton(AutomatonKind.Crawler, new Vector3(9f, 0f, -14f), new Vector3(13f, 0f, -24f)).Sleeping(),
            new Automaton(AutomatonKind.Crawler, new Vector3(17f, 0f, -24f), new Vector3(24f, 0f, -26f)).Sleeping(),
            new Automaton(AutomatonKind.Warden, new Vector3(42f, 0f, -11f), new Vector3(43f, 0f, -24f)),
        };

        /// <summary>The weeping statue beside the drag marks.</summary>
        public readonly Mourner Mourner = new Mourner(new Vector3(-33f, 0f, -38.5f), 20f);
        /// <summary>How far a warden's toll carries to the other small machines.</summary>
        public const float TollReach = 32f;

        /// <summary>This frame's tolls, machines rising out of the water, and seconds left of every light being out.</summary>
        public readonly List<Vector3> Tolls = new List<Vector3>(), Unfolds = new List<Vector3>();
        public float LightsOut { get; private set; }
        /// <summary>True for the one frame the giant starts to bend down and search the reeds.</summary>
        public bool MachinePeered;
        /// <summary>The giant has hit the camp deck with the hunter on it, and throws them off.</summary>
        public bool DeckStruck;
        /// <summary>0 to 1: how much the hunter should feel hunted. Sound, light and the lantern follow it.</summary>
        public float Dread { get; private set; }
        /// <summary>The one that owns the deep water.</summary>
        public readonly Crocodile Crocodile = new Crocodile();

        public struct Escape { public Vector3 From; public float Size; }
        /// <summary>Sprites that got out this frame.</summary>
        public readonly List<Escape> Escapes = new List<Escape>();

        /// <summary>The seed this marsh was dealt from. The same seed always gives the same souls.</summary>
        public readonly int Seed;
        /// <summary>Sprites still out after a cage broke. Empty while <see cref="SoulsOn"/> is off.</summary>
        public readonly List<FreedSprite> Freed = new List<FreedSprite>();
        public SoulKind StatueSoul { get; private set; }
        public SoulKind GiantSoul { get; private set; }

        readonly SoulKind[] smallSouls = new SoulKind[5];
        readonly FreedSprites sprites;
        static int runs;

        /// <summary>Hit bodies of hostile sprites still out. Archery reads these the same way as machines.</summary>
        public List<HitBody> SpriteHits => sprites.Hits;

        /// <summary>A new run: a new seed, and so a new marsh.</summary>
        public Story() : this(FreshSeed()) { }

        /// <summary>The same seed always deals the same souls.</summary>
        public Story(int seed)
        {
            Seed = seed;
            Deal(seed);
            sprites = new FreedSprites(this);
        }

        static int FreshSeed()
        {
            unchecked { return Environment.TickCount + (++runs * 9973); }
        }

        /// <summary>What is locked in one of the five small machines.</summary>
        public SoulKind SoulOf(int small) => smallSouls[small];

        /// <summary>What a hunter can read on one small machine. A sleeping crawler still shows its candles.</summary>
        public SoulTells TellsOf(int small) => Vary(SoulTells.Of(SoulOf(small)), small + 1);

        public SoulTells StatueTells => Vary(SoulTells.Of(StatueSoul), 11);
        public SoulTells GiantTells => Vary(SoulTells.Of(GiantSoul), 17);

        SoulTells Vary(SoulTells tells, int salt)
        {
            var rng = new Rng(Seed * 31 + salt * 17);
            return new SoulTells
            {
                Flicker = Wobble(tells.Flicker, 1f, rng),
                VentRate = Wobble(tells.VentRate, 1.4f, rng),
                VentRagged = Wobble(tells.VentRagged, 1f, rng),
                MaskTilt = Wobble(tells.MaskTilt, 11f, rng)
            };
        }

        /// <summary>Up to 10 percent. A tell of zero still shifts by up to a tenth of its full range, so two machines never match.</summary>
        static float Wobble(float value, float span, Rng rng)
        {
            float shift = rng.Signed() * 0.1f;
            return value == 0f ? Mathf.Abs(shift) * span : Mathf.Max(0f, value * (1f + shift));
        }

        void Deal(int seed)
        {
            GiantSoul = SoulKind.Rising;
            var rng = new Rng(seed);
            StatueSoul = Pick(rng);
            int[] bag = { 0, 1, 2, 3, 4 };
            for (int i = 4; i > 0; i--)
            {
                int j = (int)(rng.Next() * (i + 1));
                int swap = bag[i];
                bag[i] = bag[j];
                bag[j] = swap;
            }
            smallSouls[bag[0]] = SoulKind.Rising;
            smallSouls[bag[1]] = SoulKind.Spiteful;
            smallSouls[bag[2]] = SoulKind.Blank;
            smallSouls[bag[3]] = Pick(rng);
            smallSouls[bag[4]] = Pick(rng);
        }

        static SoulKind Pick(Rng rng)
        {
            float n = rng.Next();
            return n < 1f / 3f ? SoulKind.Rising : n < 2f / 3f ? SoulKind.Spiteful : SoulKind.Blank;
        }

        /// <summary>The most any creature has noticed, whether one is chasing, and whether one can see the hunter now.</summary>
        public float Notice { get; private set; }
        public bool Hunted { get; private set; }
        public bool Watched { get; private set; }

        static readonly Vector3[] MachineRoute = { new Vector3(6f, 0f, 10f), new Vector3(14f, 0f, 3f), new Vector3(27f, 0f, 4f), new Vector3(38f, 0f, 0f), new Vector3(27f, 0f, 4f), new Vector3(12f, 0f, 0f), new Vector3(-2f, 0f, -4f) };
        int machineNext;
        float machinePause, healTimer, peerTimer, peerWalk, listening;
        bool machineHunted;

        float hammerTimer, kingTimer, disturbance, safeTimer, screamTimer, staggerTimer, downTimer;
        Vector3 lastHunter;

        public bool MachineBroken => MachineDamage >= MachineHealth;

        const string HoldOn = "Hold on here. The fog is thinning";
        /// <summary>At the way out, which opens a little after the hunter arrives, whenever that is.</summary>
        const float ExitReach = 14f;
        bool NearExit => Beat != Beat.TheWayOut && Distance(lastHunter, MarshMap.WayOut) < ExitReach;

        public string Objective
        {
            get
            {
                switch (Beat)
                {
                    case Beat.SettingOut: return NearExit ? HoldOn : "Follow the drag marks. Stay out of the lights";
                    case Beat.TheEdge: return NearExit ? HoldOn : "The black fog will not let you through. Head for the camp lantern";
                    case Beat.TheMarshFloorMoves:
                        return NearExit ? HoldOn : Machine.Rise < 1f ? "Something is digging its way up" : MachineGaze.Hunting ? "It has seen you. Get out of its light" : MachineBroken ? "You brought it down. The ground is still shaking"
                            : Broken(WeakPoint.Throat) && Broken(WeakPoint.Cage) ? "Now the pipes on its back. Shoot over its shoulders, or get behind it" : "Sneak to the two lamps past the camp. Or shoot its throat, its cage and the pipes on its back";
                    case Beat.TheHillOpensItsEye: return NearExit ? HoldOn : "The hill is moving";
                    case Beat.TwoGiants: return NearExit ? HoldOn : MachineBroken ? "The King is searching. Stay out of its light and go to the two lamps" : "Slip away to the two lamps past the camp, while they fight";
                    default: return Finished ? "The marsh opens up. The King is still out there" : "The fog is pulling back";
                }
            }
        }

        /// <summary>Where the King's blows land. The machine stands here to fight, since it cannot be hit underneath.</summary>
        Vector3 KingFront => KingPosition + Forward(KingYaw) * KingModel.StrikeReach;

        public bool Broken(WeakPoint weak) => Weak[(int)weak] <= 0f;

        public bool CanWound(WeakPoint weak) => Machine.Rise >= 1f && !MachineBroken && !Broken(weak);

        /// <summary>
        /// An arrow in a weak point. The throat stops a raised hammer. Cracking the cage slows its blows, breaking the
        /// pipes slows its walk, and breaking all three brings it down without the King.
        /// </summary>
        public void Wound(WeakPoint weak, float force)
        {
            if (!CanWound(weak)) return;
            Machine.Flinch = Mathf.Max(Machine.Flinch, force);
            MachineGaze.Hear(lastHunter, 5f);
            Weak[(int)weak] = Mathf.Max(0f, Weak[(int)weak] - force);
            // Rounding would otherwise leave a sliver that needs one more arrow.
            if (Weak[(int)weak] < 0.05f) Weak[(int)weak] = 0f;
            if (weak == WeakPoint.Throat && force >= 1f && hammerTimer is > 0f and < 1.3f)
            {
                hammerTimer = 0f;
                staggerTimer = Mathf.Max(staggerTimer, 2.2f);
                Interrupted = true;
            }
            if (!Broken(weak)) return;
            Burst = weak;
            hammerTimer = 0f;
            staggerTimer = 3f;
            Machine.ThroatOut = Broken(WeakPoint.Throat);
            Machine.CageCracked = Broken(WeakPoint.Cage);
            if (Broken(WeakPoint.Throat) && Broken(WeakPoint.Cage) && Broken(WeakPoint.Pipes)) MachineDamage = MachineHealth;
            else if (!Broken(WeakPoint.Throat)) { screamTimer = ScreamTime; MachineScreamed = true; }
        }

        /// <summary>Where the machine's feet are, lower in soft mud.</summary>
        public Vector3 MachineRoot => new Vector3(MachinePosition.x, MarshMap.Height(MachinePosition.x, MachinePosition.z) - MarshMap.Mud(MachinePosition) * 0.9f + 0.3f, MachinePosition.z);

        /// <summary>Inside the King's trunk or head, once it is standing. Arrows do nothing to it.</summary>
        public bool InKing(Vector3 point)
        {
            if (King.Rise < 0.9f) return false;
            Vector3 way = Forward(KingYaw), offset = point - KingPosition;
            float along = Mathf.Clamp(offset.x * way.x + offset.z * way.z, -14f, 19f);
            return (offset - way * along - Vector3.up * 24.5f).sqrMagnitude < (along > 13f ? 25f : 60f);
        }

        void Enter(Beat beat)
        {
            Beat = beat;
            BeatTime = 0f;
            BeatChanged = true;
        }

        /// <summary>Moves on to the next beat, for testing one part of the scene.</summary>
        public void Skip()
        {
            if (Beat == Beat.TheWayOut) return;
            if (Beat == Beat.TwoGiants) MachineDamage = MachineHealth;
            Enter(Beat + 1);
            if (Beat >= Beat.TheHillOpensItsEye) Machine.Rise = 1f;
            screamTimer = 0f;
            if (Beat >= Beat.TwoGiants) { King.Rise = 1f; King.EyeOpen = 1f; }
        }

        /// <summary>Every creature that can see. A closed gaze sees nothing.</summary>
        public IEnumerable<Gaze> Gazes
        {
            get
            {
                yield return MachineGaze;
                yield return KingGaze;
                foreach (Automaton automaton in Automatons) yield return automaton.Gaze;
            }
        }

        /// <summary>A noise makes every creature within earshot look at it. A stray arrow is a good way to turn a light away.</summary>
        public void Hear(Vector3 point, float within)
        {
            foreach (Gaze gaze in Gazes) if (gaze.Open && Distance(gaze.Eye, point) < within) gaze.Hear(point);
            foreach (Automaton automaton in Automatons) if (automaton.Asleep && Distance(automaton.Position, point) < within * 0.8f) automaton.Wake();
        }

        void Watch(float dt, Presence hunter)
        {
            // The scene is won: nothing gets a last hit in while the fog lifts.
            hunter.Hidden |= Beat == Beat.TheWayOut;
            MachineGaze.Open = Machine.Rise >= 1f && !MachineBroken && Beat == Beat.TheMarshFloorMoves && screamTimer <= 0f;
            MachineGaze.Eye = MachinePosition;
            MachineGaze.Yaw = MachineYaw + Machine.Look;
            KingGaze.Open = Beat == Beat.TwoGiants && MachineBroken;
            KingGaze.Eye = KingPosition;
            KingGaze.Yaw = KingYaw + King.Look;
            MachineGaze.Tick(dt, hunter);
            KingGaze.Tick(dt, hunter);
            if (MachineGaze.Found && !Broken(WeakPoint.Throat)) { screamTimer = ScreamTime * 0.6f; MachineScreamed = true; }
            if (hunter.Loud) Hear(hunter.Position, 7f);

            // Once the hill moves, the small machines have more to fear than a hunter.
            Presence small = hunter;
            small.Hidden |= Beat >= Beat.TheHillOpensItsEye;
            foreach (Automaton automaton in Automatons)
            {
                automaton.Tick(dt, small);
                if (automaton.Landed) Hurt(hunter.Position, automaton.ImpactPoint, 1.5f);
                if (automaton.Unfolded) { automaton.Unfolded = false; Unfolds.Add(automaton.Position); }
                if (automaton.Tolled)
                {
                    automaton.Tolled = false;
                    Tolls.Add(automaton.Position);
                    foreach (Automaton other in Automatons) if (other != automaton && Distance(other.Position, automaton.Position) < TollReach) other.Summon(automaton.Gaze.LastSeen);
                    if (SoulsOn) sprites.Toll(automaton.Position);
                }
                if (!automaton.Broke) continue;
                automaton.Broke = false;
                LetOut(Array.IndexOf(Automatons, automaton), automaton.Root + Vector3.up * (automaton.Kind == AutomatonKind.Crawler ? 0.7f : 1.9f), automaton.SpriteSize, SoulOf(Array.IndexOf(Automatons, automaton)));
            }

            Mourner.Tick(dt, hunter, hunter.Hidden && Beat == Beat.TheWayOut);
            if (Mourner.Landed) Hurt(hunter.Position, hunter.Position, 1f);
            if (Mourner.Blinked) { Mourner.Blinked = false; LightsOut = 0.4f; }
            if (Mourner.Broke)
            {
                Mourner.Broke = false;
                LetOut(FreedSprites.StatueHost, Mourner.Root + Vector3.up * 2.3f, MournerModel.SpriteSize, StatueSoul);
            }
            if (Beat == Beat.TheWayOut) hunter.Stir = 0f;
            Crocodile.Tick(dt, hunter, safeTimer > 0f);
            if (Crocodile.Bit) Hurt(hunter.Position, hunter.Position, 1f);

            Notice = 0f;
            Hunted = Watched = false;
            foreach (Gaze gaze in Gazes)
            {
                Notice = Mathf.Max(Notice, gaze.Notice);
                Hunted |= gaze.Hunting;
                Watched |= gaze.Seeing;
            }
            healTimer = Hunted || Crocodile.Hunting || Health >= HunterHealth ? 0f : healTimer + dt;
            if (healTimer > 10f) { healTimer = 0f; Health++; }
            FeelDread(dt, hunter);
        }

        void FeelDread(float dt, in Presence hunter)
        {
            float dread = 0f;
            void Near(Vector3 at, float within, float most) => dread = Mathf.Max(dread, most * Mathf.Clamp01(1f - Distance(at, lastHunter) / within));
            if (Beat != Beat.TheWayOut)
            {
                foreach (Automaton automaton in Automatons) if (!automaton.Broken) Near(automaton.Position, 22f, automaton.Asleep ? 0.35f : 0.6f);
                if (Machine.Rise > 0f && !MachineBroken) Near(MachinePosition, 42f, Machine.Peer > 0.5f ? 1.3f : 0.9f);
                if (!Mourner.Broken) Near(Mourner.Position, 20f, Mourner.Awake ? 0.8f : 0.5f);
                if (!Crocodile.Dead && hunter.Stir > 0f) Near(Crocodile.Position, 24f, Crocodile.Hunting ? 1.2f : 0.5f);
                dread = Mathf.Max(dread + Mourner.Breath * 0.5f, Hunted ? 0.8f : Notice * 0.7f);
            }
            dread = Mathf.Clamp01(dread);
            Dread = Mathf.MoveTowards(Dread, dread, dt * (dread > Dread ? 0.6f : 0.22f));
        }

        public void Tick(float dt, in Presence presence)
        {
            Vector3 hunter = presence.Position;
            HunterStill = Distance(hunter, lastStill) < 0.08f;
            lastStill = lastHunter = hunter;
            HammerLanded = KingLanded = HunterHit = BeatChanged = MachineScreamed = Interrupted = false;
            MachinePeered = DeckStruck = false;
            LightsOut = Mathf.Max(0f, LightsOut - dt);
            Burst = null;
            Escapes.Clear();
            Tolls.Clear();
            Unfolds.Clear();
            BeatTime += dt;
            safeTimer -= dt;
            Machine.Time += dt;
            King.Time += dt;
            Watch(dt, presence);
            FreeTick(dt, presence);

            switch (Beat)
            {
                case Beat.SettingOut:
                    if (Ring.Inside(hunter) < 0f) { TouchedFog = true; Enter(Beat.TheEdge); }
                    // A hunter who goes straight to the camp still gets the story.
                    else if (Distance(hunter, MarshMap.Camp) < 15f || NearExit) Enter(Beat.TheMarshFloorMoves);
                    break;
                case Beat.TheEdge:
                    if (Distance(hunter, MarshMap.Camp) < 15f || NearExit) Enter(Beat.TheMarshFloorMoves);
                    break;
                case Beat.TheMarshFloorMoves:
                    if (Machine.Rise < 1f)
                    {
                        Machine.Rise = Mathf.Min(1f, Machine.Rise + dt / 9f);
                        // It stands and screams before it starts to search.
                        if (Machine.Rise >= 1f) { screamTimer = ScreamTime; MachineScreamed = true; }
                    }
                    else if (MachineBroken)
                    {
                        // Its fall is what wakes the hill.
                        BreakMachine(dt);
                        downTimer += dt;
                        if (downTimer > 6f) Enter(Beat.TheHillOpensItsEye);
                    }
                    else
                    {
                        // Losing the hunter is not the end of it: it goes to where they were and looks closer.
                        if (machineHunted && !MachineGaze.Hunting) { peerTimer = 7f; peerWalk = 9f; }
                        machineHunted = MachineGaze.Hunting;
                        if (MachineGaze.Hunting) { peerTimer = 0f; MoveMachine(dt, MachineGaze.LastSeen, hunter, MachineGaze.Seeing); }
                        else if (peerTimer > 0f && !MachineGaze.Suspicious && !MachineGaze.Curious) PeerIntoReeds(dt);
                        else Patrol(dt);
                        disturbance += dt / 130f + (HammerLanded ? 0.06f : 0f) + Machine.Choked * dt / 40f;
                        // Someone who sneaks past to the way out still sees the hill wake.
                        if (disturbance >= 1f || NearExit && BeatTime > 20f) Enter(Beat.TheHillOpensItsEye);
                    }
                    break;
                case Beat.TheHillOpensItsEye:
                    Machine.Rise = 1f;
                    King.EyeOpen = Mathf.Clamp01((BeatTime - 1.5f) / 2.5f);
                    King.Rise = Mathf.Clamp01((BeatTime - 4f) / 14f);
                    // The machine turns to the bigger threat, which gives the hunter time to look.
                    if (MachineBroken) BreakMachine(dt);
                    else MoveMachine(dt, KingFront, hunter, false);
                    if (King.Rise >= 1f) Enter(Beat.TwoGiants);
                    break;
                case Beat.TwoGiants:
                    if (!MachineBroken) MoveMachine(dt, KingFront, hunter, false);
                    else BreakMachine(dt);
                    if (!MachineBroken) MoveKing(dt, MachinePosition);
                    else if (KingGaze.Hunting || kingTimer > 0f) MoveKing(dt, KingGaze.LastSeen);
                    else SearchWithKing(dt);
                    if ((MachineBroken || BeatTime > 6f) && Distance(hunter, MarshMap.WayOut) < 9f) Enter(Beat.TheWayOut);
                    break;
                case Beat.TheWayOut:
                    if (MachineBroken) BreakMachine(dt);
                    else MoveMachine(dt, KingFront, hunter, false);
                    LeaveWithTheFog(dt);
                    Finished |= BeatTime > 14f;
                    break;
            }
            TurnMask(dt);
            Ring.Centre = Vector3.Lerp(Vector3.zero, new Vector3(KingPosition.x - MarshMap.KingRest.x, 0f, KingPosition.z - MarshMap.KingRest.z), 0.3f);
            Dawn = Mathf.MoveTowards(Dawn, DawnTarget(hunter), dt * 0.035f);
        }

        float DawnTarget(Vector3 hunter)
        {
            switch (Beat)
            {
                case Beat.SettingOut: return 0.08f * Mathf.Clamp01(Distance(hunter, MarshMap.Start) / 45f);
                case Beat.TheEdge: return Mathf.Lerp(0.24f, 0.1f, Distance(hunter, MarshMap.Camp) / 90f);
                case Beat.TheMarshFloorMoves: return 0.36f;
                case Beat.TheHillOpensItsEye: return Mathf.Lerp(0.42f, 0.66f, King.Rise);
                case Beat.TwoGiants: return 0.72f;
                default: return 1f;
            }
        }

        static float Distance(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));

        static float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;

        static Vector3 Forward(float yaw) => new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));

        void Patrol(float dt)
        {
            // It stops and listens first. If the noise goes on, it comes to see.
            listening = MachineGaze.Curious ? listening + dt : 0f;
            if (listening > 2.6f && !MachineGaze.Suspicious)
            {
                MoveMachine(dt, MachineGaze.Noise, lastHunter, false, 0.62f);
                return;
            }
            if (MachineGaze.Curious || MachineGaze.Suspicious)
            {
                Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, 0f, dt * 3f);
                Machine.Hammer = Mathf.MoveTowards(Machine.Hammer > 1f ? 0f : Machine.Hammer, 0f, dt * 2.5f);
                hammerTimer = 0f;
                if (staggerTimer <= 0f) MachineYaw = Mathf.MoveTowardsAngle(MachineYaw, Yaw(MachinePosition, MachineGaze.Suspicious ? MachineGaze.LastSeen : MachineGaze.Noise), (MachineGaze.Suspicious ? 14f : 32f) * dt);
                return;
            }
            machinePause -= dt;
            if (Distance(MachinePosition, MachineRoute[machineNext]) < HammerReach + 0.4f) { machineNext = (machineNext + 1) % MachineRoute.Length; machinePause = 3f; }
            // It turns to its next stop at once but waits before walking, which gives the hunter time to move.
            MoveMachine(dt, MachineRoute[machineNext], lastHunter, false, machinePause > 0f ? 0f : 0.62f);
        }

        /// <summary>Walks to where it last saw the hunter, then bends down and moves its open mask slowly over the reeds. Its light is still all it sees.</summary>
        void PeerIntoReeds(float dt)
        {
            peerWalk -= dt;
            if (peerWalk > 0f && Distance(MachinePosition, MachineGaze.LastSeen) > HammerReach + 1.2f) { MoveMachine(dt, MachineGaze.LastSeen, lastHunter, false, 0.7f); return; }
            MachinePeered = peerWalk > -99f;
            peerWalk = -100f;
            peerTimer -= dt;
            hammerTimer = 0f;
            Machine.Hammer = 0f;
            Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, 0f, dt * 3f);
        }

        /// <param name="strike">It can see the hunter, so it swings when they are close enough.</param>
        void MoveMachine(float dt, Vector3 goal, Vector3 hunter, bool strike, float speed = 1f)
        {
            float mud = MarshMap.Mud(MachinePosition);
            Machine.Choked = Mathf.MoveTowards(Machine.Choked, mud > 0.4f ? 1f : 0f, dt * (mud > 0.4f ? 0.35f : 0.12f));
            float pace = Mathf.Lerp(1f, 0.16f, Mathf.Max(Machine.Choked, mud * 0.7f));

            if (Broken(WeakPoint.Pipes)) pace *= 0.55f;

            if (staggerTimer > 0f || screamTimer > 0f)
            {
                Machine.Hammer = Mathf.MoveTowards(Machine.Hammer > 1f ? 0f : Machine.Hammer, 0f, dt * 2.5f);
                Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, 0f, dt * 3f);
                return;
            }
            float before = Machine.Hammer;
            if (hammerTimer > 0f || strike && Distance(hunter, MachinePosition) < HammerReach + (MarshMap.OnDeck(hunter) ? 5.5f : 1.4f))
            {
                // Slow wind-up, fast drop, long recovery: time to step aside.
                hammerTimer += dt * Mathf.Lerp(1f, 0.55f, Machine.Choked) * (Broken(WeakPoint.Cage) ? 0.65f : 1f);
                Machine.Hammer = hammerTimer < 1.3f ? hammerTimer / 1.3f : hammerTimer < 1.5f ? 1f + (hammerTimer - 1.3f) / 0.2f : Mathf.Clamp(2f - (hammerTimer - 2.1f) / 0.45f, 0f, 2f);
                if (before < 2f && Machine.Hammer >= 2f)
                {
                    HammerLanded = true;
                    ImpactPoint = MachinePosition + Forward(MachineYaw + HammerAngle) * HammerReach;
                    Vector3 blow = ImpactPoint;
                    // The whole deck jumps, so nobody can stand up there and shoot.
                    if (MarshMap.OnDeck(hunter) && Distance(blow, hunter) < DeckShake) { Hurt(hunter, blow, DeckShake); DeckStruck = HunterHit; }
                    else Hurt(hunter, blow, 2.5f);
                }
                if (hammerTimer > 3f) hammerTimer = 0f;
                if (hammerTimer < 1f && hammerTimer > 0f) MachineYaw = Mathf.MoveTowardsAngle(MachineYaw, Yaw(MachinePosition, hunter), 70f * dt);
                Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, 0f, dt * 3f);
                return;
            }
            Machine.Hammer = 0f;
            bool walk = speed > 0f && Distance(goal, MachinePosition) > HammerReach;
            MachineYaw = Mathf.MoveTowardsAngle(MachineYaw, WayRoundCamp(goal), 55f * dt * pace);
            Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, walk ? 1f : 0f, dt * 2f);
            if (!walk) return;
            Vector3 next = MachinePosition + Forward(MachineYaw) * MachineSpeed * speed * pace * dt;
            // It cannot climb the camp, but it comes close enough to reach across the deck.
            float gap = Distance(next, MarshMap.Camp);
            if (gap < CampReach)
            {
                Vector3 edge = MarshMap.Camp + Forward(Yaw(MarshMap.Camp, next)) * Mathf.Min(CampReach, Mathf.Max(gap, Distance(MachinePosition, MarshMap.Camp)));
                next = new Vector3(edge.x, next.y, edge.z);
            }
            MachinePosition = next;
            Machine.Stride += dt * MachineSpeed * speed * pace * 0.9f;
        }

        /// <summary>The heading toward a goal, bent round the camp when the camp lies across the way.</summary>
        float WayRoundCamp(Vector3 goal)
        {
            float straight = Yaw(MachinePosition, goal);
            const float clear = CampReach + 0.6f;
            if (MarshMap.OnDeck(goal)) return straight;
            // Someone beside the deck is reached from the nearest point outside it.
            if (Distance(goal, MarshMap.Camp) < clear) goal = MarshMap.Camp + Forward(Yaw(MarshMap.Camp, goal)) * clear;
            float away = Distance(MachinePosition, MarshMap.Camp), toCamp = Yaw(MachinePosition, MarshMap.Camp), off = Mathf.DeltaAngle(toCamp, Yaw(MachinePosition, goal));
            float edge = Mathf.Asin(Mathf.Clamp01(clear / Mathf.Max(away, 0.01f))) * Mathf.Rad2Deg;
            if (Mathf.Abs(off) >= edge || Distance(MachinePosition, goal) < away * Mathf.Cos(edge * Mathf.Deg2Rad)) return Yaw(MachinePosition, goal);
            return toCamp + (off < 0f ? -edge : edge);
        }

        /// <summary>The head sweeps while it searches, and locks on once it has seen or heard something.</summary>
        void TurnMask(float dt)
        {
            bool peering = peerTimer > 0f && peerWalk < -50f && Beat == Beat.TheMarshFloorMoves && !MachineBroken && staggerTimer <= 0f && !MachineGaze.Suspicious && !MachineGaze.Curious;
            Machine.Peer = Mathf.MoveTowards(Machine.Peer, peering ? 1f : 0f, dt * (peering ? 0.7f : 1.1f));
            float look = Mathf.Sin(Machine.Time * 0.42f) * 26f;
            if (MachineGaze.Suspicious || MachineGaze.Hunting || MachineGaze.Curious)
                look = Mathf.Clamp(Mathf.DeltaAngle(MachineYaw, Yaw(MachinePosition, MachineGaze.Curious && !MachineGaze.Suspicious ? MachineGaze.Noise : MachineGaze.LastSeen)), -62f, 62f);
            else if (Beat != Beat.TheMarshFloorMoves) look = 0f;
            Machine.Look = Mathf.MoveTowards(Machine.Look, look, dt * 38f);
            Machine.Anger = Mathf.MoveTowards(Machine.Anger, MachineGaze.Hunting || Beat >= Beat.TheHillOpensItsEye ? 1f : 0f, dt * 1.5f);
            staggerTimer = Mathf.Max(0f, staggerTimer - dt);
            Machine.Flinch = Mathf.MoveTowards(Machine.Flinch, 0f, dt * 2.6f);
            screamTimer = Mathf.Max(0f, screamTimer - dt);
            float spent = ScreamTime - screamTimer;
            Machine.Scream = MachineBroken ? 0f : Mathf.Clamp01(spent * 4f) * Mathf.Clamp01(screamTimer * 1.6f);
        }

        void BreakMachine(float dt)
        {
            Machine.Broken = Mathf.MoveTowards(Machine.Broken, 1f, dt / 2.2f);
            if (Machine.Broken >= 0.55f && !Machine.Empty)
            {
                Machine.Empty = true;
                LetOut(FreedSprites.GiantHost, MachineRoot + Forward(MachineYaw) * 1.8f + Vector3.up * 4.6f, MachineModel.SpriteSize * MachineModel.Size, GiantSoul);
            }
            Machine.StrideAmount = 0f;
            Machine.Hammer = 0f;
        }

        /// <summary>Its one eye sweeps the marsh while it wades slowly toward the camp.</summary>
        void SearchWithKing(float dt)
        {
            Vector3 goal = KingGaze.Curious ? KingGaze.Noise : new Vector3(24f, 0f, 2f);
            KingYaw = Mathf.MoveTowardsAngle(KingYaw, Yaw(KingPosition, goal), 8f * dt);
            King.Look = Mathf.MoveTowards(King.Look, Mathf.Sin(King.Time * 0.33f) * 30f, dt * 14f);
            King.StrikeRight = Mathf.MoveTowards(King.StrikeRight, 0f, dt);
            StepKing(dt, Distance(KingPosition, goal) > 34f && !KingGaze.Seeing ? 0.6f : 0f);
        }

        void MoveKing(float dt, Vector3 target)
        {
            float distance = Distance(KingPosition, target);
            float yaw = Yaw(KingPosition, target);
            King.Look = Mathf.MoveTowards(King.Look, Mathf.Clamp(Mathf.DeltaAngle(KingYaw, Yaw(KingPosition, target)), -35f, 35f), dt * 18f);
            bool striking = kingTimer > 0f;
            if (striking || distance < KingModel.StrikeReach + 1.5f && Mathf.Abs(Mathf.DeltaAngle(KingYaw, yaw)) < 14f)
            {
                kingTimer += dt;
                float before = King.StrikeRight;
                King.StrikeRight = kingTimer < 2.6f ? kingTimer / 2.6f : kingTimer < 3f ? 1f + (kingTimer - 2.6f) / 0.4f : Mathf.Max(0f, 2f - (kingTimer - 4f));
                if (before < 2f && King.StrikeRight >= 2f)
                {
                    KingLanded = true;
                    ImpactPoint = KingFront;
                    if (!MachineBroken && Distance(MachinePosition, ImpactPoint) < 7f) MachineDamage++;
                    Hurt(lastHunter, ImpactPoint, 6f);
                }
                if (kingTimer > 6.5f) { kingTimer = 0f; King.StrikeRight = 0f; }
                King.StrideAmount = Mathf.MoveTowards(King.StrideAmount, 0f, dt);
                if (kingTimer < 1.8f) KingYaw = Mathf.MoveTowardsAngle(KingYaw, yaw, 11f * dt);
                return;
            }
            KingYaw = Mathf.MoveTowardsAngle(KingYaw, yaw, 11f * dt);
            float step = distance > KingModel.StrikeReach ? 1f : distance < KingModel.StrikeReach - 8f ? -0.5f : 0f;
            StepKing(dt, step);
        }

        void StepKing(float dt, float step)
        {
            King.StrideAmount = Mathf.MoveTowards(King.StrideAmount, Mathf.Abs(step), dt * 0.7f);
            KingPosition += Forward(KingYaw) * KingSpeed * step * King.StrideAmount * dt;
            King.Stride += dt * 0.75f * step;
        }

        void LeaveWithTheFog(float dt)
        {
            King.StrikeRight = Mathf.MoveTowards(King.StrikeRight, 0f, dt);
            King.Look = Mathf.MoveTowards(King.Look, 0f, dt * 18f);
            var away = new Vector3(-120f, 0f, 150f);
            KingYaw = Mathf.MoveTowardsAngle(KingYaw, Yaw(KingPosition, away), 14f * dt);
            StepKing(dt, 1f);
            Ring.Scale = Mathf.MoveTowards(Ring.Scale, 1.7f, dt * 0.05f);
        }

        void Hurt(Vector3 hunter, Vector3 point, float radius)
        {
            if (safeTimer > 0f || Distance(hunter, point) > radius) return;
            ImpactPoint = point;
            safeTimer = 2.5f;
            Health--;
            HunterHit = true;
        }

        /// <summary>Keeps the hunter out of the machines, which are solid. Radii are for their bodies, so arms and claws still reach over.</summary>
        public Vector3 KeepOut(Vector3 hunter)
        {
            Vector3 Push(Vector3 centre, float radius)
            {
                float distance = Distance(hunter, centre);
                if (distance >= radius || distance < 0.001f) return hunter;
                return new Vector3(centre.x + (hunter.x - centre.x) / distance * radius, hunter.y, centre.z + (hunter.z - centre.z) / distance * radius);
            }
            foreach (Automaton automaton in Automatons) if (!automaton.Broken) hunter = Push(automaton.Position, automaton.Kind == AutomatonKind.Crawler ? 0.75f : 0.8f);
            if (!Mourner.Broken) hunter = Push(Mourner.Position, 0.9f);
            if (Machine.Rise > 0.3f && !MarshMap.OnDeck(hunter)) hunter = Push(MachinePosition, MachineBroken ? 3f : 2f);
            return Crocodile.KeepOut(hunter);
        }

        /// <summary>Where a hunter who has fallen comes to: never further on than they had got.</summary>
        public Vector3 WakePoint => Beat == Beat.SettingOut ? MarshMap.Start : Beat == Beat.TheEdge ? new Vector3(-46f, 0f, -30.5f) : MarshMap.Camp + new Vector3(-2.4f, 0f, -1f);

        /// <summary>After a third hit the hunter comes to at <see cref="WakePoint"/> and the beat carries on.</summary>
        public void Recover()
        {
            Health = HunterHealth;
            foreach (Gaze gaze in Gazes) gaze.Calm();
            foreach (Automaton automaton in Automatons) automaton.Calm();
            Mourner.Calm();
            machineHunted = false;
            peerTimer = 0f;
            Crocodile.Calm();
            safeTimer = 5f;
            hammerTimer = 0f;
            sprites.Clear();
            Freed.Clear();
        }

        void LetOut(int host, Vector3 from, float size, SoulKind kind)
        {
            Escapes.Add(new Escape { From = from, Size = size });
            if (!SoulsOn) return;
            sprites.Free(host, kind, from, size);
            SpriteJournal.Session.Record(TellsOfHost(host), kind);
        }

        SoulTells TellsOfHost(int host) => host == FreedSprites.StatueHost ? StatueTells : host == FreedSprites.GiantHost ? GiantTells : TellsOf(host);

        void FreeTick(float dt, in Presence hunter)
        {
            if (!SoulsOn) { sprites.Clear(); Freed.Clear(); return; }
            sprites.Tick(dt, hunter);
            sprites.CopyTo(Freed);
            Dazzle();
        }

        /// <summary>While a rising sprite climbs, nearby small machines look at it and their lights go out.</summary>
        void Dazzle()
        {
            if (!sprites.Rising(out Vector3 at)) return;
            foreach (Automaton automaton in Automatons)
            {
                if (automaton.Broken || Distance(automaton.Position, at) > FreedSprites.RiseReach) continue;
                automaton.Yaw = Yaw(automaton.Position, at);
                automaton.Gaze.Open = false;
                automaton.Gaze.Calm();
            }
        }

        internal void Mend()
        {
            if (Health < HunterHealth) Health++;
        }

        internal void CatchSprite(Vector3 point) => Hurt(lastHunter, point, 1.25f);

        internal bool Spared(in Presence hunter) => Beat == Beat.TheWayOut || hunter.Hidden || Health <= 0 || safeTimer > 0f;
    }
}
