# 026 — Warm Mall Skylight Ceiling Skybox (Zero Black Void), Sculpted Organic Non-Blocky Characters & Zombies, and High-Detail Chunky 3D Guns  [DONE — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User direction (All-Night Steam Indie Quality Push — Wave A):
> "work all night, self asses for quality compared to high quality indy games on steam, We need the sky to not be black, it feels cold and emty, can we make a fake ceiling skybox or soemthing? Also enemy bodies are good as a start but they need more model refinement, they are still edging on blockness rather than chunkyness;. we dont want to look like roblox. Lets improve gun models and keep refinding the mall."

## 1. Warm Architectural Mall Skylight & Coffered Ceiling Skybox (KILL THE COLD BLACK SKY!)
Replace the stark `#000000` empty sky/void with a **rich, warm, procedural Mall Atrium Skylight & Coffered Ceiling Skybox** (`skyProg` full-screen skybox pass in WebGL2 + custom `Assets/Shaders/MallSkyboxURP.shader` / procedural sky dome in Unity URP):
- **Never cold black**: looking upward or toward the horizon renders a believable, inviting **overhead mall glass-atrium ceiling & sunlit skylight dome** — warm sunlit sky gradient + soft drifting daylight clouds seen through subtle high-overhead architectural steel skylight mullions & warm cream ceiling-soffit bounce!
- **Biome-Specific Ceiling Skybox & Warm Atmospheric Depth Haze**:
  - **Stage 1 (`CLASSIC_MALL`)**: Bright, welcoming **warm sunlit daylight mall skylight** (soft golden-cream lower bounce `#d8d0c2` -> crisp pale sky blue `#8ec5f2` -> sunlit zenith `#c8e4ff` with soft drifting clouds & subtle architectural skylight truss grid overhead + warm cream-gray atmospheric fog instead of pitch black!).
  - **Stage 2 (`BLACK_FRIDAY`)**: Cozy **winter twilight sky** (deep indigo-violet dusk dome `#1d2b52` -> warm horizon `#4a3b68`, subtle twinkling star/fairy-light glints & warm golden holiday skylight rim glow!).
  - **Stage 3 (`FLOODED_MALL`)**: Moody **overcast stormy skylight** (misty slate-teal clouds `#3a5560` -> cool diffused pale overcast `#7998a3` with soft diffused daylight shafts).
  - **Stage 4 (`BACKROOMS_WING`)**: Endless warm **acoustic drop-ceiling tile grid with glowing sodium-yellow recessed fluorescent panels** overhead (classic liminal Backrooms ceiling skybox!).
- **Airtight exterior privacy preserved**: Opaque warm-architectural outer perimeter enclosure walls still seal all store backsides and corridors so you never see unfinished geometry — and distant silhouettes fade smoothly into each biome's warm indoor haze instead of cold black space!

## 2. Sculpted Organic Chunky Characters & Zombies (ZERO Roblox Blockiness!)
Eliminate flat rectangular Roblox-like body blocks completely by adding **true smooth organic revolved/lathe 3D geometry primitives** in BOTH WebGL2 and Unity 6:
- **New Organic Mesh Primitives** (smooth analytical vertex normals, zero flat box sides!):
  - **`capsuleGeo` / `ProceduralOrganicMesh.Capsule`**: smooth 10–12 segment cylinder with smooth hemispherical dome caps for all upper arms, forearms, thighs, calves, necks, and zombie claws!
  - **`taperTorsoGeo` / `ProceduralOrganicMesh.Torso`**: 12-segment revolved organic barrel-chested / tapered-waist torso silhouette (broad rounded shoulders, soft curved chest/belly, natural waist taper — plump *Minigore / Zombieville 3D / Brawl Stars* toy-vinyl smoothness!).
  - **`sculptHeadGeo` / `ProceduralOrganicMesh.Head`**: organic slightly egg/pear-sculpted stylized head (rounded cranium + softer lower jaw/cheek taper + sculpted chin & ears — never a square head!).
  - **`cylinderGeo` / `ProceduralOrganicMesh.Cylinder`**: smooth 12-segment cylindrical barrels, scopes, drums, propane tanks, columns, and canisters!
  - **`bootGeo` / `ProceduralOrganicMesh.Boot`**: chunky rounded cartoon sneakers/boots with curved toe-caps & thick contrasting soles!
