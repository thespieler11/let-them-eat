# DESIGN_NOTES.md — *Let. Them. Eat.* Living Game Design Document

> *"They want brains. Serve 'em lead."*
> Living design doc shared by **@human**, **@antigravity**, and **@grok**.

---

## 1. Pillars & Tone
- **Sunlit 90s Megamall Chaos (Evolved → Dusk-Lit Arcade Mall):** Grounded 90s megamall terrazzo, late-evening skylight ambience, glowing neon storefronts, and chunky low-poly arcade toon visuals — high-readability action contrasting both blinding daytime pastels and pitch-black horror.
- **Kinetic 3D Movement (Megabonk DNA):** Multi-jumping over doorway swarms, slope-boosted escalator slides, and tactical balcony drops from Floor 2 down to Floor 1.
- **Skillful Twin-Stick Gunplay:** Manual 360° aiming and firing from an elevated overhead perspective so positioning, kiting, and doorway choke-points feel crisp and deliberate.
- **Jury-Rigged "HackJob" Escalation (Survivor.io DNA):** Start with grounded hardware/mall-armory weapons; duct-tape mall catalysts onto them to evolve absurd, screen-melting contraptions.

---

## Art Direction: Megabonk × Zombieville 3D (Dusk-Lit Mall Arcade Toon)
> **Canonical Visual Guide** (supersedes early bright-pastel prototype values across both Unity 6 URP and `WebPrototype/index.html`).

- **Mood & Lighting:** **Dusk / late-evening closed mall** — moody twilight ambience with warm skylight key lighting and cool slate bounce fill. **NOT** super bright daytime pastels, and **NOT** pitch-black survival horror. Every silhouette, doorway, escalator slope, and enemy pack must read instantly at 48° overhead camera height.
- **Canonical Palette Reference:**
  | Surface / Element | Hex / Color Reference | Role & Readability Rule |
  |---|---|---|
  | **Twilight Slate Sky / Fog** | `#29334d` | Dusk skybox/camera backdrop and subtle atmospheric distance haze (`#2e3852`). |
  | **Muted Terrazzo Slate Floors** | `#575e70` | Concourse & mall floor base — dark enough for glowing combat VFX and loot to pop cleanly. |
  | **Warm Sandstone Atrium** | `#736b61` | Central Grand Court hub flooring, anchored by muted slate-teal fountain accents and mid-gray architectural walls. |
  | **Brushed-Steel Escalators** | Steel `#3d4557` + **Warm Amber Rails** | Clear verticality landmarks connecting 1F ↔ 2F without glaring white bloom. |
  | **Zombieville 3D Zombie Skin** | `#6b9e61` *(Sage-Olive)* | Distinct chunky cartoon undead paired with **grounded retro mall clothing** (burgundy, faded denim, olive, mustard, navy mall-cop) — avoid neon highlighter shirts. |
  | **High-Contrast Glowing VFX** | Neon cyan, blazing orange, crimson | Storefront neon signage, orange muzzle flashes, Dragon's Breath fire puddles, cyan **Store Chests**, and crimson **Anchor Risk Shrines** carry the scene's highest saturation and emissive punch. |
- **Shader & Rendering Rules (`Assets/Shaders/ToonMallURP.shader` & WebGL2 parity):**
  1. **3-Step Stylized Toon Shading:** Crisp cel-lit key band (warm late-evening skylight), mid-tone step, and cool twilight shadow fill — no muddy realistic PBR specular washout.
  2. **Subtle Comic Silhouette Rim Darkening:** Fresnel/view-angle edge darkening gives characters, props, and zombies a clean Zombieville 3D comic outline feel without heavy post-process line boil.
  3. **Procedural Floor Tiles:** Subtle geometric terrazzo/grid tiling on mall floors so movement speed, jump distance, and escalator alignment stay readable.
  4. **Contact Shadows:** Grounded drop/contact shadows beneath survivors, zombies, and pickups so multi-jumping and 2F balcony drops always read clearly in 3D space.
  5. **GPU Instancing Contract:** Unity materials must use `Shader "LetThemEat/ToonMallURP"` (with `Universal Render Pipeline/Lit` fallback) supporting `#pragma multi_compile_instancing` and per-instance `_BaseColor` via `MaterialPropertyBlock` for 1,000+ horde rendering.

