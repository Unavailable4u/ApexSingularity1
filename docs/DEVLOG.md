# Dev Log

Newest entries first. One entry per work session: what we did, what we learned, what is next.

## 2026-12-05 (night): Thief's face axis from the live pose, less splash (patch 29)
**Done**
- Owner's brief after playing patch 28: the rain splashes too much, and the thief's head still goes the opposite way from the lens, every time.
- **Thief's head (`ThiefReactions`, `HeadTurn`).** Patches 27 and 28 both guessed which way his face points (the start-up pose, then a T-pose from shoulder positions) and both went the wrong way in Unity. Now the axis comes from something certain: while he is upright, not crouching and his head is not turned (`HeadTurn.IsTurned`, new), his face points along his root's forward (the model sits on the root with no turn, and the director moves him along that forward). 40 such frames are averaged (`SampleLiveFace`, runs by itself while he stands up and runs at Raaid, before the fall). If the rig has eye bones the axis is also checked against them and turned round if the eyes are behind it (`CheckAgainstEyes`). The T-pose measurement stays as the fallback. New switches: `calibrateFromPose` (on), `flipFaceAxis` (off; tick it while playing if the face is still exactly backwards) and `maxLookTurnCap` (110 degrees, because an older scene still holds 175 in `maxLookTurnDegrees`, so a changed default would not reach it). The Console line now also says which method gave the axis, how far it was from the T-pose result (over 25 degrees = that was the old bug) and what the eye check found.
- **Rain (`RainSplasher`).** Two new dials on top of the old numbers: `splashAmount` (0.6, how many splashes on the road and on people) and `splashSize` (0.85, how big each one is). They are new fields on purpose: the old numbers (600 a second, 75 per square metre) are saved in an existing scene and a changed default would not reach them. Raise them back to 1 for the patch 28 look.

**Learned**
- I cannot run Unity and the FBX files are Git LFS pointers, so the real rig is still unseen. I checked the maths of the new calibration and the face solve in Python: 2000 random rigs (random bone axes), calibrated standing with a few degrees of head bob, then thrown into a random lying pose with a random head: the face ended within about 10 degrees of the target every time (the error is the bob), none backwards. This does not prove what Unity's bones do. The Console line is the real check.
- The committed `Prototype_Alley.unity` has no `ThiefReactions` or `RainSplasher` in it: the scene on the owner's machine is newer than the one in the repo.

**Not changed on purpose**
- The surrender pose, the dead limbs, the director, the rain look and the pictures.
- `AlleyShadows` still tries to set `additionalLightsShadowResolutionTier` outside play mode (Console: InvalidOperationException). Harmless, separate from this brief.

**Next**
- Owner: apply the patch, press Play (no rebuild needed). Check the thief's face in the first-person shot and send the Console line `[ThiefReactions] Face axis taken from the live standing pose` and the one after it, `Looking at the camera lens`. If the face is exactly backwards, tick `Flip Face Axis` on the thief while playing and say so. Rain: change `Splash Amount` and `Splash Size` on the RainSplasher object while playing until it looks right.

## 2026-12-05 (later): Thief looks into the lens, rain lands on the road and on the people (patch 28)
**Done**
- Owner's brief after playing patch 27 (screenshot of the first-person shot plus the three reference stills): the thief's head is still bent down instead of looking at the camera lens, the droplets should look like the stills, and although it is raining the rain does not look like it falls on Raaid, on the thief or on the road where there is no puddle.
- **Thief's head (`ThiefReactions`).** Patch 27 measured the face axis once in `Start`. This script has execution order 50, so that runs after the director's `Start` (the thief is already being set up), and it assumed the head bone's own axes, which I cannot see (the FBX files are Git LFS pointers). Now `MeasureFace` reads the avatar's own neutral T-pose (`HumanPoseHandler` with every muscle at 0, every bone put back exactly afterwards) and finds the front of the body from the spine and the line between the shoulders. So it does not depend on when it runs or on how the rig's bones are turned. If the neutral pose cannot be read it falls back to the old way and says so in the Console. He also aims from his eyes (`eyeAboveHeadBone`, `eyeForwardOfHeadBone`) and not from the neck, solved twice, which matters at a distance of about a metre. The Console line now says what the axis was measured from, which bone axes are face and top of head, and how far his head is bent from the spine.
- **Rain on the road and on the people (new `RainSplasher`, `AlleyRain`).** A splash used to need a falling drop to hit one collision plane (a small share of the time) and a body is not a plane. Now `RainSplasher` emits splashes straight into five particle systems that `AlleyRain` builds (specks, crowns, rings, jets, mist): about 600 a second on the road around the camera (dense near the lens, thinner far away, brighter near lamps, kept inside the alley), and on every person. A person is eleven boxes (trunk, head, arms, forearms, thighs, calves) measured from the bones every frame. Only the face of each box that looks most upward catches rain, so the thief lying on his back gets rain on his face and chest, and Raaid on his shoulders, thighs and hands. Streaks that cross a body are hidden by the body (depth test), so they end at his skin where the splash is. The skin gets higher smoothness (`skinSmoothness`) so the lamps shine on it like on wet skin.
- **Droplets (`AlleyTextureFactory`).** A new picture `Speck` (round bright head, short tail) replaces the short line for the spray. The crown is a glassy bowl with a bright rim and teal water (the grey slab is gone), the jet is a teal pin with a bright round head, and the ring has a much fainter inner ring so it no longer looks like a target. New picture file names (`T_Look_SplashCrownB`, `T_Look_SplashJetB`, `T_Look_RingThinB`, `T_Look_Speck`) because `AlleyKit.Picture` keeps an existing file. The sub-emitter splashes of patch 27 stay.

**Learned**
- I cannot run Unity. I compiled `ThiefReactions`, `RainSplasher`, `AlleyRain` and `AlleyTextureFactory` with `mcs` against a small stand-in for the Unity API, and ran them. Head: 200 random rigs (random bone axes, a body lying on its back, the head thrown at random) all ended with the face within 1.6 degrees of the camera lens, never rolled. Rain: in ten seconds of play on a thief lying on his back, no splash landed outside the alley, the road splashes were densest near the camera, and the body splashes sat on the chest, head, arms and legs (heights 0.11 to 0.31 m on a body about 0.3 m thick). I looked at the painted pictures. This does not prove how Unity draws it. The stand-in's `HumanPoseHandler` only mimics the neutral pose, so the real check is the Console line.
- The Unity Console prints `[ThiefReactions] Looking at the camera lens: ...`. If the face still points wrong, that line tells which bone axis is the face, and `Face Correction` can be turned while playing.

**Not changed on purpose**
- The falling streaks, the collision plane and its sub-emitter splashes, the surrender pose, the dead limbs, the purse, the hiding thief and the props.

