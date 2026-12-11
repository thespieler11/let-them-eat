# META-PROGRESSION & SECURITY ROOM HUB — Release Candidate v1.0 Shipped (Unity 6 + WebGL2)

Status: **RELEASE CANDIDATE v1.0 SHIPPED (`T-028` — [`HANDOFFS/025`](AGENT_COMMS/HANDOFFS/025-release-candidate-replayability-unlocks-audio-polish.md))!**
- **Live in Release Candidate v1.0 (`version: '1.0-RC'`, Unity 6 + `WebPrototype/index.html`):** Playable **3D Mall Security Room Lobby** (`SecurityRoomLobby.cs` + WebGL2 lobby scene, physically attached off the Grand Court perimeter), persistent **Mall Bucks (`💵`)** (`MetaProgression.cs` / `localStorage` `lte_meta_v1`), **8 Permanent Storefront Rentals (`Lv. 0–5`)** (adding **Mall Office** Reroll/Banish tokens & **Security Desk** Mall Bucks payouts) with visually upgrading miniature diorama storefronts, **8-Survivor Roster** (4 starters + 4 unlockables — **Officer Paul**, **Mop-Bucket Lou**, **Nyx**, **Boomer Bob** — each with cartoon portraits, signature quirks, Shift Challenge or Mall Bucks unlock paths, and chunky beveled *Zombieville 3D × Minigore* animated rigs), **In-Run Draft Reroll (`[R]`) & Banish (`[B]`)**, **Selectable Endless Shift Tier Ascension (`SHIFT TIER 1 → ∞`)**, **Daily Seeded Mall Challenge (`DAILY SHIFT`, UTC `YYYYMMDD` + Personal Best)**, **3-Tab Evidence Board Codex** (**HackJob Mastery `0/9`** `+1.5%` Account Damage each, **Weapon Mastery `0/9`** `+2%` Crit Damage per Orange `"Oh wow."` mastered weapon, **12-Challenge Shift Checklist `0/12`** awarding Mall Bucks & survivor unlocks), **Procedural 90s Mall Synth / Dynamic Tension Soundtrack (`M`)**, **Micro Hitstop (`35–55ms`) & Impact Juice**, **Settings Menu** (Mouse Sensitivity, Music/SFX, Camera Distance), **Web Gamepad API Support**, and full RC debug helpers.
- **Planned / Future Expansions:** Local 2-player **Couch Co-op** (core pillar, see below), HackJob-in-chest unlocks, Zombie Codex archetype milestones, and Steam Cloud sync.

## Currency — Mall Bucks (`💵`), Selectable Endless Shift Tiers (`1 → ∞`) & Daily Shift *[Release Candidate v1.0 Shipped]*
- Earned in-run from **zombie kills, minibosses, Stage Bosses, breached exterior mall doors**, **12 Shift Challenge** payouts, **Security Desk** rental bonuses (`+15%`/lv payout + `+10%`/lv Boss Bounty), **Shift Tier** multipliers (`+30%` Mall Bucks per tier above 1), and a **big Mall Bucks Victory payout** upon defeating Stage 4 Boss (**The Shift Warden**) in the **Employees-Only Backrooms Wing**!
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
- **Release Candidate v1.0 Debug Helpers:**
  - **WebGL2 (`window.__LTE_DEBUG__`):** `getRCState()` (`{version: '1.0-RC', survivorCount: 8, unlockedSurvivors, storefrontCount: 8, challengeCount: 12, rerollsLeft, banishesLeft, shiftTier, maxUnlockedShiftTier, dailyShiftActive, musicEnabled, mouseSens}`), `unlockAllSurvivors()`, `buySurvivorUnlock(id)`, `setShiftTier(n)`, `toggleDailyShift(bool)`, `triggerDraftReroll()`, `triggerDraftBanish(idx)`, plus `getLobbyState()`, `grantMallBucks(amount)`, `buyStorefrontUpgrade(id)`, `enterLobby()`, `startRunFromLobby()`, `getStageState()`, `triggerStageExitBoss()`, `advanceToStage(n)`.
  - **Unity 6 (`GameManager`):** `DebugGetRCState()`, `DebugUnlockAllSurvivors()`, `DebugSetShiftTier(int)`, `DebugToggleDailyShift(bool)`, `DebugTriggerDraftReroll()`, `DebugTriggerDraftBanish(int)`, plus `DebugGetLobbyState()`, `DebugGrantMallBucks(int)`, `DebugBuyStorefrontUpgrade(string)`, `DebugEnterLobby()`, `DebugStartRunFromLobby()`, `DebugGetStageState()`, `DebugTriggerStageExitBoss()`, `DebugAdvanceToStage(int)`.

