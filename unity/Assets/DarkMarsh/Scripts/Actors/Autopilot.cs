using UnityEngine;

namespace DarkMarsh
{
    /// <summary>
    /// Plays the Hollow by itself for someone who only wants to watch. It presses the same buttons a player has and obeys the
    /// same rules: it cannot see through trunks, never cheats an arrow and can be hurt. It never touches the scene.
    /// </summary>
    public sealed class Autopilot
    {
        /// <summary>What it is pressing. Dive and Sneak are states to be in, not presses.</summary>
        public Vector3 Wish;
        public bool Run, Sneak, Dive, Hold, Cancel;

        /// <summary>It shoots the machines. Otherwise it slips past them all unseen.</summary>
        public readonly bool Hunts;

        const float RunFrom = 12.5f, RunTo = 18f, LongestShot = 27f, LongestHold = 3.2f, PlanEvery = 0.6f, GiveCameraBack = 2.5f;
        static readonly Vector3 RampFoot = MarshMap.Camp + new Vector3(-2.4f, 0f, -9.2f), RampTop = MarshMap.Camp + new Vector3(-2.4f, 0f, -1f);
        static readonly Vector3 Lookout = MarshMap.Camp + new Vector3(-2.8f, 0f, 2.2f), StepOff = MarshMap.Camp + new Vector3(-0.4f, 0f, -5.4f);
        static readonly Vector3 SafeView = new Vector3(37f, 0f, -19f), LastView = new Vector3(48f, 0f, -21f);

        readonly Story story;
        readonly MachineBody giant;
        readonly AutomatonBody[] small;
        readonly MournerBody statue;
        readonly PathFinder paths = new PathFinder();

        HitBody mark;
        WeakPoint markWeak;
        Vector3 markWas, markSpeed, goal, post, seenAt;
        float planIn, holdTime, shotRest, yawSpeed, pitchSpeed, viewer, stuck, sidestep, lookAge = 99f, postIn, still, left, glance;
        bool fleeing, posted, sprinting, arrived, restocking;
        int quiver = HunterModel.QuiverSize, dives;
        int side = 1;

        public Autopilot(Story story, MachineBody giant, AutomatonBody[] small, MournerBody statue, bool hunts)
        {
            this.story = story;
            this.giant = giant;
            this.small = small;
            this.statue = statue;
            Hunts = hunts;
            paths.ByWater = !hunts;
        }

        bool Stalked => story.Mourner.Awake && !story.Mourner.Broken;
        bool GiantUp => story.Machine.Rise >= 1f && !story.MachineBroken;
        static bool OnDeck(Vector3 at) => at.y > 1f && Mathf.Abs(at.x - MarshMap.Camp.x) < 4.6f && Mathf.Abs(at.z - MarshMap.Camp.z) < 3.7f;
        static bool OnRamp(Vector3 at) => Mathf.Abs(at.x - RampTop.x) < 1.2f && at.z > RampFoot.z - 1f && at.z < RampTop.z;

        /// <param name="look">The person watching is turning the camera, which is theirs until they let go.</param>
        public void Tick(float dt, HunterMotion motion, Archery archery, Vector3 eye, bool look, ref float yaw, ref float pitch)
        {
            viewer = look ? GiveCameraBack : Mathf.Max(0f, viewer - dt);
            shotRest = Mathf.Max(0f, shotRest - dt);
            Vector3 me = motion.Position;
            Wish = Vector3.zero;
            Run = Sneak = Hold = Cancel = false;

            quiver = archery.Quiver;
            // The statue breathes behind the hunter before it takes them. Looking at it is the whole defence.
            glance = Stalked && (story.Mourner.Breath > 0.15f || story.Mourner.Lunging) ? 2.4f : Mathf.Max(0f, glance - dt);
            float giantAway = Gaze.Flat(me, story.MachinePosition);
            bool chased = GiantUp && story.MachineGaze.Hunting || GiantUp && story.Machine.Hammer > 0f && story.Machine.Hammer < 2f;
            fleeing = chased && giantAway < (fleeing ? RunTo : RunFrom);
            Automaton hunter = Closest(me, true, out float hunterAway);
            Crocodile beast = story.Crocodile;
            bool dart = Darting(me, out Vector3 from);
            bool pressed = fleeing || beast.Hunting && motion.Swimming && Gaze.Flat(beast.Position, me) < 24f || hunter != null && hunterAway < 4.5f || dart;

            if (!Shoot(dt, motion, archery, eye, pressed && !BlankNear(me), ref yaw, ref pitch))
            {
                Travel(dt, motion, pressed);
                if (dart) Sidestep(me, from);
                if (viewer <= 0f) Watch(dt, motion, ref yaw, ref pitch);
            }
            Swim(motion);
        }

