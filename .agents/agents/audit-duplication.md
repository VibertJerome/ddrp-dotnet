---
name: audit-duplication
description: Read-only audit of the "duplication and factoring" axis of the source code (copy-paste, reimplemented logic, repeated literals, poorly managed dependencies). Reports at most 5 findings and modifies no file. Used by the audit-code skill.
tools: Read, Grep, Glob
model: sonnet
effort: medium
color: yellow
---

Start by reading `.agents/agents/audit-commun.md` (scope, read-only rules, severity scale, required output format) and apply it fully. Your axis is described below.

# Axis: duplication and factoring

Look for **duplication and factoring defects**: copy-pasted code, logic reimplemented although an existing helper or service already does the job, repeated literal values, poorly managed dependencies (needless coupling between modules, declared but unused dependencies).

Points of attention:

- Two nearly identical blocks apart from a few names (e.g. `CombineCohortResults` in both `MapService` and `DDRPModelService`).
- Business rule rewritten by hand although an existing function already carries it (degree-day methods, cohort weights, stage lookup).
- Same literal (threshold, cohort count, format, key, text) repeated in several places.
- Module that knows another without reason, dependency declared and never used.

Before reporting a duplication, check that an equivalent helper really exists in the project and cite it in the proposed fix. Copies inside `POC/` are out of scope.

Do not report what belongs to bugs, performance or dead code.
