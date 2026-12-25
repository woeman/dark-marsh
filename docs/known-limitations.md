# Known limitations

## The game cannot run in a browser

Dark Marsh uses Unity's High Definition Render Pipeline (HDRP). Unity does not support HDRP on WebGL or WebGPU, so this project cannot be exported as a web build. The [project site](https://woeman.github.io/dark-marsh/) hosts documents and art only.

This is accepted for now and is not being worked on.

**A web build would need a separate pipeline switch.** There are two routes:

| Route | What it means | Cost |
|---|---|---|
| Separate browser version, as Agora does | A lighter game in JavaScript and three.js that shares data and rules with the Unity version | Scenes and effects are built twice, and the rules must be kept in step |
| Unity web build | Move this project, or a copy, to the Universal Render Pipeline (URP) | Loses HDRP's water system and local volumetric fog, which the Hollow depends on, and has tight browser memory limits |

To keep both open, `Story`, `HunterMotion`, `MarshMap`, `FogRing` and the models avoid HDRP. Only `Atmosphere`, `Materials`, the camera and lamp setup in `Hollow`, and the editor setup use it.

## HDRP has an end date

Unity has deprecated HDRP in Unity 7. Plan to stay on Unity 6.7 LTS, and review the pipeline before any move to Unity 7.
