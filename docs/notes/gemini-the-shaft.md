# The Shaft — Build Notes (`gemini/the-shaft`)

## What Was Built

**The Shaft** is a standalone playable vertical descent into the first way down toward the living underground city beneath the marsh. All geometry, PBR surface textures, and 44.1 kHz audio are generated procedurally in C# 9 at runtime with zero external assets or new packages.

### Files Added (New `Shaft*` Files Only)

| File | Role |
| --- | --- |
| `unity/Assets/DarkMarsh/Editor/ShaftSetup.cs` (+ `.meta`) | Adds `Dark Marsh > Open The Shaft` to the Unity menu bar, creating/opening `Assets/DarkMarsh/Scenes/TheShaft.unity` without modifying The Hollow or `HollowSetup`. |
| `unity/Assets/DarkMarsh/Scripts/World/ShaftMap.cs` (+ `.meta`) | Spatial geometry, collision, and layout: 25 m drowned marsh around a 34 m (`R = 17 m`) sinkhole, 140 m visible drop (`-192 m` abyss floor), 4 broken spiral stair flights with 1.85–2.28 m jump gaps, 5 walkable ledges (Bell, Root Bridge, Wax Chapel, Sealed Door, plus Hidden Camp behind falling water), wall-safe camera ray-marching (`ClipCamera`), edge-drop factor, non-repeating bay archetype hash (`BayStyle`), and wall-crawler route. |
| `unity/Assets/DarkMarsh/Scripts/Models/ShaftStone.cs` (+ `.meta`) | Carved inside-out cathedral stonework across 12 bays × 8 tiers (6 non-repeating archetypes: blind arcade + rose tracery, breathing organ-pipe ranks, backlit cold-white stained glass lancets, anatomical ossuary ribcage + saint mask relief, broken arches with hanging iron chains & staples, and belfry louvers + brass censers), broken spiral stair with capped corbels & gap rebar, Bell Ledge spur & swinging Great Cracked Bell, vaulted East Wax Chapel with 240 melted candles, three-storey South Sealed Door covered in 88 sculpted closed hands, and the hidden Southwest waterfall grotto with a century-old hunter's camp. |
| `unity/Assets/DarkMarsh/Scripts/Models/ShaftRoots.cs` (+ `.meta`) | Top 25 m drowned marsh ground, dark gothic rim-throat stone collar, cracked coping slabs, marsh ruins, reeds, 16 house-thick living roots woven through masonry, and the 34 m cross-shaft living Root Bridge with braided bark strands and recessed pulsing violet sap veins. |
| `unity/Assets/DarkMarsh/Scripts/Models/ShaftLife.cs` (+ `.meta`) | Delicate translucent rim water lip + falling water drop streams, weather rain falling from above that evaporates cleanly above `Y = -62 m` (never reaching the bottom), 240 individually hideable still Wax Chapel flames, 120 ordered moving city processional lights across all 3 depth layers, 11 pale six-winged creatures circling 80 m down, and the hidden camp's bronze edge pulley & 110 m taut mooring rope with moving depth-knots. |
| `unity/Assets/DarkMarsh/Scripts/Models/ShaftModel.cs` (+ `.meta`) | Master `Rig` assembly plus the three-layer subterranean city: Layer 1 (`-106 m`) gothic sky-viaducts and soaring lantern spires; Layer 2 (`-138 m`) concentric ring avenues, 6 radiating boulevards, and 54 steep-pitched cathedral roofs with flying buttresses and backlit clerestory glass; Layer 3 (`-172 m`) bioluminescent violet canals, aqueducts, and a deep cruciform basilica with central spire. Also provides the standalone `ShaftModel.FloodedMouth()` model-only rig for future placement in The Hollow. |
| `unity/Assets/DarkMarsh/Scripts/Actors/ShaftWalker.cs` (+ `.meta`) | Drives the existing `HunterModel.Pose` on stairs, ledges, and Root Bridge with WASD/arrows/left stick, Shift run, C sneak, Space jump (2.53 m flat horizontal reach), IJKL/right stick camera (mouse optional, never required), fall-into-haze fade-to-black wake on last visited ledge, wall-clipped camera with edge pullback and downward tip, and slow self-playing `P` tour autopilot. |
| `unity/Assets/DarkMarsh/Scripts/Actors/ShaftStory.cs` (+ `.meta`) | Pure managed simulation (no Unity scene dependency) for all events: Great Bell swing & 11.0 s freeze of all city lights (arrow or running shoulder), Root Bridge 10.0 s stillness heartbeat pulse sync (`0.38 Hz -> hunter heartbeat`), Wax Chapel snuffing 1 unique candle per turn-away (Fisher-Yates shuffled, never repeated), Sealed Door replying with `N + 1` knocks, lone wall crawler ignoring the hunter unless shot, 4-tier pipe breathing wave, pale six-winged flock scattering on bell toll, and rhythmic mooring-rope winding from far below. |
| `unity/Assets/DarkMarsh/Scripts/Scene/ShaftSounds.cs` (+ `.meta`) | Pure 44.1 kHz procedural audio synthesis (`ShaftWave`, 15 clips: 4 breathing organ-pipe tiers, falling water into abyss, rain above, chest-felt 27.5 Hz beating sub-note, distant regular city hammers silencing for 11 s on bell toll, cracked bell, root pulse double-thump, candle snuff, player & echoing door reply knocks, stone/root steps, arrow clang, wing scatter, and straining rope/winch creak) plus runtime Unity `ShaftSounds` mixer. |
| `unity/Assets/DarkMarsh/Scripts/Scene/ShaftScene.cs` (+ `.meta`) | Runtime HDRP scene builder: cloned cold-slate stone, backlit cold-white glass, violet bioluminescence, translucent water, layered HDRP `LocalVolumetricFog` violet haze strata, dim first-grey-light sky & top marsh water, violet upwelling lights (no torches), existing `HunterModel`, `AutomatonModel(Crawler)`, `Props.Tree`, keyboard/gamepad controls, and zero-exposition HUD (auto-hides after 4.5 s in `P` tour). |
| `tools/shaft/ShaftCheck.py` | Offline Unity 6000.7.1f1 + HDRP + InputSystem compiler checker (does not open Unity Editor). |
| `tools/shaft/ShaftTool.csproj`, `ShaftExport.cs`, `ShaftRender.py` | Headless simulation/audio/budget verifier (`verify`), binary scene exporter (`export`), and Blender Cycles 12-shot renderer (`1280×720` JPG). |
| `docs/notes/shaft/shaft-01..12.jpg` | 12 final visual-inspection renders (1280×720 JPG) after four full critique-and-fix iterations. |