**Next**
- Owner: apply the patch, run **Apex Singularity > Build Alley Prototype** (it paints four small pictures), press Play. Check: does the thief look into the lens while Raaid sits on him (send the Console line `[ThiefReactions] Looking at the camera lens`), is there splash on the dry road, on the thief's face and chest and on Raaid's thighs and hands, and is the frame rate still fine on the laptop. Commit the four new pictures, `RainSplasher.cs` and all `.meta` files.

## 2026-12-05: Rain that reads like the stills, thief that faces Raaid, dead limbs that fall (patch 27)
**Done**
- Owner's brief after playing patch 26 (with screenshots): the thief almost looks at the ground instead of at Raaid, the rain drops still do not fall like the three reference stills, and when the thief dies his hand still floats in the air.
- **What the screenshots showed.** The white double rings on the road were not the drops at all: they came from `AlleyWetness` (a random ring emitter) and the picture was two even white rings, like a target. The falling streaks were a soft glow thinner than a pixel at the 0.31x Game view scale, so they were nearly invisible. The dead thief lay on his back with both forearms still raised and the hands hovering.
- **Rain (`AlleyRain`, `AlleyTextureFactory`, `AlleyWetness`).** Four new pictures painted by code: `RainStreakCrisp` (a hard bright line with a brighter head), `RingThin` (one thin broken ring), `SplashCrown` (a bowl of water with a jagged rim and flung droplets) and `SplashJet` (a thin column with a round head and a small drop, the pin shapes in the third still). A landing is now five sub-emitters that start where the drop hit: droplets (20 in 100), ring (12), crown (10), jet (4) and a faint mist (5). Streaks are crisper, brighter and a little thicker (near layer: alpha 0.6, 800 a second). The ground plane is added with `AddPlane` (patch 26 used `SetPlane` on an empty list, which may not register a plane, so drops may have fallen through the road). The old random ring emitter in `AlleyWetness` is removed (and deleted from older scenes). The pictures have new file names on purpose, because `AlleyKit.Picture` keeps an existing file and would have reused the old ones.
- **Thief looks at Raaid (`ThiefReactions`).** The head is now solved directly: the script computes the head orientation that points his face at the target with the top of his head toward the torso's crown side (no roll), and sets it, instead of nudging the head by the shortest turn. The turn limit went from 80 to 175 degrees (`maxLookTurnDegrees`, renamed so an old saved 80 in the scene cannot stay). In the first-person shot he looks into the camera lens (`lookIntoCameraWithin`). `faceCorrection` (Inspector, works while playing) tips or turns the face if the measured face axis is off. The Console prints once per run how many degrees off Raaid his face is.
- **Dead man (`ThiefReactions`).** On the killing punch `limpActive` starts: each arm and leg becomes a two-bone chain pinned to the shoulder or hip. The elbow and wrist (knee and ankle) fall under gravity, keep the bone lengths, rest on the road (`groundLevel`, set by the director), cannot fold backwards and (arms) cannot sink into the torso (a capsule from hips to neck). The bones then follow the points. The fall starts from where the hands were drawn, so there is no pop. His head comes to rest facing the sky (`deadHeadFacesSky`). The director passes `groundLevel` on the killing blow. Untick `limpLimbs` or `limpLegs` to go back.

**Learned**
- I cannot run Unity, but this time I could run the real code. I compiled `ThiefReactions` against a small stand-in for the Unity maths and skeleton and ran it on a body lying on its back. Old code after death: wrists stay 0.48 m above the road forever. New code: wrists 0.04 m (on the road), elbows 0.07 m, knees and ankles down, bone lengths unchanged, no NaN, same at body scale 0.8 and 1.3, and also when the hands start right over his face. Release (R to replay) hands every bone back exactly and a second death works. The look test put his face within about 2 degrees of Raaid for head poses from 70 degrees back to 110 degrees forward. With the OLD code the same test also got within about 8 degrees, so the 80 degree limit alone did not explain "looks at the ground". The real cause may be how the face axis is measured in the real model, which I cannot see. That is why the Console line and `faceCorrection` exist.
- I ran the real picture code and looked at the pixels (the old ripple is exactly the target seen in the screenshot), and ran `AlleyRain.Build` against a stand-in for the particle API to check the structure (both landing layers get the plane and all five parts). A rough mock of the camera view from the painted pictures shows the splash parts at a readable size at the 0.31x scale. This does not prove how Unity renders it.

**Not changed on purpose**
- The surrender pose of the arms, the purse, the hiding thief and the props.
- The old pictures `T_Look_RainStreak.png`, `T_Look_Ripple.png` and `T_RainRing.png` stay in the project, unused.

**Next**
- Owner: apply the patch, run **Apex Singularity > Build Alley Prototype** (it paints four new small pictures), press Play. Check: do the streaks show and do the splashes look like the stills, does the thief look at the camera while Raaid sits on him (send the Console line `[ThiefReactions] Looking at Raaid`), do the hands and legs drop onto the road when he dies. Commit the four new pictures and the new `.meta` files.

