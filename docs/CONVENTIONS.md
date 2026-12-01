# Conventions

## Unity folders
Our own content lives under `Assets/_Project/`. Outside content (starter assets, asset-store packs) goes under `Assets/ThirdParty/`. Never mix them.

## Code
- One class per file. The file name matches the class name, in PascalCase (`PunchCounter.cs`).
- Namespaces: `Raaid.Core`, `Raaid.Player`, `Raaid.Combat`, `Raaid.Messenger`, `Raaid.UI`, and so on, matching the script folders.
- Use **ScriptableObjects** for data (messenger lines, missions, items). No hard-coded story text in scripts.
- Prefer small components over one giant script.
- Comment the *why*, not the *what*.

## Naming
| Thing | Style | Example |
|---|---|---|
| Scenes | `Area_Name` | `Prototype_Alley` |
| Prefabs | PascalCase | `ThiefPlaceholder` |
| Static meshes | `SM_` prefix | `SM_Dumpster` |
| Skinned meshes | `SK_` prefix | `SK_Raaid22` |
| Materials | `M_` prefix | `M_WetAsphalt` |
| Textures | `T_` prefix plus type | `T_Raaid22_BaseColor` |
| Concept art | `name_age_view` | `raaid_28_front.jpg` |

## Git
- Commit small and often. Present tense: `Add punch counter`.
- Never commit `Library/`, `Temp/`, `Logs/` or `UserSettings/` (already ignored).
- Always commit a file together with its `.meta` file.
- Large binaries go through Git LFS (already configured). Do not rename or move assets outside Unity, or the `.meta` files break.
