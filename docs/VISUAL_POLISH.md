# Visual Polish Plan

Why: the first playtests looked "like the nineties". A look at the scene and the builder (2026-12-02) found the causes below.
The goal is a moody, stylised night alley that a laptop with integrated graphics can run. Not a big-studio look.

## What was wrong
- No post-processing: no Volume in the scene, and the camera did not draw it. No tone mapping, bloom, colour grading or grain.
- No anti-aliasing: MSAA is off in the PC quality level and the camera had no SMAA or FXAA.
- Almost no shadows: the three lamps cast none (`LightShadows.None`, to save the laptop). Only the dim moon casts soft shadows. Characters and props look pasted on the ground.
- Flat materials and a boxy set: 27 primitive boxes, plain-colour materials, no textures or normal maps. The asphalt is glossy but has nothing to reflect, so it does not look wet.
- Animation and camera: a few generic clips plus scripted moves, falls frozen part of the way, a plain follow camera with no cuts, close-ups, depth of field or slow motion at the hit.
- Characters: untextured stand-in bodies, no hair or clothes (Raaid's real model comes later).

## Steps (one at a time)
1. **Post-processing and anti-aliasing.** Written (patch 19), not yet played. See below.
2. **Shadows:** real soft shadows from the street lamp, contact shadows under the characters (SSAO is already on). Written (patch 20), not yet played.
3. **Textures and wetness:** free CC0 PBR textures (ambientCG) on asphalt, brick and concrete, a baked reflection probe, rain splashes. Written (patch 20), not yet played.
4. Camera and timing: Cinemachine and Timeline (T-118b to T-118e): cuts, a close-up on the punch, a short slow motion at impact, depth of field.
5. Character art: the real Raaid model and clothes (later).

## Step 1: how to use it
- Menu **Apex Singularity > Add Post-Processing To Open Scene** with Prototype_Alley open. No rebuild needed. Then save the scene.
- **Build Alley Prototype** also does it, because the builder calls `AlleyPostProcessing.Apply`.
- It sets the camera to draw post-processing with SMAA (Medium), and adds a global Volume called `PostProcessVolume`.
- The look lives in `Assets/_Project/Art/Settings/VP_Alley.asset`. The script only fills it the first time. Tune it in the Inspector and it is never overwritten. Delete the asset to get the starting values back.
- Starting values: ACES tone mapping, bloom (threshold 1, intensity 0.6), contrast +12, saturation -8, post exposure +0.15, cold blue shadows and warm highlights (split toning), vignette 0.32, thin film grain 0.2.

## Tuning cheatsheet (all in the Volume Profile)
- Too dark or too bright: Color Adjustments > Post Exposure.
- Too glowy: Bloom > Intensity down, or Threshold up.
- Too blue or too orange: Split Toning > Shadows and Highlights colours, or Balance.
- Too grainy or too dark at the edges: Film Grain > Intensity, Vignette > Intensity.
- Slow on the laptop: untick Film Grain and Bloom first. SMAA is cheap.

## Steps 2 and 3: how to use (patch 20)
Order that works: 1) download the textures once, 2) build the alley.
1. Menu **Apex Singularity > Download Alley Textures (CC0)**. Needs internet. It gets three packs from ambientCG.com (1K JPG, about 10 MB), puts the pictures in `Assets/_Project/Art/Textures/Alley/` and wires them into `M_WetAsphalt`, `M_AlleyBrick` and `M_DarkConcrete`.
2. Menu **Apex Singularity > Build Alley Prototype**. The builder now also adds the lamp shadows, the contact shadows, the textures with correct tiling, the baked reflection probe and the rain splashes.
3. Commit the new files together with their `.meta` files (the pictures go through Git LFS).

Without a rebuild, on the open Prototype_Alley scene (then save the scene):
- **Add Shadows To Open Scene**: lamp shadows and the contact ovals.
- **Apply Alley Textures To Open Scene**: re-wires the materials and fixes the tiling.
- **Add Wet Look To Open Scene**: re-bakes the reflection probe (run it again after the textures or lights change) and adds the rain splashes if they are missing.

If the download is blocked: open the three pack pages on ambientCG.com (ids are in the `Sets` table of `AlleyTextures.cs`), download the 1K-JPG zip of each, save the zips in `Temp/AlleyTextureDownloads/` inside the project folder (create it), and run the download menu again. It uses a zip it finds there.

## What patch 20 does, and why
- **Lamp shadows.** Only the street lamp casts shadows (`Light_Lamp`, medium shadow size). A point light draws its shadow six times, so one lamp is the sensible limit on the laptop. The glowing bulb itself does not cast, or it would block its own light.
- **Contact shadows.** `BlobShadow` puts a soft dark oval on the ground under each character. It follows the body's footprint, so it stretches when a body lies down. It is a separate object, so a falling character does not tip it over.
- **Textures.** A Unity cube shows one picture per face whatever its size, which would stretch one brick picture over a 24 m wall. The tool rebuilds the UVs from the real size: one picture per `MetersPerTile` metres.
- **Wet look.** URP wants smoothness in the alpha of a metallic map, so the roughness map is converted and squeezed into a wet range (`MinSmoothness` and `MaxSmoothness` per pack). The probe reflects the walls, lamp and neon in the ground and puddles.

## Tuning cheatsheet for steps 2 and 3
- Textures too dark or too bright: `Tint` of that pack in the `Sets` table of `AlleyTextures.cs`, then **Apply Alley Textures To Open Scene**. Or change Base Map colour in the material for a quick test (a rebuild resets it).
- Bricks too big or too small: `MetersPerTile` in the same table (bigger number = bigger bricks), then Apply again.
- Ground not wet enough: raise `MinSmoothness` and `MaxSmoothness` for `WetAsphalt`, then run the download menu again (it rebuilds the smoothness map).
- Different pack: change the ambientCG id in the table, run the download again. Browse packs at ambientcg.com/list?type=material.
- Oval too dark or too light: colour alpha of `M_BlobShadow` (the 0.55 in `AlleyShadows.cs`).
- Lamp shadow too black: Shadow Strength on `Light_Lamp`.
- Slow on the laptop: first untick Cast Shadows on `Light_Lamp` (Shadow Type: No Shadows). Then in `Assets/SourceFiles/Settings/PC_RPAsset.asset` set Cascade Count to 2 and Max Distance to 30, which makes the moon's shadows cheaper. Then lower the rain splash rate on `RainSplashes`.
