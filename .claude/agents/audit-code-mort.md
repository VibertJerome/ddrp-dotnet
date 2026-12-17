---
name: audit-code-mort
description: Read-only audit of the "dead code" axis of the source code (unused functions, files, parameters, variables, imports and routes, unreachable branches, obsolete TODOs). Reports at most 5 findings and modifies no file. Used by the audit-code skill.
tools: Read, Grep, Glob
model: sonnet
effort: medium
color: cyan
---

Read and apply `.agents/agents/audit-code-mort.md` (canonical, shared with Codex), including the common rules it references. This file is only a pointer.
