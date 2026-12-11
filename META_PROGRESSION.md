# META-PROGRESSION & SECURITY ROOM HUB — Shipped V1 (Unity 6 + WebGL2)

Status: **V1 SHIPPED (`T-022` — [`HANDOFFS/019`](AGENT_COMMS/HANDOFFS/019-cc0-3d-models-security-room-lobby-portraits.md)) + MULTI-STAGE VICTORY & SHIFT TIER UNLOCKS (`T-024` — [`HANDOFFS/021`](AGENT_COMMS/HANDOFFS/021-mall-biomes-stage-exit-boss-balance-scaling.md))!**
- **Live in V1+ (Unity 6 + `WebPrototype/index.html`):** Playable **3D Mall Security Room Lobby** (`SecurityRoomLobby.cs` + WebGL2 lobby scene, physically attached off the Grand Court perimeter), persistent **Mall Bucks (`💵`)** (`MetaProgression.cs` / `localStorage` `lte_meta_v1`), **6 Storefront Rentals (`Lv. 0–5`)** with visually upgrading miniature diorama storefronts, **HackJob Codex (`0/9`)** + lifetime kill tracking, **4 Shift Challenges** awarding bonus Mall Bucks, **4-Stage Victory & Shift Tier (`ShiftTier`) Unlocks** (defeating Stage 4 Boss **The Shift Warden** triggers **Victory / Shift Complete**, unlocks the next `ShiftTier`, and awards a big **Mall Bucks (`💵`)** payout!), **Character Locker** with **4 generated cartoon portraits** + live 3D **KayKit CC0** survivor preview, and full debug helpers.
- **Planned / Future Expansions:** Local 2-player **Couch Co-op** (core pillar, see below), unlockable additional survivors, Weapon (`Oh wow.`) & Zombie Codex tabs, HackJob-in-chest unlocks, Mall Office reroll/banish tokens, and Steam Cloud sync.

## Currency — Mall Bucks (`💵`) & Shift Tier (`ShiftTier`) *[Shipped V1 + T-024]*
- Earned in-run from **zombie kills, minibosses, Stage Bosses, breached exterior mall doors**, **Shift Challenge** payouts, and a **big Mall Bucks Victory payout** upon defeating Stage 4 Boss (**The Shift Warden**) in the **Employees-Only Backrooms Wing**!
- **Shift Tier (`ShiftTier`) Unlocks (`T-024`):** Completing all 4 Mall Biomes/Stages (`Classic 90s Mall` → `Black Friday Night Mall` → `Abandoned/Flooded Dead Mall` → `Employees-Only Backrooms Wing`) and defeating **The Shift Warden** triggers **Victory / Shift Complete** and permanently unlocks the next **`ShiftTier`** in `MetaProgression` (`localStorage` `lte_meta_v1` / Unity `PlayerPrefs`+JSON) for escalating replayability!
- Persisted per account (`localStorage` key **`lte_meta_v1`** in `WebPrototype/index.html`; `PlayerPrefs` / JSON save in Unity `Assets/Scripts/Core/MetaProgression.cs`; Steam Cloud later).
- Kept after death or victory; new accounts start with a **`💵 150`** welcome stash so players can immediately test upgrading a storefront in the Security Room!

## 1. Storefront Rentals (Main Permanent Upgrade Tree — Lv. 0–5) *[Shipped V1]*
Each shop is a permanent upgrade node you "reopen" with Mall Bucks (`💵`). **Levels 0–5; each storefront miniature on the Security Room Diorama Table visibly upgrades every level** (`Lv. 0` dusty/boarded → `Lv. 1` cleaned → `Lv. 2` lit/painted → `Lv. 3` neon sign → `Lv. 4` deluxe marble/gold → `Lv. 5` flagship with animated displays/trim) and permanently applies to `RunStats` & multi-stage Food Court meal budgets on every run:

| Store | Permanent Perk (Lv. 0–5) | Max Cap (Lv. 5) |
|---|---|---|
| **Shoe Shop** | `+2.5%` move speed per level | `+12.5%` move speed |
| **Vitamin Shop** | `+6` Max HP per level *(no free heal)* | `+30` Max HP |
| **Mall Gym** | `+3%` damage per level | `+15%` damage |
| **Pharmacy** | `+1` Food Court meal to the **whole-run non-respawning `FoodMealsRemaining` budget** (`9 + pharmacyBonus`) at Lv. 2 & Lv. 4 | `+2` extra meals across the 4-stage run (`11` total) |
| **Arcade** | `+3%` XP gain per level | `+15%` XP gain |
| **Pawn Shop** | `+3%` Luck per level *(meaningfully pushes tightened rarity odds `68% / 22% / 7% / 2.5% / 0.5%` toward `Good`/`Nice`/`Oh wow.` god-builds!)* | `+15%` Luck |

Guardrails: cost scales per level, tiny increments, start-of-run bonuses stay modest, unlocks add variety and strategic leverage (e.g., extra multi-stage Food Court meals or Luck-driven rare OP runs) rather than runaway base power, **earned in-game only (no pay-to-win)**.

## 2. Codex — Physical Station in the Lobby *[V1 Shipped: HackJob Codex `0/9`]*
- **HackJob Codex (`0/9`) — *Shipped V1*:** Tracks every forged HackJob (`0/9`) permanently across runs alongside lifetime zombie kills and highest unlocked `ShiftTier`, displayed on the **CODEX** tab and represented physically by the **Evidence Board** corkboard with red string and the chunky CRT **Codex Terminal** on the security desk.
- **Future Expansions *(Planned)*:**
  - Unlocking forged HackJobs as rare discoverable chest finds.
  - **Weapon Codex:** reach Orange (`"Oh wow."`) once → cosmetic flair.
  - **Zombie Codex:** kill milestones per zombie archetype.

