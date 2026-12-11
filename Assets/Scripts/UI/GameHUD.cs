using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;
using LetThemEat.Vehicles;

namespace LetThemEat.UI
{
    /// <summary>
    /// Chunky, minimal comic-arcade IMGUI (Spec 015).
    /// Thick 4px #14121d ink outlines, hard offset comic drop-shadows, glossy bar highlights,
    /// saturated arcade colors, clutter-free active gameplay HUD, and dramatic 4-door breach banner.
    /// </summary>
    public class GameHUD : MonoBehaviour
    {
        // --- Saturated Comic-Arcade Palette ---
        private static readonly Color ColCream      = new Color(1.000f, 0.965f, 0.863f, 1f); // #fff6dc
        private static readonly Color ColCreamWarm  = new Color(0.996f, 0.914f, 0.690f, 1f); // warm gold-cream
        private static readonly Color ColGold       = new Color(1.000f, 0.812f, 0.200f, 1f); // #ffcf33
        private static readonly Color ColRed        = new Color(1.000f, 0.278f, 0.341f, 1f); // #ff4757
        private static readonly Color ColGreen      = new Color(0.298f, 0.820f, 0.216f, 1f); // #4cd137
        private static readonly Color ColCyan       = new Color(0.145f, 0.800f, 0.969f, 1f); // #25ccf7
        private static readonly Color ColOrange     = new Color(1.000f, 0.510f, 0.149f, 1f); // #ff8226
        private static readonly Color ColInk        = new Color(0.078f, 0.071f, 0.114f, 1f); // #14121d
        private static readonly Color ColSocket     = new Color(0.153f, 0.137f, 0.220f, 1f); // dark ink socket
        private static readonly Color ColBackdrop   = new Color(0.078f, 0.071f, 0.114f, 0.74f);
        private static readonly Color ColOverDim    = new Color(0.180f, 0.043f, 0.071f, 0.80f);

        private const float AllDoorsBannerDuration = 3.6f;

        private GameManager _gm;
        private Texture2D _whiteTex;
        private bool _allDoorsBannerTriggered;
        private float _allDoorsBannerTimer;

        // Cached GUIStyles
        private GUIStyle _titleStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _cardTitleStyle;
        private GUIStyle _smallCenterStyle;
        private GUIStyle _barLabelStyle;
        private GUIStyle _barSmallStyle;
        private GUIStyle _pillStyle;
        private GUIStyle _badgeStyle;
        private GUIStyle _microBadgeStyle;
        private GUIStyle _btnBigStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _btnSmallStyle;
        private GUIStyle _statValStyle;
        private GUIStyle _megaBannerStyle;
        private GUIStyle _megaSubStyle;
        private GUIStyle _invisibleBtnStyle;

        public void Initialize(GameManager gm)
        {
            _gm = gm;
            _allDoorsBannerTriggered = false;
            _allDoorsBannerTimer = 0f;
            EnsureWhiteTex();
        }

        private void Update()
        {
            if (_gm == null) return;

            if (_gm.State == GameState.CharacterSelect)
            {
                _allDoorsBannerTriggered = false;
                _allDoorsBannerTimer = 0f;
                return;
            }

            int totalDoors = _gm.Mall != null && _gm.Mall.GlassDoors != null ? _gm.Mall.GlassDoors.Count : 0;
            int mallBreached = _gm.Mall != null ? _gm.Mall.BreachedDoorCount : 0;
            int hordeBreached = _gm.Horde != null ? _gm.Horde.DoorsBreached : 0;
            int breached = Mathf.Max(mallBreached, hordeBreached);

            // Reset trigger automatically on restart when doors are closed again
            if (breached == 0 && _allDoorsBannerTriggered)
            {
                _allDoorsBannerTriggered = false;
                _allDoorsBannerTimer = 0f;
            }

            if (_gm.State == GameState.Playing && !_allDoorsBannerTriggered && totalDoors > 0 && breached >= totalDoors)
            {
                _allDoorsBannerTriggered = true;
                _allDoorsBannerTimer = AllDoorsBannerDuration;
                AudioSynth.Instance?.PlayBossSpawn();
                AudioSynth.Instance?.PlayExplosion();
            }

            if (_allDoorsBannerTimer > 0f)
            {
                _allDoorsBannerTimer = Mathf.Max(0f, _allDoorsBannerTimer - Time.unscaledDeltaTime);
            }
        }

        private void OnDestroy()
        {
            if (_whiteTex != null)
            {
                Destroy(_whiteTex);
                _whiteTex = null;
            }
        }

        private void EnsureWhiteTex()
        {
            if (_whiteTex != null) return;
            _whiteTex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            _whiteTex.SetPixel(0, 0, Color.white);
            _whiteTex.Apply();
        }

