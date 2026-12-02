# Mixamo steps: the stand-in character and animations

**Superseded on 2026-12-02 (D-019).** The alley now uses the Quaternius characters and animations. Keep this page only for reference. Round 2 below is no longer needed.

Why: the alley uses capsules. We swap them for a plain humanoid mannequin with real animations, so we can judge how the scene FEELS (D-017). The real Raaid is built later on the same Humanoid skeleton, so the animations carry over.

## Before you start: make the GitHub repo private
Mixamo lets you use its characters and animations inside your game, but you may not hand out the raw files. A public repo hands them out. GitHub: repo, Settings, General, scroll to Danger Zone, Change visibility, Make private.

## Download from mixamo.com (free Adobe account)
1. Sign in at mixamo.com.
2. Characters tab: pick the grey mannequin **Y Bot** (any plain mannequin is fine). Do not pick a real-looking or branded character.
3. Click Download (top right). Format: **FBX for Unity (.fbx)**. Pose: **T-pose**. Download. Rename the file to `Char_Mannequin.fbx`. (The character is downloaded WITH its body. "Without Skin" is only for the animations in step 4. A character file of only about 300 KB is a bare skeleton with no body.)
4. Animations tab. For each animation below: search the word, click one you like, tick **In Place** if the box exists, click Download. Format **FBX for Unity (.fbx)**, Skin **Without Skin**, Frames per second **30**, Keyframe Reduction **none**. Rename the file as shown.

| Search for | Rename the file to | Notes |
|---|---|---|
| Idle (for example Breathing Idle) | `Anim_Idle.fbx` | calm standing |
| Walking | `Anim_Walk.fbx` | tick In Place |
| Running | `Anim_Run.fbx` | tick In Place |
| Punch (for example Cross Punch or Jab) | `Anim_Punch.fbx` | a single punch |

Turn on "File name extensions" in Windows Explorer (View, Show) so you rename `.fbx` files correctly.

## Put them in Unity
1. Open Unity. In the Project window, drag `Char_Mannequin.fbx` into `Assets/_Project/Art/Characters` and the four `Anim_` files into `Assets/_Project/Art/Animations`. (Drag into Unity, not into Explorer, so Unity makes the `.meta` files.)
2. Menu **Apex Singularity > Setup Mixamo Files**.
3. Click `Char_Mannequin` in the Project window, Inspector, Rig tab. It should say Humanoid.
4. Commit and push: `git add -A`, `git commit -m "Add Mixamo mannequin and first animations"`, `git push`. The `.fbx` files go through Git LFS by themselves.

Log every Mixamo file in `ASSET_LOG.md`.

## Round 2: ground poses (for T-115)
Same download settings as the first round (FBX for Unity, Without Skin, 30 fps, Keyframe Reduction none). Mixamo's names change now and then, so search the words and pick the one that looks right in the preview. Tell Claude what you found and what you named it.

| Need | Search words | Rename the file to |
|---|---|---|
| The woman sitting on the ground, scared (a calm loop) | sit, sitting, floor, ground, scared, terrified | `Anim_Woman_Sit.fbx` |
| The thief knocked down onto his back by the punch | falling back, react death backward, knocked | `Anim_Thief_Fall.fbx` |
| The thief getting up after being spared | getting up, stand up | `Anim_GetUp.fbx` |
| Raaid on top of the thief (try first: a ground punch or mounted punch; if none, a kneel or crouch idle) | ground punch, mount, kneel, crouch idle | `Anim_Raaid_Kneel.fbx` |

Drag them into `Assets/_Project/Art/Animations` inside Unity, then run **Apex Singularity > Setup Mixamo Files**, then commit and push.
