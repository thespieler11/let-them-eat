# Handoff 031 — Wave F (`T-034`): Mall Elite Zombie Archetypes & Dynamic PA Flash-Sale Events

[STATUS: DONE]

## Goal
Deepen moment-to-moment gameplay replayability and mall personality for our **\$15 Steam release** by adding:
1. **3 Distinct Romero-Paced Mall Elite Zombie Archetypes** (aligning with `BOARD.md` `T-005`) with sculpted organic non-blocky silhouettes, readable comic telegraphs, and fun spatial/weapon counterplay.
2. **Dynamic 90s Mall PA Announcements & Timed Flash-Sale Events** that crackle over the intercom and reward players for actively roaming across the giant mall (strictly NEVER spawning loot inside Food Courts!).

---

## 1. Three Mall Elite Zombie Archetypes (Sculpted Organic Rigs — Zero Roblox Blocks!)
All three archetypes keep the classic **George A. Romero** deliberate shambling pace (scaling smoothly with the 10-minute stage timer, never unfair twitchy sprinters), use our sculpted organic revolved body primitives (`capsuleGeo`/`taperTorsoGeo`/`sculptHeadGeo`/`bootGeo` in WebGL2; `ProceduralOrganicMesh` in Unity), cast real-time shadows, bleed dynamically, drop `2–4` XP coins on death, and are capped so regular mall-shopper shamblers always remain the majority of the horde (`<= 12%` of active horde, max `6–10` active elites scaling with stage/time).

### A. Shopping Cart Pusher (`CART_PUSHER`)
- **Spawn Window:** Starts appearing at `t >= 90s` in Stage 1 (or `t >= 35s` in Stage 2+).
- **Visual Silhouette:** Sculpted organic shopper zombie pushing a chunky tubular-chrome 3D shopping cart ahead of them (`~1.2u` wide, rounded wire basket frame, 4 caster wheels, bright grocery/cereal boxes stacked inside).
- **Combat Behavior:**
  - While the cart is intact in front, frontal bullets deal `65%` damage (`35%` bumper reduction + metallic *ting* sparks).
  - When within `6u..15u` of a player with an open lane (cooldown `7.5s`), emits a `0.7s` wheel-squeak telegraph (pulsing amber-gold lane arrow/flash + squeak SFX) and shoves the cart forward in a **straight bowling lunge** (`speed ~13.5u/s`, `~11u` travel, `0.9s` duration) that knocks nearby physics props/tables aside and pushes/damages a grounded player (`14 dmg` + shove) — **hopping with `[SPACE]` cleanly vaults over the rolling cart!**
  - Killing the Pusher decouples the cart, sending it tumbling/rattling briefly before settling/fading (`3.5s`).

### B. Food Court Fryer Brute (`FRYER_BRUTE`)
- **Spawn Window:** Starts appearing at `t >= 165s` in Stage 1 (or `t >= 60s` in Stage 2+, slightly higher weight near Food Courts & Rotundas).
- **Visual Silhouette:** Stocky, broad-shouldered chunky kitchen zombie (`1.22x` girth, sculpted stained apron torso, tall white pleated chef toque hat, carrying a sizzling chrome wire fryer basket with warm amber drip glow).
- **Combat Behavior:**
  - Slow, tanky Romero brute (`2.4x` base zombie HP, `0.88x` move speed).
  - Every `6.5s` when within `9u` of a player — AND always on death — winds up (`0.8s` sizzling amber ground telegraph ring) and splashes a **temporary Sizzling Fryer Grease Pool** (`3.0u` radius, `5.5s` lifetime, glossy bubbling golden-amber puddle with tiny rising steam puffs; capped at `8` active pools worldwide so performance stays locked).
  - Standing inside sizzling grease deals `6 dmg/s` tick damage (avoidable by moving/hopping/Segwaying around) and causes zombies knocked through it to slide slightly further. Unlike persistent blood puddles, grease pools shrink and vanish cleanly after `5.5s`.

