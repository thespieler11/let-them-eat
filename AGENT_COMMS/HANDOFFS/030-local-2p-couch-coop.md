# 030 — Local 2-Player Couch Co-op (Core Pillar: P2 Strict Support Role, Shared Loadout, 30s Timed Host-Only Drafts & Expensive Mall Bucks Revive)  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: SPEC]

User-confirmed core pillar (`META_PROGRESSION.md`):
- **Max 2 local players** (1 shared screen, Keyboard+Mouse for P1 + Gamepad for P2, or 2 Gamepads, plus a crisp `P2 JOIN` toggle/hotkey in the Control Room & keyboard-testing fallback `IJKL` + `U/O` for P2 so anyone can test solo or couch co-op instantly!).
- **Strict P2 SUPPORT role (NO choices in anything!)**:
  - P2 can move, shoot (clean 180° auto-fire cone using identical copies of the team's shared 2W/4I loadout!), open/collect chests & crates, pick up gold XP coins, smash breakable storefront glass & shutters, ride their own Segway, and heal separately at Food Courts (finite Food Court meals still shared across the run!).
  - **Every choice** (3-choice Level-Up/Crate drafts, HackJob decisions, Revive purchase, Control Room Lockers/Storefronts/Shift Tier/PATROL Door) is controlled **STRICTLY by P1 (Host)**. P2 inputs cannot select draft cards.
  - Starting loadout comes solely from **P1's selected survivor**; P2 gets a distinct cosmetic survivor rig (e.g., partner survivor outfit + crisp cyan `P2` overhead badge & ring so both players read effortlessly!).
- **Shared Team Loadout & Shared XP**:
  - One shared team XP bar, team level, max 2 weapons / 4 items / unlimited small stackable pickups. Both P1 and P2 wield live duplicates of the team's weapons (including HackJobs, Trikimbo 3rd arm, Guns Goro 4 arms, and independent per-player HP, position, Segway, and down state!).
- **30-Second Timed Co-op Drafts (`coopChoiceTimerSec = 30`)**:
  - In **2-Player Co-op**, every 3-choice draft shows a bold chunky comic **30s countdown bar** visible to both players (`30s` -> turns amber `< 10s` -> pulses crimson `< 5s`).
  - If time hits `0`, the game **auto-picks for the host** (weighted toward upgrading existing gear / HackJobs!).
  - **Solo runs remain completely untimed!**
- **Expensive Mall Bucks Revive (Real Progress Detriment!)**:
  - Reviving a downed teammate costs **account Mall Bucks (`💵`)** — deliberately **NOT cheap** (e.g. **`💵 120`** base + **`+60`** per additional revive in the same run + **`+40 × (stageIndex - 1)`** scaling with stage depth, deducted immediately from persistent account Mall Bucks!).
  - When P1 or P2 drops to `0 HP`, they enter a **DOWNED** kneeling state (cannot shoot/move) with a bold floating comic prompt **`[F] REVIVE — 💵 N`** (or `NOT ENOUGH 💵` if balance < cost). The living teammate walks within `~3.2u` and presses `[F]` (host confirms / living ally pays from account Mall Bucks) to revive them at `50%` Max HP with `2.5s` invulnerability + electric defibrillator burst!
  - If **BOTH** players are downed simultaneously (or the living player dies), the run ends immediately!
- **Dynamic Shared Co-op Camera + Horde Scaling**:
  - Shared camera frames the midpoint between P1 and P2, smoothly pulling distance back slightly (`+0..+9u` capped cleanly below `Floor2Y = 14.5u` on Floor 1!) when the two players separate, with a gentle soft leash (`maxCoopDist = 26u`) pulling P2 gently back if they drift too far apart (or snapping P2 to P1 across stage transitions & PATROL door exit!).
  - Co-op horde scaling: `+35%` zombie spawn rate & `+25%` zombie HP so 2 players feel intense and chaotic!
- **HUD & Lobby**:
  - Control Room shows a chunky **`2P CO-OP: OFF / ON`** toggle button (or P2 presses `Start`/`A` on Gamepad 2, or `[F2]` toggle) + spawns P2 standing right beside P1 in the Control Room!
  - Minimal top-left HUD adds a compact cyan **`P2` HP bar** tucked cleanly underneath P1's vitals ONLY when 2P Co-op is active (zero extra clutter in Solo!).
- **Debug Helpers & Parity**:
  - Expose `getCoopState()` (`{enabled, p2Active, p1Downed, p2Downed, reviveCost, reviveCount, coopChoiceTimerSec, sharedLoadout: true}`), `setCoopEnabled(bool)`, `downPlayer(1|2)`, `reviveDownedPlayer()` on `window.__LTE_DEBUG__` (and Unity `GameManager`).
- Preserve ALL standing invariants (0 external `<script src>`, fast boot `< 2500ms`, warm 4-biome skylight skybox, sculpted organic models, chunky 3D guns, real-time soft shadows, realistic architectural mall, hand-inked comic UI, destructible props/muzzle lighting/4-biome music, RC v1.0 8 survivors & 8 storefronts, strictly 9 weapons & 9 HackJobs, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`).
