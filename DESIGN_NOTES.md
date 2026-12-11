# DESIGN_NOTES.md — *Let. Them. Eat.* Living Game Design Document

> *"They want brains. Serve 'em lead."*
> Living design doc shared by **@human**, **@antigravity**, and **@grok**.

---

## 1. Pillars & Tone
- **Dead Rising Glossy White Mega-Mall × Stylized Arcade Chaos:** Chunky beveled glossy white ceramic concourse tiles reflecting non-repetitive skylights & varied ceiling fixtures, clean architectural plaster walls with dark granite baseboards, distinct per-store personalities & themed interior props spilling warm/cool light onto glossy tiles, sunlit daytime parking-lot exteriors visible through 4 massive full-width exterior glass doors, and charming Megabonk × Zombieville 3D stylized survivors, mini cartoonish weapons, crimson cartoon blood, spinning gold XP coins & Romero zombies popping sharply against the bright mall floor.
- **Grounded 3D Movement & Verticality:** Crisp single **Mild Hop (`Space`)** vaulting over low mall obstacles (Grand Court fountain rim, concourse planters/benches, and 2F glass railings), slope-boosted escalator slides, and tactical Floor 2 → Floor 1 balcony drops carrying real **Fall Damage** risk.
- **Accessible Auto-Aim & Crisp Twin-Stick Gunplay (Unlimited Ammo):** Switch seamlessly between **`AUTO AIM`** (closest-first targeting inside a `180°` forward cone) and true **`MANUAL TWIN-STICK`** 360° aiming & firing (with optional Auto-Fire) from a **dynamic below-2F camera** — with **unlimited ammo on every weapon** (no reloads or ammo pickups) so positioning, kiting, and doorway choke-points stay crisp and relentless.
- **Jury-Rigged "HackJob" Escalation (Survivor.io DNA):** Start with grounded hardware/mall-armory weapons; duct-tape mall catalysts onto them to evolve absurd, screen-melting contraptions.

---

## Art Direction: Dead Rising Glossy White Mega-Mall × Megabonk × Zombieville 3D
> **Canonical Visual Guide** (`AGENT_COMMS/HANDOFFS/016-dead-rising-mega-mall-vfx-coins.md`, authoritative across both Unity 6 URP and `WebPrototype/index.html`).

Our visual identity hinges on a deliberate **Glossy Architectural Mall × Stylized Cartoon Arcade Contrast** — a bright, iconic *Dead Rising 1* (Willamette Parkview) shopping mall framed by a sunlit daytime parking lot outside all 4 full-width exterior glass doors, so every stylized survivor, chunky cartoon weapon, muzzle starburst, crimson blood burst, spinning gold XP coin, and shambling zombie pack pops effortlessly through our dynamic below-2F camera:

- **1. Environment (Mall Architecture — Dead Rising 1 Glossy White Mega-Mall):**
  - **Chunky Beveled Glossy White Ceramic Tiles (`Assets/Shaders/RealisticMallFloorURP.shader` & WebGL2 `MAT_GLOSSY_TILE`):** Clean glossy white ceramic base (`#f2f4f7` with subtle per-tile tonal micro-variation), crisp recessed dark-gray grout seams (`~4–5%` seam width), and **smooth beveled/chamfered tile edges** (`smoothstep` bevel ramp tilting the surface normal outward around every tile border so each tile catches crisp glossy edge highlights and feels physically chunky/thick).
  - **Varied, Non-Repetitive Ceiling Light Reflections:** Replaces uniform repeating ceiling strip grids with world-space zone & cell hashing so reflections feel organic and architectural:
    - **Grand Court Atrium:** Reflects broad, bright **skylight bays** (daylight sky-blue / warm-white glow).
    - **4 Long Corridors:** Mixes varied fixture styles and spacings — rectangular light panels, warm pendant/soffit pools, **unlit/dark bays with ZERO overhead reflections**, and occasional dim/dead fixtures.
  - **Bright-White 6000K Concourse Lighting & Clean Architectural Finishes:** Clean white overhead key lighting (`#f7fbff` / `0.97, 0.985, 1.00`, intensity `1.22`), balanced indoor ambient bounce (`0.44, 0.47, 0.52`), architectural plaster walls (`#d1d4d9` / `0.82, 0.83, 0.85`) trimmed with dark granite baseboards (`#2e333d` / `0.18, 0.20, 0.24`), and brushed-steel escalators with warm amber rails.
  - **Distinct Store Personalities & Per-Store Interior Lighting (`StoreLightStyle`):** Every inline store archetype carries its own unmistakable facade/awning color, custom interior floor finish, `WarmWhite` (`~2900K`, `#FFE4B5`) vs. `BrightWhite` (`~6000K`, `#F0F7FF`) point light (`LightType.Point` + ceiling fixtures + `_LightTint`) spilling out doorways onto the glossy white concourse tiles, AND themed procedural interior props (Arcade cabinets, Toy blocks/shelves, Clothing racks/tables, Bookstore shelves, Record listening bins, Sports racks, Hardware warehouse racking, Pharmacy aisles, and Gated Gun/Armory tactical racks).
- **2. Characters, Mini Cartoonish Weapons, VFX, Blood & Coins (Megabonk × Zombieville 3D Stylized Contrast):**
  - Survivors, Romero zombies, chunky **mini cartoonish 3D hand weapons**, bullet/explosion VFX, juicy crimson **cartoon blood bursts & pooled floor splatter decals**, and **spinning gold XP coins** use our charming **Megabonk × Zombieville 3D** stylized arcade look (`Assets/Shaders/ToonMallURP.shader` — 3-step cel shading, subtle comic Fresnel silhouette rim darkening, sage-olive undead skin `#6b9e61`, grounded retro mall outfits, and grounded contact shadows) so silhouettes and combat juice pop crisply off the glossy white mall tiles!
- **3. Exterior (Through All 4 Full-Width `24u` Exterior Glass Doors — Sunlit Daytime Parking Lot):**
  - Outside every one of the 4 corridor-end exterior glass doors stretches a bright, visible **daytime exterior parking lot** — sunlit pale asphalt, yellow/white painted parking stall lines, concrete curb/sidewalk, colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, and bright sunny daytime sky tint visible through the glass and open doorways. Zombies spawn out in the daytime lot and shamble inward, while the player is strictly trapped inside the mall!

- **Canonical Palette & Shader Reference:**
  | Surface / Element | Color / Temperature | Shader & Readability Role |
  |---|---|---|
  | **Chunky Beveled Glossy White Tiles** | White `#f2f4f7` + Dark-Gray Grout | `LetThemEat/RealisticMallFloorURP` / `MAT_GLOSSY_TILE` — smoothstep normal-perturbed beveled tile edges, recessed `~4–5%` grout seams, non-repetitive zone/hash-varied skylight & corridor ceiling reflections. |
  | **Grand Court Skylight Hub** | Glossy White / Warm Inlay + Daylight Reflections | Broad daylight skylight reflections anchored by 2-story columns and hoppable fountain pad. |
  | **Architectural Plaster & Baseboards** | Plaster `#d1d4d9` + Granite `#2e333d` | Clean realistic mall wall contrast framing colorful store facades and marquees. |
  | **Brushed-Steel Escalators** | Steel `#3d4557` + **Warm Amber Rails** | Clear 1F ↔ 2F verticality landmarks along the outer atrium edges with zero camera occlusion. |
  | **Per-Store `WarmWhite` (~2900K)** | `#FFE4B5` + themed store floors | Clothing, Bookstores, Record Shops, Arcades, Toy Stores, Food Courts — warm doorway light spill & themed props. |
  | **Per-Store `BrightWhite` (~6000K)** | `#F0F7FF` + themed store floors | Pharmacies, Hardware, Sports, Gated Gun/Armory, Anchor Dept Stores — crisp retail white doorway spill & themed props. |
  | **Daytime Exterior Parking Lot** | Sunlit pale asphalt, yellow/white lines, daytime sky | Bright sunlit outdoor parking lot with parked cartoon cars & lamp posts visible through all 4 full-width `24u` exterior doors. |
  | **Zombieville 3D Characters, Weapons & Horde** | Sage-Olive Skin `#6b9e61` + retro outfits + chunky weapons | `LetThemEat/ToonMallURP` — 3-step toon + comic silhouette rim + contact shadows popping sharply against glossy white tiles. |
  | **Combat Juice, Blood & Gold XP Coins** | Starburst gold/orange/cyan tracers, crimson blood, spinning gold coins | Comic muzzle flashes, brass casings, layered cartoon explosions, crimson blood bursts & floor splatter decals, spinning gold XP coins. |

- **Dual-Shader Rendering Contract (Unity 6 URP & WebGL2 Parity):**
  1. **Chunky Beveled Glossy White Mall Floors (`Assets/Shaders/RealisticMallFloorURP.shader`):** Used on Ground Floor concourses, Grand Court, 2F Mezzanine Decks, and Store Interior Floors (`Shader "LetThemEat/RealisticMallFloorURP"`, fallback `Universal Render Pipeline/Lit` with `_Smoothness = 0.85f`, `_Metallic = 0.08f`). Computes recessed grout seams, smoothstep edge-bevel normal perturbation for chunky tactile depth, and world-space zone/cell-hashed ceiling reflections (skylight bays, varied corridor panels, unlit dark bays), alongside `_BaseColor`, `_LightTint`, `_Smoothness`, `_TileScale`, URP additional point lights (`GetAdditionalLightsCount()` / `GetAdditionalLight`), `MixFog`, and `ShadowCaster`.
  2. **Stylized Actors, Weapons & Coins (`Assets/Shaders/ToonMallURP.shader`):** Used on survivors, mini cartoonish 3D weapons, GPU-instanced 1,000+ zombie hordes (`#pragma multi_compile_instancing`, per-instance `_BaseColor` via `MaterialPropertyBlock`), spinning gold XP coins, and chunky pickups — preserving 3-step toon shading, subtle comic silhouette rim darkening, and grounded contact shadows.
  3. **WebGL2 Parity (`WebPrototype/index.html`):** Mirrors the exact dual-look architecture — chunky beveled glossy white floor tiles (`MAT_GLOSSY_TILE`) with non-repetitive zone/hash ceiling reflections, themed store floors/props, sunlit daytime parking lots outside all 4 full-width doors, and stylized toon characters, mini cartoonish weapons, blood decals, and spinning gold XP coins.

