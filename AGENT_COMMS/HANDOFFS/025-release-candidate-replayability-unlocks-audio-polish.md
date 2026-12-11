# 025 — Release Candidate v1.0: Infinite \$15 Steam Replayability (8 Survivors w/ Unlocks & Portraits, Reroll/Banish, Shift Tiers, Daily Seed, 16 Challenges, 3-Tab Codex, Dynamic Mall Synth Audio, Settings & Full RC QA)  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: SPEC]

User directive:
> "dont stop working until you have something you think is good enough as a release candidate. We want a quality indie style game thats WORTHY of 15$ and infinite replayability with long term perk and character unlock goals"

## 1. 8-Survivor Roster (4 Starters + 4 Unlockable Survivors with Distinct Quirks, Cartoon Portraits & Chunky *Zombieville 3D × Minigore* Animated Rigs!)
Keep our 4 starter survivors (`Chef Buck` = Shotgun, `Sgt. Slaw` = AR, `Vex 'Sixer'` = Pistol, `Skater Tina` = Brass Knuckles) and add **4 long-term unlockable survivors** — each unlockable EITHER by completing their signature Shift Challenge OR spending Mall Bucks in the Control Room Character Lockers (`[F] LOCKERS`):
5. **`Officer Paul` (Mall Cop — Starting Weapon: `SMG`)**:
   - **Quirk (`SEGWAY PATROL`)**: Starts each run **mounted on a fresh 100% Mall Cop Segway** right outside the PATROL door + `+30%` Segway battery efficiency & `+50%` Segway ram damage!
   - **Unlock**: Ride/park 3 Segways across runs OR buy for **`💵 450`** Mall Bucks.
   - **Portrait**: `portrait_officer_paul_1797028202292.jpg` (`Assets/Resources/Portraits/officer_paul.jpg`).
   - **Chunky 3D Rig**: Blue safety helmet w/ translucent yellow visor, bushy brown handlebar mustache, hi-vis lime/orange vest over light-blue uniform!
6. **`Mop-Bucket Lou` (Mall Janitor — Starting Weapon: `Flame Thrower`)**:
   - **Quirk (`SLIPPERY FLOOR`)**: `+40%` Food Court healing value + every Slide leaves a soapy slip burst knocking back nearby zombies & dealing splash damage!
   - **Unlock**: Splat 15 zombies off 2F railings across runs OR buy for **`💵 550`** Mall Bucks.
   - **Portrait**: `portrait_janitor_lou_1797028209538.jpg` (`Assets/Resources/Portraits/janitor_lou.jpg`).
   - **Chunky 3D Rig**: Crooked flat gray cap, bushy gray brows, teal patched coveralls, dangling brass janitor key ring!
7. **`Nyx` (Mall Goth — Starting Weapon: `Sniper`)**:
   - **Quirk (`EDGE LORD`)**: `+18%` Crit Chance & `+35%` Crit Damage + crits trigger a dark violet shock-pulse damaging nearby zombies!
   - **Unlock**: Reach Stage 2 (*Black Friday Night Mall*) OR buy for **`💵 650`** Mall Bucks.
   - **Portrait**: `portrait_nyx_goth_1797028210794.jpg` (`Assets/Resources/Portraits/nyx_goth.jpg`).
   - **Chunky 3D Rig**: Swooping black-and-violet hair, spiked choker, black band tee, purple-and-black striped sleeves!
8. **`Boomer Bob` (Maintenance Chief — Starting Weapon: `Grenade Launcher`)**:
   - **Quirk (`DEMOLITION CREW`)**: `+25%` Explosion Radius & `+50%` damage vs. Security Shutters and Breakable Storefront Glass!
   - **Unlock**: Breach all 4 exterior doors in a single run OR buy for **`💵 800`** Mall Bucks.
   - **Portrait**: `portrait_boomer_bob_1797028203382.jpg` (`Assets/Resources/Portraits/boomer_bob.jpg`).
   - **Chunky 3D Rig**: Dented yellow hard hat w/ goggles, wild fiery orange beard, bright orange reflective utility jacket!
*(Strict rule preserved: ZERO new base weapons — every unlockable uses our polished 9 base weapons & 9 HackJobs!)*

## 2. Deep Long-Term Progression & Infinite Replayability (`MetaProgression` / `lte_meta_v1`)
- **8 Permanent Storefront Rentals (Lv. 0–5, visibly upgrading on the Control Room Mall Diorama!)**:
  - Keep existing 6: **Shoe Shop** (+Speed), **Vitamin Shop** (+Max HP, no heal), **Mall Gym** (+Damage), **Pharmacy** (+Food Court meals at Lv.2/4), **Arcade** (+XP Gain), **Pawn Shop** (+Luck).
  - Add 2 new high-value meta-shops:
    7. **Mall Office** (`mall_office`): **`+1` Reroll Token** per run at Lv.1/3/5 AND **`+1` Banish Token** per run at Lv.2/4 (capped 3 Rerolls / 2 Banishes per run!).
    8. **Security Desk** (`security_desk`): **`+15%` Mall Bucks payout per level** (cap `+75%`) + **`+10%` Boss Bounty Mall Bucks** per level!
- **In-Run Draft Reroll (`[R]`) & Banish (`[B]`)**:
  - Add chunky **`REROLL (N)`** (`[R]`) and **`BANISH (N)`** (`[B]`) buttons directly on the 3-choice Level-Up / Crate Draft modal (available when you have tokens — every player starts with `1` free Reroll + `1` free Banish baseline plus Mall Office bonuses so you feel the depth right away!). Banishing an unowned item/weapon removes it from the rest of that run's draft pool!