## Couch co-op — **CORE PILLAR (Planned — user-confirmed: local couch co-op is a must-have; Steam Remote Play Together is a bonus)**
Design for it now, build after bones & map (do the `Players[]` refactor before co-op ships).
- **Local couch co-op for 2–4 players**, one shared screen, each player with their own controller (Auto Aim mode makes it friendly; mixed Auto/Manual per player). Add Steam **Remote Play Together** for online-with-friends cheaply; true online netcode is out of scope for now.
- Shared dynamic camera (zooms out to frame everyone; leash players that stray too far, or teleport-regroup).
- Each player has their own 2 weapons / 4 items / small pickups and level-up drafts. XP is shared (team level) or individual — start with **individual XP, shared Mall Bucks**.
- **No health regen** means we need a **revive**: a downed ally can be revived by standing near them for ~3s; if everyone is down the run ends. Food Courts heal each player separately (finite food unchanged).
- Zombie spawn count/health scales with player count. Segways: one rider each.
- Security room lobby shows 1–4 chairs/slots; each player picks a survivor at the locker.
- Engineering implication: refactor "the player" into a `Players[]` list early (camera, HUD split-in-corners, drafts, nav targeting nearest player). **Do this refactor during the bones & map work, even before co-op ships**, so we don't have to rewrite later.

## Co-op decisions (user-confirmed 2026-12-10)
1. **Max 2 players** (local couch co-op, 1 screen, 2 controllers). Steam Remote Play Together = bonus.
2. **XP / level-ups are SHARED** (one team XP bar and level). **Host's choice** on level-up drafts: the host (P1) makes the draft pick for the team. (Reading of the user's note — confirm if they meant host picks the *mode* instead.) **Loadout is the SAME for both players (user-confirmed): one shared team loadout** — max 2 weapons / 4 items, one set of small stackable pickups and rarity levels. Both players wield identical copies of the team's weapons and gain the same item effects; HackJobs, level-ups and chest picks apply to the whole team. Starting weapons: each survivor's starting weapon fills one of the 2 weapon slots (P1's + P2's; if both pick the same character the second slot is a Pistol or host's pick — tunable). Individual per-player state stays only for: position, HP, aim/control mode, Segway being ridden, and down/revive status.
3. **Revive = spend Mall Bucks.** A downed/dead player is revived by paying the *same* Mall Bucks used for Storefront Rentals/unlocks in the security room. The price is **NOT cheap** (user correction) — a significant chunk of a typical run's earnings (tunable; consider scaling with run depth and rising per revive in the same run). Spending it is deliberately a **real progress detriment** (much less money to unlock things), so reviving is a painful, deliberate choice. Money is deducted from the persistent account balance at the moment of revive (no revive if balance too low). If both players are down and no one can/will pay, the run ends.
   - UX: downed player shows a "REVIVE — 🪙 N" prompt at their body (either player can confirm / host confirms); revive restores partial HP, brief invulnerability.
   - Food Courts still heal each player separately; no passive regen (except Hunky Suit).

## Co-op roles & timed choices (user-confirmed 2026-12-10)
- **Player 2 is a strict SUPPORT role with NO choices in anything.** P2 can physically help: open/pick up chests and crates, interact, revive-prompt presence, ride Segways, shoot, heal at Food Courts. But **every choice** — chest/crate 3-choice drafts, XP level-up drafts, HackJob decisions, revive purchase, survivor/loadout selection in the security room — is made **only by the host (P1)**. P2's controller cannot navigate draft menus.
- Starting loadout therefore comes from the **host's survivor** (P2 follows; the 'P1 + P2 starting weapons' idea is superseded; P2 may have a cosmetic survivor model only).
- **Co-op choices are TIMED: 30 seconds max** (tunable `coopChoiceTimerSec = 30`). Show a countdown bar on the draft screen. If time runs out the **game picks for the host**: a random choice among the offered, slot-aware options (weighted toward upgrading existing gear). Solo games keep untimed choices.
- While a choice screen is open the action is frozen (default), with the countdown visible to both players; tunable `coopChoicePausesGame=true`.

