using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using DarkMarsh;
using UnityEngine;

/// <summary>Scripted swimmers against the crocodile: is the water dangerous, and does each way out of it work?</summary>
static class Swimmers
{
    const float Dt = 1f / 60f;
    const int Tries = 16;

    /// <summary>Straight from the start to the camp, across the crocodile's first pool.</summary>
    static readonly Vector3[] Crossing = { new Vector3(20f, 0f, -52f), new Vector3(26f, 0f, -40f), new Vector3(24f, 0f, -28f), MarshMap.Camp + new Vector3(-2.4f, 0f, -12f) };

    sealed class Swimmer
    {
        public readonly Story Story = new Story();
        public readonly HunterMotion Motion = new HunterMotion();
        public readonly List<string> Log = new List<string>();
        public readonly CrocodileBody Body;
        public float Time;
        public int Hits, Lunges, Aground;
        readonly CrocodileModel model = new CrocodileModel();
        readonly Archery bow = new Archery();
        Crocodile.Mood was;

        public Crocodile Beast => Story.Crocodile;

        public Swimmer(float wait)
        {
            bow.Include(Body = new CrocodileBody(model, Beast));
            Motion.PlaceAt(MarshMap.Start);
            for (float t = 0f; t < wait; t += Dt) Step(Vector3.zero);
            Log.Clear();
            Time = 0f;
        }

        public void Step(Vector3 wish, bool run = false, bool draw = false, Vector3? target = null)
        {
            Time += Dt;
            Motion.Held = Beast.Grip;
            Motion.Tick(Dt, Time, wish, run, Story.Ring, bow.Aiming, Mathf.Atan2(bow.Launch.x, bow.Launch.z) * Mathf.Rad2Deg);
            Motion.Position = Story.KeepOut(Motion.Position);
            Story.Tick(Dt, Motion.Presence);
            if (Beast.Lunged) Lunges++;
            if (Beast.Stuck) Aground++;
            if (Story.HunterHit)
            {
                Hits++;
                Log.Add($"{Time,6:0.0}s  bitten, health {Story.Health}");
                Motion.Knock(Story.ImpactPoint);
                if (Story.Health <= 0) { Story.Recover(); Motion.PlaceAt(MarshMap.Camp + new Vector3(-2.4f, 0f, -1f)); }
            }
            model.Apply(Beast.Pose);
            Body.Place(Beast.Root, Beast.Yaw, true);
            Vector3 chest = Motion.Position + Vector3.up * 1.55f, look = target.HasValue ? (target.Value - chest).normalized : Vector3.forward;
            bow.Tick(Dt, Motion.Position, draw, false, Motion.Pose.Swim < 0.3f && Motion.Pose.Stagger < 0.5f, chest - look * 2f, look, Story);
            foreach (Strike strike in bow.Strikes) Log.Add($"{Time,6:0.0}s  arrow: {strike.What}, crocodile health {Beast.Health:0.0}");
            if (Beast.Now != was) Log.Add($"{Time,6:0.0}s  {was = Beast.Now}, {Gaze.Flat(Beast.Position, Motion.Position):0.0} m away in {MarshMap.DepthAt(Beast.Position):0.0} m of water, hunter in {Motion.Depth:0.0} m");
            bool mayBeShallow = Beast.Now == Crocodile.Mood.Aground || Beast.Now == Crocodile.Mood.Lunge || Beast.Now == Crocodile.Mood.Hold || Beast.Dead;
            if (!mayBeShallow && MarshMap.DepthAt(Beast.Position) < 0.45f) throw new Exception($"The crocodile walked ashore at {Beast.Position} while in {Beast.Now}");
        }
    }

    static Vector3 Way(Vector3 from, Vector3 to) { Vector3 d = to - from; d.y = 0f; return d.normalized; }

    static Vector3 Aside(Crocodile beast) => Vector3.Cross(Vector3.up, Gaze.Forward(beast.Yaw));

