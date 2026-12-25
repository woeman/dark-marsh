using System;
using System.Collections.Generic;
using System.Linq;
using DarkMarsh;
using UnityEngine;

/// <summary>Scripted hunters that play the Hollow's logic from start to finish, and checks on the rules the player relies on.</summary>
static class Playtest
{
    const float Dt = 1f / 60f;

    /// <summary>A hunter with a camera, as the scene has it: 5.2 m behind, 58 degrees high, on a 16:9 screen.</summary>
    sealed class Player
    {
        public readonly Story Story = new Story();
        public readonly HunterMotion Motion = new HunterMotion();
        public readonly Archery Bow;
        public float Yaw = -20f, Time, Pitch = 8f;
        public int Hits, Falls, Shots;
        public readonly List<string> Log = new List<string>();
        readonly MachineModel giant = new MachineModel();
        readonly MachineBody giantBody;
        readonly AutomatonModel[] smalls;
        readonly AutomatonBody[] bodies;
        readonly MournerModel mourner = new MournerModel();
        readonly MournerBody mournerBody;
        float down;

        public Player()
        {
            giantBody = new MachineBody(giant) { Story = Story };
            smalls = Story.Automatons.Select(a => new AutomatonModel(a.Kind)).ToArray();
            bodies = smalls.Select((m, i) => new AutomatonBody(m, Story.Automatons[i])).ToArray();
            mournerBody = new MournerBody(mourner, Story.Mourner);
            Bow = new Archery(new HitBody[] { giantBody }.Concat(bodies).Append(mournerBody).ToArray());
            Motion.PlaceAt(MarshMap.Start);
        }

        public Vector3 Eye
        {
            get
            {
                Vector3 back = Look * -5.2f;
                return Motion.Position + Vector3.up * 1.7f + back;
            }
        }

        public Vector3 Look => Frame.At(Vector3.zero, new Vector3(Pitch, Yaw, 0f)).Z;

        public HitBody Body(int small) => bodies[small];
        public HitBody Statue => mournerBody;
        public HitBody Giant => giantBody;

        public void Note(string text) => Log.Add($"{Time,6:0.0}s  {text}");

        public void Step(Vector3 wish, bool run = false, bool sneak = false, bool draw = false)
        {
            Time += Dt;
            if (run) sneak = false;
            Motion.Tick(Dt, Time, down > 0f ? Vector3.zero : wish, run, Story.Ring, Bow.Aiming, Mathf.Atan2(Bow.Launch.x, Bow.Launch.z) * Mathf.Rad2Deg, sneak);
            Presence presence = Motion.Presence;
            presence.Hidden |= down > 0f;
            presence.View = Eye;
            presence.ViewYaw = Yaw;
            presence.ViewHalf = 44.6f;
            Story.Tick(Dt, presence);
            giant.Apply(Story.Machine);
            giantBody.Place(Story.MachineRoot, Story.MachineYaw, Story.Machine.Rise > 0f);
            for (int i = 0; i < smalls.Length; i++)
            {
                smalls[i].Apply(Story.Automatons[i].Pose);
                bodies[i].Shooter = Motion.Position;
                bodies[i].Place(Story.Automatons[i].Root, Story.Automatons[i].Yaw, true);
            }
            mourner.Apply(Story.Mourner.Pose);
            mournerBody.Shooter = Motion.Position;
            mournerBody.Place(Story.Mourner.Root, Story.Mourner.Yaw, true);
            Bow.Tick(Dt, Motion.Position, draw, false, down <= 0f && Motion.Pose.Swim < 0.3f, Eye, Look, Story);
            if (Bow.Loosed) Shots++;
            foreach (Strike strike in Bow.Strikes) if (strike.What != Struck.WeakPoint) Story.Hear(strike.Point, 16f);
            if (Story.BeatChanged) Note("beat: " + Story.Beat);
            foreach (Vector3 at in Story.Tolls) Note($"a warden tolls at {at}");
            foreach (Vector3 at in Story.Unfolds) Note($"a crawler gets up at {at}, {Gaze.Flat(at, Motion.Position):0.0} m away");
            if (Story.MachinePeered) Note($"the giant bends down, {Gaze.Flat(Story.MachinePosition, Motion.Position):0.0} m away");
            if (Story.Mourner.Startled) Note($"the statue is suddenly {Gaze.Flat(Story.Mourner.Position, Motion.Position):0.0} m away");
            if (Story.Mourner.Landed) Note("the statue takes the hunter");
            if (Story.HunterHit) { Hits++; Motion.Knock(Story.ImpactPoint); Note($"hit, health {Story.Health}"); }
            if (Story.HunterHit && Story.Health <= 0) { Falls++; down = 2.4f; }
            if (down > 0f && (down -= Dt) <= 0f) { Motion.PlaceAt(MarshMap.Camp + new Vector3(-2.4f, 0f, -1f)); Story.Recover(); }
        }

