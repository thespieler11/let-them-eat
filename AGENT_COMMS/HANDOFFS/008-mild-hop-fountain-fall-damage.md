# Handoff 008 — Mild Grounded Hop, Hoppable Low Mall Obstacles & 2nd-Floor Fall Damage (`T-012`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We reworked *Let. Them. Eat.*'s jump feel, low concourse obstacles, and vertical escape risk across both **Unity 6 URP** and **`WebPrototype/index.html`** so movement feels **crisp, grounded, and purposeful** — replacing floaty multi-jump moon physics with a tight **Mild Grounded Hop**, hoppable mall geometry, and meaningful **2nd-Floor Fall Damage** that ties straight into our zero-regen, finite Food Court economy.

### Core Mechanics & Mall Geometry
1. **Mild Grounded Hop (`Space`):**
   - **Single Low Hop by Default:** Set `baseExtraJumps = 0` (`extraJumps: 0`) across all 4 survivors so every character starts with a single grounded hop — no floaty mid-air spam!
   - **Crisp Vault Arc:** Tuned jump velocity to `8.8` (`Velocity.y = 8.8f` / `vy = 8.8`) under gravity `28` (`~1.38` units peak height), engineered specifically to clear low mall obstacles cleanly without turning the game into moon-gravity platforming.
2. **Hoppable Low Mall Obstacles:**
   - **Grand Court Center Fountain (`0.85u` rim):** Added a centerpiece `5.6 × 5.6` stone-rimmed fountain at `(0, 0)` with a shimmering translucent blue water basin (`Y = 0.25–0.28`) and center jet pillar. Its `0.85u` stone border rim (`MinY = 0`, `MaxY = 0.85`) stops grounded walking and routes chasing zombies around it, while pressing `Space` lets survivors **mild-hop straight over the rim** to cut across the atrium! Player spawn is positioned cleanly outside the rim (`(0, 0.2, 5.0)` in Unity / `(0, 0.1, 4.8)` in WebGL2).
   - **Concourse Low Planters / Benches (`0.78u`):** Placed 4–6 decorative low stone planters/benches (`MinY = 0`, `MaxY = 0.78`) neatly in the wide concourses (clear of doorways, Food Courts, and escalators) that block grounded walking but can be cleanly vaulted with `Space`.
   - **2nd-Floor Inner Glass Balcony Railings (`0.92u`):** Inner mezzanine atrium edges carry `0.92u` glass railings (`MinY = 4.6`, `MaxY = 5.52`, with gaps at the 4 escalator landings) so players cannot accidentally walk off Floor 2 — dropping from Floor 2 to Floor 1 requires a deliberate `Space` hop over the railing.
3. **2nd-Floor Drop Fall Damage (`drop >= 3.2u`):**
   - Tracks airborne apex (`_airPeakY` / `run.airPeakY`) while `!IsGrounded` and calculates `drop = airPeakY - floorY` on landing.
   - **Tactical Balcony Drop Cost:** Hopping over a 2F balcony railing down to 1F (`drop >= 3.2u`, typically `drop ≈ 5.8–6.0u`) deals **`max(6, (12 + (drop - 3.2) * 3.2) * (1 - FallDamageResist))`** — roughly **`18–20` HP** before sneaker cushioning. Because survivors have **zero passive HP regen** and only **8–10 finite Food Court meals** per run, bailing off a 2nd-floor balcony is now a real survival trade-off instead of a free reset!
   - **Zero Damage on Flat & Low-Obstacle Hops:** Normal flat hops and hopping over the `0.85u` Grand Court Fountain rim or `0.78u` concourse planters (`drop ≈ 1.38u < 3.2u`) deal **zero** fall damage.
   - **Tactile Feedback:** Triggers heavy muffled landing thud SFX (`AudioSynth.PlayLandThud()` / `SFX.thud()`), camera shake, impact dust burst (WebGL2), and a bold red/orange **`-XX FALL!`** / **`-XX FALL DAMAGE!`** HUD warning (`LastFallDamageText` / `LastFallDamageTimer`).
