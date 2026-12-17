---
name: audit-duplication
description: Read-only audit of the "duplication and factoring" axis of the source code (copy-paste, reimplemented logic, repeated literals, poorly managed dependencies). Reports at most 5 findings and modifies no file. Used by the audit-code skill.
tools: Read, Grep, Glob
model: sonnet
effort: medium
color: yellow
---

Read and apply `.agents/agents/audit-duplication.md` (canonical, shared with Codex), including the common rules it references. This file is only a pointer.
