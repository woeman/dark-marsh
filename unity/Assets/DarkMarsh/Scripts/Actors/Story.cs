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
        public const float MachineSpeed = 2.5f, KingSpeed = 3.2f, HammerReach = 3.4f, ScreamTime = 2.6f;
        public const int HunterHealth = 3, MachineHealth = 3;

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

        float hammerTimer, kingTimer, disturbance, safeTimer, screamTimer, staggerTimer, downTimer;
        bool kingLeft;

        public bool MachineBroken => MachineDamage >= MachineHealth;

        public string Objective
        {
            get
            {
                switch (Beat)
                {
                    case Beat.SettingOut: return "Follow the drag marks west";
                    case Beat.TheEdge: return "The black fog will not let you through. Head for the lantern at the stilt camp";
                    case Beat.TheMarshFloorMoves:
                        return Machine.Rise < 1f ? "Something is digging its way up" : MachineBroken ? "You brought it down. The ground is still shaking"
                            : Broken(WeakPoint.Throat) && Broken(WeakPoint.Furnace) ? "Now the pipes on its back. Shoot over its shoulders, or get behind it" : "Shoot its fires: the throat, the belly, the pipes on its back";
                    case Beat.TheHillOpensItsEye: return "The hill is moving";
                    case Beat.TwoGiants: return MachineBroken ? "Get out while the King turns. East, past the camp" : "Keep clear while they fight";
                    default: return Finished ? "The marsh opens up. The King is still out there" : "The fog is pulling back";
                }
            }
        }

        /// <summary>Where the King's blows land. The machine stands here to fight, since it cannot be hit underneath.</summary>
        Vector3 KingFront => KingPosition + Forward(KingYaw) * KingModel.StrikeReach;

        public bool Broken(WeakPoint weak) => Weak[(int)weak] <= 0f;

        public bool CanWound(WeakPoint weak) => Machine.Rise >= 1f && !MachineBroken && !Broken(weak);

        /// <summary>
        /// An arrow in a weak point. The throat stops a raised hammer. Breaking the furnace slows its blows, breaking the
        /// pipes slows its walk, and breaking all three brings it down without the King.
        /// </summary>
        public void Wound(WeakPoint weak, float force)
        {
            if (!CanWound(weak)) return;
            Machine.Flinch = Mathf.Max(Machine.Flinch, force);
            Weak[(int)weak] = Mathf.Max(0f, Weak[(int)weak] - force);
            // Rounding would otherwise leave a sliver that needs one more arrow.
            if (Weak[(int)weak] < 0.05f) Weak[(int)weak] = 0f;
            if (weak == WeakPoint.Throat && force >= 1f && hammerTimer > 0f && Machine.Hammer <= 1f)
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
            Machine.FurnaceOut = Broken(WeakPoint.Furnace);
            if (Broken(WeakPoint.Throat) && Broken(WeakPoint.Furnace) && Broken(WeakPoint.Pipes)) MachineDamage = MachineHealth;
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
            Health = HunterHealth;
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

        public void Tick(float dt, Vector3 hunter)
        {
            HammerLanded = KingLanded = HunterHit = BeatChanged = MachineScreamed = Interrupted = false;
            Burst = null;
            BeatTime += dt;
            safeTimer -= dt;
            Machine.Time += dt;
            King.Time += dt;

            switch (Beat)
            {
                case Beat.SettingOut:
                    if (Ring.Inside(hunter) < 0f) { TouchedFog = true; Enter(Beat.TheEdge); }
                    // A hunter who goes straight to the camp still gets the story.
                    else if (Distance(hunter, MarshMap.Camp) < 15f) Enter(Beat.TheMarshFloorMoves);
                    break;
                case Beat.TheEdge:
                    if (Distance(hunter, MarshMap.Camp) < 15f) Enter(Beat.TheMarshFloorMoves);
                    break;
                case Beat.TheMarshFloorMoves:
                    if (Machine.Rise < 1f)
                    {
                        Machine.Rise = Mathf.Min(1f, Machine.Rise + dt / 9f);
                        // It stands, finds the hunter and screams before it moves.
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
                        MoveMachine(dt, hunter, hunter);
                        disturbance += dt / 95f + (HammerLanded ? 0.06f : 0f) + Machine.Choked * dt / 40f;
                        if (disturbance >= 1f) Enter(Beat.TheHillOpensItsEye);
                    }
                    break;
                case Beat.TheHillOpensItsEye:
                    Machine.Rise = 1f;
                    King.EyeOpen = Mathf.Clamp01((BeatTime - 1.5f) / 2.5f);
                    King.Rise = Mathf.Clamp01((BeatTime - 4f) / 14f);
                    // The machine turns to the bigger threat, which gives the hunter time to look.
                    if (MachineBroken) BreakMachine(dt);
                    else MoveMachine(dt, KingFront, hunter);
                    if (King.Rise >= 1f) Enter(Beat.TwoGiants);
                    break;
                case Beat.TwoGiants:
                    if (!MachineBroken) MoveMachine(dt, Distance(hunter, MachinePosition) < 12f && Distance(MachinePosition, KingPosition) > 20f ? hunter : KingFront, hunter);
                    else BreakMachine(dt);
                    MoveKing(dt, MachineBroken ? hunter : MachinePosition, hunter);
                    if (MachineBroken && Distance(hunter, MarshMap.WayOut) < 9f) Enter(Beat.TheWayOut);
                    break;
                case Beat.TheWayOut:
                    BreakMachine(dt);
                    LeaveWithTheFog(dt);
                    Finished |= BeatTime > 14f;
                    break;
            }
            WatchHunter(dt, hunter);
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

        void MoveMachine(float dt, Vector3 goal, Vector3 hunter)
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
            if (hammerTimer > 0f || Distance(hunter, MachinePosition) < HammerReach + 1.4f)
            {
                // Slow wind-up, fast drop, long recovery: time to step aside.
                hammerTimer += dt * Mathf.Lerp(1f, 0.55f, Machine.Choked) * (Broken(WeakPoint.Furnace) ? 0.65f : 1f);
                Machine.Hammer = hammerTimer < 1.3f ? hammerTimer / 1.3f : hammerTimer < 1.5f ? 1f + (hammerTimer - 1.3f) / 0.2f : hammerTimer < 2.1f ? 2f : 0f;
                if (before < 2f && Machine.Hammer >= 2f)
                {
                    HammerLanded = true;
                    ImpactPoint = MachinePosition + Forward(MachineYaw + 22f) * HammerReach;
                    Hurt(hunter, ImpactPoint, 2.3f);
                }
                if (hammerTimer > 3f) hammerTimer = 0f;
                if (hammerTimer < 1f && hammerTimer > 0f) MachineYaw = Mathf.MoveTowardsAngle(MachineYaw, Yaw(MachinePosition, hunter), 70f * dt);
                Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, 0f, dt * 3f);
                return;
            }
            Machine.Hammer = 0f;
            bool walk = Distance(goal, MachinePosition) > HammerReach;
            MachineYaw = Mathf.MoveTowardsAngle(MachineYaw, Yaw(MachinePosition, goal), 55f * dt * pace);
            Machine.StrideAmount = Mathf.MoveTowards(Machine.StrideAmount, walk ? 1f : 0f, dt * 2f);
            if (!walk) return;
            Vector3 next = MachinePosition + Forward(MachineYaw) * MachineSpeed * pace * dt;
            // It wrecks the ground around the camp but cannot climb it.
            if (Distance(next, MarshMap.Camp) > 9f || Distance(next, MarshMap.Camp) > Distance(MachinePosition, MarshMap.Camp)) MachinePosition = next;
            Machine.Stride += dt * MachineSpeed * pace * 1.15f;
        }

        /// <summary>The mask keeps facing the hunter whatever the body is doing, even while it fights the King.</summary>
        void WatchHunter(float dt, Vector3 hunter)
        {
            float look = Mathf.Clamp(Mathf.DeltaAngle(MachineYaw, Yaw(MachinePosition, hunter)), -62f, 62f);
            Machine.Look = Mathf.MoveTowards(Machine.Look, look, dt * 55f);
            staggerTimer = Mathf.Max(0f, staggerTimer - dt);
            Machine.Flinch = Mathf.MoveTowards(Machine.Flinch, 0f, dt * 2.6f);
            screamTimer = Mathf.Max(0f, screamTimer - dt);
            float spent = ScreamTime - screamTimer;
            Machine.Scream = MachineBroken ? 0f : Mathf.Clamp01(spent * 4f) * Mathf.Clamp01(screamTimer * 1.6f);
        }

        void BreakMachine(float dt)
        {
            Machine.Broken = Mathf.MoveTowards(Machine.Broken, 1f, dt / 2.2f);
            Machine.StrideAmount = 0f;
            Machine.Hammer = 0f;
        }

        void MoveKing(float dt, Vector3 target, Vector3 hunter)
        {
            float distance = Distance(KingPosition, target);
            float yaw = Yaw(KingPosition, target);
            King.Look = Mathf.MoveTowards(King.Look, Mathf.Clamp(Mathf.DeltaAngle(KingYaw, Yaw(KingPosition, hunter)), -35f, 35f), dt * 18f);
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
                    Hurt(hunter, ImpactPoint, 6f);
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
            safeTimer = 2f;
            Health--;
            HunterHit = true;
        }

        /// <summary>After a third hit the hunter comes to at the camp and the beat carries on.</summary>
        public void Recover()
        {
            Health = HunterHealth;
            safeTimer = 5f;
            hammerTimer = 0f;
        }
    }
}
