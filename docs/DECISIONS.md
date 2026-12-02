# Decisions

Do not reopen a decision without a reason. Add a new row when something is decided.

| ID | Date | Decision | Why |
|---|---|---|---|
| D-001 | 2026-12-01 | Art style is **stylised**, based on the concept art | Matches the owner's concept art. Cheaper to build. Fits the laptop. |
| D-002 | 2026-12-01 | Engine is **Unity (URP, C#)** | Laptop has integrated graphics. Unreal needs far more. Timeline and Cinemachine suit cutscenes and recaps. |
| D-003 | 2026-12-01 | Modelling in **Blender** | Free and standard. |
| D-004 | 2026-12-01 | Tripo AI meshes are for **tests only** | Realistic output is too heavy and not our style. Terms need checking for any public release. |
| D-005 | 2026-12-01 | Work on the **laptop**. Use the friend's **RTX 5060 PC** for renders and quality checks | Hardware limits. |
| D-006 | 2026-12-01 | Project is **hobby, non-commercial** for now | Owner's statement. Re-check every asset's terms if this changes. |
| D-007 | 2026-12-01 | Raaid-1 is **22 and clean-shaven in Edition 1**, **28 with a beard in Chapter 2** | Owner's concept art and correction. |
| D-008 | 2026-12-01 | Chapter 2 starts about **six years** after Edition 1 | Follows from the ages 22 and 28. Needs the owner's confirmation (question L). |
| D-009 | 2026-12-01 | Source control is **Git with Git LFS** on a **private** GitHub repo | Unity projects need LFS for big files. |
| D-010 | 2026-12-01 | Younger Raaid models (8 to about 16) are **deferred** | Owner will decide later. Scenes can use shadow, silhouette or voice-over meanwhile. |
| D-011 | 2026-12-02 | The game is titled **Apex Singularity**. **Raaid** stays the protagonist's name | Owner's choice. Code namespaces use `ApexSingularity.*`. |
| D-012 | 2026-12-02 | Unity's **tutorial content and Tutorial Framework package are removed** | About 190 MB of videos went into normal Git (not LFS) and nothing uses them. |
| D-013 | 2026-12-02 | Keep the **official Unity `.gitignore` and `.gitattributes`**, plus a short additions block | They are more complete than the old scaffold versions. Only the gaps were added (webm, kra, glb, flac; editor and OS files). |
| D-014 | 2026-12-02 | The alley prototype uses a **third-person, over-the-shoulder camera throughout** | Owner accepted the recommendation. Simplest to build and easy to change later. The cold-open first-person question (26) stays open. |
| D-015 | 2026-12-02 | **Build the alley with capsule placeholders first.** The proper Raaid model is built after the alley plays, as a side track | Prove the game feel before spending weeks on art. The face base (Meshy) waits in `art/blender/`. |
| D-016 | 2026-12-02 | The alley cutscene is scripted with a **C# coroutine director** (`AlleyDirector`), not Unity Timeline, for the prototype | A beginner can read and change it, it shows clearly in Git, and it needs no clicking in the editor. Timeline can replace it later if we want. |
| D-017 | 2026-12-02 | Replace the alley capsules with a **Mixamo mannequin (Y Bot) on a Humanoid rig**, with Mixamo animations, BEFORE building the real Raaid | Feel comes from animation, sound and timing, not model detail. The real Raaid is built later on the same Humanoid skeleton, so the animations carry over. Steps in `MIXAMO_STEPS.md`. The Humanoid idea stays; the Mixamo files were replaced by D-019. |
| D-018 | 2026-12-02 | The **GitHub repo must be private** before Mixamo files go in | Mixamo terms allow use in a game but not handing out the raw files. A public repo hands them out. Superseded by D-021. |
| D-019 | 2026-12-02 | The alley stand-ins are the **Quaternius Universal Base Characters (Superhero male and female)** and the **Quaternius Universal Animation Library**, not Mixamo. Raaid and the thief share the male body (the thief gets a flat red tint so they can be told apart). The woman is the female body. Controller: Idle_Loop at speed 0, Walk_Loop at 1.5, Sprint_Loop at 5, Punch_Cross for the punch. | Both packs are CC0, both are Humanoid, and the library has about 43 clips (Idle_Loop, Walk_Loop, Jog_Fwd_Loop, Sprint_Loop, Punch_Cross, Punch_Jab, Hit_Head, Hit_Chest, Death01, Sitting_Enter, Sitting_Idle_Loop, Sitting_Exit, Roll). No file-handing-out problem. It has no get-up or stumble clip. Replaces the Mixamo files of D-017. |
| D-020 | 2026-12-02 | Alley beats 1 to 5 move to **Timeline and Cinemachine**. The player's punch, the warning bar, kill or spare and both endings stay in **C#** (`AlleyDirector`). Timeline fires signals for the purse, hit-stop, camera shake and the punch counter. | Amends D-016 for beats 1 to 5 only. D-002 chose Unity partly for Timeline and Cinemachine. Timed, camera-heavy beats are easier to tune by eye there. The interactive parts need code. |
| D-021 | 2026-12-02 | The GitHub repo **stays public** | Owner's choice. New third-party assets are CC0, so D-018 no longer blocks anything. |
| D-022 | 2026-12-02 | The falls and the sit are done first with **Animator states and scripts** (patch 13), and the Timeline build (D-020) follows. The poses are `Death01` held part of the way, `Sitting_Idle_Loop` for Raaid on the thief with an arms-only punch layer, `Sitting_Exit` to stand up, and the fall played backwards as the thief's get-up. | Owner tested the clips: `Death01` is usable for about its first half, `Sitting_Idle_Loop` is a sit on an invisible object (the thief's chest can be the object). Those findings are needed whichever way the scene is driven, and a generated Timeline cannot be test-compiled here. The same clips and numbers carry over into the Timeline. |
| D-023 | 2026-12-02 | Shadows stay cheap: **only the street lamp casts real shadows**, plus a fake **oval under each character** (`BlobShadow`). The other lights stay shadowless | The laptop has integrated graphics and a point light draws its shadow six times. The oval grounds the characters under every light. Amends the no-shadows setting of the original builder. |
| D-024 | 2026-12-02 | Alley surface textures are **CC0 packs from ambientCG**, fetched by a menu tool (`AlleyTextures`), not committed by hand. Roughness is converted to URP smoothness in a wet range | Free, public domain, and the tool is repeatable and reviewable. Changing a pack is a one-line change of an id. |

## Pending
- Camera in the cold-open wake-up scene (question 26). The alley itself is settled, see D-014.
- Language (question 27).
- Jackets in the concept art versus the hoodie, mask and glasses getup (question 32).
