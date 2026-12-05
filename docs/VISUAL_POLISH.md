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
3b. **The look pass (patch 25):** the set, lamps, signs, rain, sky and fog built from eight reference photos. Written, not yet played. See below.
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

## Step 3b: the look pass (patch 25), how to use
1. Apply the patch, then menu **Apex Singularity > Build Alley Prototype**. The first run paints about 29 small pictures into `Assets/_Project/Art/Textures/Look/` (a moment of waiting is normal).
2. Press Play. Commit the new pictures, materials and `.meta` files.
3. To compare with the old look, untick the object `Props > Dressing` in the Hierarchy. To redo the pictures, menu **Apex Singularity > Re-make Alley Look Pictures** and build again.

## What patch 25 does, and why
- **Set dressing (`AlleyDressing`).** About 980 small meshes with no colliders, so the cutscene camera and the characters are never blocked. Nothing solid stands within 1.5 m of the centre line. Raised kerbs with a pale wet lip, cracked slabs, three rows of windows (some lit), roll-up shutters, doors, ducts, drainpipes, zig-zag fire escapes, scaffolding, dumpsters, bins and bag heaps, orange posts, bollards, pallets and barrels, wires with bare bulbs, a blade sign, and a pink BAR and cyan OPEN neon on the dead end. Towers with lit windows and cyan edge lights stand behind it.
- **Lamps.** Every light is a visible lamp (fixture, bulb, halo). Amber lamps are the main light, one red lamp is over the thief's doorway, cold white bulbs hang on wires, cyan is in the far towers. Only `Light_Lamp` casts shadows (D-023). The red lamp and one bulb flicker (`LampFlicker`).
- **Rain (`AlleyRain`).** Layers: a faint curtain over the alley and the city, a thick layer that follows the camera (`RainFollow`), bright streaks inside the light of each lamp, rings on the big puddles, drips from awnings and air conditioners. The old rain object and its code are gone. The splash rings on the ground still come from `AlleyWetness`.
- **Air (`AlleyAtmosphere`).** Teal-navy fog (the far end turns hazy), three-colour ambient light, a painted cloudy sky (`M_AlleySky`, Panoramic shader) and a rare weak lightning flash (`StormFlash`).
- **Wet look.** Puddles are real wobbly meshes (no square tiles, as in patch 22), the ground reflects the lamps and neon, short soft reflection streaks sit under the main lamps. The reflection probe only sees objects marked Reflection Probe Static, so the dressing is marked static.
- **Walls.** 12 m tall side walls, 4.6 m end walls (D-031).

## Tuning cheatsheet for step 3b
- Everything slow on the laptop: first lower `Density` in `AlleyRain.cs` (1 = as designed, try 0.5). Then untick `Props > Dressing > Backdrop`. Then turn off `StormFlash`.
- All lamps too bright or too dark: `LightScale` at the top of `AlleyDressing.cs`. One lamp: its intensity in `BuildLamps` (hero 8.5, entrance 5.5), `BuildDoorsAndShutters`, `BuildWires`, `BuildDeadEnd`. Or edit the Light in the scene to test (a rebuild resets it).
- Lamp bulbs or neon too hot (a big white glare): the emission colour of `M_BulbWarm`, `M_BulbCool`, `M_BulbRed`, `M_BulbWhite` in `MakeMaterials`, and the glow number (2.6, 2.4, 2.4) passed to `NeonSignMaterial`. Halo strength is the alpha of each `Halo` colour.
- Rain thicker or thinner: `Density`. Slant: `Wind`. Rain brightness: the alpha in the colours in `AlleyRain.Build` and `AddLampRain`.
- Fog thicker or thinner: `fogDensity` in `AlleyAtmosphere.cs` (0.028). Fog colour: `FogColor`. A brighter far end: the alpha of the `StreetGlow_*` and `EndMist` sprites in `BuildBackdrop`.
- Sky brighter: `_Exposure` in `M_AlleySky` (1.15). No lightning: untick the component on `Lights > StormFlash`, or lower its Strength.
- Moon: colour, intensity and shadow strength in `AlleyAtmosphere.Apply`.
- Floor not wet enough: smoothness of `M_PuddleWater` (0.98) and of the asphalt in `AlleyTextures.cs`. More or fewer puddles: the `puddles` table in `BuildGround`.
- Bricks too dark or too bright: `Tint` in the `Sets` table of `AlleyTextures.cs` (patch 20), then **Apply Alley Textures To Open Scene**.
- A flickering lamp too nervous: Depth and Dropouts Per Second on its `LampFlicker` component.


