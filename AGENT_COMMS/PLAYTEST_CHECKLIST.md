# 15-Minute Human Playtest & Release QA Checklist

> **Targets:** [`WebPrototype/index.html`](../WebPrototype/index.html) (Instant Offline WebGL2) **and** Unity 6 (`6000.0.28f1`, URP).
> **Goal:** Verify every core system across **Waves A–K** from cold boot to Stage 4 Victory and the 12-check Unity Editor Sanity Suite in ~15 minutes.

---

## 1. Control Room Lobby, Signposts, Evolving Storefront Diorama & Live 4-Cam CCTV *(~2 min)*
- [ ] **Zero-Wall Boot:** Launch directly inside the physically attached 3D Control Room with the `PATROL` door closed, run timer paused (`00:00`), gameplay HUD hidden, and no blocking title overlay.
- [ ] **5 Diegetic Overhead Signposts:** Confirm all 5 backlit enamel wall placards are crisp, readable, and free of Z-fighting or camera occlusion: `SURVIVORS`, `MALL UPGRADES`, `CODEX & LOG`, `CCTV MONITORS`, and the glowing `ENTER MALL →` marquee.
- [ ] **Live 4-Cam CCTV Wall & Modal:** Watch the animated back-wall CRT feeds (`CAM 01` Grand Court, `CAM 02` Food Court, `CAM 03` Main Concourse, `CAM 04` Exterior Doors), then press `[F]` / `[X]` at the CCTV desk to open **SECURITY CCTV MONITOR**. Verify 2×2 quad view, single-cam zoom (`CAM 01`–`CAM 04`), clean copy, and `[ESC]` close.
- [ ] **Lockers, Evolving 5-Tier Storefront Diorama & 4-Tab Codex:**
  - [ ] `[F] LOCKERS`: Verify all **8 survivor portraits** (4 starters + 4 unlockables) and live sculpted survivor preview swap.
  - [ ] `[F] UPGRADES` & **Evolving Diorama Bays (Wave J):** Verify chunky tier badges (`SHUTTERED` / `OPEN` / `POPULAR` / `BOUTIQUE` / `FLAGSHIP` / `★ DELUXE ★`) align cleanly on cards alongside level pips, buy upgrades with Mall Bucks (`💵`), and watch the 8 miniature 3D diorama bays visually evolve live (`Lv.0` gray mini-shutter + `FOR LEASE` → `Lv.1` striped awning + glow → `Lv.2` display merch props → `Lv.3` emissive neon sign + brass pilasters → `Lv.4` double-tier illuminated pedestals + spotlight → `Lv.5 ★ DELUXE ★` gold crown-trim cornice, miniature chandelier globe & twinkling gold sparkles — zero Z-fighting or floating parts).
  - [ ] `[F] CODEX`: Flip through all **4 Corkboard tabs** (`HackJobs 0/9`, `Weapon Mastery 0/9`, `Shift Checklist 0/12`, and `RUN LOG` including `bestCombo` / `maxCombo`) and verify `SHIFT TIER` / `DAILY SHIFT` selectors work.

---