        public void Turn(float toward, float speed = 110f) => Yaw = Mathf.MoveTowardsAngle(Yaw, toward, speed * Dt);
    }

    static int failed;

    static void Check(bool good, string rule, string detail = "")
    {
        if (!good) failed++;
        Console.WriteLine($"{(good ? "ok  " : "FAIL")}  {rule}{(detail == "" ? "" : "  (" + detail + ")")}");
    }

    static readonly Vector3[] Way =
    {
        new Vector3(-6f, 0f, -44f), new Vector3(-30f, 0f, -34f), MarshMap.TracksEnd * 1.03f, new Vector3(-30f, 0f, -34f), new Vector3(-8f, 0f, -26f),
        new Vector3(12f, 0f, -20f), MarshMap.Camp + new Vector3(-7f, 0f, -7f), new Vector3(40f, 0f, -17f), MarshMap.WayOut
    };

    /// <summary>Walks the shallow way through. Pace: 0 sneaks throughout, 1 walks, 2 runs.</summary>
    static Player Through(string name, int pace, bool wary, bool careful, float limit = 700f)
    {
        var p = new Player();
        int next = 0;
        float peakDread = 0f, stuck = 0f, look = 0f;
        while (!p.Story.Finished && p.Time < limit)
        {
            Vector3 goal = Way[next];
            if (Gaze.Flat(p.Motion.Position, goal) < 2.5f || next == 2 && p.Story.TouchedFog) { next = Math.Min(next + 1, Way.Length - 1); continue; }
            // Beaten back to the camp: carry on from there.
            if (p.Story.Beat >= Beat.TheMarshFloorMoves && next < 6) next = 6;
            float yaw = Gaze.YawTo(p.Motion.Position, goal);
            Mourner statue = p.Story.Mourner;
            bool behind = wary && statue.Awake && !statue.Broken && Gaze.Flat(statue.Position, p.Motion.Position) < 12f && (statue.Moving || statue.Breath > 0.15f);
            // Someone listening looks over their shoulder for a moment, then walks on.
            if (behind && look <= 0f) look = 2.6f;
            look -= Dt;
            p.Turn(look > 0f ? Gaze.YawTo(p.Motion.Position, statue.Position) : yaw);
            bool hunted = p.Story.Hunted, close = careful && p.Story.Automatons.Any(a => !a.Broken && Gaze.Flat(a.Position, p.Motion.Position) < 17f);
            bool sneak = !hunted && (pace == 0 || close || careful && p.Story.Beat == Beat.TheMarshFloorMoves);
            Vector3 wish = Gaze.Forward(yaw);
            // Waits outside a light that lies across the way.
            Vector3 ahead = p.Motion.Position + wish * 2.5f;
            if (careful && !hunted && p.Story.Gazes.Any(g => g.Open && !g.Covers(p.Motion.Position) && g.Covers(ahead)) && stuck < 12f) { wish = Vector3.zero; stuck += Dt; }
            else stuck = Mathf.Max(0f, stuck - Dt * 0.5f);
            p.Step(wish, !sneak && (hunted || pace == 2), sneak);
            peakDread = Mathf.Max(peakDread, p.Story.Dread);
        }
        Console.WriteLine($"\n{name}: {(p.Story.Finished ? "finished" : "stopped at " + p.Story.Beat)} in {p.Time:0} s, {p.Hits} hits, {p.Falls} falls, most dread {peakDread:0.00}");
        foreach (string line in p.Log) Console.WriteLine("  " + line);
        return p;
    }

    /// <summary>A hunter standing past the statue, which has just started to follow.</summary>
    static Player PastStatue()
    {
        var p = new Player();
        Mourner statue = p.Story.Mourner;
        p.Motion.PlaceAt(statue.Home + new Vector3(3f, 0f, 5f));
        p.Yaw = -80f;
        p.Step(Vector3.zero);
        p.Motion.PlaceAt(new Vector3(-52f, 0f, -30f));
        for (int i = 0; i < 30; i++) p.Step(Vector3.zero);
        return p;
    }

