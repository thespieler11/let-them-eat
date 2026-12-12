# 029 — Combat Juice, Destructible Mall Props, Flying Zombie Accessories, Dynamic Muzzle Lighting & 4-Biome Soundtrack  [DONE — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User direction (All-Night Steam Quality Marathon — Wave D):
> "work all night, self asses for quality compared to high quality indy games on steam... if you run out of tasks work on other improvements, Keep re-checking and polishing as you go."

## 1. Destructible Interactive Mall Props (Dead Rising Chaos Everywhere!)
Extend our chaotic 3D physics prop engine beyond Food Court tables/chairs/trash cans into the **entire mall**:
- **Destructible Concourse & Store Props**:
  - **Vending Machines**: shooting or Segway-ramming a glowing concourse vending machine makes it spark, rattle, and spit out bouncing colorful soda cans (pure chaotic physics fun — no free healing so Food Court scarcity stays sacred!).
  - **Glass Display Cases** inside Jewelry / Watch / Toy / Armory kiosks: shatter with sparkling glass shards when hit by player gunfire/melee/explosions!
  - **Cardboard Mall Standees & Wet-Floor Cones**: bright yellow `CAUTION WET FLOOR` A-frame cones & cardboard promo cutouts scattered in corridors that go flying and tumbling across the glossy white tiles when bumped, shot, or rammed by a Segway!
  - **Potted Storefront Ferns**: clay pots crack with leaf bursts when blasted!
- Keep a clean, fast GPU-instanced physics pool (`<= 96` active physics props across the mall, distance-culled when far from player) so frame rate stays silky smooth!

## 2. Visceral Combat Juice & Dynamic Muzzle Lighting
Make every single shot and zombie kill feel *addictively crunchy* (benchmarked vs. *Nuclear Throne*, *Zombieville 3D*, *Vampire Survivors*, *Brotato*):
- **Dynamic Muzzle-Flash & Explosion Floor Light**: Pass real-time transient combat flash light (`uFlashLight` — already supported in our floor shader!) on every gunshot, Dragon's Breath burst, Pistol +PP fireball, and Grenade explosion so warm orange-gold/cyan flashes dynamically illuminate the extruded pillowed white ceramic tiles & nearby zombies!
- **Flying Zombie Accessories on Kill**: Killing a zombie pops off a tumbling physics prop piece (a flying baseball cap, crooked tie, sunglasses, or shopping bag!) alongside directional arterial blood spray & glossy wet puddle expansion!
- **Boss Attack Telegraph Rings**: All 4 Stage Bosses (`Mall Manager`, `Black Friday Mega-Santa`, `Maintenance Colossus`, `Shift Warden`) project crisp pulsing crimson-gold ground **telegraph danger rings** for `~0.85s` right before shockwave roars / gift-box explosions / hydraulic slams — making boss duels readable, skill-based, and thrilling to hop/dodge!
- **Weapon Feel Micro-Polish**: Distinct per-weapon shell casing sizes (red shotgun hulls vs. brass rifle/pistol casings), lingering wispy gunsmoke puffs on Shotgun/Sniper/Grenade fire, and sparkling ember trails on Flame Thrower / Dragon's Breath / Horde Hoover!

## 3. 4-Biome Adaptive Procedural Soundtrack (Zero External Audio Files!)
Upgrade our procedural Web Audio / Unity `AudioSynth` soundtrack so each of the 4 Mall Biomes has its own memorable musical personality (toggleable via `M` / Settings):
- **Stage 1 (*Classic 90s Mall*)**: Breezy, upbeat 90s electric-piano & soft synth-brass mall groove that shifts into punchy arcade synth-rock bass & hi-hats when doors breach or bosses appear!
- **Stage 2 (*Black Friday Night Mall*)**: Playful minor-key twinkling holiday celesta/bell arpeggio over driving dark synthwave bass!
- **Stage 3 (*Abandoned Flooded Mall*)**: Atmospheric detuned synth pad with echoing water-drop plucks & deep tense sub-bass pulse!
- **Stage 4 (*Employees-Only Backrooms*)**: Hypnotic 60Hz fluorescent hum undertone + tense pulsing industrial arpeggio!

## 4. Full End-to-End Steam Quality Audit & Debug Helpers
- Expose `getJuiceState()` on `window.__LTE_DEBUG__` (and Unity `GameManager`) reporting `{destructiblePropCount, activeFlyingAccessories, muzzleLightActive, biomeMusicTrack, bossTelegraphsActive}`.
- Run full multi-stage, multi-layout, multi-survivor stress & visual screenshot audit across ALL 4 biomes, verifying `DOMContentLoaded < 2500ms`, `gl.getError() === 0`, `0` console/page errors, `runBalanceSimulation().passed === true`, and Unity static parity!