### Part 7 Extras (One Droppable Commit Each, In Order)

1. **Weather rain from above** (`ad2acc2`): Slanted rain falls from `Y = +20 m` over the marsh and down through the Shaft past the hunter, decelerating in the dry rising haze and vanishing completely above `Y = -62 m` so it never reaches the city below, paired with a depth-fading rain loop (`ShaftWave.RainAbove`).
2. **Pale things with too many wings at 80 m down** (`1778b84`): Eleven pale slender creatures with six swept wings apiece circle calmly around `Y = -80 m` in the violet mist, bursting outward and flapping frantically with a papery wing-rush sound whenever the Great Bell tolls before slowly reforming orbit.
3. **Hidden fifth ledge behind falling water** (`74b83cf`): Tucked into a vaulted wet grotto off Flight 1 (`-120°`, `Y = -4.2 m`) behind a dense shimmering curtain of rim water, holding a century-old collapsed hunter lean-to, cold ash fire-ring, bleached recurve bow, bolted iron mooring cleat, and a turning bronze roller feeding a 110 m knotted mooring rope slowly being reeled down into the haze in rhythmic winch tugs (pausing for 11 s when the bell tolls).
4. **Smaller flooded shaft mouth for The Hollow** (`4df63fb`): `ShaftModel.FloodedMouth()` standalone model-only `Rig` (~6.8 m diameter, 6,219 triangles) with broken mossy gothic coping, three ruined buttresses, 8 inside-out stone/bone wall arches descending 14.5 m, clutching wet roots, snapped iron grate bars, dangling chain, water-spill lip, and faint deep violet glow ring.

---

## How to Open and Run It

### In Unity 6000.7.1f1 (HDRP)
1. Open the `unity/` project in Unity `6000.7.1f1`.
2. In the menu bar click **Dark Marsh > Open The Shaft**.
3. Press **Play**.
4. Controls (mouse is never needed; gamepad works out of the box):
   - **WASD / Arrows / Left Stick**: Move
   - **Shift / L1 / L3**: Run (shoulder into the Great Bell while running to toll it)
   - **C / R3**: Toggle sneak
   - **Space / South button**: Jump (clears gaps up to 2.5 m)
   - **I J K L / Right Stick**: Look camera
   - **F / Enter / RT**: Draw and loose bow (shoot Great Bell, Wall Crawler, or Sealed Door)
   - **E / West button**: Knock on the Sealed Door
   - **P / Select**: Toggle slow self-playing tour (text fades out after a few seconds; any movement takes back control)
   - **F1**: Hide/show control legend · **Esc / Start**: Pause · **Hold R**: Restart

