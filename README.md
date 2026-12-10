# Let. Them. Eat.

> *"They want brains. Serve 'em lead."*

A bright, cheeky, low-poly **3D twin-stick zombie roguelite** blending **Megabonk** 3D verticality + **Survivor.io** weapon evolutions inside a sunlit **2-story American Megamall** (inspired by **Woodfield Mall** & **Mall of America**). Built for **Unity 6 (URP)** — with an instant-play pure **WebGL2 3D browser prototype** in `WebPrototype/index.html`.

---

## Core Features
- **2-Story Procedural Megamall:** Every run generates a sunlit Grand Court Atrium, 4 randomized concourse wings with enterable neon stores, a full **2nd-Story Mezzanine Balcony Ring** (`Y = 4.6`), **4 criss-cross sloped escalators** for slide-boosting & tactical balcony drops, and **2F Overlook Kiosks**.
- **SEARS-Style Anchor Department Stores & Risk Shrines:** Massive North & South anchor stores house glowing crimson **Risk Shrines** — trigger one to summon an elite 24-zombie ambush + Miniboss for massive loot!
- **Elevated Twin-Stick Shooter Controls:** High angled above-player camera (`48°` pitch, rotatable with `Q`/`E` or Right-Drag) with manual 3D floor-reticle aiming & firing — plus `Space` multi-jump and `Shift`/`Ctrl` escalator sliding.
- **1,000+ Zombies On Screen:** GPU-instanced `HordeManager` (`Graphics.RenderMeshInstanced`) + spatial-hash separation + height-aware escalator pursuit.
- **Grounded Arsenal + 8 HACKJOB Evolutions:** Level a grounded weapon to **Lv. 3+** while holding its compatible **Catalyst Item (Lv. 1+)** to guarantee its fiery golden **HackJob Evolution** in Slot 1 of your next Store Chest, Miniboss Crate, or Level-Up!
- **Pinned Mystery Teaser:** Look for the locked humming yellow **`EMPLOYEES ONLY`** maintenance door at the West wing end-cap (see [`DESIGN_NOTES.md`](DESIGN_NOTES.md#7-pinned-ideas--secret-backrooms-area)).

---

## Controls
| Action | Input |
|---|---|
| **Move** | `W` `A` `S` `D` |
| **Aim & Shoot** | **Mouse Aim + Hold Left-Click** *(or **Arrow Keys** twin-stick)* |
| **Multi-Jump** | `Space` |
| **Escalator Slide** | `Shift` or `Ctrl` |
| **Rotate Camera** | `Q` / `E` or **Right-Mouse Drag** |
| **Auto-Fire Toggle** | `[AUTO-FIRE: OFF]` HUD button in `WebPrototype/index.html` *(defaults OFF)* |

---

## Grounded Weapons & HACKJOB Evolutions
| Grounded Base Weapon | Compatible Catalyst Item | **HACKJOB Evolution** |
|---|---|---|
| **Pump Shotgun** | **Silver Spraypaint** *(+28 Max HP & heal 35 HP — silver can + crinkled brown paper bag!)* | **Dragon's Breath Shotgun** — Piercing flaming magnesium blasts + ember puddles |
| **Six-Shooter Revolver** | **12V Car Battery** *(+15% Attack Speed)* | **Volt-Fanner Rail Revolver** — 5× ricocheting slugs + chain lightning arcs |
| **Shock Baton** | **Heavy-Duty Duct Tape** *(+22% Area & +18% Knockback)* | **Tesla Riot Pole** — Huge shockwaves + 4 orbiting high-voltage arc coils |
| **Hardware Hatchet** | **Bouncy Mall Sneakers** *(+1 Extra Jump & +10% Move Speed)* | **Chainsaw Boomerang** — Wide shredding storm of zip-tied mini-chainsaws |
| **9mm SMG** | **Taped Double-Mag** *(+1 Projectile Count)* | **Twin-Taped Bullet Hose** — Relentless twin torrent of piercing lead |
| **Hunting Rifle** | **Cracked Binoculars** *(+14% Crit & +25% Crit Damage)* | **Anti-Materiel Mall Cannon** — Corridor-piercing explosive .50-cal blasts |
| **Framing Nail Gun** | **Rusty Prybar** *(+18% Damage & +30% Boss Damage)* | **Rebar Gatling Nailer** — Explosive high-caliber boss-shredding rebar salvos |
| **Molotov Cocktail** | **Lighter Fluid Can** *(+35% Pickup Radius & 18% Burn Blast)* | **Napalm Super-Soaker** — Giant persistent blue-flame inferno pools |

---

## Quick Start

### Option A — Instant-Play Browser Prototype (`WebPrototype/`)
Open [`WebPrototype/index.html`](WebPrototype/index.html) directly in any modern browser (pure WebGL2 + custom cartoon SVG icons, zero build step).

### Option B — Open in Unity 6 (`6000.0.28f1` URP)
1. Open **Unity Hub** → **Add project from disk** → select this `LetThemEat` folder.
2. In Unity's top menu bar, click **`Let Them Eat > Create Playable MainMall Scene`**.
3. Press **Play**! `GameBootstrap` initializes the entire 2-story mall, lighting, instanced horde, procedural icons, synth SFX, and HUD with zero prefab setup.

---

## Multi-Agent & Human Collaboration
This repository is built for seamless collaboration between **Human Devs**, **Antigravity**, and **Grok Bot (`@grok`)**:
- **Start Here (AI Agents):** [`AGENTS.md`](AGENTS.md) — architecture overview, file map, and coding guardrails.
- **Live Task Board:** [`AGENT_COMMS/BOARD.md`](AGENT_COMMS/BOARD.md) — claim starter tasks (`T-001`–`T-005`) and check active file ownership.
- **Coordination Rules:** [`AGENT_COMMS/PROTOCOL.md`](AGENT_COMMS/PROTOCOL.md) — structured `[FROM:] [TO:] [STATUS:]` headers, branch naming, and handoffs.
- **Latest Handoff:** [`AGENT_COMMS/HANDOFFS/001-initial-architecture.md`](AGENT_COMMS/HANDOFFS/001-initial-architecture.md).
- **Game Design Doc:** [`DESIGN_NOTES.md`](DESIGN_NOTES.md) — full GDD + **Pinned Secret Backrooms** brainstorm.
