# The Hollow

The first prototype scene: a drowned marsh before sunrise, ringed by black fog and patrolled by machines that run on trapped fire sprites. One of the [MACHINE-GIANTS] digs its way up, and that wakes the Drowned King.

## Open and play

1. In Unity Hub, install **Unity 6000.7.1f1**.
2. Choose **Add > Add project from disk** and pick this `unity` folder.
3. Open it. The first import is slow because HDRP compiles its shaders.
4. The Hollow scene is created and opened for you. Press **Play**.

If the scene is not open, choose **Dark Marsh > Open The Hollow** from the menu bar. If the HDRP Wizard window appears, you can close it.

After the first open, commit the files Unity adds under `Assets`, `Packages` and `ProjectSettings`.

## Controls

| Input | Action |
|---|---|
| WASD or left stick | Move |
| Mouse, IJKL or right stick | Look: J and L turn, I looks up, K looks down |
| Shift, left shoulder button or left stick press | Run, or sprint stroke in deep water |
| C or right stick press | Sneak on or off, or dive and surface in deep water. Running stands you up |
| Hold Space, left mouse or right trigger | Draw the bow. Let go to shoot |
| Q, right mouse or B | Lower the bow without shooting |
| Hold R for a second | Restart |
| F1 | Hide or show the controls |
| F9 | Skip to the next beat, for testing |
| Esc or Start | Pause, and free the mouse. R in the pause menu restarts at once |
| P or Select | Watch the game play itself. Move or shoot to take over |

## What happens

1. Follow the drag marks and the lit poles to the black fog, past the first patrols and a statue that covers its face. The fog slows you, swings you off course and turns you back.
2. Head for the lantern at the stilt camp. The machine rises from the marsh floor, screams and starts to search.
3. Sneak past it toward the two bright lanterns, or shoot its three weak points. Soft mud slows it and chokes its steam.
4. Its digging, its fall or your escape wakes the King, and the wooded hill to the north stands up as the sun rises.
5. The King attacks the machine if it is still standing. Escape east while they fight. Once the machine is down, the King searches for you.
6. The way out is the gap in the fog between the two bright lanterns. Going there early always works: wait there and the fog thins.
7. The King walks away and the fog pulls back with it.

## Watch it play itself

Press **P** at any time, or in the pause menu. The hunter carries on alone from where they stand, with no text on the screen after the first few seconds.

- I, J, K and L still turn the camera. It goes back to following the action about 2.5 seconds after you let go.
- Move, shoot or press C, and the hunter is yours again.
- The first run hunts the machines and brings the giant down with the bow. The next swims and sneaks past them all. It keeps swapping, starting again a few seconds after each ending.
- It plays by the same rules as you: it can miss, be seen and be hurt.

## Sneaking

Every creature has a light, and **the light is exactly what it can see**. Outside it you are never seen, however close you are.

- In the light, a bar fills while the creature makes up its mind: 2.5 seconds standing, 5 seconds sneaking. Step out and it empties.
- If the bar fills, the light turns red and the creature comes for you. Stay out of sight for 3 seconds and it gives up.
- Trees and the hut block the light. Crouch in reeds and nothing can see you at all.
- Small machines will not follow you into deep water.
- A sprint stroke is as loud as running and as easy to spot as standing. Nothing can see you during a dive.
- Running close to a machine makes it look at you. An arrow that lands nearby makes it look at the arrow.
- Hits heal about 10 seconds after you lose them.
- Fall and you wake where you had got to: at the start, near the fog, or at the camp.
- The machines are solid. You cannot walk through them, and they cannot walk through you.

## Swimming

| | Speed | Lasts | Seen and heard |
|---|---|---|---|
| Swim | 1.8 m/s | As long as you like | Low in the water, and quiet |
| Sprint stroke | 3 m/s | 6 seconds | Splashes: heard within 7 m, and noticed twice as fast |
| Dive | 2.2 m/s | 10 seconds | Unseen, so anything hunting you gives up after 3 seconds |

- Both use the same breath, shown as a thin bar while it is not full. It comes back in 4 seconds at the surface.
- Run out and you slow down, or come up with a gasp that can be heard. You cannot drown.
- Wading never drops below swimming speed unless you sneak, and running through chest-deep water is 2.6 m/s or more.
- A dive needs water 1.8 m deep. Bubbles and the glow of the lantern show where you are.

## The crocodile

A 7.4 m crocodile owns the deep water. It feels movement through the water instead of using a light, so darkness and reeds do not help. It has two pools, east of the start and beyond the camp, and turns up in whichever you are near.

| What you do | How far away it can feel you |
|---|---|
| Sprint stroke | 24 m |
| Swim | 11 m |
| Wade | Up to about 10 m: more with depth and speed |
| Tread water | 4 m |
| Dive | 3 m |

- It drifts with its eyes and back showing, and goes under once it is sure of you. After that the only sign is its wake.
- It stalks at 2.4 m/s: faster than a calm swim, slower than a sprint stroke.
- Before it strikes, the water shivers and it hisses for 1.2 seconds. **Dive and it passes over you.** Swimming hard to one side early, or getting out of the water, also works.
- A bite costs one health and drags you under, then it backs off for about 8 seconds. It cannot drown you.
- An arrow in the water draws it to the splash.
- **To kill it, make it follow you into the shallows.** If its lunge carries it aground, it is stuck for 5 seconds with its mouth open. Five full-draw arrows in the mouth kill it, which usually takes two lunges. Arrows do nothing to its hide. Keep clear of the front, because it still snaps.

