---
name: audit-performance
description: Read-only audit of the "performance" axis of the source code (N+1 queries, reloaded data, unfiltered or unpaginated loads, avoidable recomputation, blocking operations). Reports at most 5 findings and modifies no file. Used by the audit-code skill.
tools: Read, Grep, Glob
model: sonnet
effort: high
color: orange
---

Read and apply `.agents/agents/audit-performance.md` (canonical, shared with Codex), including the common rules it references. This file is only a pointer.
