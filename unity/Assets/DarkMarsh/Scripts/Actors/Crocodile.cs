using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// The giant crocodile. It owns the deep water and hunts by what it feels there, never by sight, so light and reeds mean
    /// nothing to it. Its lunge passes over a diver, and carries it aground if the water behind its prey is shallow. Aground
    /// is the only place an arrow can hurt it.
    /// </summary>
    public sealed class Crocodile
    {
        public enum Mood { Drift, Stalk, Coil, Lunge, Hold, Slip, Aground, Dead }

        public const float FullHealth = 5f, Length = 7.4f;
        /// <summary>Faster than a calm swimmer and a diver, slower than a sprint stroke.</summary>
        public const float DriftSpeed = 1.1f, StalkSpeed = 2.4f, LungeSpeed = 9f, SlipSpeed = 3.2f;
        /// <summary>The water goes tight for this long before it comes. That is the time there is to dive or get out.</summary>
        public const float CoilTime = 1.2f, LungeTime = 0.95f, HoldTime = 1.4f, AgroundTime = 5f;
        /// <summary>It never swims in less than the first, never goes for anyone in less than the second, and sticks in the third.</summary>
        public const float SwimWater = 1.1f, PreyWater = 0.3f, StickWater = 0.5f;
        const float LungeRange = 7.5f, JawReach = 2.9f, Bite = 1.15f, LoseTime = 4f;

        /// <summary>Its two pools: beside the start, and the lake past the camp. It turns up in whichever the hunter is near.</summary>
        static readonly Vector3[][] Pools =
        {
            new[] { new Vector3(24f, 0f, -64f), new Vector3(26f, 0f, -48f), new Vector3(20f, 0f, -36f), new Vector3(27f, 0f, -55f) },
            new[] { new Vector3(50f, 0f, 0f), new Vector3(40f, 0f, 12f), new Vector3(56f, 0f, 24f), new Vector3(58f, 0f, 8f) },
        };

        public Mood Now { get; private set; }
        public Vector3 Position = Pools[0][0];
        public float Yaw;
        public CrocodileModel.Pose Pose;
        public float Health { get; private set; } = FullHealth;
        /// <summary>0 to 1: how sure it is that something is in the water with it.</summary>
        public float Sense { get; private set; }
        public Vector3 LastFelt { get; private set; }

        /// <summary>One-frame events.</summary>
        public bool Bit, Snapped, Coiled, Lunged, Stuck, Freed, Died, Woke;

        public bool Hunting => Now == Mood.Stalk || Now == Mood.Coil || Now == Mood.Lunge || Now == Mood.Hold;
        /// <summary>Seconds its eyes stay lit after it takes a sprite that hangs low over the pool.</summary>
        public float EyesLit { get; private set; }
        public bool Dead => Now == Mood.Dead;
        /// <summary>Its mouth is open and it cannot close the distance.</summary>
        public bool Open => Now == Mood.Aground;
        public Vector3 Jaws => Position + Gaze.Forward(Yaw) * JawReach;
        /// <summary>Where it holds the hunter, while it does.</summary>
        public Vector3? Grip => Now == Mood.Hold ? Jaws : (Vector3?)null;
        /// <summary>The middle of the body, in the world.</summary>
        public Vector3 Root => new Vector3(Position.x, height, Position.z);

        int pool, next;
        float timer, unfelt, noise, snap, away, height = -0.3f;
        Vector3 noisePoint;

        void Enter(Mood mood)
        {
            Now = mood;
            timer = 0f;
        }

        /// <summary>Takes a sprite that hangs low over the pool. Its eyes stay lit for a minute.</summary>
        public bool TakeSprite(Vector3 at)
        {
            if (Dead || Gaze.Flat(Position, at) > 8f || MarshMap.DepthAt(at) < PreyWater) return false;
            EyesLit = 60f;
            return true;
        }

        /// <summary>A splash worth a look, such as an arrow. This is how it is led to the shallows.</summary>
        public void Hear(Vector3 point, float within = 30f)
        {
            if (Now != Mood.Drift || MarshMap.DepthAt(point) < 0.1f || Gaze.Flat(point, Position) > within) return;
            noisePoint = point;
            noise = 9f;
        }

        public void Wound(float force)
        {
            if (!Open) return;
            Pose.Flinch = 1f;
            Health = Mathf.Max(0f, Health - force);
            if (Health >= 0.05f) return;
            Health = 0f;
            Died = true;
            Enter(Mood.Dead);
        }

        /// <summary>Lets go and loses interest, after the hunter has been knocked out.</summary>
        public void Calm()
        {
            if (Dead) return;
            Sense = noise = 0f;
            if (Now != Mood.Aground) Enter(Mood.Slip);
        }

        /// <param name="spared">The hunter was hurt a moment ago, so it holds back.</param>
        public void Tick(float dt, in Presence hunter, bool spared)
        {
            Bit = Snapped = Coiled = Lunged = Stuck = Freed = Woke = Died = false;
            EyesLit = Mathf.Max(0f, EyesLit - dt);
            timer += dt;
            Pose.Time += dt;
            Pose.Flinch = Mathf.MoveTowards(Pose.Flinch, 0f, dt * 2.5f);
            float range = Gaze.Flat(Position, hunter.Position), speed = 0f, level = -0.3f, jaw = 0f, pitch = 0f;
            bool felt = !Dead && range < hunter.Stir * (Hunting ? 1.3f : 1f);
            if (felt) { LastFelt = hunter.Position; unfelt = 0f; }
            else unfelt += dt;
            // Certain in about a second from a sprint stroke close by, and in several from a calm swimmer at the edge of its reach.
            float strength = felt ? Mathf.Clamp01(1.2f - range / Mathf.Max(1f, hunter.Stir)) : 0f;
            Sense = Mathf.Clamp01(Sense + dt * (felt ? Mathf.Lerp(0.16f, 1f, strength) * (hunter.Loud ? 1.6f : 1f) : -0.25f));
            bool prey = hunter.Stir > 0f && MarshMap.DepthAt(hunter.Position) > PreyWater;

            switch (Now)
            {
                case Mood.Drift:
                    noise = Mathf.Max(0f, noise - dt);
                    if (Sense >= 1f && !spared) { Woke = true; noise = 0f; Enter(Mood.Stalk); break; }
                    if (Sense > 0.35f && noise <= 0f)
                    {
                        // Half sure. It stops, and turns that way.
                        Turn(Gaze.YawTo(Position, LastFelt), 35f * dt);
                        break;
                    }
                    if (noise > 0f)
                    {
                        if (Gaze.Flat(Jaws, noisePoint) > 1.5f) speed = Swim(noisePoint, StalkSpeed, 70f, dt);
                        break;
                    }
                    speed = Swim(Pools[pool][next], DriftSpeed, 30f, dt);
                    if (Gaze.Flat(Position, Pools[pool][next]) < 3f || timer > 40f) { next = (next + 1) % Pools[pool].Length; timer = 0f; }
                    ChangePool(dt, hunter.Position, range);
                    break;

                case Mood.Stalk:
                    level = -1.05f;
                    if (unfelt > LoseTime) { Sense = 0.3f; Enter(Mood.Drift); break; }
                    float ahead = Gaze.YawTo(Position, LastFelt);
                    if (felt && prey && !spared && range < LungeRange && Mathf.Abs(Mathf.DeltaAngle(Yaw, ahead)) < 25f) { Coiled = true; Enter(Mood.Coil); break; }
                    // Out of reach it waits at the edge with its eyes up.
                    if (range > 5.5f || prey) speed = range > 4.8f ? Swim(LastFelt, StalkSpeed, 80f, dt) : 0f;
                    // Too close to strike, it eases back for room.
                    if (range < 4.2f) Back(1.2f * dt);
                    if (speed < 0.3f) { Turn(ahead, 60f * dt); level = -0.3f; }
                    if (timer > 25f) Enter(Mood.Slip);
                    break;

                case Mood.Coil:
                    level = -0.85f;
                    // It has made up its mind before it moves, so a late sidestep works.
                    if (timer < CoilTime * 0.5f) Turn(Gaze.YawTo(Position, LastFelt), 110f * dt);
                    if (timer >= CoilTime) { Lunged = true; Enter(Mood.Lunge); }
                    break;

                case Mood.Lunge:
                    level = 0.05f;
                    pitch = -13f;
                    jaw = 1f;
                    speed = LungeSpeed;
                    Vector3 to = Position + Gaze.Forward(Yaw) * LungeSpeed * dt, clear = MarshMap.PushOut(new Vector3(to.x, 0f, to.z), 0.8f);
                    bool blocked = Gaze.Flat(to, clear) > 0.01f;
                    Position = clear;
                    // Anyone fully under is below its jaws.
                    bool under = hunter.Position.y < -MarshMap.SwimDepth - 0.4f;
                    if (!spared && !under && prey && Gaze.Flat(Jaws, hunter.Position) < Bite) { Bit = Snapped = true; Enter(Mood.Hold); break; }
                    if (MarshMap.DepthAt(Position + Gaze.Forward(Yaw) * 0.6f) < StickWater) { Stuck = true; Enter(Mood.Aground); break; }
                    if (timer > LungeTime || blocked) { Snapped = true; Enter(Mood.Slip); }
                    break;

                case Mood.Hold:
                    level = -0.7f;
                    jaw = 0.25f;
                    speed = 3f;
                    Back(3f * dt);
                    if (timer > HoldTime) Enter(Mood.Slip);
                    break;

                case Mood.Aground:
                    jaw = 0.75f + 0.25f * Mathf.Sin(Pose.Time * 5f);
                    level = 0f;
                    snap = Mathf.Max(0f, snap - dt);
                    // Still deadly from the front.
                    if (snap <= 0f && !spared && Gaze.Flat(Jaws, hunter.Position) < 1.7f) { Bit = Snapped = true; snap = 1.3f; }
                    if (timer < AgroundTime) break;
                    speed = 1.6f;
                    Back(1.6f * dt);
                    if (MarshMap.DepthAt(Position) >= SwimWater) { Freed = true; Enter(Mood.Slip); }
                    break;

                case Mood.Slip:
                    level = -1.05f;
                    Sense = 0f;
                    speed = Swim(Farthest(hunter.Position), SlipSpeed, 90f, dt);
                    if (timer > 8f) Enter(Mood.Drift);
                    break;

                case Mood.Dead:
                    jaw = 0.55f;
                    Pose.Dead = Mathf.MoveTowards(Pose.Dead, 1f, dt / 2.5f);
                    break;
            }

            // Its belly rests on the bottom wherever there is not enough water to float.
            float rest = Mathf.Max(level, MarshMap.Height(Position.x, Position.z) + 0.4f);
            height = Mathf.Lerp(height, rest, 1f - Mathf.Exp(-dt * (Now == Mood.Lunge ? 14f : 2.5f)));
            Pose.Jaw = Mathf.MoveTowards(Pose.Jaw, jaw, dt * (jaw > Pose.Jaw ? 5f : 12f));
            Pose.Pitch = Mathf.MoveTowards(Pose.Pitch, Open ? -4f : pitch, dt * 90f);
            Pose.Roll = Now == Mood.Hold ? Pose.Roll + 400f * dt : Mathf.MoveTowardsAngle(Pose.Roll, 0f, 300f * dt);
            Pose.Coil = Mathf.MoveTowards(Pose.Coil, Now == Mood.Coil ? 1f : 0f, dt * (Now == Mood.Coil ? 1.4f : 6f));
            Pose.Thrash = Mathf.MoveTowards(Pose.Thrash, Open ? 1f : 0f, dt * 3f);
            Pose.Effort = Mathf.MoveTowards(Pose.Effort, Mathf.Clamp01(speed / 4f), dt * 2f);
            Pose.Stride += dt * (0.9f + Mathf.Min(speed, 5f) * 1.9f) * (Dead ? 0f : 1f);
        }

        /// <summary>Keeps the hunter out of its trunk while that is at the surface. A diver passes under it, and the head can always reach.</summary>
        public Vector3 KeepOut(Vector3 hunter)
        {
            const float radius = 0.95f;
            if (Now == Mood.Hold || Now == Mood.Lunge || height < -0.6f || hunter.y < -MarshMap.SwimDepth - 0.4f) return hunter;
            Vector3 way = Gaze.Forward(Yaw);
            float along = Mathf.Clamp((hunter.x - Position.x) * way.x + (hunter.z - Position.z) * way.z, -2.2f, 1.4f);
            Vector3 centre = Position + way * along;
            float distance = Gaze.Flat(hunter, centre);
            if (distance >= radius || distance < 0.001f) return hunter;
            return new Vector3(centre.x + (hunter.x - centre.x) / distance * radius, hunter.y, centre.z + (hunter.z - centre.z) / distance * radius);
        }

        void Turn(float to, float most) => Yaw = Mathf.MoveTowardsAngle(Yaw, to, most);

        /// <summary>Slides straight back the way it came, toward water that floats it.</summary>
        void Back(float distance)
        {
            Vector3 step = Position - Gaze.Forward(Yaw) * distance;
            if (MarshMap.DepthAt(step) >= Mathf.Min(SwimWater, MarshMap.DepthAt(Position) - 0.02f)) Position = MarshMap.PushOut(new Vector3(step.x, 0f, step.z), 0.8f);
            else Turn(Gaze.YawTo(Position, Farthest(Position)) + 180f, 40f * distance);
        }

        /// <summary>Heads for a point, feeling its way round shallows. Returns the speed it managed.</summary>
        float Swim(Vector3 goal, float speed, float turn, float dt)
        {
            float want = Gaze.YawTo(Position, goal), best = want;
            for (int i = 0; i < 13; i++)
            {
                float side = (i + 1) / 2 * 15f * (i % 2 == 0 ? 1f : -1f);
                if (!Deep(Position + Gaze.Forward(want + side) * 2f) || !Deep(Position + Gaze.Forward(want + side) * 4f)) continue;
                best = want + side;
                break;
            }
            Turn(best, turn * dt);
            // Slower through a tight turn, so it never swings its body across dry land.
            float pace = speed * Mathf.Lerp(1f, 0.25f, Mathf.Abs(Mathf.DeltaAngle(Yaw, best)) / 90f);
            Vector3 step = Position + Gaze.Forward(Yaw) * pace * dt;
            if (!Deep(step) && MarshMap.DepthAt(step) < MarshMap.DepthAt(Position)) return 0f;
            Position = MarshMap.PushOut(new Vector3(step.x, 0f, step.z), 0.8f);
            return pace;
        }

        static bool Deep(Vector3 point) => MarshMap.DepthAt(point) >= SwimWater;

        Vector3 Farthest(Vector3 from)
        {
            Vector3 best = Pools[pool][0];
            foreach (Vector3 stop in Pools[pool]) if (Gaze.Flat(stop, from) > Gaze.Flat(best, from)) best = stop;
            return best;
        }

        /// <summary>It moves between pools only while it is far out of sight.</summary>
        void ChangePool(float dt, Vector3 hunter, float range)
        {
            int other = 1 - pool;
            Vector3 there = Pools[other][0];
            foreach (Vector3 stop in Pools[other]) if (Gaze.Flat(stop, hunter) > Gaze.Flat(there, hunter)) there = stop;
            float here = float.MaxValue, near = float.MaxValue;
            foreach (Vector3 stop in Pools[pool]) here = Mathf.Min(here, Gaze.Flat(stop, hunter));
            foreach (Vector3 stop in Pools[other]) near = Mathf.Min(near, Gaze.Flat(stop, hunter));
            away = range > 32f && near < here && Gaze.Flat(there, hunter) > 32f ? away + dt : 0f;
            if (away < 6f) return;
            away = 0f;
            pool = other;
            next = 0;
            Position = there;
        }
    }

    /// <summary>What an arrow can hit on the crocodile. The open mouth is the one soft place.</summary>
    public sealed class CrocodileBody : HitBody
    {
        readonly Crocodile crocodile;

        public CrocodileBody(CrocodileModel model, Crocodile crocodile) : base(model, 1f, 5.5f)
        {
            this.crocodile = crocodile;
            Add(model.Head, P(0f, -0.08f, 0.1f), P(0f, -0.1f, 1.35f), 0.34f, WeakPoint.Throat);
            Add(model.Head, P(0f, 0.12f, 0f), P(0f, 0.06f, 1.6f), 0.26f);
            Add(model.Jaw, P(0f, -0.1f, 0.2f), P(0f, -0.06f, 1.5f), 0.2f);
            Add(model.Body, P(0f, 0f, -1.3f), P(0f, 0f, 1.2f), 0.62f);
            foreach (Part part in model.Tail) Add(part, Vector3.zero, P(0f, 0f, -0.8f), 0.3f);
        }

        public override Struck Shell => Struck.Timber;
        public override bool CanWound(WeakPoint weak) => crocodile.Open;
        public override void Wound(WeakPoint weak, float force) => crocodile.Wound(force);
    }
}
