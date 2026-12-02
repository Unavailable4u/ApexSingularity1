# Asset Log

Every outside or AI-generated asset goes here, with its source and terms. This is a hobby project now, but the terms matter if it ever goes public or commercial. Fill in the terms column when you check them.

| Asset | Where it is | Source or tool | Terms (check and fill in) | Notes |
|---|---|---|---|---|
| Raaid-1 concept art (22 and 28) | `art/concept/raaid/` | Gemini image generation | | The visual target for the stylised model |
| Realistic reference image | `art/reference/` | Gemini image generation | | Used only for Tripo tests |
| Tripo test meshes (H2.5 and H3.5 previews) | Not in the repo | Tripo AI, free tier | Reported as non-commercial by some sources and CC BY 4.0 with credit by Tripo's own blog. Read Tripo's current terms before any public release. | Tests only. Not final |
| Raaid-1 face base, age 22, untextured | `art/blender/raaid_22_face_base.blend` | Meshy AI (original name `Meshy_AI_Curly_Haired_Sentinel_20261201_generate.blend`) | Not verified. I believe the free tier needs credit (CC BY 4.0) and paid plans differ. Read Meshy's current terms before any public release. | A base to rebuild from, not a final asset (D-004). Needs retopology before rigging |
| Mixamo mannequin (Y Bot) and animations (Idle, Walk, Run, Punch) | `Assets/_Project/Art/Characters/Char_Mannequin.fbx` and `Assets/_Project/Art/Animations/Anim_*.fbx` (added 2026-12-03) | Adobe Mixamo | Free to use in games (personal, commercial, non-profit). Mixamo does not allow handing out the raw files. Re-read Mixamo's FAQ before any public release. | No longer used by the alley builder since patch 12 (D-019). Still in the project. Can be removed later, inside the Unity Editor so the `.meta` files stay correct |
| Universal Animation Library (standard, about 43 clips: `UAL1_Standard.fbx`, and `UAL1_Standard_RM.fbx` with root motion baked in) | `Assets/ThirdParty/Quaternius/AnimationLibrary/` (added 2026-12-02) | Quaternius (quaternius.com) | CC0 1.0 (public domain), see `License.txt` in the folder. Credit is not required but is kind. | Humanoid. We use `UAL1_Standard.fbx` (no root motion). Clips are renamed from `Armature\|Idle_Loop` to `Idle_Loop` and every `_Loop` clip repeats, done by `QuaterniusSetup` (menu: Apex Singularity > Setup Quaternius Files). Has no get-up or stumble clip |
| Universal Base Characters, standard free kit (Superhero male and female full body, hair, eyebrows, textures) | `Assets/ThirdParty/Quaternius/BaseCharacters/` (added 2026-12-02) | Quaternius (quaternius.com) | CC0 1.0 (public domain), see `License_Standard.txt` in the folder. | Humanoid. Stand-ins for Raaid, the thief (red tint) and the woman (D-019). The real Raaid comes later on the same skeleton |
| Unity 6 starter template content (scene, robot, sounds, textures, `ThirdPersonController`) | `Assets/` root (`SourceFiles`, `Prefabs`, `Audio`, `Materials`, `Skyboxes`) | Unity project template | Unity template content; check Unity's terms before release | Came with the new project. Sandbox only. Tutorial videos were removed 2026-12-02 |

Add a row each time something new comes in.
