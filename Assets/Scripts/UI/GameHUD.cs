using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;
using LetThemEat.Vehicles;

namespace LetThemEat.UI
{
    /// <summary>
    /// Zero-dependency cheeky arcade UI for Let. Them. Eat.
    /// Displays Character Select, Gameplay HUD, Mall Radar Minimap, HackJob Evolution Draft Cards,
    /// Mall Cop Segway battery/prompts/labels, and procedural cartoon item icons (including Silver Spraypaint + Brown Paper Bag!).
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        private GameManager _gm;
        private Texture2D _whiteTex;
        private GUIStyle _titleStyle;
        private GUIStyle _boldStyle;
        private GUIStyle _smallStyle;
        private GUIStyle _hintStyle;
        private GUIStyle _centerStyle;
        private GUIStyle _shutterStyle;
        private GUIStyle _rarityPillStyle;
        private GUIStyle _segwayPillStyle;

        public void Initialize(GameManager gm)
        {
            _gm = gm;
            _whiteTex = new Texture2D(1, 1);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void EnsureStyles()
        {
            if (_titleStyle != null) return;
            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 34, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _titleStyle.normal.textColor = new Color(1f, 0.86f, 0.22f);

            _boldStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true };
            _boldStyle.normal.textColor = Color.white;

            _smallStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _smallStyle.normal.textColor = new Color(0.88f, 0.90f, 0.95f);

            _hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, wordWrap = true };
            _hintStyle.normal.textColor = new Color(1f, 0.84f, 0.28f);

            _centerStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _centerStyle.normal.textColor = Color.white;

            _shutterStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _shutterStyle.normal.textColor = new Color(1f, 0.84f, 0.26f);

            _rarityPillStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _rarityPillStyle.normal.textColor = Color.white;

            _segwayPillStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _segwayPillStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (_gm == null) return;
            EnsureStyles();

