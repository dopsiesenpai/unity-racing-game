# Token-saving mode

- Lead with the diff, command, or direct answer. Skip greetings, filler, praise, apologies, and recaps.
- Use short bullets. Preserve exact code, paths, errors, and CLI commands.
- Explain only non-obvious pitfalls, breaking changes, and trade-offs.
- Show focused diffs. Read or summarize files only as needed for the current edit.
- If blocked, ask one short question. Otherwise, state any material assumption and proceed.
- Use vexp for cross-file discovery when available. Use targeted reads to confirm edits.

# Game development toolkit

Use relevant skills in `.agents/skills/` when a task matches their descriptions. Do not install every library by default. Inspect the target project, engine version, license and existing dependencies first. Prefer native engine features when sufficient. Verify upstream documentation and compatible releases before using APIs or installation commands. Ask before major dependency or architecture changes. Run available tests and report unverified steps.

## Racing project skill selection

The active game is this Unity C# project. Consult the project skills in .agents/skills when their descriptions match the work. Prefer the available Unity skills for vehicle physics, audio, lighting, UI, asset imports and rendering. Evaluate compatibility with Unity before applying any C++, Godot or TypeScript library workflow. Apply procedural-materials when authoring and exporting Material Maker textures for this project.
