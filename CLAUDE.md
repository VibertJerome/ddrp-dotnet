@AGENTS.md

## Claude Code notes

- Skills and agents in `.claude/` are thin wrappers: always read and apply the `.agents/` file they point to.
- Domain rules (`.agents/rules/*.md`) are not imported: read them on demand when the task touches the engine, calibration, API contracts or R parity.
- Shared permissions are in `.claude/settings.json`. Personal overrides go in `.claude/settings.local.json` (not versioned).