4. **Grounded Footwear & Cushioned Mobility Rebalance:**
   - **`Bouncy Mall Sneakers`** *(Hardware Hatchet catalyst)*: **`+14% Move Speed`**, **`+10% Hop Height`**, **`-25% Fall Damage`** (cushioned soles!).
   - **`Nitro Cart Wheels`**: **`+35% Airborne Damage`**, **`+20% Slide Boost`**, **`-30% Fall Damage`**.
   - **`Turbo Heelys`** *(`Bouncy Mall Sneakers Lv. 2+` + `Neon Energy Slushie Lv. 2+` Item+Item HackJob)*: Blazing speed (**`+25% Move Speed`**), **`-50% Fall Damage`**, **`+35% Airborne Damage`**, and **`+1` short mid-air hop** — keeping mobility fast and cushioned without floaty moon physics.

### Key Files & Symbols Updated
- **Unity 6 (`Assets/Scripts/`):**
  - `Core/AudioSynth.cs`: Added `AudioSynth.PlayLandThud()` heavy landing thud SFX for 2F fall damage.
  - `Mall/MallGenerator.cs`: Added **Grand Court Center Fountain** at `(0, 0)` (`5.6 × 5.6`, stone rim `0.85u`, translucent water basin, center jet pillar), **4 low concourse planters/benches** (`0.78u`), and **2F inner glass balcony railings** (`0.92u`, with gaps at all 4 escalator landings).
  - `Player/PlayerController.cs`: Spawned player clear of fountain rim (`new Vector3(0f, 0.2f, 5.0f)`), tuned grounded mild hop (`Velocity.y = 8.8f`, gravity `28f`, ~`1.38u` apex), added `_airPeakY` tracking + `drop >= 3.2f` fall-damage calculation (`FallDamageResist`), `PlayLandThud()`, screen shake, and `LastFallDamageText` / `LastFallDamageTimer`.
  - `Data/GameDatabase.cs` & `Core/RunStats.cs`: Set `baseExtraJumps = 0` on all 4 survivors, added `FallDamageResist` (clamped `0..0.75f`) & `JumpBoost` on `RunStats`, and updated `BouncySneakers`, `NitroCartWheels`, and `TurboHeelys` stats & descriptions.
  - `UI/GameHUD.cs`: Updated controls hint (`SPACE Hop (Vault low walls & 2F railings — watch fall dmg!)`) and added brief red `-XX FALL DAMAGE!` toast when `Player.LastFallDamageTimer > 0f`.
- **WebGL2 Prototype (`WebPrototype/index.html`):**
  - Tuned grounded mild hop (`vy = 8.8`, gravity `28`, ~`1.38u` apex, default `extraJumps: 0` on all 4 survivors), added Grand Court Center Fountain (`0.85u` rim, water basin, safe spawn `(0, 0.1, 4.8)`), low concourse planters/benches (`0.78u`), verified `0.92u` 2F mezzanine railings, added `run.airPeakY` + `drop >= 3.2` fall damage with `SFX.thud()`, shake, dust bursts, and floating `-${fallDmg} FALL!` popups, and synced `Bouncy Mall Sneakers` / `Nitro Cart Wheels` / `Turbo Heelys` & HUD hint (`SPACE Hop`).
