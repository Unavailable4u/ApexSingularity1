# Project Status

**Last updated:** 2026-12-03 (late morning)

## Summary
Pre-production. The game is called **Apex Singularity**. The story is drafted, the art direction is chosen, the Unity project exists and is on GitHub with LFS. There is **no game code of our own yet** (the only scripts are from Unity's template).

## Done
- Story: Edition 1 and Chapter 2 drafted in `GamePlan.md`.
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
- Mixamo mannequin (real Y Bot, with body) and Idle, Walk, Run, Punch are imported and set to Humanoid (T-112, done). Owner played the alley with the mannequins (T-113): they show.
- Patch 11 (written, not yet played): real punch animation instead of the fist ball, the thief runs straight and looks back, the purse is in his hand (T-114, T-114b).
- Known and waiting for new clips (T-115): the woman and the thief fall like dolls, Raaid sits on the thief as a stiff, leaning body.
- Alley beat 8, kill or spare with both endings (T-107, and the ending lines of T-109): the kill ending reached the end in Unity (Console: Ending reached: KILL). The spare ending is still to be played. Beat sheet: `docs/ALLEY_SCENE.md`.

## Next
1. Make the GitHub repo private (still public, and it now holds the Mixamo files, see D-018).
2. Apply the patch 11 file, run **Apex Singularity > Build Alley Prototype**, press Play, say how the punch timing, the thief's run, the look-back and the purse look (T-114, T-114b).
3. Download the round 2 Mixamo clips (list in `MIXAMO_STEPS.md`) so patch 12 can fix the woman's fall, the thief's fall and getting up, and Raaid on top of the thief (T-115).
4. Then sound (T-116).
5. After that: the proper Raaid model on the same Humanoid skeleton (D-015, D-017).
6. Side track, later: rebuild the Raaid face and body properly (D-015).

## Problems and blockers
- **The GitHub repo is public**, but the plan says private. Anyone can read the story, concept art and asset log, and Mixamo files must not be handed out (D-018). **Make it private BEFORE adding the Mixamo files.** GitHub: Settings, General, Danger Zone, Change visibility.
- About 148 MB of tutorial videos are still in Git history (commit 1) even though the files are removed. Harmless for now. Optional fix: rewrite history while the repo is tiny (needs a force push, ask first).
- Unity template content still sits in `Assets/` (see `CONVENTIONS.md`).
- The scripts could not be test-compiled in Unity by the assistant. Any red error in the Unity Console after the first open should be sent back for a fix.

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