## 2026-12-05: Rain that lands, pink purse, surrender, hiding thief, props that do not overlap (patch 26)
**Done**
- Owner's brief after playing patch 25: fix how the rain drops fall, make the thief put his hands up and look at Raaid when Raaid sits on him, draw the purse from the design sheet and hold it properly, make the thief hide before the snatch, dim the trash bags, stop the bags and cones overlapping and make both look real (three cone photos supplied).
- **Rain (`AlleyRain`).** Each drop now has its own speed and thickness (before, every drop moved in lock step). Streaks are about 0.4 to 0.5 m long and thin (before they were 0.9 to 1.5 m rods, and near the lens they looked like glowing poles). The wind is a force, so the lean grows as a drop falls. Drops no longer fade out in the air or sink into the floor: they hit a collision plane at the road and die there, and about 14 in 100 throw up 2 to 4 tiny droplets (a sub-emitter at the exact hit point), 5 in 100 also open a small ring, like the splashes in the reference stills. `AlleyWetness` now makes half as many random rings (80 a second, was 160).
- **Surrender (`ThiefReactions`).** When Raaid sits on him the thief raises both hands in front of his face, forearms up, and shakes them ("stop, stop"). He turns his head to face Raaid (the director gives him `lookTarget`, Raaid's head) and the old head shake fades out, because it looked away. The killing punch drops the hands. Done by aiming bones at world directions, so it works however he fell. The direction numbers are public fields (`upperArmOut`, `forearmUp`, `handShakeDegrees` and so on) on the `ThiefReactions` component.
- **Purse (`AlleyPurse`, new).** The yellow box is gone. The purse is built from the design sheet: a long pink patent clutch with diamond quilting, dashed stitching, a dark-edged flap and a gold crown (the picture is painted by code). The director now measures the woman's right hand (palm between wrist and middle knuckle) and parents the purse to the hand bone, so it follows her arm. Before it was fixed to her body, so it floated. The thief gets it the same way, and it lands flap up.
- **Hiding thief (`AlleyDirector`, `LocomotionAnimator`).** The thief waits crouched in the doorway (`Crouch_Idle_Loop`, new `Crouch` state in the controller), his head follows the woman, and he only rises (`riseSeconds`) after she has walked past him (`passDistance`; `lurkSeconds` is now the least time). Untick `thiefHidesCrouched` to go back to standing. I read "seat him" as crouch: hidden low behind the green skip. `Sitting_Idle_Loop` sits on an invisible chair, so it is not used.
- **Props (`AlleyDressingProps`, new; `AlleyDressing` is now a partial class).** Trash bags: each bag is its own lumpy mesh (slumped base, belly, tied neck with a small frill), sizes from 0.3 to 0.78 m, black, grey or blue, some lying down, resting on each other in a heap. They are matte now (smoothness 0.3, no probe reflections; `AlleyKit.Matte`), which removes the coloured glints that read as glow. Cones follow the photos: square chamfered base, tall cone with a rounded top and hole, two reflective bands that follow the slope. The tall posts copy the delineator photo: black octagonal base, orange tube, two bands, a handle. Cone and post glow cut from 0.25 and 0.32 to about 0.05. Every solid thing is listed as a keep-out box (`PlanObstacles`), so no bag lands on a cone, bin, crate, barrel, bollard, the scaffold or the thief's hiding place. The three cones now stand in a line outside the scaffold and the third one lies on its side. Bag heaps moved to free kerb (`BuildTrashHeaps`).

**Learned**
- The old bag heap at z -5.1, the bollards and the knocked-over cone were all on the same few metres of kerb, and the right-hand heap at z 11 was inside the pallets and crates. That was the overlap in the screenshots.
- I cannot run Unity. I compiled every changed script against a small stand-in for the Unity API with `mcs`, and ran the real mesh and picture code to check it: the rounded box faces outward, the painted flap shows quilting and the crown, the bag outline reads as a tied bag, the cone profile is right. This does not prove how it looks in Unity.

**Not changed on purpose**
- The fingers and palm turn of the surrender (the arm bones are aimed, not the fingers). Old materials are overwritten when the builder runs, as before.

**Next**
- Owner: apply the patch, run **Apex Singularity > Build Alley Prototype**, press Play. Check: the splash and the fall of the drops, the thief crouching and rising, the hand grip (if the purse sits too high or low in the hand, change `0.36` in `HoldPurse`), the surrender and where his hands end up, the bags and cones. Commit the two new pictures `T_Look_PurseQuilt` and `T_Look_PurseFlap` and the new `.meta` files.

## 2026-12-04: The alley look pass: wet night, heavy rain, tall walls (patch 25)
**Done**
- Owner's brief: make the alley look like the reference photos (eight night alleys: wet cobbles and amber lamps, teal fog, red and pink accent lamps, fire escapes, bare bulbs on wires, heavy rain, a cloudy sky between tall buildings) and polish it as far as possible.
- The grey blockout (27 boxes) is replaced by a code-built set. New editor scripts: `AlleyDressing` (the layout: raised wet kerbs, cracked slabs, three rows of windows with some lit, roll-up shutters, doors, ducts, drainpipes, zig-zag fire escapes, scaffolding, bins and bag heaps, orange posts, bollards, cones, pallets, barrels, wall lamps, a blade sign, wires with bare bulbs, a pink BAR and cyan OPEN neon at the dead end, towers with lit windows behind it), `AlleyKit` (shared shapes: lathe-turned lamp shades and posts, organic puddles, halos, decals, picture plumbing), `AlleyTextureFactory` (paints every picture by code, no downloads), `AlleyRain` and `AlleyAtmosphere`.
- Rain is now in layers: a faint curtain over the alley and over the city behind it, a thicker layer that follows the camera so streaks cross the lens, bright streaks inside the light of every lamp, rings on the big puddles and drips from awnings and air conditioners. New runtime script `RainFollow` moves the near layer with the camera.
- Colour: teal-navy fog and trilight ambient, amber lamps as the main light, one red lamp over the thief's doorway, a pink neon at the dead end, cold white bare bulbs, cyan lights in the far towers. A painted cloudy night sky shows in the gap between the walls. `StormFlash` gives a rare weak flash of far lightning. `LampFlicker` makes the red doorway lamp and one bare bulb flicker.
- Shape of the alley: the side walls are 12 m tall (they were 8), both end walls are 4.6 m low, so the lit city shows over the dead end and a glowing street shows over the entrance (D-031).
- `AlleyPrototypeBuilder` loses the placeholder doors, windows, pipes, fire escape, lamp pole, crates, dumpsters, the three point lights and the old rain, and calls the new passes. `AlleyWetness` now matches the 12 m walls, bakes a 256 px probe that sees farther, and puts the splash rings on the road only.
- Bug fixed on the way: Unity had switched the glow OFF on `M_NeonSign`, `M_LampGlow` and `M_PursePlaceholder` (the "meta updates" commit shows `_EMISSION` removed). Materials made by script were saved with the flag "emission is black", and Unity drops the glow on re-import. `AlleyKit` and the builder's `MakeMaterial` now set the emission flag to realtime.

**Learned**
- A baked reflection probe only sees objects marked Reflection Probe Static. Before this patch the probe baked an empty room, so the wet ground had almost nothing to reflect. `AlleyKit.MarkStatic` now marks all the dressing (and batching static, to save draw calls).
- The brick, asphalt and concrete pictures are Git LFS pointers in a plain clone, so they cannot be seen outside the owner's machine.
- I cannot run Unity. To check the work I wrote a small stand-in for the Unity API that really builds the objects, ran the real scripts against it (no exceptions: about 980 meshes, 13 lights, 38 particle systems) and drew the result with a small software renderer from the shoulder, portrait, first-person and entrance cameras. The renderer has no shadows from lamps, uses stand-in brick, and approximates bloom and the probe, so the real look in Unity will differ in detail. The compile check also found one real bug (a Vector3 passed where a Vector2 was needed).

**Numbers**
- About 980 decoration meshes (no colliders), 13 lights (only `Light_Lamp` casts shadows, D-023), 38 small particle systems, about 29 generated pictures (about 2 MB). Nothing solid stands within 1.5 m of the centre line.

**Not changed on purpose**
- The post-processing Volume (`VP_Alley`) is not overwritten. The cutscene, the characters, the director and the camera are untouched.

**Next**
- Owner: apply the patch, run **Apex Singularity > Build Alley Prototype** (the first run paints the pictures, give it a moment), press Play, report the frame rate and what looks wrong. Tuning numbers are listed in `VISUAL_POLISH.md`.

## 2026-12-03: The game is called Sever (patch 24)
**Done**
- The owner chose the title **Sever** (D-027). It was *Apex Singularity*. The Unity product name is now `Sever`.
- Every game is titled `Sever: N.L`: the number is the chapter from 0, the letter is the world (D-028). Edition 1 is `Sever: 0.E` (Earth), Edition 2 is `Sever: 0.X`, Edition 3 is `Sever: 0.Z`, Edition 4 is `Sever: 0.A`. Chapter 1 on Earth, six years later, is `Sever: 1.E`.
- Chapters were renumbered to start at 0 (D-029): Chapter 0 = The Editions, Chapter 1 = The Questions, Chapter 2 = The Convergence. `GamePlan.md` was changed in one pass (about 100 references), plus one line each in `STATUS.md` and `TASKS.md`. A "Titles and codes" section with the full table is in `GamePlan.md`, section 2.
- Earlier entries in this log and in `DECISIONS.md` keep the old chapter numbers on purpose. Old 1 = new 0, old 2 = new 1, old 3 = new 2.

**Learned**
- "Exul", "Solus" and "Syzygy" were already used by other games. "Sever" is also a small Steam studio's name (Sir Brante). Fine for a learning project, but check again before any public release.

**Not changed on purpose**
- The code namespaces (`ApexSingularity.*`) and the Unity menu names ("Apex Singularity > ..."). The docs refer to them by name and players never see them. `CLAUDE.md` also still says the old title.

## 2026-12-03: Thief pleads and squirms, slow-motion seated punches, sit-hop fix (patch 23)
**Done**
- Owner's brief: a messy animation shows when Raaid jumps onto the thief to sit. The thief should act while he is punched, sat on and lying there (move, beg: "sorry, don't beat me"). The seated punches are too fast: slow motion, and the thief's head should move with each hit. After the fifth punch he must not move at all.
- Sit hop: while Raaid hops onto the thief the script moves his root about a metre in 0.6 s. `LocomotionAnimator` read that as walking, so the Speed number rose and walk or run legs mixed into the sit blend. Now Speed is held at 0 for as long as a fall, sit or stand-up pose is playing, and every pose blends out of idle. The sit blend is longer (`sitBlendSeconds` 0.3) so the legs fold in the air instead of snapping.
- New `ThiefReactions` (`Scripts/Combat/`). Twists a few thief bones on top of the held fall pose: breathing, a "no, no" head shake, arm and leg twitches. Each punch snaps the head (alternating sides, pushed down and away from the fist) and jolts the chest and arms, through a small spring. He gets weaker with each punch. `Die` gives one last snap, slumps the head a little, and then nothing moves again. The director adds the component by itself if the scene was built before it existed.
- Thief lines: `thiefPleaLines` on `AlleyDirector`, seven `StoryLine` files (`Line_Thief_Plea_01` to `07`) made by the builder. He speaks when he lands after punch 1, at every punch, and again every few seconds while the game waits for the player. They stop at the killing punch and when he is let go. If the scene has no lines yet the director uses a built-in copy of the same text.
- `SubtitleBox` has a second strip (`ShowSecondary`) so his lines do not wipe out the woman's. Subtitles now count real time, so slow motion does not stretch them.
- Slow motion: every punch from the seat runs at `seatPunchTimeScale` (0.45) and eases back to 1 afterwards (`slowMotionEaseSeconds`). The hit-stop gives back the speed it found instead of always 1. The standing punch 1 is unchanged.
- `CutsceneCamera`: the aim point trails the thief's head a little (`focusFollowSharpness` 5), otherwise the camera would follow his head and the snap would not show.
- Compile-checked with a C# compiler against a stand-in for the Unity API (`AlleyDirector`, `ThiefReactions`, `LocomotionAnimator`, `SubtitleBox`, `CutsceneCamera`). The head spring was simulated: same size at 30, 60 and 120 fps. Not run in Unity. The builder change is editor-only and was checked by eye.

**Learned**
- A hand-written spring that takes one big step per frame loses most of its kick at a low frame rate. Use small fixed sub-steps.
- A character whose root is moved by a script should hold the Animator Speed at 0 during poses, or the blend tree plays walk legs.

**Next**
- Owner rebuilds the scene (**Apex Singularity > Build Alley Prototype**) so the plea files are made, plays it, and reports: is the sit hop clean now, how do the thief's movement and head snaps look, are the seated punches slow enough (`seatPunchTimeScale`), and does he stay completely still after the fifth punch.

## 2026-12-03: Floor tiles, punch count, left arm, get-up and escape shot (patch 22)
**Done**
- Removed the three puddle boxes from the builder. They read as flat square tiles.
- The punch count is no longer drawn. `PunchCounter` still counts, so the kill at 5 works as before.
- The left arm holds its pre-punch pose during every punch, standing or sitting (`freezeLeftArm` on `LocomotionAnimator`). The seated aim always uses the right arm.
- Spared thief get-up: `Death01` is now stepped backwards frame by frame, with his lowest point kept on the ground, then he turns and runs. The old code set a negative Animator speed.
- Escape shot: Raaid now turns to watch the thief (`watchTurnSpeed`), so the shoulder camera keeps him in frame.
- Changed gameplay scripts checked with a C# compiler against a stand-in for the Unity API. The camera framing was checked with a small simulation. Not run in Unity.

**Learned**
- To play a clip backwards from a script, set each frame with `Animator.Play` and a normalized time. A negative `Animator.speed` does not do it.

**Next**
- Owner rebuilds the scene (**Apex Singularity > Build Alley Prototype**), plays the spare ending, then commits the rebuilt scene.

## 2026-12-03: The alley becomes a cutscene with a shoulder camera and a first-person beating (patch 21)
**Done**
- Owner's brief: Raaid is WALKING when the scene starts, not standing. The camera starts close over his shoulder (the old one was far away and looked down from above). At the bump it goes first person for the whole beating. Only when Raaid is standing again does it return to third person. No WASD, no mouse look.
- Found why the old camera was so high and far: Raaid's root object sits at his waist (y 1.05), unlike the thief and the woman whose roots are at their feet, and the camera aimed 1.6 m above that root, 3.2 m back. The new camera follows his head bone instead, so it does not care where the root is.
- New script `CutsceneCamera` (`Scripts/Cinematics/`). Two shots. Third person: 1.5 m behind his head, 0.55 m to the right, 0.15 m above, field of view 52. First person: at his eyes (above and in front of the head bone), looking at the thief's head bone, field of view 72, and his head is shrunk to nothing during the shot so the camera never sees inside his face. Blends between shots (`toFirstPersonSeconds` 0.12, `toThirdPersonSeconds` 0.8), keeps the old `Shake`, and keeps Esc to free the mouse. It has no mouse look.
- `AlleyDirector`: Raaid now walks down the alley by himself (`raaidWalkSpeed` 1.5, same as the Walk_Loop clip) from z -9.5 until the thief bumps into him. The thief aims at where Raaid is now, every frame. At the bump Raaid stops and the camera cuts to first person. It stays there through both story punches, the sit, the player's punches and the choice. After `StandUpRaaid` it comes back to third person. In the kill ending Raaid says his lines while still sitting (first person) and the third-person shot comes when he has stood up, then holds 2.5 s (`endHoldSeconds`). In the spare ending the third-person shot is on while the thief gets up and runs.
- The player no longer gets walking control at the end. The scene stays on the shoulder shot and R replays it. The hint text says so.
- Builder: Raaid starts at z -9.5, no `CharacterController`, no `PlayerMotor`, no `ThirdPersonCamera`, field of view 52. `PlayerMotor` and `ThirdPersonCamera` are still in the repo, unused, for later scenes.
- Checked `CutsceneCamera` and `AlleyDirector` with a C# compiler against a stand-in for the Unity API. Not run in Unity.
- Simulated the timing of the walk: the snatch happens about 4.3 s in, the bump about 5.7 s in at z -0.9. The woman is snatched about 8 m in front of the camera and the thief then runs straight at it.

**Not done yet**
- Not played. Likely tuning: `thirdDistance`, `thirdShoulder`, `thirdHeight` (how close the shoulder shot is), `eyeUp` and `eyeForward` (where the eyes are), `hideHeadInFirstPerson` (untick if his head shows up wrongly), `raaidWalkSpeed` (raise it if his feet slide), `bumpDistance`.
- Raaid's own shadow has no head during first person (the head is shrunk). It should not be noticeable.
- The shots are driven by code, not by Cinemachine and Timeline (D-025). That is still T-118b to T-118d.

**Next**
- Owner presses Play, then reports: does the shoulder shot feel close enough, is the cut to first person at the right moment, can the fist be seen in first person, does the camera clip into anything, does the third-person shot after standing frame the body well. Send the Console text if anything is red.

## 2026-12-02 (evening): Shadows, textures and a wet look (patch 20)
**Done**
- Visual polish steps 2 and 3 (`docs/VISUAL_POLISH.md`). Four new scripts: `AlleyShadows`, `AlleyTextures`, `AlleyWetness` (editor tools, each with a menu item) and `BlobShadow` (runs in the game). The builder calls the three tools as its last steps, so a rebuilt scene has everything.
- Shadows: the street lamp now casts soft shadows (medium size, because six sides of the default size would not fit the 2048 shadow atlas). The glowing bulb does not cast. Each character gets a soft dark oval on the ground that follows the body's footprint.
- Textures: a menu tool downloads three CC0 packs from ambientCG (Asphalt031, Bricks097, Concrete034, 1K JPG), imports the colour, normal and occlusion maps, converts roughness into URP smoothness (squeezed into a wet range) and wires the three materials. The tiling is fixed from the real box sizes. The ids, tile sizes, tints and shine ranges are in one table at the top of `AlleyTextures.cs`.
- Wet look: a baked reflection probe over the whole alley (characters hidden during the bake) and rain splash rings on the ground.
- Checked the four scripts with a C# compiler against a stand-in for the Unity API. Not run in Unity.

**Learned**
- The URP asset already allowed additional light shadows. The only trap was the default shadow size for a point light.
- ambientCG's direct links look like `ambientcg.com/get?file=<id>_1K-JPG.zip`. Their old v2 API is frozen, v3 is current. The packs are CC0.
- `Mathf.SmoothStep` is not the shader smoothstep, so `AlleyTextures.Ramp` is used for soft edges.

**Not done yet**
- I picked the three ambientCG ids from the current popular list without seeing them. If a pack looks wrong, change the id in the table and download again.
- Tint, tile size and shine numbers are first guesses. Tune them by eye (cheatsheet in `VISUAL_POLISH.md`).
- Rain splashes and contact ovals are simple. Camera and timing (Cinemachine, Timeline) come next.

**Next**
- Owner runs the download, rebuilds, plays and reports how it looks and how it runs on the laptop. Then the alley Timeline (T-118b to T-118e).

## 2026-12-02 (afternoon): Punch down at the thief's face (patch 15)
**Done**
- Owner played patch 14: Raaid now sits on the thief correctly, but the punch goes straight ahead instead of down onto the face. Cause: `Punch_Cross` is a standing punch at chest height, and the upper-body mask leaves the spine out, so nothing bends him over.
- `LocomotionAnimator` now aims the seated punch (`AimSeatedPunch`, runs in LateUpdate after the Animator): the spine bends forward (`seatPunchBendDegrees`, 35) and the punching arm turns toward the thief's face (`seatPunchAimWeight`, `seatPunchFaceHeight`). Both are strongest at the moment of impact and fade out as the fist returns. The punching arm is picked automatically (`seatPunchArm`: Auto, Right or Left).
- `AlleyDirector.PunchFaceFromSeat` gives Raaid the thief's head bone before every seated punch (story punch 2, the player's punches).
- No change to the Animator controller, so there is nothing new to rebuild. Run **Build Alley Prototype** anyway if the scene is stale.