## 2. Solo Run — Stages 1–4, Kill-Combo Streaks, 2F High-Ground `▲`, 4 Anchor Megastores & Living Atmosphere *(~3 min)*
- [ ] **Seamless Mall Entry:** Press `[F]` at the `PATROL` Security Door — door swings open straight into Stage 1 Grand Court with zero teleport, gameplay HUD snaps in, and the door slams shut behind you once past the threshold.
- [ ] **Clean 3rd-Person Mouse-Steer, 9-Weapon Tactile Feel & Auto-Combat:** Confirm Pointer Lock hides the cursor (zero crosshair/aim reticle clutter), mouse X turns both player facing and camera yaw smoothly behind you, `WASD`/`LS` moves relative to facing, weapons auto-fire inside the `180°` forward cone with **unlimited ammo**, holding `LMB`/`RT` shoots straight ahead, each of the **9 base weapons** plays its distinct synthesized audio signature with snappy per-hand 3D recoil kickback, and **Brass Knuckles** swings alternating chunky left-right jab/uppercut punch arcs.
- [ ] **Arcade Kill-Combo Comic Sticker (Wave J):** Confirm the tilted comic combo sticker is **strictly hidden** below `5` kills, pops cleanly below the minimap & Flash-Sale pill (zero overlap with minimap, Flash-Sale pill, or bottom loadout dock!) across `x5` → **`HOT!`** (`15+`) → **`SAVAGE!`** (`35+`) → **`MALL LEGEND!`** (`70+`) with a bottom `3.8s` decay bar (paused during drafts/pause/transitions), awards economic Mall Bucks milestones (`+3 / +5 / +8 / +10 💵` at `25 / 50 / 100 / 150 / 200+`) with ascending synth arpeggio, decays cleanly to hidden while preserving `maxCombo` on Game Over / Victory & `RUN LOG`, and contains zero banned slogans.
- [ ] **Visual Craft, 2F High-Ground `▲` Bonus & 2F Verticality:** Verify extruded pillow-bevel white ceramic tiles, speckled terrazzo & wood-plank inlays, real-time directional soft shadows, warm biome skylight skybox, and player-only breakable storefront glass (`LMB`, slide, or Segway shatters glass; zombies cannot break it). Climb a `13.0u` LED-lit grand staircase to the widened 2nd floor, shoot down onto 1F zombies to verify the **`+15%` High-Ground bonus** tagging floating damage numbers with a gold **`▲`** chevron, fight 2F zombies, and hop a `0.92u` 2F railing to verify fair capped fall damage (~`30 HP` max) and `~1/3` chasing zombies tumbling and SPLATting on Floor 1.
- [ ] **Airtight Containment & Enriched Exterior Parking-Lot Panorama (Wave K):** Breach a full-width `34u` exterior glass door (`[F]`) and look outside onto the enriched parking lot — confirm **`>= 12` sculpted cartoon 90s cars, station wagons & mall security cruisers** (grounded cleanly on asphalt with zero floating wheels!), painted yellow parking-stall stripes & concrete curbs, biome-matched tall dual-arm light poles, and distant rounded perimeter tree silhouettes. Walk directly toward the open glass threshold to confirm zombies walk in freely while **100% airtight containment keeps P1 (and P2) strictly inside the mall**. Breach all `4/4` exterior doors to verify the full-screen comic impact banner fires **only** at `4/4` (and zero banned slogan copy appears anywhere else).
- [ ] **Interactive Explosive Propane Grill Tanks & Playable Retro 90s Mall Jukebox (Wave K):**
  - [ ] **Explosive Propane Grill Tanks (`4–6`/stage):** Locate a glossy crimson-red sculpted propane tank (yellow `"FLAMMABLE"` caution ring + valve collar) tucked near a kitchen corner, loading alcove, or anchor service flank (confirm zero doorways blocked and zero Food Court loot spawned!). Shoot it past `35 HP` and verify the `0.35s` pressurized hiss + pulsing orange-white warning flash (`propaneHiss`), followed by the **`7.5u` blast** (`160 * stageScale`, Riot Cop shield shatter, `0.22s` chain-reaction to any adjacent tank within `7.5u`, dark floor scorch ring, fiery embers, orange flash light, shake scaled by `shakeScale`, and fair capped `10 dmg` self-nudge `< 3.2u`).
  - [ ] **Playable Retro 90s Mall Jukebox (`1`/stage):** Find the arched neon-magenta/cyan retro jukebox in the Grand Court lounge. Press **`[F]` / `[X]`** within `3.6u` (and also shoot it once for a playful *record-scratch* blip!) to cycle all **4 procedural synth tracks** live (**`90s Mall Muzak`**, **`Black Friday Bassline`**, **`Flooded Synthwave`**, **`Backrooms Industrial`**), confirming floating `♪` musical-note bursts and a clean non-blocking `♪ JUKEBOX: ...` toast with zero HUD overlap and zero banned copy.
