using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using DarkMarsh;
using UnityEngine;

/// <summary>
/// Headless verification and binary geometry/texture exporter for the Shaft.
/// Runs offline tests on ShaftWalker, ShaftStory, ShaftWave DSP, wall anti-repetition and triangle budgets,
/// and exports the complete Shaft scene to a binary file for tools/shaft/ShaftRender.py.
/// </summary>
static class ShaftExport
{
    static int Main(string[] args)
    {
        string cmd = args.Length > 0 ? args[0] : "verify";
        if (cmd == "verify") return VerifyAll();
        if (cmd == "export")
        {
            string outPath = args.Length > 1 ? args[1] : "/tmp/shaft_scene.bin";
            ExportScene(outPath);
            return 0;
        }
        Console.Error.WriteLine("Usage: dotnet run -- verify | export <path.bin>");
        return 1;
    }

    static int VerifyAll()
    {
        int failures = 0;
        void Check(bool ok, string label)
        {
            Console.WriteLine((ok ? "PASS  " : "FAIL  ") + label);
            if (!ok) failures++;
        }

        Console.WriteLine("=== 1. ShaftMap Wall Anti-Repetition & Geometry ===");
        int repeats = 0;
        for (int tier = 0; tier < ShaftMap.Tiers; tier++)
            for (int bay = 0; bay < ShaftMap.Bays; bay++)
            {
                int s = ShaftMap.BayStyle(bay, tier);
                if (s == ShaftMap.BayStyle((bay + 1) % ShaftMap.Bays, tier)) repeats++;
                if (tier + 1 < ShaftMap.Tiers && s == ShaftMap.BayStyle(bay, tier + 1)) repeats++;
            }
        Check(repeats == 0, $"Zero adjacent wall bay repetitions (found {repeats})");
        Check(ShaftMap.ChapelCandles().Length == 240, $"Wax Chapel has {ShaftMap.ChapelCandles().Length} candles");

        Console.WriteLine("=== 2. ShaftWalker Movement, 2.5 m Gaps, Fall Respawn & Wall-Safe Camera ===");
        var walker = new ShaftWalker();
        Check(walker.Grounded && walker.LastLedge == ShaftLedge.Rim, "Starts grounded on Rim marsh");

        // Test jumping a 2.5 m gap on flat rim ground with running Space jump!
        var jumpWalker = new ShaftWalker();
        jumpWalker.Position = new Vector3(-24f, ShaftMap.MarshHeight(-24f, -24f), -24f);
        jumpWalker.CameraYaw = 90f;
        for (int i = 0; i < 25; i++)
            jumpWalker.Tick(0.02f, i * 0.02f, new ShaftWalker.Input { Move = new Vector2(0f, 1f), Run = true });
        Vector3 takeoff = jumpWalker.Position;
        jumpWalker.Tick(0.02f, 0.52f, new ShaftWalker.Input { Move = new Vector2(0f, 1f), Run = true, JumpPressed = true });
        Check(jumpWalker.Jumped && !jumpWalker.Grounded, "Space triggers jump cleanly");
        float airTime = 0f;
        for (int i = 0; i < 60 && !jumpWalker.Grounded; i++)
        {
            jumpWalker.Tick(0.02f, 0.54f + i * 0.02f, new ShaftWalker.Input { Move = new Vector2(0f, 1f), Run = true });
            airTime += 0.02f;
        }
        float horizJump = new Vector2(jumpWalker.Position.x - takeoff.x, jumpWalker.Position.z - takeoff.z).magnitude;
        Check(horizJump >= 2.5f && horizJump <= 3.6f, $"Running jump covers {horizJump:0.00} m horizontally in {airTime:0.00} s (target >= 2.50 m)");

        // Test walking off Bell Ledge into the abyss -> fades to black -> wakes on Bell Ledge!
        var fallWalker = new ShaftWalker();
        fallWalker.PlaceOnLedge(ShaftLedge.Bell);
        // Walk east off the spur edge toward Shaft centre (x = 0).
        bool fell = false, woke = false;
        for (int i = 0; i < 420; i++)
        {
            fallWalker.Tick(0.02f, i * 0.02f, new ShaftWalker.Input { Move = new Vector2(0f, 1f), Run = true });
            if (fallWalker.FellIntoHaze) fell = true;
            if (fallWalker.WokeOnLedge) { woke = true; break; }
        }
        Check(fell && woke && fallWalker.LastLedge == ShaftLedge.Bell && Mathf.Abs(fallWalker.Position.y - ShaftMap.BellY) < 0.8f,
            $"Fall into haze faded and woke hunter safely on Bell Ledge ({fallWalker.Position})");

        // Test camera never clips inside solid walls around 360 deg at all 5 ledges.
        int camClips = 0;
        foreach (ShaftLedge l in new[] { ShaftLedge.Bell, ShaftLedge.RootBridge, ShaftLedge.WaxChapel, ShaftLedge.SealedDoor, ShaftLedge.HiddenCamp })
        {
            var cw = new ShaftWalker();
            cw.PlaceOnLedge(l);
            for (int deg = 0; deg < 360; deg += 15)
            {
                cw.CameraYaw = deg;
                cw.Tick(0.02f, deg * 0.01f, default);
                if (ShaftMap.IsInsideSolid(cw.CameraPosition, 0.2f)) camClips++;
            }
        }
        Check(camClips == 0, $"Camera never penetrates solid masonry across all ledges and angles (clips={camClips})");

        // Test edge pullback and downward tip at Rim lip & Root Bridge center.
        var edgeW = new ShaftWalker();
        edgeW.PlaceOnLedge(ShaftLedge.RootBridge);
        float inlandEdge = edgeW.EdgeFactor;
        edgeW.Position = new Vector3(0f, ShaftMap.RootY + 0.85f, 0f);
        for (int i = 0; i < 50; i++) edgeW.Tick(0.02f, i * 0.02f, default);
        Check(edgeW.EdgeFactor > 0.8f && edgeW.RenderedCameraPitch > edgeW.CameraPitch + 12f,
            $"Camera pulls back & tips at drop (edge={edgeW.EdgeFactor:0.00}, tip=+{edgeW.RenderedCameraPitch - edgeW.CameraPitch:0.0} deg, inland={inlandEdge:0.00})");

        // Test P tour runs smoothly without NaN or getting stuck.
        var tourW = new ShaftWalker();
        tourW.SetTouring(true);
        for (int i = 0; i < 2000; i++) tourW.Tick(0.03f, i * 0.03f, default);
        Check(!float.IsNaN(tourW.Position.x) && tourW.Position.y < -4f, $"P slow tour descends Shaft cleanly (reached y={tourW.Position.y:0.0} m)");

        Console.WriteLine("=== 3. ShaftStory Interactive Events ===");
        var story = new ShaftStory();

        // 3a. Bell toll via arrow stops all city lights for exact 11 seconds, then resumes.
        float clockBefore = story.StreetClock;
        Vector3 shootFrom = new Vector3(-13.5f, ShaftMap.BellY + 1.5f, 0f);
        Vector3 toBell = (ShaftMap.BellPos - shootFrom).normalized;
        story.LooseArrow(shootFrom, toBell, 1f);
        bool tolled = false;
        for (int i = 0; i < 40; i++)
        {
            story.Tick(0.02f, new Vector3(-13.5f, ShaftMap.BellY, 0f), 0f, false, toBell, 1.15f, false, false, false, shootFrom);
            if (story.BellTolledThisFrame) { tolled = true; break; }
        }
        Check(tolled && story.CityLightsPaused && Mathf.Abs(story.CityPauseTimer - 11f) < 0.05f,
            $"Arrow tolled Great Bell and halted city lights for {story.CityPauseTimer:0.00} s");
        float frozenClock = story.StreetClock;
        for (int i = 0; i < 540; i++) // 10.8 seconds -> still frozen!
            story.Tick(0.02f, Vector3.zero, 0f, false, Vector3.forward, 1.15f, false, false, false, Vector3.zero);
        bool stayedFrozen = Mathf.Abs(story.StreetClock - frozenClock) < 1e-5f && story.CityLightsPaused;
        for (int i = 0; i < 25; i++) // +0.5 s -> past 11 s -> resumed!
            story.Tick(0.02f, Vector3.zero, 0f, false, Vector3.forward, 1.15f, false, false, false, Vector3.zero);
        Check(stayedFrozen && !story.CityLightsPaused && story.StreetClock > frozenClock + 0.1f,
            $"City lights froze for full 11 s then resumed cleanly (clock {frozenClock:0.00} -> {story.StreetClock:0.00})");

        // 3b. Root Bridge 10-second stillness syncs root pulse to hunter heartbeat.
        var rootStory = new ShaftStory();
        Vector3 onBridge = new Vector3(0f, ShaftMap.RootY + 0.85f, 0f);
        float startHz = rootStory.RootPulseRateHz;
        for (int i = 0; i < 520; i++) // 10.4 seconds standing still
            rootStory.Tick(0.02f, onBridge, 0f, false, Vector3.forward, 1.22f, false, false, false, onBridge);
        Check(rootStory.RootPulseSynced && Mathf.Abs(rootStory.RootPulseRateHz - 1.22f) < 0.02f,
            $"Root Bridge pulse synced after 10 s ({startHz:0.00} Hz -> {rootStory.RootPulseRateHz:0.00} Hz)");

        // 3c. Wax Chapel: turning away snuffs 1 candle, NEVER the same one twice.
        var chapelStory = new ShaftStory();
        var snuffed = new HashSet<int>();
        Vector3 inChapel = new Vector3(16.8f, ShaftMap.ChapelY, 0f);
        for (int turn = 0; turn < 15; turn++)
        {
            chapelStory.Tick(0.05f, inChapel, 0f, false, Vector3.right, 1.15f, false, false, false, inChapel);
            chapelStory.Tick(0.05f, inChapel, 0f, false, Vector3.left, 1.15f, false, false, false, inChapel);
            if (chapelStory.CandleSnuffedIndex >= 0) snuffed.Add(chapelStory.CandleSnuffedIndex);
        }
        Check(snuffed.Count == 15 && chapelStory.LitCandleCount == 225,
            $"Wax Chapel snuffed 15 unique candles on 15 turn-aways (unique={snuffed.Count}, lit={chapelStory.LitCandleCount})");

        // 3d. Sealed Door knocks back N + 1 times.
        var doorStory = new ShaftStory();
        Vector3 atDoor = ShaftMap.DoorKnockSpot;
        // Knock 3 times -> expect 4 knocks back.
        for (int k = 0; k < 3; k++)
            doorStory.Tick(0.25f, atDoor, 0f, false, Vector3.back, 1.15f, false, false, true, atDoor);
        int replies = 0;
        for (int i = 0; i < 320; i++)
        {
            doorStory.Tick(0.02f, atDoor, 0f, false, Vector3.back, 1.15f, false, false, false, atDoor);
            if (doorStory.DoorReplyKnockedThisFrame) replies++;
        }
        Check(replies == 4, $"Sealed Door answered 3 knocks with {replies} knocks (N+1)");

        // 3e. Wall Crawler ignores hunter until shot, then provokes.
        var crawlStory = new ShaftStory();
        Vector3 nearCrawl = crawlStory.CrawlerPosition + Vector3.up * 1.5f;
        for (int i = 0; i < 100; i++)
            crawlStory.Tick(0.05f, nearCrawl, 0f, false, Vector3.forward, 1.15f, false, false, false, nearCrawl);
        bool calmBefore = !crawlStory.CrawlerProvoked;
        crawlStory.ShootCrawler(1f);
        Check(calmBefore && crawlStory.CrawlerProvoked && !crawlStory.CrawlerBroken,
            "Wall Crawler ignored hunter when unprovoked, then turned hostile when shot");

        // 3f. Pale six-winged flock circles calmly at ~80 m down, then scatters when the Great Bell tolls.
        var flockStory = new ShaftStory();
        flockStory.Tick(1f, Vector3.zero, 0f, false, Vector3.forward, 1.15f, false, false, false, Vector3.zero);
        float calmMeanY = 0f, calmMeanR = 0f;
        foreach (Vector3 wp in flockStory.WingedPositions) { calmMeanY += wp.y; calmMeanR += new Vector2(wp.x, wp.z).magnitude; }
        calmMeanY /= flockStory.WingedPositions.Length; calmMeanR /= flockStory.WingedPositions.Length;
        flockStory.StrikeBell(1f);
        for (int i = 0; i < 40; i++) flockStory.Tick(0.05f, Vector3.zero, 0f, false, Vector3.forward, 1.15f, false, false, false, Vector3.zero);
        float scatterMeanR = 0f;
        foreach (Vector3 wp in flockStory.WingedPositions) scatterMeanR += new Vector2(wp.x, wp.z).magnitude;
        scatterMeanR /= flockStory.WingedPositions.Length;
        Check(Mathf.Abs(calmMeanY - ShaftLife.WingedOrbitY) < 4f && flockStory.WingedScattered && scatterMeanR > calmMeanR + 3.5f,
            $"Pale six-winged flock circles at {calmMeanY:0.0} m (r={calmMeanR:0.0} m) and scatters on bell toll (r={scatterMeanR:0.0} m)");

        // 3g. Hidden fifth ledge behind the falling water is walkable and its mooring rope slowly winds down into the haze.
        bool campFloor = ShaftMap.TrySupport(ShaftMap.CampCentre + Vector3.up * 0.4f, out float campY, out ShaftLedge campLedge);
        var ropeStory = new ShaftStory();
        int creaks = 0;
        for (int i = 0; i < 200; i++) // 10 seconds
        {
            ropeStory.Tick(0.05f, ShaftMap.CampCentre, 0f, false, Vector3.forward, 1.15f, false, false, false, ShaftMap.CampCentre);
            if (ropeStory.RopeWinchCreakedThisFrame) creaks++;
        }
        Check(campFloor && campLedge == ShaftLedge.HiddenCamp && Mathf.Abs(campY - ShaftMap.CampY) < 0.05f && ropeStory.MooringRopePaidOut > 1.2f && creaks >= 2,
            $"Hidden fifth ledge camp walkable (y={campY:0.0} m) and mooring rope wound in {ropeStory.MooringRopePaidOut:0.00} m ({creaks} winch tugs)");

        Console.WriteLine("=== 4. ShaftWave Audio Synthesis Audit ===");
        var clips = new (string name, bool loop, Func<float[]> gen)[]
        {
            ("pipe-0", true, () => ShaftWave.PipeBreath(0)),
            ("pipe-3", true, () => ShaftWave.PipeBreath(3)),
            ("water-abyss", true, ShaftWave.WaterAbyss),
            ("rain-above", true, ShaftWave.RainAbove),
            ("sub-note", true, ShaftWave.SubNote),
            ("deep-hammers", true, ShaftWave.DeepHammers),
            ("great-bell", false, ShaftWave.GreatBell),
            ("root-pulse", false, ShaftWave.RootPulse),
            ("candle-snuff", false, ShaftWave.CandleSnuff),
            ("player-knock", false, ShaftWave.PlayerKnock),
            ("door-reply", false, ShaftWave.DoorReplyKnock),
            ("step-stone", false, ShaftWave.StepStone),
            ("step-root", false, ShaftWave.StepRoot),
            ("wing-scatter", false, ShaftWave.WingScatter),
            ("rope-creak", false, ShaftWave.RopeCreak)
        };
        int badAudio = 0;
        foreach (var (name, loop, gen) in clips)
        {
            float[] buf = gen();
            double peak = 0, sq = 0, sum = 0;
            for (int i = 0; i < buf.Length; i++)
            {
                float x = buf[i];
                if (float.IsNaN(x) || float.IsInfinity(x)) { badAudio++; break; }
                peak = Math.Max(peak, Math.Abs(x));
                sq += x * x; sum += x;
            }
            double seam = loop ? Math.Abs(buf[0] - buf[buf.Length - 1]) : Math.Max(Math.Abs(buf[0]), Math.Abs(buf[buf.Length - 1]));
            double rms = Math.Sqrt(sq / buf.Length);
            double dc = Math.Abs(sum / buf.Length);
            Console.WriteLine($"  audio {name,-14} {(loop ? "loop" : "shot")} {buf.Length / (double)ShaftWave.Rate,4:0.0}s peak={peak:0.00} rms={rms:0.000} dc={dc:0.0000} seam={seam:0.000}");
            if (peak < 0.1 || peak > 1.01 || dc > 0.015 || seam > 0.08) badAudio++;
        }
        Check(badAudio == 0, $"All {clips.Length} procedural audio clips valid, normalized and seamless");

        Console.WriteLine("=== 5. Triangle Budget Audit ===");
        var sw = Stopwatch.StartNew();
        var shaft = new ShaftModel();
        sw.Stop();
        int shaftTris = CountTriangles(shaft, true);
        int hunterTris = CountTriangles(new HunterModel(), false);
        int crawlerTris = CountTriangles(new AutomatonModel(AutomatonKind.Crawler), false);
        int treesTris = 0;
        var treeCache = new int[Props.TreeKinds];
        for (int k = 0; k < treeCache.Length; k++) treeCache[k] = CountTriangles(Props.Tree(k), false);
        foreach (MarshMap.Spot spot in ShaftMap.MarshTrees()) treesTris += treeCache[spot.Kind % treeCache.Length];
        int totalTris = shaftTris + hunterTris + crawlerTris + treesTris;
        Console.WriteLine($"  ShaftModel built in {sw.ElapsedMilliseconds} ms: {shaftTris:N0} tris");
        Console.WriteLine($"  Top Marsh Trees (42): {treesTris:N0} tris | Hunter: {hunterTris:N0} tris | Crawler: {crawlerTris:N0} tris");
        Console.WriteLine($"  TOTAL ENTIRE SCENE: {totalTris:N0} tris (budget: < 900,000 in view)");
        Check(totalTris < 900000, $"Total entire scene ({totalTris:N0} tris) is strictly under 900,000 triangle view budget!");

        // Verify Part 7.1 weather rain falls past hunter and vanishes cleanly before reaching the bottom.
        bool passedHunter = false, reachedBottom = false;
        for (int step = 0; step < 60; step++)
        {
            ShaftLife.PoseRain(shaft.Rain, step * 0.1f);
            foreach (Part rp in shaft.Rain)
            {
                if (rp.Hidden) continue;
                if (rp.Position.y < -10f && rp.Position.y > -45f) passedHunter = true;
                if (rp.Position.y <= ShaftLife.RainVanishY) reachedBottom = true;
            }
        }
        Check(passedHunter && !reachedBottom, $"Weather rain falls past hunter and evaporates above Y={ShaftLife.RainVanishY:0} m (never reaches bottom)");

        // Verify Part 7.4 standalone smaller flooded shaft mouth model for the Hollow (model only).
        Rig mouth = ShaftModel.FloodedMouth();
        int mouthTris = CountTriangles(mouth, false);
        bool mouthValid = mouthTris > 4000 && mouthTris < 30000;
        foreach (Part mp in mouth.Parts)
            foreach (Shape ms in mp.Shapes.Values)
                foreach (Vector3 mv in ms.Vertices)
                    if (float.IsNaN(mv.x) || float.IsNaN(mv.y) || float.IsNaN(mv.z)) mouthValid = false;
        Check(mouthValid, $"Standalone Hollow FloodedMouth model valid ({mouthTris:N0} tris, model-only)");

        Console.WriteLine(failures == 0 ? "ALL CHECKS PASSED." : $"{failures} CHECK(S) FAILED.");
        return failures == 0 ? 0 : 1;
    }

