# 022 — Focused Proximity Minimap, Stage-Paced HackJobs, Smooth Look-Follow Camera, Wider Populated 2nd Floor & Player-Breakable Glass Storefronts  [DONE — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User playtest feedback (all 5 high-impact items):
1. "minimap is too small and unreadable, it should focus on closer proximity. it should not show zombies. Only item boxes, the exit, and boss zombies."
2. "in my test I became too powerful to early and had 4 hackjob weapons, which realistically should be what stage 4 equipment should be consisting of, so I became too powerful too early."
3. "The camera also is not good still, the camera needs to follow the player in the direction they are looking."
4. "The mall second floor needs work too, far too narrow and no zombies spawn up there."
5. "Store fronts need more glass fronts with items on display and glass that is breakable by the player (not the zombies)."

## 1. Larger, Closer-Proximity, Signal-Only Minimap
- **Bigger & crisp**: enlarge minimap to **`172×172px`** (thick `4px` `#14121d` ink border + hard comic shadow, clean dark-ink background with crisp light-gray walkable corridor/rotunda/store outlines).
- **Closer proximity zoom centered on the player**: render a **`~72u` world radius** centered on the player (so nearby corridors, doorways, and rotundas are large and immediately readable instead of shrinking the whole `500×500` map into a tiny unreadable square!).
- **Strict Icon Filtering (NO Regular Zombies!)**:
  - **REMOVE** all regular zombie dots from the minimap!
  - **ONLY draw**:
    1. **Player marker** (centered directional arrow pointing along look/aim direction),
    2. **Item boxes / Supply Chests & Crates** (bright gold/amber chunky box icons),
    3. **Stage Exit Door** (bright emerald/gold pulsing marker — clamped to the minimap rim with a subtle pointer when outside the `72u` proximity radius so you can always navigate to it!),
    4. **Boss Zombies ONLY** (Stage Bosses, Minibosses, and Overtime Masterminds — pulsing crimson/violet skull/diamond icon, clamped to rim when active outside `72u`).

## 2. Stage-Paced HackJobs & Tighter Progression (Stage 4 = Full HackJob Build!)
Prevent players from getting 4 HackJobs on Stage 1:
- **Slower, meatier XP curve**: raise initial `xpToNext` to `24` (scaling `Math.floor(xpToNext * 1.32 + 14)` per level) so a 10-minute Stage 1 puts an average player around Lv. 7–10 instead of Lv. 25+.
- **Higher HackJob forging requirements**:
  - Base weapon must be **Lv. 5+** (up from Lv. 3+) AND catalyst item must be **Lv. 3+** (up from Lv. 1+!) before a HackJob evolution appears in drafts!
  - For `Guns Goro`: `Brass Knuckles` weapon **Lv. 5+** AND `Guns Trikimbo` item **Lv. 4+**.
  - Result: Stage 1 is core weapons & hunting catalysts (0–1 HackJob if super lucky/crafty), Stage 2 = 1–2 HackJobs, Stage 3 = 2–3 HackJobs, **Stage 4 = full 3–4 HackJob endgame build**!
- Enforce strict `MaxWeaponSlots = 2` / `MaxItemSlots = 4` invariant everywhere (no bug can ever grant >2 weapons!).

## 3. Smooth Look-Direction Follow Camera (`CAMERA_CONFIG` / `CameraConfig`)
Make the camera genuinely follow **where the player is looking** without causing motion sickness:
- **Smoothly orbit `camYaw` toward the player's LOOK / AIM direction** (NOT erratic WASD strafing!):
  - In **Manual / Mouse / Right-Stick aim**: smoothly align `camYaw` behind the player's look/aim vector so the camera looks forward down the corridor in the exact direction you're pointing!
  - **Anti-motion-sickness smoothing**:
    - Soft **`18°` angular deadzone** around current camera forward so tiny mouse micro-movements NEVER jiggle the camera.
    - Calm, butter-smooth exponential angular follow (`lookFollowSpeed ≈ 1.65 rad/s`, clamped max angular rate `<= 1.9 rad/s`) so turning feels fluid and cinematic rather than dizzying/whippy!
    - Comfortable angled 3rd-person follow behind the player (`camY ≈ 10.4` above current floor, `pitch ≈ 31°`, `dist ≈ 17.5`, gentle `~2.2u` forward look-ahead along look direction), staying cleanly below `Floor2Y = 14.5` on Floor 1 with zero height bobbing!
    - Manual `Q`/`E`/`LB`/`RB`/RMB-drag still works as a temporary override (`manualOverrideHoldSec = 2.0s`).

