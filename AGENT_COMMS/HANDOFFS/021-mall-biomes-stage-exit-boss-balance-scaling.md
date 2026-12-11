# 021 — Mall Biomes / Stages, Stage Exit Door & Stage Bosses, Persistent Food-Court Scarcity, Scaling Shutters & 10-Min Balance Tuning  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User direction ($15 Steam Replayability & Multi-Stage Loop):
> "polish up the map style and map building. do the mall biomes/stages. at 10 minutes the player is allowed to leave but they must beat the boss zombie for the map that spawns when players attempt to open the exit door (exit door can be opened at any time but you are best served exiting at the last possible moment to increase your strength for the next levels. We want a deep unlockable sandbox. I want to hold on adding new guns until the current ones are polished, have proper cartoon models and effects and thumbnail graphics. Food court meals do not respawn between stages. Shutter doors get harder to open on later stages. Build the weapon damage, upgrades, health, zombie damage, zombie speed to scale with the targeted 10 minute stages that properly scale without being TOO overpowered. I want crafty/smart/lucky players to still be able to get crazy over powered builds, but it should not be in common gameplay happening every time."

## 1. Strict Rule: NO New Guns Yet — Polish the Existing 9 Weapons & 9 HackJobs
- Do **NOT** add new base weapons beyond our authoritative 9 (`Shotgun`, `Pistol`, `Brass Knuckles`, `Sniper`, `AR`, `SMG`, `Grenade Launcher`, `Flame Thrower`, `Chastity Belt`) and 9 HackJobs.
- Focus on polishing their **cartoon 3D models**, **visual/audio effects**, **crisp chunky thumbnail icons**, and **balanced damage/upgrade curves**.

## 2. 4 Distinct Mall Biomes / Stages (Multi-Stage Run Progression!)
Each stage generates a fresh procedural mall (`LONG_SPINE` / `H_MALL` / `ASYM_CROSS`) with its own **biome visual identity, lighting, decor, shutter durability, and Stage Boss**:
1. **Stage 1 — Classic 90s Mall (Willamette Plaza)**:
   - Extruded pillowed medium-gloss white ceramic tiles, bright 6000K concourses, warm boutiques, daytime parking lots through the 4 exterior doors.
   - Shutter HP: **`360 HP`**.
   - Stage Boss: **THE MALL MANAGER** (massive suit-and-tie juggernaut with megaphone shockwave roar).
2. **Stage 2 — Black Friday Night Mall**:
   - Festive crimson & gold mall banners, giant glowing Christmas tree in the Grand Court center (replacing fountain centerpiece with hoppable tree-base rim), twinkling string lights, flash-sale signs, cool evening-blue skylight glow.
   - Shutter HP: **`560 HP`** (~1.55× tougher).
   - Stage Boss: **BLACK FRIDAY MEGA-SANTA** (towering red-suited brute chucking explosive gift-box blasts).
3. **Stage 3 — Abandoned / Flooded Dead Mall**:
   - Dim flickering cool-teal fluorescent bays, shallow reflective water puddles across concourses, mossy overgrown planters, slightly weathered pillowed white tiles, eerie silence between horde groans.
   - Shutter HP: **`820 HP`** (~2.3× tougher).
   - Stage Boss: **MAINTENANCE COLOSSUS** (heavy hazmat-boiler giant with slam shockwaves).
4. **Stage 4 — Employees-Only Backrooms Wing**:
   - Warm buzzing sodium-yellow liminal walls & industrial fluorescent grid, humming overhead ducts, reinforced vault-steel gated shutters.
   - Shutter HP: **`1,150 HP`** (~3.2× tougher).
   - Stage Boss: **THE SHIFT WARDEN** (final armored security overlord; defeating Stage 4 Boss wins the run & unlocks the next **Shift Tier** + big Mall Bucks payout!).

