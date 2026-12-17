---
name: recap
description: Generates a recap file in the "recaps" folder to remember a feature that has just been implemented (explanation, code references, points of attention). Use when the user asks for a recap of the code.
---

Create a recap file to remember what was done for this feature.

Content:
- A short, simple paragraph explaining the implemented feature and the decisions taken (no technical details).
- A list of the important code references for this feature only (file names, lines, function names).
- Points of attention, pitfalls, or important things to remember (business invariants touched, parity with R ddrp_v3, migrations to apply).

Sources of changes, in this order:
1. `svn status` and `svn diff` (the SVN working copy is the primary source).
2. `git status` and `git diff` if the work is not visible in SVN.
Include new unversioned files (`?` in `svn status`) when they belong to the feature.

Rules:
- Put the file in the `recaps/` folder at the repository root (create it if missing).
- Name the file with 2 or 3 simple words, prefixed with `recap-`. Example: `recap-cohort-days-option.md`.
- Keep the document simple and concise, written in the user's language, UTF-8 without BOM.
- A recap concerns a single feature. If several features are in progress, first ask the user whether to split them into separate recaps.