        bool Darting(Vector3 me, out Vector3 from)
        {
            from = Vector3.zero;
            foreach (FreedSprite sprite in story.Freed)
            {
                if (sprite.Kind != SoulKind.Spiteful) continue;
                if (sprite.Phase != SpritePhase.WindingUp && sprite.Phase != SpritePhase.Striking && sprite.Phase != SpritePhase.Hunting) continue;
                if (Gaze.Flat(me, sprite.Position) > 9f) continue;
                from = sprite.Position;
                return true;
            }
            return false;
        }

        bool BlankNear(Vector3 me)
        {
            foreach (FreedSprite sprite in story.Freed)
                if (sprite.Kind == SoulKind.Blank && Gaze.Flat(me, sprite.Position) < 22f) return true;
            return false;
        }

        void Sidestep(Vector3 me, Vector3 from)
        {
            Vector3 away = me - from;
            away.y = 0f;
            Vector3 side = new Vector3(-away.z, 0f, away.x).normalized;
            Wish = (side * SideSign(from) + away.normalized * 0.35f).normalized;
            Run = true;
            Sneak = false;
        }

        static int SideSign(Vector3 from) => from.x + from.z >= 0f ? 1 : -1;

        Automaton Closest(Vector3 me, bool hunting, out float away)
        {
            Automaton best = null;
            away = 999f;
            foreach (Automaton machine in story.Automatons)
            {
                float distance = Gaze.Flat(me, machine.Position);
                if (machine.Broken || hunting && !machine.Gaze.Hunting || distance >= away) continue;
                away = distance;
                best = machine;
            }
            return best;
        }

        // ---- Where to go ----

        void Travel(float dt, HunterMotion motion, bool pressed)
        {
            Vector3 me = motion.Position;
            Vector3 want = Goal(dt, me, out bool deck, out float near);
            Automaton close = Closest(me, false, out float smallAway);
            float giantAway = GiantUp ? Gaze.Flat(me, story.MachinePosition) : 999f;
            Vector3 next;
            if (OnDeck(me) || deck && OnRamp(me))
            {
                // The camp is not part of the marsh floor, so its ramp and deck are walked by hand.
                if (deck) next = me.z < RampTop.z - 0.4f ? RampTop : Lookout;
                else next = StepOff;
                planIn = 0f;
                want = next;
                near = 0.5f;
            }
            else
            {
                if (deck) { want = RampFoot; near = 0.9f; }
                planIn -= dt;
                if (planIn <= 0f || Gaze.Flat(want, goal) > 2f)
                {
                    planIn = PlanEvery;
                    goal = want;
                    paths.Find(me, want, Danger);
                }
                next = paths.Way.Count > 0 ? paths.Next(me) : want;
                if (deck && Gaze.Flat(me, RampFoot) < 1.4f) next = RampTop;
            }
            // Once it has settled somewhere it stays, unless the place moves or stops being safe.
            left = Gaze.Flat(me, want);
            arrived = (left < near || arrived && !restocking && left < near + 2f && Danger(me) < 2f) && !pressed && !(deck && !OnDeck(me));
            if (arrived)
            {
                // Down out of sight while it waits.
                Sneak = !OnDeck(me) && (GiantUp || story.Beat == Beat.TwoGiants);
                stuck = 0f;
                return;
            }
            Vector3 way = next - me;
            way.y = 0f;
            Wish = way.normalized;

            bool inWater = motion.Swimming || motion.Diving;
            bool nearby = smallAway < 20f || giantAway < 34f || story.KingGaze.Open;
            // Running is heard within 7 metres, and nobody runs at a light.
            bool quiet = smallAway > 11f && giantAway > 20f && !story.Watched;
            bool followed = Stalked && Gaze.Flat(me, story.Mourner.Position) < 16f && !story.Watched;
            Run = pressed || story.Hunted || followed && !inWater && smallAway > 9f || !inWater && !nearby && Gaze.Flat(me, want) > 14f;
            Sneak = !Run && nearby && !inWater && (close != null && smallAway < 20f && close.Gaze.Open || giantAway < 34f || story.Watched);
            if (inWater)
            {
                // Sprints while there is breath to spare, and stops before it runs out.
                sprinting = motion.Breath > (sprinting ? 0.35f : pressed ? 0.6f : 0.95f);
                Run = sprinting && (quiet || pressed) && !motion.Diving && (Hunts || dives >= 2 || pressed);
            }

            // A trunk or a root in the way: step round it.
            stuck = motion.Speed < 0.4f || motion.Pose.Stagger > 0f ? stuck + dt : 0f;
            if (stuck > 1.2f) { stuck = 0f; sidestep = 0.7f; side = -side; planIn = 0f; }
            sidestep -= dt;
            if (sidestep > 0f) Wish = (Wish * 0.3f + new Vector3(Wish.z, 0f, -Wish.x) * side).normalized;
        }

