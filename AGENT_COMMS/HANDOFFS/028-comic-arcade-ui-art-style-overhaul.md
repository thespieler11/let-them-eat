# 028 — Hand-Inked Comic-Arcade UI Art Style Overhaul, Illustrated Weapon/HackJob/Storefront Art & Juicy Ceremonies  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: SPEC]

User direction (All-Night Steam Quality Marathon — Wave C):
> "Add UI work enhancements to our art style to your list as well then"

## 1. True *Zombieville 3D × Minigore × Castle Crashers* Hand-Inked Comic-Arcade UI Identity
Elevate EVERY screen and HUD element from clean geometric boxes into a **bespoke, cohesive, unmistakable \$15 Steam comic-arcade UI art style** (keeping the active gameplay HUD super minimal and clutter-free!):
- **Signature Comic Visual Motifs** (100% offline CSS/SVG in WebGL2 + procedural textures/helpers in Unity `GameHUD.cs`):
  - **Subtle comic halftone dot patterns** (`radial-gradient` / procedural texture) on modal headers, rarity badges, and card backdrops!
  - **Slightly skewed/tilted sticker badges & tilted arcade banners** (`transform: rotate(-1.5deg)` on pills, stamps, and level badges — hand-placed comic energy, never sterile corporate grids!).
  - **Double-ringed thick ink borders**: `4px solid #14121d` outer ink + crisp `2px` inner highlight rim (`rgba(255,255,255,0.45)`) + deep solid comic drop shadow (`0 6px 0 #14121d`) + subtle warm paper-cream card fill (`#fff6dc`) with corner tape/rivet accents!
  - **Animated Vitals & Combat Feedback**:
    - **HP Bar**: smooth trailing white/yellow **damage-drain ghost bar** (like *Hades* / *Dead Cells*!) that catches up after hits, subtle heartbeat pulse when `< 25%` HP, and glossy animated diagonal sheen!
    - **XP Bar**: electric golden shimmer flash on coin pickup + crisp elastic pop on `LV N` badge when leveling up!
    - **Boss HP Bar**: dramatic skull/crown emblem, crimson halftone fill, trailing damage ghost bar, and boss title stamp!
    - **Loadout Dock (Bottom-Left)**: chunky comic weapon/item frames with **glowing rarity-color corner bursts** for Purple (`Nice`) & Orange (`Oh wow.`), plus animated golden spark border on forged **HackJobs**, and crisp custom SVG/procedural icons for EVERY weapon, catalyst, HackJob, and small pickup!
- **Crisp Polished Iconography**:
  - Refine all 9 base weapon, 5 evolved weapon, 9 catalyst, 4 evolved item, 8 Storefront Rental, and 11 Small Pickup SVG thumbnails (WebGL2) and procedural textures (`IconGenerator.cs` in Unity) so every single icon has consistent thick `#14121d` ink outlines, bold 2-tone cel shading, and high silhouette readability even at `32px`!

## 2. Juicy Game-Feel Ceremonies (Zero Annoying Clutter, Maximum Dopamine!)
- **HackJob Forge Splash Banner**: Forging any of the 9 HackJobs triggers a punchy comic starburst ribbon (`HACKJOB FORGED! — [NAME]`) with the evolved weapon/item icon bursting across top-center for `2.2s` + duct-tape/spark VFX + chord fanfare!
- **Stage Transition Comic Title Card**: Stepping through the unlocked Stage Exit Door shows a slick `1.8s` full-width comic title card (**`STAGE 2 — BLACK FRIDAY NIGHT MALL`**, **`STAGE 3 — ABANDONED FLOODED MALL`**, **`STAGE 4 — EMPLOYEES-ONLY BACKROOMS`**) with halftone accent stripes & biome icon before dropping you straight into the action!
- **Juicy End-of-Run Breakdown (Game Over & Victory)**:
  - Animated **Mall Bucks count-up roll-up** breaking down Kills Bonus + Miniboss/Stage Boss Bounties + Breached Doors Bonus + Shift Tier Multiplier + Completed Shift Challenges = Total Earned `💵 +N`!
  - Displays your final equipped **Loadout Strip** (2 Weapons + 4 Items + Top Pickups) right on the run summary card so players want to screenshot their crazy `Guns Goro` / `GOD'S GIFT` builds and share them!
- **Enhanced Control Room Lobby UI Polish**:
  - Crisp **Mall Bucks Wallet** sticker in top-left with coin-clink glow when spending or earning.
  - Polished **Character Lockers**, **8-Shop Storefront Rentals** (with custom comic shop awning icons & 5-pip deluxe star meters!), **3-Tab Evidence Board Codex** (corkboard tan backdrop + red pushpin corner accents!), and **Settings** modals.
  - **Strict clean UI copy rule preserved**: NO `"LET. THEM. EAT."` / `"Serve 'em lead"` / `"BUFFET CLOSED!"` / `"ORDER UP!"` anywhere except the 4-door max-difficulty **`LET. THEM. EAT. LEEEEEADDDDD`** slam banner!

## 3. Debug Helpers & Parity
- Expose `getUIStyleState()` on `window.__LTE_DEBUG__` (and Unity `GameManager`) returning `{comicHalftone: true, damageGhostBar: true, stageTitleCards: true, runSummaryLoadout: true, iconCount}`.
- Preserve ALL standing invariants (0 external `<script src>`, fast boot `< 2.5s`, warm mall skylight skybox, sculpted organic models, chunky 3D guns, real-time soft shadows, realistic architectural mall, RC v1.0 replayability, strictly 9 weapons & 9 HackJobs, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`).
