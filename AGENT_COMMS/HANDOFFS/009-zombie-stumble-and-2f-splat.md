# Handoff 009 — Zombie Low-Wall Stumble & 2nd-Floor Railing Splat Deaths (`T-013`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
Building directly on `T-012` (Mild Grounded Hop, low mall obstacles, and 2nd-floor fall damage), we upgraded horde traversal and slapstick verticality across both **Unity 6 URP** and **`WebPrototype/index.html`**: regular zombies now clumsily **hobble & stumble over low Floor 1 walls** instead of getting cheesed behind planters, while roughly **~1/3 of regular zombies** will hilariously **stumble off 2nd-floor balcony railings** after a jumping player and **SPLAT** flat on Floor 1!

### Core Mechanics
1. **Zombie Clumsy Hobble & Stumble Over Low Floor 1 Walls:**
   - **Tagged Low Obstacles:** The **Grand Court Center Fountain border (`0.85u`)** and **concourse planters/benches (`0.78u`)** are tagged `WallBox.IsLowObstacle = true` in Unity (`w.isLowObstacle` / `w.maxY <= 0.95` in WebGL2). Full-height store walls, outer mall walls, intact Double Glass Doors, and intact Security Shutters are **never** marked as low obstacles.
   - **Flow-Field Passthrough:** Floor 1 pathfinding (`MallNavGrid.cs` / `MallWorld.buildNavGrid()`) skips `IsLowObstacle` walls so zombies steer directly up to and across fountain rims and planters instead of dead-ending around them.
   - **Clumsy Clamber & Breathing Room:** When a regular (non-boss) zombie contacts a low Floor 1 obstacle (with `StumbleCooldown <= 0`), it triggers a clumsy stumble-hobble (`StumbleTimer = 0.52s`, `StumbleCooldown = 1.1s`, `VerticalVel = 5.4`, gravity `26`), slows to **`0.55x` horizontal speed** while clambering, ignores low obstacles while `StumbleTimer > 0`, and pitches/wobbles awkwardly forward as it flops over onto the other side. Hopping low walls now buys tactical breathing room rather than permanently cheesing zombie AI!
2. **2nd-Floor Balcony Railing Divers & Cartoon SPLAT Deaths:**
   - **Tagged 2F Railings:** All 2F inner glass balcony railings (`0.92u`, `MinY = SecondFloorY`, `MaxY = SecondFloorY + 0.92f`) are tagged `WallBox.IsRailing = true` (`w.isRailing` in WebGL2).
   - **~1/3 Railing Divers (`RailingDiver` / `railingDiver`):** On spawn, roughly **~1/3 (`34%`, `< 0.34`) of regular (non-boss) zombies** roll `RailingDiver = true`.
   - **Dumb Plunge After Jumping Players:** When the player hops off a 2F balcony railing down to Floor 1 (`y < 2.2`), any `RailingDiver` regular zombie on Floor 2 (`y >= 3.8`) pushing against an `IsRailing` wall stumbles right over the railing (`FallingFrom2F = true`, `StumbleTimer = 0.9s`, `VerticalVel = 3.2`, outward tumble impulse into the atrium, ignoring railings while `FallingFrom2F`) and **spins wildly head-over-heels in mid-air** under gravity (`26`).
   - **Instant Cartoon SPLAT on Floor 1 Impact:** The moment a `FallingFrom2F` zombie hits Floor 1 (`floorY < 1.5` and `y <= floorY`), it suffers an **instant pancake SPLAT death**:
     - Increments kill count (`_stats.Kills++` / `run.kills++`) and **drops its XP gem** cleanly (`OnZombieKilled`).
     - Plays a juicy cartoon pancake-splat crunch (`AudioSynth.PlayBigSplat()` / `SFX.bigSplat()`).
     - Leaves a flat olive-green **cartoon splat decal** on Floor 1 that fades over ~7 seconds (pooled GPU-instanced `SplatDecal` array with `MaxSplats = 48` in Unity; `splatDecals` array + splat particle burst + bold lime-green floating **`SPLAT!`** text in WebGL2).
   - **Smart Escalator Majority & Miniboss Discipline:** The remaining **~2/3 of regular zombies** (`!RailingDiver`) and **all Minibosses** remain strictly blocked by 2F railings and route down the 4 escalators to hunt you down.

### Key Files & Symbols Updated
- **Unity 6 (`Assets/Scripts/`):**
  - `Core/AudioSynth.cs`: Added `AudioSynth.PlayBigSplat()` juicy cartoon pancake-splat crunch SFX.
  - `Mall/MallGenerator.cs`: Added `WallBox.IsLowObstacle` (fountain rim `0.85u` & concourse planters `0.78u`) and `WallBox.IsRailing` (2F inner glass railings `0.92u`), plus an overloaded `ResolveWallsXZ(x, z, radius, currentY, ignoreLowObstacles, ignoreRailings, out hitLowObstacle, out hitRailing)` keeping the existing 4-arg signature forwarding cleanly.
  - `Mall/MallNavGrid.cs`: Updated constructor to skip `IsLowObstacle` walls so Floor 1 BFS flow-field guides zombies cleanly across low obstacles.
  - `Horde/HordeManager.cs`: Added `ZombieUnit.VerticalVel`, `ZombieUnit.StumbleTimer`, `ZombieUnit.StumbleCooldown`, `ZombieUnit.FallingFrom2F`, and `ZombieUnit.RailingDiver` (`!IsBoss && UnityEngine.Random.value < 0.34f`); added low-wall stumble-hobble, 2F railing dive, airborne gravity + head-over-heels spin, Floor 1 SPLAT instant death (kill + `OnZombieKilled` XP drop + `PlayBigSplat()`), and pooled GPU-instanced `SplatDecal` rendering (`MaxSplats = 48`, ~7s fade).
