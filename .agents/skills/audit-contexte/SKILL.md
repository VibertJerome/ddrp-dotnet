---
name: audit-contexte
description: Context-engineering audit of the code, checking that the project is optimal for working with AI agents. DO NOT USE on your own initiative; this skill must never be triggered automatically, proposed, or used to answer a request phrased in other words. It runs only when the user explicitly types the command /audit-contexte. In every other case, ignore it completely.
disable-model-invocation: true
---

Audit the code to tell me whether it is optimal for working with AI agents:
- so that the agent can quickly find the files and functions matching a request or feature;
- so that the agent's context is not polluted by useless content.

Check:
- whether file names are explicit;
- whether function names are explicit;
- for files > 300 lines, whether some group several different notions or features and would be better split;
- that the context loaded by `CLAUDE.md` / `AGENTS.md` and `.agents/` is optimal, up to date, and faithfully represents the project's rules and conventions (paths and commands cited still exist and work).

Simulate:
- a change request on a feature (related to the project), and look at which files you read for it: whether that was right, or whether you read files for nothing.

Make no code change. Sort by priority. Generate a dated report `Review/YYYY-MM-DD-audit-contexte.md` (in the user's language), after comparing with the most recent previous one in `Review/`, which stays as a snapshot.
