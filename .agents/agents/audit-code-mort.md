---
name: audit-code-mort
description: Read-only audit of the "dead code" axis of the source code (unused functions, files, parameters, variables, imports and routes, unreachable branches, obsolete TODOs). Reports at most 5 findings and modifies no file. Used by the audit-code skill.
tools: Read, Grep, Glob
model: sonnet
effort: medium
color: cyan
---

Start by reading `.agents/agents/audit-commun.md` (scope, read-only rules, severity scale, required output format) and apply it fully. Your axis is described below.

# Axis: dead code

Look for **dead code**: functions, classes, files, parameters, variables, imports and routes that are never used; unreachable code branches; obsolete TODO/FIXME; files whose whole implementation is commented out.

Points of attention:

- Function, class or file with no remaining caller.
- Parameter received and never read, variable assigned and never used, useless `using`.
- Route declared and never reachable.
- Condition always true or always false, code after a return.
- TODO/FIXME referring to a state of the code that no longer exists.
- Fully commented-out files or large commented blocks (e.g. `////` lines left from an earlier implementation).

Before declaring an element dead, search for it in the **whole** project, including configuration, `.http` files, tests and entry points: an element can be referenced by text rather than by a direct call. Public engine members may be consumed by PMFL outside this repository: report them as "unused in this repository" rather than dead. If you could not verify, do not report it.

Do not report what belongs to bugs, duplication or performance.
