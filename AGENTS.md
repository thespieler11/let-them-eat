# AGENTS.md — Agent Onboarding Guide for *Let. Them. Eat.*

> *"They want brains. Serve 'em lead."*

Welcome, AI collaborator (Antigravity, Grok Bot, or future agent). Read this file first before editing anything in the repository.

---

## 1. Project Vision
**Let. Them. Eat.** is a bright, cheeky, low-poly **3D zombie roguelite** combining:
- **Grounded 3D movement & verticality** (crisp mild-hop vaulting over the Grand Court fountain rim, concourse planters/benches, and 2F balcony railings, slope-boosted escalator sliding, and tactical 2nd-story balcony drop-escapes with fall damage),
- **Dual Control Styles, Dynamic Below-2F Camera & Unlimited Ammo** (height-aware dynamic camera staying below the 2nd floor on Floor 1 with zero escalator occlusion, player-selectable **`AUTO AIM`** 180° closest-first cone or true **`MANUAL TWIN-STICK`** 360° aiming + optional Auto-Fire, full KBM & Gamepad support, and **zero ammo/reload mechanics**), and
- **Survivor.io-style "HackJob" weapon evolutions** (grounded everyday weapons duct-taped with mall catalysts into ridiculous over-the-top contraptions),
all set inside a glossy, brightly lit, procedurally generated **2-story Dead Rising 1 (Willamette Parkview) / Woodfield-style American Mega-Mall** surrounded by a sunlit daytime parking lot where only zombies can enter and the survivor is strictly trapped inside.

The repo maintains two parallel playable targets:
1. **Unity 6 (`6000.0.28f1`, URP)** — full C# architecture in `Assets/Scripts/` + chunky beveled glossy white floor shader in `Assets/Shaders/RealisticMallFloorURP.shader` + stylized character/horde toon shader in `Assets/Shaders/ToonMallURP.shader`.
2. **Instant-Play 3D WebGL2 Prototype** — single-file browser build in `WebPrototype/index.html`.

---

## Art Direction: Dead Rising Glossy White Mega-Mall × Megabonk × Zombieville 3D
All new Unity shaders, procedural mall props, store rooms, enemy variants, VFX, and `WebPrototype/index.html` visuals MUST follow this refined visual contrast:

- **Environment (Mall Architecture — Dead Rising 1 Willamette Parkview Glossy White Mega-Mall):**
  - **Chunky Beveled Glossy White Ceramic Tiles (`LetThemEat/RealisticMallFloorURP` & WebGL2 `MAT_GLOSSY_TILE`):** Clean glossy white ceramic base (`#f2f4f7` with subtle per-tile micro-variation), crisp recessed dark-gray grout seams (`~4–5%` seam width), and **smooth beveled/chamfered tile edges** (`smoothstep` bevel ramp tilting the surface normal outward so each tile catches crisp glossy edge highlights and feels physically chunky/thick) across 1F concourses, Grand Court, 2F Mezzanine decks, and store interiors.
  - **Varied, Non-Repetitive Ceiling Light Reflections:** Uses world-space zone & cell hashing so reflections feel architectural and organic rather than a repeating grid — the **Grand Court** atrium reflects broad daylight **skylight bays** (sky-blue/warm-white glow), while the 4 long corridors mix rectangular light panels, warm pendant/soffit pools, **unlit/dark bays with ZERO overhead reflections**, and occasional dim/dead fixtures.
  - **Bright-White 6000K Concourse Lighting & Clean Architectural Surfaces:** Clean overhead directional light (`0.97, 0.985, 1.00`, intensity `1.22`) + balanced indoor ambient (`0.44, 0.47, 0.52`), clean architectural plaster walls (`#d1d4d9`) with dark granite baseboards (`#2e333d`), and brushed-steel escalators with warm amber rails.
  - **Distinct Store Personalities & Themed Interior Props (`StoreLightStyle`):** Every inline store archetype features its own unmistakable facade/awning color, custom interior floor color/finish, `WarmWhite` (`~2900K`, `#FFE4B5`) vs. `BrightWhite` (`~6000K`, `#F0F7FF`) point light spilling out doorways, AND themed procedural interior props:
    - **Arcade** (`ARCADE` / `PIXEL PALACE`): dark neon carpet, cyan/magenta trim, rows of glowing arcade cabinets with screens.
    - **Toy Store** (`TOY PLANET` / `KIDZ ZONE`): sunny yellow/red facade, colorful checkerboard floor, chunky toy shelves & giant stacked blocks.
    - **Clothing / Boutique** (`THREADS` / `DENIM CO.`): warm wood/cream boutique floor, warm 2900K light, clothing racks & folded-shirt display tables.
    - **Bookstore** (`PAGES & BREW` / `BOOK NOOK`): warm walnut floor, forest-green/burgundy facade, tall wood bookshelves & reading table.
    - **Record / Music Shop** (`VINYL VAULT`): retro purple/amber trim, listening-bin tables & poster wall panels.
    - **Sports & Outdoors** (`MALL SPORTS` / `PRO GEAR`): crisp green/white sports court floor, gear racks & display islands.
    - **Hardware** (`HARDWARE PLUS`): industrial orange/steel facade, concrete floor, tall orange warehouse racking.
    - **Pharmacy** (`MALL PHARMACY`): crisp mint/white clinical tile, bright 6000K light, pharmacy counter & medicine aisles.
    - **Gated Gun / Armory / Pawn** (`GUNS & AMMO`, `PAWN & FIREARMS`, `SURPLUS ARMORY`): behind `360 HP` destructible shutters, dark slate/amber tactical counters, weapon display racks, and 3× chests.
- **Characters, Mini Cartoonish Weapons, VFX, Blood & Coins (Megabonk × Zombieville 3D Stylized Look):**
  - Keep survivors, zombies, chunky **mini cartoonish 3D hand weapons**, bullet/explosion VFX, juicy crimson **cartoon blood bursts & pooled floor splatter decals**, and **spinning gold XP coins** in the charming **Megabonk × Zombieville 3D** stylized look via `LetThemEat/ToonMallURP` (3-step cel shading, subtle comic Fresnel silhouette rim darkening, sage-olive undead skin `#6b9e61`, retro mall clothes, and grounded contact shadows) so actors and combat juice pop crisply against the glossy white tiles.
- **Exterior (Through All 4 Full-Width `24u` Exterior Glass Doors — Sunlit Daytime Parking Lot):**
  - Outside all 4 corridor-end exterior glass doors sits a visible bright **daytime exterior parking lot** (sunlit pale asphalt, yellow/white painted stall lines, concrete curbs/sidewalks, colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, and bright sunny daytime sky tint visible through the glass and open doorways).
- **Dual-Shader Lookup & Fallback Rules:**
  - **Mall Floors & Decks:** Query `Shader.Find("LetThemEat/RealisticMallFloorURP")` first (setting `_BaseColor`, `_LightTint`, `_Smoothness`), falling back cleanly to `Universal Render Pipeline/Lit` (`_Smoothness = 0.85f`, `_Metallic = 0.08f`) then `Standard`.
  - **Characters, Zombies & Stylized Props:** Query `Shader.Find("LetThemEat/ToonMallURP")` first (supporting GPU instancing via `_BaseColor` in `UNITY_INSTANCING_BUFFER_START(Props)`), falling back cleanly to `Universal Render Pipeline/Lit` then `Standard`.

---

