# Tasks

Mark a task `[x]` when done. Put new ideas in the Backlog. Keep this file short and current.

## Phase 0: Setup
- [x] Install Unity Hub and the Unity Editor
- [x] Install Blender
- [x] Write the game plan and choose the art style and engine
- [x] Create this repo scaffold
- [x] Install Git for Windows (or GitHub Desktop) and make a GitHub account
- [x] Create the Unity project (3D URP). Done; Unity added its starter template content
- [x] Copy this scaffold into the project folder and create the `_Project` folders (folders created by the 2026-12-02 patch)
- [x] Check Unity settings: Visible Meta Files and Force Text (Force Text verified; `.meta` files are present)
- [x] `git init`, `git lfs install`, first commit, push to GitHub (LFS verified working)
- [x] GitHub repo visibility: the owner decided it stays public (D-021)
- [ ] Open the project in Unity once after applying the 2026-12-02 patch. Fix any Console errors, then commit the changed `Packages/packages-lock.json` and the new folder `.meta` files
- [ ] Quick performance test: a scene with about 30 boxes and some lights runs smoothly on the laptop

## Phase 1: "The Alley" prototype
Goal: prove the core feel of the first scene (see `GamePlan.md`, section 5). Placeholder art only.

T-101 to T-103 are built in one click by `Assets/_Project/Scripts/Editor/AlleyPrototypeBuilder.cs` (menu: **Apex Singularity > Build Alley Prototype**). They were playtested by the owner on 2026-12-02 and work.

- [x] **T-101 Blockout:** a rainy, dead-end alley made from boxes, wet ground, a lamp, a few lights, simple rain effect
- [x] **T-102 Placeholders:** capsules for Raaid, the thief and the woman
- [x] **T-103 Camera and control:** a simple third-person camera and movement. Camera is over-the-shoulder (D-014). Scripts: `PlayerMotor`, `ThirdPersonCamera`. No longer used in the alley since patch 21 (D-025), kept for later scenes
- [x] **T-104a The snatch:** woman walks, thief grabs the purse and runs, she falls and shouts "Help!". Played in Unity and works (`AlleyDirector`)
- [x] **T-104b The bump and story punches:** the thief bumps Raaid, two scripted punches, he drops the purse, Raaid sits on him. Then control passes to the player (see `docs/ALLEY_SCENE.md`). Done and played: bump, story punch 1, purse drop, Raaid sits on him, story punch 2. Control is handed to the player in T-105
- [x] **T-105 Player punch:** one punch lands, the punch counter shows 3 landed. Played in Unity and works (`PunchCounter`, `AlleyDirector`)
- [x] **T-106 Warning bar:** a notification bar (Solo Leveling style) warns that two more punches will kill him. Played in Unity and works (`NotificationBar`, `Line_Warning_Two_More`)
- [ ] **T-107 Kill or spare:** at 5 total punches the thief dies. The player can instead spare him. Decided with the owner: on-screen choice, "Left click: Punch" or "E: Let go". Written, not yet run in Unity (`ChoicePrompt`, `AlleyDirector`)
- [x] **T-108 Messenger window:** a simple window showing her lines, typed out. Done as a placeholder: the notification bar types out her lines (`NotificationBar`). A nicer skinned window comes later
- [ ] **T-109 Outcomes:** (the lines and the two endings are in patch 6, not yet run; the messenger still uses the plain notification bar until T-108) kill: she says *"Now you have to wash your hands again."* and he says *"Annoying."* Spare: she says *"What got into you today that you spared him?"* and he says *"Nothing."*
- [x] **T-110 Data:** messenger lines stored as ScriptableObjects, not hard-coded. All alley lines are `StoryLine` files in `Assets/_Project/Data/Alley/`
- [ ] **T-111 Playtest:** play it five times. Write what feels good and bad in `DEVLOG.md`

Acceptance: the whole scene plays start to finish with both endings, no errors in the Console.

## Phase 1b: Stand-in humanoid and feel (D-017)
Goal: replace the capsules with a mannequin and real animations, then judge how the alley feels.

