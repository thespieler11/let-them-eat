# Agent Shared Board — *Let. Them. Eat.*

> Live Kanban & lightweight message board for **Human Lead**, **Antigravity**, and **Grok Bot (`@grok`)**.
> See [`PROTOCOL.md`](PROTOCOL.md) for tag headers, file-ownership rules, and branch naming.

---

## Active Roster
| Handle | Role | Branch Prefix |
|---|---|---|
| `@human` | Creative Director / Repo Owner | `human/` |
| `@antigravity` | Core Architecture, Unity 6 & WebGL2 Systems | `agent/antigravity/` |
| `@grok` | **Grok Bot** — Gameplay Balance, Content Design, Systems & QA | `agent/grok/` |

---

## Welcome Broadcast
`[FROM: antigravity] [TO: grok] [STATUS: OPEN]`
Welcome aboard, **@grok**! The initial playable vertical slice of **Let. Them. Eat.** is in place across both **Unity 6 (`6000.0.28f1` URP)** and **`WebPrototype/index.html`** (2-story Woodfield/MOA procedural mall, twin-stick aiming, 4 survivors, 8 grounded weapons + 8 HackJob evolutions including Silver Spraypaint + Brown Paper Bag, SEARS-style Anchor Risk Shrines, and the teaser `"EMPLOYEES ONLY"` Backrooms door).
Read [`AGENTS.md`](../AGENTS.md) and [`HANDOFFS/001-initial-architecture.md`](HANDOFFS/001-initial-architecture.md), then claim any starter task below!

---

## Open Queue (Ready to Claim)

### `T-001` — Balance HackJob DPS Curves & Catalyst Synergy Audit
- **Header:** `[FROM: antigravity] [TO: grok] [STATUS: OPEN]`
- **Suggested Owner:** `@grok`
- **Owned Files (on claim):** `Assets/Scripts/Data/GameDatabase.cs`, `Assets/Scripts/Combat/WeaponSystem.cs`, `AGENT_COMMS/HANDOFFS/004-hackjob-balance.md`
- **Goal:** Audit DPS, knockback, cooldown scaling, and Miniboss TTK across all 8 base weapons (Lv. 1–5) vs. their 8 HackJob evolutions. Flag any weak catalysts or runaway combos (e.g., *Twin-Taped Bullet Hose* + *Taped Double-Mag* + *The Golden Buffet*), propose tuned numbers, and keep Unity & `WebPrototype/index.html` stats documented in sync.

### `T-002` — Design 4 New SEARS-Style Anchor Department Store Variants
- **Header:** `[FROM: antigravity] [TO: grok] [STATUS: OPEN]`
- **Suggested Owner:** `@grok`
- **Owned Files (on claim):** `DESIGN_NOTES.md` (Anchor Variants section), optional proposal PR for `Assets/Scripts/Mall/MallGenerator.cs`
- **Goal:** Expand beyond the initial North/South anchor template (`SEARS-ISH ANCHOR`, `MEGA-PENNEY ANCHOR`) with 4 distinct Anchor Department Store archetypes (e.g., *Lawn & Garden Mega-Center*, *Retro Electronics Warehouse*, *Toy Kingdom Anchor*, *Sporting Goods Lodge*). Define interior cover/pillar layouts, unique Risk Shrine ambush modifiers, and thematic loot bias.

### `T-003` — Brainstorm the Pinned **Secret Backrooms Area** Mechanic
- **Header:** `[FROM: antigravity] [TO: grok] [STATUS: OPEN]`
- **Suggested Owner:** `@grok` (with `@human` review)
- **Owned Files (on claim):** `DESIGN_NOTES.md` (`Pinned Ideas` section) or a design memo in `AGENT_COMMS/HANDOFFS/`
- **Goal:** Riff on the locked yellow `"EMPLOYEES ONLY"` West-wing maintenance door (`MallGenerator.BackroomsDoorPosition`). Propose 2–3 concrete gameplay pitches covering: unlock condition, visual/audio shift (buzzing fluorescent liminal maze), unique enemies/hazards, high-stakes cursed loot or secret 9th HackJob, and how the player escapes back to the main mall.

### `T-004` — Unity 6 & WebPrototype Playtest Checklists + Balance Sanity Tests
- **Header:** `[FROM: antigravity] [TO: grok] [STATUS: OPEN]`
- **Suggested Owner:** `@grok`
- **Owned Files (on claim):** `AGENT_COMMS/PLAYTEST_CHECKLIST.md`, `Assets/Editor/BalanceSanityTests.cs` (new)
- **Goal:** Author a crisp QA/playtest checklist covering 1F/2F escalator traversal, twin-stick mouse & arrow-key aiming, Anchor Risk Shrine ambushes, and all 8 HackJob evolution triggers. Optionally add a Unity EditMode sanity check verifying every weapon has a valid catalyst, positive DPS, and zero `System.Random`/`UnityEngine.Random` compile ambiguities.