### C. Mall Cop Riot Zombie (`RIOT_COP`)
- **Spawn Window:** Starts appearing at `t >= 240s` in Stage 1 (or `t >= 90s` in Stage 2+, plus boosted chance from breached exterior doors).
- **Visual Silhouette:** Chunky dark-navy mall security zombie wearing a rounded riot helmet with tinted acrylic visor, gold shoulder badge, and holding a curved-top chunky polycarbonate **"MALL SEC"** riot shield across its front.
- **Combat Behavior:**
  - Relentless slow march (`0.85x` speed, `2.1x` base HP, heavy frontal knockback resistance).
  - **Directional Shield:** Frontal cone (`±65°` from facing) reduces standard bullet damage by `60%` with bright blue-white ricochet sparks + metallic *clink* SFX.
  - **Rewarding Counterplay:**
    1. **Flanking / Behind (`> 65°` off front):** Full `100%` damage + **`1.25x` BACKSTAB CRIT** bonus (especially hilarious and tactical in 2P Co-op!).
    2. **Shield Breakers:** Explosives (`Grenade Launcher`, `Metal of Honor`), Flame (`Flame Thrower`, `Dragon's Breath`, `Horde Hoover`), melee (`Brass Knuckles`), and `Pistol +PP` bypass the frontal penalty completely AND shatter the riot shield permanently once the Riot Cop drops below `40%` HP (burst of flying acrylic shards + crack SFX!).

---

## 2. Dynamic 90s Mall PA Announcements & Timed Flash-Sale Events
Keep players actively exploring corridors, rotundas, and anchor stores across the giant mall rather than kiting in one spot!

- **Cadence:** First Flash Sale triggers around `75–90s` into a stage, then every `105–130s` thereafter (max `4` per stage). Automatically paused/suppressed if a **Stage Boss** is active or during **Overtime (`>= 10:00`)**.
- **Strict Non-Food-Court Invariant:** Flash-Sale crates MUST spawn inside or directly in front of a **Retail Shop / Anchor Store / Kiosk** — **STRICTLY NEVER inside a Food Court** (preserving zero loot in Food Courts 100%).
- **Crackling 90s PA Intercom Audio (`SFX.paChime` / `AudioSynth.PlayPaChime`):**
  - Warm nostalgic 3-note mall intercom chime (`E5 -> C5 -> G5`) with subtle speaker band-pass warmth & light click on open/close.
- **Hand-Inked Comic PA Banner (Non-Blocking, Auto-Dismiss `3.8s`):**
  - Compact tilted comic PA speaker ticker near top-center (below top HUD bar, never blocking vision or colliding with Boss Bar / HackJob Forge ceremony):
    - Header badge: `📢 MALL PA · FLASH SALE`
    - Copy: e.g. `FLASH SALE AT [STORE NAME]! 55S LEFT!` (NEVER uses `"LET. THEM. EAT."` or any banned tagline!).
  - When active, a tiny compact gold countdown pill (`🏷️ FLASH SALE · 42s`) sits neatly near the minimap edge (minimal, zero clutter).
- **World Visuals & Minimap Signal:**
  - **Golden Flash-Sale Register Crate:** Chunky glossy gold-and-magenta checkout chest with a tall translucent **golden spotlight beacon** (`18u` soft vertical beam) and floating rotating chunky price tag (`75% OFF`) visible down long mall corridors.
  - **Ambush Pack:** Spawns `6–9` mall-shopper zombies + `1` random Mall Elite guarding the store entrance (`+2` extra in 2P Co-op).
  - **Signal-Only Minimap:** Adds a pulsing **gold diamond/starburst tag** (rim-clamped when off-range) on the `172×172` minimap — still strictly NO regular zombies!