### Offline Verification & Rendering (Without Opening Unity)
```sh
python3 tools/shaft/ShaftCheck.py
dotnet build tools/playtest/playtest.csproj
dotnet run --project tools/shaft/ShaftTool.csproj -c Release -- verify
dotnet run --project tools/shaft/ShaftTool.csproj -c Release -- export /tmp/shaft_scene.bin
blender --background --python tools/shaft/ShaftRender.py -- /tmp/shaft_scene.bin docs/notes/shaft 36
```

---

## What Was Checked vs. What Was Not Seen Running

### Why Unity Editor Was Not Opened
Free disk space on the machine was **7.9 GiB** before starting (**5.3 GiB** after builds), strictly below the 15 GB safety threshold. Per instructions, Unity Editor was **not opened** and no Unity `Library/` import was triggered on this clone.

### What WAS Verified
- **Unity 6000.7.1f1 + HDRP + InputSystem Compilation**: Verified via `tools/shaft/ShaftCheck.py` compiling all 56 runtime scripts (player and editor play-mode defines) and 2 editor scripts directly against the installed Unity `6000.7.1f1` managed DLLs, HDRP, and InputSystem assemblies — **0 errors, 0 warnings**.
- **Existing Playtest Compatibility**: Verified `dotnet build tools/playtest/playtest.csproj` builds with **0 errors, 0 warnings**.
- **Offline Simulation Suite (`ShaftExport verify`)**: All checks passed:
  - Wall anti-repetition: `0` adjacent horizontal or vertical bay archetype repeats across 12 bays × 8 tiers.
  - Running jump reach: `2.53 m` horizontal on flat ground in `0.44 s` (clears all 1.85–2.28 m stair gaps).
  - Fall into haze: walking off Bell Ledge falls, fades to black, and wakes safely on Bell Ledge (`(-14.6, -10.5, -0.4)`).
  - Camera wall safety: `0` wall penetrations across 360° × all 5 ledges (`Bell`, `RootBridge`, `WaxChapel`, `SealedDoor`, `HiddenCamp`).
  - Edge camera pullback & tip: `edge = 1.00`, pitch tip `+18.3°` over the drop.
  - `P` slow tour: descends smoothly past ledges (`y = -22.5 m` in 60 s, zero NaNs).
  - Bell toll & city freeze: arrow toll halted `StreetClock` for exact `11.00 s`, then resumed smoothly.
  - Root Bridge pulse sync: standing still for `10.0 s` locked pulse rate from `0.38 Hz` to hunter heartbeat (`1.22 Hz`).
  - Wax Chapel: 15 consecutive look-aways extinguished 15 distinct candles (`240 -> 225` lit, zero repeats).
  - Sealed Door: 3 knocks answered with exact `4` knocks (`N + 1`).
  - Wall Crawler: ignored nearby unprovoked hunter, provoked on arrow hit.
  - Weather rain: falls past hunter (`+20 m` through `-45 m`) and vanishes completely above `Y = -62 m`.
  - Pale six-winged flock: circles at `-81.1 m` (`r = 7.7 m`) and scatters outward on bell toll (`r = 14.4 m`).
  - Hidden fifth ledge: walkable at `Y = -4.2 m`; mooring rope paid out `2.02 m` over `10 s` with rhythmic winch tugs.
  - Standalone Hollow `FloodedMouth`: valid mesh, `6,219` triangles, zero NaNs.
  - Audio DSP: all 15 procedural 44.1 kHz clips valid, normalized (`peak 0.55–0.94`), near-zero DC (`<= 0.0011`), seamless loops (`seam <= 0.055`).
- **Four Visual Critique & Fix Passes**: Rendered all 12 shots (`1280×720` JPG) four times in Blender 5.3.1 Cycles (Apple Silicon Metal GPU) and visually inspected every image after each pass, fixing 10 defects per pass (including eliminating pier clashes over the chapel/door, replacing opaque water collar with Fresnel transparency, tuning layered volumetric fog so all 3 city layers shine clearly, sculpting 88 clenched hands across the Sealed Door, fixing a Unity `Mathf.SmoothStep` marsh horizon cliff bug, removing Wax Chapel floor Z-fighting, adding gothic rim-throat stonework, clerestory windows on all 54 city cathedrals, and clearing camera sightlines).

### What Was NOT Seen Running
- **Live Unity 6000.7.1f1 Play Mode** was **not** run. Real-time frame times / FPS in Unity HDRP, live HDRP `WaterSurface` rim blending, live `LocalVolumetricFog` density/bloom balance, real-time input feel on keyboard/gamepad, and live `AudioSource` playback balance have **not** been visually or aurally observed inside the Unity Editor and should be spot-checked when opening `TheShaft.unity` on a machine with disk headroom.

---

## Triangle Counts & Performance Notes

No Unity frame times were measured because Unity Editor was not opened. Instead, total scene geometry was strictly budgeted so the **entire scene simultaneously** stays well under the `900,000` in-view triangle ceiling (meaning any camera frustum sees roughly `250k–450k` triangles after frustum culling):

