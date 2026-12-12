# Handoff 036 — Wave K (`T-039`): Interactive Propane Tank Hazards, Playable 90s Mall Jukebox, Enriched Exterior Parking-Lot Panorama & 8-Survivor Signature VFX

[STATUS: DONE]

## Goal
Deepen tactile *Dead Rising × Zombieville 3D* mall sandbox delight, exterior world-building believability, and playable survivor personality across both WebGL2 and Unity 6:
1. **Interactive Explosive Propane Grill Tanks (`4–6` per stage)** for chaotic chain-reaction crowd control (pure combat hazard — zero Food Court loot!).
2. **Playable Retro 90s Mall Jukebox** in the main atrium/lounge that players can interact with (`[F]`/`[X]`) or shoot to cycle 4 mall synth groove tracks live!
3. **Enriched Exterior Daytime/Stage Parking-Lot Panorama** beyond all 4 full-width `34u` glass doors (sculpted cartoon 90s cars/SUVs/cruisers, painted yellow parking stripes, tall light poles, curbs, perimeter tree silhouettes) while preserving **100% airtight one-way player containment**!
4. **Distinct Signature Combat VFX for All 8 Playable Survivors** (including flashing red/blue Segway lightbar on `Officer Paul`, foamy cyan-white soapy slide splash on `Mop-Bucket Lou`, violet-cyan crit shock-pulses on `Nyx`, neon skate-wheel trails on `Skater Tina`, etc.).

---

## 1. Interactive Explosive Propane Grill Tanks (`4–6` per Stage)
- **Visual Silhouette (Sculpted Non-Blocky):** Chunky glossy crimson-red pressurized cylinder (`cylinderGeo` + dome shoulder cap + chrome valve collar + bright yellow `"FLAMMABLE"` caution ring) tucked safely near kitchen counter outer corners, loading alcoves, and anchor service flanks (`>= 4` per stage, strictly never blocking doorways or spawning loot in Food Courts!).
- **Tactile Combat Behavior:**
  - Takes damage from player bullets/flames/explosions (`35 HP` trigger threshold).
  - Once ruptured, emits a `0.35s` pressurized hiss + pulsing bright orange-white warning flash (`SFX.propaneHiss`), then **DETONATES**:
    - `7.5u` blast radius, `160 * stageScale` AoE damage (instantly shatters nearby Riot Cop shields & sends surrounding zombies flying/burning!).
    - Chain-reacts any other intact Propane Tank within `7.5u` (`0.22s` stagger)!
    - Leaves a dark scorch ring on the floor, bright transient `uFlashLight` orange flash, fiery rising embers, heavy screen trauma (respecting `shakeScale`!), and deep explosion boom (`SFX.explosion`).
    - Deals zero unfair one-shot to players (capped minor `10 dmg` self-nudge if standing right on top of it, `0 dmg` outside `3.2u`).

---

## 2. Playable Retro 90s Mall Jukebox (`1` per Stage)
- **Placement & Silhouette:** Chunky glossy arched 1990s retro mall jukebox (wood-grain & chrome side arches, glowing neon-magenta/cyan arched light tubes, warm illuminated song-selector window) positioned cleanly in the Grand Court promenade lounge (never blocking traffic!).
- **Interaction:**
  - Press `[F]` / `[X]` within `3.6u` (or shoot it once for a playful *record-scratch* blip!) to cycle through **4 distinct procedural 90s Mall Synth Tracks** live on demand:
    1. `0` — `90s Mall Muzak`
    2. `1` — `Black Friday Bassline`
    3. `2` — `Flooded Synthwave`
    4. `3` — `Backrooms Industrial`
  - Emits a tiny floating colorful musical-note burst (`♪`) and a crisp non-blocking mini toast (`♪ JUKEBOX: BLACK FRIDAY BASSLINE`) — strictly ZERO banned `"LET. THEM. EAT."` copy!

---

## 3. Enriched Exterior Parking-Lot Panorama (Strict One-Way Player Containment!)
User rule: *"There should be an outside daytime exterior that can be seen, but only zombies from outside getting into the mall. the player cannot exit through the doors even if they are open to the outside."*
- Beyond each of the 4 full-width `34u` exterior glass entrances (in the visible exterior zone outside the player-containment threshold):
  - **Chunky Sculpted Cartoon 90s Cars, Station Wagons & Mall Security Cruisers** (`>= 12` parked vehicles across the 4 lots: rounded lower body, beveled cabin roof, tinted windshields, 4 chunky rubber tires, headlights/taillights, bright 90s teal/red/yellow/cream/navy paint; zero Roblox blocks!).
  - **Painted Yellow Parking-Stall Stripes & Concrete Curbs** on the exterior asphalt deck.
  - **Tall Parking-Lot Light Poles** with dual-arm warm/cool lamps matching the Stage biome (sunlit daytime on Stage 1, glowing sodium lamps under starry night on Stage 2, rain-slick moody lamps on Stage 3, industrial floodlights on Stage 4!).
  - **Distant Rounded Perimeter Tree Silhouettes** framing the outer parking lot edge so looking out any of the 4 exterior doors feels like a real sprawling suburban 90s shopping center!
- **Airtight Containment Guarantee:** `clampInsideMall` / player boundary walls remain **100% airtight** — even when all 4 exterior doors are wide open, neither P1 nor P2 can EVER step past the glass threshold into the parking lot (`exteriorContainmentIntact === true`).

---

