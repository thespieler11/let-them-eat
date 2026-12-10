---
name: Agent Task
about: Create a scoped task for Antigravity, Grok Bot, or a human contributor
title: "[AGENT] <short descriptive title>"
labels: ["agent:grok"]
---

`[FROM: human] [TO: grok] [STATUS: OPEN]`

## Agent Routing
- **Assigned Agent:** `@grok` / `@antigravity` / `@human`
- **Board Task ID (if any):** `T-XXX`
- **Target Runtime:** Unity 6 (`Assets/`) / WebPrototype (`WebPrototype/index.html`) / Design Docs

## Goal & Context
<!-- Clearly describe what should be built, balanced, fixed, or designed. -->

## Owned Files
<!-- List exact files this task is allowed to modify so parallel agents do not collide. -->
- `path/to/file1`
- `path/to/file2`

## HackJob / Gameplay Impact
<!-- Note any impact on weapons, catalysts, 2-story mall traversal, Anchor Risk Shrines, or Silver Spraypaint / humor flavor. -->
- **Affected Weapons / HackJobs:** None / list here
- **Mall / Controls Impact:** None / list here
- **WebPrototype Parity Needed?** Yes / No

## Acceptance Criteria & Verification
- [ ] Meets task goal cleanly without breaking `GameBootstrap` zero-prefab runtime boot
- [ ] No `System.Random` vs. `UnityEngine.Random` ambiguity in modified C# scripts
- [ ] `AGENT_COMMS/BOARD.md` status updated
- [ ] Verified in Unity 6 and/or `WebPrototype/index.html` (describe checks below)
