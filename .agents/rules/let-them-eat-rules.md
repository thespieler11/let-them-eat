---
trigger: always_on
description: Always-on Steam-shipping workflow, Unity 6 URP + WebGL2 parity, beginner-friendly communication, and core game design invariants for Let. Them. Eat.
---

# Let. Them. Eat. — Project Rules & Steam-Shipping Workflow

These rules apply automatically to every task in this repository so development stays beginner-friendly, bug-resistant, and focused on shipping **Let. Them. Eat.** to Steam.

---

## 1. Engine Stack & Dual-Target Parity
- **Primary Shipping Engine:** **Unity 6 (`6000.0.28f1`, URP, C#)** under `Assets/Scripts/` and `Assets/Shaders/`.
- **Rapid Playtest Prototype:** Single-file **WebGL2** prototype in `WebPrototype/index.html` (pure WebGL2 + inline SVG icons/favicon — **no external 3D engine CDNs**).
- **Keep Core Mechanics in Sync:** Whenever you add or rebalance a core gameplay feature (weapons, HackJobs, items, doors, shutters, Food Courts, rarities, controls), update both Unity 6 and `WebPrototype/index.html` — or clearly note why a change is Unity-only (e.g., URP Reflection Probes, Steamworks.NET, Input System).
- **Preserve the Canonical Visual Contrast:**
  - **Mall Architecture (Dead Rising 1 Willamette Parkview Glossy Mega-Mall):** `Assets/Shaders/RealisticMallFloorURP.shader` (and WebGL2 `MAT_GLOSSY_TILE`) renders **chunky beveled glossy white ceramic tiles** (`#f2f4f7`, recessed dark-gray `~4–5%` grout seams, `smoothstep` normal-perturbed beveled edges catching crisp glossy highlights) with **non-repetitive zone/hash-varied ceiling reflections** (Grand Court skylight bays, varied corridor light panels/warm pools, and unlit/reflection-free dark bays). Inline stores each have distinct facade/floor colors, `WarmWhite` (`~2900K`) vs. `BrightWhite` (`~6000K`) lighting, and themed procedural interior props. Outside all 4 full-width `24u` exterior glass doors sits a visible sunlit **daytime exterior parking lot** (asphalt, stall lines, curbs, cartoon parked cars, lamp posts, daytime sky).
  - **Characters, Mini Cartoonish Weapons, VFX, Blood & Coins (Megabonk × Zombieville 3D Stylized):** `Assets/Shaders/ToonMallURP.shader` (3-step cel shading + comic silhouette rim + contact shadows) keeps survivors, chunky mini cartoonish 3D weapons, juicy bullet/explosion VFX, crimson cartoon blood bursts/floor decals, **spinning gold XP coins**, and the 1,000+ GPU-instanced Romero horde popping crisply against the glossy white tiles.

---

## 2. Beginner-Friendly Communication & Small Steps
- **Plain-Language Explanations:** Explain every change in clear, everyday English — say *what* changed and *what the player will see or feel*, avoiding unnecessary jargon walls.
- **Small, Testable Steps:** Break features into bite-sized increments that can be verified right away in Unity Play Mode or `WebPrototype/index.html`.
- **Root-Cause Bug Summaries:** Whenever you fix a bug, explain the **root cause in 1–2 short sentences** so the creator builds lasting intuition for the codebase.

---

## 3. Check Up-to-Date Docs Before Coding (Context7 MCP)
- Before using any unfamiliar **Unity 6**, **URP 17**, **Unity Input System**, or **Steamworks.NET** API, look up current official documentation first (**use Context7 MCP when connected**).
- Never guess Unity 6 method signatures or rely on deprecated Unity 2020/2021 patterns (e.g., outdated `Graphics.DrawMeshInstanced` setups, legacy lighting APIs, or old URP HLSL includes) when Unity 6 / URP 17 equivalents exist.

---

## 4. Keep Tunable Gameplay Values Data-Driven
- Never bury balance or feel numbers as scattered magic numbers inside combat loops or UI code.
- Keep tunable values cleanly structured in **`Assets/Scripts/Data/GameDatabase.cs`** / **`GameData.cs`** ScriptableObjects (and matching config tables in `WebPrototype/index.html`):
  - Mega-mall scale (`MallScaleConfig`: `HalfExtent = 196`, `Floor2Y = 8.8`, `wellHalf = 18.0`, `mezOuter = 31.0`, `wingHalfW = 12.0`, 4 full-width `24u` corridor-end exterior doors, `MallNavGrid` `~3.4–3.8u` cells), dynamic below-2F camera (`CameraConfig` / `CAMERA_CONFIG`), and Romero slow shamblers (`RomeroZombieConfig` / `ROMERO_ZOMBIE_CONFIG`, `1.4–3.1 u/s`)
  - Weapon & HackJob damage, fire cooldowns, projectile speed, pierce, knockback, area
  - Survivor base HP, move speed, hop height / jump count (`0` extra jumps by default), fall-damage resistance, passive scaling
  - Enemy & miniboss HP, speed, damage, breach spawn scaling
  - Security shutter HP (`360 HP`), Food Court heal values (`+25` / `+35` / `+40` / `+50 HP`), low obstacle heights (`0.78u` planters, `0.85u` fountain rim, `0.92u` 2F railings), 2F fall-damage threshold (`drop >= 3.2u`, capped `~24–32` HP before cushioning), and cheeky rarity multipliers (`1.0x` → `3.0x`)
  - Control style & gamepad tunables (`autoConeHalfAngleDeg = 90`, `autoTargetRange = weapon.range`, `autoSpreadTargets = true`, `triggerThreshold = 0.3`, `aimDeadzone = 0.25`, `showAutoCone = true`, defaults `aimMode = AUTO`, `manualAutoFire = false`)

---

## 5. Non-Negotiable Unity 6 & `DESIGN_NOTES.md` Invariants
Always read `DESIGN_NOTES.md` and `AGENTS.md` before making architectural or gameplay changes, and never violate these invariants:

1. **Zero-Setup `GameBootstrap.cs`:** Pressing Play from an empty scene containing `GameBootstrap` must always build a complete playable run with **zero broken prefab references** and **zero mandatory external binary assets**.
2. **No `Random` Ambiguity:** Whenever a C# file has both `using System;` and `using UnityEngine;`, **always** qualify `UnityEngine.Random` explicitly (reserve `new System.Random(seed)` strictly for deterministic procedural mall generation).
3. **Height-Aware 2-Story Collision:** Always pass entity `y` into `MallGenerator.ResolveWallsXZ(x, z, radius, y)` and `MallGenerator.SampleFloorHeight(x, z, out normal, y)` so Floor 1 (`Y = 0`) and Floor 2 (`Floor2Y = 8.8f` / `FLOOR2_Y = 8.8`) never collide with each other.
4. **Strict Permanent Loadout Caps (`2/2` Weapons & `4/4` Items) & Slot-Free Chest Pickups:**
   - Survivors hold at most **2 Weapons** and **4 Items** (`MaxWeaponSlots = 2`, `MaxItemSlots = 4`).
   - Picked gear is permanent; slots only free up when forging a **`Weapon + Catalyst → WEAPON` HackJob** (replaces base weapon in-place at `Lv. 1`, consumes catalyst freeing 1 item slot) or a **`Weapon + Catalyst → ITEM` HackJob** (`HUNKY SUIT`, `NanoTech`, `GOD'S GIFT`, `Guns Goro` — consumes BOTH the weapon [freeing its weapon slot] and the catalyst, equipping the item in 1 item slot at `Lv. 1`). **`Guns Goro`** requires `Brass Knuckles` (weapon, `Lv. 3+`) + `Guns Trikimbo` (item, `Lv. 3+`).
   - **Small Stackable Pickups ("Snacks & Trinkets")** come **ONLY from Store Chests**, take **zero** loadout slots, and stack unlimited on the HUD; **XP level-ups** still draft weapons/items (slot-aware) and **Minibosses** still drop 3-choice crates. Gated/shuttered stores stay **destructible `360 HP` steel shutters** holding extra chests (3×) — **NOT** charge shrines.
   - Chests & level-up drafts must stay **slot-aware** (never offer unowned weapons at `2/2` or unowned items at `4/4`).
   - Preserve the exact cheeky 5-tier rarity labels: `Common`, `Decent`, `Good`, `Nice`, **`Oh wow.`** (including the period!).
5. **Zero Passive HP Regen (`HUNKY SUIT` Exception) & Finite Food Court Healing:**
   - By default, survivors have **zero passive HP regen**, **zero lifesteal/kill-healing**, and **zero free instant heals** from Max HP items, pickups (`Band-Aid Box`), or tomes.
   - **Deliberate User-Approved Exception:** The **`HUNKY SUIT`** (`SMG + Bong` → ITEM HackJob) slowly regenerates HP (`≈0.5 HP/s` at Lv. 1, scaling with rarity) + decent armor — keep regen very slow, still **zero lifesteal**, and keep Food Courts as the primary heal.
   - The 2 dedicated **Food Courts** (`1F` & `2F`) must have **strictly ZERO Store Chests / ZERO Risk Shrines** and stock finite one-time food pickups that are **never wasted at full HP** (`HP < MaxHP` check) and vanish permanently once eaten.
6. **Dynamic Below-2F Camera, Dual Control Styles (`AUTO AIM` & `MANUAL TWIN-STICK`), Gamepad Support & Grounded Mild Hop / 2F Fall Damage:**
   - Keep the damped **Dynamic Below-2F Camera** (tracks below `FLOOR2_Y - 1.1` on Floor 1 overhangs/wings/stores, glides higher in the open Grand Court, elevates above 2F upstairs, with zero-occlusion escalator/2F sightline culling and `Q`/`E`/RMB or `LB`/`RB` yaw) and **two persisted control styles** (`localStorage` `lte_controls_v1` in WebGL2; `PlayerPrefs` in Unity; switchable live via **`T`** / **`Back`** and Manual Auto-Fire via **`Y`** / gamepad **`Y`**, plus Character Select & Pause menus):
     - **`AUTO AIM` (default):** Each weapon auto-fires at the closest living zombie in a `180°` forward cone (`±90°` of facing, `autoSpreadTargets = true` optional 2nd-target spread for non-piercing/non-AoE dual weapons), with a faint floor cone + target indicator and instant manual trigger override while holding `RT` / `LMB` / Arrow Keys.
     - **`MANUAL TWIN-STICK`:** Independent 360° aiming (`RS` / Mouse) and trigger firing (`RT` > `0.3` / `LMB` / Arrow Keys), plus an optional **Auto-Fire** toggle (default `OFF`) that pulls the trigger automatically whenever aim input is active.
   - Preserve standard Gamepad support (`LS` move, `RS` aim, `RT` fire, `A` hop, `B` slide, `X` interact `[F]`, `Y` manual auto-fire, `LB`/`RB` camera yaw, `Back` mode toggle, `Start` pause) and keep both control styles working identically while riding Mall Cop Segways.
   - **Mild Grounded Hop (`Space` / `A`):** Single low hop (~`1.38` units apex; `0` extra jumps by default on all 4 survivors) tuned to vault low mall obstacles — **Grand Court Fountain border rim (`0.85u`)**, **concourse planters/benches (`0.78u`)**, and **2nd-floor balcony railings (`0.92u`)** — never floaty multi-jump moon physics. Keep player spawns clear of the Grand Court Fountain rim.
   - **2nd-Floor Fall Damage:** Hopping over a 2F balcony railing down to 1F (`drop >= 3.2u` from `FLOOR2_Y = 8.8`) deals tactical Fall Damage capped at **~`24–32` HP** before cushioning (never instant-kill, meaningful under finite Food Court healing). Normal flat hops and fountain/planter hops MUST deal `0` fall damage. Grounded fall-cushioning stays on **Nitro Cart Wheels** (`+35%` Airborne Damage, `+20%` Slide Boost, `-30%` Fall Damage).
7. **Preserve Signature Comedy & Hooks:** Keep canonical icon gags intact (**Silver Spraypaint** with crinkled brown paper bag, **Guns Trikimbo** crude *MW2* Xbox 360 box parody, **Guns Goro** 4-armed smoking-guns torso) and never strip unrelated comments or `TODO(Backrooms)` hooks.
8. **Mall Cop Segways (World Vehicles, Finite Battery & Mounted Restrictions):** Segways are **world vehicles, never weapons, items, or pickups** (never consume a `2/2` weapon or `4/4` item slot). Each Segway's battery drains **only while mounted** and **never recharges** (dead husk at `0%`); **hop and slide remain disabled while mounted**; never spawn Segways inside gated stores or Food Courts; keep tunables data-driven (`SegwayConfig` / `SEGWAY_CONFIG`).
9. **No Ammo Mechanic (Unlimited Ammo for Every Weapon):** No ammo mechanic. Unlimited ammo for every weapon. Never add ammo counts, magazines, reloads, ammo pickups, or "out of ammo" states anywhere in code, HUD, docs, items, or icons — weapons are paced strictly by fire-rate / cooldown. *(The `'GUNS & AMMO'` gated storefront sign may stay as pure decorative flavor text, with zero ammo loot.)*
10. **Dead Rising Mega-Mall, 4 Always-Present Full-Width `24u` Daytime Exterior Doors & Strict One-Way Player-Trapped Threshold (`HANDOFFS/016`):**
    - Keep the Dead Rising 1 (Willamette Parkview) mega-mall scale (`HalfExtent = 196`, long 4-way cardinal corridors stretching to `±176`, 2 Anchor Dept Stores branched off corridor sides so they **never** replace or block any exterior door).
    - **Always 4 Full-Width `24u` Exterior Glass Doors + Visible Daytime Exterior:** All 4 cardinal corridor ends MUST have a full-width (`24u = wingHalfW * 2`) commercial glass entrance bank looking out onto a sunlit **daytime exterior parking lot** (asphalt, stall lines, curbs, parked cartoon cars, lamp posts, daytime sky).
    - **Strict One-Way Player-Trapped Threshold:** **The player (and Segways) can NEVER exit the mall**, even when exterior glass doors are wide open! Always enforce a permanent **player-only invisible threshold blocker** along each exterior door's inner edge (`±doorThreshold`) in player & Segway movement/wall resolution while allowing zombies spawned outside in the daytime parking lot to shamble **inward** freely.
    - **Store Personalities, Chunky Beveled White Tiles & Juice:** Preserve distinct store personalities with themed interior props, chunky beveled glossy white floor tiles (`#f2f4f7`) with non-repetitive zone/hash-varied ceiling reflections, mini cartoonish 3D weapons + muzzle/tracer/explosion VFX + crimson cartoon blood bursts/floor decals, and **spinning gold XP coins** with coin-clink SFX (replacing diamond XP gems).
11. **Chunky Minimal Cartoon UI & Strict Copy Rule (`HANDOFFS/015`):** Use solid `4px` `#14121d` ink borders, hard comic drop-shadows, zero glassmorphism/`backdrop-blur`/external font CDNs, stripped active HUD, and Pause menu controls cheat-sheet. Never put `"LET. THEM. EAT."`, `"Serve 'em lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or cheesy food puns in menus/buttons/HUD/game-over — reserve **`LET. THEM. EAT. LEEEEEADDDDD`** exclusively for the full-screen comic impact banner when all `4/4` exterior glass doors are breached.

---

## 6. Git Discipline & Scope Guardrails
- **Follow `TASKS.md`:** Work through the Steam Launch Roadmap in `TASKS.md` (and check `AGENT_COMMS/BOARD.md` when coordinating with `@grok`).
- **Ask Before Adding Scope:** If a cool new idea isn't on `TASKS.md`, **ask first** before building it — or park it cleanly in `DESIGN_NOTES.md` / `AGENT_COMMS/BOARD.md` so the Steam release stays on track.
- **Commit Verified Milestones:** Commit to Git after each **verified working milestone** with a clear, descriptive commit message (e.g., `Add Unity Input System twin-stick gamepad controls`). Never commit broken or untested code to `main`, and only push to remote when requested or following the active branch workflow.
