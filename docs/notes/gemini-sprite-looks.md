# Dark Marsh — Sprite Looks & Stage Notes (`gemini/sprite-looks`)

## 1. Honest Verification Status (What Ran in Unity vs What Did Not)

- **Unity Editor was NOT opened or played.** Before touching Unity, free disk space on the host was **8.42 GB (7.84 GiB)** — below the 15 GB minimum required to import an HDRP project safely. Per instructions, Unity Editor import and Play mode were skipped, so **live Unity GPU frame times were not measured** and **no visuals or audio were seen/heard inside the Unity Editor window**.
- **What WAS verified directly:**
  1. **Unity 6000.7.1f1 + HDRP + InputSystem C# compilation**: every player script (`49` files), editor play-mode script (`49` files), and editor tool (`2` files) was compiled against the installed Unity `6000.7.1f1` engine/editor managed assemblies and compiled HDRP/InputSystem packages with **0 errors and 0 warnings**.
  2. **Playtest simulation (`tools/playtest -- play`)**: full automated rule suite passes cleanly (`All rules hold.` — careful hunter `0` hits, careless walker `1` hit, runner `3` hits / `1` fall, all 5 small machines release their sprites, all waking places dry and clear).
  3. **Scene mesh/renderer/build-time profiling**: measured exact renderer counts, unique meshes, triangle counts, and CPU rig build times directly on the C# scene builders before and after optimization.
  4. **Procedural audio synthesis check**: executed `SpriteVoices.BurstFlash()`, `RisingChoir()`, `SpitefulInhale()`, and `CoolingTick()` at `44,100 Hz` mono, checking for `NaN`/`Inf`, headroom/clipping, and 6-slice RMS envelope shapes.
  5. **Offline Blender 5.3.1 Cycles visual inspection (3 critique rounds)**: exported the exact C# procedural rigs, textures, stage mud/water bank, trees, stone monolith, tells, and all three freed-sprite states; rendered and visually inspected all 4×3 before/after contact sheets and 1280×720 hero views across three full critique-and-fix passes.

---

## 2. What Was Built (Commit by Commit on `gemini/sprite-looks`)

1. **Part 1 — LookBook & Hollow Optimization (`513c1d3`)**:
   - Added [LookBook.cs](../../unity/Assets/DarkMarsh/Editor/LookBook.cs) (+ `.meta`): menu `"Dark Marsh > Look book"` and CLI entry point `DarkMarsh.EditorTools.LookBook.RunFromCommandLine` (runs without `-batchmode` / `-nographics`), enters watch mode, captures 12 set moments as 1280×720 sRGB JPGs overwriting `docs/notes/look-book/`, and writes Console errors/warnings, average frame time, and slowest 1-second window to `docs/notes/look-book/report.txt`.
   - Optimized `RigView.cs`, `Hollow.cs`, `Atmosphere.cs`, `Materials.cs`, `ArrowViews.cs`, `EscapeViews.cs`, `CrocodileView.cs`, and the procedural model builders (`HunterModel`, `MachineModel`, `AutomatonModel`, `MournerModel`, `KingModel`, `Props`, `Ornament`, `GothicCraft`): combined per-part slots into multi-submesh meshes, merged static props and 45 m tree / 30 m reed / lamp-pole chunks while preserving exact smooth-group normals, shared meshes across identical Crawler/Warden/Arrow/Escape rigs, enabled GPU instancing, dirty-checked `RigView.Sync()`, and added fog-distance renderer/shadow/light culling.
2. **Part 2 — Shared Definitions (`f550765`)**:
   - Added [Soul.cs](../../unity/Assets/DarkMarsh/Scripts/Actors/Soul.cs) (+ `.meta`) with the exact shared enums and structs (`SoulKind`, `SpritePhase`, `SoulTells`, `FreedSprite`).
3. **Part 3 — Machine Clues Readable at 12 m (`5f4763f`)**:
   - Implemented `Show(SoulTells tells, float dt)` on `MachineRig` (inherited by Crawler, Warden, Statue `MournerModel`, and Giant `MachineModel`) and `SpriteBody.Show(...)`:
     - **Individual sculpted candle flames** (`AddFlame`): each wick animates independently; `Flicker = 0` freezes every flame dead upright (uncanny stillness); `Flicker = 1` whips flames violently across 45–58° with deep dips and brief wink-outs.
     - **Vent steam breaths** (`AddVent` / `DrainBreaths`): steady clock (all vents pulsing in exact metronome unison), slow sleeper (gentle unhurried breaths), or panicked animal (erratic double-gasps and uneven bursts).
     - **Crooked wired masks** (`ApplyMaskTilt`): dedicated `mask` / `maskMount` pivots tilt the pale face/mask on its wires without warping the outer stone hood on the Statue.
     - **Caged sprite pose**: Rising paces and gazes upward; Spiteful throws itself against the bars watching the hunter; Blank stands rigid facing forward with hands flat at its sides.