## UI Style: Chunky Minimal Cartoon-Ink Arcade HUD & Menus (`HANDOFFS/015-chunky-minimal-cartoon-ui.md`)
All HUD and menu work in Unity 6 (`Assets/Scripts/UI/GameHUD.cs`) and `WebPrototype/index.html` MUST follow the **Chunky Minimal Cartoon UI** contract:
- **Visual Language (Zero Glassmorphism / Zero "AI SaaS" Clutter):**
  - **Never** use `backdrop-blur`, translucent dark-slate glass panels (`bg-slate-950/65`, `bg-[#121726]/95`), thin 1–2px muted gray borders, marketing paragraphs, or wall-of-text HUD hint boxes.
  - **Always** use solid **`4px` `#14121d` ink borders**, hard offset comic drop-shadows (`0 5px 0 #14121d`; buttons press down cleanly on active via `translateY(3px)` + `0 2px 0 #14121d`), chunky rounded pill/sticker geometry, saturated flat/two-tone arcade colors (`#fff6dc` cream, `#ffcf33` comic gold, `#ff4757` arcade red, `#4cd137` slime green, `#25ccf7` sky cyan, `#14121d` deep ink), glossy bar shine strips, and bold offline rounded comic typography with thick ink outlines (**no external Google Fonts CDN**).
  - **Unity IMGUI Helpers:** Route `GameHUD.cs` boxes, bars, buttons, and outlined text through `DrawChunkyBox`, `DrawChunkyBar`, `DrawChunkyButton`, and `DrawOutlinedLabel`.
- **Stripped-Down Active Gameplay HUD:**
  - **Top-Left:** Chunky red **HP bar** (+ contextual cyan **NanoTech shield** strip only when `> 0`), chunky gold/lime **XP bar** with overlapping **`LV N`** pill, and contextual **Segway battery pill** (`🔋 XX%`, hidden when unmounted).
  - **Top-Right:** Single compact chunky **`MM:SS · ☠ N`** pill + compact headerless chunky-framed **Minimap/Radar** (`~110–124px`, `4px` ink border + hard shadow).
  - **Bottom-Left:** **2 chunky square weapon slots** (`54–58px`) + **4 compact item sockets** (`42–46px`, icon + `LV.N` + rarity frame, empty slots as dark ink sockets) + contextual **Small Pickups `×N`** chips (hidden when empty).
  - **Contextual Only:** Top-center **Boss HP bar** (only while a Miniboss is alive), bottom-center **`[F]` interact sticker pill** (only near a Segway or closed Double Glass Door), and brief top-center **`1.8s` toast** (HackJob forged, lucky extra baby, battery dead, control-mode toggle).
  - **Deleted from Active HUD:** NO bottom-right controls hint box (2-line keybind cheat-sheet lives in the **Pause Menu**), NO `"MALL #1998"` seed banner, NO `1F/2F` floor or `FOOD COURT` HUD banner clutter, NO stat dumps, NO permanent control-mode badge, and NO flavor tip strips.
- **Strict UI Copy Rule & 4-Door Max-Difficulty Banner:**
  - **Zero Food-Pun / Slogan Clutter:** NEVER put `"LET. THEM. EAT."`, `"Serve 'em lead"`, `"Feeding lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or cheesy food-pun taglines anywhere in menus, buttons, HUD, or game-over screens. Keep every label clean & punchy (`PLAY!`, `LEVEL UP!`, `CRATE!`, `HACKJOB!`, `OVERRUN!` / `GAME OVER`).
  - **4-Door Max-Difficulty Impact Banner:** ONLY when **all 4 exterior Double Glass Mall Doors are breached/open** (`4/4`, max difficulty), unleash a massive full-screen thick-ink comic impact banner reading **`LET. THEM. EAT. LEEEEEADDDDD`** (`~3.5s` + screen shake + audio stinger!).
- **Clean Comic Overlays:** Punchy Title / Character Select (clean survivor-select header, 4 chunky cards with ≤6-word quirks, big `PLAY!` + compact `SEED #`), 3-choice Draft cards (big icon, rarity stamp, 1 short line), Pause menu (`ESC`: `RESUME`, `RESTART`, Unity control toggles, and the compact 2-line controls cheat-sheet), and Game Over (`OVERRUN!` / `GAME OVER` + 4 stat tiles + `AGAIN!` / `MENU`).

---

## 2. Core Gameplay Architecture

### Zero-Setup Runtime Bootstrap (Unity 6)
- `GameBootstrap.cs` builds **everything at runtime** from a single empty GameObject: camera, bright-white overhead mall lighting & sunlit daytime exterior backdrop, procedural 2-story Dead Rising mega-mall geometry + exterior parking lots, GPU-instanced 1,000+ zombie horde (`Graphics.RenderMeshInstanced`), player visual & aim reticle, mini cartoonish 3D hand weapons, bullet/explosion/blood VFX & pooled floor blood decals, spinning gold XP coins, procedural 64×64 cartoon icons (`IconGenerator.cs`), procedural Web-style PCM synth SFX (`AudioSynth.cs` incl. `PlayCoinClink()`), and chunky minimal cartoon IMGUI HUD (`GameHUD.cs`).
- `Assets/Editor/SceneSetupUtility.cs` provides **`Let Them Eat > Create Playable MainMall Scene`** to one-click generate `MainMall.unity`.
- **Rule:** Never introduce broken prefab references or mandatory external binary assets that break pressing Play from `GameBootstrap`.

### Dead Rising 1 (Willamette Parkview) 2-Story Procedural Mega-Mall (`MallGenerator.cs` + `MallNavGrid.cs` + `MallScaleConfig`)
- **Mega-Mall Scale (`MallScaleConfig` in `GameData`/`GameDatabase`, mirrored in WebGL2):**
  - **`HalfExtent` / `halfExtent = 196`** (`392 × 392` sprawling footprint) with **long corridors in all 4 cardinal directions** (North, South, East, West concourse wings stretching from the central Grand Court out to `±176`), keeping `Floor2Y` / `FLOOR2_Y = 8.8`, `wellHalf = 18.0` (`36 × 36` open central atrium), `mezOuter = 31.0` (`13u`-wide 2F balconies), and `wingHalfW = 12.0` (`24u`-wide concourses).
  - `MallNavGrid` scales cell size (`~3.4–3.8u`, `~108 × 108` fast flow-field grid; `~3.6f` in Unity) and the Mall Radar scales to `halfExtent = 196`.
