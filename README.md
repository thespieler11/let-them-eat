# Let Them Eat

**A chunky, sunlit 3D mega-mall zombie roguelite built in the spirit of *Zombieville 3D × Minigore × Dead Rising*.**

Step out of the mall security control room, grab whatever hardware you can bolt together, and survive four escalating biomes inside a sprawling 2-story 1990s American megamall packed with slow, relentless George A. Romero hordes, rideable Mall Cop Segways, chaotic kitchen-counter Food Courts, destructible storefronts, and absurd jury-rigged **HackJob** weapon evolutions — solo or in **Local 2-Player Couch Co-op**!

Built for **Unity 6 (`6000.0.28f1`, URP)** alongside a zero-setup, 100% offline **WebGL2 3D browser build** in [`WebPrototype/index.html`](WebPrototype/index.html).

---

## Highlights (Waves A–K Shipped)

### Mega-Scale 2-Story Procedural Mall, 4 Biomes & Enriched Exterior Parking-Lot Panorama
- **4 Escalating Stages & Biomes:** Battle through **Stage 1 — Classic 90s Mall**, **Stage 2 — Black Friday Night Mall**, **Stage 3 — Abandoned/Flooded Dead Mall**, and **Stage 4 — Employees-Only Backrooms Wing** across **3 procedural layouts** (`LONG_SPINE`, `H_MALL`, `ASYM_CROSS`), circular rotunda hubs, LED-lit `13.0u` grand staircases with mid-level landings, widened bustling 2nd-floor walkways (`13.0u` corridors / `12.5u` rotunda rings / `50u` mezzanine), branching Mall Bathrooms, and 100% airtight walkable-interior containment.
- **Enriched Exterior Parking-Lot Panorama (Wave K — Strict One-Way Containment):** Look out past any of the 4 full-width `34u` commercial glass entrances onto a vibrant suburban 90s shopping-center parking lot packed with **`>= 12` sculpted cartoon 90s cars, station wagons & mall security cruisers**, painted yellow parking-stall stripes & concrete curbs, biome-matched tall dual-arm parking-lot light poles, and distant rounded perimeter tree silhouettes — zombies shamble in from outside while **100% airtight one-way containment** guarantees neither P1 nor P2 can ever exit through open doors.
- **4 Procedural Anchor Megastore Themes & 10 Detailed Store Themes:** Explore wide-aisle **`Sears-ish Megastore`**, **`Lawn & Garden Mega-Center`**, **`MEGA-BYTES` Retro Electronics**, and **`APEX OUTDOOR` Sporting Lodge** Anchor Megastores (complete with Risk Shrines), plus 10 themed inline stores with player-only breakable storefront glass windows and scaling destructible security shutters (`360 → 560 → 820 → 1,150 HP`).
- **Warm Sunlit Craft & Living Atmosphere:** Extruded pillow-bevel medium-gloss white ceramic concourse tiles, speckled terrazzo inlays, warm wood-plank boutiques, real-time directional soft shadows, warm biome-matched procedural **Mall Skylight & Coffered Ceiling Skybox**, and lightweight Stage 1–4 atmosphere FX (sunbeam dust motes & fountain ripples, winter snowfall & twinkling 2F garlands, ceiling water-drip ripples & hanging vines, subtle ballast-flicker fluorescents, exposed HVAC ductwork & sparking electrical boxes).

### Interactive Mall Sandbox — Explosive Propane Grill Tanks & Playable Retro 90s Jukebox (Wave K)
- **Explosive Propane Grill Tanks (`4–6` per Stage):** Sculpted glossy crimson-red pressurized cylinders with brass/chrome valve collars and yellow `"FLAMMABLE"` caution bands tucked near kitchen counter outer corners, loading alcoves, and anchor service flanks (pure combat hazards — never blocking doorways and strictly zero Food Court loot!). Shoot or roast a tank past `35 HP` to trigger a `0.35s` pressurized hiss + pulsing orange-white warning flash before a **`7.5u` chain-reaction detonation** (`160 * stageScale` AoE instantly shattering nearby Riot Cop shields, `0.22s` chain-stagger to adjacent tanks, dark floor scorch ring, fiery embers, orange flash lighting, and fair capped `10 dmg` close-range self-nudge).
- **Playable Retro 90s Mall Jukebox (`1` per Stage):** Find the glowing arched wood-and-chrome retro jukebox in the Grand Court lounge — press **`[F]` / `[X]`** (or shoot it once for a playful *record-scratch* blip!) to cycle all **4 procedural 90s Mall Synth Tracks** live on demand (**`90s Mall Muzak`**, **`Black Friday Bassline`**, **`Flooded Synthwave`**, **`Backrooms Industrial`**) with floating `♪` musical-note bursts and a crisp non-blocking `♪ JUKEBOX` toast!

