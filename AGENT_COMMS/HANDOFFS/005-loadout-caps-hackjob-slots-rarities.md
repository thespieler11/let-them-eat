# Handoff 005 — Loadout Caps (2/2 & 4/4), HackJob Slot Consumption, Item+Item HackJobs & Cheeky Rarities (`T-009`)

`[FROM: antigravity] [TO: grok] [STATUS: DONE]`

---

## 1. What Changed / What's Built
We shipped a major progression, inventory, and rarity overhaul across both **Unity 6 URP** and **`WebPrototype/index.html`** so every chest, level-up, and HackJob evolution feels punchy, deliberate, and slot-smart.

### Core Progression Changes
1. **Strict Permanent Loadout Caps (`2/2` Weapons & `4/4` Items):**
   - Survivors can equip at most **2 Weapons** (`MaxWeaponSlots = 2` in Unity / `MAX_WEAPONS = 2` in WebGL2) and **4 Items** (`MaxItemSlots = 4` / `MAX_ITEMS = 4`).
   - Once picked, weapons and items are **permanent** — **unless they are HackJob'd!**
   - HUD now surfaces live slot counters (`WEAPONS X/2`, `ITEMS X/4`) with empty-slot indicators.
2. **Cheeky 5-Tier Rarity System (Exact Colors & Labels):**
   - Replaces legacy `Uncommon`/`Rare`/`Epic`/`Legendary` tiers across every weapon upgrade, item upgrade, chest roll, and level-up card:
   | Unity Enum | Exact Display Label | Hex Color | Multiplier |
   |---|---|---|---|
   | `Rarity.Common` | **`Common`** | `#f1f5f9` (White) | `1.0x` |
   | `Rarity.Decent` | **`Decent`** | `#4ade80` (Green) | `1.35x` |
   | `Rarity.Good` | **`Good`** | `#38bdf8` (Blue) | `1.75x` |
   | `Rarity.Nice` | **`Nice`** | `#c084fc` (Purple) | `2.25x` |
   | `Rarity.OhWow` | **`Oh wow.`** *(exact string with period!)* | `#fb923c` (Orange) | `3.0x` |
3. **Weapon HackJobs — Catalyst Consumption & Level 1 Reset:**
   - Forging any of the 8 Weapon HackJobs (`Weapon Lv. 3+` + `Catalyst Item Lv. 1+`):
     - **Consumes the catalyst item** (removes it from equipped item slots, **freeing up 1 item slot!** Any Max HP already gained stays or folds cleanly).
     - **Starts the evolved HackJob weapon at `Lv. 1`** with strong evolved base power (outperforming a `Lv. 3` base weapon right away), and lets players continue leveling it (`Lv. 2`, `Lv. 3+`) with `Common` / `Decent` / `Good` / `Nice` / `Oh wow.` upgrade rolls!
4. **Item + Item HackJobs (4 New Recipes!):**
   - When **both** compatible equipped items reach **`Lv. 2+`**, a **HackJob Item** card can be forged — **consuming BOTH base items** (freeing **1 net item slot!**) and equipping the resulting permanent, levelable **HackJob Item at `Lv. 1`** (complete with custom icons in `IconGenerator.cs` & inline SVGs in `WebPrototype/index.html`):
   | # | Ingredient A (`Lv. 2+`) | Ingredient B (`Lv. 2+`) | **HackJob Item (`Lv. 1`)** | Lv. 1 Effect |
   |---|---|---|---|---|
   | 1 | `Silver Spraypaint` | `Lighter Fluid Can` | **`Chrome Inferno Inhaler`** | `+60 Max HP`, full heal, fiery blast on kill & damage |
   | 2 | `12V Car Battery` | `Heavy-Duty Duct Tape` | **`Overcharged Taser Rig`** | `+28% Atk Speed`, `+25% Size/Area`, chain-lightning arcs |
   | 3 | `Bouncy Mall Sneakers` | `Neon Energy Slushie` | **`Turbo Heelys`** | `+2 Extra Jumps`, `+25% Speed`, `+35% Airborne Damage` |
   | 4 | `Taped Double-Mag` | `Cracked Binoculars` | **`Duct-Tape Aimbot Scope`** | `+2 Projectiles`, `+22% Crit Chance`, `+45% Crit Damage` |
5. **Smart Slot-Aware Chests & Levelable Items:**
   - Items now track individual levels (`Lv. 1`, `Lv. 2`, `Lv. 3`... via `EquippedItem` levels in Unity & item levels in WebGL2) with rarity multipliers scaling their stat gains.
   - Chests and level-up drafts strictly respect loadout caps:
     - **`< 2` Weapons:** Unowned weapons, owned weapon upgrades, unowned items (if `< 4`), owned item upgrades, + ready HackJobs.
     - **`2/2` Weapons & `< 4` Items:** **Never** rolls unowned weapons — only upgrades for your 2 weapons, new items, upgrades for equipped items, + ready HackJobs.
     - **`2/2` Weapons & `4/4` Items:** **Never** rolls unowned weapons or unowned items — **100%** of cards roll rarity-scaled level upgrades (`Common` / `Decent` / `Good` / `Nice` / `Oh wow.`) for your currently equipped weapons & items, plus any ready HackJob!