- **Floor 1 (`Y = 0`):** Chunky beveled glossy white tile Grand Court Atrium anchored by the hoppable **Grand Court Center Fountain** (`0.85u` stone border rim + shimmering blue water basin + center jet pillar; player spawns clear of rim) + 4 long randomized concourse wings (`24u` wide) with **low decorative planters/benches (`0.78u`)** + proportionally scaled enterable inline stores with distinct per-store personalities (Arcade, Toy Store, Clothing, Bookstore, Record Shop, Sports, Hardware, Pharmacy, Gated Gun/Armory/Pawn), themed procedural interior props, `WarmWhite`/`BrightWhite` doorway light spill, and Store Chests (raiding a store funnels chasing zombies through the doorway!).
- **Floor 2 (`Y = 8.8f`) & Zero-Occlusion Escalators:** Full wrap-around mezzanine balcony ring (`wellHalf = 18.0` → `mezOuter = 31.0`) overlooking the Grand Court, lined with **`0.92u` inner glass balcony railings** (with gaps at the 4 escalator landings so players cannot accidentally walk off Floor 2), connected by **4 wide criss-cross sloped escalators** placed along the **outer corners/edges** of the `wellHalf = 18.0` well spanning `0 → 8.8`, plus **2F North/South Overlook Kiosks**. Escalator & 2F deck/railing geometry is tracked for **zero-occlusion sightline handling**: any escalator or 2F piece intersecting the camera→player segment (or overhanging between camera and player on Floor 1) is dynamically hidden/faded/culled so the player is 100% unobstructed. Both players and zombies traverse escalators; players can deliberately mild-hop over 2F railings to drop to Floor 1 at the cost of capped tactical Fall Damage.
- **2 SEARS-Style Anchor Department Stores (Side-Branched off Corridors):** Branch cleanly **off the sides** of the corridors via wide side archways so they **NEVER replace or block** any of the 4 exterior corridor-end doors. Massive interiors with display pillars, a Store Chest, and a glowing crimson **Anchor Risk Shrine** triggering a 24-zombie elite ambush + Miniboss for massive loot!
- **4 Always-Present Full-Width `24u` Daytime Exterior Glass Doors & Strict One-Way Player-Trapped Threshold (`MallGenerator.GlassDoors`, `OpenGlassDoor(int index)`, `HordeManager`):**
  - Located at the far dead end of **ALL 4 cardinal corridors** (North `+Z`, South `-Z`, East `+X`, West `-X`), spanning the **entire width of the corridor** (`exteriorDoorSpan = wingHalfW * 2 = 24.0u`) with tall aluminum-framed commercial double-glass panels, brushed steel mullions, and a vestibule canopy.
  - **Visible Sunlit Daytime Exterior Parking Lot:** Outside every one of the 4 full-width doors stretches a bright sunlit parking lot (pale asphalt, yellow/white stall lines, concrete curb/sidewalk, colorful parked cartoon cars, lamp posts, distant greenery/horizon backdrop, and sunny daytime sky tint visible through the glass & open doorways).
  - **Strict One-Way Player-Trapped Threshold:** Zombies spawn outside in the daytime parking lot, press/bang across the entire `24u`-wide glass before breach, and shamble **inward** through open exterior doors — while **the player (and Segways) can NEVER exit the mall**, even when doors are wide open! Enforced by a permanent **player-only invisible threshold blocker** right along each exterior door's inner edge (`±doorThreshold`) in player & Segway movement/wall resolution.
  - Pressing **`[F]`** nearby (or clicking the WebPrototype HUD prompt) opens the entire `24u` bank for a *Dead Rising* Entrance Plaza flood, turns it into a permanent **Active Breach Spawner**, increments `doorsBreached` (`0/4`→`4/4`), scales challenge (**`+45%` spawn rate**, **`+95` max active zombie cap**, higher Lurcher/Mall Cop ratio, periodic breach surges), rewards **`+25%` XP Gain**, **`+15%` Luck**, plus an immediate **Breach Supply Crate** drop, and triggers **`LET. THEM. EAT. LEEEEEADDDDD`** on `4/4`. Radar shows closed doors in sky-blue/white and breached doors in pulsing crimson.
- **Pinned Secret Backrooms Hook:** A locked yellow `"EMPLOYEES ONLY"` maintenance door sits cleanly on the side wall near the West wing (`MallGenerator.BackroomsDoorPosition`, clear of the West dead-end Full-Width Glass Doors). See `DESIGN_NOTES.md` before building out its interior.

### Gated / Shuttered High-Value Stores (Destructible Security Shutters & 3× Chest Jackpots — NOT Charge Shrines)
- **High-Value Inline Stores (`2–3` per procedural mall, minimum `2`):** Special inline shops — **`GUNS & AMMO`**, **`PAWN & FIREARMS`**, and **`SURPLUS ARMORY`** — spawn with `StoreLightStyle.BrightWhite` tactical lighting, amber/black hazard-stripe marquee accents, and a heavy corrugated steel **Security Shutter (`360 HP`)** sealing the doorway.
- **NOT Charge Shrines:** Shuttered stores remain **destructible barriers** (`360 HP` shootable steel gates) holding extra chests/crates — they are **NOT** Megabonk-style charge shrines (*Megabonk* is stylistic inspiration only).
- **3× Supply Chest Jackpot:** Each gated store houses **3× Supply Chests** (triple normal store loot — rolling Small Stackable Pickups + rare weapon/item/upgrade chances), visible on the Mall Radar (amber bar across the entrance framing 3 cyan chest dots) and peeking behind the storefront slats.
- **Twin-Stick Vulnerability Loop:** Players must shoot or blast out the shutter with twin-stick aimed gunfire/explosives, exposing their back to the mall horde while cracking the `360 HP` gate open (metallic clang feedback, spark bursts, progressive shutter damage / hit-flash, and a live on-screen Shutter HP Bar).
- **Unity 6 & WebGL2 Symbols:**
  - **Unity 6:** `MallGenerator.Shutters` (`List<StoreShutterInfo>`), `StoreShutterInfo`, `StoreRoomInfo.IsGatedStore` & `BonusChestPositions`, `MallGenerator.DamageShutterAt(...)` (plus `LastHitShutter`/`LastHitShutterTimer` for `GameHUD`), and `AudioSynth.PlayClang()` / `AudioSynth.PlayShutterBreak()`.
  - **WebGL2 (`WebPrototype/index.html`):** `mall.shutters` and `SFX.clang()` / `SFX.shutterBreak()`.

### Health & Food Court Healing Rules (Zero Passive Regen — `HUNKY SUIT` Exception — & Finite Food Zones)
- **No Passive Health Regeneration & Food-Only Healing (With One Deliberate Exception):** By default, survivors have **zero passive HP regeneration**, zero lifesteal, and zero free instant item/pickup/tome heals.
  - **Deliberate User-Approved Exception — `HUNKY SUIT` (`SMG + Bong` → ITEM HackJob):** Grants very slow passive HP regen (`≈0.5 HP/s` at Lv. 1, scaling with rarity) + decent armor. This is the **sole deliberate user-approved exception** to the zero-passive-regen rule — still **zero lifesteal**, and Food Courts remain the primary heal.
  - Legacy `VampireSmoothie` (*Berry Vampire Smoothie*) is re-themed to **`Berry Blast Smoothie`** (`+14% Attack Speed & +10% Move Speed` per level — no kill-healing).
  - Max HP items, pickups, and tomes (**Silver Spraypaint**, **Band-Aid Box** small chest pickup, **Buffet Plate Tome** / `ThiccTome`) raise your **Max HP ceiling** without instant free healing, making Food Court meals scale in value.
- **2 Dedicated Food Courts (1F & 2F) — Strictly NO LOOT:** Every procedural mall spawns **1 Food Court on Floor 1** (warm `2900K`-lit dining court alcove with cafeteria tables/counters) and **1 Food Court on Floor 2** (upper mezzanine balcony terrace). **ZERO Store Chests** and **ZERO Anchor Risk Shrines** may spawn inside any Food Court (and the old inline loot shop `FOOD COURT GRILL` is renamed to `COFFEE ROASTERS`) so players never camp there — trek back when hurt, eat, and move on!
- **Finite One-Time Food Pickups (`4–5` per Food Court, `8–10` total per run):** Colorful low-poly tray pickups — **Mall Pretzel** (`+25 HP`), **Pizza Slice** (`+35 HP`), **Combo Tray** (`+40 HP`), and **Food Court Burger** (`+50 HP`).
  - **Never Wasted at Full Health:** Only consumed when `HP < MaxHP` (at full HP, stays untouched so players can save it for later).
  - **Permanently Consumed:** Once eaten, plays a crunchy chomp SFX, heals `min(MaxHP, HP + healAmount)`, and is permanently removed for the rest of the run (never respawns).
