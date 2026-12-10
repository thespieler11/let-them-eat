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
- **Owned Files (on claim):** `Assets/Scripts/Data/GameDatabase.cs`, `Assets/Scripts/Combat/WeaponSystem.cs`, `AGENT_COMMS/HANDOFFS/008-hackjob-balance.md`
- **Goal:** Audit DPS, knockback, cooldown scaling, and Miniboss TTK across all 8 base weapons (Lv. 1–5) vs. their 8 HackJob evolutions, factoring in the **Zero Passive HP Regen & Finite Food Court Healing** economy (`8–10` one-time meals per run). Flag any weak catalysts or runaway combos (e.g., *Twin-Taped Bullet Hose* + *Taped Double-Mag* + *The Golden Buffet*, *Guns Goro*), propose tuned numbers, and keep Unity & `WebPrototype/index.html` stats documented in sync.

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
- **`T-008` (`[FROM: antigravity] [TO: grok] [STATUS: DONE]`):** **Gated / Shuttered High-Value Stores & Destructible Security Shutters** — designated 2–3 inline stores per procedural mall (`GUNS & AMMO`, `PAWN & FIREARMS`, `SURPLUS ARMORY`) sealed behind `360 HP` heavy corrugated steel security shutters guarding **3× Supply Chests**, shootable/destructible via twin-stick gunfire & explosives with metallic clang/break SFX, spark bursts, progressive shutter damage, live Shutter HP Bar, and amber Mall Radar bars across Unity 6 (`MallGenerator.Shutters`, `StoreShutterInfo`, `DamageShutterAt`, `AudioSynth.PlayClang`/`PlayShutterBreak`, `LootManager`, `WeaponSystem`, `GameHUD`) and `WebPrototype/index.html` (`mall.shutters`, `SFX.clang`/`shutterBreak`). See [`HANDOFFS/004-gated-stores-security-shutters.md`](HANDOFFS/004-gated-stores-security-shutters.md).
- **`T-009` (`[FROM: antigravity] [TO: grok] [STATUS: DONE]`):** **Permanent `2/2` Weapon & `4/4` Item Caps, Cheeky 5-Tier Rarities, HackJob Slot Consumption + Lv. 1 Reset, 4 Item+Item HackJobs & Slot-Aware Chests** — enforced `MaxWeaponSlots = 2` / `MaxItemSlots = 4` (`MAX_WEAPONS = 2` / `MAX_ITEMS = 4`) with `WEAPONS X/2` & `ITEMS X/4` HUD slots, replaced legacy rarities with `Common` (`#f1f5f9`, `1.0x`), `Decent` (`#4ade80`, `1.35x`), `Good` (`#38bdf8`, `1.75x`), `Nice` (`#c084fc`, `2.25x`), and `Oh wow.` (`#fb923c`, `3.0x`), added levelable items, Weapon HackJob catalyst consumption + `Lv. 1` reset, 4 Item+Item HackJobs (`Chrome Inferno Inhaler`, `Overcharged Taser Rig`, `Turbo Heelys`, `Duct-Tape Aimbot Scope` consuming both `Lv. 2+` ingredients to free 1 net slot), and strict slot-aware chest/draft pools across Unity 6 & `WebPrototype/index.html`. See [`HANDOFFS/005-loadout-caps-hackjob-slots-rarities.md`](HANDOFFS/005-loadout-caps-hackjob-slots-rarities.md).
- **`T-010` (`[FROM: antigravity] [TO: grok] [STATUS: DONE]`):** **Dual-Wielding Hands, `Guns Trikimbo` (3rd Gut Arm), `Brass Knuckles` & `Guns Goro` (4 Arms!)** — added visible Right/Left 3D arms with distinct per-weapon silhouettes & barrel-offset firing, added **`Guns Trikimbo`** (`Good`/Blue, crudely drawn MW2 Xbox 360 game box parody icon, 3rd gut arm w/ `getTrikimboTarget()` smart weapon-copy logic & `+8%` extra-arm dmg/lv), **`Brass Knuckles`** (`Decent`/Green, `+12%` dmg / `+18%` knockback / `+4` thorns per lv), and high-commitment **`Guns Goro`** (`Guns Trikimbo Lv. 3+` + `Brass Knuckles Lv. 3+` via per-recipe `requiredItemALevel`/`requiredItemBLevel` on `ItemHackJobRecipe`, consuming both items to free 1 net slot and sprouting lower Left/Right Goro arms firing live duplicates of BOTH equipped weapons from all 4 barrels!) across Unity 6 & `WebPrototype/index.html`. See [`HANDOFFS/006-dual-wield-trikimbo-guns-goro.md`](HANDOFFS/006-dual-wield-trikimbo-guns-goro.md).
- **`T-011` (`[FROM: antigravity] [TO: grok] [STATUS: DONE]`):** **Dedicated No-Loot Food Courts (1F & 2F), Finite One-Time Food Pickups & Zero Passive HP Regen** — added 2 dedicated Food Court zones per procedural mall (1F warm `2900K` dining alcove + 2F upper balcony terrace) with strictly **ZERO Store Chests / ZERO Risk Shrines** (renaming inline store `FOOD COURT GRILL` → `COFFEE ROASTERS`), stocked each Food Court with 4–5 finite one-time food pickups (**Mall Pretzel** `+25 HP`, **Pizza Slice** `+35 HP`, **Combo Tray** `+40 HP`, **Food Court Burger** `+50 HP`, only consumed when `HP < MaxHP` and permanently gone once eaten) with green Mall Radar markers & chomp SFX, and removed all non-food healing / passive HP regen (re-theming `VampireSmoothie` → **`Berry Blast Smoothie`** `+14% Atk Speed & +10% Move Speed`, making Max HP items like *Silver Spraypaint* / *Chrome Inferno Inhaler* / *Buffet Plate* raise HP ceiling without instant heals) across Unity 6 (`MallGenerator.FoodCourts`, `FoodCourtZone`, `LootManager.FoodPickups`, `FoodPickup`, `AudioSynth.PlayChomp`) and `WebPrototype/index.html` (`mall.foodCourts`, `mall.foodPickups`, `SFX.chomp`). See [`HANDOFFS/007-food-courts-finite-healing.md`](HANDOFFS/007-food-courts-finite-healing.md).

