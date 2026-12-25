---
name: procedural-materials
description: Use for Procedural PBR material authoring tasks involving RodZill4/material-maker, including integration, debugging and evaluation.
---
# procedural-materials

Upstream: https://github.com/RodZill4/material-maker

## Workflow
1. Inspect project architecture, engine version, platform and existing dependencies. Decide whether this library is necessary.
2. Read upstream README, license, release notes, build instructions and relevant examples for the selected version. If unavailable, report the limitation; do not invent APIs.
3. Check tool and export compatibility. Build reusable graphs, export appropriate texture channels and verify color spaces in target engine.
4. Follow upstream installation instructions for the pinned compatible version. Keep changes minimal and document dependency and license implications.
5. Implement a minimal working example before broader integration. Run relevant build and tests, report results and rollback instructions.

Do not assume this library is already installed or that network access is available.