## Patch 26 tuning (rain, bags, cones, purse)
- Rain too thin or too thick: `width` (the 0.016 values) in `AlleyRain.Build`. Streaks too long: `length` (0.022 alley, 0.03 near). All drops the same speed: raise `SpeedSpread`. Lean: `WindForce`.
- Too many or too few splashes: `SplashChance` (droplets) and `RingChance` (rings) at the top of `AlleyRain.cs`. Slow on the laptop: lower both first, then `Density`.
- Trash bags too bright or too dark: smoothness and colour of `M_TrashBag`, `M_TrashBagGrey`, `M_TrashBagBlue` in `AlleyDressing.MakeMaterials`. Still glinting: set smoothness lower. Heap shapes: `BagHeap` in `AlleyDressingProps.cs` (sizes, how many lie down). Heap places: `BuildTrashHeaps`.
- Cone or post position: `ConeSpots` and `PostSpots` in `AlleyDressingProps.cs` (the keep-out boxes follow them by themselves). A new solid prop: add a `KeepOut` line in `PlanObstacles`.
- Purse size: `Width`, `Height`, `Depth` in `AlleyPurse.cs`. Purse glow: `Glow`. Purse too high or low in her hand: the `0.36` in `AlleyDirector.HoldPurse`.

## Patch 27 tuning (rain landings, thief look, dead limbs)
- Rain too faint or too heavy: the `alpha` colours and `width` values in `AlleyRain.Build` (near layer 0.6 and 0.016). Slow on the laptop: lower `Density`, then the five chances at the top of `AlleyRain.cs` (`DropletChance`, `RingChance`, `CrownChance`, `JetChance`, `MistChance`).
- Splashes too big or too small: the `startSize` values in `MakeSplashCrown`, `MakeSplashJet`, `MakeSplashRing`. Spray too wild: speed and `shape.angle` in `MakeSplashDroplets`.
- To repaint the pictures after changing a painter in `AlleyTextureFactory`: menu **Re-make Alley Look Pictures**, then build.
- The thief's face is a bit off: while playing, select the thief and change `Face Correction` on `ThiefReactions` (X tips the face down with +, Y turns it to his right with +). Tell Claude the final numbers. The Console line `[ThiefReactions] Looking at Raaid` says the error.
- Dead arms and legs: `Limp Limbs`, `Limp Legs`, `Limb Gravity` (lower = slower fall), `Limb Speed Kept` on `ThiefReactions`. `Dead Head Faces Sky` untick to keep the held head.

## Patch 28 tuning (look into the lens, rain on road and people)
- Too many or too few splashes on the road: select `RainSplasher` (under Environment > Rain) and change `Road Splashes Per Second` (600). Lower it first if the laptop struggles. `Nearest Road Splash` and `Farthest Road Splash` set the band in front of the camera.
- Too many or too few on the people: `Body Splashes Per Square Metre` (75, about 50 a second on a person). `Skin Smoothness` (0.65) is how wet the skin shines; 0 leaves the materials alone.
- Splashes too bright in the dark: `Dark Brightness` (0.45). They get brighter near lamps by themselves.
- Splash sizes and chances: the `Splash` method in `RainSplasher.cs` (crown, ring, jet and mist chances and sizes, droplets per splash). The look of each part is in the `Free...` functions of `AlleyRain.cs`.
- Repaint the pictures after changing a painter: menu **Re-make Alley Look Pictures**, then build.
- The thief still looks wrong: read the Console line `[ThiefReactions] Looking at the camera lens`. It says what the face axis came from. If it says the neutral pose could not be read, tell Claude. Otherwise turn `Face Correction` on `ThiefReactions` while playing (X tips the face down with +, Y turns it to his right with +) and tell Claude the final numbers. `Eye Above Head Bone` and `Eye Forward Of Head Bone` move the point he looks from.
