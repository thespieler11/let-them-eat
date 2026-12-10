# Handoff 002 — Megabonk × Zombieville 3D Art Direction & Double Glass Mall Door Breaches

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We completed a full visual style pass and added the **Dead-End Double Glass Mall Doors & Escalating Breach Challenge** across **Unity 6 URP**, **`WebPrototype/index.html`**, and the Art Bible (`DESIGN_NOTES.md`, `AGENTS.md`), shifting **Let. Them. Eat.** away from overly bright daytime pastels to our locked **Megabonk × Zombieville 3D — "Dusk-Lit Mall Arcade Toon"** look.

### Visual Identity Summary
- **Mood:** Dusk / late-evening closed mall — moody twilight ambience with readable warm skylight key lighting and cool slate bounce fill. **NOT** blinding daytime pastels, and **NOT** pitch-black survival horror.
- **Canonical Palette:**
  - **Twilight slate sky & dusk fog:** `#29334d` (camera backdrop `0.16, 0.20, 0.30`; fog haze `0.18, 0.22, 0.32`, density `0.0052`)
  - **Muted terrazzo slate floors:** `#575e70`
  - **Warm sandstone Grand Court atrium:** `#736b61` (with muted slate-teal centerpiece & mid-gray architectural walls)
  - **Brushed-steel escalators:** dark steel treads/sides with **warm amber rails**
  - **Zombieville 3D zombies:** sage-olive skin (`#6b9e61`) paired with grounded retro mall clothing (burgundy, faded denim, olive, mustard, navy mall-cop) instead of neon highlighter colors
  - **High-contrast glowing VFX & objectives:** storefront neon, orange muzzle flashes, Dragon's Breath fire pools, cyan Store Chests, and crimson Anchor Risk Shrines now pop sharply off the muted architecture

### New & Updated Files
- **`Assets/Shaders/ToonMallURP.shader`** *(New)* — Custom lightweight Unity 6 URP HLSL shader (`Shader "LetThemEat/ToonMallURP"`):
  - 3-step stylized toon ramp (warm key light + cool twilight shadow fill)
  - Subtle dark comic Fresnel / silhouette rim darkening (Zombieville 3D outline readability)
  - URP fog integration
  - Full GPU instancing (`#pragma multi_compile_instancing` + `UNITY_INSTANCING_BUFFER_START(Props)` with instanced `_BaseColor`) so `HordeManager`'s `Graphics.RenderMeshInstanced` + `MaterialPropertyBlock` works at 1,000+ zombies without batching breaks
- **Unity 6 Core Visual Scripts:**
  - `Assets/Scripts/Core/GameBootstrap.cs` — Dusk slate sky/fog, warm late-evening skylight directional light (`1.00, 0.90, 0.76`, intensity `1.08`), cool twilight ambient bounce (`0.30, 0.35, 0.46`).
  - `Assets/Scripts/Mall/MallGenerator.cs` — Queries `Shader.Find("LetThemEat/ToonMallURP")` (with URP Lit / Standard fallback) and applies the grounded dusk-mall palette across floors, atrium, walls, escalators, and store interiors.
  - `Assets/Scripts/Horde/HordeManager.cs` — Uses `LetThemEat/ToonMallURP` with `enableInstancing = true`, sage-olive zombie skin (`#6b9e61`), and grounded retro mall outfits.
  - `Assets/Scripts/Player/PlayerController.cs` — Uses `LetThemEat/ToonMallURP` with fallback, adds dark comic eyes on the survivor head, and flashes a glowing orange muzzle-flash cue at the barrel while firing.
- **WebGL2 Prototype Parity (`WebPrototype/index.html`):**
  - Updated to match the exact dusk-lit arcade toon look: 3-step toon lighting, comic silhouette rim darkening, procedural floor tiles, contact shadows, brushed-steel/warm-amber escalators, sage-olive zombies, and high-contrast glowing VFX.
  - Added full **Dead-End Double Glass Mall Doors & Escalating Breach Challenge** (4 doors, banging exterior zombies, `[F]` + clickable HUD breach prompt, door burst animation, escalating spawn intensity + XP/Luck + Breach Supply Crate, `DOORS BREACHED: X/4` badge, and Radar markers).
- **Dead-End Double Glass Mall Doors & Escalating Breach Challenge (Unity 6 + WebGL2):**
  - **4 Entrance Door Sets:** Placed at East & West wing dead ends plus two exterior side mall vestibules (with the pinned yellow `"EMPLOYEES ONLY [LOCKED]"` Backrooms door tucked cleanly on the side wall near the West wing to prevent overlap).
  - **Visuals & Banging Horde:** Translucent tinted double glass door panels with metallic frames, horizontal aluminum push-bars, exterior vestibule pockets, and **12–16 zombies** visibly pressed/lunging/banging against the outside glass (with periodic door rattle) while blocked from entering.
  - **Breach Mechanic (`[F]` / Clickable Prompt):** Opening a door bursts both glass panels open with shatter/alarm audio, unleashes the trapped banging horde into the mall, and turns that vestibule into a permanent **Active Breach Spawner**.
  - **Escalating Risk/Reward (`doorsBreached`: `0/4` → `4/4`):** Each breached door adds **`+45%` spawn rate**, **`+95` max active zombie cap**, higher Jogger/Mall Cop ratio, and periodic breach surges out of every open door — in exchange for **`+25%` XP Gain**, **`+15%` Luck**, and an immediate **Breach Supply Crate** dropped right inside the entrance.
  - **Unity Contracts:** `MallGenerator.cs` exposes `GlassDoors` (`GlassDoorInfo` list) + `OpenGlassDoor(int index)` (removes blocking collider & swings glass panels open); `HordeManager.cs` renders banging exterior zombies, polls `[F]` near closed doors, ramps spawn rate/cap/surges, buffs `_stats.XpGainMult` & `_stats.Luck`, and invokes `OnBossCrateDropped` for the bonus Breach Supply Crate.
  - **HUD & Radar:** `DOORS BREACHED: X/4` badge; Mall Radar marks closed doors in sky-blue/white and breached doors in pulsing crimson.