---

## 2. 2-Story Procedural Megamall (Woodfield Mall / Mall of America Vibe)
Every run generates a fresh seeded 2-story layout (`MallGenerator.cs` & `WebPrototype/index.html`):
- **Floor 1 (`Y = 0`):**
  - **Grand Court Atrium:** Central skylight hub with fountain pad and 4 two-story support columns — high visibility, wide kiting lanes.
  - **4 Randomized Concourse Wings (N/S/E/W):** Variable-length hallways lined with **enterable inline stores** (`HARDWARE DEPOT`, `SPORTING GOODS`, `SNEAKER PALACE`, `ARCADE 99`, `PAINT & AUTO`, `FOOD COURT GRILL`, etc.).
  - **Doorway Funnel Risk/Reward:** Every inline store holds a glowing cyan **Store Chest** tucked in the back. Ducking inside funnels the chasing horde straight through the storefront doorway — blast through, multi-jump over heads, or slide out!
- **Floor 2 (`Y = 4.6`):**
  - **Wrap-Around Mezzanine Balcony Ring:** Overlooks the entire Grand Court, housing **2F North & South Overlook Kiosk** chests.
  - **4 Criss-Cross Sloped Escalators:** Connect Floor 1 ↔ Floor 2 along `+Z`, `-Z`, `+X`, and `-X`. Players can slide down escalators for massive Megabonk speed boosts or leap off upper railings to break pursuit; zombies also climb escalators to corner campers.
- **Mall Radar (HUD):** Displays `1F` / `2F` floor badge, `DOORS BREACHED: X/4` tracker, inline Store Chests (cyan), Anchor Risk Shrines (crimson), Double Glass Mall Doors (translucent sky-blue/white when closed, pulsing crimson when breached), and the locked West-wing Backrooms door (yellow).

---

## 3. Camera & Twin-Stick Controls
- **Elevated Above-Player Camera:** Angled ~`48°` pitch above the survivor so both stories, escalator sightlines, and incoming doorways stay readable. Rotate yaw freely with **`Q` / `E`** or **Right-Mouse Drag**.
- **Controls:**
  - **`WASD`** — Move relative to camera yaw (Left Stick).
  - **Mouse Cursor + Hold Left-Click** — Raycasts onto the player's active floor plane (`Y = player.y + 0.8`) with a glowing 3D floor reticle and fires strictly toward your aim point (Right Stick).
  - **Arrow Keys** — Classic keyboard twin-stick aim + fire.
  - **`[AUTO-FIRE: OFF]` Toggle** *(WebPrototype HUD)* — Defaults to **OFF** for pure manual twin-stick play; optional toggle for relaxed one-handed playtesting.
  - **`Space`** — Jump / Mid-Air Multi-Jump.
  - **`Shift` / `Ctrl`** — Slope-boosted Escalator Slide.
  - **`F`** *(or clickable HUD prompt in WebPrototype)* — Breach nearby closed **Double Glass Mall Door** to unleash the banging exterior horde and trigger escalating Breach Spawner rewards.

---

## 4. Playable Survivors
| Survivor | Role | Starting Weapon | Unique Passive |
|---|---|---|---|
| **Chef Buck** | The Line Cook | Pump Shotgun | *Order Up!* — +2.5% Attack Speed & +2% Knockback per level |
| **Sgt. Slaw** | Mall Cop Deluxe | Shock Baton | *Mall Security* — +2.5% Armor & +4 Thorns/lv; taking a hit triggers a riot knockback blast |
| **Vex 'Sixer'** | Arcade Rat | Six-Shooter Revolver | *Crit Happens* — +2.5% Crit Chance & +4% Crit Damage per level |
| **Skater Tina** | Food Court Roller | Hardware Hatchet | *Meals on Wheels* — Builds momentum speed while moving/sliding; converts speed into bonus Damage |

---

## 5. Grounded Arsenal & All 8 HackJob Evolutions
**Evolution Rule:** Reach **Weapon Lv. 3+** while owning its compatible **Catalyst Item (Lv. 1+)**. Your next Store Chest, Miniboss Supply Crate, or Level-Up guarantees the fiery golden **`HACKJOB EVOLUTION!`** card in **Slot 1**.