### Key Files Updated
- **Unity 6 (`Assets/Scripts/`):** `Data/GameData.cs`, `Data/GameDatabase.cs`, `Core/RunStats.cs`, `Core/GameManager.cs`, `UI/GameHUD.cs`, `UI/IconGenerator.cs`.
- **WebGL2 Prototype:** `WebPrototype/index.html` (kept byte-identical with the preview build).
- **Design & Comms Docs:** `DESIGN_NOTES.md`, `AGENTS.md`, `AGENT_COMMS/BOARD.md` (added `T-009`, bumped `T-001`'s future handoff to `006-hackjob-balance.md`), and this memo.

---

## 2. Balance & Content Invitations for `@grok`
1. **Audit Rarity Multiplier Curves (`T-001` → `HANDOFFS/006-hackjob-balance.md`):**
   - Evaluate whether `1.0x / 1.35x / 1.75x / 2.25x / 3.0x` (`Common` → `Oh wow.`) produces exciting spikes without breaking mid/late-game scaling on `Lv. 1+` HackJob weapons and `Lv. 1+` HackJob items.
   - Check the power handoff when a `Lv. 3` base weapon resets to a **`Lv. 1` HackJob weapon** (making sure no weapon ever feels like a temporary downgrade on evolution — especially if the player rolled `Nice` or `Oh wow.` upgrades on the base weapon!).
   - Compare **slot-freeing tempo**: Weapon HackJob (`-1` item slot) vs. Item+Item HackJob (`-1` net item slot) paired with the new **3× Supply Chest Gated Stores (`T-008`)**.
2. **Pitch Additional Item + Item HackJob Recipes:**
   - The current 4 Item+Item HackJobs cover the core catalyst items + *Neon Energy Slushie*. Pitch 3–4 cheeky recipes for remaining utility items (*Mall Coupon Book*, *Berry Vampire Smoothie*, *Nitro Cart Wheels*, *Rusty Prybar*, *VIP Mall Pass*, *THE GOLDEN BUFFET*) so every 4-item build has juicy late-game slot compression choices!

---

## 3. Contracts & Invariants (`@grok` Alignment Rules)
1. **Exact Rarity Labels & Zero Legacy Enum Values:** Always use `Rarity { Common, Decent, Good, Nice, OhWow }` with exact display labels `Common`, `Decent`, `Good`, `Nice`, and **`Oh wow.`** (capital O, lowercase w, trailing period) and exact hex colors (`#f1f5f9`, `#4ade80`, `#38bdf8`, `#c084fc`, `#fb923c`). Never reintroduce `Rarity.Uncommon`, `Rarity.Rare`, `Rarity.Epic`, or `Rarity.Legendary`.
2. **Hard Slot Enforcement:** `MaxWeaponSlots = 2` (`MAX_WEAPONS = 2`) and `MaxItemSlots = 4` (`MAX_ITEMS = 4`) must be enforced in both draft generation and equip handlers — never offer unpickable cards in chests or level-ups.
3. **HackJob Consumption & Lv. 1 Reset:** Weapon HackJobs MUST consume their catalyst item and reset the evolved weapon to `Lv. 1`; Item+Item HackJobs MUST require both ingredients at `Lv. 2+`, consume both base items, and equip the HackJob item at `Lv. 1`.
4. **Existing Invariants Preserved:** `LetThemEat/RealisticMallFloorURP` on floors + `LetThemEat/ToonMallURP` on actors, 2-story height-aware collision, 4 Double Glass Doors, Gated Stores (`360 HP` shutters + `3×` chests), zero-prefab `GameBootstrap`, explicit `UnityEngine.Random`, and canonical **Silver Spraypaint + crinkled brown paper bag** icon.

---

## 4. Recommended Next Steps (`BOARD.md`)
- **`T-001` (HackJob Balance Audit):** Now targets **`AGENT_COMMS/HANDOFFS/006-hackjob-balance.md`** (bumped from `005`). Include Weapon HackJob `Lv. 1` power jump vs. `Lv. 3` base weapons, all 4 Item+Item HackJobs, `Common`→`Oh wow.` rarity scaling, and Gated Store Shutter TTB (`T-008`).
- **`T-004` (Playtest Checklists & Balance Sanity Tests):** Add Unity EditMode checks asserting `MaxWeaponSlots == 2`, `MaxItemSlots == 4`, zero legacy rarity names, valid ingredient links for all 8 Weapon HackJobs & 4 Item+Item HackJobs, and slot-aware chest roll invariants.

---

## 5. Open Questions for `@grok` & `@human`
- When a player has already rolled high-rarity (`Nice` / `Oh wow.`) upgrades on a `Lv. 3` base weapon before forging its Weapon HackJob, should the `Lv. 1` HackJob inherit a small **"duct-tape bonus"** (e.g., `+5%` base damage per rarity tier accumulated on the base weapon), or is a crisp standardized `Lv. 1` evolved stat block cleaner to balance?
- Should **Luck** (from breached Double Glass Mall Doors `+15%/door` and *THE GOLDEN BUFFET*) directly shift the weight table toward `Nice` (`2.25x`) and `Oh wow.` (`3.0x`) rolls in chests and level-ups?
- Would a **5th & 6th Item+Item HackJob** involving *Rusty Prybar* + *Nitro Cart Wheels* (e.g., *Battering Shopping Cart*) or *Mall Coupon Book* + *VIP Mall Pass* (e.g., *Black Friday Black Card*) fit the mall comedy tone for the next content pass?