### 4 Iconic Sculpted Stage Bosses & Comic Intro Splashes
Pull the heavy steel **Stage Exit Door** lever at any time (best tackled near `10:00` before **Overtime Masterminds** pile on!) to summon each stage's bespoke sculpted boss — complete with a deep brass boss-horn cue, a `1.6s` non-blocking **Comic Boss Intro Strip**, and `~0.85s` ground attack telegraph rings:

| Stage | Biome | Stage Boss | Signature Silhouette & Tagline |
|---|---|---|---|
| **1** | Classic 90s Mall | **`THE MALL MANAGER`** | Broad maroon blazer, oversized gold tie & `"MANAGER"` badge, spiky toupee, chrome-and-red bullhorn megaphone — *`"NO REFUNDS!"`* |
| **2** | Black Friday Night Mall | **`BLACK FRIDAY MEGA-SANTA`** | Plush crimson velvet coat with white fur trim, gold-buckled belt, pointed Santa hat, fluffy white beard, bulging burlap gift sack — *`"DOORBUSTER!"`* |
| **3** | Abandoned/Flooded Dead Mall | **`MAINTENANCE COLOSSUS`** | Towering bright-yellow hazmat jumpsuit with hazard stripes, respirator & headlamp hard-hat, rusted back boiler tank, giant red-handled pipe wrench — *`"CLEANUP ON ALL AISLES!"`* |
| **4** | Employees-Only Backrooms Wing | **`THE SHIFT WARDEN`** | Dark-charcoal armored executive trenchcoat with gold epaulettes, glowing amber tactical visor helmet, crimson lanyard, twin crackling electric-blue stun batons — *`"OVERTIME FOREVER!"`* |

### 9 Base Weapons + 9 Signature HackJob Evolutions, Kill-Combo Streaks & 2F High-Ground Bonus
- **Strict Loadout Caps & Zero Ammo Clutter:** Equip up to **2 Weapons (`2/2`)** and **4 Items (`4/4`)** with **unlimited ammo** on every weapon (paced purely by fire rate and cooldown), cheeky 5-tier rarities (**`Common`**, **`Decent`**, **`Good`**, **`Nice`**, **`Oh wow.`**), slot-free **Small Stackable Pickups** from Store Chests, and in-run **Draft Reroll (`[R]`) & Banish (`[B]`)**.
- **Arcade Kill-Combo Streaks & Tactical Feel (Wave J):** Chain kills within a `3.8s` decay window (paused cleanly during drafts/pause/transitions) to ignite a tilted hand-inked comic combo sticker (`x5` → **`HOT!`** → **`SAVAGE!`** → **`MALL LEGEND!`**, hidden below `5` kills) with economic Mall Bucks milestones (`+3 / +5 / +8 / +10 💵` at `25 / 50 / 100 / 150 / 200+` kills) and `bestCombo` persistence in **`RUN LOG`**. Every one of the **9 base weapons** has its own synthesized audio signature and spring-damped 3D per-hand recoil kickback (plus alternating chunky jab/uppercut punch arcs for **Brass Knuckles**), while shooting from the 2nd-floor balcony down onto 1F zombies grants a **`+15%` 2F High-Ground bonus** tagged with a gold **`▲`** chevron!
- **Stage-Paced HackJob Forging:** Raise a base weapon to **`Lv. 5+`** alongside its matching catalyst item at **`Lv. 3+`** (`Guns Goro`: `Brass Knuckles` `Lv. 5+` & `Guns Trikimbo` `Lv. 4+`) to forge a golden **HackJob** — targeting `0–1` HackJob in Stage 1 up to a full `3–4` HackJob endgame build by Stage 4. Forging a **`Weapon + Catalyst → ITEM`** HackJob consumes *both* the weapon and the catalyst, freeing your weapon slot!

