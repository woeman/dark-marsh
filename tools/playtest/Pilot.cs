using System;
using System.Collections.Generic;
using System.Linq;
using DarkMarsh;
using UnityEngine;

/// <summary>Lets the autopilot of the watch mode play whole runs at uneven frame rates, and reports how each one went.</summary>
static class Pilot
{
    const float Limit = 700f;

    public static int Run(int first, int count)
    {
        int stuck = 0;
        for (int seed = first; seed < first + count; seed++)
            foreach (bool hunts in new[] { true, false }) if (!Watch(seed, hunts)) stuck++;
        Console.WriteLine(stuck == 0 ? "Every run reached the ending." : $"{stuck} runs did not finish.");
        return stuck;
    }

    static bool Watch(int seed, bool hunts)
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
        var crocodileBody = new CrocodileBody(crocodile, story.Crocodile);
        bow.Include(crocodileBody);
        var pilot = new Autopilot(story, giantBody, bodies, statue, hunts);
        motion.PlaceAt(MarshMap.Start);

        var random = new System.Random(seed);
        // Some start late and anywhere, as they do when a player hands over. In others the person watching turns the camera.
        bool late = seed % 4 == 3, meddles = seed % 4 == 2;
        if (late)
        {
            for (int i = random.Next(1, 5); i > 0; i--) story.Skip();
            Vector3 at;
            do at = new Vector3(random.Next(-45, 46), 0f, random.Next(-50, 20)); while (FogRing.Rest.Inside(at) < 6f || (MarshMap.PushOut(at, 0.4f) - at).sqrMagnitude > 0f);
            motion.PlaceAt(at);
        }
        var beats = new List<string>();
        Vector3 eye = motion.Position + Vector3.up * 2f;
        float yaw = -20f, pitch = 8f, aim = 0f, down = 0f, time = 0f, swim = 0f, still = 0f, longest = 0f, seen = 0f;
        int hits = 0, falls = 0, shots = 0, wounds = 0, taken = 0, bitten = 0, dives = 0;
        // And some begin in the crocodile's water, with it close by.
        if (seed % 4 == 1)
        {
            bool lake = seed % 8 == 5;
            if (lake) for (int i = 0; i < 2; i++) story.Skip();
            motion.PlaceAt(lake ? new Vector3(50f + random.Next(-3, 4), 0f, 10f) : new Vector3(24f, 0f, -52f + random.Next(-3, 4)));
        }
        while (!story.Finished && time < Limit)
        {
            float dt = seed == 0 ? 1f / 60f : 1f / random.Next(30, 120);
            time += dt;
            bool looks = meddles && time % 20f < 3f;
            if (looks) yaw += 80f * dt;
            pilot.Tick(dt, motion, bow, eye, looks, ref yaw, ref pitch);
            if (down <= 0f && pilot.Dive != motion.Diving && motion.ToggleDive() && motion.Diving) dives++;
            motion.Held = down > 0f ? null : story.Crocodile.Grip;
            motion.Tick(dt, time, down > 0f ? Vector3.zero : pilot.Wish, pilot.Run, story.Ring, bow.Aiming, Mathf.Atan2(bow.Launch.x, bow.Launch.z) * Mathf.Rad2Deg, pilot.Sneak);
            motion.Position = story.KeepOut(motion.Position);
            Presence presence = motion.Presence;
            if (down > 0f) { presence.Hidden = true; presence.Stir = 0f; }
            presence.View = eye;
            presence.ViewYaw = yaw;
            presence.ViewHalf = 44.6f;
            story.Tick(dt, presence);
            if (story.BeatChanged) beats.Add($"{story.Beat} {time:0}s");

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

            Frame view = Frame.At(Vector3.zero, new Vector3(pitch, yaw, 0f));
            bow.Tick(dt, motion.Position, pilot.Hold, pilot.Cancel, down <= 0f && motion.Pose.Swim < 0.3f && motion.Pose.Stagger < 0.5f, eye, view.Z, story);
            if (bow.Loosed) shots++;
            foreach (Strike strike in bow.Strikes)
                if (strike.What == Struck.WeakPoint) wounds++;
                else
                {
                    story.Hear(strike.Point, 16f);
                    if (strike.What == Struck.Water) story.Crocodile.Hear(strike.Point);
                }
            if (story.Mourner.Landed) taken++;
            if (story.Crocodile.Bit) bitten++;
            if (story.HunterHit)
            {
                hits++;
                if (story.DeckStruck) motion.Knock(story.MachinePosition, 17f);
                else motion.Knock(story.ImpactPoint);
                if (story.Health <= 0) { falls++; down = 2.4f; }
            }
            if (down > 0f && (down -= dt) <= 0f) { motion.PlaceAt(story.WakePoint); story.Recover(); }

            // The scene's camera, without its shake and its step back from giants.
            aim = Mathf.MoveTowards(aim, bow.Aiming ? 1f : 0f, dt * 4f);
            float close = Mathf.SmoothStep(0f, 1f, aim);
            eye = motion.Position + Vector3.up * (Mathf.Lerp(1.55f, 1.75f, motion.Pose.Swim) - 0.35f * motion.Pose.Crouch * (1f - close) + motion.Sunk)
                + view.X * Mathf.Lerp(0.55f, 0.62f, close) + view.Y * Mathf.Lerp(0.15f, 0.22f, close) - view.Z * Mathf.Lerp(5.2f, 2.2f, close);
            eye.y = Mathf.Max(eye.y, Mathf.Max(0.35f, MarshMap.Height(eye.x, eye.z) + 0.4f));

            if (motion.Swimming) swim += dt;
            if (story.Hunted) seen += dt;
            still = motion.Speed < 0.3f && !bow.Aiming ? still + dt : 0f;
            longest = Mathf.Max(longest, still);
        }
        Console.WriteLine($"{(hunts ? "hunts" : "sneaks"),-6} {seed,3}: {(story.Finished ? "finished" : "STUCK in " + story.Beat)} {time:0}s, {hits} hits, {falls} falls, taken by the statue {taken}, bitten {bitten}, chased {seen:0}s, "
            + $"arrows {wounds}/{shots}, swam {swim:0}s, {dives} dives, longest stop {longest:0}s, giant {(story.Weak.Sum() <= 0f ? "down" : "standing")} | {string.Join(", ", beats)}");
        return story.Finished;
    }
}
