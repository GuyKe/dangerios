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

## Running the game
The whole map is generated from code, so scene setup is minimal:
1. New scene with an **XR Origin (XR Rig)** (from the XR Interaction Toolkit Starter Assets). Remove the default Directional Light.
2. Press Play / Build and Run. `WorldBuilder` auto-creates the world on load.
3. **Project Settings > Graphics > Always Included Shaders**: add `Universal Render Pipeline/Lit`, `Universal Render Pipeline/Unlit`, `Skybox/Procedural`, `Sprites/Default`
   (materials are created at runtime, so device builds need these or you will see pink/black).
4. The main camera must use **Clear Flags: Skybox**.

## What is in the world
- Liminal suburb: pale houses on rolling grass hills, white picket fences, a dirt path up the hill, a water tower on top, an empty road, hazy fog.
- 5 enterable houses. Every floor has a **bed** and a **table with food and water**; two-storey houses have stairs.
- **Day/night cycle** (10 min per day): sun, sky and fog change; lamps and window glow turn on at night.
- **Needs**: food, water, energy. Look down to see them. Grab food/water and bring it to your mouth. Select a bed to sleep until morning (when tired or at night). At zero energy you collapse and wake up in the morning.
- **Helmet workshop** in the big cream house: hammer the metal sheet on the workbench into a dome.

## Tuning
Day length: `DayNightCycle`. Decay rates: `PlayerNeeds`. House layout and colours: `WorldBuilder.Houses()`. Hill shape: `WorldBuilder.Raw()`.
HUD text size: `PlayerNeeds.MakeText` (`characterSize`), adjust in the headset. Realtime sun shadows are off by default for Quest performance.

## Scripts (`Assets/Scripts`)
- `World/WorldBuilder` - terrain, layout, fences, paths, tower, rig placement (auto-bootstraps).
- `World/HouseBuilder`, `World/Props`, `World/MultiBatch`, `World/Mats` - procedural houses, furniture and materials.
- `World/DayNightCycle` - sun, sky, fog, lamps.
- `Survival/PlayerNeeds`, `Bed`, `Consumable`, `Pantry` - needs, sleeping, eating and drinking.
- `MetalDome`, `Hammer` - metal forming. `HelmetWearable` and `ProgressDisplay` exist but are not wired into the generated workshop yet.

## Ideas for next
Forge heating, wearing the finished helmet, interior props, doors that open, audio ambience, hand tracking.
