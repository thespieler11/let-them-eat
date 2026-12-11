# 023 — Game Identity Pass: Clean Mouse-Steer Camera (Zero Crosshair), Real Quaternius CC0 Zombies/Survivors/Guns + KayKit Props, 10 Detailed Procedural Mall Store Themes & Autonomous Roguelite Balance Audit  [DONE — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User direction:
> "CAMERA STILL NEEDS WORK, MOUSE CONTROLS SHOULD ONLY DICTATE PLAYER DIRECTION WHILE PLaying, no crosshair or aiming mechanic, keep it clean and simple. lets get some more work on models. I thought you had free models you wanted to use. Lets get them imported! Lets get the mall map better looking, TONS more detail to buildings. This needs to be procedurally generated so figure out a way we can have different building 'themes' like bookstore, gunstore, sears, clothing store, shoe store, sports store, games store, music store, etc. Lets start getting an identity build with this game. I dont want to stop and test so constantly. I want you to self asses against popular and lucrative games and balance adictive gameplay with difficulty. The game shouldnt be too easy or too slow and difficult."

## 1. Clean, Simple 3rd-Person Mouse-Steer Camera (ZERO Crosshair, ZERO Aiming Mechanic!)
- **NO crosshair cursor, NO manual aiming reticle, NO floor aim-cone clutter!** Hide the cursor cleanly during live gameplay via Pointer Lock on canvas click (`glCanvas.requestPointerLock()` in WebGL2, `Cursor.lockState = CursorLockMode.Locked` in Unity; released automatically on Pause `ESC`, Draft modals, Game Over, Victory, and Lobby modals). Include clean fallback mouse-steer (drag or Q/E / Right Stick) when pointer lock isn't active.
- **Mouse ONLY dictates player direction**:
  - Moving the mouse left/right smoothly turns BOTH the player's facing direction AND the 3rd-person camera yaw locked directly behind the player (`camYaw === playerFacingYaw` — zero deadzone fight, zero laggy rubber-banding, zero wobble!).
  - Moving the mouse up/down gently tilts camera pitch inside a comfortable clamped window (`20°–42°`, default `30°`), keeping the camera rock-steady below `Floor2Y = 14.5` on Floor 1 with ZERO height pumping (`camY ≈ 10.2`, `dist ≈ 16.5`, slight clean forward look-ahead `~2.0u` ahead of the player so you see down the mall corridor!).
  - `WASD` / Left Stick moves relative to where you're looking (`W` forward, `S` backpedal, `A`/`D` strafe).
- **Clean, effortless Auto-Combat**:
  - Weapons **auto-fire cleanly** at the closest living zombies in front of you (180° forward cone within weapon range) — crisp, addictive *Megabonk / Vampire Survivors* flow with zero fussy cursor aiming!
  - Holding LMB / RT fires straight ahead along your facing direction (great for smashing breakable storefront glass or security shutters right in front of you!).

## 2. Real Free CC0 3D Models Imported (Quaternius Modern Survivors, Zombies & Guns + KayKit Mall Props!)
Import real CC0 models from GitHub (`beep2bleep/FreeAssetsByKenneyNLandQuaternius` — free CC0 Quaternius packs ONLY, zero `[Patreon Exclusive]` folders — plus `KayKit-Game-Assets/KayKit-Furniture-Bits-1.0` & `KayKit-Restaurant-Bits-1.0`, CC0 1.0):
- **Real Modern Survivors (`Assets/Resources/Models/Characters/`)**:
  - `Smooth_Male_Shirt.fbx` -> **Chef Buck** (paired with crisp white chef toque + apron accent)
  - `Smooth_Male_Suit.fbx` -> **Sgt. Slaw** (navy mall security uniform + cap)
  - `Smooth_Male_Casual.fbx` -> **Vex 'Sixer'** (retro teal/purple windbreaker)
  - `Smooth_Female_Alternative.fbx` -> **Skater Tina** (punk red/black hoodie + yellow beanie)
- **Real Stylized Zombies (`Assets/Resources/Models/Zombies/`)**:
  - `ZombieSmooth.fbx` -> Regular Romero Shamblers & Lurchers (sage-olive undead skin + varied mall-shopper shirt tints!)
  - `Zombie.fbx` -> Brutes, Minibosses, Masterminds & Stage Bosses (chunkier low-poly zombie silhouette + boss crown/accessories!)