4. **Part 4 — Three Ways Out (`71d889f`)**:
   - Added [SpriteViews.cs](../../unity/Assets/DarkMarsh/Scripts/Scene/SpriteViews.cs) (+ `.meta`), keeping `EscapeViews.cs` intact as the fallback.
   - **Bursting (all kinds identical)**: bends nearest machine cage bars outward, triggers one hard orange marsh-lighting flash + radial starburst glow, followed by a dead beat of silence (`QuietFactor` spikes to `0.96`).
   - **Rising**: blends smoothly from orange to pale gold, opens a dual-layer striated cathedral column of light through the fog, bows surrounding reeds outward, spreads luminous water rings, lifts fine golden ash upward in a spiral, and reveals a pure 3D sculpted **calm human face** for 1.0 s during ascent.
   - **Spiteful**: blinding incandescent white core framed by fierce arterial crimson-red outer flame spines/fingers/jaw, mouth hinged unnaturally wide, coils back into a taut drawn-bow arc before darting (`WindingUp` -> `Striking`), stamps procedural 5-finger **burning handprints on bark and stone** that cool from white-hot to crimson ember over exact 10.0 seconds, and burns out leaving **only a gaunt burning hand** for a moment.
   - **Blank**: turns cold, deep, dead-even violet with zero light flicker, removes skeletal ribs and wild crown flames in favor of a smooth featureless face, fluted frozen-fire crest, and continuous upright fire pillar; on `Returning`, climbs into the empty cage as the iron bars close by themselves and the candles light one by one in order.
   - **Procedural C# voices (`SpriteVoices`)**: `BurstFlash` (wrenching iron + fiery boom + dead silence beat), `RisingChoir` (one held low D3 choir note blooming into a 7-voice cathedral chord), `SpitefulInhale` (tight climbing breath drawn in and cut off at peak tension with zero exhale), and Blank silence (`QuietFactor` hushes `Sounds.Tick` and `Haunting.Tick` within 32 m, total silence within 14 m).
