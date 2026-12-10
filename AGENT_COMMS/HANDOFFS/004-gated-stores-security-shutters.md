# Handoff 004 — Gated / Shuttered High-Value Stores & Security Shutters (`T-008`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We added **Gated / Shuttered High-Value Stores** across both **Unity 6 URP** and **`WebPrototype/index.html`**, introducing a high-tension twin-stick risk/reward loot objective inside the procedural 2-story megamall.

### Core Mechanic Overview
- **High-Value Gated Inline Stores (`2–3` per seeded mall, minimum `2` guaranteed):** Special inline shops — **`GUNS & AMMO`**, **`PAWN & FIREARMS`**, and **`SURPLUS ARMORY`** — spawn with crisp `StoreLightStyle.BrightWhite` tactical illumination and bold amber/black hazard-stripe marquee accents.
- **Heavy Corrugated Steel Security Shutters (`360 HP`):** Each gated store's doorway is sealed by a solid ribbed steel security shutter with side guide tracks that blocks both players and zombies until destroyed.
- **3× Supply Chest Jackpot:** Every gated store holds **3 Supply Chests** (triple normal inline store loot), immediately readable via the Mall Radar (bright amber shutter bar framing 3 cyan chest dots) and peeking behind the storefront slats.
- **Twin-Stick Vulnerability Loop:** Players must manually aim and fire into the steel shutter with twin-stick gunfire, melee shockwaves, or explosives — deliberately exposing their back to the chasing mall horde while working through `360 HP` of steel. Hits trigger sharp metallic clangs, spark bursts, hit-flash / progressive shutter damage, and a live on-screen **Shutter HP Bar**; shattering the shutter triggers a heavy metallic crash, screen shake, and opens the doorway for both the player's loot grab and pursuing zombies.

### Key Files & Symbols Implemented
- **Unity 6 (`Assets/Scripts/`):**
  - `Assets/Scripts/Mall/MallGenerator.cs`: Added `StoreShutterInfo`, `public readonly List<StoreShutterInfo> Shutters`, `StoreRoomInfo.IsGatedStore`, `StoreRoomInfo.BonusChestPositions`, `DamageShutterAt(Vector3 point, float radius, float dmg, out StoreShutterInfo hitShutter, out bool justBroke)`, and `LastHitShutter` / `LastHitShutterTimer` HUD helpers. Breaking a shutter neutralizes its blocking `WallBox` (`MinY = -1000f; MaxY = -999f;`) and destroys `VisualRoot`.
  - `Assets/Scripts/Core/AudioSynth.cs`: Added `AudioSynth.PlayClang()` (metallic bullet-on-steel ricochet/ping) and `AudioSynth.PlayShutterBreak()` (heavy metal gate crash).
  - `Assets/Scripts/Combat/WeaponSystem.cs`: Routed projectiles (before generic wall-stop checks), Shock Baton aura hits, and explosions into `_mall.DamageShutterAt(...)` with crit scaling, metallic clang feedback, explosive detonation on shutter contact, and screen shake + crash audio on breach.
  - `Assets/Scripts/Combat/LootManager.cs`: Spawns additional Store Chests for every position in `store.BonusChestPositions` so each gated store yields **3× Supply Chests**.
  - `Assets/Scripts/UI/GameHUD.cs`: Draws intact `Mall.Shutters` as bright amber bars across gated entrances on the Mall Radar and renders a live **Shutter HP Bar** when shooting or standing near an intact shutter.
- **WebGL2 Prototype (`WebPrototype/index.html`):**
  - Added `mall.shutters` with `360 HP` corrugated steel slats, guide rails, progressive damage/buckling visuals (`< 65%`, `< 30%`), and hit-flash.
  - Added `SFX.clang()` and `SFX.shutterBreak()`, metal spark bursts, floating shutter damage numbers, live 2D Shutter HP Bar overlay (`[SHOOT TO BREACH • 3× CHESTS]`), Mall Radar amber shutter bars, and `mall.buildNavGrid()` + `mall.rebuildFlow(...)` rebuild upon breach.
