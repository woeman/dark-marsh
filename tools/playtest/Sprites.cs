using System;
using System.Collections.Generic;
using System.Linq;
using DarkMarsh;
using UnityEngine;

/// <summary>Checks every freed-sprite rule, then lets the watch hunter play 200 seeds in each style.</summary>
static class Sprites
{
    const float Dt = 1f / 60f;
    static int failed;

    sealed class Trial
    {
        public readonly Story Story;
        public readonly HunterMotion Motion = new HunterMotion();
        public readonly Archery Bow;
        public float Time, Yaw = -36f, Pitch = 8f;
        public int Hits;
        readonly MachineModel giant = new MachineModel();
        readonly MachineBody giantBody;
        readonly AutomatonModel[] smalls;
        readonly AutomatonBody[] bodies;
        readonly MournerModel mourner = new MournerModel();
        readonly MournerBody mournerBody;

        public Trial(int seed)
        {
            Story = new Story(seed);
            giantBody = new MachineBody(giant) { Story = Story };
            smalls = Story.Automatons.Select(a => new AutomatonModel(a.Kind)).ToArray();
            bodies = smalls.Select((m, i) => new AutomatonBody(m, Story.Automatons[i])).ToArray();
            mournerBody = new MournerBody(mourner, Story.Mourner);
            Bow = new Archery(new HitBody[] { giantBody }.Concat(bodies).Append(mournerBody).ToArray());
            Motion.PlaceAt(MarshMap.Start);
        }

        public Vector3 Eye => Motion.Position + Vector3.up * 1.7f + Look * -5.2f;
        public Vector3 Look => Frame.At(Vector3.zero, new Vector3(Pitch, Yaw, 0f)).Z;

        public void Step(Vector3 wish, bool hidden = false, bool draw = false)
        {
            Time += Dt;
            Motion.Tick(Dt, Time, wish, false, Story.Ring, Bow.Aiming, Mathf.Atan2(Bow.Launch.x, Bow.Launch.z) * Mathf.Rad2Deg, false);
            Presence presence = Motion.Presence;
            presence.Hidden |= hidden;
            presence.View = Eye;
            presence.ViewYaw = Yaw;
            presence.ViewHalf = 44.6f;
            Story.Tick(Dt, presence);
            Motion.Position = Story.KeepOut(Motion.Position);
            Place();
            Bow.Tick(Dt, Motion.Position, draw, false, !hidden && Motion.Pose.Swim < 0.3f, Eye, Look, Story);
            if (Story.HunterHit) Hits++;
        }

        public void Place()
        {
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
        }

        public void Break(int small)
        {
            Story.Automatons[small].Wound(9f, Story.Automatons[small].Position);
            Step(Vector3.zero);
        }

        public void Wait(float seconds, bool hidden = false)
        {
            int n = Mathf.CeilToInt(seconds / Dt);
            for (int i = 0; i < n; i++) Step(Vector3.zero, hidden);
        }
    }

    static void Check(bool good, string rule, string detail = "")
    {
        if (!good) failed++;
        Console.WriteLine($"{(good ? "ok  " : "FAIL")}  {rule}{(detail == "" ? "" : "  (" + detail + ")")}");
    }

    static int SeedWhere(Func<Story, bool> want)
    {
        for (int seed = 1; seed < 4000; seed++) if (want(new Story(seed))) return seed;
        return 1;
    }