- [ ] **8-Survivor Signature Combat VFX (Wave K):** Spot-check survivor-specific combat VFX readability (clean, zero clutter):
  - [ ] **`Chef Buck`:** Golden cleaver-spark glint on heavy/crit hits.
  - [ ] **`Sgt. Slaw`:** Extra-crisp brass tactical shell arcs & olive muzzle glint.
  - [ ] **`Skater Tina`:** Subtle pastel-teal skate-wheel speed trail ribbons while sprinting/sliding.
  - [ ] **`Vex Sixer`:** Neon-magenta arcade glitch-spark aura when XP coins magnetize in.
  - [ ] **`Officer Paul`:** Gleaming alternating **flashing red-and-blue Mall Cop lightbar** mounted cleanly atop his starting Segway's handlebar stem!
  - [ ] **`Mop-Bucket Lou`:** Chunky **foamy cyan-white soapy splash ring** + bubble puffs bursting outward on every slide (`[SHIFT]`/`[B]`), visibly knocking & slipping nearby zombies!
  - [ ] **`Nyx`:** Crackling **violet-cyan electric crit shock-pulse ring** visibly arcing outward on critical kills!
  - [ ] **`Boomer Bob`:** Extra-chunky orange-gold **double shock-ring** on explosions and shattering shutters/glass!
- [ ] **4 Anchor Megastore Themes & Stage 1–4 Atmosphere:** Visit Anchor Megastores across layouts (`Sears-ish Megastore`, `Lawn & Garden`, `MEGA-BYTES` Retro Electronics, `APEX OUTDOOR` Sporting Lodge) confirming `>= 4.5u` aisles, `+0.025u` zero-Z-fighting floor inlays, and store cutaway. Advance through Stages 1–4 verifying scaling shutters (`360 / 560 / 820 / 1,150 HP`), Stage Transition Comic Title Cards, and living biome FX:
  - [ ] **Stage 1:** Golden skylight dust motes & fountain water ripples (+ sunlit daytime parking-lot light poles).
  - [ ] **Stage 2:** Winter snowfall & twinkling 2F holiday string garlands (+ smooth sculpted Grand Court Christmas tree + starry night sodium parking-lot lamps).
  - [ ] **Stage 3:** Ceiling water-drip ripples on flooded puddles & smooth hanging moss/vines (+ rain-slick moody parking-lot lamps).
  - [ ] **Stage 4:** Subtle (`<= 12%`) fluorescent ballast flicker, exposed red/yellow HVAC ductwork, caution bollards & sparking junction boxes (+ industrial exterior floodlights).

---

## 3. Four Iconic Sculpted Stage Bosses & Comic Boss Intro Splashes *(~2 min)*
Trigger the heavy steel **Stage Exit Door (`[F]`)** on each stage and verify the deep brass boss-horn cue, `1.6s` non-blocking **Comic Boss Intro Strip** (clean copy, never blocking modals), `~0.85s` ground attack telegraph danger rings, sculpted organic silhouette (zero blocky cubes or floating parts), and real-time shadows:
- [ ] **Stage 1 — `THE MALL MANAGER` (`"NO REFUNDS!"`):** Maroon blazer, white dress shirt, oversized golden tie & `"MANAGER"` name badge, spiky toupee, chrome-and-red bullhorn megaphone in right hand.
- [ ] **Stage 2 — `BLACK FRIDAY MEGA-SANTA` (`"DOORBUSTER!"`):** Crimson velvet Santa coat with fluffy white fur trim & black-and-gold buckled belt, pointed red-and-white Santa hat with pom-pom, sculpted white beard, bulging burlap gift sack over shoulder.
- [ ] **Stage 3 — `MAINTENANCE COLOSSUS` (`"CLEANUP ON ALL AISLES!"`):** Towering bright-yellow industrial hazmat jumpsuit with hazard stripes, respirator mask & headlamp hard-hat, rusted cylindrical boiler tank on back, massive red-handled pipe wrench.
- [ ] **Stage 4 — `THE SHIFT WARDEN` (`"OVERTIME FOREVER!"`):** Dark-charcoal armored executive security trenchcoat with gold epaulettes, rounded riot helmet with glowing amber tactical visor, crimson lanyard keycard, twin crackling electric-blue stun batons.
- [ ] **Victory & Run Log:** Defeating **The Shift Warden** triggers **Victory / Shift Complete**, animates the Mall Bucks count-up + Final Equipped Loadout Strip, unlocks the next `ShiftTier`, and records a pinned Polaroid card in Corkboard Tab #4 (`RUN LOG`).

