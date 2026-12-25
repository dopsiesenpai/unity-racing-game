---
name: voxel-world
description: Use for Godot voxel terrain tasks involving Zylann/godot_voxel, including integration, debugging and evaluation.
---
# voxel-world

Upstream: https://github.com/Zylann/godot_voxel

## Workflow
1. Inspect project architecture, engine version, platform and existing dependencies. Decide whether this library is necessary.
2. Read upstream README, license, release notes, build instructions and relevant examples for the selected version. If unavailable, report the limitation; do not invent APIs.
3. Check supported Godot build and module or extension installation. Configure generator, mesher and streaming; test edits and persistence.
4. Follow upstream installation instructions for the pinned compatible version. Keep changes minimal and document dependency and license implications.
5. Implement a minimal working example before broader integration. Run relevant build and tests, report results and rollback instructions.

Do not assume this library is already installed or that network access is available.