**Not done yet**
- Written without Unity, not compiled or played. Tuning numbers: `seatPunchBendDegrees`, `seatPunchAimWeight`, `seatPunchFaceHeight`, `sitLeanDegrees` on the director.

## 2026-12-02 (midday): Falls and the sit with the Quaternius clips (patch 13)
**Done**
- Owner played patch 12. The punch and the sprint are OK. The woman lying flat looks odd, and Raaid lies flat on the thief instead of sitting on him and punching.
- Owner previewed the clips: `Death01` goes from standing to lying down and then carries on, so only about half of it is wanted. `Sitting_Idle_Loop` is a sit on an invisible object.
- `AC_Mannequin` now has three extra states (no arrows, the scripts switch to them by name): `Fall` (Death01), `Sit` (Sitting_Idle_Loop), `StandUp` (Sitting_Exit). A second layer, `UpperBody`, uses a new mask (`Mask_UpperBody.mask`: arms, fingers, head) to play the punch while the legs stay seated.
- `LocomotionAnimator` got `PlayFall`, `PlayGetUp`, `PlaySit`, `PlayStandUp`, `EndPose`, `ResetPose` and `HipsPosition`. While a pose plays, the hips are no longer pulled over the root.
- `AlleyDirector`: both falls play Death01 and hold it at a fraction of the clip (`womanFallHoldFraction`, `thiefFallHoldFraction`). Raaid hops over and sits with his HIPS on the thief's chest (`sitHeight`). The script measures where the hips are and shifts the root to match, so the seat height needs no guessing. The seated punch uses the arms only. Raaid stands up with Sitting_Exit. The spared thief gets up by playing his fall backwards (`getUpSpeed`), because the library has no get-up clip. R still replays everything.
- Capsule fallback still tips over like before.
- Decision D-022. The Timeline build (D-020) comes after this, using the same clips and numbers.