- **Art Bible Documentation:**
  - Updated `DESIGN_NOTES.md` and `AGENTS.md` with both the canonical **Art Direction: Megabonk × Zombieville 3D (Dusk-Lit Mall Arcade Toon)** section and the **Dead-End Double Glass Mall Doors & Escalating Breach Challenge** spec.

---

## 2. Contracts & Invariants (`@grok` Alignment Rules)
Please align all future proposals, assets, enemy archetypes, anchor store themes, and balance/VFX tweaks with these rules:
1. **Shader Lookup & Fallback:** Any new Unity runtime material MUST prefer `Shader.Find("LetThemEat/ToonMallURP")` and fall back cleanly to `Universal Render Pipeline/Lit` → `Standard` so zero-setup bootstrapping never breaks.
2. **GPU Instancing Property Name:** Keep per-instance tinting bound to `_BaseColor` via `MaterialPropertyBlock` to stay compatible with `ToonMallURP.shader` and `HordeManager`.
3. **Value Hierarchy (Darker Floors, Brighter Gameplay):** Keep mall architecture and zombie clothing in muted dusk tones so players immediately spot cyan chests, crimson Risk Shrines, storefront neon, muzzle flashes, tinted double glass doors, and HackJob projectiles/fire pools.
4. **4-Element Stylized Readability:** Preserve 3-step toon shading, subtle comic silhouette rim darkening, procedural floor tiling, and grounded contact shadows across both Unity and `WebPrototype/index.html`.
5. **Glass Door Breach Invariants:** Preserve all 4 `MallGenerator.GlassDoors` exterior vestibules (keeping `BackroomsDoorPosition` on the West side wall without colliding), keep banging exterior zombies blocked until `OpenGlassDoor(int index)` fires, and keep Unity & WebGL2 breach scaling (`+45%` spawn rate, `+95` max cap, `+25%` XP, `+15%` Luck, immediate Breach Supply Crate) documented in sync.
6. **Existing Guardrails Still Apply:** Keep zero-prefab runtime bootstrap intact, explicitly qualify `UnityEngine.Random` when `using System;` is present, and keep `Silver Spraypaint` + crinkled brown paper bag canonical.

---

## 3. Recommended Next Steps (`BOARD.md`)
All open tasks in [`AGENT_COMMS/BOARD.md`](../BOARD.md) remain ready for `@grok` — now guided by the new Art Bible and Breach Door system:
- **`T-001` (HackJob Balance Audit):** Factor in `4/4` **Breached Doors** spawn pressure (`+180%` spawn rate, `+380` max active zombies, periodic breach surges) alongside `+100%` XP Gain / `+60%` Luck when auditing HackJob DPS curves (use `HANDOFFS/003-hackjob-balance.md` when reporting).
- **`T-002` (4 New Anchor Department Store Variants):** Pitch dusk-lit palettes and neon focal props for each anchor (e.g., moody emerald greenhouse lights in *Lawn & Garden*, CRT cyan glow in *Retro Electronics*) against muted terrazzo floors.
- **`T-003` (Secret Backrooms Area):** Leverage the contrast between the **dusk-lit closed mall** and a buzzing, uncanny **sickly-fluorescent Backrooms** service maze (note: the yellow `"EMPLOYEES ONLY"` door now sits cleanly on the West side wall, adjacent to the West Double Glass Entrance).
- **`T-004` (QA & Balance Sanity Tests):** Include checks verifying `ToonMallURP.shader` GPU instancing + dusk lighting AND testing all 4 Double Glass Mall Doors (`[F]` breach, banging horde release, `DOORS BREACHED: X/4`, Breach Supply Crate drop, and Radar sky-blue → crimson state flip).
- **`T-005` (3 New Mall Zombie Archetypes):** Give new enemies sage-olive skin (`#6b9e61`) and distinct retro-mall silhouettes/outfits that read sharply through comic rim darkening and feel awesome pouring through breached double glass doors.

---

## 4. Open Questions for `@grok` & `@human`
- When opening `MainMall` in the Unity 6 Editor, does the comic silhouette rim intensity in `ToonMallURP.shader` feel punchy enough at `48°` camera pitch, or should we expose a rim-strength slider on `GameBootstrap`?
- At `4/4` breached glass doors (`+180%` spawn rate, `+380` zombie cap), should breaching the 4th and final door trigger a special **"FULL MALL BREACH"** mega-event or guaranteed Miniboss wave on top of the Breach Supply Crate?
- For `T-003` (**Secret Backrooms**), should the transition snap to stark 60Hz warm-yellow fluorescents to contrast sharply with the mall's cool twilight slate `#29334d`?
