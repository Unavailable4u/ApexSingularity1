# Setup Guide (Windows)

Follow the steps in order. If anything fails, copy the exact error text and show it to Claude.

## 1. Accounts and tools
1. Make a free **GitHub** account (github.com).
2. Install **Git for Windows** (git-scm.com). It includes Git LFS. Accept the defaults.
   - Easier option: install **GitHub Desktop** (desktop.github.com). It has buttons instead of commands. Steps for both are below.
3. Unity Hub, the Unity Editor and Blender should already be installed.

## 2. Create the Unity project FIRST
1. Open Unity Hub, go to **Projects**, then **New project**.
2. Pick the **3D (URP)** template (it may be called "Universal 3D").
3. Name: `ApexSingularity`. Location: `D:\Unity\Projects`.
4. Let it open once, then close it. The folder `D:\Unity\Projects\ApexSingularity` now has `Assets`, `Packages` and `ProjectSettings`.

(Unity's Hub will not create a project in a folder that already has files, which is why the project comes first.)

## 3. Copy this scaffold into the project folder
1. Unzip the scaffold zip anywhere.
2. Copy **everything inside** it (README.md, docs, art, tools, .gitignore, .gitattributes, and so on) into `D:\Unity\Projects\ApexSingularity`. The files must sit next to the `Assets` folder.
3. Hidden files (`.gitignore`, `.gitattributes`, `.editorconfig`) must come across too. In File Explorer, View, Show, Hidden items, to see them.

## 4. Create our folders inside Assets
1. Open the project folder in File Explorer. Right-click an empty space and choose **Open in Terminal**.
2. Run:
   ```
   powershell -ExecutionPolicy Bypass -File tools\create_unity_folders.ps1
   ```
3. Open the project in Unity. The new folders appear under `Assets/_Project`.

## 5. Check two Unity settings
Open **Edit, Project Settings, Editor** and check:
- **Version Control, Mode:** Visible Meta Files
- **Asset Serialization, Mode:** Force Text

Both are normally the defaults. They make Git work well.

## 6. Put it on GitHub

### Option A: GitHub Desktop (easiest)
1. **File, Add local repository**, choose `D:\Unity\Projects\ApexSingularity`. If it says it is not a repository, click **create a repository**.
2. In the Changes list, check that **Library**, **Temp** and **Logs** do **not** appear. If they do, stop and ask Claude.
3. Write a summary like `Initial project scaffold` and click **Commit to main**.
4. Click **Publish repository**. Tick **Keep this code private**.

### Option B: Command line
Open a terminal in the project folder and run these one at a time:
```
git init -b main
git lfs install
git add .
git status
git commit -m "Initial project scaffold"
```
Check that `git status` does not list `Library/`, `Temp/` or `Logs/`.

On github.com create a **new private repository** (do not add a README or .gitignore). Then:
```
git remote add origin https://github.com/YOUR-USERNAME/YOUR-REPO.git
git push -u origin main
```
A browser window opens to sign in. **Never paste a password or token into a chat.**

## 7. Daily routine
- Commit small and often. Message style: `Add punch counter`, `Fix thief spawn`.
- At the end of a session: update `docs/STATUS.md`, `docs/TASKS.md` and `docs/DEVLOG.md`, then commit and push.

## 8. Git LFS limits (check current numbers)
GitHub's documentation currently lists **10 GiB of LFS storage and 10 GiB of LFS bandwidth per month** on a free account. Without a payment method, LFS stops working for the rest of the month once you pass the limit. A single normal file cannot exceed **100 MiB**, so large files must go through LFS. Keep an eye on the usage page. Do not commit huge raw renders or video you do not need.

## 9. Using your friend's PC
1. Install Git (with LFS), Unity Hub and the **same Unity version** as the laptop.
2. Clone the repo, then run `git lfs pull`.
3. In Unity Hub choose **Add, Add project from disk**.
4. The first open is slow because Unity rebuilds its `Library` folder. That is normal.
5. Commit and push from there, then pull on the laptop.
