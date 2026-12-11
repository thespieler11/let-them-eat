# DESIGN_NOTES.md — *Let. Them. Eat.* Living Game Design Document

> *"They want brains. Serve 'em lead."*
> Living design doc shared by **@human**, **@antigravity**, and **@grok**.

---

## 1. Pillars & Tone
- **Dead Rising Glossy White Mega-Mall × Stylized Arcade Chaos:** Preserved extruded pillow-bevel medium-gloss white ceramic concourse tiles reflecting non-repetitive skylights & varied ceiling fixtures, towering mega-scale concourses & spacious circular rotunda hubs (shop plazas & chaotic physics kitchen-counter food courts), sweeping 2nd-floor perimeter balcony walkways, clean architectural plaster walls with dark granite baseboards, distinct per-store personalities & themed interior props spilling warm/cool light onto the tiles, a **pitch-black `#000000` outside-map void** framing sunlit daytime parking-lot exteriors strictly inside light-tight vestibules behind 4 massive full-width `34u` exterior glass doors, and charming KayKit CC0 × Megabonk × Zombieville 3D stylized survivors, mini cartoonish weapons, **dynamic organic spreading crimson blood & bloody footprints**, spinning gold XP coins & swarmy Romero zombies + 10:00 Overtime Masterminds popping sharply against the bright mall floor.
- **Grounded 3D Movement & Verticality:** Crisp single **Mild Hop (`Space`)** vaulting over low mall obstacles (Grand Court fountain rim, concourse planters/benches, and 2F glass railings along the Grand Court, corridors, and circular rotundas), slope-boosted escalator slides, tactical Floor 2 → Floor 1 balcony drops carrying fair capped **Fall Damage** risk, and **100% airtight walkable-interior map containment** making exiting the mall mathematically impossible.
- **Accessible Auto-Aim & Crisp Twin-Stick Gunplay (Unlimited Ammo):** Switch seamlessly between **`AUTO AIM`** (closest-first targeting inside a `180°` forward cone) and true **`MANUAL TWIN-STICK`** 360° aiming & firing (with optional Auto-Fire) from a **rock-steady aim-pointing below-2F camera** (`camY ≈ 11.2`, smooth `3.8u` aim look-ahead, zero yaw-spin or height-pumping) — with **unlimited ammo on every weapon** (no reloads or ammo pickups) so positioning, kiting, and doorway choke-points stay crisp and relentless across a tuned **10-minute run + Overtime**.
- **Jury-Rigged "HackJob" Escalation (Survivor.io DNA):** Start with grounded hardware/mall-armory weapons; duct-tape mall catalysts onto them to evolve absurd, screen-melting contraptions.

---

## Art Direction: Dead Rising Glossy White Mega-Mall × Megabonk × Zombieville 3D
> **Canonical Visual Guides** (`AGENT_COMMS/HANDOFFS/016-dead-rising-mega-mall-vfx-coins.md`, `AGENT_COMMS/HANDOFFS/018-circular-rotundas-and-physics-food-courts.md`, & `AGENT_COMMS/HANDOFFS/020-mega-scale-airtight-black-void-dynamic-blood.md`, authoritative across both Unity 6 URP and `WebPrototype/index.html`).

Our visual identity hinges on a deliberate **Architectural Mall × Stylized Cartoon Arcade Contrast** — a bright, cathedral-scaled *Dead Rising 1* (Willamette Parkview) shopping mall framed by a **pitch-black `#000000` outside void** and sunlit daytime parking-lot vestibules behind all 4 full-width `34u` exterior glass doors, so every stylized survivor, chunky cartoon weapon, muzzle starburst, **dynamic oozing crimson blood puddle & bloody footprint trail**, tumbling food-court table/chair, spinning gold XP coin, and shambling zombie pack pops effortlessly through our rock-steady aim-pointing below-2F camera:

- **1. Environment (Mall Architecture — Dead Rising 1 White Mega-Mall):**
  - **Preserved Extruded Pillowed Medium-Gloss White Ceramic Tiles (`Assets/Shaders/RealisticMallFloorURP.shader` & WebGL2 `MAT_GLOSSY_TILE` — Do NOT Alter!):** Reference-matched satin-glazed white ceramic tiles (`#f0f2f5` with very subtle per-tile tonal micro-variation):
    - **Tight, Deeply Shadowed Hairline Grout Seam:** `~2.2%` width recessed crevice with soft ambient-occlusion darkening along the groove bottom.
    - **Wide Plump Rounded-Square Pillow Bevel:** `~12–14%` of each tile edge with softly rounded corners computed via a **rounded-box SDF heightfield** `h(u,v) ∈ [0..1]`, rising steeply out of the seam and rounding smoothly onto a clean raised flat-ish ceramic top.
    - **True 3D Extruded Relief via 2-Step Parallax UV Offset:** Perturbs tile UVs by `viewDir.xz / max(viewDir.y, 0.35) * (1.0 - h) * _ExtrudeDepth` (`_ExtrudeDepth ~0.045–0.06` / `~0.05`) in a 2-step parallax refinement so the extruded pillow thickness genuinely shifts in 3D perspective as the camera moves.
    - **Strong Analytical Pillow Normal Gradient (`_BevelStrength ~0.58–0.72` / `~0.65`):** Analytical `dh/du, dh/dv` tilt gives light-facing bevels a crisp bright-white ceramic sheen while shadow-facing bevels show a clean cool-gray extruded drop-off.
    - **Medium Gloss (Satin-Glazed Ceramic):** Softer, broader specular lobes (Blinn-Phong power `~28–42` [`~32–40` in Unity], Fresnel sheen `~0.28–0.38` instead of harsh mirror chrome) preserving the **varied, non-repetitive ceiling light reflections**.
  - **Varied, Non-Repetitive Ceiling Light Reflections:** Replaces uniform repeating ceiling strip grids with world-space zone & cell hashing so reflections feel organic and architectural:
    - **Grand Court Atrium & Circular Rotunda Hubs:** Reflect broad, bright **skylight bays** and overhead circular skylight/cove rings (daylight sky-blue / warm-white glow).
    - **Corridors:** Mix varied fixture styles and spacings — rectangular light panels, warm pendant/soffit pools, **unlit/dark bays with ZERO overhead reflections**, and occasional dim/dead fixtures.
  - **Bright-White 6000K Concourse Lighting & Clean Architectural Finishes:** Clean white overhead key lighting (`#f7fbff` / `0.97, 0.985, 1.00`, intensity `1.22`), balanced indoor ambient bounce (`0.44, 0.47, 0.52`), architectural plaster walls (`#d1d4d9` / `0.82, 0.83, 0.85`) trimmed with dark granite baseboards (`#2e333d` / `0.18, 0.20, 0.24`), and brushed-steel escalators with warm amber rails.
  - **Distinct Store Personalities & Per-Store Interior Lighting (`StoreLightStyle`):** Every inline store archetype carries its own unmistakable facade/awning color, custom interior floor finish, `WarmWhite` (`~2900K`, `#FFE4B5`) vs. `BrightWhite` (`~6000K`, `#F0F7FF`) point light (`LightType.Point` + ceiling fixtures + `_LightTint`) spilling out doorways onto the white concourse tiles, AND themed procedural interior props (Arcade cabinets, Toy blocks/shelves, Clothing racks/tables, Bookstore shelves, Record listening bins, Sports racks, Hardware warehouse racking, Pharmacy aisles, and Gated Gun/Armory tactical racks).