- **Selectable Ascension — Shift Tiers (`SHIFT TIER 1 → ∞`)**:
  - Inside the Control Room (accessible via `[F] SHIFT BOARD` or directly on the PATROL Door / Top Bar), players can pick any unlocked **Shift Tier** (`1 .. maxUnlockedShiftTier`)!
  - Each tier above 1 adds **+18% zombie HP, +12% horde density, +8% zombie speed, faster Overtime Masterminds, AND +30% Mall Bucks payout** — true *Hades* Heat / *Brotato* Danger infinite endgame replayability!
- **Daily Seeded Mall Challenge (`DAILY SHIFT`)**:
  - One-click **`DAILY SHIFT`** toggle in the Control Room locks the seed to today's UTC date (`YYYYMMDD`, e.g. `20261211`) with a crisp daily badge, fixed layout & biome order, and tracks your **Personal Best (Stage, Time, Kills, Score)** for today's Daily Shift in `lte_meta_v1` / `PlayerPrefs`!
- **Expanded 12-Challenge Shift Checklist + 3-Tab Evidence Board Codex**:
  - **Tab 1 — HackJob Codex (`0/9`)**: Shows all 9 HackJobs with recipe hints (hidden until discovered or silhouette-teased); each forged HackJob grants a permanent **`+1.5%` Account Mastery Damage** bonus!
  - **Tab 2 — Weapon Mastery (`0/9`)**: Reaching Orange (`"Oh wow."`) rarity on any weapon permanently marks it Mastered (`+2%` Crit Damage per mastered weapon)!
  - **Tab 3 — Shift Checklist (`0/12`)**: 12 fun long-term challenges (e.g. *Splat 15 Off 2F*, *Breach All 4 Doors*, *Forge First HackJob*, *Forge 3 HackJobs in One Run*, *Reach Stage 2*, *Beat Stage 4*, *Smash 25 Storefront Windows*, *Ride 3 Segways*, *Slay an Overtime Mastermind*, *Eat 0 Food Meals on Stage 1*, *Kill 500 Total Zombies*, *Kill 2,500 Total Zombies*) awarding Mall Bucks & character unlocks!

## 3. 90s Mall Audio Atmosphere, Combat Feel ("Juice"), Full Settings & Web Gamepad Support
- **Procedural 90s Mall Synth / Tension Soundtrack (Web Audio API + Unity `AudioSynth`)**:
  - Gentle, quirky retro **90s Mall Muzak / Dusk Synthwave** chord & bass groove synthesized cleanly in code (zero external audio files!) — calm breezy mall-elevator vibe in the Control Room & early corridors, smoothly layering driving synth bass & percussion tension when exterior doors are breached, a Stage Boss spawns, or Overtime Masterminds arrive!
  - Clean toggle in Pause menu + hotkey `M` (`Music ON/OFF` + `SFX ON/OFF`, persisted in settings!).
- **Micro Hitstop & Impact Juice**:
  - Subtle `35–55ms` hitstop freeze-frame on Stage Boss kills, HackJob forges, and 4-door `LET. THEM. EAT. LEEEEEADDDDD` slams (never during normal rapid fire so gameplay stays silky smooth!), punchier explosion screen-flash, and celebratory unlock banners when completing a Shift Challenge mid-run!
- **Complete Pause & Lobby Settings (`SETTINGS` panel)**:
  - **Mouse Sensitivity** slider (`0.4× – 2.2×`), **Music ON/OFF**, **SFX ON/OFF**, **Camera Distance / FOV** (`Tight / Normal / Wide`), persisted across sessions!
- **Web Gamepad API Support**:
  - Wire standard Xbox/PlayStation Gamepad polling into WebGL2 gameplay & Control Room (`LS` move, `RS` steer facing/camera, `RT` shoot-ahead, `A` hop, `B` slide, `X` interact `[F]`, `LB/RB` quick turn, `Start` pause) so couch play works out of the box in Chrome/Edge as well as Unity!

## 4. Debug Helpers & Release Candidate v1.0 Sign-Off
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getRCState()` -> `{version: '1.0-RC', survivorCount: 8, unlockedSurvivors, storefrontCount: 8, challengeCount: 12, rerollsLeft, banishesLeft, shiftTier, maxUnlockedShiftTier, dailyShiftActive, musicEnabled, mouseSens}`
  - `unlockAllSurvivors()`, `setShiftTier(n)`, `toggleDailyShift(bool)`, `triggerDraftReroll()`, `triggerDraftBanish(idx)`.
- Preserve ALL standing invariants: **Zombieville 3D × Minigore** chunky beveled animated characters & zombies, real-time soft shadows, grand `13.0u` stepped staircases w/ landings, wide `13.0u` bustling 2nd floor, realistic Segway momentum/arc turns, 10 detailed procedural store themes, player-breakable glass storefronts, extruded pillowed medium-gloss white ceramic tiles, clean 180° auto-shoot + mouse-steer camera (zero crosshair), closer `172px` signal-only minimap, Stage-4 HackJob pacing, 4 biomes/stages + Stage Exit Bosses, non-respawning Food Court meals, 4× `34u` daytime one-way exterior doors + `LET. THEM. EAT. LEEEEEADDDDD` banner, airtight containment, pitch-black outside void, dynamic wet glossy blood + footprints, walkable attached Control Room, strictly 9 base weapons & 9 HackJobs, no ammo, zero-setup `GameBootstrap`, **0 external CDNs / fast boot `< 2.5s`**, and byte-identical `WebPrototype/index.html`.
