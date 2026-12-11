# 024 — Zombieville 3D × Minigore Chunky Animated Models, Real-Time WebGL2 Shadows & Mall Architecture Overhaul, Grand Wide Staircases w/ Landings, Wider 2F & Realistic Segway Momentum  [DONE — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User direction:
> "Decent, I like the auto shooting in a 180 arc. Zombie models need work, also animations of some kind. Same with the player character. /swarm mall still needs a ton of work. Ramp to second floors should be stair cases with landings and be much wider, at least as wide as the 2nd floor balcony (which is still on the small side. We need to avoid the voxel/roblox look. We want cartoony but with realistic elements such as blood, cartoon models but with shadows and depth and a thickness to it. I dont like the slim models. The segway should also not be so quick and easy to use. It should make large arc turns with momentum to it. It should be great for straight line movement. Think about real world dynamics of the segway. I want the swarm to spend a ton of time enhancing the procedural mall and graphics of the mall. Its chunky cartoon thick concept, leaning into the aesthetic of Zombieville 3D here and Minigore games."

## 1. Chunky *Zombieville 3D × Minigore* Characters & Zombies + Full Articulated Animations (NO Slim Models, NO Sharp Voxel Cubes!)
Replace the slim Quaternius humanoid/zombie silhouettes with **thick, chunky, beveled/rounded *Zombieville 3D × Minigore* articulated 3D rigs** (smooth rounded-box / chamfered-pill meshes with curved corners, thick beveled normals, subtle comic rim lighting & deep shadow contrast — ZERO sharp Roblox cubes and ZERO thin spindly limbs!):
- **Chunky Proportions (`~1.95u` tall hero, `~1.9–2.1u` zombies)**:
  - **Oversized expressive sculpted rounded head** (`~36%` of body height — Minigore/Zombieville signature!), chunky brow ridge, deep comic eyes, expressive face details (Chef Buck's huge curled mustache & plump crooked chef toque; Sgt. Slaw's square jaw, aviator shades & thick police cap; Vex's spiky hair, cheek band-aid & backwards cap; Skater Tina's chunky knit yellow beanie & oversized punk hoodie).
  - **Thick, sturdy rounded torso & beefy chunky limbs** (shoulders, forearms, chunky boots/sneakers, backpacks/holsters/aprons/belts) with **dark-ink rim depth & real-time cast shadows**!
- **Full Articulated Multi-Part Animations (BOTH WebGL2 and Unity 6!)**:
  - **Survivors**:
    - *Idle*: rhythmic chest/head breathing bob, subtle weapon readiness sway, gentle head look.
    - *Run*: energetic articulated leg stride (thigh/boot swing), counter-swinging shoulders/arms, crisp vertical stride bounce, subtle forward sprint lean, footstep dust puffs.
    - *Hop / Slide / Segway*: tucked knees during hop, dramatic low knee-slide pose, planted-stance forward/backward gyro pitch lean & turn banking on Segway.
    - *Combat*: crisp dual-wield gun recoil kick, shoulder jolt, hit-flash stagger.
  - **Romero Zombies (Shambler, Lurcher, Brute, Ankle-Biter, Minibosses, Mastermind, Stage Bosses)**:
    - *Articulated Romero Shamble*: asymmetric limping/dragging leg stride (stiff drag leg + uneven step!), hunched swaying thick torso, bobbing tilted zombie head with sunken eyes/jaw, tattered mall-shopper clothes/ties/shirts, AND **two independently animated chunky reaching arms** stretching & grasping forward as they shamble!
    - *Archetype Variety*: extra-wide barrel-chested Brutes, chunky squat Ankle-Biters, towering armored/crowned Stage Bosses & glowing crimson-violet Masterminds.
    - *Hit/Stumble/Splat*: stagger kickback on bullet impact, flailing arms when stumbling over low walls, head-over-heels spinning plunge off 2F railings!
- Keep our real **Quaternius 3D guns** (chunked/scaled boldly for Minigore punch!) and **KayKit CC0 mall props** (`armchair`, `couch`, `book_set`, `cabinet_medium`, `chair_A`, `fridge_A`, `kitchencounter_straight_A`, `food_burger`, `crate`, `cactus_medium_A`)!

