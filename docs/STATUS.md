# Project Status

**Last updated:** 2026-12-02

## Summary
Pre-production. The game is called **Apex Singularity**. The story is drafted, the art direction is chosen, the Unity project exists and is on GitHub with LFS. There is **no game code of our own yet** (the only scripts are from Unity's template).

## Done
- Story: Edition 1 and Chapter 2 drafted in `GamePlan.md`.
- Decisions: stylised art, Unity (URP), Blender, laptop plus a friend's RTX 5060 PC (see `DECISIONS.md`).
- Concept art for Raaid-1 at 22 and 28 (front and back) in `art/concept/raaid/`.
- Tools installed: Unity Hub and Unity Editor (6.6), Blender.
- Tripo AI test meshes made (not final, not in the repo).
- This repo scaffold.
- Unity project created, pushed to GitHub with Git LFS (all LFS-pattern files verified as pointers).
- 2026-12-02 cleanup: Unity tutorial content removed, ignore and LFS rules completed, `_Project` folders created, game renamed.

## In progress
- Applying the 2026-12-02 cleanup and opening the project in Unity for the first time after it.

## Next
1. Make the GitHub repo private.
2. Open in Unity, check the Console, commit the regenerated files.
3. Build "The Alley" prototype (`TASKS.md`, Phase 1).

## Problems and blockers
- **The GitHub repo is public**, but the plan says private. Anyone can read the story, concept art and asset log. Fix in GitHub: Settings, General, Danger Zone, Change visibility.
- About 148 MB of tutorial videos are still in Git history (commit 1) even though the files are removed. Harmless for now. Optional fix: rewrite history while the repo is tiny (needs a force push, ask first).
- Unity template content still sits in `Assets/` (see `CONVENTIONS.md`).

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
- Camera in the opening: first-person only, then third-person? (Question 26)
- Language: English, Bengali or both? (Question 27)