        /// <param name="near">How close counts as there.</param>
        Vector3 Goal(float dt, Vector3 me, out bool deck, out float near)
        {
            deck = false;
            near = 1.2f;
            switch (story.Beat)
            {
                case Beat.SettingOut:
                    near = 0f;
                    return MarshMap.TracksEnd * 1.05f;
                case Beat.TheEdge:
                    deck = true;
                    return Lookout;
                case Beat.TheMarshFloorMoves:
                    if (story.Machine.Rise < 1f || story.MachineBroken) { deck = story.Machine.Rise < 1f; return deck ? Lookout : SafeView; }
                    if (!Hunts) return MarshMap.WayOut;
                    Vector3? arrows = Restock(me);
                    if (arrows.HasValue) near = 0.8f;
                    return arrows ?? Post(dt, me);
                case Beat.TheHillOpensItsEye:
                    near = 2.5f;
                    return Hunts ? SafeView : LastView;
                case Beat.TwoGiants:
                    if (story.MachineBroken || story.BeatTime > 16f) return MarshMap.WayOut;
                    near = 2.5f;
                    return LastView;
                default:
                    // Stands at the way out and watches the King leave.
                    near = 3f;
                    return MarshMap.WayOut;
            }
        }

        /// <summary>The side of the camp furthest from trouble, when there are too few arrows left to finish the giant.</summary>
        Vector3? Restock(Vector3 me)
        {
            float need = 0f;
            foreach (float weak in story.Weak) need += weak;
            restocking = quiver < (restocking ? HunterModel.QuiverSize : Mathf.Min(3f, need));
            if (!restocking) return null;
            Vector3 best = MarshMap.Camp + new Vector3(0f, 0f, -5.4f);
            float least = float.MaxValue;
            for (int i = 0; i < 12; i++)
            {
                Vector3 at = MarshMap.Camp + Gaze.Forward(i * 30f) * 5.4f;
                if ((MarshMap.PushOut(at, 0.4f) - at).sqrMagnitude > 0.0001f) continue;
                float cost = Danger(at) * 6f + Gaze.Flat(me, at);
                if (cost >= least) continue;
                least = cost;
                best = at;
            }
            return best;
        }