    static void Rules()
    {
        Player p = PastStatue();
        Mourner statue = p.Story.Mourner;
        Check(statue.Awake, "the statue wakes once the hunter has passed it");
        bool cheated = false, taken = false;
        for (int i = 0; i < 60 * 40 && !taken; i++)
        {
            Vector3 before = statue.Position;
            bool free = statue.Lunging;
            p.Step(Vector3.zero);
            cheated |= statue.Seen && !free && !statue.Lunging && !statue.Landed && Gaze.Flat(before, statue.Position) > 0.001f && p.Story.LightsOut <= 0f;
            taken |= statue.Landed;
        }
        Check(taken, "someone who never turns round is taken", $"after {p.Time:0} s");
        Check(!cheated, "it never moves in the picture unless it lunges");
        Check(p.Story.Health == 2, "being taken costs one health");

        p = PastStatue();
        statue = p.Story.Mourner;
        float worst = 0f;
        for (int i = 0; i < 60 * 60; i++)
        {
            // Turns when it hears breathing, with a 0.7 s reaction, and turns away again after two seconds.
            float to = Gaze.YawTo(p.Motion.Position, statue.Position);
            bool heard = statue.Breath * Mourner.BreathTime > 0.7f;
            if (heard) for (int k = 0; k < 60 * 4 && !statue.Landed; k++) { p.Turn(to); p.Step(Vector3.zero); worst = Mathf.Max(worst, statue.Breath); }
            p.Turn(to + 180f);
            p.Step(Vector3.zero);
        }
        Check(p.Hits == 0, "someone who turns when they hear it breathe is never taken", $"closest call {worst:P0}");

        p = PastStatue();
        statue = p.Story.Mourner;
        for (int i = 0; i < 60 * 12; i++) { p.Turn(90f, 720f); p.Step(Vector3.zero); if (Gaze.Flat(statue.Position, p.Motion.Position) < 14f) break; }
        for (int i = 0; i < 60 * 20 && !statue.Broken; i++) Shoot(p, () => p.Statue.Centre(WeakPoint.Cage));
        Check(statue.Broken, "the bow can break the statue", $"{p.Shots} arrows, {p.Hits} hits");
        int escapes = p.Story.Escapes.Count;
        p.Step(Vector3.zero);
        Check(escapes + p.Story.Escapes.Count > 0, "its sprite gets out");

        p = new Player();
        Automaton sleeper = p.Story.Automatons.First(a => a.Asleep);
        p.Motion.PlaceAt(sleeper.Position + new Vector3(0f, 0f, -9f));
        for (int i = 0; i < 120; i++) p.Step(Vector3.zero);
        Check(sleeper.Asleep, "a folded crawler sleeps while nobody is near");
        p.Motion.PlaceAt(sleeper.Position + new Vector3(0f, 0f, -4.6f));
        for (int i = 0; i < 40; i++) p.Step(Vector3.zero, false, true);
        p.Story.Automatons[1].Calm();
        p.Motion.PlaceAt(sleeper.Position + new Vector3(0f, 0f, -4.6f));
        for (int i = 0; i < 5; i++) p.Step(Vector3.zero);
        Check(!sleeper.Asleep, "it wakes when a standing hunter comes within 6 m");

        p = new Player();
        Automaton warden = p.Story.Automatons[1];
        int asleep = p.Story.Automatons.Count(a => a.Asleep);
        p.Motion.PlaceAt(warden.Position + Gaze.Forward(warden.Yaw) * 9f);
        float seen = -1f, chase = -1f;
        for (int i = 0; i < 60 * 8 && chase < 0f; i++)
        {
            Vector3 before = warden.Position;
            p.Step(Vector3.zero);
            if (seen < 0f && warden.Gaze.Hunting) seen = p.Time;
            if (seen > 0f && Gaze.Flat(before, warden.Position) > 0.02f) chase = p.Time;
        }
        Check(p.Log.Any(l => l.Contains("tolls")), "a warden tolls when it is sure");
        Check(chase - seen >= 1.2f, "the toll gives the hunter a head start", $"{chase - seen:0.0} s");
        for (int i = 0; i < 90; i++) p.Step(Vector3.zero);
        Check(asleep == 2 && p.Story.Automatons.Count(a => a.Asleep) == 0, "the toll wakes the folded crawlers");

        p = new Player();
        while (p.Story.Beat < Beat.TheMarshFloorMoves) p.Story.Skip();
        // Out in the reeds west of where it rises, away from the small machines.
        MarshMap.Spot reed = MarshMap.Reeds().Where(r => Gaze.Flat(r.Position, MarshMap.MachineRise) is > 13f and < 20f && MarshMap.Mud(r.Position) <= 0f && r.Position.z > 4f).OrderBy(r => r.Position.z).First();
        p.Motion.PlaceAt(reed.Position);
        bool peered = false, spotted = false, lost = false;
        float deepest = 0f;
        for (int i = 0; i < 60 * 90 && !(peered && p.Story.Machine.Peer <= 0f); i++)
        {
            bool hide = p.Story.MachineGaze.Hunting || spotted;
            spotted |= p.Story.MachineGaze.Hunting;
            if (spotted && !p.Story.MachineGaze.Hunting) lost = true;
            p.Step(Vector3.zero, false, hide);
            peered |= p.Story.MachinePeered;
            deepest = Mathf.Max(deepest, p.Story.Machine.Peer);
        }
        Check(spotted && lost && peered && deepest >= 1f, "the giant bends down to look when it loses the hunter", $"spotted {spotted}, lost {lost}, peer {deepest:0.0}");
        Check(!p.Story.MachineGaze.Hunting, "someone hidden in the reeds is not found by it", $"{p.Hits} hits");

        p = new Player();
        while (p.Story.Beat < Beat.TheMarshFloorMoves) p.Story.Skip();
        foreach (Automaton a in p.Story.Automatons) a.Wound(9f, a.Position);
        for (int i = 0; i < 60 * 13; i++) p.Step(Vector3.zero);
        p.Motion.PlaceAt(p.Story.MachinePosition + Gaze.Forward(p.Story.MachineYaw) * 17f);
        for (int i = 0; i < 60 * 150 && !p.Story.MachineBroken; i++)
        {
            WeakPoint weak = !p.Story.Broken(WeakPoint.Throat) ? WeakPoint.Throat : !p.Story.Broken(WeakPoint.Cage) ? WeakPoint.Cage : WeakPoint.Pipes;
            if (Gaze.Flat(p.Motion.Position, p.Story.MachinePosition) < 10f) p.Motion.PlaceAt(p.Story.MachinePosition + Gaze.Forward(p.Story.MachineYaw + (weak == WeakPoint.Pipes ? 180f : 0f)) * 17f);
            if (weak == WeakPoint.Pipes && Mathf.Abs(Mathf.DeltaAngle(p.Story.MachineYaw, Gaze.YawTo(p.Story.MachinePosition, p.Motion.Position))) < 100f) p.Motion.PlaceAt(p.Story.MachinePosition + Gaze.Forward(p.Story.MachineYaw + 180f) * 17f);
            Shoot(p, () => p.Giant.Centre(weak));
        }
        Check(p.Story.MachineBroken, "the bow can bring down the giant", $"{p.Shots} arrows, {string.Join(" ", p.Story.Weak)}");
    }