        private void EnsureStyles()
        {
            EnsureWhiteTex();
            if (_titleStyle != null) return;

            _titleStyle = MakeStyle(46, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _headerStyle = MakeStyle(32, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _cardTitleStyle = MakeStyle(18, FontStyle.Bold, TextAnchor.MiddleCenter, true);
            _smallCenterStyle = MakeStyle(11, FontStyle.Bold, TextAnchor.MiddleCenter, true);
            _barLabelStyle = MakeStyle(14, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _barSmallStyle = MakeStyle(10, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _pillStyle = MakeStyle(15, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _badgeStyle = MakeStyle(13, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _microBadgeStyle = MakeStyle(10, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _btnBigStyle = MakeStyle(20, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _btnStyle = MakeStyle(14, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _btnSmallStyle = MakeStyle(12, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _statValStyle = MakeStyle(24, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _megaBannerStyle = MakeStyle(52, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _megaSubStyle = MakeStyle(18, FontStyle.Bold, TextAnchor.MiddleCenter, false);

            _invisibleBtnStyle = new GUIStyle(GUIStyle.none);
        }

        private static GUIStyle MakeStyle(int size, FontStyle fontStyle, TextAnchor align, bool wrap)
        {
            var st = new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = fontStyle,
                alignment = align,
                wordWrap = wrap,
                clipping = TextClipping.Overflow,
                padding = new RectOffset(0, 0, 0, 0),
                margin = new RectOffset(0, 0, 0, 0)
            };
            st.normal.textColor = Color.white;
            return st;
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

        // =====================================================================
        // 1. TITLE / CHARACTER SELECT
        // =====================================================================
        private void DrawCharacterSelect()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), ColBackdrop);

            // Big chunky comic title — NO subtitle essay or food-pun taglines!
            float titleY = Mathf.Max(20f, h * 0.06f);
            DrawOutlinedLabel(new Rect(0, titleY, w, 62f), "MALL SURVIVORS", _titleStyle, ColGold, ColInk, 4);

            // 4 chunky character cards
            var chars = _gm.Database != null ? _gm.Database.Characters : null;
            if (chars == null || chars.Count == 0) return;

            float gap = 16f;
            float cardW = Mathf.Clamp((w - 80f - (chars.Count - 1) * gap) / chars.Count, 170f, 224f);
            float cardH = 248f;
            float totalW = chars.Count * cardW + (chars.Count - 1) * gap;
            float startX = (w - totalW) * 0.5f;
            float startY = Mathf.Clamp(titleY + 80f, 92f, h * 0.5f - cardH * 0.5f - 30f);

            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                bool selected = _gm.SelectedCharacter == c.id;
                Rect r = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);

                bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
                Rect drawR = selected ? new Rect(r.x, r.y - 4f, r.width, r.height) : r;

                Color cardFill = selected ? ColGold : (hover ? ColCreamWarm : ColCream);
                DrawChunkyBox(drawR, cardFill, 4f, selected ? 8f : 5f);

                // Character accent header strip inside ink border
                DrawRect(new Rect(drawR.x + 4f, drawR.y + 4f, drawR.width - 8f, 12f), c.accentColor);
                DrawRect(new Rect(drawR.x + 4f, drawR.y + 16f, drawR.width - 8f, 3f), ColInk);

                // Character name
                DrawInkLabel(new Rect(drawR.x + 10f, drawR.y + 24f, drawR.width - 20f, 28f),
                    c.displayName.ToUpper(), _cardTitleStyle, ColInk);

                // Starting weapon icon in chunky square socket
                var startW = _gm.Database.GetWeapon(c.startingWeapon);
                float iconBox = 64f;
                Rect iconR = new Rect(drawR.x + (drawR.width - iconBox) * 0.5f, drawR.y + 58f, iconBox, iconBox);
                DrawChunkyBox(iconR, ColSocket, 4f, 4f, 1f, false);
                GUI.DrawTexture(new Rect(iconR.x + 5f, iconR.y + 5f, iconR.width - 10f, iconR.height - 10f),
                    IconGenerator.GetWeaponIcon(c.startingWeapon, false));

                // Starting weapon name
                DrawInkLabel(new Rect(drawR.x + 10f, drawR.y + 128f, drawR.width - 20f, 22f),
                    startW != null ? startW.displayName.ToUpper() : "", _badgeStyle, ColInk);

                // 1 short punchy quirk line (<= 6 words)
                DrawInkLabel(new Rect(drawR.x + 12f, drawR.y + 152f, drawR.width - 24f, 36f),
                    GetShortCharacterQuirk(c), _smallCenterStyle, new Color(0.22f, 0.19f, 0.30f));

                // Pick / Selected pill at bottom of card
                Rect tagR = new Rect(drawR.x + 18f, drawR.yMax - 44f, drawR.width - 36f, 30f);
                DrawChunkyBox(tagR, selected ? ColGreen : ColSocket, 3f, 3f);
                DrawInkLabel(tagR, selected ? "READY!" : "PICK", _btnSmallStyle, selected ? ColInk : ColCream);

                if (GUI.Button(r, GUIContent.none, _invisibleBtnStyle))
                {
                    _gm.SelectedCharacter = c.id;
                }
            }

            // Clean bottom bar: big PLAY! + compact SEED # + compact Control-Mode pills
            float barY = startY + cardH + 28f;
            bool isAuto = _gm.AimMode == AimControlMode.Auto;

            float playW = 190f;
            float seedW = 148f;
            float modeW = 146f;
            float afW   = 136f;
            float btnGap = 12f;
            float rowW = playW + seedW + modeW + afW + btnGap * 3f;
            float rowX = (w - rowW) * 0.5f;

            // If screen is narrow, stack PLAY! cleanly below utility pills
            if (rowW > w - 32f)
            {
                float topRowW = seedW + modeW + afW + btnGap * 2f;
                float topRowX = (w - topRowW) * 0.5f;
                if (DrawChunkyButton(new Rect(topRowX, barY, seedW, 40f), $"SEED #{_gm.MallSeed}", ColCream, ColInk, _btnSmallStyle))
                {
                    _gm.RerollMallSeed();
                }
                if (DrawChunkyButton(new Rect(topRowX + seedW + btnGap, barY, modeW, 40f),
                    isAuto ? "AIM: AUTO" : "AIM: MANUAL", isAuto ? ColCyan : ColOrange, ColInk, _btnSmallStyle))
                {
                    _gm.SetAimMode(isAuto ? AimControlMode.Manual : AimControlMode.Auto, showToast: false, persist: true);
                }
                if (DrawChunkyButton(new Rect(topRowX + seedW + modeW + btnGap * 2f, barY, afW, 40f),
                    _gm.ManualAutoFire ? "AUTO-FIRE: ON" : "AUTO-FIRE: OFF",
                    _gm.ManualAutoFire ? ColGreen : ColCream, ColInk, _btnSmallStyle))
                {
                    _gm.SetManualAutoFire(!_gm.ManualAutoFire, showToast: false, persist: true);
                }
                if (DrawChunkyButton(new Rect((w - 220f) * 0.5f, barY + 52f, 220f, 52f), "PLAY!", ColGold, ColInk, _btnBigStyle))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
            }
            else
            {
                float curX = rowX;
                if (DrawChunkyButton(new Rect(curX, barY + 5f, seedW, 42f), $"SEED #{_gm.MallSeed}", ColCream, ColInk, _btnSmallStyle))
                {
                    _gm.RerollMallSeed();
                }
                curX += seedW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY, playW, 52f), "PLAY!", ColGold, ColInk, _btnBigStyle))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
                curX += playW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY + 5f, modeW, 42f),
                    isAuto ? "AIM: AUTO" : "AIM: MANUAL", isAuto ? ColCyan : ColOrange, ColInk, _btnSmallStyle))
                {
                    _gm.SetAimMode(isAuto ? AimControlMode.Manual : AimControlMode.Auto, showToast: false, persist: true);
                }
                curX += modeW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY + 5f, afW, 42f),
                    _gm.ManualAutoFire ? "AUTO-FIRE: ON" : "AUTO-FIRE: OFF",
                    _gm.ManualAutoFire ? ColGreen : ColCream, ColInk, _btnSmallStyle))
                {
                    _gm.SetManualAutoFire(!_gm.ManualAutoFire, showToast: false, persist: true);
                }
            }
        }

        // =====================================================================
        // 2. MINIMAL GAMEPLAY HUD
        // =====================================================================
        private void DrawGameplayHUD()
        {
            var s = _gm.Stats;
            if (s == null) return;
            float w = Screen.width;
            float h = Screen.height;

            // --- TOP-LEFT: Compact Vitals Stack ---
            const float leftX = 18f;
            float curY = 16f;
            const float barW = 232f;

            // 1. Chunky HP Bar
            string hpTxt = $"{Mathf.CeilToInt(s.CurrentHp)}/{Mathf.CeilToInt(s.MaxHp)}";
            DrawChunkyBar(new Rect(leftX, curY, barW, 30f),
                s.CurrentHp / Mathf.Max(1f, s.MaxHp), ColRed, hpTxt, _barLabelStyle);
            curY += 32f;

            // 2. Contextual NanoTech Shield Strip (ONLY when > 0)
            if (s.MaxShield > 0f)
            {
                string shTxt = $"{Mathf.CeilToInt(s.CurrentShield)}/{Mathf.CeilToInt(s.MaxShield)}";
                DrawChunkyBar(new Rect(leftX, curY, barW, 16f),
                    s.CurrentShield / Mathf.Max(1f, s.MaxShield), ColCyan, shTxt, _barSmallStyle, null, 3f, 3f);
                curY += 19f;
            }
            else
            {
                curY += 6f;
            }

            // 3. Chunky XP Bar + Overlapping LV N Badge
            Rect xpRect = new Rect(leftX + 34f, curY + 3f, barW - 34f, 20f);
            DrawChunkyBar(xpRect, s.CurrentXp / Mathf.Max(1f, s.XpToNextLevel), ColGreen, null, null, null, 4f, 4f);

            Rect lvBadge = new Rect(leftX, curY - 1f, 58f, 28f);
            DrawChunkyBox(lvBadge, ColGold, 4f, 4f);
            DrawInkLabel(lvBadge, $"LV {s.Level}", _badgeStyle, ColInk);
            curY += 36f;

            // 4. Contextual Segway Battery Pill (ONLY when mounted)
            if (_gm.Segways != null && _gm.Segways.IsMounted && _gm.Segways.MountedSegway != null)
            {
                var mounted = _gm.Segways.MountedSegway;
                float pct = mounted.BatteryPercent;
                bool lowBat = pct < (_gm.Segways.Config != null ? _gm.Segways.Config.lowBatteryThreshold : 15f);
                bool blink = lowBat && Mathf.Sin(Time.unscaledTime * 14f) > 0f;
                Color batCol = SegwayManager.GetBatteryColor(pct, mounted.IsDead);

                Rect segPill = new Rect(leftX, curY, 156f, 32f);
                DrawChunkyBox(segPill, blink ? ColRed : ColCream, 4f, 4f);
                GUI.DrawTexture(new Rect(segPill.x + 7f, segPill.y + 5f, 22f, 22f), IconGenerator.GetSegwayIcon());

                Rect miniBar = new Rect(segPill.x + 33f, segPill.y + 7f, 68f, 18f);
                DrawChunkyBar(miniBar, pct / 100f, batCol, null, null, ColSocket, 3f, 0f);

                DrawInkLabel(new Rect(miniBar.xMax + 4f, segPill.y + 4f, 46f, 24f),
                    $"{Mathf.CeilToInt(pct)}%", _badgeStyle, blink ? Color.white : ColInk);
            }

            // --- TOP-RIGHT: Single Score Pill (MM:SS  ☠ N) + Compact Chunky Minimap ---
            int mins = Mathf.FloorToInt(s.ElapsedTime / 60f);
            int secs = Mathf.FloorToInt(s.ElapsedTime % 60f);
            const float scoreW = 152f;
            const float scoreH = 36f;
            Rect scoreRect = new Rect(w - scoreW - 18f, 16f, scoreW, scoreH);
            DrawChunkyBox(scoreRect, ColCream, 4f, 5f);
            DrawInkLabel(scoreRect, $"{mins:00}:{secs:00}  \u2620 {s.Kills}", _pillStyle, ColInk);

            const float mapSize = 124f;
            Rect mapRect = new Rect(w - mapSize - 18f, scoreRect.yMax + 10f, mapSize, mapSize);
            DrawMinimap(mapRect);

            // --- TOP-CENTER (Contextual ONLY): Boss HP Bar, Active Shutter Bar, Brief Toast ---
            float centerTopY = 16f;
            if (_gm.Horde != null && _gm.Horde.ActiveBossIndex >= 0 &&
                _gm.Horde.ActiveBossIndex < _gm.Horde.Zombies.Length)
            {
                var boss = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex];
                float bw = Mathf.Min(380f, w - 460f);
                if (bw >= 200f)
                {
                    float bx = (w - bw) * 0.5f;
                    DrawOutlinedLabel(new Rect(bx, centerTopY - 2f, bw, 22f),
                        boss.DisplayName.ToUpper(), _badgeStyle, ColGold, ColInk, 2);
                    DrawChunkyBar(new Rect(bx, centerTopY + 20f, bw, 26f),
                        boss.Hp / Mathf.Max(1f, boss.MaxHp), ColRed,
                        $"{Mathf.CeilToInt(boss.Hp)} HP", _barLabelStyle);
                    centerTopY += 56f;
                }
            }

            centerTopY = DrawActiveShutterBar(w, centerTopY);
            DrawTopCenterToast(w, centerTopY);

            // --- BOTTOM-LEFT: Compact Loadout Dock (2 Weapons + 4 Items + Contextual Pickups) ---
            DrawLoadoutDock(s, h);

            // --- CONTEXTUAL WORLD TAGS & BOTTOM-CENTER [F] INTERACT STICKER ---
            DrawWorldSegwayTags();
            DrawInteractSticker(w, h);

            // --- MAX-DIFFICULTY 4-DOOR BREACH IMPACT BANNER ---
            DrawAllDoorsMegaBanner(w, h);
        }

        private void DrawLoadoutDock(RunStats s, float screenH)
        {
            const float dockX = 18f;
            const float weaponSize = 58f;
            const float weaponGap = 10f;
            const float itemSize = 46f;
            const float itemGap = 8f;
            float baseBottomY = screenH - 18f;
            float weaponY = baseBottomY - weaponSize;
            float itemY = baseBottomY - itemSize;

            // Contextual small pickups strip tucked directly above loadout dock (hidden when empty!)
            if (s.PickupOrder != null && s.PickupOrder.Count > 0)
            {
                const float chipW = 54f;
                const float chipH = 28f;
                const float chipGap = 6f;
                const int perRow = 8;
                int rows = Mathf.CeilToInt(s.PickupOrder.Count / (float)perRow);
                float stripTopY = weaponY - 10f - rows * (chipH + 5f);

                for (int i = 0; i < s.PickupOrder.Count; i++)
                {
                    PickupId pid = s.PickupOrder[i];
                    int stacks = s.GetPickupStacks(pid);
                    int col = i % perRow;
                    int row = i / perRow;
                    Rect cr = new Rect(dockX + col * (chipW + chipGap), stripTopY + row * (chipH + 5f), chipW, chipH);
                    DrawChunkyBox(cr, ColCream, 3f, 3f);
                    GUI.DrawTexture(new Rect(cr.x + 4f, cr.y + 4f, 20f, 20f), IconGenerator.GetPickupIcon(pid));
                    DrawInkLabel(new Rect(cr.x + 25f, cr.y + 4f, 26f, 20f), $"\u00D7{stacks}", _microBadgeStyle, ColInk);
                }
            }

            // 2 Chunky Square Weapon Slots
            for (int slot = 0; slot < RunStats.MaxWeaponSlots; slot++)
            {
                Rect wr = new Rect(dockX + slot * (weaponSize + weaponGap), weaponY, weaponSize, weaponSize);
                if (slot < s.Weapons.Count)
                {
                    var eq = s.Weapons[slot];
                    Color frameCol = eq.IsHackJob ? ColOrange : eq.ActiveColor;
                    DrawChunkyFramedBox(wr, ColSocket, frameCol, 4f, 3f, 5f);
                    GUI.DrawTexture(new Rect(wr.x + 7f, wr.y + 7f, wr.width - 14f, wr.height - 14f),
                        IconGenerator.GetWeaponIcon(eq.Data.id, eq.IsHackJob));

                    // Bold LV.N corner badge
                    Rect lvR = new Rect(wr.xMax - 36f, wr.yMax - 19f, 34f, 17f);
                    DrawChunkyBox(lvR, eq.IsHackJob ? ColGold : ColCream, 2f, 0f, 1f, false);
                    DrawInkLabel(lvR, $"LV.{eq.Level}", _microBadgeStyle, ColInk);
                }
                else
                {
                    DrawEmptySocket(wr);
                }
            }

            // 4 Compact Square Item Slots
            float itemsStartX = dockX + RunStats.MaxWeaponSlots * (weaponSize + weaponGap) + 8f;
            for (int slot = 0; slot < RunStats.MaxItemSlots; slot++)
            {
                Rect ir = new Rect(itemsStartX + slot * (itemSize + itemGap), itemY, itemSize, itemSize);
                if (slot < s.EquippedItems.Count)
                {
                    var eq = s.EquippedItems[slot];
                    Color frameCol = eq.IsHackJob ? ColOrange : RarityColors.GetColor(eq.Data.rarity);
                    DrawChunkyFramedBox(ir, ColSocket, frameCol, 4f, 3f, 5f);
                    GUI.DrawTexture(new Rect(ir.x + 6f, ir.y + 6f, ir.width - 12f, ir.height - 12f),
                        IconGenerator.GetItemIcon(eq.Data.id));

                    // Bold LV.N corner badge
                    Rect lvR = new Rect(ir.xMax - 32f, ir.yMax - 17f, 30f, 15f);
                    DrawChunkyBox(lvR, eq.IsHackJob ? ColGold : ColCream, 2f, 0f, 1f, false);
                    DrawInkLabel(lvR, $"LV.{eq.Level}", _microBadgeStyle, ColInk);

                    // Tiny baby count pip for GOD'S GIFT when > 1 baby
                    if (eq.Data.id == ItemId.GodsGift && s.GodsGiftBabyCount > 1)
                    {
                        Rect pipR = new Rect(ir.x + 2f, ir.y + 2f, 22f, 14f);
                        DrawChunkyBox(pipR, ColGold, 2f, 0f, 1f, false);
                        DrawInkLabel(pipR, $"{s.GodsGiftBabyCount}x", _microBadgeStyle, ColInk);
                    }
                }
                else
                {
                    DrawEmptySocket(ir);
                }
            }
        }

        private void DrawEmptySocket(Rect r)
        {
            DrawChunkyBox(r, ColSocket, 4f, 4f, 0.85f, false);
            DrawRect(new Rect(r.x + 10f, r.y + 10f, r.width - 20f, r.height - 20f),
                new Color(0.078f, 0.071f, 0.114f, 0.45f));
        }

        private float DrawActiveShutterBar(float screenW, float topY)
        {
            var mall = _gm.Mall;
            if (mall == null || mall.LastHitShutter == null || mall.LastHitShutter.Broken || mall.LastHitShutterTimer <= 0f)
                return topY;

            var sh = mall.LastHitShutter;
            float bw = Mathf.Min(320f, screenW - 460f);
            if (bw < 180f) return topY;

            float bx = (screenW - bw) * 0.5f;
            DrawOutlinedLabel(new Rect(bx, topY, bw, 18f),
                $"{sh.StoreName.ToUpper()} SHUTTER", _microBadgeStyle, ColGold, ColInk, 2);
            DrawChunkyBar(new Rect(bx, topY + 18f, bw, 20f),
                sh.Hp / Mathf.Max(1f, sh.MaxHp), ColOrange,
                $"{Mathf.CeilToInt(sh.Hp)}/{Mathf.CeilToInt(sh.MaxHp)}", _barSmallStyle, null, 3f, 4f);
            return topY + 46f;
        }

        private void DrawTopCenterToast(float screenW, float topY)
        {
            string msg = null;
            Color accent = ColGold;
            float alpha = 1f;

            // Priority order: Control toggle > Segway alert > Banner (HackJob/Baby/Crate) > Snack > Food > Fall
            if (_gm.ControlToastTimer > 0f && !string.IsNullOrEmpty(_gm.ControlToastText))
            {
                msg = _gm.ControlToastText;
                accent = _gm.ControlToastColor;
                alpha = Mathf.Clamp01(_gm.ControlToastTimer / 0.4f);
            }
            else if (_gm.Segways != null && _gm.Segways.FloatingAlertTimer > 0f && !string.IsNullOrEmpty(_gm.Segways.FloatingAlertText))
            {
                msg = _gm.Segways.FloatingAlertText;
                accent = _gm.Segways.FloatingAlertColor;
                alpha = Mathf.Clamp01(_gm.Segways.FloatingAlertTimer / 0.4f);
            }
            else if (_gm.BannerTimer > 0f && !string.IsNullOrEmpty(_gm.BannerText) && !IsSuppressedBannerText(_gm.BannerText))
            {
                msg = _gm.BannerText;
                accent = ColGold;
                alpha = Mathf.Clamp01(_gm.BannerTimer / 0.45f);
            }
            else if (_gm.LastPickupToastTimer > 0f && !string.IsNullOrEmpty(_gm.LastPickupToast))
            {
                msg = _gm.LastPickupToast;
                accent = _gm.LastPickupToastColor;
                alpha = Mathf.Clamp01(_gm.LastPickupToastTimer / 0.4f);
            }
            else if (_gm.Loot != null && _gm.Loot.LastFoodEatenTimer > 0f && !string.IsNullOrEmpty(_gm.Loot.LastFoodEatenMessage))
            {
                msg = _gm.Loot.LastFoodEatenMessage;
                accent = ColGreen;
                alpha = Mathf.Clamp01(_gm.Loot.LastFoodEatenTimer / 0.4f);
            }
            else if (_gm.Player != null && _gm.Player.LastFallDamageTimer > 0f && !string.IsNullOrEmpty(_gm.Player.LastFallDamageText))
            {
                msg = _gm.Player.LastFallDamageText;
                accent = ColRed;
                alpha = Mathf.Clamp01(_gm.Player.LastFallDamageTimer / 0.35f);
            }

            if (string.IsNullOrEmpty(msg)) return;

            float maxW = Mathf.Max(220f, screenW - 460f);
            float tw = Mathf.Clamp(msg.Length * 9.5f + 38f, 180f, maxW);
            Rect tr = new Rect((screenW - tw) * 0.5f, topY, tw, 34f);

            DrawChunkyFramedBox(tr, ColCream, accent, 4f, 3f, 4f, alpha);
            DrawInkLabel(new Rect(tr.x + 10f, tr.y + 4f, tr.width - 20f, tr.height - 8f),
                msg, _badgeStyle, WithAlpha(ColInk, alpha));
        }

        private static bool IsSuppressedBannerText(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            return text.IndexOf("enters Mall #", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private void DrawAllDoorsMegaBanner(float w, float h)
        {
            if (_allDoorsBannerTimer <= 0f) return;

            float elapsed = AllDoorsBannerDuration - _allDoorsBannerTimer;
            float alpha = Mathf.Clamp01(elapsed / 0.12f) * Mathf.Clamp01(_allDoorsBannerTimer / 0.55f);

            // Brief crimson impact flash on slam-in
            if (elapsed < 0.28f)
            {
                float flashA = (1f - elapsed / 0.28f) * 0.38f;
                DrawRect(new Rect(0, 0, w, h), WithAlpha(ColRed, flashA));
            }

            // Punchy comic screen-space shake over the first 1.0s
            float shakeFactor = Mathf.Clamp01(1f - elapsed / 1.0f);
            float shakeMag = shakeFactor * shakeFactor * 14f;
            float sx = Mathf.Sin(elapsed * 68f) * shakeMag;
            float sy = Mathf.Cos(elapsed * 54f) * shakeMag * 0.7f;

            float bandH = 128f;
            float bandY = h * 0.34f + sy;
            Rect bandR = new Rect(-8f + sx, bandY, w + 16f, bandH);

            // Hard offset shadow + thick ink ribbon + saturated arcade red fill
            DrawRect(new Rect(bandR.x, bandR.y + 10f, bandR.width, bandR.height), WithAlpha(ColInk, alpha));
            DrawRect(bandR, WithAlpha(ColInk, alpha));
            DrawRect(new Rect(bandR.x, bandR.y + 6f, bandR.width, bandR.height - 12f), WithAlpha(ColRed, alpha));

            // Comic gold accent trim bars inside the ink border
            DrawRect(new Rect(bandR.x, bandR.y + 6f, bandR.width, 7f), WithAlpha(ColGold, alpha));
            DrawRect(new Rect(bandR.x, bandR.yMax - 13f, bandR.width, 7f), WithAlpha(ColGold, alpha));

            // Responsive giant comic headline across the screen
            _megaBannerStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(w * 0.044f), 26, 62);
            DrawOutlinedLabel(new Rect(sx, bandY + 14f, w, 74f),
                "LET. THEM. EAT. LEEEEEADDDDD", _megaBannerStyle, ColGold, ColInk, 5, alpha);

            DrawOutlinedLabel(new Rect(sx, bandY + 84f, w, 30f),
                "ALL 4 DOORS OPEN \u2014 MAX HORDE!", _megaSubStyle, ColCream, ColInk, 2, alpha);
        }

        private void DrawWorldSegwayTags()
        {
            if (_gm.Segways == null || _gm.Player == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 pPos = _gm.Player.transform.position;
            float labelRange = _gm.Segways.Config != null ? _gm.Segways.Config.labelRange : 6.0f;
            float labelRangeSq = labelRange * labelRange;

            var list = _gm.Segways.Segways;
            for (int i = 0; i < list.Count; i++)
            {
                var seg = list[i];
                if (seg.IsMounted) continue;
                if (Mathf.Abs(seg.Position.y - pPos.y) > 2.2f) continue;

                float dx = seg.Position.x - pPos.x;
                float dz = seg.Position.z - pPos.z;
                if (dx * dx + dz * dz > labelRangeSq) continue;

                Vector3 sp = cam.WorldToScreenPoint(seg.Position + Vector3.up * 2.05f);
                if (sp.z <= 0.1f) continue;

                float gx = sp.x;
                float gy = Screen.height - sp.y;
                if (gx < -40f || gx > Screen.width + 40f || gy < -20f || gy > Screen.height + 20f) continue;

                float pct = seg.BatteryPercent;
                bool dead = seg.IsDead || pct <= 0.01f;
                string txt = dead ? "DEAD" : $"{Mathf.RoundToInt(pct)}%";
                Color col = SegwayManager.GetBatteryColor(pct, dead);

                Rect pill = new Rect(gx - 28f, gy - 11f, 56f, 20f);
                DrawChunkyBox(pill, dead ? ColSocket : col, 2f, 2f, 0.95f, false);
                DrawInkLabel(pill, txt, _microBadgeStyle, dead ? ColCream : ColInk);
            }
        }

        private void DrawInteractSticker(float screenW, float screenH)
        {
            if (_gm.State != GameState.Playing) return;

            string prompt = null;
            Color fill = ColGold;

            // Priority 1: Segway ride / park
            if (_gm.Segways != null && !string.IsNullOrEmpty(_gm.Segways.InteractPrompt))
            {
                if (_gm.Segways.IsMounted)
                {
                    prompt = "[F] PARK";
                    fill = ColCyan;
                }
                else if (_gm.Segways.NearestMountableSegway != null)
                {
                    int pct = Mathf.RoundToInt(_gm.Segways.NearestMountableSegway.BatteryPercent);
                    prompt = $"[F] RIDE {pct}%";
                    fill = ColGold;
                }
                else
                {
                    prompt = _gm.Segways.InteractPrompt.ToUpper();
                }
            }
            // Priority 2: Closed Glass Mall Entrance Door
            else if (_gm.Horde != null && _gm.Horde.NearestClosedDoorIndex >= 0)
            {
                prompt = "[F] BREACH";
                fill = ColRed;
            }

            if (string.IsNullOrEmpty(prompt)) return;

            float pw = Mathf.Clamp(prompt.Length * 11f + 34f, 148f, 240f);
            Rect pr = new Rect((screenW - pw) * 0.5f, screenH - 76f, pw, 38f);
            DrawChunkyBox(pr, fill, 4f, 5f);
            DrawInkLabel(pr, prompt, _pillStyle, fill == ColRed ? Color.white : ColInk);
        }

        private void DrawMinimap(Rect mapRect)
        {
            if (_gm.Mall == null) return;

            // Thick 4px #14121d ink border + hard 5px offset shadow, NO header bar & NO floor footer!
            DrawChunkyBox(mapRect, new Color(0.118f, 0.110f, 0.173f, 0.95f), 4f, 5f, 1f, false);

            Rect inner = new Rect(mapRect.x + 4f, mapRect.y + 4f, mapRect.width - 8f, mapRect.height - 8f);
            float ext = Mathf.Max(1f, _gm.Mall.HalfExtent);

            float ToX(float wx) => inner.x + ((wx + ext) / (ext * 2f)) * inner.width;
            float ToY(float wz) => inner.y + ((ext - wz) / (ext * 2f)) * inner.height;

            // Food Court healing zones tint
            if (_gm.Mall.FoodCourts != null)
            {
                Color fcTint = new Color(0.298f, 0.820f, 0.216f, 0.28f);
                for (int i = 0; i < _gm.Mall.FoodCourts.Count; i++)
                {
                    var fc = _gm.Mall.FoodCourts[i];
                    if (fc.IsCircular) continue;
                    float fx0 = ToX(fc.BoundsXZ.xMin), fx1 = ToX(fc.BoundsXZ.xMax);
                    float fy0 = ToY(fc.BoundsXZ.yMax), fy1 = ToY(fc.BoundsXZ.yMin);
                    DrawRect(new Rect(fx0, fy0, Mathf.Max(3f, fx1 - fx0), Mathf.Max(3f, fy1 - fy0)), fcTint);
                }
            }

            // Large Circular Rotundas (circular hubs on minimap: warm green-gold for Food Court, cyan-lavender for Shop!)
            if (_gm.Mall.Rotundas != null && _gm.Mall.Rotundas.Count > 0)
            {
                Color foodRotCol = new Color(0.24f, 0.90f, 0.48f, 0.36f);
                Color shopRotCol = new Color(0.46f, 0.78f, 1.00f, 0.32f);
                for (int i = 0; i < _gm.Mall.Rotundas.Count; i++)
                {
                    var rot = _gm.Mall.Rotundas[i];
                    float rcx = ToX(rot.Center.x);
                    float rcy = ToY(rot.Center.z);
                    float pixR = Mathf.Max(4f, (rot.Radius / (half * 2f)) * (mapSize - 10f));
                    Color fill = rot.HasFoodCourt ? foodRotCol : shopRotCol;
                    const int bands = 10;
                    for (int b = 0; b < bands; b++)
                    {
                        float t0 = (b / (float)bands) * 2f - 1f;
                        float t1 = ((b + 1) / (float)bands) * 2f - 1f;
                        float tm = (t0 + t1) * 0.5f;
                        float halfW = Mathf.Sqrt(Mathf.Max(0f, 1f - tm * tm)) * pixR;
                        float yTop = rcy + t0 * pixR;
                        float hBand = Mathf.Max(1f, (t1 - t0) * pixR + 0.35f);
                        DrawRect(new Rect(rcx - halfW, yTop, halfW * 2f, hBand), fill);
                    }
                }
            }

            // Mall Bathrooms (Restroom) alcoves tint
            if (_gm.Mall.Bathrooms != null)
            {
                Color bathTint = new Color(0.145f, 0.800f, 0.969f, 0.30f);
                for (int i = 0; i < _gm.Mall.Bathrooms.Count; i++)
                {
                    var b = _gm.Mall.Bathrooms[i];
                    float bx0 = ToX(b.BoundsXZ.xMin), bx1 = ToX(b.BoundsXZ.xMax);
                    float by0 = ToY(b.BoundsXZ.yMax), by1 = ToY(b.BoundsXZ.yMin);
                    DrawRect(new Rect(bx0, by0, Mathf.Max(3f, bx1 - bx0), Mathf.Max(3f, by1 - by0)), bathTint);
                }
            }

            // Mall Walls
            if (_gm.Mall.Walls != null)
            {
                Color wallCol = new Color(0.58f, 0.56f, 0.68f, 0.92f);
                for (int i = 0; i < _gm.Mall.Walls.Count; i++)
                {
                    var wall = _gm.Mall.Walls[i];
                    if (!wall.BlocksAtHeight(0.5f)) continue;
                    float x0 = ToX(wall.MinX), x1 = ToX(wall.MaxX);
                    float y0 = ToY(wall.MaxZ), y1 = ToY(wall.MinZ);
                    DrawRect(new Rect(x0, y0, Mathf.Max(1.5f, x1 - x0), Mathf.Max(1.5f, y1 - y0)), wallCol);
                }
            }

            // 4 Full-Width Exterior Glass Entrance Doors (cyan when sealed, red when breached)
            if (_gm.Mall.GlassDoors != null)
            {
                for (int i = 0; i < _gm.Mall.GlassDoors.Count; i++)
                {
                    var d = _gm.Mall.GlassDoors[i];
                    float dx = ToX(d.DoorCenter.x);
                    float dy = ToY(d.DoorCenter.z);
                    bool horiz = Mathf.Abs(d.InwardNormal.z) > 0.5f;
                    float dw = horiz ? 7f : 3f;
                    float dh = horiz ? 3f : 7f;
                    DrawRect(new Rect(dx - dw * 0.5f, dy - dh * 0.5f, dw, dh), d.IsOpen ? ColRed : ColCyan);
                }
            }

            // Intact Security Shutters (gold bars)
            if (_gm.Mall.Shutters != null)
            {
                for (int i = 0; i < _gm.Mall.Shutters.Count; i++)
                {
                    var sh = _gm.Mall.Shutters[i];
                    if (sh.Broken) continue;
                    float sx0 = ToX(sh.MinX), sx1 = ToX(sh.MaxX);
                    float sy0 = ToY(sh.MaxZ), sy1 = ToY(sh.MinZ);
                    float rw = Mathf.Max(3f, sx1 - sx0);
                    float rh = Mathf.Max(3f, sy1 - sy0);
                    DrawRect(new Rect((sx0 + sx1 - rw) * 0.5f, (sy0 + sy1 - rh) * 0.5f, rw, rh), ColGold);
                }
            }

            // Crates, Food, Shrines
            if (_gm.Loot != null)
            {
                if (_gm.Loot.Crates != null)
                {
                    for (int i = 0; i < _gm.Loot.Crates.Count; i++)
                    {
                        var c = _gm.Loot.Crates[i];
                        if (c.Opened) continue;
                        float cx = ToX(c.Position.x), cy = ToY(c.Position.z);
                        float sz = c.IsBossCrate ? 6f : 4f;
                        DrawRect(new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz), c.IsBossCrate ? ColGold : ColCyan);
                    }
                }

                if (_gm.Loot.FoodPickups != null)
                {
                    for (int i = 0; i < _gm.Loot.FoodPickups.Count; i++)
                    {
                        var f = _gm.Loot.FoodPickups[i];
                        if (f.Eaten) continue;
                        float fx = ToX(f.Position.x), fy = ToY(f.Position.z);
                        DrawRect(new Rect(fx - 2.5f, fy - 1f, 5f, 2f), ColGreen);
                        DrawRect(new Rect(fx - 1f, fy - 2.5f, 2f, 5f), ColGreen);
                    }
                }

                if (_gm.Loot.Shrines != null)
                {
                    for (int i = 0; i < _gm.Loot.Shrines.Count; i++)
                    {
                        var shrine = _gm.Loot.Shrines[i];
                        if (shrine.Triggered) continue;
                        float sx = ToX(shrine.Position.x), sy = ToY(shrine.Position.z);
                        DrawRect(new Rect(sx - 3f, sy - 3f, 6f, 6f), ColRed);
                    }
                }
            }

            // Backrooms Door
            var backPos = _gm.Mall.BackroomsDoorPosition;
            DrawRect(new Rect(ToX(backPos.x) - 2f, ToY(backPos.z) - 2f, 4f, 4f), ColGold);

            // Parked Segways
            if (_gm.Segways != null && _gm.Segways.Segways != null)
            {
                Color deadCol = new Color(0.46f, 0.49f, 0.54f, 0.85f);
                for (int i = 0; i < _gm.Segways.Segways.Count; i++)
                {
                    var seg = _gm.Segways.Segways[i];
                    if (seg.IsMounted) continue;
                    float vx = ToX(seg.Position.x), vy = ToY(seg.Position.z);
                    bool dead = seg.IsDead || seg.Battery <= 0.01f;
                    DrawRect(new Rect(vx - 2.5f, vy - 2.5f, 5f, 5f), ColInk);
                    DrawRect(new Rect(vx - 1.5f, vy - 1.5f, 3f, 3f), dead ? deadCol : ColGold);
                }
            }

            // Active Miniboss
            if (_gm.Horde != null && _gm.Horde.ActiveBossIndex >= 0 &&
                _gm.Horde.ActiveBossIndex < _gm.Horde.Zombies.Length)
            {
                var bp = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex].Position;
                DrawRect(new Rect(ToX(bp.x) - 4.5f, ToY(bp.z) - 4.5f, 9f, 9f), ColInk);
                DrawRect(new Rect(ToX(bp.x) - 3.5f, ToY(bp.z) - 3.5f, 7f, 7f), ColRed);
            }

            // Player dot with crisp ink outline
            if (_gm.Player != null)
            {
                var pp = _gm.Player.transform.position;
                float px = ToX(pp.x), py = ToY(pp.z);
                DrawRect(new Rect(px - 4.5f, py - 4.5f, 9f, 9f), ColInk);
                DrawRect(new Rect(px - 3f, py - 3f, 6f, 6f), Color.white);
            }
        }

        // =====================================================================
        // 3. 3-CHOICE DRAFT MODAL
        // =====================================================================
        private void DrawDraftModal()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), ColBackdrop);

            // Short punchy comic header — NO subtitle essay!
            string header = ResolveShortDraftHeader();
            float headerY = Mathf.Max(22f, h * 0.10f);
            DrawOutlinedLabel(new Rect(0, headerY, w, 48f), header, _headerStyle,
                header == "HACKJOB!" ? ColOrange : ColGold, ColInk, 3);

            int n = _gm.ActiveChoices != null ? _gm.ActiveChoices.Count : 0;
            if (n == 0) return;

            float gap = 18f;
            float cardW = Mathf.Clamp((w - 80f - (n - 1) * gap) / n, 200f, 258f);
            float cardH = 274f;
            float totalW = n * cardW + (n - 1) * gap;
            float startX = (w - totalW) * 0.5f;
            float startY = Mathf.Clamp(headerY + 66f, 92f, (h - cardH) * 0.5f + 10f);

            for (int i = 0; i < n; i++)
            {
                var c = _gm.ActiveChoices[i];
                bool isHj = c.Kind == DraftCardKind.HackJobEvolution;
                Color rarCol = isHj ? ColOrange : RarityColors.GetColor(c.Rarity);
                string rarLabel = RarityColors.GetLabel(c.Rarity).ToUpper();

                Rect r = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);
                bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
                bool pressed = hover && IsPrimaryPointerHeld();
                Rect drawR = hover ? new Rect(r.x, r.y - 4f, r.width, r.height) : r;

                Color cardBg = isHj ? ColCreamWarm : ColCream;
                DrawChunkyFramedBox(drawR, cardBg, rarCol, 4f, 5f, hover ? 8f : 6f);

                // Top-left hotkey badge [1] [2] [3]
                Rect keyR = new Rect(drawR.x + 14f, drawR.y + 14f, 30f, 22f);
                DrawChunkyBox(keyR, ColInk, 2f, 2f, 1f, false);
                DrawInkLabel(keyR, $"{i + 1}", _badgeStyle, ColGold);

                // Top-right rarity stamp
                Rect stampR = new Rect(drawR.xMax - 86f, drawR.y + 14f, 72f, 22f);
                DrawChunkyBox(stampR, rarCol, 2f, 2f, 1f, false);
                DrawInkLabel(stampR, rarLabel, _microBadgeStyle, ColInk);

                // Big centered icon (72x72)
                float iconSize = 72f;
                Rect iconR = new Rect(drawR.x + (drawR.width - iconSize) * 0.5f, drawR.y + 44f, iconSize, iconSize);
                DrawChunkyBox(iconR, ColSocket, 4f, 4f, 1f, false);
                Texture2D iconTex = ResolveDraftIcon(c);
                if (iconTex != null)
                {
                    GUI.DrawTexture(new Rect(iconR.x + 5f, iconR.y + 5f, iconR.width - 10f, iconR.height - 10f), iconTex);
                }

                // Bold card title
                DrawInkLabel(new Rect(drawR.x + 14f, drawR.y + 124f, drawR.width - 28f, 40f),
                    c.Title.ToUpper(), _cardTitleStyle, ColInk);

                // 1 short stat/recipe line
                string shortStat = GetShortDraftLine(c);
                Rect statPill = new Rect(drawR.x + 16f, drawR.y + 168f, drawR.width - 32f, 34f);
                DrawChunkyBox(statPill, isHj ? ColOrange : new Color(0.95f, 0.90f, 0.76f), 2f, 2f, 1f, false);
                DrawInkLabel(new Rect(statPill.x + 6f, statPill.y + 2f, statPill.width - 12f, statPill.height - 4f),
                    shortStat, _smallCenterStyle, isHj ? Color.white : ColInk);

                // Bottom chunky action button visual (single GUI.Button hit area on full card)
                Rect btnR = new Rect(drawR.x + 18f, drawR.yMax - 54f, drawR.width - 36f, 38f);
                DrawChunkyButtonVisual(btnR, isHj ? "FORGE!" : "TAKE!",
                    isHj ? ColOrange : ColGold, ColInk, _btnStyle, false, 4f, 5f, hover, pressed);

                if (GUI.Button(r, GUIContent.none, _invisibleBtnStyle))
                {
                    _gm.SelectDraftChoice(i);
                }
            }
        }

        // =====================================================================
        // 4. PAUSE MODAL (Controls + 2-Line Keybind Cheat-Sheet)
        // =====================================================================
        private void DrawPauseModal()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), ColBackdrop);

            float boxW = Mathf.Min(450f, w - 36f);
            float boxH = 342f;
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            DrawChunkyBox(new Rect(bx, by, boxW, boxH), ColCream, 4f, 6f);
            DrawRect(new Rect(bx + 4f, by + 4f, boxW - 8f, 12f), ColGold);
            DrawRect(new Rect(bx + 4f, by + 16f, boxW - 8f, 3f), ColInk);

            DrawOutlinedLabel(new Rect(bx, by + 24f, boxW, 42f), "PAUSED", _headerStyle, ColGold, ColInk, 3);

            // Primary action buttons: RESUME, RESTART, MENU
            float pad = 22f;
            float innerW = boxW - pad * 2f;
            if (DrawChunkyButton(new Rect(bx + pad, by + 76f, innerW, 46f), "RESUME", ColGreen, ColInk, _btnBigStyle))
            {
                _gm.TogglePause();
            }

            float halfW = (innerW - 12f) * 0.5f;
            if (DrawChunkyButton(new Rect(bx + pad, by + 132f, halfW, 40f), "RESTART", ColGold, ColInk, _btnStyle))
            {
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + halfW + 12f, by + 132f, halfW, 40f), "MENU", ColRed, Color.white, _btnStyle, true))
            {
                _gm.ReturnToCharacterSelect();
            }

            // Compact Control Toggle Row
            bool isAuto = _gm.AimMode == AimControlMode.Auto;
            bool showCone = _gm.Database != null && _gm.Database.Controls != null && _gm.Database.Controls.showAutoCone;
            float thirdW = (innerW - 16f) / 3f;
            float togY = by + 186f;

            if (DrawChunkyButton(new Rect(bx + pad, togY, thirdW, 36f),
                isAuto ? "AIM: AUTO" : "AIM: MANUAL", isAuto ? ColCyan : ColOrange, ColInk, _btnSmallStyle))
            {
                _gm.ToggleAimMode();
            }
            if (DrawChunkyButton(new Rect(bx + pad + thirdW + 8f, togY, thirdW, 36f),
                _gm.ManualAutoFire ? "AUTO-FIRE: ON" : "AUTO-FIRE: OFF",
                _gm.ManualAutoFire ? ColGreen : ColCreamWarm, ColInk, _btnSmallStyle))
            {
                _gm.ToggleManualAutoFire();
            }
            if (DrawChunkyButton(new Rect(bx + pad + (thirdW + 8f) * 2f, togY, thirdW, 36f),
                showCone ? "CONE: ON" : "CONE: OFF",
                showCone ? ColCyan : ColCreamWarm, ColInk, _btnSmallStyle))
            {
                if (_gm.Database != null && _gm.Database.Controls != null)
                {
                    _gm.Database.Controls.showAutoCone = !_gm.Database.Controls.showAutoCone;
                }
            }

            // Tiny 2-line keybind cheat-sheet (moved here OFF the HUD!)
            Rect keyBox = new Rect(bx + pad, by + 238f, innerW, 80f);
            DrawChunkyBox(keyBox, ColSocket, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(keyBox.x + 8f, keyBox.y + 8f, keyBox.width - 16f, 64f),
                "WASD / LS Move  \u2022  Mouse / RS Aim  \u2022  LMB / RT Fire  \u2022  Space Hop  \u2022  Shift Slide\n" +
                "[F] Segway & Doors  \u2022  [T] Aim Mode  \u2022  [Y] Auto-Fire  \u2022  [Esc] Pause",
                _smallCenterStyle, ColCream);
        }

        // =====================================================================
        // 5. GAME OVER MODAL
        // =====================================================================
        private void DrawGameOver()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), ColOverDim);

            var s = _gm.Stats;
            int mins = s != null ? Mathf.FloorToInt(s.ElapsedTime / 60f) : 0;
            int secs = s != null ? Mathf.FloorToInt(s.ElapsedTime % 60f) : 0;
            int kills = s != null ? s.Kills : 0;
            int level = s != null ? s.Level : 1;

            float boxW = Mathf.Min(520f, w - 36f);
            float boxH = 320f;
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            DrawChunkyBox(new Rect(bx, by, boxW, boxH), ColCream, 4f, 7f);
            DrawRect(new Rect(bx + 4f, by + 4f, boxW - 8f, 12f), ColRed);
            DrawRect(new Rect(bx + 4f, by + 16f, boxW - 8f, 3f), ColInk);

            DrawOutlinedLabel(new Rect(bx, by + 24f, boxW, 50f), "OVERRUN!", _headerStyle, ColRed, ColInk, 3);

            // 4 chunky stat tiles (Time, Kills, Level, Seed)
            float pad = 22f;
            float tileGap = 10f;
            float tileW = (boxW - pad * 2f - tileGap * 3f) * 0.25f;
            float tileY = by + 94f;
            float tileH = 114f;

            DrawStatTile(new Rect(bx + pad, tileY, tileW, tileH), "TIME", $"{mins:00}:{secs:00}", ColCyan);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap), tileY, tileW, tileH), "KILLS", $"{kills}", ColRed);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 2f, tileY, tileW, tileH), "LEVEL", $"LV {level}", ColGreen);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 3f, tileY, tileW, tileH), "MALL", $"#{_gm.MallSeed}", ColGold);

            // AGAIN! / MENU buttons
            float btnW = (boxW - pad * 2f - 14f) * 0.5f;
            float btnY = by + boxH - 72f;
            if (DrawChunkyButton(new Rect(bx + pad, btnY, btnW, 48f), "AGAIN!", ColGold, ColInk, _btnBigStyle))
            {
                _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + btnW + 14f, btnY, btnW, 48f), "MENU", ColCreamWarm, ColInk, _btnBigStyle))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        private void DrawStatTile(Rect r, string label, string value, Color accent)
        {
            DrawChunkyBox(r, ColSocket, 4f, 4f, 1f, false);
            DrawRect(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 24f), accent);
            DrawRect(new Rect(r.x + 4f, r.y + 28f, r.width - 8f, 3f), ColInk);
            DrawInkLabel(new Rect(r.x + 4f, r.y + 5f, r.width - 8f, 22f), label, _microBadgeStyle, ColInk);
            DrawOutlinedLabel(new Rect(r.x + 4f, r.y + 38f, r.width - 8f, r.height - 46f), value, _statValStyle, ColCream, ColInk, 2);
        }

        // =====================================================================
        // 6. SHORT TEXT & ICON HELPERS
        // =====================================================================
        private static string GetShortCharacterQuirk(CharacterData c)
        {
            if (c == null) return "";
            switch (c.id)
            {
                case CharacterId.ChefBuck:      return "Fast fire & heavy knockback";
                case CharacterId.SargeantSlaw:  return "Tanky armor & riot blast";
                case CharacterId.VexSixShooter: return "High crit & big crits";
                case CharacterId.SkaterTina:    return "More speed = more damage";
                default:                        return c.uniqueBuffName ?? "";
            }
        }

        private string ResolveShortDraftHeader()
        {
            if (_gm.ActiveChoices != null)
            {
                for (int i = 0; i < _gm.ActiveChoices.Count; i++)
                {
                    if (_gm.ActiveChoices[i].Kind == DraftCardKind.HackJobEvolution)
                        return "HACKJOB!";
                }
            }
            string raw = _gm.DraftHeader ?? "";
            if (raw.IndexOf("CRATE", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                raw.IndexOf("CHEST", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "CRATE!";
            }
            return "LEVEL UP!";
        }

        private Texture2D ResolveDraftIcon(DraftChoice c)
        {
            if (c.HasItemIcon)
                return IconGenerator.GetItemIcon(c.ItemId);
            if (c.Kind == DraftCardKind.NewWeapon || c.Kind == DraftCardKind.UpgradeWeapon)
                return IconGenerator.GetWeaponIcon(c.WeaponId, false);
            if (c.Kind == DraftCardKind.StatTome)
                return IconGenerator.GetTomeIcon(c.TomeId);
            return IconGenerator.GetWeaponIcon(c.WeaponId, false);
        }

        private string GetShortDraftLine(DraftChoice c)
        {
            float mult = RarityColors.GetMultiplier(c.Rarity);
            switch (c.Kind)
            {
                case DraftCardKind.HackJobEvolution:
                {
                    var recipe = _gm.Database != null ? _gm.Database.GetHackJobForWeapon(c.WeaponId) : null;
                    if (recipe != null)
                    {
                        var w = _gm.Database.GetWeapon(recipe.weaponId);
                        var cat = _gm.Database.GetItem(recipe.catalystItemId);
                        if (w != null && cat != null)
                            return $"{w.displayName.ToUpper()} + {cat.displayName.ToUpper()}";
                    }
                    return "HACKJOB EVOLUTION!";
                }

                case DraftCardKind.NewWeapon:
                    switch (c.WeaponId)
                    {
                        case WeaponId.Shotgun:         return "6-Pellet Buckshot Cone";
                        case WeaponId.Pistol:          return "Fast Headshot Sidearm";
                        case WeaponId.BrassKnuckles:   return "Heavy Melee Punch Arc";
                        case WeaponId.Sniper:          return "Piercing Bolt Rifle";
                        case WeaponId.AR:              return "Full-Auto Hallway Rifle";
                        case WeaponId.SMG:             return "Rapid Bullet Hose";
                        case WeaponId.GrenadeLauncher: return "Explosive Blast Shells";
                        case WeaponId.FlameThrower:    return "Close-Range Fire Cone";
                        case WeaponId.ChastityBelt:    return "Orbiting Knockback Aura";
                        default:                       return "New Weapon";
                    }

                case DraftCardKind.UpgradeWeapon:
                    return $"+{Mathf.RoundToInt(mult * 18f)}% DMG & FIRE RATE";

                case DraftCardKind.PassiveItem:
                case DraftCardKind.UpgradeItem:
                    switch (c.ItemId)
                    {
                        case ItemId.SilverSpraypaint:   return $"+{Mathf.RoundToInt(mult * 12f)}% DMG (Shotgun HJ)";
                        case ItemId.Gunpowder:          return $"+{Mathf.RoundToInt(mult * 14f)}% Blast (Pistol HJ)";
                        case ItemId.ExtraFinger:        return $"+{Mathf.RoundToInt(mult * 10f)}% Fire Rate (Sniper HJ)";
                        case ItemId.RedHat:             return $"+{Mathf.RoundToInt(mult * 8f)}% Crit (AR HJ)";
                        case ItemId.Bong:               return $"+{Mathf.RoundToInt(mult * 15f)} HP (SMG HJ)";
                        case ItemId.BlackwaterContract: return $"+{Mathf.RoundToInt(mult * 14f)}% Elite DMG (GL HJ)";
                        case ItemId.Vacuum:             return $"+{Mathf.RoundToInt(mult * 25f)}% Magnet (Flame HJ)";
                        case ItemId.BedBugs:            return $"+{Mathf.RoundToInt(mult * 10f)} Thorns (Belt HJ)";
                        case ItemId.GunsTrikimbo:       return "3rd Gut Arm (Knuckles HJ)";
                        case ItemId.EnergySlushie:      return $"+{Mathf.RoundToInt(mult * 12f)}% Attack Speed";
                        case ItemId.CouponBook:         return $"+{Mathf.RoundToInt(mult * 18f)}% Luck & Drops";
                        case ItemId.BerryBlastSmoothie: return $"+{Mathf.RoundToInt(mult * 22f)} Max HP";
                        case ItemId.NitroCartWheels:    return $"+{Mathf.RoundToInt(mult * 10f)}% Move Speed";
                        case ItemId.GoldenBuffet:       return $"+{Mathf.RoundToInt(mult * 18f)}% XP Gain";
                        case ItemId.VipMallPass:        return "+2 Instant Levels!";
                        case ItemId.HunkySuit:          return "Armor + Passive HP Regen";
                        case ItemId.NanoTech:           return "Recharging Energy Shield";
                        case ItemId.GodsGift:           return "Armed Diaper Baby Ally!";
                        case ItemId.GunsGoro:           return "4-Armed Quad Gunfire!";
                        default:                        return $"{mult:0.0}x Boost";
                    }

                case DraftCardKind.StatTome:
                    return $"+{Mathf.RoundToInt(mult * 15f)}% STAT BOOST";

                default:
                    return c.Subtitle ?? "";
            }
        }

        // =====================================================================
        // 7. CRISP COMIC-ARCADE IMGUI DRAWING PRIMITIVES
        // =====================================================================
        private void DrawChunkyBox(Rect r, Color fill, float borderWidth = 4f, float shadowY = 5f,
            float alpha = 1f, bool innerHighlight = true)
        {
            // Hard offset comic drop-shadow
            if (shadowY > 0.1f)
            {
                DrawRect(new Rect(r.x, r.y + shadowY, r.width, r.height), WithAlpha(ColInk, alpha));
            }

            // Solid thick #14121d ink outline
            DrawRect(r, WithAlpha(ColInk, alpha));

            // Inner flat saturated fill
            Rect inner = new Rect(r.x + borderWidth, r.y + borderWidth,
                Mathf.Max(0f, r.width - borderWidth * 2f), Mathf.Max(0f, r.height - borderWidth * 2f));
            DrawRect(inner, WithAlpha(fill, alpha));

            // 2px cartoon inner glossy top rim + subtle bottom bevel
            if (innerHighlight && inner.height >= 6f && inner.width >= 6f)
            {
                DrawRect(new Rect(inner.x, inner.y, inner.width, 2f), new Color(1f, 1f, 1f, 0.32f * alpha));
                DrawRect(new Rect(inner.x, inner.yMax - 2f, inner.width, 2f), new Color(0f, 0f, 0f, 0.14f * alpha));
            }
        }

        private void DrawChunkyFramedBox(Rect r, Color fill, Color frameColor,
            float inkWidth = 4f, float frameWidth = 3f, float shadowY = 5f, float alpha = 1f)
        {
            if (shadowY > 0.1f)
            {
                DrawRect(new Rect(r.x, r.y + shadowY, r.width, r.height), WithAlpha(ColInk, alpha));
            }

            // Outer thick #14121d ink outline
            DrawRect(r, WithAlpha(ColInk, alpha));

            // Saturated rarity/accent inner frame
            Rect frameR = new Rect(r.x + inkWidth, r.y + inkWidth,
                Mathf.Max(0f, r.width - inkWidth * 2f), Mathf.Max(0f, r.height - inkWidth * 2f));
            DrawRect(frameR, WithAlpha(frameColor, alpha));

            // Inner core fill
            Rect inner = new Rect(frameR.x + frameWidth, frameR.y + frameWidth,
                Mathf.Max(0f, frameR.width - frameWidth * 2f), Mathf.Max(0f, frameR.height - frameWidth * 2f));
            DrawRect(inner, WithAlpha(fill, alpha));

            // Subtle glossy top highlight on frame
            if (frameR.height >= 6f && frameR.width >= 6f)
            {
                DrawRect(new Rect(frameR.x, frameR.y, frameR.width, 2f), new Color(1f, 1f, 1f, 0.34f * alpha));
            }
        }

        private void DrawChunkyBar(Rect r, float pct, Color fill, string label = null,
            GUIStyle labelStyle = null, Color? trackColor = null, float borderWidth = 4f, float shadowY = 5f)
        {
            // Hard offset shadow
            if (shadowY > 0.1f)
            {
                DrawRect(new Rect(r.x, r.y + shadowY, r.width, r.height), ColInk);
            }

            // Thick #14121d ink outline
            DrawRect(r, ColInk);

            // Track socket
            Rect inner = new Rect(r.x + borderWidth, r.y + borderWidth,
                Mathf.Max(0f, r.width - borderWidth * 2f), Mathf.Max(0f, r.height - borderWidth * 2f));
            DrawRect(inner, trackColor ?? ColSocket);

            // Clamped bar fill + glossy comic highlight strip + bottom shade
            float clamped = Mathf.Clamp01(pct);
            float fillW = inner.width * clamped;
            if (fillW > 0.5f && inner.height > 0.5f)
            {
                Rect fillR = new Rect(inner.x, inner.y, fillW, inner.height);
                DrawRect(fillR, fill);

                float shineH = Mathf.Max(2f, inner.height * 0.32f);
                DrawRect(new Rect(fillR.x, fillR.y, fillR.width, shineH), new Color(1f, 1f, 1f, 0.34f));

                float shadeH = Mathf.Max(2f, inner.height * 0.20f);
                DrawRect(new Rect(fillR.x, fillR.yMax - shadeH, fillR.width, shadeH), new Color(0f, 0f, 0f, 0.18f));
            }

            if (!string.IsNullOrEmpty(label))
            {
                DrawOutlinedLabel(r, label, labelStyle ?? _barLabelStyle, Color.white, ColInk, 2);
            }
        }

        private static bool IsPrimaryPointerHeld()
        {
            if (ControlInput.MouseFireHeld) return true;
            return Event.current != null && Event.current.type == EventType.MouseDown && Event.current.button == 0;
        }

        private void DrawChunkyButtonVisual(Rect r, string text, Color fill, Color textColor,
            GUIStyle style, bool outlinedText, float borderWidth, float shadowY, bool hover, bool pressed)
        {
            float pressOffset = pressed ? 3f : 0f;
            float curShadow = pressed ? Mathf.Max(1f, shadowY - 3f) : shadowY;
            Color curFill = hover ? Color.Lerp(fill, Color.white, 0.14f) : fill;

            Rect drawR = new Rect(r.x, r.y + pressOffset, r.width, r.height);
            DrawChunkyBox(drawR, curFill, borderWidth, curShadow);

            GUIStyle st = style ?? _btnStyle;
            if (outlinedText)
            {
                DrawOutlinedLabel(drawR, text, st, textColor, ColInk, 2);
            }
            else
            {
                DrawInkLabel(drawR, text, st, textColor);
            }
        }

        private bool DrawChunkyButton(Rect r, string text, Color fill, Color textColor,
            GUIStyle style = null, bool outlinedText = false, float borderWidth = 4f, float shadowY = 5f)
        {
            bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
            bool pressed = hover && IsPrimaryPointerHeld();
            DrawChunkyButtonVisual(r, text, fill, textColor, style, outlinedText, borderWidth, shadowY, hover, pressed);
            return GUI.Button(r, GUIContent.none, _invisibleBtnStyle);
        }

        private void DrawOutlinedLabel(Rect r, string text, GUIStyle style, Color textColor,
            Color outlineColor, int thickness = 2, float alpha = 1f)
        {
            Color prev = GUI.contentColor;

            // Hard offset ink drop-shadow + crisp 8-way comic ink stroke
            GUI.contentColor = WithAlpha(outlineColor, alpha);
            GUI.Label(new Rect(r.x, r.y + thickness + 2, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x - thickness, r.y, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x + thickness, r.y, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x, r.y - thickness, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x, r.y + thickness, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x - thickness, r.y - thickness, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x + thickness, r.y - thickness, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x - thickness, r.y + thickness, r.width, r.height), text, style);
            GUI.Label(new Rect(r.x + thickness, r.y + thickness, r.width, r.height), text, style);

            // Foreground text
            GUI.contentColor = WithAlpha(textColor, alpha);
            GUI.Label(r, text, style);
            GUI.contentColor = prev;
        }

        private void DrawInkLabel(Rect r, string text, GUIStyle style, Color color)
        {
            Color prev = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(r, text, style);
            GUI.contentColor = prev;
        }

        private void DrawRect(Rect r, Color c)
        {
            if (r.width <= 0f || r.height <= 0f) return;
            Color prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _whiteTex);
            GUI.color = prev;
        }

        private static Color WithAlpha(Color c, float a)
        {
            return new Color(c.r, c.g, c.b, c.a * a);
        }
    }
}
