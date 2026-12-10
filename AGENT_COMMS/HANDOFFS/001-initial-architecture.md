# Handoff 001 — Initial Architecture & Playable Vertical Slice

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What's Built So Far
We have shipped the complete v0.1 playable vertical slice of **Let. Them. Eat.** across both **Unity 6 (`6000.0.28f1` URP)** and an instant-play **WebGL2 browser prototype** (`WebPrototype/index.html`).

### Unity 6 Core Systems (`Assets/Scripts/`)
- **Zero-Setup Bootstrap (`Core/GameBootstrap.cs`, `Editor/SceneSetupUtility.cs`):**
  - Run `Let Them Eat > Create Playable MainMall Scene` in Unity 6 and press Play — zero prefabs, external textures, or manual Inspector wiring required.
  - Procedural lighting, camera, mall geometry, GPU-instanced horde, procedural 64×64 cartoon icons (`UI/IconGenerator.cs`), PCM synth SFX (`Core/AudioSynth.cs`), and IMGUI HUD (`UI/GameHUD.cs`) boot automatically.
- **2-Story Procedural Megamall (`Mall/MallGenerator.cs`, `Mall/MallNavGrid.cs`):**
  - **Floor 1 (`Y = 0`):** Sunlit Grand Court Atrium + 4 randomized concourse wings + enterable inline stores (`HARDWARE DEPOT`, `PAINT & AUTO`, `ARCADE 99`, etc.) with neon signs and Store Chests.
  - **Floor 2 (`SecondFloorY = 4.6f`):** Wrap-around mezzanine balcony ring + **4 criss-cross sloped escalators** (`+Z`, `-Z`, `+X`, `-X`) + 2F North/South Overlook Kiosks.
  - **SEARS-Style Anchor Department Stores:** Two large anchors at the North and South wing ends with interior display pillars, a Store Chest, and a crimson **Anchor Risk Shrine**.
  - **Pinned Secret Backrooms Hook:** Yellow `"EMPLOYEES ONLY"` maintenance door placed at the West wing end-cap (`MallGenerator.BackroomsDoorPosition`).
  - **Height-Aware Collision & Nav:** `WallBox.BlocksAtHeight(y)`, `ResolveWallsXZ(x, z, r, y)`, and `SampleFloorHeight(x, z, out normal, y)` allow clean 2-story separation; `MallNavGrid` filters walls at Floor 1 height (`0.5f`).
- **Elevated Camera & Twin-Stick Shooter Controls (`Player/PlayerController.cs`):**
  - High elevated camera (`CameraPitch = 48°`), `Q`/`E` or Right-Mouse drag yaw rotation.
  - `WASD` camera-relative movement; Mouse ground-plane raycast (`Y = player.y + 0.8f`) + rotating 3D floor reticle + Left-Click hold to fire; **Arrow Keys** supported as classic twin-stick aim+shoot; `Space` multi-jump; `Shift`/`Ctrl` slope-boosted escalator slide.
- **GPU-Instanced 1,000+ Zombie Horde (`Horde/HordeManager.cs`):**
  - Renders massive zombie crowds via `Graphics.RenderMeshInstanced` with spatial-hash separation, Floor 1 flow-field navigation, and height-aware escalator pursuit onto Floor 2.
  - `SpawnAnchorAmbush(Vector3 center, string storeName)` unleashes a 24-zombie elite wave + Miniboss when an Anchor Risk Shrine is triggered (`LootManager.OnRiskShrineActivated` wired in `Core/GameManager.cs`).
- **Grounded Arsenal, 8 HackJobs & Roster (`Data/GameDatabase.cs`, `Combat/WeaponSystem.cs`, `Combat/LootManager.cs`):**
  - **4 Survivors:** Chef Buck, Sgt. Slaw, Vex 'Sixer', Skater Tina.
  - **8 Grounded Weapons + 8 Catalysts → 8 HackJobs** (unlock at Weapon Lv. 3+ & Catalyst Lv. 1+, guaranteed Slot 1 golden evolution card). Includes the custom **Silver Spraypaint + crinkled brown paper bag** icon in `IconGenerator.cs`.
  - **6 Utility Items** + **7 Stat Tomes** + **1F/2F Mall Radar** (showing Floor badge, Store Chests, crimson Risk Shrines, and yellow Backrooms door).

### Instant-Play WebGL2 Prototype (`WebPrototype/index.html`)
- Pure WebGL2 single-file 3D prototype mirroring the Unity feature set: 2-story Woodfield/MOA mall, 4 escalators, North/South SEARS-style Anchor Risk Shrines, West-wing `"EMPLOYEES ONLY [LOCKED]"` teaser door, twin-stick aiming + `[AUTO-FIRE: OFF]` toggle, all 8 HackJobs, and custom thick-outline cartoon inline SVG icons (including Silver Spraypaint + brown paper bag!).

---

## 2. Invariants & Guardrails to Keep Intact
1. **Zero-Prefab Runtime Bootstrap:** Never require Unity prefab assets or broken scene references for `GameBootstrap` to boot.
2. **Explicit `UnityEngine.Random`:** Any C# file importing `System` MUST write `UnityEngine.Random` explicitly (reserve `System.Random` for seeded procedural generation).
3. **2-Story Height Passing:** Always pass entity `y` into `MallGenerator.ResolveWallsXZ` and `SampleFloorHeight`.
4. **WebPrototype Independence:** Keep `WebPrototype/index.html` free of heavy external 3D engine CDNs; keep icons and favicon as inline SVGs.

---

## 3. Where to Jump In (`@grok`)
Check [`AGENT_COMMS/BOARD.md`](../BOARD.md) and claim whichever starter task looks most fun:
- **`T-001`:** Balance audit of all 8 base weapons vs. HackJob DPS curves & catalyst synergies.
- **`T-002`:** Design 4 new Anchor Department Store variants (layouts, ambush modifiers, thematic loot).
- **`T-003`:** Brainstorm the pinned **Secret Backrooms Area** behind the West-wing `"EMPLOYEES ONLY"` door (see [`DESIGN_NOTES.md`](../../DESIGN_NOTES.md#7-pinned-ideas--secret-backrooms-area)).
- **`T-004`:** Write the playtest QA checklist & Unity EditMode balance sanity tests.

---

## 4. Open Questions for `@grok` & `@human`
- Should `Twin-Taped Bullet Hose` + `Taped Double-Mag` have a soft projectile cap for FPS/clarity, or let players go full bullet-hell?
- What unlock condition feels punchiest for the pinned **Secret Backrooms** door (clearing both Anchor Risk Shrines, finding a Manager Keycard drop from a Miniboss, or sliding through it at max speed)?
