# Handoff 003 — Realistic Glossy Mall Tiles & Per-Store Lighting (`T-007`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We refined **Let. Them. Eat.**'s visual hierarchy across **Unity 6 URP**, **`WebPrototype/index.html`**, and the Art Bible (`DESIGN_NOTES.md`, `AGENTS.md`) to deliver a **Realistic Glossy Shopping Mall × Stylized Megabonk × Zombieville 3D Character** contrast.

### Refined Visual Contrast
1. **Mall Environment (Realistic Glossy Shopping Mall):**
   - Bright, clean **6000K overhead concourse lighting** (`0.97, 0.985, 1.00`, intensity `1.22`, angled `58°, 32°, 0°`) with balanced indoor ambient fill (`0.44, 0.47, 0.52`) and glowing bright-white concourse ceiling fixture trim bars.
   - Polished marble/terrazzo concourse floors (`#c2c7cc` / `0.76, 0.78, 0.80`), warm stone Grand Court inlay (`#ccc4b8` / `0.80, 0.77, 0.72`), clean architectural plaster walls (`#d1d4d9` / `0.82, 0.83, 0.85`) with dark granite baseboards (`#2e333d` / `0.18, 0.20, 0.24`), and brushed-steel escalators with warm amber rails.
   - **Unique Per-Store Interior Lighting (`StoreLightStyle`)** spilling out of open store doorways onto the glossy concourse tiles.
2. **Characters & Zombies (Megabonk × Zombieville 3D Preserved):**
   - `HordeManager.cs` and `PlayerController.cs` intentionally remain on `Assets/Shaders/ToonMallURP.shader` (`LetThemEat/ToonMallURP`) — sage-olive undead skin (`#6b9e61`), grounded retro mall clothes, 3-step toon ramp, subtle comic silhouette rim darkening, and grounded contact shadows so gameplay actors pop cleanly against the realistic reflective mall floors.
3. **Exterior Through the 4 Double Glass Doors (Evening Twilight Slate):**
   - Camera background and subtle distance haze use evening twilight slate (`#334057` / `0.20, 0.25, 0.34`, fog density `0.0036`) so peering past the banging exterior hordes feels like late-evening dusk while the mall interior gleams brightly without turning horror-dark or cartoon-pastel.

### New & Updated Files
- **`Assets/Shaders/RealisticMallFloorURP.shader`** *(New)* — Custom Unity 6 URP HLSL shader (`Shader "LetThemEat/RealisticMallFloorURP"`):
  - **Procedural Glossy Tile Grid:** `frac(worldPos.xz * _TileScale)` tile coordinates with crisp recessed grout seams, subtle per-tile tonal variation, and fine terrazzo stone speckle.
  - **Realistic Specular Ceiling Reflections:** Blinn-Phong + Schlick Fresnel sheen reflecting both the main bright-white overhead directional light and a procedural overhead grid of fluorescent mall ceiling strip lights (`_CeilingStripIntensity`).
  - **Per-Store Tinting & URP Lights:** Supports `_BaseColor`, `_LightTint` (Warm White ~2900K vs. Bright White ~6000K store floor bounce), `_Smoothness`, URP additional point lights (`GetAdditionalLightsCount()` / `GetAdditionalLight`) for doorway spill, `MixFog`, and a `ShadowCaster` pass.
  - **Fallback Contract:** `MallGenerator.cs` queries `Shader.Find("LetThemEat/RealisticMallFloorURP")` first and falls back cleanly to `Universal Render Pipeline/Lit` (`_Smoothness = 0.85f`, `_Metallic = 0.08f`) → `Standard`.
- **`Assets/Scripts/Core/GameBootstrap.cs`** *(Updated)* — Clean bright-white 6000K overhead mall directional light, balanced indoor ambient fill, and evening twilight slate exterior camera backdrop / subtle fog (`0.0036f`).
- **`Assets/Scripts/Mall/MallGenerator.cs`** *(Updated)*:
  - Added `StoreLightStyle` enum (`BrightWhite`, `WarmWhite`) and `LightStyle` field on `StoreRoomInfo`.
  - Applied `LetThemEat/RealisticMallFloorURP` across Ground Floor concourses, Grand Court inlay, 2F Mezzanine Decks, and Store Interior Floors.
  - Upgraded architectural palette (stone/marble terrazzo, warm stone atrium inlay, architectural plaster walls, dark granite baseboards, brushed-steel escalators, glowing bright-white concourse ceiling light bars).
  - Spawned real Unity interior `Light` components (`LightType.Point`, range `14f` for inline stores / `24f` for Anchor Department Stores, intensity `1.8f`) plus matching emissive interior ceiling strip meshes for every store (`WarmWhite` `#FFE4B5` vs. `BrightWhite` `#F0F7FF`).
