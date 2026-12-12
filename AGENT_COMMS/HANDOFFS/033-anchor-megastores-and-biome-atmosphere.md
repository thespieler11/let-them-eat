# Handoff 033 — Wave H (`T-036`): 4 Procedural Anchor Megastore Themes, Living Stage 1–4 Biome Atmosphere & Concourse Micro-Architecture

[STATUS: DONE]

## Goal
Make the procedurally generated mall the undeniable visual star of **Let. Them. Eat.** across all 4 stages and every replay (`BOARD.md` `T-002` + user's *"the mall will make or break the game, lets make it beautiful and realist"*):
1. **4 Distinct Procedural Anchor Megastore Themes** so every anchor bay and every run features memorable big-box department landmarks.
2. **Stage 1–4 Living Biome Atmosphere & Lighting FX** so each stage feels alive, distinct, and atmospheric while staying locked at silky FPS (`DOMContentLoaded < 2.5s`, `gl.getError() === 0`).
3. **Concourse Micro-Architecture Polish** (retro 90s payphone kiosks, curved brass-and-wood benches, twin trash/recycling units, high hanging 2F mall promo banners) while preserving our beloved **extruded pillowed medium-gloss white ceramic floor tiles** verbatim.

---

## 1. Four Distinct Procedural Anchor Megastore Themes (`BOARD.md` `T-002`)
Every procedural mall layout (`LONG_SPINE`, `H_MALL`, `ASYM_CROSS`) assigns distinct big-box Anchor themes to its large anchor footprints (guaranteeing variety across a run, and ensuring all 4 themes are showcased cleanly):

1. **`ANCHOR_SEARS` — SEARS-ish Classic Megastore (Upgraded):**
   - **Exterior:** Classic cream-and-brass double-height fascia with bold backlit sign & player-breakable glass display bays.
   - **Interior Zones (4):**
     - *Appliance Row*: chunky white & brushed-steel refrigerators, front-load washers/dryers with circular glass doors.
     - *Bed & Mattress Gallery*: chunky framed display beds with quilted bedspreads, pillows & warm bedside lamps.
     - *Hardware & Tools*: bright-red rolling mechanics tool chests, workbench counters & vertical pegboards.
     - *Apparel Carousels*: circular chrome clothing racks with colorful hanging jackets/shirts.
   - **Floor:** Warm pale-terrazzo inlay (`MAT_TERRAZZO`) framed cleanly with `y` offset above slab (zero Z-fighting!).

2. **`ANCHOR_GARDEN` — Lawn & Garden Mega-Center:**
   - **Exterior:** Sunlit cedar-beam conservatory pergola fascia with green-and-gold signage & potted entry shrubs.
   - **Interior Props:**
     - Display platforms featuring chunky **red riding lawnmowers** (sculpted rounded hood, steering wheel, 4 rubber tires!) & **emerald wheelbarrows**.
     - Terracotta planter display tables with smooth rounded leafy shrubs & flower pots.
     - Stacked pallets of mulch/soil bags and cedar arch trellises with hanging fern baskets.
   - **Floor:** Warm sunlit stone-paver / terracotta-bordered terrazzo inlay.

3. **`ANCHOR_ELECTRONICS` — Retro 90s Electronics Warehouse (`MEGA-BYTES`):**
   - **Exterior:** Iconic cobalt-blue & electric-yellow 90s big-box electronics fascia with bold signage & glowing window TVs.
   - **Interior Props:**
     - **Wall-of-TVs Demo Bank:** tiered shelves of chunky 90s CRT televisions displaying glowing vibrant cyan/magenta/gold color-bar screens.
     - **PC & Monitor Aisles:** beige-and-teal desktop computer towers + chunky CRT monitors on demo tables.
     - **Hi-Fi Audio Pyramids:** matte-black floor speakers with brass woofer cones & glowing VU-meter strips + neon-trimmed central checkout island.
   - **Floor:** Sleek dark-slate speckled terrazzo inlay (`MAT_TERRAZZO` dark tint).

4. **`ANCHOR_SPORTING` — Sporting Goods Lodge (`APEX OUTDOOR`):**
   - **Exterior:** Warm timber-beam cabin-lodge gable arch fascia with hunter-green & amber signage.
   - **Interior Props:**
     - **Hardwood Court Inlay (`MAT_WOOD_PLANK`)** featuring a chunky freestanding basketball hoop & caged ball rack filled with orange basketballs.
     - **Kayak / Canoe Display Cradles:** smooth tapered bright-red & yellow kayaks resting on timber racks.
     - **Camping & Fitness Zone:** pitched dome display tent with warm glowing camp lantern inside + chrome weight bench & dumbbell rack.

**Anchor Navigation & Visual Guardrails:**
- Wide, clear zombie-navigable aisles (minimum `4.5u` lane width around islands).
- Player-only breakable storefront glass panels with window displays; respects store-front camera cutaway (zero camera obstruction!).
- Interior floor inlays sit cleanly (`+0.025u`) with no Z-fighting against concourse tiles.

---

## 2. Stage 1–4 Living Biome Atmosphere & Lighting FX
Lightweight GPU-friendly ambient systems (`pool <= 40` instanced particles/fixtures per stage, zero frame stutter):
- **Stage 1 — Classic 90s Mall (Golden-Hour Atrium):**
  - Gently drifting warm golden dust motes floating through skylight sunbeams (`~28` soft additive motes).
  - Subtle expanding translucent turquoise water ripple rings around the Grand Court marble fountain jets.
- **Stage 2 — Black Friday Night Mall (Midnight Holiday Sale):**
  - Gentle drifting **winter snowfall particles** visible beneath the starry vaulted skylights & drifting slightly inside breached exterior doorways (`~36` soft snow specks).
  - **Twinkling Holiday String Garlands** draped cleanly along the 2F mezzanine brass railings (alternating warm gold, festive crimson, emerald & ice-blue glowing bulbs gently alternating phase!).
- **Stage 3 — Abandoned Flooded Mall (Stormy Overgrown Ruin):**
  - **Animated Ceiling Water-Drip Drops** falling onto the organic flooded floor puddles and spawning expanding soft white ripple rings (`~18` active drops/ripples).
  - **Overgrown Moss & Hanging Vine Tendrils** draped organically from 2F balcony railings & vaulted skylight arches (sculpted smooth green strands, zero blocky cubes).
  - Subtle slow overcast sky shimmer (gentle distant storm glint in skylight skybox — never harsh strobe!).
- **Stage 4 — Employees-Only Backrooms Wing (Industrial Maintenance Hell):**
  - **Subtle Ballast-Flicker Fluorescent Tubes** along overhead service ceiling troughs (gentle `<= 12%` brightness modulation so it feels authentically eerie without ever causing discomfort!).
  - Overhead red & industrial-yellow **exposed HVAC ductwork pipes**, black-and-yellow caution bollards near service corners, and humming electrical junction boxes emitting occasional tiny warm amber spark puffs.

---

## 3. Concourse Micro-Architecture Polish
Enhance the long dead-rising-scale concourses while keeping the extruded pillowed medium-gloss white ceramic concourse tiles 100% intact and spacious for horde kiting:
- **Retro 90s Payphone Kiosks** mounted neatly against concourse pillar alcoves (chunky dark-slate acoustic hood, brushed-chrome handset + keypad plate, tiny backlit `"PHONE"` header).
- **Curved Brass-and-Hardwood Mall Benches** flanking center concourse planters (matching `MAT_WOOD_PLANK` + brushed brass legs).
- **Twin Trash & Recycling Receptacles** placed along wall edges (non-blocking).
- **High Hanging 2F Concourse Promo Banners** (`y ~ 11.2u..13.5u`, high above player sightlines, never blocking camera!) displaying crisp stage-themed mall graphics (`"GRAND SALE"`, `"2F GALLERY"`, `"MEGA DEALS"` — strictly ZERO `"LET. THEM. EAT."` copy!).

---

## 4. Debug & Automated Verification Hooks
### WebGL2 (`window.__LTE_DEBUG__`):
- `getMallArchitectureState()` → `{ anchorThemes: [...], anchorCount, stageIndex, biomeName, activeAtmosParticles, holidayBulbsCount, vineStrandsCount, hvacPipeCount, payphoneCount, promoBannerCount, ceramicTilesPreserved: true }`
- `teleportToAnchor(index)` — teleports P1 cleanly right in front of Anchor `index` facing into the open store entrance for crisp close-up Playwright inspection!
- `setStageForInspection(stageIdx)` — rebuilds the active mall into Stage `1..4` with its skybox, biome palette, Anchor set, and living atmosphere FX so all 4 stages can be visually audited in one run!

### Unity 6 (`Core/GameManager.cs`, `Data/GameData.cs`, `Mall/MallGenerator.cs`):
- `AnchorTheme` enum (`SearsMegastore`, `LawnAndGarden`, `RetroElectronics`, `SportingLodge`) + procedural interior zone builders in `Mall/MallGenerator.cs` using `ProceduralOrganicMesh` & URP materials (preserving `RealisticMallFloorURP.shader` extruded white ceramic tiles verbatim!).
- Living Stage 1–4 atmosphere controller (`Mall/MallAtmosphereController.cs` or clean section in `Mall/MallGenerator.cs`) spawning golden dust motes + fountain ripples (Stage 1), snowfall + twinkling 2F holiday garlands (Stage 2), ceiling drip ripples + hanging vines (Stage 3), gentle fluorescent ballast flicker + overhead HVAC ductwork + spark boxes (Stage 4), plus retro payphone kiosks & high 2F promo banners.
- `MallArchitectureDebugState` struct + `DebugGetMallArchitectureState()` + `DebugSetStageForInspection(int stageIdx)` on `GameManager`.

---

## 5. Worker Ownership & Invariants
- `arch33-web`: `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/let_them_eat_3d.html` + byte-identical `/home/antigravity/LetThemEat/WebPrototype/index.html`.
- `arch33-unity`: `/home/antigravity/LetThemEat/Assets/Scripts/**` (only — do NOT break shader CBUFFER parity).
- `arch33-docs`: `DESIGN_NOTES.md`, `AGENTS.md`, `TASKS.md`, `META_PROGRESSION.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md`, `AGENT_COMMS/HANDOFFS/033-anchor-megastores-and-biome-atmosphere.md`.
- `arch33-verifier`: Full Playwright QA (75+ assertions across Solo, 2P Co-op, Mall Elites, Flash Sales, Steam UX, AND all 4 Anchor Megastores + all 4 Stages + `runBalanceSimulation().passed === true`, `0` external CDNs, `DOMContentLoaded < 2.5s`, `gl.getError() === 0`) + **6 live `1280×720` Playwright screenshots inspected via `view_file`** (Anchor Lawn & Garden, Anchor Retro Electronics, Anchor Sporting Lodge, Stage 2 Black Friday Night snowfall & holiday garlands, Stage 3 Flooded vines & ceiling drip ripples, Stage 4 Backrooms HVAC & fluorescents), Unity 6 static audit, docs check, commit & push to `origin/main`.
