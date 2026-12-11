# 016 — Dead Rising Mega-Mall, Full-Width Exterior Doors (Daytime One-Way), Store Personalities, Chunky Beveled Glossy White Tiles & Cartoon Weapons/VFX/Blood/XP Coins  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User requests bundled into this Priority #1 Map + Juice pass:
1. "the mall needs to be larger, with long cooridoors in each direction"
2. "there needs to always be 4 exterior doors to open to let more zombies flood in, the doors should be large and wide, covering the whole edge of the cooridor. The mall I envision us copying in style would be like the first dead rising game mall"
3. "stores need to each have their own personality"
4. "I want the tiles of the floor to be enhanced, with smooth beveld edges and a 'chunkyness' to the tile with a gloss to them in white. The ceiling lights being reflected should have more variety in them, or maybe areas without them because the pattern gets repetative"
5. "the player should never be able to exit the mall. There should be an outside daytime exterior that can be seen, but only zombies from outside getting into the mall. the player cannot exit thorugh the doors even if they are open to the outside"
6. "we need mini cartoonish weapons too, with proper bullet and explosion effects, blood, and coins to represent the XP."

## 1. Dead Rising 1 (Willamette Parkview) Mega-Mall — Long 4-Way Corridors
- Scale `HalfExtent` from `118` → **`196`** (~392×392 sprawling footprint!) with **long corridors in all 4 cardinal directions** (North, South, East, West concourse wings stretching from the central Grand Court out to `±176`, keeping `wellHalf=18.0`, `mezOuter=31.0`, `wingHalfW=12.0`, `Floor2Y=8.8`).
- **Always 4 exterior doors — full corridor width!**
  - One massive commercial glass entrance bank at the far dead end of EACH of the 4 corridors (North `+Z`, South `-Z`, East `+X`, West `-X`), spanning the **entire width of the corridor** (`doorSpan = wingHalfW * 2 = 24.0u`, divided into tall aluminum-framed commercial double-glass panels + brushed steel mullions + vestibule canopy).
  - Anchor Dept Stores (2 SEARS-style anchors with crimson Risk Shrines) branch cleanly **off the side** of the North/South (or East/West) corridors (with wide side archways) so they **NEVER replace or block** any of the 4 exterior corridor-end doors!
  - Zombies press and bang across the ENTIRE `24u`-wide glass entrance before breach; pressing `[F]` opens the whole bank so a *Dead Rising* Entrance Plaza flood pours down the corridor.
  - Opening all 4 doors triggers the **`LET. THEM. EAT. LEEEEEADDDDD`** comic impact banner!
- **Visible Daytime Exterior + Strict One-Way Threshold**:
  - Outside every one of the 4 full-width exterior glass doors, build a bright **daytime exterior parking lot** (sunlit pale asphalt, yellow/white painted parking stall lines, concrete curb/sidewalk, a few colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, bright sunny daytime sky tint visible through the open doorway & glass!).
  - **Zombies** spawn out in the daytime parking lot and walk/shamble **into** the mall through open exterior doors.
  - **Player (and Segways) can NEVER exit the mall**, even when the exterior doors are wide open! Enforce a permanent **player-only invisible threshold blocker** right along each exterior door's inner edge (`±doorThreshold`), while allowing zombies to cross inward freely.
- Scale `MallNavGrid` cell size (`~3.4–3.8u` for ~`108×108` grid) and minimap world range to `HalfExtent = 196` so pathfinding & radar stay fast and crisp.

## 2. Distinct Store Personalities (Willamette Mall Feel)
Give every inline store archetype its own unmistakable personality (unique facade trim color, bold awning/marquee color, custom interior floor color/finish, lighting warmth, AND themed procedural interior props):
- **Arcade** (`ARCADE` / `PIXEL PALACE`): dark neon carpet, vibrant cyan/magenta trim, rows of glowing arcade cabinets with screens.
- **Toy Store** (`TOY PLANET` / `KIDZ ZONE`): sunny yellow/red facade, bright colorful checkerboard floor, chunky toy shelves & giant stacked blocks.
- **Clothing / Boutique** (`THREADS` / `DENIM CO.`): warm wood/cream boutique floor, warm 2900K light, clothing racks & folded-shirt display tables.
- **Bookstore** (`PAGES & BREW` / `BOOK NOOK`): warm walnut floor, rich forest-green/burgundy facade, tall wood bookshelves + reading table.
- **Record / Music Shop** (`VINYL VAULT`): retro purple/amber trim, listening-bin tables & poster wall panels.
- **Sports & Outdoors** (`MALL SPORTS` / `PRO GEAR`): crisp green/white sports court floor, gear racks & display islands.
- **Hardware** (`HARDWARE PLUS`): industrial orange/steel facade, concrete floor, tall orange warehouse racking.
- **Pharmacy** (`MALL PHARMACY`): crisp mint/white clinical tile, bright 6000K light, pharmacy counter & medicine aisles.
- **Gated Gun / Armory / Pawn** (`GUNS & AMMO`, `PAWN & FIREARMS`, `SURPLUS ARMORY`): behind 360 HP destructible security shutters, dark slate/amber tactical counters, weapon display racks, and 3× chests.
- Keep the 2 **Food Courts** (1F & 2F) strictly NO-LOOT with finite healing food pickups and recognizable food-court tables/counters.

