---
name: godot-terrain
description: Use for Godot 4 terrain tasks involving TokisanGames/Terrain3D, including integration, debugging and evaluation.
---
# godot-terrain

Upstream: https://github.com/TokisanGames/Terrain3D

## Workflow
1. Inspect project architecture, engine version, platform and existing dependencies. Decide whether this library is necessary.
2. Read upstream README, license, release notes, build instructions and relevant examples for the selected version. If unavailable, report the limitation; do not invent APIs.
3. Check Godot version and plugin release compatibility. Enable plugin, configure terrain assets and regions, test collision and LOD.
4. Follow upstream installation instructions for the pinned compatible version. Keep changes minimal and document dependency and license implications.
5. Implement a minimal working example before broader integration. Run relevant build and tests, report results and rollback instructions.

Do not assume this library is already installed or that network access is available.
