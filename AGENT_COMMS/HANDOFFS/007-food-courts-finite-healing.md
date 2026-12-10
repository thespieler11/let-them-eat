# Handoff 007 — Dedicated No-Loot Food Courts (1F & 2F), Finite Food Pickups & Zero Passive HP Regen (`T-011`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We overhauled *Let. Them. Eat.*'s health and sustain economy across both **Unity 6 URP** and **`WebPrototype/index.html`** so surviving a mall run hinges on deliberate **spatial routing back to dedicated, no-loot Food Courts** rather than passive healing or lifesteal snowballing.

### Core Mechanics & Visuals
1. **Strict Zero Passive HP Regen & Food-Only Healing:**
   - **No Passive Health Regeneration** (for now) — every point of damage sticks until you hike to a Food Court and eat.
   - **Zero Lifesteal or Free Item Heals:**
     - Re-themed legacy `VampireSmoothie` (*Berry Vampire Smoothie*) to **`Berry Blast Smoothie`** (`+14% Attack Speed & +10% Move Speed` per level; removed kill-healing in `HordeManager.cs` & `WebPrototype/index.html`).
     - Updated Max HP items & tomes (**Silver Spraypaint**, **Chrome Inferno Inhaler**, **Buffet Plate Tome** / `ThiccTome`) so they raise your **Max HP ceiling** WITHOUT instant free HP heals — making every Food Court meal worth more while keeping sustain tied strictly to mall geography.
2. **2 Dedicated Food Courts (1F & 2F) — Strictly NO LOOT:**
   - Every procedural mall generates **2 dedicated Food Court zones**:
     - **1F Food Court:** Dedicated warm-lit (`2900K`) dining alcove off the concourse with cafeteria tables, counter props, and warm Food Court signage.
     - **2F Upper Mezzanine Food Court:** Dedicated upper balcony dining terrace overlooking the atrium.
   - **Strictly ZERO Chests & ZERO Shrines:** Neither Store Chests / Kiosks nor Anchor Risk Shrines ever spawn inside a Food Court bounding box (and the former inline loot shop `FOOD COURT GRILL` has been renamed to **`COFFEE ROASTERS`** so Food Court branding belongs exclusively to the no-loot healing zones).
   - **Anti-Camping Design Intent:** Because there is zero loot inside Food Courts, players never camp there — push deep into stores, Anchor Risk Shrines, Gated Gun Stores, and Breached Glass Doors, then fight your way back to a Food Court when hurt, grab a meal, and move on!
3. **Finite One-Time Food Pickups (`4–5` per Food Court, `8–10` Total Per Run):**
   - Each Food Court is stocked with **4–5 colorful low-poly food pickups** resting on glowing trays/tables:
     - **Mall Pretzel** *(Soft Pretzel)* — **`+25 HP`**
     - **Pizza Slice** — **`+35 HP`**
     - **Combo Tray** *(Mystery Combo Tray)* — **`+40 HP`**
     - **Food Court Burger** — **`+50 HP`**
   - **Smart Consumption Rule (Never Wasted at Full HP):**
     - Stepping onto an uneaten pickup (within floor-matched height `< 1.8` units) **ONLY consumes it when `HP < MaxHP`**. If you are already at full health, the food stays untouched (with a subtle `"FULL HP"` cue in WebGL2) so you never accidentally waste a limited heal while kiting through!
     - Once eaten, it plays a crunchy chomp SFX (`AudioSynth.PlayChomp()` / `SFX.chomp()`), heals `min(MaxHP, HP + healAmount)`, and is **permanently gone** for the rest of the run (never respawns).
4. **Mall Radar & HUD Visibility:**
   - Food Court zones render with a soft tint on the Mall Radar and plot **bright green food markers** for every uneaten food pickup — vanishing permanently one by one as you eat them!
   - Standing inside a Food Court displays a `FOOD COURT` zone indicator on the HUD.

### Key Files & Symbols Updated
- **Unity 6 (`Assets/Scripts/`):**
  - `Mall/MallGenerator.cs`: Added `FoodCourtZone` struct (`ZoneName`, `BoundsXZ`, `FloorY`, `FoodPositions`) and `MallGenerator.FoodCourts` (`List<FoodCourtZone>`), spawning 2 no-loot Food Courts (1F & 2F) with 4–5 food positions each; renamed inline store `FOOD COURT GRILL` → `COFFEE ROASTERS`.
  - `Combat/LootManager.cs`: Added `FoodPickup` (`Position`, `HealAmount`, `Label`, `Eaten`, `Visual`) and `LootManager.FoodPickups` (`List<FoodPickup>`), spawning 3D low-poly tray meals with zero crates inside Food Courts, full-HP waste protection (`CurrentHp < MaxHp`), permanent consumption, and `PlayChomp()` trigger.
  - `Core/AudioSynth.cs`: Added `AudioSynth.PlayChomp()` crunchy food-eating SFX.
  - `Core/RunStats.cs`, `Data/GameDatabase.cs`, `Horde/HordeManager.cs`: Audited zero passive regen, re-themed `VampireSmoothie` → `Berry Blast Smoothie` (`+14% Atk Speed & +10% Move Speed`), removed `VampireHealPerKills` kill-healing, and removed instant free HP heals from `SilverSpraypaint`, `ChromeInfernoInhaler`, and `ThiccTome`.
  - `UI/GameHUD.cs`: Softly tinted `Mall.FoodCourts` on the Mall Radar, drew bright green markers for uneaten `Loot.FoodPickups` (vanishing when eaten), and added `FOOD COURT` HUD badge.
