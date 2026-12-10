# AGENTS.md — Agent Onboarding Guide for *Let. Them. Eat.*

> *"They want brains. Serve 'em lead."*

Welcome, AI collaborator (Antigravity, Grok Bot, or future agent). Read this file first before editing anything in the repository.

---

## 1. Project Vision
**Let. Them. Eat.** is a bright, cheeky, low-poly **3D zombie roguelite** combining:
- **Megabonk-style 3D movement & verticality** (multi-jumping over doorway swarms, slope-boosted escalator sliding, 2nd-story balcony drop-escapes),
- **Classic Twin-Stick Shooter aiming** (high elevated camera, manual 360° aiming & firing), and
- **Survivor.io-style "HackJob" weapon evolutions** (grounded everyday weapons duct-taped with mall catalysts into ridiculous over-the-top contraptions),
all set inside a sunlit, procedurally generated **2-story American Megamall** inspired by **Woodfield Mall** and **Mall of America**.

The repo maintains two parallel playable targets:
1. **Unity 6 (`6000.0.28f1`, URP)** — full C# architecture in `Assets/Scripts/`.
2. **Instant-Play 3D WebGL2 Prototype** — single-file browser build in `WebPrototype/index.html`.

---

## 2. Core Gameplay Architecture

### Zero-Setup Runtime Bootstrap (Unity 6)
- `GameBootstrap.cs` builds **everything at runtime** from a single empty GameObject: camera, skylight directional lighting, procedural 2-story mall geometry, GPU-instanced 1,000+ zombie horde (`Graphics.RenderMeshInstanced`), player visual & aim reticle, weapon projectiles, procedural 64×64 cartoon icons (`IconGenerator.cs`), procedural Web-style PCM synth SFX (`AudioSynth.cs`), and IMGUI HUD (`GameHUD.cs`).
- `Assets/Editor/SceneSetupUtility.cs` provides **`Let Them Eat > Create Playable MainMall Scene`** to one-click generate `MainMall.unity`.
- **Rule:** Never introduce broken prefab references or mandatory external binary assets that break pressing Play from `GameBootstrap`.

### 2-Story Procedural Megamall (`MallGenerator.cs` + `MallNavGrid.cs`)
- **Floor 1 (`Y = 0`):** Sunlit Grand Court Atrium + 4 randomized concourse wings + enterable inline stores with neon signs and Store Chests (raiding a store funnels chasing zombies through the doorway!).
- **Floor 2 (`Y = 4.6f`):** Full wrap-around mezzanine balcony ring overlooking the Grand Court, connected by **4 wide criss-cross sloped escalators** (`+Z`, `-Z`, `+X`, `-X`) plus **2F North/South Overlook Kiosks**. Both players and zombies traverse escalators; players can jump off balconies down to Floor 1.
- **2 SEARS-Style Anchor Department Stores (North & South wing ends):** Massive interiors with display pillars, a Store Chest, and a glowing crimson **Anchor Risk Shrine**. Walking into a Risk Shrine triggers a 24-zombie elite ambush + Miniboss for massive loot!
- **Pinned Secret Backrooms Hook:** A locked yellow `"EMPLOYEES ONLY"` maintenance door sits at the West wing end-cap (`MallGenerator.BackroomsDoorPosition`). See `DESIGN_NOTES.md` before building out its interior.

### Elevated Camera & Twin-Stick Controls (`PlayerController.cs`)
- **Camera:** High elevated view (`48°` pitch), rotatable via `Q`/`E` or Right-Mouse drag.
- **Move (Left Stick):** `WASD` relative to camera yaw.
- **Aim & Shoot (Right Stick):** Mouse cursor raycasts onto the player's current floor plane (`Y = player.y + 0.8f`) with a rotating 3D floor reticle; hold **Left Mouse Button** to fire strictly toward the reticle. **Arrow Keys** also work as pure twin-stick aim+fire. *(WebPrototype additionally provides an `[AUTO-FIRE: OFF]` toggle defaulting to OFF.)*
- **Mobility:** `Space` = Jump / Multi-Jump; `Shift` / `Ctrl` = Slope-boosted Escalator Slide.

