# 020 — Mega-Scale Mall (Sprawl, Width & Tall Ceiling for Rock-Steady Camera), Airtight Map Containment, Pitch-Black Exterior Void & Dynamic Blood  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: SPEC]

User playtest feedback (Priority #1 — Map, Camera & Juice):
> "it should not be possible to exit the map. The player should start the game in the control room, character select happens in the lockers at the control room. We need to nail the camera and I wonder if the solution is to scale the map up to be much larger, both in sprawl, width but also vertical height. The outside the map areas should be black and not visible. I really like your tiles. Blood needs to be dynamic."

*(Note: Walkable Control Room + Locker character select is being folded into spec `019`. Preserve the extruded pillowed medium-gloss white ceramic floor tiles from `018` untouched — the user loves them!)*

## 1. Mega-Scale Mall (Sprawl, Width & Tall Vertical Height -> Rock-Steady Camera!)
Scale the entire mall architecture up dramatically so the camera fits effortlessly underneath the 2nd floor **everywhere** with ZERO ducking, pumping, or cramped angles:
- `HalfExtent`: `196` → **`250`** (500×500 sprawling mall footprint!).
- `Floor2Y` / `FLOOR2_Y` (2nd-floor ceiling height): `8.8` → **`14.5`** (huge cathedral-like mall ceiling height on Floor 1! 2F roof at `Floor2Y + 13.5 = 28.0`!).
- `wingHalfW` (corridor half-width): `12.0` → **`17.0`** (`34u`-wide grand corridors — wide enough for sweeping camera angles, giant Romero hordes, Segways, and flanking!).
- `wellHalf` (central Grand Court open atrium well): `18.0` → **`25.0`** (50×50 central plaza), `mezOuter`: `31.0` → **`41.0`**, 2F perimeter walkways `~5.2u` wide, circular rotundas radius `~24–26u`, exterior corridor-end doors full-width **`34u`** (`wingHalfW * 2`)!
- Store ceilings & doorway openings scaled proportionally taller (`~9.5–10.5u` store height, `~7.5u` wide entrances) so smaller stores feel roomy and open.
- **Nailed, Rock-Steady Aim-Pointing Camera (`CAMERA_CONFIG` / `CameraConfig`)**:
  - Because `Floor2Y = 14.5`, a single consistent, comfortable angled camera (`camY ≈ 11.0–11.6` above current floor, `pitch ≈ 36°`, `dist ≈ 18.0–19.0`) stays **comfortably below the 2nd floor EVERYWHERE on Floor 1** (wings, rotundas, under balconies, AND inside stores) with **ZERO vertical bobbing or height-pumping**!
  - **Points where the player is pointing (Aim Look-Ahead, zero dizzy yaw-spin!)**: keep `camYaw` rock-steady (manual `Q`/`E`/`LB`/`RB`/RMB only — NO dizzying automatic yaw spinning on WASD!), and smoothly pan the camera's look target **toward where the player is pointing/aiming** (`aimLookAheadMax ≈ 3.8u`, smoothly damped `aimLookDamp ≈ 4.5`) so the camera always looks ahead down the corridor in the exact direction you're aiming without ever swinging or causing motion sickness!
  - Smoothly rises by `Floor2Y` ONLY when riding an escalator up to Floor 2 (`camY ≈ Floor2Y + 11.0`), with calm critically damped tracking and capped screen shake.
- Scale `MallNavGrid` cell size (`~4.4–4.6u` for ~`112×112` grid) and minimap range to `HalfExtent = 250`. Keep player 2F drop fall damage fairly capped (`~30 HP`, never instant-kill) while `RailingDiver` zombies still SPLAT to death on Floor 1 impact.

## 2. Airtight Map Containment (100% IMPOSSIBLE to Exit the Map!)
Fix every possible corner/wall/rotunda/doorway leak so the player (on foot, hopping, sliding, or on a Segway) can **NEVER** exit the playable mall interior:
- **Authoritative Walkable-Region Containment (`clampInsideMallInterior` / `ClampPlayerToWalkableInterior`)**:
  - Maintain an explicit list of every playable interior rectangle/circle (`walkableZones`: Grand Court, all corridor segments, circular rotundas, all inline store footprints including L-wings/recessed entries, bathrooms, vending nooks, side Anchor Dept Stores, Food Courts, and 2F decks/escalators).
  - After every player/Segway movement step (including slides, hops, knockback, and Segway dismounts!), verify the player's `(x, z)` is strictly inside the union of interior walkable zones (inset by `playerRadius` from all exterior walls & open exterior glass-door thresholds). If ANY edge case pushes the player outside, **immediately clamp/project back to the nearest valid interior point** (or last valid interior position)!
  - Verify programmatically across all 4 open exterior doors, rotunda seams, L-store corners, and corridor intersections that it is mathematically impossible to leave the mall.

## 3. Pitch-Black Void Outside the Map (No Visible Unfinished Exterior Bleed!)
- Set WebGL2 `gl.clearColor(0, 0, 0, 1)`, Unity `Camera.backgroundColor = Color.black` (`CameraClearFlags.SolidColor`), and distance/void fog outside the mall walls to **pure pitch black `#000000`**!
- Add solid opaque **pitch-black exterior void skirts/back-caps** outside all mall perimeter walls, behind store back walls, and beyond the map edges so the player NEVER sees grey/blue/sky void or unfinished wall backsides outside the mall!
- Keep the sunlit daytime exterior **strictly framed behind the 4 full-width exterior glass doors** (boxed inside enclosed light-tight daytime vestibule backdrops so no bright sky leaks out around the edges of the mall!).

## 4. Dynamic Organic Blood (Directional Splatter, Spreading Ooze & Bloody Footprints!)
Keep our persistent pooling blood puddles (`018`) and make blood feel **truly dynamic and visceral**:
- **Directional impact splatter**: when a bullet/pellet/melee/explosion hits or kills a zombie, launch **directional blood droplets & elongated streaks** flying along the *impact velocity vector* (splattering on the white tiles behind the zombie, not just straight under its feet!).
- **Dynamic oozing/spreading animation**: newly spawned blood pools start small and **dynamically ooze/spread outward** over `~1.0–1.5s` (`targetRadius` with smooth ease-out expansion) and **irregular multi-lobe organic shapes** (main glossy wet crimson pool + 2–4 offset satellite splatter droplets so no two puddles look like identical circles!), continuing to **merge & grow** persistently (`~500` cap, never auto-fading during the run!).
- **Bloody footprints**: when the player or a Romero zombie walks through a wet blood puddle, they pick up `bloodySteps = 4–6` and leave faint, fading **crimson footprints** on the white beveled tiles for the next few steps!

## 5. 10-Minute Pacing Curve, Swarmy Flanking AI, Non-Linear XP Drops & 10:00 Overtime Masterminds
Tune horde pacing (`PACING_CONFIG` / `PacingConfig`) so a full run targets **~10 minutes** and finishes in a white-knuckle crunch even with a maxed-out build + HackJobs:
- **Difficulty curve (`0:00 → 10:00`)**:
  - **Quantity first + moderate HP ramp**: spawn rate and active horde cap ramp steeply across 0–10 min, while zombie HP scales moderately (`~1.0×` at 0:00 → `~2.4×` at 10:00) so hordes get thick AND meatier.
  - **Non-linear XP Coin drop taper**: NOT every zombie drops an XP coin! Drop chance tapers down smoothly as run time / active horde rises (e.g. `~85%` at 0:00 → `~48%` at 5:00 → `~22%` at 10:00; always `100%` on Minibosses & Masterminds) so massive late-game swarms do NOT linearly over-level the player!
  - **Timer-based speed ramp**: zombies start **extra slow Romero shamblers** at `0:00` (`~0.80×` base, e.g. `1.4–2.4 u/s`) and gradually accelerate with the timer up to **`~1.55×`** by `10:00` (relentless fast-shambling pressure by minute 8–10, still never unfair teleport-sprinters!).
- **Swarmy, Spread-Out Zombie Steering (NO More Single-File Conga Lines!)**:
  - Give each zombie a persistent organic **flanking angle bias** (`flankAngle ∈ [-0.85, +0.85] rad` that slowly drifts with a per-zombie phase) blended in when `distToPlayer > 4.5u` so hordes fan out wide across corridors and rotundas to **encircle and surround** the player instead of marching in a single straight line!
  - Increase **boids zombie-to-zombie separation repulsion** (stronger radial spread within `~1.7u` neighbor distance) + slight organic weave noise so packs look genuinely chaotic and swarmy!
- **10:00 Overtime — MASTERMIND ZOMBIES!**:
  - At **`10:00` (`600s`)**, spawn the first **MASTERMIND ZOMBIE** (distinct towering crowned/brainy undead silhouette, pulsing crimson-violet psychic aura ring on the floor, dramatic comic banner toast **`OVERTIME — MASTERMIND!`** + horn SFX).
  - **Mastermind Buff Aura (`radius = 18u`)**: all zombies within `18u` of any living Mastermind gain **`+45%` movement speed**, **`35%` damage reduction (armor)**, and a visible pulsing violet-crimson rim glow!
  - **Escalating Overtime**: after `10:00`, **additional Masterminds keep spawning** on an accelerating interval (`45s → 35s → 25s → 18s`) until the player is finally overrun!

## 6. Seamless Attached Security/Control Room (Open Door -> Run Starts Immediately!)
Make the Security/Control Room **physically attached to the mall** (tucked cleanly off the Grand Court perimeter with a heavy reinforced **`PATROL` Security Door** leading directly onto the Grand Court glossy white tiles!):
- On boot / after a run, the player spawns **physically inside the Control Room** with the PATROL door closed, run timer paused (`00:00`), gameplay HUD hidden, and zombies already visibly roaming the mall (on the CCTV monitors!).
- Inside the Control Room, walk to `[F] LOCKERS` (Character Select w/ 4 portraits), `[F] UPGRADES` (Mall Bucks Storefront Rentals), or `[F] CODEX` (HackJob Codex & Shift Checklist).
- Walking up to the **PATROL Door** and opening it (`[F]`) **flings the physical door open straight into the live 3D mall and starts the run IMMEDIATELY** with zero loading screen or teleport jump — the player walks straight out through the doorway into the Grand Court, the HUD snaps in, the 10-minute timer starts, and once the player steps out past the threshold the heavy PATROL door **slams shut behind them** so you can't camp inside the Control Room mid-run!

## 7. Debug Helpers & Parity
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getMallDimensions()` -> `halfExtent: 250`, `floor2Y: 14.5`, `wingHalfW: 17`, `exteriorDoorSpan: 34`.
  - `isInsidePlayableMall(x, z)` -> boolean containment check.
  - `getBloodDecals()` -> `{count, persistent: true, maxRadius, spreadingCount, footprintCount}`.
  - `getPacingState()` -> `{elapsedSec, overtime, xpDropChance, speedMult, hpMult, mastermindCount, buffedZombieCount}` + `setElapsedTime(sec)` / `spawnMastermind()` for automated verification!
- Preserve ALL standing invariants: **exact extruded pillowed medium-gloss white ceramic floor tiles** from `018`, KayKit CC0 3D models, 4 cartoon portraits, walkable Control Room + Locker character select, circular rotundas, kitchen-counter physics Food Courts, 2F perimeter walkways, 4-door `LET. THEM. EAT. LEEEEEADDDDD` banner, Segways, 9 weapons/9 HackJobs, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`, zero new CDNs.
