# Conventions

## Unity folders
Our own content lives under `Assets/_Project/`. Outside content (starter assets, asset-store packs) goes under `Assets/ThirdParty/`. Never mix them.

## Code
- One class per file. The file name matches the class name, in PascalCase (`PunchCounter.cs`).
- Namespaces: `ApexSingularity.Core`, `ApexSingularity.Player`, `ApexSingularity.Combat`, `ApexSingularity.Messenger`, `ApexSingularity.UI`, and so on, matching the script folders.
- Use **ScriptableObjects** for data (messenger lines, missions, items). No hard-coded story text in scripts.
- Prefer small components over one giant script.
- Editor-only tools (they run inside Unity, not in the game) live in `Assets/_Project/Scripts/Editor/`, namespace `ApexSingularity.EditorTools`.
- The project uses the **new Input System only** (`UnityEngine.InputSystem`). Do not use the old `UnityEngine.Input` class; it will throw errors.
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

## Unity template content
Unity's starter template put sample content in `Assets/` (`Scenes/GetStarted_Scene`, `SourceFiles/`, `Prefabs/`, `Materials/`, `Audio/`, `Skyboxes/`, `Settings/`). Treat it as a sandbox to learn from. Do not build the game inside it. If we want something (for example the `ThirdPersonController` for T-103), copy it into `Assets/_Project/` and make our own version. Move or delete template items inside the Unity Editor only, so the `.meta` files stay correct.

Large binary types must be covered by `.gitattributes` before they are added. If you add a new kind of big file (video, 3D, audio, source art), check that it is listed for LFS first.