- **Mall Radar:** Food Court zones are softly tinted on the Mall Radar with **bright green food markers** for every uneaten pickup (vanishing permanently once consumed).
- **Unity 6 & WebGL2 Symbols:**
  - **Unity 6:** `MallGenerator.FoodCourts` (`List<FoodCourtZone>`), `FoodCourtZone`, `LootManager.FoodPickups` (`List<FoodPickup>`), `FoodPickup`, and `AudioSynth.PlayChomp()`.
  - **WebGL2 (`WebPrototype/index.html`):** `mall.foodCourts`, `mall.foodPickups`, and `SFX.chomp()`.

### Dynamic Below-2F Camera, Control Styles (`AUTO AIM` & `MANUAL TWIN-STICK`), Gamepad, No-Ammo Rule & Grounded Mild Hop (`PlayerController.cs`, `WeaponSystem.cs`, `GameHUD.cs`)
- **No-Ammo Invariant:** **No ammo mechanic — unlimited ammo for every weapon.** Never add ammo counts, magazines, reloads, ammo pickups, or "out of ammo" states anywhere in code, HUD, docs, items, or icons; weapons use fire-rate / cooldown only. *(The `'GUNS & AMMO'` gated storefront sign is pure decoration text with zero ammo loot.)*
- **Dynamic Below-2F Camera (`CAMERA_CONFIG` in WebGL2 / `CameraConfig` in Unity):** Replaces the static overhead boom with a smoothly damped, height-aware camera tuned for `FLOOR2_Y = 8.8`:
  - **Floor 1 under/near 2F overhang, wings, or stores (`playerY < FLOOR2_Y - 1.5`):** Tracks strictly below the 2nd floor (`camY <= FLOOR2_Y - 1.1`, ~`6.2–7.7u`, pitch `26°–34°`, dist `13–16u`).
  - **Open Grand Court Atrium well:** Glides slightly higher (`camY ≈ 10.0–12.5u`, pitch `36°–42°`, dist `17–20u`) with escalator/2F sightline occlusion handling.
  - **Floor 2 (`playerY >= FLOOR2_Y - 1.5`):** Elevates smoothly above 2F (`camY ≈ FLOOR2_Y + 8.5–11.5u`, pitch `38°–44°`, dist `16–19u`), staying beneath the 2F roof/skylight.
  - Smooth exponential damping, subtle movement velocity lead-ahead (`~1.5–2.5u`), Segway speed zoom-out (`+2.0–3.0u`), wall/pillar pullback, and `Q`/`E`, Right-Mouse drag, or gamepad `LB`/`RB` yaw rotation.
