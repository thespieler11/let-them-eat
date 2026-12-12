# Handoff 032 — Wave G (`T-035`): Live Multi-Cam Control Room CCTV Wall, Corkboard Run History Log & Steam Deck / Accessibility UX

[STATUS: DONE]

## Goal
Elevate first-10-second Steam indie polish, long-term replayability tracking, and player comfort/accessibility across both WebGL2 and Unity 6:
1. **Live Animated 4-Feed Control Room CCTV Monitor Wall** + interactive Security Monitor viewer (`CAM 01..04`).
2. **Corkboard Codex Tab #4: `RUN LOG` (Persistent Run History & Best Builds Archive)** storing the last 10 runs with final loadout strips and all-time best shift highlights.
3. **Accessibility, Comfort & Steam Deck UX** in `SETTINGS`: Screen Shake Slider (`0–100%`), Damage Numbers Toggle, High-Contrast / Colorblind Telegraph Mode, and Auto/Forced Xbox & Steam Deck Controller Button Glyphs.
4. **Diegetic Control Room Overhead Station Signposts** (`SURVIVORS`, `MALL UPGRADES`, `CODEX & LOG`, `CCTV MONITORS`, `ENTER MALL`) for instant zero-text-wall onboarding.

---

## 1. Live Animated 4-Feed Control Room CCTV Monitor Wall
User vision: *"What if we had the mall security room be the shared lobby with security monitors showing zombies in the mall."*

- **4 Procedural Live Security Feeds** (rendered smoothly to an offscreen 2D canvas / dynamic GPU texture updated at `~12 Hz` — negligible frame cost, zero external assets):
  - **CAM 01 — GRAND COURT:** Overhead surveillance of the circular marble fountain, tile grid, and shambling Romero zombie blips + rotating sweep beam.
  - **CAM 02 — FOOD COURT:** Overhead view of food-court counters, scattered tables/chairs, and a chunky Fryer Brute shambling past (`NO LOOT · MEALS ONLY` ticker).
  - **CAM 03 — MAIN CONCOURSE:** Long corridor view with skylight floor light pools, shamblers, and a Shopping Cart Pusher trundling along.
  - **CAM 04 — EXTERIOR DOORS:** Wide parking-lot entrance glass doors with zombies crowding outside under warm daylight, plus green phosphor scanlines, faint VHS static grain, live `HH:MM:SS` timestamp, and blinking red `● REC` dot.
- **3D Control Room Monitor Wall Integration:**
  - In WebGL2: Bind the live dynamic CCTV texture onto the Control Room's 4 back-wall CRT screens (or render crisp emissive live-animated phosphor screen quads in the Control Room monitor bank so walking around the lobby clearly shows moving zombie surveillance!).
  - In Unity 6: Generate a procedural `Texture2D` quad-feed updated cleanly at `~10 Hz` in `SecurityRoomLobby.cs` applied to the 4 CRT monitor screen materials (keeping SRP Batcher clean).
- **Interactive CCTV Console (`[F]` near Monitor Desk):**
  - Opens a clean hand-inked comic **SECURITY CCTV MONITOR** modal letting the player inspect all 4 live animated feeds (2×2 quad view or click `CAM 01`..`CAM 04` to zoom a single feed), showing the upcoming Stage 1 Biome badge & Daily Shift seed status, with `[ESC]` / `CLOSE` button. Zero banned `"LET. THEM. EAT."` copy!

---

## 2. Corkboard Codex Tab #4: `RUN LOG` (Run History & Best Builds)
- Expand the existing 3-Tab Corkboard Codex (`HackJobs 0/9`, `Weapon Mastery 0/9`, `12 Shift Challenges`) into a **4-Tab Corkboard Codex** by adding **`RUN LOG`**.
- **Persistent Storage (`meta.runHistory` in `lte_meta_v1` / `MetaProgression.cs`):**
  - Automatically appends a compact structured record whenever a run ends (`gameover` or `victory`), capped at the **most recent 10 runs**, plus computes/persists `bestRun` stats (`bestStage`, `bestKills`, `bestTimeSec`, `bestBucks`).
  - Each record stores:
    - `id`, `timestamp`, `survivorId`, `survivorName`, `victory` (`bool`), `stageReached` (`1..4+`), `timeSec`, `kills`, `mallBucksEarned`, `mode` (`'SOLO' | '2P CO-OP' | 'DAILY'`), `shiftTier` (`0+`), `weapons` (`[{id, level, rarity, isHackjob}]`), `items` (`[{id, level, rarity, isHackjob}]`), `hackjobsCount`.
- **Hand-Inked Corkboard Polaroid / Incident Report UI:**
  - Top summary strip: **ALL-TIME BEST SHIFT** medal banner (`BEST STAGE`, `MOST KILLS`, `LONGEST SHIFT`, `TOTAL RUNS`).
  - Scrollable list of pinned Shift Incident Report cards (with red/gold pushpins!) displaying survivor portrait thumbnail, `VICTORY!` / `SHIFT ENDED` tilted rubber stamp, mode/tier pill, key stats, and a **Final Equipped Loadout Icon Strip** (using our thick-ink SVG/procedural icons with HackJob gold sparkle rim).
  - Clean empty state (`NO SHIFTS LOGGED YET — STEP THROUGH THE PATROL DOORS!`) when brand new.

---

## 3. Accessibility, Comfort & Steam Deck UX (`SETTINGS` + Live Hooks)
All 4 settings persist cleanly in `meta.settings` (`lte_meta_v1` / `MetaProgression.cs`) and take effect immediately without restarting a run:
1. **Screen Shake Slider (`shakeScale`: `0`, `0.25`, `0.5`, `0.75`, `1.0`, default `1.0` / `100%`):**
   - Multiplies all camera trauma/recoil/explosion/boss-stomp screen shake amplitudes (`0%` = completely rock-steady camera).
