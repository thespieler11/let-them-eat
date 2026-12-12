# Handoff 034 — Wave I (`T-037` + `T-004`): 4 Iconic Sculpted Stage Bosses, HackJob Projectile VFX Polish, Unity 6 Sanity Test Suite & Steam Release Kit

[STATUS: DONE]

## Goal
Elevate boss encounters, HackJob visual payoffs, and Unity 6 Steam release readiness across both runtimes:
1. **4 Iconic Sculpted Stage Bosses + Non-Blocking Comic Boss Intro Splashes** (replacing generic scaled zombies with bespoke *Zombieville 3D × Minigore* set-piece mall bosses + deep brass boss-horn cue).
2. **Signature HackJob Projectile & Companion VFX Polish** so every hard-earned Stage-4 HackJob looks and feels undeniably special on screen.
3. **Unity 6 Automated Balance, Rule & Shader Sanity Suite (`Assets/Editor/BalanceSanityTests.cs`, completing `BOARD.md` `T-004`)** runnable from both Unity Test Runner and `[MenuItem("Let Them Eat/Run Balance & Rule Sanity Suite")]`.
4. **Steam Launch Package Docs**: comprehensive `README.md` + practical human `AGENT_COMMS/PLAYTEST_CHECKLIST.md`.

---

## 1. Four Iconic Sculpted Stage Boss Silhouettes & Comic Intro Splash
Each of the 4 stages' Exit-Door Stage Bosses gets a dedicated sculpted organic silhouette (zero Roblox cubes, clean `Ry * Rz * Rx` Euler orientation, real-time shadows, reactive blood & hit-flash) plus a punchy **`1.6s` non-blocking Comic Boss Intro Strip** + deep brass synth cue (`SFX.bossHorn` / `AudioSynth.PlayBossHorn`):

1. **Stage 1 — `THE MALL MANAGER` (`"NO REFUNDS!"`)**
   - **Visuals:** Broad-shouldered chunky maroon blazer + white dress shirt, oversized golden tie & gleaming `"MANAGER"` name badge, spiky sculpted toupee/comb-over hair, and a chunky **chrome-and-red bullhorn megaphone** gripped in right hand!
2. **Stage 2 — `BLACK FRIDAY MEGA-SANTA` (`"DOORBUSTER!"`)**
   - **Visuals:** Huge jolly-terrifying crimson velvet Santa coat with fluffy sculpted white fur trim & wide black-and-gold buckled belt, plush red-and-white pointed Santa hat with pom-pom, big fluffy sculpted white beard, and a bulging **burlap bargain-bin gift sack** slung over one shoulder!
3. **Stage 3 — `MAINTENANCE COLOSSUS` (`"CLEANUP ON ALL AISLES!"`)**
   - **Visuals:** Towering bright-yellow chunky industrial hazmat/raincoat jumpsuit with dark hazard stripes, round breathing respirator mask & dome hard-hat with amber headlamp, a **rusted cylindrical boiler tank** strapped to its back, and a massive **chunky red-handled pipe wrench** held aloft!
4. **Stage 4 — `THE SHIFT WARDEN` (`"OVERTIME FOREVER!"`)**
   - **Visuals:** Imposing dark-charcoal armored executive security trenchcoat with gold epaulettes, rounded riot helmet with glowing amber tactical visor, glowing crimson lanyard keycard on chest, and **twin crackling electric-blue stun batons** in both hands!

**Comic Boss Intro Splash (`1.6s`, non-blocking, z-index safely below modals):**
- Tilted thick-ink comic title ribbon across upper-middle screen (`⚠️ STAGE N BOSS` · **`THE MALL MANAGER`** · *`"NO REFUNDS!"`*) — strictly NEVER uses `"LET. THEM. EAT."` or any banned copy!

---

## 2. Signature HackJob Projectile & Companion VFX Polish
Make every earned HackJob pop unmistakably in live combat (without hurting frame budget or adding clutter):
- **Dragon's Breath Shotgun:** Bright golden-orange flame pellet cone with glowing trailing cinder sparks & brief floor scorch shimmer.
- **Pistol +PP:** Oversized pulsing magma-orange plasma-fireballs trailing tiny rising dark-smoke rings.
- **Double Barrel Barrette:** Crisp twin-alternating heavy brass-gold piercing rail tracer streaks with bright muzzle twin-flashes.
- **Metal of Honor:** Chunky olive-green grenade arcs bursting into **spinning metallic silver shuriken stars** fanning outward with crisp metallic glints!
- **Horde Hoover:** Translucent swirling blue-and-orange **vortex suction ribbons** spiraling inward toward the nozzle while roasting pulled zombies.
- **NanoTech:** Orbiting glowing cyan-teal **hexagonal energy shield segments** rotating gently around the player and flaring bright electric-cyan on contact shock!
- **GOD'S GIFT:** Extra-cute chunky sculpted **crawling pistol baby** wearing a vivid red cap (`Red Hat`), chubby animated crawling arms/legs, tiny oversized chunky silver pistol, and tiny white comic muzzle puffs!

---