- **Real 3D Guns (`Assets/Resources/Models/Weapons/`)**:
  - `Shotgun.fbx`, `Pistol.fbx`, `Rifle.fbx` (AR), `P90.fbx` (SMG), `SniperRifle.fbx` (Sniper)
- **Real Mall Interior Props (`Assets/Resources/Models/Props/`)**:
  - KayKit CC0 Furniture & Restaurant `.fbx` + `.obj`: `armchair`, `couch`, `book_set`, `cabinet_medium`, `chair_A`, `fridge_A`, `kitchencounter_straight_A`, `food_burger`, `crate`, `cactus_medium_A`.
- **WebGL2 Real Mesh Packing (`/tmp/cc0_web_pack.json` -> embedded base64 in `let_them_eat_3d.html`)**:
  - Parse the real Quaternius `.fbx` meshes & KayKit `.obj` meshes in Python (clean binary FBX vertex/polygon + material-color extraction, re-grounded, normalized, compact quantized buffers ~350–650 tris per mesh) and embed them into `CC0_MESHES` so **WebGL2 renders real Quaternius modern survivors, real Quaternius zombies (NOT skeletons!), real 3D guns in-hand, and real KayKit mall furniture/props** at 60 FPS with zero external runtime fetches!
- Save `Assets/Resources/Models/LICENSE_QUATERNIUS_CC0.txt` alongside `LICENSE_KAYKIT_CC0.txt`. Remove old medieval fantasy `.fbx` files (`Barbarian`, `Knight`, `Rogue`, `RogueHooded`, `Skeleton_*`) once cleanly replaced so the repo stays lean!

## 3. Procedural Mall Store Themes & TONS of Architectural Detail
Build a rich procedural **10-Theme Mall Store Architecture Engine** (`STORE_THEMES` / `StoreThemeCatalog`) + upgraded mall-wide architectural detail:
1. **Bookstore** (`PAGES & CHAPTERS`): walnut wainscoting, tall multi-tier filled bookshelves with individual colorful book rows, rolling wood ladder silhouette, reading rug + KayKit armchair + coffee table, checkout desk + register + glowing desk lamp.
2. **Gun Store / Armory** (`IRON SIGHTS ARMORY` / `SURPLUS & TACTICAL`): scaling corrugated shutter (`360–1150 HP`), pegboard walls mounted with 3D rifles/shotguns, glass gun cases, tactical counter, stacked wooden prop crates, neon target emblem.
3. **SEARS-Style Anchor Department Store** (`SEARS-ISH MEGASTORE` / `PENNEY PALACE`): grand columned archway, 4 distinct interior department zones (Appliances: row of fridges/washers; Home Goods: bedding/couch display; Apparel: circular clothing racks & mannequins; Hardware corner), hanging aisle department banners, checkout bank, crimson Risk Shrine centerpiece.
4. **Clothing Store** (`URBAN THREADS` / `MALL COUTURE`): breakable glass showcase window with posed display mannequins on pedestals, chrome Z-racks hung with colorful garments, folded-denim tiered tables, full-length mirrors, curtained back fitting-room cubicles, marble checkout counter.
5. **Shoe Store** (`SNEAKER VAULT` / `SOLE STATION`): angled illuminated sneaker-display walls lined with miniature colorful shoe pairs, cushioned try-on benches with angled floor mirrors, stacked shoebox stock wall, athletic stripe header.
6. **Sports Store** (`PRO ATHLETICS` / `CAMP & FIELD`): green turf / court floor inlay, ball-cage bin packed with basketballs & soccer balls, jersey wall displays, weight/barbell rack, camping tent/gear island, glowing scoreboard marquee.
7. **Games Store** (`GAME STOPPER` / `PIXEL PALACE`): electric purple/cyan neon fascia, rows of lit upright retro arcade cabinets with joysticks, console demo kiosks, game-box wall shelves, glowing glass controller counter.
8. **Music Store** (`VINYL VAULT` / `SHRED & SOUND`): wall-mounted electric guitars & basses, wooden flip-through vinyl record bins, headphone listening kiosk, elevated drum-kit display riser, colorful album-cover poster wall.
9. **Toy Store** (`TOY KINGDOM`): primary-color awning, giant stacked alphabet blocks in the breakable glass window, colorful multi-tier toy aisles, giant plush/robot centerpiece plinth, overhead pennant bunting.
10. **Pharmacy** (`MALL PHARMACY`): backlit emerald `RX` bulkhead, clinical mint/white aisles stocked with colorful medicine bottles, raised glass-divided pharmacist pickup counter.
- **Mall-wide architectural richness**: grand vaulted skylight truss ribs spanning the Grand Court & wide `34u` corridors, fluted columns with stone plinths & brushed-steel capitals, hanging directional mall directory signs, potted palm trees & multi-tier concourse seating islands, decorative trash bins, and crisp dimensional storefront soffits/fascia. Keep the user's beloved **extruded pillowed medium-gloss white ceramic floor tiles** and **player-breakable storefront display glass** intact!

