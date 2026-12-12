# Handoff 035 — Wave J (`T-038`): Arcade Kill-Combo System, Tactile 9-Weapon Recoil & Audio Polish, 2F High-Ground Bonus & Evolving Control Room Storefront Diorama

[STATUS: DONE]

## Goal
Elevate minute-to-minute tactile combat addiction and Control Room meta-progression satisfaction to true **\$15 Steam indie hit** quality without violating a single gameplay balance or UI minimalism rule:
1. **Hand-Inked Arcade Kill-Combo Counter (`x5` -> `MALL LEGEND!`)** with economic Mall Bucks milestone bursts and `bestCombo` persistence in `RUN LOG`.
2. **Tactile 9-Weapon Audio Signatures, 3D Muzzle/Arm Recoil Choreography & 2F High-Ground Bonus (`+15%`)**.
3. **Visually Evolving 5-Tier Control Room 3D Storefront Diorama** (`Lv.0 FOR LEASE` -> `Lv.5 ★ DELUXE ★`) fulfilling the user's explicit request (*"as upgrade levels go higher the stores should look more and more interesting/deluxe"*).

---

## 1. Hand-Inked Arcade Kill-Combo System
- **Mechanics:**
  - Every zombie/elite/boss kill increments `run.comboCount` and refreshes `run.comboTimer = 3.8` seconds (cleanly frozen during drafts, pause, and stage transitions!).
  - When `comboTimer` expires, `comboCount` resets cleanly to `0`. `run.maxCombo` tracks the highest combo achieved in the run and persists into `meta.runHistory` + `meta.bestRun.bestCombo` (`RUN LOG` Tab #4) and appears on the Game Over / Victory summary card!
  - **Balanced Economic Milestone Rewards (zero XP/power-curve inflation!):**
    - Hitting `25`, `50`, `100`, `150`, `200` (and every `+50` thereafter) awards **`+3`, `+5`, `+8`, `+10` Mall Bucks** into run earnings with a crisp comic pop + ascending synth arpeggio (`SFX.comboMilestone`).
- **Minimal Hand-Inked Comic UI Sticker:**
  - Completely **hidden** when `comboCount < 5` so quiet moments keep the HUD spotless!
  - Positioned cleanly on the right edge below the minimap & Flash-Sale pill (zero overlap with minimap, Flash-Sale pill, or bottom loadout dock!):
    - `5–14`: **`xN`** (Warm Gold sticker)
    - `15–34`: **`xN · HOT!`** (Tangerine Orange sticker)
    - `35–69`: **`xN · SAVAGE!`** (Hot Magenta sticker)
    - `70+`: **`xN · MALL LEGEND!`** (Iridescent Gold-Cyan comic burst!)
  - Includes a razor-thin comic decay bar along the bottom edge of the sticker so the player feels the urge to sprint into the next pack before the streak drops!
  - Strictly ZERO banned `"LET. THEM. EAT."` copy!

---

## 2. Tactile 9-Weapon Audio Signatures, 3D Recoil Choreography & 2F High-Ground Bonus
- **9 Distinct Synthesized Weapon Audio Profiles** (unlimited ammo preserved — pure tactile punch!):
  1. `Shotgun` — meaty low-mid boom-chug + slight chamber click
  2. `Pistol` — crisp punchy mid-high snap
  3. `Brass Knuckles` — heavy cushioned leather-thud punch whoosh
  4. `Sniper` — thunderous sharp high-caliber bolt crack
  5. `AR` — tight punchy tactical burst thump
  6. `SMG` — rapid light zippy chatter
  7. `Grenade Launcher` — hollow metallic *thoomp* tube launch
  8. `Flame Thrower` — warm pressurized gas-whoosh crackle
  9. `Chastity Belt` — metallic spring-zing electric hum
- **3D Recoil Kickback & Arm Choreography (P1 L/R + Trikimbo Gut-Arm + Guns Goro 4-Arm + P2 Co-op):**
  - Each equipped weapon slot maintains an independent `recoilTimer` (`0..1`) that kicks the 3D gun backward & pitches the barrel subtly upward on fire, recovering smoothly with snappy spring damping!
  - `Brass Knuckles` executes an alternating left-right chunky forward jab/uppercut punch arc so melee feels hilariously satisfying!
- **2F High-Ground Tactical Bonus (`+15%` Damage):**
  - When a player standing on the 2nd-floor balcony/walkway (`player.y >= FLOOR2_Y - 2.0`) damages a zombie on the 1st floor (`zombie.y < FLOOR2_Y - 4.0`), deals **`+15%` HIGH GROUND** bonus damage and tags the floating damage popup (when `showDamageNumbers` is ON) with a crisp tiny gold upward chevron (`▲`).

---

## 3. Visually Evolving 5-Tier Control Room 3D Storefront Diorama
User vision: *"as upgrade levels go higher the stores should look more and more interesting/deluxe."*
- Upgrade the **8 Miniature Storefront Bays** on the Control Room's Storefront Rental Diorama table/wall so each bay visibly reflects its actual persisted `meta.stores[id]` upgrade level (`0..5`) in real-time (updating immediately when you buy an upgrade in the `MALL UPGRADES` modal!):
  - **`Lv.0` (`SHUTTERED`):** Closed gray ribbed mini-shutter, dim unlit showcase, tiny `"FOR LEASE"` placard.
  - **`Lv.1` (`OPEN`):** Shutter raised, signature-colored striped mini-awning extends out, warm interior display glow turns on.
  - **`Lv.2` (`POPULAR`):** Miniature glowing merchandise boxes/props fill the front display window.
  - **`Lv.3` (`BOUTIQUE`):** Bright emissive neon mini-sign lights up along the fascia + brass accent pilasters frame the bay.
  - **`Lv.4` (`FLAGSHIP`):** Double-tier illuminated display pedestals + rich warm boutique spotlight pool spills onto the diorama shelf.
  - **`Lv.5` (`★ DELUXE ★`):** Gleaming golden crown-trim cornice, miniature warm chandelier globe, and animated twinkling gold sparkle accents!
- Inside the `MALL UPGRADES` modal, display each storefront's crisp chunky tier badge (`SHUTTERED` / `OPEN` / `POPULAR` / `BOUTIQUE` / `FLAGSHIP` / `★ DELUXE ★`) alongside its level pips so players see their mall empire growing!

---

## 4. Debug & Automated Verification Hooks
### WebGL2 (`window.__LTE_DEBUG__`):
- `getComboAndFeelState()` → `{ comboCount, maxCombo, comboTier, comboTimer, comboBucksEarned, highGroundBonusPct: 15, weaponAudioProfiles: 9, dioramaLevels: {...}, dioramaUpgradedBays, dioramaDeluxeBays, bestCombo }`
- `simulateComboKills(n)` — adds `n` combo kills cleanly to verify tier transitions (`HOT!`, `SAVAGE!`, `MALL LEGEND!`), milestone Mall Bucks payouts, comic sticker visibility, and `maxCombo` tracking.
- `setStorefrontDioramaLevelsForInspection(levelsMapOrArray)` — sets the 8 storefront levels (`0..5`) live in the Control Room (updating 3D diorama visuals immediately!) so Playwright can visually verify `Lv.0 SHUTTERED` side-by-side with `Lv.3 BOUTIQUE` and `Lv.5 ★ DELUXE ★`!

### Unity 6 (`Core/GameManager.cs`, `Data/GameData.cs`, `Core/RunStats.cs`, `Core/MetaProgression.cs`, `Core/AudioSynth.cs`, `Combat/WeaponSystem.cs`, `Player/PlayerController.cs`, `Mall/SecurityRoomLobby.cs`, `UI/GameHUD.cs`, `Assets/Editor/BalanceSanityTests.cs`):
- `ComboAndFeelDebugState` struct + `DebugGetComboAndFeelState()` + `DebugSimulateComboKills(int count)` + `DebugSetStorefrontDioramaLevels(int[] levels)`.
- Full parity for Kill-Combo system (`3.8f` decay, `25/50/100/150+` Mall Bucks milestones, `BestCombo` persistence in `MetaProgression`), 9 weapon synth profiles (`PlayWeaponShot(WeaponId)`), 3D per-hand recoil spring kickback & Brass Knuckles punch swing, `+15%` 2F High-Ground bonus, and 5-tier evolving 3D Storefront Diorama in `SecurityRoomLobby.cs` + tier badges in `GameHUD.cs`!
- Add 1 new Sanity Check inside `Assets/Editor/BalanceSanityTests.cs` verifying Wave J combo milestone & 9-weapon audio profile invariants!

---

## 5. Worker Ownership & Invariants
- `feel35-web`: `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/let_them_eat_3d.html` + byte-identical `/home/antigravity/LetThemEat/WebPrototype/index.html`.
- `feel35-unity`: `/home/antigravity/LetThemEat/Assets/Scripts/**` + `/home/antigravity/LetThemEat/Assets/Editor/BalanceSanityTests.cs` (zero shader/HTML/doc edits).
- `feel35-docs`: `README.md`, `AGENT_COMMS/PLAYTEST_CHECKLIST.md`, `DESIGN_NOTES.md`, `AGENTS.md`, `TASKS.md`, `META_PROGRESSION.md`, `.agents/rules/let-them-eat-rules.md`, `AGENT_COMMS/BOARD.md`, `AGENT_COMMS/HANDOFFS/035-combo-weapon-feel-and-deluxe-diorama.md`.
- `feel35-verifier`: Full Master QA Suite (150+ Playwright assertions across Waves A–J, `0` external CDNs, `DOMContentLoaded < 2.5s`, `gl.getError() === 0`, `runBalanceSimulation().passed === true`) + **4 live `1280×720` Playwright PNGs inspected via `view_file`** (Evolving 3D Control Room Diorama showing Lv.0..Lv.5 Deluxe side-by-side, `MALL UPGRADES` modal w/ tier badges, Live Combat w/ `x75 · MALL LEGEND!` comic combo sticker & zero HUD overlap, 2F High-Ground combat w/ `▲` crit bonus), Unity 6 C# & `BalanceSanityTests.cs` static audit, docs sync, commit & push to `origin/main`.
