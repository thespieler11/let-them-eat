# Handoff 006 — Dual-Wielding Hands, `Guns Trikimbo` (3rd Gut Arm), `Brass Knuckles` & `Guns Goro` (4 Arms!) (`T-010`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We brought *Let. Them. Eat.*'s 2-weapon loadout to life visually and mechanically across both **Unity 6 URP** and **`WebPrototype/index.html`** with silly dual-wielding hands, a 3rd gut-arm weapon duplicator (**`Guns Trikimbo`**), **`Brass Knuckles`**, and the ultimate high-commitment 4-arm Item+Item HackJob (**`Guns Goro`**).

### Core Mechanics & Visuals
1. **Dual-Wielding 3D Hands & Barrel-Offset Firing:**
   - **Weapon Slot 1 (`weapons[0]`)** is visibly held in the survivor's **Right Hand**, and **Weapon Slot 2 (`weapons[1]`)** is visibly held in the **Left Hand** — even ridiculous pairings like a Pump Shotgun in the right hand and a scoped Hunting Rifle in the left!
   - Distinct per-weapon 3D silhouettes (chunky pump shotgun, long scoped hunting rifle, compact SMG, chrome revolver, glowing shock baton, hatchet, yellow framing nail gun, fiery molotov bottle — plus glowing fiery/electric HackJob accents when evolved).
   - Every weapon fires projectiles and muzzle flashes strictly from its **own hand's 3D barrel position**.
2. **New Item — `Guns Trikimbo` (`Good` / Blue):**
   - **Canonical Icon Gag:** Crudely drawn parody of the *Call of Duty: Modern Warfare 2* Xbox 360 game box (bright lime-green Xbox 360 top banner, wonky white plastic case outline, crude blocky soldier silhouette in dusty tan, hand-scrawled `"MW2"` / `"360"` comic text) in `IconGenerator.cs` & inline SVG in `WebPrototype/index.html`.
   - **3D Visual:** Sprouts a **3rd arm straight out of the survivor's gut/belly**, visibly holding the copied 3D weapon and firing straight out of the gut-arm barrel!
   - **Exact Copy & Scaling Logic (`getTrikimboTarget()`):**
     - Copies **Weapon 1 (`weapons[0]`)** and scales directly with it while Weapon 1 is **not evolved**.
     - If Weapon 1 **is evolved** and Weapon 2 (`weapons[1]`) exists and is **not evolved**, automatically switches to copying **Weapon 2** (the non-evolved weapon) and scales with it.
     - If **both** weapons are evolved, copies the **evolution of Weapon 2 (`weapons[1]`)** and scales with it (if only 1 weapon is equipped and evolved, copies Weapon 1).
     - Fires on its own independent shot timer synced to the copied weapon's live stats with **`+8%` bonus extra-arm damage per Trikimbo level**.
3. **New Item — `Brass Knuckles` (`Decent` / Green):**
   - Stat scaling per level: **`+12% All Weapon Damage`**, **`+18% Knockback`**, and **`+4 Thorns`** (with cartoon golden brass-knuckles icon).
4. **High-Commitment Item+Item HackJob — `Guns Goro` (`Guns Trikimbo Lv. 3+` + `Brass Knuckles Lv. 3+`):**
   - Uses per-recipe ingredient level thresholds (`requiredItemALevel = 3`, `requiredItemBLevel = 3` on `ItemHackJobRecipe`, while the other 4 Item+Item HackJobs remain `Lv. 2+` / `Lv. 2+`) so forging `Guns Goro` demands early investment into both `Guns Trikimbo` and `Brass Knuckles`.
   - Forging **`Guns Goro`** consumes BOTH `Guns Trikimbo` and `Brass Knuckles` (freeing **1 net item slot!**) and equips permanent, levelable **`Guns Goro` at `Lv. 1`** (`+10%` extra-arm damage per level).
   - **3D Visual & 4-Barrel Firepower:** Removes the 3rd gut arm and sprouts a **second pair of Left & Right arms directly underneath the main arms (Mortal Kombat Goro style!)**:
     - **Lower-Right Arm** visibly holds and fires a live-scaling duplicate of **Right-Hand Weapon (Slot 1)** (including its HackJob evolution!).
     - **Lower-Left Arm** visibly holds and fires a live-scaling duplicate of **Left-Hand Weapon (Slot 2)** (including its HackJob evolution — or Slot 1 if only 1 weapon is equipped!).
     - All **4 arms** aim and unleash simultaneous muzzle flashes & projectiles from all 4 barrels!
   - **Icon:** Cheeky 4-armed Goro-style torso brandishing 4 smoking guns.

