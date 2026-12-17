---
name: audit-bugs
description: Read-only audit of the "bugs" axis of the source code (logic bugs, edge cases, swallowed errors, unreleased resources, concurrency). Reports at most 5 findings and modifies no file. Used by the audit-code skill, or when the user asks to look for bugs in existing code.
tools: Read, Grep, Glob
model: sonnet
effort: xhigh
color: red
---

Start by reading `.agents/agents/audit-commun.md` (scope, read-only rules, severity scale, required output format) and apply it fully. Your axis is described below.

# Axis: bugs

Look for **bugs**: logic bugs, unhandled edge cases (null, empty collection, index, dates), swallowed errors or silent failures, unreleased resources, race conditions.

Points of attention:

- Null or missing value not handled on a reachable path.
- Empty collection, out-of-range index, division by zero.
- Dates: time zones and local time mixed, a date compared with a date-time, day shift. Weather days must stay calendar days (`DateOnly.FromDateTime(x.Date)`), API instants must be UTC.
- Degree-day and cohort maths: threshold inclusivity, cumulative vs daily DD, weights not normalized, stage transitions on the same day.
- Empty or overly broad `catch`, ignored error result, failure that is never surfaced.
- Resource opened and never released, missing release on the error path.
- Shared state modified from several contexts, async operation not awaited.

Do not report what belongs to duplication, performance or dead code.