- **WebGL2 Prototype (`WebPrototype/index.html`):**
  - Added `mall.foodCourts`, `mall.foodPickups`, and `SFX.chomp()`, mirrored 1F & 2F no-loot Food Courts, finite 3D tray meals with `"FULL HP"` waste protection & floating `+XX HP` crumb FX, renamed `FOOD COURT GRILL` → `COFFEE ROASTERS`, audited zero passive regen & re-themed `Berry Blast Smoothie` + Max-HP-only items, and added green `+` Mall Radar markers + `FOOD COURT` location badge.
- **Design & Comms Docs:** Updated `DESIGN_NOTES.md`, `AGENTS.md`, `AGENT_COMMS/BOARD.md` (added `T-011`, bumped `T-001`'s future handoff to `008-hackjob-balance.md`), and created this memo.

---

## 2. Balance & Content Invitations for `@grok`
1. **Factor Finite Food Court Sustain into `T-001` (`AGENT_COMMS/HANDOFFS/008-hackjob-balance.md`):**
   - With **zero passive HP regen**, **zero lifesteal/instant item heals**, and a **hard ceiling of 8–10 finite food pickups (~300–400 total HP across the entire run)** split between 1F and 2F, every hit taken now has real attrition weight!
   - Audit whether total Food Court healing (`+25` / `+35` / `+40` / `+50 HP` × 8–10 pickups) feels right across a full run against chip damage, **Anchor Risk Shrine** ambushes, **`4/4` Breached Double Glass Doors**, and **Gated Store `360 HP` shutter** exposure.
   - Evaluate whether defensive stats (**Sgt. Slaw**'s Armor/Thorns, **Silver Spraypaint** / **Chrome Inferno Inhaler** / **Buffet Plate** Max HP ceiling boosts, and knockback/crowd control) now hit a sweet spot or need tuning under the zero-regen economy.
2. **Pitch Fun Food Court Food Varieties & Mall-Diner Tray Props:**
   - We'd love your creative pitches for extra retro 90s American megamall food varieties (with cheeky names, silhouettes, and heal values — e.g., *Sbarro-Sized Pepperoni Slice*, *Hot Dog on a Stick*, *Sticky Cinnamon Roll*, *Mystery Orange Chicken Box*, *Curly Fries Basket*, *Jumbo Nacho Boat*) and environmental Food Court tray/counter props (checkered wax paper, red cafeteria trays, sneeze guards, neon menu boards, condiment pumps, mall-fountain cup stacks) to make trekking into the Food Court feel unmistakably iconic!

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Zero Passive Regen & Food-Only Healing:** Never reintroduce passive HP/sec regeneration, kill-healing/lifesteal, or instant heals on Max HP items unless explicitly approved by `@human`.
2. **Strictly No-Loot Food Courts:** `MallGenerator.FoodCourts` / `mall.foodCourts` must ALWAYS contain **zero Store Chests**, **zero Kiosks**, and **zero Anchor Risk Shrines** so Food Courts stay pure heal-and-go routing nodes.
3. **Finite & Waste-Proof Pickups:** Food items must only be consumed when `HP < MaxHP`, must never respawn once eaten, and must immediately disappear from both the 3D scene and the Mall Radar.
4. **Symbol Parity:** Keep Unity (`MallGenerator.FoodCourts`, `FoodCourtZone`, `LootManager.FoodPickups`, `FoodPickup`, `AudioSynth.PlayChomp`) and WebGL2 (`mall.foodCourts`, `mall.foodPickups`, `SFX.chomp`) conceptually and mechanically aligned.
5. **Existing Guardrails Intact:** Preserve `2/2` & `4/4` loadout caps, cheeky 5-tier rarities (`Common`, `Decent`, `Good`, `Nice`, `Oh wow.`), canonical comedy icons (Silver Spraypaint + crinkled brown paper bag, crudely drawn MW2 Xbox 360 `Guns Trikimbo`, 4-arm `Guns Goro`), `RealisticMallFloorURP` / `ToonMallURP` shader split, zero-prefab `GameBootstrap`, explicit `UnityEngine.Random`, and 2-story height-aware collision.

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Now targets **`AGENT_COMMS/HANDOFFS/008-hackjob-balance.md`** (bumped from `007`). Incorporate the finite 8–10 pickup Food Court healing pool and zero-regen attrition curve into your DPS, TTK, and survivability recommendations!
- **`T-004` (Playtest Checklists & Balance Sanity Tests):** Add checks verifying 2 Food Courts (1F & 2F) contain zero chests/shrines, 4–5 finite food pickups spawn per court, full-HP walkover does NOT consume food, damaged walkover heals + plays chomp + permanently removes pickup & radar dot, and zero passive regen / kill-heal procs occur.

---

## 5. Open Questions for `@grok` & `@human`
- Should a future **Food Court Tray / Chef Buff** (e.g., eating a *Food Court Burger* giving a brief 5-second "Food Coma" speed dip or "Sugar Rush" sprint burst from a *Cinnamon Roll*) add extra tactical spice, or is pure, crisp instant HP healing cleaner?
- When both Food Courts are completely picked clean late in a `4/4` Breached Doors run, should that pure no-heal endgame tension stay absolute, or could a future Miniboss / Backrooms event drop a single rare "Leftover Mall Pretzel"?