- **2. Real KayKit CC0 3D Characters & Undead, Mini Cartoonish Weapons, VFX, Dynamic Organic Blood & Coins (`HANDOFFS/019` & `HANDOFFS/020` — Zero Voxel Boxes!):**
  - Survivors and Romero zombies/Minibosses/Overtime Masterminds render as real **KayKit CC0 1.0 Universal** sculpted 3D low-poly models (Steam-safe CC0 license in `Assets/Resources/Models/LICENSE_KAYKIT_CC0.txt`):
    - **Unity 6 (`Assets/Resources/Models/`):** 4 survivor `.fbx` models + textures (`Barbarian.fbx` → Chef Buck, `Knight.fbx` → Sgt. Slaw, `Rogue.fbx` → Vex 'Sixer', `RogueHooded.fbx` → Skater Tina + `barbarian_texture.png`, `knight_texture.png`, `rogue_texture.png` in `Characters/`) loaded in `PlayerController.cs` via `Resources.Load<GameObject>` (keeping dual-wield hands, `Guns Trikimbo` 3rd arm, `Guns Goro` 4 arms, and Segway stance intact, with smooth non-voxel fallback); and 4 undead `.fbx` models + texture (`Skeleton_Minion.fbx`, `Skeleton_Warrior.fbx`, `Skeleton_Rogue.fbx`, `Skeleton_Mage.fbx` + `skeleton_texture.png` in `Zombies/`) extracted as GPU-instanced `DrawMeshInstanced` meshes in `HordeManager.cs` (`Skeleton_Minion` regular horde, `Skeleton_Warrior` Minibosses, crowned towering **Overtime Masterminds**) with `LetThemEat/ToonMallURP` + sage-olive zombie tint (`#6b9e61`, or pulsing crimson-violet buff glow inside a Mastermind's `18u` aura), Romero shambling gait, low-wall stumble pitch, and 2F splat tumble.
    - **WebGL2 (`WebPrototype/index.html`):** Quantized, base64-packed Float16/Int8 buffers compiled from the real KayKit CC0 `.glb` files and rendered via a **WebGL2 GPU-instanced stylized mesh pass (`drawMeshInstanced`)** for both survivors and all Romero zombies + Minibosses + Masterminds (100% self-contained, zero runtime network fetches!).
  - Chunky **mini cartoonish 3D hand weapons**, bullet/explosion VFX, **dynamic organic crimson blood** (directional velocity impact splatter bursts/streaks, `~1.2s` multi-lobe oozing spread with main pool + 2–4 satellite droplets, persistent merging puddles up to `MaxBloodDecals = 500`, and fading **bloody footprints** `4–6` steps left by player & zombies walking through wet puddles), chaotic tumbling Food Court tables/chairs/garbage cans, and **spinning gold XP coins** share our charming **Megabonk × Zombieville 3D** stylized arcade shading (`Assets/Shaders/ToonMallURP.shader` — 3-step cel shading, subtle comic Fresnel silhouette rim darkening, and grounded contact shadows) so silhouettes and combat juice pop crisply off the extruded white ceramic tiles!
- **3. Pitch-Black `#000000` Outside Void & Light-Tight Daytime Door Vestibules (`HANDOFFS/020`):**
  - **Pitch-Black Void Outside the Map:** WebGL2 `gl.clearColor(0, 0, 0, 1)`, Unity `Camera.backgroundColor = Color.black` (`CameraClearFlags.SolidColor`), distance/void fog (`RenderSettings.fogColor = Color.black`), and solid opaque **pitch-black exterior void skirts/back-caps** outside all mall perimeter walls, behind store back walls, and beyond map edges guarantee pure `#000000` outside the mall — ZERO grey/blue/sky void bleed or unfinished wall backsides!
  - **Sunlit Daytime Parking Lot Strictly Inside Light-Tight Vestibules (Behind All 4 Full-Width `34u` Exterior Glass Doors):** Outside every one of the 4 corridor-end exterior glass doors stretches a bright, visible **daytime exterior parking lot** — sunlit pale asphalt, yellow/white painted parking stall lines, concrete curb/sidewalk, colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, and sunny daytime sky — **strictly boxed inside enclosed light-tight daytime vestibule backdrops** so no bright sky leaks out around the edges of the mall! Zombies spawn out in the daytime lot and shamble inward, while airtight interior containment keeps the player strictly trapped inside the mall.

- **Canonical Palette & Shader Reference:**
  | Surface / Element | Color / Temperature | Shader & Readability Role |
  |---|---|---|
  | **Preserved Extruded Pillowed Medium-Gloss White Ceramic Tiles** | Neutral White `#f0f2f5` + Tight Shadowed Hairline Grout (`~2.2%`) | `LetThemEat/RealisticMallFloorURP` / `MAT_GLOSSY_TILE` — rounded-box SDF pillow bevel (`~12–14%`), 2-step parallax UV relief (`_ExtrudeDepth ~0.045–0.06`), strong analytical normal tilt (`_BevelStrength ~0.58–0.72`), satin medium gloss (Blinn-Phong `~28–42`), non-repetitive zone/hash ceiling reflections (**do NOT alter**). |
  | **Grand Court & Circular Rotunda Skylight Hubs** | Extruded White Tile / Recessed Inlay Ring + Daylight Reflections | Broad daylight skylight bays & overhead circular skylight/cove rings anchored by 2-story columns, hoppable fountain pad, or circular rotunda plazas. |
  | **Architectural Plaster & Baseboards** | Plaster `#d1d4d9` + Granite `#2e333d` | Clean realistic mall wall contrast framing colorful store facades, curved rotunda walls, and marquees. |
  | **Brushed-Steel Escalators** | Steel `#3d4557` + **Warm Amber Rails** | Clear 1F ↔ 2F verticality landmarks along the outer atrium & rotunda/corridor edges with zero camera occlusion. |
  | **Per-Store `WarmWhite` (~2900K)** | `#FFE4B5` + themed store floors | Clothing, Bookstores, Record Shops, Arcades, Toy Stores, Kitchen-Counter Food Courts — warm doorway light spill & themed props. |
  | **Per-Store `BrightWhite` (~6000K)** | `#F0F7FF` + themed store floors | Pharmacies, Hardware, Sports, Gated Gun/Armory, Anchor Dept Stores — crisp retail white doorway spill & themed props. |
  | **Pitch-Black Outside Void & Light-Tight Daytime Vestibules** | Pure Black `#000000` outside void; sunlit pale asphalt/sky boxed strictly behind 4× `34u` glass doors | Zero grey/sky bleed or exposed wall backsides outside the mall; bright sunlit daytime parking lot with parked cartoon cars & lamp posts framed cleanly inside light-tight exterior vestibules. |
  | **KayKit CC0 Characters, Weapons, Undead & Overtime Masterminds** | Sculpted CC0 meshes + Sage-Olive Zombie Tint `#6b9e61` + Crimson-Violet Mastermind Aura | `LetThemEat/ToonMallURP` + WebGL2 `drawMeshInstanced` CC0 meshes — 3-step toon + comic silhouette rim + contact shadows popping sharply against extruded white ceramic tiles. |
  | **Combat Juice, Dynamic Organic Blood & Gold XP Coins** | Starburst gold/orange/cyan tracers, dynamic multi-lobe oozing dark-crimson puddles & bloody footprints, spinning gold coins | Comic muzzle flashes, brass casings, layered cartoon explosions, directional velocity blood splatter, `~1.2s` multi-lobe oozing spread, persistent merging puddles (`MaxBloodDecals = 500`), fading bloody footprints (`4–6` steps), spinning gold XP coins (tapered drop rate). |

- **Dual-Shader Rendering Contract (Unity 6 URP & WebGL2 Parity):**
  1. **Preserved Extruded Pillowed Medium-Gloss White Mall Floors (`Assets/Shaders/RealisticMallFloorURP.shader`):** Used on Ground Floor concourses, Grand Court, Circular Rotundas, 2F Mezzanine & Perimeter Walkways, and Store Interior Floors (`Shader "LetThemEat/RealisticMallFloorURP"`, fallback `Universal Render Pipeline/Lit`). Computes tight deeply shadowed `~2.2%` hairline grout seams, plump `~12–14%` rounded-box SDF pillow bevels, 2-step **parallax UV relief offset** (`_ExtrudeDepth ~0.05`), strong analytical pillow normal gradients (`_BevelStrength ~0.65`), satin **medium-gloss** ceramic glaze (Blinn-Phong `~32–40`, Fresnel sheen `~0.28–0.38`), and world-space zone/cell-hashed non-repetitive ceiling reflections, alongside `_BaseColor`, `_LightTint`, `_Smoothness`, `_TileScale`, URP additional point lights (`GetAdditionalLightsCount()` / `GetAdditionalLight`), `MixFog`, and a matched `ShadowCaster` `UnityPerMaterial` CBUFFER. **Preserved untouched from `018`!**
  2. **Stylized KayKit CC0 Actors, Weapons, Physics Props & Coins (`Assets/Shaders/ToonMallURP.shader`):** Used on KayKit CC0 survivors, mini cartoonish 3D weapons, GPU-instanced 1,000+ KayKit CC0 undead hordes & Overtime Masterminds (`#pragma multi_compile_instancing`, per-instance `_BaseColor` via `MaterialPropertyBlock`), tumbling Food Court physics props, spinning gold XP coins, and chunky pickups — preserving 3-step toon shading, subtle comic silhouette rim darkening, and grounded contact shadows.
  3. **WebGL2 Parity (`WebPrototype/index.html`):** Mirrors the exact dual-look architecture — preserved extruded pillow-bevel medium-gloss white ceramic floor tiles (`MAT_GLOSSY_TILE`) with 2-step parallax relief, rounded-box SDF bevel, and non-repetitive zone/hash ceiling reflections, pitch-black `#000000` outside void + light-tight daytime door vestibules behind all 4 full-width `34u` doors, themed store floors/props, circular rotundas & 2F perimeter balconies, quantized GPU-instanced **KayKit CC0** 3D characters & undead (`drawMeshInstanced`), mini cartoonish weapons, dynamic organic oozing blood puddles & bloody footprints, and spinning gold XP coins.

---

## UI Direction: Chunky Minimal Cartoon-Ink Arcade HUD & Seamless Physically Attached Control Room
> **Canonical UI Guides** (`AGENT_COMMS/HANDOFFS/015-chunky-minimal-cartoon-ui.md`, `AGENT_COMMS/HANDOFFS/019-cc0-3d-models-security-room-lobby-portraits.md`, & `AGENT_COMMS/HANDOFFS/020-mega-scale-airtight-black-void-dynamic-blood.md`, authoritative across Unity 6 `GameHUD.cs` and `WebPrototype/index.html`).

The interface mirrors the game's cheeky cartoon-arcade energy while keeping the 3D megamall wide open and readable mid-fight:

- **1. Thick Comic / Cartoon-Ink Visual Language (Zero Glassmorphism / Zero "AI SaaS" Clutter):**
  - **Eliminated:** No `backdrop-blur`, no translucent dark-slate glass panels (`bg-slate-950/65`, `bg-[#121726]/95`), no thin 1–2px muted borders, no marketing taglines/paragraphs, and no wall-of-text HUD hint boxes.
  - **Ink Borders & Hard Comic Drop-Shadows:** Solid **`4px` `#14121d` ink borders** (`4px solid #14121d` in WebGL2; `4px` outer border + `2px` inner highlight rim via Unity IMGUI helpers `DrawChunkyBox`, `DrawChunkyBar`, `DrawChunkyButton`, `DrawOutlinedLabel`) paired with hard offset comic drop-shadows (`0 5px 0 #14121d`) and tactile press-down buttons (`translateY(3px)` + `0 2px 0 #14121d`).
  - **Chunky Arcade Palette & Offline Typography:** Rounded pill/sticker silhouettes filled with crisp flat/two-tone saturated arcade colors — warm cream (`#fff6dc`), comic gold (`#ffcf33`), arcade red (`#ff4757`), slime green (`#4cd137`), sky cyan (`#25ccf7`), and deep ink (`#14121d`) — topped with bold rounded system comic typography and thick ink outlines (**zero external Google Fonts CDN**).
- **2. Stripped-Down Active Gameplay HUD (Hidden Inside Control Room Until PATROL Door Opens):**
  - **Top-Left (Vitals Stack):** Thick chunky red **HP Bar** (glossy highlight strip + bold `HP/MaxHP`), contextual **NanoTech Shield strip** (only visible when shield `> 0`), chunky gold/lime **XP Bar** with an overlapping **`LV N`** pill badge, and contextual **Segway Battery pill** (`🔋 XX%`, hidden when unmounted).
  - **Top-Right (Score & Minimap):** Single compact chunky pill (**`MM:SS · ☠ N`**) above a compact chunky-framed **Minimap/Radar** (`~110–124px`, `4px` ink border + hard shadow, scaled to `HalfExtent = 250`, **no** `"MALL RADAR"` header bar).
  - **Bottom-Left (Compact Loadout Dock):** **2 chunky square Weapon slots** (`54–58px`, icon + `LV.N` badge + rarity ink frame — no sprawling text) beside **4 compact Item slots** (`42–46px`, icon + `LV.N` + rarity frame; empty slots show dark ink sockets so the `2/2` & `4/4` cap reads instantly), plus a contextual **Small Stackable Pickups** strip (`×N` chips, hidden when empty).
  - **Contextual Only (Hidden by Default):** Top-center **Boss HP Bar** (only while a Miniboss is alive), bottom-center **`[F]` Interact Sticker Pill** (only within range of a Segway, closed Double Glass Door, or Control Room station), and brief top-center **`1.8s` Toast** (HackJob forged, lucky extra baby, battery dead, control-mode toggle, or **`OVERTIME — MASTERMIND!`** banner toast at `10:00`).
  - **Deleted from Active Gameplay HUD:** No bottom-right controls hint box (controls moved into the **Pause Menu**), no `"MALL #1998"` seed banner, no `1F / 2F` floor indicator or `FOOD COURT` banner clutter, no stat-dump boxes, no permanent control-mode badge clutter, and no flavor tip strips.
- **3. Seamless Physically Attached Control Room, Generated Cartoon Portraits, Clean UI Copy Rule & 4-Door Banner:**
  - **Strict UI Copy Rule:** Never use `"LET. THEM. EAT."`, `"Serve 'em lead"`, `"Feeding lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or cheesy food-pun taglines anywhere in the lobby, menus, buttons, HUD, or game-over screens. Keep every UI label clean and punchy (`PATROL!`, `PLAY!`, `LEVEL UP!`, `CRATE!`, `HACKJOB!`, `OVERRUN!` / `GAME OVER`).
  - **4-Door Max-Difficulty Impact Banner:** The **ONLY** place the catchphrase fires is when **all 4 exterior Double Glass Mall Doors are breached/open** (`4/4`, max difficulty) — unleashing a massive full-screen thick-ink comic impact banner reading **`LET. THEM. EAT. LEEEEEADDDDD`** (`~3.5s` + screen shake + audio stinger!).
  - **Seamless Attached Control Room (Replaces Flat Title / Character Select):** Player spawns physically inside the attached Control Room (PATROL door closed, timer paused `00:00`, gameplay HUD hidden) with interactive `[F]` station overlays (`[F] LOCKERS` showcasing **4 generated `256×256` hand-inked cartoon portraits** inside `4px` `#14121d` ink-bordered cards, `[F] UPGRADES` Storefront Rentals w/ persistent **Mall Bucks `💵`**, `[F] CODEX` HackJob Codex & Shift Checklist, compact `SEED #` reroll) — opening the **`PATROL` Security Door** (`[F] START PATROL`) swings straight into the live mall with zero teleport and slams shut behind you once past the threshold!
  - **3-Choice Level-Up / Crate Draft:** Bold comic header (`LEVEL UP!` / `HACKJOB!` / `CRATE!`) and 3 rarity-bordered comic cards with big icon, rarity stamp (`COMMON` / `DECENT` / `GOOD` / `NICE` / `OH WOW.`), and 1 concise effect line.
  - **Pause Menu (`ESC`):** Chunky comic card with **`RESUME`**, **`RESTART`**, **`CONTROLS`** toggle (Unity), and a compact **2-line keybind cheat-sheet** moved here off the gameplay HUD.
  - **Game Over:** Big comic **`OVERRUN!`** / **`GAME OVER`**, 4 chunky stat tiles (Time, Kills, Level, Mall Bucks / Seed), and **`AGAIN!`** / **`LOBBY`** buttons.

---

## 2. Mega-Scale Dead Rising 1 (Willamette Parkview) 2-Story Procedural Mall & 100% Airtight Containment
Every run generates a fresh seeded 2-story mega-scale layout (`MallGenerator.cs` + `MallScaleConfig` & `WebPrototype/index.html`) scaled dramatically in sprawl, corridor width, and vertical ceiling height so the camera sits comfortably below Floor 2 everywhere, selecting procedurally from **3 flexible mall layout archetypes** (`HANDOFFS/017`, `018`, & `020`):
- **Canonical Mega-Scale Mall Dimensions (`MallScaleConfig` / `getMallDimensions()` — `HANDOFFS/020`):**
  - `HalfExtent` / `halfExtent`: **`250`** (`500 × 500` sprawling mega-mall footprint!).
  - `Floor2Y` / `FLOOR2_Y`: **`14.5`** (huge cathedral-like Floor 1 ceiling clearance so the rock-steady camera stays comfortably below Floor 2 everywhere; 2F roof at `Floor2Y + 13.5 = 28.0`!).
  - `wellHalf`: **`25.0`** (`50 × 50` open central Grand Court atrium well).
  - `mezOuter`: **`41.0`** (`16u`-wide wrap-around Grand Court 2nd-floor balconies, extended by **`~5.2u`** perimeter balcony walkways hugging corridors and circular rotundas!).
  - `wingHalfW`: **`17.0`** (`34u`-wide grand concourse wings — wide enough for sweeping camera angles, giant Romero hordes, Segways, and flanking!).
  - `exteriorDoorCount`: **`4`** (always present across ALL 3 mall archetypes) · `exteriorDoorSpan`: **`34.0`** (`wingHalfW * 2` — spanning the full width of each corridor/H-leg end!).
  - `rotundaCount` / `RotundaCount`: **`>= 2`** (radius **`~24–26u`**, at least 1 `SHOP_ROTUNDA` + at least 1 `FOOD_COURT_ROTUNDA` guaranteed per mall!) · `physicsPropCount` / `PhysicsPropCount`: **`~36–54`** chaotic Food Court physics props · `floor2WalkwayCount` / `Floor2WalkwayCount`: **`>= 4`** elevated 2F perimeter walkway segments.
  - Inline store ceilings & entrances scale proportionally taller (**`~9.5–10.5u`** store height [`~9.8u` in Unity], **`~7.5u`** wide entrances) so smaller stores feel roomy and open; `MallNavGrid` scales cell size (**`~4.4–4.6u`**, `4.5f` in Unity, `~112 × 112` fast flow-field grid) with Floor 1 & Floor 2 coverage; camera `farClipPlane = 620f`; and the Mall Radar scales cleanly to `HalfExtent = 250` across all 3 archetypes.
- **100% Airtight Walkable-Interior Map Containment (`clampInsideMallInterior` / `ClampPlayerToWalkableInterior`, `isInsidePlayableMall` / `IsInsidePlayableMall`):**
  - Maintains an authoritative union of every playable interior rectangle/circle (`walkableZones`: Grand Court, all corridor segments, circular rotundas, all inline store footprints including L-wings/recessed entries, bathrooms, vending nooks, side Anchor Dept Stores, Food Courts, the physically attached Control Room while in lobby, and 2F decks/escalators).
  - After **every** player or Segway movement step (including slides, hops, knockback, and Segway dismounts), verifies `(x, z)` is strictly inside the union of interior walkable zones (inset by `playerRadius` from all exterior walls & open exterior glass-door thresholds) and immediately clamps/projects back to the nearest valid interior point if any edge case pushes outside.
  - Exiting the map across open exterior doors, rotunda seams, L-store corners, or corridor intersections is **mathematically impossible**!
- **Flexible Procedural Mall Layouts (`MallLayoutType` / `getMallDimensions().layoutType`), Circular Rotundas & Branching Mall Bathrooms:**
  1. **`LONG_SPINE` (`LongSpine` — Asymmetric Main Strip):** **1 loooong mega-promenade corridor** + **3 shorter corridors**, accented with **large circular rotunda hubs** at intersections/branch ends plus **branching dead-end alcoves** off the long spine for **Mall Bathrooms (Restrooms)** and service/vending nooks.
  2. **`H_MALL` (`HMall` — H-Shape Mall):** **Two long parallel North–South concourses** (West wing & East wing) joined by the central **Grand Court** East–West crossbar bridge, placing **large circular rotunda rooms** at the parallel-wing junctions/branch hubs and all **4 full-width `34u` daytime exterior doors** at the 4 outer ends of the H-legs + branching restroom/vending dead-ends.
  3. **`ASYM_CROSS` (`AsymCross` — Asymmetric 4-Wing Cross):** 4 concourse wings of visibly varied lengths with **large circular rotunda rooms** at corridor intersections/branch ends + branching **Mall Bathrooms** and vending alcoves off the corridors.
  - **Large Circular Rotunda Rooms (`CircularRotunda`, `RotundaType`):** Spacious circular plazas (radius **`~24–26u`**, approximated cleanly with 12–16 faceted curved perimeter wall segments + circular recessed glossy floor inlay ring + overhead circular skylight/cove ring) placed procedurally at corridor intersections and/or corridor branch ends (**NEVER replacing any of the 4 required full-width `34u` daytime exterior doors!**). Every mall guarantees **at least 2 circular rotundas** (at least 1 of each flavor) across ALL 3 layouts, seamlessly wired into `MallNavGrid`, walkable zones, store cutaway, and circular minimap hubs:
    1. **`SHOP_ROTUNDA` (`ShopRotunda`):** Ringed around its curved perimeter by 3–4 radial/curved specialty storefronts (with store cutaway & themed props) and a central decorative kiosk/bench island.
    2. **`FOOD_COURT_ROTUNDA` (`FoodCourtRotunda`):** A grand circular Food Court hub ringed by 3–5 kitchen-counter fast-food vendor stalls (with enterable behind-the-counter employee kitchens, strictly 0 chests / 0 shrines, and finite healing food neatly on service counters), opening onto the chaotic physics tables/chairs/garbage-can dining plaza in the center!
  - **Branching Dead-End Mall Bathrooms (Restrooms) & Service/Vending Nooks:** Branch off the corridors as compact architectural alcoves featuring tiled floors, privacy stalls, sink counter + mirror, a **`"RESTROOMS"`** sign, and an occasional cheeky chest/pickup (plus adjacent service/vending nooks).
  - **Invariants Across ALL 3 Shapes:** Every layout ALWAYS preserves **100% airtight walkable-interior map containment**, **pitch-black `#000000` outside void**, **4 full-width (`34u`) light-tight daytime one-way exterior glass doors**, **`>= 2` large circular rotundas** (`SHOP_ROTUNDA` + `FOOD_COURT_ROTUNDA`), the **Grand Court** + hoppable `0.85u` fountain + **physically attached Control Room**, **2F wrap-around Grand Court balconies + `~5.2u` 2F corridor & rotunda perimeter walkways (`Floor2Y = 14.5`) + 4 atrium escalators & 2–4 secondary outer-edge escalators**, **2 side-branched SEARS-style Anchor Dept Stores** (with crimson Risk Shrines), **NO-LOOT kitchen-counter Food Courts** (0 chests / 0 shrines), gated shuttered stores (`360 HP`), Segways, and clean `MallNavGrid` + minimap coverage.
- **Floor 1 (`Y = 0`):**
  - **Grand Court Atrium, Center Fountain & Physically Attached Control Room:** Massive `50 × 50` skylight hub anchored by 4 two-story support columns, a centerpiece **Grand Court Center Fountain** (hoppable stone border rim **`0.85u`**, shimmering translucent blue water basin, and center jet pillar), and the **physically attached Security/Control Room** tucked off the Grand Court perimeter behind its heavy reinforced **`PATROL` Security Door**. The fountain rim blocks normal walking — players can **mild-hop straight over it** with `Space` to buy breathing room, while regular zombies clumsily **hobble and stumble over the rim** at reduced speed rather than getting cheesed!
  - **Randomized Concourse Wings (`34u` wide):** Sweeping *Willamette Parkview* hallways (shaped by the active `LONG_SPINE`, `H_MALL`, or `ASYM_CROSS` archetype) lined with **low decorative concourse planters/benches (`0.78u`)**, **large circular rotunda hubs**, branching **Mall Bathrooms & vending alcoves**, and personality-rich **enterable inline stores** (`~9.8u` tall ceilings), with all 4 outer wing/leg dead-ends capped by full-width `34u` exterior glass door banks opening onto light-tight sunlit daytime parking-lot vestibules.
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
- **Floor 2 (`Y = 14.5`) — Grand Court Mezzanine + 2F Perimeter Balcony Walkways:**
  - **Wrap-Around Grand Court Mezzanine (`wellHalf = 25.0` → `mezOuter = 41.0`):** Wide `16u` upper balconies overlook the Grand Court and house **2F North & South Overlook Kiosk** chests plus the 2F Food Court terrace.
  - **2nd-Floor Perimeter Balcony Walkways (Hugging Corridors & Circular Rotundas):**
    - **Corridor-Perimeter 2F Walkways:** Elevated **`~5.2u`** wide balcony catwalks hugging **BOTH outer perimeter edges** of the long corridors — leaving the wide central corridor well open above Floor 1 so the concourse stays soaring & sunlit — with occasional 2F corridor chests/kiosks.
    - **Circular Rotunda 2F Ring Walkways:** Curved upper-level perimeter ring balconies hugging the outer walls of every large circular rotunda room (overlooking the central shop plaza or chaotic physics food court below!), smoothly bridged into corridor 2F walkways and the central Grand Court 2F mezzanine.
    - **Hoppable Glass Railings (`0.92u` `WallBox.IsRailing` / `w.isRailing`) & `RailingDiver` Splats:** Inner open-well edges of ALL 2F balconies (Grand Court mezzanine, corridor walkways, AND circular rotunda ring walkways) are lined with hoppable `0.92u` glass railings (with clean gaps at escalator landings) so players cannot accidentally walk off Floor 2 — bailing down to Floor 1 from ANY corridor or rotunda balcony requires a deliberate `Space` hop (fair capped `~30 HP` fall damage), while `~34%` `RailingDiver` Romero zombies dumbly tumble over and **SPLAT** onto Floor 1 below!
  - **Zero-Occlusion Escalators (`0 → 14.5`) & 2F Navigation:** **4 outer-edge criss-cross sloped escalators** around the Grand Court (`wellHalf = 25.0`) plus **2–4 secondary outer-edge escalators/stairs** placed at rotunda/corridor hubs so players and zombies can reach 2F perimeter walkways from multiple points in the mall. All 2F corridor/rotunda walkways are wired into `MallNavGrid` Floor 2. Players can slide down escalators for safe, massive speed boosts or hop over upper railings to break pursuit.
  - **Zero-Occlusion Rule (Escalators, 2F Perimeter Walkways & Store Obstruction Cutaway):**
    1. On Floor 1, the rock-steady camera tracks cleanly **below `Floor2Y = 14.5`** (`camY ≈ 11.2u`), keeping 2nd-floor decks comfortably overhead everywhere without any height-pumping.
    2. **Escalator & 2F Sightline Culling (`UpperFloorOccluders`):** All Grand Court 2F decks, corridor-perimeter 2F walkway decks, circular rotunda 2F ring balconies, fascia, cove lights, glass railings, and primary/secondary escalators are registered into `UpperFloorOccluders` / 2F sightline culling — any piece intersecting the camera→player segment (or overhanging between camera and player on Floor 1) is dynamically hidden/faded/culled so Floor 1 sightlines remain 100% unobstructed.
    3. **Store Obstruction Cutaway (`StoreOccluders` / `checkStoreOcclusion` / `UpdateSightlineOcclusion`):** Every store's structural walls, front mullions, awnings, and overhead marquee/signs (including curved storefronts inside `SHOP_ROTUNDA`) are tagged with its `storeId` + AABB bounds and checked every frame against the camera→player sightline (plus whether the player is inside or directly behind a smaller store). Occluding store walls & signs dynamically hide/cut away with **`~0.12s` anti-flicker hysteresis** while keeping **floors, shelves, checkout counters, cash registers, chests, pickups, and zombies 100% visible**!
- **Mall Radar (Compact Minimap):** Scaled cleanly to **`HalfExtent = 250`** across all 3 procedural archetypes (`LONG_SPINE`, `H_MALL`, `ASYM_CROSS`) inside a compact chunky `4px` ink frame (no header bar); renders **circular rotunda hubs** cleanly alongside corridors, inline Store Chests (cyan), intact Gated Store security shutters (amber bars blocking 3× cyan chest jackpots), Anchor Risk Shrines (crimson), all 4 Full-Width `34u` Exterior Glass Doors (translucent sky-blue/white when closed, pulsing crimson when breached), dedicated Food Court zones with bright green finite food markers (vanishing permanently once eaten), parked Segways, and the locked West-wing Backrooms door (yellow).

---

## 3. Rock-Steady Aim-Pointing Below-2F Camera, Control Styles (`AUTO AIM` & `MANUAL TWIN-STICK`), Gamepad, No-Ammo Rule & Grounded Hop Movement
- **Rock-Steady Aim-Pointing Below-2F Camera (`CAMERA_CONFIG` in WebGL2 / `CameraConfig` in Unity — `HANDOFFS/020`):**
  - Because `Floor2Y = 14.5`, the camera no longer needs to duck, bob, or pump height between open spaces and under-balcony corridors:
    - **Single Rock-Steady Floor 1 Height Everywhere:** Tracks at a single comfortable angled height (**`camY ≈ 11.2`** [`11.0–11.6`] above the current floor, **`pitch ≈ 36°`**, **`dist ≈ 18.5`** [`18.0–19.0`]) that fits cleanly underneath `Floor2Y = 14.5` **EVERYWHERE on Floor 1** (Grand Court, wings, rotundas, under 2F balconies, AND inside `~9.8u` stores) with **ZERO vertical height-pumping**!
    - **Points Where the Player Is Pointing (Aim Look-Ahead, Zero Dizzy Yaw-Spin):** Keeps **`cameraFollowFacing = false`** by default (rock-steady yaw; manual `Q`/`E`, Right-Mouse Drag, or gamepad `LB`/`RB` only — zero dizzy automatic yaw spinning on WASD) and smoothly pans the camera's look target **toward where the player is pointing/aiming** (**`aimLookAheadMax = 3.8u`**, smoothly damped **`aimLookDamp = 4.5`**) so you always see further down the corridor in your exact aiming direction!
    - **Floor 2 (`playerY >= Floor2Y - 1.5`):** Smoothly rises by `Floor2Y` ONLY when riding an escalator up to Floor 2 (`camY ≈ Floor2Y + 11.0–11.2`), staying cleanly underneath the `28.0u` 2F roof/skylight.
    - **Comfort Feel:** Calm critically damped tracking, capped screen-shake (`<= 0.55` normal combat, `<= 1.1` 4-door banner), gentle **Segway speed zoom-out** (`+2.0–3.0u` dist), `farClipPlane = 620f`, store cutaway + 2F sightline culling, and wall/pillar collision pullback.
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
  - **Menus & HUD Feedback:** Selectable in the **Control Room** and **Pause Menu** (`Controls: AUTO AIM / MANUAL TWIN-STICK [Auto-Fire ON/OFF]`, alongside the compact 2-line controls cheat-sheet moved off the gameplay HUD). Toggling live flashes a brief top-center toast (`~1.5–1.8s`) instead of keeping a permanent control-mode badge on screen.
  - **Persistence:** `aimMode` (`AUTO` | `MANUAL`) and `manualAutoFire` (`bool`) persist across runs via `localStorage` key **`lte_controls_v1`** in `WebPrototype/index.html` and **`PlayerPrefs`** in Unity 6.
  - **Segway & World Parity:** Both control styles work identically while riding a **Mall Cop Segway** (hop & slide remain disabled while mounted) and keep escalators, Food Courts, shutters, airtight interior containment, and fall damage unchanged.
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
  | **Interact (Control Room / PATROL Door / Stage Exit Door / Glass Door / Segway)** | **`F`** *(or clickable Web HUD prompt)* | **`X`** *(button 2)* |
  | **Rotate Camera Yaw** | **`Q` / `E`** / **Right-Mouse Drag** | **`LB` / `RB`** *(buttons 4 / 5)* |
  | **Pause** | **`Esc` / `P`** | **`Start / Menu`** *(button 9)* |
- **Data-Driven Control Tunables & Debug Helpers:**
  - Tunables (in config/data, never hard-coded): `autoConeHalfAngleDeg = 90`, `autoTargetRange = weapon.range`, `autoSpreadTargets = true`, `triggerThreshold = 0.3`, `aimDeadzone = 0.25`, `showAutoCone = true`, default `aimMode = AUTO`, `manualAutoFire = false`; plus `CAMERA_CONFIG` / `CameraConfig` (`camY ≈ 11.2`, `pitch = 36°`, `dist = 18.5`, `cameraFollowFacing = false`, `aimLookAheadMax = 3.8`, `aimLookDamp = 4.5`), `MallScaleConfig` (`HalfExtent = 250`, `Floor2Y = 14.5`, `wingHalfW = 17`, `exteriorDoorSpan = 34`, `wellHalf = 25`, `mezOuter = 41`), `StageBiomeConfig`, `PACING_CONFIG` / `PacingConfig`, and `ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`.
  - Debug helpers: WebGL2 `window.__LTE_DEBUG__` exposes `getLobbyState()` (`{inLobby, mallBucks, storefrontLevels, codexHackJobs, usingCC0Models, portraitCount}`), `grantMallBucks(amount)`, `buyStorefrontUpgrade(id)`, `enterLobby()`, `startRunFromLobby()`, `getStageState()` (`{stageIndex, biomeName, shutterHp, exitDoorState, stageBossAlive, foodMealsRemaining, shiftTier}`), `triggerStageExitBoss()`, `advanceToStage(n)`, `setAimMode('AUTO'|'MANUAL')`, `setManualAutoFire(bool)`, `getControls()` (`{aimMode, manualAutoFire, facing, aim, firing, autoTargetIds}`), optional `setFakeGamepad(state)`, `getMallDimensions()` (`halfExtent: 250`, `floor2Y: 14.5`, `wingHalfW: 17`, `exteriorDoorSpan: 34`, `layoutType` [`'LONG_SPINE' | 'H_MALL' | 'ASYM_CROSS'`], `storeShapeCounts`, `bathroomCount`, `exteriorDoorCount: 4`, `rotundaCount`, `rotundas` [`{type, x, z, radius}`], `physicsPropCount`, `floor2WalkwayCount`), `isInsidePlayableMall(x, z)`, `rerollMallWithLayout(layoutType)`, `getExteriorDoors()`, `getPhysicsProps()` (`{id, kind, x, y, z, vx, vy, vz, flipped}`), `blastPhysicsProps(x, z, radius, force)`, `getXpCoins()` (with `getXpGems` alias), `getBloodDecals()` (`{count, persistent: true, maxRadius, spreadingCount, footprintCount}`), `getPacingState()` (`{elapsedSec, overtime, xpDropChance, speedMult, hpMult, mastermindCount, buffedZombieCount}`), `setElapsedTime(sec)`, `spawnMastermind()`, `getCameraState()` (`camYaw`, `facingYaw`, `followingFacing`, `occludedStores`), and `getZombieSpeeds()`; Unity 6 exposes matching `Debug*` methods (`DebugGetLobbyState`, `DebugGrantMallBucks(int)`, `DebugBuyStorefrontUpgrade(string)`, `DebugEnterLobby`, `DebugStartRunFromLobby`, `DebugGetStageState`, `DebugTriggerStageExitBoss`, `DebugAdvanceToStage(int)`, `DebugGetMallDimensions`, `DebugIsInsidePlayableMall(x, z)`, `DebugRerollMallWithLayout(MallLayoutType)`, `DebugGetExteriorDoors`, `DebugGetPhysicsProps`, `DebugBlastPhysicsProps(x, z, radius, force)`, `DebugGetXpCoins`, `DebugGetBloodDecals`, `DebugGetPacingState`, `DebugSetElapsedTime(float)`, `DebugSpawnMastermind`, `DebugGetCameraState`, `DebugGetZombieSpeeds`, etc.) on `GameManager`.
- **Grounded Hop & Escalator Slide:**
  - **`Space` / `A` — Mild Grounded Hop:** Single low, crisp hop (~`1.38` units apex; `vy = 8.8`, gravity `28`, `0` extra jumps by default on all 4 survivors) engineered to vault low mall obstacles cleanly — the **Grand Court Fountain / Stage 2 Christmas Tree base rim (`0.85u`)**, **concourse planters/benches (`0.78u`)**, and **2nd-floor balcony railings (`0.92u`)** — rather than floaty multi-jump moon physics.
  - **`Shift` / `Ctrl` / `B`** — Slope-boosted Escalator Slide (safe high-speed 2F → 1F descent).
  - **`F` / `X`** *(or clickable HUD prompt in WebPrototype)* — Interact with Control Room stations / open the **`PATROL` Security Door**, pull the **Stage Exit Door** lever (or advance stages once the Stage Boss is down), breach nearby closed **Double Glass Mall Door** to unleash the banging exterior horde and trigger escalating Breach Spawner rewards, or mount/dismount a nearby **Mall Cop Segway** (hop & slide disabled while mounted).
- **2nd-Floor Fall Damage (`drop >= 3.2u`, Fairly Capped for `Floor2Y = 14.5`):**
  - Hopping over a 2F balcony railing down to 1F (`drop >= 3.2u`, drop from `Floor2Y = 14.5`) deals tactical **Fall Damage** fairly capped at **`~30` HP** before `FallDamageResist` cushioning (**never instant-kill**), paired with a heavy landing thud SFX, camera shake, and red **`-XX FALL!`** warning.
  - **High-Stakes Trade-Off:** Because health does **not** regenerate passively (with the sole deliberate user-approved exception of the slow-ticking **`HUNKY SUIT`** HackJob item) and Food Court healing (`9 + pharmacyBonus` finite meals that **do NOT respawn across stages**) is strictly scarce across the entire 4-stage run, jumping a 2F railing is a genuine emergency cost compared to sliding safely down an escalator!
  - **Zero Damage on Ground Hops:** Normal flat-ground hops and hopping over the Grand Court Fountain / Stage 2 Christmas Tree base rim (`0.85u`) or concourse planters (`0.78u`) take **zero** fall damage.
- **Grounded Mobility & Cushioning:**
  - **`Nitro Cart Wheels`** — `+35%` Airborne Damage, `+20%` Slide Boost, and **`-30%` Fall Damage** (cushioned landing).
  - **`Sneaker Lace`** *(slot-free chest pickup)* — small unlimited-stacking Move Speed% bonus from Store Chests.

---

## 4. Playable Survivors (KayKit CC0 3D Models + Cartoon Portraits)
| Survivor | Role | Starting Weapon | KayKit CC0 3D Model | Cartoon Portrait | Unique Passive |
|---|---|---|---|---|---|
| **Chef Buck** | The Line Cook | **Shotgun** | `Barbarian.fbx` *(+ `barbarian_texture.png`)* | `Portraits/chef_buck.jpg` | *Order Up!* — +2.5% Attack Speed & +2% Knockback per level |
| **Sgt. Slaw** | Mall Cop Deluxe | **AR** | `Knight.fbx` *(+ `knight_texture.png`)* | `Portraits/sgt_slaw.jpg` | *Mall Security* — +2.5% Armor & +4 Thorns/lv; taking a hit triggers a riot knockback blast |
| **Vex 'Sixer'** | Arcade Rat | **Pistol** | `Rogue.fbx` *(+ `rogue_texture.png`)* | `Portraits/vex_sixer.jpg` | *Crit Happens* — +2.5% Crit Chance & +4% Crit Damage per level |
| **Skater Tina** | Food Court Roller | **Brass Knuckles** | `RogueHooded.fbx` *(+ `rogue_texture.png`)* | `Portraits/skater_tina.jpg` | *Meals on Wheels* — Builds momentum speed while moving/sliding; converts speed into bonus Damage |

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

### Cheeky 5-Tier Rarity System & Tightened Luck-Scaled Odds (`HANDOFFS/021`)
Used for **all** weapon/item upgrades and rarity-scaled Small Stackable Pickups — tuned so average 10-minute stages stay tense (**earned power**), while **crafty/lucky players** stacking **Luck** (Pawn Shop rental, Lucky Penny stacks, breached exterior doors) and chasing **HackJob evolutions** can still assemble crazy OP builds:

| Tier | Color | Exact Label | Stat Multiplier | Baseline Roll Odds *(scales w/ Luck)* |
|---|---|---|---|---|
| 1 | White (`#f1f5f9`) | **`Common`** | `1.0x` | **`68%`** |
| 2 | Green (`#4ade80`) | **`Decent`** | `1.35x` | **`22%`** |
| 3 | Blue (`#38bdf8`) | **`Good`** | `1.75x` | **`7%`** |
| 4 | Purple (`#c084fc`) | **`Nice`** | `2.25x` | **`2.5%`** |
| 5 | Orange (`#fb923c`) | **`Oh wow.`** *(exact string with period!)* | `3.0x` | **`0.5%`** |

### 9 Base Weapons (`Lv. 1+` — Authoritative Roster; NO New Base Guns Yet!)
> **Strict Rule (`HANDOFFS/021`):** Do **NOT** add new base weapons beyond these authoritative **9 base weapons** and **9 HackJobs** until every existing weapon is fully polished (cartoon 3D models, visual/audio effects, crisp chunky thumbnail icons, and tightened `+12–15%` dmg/level upgrade curves).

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

### Dual-Wielding Mini Cartoonish 3D Weapons, `Guns Trikimbo`, `Guns Goro`, Combat VFX, Dynamic Organic Blood & Spinning Gold XP Coins
- **Dual-Wielding Mini Cartoonish 3D Hand Weapons:** Weapon Slot 1 (`weapons[0]`) is visibly held in the survivor's **Right Hand** and Weapon Slot 2 (`weapons[1]`) in the **Left Hand** — even absurd pairings like a **Shotgun** in one hand and a **Sniper** or **Flame Thrower** in the other! All **9 base weapons + 5 weapon HackJobs** feature chunky, exaggerated, instantly readable arcade 3D silhouettes (fat double-wide shotgun barrel & pump, stubby thick pistol with oversized slide, gleaming chunky gold brass knuckles, oversized scope sniper / twin-barrel Barrette, chunky tactical AR, stubby drum SMG, fat rotary grenade launcher / China Lake with star decals, bright red cartoon flamethrower canister + nozzle, chunky padlocked Chastity Belt ring, glowing Dragon's Breath & Horde Hoover vacuum-nozzle) and fire projectiles and muzzle flashes strictly from each hand's **own 3D barrel position**.
- **Bullet & Explosion VFX:**
  - Bright comic **muzzle flash starburst** at the barrel tip on every shot + tiny **ejecting brass shell casings** (for ballistic guns).
  - Stretched glowing **bullet tracer streaks** color-coded by weapon/HackJob (gold ballistic, hot orange Dragon's Breath / Pistol +PP, cyan-white sniper rail streak, spinning silver stars for Metal of Honor).
  - Layered **cartoon explosions** (Grenade Launcher, Pistol +PP, Metal of Honor): bright core flash sphere + expanding shockwave ring + chunky rising white/orange comic smoke puffs + micro screen-shake.
- **Dynamic Organic Blood (`HordeManager.cs` & WebGL2 `bloodDecals` — `HANDOFFS/020`):**
  - **Directional Velocity Impact Splatter:** When a bullet, pellet, melee strike, or explosion hits or kills a zombie, directional crimson **blood droplets & elongated streaks** launch along the **impact velocity vector**, splattering onto the white ceramic tiles behind the zombie.
  - **Multi-Lobe Oozing Spread (`~1.0–1.5s` / `~1.2s`):** Newly spawned floor blood pools start small and **dynamically ooze and spread outward** with smooth ease-out expansion in **irregular multi-lobe organic shapes** (main glossy wet dark-crimson pool + 2–4 offset satellite splatter droplets so no two puddles look like identical circles!).
  - **Persistent & Merging (`MaxBloodDecals = 500`):** Blood puddles **never auto-fade during a run** (only cleared on restart / mall reroll); hits/kills within `~2.2u` of an existing puddle **merge into and grow it** up to `~3.2u+` radius in a GPU-instanced pool.
  - **Bloody Footprints (`bloodySteps = 4–6`):** When the player or a Romero zombie walks through a wet blood puddle, they pick up `4–6` bloody steps and leave faint, fading **crimson footprints** across the extruded white ceramic tiles! Inspectable via `getBloodDecals()` / `DebugGetBloodDecals` (`{count, persistent: true, maxRadius, spreadingCount, footprintCount}`).
- **Spinning Gold XP Coins (Non-Linear Tapered Drops):**
  - Zombies drop chunky **spinning gold XP coins** (round flat disc with metallic gold rim + bright highlight glint; drop chance tapers smoothly from **`~85%`** at `0:00` → **`~48%`** at `5:00` → **`~22%`** at `10:00`, always **`100%`** on Minibosses & Masterminds) that pop upward in a short cartoon arc on spawn, spin on the glossy floor, and magnet-zip into the player with a crisp **`AudioSynth.PlayCoinClink()`** / coin-clink synth SFX (`getXpCoins()` / `DebugGetXpCoins`, preserving `getXpGems` alias for backward compatibility).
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

## 4 Always-Present Full-Width `34u` Exterior Glass Doors, Light-Tight Daytime Vestibules, Pitch-Black Void & 100% Airtight Containment
Across **ALL 3 procedural mall layouts** (`LONG_SPINE`, `H_MALL`, and `ASYM_CROSS`), at all **4 outer corridor dead-ends / H-leg outer ends** (**always 4 full-width exterior doors total**, never replaced by Anchor stores or Circular Rotundas), massive *Dead Rising* Entrance Plaza commercial glass banks hold back an impatient exterior horde:
- **Full Corridor-Width Commercial Glass Entrance Banks (`exteriorDoorSpan = 34.0u = wingHalfW * 2`):** Each entrance spans the **entire `34u` width of the corridor**, built from tall aluminum-framed commercial double-glass panels, brushed steel mullions, push-bars, and an exterior vestibule canopy.
- **Light-Tight Sunlit Daytime Vestibules & Pitch-Black `#000000` Outside Void:** Outside every one of the 4 full-width exterior glass doors stretches a bright sunlit **daytime exterior parking lot** — pale sunlit asphalt, yellow/white painted parking stall lines, concrete curb/sidewalk, colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, and bright sunny daytime sky — **strictly boxed inside enclosed light-tight daytime vestibule backdrops** so outside-map areas remain pure **pitch black `#000000`** (`gl.clearColor(0,0,0,1)`, `Camera.backgroundColor = Color.black`, `#000000` fog + opaque black exterior void skirts/back-caps) with zero bright sky leak or visible wall backsides!
- **100% Airtight Walkable-Interior Map Containment (Core Invariant):**
  - **Zombies** spawn out in the daytime parking lot, press & bang across the entire `34u`-wide glass before breach, and shamble **into** the mall freely once the doors are opened.
  - **The Player (and Mall Cop Segways) can NEVER exit the mall**, even when exterior glass doors are wide open! Enforced by authoritative walkable-interior clamping (`clampInsideMallInterior` / `ClampPlayerToWalkableInterior`, verified via `isInsidePlayableMall` / `IsInsidePlayableMall`) after every move/slide/hop/knockback/dismount across all 4 open exterior doors, rotunda seams, L-store corners, and corridor intersections.
- **Breach Interaction (`[F]` Key / Clickable WebPrototype Prompt):** Approaching a closed exterior glass bank and pressing **`[F]`** (or clicking the breach prompt in `WebPrototype/index.html`) swings/bursts the full `34u` bank open with a loud shatter/alarm cue, unleashes a *Dead Rising* Entrance Plaza flood down the long corridor, and permanently converts that entrance into an **Active Breach Spawner**.
- **Escalating Risk/Reward Scaling (`doorsBreached`: `0/4` → `1/4` → `2/4` → `3/4` → `4/4`):**
  - **Escalating Challenge (per breached door):** `+45%` spawn rate, `+95` max active zombie cap, higher Lurcher/Mall Cop ratio, and periodic breach surges pouring inward from the daytime parking lot through every open door.
  - **Escalating Reward (per breached door):** `+25%` XP Gain, `+15%` Luck, and an immediate bonus **Breach Supply Crate** dropped right inside the entrance.
  - **All 4 Doors Breached (`4/4` Max-Difficulty Moment):** Unleashes the dramatic full-screen thick-ink comic impact banner **`LET. THEM. EAT. LEEEEEADDDDD`** (`~3.5s` + screen shake + audio stinger) — the sole place the catchphrase fires in the UI!
- **Mall Radar:** Marks closed Full-Width Exterior Glass Doors in **translucent sky-blue/white** and breached doors in **pulsing crimson**.

---

## 4 Mall Biomes / Stages, On-Demand Stage Exit Door & 4 Stage Bosses (`HANDOFFS/021`)
Every multi-stage run spans **4 distinct procedural Mall Biomes / Stages** (`MallBiomeType` + `StageBiomeConfig` in Unity; matching biome configs in WebGL2). Each stage rolls a fresh procedural mall (`LONG_SPINE` / `H_MALL` / `ASYM_CROSS`) with its own **visual identity, lighting, decor, scaling security shutters, enemy scaling, and Stage Boss**:

| Stage | Biome (`MallBiomeType`) | Visual Identity & Special Decor | Shutter HP | Stage Enemy Multipliers (HP / Dmg / Speed) | Stage Boss & Signature Attack |
|---|---|---|---|---|---|
| **1** | **Classic 90s Mall** (`ClassicMall`, *Willamette Plaza*) | Extruded pillowed medium-gloss white ceramic tiles, bright 6000K concourses, warm boutiques, daytime parking lots behind the 4 exterior doors | **`360 HP`** | `1.0×` / `1.0×` / `1.0×` | **`The Mall Manager`** — massive suit-and-tie juggernaut with megaphone shockwave roar |
| **2** | **Black Friday Night Mall** (`BlackFriday`) | Crimson & gold festive banners, **giant lit Christmas tree** in the Grand Court center (hoppable `0.85u` base rim replacing the fountain centerpiece), twinkling string lights, flash-sale signs, cool evening-blue skylight glow | **`560 HP`** *(~1.55×)* | `1.55×` / `1.25×` / `1.12×` | **`Black Friday Mega-Santa`** — towering red-suited brute chucking explosive gift-box blasts |
| **3** | **Abandoned/Flooded Dead Mall** (`FloodedMall`) | Dim flickering cool-teal fluorescent bays, shallow reflective water puddles across concourses, mossy overgrown planters, slightly weathered pillowed white tiles | **`820 HP`** *(~2.3×)* | `2.35×` / `1.55×` / `1.24×` | **`Maintenance Colossus`** — heavy hazmat-boiler giant with slam shockwaves |
| **4** | **Employees-Only Backrooms Wing** (`BackroomsWing`) | Warm buzzing sodium-yellow liminal walls & industrial fluorescent grid, humming overhead ducts, reinforced vault-steel gated shutters | **`1,150 HP`** *(~3.2×)* | `3.4×` / `1.95×` / `1.36×` | **`The Shift Warden`** — final armored security overlord; defeating triggers **Victory / Shift Complete**, unlocks next **`ShiftTier`** in `MetaProgression`, & awards big **Mall Bucks (`💵`)** payout! |

- **On-Demand Stage Exit Door (`StageExitDoorPos`, `StageExitState`):**
  - Every stage spawns a distinct heavy steel **Stage Exit Door** with a pulsing green/gold `STAGE EXIT` beacon and clear Mall Radar icon (completely separate from the 4 full-width `34u` exterior zombie-flood glass doors!).
  - **Open at ANY Time (`[F]` / `X`), Best Served Near `10:00`:** Pulling the exit lever at **any time** advances `StageExitState` (`Ready → BossActive → Unlocked`) and **immediately summons that stage's Stage Boss** nearby with a dramatic comic boss bar & horn! Leaving early is risky (you enter the next biome under-leveled), while staying close to **`10:00`** maximizes upgrades & HackJobs before **10:00 Overtime Masterminds** start piling on!
  - Once the Stage Boss is defeated on Stages 1–3, the Stage Exit Door unlocks (`[F] ENTER STAGE N+1`), advancing to the next biome while **carrying over your full loadout, level, HP, and remaining `FoodMealsRemaining`** (eaten Food Court meals NEVER respawn!).
  - Defeating Stage 4's **The Shift Warden** triggers **Victory / Shift Complete**, unlocks the next **`ShiftTier`** in `MetaProgression`, and awards a big **Mall Bucks (`💵`)** payout!

---

## Gated / Shuttered High-Value Stores (Scaling Destructible Security Shutters & 3× Chest Jackpots — NOT Charge Shrines)
To create tense mid-run twin-stick decision-making inside the concourses, **2–3 inline stores per procedural mall** (minimum 2 guaranteed) spawn as high-value **Gated Stores** sealed behind heavy steel security shutters:
- **Gated Store Roster & Scaling Shutter HP (`HANDOFFS/021`):** Special inline shops — **`GUNS & AMMO`** *(decorative store sign only — zero ammo mechanics or ammo loot)*, **`PAWN & FIREARMS`**, and **`SURPLUS ARMORY`** — stand out with crisp `StoreLightStyle.BrightWhite` tactical interior lighting, bold amber/black hazard-stripe marquee accents, and a heavy corrugated/vault-steel **Security Shutter** whose durability scales up every stage: **`360 HP` (Stage 1) → `560 HP` (Stage 2) → `820 HP` (Stage 3) → `1,150 HP` (Stage 4)**!
- **NOT Charge Shrines (Clarification):** Shuttered stores are **destructible barriers guarding extra chests/crates** — they are **NOT** stand-in-circle charge shrines (*Megabonk* is stylistic inspiration only). Keep them as shootable steel gates holding **3× Supply Chests**!
- **3× Supply Chest Jackpot:** Inside every gated store wait **3× Supply Chests** (triple normal inline store loot — rolling Small Stackable Pickups + rare weapon/item/upgrade chances) — immediately visible on the Mall Radar (an amber shutter bar guarding 3 cyan chest dots) and peeking behind the storefront slats.
- **Exposed-Back Twin-Stick Breaching:** Unlike Double Glass Mall Doors (`[F]` to breach), security shutters must be **shot or blasted out** using manual twin-stick gunfire, melee shockwaves, or explosives. Cracking a scaling `360–1,150 HP` steel gate forces players to aim into the storefront while exposing their back to the chasing mall horde — rewarded with sharp metallic clang audio, bright spark bursts, hit-flash / progressive shutter damage visuals, a live **Shutter HP Bar**, and a heavy metallic crash when the gate finally blows open.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `MallGenerator.Shutters`, `StoreShutterInfo`, `StoreRoomInfo.IsGatedStore` & `BonusChestPositions`, `MallGenerator.DamageShutterAt(...)`, and `AudioSynth.PlayClang()` / `AudioSynth.PlayShutterBreak()`.
  - **WebGL2 (`WebPrototype/index.html`):** `mall.shutters` and `SFX.clang()` / `SFX.shutterBreak()`.

---

## Health & Food Court Healing Rules (Zero Passive Regen — `HUNKY SUIT` Exception — Kitchen-Counter Food Courts, Chaotic Physics Dining Plazas & Non-Respawning Multi-Stage Scarcity)
To give every brawl, Anchor Risk Shrine ambush, breached glass entrance, Stage Boss fight, and shutter siege lasting spatial tension across all 4 stages, healing in *Let. Them. Eat.* is strictly tied to trekking back to the mall's dedicated **Food Courts**:
- **No Passive Health Regeneration & Strictly Food-Only Healing (With One Deliberate Exception):**
  - By default, survivors have **zero passive HP regeneration** over time, **zero lifesteal/kill-healing**, and **zero free instant heals** from items, pickups, or tomes.
  - **Deliberate User-Approved Exception — `HUNKY SUIT` (`SMG + Bong` → ITEM HackJob):** Forging **`HUNKY SUIT`** grants very slow passive HP regeneration (`≈0.5 HP/s` at Lv. 1, scaling with rarity) alongside decent armor (damage reduction). This is the **sole deliberate user-approved exception** to the zero-passive-regen rule — there is still **zero lifesteal**, and Food Courts remain the primary heal!
  - Legacy `VampireSmoothie` (*Berry Vampire Smoothie*) is re-themed to **`Berry Blast Smoothie`** (`+14% Attack Speed & +10% Move Speed` per level — no kill-healing).
  - Max HP upgrades (**Silver Spraypaint**, **Band-Aid Box** small chest pickup, **Buffet Plate Tome** / `ThiccTome`) raise your **Max HP ceiling** without granting instant free HP healing, making every Food Court meal even more impactful.
- **Kitchen-Counter Food Courts (`FOOD_COURT_ROTUNDA` & 2F Food Court Terrace) — Strictly NO LOOT:**
  - Every procedural mall generates dedicated **Food Court zones** — anchored by a grand circular **`FOOD_COURT_ROTUNDA`** on Floor 1 (plus the 2F mezzanine Food Court terrace) ringed by **3–5 themed fast-food vendor stalls** (`BURGER BLAST`, `SLICE KING`, `TACO FIESTA`, `WOK EXPRESS`, `PRETZEL HUT`):
    - **Front Service Counters:** Stocked with chunky **cash register(s)** (keypad, green LCD, drawer), tray stacks, sneeze-guard glass, and bright overhead menu boards.
    - **Enterable Behind-the-Counter Employee Kitchens:** Accessible through a side service gap and furnished with a **stainless-steel flat-top grill** (dark grill grate + subtle warm orange/amber glow & overhead exhaust hood), **tall silver commercial fridge/freezer** (chrome vertical handles), and **deep fryer / stainless prep counter** & stacked supply crates.
  - Strictly **ZERO Store Chests**, **ZERO Kiosks**, and **ZERO Anchor Risk Shrines** spawn inside any Food Court (and the old inline loot shop `FOOD COURT GRILL` is renamed to `COFFEE ROASTERS` so Food Court branding belongs exclusively to the no-loot healing zones).
  - **Anti-Camping Loop:** Because there is zero loot inside Food Courts, players never camp there — dive into wings and stores for gear, trek back to a Food Court when battered, eat, and move right back out!
- **Chaotic 3D Physics Tables, Chairs & Garbage Areas (`PhysicsProp`):**
  - The middle dining plaza of Food Courts is packed with **`~36–54` interactive 3D physics props** (pooled/GPU-instanced budget for locked 60 FPS) featuring full 3D linear velocity (`vx/vy/vz`) + angular tumble/flip (`rx/ry/rz`, `vrx/vry/vrz`), gravity, floor bounce, friction, and wall/prop collisions:
    - **Food Court Tables:** Round or square tabletop + central pedestal leg — heavier, sliding and tipping/flipping on hard impacts or explosions.
    - **Food Court Chairs:** Colorful plastic/metal dining chairs — light, scattering, spinning, and flipping wildly when bumped or blasted.
    - **Garbage Areas:** Clusters of chunky mall trash cans with swinging flap lids + tray-return tops — tipping over, rolling, and scattering trash puffs when hit.
  - **Chaos Triggers:**
    - **Player Movement / Slide / Segway Ramming:** Smoothly pushes chairs, tables, and garbage cans out of the way — Segways and Slides launch them flying and flipping across the white tiles!
    - **Weapons & Explosions:** Grenade Launcher, Pistol +PP, Metal of Honor, Shotgun, Chastity Belt, Brass Knuckles, and Horde Hoover apply strong radial/directional impulses + angular spin torque.
    - **Romero Zombies:** Shambling crowds gently bump and tip chairs/trash cans as they swarm through the dining plaza without ever getting permanently stuck.
  - **Audio:** Crisp synthesized clatter/bonk/plastic-tumble SFX (`SFX.propClatter` in WebGL2 / `AudioSynth.PlayPropClatter()` in Unity, throttled so big explosions sound juicy without clipping).
- **Non-Respawning Multi-Stage Food Pickups (`FoodMealsRemaining = 9 + pharmacyBonus` — `HANDOFFS/021`):**
  - Placed neatly **on top of the vendor service counters** so dining-center physics chaos never buries or deletes your heals:
    - **Mall Pretzel** *(Soft Pretzel)* — **`+25 HP`**
    - **Pizza Slice** — **`+35 HP`**
    - **Combo Tray** *(Mystery Combo Tray)* — **`+40 HP`**
    - **Food Court Burger** — **`+50 HP`**
  - **Never Wasted at Full Health:** Walking over a food item **only consumes it when `HP < MaxHP`** (at full health, it stays untouched so you never waste a heal while kiting through!).
  - **Non-Respawning Across Stages (Standing Scarcity Rule):** `FoodMealsRemaining` / `foodMealsRemaining` starts at **`9` base + Pharmacy Storefront Rental bonus (`+0..+2`)** and persists across the **entire 4-stage run**. Eating a meal decrements it permanently; when advancing from Stage 1 → Stage 2 → Stage 3 → Stage 4, **eaten meals NEVER respawn** — only your remaining un-eaten `FoodMealsRemaining` count spawns across the new stage's Food Courts (e.g., eat 4 of 9 meals in Stage 1 → Stage 2 only stocks 5 meals total across its Food Courts!).
- **Mall Radar Visibility:**
  - Food Court zones (including circular `FOOD_COURT_ROTUNDA` hubs) render softly tinted on the Mall Radar with **bright green food markers** for every uneaten pickup — each marker vanishes permanently as soon as that food is consumed.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `CircularRotunda` / `RotundaType` (`ShopRotunda`, `FoodCourtRotunda`), `MallGenerator.FoodCourts` (`List<FoodCourtZone>`), `FoodCourtZone`, `PhysicsProp` system (`DebugGetPhysicsProps`, `DebugBlastPhysicsProps`), `LootManager.FoodPickups` (`List<FoodPickup>`), `FoodPickup`, `FoodMealsRemaining`, `AudioSynth.PlayChomp()`, and `AudioSynth.PlayPropClatter()`.
  - **WebGL2 (`WebPrototype/index.html`):** `mall.rotundas`, `mall.foodCourts`, `mall.foodPickups`, `mall.physicsProps`, `foodMealsRemaining`, `SFX.chomp()`, and `SFX.propClatter()`.

---

## 10-Minute Stage Pacing Curve, Tightened Balance, Swarmy Flanking Romero Horde, 10:00 Overtime Masterminds, Low-Wall Stumble & 2F Railing Splat
The mall horde channels classic George A. Romero (*Dawn of the Dead*) — slow, relentless shambling crowds fanning out across `34u` concourses and rotundas rather than hyper-fast teleport sprinters — tuned to a white-knuckle **~10-minute stage arc** (`HANDOFFS/020` & `021`) where average runs feel genuinely earned while crafty/lucky builds can still break the game:
- **Tightened 10-Minute Stage Scaling (`PACING_CONFIG` / `PacingConfig` & `StageBiomeConfig`):**
  - **Modest Base Weapon Scaling & Luck-Driven Power Spikes:** Base weapon level-ups grant steady, modest gains (**`+12–15%`** dmg/level) and baseline rarity odds favor grounded rolls (**`68% Common / 22% Decent / 7% Good / 2.5% Nice / 0.5% Oh wow.`**), scaling meaningfully with **Luck** (Pawn Shop rental, Lucky Penny stacks, breached exterior doors). Casual runs stay genuinely tense without auto-trivializing stages, while smart/lucky builds stacking Luck, breaching doors, forging **HackJobs** (`Guns Goro`, `GOD'S GIFT` extra babies, `Double Barrel Barrette`, `Metal of Honor`), and hitting Orange (`"Oh wow."`) rolls can still snowball into crazy OP territory!
  - **Per-Stage Enemy Multipliers (Stage 1 → 4):** Zombie HP **`1.0× → 1.55× → 2.35× → 3.4×`**, Zombie Damage **`1.0× → 1.25× → 1.55× → 1.95×`**, Base Speed **`1.0× → 1.12× → 1.24× → 1.36×`**, and Security Shutter HP **`360 → 560 → 820 → 1,150 HP`**, stacked multiplicatively with the within-stage `0:00 → 10:00` timer curve.
  - **Within-Stage Quantity First + Moderate HP Ramp (`0:00 → 10:00`):** Spawn rate and active horde cap ramp steeply across the 10-minute stage while zombie HP scales moderately (**`1.0×`** at `0:00` → **`2.4×`** at `10:00` / `600s`), ensuring late-stage hordes feel both dense and meaty.
  - **Non-Linear XP Coin Drop Taper:** Not every zombie drops an XP coin — drop probability tapers smoothly as stage time / active horde rises (**`~85%`** at `0:00` → **`~48%`** at `5:00` → **`~22%`** at `10:00`; always **`100%`** on Minibosses, Stage Bosses & Masterminds) so massive late-stage swarms do not linearly over-level the player!
  - **Timer-Based Speed Ramp (`ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`):** Base Romero archetypes (**Shambler** `1.8–2.3 u/s`, **Lurcher** `2.5–3.1 u/s`, **Heavy/Brute** `1.4–1.8 u/s`, **Ankle-Biter** `2.2–2.7 u/s`, **Minibosses** `1.9–2.6 u/s`) start **extra slow at `0:00` (`0.80×` base, e.g. `1.4–2.4 u/s`)** and accelerate smoothly with the stage timer up to **`1.55×`** by `10:00` — relentless fast-shambling pressure by minutes 8–10, still never unfair teleport-sprinters!
  - **Shambling Gait Animation:** Heavy side-to-side sway, forward-reaching arms, and uneven foot-drag bob so zombies unmistakably *shamble* and lurch across the `500 × 500` mega-mall.
- **Swarmy Flanking & Boids Steering (Zero Single-File Conga Lines!):**
  - **Persistent Drifting Flanking Angle Bias:** Every zombie maintains an organic flanking offset (`flankAngle ∈ [-0.85, +0.85] rad` slowly drifting with a per-zombie phase) blended in whenever `distToPlayer > 4.5u`, so hordes fan out wide across `34u` corridors and rotundas to **encircle and surround** the player instead of marching single-file!
  - **Stronger Boids Separation & Weave:** Boosted zombie-to-zombie radial separation repulsion (within `~1.7u` neighbor distance) plus subtle weave noise keeps crowds wide, chaotic, and genuinely swarmy.
- **10:00 Overtime — MASTERMIND ZOMBIES (`IsMastermind`):**
  - At **`10:00` (`600s`)**, the stage enters Overtime and spawns the first **MASTERMIND ZOMBIE** — a towering crowned/brainy undead silhouette surrounded by a pulsing crimson-violet psychic floor aura ring, announced by a dramatic comic banner toast **`OVERTIME — MASTERMIND!`** + horn SFX.
  - **Mastermind Buff Aura (`radius = 18u`):** Every zombie within **`18u`** of any living Mastermind receives **`+45%` movement speed**, **`35%` damage reduction (armor)**, and a visible pulsing violet-crimson rim glow!
  - **Escalating Overtime Intervals:** After `10:00`, additional Masterminds keep spawning on an accelerating schedule (**`45s → 35s → 25s → 18s`**) until you defeat the Stage Boss & exit or get overrun!
- **Clumsy Low-Wall Hobble & Stumble (Floor 1):**
  - Regular (non-boss) zombies no longer get permanently cheesed behind low Floor 1 walls (**Grand Court Fountain / Stage 2 Christmas Tree base rim `0.85u`** and **concourse planters `0.78u`**). Floor 1 flow-field baking (`MallNavGrid` / `buildNavGrid`) skips low obstacles so zombies steer directly up to them.
  - On contact (when `StumbleCooldown <= 0`), regular zombies trigger a clumsy **hobble & stumble clamber** (`StumbleTimer = 0.52s`, `StumbleCooldown = 1.1s`, `VerticalVel = 5.4`, brief **`0.55x` horizontal slowdown**, exaggerated forward-pitch wobble animation) — so hopping low walls buys crisp breathing room rather than breaking zombie AI. Full-height store walls, outer mall walls, intact Exterior Glass Doors, and intact Security Shutters always block zombies cleanly.
- **2nd-Floor Balcony Railing Divers & Floor 1 SPLAT Deaths:**
  - Roughly **~1/3 (`34%`) of regular zombies** spawn flagged as **`RailingDiver`** (`railingDiver`).
  - When the player hops over ANY **2nd-floor balcony railing (`0.92u`)** — whether along the Grand Court mezzanine, a `~5.2u` corridor-perimeter 2F walkway, or a circular rotunda 2F ring balcony — down to Floor 1 (`y < 2.2`), `RailingDiver` zombies chasing on Floor 2 (`Floor2Y = 14.5`) dumbly **stumble straight over the railing** after you (`FallingFrom2F = true`, `StumbleTimer = 0.9s`, `VerticalVel = 3.2`, outward tumble impulse) and **spin head-over-heels in mid-air**.
  - On impact with Floor 1 (`floorY < 1.5`), tumbling zombies **SPLAT flat** — **instant death** that **counts as a kill and rolls a spinning gold XP coin drop**, fires a juicy cartoon pancake-splat crunch (`AudioSynth.PlayBigSplat()` / `SFX.bigSplat()`), and leaves a flat olive-green **cartoon splat decal** fading over ~7 seconds alongside the **dynamic organic crimson blood puddles & bloody footprints** left by combat hits & kills (plus splat particles & floating **`SPLAT!`** text in WebGL2).
  - The remaining **~2/3 of regular zombies** and **all Minibosses, Stage Bosses & Masterminds** stay blocked by 2F railings and route safely down the escalators to hunt you down.
- **Unity 6 & WebGL2 Implementation Symbols:**
  - **Unity 6:** `MallBiomeType`, `StageBiomeConfig`, `StageExitState`, `MallGenerator.StageExitDoorPos`, `PacingConfig`, `RomeroZombieConfig`, `WallBox.IsLowObstacle`, `WallBox.IsRailing`, `MallGenerator.ResolveWallsXZ(...)` overload (`ignoreLowObstacles`/`ignoreRailings`/`hitLowObstacle`/`hitRailing`), `ZombieUnit.IsMastermind` / `StumbleTimer` / `StumbleCooldown` / `VerticalVel` / `FallingFrom2F` / `RailingDiver` / `BloodySteps`, pooled GPU-instanced `SplatDecal` (`MaxSplats = 48`) & dynamic organic floor blood puddles (`MaxBloodDecals = 500`, `DebugGetBloodDecals`), `DebugGetStageState`, `DebugTriggerStageExitBoss`, `DebugAdvanceToStage(int)`, `DebugGetPacingState`, `DebugSetElapsedTime`, `DebugSpawnMastermind`, and `AudioSynth.PlayBigSplat()`.
  - **WebGL2 (`WebPrototype/index.html`):** `PACING_CONFIG`, `ROMERO_ZOMBIE_CONFIG`, `w.isLowObstacle`, `w.isRailing`, `railingDiver`, `fallingFrom2F`, `stumbleTimer`, `stumbleCooldown`, `bloodySteps`, `splatDecals`, dynamic organic `bloodDecals`, `getStageState()`, `triggerStageExitBoss()`, `advanceToStage(n)`, `getPacingState()`, `setElapsedTime()`, `spawnMastermind()`, and `SFX.bigSplat()`.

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

## Seamless Physically Attached 3D Mall Control Room & Meta-Progression V1 (`HANDOFFS/019`, `HANDOFFS/020`, & `META_PROGRESSION.md`)
Replaces the flat Title / Character-Select menu across both **Unity 6 (`SecurityRoomLobby.cs`, `MetaProgression.cs`, `GameHUD.cs`, `GameManager.cs`, `RunStats.cs`)** and **WebGL2 (`WebPrototype/index.html`)** with a **physically attached, walkable 3D Mall Security / Control Room** tucked cleanly off the Grand Court perimeter behind a heavy reinforced **`PATROL` Security Door** leading directly onto the Grand Court extruded white tiles:

- **Seamless Physically Attached Control Room (`SecurityRoomLobby.cs`, `MallGenerator.cs`, `GameManager.cs` & WebGL2):**
  - **Spawn Inside -> Open Door -> Run Starts Immediately (Zero Teleport!):** On boot and after a run, the player spawns **physically inside the Control Room** with `WASD` / Left Stick movement, the PATROL door closed, run timer paused (`00:00`), gameplay HUD hidden, and zombies already visibly roaming the live mall (shown on the wall of glowing CCTV monitors!).
  - **Character Lockers (`[F] LOCKERS`):** Opens the chunky Character Select overlay showcasing the **4 generated hand-inked cartoon portraits** (`Assets/Resources/Portraits/{chef_buck,sgt_slaw,vex_sixer,skater_tina}.jpg` + WebGL2 inline base64 JPEGs) inside `4px` `#14121d` ink-bordered cards, swapping the player's live 3D **KayKit CC0** character model (`Barbarian.fbx`, `Knight.fbx`, `Rogue.fbx`, `RogueHooded.fbx` / quantized WebGL2 CC0 mesh) right inside the room!
  - **Miniature Storefront Rentals Diorama Table (`[F] UPGRADES`):** Opens the Mall Bucks (`💵`) Storefront Rentals panel; the 6 miniature storefronts on the table visually light up and upgrade every level (`Lv. 0` boarded → `Lv. 1` cleaned → `Lv. 2` lit/painted → `Lv. 3` neon → `Lv. 4` deluxe → `Lv. 5` flagship) as you invest!
  - **Evidence Board & CRT Codex Terminal (`[F] CODEX`):** Corkboard pinned with evidence photos and red string, desk CRT Codex terminal, and **Shift Checklist** clipboard — opens the **HackJob Codex (`0/9`)** & **4 Shift Challenges** panel.
  - **Physical `PATROL` Security Door (`[F] START PATROL`):** Opening the heavy reinforced PATROL door **flings the physical door open straight into the live 3D mall and starts the run IMMEDIATELY** with zero loading screen or teleport jump — walk straight out through the doorway onto the Grand Court glossy white tiles, the gameplay HUD snaps in, the 10-minute timer starts, and once you step out past the threshold the heavy PATROL door **slams shut behind you** so you cannot camp inside the Control Room mid-run!
  - **Atmospheric Control Room Details:** Wall of glowing CCTV monitors displaying animated George A. Romero zombies roaming the live mall concourses, plus security desk with coffee mug and donut box.
- **Persistent Account Currency — Mall Bucks (`💵`) & Shift Tiers (`ShiftTier` — `HANDOFFS/021`):**
  - Earned during runs from **zombie kills, minibosses, Stage Bosses, and breached exterior doors**, **Shift Challenge** bonuses, plus a **big Mall Bucks Victory payout** upon defeating Stage 4 Boss (**The Shift Warden**) in the **Employees-Only Backrooms Wing** (which triggers **Victory / Shift Complete** and unlocks the next **`ShiftTier`** in `MetaProgression`!); persisted across runs (`localStorage` key **`lte_meta_v1`** in WebGL2; `PlayerPrefs` / JSON save in Unity `MetaProgression.cs`).
  - New accounts start with a **`💵 150`** welcome stash so players can immediately upgrade a storefront in the Control Room!
- **6 Permanent Storefront Rentals (`Lv. 0–5` — Applied Permanently to `RunStats` & Multi-Stage Food Court Meal Budgets):**
  | Storefront | Per-Level Bonus | Cap (`Lv. 5`) | Diorama Progression |
  |---|---|---|---|
  | **Shoe Shop** | `+2.5%` Move Speed | `+12.5%` | Boarded → Cleaned → Lit → Neon → Deluxe → Flagship |
  | **Vitamin Shop** | `+6` Max HP *(no free heal)* | `+30` Max HP | Boarded → Cleaned → Lit → Neon → Deluxe → Flagship |
  | **Mall Gym** | `+3%` Damage | `+15%` | Boarded → Cleaned → Lit → Neon → Deluxe → Flagship |
  | **Pharmacy** | `+1` meal to the **whole-run non-respawning `FoodMealsRemaining` budget** (`9 + pharmacyBonus`) at Lv. 2 & Lv. 4 | `+2` meals (`11` total across all 4 stages) | Boarded → Cleaned → Lit → Neon → Deluxe → Flagship |
  | **Arcade** | `+3%` XP Gain | `+15%` | Boarded → Cleaned → Lit → Neon → Deluxe → Flagship |
  | **Pawn Shop** | `+3%` Luck *(pushes tightened `68/22/7/2.5/0.5%` rarity odds toward god-builds!)* | `+15%` | Boarded → Cleaned → Lit → Neon → Deluxe → Flagship |
- **HackJob Codex (`0/9`), Shift Tiers & 4 Starter Shift Challenges:**
  - **HackJob Codex (`0/9`) & Shift Tiers:** Forging any HackJob in-run permanently unlocks it in the Codex (alongside lifetime kill tracking and highest unlocked `ShiftTier`).
  - **4 Shift Challenges:** *Splat 10 Zombies off 2F*, *Breach All 4 Doors*, *Forge Any HackJob*, and *Park 3 Segways* — each awards bonus **Mall Bucks (`💵`)** when completed.
- **Clean Cartoon Station Overlays & UI Copy Rule:** All station modals (`SURVIVORS` / Lockers, `STOREFRONTS` / Upgrades, `CODEX` / Checklist) plus the compact Mall Bucks (`💵`) & `SEED #` lobby strip use chunky `4px` `#14121d` ink borders and strictly preserve the clean UI copy rule (`LET. THEM. EAT. LEEEEEADDDDD` fires exclusively on 4/4 exterior doors breached!).
- **Future Expansions & Couch Co-op:** See [`META_PROGRESSION.md`](META_PROGRESSION.md) for the planned 2-player local **Couch Co-op** pillar (shared XP/loadout, Mall Bucks revive cost, P2 support role, 30s timed co-op choices), Mall Office reroll/banish tokens, Weapon/Zombie Codex tabs, and additional unlockable survivors.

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
