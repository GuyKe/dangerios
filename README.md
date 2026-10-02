# Dangerios

A Meta Quest VR game (Unity, OpenXR). You're a guy in a house, hammering a sheet of
metal into a dome-shaped helmet — then putting it on.

## Setup
1. Install **Unity 6 (6000.0 LTS)** with the **Android Build Support** module (OpenJDK + SDK/NDK).
2. In Unity Hub: *Add project from disk* → this folder. Unity generates `ProjectSettings/` on first open.
3. **Build Profiles** → switch platform to **Android**.
4. **Project Settings → XR Plug-in Management → Android tab**: enable **OpenXR**.
   Under OpenXR add the **Meta Quest Support** feature and the **Oculus Touch Controller Profile**.
   Use *Project Validation* (fix all) to apply Quest-friendly settings (IL2CPP, ARM64, Vulkan/GLES3, min API 29).
5. Import **XR Interaction Toolkit → Samples → Starter Assets** (provides the `XR Origin (XR Rig)` prefab and input actions).

## Building the first scene
1. New scene, drag in `XR Origin (XR Rig)`.
2. Add a floor, a workbench cube, and some house furniture/walls.
3. On the workbench: empty GameObject with **MeshFilter, MeshRenderer, MeshCollider, `MetalDome`** (give it a metal material). It generates its own flat sheet mesh.
4. Hammer: handle + head primitives, add **Rigidbody**, **XRGrabInteractable**, a collider on the head, and the **`Hammer`** script (assign an AudioSource and clang clips).
5. Optional: a world-space Canvas with a filled Image + **`ProgressDisplay`**.
6. Helmet: after the dome completes, add **XRGrabInteractable + Rigidbody + `HelmetWearable`** to the dome object (assign `dome` and `head` = Main Camera) so the finished helmet can be picked up and worn.
7. **File → Build and Run** with the Quest connected in developer mode.

## Scripts (`Assets/Scripts`)
- `MetalDome` – procedural sheet → dome deformation, progress tracking.
- `Hammer` – hit detection from impact velocity, sound, haptics.
- `HelmetWearable` – grab and wear the finished helmet.
- `ProgressDisplay` – progress bar UI.

## Ideas for next
Heat the metal in a forge first, hit-quality timing, house environment/story, multiple helmet designs, hand tracking.