**Learned**
- A mask that includes the hips would pull a sitting body up off the seat, because the punch clip stands the hips up. So the mask leaves out the hips and spine.
- Measuring the hips in the pose beats guessing the seat height, since the root is at the feet and the hips are far above it.

**Patch 14 (same day)**
- Owner played patch 13: Raaid sat in front of the thief, not on him. Cause: the thief's root stays where he stood, and I guessed where the lying body is from it. Patch 14 measures the thief's hips, chest and head bones instead, seats Raaid between his hips and chest (`sitOffsetAlongBody`, `sitAboveBody`), takes the head direction from the bones, and waits for the fall to finish before measuring. The stand-up uses the same seat point. The old `sitAlongBody` and `sitHeight` are for the capsule fallback only.

**Not done yet**
- Patch 13 has not been played or compiled in Unity. Likely tuning: the two hold fractions, `deathFallsBackward`, `sitHeight`, `sitAlongBody`, `sitLeanDegrees`, `getUpSpeed`.
- The arms-only punch may look weak from the seat. If so the spine can be added to the mask later, or fixed in the Timeline.

**Next**
- Owner plays and reports. Then the alley Timeline (T-118b to T-118e).

## 2026-12-02 (morning): Quaternius cast, and the plan for a Timeline
**Done**
- The first patch 12 never reached the repo (it only lived in a temporary copy). Re-applied it from the saved patch file. Same content, authored by the owner.
- The alley cast is now the Quaternius Superhero characters: male for Raaid and the thief (flat red tint on the thief only), female for the woman. The Mixamo mannequin is no longer used by the builder.
- `AC_Mannequin` is rebuilt from the Quaternius library: Idle_Loop at speed 0, Walk_Loop at 1.5, Sprint_Loop at 5 (the thief runs at 5.2), and Punch_Cross for the Punch state. `LocomotionAnimator.punchClipName` is `Punch_Cross`.
- New `QuaterniusSetup` editor script (menu: Apex Singularity > Setup Quaternius Files). It sets Humanoid, renames clips from `Armature|Idle_Loop` to `Idle_Loop` and makes every `_Loop` clip repeat. The builder runs it first, and it skips files that are already right.
- Decisions D-019 to D-021, the Quaternius rows in `ASSET_LOG.md`, a new Phase 1c in `TASKS.md`, and notes in `ALLEY_SCENE.md` and `MIXAMO_STEPS.md`.
- Updated a few comments that still said Mixamo.