| Subsystem | Triangles | Notes |
| --- | ---: | --- |
| `ShaftWall` (12 × 8 gothic bays, piers, cornices) | 265,272 | Six non-repeating carved archetypes |
| `CityLayer1` (3 sky-viaducts & lantern spires) | 54,022 | `-106 m` parallax layer |
| `CityLayer2` (avenues, 54 cathedrals & spires) | 49,056 | `-138 m` parallax layer |
| `ShaftPipes` (4 animated breathing pipe ranks) | 25,110 | Independent vertical breath motion |
| `ShaftDoor` (3-storey Sealed Door, 88 closed hands) | 24,139 | Stone, aged bone, tarnished brass, iron chains |
| `ShaftStairs` (4 flights, 5 ledges, bell gantry, camp) | 22,914 | Cantilevered corbels, broken jump gaps, hidden camp |
| `ShaftRoots` (16 house-thick wall roots & rim roots) | 19,034 | Buried cleanly into masonry at both ends |
| `ChapelStone` (East apse vault, altar, 240 candles) | 16,988 | Triple backlit lancets & wax drips |
| `ShaftMarsh` (25 m drowned rim, throat collar, reeds) | 16,002 | Flagstones, mossy piers, gothic coping |
| `CityLight` (120 moving processional street lights) | 12,000 | Pause for 11 s when bell tolls |
| `CityLayer3` (abyssal canals & cruciform basilica) | 9,398 | `-172 m` deepest parallax layer |
| `ShaftRootBridge` + `RootPulseVeins` | 9,352 | 34 m living span + pulsing sap veins |
| `ShaftGreatBell` (cracked bronze bell & clapper) | 7,300 | Swings on pendulum pivot |
| `ChapelFlame` (240 toggleable still flames) | 7,200 | Individually hideable, zero flicker |
| `ShaftWaterDrop` + `ShaftWaterLip` | 8,736 | Translucent lip, threads & slow falling beads |
| `ShaftRain` (64 raindrop streak clusters) | 4,096 | Evaporates cleanly above `-62 m` |
| `ShaftWinged` (11 six-winged pale creatures) | 3,366 | Body + animated left/right triple-wing banks |
| `ShaftMooring*` (bronze roller, 110 m rope & knots) | 1,458 | Slowly winds down into violet haze |
| **Subtotal `ShaftModel` (built in ~286 ms)** | **555,443** | |
| Top Marsh Trees (42 × `Props.Tree`) | 45,368 | Reuses existing tree generator |
| Existing `HunterModel` | 140,457 | Unmodified |
| Existing `AutomatonModel(Crawler)` | 54,781 | Unmodified |
| **TOTAL ENTIRE SCENE** | **796,049** | **103,951 tris below the 900,000 view budget** |
| *Standalone `ShaftModel.FloodedMouth()` (Hollow extra)* | *6,219* | *Model only; not spawned inside `TheShaft`* |

---

## Connecting The Shaft from The Hollow (Notes on Files Not Edited)

Per multi-bot ownership rules, no existing Hollow or tooling files were edited. Joining The Shaft into the main game later requires only small, isolated changes:

1. **Place the flooded entrance in `Hollow.cs`**:
   - Instantiate `new RigView(ShaftModel.FloodedMouth(), world)` at a chosen clear spot near the far drowned edge of the Hollow (for example `(-28, 0, 32)` where `MarshMap.Height` sits below `y = 0`), applying a subtle violet point lamp at `(x, -6, z)` and translucent water material to the `FloodedShaftWater` child renderer.
   - Add a soft collision ring around `r = 3.4 m` with a narrow broken step entry, and when the hunter steps onto the flooded lip (or presses Interact / descends), fade to black and call `SceneManager.LoadScene("TheShaft")`.
2. **Return from The Shaft to The Hollow**:
   - In `ShaftScene.cs`, add an outer-rim return trigger at the south marsh causeway (`z < -39 m`) that fades to black and loads the Hollow scene (or restores the hunter beside the flooded mouth).
3. **Build settings (`EditorBuildSettings`)**:
   - Register both the Hollow scene and `Assets/DarkMarsh/Scenes/TheShaft.unity` in Unity Build Profiles / `EditorBuildSettings.scenes` once `ShaftSetup.OpenTheShaft()` has saved the scene asset.
4. **Optional tooling note (`tools/unity-check/check.py`)**:
   - On Unity `6000.7.1f1`, `NetStandard` and `Managed/UnityEngine` live under `Contents/Resources/Scripting/` rather than `Contents/NetStandard/` and `Contents/Managed/`. Updating `check.py` to resolve both via `find_one(...)` (as `tools/shaft/ShaftCheck.py` already does) restores `check.py` on Unity 6000.7+.