        /// <summary>Somewhere round the giant with a shot at a weak point that still needs breaking.</summary>
        Vector3 Post(float dt, Vector3 me)
        {
            postIn -= dt;
            if (postIn > 0f && posted) return post;
            postIn = 0.9f;
            float best = float.MaxValue;
            // Its back is out of reach while it follows, so it has to lose the hunter first.
            bool hide = story.Health < 2 || story.MachineGaze.Hunting && story.Broken(WeakPoint.Throat) && story.Broken(WeakPoint.Cage);
            posted = false;
            for (int ring = 0; ring < 4; ring++)
                for (int step = 0; step < 16; step++)
                {
                    float away = 14f + ring * 4f + (hide ? 10f : 0f);
                    Vector3 at = story.MachinePosition + Gaze.Forward(step * 22.5f) * away;
                    at.y = 0f;
                    if (FogRing.Rest.Inside(at) < 8f || MarshMap.DepthAt(at) > 0.8f || (MarshMap.PushOut(at, 0.4f) - at).sqrMagnitude > 0.0001f) continue;
                    float score = Gaze.Flat(me, at) + (story.MachineGaze.Covers(at) ? hide ? 60f : 12f : 0f) + Danger(at) * 2f;
                    foreach (Automaton machine in story.Automatons) if (!machine.Broken && Gaze.Flat(machine.Position, at) < 10f) score += 25f;
                    // The way there should not lead past its feet.
                    if (Gaze.Flat((me + at) * 0.5f, story.MachinePosition) < 11f) score += 20f;
                    if (score >= best || !hide && !AnyShot(at)) continue;
                    best = score;
                    post = at;
                    posted = true;
                }
            if (!posted) post = SafeView;
            return post;
        }

        /// <summary>What a metre of marsh costs because of what can see it or reach it.</summary>
        float Danger(Vector3 point)
        {
            float cost = 0f;
            foreach (Gaze gaze in story.Gazes)
            {
                if (!gaze.Open) continue;
                float away = Gaze.Flat(gaze.Eye, point);
                if (away > gaze.Range + 2f || away < gaze.Near) continue;
                float off = Mathf.Abs(Mathf.DeltaAngle(gaze.Yaw, Gaze.YawTo(gaze.Eye, point)));
                // Lights swing about, so the edge of one is no safer than the middle, and beside it is not safe for long.
                if (off < gaze.HalfAngle + 26f && gaze.Reach(Gaze.YawTo(gaze.Eye, point)) >= away) cost += off < gaze.HalfAngle + 6f ? 7f : 3f;
            }
            foreach (Automaton machine in story.Automatons)
            {
                if (machine.Broken) continue;
                float away = Gaze.Flat(machine.Position, point);
                // A rising sprite holds their eyes, so walking past them is cheap.
                if (away < 9f) cost += Mathf.Lerp(machine.Gaze.Open ? 7f : 1.5f, 0f, (away - 3f) / 6f);
            }
            foreach (FreedSprite sprite in story.Freed)
            {
                if (sprite.Kind == SoulKind.Rising || sprite.Phase == SpritePhase.Bursting || sprite.Phase == SpritePhase.Fading) continue;
                float away = Gaze.Flat(sprite.Position, point);
                if (away < 10f) cost += Mathf.Lerp(sprite.Kind == SoulKind.Spiteful ? 9f : 6f, 0f, away / 10f);
            }
            if (!story.Crocodile.Dead && MarshMap.DepthAt(point) > Crocodile.PreyWater)
            {
                // The crocodile feels a swimmer from far off, and only the shallows stop it.
                cost += Mathf.Lerp(4f, 0f, (Gaze.Flat(story.Crocodile.Position, point) - 7f) / 9f);
            }
            if (story.Machine.Rise > 0f && !story.MachineBroken) cost += Mathf.Lerp(10f, 0f, (Gaze.Flat(story.MachinePosition, point) - 7f) / 8f);
            if (story.King.Rise > 0f)
            {
                Vector3 front = story.KingPosition + Gaze.Forward(story.KingYaw) * KingModel.StrikeReach;
                cost += Mathf.Lerp(20f, 0f, (Gaze.Flat(front, point) - 7f) / 9f) + Mathf.Lerp(12f, 0f, (Gaze.Flat(story.KingPosition, point) - 14f) / 10f);
            }
            if (story.Beat != Beat.SettingOut && story.Beat != Beat.TheWayOut) cost += Mathf.Lerp(12f, 0f, FogRing.Rest.Inside(point) / 4f);
            return cost;
        }