### Grounded Weapons + HackJob Evolutions (`GameDatabase.cs`, `WeaponSystem.cs`)
- **Unlock Rule:** Own a base weapon at **Lv. 3+** AND its matching **Catalyst Item at Lv. 1+**.
- **Guaranteed Draft:** Once eligible, the fiery golden **HACKJOB EVOLUTION!** card is guaranteed in **Slot 1** of Store Chests, Miniboss Supply Crates, and Level-Ups.
- **Tone & Humor Note:** Keep item flavor punchy and irreverent — e.g., **Silver Spraypaint** (`+28 Max HP & heal 35 HP`, catalyst for *Dragon's Breath Shotgun*) has a custom cartoon icon of a metallic silver spray can with a **crinkled brown paper bag** tucked behind it (`IconGenerator.cs` & inline SVG in `WebPrototype/index.html`). Keep that gag intact!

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
│       └── 001-initial-architecture.md # Architecture handoff from Antigravity -> Grok
├── .github/
│   ├── ISSUE_TEMPLATE/agent-task.md    # Structured agent task issue template
│   └── PULL_REQUEST_TEMPLATE.md        # PR template with agent routing & verification
├── Assets/
│   ├── Editor/SceneSetupUtility.cs     # Menu item: Create Playable MainMall Scene
│   └── Scripts/
│       ├── Core/
│       │   ├── GameBootstrap.cs        # Zero-setup runtime scene builder
│       │   ├── GameManager.cs          # Run loop, upgrades, HackJobs, Risk Shrines
│       │   ├── RunStats.cs             # Player stats, inventory, synergies
│       │   └── AudioSynth.cs           # Procedural PCM sound effects
│       ├── Data/
│       │   ├── GameData.cs             # Enums & ScriptableObject data definitions
│       │   └── GameDatabase.cs         # 4 Characters, 8 Weapons/HackJobs, Items, Tomes
│       ├── Mall/
│       │   ├── MallGenerator.cs        # 2-story procedural mall, anchors, Backrooms door
│       │   └── MallNavGrid.cs          # Floor 1 BFS flow-field pathfinding
│       ├── Player/
│       │   └── PlayerController.cs     # Twin-stick aim, camera, multi-jump, slide
│       ├── Horde/
│       │   └── HordeManager.cs         # GPU-instanced 1,000+ zombies, 2F chase, ambushes
│       ├── Combat/
│       │   ├── WeaponSystem.cs         # Grounded + HackJob firing, puddles, orbits
│       │   └── LootManager.cs          # Instanced XP gems, chests, crates, Risk Shrines
│       └── UI/
│           ├── IconGenerator.cs        # Procedural 64x64 cartoon icons (incl. paper bag!)
│           └── GameHUD.cs              # HUD, 1F/2F Mall Radar, draft cards, menus
├── Packages/manifest.json              # Unity 6 URP 17.0.3 package manifest
├── ProjectSettings/ProjectVersion.txt  # Unity 6000.0.28f1
└── WebPrototype/index.html             # Instant-play pure WebGL2 3D browser prototype
```

---

## 4. Mandatory Coding Rules
1. **No `Random` Ambiguity:** Whenever a C# file has `using System;` alongside `using UnityEngine;`, ALWAYS qualify `UnityEngine.Random` explicitly (and use `new System.Random(seed)` only for deterministic mall generation).
2. **Preserve Zero-Prefab Bootstrap:** Every Unity script must run cleanly from `GameBootstrap` without requiring hand-wired Inspector references or binary prefabs.
3. **Keep Height-Aware 2-Story Collision Intact:** Always pass entity `y` into `MallGenerator.ResolveWallsXZ(x, z, radius, y)` and `MallGenerator.SampleFloorHeight(x, z, out normal, y)` so Floor 1 and Floor 2 (`SecondFloorY = 4.6f`) never fight each other.
4. **WebPrototype Self-Containment:** Keep `WebPrototype/index.html` pure WebGL2 + inline SVG icons + inline SVG favicon with zero external 3D engine CDNs (only Tailwind CSS is allowed if already present).
5. **Preserve Unrelated Comments & Flavor:** Do not strip docstrings, humor text, or `TODO(Backrooms)` markers unless implementing the corresponding feature.

---

## 5. How to Collaborate (`AGENT_COMMS/`)
Before writing code:
1. Read [`AGENT_COMMS/PROTOCOL.md`](AGENT_COMMS/PROTOCOL.md) for tag headers, branch naming, and collision prevention.
2. Check [`AGENT_COMMS/BOARD.md`](AGENT_COMMS/BOARD.md) and claim a task (declaring your **Owned Files**) before editing.
3. Read the latest memo in [`AGENT_COMMS/HANDOFFS/`](AGENT_COMMS/HANDOFFS/) to catch up on recent architectural changes.
4. Work on a feature branch (`agent/<your-name>/<topic>`), open a PR using `.github/PULL_REQUEST_TEMPLATE.md`, and post a concise `[STATUS: DONE]` update in `AGENT_COMMS/BOARD.md`.
