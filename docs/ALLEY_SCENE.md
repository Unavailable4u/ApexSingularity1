# The Alley: beat sheet

Tags: **[CANON]** = the owner's own description. **[PROPOSED]** = Claude's polish idea, change freely.
Placeholder characters for now (Quaternius Superhero models, D-019). See `GamePlan.md` section 5 for the story reasons behind this scene.

**Cutscene (D-025, patch 21):** the whole alley is a directed cutscene. The player cannot walk or look around. Their only input is the click (punch) and E (let go). Camera: third person over Raaid's right shoulder while he walks and the snatch happens; at the bump it cuts to first person (Raaid's eyes, looking at the thief) and stays there through both story punches, the sit, the player's punches and the choice; once Raaid is standing again it returns to third person. In the kill ending he says his lines sitting down (first person) and the third-person shot starts when he stands. Built by `CutsceneCamera`, chosen by `AlleyDirector`.

**Plan (D-020):** beats 1 to 5 move to Timeline and Cinemachine (one Animation track per character, Cinemachine shots, signals for the purse, hit-stop, camera shake and the punch counter). Beats 6 to 8 (the player's punch, the warning bar, kill or spare, the endings) stay in C#. The table below describes what happens, not how it is built.

Built so far: beats 1 and 2 (patch 1, the walk and the snatch), beats 3 and 4 (patch 2, the bump and story punch 1), both played in Unity and OK. Beat 5 (patch 3, sit on him and story punch 2) was played and is OK. Beat 6 (patch 4, the player's punch) and beat 7 (patch 5, the warning bar) were played and are OK. Beat 8 (patch 6, kill or spare, both endings) is written but not yet run. Everything else is planned, one small patch at a time.

| # | Beat | What happens | Status |
|---|---|---|---|
| 1 | The walk | [CANON] A woman is walking in the alley. [PROPOSED] Rain, lamp light, the pink neon behind her. Raaid is already walking down the alley, away from us (we see him from behind, over his right shoulder). The thief lurks in a doorway and she walks past him. | patch 1 |
| 2 | The snatch | [CANON] The snatcher takes her bag and runs. The woman falls and screams "Help". [PROPOSED] He steps out from behind her, grabs, and she tips over onto her side. | patch 1 |
| 3 | The bump | [CANON] While running, the snatcher bumps into Raaid. [PROPOSED] He runs looking back over his shoulder, so he never sees Raaid. Raaid does not step aside. After the bump Raaid looks at his own shoulder where he was touched, like a man checking a stain (he is fastidious about being dirty, see `GamePlan.md`). One second of silence. Built as a recoil plus a one-second pause; the shoulder look waits for the real model. | patch 2 |
| 4 | Story punch 1 | [CANON] Raaid punches him straight in the face once. The thief falls and the bag drops from his hand. [PROPOSED] A tiny freeze on impact (hit-stop) and a small camera shake, so it feels heavy. Built: the real Mixamo punch animation (no more fist ball; patch 11), hit-stop, camera shake, knockback, the purse flies out and lands beside him. | patch 2 |
| 5 | Story punch 2 | [CANON] Raaid sits on him and punches once more. [PROPOSED] The woman keeps crying for help in the background. Raaid never looks at her. Built: he hops over the thief, sits on his chest leaning in, she calls out again (a second line file), then the fist hits the face. Control stays locked afterwards. | patch 3 |
| 6 | Your punch | [CANON] Control goes to the player. They must punch once (tutorial). [PROPOSED] Prompt on screen: "Left click to punch". The scene waits until they do. Counter shows 3 landed. Built: the prompt is a story line file, the counter shows only the number (never the limit, the messenger reveals that), left click or the gamepad west button punches. | patch 4 |
| 7 | The warning | [CANON] The messenger bar appears and warns that two more punches will kill him. [PROPOSED] Solo Leveling style: a dark blue panel with a glowing blue frame drops in from the top, small header "[ NOTIFICATION ]", text "Warning: two more punches and he will die." It stays on screen. The wording is a story line file (`Line_Warning_Two_More`), change it in the Inspector. | patch 5 |
| 8 | Kill or spare | [CANON] Kill at 5 punches, or spare. Two endings, see `GamePlan.md` section 5 and tasks T-107 to T-109. Owner's choice: an on-screen choice with two boxes, "Left click: Punch" and "E: Let go" (gamepad: west = punch, south = let go). It repeats after every punch until he dies at 5 or the player lets go. **Kill:** the thief stays down, a quiet beat, the messenger's line appears on the same notification bar ("Now you have to wash your hands again."), Raaid says "Annoying." **Spare:** Raaid stands up, the thief scrambles up and runs out of the alley, the messenger asks "What got into you today that you spared him?", Raaid says "Nothing." After either ending Raaid stands beside the body and the player gets walking control back. All lines are story line files. | patch 6 |

## Rule math [CANON]
Two story punches plus the player's first = 3 landed. The thief dies at 5 total.

## Open questions
- (Settled, owner's brief 2026-12-03) Raaid is walking when the scene starts. He walks until the thief bumps into him, then stops.
- (Settled) Punch is left mouse button or gamepad west. Let go is E or gamepad south.