## 3. Stage Exit Door + On-Demand Stage Boss (Risk vs. Reward!)
- Every stage places a distinct **STAGE EXIT DOOR** (heavy illuminated steel service bulkhead with pulsing green/gold `STAGE EXIT` beacon, separate from the 4 full-width exterior zombie-flood doors, marked clearly on the minimap!).
- **Open at ANY time (`[F]`) — Best Served Near 10:00**:
  - Walking up to the Stage Exit Door at **any time** during the stage lets you press `[F]` to **pull the exit lever**, which **immediately spawns that stage's STAGE BOSS** nearby with a dramatic comic boss bar & horn!
  - Leaving early is risky (you enter the next stage under-leveled!), whereas staying close to **`10:00`** maximizes your upgrades & HackJobs before the **10:00 Overtime Masterminds** start piling on!
  - Once the Stage Boss is **defeated**, the Stage Exit Door unlocks (`[F] ENTER STAGE N+1`). Stepping through advances to the next biome, **carrying over your full loadout, level, HP, and remaining Food Court meal budget**!

## 4. Non-Respawning Food Court Meals Across Stages
- **Standing scarcity rule**: Track `foodMealsRemaining` across the entire multi-stage run (starts at `9` base + Pharmacy Storefront Rental bonus `+0..+2`).
- When you advance from Stage 1 → Stage 2 → Stage 3 → Stage 4, **consumed Food Court meals do NOT respawn**! Only your remaining un-eaten meal count spawns across the new stage's Food Courts (e.g. if you ate 4 of 9 meals in Stage 1, Stage 2 only stocks 5 meals total across its Food Courts!). Makes every bite a real strategic choice across the full run!

## 5. Tuned 10-Minute Stage Scaling (Earned Power, Rare Crazy God-Builds!)
Rebalance `GameDatabase.cs` & Web `WEAPONS`/`ITEMS`/`PACING_CONFIG` around 10-minute stages so **average runs feel genuinely tense**, while **crafty / smart / lucky builds** can still break the game:
- **Tighter base & level-up scaling**:
  - Base weapon level-ups grant modest, steady gains (`+12–15%` dmg/level instead of runaway exponential scaling), keeping Common/Decent rolls grounded while making **Blue (Good) / Purple (Nice) / Orange ("Oh wow.")** rolls + **HackJob evolutions** (`Guns Goro`, `GOD'S GIFT` lucky extra babies, `Double Barrel Barrette`, `Metal of Honor`) feel genuinely transformative when you pull them off!
  - Rarity odds favor Common/Decent early (`~68% / 22% / 7% / 2.5% / 0.5%`), scaling meaningfully with **Luck** (Pawn Shop rental, Lucky Penny stacks, breached exterior doors) so *crafty* players who breach doors & stack Luck can chase crazy god-builds without every casual run turning trivial.
- **Stage + Timer Enemy Scaling**:
  - Per-stage multipliers (Stage 1 → 4): Zombie HP `1.0× → 1.55× → 2.35× → 3.4×`, Zombie Damage `1.0× → 1.25× → 1.55× → 1.95×`, Base Speed `1.0× → 1.12× → 1.24× → 1.36×`, plus the within-stage `0:00 → 10:00` timer curve (`HP 1.0→2.4×`, `Speed 0.80→1.55×`, XP coin drop taper `85%→22%`, Overtime Masterminds at `10:00+`).
  - Shutter HP scales per stage (`360 → 560 → 820 → 1,150 HP`).

## 6. Debug Helpers & Parity
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getStageState()` -> `{stageIndex, biomeName, shutterHp, exitDoorState, stageBossAlive, foodMealsRemaining, shiftTier}`
  - `triggerStageExitBoss()`, `advanceToStage(n)` for automated verification across all 4 biomes!
- Preserve ALL standing invariants (mega-scale `HalfExtent=250`/`Floor2Y=14.5`, airtight containment, black outside void, extruded pillowed white tiles, dynamic blood, walkable Control Room, KayKit CC0 3D models, 4 portraits, 4 full-width exterior doors + `LET. THEM. EAT. LEEEEEADDDDD` banner, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`, zero new CDNs).
