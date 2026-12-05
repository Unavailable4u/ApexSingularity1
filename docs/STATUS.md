# Project Status

**Last updated:** 2026-12-05 (patch 28)

## Summary
Pre-production. The game is called **Sever** (working title until 2026-12-03: Apex Singularity). Each game is titled `Sever: N.L`, for example `Sever: 0.E`. The story is drafted, the art direction is chosen, the Unity project exists and is on GitHub with LFS. The alley prototype is built and plays (code under `Assets/_Project/Scripts/`).

## Done
- Story: Edition 1 and Chapter 1 (The Questions) drafted in `GamePlan.md`.
- Decisions: stylised art, Unity (URP), Blender, laptop plus a friend's RTX 5060 PC (see `DECISIONS.md`).
- Concept art for Raaid-1 at 22 and 28 (front and back) in `art/concept/raaid/`.
- Tools installed: Unity Hub and Unity Editor (6.6), Blender.
- Tripo AI test meshes made (not final, not in the repo).
- This repo scaffold.
- Face base for Raaid at 22 (untextured, from Meshy AI) in `art/blender/raaid_22_face_base.blend`. Not rebuilt yet.
- Unity project created, pushed to GitHub with Git LFS (all LFS-pattern files verified as pointers).
- 2026-12-02 cleanup: Unity tutorial content removed, ignore and LFS rules completed, `_Project` folders created, game renamed.