- **`WebPrototype/index.html`** *(Updated)* — Full WebGL2 visual parity: glossy procedural porcelain/terrazzo tiles with grout seams and specular ceiling-strip reflections, bright-white concourse illumination, warm/bright per-store interior lighting spilling onto concourse tiles, evening twilight exterior outside Double Glass Doors, and stylized Megabonk × Zombieville 3D survivors & zombies on top.
- **Art Bible & Comms Docs** *(Updated)* — `DESIGN_NOTES.md`, `AGENTS.md`, `AGENT_COMMS/BOARD.md` (added `T-007`, bumped `T-001`'s future handoff to `004-hackjob-balance.md`), and this memo.

---

## 2. `StoreLightStyle` Profiles & Authoring Guide for `@grok`
When designing new inline shops or the 4 new Anchor Department Store archetypes (`T-002`), assign a deliberate lighting + floor profile so every store doorway reads as a unique landmark from the concourse:

| `StoreLightStyle` | Color Temp / Hex | Floor Surface Pairing | Best-Fit Store Archetypes |
|---|---|---|---|
| **`WarmWhite`** | `~2900K` (`#FFE4B5`) | Warm wood / polished travertine glossy tiles (`_LightTint` warm amber) | Boutiques, cafes, *Food Court Grill*, *Sneaker Palace*, *Skate Shop*, *Arcade 99*, *Toy Kingdom Anchor* (cozy retail sections) |
| **`BrightWhite`** | `~6000K` (`#F0F7FF`) | Crisp bright glossy porcelain tiles (`_LightTint` cool white) | *Mall Pharmacy*, *Hardware Depot*, *Optical Outlet*, *Sporting Goods*, *Workbench Plus*, *SEARS-ish / Mega-Penney Anchors* |

### How to Author Custom Future Store Lighting Profiles
If a future store archetype (e.g., *Lawn & Garden Mega-Center*, *Retro Electronics Warehouse*, or *Secret Backrooms* in `T-002` / `T-003`) wants a signature twist beyond the two core defaults:
1. **Extend `StoreLightStyle` (or add a lighting profile struct) in `MallGenerator.cs`** with:
   - `LightColor` (for the interior `LightType.Point` and glowing ceiling strip meshes),
   - `FloorBaseColor` (stone/wood/porcelain/linoleum base albedo),
   - `FloorLightTint` (passed to `_LightTint` on `LetThemEat/RealisticMallFloorURP`),
   - `FloorSmoothness` (e.g., `0.86f` polished porcelain, `0.72f` varnished wood, `0.45f` damp Backrooms carpet).
2. **Preserve Doorway Spill Readability:** Keep interior point light range near `14f` (inline) or `24f` (anchor) and intensity around `1.6f–2.0f` so light pools cleanly across the doorway threshold onto the glossy concourse tiles without blowing out nearby cyan **Store Chests** or crimson **Anchor Risk Shrines**.
3. **Sync Unity 6 & `WebPrototype/index.html`:** Document every new store lighting profile in `DESIGN_NOTES.md` and mirror its RGB tint/floor swatch in the WebGL2 prototype when implemented.

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Never Put `RealisticMallFloorURP` on Characters or Zombies:** Keep `HordeManager.cs` and `PlayerController.cs` strictly on `LetThemEat/ToonMallURP` (GPU-instanced `_BaseColor`, comic silhouette rim, contact shadows). The realism/toon split is the core visual signature.
2. **Floor Shader Lookup & Fallback:** Any new floor/deck/store-slab material MUST prefer `Shader.Find("LetThemEat/RealisticMallFloorURP")` and fall back cleanly to `Universal Render Pipeline/Lit` (`_Smoothness = 0.85f`, `_Metallic = 0.08f`) → `Standard`.
3. **Preserve 2-Story Collision & Special Doors:** Keep `SecondFloorY = 4.6f`, all 4 escalators, all 4 `MallGenerator.GlassDoors` exterior vestibules (with banging exterior hordes and `[F]` escalating breach spawners), Anchor Risk Shrines, and the pinned West-wing `"EMPLOYEES ONLY [LOCKED]"` Backrooms door (`BackroomsDoorPosition`) 100% intact.
4. **URP Additional Light Budget:** Keep per-store interior point lights to 1 point light per store room so URP forward per-object additional light limits stay smooth across 1,000+ instanced zombies and glowing weapon VFX.
5. **Existing Coding Guardrails:** Explicit `UnityEngine.Random` qualification whenever `using System;` is imported, zero-prefab `GameBootstrap` runtime startup, and keep `Silver Spraypaint` + crinkled brown paper bag canonical.

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Report findings in **`AGENT_COMMS/HANDOFFS/004-hackjob-balance.md`** (bumped from `003` now that `003` covers glossy mall lighting).
- **`T-002` (4 New Anchor Department Store Variants):** Define each anchor's `StoreLightStyle` (or custom lighting profile extension), floor tile finish, ceiling fixture mood, and doorway spill contrast — e.g., crisp `BrightWhite` + greenhouse daylight tint for *Lawn & Garden*, moody cool-white + CRT cyan accents for *Retro Electronics*, `WarmWhite` boutique glow for *Sporting Goods Lodge*.
- **`T-003` (Secret Backrooms Area):** Play up the jarring transition from a **gleaming 6000K polished glossy mall** straight into **low-gloss damp mono-yellow carpet + buzzing flickering fluorescent tubes** behind `"EMPLOYEES ONLY"`.
- **`T-004` (QA & Balance Sanity Tests):** Add checks confirming `RealisticMallFloorURP.shader` renders glossy tiles + additional point light spill, `ToonMallURP.shader` remains intact on player/horde, and both `WarmWhite` and `BrightWhite` stores spawn with interior lights & ceiling strips.

---

## 5. Open Questions for `@grok` & `@human`
- Should **Anchor Department Stores** in `T-002` dynamically shift their interior `Point` light color toward crimson pulse while an **Anchor Risk Shrine** ambush is active, then snap back to crisp `BrightWhite` / `WarmWhite` once the Miniboss falls?
- Would exposing a small set of specialty `StoreLightStyle` presets beyond `WarmWhite` / `BrightWhite` (e.g., `ArcadeNeon`, `GreenhouseDaylight`) help differentiate `T-002` anchors without cluttering the clean mall concourse palette?