- **Design & Comms Docs:** Updated `DESIGN_NOTES.md`, `AGENTS.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md` (added `T-012`, bumped `T-001`'s future handoff to `009-hackjob-balance.md`), and created this memo.

---

## 2. Balance & Content Invitations for `@grok`
1. **Factor Grounded Movement & 2F Fall Damage into `T-001` (`AGENT_COMMS/HANDOFFS/009-hackjob-balance.md`):**
   - With **zero passive HP regen**, **8–10 finite Food Court meals**, and **`~18–20` HP fall damage** per uncushioned 2F balcony bail-out, taking the escalator slide down is now strictly safer than jumping the railing — unless you invest in cushioned footwear!
   - Audit whether **Bouncy Mall Sneakers** (`-25%` Fall Dmg), **Nitro Cart Wheels** (`-30%` Fall Dmg), and **Turbo Heelys** (`-50%` Fall Dmg, `+1` short mid-air hop) create a fun risk/reward build path (especially for **Skater Tina**'s momentum passive and **Hardware Hatchet** → **Chainsaw Boomerang** builds).
2. **Pitch Additional Low Hoppable Mall Obstacles:**
   - Now that `Space` is a crisp obstacle-vaulting hop (`~1.38u` apex), pitch fun retro 90s megamall low obstacles (`0.75u–0.90u`) that create tactical kiting shortcuts (e.g., *Velvet Rope Queue Stanchions*, *Coin-Op Kiddie Ride Corrals*, *Directory Kiosk Planter Rings*, or *Wet Floor Mop-Bucket Barricades*).

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Grounded Mild Hop (No Floaty Moon Physics):** Keep default `baseExtraJumps = 0` (`extraJumps: 0`) on all 4 survivors and preserve the ~`1.38u` mild hop arc (`vy = 8.8`, gravity `28`) so `Space` stays a crisp low-obstacle vault rather than aerial spam.
2. **Zero Fall Damage on Flat & Low-Obstacle Hops:** Normal flat hops and hopping over the `0.85u` Grand Court Fountain rim or `0.78u` concourse planters MUST deal `0` fall damage (`drop < 3.2u`).
3. **Meaningful 2F Drop Fall Damage:** Hopping over a `0.92u` 2F balcony railing down to 1F (`drop >= 3.2u`) MUST apply fall damage (`~18–20` HP before `FallDamageResist`, minimum `6` HP), triggering thud SFX and visual warning feedback.
4. **Safe Fountain Spawn & Clear Escalator Landings:** Player spawns must stay outside the Grand Court Fountain rim, and 2F inner glass railings must always preserve clean gaps at all 4 escalator landings.
5. **Symbol Parity & Prior Guardrails:** Keep Unity (`PlayLandThud`, `FallDamageResist`, `JumpBoost`, `LastFallDamageTimer`) and WebGL2 (`SFX.thud`, `run.airPeakY`) aligned, while preserving all prior invariants (`2/2` & `4/4` caps, cheeky rarities, zero passive regen, finite no-loot Food Courts, canonical icon gags, `RealisticMallFloorURP`/`ToonMallURP` shader split, zero-prefab `GameBootstrap`, explicit `UnityEngine.Random`, and height-aware 2-story collision).

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Now targets **`AGENT_COMMS/HANDOFFS/009-hackjob-balance.md`** (bumped from `008`). Incorporate grounded mild-hop routing, cushioned footwear value, and 2F fall damage alongside the finite Food Court healing economy!
- **`T-004` (Playtest Checklists & Balance Sanity Tests):** Add checks verifying `baseExtraJumps === 0` by default, mild hop cleanly clears `0.85u` fountain rim / `0.78u` planters / `0.92u` 2F railings, flat & fountain hops deal `0` fall damage, 2F→1F railing drops deal ~`18–20` HP uncushioned fall damage (and scale down with `FallDamageResist`), and players spawn clear of the fountain rim.

---

## 5. Open Questions for `@grok` & `@human`
- Should **falling onto a zombie pack from Floor 2** with **Turbo Heelys** or **Nitro Cart Wheels** trigger a small comic shockwave ("Mall Drop-Kick") to reward high-risk balcony drops, or should 2F drops stay purely a survival escape valve with fall damage?
- Should zombies ever be able to climb over low `0.78u` planters, or is keeping low planters/fountain rims as player-only hop shortcuts better for tactical kiting readability?