## 2. Real-Time Shadows, Chunky Beveled Geometry & Glossy Realistic Blood Depth
Eliminate any flat/voxel feel across BOTH WebGL2 and Unity 6:
- **WebGL2 Real-Time Directional Shadow Map (`2048×2048` depth FBO + 3×3 PCF soft shadows!)**:
  - Render an orthographic shadow pass centered around the player (`±62u` shadow frustum snapped to texel increments to prevent shimmer!) from the mall's key skylight sun angle (`shadowProg` depth-only instanced pass covering characters, zombies, columns, staircases, 2F balconies, benches, palms, and storefronts).
  - Sample PCF soft shadows cleanly inside `FS_SRC` and `MESH_FS_SRC` so EVERY chunky character, shambling zombie, column, palm tree, storefront awning, and 2F balcony casts crisp, grounded, soft-edged shadows across the extruded pillowed white ceramic tiles!
  - Keep fast boot (`< 2.5s`) and smooth frame pacing (`gl.fenceSync` + shadow frustum culling + optional `1024×1024` shadow map on software WebGL renderers so SwiftShader stays snappy while hardware GPUs get `2048×2048`!).
- **Unity 6 Shadows & Toon Depth**: enable crisp real-time directional shadows + shadow casting across all articulated survivor/zombie parts, columns, staircases, props, and storefronts in `ToonMallURP.shader` & `RealisticMallFloorURP.shader`, plus subtle crevice/base ambient-occlusion shading.
- **Chunky Thick Rounded/Beveled Mesh Primitive**: build a reusable **chamfered/beveled rounded-box mesh** (`bevelMesh` in WebGL2 / procedural beveled mesh in Unity) so characters, zombies, columns, benches, planters, counters, and moldings have **softly beveled catching edges and tangible thickness** instead of razor-sharp voxel corners!
- **Realistic Glossy Wet Blood**: preserve dynamic oozing multi-lobe blood puddles & bloody footprints, adding a richer wet-specular dark-crimson sheen that catches overhead skylight highlights against the matte-to-medium-gloss white pillowed tiles!

## 3. Grand Wide Mall Staircases with Landings & Much Wider, Populated 2nd Floor
- **Replace narrow escalator ramps with GRAND WIDE STAIRCASES WITH MID-LEVEL LANDINGS (`width = 13.0u`!)**:
  - Every ascent to Floor 2 (`0 → 14.5u`) is a **grand, wide architectural mall staircase** (`width = 13.0u` — matching the widened 2F balcony!) featuring:
    - Visible chunky stepped stone/terrazzo treads & dark-granite risers,
    - A spacious flat **mid-level landing platform** (`y = 7.25u`, `~6.5u` deep) with decorative brass/steel trim & centerpiece planter or safety rail,
    - Thick brushed-steel & glass balustrades on both outer edges with warm handrail strip lighting,
    - Smooth underlying walkable ramp physics so players, Segways, and Romero zombies climb cleanly without hitching, AND full **sightline occlusion culling** so stairs never block the player!
- **Much Wider, Bustling 2nd Floor**:
  - Widen 2F corridor-perimeter walkways from `9.2u` → **`13.0u`** wide!
  - Widen 2F circular rotunda perimeter ring balconies from `8.5u` → **`12.5u`** wide!
  - Widen central Grand Court 2F mezzanine (`mezOuter = 44u` → **`50u`**)!
  - Populate Floor 2 with **upper-level specialty kiosks/mini-boutiques, cushioned mall benches, potted palms, decorative floor strips, chests, and active Romero zombie packs** (~24–30 seeded on Floor 2 + 25–55% wave spawns) so Floor 2 feels like a real upper concourse!

