# 015 — Chunky Minimal Cartoon UI Overhaul  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User request:
> "lets refine user interface a bit, it looks too much like AI made it. I want cartoony and thick user interface that minimal- not all that shit on the screen as we have now."

## 1. Visual Language — Thick Comic / Cartoon Arcade (ZERO "AI SaaS" look)
- **KILL**: `backdrop-blur`, translucent dark-slate glass panels (`bg-slate-950/65`, `bg-[#121726]/95`), thin 1–2px muted gray borders, generic marketing taglines, multi-sentence descriptions, and wall-of-text HUD hint boxes.
- **USE**:
  - **Thick solid ink outlines**: `4px solid #14121d` (Unity: thick `4px` solid `#14121d` outer border + `2px` inner highlight rim drawn via helper `DrawChunkyBox` / `DrawChunkyBar` / `DrawChunkyButton`).
  - **Hard offset comic drop-shadows**: `box-shadow: 0 5px 0 #14121d` (buttons press down cleanly on active: `translateY(3px)` + `0 2px 0 #14121d`).
  - **Chunky rounded silhouettes**: bold pill/sticker geometry (`rounded-2xl`, `rounded-full`), crisp flat/two-tone saturated colors (warm cream `#fff6dc`, comic gold `#ffcf33`, arcade red `#ff4757`, slime green `#4cd137`, sky cyan `#25ccf7`, deep ink `#14121d` — NOT generic Tailwind slate!).
  - **Bold chunky display typography**: heavy rounded sans / comic display stack (`"Fredoka", "Rubik", "Trebuchet MS", "Arial Rounded MT Bold", system-ui, sans-serif` — NO external Google Fonts CDN! Use system rounded bold + thick CSS `-webkit-text-stroke` / multi-offset ink text-shadow so it looks hand-inked offline).

## 2. Minimal Gameplay HUD (Strip ALL Clutter!)
Keep ONLY what the player needs mid-fight — let the 3D mall breathe:
- **Top-Left (Vitals stack — super compact)**:
  - **HP Bar**: thick chunky red bar (`h-7`, `4px` ink border, hard offset shadow, glossy top shine strip) with bold `130/130` inside.
  - **Shield Bar (contextual)**: ONLY shown when `NanoTech` shield > 0 — chunky cyan strip tucked directly onto HP.
  - **XP Bar**: sleek chunky gold/lime bar right underneath HP with a chunky circular/pill **`LV 3`** badge overlapping the left edge.
  - **Segway Battery Pill (contextual)**: ONLY shown while riding a Segway — compact `🔋 74%` chunky pill tucked right under XP.
- **Top-Right (Score + Minimap)**:
  - Single compact chunky pill: **`02:14`** · **`☠ 84`** (timer + kills, nothing else!).
  - Compact chunky-framed **Minimap/Radar** tucked underneath (`~110–124px`, thick `4px` ink border + hard shadow, no "MALL RADAR" header bar).
- **Bottom-Left (Compact Loadout Dock)**:
  - **2 chunky square Weapon slots** (`54–58px`, thick `4px` ink border + rarity-colored fill/frame, icon + bold `LV.2` corner badge — NO text paragraphs, NO weapon names sprawling across the screen).
  - **4 compact Item slots** (`42–46px`, same chunky icon + `LV.1` badge + rarity frame; empty slots are subtle dark ink sockets so the 2W/4I cap reads at a glance).
  - **Small Stackable Pickups strip (contextual)**: tiny `28–32px` icon + `×N` chips ONLY for pickups you actually have (`hidden` when empty).
- **Contextual ONLY (hidden 95% of the time)**:
  - **Boss HP bar** (top-center): ONLY while a Miniboss is alive — chunky crimson bar + boss name.
  - **Interact prompt** (bottom-center): ONLY when within range of a Segway or Glass Door — single bold sticker pill (`[F] RIDE 82%` or `[F] BREACH`).
  - **Brief toast** (top-center, 1.8s fade): HackJob forged, lucky extra baby, battery dead, or control mode toggle.
