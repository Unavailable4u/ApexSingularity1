# How we work with Claude

Claude cannot see your computer, and the chat cannot open your project. These habits let Claude help quickly.

## Starting a session
Upload or paste:
1. `docs/STATUS.md` and `docs/TASKS.md`
2. What you want to do today, in one or two sentences
3. Any files you changed since last time (see below)

## Sharing your project
- **Public repo link:** you can paste the link. Claude's environment can reach github.com, so it may be able to read a public repo. This is not guaranteed.
- **Private repo (recommended):** Claude cannot open it. Upload a **zip of just what matters**: `docs/`, `Assets/_Project/Scripts/` and the specific files in question. Do **not** zip `Library/`, `Temp/`, `Logs/` or `UserSettings/`. They are huge and useless.
- **Never paste passwords, tokens or keys.** Not into chat, not into files.

## Reporting a problem
Send: the exact **Console error text** (copy it), a **screenshot**, the **name of the script**, and **what you expected to happen**.

## What Claude produces
- Scripts as files to drop into `Assets/_Project/Scripts/...`, with the path in the file name.
- Editor steps that need clicking are listed separately, clearly marked as steps for you.
- At the end of a session, updated `STATUS.md`, `TASKS.md`, `DEVLOG.md` and `DECISIONS.md`. Copy them into `docs/` and commit.

## Who does what
| Claude | You |
|---|---|
| Writes and fixes C# code, Blender scripts and docs | Wires things in the Unity editor, runs the game |
| Explains each step in plain language | Tells Claude how it feels to play |
| Keeps the plan and docs current | Makes the creative decisions. Claude proposes, you decide |
