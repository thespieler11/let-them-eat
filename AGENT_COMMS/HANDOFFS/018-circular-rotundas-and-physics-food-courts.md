# 018 — Large Circular Rotunda Rooms, Kitchen-Counter Food Courts & Chaotic Physics Tables/Chairs/Trash Cans  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: SPEC]

User request (Priority #1 — Map & Interactive Chaos):
> "lets add large circle rooms too that can be in the center of intersections or at ends of corridoors. Circular rooms can either have more shops or have food courts. food courts should be counters with small employee area with the grills, fridges, etc and cash register on the counters. In the middle area of food courts there should be tables and chairs and garbage areas with are all have physics and can be pushed around or flipped over with lots of chaos"

## 1. Large Circular Rotunda Rooms (`CircularRotunda`)
- Build spacious **large circular rooms** (radius `~18–22u`, approximated cleanly with 12–16 faceted curved perimeter wall segments + circular recessed glossy floor inlay ring + overhead circular skylight/cove ring) placed procedurally at:
  - **Corridor intersections** (e.g., where the H-Mall parallel wings meet the crossbar, or mid-corridor junction hubs on `LONG_SPINE` / `ASYM_CROSS`), AND/OR
  - **Corridor branch ends** (as grand circular plazas branching off corridors — NEVER replacing any of the 4 required full-width `24u` daytime exterior doors!).
- Each circular rotunda is assigned one of two flavors:
  1. **`SHOP_ROTUNDA`**: ringed around its curved perimeter by 3–4 radial/curved specialty storefronts (with store cutaway & themed props) and a central decorative kiosk/bench island.
  2. **`FOOD_COURT_ROTUNDA`**: a grand circular Food Court hub ringed by fast-food vendor stalls, with the chaotic physics dining plaza in the middle!
- Guarantee **at least 2 circular rotundas per mall** (at least 1 `FOOD_COURT_ROTUNDA` + at least 1 `SHOP_ROTUNDA`) across ALL 3 mall layouts (`LONG_SPINE`, `H_MALL`, `ASYM_CROSS`), seamlessly wired into `MallNavGrid`, walkable zones, store cutaway, and minimap rendering (drawn as circular hubs on the minimap!).

## 2. Detailed Food Court Counters + Employee Kitchen Areas
Upgrade Food Courts (both circular `FOOD_COURT_ROTUNDA` and 2F Food Court terrace):
- Ringed by **3–5 themed fast-food vendor stalls** (`BURGER BLAST`, `SLICE KING`, `TACO FIESTA`, `WOK EXPRESS`, `PRETZEL HUT`), each featuring:
  - **Front service counter** with chunky **cash register(s)** (keypad, green LCD, drawer), tray stack, sneeze-guard glass, and bright menu board overhead.
  - **Small behind-the-counter employee kitchen area** (enterable through a side service gap!) stocked with:
    - **Stainless-steel flat-top grill** (with dark grill grate + subtle warm orange/amber glow & exhaust hood overhead),
    - **Tall silver commercial fridge / freezer** (with chrome vertical handles),
    - **Deep fryer / stainless prep counter** & stacked supply crates.
- Keep the **NO LOOT in Food Courts** invariant 100% strict (0 chests, 0 shrines!). Place the finite one-time food healing pickups (`Mall Pretzel`, `Pizza Slice`, `Combo Tray`, `Food Court Burger`) neatly on top of the vendor service counters so physics chaos in the dining center never buries or deletes your heals!

## 3. Chaotic Physics Props in Food Court Center (Tables, Chairs & Garbage Areas!)
Fill the middle dining area of Food Courts with **interactive physics props** (`PhysicsProp` — Unity: lightweight 3D rigidbody/impulse solver or `Rigidbody` + colliders; WebGL2: full 3D linear velocity `vx/vy/vz` + angular tumble `rx/ry/rz`, `vrx/vry/vrz`, gravity, floor bounce, friction, and prop-to-prop/wall collisions!):
- **Food Court Tables** (round or square tabletop + central pedestal leg — heavier, slide & tip/flip on hard impacts or explosions).
- **Food Court Chairs** (colorful plastic/metal dining chairs — light, scatter, spin, and flip wildly when bumped or blasted!).
- **Garbage Areas** (clusters of chunky mall trash cans with swinging flap lids + tray-return tops — tip over, roll, and scatter trash puffs when hit!).
- **Chaos triggers**:
  - **Player movement / Slide / Segway ramming**: smoothly pushes chairs/tables/trash cans out of the way (Segway & Slide send them flying & flipping with comic clatter SFX!).
  - **Weapons & Explosions**: Grenade Launcher, Pistol +PP, Metal of Honor, Shotgun, Chastity Belt, Brass Knuckles, and Horde Hoover apply strong radial/directional impulses + angular spin torque, launching tables, chairs, and garbage cans tumbling across the glossy white tiles!
  - **Romero zombies**: shambling zombies gently bump and tip chairs/trash cans as they swarm through the food court (never getting permanently stuck on them!).
  - **Audio**: crisp synthesized clatter/bonk/plastic-tumble SFX (`SFX.propClatter` / `AudioSynth.PlayPropClatter`, throttled so big explosions sound juicy, not clipping).
- Performance cap: pool/budget `~36–54` physics props across the mall's food courts so frame rate stays locked at 60 FPS with GPU instancing.

## 4. 2nd-Floor Perimeter Balcony Walkways (Hugging Corridors & Large Circular Rooms!)
Expand the 2nd floor (`Floor2Y = 8.8`) beyond the central Grand Court mezzanine so it feels like a true 2-story Woodfield / *Dead Rising* mall:
- **Corridor-perimeter 2F walkways**: narrow-to-medium elevated balcony catwalks (`~3.6–4.4u` wide) hugging BOTH outer perimeter edges of the long corridors (leaving the wide central corridor well open above Floor 1 so the concourse stays soaring & sunlit!).
- **Circular rotunda 2F ring walkways**: curved upper-level perimeter ring balconies hugging the outer walls of the large circular rotunda rooms (looking down over the central shop plaza or chaotic physics food court below!), smoothly bridged into the corridor 2F walkways and central Grand Court 2F mezzanine.
- **Glass railings + `RailingDiver` splats + Zero-Occlusion**:
  - Line the inner open-well edges of all 2F corridor & rotunda walkways with hoppable `0.92u` glass railings (`WallBox.IsRailing` / `w.isRailing`) so players can hop off ANY corridor or rotunda balcony down to 1F (capped `28–30 HP` fall damage) and `~34%` `RailingDiver` Romero zombies tumble off and **SPLAT** onto Floor 1 below!
  - Register all new 2F walkway decks, fascia, cove lights, and glass railings into `UpperFloorOccluders` / 2F sightline culling so Floor 1 sightlines and the below-2F camera (`camY <= 7.7u`) remain 100% unobstructed!
  - Add 2–4 secondary escalators/stairs at the rotunda/corridor hubs (outer-edge placed + occlusion-culled) so players & zombies can easily reach 2F walkways from multiple points in the mall, and include 2F corridor/rotunda walkways in `MallNavGrid` Floor 2 + occasional 2F corridor chests/kiosks.

## 5. Debug Helpers & Parity
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getMallDimensions()` -> includes `rotundaCount`, `rotundas` (array of `{type, x, z, radius}`), `physicsPropCount`, `floor2WalkwayCount`.
  - `getPhysicsProps()` -> array of `{id, kind, x, y, z, vx, vy, vz, flipped}`.
  - `blastPhysicsProps(x, z, radius, force)` -> debug impulse trigger for automated verification!
- Preserve ALL standing invariants (4× `24u` daytime one-way exterior doors, 4-door `LET. THEM. EAT. LEEEEEADDDDD` banner, Romero zombies, dynamic facing below-2F camera, store cutaway, chunky minimal UI, 9 weapons/9 HackJobs, Segways, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`, zero new CDNs).