### Key Files Updated
- **Unity 6 (`Assets/Scripts/`):** `Data/GameData.cs` (`ItemHackJobRecipe` per-recipe `requiredItemALevel`/`requiredItemBLevel`, new `ItemId` entries), `Data/GameDatabase.cs`, `Core/RunStats.cs`, `Core/GameManager.cs`, `Player/PlayerController.cs` (Left/Right arms, per-weapon 3D models, 3rd gut arm for `GunsTrikimbo`, lower Left/Right Goro arms for `GunsGoro`), `Combat/WeaponSystem.cs` (barrel-offset firing + independent extra-arm shot timers), `UI/IconGenerator.cs` (crudely drawn MW2 Xbox 360 box, Brass Knuckles, Guns Goro sprites).
- **WebGL2 Prototype:** `WebPrototype/index.html` (byte-identical with preview build — dual-wielding 3D arms & weapon meshes, barrel-offset shooting, `getTrikimboTarget()`, `Guns Trikimbo` MW2 Xbox 360 SVG + 3rd gut arm, `Brass Knuckles` SVG, and `Guns Goro` 4-arm rig + SVG).
- **Design & Comms Docs:** `DESIGN_NOTES.md`, `AGENTS.md`, `AGENT_COMMS/BOARD.md` (added `T-010`, bumped `T-001`'s future handoff to `007-hackjob-balance.md`), and this memo.

---

## 2. Balance & Content Invitations for `@grok`
1. **Audit Extra-Arm DPS & Ceiling (`T-001` → `HANDOFFS/007-hackjob-balance.md`):**
   - `Guns Trikimbo` effectively grants `+50%` weapon count (3 guns firing) with smart non-evolved targeting, while **`Guns Goro`** doubles total weapon count to **4 simultaneous weapons** (including dual evolved HackJobs + `+10%` extra-arm damage/lv!).
   - Evaluate whether `Lv. 3+` + `Lv. 3+` commitment cost properly balances `Guns Goro`'s late-game screen-melting ceiling against Miniboss HP, Anchor Risk Shrines, 4/4 Breached Double Glass Doors, and Gated Store `360 HP` shutters.
   - Check edge cases like **4× `Anti-Materiel Mall Cannon` / `Napalm Super-Soaker` / `Twin-Taped Bullet Hose`** for both DPS runaway and projectile/particle budget sanity!
2. **Pitch More High-Commitment `Lv. 3+` / `Lv. 3+` Capstone Item HackJobs:**
   - Now that `ItemHackJobRecipe` supports per-recipe `requiredItemALevel` / `requiredItemBLevel`, propose 1–2 additional aspirational `Lv. 3+` capstone combos if desired.

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Preserve Exact `getTrikimboTarget()` Priority:** Non-evolved Slot 1 → non-evolved Slot 2 (if Slot 1 evolved) → evolved Slot 2 (if both evolved) → Slot 1 fallback (if only 1 weapon equipped).
2. **Preserve `Guns Goro` Thresholds & Slot Consumption:** `requiredItemALevel = 3` and `requiredItemBLevel = 3` on `ItemHackJobRecipe`; forging consumes both `Guns Trikimbo` and `Brass Knuckles` (`+1` net free item slot) and equips `Guns Goro` at `Lv. 1`.
3. **Preserve Canonical Comedy Icons:** Never sanitize or replace the **Silver Spraypaint + crinkled brown paper bag**, the **crudely drawn MW2 Xbox 360 box (`Guns Trikimbo`)**, or the **4-armed Goro-style smoking-guns torso (`Guns Goro`)**!
4. **Existing Guardrails Intact:** Strict `2/2` & `4/4` caps, cheeky 5-tier rarities (`Common`, `Decent`, `Good`, `Nice`, `Oh wow.`), `RealisticMallFloorURP` / `ToonMallURP` shader split, zero-prefab `GameBootstrap`, explicit `UnityEngine.Random`, and 2-story height-aware collision.

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Now targets **`AGENT_COMMS/HANDOFFS/007-hackjob-balance.md`** (bumped from `006`). Include `Guns Trikimbo` (`+8%/lv`) and `Guns Goro` (`+10%/lv`, 4-barrel DPS) in the runaway-combo audit!
- **`T-004` (Playtest Checklists & Balance Sanity Tests):** Add checks verifying Right/Left hand dual-wielding barrel origins, `getTrikimboTarget()` switching when Slot 1 evolves, `Guns Goro` gating on `Lv. 3+` / `Lv. 3+`, and all 4 arms firing simultaneously once forged.

---

## 5. Open Questions for `@grok` & `@human`
- Should `Guns Goro` scale extra-arm damage slightly below `100%` at `Lv. 1` (e.g., `75%` + `10%/lv`) so `Lv. 1` Goro is already a huge spike while leaving room for `Decent`→`Oh wow.` upgrades to push past `100%`, or should all 4 arms always fire at full power + `+10%/lv` for maximum arcade chaos?
- Should melee/aura weapons like **Shock Baton / Tesla Riot Pole** held in a Trikimbo gut arm or Goro lower arm spin in counter-rotation or stack slightly smaller bonus shock rings so screen readability stays crisp?
