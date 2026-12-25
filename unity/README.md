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
| Shift, left shoulder button or left stick press | Run |
| C or right stick press | Sneak on or off. Running stands you up |
| Hold Space, left mouse or right trigger | Draw the bow. Let go to shoot |
| Q, right mouse or B | Lower the bow without shooting |
| N | Skip to the next beat |
| R | Restart |
| H | Hide or show the controls |
| Esc | Free the mouse |

## What happens

1. Follow the drag marks to the black fog, past the first patrols. It slows you, swings you off course and turns you back.
2. Head for the lantern at the stilt camp. The machine rises from the marsh floor, screams and starts to search.
3. Sneak east past it, or shoot its three weak points. Soft mud slows it and chokes its steam.
4. Its digging, its fall or your escape wakes the King, and the wooded hill to the north stands up as the sun rises.
5. The King attacks the machine if it is still standing. Escape east while they fight. Once the machine is down, the King searches for you.
6. The King walks away and the fog pulls back with it.

## Sneaking

Every creature has a light, and **the light is exactly what it can see**. Outside it you are never seen, however close you are.

- In the light, a bar fills while the creature makes up its mind: 2.5 seconds standing, 5 seconds sneaking. Step out and it empties.
- If the bar fills, the light turns red and the creature comes for you. Stay out of sight for 3 seconds and it gives up.
- Trees and the hut block the light. Crouch in reeds and nothing can see you at all.
- Small machines will not follow you into deep water.
- Running close to a machine makes it look at you. An arrow that lands nearby makes it look at the arrow.
- Hits heal about 10 seconds after you lose them.

## The machines

Each one is powered by a fire sprite locked in a cage in its chest. Break the machine and the sprite escapes.

| Machine | Size | Light reaches | Full-draw arrows in the cage |
|---|---|---|---|
| Crawler | 1.3 m, on six legs | 10 m | 1 |
| Warden | About 3 m | 14 m | 2 |
| The giant | 9 m, or just over 10 m with its horns | 27 m | See below |

## The bow

A full draw takes a little under a second and lands on the crosshair. A shorter draw falls short and does less damage. The crosshair turns amber over a weak point. The table is for the giant. You cannot shoot while swimming.

| Weak point | Full-draw arrows | When it breaks |
|---|---|---|
| Throat | 2 | No more screaming. Any full-draw hit while the hammer is going up also stops the swing |
| Cage, in the chest | 3 | Slower hammer blows, and a more frantic sprite |
| Pipes, on its back | 2 | It walks at about half speed |

Break all three and it falls without the King. Arrows that miss or bounce off can be picked up, and the quiver refills at the camp. Arrows do nothing to the King.

## What is a stand-in

- All models, textures and sounds are generated in code. None is final art.
- There is no crocodile fight, climbing or save.

## Status

Checked without Unity: every script compiles against the 6000.7.1f1 engine and HDRP 17.7, and scripted hunters play the story logic from start to finish, some sneaking, some with the bow and some with neither. The hunter and the machines were also rendered in a separate viewer with their generated textures, to check their shape and surfaces.

Not checked in Unity by the people who wrote this code: the new models, the lights that show where creatures look, the escaping sprites, sneaking, the IJKL camera keys, the bow and its aiming view, the sounds, the lamps and the frame rate. The hunter has about 140,000 triangles, the giant 170,000, each warden 48,000 and each crawler 29,000.

To repeat the compile check:

```bash
python3 tools/unity-check/check.py --editor "/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents"
```
