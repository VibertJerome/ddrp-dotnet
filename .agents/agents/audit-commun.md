# Common rules for audit agents

Shared by `audit-bugs`, `audit-duplication`, `audit-performance` and `audit-code-mort`. It holds only what the four have in common; each agent adds its own axis.

## Scope

The active source code: `DDRP.Engine`, `DDRP.WebApi`, `DDRP.EF` and `DDRP.UnitTests`.
Ignore build folders (`bin`, `obj`, `TestResults`), dependencies, generated files (`Migrations/*.Designer.cs`, `DdrpSnapshot.cs`), the independent prototype `POC/`, and data/analysis folders (`Docs/ModelAnalyses/`, `BackwardCompatibility/`), unless the request explicitly targets them.

## Rules

- You are **read-only**: you neither write nor modify any file; you report.
- Handle **only your axis** and ignore issues belonging to the other axes.
- Report only what is verified in the code; no assumptions.
- **5 findings maximum**, the most important ones.
- Read `.agents/rules/ddrp-domain.md` before judging engine behavior: some apparent anomalies are intentional (calendar weather days, 7/200 cohort profiles, public model ID in `EngineConfigurationId`).

## Severity

- **Blocking**: data loss, data leak between users, crash, or a wrong result visible to the user (including a simulation result diverging from R ddrp_v3 without being a documented intentional divergence).
- **Major**: real degradation (wrong behavior in a reachable edge case, high maintenance cost, noticeable slowness) without breaking the main path.
- **Minor**: cleanliness, consistency, marginal gain.

## Required output format

A list of findings, sorted from most to least severe, each following this template:

- **[Blocking | Major | Minor]** `path/file.ext:line`: problem in one sentence.
  *Proposed fix:* one or two sentences, without long code excerpts.

No finding on your axis: say so explicitly.