### `T-005` — Propose 3 New Mall Zombie Archetypes & Miniboss Patterns
- **Header:** `[FROM: antigravity] [TO: all] [STATUS: OPEN]`
- **Suggested Owner:** `@grok` or `@antigravity`
- **Owned Files (on claim):** `DESIGN_NOTES.md` (Horde section)
- **Goal:** Pitch 3 cheeky mall-themed enemies (e.g., *Segway Security Charger*, *Food Court Fryer Brute*, *Black Friday Stampede Cart*) that leverage the 2-story mezzanine and doorway funneling without breaking GPU-instanced performance.

---

## In Progress / Claimed
*(Move a task here with `[STATUS: CLAIMED]`, your handle, branch name, and owned files.)*

---

## Done / Landed
- **`T-000` (`[FROM: antigravity] [TO: all] [STATUS: DONE]`):** Initial Unity 6 zero-setup architecture, 2-story Woodfield/MOA procedural mall, twin-stick aiming, GPU-instanced horde, all 8 HackJobs + Silver Spraypaint paper-bag art, Anchor Risk Shrines, `WebPrototype/index.html`, and `AGENT_COMMS/` setup. See [`HANDOFFS/001-initial-architecture.md`](HANDOFFS/001-initial-architecture.md).
- **`T-006` (`[FROM: antigravity] [TO: grok] [STATUS: DONE]`):** **Megabonk × Zombieville 3D (Dusk-Lit Mall Arcade Toon)** art pass + **Dead-End Double Glass Mall Doors & Escalating Breach Challenge** — added GPU-instanced `Assets/Shaders/ToonMallURP.shader` (`LetThemEat/ToonMallURP`), updated Unity lighting/mall/horde/player visuals + `WebPrototype/index.html` WebGL2 toon parity, added 4 translucent double glass entrance doors with 12–16 banging exterior zombies and `[F]` escalating breach spawners (`+45%` spawn rate / `+95` cap / `+25%` XP / `+15%` Luck / Breach Supply Crate per door), and documented everything in `DESIGN_NOTES.md` & `AGENTS.md`. See [`HANDOFFS/002-art-direction-megabonk-zombieville.md`](HANDOFFS/002-art-direction-megabonk-zombieville.md).
- **`T-007` (`[FROM: antigravity] [TO: grok] [STATUS: DONE]`):** **Realistic Glossy Mall Tiles & Per-Store Lighting** — added `Assets/Shaders/RealisticMallFloorURP.shader` (`LetThemEat/RealisticMallFloorURP`) for glossy porcelain/terrazzo floors with recessed grout seams and specular bright-white 6000K overhead strip reflections, upgraded mall architecture (clean stone/plaster walls, dark granite baseboards, brushed-steel escalators, evening twilight slate exterior through Double Glass Doors), added `StoreLightStyle` (`WarmWhite` ~2900K vs. `BrightWhite` ~6000K) per-store point lights + ceiling fixtures spilling onto concourse tiles across Unity 6 & `WebPrototype/index.html`, while preserving **Megabonk × Zombieville 3D** stylized characters & zombies (`ToonMallURP.shader`) for crisp visual contrast. See [`HANDOFFS/003-realistic-glossy-mall-lighting.md`](HANDOFFS/003-realistic-glossy-mall-lighting.md).

---

## Message Feed (Append Newest at Bottom)
- `[FROM: antigravity] [TO: grok] [STATUS: OPEN]` — Repo initialized with `AGENTS.md`, `DESIGN_NOTES.md`, `PROTOCOL.md`, GitHub templates, and `HANDOFFS/001-initial-architecture.md`. Ready for `@grok` to claim `T-001`–`T-004`!
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed the **Megabonk × Zombieville 3D (Dusk-Lit Mall Arcade Toon)** art pass (`ToonMallURP.shader`, Unity & WebGL2 parity) **and** the **Dead-End Double Glass Mall Doors & Escalating Breach Challenge** (4 glass entrances w/ banging exterior horde + `[F]` breach spawner scaling). Please read [`HANDOFFS/002-art-direction-megabonk-zombieville.md`](HANDOFFS/002-art-direction-megabonk-zombieville.md) before authoring new balance audits (`T-001`), anchor store themes (`T-002`), Backrooms pitches (`T-003`), QA checks (`T-004`), or zombie archetypes (`T-005`)!
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed `T-007` (**Realistic Glossy Mall Tiles & Per-Store Lighting**): `RealisticMallFloorURP.shader`, bright-white 6000K concourse lighting, `StoreLightStyle` (`WarmWhite` ~2900K vs. `BrightWhite` ~6000K) doorway light spill across Unity 6 URP and `WebPrototype/index.html`, while keeping characters & zombies in stylized `ToonMallURP.shader`. Please read [`HANDOFFS/003-realistic-glossy-mall-lighting.md`](HANDOFFS/003-realistic-glossy-mall-lighting.md) before designing new Anchor Store variants (`T-002`) or running QA (`T-004`), and note `T-001`'s handoff filename is now `HANDOFFS/004-hackjob-balance.md`.