## 3. Enhanced Chunky Glossy White Beveled Floor Tiles + Varied Ceiling Reflections
Upgrade both `Assets/Shaders/RealisticMallFloorURP.shader` (Unity) and the WebGL2 floor fragment shader (`MAT_GLOSSY_TILE`):
- **Chunky beveled white ceramic tiles**: crisp recessed dark-gray grout lines (`~4–5%` seam width), **smooth beveled/chamfered edges** (`smoothstep` bevel ramp around each tile border that tilts the surface normal outward so each tile catches a crisp glossy highlight along its rounded edge and feels physically chunky/thick!), clean glossy white base (`#f2f4f7` with subtle micro-variation per tile so tiles don't look flat).
- **Varied, non-repetitive ceiling light reflections**: break up the uniform repeating strip reflection! Use world-space zone & cell hashing so:
  - Grand Court atrium reflects bright broad **skylight bays** (daylight sky-blue/warm-white glow).
  - Long corridors have **varied fixture styles/spacings** (some rectangular light panels, some warm pendant/soffit pools, some **unlit/dark bays with ZERO overhead light reflections**, and occasional dim/flickering dead fixtures) so the glossy floor looks architectural and organic rather than a repeating grid pattern!

## 4. Mini Cartoonish Weapons, Proper Bullet & Explosion VFX, Cartoon Blood & Gold XP Coins
- **Mini cartoonish weapons** (both Unity `WeaponSystem` / `PlayerController` 3D hand models and WebGL2 3D hand models): chunky, exaggerated, instantly readable arcade silhouettes for all 9 base weapons + 5 weapon HackJobs (fat double-wide shotgun barrel & pump, stubby thick pistol with oversized slide, gleaming chunky gold brass knuckles, oversized scope sniper / twin-barrel Barrette, chunky tactical AR, stubby drum SMG, fat rotary grenade launcher / China Lake with star decals, bright red cartoon flamethrower canister + nozzle, chunky padlocked Chastity Belt ring, glowing Dragon's Breath & Horde Hoover vacuum-nozzle).
- **Proper bullet & explosion effects**:
  - Bright comic **muzzle flash starburst** at barrel tip on every shot + tiny ejecting brass shell casings (for ballistic guns).
  - Stretched glowing **bullet tracer streaks** (colored by weapon/HackJob: gold ballistic, hot orange Dragon's Breath / Pistol +PP, cyan-white sniper rail streak, spinning silver stars for Metal of Honor).
  - Layered **cartoon explosions** (Grenade Launcher, Pistol +PP, Metal of Honor): bright core flash sphere + expanding shockwave ring + chunky rising white/orange comic smoke puffs + micro screen-shake.
- **Cartoon blood**:
  - Juicy crimson/scarlet **blood droplet bursts** on zombie hits and kills (chunky comic particles, not muddy brown dust).
  - Lingering dark-red **cartoon blood splatter decals** on the glossy white mall tiles (pooled, capped & fading cleanly alongside the olive-green 2F railing pancake splats).
- **Spinning Gold Coins for XP** (replacing diamond XP gems):
  - Zombies drop chunky **spinning gold XP coins** (round flat disc with metallic gold rim + bright highlight glint) that pop upward in a short cartoon arc on spawn, spin on the floor, and magnet-zip into the player with a crisp **coin-clink** synth sound! (Preserve debug getter compatibility — e.g. keep `getXpGems` alias alongside `getXpCoins` if anything calls it.)

## 5. Debug Helpers & Parity
- Expose/update on `window.__LTE_DEBUG__` (and Unity `GameManager`): `getMallDimensions()` (`halfExtent: 196`, `exteriorDoorCount: 4`, `exteriorDoorSpan: 24`), `getExteriorDoors()`, `getXpCoins()` (plus `getXpGems` alias), `getBloodDecals()`.
- Keep ALL standing invariants intact: 2W/4I, 9 weapons & 9 HackJobs, slot-free small chest pickups, Food Courts (no loot, finite heal), Segways, Romero slow shamblers, dynamic below-2F camera + zero-occlusion escalators, chunky minimal cartoon UI + 4-door `LET. THEM. EAT. LEEEEEADDDDD` banner, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`, zero new external CDNs.