    /// <summary>Holds the crosshair on a point and looses at full draw. One frame.</summary>
    static void Shoot(Player p, Func<Vector3> target)
    {
        Vector3 to = target() - p.Eye;
        p.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
        p.Pitch = -Mathf.Asin(Mathf.Clamp(to.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
        p.Step(Vector3.zero, false, false, p.Bow.Draw < 1f);
        // Quality of aim is what is tested, not the size of the quiver.
        if (p.Bow.Quiver == 0) typeof(Archery).GetProperty("Quiver").SetValue(p.Bow, HunterModel.QuiverSize);
    }

    public static int Run(string[] names)
    {
        failed = 0;
        if (names.Length == 0 || names.Contains("rules")) Rules();
        if (names.Length == 0 || names.Contains("ways"))
        {
            Player careful = Through("Careful hunter, sneaks near lights and looks back", 1, true, true);
            Player walker = Through("Careless walker, never looks back", 1, false, false);
            Player runner = Through("Runs the whole way", 2, false, false);
            Check(careful.Story.Finished && careful.Falls == 0, "a careful hunter gets through without falling", $"{careful.Hits} hits");
            Check(walker.Story.Finished && runner.Story.Finished, "nobody gets stuck");
            Check(walker.Hits > careful.Hits, "carelessness costs more than care", $"{walker.Hits} against {careful.Hits}");
        }
        Console.WriteLine(failed == 0 ? "\nAll rules hold." : $"\n{failed} rules broken.");
        return failed == 0 ? 0 : 1;
    }
}