## 4. Wider, Teeming 2nd Floor (Walkways + Active 2F Zombie Spawning!)
- **Much wider 2nd-floor walkways**:
  - Widen 2F corridor-perimeter walkways from `5.2u` → **`9.2u`** wide (giving genuine room for fighting, weaving, and Segway riding while keeping the `34u`-wide corridor center open!).
  - Widen 2F circular rotunda perimeter ring balconies to **`8.5u`** wide, and expand central Grand Court 2F balconies (`mezOuter = 44u`).
  - Keep hoppable `0.92u` glass railings (`IsRailing` / `isRailing2F`) along inner open edges and keep all 2F decks/railings in `UpperFloorOccluders` / 2F sightline culling.
- **Populated 2nd-floor Romero zombies**:
  - Actively spawn Romero zombies **ON Floor 2** (`y = Floor2Y = 14.5`) across the Grand Court 2F balconies, 2F corridor walkways, and 2F rotunda rings!
  - Seed initial 2F zombie packs when each stage starts (e.g. `~18–24` zombies already shambling on Floor 2!) AND route `~25%` of ongoing wave spawns to Floor 2 (ramping up to `~55%` when the player is on Floor 2!) so Floor 2 is always alive, dangerous, and primed for hilarious `RailingDiver` splat drops when you hop down!

## 5. Glass Storefronts with Window Displays & Player-Breakable Glass (NOT Zombie-Breakable!)
- **Wide commercial glass storefronts**: give non-gated inline stores large translucent plate-glass display windows flanking their entrances (with slim aluminum mullions).
- **Window displays behind the glass**: inside every storefront window bay, place a raised display plinth with colorful themed merchandise visible right from the concourse (mannequin/clothing racks, stacked toy boxes, guitars/records, arcade screens, sports gear, books, tools).
- **Player-Breakable ONLY (`StorefrontGlass` / `storefrontWindows`)**:
  - Each glass window panel has light HP (`~25–35 HP`) and shatters on **player gunfire, explosives, melee, sliding into it, or Segway ramming**!
  - Shattering bursts into sparkling cyan/white glass shards + crisp **`SFX.glassShatter` / `AudioSynth.PlayGlassShatter()`** crash SFX, disables that window's collision wall, and opens a walkable shortcut right through the broken storefront window!
  - **Zombies CANNOT damage or break storefront glass** (glass stays solid to zombies until the player smashes it!).

## 6. Debug Helpers & Parity
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getMinimapConfig()` -> `{sizePx: 172, proximityRadius: 72, showsRegularZombies: false}`
  - `getFloor2Stats()` -> `{walkwayWidth: 9.2, floor2ZombieCount}`
  - `getStorefrontWindows()` -> `{total, intact, broken}` + `breakNearestWindow()`
  - `getHackJobRequirements()` -> `{minWeaponLevel: 5, minCatalystLevel: 3}`
- Keep ALL standing invariants (zero blocking Tailwind CDN / instant offline boot, extruded pillowed medium-gloss white ceramic tiles, 4 biomes/stages + Stage Exit Bosses, non-respawning Food Court meals, 4× `34u` daytime one-way exterior doors + `LET. THEM. EAT. LEEEEEADDDDD` banner, airtight containment, pitch-black outside void, dynamic blood + footprints, KayKit CC0 models, 4 portraits, Control Room, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`).