## In progress
- Alley prototype step 1 (T-101 to T-103): built and playtested by the owner. It works.
- Alley beat 1, the snatch (T-104a): played in Unity and works.
- Alley beats 3 and 4, the bump and story punch 1 (T-104b, first half): played in Unity and works.
- Alley beat 5, sit on the thief and story punch 2 (T-104b, second half): played in Unity and works.
- Alley beat 6, the player's punch and the counter (T-105): played in Unity and works.
- Alley beat 7, the messenger's warning bar (T-106): played in Unity and works.
- Mixamo mannequin was the first stand-in (T-112, T-113, done). Replaced by Quaternius in patch 12 (D-019).
- Quaternius Universal Base Characters and Universal Animation Library are in `Assets/ThirdParty/Quaternius/`, set to Humanoid (about 43 clips, no get-up or stumble).
- Patch 12 (applied to the repo, not yet run in Unity): the alley cast is the Quaternius Superhero male (Raaid, and the thief with a flat red tint) and female (the woman). Controller uses Idle_Loop, Walk_Loop, Sprint_Loop and Punch_Cross. New editor tool `QuaterniusSetup` renames clips (`Armature|Idle_Loop` to `Idle_Loop`) and makes every `_Loop` clip repeat. The builder runs it by itself.
- Patch 12 played by the owner (2026-12-02): the punch and the sprint are OK. The woman's fall (lying flat) and Raaid lying flat on the thief look wrong. `Death01` is usable for about its first half. `Sitting_Idle_Loop` is a sit on an invisible object.
- Patch 13 (written, not yet played, D-022): `Death01` held part of the way for both falls, Raaid sits upright on the thief's chest and punches with his arms, `Sitting_Exit` to stand up, and the spared thief gets up by playing his fall backwards (T-115).
- Decided (D-020): beats 1 to 5 of the alley move to Timeline and Cinemachine. The player's punch, warning, kill or spare and endings stay in C#. Plan in Phase 1c of `TASKS.md`.
- Known (T-115): the woman and the thief fall like dolls, Raaid sits on the thief as a stiff, leaning body. The new library has no get-up or stumble clip.
- Patch 29 (written, maths checked in Python, not run in Unity): the thief's face axis is taken from the live upright pose and checked against eye bones when the rig has them (`ThiefReactions`, `flipFaceAxis` if still backwards); rain splashes are scaled down with `splashAmount` and `splashSize` (`RainSplasher`).
- Patch 28 (written, compile-checked and run against a Unity stand-in, not run in Unity, D-035): the thief's face axis is measured from the avatar's neutral T-pose and he looks from his eyes (`ThiefReactions`), so he should look into the camera lens; rain splashes are emitted straight onto the road everywhere and onto the head, chest, arms and legs of every person (`RainSplasher`, new, built by `AlleyRain`), their skin is a little wet, and the droplets, crown, jet and ring pictures were repainted (`AlleyTextureFactory`).
- Patch 27 (written, compile-checked and the thief code run against a Unity stand-in, not run in Unity, D-034): the rain has crisp streaks and landings made of a ring, a crown, a rebound jet, spray and mist (`AlleyRain`, new pictures in `AlleyTextureFactory`), the old random white rings are gone (`AlleyWetness`); the thief's head is solved to face Raaid or the camera (`ThiefReactions`, `faceCorrection`); at the killing punch his arms and legs go limp and fall onto the road, and his head rests facing the sky.
- Patch 26 (written, compile-checked and partly run against a Unity stand-in, not run in Unity, D-033): rain drops fall at different speeds, land on the road and splash (`AlleyRain`); the thief raises his hands and looks at Raaid while Raaid sits on him (`ThiefReactions`); the purse is the pink quilted clutch from the owner's design and is held in the hand (`AlleyPurse`, `AlleyDirector.HoldPurse`); the thief hides crouched and rises after the woman passes; trash bags are lumpy, varied and matte, cones and posts follow the photos, and nothing overlaps (`AlleyDressingProps`).
- Patch 25 (written, compile-checked and run against a Unity stand-in, not run in Unity, D-030 to D-032): the alley look pass. The set is built by code (`AlleyDressing`, `AlleyKit`, `AlleyTextureFactory`), the rain is in layers (`AlleyRain`, `RainFollow`), the air is teal with a cloudy sky and rare lightning (`AlleyAtmosphere`, `StormFlash`), and some lamps flicker (`LampFlicker`). Walls are now 12 m tall with low end walls. Also fixes the lost glow on script-made materials.
- Patch 23 (written, compile-checked with a stand-in, not run in Unity): the sit hop no longer mixes in walk legs, the thief squirms, shakes his head and pleads while he is beaten (`ThiefReactions`, `thiefPleaLines`), each seated punch runs in slow motion (`seatPunchTimeScale`) and snaps his head, and after the fifth punch he does not move again. Run **Apex Singularity > Build Alley Prototype** to make the plea data files.
- Patch 22 (written, not run in Unity): puddle boxes removed, punch count hidden, left arm held during punches, spared thief gets up by `Death01` stepped backwards, and Raaid turns to watch him run so he stays in the shot.
- Patch 21 (written, compile-checked with a stand-in, not run in Unity, D-025): the alley is a directed cutscene. Raaid walks down the alley by himself, the camera starts over his right shoulder, cuts to first person at the bump and stays there for the whole beating, and returns over his shoulder when he stands up. No WASD and no mouse look; the only inputs are click (punch) and E (let go). New script `CutsceneCamera`. Run **Apex Singularity > Build Alley Prototype** to rebuild.
- Patch 20 (written, compile-checked against a stand-in, not run in Unity): visual polish steps 2 and 3. Lamp shadows, contact ovals under the characters (`BlobShadow`), CC0 textures from ambientCG on the asphalt, brick and concrete, a baked reflection probe and rain splashes. Run **Apex Singularity > Download Alley Textures (CC0)** once, then **Build Alley Prototype**. Details and tuning: `docs/VISUAL_POLISH.md`. Patch 19 (post-processing) is also not yet played.
- Patch 18 (written, not run in Unity): the sitting pose is held for the whole sit, and fallen bodies are settled onto the ground by measuring their lowest point.
- Patches 16 and 17 (written, compile-checked with a stand-in, not run in Unity): `SeatPunchPose` holds the owner's hand-made sit-and-punch pose (spine, both knees, forward lean). It follows the seated punch in the game by itself and the builder adds it to Raaid. Check the Console for `[SeatPunchPose]` lines. Thighs still to be added.
- Patch 15 (written, not yet played): Raaid bends over and punches DOWN at the thief's face from the seat (`LocomotionAnimator.AimSeatedPunch`). Patch 14 was played: the sit is right, the punch was straight.
- Alley beat 8, kill or spare with both endings (T-107, and the ending lines of T-109): the kill ending reached the end in Unity (Console: Ending reached: KILL). The spare ending is still to be played. Beat sheet: `docs/ALLEY_SCENE.md`.