- **DELETED from active gameplay HUD**:
  - NO bottom-right controls hint box!
  - NO "MALL #1998" seed banner!
  - NO floor indicator ("1F / 2F") or Food Court banner clutter!
  - NO breach multiplier / luck / armor / speed stat dumps!
  - NO permanent control-mode badge cluttering the screen (only flash a brief 1.5s toast when toggled, and show controls in Pause/Title)!
  - NO "Raid 2F Kiosks..." flavor tips!

## 3. Clean, Punchy Overlays & UI Copy Rule (Title / Draft / Pause / Game Over)
- **Strict UI Copy Rule (Zero Food-Pun / Slogan Clutter):**
  - **STOP** putting `"LET. THEM. EAT."`, `"Serve 'em lead"`, `"Feeding lead"`, `"ORDER UP!"`, `"BUFFET CLOSED!"`, or cheesy food-pun taglines anywhere in menus, buttons, HUD, or game-over screens.
  - Keep every label clean, direct, and punchy (`PLAY!`, `LEVEL UP!`, `CRATE!`, `HACKJOB!`, `OVERRUN!` / `GAME OVER`).
- **4-Door Max-Difficulty Impact Banner (ONLY Time the Catchphrase Fires):**
  - When **ALL 4 exterior Double Glass Mall Doors are breached/open** (`4/4`, max difficulty), unleash a massive dramatic thick-ink comic banner across the screen: **`LET. THEM. EAT. LEEEEEADDDDD`** (~`3.5s` duration + screen shake + punchy audio stinger!).
- **Title / Character Select**:
  - Clean chunky survivor-select header (NO `"LET. THEM. EAT."` banner, NO top marketing pill `"2-Story Procedural Mall • Twin-Stick..."`, NO 3-sentence marketing paragraph, NO bottom control paragraph, NO food-pun taglines!).
  - 4 chunky cartoon character cards: character name, starting weapon icon + name, 1 short punchy quirk line (≤ 6 words), thick ink border & hard shadow.
  - Clean bottom bar: chunky **`PLAY!`** button (big gold comic button), compact **`SEED #1998`** reroll button, and (in Unity) compact control-mode toggle pill.
- **3-Choice Level-Up / Crate Draft**:
  - Bold comic header (`LEVEL UP!` / `HACKJOB!` / `CRATE!`) — no subtitle essay.
  - 3 chunky comic cards with rarity-colored thick border, big icon, name, tiny rarity stamp (`COMMON` / `DECENT` / `GOOD` / `NICE` / `OH WOW.`), and 1 short line of what it does (e.g. `+25% DMG` or `SHOTGUN + SPRAYPAINT`).
- **Pause Menu (`ESC`)**:
  - Chunky comic card with `RESUME`, `RESTART`, `CONTROLS` toggle (Unity), and a tiny 2-line keybind cheat-sheet (moved here OFF the HUD!).
- **Game Over**:
  - Big comic **`OVERRUN!`** / **`GAME OVER`** (NO `"BUFFET CLOSED!"`), 4 chunky stat tiles (Time, Kills, Level, Floor/Seed), and **`AGAIN!`** / **`MENU`** buttons.

## 4. Invariants & Verification
- Preserve ALL gameplay mechanics, `window.__LTE_DEBUG__` helpers, DOM IDs used by JS/tests (or update references cleanly so zero null-ref errors occur!), byte-identical `WebPrototype/index.html`, zero new external CDNs, and Unity zero-setup `GameBootstrap`.
- Verify in headless Chromium WebGL2: `gl.getError() === 0`, 0 console/page errors, active gameplay HUD has NO `.controls-hint` / seed / floor clutter visible, thick cartoon borders present, zero stray `"Serve 'em lead"` / `"BUFFET CLOSED!"` / `"ORDER UP!"` UI copy, all overlays (Title, Draft, Pause, Game Over) open/close cleanly, and breaching all 4 exterior glass doors triggers the giant **`LET. THEM. EAT. LEEEEEADDDDD`** impact banner.
