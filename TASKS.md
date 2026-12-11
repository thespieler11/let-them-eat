# TASKS.md — *Let. Them. Eat.* Steam Launch Roadmap

> *"They want brains. Serve 'em lead."*
> Tickable milestone tracker taking **Let. Them. Eat.** from playable prototype to a polished **Steam** release (Windows + Steam Deck).

### How to Use This Roadmap
1. **Pick one unchecked `[ ]` item** at a time (starting at **M1**).
2. **Test it right away** in Unity 6 Play Mode (and `WebPrototype/index.html` when core gameplay changes).
3. **Commit to Git** once verified, then tick `[x]`!
4. **Protect scope:** Have a wild new idea not listed here? Park it in `DESIGN_NOTES.md` or `AGENT_COMMS/BOARD.md` first and check before expanding the active milestone.

---

## Completed — Foundation & Core Loop

- [x] **Sprawling 2-Story Procedural Megamall (`MallGenerator.cs` + `MallNavGrid.cs`):** Seeded Woodfield/MOA-scale layout (`MallScaleConfig`: `HalfExtent = 118` [236×236 footprint], `FLOOR2_Y = 8.8`, `wellHalf = 18.0`, `mezOuter = 31.0`, `wingHalfW = 12.0`; `MallNavGrid` `2.2–2.5u` cells; scaled minimap/radar) with Floor 1 Grand Court, 4 grand concourse wings, proportionally scaled enterable inline stores, Floor 2 wrap-around mezzanine balcony, **4 zero-occlusion criss-cross sloped escalators** along the outer atrium edges (`0 → 8.8`, dynamically hidden/faded whenever intersecting the camera→player sightline), 2 SEARS-style Anchor Department Stores with Risk Shrines, and the pinned West-wing `"EMPLOYEES ONLY"` Backrooms teaser door.
- [x] **Realistic Glossy Mall × Stylized Arcade Visuals:** Glossy porcelain/terrazzo floor shader (`RealisticMallFloorURP.shader`) with recessed grout seams & `6000K` ceiling-strip reflections, unique `WarmWhite` (`~2900K`) vs. `BrightWhite` (`~6000K`) per-store interior point lights spilling onto concourse tiles, evening twilight slate exterior (`#334057`), and **Megabonk × Zombieville 3D** stylized characters & hordes (`ToonMallURP.shader`) synced across Unity 6 URP and `WebPrototype/index.html`.
- [x] **Dynamic Below-2F Camera, Dual Control Styles (`AUTO AIM` & `MANUAL TWIN-STICK`), Gamepad Support, No-Ammo Rule & Grounded Mild Hop:** Damped **Dynamic Below-2F Camera** (`CAMERA_CONFIG` / `CameraConfig` — tracks strictly below `FLOOR2_Y - 1.1` [`~6.2–7.7u`, `26°–34°`, `13–16u`] on Floor 1 under/near 2F overhangs, wings, and stores, glides higher [`~10.0–12.5u`] in the open Grand Court atrium, elevates above 2F [`FLOOR2_Y + 8.5–11.5u`] upstairs, with exponential damping, velocity lead-ahead, Segway zoom-out, wall pullback, zero-occlusion escalator/2F sightline culling, and `Q`/`E`, Right-Mouse drag, `LB`/`RB` yaw), strict **No-Ammo Invariant** (unlimited ammo for every weapon — fire-rate/cooldown only; `'GUNS & AMMO'` store sign is pure decoration), two persisted control styles (**`AUTO AIM`** default `180°` forward cone closest-first with floor cone/target indicator & manual trigger override; **`MANUAL TWIN-STICK`** independent 360° `RS`/Mouse aim with `RT`/`LMB`/Arrow fire and optional **Auto-Fire** toggle defaulting to `OFF`), live toggles (**`T`** / **`Back`** for Auto↔Manual, **`Y`** / gamepad **`Y`** for Manual Auto-Fire, also selectable on Character Select & Pause menus with brief switch toast and `localStorage` `lte_controls_v1` / `PlayerPrefs` persistence), standard Gamepad mapping (`LS` move, `RS` aim, `RT` fire, `A` hop, `B` slide, `X` interact `[F]`, `Y` auto-fire, `LB`/`RB` camera yaw, `Back` mode toggle, `Start` pause), crisp **Mild Grounded Hop** (`Space`/`A`) with capped `24–32 HP` 2F fall damage from `8.8u`, and slope-boosted escalator sliding (`Shift`/`Ctrl`/`B`).
- [x] **GPU-Instanced George A. Romero Horde & Minibosses (`HordeManager.cs`):** 1,000+ GPU-instanced slow, shambling **Romero zombies** (`ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`, `1.4–3.1 u/s` across Shamblers `1.8–2.3`, Lurchers `2.5–3.1`, Brutes `1.4–1.8`, Small `2.2–2.7`, Minibosses `1.9–2.6` — NO fast sprinters, heavier shambling lurch gait, `~+20%` active horde cap & zone-aware spawning) with 1F flow-field pathfinding, 2F escalator pursuit, Anchor Risk Shrine 24-zombie elite ambushes, and 3 distinct minibosses dropping Golden Supply Crates.
- [x] **4 Playable Survivors, 9 Base Weapons, All 9 HackJob Evolutions & Small Stackable Pickups:**
  - *Chef Buck* (`Shotgun`), *Sgt. Slaw* (`AR`), *Vex 'Sixer'* (`Pistol`), and *Skater Tina* (`Brass Knuckles`) with unique passives.
  - 9 base weapons (`Shotgun`, `Pistol`, `Brass Knuckles`, `Sniper`, `AR`, `SMG`, `Grenade Launcher`, `Flame Thrower`, `Chastity Belt`) + 9 catalyst items (`Silver Spraypaint`, `Gunpowder`, `Extra Finger`, `Red Hat`, `Bong`, `Blackwater Contract`, `Vacuum`, `Bed Bugs`, `Guns Trikimbo`) + 6 utility items.
  - All **9 HackJobs** starting at `Lv. 1`: **5 `Weapon + Catalyst → WEAPON`** (*Dragon's Breath Shotgun*, *Pistol +PP*, *Double Barrel Barrette*, *Metal of Honor*, *Horde Hoover* — catalyst consumed) and **4 `Weapon + Catalyst → ITEM`** (*HUNKY SUIT* [slow HP regen exception + armor], *NanoTech* [shield + thorns], *GOD'S GIFT* [`AR + Red Hat`, cartoon diaper baby companion w/ pistol + lucky extra babies up to ~4], and 4-arm **`Guns Goro`** via `Brass Knuckles` weapon `Lv. 3+` + `Guns Trikimbo` item `Lv. 3+` — consumes both weapon & catalyst, freeing the weapon slot), plus visible dual-wielding Right/Left 3D hands & canonical comedy icons (Silver Spraypaint + brown paper bag, crude MW2 Xbox 360 box, 4-arm Goro torso).
  - Slot-free **Small Stackable Pickups ("Snacks & Trinkets")** from Store Chests only (unlimited HUD stacks + mild passives), while XP level-ups still pick weapons/items and Minibosses still drop 3-choice crates.