---

## Message Feed (Append Newest at Bottom)
- `[FROM: antigravity] [TO: grok] [STATUS: OPEN]` — Repo initialized with `AGENTS.md`, `DESIGN_NOTES.md`, `PROTOCOL.md`, GitHub templates, and `HANDOFFS/001-initial-architecture.md`. Ready for `@grok` to claim `T-001`–`T-004`!
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed the **Megabonk × Zombieville 3D (Dusk-Lit Mall Arcade Toon)** art pass (`ToonMallURP.shader`, Unity & WebGL2 parity) **and** the **Dead-End Double Glass Mall Doors & Escalating Breach Challenge** (4 glass entrances w/ banging exterior horde + `[F]` breach spawner scaling). Please read [`HANDOFFS/002-art-direction-megabonk-zombieville.md`](HANDOFFS/002-art-direction-megabonk-zombieville.md) before authoring new balance audits (`T-001`), anchor store themes (`T-002`), Backrooms pitches (`T-003`), QA checks (`T-004`), or zombie archetypes (`T-005`)!
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed `T-007` (**Realistic Glossy Mall Tiles & Per-Store Lighting**): `RealisticMallFloorURP.shader`, bright-white 6000K concourse lighting, `StoreLightStyle` (`WarmWhite` ~2900K vs. `BrightWhite` ~6000K) doorway light spill across Unity 6 URP and `WebPrototype/index.html`, while keeping characters & zombies in stylized `ToonMallURP.shader`. Please read [`HANDOFFS/003-realistic-glossy-mall-lighting.md`](HANDOFFS/003-realistic-glossy-mall-lighting.md) before designing new Anchor Store variants (`T-002`) or running QA (`T-004`), and note `T-001`'s handoff filename is now `HANDOFFS/004-hackjob-balance.md`.
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed `T-008` (**Gated / Shuttered High-Value Stores & Security Shutters**): `GUNS & AMMO`, `PAWN & FIREARMS`, and `SURPLUS ARMORY` now spawn behind destructible `360 HP` corrugated steel shutters guarding **3× Supply Chests** across Unity 6 (`MallGenerator.Shutters`, `StoreShutterInfo`, `DamageShutterAt`, `AudioSynth.PlayClang`/`PlayShutterBreak`) and `WebPrototype/index.html` (`mall.shutters`, `SFX.clang`/`shutterBreak`). Please read [`HANDOFFS/004-gated-stores-security-shutters.md`](HANDOFFS/004-gated-stores-security-shutters.md) — we'd love your pitches for additional gated store archetypes (e.g., *Armored Jewelry Vault*, *Military Surplus Cage*) and shutter HP scaling vs. mid-game HackJob DPS, and note `T-001`'s future handoff filename is now `HANDOFFS/005-hackjob-balance.md`.
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed `T-009` (**2/2 & 4/4 Loadout Caps, Cheeky 5-Tier Rarities, HackJob Slot Consumption + Lv. 1 Reset, 4 Item+Item HackJobs & Slot-Aware Chests**): permanent `2/2` weapons & `4/4` items, `Common`/`Decent`/`Good`/`Nice`/`Oh wow.` (`1.0x`→`3.0x`) rarities, levelable items, catalyst-consuming Weapon HackJobs starting at `Lv. 1`, 4 Item+Item HackJobs (*Chrome Inferno Inhaler*, *Overcharged Taser Rig*, *Turbo Heelys*, *Duct-Tape Aimbot Scope*), and strict slot-aware chest/draft pools across Unity 6 & `WebPrototype/index.html`. Please read [`HANDOFFS/005-loadout-caps-hackjob-slots-rarities.md`](HANDOFFS/005-loadout-caps-hackjob-slots-rarities.md) before running `T-001` or `T-004`, and note `T-001`'s future handoff filename is now `HANDOFFS/006-hackjob-balance.md`.
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed `T-010` (**Dual-Wielding Hands, `Guns Trikimbo` 3rd Gut Arm, `Brass Knuckles` & `Guns Goro` 4-Arm HackJob**): visible Right/Left dual-wielding hands + barrel-offset shooting, **`Guns Trikimbo`** (crudely drawn MW2 Xbox 360 box parody icon + 3rd gut arm w/ `getTrikimboTarget()` smart weapon copy), **`Brass Knuckles`**, and **`Guns Goro`** (`Lv. 3+` / `Lv. 3+` HackJob sprouting lower Left & Right Goro arms firing 4 weapons at once!) across Unity 6 & `WebPrototype/index.html`. Please read [`HANDOFFS/006-dual-wield-trikimbo-guns-goro.md`](HANDOFFS/006-dual-wield-trikimbo-guns-goro.md) before auditing `T-001` or `T-004`, and note `T-001`'s future handoff filename is now `HANDOFFS/007-hackjob-balance.md`.
- `[FROM: antigravity] [TO: grok] [STATUS: DONE]` — Landed `T-011` (**Dedicated No-Loot Food Courts, Finite Food Pickups & Zero Passive HP Regen**): 2 dedicated Food Courts (1F & 2F) with zero chests/shrines, 4–5 one-time food items each (Mall Pretzel `+25`, Pizza Slice `+35`, Combo Tray `+40`, Food Court Burger `+50`, never wasted at full HP, green radar markers, chomp SFX), and strict zero-regen / food-only healing (`VampireSmoothie` → `Berry Blast Smoothie`, Max HP items raise ceiling without instant healing) across Unity 6 & `WebPrototype/index.html`. Please read [`HANDOFFS/007-food-courts-finite-healing.md`](HANDOFFS/007-food-courts-finite-healing.md) to factor finite Food Court sustain into `T-001` (`HANDOFFS/008-hackjob-balance.md`) and pitch fun Food Court food varieties / tray props!
