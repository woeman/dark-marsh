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
| N | Skip to the next beat |
| R | Restart |
| H | Hide or show the controls |
| Esc or Start | Pause, and free the mouse |
| P or Select | Watch the game play itself. Move or shoot to take over |

## What happens

1. Follow the drag marks to the black fog, past the first patrols. It slows you, swings you off course and turns you back.
2. Head for the lantern at the stilt camp. The machine rises from the marsh floor, screams and starts to search.
3. Sneak east past it, or shoot its three weak points. Soft mud slows it and chokes its steam.
4. Its digging, its fall or your escape wakes the King, and the wooded hill to the north stands up as the sun rises.
5. The King attacks the machine if it is still standing. Escape east while they fight. Once the machine is down, the King searches for you.
6. The King walks away and the fog pulls back with it.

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

## The machines

Each one is a walking gothic reliquary of dark carved stone, tarnished bronze, gilt, stained glass and shrouded cloth — with wet eldritch flesh, bone and glaring eyes growing inside, and a fire sprite locked behind a pointed archway in its chest. Break the machine and the sprite escapes.

| Machine | Size | Light reaches | Full-draw arrows in the cage |
|---|---|---|---|
| Crawler | 1.4 m, reliquary apse on six bone-shod legs | 10 m | 1 |
| Warden | About 3 m (3.4 m to its pointed hood and organ pipes), with a greatshear cleaver | 14 m | 2 |
| The giant | About 9 m, or 10.6 m to its dorsal organ pipes and belfry spires | 27 m | See below |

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
- There is no crocodile fight, climbing or save.

## Status

Checked without Unity: every script compiles against the 6000.7.1f1 engine and HDRP 17.7 (with Core, World, Models and Actors verified HDRP-free), and scripted hunters play the story logic from start to finish — sneaking unseen, shooting all three weak points with the bow, and running through with neither. The giant, crawler, warden and hunter were exported in their poses and rendered in Blender Cycles with their generated 512/256 procedural textures (front lineup, back, side, mask closed, mask open, chest close-up, bell raised/down, broken, small machines, and the Hollow at dawn).

Not checked in Unity: live Editor Play mode frame rate, HDRP lamps, volumetric fog and stained-glass bloom, audio playback (including the cracked bell toll), and Unity Console output. The hunter has about 140,300 triangles, the giant 113,600 (44 parts), each warden 30,800 (22 parts) and each crawler 22,300 (28 parts).

The swimming was checked the same way: its speeds, breath and dives were run by a scripted swimmer on the real marsh floor, and its poses were rendered outside Unity. How the diver's bubbles, glow and muffled sound come across in HDRP has not been seen in the Editor.

To repeat the compile check:

```bash
python3 tools/unity-check/check.py --editor "/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents"
```