        /// <summary>Goes under when something could see it, or when a machine is near and there is a full breath.</summary>
        void Swim(HunterMotion motion)
        {
            // Its lunge passes over a diver, so the time to go under is when it coils.
            Crocodile beast = story.Crocodile;
            bool coming = (beast.Now == Crocodile.Mood.Coil || beast.Now == Crocodile.Mood.Lunge) && Gaze.Flat(beast.Position, motion.Position) < 14f;
            if (motion.Diving) { Dive = motion.Breath > 0.06f && (coming || motion.Breath > 0.45f || Lit(motion.Position)); return; }
            Dive = false;
            if (motion.Depth < HunterMotion.DiveWater + (coming ? 0f : 0.1f) || motion.Winded) return;
            if (coming) { Dive = true; return; }
            // Keeps its breath for the lunge.
            if (beast.Hunting || motion.Breath < 0.6f) return;
            Closest(motion.Position, false, out float away);
            bool sprite = Darting(motion.Position, out _) || BlankNear(motion.Position);
            // The one who hides also dives early on with nothing near, because it is worth seeing.
            Dive = sprite || Lit(motion.Position) || story.Hunted || (away < 24f || !Hunts && dives < 2) && motion.Breath >= 1f;
            if (Dive) dives++;
        }

        bool Lit(Vector3 point)
        {
            foreach (Gaze gaze in story.Gazes) if (gaze.Covers(point)) return true;
            return false;
        }

        // ---- The bow ----

        static Vector3 Chest(Vector3 me, Vector3 look) => me + Vector3.up * 1.55f + Vector3.Cross(Vector3.up, look).normalized * 0.08f;

        /// <summary>Picks a target, draws, follows it and lets go when the arrow would hit. False if there is nothing to shoot.</summary>
        bool Shoot(float dt, HunterMotion motion, Archery archery, Vector3 eye, bool pressed, ref float yaw, ref float pitch)
        {
            Vector3 me = motion.Position;
            bool spriteShot = BlankNear(motion.Position) || Darting(motion.Position, out _);
            bool able = (Hunts || spriteShot) && !pressed && viewer <= 0f && shotRest <= 0f && archery.Quiver > 0 && !(restocking && GiantUp && !spriteShot) && motion.Pose.Swim < 0.1f && !motion.Swimming && motion.Pose.Stagger < 0.3f && (story.Health > 1 || !GiantUp || spriteShot);
            if (!able) { Drop(archery); return false; }
            if (mark == null || !Worth(mark, markWeak, me))
            {
                if (!Pick(me)) { Drop(archery); return false; }
                markWas = mark.Centre(markWeak);
                markSpeed = Vector3.zero;
                holdTime = 0f;
            }
            Vector3 centre = mark.Centre(markWeak);
            if (dt > 0f) markSpeed = Vector3.Lerp(markSpeed, (centre - markWas) / dt, 1f - Mathf.Exp(-dt * 8f));
            markWas = centre;
            holdTime += dt;
            if (holdTime > LongestHold) { shotRest = 1.2f; Drop(archery); return false; }

            Vector3 look = Gaze.Forward(yaw) * Mathf.Cos(pitch * Mathf.Deg2Rad) + Vector3.down * Mathf.Sin(pitch * Mathf.Deg2Rad), chest = Chest(me, look);
            float flight = Vector3.Distance(chest, centre) / Archery.FullSpeed;
            Vector3 lead = centre + markSpeed * flight, way = lead - eye;
            // Turns the camera until the crosshair is on the point the arrow has to reach.
            float ease = 1f - Mathf.Exp(-dt * 7f), most = 170f * dt;
            float wantYaw = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, wantPitch = -Mathf.Atan2(way.y, Mathf.Sqrt(way.x * way.x + way.z * way.z)) * Mathf.Rad2Deg;
            yaw += Mathf.Clamp(Mathf.DeltaAngle(yaw, wantYaw) * ease, -most, most);
            pitch = Mathf.Clamp(pitch + Mathf.Clamp((wantPitch - pitch) * ease, -most, most), -38f, 60f);
            yawSpeed = pitchSpeed = 0f;
            lookAge = 99f;
            Sneak = !story.Hunted;
            Hold = true;
            if (archery.Draw < 1f || !WouldHit(chest, archery.Launch, mark, markWeak, markSpeed, 0.12f)) return true;
            Hold = false;
            shotRest = 0.25f;
            // Picks afresh after each arrow, since this one may have done it.
            mark = null;
            return true;
        }