5. **Part 5 — Sprite Stage & Three Visual Critique Rounds (`a533644`)**:
   - Added `"Dark Marsh > Sprite stage"` (and CLI `LookBook.RunSpriteStageFromCommandLine`) to `Editor/LookBook.cs`: standalone dark mud bank and water with reeds, a drowned tree trunk (bark), and a carved stone monolith (stone); keys `1–4` pick the machine, `5–7` pick the kind, `B` breaks/resets the cage driving `SpriteViews` with synthetic `FreedSprite` timelines (zero dependency on Grok's branch), `I/J/K/L` turn the camera, and `P` saves 1280×720 4×3 before/after picture sheets to `docs/notes/look-book/`.
   - Kept all on-screen labels neutral (`Kind 1/2/3`, never displaying forbidden secret terms or designer kind names).
   - Completed 3 full visual critique-and-fix passes (27 fixes logged below) and saved the final sheets and hero shots in `docs/notes/look-book/`.
6. **Part 6 — Four Individual Polish Commits (in requested order)**:
   - **6.1 (`93180af`)**: Hunter's belt lantern leans up to 34° toward any nearby freed sprite and recoils away from a Blank one (`HunterModel.Pose.LanternLean`, `SpriteViews.LanternLeanFor`, fallback in `EscapeViews`).
   - **6.2 (`455d281`)**: Broken machines permanently keep their bent-open cages (`MachineRig.EffectiveCageOpen`, `TickCooling`), with warm cage stone embers cooling over ~36 seconds and emitting irregular procedural thermal contraction ticks (`SpriteVoices.CoolingTick` + `Sounds.CoolingTick`).
   - **6.3 (`55793aa`)**: 18 sculpted pale marsh moths (`BuildMothBodyShape` / `BuildMothWingShape`) spiral in from the dark reeds with flapping wings into every active Rising column of light.
   - **6.4 (`8f9aa65`)**: Statue lowers its hands and bows its veiled head in quiet reverence (`MournerModel.Pose.Reverence`, `SpriteViews.RisingNear`, fallback in `EscapeViews`) whenever any sprite rises near it.

---

## 3. Part 1 Before & After Optimization Figures

Measured directly on the C# scene builders (offline `SceneStats`, since Unity Editor was skipped due to `< 15 GB` free disk space):

| Metric | Before (`38da275`) | After (`513c1d3`) | Change |
| --- | ---: | ---: | ---: |
| Unity `MeshRenderer` components | 1,640 | 436 | **-73.4%** |
| Unique Unity `Mesh` allocations | 1,640 | 335 | **-79.6%** |
| Total scene triangles | 1,196,902 | 888,622 | **-25.8%** |
| CPU rig construction time | 874 ms | 629 ms | **-28.0%** |
| Live Unity GPU frame time (avg / slowest 1 s) | *not measured* | *not measured* | Run `LookBook` with ≥ 15 GB free |

Per-actor triangle breakdown (verified visually up close with zero silhouette or surface loss):
- Hunter: `140,457 → 64,448`
- Giant (`MachineModel`): `239,110 → 176,483`
- Crawlers (×3, now sharing 1 mesh set): `164,343 → 142,050`
- Wardens (×2, now sharing 1 mesh set): `149,962 → 121,274`
- Weeping Statue (`MournerModel`, 46 → 36 parts): `99,387 → 73,668`
- King: `76,168 → 46,264`
- Drowned trees (×150, merged into 45 m spatial chunks): `162,368 → 100,392`

---

## 4. Audio Synthesis Verification (`44,100 Hz` Mono)

| Clip | Length | Peak | NaN/Inf | 6-Slice RMS Envelope |
| --- | ---: | ---: | ---: | --- |
| `BurstFlash` | 1.45 s | 0.918 | 0 | `0.229  0.025  0.000  0.000  0.000  0.000` (hard burst then true silence) |
| `RisingChoir` | 6.80 s | 0.641 | 0 | `0.106  0.161  0.148  0.179  0.165  0.073` (held D3 opening into full chord) |
| `SpitefulInhale` | 3.85 s | 0.651 | 0 | `0.016  0.032  0.062  0.100  0.138  0.128` (climbing inhale, abrupt stop, no exhale) |
| `CoolingTick` | 0.14 s | 0.770 | 0 | `0.178  0.043  0.011  0.003  0.001  0.000` (crisp mineral thermal click) |

---

## 5. Three Visual Critique & Fix Rounds (Part 5)

Every round rendered all 3 kinds and inspected the pictures before editing code:

### Round 1 (9 flaws + global `SmoothStep` audit)
- **Stage & audit catch**: `Mathf.SmoothStep(edge0, edge1, x)` was called like GLSL `smoothstep` instead of Unity's `(from, to, t)` signature — causing a 2.5 m mud wall in front of the stage, opaque pink squares on handprints, broken silence distances, and incomplete cage-close interpolation. Replaced all range ramps with `SmoothRange(edge0, edge1, x)` and replaced the hard spherical burst bubble with a radial Gaussian starburst flare.
- **Rising**: (1) Calm face blew out to a flat white egg -> tuned pale-gold emission and deepened sculptural relief; (2) water rings overlapped into a solid white bullseye and beam showed lathe bands -> thinned rings and added smooth multi-station beam flare; (3) raised shoulders had angular caps and ash blades were oversized -> added burning shoulder deltoid flares, trailing ribbons, and finer golden ash.
- **Spiteful**: (1) Handprints rendered as solid salmon squares -> fixed `SmoothRange` alpha so 5 splayed fingers burn cleanly on transparent edges; (2) drawn-bow pose and red-edge contrast were weak -> added `SpiteAura` dorsal/side flame spines, deeper bow arch (`-42°/-44°/+48°` tail counter-curve), and wider jaw (`82°`); (3) `FinalHand` showed two overlapping misaligned `Ornament.Hand` meshes -> rebuilt as one coherent sculpted gaunt hand with natural thumb angle.
- **Blank**: (1) Blew out to pale white-lavender -> deepened to cold even violet; (2) still had jagged wild crown flames and floating stub tail -> added dedicated motionless `BlankCrown` and grounded `StillPillar` to `-1.0 * size`; (3) returning clip placement hid bars/candles -> adjusted cage-entry framing and sequential candle count.

### Round 2 (9 flaws)
- **Rising**: (1) Horizontal staircase banding on light column (`Shape.Lathe` generates `v > 1` UVs and adds flat end discs) -> rebuilt `BuildColumnShape` with open-ended `Shape.Surface(..., 1f, 1f)` so UVs run cleanly `0..1` vertically with zero end caps; (2) dark tubes on `CalmFace` looked like cartoon lines and `RisingVeil` looped back like spider legs -> removed drawn tubes completely in favor of pure 3D gothic sculptural relief (brow, nose bridge, recessed sockets, softly closed lids, lips) and open trailing wisps; (3) broken machines still displayed their caged sprite inside -> set `Empty = broken` across all 4 machines on the stage.
- **Spiteful**: (1) Tree bark handprints were buried inside root buttresses -> raised bark surface clearance/height in `SpriteViews` and stage; (2) `SpitefulEdge` glow desaturated to salmon pink under AgX -> tuned to pure zero-green deep crimson `(3.8, 0.018, 0.004)` and rotated head into 3/4 view so the gaping black maw reads clearly; (3) `FinalHand` fingertip cones looked like pink press-on nails -> sculpted slender hollowed palm and curled clutching fingers with softer ember contours.
- **Blank**: (1) Horizontal chest ribs broke Blank's eerie smoothness -> split `Ribs` onto a child part hidden for Blank; (2) `BlankCrown` needles bunched into a pointy cone -> widened into a flat standing-fire ring; (3) returning Blank hovered too far in front of the cage -> nestled it directly inside the closing bars.

### Round 3 (9 final polish flaws)
- **Rising**: (1) Overlapped upper-arm/forearm geometry into shoulder and elbow joints so raised arms bend seamlessly; (2) refined `RisingVeil` into delicate slender silk wisps trailing behind the shoulders; (3) scaled ash motes finer (`0.044–0.056 m`) in warm pale gold.
- **Spiteful**: (1) Replaced straight red rods on `FinalHand` with sinuous S-curve flames hugging the curved knuckles and dissolving off the wrist; (2) made `SpiteAura` genuinely asymmetric and ragged along the arched spine (eliminating wing-like symmetry); (3) centered tree-bark handprints onto the broad front bark face and deepened fading handprint contrast to show the 10-second burn-to-ember decay.
- **Blank**: (1) Extended `StillPillar` seamlessly up into the chest (`y = +0.24`) eliminating the horizontal waist seam; (2) sculpted `BlankCrown` as a smooth fluted frozen-fire crest with zero pin-gaps; (3) deepened `BlankBase` / `BlankGlow` (`0.42, 0.08, 1.95`) so the body matches its rich cold violet reflection on dark water.

---

## 6. Exact Lines in `Hollow.cs` to Connect Grok's Branch (`grok/fire-sprites`)

Do **not** add these until `grok/fire-sprites` merges (so `Hollow.cs` stays compilable against `main` today). Line numbers refer to `unity/Assets/DarkMarsh/Scripts/Scene/Hollow.cs` at commit `8f9aa65`.

1. **Fields (after line 32, beside `EscapeViews escapeViews;`)**:
```csharp
SpriteViews spriteViews;
readonly List<MachineRig.SteamBreath> tellBreaths = new List<MachineRig.SteamBreath>();
```

2. **Initialize & register machines in `Awake()` (after line 102, right after `crocodile = ...;`)**:
```csharp
spriteViews = new SpriteViews(world, view.transform, puffs, ripples);
spriteViews.RegisterMachine(machine, machineView.Root, MachineModel.CageMiddle, MachineModel.Size);
spriteViews.RegisterMachine(mourner, mournerView.Root, mourner.CageMiddle, 1f);
for (int i = 0; i < smallModels.Length; i++)
    spriteViews.RegisterMachine(smallModels[i], smallViews[i].Root, smallModels[i].CageMiddle, 1f);
```

3. **Reset in `Restart()` (after line 118, beside `escapeViews.Clear();`)**:
```csharp
spriteViews.Clear();
```

4. **Drive machine clues & steam breaths in `PoseMachines(float dt)`**:
   - After `machine.Apply(story.Machine);` (line 182):
```csharp
if (!story.MachineBroken)
{
    machine.Show(story.TellsOf(story.Machine), dt);
    DrainTellBreaths(machine, machineView, MachineModel.Size);
}
```
   - Inside the `smallModels` loop, after `model.Apply(small.Pose);` (line 188):
```csharp
if (!small.Broken)
{
    model.Show(story.TellsOf(small), dt);
    DrainTellBreaths(model, smallViews[i], 1f);
}
```
   - On the weeping statue, replace line 210 (`escapeViews.RisingNear`) and add clues after `mourner.Apply(statuePose);` (line 213):
```csharp
float nearRising = story.Freed != null ? spriteViews.RisingNear(statue.Root) : escapeViews.RisingNear(statue.Root);
statueReverence = Mathf.MoveTowards(statueReverence, nearRising, dt * 0.9f);
// ... after mourner.Apply(statuePose):
if (!statue.Broken)
{
    mourner.Show(story.TellsOf(statue), dt);
    DrainTellBreaths(mourner, mournerView, 1f);
}
```
   - Add helper method in `Hollow`:
```csharp
void DrainTellBreaths(MachineRig rig, RigView rigView, float scale)
{
    tellBreaths.Clear();
    rig.DrainBreaths(tellBreaths);
    for (int i = 0; i < tellBreaths.Count; i++)
    {
        Transform host = rigView[tellBreaths[i].Host];
        puffs.Steam(host.TransformPoint(tellBreaths[i].LocalPoint), host.TransformDirection(tellBreaths[i].LocalDirection), tellBreaths[i].Size * scale);
    }
}
```
   *(Adjust `story.TellsOf(...)` argument type if Grok's overload takes a machine index/id instead of the actor instance.)*

5. **Drive `SpriteViews` (with `EscapeViews` fallback), lantern lean, and marsh quiet in `Step(float dt)`**:
   - Replace line 380 (`LanternLean`):
```csharp
Vector2 wantLean = story.Freed != null ? spriteViews.LanternLeanFor(motion.Position, motion.Yaw) : escapeViews.LanternLeanFor(motion.Position, motion.Yaw);
motion.Pose.LanternLean = Vector2.Lerp(motion.Pose.LanternLean, wantLean, 1f - Mathf.Exp(-dt * 6f));
```
   - Replace line 411 (`escapeViews.Tick(dt, puffs);`):
```csharp
if (story.Freed != null) spriteViews.Tick(story.Freed, dt, motion.Position);
else escapeViews.Tick(dt, puffs);
```
   - Pass `spriteViews.QuietFactor` to lines 417 and 421:
```csharp
haunting.Tick(dt, story, motion.Position, story.Ring.Inside(motion.Position), spriteViews.QuietFactor);
// ...
sounds.Tick(dt, story.Ring.Inside(motion.Position), digging, story.Dawn, motion.Pose.Dive, story.Dread, spriteViews.QuietFactor);
```
   - In `ReactToGazes()` (lines 530–540), guard `escapeViews.Add(escape)` and `sounds.Escape(distance)` behind `if (story.Freed == null)` so `SpriteViews` owns both visuals and voices once Grok's freed list is populated, while `EscapeViews` stays live as fallback.

---

## 7. Notes for Other Bots / Maintainers (Files Outside Our Ownership)

- **`tools/unity-check/check.py`**: On macOS with Unity `6000.7.1f1`, Unity moved engine/editor DLLs to `Unity.app/Contents/Resources/Scripting/Managed` and the SDK to `Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet`. Updating `check.py` to check `Resources/Scripting/Managed` first (falling back to `Contents/Managed`) will make `tools/unity-check/check.py` work out of the box on Unity 6000.7 macOS.
- **`unity/Assets/DarkMarsh/Scripts/Scene/Hollow.cs` / `Sounds.cs`**: `Sounds.Tick` and `Haunting.Tick` keep default `float quiet = 0f` so existing callers need zero edits; `EscapeViews.cs` remains fully functional as fallback.

---

## 8. Design Choices Made Autonomously

- **On-screen stage labels**: Used neutral labels (`Kind 1`, `Kind 2`, `Kind 3`) in `LookBook.SpriteStageRunner.OnGUI` so neither the forbidden secret words nor the designer-only `SoulKind` enum names appear on screen.
- **Calm human face timing**: Displays for exact `1.0 s` during `Ascending` (`AscendTime` in `[1.2 s, 2.2 s]`) in real-time play, and also triggers at `PhaseShare` in `[0.40, 0.62]` for single-frame captures.
- **Cooling stone duration**: Broken machines cool from `StoneWarmth = 1` to `0` over `36 s`, ticking every `0.42–2.9 s` with irregular jitter as the stone cools.
- **Handprint placement**: `SpriteViews` stamps 10-second burning handprints onto both explicitly registered bark/stone surfaces (`RegisterSurface`) and cached `MarshMap.Trees()` trunks across the marsh.