---

## 4. Local 2-Player Couch Co-op *(~2 min)*
- [ ] **Drop-In Toggle & Solo Isolation:** In Solo mode, confirm NO `P2` HP bar and NO `P2` minimap arrow appear, and level-up drafts are **untimed**. Toggle **`2P CO-OP: ON`** in the Control Room (`[F2]` / button / Gamepad #2 `Start`/`A`) and confirm cyan-badged `P2` spawns beside `P1`, plus the compact cyan `P2` HP bar and cyan `P2` minimap arrow appear.
- [ ] **P2 Strict Support Role & Shared Loadout:** Move `P2` with Gamepad #2 (or keyboard fallback `IJKL` / `U` / `O` / `H`). Confirm `P2` auto-fires live duplicates of the shared `2/2` weapons & `4/4` items, collects coins/chests (opening drafts strictly for `P1`!), cannot exit open exterior doors, and cannot pick draft cards or Control Room menus.
- [ ] **`30s` Timed Co-op Draft:** Trigger a level-up or crate draft in 2P Co-op and verify the chunky **`30s` countdown bar** (turns amber `< 10s`, crimson `< 5s`) auto-picks for `P1` at `0s`.
- [ ] **Expensive Mall Bucks Revive & Leash:** Let one player drop to `0 HP` (kneeling **DOWNED** state with `[F] REVIVE — 💵 N`). Verify revive cost equals `120 + 60 × revives + 40 × (stage - 1)` deducted immediately from account Mall Bucks, reviving at `50%` Max HP + `2.5s` invulnerability + defib SFX. Confirm both players downed simultaneously ends the run, and verify the dynamic shared camera stays below `Floor2Y = 14.5u` on 1F with a `26u` soft leash.

---

## 5. Mall Cop Segways & No-Loot Food Courts *(~1.5 min)*
- [ ] **Mall Cop Segways:** Approach a parked Segway and press `[F]` to mount/dismount (confirm zero weapon/item slots used). Test weighty acceleration, thrilling straight-line speed, wide-arc gyro turning at top speed, pitch/bank lean, zombie/prop/glass ramming, and **hop/slide disabled while mounted**. Confirm battery drains only while mounted, never recharges when parked, and auto-dismounts into a dead husk at `0%` (and confirm Officer Paul's starting Segway mounts the flashing red/blue handlebar lightbar!).
- [ ] **No-Loot Food Courts & Non-Respawning Meals:** Visit both the 1F circular `FOOD_COURT_ROTUNDA` and 2F Food Court terrace. Confirm **strictly 0 chests, 0 shrines, and 0 Flash-Sale crates** (and zero loot from propane grill tanks!), chaotic 3D physics tables/chairs/garbage cans, and counter-top healing meals (`Mall Pretzel +25`, `Pizza Slice +35`, `Combo Tray +40`, `Burger +50`) that are **never wasted at full HP**. Eat several meals in Stage 1, advance to Stage 2, and confirm **eaten meals never respawn** (`FoodMealsRemaining` carries across stages). Shoot a concourse vending machine to confirm bouncing physics soda cans give **zero free healing**.

---

## 6. Three Mall Elites & Dynamic 90s PA Flash Sales *(~1.5 min)*
- [ ] **3 Sculpted Romero Mall Elites:** Verify each elite's counterplay and clean silhouettes:
  - [ ] **Shopping Cart Pusher:** `35%` frontal bullet mitigation, `0.7s` wheel-squeak telegraph + straight bowling lunge cleanly **vaultable with `[SPACE]` / `[A]`**, cart decouples on death.
  - [ ] **Food Court Fryer Brute:** Tanky aproned chef splashing `3.0u` temporary `5.5s` Sizzling Fryer Grease Pools (shrinks & vanishes cleanly, never permanent).
  - [ ] **Mall Cop Riot Zombie:** `±65°` `60%` frontal bullet mitigation vs. **`1.25×` flank/backstab crit**, permanent shield shatter below `40%` HP via Explosives/Flame/Melee/`Pistol +PP`, and instant shield shatter from nearby Propane Tank blasts!
- [ ] **90s PA Flash-Sale Events:** Listen for the 3-note PA chime, check the non-blocking `3.8s` comic PA banner (clean copy), gold countdown pill, and rim-clamped gold starburst minimap tag (confirming **no regular zombie dots** ever appear on the `172×172px` minimap!). Follow the `18u` golden spotlight to the `75% OFF` Register Crate (confirm it is **NOT** inside a Food Court), clear the ambush, and press `[F]`/`[H]`/`[X]` to claim a guaranteed `>= Good` draft + instant `+25..45 💵` Mall Bucks jackpot.

---

## 7. HackJobs & Signature VFX Payoffs *(~1.5 min)*
- [ ] **Caps, Gates & Slot Freeing:** Verify `2/2` weapon and `4/4` item slot-aware drafts, Draft Reroll (`[R]`) & Banish (`[B]`), exact cheeky rarity labels (`Common`, `Decent`, `Good`, `Nice`, **`Oh wow.`**), and Stage-4 forging gates (`Weapon Lv. 5+` & `Catalyst Lv. 3+`; `Guns Goro` `Lv. 5+` & `Lv. 4+`). Confirm `Weapon + Catalyst → ITEM` HackJobs (`HUNKY SUIT`, `NanoTech`, `GOD'S GIFT`, `Guns Goro`) free the base weapon slot and trigger the `2.2s` **HackJob Forge Starburst Ceremony**.
- [ ] **Signature Wave I HackJob VFX:** Spot-check forged HackJobs in live combat:
  - [ ] **Dragon's Breath Shotgun:** Golden-orange flame pellet cone with trailing cinders & floor scorch shimmer.
  - [ ] **Pistol +PP:** Oversized pulsing magma-orange plasma-fireballs trailing dark-smoke rings.
  - [ ] **Double Barrel Barrette:** Twin-alternating heavy brass-gold piercing rail tracer streaks + twin muzzle flashes.
  - [ ] **Metal of Honor:** Olive grenade arcs bursting into **spinning metallic silver shuriken stars** fanning outward.
  - [ ] **Horde Hoover:** Translucent swirling blue-and-orange **vortex suction ribbons** spiraling toward the nozzle.
  - [ ] **NanoTech:** Orbiting glowing cyan-teal **hexagonal energy shield segments** flaring bright on shock contact.
  - [ ] **GOD'S GIFT:** Cute sculpted **crawling pistol baby** in a red cap firing tiny white comic muzzle puffs.

---

## 8. Accessibility, Steam Deck UX & Procedural Audio *(~0.5 min)*
- [ ] Open `ESC` → `SETTINGS` mid-run and confirm immediate effect with zero restart:
  - [ ] **Screen Shake Slider (`0%`):** Completely eliminates camera shake on gunfire/explosions/propane blasts/boss stomps.
  - [ ] **Damage Numbers Toggle (`OFF`):** Hides world floating damage numbers cleanly.
  - [ ] **High-Contrast Telegraphs (`ON`):** Recolors Boss rings, Fryer Brute windup/grease outlines, Cart Pusher lunge lanes, and downed Co-op rings to Electric Cyan (`#00F5FF`) + Canary Yellow (`#FFEE00`).
  - [ ] **Button Glyphs (`XBOX / DECK` vs. `KB+MOUSE`):** Instantly swaps `[F]→[X]`, `[SPACE]→[A]`, `[SHIFT]→[B]`, `[R]→[Y]`, `[E]→[LB]` across prompts and modals.
  - [ ] **4-Biome Procedural Music (`M`) & Jukebox:** Toggles cleanly across Stages 1–4 with distinct biome motifs, switches live via the Grand Court Jukebox, and uses zero external audio files.

---

## 9. Unity 6 URP Editor & 12-Check Automated Sanity Test Suite *(~1 min)*
- [ ] **Clean Import & Compilation:** Open the repository in **Unity `6000.0.28f1`** (URP) and confirm **zero compiler errors** and zero `System.Random` / `UnityEngine.Random` ambiguities.
- [ ] **Zero-Setup Play Mode:** Click **`Let Them Eat > Create Playable MainMall Scene`**, press **Play**, and confirm the Control Room, shaders (`MallSkyboxURP`, `RealisticMallFloorURP`, `ToonMallURP`), sculpted rigs, and HUD initialize cleanly.
- [ ] **12-Check Automated Balance & Rule Sanity Suite (`Assets/Editor/BalanceSanityTests.cs`):** Click **`Let Them Eat > Run Balance & Rule Sanity Suite`** (and optionally run EditMode tests in **Window → General → Test Runner**) and verify **ALL 12 checks pass**:
  1. Strict `9` Base Weapons & `9` HackJobs, `MaxWeaponSlots == 2`, `MaxItemSlots == 4`, `AR + Red Hat → GOD'S GIFT`, `HUNKY SUIT` sole passive HP regen item.
  2. Exact 5 cheeky rarities (`Common`, `Decent`, `Good`, `Nice`, `Oh wow.`) & Stage-4 HackJob level gates (`Lv. 5+` / `Lv. 3+`, `Guns Goro` `Lv. 5+` / `Lv. 4+`).
  3. Co-op revive cost formula (`120 + 60*revives + 40*(stage-1)`), `CoopChoiceTimerSec == 30f`, and scaling shutter HP (`360/560/820/1150`).
  4. Food Court zero-loot & finite non-respawning multi-stage meal budget invariants.
  5. Segway battery depletion & strict no-recharge invariant.
  6. Mall Elites directional combat math, active caps (`<= 12%`, `6..10`), and 4 iconic Stage Boss silhouettes.
  7. Dynamic PA Flash-Sale strict non-Food-Court placement invariant.
  8. Steam Accessibility & Steam Deck settings persistence round-trip (`ShakeScale`, `ShowDamageNumbers`, `HighContrastTelegraphs`, `InputGlyphMode`).
  9. Clean UI copy scan across `Assets/Scripts/` confirming zero banned menu/title/PA/Jukebox slogan leaks (strict 4/4 breach-only trigger).
  10. Exact 100% `ForwardLit` ↔ `ShadowCaster` `UnityPerMaterial` CBUFFER parity in both `RealisticMallFloorURP.shader` and `ToonMallURP.shader`.
  11. Wave J Kill-Combo milestones (`25/50/100/150/200+`) & tier thresholds (`5/15/35/70+`), `+15%` 2F High-Ground bonus, and all `9` base weapon audio profile coverage.
  12. **Wave K Sandbox & Exterior Invariants (`VerifyWaveKSandboxAndExterior` / `Test12_WaveKSandboxAndExterior`):** Propane tank blast tuning (`35f` HP trigger, `7.5f` radius, `160f` base damage, `0.22f` chain stagger, capped `10f` self-nudge), all `4` Jukebox tracks, all `8` Survivor Signature VFX hooks, and strict airtight exterior containment constants!