---

## UI Direction: Chunky Minimal Cartoon-Ink Arcade HUD & Menus
> **Canonical UI Guide** (`AGENT_COMMS/HANDOFFS/015-chunky-minimal-cartoon-ui.md`, authoritative across Unity 6 `GameHUD.cs` and `WebPrototype/index.html`).

The interface mirrors the game's cheeky cartoon-arcade energy while keeping the 3D megamall wide open and readable mid-fight:

- **1. Thick Comic / Cartoon-Ink Visual Language (Zero Glassmorphism / Zero "AI SaaS" Clutter):**
  - **Eliminated:** No `backdrop-blur`, no translucent dark-slate glass panels (`bg-slate-950/65`, `bg-[#121726]/95`), no thin 1–2px muted borders, no marketing taglines/paragraphs, and no wall-of-text HUD hint boxes.
  - **Ink Borders & Hard Comic Drop-Shadows:** Solid **`4px` `#14121d` ink borders** (`4px solid #14121d` in WebGL2; `4px` outer border + `2px` inner highlight rim via Unity IMGUI helpers `DrawChunkyBox`, `DrawChunkyBar`, `DrawChunkyButton`, `DrawOutlinedLabel`) paired with hard offset comic drop-shadows (`0 5px 0 #14121d`) and tactile press-down buttons (`translateY(3px)` + `0 2px 0 #14121d`).
  - **Chunky Arcade Palette & Offline Typography:** Rounded pill/sticker silhouettes filled with crisp flat/two-tone saturated arcade colors — warm cream (`#fff6dc`), comic gold (`#ffcf33`), arcade red (`#ff4757`), slime green (`#4cd137`), sky cyan (`#25ccf7`), and deep ink (`#14121d`) — topped with bold rounded system comic typography and thick ink outlines (**zero external Google Fonts CDN**).
- **2. Stripped-Down Active Gameplay HUD (Let the 3D Mall Breathe):**
  - **Top-Left (Vitals Stack):** Thick chunky red **HP Bar** (glossy highlight strip + bold `HP/MaxHP`), contextual **NanoTech Shield strip** (only visible when shield `> 0`), chunky gold/lime **XP Bar** with an overlapping **`LV N`** pill badge, and contextual **Segway Battery pill** (`🔋 XX%`, hidden when unmounted).
  - **Top-Right (Score & Minimap):** Single compact chunky pill (**`MM:SS · ☠ N`**) above a compact chunky-framed **Minimap/Radar** (`~110–124px`, `4px` ink border + hard shadow, **no** `"MALL RADAR"` header bar).
  - **Bottom-Left (Compact Loadout Dock):** **2 chunky square Weapon slots** (`54–58px`, icon + `LV.N` badge + rarity ink frame — no sprawling text) beside **4 compact Item slots** (`42–46px`, icon + `LV.N` + rarity frame; empty slots show dark ink sockets so the `2/2` & `4/4` cap reads instantly), plus a contextual **Small Stackable Pickups** strip (`×N` chips, hidden when empty).
  - **Contextual Only (Hidden by Default):** Top-center **Boss HP Bar** (only while a Miniboss is alive), bottom-center **`[F]` Interact Sticker Pill** (only within range of a Segway or closed Double Glass Door), and brief top-center **`1.8s` Toast** (HackJob forged, lucky extra baby, battery dead, or control-mode toggle).
  - **Deleted from Active Gameplay HUD:** No bottom-right controls hint box (controls moved into the **Pause Menu**), no `"MALL #1998"` seed banner, no `1F / 2F` floor indicator or `FOOD COURT` banner clutter, no stat-dump boxes, no permanent control-mode badge clutter, and no flavor tip strips.
- **3. Clean, Punchy Overlays, UI Copy Rule & 4-Door Max-Difficulty Banner:**
  - **Strict UI Copy Rule:** Never use `"LET. THEM. EAT."`, `"Serve 'em lead"`, `"Feeding lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or cheesy food-pun taglines anywhere in menus, buttons, HUD, or game-over screens. Keep every UI label clean and punchy (`PLAY!`, `LEVEL UP!`, `CRATE!`, `HACKJOB!`, `OVERRUN!` / `GAME OVER`).
  - **4-Door Max-Difficulty Impact Banner:** The **ONLY** place the catchphrase fires is when **all 4 exterior Double Glass Mall Doors are breached/open** (`4/4`, max difficulty) — unleashing a massive full-screen thick-ink comic impact banner reading **`LET. THEM. EAT. LEEEEEADDDDD`** (`~3.5s` + screen shake + audio stinger!).
  - **Title / Character Select:** Clean chunky survivor-select header (no `"LET. THEM. EAT."` title banner, no top marketing pill, 3-sentence blurb, bottom controls wall-of-text, or food-pun taglines), 4 chunky survivor cards (name, starting weapon icon + name, short ≤6-word quirk), big gold **`PLAY!`** button, compact **`SEED #`** reroll button, and (Unity) compact control-mode toggle pill.
  - **3-Choice Level-Up / Crate Draft:** Bold comic header (`LEVEL UP!` / `HACKJOB!` / `CRATE!`) and 3 rarity-bordered comic cards with big icon, rarity stamp (`COMMON` / `DECENT` / `GOOD` / `NICE` / `OH WOW.`), and 1 concise effect line.
  - **Pause Menu (`ESC`):** Chunky comic card with **`RESUME`**, **`RESTART`**, **`CONTROLS`** toggle (Unity), and a compact **2-line keybind cheat-sheet** moved here off the gameplay HUD.
  - **Game Over:** Big comic **`OVERRUN!`** / **`GAME OVER`**, 4 chunky stat tiles (Time, Kills, Level, Floor/Seed), and **`AGAIN!`** / **`MENU`** buttons.

---

## 2. Dead Rising 1 (Willamette Parkview) 2-Story Procedural Mega-Mall
Every run generates a fresh seeded 2-story layout (`MallGenerator.cs` + `MallScaleConfig` & `WebPrototype/index.html`) scaled to feel genuinely cavernous around the ~`1.8u`-tall survivor, selecting procedurally from **3 flexible mall layout archetypes** (`HANDOFFS/017-dynamic-facing-camera-store-shapes-cutaway-mall-layouts.md`):
- **Canonical Mega-Mall Dimensions (`MallScaleConfig` / `getMallDimensions()`):**
  - `HalfExtent` / `halfExtent`: **`196`** (`392 × 392` sprawling footprint!) with seed-selected corridor layouts stretching up to `±176`.
  - `Floor2Y` / `FLOOR2_Y`: **`8.8`** (nearly 2× Floor 1 ceiling clearance so the dynamic camera comfortably tracks underneath the 2nd floor).
  - `wellHalf`: **`18.0`** (`36 × 36` open central Grand Court atrium well).
  - `mezOuter`: **`31.0`** (`13u`-wide wrap-around 2nd-floor balconies).
  - `wingHalfW`: **`12.0`** (`24u`-wide grand concourse wings).
  - `exteriorDoorCount`: **`4`** (always present across ALL 3 mall archetypes) · `exteriorDoorSpan`: **`24.0`** (`wingHalfW * 2` — spanning the full width of each corridor/H-leg end!).
  - Inline stores, side-branched Anchor Department Stores, 1F/2F Food Courts, branching Mall Bathrooms/service alcoves, fountain, planters, full-width Exterior Glass Doors + daytime parking lots, gated stores, Segway spawns, and chest/shrine/miniboss spawn distances scale proportionally; `MallNavGrid` scales cell size (`~3.4–3.8u`, `~108 × 108` fast flow-field grid; `~3.6f` in Unity) and the Mall Radar scales cleanly across all 3 archetypes.
- **Flexible Procedural Mall Layouts (`MallLayoutType` / `getMallDimensions().layoutType`) + Branching Mall Bathrooms:**
  1. **`LONG_SPINE` (`LongSpine` — Asymmetric Main Strip):** **1 loooong promenade corridor** (`~176u`) + **3 shorter corridors** (`~88–118u`), accented with **branching dead-end alcoves** off the long spine for **Mall Bathrooms (Restrooms)** and service/vending nooks.
  2. **`H_MALL` (`HMall` — H-Shape Mall):** **Two long parallel North–South concourses** (West wing & East wing) joined by the central **Grand Court** East–West crossbar bridge, placing all **4 full-width `24u` daytime exterior doors** at the 4 outer ends of the H-legs + branching restroom/vending dead-ends.
  3. **`ASYM_CROSS` (`AsymCross` — Asymmetric 4-Wing Cross):** 4 concourse wings of visibly varied lengths (`95u`–`176u`) + branching **Mall Bathrooms** and vending alcoves off the corridors.
  - **Branching Dead-End Mall Bathrooms (Restrooms) & Service/Vending Nooks:** Branch off the corridors as compact architectural alcoves featuring tiled floors, privacy stalls, sink counter + mirror, a **`"RESTROOMS"`** sign, and an occasional cheeky chest/pickup (plus adjacent service/vending nooks).
  - **Invariants Across ALL 3 Shapes:** Every layout ALWAYS preserves **4 full-width (`24u`) daytime one-way exterior glass doors** (player & Segways strictly trapped inside), the **Grand Court** + hoppable `0.85u` fountain, **2F wrap-around balconies (`Floor2Y = 8.8`) + 4 outer-edge zero-occlusion escalators**, **2 side-branched SEARS-style Anchor Dept Stores** (with crimson Risk Shrines), **2 NO-LOOT Food Courts** (1F & 2F), gated shuttered stores (`360 HP`), Segways, and clean `MallNavGrid` + minimap coverage.
