---
name: site-deployment
description: Publish DDRP updates (site ddrp) to Recette (Staging) or Production. Use when asked to check whether a publication is needed, prepare, deliver or roll back an update, generate its database scripts, or write its deployment procedure.
---

# Deployment of DDRP updates

The procedure, the scripts and the server values are in the user-level skill **`ctifl-site-deployment`**. This file is only the reference of DDRP.

1. Load the skill `ctifl-site-deployment`. If the tool does not list it, read `~/.agents/skills/ctifl-site-deployment/SKILL.md` (Windows: `%USERPROFILE%\.agents\skills\ctifl-site-deployment`).
2. Read its page `projects/ddrp.md`: sites, databases, rules and traps of DDRP.
3. Use the release set `PMFL`: `-ReleaseSet PMFL` on every workstation script.

If that skill is not installed on this workstation, stop and tell the user. Do not rebuild the procedure from memory or from an older version in the SVN history.

## Specific to DDRP

- DDRP is released with PMFL and Weather API under one version number; for DDRP alone, add `-Sites ddrp`.
- PMFL consumes this API: check its DDRP connectivity after the switch.
- Leave `DdrpMetadata:Version` unset in the configuration, otherwise the version check fails.
- Never run an update or rollback script on a server, and copy a package there only when the user asks.
- Do not write server names, addresses or hosts here: they stay in the user-level skill.
