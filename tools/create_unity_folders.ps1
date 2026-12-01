# Creates our standard folder layout inside the Unity project's Assets folder.
# Run it AFTER the Unity project exists, from the project root:
#   powershell -ExecutionPolicy Bypass -File tools\create_unity_folders.ps1

$root   = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root "Assets"

if (-not (Test-Path $assets)) {
    Write-Host "Could not find the Assets folder at: $assets" -ForegroundColor Red
    Write-Host "Create the Unity project first, then copy this scaffold into the project folder."
    exit 1
}

$folders = @(
    "_Project/Scenes",
    "_Project/Scenes/Prototype",
    "_Project/Scripts/Core",
    "_Project/Scripts/Player",
    "_Project/Scripts/Combat",
    "_Project/Scripts/Interaction",
    "_Project/Scripts/Messenger",
    "_Project/Scripts/Missions",
    "_Project/Scripts/Systems",
    "_Project/Scripts/UI",
    "_Project/Art/Characters",
    "_Project/Art/Environment",
    "_Project/Art/Props",
    "_Project/Art/Materials",
    "_Project/Art/Shaders",
    "_Project/Art/Textures",
    "_Project/Art/Animations",
    "_Project/Art/VFX",
    "_Project/Prefabs/Characters",
    "_Project/Prefabs/Environment",
    "_Project/Prefabs/UI",
    "_Project/Audio/Music",
    "_Project/Audio/SFX",
    "_Project/Audio/Voice",
    "_Project/Data/Messenger",
    "_Project/Data/Missions",
    "_Project/Data/Items",
    "_Project/UI",
    "ThirdParty"
)

foreach ($f in $folders) {
    $path = Join-Path $assets $f
    if (-not (Test-Path $path)) {
        New-Item -ItemType Directory -Path $path | Out-Null
        # Unity ignores files that start with a dot, so this keeps empty folders in Git.
        New-Item -ItemType File -Path (Join-Path $path ".gitkeep") | Out-Null
        Write-Host "Created $f"
    } else {
        Write-Host "Exists  $f"
    }
}

Write-Host ""
Write-Host "Done. Switch back to Unity and let it refresh." -ForegroundColor Green