**Learned**
- Unity names clips inside an FBX `Armature|Name` when the file comes from Blender. Setting the names in the importer makes code and the Animator readable.
- A patch that only exists in a chat copy is lost when the chat ends. Commit and push it the same hour.

**Not done yet**
- Patch 11 and patch 12 have not been run in Unity. The scripts could not be test-compiled here.
- The Timeline and Cinemachine work (T-118b to T-118e). The new library has no get-up or stumble clip (T-115).

**Next**
- Owner pulls, runs **Apex Singularity > Build Alley Prototype**, presses Play and reports (T-118a, T-114, T-114b). Then the alley Timeline.

## 2026-12-03 (late morning): Real punches, straight run, purse in hand
**Done**
- Owner re-downloaded Y Bot with the body (so the block body is no longer used) and played the alley. Reported: a ball does the punching, the thief runs in a zigzag and does not look back, the woman and the thief fall like dolls, Raaid does not sit on the thief properly, the purse flew in the air next to the thief.
- Removed the fist ball (builder and `AlleyDirector`). Punches now play the real `Anim_Punch` clip. `AC_Mannequin` got a `Punch` trigger and a Punch state. `LocomotionAnimator.PlayPunch()` starts it and returns the clip length. The director waits until `punchImpactFraction` (0.4) of the clip, then does the hit-stop, counter and camera shake. Raaid steps in to `punchStandDistance` (0.9 m) before the first punch.
- Thief run: chase and run speeds are 5.2, above the Run threshold (5), so the legs no longer blend Walk and Run. `LocomotionAnimator` now keeps the hips over the character's root (`keepHipsOverRoot`): the body was swaying sideways around the root while the purse, which was attached to the root, went straight. New `HeadTurn` script turns his head, neck and chest 70 degrees over the shoulder once he is past the woman, until the bump.
- The purse now goes into the thief's right hand bone at the snatch and follows the arm. On replay it gets its old size back.
- Raaid's CharacterController is switched off for the whole cutscene (he now takes a step).

**Learned**
- When the purse goes straight and the body zigzags, the animation is moving the body relative to its root. Check where an object is attached before blaming the path.
- A Humanoid clip that moves the body away from the root needs the hips pulled back in code, or the root motion unbaked in the importer.

**Not done yet (needs new Mixamo clips, T-115)**
- The woman sitting on the ground, the thief's fall and get-up, Raaid sitting or kneeling on the thief. The fall and the seated pose are still the stiff doll versions. List in `MIXAMO_STEPS.md`, round 2.

**Next**
- Owner plays patch 11 and reports. Owner downloads the round 2 clips. Then patch 12.

## 2026-12-03 (morning): Invisible mannequins
**Done**
- Owner ran the builder and pressed Play: the alley, the rain and the subtitles worked, but Raaid, the thief and the woman were not drawn.
- Cause found in the files: `Char_Mannequin.fbx` is a skeleton only. Its Humanoid skeleton list has no mesh node, and the saved scene has no size or material changes on the mannequins (the builder only records those when it finds a mesh). The characters existed and animated, but there was nothing to draw.
- New `MannequinBlockBody` (editor script): when the model has no mesh, it puts simple capsules, spheres and boxes on the bones (pelvis, torso, head with a nose, arms, hands, legs, feet). The blocks follow the animations. Sizes are fractions of the hips-to-head distance, so any file scale works. No colliders on the blocks.
- The builder calls it only when the model has no renderers, and logs a yellow warning in the Console. If the character is later downloaded WITH skin, the real mesh is used and the blocks are skipped by themselves.
- The builder now sets up the Animator and Avatar before measuring and scaling, because the blocks need the Avatar to find the bones.

**Learned**
- A character with an Animator and a Humanoid Avatar can look perfect in the Inspector and still draw nothing if the file has no mesh.
- Reading the saved scene file (what the builder recorded as changed) is a quick way to tell what it found.

**Next**
- Owner runs the builder again and checks the look (T-113). Optional: re-download Y Bot from Mixamo WITH skin to get the real mesh. Then the punch animation (T-114).

