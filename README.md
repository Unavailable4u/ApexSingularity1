# Sever

A cinematic, story-driven 3D game saga about a man who wants to be left alone, in a world that won't leave him alone. Hobby, non-commercial project.

Every game's title is a code: **Sever: 0.E** is the first chapter on Earth, **Sever: 0.X** the first chapter on planet X, **Sever: 1.E** the second chapter on Earth, and so on. The number is the chapter (from 0), the letter is the world. The full list is in [docs/GamePlan.md](docs/GamePlan.md), section 2.

*Earlier working title: Apex Singularity. The Unity menu names ("Apex Singularity > ...") and the code namespaces (`ApexSingularity.*`) keep the old name on purpose, because the docs refer to them and players never see them.*

**Start here:** [docs/STATUS.md](docs/STATUS.md) (where we are), [docs/TASKS.md](docs/TASKS.md) (what is next), [docs/GamePlan.md](docs/GamePlan.md) (the full story and design).

## Tech
| Area | Choice |
|---|---|
| Engine | Unity (URP, C#). Unity 6.6 at the time of setup. |
| Modelling | Blender |
| Art style | Stylised, based on the concept art in `art/concept/` |
| Source control | Git with Git LFS, hosted on GitHub (private) |
| Machines | Laptop for building. A friend's RTX 5060 PC for renders and quality checks. |

## Repository layout
```
Assets/                Unity assets (created by Unity)
  _Project/            Our own scenes, scripts, art, prefabs, audio, data
  ThirdParty/          Packages and asset-store content we did not make
Packages/              Unity packages manifest
ProjectSettings/       Unity project settings
art/                   Art that lives OUTSIDE Unity
  concept/             Concept art (Raaid at 22 and 28, front and back)
  reference/           Reference images
  blender/             .blend source files
  source/              Krita or Photoshop source files
docs/                  Plan, status, tasks, decisions, setup guide
tools/                 Helper scripts
```
Folders `Assets/`, `Packages/` and `ProjectSettings/` appear when the Unity project is created. See [docs/SETUP.md](docs/SETUP.md).

## Rights and assets
All rights reserved. Some art and test assets are AI-assisted. Every outside asset is recorded in [docs/ASSET_LOG.md](docs/ASSET_LOG.md) with its source and terms, so we can check them before any public release.
