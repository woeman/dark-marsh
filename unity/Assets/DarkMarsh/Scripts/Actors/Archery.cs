using System.Collections.Generic;
using UnityEngine;

namespace DarkMarsh
{
    public enum WeakPoint { Throat, Cage, Pipes }

    public enum Struck { Ground, Water, Timber, Armour, WeakPoint, King }

    public struct Strike { public Struck What; public Vector3 Point, Direction; }

    public sealed class Arrow
    {
        public Vector3 Tip, Velocity, Direction;
        public bool Flying = true, Wet;
        public float Age, Force;
        /// <summary>The machine and part it is stuck in, if any, and where on that part.</summary>
        public HitBody Target;
        public Part Part;
        public Vector3 LocalTip, LocalDirection;
    }

    /// <summary>Drawing, loosing and following arrows. Plain logic: the scene only draws what it finds here.</summary>
    public sealed class Archery
    {
        public const float FullSpeed = 50f, DrawTime = 0.85f, Gravity = 9.81f, LeastDraw = 0.25f;
        const float Step = 0.12f, PickUpReach = 1.9f;
        const int MostArrows = 28;

        public readonly List<Arrow> Arrows = new List<Arrow>();
        public readonly List<Strike> Strikes = new List<Strike>();
        public int Quiver { get; private set; } = HunterModel.QuiverSize;
        public float Draw { get; private set; }
        /// <summary>Stays true for a moment after a shot, so the view does not jump between arrows.</summary>
        public bool Aiming { get; private set; }
        public bool ArrowReady => Aiming && Quiver > 0 && reload <= 0f;
        /// <summary>The way a fully drawn arrow would leave to land on the crosshair.</summary>
        public Vector3 Launch { get; private set; } = Vector3.forward;
        /// <summary>The weak point under the crosshair.</summary>
        public WeakPoint? Marked { get; private set; }

        /// <summary>One-frame events.</summary>
        public bool Loosed, DrawBegan, PickedUp;

        readonly List<HitBody> targets;
        float reload, linger, restock;
        bool armed, holding;

        public Archery(params HitBody[] targets) => this.targets = new List<HitBody>(targets);

        public void Include(HitBody target) => targets.Add(target);

        HitBody HitAt(Vector3 point, out Part part, out WeakPoint? weak)
        {
            foreach (HitBody target in targets) if (target.Hit(point, out part, out weak)) return target;
            part = null;
            weak = null;
            return null;
        }

        HitBody HitAt(Vector3 point, Story story, out Part part, out WeakPoint? weak)
        {
            HitBody target = HitAt(point, out part, out weak);
            if (target != null || story == null) return target;
            foreach (HitBody sprite in story.SpriteHits) if (sprite.Hit(point, out part, out weak)) return sprite;
            part = null;
            weak = null;
            return null;
        }

        /// <param name="hold">The draw button is down. Letting go looses the arrow.</param>
        /// <param name="able">False while swimming, knocked down or unconscious.</param>
        public void Tick(float dt, Vector3 hunter, bool hold, bool cancel, bool able, Vector3 eye, Vector3 look, Story story)
        {
            Loosed = DrawBegan = PickedUp = false;
            Strikes.Clear();
            Vector3 chest = hunter + Vector3.up * 1.55f + Vector3.Cross(Vector3.up, look).normalized * 0.08f;
            Sight(chest, eye, look, story);

            reload = Mathf.Max(0f, reload - dt);
            linger = Mathf.Max(0f, linger - dt);
            // A cancelled draw needs a fresh press, so the bow does not come straight back up.
            if (!hold) { if (armed && able && Draw >= LeastDraw) Loose(chest); armed = false; Draw = 0f; }
            else if (cancel || !able) { armed = false; Draw = 0f; linger = 0f; }
            else if (!holding && Quiver > 0) armed = true;
            holding = hold;
            Aiming = able && (armed || linger > 0f);
            if (armed && reload <= 0f)
            {
                DrawBegan = Draw == 0f;
                Draw = Mathf.Min(1f, Draw + dt / DrawTime);
            }

            for (int i = Arrows.Count - 1; i >= 0; i--)
            {
                Arrow arrow = Arrows[i];
                arrow.Age += dt;
                if (arrow.Flying) Fly(arrow, dt, story);
                else if (arrow.Part != null) Follow(arrow);
                bool near = !arrow.Flying && Flat(arrow.Tip, hunter) < PickUpReach && Mathf.Abs(arrow.Tip.y - hunter.y) < 2.6f && Quiver < HunterModel.QuiverSize;
                if (near) { Quiver++; PickedUp = true; }
                if (near || arrow.Age > 7f && arrow.Flying) Arrows.RemoveAt(i);
            }

            // There are always more arrows at the camp, so nobody gets stuck without any.
            restock = Flat(hunter, MarshMap.Camp) < 6.5f && Quiver < HunterModel.QuiverSize ? restock + dt : 0f;
            if (restock > 2f) { restock = 0f; Quiver++; PickedUp = true; }
        }

