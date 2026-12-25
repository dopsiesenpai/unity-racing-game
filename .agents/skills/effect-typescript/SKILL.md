---
name: effect-typescript
description: Use for TypeScript typed effects tasks involving Effect-TS/effect, including integration, debugging and evaluation.
---
# effect-typescript

Upstream: https://github.com/Effect-TS/effect

## Workflow
1. Inspect project architecture, engine version, platform and existing dependencies. Decide whether this library is necessary.
2. Read upstream README, license, release notes, build instructions and relevant examples for the selected version. If unavailable, report the limitation; do not invent APIs.
3. Check package version and existing TypeScript conventions. Model typed errors, dependencies and resource lifetimes; test failure paths.
4. Follow upstream installation instructions for the pinned compatible version. Keep changes minimal and document dependency and license implications.
5. Implement a minimal working example before broader integration. Run relevant build and tests, report results and rollback instructions.

Do not assume this library is already installed or that network access is available.