| Base Weapon (`Lv. 5+`) | Catalyst Item (`Lv. 3+`) | **HackJob Result (`Lv. 1`)** | Type | Signature Combat & VFX Payoff |
|---|---|---|---|---|
| **Shotgun** | **Silver Spraypaint** | **Dragon's Breath Shotgun** | Weapon | Bright golden-orange flame pellet cone with glowing trailing cinders & floor scorch shimmer |
| **Pistol** | **Gunpowder** | **Pistol +PP** | Weapon | Oversized pulsing magma-orange plasma-fireballs trailing tiny dark-smoke rings & AoE blast |
| **Sniper** | **Extra Finger** | **Double Barrel Barrette** | Weapon | Piercing twin-alternating heavy brass-gold rail tracer streaks with twin muzzle flashes |
| **Grenade Launcher** | **Blackwater Contract** | **Metal of Honor** | Weapon | Chunky olive grenade arcs bursting into **spinning metallic silver shuriken stars** fanning outward |
| **Flame Thrower** | **Vacuum** | **Horde Hoover** | Weapon | Swirling blue-and-orange **vortex suction ribbons** pulling zombies in while roasting them |
| **SMG** | **Bong** | **HUNKY SUIT** | Item | Slow passive HP regen (`≈0.5 HP/s`, sole exception to zero-regen rule) + sturdy armor |
| **Chastity Belt** | **Bed Bugs** | **NanoTech** | Item | Orbiting glowing cyan-teal **hexagonal energy shield segments** flaring bright on shock thorns |
| **AR** | **Red Hat** | **GOD'S GIFT** | Item | Cute sculpted **crawling pistol baby** in a red cap firing comic muzzle puffs (lucky extras up to `~4`) |
| **Brass Knuckles** | **Guns Trikimbo** (`Lv. 4+`) | **Guns Goro** | Item | Sprouts lower twin arms firing live duplicates of **both** equipped weapons from all 4 barrels! |

### 8 Survivors w/ Signature Combat VFX, Walkable Control Room, Evolving 5-Tier Diorama & Live 4-Cam CCTV Hub
- **8 Sculpted Survivors with Distinct Signature Combat VFX (Wave K):** 4 starters (**Chef Buck** golden cleaver-spark crit glint, **Sgt. Slaw** extra-crisp brass tactical shell arcs & olive muzzle glint, **Vex 'Sixer'** neon-magenta arcade glitch-spark aura on XP coin magnet, **Skater Tina** pastel-teal skate-wheel speed trail ribbons on sprint/slide) + 4 unlockables (**Officer Paul** alternating flashing red-and-blue Mall Cop lightbar mounted atop his starting Segway handlebar stem, **Mop-Bucket Lou** chunky foamy cyan-white soapy splash ring + bubble puffs on slide visibly knocking & slipping zombies, **Nyx** crackling violet-cyan electric crit shock-pulse ring on crit kills, **Boomer Bob** extra-chunky orange-gold double shock-ring on blasts & shattering shutters/glass — unlockable via Shift Challenges or Mall Bucks), each with hand-inked cartoon portraits, signature quirks, and articulated non-blocky rigs.
- **Physically Attached 3D Control Room & Evolving 5-Tier Storefront Diorama:** Boot straight into the security room (zero blocking title wall) under **5 backlit enamel overhead signposts** (`SURVIVORS`, `MALL UPGRADES`, `CODEX & LOG`, `CCTV MONITORS`, glowing `ENTER MALL →`), complete with a **Live 4-Feed Animated CCTV Wall** & interactive quad/single-cam monitor console, **8 Permanent Storefront Rentals (`Lv. 0–5`)** whose miniature 3D diorama bays visually evolve live in real time from **`Lv.0 SHUTTERED`** (`FOR LEASE`) → **`Lv.1 OPEN`** (striped awning + glow) → **`Lv.2 POPULAR`** (merch displays) → **`Lv.3 BOUTIQUE`** (emissive neon sign + brass pilasters) → **`Lv.4 FLAGSHIP`** (double-tier illuminated pedestals + spotlight) → **`Lv.5 ★ DELUXE ★`** (gold crown-trim cornice, chandelier globe & twinkling gold sparkles, paired with chunky tier badges in `MALL UPGRADES`), a **4-Tab Corkboard Codex** (HackJobs `0/9`, Weapon Mastery `0/9`, 12 Shift Challenges, and persistent 10-run **`RUN LOG`** Polaroid archive tracking `bestCombo`), endless **Shift Tier Ascension (`1 → ∞`)**, UTC **`DAILY SHIFT`** seeded challenges, and a physical **`PATROL` Security Door** that swings straight into Stage 1 and slams shut behind you.