            switch (_gm.State)
            {
                case GameState.CharacterSelect: DrawCharacterSelect(); break;
                case GameState.Playing:         DrawGameplayHUD(); break;
                case GameState.Paused:          DrawGameplayHUD(); DrawPauseModal(); break;
                case GameState.Drafting:        DrawGameplayHUD(); DrawDraftModal(); break;
                case GameState.GameOver:        DrawGameOver(); break;
            }
        }

        private void DrawCharacterSelect()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.05f, 0.06f, 0.10f, 0.72f));

            GUI.Label(new Rect(0, 18, w, 44), "LET. THEM. EAT.", _titleStyle);
            GUI.Label(new Rect(0, 60, w, 24), "Unlimited Ammo • Procedural Mall Store Raids • Duct-Taped HACKJOB Evolutions", _centerStyle);

            var chars = _gm.Database.Characters;
            float cardW = Mathf.Min(235f, (w - 100f) / chars.Count - 12f);
            float cardH = 276f;
            float totalW = chars.Count * cardW + (chars.Count - 1) * 14f;
            float startX = (w - totalW) * 0.5f;
            float startY = 98f;

            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                bool selected = _gm.SelectedCharacter == c.id;
                Rect r = new Rect(startX + i * (cardW + 14f), startY, cardW, cardH);

                DrawRect(r, selected ? new Color(0.18f, 0.24f, 0.38f, 0.96f) : new Color(0.10f, 0.12f, 0.18f, 0.92f));
                DrawRect(new Rect(r.x, r.y, r.width, 8f), c.accentColor);

                GUI.Label(new Rect(r.x + 12, r.y + 14, r.width - 24, 24), c.displayName, _boldStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 36, r.width - 24, 20), c.title, _smallStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 58, r.width - 24, 52), c.cheekyBio, _smallStyle);

                var startW = _gm.Database.GetWeapon(c.startingWeapon);
                var cat = _gm.Database.GetItem(startW.catalystItem);
                GUI.Label(new Rect(r.x + 12, r.y + 114, r.width - 24, 24), $"Gun: {startW.displayName}", _boldStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 136, r.width - 24, 34), $"HackJob (+{cat.displayName}): {startW.hackJobName}", _hintStyle);
                GUI.Label(new Rect(r.x + 12, r.y + 172, r.width - 24, 54), $"Passive ({c.uniqueBuffName}):\n{c.uniqueBuffDescription}", _smallStyle);

                if (GUI.Button(new Rect(r.x + 14, r.y + r.height - 38, r.width - 28, 28), selected ? "SELECTED" : "PICK SURVIVOR"))
                {
                    _gm.SelectedCharacter = c.id;
                }
            }

            // Control Style Selector Bar (persisted via PlayerPrefs)
            float ctrlBarW = Mathf.Min(720f, w - 40f);
            float ctrlBarX = (w - ctrlBarW) * 0.5f;
            float ctrlBarY = startY + cardH + 14f;
            DrawRect(new Rect(ctrlBarX, ctrlBarY, ctrlBarW, 44f), new Color(0.08f, 0.10f, 0.16f, 0.94f));
            GUI.Label(new Rect(ctrlBarX + 12f, ctrlBarY + 12f, 92f, 22f), "CONTROLS:", _hintStyle);

            bool isAuto = _gm.AimMode == AimControlMode.Auto;
            float btnAreaX = ctrlBarX + 106f;
            float btnAreaW = ctrlBarW - 118f;
            float autoW = btnAreaW * 0.36f;
            float manualW = btnAreaW * 0.36f;
            float afW = btnAreaW - autoW - manualW - 16f;

            Rect autoR = new Rect(btnAreaX, ctrlBarY + 7f, autoW, 30f);
            Rect manualR = new Rect(autoR.xMax + 8f, ctrlBarY + 7f, manualW, 30f);
            Rect afR = new Rect(manualR.xMax + 8f, ctrlBarY + 7f, afW, 30f);

            if (isAuto) DrawRect(new Rect(autoR.x - 2f, autoR.y - 2f, autoR.width + 4f, autoR.height + 4f), new Color(0.28f, 0.94f, 1.00f));
            if (GUI.Button(autoR, isAuto ? "★ AUTO AIM (180° cone)" : "AUTO AIM (180° cone)"))
            {
                _gm.SetAimMode(AimControlMode.Auto, showToast: false, persist: true);
            }

            if (!isAuto) DrawRect(new Rect(manualR.x - 2f, manualR.y - 2f, manualR.width + 4f, manualR.height + 4f), new Color(1.00f, 0.78f, 0.22f));
            if (GUI.Button(manualR, !isAuto ? "★ MANUAL TWIN-STICK" : "MANUAL TWIN-STICK"))
            {
                _gm.SetAimMode(AimControlMode.Manual, showToast: false, persist: true);
            }

            if (_gm.ManualAutoFire) DrawRect(new Rect(afR.x - 2f, afR.y - 2f, afR.width + 4f, afR.height + 4f), new Color(0.32f, 0.96f, 0.56f));
            if (GUI.Button(afR, _gm.ManualAutoFire ? "Auto-Fire: ON [Y]" : "Auto-Fire: OFF [Y]"))
            {
                _gm.SetManualAutoFire(!_gm.ManualAutoFire, showToast: false, persist: true);
            }

            float btnY = ctrlBarY + 54f;
            if (GUI.Button(new Rect(w * 0.5f - 230, btnY, 200, 42), $"Reroll Mall (#{_gm.MallSeed})"))
            {
                _gm.RerollMallSeed();
            }
            if (GUI.Button(new Rect(w * 0.5f + 10, btnY, 220, 42), "ENTER THE MALL!"))
            {
                _gm.StartRun(_gm.SelectedCharacter);
            }

            GUI.Label(new Rect(16, btnY + 48, w - 32, 42),
                "WASD/LS Move | [T]/Back: Auto/Manual | [Y]/Y: Auto-Fire | Mouse/RS Aim + LMB/RT Fire | SPACE/A Hop | Shift/B Slide | F/X Segway & Doors | Esc/Start Pause",
                _smallStyle);
        }

        private void DrawGameplayHUD()
        {
            var s = _gm.Stats;
            float w = Screen.width;

            // Top-Left Stats Panel (expands slightly when NanoTech Shield is active)
            bool hasShield = s.MaxShield > 0f;
            float topPanelH = hasShield ? 136f : 118f;
            DrawRect(new Rect(14, 14, 295, topPanelH), new Color(0.06f, 0.08f, 0.13f, 0.86f));
            GUI.Label(new Rect(24, 20, 275, 22), $"{s.Character.displayName}  —  Lv.{s.Level}", _boldStyle);

            string hpLabel = s.HunkySuitRegenPerSec > 0f
                ? $"HP {Mathf.CeilToInt(s.CurrentHp)} / {Mathf.CeilToInt(s.MaxHp)}  (+{s.HunkySuitRegenPerSec:0.0}/s)"
                : $"HP {Mathf.CeilToInt(s.CurrentHp)} / {Mathf.CeilToInt(s.MaxHp)}";
            DrawBar(new Rect(24, 46, 275, 18), s.CurrentHp / Mathf.Max(1f, s.MaxHp),
                new Color(0.92f, 0.22f, 0.26f), hpLabel);

            float nextBarY = 70f;
            if (hasShield)
            {
                DrawBar(new Rect(24, nextBarY, 275, 14), s.CurrentShield / Mathf.Max(1f, s.MaxShield),
                    new Color(0.20f, 0.86f, 1.00f), $"SHIELD {Mathf.CeilToInt(s.CurrentShield)} / {Mathf.CeilToInt(s.MaxShield)}");
                nextBarY += 18f;
            }

            DrawBar(new Rect(24, nextBarY, 275, 14), s.CurrentXp / Mathf.Max(1f, s.XpToNextLevel),
                new Color(0.24f, 0.90f, 0.64f), $"XP {Mathf.FloorToInt(s.CurrentXp)} / {Mathf.FloorToInt(s.XpToNextLevel)}");

            GUI.Label(new Rect(24, nextBarY + 22f, 275, 22),
                $"Kills: {s.Kills}  |  Horde: {_gm.Horde.AliveCount}  |  HackJobs: {s.HackJobsForged}", _smallStyle);

            // Food Court Zone Indicator Badge, Food Heal Toast, Chest Pickup Toast & Fall Damage Warning
            float statusY = 14f + topPanelH + 6f;
            bool inFoodCourt = _gm.Mall != null && _gm.Player != null &&
                _gm.Mall.TryGetFoodCourtAt(_gm.Player.transform.position, out var activeFoodCourt);
            if (inFoodCourt)
            {
                int remainingHere = 0;
                int totalHere = 0;
                if (_gm.Loot != null && _gm.Loot.FoodPickups != null)
                {
                    for (int i = 0; i < _gm.Loot.FoodPickups.Count; i++)
                    {
                        var f = _gm.Loot.FoodPickups[i];
                        if (Mathf.Abs(f.Position.y - activeFoodCourt.FloorY) <= 1.8f &&
                            activeFoodCourt.BoundsXZ.Contains(new Vector2(f.Position.x, f.Position.z)))
                        {
                            totalHere++;
                            if (!f.Eaten) remainingHere++;
                        }
                    }
                }
                DrawRect(new Rect(14, statusY, 295, 28), new Color(0.06f, 0.22f, 0.12f, 0.92f));
                DrawRect(new Rect(14, statusY, 5, 28), new Color(0.24f, 0.96f, 0.48f, 1f));
                string fcLabel = remainingHere > 0
                    ? $"FOOD COURT  •  {remainingHere}/{totalHere} FOOD LEFT"
                    : "FOOD COURT  •  ALL FOOD EATEN";
                Color prevCol = GUI.contentColor;
                GUI.contentColor = new Color(0.42f, 1.00f, 0.56f);
                GUI.Label(new Rect(26, statusY + 4, 275, 22), fcLabel, _boldStyle);
                GUI.contentColor = prevCol;
                statusY += 34f;
            }

            if (_gm.Loot != null && _gm.Loot.LastFoodEatenTimer > 0f)
            {
                DrawRect(new Rect(14, statusY, 295, 24), new Color(0.10f, 0.30f, 0.16f, 0.92f));
                Color prevCol = GUI.contentColor;
                GUI.contentColor = new Color(0.55f, 1.00f, 0.62f);
                GUI.Label(new Rect(24, statusY + 3, 275, 20), _gm.Loot.LastFoodEatenMessage, _hintStyle);
                GUI.contentColor = prevCol;
                statusY += 30f;
            }

            if (_gm.LastPickupToastTimer > 0f && !string.IsNullOrEmpty(_gm.LastPickupToast))
            {
                float alpha = Mathf.Clamp01(_gm.LastPickupToastTimer / 0.45f);
                DrawRect(new Rect(14, statusY, 340, 24), new Color(0.08f, 0.10f, 0.18f, 0.92f * alpha));
                DrawRect(new Rect(14, statusY, 4, 24), new Color(_gm.LastPickupToastColor.r, _gm.LastPickupToastColor.g, _gm.LastPickupToastColor.b, alpha));
                Color prevCol = GUI.contentColor;
                GUI.contentColor = new Color(_gm.LastPickupToastColor.r, _gm.LastPickupToastColor.g, _gm.LastPickupToastColor.b, alpha);
                GUI.Label(new Rect(24, statusY + 3, 326, 20), _gm.LastPickupToast, _hintStyle);
                GUI.contentColor = prevCol;
                statusY += 30f;
            }

            if (_gm.Player != null && _gm.Player.LastFallDamageTimer > 0f)
            {
                float alpha = Mathf.Clamp01(_gm.Player.LastFallDamageTimer / 0.4f);
                DrawRect(new Rect(14, statusY, 295, 28), new Color(0.42f, 0.05f, 0.07f, 0.94f * alpha));
                DrawRect(new Rect(14, statusY, 5, 28), new Color(1.00f, 0.22f, 0.24f, alpha));
                Color prevCol = GUI.contentColor;
                GUI.contentColor = new Color(1.00f, 0.44f, 0.44f, alpha);
                GUI.Label(new Rect(26, statusY + 4, 275, 22), _gm.Player.LastFallDamageText, _boldStyle);
                GUI.contentColor = prevCol;
                statusY += 34f;
            }

            // Mounted Mall Cop Segway Battery Bar (near health/dash area)
            if (_gm.Segways != null && _gm.Segways.IsMounted && _gm.Segways.MountedSegway != null)
            {
                var mounted = _gm.Segways.MountedSegway;
                float pct = mounted.BatteryPercent;
                bool lowBat = pct < _gm.Segways.Config.lowBatteryThreshold;
                bool blinkWarn = lowBat && Mathf.Sin(Time.unscaledTime * 14f) > 0f;
                Color batCol = SegwayManager.GetBatteryColor(pct, mounted.IsDead);

                DrawRect(new Rect(14, statusY, 295, 50), blinkWarn
                    ? new Color(0.32f, 0.08f, 0.08f, 0.94f)
                    : new Color(0.06f, 0.09f, 0.16f, 0.92f));
                DrawRect(new Rect(14, statusY, 4, 50), batCol);
                GUI.DrawTexture(new Rect(22, statusY + 7, 36, 36), IconGenerator.GetSegwayIcon());

                string title = lowBat
                    ? $"SEGWAY LOW BATTERY!  •  [F] PARK"
                    : $"MALL COP SEGWAY ({_gm.Segways.Config.speedMultiplier:0.00}x)  •  [F] PARK";
                GUI.Label(new Rect(64, statusY + 4, 240, 18), title, _hintStyle);
                DrawBar(new Rect(64, statusY + 24, 236, 18), pct / 100f, batCol,
                    $"BATTERY  {Mathf.CeilToInt(pct)}%");
                statusY += 56f;
            }

            // Top-Center Timer & Miniboss Bar
            int mins = Mathf.FloorToInt(s.ElapsedTime / 60f);
            int secs = Mathf.FloorToInt(s.ElapsedTime % 60f);
            DrawRect(new Rect(w * 0.5f - 95, 14, 190, 34), new Color(0.06f, 0.08f, 0.13f, 0.86f));
            GUI.Label(new Rect(w * 0.5f - 95, 16, 190, 30), $"{mins:00}:{secs:00}  •  MALL #{_gm.MallSeed}", _centerStyle);

            if (_gm.Horde.ActiveBossIndex >= 0)
            {
                var boss = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex];
                DrawRect(new Rect(w * 0.5f - 210, 56, 420, 44), new Color(0.14f, 0.04f, 0.08f, 0.90f));
                GUI.Label(new Rect(w * 0.5f - 205, 58, 410, 20), boss.DisplayName, _centerStyle);
                DrawBar(new Rect(w * 0.5f - 200, 78, 400, 16), boss.Hp / Mathf.Max(1f, boss.MaxHp),
                    new Color(1f, 0.34f, 0.18f), $"{Mathf.CeilToInt(boss.Hp)} HP");
            }

            if (_gm.BannerTimer > 0f)
            {
                DrawRect(new Rect(w * 0.5f - 290, 110, 580, 34), new Color(0.95f, 0.65f, 0.12f, 0.94f));
                GUI.Label(new Rect(w * 0.5f - 285, 112, 570, 30), _gm.BannerText, _centerStyle);
            }

            // Gated Store Security Shutter HP Bar (when recently hit or within 10 units of an intact shutter)
            DrawActiveShutterBar(w);

            // Bottom-Left Permanent Loadout Panel: WEAPONS X/2 & ITEMS X/4
            float panelY = Screen.height - 122f;

            // Slot-Free Small Stackable Pickups ("Snacks & Trinkets") Stack List right above loadout panel
            if (s.PickupOrder.Count > 0)
            {
                const float chipW = 136f;
                const float chipH = 26f;
                const float chipGap = 6f;
                const int perRow = 4;
                int rows = Mathf.CeilToInt(s.PickupOrder.Count / (float)perRow);
                float stripH = rows * (chipH + 4f) + 22f;
                float stripY = panelY - stripH - 6f;
                DrawRect(new Rect(14, stripY, 566, stripH), new Color(0.06f, 0.08f, 0.13f, 0.84f));
                GUI.Label(new Rect(24, stripY + 3, 540, 18), $"SNACKS & TRINKETS ({s.TotalPickupsCollected} STACKS — NO SLOT)", _hintStyle);

                for (int i = 0; i < s.PickupOrder.Count; i++)
                {
                    PickupId pid = s.PickupOrder[i];
                    var pData = _gm.Database.GetPickup(pid);
                    int stacks = s.GetPickupStacks(pid);
                    int colIdx = i % perRow;
                    int rowIdx = i / perRow;
                    float cx = 20f + colIdx * (chipW + chipGap);
                    float cy = stripY + 20f + rowIdx * (chipH + 4f);
                    DrawRect(new Rect(cx, cy, chipW, chipH), new Color(0.11f, 0.14f, 0.22f, 0.94f));
                    GUI.DrawTexture(new Rect(cx + 3f, cy + 3f, 20f, 20f), IconGenerator.GetPickupIcon(pid));
                    GUI.Label(new Rect(cx + 26f, cy + 4f, chipW - 28f, 18f), $"{pData.displayName} x{stacks}", _smallStyle);
                }
            }

            DrawRect(new Rect(14, panelY, 566, 108), new Color(0.06f, 0.08f, 0.13f, 0.88f));

            // Weapons row (X/2 slots)
            GUI.Label(new Rect(24, panelY + 6, 118, 20),
                $"WEAPONS {s.Weapons.Count}/{RunStats.MaxWeaponSlots}", _hintStyle);
            for (int slot = 0; slot < RunStats.MaxWeaponSlots; slot++)
            {
                Rect wr = new Rect(144 + slot * 212, panelY + 6, 204, 34);
                if (slot < s.Weapons.Count)
                {
                    var eq = s.Weapons[slot];
                    DrawRect(wr, eq.IsHackJob ? new Color(0.24f, 0.13f, 0.05f, 0.95f) : new Color(0.12f, 0.15f, 0.22f, 0.95f));
                    DrawRect(new Rect(wr.x, wr.y, 4, wr.height), eq.ActiveColor);
                    string tag = eq.IsHackJob ? $"★HJ Lv.{eq.Level}" : $"Lv.{eq.Level}";
                    GUI.Label(new Rect(wr.x + 8, wr.y + 7, wr.width - 12, 22), $"{eq.ActiveName}  {tag}", _smallStyle);
                }
                else
                {
                    DrawRect(wr, new Color(0.09f, 0.11f, 0.16f, 0.65f));
                    GUI.Label(new Rect(wr.x + 8, wr.y + 7, wr.width - 16, 22), "[ EMPTY WEAPON SLOT ]", _smallStyle);
                }
            }

            // Items row (X/4 slots)
            GUI.Label(new Rect(24, panelY + 54, 118, 20),
                $"ITEMS {s.EquippedItems.Count}/{RunStats.MaxItemSlots}", _hintStyle);
            for (int slot = 0; slot < RunStats.MaxItemSlots; slot++)
            {
                Rect ir = new Rect(144 + slot * 106, panelY + 46, 98, 52);
                if (slot < s.EquippedItems.Count)
                {
                    var eq = s.EquippedItems[slot];
                    DrawRect(ir, eq.IsHackJob ? new Color(0.26f, 0.14f, 0.05f, 0.96f) : new Color(0.12f, 0.15f, 0.22f, 0.95f));
                    if (eq.IsHackJob) DrawRect(new Rect(ir.x, ir.y, ir.width, 3), new Color(0.984f, 0.573f, 0.235f));
                    var tex = IconGenerator.GetItemIcon(eq.Data.id);
                    GUI.DrawTexture(new Rect(ir.x + 6, ir.y + 8, 36, 36), tex);
                    string lvTxt = eq.Data.id == ItemId.GodsGift
                        ? $"★Lv.{eq.Level}\n{s.GodsGiftBabyCount}x"
                        : (eq.IsHackJob ? $"★Lv.{eq.Level}" : $"Lv.{eq.Level}");
                    GUI.Label(new Rect(ir.x + 46, eq.Data.id == ItemId.GodsGift ? ir.y + 8 : ir.y + 15, 48, 36), lvTxt, _hintStyle);
                }
                else
                {
                    DrawRect(ir, new Color(0.09f, 0.11f, 0.16f, 0.65f));
                    GUI.Label(new Rect(ir.x + 12, ir.y + 15, ir.width - 24, 22), "EMPTY", _smallStyle);
                }
            }

            // Bottom-Right Controls Strip
            float ctrlW = Mathf.Clamp(w - 606f, 290f, 490f);
            float ctrlH = ctrlW < 440f ? 56f : 44f;
            float ctrlX = w - ctrlW - 14f;
            float ctrlY = ctrlX < 588f ? Screen.height - 122f - ctrlH - 8f : Screen.height - ctrlH - 14f;
            DrawRect(new Rect(ctrlX, ctrlY, ctrlW, ctrlH), new Color(0.06f, 0.08f, 0.13f, 0.80f));
            GUI.Label(new Rect(ctrlX + 10f, ctrlY + 4f, ctrlW - 20f, ctrlH - 8f),
                "[T] Auto/Manual | [Y] Auto-Fire | [Esc] Pause | WASD/LS Move | LMB/RT Fire | SPACE/A Hop | Shift/B Slide | F/X Segway/Door",
                _smallStyle);

            // Nearby parked Segway battery labels (within 6u), [F] Ride/Park prompt, and BATTERY DEAD alert
            DrawSegwayWorldLabelsAndPrompt(w);

            // Top-Right Procedural Mall Minimap
            DrawMinimap(new Rect(w - 178, 14, 164, 164), inFoodCourt);

            // Control Mode HUD Badge (below minimap) & brief switch toast
            DrawControlModeBadgeAndToast(w);
        }

        private void DrawSegwayWorldLabelsAndPrompt(float screenW)
        {
            if (_gm.Segways == null || _gm.Player == null) return;
            Camera cam = Camera.main;
            Vector3 pPos = _gm.Player.transform.position;
            float labelRange = _gm.Segways.Config != null ? _gm.Segways.Config.labelRange : 6.0f;
            float labelRangeSq = labelRange * labelRange;

            // 1. Tiny battery %-label above each nearby parked Segway (within 6u)
            if (cam != null)
            {
                var list = _gm.Segways.Segways;
                for (int i = 0; i < list.Count; i++)
                {
                    var seg = list[i];
                    if (seg.IsMounted) continue;
                    if (Mathf.Abs(seg.Position.y - pPos.y) > 2.2f) continue;

                    float dx = seg.Position.x - pPos.x;
                    float dz = seg.Position.z - pPos.z;
                    if (dx * dx + dz * dz > labelRangeSq) continue;

                    Vector3 screenPt = cam.WorldToScreenPoint(seg.Position + Vector3.up * 2.05f);
                    if (screenPt.z <= 0.1f) continue;

                    float guiX = screenPt.x;
                    float guiY = Screen.height - screenPt.y;
                    if (guiX < -40f || guiX > Screen.width + 40f || guiY < -20f || guiY > Screen.height + 20f) continue;

                    float pct = seg.BatteryPercent;
                    bool dead = seg.IsDead || pct <= 0.01f;
                    string txt = dead ? "DEAD 0%" : $"SEG {Mathf.RoundToInt(pct)}%";
                    Color col = SegwayManager.GetBatteryColor(pct, dead);

                    Rect pill = new Rect(guiX - 34f, guiY - 11f, 68f, 20f);
                    DrawRect(pill, new Color(0.05f, 0.07f, 0.12f, 0.86f));
                    DrawRect(new Rect(pill.x, pill.yMax - 2.5f, pill.width * (dead ? 1f : Mathf.Clamp01(pct / 100f)), 2.5f), col);
                    Color prev = GUI.contentColor;
                    GUI.contentColor = col;
                    GUI.Label(pill, txt, _segwayPillStyle);
                    GUI.contentColor = prev;
                }
            }

            // 2. Floating Segway alert (e.g. "BATTERY DEAD!" on auto-dismount)
            if (_gm.Segways.FloatingAlertTimer > 0f && !string.IsNullOrEmpty(_gm.Segways.FloatingAlertText))
            {
                float alpha = Mathf.Clamp01(_gm.Segways.FloatingAlertTimer / 0.5f);
                Color ac = _gm.Segways.FloatingAlertColor;
                float alertY = Screen.height * 0.36f;
                if (cam != null)
                {
                    Vector3 pScreen = cam.WorldToScreenPoint(pPos + Vector3.up * 2.65f);
                    if (pScreen.z > 0.1f)
                        alertY = Mathf.Clamp(Screen.height - pScreen.y - 16f, 120f, Screen.height - 200f);
                }
                Rect ar = new Rect(screenW * 0.5f - 165f, alertY, 330f, 34f);
                DrawRect(ar, new Color(0.10f, 0.04f, 0.06f, 0.92f * alpha));
                DrawRect(new Rect(ar.x, ar.y, ar.width, 3f), new Color(ac.r, ac.g, ac.b, alpha));
                Color prev = GUI.contentColor;
                GUI.contentColor = new Color(ac.r, ac.g, ac.b, alpha);
                GUI.Label(ar, _gm.Segways.FloatingAlertText, _centerStyle);
                GUI.contentColor = prev;
            }

            // 3. Interact prompt pill: "[F] Ride Segway (73%)" or "[F] Park Segway"
            if (_gm.State == GameState.Playing && !string.IsNullOrEmpty(_gm.Segways.InteractPrompt))
            {
                Color accent = _gm.Segways.IsMounted && _gm.Segways.MountedSegway != null
                    ? SegwayManager.GetBatteryColor(_gm.Segways.MountedSegway.BatteryPercent, _gm.Segways.MountedSegway.IsDead)
                    : (_gm.Segways.NearestMountableSegway != null
                        ? SegwayManager.GetBatteryColor(_gm.Segways.NearestMountableSegway.BatteryPercent, _gm.Segways.NearestMountableSegway.IsDead)
                        : new Color(1.00f, 0.78f, 0.18f));

                float pw = 264f;
                float ph = 32f;
                Rect pr = new Rect(screenW * 0.5f - pw * 0.5f, Screen.height - 166f, pw, ph);
                DrawRect(pr, new Color(0.06f, 0.09f, 0.16f, 0.92f));
                DrawRect(new Rect(pr.x, pr.y, 5f, pr.height), accent);
                DrawRect(new Rect(pr.xMax - 5f, pr.y, 5f, pr.height), accent);
                GUI.Label(pr, _gm.Segways.InteractPrompt, _shutterStyle);
            }
        }

        private void DrawActiveShutterBar(float screenW)
        {
            var mall = _gm.Mall;
            if (mall == null || mall.Shutters == null || mall.Shutters.Count == 0) return;

            StoreShutterInfo activeShutter = null;
            if (mall.LastHitShutter != null && !mall.LastHitShutter.Broken && mall.LastHitShutterTimer > 0f)
            {
                activeShutter = mall.LastHitShutter;
            }
            else if (_gm.Player != null)
            {
                Vector3 pPos = _gm.Player.transform.position;
                float bestDistSq = 10f * 10f;
                for (int i = 0; i < mall.Shutters.Count; i++)
                {
                    var sh = mall.Shutters[i];
                    if (sh.Broken) continue;
                    float dx = pPos.x - sh.Center.x;
                    float dz = pPos.z - sh.Center.z;
                    float dSq = dx * dx + dz * dz;
                    if (dSq <= bestDistSq && Mathf.Abs(pPos.y - sh.Center.y) < 3.5f)
                    {
                        bestDistSq = dSq;
                        activeShutter = sh;
                    }
                }
            }

            if (activeShutter == null) return;

            float barW = 500f;
            float barH = 48f;
            float barX = screenW * 0.5f - barW * 0.5f;
            float barY = 56f;
            if (_gm.Horde != null && _gm.Horde.ActiveBossIndex >= 0) barY = 106f;
            if (_gm.BannerTimer > 0f) barY = Mathf.Max(barY, 150f);

            DrawRect(new Rect(barX, barY, barW, barH), new Color(0.11f, 0.08f, 0.03f, 0.92f));
            DrawRect(new Rect(barX, barY, barW, 3f), new Color(1.00f, 0.72f, 0.12f, 1f));
            GUI.Label(new Rect(barX + 8f, barY + 4f, barW - 16f, 20f),
                $"{activeShutter.StoreName} SHUTTER — SHOOT TO BREACH (3x CHESTS)", _shutterStyle);
            DrawBar(new Rect(barX + 14f, barY + 26f, barW - 28f, 16f),
                activeShutter.Hp / Mathf.Max(1f, activeShutter.MaxHp),
                new Color(1.00f, 0.68f, 0.12f),
                $"{Mathf.CeilToInt(activeShutter.Hp)} / {Mathf.CeilToInt(activeShutter.MaxHp)} HP");
        }

        private void DrawMinimap(Rect mapRect, bool inFoodCourt)
        {
            DrawRect(mapRect, new Color(0.06f, 0.08f, 0.13f, 0.88f));
            float ext = _gm.Mall.HalfExtent;

            System.Func<float, float> toX = wx => mapRect.x + ((wx + ext) / (ext * 2f)) * mapRect.width;
            System.Func<float, float> toY = wz => mapRect.y + ((ext - wz) / (ext * 2f)) * mapRect.height;

            // Softly tint dedicated Food Court healing zones on the Mall Radar
            if (_gm.Mall.FoodCourts != null)
            {
                Color fcTint = new Color(0.22f, 0.82f, 0.42f, 0.30f);
                for (int i = 0; i < _gm.Mall.FoodCourts.Count; i++)
                {
                    var fc = _gm.Mall.FoodCourts[i];
                    float fx0 = toX(fc.BoundsXZ.xMin), fx1 = toX(fc.BoundsXZ.xMax);
                    float fy0 = toY(fc.BoundsXZ.yMax), fy1 = toY(fc.BoundsXZ.yMin);
                    DrawRect(new Rect(fx0, fy0, Mathf.Max(4f, fx1 - fx0), Mathf.Max(4f, fy1 - fy0)), fcTint);
                }
            }

            foreach (var wall in _gm.Mall.Walls)
            {
                if (!wall.BlocksAtHeight(0.5f)) continue;
                float x0 = toX(wall.MinX), x1 = toX(wall.MaxX);
                float y0 = toY(wall.MaxZ), y1 = toY(wall.MinZ);
                DrawRect(new Rect(x0, y0, Mathf.Max(2f, x1 - x0), Mathf.Max(2f, y1 - y0)), new Color(0.45f, 0.50f, 0.60f, 0.9f));
            }

            // Intact Gated Store Security Shutters (bright amber bars across doorways)
            if (_gm.Mall.Shutters != null)
            {
                Color shutterCol = new Color(1.00f, 0.72f, 0.10f, 1f);
                for (int i = 0; i < _gm.Mall.Shutters.Count; i++)
                {
                    var sh = _gm.Mall.Shutters[i];
                    if (sh.Broken) continue;
                    float sx0 = toX(sh.MinX), sx1 = toX(sh.MaxX);
                    float sy0 = toY(sh.MaxZ), sy1 = toY(sh.MinZ);
                    float rw = Mathf.Max(3.5f, sx1 - sx0);
                    float rh = Mathf.Max(3.5f, sy1 - sy0);
                    float rx = (sx0 + sx1 - rw) * 0.5f;
                    float ry = (sy0 + sy1 - rh) * 0.5f;
                    DrawRect(new Rect(rx, ry, rw, rh), shutterCol);
                }
            }

            foreach (var c in _gm.Loot.Crates)
            {
                if (c.Opened) continue;
                float cx = toX(c.Position.x), cy = toY(c.Position.z);
                float sz = c.IsBossCrate ? 7f : 5f;
                DrawRect(new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz),
                    c.IsBossCrate ? new Color(1f, 0.82f, 0.14f) : new Color(0.24f, 0.92f, 1f));
            }

            // Uneaten finite Food Court healing pickups (bright green healing crosses — vanish once eaten!)
            if (_gm.Loot.FoodPickups != null)
            {
                Color foodGreen = new Color(0.22f, 1.00f, 0.42f, 1f);
                for (int i = 0; i < _gm.Loot.FoodPickups.Count; i++)
                {
                    var f = _gm.Loot.FoodPickups[i];
                    if (f.Eaten) continue;
                    float fx = toX(f.Position.x), fy = toY(f.Position.z);
                    DrawRect(new Rect(fx - 3.5f, fy - 1.2f, 7f, 2.4f), foodGreen);
                    DrawRect(new Rect(fx - 1.2f, fy - 3.5f, 2.4f, 7f), foodGreen);
                }
            }

            // Active Anchor Department Store Risk Shrines (red dots)
            foreach (var shrine in _gm.Loot.Shrines)
            {
                if (shrine.Triggered) continue;
                float sx = toX(shrine.Position.x), sy = toY(shrine.Position.z);
                DrawRect(new Rect(sx - 3.5f, sy - 3.5f, 7f, 7f), new Color(1.00f, 0.18f, 0.26f));
            }

            // Pinned Secret Backrooms Maintenance Door (small yellow dot)
            var backPos = _gm.Mall.BackroomsDoorPosition;
            DrawRect(new Rect(toX(backPos.x) - 2.5f, toY(backPos.z) - 2.5f, 5f, 5f), new Color(1.00f, 0.90f, 0.24f));

            // Mall Cop Segways (small dots: amber-gold w/ navy border if charged, dim grey if dead husk)
            if (_gm.Segways != null && _gm.Segways.Segways != null)
            {
                Color segBorder = new Color(0.08f, 0.14f, 0.28f, 0.95f);
                Color segAlive = new Color(1.00f, 0.78f, 0.16f, 1.00f);
                Color segDead = new Color(0.46f, 0.49f, 0.54f, 0.85f);
                for (int i = 0; i < _gm.Segways.Segways.Count; i++)
                {
                    var seg = _gm.Segways.Segways[i];
                    if (seg.IsMounted) continue;
                    float vx = toX(seg.Position.x), vy = toY(seg.Position.z);
                    bool dead = seg.IsDead || seg.Battery <= 0.01f;
                    DrawRect(new Rect(vx - 3f, vy - 3f, 6f, 6f), segBorder);
                    DrawRect(new Rect(vx - 2f, vy - 2f, 4f, 4f), dead ? segDead : segAlive);
                }
            }

            if (_gm.Horde.ActiveBossIndex >= 0)
            {
                var bp = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex].Position;
                DrawRect(new Rect(toX(bp.x) - 4, toY(bp.z) - 4, 8, 8), new Color(1f, 0.22f, 0.22f));
            }

            var pp = _gm.Player.transform.position;
            DrawRect(new Rect(toX(pp.x) - 3.5f, toY(pp.z) - 3.5f, 7, 7), Color.white);

            // Floor Indicator Badge (1F vs 2F, or FOOD COURT highlight when inside one)
            float floor2Threshold = (_gm.Mall != null ? _gm.Mall.Floor2Y : 8.8f) - 1.5f;
            bool onSecondFloor = pp.y >= floor2Threshold;
            string floorTag = onSecondFloor ? "2F" : "1F";
            Rect badgeRect = new Rect(mapRect.x, mapRect.yMax + 4f, mapRect.width, 22f);
            DrawRect(badgeRect, inFoodCourt ? new Color(0.06f, 0.22f, 0.12f, 0.92f) : new Color(0.06f, 0.08f, 0.13f, 0.88f));
            DrawRect(new Rect(badgeRect.x + 6f, badgeRect.y + 3f, 28f, 16f),
                inFoodCourt ? new Color(0.18f, 0.68f, 0.34f) : (onSecondFloor ? new Color(0.14f, 0.50f, 0.72f) : new Color(0.62f, 0.36f, 0.08f)));
            GUI.Label(new Rect(badgeRect.x + 12f, badgeRect.y + 2f, 24f, 18f), floorTag, _smallStyle);
            GUI.Label(new Rect(badgeRect.x + 40f, badgeRect.y + 2f, badgeRect.width - 44f, 18f),
                inFoodCourt ? "FOOD COURT" : (onSecondFloor ? "MEZZANINE 2F" : "MALL RADAR • 1F"), _hintStyle);
        }

        private void DrawControlModeBadgeAndToast(float screenW)
        {
            // Small HUD badge below minimap floor tag: "AUTO AIM", "MANUAL", or "MANUAL + AUTO-FIRE"
            string badgeText = _gm.GetControlModeBadgeText();
            Color accent = _gm.AimMode == AimControlMode.Auto
                ? new Color(0.28f, 0.94f, 1.00f)
                : (_gm.ManualAutoFire ? new Color(0.32f, 0.96f, 0.56f) : new Color(1.00f, 0.78f, 0.22f));

            Rect badgeRect = new Rect(screenW - 178f, 208f, 164f, 36f);
            DrawRect(badgeRect, new Color(0.06f, 0.08f, 0.13f, 0.90f));
            DrawRect(new Rect(badgeRect.x, badgeRect.y, 4f, badgeRect.height), accent);

            Color prevCol = GUI.contentColor;
            GUI.contentColor = accent;
            GUI.Label(new Rect(badgeRect.x + 8f, badgeRect.y + 2f, badgeRect.width - 12f, 17f), badgeText, _hintStyle);
            GUI.contentColor = new Color(0.76f, 0.80f, 0.88f);
            GUI.Label(new Rect(badgeRect.x + 8f, badgeRect.y + 18f, badgeRect.width - 12f, 16f), "[T] Mode • [Y] Auto-Fire", _smallStyle);
            GUI.contentColor = prevCol;

            // Brief control-switch toast
            if (_gm.ControlToastTimer > 0f && !string.IsNullOrEmpty(_gm.ControlToastText))
            {
                float alpha = Mathf.Clamp01(_gm.ControlToastTimer / 0.45f);
                Color tc = _gm.ControlToastColor;
                float tw = 400f;
                float th = 32f;
                Rect tr = new Rect(screenW * 0.5f - tw * 0.5f, Screen.height - 206f, tw, th);
                DrawRect(tr, new Color(0.06f, 0.08f, 0.14f, 0.94f * alpha));
                DrawRect(new Rect(tr.x, tr.y, 5f, tr.height), new Color(tc.r, tc.g, tc.b, alpha));
                DrawRect(new Rect(tr.xMax - 5f, tr.y, 5f, tr.height), new Color(tc.r, tc.g, tc.b, alpha));
                Color prev = GUI.contentColor;
                GUI.contentColor = new Color(tc.r, tc.g, tc.b, alpha);
                GUI.Label(tr, _gm.ControlToastText, _shutterStyle);
                GUI.contentColor = prev;
            }
        }

        private void DrawPauseModal()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.03f, 0.04f, 0.08f, 0.78f));

            float boxW = Mathf.Min(560f, w - 40f);
            float boxH = 380f;
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            DrawRect(new Rect(bx, by, boxW, boxH), new Color(0.09f, 0.11f, 0.17f, 0.98f));
            DrawRect(new Rect(bx, by, boxW, 8f), new Color(1.00f, 0.78f, 0.22f));

            GUI.Label(new Rect(bx, by + 16f, boxW, 40f), "PAUSED", _titleStyle);
            GUI.Label(new Rect(bx + 20f, by + 62f, boxW - 40f, 22f),
                "CONTROLS (Unlimited Ammo — Fire-Rate / Cooldown Only)", _hintStyle);

            bool isAuto = _gm.AimMode == AimControlMode.Auto;
            float halfBtnW = (boxW - 52f) * 0.5f;
            Rect autoR = new Rect(bx + 20f, by + 90f, halfBtnW, 38f);
            Rect manualR = new Rect(autoR.xMax + 12f, by + 90f, halfBtnW, 38f);

            if (isAuto) DrawRect(new Rect(autoR.x - 2f, autoR.y - 2f, autoR.width + 4f, autoR.height + 4f), new Color(0.28f, 0.94f, 1.00f));
            if (GUI.Button(autoR, isAuto ? "★ AUTO AIM (180° cone)" : "AUTO AIM (180° cone)"))
            {
                _gm.SetAimMode(AimControlMode.Auto, showToast: true, persist: true);
            }

            if (!isAuto) DrawRect(new Rect(manualR.x - 2f, manualR.y - 2f, manualR.width + 4f, manualR.height + 4f), new Color(1.00f, 0.78f, 0.22f));
            if (GUI.Button(manualR, !isAuto ? "★ MANUAL TWIN-STICK" : "MANUAL TWIN-STICK"))
            {
                _gm.SetAimMode(AimControlMode.Manual, showToast: true, persist: true);
            }

            Rect afR = new Rect(bx + 20f, by + 138f, halfBtnW, 34f);
            if (_gm.ManualAutoFire) DrawRect(new Rect(afR.x - 2f, afR.y - 2f, afR.width + 4f, afR.height + 4f), new Color(0.32f, 0.96f, 0.56f));
            if (GUI.Button(afR, _gm.ManualAutoFire ? "Manual Auto-Fire: ON [Y]" : "Manual Auto-Fire: OFF [Y]"))
            {
                _gm.ToggleManualAutoFire();
            }

            bool showCone = _gm.Database != null && _gm.Database.Controls != null && _gm.Database.Controls.showAutoCone;
            Rect coneR = new Rect(afR.xMax + 12f, by + 138f, halfBtnW, 34f);
            if (GUI.Button(coneR, showCone ? "180° Cone Visual: ON" : "180° Cone Visual: OFF"))
            {
                if (_gm.Database != null && _gm.Database.Controls != null)
                {
                    _gm.Database.Controls.showAutoCone = !_gm.Database.Controls.showAutoCone;
                }
            }

            DrawRect(new Rect(bx + 20f, by + 186f, boxW - 40f, 118f), new Color(0.06f, 0.08f, 0.12f, 0.92f));
            GUI.Label(new Rect(bx + 30f, by + 194f, boxW - 60f, 102f),
                "KEYBOARD & MOUSE:\n" +
                "  WASD Move • Mouse/Arrows Aim • LMB Fire (overrides Auto Aim)\n" +
                "  [T] Toggle Auto/Manual • [Y] Toggle Manual Auto-Fire • [F] Segway/Door • [Space] Hop • [Shift] Slide\n" +
                "XBOX CONTROLLER:\n" +
                "  LS Move • RS Aim • RT Fire • A Hop • B Slide • X Interact • Y Auto-Fire • Back Mode • LB/RB Cam • Start Pause",
                _smallStyle);

            if (GUI.Button(new Rect(bx + 20f, by + boxH - 54f, halfBtnW, 38f), "RESUME (Esc / Start)"))
            {
                _gm.TogglePause();
            }
            if (GUI.Button(new Rect(bx + 32f + halfBtnW, by + boxH - 54f, halfBtnW, 38f), "CHARACTER SELECT"))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        private void DrawDraftModal()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.03f, 0.04f, 0.08f, 0.80f));
            GUI.Label(new Rect(0, h * 0.10f, w, 40), _gm.DraftHeader, _titleStyle);
            GUI.Label(new Rect(0, h * 0.10f + 40f, w, 24),
                $"WEAPONS {_gm.Stats.Weapons.Count}/{RunStats.MaxWeaponSlots}   •   ITEMS {_gm.Stats.EquippedItems.Count}/{RunStats.MaxItemSlots}",
                _centerStyle);

            int n = _gm.ActiveChoices.Count;
            float cardW = 272f, cardH = 280f;
            float totalW = n * cardW + (n - 1) * 18f;
            float startX = (w - totalW) * 0.5f;
            float startY = h * 0.24f;

            for (int i = 0; i < n; i++)
            {
                var c = _gm.ActiveChoices[i];
                bool isHj = c.Kind == DraftCardKind.HackJobEvolution;
                Color rarCol = RarityColors.GetColor(c.Rarity);
                string rarLabel = RarityColors.GetLabel(c.Rarity);
                Rect r = new Rect(startX + i * (cardW + 18f), startY, cardW, cardH);

                DrawRect(r, isHj ? new Color(0.24f, 0.13f, 0.05f, 0.98f) : new Color(0.11f, 0.13f, 0.20f, 0.97f));
                DrawRect(new Rect(r.x, r.y, r.width, isHj ? 12f : 9f), isHj ? c.AccentColor : rarCol);

                // Cheeky rarity pill in top-right corner of card
                Rect pill = new Rect(r.xMax - 84f, r.y + 16f, 74f, 20f);
                DrawRect(pill, new Color(rarCol.r * 0.22f, rarCol.g * 0.22f, rarCol.b * 0.22f, 0.95f));
                Color prevContent = GUI.contentColor;
                GUI.contentColor = rarCol;
                GUI.Label(pill, rarLabel, _rarityPillStyle);
                GUI.contentColor = prevContent;

                GUI.Label(new Rect(r.x + 12, r.y + 16, r.width - 102, 24), $"[{i + 1}] {c.Subtitle}", isHj ? _hintStyle : _smallStyle);

                float titleY = r.y + 46;
                if (c.HasItemIcon)
                {
                    GUI.DrawTexture(new Rect(r.x + 12, titleY, 48, 48), IconGenerator.GetItemIcon(c.ItemId));
                    GUI.Label(new Rect(r.x + 68, titleY, r.width - 80, 48), c.Title, _boldStyle);
                }
                else
                {
                    GUI.Label(new Rect(r.x + 12, titleY, r.width - 24, 42), c.Title, _boldStyle);
                }

                GUI.Label(new Rect(r.x + 12, r.y + 102, r.width - 24, 72), c.Description, _smallStyle);

                if (!string.IsNullOrEmpty(c.RecipeHint))
                {
                    DrawRect(new Rect(r.x + 10, r.y + 178, r.width - 20, 40), new Color(0.06f, 0.07f, 0.12f, 0.92f));
                    GUI.Label(new Rect(r.x + 14, r.y + 181, r.width - 28, 34), c.RecipeHint, _hintStyle);
                }

                string btnTxt = isHj ? $"FORGE HACKJOB! ({i + 1})" : $"SERVE IT UP ({i + 1})";
                if (GUI.Button(new Rect(r.x + 16, r.y + r.height - 44, r.width - 32, 32), btnTxt))
                {
                    _gm.SelectDraftChoice(i);
                }
            }
        }

        private void DrawGameOver()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.08f, 0.02f, 0.04f, 0.85f));
            var s = _gm.Stats;

            GUI.Label(new Rect(0, h * 0.22f, w, 48), "BUFFET CLOSED!", _titleStyle);
            GUI.Label(new Rect(0, h * 0.34f, w, 130),
                $"Survivor: {s.Character.displayName}  |  Mall #{_gm.MallSeed}\n" +
                $"Zombies Fed Lead: {s.Kills}   |   Minibosses Slain: {s.MinibossKills}\n" +
                $"Level Reached: {s.Level}   |   HackJobs Forged: {s.HackJobsForged}   |   Crates: {s.ChestsOpened}   |   Snacks: {s.TotalPickupsCollected}",
                _centerStyle);

            if (GUI.Button(new Rect(w * 0.5f - 210, h * 0.58f, 195, 44), "PLAY NEW MALL"))
            {
                _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (GUI.Button(new Rect(w * 0.5f + 15, h * 0.58f, 195, 44), "CHARACTER SELECT"))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        private void DrawBar(Rect r, float pct, Color fill, string label)
        {
            DrawRect(r, new Color(0.16f, 0.18f, 0.24f, 1f));
            DrawRect(new Rect(r.x, r.y, r.width * Mathf.Clamp01(pct), r.height), fill);
            GUI.Label(new Rect(r.x + 6, r.y - 1, r.width - 12, r.height + 2), label, _smallStyle);
        }

        private void DrawRect(Rect r, Color c)
        {
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }
    }
}