- **Refined Sculpted Zombies (6 Distinct Mall-Shopper Variants + Boss Silhouettes)**:
  - **Two-segment articulated organic limbs** (upper arm + bent forearm + grasping rounded hand; upper thigh + bent shin + chunky shoe) built from `capsuleGeo`, `taperTorsoGeo`, and `sculptHeadGeo`!
  - **Character & anatomy details**: hunched rounded back/shoulders, sculpted brow ridge + sunken dark eye sockets + eerie glowing/pale pupils + crooked jaw/teeth, varied torn mall outfits (dress shirt + crooked tie, ragged hoodie, security shirt, Hawaiian print, chef apron, tracksuit) with tattered hem/collar & bloodstained cuffs!
  - **Archetype distinctiveness**: wide pear-bellied hulking Brutes (`scaleX 1.28`), squat wide-headed Ankle-Biters, towering armored/crowned Stage Bosses, and pulsing violet-aura Masterminds!
  - Keep full Romero limping/dragging shamble animation, outstretched clawing arms, bullet impact stagger, low-wall stumble, and 2F head-over-heels tumble!
- **Refined Sculpted Survivors (All 8 Characters)**:
  - Upgrade all 8 survivors (`Chef Buck`, `Sgt. Slaw`, `Vex 'Sixer'`, `Skater Tina`, `Officer Paul`, `Mop-Bucket Lou`, `Nyx`, `Boomer Bob`) onto the new organic `taperTorsoGeo` + `capsuleGeo` two-segment limbs + `sculptHeadGeo` + `bootGeo` rigs with sculpted jackets, vests, aprons, collars, backpacks, and signature headgear so they look like real stylized vinyl figurines casting crisp PCF soft shadows!

## 3. High-Detail Chunky Cartoon 3D Gun Models (All 9 Base Weapons + 5 Weapon HackJobs!)
Upgrade EVERY weapon's 3D in-hand model in BOTH WebGL2 (`draw3DWeaponAt`) and Unity (`PlayerController` / `WeaponSystem`) using smooth `cylinderGeo` barrels/drums/scopes + chunky sculpted receivers/grips/accents:
1. **Shotgun** -> fat stacked twin cylindrical barrel + ribbed pump forend + curved wood stock + brass shell port; **Dragon's Breath** adds glowing molten-orange heat-shield vents, pressurized silver-spraypaint side canister, and flickering barrel embers!
2. **Pistol** -> chunky beveled two-tone silver/charcoal slide, cylindrical suppressor/muzzle tip, angled ergonomic grip, bright front iron sight; **Pistol +PP** adds oversized flared brass/magma fireball shroud + glowing orange vents!
3. **Brass Knuckles** -> chunky sculpted 4-ring gleaming gold knuckle duster with metallic specular sheen & raised impact studs!
4. **Sniper** -> long sleek fluted cylindrical barrel, heavy muzzle brake, oversized twin-ring cylindrical scope with glowing cyan glass lenses, folded bipod; **Double Barrel Barrette** adds bold side-by-side twin fluted barrels with alternating recoil kick!
5. **AR** -> chunky tactical upper/lower receiver, curved magazine, vented cylindrical barrel shroud + flash hider, red-dot optic rail!
6. **SMG** -> stubby high-fire-rate receiver, fat vertical cylindrical drum magazine, perforated heat-shroud barrel, folding stock!
7. **Grenade Launcher** -> oversized fat cylindrical launch tube + thick 6-chamber revolving cylinder drum + leaf sight; **Metal of Honor** adds China Lake under-barrel pump tube + gleaming silver shuriken-star side rack!
8. **Flame Thrower** -> twin bright-red pressurized cylindrical fuel canisters w/ brass pressure rings + hose + nozzle w/ live flickering blue-orange pilot flame; **Horde Hoover** adds chunky retro vacuum housing + wide glowing suction bell mouth!
9. **Chastity Belt** -> sculpted riveted iron waist belt with oversized gleaming brass padlock + shimmering defensive energy ring!
- All guns cast real-time shadows and animate with crisp recoil kickback & muzzle starbursts!

## 4. Debug Helpers & Parity
- Expose/update on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getVisualQualityState()` -> includes `skyboxEnabled: true`, `skyboxBiome`, `organicSculptedModels: true`, `highDetailGuns: true`, `shadowsEnabled: true`.
- Preserve ALL standing invariants: RC v1.0 8 survivors & 8 portraits, 8 Storefront Rentals, Draft Reroll/Banish, Shift Tiers, Daily Shift, 3-Tab Codex & 12 challenges, 90s Mall Synth soundtrack, Settings & Gamepad, clean mouse-steer camera (zero crosshair) + 180° auto-fire, extruded pillowed white ceramic floor tiles, grand `13u` stepped staircases w/ landings, `13u` populated 2F, realistic Segway momentum/arc physics, 10 store themes, breakable glass storefronts, 4× `34u` daytime one-way exterior doors + `LET. THEM. EAT. LEEEEEADDDDD` banner, airtight containment, 4 biomes/stages + Stage Exit Bosses, non-respawning Food Court meals, strictly 9 base weapons & 9 HackJobs, no ammo, zero external CDNs (`DOMContentLoaded < 2.5s`), and byte-identical `WebPrototype/index.html`.
