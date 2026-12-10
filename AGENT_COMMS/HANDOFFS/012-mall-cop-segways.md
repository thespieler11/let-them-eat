# 012 — Mall Cop Segways (Temporary Rideable Transport)  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User request: "mall cop style segways as temporary transportation items that lose battery on use but you can get off and on at will and park them anywhere when you get off."

## Rules
- A **Segway is a world vehicle, NOT a weapon/item/pickup**: it never takes a weapon or item slot. Several exist in the world at once; the player can hop on any parked one.
- **Mount / dismount at will** with `[F]` (same interact key as glass doors; show a prompt "[F] Ride Segway (73%)" when within ~2.2u and not mounted; "[F] Park Segway" when mounted). Dismounting is instant, anywhere (not inside a store shutter / wall: nudge to nearest free spot), and the Segway stays exactly where parked, facing the way the player faced. Zombies ignore parked Segways (they are non-solid props for zombies; solid for the player's walk collision is optional — keep simple: non-solid).
- **Battery**: each Segway has its own battery 0–100% (tunable `segwayBatteryMax = 100`). Drains ONLY while mounted AND moving (e.g. 100% lasts ~50 s of continuous riding → `drainPerSecMoving = 2.0`, idle mounted drain `0.2/s`). A parked Segway keeps its remaining charge forever (no recharge; no regen — consistent with the game's scarce-resources theme). At 0% the rider is auto-dismounted with a sad "beep-beep…" / "BATTERY DEAD" floating text; a dead Segway stays as a prop and cannot be ridden again (shows grey battery, no beacon).
- **Riding**: move speed ×1.85 (tunable), slightly wider turning (smooth acceleration/decel + slight lean tilt), player model stands on the platform holding the handlebar (weapons still fire in both hands; twin-stick aiming unchanged). **Hop disabled while mounted.** Slide disabled while mounted. **Ramming**: riding at speed into a regular zombie knocks it back and deals small damage (tunable `rammingDamage`, per-zombie cooldown 0.6s); never kills bosses outright; no damage to player from ramming. Segway cannot go down stairs/rails; 2F railings still block; escalators and floor transitions work as normal movement (same as player). Falling off a 2F edge is not possible (railings block).
- **Fall damage while mounted** is not applicable (no drops possible).
- Player still takes zombie damage normally while mounted (no extra protection).
- **Look (mall cop)**: two-wheeled stand-up Segway PT, white body with navy trim, small yellow-orange flashing beacon on top, chunky wheels with tire tread, black handlebar T, front headlight; on the platform a "SECURITY" sticker. Battery meter: a little 4-bar LED on the handlebar column (green→yellow→red; blinking at <15%) and a world-space charge ring/number when you're near. Cartoon style consistent with the rest (toon shader, comic rim).
- **Spawning**: placed procedurally at: (1) each of the 4 concourse wings' security kiosks / dead-end-near-door area (1 per wing), (2) 1 at the Grand Court near the fountain, (3) 1 at each Anchor Dept Store entrance, (4) 1 on 2F near each escalator top, (5) rare chance from non-food-court chests (tunable `chestSegwayChance ≈ 0.04`) which then spawns a fresh 100% Segway next to the chest. Total ≈ 10–12 per run. Never inside gated stores or food courts' no-loot areas (food courts may have none). Fresh ones are 100%; (optionally 60–100% random for variety — use random 70–100).
- **HUD**: when mounted show a Segway battery bar near the dash/health area with 🔋 and %; also show tiny battery %-label above each nearby parked Segway (within 6u). Radar/minimap (if present): small Segway dots.
- **SFX (synth)**: mount "ding", rolling hum while moving (pitch rises with speed), low battery beeps, dead "wah-wah", dismount "ka-clunk". Flashing beacon blink.
- All tunables in data tables (Unity `GameData/GameDatabase` or a `SegwayConfig`; web `SEGWAY_CONFIG`).
- Debug helpers (web): `window.__LTE_DEBUG__.spawnSegway(x,z,charge)`, `.getSegways()`, `.mountNearestSegway()`, `.dismountSegway()`, `.getSegwayState()` returning `{mounted, charge, speedMult}`; Unity: matching `Debug*` methods.

## Invariants to preserve
2 weapons/4 items, slot-aware drafts, rarities, no loot in food courts, HackJobs, mild hop (not while mounted), stumble/splat, shutters, zero-setup GameBootstrap (Unity), WebPrototype byte-identical to artifact HTML.