- **Opening & Rewards:**
  - Interact with `[F]` (P1) or `[H]` / Gamepad `X` (P2 in Co-op — still triggers P1 host's draft, preserving P2 strict support role!) within `3.6u`.
  - Grants:
    1. **Guaranteed High-Rarity Draft** (minimum `Good` Blue, boosted `Nice` Purple & `Oh wow.` Orange odds; strictly respects 2W/4I cap, available slots, and Stage-4 HackJob level gates!).
    2. **Instant Account Mall Bucks Jackpot:** `+25` to `+45 💵` (burst of gleaming bills/coins + register *ka-ching* SFX, persisted immediately to `meta.mallBucks`).
  - **Expiry:** If the `55s` countdown reaches `0`, plays a soft descending PA chime (`FLASH SALE ENDED!`) and despawns the crate cleanly with zero punishment.

---

## 3. Strict Invariants & Regression Guardrails
- **NO new base weapons or HackJobs** (still strictly 9 base weapons & 9 HackJobs).
- **NO loot in Food Courts** (verify `flashSale` coordinates NEVER overlap any Food Court radius!).
- **NO passive HP regen** (except `HUNKY SUIT`).
- **Clean UI copy:** `"LET. THEM. EAT. LEEEEEADDDDD"` appears ONLY when all 4/4 exterior doors are breached.
- **Zero external `<script src>` / CDN URLs** in `let_them_eat_3d.html` & byte-identical `WebPrototype/index.html`; `DOMContentLoaded < 2.5s`; `gl.getError() === 0`.
- **Stage 1–4 `runBalanceSimulation()` MUST pass (`passed === true`)** with elites enabled!
- **Both Solo & 2P Co-op (`Spec 030`)** MUST work cleanly with elites & Flash-Sale crates (P2 can trigger Flash-Sale crate opening -> P1 host gets the timed 30s high-rarity draft; Riot Cop flanking shines in 2P!).

---

## 4. Debug & Automated Verification Hooks
### WebGL2 (`window.__LTE_DEBUG__`):
- `getMallEventsState()` → `{ activeFlashSale, flashSaleStoreName, flashSaleTimeLeft, flashSalesCompleted, flashSaleInFoodCourt, activeElites: { cartPusher, fryerBrute, riotCop, total }, activeGreasePools, activeRollingCarts }`
- `spawnElite(type)` — spawns `'cart_pusher' | 'fryer_brute' | 'riot_cop'` `7u` ahead of P1 for deterministic testing & visual screenshots.
- `triggerFlashSale()` — triggers a live Flash-Sale event immediately (returning `{ storeName, x, z, inFoodCourt, timeLeft }`).
- `openActiveFlashSale()` — teleports near & opens active Flash-Sale crate to verify high-rarity draft + Mall Bucks jackpot cleanly.

### Unity 6 (`GameManager` + `Data/GameData.cs`):
- `MallEventsDebugState` struct + `DebugGetMallEventsState()`, `DebugSpawnElite(string type)`, `DebugTriggerFlashSale()`.
- `Horde/ZombieController.cs` & `Horde/HordeManager.cs`: `ZombieArchetype` enum (`Normal`, `CartPusher`, `FryerBrute`, `RiotCop`, `Mastermind`, `Boss`), sculpted organic rigs + chrome cart / fryer basket / polycarbonate riot shield visuals, rolling cart physics lunge, sizzling grease pool hazards, directional shield mitigation + flank crit + shield shatter.
- `Mall/MallEventManager.cs` (or integrated cleanly into `Mall/` + `Core/AudioSynth.cs` + `UI/GameHUD.cs` + `Combat/LootManager.cs`): 90s PA chime synth, comic PA banner, non-Food-Court Flash-Sale crate & golden beacon, minimap gold tag, high-rarity draft + Mall Bucks jackpot.

---

## 5. Worker Ownership
- `ev31-web`: `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/let_them_eat_3d.html` + byte-identical `/home/antigravity/LetThemEat/WebPrototype/index.html`.
- `ev31-unity`: `/home/antigravity/LetThemEat/Assets/Scripts/**` (only).
- `ev31-docs`: `DESIGN_NOTES.md`, `AGENTS.md`, `TASKS.md`, `META_PROGRESSION.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md`, `AGENT_COMMS/HANDOFFS/031-mall-enemies-and-flash-sales.md`.
- `ev31-verifier`: Full Playwright WebGL2 QA (50+ assertions + 5+ live `1280×720` screenshots inspected via `view_file` showing all 3 sculpted elites up close, grease pool, Flash-Sale beacon & comic PA banner, minimap gold tag, Solo & 2P Co-op parity), Unity 6 C# static/symbol audit, docs check, commit & push to `origin/main`.
