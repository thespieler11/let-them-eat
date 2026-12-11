# 019 — Real CC0 3D Character & Undead Models (KayKit), Cartoon Portraits & Playable Mall Security Room Lobby  [SPEC — authoritative for Unity + WebGL2]

[FROM: antigravity] [TO: all workers + grok] [STATUS: DONE]

User requests:
1. "we need the security room added as a lobby for starting the game where upgrades can be made."
2. "the character select screen SUCKS. We need charactor portraits- but I dont like the design of our characters, they look like voxel characters. Can we get free assets that look decent to use as place holders instead?"
3. "no I meant the 3d models for in game"

## 1. Real Free CC0 3D Models (KayKit CC0 — Zero Voxel Boxes!)
Download real CC0 3D character & undead models directly from GitHub (`KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0` & `KayKit-Game-Assets/KayKit-Character-Pack-Skeletons-1.0`, CC0 1.0 Universal, Steam-safe commercial use):
- **Unity (`Assets/Resources/Models/` + `LICENSE_KAYKIT_CC0.txt`)**:
  - Download the 4 survivor `.fbx` models + textures (`Barbarian.fbx` -> Chef Buck, `Knight.fbx` -> Sgt. Slaw, `Rogue.fbx` -> Vex 'Sixer', `RogueHooded.fbx` -> Skater Tina + `barbarian_texture.png`, `knight_texture.png`, `rogue_texture.png`) into `Assets/Resources/Models/Characters/`.
  - Download the 4 undead `.fbx` models + texture (`Skeleton_Minion.fbx`, `Skeleton_Warrior.fbx`, `Skeleton_Rogue.fbx`, `Skeleton_Mage.fbx` + `skeleton_texture.png`) into `Assets/Resources/Models/Zombies/`.
  - Wire `PlayerController.cs` to instantiate the survivor's real CC0 3D mesh from `Resources.Load<GameObject>("Models/Characters/...")` (applying `LetThemEat/ToonMallURP` + survivor accent tint, keeping dual-wield weapon hand anchors, Trikimbo 3rd arm, Guns Goro 4 arms, and Segway stance working cleanly, with smooth procedural fallback if not yet imported!).
  - Wire `HordeManager.cs` to extract the real CC0 undead `Mesh` from `Resources.Load<GameObject>("Models/Zombies/Skeleton_Minion")` (and boss variant `Skeleton_Warrior`) for GPU-instanced `DrawMeshInstanced` rendering with `ToonMallURP` + sage-olive zombie tint (keeping Romero shambling gait, outstretched arms, low-wall stumble pitch, and 2F head-over-heels splat tumble intact, with smooth fallback!).
- **WebGL2 (`let_them_eat_3d.html` — 100% self-contained, zero runtime network fetches!)**:
  - Download the real KayKit CC0 `.glb` files (`Barbarian.glb`, `Knight.glb`, `Rogue.glb`, `Rogue_Hooded.glb`, `Skeleton_Minion.glb`, `Skeleton_Warrior.glb`) to `/tmp/kaykit_cc0/` during build, parse the binary glTF 2.0 meshes in Python, decimate/quantize cleanly to compact stylized low-poly 3D mesh arrays (e.g. ~300–550 triangles per stylized silhouette with smooth vertex normals + material part colors, base64-packed Float16/Int8 buffers so HTML stays lean and loads instantaneously!), and add a real **WebGL2 GPU-instanced stylized mesh pass** (`drawMeshInstanced`) for **both in-game players and all Romero zombies + Minibosses**!
  - Players and zombies in-game now render as real, sculpted, non-voxel stylized 3D characters (with character-specific outfit colors & accessories + dual-wield weapon hands + Romero shambling lean/sway/tumble!).

## 2. Generated Cartoon Character Portraits (No More Ugly Text-Only Cards!)
Use the 4 bold hand-inked comic-arcade portraits generated in `/home/antigravity/.gemini/jetski/brain/v1/default/jetski_remote_agents_3p_devbox/9443bed9-d0fc-41de-ad9c-9aaa665f5ced/`:
- `portrait_chef_buck_1797008086410.jpg` -> Chef Buck
- `portrait_sgt_slaw_1797008089020.jpg` -> Sgt. Slaw
- `portrait_vex_sixer_1797008084821.jpg` -> Vex 'Sixer'
- `portrait_skater_tina_1797008091141.jpg` -> Skater Tina
- **Unity**: copy resized crisp `256×256` portraits into `Assets/Resources/Portraits/` (`chef_buck.jpg`, `sgt_slaw.jpg`, `vex_sixer.jpg`, `skater_tina.jpg`) and load them via `Resources.Load<Texture2D>` on the Character Locker cards!
- **WebGL2**: resize/compress cleanly (`~180×180` JPEG q=78, ~12–16 KB each) and embed as inline `data:image/jpeg;base64,...` portrait art inside the chunky cartoon Character Locker cards!

