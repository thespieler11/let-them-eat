# 010 — Weapon Roster, HackJobs & Small Stackable Pickups (`T-014`)

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User rule: **use ONLY the weapons / items / HackJobs listed here.** Remove the old 8 weapons (Pump Shotgun, Six-Shooter, Shock Baton, Hardware Hatchet, 9mm SMG, Hunting Rifle, Nail Gun, Molotov) and the old catalysts/HackJobs
(Car Battery, Duct Tape, Bouncy Sneakers, Double-Stack Mag, Cracked Binoculars, Rusty Prybar, Lighter Fluid, Chrome Inferno Inhaler, Overcharged Taser Rig, Turbo Heelys, Duct-Tape Aimbot Scope).
Keep non-HackJob utility items (Energy Slushie, Coupon Book, Berry Blast Smoothie, Nitro Cart Wheels, Golden Buffet, VIP Mall Pass) and Food Court food. Keep Silver Spraypaint (+ paper bag icon) and Guns Trikimbo (crude MW2 Xbox 360 box icon).
Standing invariants unchanged: max 2 weapons / 4 items, permanent unless HackJob'd, rarities White/Green/Blue/Purple/Orange ("Oh wow."), HackJob result starts Lv1 and consumes the catalyst, slot-aware chests, twin-stick, no loot in Food Courts.

## 9 Weapons (base, Lv1+)
| Weapon | Behaviour (tunable data, not hard-coded) |
|---|---|
| Shotgun | cone of 6 pellets, short range, slow fire |
| Pistol | single shot, fast, accurate, low dmg |
| Brass Knuckles | melee punch combo, short range, high dps, hits arc in front |
| Sniper | slow, huge dmg, pierces 1 zombie |
| AR | medium-rate full-auto, steady |
| SMG | very fast, low dmg, spread |
| Grenade Launcher | lobbed grenade, AoE explosion |
| Flame Thrower | short cone, continuous burn DoT |
| Chastity Belt | defensive aura weapon: damaging ring close around player + knockback of touchers |

Starting weapons per character: Chef Buck = Shotgun, Sgt. Slaw = AR, Vex 'Sixer' = Pistol, Skater Tina = Brass Knuckles (remap names in CHARACTERS tables / GameDatabase).

## HackJobs (weapon Lv3+ & catalyst Lv any → result Lv1; catalyst consumed, frees its item slot)
| Weapon + Catalyst | Result | Type | Behaviour |
|---|---|---|---|
| Shotgun + Silver Spraypaint | **Dragon's Breath Shotgun** | weapon | pellets ignite, burning cone; spraypaint consumed; starts Lv1 |
| Pistol + Gunpowder | **Pistol +PP** | weapon | large, slower fireball projectiles w/ small blast |
| Sniper + Extra Finger | **Double Barrel Barrette** | weapon | more dmg, pierces 3, alternates two barrels |
| SMG + Bong | **HUNKY SUIT** | ITEM | slowly regenerates HP + decent armor (damage reduction). **Deliberate user-requested exception to the "no passive regen" rule** — keep regen very slow (≈0.5 HP/s at Lv1, scaling w/ rarity), still NO lifesteal; Food Courts remain the main heal |
| Grenade Launcher + Blackwater Contract | **Metal of Honor** | weapon | China Lake launcher; grenade bursts into Chinese throwing stars flying in all directions |
| Flame Thrower + Vacuum | **Horde Hoover** | weapon | cone that PULLS zombies toward player while burning them |
| Chastity Belt + Bed Bugs | **NanoTech** | ITEM | shield absorbing damage + thorns damaging touchers |
| AR + Red Hat | **GOD'S GIFT** | ITEM | diaper BABY companion (cartoon, silly not gross) that crawls slowly after the player and shoots a pistol slowly at nearby zombies; upgradeable via Lv/rarity (crawl speed, fire rate, damage); LUCKY upgrades add extra babies (data-driven: `babyCount = 1` + chance-based extras scaling w/ Lv/rarity/Luck, cap ~4; each baby independent). Icon: baby with halo + pistol. |
| Brass Knuckles (weapon) + Guns Trikimbo (item) | **Guns Goro** | ITEM | 4 arms: copies BOTH of your weapons into a second lower pair of arms. Consumes Brass Knuckles weapon (weapon slot freed) and Trikimbo item. |