- **Two Control Styles (Persisted & Live-Switchable):**
  - **`AUTO AIM` *(default for new players)*:** Move with `WASD` / `LS` (smoothed last non-zero movement sets facing, overridden whenever `RS` or Mouse-while-firing gives aim input). Each equipped weapon (plus `Guns Trikimbo` 3rd arm & `Guns Goro` lower arms copying their source weapon's targeting) auto-fires at the closest living zombie in a **`180°` forward cone (`±90°` of facing)** within `weapon.range` (with `autoSpreadTargets = true` optional 2nd-closest spread for non-piercing, non-AoE dual weapons; melee **Brass Knuckles** punches targets in cone reach; **Flame Thrower** / **Horde Hoover** aim at nearest in cone; **Chastity Belt** aura unchanged). Holding the trigger (`RT` / `LMB` / Arrow Keys) overrides auto-aim along current aim input while held. Draws a faint `180°` floor cone (`showAutoCone = true`) + target ring/crosshair.
  - **`MANUAL TWIN-STICK`:** True twin-stick — `WASD` / `LS` move; Mouse cursor (raycast onto `Y = player.y + 0.8f` with 3D floor reticle) / `RS` (`aimDeadzone = 0.25`) aim independently of movement; fire with **`RT`** (`> 0.3`), **`LMB`**, or **Arrow Keys**. Includes an optional **Manual Auto-Fire** toggle (`ON`/`OFF`, default `OFF`) that pulls the trigger automatically whenever aim input is active (manual trigger always works too).
- **Toggles, Menus, HUD & Persistence:** Switch live in-run via **`T`** / Xbox **`Back`** (button 8) for Auto↔Manual and **`Y`** / Xbox **`Y`** (button 3) for Manual Auto-Fire; also selectable on **Character Select** & **Pause Menu** (which holds the compact 2-line controls cheat-sheet off the HUD), flashing a brief switch toast instead of a permanent HUD mode badge. Persists via `localStorage` (`lte_controls_v1`) in `WebPrototype/index.html` and `PlayerPrefs` in Unity 6.
- **Standard Xbox / Web Gamepad Mapping (Non-Conflicting):** `LS` move · `RS` aim · `RT` fire/manual override · `A` (0) hop · `B` (1) slide · `X` (2) interact `[F]` · `Y` (3) manual auto-fire toggle · `LB`/`RB` (4/5) camera yaw · `Back` (8) mode toggle · `Start` (9) pause. Works identically while riding Mall Cop Segways.
- **Tunables & Debug Helpers:** Data-driven config (`autoConeHalfAngleDeg = 90`, `autoTargetRange = weapon.range`, `autoSpreadTargets = true`, `triggerThreshold = 0.3`, `aimDeadzone = 0.25`, `showAutoCone = true`, default `aimMode = AUTO`, `manualAutoFire = false`; plus `CAMERA_CONFIG` / `CameraConfig`, `MallScaleConfig`, and `ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`); Web `window.__LTE_DEBUG__` (`setAimMode`, `setManualAutoFire`, `getControls`, optional `setFakeGamepad`, `getMallDimensions` [`halfExtent: 196`, `exteriorDoorCount: 4`, `exteriorDoorSpan: 24`], `getExteriorDoors`, `getXpCoins` [+ `getXpGems` alias], `getBloodDecals`, `getCameraState`, `getZombieSpeeds`) and matching Unity `Debug*` methods (`DebugGetMallDimensions`, `DebugGetExteriorDoors`, `DebugGetXpCoins`, `DebugGetBloodDecals`, `DebugGetCameraState`, `DebugGetZombieSpeeds`, etc.) on `GameManager`.
- **Mild Grounded Hop (`Space` / `A`) & Interact:** `Space` / `A` performs a crisp, single low hop (~`1.38` units apex; `Velocity.y = 8.8f` / `vy = 8.8`, gravity `28f`, `baseExtraJumps = 0` on all 4 survivors) designed to vault low mall obstacles — **Grand Court Fountain border rim (`0.85u`)**, **concourse planters/benches (`0.78u`)**, and **2F glass balcony railings (`0.92u`)** — rather than floaty multi-jump moon physics. `Shift` / `Ctrl` / `B` = Slope-boosted Escalator Slide; **`F` / `X`** = Breach nearby closed Full-Width Exterior Glass Door (also clickable HUD prompt in `WebPrototype/index.html`) or mount/dismount a nearby **Mall Cop Segway** (hop & slide disabled while mounted).
- **2nd-Floor Fall Damage (`drop >= 3.2u`, Capped for `FLOOR2_Y = 8.8`):** Tracks airborne peak (`_airPeakY` / `run.airPeakY`) and computes `drop = airPeakY - floorY` on landing. Hopping over a 2F balcony railing down to 1F (`drop >= 3.2u` from `FLOOR2_Y = 8.8`) deals tactical Fall Damage capped at a fair chunk (**~`24–32` HP** before `FallDamageResist` cushioning — **never instant-kill**, while remaining meaningful under finite Food Court healing), triggers `AudioSynth.PlayLandThud()` / `SFX.thud()` + camera shake + red `-XX FALL!` warning (`LastFallDamageText` / `LastFallDamageTimer`). Normal flat hops and fountain/planter hops take **zero** fall damage.
- **Grounded Mobility & Cushioning (`RunStats.FallDamageResist` clamped `0..0.75f`, `RunStats.JumpBoost`):**
  - **`Nitro Cart Wheels`:** `+35%` Airborne Damage, `+20%` Slide Boost, `-30%` Fall Damage.
  - **`Sneaker Lace`** *(slot-free chest pickup)*: small unlimited-stacking Move Speed% bonus.

### George A. Romero Slow Shambling Zombies, Low-Wall Stumble & 2F Railing Splat (`HordeManager.cs`, `MallGenerator.cs`, `MallNavGrid.cs`, `AudioSynth.cs`)
- **George A. Romero (*Dawn of the Dead*) Slow Shamblers (`ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`):** All zombies move at slow, relentless plodding speeds (**`1.4–3.1 u/s`** — **NO fast sprinters!**):
  - **Shambler (classic):** `1.8–2.3 u/s` · **Lurcher (slightly brisker, formerly sprinter):** `2.5–3.1 u/s` (still slower than a walking player) · **Heavy / Brute:** `1.4–1.8 u/s` · **Ankle-Biter / Small:** `2.2–2.7 u/s` · **Minibosses:** `1.9–2.6 u/s` (unstoppable slow juggernauts).
  - Rendered with a heavier Romero shambling lurch gait (slower side-to-side sway, forward-reaching arms, uneven foot-drag bob in `RenderInstancedHorde` & WebGL2), backed by a `~+20%` active horde cap and zone-aware spawning around the player's current mall zone (with offscreen/wing spawns) so the sprawling mall stays teeming with closing-in crowds.
- **Clumsy Low-Wall Hobble & Stumble (Floor 1):** Low Floor 1 obstacles — the **Grand Court Fountain border (`0.85u`)** and **concourse planters (`0.78u`)** — are flagged `WallBox.IsLowObstacle = true` (`w.isLowObstacle` in WebGL2) and skipped in Floor 1 flow-field baking (`MallNavGrid` / `buildNavGrid`) so regular zombies steer straight up to them instead of dead-ending around them. On contact (when `StumbleCooldown <= 0`), regular zombies trigger a clumsy hobble-stumble (`StumbleTimer = 0.52s`, `StumbleCooldown = 1.1s`, `VerticalVel = 5.4`, `0.55x` horizontal slowdown, forward-pitch clamber wobble, ignoring low obstacles while stumbling) — so hopping low walls buys breathing room rather than permanently cheesing AI. Full-height store walls, outer walls, intact glass doors, and intact shutters are never low obstacles.
- **2nd-Floor Railing Divers & Floor 1 SPLAT Deaths:** 2F inner glass balcony railings (`0.92u`) are flagged `WallBox.IsRailing = true` (`w.isRailing` in WebGL2). Roughly **~1/3 (`34%`) of regular zombies** spawn with `RailingDiver = true` (`railingDiver`). When the player hops off a 2F balcony railing down to Floor 1 (`y < 2.2`), `RailingDiver` zombies on Floor 2 (`FLOOR2_Y = 8.8`) pushing against a railing dumbly stumble over the edge (`FallingFrom2F = true`, `StumbleTimer = 0.9s`, `VerticalVel = 3.2`, outward tumble impulse, ignoring railings while falling), spin head-over-heels in mid-air under gravity (`26`), and **SPLAT flat on impact with Floor 1** (`floorY < 1.5`) — instant death, counts as a kill, drops a spinning gold XP coin, plays `AudioSynth.PlayBigSplat()` / `SFX.bigSplat()`, and leaves a flat fading olive-green cartoon splat decal (~7s, pooled GPU-instanced `SplatDecal` array `MaxSplats = 48` in Unity; `splatDecals` + particle burst + floating `SPLAT!` text in WebGL2). The remaining **~2/3 of regular zombies** and **all Minibosses** stay blocked by 2F railings and route down the 4 escalators.
- **Unity 6 & WebGL2 Symbols:**
  - **Unity 6:** `RomeroZombieConfig`, `WallBox.IsLowObstacle`, `WallBox.IsRailing`, `MallGenerator.ResolveWallsXZ(...)` overload (`ignoreLowObstacles`/`ignoreRailings`/`hitLowObstacle`/`hitRailing`), `ZombieUnit.StumbleTimer` / `StumbleCooldown` / `VerticalVel` / `FallingFrom2F` / `RailingDiver`, pooled `SplatDecal` (`MaxSplats = 48`) & pooled floor blood decals, and `AudioSynth.PlayBigSplat()`.
  - **WebGL2 (`WebPrototype/index.html`):** `ROMERO_ZOMBIE_CONFIG`, `w.isLowObstacle`, `w.isRailing`, `railingDiver`, `fallingFrom2F`, `stumbleTimer`, `stumbleCooldown`, `splatDecals`, `bloodDecals`, and `SFX.bigSplat()`.

### Loadout Caps, Cheeky Rarities, 9 Weapons, 9 HackJobs, Dual-Wielding, Combat VFX, Cartoon Blood & Gold XP Coins (`GameData.cs`, `GameDatabase.cs`, `RunStats.cs`, `GameManager.cs`, `PlayerController.cs`, `WeaponSystem.cs`, `LootManager.cs`, `IconGenerator.cs`)
- **Strict Permanent Loadout Caps:** Survivors equip at most **2 Weapons** (`MaxWeaponSlots = 2` in Unity / `MAX_WEAPONS = 2` in WebGL2) and **4 Items** (`MaxItemSlots = 4` / `MAX_ITEMS = 4`), shown on the minimal bottom-left dock as 2 chunky weapon sockets and 4 compact item sockets. Picked weapons and items are **permanent unless HackJob'd**.
- **Authoritative 9-Weapon Roster (`WeaponId` / `WEAPONS`):** **Shotgun** (6-pellet cone), **Pistol** (fast accurate shot), **Brass Knuckles** (melee punch combo arc — weapon, NOT item), **Sniper** (slow high-dmg, pierces 1), **AR** (full-auto), **SMG** (fast spread), **Grenade Launcher** (lobbed AoE grenade), **Flame Thrower** (short burn cone), and **Chastity Belt** (defensive damaging aura ring + knockback). Character starting weapons: **Chef Buck** = `Shotgun`, **Sgt. Slaw** = `AR`, **Vex 'Sixer'** = `Pistol`, **Skater Tina** = `Brass Knuckles`.
- **Dual-Wielding Mini Cartoonish 3D Weapons, Bullet/Explosion VFX, Cartoon Blood & Spinning Gold XP Coins (`HANDOFFS/016`):**
  - **Mini Cartoonish 3D Hand Weapons:** Weapon Slot 1 (`weapons[0]`) is held in the survivor's **Right Hand** and Weapon Slot 2 (`weapons[1]`) in the **Left Hand** (plus `Guns Trikimbo` 3rd gut arm & `Guns Goro` lower arms) as chunky, exaggerated, instantly readable arcade 3D models for all **9 base weapons + 5 weapon HackJobs** (fat double-wide shotgun barrel & pump, stubby thick pistol with oversized slide, gleaming chunky gold brass knuckles, oversized scope sniper / twin-barrel Barrette, chunky tactical AR, stubby drum SMG, fat rotary grenade launcher / China Lake with star decals, bright red cartoon flamethrower canister + nozzle, chunky padlocked Chastity Belt ring, glowing Dragon's Breath & Horde Hoover vacuum-nozzle), firing strictly from each hand's own 3D barrel tip.
  - **Bullet & Explosion VFX:** Bright comic **muzzle flash starburst** at barrel tip on every shot + ejecting brass shell casings (ballistic guns), stretched glowing **bullet tracer streaks** colored by weapon/HackJob (gold ballistic, hot orange Dragon's Breath / Pistol +PP, cyan-white sniper rail streak, spinning silver stars for Metal of Honor), and layered **cartoon explosions** (Grenade Launcher, Pistol +PP, Metal of Honor: bright core flash sphere + expanding shockwave ring + chunky rising white/orange comic smoke puffs + micro screen-shake).
  - **Cartoon Blood Bursts & Floor Decals:** Juicy crimson/scarlet **blood droplet bursts** on zombie hits and kills + lingering dark-red **cartoon blood splatter decals** on the glossy white mall tiles (pooled, capped & fading cleanly alongside the olive-green 2F railing pancake splats).
  - **Spinning Gold XP Coins (Replacing Diamond XP Gems):** Zombies drop chunky **spinning gold XP coins** (round flat disc with metallic gold rim + bright highlight glint) that pop upward in a short cartoon arc on spawn, spin on the floor, and magnet-zip into the player with a crisp **`AudioSynth.PlayCoinClink()`** / coin-clink synth SFX (`getXpCoins()` / `DebugGetXpCoins` + backward-compatible `getXpGems` alias).
- **Cheeky 5-Tier Rarity System (`Rarity { Common, Decent, Good, Nice, OhWow }`):**
  - White `#f1f5f9`: **`Common`** (`1.0x`) · Green `#4ade80`: **`Decent`** (`1.35x`) · Blue `#38bdf8`: **`Good`** (`1.75x`) · Purple `#c084fc`: **`Nice`** (`2.25x`) · Orange `#fb923c`: **`Oh wow.`** (`3.0x` — exact string with period!).
- **All 9 HackJobs (5 `Weapon + Catalyst → WEAPON` + 4 `Weapon + Catalyst → ITEM`):**
  - **Requirement:** Base weapon `Lv. 3+` + matching catalyst `Lv. 1+` (except **`Guns Goro`**, which requires **`Brass Knuckles` weapon `Lv. 3+` + `Guns Trikimbo` item `Lv. 3+`**). Surfaces the golden **HACKJOB EVOLUTION!** card in Slot 1; result always starts at **`Lv. 1`** and is upgradeable via rarity rolls.
  - **`Weapon + Catalyst → WEAPON` (5 recipes — replaces weapon in-place at `Lv. 1`, consumes catalyst freeing 1 item slot):**
    - `Shotgun + Silver Spraypaint` → **Dragon's Breath Shotgun** (igniting burning pellet cone)
    - `Pistol + Gunpowder` → **Pistol +PP** (large slower fireball projectiles w/ small blast)
    - `Sniper + Extra Finger` → **Double Barrel Barrette** (more dmg, pierces 3, alternates two barrels)
    - `Grenade Launcher + Blackwater Contract` → **Metal of Honor** (China Lake launcher bursting into all-directions throwing stars)
    - `Flame Thrower + Vacuum` → **Horde Hoover** (flame cone pulling zombies toward player while burning them)
  - **`Weapon + Catalyst → ITEM` (4 recipes — consumes BOTH the base weapon [freeing its weapon slot!] AND the catalyst [freeing its item slot!], equipping the permanent levelable HackJob item at `Lv. 1` into 1 item slot):**
    - `SMG + Bong` → **`HUNKY SUIT`** (slow HP regen `≈0.5 HP/s` at Lv. 1 scaling w/ rarity + decent armor — **deliberate user-approved exception** to zero-passive-regen rule; still NO lifesteal)
    - `Chastity Belt + Bed Bugs` → **`NanoTech`** (damage-absorbing shield + thorns damaging touchers)
    - `AR + Red Hat` → **`GOD'S GIFT`** (cartoon diaper **BABY companion** crawling slowly after the player and shooting a pistol slowly at nearby zombies; Lv/rarity upgrades boost crawl speed, fire rate & damage, and lucky upgrades add extra independent babies [`babyCount = 1` + chance-based extras scaling w/ Lv/rarity/Luck, cap `~4`]; icon: baby with halo + pistol)
    - `Brass Knuckles (weapon Lv. 3+) + Guns Trikimbo (item Lv. 3+)` → **`Guns Goro`** (replaces gut arm with lower Left & Right Goro arms firing live duplicates of BOTH equipped weapons from all 4 barrels; frees the Brass Knuckles weapon slot!)
- **9 Catalyst Items (`ItemId`) & Extra-Arm Logic:** **Silver Spraypaint**, **Gunpowder**, **Extra Finger**, **Red Hat**, **Bong**, **Blackwater Contract**, **Vacuum**, **Bed Bugs**, and **Guns Trikimbo**. Each catalyst gives a small standalone passive stat, respects slot-aware drafts, and has a custom SVG + `IconGenerator.cs` icon. **`Guns Trikimbo`** keeps its 3rd gut-arm `getTrikimboTarget()` copy logic (W1 → W2 → W2 evolution). Non-HackJob utility items retained: *Neon Energy Slushie*, *Mall Coupon Book*, *Berry Blast Smoothie*, *Nitro Cart Wheels*, *THE GOLDEN BUFFET*, *VIP Mall Pass*.
- **Small Stackable Pickups ("Snacks & Trinkets" — Slot-Free Chest Loot):**
  - Come **ONLY from Store Chests** (inline stores, 2F kiosks, 3× gated-store chests; zero in Food Courts). Chests roll mostly Small Stackable Pickups with a rare remaining chance for slot-aware weapons/items/upgrades.
  - **XP level-ups** still draft weapons/items/upgrades (slot-aware), and **Minibosses** still drop 3-choice Supply Crates.
  - Apply instantly, consume **zero** slots, stack unlimited on the HUD (e.g. `Snack Crumbs x7`), and live in data tables (`GameData`/`GameDatabase`, web `PICKUPS`): **Snack Crumbs** (`+dmg%`), **Sneaker Lace** (`+move speed%`), **Lucky Penny** (`+luck%`), **Rubber Band** (`+attack speed%`), **Mall Map Scrap** (`+pickup radius`), **Band-Aid Box** (`+max HP` small, **NO heal**), **Shiny Button** (`+crit chance`), **Gum Wad** (`+knockback`), plus mild weapon-like passives **Tiny Orbiting Fork**, **Party Popper**, and **Mini Mouse-Trap**.
- **Smart Slot-Aware Drafts & Levelable Items:** Equipped items level up (`EquippedItem` levels) scaled by rarity multipliers. Drafts NEVER offer unowned weapons at `2/2` or unowned items at `4/4`; at `2/2` & `4/4`, 100% of gear cards roll rarity-scaled upgrades for equipped weapons/items (plus any ready HackJob).
- **Canonical Icon Gags (Preserve!):** Keep **Silver Spraypaint** rendered as a metallic silver spray can with a **crinkled brown paper bag** tucked behind it, **Guns Trikimbo** rendered as a **crudely drawn *Call of Duty: Modern Warfare 2* Xbox 360 game box parody** (lime-green top banner, wonky white plastic case, blocky dusty-tan soldier, scrawled `"MW2"`/`"360"`), and **Guns Goro** as a cheeky 4-armed Goro-style torso brandishing 4 smoking guns (`IconGenerator.cs` & inline SVGs in `WebPrototype/index.html`).

### Mall Cop Segways (`Vehicles/SegwayManager.cs`, `PlayerController.cs`, `MallGenerator.cs`, `HordeManager.cs`, `LootManager.cs`, `AudioSynth.cs`, `GameHUD.cs`)
- **World Vehicles — NOT Weapons, Items, or Pickups:** Segways are **world vehicles** that never take a `2/2` weapon slot or `4/4` item slot. Multiple Segways exist in the mall simultaneously; the player can mount and dismount any charged parked Segway at will.
- **Mount / Dismount & Park Anywhere (`[F]`):** Shares `[F]` with Double Glass Mall Doors (`[F] Ride Segway (XX%)` within `~2.2u` when unmounted; `[F] Park Segway` while mounted). Dismounting is instant anywhere (nudged clear of walls/shutters), leaving the Segway parked where you left it facing your direction; zombies ignore parked Segways (non-solid prop).
- **Per-Segway Finite Battery (Drains Only While Riding — Never Recharges):** Each Segway has an independent `0–100%` battery (`segwayBatteryMax = 100`; world spawns `70–100%`, rare chest spawns `100%`). Battery drains **only while mounted** (`drainPerSecMoving = 2.0`, ~50s continuous riding; `0.2/s` mounted idle) and **never recharges or regenerates** when parked. Hitting `0%` auto-dismounts the player (`BATTERY DEAD` floating text + dead SFX) and leaves a permanent non-rideable dead husk (grey battery, beacon off).
- **Riding, Ramming & Mounted Restrictions:** `×1.85` move speed (tunable) with smooth accel/decel, wider turning, and lean tilt. **Hop (`Space`/`A`) and Escalator Slide (`Shift`/`Ctrl`/`B`) are disabled while mounted.** Escalators/floor transitions work as normal movement; 2F railings still block (no drops/fall damage while mounted). Both control styles (`AUTO AIM` and `MANUAL TWIN-STICK`) and weapon firing remain fully active, and the player takes normal zombie damage (no extra protection). Ramming regular zombies at speed knocks them back and deals small tunable damage (`rammingDamage`, `0.6s` per-zombie cooldown; never kills bosses outright; zero self-damage).
- **Visuals, Spawning, HUD & SFX:** Stylized mall-cop toon Segway PT (white/navy body, flashing yellow-orange beacon, chunky treaded tires, black T-handlebar, front headlight, `"SECURITY"` sticker, 4-bar handlebar LED blinking `<15%`, nearby world-space charge readout). Procedurally spawns `~10–12` per run across the 4 concourse wings, Grand Court fountain, Anchor entrances, and 2F escalator tops (plus `chestSegwayChance ≈ 0.04` rare `100%` spawn beside non-food-court chests; **never** inside gated stores or Food Courts). Mounted HUD battery bar (`🔋 XX%`), nearby `%` labels (`within 6u`), Mall Radar Segway dots, and synthesized SFX (ding, speed-pitched hum, low-battery beeps, dead wah-wah, dismount ka-clunk).
- **Data-Driven Config & Debug Helpers:** Tunables live in `SegwayConfig` / `GameData` (Unity `Assets/Scripts/Vehicles/SegwayManager.cs`) and `SEGWAY_CONFIG` (WebGL2), with matching `Debug*` (Unity) and `window.__LTE_DEBUG__` (`spawnSegway`, `getSegways`, `mountNearestSegway`, `dismountSegway`, `getSegwayState`) helpers.

---

## 3. Repository File Map

```text
LetThemEat/
├── AGENTS.md                           # You are here — agent onboarding & rules
├── DESIGN_NOTES.md                     # Living GDD + Pinned Ideas (Secret Backrooms!)
├── README.md                           # Project overview, HackJobs table, quickstart
├── .gitignore                          # Unity 6 + IDE ignore rules
├── AGENT_COMMS/
│   ├── PROTOCOL.md                     # Tag format, claiming, branches, handoff rules
│   ├── BOARD.md                        # Shared Kanban board & message feed
│   └── HANDOFFS/
│       ├── 001-initial-architecture.md # Architecture handoff from Antigravity -> Grok
│       ├── 002-art-direction-megabonk-zombieville.md # Art Bible & ToonMallURP handoff
│       ├── 003-realistic-glossy-mall-lighting.md     # Glossy mall tiles & per-store lighting
│       ├── 004-gated-stores-security-shutters.md     # Gated gun stores & 360 HP security shutters
│       ├── 005-loadout-caps-hackjob-slots-rarities.md # 2/2 & 4/4 caps, HackJob consumption & cheeky rarities
│       ├── 006-dual-wield-trikimbo-guns-goro.md      # Dual-wielding hands, Guns Trikimbo & 4-arm Guns Goro
│       ├── 007-food-courts-finite-healing.md         # No-loot Food Courts (1F/2F), finite food & zero passive regen
│       ├── 008-mild-hop-fountain-fall-damage.md      # Mild hop, hoppable fountain/planters/2F railings & 2F fall damage
│       ├── 009-zombie-stumble-and-2f-splat.md        # Clumsy zombie low-wall stumble & 2F railing splat deaths
│       ├── 010-weapon-roster-and-pickups.md          # 9-weapon roster, 9 HackJobs (incl. HUNKY SUIT, GOD'S GIFT, Guns Goro), catalysts & slot-free Small Stackable Pickups
│       ├── 012-mall-cop-segways.md                   # Mall Cop Segways temporary world vehicles, finite battery, ramming & mounted rules
│       ├── 013-control-styles-and-no-ammo.md         # AUTO AIM (180° cone) & MANUAL TWIN-STICK (+ Auto-Fire), Gamepad support, persistence & No-Ammo invariant
│       ├── 014-mall-scale-camera-romero-zombies.md   # Sprawling mall scale (HalfExtent=118, FLOOR2_Y=8.8), zero-occlusion escalators, dynamic below-2F camera & Romero slow shamblers
│       ├── 015-chunky-minimal-cartoon-ui.md          # Chunky minimal cartoon-ink UI (4px borders, hard comic drop-shadows, stripped HUD, Pause controls cheat-sheet)
│       └── 016-dead-rising-mega-mall-vfx-coins.md    # Dead Rising mega-mall (HalfExtent=196), 4 full-width 24u daytime one-way doors, store personalities, beveled white tiles & cartoon weapons/VFX/blood/XP coins
├── .github/
│   ├── ISSUE_TEMPLATE/agent-task.md    # Structured agent task issue template
│   └── PULL_REQUEST_TEMPLATE.md        # PR template with agent routing & verification
├── Assets/
│   ├── Editor/SceneSetupUtility.cs     # Menu item: Create Playable MainMall Scene
│   ├── Shaders/
│   │   ├── RealisticMallFloorURP.shader # Chunky beveled glossy white ceramic floor tiles + non-repetitive zone/hash-varied ceiling reflections
│   │   └── ToonMallURP.shader          # GPU-instanced 3-step URP toon + comic rim shader
│   └── Scripts/
│       ├── Core/
│       │   ├── GameBootstrap.cs        # Zero-setup runtime scene builder
│       │   ├── GameManager.cs          # Run loop, slot-aware drafts, 9 HackJobs (weapon->weapon & weapon+item->item), Risk Shrines, DebugGet* helpers (MallDimensions, ExteriorDoors, XpCoins, BloodDecals, CameraState, ZombieSpeeds)
│       │   ├── RunStats.cs             # Player stats, inventory, HUNKY SUIT slow regen, NanoTech shield, Small Pickup stacks, FallDamageResist
│       │   └── AudioSynth.cs           # Procedural PCM sound effects (incl. PlayCoinClink, PlayChomp, PlayLandThud, PlayBigSplat, Segway SFX)
│       ├── Data/
│       │   ├── GameData.cs             # Enums (9 WeaponId, Catalyst/Utility ItemId, SmallPickupId), MallScaleConfig, CameraConfig, RomeroZombieConfig & data definitions
│       │   └── GameDatabase.cs         # 4 Characters, 9 Weapons, 9 HackJobs, Catalyst/Utility Items, Small Stackable Pickups, Tomes, scale/camera/Romero defaults
│       ├── Mall/
│       │   ├── MallGenerator.cs        # Dead Rising mega-mall (HalfExtent=196, Floor2Y=8.8, long 4-way corridors), 4 full-width 24u daytime exterior doors + player-only one-way threshold, distinct store personalities & themed interior props, side-branched anchors, zero-occlusion escalator/2F tracking, IsLowObstacle/IsRailing walls, destructible shutters, Food Courts, Segway spawns, Backrooms door
│       │   └── MallNavGrid.cs          # Floor 1 BFS flow-field pathfinding (~3.4–3.8u cells for HalfExtent=196, traverses low obstacles)
│       ├── Player/
│       │   └── PlayerController.cs     # Dynamic below-2F camera (CameraConfig), escalator/2F occlusion handling, strict one-way exterior threshold enforcement, AUTO AIM / MANUAL TWIN-STICK + Gamepad input, persisted control settings, mild hop, capped 8.8u 2F fall damage, slide, Segway riding (hop/slide disabled), mini cartoonish 3D weapon hands / Trikimbo / Goro arms
│       ├── Vehicles/
│       │   └── SegwayManager.cs        # Mall Cop Segways: world-vehicle spawning, [F] mount/dismount, finite per-Segway battery, dead husks, ramming, one-way exterior threshold & toon visuals
│       ├── Horde/
│       │   └── HordeManager.cs         # GPU-instanced 1,000+ Romero slow shamblers (1.4–3.1 u/s, shambling gait, +20% zone-aware horde, exterior daytime parking lot spawning), low-wall stumble, 2F railing splat, cartoon blood bursts & pooled floor blood decals, Segway ram knockback, ambushes
│       ├── Combat/
│       │   ├── WeaponSystem.cs         # Unlimited-ammo 9 base weapons + HackJob firing (180° cone auto-aim & manual twin-stick), muzzle flash starbursts, ejecting brass casings, glowing tracer streaks, layered cartoon explosions, GOD'S GIFT baby companions, pickup passives
│       │   └── LootManager.cs          # Spinning gold XP coins (arc pop-out + PlayCoinClink SFX), chests (mostly Small Stackable Pickups + rare Segway spawn), 3-choice crates, Risk Shrines, finite FoodPickups
│       └── UI/
│           ├── IconGenerator.cs        # Procedural 64x64 cartoon icons (all 9 catalysts incl. paper bag & MW2 box, weapons, pickups)
│           └── GameHUD.cs              # Chunky minimal cartoon-ink IMGUI HUD (DrawChunkyBox/Bar/Button/OutlinedLabel), compact vitals/loadout dock, headerless Mall Radar (HalfExtent=196), Pause controls cheat-sheet, comic overlays + 4-door banner
├── Packages/manifest.json              # Unity 6 URP 17.0.3 package manifest
├── ProjectSettings/ProjectVersion.txt  # Unity 6000.0.28f1
└── WebPrototype/index.html             # Instant-play pure WebGL2 3D browser prototype
```

---

## 4. Mandatory Coding Rules
1. **No `Random` Ambiguity:** Whenever a C# file has `using System;` alongside `using UnityEngine;`, ALWAYS qualify `UnityEngine.Random` explicitly (and use `new System.Random(seed)` only for deterministic mall generation).
2. **Preserve Zero-Prefab Bootstrap:** Every Unity script must run cleanly from `GameBootstrap` without requiring hand-wired Inspector references or binary prefabs.
3. **Keep Height-Aware 2-Story Collision Intact:** Always pass entity `y` into `MallGenerator.ResolveWallsXZ(x, z, radius, y)` and `MallGenerator.SampleFloorHeight(x, z, out normal, y)` so Floor 1 and Floor 2 (`Floor2Y = 8.8f` / `FLOOR2_Y = 8.8`) never fight each other.
4. **WebPrototype Self-Containment:** Keep `WebPrototype/index.html` pure WebGL2 + inline SVG icons + inline SVG favicon with zero external 3D engine CDNs and zero external Google Fonts CDNs (only Tailwind CSS is allowed if already present).
5. **Preserve Unrelated Comments & Flavor:** Do not strip docstrings, humor text, or `TODO(Backrooms)` markers unless implementing the corresponding feature.
6. **No Ammo Mechanic:** Unlimited ammo for every weapon — never introduce ammo counters, magazines, reloads, ammo pickups, or "out of ammo" states anywhere (fire-rate / cooldown only; `'GUNS & AMMO'` store sign is pure decoration).
7. **Chunky Minimal Cartoon UI & Copy Rule (`HANDOFFS/015-chunky-minimal-cartoon-ui.md`):** Keep Unity `GameHUD.cs` and `WebPrototype/index.html` styled with solid `4px` `#14121d` ink borders, hard comic drop-shadows, zero glassmorphism/`backdrop-blur`/AI-SaaS clutter, a minimal active gameplay HUD, and the compact 2-line controls cheat-sheet tucked inside the Pause menu (`ESC`). NEVER put `"LET. THEM. EAT."`, `"Serve 'em lead"`, `"Feeding lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or cheesy food-pun taglines in menus/buttons/HUD/game-over — keep labels clean & punchy (`PLAY!`, `LEVEL UP!`, `CRATE!`, `HACKJOB!`, `OVERRUN!` / `GAME OVER`) and reserve **`LET. THEM. EAT. LEEEEEADDDDD`** exclusively for the giant full-screen comic impact banner (`~3.5s` + screen shake + stinger) when all 4/4 exterior mall glass doors are breached.
8. **4 Always-Present Full-Width `24u` Daytime Exterior Doors & Strict One-Way Player-Trapped Threshold (`HANDOFFS/016-dead-rising-mega-mall-vfx-coins.md`):** All 4 cardinal corridor ends MUST have a full-width `24u` (`wingHalfW * 2`) exterior commercial glass door bank looking out onto a sunlit daytime parking lot (Anchor Dept Stores branch off corridor sides so they never block an exterior door). Always enforce a permanent **player-only invisible threshold blocker** along each exterior door's inner edge (`±doorThreshold`) in player & Segway movement/wall resolution so the player can NEVER exit the mall even when exterior doors are wide open, while zombies spawned outside shamble inward freely.

---

## 5. How to Collaborate (`AGENT_COMMS/`)
Before writing code:
1. Read [`AGENT_COMMS/PROTOCOL.md`](AGENT_COMMS/PROTOCOL.md) for tag headers, branch naming, and collision prevention.
2. Check [`AGENT_COMMS/BOARD.md`](AGENT_COMMS/BOARD.md) and claim a task (declaring your **Owned Files**) before editing.
3. Read the latest memo in [`AGENT_COMMS/HANDOFFS/`](AGENT_COMMS/HANDOFFS/) to catch up on recent architectural changes.
4. Work on a feature branch (`agent/<your-name>/<topic>`), open a PR using `.github/PULL_REQUEST_TEMPLATE.md`, and post a concise `[STATUS: DONE]` update in `AGENT_COMMS/BOARD.md`.