## Next
000000. Apply patch 28, run **Apex Singularity > Build Alley Prototype** (four new small pictures are painted), press Play. Report: does the thief look into the lens while Raaid sits on him (send the Console line `[ThiefReactions] Looking at the camera lens`), is there splash on the dry road, on the thief's face and chest and on Raaid's thighs and hands, and the frame rate on the laptop. Commit the new pictures (`T_Look_Speck`, `T_Look_SplashCrownB`, `T_Look_SplashJetB`, `T_Look_RingThinB`), `RainSplasher.cs` and all `.meta` files.
00000. Apply patch 27, run **Apex Singularity > Build Alley Prototype** (four new small pictures are painted), press Play. Report the rain (streaks and splashes against the stills), whether the thief looks at the camera while Raaid sits on him (send the Console line `[ThiefReactions] Looking at Raaid`), and whether his hands and legs lie on the road after the kill. Commit the new pictures (`T_Look_RainStreakCrisp`, `T_Look_RingThin`, `T_Look_SplashCrown`, `T_Look_SplashJet`) and all `.meta` files.
0000. Apply patch 26, run **Apex Singularity > Build Alley Prototype**, press Play. Report the rain fall and splashes, the crouching thief and his rise, the purse in her hand, the thief's hands-up and look at Raaid, the bags and the cones. Commit the new pictures `T_Look_PurseQuilt.png` and `T_Look_PurseFlap.png` and all `.meta` files.
000. Apply patch 25, run **Apex Singularity > Build Alley Prototype** (the first run paints about 29 small pictures), press Play. Report the frame rate on the laptop, whether the lamps, neon, rain and wet floor look right, and anything that blocks the cutscene camera or a character. Commit the new pictures (`Assets/_Project/Art/Textures/Look/`), the new materials and all `.meta` files. Tuning list: `VISUAL_POLISH.md`.
00. Apply patch 23, run **Apex Singularity > Build Alley Prototype**, press Play. Report the sit hop, the thief's movement and lines, the slow motion and whether he is still after punch 5.
0. Apply patch 22, run **Apex Singularity > Build Alley Prototype**, press Play and choose to spare him. Report the get-up, the escape shot and the left arm. Commit the rebuilt scene.
1. Apply patch 21, run **Apex Singularity > Build Alley Prototype**, press Play. Report how the shoulder shot and the first-person shots feel (see the 2026-12-03 DEVLOG entry for what to look at). Patches 13 to 20 are still to be played as well.
1b. (older step, still valid) Apply patch 13, run the builder, press Play. Report how the woman's fall, the thief's fall, Raaid sitting and punching, and the stand-up look (T-115). Press R to replay. Send the Console text if anything is red. The numbers to tune are on `AlleyDirector` (falls, sitting).
2. Build the alley Timeline: an Animation track per character, Cinemachine shots, and signals for the purse, hit-stop, camera shake and the punch counter (T-118b to T-118e).
3. If a pose still looks wrong after tuning, decide where to get one extra clip (T-115).
4. Then sound (T-116).
5. After that: the proper Raaid model on the same Humanoid skeleton (D-015, D-017).
6. Side track, later: rebuild the Raaid face and body properly (D-015).

## Problems and blockers
- The repo is public by the owner's choice (D-021).
- About 148 MB of tutorial videos are still in Git history (commit 1) even though the files are removed. Harmless for now. Optional fix: rewrite history while the repo is tiny (needs a force push, ask first).
- Unity template content still sits in `Assets/` (see `CONVENTIONS.md`).
- The scripts could not be test-compiled in Unity by the assistant. Any red error in the Unity Console after the first open should be sent back for a fix.
- `AlleyDressingProps.cs` and `AlleyPurse.cs` are new and have no `.meta` files yet. Unity creates them when the project opens. Commit them then.
- `QuaterniusSetup.cs` is new and has no `.meta` file yet. Unity creates it when the project opens. Commit it then.

## Tool versions (fill in)
- Unity: 6000.6.11f1 (from `ProjectSettings/ProjectVersion.txt`).
- Blender: (version?)
- Git / Git LFS: installed (LFS verified working in the repo).

## Hardware
- Laptop: IdeaPad Slim 3 15ABR8, Ryzen 7 7730U, integrated Radeon graphics, 16 GB RAM (13.8 GB usable), about 174 GB free.
- Friend's PC: RTX 5060, for renders and quality checks.

## Open decisions (details in `GamePlan.md`, section 14)
- Younger Raaid models for the hideout memory flashes: **deferred, the owner will decide later.**
- Are the concept-art jackets his home clothes, with the hoodie, mask and glasses getup only for going out? (Question 32)
- Cold-open wake-up scene: first-person or third-person? (Question 26). The alley is settled: third-person (D-014).
- Language: English, Bengali or both? (Question 27)