Rule for weapon+item → ITEM results (God's Gift, Hunky Suit, NanoTech, Guns Goro): the weapon is consumed (weapon slot freed) AND the catalyst is consumed (item slot freed); the result takes one item slot (it must fit — it always will since a catalyst slot was freed).
Rule for weapon+item → WEAPON results: weapon is replaced in-place by the evolved weapon at Lv1; catalyst consumed.
Guns Trikimbo (item) unchanged: copies W1 → W2 → evolution logic; scales with copied weapon. Its HackJob partner is now the **Brass Knuckles weapon** (needs Lv3+ on both).

## New catalyst items (ItemId; each needs an icon: SVG in web, procedural in IconGenerator.cs)
Silver Spraypaint (exists), Gunpowder (black powder keg/pouch), Extra Finger (a spare severed-looking cartoon finger — keep it silly not gory), Red Hat (red hat icon, tiny passive e.g. small luck), Bong (cartoon glass bong), Blackwater Contract (paper contract with pen + "BW" stamp), Vacuum (upright vacuum cleaner), Bed Bugs (jar of cartoon bugs), Guns Trikimbo (exists).
Each catalyst does a tiny passive effect on its own (e.g. +small stat) so it's not dead weight before the HackJob. Only appears in drafts if the player has no free-slot conflict (slot-aware).

## NEW: Small Stackable Pickups ("Snacks & Trinkets" — NO slot, NOT weapon/item)
- Come ONLY from **chests** (store chests, gated-store chests (3x), food-court-free: none). Minibosses still drop 3-choice crates (weapons/items/upgrades). XP level-up (from zombie kills) still lets the player pick a weapon or item (slot-aware).
- Apply instantly and stack unlimited; tracked as small counted icons on the HUD (e.g. "Snack Crumbs x7").
- Each stack gives a very small bonus (≈+1–3% per stack, rarity-scaled), e.g.: Snack Crumbs (+dmg%), Sneaker Lace (+move speed%), Lucky Penny (+luck%), Rubber Band (+attack speed%), Mall Map Scrap (+pickup radius), Band-Aid Box (+max HP small, NO heal), Shiny Button (+crit chance), Gum Wad (+knockback).
- A couple are **mild weapon-like passives** (still no slot): Tiny Orbiting Fork (small orbiting damage), Party Popper (occasional free small burst), Mini Mouse-Trap (random trap under player). Keep them weak; tunable.
- Chest rolls: a chest picks mostly small pickups; remaining rare chance of weapon/item/upgrade per existing slot-aware rules. Shuttered gated stores keep their 360 HP destructible shutters (NOT charge shrines — user clarified) and hold more crates/chests than normal stores.
- All numbers in data tables (Unity `GameData/GameDatabase`, web `PICKUPS` table).

## Parity checklist
Both Unity + WebGL2 must have: new `WEAPONS`/`WeaponId`, new `ITEMS`/`ItemId`, hackjob recipe table (supports weapon→weapon, weapon+item→item, Goro), pickups table + HUD, icons, character starts, chest/level-up draft rules, and `window.__LTE_DEBUG__` helpers (`grantWeapon(id)`, `grantItem(id)`, `forceHackjob(...)`, `getLoadout()`, `grantPickup(id)`) for testing. WebPrototype/index.html stays byte-identical to the artifact HTML.

## Docs Sync
Synced `DESIGN_NOTES.md`, `AGENTS.md` (including file map), `TASKS.md`, `.agents/rules/let-them-eat-rules.md`, and `AGENT_COMMS/BOARD.md` (added `T-014` under Done; bumped `T-001`'s future handoff filename to `AGENT_COMMS/HANDOFFS/011-hackjob-balance.md`).