        static float Flat(Vector3 a, Vector3 b) => Mathf.Sqrt((a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z));

        /// <summary>Finds what the crosshair is on and how to throw an arrow there.</summary>
        void Sight(Vector3 chest, Vector3 eye, Vector3 look, Story story)
        {
            Marked = null;
            float near = Mathf.Max(0.5f, Vector3.Dot(chest - eye, look) + 0.8f), far = near;
            for (; far < 90f; far += Step * 2f)
            {
                Vector3 point = eye + look * far;
                HitBody target = HitAt(point, story, out _, out WeakPoint? weak);
                if (target != null)
                {
                    if (weak.HasValue && target.CanWound(weak.Value)) Marked = weak;
                    break;
                }
                if (point.y < MarshMap.Floor(point) || MarshMap.Timber(point)) break;
            }
            Launch = Aim(chest, eye + look * far);
        }

        /// <summary>The flatter of the two throws that pass through a point at full speed.</summary>
        public static Vector3 Aim(Vector3 from, Vector3 to)
        {
            Vector3 flat = to - from;
            float rise = flat.y, square = FullSpeed * FullSpeed;
            flat.y = 0f;
            float run = Mathf.Max(0.01f, flat.magnitude), root = square * square - Gravity * (Gravity * run * run + 2f * rise * square);
            float slope = root < 0f ? 1f : (square - Mathf.Sqrt(root)) / (Gravity * run);
            return (flat / run + Vector3.up * slope).normalized;
        }

        void Loose(Vector3 chest)
        {
            Quiver--;
            Loosed = true;
            reload = 0.4f;
            linger = 0.9f;
            // A short draw falls short: only a full one flies where the crosshair points.
            Arrows.Add(new Arrow { Tip = chest + Launch * 0.75f, Direction = Launch, Velocity = Launch * Mathf.Lerp(12f, FullSpeed, Draw), Force = Draw >= 0.97f ? 1f : 0.5f * Draw });
            if (Arrows.Count > MostArrows) Arrows.RemoveAt(0);
        }

        void Fly(Arrow arrow, float dt, Story story)
        {
            if (arrow.Wet) arrow.Velocity *= Mathf.Exp(-dt * 5f);
            Vector3 move = arrow.Velocity * dt + Vector3.down * (0.5f * Gravity * dt * dt);
            arrow.Velocity += Vector3.down * (Gravity * dt);
            if (arrow.Velocity.sqrMagnitude > 1f) arrow.Direction = arrow.Velocity.normalized;
            int steps = Mathf.Max(1, Mathf.CeilToInt(move.magnitude / Step));
            for (int i = 0; i < steps; i++)
            {
                Vector3 before = arrow.Tip;
                arrow.Tip += move / steps;
                if (before.y > 0f && arrow.Tip.y <= 0f && !arrow.Wet) { arrow.Wet = true; Report(Struck.Water, arrow); }
                HitBody target = HitAt(arrow.Tip, story, out Part part, out WeakPoint? weak);
                if (target != null)
                {
                    if (weak.HasValue && target.CanWound(weak.Value))
                    {
                        Report(Struck.WeakPoint, arrow);
                        arrow.Flying = false;
                        arrow.Target = target;
                        arrow.Part = part;
                        Frame frame = target.FrameOf(part);
                        arrow.LocalTip = frame.LocalPoint(arrow.Tip);
                        arrow.LocalDirection = frame.LocalDirection(arrow.Direction);
                        target.Wound(weak.Value, arrow.Force);
                        return;
                    }
                    // Armour throws it back. It drops into the marsh and can be picked up again.
                    if (arrow.Force > 0f) Report(target.Shell, arrow);
                    arrow.Force = 0f;
                    arrow.Tip = before - arrow.Direction * 0.3f;
                    arrow.Velocity = arrow.Velocity * -0.08f + Vector3.up * 1.5f;
                    return;
                }
                if (story.InKing(arrow.Tip)) { Report(Struck.King, arrow); arrow.Age = 99f; return; }
                bool timber = MarshMap.Timber(arrow.Tip);
                if (!timber && arrow.Tip.y > MarshMap.Floor(arrow.Tip)) continue;
                if (timber || !arrow.Wet) Report(timber ? Struck.Timber : Struck.Ground, arrow);
                arrow.Flying = false;
                return;
            }
        }

        void Follow(Arrow arrow)
        {
            Frame frame = arrow.Target.FrameOf(arrow.Part);
            arrow.Tip = frame.Point(arrow.LocalTip);
            arrow.Direction = frame.Direction(arrow.LocalDirection);
        }

        void Report(Struck what, Arrow arrow) => Strikes.Add(new Strike { What = what, Point = arrow.Tip, Direction = arrow.Direction });
    }
}