## 2026-12-03 (4 am): Mannequins in the alley
**Done**
- Owner made the repo private, downloaded the Mixamo mannequin and four animations, ran the setup tool and pushed. Checked the `.meta` files: all four clips are named after their files, Idle, Walk and Run loop, Humanoid is set (T-112).
- New `LocomotionAnimator` (namespace `ApexSingularity.Player`): watches how fast a character's root really moves on the ground and feeds that number (Speed) to the Animator. It works for the player's controls and for the director's scripted walking alike.
- The builder now makes `AC_Mannequin` (one blend tree: Idle at 0, Walk at 1.5, Run at 5 m/s), puts the mannequin on Raaid, the thief and the woman (scaled to 1.85, 1.8 and 1.7 m, feet on the ground, one colour each) and keeps the old capsules as a fallback if the files are missing.
- The mannequin has no collider, so the thief and the woman get a capsule collider on their root that falls over with them.
- Knocked-down characters freeze in their pose (stiff, on purpose) until real fall animations exist (T-115). New director fields: `lyingHeight`, `faceLocalPoint`. Sit values changed to fit the mannequin: `sitHeight` 0.65, `sitAlongBody` 1.0.

**Learned**
- Measuring the model and scaling it to a wanted height is safer than trusting the file's own scale.
- Reading the animation from the movement (not from the script that causes it) keeps the director and the player controls separate.

**Next**
- Owner checks how it looks (T-113). Then the punch animation (T-114).

## 2026-12-03 (early morning): Plan the stand-in character
**Done**
- Owner confirmed patch 7 works and asked what to build next. Agreed order: stand-in mannequin with real animations first, then sound, then the real Raaid on the same Humanoid skeleton (D-017).
- Checked Mixamo's terms: free to use in a game, but the raw files must not be handed out. So the repo has to be private first (D-018).
- Wrote `docs/MIXAMO_STEPS.md` and the one-click tool `MixamoSetup` (menu: Apex Singularity > Setup Mixamo Files). It sets the Humanoid rig, names each clip after its file, makes Idle, Walk and Run loop, and bakes root motion so animations do not drift the body.
- Added Phase 1b tasks (T-112 to T-117).

**Learned**
- Mixamo names every clip "mixamo.com". Renaming the clip after its file keeps things findable.
- "Without Skin" is for animations only. Download the character once, with skin, in T-pose.

**Next**
- Owner downloads and imports the Mixamo files (T-112). Then the capsules become mannequins (T-113).

## 2026-12-02 (3 am): Prompt fix and typed-out messenger text
**Done**
- Owner played patch 6. The kill ending runs to the end (Console shows Ending reached: KILL). Owner reported that the "Left click to punch" text sometimes sits in the far left corner instead of the middle.
- Fix in `SubtitleBox`: the prompt no longer relies on centred text alignment. It measures the text and puts the box in the exact middle of the screen, with word wrap off.
- `NotificationBar` now types its words out (38 letters a second, change `charsPerSecond` in the Inspector, 0 turns it off). T-108 done as a placeholder. T-110 done for the alley (all lines are `StoryLine` files).

**Learned**
- I could not reproduce the corner problem without Unity, so the fix removes the thing it most likely depended on. If it still happens, send a screenshot and say what you did just before.

**Next**
- Play the spare ending. Then the playtest (T-111).

## 2026-12-02 (night, even later): Alley beat 8, kill or spare
**Done**
- Owner played patch 5 (warning bar): works.
- Asked the owner how to spare. Chosen: an on-screen choice of two boxes. New `ChoicePrompt` draws "Left click: Punch" and "E: Let go". It comes back after every punch until the thief dies at 5 or the player lets go.
- Kill: the killing blow shakes the camera harder, a quiet beat, then the messenger's line on the notification bar (same bar, new words, no second slide-in) and Raaid's reply.
- Spare: Raaid stands up, the thief gets up and runs out of the alley and is switched off, then the messenger and Raaid speak.
- After both endings Raaid stands beside the body and the player gets WASD back.
- Six new story line files for the choice and the endings. R replays everything, including bringing back a spared thief.

**Learned**
- A character that runs away by script can simply be switched off at the end (`SetActive(false)`), and the replay switches him back on.

**Next**
- Play both endings, then the playtest (T-111).

## 2026-12-02 (night, later): Alley beat 7, the messenger's warning bar
**Done**
- New `NotificationBar` (namespace `ApexSingularity.UI`): a Solo Leveling style panel with a glowing blue frame that slides in from the top of the screen and stays. Placeholder drawing with OnGUI, like the subtitles.
- After the player's punch, the director waits a moment and shows the bar with the text from the new story line file `Line_Warning_Two_More` ("Warning: two more punches and he will die."). The line's speaker field is the small header (NOTIFICATION).
- The builder adds the bar and creates the line file. Replay (R) hides the bar again.

**Learned**
- A story line with seconds = 0 can mean "stay until told to go". Both the prompt and the bar use that.

**Next**
- Kill or spare (T-107). How the player chooses to spare is a design decision to make with the owner first.

## 2026-12-02 (very late night): Alley beat 6, the player's punch
**Done**
- Owner played patch 3: Raaid sits on the thief, story punch 2 lands. Good.
- After story punch 2 a pulsing prompt "Left click to punch" appears (text lives in `Line_Prompt_Punch`). The scene waits for the player. Left click or the gamepad west button throws the punch, which looks like the story ones, and the counter goes to 3.
- New `PunchCounter` (namespace `ApexSingularity.Combat`). Story punches count too. It shows only "PUNCHES 3", never the limit of 5, because the messenger is the one who reveals that.
- A click while the mouse is free (after Esc) only grabs the mouse back and does not count as a punch.
- Both sitting punches share one helper, `PunchFaceFromSeat`.

**Learned**
- Waiting for the player is just a loop that yields every frame until a button is pressed.

**Next**
- The messenger's warning bar: "two more punches and he will die" (T-106).

## 2026-12-02 (late night): Alley beat 5, sit on him and story punch 2
**Done**
- Owner played patch 2 in Unity: thief down, purse on the ground. Good.
- Raaid now hops over the thief, sits on his chest (a capsule leaning 60 degrees over him, facing his head), the woman calls out again ("Somebody, please! Help!", a second story line file), and story punch 2 lands on the thief's face with hit-stop and a stronger camera shake.
- The scene now ends there: Raaid stays sitting and the player cannot move him. A small note on screen says so.
- Moved the hit-stop into one helper used by both punches.

**Learned**
- A leaning capsule over a lying capsule reads as "sitting on him" without any animation.

**Next**
- The player's own punch: a prompt on screen, the scene waits until the player clicks, then the counter shows 3 landed.

## 2026-12-03 (early): Hold the sitting pose and put the bodies on the ground (patch 18)
**Reported by the owner (played patch 17)**
- The thief and Raaid float above the ground.
- The bent-knee, leaning pose showed only at the moment of the punch. The owner wants it held for the whole time Raaid sits.

