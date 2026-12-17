---
name: audit-code
description: Generic code audit along 4 axes (bugs, duplication, performance, dead code). Use when the user asks for a code audit.
---

Audit this project's code along 4 axes by launching the following 4 specialized sub-agents **in parallel**:

| Axis | Agent |
|---|---|
| Bugs | `audit-bugs` |
| Duplication & factoring | `audit-duplication` |
| Performance | `audit-performance` |
| Dead code | `audit-code-mort` |

Launch all 4 in one single message so that they really run in parallel.

Each agent already carries its scope, read-only rules, severity scale and output format: do not repeat them in the invocation message, simply ask for the project audit on its axis (add the user's target area if one was given). The agents' instructions live in `.agents/agents/`. If the current tool cannot launch a named agent, apply the matching file from that folder instead.

## Final synthesis

Once the 4 reports are received:
- merge duplicates (the same problem seen by two agents = a single finding),
- sort by severity.

Do not modify any file: the audit produces a report, nothing else.

Answer as one single table with these columns:
- Number
- Severity
- Source (the axis)
- Simple explanation (starting with a short bold title)
- Code references (file and lines)

Sort the table by severity, most important first. Answer in the user's language.