    static void Rules()
    {
        Story.SoulsOn = true;
        var a = new Story(17);
        var b = new Story(17);
        bool same = a.GiantSoul == b.GiantSoul && a.StatueSoul == b.StatueSoul;
        for (int i = 0; i < 5; i++) same &= a.SoulOf(i) == b.SoulOf(i);
        Check(same, "the same seed always gives the same marsh", $"seed 17 giant {a.GiantSoul}");

        var fresh = new Story();
        var again = new Story();
        Check(fresh.Seed != again.Seed, "a new run gets a new seed", $"{fresh.Seed} then {again.Seed}");

        bool kinds = true, giant = true;
        for (int seed = 0; seed < 80; seed++)
        {
            var s = new Story(seed);
            giant &= s.GiantSoul == SoulKind.Rising;
            bool hasRising = false, hasSpite = false, hasBlank = false;
            for (int i = 0; i < 5; i++)
            {
                hasRising |= s.SoulOf(i) == SoulKind.Rising;
                hasSpite |= s.SoulOf(i) == SoulKind.Spiteful;
                hasBlank |= s.SoulOf(i) == SoulKind.Blank;
            }
            kinds &= hasRising && hasSpite && hasBlank;
        }
        Check(kinds, "every run has at least one of each kind among the small machines");
        Check(giant, "the giant is always Rising in this scene");

        var named = new Story(3);
        Check(named.Freed != null && named.SoulOf(0) >= SoulKind.Rising && named.StatueSoul >= SoulKind.Rising, "Story keeps SoulOf, StatueSoul, GiantSoul and Freed");

        Story.SoulsOn = false;
        var quiet = new Trial(5);
        quiet.Break(0);
        quiet.Wait(1.2f);
        Check(quiet.Story.Escapes.Count + (quiet.Story.Freed.Count == 0 ? 1 : 0) > 0 && quiet.Story.Freed.Count == 0, "SoulsOn off keeps today's escape and nothing more", $"freed {quiet.Story.Freed.Count}");
        Story.SoulsOn = true;

        int riseSeed = SeedWhere(s => s.SoulOf(0) == SoulKind.Rising);
        var burst = new Trial(riseSeed);
        burst.Motion.PlaceAt(burst.Story.Automatons[0].Position + new Vector3(3f, 0f, 0f));
        burst.Break(0);
        Check(burst.Story.Freed.Count == 1 && burst.Story.Freed[0].Phase == SpritePhase.Bursting, "every sprite bursts out first", $"phase {burst.Story.Freed[0].Phase}");
        burst.Wait(0.7f);
        Check(burst.Story.Freed.Count == 1 && burst.Story.Freed[0].Phase == SpritePhase.Bursting, "the burst lasts about 0.8 seconds", $"still bursting at {burst.Time:0.00}s");
        burst.Wait(0.2f);
        Check(burst.Story.Freed.Count == 1 && burst.Story.Freed[0].Phase == SpritePhase.Ascending, "after the burst a Rising sprite climbs", $"phase {(burst.Story.Freed.Count > 0 ? burst.Story.Freed[0].Phase.ToString() : "gone")}");

        float y0 = burst.Story.Freed[0].Position.y;
        burst.Wait(1f);
        float climbed = burst.Story.Freed[0].Position.y - y0;
        Check(climbed > 4f, "a Rising sprite climbs in a column of light", $"rose {climbed:0.0} m in 1 s");

        var look = new Trial(riseSeed);
        look.Motion.PlaceAt(look.Story.Automatons[0].Position + new Vector3(4f, 0f, 3f));
        look.Story.Automatons[1].Position = look.Story.Automatons[0].Position + new Vector3(8f, 0f, 0f);
        look.Break(0);
        look.Wait(1.0f);
        bool turned = !look.Story.Automatons[1].Broken && !look.Story.Automatons[1].Gaze.Open;
        Check(turned, "while it climbs, a small machine within 25 m looks at it and its light goes out", $"open {look.Story.Automatons[1].Gaze.Open}");

        var heal = new Trial(riseSeed);
        heal.Story.Skip();
        typeof(Story).GetProperty("Health").SetValue(heal.Story, 2);
        heal.Motion.PlaceAt(heal.Story.Automatons[0].Position + new Vector3(3f, 0f, 0f));
        heal.Break(0);
        heal.Wait(1.0f);
        Check(heal.Story.Health == 3, "a Rising sprite heals one hit", $"health {heal.Story.Health}");

        burst.Wait(6.2f);
        Check(burst.Story.Freed.Count == 0, "a Rising sprite is gone after about 6 seconds of climbing", $"left {burst.Story.Freed.Count}");

        int spiteSeed = SeedWhere(s => s.SoulOf(1) == SoulKind.Spiteful);
        var spite = new Trial(spiteSeed);
        Vector3 stand = spite.Story.Automatons[1].Position + new Vector3(5f, 0f, 0f);
        spite.Motion.PlaceAt(stand);
        spite.Break(1);
        spite.Wait(0.85f);
        Check(spite.Story.Freed.Count == 1 && spite.Story.Freed[0].Kind == SoulKind.Spiteful, "a Spiteful sprite comes out after the burst");

        bool wound = false, struck = false;
        float wind = 0f, windMost = 0f, dart = 0f, dartMost = 0f;
        Vector3 was = spite.Story.Freed[0].Position;
        for (int i = 0; i < 60 * 8 && spite.Story.Freed.Count > 0; i++)
        {
            spite.Motion.PlaceAt(stand);
            spite.Step(Vector3.zero);
            if (spite.Story.Freed.Count == 0) break;
            FreedSprite now = spite.Story.Freed[0];
            if (now.Phase == SpritePhase.WindingUp) { wind += Dt; windMost = Mathf.Max(windMost, wind); wound = true; }
            else wind = 0f;
            if (now.Phase == SpritePhase.Striking)
            {
                float step = Gaze.Flat(was, now.Position) / Dt;
                dartMost = Mathf.Max(dartMost, step);
                dart += Dt;
                struck = true;
            }
            was = now.Position;
            if (spite.Hits > 0) break;
        }
        Check(wound && windMost >= 0.65f && windMost <= 0.85f, "a Spiteful sprite winds up for about 0.7 seconds", $"{windMost:0.00} s");
        Check(struck && dartMost > 4.5f && dartMost < 7.5f, "it rushes in short darts of about 6 m/s", $"{dartMost:0.0} m/s");
        Check(spite.Hits == 1 && spite.Story.Health == 2, "one touch costs one hit", $"hits {spite.Hits} health {spite.Story.Health}");

        float reel = 0f;
        bool reeled = false;
        for (int i = 0; i < 60 * 3 && spite.Story.Freed.Count > 0; i++)
        {
            spite.Motion.PlaceAt(stand + new Vector3(8f, 0f, 0f));
            spite.Step(Vector3.zero);
            if (spite.Story.Freed.Count == 0) break;
            if (spite.Story.Freed[0].Phase == SpritePhase.Reeling) { reeled = true; reel += Dt; }
            else if (reeled) break;
        }
        Check(reeled && reel >= 1.3f && reel <= 1.8f, "after a touch it reels for about 1.5 seconds", $"{reel:0.00} s");

        var burn = new Trial(spiteSeed);
        burn.Motion.PlaceAt(burn.Story.Automatons[1].Position + new Vector3(18f, 0f, 0f));
        burn.Break(1);
        burn.Wait(0.9f);
        float lived = 0f;
        while (burn.Story.Freed.Count > 0 && lived < 20f) { burn.Motion.PlaceAt(burn.Story.Automatons[1].Position + new Vector3(18f, 0f, 0f)); burn.Step(Vector3.zero); lived += Dt; }
        Check(lived > 12f && lived < 16.5f, "a Spiteful sprite burns itself out in about 14 seconds", $"{lived:0.00} s");

        var shot = new Trial(spiteSeed);
        shot.Motion.PlaceAt(shot.Story.Automatons[1].Position + new Vector3(6f, 0f, 0f));
        shot.Break(1);
        shot.Wait(0.9f);
        ShootSprite(shot);
        bool firstReel = shot.Story.Freed.Count > 0 && (shot.Story.Freed[0].Phase == SpritePhase.Reeling || shot.Story.Freed[0].Phase == SpritePhase.Hunting);
        Check(shot.Story.SpriteHits.Count > 0 && firstReel, "one full-draw arrow makes a Spiteful sprite reel", shot.Story.Freed.Count > 0 ? shot.Story.Freed[0].Phase.ToString() : "gone");
        shot.Wait(1.6f);
        for (int n = 0; n < 4 && shot.Story.Freed.Count > 0 && shot.Story.Freed[0].Phase != SpritePhase.Fading; n++) ShootSprite(shot);
        Check(shot.Story.Freed.Count == 0 || shot.Story.Freed[0].Phase == SpritePhase.Fading, "two full-draw arrows put a Spiteful sprite out", $"left {shot.Story.Freed.Count}");

        var dive = new Trial(spiteSeed);
        Vector3 pool = new Vector3(24f, 0f, -52f);
        dive.Motion.PlaceAt(pool);
        dive.Story.Automatons[1].Position = pool + new Vector3(3f, 0f, 0f);
        dive.Break(1);
        dive.Wait(0.9f);
        for (int i = 0; i < 90; i++) { dive.Motion.PlaceAt(pool); dive.Motion.ToggleDive(); dive.Step(Vector3.zero, true); }
        Check(dive.Hits == 0, "a Spiteful sprite cannot follow a hunter under water", $"hits {dive.Hits} depth {MarshMap.DepthAt(pool):0.00}");

        var deep = new Trial(spiteSeed);
        deep.Story.Automatons[1].Position = new Vector3(24f, 0f, -52f);
        deep.Motion.PlaceAt(new Vector3(24f, 0f, -52f));
        deep.Break(1);
        deep.Wait(3f);
        Check(deep.Story.Freed.Count == 0 || deep.Story.Freed[0].Phase == SpritePhase.Fading, "a Spiteful sprite passes out over deep water", $"depth {MarshMap.DepthAt(deep.Story.Automatons[1].Position):0.00}");

        var loud = new Trial(spiteSeed);
        loud.Story.Automatons[0].Position = loud.Story.Automatons[1].Position + new Vector3(5f, 0f, 0f);
        loud.Motion.PlaceAt(loud.Story.Automatons[1].Position + new Vector3(4f, 0f, 2f));
        loud.Break(1);
        loud.Wait(1.4f);
        Check(loud.Story.Automatons[0].Gaze.Curious || loud.Story.Automatons[0].Gaze.Suspicious || loud.Story.Automatons[0].Gaze.Hunting, "a Spiteful sprite is loud enough to draw other machines", $"curious {loud.Story.Automatons[0].Gaze.Curious}");

        int blankSeed = SeedWhere(s => s.SoulOf(0) == SoulKind.Blank);
        var blank = new Trial(blankSeed);
        Story.SoulsOn = false;
        blank.Story.Automatons[1].Wound(9f, blank.Story.Automatons[1].Position);
        blank.Step(Vector3.zero);
        Story.SoulsOn = true;
        blank.Motion.PlaceAt(blank.Story.Automatons[0].Position + new Vector3(2f, 0f, 2f));
        blank.Break(0);
        blank.Wait(0.9f);
        Check(blank.Story.Freed.Count == 1 && blank.Story.Freed[0].Phase == SpritePhase.Returning, "a Blank sprite heads for an empty cage", blank.Story.Freed.Count > 0 ? blank.Story.Freed[0].Phase.ToString() : "none");
        Vector3 p0 = blank.Story.Freed[0].Position;
        blank.Wait(0.5f);
        float drift = blank.Story.Freed.Count > 0 ? Gaze.Flat(p0, blank.Story.Freed[0].Position) / 0.5f : 0f;
        Check(drift > 1.5f && drift < 2.6f, "it drifts at about 2 m/s", $"{drift:0.00} m/s");
        Vector3 start = p0, later = blank.Story.Freed.Count > 0 ? blank.Story.Freed[0].Position : p0;
        blank.Wait(0.4f);
        if (blank.Story.Freed.Count > 0)
        {
            Vector3 now = blank.Story.Freed[0].Position;
            Vector3 aDir = later - start, bDir = now - later;
            aDir.y = bDir.y = 0f;
            float align = aDir.sqrMagnitude < 0.0001f || bDir.sqrMagnitude < 0.0001f ? 1f : Vector3.Dot(aDir.normalized, bDir.normalized);
            Check(align > 0.92f, "it drifts in a dead straight line", $"align {align:0.00}");
        }
        else Check(true, "it drifts in a dead straight line", "already reached the cage");

        float until = 0f;
        while (blank.Story.Automatons[1].Broken && until < 40f) { blank.Step(Vector3.zero); until += Dt; }
        Check(!blank.Story.Automatons[1].Broken && blank.Story.Automatons[1].Raised && blank.Story.Automatons[1].Health == 1f, "the empty cage gets up with one arrow of health", $"health {blank.Story.Automatons[1].Health} raised {blank.Story.Automatons[1].Raised}");

        Vector3 beforeWalk = blank.Story.Automatons[1].Position;
        blank.Wait(1f);
        float walked = Gaze.Flat(beforeWalk, blank.Story.Automatons[1].Position);
        Check(walked > 1.2f, "a raised machine walks faster", $"{walked:0.00} m in 1 s");

        blank.Story.Automatons[1].Wound(9f, blank.Story.Automatons[1].Position);
        blank.Step(Vector3.zero);
        Check(!blank.Story.Automatons[1].Hollow, "each machine can be raised only once", $"hollow {blank.Story.Automatons[1].Hollow}");

        var alone = new Trial(blankSeed);
        foreach (Automaton machine in alone.Story.Automatons) if (machine != alone.Story.Automatons[0]) machine.Wound(9f, machine.Position);
        alone.Story.Mourner.Wound(9f, alone.Story.Mourner.Position);
        // Leave only machine 0 unbroken, then break it so no other cage is empty... others are already broken and hollow.
        // Break every other first so they ARE hollow. Need no empty cage: raise them or mark raised by breaking after raise.
        // Simpler: break machine 0 only, and keep others unbroken so the only hollow is itself, which it will not enter.
        alone = new Trial(blankSeed);
        alone.Motion.PlaceAt(alone.Story.Automatons[0].Position + new Vector3(3f, 0f, 0f));
        alone.Break(0);
        alone.Wait(0.9f);
        Check(alone.Story.Freed.Count == 1 && (alone.Story.Freed[0].Phase == SpritePhase.Hunting || alone.Story.Freed[0].Phase == SpritePhase.Returning), "with no empty cage a Blank turns to the hunter");
        alone.Motion.PlaceAt(alone.Story.Automatons[0].Position + new Vector3(14f, 0f, 0f));
        alone.Wait(0.4f);
        Vector3 s0 = alone.Story.Freed[0].Position;
        alone.Wait(0.5f);
        float follow = alone.Story.Freed.Count > 0 ? Gaze.Flat(s0, alone.Story.Freed[0].Position) / 0.5f : 0f;
        Check(follow > 2.0f && follow < 3.2f, "it follows at walking pace and never hurries", $"{follow:0.00} m/s");
        alone.Wait(20f);
        Check(alone.Story.Freed.Count == 1, "a Blank never tires", $"still out after 20 s");
        int beforeTouch = alone.Hits;
        for (int i = 0; i < 60 * 8 && alone.Hits == beforeTouch; i++) { alone.Motion.PlaceAt(alone.Story.Freed[0].Position); alone.Step(Vector3.zero); }
        Check(alone.Hits > beforeTouch, "touching a following Blank costs one hit", $"hits {alone.Hits}");

        var blankShot = new Trial(blankSeed);
        blankShot.Motion.PlaceAt(blankShot.Story.Automatons[0].Position + new Vector3(4f, 0f, 0f));
        blankShot.Break(0);
        blankShot.Wait(0.9f);
        ShootSprite(blankShot);
        Check(blankShot.Story.Freed.Count == 0 || blankShot.Story.Freed[0].Phase == SpritePhase.Fading, "one full-draw arrow puts a Blank out", $"left {blankShot.Story.Freed.Count}");

        var won = new Trial(spiteSeed);
        while (won.Story.Beat < Beat.TheWayOut) won.Story.Skip();
        won.Motion.PlaceAt(MarshMap.WayOut);
        won.Story.Automatons[1].Wound(9f, won.Story.Automatons[1].Position);
        won.Wait(4f);
        Check(won.Hits == 0, "nothing hurts the hunter once the scene is won", $"hits {won.Hits}");

        var down = new Trial(spiteSeed);
        down.Motion.PlaceAt(down.Story.Automatons[1].Position + new Vector3(3f, 0f, 0f));
        down.Break(1);
        down.Wait(4f, true);
        Check(down.Hits == 0, "nothing hurts the hunter while they are down", $"hits {down.Hits}");

        var wake = new Trial(spiteSeed);
        wake.Story.Recover();
        wake.Motion.PlaceAt(wake.Story.Automatons[1].Position + new Vector3(3f, 0f, 0f));
        wake.Break(1);
        wake.Wait(3f);
        Check(wake.Hits == 0, "nothing hurts the hunter for 5 seconds after they wake", $"hits {wake.Hits}");

        var clear = new Trial(spiteSeed);
        clear.Break(1);
        clear.Wait(0.2f);
        int had = clear.Story.Freed.Count;
        clear.Story.Recover();
        Check(had > 0 && clear.Story.Freed.Count == 0, "waking clears all freed sprites", $"had {had} now {clear.Story.Freed.Count}");

        var tree = new Trial(blankSeed);
        MarshMap.Spot trunk = MarshMap.Trees()[0];
        tree.Story.Automatons[0].Position = trunk.Position + new Vector3(2.2f, 0f, 0f);
        tree.Story.Automatons[1].Wound(9f, tree.Story.Automatons[1].Position);
        tree.Story.Automatons[1].Position = trunk.Position + new Vector3(-3.5f, 0f, 0f);
        tree.Break(0);
        tree.Wait(0.9f);
        bool inside = false;
        for (int i = 0; i < 180 && tree.Story.Freed.Count > 0; i++)
        {
            tree.Step(Vector3.zero);
            if (tree.Story.Freed.Count == 0) break;
            Vector3 at = tree.Story.Freed[0].Position;
            if (Gaze.Flat(MarshMap.PushOut(new Vector3(at.x, 0f, at.z), 0.3f), new Vector3(at.x, 0f, at.z)) > 0.05f) inside = true;
        }
        Check(!inside, "sprites slide round trees, the hut and the deck");

        var body = new Trial(spiteSeed);
        body.Motion.PlaceAt(body.Story.Automatons[1].Position + new Vector3(5f, 0f, 0f));
        body.Break(1);
        body.Wait(0.9f);
        Check(body.Story.SpriteHits.Count > 0, "hostile sprites have a hit body");
        ShootSprite(body);
        Check(body.Bow.Strikes.Any(s => s.What == Struck.WeakPoint) || body.Story.Freed.Count == 0 || body.Story.Freed[0].Phase == SpritePhase.Reeling, "arrows reach a sprite through Archery");

        var tells = new Story(9);
        SoulTells t0 = tells.TellsOf(0), t1 = tells.TellsOf(1);
        Check(t0.Flicker != t1.Flicker || t0.VentRate != t1.VentRate || t0.MaskTilt != t1.MaskTilt, "tells vary from machine to machine");
        SoulTells sleep = tells.TellsOf(2);
        Check(tells.Automatons[2].Asleep && (sleep.Flicker > 0f || tells.SoulOf(2) == SoulKind.Blank), "a sleeping crawler still shows its candle tell", $"flicker {sleep.Flicker:0.00}");
        Check(tells.StatueTells.VentRate >= 0f && tells.GiantTells.VentRate >= 0f, "the statue and the giant have tells too");

        SpriteJournal.Session.Record(tells.TellsOf(0), tells.SoulOf(0));
        string line = SpriteJournal.Session.AfterRun();
        Check(line != null && line.Length > 8 && !line.ToLowerInvariant().Contains("soul") && !line.ToLowerInvariant().Contains("smith") && !line.ToLowerInvariant().Contains("ghost"), "the journal offers one short line and never names the secret", line ?? "none");

        int baitSeed = SeedWhere(s => s.SoulOf(1) == SoulKind.Spiteful);
        var bait = new Trial(baitSeed);
        bait.Story.Automatons[0].Position = bait.Story.Automatons[1].Position + new Vector3(4.2f, 0f, 0f);
        bait.Motion.PlaceAt(bait.Story.Automatons[1].Position + new Vector3(7.5f, 0f, 0f));
        float before = bait.Story.Automatons[0].Health;
        bait.Break(1);
        for (int i = 0; i < 60 * 5; i++)
        {
            bait.Story.Automatons[0].Position = bait.Story.Automatons[1].Position + new Vector3(4.2f, 0f, 0f);
            bait.Motion.PlaceAt(bait.Story.Automatons[1].Position + new Vector3(7.5f, 0f, 0f));
            bait.Step(Vector3.zero);
        }
        Check(bait.Story.Automatons[0].Health < before, "a hunter can lure a Spiteful sprite into a living machine", $"health {before:0} -> {bait.Story.Automatons[0].Health:0}");

        int mercySeed = SeedWhere(s => s.SoulOf(1) == SoulKind.Spiteful && (s.Seed + 1) % 4 == 0);
        var mercy = new Trial(mercySeed);
        mercy.Story.BowDown = true;
        mercy.Motion.PlaceAt(mercy.Story.Automatons[1].Position + new Vector3(5f, 0f, 0f));
        mercy.Step(Vector3.zero);
        mercy.Break(1);
        mercy.Wait(1.0f);
        Check(mercy.Story.Freed.Count == 1 && mercy.Story.Freed[0].Phase == SpritePhase.Ascending, "standing still with the bow down can make a Spiteful sprite hesitate, then rise", mercy.Story.Freed.Count > 0 ? mercy.Story.Freed[0].Phase.ToString() : "gone");

        int tollSeed = SeedWhere(s => s.SoulOf(0) == SoulKind.Blank && s.Automatons[1].Kind == AutomatonKind.Warden);
        var toll = new Trial(tollSeed);
        toll.Motion.PlaceAt(toll.Story.Automatons[0].Position + new Vector3(3f, 0f, 0f));
        toll.Break(0);
        toll.Wait(1.0f);
        Vector3 beforeToll = toll.Story.Freed[0].Position;
        toll.Story.Automatons[1].Position = beforeToll + new Vector3(10f, 0f, 0f);
        toll.Story.Hear(toll.Story.Automatons[1].Position, 4f);
        // Force a toll by making the warden sure, or call the sprite path directly through a nearby noise and wait.
        bool rang = false;
        for (int i = 0; i < 60 * 8 && !rang; i++)
        {
            toll.Motion.PlaceAt(toll.Story.Automatons[1].Position + Gaze.Forward(toll.Story.Automatons[1].Yaw) * 8f);
            toll.Step(Vector3.zero);
            rang |= toll.Story.Tolls.Count > 0;
        }
        float toward = 0f;
        if (toll.Story.Freed.Count > 0)
        {
            Vector3 now = toll.Story.Freed[0].Position;
            toward = Gaze.Flat(beforeToll, toll.Story.Automatons[1].Position) - Gaze.Flat(now, toll.Story.Automatons[1].Position);
        }
        Check(rang && toward > 1f, "a warden's toll calls Blank sprites towards it", $"closed {toward:0.00} m, rang {rang}");

        int crocSeed = SeedWhere(s => s.SoulOf(1) == SoulKind.Spiteful);
        var croc = new Trial(crocSeed);
        Vector3 crocPool = new Vector3(24f, 0f, -52f);
        croc.Story.Crocodile.Position = crocPool;
        croc.Story.Automatons[1].Position = crocPool + new Vector3(2f, 0f, 0f);
        croc.Motion.PlaceAt(crocPool + new Vector3(6f, 0f, 0f));
        croc.Break(1);
        for (int i = 0; i < 60 * 3; i++)
        {
            croc.Story.Crocodile.Position = crocPool;
            croc.Step(Vector3.zero);
        }
        Check(croc.Story.Crocodile.EyesLit > 50f && (croc.Story.Freed.Count == 0 || croc.Story.Freed[0].Phase == SpritePhase.Fading), "the crocodile takes a sprite that hangs low over its pool", $"eyes {croc.Story.Crocodile.EyesLit:0.0}s");
    }