**Done**
- `SeatPunchPose` now holds the full pose for as long as Raaid is seated (`holdWhileSeated`, on by default). It blends in over 0.35 s (`blendSeconds`) as he sits down and out as he gets up. `LocomotionAnimator` has a new `IsSeated` property for this.
- `AlleyDirector.FallDown` now ends with `SettleOnGround`. The fall clip is held part of the way (thief 0.5, woman 0.4), so the body could still hang in the air. `LocomotionAnimator.TryGetLowestPoint` bakes the posed skin and finds its lowest vertex, and the body is moved until that touches the ground (`groundLevel` 0, `settleSeconds` 0.25). A gap over 1.5 m is ignored as a bad measurement. Raaid sits by measuring the thief's bones afterwards, so he lands on the ground too.
- Compile-checked in pieces against a stand-in UnityEngine. Not run in Unity.

**Not done**
- The cause of the floating was not measured in Unity. If it still floats, the Console and the owner's numbers are needed.

## 2026-12-02 (night): Alley beats 3 and 4, the bump and story punch 1
**Done**
- Owner ran beat 1 in Unity and pushed it. It worked (screenshot: thief in front of Raaid, woman on the ground).
- The thief now crashes into Raaid, recoils, and there is one quiet second. Then Raaid punches: a fist ball shoots out, the game freezes for 0.07 s (hit-stop), the camera shakes, the thief is thrown backward onto the ground, and the purse flies out of his hand and lands beside him.
- Added `Shake` to `ThirdPersonCamera`. The director is now split into small beats (`PlaySnatch`, `PlayBump`, `PlayFirstPunch`).
- Builder adds a fist placeholder to Raaid.

**Learned**
- Hit-stop must always put `Time.timeScale` back to 1, also on replay, or the game stays frozen.

**Next**
- Raaid sits on the thief and throws story punch 2. Then the player's own punch (tutorial prompt).

## 2026-12-02 (night): Make the pose show up in the game (patch 17)
**Found (git pull of `f8744bb punching fix`)**
- Patch 15 is in the repo and saved in the scene (`seatPunchBendDegrees: 35` on all three characters). It only bends the spine and aims the arm. It never touches the thighs or knees.
- Patch 16 (`SeatPunchPose`) is committed as a script, but no scene object and no Timeline uses it (its GUID is not referenced anywhere). Even if it were added, it only did something when the Timeline keyed its Weight, and the Timeline is not played with the game (Play On Awake is off). So the knees and lean could not show in Play.

**Done**
- `SeatPunchPose` now follows the real seated punch by itself (`followSeatPunch`, on by default): its weight is 0 before the punch, 1 at the moment of impact (`impactFraction` 0.4, same as the director), and back to 0 as the fist returns. The Timeline Weight still works; the bigger of the two wins.
- It writes a line in the Console when the game starts (how many Animator layers it sees) and each time the full pose is reached (`logWhatItDoes`). That tells us at once whether it runs.
- `AlleyPrototypeBuilder` adds `SeatPunchPose` to Raaid's body and sets his `seatPunchBendDegrees` to 0, because the pose now does the bending over. The arm still aims at the thief's face (`seatPunchAimWeight` 1).
- Compile-checked against a stand-in UnityEngine. Not run in Unity.

**Next**
- Owner adds the component by hand to the current scene (or rebuilds the scene), presses Play, and reports what the Console says and how the punch looks.

## 2026-12-02 (evening): Alley beat 1, the snatch
**Done**
- Read the owner's alley description and wrote it up as a beat sheet with polish ideas: `docs/ALLEY_SCENE.md`.
- Playtest of step 1 reported OK by the owner (WASD and mouse work, rain and lamp look right).
- Added `AlleyDirector` (runs the scene as small beats, one coroutine each). Beat 1: the woman walks, the thief lurks in a doorway, grabs her purse, she falls sideways and shouts "Help!", and the thief runs at Raaid and stops in front of him.
- Added `StoryLine` (a data file for one line of text, so no story text is hard-coded) and `SubtitleBox` (a placeholder subtitle strip).
- Builder now also makes the woman, the purse and the director. Raaid moved to the middle of the alley.
- Press R in Play mode to replay the scene.
- Checked all scripts against a stand-in Unity API with a C# compiler. Not run in real Unity yet.

**Learned**
- Moving a character with a CharacterController by script needs the controller switched off for a moment (the director does this when replaying).

**Next**
- Beats 3 and 4 of `ALLEY_SCENE.md`: the bump, the first story punch, the thief falls and drops the purse.

## 2026-12-02 (later): Alley step 1, blockout and camera
**Done**
- Decided the alley uses a third-person over-the-shoulder camera (D-014) and that capsules come before the real Raaid model (D-015).
- Renamed the Meshy face base to `raaid_22_face_base.blend` and logged it in `ASSET_LOG.md`.
- Wrote `PlayerMotor`, `ThirdPersonCamera` and an editor script that builds the whole alley scene in one click (T-101 to T-103). Checked for typos with a stand-in compiler. Not run in Unity yet.

**Learned**
- The project has the old Input system switched off, so scripts must use `UnityEngine.InputSystem`.

**Next**
- Open Unity, run the builder, press Play, then report errors or how it feels.

## 2026-12-02: Repo cleanup and rename
**Done**
- Cloned and audited the repo. LFS works: all 54 LFS-pattern files are pointers.
- Found 21 tutorial `.webm` videos (about 190 MB) committed as normal Git blobs, because the Unity `.gitattributes` has no `.webm` rule. Nothing referenced them (checked by GUID), so removed `Assets/Tutorials` and the Tutorial Framework package.
- Added the missing rules (webm, kra, glb, flac in LFS; editor and OS files ignored). Kept the official Unity files otherwise.
- Named the game **Apex Singularity**. Raaid stays the character. Updated docs, namespaces and the Unity product name.
- Created the `_Project` folder tree.
- Noted that the repo is public although the plan says private.

**Learned**
- A new file type needs an LFS rule before the first commit, or it stays in history.
- Unity's starter template adds sample content and tutorials to a new project.

**Next**
- Make the repo private, open Unity once, commit regenerated files, then start T-101.

## 2026-12-01: Planning and setup
**Done**
- Drafted Edition 1 and Chapter 2 in the game plan.
- Chose the engine (Unity, URP), the art style (stylised) and the tools (Blender, Git with LFS). The laptop cannot run Unreal comfortably.
- Made the concept art for Raaid-1 at 22 and 28, front and back.
- Tried Tripo AI. The realistic H3.5 model looked good but is far too heavy and not our style. The free H2.5 mesh looks dull. Decision: do not chase realism, build the stylised model from the concept art.
- Installed Unity (to D:) and Blender.
- Built this repo scaffold.

**Learned**
- Unity Hub started a default install into C: before we changed the install location. Set the locations first.

**Next**
- Create the Unity project and push the repo, then start "The Alley".
