# The Alley: beat sheet

Tags: **[CANON]** = the owner's own description. **[PROPOSED]** = Claude's polish idea, change freely.
Placeholder capsules for now. See `GamePlan.md` section 5 for the story reasons behind this scene.

Built so far: beats 1 and 2 (patch 1, the walk and the snatch), beats 3 and 4 (patch 2, the bump and story punch 1), both played in Unity and OK. Beat 5 (patch 3, sit on him and story punch 2) was played and is OK. Beat 6 (patch 4, the player's punch) was committed by the owner; the play result is still to be confirmed. Beat 7 (patch 5, the warning bar) is written but not yet run. Everything else is planned, one small patch at a time.

| # | Beat | What happens | Status |
|---|---|---|---|
| 1 | The walk | [CANON] A woman is walking in the alley. [PROPOSED] Rain, lamp light, the pink neon behind her. Raaid is already standing in the alley with his back to us. The thief lurks in a doorway and she walks past him. | patch 1 |
| 2 | The snatch | [CANON] The snatcher takes her bag and runs. The woman falls and screams "Help". [PROPOSED] He steps out from behind her, grabs, and she tips over onto her side. | patch 1 |
| 3 | The bump | [CANON] While running, the snatcher bumps into Raaid. [PROPOSED] He runs looking back over his shoulder, so he never sees Raaid. Raaid does not step aside. After the bump Raaid looks at his own shoulder where he was touched, like a man checking a stain (he is fastidious about being dirty, see `GamePlan.md`). One second of silence. Built as a recoil plus a one-second pause; the shoulder look waits for the real model. | patch 2 |
| 4 | Story punch 1 | [CANON] Raaid punches him straight in the face once. The thief falls and the bag drops from his hand. [PROPOSED] A tiny freeze on impact (hit-stop) and a small camera shake, so it feels heavy. Built: fist ball, hit-stop, camera shake, knockback, the purse flies out and lands beside him. | patch 2 |
| 5 | Story punch 2 | [CANON] Raaid sits on him and punches once more. [PROPOSED] The woman keeps crying for help in the background. Raaid never looks at her. Built: he hops over the thief, sits on his chest leaning in, she calls out again (a second line file), then the fist hits the face. Control stays locked afterwards. | patch 3 |
| 6 | Your punch | [CANON] Control goes to the player. They must punch once (tutorial). [PROPOSED] Prompt on screen: "Left click to punch". The scene waits until they do. Counter shows 3 landed. Built: the prompt is a story line file, the counter shows only the number (never the limit, the messenger reveals that), left click or the gamepad west button punches. | patch 4 |
| 7 | The warning | [CANON] The messenger bar appears and warns that two more punches will kill him. [PROPOSED] Solo Leveling style: a dark blue panel with a glowing blue frame drops in from the top, small header "[ NOTIFICATION ]", text "Warning: two more punches and he will die." It stays on screen. The wording is a story line file (`Line_Warning_Two_More`), change it in the Inspector. Control stays locked for now. | patch 5 |
| 8 | Kill or spare | [CANON] Kill at 5 punches, or spare. Two endings, see `GamePlan.md` section 5 and tasks T-107 to T-109. | planned |

## Rule math [CANON]
Two story punches plus the player's first = 3 landed. The thief dies at 5 total.

## Open questions
- Is Raaid already standing in the alley when the woman walks in (current assumption), or does he walk in?
- Which button punches? Proposal: left mouse button, and the Gamepad "west" button.