## 4. Distinct Signature VFX for All 8 Playable Survivors
Make each playable survivor visibly unmistakable during combat (zero clutter, crisp *Zombieville 3D × Minigore* readability):
1. **`Chef Buck`** (`chef_buck`): warm golden cleaver-spark glint on heavy/crit hits.
2. **`Sgt. Slaw`** (`sgt_slaw`): extra-crisp brass tactical shell arcs & olive muzzle glint.
3. **`Skater Tina`** (`skater_tina`): subtle pastel-teal **skate-wheel speed trail ribbons** behind her sneakers while sprinting/sliding!
4. **`Vex Sixer`** (`vex_sixer`): neon-magenta **arcade glitch-spark aura** whenever XP coins magnetize in!
5. **`Officer Paul`** (`officer_paul`): gleaming **alternating flashing red-and-blue Mall Cop lightbar** mounted cleanly atop his starting Segway's handlebar stem!
6. **`Mop-Bucket Lou`** (`janitor_lou`): chunky **foamy cyan-white soapy splash ring** + bubble puffs bursting outward on every slide (`[SHIFT]`/`[B]`), visibly knocking & slipping nearby zombies!
7. **`Nyx`** (`nyx_goth`): crackling **violet-cyan electric crit shock-pulse ring** visibly arcing outward around her on critical kills!
8. **`Boomer Bob`** (`boomer_bob`): extra-chunky orange-gold **double shock-ring** on explosions and shattering shutters/glass!

---

## 5. Debug & Automated Verification Hooks
### WebGL2 (`window.__LTE_DEBUG__`):
- `getSandboxAndExteriorState()` → `{ propaneTanksTotal, propaneTanksIntact, propaneDetonations, jukeboxTrackIndex, jukeboxTrackName, exteriorCarsCount, exteriorLightPolesCount, exteriorContainmentIntact: true, survivorVfxCatalog: 8, activeSurvivorVfxId }`
- `detonateNearestPropaneTank()` — triggers the nearest intact propane tank (after framing P1 cleanly at safe viewing range) so Playwright can verify hiss -> detonation AoE, scorch mark, and intact count decrement!
- `cycleJukeboxTrack()` — cycles the Mall Jukebox track and returns `{ trackIndex, trackName }`.
- `teleportToExteriorDoorView(doorIdx = 0)` — opens exterior door `doorIdx` (keeps `< 4` doors open unless testing breach) and positions P1 inside looking directly out through the wide `34u` glass threshold at the enriched daytime parking lot + attempts an outward step to prove airtight containment!

### Unity 6 (`Assets/Scripts/**` + `Assets/Editor/BalanceSanityTests.cs`):
- `Data/GameData.cs`: `SandboxAndExteriorDebugState`.
- `Mall/MallGenerator.cs` & `Mall/MallAtmosphereController.cs`: sculpted red Propane Grill Tanks (`4–6` per stage w/ hiss + `7.5f` chain-reaction detonation + scorch mark + Riot Cop shield shatter), Retro 90s Mall Jukebox (interact/shoot to cycle 4 procedural tracks in `AudioSynth.cs`), and enriched Exterior Parking-Lot Panorama (`>= 12` sculpted cartoon 90s cars/cruisers, yellow parking stripes, tall dual-arm light poles, curbs, perimeter trees — 100% preserving airtight player containment!).
- `Player/PlayerController.cs` & `Vehicles/SegwayManager.cs` & `Combat/WeaponSystem.cs`: 8-Survivor signature VFX parity (incl. flashing red/blue Segway lightbar for `Officer Paul`, foamy soapy slide splash for `Mop-Bucket Lou`, violet-cyan crit shock-ring for `Nyx`, skate trail for `Skater Tina`, etc.).
- `Core/GameManager.cs`: `DebugGetSandboxAndExteriorState()`, `DebugDetonateNearestPropaneTank()`, `DebugCycleJukeboxTrack()`.
- `Assets/Editor/BalanceSanityTests.cs`: Check #12 (`VerifyWaveKSandboxAndExterior` + `Test12_WaveKSandboxAndExterior`) verifying propane blast tuning, 4 Jukebox tracks, 8 survivor VFX coverage, and strict exterior containment constants!

---

## 6. Worker Ownership & Invariants
- `sb36-web`: `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/let_them_eat_3d.html` + byte-identical `/home/antigravity/LetThemEat/WebPrototype/index.html`.
- `sb36-unity`: `/home/antigravity/LetThemEat/Assets/Scripts/**` + `/home/antigravity/LetThemEat/Assets/Editor/BalanceSanityTests.cs` (zero shader/HTML/doc edits).
- `sb36-docs`: `README.md`, `AGENT_COMMS/PLAYTEST_CHECKLIST.md`, `DESIGN_NOTES.md`, `AGENTS.md`, `TASKS.md`, `META_PROGRESSION.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md`, `AGENT_COMMS/HANDOFFS/036-propane-jukebox-exterior-survivor-vfx.md`.
- `sb36-verifier`: Master Playwright WebGL2 QA Suite (220+ assertions across Waves A–K, `0` external CDNs, `DOMContentLoaded < 2500ms`, `gl.getError() === 0`, `runBalanceSimulation().passed === true`) + **4 live `1280×720` Playwright PNGs inspected via `view_file`** (Exterior Daytime Parking-Lot Panorama through open `34u` glass door showing sculpted 90s cars, yellow stripes, light poles & perimeter trees; Live Propane Tank Explosion & Scorch Blast; Retro 90s Mall Jukebox glowing in Grand Court w/ `♪ JUKEBOX` toast; Officer Paul riding Segway w/ flashing red-blue lightbar + Mop-Bucket Lou / Nyx signature VFX), Unity 6 & `BalanceSanityTests.cs` static audit + URP Shader CBUFFER parity, docs check, commit & push to `origin/main`.
