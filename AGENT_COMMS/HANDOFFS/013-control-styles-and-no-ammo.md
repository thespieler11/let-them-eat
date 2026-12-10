# 013 — Control Styles (Auto / Manual twin-stick) & No-Ammo Rule  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: UNITY DONE, WEB PENDING]

User: "There is NO ammo mechanic in this game, all weapons are unlimited ammo. I want two control styles — an AUTO mode that shoots the closest enemies first in a 180° cone in front of the player, and MANUAL where it's a true twin-stick shooter. You can manually shoot with the trigger button on Xbox controller or have it auto pull the trigger in twin-stick manual aim mode too."

## No-ammo rule (invariant)
- No ammo counts, magazines, reloads, ammo pickups, "out of ammo" states anywhere (code, HUD, docs, items, icons). Weapons have fire-rate / cooldown only. Remove/rename anything ammo-resource-like (flavor store sign "GUNS & AMMO" may stay as pure decoration text, but no ammo loot). Add to `.agents/rules/let-them-eat-rules.md` invariants: "No ammo mechanic. Unlimited ammo for every weapon."

## Control style A — AUTO AIM (default for new players)
- Player moves with WASD / left stick. **Facing** direction = last non-zero movement direction (smoothed), overridden whenever the player gives aim input (right stick deflected / mouse moved while holding fire).
- Each equipped weapon (each hand; Trikimbo 3rd arm and Goro extra arms copy their source weapon's targeting) **auto-fires at the closest living zombie inside a 180° forward cone** (±90° of facing) and within that weapon's range. Closest-first by horizontal distance. If two weapons exist and ≥2 targets are in cone, weapon 2 may prefer the second-closest only for non-piercing, non-AoE single-target weapons (tunable `autoSpreadTargets=true`); otherwise both fire at the closest. If nothing is in the cone: do not fire (arms idle, aimed along facing).
- Melee/aura weapons: Brass Knuckles punch when any zombie is within its reach inside the cone (aimed at closest); Chastity Belt aura and Horde Hoover cones behave as before (Hoover cone points at nearest target in cone else facing). Flame Thrower points at nearest in cone.
- **Manual override in Auto mode**: holding the manual trigger (RT / LMB / arrow keys) fires along the current aim input (mouse position / right stick direction) instead of auto-targeting, for as long as it is held.
- Draw a faint 180° cone indicator on the floor in front of the player (toggleable `showAutoCone=true`), plus a small crosshair/ring on the current auto target.

## Control style B — MANUAL TWIN-STICK
- Left stick / WASD = move. Right stick / mouse = independent aim direction (aim never depends on movement). Weapons point along aim direction; true twin-stick.
- Fire with the trigger: Xbox **RT** (right trigger, axis/button > 0.3), mouse **LMB**, or arrow keys (existing behavior).
- **Auto-Fire option (ON/OFF, in manual mode)**: when ON the trigger is "pulled automatically" — weapons continuously fire along the aim direction whenever there is aim input (right stick deflected, or mouse moving / or any aim set) — without holding the trigger. Manual trigger still works regardless. Default OFF for Manual mode.

## Switching & persistence
- Settings: `aimMode` = `AUTO` | `MANUAL`, `manualAutoFire` = bool. Persist (web `localStorage` key `lte_controls_v1`; Unity `PlayerPrefs`).
- Switch live in-run: keyboard **`T`** toggles Auto/Manual, **`Y`** toggles Manual Auto-Fire; Xbox: **Back/View** toggles Auto/Manual, **Y** toggles Auto-Fire (gamepad button index 3 on standard mapping, back = 8). Also available as selectable options on the Character Select screen and Pause menu ("Controls: AUTO AIM (180° cone) / MANUAL TWIN-STICK [Auto-Fire ON/OFF]"). Show a small HUD badge: "AUTO AIM", "MANUAL", "MANUAL + AUTO-FIRE", and a brief toast on switch.
- Gamepad support (web: Gamepad API, standard mapping): LS move, RS aim, RT fire, A (button 0) hop, X/B slide, LB/RB rotate camera, Y auto-fire toggle, Back mode toggle, Start pause, `[F]` interact = X (button 2) — if buttons conflict choose sensible non-conflicting and document the final map in DESIGN_NOTES.md. Keyboard/mouse remains fully supported. Mounted Segway: control modes work identically.
- Both control styles must keep Segway riding, hop, dash/slide, Food Courts, etc. unchanged.

## Tunables (data/config, not hard-coded)
`autoConeHalfAngleDeg=90`, `autoTargetRange=weapon.range`, `autoSpreadTargets=true`, `triggerThreshold=0.3`, `aimDeadzone=0.25`, `showAutoCone=true`, default `aimMode=AUTO`, `manualAutoFire=false`.

## Debug helpers
Web: `window.__LTE_DEBUG__.setAimMode('AUTO'|'MANUAL')`, `.setManualAutoFire(bool)`, `.getControls()` returning `{aimMode, manualAutoFire, facing, aim, firing, autoTargetIds}`, `.setFakeGamepad(state)` optional for testing. Unity: matching `Debug*` methods.

## Invariants
2 weapons/4 items, rarities, HackJobs, no-regen exception only for Hunky Suit, Segways, hop, stumble/splat, shutters, zero-setup GameBootstrap, WebPrototype byte-identical to artifact HTML.
