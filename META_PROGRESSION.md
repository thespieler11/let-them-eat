# META-PROGRESSION & SECURITY ROOM HUB — Design Draft (user-approved direction, NOT yet scheduled)

Status: **idea parking lot.** Priority #1 remains game bones & map (see TASKS.md). Captured 2026-12-10.

## Currency
Zombies/crates/minibosses drop **Mall Bucks** (cartoony coupon money). Persisted per account (web: localStorage; Unity: save file; Steam Cloud later). Kept after death; bonus for deeper runs.

## 1. Storefront Rentals (main permanent upgrade tree)
Each shop is a tree node you "reopen" with Mall Bucks. **Levels 1–5; the storefront visibly gets nicer each level** (dusty/boarded → cleaned → neon sign → deluxe marble/gold → "flagship" with animated displays/mascot).
| Store | Permanent perk (small, capped ~+10–15% total) |
|---|---|
| Shoe shop | +move speed |
| Vitamin shop | +max HP (no free heal) |
| Gym | +damage |
| Pharmacy | Food Courts hold +1 healing item per level (cap +2) |
| Arcade | +XP gain |
| Pawn shop | +luck (better rarity rolls) |
Guardrails: cost scales per level, tiny increments, start-of-run bonuses small, unlocks add variety more than power, **earned in-game only (no pay-to-win)**.

## 2. Codex (unlocks) — physical station in the lobby
- **HackJob Codex:** forge each HackJob once to unlock it as a possible chest find (so Guns Goro etc. stay hard-to-get but become discoverable).
- **Weapon Codex:** reach Orange ("Oh wow.") once → cosmetic.
- **Zombie Codex:** kill milestones per zombie type.
Physical object: a **Lost & Found / evidence board** wall in the security room with photos + red string, and a clunky CRT "CODEX" terminal.

## 3. Survivor unlocks
New characters with a starting weapon + quirk (e.g. Mall Cop starts on a Segway; Janitor boosts food healing).

## 4. Challenge-gated unlocks
Examples: win a run without a Segway; park 5 Segways in one run; splat 50 zombies off 2F railings. Shown as a "Shift Checklist" clipboard in the security room.

## 5. Loadout & luck perks
Starter catalyst item slot (Common), reroll tokens, banish tokens. Sold at a "Mall Office" window / vending machine in the lobby.

## THE SECURITY ROOM = HUB / LOBBY
- Replaces the generic hub. A cramped mall security office: wall of CCTV monitors showing live zombies roaming the mall (render-to-texture of preview cameras or animated placeholders), desk, coffee, a donut box, Segway charging dock (cosmetic; Segways in-run are NOT recharged).
- Stations: **Storefront model/diorama (the Rentals "mall map" table showing each shop's deluxe level)**, **Codex board/terminal**, **Shift Checklist clipboard**, **Character locker** (survivor select), **Start Run door/gate** ("PATROL"), co-op **player slots** (see below).
- The storefront upgrade table is a physical miniature of the mall: shops light up and get fancier as levels rise.

## Couch co-op — **CORE PILLAR (user-confirmed: local couch co-op is a must-have; Steam Remote Play Together is a bonus)**
Design for it now, build after bones & map (but do the `Players[]` refactor during bones & map).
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