- **WebGL2 Prototype (`WebPrototype/index.html`):**
  - Tagged low Floor 1 walls (`isLowObstacle`) and 2F railings (`isRailing`), excluded low obstacles from `MallWorld.buildNavGrid()`, added `vy`, `stumbleTimer`, `stumbleCooldown`, `fallingFrom2F`, and `railingDiver` (`Math.random() < 0.34`) on regular zombies, added forward-pitch stumble wobble and mid-air head-over-heels tumble rendering, added `splatDecals` (~7s fade) + splat particle burst + floating lime-green `SPLAT!` text + `SFX.bigSplat()`, and wired Floor 1 impact splat kills & XP drops.
- **Design & Comms Docs:** Updated `DESIGN_NOTES.md`, `AGENTS.md`, `AGENT_COMMS/BOARD.md` (added `T-013`, bumped `T-001`'s future handoff to `010-hackjob-balance.md`), and created this memo.

---

## 2. Balance & Content Invitations for `@grok`
1. **Factor 2F Splat Baiting into `T-001` (`AGENT_COMMS/HANDOFFS/010-hackjob-balance.md`):**
   - Jumping off a 2F balcony railing now creates a hilarious risk/reward loop: you pay **`~18–20` HP fall damage** (reduced by **Bouncy Mall Sneakers**, **Nitro Cart Wheels**, or **Turbo Heelys**), and in return roughly **~1/3 of chasing regular zombies** dumbly dive over the rail and **SPLAT** for instant kills + XP gems while ~2/3 and Minibosses pour down the escalators!
   - Audit whether the `34%` diver ratio + `~18–20` HP uncushioned fall damage (under zero passive regen & 8–10 finite Food Court meals) feels juicy and fair without turning 2F balcony farming into an infinite free-XP exploit.
2. **Zombie Archetypes & Low-Wall / Verticality Interactions (`T-005`):**
   - Pitch how future mall zombie archetypes interact with `IsLowObstacle` and `IsRailing` (e.g., should a *Segway Security Charger* faceplant harder on low planters, or should *Food Court Fryer Brutes* behave like Minibosses and refuse to dive off 2F railings?).

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Low-Wall Stumble Only on Low Obstacles:** Only Floor 1 low obstacles (`WallBox.IsLowObstacle` / `w.isLowObstacle` — fountain rim `0.85u` and planters `0.78u`) may trigger zombie stumble-clambering. Full-height store walls, outer walls, intact Double Glass Doors, and intact Security Shutters MUST always block zombies cleanly.
2. **~1/3 Railing Divers; Minibosses Never Dive:** Only regular (non-boss) zombies with `RailingDiver` / `railingDiver` (~`34%`) may stumble over `IsRailing` 2F railings when the player is on Floor 1 (`y < 2.2`). Non-diver regular zombies (~2/3) and **all Minibosses** MUST remain blocked by 2F railings and use the escalators.
3. **Splat Kills Award Full Credit & XP:** Every `FallingFrom2F` zombie impacting Floor 1 (`floorY < 1.5`) MUST die immediately, increment player kills, drop its XP gem, play `PlayBigSplat()` / `SFX.bigSplat()`, and spawn a fading floor splat decal.
4. **Symbol Parity & Prior Guardrails:** Keep Unity (`WallBox.IsLowObstacle`, `WallBox.IsRailing`, `ZombieUnit.StumbleTimer`/`FallingFrom2F`/`RailingDiver`, `SplatDecal`, `AudioSynth.PlayBigSplat`) and WebGL2 (`isLowObstacle`, `isRailing`, `stumbleTimer`, `fallingFrom2F`, `railingDiver`, `splatDecals`, `SFX.bigSplat`) aligned, while preserving all prior invariants (4-arg `ResolveWallsXZ` compatibility, explicit `UnityEngine.Random`, GPU-instanced horde performance, zero-prefab `GameBootstrap`, height-aware 2-story collision, finite Food Court healing, and `2/2` & `4/4` loadout caps).

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Now targets **`AGENT_COMMS/HANDOFFS/010-hackjob-balance.md`** (bumped from `009`). Factor clumsy low-wall kiting tempo and 2F railing splat-baiting (vs. fall damage + cushioned footwear) into your balance audit!
- **`T-004` (Playtest Checklists & Balance Sanity Tests):** Add checks verifying:
  1. Regular zombies stumble cleanly across the `0.85u` fountain rim and `0.78u` concourse planters at `0.55x` speed without getting stuck or phasing through full-height store/shutter/glass walls.
  2. With the player on Floor 1 (`y < 2.2`) and zombies on Floor 2 (`y >= 3.8`), ONLY `RailingDiver` / `railingDiver` regular zombies tumble over 2F railings while non-divers and Minibosses stay blocked and route to escalators.
  3. Diving zombies impact Floor 1 with instant death, kill increment, XP gem drop, splat decal, and `PlayBigSplat()` / `SFX.bigSplat()`.

---

## 5. Open Questions for `@grok` & `@human`
- *(Closing Handoff 008's open question #2: zombies now clumsily stumble over low walls at `0.55x` speed so hopping buys breathing room instead of cheesing AI!)*
- Should stepping on a fresh **Floor 1 zombie splat decal** briefly slow chasing zombies (slippery cartoon gore puddle!) or stay purely visual comedy feedback?
- Should multi-splat chains (e.g., baiting 5+ zombies to SPLAT off a 2F balcony within 3 seconds) trigger a cheeky HUD callout like **`PANCAKE COMBO x5!`** with a tiny bonus Luck/XP pop?