    static int CountTriangles(Rig rig, bool printBreakdown)
    {
        int total = 0;
        var byGroup = new Dictionary<string, int>();
        foreach (Part p in rig.Parts)
        {
            int partTris = 0;
            foreach (Shape s in p.Shapes.Values) partTris += s.Triangles.Count / 3;
            total += partTris;
            if (!printBreakdown || partTris == 0) continue;
            string key = p.Name.Split(' ')[0];
            byGroup.TryGetValue(key, out int prev);
            byGroup[key] = prev + partTris;
        }
        if (printBreakdown)
            foreach (var kv in byGroup) Console.WriteLine($"    {kv.Key,-18} {kv.Value,8:N0} tris");
        return total;
    }

    static void ExportScene(string path)
    {
        var shaft = new ShaftModel();
        var story = new ShaftStory();
        // Pose the Crawler midway along its WNW bay climb so it sits squarely on dark carved stonework!
        story.Tick(11.5f, ShaftMap.Start, 0f, false, Vector3.forward, 1.15f, false, false, false, ShaftMap.Start);
        ShaftLife.PoseFallingDrops(shaft.FallingDrops, 2.4f);
        ShaftLife.PoseRain(shaft.Rain, 2.4f);
        ShaftLife.PoseCityLights(shaft.CityLights, 12.5f);
        ShaftLife.PoseWingedFlock(shaft.WingedFlock, story.WingedPositions, story.WingedEulers, story.WingedFlaps);
        ShaftLife.PoseMooringRope(shaft.MooringRope, story.MooringRopePaidOut, story.MooringRollerDeg);
        // Pose the Great Bell slightly canted so its crack and clapper catch rim light cleanly.
        shaft.GreatBell.Euler = new Vector3(0f, 0f, 5f);

        var hunter = new HunterModel();
        hunter.Apply(new HunterModel.Pose { Time = 1.2f });

        var crawler = new AutomatonModel(AutomatonKind.Crawler);
        crawler.Apply(story.CrawlerPose);

        var treeTemplates = new Rig[Props.TreeKinds];
        for (int k = 0; k < treeTemplates.Length; k++) treeTemplates[k] = Props.Tree(k);

        var slots = new SortedSet<Slot>();
        var pieces = new List<Action>();
        using var w = new BinaryWriter(File.Create(path));
        void Text(string s) { byte[] b = Encoding.UTF8.GetBytes(s); w.Write(b.Length); w.Write(b); }

        void EmitRig(string prefix, Rig rig, Frame root, float scale, bool isShaft)
        {
            var hidden = new HashSet<Part>();
            foreach (Part part in rig.Parts)
            {
                if (part.Hidden || part.Parent >= 0 && hidden.Contains(rig.Parts[part.Parent])) { hidden.Add(part); continue; }
                Frame frame = rig.FrameOf(part);
                foreach (KeyValuePair<Slot, Shape> kv in part.Shapes)
                {
                    if (kv.Value.Triangles.Count == 0) continue;
                    slots.Add(kv.Key);
                    string matKey = ResolveMaterialKey(isShaft, part.Name, kv.Key);
                    string objName = prefix + "/" + part.Name + "/" + kv.Key;
                    Shape shape = kv.Value;
                    pieces.Add(() =>
                    {
                        Text(objName);
                        Text(matKey);
                        Vector3[] normals = shape.Normals();
                        w.Write(shape.Vertices.Count);
                        for (int i = 0; i < normals.Length; i++)
                        {
                            Vector3 p = root.Point(frame.Point(shape.Vertices[i]) * scale);
                            Vector3 n = root.Direction(frame.Direction(normals[i]));
                            w.Write(p.x); w.Write(p.y); w.Write(p.z);
                            w.Write(n.x); w.Write(n.y); w.Write(n.z);
                            w.Write(shape.Uvs[i].x); w.Write(shape.Uvs[i].y);
                        }
                        w.Write(shape.Triangles.Count);
                        foreach (int idx in shape.Triangles) w.Write(idx);
                    });
                }
            }
        }

        EmitRig("shaft", shaft, Frame.Identity, 1f, true);
        // Single Hunter posed at the South Rim overlooking the Shaft (matching real runtime 1-hunter triangle budget).
        Vector3 rimHunterPos = new Vector3(0.4f, ShaftMap.MarshHeight(0.4f, -19.2f), -19.2f);
        EmitRig("hunter", hunter, Frame.At(rimHunterPos, new Vector3(0f, 0f, 0f)), 1f, false);

        // Place the Wall Crawler at its active climbing spot on the open WNW shaft wall!
        Frame crawlFrame = Frame.Facing(story.CrawlerPosition, story.CrawlerForward, story.CrawlerUp);
        EmitRig("crawler", crawler, crawlFrame, 1f, false);

        // Emit all 42 drowned marsh trees around the top rim.
        int ti = 0;
        foreach (MarshMap.Spot spot in ShaftMap.MarshTrees())
            EmitRig("tree_" + (ti++), treeTemplates[spot.Kind % treeTemplates.Length], Frame.At(spot.Position, new Vector3(0f, spot.Turn, 0f)), spot.Size, false);

        w.Write(pieces.Count);
        foreach (Action emit in pieces) emit();

        // Write materials table: standard DarkMarsh Slots + custom Shaft cold-violet/cold-white variants!
        var matEntries = new List<(string key, string kind, float[] vals)>();
        var kinds = new SortedSet<string>();
        foreach (Slot slot in slots)
        {
            Surfaces.Look look = Surfaces.For(slot);
            Color glow = Surfaces.Glow(slot);
            kinds.Add(look.Surface);
            // Keep WetBark earthy & tactile rather than mirror-plastic under steep grazing up-light.
            float smooth = slot == Slot.WetBark ? 0.36f : look.Smooth;
            matEntries.Add((slot.ToString(), look.Surface, new[]
            {
                look.Colour.r, look.Colour.g, look.Colour.b, smooth, look.Metal, look.Bump, look.Tile,
                glow.r, glow.g, glow.b, Surfaces.GlowTextured(slot) ? 1f : 0f, Surfaces.Cutout(slot) ? 1f : 0f
            }));
        }
        // Custom Shaft material overrides matching ShaftScene.BuildShaftMaterials()!
        kinds.Add("stone"); kinds.Add("glass"); kinds.Add("flame"); kinds.Add("plain"); kinds.Add("bark");
        matEntries.Add(("ShaftColdStone", "stone", new[] { 0.34f, 0.35f, 0.44f, 0.22f, 0f, 1.85f, 1f, 0f, 0f, 0f, 0f, 0f }));
        matEntries.Add(("ShaftRootBark", "bark", new[] { 0.16f, 0.13f, 0.11f, 0.32f, 0f, 2.2f, 1.6f, 0f, 0f, 0f, 0f, 0f }));
        matEntries.Add(("ShaftColdGlass", "glass", new[] { 0.78f, 0.88f, 1.0f, 0.90f, 0.10f, 0.9f, 1f, 2.2f, 2.7f, 4.0f, 0f, 0f }));
        matEntries.Add(("ShaftVioletBiolum", "flame", new[] { 0.30f, 0.12f, 0.72f, 0.45f, 0f, 0.6f, 1f, 1.45f, 0.55f, 4.2f, 0f, 0f }));
        matEntries.Add(("ShaftCityLight", "plain", new[] { 0.96f, 0.92f, 1.0f, 0.8f, 0f, 0f, 1f, 26.0f, 22.0f, 38.0f, 0f, 0f }));
        matEntries.Add(("ShaftStillCandle", "plain", new[] { 1.0f, 0.92f, 0.74f, 0.8f, 0f, 0f, 1f, 7.5f, 5.2f, 2.2f, 0f, 0f }));
        matEntries.Add(("ShaftWater", "plain", new[] { 0.55f, 0.64f, 0.84f, 0.95f, 0f, 0f, 1f, 0.08f, 0.08f, 0.18f, 0f, 0f }));
        matEntries.Add(("ShaftWingBody", Surfaces.For(Slot.OldBone).Surface, new[] { 0.24f, 0.22f, 0.30f, 0.38f, 0f, 1.0f, 1f, 0.02f, 0.015f, 0.05f, 0f, 0f }));
        matEntries.Add(("ShaftWingMembrane", "plain", new[] { 0.84f, 0.84f, 0.96f, 0.45f, 0f, 0f, 1f, 0.16f, 0.14f, 0.28f, 0f, 0f }));
        matEntries.Add(("ShaftWingLight", "plain", new[] { 0.94f, 0.90f, 1.0f, 0.8f, 0f, 0f, 1f, 2.4f, 2.1f, 3.1f, 0f, 0f }));

        w.Write(matEntries.Count);
        foreach (var m in matEntries)
        {
            Text(m.key); Text(m.kind);
            foreach (float f in m.vals) w.Write(f);
        }

        w.Write(kinds.Count);
        foreach (string kind in kinds)
        {
            bool bumpy = Surfaces.Paint(kind, out Color32[] pixels, out Color32[] bumps);
            Text(kind);
            w.Write(Surfaces.Resolution(kind));
            w.Write(bumpy);
            foreach (Color32 c in pixels) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
            if (bumpy) foreach (Color32 c in bumps) { w.Write(c.r); w.Write(c.g); w.Write(c.b); w.Write(c.a); }
        }

        // Write Crawler world pose at end so Shot 10 aims cleanly right at it!
        w.Write(story.CrawlerPosition.x); w.Write(story.CrawlerPosition.y); w.Write(story.CrawlerPosition.z);
        w.Write(story.CrawlerLightDir.x); w.Write(story.CrawlerLightDir.y); w.Write(story.CrawlerLightDir.z);

        Console.WriteLine($"Exported {pieces.Count} mesh pieces, {matEntries.Count} materials to {path}");
    }

    static string ResolveMaterialKey(bool isShaft, string partName, Slot slot)
    {
        if (!isShaft) return slot.ToString();
        if (partName == "ShaftWaterLip" || partName.StartsWith("ShaftWaterDrop") || partName.StartsWith("ShaftRain")) return "ShaftWater";
        if (partName.StartsWith("ShaftWinged"))
        {
            if (slot == Slot.Wax) return "ShaftWingMembrane";
            if (slot == Slot.Sprite) return "ShaftWingLight";
            if (slot == Slot.Pupil) return "Pupil";
            return "ShaftWingBody";
        }
        if (partName.StartsWith("CityLight")) return "ShaftCityLight";
        if (partName.StartsWith("ChapelFlame")) return "ShaftStillCandle";
        if (slot == Slot.Glass) return "ShaftColdGlass";
        if (slot == Slot.Sprite) return "ShaftVioletBiolum";
        if (slot == Slot.Stone) return "ShaftColdStone";
        if (slot == Slot.WetBark || slot == Slot.Bark) return "ShaftRootBark";
        return slot.ToString();
    }
}