    static Swimmer Cross(string kind, float wait)
    {
        var s = new Swimmer(wait);
        for (int next = 0; next < Crossing.Length && s.Time < 120f;)
        {
            if (Gaze.Flat(s.Motion.Position, Crossing[next]) < 2f) { next++; continue; }
            Crocodile beast = s.Beast;
            Vector3 wish = Way(s.Motion.Position, Crossing[next]);
            bool run = kind == "sprint", coming = beast.Now == Crocodile.Mood.Coil && beast.Pose.Coil > 0.35f;
            // A quarter of a second after the first sign, which is a quick but human reaction.
            if (kind == "dive" && coming && !s.Motion.Diving) s.Motion.ToggleDive();
            if (kind == "dive" && s.Motion.Diving && !beast.Hunting) s.Motion.ToggleDive();
            if (kind == "sidestep" && (coming || beast.Now == Crocodile.Mood.Lunge)) { run = true; wish = Aside(beast); }
            s.Step(wish, run);
        }
        return s;
    }

    /// <summary>Stands in the shallows, splashes, steps aside from the lunge and shoots into the open mouth.</summary>
    static Swimmer Hunt(float wait)
    {
        var s = new Swimmer(wait);
        var stand = new Vector3(8.5f, 0f, -64.5f);
        float drawn = 0f;
        while (s.Time < 150f && !s.Beast.Dead)
        {
            Crocodile beast = s.Beast;
            if (beast.Now == Crocodile.Mood.Aground)
            {
                drawn += Dt;
                if (drawn > 1.42f) drawn = 0f;
                s.Step(Gaze.Flat(beast.Jaws, s.Motion.Position) < 4.5f ? Way(beast.Jaws, s.Motion.Position) : Vector3.zero, false, drawn < 0.95f, s.Body.Centre(WeakPoint.Throat));
                continue;
            }
            drawn = 0f;
            if (beast.Now == Crocodile.Mood.Lunge || beast.Now == Crocodile.Mood.Coil && beast.Pose.Coil > 0.7f) { s.Step(Aside(beast), true); continue; }
            if (beast.Now == Crocodile.Mood.Drift) beast.Hear(stand + new Vector3(4f, 0f, 0f));
            // Running on the spot in the shallows is what calls it over.
            s.Step(Gaze.Flat(s.Motion.Position, stand) > 1.2f ? Way(s.Motion.Position, stand) : Gaze.Forward(s.Time * 140f), beast.Now == Crocodile.Mood.Drift);
        }
        return s;
    }

    public static int Run(string[] names)
    {
        MarshMap.PushOut(Vector3.zero, 1f);
        int wrong = 0;
        void Must(bool fine, string rule) { Console.WriteLine($"  {(fine ? "ok   " : "WRONG")} {rule}"); if (!fine) wrong++; }
        foreach (string kind in names.Length > 0 ? names : new[] { "calm", "sprint", "sidestep", "dive", "hunt" })
        {
            bool hunt = kind == "hunt";
            var all = new Swimmer[hunt ? 6 : Tries];
            Parallel.For(0, all.Length, i => all[i] = hunt ? Hunt(5f + i * 9f) : Cross(kind, 3f + i * 7f));
            int hurt = all.Count(s => s.Hits > 0), met = all.Count(s => s.Lunges > 0);
            Console.WriteLine($"{kind}: {all.Length} tries, lunged at in {met}, bitten in {hurt}, {all.Average(s => s.Hits):0.00} bites and {all.Average(s => s.Time):0} s on average");
            if (names.Length > 0) foreach (string line in all.OrderByDescending(s => s.Lunges).First().Log) Console.WriteLine(line);
            if (kind == "calm") Must(hurt * 10 >= all.Length * 3 && all.All(s => s.Hits < Story.HunterHealth), "a careless swim across is often punished, never fatal by itself");
            if (kind == "dive") Must(hurt == 0 && met > 0, "a dive always gets under the lunge");
            if (kind == "sidestep" || kind == "sprint") Must(hurt * 2 < Math.Max(1, met), "it works more often than not");
            if (hunt) Must(all.All(s => s.Beast.Dead), "led into the shallows, it can be killed with the bow");
        }
        return wrong;
    }
}