## 4. Real-World Segway Momentum & Wide-Arc Dynamics (`SEGWAY_CONFIG` / `SegwayConfig`)
Replace arcade instant-pivot Segway movement with authentic, weighty, fun **real-world Segway gyro dynamics**:
- **Momentum & Inertia**:
  - Smooth, weighty acceleration (`accel = 9.0 u/s²`) up to a thrilling straight-line top speed (`speedMult = 2.0×` walk speed — king of long corridors!).
  - Realistic coasting & braking deceleration (`coastDecel = 5.5 u/s²`, `brakeDecel = 14.0 u/s²`) — reversing requires braking smoothly through zero!
- **Wide Sweeping Arc Turns at Speed**:
  - Turning angular speed scales inversely with current forward speed (`turnRateLowSpeed = 2.15 rad/s` near standstill → **`turnRateHighSpeed = 0.68 rad/s`** at top speed!), forcing **big, dramatic sweeping arcs** down the `34u` corridors and circular rotundas (want a tight 90° corner into a store? Ease off the throttle / brake first!).
  - Subtle lateral gyro inertia (`lateralGrip`) so high-speed arcs feel weighty and physical!
  - **Gyro Pitch & Banking Lean**: the Segway deck & rider visibly **lean forward** when accelerating, **lean back** when braking, and **bank slightly** into sweeping turns!
  - High-speed Segway ramming bowls through Romero zombies and scatters Food Court chairs/tables with extra satisfying punch!

## 5. Major Procedural Mall Architectural & Graphics Craft Pass
Spend real craft elevating the mall environment to feel like a polished \$15 Steam game:
- **Chunky Layered Storefronts & Mall Facades**: thick molded pilasters between every store, recessed lit storefront soffits, bold dimensional awnings with ribbed trim, framed player-breakable plate-glass display windows with interior display lighting & pedestals, thick dark-granite baseboards (`0.55u`) + warm stone wainscoting along every concourse wall.
- **Grand Court & Concourse Landmarks**:
  - Soaring **vaulted glass skylight arch trusses & ceiling beams** spanning Grand Court & corridors,
  - Sculpted **multi-tier Grand Court stone fountain** with animated rippling cyan water surface & splashing foam crown (hoppable `0.85u` rim preserved; Stage 2 Black Friday keeps its towering lit Christmas tree!),
  - Decorative **terrazzo floor compass medallions** embedded around Grand Court & circular rotunda centers (harmonizing with our beloved **extruded pillowed medium-gloss white ceramic tiles**!),
  - Lush **multi-frond potted palm trees** in chunky stone planters, wooden-slat mall benches with steel armrests, glowing **Mall Directory map kiosks**, hanging department/corridor signage, and rich multi-prop interiors across all **10 procedural store themes**!

## 6. Debug Helpers & Parity
- Expose/update on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getVisualQualityState()` -> `{shadowsEnabled: true, shadowMapSize, chunkyBevelModels: true, articulatedAnimations: true}`
  - `getFloor2Stats()` -> `{walkwayWidth: 13.0, rotundaRingWidth: 12.5, mezOuter: 50, staircaseWidth: 13.0, staircaseHasLandings: true, floor2ZombieCount}`
  - `getSegwayDynamics()` -> `{speed, headingYaw, turnRateCurrent, pitchLean, bankLean, turnRateHighSpeed, turnRateLowSpeed}`
- Preserve ALL standing invariants: **180° auto-shooting + clean mouse-steer camera (zero crosshair)**, **extruded pillowed medium-gloss white ceramic tiles**, **closer `172px` signal-only minimap**, **Stage-4 HackJob pacing (Lv.5/Lv.3)**, **4 mall biomes/stages + Stage Exit Bosses**, **non-respawning Food Court meals**, **chaotic physics Food Court tables/chairs/trash**, **player-breakable storefront glass**, **4× `34u` daytime one-way exterior doors + `LET. THEM. EAT. LEEEEEADDDDD` banner**, **airtight containment**, **pitch-black outside void**, **walkable attached Control Room + 4 cartoon portraits**, **strictly 9 base weapons & 9 HackJobs**, **no ammo**, **zero-setup `GameBootstrap`**, **zero external CDNs / fast boot < 2.5s**, and **byte-identical `WebPrototype/index.html`**.
