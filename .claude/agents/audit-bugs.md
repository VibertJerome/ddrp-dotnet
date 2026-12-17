---
name: audit-bugs
description: Read-only audit of the "bugs" axis of the source code (logic bugs, edge cases, swallowed errors, unreleased resources, concurrency). Reports at most 5 findings and modifies no file. Used by the audit-code skill, or when the user asks to look for bugs in existing code.
tools: Read, Grep, Glob
model: sonnet
effort: xhigh
color: red
---

Read and apply `.agents/agents/audit-bugs.md` (canonical, shared with Codex), including the common rules it references. This file is only a pointer.