## 4. Autonomous Self-Assessment & Addictive Balance Tuning (Benchmarked vs. Hit \$15 Steam Roguelites!)
Self-assess and tune combat feel, pacing, and progression against *Megabonk*, *Vampire Survivors*, *Dead Rising*, *Brotato*, and *Hades* — NOT too easy, NOT too slow/spongy:
- **Snappy early hook (0:00–2:30)**: Early Stage 1 shamblers die in ~2–3 shots (`TTK ≈ 0.6–1.1s`), XP coins magnet crisply so you hit **Lv. 2 in ~25–35s** and **Lv. 4–5 by 3:00** (instant fun, never sluggish!).
- **Escalating tension (3:00–10:00 across Stages 1–4)**:
  - Verify mathematically & via live Playwright simulation that a normal Stage 1 run finishes 10:00 around **Lv. 9–12 with 0–1 HackJob**, Stage 2 = **1–2 HackJobs**, Stage 3 = **2–3 HackJobs**, Stage 4 = **3–4 HackJobs**, while lucky/breach-heavy builds can pop off earlier!
  - Stage Exit Boss TTK tuned to **~22–40s** of active kiting (exciting duel, not a bullet-sponge slog and not an instant delete).
- **Addictive combat juice**:
  - Rising musical pitch combo on rapid zombie kills + punchy impact hit-flash + crisp floating damage/CRIT pop-ups (yellow bold crits!), snappy weapon recoil kicks, and satisfying glass-shatter/explosion/coin-clink mix.
- **Autonomous Visual & Balance Verification Report**:
  - `id23-verifier` captures and visually inspects **5+ live Chromium WebGL2 screenshots** (Control Room, Grand Court + vaulted trusses, inside detailed themed stores like Bookstore/Music/Shoe/Games, combat with Quaternius zombies & guns, and Stage 2 Black Friday) AND runs an automated DPS/TTK/XP/stage-progression balance audit, documenting findings in `AGENT_COMMS/HANDOFFS/023-identity-camera-quaternius-models-themed-mall-balance.md` (`[STATUS: DONE]`) before pushing!

## 5. Debug Helpers & Parity
- Expose/update on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getModelManifest()` -> `{source: 'Quaternius+KayKit CC0', survivors: 4, zombies: 2, weapons: 5, props: N}`
  - `getControlMode()` -> `{mouseSteerOnly: true, hasCrosshair: false, autoFireCone: true}`
  - `getStoreThemes()` -> counts of all 10 store themes placed in the current mall!
  - `runBalanceSimulation()` -> deterministic Stage 1–4 DPS/XP/HackJob pacing readout.
- Preserve ALL standing invariants: zero external CDNs (`DOMContentLoaded < 2s`), extruded pillowed white ceramic tiles, closer `172px` signal-only minimap, wider populated 2F, player-breakable glass storefronts, 4 biomes/stages + Stage Exit Bosses, non-respawning Food Court meals, 4× `34u` daytime one-way exterior doors + `LET. THEM. EAT. LEEEEEADDDDD` banner, airtight containment, pitch-black outside void, dynamic blood + footprints, walkable attached Control Room + 4 portraits, strictly 9 base weapons & 9 HackJobs, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`.