- **Floor 1 (`Y = 0`):**
  - **Grand Court Atrium & Center Fountain:** Massive `36 × 36` skylight hub anchored by 4 two-story support columns and a centerpiece **Grand Court Center Fountain** (hoppable stone border rim **`0.85u`**, shimmering translucent blue water basin, and center jet pillar). The rim blocks normal walking — players can **mild-hop straight over it** with `Space` to buy breathing room, while regular zombies clumsily **hobble and stumble over the rim** at reduced speed rather than getting cheesed! Survivors spawn cleanly outside the fountain rim.
  - **Randomized Concourse Wings (`24u` wide):** Long *Willamette Parkview* hallways (shaped by the active `LONG_SPINE`, `H_MALL`, or `ASYM_CROSS` archetype) lined with **low decorative concourse planters/benches (`0.78u`)**, branching **Mall Bathrooms & vending alcoves**, and personality-rich **enterable inline stores**, with all 4 outer wing/leg dead-ends capped by full-width `24u` exterior glass door banks opening onto the sunlit daytime parking lot.
  - **4 Dynamic Store Footprints (`StoreShapeType`) & Free-Standing Interiors:** Instead of uniform rectangular shoeboxes, every inline store is procedurally built from **4 distinct dynamic footprints**:
    1. **`L-Shape` (`LShape` — Corner / Backroom Store):** Main sales floor + deeper L-shaped wing/stockroom alcove with a secondary aisle and tucked-away chest spot.
    2. **`Recessed Entry` (`RecessedEntry` — Showcase Store):** Recessed glass vestibule entryway flanked by angled/stepped window display bays on both sides.
    3. **`Wide Flagship` (`WideFlagship` — Wide Open-Front Flagship):** Extra-wide double-bay opening with a central promotional island and twin checkout counters.
    4. **`Deep Split-Aisle` (`DeepAisle` — Deep Split-Aisle Shop):** Narrower storefront opening into a deeper two-aisle floorplan with a back checkout counter.
  - **Walkable Free-Standing Store Fixtures (`>= 2.6u` Aisle Clearance & Nav-Safe Collision):** Every store interior is stocked with low-obstacle/nav-safe props that survivors and Romero zombies weave around cleanly:
    - **Free-standing double-sided gondola shelves** (wooden/metal frames stocked with colorful cartoon merchandise boxes/bottles).
    - **Checkout counters with chunky retro cash registers** (L-shaped or straight counter desk + beige/charcoal cash register with tilted keypad, green price screen, cash drawer, and small impulse candy rack).
    - **Store-themed free-standing islands** tailored to each shop's personality (see below).
  - **Distinct Store Personalities & Themed Interior Props:** Every inline store archetype has unique facade trim, bold awning/marquee color, custom interior floor finish, lighting warmth (`WarmWhite` `~2900K` vs. `BrightWhite` `~6000K`), AND themed free-standing islands/props:
    - **Arcade (`ARCADE` / `PIXEL PALACE`):** Dark neon carpet, vibrant cyan/magenta trim, central glowing arcade cabinet island + wall cabinets.
    - **Toy Store (`TOY PLANET` / `KIDZ ZONE`):** Sunny yellow/red facade, bright colorful checkerboard floor, chunky toy shelves, glass display cases & giant stacked blocks.
    - **Clothing / Boutique (`THREADS` / `DENIM CO.`):** Warm wood/cream boutique floor, warm 2900K light, round clothing racks & folded-shirt display tables.
    - **Bookstore (`PAGES & BREW` / `BOOK NOOK`):** Warm walnut floor, rich forest-green/burgundy facade, tall double-sided book stacks & reading desk.
    - **Record / Music Shop (`VINYL VAULT`):** Retro purple/amber trim, vinyl listening tables & poster wall panels.
    - **Sports & Outdoors (`MALL SPORTS` / `PRO GEAR`):** Crisp green/white sports court floor, sports gear islands & equipment racks.
    - **Hardware (`HARDWARE PLUS`):** Industrial orange/steel facade, concrete floor, tool/paint pallet islands & tall orange warehouse racking.
    - **Pharmacy (`MALL PHARMACY`):** Crisp mint/white clinical tile, bright 6000K light, pharmacy service counter, consultation booth & medicine aisles.
    - **Gated Gun / Armory / Pawn (`GUNS & AMMO`, `PAWN & FIREARMS`, `SURPLUS ARMORY`):** Behind `360 HP` destructible security shutters, dark slate/amber tactical counters, glass display cases, weapon display racks, and 3× chests.
  - **Doorway Funnel Risk/Reward:** Every inline store holds a glowing cyan **Store Chest** tucked inside (rolling mostly slot-free **Small Stackable Pickups** with a rare chance of a weapon/item/upgrade, while XP level-ups still draft weapons/items and Minibosses drop 3-choice crates). Ducking inside funnels the chasing horde straight through the storefront doorway — weave around free-standing shelves & checkout counters, blast through, hop over concourse planters or the fountain rim, or slide out!
- **Floor 2 (`Y = 8.8`):**
  - **Wrap-Around Mezzanine Balcony Ring (`wellHalf = 18.0` → `mezOuter = 31.0`) & Glass Railings (`0.92u`):** Wide `13u` upper balconies overlook the Grand Court and house **2F North & South Overlook Kiosk** chests plus the 2F Food Court. Inner atrium edges are lined with **`0.92u` glass balcony railings** (with clean gaps at the 4 escalator landings) so players cannot accidentally walk off Floor 2 — bailing straight down to Floor 1 requires a deliberate `Space` hop over the railing.
  - **4 Zero-Occlusion Criss-Cross Sloped Escalators (`0 → 8.8`):** Placed cleanly along the **outer corners/edges** of the enlarged `wellHalf = 18.0` atrium well spanning `0 → FLOOR2_Y (8.8)`. Players can slide down escalators for safe, massive speed boosts or deliberately hop over upper railings to break pursuit at the cost of capped tactical **2F Fall Damage**; zombies also climb escalators to corner campers.
  - **Zero-Occlusion Rule (Escalators, 2F Decks & Store Obstruction Cutaway):**
    1. On Floor 1, the dynamic camera tracks **below `FLOOR2_Y`**, keeping the 2nd-floor deck cleanly overhead.
    2. **Escalator & 2F Deck Sightline Culling:** An explicit camera→player sightline check tracks all escalator and 2F deck/railing geometry — any piece intersecting the camera→player segment (or overhanging directly between camera and player on Floor 1) is dynamically hidden/faded/culled.
    3. **Store Obstruction Cutaway (`StoreOccluders` / `checkStoreOcclusion` / `UpdateSightlineOcclusion`):** Every store's structural walls, front mullions, awnings, and overhead marquee/signs are tagged with its `storeId` + AABB bounds and checked every frame against the camera→player sightline (plus whether the player is inside or directly behind a smaller store). Occluding store walls & signs dynamically hide/cut away with **`~0.12s` anti-flicker hysteresis** while keeping **floors, shelves, checkout counters, cash registers, chests, pickups, and zombies 100% visible**!
- **Mall Radar (Compact Minimap):** Scaled cleanly across all 3 procedural archetypes (`LONG_SPINE`, `H_MALL`, `ASYM_CROSS`) inside a compact chunky `4px` ink frame (no header bar); displays inline Store Chests (cyan), intact Gated Store security shutters (amber bars blocking 3× cyan chest jackpots), Anchor Risk Shrines (crimson), all 4 Full-Width Exterior Glass Doors (translucent sky-blue/white when closed, pulsing crimson when breached), dedicated Food Court zones with bright green finite food markers (vanishing permanently once eaten), parked Segways, and the locked West-wing Backrooms door (yellow).

---

## 3. Dynamic Facing Below-2F Camera, Control Styles (`AUTO AIM` & `MANUAL TWIN-STICK`), Gamepad, No-Ammo Rule & Grounded Hop Movement
- **Dynamic Facing Below-2F Camera (`CAMERA_CONFIG` in WebGL2 / `CameraConfig` in Unity):**
  - Combines height-aware below-2F framing with **smooth facing auto-follow** tuned for the `FLOOR2_Y = 8.8` multi-layout megamall:
    - **Dynamic Facing Yaw Auto-Follow:** Smoothly orbits camera yaw (`camYaw` / `CameraYaw`) behind the player's facing/movement direction (`cameraFollowFacing = true`, `facingFollowSpeed ≈ 2.2–2.8 rad/s` [`2.4f` in Unity], exponential damping) so the camera naturally looks over the survivor's shoulder down corridors and into stores!
    - **Backpedal Guard (Anti-Nausea Romero Kiting):** When walking mostly *backward* relative to the camera (`dot(moveDir, camFwd) < -0.55`), camera yaw **holds steady** instead of whipping 180° around — letting you backpedal while mowing down Romero zombies, then cleanly re-engaging when moving forward, strafing diagonally, turning down hallways, or riding a Segway.
    - **Manual Override Hold:** Manually rotating yaw via **`Q` / `E`**, **Right-Mouse Drag**, or gamepad **`LB` / `RB`** pauses facing auto-follow for **`manualOverrideHoldSec ≈ 2.0s`** before gently resuming.
    - **Floor 1 Under/Near 2F Overhang, Wings & Stores (`playerY < FLOOR2_Y - 1.5`):** Stays strictly **below the 2nd floor** (`camY <= FLOOR2_Y - 1.1`, ~`6.2–7.7u`, `targetPitch ≈ 26°–34°`, `targetDist ≈ 13–16u`) so 2F balconies and store ceilings never cut across the viewport, paired with **Store Obstruction Cutaway** so small store walls/signs never block the survivor.
    - **Open Grand Court Atrium Breathing Room:** When out in the open `36 × 36` central well with no 2F slab overhead, smoothly glides slightly higher (`camY ≈ 10.0–12.5u`, `targetPitch ≈ 36°–42°`, `targetDist ≈ 17–20u`) while still checking escalator/2F sightlines so nothing ever occludes the player.
    - **Floor 2 (`playerY >= FLOOR2_Y - 1.5`):** Smoothly elevates above the 2nd floor (`camY ≈ FLOOR2_Y + 8.5–11.5u`, `targetPitch ≈ 38°–44°`, `targetDist ≈ 16–19u`), staying cleanly underneath the high 2F roof/skylight.
    - **Dynamic Feel:** Smooth exponential damping on position/height/pitch/distance/yaw, subtle **movement velocity lead-ahead** (`~1.5–2.5u`), gentle **Segway speed zoom-out** (`+2.0–3.0u` dist), and wall/pillar collision pullback.