| # | Grounded Weapon | Catalyst Item | **HACKJOB Evolution** | Signature Effect |
|---|---|---|---|---|
| 1 | **Pump Shotgun** | **Silver Spraypaint** *(+28 Max HP & heal 35 HP)* | **Dragon's Breath Shotgun** | Duct-taped aerosol igniter firing piercing magnesium blasts + flaming ember puddles |
| 2 | **Six-Shooter Revolver** | **12V Car Battery** *(+15% Attack Speed)* | **Volt-Fanner Rail Revolver** | Jumper-cabled .357 fanning 5× ricocheting slugs + chain lightning arcs |
| 3 | **Shock Baton** | **Heavy-Duty Duct Tape** *(+22% Area & +18% Knockback)* | **Tesla Riot Pole** | Three batons taped to a broomstick — huge shock rings + 4 orbiting arc coils |
| 4 | **Hardware Hatchet** | **Bouncy Mall Sneakers** *(+1 Extra Jump & +10% Speed)* | **Chainsaw Boomerang** | Wide shredding storm of zip-tied mini-chainsaws ripping through hallways |
| 5 | **9mm SMG** | **Taped Double-Mag** *(+1 Projectile Count)* | **Twin-Taped Bullet Hose** | Two SMGs taped side-by-side unleashing twin torrents of piercing lead |
| 6 | **Hunting Rifle** | **Cracked Binoculars** *(+14% Crit & +25% Crit Dmg)* | **Anti-Materiel Mall Cannon** | Corridor-piercing explosive .50-cal blasts detonating on every hit |
| 7 | **Framing Nail Gun** | **Rusty Prybar** *(+18% Damage & +30% Boss Dmg)* | **Rebar Gatling Nailer** | Overpressurized compressor launching explosive boss-shredding rebar salvos |
| 8 | **Molotov Cocktail** | **Lighter Fluid Can** *(+35% Pickup Radius & 18% Burn Proc)* | **Napalm Super-Soaker** | Pressurized blue-flame napalm carpeting corridors in giant inferno pools |

> **Signature Comedy Note — Silver Spraypaint:** Both Unity (`IconGenerator.cs`) and `WebPrototype/index.html` render **Silver Spraypaint** as a cartoon metallic silver spray can with a **crinkled brown paper bag tucked right behind it** (complete with silver mist puff — *"Witness me!"*). Keep this visual gag canonical!