- [x] **T-112 Mixamo files:** make the repo private, download the mannequin and Idle, Walk, Run, Punch, import them, run **Apex Singularity > Setup Mixamo Files** (steps: `docs/MIXAMO_STEPS.md`)
- [x] **T-113 Mannequin in the alley:** the characters show and animate. Patch 12 now swaps the Mixamo mannequin for the Quaternius Superhero characters (D-019)
- [x] **T-113b Real mannequin mesh:** done, then replaced by the Quaternius characters (D-019). Nothing left to do
- [ ] **T-114 Punch animation:** play the punch clip for all punches. Written (patch 11), the fist ball is gone. Patch 12 changes the clip to `Punch_Cross`. Owner to play and report how the timing feels (`Punch impact fraction` in `AlleyDirector`)
- [ ] **T-114b Thief run:** straight run with no walk/run mix, hips kept over the root (no sway), head turned back over the shoulder, purse in his right hand. Written (patch 11), owner to play
- [ ] **T-115 Fall, sit and get up:** written in patch 13 (D-022), not yet played. The woman and the thief collapse with `Death01` held at a fraction of the clip (`womanFallHoldFraction` 0.4, `thiefFallHoldFraction` 0.5, `deathFallsBackward`). Raaid sits on the thief with `Sitting_Idle_Loop`, hips placed by measuring the thief's bones (`sitOffsetAlongBody`, `sitAboveBody`; patch 14), arms-only `Punch_Cross` from the seat. Raaid stands with `Sitting_Exit`. The spared thief gets up by playing his fall backwards (`getUpSpeed`). Patch 15 bends Raaid over and aims the seated punch down at the face (`seatPunchBendDegrees`, `seatPunchAimWeight`). Owner to play and report: does the punch land on the face, is the right arm used, does the woman look odd, which way does Death01 fall
- [ ] **T-115b Thief reactions and slow motion:** written in patch 23, not yet played. The thief squirms, shakes his head and pleads (`ThiefReactions`, `thiefPleaLines`), each seated punch is in slow motion (`seatPunchTimeScale`) and snaps his head, he is still after punch 5, and the sit hop has no walk legs. Owner to play and report. Voice for his lines comes with T-116
- [ ] **T-115c Alley fixes (patch 26):** rain lands and splashes, thief hides crouched then rises, thief puts hands up and looks at Raaid, pink purse held in the hand, matte varied trash bags, real cones and posts, no overlaps. Written, not yet played. Owner to play and report (tuning in the 2026-12-05 DEVLOG entry)
- [ ] **T-115d Patch 27 (rain, look, dead limbs):** crisp streaks and landings with ring, crown, jet, spray and mist; thief faces Raaid or the camera; limp arms and legs rest on the road after the kill; head faces the sky. Written, not yet played. Owner to play and report; tuning numbers are in `VISUAL_POLISH.md` (Patch 27 tuning)
- [ ] **T-115e Patch 28 (look into the lens, rain on everything):** the thief's face axis comes from the neutral T-pose and he aims from his eyes; splashes land on the whole road and on the people (`RainSplasher`), wet skin, repainted droplet pictures. Written, not yet played. Owner to play and report; tuning numbers are in `VISUAL_POLISH.md` (Patch 28 tuning)
- [ ] **T-116 Sound:** rain, footsteps, the hit, a blood splash for the kill ending
- [ ] **T-117 Playtest the feel:** play five times, write what feels good and bad in `DEVLOG.md` (this is T-111)

## Phase 1c: The alley as a Timeline (D-020)
Goal: beats 1 to 5 run from Timeline and Cinemachine. The player's punch, the warning, kill or spare and the endings stay in C#.

- [x] **T-118a Try patch 12:** played by the owner on 2026-12-02: punch and sprint are OK. Original wording: run **Apex Singularity > Build Alley Prototype**, press Play. Check the three characters show with the right bodies, idle, walk and sprint look right, and Punch_Cross plays. Check Raaid and the thief stand on the ground at the right height
- [ ] **T-118b Timeline asset:** a `PlayableDirector` and a Timeline asset for beats 1 to 5, with an Animation track per character (woman, thief, Raaid)
- [ ] **T-118c Cinemachine shots:** a `CinemachineBrain` on the Main Camera, one virtual camera per shot, a Cinemachine track in the Timeline
- [ ] **T-118d Signals:** Timeline signals for the purse (into the thief's hand, then the drop), hit-stop, camera shake and the punch counter, received by small C# scripts
- [ ] **T-118e Hand-over:** at the end of beat 5 the Timeline stops and `AlleyDirector` takes over for beat 6 onward (player punch, warning, kill or spare, endings). Replay with R still works
- [ ] **T-118f Docs:** update `ALLEY_SCENE.md` with how it is built once it works

## Phase 1e: Cutscene camera (D-025)
- [ ] **T-123 Cutscene camera (patch 21):** no WASD, no mouse look. Raaid walks in by himself. Third person over his right shoulder, first person from the bump until he stands up, third person again after. Written, not yet played. Tuning on `CutsceneCamera` (`thirdDistance`, `thirdShoulder`, `thirdHeight`, `eyeUp`, `eyeForward`) and `AlleyDirector` (`raaidWalkSpeed`, `toFirstPersonSeconds`, `toThirdPersonSeconds`, `endHoldSeconds`). Owner to play and report
- [ ] **T-124 Alley fixes (patch 22):** no floor tiles, no punch count on screen, left arm still during punches, thief gets up before running, Raaid stays in the escape shot. Written, not yet played. Owner to play and report
- [ ] **T-123b Camera polish:** thief's head turn or a hit-kick on impact in first person, a stain-checking shoulder look after the bump (needs the real model), and moving the shots to Cinemachine and Timeline (T-118b to T-118d)

## Phase 1d: Visual polish (docs/VISUAL_POLISH.md)
- [ ] **T-119 Film look (patch 19):** post-processing and SMAA. Owner to play and tune the Volume Profile
- [ ] **T-120 Shadows (patch 20):** lamp shadows and contact ovals. Run **Add Shadows To Open Scene** or rebuild. Check the characters look planted and the laptop still runs smoothly
- [ ] **T-121 Textures and wet look (patch 20):** run **Download Alley Textures (CC0)**, then rebuild. Check the bricks, asphalt and concrete scale and brightness, the reflections in the ground, the rain splashes. Commit the new textures (LFS) and `.meta` files
- [ ] **T-125 Alley look pass (patch 25):** the set, lamps, signs, rain, sky and fog built from the reference photos (D-030 to D-032). Run **Build Alley Prototype**, play, report frame rate and anything wrong. See `VISUAL_POLISH.md`, step 3b
- [ ] **T-122 Camera and timing:** this is T-118b to T-118e above (cuts, close-up, slow motion at impact)

## Backlog
- Guided Day scenes 2 to 11 (the purse, the long way, the buyer, the checkpoint, the wetlands, the tail, the wash, the workshop, the control room, dinner and sleep)
- The cold-open wake-up and pool jump (first person), then the rewind
- Raaid game model (22): concept art to Blender to Unity (see `GamePlan.md`, section 13, Character pipeline)
- Raaid cutscene face and the 28-year-old version
- Messenger voice (text first, voice later)
- Chapter 1 prototype slice: the Grey Coat scene, one Meher scene with the choice, a cut-down Night the Pins Fell
