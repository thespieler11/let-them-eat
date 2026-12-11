# 014 — Larger Mall Scale, Dynamic Below-2F Camera, Clear Escalator Sightlines & Romero Zombies  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User request (Priority #1 — Game Bones & Map):
> "map is currently too small. second floor stairs should never block player view, infact the player or the mall itself should be scaled up. Camera should follow below the second floor and be dynamic. Zombies move too fast, they shoul be like john romero zombies."

## 1. Mall Scale-Up (Sprawling 2-Story Mall)
Scale the **mall itself** up (keep the player ~1.8u tall so the mall feels genuinely massive, like Woodfield / Mall of America):
- `halfExtent`: `74` → **`118`** (~1.6× linear, ~2.55× playable floor area; 236×236 footprint).
- `FLOOR2_Y` (2nd-floor deck height): `4.6` → **`8.8`** (nearly 2× ceiling clearance on Floor 1 so the camera physically fits underneath the 2nd floor!).
- `wellHalf` (open Grand Court central atrium well): `11.5` → **`18.0`** (36×36 open center).
- `mezOuter` (2nd-floor mezzanine outer edge): `20.5` → **`31.0`** (13u-wide 2F balconies).
- `wingHalfW` (4 concourse wings half-width): `7.6` → **`12.0`** (24u-wide grand concourses).
- Scale inline stores, anchor department stores, food courts (1F + 2F), fountain, planters, double glass doors, gated stores, Segway spawn points, and chest/shrine/miniboss spawn distances proportionally to the larger layout so no store/prop clips walls or floats.
- Update `MallNavGrid` cell size (e.g. `2.2–2.5u`) so the enlarged `236×236` mall keeps a fast ~100×100 grid with clean pathfinding across both floors and escalators.
- Keep mild hop (`vy ≈ 8.8`, `g ≈ 28`, ~1.38u apex) and hoppable fountain rim (`0.85u`) / planters (`0.78u`) / 2F railings (`0.92u`) intact! For the taller `8.8u` 2F→1F drop, cap player fall damage at a fair chunk (e.g. **24–32 HP**, never instant-kill) while keeping `railingDiver` zombies splatting to death on Floor 1 impact.
- Scale minimap / radar world-to-UI range to match `halfExtent = 118`.

## 2. Escalators / 2nd-Floor Stairs Never Block Player View
- Reposition & proportion the 4 criss-cross escalators along the outer corners/edges of the enlarged `wellHalf = 18.0` atrium well, with smooth gentle slopes spanning `0 → FLOOR2_Y (8.8)`.
- **Zero-occlusion rule**: 2nd-floor stairs/escalators and 2nd-floor deck/railings must NEVER block the player's view:
  1. Because the dynamic camera follows **below** `FLOOR2_Y` on Floor 1 (see §3), the 2F deck stays above the camera.
  2. Add an explicit **sightline occlusion check** between camera and player: if any escalator or 2F deck/railing geometry intersects the camera→player segment (or overhangs directly between camera and player while player is on Floor 1), smoothly **fade/hide or step-clip** that occluding escalator/2F piece (or pull the camera clear of it) so the player and nearby zombies remain 100% unobstructed at all times!

## 3. Dynamic Below-2F Camera
Replace the static fixed-height overhead boom with a **dynamic, damped camera** (tunables in `CAMERA_CONFIG` / `CameraConfig`):
- **Below 2nd floor on Floor 1**: when the player is on Floor 1 (`playerY < FLOOR2_Y - 1.5`), keep the camera dynamically **below the 2nd floor** (`camY <= FLOOR2_Y - 1.1`, i.e. `≤ 7.7u`) whenever the player is under/near the 2F mezzanine overhang, inside concourse wings, or inside stores (`targetPitch ≈ 26°–34°`, `targetDist ≈ 13–16u`).
- **Open Grand Court Atrium breathing room**: when the player is out in the open central atrium well (no 2F slab overhead), smoothly glide up slightly (`camY ≈ 10.0–12.5u`, `targetPitch ≈ 36°–42°`, `targetDist ≈ 17–20u`) — while still ray/box-checking against escalators and 2F edges so nothing ever clips into view.
- **On Floor 2 (`playerY >= FLOOR2_Y - 1.5`)**: smoothly elevate above the 2nd floor (`camY ≈ FLOOR2_Y + 8.5–11.5u`, `targetPitch ≈ 38°–44°`, `targetDist ≈ 16–19u`), staying below the 2F roof/skylight (`FLOOR2_Y + 7.5` or higher roof `FLOOR2_Y + 13` so 2F camera never clips ceiling).
- **Dynamic feel**: smooth exponential damping on position/height/pitch/dist (no harsh snaps), subtle **movement velocity lead-ahead** (`~1.5–2.5u` in move/aim direction), and gentle **speed zoom-out** when riding a Segway (`+2.0–3.0u` dist). Wall/pillar collision pullback so camera never clips behind walls.
- Q/E (and LB/RB) yaw rotation still works seamlessly.

## 4. George A. Romero (*Dawn of the Dead*) Zombies
Zombies are now **slow, shambling, relentless mall zombies** (NO fast sprinting!). Put all speeds in data/config (`ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`):
- **Shambler (classic)**: `1.8 – 2.3 u/s` (down from ~4.5–4.8)
- **Lurcher (slightly brisker, formerly sprinter)**: `2.5 – 3.1 u/s` (down from ~7.4–8.1; still noticeably slower than a walking player!)
- **Heavy / Brute**: `1.4 – 1.8 u/s` (down from ~3.8–4.3)
- **Ankle-Biter / Small**: `2.2 – 2.7 u/s` (down from ~6.8–7.4)
- **Minibosses**: `1.9 – 2.6 u/s` (unstoppable slow juggernauts, down from ~4.1–6.2)
- **Shambling gait**: slower, heavier side-to-side sway and forward-reaching arms with slight uneven foot-drag bob so they visually *shamble* like Romero zombies.
- **Relentless horde pressure**: bump spawn/active caps slightly (~+20%) and spawn around the player's current mall zone (with offscreen/wing spawns) so the bigger mall always feels alive with creeping, closing-in crowds!

## 5. Debug Helpers & Parity
- Expose on `window.__LTE_DEBUG__` (and matching `Debug*` in Unity): `getMallDimensions()` (`{halfExtent, floor2Y, wellHalf, mezOuter, wingHalfW}`), `getCameraState()` (`{pos, pitch, dist, underFloor2, occludedEscalators}`), `getZombieSpeeds()` (sample of active zombie speeds + config).
- Keep all standing invariants intact: 2W/4I, 9 weapons & 9 HackJobs, slot-free small chest pickups, Food Courts (no loot, finite heal), Segways, hop/stumble/2F splat, shutters, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`.