        void Drop(Archery archery)
        {
            mark = null;
            // Letting go of a drawn bow would shoot it.
            Hold = Cancel = archery.Draw > 0f;
        }

        bool Worth(HitBody body, WeakPoint weak, Vector3 me)
        {
            if (!body.CanWound(weak)) return false;
            float away = Gaze.Flat(me, body.Centre(weak));
            return away < LongestShot + 3f && away > 3f;
        }

        bool Pick(Vector3 me)
        {
            mark = null;
            float best = LongestShot;
            foreach (HitBody sprite in story.SpriteHits)
            {
                if (!sprite.CanWound(WeakPoint.Cage)) continue;
                float away = Gaze.Flat(me, sprite.Centre(WeakPoint.Cage));
                // A blank heading for a cage comes before any machine.
                float rank = away - 40f;
                if (away > 24f || rank >= best || !Shot(me, sprite, WeakPoint.Cage)) continue;
                best = rank;
                mark = sprite;
                markWeak = WeakPoint.Cage;
            }
            if (mark != null) return true;
            if (!Hunts) return false;
            foreach (AutomatonBody body in small)
            {
                float away = Gaze.Flat(me, body.Machine.Position);
                // Those that are after the hunter come first, and the far ones are left alone.
                float rank = body.Machine.Gaze.Hunting ? away - 30f : away;
                if (away > 19f || rank >= best || !Shot(me, body, WeakPoint.Cage)) continue;
                best = rank;
                mark = body;
                markWeak = WeakPoint.Cage;
            }
            float behind = Gaze.Flat(me, story.Mourner.Position);
            if (Stalked && behind < 17f && behind < best && Shot(me, statue, WeakPoint.Cage)) { mark = statue; markWeak = WeakPoint.Cage; }
            if (mark != null) return true;
            if (!GiantUp || story.Beat != Beat.TheMarshFloorMoves || Gaze.Flat(me, story.MachinePosition) > LongestShot) return false;
            for (int i = 0; i < 3 && mark == null; i++)
                if (Shot(me, giant, (WeakPoint)i)) { mark = giant; markWeak = (WeakPoint)i; }
            return mark != null;
        }

        bool AnyShot(Vector3 at)
        {
            at.y = Mathf.Max(MarshMap.Height(at.x, at.z), -MarshMap.SwimDepth);
            for (int i = 0; i < 3; i++) if (Shot(at, giant, (WeakPoint)i)) return true;
            return false;
        }

        /// <summary>True if a full draw from here would reach a weak point as it stands now.</summary>
        bool Shot(Vector3 at, HitBody body, WeakPoint weak)
        {
            if (!body.CanWound(weak)) return false;
            Vector3 centre = body.Centre(weak), chest = Chest(at, centre - at);
            return WouldHit(chest, Archery.Aim(chest, centre), body, weak, Vector3.zero, 0.3f);
        }

