# The Hollow

The first prototype scene: a drowned marsh before sunrise, ringed by black fog. One of the [MACHINE-GIANTS] digs its way up, and that wakes the Drowned King.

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
| Shift, right trigger or left stick press | Run |
| N | Skip to the next beat |
| R | Restart |
| H | Hide or show the controls |
| Esc | Free the mouse |

## What happens

1. Follow the drag marks to the black fog. It slows you, swings you off course and turns you back.
2. Head for the lantern at the stilt camp. The machine rises from the marsh floor, turns its face to you and screams.
3. Avoid its hammer. Soft mud slows it and chokes its steam.
4. Its digging wakes the King, and the wooded hill to the north stands up as the sun rises.
5. The King breaks the machine. Escape east while it turns.
6. The King walks away and the fog pulls back with it.

## What is a stand-in

- All models, textures and sounds are generated in code. None is final art.
- The hunter carries a bow and a quiver, but cannot shoot yet.
- There is no crocodile fight, climbing or save.

## Status

Checked without Unity: every script compiles against the 6000.7.1f1 engine and HDRP 17.7, and a scripted hunter plays the story logic from start to finish. The hunter and the machine were also rendered in a separate viewer with their generated textures, to check their shape and surfaces.

Not checked in Unity by the people who wrote this code: the new hunter and machine, the IJKL camera keys, the scream, the lamps and the frame rate. The two models have about 140,000 and 130,000 triangles.

To repeat the compile check:

```bash
python3 tools/unity-check/check.py --editor "/Applications/Unity/Hub/Editor/6000.7.1f1/Unity.app/Contents"
```