## 3. Survivor Unlocks *[Planned / Future]*
- All 4 launch survivors (**Chef Buck**, **Sgt. Slaw**, **Vex 'Sixer'**, **Skater Tina**) are selectable immediately in V1 at the **Character Locker** (showcasing their 4 illustrated cartoon portraits and live 3D KayKit CC0 models).
- Future expansion: additional unlockable characters with unique starting weapons + quirks (e.g. Mall Cop starts on a Segway; Janitor boosts food healing).

## 4. Shift Checklist / Challenge-Gated Unlocks *[V1 Shipped: 4 Starter Shift Challenges + Shift Tiers]*
- **Shipped V1 (4 Starter Shift Challenges on the Shift Checklist Clipboard & Codex tab):**
  1. **Splat 10 Zombies off 2F**
  2. **Breach All 4 Doors**
  3. **Forge Any HackJob**
  4. **Park 3 Segways**
  - Completing each Shift Challenge awards bonus **Mall Bucks (`💵`)** and checks it off permanently.
- **Shipped in `T-024` (Multi-Stage Shift Tiers):** Clearing all 4 Mall Biomes/Stages (`Classic 90s Mall`, `Black Friday Night Mall`, `Abandoned/Flooded Dead Mall`, `Employees-Only Backrooms Wing`) and defeating **The Shift Warden** unlocks the next **`ShiftTier`** and pays out a Victory Mall Bucks bonus.
- **Future Expansions *(Planned)*:** Additional challenge-gated unlocks (e.g., win a run without a Segway; park 5 Segways in one run; splat 50 zombies off 2F railings).

## 5. Loadout & Luck Perks *[Planned / Future]*
Starter catalyst item slot (`Common`), reroll tokens, banish tokens — planned for a "Mall Office" window / vending machine station in the Security Room lobby.

## THE SECURITY ROOM = HUB / LOBBY *[Shipped V1 — Physically Walkable Control Room!]*
Replaces the flat Title / Character-Select menu across both **Unity 6 (`Assets/Scripts/Mall/SecurityRoomLobby.cs`, `MetaProgression.cs`, `GameHUD.cs`, `GameManager.cs`)** and **WebGL2 (`WebPrototype/index.html`)**:
- **Physically Walkable 3D Mall Security / Control Room on Game Start:** Physically attached off the Stage 1 Grand Court perimeter — no giant blocking overlay covering the room on boot! The player spawns directly inside with full `WASD` / Left Stick movement facing the wall of glowing CCTV zombie monitors. Walk up to any physical station and press **`[F]`** (or click the station prompt) to interact:
  - **Character Lockers (`[F] LOCKERS`):** Opens the chunky Character Select overlay with the **4 generated hand-inked cartoon portraits** (`Assets/Resources/Portraits/{chef_buck,sgt_slaw,vex_sixer,skater_tina}.jpg` & WebGL2 inline base64 JPEGs) and swaps the player's live 3D **KayKit CC0** survivor model right inside the Control Room!
  - **Miniature Storefront Rentals Diorama Table (`[F] UPGRADES`):** Opens the Mall Bucks (`💵`) Storefront Rentals panel; the 6 miniature storefronts on the table visibly light up and upgrade from boarded (`Lv. 0`) → cleaned → neon → deluxe → flagship (`Lv. 5`) as you invest!
  - **Evidence Board & CRT Codex Terminal (`[F] CODEX`):** Corkboard with pinned evidence photos & red string + desk CRT terminal + **Shift Checklist** clipboard — opens the **HackJob Codex (`0/9`)**, unlocked **`ShiftTier`**, & **4 Shift Challenges** panel!
  - **Big `PATROL` Security Door (`[F] START PATROL`):** Swings physically open straight into Stage 1 (**Classic 90s Mall**) with zero teleport and slams shut behind you once past the threshold (plus future co-op chairs/player slots).
  - **Atmospheric Props:** Wall of glowing CCTV monitors displaying live animated Romero zombie mall feeds, security desk with coffee mug & donut box.
- **Chunky Cartoon Station Overlays & Clean HUD:** Solid `4px` `#14121d` ink borders, hard comic drop-shadows, Mall Bucks (`💵`) counter, subtle `[F]` station prompt pill when near an interactive station, **`SEED #`** reroll, and strict clean UI copy rule preserved (zero `"LET. THEM. EAT."`, `"Serve 'em lead"`, or `"BUFFET CLOSED!"` copy in lobby/menus; `LET. THEM. EAT. LEEEEEADDDDD` fires exclusively on 4/4 exterior doors breached).
- **Debug Helpers:** `window.__LTE_DEBUG__` (`getLobbyState()`, `grantMallBucks(amount)`, `buyStorefrontUpgrade(id)`, `enterLobby()`, `startRunFromLobby()`, `getStageState()`, `triggerStageExitBoss()`, `advanceToStage(n)`) and Unity `GameManager` (`DebugGetLobbyState()`, `DebugGrantMallBucks(int)`, `DebugBuyStorefrontUpgrade(string)`, `DebugEnterLobby()`, `DebugStartRunFromLobby()`, `DebugGetStageState()`, `DebugTriggerStageExitBoss()`, `DebugAdvanceToStage(int)`).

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