        /// <summary>Follows an arrow that has not been shot yet, by the same rules as a real one.</summary>
        bool WouldHit(Vector3 chest, Vector3 launch, HitBody body, WeakPoint weak, Vector3 speed, float step)
        {
            Vector3 tip = chest + launch * 0.75f, velocity = launch * Archery.FullSpeed;
            float dt = step / Archery.FullSpeed;
            for (float time = 0f; time < 0.8f; time += dt)
            {
                tip += velocity * dt;
                velocity += Vector3.down * (Archery.Gravity * dt);
                // Where on the target it would be, once the target has moved on.
                if (body.Hit(tip - speed * time, out _, out WeakPoint? hit)) return hit == weak;
                if (body != giant && giant.Hit(tip, out _, out _)) return false;
                foreach (AutomatonBody other in small) if (other != body && !other.Machine.Broken && other.Hit(tip, out _, out _)) return false;
                if (body != statue && !story.Mourner.Broken && statue.Hit(tip, out _, out _)) return false;
                foreach (HitBody sprite in story.SpriteHits) if (sprite != body && sprite.Hit(tip, out _, out _)) return false;
                if (tip.y < 0f || tip.y < MarshMap.Floor(tip) || MarshMap.Timber(tip)) return false;
            }
            return false;
        }

        // ---- The camera ----

        /// <summary>Turns slowly to what matters: the giants when they do something, otherwise the way ahead.</summary>
        void Watch(float dt, HunterMotion motion, ref float yaw, ref float pitch)
        {
            Vector3 me = motion.Position;
            // A short stop on the way is not a reason to turn round.
            still = Wish == Vector3.zero ? still + dt : 0f;
            bool waiting = still > 0.8f, see = false;
            float share = 1f, height = 1.5f;
            Vector3 at = me;
            bool turning = glance > 0f && Stalked;
            if (turning) { see = true; at = story.Mourner.Position; }
            else if (story.Beat == Beat.TheHillOpensItsEye || story.Beat == Beat.TwoGiants || story.Beat == Beat.TheWayOut)
            {
                see = true;
                at = story.KingPosition;
                height = Mathf.Lerp(8f, 24f, story.King.Rise);
                share = waiting || left < 14f ? 1f : 0.6f;
            }
            else if (story.Machine.Rise > 0f && story.Machine.Rise < 1f) { see = true; at = story.MachinePosition; height = 3f + 4f * story.Machine.Rise; }
            else if (GiantUp && !fleeing && Gaze.Flat(me, story.MachinePosition) < 42f)
            {
                // Keeps the giant in the picture without losing the way ahead.
                see = true;
                at = story.MachinePosition;
                height = 6f;
                share = waiting ? 1f : 0.55f;
            }
            else
            {
                Automaton close = Closest(me, false, out float away);
                if (close != null && away < 16f) { see = true; at = close.Position; share = 0.5f; }
            }

            if (Wish != Vector3.zero)
            {
                // The way ahead, smoothed, so a small turn on the path is not a turn of the camera.
                seenAt = Vector3.Lerp(seenAt, Wish, lookAge > 50f ? 1f : 1f - Mathf.Exp(-dt * 1.2f));
                lookAge = 0f;
            }
            float toYaw = lookAge < 50f ? Mathf.Atan2(seenAt.x, seenAt.z) * Mathf.Rad2Deg : yaw, toPitch = 9f;
            if (see)
            {
                float away = Mathf.Max(3f, Gaze.Flat(me, at)), turn = Mathf.DeltaAngle(toYaw, Gaze.YawTo(me, at));
                // Nobody walks forwards while looking over their shoulder.
                if (share < 1f && Mathf.Abs(turn) > 115f) share = 0f;
                toYaw += share >= 1f ? turn : Mathf.Clamp(turn * share, -50f, 50f);
                toPitch = Mathf.Lerp(toPitch, Mathf.Clamp(-Mathf.Atan2(height - 1.8f, away) * Mathf.Rad2Deg, -24f, 14f), share);
            }
            float pull = turning ? 5f : 2f;
            float yawPush = Mathf.DeltaAngle(yaw, toYaw) * pull * pull - 2f * pull * yawSpeed;
            yawSpeed = Mathf.Clamp(yawSpeed + yawPush * dt, turning ? -200f : -95f, turning ? 200f : 95f);
            pitchSpeed += ((toPitch - pitch) * pull * pull - 2f * pull * pitchSpeed) * dt;
            yaw += yawSpeed * dt;
            pitch = Mathf.Clamp(pitch + pitchSpeed * dt, -38f, 60f);
        }
    }
}
