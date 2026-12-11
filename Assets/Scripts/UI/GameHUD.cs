using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Vehicles;

namespace LetThemEat.UI
{
    /// <summary>
    /// Chunky, minimal comic-arcade IMGUI (Spec 015 + Spec 019 Security Room Lobby & Portraits).
    /// Thick 4px #14121d ink outlines, hard offset comic drop-shadows, glossy bar highlights,
    /// saturated arcade colors, walkable Control Room HUD + Station modals with cartoon portraits,
    /// clutter-free active gameplay HUD, and dramatic 4-door breach banner.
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
        private static readonly Color ColBucks      = new Color(0.240f, 0.820f, 0.440f, 1f); // Mall Bucks bill green

        private const float AllDoorsBannerDuration = 3.6f;

        // Spec 022: Larger, Closer-Proximity, Signal-Only Minimap constants
        public const float MinimapSizePx = 172f;
        public const float MinimapProximityRadius = 72f;
        public const bool MinimapShowsRegularZombies = false;

        private GameManager _gm;
        private Texture2D _whiteTex;
        private bool _allDoorsBannerTriggered;
        private float _allDoorsBannerTimer;
        private readonly Dictionary<CharacterId, Texture2D> _portraitCache = new Dictionary<CharacterId, Texture2D>();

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

        private struct DamagePopup
        {
            public bool Active;
            public Vector3 WorldPos;
            public Vector3 Velocity;
            public string Text;
            public bool IsCrit;
            public float Age;
            public float Duration;
        }

        private const int MaxDamagePopups = 48;
        private readonly DamagePopup[] _damagePopups = new DamagePopup[MaxDamagePopups];
        private int _damagePopupCursor;
        private HordeManager _subscribedHorde;
        private GUIStyle _dmgPopupStyle;
        private GUIStyle _critPopupStyle;

        public void Initialize(GameManager gm)
        {
            if (_subscribedHorde != null)
            {
                _subscribedHorde.OnDamageDealt -= HandleDamageDealt;
                _subscribedHorde = null;
            }
            _gm = gm;
            _allDoorsBannerTriggered = false;
            _allDoorsBannerTimer = 0f;
            _portraitCache.Clear();
            for (int i = 0; i < MaxDamagePopups; i++) _damagePopups[i].Active = false;
            _damagePopupCursor = 0;
            if (_gm != null && _gm.Horde != null)
            {
                _subscribedHorde = _gm.Horde;
                _subscribedHorde.OnDamageDealt += HandleDamageDealt;
            }
            EnsureWhiteTex();
            PreloadCharacterPortraits();
        }