## Water sounds

Every water sound is low and heavy, with a long dark echo. Steps change at three depths: a dull thud up to 0.3 m, a slow wade up to 0.8 m, and above that a black surge with a moan under it. A low undertow grows as the water gets deeper. Running is louder than sneaking. Steps, strokes, dives, arrows and the crocodile leave spreading rings.

## The machines

Each one is a walking gothic reliquary of dark carved stone, tarnished bronze, gilt, stained glass and shrouded cloth — with wet eldritch flesh, bone and glaring eyes growing inside, and a fire sprite locked behind a pointed archway in its chest. Break the machine and the sprite escapes.

| Machine | Size | Light reaches | Full-draw arrows in the cage |
|---|---|---|---|
| Crawler | 1.4 m, reliquary apse on six bone-shod legs | 10 m | 1 |
| Warden | About 3 m (3.4 m to the top), with a greatshear cleaver | 14 m | 2 |
| The statue | 3.5 m | None. It moves when you do not look | 3 |
| The giant | About 9 m, or 10.6 m to its dorsal organ pipes and belfry spires | 27 m | See below |

## What hunts you

- **Crawlers that sleep.** Two lie folded among the reeds with only a glint of candle. They get up when you stand within 6 m, or when a warden tolls.
- **The warden's toll.** A warden that is sure of you stops and tolls its bell for 1.3 seconds before it comes. That is your head start, and it wakes everything within 32 m.
- **The giant's search.** Lose it, and it walks to where it last saw you, bends down and moves its open mask over the reeds. Lie low in them and it does not find you. If noise goes on, it comes to see.
- **The camp deck is not safe.** The giant stops 7 m away, and its bell throws you off the boards. The quiver there refills one arrow every 2 seconds.
- **The statue** ("the Mourner" for now, a plain working name). It has no light. Walk past it and it follows, but only while it is out of your picture. When you hear it breathe right behind you, turn round. If you do not, it takes you after 3.5 seconds and costs one hit. Three full-draw arrows in its cage break it, though each one brings it closer. It moves faster than a walk and slower than a run.
- **Dread.** The closer they are and the less you see of them, the louder the heartbeat, the lower the lantern and the duller the colours.

## The bow

A full draw takes a little under a second and lands on the crosshair. A shorter draw falls short and does less damage. The crosshair turns amber over a weak point. The table is for the giant. You cannot shoot while swimming.

| Weak point | Full-draw arrows | When it breaks |
|---|---|---|
| Throat, behind the split saint's mask | 2 | No more screaming. Any full-draw hit while the siege bell is rising also stops the swing |
| Cage, in the pointed chest arch | 3 | Slower bell blows, and a more frantic sprite |
| Organ pipes, on its back | 2 | It walks at about half speed |

Break all three and it falls without the King. Arrows that miss or bounce off can be picked up, and the quiver refills at the camp. Arrows do nothing to the King.

## What is a stand-in

- All models, textures and sounds are generated in code. None is final art.
- The crocodile fight has no rope trap or broken spear yet. There is no climbing or save.

## Status

Checked without Unity: Core, World, Models and Actors build and run outside the Editor, the Scene scripts are checked only against stand-in signatures, and scripted hunters play the story logic from start to finish — sneaking unseen, shooting all three weak points with the bow, and running through with neither. The giant, crawler, warden and hunter were exported in their poses and rendered in Blender Cycles with their generated 512/256 procedural textures (front lineup, back, side, mask closed, mask open, chest close-up, bell raised/down, broken, small machines, and the Hollow at dawn).

**Nobody has pressed Play in Unity with these changes yet.** Not checked: live Editor Play mode frame rate, HDRP lamps, volumetric fog and stained-glass bloom, audio playback (including the cracked bell toll), and Unity Console output. The hunter has about 140,300 triangles, the giant 239,100 (54 parts), the statue 99,400 with its face open (46 parts), each warden 75,000 (26 parts) and each crawler 54,800 (35 parts). All of them together are about 650,000 triangles in some 850 separate meshes, so check the frame rate first.

The swimming was checked the same way: its speeds, breath and dives were run by a scripted swimmer on the real marsh floor, and its poses were rendered outside Unity. How the diver's bubbles, glow and muffled sound come across in HDRP has not been seen in the Editor.

The crocodile was run against scripted swimmers on the real marsh floor (`dotnet run -c Release -- swim` in `tools/playtest`), its poses were rendered outside Unity, and the water sounds were written to files and measured. Nobody has yet seen the ripples or heard the sounds in the Editor. The crocodile has about 21,000 triangles.

To repeat the play check, which takes under a minute and needs only the .NET 8 SDK, and to draw any model in any pose with Blender's Python module:

```bash
cd tools/playtest
dotnet run -- play
dotnet run -- watch
dotnet run -- export out.bin 'giant@0,0,180{Anger=1}' 'hunter@2,-5,0'
python3 render.py out.bin out.jpg --mood marsh
dotnet run -- listen sounds
```

To run the full compile check, which needs Unity installed:

```bash
python3 tools/unity-check/check.py --editor "/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents"
```