## 3. Unity 6 Automated Sanity Test Suite (`Assets/Editor/BalanceSanityTests.cs`, `T-004`)
Because the project uses default `Assembly-CSharp` / `Assembly-CSharp-Editor` (no `.asmdef`), write `Assets/Editor/BalanceSanityTests.cs` wrapped cleanly in `#if UNITY_EDITOR` so it works out-of-the-box in Unity 6 **both** via `[MenuItem("Let Them Eat/Run Balance & Rule Sanity Suite")]` (zero extra package dependency!) AND conditionally under `#if UNITY_INCLUDE_TESTS` (`NUnit.Framework` `[Test]` attributes for Unity Test Runner)!
Verify programmatically:
1. **Weapon & HackJob Roster:** Strictly `9` base weapons and `9` HackJobs; `MaxWeapons == 2`, `MaxItems == 4`; `AR + Red Hat -> GOD'S GIFT` (no Bible); `Hunky Suit` is the sole passive HP regen item.
2. **Rarity & Stage-4 HackJob Gates:** Exact 5 cheeky rarities (`Common`, `Decent`, `Good`, `Nice`, `Oh wow.`); Weapon `Lv.5+` & Catalyst `Lv.3+` (`Guns Goro` `Lv.5+` & `Lv.4+`).
3. **Co-op & Economy Formulas:** `ComputeReviveCost(revives, stage) == 120 + 60*revives + 40*(stage-1)`; `CoopChoiceTimerSec == 30f`; shutter HP scaling (`360/560/820/1150`); Food Court zero-loot & finite non-respawning meal invariant.
4. **Clean UI Copy Invariant:** Scans `Assets/Scripts/` to ensure `"LET. THEM. EAT."` appears ONLY in the 4/4 exterior breach trigger (`"LET. THEM. EAT. LEEEEEADDDDD"`) and never in menus/titles/PA banners.
5. **URP Shader CBUFFER Parity Check:** Parses `Assets/Shaders/RealisticMallFloorURP.shader` and `Assets/Shaders/ToonMallURP.shader` to verify `ForwardLit` and `ShadowCaster` `UnityPerMaterial` CBUFFER blocks match 100% verbatim!

---

## 4. Steam Launch Kit Docs (`README.md` + `AGENT_COMMS/PLAYTEST_CHECKLIST.md`)
- **`README.md`** (project root `/home/antigravity/LetThemEat/README.md`): Polished Steam-indie project README covering game vision (*Zombieville 3D × Minigore × Dead Rising*), full feature highlights (9 Base Weapons + 9 HackJobs, 8 Survivors, 4 Mall Biomes & 4 Anchor Megastores, 4 Iconic Stage Bosses, 3 Romero Mall Elites, Dynamic 90s PA Flash Sales, Mall Cop Segways, Local 2P Couch Co-op, Control Room Lobby w/ Live 4-Cam CCTV & 4-Tab Corkboard Codex, Accessibility & Steam Deck support), quick-start instructions for **Instant Offline WebGL2 Prototype (`WebPrototype/index.html`)** and **Unity 6 URP Editor**, complete Controls table (Solo KB+M / Gamepad / Steam Deck + Local 2P Co-op), and repository map.
- **`AGENT_COMMS/PLAYTEST_CHECKLIST.md`**: Structured 15-minute human playtest verification checklist covering Control Room Lobby, Solo Run (Stages 1–4), Local 2P Couch Co-op, Segway & Food Court rules, Mall Elites & PA Flash Sales, HackJob forging, and Unity 6 Editor import/Test Runner checks.

---

## 5. Debug & Automated Verification Hooks
### WebGL2 (`window.__LTE_DEBUG__`):
- `getBossAndVfxState()` → `{ bossVariants: 4, activeBossName, activeBossTagline, bossIntroVisible, hackjobVfxCatalog: 7 }`
- `spawnStageBossForInspection(stageIdx)` (`1..4`, rebuilds/switches stage biome and spawns that stage's sculpted Boss `9u` ahead of P1 + shows the Comic Boss Intro Strip so Playwright can verify & screenshot all 4 iconic Stage Bosses!).

### Unity 6 (`Core/GameManager.cs`, `Data/GameData.cs`, `Horde/ZombieController.cs`, `UI/GameHUD.cs`, `Core/AudioSynth.cs`, `Assets/Editor/BalanceSanityTests.cs`):
- Distinct sculpted Stage 1–4 Boss models in `ZombieController.cs` (Mall Manager megaphone/tie/badge, Black Friday Mega-Santa velvet coat/beard/hat/sack, Maintenance Colossus yellow hazmat/boiler tank/pipe wrench, Shift Warden trenchcoat/amber visor/twin stun-batons) + `BossIntroTagline` + `AudioSynth.PlayBossHorn()` + `GameHUD` Comic Boss Intro Strip + `DebugGetBossAndVfxState()` / `DebugSpawnStageBossForInspection(int stageIdx)`.

---

## 6. Worker Ownership & Invariants
- `rc34-web`: `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/let_them_eat_3d.html` + byte-identical `/home/antigravity/LetThemEat/WebPrototype/index.html`.
- `rc34-unity`: `/home/antigravity/LetThemEat/Assets/Scripts/**` + `/home/antigravity/LetThemEat/Assets/Editor/BalanceSanityTests.cs` (do NOT touch shaders or HTML).
- `rc34-docs`: `README.md`, `AGENT_COMMS/PLAYTEST_CHECKLIST.md`, `DESIGN_NOTES.md`, `AGENTS.md`, `TASKS.md`, `META_PROGRESSION.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md`, `AGENT_COMMS/HANDOFFS/034-boss-silhouettes-and-steam-release-qa.md`.
- `rc34-verifier`: Full Master RC Regression Suite (120+ WebGL2 Playwright assertions across EVERY shipped wave A–I, `0` external CDNs, `DOMContentLoaded < 2.5s`, `gl.getError() === 0`, `runBalanceSimulation().passed === true`) + **5 live `1280×720` Playwright PNGs inspected via `view_file`** (all 4 sculpted Stage Bosses + Comic Boss Intro Strip + HackJob VFX showcase), Unity 6 C# & `Assets/Editor/BalanceSanityTests.cs` static audit + live Python CBUFFER parity check, docs audit, commit & push to `origin/main`.