        private void HandleDamageDealt(Vector3 worldPos, float dmg, bool isCrit)
        {
            if (dmg < 0.5f) return;
            int idx = _damagePopupCursor++ % MaxDamagePopups;
            int rounded = Mathf.Max(1, Mathf.RoundToInt(dmg));
            _damagePopups[idx] = new DamagePopup
            {
                Active = true,
                WorldPos = worldPos + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0f, 0.25f), UnityEngine.Random.Range(-0.35f, 0.35f)),
                Velocity = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), isCrit ? 2.45f : 1.75f, UnityEngine.Random.Range(-0.6f, 0.6f)),
                Text = isCrit ? $"{rounded}!" : rounded.ToString(),
                IsCrit = isCrit,
                Age = 0f,
                Duration = isCrit ? 0.78f : 0.55f
            };
        }

        private void PreloadCharacterPortraits()
        {
            if (_gm == null || _gm.Database == null || _gm.Database.Characters == null) return;
            for (int i = 0; i < _gm.Database.Characters.Count; i++)
            {
                GetCharacterPortrait(_gm.Database.Characters[i]);
            }
        }

        private Texture2D GetCharacterPortrait(CharacterData c)
        {
            if (c == null) return null;
            if (_portraitCache.TryGetValue(c.id, out var cached)) return cached;

            string path = c.portraitResourcePath;
            if (string.IsNullOrEmpty(path))
            {
                switch (c.id)
                {
                    case CharacterId.ChefBuck:      path = "Portraits/chef_buck"; break;
                    case CharacterId.SargeantSlaw:  path = "Portraits/sgt_slaw"; break;
                    case CharacterId.VexSixShooter: path = "Portraits/vex_sixer"; break;
                    case CharacterId.SkaterTina:    path = "Portraits/skater_tina"; break;
                }
            }
            Texture2D tex = !string.IsNullOrEmpty(path) ? Resources.Load<Texture2D>(path) : null;
            _portraitCache[c.id] = tex;
            return tex;
        }

        private void Update()
        {
            if (_gm == null) return;

            if (_gm.Horde != null && _subscribedHorde != _gm.Horde)
            {
                if (_subscribedHorde != null) _subscribedHorde.OnDamageDealt -= HandleDamageDealt;
                _subscribedHorde = _gm.Horde;
                _subscribedHorde.OnDamageDealt += HandleDamageDealt;
            }

            float dt = Time.deltaTime;
            for (int i = 0; i < MaxDamagePopups; i++)
            {
                if (!_damagePopups[i].Active) continue;
                _damagePopups[i].Age += dt;
                if (_damagePopups[i].Age >= _damagePopups[i].Duration)
                {
                    _damagePopups[i].Active = false;
                }
                else
                {
                    _damagePopups[i].WorldPos += _damagePopups[i].Velocity * dt;
                    _damagePopups[i].Velocity.y = Mathf.Max(0.25f, _damagePopups[i].Velocity.y - 2.6f * dt);
                }
            }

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
            if (_subscribedHorde != null)
            {
                _subscribedHorde.OnDamageDealt -= HandleDamageDealt;
                _subscribedHorde = null;
            }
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
            _dmgPopupStyle = MakeStyle(15, FontStyle.Bold, TextAnchor.MiddleCenter, false);
            _critPopupStyle = MakeStyle(22, FontStyle.Bold, TextAnchor.MiddleCenter, false);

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
                case GameState.Victory:         DrawVictory(); break;
            }
        }

        // =====================================================================
        // 1. WALKABLE MALL SECURITY ROOM LOBBY + STATION OVERLAYS (Spec 019)
        // =====================================================================
        private void DrawCharacterSelect()
        {
            float w = Screen.width, h = Screen.height;
            LobbyStationKind modal = _gm.ActiveLobbyModal;

            // Floating world-space station markers over the 3D Control Room when walking freely
            if (modal == LobbyStationKind.None)
            {
                DrawLobbyWorldStationMarkers();
            }

            // Always-visible sleek top Control Room bar (no giant blocking curtain on boot!)
            DrawLobbyTopBar(w);

            // Brief status toast (e.g., Storefront upgraded / Need Mall Bucks)
            if (_gm.LobbyStatusToastTimer > 0f && !string.IsNullOrEmpty(_gm.LobbyStatusToast))
            {
                float alpha = Mathf.Clamp01(_gm.LobbyStatusToastTimer / 0.4f);
                float tw = Mathf.Clamp(_gm.LobbyStatusToast.Length * 9.5f + 36f, 200f, Mathf.Max(220f, w - 120f));
                Rect tr = new Rect((w - tw) * 0.5f, 70f, tw, 34f);
                DrawChunkyFramedBox(tr, ColCream, ColGold, 4f, 3f, 4f, alpha);
                DrawInkLabel(tr, _gm.LobbyStatusToast, _badgeStyle, WithAlpha(ColInk, alpha));
            }

            // Station Overlays (Lockers = SURVIVORS, Upgrades = STOREFRONTS, Codex = CODEX & CHECKLIST)
            if (modal == LobbyStationKind.Lockers)
            {
                DrawLobbyLockersModal(w, h);
            }
            else if (modal == LobbyStationKind.Upgrades)
            {
                DrawLobbyStorefrontsModal(w, h);
            }
            else if (modal == LobbyStationKind.Codex)
            {
                DrawLobbyCodexModal(w, h);
            }
            else
            {
                DrawLobbyWalkPromptBar(w, h);
            }
        }

        private void DrawLobbyTopBar(float w)
        {
            const float padX = 16f;
            const float topY = 14f;
            const float barH = 42f;

            // Top-left: Selected Survivor mini-portrait badge + Shift Tier
            var curChar = _gm.Database != null ? _gm.Database.GetCharacter(_gm.SelectedCharacter) : null;
            int shiftTier = _gm.Meta != null ? _gm.Meta.ShiftTier : 1;
            float leftW = 204f;
            Rect charBadge = new Rect(padX, topY, leftW, barH);
            DrawChunkyBox(charBadge, ColCream, 4f, 4f);
            Texture2D curPort = GetCharacterPortrait(curChar);
            Rect thumbR = new Rect(charBadge.x + 6f, charBadge.y + 5f, 32f, 32f);
            DrawChunkyBox(thumbR, ColSocket, 2f, 0f, 1f, false);
            if (curPort != null)
            {
                GUI.DrawTexture(new Rect(thumbR.x + 2f, thumbR.y + 2f, thumbR.width - 4f, thumbR.height - 4f), curPort, ScaleMode.ScaleAndCrop);
            }
            DrawInkLabel(new Rect(thumbR.xMax + 6f, charBadge.y + 4f, leftW - 50f, 18f),
                curChar != null ? curChar.displayName.ToUpper() : "SURVIVOR", _badgeStyle, ColInk);
            DrawInkLabel(new Rect(thumbR.xMax + 6f, charBadge.y + 21f, leftW - 50f, 16f),
                $"SHIFT TIER {shiftTier}", _microBadgeStyle, new Color(0.28f, 0.25f, 0.36f));
            if (GUI.Button(charBadge, GUIContent.none, _invisibleBtnStyle))
            {
                _gm.OpenLobbyModal(_gm.ActiveLobbyModal == LobbyStationKind.Lockers ? LobbyStationKind.None : LobbyStationKind.Lockers);
            }

            // Top-right: Mall Bucks pill + Seed pill
            int bucks = _gm.Meta != null ? _gm.Meta.MallBucks : 0;
            float bucksW = 132f;
            Rect bucksR = new Rect(w - padX - bucksW, topY, bucksW, barH);
            DrawChunkyBox(bucksR, ColBucks, 4f, 4f);
            DrawOutlinedLabel(bucksR, $"${bucks}", _pillStyle, ColCream, ColInk, 2);

            float seedW = 114f;
            Rect seedR = new Rect(bucksR.x - 8f - seedW, topY + 2f, seedW, barH - 4f);
            if (DrawChunkyButton(seedR, $"SEED #{_gm.MallSeed}", ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
            {
                _gm.RerollMallSeed();
            }

            // Center: Compact clickable station tabs (SURVIVORS | STOREFRONTS | CODEX | PATROL!)
            float tabW = 108f;
            float patrolW = 104f;
            float gap = 8f;
            float totalTabsW = tabW * 3f + patrolW + gap * 3f;
            float tabsX = (w - totalTabsW) * 0.5f;
            if (tabsX > charBadge.xMax + 10f && tabsX + totalTabsW < seedR.x - 10f)
            {
                LobbyStationKind cur = _gm.ActiveLobbyModal;
                if (DrawChunkyButton(new Rect(tabsX, topY + 2f, tabW, barH - 4f), "SURVIVORS",
                    cur == LobbyStationKind.Lockers ? ColCyan : ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.Lockers ? LobbyStationKind.None : LobbyStationKind.Lockers);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap), topY + 2f, tabW, barH - 4f), "STOREFRONTS",
                    cur == LobbyStationKind.Upgrades ? ColGold : ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.Upgrades ? LobbyStationKind.None : LobbyStationKind.Upgrades);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap) * 2f, topY + 2f, tabW, barH - 4f), "CODEX",
                    cur == LobbyStationKind.Codex ? ColOrange : ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.Codex ? LobbyStationKind.None : LobbyStationKind.Codex);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap) * 3f, topY + 1f, patrolW, barH - 2f), "PATROL!",
                    ColGreen, ColInk, _btnStyle, false, 4f, 4f))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
            }
        }

        private void DrawLobbyWorldStationMarkers()
        {
            if (_gm.Lobby == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            DrawSingleLobbyMarker(cam, LobbyStationKind.Lockers, "LOCKERS", ColCyan);
            DrawSingleLobbyMarker(cam, LobbyStationKind.Upgrades, "STOREFRONTS", ColGold);
            DrawSingleLobbyMarker(cam, LobbyStationKind.Codex, "CODEX", ColOrange);
            DrawSingleLobbyMarker(cam, LobbyStationKind.PatrolDoor, "PATROL DOOR", ColGreen);
        }

        private void DrawSingleLobbyMarker(Camera cam, LobbyStationKind kind, string label, Color accent)
        {
            Vector3 sp = cam.WorldToScreenPoint(_gm.Lobby.GetStationWorldPosition(kind));
            if (sp.z <= 0.1f) return;

            float gx = sp.x;
            float gy = Screen.height - sp.y;
            if (gx < 40f || gx > Screen.width - 40f || gy < 66f || gy > Screen.height - 64f) return;

            bool near = _gm.Lobby.NearestStation == kind;
            float pw = Mathf.Clamp(label.Length * 8.2f + 22f, 76f, 134f);
            float ph = near ? 24f : 20f;
            Rect r = new Rect(gx - pw * 0.5f, gy - ph * 0.5f, pw, ph);
            DrawChunkyBox(r, near ? accent : ColCream, near ? 3f : 2f, near ? 3f : 2f, near ? 0.98f : 0.88f, false);
            DrawInkLabel(r, label, _microBadgeStyle, ColInk);
            if (GUI.Button(r, GUIContent.none, _invisibleBtnStyle))
            {
                _gm.OpenLobbyModal(kind);
            }
        }

        private void DrawLobbyWalkPromptBar(float w, float h)
        {
            if (_gm.Lobby != null && _gm.Lobby.NearestStation != LobbyStationKind.None && !string.IsNullOrEmpty(_gm.Lobby.NearestStationPrompt))
            {
                LobbyStationKind kind = _gm.Lobby.NearestStation;
                string prompt = _gm.Lobby.NearestStationPrompt;
                Color fill = kind == LobbyStationKind.PatrolDoor ? ColGreen
                    : (kind == LobbyStationKind.Lockers ? ColCyan
                    : (kind == LobbyStationKind.Upgrades ? ColGold : ColOrange));

                float pw = Mathf.Clamp(prompt.Length * 11f + 42f, 178f, 270f);
                Rect pr = new Rect((w - pw) * 0.5f, h - 78f, pw, 44f);
                if (DrawChunkyButton(pr, prompt, fill, ColInk, _pillStyle, false, 4f, 5f))
                {
                    _gm.OpenLobbyModal(kind);
                }
            }
            else
            {
                float hintW = Mathf.Min(470f, w - 32f);
                Rect hr = new Rect((w - hintW) * 0.5f, h - 46f, hintW, 28f);
                DrawChunkyBox(hr, ColSocket, 3f, 3f, 0.90f, false);
                DrawInkLabel(hr, "WASD / STICK WALK  \u2022  [F] USE LOCKERS / STOREFRONTS / CODEX / PATROL", _microBadgeStyle, ColCream);
            }
        }

        private void DrawLobbyLockersModal(float w, float h)
        {
            DrawRect(new Rect(0, 62f, w, h - 62f), new Color(0.078f, 0.071f, 0.114f, 0.58f));

            float headerY = Mathf.Max(70f, h * 0.09f);
            DrawOutlinedLabel(new Rect(0, headerY, w, 46f), "CHARACTER LOCKERS", _headerStyle, ColGold, ColInk, 3);

            if (DrawChunkyButton(new Rect(w - 118f, headerY + 4f, 100f, 34f), "BACK [ESC]", ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseLobbyModal();
                return;
            }

            var chars = _gm.Database != null ? _gm.Database.Characters : null;
            if (chars == null || chars.Count == 0) return;

            float gap = 16f;
            float cardW = Mathf.Clamp((w - 80f - (chars.Count - 1) * gap) / chars.Count, 176f, 232f);
            float cardH = 318f;
            float totalW = chars.Count * cardW + (chars.Count - 1) * gap;
            float startX = (w - totalW) * 0.5f;
            float startY = Mathf.Clamp(headerY + 54f, 122f, Mathf.Max(122f, (h - cardH) * 0.5f - 14f));

            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                bool selected = _gm.SelectedCharacter == c.id;
                Rect r = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);

                bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
                Rect drawR = selected ? new Rect(r.x, r.y - 5f, r.width, r.height) : r;

                Color cardFill = selected ? ColGold : (hover ? ColCreamWarm : ColCream);
                DrawChunkyBox(drawR, cardFill, 4f, selected ? 8f : 5f);

                // Character accent top banner strip
                DrawRect(new Rect(drawR.x + 4f, drawR.y + 4f, drawR.width - 8f, 11f), c.accentColor);
                DrawRect(new Rect(drawR.x + 4f, drawR.y + 15f, drawR.width - 8f, 3f), ColInk);

                // Character name
                DrawInkLabel(new Rect(drawR.x + 8f, drawR.y + 20f, drawR.width - 16f, 26f),
                    c.displayName.ToUpper(), _cardTitleStyle, ColInk);

                // Illustrated 256x256 Cartoon Character Portrait inside chunky 4px ink frame!
                float portSize = Mathf.Min(126f, drawR.width - 42f);
                Rect portR = new Rect(drawR.x + (drawR.width - portSize) * 0.5f, drawR.y + 48f, portSize, portSize);
                DrawChunkyBox(portR, ColSocket, 4f, 4f, 1f, false);
                Texture2D portraitTex = GetCharacterPortrait(c);
                if (portraitTex != null)
                {
                    GUI.DrawTexture(new Rect(portR.x + 4f, portR.y + 4f, portR.width - 8f, portR.height - 8f), portraitTex, ScaleMode.ScaleAndCrop);
                }
                else
                {
                    DrawRect(new Rect(portR.x + 4f, portR.y + 4f, portR.width - 8f, portR.height - 8f), c.primaryColor);
                    DrawInkLabel(portR, c.displayName.Substring(0, 1).ToUpper(), _titleStyle, ColInk);
                }

                // Starting weapon mini icon chip tucked on bottom-right corner of portrait
                var startW = _gm.Database.GetWeapon(c.startingWeapon);
                Rect wepChip = new Rect(portR.xMax - 34f, portR.yMax - 34f, 36f, 36f);
                DrawChunkyBox(wepChip, ColSocket, 3f, 2f, 1f, false);
                GUI.DrawTexture(new Rect(wepChip.x + 4f, wepChip.y + 4f, wepChip.width - 8f, wepChip.height - 8f),
                    IconGenerator.GetWeaponIcon(c.startingWeapon, false));

                // Starting weapon label + 1 short punchy quirk line
                DrawInkLabel(new Rect(drawR.x + 10f, portR.yMax + 8f, drawR.width - 20f, 20f),
                    startW != null ? startW.displayName.ToUpper() : "", _badgeStyle, ColInk);

                DrawInkLabel(new Rect(drawR.x + 12f, portR.yMax + 28f, drawR.width - 24f, 34f),
                    GetShortCharacterQuirk(c), _smallCenterStyle, new Color(0.22f, 0.19f, 0.30f));

                // READY! / PICK pill at bottom of card
                Rect tagR = new Rect(drawR.x + 16f, drawR.yMax - 42f, drawR.width - 32f, 28f);
                DrawChunkyBox(tagR, selected ? ColGreen : ColSocket, 3f, 3f);
                DrawInkLabel(tagR, selected ? "READY!" : "PICK", _btnSmallStyle, selected ? ColInk : ColCream);

                if (GUI.Button(r, GUIContent.none, _invisibleBtnStyle))
                {
                    _gm.SelectCharacterInLobby(c.id);
                }
            }

            // Bottom action row: SEED # | PATROL! | AIM MODE | AUTO-FIRE
            float barY = Mathf.Min(h - 66f, startY + cardH + 20f);
            bool isAuto = _gm.AimMode == AimControlMode.Auto;

            float playW = 196f;
            float seedW = 140f;
            float modeW = 138f;
            float afW   = 136f;
            float btnGap = 10f;
            float rowW = playW + seedW + modeW + afW + btnGap * 3f;
            float curX = (w - rowW) * 0.5f;

            if (rowW > w - 24f)
            {
                if (DrawChunkyButton(new Rect((w - 210f) * 0.5f, barY, 210f, 48f), "PATROL!", ColGreen, ColInk, _btnBigStyle))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
            }
            else
            {
                if (DrawChunkyButton(new Rect(curX, barY + 4f, seedW, 40f), $"SEED #{_gm.MallSeed}", ColCream, ColInk, _btnSmallStyle))
                {
                    _gm.RerollMallSeed();
                }
                curX += seedW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY, playW, 48f), "PATROL!", ColGreen, ColInk, _btnBigStyle))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
                curX += playW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY + 4f, modeW, 40f),
                    isAuto ? "AIM: AUTO" : "AIM: MANUAL", isAuto ? ColCyan : ColOrange, ColInk, _btnSmallStyle))
                {
                    _gm.SetAimMode(isAuto ? AimControlMode.Manual : AimControlMode.Auto, showToast: false, persist: true);
                }
                curX += modeW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY + 4f, afW, 40f),
                    _gm.ManualAutoFire ? "AUTO-FIRE: ON" : "AUTO-FIRE: OFF",
                    _gm.ManualAutoFire ? ColGreen : ColCream, ColInk, _btnSmallStyle))
                {
                    _gm.SetManualAutoFire(!_gm.ManualAutoFire, showToast: false, persist: true);
                }
            }
        }

        private void DrawLobbyStorefrontsModal(float w, float h)
        {
            DrawRect(new Rect(0, 62f, w, h - 62f), new Color(0.078f, 0.071f, 0.114f, 0.54f));

            float headerY = Mathf.Max(70f, h * 0.09f);
            DrawOutlinedLabel(new Rect(0, headerY, w, 44f), "STOREFRONT RENTALS", _headerStyle, ColGold, ColInk, 3);

            if (DrawChunkyButton(new Rect(w - 118f, headerY + 4f, 100f, 34f), "BACK [ESC]", ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseLobbyModal();
                return;
            }

            if (_gm.Database == null || _gm.Meta == null) return;
            var stores = _gm.Database.Storefronts;
            if (stores == null || stores.Count == 0) return;

            const int cols = 3;
            const int rows = 2;
            float gap = 14f;
            float cardW = Mathf.Clamp((w - 96f - (cols - 1) * gap) / cols, 210f, 276f);
            float cardH = 166f;
            float gridW = cols * cardW + (cols - 1) * gap;
            float gridH = rows * cardH + (rows - 1) * gap;
            float startX = (w - gridW) * 0.5f;
            float startY = Mathf.Clamp(headerY + 54f, 122f, Mathf.Max(122f, (h - gridH) * 0.5f + 6f));

            for (int i = 0; i < stores.Count; i++)
            {
                var sf = stores[i];
                int col = i % cols;
                int row = i / cols;
                Rect r = new Rect(startX + col * (cardW + gap), startY + row * (cardH + gap), cardW, cardH);

                int lv = _gm.Meta.GetStorefrontLevel(sf.id);
                bool maxed = lv >= sf.maxLevel;
                int cost = sf.GetCostForNextLevel(lv);
                bool canAfford = !maxed && _gm.Meta.MallBucks >= cost;

                DrawChunkyBox(r, maxed ? ColCreamWarm : ColCream, 4f, 5f);
                DrawRect(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 10f), sf.accentColor);
                DrawRect(new Rect(r.x + 4f, r.y + 14f, r.width - 8f, 3f), ColInk);

                // Store name + tier badge
                DrawInkLabel(new Rect(r.x + 10f, r.y + 20f, r.width - 96f, 24f), sf.displayName.ToUpper(), _badgeStyle, ColInk);
                Rect tierR = new Rect(r.xMax - 84f, r.y + 20f, 74f, 20f);
                DrawChunkyBox(tierR, lv > 0 ? sf.accentColor : ColSocket, 2f, 0f, 1f, false);
                DrawInkLabel(tierR, MetaProgression.GetStorefrontTierLabel(lv), _microBadgeStyle, lv > 0 ? ColInk : ColCream);

                // 5 chunky level pips
                float pipW = 24f;
                float pipGap = 6f;
                float pipsTotal = sf.maxLevel * pipW + (sf.maxLevel - 1) * pipGap;
                float pipX = r.x + (r.width - pipsTotal) * 0.5f;
                float pipY = r.y + 48f;
                for (int p = 0; p < sf.maxLevel; p++)
                {
                    Rect pr = new Rect(pipX + p * (pipW + pipGap), pipY, pipW, 12f);
                    DrawChunkyBox(pr, p < lv ? ColGold : ColSocket, 2f, 0f, 1f, false);
                }

                // Current total bonus + short description
                DrawInkLabel(new Rect(r.x + 10f, r.y + 66f, r.width - 20f, 20f),
                    $"LV.{lv}/{sf.maxLevel}  \u2022  {_gm.Meta.FormatCurrentStorefrontBonus(sf)}", _badgeStyle, ColInk);
                DrawInkLabel(new Rect(r.x + 12f, r.y + 86f, r.width - 24f, 28f),
                    sf.perkDescription, _smallCenterStyle, new Color(0.24f, 0.21f, 0.32f));

                // Upgrade button
                Rect btnR = new Rect(r.x + 14f, r.yMax - 44f, r.width - 28f, 32f);
                if (maxed)
                {
                    DrawChunkyBox(btnR, ColGreen, 3f, 2f);
                    DrawInkLabel(btnR, "FLAGSHIP MAXED!", _btnSmallStyle, ColInk);
                }
                else
                {
                    Color btnCol = canAfford ? ColGold : new Color(0.74f, 0.72f, 0.70f);
                    if (DrawChunkyButton(btnR, $"UPGRADE  ${cost}", btnCol, ColInk, _btnSmallStyle, false, 3f, 3f))
                    {
                        _gm.BuyStorefrontUpgrade(sf.id);
                    }
                }
            }
        }

        private void DrawLobbyCodexModal(float w, float h)
        {
            DrawRect(new Rect(0, 62f, w, h - 62f), new Color(0.078f, 0.071f, 0.114f, 0.62f));

            float headerY = Mathf.Max(70f, h * 0.09f);
            int unlocked = _gm.Meta != null ? _gm.Meta.UnlockedCodexCount : 0;
            int totalHj = _gm.Database != null && _gm.Database.HackJobs != null ? _gm.Database.HackJobs.Count : 9;
            int lifetimeKills = _gm.Meta != null ? _gm.Meta.TotalKills : 0;

            DrawOutlinedLabel(new Rect(0, headerY, w, 44f), $"CODEX ({unlocked}/{totalHj}) & SHIFT CHECKLIST", _headerStyle, ColGold, ColInk, 3);

            if (DrawChunkyButton(new Rect(w - 118f, headerY + 4f, 100f, 34f), "BACK [ESC]", ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseLobbyModal();
                return;
            }

            if (_gm.Database == null || _gm.Meta == null) return;

            float panelW = Mathf.Min(920f, w - 40f);
            float panelH = Mathf.Min(390f, h - headerY - 82f);
            float px = (w - panelW) * 0.5f;
            float py = headerY + 54f;

            float leftW = panelW * 0.56f;
            float rightW = panelW - leftW - 14f;

            // LEFT PANEL: HackJob Codex 0/9
            Rect leftR = new Rect(px, py, leftW, panelH);
            DrawChunkyBox(leftR, ColCream, 4f, 5f);
            DrawRect(new Rect(leftR.x + 4f, leftR.y + 4f, leftR.width - 8f, 30f), ColOrange);
            DrawRect(new Rect(leftR.x + 4f, leftR.y + 34f, leftR.width - 8f, 3f), ColInk);
            DrawInkLabel(new Rect(leftR.x + 8f, leftR.y + 6f, leftR.width - 16f, 26f),
                $"HACKJOB CODEX  {unlocked}/{totalHj}   \u2022   LIFETIME KILLS: {lifetimeKills}", _badgeStyle, ColInk);

            var recipes = _gm.Database.HackJobs;
            const int cCols = 3;
            const int cRows = 3;
            float cPad = 12f;
            float cGap = 8f;
            float cellW = (leftR.width - cPad * 2f - (cCols - 1) * cGap) / cCols;
            float cellH = (leftR.height - 52f - cPad - (cRows - 1) * cGap) / cRows;

            for (int i = 0; i < recipes.Count && i < 9; i++)
            {
                var r = recipes[i];
                bool isUnlocked = _gm.Meta.IsCodexHackJobUnlocked(r.resultName);
                int col = i % cCols;
                int row = i / cCols;
                Rect cr = new Rect(leftR.x + cPad + col * (cellW + cGap), leftR.y + 44f + row * (cellH + cGap), cellW, cellH);

                DrawChunkyBox(cr, isUnlocked ? ColCreamWarm : ColSocket, 3f, 2f, 1f, false);

                float icoSz = Mathf.Min(36f, cr.height - 34f);
                Rect icoR = new Rect(cr.x + (cr.width - icoSz) * 0.5f, cr.y + 6f, icoSz, icoSz);
                if (isUnlocked)
                {
                    Texture2D tex = r.resultKind == HackJobResultKind.Item
                        ? IconGenerator.GetItemIcon(r.resultItemId)
                        : IconGenerator.GetWeaponIcon(r.weaponId, true);
                    if (tex != null) GUI.DrawTexture(icoR, tex);
                    DrawInkLabel(new Rect(cr.x + 4f, icoR.yMax + 2f, cr.width - 8f, cr.yMax - icoR.yMax - 4f),
                        r.resultName.ToUpper(), _microBadgeStyle, ColInk);
                }
                else
                {
                    var wData = _gm.Database.GetWeapon(r.weaponId);
                    var catData = _gm.Database.GetItem(r.catalystItemId);
                    DrawInkLabel(icoR, "?", _cardTitleStyle, ColGold);
                    string hint = (wData != null && catData != null)
                        ? $"{wData.displayName} + {catData.displayName}"
                        : "LOCKED";
                    DrawInkLabel(new Rect(cr.x + 4f, icoR.yMax + 2f, cr.width - 8f, cr.yMax - icoR.yMax - 4f),
                        hint, _microBadgeStyle, ColCream);
                }
            }

            // RIGHT PANEL: 4 Shift Challenges
            Rect rightR = new Rect(leftR.xMax + 14f, py, rightW, panelH);
            DrawChunkyBox(rightR, ColCream, 4f, 5f);
            DrawRect(new Rect(rightR.x + 4f, rightR.y + 4f, rightR.width - 8f, 30f), ColCyan);
            DrawRect(new Rect(rightR.x + 4f, rightR.y + 34f, rightR.width - 8f, 3f), ColInk);
            DrawInkLabel(new Rect(rightR.x + 8f, rightR.y + 6f, rightR.width - 16f, 26f),
                "SHIFT CHECKLIST", _badgeStyle, ColInk);

            var challenges = _gm.Database.ShiftChallenges;
            float chPad = 12f;
            float chGap = 10f;
            int chCount = Mathf.Max(1, challenges.Count);
            float chH = (rightR.height - 52f - chPad - (chCount - 1) * chGap) / chCount;

            for (int i = 0; i < challenges.Count; i++)
            {
                var ch = challenges[i];
                bool done = _gm.Meta.IsChallengeCompleted(ch.id);
                int prog = Mathf.Min(ch.targetCount, _gm.Meta.GetChallengeProgress(ch.id));
                Rect cr = new Rect(rightR.x + chPad, rightR.y + 44f + i * (chH + chGap), rightR.width - chPad * 2f, chH);

                DrawChunkyBox(cr, done ? new Color(0.84f, 0.98f, 0.82f) : ColCreamWarm, 3f, 2f, 1f, false);
                DrawInkLabel(new Rect(cr.x + 8f, cr.y + 5f, cr.width - 86f, 18f), ch.title.ToUpper(), _badgeStyle, ColInk);
                DrawInkLabel(new Rect(cr.x + 8f, cr.y + 23f, cr.width - 86f, 18f), ch.description, _microBadgeStyle, new Color(0.24f, 0.21f, 0.32f));

                Rect rewR = new Rect(cr.xMax - 74f, cr.y + 8f, 66f, 24f);
                DrawChunkyBox(rewR, done ? ColGreen : ColBucks, 2f, 0f, 1f, false);
                DrawInkLabel(rewR, done ? "DONE!" : $"+${ch.rewardBucks}", _microBadgeStyle, done ? ColInk : ColCream);

                Rect barR = new Rect(cr.x + 10f, cr.yMax - 22f, cr.width - 20f, 14f);
                DrawChunkyBar(barR, prog / (float)Mathf.Max(1, ch.targetCount), done ? ColGreen : ColGold,
                    $"{prog}/{ch.targetCount}", _barSmallStyle, ColSocket, 2f, 0f);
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

            // --- TOP-RIGHT: Compact Stage Pill + Score Pill (MM:SS ☠ N) + Minimap + Meals Remaining Chip ---
            int mins = Mathf.FloorToInt(s.ElapsedTime / 60f);
            int secs = Mathf.FloorToInt(s.ElapsedTime % 60f);
            bool isOvertime = _gm.Horde != null && _gm.Horde.IsOvertime;
            float scoreW = isOvertime ? 176f : 152f;
            const float scoreH = 36f;
            Rect scoreRect = new Rect(w - scoreW - 18f, 16f, scoreW, scoreH);
            if (isOvertime)
            {
                float otPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                Color otFill = Color.Lerp(new Color(0.76f, 0.14f, 0.72f), ColRed, otPulse);
                DrawChunkyBox(scoreRect, otFill, 4f, 5f);
                DrawOutlinedLabel(scoreRect, $"OT {mins:00}:{secs:00}  \u2620 {s.Kills}", _pillStyle, ColGold, ColInk, 2);
            }
            else
            {
                DrawChunkyBox(scoreRect, ColCream, 4f, 5f);
                DrawInkLabel(scoreRect, $"{mins:00}:{secs:00}  \u2620 {s.Kills}", _pillStyle, ColInk);
            }

            // Compact Stage Indicator pill cleanly tucked to the left of Score Pill
            var biome = _gm.CurrentBiome;
            string stgShort = biome != null && !string.IsNullOrEmpty(biome.shortName) ? biome.shortName : "MALL";
            string stgLabel = $"STG {_gm.CurrentStageIndex}/4 \u2022 {stgShort}";
            float stgW = Mathf.Clamp(stgLabel.Length * 7.8f + 22f, 120f, 186f);
            if (scoreRect.x - stgW - 10f > 268f)
            {
                Color stgFill = biome != null ? biome.accentColor : ColCyan;
                Rect stgRect = new Rect(scoreRect.x - stgW - 8f, 18f, stgW, 32f);
                DrawChunkyBox(stgRect, stgFill, 3f, 4f);
                DrawInkLabel(stgRect, stgLabel, _microBadgeStyle, ColInk);
            }

            const float mapSize = MinimapSizePx;
            Rect mapRect = new Rect(w - mapSize - 18f, scoreRect.yMax + 10f, mapSize, mapSize);
            DrawMinimap(mapRect);

            // Compact Food Court Meals Remaining chip cleanly under the minimap (Spec 021 §4 non-respawning meal scarcity!)
            Rect mealsRect = new Rect(mapRect.x, mapRect.yMax + 6f, mapSize, 22f);
            Color mealsFill = s.FoodMealsRemaining <= 0 ? ColRed : (s.FoodMealsRemaining <= 3 ? ColOrange : ColCream);
            DrawChunkyBox(mealsRect, mealsFill, 3f, 3f, 0.96f, false);
            DrawInkLabel(mealsRect, $"MEALS {s.FoodMealsRemaining}/{s.FoodMealsMax}", _microBadgeStyle,
                s.FoodMealsRemaining <= 0 ? Color.white : ColInk);

            // --- TOP-CENTER (Contextual ONLY): Boss/StageBoss/Mastermind HP Bar, Active Shutter Bar, Brief Toast ---
            float centerTopY = 16f;
            if (_gm.Horde != null && _gm.Horde.ActiveBossIndex >= 0 &&
                _gm.Horde.ActiveBossIndex < _gm.Horde.Zombies.Length)
            {
                var boss = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex];
                float bw = Mathf.Min(380f, w - 460f);
                if (bw >= 200f)
                {
                    float bx = (w - bw) * 0.5f;
                    Color barCol = boss.IsStageBoss
                        ? new Color(0.96f, 0.16f, 0.24f)
                        : (boss.IsMastermind ? new Color(0.84f, 0.16f, 0.92f) : ColRed);
                    string bossTitle = boss.IsStageBoss
                        ? $"STAGE {_gm.CurrentStageIndex} BOSS \u2022 {boss.DisplayName.ToUpper()}"
                        : boss.DisplayName.ToUpper();
                    DrawOutlinedLabel(new Rect(bx, centerTopY - 2f, bw, 22f),
                        bossTitle, _badgeStyle, boss.IsStageBoss ? ColGold : ColGold, ColInk, 2);
                    DrawChunkyBar(new Rect(bx, centerTopY + 20f, bw, 26f),
                        boss.Hp / Mathf.Max(1f, boss.MaxHp), barCol,
                        $"{Mathf.CeilToInt(boss.Hp)} HP", _barLabelStyle);
                    centerTopY += 56f;
                }
            }

            centerTopY = DrawActiveShutterBar(w, centerTopY);
            DrawTopCenterToast(w, centerTopY);

            // --- BOTTOM-LEFT: Compact Loadout Dock (2 Weapons + 4 Items + Contextual Pickups) ---
            DrawLoadoutDock(s, h);

            // --- CONTEXTUAL WORLD TAGS, FLOATING DAMAGE/CRIT POPUPS & BOTTOM-CENTER [F] INTERACT STICKER ---
            DrawFloatingDamagePopups();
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

        private void DrawFloatingDamagePopups()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            for (int i = 0; i < MaxDamagePopups; i++)
            {
                if (!_damagePopups[i].Active) continue;
                var p = _damagePopups[i];
                Vector3 sp = cam.WorldToScreenPoint(p.WorldPos);
                if (sp.z <= 0.2f) continue;

                float gx = sp.x;
                float gy = Screen.height - sp.y;
                if (gx < -60f || gx > Screen.width + 60f || gy < -40f || gy > Screen.height + 40f) continue;

                float u = Mathf.Clamp01(p.Age / Mathf.Max(0.05f, p.Duration));
                float alpha = u < 0.65f ? 1f : Mathf.Clamp01(1f - (u - 0.65f) / 0.35f);
                Rect r = new Rect(gx - 42f, gy - 16f, 84f, 32f);
                if (p.IsCrit)
                {
                    DrawOutlinedLabel(r, p.Text, _critPopupStyle, ColGold, ColInk, 2, alpha);
                }
                else
                {
                    DrawOutlinedLabel(r, p.Text, _dmgPopupStyle, ColCream, ColInk, 1, alpha);
                }
            }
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
            // Priority 2: Heavy Steel Stage Exit Door (Call Stage Boss / Enter Next Stage!)
            else if (_gm.IsNearStageExitDoor)
            {
                if (_gm.ExitDoorState == StageExitState.Ready)
                {
                    prompt = "[F] CALL STAGE BOSS";
                    fill = ColGold;
                }
                else if (_gm.ExitDoorState == StageExitState.BossActive)
                {
                    prompt = "DEFEAT STAGE BOSS!";
                    fill = ColRed;
                }
                else if (_gm.ExitDoorState == StageExitState.Unlocked && _gm.CurrentStageIndex < 4)
                {
                    prompt = $"[F] ENTER STAGE {_gm.CurrentStageIndex + 1}";
                    fill = ColGreen;
                }
            }
            // Priority 3: Closed Glass Mall Entrance Door
            else if (_gm.Horde != null && _gm.Horde.NearestClosedDoorIndex >= 0)
            {
                prompt = "[F] BREACH";
                fill = ColRed;
            }

            if (string.IsNullOrEmpty(prompt)) return;

            float pw = Mathf.Clamp(prompt.Length * 11f + 34f, 168f, 290f);
            Rect pr = new Rect((screenW - pw) * 0.5f, screenH - 76f, pw, 38f);
            DrawChunkyBox(pr, fill, 4f, 5f);
            DrawInkLabel(pr, prompt, _pillStyle, fill == ColRed ? Color.white : ColInk);
        }

        private void DrawMinimap(Rect mapRect)
        {
            if (_gm.Mall == null) return;

            // Thick 4px #14121d ink border + hard 5px offset shadow, clean dark-ink background
            DrawChunkyBox(mapRect, new Color(0.095f, 0.090f, 0.145f, 0.96f), 4f, 5f, 1f, false);

            Rect inner = new Rect(mapRect.x + 4f, mapRect.y + 4f, mapRect.width - 8f, mapRect.height - 8f);
            float iw = inner.width;
            float ih = inner.height;
            float halfW = iw * 0.5f;
            float halfH = ih * 0.5f;
            float proxR = MinimapProximityRadius;
            float invSpan = 1f / (proxR * 2f);

            Vector3 pPos = _gm.Player != null ? _gm.Player.transform.position : Vector3.zero;
            float centerX = pPos.x;
            float centerZ = pPos.z;

            float ToX(float wx) => ((wx - centerX) * invSpan + 0.5f) * iw;
            float ToY(float wz) => (0.5f - (wz - centerZ) * invSpan) * ih;

            GUI.BeginGroup(inner);

            // 1. Clean walkable mall geometry outlines within the 72u proximity radius (NO clutter icons!)
            if (_gm.Mall.WalkableRectZones != null)
            {
                Color walkableFill = new Color(0.22f, 0.23f, 0.30f, 0.65f);
                for (int i = 0; i < _gm.Mall.WalkableRectZones.Count; i++)
                {
                    var rz = _gm.Mall.WalkableRectZones[i];
                    if (rz.xMax < centerX - proxR || rz.xMin > centerX + proxR ||
                        rz.yMax < centerZ - proxR || rz.yMin > centerZ + proxR) continue;
                    float rx0 = ToX(rz.xMin), rx1 = ToX(rz.xMax);
                    float ry0 = ToY(rz.yMax), ry1 = ToY(rz.yMin);
                    DrawRect(new Rect(rx0, ry0, Mathf.Max(2f, rx1 - rx0), Mathf.Max(2f, ry1 - ry0)), walkableFill);
                }
            }

            // Large Circular Rotundas within proximity
            if (_gm.Mall.Rotundas != null && _gm.Mall.Rotundas.Count > 0)
            {
                Color rotFill = new Color(0.27f, 0.30f, 0.38f, 0.72f);
                for (int i = 0; i < _gm.Mall.Rotundas.Count; i++)
                {
                    var rot = _gm.Mall.Rotundas[i];
                    if (Mathf.Abs(rot.Center.x - centerX) > proxR + rot.Radius ||
                        Mathf.Abs(rot.Center.z - centerZ) > proxR + rot.Radius) continue;
                    float rcx = ToX(rot.Center.x);
                    float rcy = ToY(rot.Center.z);
                    float pixR = Mathf.Max(5f, rot.Radius * invSpan * iw);
                    const int bands = 12;
                    for (int b = 0; b < bands; b++)
                    {
                        float t0 = (b / (float)bands) * 2f - 1f;
                        float t1 = ((b + 1) / (float)bands) * 2f - 1f;
                        float tm = (t0 + t1) * 0.5f;
                        float halfBandW = Mathf.Sqrt(Mathf.Max(0f, 1f - tm * tm)) * pixR;
                        float yTop = rcy + t0 * pixR;
                        float hBand = Mathf.Max(1f, (t1 - t0) * pixR + 0.4f);
                        DrawRect(new Rect(rcx - halfBandW, yTop, halfBandW * 2f, hBand), rotFill);
                    }
                }
            }

            // Crisp light-gray walkable corridor/store wall outlines within proximity
            if (_gm.Mall.Walls != null)
            {
                Color wallCol = new Color(0.76f, 0.78f, 0.85f, 0.90f);
                for (int i = 0; i < _gm.Mall.Walls.Count; i++)
                {
                    var wall = _gm.Mall.Walls[i];
                    if (!wall.BlocksAtHeight(0.5f) || wall.IsLowObstacle) continue;
                    if (wall.MaxX < centerX - proxR || wall.MinX > centerX + proxR ||
                        wall.MaxZ < centerZ - proxR || wall.MinZ > centerZ + proxR) continue;
                    float x0 = ToX(wall.MinX), x1 = ToX(wall.MaxX);
                    float y0 = ToY(wall.MaxZ), y1 = ToY(wall.MinZ);
                    DrawRect(new Rect(x0, y0, Mathf.Max(2f, x1 - x0), Mathf.Max(2f, y1 - y0)), wallCol);
                }
            }

            // 2. SIGNAL ICON #1: Item Boxes / Supply Chests & Crates ONLY (bright gold/amber chunky boxes!)
            if (_gm.Loot != null && _gm.Loot.Crates != null)
            {
                Color amberBox = new Color(1.00f, 0.72f, 0.14f, 1f);
                for (int i = 0; i < _gm.Loot.Crates.Count; i++)
                {
                    var c = _gm.Loot.Crates[i];
                    if (c.Opened) continue;
                    float dx = c.Position.x - centerX;
                    float dz = c.Position.z - centerZ;
                    if (Mathf.Abs(dx) > proxR + 2f || Mathf.Abs(dz) > proxR + 2f) continue;

                    float cx = ToX(c.Position.x);
                    float cy = ToY(c.Position.z);
                    float sz = c.IsBossCrate ? 9f : 7f;
                    DrawRect(new Rect(cx - sz * 0.5f - 1.5f, cy - sz * 0.5f - 1.5f, sz + 3f, sz + 3f), ColInk);
                    DrawRect(new Rect(cx - sz * 0.5f, cy - sz * 0.5f, sz, sz), c.IsBossCrate ? ColGold : amberBox);
                    // Subtle inner highlight glint so chests pop immediately as chunky boxes
                    DrawRect(new Rect(cx - sz * 0.35f, cy - sz * 0.35f, sz * 0.70f, 2f), ColCream);
                }
            }

            // 3. SIGNAL ICON #2: Stage Exit Door (pulsing emerald/gold marker — clamped to rim with pointer when outside 72u!)
            {
                var exitPos = _gm.Mall.StageExitDoorPos;
                float ep = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.0f);
                Color exitCol = _gm.ExitDoorState == StageExitState.BossActive
                    ? Color.Lerp(ColRed, ColOrange, ep)
                    : (_gm.ExitDoorState == StageExitState.Unlocked ? ColGreen : Color.Lerp(ColGreen, ColGold, ep));
                DrawMinimapClampedBeacon(
                    ToX(exitPos.x), ToY(exitPos.z),
                    iw, ih, 10f, exitCol, ColCream, isDiamond: false);
            }

            // 4. SIGNAL ICON #3: Boss Zombies ONLY (Stage Boss, Minibosses, Overtime Masterminds — clamped to rim when outside 72u!)
            //    STRICTLY ZERO REGULAR ZOMBIE DOTS!
            if (_gm.Horde != null && _gm.Horde.Zombies != null)
            {
                float bpulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
                Color mastermindCol = Color.Lerp(new Color(0.86f, 0.16f, 0.98f, 1f), ColRed, bpulse * 0.45f);
                Color bossCol = Color.Lerp(ColRed, new Color(1.00f, 0.42f, 0.22f, 1f), bpulse * 0.4f);

                for (int i = 0; i < HordeManager.MaxZombies; i++)
                {
                    var z = _gm.Horde.Zombies[i];
                    if (!z.Alive) continue;
                    if (!z.IsBoss && !z.IsStageBoss && !z.IsMastermind) continue;

                    Color fill = z.IsMastermind ? mastermindCol : bossCol;
                    float markerSz = z.IsStageBoss ? 11f : 9.5f;
                    DrawMinimapClampedBeacon(
                        ToX(z.Position.x), ToY(z.Position.z),
                        iw, ih, markerSz, fill, ColGold, isDiamond: true);
                }
            }

            // 5. SIGNAL ICON #4: Centered Player Directional Arrow pointing along LOOK / AIM direction!
            if (_gm.Player != null)
            {
                Vector3 lookDir = _gm.Player.AimDirection;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude < 0.001f) lookDir = _gm.Player.FacingDirection;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude < 0.001f) lookDir = Vector3.forward;
                lookDir.Normalize();

                // World +Z maps to GUI -Y (up), +X maps to GUI +X (right)
                float angleDeg = Mathf.Atan2(lookDir.x, lookDir.z) * Mathf.Rad2Deg;
                DrawMinimapPlayerArrow(halfW, halfH, angleDeg);
            }

            GUI.EndGroup();
        }

        private void DrawMinimapClampedBeacon(
            float rawX, float rawY,
            float iw, float ih,
            float size,
            Color fillCol,
            Color coreCol,
            bool isDiamond)
        {
            const float pad = 9f;
            float cx = iw * 0.5f;
            float cy = ih * 0.5f;
            float vx = rawX - cx;
            float vy = rawY - cy;
            float maxX = cx - pad;
            float maxY = cy - pad;

            bool clamped = Mathf.Abs(vx) > maxX || Mathf.Abs(vy) > maxY;
            float drawX = rawX;
            float drawY = rawY;
            if (clamped)
            {
                float scaleX = Mathf.Abs(vx) > 0.001f ? (maxX / Mathf.Abs(vx)) : 999f;
                float scaleY = Mathf.Abs(vy) > 0.001f ? (maxY / Mathf.Abs(vy)) : 999f;
                float t = Mathf.Min(scaleX, scaleY);
                drawX = cx + vx * t;
                drawY = cy + vy * t;
            }

            if (isDiamond)
            {
                Matrix4x4 prev = GUI.matrix;
                GUIUtility.RotateAroundPivot(45f, new Vector2(drawX, drawY));
                float d = size * 0.82f;
                DrawRect(new Rect(drawX - d * 0.5f - 1.5f, drawY - d * 0.5f - 1.5f, d + 3f, d + 3f), ColInk);
                DrawRect(new Rect(drawX - d * 0.5f, drawY - d * 0.5f, d, d), fillCol);
                DrawRect(new Rect(drawX - d * 0.22f, drawY - d * 0.22f, d * 0.44f, d * 0.44f), coreCol);
                GUI.matrix = prev;
            }
            else
            {
                DrawRect(new Rect(drawX - size * 0.5f - 1.5f, drawY - size * 0.5f - 1.5f, size + 3f, size + 3f), ColInk);
                DrawRect(new Rect(drawX - size * 0.5f, drawY - size * 0.5f, size, size), fillCol);
                DrawRect(new Rect(drawX - size * 0.22f, drawY - size * 0.22f, size * 0.44f, size * 0.44f), coreCol);
            }

            // Directional rim pointer chevron when clamped outside the 72u proximity radius!
            if (clamped && (vx * vx + vy * vy) > 0.01f)
            {
                float len = Mathf.Sqrt(vx * vx + vy * vy);
                float nx = vx / len;
                float ny = vy / len;
                float tipX = drawX + nx * (size * 0.55f + 2.5f);
                float tipY = drawY + ny * (size * 0.55f + 2.5f);
                float ptrAngle = Mathf.Atan2(nx, -ny) * Mathf.Rad2Deg;
                Matrix4x4 prev = GUI.matrix;
                GUIUtility.RotateAroundPivot(ptrAngle, new Vector2(tipX, tipY));
                DrawRect(new Rect(tipX - 3.5f, tipY - 3.5f, 7f, 7f), ColInk);
                DrawRect(new Rect(tipX - 2.2f, tipY - 2.2f, 4.4f, 4.4f), fillCol);
                GUI.matrix = prev;
            }
        }

        private void DrawMinimapPlayerArrow(float cx, float cy, float angleDeg)
        {
            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, new Vector2(cx, cy));

            // Crisp comic-ink directional chevron pointing UP (-Y in local rotated space)
            DrawRect(new Rect(cx - 6.5f, cy - 1.5f, 13f, 7.5f), ColInk);
            DrawRect(new Rect(cx - 4.5f, cy - 5.5f, 9f, 6.5f), ColInk);
            DrawRect(new Rect(cx - 2.5f, cy - 8.5f, 5f, 4.5f), ColInk);

            DrawRect(new Rect(cx - 4.5f, cy - 0.2f, 9f, 4.4f), Color.white);
            DrawRect(new Rect(cx - 3.0f, cy - 3.8f, 6f, 4.5f), Color.white);
            DrawRect(new Rect(cx - 1.5f, cy - 6.8f, 3f, 3.6f), ColGold);

            GUI.matrix = prev;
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

            // Clean Spec 023 Control Mode Badge (Mouse-Steer Only, ZERO crosshair, 180-deg Auto-Fire!)
            float togY = by + 186f;
            Rect modePill = new Rect(bx + pad, togY, innerW, 36f);
            DrawChunkyBox(modePill, ColCyan, 3f, 3f);
            DrawInkLabel(modePill, "MOUSE-STEER CAMERA  \u2022  180\u00B0 AUTO-FIRE  \u2022  ZERO CROSSHAIR", _btnSmallStyle, ColInk);

            // Tiny 2-line keybind cheat-sheet (moved here OFF the HUD!)
            Rect keyBox = new Rect(bx + pad, by + 238f, innerW, 80f);
            DrawChunkyBox(keyBox, ColSocket, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(keyBox.x + 8f, keyBox.y + 8f, keyBox.width - 16f, 64f),
                "Mouse Steer Look  \u2022  WASD / LS Move  \u2022  Auto-Fire Front 180\u00B0  \u2022  Hold LMB/RT Shoot Ahead\n" +
                "Space Hop  \u2022  Shift Slide  \u2022  [F] Segway / Doors / Stage Exit  \u2022  [Esc] Pause",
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
            int bucksEarned = s != null ? s.MallBucksEarned : 0;

            float boxW = Mathf.Min(520f, w - 36f);
            float boxH = 320f;
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            DrawChunkyBox(new Rect(bx, by, boxW, boxH), ColCream, 4f, 7f);
            DrawRect(new Rect(bx + 4f, by + 4f, boxW - 8f, 12f), ColRed);
            DrawRect(new Rect(bx + 4f, by + 16f, boxW - 8f, 3f), ColInk);

            DrawOutlinedLabel(new Rect(bx, by + 24f, boxW, 50f), "OVERRUN!", _headerStyle, ColRed, ColInk, 3);

            // 4 chunky stat tiles (Time, Kills, Level, Mall Bucks)
            float pad = 22f;
            float tileGap = 10f;
            float tileW = (boxW - pad * 2f - tileGap * 3f) * 0.25f;
            float tileY = by + 94f;
            float tileH = 114f;

            DrawStatTile(new Rect(bx + pad, tileY, tileW, tileH), "TIME", $"{mins:00}:{secs:00}", ColCyan);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap), tileY, tileW, tileH), "KILLS", $"{kills}", ColRed);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 2f, tileY, tileW, tileH), "LEVEL", $"LV {level}", ColGreen);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 3f, tileY, tileW, tileH), "BUCKS", $"+${bucksEarned}", ColBucks);

            // AGAIN! / LOBBY buttons
            float btnW = (boxW - pad * 2f - 14f) * 0.5f;
            float btnY = by + boxH - 72f;
            if (DrawChunkyButton(new Rect(bx + pad, btnY, btnW, 48f), "AGAIN!", ColGold, ColInk, _btnBigStyle))
            {
                _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + btnW + 14f, btnY, btnW, 48f), "LOBBY", ColCreamWarm, ColInk, _btnBigStyle))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        // =====================================================================
        // 5B. VICTORY / SHIFT COMPLETE MODAL (Stage 4 Cleared — Spec 021)
        // =====================================================================
        private void DrawVictory()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), new Color(0.04f, 0.14f, 0.08f, 0.80f));

            var s = _gm.Stats;
            float totalTime = s != null ? Mathf.Max(s.TotalRunElapsedTime, s.ElapsedTime) : 0f;
            int mins = Mathf.FloorToInt(totalTime / 60f);
            int secs = Mathf.FloorToInt(totalTime % 60f);
            int kills = s != null ? s.Kills : 0;
            int bucksEarned = s != null ? s.MallBucksEarned : 0;
            int shiftTier = _gm.Meta != null ? _gm.Meta.ShiftTier : 1;

            float boxW = Mathf.Min(560f, w - 36f);
            float boxH = 368f;
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            DrawChunkyBox(new Rect(bx, by, boxW, boxH), ColCream, 4f, 8f);
            DrawRect(new Rect(bx + 4f, by + 4f, boxW - 8f, 14f), ColGreen);
            DrawRect(new Rect(bx + 4f, by + 18f, boxW - 8f, 3f), ColInk);

            DrawOutlinedLabel(new Rect(bx, by + 26f, boxW, 48f), "SHIFT COMPLETE!", _headerStyle, ColGold, ColInk, 3);

            // Shift Tier Unlock Celebration Pill
            float tierW = Mathf.Min(360f, boxW - 44f);
            Rect tierR = new Rect(bx + (boxW - tierW) * 0.5f, by + 80f, tierW, 30f);
            DrawChunkyBox(tierR, _gm.UnlockedNewShiftTierThisRun ? ColGold : ColCyan, 3f, 3f);
            string tierTxt = _gm.UnlockedNewShiftTierThisRun
                ? $"SHIFT TIER {shiftTier} UNLOCKED!  +${_gm.VictoryPayoutBucks} BONUS"
                : $"ALL 4 MALL BIOMES CLEARED  \u2022  SHIFT TIER {shiftTier}";
            DrawInkLabel(tierR, tierTxt, _badgeStyle, ColInk);

            // 4 chunky stat tiles (Total Time, Kills, Stages, Total Mall Bucks)
            float pad = 22f;
            float tileGap = 10f;
            float tileW = (boxW - pad * 2f - tileGap * 3f) * 0.25f;
            float tileY = by + 126f;
            float tileH = 114f;

            DrawStatTile(new Rect(bx + pad, tileY, tileW, tileH), "TIME", $"{mins:00}:{secs:00}", ColCyan);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap), tileY, tileW, tileH), "KILLS", $"{kills}", ColRed);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 2f, tileY, tileW, tileH), "STAGES", "4/4", ColGreen);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 3f, tileY, tileW, tileH), "BUCKS", $"+${bucksEarned}", ColBucks);

            // NEW RUN! / LOBBY buttons
            float btnW = (boxW - pad * 2f - 14f) * 0.5f;
            float btnY = by + boxH - 74f;
            if (DrawChunkyButton(new Rect(bx + pad, btnY, btnW, 50f), "NEW RUN!", ColGreen, ColInk, _btnBigStyle))
            {
                _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + btnW + 14f, btnY, btnW, 50f), "LOBBY", ColGold, ColInk, _btnBigStyle))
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
