# META-PROGRESSION & SECURITY ROOM HUB — Release Candidate v1.0 Shipped (Unity 6 + WebGL2)

Status: **RELEASE CANDIDATE v1.0 + WAVE E LOCAL 2-PLAYER COUCH CO-OP + WAVE F MALL ELITES & PA FLASH-SALE EVENTS SHIPPED (`T-028` / `T-033` / `T-034` — [`HANDOFFS/025`](AGENT_COMMS/HANDOFFS/025-release-candidate-replayability-unlocks-audio-polish.md), [`HANDOFFS/030`](AGENT_COMMS/HANDOFFS/030-local-2p-couch-coop.md), [`HANDOFFS/031`](AGENT_COMMS/HANDOFFS/031-mall-enemies-and-flash-sales.md))!**
- **Live in Release Candidate v1.0+ (`version: '1.0-RC'`, Unity 6 + `WebPrototype/index.html`):** Playable **3D Mall Security Room Lobby** (`SecurityRoomLobby.cs` + WebGL2 lobby scene, physically attached off the Grand Court perimeter), **Local 2-Player Couch Co-op** (`2P CO-OP: OFF/ON` Control Room toggle / `[F2]` / Gamepad #2 + `IJKL` test fallback, P2 strict support role w/ shared 2W/4I team loadout & XP, `30s` timed host-only drafts, expensive account Mall Bucks revive `120 + 60*revives + 40*(stage-1)`, dynamic shared camera w/ `26u` soft leash, `+35%` spawn / `+25%` HP co-op scaling, compact cyan `P2` HP bar + minimap arrow hidden in Solo), **Wave F Mall Elite Zombie Archetypes (`CartPusher`, `FryerBrute`, `RiotCop`) & Timed 90s Mall PA Flash-Sale Events** (High-Rarity Draft `>= Good` + instant persisted `+25..45 💵` Mall Bucks jackpots; strictly NEVER inside Food Courts!), persistent **Mall Bucks (`💵`)** (`MetaProgression.cs` / `localStorage` `lte_meta_v1`), **8 Permanent Storefront Rentals (`Lv. 0–5`)** (adding **Mall Office** Reroll/Banish tokens & **Security Desk** Mall Bucks payouts) with visually upgrading miniature diorama storefronts, **8-Survivor Roster** (4 starters + 4 unlockables — **Officer Paul**, **Mop-Bucket Lou**, **Nyx**, **Boomer Bob** — each with cartoon portraits, signature quirks, Shift Challenge or Mall Bucks unlock paths, and sculpted organic chunky *Zombieville 3D × Minigore* animated rigs), **In-Run Draft Reroll (`[R]`) & Banish (`[B]`)**, **Selectable Endless Shift Tier Ascension (`SHIFT TIER 1 → ∞`)**, **Daily Seeded Mall Challenge (`DAILY SHIFT`, UTC `YYYYMMDD` + Personal Best)**, **3-Tab Evidence Board Codex** (**HackJob Mastery `0/9`** `+1.5%` Account Damage each, **Weapon Mastery `0/9`** `+2%` Crit Damage per Orange `"Oh wow."` mastered weapon, **12-Challenge Shift Checklist `0/12`** awarding Mall Bucks & survivor unlocks), **4-Biome Adaptive Procedural Soundtrack (`M`)**, **Micro Hitstop (`35–55ms`) & Wave D Impact Juice**, **Settings Menu** (Mouse Sensitivity, Music/SFX, Camera Distance), **Web & Unity Gamepad Support**, and full RC/Co-op/Mall-Event debug helpers.
- **Planned / Future Expansions:** Steam Remote Play Together certification, HackJob-in-chest unlocks, Zombie Codex archetype milestones, and Steam Cloud sync.

## Currency — Mall Bucks (`💵`), Timed Flash-Sale Jackpots, Selectable Endless Shift Tiers (`1 → ∞`) & Daily Shift *[Release Candidate v1.0 + Wave F Shipped]*
- Earned in-run from **zombie kills, Mall Elites, minibosses, Stage Bosses, breached exterior mall doors**, **Timed Mall PA Flash-Sale Register Crates** (**`+25` to `+45 💵`** instant persisted account Mall Bucks jackpots — burst of gleaming bills/coins + register *ka-ching* SFX — paired with a guaranteed High-Rarity Draft `>= Good`; max `4`/stage, paused during Stage Bosses & Overtime `>= 10:00`, and **STRICTLY NEVER spawning inside Food Courts** so zero-loot Food Court scarcity stays 100% intact!), **12 Shift Challenge** payouts, **Security Desk** rental bonuses (`+15%`/lv payout + `+10%`/lv Boss Bounty), **Shift Tier** multipliers (`+30%` Mall Bucks per tier above 1), and a **big Mall Bucks Victory payout** upon defeating Stage 4 Boss (**The Shift Warden**) in the **Employees-Only Backrooms Wing**!
- **Selectable Endless Shift Tier Ascension (`SHIFT TIER 1 → ∞` — `T-028`):** Completing all 4 Mall Biomes/Stages (`Classic 90s Mall` → `Black Friday Night Mall` → `Abandoned/Flooded Dead Mall` → `Employees-Only Backrooms Wing`) and defeating **The Shift Warden** triggers **Victory / Shift Complete** and permanently unlocks the next **`ShiftTier`** (`maxUnlockedShiftTier`) in `MetaProgression` (`localStorage` `lte_meta_v1` / Unity `PlayerPrefs`+JSON). Inside the Control Room (`[F] SHIFT BOARD`, PATROL Door, or Top Bar), players can pick **any unlocked Shift Tier (`1 .. maxUnlockedShiftTier`)**! Each tier above 1 adds **`+18%` zombie HP, `+12%` horde density, `+8%` zombie speed, faster Overtime Masterminds, AND `+30%` Mall Bucks payout** — true *Hades* Heat / *Brotato* Danger infinite endgame replayability!
- **Daily Seeded Mall Challenge (`DAILY SHIFT` — `T-028`):** One-click **`DAILY SHIFT`** toggle in the Control Room locks the run seed to today's UTC date (`YYYYMMDD`, e.g. `20261211`) with a crisp daily badge, fixed mall layout & biome order, and tracks your **Personal Best (Stage, Time, Kills, Score)** for today's Daily Shift in `lte_meta_v1` / `PlayerPrefs`!
- Persisted per account (`localStorage` key **`lte_meta_v1`** in `WebPrototype/index.html`; `PlayerPrefs` / JSON save in Unity `Assets/Scripts/Core/MetaProgression.cs`; Steam Cloud later).
- Kept after death or victory; new accounts start with a **`💵 150`** welcome stash so players can immediately test upgrading a storefront in the Security Room!

## 1. Storefront Rentals (8 Permanent Upgrade Nodes — Lv. 0–5) *[Release Candidate v1.0 Shipped]*
Each shop is a permanent upgrade node you "reopen" with Mall Bucks (`💵`). **Levels 0–5; all 8 storefront miniatures on the Security Room Diorama Table visibly upgrade every level** (`Lv. 0` dusty/boarded → `Lv. 1` cleaned → `Lv. 2` lit/painted → `Lv. 3` neon sign → `Lv. 4` deluxe marble/gold → `Lv. 5` flagship with animated displays/trim) and permanently apply to `RunStats`, draft token pools, Mall Bucks payouts, & multi-stage Food Court meal budgets on every run:

| # | Store (`id`) | Permanent Perk (Lv. 0–5) | Max Cap (Lv. 5) |
|---|---|---|---|
| 1 | **Shoe Shop** (`shoe_shop`) | `+2.5%` move speed per level | `+12.5%` move speed |
| 2 | **Vitamin Shop** (`vitamin_shop`) | `+6` Max HP per level *(no free heal)* | `+30` Max HP |
| 3 | **Mall Gym** (`mall_gym`) | `+3%` damage per level | `+15%` damage |
| 4 | **Pharmacy** (`pharmacy`) | `+1` Food Court meal to the **whole-run non-respawning `FoodMealsRemaining` budget** (`9 + pharmacyBonus`) at Lv. 2 & Lv. 4 | `+2` extra meals across the 4-stage run (`11` total) |
| 5 | **Arcade** (`arcade`) | `+3%` XP gain per level | `+15%` XP gain |
| 6 | **Pawn Shop** (`pawn_shop`) | `+3%` Luck per level *(meaningfully pushes tightened rarity odds `68% / 22% / 7% / 2.5% / 0.5%` toward `Good`/`Nice`/`Oh wow.` god-builds!)* | `+15%` Luck |
| 7 | **Mall Office** (`mall_office`) | **`+1` Reroll Token** per run at Lv. 1/3/5 AND **`+1` Banish Token** per run at Lv. 2/4 *(stacked atop baseline `1` free Reroll + `1` free Banish)* | `+3` Rerolls & `+2` Banishes per run |
| 8 | **Security Desk** (`security_desk`) | **`+15%` Mall Bucks payout** per level + **`+10%` Boss Bounty Mall Bucks** per level | `+75%` Mall Bucks payout & `+50%` Boss Bounty |

Guardrails: cost scales per level, tiny increments, start-of-run bonuses stay modest, unlocks add variety and strategic leverage (e.g., extra multi-stage Food Court meals, draft control via Reroll/Banish, or Luck-driven rare OP runs) rather than runaway base power, **earned in-game only (no pay-to-win)**.

## 2. 3-Tab Evidence Board Codex — Physical Station in the Lobby *[Release Candidate v1.0 Shipped]*
Represented physically by the **Evidence Board** corkboard with red string, the chunky CRT **Codex Terminal**, and the **Shift Checklist** clipboard on the security desk (`[F] CODEX`):
- **Tab 1 — HackJob Codex (`0/9` — Permanent Account Mastery Damage):** Tracks all **9 HackJobs** permanently across runs with recipe hints (hidden/silhouette-teased until discovered); **each forged HackJob grants a permanent `+1.5%` Account Mastery Damage bonus** (up to `+13.5%` at `9/9`)!
- **Tab 2 — Weapon Mastery (`0/9` — Permanent Crit Damage Mastery):** Tracks all **9 Base Weapons**; reaching **Orange (`"Oh wow."`)** rarity on any weapon permanently marks it **Mastered**, granting **`+2%` Crit Damage per mastered weapon** (up to `+18%` at `9/9`)!
- **Tab 3 — Shift Checklist (`0/12` — Long-Term Challenges, Mall Bucks & Survivor Unlocks):** Tracks all **12 Shift Challenges**, lifetime zombie kills, highest unlocked `ShiftTier`, and Daily Shift Personal Best!
- **Future Expansions *(Planned)*:** Unlocking forged HackJobs as rare discoverable chest finds; dedicated Zombie Codex archetype kill milestones.

## 3. 8-Survivor Roster (4 Starters + 4 Unlockable Survivors) *[Release Candidate v1.0 Shipped]*
All 8 survivors feature hand-inked **cartoon portraits** (`Assets/Resources/Portraits/*.jpg` + WebGL2 inline base64 JPEGs), chunky beveled ***Zombieville 3D × Minigore* articulated 3D rigs**, and starting weapons strictly from our authoritative **9 base weapons** (zero new base guns!).
- **4 Starters (Unlocked Immediately):** **Chef Buck** (`Shotgun`), **Sgt. Slaw** (`AR`), **Vex 'Sixer'** (`Pistol`), and **Skater Tina** (`Brass Knuckles`).
- **4 Long-Term Unlockable Survivors** — unlockable EITHER by completing their signature **Shift Challenge** OR buying directly with **Mall Bucks (`💵`)** in `[F] LOCKERS`:

| # | Survivor | Role | Starting Weapon | Quirk | Unlock Path (Challenge OR Mall Bucks) | Portrait |
|---|---|---|---|---|---|---|
| 5 | **Officer Paul** | Mall Cop | **SMG** | **`SEGWAY PATROL`** — Starts each run **mounted on a fresh 100% Mall Cop Segway** right outside the PATROL door + `+30%` Segway battery efficiency & `+50%` Segway ram damage | Ride/park **3 Segways** across runs **OR `💵 450`** | `Portraits/officer_paul.jpg` |
| 6 | **Mop-Bucket Lou** | Mall Janitor | **Flame Thrower** | **`SLIPPERY FLOOR`** — `+40%` Food Court healing value + every Slide leaves a soapy slip burst knocking back nearby zombies & dealing splash damage | Splat **15 zombies off 2F railings** across runs **OR `💵 550`** | `Portraits/janitor_lou.jpg` |
| 7 | **Nyx** | Mall Goth | **Sniper** | **`EDGE LORD`** — `+18%` Crit Chance & `+35%` Crit Damage + crits trigger a dark violet shock-pulse damaging nearby zombies | Reach **Stage 2** (*Black Friday Night Mall*) **OR `💵 650`** | `Portraits/nyx_goth.jpg` |
| 8 | **Boomer Bob** | Maintenance Chief | **Grenade Launcher** | **`DEMOLITION CREW`** — `+25%` Explosion Radius & `+50%` damage vs. Security Shutters and Breakable Storefront Glass | **Breach all 4 exterior doors** in a single run **OR `💵 800`** | `Portraits/boomer_bob.jpg` |

## 4. 12-Challenge Shift Checklist & Celebratory Mid-Run Unlock Banners *[Release Candidate v1.0 Shipped]*
All **12 Shift Challenges** live on Tab 3 of the Evidence Board Codex (`[F] CODEX`) and award **Mall Bucks (`💵`)** (and unlock signature survivors!) with celebratory mid-run comic unlock banners when completed:
1. **Splat 15 Off 2F** *(unlocks **Mop-Bucket Lou** + Mall Bucks)*
2. **Breach All 4 Doors** *(single run — unlocks **Boomer Bob** + Mall Bucks)*
3. **Forge First HackJob**
4. **Forge 3 HackJobs in One Run**
5. **Reach Stage 2** *(Black Friday Night Mall — unlocks **Nyx** + Mall Bucks)*
6. **Beat Stage 4** *(defeat The Shift Warden → Victory + unlocks next `ShiftTier`)*
7. **Smash 25 Storefront Windows**
8. **Ride 3 Segways** *(across runs — unlocks **Officer Paul** + Mall Bucks)*
9. **Slay an Overtime Mastermind**
10. **Eat 0 Food Meals on Stage 1**
11. **Kill 500 Total Zombies**
12. **Kill 2,500 Total Zombies**

## 5. In-Run Draft Control — Reroll (`[R]`) & Banish (`[B]`) *[Release Candidate v1.0 Shipped]*
- **Baseline + Mall Office Scaling:** Every player starts each run with **`1` free Reroll + `1` free Banish** baseline, expanded up to **`+3` bonus Rerolls (Lv. 1/3/5)** and **`+2` bonus Banishes (Lv. 2/4)** via the **Mall Office** (`mall_office`) Storefront Rental.
- **Draft Modal Controls:** Chunky **`REROLL (N)` (`[R]`)** and **`BANISH (N)` (`[B]`)** buttons sit right on the 3-choice Level-Up / Supply Crate Draft modal. Rerolling refreshes all 3 cards cleanly; banishing an unowned item or weapon removes it from the rest of that run's draft pool for crisp build-crafting control!

## THE SECURITY ROOM = HUB / LOBBY *[Release Candidate v1.0 Shipped — Physically Walkable Control Room!]*
Replaces the flat Title / Character-Select menu across both **Unity 6 (`Assets/Scripts/Mall/SecurityRoomLobby.cs`, `MetaProgression.cs`, `GameHUD.cs`, `GameManager.cs`)** and **WebGL2 (`WebPrototype/index.html`)**:
- **Physically Walkable 3D Mall Security / Control Room on Game Start:** Physically attached off the Stage 1 Grand Court perimeter — no giant blocking overlay covering the room on boot! The player spawns directly inside with full `WASD` / Left Stick movement facing the wall of glowing CCTV zombie monitors while the procedural **90s Mall Synth** soundtrack hums gently in the background (`M` to toggle). Walk up to any physical station and press **`[F]`** / Gamepad **`X`** (or click the station prompt) to interact:
  - **Character Lockers (`[F] LOCKERS`):** Opens the chunky 8-survivor Character Select overlay showcasing all **8 generated hand-inked cartoon portraits** (`Assets/Resources/Portraits/{chef_buck,sgt_slaw,vex_sixer,skater_tina,officer_paul,janitor_lou,nyx_goth,boomer_bob}.jpg` & WebGL2 inline base64 JPEGs), showing unlock criteria or one-click Mall Bucks buy buttons for locked survivors, and swapping the player's live chunky beveled ***Zombieville 3D × Minigore* articulated 3D survivor rig** right inside the Control Room!
  - **Miniature Storefront Rentals Diorama Table (`[F] UPGRADES`):** Opens the Mall Bucks (`💵`) Storefront Rentals panel; all **8 miniature storefronts** (incl. **Mall Office** & **Security Desk**) visibly light up and upgrade from boarded (`Lv. 0`) → cleaned → neon → deluxe → flagship (`Lv. 5`) as you invest!
  - **Evidence Board & CRT Codex Terminal (`[F] CODEX`):** Corkboard with pinned evidence photos & red string + desk CRT terminal + **Shift Checklist** clipboard — opens the **3-Tab Evidence Board Codex** (**HackJob Codex `0/9`**, **Weapon Mastery `0/9`**, **Shift Checklist `0/12`**)!
  - **Shift Tier & Daily Shift Controls (`[F] SHIFT BOARD` / Top Bar / PATROL Door):** Pick any unlocked **Shift Tier (`1 .. maxUnlockedShiftTier`)**, toggle **`DAILY SHIFT`** (locks seed to UTC `YYYYMMDD` + shows today's Personal Best), or reroll a custom **`SEED #`**!
  - **Settings Panel (`ESC` / `SETTINGS`):** Adjust **Mouse Sensitivity (`0.4× – 2.2×`)**, **Music ON/OFF (`M`)**, **SFX ON/OFF**, and **Camera Distance / FOV (`Tight / Normal / Wide`)**, persisted across sessions!
  - **Big `PATROL` Security Door (`[F] START PATROL`):** Swings physically open straight into Stage 1 (**Classic 90s Mall**) with zero teleport (mounting **Officer Paul** right onto his fresh 100% Segway outside the door!) and slams shut behind you once past the threshold (plus future co-op chairs/player slots).
  - **Atmospheric Props:** Wall of glowing CCTV monitors displaying live animated Romero zombie mall feeds, security desk with coffee mug & donut box.
- **Chunky Cartoon Station Overlays & Clean HUD:** Solid `4px` `#14121d` ink borders, hard comic drop-shadows, Mall Bucks (`💵`) counter, subtle `[F]` station prompt pill when near an interactive station, and strict clean UI copy rule preserved (zero `"LET. THEM. EAT."`, `"Serve 'em lead"`, or `"BUFFET CLOSED!"` copy in lobby/menus; `LET. THEM. EAT. LEEEEEADDDDD` fires exclusively on 4/4 exterior doors breached).
- **Release Candidate v1.0, Wave E Co-op & Wave F Mall-Event Debug Helpers:**
  - **WebGL2 (`window.__LTE_DEBUG__`):** `getMallEventsState()`, `spawnElite(type)`, `triggerFlashSale()`, `openActiveFlashSale()`, `getCoopState()` (`{enabled, p2Active, p1Downed, p2Downed, reviveCost, reviveCount, coopChoiceTimerSec, sharedLoadout: true}`), `setCoopEnabled(bool)`, `downPlayer(1|2)`, `reviveDownedPlayer()`, `getRCState()` (`{version: '1.0-RC', survivorCount: 8, unlockedSurvivors, storefrontCount: 8, challengeCount: 12, rerollsLeft, banishesLeft, shiftTier, maxUnlockedShiftTier, dailyShiftActive, musicEnabled, mouseSens}`), `unlockAllSurvivors()`, `buySurvivorUnlock(id)`, `setShiftTier(n)`, `toggleDailyShift(bool)`, `triggerDraftReroll()`, `triggerDraftBanish(idx)`, plus `getLobbyState()`, `grantMallBucks(amount)`, `buyStorefrontUpgrade(id)`, `enterLobby()`, `startRunFromLobby()`, `getStageState()`, `triggerStageExitBoss()`, `advanceToStage(n)`.
  - **Unity 6 (`GameManager`):** `DebugGetMallEventsState()` (`MallEventsDebugState`), `DebugSpawnElite(string)`, `DebugTriggerFlashSale()`, `DebugGetCoopState()` (`CoopDebugState`), `DebugSetCoopEnabled(bool)`, `DebugDownPlayer(int)`, `DebugReviveDownedPlayer()`, `DebugGetRCState()`, `DebugUnlockAllSurvivors()`, `DebugSetShiftTier(int)`, `DebugToggleDailyShift(bool)`, `DebugTriggerDraftReroll()`, `DebugTriggerDraftBanish(int)`, plus `DebugGetLobbyState()`, `DebugGrantMallBucks(int)`, `DebugBuyStorefrontUpgrade(string)`, `DebugEnterLobby()`, `DebugStartRunFromLobby()`, `DebugGetStageState()`, `DebugTriggerStageExitBoss()`, `DebugAdvanceToStage(int)`.

## 6. Local 2-Player Couch Co-op — **CORE PILLAR *[Wave E Shipped in `T-033` — [`HANDOFFS/030`](AGENT_COMMS/HANDOFFS/030-local-2p-couch-coop.md)!]***
Shipped cleanly across both **Unity 6 (`Player/CoopPartnerController.cs`, `Core/ControlInput.cs`, `Core/GameManager.cs`, `Core/RunStats.cs`, `Core/AudioSynth.cs`, `Data/GameData.cs`, `Player/PlayerController.cs`, `Combat/WeaponSystem.cs`, `Horde/HordeManager.cs`, `UI/GameHUD.cs`, `Mall/SecurityRoomLobby.cs`)** and **`WebPrototype/index.html`** while leaving Solo mode 100% untouched (Steam **Remote Play Together** remains a zero-netcode Steam launch bonus!):
- **Max 2 Local Players & Drop-In Control Room Join:**
  - 1 shared screen, Keyboard+Mouse for P1 + Gamepad for P2 (or 2 Gamepads), plus a chunky Control Room **`2P CO-OP: OFF / ON`** toggle button, **`[F2]`** hotkey, or P2 pressing `Start`/`A` on **Gamepad #2** — and an instant keyboard test fallback (**`IJKL`** move, **`U`/`O`** hop/slide/fire, **`H`** interact/revive) so anyone can test solo or couch co-op immediately!
  - Toggling `2P CO-OP: ON` spawns P2 standing right beside P1 inside the Control Room as a sculpted organic chunky *Zombieville 3D × Minigore* partner survivor with a crisp cyan **`P2`** overhead badge & cyan ground ring.
- **P2 Strict Support Role (ZERO Choices in Anything!):**
  - P2 physically helps in every way: moves (airtight `ClampPlayerToWalkableInterior` containment), shoots via a clean `180°` auto-fire cone wielding **live duplicates of the team's shared `2/2` weapons & `4/4` items** (including HackJobs, `Guns Trikimbo` 3rd arm, and `Guns Goro` 4 arms), opens/collects chests & crates (drafts open strictly for P1!), collects spinning gold XP coins, smashes breakable storefront glass & security shutters, rides their own Mall Cop Segway, and heals separately at Food Courts (finite non-respawning `FoodMealsRemaining` budget stays shared across the run).
  - **Every choice** — 3-choice Level-Up/Crate drafts, HackJob decisions, Revive purchase, Control Room Lockers, Storefront Rentals, Shift Tier / Daily Shift, and the PATROL Door — is controlled **strictly by P1 (Host)**. P2 inputs cannot navigate or pick draft cards.
  - Starting loadout comes solely from **P1's selected survivor**; P2 uses a distinct cosmetic partner survivor rig.
- **Shared Team Loadout & Shared XP vs. Separate Per-Player State:**
  - **Shared:** One team XP bar, team level, permanent `2/2` weapons, `4/4` items, unlimited Small Stackable Pickups, HackJobs, and non-respawning multi-stage Food Court meal pool.
  - **Per-Player:** Independent HP, world position, Segway being ridden, Food Court heal pickup consumption, and downed/revive status.
- **30-Second Timed Co-op Drafts (`coopChoiceTimerSec = 30` / `CoopChoiceTimerSec = 30f`):**
  - In **2P Co-op**, every 3-choice draft displays a bold chunky comic **`30s` countdown bar** visible to both players (turns amber `< 10s`, pulses crimson `< 5s`).
  - If the timer hits `0`, the game **auto-picks for P1 (Host)** (weighted toward upgrading existing gear & forging HackJobs!).
  - **Solo runs remain completely untimed!**
- **Expensive Account Mall Bucks Revive (Real Progress Detriment!):**
  - Revive cost = **`120 + 60 * revives + 40 * (stage - 1)`** (e.g., Stage 1: `💵 120` → `💵 180` → `💵 240`, scaling `+40` per stage depth) — deliberately **NOT cheap**, deducted immediately from persistent **account Mall Bucks (`💵`)**!
  - Dropping to `0 HP` puts P1 or P2 into a **DOWNED** kneeling state (cannot move/shoot) with a floating comic prompt **`[F] REVIVE — 💵 N`** (or **`NOT ENOUGH 💵`** when balance < cost).
  - The living teammate walks within `~3.2–3.5u` and presses `[F]` / `[H]` / Gamepad `X` to revive them at **`50%` Max HP** with **`2.5s` invulnerability** + electric defibrillator burst (`PlayReviveDefib()` / `SFX.reviveDefib()`).
  - If **BOTH players are downed simultaneously** (or the living player drops to `0 HP`), the run ends immediately!
- **Dynamic Shared Co-op Camera, `26u` Soft Leash, Horde Scaling & Minimal P2 HUD:**
  - Shared camera frames the midpoint between P1 & P2, smoothly pulling distance back (`+0..+9u`, strictly staying below `Floor2Y = 14.5u` on Floor 1) when players spread apart, with a gentle **`26u` soft leash** (`maxCoopDist = 26u`) plus automatic P2 snap across stage transitions & PATROL door exit.
  - Co-op horde scales **`+35%` zombie spawn rate & `+25%` zombie HP**, with Romero zombies targeting the nearest living player.
  - Top-left HUD tucks a compact cyan **`P2` HP bar** (with trailing white-gold damage-drain ghost bar) neatly beneath P1's vitals + a cyan **`P2` directional arrow** on the `172×172px` proximity minimap **ONLY when 2P Co-op is active** (100% hidden in Solo!).

### Co-op Design Record (User-Confirmed 2026-12-10 — All Implemented in Wave E `T-033`)
1. **Max 2 players** (local couch co-op, 1 screen, 2 controllers; Steam Remote Play Together = Steam bonus).
2. **Shared XP & shared team loadout** (2W/4I/Small Pickups/HackJobs); separate per-player HP, position, Segway, Food Court heals, and downed/revive status.
3. **Expensive account Mall Bucks revive** (`120 + 60 * revives + 40 * (stage - 1)` deducted immediately from account Mall Bucks; both downed ends the run).
4. **P2 strict support role with zero choices** (P1 Host owns every draft, HackJob, revive & Control Room choice; starting loadout from P1's survivor) + **`30s` timed co-op drafts** auto-picking for P1 at `0s` (solo untimed).