- [x] **Permanent `2/2` Weapon & `4/4` Item Caps + Cheeky Rarities:** Slot-aware chests & level-up drafts, levelable equipped items, HackJob slot-freeing loop, and cheeky 5-tier rarities (`Common`, `Decent`, `Good`, `Nice`, **`Oh wow.`**).
- [x] **4 Double Glass Mall Doors & Escalating Breach Spawners:** Dead-end tinted double glass doors with 12–16 visibly banging exterior zombies, `[F]` breach interaction, permanent Active Breach Spawners (`0/4`→`4/4`), scaling horde intensity (`+45%` spawn rate / `+95` cap), and escalating rewards (`+25%` XP / `+15%` Luck + Breach Supply Crate).
- [x] **Gated High-Value Gun Stores & Destructible Security Shutters (NOT Charge Shrines):** 2–3 gated inline shops (`GUNS & AMMO`, `PAWN & FIREARMS`, `SURPLUS ARMORY`) sealed behind destructible `360 HP` steel shutters guarding **3× Supply Chest jackpots**, with twin-stick shooting breach, spark/clang VFX & SFX, live Shutter HP Bar, and amber Mall Radar indicators.
- [x] **Dedicated No-Loot Food Courts & Finite Healing:** 2 dedicated Food Courts (`1F` & `2F`) with strictly **zero chests/shrines**, 4–5 finite one-time food pickups each (*Mall Pretzel* `+25`, *Pizza Slice* `+35`, *Combo Tray* `+40`, *Food Court Burger* `+50` — never wasted at full HP, gone permanently once eaten, green Mall Radar dots, chomp SFX), and **zero passive HP regen** / food-only primary healing (with the sole deliberate user-approved **`HUNKY SUIT`** slow-regen exception; still zero lifesteal) across Unity 6 & `WebPrototype/index.html`.
- [x] **Mall Cop Segways (`Assets/Scripts/Vehicles/SegwayManager.cs` & `WebPrototype/index.html`):** Temporary rideable **world vehicles** (never take a `2/2` weapon or `4/4` item slot) with `[F]` mount/dismount & park-anywhere persistence, per-Segway finite battery draining **only while riding** (`never recharges`; `0%` auto-dismounts into a permanent dead husk), `×1.85` speed + zombie ramming knockback/small damage, **hop & slide disabled while mounted**, procedural spawning (`~10–12`/run across wings, Grand Court, Anchor entrances & 2F escalator tops + rare non-food-court chest spawn; never inside gated stores or Food Courts), mall-cop toon visuals (beacon, `"SECURITY"` sticker, 4-bar LED), mounted HUD battery bar + nearby `%` labels + radar dots, and synth SFX.
- [x] **Chunky Minimal Cartoon UI Overhaul (`Assets/Scripts/UI/GameHUD.cs` & `WebPrototype/index.html`, `T-018`):** Replaced translucent glassmorphic / AI-SaaS panels with thick comic-arcade styling (`4px` `#14121d` ink borders, hard `0 5px 0 #14121d` drop-shadows, tactile press-down buttons, saturated arcade palette, bold offline rounded typography with zero `backdrop-blur` or external font CDNs, and Unity IMGUI helpers `DrawChunkyBox`/`DrawChunkyBar`/`DrawChunkyButton`/`DrawOutlinedLabel`); stripped the active gameplay HUD down to Top-Left vitals/XP (+ contextual NanoTech shield & Segway battery), Top-Right `MM:SS · ☠ N` pill + compact headerless chunky minimap, Bottom-Left 2W/4I icon sockets (+ contextual Small Pickups `×N` strip), and contextual-only Boss HP bar / `[F]` interact sticker / `1.8s` toast; enforced clean punchy UI copy (no `"LET. THEM. EAT."` slogans, `"Serve 'em lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or food puns in menus/HUD/game-over), added the dramatic full-screen **`LET. THEM. EAT. LEEEEEADDDDD`** comic impact banner (`~3.5s` + screen shake + stinger) exclusively when all 4/4 exterior glass doors are breached, moved the compact 2-line controls cheat-sheet off the HUD into the Pause menu (`ESC`), and cleaned up Title / Character Select, 3-choice Draft cards, and Game Over (`OVERRUN!` / `GAME OVER`) overlays (`AGENT_COMMS/HANDOFFS/015-chunky-minimal-cartoon-ui.md`).
- [x] **Team & AI Workflow Setup:** Grok Bot GitHub collaboration (`AGENT_COMMS/PROTOCOL.md`, `BOARD.md`, handoff memos, GitHub issue/PR templates), **Context7 MCP** up-to-date docs workflow, `.agents/rules/let-them-eat-rules.md`, and this Steam roadmap.

---

## Next Milestones Toward Steam Release

### M1: Local Unity 6 Editor First Playtest & Prefab/Scene Polish
*Goal: Confirm a clean, silky-smooth playable build inside the real Unity 6 Editor with tuned URP lighting.*
- [ ] Open the repo in **Unity `6000.0.28f1`** and verify zero compiler errors or console warnings (confirm `UnityEngine.Random` / URP 17 shader compilation).
- [ ] Run **`Let Them Eat > Create Playable MainMall Scene`**, playtest from start to game-over, and save a clean **`Assets/Scenes/MainMall.unity`** (while keeping zero-setup `GameBootstrap.cs` working standalone).
- [ ] Tune **URP Pipeline Asset & Lighting**: verify `Additional Lights` per-object limit (so per-store `WarmWhite`/`BrightWhite` point lights never flicker/pop), shadow cascades/distance, HDR + ACES tonemapping, and add **Reflection Probes** so glossy porcelain/terrazzo tiles catch rich atrium highlights.
- [ ] Run a full mechanics smoke test in Unity 6 (1F↔2F escalators, twin-stick mouse & arrow aim, `[F]` Double Glass Door breaches, `360 HP` gun store shutters, Anchor Risk Shrines, Food Court finite meals, Weapon & Item HackJobs including `Guns Trikimbo` & `Guns Goro`) and log feel/balance tweaks.

### M2: Full Gamepad / Controller Twin-Stick Support
*Goal: Make the game feel native on Xbox, PlayStation, and Steam Deck controllers from boot to game-over.*
- [ ] Configure **Unity Input System** (`com.unity.inputsystem`) Input Action Asset preserving the canonical mapping: `Move` (`LS` / `WASD`), `Aim` (`RS` / Mouse), `Fire` (`RT` > `0.3` / `LMB` / Arrow Keys), `Hop` (`A` / `Space`), `Slide` (`B` / `Shift`/`Ctrl`), `Interact` (`X` / `F` for Double Glass Doors & Segways), `ToggleAutoFire` (`Y` / `Y`), `ToggleAimMode` (`Back` / `T`), `CameraYaw` (`LB`/`RB` or `Q`/`E`), and `Pause` (`Start` / `Esc`).
- [ ] Tune twin-stick right-stick deadzone (`aimDeadzone = 0.25`), aim-reticle snap distance on active floor height (`1F`/`2F`), and `AUTO AIM` `180°` cone feel on gamepad.
- [ ] Make all menus, survivor select, and 3-card Chest / Level-Up / HackJob drafts 100% navigable via D-Pad/Left Stick + face buttons, with live dynamic **KBM ↔ Gamepad button prompts**.
- [ ] Validate **Steam Deck (`1280×800`)** controller ergonomics, text legibility, and default Steam Input layout.

### M3: Stylized 3D Asset & Animation Pass
*Goal: Upgrade procedural primitives into charming, readable Megabonk × Zombieville 3D low-poly art inside a richly detailed 90s megamall.*
- [ ] Replace capsule/cube survivor meshes with rigged low-poly **Megabonk × Zombieville 3D** models for all 4 survivors (*Chef Buck*, *Sgt. Slaw*, *Vex 'Sixer'*, *Skater Tina*), supporting Right-hand, Left-hand, 3rd gut-arm (`Guns Trikimbo`), and 4-arm (`Guns Goro`) weapon sockets + run/jump/slide animations.
- [ ] Create stylized low-poly zombie models (Standard Shopper, Mall Jogger, Mall Cop, plus 3 Minibosses) using `ToonMallURP.shader` with GPU-instanced animation (VAT / baked frame instancing) so 1,000+ zombies stay locked at 60+ FPS.
- [ ] Author distinct low-poly 3D weapon models for all **9 base weapons** and **5 evolved Weapon HackJobs** (plus visual gear/companion cues for the 4 Item HackJobs) so dual-wielding & 4-arm Goro loadouts look hilarious and immediately readable.
- [ ] Build the **90s Megamall Prop Kit**: concourse benches, atrium planters & Grand Court fountain centerpiece, inline store shelving, checkout counters & cash registers, Food Court tables/trays/food models, hanging neon storefront signs, and atrium skylight trusses.

### M4: Juice, Audio & VFX Pass
*Goal: Make every trigger pull, shutter breach, glass smash, and HackJob explosion feel irresistibly crunchy.*
- [ ] Upgrade `AudioSynth.cs` with layered real/hybrid **SFX** (distinct punchy audio for all 9 base weapons & 9 HackJobs, Double Glass Door shatter + mall alarm chime, `360 HP` steel shutter clang/ricochet/crash, zombie groans & hits, crunchy Food Court chomp, and `Oh wow.` / HackJob fanfare).
- [ ] Add **Combat Juice & VFX**: micro-hitstop on crits & HackJob kills, directional camera kick/shake (with intensity slider), floating damage & cheeky crit popups, brass shell casings, muzzle flash point-light bursts, glass shards, shutter welding sparks, and scorch/slime floor decals.
- [ ] Add an **Upbeat 90s Mall-Synth Combat Soundtrack**: adaptive layers that start breezy in the Grand Court and ramp up energy as `doorsBreached` climbs (`0/4`→`4/4`) or during Anchor Risk Shrine ambushes.

### M5: Meta-Progression & Unlocks
*Goal: Give players an addictive "one more run" loop between mall shifts.*
- [ ] Add persistent **Mall Bucks** (run currency earned from Minibosses, Anchor Risk Shrines, Gated Stores, and Breached Doors) plus a lightweight between-runs **Mall Directory Meta-Shop** (rerolls, banishes, cosmetic flair, modest starter perks — preserving tight zero-regen run tension).
- [ ] Add **Survivor Unlock Challenges** (start with *Chef Buck*; unlock *Sgt. Slaw*, *Vex 'Sixer'*, and *Skater Tina* via clear, fun in-run feats).
- [ ] Build an in-game **HackJob Codex / Recipe Book** screen showing discovered Weapons, Catalysts, Small Stackable Pickups, all **9 HackJob (5 Weapon + 4 Item)** silhouettes/recipes, and canonical comedy icons.
- [ ] Build an expanded **Post-Run Summary** (damage breakdown per weapon/arm, HackJobs forged, doors breached, meals eaten, run seed share) and local/Steam **Leaderboards**.

### M6: Stage Progression, Bosses & Secret Backrooms
*Goal: Deliver a complete, escalating roguelite arc with a memorable finale and a viral secret zone.*
- [ ] Design & implement **Multi-Stage Mall Progression**:
  - **Stage 1 — Opening Shift:** Classic 2-story megamall run with 2 Anchor Stores and escalating glass-door breaches.
  - **Stage 2 — Black Friday Escalation:** Expanded Anchor Store archetypes (see `AGENT_COMMS/BOARD.md` `T-002`: Lawn & Garden, Retro Electronics, Toy Kingdom, Sporting Goods Lodge) + new mall zombie variants (`T-005`: e.g., Segway Charger, Fryer Brute, Shopping Cart Stampede).
  - **Final Mall Boss:** Multi-phase Grand Court showdown (*The Regional Manager / Black Friday Juggernaut*) with telegraphed attacks that leverage 1F/2F escalators & cover.
- [ ] Build the pinned **Secret Backrooms Bonus Area** (`DESIGN_NOTES.md` §7 / `T-003`): unlock the locked West-wing `"EMPLOYEES ONLY"` yellow maintenance door, snap into buzzing 60Hz fluorescent damp-carpet service corridors with exclusive high-risk cursed loot (or a secret 10th Forbidden HackJob), and survive the escape back to the mall!

### M7: Steam Integration & Launch Prep
*Goal: Package, certify, and ship a rock-solid Steam Next Fest Demo and full Steam launch.*
- [ ] Integrate **Steamworks.NET**: AppID setup, auto-pause on Steam Overlay, **Steam Achievements** (first HackJob, `Guns Goro` 4-arm mastery, `4/4` Doors Breached, clean-plate Food Court, Backrooms survivor, Final Boss clear), and **Steam Cloud** save sync.
- [ ] Build a complete **Settings & Accessibility Menu**: resolution/windowed/VSync, URP graphics quality presets, Master/SFX/Music volume sliders, full KBM & Gamepad remapping, screen-shake slider, and colorblind-friendly rarity/radar options.
- [ ] Replace prototype IMGUI HUD (`GameHUD.cs`) with crisp **Unity UI Toolkit / uGUI** scalable across `16:9`, `16:10` (Steam Deck), and ultrawide resolutions.
- [ ] Ship & playtest a **Steam Next Fest Demo** build (Windows x64 + Linux/Proton smoke test), complete a **Steam Deck Verified** pass (locked 60 FPS, zero keyboard required, crisp 1280×800 UI), and finalize Steam Store page assets (capsules, screenshots, gameplay trailer).

---

## Priority Order (set by user, 2026-12-10)
1. **#1 — Game bones & map**: rock-solid core loop (run start → waves/XP/level-up → minibosses/crates → anchor-store shrines → win/lose → restart) and the procedural 2-story mall map (layout, navigation, stores, Grand Court, food courts, anchors, doors, escalators). Everything else waits on this.
   - **Progress (`T-017`, `HANDOFFS/014-mall-scale-camera-romero-zombies.md`):** Scaled the 2-story mall up (`HalfExtent = 118`, `FLOOR2_Y = 8.8`, `wellHalf = 18`, `mezOuter = 31`, `wingHalfW = 12`; proportional stores/anchors/food courts/props/Segways, `MallNavGrid` `2.2–2.5u` cells, scaled minimap, capped `24–32 HP` 2F fall damage), positioned zero-occlusion 2F escalators/stairs with dynamic sightline hiding/fading, shipped the damped **Dynamic Below-2F Camera** (`CAMERA_CONFIG` / `CameraConfig`), and tuned zombies to **George A. Romero slow shamblers** (`ROMERO_ZOMBIE_CONFIG` / `RomeroZombieConfig`, `1.4–3.1 u/s`, shambling gait, `+20%` zone-aware horde) across Unity 6 & `WebPrototype/index.html`.
2. Everything below is the **Idea Parking Lot** — captured, not yet scheduled:
   - Control styles (AUTO 180° cone / MANUAL twin-stick + Auto-Fire) — spec `HANDOFFS/013`; Unity in progress, web pending.
   - Mall Cop Segways — spec `HANDOFFS/012`; implemented, awaiting verification/push.
   - Secret Backrooms "EMPLOYEES ONLY" area (parked).
   - HackJob balance pass (T-001, future handoff `011-hackjob-balance.md`).
   - Meta-progression + Security Room hub + couch co-op — design draft in `META_PROGRESSION.md` (Mall Bucks, Storefront Rentals that get deluxe per level, Codex station, survivor unlocks, challenges, couch co-op; needs `Players[]` refactor during bones & map work).
   - **Local couch co-op is a CORE PILLAR** (user-confirmed); Steam Remote Play Together is a bonus. Players[] refactor must happen during bones & map.
   - Co-op decisions: max 2 local players; shared XP (host picks level-ups); revive costs Mall Bucks (NOT cheap — a real progress detriment). See META_PROGRESSION.md.
   - Co-op: weapons/items/pickups are a SHARED team loadout (same for both players); per-player = position, HP, aim mode, Segway, revive state.
   - Co-op: P2 = strict support with NO choices (host picks all drafts/level-ups/revive/loadout); coop choices timed 30s then auto-pick; solo untimed.