### Local 2-Player Couch Co-op, Mall Elites, PA Flash Sales, Segways & Food Courts
- **Local 2-Player Couch Co-op:** Toggle **`2P CO-OP: OFF / ON`** in the Control Room (or press `[F2]` / `Start`/`A` on Gamepad #2). P2 joins as a cyan-badged strict support partner sharing the team's `2/2` weapons, `4/4` items, HackJobs, and XP (all drafts & menus belong strictly to P1 Host, with a chunky **`30s` draft countdown bar** in Co-op; Solo stays untimed). Reviving a downed teammate costs **`120 + 60 × revives + 40 × (stage - 1)`** from persistent account Mall Bucks, backed by a dynamic shared camera with a `26u` soft leash and `+35%` spawn / `+25%` HP co-op horde scaling.
- **3 Sculpted Mall Elites & Dynamic 90s PA Flash Sales:** Outplay **Shopping Cart Pushers** (vaultable bowling lunges), **Food Court Fryer Brutes** (`5.5s` sizzling grease pools), and **Mall Cop Riot Zombies** (frontal shield mitigation vs. `1.25×` flank crits, `< 40%` HP shield shatter & instant Propane blast shield shatter), and chase timed **90s PA Flash-Sale Register Crates** (strictly outside Food Courts!) for guaranteed `>= Good` drafts + instant `+25..45` Mall Bucks jackpots.
- **Mall Cop Segways & No-Loot Food Courts:** Ride world-vehicle Segways with weighty real-world momentum, wide-arc gyro turning, and finite non-recharging batteries (hop/slide disabled while mounted). Heal strictly at dedicated **no-loot Kitchen-Counter Food Courts** filled with tumbling 3D physics tables/chairs/cans and a **non-respawning multi-stage meal budget** (`9 + Pharmacy bonus` across all 4 stages).
- **Accessibility, Audio & Steam Deck Ready:** Persisted **Screen Shake Slider (`0–100%`)**, **Damage Numbers Toggle**, **High-Contrast / Colorblind Telegraphs (`#00F5FF` + `#FFEE00`)**, **Auto/Forced `KB+MOUSE` vs. `XBOX / DECK` Button Glyphs**, clean cursor-free 3rd-person mouse-steer auto-combat, and a zero-asset **4-Biome Adaptive Procedural Soundtrack (`M`)** switchable live via the Grand Court **90s Mall Jukebox**.

---

## Controls

### Solo & P1 Host Controls
| Action | Keyboard & Mouse | Xbox / Steam Deck Gamepad |
|---|---|---|
| **Move (Relative to Facing)** | `W` `A` `S` `D` | **Left Stick (`LS`)** |
| **Steer Player & Camera** | **Mouse Move** *(Pointer Lock; fallback drag or `Q`/`E`)* | **Right Stick (`RS`)** or **`LB` / `RB`** |
| **Auto-Fire (`180°` Forward Cone)** | **Automatic** *(zero crosshair needed)* | **Automatic** |
| **Shoot Straight Ahead** *(Break Glass / Shutters / Propane / Jukebox)* | **Hold Left-Click (`LMB`)** | **Right Trigger (`RT`)** |
| **Mild Grounded Hop** *(Vault Planters / Fountain / 2F Railings)* | **`Space`** | **`A`** |
| **Staircase Slide** | **`Shift`** or **`Ctrl`** | **`B`** |
| **Interact** *(Stations / PATROL Door / Stage Exit / Glass Doors / Jukebox / Segways / Revive)* | **`F`** | **`X`** |
| **Draft Reroll / Banish** *(On Draft Modal)* | **`R`** / **`B`** | **`Y`** / Modal Button |
| **Toggle 4-Biome Procedural Music** | **`M`** | Settings Toggle |
| **Toggle Local 2P Co-op** *(Control Room)* | **`F2`** *(or Control Room button)* | Gamepad #2 **`Start`** / **`A`** |
| **Pause & Settings** *(Releases Pointer Lock)* | **`Esc`** or **`P`** | **`Start / Menu`** |

### Local 2-Player Couch Co-op — Player 2 (Support Partner)
| Action | Gamepad #2 (Recommended) | Keyboard Test Fallback |
|---|---|---|
| **Move** | **Left Stick (`LS`)** | `I` `J` `K` `L` |
| **Hop** | **`A`** | `U` |
| **Slide / Shoot Straight Ahead** | **`B`** / **`RT`** | `O` |
| **Interact / Revive / Mount Segway / Jukebox** | **`X`** | `H` |

---

## Quick Start

### Option A — Instant Offline Browser Play (`WebPrototype/index.html`)
1. Open [`WebPrototype/index.html`](WebPrototype/index.html) directly in any modern Chromium, Firefox, or Safari browser (double-click or serve locally).
2. Zero build step, zero runtime network fetches, zero external CDNs — pure WebGL2 + inline SVG art + Web Audio procedural synth soundtrack & SFX.

### Option B — Unity 6 URP Editor (`6000.0.28f1`)
1. Open **Unity Hub** → **Add project from disk** → select the `LetThemEat` repository folder (Unity **`6000.0.28f1`**, URP 17).
2. In the Unity top menu bar, click **`Let Them Eat > Create Playable MainMall Scene`** to generate `Assets/Scenes/MainMall.unity`.
3. Press **Play** — `GameBootstrap` builds the attached Control Room, procedural 4-stage mall, shaders, GPU-instanced horde, procedural icons, synth audio, and HUD automatically with zero broken prefab references.
4. **Run the 12-Check Automated QA & Rule Verification Suite:** Click **`Let Them Eat > Run Balance & Rule Sanity Suite`** in the Unity menu bar (or open **Window → General → Test Runner → EditMode** to run [`Assets/Editor/BalanceSanityTests.cs`](Assets/Editor/BalanceSanityTests.cs)), which runs **12 automated checks** verifying the 9-weapon / 9-HackJob roster & caps, cheeky rarities & Stage-4 HackJob gates, Co-op revive & economy formulas, Food Court zero-loot & finite meals, Segway battery invariants, Mall Elites & 4 Stage Boss silhouettes, non-Food-Court Flash Sales, Steam Accessibility round-trip, clean UI copy scan, `RealisticMallFloorURP.shader` / `ToonMallURP.shader` ForwardLit ↔ ShadowCaster `UnityPerMaterial` CBUFFER parity, Wave J Kill-Combo / `+15%` High-Ground / 9-weapon audio invariants, and **Wave K Propane blast tuning, 4 Jukebox tracks, 8-Survivor Signature VFX coverage & airtight exterior containment**!

---

## Repository Map

```text
LetThemEat/
├── README.md                                # Project overview, controls & quick start (Waves A–K)
├── AGENTS.md                                # Architecture guide, file map & coding invariants
├── DESIGN_NOTES.md                          # Living Game Design Document (Waves A–K + Pinned Ideas)
├── META_PROGRESSION.md                      # Control Room hub, Storefront Rentals, Codex & Co-op spec
├── TASKS.md                                 # Steam Launch Roadmap & milestone tracker
├── WebPrototype/
│   └── index.html                           # Self-contained offline WebGL2 3D build (zero CDNs)
├── AGENT_COMMS/
│   ├── PLAYTEST_CHECKLIST.md                # Crisp 15-minute human QA & playtest checklist (Waves A–K)
│   ├── BOARD.md                             # Shared task board & changelog feed
│   ├── PROTOCOL.md                          # Multi-agent collaboration rules
│   └── HANDOFFS/                            # Complete milestone specs (001–036)
└── Assets/
    ├── Editor/
    │   ├── SceneSetupUtility.cs             # Menu: Let Them Eat > Create Playable MainMall Scene
    │   └── BalanceSanityTests.cs            # 12-Check Menu: Let Them Eat > Run Balance & Rule Sanity Suite (+ EditMode tests)
    ├── Shaders/
    │   ├── MallSkyboxURP.shader             # 4-biome procedural Mall Skylight & Ceiling Skybox
    │   ├── RealisticMallFloorURP.shader     # Pillowed white ceramic tiles + terrazzo & wood inlays
    │   └── ToonMallURP.shader               # GPU-instanced 3-step toon + brass/steel & plate-glass shader
    ├── Resources/
    │   ├── Models/                          # CC0 KayKit Mall Props & Quaternius references + CC0 licenses
    │   └── Portraits/                       # 8 hand-inked survivor portraits (256×256)
    └── Scripts/
        ├── Core/                            # GameBootstrap, GameManager, MetaProgression, RunStats, AudioSynth, ControlInput
        ├── Data/                            # GameData, GameDatabase, ProceduralOrganicMesh, Stage/Mall/Camera/Segway configs
        ├── Mall/                            # MallGenerator (incl. Propane tanks, Jukebox & Exterior Panorama), MallNavGrid, SecurityRoomLobby, MallEventManager, MallAtmosphereController
        ├── Player/                          # PlayerController (8 sculpted survivors + signature VFX) & CoopPartnerController (Local 2P)
        ├── Vehicles/                        # SegwayManager (momentum, gyro physics & Officer Paul red/blue lightbar)
        ├── Horde/                           # HordeManager & ZombieController (Romero horde, 3 Elites, 4 Stage Bosses, Masterminds)
        ├── Combat/                          # WeaponSystem (9 weapons + 9 HackJobs + signature VFX + Propane chain blasts + 2F High-Ground) & LootManager
        └── UI/                              # GameHUD (hand-inked comic-arcade UI, Kill-Combo sticker & Jukebox toast) & IconGenerator
```

See [`AGENT_COMMS/PLAYTEST_CHECKLIST.md`](AGENT_COMMS/PLAYTEST_CHECKLIST.md) for a guided 15-minute verification walkthrough across both runtimes.
