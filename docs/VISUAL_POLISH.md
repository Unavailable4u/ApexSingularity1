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
2. Shadows: turn on shadows for the main lamp, add contact shadows under the characters (SSAO is already on).
3. Textures and wetness: free CC0 PBR textures (ambientCG, Poly Haven) on asphalt, brick and concrete, a reflection probe, rain splashes.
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