2. **Damage Numbers Toggle (`showDamageNumbers`: `true`/`false`, default `true`):**
   - Cleanly hides/shows floating world damage numbers & crit popups during combat.
3. **High-Contrast / Colorblind Telegraphs (`highContrastTelegraphs`: `false`/`true`, default `false`):**
   - When enabled, recolors ALL combat danger/telegraph rings & lanes (Stage Boss attack telegraph rings, Fryer Brute grease windup rings & sizzling grease outline, Cart Pusher bowling lunge lane, downed Co-op partner ring) to ultra-legible **High-Contrast Electric Cyan (`#00F5FF`) + Canary Yellow (`#FFEE00`)** double-stroked outlines so red-green colorblind players read every hazard instantly!
4. **Controller / Steam Deck Button Glyphs (`inputGlyphMode`: `'auto' | 'kbm' | 'gamepad'`, default `'auto'`):**
   - In `'auto'`, detects live Gamepad input vs. Keyboard/Mouse input and dynamically swaps interact prompts & HUD keycaps (`[F]` -> `[X]`, `[SPACE]` -> `[A]`, `[SHIFT]` -> `[B]`, `[R]` -> `[Y]`, `[E]` -> `[LB]`).
   - Can also be manually forced to `KB+MOUSE` or `XBOX / DECK` in `SETTINGS` (with instant visual refresh on Control Room prompts, interact pill, draft Reroll/Banish buttons, and HUD bars!).

---

## 4. Diegetic Control Room Overhead Station Signposts
Make the walkable 3D Security Room immediately intuitive in under 10 seconds with zero popup tutorial walls:
- Crisp chunky backlit enamel wall placards mounted above each physical Control Room station:
  - Lockers: **`SURVIVORS`**
  - Storefront Diorama: **`MALL UPGRADES`**
  - Corkboard: **`CODEX & LOG`**
  - Security Monitor Desk: **`CCTV MONITORS`**
  - PATROL Double Doors: **`ENTER MALL →`** (warm glowing green `OPEN` marquee bar pulsing gently above the doorway!)
- Ensure zero visual occlusion, zero Z-fighting, clean framing on `1280×720`, and zero banned UI copy (`"LET. THEM. EAT."` remains strictly reserved for 4/4 exterior doors breached!).

---

## 5. Debug & Automated Verification Hooks
### WebGL2 (`window.__LTE_DEBUG__`):
- `getSteamPolishState()` → `{ cctvActiveCams: 4, cctvFrameCount, cctvModalOpen, runHistoryCount, bestRun, settings: { shakeScale, showDamageNumbers, highContrastTelegraphs, inputGlyphMode }, activeGlyphMode, controlRoomSignposts }`
- `openCctvModal()` / `closeCctvModal()` / `selectCctvCam(idx)` (`0` = 2x2 quad, `1..4` = single cam)
- `setSteamSettings(patch)` (applies & persists `shakeScale`, `showDamageNumbers`, `highContrastTelegraphs`, `inputGlyphMode`)
- `seedSampleRunHistory()` (adds a realistic persisted run record w/ equipped HackJob + weapons + items for deterministic `RUN LOG` tab testing)

### Unity 6 (`Core/GameManager.cs`, `Data/GameData.cs`):
- `SteamPolishDebugState` + `DebugGetSteamPolishState()`, `DebugSetSteamSettings(float shakeScale, bool showDamageNumbers, bool highContrastTelegraphs, string inputGlyphMode)`, `DebugSeedSampleRunHistory()`.
- `Core/MetaProgression.cs`: persist `RunHistoryEntry` list (cap 10), `BestRunStats`, `ShakeScale`, `ShowDamageNumbers`, `HighContrastTelegraphs`, `InputGlyphMode`.
- `Mall/SecurityRoomLobby.cs`: live procedural 4-cam CCTV `Texture2D` feed on monitor wall + 5 crisp diegetic overhead station signposts + interactive CCTV station.
- `UI/GameHUD.cs`: `RUN LOG` 4th Codex tab, interactive CCTV 4-cam modal, expanded `SETTINGS` modal controls, dynamic KB+M / Xbox+Steam Deck glyph helper.
- `Player/PlayerController.cs` & `Horde/ZombieController.cs` & `Horde/HordeManager.cs`: wire `ShakeScale`, `ShowDamageNumbers`, and `HighContrastTelegraphs` into live camera shake, floating numbers, and telegraph ring colors!

---

## 6. Worker Ownership & Invariants
- `ux32-web`: `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/let_them_eat_3d.html` + byte-identical `/home/antigravity/LetThemEat/WebPrototype/index.html`.
- `ux32-unity`: `/home/antigravity/LetThemEat/Assets/Scripts/**` (only).
- `ux32-docs`: `DESIGN_NOTES.md`, `AGENTS.md`, `TASKS.md`, `META_PROGRESSION.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md`, `AGENT_COMMS/HANDOFFS/032-cctv-runlog-steam-ux.md`.
- `ux32-verifier`: Full Playwright QA (60+ assertions, 0 external CDNs, `DOMContentLoaded < 2.5s`, `gl.getError() === 0`, 5 live `1280×720` screenshots inspected via `view_file`: Control Room w/ live 4-cam CCTV wall & overhead signposts, CCTV 2×2 Monitor Modal, Corkboard `RUN LOG` Tab w/ Polaroid Shift Reports & Loadout Strips, Expanded `SETTINGS` Modal + Xbox/Steam Deck Glyphs, High-Contrast Colorblind Telegraph Combat), Unity 6 C# static audit, docs check, commit & push to `origin/main`.
