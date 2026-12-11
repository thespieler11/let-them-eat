# 017 — Dynamic Facing Camera, Store View Cutaway, Dynamic Store Shapes & Interiors (Shelves/Counters/Registers) + Procedural Mall Shapes  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User requests (Priority #1 — Map & Camera):
1. "work on a more dynamic camera that faces where the player is facing."
2. "avoid the smaller stores from obstructing the view."
3. "all stores should have much more dynamic shapes, also things like free standing shelves, counters, registers, etc."
4. "it doesnt necessarily need to be a cross shape for the map - it could be 3 short corridors with one loooong corridor with branching dead ends for bathrooms, etc, or like an H shape, we can be very flexible."

## 1. Dynamic Camera Facing Player Direction (`CAMERA_CONFIG` / `CameraConfig`)
- **Smooth auto-follow behind player facing**: the camera dynamically orbits its yaw (`camYaw` / `CameraYaw`) to look **in the direction the player is facing/moving**, looking over the player's shoulder/back toward the corridor ahead!
- **Anti-nausea / Kiting comfort**:
  - Smooth damped turn rate (`facingFollowSpeed ≈ 2.2–2.8 rad/s`, exponential smoothing).
  - **Backpedal guard**: when the player is walking mostly *backward* relative to the current camera (`dot(moveDir, camFwd) < -0.55`), do NOT whip the camera 180° around (lets you smoothly backpedal while shooting Romero zombies!). Auto-align engages cleanly when moving forward, strafing diagonally, turning down corridors, or riding a Segway!
  - **Manual override**: pressing `Q`/`E`, `LB`/`RB`, or RMB-drag manually rotates the camera and pauses auto-align for `manualOverrideHoldSec ≈ 2.0s` before gently resuming (tunable `cameraFollowFacing = true`).
- Preserve ALL existing dynamic camera behavior: stays **below `FLOOR2_Y`** (`≤ 7.7u`) on Floor 1 under 2F overhang, wings, and inside stores; opens up in the Grand Court atrium; rises cleanly on Floor 2; velocity lead-ahead; Segway speed zoom-out; wall pullback!

## 2. Store Obstruction Cutaway (Small Stores NEVER Block Player View!)
- Tag every store's structural walls, front mullions, awnings, and overhead marquee/signs with its `storeId` (plus an AABB per wall/facade segment).
- **Dynamic Camera→Player Store Cutaway (`checkStoreOcclusion` / `UpdateStoreOcclusion`)**:
  - Every frame, check all store wall/facade/awning/sign pieces against the camera→player sightline segment (and also check if the player is inside a store: hide/cut away the front/camera-side walls & overhead sign of the store the player is inside or directly behind!).
  - Keep floors, interior shelves, counters, registers, chests, pickups, and zombies **100% visible**!
  - Keep anti-flicker hysteresis (~`0.12s` grace) so walls don't strobe at doorway edges.
  - Combine seamlessly with the existing escalator & 2F deck sightline culling so neither stairs nor smaller stores ever block the player's view.

## 3. Dynamic Store Shapes & Rich Free-Standing Interiors
Replace uniform rectangular shoebox stores with **4 distinct dynamic store footprints** assigned procedurally across every corridor:
1. **L-Shaped Corner / Backroom Store**: main sales floor + deeper L-shaped wing/stockroom alcove with a secondary aisle & hidden chest spot.
2. **Recessed-Entry Showcase Store**: recessed glass vestibule entryway flanked by angled/stepped window display bays on both sides.
3. **Wide Open-Front Flagship**: extra-wide double-bay opening with central promotional island & twin checkout counters.
4. **Deep Split-Aisle Shop**: narrower storefront opening into a deeper two-aisle layout with back checkout counter.

**Free-standing interior fixtures** (properly spaced with ≥`2.6u` walkable aisle clearances & low-obstacle/nav-safe collision so players and Romero zombies weave around them cleanly!):
- **Free-standing double-sided gondola shelves** (wooden/metal frames stocked with colorful cartoon merchandise boxes/bottles).
- **Checkout counters with cash registers** (L-shaped or straight counter desk + chunky retro beige/charcoal cash register with tilted keypad, green price screen, cash drawer, and small impulse candy rack).
- **Store-themed free-standing islands**: round clothing racks & folded-shirt display tables (Clothing), glass display cases (Armory/Pawn/Toy), tall double-sided book stacks & reading desk (Bookstore), central arcade cabinet island (Arcade), vinyl listening tables (Music), sports gear island (Sports), tool/paint pallet islands (Hardware), pharmacy service counter & consultation booth (Pharmacy).

## 4. Flexible Procedural Mall Shapes + Branching Bathroom/Service Dead-Ends
Choose a procedural **Mall Archetype** from the seed (exposed in `getMallDimensions().layoutType` / `DebugGetMallDimensions`):
1. **`LONG_SPINE`** (asymmetric main strip): **1 loooong promenade corridor** (~`176u`) + **3 shorter corridors** (~`88–118u`), with **branching dead-end alcoves** off the long spine for **Mall Bathrooms (Restrooms)** (tiled floor, privacy stalls, sink counter + mirror, `"RESTROOMS"` sign, occasional cheeky chest/pickup!) and service/vending nooks.
2. **`H_MALL`** (H-shape mall): **Two long parallel North–South concourses** (West wing & East wing) connected by the central **Grand Court** East–West crossbar bridge, with all **4 full-width `24u` daytime exterior doors** at the 4 outer ends of the H-legs + branching restroom/vending dead-ends!
3. **`ASYM_CROSS`** (asymmetric 4-wing cross): 4 corridors of visibly varied lengths (`95u`–`176u`) + branching **Mall Bathrooms** & vending alcoves off the corridors.

**Non-negotiable invariants across ALL 3 mall shapes:**
- ALWAYS **4 full-width (`24u`) exterior glass entrance doors** with visible sunlit **daytime parking lots** outside and the **strict one-way player-trapped threshold** (player & Segways can NEVER exit even when open; zombies spawn outside and flood in; all 4 breached triggers **`LET. THEM. EAT. LEEEEEADDDDD`**).
- ALWAYS **Grand Court** with fountain (`0.85u` hoppable), 2F balconies (`Floor2Y = 8.8`), 4 outer-edge zero-occlusion escalators, **2 side-branched SEARS-style Anchor Dept Stores** (with crimson Risk Shrines), **2 NO-LOOT Food Courts** (1F & 2F with finite healing food), gated shuttered stores (`360 HP`), and Segways.
- Clean `MallNavGrid` & minimap scaling across all 3 archetypes.

## 5. Debug Helpers & Verification
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getMallDimensions()` -> includes `layoutType` (`'LONG_SPINE' | 'H_MALL' | 'ASYM_CROSS'`), `storeShapeCounts`, `bathroomCount`, `exteriorDoorCount: 4`, `exteriorDoorSpan: 24`.
  - `getCameraState()` -> includes `camYaw`, `facingYaw`, `followingFacing`, `occludedStores` (count/IDs of cut-away store walls).
  - `rerollMallWithLayout(layoutType)` (or deterministic seeds covering all 3 layouts for testing!).
- Keep ALL standing invariants intact (chunky minimal cartoon UI, Romero slow shamblers, 9 weapons/9 HackJobs, 2W/4I, small stackable pickups, gold XP coins, cartoon blood/VFX, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`, zero new CDNs).