## 3. Playable Mall Security Room Lobby (Hub + Account Upgrades!)
Replace the flat Title/Character-Select menu with the **Mall Security Room Lobby** (see `META_PROGRESSION.md`):
- **3D Security Room Backdrop**: When starting the game (or returning to hub after a run), render a cramped, atmospheric **3D Mall Security Office** with:
  - A **wall of glowing CCTV security monitors** displaying live animated camera feeds/silhouettes of Romero zombies shambling through the mall!
  - Security desk with coffee mug, donut box, chunky CRT **Codex Terminal**, corkboard **Evidence / Codex Board** with red string, **Shift Checklist** clipboard, **Character Locker** with the active survivor standing in 3D, a miniature **Storefront Rentals Diorama Table** (shops visibly light up and get fancier as levels rise!), and the big **`PATROL`** security door!
- **Account Currency — Mall Bucks (`💵`)**:
  - Earned during runs from zombie kills, minibosses, and breached exterior doors (persisted across runs via `localStorage` key `lte_meta_v1` in WebGL2 and `PlayerPrefs` / JSON save in Unity; start new accounts with a small welcome stash like `💵 150` so players can immediately try upgrading a storefront!).
- **Lobby Stations (Clean Chunky Minimal Cartoon Tabs/Panels over the 3D Security Room)**:
  1. **SURVIVORS (Character Locker)**: Showcase the **4 illustrated cartoon character portraits** in bold comic cards (`4px` ink border, hard shadow), selected survivor live-previewed in 3D, starting weapon icon, short quirk, and big **`PATROL!`** (Start Run) + **`SEED #`** buttons.
  2. **STOREFRONTS (Permanent Rentals Upgrade Tree — Lv. 0–5)**:
     - **Shoe Shop** (+2.5% move speed/lv, cap +12.5%)
     - **Vitamin Shop** (+6 Max HP/lv, cap +30, no free heal)
     - **Mall Gym** (+3% damage/lv, cap +15%)
     - **Pharmacy** (+1 Food Court healing item at Lv.2 & Lv.4, cap +2)
     - **Arcade** (+3% XP gain/lv, cap +15%)
     - **Pawn Shop** (+3% Luck/lv, cap +15%)
     - Each upgrade visually upgrades its miniature storefront on the Security Room table (boarded -> cleaned -> neon -> deluxe -> flagship) and applies permanently to all future runs!
  3. **CODEX & CHECKLIST (Evidence Board + Shift Checklist)**:
     - Tracks forged HackJobs (`0/9` — forging a HackJob in-run permanently unlocks it in the Codex!), total kills, and 4 starter Shift Challenges (e.g. *Splat 10 Zombies off 2F*, *Breach All 4 Doors*, *Forge Any HackJob*, *Park 3 Segways*) that award bonus Mall Bucks!
  - **Strict clean UI copy rule preserved**: NO "LET. THEM. EAT." / "Serve 'em lead" / "BUFFET CLOSED!" copy anywhere in the lobby or menus (`LET. THEM. EAT. LEEEEEADDDDD` remains exclusively on 4/4 exterior doors breached!).

## 4. Debug Helpers & Verification
- Expose on `window.__LTE_DEBUG__` (and Unity `GameManager`):
  - `getLobbyState()` -> `{inLobby, mallBucks, storefrontLevels, codexHackJobs, usingCC0Models, portraitCount}`
  - `grantMallBucks(amount)`, `buyStorefrontUpgrade(id)`, `enterLobby()`, `startRunFromLobby()`
- Preserve ALL standing invariants: steady comfortable camera (`cameraFollowFacing = false`), circular rotundas, kitchen-counter physics food courts, 2F perimeter walkways, extruded pillow-bevel medium-gloss white tiles, persistent growing blood puddles, 4× `24u` daytime one-way exterior doors, 4-door `LET. THEM. EAT. LEEEEEADDDDD` banner, Romero zombies, Segways, 9 weapons/9 HackJobs, no ammo, zero-setup `GameBootstrap`, byte-identical `WebPrototype/index.html`, zero new external CDNs.
