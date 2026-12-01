# Project notes for Claude

This repo is a hobby Unity game (title: Apex Singularity; the protagonist is called Raaid). The owner works on a Windows laptop (Ryzen 7 7730U, integrated graphics, 16 GB RAM), so keep everything lightweight and stylised.Don't add yourself as patch author or citributor, always as the owner as author Unavaleable4u <sayadssb@gmail.com>

## Read first, in this order
1. `docs/STATUS.md` (current state)
2. `docs/TASKS.md` (what is next)
3. `docs/DECISIONS.md` (what is already decided, do not reopen without asking)
4. `docs/GamePlan.md` (story and design; sections are tagged [CANON], [PROPOSED], [OPEN])

## Rules
- **[CANON]** items in the game plan are the owner's decisions. Never change them without asking. **[PROPOSED]** is a suggestion. **[OPEN]** needs the owner's decision.
- Engine is **Unity (URP, C#)**. Art is **stylised**. Do not suggest Unreal.
- Put our code under `Assets/_Project/Scripts/` and follow `docs/CONVENTIONS.md`.
- Use ScriptableObjects for data (messenger lines, missions, items).
- Do not edit anything under `Library/`, `Temp/`, `Logs/` or `UserSettings/`.
- After each work session, update `docs/DEVLOG.md`, `docs/STATUS.md` and `docs/TASKS.md`.
- Write plain ASCII text in docs (no em dashes). Keep explanations short and kind to a beginner.
