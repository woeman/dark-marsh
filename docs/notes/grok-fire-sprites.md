# Fire sprites

Branch `grok/fire-sprites`. Logic lives in Actors and `tools/playtest`. Unity was not run. Nobody pressed Play. Checks below are from `dotnet run` in `tools/playtest` only.

## What was built

Each cage now deals a kind from the run seed. Breaking a machine still fills `Story.Escapes`. With `Story.SoulsOn` true, the freed sprite bursts for 0.8 s, then rises, hunts, or goes back to work. `Story.Freed` is the list the scene can draw. Hostile sprites have hit bodies; `Archery` tests those before machine blocks, because a broken cage still fills its old blocks.

`SoulsOn` off keeps today's escape and nothing more. The giant is always Rising. Every run has at least one Rising, one Spiteful and one Blank among the five small machines. Recover clears every freed sprite.

Tells come from `SoulTells.Of`, then wobble by up to 10 percent per machine. A tell of zero still shifts by up to a tenth of its full range, so two machines never match. A sleeping crawler still has `TellsOf`. `SpriteJournal.Session` records tells and what came out, never a kind name, and offers one short line after a run.

The watch hunter steps aside from darts, dives when it can, shoots a Blank, and treats machines with their lights out as cheap to walk past.

Optional extras, each in its own commit: a Spiteful dart can spend itself on a living machine; standing still with the bow down for the burst gives a Spiteful sprite a one-in-four chance to rise; a warden's toll calls Blank sprites; the crocodile takes a sprite hanging low over its pool and `EyesLit` stays up for 60 s.

## Numbers a designer may change

| Number | Where |
|---|---|
| Burst 0.8 s, rise 6 s, look-at reach 25 m | `FreedSprites.BurstTime`, `RiseTime`, `RiseReach` |
| Dart 6 m/s, wind-up 0.7 s, reel 1.5 s, Spiteful life 14 s | `FreedSprites.DartSpeed`, `WindUp`, `ReelTime`, `SpiteLife` |
| Blank drift 2 m/s, follow 2.6 m/s, touch 1.2 m, deep water 1.15 m | `FreedSprites.BlankDrift`, `FollowSpeed`, `Touch`, `DeepWater` |
| Rise climb 8 m/s | `FreedSprites` `Climb` |
| Spiteful health 2, Blank health 1, full-draw force 0.97 | `FreedSprites.Sprite` constructor and `Wound` |
| Raised machine health 1, walk ×1.45 | `Automaton.Raise`, `Mourner.Raise`, `Automaton.Tick`, `Mourner.Tick` |
| Tell wobble 10 percent | `Story.Wobble` |
| Mercy one in four | `FreedSprites.Sprite.Burst`, `(Seed + Id) % 4 == 0` |
| Toll pull 6 s | `FreedSprites.Sprite.HearToll` |
| Crocodile take within 8 m, eyes 60 s | `Crocodile.TakeSprite` |
| Base tells | `SoulTells.Of` in `Soul.cs` (shared file; do not edit) |

`Story.SoulsOn` turns the new outcomes off.

## Watch, 200 seeds, each style

Measured on main `38da275` with `dotnet run -- watch 0 200`, then on this branch with `dotnet run -- sprites watch` after parts 2–6 and before the four extras.

| | Finish | Falls / run | Hits / run | Average time |
|---|---|---|---|---|
| Main, hunts | 200/200 (100%) | 0.005 | 0.015 | 129.4 s |
| Main, sneaks | 200/200 (100%) | 0.000 | 0.000 | 110.2 s |
| Sprites, hunts | 200/200 (100%) | 0.000 | 0.045 | 163.4 s |
| Sprites, sneaks | 200/200 (100%) | 0.000 | 0.000 | 136.5 s |

Hits by kind on the sprite watch: Rising 0, Spiteful 9, Blank 0, other 0. Finish stayed at 100 percent. Falls did not rise. No sprite numbers were retuned after that table. The extras were checked with `sprites rules` only; the 200-run table was not run again after them.

`play`, `watch` and `swim` passed after the extras. `sprites rules` passed.

## Hollow.cs join

Do not edit Hollow from this branch. These are the lines the scene needs:

```
story.BowDown = !archery.Aiming;
```

Put that in `Step` after the bow is read, so mercy can see a lowered bow.

```
foreach (FreedSprite sprite in story.Freed) { /* SpriteViews draws sprite */ }
```

`Archery` already reads `story.SpriteHits`. Restart already uses `new Story()`, which now picks a new seed. Recover already clears freed sprites.

After a run, if a line should appear:

```
string line = SpriteJournal.Session.AfterRun();
```

Show `line` only if it is not null. Never print a kind name.

A sleeping crawler should still show `story.TellsOf(i)` on its candles. Chat A owns the look.

If the crocodile's eyes should stay lit: `story.Crocodile.EyesLit`.

## What was not checked

Unity Editor, HDRP, lamps, SpriteViews, Hollow drawing, journal text on screen, and live Play mode. Tells are numbers only until the scene reads them. `Pilot` now seeds `Story` with the watch seed so a run is repeatable.

## Choices

- Parameterless `Story()` uses `Environment.TickCount` plus a run counter. Seeded `Story(int)` is for tests and watch.
- The statue's kind is free. The giant is always Rising and is never a Blank cage.
- Blank sprites ignore the giant as a cage, so the giant's fall does not start a second fight.
- Spiteful sprites pass out at depth 1.15 m and will not follow a diver.
- Zero tells wobble by up to 10 percent of the tell's full range.
- Both watch styles may shoot a hostile sprite. The sneak style still does not shoot machines.
- Mercy needs `Story.BowDown`. Until Hollow sets it, mercy never fires in the scene.
- Deep water already fades a Spiteful sprite; the crocodile take is an extra for any sprite hanging low over the pool.
