# Tasks

Mark a task `[x]` when done. Put new ideas in the Backlog. Keep this file short and current.

## Phase 0: Setup
- [x] Install Unity Hub and the Unity Editor
- [x] Install Blender
- [x] Write the game plan and choose the art style and engine
- [x] Create this repo scaffold
- [ ] Install Git for Windows (or GitHub Desktop) and make a GitHub account
- [ ] Create the Unity project (3D URP) named `RaaidProto` in `D:\Unity\Projects\`
- [ ] Copy this scaffold into the project folder and run `tools/create_unity_folders.ps1`
- [ ] Check Unity settings: Visible Meta Files and Force Text (see `SETUP.md`)
- [ ] `git init`, `git lfs install`, first commit, push to a private GitHub repo
- [ ] Quick performance test: a scene with about 30 boxes and some lights runs smoothly on the laptop

## Phase 1: "The Alley" prototype
Goal: prove the core feel of the first scene (see `GamePlan.md`, section 5). Placeholder art only.

- [ ] **T-101 Blockout:** a rainy, dead-end alley made from boxes, wet ground, a lamp, a few lights, simple rain effect
- [ ] **T-102 Placeholders:** a capsule for Raaid and a different-coloured capsule for the thief, lying on the ground
- [ ] **T-103 Camera and control:** a simple third-person camera and movement. (Camera choice is an open question, 26.)
- [ ] **T-104 Story punches:** a Timeline cutscene with two scripted punches, then control passes to the player
- [ ] **T-105 Player punch:** one punch lands, the punch counter shows 3 landed
- [ ] **T-106 Warning bar:** a notification bar (Solo Leveling style) warns that two more punches will kill him
- [ ] **T-107 Kill or spare:** at 5 total punches the thief dies. The player can instead spare him. (How the player chooses to spare is a design decision to make with the owner.)
- [ ] **T-108 Messenger window:** a simple window showing her lines, typed out
- [ ] **T-109 Outcomes:** kill: she says *"Now you have to wash your hands again."* and he says *"Annoying."* Spare: she says *"What got into you today that you spared him?"* and he says *"Nothing."*
- [ ] **T-110 Data:** messenger lines stored as ScriptableObjects, not hard-coded
- [ ] **T-111 Playtest:** play it five times. Write what feels good and bad in `DEVLOG.md`

Acceptance: the whole scene plays start to finish with both endings, no errors in the Console.

## Backlog
- Guided Day scenes 2 to 11 (the purse, the long way, the buyer, the checkpoint, the wetlands, the tail, the wash, the workshop, the control room, dinner and sleep)
- The cold-open wake-up and pool jump (first person), then the rewind
- Raaid game model (22): concept art to Blender to Unity (see `GamePlan.md`, section 13, Character pipeline)
- Raaid cutscene face and the 28-year-old version
- Messenger voice (text first, voice later)
- Chapter 2 prototype slice: the Grey Coat scene, one Meher scene with the choice, a cut-down Night the Pins Fell
- Set up Mixamo animations for the placeholder character