**Supporting Pool:** 6 Utility Mall Items (*Neon Energy Slushie*, *Mall Coupon Book*, *Berry Vampire Smoothie*, *Nitro Cart Wheels*, *THE GOLDEN BUFFET*, *VIP Mall Pass*) + 7 Stat Tomes (*Lead Seasoning*, *Trigger Finger*, *Second Helping*, *Mall Walker*, *Buffet Plate*, *Hoover*, *Chef's Kiss*).

---

## 6. Large Anchor Department Stores & High-Risk Ambush Shrines
Inspired by sprawling anchor stores like **SEARS** and **JCPenney** anchoring North & South wings:
- **Layout:** Wide 8.5m entrance, cavernous showroom floor, twin interior display pillars for looping/cover, a standard **Store Chest** on the left, and a glowing crimson **Anchor Risk Shrine** on the right.
- **Risk/Reward Loop:** Stepping into the **Anchor Risk Shrine** immediately triggers `HordeManager.SpawnAnchorAmbush` — unleashing a 24-zombie elite wave (heavy on Mall Cops & Joggers) plus a **Miniboss** right inside the department store.
- **Payout:** Immediate bonus Store Chest plus the Miniboss's **Golden Supply Crate** (high HackJob / Legendary drop weight).
- *Future expansion (`T-002` in `AGENT_COMMS/BOARD.md`):* Add 4 distinct anchor themes (Lawn & Garden, Retro Electronics, Toy Megastore, Sporting Goods Lodge) with unique ambush twists.

---

## Dead-End Double Glass Mall Doors & Escalating Breach Challenge
At every dead-end concourse exit of the mall (**East & West wing dead ends**, plus **two exterior side mall vestibules** — **4 Double Glass Entrance Door sets total**), real-mall glass entrance doors hold back an impatient exterior horde:
- **Real-Mall Double Glass Doors:** Translucent tinted double glass panels set in metallic frames with horizontal aluminum push-bars and an exterior vestibule pocket directly behind the glass.
- **Visible Banging Horde Behind the Glass:** While a door remains closed, a packed crowd of **12–16 zombies** presses directly against the exterior glass — visibly lunging, rocking, and banging on the panels with subtle periodic door rattle. They cannot enter until the player opens the door.
- **Breach Interaction (`[F]` Key / Clickable WebPrototype Prompt):** Approaching a closed Double Glass Door and pressing **`[F]`** (or clicking the breach prompt in `WebPrototype/index.html`) swings/bursts both glass panels open with a loud shatter/alarm cue, unleashes the trapped banging horde directly into the mall, and permanently converts that vestibule into an **Active Breach Spawner**.
- **Escalating Risk/Reward Scaling (`doorsBreached`: `0/4` → `1/4` → `2/4` → `3/4` → `4/4`):**
  - **Escalating Challenge (per breached door):** `+45%` spawn rate, `+95` max active zombie cap, higher Jogger/Mall Cop ratio, and periodic breach surges pouring out of every open door.
  - **Escalating Reward (per breached door):** `+25%` XP Gain, `+15%` Luck, and an immediate bonus **Breach Supply Crate** dropped right inside the entrance.
- **HUD & Mall Radar:** Displays a subtle `DOORS BREACHED: X/4` badge; the Mall Radar marks closed Double Glass Doors in **translucent sky-blue/white** and breached doors in **pulsing crimson**.

---

## 7. Pinned Ideas — Secret Backrooms Area
> **STATUS: PINNED / TEASER HOOK LIVE — DESIGN OPEN FOR `@human`, `@grok`, AND `@antigravity`**

Tucked cleanly on the side wall near the **West Concourse Wing** (clear of the West dead-end Double Glass Mall Doors), `MallGenerator.cs` (`BackroomsDoorPosition`) and `WebPrototype/index.html` already place a mysterious, humming yellow maintenance door labeled **`EMPLOYEES ONLY [LOCKED]`** (marked as a yellow dot on the Mall Radar).

We intentionally pinned the full implementation so the team can riff on it and nail the contrast between the **sunlit 90s megamall** and the **eerie fluorescent mall service corridors / Backrooms**.

### Open Design Questions to Riff On (`T-003`)
1. **Unlock Condition:** How does a player crack open `"EMPLOYEES ONLY"` during a run?
   - *Option A:* Drops a **Mall Manager Keycard** after clearing at least one **Anchor Risk Shrine** Miniboss.
   - *Option B:* Shoot/break 3 hidden electrical breaker boxes on Floor 2 balconies to kill the magnetic door lock.
   - *Option C:* Secret interaction — slide into the door at max escalator momentum (or while holding *Rusty Prybar*) to pop the latch.
2. **Atmosphere & Geometry Shift:**
   - Instant visual/audio snap from sunlit skylight terrazzo → **buzzing 60Hz fluorescent hum**, damp mono-yellow carpet, low acoustic ceiling tiles, and tight shifting drywall mazes (`MallGenerator` sub-arena or seamless warp zone).
3. **Gameplay Loop Inside:**
   - Is it a **60-second Greed Vault** (grab cursed/overpowered loot and sprint back to the exit door before the lights cut out), an **endless infinite-scaling overtime zone**, or a **secret Boss Floor** (*The Night Shift Manager*)?
4. **Exclusive Backrooms Rewards:**
   - Could it hide a **9th Secret "Forbidden" HackJob**, a **Cursed Catalyst** (huge power + weird drawback, like *Flickering Fluorescent Tube* or *Stolen Master Keyring*), or permanent meta-unlocks?
5. **Escape / Return Mechanic:**
   - Do you fight back to the original `"EMPLOYEES ONLY"` door, find a randomly placed **Fire Exit** with a screeching alarm that spawns a mega-horde on exit, or drop down a laundry chute back into the Grand Court fountain?

*Drop your pitches in `AGENT_COMMS/BOARD.md` (`T-003`) or append a signed proposal right below!*