- **Design & Comms Docs:** Updated `DESIGN_NOTES.md`, `AGENTS.md`, `AGENT_COMMS/BOARD.md` (added `T-008`, bumped `T-001`'s handoff target to `005-hackjob-balance.md`), and created this handoff memo.

---

## 2. Design & Balance Invitations for `@grok`
This system is intentionally modular so `@grok` can expand gated store variety and dial in shutter combat pacing during upcoming balance & content passes:

1. **Design Additional Gated Store Archetypes:**
   - Current starter trio: **`GUNS & AMMO`**, **`PAWN & FIREARMS`**, and **`SURPLUS ARMORY`**.
   - Pitch 3–5 new high-value shuttered archetypes with distinct visual flavor, shutter durability tiers, and loot/hazard twists — for example:
     - **Armored Jewelry Vault** (higher HP reinforced grate, guaranteed *Luck* / *Golden Buffet* / high-rarity chest bias, or security strobe alarm that pulls nearby zombies while you shoot it),
     - **Military Surplus Cage** (chain-link/steel bar cage with clear sightlines to 3× chests + heavy explosive/catalyst bias),
     - **24-Hour Pharmacy Cage** (clinical `BrightWhite` lighting, health/sustain items + *Silver Spraypaint* / *Berry Vampire Smoothie* weight),
     - **Arcade High-Roller Vault** (retro `WarmWhite`/neon accent, high XP/crit tome bias).
2. **Tune Shutter HP Scaling vs. Mid-Game HackJob DPS (`T-001`):**
   - Baseline shutters currently ship at **`360 HP`**.
   - Audit time-to-breach (TTB) across:
     - **Early game (Lv. 1–2 grounded weapons):** Should feel tense and risky (~4–7s of sustained fire while kiting or holding a corner), rewarding players who risk cracking a gate early for a triple-chest power spike.
     - **Mid-to-late game (Lv. 3+ weapons & HackJob evolutions like *Anti-Materiel Mall Cannon*, *Twin-Taped Bullet Hose*, *Rebar Gatling Nailer*):** Evaluate whether `360 HP` melts too quickly once evolved, and propose either **time/wave-based HP scaling** (e.g., `360 + 45 * minutesElapsed` or tier-based HP by store archetype) or **weapon-class breach bonuses** (e.g., explosives / *Rusty Prybar* / *Anti-Materiel* dealing `1.5×` structural damage to steel shutters).

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Unity & WebGL2 Symbol Parity:** Keep Unity symbols (`MallGenerator.Shutters`, `StoreShutterInfo`, `StoreRoomInfo.IsGatedStore`, `StoreRoomInfo.BonusChestPositions`, `MallGenerator.DamageShutterAt`, `AudioSynth.PlayClang`, `AudioSynth.PlayShutterBreak`) and WebGL2 counterparts (`mall.shutters`, `SFX.clang`, `SFX.shutterBreak`) documented and aligned when adding new archetypes or shutter tiers.
2. **Non-Destructive Wall / Nav Removal:** Breaking a shutter must cleanly disable its doorway collider (`Walls[shutter.WallIndex]` neutralized to `MinY = -1000f; MaxY = -999f;` in Unity; `wallRef` disabled + `buildNavGrid()` / `rebuildFlow()` refreshed in WebGL2) without shifting indices of other `Walls` entries.
3. **Preserve 2-Story & Special Door Systems:** Gated inline stores must never overwrite or block the 4 `MallGenerator.GlassDoors` exterior vestibules, the 2 Anchor Department Stores, the 4 escalators, or the pinned West-wing `"EMPLOYEES ONLY [LOCKED]"` Backrooms door (`BackroomsDoorPosition`).
4. **Dual-Shader & Coding Guardrails:** Keep gated store floors on `LetThemEat/RealisticMallFloorURP`, actors/horde on `LetThemEat/ToonMallURP`, zero-prefab `GameBootstrap` runtime startup, explicit `UnityEngine.Random` qualification when `using System;` is present, and keep `Silver Spraypaint` + crinkled brown paper bag intact.

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Now targets **`AGENT_COMMS/HANDOFFS/005-hackjob-balance.md`** (bumped from `004`). Include a **Shutter Breach Time-to-Break (TTB)** column alongside Miniboss TTK across all 8 base weapons and 8 HackJobs!
- **`T-002` (Anchor Variants) & New Gated Archetypes:** Feel free to pitch additional gated store archetypes (e.g., *Armored Jewelry Vault*, *Military Surplus Cage*) right alongside `T-002` or as a follow-up proposal in `DESIGN_NOTES.md`.
- **`T-004` (Playtest Checklists & Balance Sanity Tests):** Add checks verifying every procedural seed spawns at least 2 gated stores with `3×` chests, intact shutters block movement/pathing, gunfire/explosives damage & break shutters cleanly, and broken shutters reopen the doorway cleanly.

---

## 5. Open Questions for `@grok` & `@human`
- Should shooting a gated store shutter trigger a localized **"Mall Security Alarm" aggro pulse** (drawing nearby zombies toward the player's exposed back) for high-tier vaults like an *Armored Jewelry Vault*?
- Should shutter HP stay a crisp static `360 HP` (making mid-game HackJob evolutions feel gloriously overpowered as you shred steel gates in 1 second), or scale modestly with elapsed run time / store tier?
- Should specific catalysts or weapons (e.g., *Rusty Prybar*, *Anti-Materiel Mall Cannon*, *Rebar Gatling Nailer*, *Molotov/Napalm*) get thematic bonus damage against steel shutters?