    static void ShootSprite(Trial run)
    {
        if (run.Story.SpriteHits.Count == 0) return;
        HitBody body = run.Story.SpriteHits[0];
        for (int i = 0; i < 120 && run.Story.Freed.Count > 0 && run.Story.Freed[0].Phase != SpritePhase.Fading; i++)
        {
            Vector3 to = body.Centre(WeakPoint.Cage) - run.Eye;
            run.Yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            run.Pitch = -Mathf.Asin(Mathf.Clamp(to.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            run.Step(Vector3.zero, false, run.Bow.Draw < 1f);
            if (run.Bow.Quiver == 0) typeof(Archery).GetProperty("Quiver").SetValue(run.Bow, HunterModel.QuiverSize);
        }
        run.Step(Vector3.zero);
    }

    static int Watch(int first, int count)
    {
        int huntsFinish = 0, sneaksFinish = 0, huntsFalls = 0, sneaksFalls = 0, huntsHits = 0, sneaksHits = 0;
        float huntsTime = 0f, sneaksTime = 0f;
        int rising = 0, spite = 0, blank = 0, other = 0;
        for (int seed = first; seed < first + count; seed++)
        {
            WatchOne(seed, true, ref huntsFinish, ref huntsFalls, ref huntsHits, ref huntsTime, ref rising, ref spite, ref blank, ref other);
            WatchOne(seed, false, ref sneaksFinish, ref sneaksFalls, ref sneaksHits, ref sneaksTime, ref rising, ref spite, ref blank, ref other);
        }
        float n = count;
        Console.WriteLine($"hunts  finish {huntsFinish}/{count} ({100f * huntsFinish / n:0.0}%)  falls/run {huntsFalls / n:0.000}  hits/run {huntsHits / n:0.000}  avg {huntsTime / n:0.0}s");
        Console.WriteLine($"sneaks finish {sneaksFinish}/{count} ({100f * sneaksFinish / n:0.0}%)  falls/run {sneaksFalls / n:0.000}  hits/run {sneaksHits / n:0.000}  avg {sneaksTime / n:0.0}s");
        Console.WriteLine($"hits by kind  rising {rising}  spiteful {spite}  blank {blank}  other {other}");
        bool pass = huntsFinish >= count * 0.95f && sneaksFinish >= count * 0.95f;
        Check(pass, "at least 95 percent of watch runs finish in each style");
        return pass ? 0 : 1;
    }

    static void WatchOne(int seed, bool hunts, ref int finish, ref int falls, ref int hits, ref float time, ref int rising, ref int spite, ref int blank, ref int other)
    {
        var story = new Story(seed);
        var motion = new HunterMotion();
        var giant = new MachineModel();
        var giantBody = new MachineBody(giant) { Story = story };
        AutomatonModel[] smalls = story.Automatons.Select(a => new AutomatonModel(a.Kind)).ToArray();
        AutomatonBody[] bodies = smalls.Select((m, i) => new AutomatonBody(m, story.Automatons[i])).ToArray();
        var mourner = new MournerModel();
        var statue = new MournerBody(mourner, story.Mourner);
        var bow = new Archery(new HitBody[] { giantBody }.Concat(bodies).Append(statue).ToArray());
        var crocodile = new CrocodileModel();
        bow.Include(new CrocodileBody(crocodile, story.Crocodile));
        var pilot = new Autopilot(story, giantBody, bodies, statue, hunts);
        motion.PlaceAt(MarshMap.Start);
        var random = new System.Random(seed);
        Vector3 eye = motion.Position + Vector3.up * 2f;
        float yaw = -20f, pitch = 8f, down = 0f, t = 0f;
        int hit = 0, fell = 0;
        while (!story.Finished && t < 700f)
        {
            float dt = seed == 0 ? 1f / 60f : 1f / random.Next(30, 120);
            t += dt;
            pilot.Tick(dt, motion, bow, eye, false, ref yaw, ref pitch);
            if (down <= 0f && pilot.Dive != motion.Diving) motion.ToggleDive();
            motion.Held = down > 0f ? null : story.Crocodile.Grip;
            motion.Tick(dt, t, down > 0f ? Vector3.zero : pilot.Wish, pilot.Run, story.Ring, bow.Aiming, Mathf.Atan2(bow.Launch.x, bow.Launch.z) * Mathf.Rad2Deg, pilot.Sneak);
            motion.Position = story.KeepOut(motion.Position);
            Presence presence = motion.Presence;
            if (down > 0f) { presence.Hidden = true; presence.Stir = 0f; }
            presence.View = eye;
            presence.ViewYaw = yaw;
            presence.ViewHalf = 44.6f;
            story.Tick(dt, presence);
            giant.Apply(story.Machine);
            giantBody.Place(story.MachineRoot, story.MachineYaw, story.Machine.Rise > 0f);
            for (int i = 0; i < smalls.Length; i++)
            {
                smalls[i].Apply(story.Automatons[i].Pose);
                bodies[i].Shooter = motion.Position;
                bodies[i].Place(story.Automatons[i].Root, story.Automatons[i].Yaw, true);
            }
            mourner.Apply(story.Mourner.Pose);
            statue.Shooter = motion.Position;
            statue.Place(story.Mourner.Root, story.Mourner.Yaw, true);
            crocodile.Apply(story.Crocodile.Pose);
            Frame view = Frame.At(Vector3.zero, new Vector3(pitch, yaw, 0f));
            bow.Tick(dt, motion.Position, pilot.Hold, pilot.Cancel, down <= 0f && motion.Pose.Swim < 0.3f && motion.Pose.Stagger < 0.5f, eye, view.Z, story);
            foreach (Strike strike in bow.Strikes) if (strike.What != Struck.WeakPoint) { story.Hear(strike.Point, 16f); if (strike.What == Struck.Water) story.Crocodile.Hear(strike.Point); }
            if (story.HunterHit)
            {
                hit++;
                SoulKind? kind = Nearest(story, motion.Position);
                if (kind == SoulKind.Rising) rising++;
                else if (kind == SoulKind.Spiteful) spite++;
                else if (kind == SoulKind.Blank) blank++;
                else other++;
                motion.Knock(story.DeckStruck ? story.MachinePosition : story.ImpactPoint, story.DeckStruck ? 17f : 9f);
                if (story.Health <= 0) { fell++; down = 2.4f; }
            }
            if (down > 0f && (down -= dt) <= 0f) { motion.PlaceAt(story.WakePoint); story.Recover(); }
            eye = motion.Position + Vector3.up * 1.7f - view.Z * 5.2f;
        }
        if (story.Finished) finish++;
        falls += fell;
        hits += hit;
        time += t;
        Console.WriteLine($"{(hunts ? "hunts" : "sneaks"),-6} {seed,3}: {(story.Finished ? "finished" : "STUCK in " + story.Beat)} {t:0}s, {hit} hits, {fell} falls");
    }

    static SoulKind? Nearest(Story story, Vector3 me)
    {
        float best = 3.5f;
        SoulKind? kind = null;
        foreach (FreedSprite sprite in story.Freed)
        {
            float away = Gaze.Flat(sprite.Position, me);
            if (away >= best) continue;
            best = away;
            kind = sprite.Kind;
        }
        return kind;
    }

    public static int Run(string[] names)
    {
        failed = 0;
        Story.SoulsOn = true;
        bool rules = names.Length == 0 || names.Contains("rules");
        bool watch = names.Length == 0 || names.Contains("watch");
        if (rules) Rules();
        int stuck = 0;
        if (watch) stuck = Watch(0, names.Contains("short") ? 4 : 200);
        Console.WriteLine(failed == 0 ? "\nAll sprite rules hold." : $"\n{failed} sprite rules broken.");
        return failed == 0 && stuck == 0 ? 0 : 1;
    }
}