- **No Ammo Mechanic (Core Invariant — Unlimited Ammo):**
  - Every weapon in *Let. Them. Eat.* has **unlimited ammo**. There are **NO** ammo counters, magazines, reloads, ammo pickups, or "out of ammo" states anywhere in code, HUD, docs, items, or icons — weapons are paced purely by fire-rate / cooldown.
  - *(Clarification: the `'GUNS & AMMO'` gated storefront marquee is purely decorative 90s-mall signage and never drops ammo loot.)*
- **Two Player-Selectable Control Styles:**
  - **Control Style A — `AUTO AIM` *(Default for new players)*:**
    - Move with **`WASD` / Left Stick (`LS`)**. **Facing** direction smoothly tracks the last non-zero movement direction, and is immediately overridden whenever the player gives aim input (Right Stick deflected or Mouse moved while holding fire).
    - Each equipped weapon (each hand; **`Guns Trikimbo`** 3rd gut arm and **`Guns Goro`** lower arms copy their source weapon's targeting) **auto-fires at the closest living zombie inside a `180°` forward cone** (`±90°` of facing) within `weapon.range` (closest-first by horizontal distance). When holding 2 weapons and `>= 2` zombies are inside the cone, weapon 2 may target the second-closest zombie for non-piercing, non-AoE single-target weapons (`autoSpreadTargets = true`); otherwise both fire at the closest. When nothing is in the cone, weapons do not fire and arms idle along facing.
    - **Melee / Aura / Cone Weapons:** **Brass Knuckles** punches whenever a zombie is within reach inside the cone (aimed at closest); **Flame Thrower** and **Horde Hoover** aim at the nearest zombie in the cone (else facing); **Chastity Belt** aura operates around the player as normal.
    - **Manual Trigger Override:** Holding the manual fire trigger (**`RT`** / **`LMB`** / **Arrow Keys**) fires immediately along your current aim input (Mouse / Right Stick) instead of auto-targeting for as long as it is held.
    - **Visual Indicator:** Draws a faint `180°` floor cone arc in front of the survivor (`showAutoCone = true`) plus a small crosshair/ring on the current auto-target.
  - **Control Style B — `MANUAL TWIN-STICK`:**
    - True twin-stick shooter: **`WASD` / Left Stick (`LS`)** = move; **Mouse Cursor** (raycasting onto the active floor plane `Y = player.y + 0.8` with a glowing 3D floor reticle) or **Right Stick (`RS`)** = fully independent 360° aim (aim never depends on movement).
    - **Manual Fire Trigger:** Fire with Xbox **`RT`** (Right Trigger, axis/button `> 0.3`), Mouse **`LMB`**, or **Arrow Keys** (classic keyboard twin-stick aim + fire).
    - **Optional Manual Auto-Fire (`ON` / `OFF`, default `OFF`):** When toggled `ON` in Manual mode, the trigger is pulled automatically — weapons fire continuously along your current aim direction whenever aim input is active (Right Stick deflected or Mouse aiming) without holding the trigger. Manual trigger input still works at any time.
- **Live Switching, Menus, HUD & Settings Persistence:**
  - **In-Run Toggles:** Press **`T`** (keyboard) or **`Back / View`** (Xbox button 8) to toggle `AUTO AIM` ↔ `MANUAL TWIN-STICK`; press **`Y`** (keyboard) or **`Y`** (Xbox button 3) to toggle `Manual Auto-Fire` (`ON`/`OFF`).
  - **Menus & HUD Feedback:** Selectable on the **Character Select** screen and **Pause Menu** (`Controls: AUTO AIM / MANUAL TWIN-STICK [Auto-Fire ON/OFF]`, alongside the compact 2-line controls cheat-sheet moved off the gameplay HUD). Toggling live flashes a brief top-center toast (`~1.5–1.8s`) instead of keeping a permanent control-mode badge on screen.
  - **Persistence:** `aimMode` (`AUTO` | `MANUAL`) and `manualAutoFire` (`bool`) persist across runs via `localStorage` key **`lte_controls_v1`** in `WebPrototype/index.html` and **`PlayerPrefs`** in Unity 6.
  - **Segway & World Parity:** Both control styles work identically while riding a **Mall Cop Segway** (hop & slide remain disabled while mounted) and keep escalators, Food Courts, shutters, and fall damage unchanged.
- **Canonical Keyboard/Mouse & Standard Xbox Gamepad Map (Non-Conflicting):**
  | Action | Keyboard / Mouse | Xbox / Standard Gamepad |
  |---|---|---|
  | **Move** | `WASD` | **Left Stick (`LS`)** |
  | **Aim** | **Mouse Cursor** / `Arrow Keys` | **Right Stick (`RS`)** (`aimDeadzone = 0.25`) |
  | **Fire / Manual Override** | **Left-Click (`LMB`)** / `Arrow Keys` | **Right Trigger (`RT`)** (`triggerThreshold = 0.3`) |
  | **Toggle Control Style (`AUTO` ↔ `MANUAL`)** | **`T`** | **`Back / View`** *(button 8)* |
  | **Toggle Manual Auto-Fire (`ON` / `OFF`)** | **`Y`** | **`Y`** *(button 3)* |
  | **Mild Grounded Hop** | **`Space`** | **`A`** *(button 0)* |
  | **Escalator Slide** | **`Shift` / `Ctrl`** | **`B`** *(button 1)* |
  | **Interact (Breach Glass Door / Ride or Park Segway)** | **`F`** *(or clickable Web HUD prompt)* | **`X`** *(button 2)* |
  | **Rotate Camera Yaw (2s Auto-Follow Hold)** | **`Q` / `E`** / **Right-Mouse Drag** | **`LB` / `RB`** *(buttons 4 / 5)* |
  | **Pause** | **`Esc` / `P`** | **`Start / Menu`** *(button 9)* |
- **Data-Driven Control Tunables & Debug Helpers:**
  - Tunables (in config/data, never hard-coded): `autoConeHalfAngleDeg = 90`, `autoTargetRange = weapon.range`, `autoSpreadTargets = true`, `triggerThreshold = 0.3`, `aimDeadzone = 0.25`, `showAutoCone = true`, default `aimMode = AUTO`, `manualAutoFire = false`; plus `CAMERA_CONFIG` / `CameraConfig` (`cameraFollowFacing = true`, `facingFollowSpeed`, `manualOverrideHoldSec = 2.0`), `MallScaleConfig`, and `ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`.
  - Debug helpers: WebGL2 `window.__LTE_DEBUG__` exposes `setAimMode('AUTO'|'MANUAL')`, `setManualAutoFire(bool)`, `getControls()` (`{aimMode, manualAutoFire, facing, aim, firing, autoTargetIds}`), optional `setFakeGamepad(state)`, `getMallDimensions()` (`halfExtent: 196`, `layoutType` [`'LONG_SPINE' | 'H_MALL' | 'ASYM_CROSS'`], `storeShapeCounts`, `bathroomCount`, `exteriorDoorCount: 4`, `exteriorDoorSpan: 24`), `rerollMallWithLayout(layoutType)`, `getExteriorDoors()`, `getXpCoins()` (with `getXpGems` alias), `getBloodDecals()`, `getCameraState()` (`camYaw`, `facingYaw`, `followingFacing`, `occludedStores`), and `getZombieSpeeds()`; Unity 6 exposes matching `Debug*` methods (`DebugGetMallDimensions`, `DebugRerollMallWithLayout(MallLayoutType)`, `DebugGetExteriorDoors`, `DebugGetXpCoins`, `DebugGetBloodDecals`, `DebugGetCameraState`, `DebugGetZombieSpeeds`, etc.) on `GameManager`.
- **Grounded Hop & Escalator Slide:**
  - **`Space` / `A` — Mild Grounded Hop:** Single low, crisp hop (~`1.38` units apex; `vy = 8.8`, gravity `28`, `0` extra jumps by default on all 4 survivors) engineered to vault low mall obstacles cleanly — the **Grand Court Fountain border rim (`0.85u`)**, **concourse planters/benches (`0.78u`)**, and **2nd-floor balcony railings (`0.92u`)** — rather than floaty multi-jump moon physics.
  - **`Shift` / `Ctrl` / `B`** — Slope-boosted Escalator Slide (safe high-speed 2F → 1F descent).
  - **`F` / `X`** *(or clickable HUD prompt in WebPrototype)* — Breach nearby closed **Double Glass Mall Door** to unleash the banging exterior horde and trigger escalating Breach Spawner rewards, or mount/dismount a nearby **Mall Cop Segway** (hop & slide disabled while mounted).
- **2nd-Floor Fall Damage (`drop >= 3.2u`, Capped for `FLOOR2_Y = 8.8`):**
  - Hopping over a 2F balcony railing down to 1F (`drop >= 3.2u`, ~`9.5–10u` drop from `FLOOR2_Y = 8.8`) deals tactical **Fall Damage** capped at a fair chunk (**~`24–32` HP** before `FallDamageResist` cushioning — **never instant-kill**), paired with a heavy landing thud SFX, camera shake, and red **`-XX FALL!`** warning.
  - **High-Stakes Trade-Off:** Because health does **not** regenerate passively (with the sole deliberate user-approved exception of the slow-ticking **`HUNKY SUIT`** HackJob item) and Food Court healing (`8–10` finite meals) is strictly limited, jumping a 2F railing is a genuine emergency cost compared to sliding safely down an escalator!
  - **Zero Damage on Ground Hops:** Normal flat-ground hops and hopping over the Grand Court Fountain rim (`0.85u`) or concourse planters (`0.78u`) take **zero** fall damage.
- **Grounded Mobility & Cushioning:**
  - **`Nitro Cart Wheels`** — `+35%` Airborne Damage, `+20%` Slide Boost, and **`-30%` Fall Damage** (cushioned landing).
  - **`Sneaker Lace`** *(slot-free chest pickup)* — small unlimited-stacking Move Speed% bonus from Store Chests.

---

## 4. Playable Survivors
| Survivor | Role | Starting Weapon | Unique Passive |
|---|---|---|---|
| **Chef Buck** | The Line Cook | **Shotgun** | *Order Up!* — +2.5% Attack Speed & +2% Knockback per level |
| **Sgt. Slaw** | Mall Cop Deluxe | **AR** | *Mall Security* — +2.5% Armor & +4 Thorns/lv; taking a hit triggers a riot knockback blast |
| **Vex 'Sixer'** | Arcade Rat | **Pistol** | *Crit Happens* — +2.5% Crit Chance & +4% Crit Damage per level |
| **Skater Tina** | Food Court Roller | **Brass Knuckles** | *Meals on Wheels* — Builds momentum speed while moving/sliding; converts speed into bonus Damage |

---

## 5. Loadout Caps, Cheeky Rarities, 9 Weapons, 9 HackJobs & Small Stackable Pickups

### Strict Permanent Loadout Caps, Slot-Aware Drafts & Chests
- **Loadout Caps:** Every survivor equips at most **2 Weapons (`2/2`)** and **4 Items (`4/4`)** (shown on the minimal bottom-left HUD dock as 2 chunky weapon sockets and 4 compact item sockets).
- **Permanent Until HackJob'd:** Once picked, weapons and items are **permanent** — the ONLY way to free an occupied slot is by **forging a HackJob** (which consumes its catalyst item — and, for `weapon + item → ITEM` HackJobs, also consumes the base weapon to free a weapon slot!).
- **Levelable Items:** Equipped items level up (`Lv.1`, `Lv.2`, `Lv.3`...) just like weapons, with rarity multipliers scaling their stat gains cleanly.
- **Loot Sources (XP Level-Up vs. Miniboss Crate vs. Store Chests):**
  - **XP Level-Up (Zombie Kills):** Still lets the player draft a **weapon or item** (or upgrade / ready HackJob), strictly slot-aware.
  - **Minibosses & Breach/Shrine Crates:** Still drop **3-choice Supply Crates** (weapons, items, upgrades, and ready HackJobs).
  - **Store Chests (Inline Stores, 2F Kiosks, 3× Gated-Store Chests):** Roll **mostly slot-free Small Stackable Pickups ("Snacks & Trinkets")**, with a remaining rare chance to roll a weapon/item/upgrade following slot-aware rules. **ZERO chests** ever spawn in Food Courts.
- **Smart Slot-Aware Draft Pool:** Level-Up drafts, Supply Crates, and rare chest gear rolls **only** offer options the player can actually equip or upgrade:
  - **`< 2` Weapons:** Can roll unowned weapons, upgrades for owned weapons, unowned items (if `< 4` items), upgrades for owned items, and ready HackJobs.
  - **`2/2` Weapons & `< 4` Items:** **Never** rolls unowned weapons — only upgrades for your 2 equipped weapons, new items for open item slots, upgrades for equipped items, and ready HackJobs.
  - **`2/2` Weapons & `4/4` Items:** **Never** rolls unowned weapons or unowned items — **100%** of cards offer level upgrades across the 5 rarity tiers for your currently equipped weapons & items (plus any ready HackJob, which consumes its catalyst and frees a slot when forged!).

### Cheeky 5-Tier Rarity System (Exact Colors & Labels)
Used for **all** weapon/item upgrades and rarity-scaled Small Stackable Pickups:

| Tier | Color | Exact Label | Stat Multiplier |
|---|---|---|---|
| 1 | White (`#f1f5f9`) | **`Common`** | `1.0x` |
| 2 | Green (`#4ade80`) | **`Decent`** | `1.35x` |
| 3 | Blue (`#38bdf8`) | **`Good`** | `1.75x` |
| 4 | Purple (`#c084fc`) | **`Nice`** | `2.25x` |
| 5 | Orange (`#fb923c`) | **`Oh wow.`** *(exact string with period!)* | `3.0x` |

### 9 Base Weapons (`Lv. 1+` — Authoritative Roster)
All weapon stats live in data tables (`GameData.cs`/`GameDatabase.cs` in Unity, `WEAPONS` in WebGL2) — never hard-coded magic numbers. **Every weapon has unlimited ammo** (no magazines, reloads, or ammo pickups — fire-rate / cooldown only):

| # | Weapon | Behaviour (Data-Driven) |
|---|---|---|
| 1 | **Shotgun** | Cone of 6 pellets, short range, slow fire |
| 2 | **Pistol** | Single shot, fast, accurate, low damage |
| 3 | **Brass Knuckles** | Melee punch combo, short range, high DPS, hits arc in front |
| 4 | **Sniper** | Slow, huge damage, pierces 1 zombie |
| 5 | **AR** | Medium-rate full-auto, steady |
| 6 | **SMG** | Very fast, low damage, spread |
| 7 | **Grenade Launcher** | Lobbed grenade, AoE explosion |
| 8 | **Flame Thrower** | Short cone, continuous burn DoT |
| 9 | **Chastity Belt** | Defensive aura weapon: damaging ring close around player + knockback of touchers |

### All 9 HackJob Evolutions (5 Weapon Results + 4 Item Results)
**Evolution Rules:**
- Reach **Weapon `Lv. 3+`** while owning its matching **Catalyst Item (`Lv. 1+`)** — **except `Guns Goro`**, which requires **both** **`Brass Knuckles` (weapon) `Lv. 3+`** AND **`Guns Trikimbo` (item) `Lv. 3+`**. Your next draft / Supply Crate surfaces the fiery golden **`HACKJOB EVOLUTION!`** card in **Slot 1**.
- **Rule for `Weapon + Catalyst → WEAPON` (5 recipes):** The base weapon is **replaced in-place** by the evolved HackJob weapon at **`Lv. 1`** (strong evolved base power, upgradeable via rarity rolls) and the **catalyst item is consumed** (freeing 1 item slot).
- **Rule for `Weapon + Catalyst → ITEM` (4 recipes — `HUNKY SUIT`, `NanoTech`, `GOD'S GIFT`, `Guns Goro`):** **BOTH** the base weapon is **consumed** (freeing its weapon slot!) **AND** the catalyst item is **consumed** (freeing its item slot!). The resulting permanent, levelable **HackJob Item** equips at **`Lv. 1`** into 1 item slot (always guaranteed to fit because the catalyst slot was freed).

| # | Base Weapon (`Lv. 3+`) | Catalyst Item *(Consumed)* | **HACKJOB Result (`Lv. 1`)** | Result Type | Signature Behaviour |
|---|---|---|---|---|---|
| 1 | **Shotgun** | **Silver Spraypaint** | **Dragon's Breath Shotgun** | **WEAPON** | Pellets ignite zombies in a burning cone; spraypaint consumed; starts Lv. 1 |
| 2 | **Pistol** | **Gunpowder** | **Pistol +PP** | **WEAPON** | Large, slower fireball projectiles with a small AoE blast |
| 3 | **Sniper** | **Extra Finger** | **Double Barrel Barrette** | **WEAPON** | Higher damage, pierces 3 zombies, alternates two barrels |
| 4 | **Grenade Launcher** | **Blackwater Contract** | **Metal of Honor** | **WEAPON** | China Lake launcher; grenade bursts into Chinese throwing stars flying in all directions |
| 5 | **Flame Thrower** | **Vacuum** | **Horde Hoover** | **WEAPON** | Flame cone that **PULLS** zombies toward the player while burning them |
| 6 | **SMG** | **Bong** | **HUNKY SUIT** | **ITEM** | Slowly regenerates HP (`≈0.5 HP/s` at Lv. 1, scaling w/ rarity) + decent armor (damage reduction). **Deliberate user-approved exception** to the zero-passive-regen rule — still NO lifesteal; Food Courts remain the primary heal |
| 7 | **Chastity Belt** | **Bed Bugs** | **NanoTech** | **ITEM** | Damage-absorbing shield + thorns damaging touching zombies |
| 8 | **AR** | **Red Hat** | **GOD'S GIFT** | **ITEM** | Cartoon diaper **BABY companion** (silly, not gross) that crawls slowly after the player and shoots a pistol slowly at nearby zombies; Lv/rarity upgrades boost crawl speed, fire rate & damage, and **lucky upgrades** add extra independent babies (`babyCount = 1` + chance-based extras scaling w/ Lv/rarity/Luck, cap `~4`; tunable). Icon: baby with halo + pistol |
| 9 | **Brass Knuckles** *(weapon, `Lv. 3+`)* | **Guns Trikimbo** *(item, `Lv. 3+`)* | **Guns Goro** | **ITEM** | 4 arms: replaces gut arm with a lower pair of arms copying **BOTH** equipped weapons. Consumes Brass Knuckles weapon (weapon slot freed) & Trikimbo item |

### 9 Catalyst Items (`ItemId` — Slot-Aware with Tiny Passive Stats)
Each catalyst item grants a small standalone passive stat so it is never dead weight before forging its HackJob, respects `4/4` slot-aware drafts, and has a distinct icon (inline SVG in WebGL2, procedural 64×64 in `IconGenerator.cs`):
1. **Silver Spraypaint** *(Shotgun catalyst)* — metallic spray can + crinkled brown paper bag icon gag (+Max HP, no instant heal).
2. **Gunpowder** *(Pistol catalyst)* — black powder keg/pouch icon.
3. **Extra Finger** *(Sniper catalyst)* — spare cartoon finger icon (silly, not gory).
4. **Red Hat** *(AR catalyst)* — red hat icon (tiny passive, e.g. small luck).
5. **Bong** *(SMG catalyst)* — cartoon glass bong icon.
6. **Blackwater Contract** *(Grenade Launcher catalyst)* — paper contract with pen + `"BW"` stamp icon.
7. **Vacuum** *(Flame Thrower catalyst)* — upright vacuum cleaner icon.
8. **Bed Bugs** *(Chastity Belt catalyst)* — jar of cartoon bugs icon.
9. **Guns Trikimbo** *(Brass Knuckles weapon catalyst)* — crude *MW2* Xbox 360 game box parody icon; 3rd gut arm copying an equipped weapon.

### Dual-Wielding Mini Cartoonish 3D Weapons, `Guns Trikimbo`, `Guns Goro`, Combat VFX, Cartoon Blood & Spinning Gold XP Coins
- **Dual-Wielding Mini Cartoonish 3D Hand Weapons:** Weapon Slot 1 (`weapons[0]`) is visibly held in the survivor's **Right Hand** and Weapon Slot 2 (`weapons[1]`) in the **Left Hand** — even absurd pairings like a **Shotgun** in one hand and a **Sniper** or **Flame Thrower** in the other! All **9 base weapons + 5 weapon HackJobs** feature chunky, exaggerated, instantly readable arcade 3D silhouettes (fat double-wide shotgun barrel & pump, stubby thick pistol with oversized slide, gleaming chunky gold brass knuckles, oversized scope sniper / twin-barrel Barrette, chunky tactical AR, stubby drum SMG, fat rotary grenade launcher / China Lake with star decals, bright red cartoon flamethrower canister + nozzle, chunky padlocked Chastity Belt ring, glowing Dragon's Breath & Horde Hoover vacuum-nozzle) and fire projectiles and muzzle flashes strictly from each hand's **own 3D barrel position**.
- **Bullet & Explosion VFX:**
  - Bright comic **muzzle flash starburst** at the barrel tip on every shot + tiny **ejecting brass shell casings** (for ballistic guns).
  - Stretched glowing **bullet tracer streaks** color-coded by weapon/HackJob (gold ballistic, hot orange Dragon's Breath / Pistol +PP, cyan-white sniper rail streak, spinning silver stars for Metal of Honor).
  - Layered **cartoon explosions** (Grenade Launcher, Pistol +PP, Metal of Honor): bright core flash sphere + expanding shockwave ring + chunky rising white/orange comic smoke puffs + micro screen-shake.
- **Cartoon Blood Bursts & Pooled Floor Splatter Decals:**
  - Juicy crimson/scarlet **blood droplet bursts** on zombie hits and kills (chunky comic particles rather than muddy dust).
  - Lingering dark-red **cartoon blood splatter decals** on the glossy white mall tiles (pooled, capped, and fading cleanly alongside the olive-green 2F railing pancake splats; inspectable via `getBloodDecals()` / `DebugGetBloodDecals`).
- **Spinning Gold XP Coins (Replacing Diamond XP Gems):**
  - Zombies drop chunky **spinning gold XP coins** (round flat disc with metallic gold rim + bright highlight glint) that pop upward in a short cartoon arc on spawn, spin on the glossy floor, and magnet-zip into the player with a crisp **`AudioSynth.PlayCoinClink()`** / coin-clink synth SFX (`getXpCoins()` / `DebugGetXpCoins`, preserving `getXpGems` alias for backward compatibility).
- **`Guns Trikimbo` (`Good` / Blue Item):**
  - **3D Visual:** Sprouts a **3rd arm straight out of the survivor's gut/belly**, holding and firing a copied 3D weapon from its gut-arm barrel (`+8%` bonus extra-arm damage per level on an independent shot timer).
  - **Exact Copy & Scaling Logic (`getTrikimboTarget()`):**
    1. Copies **Weapon 1 (`weapons[0]`)** and scales with it while Weapon 1 is **not evolved**.
    2. If Weapon 1 **is evolved** and Weapon 2 (`weapons[1]`) exists and is **not evolved**, switches to copying **Weapon 2** (the non-evolved weapon) and scales with it.
    3. If **both** weapons are evolved, copies the **evolution of Weapon 2 (`weapons[1]`)** and scales with it (if only 1 weapon exists and is evolved, copies Weapon 1).
- **`Guns Goro` (`Brass Knuckles` weapon `Lv. 3+` + `Guns Trikimbo` item `Lv. 3+` → ITEM):** High-commitment `Weapon + Item → ITEM` HackJob requiring `Lv. 3+` on **both** the **Brass Knuckles weapon** and the **Guns Trikimbo item**. Consumes the Brass Knuckles weapon (freeing its weapon slot so you can draft a fresh second gun!) AND consumes Guns Trikimbo, equipping permanent levelable `Guns Goro` at `Lv. 1` (`+10%` extra-arm damage/lv) in 1 item slot. Removes the gut arm and sprouts a **second set of Left & Right arms directly underneath the main arms (Mortal Kombat Goro style!)**: Lower-Right duplicates Slot 1 (including HackJob evolution) and Lower-Left duplicates Slot 2 (including HackJob evolution, or Slot 1 if single-weapon), firing all **4 barrels** simultaneously!

> **Signature Comedy Icon Gags (Canonical — Always Preserve!):**
> - **Silver Spraypaint:** Metallic silver spray can with a **crinkled brown paper bag tucked right behind it** (plus silver mist puff — *"Witness me!"*).
> - **Guns Trikimbo:** **Crudely drawn parody of the *Call of Duty: Modern Warfare 2* Xbox 360 game box** (bright lime-green Xbox 360 top banner, wonky white plastic box outline, crude blocky soldier in dusty tan, hand-scrawled `"MW2"` / `"360"` comic text).
> - **Guns Goro:** Cheeky **4-armed Goro-style torso brandishing 4 smoking guns** (`IconGenerator.cs` & inline SVGs in `WebPrototype/index.html`).

### Small Stackable Pickups ("Snacks & Trinkets" — Slot-Free Chest Loot)
- **Chests ONLY (No Slots):** Come exclusively from **Store Chests** (inline store chests, 2F overlook kiosks, and 3× gated-store chests; zero in Food Courts). They are **neither weapons nor items**, consume **zero** loadout slots, apply **instantly**, and stack **unlimited** (displayed as compact counted icons on the HUD, e.g. `Snack Crumbs x7`).
- **Tiny Stat Stacks (≈`+1–3%` per stack, rarity-scaled, data-driven in `GameDatabase` / `PICKUPS`):**
  - **Snack Crumbs** (`+dmg%`) · **Sneaker Lace** (`+move speed%`) · **Lucky Penny** (`+luck%`) · **Rubber Band** (`+attack speed%`) · **Mall Map Scrap** (`+pickup radius`) · **Band-Aid Box** (`+max HP` small, **NO instant heal**) · **Shiny Button** (`+crit chance`) · **Gum Wad** (`+knockback`).
- **Mild Weapon-Like Passives (Still Slot-Free, Weak & Tunable):**
  - **Tiny Orbiting Fork** (small orbiting damage) · **Party Popper** (occasional free small burst) · **Mini Mouse-Trap** (random trap dropped under player).

**Supporting Pool:** 6 Non-HackJob Utility Mall Items (*Neon Energy Slushie*, *Mall Coupon Book*, *Berry Blast Smoothie*, *Nitro Cart Wheels* [`+35%` Airborne Dmg, `+20%` Slide Boost, `-30%` Fall Dmg], *THE GOLDEN BUFFET*, *VIP Mall Pass*) + 9 Catalyst Items + 7 Stat Tomes (*Lead Seasoning*, *Trigger Finger*, *Second Helping*, *Mall Walker*, *Buffet Plate*, *Hoover*, *Chef's Kiss*) + Small Stackable Pickups (`PICKUPS`).

---

## 6. Large Anchor Department Stores & High-Risk Ambush Shrines
Inspired by sprawling anchor stores like **SEARS** and **JCPenney**, **2 Anchor Department Stores** branch cleanly **off the sides** of the long concourse corridors via wide side archways so they **NEVER replace or block** any of the 4 exterior corridor-end glass doors:
- **Layout:** Wide side archway entrance, cavernous showroom floor, twin interior display pillars for looping/cover, a standard **Store Chest** on the left, and a glowing crimson **Anchor Risk Shrine** on the right.
- **Risk/Reward Loop:** Stepping into the **Anchor Risk Shrine** immediately triggers `HordeManager.SpawnAnchorAmbush` — unleashing a 24-zombie elite wave (heavy on Mall Cops & Lurchers) plus a **Miniboss** right inside the department store.
- **Payout:** Immediate bonus Store Chest plus the Miniboss's **Golden Supply Crate** (high HackJob / `Oh wow.` drop weight).
- *Future expansion (`T-002` in `AGENT_COMMS/BOARD.md`):* Add 4 distinct anchor themes (Lawn & Garden, Retro Electronics, Toy Megastore, Sporting Goods Lodge) with unique ambush twists.

---

## 4 Always-Present Full-Width `24u` Exterior Glass Doors, Daytime Exterior & Strict One-Way Player-Trapped Threshold
Across **ALL 3 procedural mall layouts** (`LONG_SPINE`, `H_MALL`, and `ASYM_CROSS`), at all **4 outer corridor dead-ends / H-leg outer ends** (**always 4 full-width exterior doors total**, never replaced by Anchor stores), massive *Dead Rising* Entrance Plaza commercial glass banks hold back an impatient exterior horde:
- **Full Corridor-Width Commercial Glass Entrance Banks (`exteriorDoorSpan = 24.0u = wingHalfW * 2`):** Each entrance spans the **entire `24u` width of the corridor**, built from tall aluminum-framed commercial double-glass panels, brushed steel mullions, push-bars, and an exterior vestibule canopy.
- **Visible Sunlit Daytime Exterior Parking Lot:** Outside every one of the 4 full-width exterior glass doors stretches a bright sunlit **daytime exterior parking lot** — pale sunlit asphalt, yellow/white painted parking stall lines, concrete curb/sidewalk, colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, and bright sunny daytime sky visible right through the glass and open doorways.
- **Strict One-Way Player-Trapped Threshold (Core Invariant):**
  - **Zombies** spawn out in the daytime parking lot, press & bang across the entire `24u`-wide glass before breach, and shamble **into** the mall freely once the doors are opened.
  - **The Player (and Mall Cop Segways) can NEVER exit the mall**, even when exterior glass doors are wide open! A permanent **player-only invisible threshold blocker** sits right along each exterior door's inner edge (`±doorThreshold`) and is enforced in both on-foot player and Segway movement/wall resolution.
- **Breach Interaction (`[F]` Key / Clickable WebPrototype Prompt):** Approaching a closed exterior glass bank and pressing **`[F]`** (or clicking the breach prompt in `WebPrototype/index.html`) swings/bursts the full `24u` bank open with a loud shatter/alarm cue, unleashes a *Dead Rising* Entrance Plaza flood down the long corridor, and permanently converts that entrance into an **Active Breach Spawner**.
- **Escalating Risk/Reward Scaling (`doorsBreached`: `0/4` → `1/4` → `2/4` → `3/4` → `4/4`):**
  - **Escalating Challenge (per breached door):** `+45%` spawn rate, `+95` max active zombie cap, higher Lurcher/Mall Cop ratio, and periodic breach surges pouring inward from the daytime parking lot through every open door.
  - **Escalating Reward (per breached door):** `+25%` XP Gain, `+15%` Luck, and an immediate bonus **Breach Supply Crate** dropped right inside the entrance.
  - **All 4 Doors Breached (`4/4` Max-Difficulty Moment):** Unleashes the dramatic full-screen thick-ink comic impact banner **`LET. THEM. EAT. LEEEEEADDDDD`** (`~3.5s` + screen shake + audio stinger) — the sole place the catchphrase fires in the UI!
- **Mall Radar:** Marks closed Full-Width Exterior Glass Doors in **translucent sky-blue/white** and breached doors in **pulsing crimson**.

---

## Gated / Shuttered High-Value Stores (Destructible Security Shutters & 3× Chest Jackpots — NOT Charge Shrines)
To create tense mid-run twin-stick decision-making inside the concourses, **2–3 inline stores per procedural mall** (minimum 2 guaranteed) spawn as high-value **Gated Stores** sealed behind heavy steel security shutters:
- **Gated Store Roster:** Special inline shops — **`GUNS & AMMO`** *(decorative store sign only — zero ammo mechanics or ammo loot)*, **`PAWN & FIREARMS`**, and **`SURPLUS ARMORY`** — stand out with crisp `StoreLightStyle.BrightWhite` tactical interior lighting, bold amber/black hazard-stripe marquee accents, and a heavy corrugated steel **Security Shutter (`360 HP`)** blocking the entrance.
- **NOT Charge Shrines (Clarification):** Shuttered stores are **destructible barriers guarding extra chests/crates** — they are **NOT** stand-in-circle charge shrines (*Megabonk* is stylistic inspiration only). Keep them as shootable `360 HP` steel gates holding **3× Supply Chests**!
- **3× Supply Chest Jackpot:** Inside every gated store wait **3× Supply Chests** (triple normal inline store loot — rolling Small Stackable Pickups + rare weapon/item/upgrade chances) — immediately visible on the Mall Radar (an amber shutter bar guarding 3 cyan chest dots) and peeking behind the storefront slats.
- **Exposed-Back Twin-Stick Breaching:** Unlike Double Glass Mall Doors (`[F]` to breach), security shutters must be **shot or blasted out** using manual twin-stick gunfire, melee shockwaves, or explosives. Cracking a `360 HP` steel gate forces players to aim into the storefront while exposing their back to the chasing mall horde — rewarded with sharp metallic clang audio, bright spark bursts, hit-flash / progressive shutter damage visuals, a live **Shutter HP Bar**, and a heavy metallic crash when the gate finally blows open.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `MallGenerator.Shutters`, `StoreShutterInfo`, `StoreRoomInfo.IsGatedStore` & `BonusChestPositions`, `MallGenerator.DamageShutterAt(...)`, and `AudioSynth.PlayClang()` / `AudioSynth.PlayShutterBreak()`.
  - **WebGL2 (`WebPrototype/index.html`):** `mall.shutters` and `SFX.clang()` / `SFX.shutterBreak()`.

---

## Health & Food Court Healing Rules (Zero Passive Regen — `HUNKY SUIT` Exception — & Finite Food Zones)
To give every brawl, Anchor Risk Shrine ambush, breached glass entrance, and shutter siege lasting spatial tension, healing in *Let. Them. Eat.* is strictly tied to trekking back to the mall's dedicated **Food Courts**:
- **No Passive Health Regeneration & Strictly Food-Only Healing (With One Deliberate Exception):**
  - By default, survivors have **zero passive HP regeneration** over time, **zero lifesteal/kill-healing**, and **zero free instant heals** from items, pickups, or tomes.
  - **Deliberate User-Approved Exception — `HUNKY SUIT` (`SMG + Bong` → ITEM HackJob):** Forging **`HUNKY SUIT`** grants very slow passive HP regeneration (`≈0.5 HP/s` at Lv. 1, scaling with rarity) alongside decent armor (damage reduction). This is the **sole deliberate user-approved exception** to the zero-passive-regen rule — there is still **zero lifesteal**, and Food Courts remain the primary heal!
  - Legacy `VampireSmoothie` (*Berry Vampire Smoothie*) is re-themed to **`Berry Blast Smoothie`** (`+14% Attack Speed & +10% Move Speed` per level — no kill-healing).
  - Max HP upgrades (**Silver Spraypaint**, **Band-Aid Box** small chest pickup, **Buffet Plate Tome** / `ThiccTome`) raise your **Max HP ceiling** without granting instant free HP healing, making every Food Court meal even more impactful.
- **Dedicated Food Courts (1F & 2F) — Strictly NO LOOT:**
  - Every procedural mall generates **2 dedicated Food Court zones** — **1 on Floor 1** (a warm `2900K`-lit dining court alcove with cafeteria tables & counters) and **1 on Floor 2** (an upper mezzanine balcony terrace).
  - Strictly **ZERO Store Chests**, **ZERO Kiosks**, and **ZERO Anchor Risk Shrines** spawn inside any Food Court (and the old inline loot shop `FOOD COURT GRILL` is renamed to `COFFEE ROASTERS` so Food Court branding belongs exclusively to the no-loot healing zones).
  - **Anti-Camping Loop:** Because there is zero loot inside Food Courts, players never camp there — dive into wings and stores for gear, trek back to a Food Court when battered, eat, and move right back out!
- **Finite One-Time Food Pickups (`4–5` per Food Court, `8–10` Total Per Run):**
  - Each Food Court is stocked with **4–5 colorful low-poly tray pickups** resting on tables/counters:
    - **Mall Pretzel** *(Soft Pretzel)* — **`+25 HP`**
    - **Pizza Slice** — **`+35 HP`**
    - **Combo Tray** *(Mystery Combo Tray)* — **`+40 HP`**
    - **Food Court Burger** — **`+50 HP`**
  - **Never Wasted at Full Health:** Walking over a food item **only consumes it when `HP < MaxHP`** (at full health, it stays untouched so you never waste a heal while kiting through!).
  - **Permanently Gone Once Eaten:** Consuming a food item plays a crunchy chomp SFX, restores `min(MaxHP, HP + healAmount)`, and **permanently removes** that meal for the rest of the run (never respawns).
- **Mall Radar Visibility:**
  - Food Court zones render softly tinted on the Mall Radar with **bright green food markers** for every uneaten pickup — each marker vanishes permanently as soon as that food is consumed.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `MallGenerator.FoodCourts` (`List<FoodCourtZone>`), `FoodCourtZone`, `LootManager.FoodPickups` (`List<FoodPickup>`), `FoodPickup`, and `AudioSynth.PlayChomp()`.
  - **WebGL2 (`WebPrototype/index.html`):** `mall.foodCourts`, `mall.foodPickups`, and `SFX.chomp()`.

---

## George A. Romero Slow Shambling Zombies, Low-Wall Stumble & 2F Railing Splat
The mall horde channels classic George A. Romero (*Dawn of the Dead*) — slow, relentless shambling crowds closing in across concourses rather than hyper-fast sprinters — while reacting dynamically to low Floor 1 obstacles and 2nd-floor glass railings:
- **George A. Romero Slow Shamblers (`ROMERO_ZOMBIE_CONFIG` in WebGL2 / `RomeroZombieConfig` in Unity):**
  - **Plodding Speeds (`1.4–3.1 u/s` — NO Fast Sprinters!):**
    - **Shambler (classic):** `1.8 – 2.3 u/s`
    - **Lurcher (slightly brisker, formerly sprinter):** `2.5 – 3.1 u/s` *(still noticeably slower than a walking survivor!)*
    - **Heavy / Brute:** `1.4 – 1.8 u/s`
    - **Ankle-Biter / Small:** `2.2 – 2.7 u/s`
    - **Minibosses:** `1.9 – 2.6 u/s` *(unstoppable slow juggernauts)*
  - **Shambling Gait Animation:** Slower, heavier side-to-side sway, forward-reaching arms, and slight uneven foot-drag bob so zombies unmistakably *shamble* and lurch toward the player.
  - **Relentless Horde Pressure:** Active horde caps are bumped by `~+20%` with zone-aware spawning around the survivor's current mall wing/zone (including offscreen, wing, and daytime parking-lot spawns through breached exterior doors) so the sprawling `392 × 392` mega-mall always feels teeming with encroaching crowds.
- **Clumsy Low-Wall Hobble & Stumble (Floor 1):**
  - Regular (non-boss) zombies no longer get permanently cheesed behind low Floor 1 walls (**Grand Court Fountain border `0.85u`** and **concourse planters `0.78u`**). Floor 1 flow-field baking (`MallNavGrid` / `buildNavGrid`) skips low obstacles so zombies steer directly up to them.
  - On contact (when `StumbleCooldown <= 0`), regular zombies trigger a clumsy **hobble & stumble clamber** (`StumbleTimer = 0.52s`, `StumbleCooldown = 1.1s`, `VerticalVel = 5.4`, brief **`0.55x` horizontal slowdown**, exaggerated forward-pitch wobble animation) — so hopping low walls buys crisp breathing room rather than breaking zombie AI. Full-height store walls, outer mall walls, intact Exterior Glass Doors, and intact Security Shutters always block zombies cleanly.
- **2nd-Floor Balcony Railing Divers & Floor 1 SPLAT Deaths:**
  - Roughly **~1/3 (`34%`) of regular zombies** spawn flagged as **`RailingDiver`** (`railingDiver`).
  - When the player hops over a **2nd-floor balcony railing (`0.92u`)** down to Floor 1 (`y < 2.2`), `RailingDiver` zombies chasing on Floor 2 (`FLOOR2_Y = 8.8`) dumbly **stumble straight over the railing** after you (`FallingFrom2F = true`, `StumbleTimer = 0.9s`, `VerticalVel = 3.2`, outward tumble impulse into the atrium) and **spin head-over-heels in mid-air**.
  - On impact with Floor 1 (`floorY < 1.5`), tumbling zombies **SPLAT flat** — **instant death** that **counts as a kill and drops a spinning gold XP coin**, fires a juicy cartoon pancake-splat crunch (`AudioSynth.PlayBigSplat()` / `SFX.bigSplat()`), and leaves a flat olive-green **cartoon splat decal** fading over ~7 seconds alongside the pooled dark-red **cartoon blood splatter decals** left by combat hits & kills (plus splat particles & floating **`SPLAT!`** text in WebGL2).
  - The remaining **~2/3 of regular zombies** and **all Minibosses** stay blocked by 2F railings and route safely down the 4 escalators to hunt you down.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `RomeroZombieConfig`, `WallBox.IsLowObstacle`, `WallBox.IsRailing`, `MallGenerator.ResolveWallsXZ(...)` overload (`ignoreLowObstacles`/`ignoreRailings`/`hitLowObstacle`/`hitRailing`), `ZombieUnit.StumbleTimer` / `StumbleCooldown` / `VerticalVel` / `FallingFrom2F` / `RailingDiver`, pooled GPU-instanced `SplatDecal` (`MaxSplats = 48`) & pooled floor blood decals, and `AudioSynth.PlayBigSplat()`.
  - **WebGL2 (`WebPrototype/index.html`):** `ROMERO_ZOMBIE_CONFIG`, `w.isLowObstacle`, `w.isRailing`, `railingDiver`, `fallingFrom2F`, `stumbleTimer`, `stumbleCooldown`, `splatDecals`, `bloodDecals`, and `SFX.bigSplat()`.

---

## Mall Cop Segways
Rideable mall-security Segway PTs provide temporary, finite-charge bursts of mobility and crowd ramming across both floors without cluttering the survivor's loadout:
- **World Vehicles — NOT Weapons, Items, or Pickups:**
  - Segways are **world vehicles**, never weapons, items, or pickups — they **never consume a `2/2` weapon slot or `4/4` item slot**.
  - Multiple Segways exist across the mall simultaneously; the player can hop onto any parked Segway that still has charge.
- **Mount / Dismount & Park Anywhere (`[F]`):**
  - Uses the same **`[F]`** interact key as Double Glass Mall Doors. Approaching a charged parked Segway (within `~2.2u`) shows **`[F] Ride Segway (XX%)`**; while mounted, the prompt reads **`[F] Park Segway`**.
  - Dismounting is instant anywhere (nudging safely to the nearest clear spot if next to a wall or shutter), leaving the Segway parked right where you stepped off, facing your direction. Zombies ignore parked Segways (non-solid prop).
- **Per-Segway Finite Battery (Drains Only While Riding — Never Recharges):**
  - Every Segway tracks its own independent **`0–100%`** battery (`segwayBatteryMax = 100`; procedural world spawns start at random **`70–100%`** charge, rare chest spawns start at **`100%`**).
  - Battery drains **only while mounted** — primarily while moving (`drainPerSecMoving = 2.0`, ~50 seconds of continuous riding from 100%) with a minor mounted-idle draw (`0.2/s`).
  - A parked Segway retains its remaining charge indefinitely and **never recharges or regenerates** (preserving the game's scarce-resources tension).
  - At **`0%`**, the player is automatically dismounted with a sad `"beep-beep…"` / **`BATTERY DEAD`** floating alert; the depleted Segway remains in the world as a non-rideable prop husk (grey battery readout, beacon off).
- **Riding Physics, Combat & Disabled Actions:**
  - **Speed & Handling:** Boosts move speed by **`×1.85`** (tunable) with smooth acceleration/deceleration, slightly wider turning, and subtle lean tilt.
  - **Hop & Slide Disabled While Mounted:** **Mild Hop (`Space`/`A`)** and **Escalator Slide (`Shift`/`Ctrl`/`B`)** are **disabled while mounted**. Escalators and 1F↔2F floor transitions work as normal riding movement; 2F glass railings still block movement so players cannot drive off a 2F ledge (2F fall damage is not applicable while mounted).
  - **Unchanged Gunplay & Vulnerability:** The survivor stands on the platform holding the handlebar while weapons still fire normally from both hands (both `AUTO AIM` and `MANUAL TWIN-STICK` control styles, dual-wielding, `Guns Trikimbo`, and `Guns Goro` work identically). Riders still take normal zombie damage with zero extra armor or protection.
  - **Crowd Ramming:** Riding at speed into regular zombies knocks them back and deals small tunable damage (`rammingDamage`, per-zombie `0.6s` cooldown); never kills Minibosses outright and deals zero damage to the player.
- **Mall-Cop Visuals, HUD & Synth SFX:**
  - Stylized cartoon two-wheeled stand-up Segway PT (`ToonMallURP` / WebGL2 toon parity): white body with navy trim, flashing yellow-orange security beacon on top, chunky treaded wheels, black T-handlebar, front headlight, `"SECURITY"` platform sticker, 4-bar handlebar LED (`green → yellow → red`, blinking below `15%`), and world-space charge indicator when nearby (`within 6u`).
  - **HUD & Mall Radar:** Displays a mounted Segway battery bar (`🔋 XX%`) near the health/dash area, compact floating `%` labels above nearby parked Segways (`within 6u`), and small Segway dots on the Mall Radar.
  - **Synth SFX:** Mount ding, speed-pitched rolling motor hum while moving, low-battery warning beeps, dead wah-wah, and dismount ka-clunk.
- **Procedural Spawning (`~10–12` per Run — Never in Gated Stores or Food Courts):**
  - Placed procedurally at: (1) each of the 4 concourse wings' security kiosk / dead-end-near-door areas (`1` per wing), (2) `1` in the Grand Court near the fountain, (3) `1` at each Anchor Department Store entrance, and (4) `1` on 2F near each escalator top — plus a rare tunable chest drop (`chestSegwayChance ≈ 0.04`) from non-food-court chests that spawns a fresh `100%` Segway beside the chest.
  - Strictly **never** spawns inside gated/shuttered stores or Food Court no-loot zones.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `Assets/Scripts/Vehicles/SegwayManager.cs`, `SegwayConfig` (data-driven tunables), `AudioSynth` Segway SFX, `PlayerController` mount/dismount & hop/slide lock, `MallGenerator` placement hooks, `HordeManager` ram knockback hook, `LootManager` rare chest Segway spawn, `GameHUD` battery bar/labels/radar, and matching `Debug*` helpers.
  - **WebGL2 (`WebPrototype/index.html`):** `SEGWAY_CONFIG` tunables and `window.__LTE_DEBUG__` helpers (`spawnSegway`, `getSegways`, `mountNearestSegway`, `dismountSegway`, `getSegwayState`).

---

## 7. Pinned Ideas — Secret Backrooms Area
> **STATUS: PINNED / TEASER HOOK LIVE — DESIGN OPEN FOR `@human`, `@grok`, AND `@antigravity`**

Tucked cleanly on the side wall near the **West Concourse Wing** (clear of the West dead-end Double Glass Mall Doors), `MallGenerator.cs` (`BackroomsDoorPosition`) and `WebPrototype/index.html` already place a mysterious, humming yellow maintenance door labeled **`EMPLOYEES ONLY [LOCKED]`** (marked as a yellow dot on the Mall Radar).

We intentionally pinned the full implementation so the team can riff on it and nail the contrast between the **sunlit 90s megamall** and the **eerie fluorescent mall service corridors / Backrooms**.

### Open Design Questions to Riff On (`T-003`)
1. **Unlock Condition:** How does a player crack open `"EMPLOYEES ONLY"` during a run?
   - *Option A:* Drops a **Mall Manager Keycard** after clearing at least one **Anchor Risk Shrine** Miniboss.
   - *Option B:* Shoot/break 3 hidden electrical breaker boxes on Floor 2 balconies to kill the magnetic door lock.
   - *Option C:* Secret interaction — slide into the door at max escalator momentum (or while punching it with *Brass Knuckles*) to pop the latch.
2. **Atmosphere & Geometry Shift:**
   - Instant visual/audio snap from sunlit skylight terrazzo → **buzzing 60Hz fluorescent hum**, damp mono-yellow carpet, low acoustic ceiling tiles, and tight shifting drywall mazes (`MallGenerator` sub-arena or seamless warp zone).
3. **Gameplay Loop Inside:**
   - Is it a **60-second Greed Vault** (grab cursed/overpowered loot and sprint back to the exit door before the lights cut out), an **endless infinite-scaling overtime zone**, or a **secret Boss Floor** (*The Night Shift Manager*)?
4. **Exclusive Backrooms Rewards:**
   - Could it hide a **10th Secret "Forbidden" HackJob**, a **Cursed Catalyst** (huge power + weird drawback, like *Flickering Fluorescent Tube* or *Stolen Master Keyring*), or permanent meta-unlocks?
5. **Escape / Return Mechanic:**
   - Do you fight back to the original `"EMPLOYEES ONLY"` door, find a randomly placed **Fire Exit** with a screeching alarm that spawns a mega-horde on exit, or drop down a laundry chute back into the Grand Court fountain?

*Drop your pitches in `AGENT_COMMS/BOARD.md` (`T-003`) or append a signed proposal right below!*
