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
        private static readonly Color ColPurple     = new Color(0.753f, 0.518f, 0.988f, 1f); // #c084fc (Nice rarity)
        private static readonly Color ColInk        = new Color(0.078f, 0.071f, 0.114f, 1f); // #14121d
        private static readonly Color ColSocket     = new Color(0.153f, 0.137f, 0.220f, 1f); // dark ink socket
        private static readonly Color ColBackdrop   = new Color(0.078f, 0.071f, 0.114f, 0.74f);
        private static readonly Color ColOverDim    = new Color(0.180f, 0.043f, 0.071f, 0.80f);
        private static readonly Color ColBucks      = new Color(0.240f, 0.820f, 0.440f, 1f); // Mall Bucks bill green
        private static readonly Color ColGhostGold  = new Color(1.000f, 0.945f, 0.620f, 1f); // Trailing damage-drain ghost bar
        private static readonly Color ColCorkWood   = new Color(0.420f, 0.255f, 0.130f, 1f); // Evidence Board cork frame

        public static GameHUD Instance { get; private set; }

        private const float AllDoorsBannerDuration = 3.6f;
        public const float BossIntroStripDuration = 1.6f;

        // Spec 022: Larger, Closer-Proximity, Signal-Only Minimap constants
        public const float MinimapSizePx = 172f;
        public const float MinimapProximityRadius = 72f;
        public const bool MinimapShowsRegularZombies = false;

        private GameManager _gm;
        private Texture2D _whiteTex;
        private bool _allDoorsBannerTriggered;
        private float _allDoorsBannerTimer;
        private int _codexTab = 0; // 0 = HackJob Codex, 1 = Weapon Mastery, 2 = Shift Checklist, 3 = Run Log
        private Vector2 _runLogScroll;
        private bool _confirmResetSave = false;
        private readonly Dictionary<CharacterId, Texture2D> _portraitCache = new Dictionary<CharacterId, Texture2D>();

        // Spec 034: 1.6s Non-Blocking Tilted Comic Stage Boss Intro Strip
        private float _bossIntroTimer;
        private int _bossIntroStageIndex = 1;
        private string _bossIntroName = "";
        private string _bossIntroTagline = "";

        public bool IsBossIntroVisible => _bossIntroTimer > 0f;
        public int BossIntroStageIndex => _bossIntroStageIndex;
        public string BossIntroName => _bossIntroName;
        public string BossIntroTagline => _bossIntroTagline;

        // Wave C Animated Vitals, Ghost Bars & Run Summary State (Spec 028)
        private float _hpGhostPct = 1f;
        private float _hpGhostHoldTimer;
        private float _lastHpPct = 1f;
        private float _p2HpGhostPct = 1f;
        private float _p2HpGhostHoldTimer;
        private float _lastP2HpPct = 1f;
        private float _bossGhostPct = 1f;
        private float _bossGhostHoldTimer;
        private int _trackedBossIndex = -1;
        private string _trackedBossName = "";
        private float _xpFlashTimer;
        private float _lvPopTimer;
        private float _lastTrackedXp;
        private int _lastTrackedLevel = 1;
        private float _runSummaryTimer;
        private GameState _lastObservedState = GameState.CharacterSelect;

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
            public bool IsHighGround;
            public float Age;
            public float Duration;
        }

        private const int MaxDamagePopups = 48;
        private readonly DamagePopup[] _damagePopups = new DamagePopup[MaxDamagePopups];
        private int _damagePopupCursor;
        private HordeManager _subscribedHorde;
        private GUIStyle _dmgPopupStyle;
        private GUIStyle _critPopupStyle;

        private string GetGlyph(string action)
        {
            return _gm != null ? _gm.GetActionGlyph(action) : ControlInput.GetActionGlyph(action);
        }

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (_subscribedHorde != null)
            {
                _subscribedHorde.OnDamageDealtTagged -= HandleDamageDealtTagged;
                _subscribedHorde.OnStageBossSpawned -= ShowBossIntroStrip;
                _subscribedHorde = null;
            }
            if (_whiteTex != null)
            {
                Destroy(_whiteTex);
                _whiteTex = null;
            }
        }

        /// <summary>
        /// Displays a punchy 1.6s non-blocking tilted comic title strip for a Stage Boss arrival (Spec 034).
        /// Strictly rendered below modals and never uses banned copy.
        /// </summary>
        public void ShowBossIntroStrip(int stageIndex, string bossName, string tagline)
        {
            _bossIntroStageIndex = Mathf.Clamp(stageIndex, 1, 4);
            ZombieController.GetStageBossIdentity(_bossIntroStageIndex, out string fallbackName, out string fallbackTag);
            _bossIntroName = string.IsNullOrWhiteSpace(bossName) ? fallbackName : bossName.Trim().ToUpperInvariant();
            _bossIntroTagline = string.IsNullOrWhiteSpace(tagline) ? fallbackTag : tagline.Trim().ToUpperInvariant();
            _bossIntroTimer = BossIntroStripDuration;
        }

        public void Initialize(GameManager gm)
        {
            Instance = this;
            if (_subscribedHorde != null)
            {
                _subscribedHorde.OnDamageDealtTagged -= HandleDamageDealtTagged;
                _subscribedHorde.OnStageBossSpawned -= ShowBossIntroStrip;
                _subscribedHorde = null;
            }
            _gm = gm;
            _allDoorsBannerTriggered = false;
            _allDoorsBannerTimer = 0f;
            _bossIntroTimer = 0f;
            _bossIntroStageIndex = 1;
            _bossIntroName = "";
            _bossIntroTagline = "";
            _codexTab = 0;
            _runLogScroll = Vector2.zero;
            _confirmResetSave = false;
            _hpGhostPct = 1f;
            _hpGhostHoldTimer = 0f;
            _lastHpPct = 1f;
            _p2HpGhostPct = 1f;
            _p2HpGhostHoldTimer = 0f;
            _lastP2HpPct = 1f;
            _bossGhostPct = 1f;
            _bossGhostHoldTimer = 0f;
            _trackedBossIndex = -1;
            _trackedBossName = "";
            _xpFlashTimer = 0f;
            _lvPopTimer = 0f;
            _lastTrackedXp = 0f;
            _lastTrackedLevel = 1;
            _runSummaryTimer = 0f;
            _lastObservedState = GameState.CharacterSelect;
            _portraitCache.Clear();
            for (int i = 0; i < MaxDamagePopups; i++) _damagePopups[i].Active = false;
            _damagePopupCursor = 0;
            if (_gm != null && _gm.Horde != null)
            {
                _subscribedHorde = _gm.Horde;
                _subscribedHorde.OnDamageDealtTagged += HandleDamageDealtTagged;
                _subscribedHorde.OnStageBossSpawned += ShowBossIntroStrip;
            }
            EnsureWhiteTex();
            PreloadCharacterPortraits();
        }

        private void HandleDamageDealtTagged(Vector3 worldPos, float dmg, bool isCrit, bool isHighGround)
        {
            if (_gm != null && _gm.Meta != null && !_gm.Meta.ShowDamageNumbers) return;
            if (dmg < 0.5f) return;
            int idx = _damagePopupCursor++ % MaxDamagePopups;
            int rounded = Mathf.Max(1, Mathf.RoundToInt(dmg));
            string label = isHighGround
                ? (isCrit ? $"\u25B2 {rounded}!" : $"\u25B2 {rounded}")
                : (isCrit ? $"{rounded}!" : rounded.ToString());
            _damagePopups[idx] = new DamagePopup
            {
                Active = true,
                WorldPos = worldPos + new Vector3(UnityEngine.Random.Range(-0.35f, 0.35f), UnityEngine.Random.Range(0f, 0.25f), UnityEngine.Random.Range(-0.35f, 0.35f)),
                Velocity = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), (isCrit || isHighGround) ? 2.45f : 1.75f, UnityEngine.Random.Range(-0.6f, 0.6f)),
                Text = label,
                IsCrit = isCrit,
                IsHighGround = isHighGround,
                Age = 0f,
                Duration = (isCrit || isHighGround) ? 0.78f : 0.55f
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
                    case CharacterId.OfficerPaul:   path = "Portraits/officer_paul"; break;
                    case CharacterId.JanitorLou:    path = "Portraits/janitor_lou"; break;
                    case CharacterId.NyxGoth:       path = "Portraits/nyx_goth"; break;
                    case CharacterId.BoomerBob:     path = "Portraits/boomer_bob"; break;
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
                if (_subscribedHorde != null)
                {
                    _subscribedHorde.OnDamageDealtTagged -= HandleDamageDealtTagged;
                    _subscribedHorde.OnStageBossSpawned -= ShowBossIntroStrip;
                }
                _subscribedHorde = _gm.Horde;
                _subscribedHorde.OnDamageDealtTagged += HandleDamageDealtTagged;
                _subscribedHorde.OnStageBossSpawned += ShowBossIntroStrip;
            }

            float dt = Time.deltaTime;
            float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

            if (_bossIntroTimer > 0f)
            {
                _bossIntroTimer = Mathf.Max(0f, _bossIntroTimer - udt);
            }

            // Detect state transitions for End-of-Run roll-up & vital resets
            if (_gm.State != _lastObservedState)
            {
                if (_gm.State == GameState.GameOver || _gm.State == GameState.Victory)
                {
                    _runSummaryTimer = 0f;
                }
                else if (_gm.State == GameState.Playing &&
                         (_lastObservedState == GameState.CharacterSelect ||
                          _lastObservedState == GameState.GameOver ||
                          _lastObservedState == GameState.Victory))
                {
                    _hpGhostPct = 1f;
                    _lastHpPct = 1f;
                    _hpGhostHoldTimer = 0f;
                    _bossGhostPct = 1f;
                    _trackedBossIndex = -1;
                    _trackedBossName = "";
                    _lastTrackedLevel = _gm.Stats != null ? _gm.Stats.Level : 1;
                    _lastTrackedXp = _gm.Stats != null ? _gm.Stats.CurrentXp : 0f;
                }
                _lastObservedState = _gm.State;
            }

            if (_gm.State == GameState.GameOver || _gm.State == GameState.Victory)
            {
                _runSummaryTimer += udt;
            }

            if (_xpFlashTimer > 0f) _xpFlashTimer = Mathf.Max(0f, _xpFlashTimer - udt);
            if (_lvPopTimer > 0f) _lvPopTimer = Mathf.Max(0f, _lvPopTimer - udt);

            // Smooth trailing white-gold damage-drain ghost bars + XP shimmer / LV elastic pop
            if (_gm.Stats != null && _gm.State != GameState.CharacterSelect)
            {
                float hpPct = Mathf.Clamp01(_gm.Stats.CurrentHp / Mathf.Max(1f, _gm.Stats.MaxHp));
                if (hpPct < _lastHpPct - 0.005f)
                {
                    _hpGhostHoldTimer = 0.22f;
                }
                if (hpPct >= _hpGhostPct)
                {
                    _hpGhostPct = hpPct;
                }
                else if (_hpGhostHoldTimer > 0f)
                {
                    _hpGhostHoldTimer = Mathf.Max(0f, _hpGhostHoldTimer - udt);
                }
                else
                {
                    _hpGhostPct = Mathf.MoveTowards(_hpGhostPct, hpPct, udt * 0.58f);
                }
                _lastHpPct = hpPct;

                if (_gm.Stats.Level > _lastTrackedLevel)
                {
                    _lvPopTimer = 0.65f;
                    _xpFlashTimer = 0.52f;
                }
                else if (_gm.Stats.CurrentXp > _lastTrackedXp + 0.05f)
                {
                    _xpFlashTimer = 0.42f;
                }
                _lastTrackedLevel = _gm.Stats.Level;
                _lastTrackedXp = _gm.Stats.CurrentXp;

                if (_gm.CoopEnabled && _gm.CoopPartner != null && _gm.CoopPartner.IsActive)
                {
                    float p2Pct = Mathf.Clamp01(_gm.CoopPartner.CurrentHp / Mathf.Max(1f, _gm.CoopPartner.MaxHp));
                    if (p2Pct < _lastP2HpPct - 0.005f) _p2HpGhostHoldTimer = 0.22f;
                    if (p2Pct >= _p2HpGhostPct) _p2HpGhostPct = p2Pct;
                    else if (_p2HpGhostHoldTimer > 0f) _p2HpGhostHoldTimer = Mathf.Max(0f, _p2HpGhostHoldTimer - udt);
                    else _p2HpGhostPct = Mathf.MoveTowards(_p2HpGhostPct, p2Pct, udt * 0.58f);
                    _lastP2HpPct = p2Pct;
                }
                else
                {
                    _p2HpGhostPct = 1f;
                    _lastP2HpPct = 1f;
                    _p2HpGhostHoldTimer = 0f;
                }
            }

            // Boss HP trailing damage-drain ghost bar
            if (_gm.Horde != null && _gm.Horde.ActiveBossIndex >= 0 &&
                _gm.Horde.ActiveBossIndex < _gm.Horde.Zombies.Length)
            {
                var boss = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex];
                float bossPct = Mathf.Clamp01(boss.Hp / Mathf.Max(1f, boss.MaxHp));
                string bName = boss.DisplayName ?? "";
                if (_gm.Horde.ActiveBossIndex != _trackedBossIndex || bName != _trackedBossName)
                {
                    _trackedBossIndex = _gm.Horde.ActiveBossIndex;
                    _trackedBossName = bName;
                    _bossGhostPct = bossPct;
                    _bossGhostHoldTimer = 0f;
                }
                else if (bossPct < _bossGhostPct - 0.003f)
                {
                    if (_bossGhostHoldTimer <= 0f) _bossGhostHoldTimer = 0.16f;
                    else _bossGhostHoldTimer = Mathf.Max(0f, _bossGhostHoldTimer - udt);
                    if (_bossGhostHoldTimer <= 0f)
                    {
                        _bossGhostPct = Mathf.MoveTowards(_bossGhostPct, bossPct, udt * 0.52f);
                    }
                }
                else
                {
                    _bossGhostPct = bossPct;
                    _bossGhostHoldTimer = 0f;
                }
            }
            else
            {
                _trackedBossIndex = -1;
                _trackedBossName = "";
                _bossGhostPct = 1f;
                _bossGhostHoldTimer = 0f;
            }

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
        // 1. WALKABLE MALL SECURITY ROOM LOBBY + STATION OVERLAYS (Spec 019 + Spec 025 RC v1.0)
        // =====================================================================
        private void DrawCharacterSelect()
        {
            float w = Screen.width, h = Screen.height;
            LobbyStationKind modal = _gm.ActiveLobbyModal;
            bool settingsOpen = _gm.SettingsModalOpen;

            // Floating world-space station markers over the 3D Control Room when walking freely
            if (modal == LobbyStationKind.None && !settingsOpen)
            {
                DrawLobbyWorldStationMarkers();
            }

            // Always-visible sleek top Control Room bar (no giant blocking curtain on boot!)
            DrawLobbyTopBar(w);

            // Compact Daily Shift Personal Best pill right under the top bar when Daily Shift is armed
            if (_gm.DailyShiftActive && modal == LobbyStationKind.None && !settingsOpen)
            {
                string today = MetaProgression.GetTodayUtcDateKey();
                string bestTxt;
                if (_gm.Meta != null && _gm.Meta.HasDailyBestForToday())
                {
                    int bMins = Mathf.FloorToInt(_gm.Meta.DailyBestTimeSec / 60f);
                    int bSecs = Mathf.FloorToInt(_gm.Meta.DailyBestTimeSec % 60f);
                    bestTxt = $"DAILY SHIFT {today}  \u2022  BEST: STG {_gm.Meta.DailyBestStage}/4  \u2022  {bMins:00}:{bSecs:00}  \u2022  \u2620 {_gm.Meta.DailyBestKills}  \u2022  SCORE {_gm.Meta.DailyBestScore}";
                }
                else
                {
                    bestTxt = $"DAILY SHIFT {today}  \u2022  FIXED SEED #{MetaProgression.GetTodayUtcSeed()}  \u2022  NO PERSONAL BEST YET";
                }
                float dw = Mathf.Clamp(bestTxt.Length * 7.4f + 28f, 340f, Mathf.Max(360f, w - 40f));
                Rect dr = new Rect((w - dw) * 0.5f, 62f, dw, 26f);
                DrawChunkyBox(dr, ColOrange, 3f, 3f, 0.96f, false);
                DrawInkLabel(dr, bestTxt, _microBadgeStyle, ColInk);
            }

            // Brief status toast (e.g., Storefront upgraded / Survivor unlocked / Daily toggled)
            if (_gm.LobbyStatusToastTimer > 0f && !string.IsNullOrEmpty(_gm.LobbyStatusToast))
            {
                float alpha = Mathf.Clamp01(_gm.LobbyStatusToastTimer / 0.4f);
                float tw = Mathf.Clamp(_gm.LobbyStatusToast.Length * 9.2f + 36f, 220f, Mathf.Max(240f, w - 120f));
                float toastY = _gm.DailyShiftActive && modal == LobbyStationKind.None && !settingsOpen ? 94f : 68f;
                Rect tr = new Rect((w - tw) * 0.5f, toastY, tw, 34f);
                DrawChunkyFramedBox(tr, ColCream, ColGold, 4f, 3f, 4f, alpha);
                DrawInkLabel(tr, _gm.LobbyStatusToast, _badgeStyle, WithAlpha(ColInk, alpha));
            }

            if (settingsOpen)
            {
                DrawSettingsModal(w, h);
                return;
            }

            // Station Overlays (Lockers = 8 SURVIVORS, Upgrades = 8 STOREFRONTS, Codex = 4-TAB EVIDENCE BOARD, CCTV = LIVE 4-CAM MONITOR)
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
            else if (modal == LobbyStationKind.CctvMonitors)
            {
                DrawLobbyCctvModal(w, h);
            }
            else
            {
                DrawLobbyWalkPromptBar(w, h);
            }
        }

        private void DrawLobbyTopBar(float w)
        {
            const float padX = 14f;
            const float topY = 12f;
            const float barH = 42f;

            // Top-left: Selected Survivor mini-portrait badge + selectable Shift Tier (< T1 >)
            var curChar = _gm.Database != null ? _gm.Database.GetCharacter(_gm.SelectedCharacter) : null;
            int shiftTier = _gm.Meta != null ? _gm.Meta.SelectedShiftTier : 1;
            int maxTier = _gm.Meta != null ? _gm.Meta.MaxUnlockedShiftTier : 1;
            float leftW = 190f;
            Rect charBadge = new Rect(padX, topY, leftW, barH);
            DrawChunkyBox(charBadge, ColCream, 4f, 4f);
            Texture2D curPort = GetCharacterPortrait(curChar);
            Rect thumbR = new Rect(charBadge.x + 6f, charBadge.y + 5f, 32f, 32f);
            DrawChunkyBox(thumbR, ColSocket, 2f, 0f, 1f, false);
            if (curPort != null)
            {
                GUI.DrawTexture(new Rect(thumbR.x + 2f, thumbR.y + 2f, thumbR.width - 4f, thumbR.height - 4f), curPort, ScaleMode.ScaleAndCrop);
            }
            DrawInkLabel(new Rect(thumbR.xMax + 5f, charBadge.y + 4f, leftW - 48f, 18f),
                curChar != null ? curChar.displayName.ToUpper() : "SURVIVOR", _badgeStyle, ColInk);
            DrawInkLabel(new Rect(thumbR.xMax + 5f, charBadge.y + 21f, leftW - 48f, 16f),
                $"TIER {shiftTier}/{maxTier} (+{(shiftTier - 1) * 30}%$)", _microBadgeStyle, new Color(0.28f, 0.25f, 0.36f));
            if (GUI.Button(charBadge, GUIContent.none, _invisibleBtnStyle))
            {
                _gm.OpenLobbyModal(_gm.ActiveLobbyModal == LobbyStationKind.Lockers ? LobbyStationKind.None : LobbyStationKind.Lockers);
            }

            // Inline Shift Tier Ascension steppers cleanly tucked right beside the survivor badge
            float tierX = charBadge.xMax + 6f;
            if (DrawChunkyButton(new Rect(tierX, topY + 4f, 24f, barH - 8f), "-",
                shiftTier > 1 ? ColGold : new Color(0.72f, 0.70f, 0.68f), ColInk, _btnSmallStyle, false, 2f, 3f))
            {
                if (shiftTier > 1) _gm.SetShiftTier(shiftTier - 1);
            }
            if (DrawChunkyButton(new Rect(tierX + 26f, topY + 4f, 24f, barH - 8f), "+",
                shiftTier < maxTier ? ColGold : new Color(0.72f, 0.70f, 0.68f), ColInk, _btnSmallStyle, false, 2f, 3f))
            {
                if (shiftTier < maxTier) _gm.SetShiftTier(shiftTier + 1);
                else _gm.ShowLobbyStatusToast("BEAT STAGE 4 TO UNLOCK NEXT SHIFT TIER!");
            }
            float leftEnd = tierX + 54f;

            // Top-right: Mall Bucks Wallet Sticker (tilted comic bill sticker that flashes on earn/spend!) + Daily Shift + Seed
            int bucks = _gm.Meta != null ? _gm.Meta.MallBucks : 0;
            float bucksW = 122f;
            Rect bucksR = new Rect(w - padX - bucksW, topY, bucksW, barH);
            float walletFlash01 = Mathf.Clamp01(_gm.WalletFlashTimer / 0.85f);
            Color walletFill = ColBucks;
            if (walletFlash01 > 0.01f)
            {
                Color pulseTarget = _gm.WalletFlashWasSpend ? ColOrange : ColGold;
                walletFill = Color.Lerp(ColBucks, pulseTarget, Mathf.Sin(walletFlash01 * Mathf.PI) * 0.85f);
            }
            Matrix4x4 prevWalletMat = GUI.matrix;
            float walletScale = 1f + Mathf.Sin(walletFlash01 * Mathf.PI) * 0.11f;
            Vector2 walletPivot = bucksR.center;
            GUIUtility.RotateAroundPivot(-1.5f, walletPivot);
            GUIUtility.ScaleAroundPivot(new Vector2(walletScale, walletScale), walletPivot);
            if (walletFlash01 > 0.01f)
            {
                Color glowCol = _gm.WalletFlashWasSpend ? ColOrange : ColGold;
                DrawRect(new Rect(bucksR.x - 4f, bucksR.y - 4f, bucksR.width + 8f, bucksR.height + 8f),
                    WithAlpha(glowCol, walletFlash01 * 0.55f));
            }
            DrawChunkyBox(bucksR, walletFill, 4f, 6f, 1f, true, true, new Color(0.078f, 0.071f, 0.114f, 0.14f));
            DrawOutlinedLabel(bucksR, $"\uD83D\uDCB5 ${bucks}", _pillStyle, ColCream, ColInk, 2);
            GUI.matrix = prevWalletMat;
            if (walletFlash01 > 0.05f && _gm.WalletFlashDelta != 0)
            {
                float rise = (1f - walletFlash01) * 14f;
                string dStr = _gm.WalletFlashDelta > 0 ? $"+${_gm.WalletFlashDelta}" : $"-${Mathf.Abs(_gm.WalletFlashDelta)}";
                DrawOutlinedLabel(new Rect(bucksR.x, bucksR.yMax + 2f + rise, bucksR.width, 20f),
                    dStr, _badgeStyle, _gm.WalletFlashWasSpend ? ColOrange : ColGold, ColInk, 2, walletFlash01);
            }

            float dailyW = 84f;
            Rect dailyR = new Rect(bucksR.x - 6f - dailyW, topY + 2f, dailyW, barH - 4f);
            if (DrawChunkyButton(dailyR, _gm.DailyShiftActive ? "DAILY: ON" : "DAILY",
                _gm.DailyShiftActive ? ColOrange : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
            {
                _gm.ToggleDailyShift(!_gm.DailyShiftActive);
            }

            float coopW = 104f;
            Rect coopR = new Rect(dailyR.x - 6f - coopW, topY + 2f, coopW, barH - 4f);
            if (DrawChunkyButton(coopR, _gm.CoopEnabled ? "2P CO-OP: ON" : "2P CO-OP: OFF",
                _gm.CoopEnabled ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
            {
                _gm.SetCoopEnabled(!_gm.CoopEnabled, showToast: true);
            }

            float seedW = 78f;
            Rect seedR = new Rect(coopR.x - 6f - seedW, topY + 2f, seedW, barH - 4f);
            if (DrawChunkyButton(seedR, $"#{_gm.MallSeed}", ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
            {
                _gm.RerollMallSeed();
            }

            // Center: Compact clickable station tabs (SURVIVORS | SHOPS | CODEX | CCTV | SETTINGS | PATROL!)
            float availCenter = seedR.x - leftEnd - 12f;
            float patrolW = Mathf.Clamp(82f, 68f, 90f);
            float gap = 4f;
            float tabW = Mathf.Clamp((availCenter - patrolW - gap * 5f - 8f) / 5f, 54f, 84f);
            float totalTabsW = tabW * 5f + patrolW + gap * 5f;
            float tabsX = leftEnd + Mathf.Max(4f, (availCenter - totalTabsW) * 0.5f);
            if (totalTabsW <= availCenter + 12f)
            {
                LobbyStationKind cur = _gm.ActiveLobbyModal;
                if (DrawChunkyButton(new Rect(tabsX, topY + 2f, tabW, barH - 4f), "SURVIVORS",
                    cur == LobbyStationKind.Lockers ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.Lockers ? LobbyStationKind.None : LobbyStationKind.Lockers);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap), topY + 2f, tabW, barH - 4f), "SHOPS",
                    cur == LobbyStationKind.Upgrades ? ColGold : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.Upgrades ? LobbyStationKind.None : LobbyStationKind.Upgrades);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap) * 2f, topY + 2f, tabW, barH - 4f), "CODEX",
                    cur == LobbyStationKind.Codex ? ColOrange : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.Codex ? LobbyStationKind.None : LobbyStationKind.Codex);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap) * 3f, topY + 2f, tabW, barH - 4f), "CCTV",
                    cur == LobbyStationKind.CctvMonitors ? ColGreen : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
                {
                    _gm.OpenLobbyModal(cur == LobbyStationKind.CctvMonitors ? LobbyStationKind.None : LobbyStationKind.CctvMonitors);
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap) * 4f, topY + 2f, tabW, barH - 4f), "SETTINGS",
                    _gm.SettingsModalOpen ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 3f, 4f))
                {
                    if (_gm.SettingsModalOpen) _gm.CloseSettingsModal();
                    else { _confirmResetSave = false; _gm.OpenSettingsModal(); }
                }
                if (DrawChunkyButton(new Rect(tabsX + (tabW + gap) * 5f, topY + 1f, patrolW, barH - 2f), "PATROL!",
                    ColGreen, ColInk, _btnSmallStyle, false, 4f, 4f))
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

            DrawSingleLobbyMarker(cam, LobbyStationKind.Lockers, "SURVIVORS", ColCyan);
            DrawSingleLobbyMarker(cam, LobbyStationKind.Upgrades, "MALL UPGRADES", ColGold);
            DrawSingleLobbyMarker(cam, LobbyStationKind.Codex, "CODEX & LOG", ColOrange);
            DrawSingleLobbyMarker(cam, LobbyStationKind.CctvMonitors, "CCTV MONITORS", ColGreen);
            DrawSingleLobbyMarker(cam, LobbyStationKind.PatrolDoor, "ENTER MALL \u2192", ColGreen);

            if (_gm.CoopEnabled && _gm.Lobby.CoopPreviewEnabled)
            {
                Vector3 sp = cam.WorldToScreenPoint(_gm.Lobby.GetP2BadgeWorldPosition());
                if (sp.z > 0.1f)
                {
                    float gx = sp.x;
                    float gy = Screen.height - sp.y;
                    Rect p2R = new Rect(gx - 42f, gy - 11f, 84f, 22f);
                    DrawChunkyBox(p2R, ColCyan, 3f, 3f, 0.98f, false);
                    DrawInkLabel(p2R, "P2 READY!", _microBadgeStyle, ColInk);
                }
            }
        }

        private void DrawSingleLobbyMarker(Camera cam, LobbyStationKind kind, string label, Color accent)
        {
            Vector3 sp = cam.WorldToScreenPoint(_gm.Lobby.GetStationWorldPosition(kind));
            if (sp.z <= 0.1f) return;

            float gx = sp.x;
            float gy = Screen.height - sp.y;
            if (gx < 40f || gx > Screen.width - 40f || gy < 66f || gy > Screen.height - 64f) return;

            bool near = _gm.Lobby.NearestStation == kind;
            float pw = Mathf.Clamp(label.Length * 8.2f + 22f, 76f, 148f);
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
            string fGlyph = GetGlyph("interact");
            if (_gm.Lobby != null && _gm.Lobby.NearestStation != LobbyStationKind.None)
            {
                LobbyStationKind kind = _gm.Lobby.NearestStation;
                string actionLabel = !string.IsNullOrEmpty(_gm.Lobby.NearestStationActionName)
                    ? _gm.Lobby.NearestStationActionName
                    : kind.ToString().ToUpperInvariant();
                string prompt = $"{fGlyph} {actionLabel}";
                Color fill = (kind == LobbyStationKind.PatrolDoor || kind == LobbyStationKind.CctvMonitors) ? ColGreen
                    : (kind == LobbyStationKind.Lockers ? ColCyan
                    : (kind == LobbyStationKind.Upgrades ? ColGold : ColOrange));

                float pw = Mathf.Clamp(prompt.Length * 11f + 42f, 178f, 286f);
                Rect pr = new Rect((w - pw) * 0.5f, h - 78f, pw, 44f);
                if (DrawChunkyButton(pr, prompt, fill, ColInk, _pillStyle, false, 4f, 5f))
                {
                    _gm.OpenLobbyModal(kind);
                }
            }
            else
            {
                string moveGlyph = GetGlyph("move");
                string coopGlyph = GetGlyph("coop");
                string musicGlyph = GetGlyph("music");
                string hint = $"{moveGlyph} WALK  \u2022  {fGlyph} SURVIVORS / UPGRADES / CODEX / CCTV / ENTER MALL  \u2022  {coopGlyph} 2P CO-OP  \u2022  {musicGlyph} MUSIC";
                float hintW = Mathf.Min(680f, w - 32f);
                Rect hr = new Rect((w - hintW) * 0.5f, h - 46f, hintW, 28f);
                DrawChunkyBox(hr, ColSocket, 3f, 3f, 0.90f, false);
                DrawInkLabel(hr, hint, _microBadgeStyle, ColCream);
            }
        }

        private void DrawLobbyLockersModal(float w, float h)
        {
            DrawRect(new Rect(0, 58f, w, h - 58f), new Color(0.078f, 0.071f, 0.114f, 0.64f));

            float headerY = 66f;
            int unlockedCount = _gm.Meta != null ? _gm.Meta.GetUnlockedCharactersArray().Length : 4;
            int totalChars = _gm.Database != null && _gm.Database.Characters != null ? _gm.Database.Characters.Count : 8;
            DrawOutlinedLabel(new Rect(0, headerY, w, 38f), $"CHARACTER LOCKERS ({unlockedCount}/{totalChars})", _headerStyle, ColGold, ColInk, 3);

            if (DrawChunkyButton(new Rect(w - 134f, headerY + 2f, 116f, 32f), $"BACK {GetGlyph("back")}", ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseLobbyModal();
                return;
            }

            var chars = _gm.Database != null ? _gm.Database.Characters : null;
            if (chars == null || chars.Count == 0) return;

            // Clean 4x2 grid for all 8 survivors!
            const int cols = 4;
            int rows = Mathf.CeilToInt(chars.Count / (float)cols);
            float gapX = 12f;
            float gapY = 10f;
            float topGridY = headerY + 44f;
            float bottomReserve = 66f;
            float availH = Mathf.Max(280f, h - topGridY - bottomReserve);
            float cardW = Mathf.Clamp((w - 64f - (cols - 1) * gapX) / cols, 176f, 232f);
            float cardH = Mathf.Clamp((availH - (rows - 1) * gapY) / rows, 168f, 226f);
            float totalW = cols * cardW + (cols - 1) * gapX;
            float startX = (w - totalW) * 0.5f;
            float startY = topGridY + Mathf.Max(0f, (availH - (rows * cardH + (rows - 1) * gapY)) * 0.5f);

            for (int i = 0; i < chars.Count; i++)
            {
                var c = chars[i];
                int col = i % cols;
                int row = i / cols;
                bool isUnlocked = _gm.Meta == null || _gm.Meta.IsCharacterUnlocked(c.id);
                bool selected = isUnlocked && _gm.SelectedCharacter == c.id;
                Rect r = new Rect(startX + col * (cardW + gapX), startY + row * (cardH + gapY), cardW, cardH);

                bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
                Rect drawR = selected ? new Rect(r.x, r.y - 3f, r.width, r.height) : r;

                Color cardFill = !isUnlocked
                    ? new Color(0.24f, 0.23f, 0.30f, 1f)
                    : (selected ? ColGold : (hover ? ColCreamWarm : ColCream));
                DrawChunkyBox(drawR, cardFill, 4f, selected ? 7f : 6f, 1f, true, selected, new Color(0.078f, 0.071f, 0.114f, 0.10f));

                // Character accent halftone top strip
                DrawHalftoneStrip(new Rect(drawR.x + 4f, drawR.y + 4f, drawR.width - 8f, 9f),
                    isUnlocked ? c.accentColor : new Color(0.40f, 0.38f, 0.48f), 0.18f);
                if (selected) DrawCornerTapeAccents(drawR, 18f, 0.85f);

                // Portrait on left, info on right for compact readable 4x2 cards!
                float portSz = Mathf.Clamp(cardH - 86f, 68f, 96f);
                Rect portR = new Rect(drawR.x + 10f, drawR.y + 20f, portSz, portSz);
                DrawChunkyBox(portR, ColSocket, 3f, 3f, 1f, false);
                Texture2D portraitTex = GetCharacterPortrait(c);
                if (portraitTex != null)
                {
                    Color prevGuiCol = GUI.color;
                    if (!isUnlocked) GUI.color = new Color(0.50f, 0.50f, 0.58f, 1f);
                    GUI.DrawTexture(new Rect(portR.x + 3f, portR.y + 3f, portR.width - 6f, portR.height - 6f), portraitTex, ScaleMode.ScaleAndCrop);
                    GUI.color = prevGuiCol;
                }
                else
                {
                    DrawRect(new Rect(portR.x + 3f, portR.y + 3f, portR.width - 6f, portR.height - 6f), c.primaryColor);
                }

                // Starting weapon mini icon chip tucked on bottom-right of portrait
                var startW = _gm.Database.GetWeapon(c.startingWeapon);
                Rect wepChip = new Rect(portR.xMax - 24f, portR.yMax - 24f, 26f, 26f);
                DrawChunkyBox(wepChip, ColSocket, 2f, 0f, 1f, false);
                GUI.DrawTexture(new Rect(wepChip.x + 3f, wepChip.y + 3f, wepChip.width - 6f, wepChip.height - 6f),
                    IconGenerator.GetWeaponIcon(c.startingWeapon, false));

                if (!isUnlocked)
                {
                    Rect lockPill = new Rect(portR.x + 4f, portR.y + 4f, portR.width - 8f, 18f);
                    DrawChunkyBox(lockPill, ColRed, 2f, 0f, 0.95f, false);
                    DrawInkLabel(lockPill, "LOCKED", _microBadgeStyle, Color.white);
                }

                // Name + starting weapon on right of portrait
                float infoX = portR.xMax + 8f;
                float infoW = Mathf.Max(56f, drawR.xMax - infoX - 8f);
                DrawInkLabel(new Rect(infoX, drawR.y + 20f, infoW, 24f),
                    c.displayName.ToUpper(), _badgeStyle, isUnlocked ? ColInk : ColGold);
                DrawInkLabel(new Rect(infoX, drawR.y + 42f, infoW, 18f),
                    startW != null ? startW.displayName.ToUpper() : "", _microBadgeStyle, isUnlocked ? new Color(0.24f, 0.20f, 0.34f) : ColCyan);
                DrawInkLabel(new Rect(infoX, drawR.y + 60f, infoW, portSz - 36f),
                    c.uniqueBuffName.ToUpper(), _microBadgeStyle, isUnlocked ? ColRed : ColCream);

                // Quirk / Unlock requirement line across full card width
                string subLine = isUnlocked ? GetShortCharacterQuirk(c) : c.unlockRequirementText;
                DrawInkLabel(new Rect(drawR.x + 10f, portR.yMax + 6f, drawR.width - 20f, 26f),
                    subLine, _microBadgeStyle, isUnlocked ? new Color(0.20f, 0.18f, 0.28f) : ColCreamWarm);

                // Bottom action button: READY! / PICK (unlocked) or UNLOCK $N (locked)
                Rect btnR = new Rect(drawR.x + 12f, drawR.yMax - 36f, drawR.width - 24f, 26f);
                if (isUnlocked)
                {
                    DrawChunkyBox(btnR, selected ? ColGreen : ColSocket, 3f, 2f);
                    DrawInkLabel(btnR, selected ? "READY!" : "PICK", _microBadgeStyle, selected ? ColInk : ColCream);
                    if (GUI.Button(r, GUIContent.none, _invisibleBtnStyle))
                    {
                        _gm.SelectCharacterInLobby(c.id);
                    }
                }
                else
                {
                    bool canBuy = _gm.Meta != null && _gm.Meta.MallBucks >= c.unlockCostBucks;
                    Color buyCol = canBuy ? ColGold : new Color(0.55f, 0.54f, 0.58f);
                    if (DrawChunkyButton(btnR, $"UNLOCK  ${c.unlockCostBucks}", buyCol, ColInk, _microBadgeStyle, false, 3f, 2f))
                    {
                        _gm.BuyCharacterUnlock(c.id);
                    }
                }
            }

            // Bottom action row: SHIFT TIER | DAILY SHIFT | PATROL! | SETTINGS
            float barY = h - 56f;
            int tier = _gm.Meta != null ? _gm.Meta.SelectedShiftTier : 1;
            int maxTier = _gm.Meta != null ? _gm.Meta.MaxUnlockedShiftTier : 1;
            float tierW = 148f;
            float dailyW = 132f;
            float playW = 186f;
            float setW = 114f;
            float btnGap = 10f;
            float rowW = tierW + dailyW + playW + setW + btnGap * 3f;
            float curX = (w - rowW) * 0.5f;

            if (rowW > w - 24f)
            {
                if (DrawChunkyButton(new Rect((w - 200f) * 0.5f, barY, 200f, 44f), "PATROL!", ColGreen, ColInk, _btnBigStyle))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
            }
            else
            {
                if (DrawChunkyButton(new Rect(curX, barY + 2f, tierW, 38f), $"TIER {tier}/{maxTier} (+{(tier - 1) * 30}%$)",
                    tier > 1 ? ColOrange : ColCream, ColInk, _microBadgeStyle))
                {
                    int nextT = tier < maxTier ? tier + 1 : 1;
                    _gm.SetShiftTier(nextT);
                }
                curX += tierW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY + 2f, dailyW, 38f),
                    _gm.DailyShiftActive ? "DAILY SHIFT: ON" : "DAILY SHIFT: OFF",
                    _gm.DailyShiftActive ? ColOrange : ColCream, ColInk, _microBadgeStyle))
                {
                    _gm.ToggleDailyShift(!_gm.DailyShiftActive);
                }
                curX += dailyW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY - 2f, playW, 44f), "PATROL!", ColGreen, ColInk, _btnBigStyle))
                {
                    _gm.StartRun(_gm.SelectedCharacter);
                }
                curX += playW + btnGap;

                if (DrawChunkyButton(new Rect(curX, barY + 2f, setW, 38f), "SETTINGS", ColCyan, ColInk, _btnSmallStyle))
                {
                    _confirmResetSave = false;
                    _gm.OpenSettingsModal();
                }
            }
        }

        private void DrawLobbyStorefrontsModal(float w, float h)
        {
            DrawRect(new Rect(0, 58f, w, h - 58f), new Color(0.078f, 0.071f, 0.114f, 0.58f));

            float headerY = 68f;
            DrawOutlinedLabel(new Rect(0, headerY, w, 40f), "STOREFRONT RENTALS (8 SHOPS)", _headerStyle, ColGold, ColInk, 3);

            if (DrawChunkyButton(new Rect(w - 134f, headerY + 2f, 116f, 34f), $"BACK {GetGlyph("back")}", ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseLobbyModal();
                return;
            }

            if (_gm.Database == null || _gm.Meta == null) return;
            var stores = _gm.Database.Storefronts;
            if (stores == null || stores.Count == 0) return;

            // Clean 4x2 grid for all 8 permanent Storefront Rentals with custom comic awning icons & 5-pip star meters!
            const int cols = 4;
            int rows = Mathf.CeilToInt(stores.Count / (float)cols);
            float gap = 12f;
            float cardW = Mathf.Clamp((w - 64f - (cols - 1) * gap) / cols, 184f, 240f);
            float cardH = Mathf.Clamp((h - headerY - 78f - (rows - 1) * gap) / rows, 166f, 198f);
            float gridW = cols * cardW + (cols - 1) * gap;
            float gridH = rows * cardH + (rows - 1) * gap;
            float startX = (w - gridW) * 0.5f;
            float startY = Mathf.Clamp(headerY + 46f, 112f, Mathf.Max(112f, (h - gridH) * 0.5f + 16f));

            Texture2D starFilled = IconGenerator.GetStarIconTexture(true);
            Texture2D starEmpty = IconGenerator.GetStarIconTexture(false);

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

                DrawChunkyBox(r, maxed ? ColCreamWarm : ColCream, 4f, 6f, 1f, true, maxed, new Color(1f, 0.72f, 0.14f, 0.14f));
                DrawHalftoneStrip(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 10f), sf.accentColor, 0.22f);
                if (maxed) DrawCornerTapeAccents(r, 18f, 0.85f);

                // Custom 64x64 comic shop awning icon on left + Name & Tier badge on right
                const float awningSz = 44f;
                Rect awningR = new Rect(r.x + 10f, r.y + 19f, awningSz, awningSz);
                DrawChunkyBox(awningR, ColSocket, 3f, 2f, 1f, false);
                Texture2D shopTex = IconGenerator.GetStorefrontIcon(sf.id);
                if (shopTex != null)
                {
                    GUI.DrawTexture(new Rect(awningR.x + 3f, awningR.y + 3f, awningR.width - 6f, awningR.height - 6f), shopTex);
                }

                float infoX = awningR.xMax + 7f;
                float infoW = Mathf.Max(80f, r.xMax - infoX - 8f);
                DrawInkLabel(new Rect(infoX, r.y + 19f, infoW, 20f), sf.displayName.ToUpper(), _badgeStyle, ColInk);

                float badgeW = Mathf.Min(infoW, 102f);
                Rect tierR = new Rect(infoX + (infoW - badgeW) * 0.5f, r.y + 41f, badgeW, 18f);
                Color tierBg = lv == 0 ? ColSocket
                    : (lv == 1 ? sf.accentColor
                    : (lv == 2 ? ColCyan
                    : (lv == 3 ? ColOrange
                    : (lv == 4 ? new Color(1.00f, 0.78f, 0.22f) : ColGold))));
                Color tierTxtCol = lv == 0 ? ColCream : ColInk;
                DrawTiltedStamp(tierR, -1.5f, tierBg,
                    MetaProgression.GetStorefrontTierLabel(lv), _microBadgeStyle, tierTxtCol, 2f, 2f);

                // 5-pip deluxe comic star meter!
                float starSz = Mathf.Min(20f, (r.width - 42f) / 5f);
                float starGap = 5f;
                float starsTotal = sf.maxLevel * starSz + (sf.maxLevel - 1) * starGap;
                float starX = r.x + (r.width - starsTotal) * 0.5f;
                float starY = r.y + 66f;
                for (int p = 0; p < sf.maxLevel; p++)
                {
                    Rect sr = new Rect(starX + p * (starSz + starGap), starY, starSz, starSz);
                    Texture2D stTex = p < lv ? starFilled : starEmpty;
                    if (stTex != null) GUI.DrawTexture(sr, stTex);
                }

                // Current total bonus + short description
                DrawInkLabel(new Rect(r.x + 8f, r.y + 88f, r.width - 16f, 18f),
                    $"LV.{lv}/{sf.maxLevel} \u2022 {_gm.Meta.FormatCurrentStorefrontBonus(sf)}", _microBadgeStyle, ColInk);
                DrawInkLabel(new Rect(r.x + 10f, r.y + 106f, r.width - 20f, Mathf.Max(22f, r.height - 148f)),
                    sf.perkDescription, _microBadgeStyle, new Color(0.24f, 0.21f, 0.32f));

                // Upgrade button
                Rect btnR = new Rect(r.x + 12f, r.yMax - 38f, r.width - 24f, 28f);
                if (maxed)
                {
                    DrawChunkyBox(btnR, ColGold, 3f, 2f);
                    DrawInkLabel(btnR, "\u2605 DELUXE MAXED! \u2605", _microBadgeStyle, ColInk);
                }
                else
                {
                    Color btnCol = canAfford ? ColGold : new Color(0.74f, 0.72f, 0.70f);
                    if (DrawChunkyButton(btnR, $"UPGRADE  ${cost}", btnCol, ColInk, _microBadgeStyle, false, 3f, 3f))
                    {
                        _gm.BuyStorefrontUpgrade(sf.id);
                    }
                }
            }
        }

        private void DrawLobbyCodexModal(float w, float h)
        {
            DrawRect(new Rect(0, 58f, w, h - 58f), new Color(0.078f, 0.071f, 0.114f, 0.66f));

            float headerY = 66f;
            int unlockedHj = _gm.Meta != null ? _gm.Meta.UnlockedCodexCount : 0;
            int totalHj = _gm.Database != null && _gm.Database.HackJobs != null ? _gm.Database.HackJobs.Count : 9;
            int masteredWep = _gm.Meta != null ? _gm.Meta.MasteredWeaponCount : 0;
            int totalWep = _gm.Database != null && _gm.Database.Weapons != null ? _gm.Database.Weapons.Count : 9;
            int doneChal = _gm.Meta != null ? _gm.Meta.GetCompletedChallengesArray().Length : 0;
            int totalChal = _gm.Database != null && _gm.Database.ShiftChallenges != null ? _gm.Database.ShiftChallenges.Count : 12;
            int runLogCount = _gm.Meta != null ? _gm.Meta.RunHistory.Count : 0;

            DrawOutlinedLabel(new Rect(0, headerY, w, 38f), "EVIDENCE BOARD CODEX & LOG", _headerStyle, ColGold, ColInk, 3);

            string backLbl = $"BACK {GetGlyph("back")}";
            if (DrawChunkyButton(new Rect(w - 134f, headerY + 2f, 116f, 32f), backLbl, ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseLobbyModal();
                return;
            }

            if (_gm.Database == null || _gm.Meta == null) return;

            // 4 Chunky Evidence Board Tabs (HackJobs | Weapon Mastery | Shift Checklist | Run Log)
            float panelW = Mathf.Min(940f, w - 36f);
            float px = (w - panelW) * 0.5f;
            float tabY = headerY + 44f;
            float tabGap = 8f;
            float tabW = (panelW - tabGap * 3f) / 4f;
            const float tabH = 34f;

            if (DrawChunkyButton(new Rect(px, tabY, tabW, tabH), $"HACKJOBS ({unlockedHj}/{totalHj})",
                _codexTab == 0 ? ColOrange : ColCream, ColInk, _btnSmallStyle, false, 3f, 3f))
                _codexTab = 0;
            if (DrawChunkyButton(new Rect(px + (tabW + tabGap), tabY, tabW, tabH), $"MASTERY ({masteredWep}/{totalWep})",
                _codexTab == 1 ? ColGold : ColCream, ColInk, _btnSmallStyle, false, 3f, 3f))
                _codexTab = 1;
            if (DrawChunkyButton(new Rect(px + (tabW + tabGap) * 2f, tabY, tabW, tabH), $"CHECKLIST ({doneChal}/{totalChal})",
                _codexTab == 2 ? ColCyan : ColCream, ColInk, _btnSmallStyle, false, 3f, 3f))
                _codexTab = 2;
            if (DrawChunkyButton(new Rect(px + (tabW + tabGap) * 3f, tabY, tabW, tabH), $"RUN LOG ({runLogCount})",
                _codexTab == 3 ? ColGreen : ColCream, ColInk, _btnSmallStyle, false, 3f, 3f))
                _codexTab = 3;

            float py = tabY + tabH + 10f;
            float panelH = Mathf.Clamp(h - py - 18f, 260f, 460f);
            Rect boardR = new Rect(px, py, panelW, panelH);

            // Warm corkboard wooden frame + procedural corkboard backdrop!
            DrawChunkyFramedBox(boardR, ColCorkWood, ColCorkWood, 4f, 6f, 6f);
            Rect corkInner = new Rect(boardR.x + 10f, boardR.y + 10f, boardR.width - 20f, boardR.height - 20f);
            Texture2D corkTex = IconGenerator.GetCorkboardTexture();
            if (corkTex != null)
            {
                GUI.DrawTextureWithTexCoords(corkInner, corkTex, new Rect(0f, 0f, corkInner.width / 64f, corkInner.height / 64f));
            }
            else
            {
                DrawRect(corkInner, new Color(0.776f, 0.592f, 0.369f, 1f));
            }
            // Subtle inner dark ink frame around cork surface
            DrawRect(new Rect(corkInner.x, corkInner.y, corkInner.width, 2f), WithAlpha(ColInk, 0.65f));
            DrawRect(new Rect(corkInner.x, corkInner.yMax - 2f, corkInner.width, 2f), WithAlpha(ColInk, 0.45f));

            Texture2D pinTex = IconGenerator.GetPushpinTexture();

            if (_codexTab == 0)
            {
                // TAB 1: HACKJOB CODEX (0/9) + Permanent +1.5% Account DMG per HackJob
                float dmgBonusPct = _gm.Meta.CodexMasteryDamageBonusMult * 100f;
                DrawHalftoneStrip(new Rect(corkInner.x + 2f, corkInner.y + 2f, corkInner.width - 4f, 28f), ColOrange, 0.20f);
                DrawInkLabel(new Rect(corkInner.x + 8f, corkInner.y + 4f, corkInner.width - 16f, 24f),
                    $"PERMANENT MASTERY: +{dmgBonusPct:0.0}% ACCOUNT DMG (+1.5% PER HACKJOB)   \u2022   LIFETIME KILLS: {_gm.Meta.TotalKills}",
                    _badgeStyle, ColInk);

                var recipes = _gm.Database.HackJobs;
                const int cCols = 3;
                const int cRows = 3;
                float cPad = 12f;
                float cGap = 9f;
                float cellW = (corkInner.width - cPad * 2f - (cCols - 1) * cGap) / cCols;
                float cellH = (corkInner.height - 46f - cPad - (cRows - 1) * cGap) / cRows;

                for (int i = 0; i < recipes.Count && i < 9; i++)
                {
                    var r = recipes[i];
                    bool isUnlocked = _gm.Meta.IsCodexHackJobUnlocked(r.resultName);
                    int col = i % cCols;
                    int row = i / cCols;
                    Rect cr = new Rect(corkInner.x + cPad + col * (cellW + cGap), corkInner.y + 40f + row * (cellH + cGap), cellW, cellH);
                    DrawChunkyBox(cr, isUnlocked ? ColCream : ColSocket, 3f, 4f, 1f, isUnlocked);

                    float icoSz = Mathf.Min(40f, cr.height - 20f);
                    Rect icoR = new Rect(cr.x + 10f, cr.y + (cr.height - icoSz) * 0.5f, icoSz, icoSz);
                    var wData = _gm.Database.GetWeapon(r.weaponId);
                    var catData = _gm.Database.GetItem(r.catalystItemId);
                    string recipeTxt = (wData != null && catData != null) ? $"{wData.displayName} + {catData.displayName}" : "SECRET RECIPE";

                    if (isUnlocked)
                    {
                        Texture2D tex = r.resultKind == HackJobResultKind.Item
                            ? IconGenerator.GetItemIcon(r.resultItemId)
                            : IconGenerator.GetWeaponIcon(r.weaponId, true);
                        if (tex != null) GUI.DrawTexture(icoR, tex);
                        DrawInkLabel(new Rect(icoR.xMax + 8f, cr.y + 7f, cr.width - icoSz - 24f, 22f),
                            r.resultName.ToUpper(), _badgeStyle, ColInk);
                        DrawInkLabel(new Rect(icoR.xMax + 8f, cr.y + 28f, cr.width - icoSz - 24f, 18f),
                            recipeTxt, _microBadgeStyle, new Color(0.28f, 0.24f, 0.36f));
                        DrawInkLabel(new Rect(icoR.xMax + 8f, cr.yMax - 22f, cr.width - icoSz - 24f, 18f),
                            "DISCOVERED (+1.5% DMG)", _microBadgeStyle, new Color(0.14f, 0.52f, 0.18f));
                        if (pinTex != null) GUI.DrawTexture(new Rect(cr.x + cr.width * 0.5f - 8f, cr.y - 6f, 16f, 16f), pinTex);
                    }
                    else
                    {
                        DrawInkLabel(icoR, "?", _headerStyle, ColGold);
                        DrawInkLabel(new Rect(icoR.xMax + 8f, cr.y + 10f, cr.width - icoSz - 24f, 20f),
                            "UNDISCOVERED HACKJOB", _microBadgeStyle, ColGold);
                        DrawInkLabel(new Rect(icoR.xMax + 8f, cr.y + 32f, cr.width - icoSz - 24f, 28f),
                            $"HINT: {recipeTxt}", _microBadgeStyle, ColCream);
                    }
                }
            }
            else if (_codexTab == 1)
            {
                // TAB 2: WEAPON MASTERY (0/9) — Reach Orange "Oh wow." rarity for permanent +2% Crit DMG each!
                float critBonusPct = _gm.Meta.WeaponMasteryCritDamageBonus * 100f;
                DrawHalftoneStrip(new Rect(corkInner.x + 2f, corkInner.y + 2f, corkInner.width - 4f, 28f), ColGold, 0.20f);
                DrawInkLabel(new Rect(corkInner.x + 8f, corkInner.y + 4f, corkInner.width - 16f, 24f),
                    $"ROLL ORANGE \"OH WOW.\" RARITY TO MASTER   \u2022   PERMANENT BONUS: +{critBonusPct:0}% CRIT DMG (+2% EACH)",
                    _badgeStyle, ColInk);

                var weapons = _gm.Database.Weapons;
                const int wCols = 3;
                const int wRows = 3;
                float wPad = 12f;
                float wGap = 9f;
                float cellW = (corkInner.width - wPad * 2f - (wCols - 1) * wGap) / wCols;
                float cellH = (corkInner.height - 46f - wPad - (wRows - 1) * wGap) / wRows;

                for (int i = 0; i < weapons.Count && i < 9; i++)
                {
                    var wd = weapons[i];
                    bool mastered = _gm.Meta.IsWeaponMastered(wd.id);
                    int col = i % wCols;
                    int row = i / wCols;
                    Rect cr = new Rect(corkInner.x + wPad + col * (cellW + wGap), corkInner.y + 40f + row * (cellH + wGap), cellW, cellH);

                    if (mastered) DrawChunkyFramedBox(cr, ColCream, ColOrange, 3f, 3f, 4f);
                    else DrawChunkyBox(cr, ColSocket, 3f, 3f, 1f, false);

                    float icoSz = Mathf.Min(42f, cr.height - 20f);
                    Rect icoR = new Rect(cr.x + 12f, cr.y + (cr.height - icoSz) * 0.5f, icoSz, icoSz);
                    Texture2D tex = IconGenerator.GetWeaponIcon(wd.id, false);
                    if (tex != null)
                    {
                        Color prev = GUI.color;
                        if (!mastered) GUI.color = new Color(0.55f, 0.55f, 0.62f, 1f);
                        GUI.DrawTexture(icoR, tex);
                        GUI.color = prev;
                    }

                    DrawInkLabel(new Rect(icoR.xMax + 8f, cr.y + 8f, cr.width - icoSz - 24f, 22f),
                        wd.displayName.ToUpper(), _badgeStyle, mastered ? ColInk : ColCream);
                    DrawInkLabel(new Rect(icoR.xMax + 8f, cr.y + 32f, cr.width - icoSz - 24f, 20f),
                        mastered ? "OH WOW. MASTERED!" : "ROLL ORANGE \"OH WOW.\"",
                        _microBadgeStyle, mastered ? ColOrange : new Color(0.75f, 0.72f, 0.82f));
                    DrawInkLabel(new Rect(icoR.xMax + 8f, cr.yMax - 22f, cr.width - icoSz - 24f, 18f),
                        mastered ? "+2% PERMANENT CRIT DMG" : "REWARD: +2% CRIT DMG",
                        _microBadgeStyle, mastered ? new Color(0.14f, 0.52f, 0.18f) : ColGold);
                    if (mastered && pinTex != null) GUI.DrawTexture(new Rect(cr.x + cr.width * 0.5f - 8f, cr.y - 6f, 16f, 16f), pinTex);
                }
            }
            else if (_codexTab == 2)
            {
                // TAB 3: SHIFT CHECKLIST (0/12) in a crisp 2 columns x 6 rows layout pinned on corkboard!
                DrawHalftoneStrip(new Rect(corkInner.x + 2f, corkInner.y + 2f, corkInner.width - 4f, 28f), ColCyan, 0.20f);
                DrawInkLabel(new Rect(corkInner.x + 8f, corkInner.y + 4f, corkInner.width - 16f, 24f),
                    $"SHIFT CHECKLIST ({doneChal}/{totalChal})   \u2022   EARN MALL BUCKS & UNLOCK SURVIVORS!",
                    _badgeStyle, ColInk);

                var challenges = _gm.Database.ShiftChallenges;
                const int chCols = 2;
                int chRows = Mathf.Max(1, Mathf.CeilToInt(challenges.Count / (float)chCols));
                float chPad = 10f;
                float chGapX = 10f;
                float chGapY = 6f;
                float cellW = (corkInner.width - chPad * 2f - chGapX) / chCols;
                float cellH = (corkInner.height - 44f - chPad - (chRows - 1) * chGapY) / chRows;

                for (int i = 0; i < challenges.Count; i++)
                {
                    var ch = challenges[i];
                    bool done = _gm.Meta.IsChallengeCompleted(ch.id);
                    int prog = Mathf.Min(ch.targetCount, _gm.Meta.GetChallengeProgress(ch.id));
                    int col = i % chCols;
                    int row = i / chCols;
                    Rect cr = new Rect(corkInner.x + chPad + col * (cellW + chGapX), corkInner.y + 38f + row * (cellH + chGapY), cellW, cellH);

                    DrawChunkyBox(cr, done ? new Color(0.84f, 0.98f, 0.82f) : ColCream, 2f, 3f, 1f, false);

                    string titleLine = ch.title.ToUpper();
                    if (ch.hasCharacterUnlock)
                    {
                        var uc = _gm.Database.GetCharacter(ch.unlocksCharacter);
                        if (uc != null) titleLine += $" [{uc.displayName.ToUpper()}]";
                    }
                    DrawInkLabel(new Rect(cr.x + 6f, cr.y + 3f, cr.width - 76f, 16f), titleLine, _microBadgeStyle, ColInk);
                    DrawInkLabel(new Rect(cr.x + 6f, cr.y + 18f, cr.width - 76f, 15f), ch.description, _barSmallStyle, new Color(0.24f, 0.21f, 0.32f));

                    Rect rewR = new Rect(cr.xMax - 68f, cr.y + 5f, 62f, 20f);
                    DrawChunkyBox(rewR, done ? ColGreen : ColBucks, 2f, 0f, 1f, false);
                    DrawInkLabel(rewR, done ? "DONE!" : $"+${ch.rewardBucks}", _microBadgeStyle, done ? ColInk : ColCream);

                    Rect barR = new Rect(cr.x + 8f, cr.yMax - 15f, cr.width - 16f, 11f);
                    DrawChunkyBar(barR, prog / (float)Mathf.Max(1, ch.targetCount), done ? ColGreen : ColGold,
                        $"{prog}/{ch.targetCount}", _barSmallStyle, ColSocket, 2f, 0f);
                }
            }
            else
            {
                // TAB 4: RUN LOG (Persistent Run History & Best Builds Archive — Spec 032!)
                DrawCodexRunLogTab(corkInner, pinTex);
            }

            // 4 Red Pushpin corner accents pinned to the Evidence Board!
            if (pinTex != null)
            {
                const float pinSz = 24f;
                GUI.DrawTexture(new Rect(boardR.x + 2f, boardR.y + 2f, pinSz, pinSz), pinTex);
                GUI.DrawTexture(new Rect(boardR.xMax - pinSz - 2f, boardR.y + 2f, pinSz, pinSz), pinTex);
                GUI.DrawTexture(new Rect(boardR.x + 2f, boardR.yMax - pinSz - 2f, pinSz, pinSz), pinTex);
                GUI.DrawTexture(new Rect(boardR.xMax - pinSz - 2f, boardR.yMax - pinSz - 2f, pinSz, pinSz), pinTex);
            }
        }

        private void DrawCodexRunLogTab(Rect corkInner, Texture2D pinTex)
        {
            var meta = _gm.Meta;
            var best = meta.BestRun;
            var history = meta.RunHistory;

            // Top summary medal strip: ALL-TIME BEST SHIFT
            Rect bannerR = new Rect(corkInner.x + 10f, corkInner.y + 8f, corkInner.width - 20f, 52f);
            DrawChunkyFramedBox(bannerR, ColCreamWarm, ColGold, 3f, 3f, 4f);
            DrawHalftoneStrip(new Rect(bannerR.x + 4f, bannerR.y + 4f, bannerR.width - 8f, 12f), ColGold, 0.22f);

            int bestMins = Mathf.FloorToInt(best.BestTimeSec / 60f);
            int bestSecs = Mathf.FloorToInt(best.BestTimeSec % 60f);
            string bestStageTxt = best.BestStage > 0 ? $"STG {best.BestStage}/4" : "--";
            string bestTimeTxt = best.BestTimeSec > 0.1f ? $"{bestMins:00}:{bestSecs:00}" : "--:--";

            DrawInkLabel(new Rect(bannerR.x + 10f, bannerR.y + 4f, bannerR.width - 20f, 18f),
                "\u2605  ALL-TIME BEST SHIFT  \u2605", _microBadgeStyle, ColInk);

            float statY = bannerR.y + 22f;
            float statW = (bannerR.width - 20f) / 5f;
            DrawInkLabel(new Rect(bannerR.x + 10f, statY, statW, 24f), $"BEST STAGE: {bestStageTxt}", _badgeStyle, ColInk);
            DrawInkLabel(new Rect(bannerR.x + 10f + statW, statY, statW, 24f), $"MOST KILLS: {best.BestKills}", _badgeStyle, ColRed);
            DrawInkLabel(new Rect(bannerR.x + 10f + statW * 2f, statY, statW, 24f), $"BEST COMBO: x{best.BestCombo}", _badgeStyle, ColOrange);
            DrawInkLabel(new Rect(bannerR.x + 10f + statW * 3f, statY, statW, 24f), $"LONGEST: {bestTimeTxt}", _badgeStyle, new Color(0.10f, 0.44f, 0.62f));
            DrawInkLabel(new Rect(bannerR.x + 10f + statW * 4f, statY, statW, 24f), $"TOTAL RUNS: {Mathf.Max(meta.TotalRuns, history.Count)}", _badgeStyle, new Color(0.14f, 0.50f, 0.20f));

            Rect listViewR = new Rect(corkInner.x + 10f, bannerR.yMax + 10f, corkInner.width - 20f, corkInner.yMax - bannerR.yMax - 18f);

            if (history == null || history.Count == 0)
            {
                // Clean empty state when brand new
                Rect emptyR = new Rect(listViewR.x + 36f, listViewR.y + (listViewR.height - 96f) * 0.5f, listViewR.width - 72f, 96f);
                DrawChunkyBox(emptyR, ColCream, 4f, 5f);
                DrawInkLabel(new Rect(emptyR.x + 12f, emptyR.y + 18f, emptyR.width - 24f, 30f),
                    "NO SHIFTS LOGGED YET \u2014 STEP THROUGH THE PATROL DOORS!", _badgeStyle, ColInk);
                DrawInkLabel(new Rect(emptyR.x + 12f, emptyR.y + 52f, emptyR.width - 24f, 24f),
                    "YOUR LAST 10 SHIFTS & FINAL EQUIPPED BUILDS WILL BE PINNED HERE AUTOMATICALLY.", _microBadgeStyle, new Color(0.32f, 0.28f, 0.42f));
                return;
            }

            const float cardH = 92f;
            const float cardGap = 9f;
            float contentH = Mathf.Max(listViewR.height, history.Count * (cardH + cardGap) + 6f);
            float contentW = listViewR.width - 18f;

            _runLogScroll = GUI.BeginScrollView(listViewR, _runLogScroll, new Rect(0f, 0f, contentW, contentH));
            for (int i = 0; i < history.Count; i++)
            {
                var run = history[i];
                if (run == null) continue;
                float cy = i * (cardH + cardGap) + 4f;
                Rect cardR = new Rect(4f, cy, contentW - 8f, cardH);

                // Pinned Shift Incident Report card
                DrawChunkyBox(cardR, run.Victory ? ColCreamWarm : ColCream, 3f, 4f, 1f, true, run.Victory, new Color(0.078f, 0.071f, 0.114f, 0.08f));
                if (pinTex != null)
                {
                    GUI.DrawTexture(new Rect(cardR.x + cardR.width * 0.5f - 8f, cardR.y - 6f, 16f, 16f), pinTex);
                }

                // Survivor portrait thumbnail on left
                var chData = _gm.Database != null ? _gm.Database.GetCharacter(run.SurvivorId) : null;
                Texture2D portTex = GetCharacterPortrait(chData);
                Rect portR = new Rect(cardR.x + 10f, cardR.y + 10f, 68f, 68f);
                DrawChunkyBox(portR, ColSocket, 3f, 2f, 1f, false);
                if (portTex != null)
                {
                    GUI.DrawTexture(new Rect(portR.x + 3f, portR.y + 3f, portR.width - 6f, portR.height - 6f), portTex, ScaleMode.ScaleAndCrop);
                }
                else
                {
                    DrawRect(new Rect(portR.x + 3f, portR.y + 3f, portR.width - 6f, portR.height - 6f), chData != null ? chData.primaryColor : ColGold);
                }

                // Center-left header: Survivor Name, Victory/Shift Ended stamp, Mode & Tier pills, Key Stats
                float infoX = portR.xMax + 10f;
                float stripW = 266f;
                float infoW = Mathf.Max(180f, cardR.xMax - infoX - stripW - 14f);

                string survName = !string.IsNullOrEmpty(run.SurvivorName) ? run.SurvivorName.ToUpperInvariant() : run.SurvivorId.ToString().ToUpperInvariant();
                DrawInkLabel(new Rect(infoX, cardR.y + 8f, 152f, 22f), survName, _badgeStyle, ColInk);

                Rect stampR = new Rect(infoX + 154f, cardR.y + 7f, 102f, 22f);
                DrawTiltedStamp(stampR, -2.2f, run.Victory ? ColGreen : ColRed,
                    run.Victory ? "VICTORY!" : "SHIFT ENDED", _microBadgeStyle, run.Victory ? ColInk : Color.white, 2f, 2f);

                string modeStr = string.IsNullOrEmpty(run.Mode) ? "SOLO" : run.Mode.ToUpperInvariant();
                Color modeCol = modeStr == "DAILY" ? ColOrange : (modeStr.Contains("CO-OP") ? ColCyan : ColCreamWarm);
                Rect modePill = new Rect(infoX, cardR.y + 34f, 76f, 20f);
                DrawChunkyBox(modePill, modeCol, 2f, 0f, 1f, false);
                DrawInkLabel(modePill, modeStr, _microBadgeStyle, ColInk);

                Rect tierPill = new Rect(modePill.xMax + 6f, cardR.y + 34f, 64f, 20f);
                DrawChunkyBox(tierPill, ColSocket, 2f, 0f, 1f, false);
                DrawInkLabel(tierPill, $"TIER {Mathf.Max(1, run.ShiftTier)}", _microBadgeStyle, ColGold);

                if (!string.IsNullOrEmpty(run.Timestamp))
                {
                    DrawInkLabel(new Rect(tierPill.xMax + 8f, cardR.y + 35f, Mathf.Max(70f, infoW - 154f), 18f),
                        run.Timestamp, _barSmallStyle, new Color(0.32f, 0.28f, 0.40f));
                }

                int rm = Mathf.FloorToInt(run.TimeSec / 60f);
                int rs = Mathf.FloorToInt(run.TimeSec % 60f);
                string comboPart = run.MaxCombo > 0 ? $"  \u2022  x{run.MaxCombo}" : "";
                string statsLine = $"STAGE {Mathf.Clamp(run.StageReached, 1, 4)}/4  \u2022  {rm:00}:{rs:00}  \u2022  \u2620 {run.Kills}{comboPart}  \u2022  ${run.MallBucksEarned}";
                DrawInkLabel(new Rect(infoX, cardR.y + 60f, infoW, 22f), statsLine, _badgeStyle, ColInk);

                // Right side: Final Equipped Loadout Icon Strip (2W + 4I w/ HackJob golden rim!)
                float lx = cardR.xMax - stripW - 8f;
                DrawInkLabel(new Rect(lx, cardR.y + 6f, stripW, 16f),
                    $"FINAL LOADOUT ({run.HackJobsCount} HACKJOBS)", _barSmallStyle, new Color(0.28f, 0.24f, 0.36f));

                float slotY = cardR.y + 26f;
                const float slotSz = 38f;
                const float slotGap = 5f;
                float cursorX = lx;

                // Up to 2 Weapons
                for (int wIdx = 0; wIdx < 2; wIdx++)
                {
                    Rect sr = new Rect(cursorX, slotY, slotSz, slotSz);
                    if (run.Weapons != null && wIdx < run.Weapons.Count)
                    {
                        var slot = run.Weapons[wIdx];
                        Color rim = slot.IsHackJob ? ColGold : RarityColors.GetColor(slot.Rarity);
                        DrawChunkyFramedBox(sr, ColSocket, rim, 2f, 2f, 2f);
                        if (System.Enum.TryParse<WeaponId>(slot.Id, true, out var wid))
                        {
                            Texture2D ico = IconGenerator.GetWeaponIcon(wid, slot.IsHackJob);
                            if (ico != null) GUI.DrawTexture(new Rect(sr.x + 4f, sr.y + 4f, sr.width - 8f, sr.height - 8f), ico);
                        }
                        if (slot.IsHackJob)
                        {
                            Rect hjTag = new Rect(sr.x + 1f, sr.y + 1f, 16f, 12f);
                            DrawChunkyBox(hjTag, ColGold, 1f, 0f, 1f, false);
                            DrawInkLabel(hjTag, "HJ", _barSmallStyle, ColInk);
                        }
                        Rect lvR = new Rect(sr.xMax - 20f, sr.yMax - 12f, 19f, 11f);
                        DrawChunkyBox(lvR, ColCream, 1f, 0f, 1f, false);
                        DrawInkLabel(lvR, $"L{slot.Level}", _barSmallStyle, ColInk);
                    }
                    else
                    {
                        DrawChunkyBox(sr, ColSocket, 2f, 0f, 0.55f, false);
                    }
                    cursorX += slotSz + slotGap;
                }

                cursorX += 4f; // Tiny separator between 2W and 4I

                // Up to 4 Items
                for (int iIdx = 0; iIdx < 4; iIdx++)
                {
                    Rect sr = new Rect(cursorX, slotY, slotSz, slotSz);
                    if (run.Items != null && iIdx < run.Items.Count)
                    {
                        var slot = run.Items[iIdx];
                        Color rim = slot.IsHackJob ? ColGold : RarityColors.GetColor(slot.Rarity);
                        DrawChunkyFramedBox(sr, ColSocket, rim, 2f, 2f, 2f);
                        if (System.Enum.TryParse<ItemId>(slot.Id, true, out var iid))
                        {
                            Texture2D ico = IconGenerator.GetItemIcon(iid);
                            if (ico != null) GUI.DrawTexture(new Rect(sr.x + 4f, sr.y + 4f, sr.width - 8f, sr.height - 8f), ico);
                        }
                        if (slot.IsHackJob)
                        {
                            Rect hjTag = new Rect(sr.x + 1f, sr.y + 1f, 16f, 12f);
                            DrawChunkyBox(hjTag, ColGold, 1f, 0f, 1f, false);
                            DrawInkLabel(hjTag, "HJ", _barSmallStyle, ColInk);
                        }
                        Rect lvR = new Rect(sr.xMax - 20f, sr.yMax - 12f, 19f, 11f);
                        DrawChunkyBox(lvR, ColCream, 1f, 0f, 1f, false);
                        DrawInkLabel(lvR, $"L{slot.Level}", _barSmallStyle, ColInk);
                    }
                    else
                    {
                        DrawChunkyBox(sr, ColSocket, 2f, 0f, 0.55f, false);
                    }
                    cursorX += slotSz + slotGap;
                }
            }
            GUI.EndScrollView();
        }

        private void DrawLobbyCctvModal(float w, float h)
        {
            DrawRect(new Rect(0, 58f, w, h - 58f), new Color(0.055f, 0.068f, 0.088f, 0.78f));

            float headerY = 66f;
            DrawOutlinedLabel(new Rect(0, headerY, w, 38f), "SECURITY CCTV MONITOR", _headerStyle, ColGreen, ColInk, 3);

            string closeLbl = $"CLOSE {GetGlyph("back")}";
            if (DrawChunkyButton(new Rect(w - 138f, headerY + 2f, 120f, 32f), closeLbl, ColCream, ColInk, _btnSmallStyle, false, 3f, 4f))
            {
                _gm.CloseCctvModal();
                return;
            }

            float panelW = Mathf.Min(920f, w - 36f);
            float px = (w - panelW) * 0.5f;
            float statusY = headerY + 42f;

            // Stage 1 Biome badge & Daily Shift Seed status bar (zero banned copy!)
            var stage1Biome = _gm.Database != null ? _gm.Database.GetStageBiome(1) : null;
            string biomeLabel = stage1Biome != null
                ? $"STAGE 1 BIOME: {stage1Biome.displayName.ToUpperInvariant()} ({stage1Biome.subtitle.ToUpperInvariant()})"
                : "STAGE 1 BIOME: WILLAMETTE PLAZA (CLASSIC 90S MALL)";
            string dailyLabel = _gm.DailyShiftActive
                ? $"DAILY SHIFT ACTIVE \u2022 UTC {MetaProgression.GetTodayUtcDateKey()} (#{_gm.MallSeed})"
                : $"STANDARD PATROL \u2022 MALL SEED #{_gm.MallSeed}";

            float halfStatusW = (panelW - 10f) * 0.5f;
            Rect bioPill = new Rect(px, statusY, halfStatusW, 28f);
            DrawChunkyBox(bioPill, ColCreamWarm, 3f, 3f, 1f, false);
            DrawInkLabel(bioPill, biomeLabel, _microBadgeStyle, ColInk);

            Rect dailyPill = new Rect(px + halfStatusW + 10f, statusY, halfStatusW, 28f);
            DrawChunkyBox(dailyPill, _gm.DailyShiftActive ? ColOrange : ColCream, 3f, 3f, 1f, false);
            DrawInkLabel(dailyPill, dailyLabel, _microBadgeStyle, ColInk);

            // Camera channel tabs: ALL CAMS (2x2) | CAM 01 | CAM 02 | CAM 03 | CAM 04
            float tabY = statusY + 36f;
            const float tabH = 32f;
            float tabGap = 8f;
            float tabW = (panelW - tabGap * 4f) / 5f;
            int selCam = _gm.CctvSelectedCam;
            string[] tabLabels = { "ALL CAMS (2\u00D72)", "CAM 01", "CAM 02", "CAM 03", "CAM 04" };
            for (int t = 0; t < 5; t++)
            {
                if (DrawChunkyButton(new Rect(px + t * (tabW + tabGap), tabY, tabW, tabH), tabLabels[t],
                    selCam == t ? ColGreen : ColCream, ColInk, _btnSmallStyle, false, 3f, 3f))
                {
                    _gm.SelectCctvCam(t);
                }
            }

            // Chunky steel CRT console bezel
            float bezelY = tabY + tabH + 10f;
            float bezelH = Mathf.Clamp(h - bezelY - 22f, 260f, 430f);
            Rect bezelR = new Rect(px, bezelY, panelW, bezelH);
            DrawChunkyFramedBox(bezelR, new Color(0.08f, 0.11f, 0.13f), new Color(0.24f, 0.28f, 0.34f), 4f, 6f, 6f);

            Rect screenInner = new Rect(bezelR.x + 12f, bezelR.y + 12f, bezelR.width - 24f, bezelR.height - 24f);
            bool recBlink = ((int)(Time.unscaledTime * 2.2f) & 1) == 0;
            string liveUtc = System.DateTime.UtcNow.ToString("HH:mm:ss");

            if (selCam == 0)
            {
                // 2x2 Live Quad Surveillance Grid (click any feed to zoom in!)
                const float cellGap = 10f;
                float cw = (screenInner.width - cellGap) * 0.5f;
                float ch = (screenInner.height - cellGap) * 0.5f;
                for (int c = 0; c < SecurityRoomLobby.CctvCamCount; c++)
                {
                    int col = c % 2;
                    int row = c / 2;
                    Rect cellR = new Rect(screenInner.x + col * (cw + cellGap), screenInner.y + row * (ch + cellGap), cw, ch);
                    DrawChunkyBox(cellR, new Color(0.05f, 0.14f, 0.10f), 3f, 3f, 1f, false);

                    Texture2D camTex = _gm.Lobby != null ? _gm.Lobby.GetCctvCamTexture(c) : null;
                    Rect texR = new Rect(cellR.x + 3f, cellR.y + 3f, cellR.width - 6f, cellR.height - 6f);
                    if (camTex != null)
                    {
                        GUI.DrawTexture(texR, camTex, ScaleMode.StretchToFill);
                    }

                    // Phosphor camera title bar & click-to-zoom button
                    Rect hdrR = new Rect(cellR.x + 6f, cellR.y + 6f, cellR.width - 68f, 20f);
                    DrawRect(hdrR, new Color(0.05f, 0.10f, 0.08f, 0.78f));
                    DrawInkLabel(hdrR, SecurityRoomLobby.CctvCamNames[c], _microBadgeStyle, new Color(0.54f, 1.00f, 0.66f));

                    Rect subR = new Rect(cellR.x + 6f, cellR.yMax - 22f, cellR.width - 12f, 18f);
                    DrawRect(subR, new Color(0.05f, 0.10f, 0.08f, 0.72f));
                    DrawInkLabel(subR, $"{SecurityRoomLobby.CctvCamSubtitles[c]}  \u2022  {liveUtc}", _barSmallStyle, new Color(0.70f, 0.98f, 0.78f));

                    if (recBlink)
                    {
                        Rect recR = new Rect(cellR.xMax - 58f, cellR.y + 6f, 52f, 18f);
                        DrawRect(recR, new Color(0.24f, 0.04f, 0.06f, 0.85f));
                        DrawInkLabel(recR, "\u25CF REC", _barSmallStyle, ColRed);
                    }

                    if (GUI.Button(cellR, GUIContent.none, _invisibleBtnStyle))
                    {
                        _gm.SelectCctvCam(c + 1);
                    }
                }
            }
            else
            {
                // Single Zoomed Camera Feed (CAM 01..04)
                int camIdx = Mathf.Clamp(selCam - 1, 0, SecurityRoomLobby.CctvCamCount - 1);
                Rect viewR = new Rect(screenInner.x, screenInner.y, screenInner.width, screenInner.height - 42f);
                DrawChunkyBox(viewR, new Color(0.05f, 0.14f, 0.10f), 3f, 3f, 1f, false);

                Texture2D camTex = _gm.Lobby != null ? _gm.Lobby.GetCctvCamTexture(camIdx) : null;
                if (camTex != null)
                {
                    GUI.DrawTexture(new Rect(viewR.x + 4f, viewR.y + 4f, viewR.width - 8f, viewR.height - 8f), camTex, ScaleMode.StretchToFill);
                }

                Rect titleBar = new Rect(viewR.x + 10f, viewR.y + 10f, Mathf.Min(360f, viewR.width - 96f), 26f);
                DrawRect(titleBar, new Color(0.05f, 0.10f, 0.08f, 0.82f));
                DrawInkLabel(titleBar, SecurityRoomLobby.CctvCamNames[camIdx], _badgeStyle, new Color(0.58f, 1.00f, 0.68f));

                if (recBlink)
                {
                    Rect recR = new Rect(viewR.xMax - 80f, viewR.y + 10f, 68f, 24f);
                    DrawRect(recR, new Color(0.26f, 0.04f, 0.06f, 0.88f));
                    DrawInkLabel(recR, "\u25CF REC", _badgeStyle, ColRed);
                }

                Rect footBar = new Rect(viewR.x + 10f, viewR.yMax - 28f, viewR.width - 20f, 22f);
                DrawRect(footBar, new Color(0.05f, 0.10f, 0.08f, 0.80f));
                DrawInkLabel(footBar, $"{SecurityRoomLobby.CctvCamSubtitles[camIdx]}  \u2022  LIVE FEED {liveUtc} UTC",
                    _microBadgeStyle, new Color(0.74f, 1.00f, 0.82f));

                if (DrawChunkyButton(new Rect(screenInner.x + (screenInner.width - 230f) * 0.5f, viewR.yMax + 8f, 230f, 34f),
                    "RETURN TO 2\u00D72 QUAD", ColGold, ColInk, _btnSmallStyle, false, 3f, 3f))
                {
                    _gm.SelectCctvCam(0);
                }
            }
        }

        // =====================================================================
        // 2. MINIMAL GAMEPLAY HUD (Wave C Comic-Arcade Vitals & Ceremonies)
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
            const float barW = 236f;

            // 1. Chunky HP Bar with trailing white-gold damage-drain ghost bar + <25% heartbeat pulse + glossy sheen!
            float hpPct = Mathf.Clamp01(s.CurrentHp / Mathf.Max(1f, s.MaxHp));
            bool lowHp = hpPct < 0.25f && s.CurrentHp > 0f;
            string hpTxt = _gm.IsP1Downed
                ? "P1 DOWNED!"
                : $"{Mathf.CeilToInt(s.CurrentHp)}/{Mathf.CeilToInt(s.MaxHp)}";
            Rect hpRect = new Rect(leftX, curY, barW, 30f);

            Matrix4x4 prevHpMat = GUI.matrix;
            if (lowHp)
            {
                float hb = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8.5f));
                float hbScale = 1f + hb * 0.042f;
                GUIUtility.ScaleAroundPivot(new Vector2(hbScale, hbScale), hpRect.center);
                DrawRect(new Rect(hpRect.x - 4f, hpRect.y - 4f, hpRect.width + 8f, hpRect.height + 8f),
                    WithAlpha(ColRed, 0.22f + hb * 0.36f));
            }
            DrawChunkyBar(hpRect, hpPct, ColRed, hpTxt, _barLabelStyle, ColSocket, 4f, 6f,
                ghostPct: _hpGhostPct, halftoneFill: false, animatedSheen: true, flashAlpha: 0f);
            GUI.matrix = prevHpMat;
            curY += 34f;

            // 2. Contextual NanoTech Shield Strip (ONLY when > 0)
            if (s.MaxShield > 0f)
            {
                string shTxt = $"{Mathf.CeilToInt(s.CurrentShield)}/{Mathf.CeilToInt(s.MaxShield)}";
                DrawChunkyBar(new Rect(leftX, curY, barW, 16f),
                    s.CurrentShield / Mathf.Max(1f, s.MaxShield), ColCyan, shTxt, _barSmallStyle, null, 3f, 3f,
                    ghostPct: -1f, halftoneFill: false, animatedSheen: true, flashAlpha: 0f);
                curY += 20f;
            }
            else
            {
                curY += 5f;
            }

            // 3. Chunky XP Bar with golden shimmer flash + Overlapping tilted LV N Badge with elastic pop!
            float xpFlash01 = Mathf.Clamp01(_xpFlashTimer / 0.42f);
            Rect xpRect = new Rect(leftX + 36f, curY + 3f, barW - 36f, 20f);
            DrawChunkyBar(xpRect, s.CurrentXp / Mathf.Max(1f, s.XpToNextLevel), ColGreen, null, null, null, 4f, 5f,
                ghostPct: -1f, halftoneFill: false, animatedSheen: false, flashAlpha: xpFlash01);

            Rect lvBadge = new Rect(leftX, curY - 2f, 60f, 28f);
            float lvPopScale = 1f;
            if (_lvPopTimer > 0f)
            {
                float u = 1f - Mathf.Clamp01(_lvPopTimer / 0.65f);
                lvPopScale = 1f + Mathf.Sin(u * Mathf.PI * 2.5f) * Mathf.Exp(-u * 3.4f) * 0.42f;
            }
            Matrix4x4 prevLvMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-2.0f, lvBadge.center);
            GUIUtility.ScaleAroundPivot(new Vector2(lvPopScale, lvPopScale), lvBadge.center);
            if (_lvPopTimer > 0f)
            {
                float glowA = Mathf.Clamp01(_lvPopTimer / 0.65f) * 0.65f;
                DrawRect(new Rect(lvBadge.x - 4f, lvBadge.y - 4f, lvBadge.width + 8f, lvBadge.height + 8f),
                    WithAlpha(ColGold, glowA));
            }
            DrawChunkyBox(lvBadge, _lvPopTimer > 0.25f ? Color.Lerp(ColGold, Color.white, 0.35f) : ColGold, 4f, 5f, 1f, true, true,
                new Color(0.078f, 0.071f, 0.114f, 0.14f));
            DrawInkLabel(lvBadge, $"LV {s.Level}", _badgeStyle, ColInk);
            GUI.matrix = prevLvMat;
            curY += 36f;

            // 3B. Compact Cyan P2 Support HP Bar (ONLY when Local 2P Couch Co-op is active — ZERO clutter in Solo!)
            if (_gm.CoopEnabled && _gm.CoopPartner != null && _gm.CoopPartner.IsActive)
            {
                float p2Pct = Mathf.Clamp01(_gm.CoopPartner.CurrentHp / Mathf.Max(1f, _gm.CoopPartner.MaxHp));
                bool p2Down = _gm.CoopPartner.IsDowned;
                bool p2Low = !p2Down && p2Pct < 0.25f;
                string p2Txt = p2Down
                    ? "P2 DOWNED!"
                    : $"{Mathf.CeilToInt(_gm.CoopPartner.CurrentHp)}/{Mathf.CeilToInt(_gm.CoopPartner.MaxHp)}";
                Color p2Fill = p2Down
                    ? Color.Lerp(ColRed, ColOrange, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                    : (p2Low ? Color.Lerp(ColCyan, ColRed, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f)) : ColCyan);

                Rect p2BarR = new Rect(leftX + 34f, curY + 1f, barW - 34f, 22f);
                DrawChunkyBar(p2BarR, p2Pct, p2Fill, p2Txt, _barSmallStyle, ColSocket, 3f, 4f,
                    ghostPct: _p2HpGhostPct, halftoneFill: false, animatedSheen: true, flashAlpha: 0f);

                Rect p2Tag = new Rect(leftX, curY - 1f, 40f, 26f);
                DrawChunkyBox(p2Tag, p2Down ? ColRed : ColCyan, 3f, 4f, 1f, true);
                DrawInkLabel(p2Tag, "P2", _badgeStyle, p2Down ? Color.white : ColInk);
                curY += 32f;
            }

            // 4. Contextual Segway Battery Pill (ONLY when mounted)
            if (_gm.Segways != null && _gm.Segways.IsMounted && _gm.Segways.MountedSegway != null)
            {
                var mounted = _gm.Segways.MountedSegway;
                float pct = mounted.BatteryPercent;
                bool lowBat = pct < (_gm.Segways.Config != null ? _gm.Segways.Config.lowBatteryThreshold : 15f);
                bool blink = lowBat && Mathf.Sin(Time.unscaledTime * 14f) > 0f;
                Color batCol = SegwayManager.GetBatteryColor(pct, mounted.IsDead);

                Rect segPill = new Rect(leftX, curY, 156f, 32f);
                DrawChunkyBox(segPill, blink ? ColRed : ColCream, 4f, 5f);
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
                DrawChunkyBox(scoreRect, otFill, 4f, 6f, 1f, true, true, new Color(0.078f, 0.071f, 0.114f, 0.18f));
                DrawOutlinedLabel(scoreRect, $"OT {mins:00}:{secs:00}  \u2620 {s.Kills}", _pillStyle, ColGold, ColInk, 2);
            }
            else
            {
                DrawChunkyBox(scoreRect, ColCream, 4f, 6f);
                DrawInkLabel(scoreRect, $"{mins:00}:{secs:00}  \u2620 {s.Kills}", _pillStyle, ColInk);
            }

            // Compact Stage Indicator pill cleanly tucked to the left of Score Pill
            var biome = _gm.CurrentBiome;
            string stgShort = biome != null && !string.IsNullOrEmpty(biome.shortName) ? biome.shortName : "MALL";
            string tierSuffix = s.ShiftTier > 1 ? $" \u2022 T{s.ShiftTier}" : "";
            string dailySuffix = s.IsDailyShift ? " \u2022 DAILY" : "";
            string stgLabel = $"STG {_gm.CurrentStageIndex}/4 \u2022 {stgShort}{tierSuffix}{dailySuffix}";
            float stgW = Mathf.Clamp(stgLabel.Length * 7.6f + 22f, 120f, 240f);
            if (scoreRect.x - stgW - 10f > 268f)
            {
                Color stgFill = s.IsDailyShift ? ColOrange : (biome != null ? biome.accentColor : ColCyan);
                Rect stgRect = new Rect(scoreRect.x - stgW - 8f, 18f, stgW, 32f);
                DrawTiltedStamp(stgRect, -1.0f, stgFill, stgLabel, _microBadgeStyle, ColInk, 3f, 4f);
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

            // Spec 031: Compact gold Flash-Sale countdown pill tucked neatly under minimap edge when active!
            float rightEdgeNextY = mealsRect.yMax + 6f;
            if (_gm.MallEvents != null && _gm.MallEvents.HasActiveFlashSale)
            {
                float fsPulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.5f);
                int fsSec = Mathf.CeilToInt(_gm.MallEvents.ActiveTimeRemaining);
                bool urgent = fsSec <= 10;
                Color fsFill = urgent
                    ? Color.Lerp(ColOrange, ColRed, fsPulse)
                    : Color.Lerp(ColGold, new Color(1.00f, 0.90f, 0.36f), fsPulse * 0.45f);
                Rect fsRect = new Rect(mapRect.x, rightEdgeNextY, mapSize, 24f);
                DrawChunkyBox(fsRect, fsFill, 3f, 3f, 0.98f, false);
                DrawInkLabel(fsRect, $"FLASH SALE \u00B7 {fsSec}S", _microBadgeStyle, urgent ? Color.white : ColInk);
                rightEdgeNextY = fsRect.yMax + 6f;
            }

            // Wave J (Spec 035 / T-038): Tilted hand-inked Arcade Kill-Combo sticker (strictly hidden when ComboCount < 5!)
            DrawComboSticker(s, mapRect.x, rightEdgeNextY + 2f, mapSize);

            // --- TOP-CENTER (Contextual ONLY): Boss HP Bar (Skull/Crown + Crimson Halftone + Ghost Bar), Active Shutter Bar, PA Banner, Brief Toast ---
            float centerTopY = 16f;
            if (_gm.Horde != null && _gm.Horde.ActiveBossIndex >= 0 &&
                _gm.Horde.ActiveBossIndex < _gm.Horde.Zombies.Length)
            {
                var boss = _gm.Horde.Zombies[_gm.Horde.ActiveBossIndex];
                float bw = Mathf.Min(388f, w - 470f);
                if (bw >= 200f)
                {
                    float bx = (w - bw) * 0.5f + 12f;
                    Color barCol = boss.IsStageBoss
                        ? new Color(0.94f, 0.12f, 0.22f)
                        : (boss.IsMastermind ? new Color(0.82f, 0.14f, 0.92f) : ColRed);
                    string bossTitle = boss.IsStageBoss
                        ? $"STAGE {_gm.CurrentStageIndex} BOSS \u2022 {boss.DisplayName.ToUpper()}"
                        : boss.DisplayName.ToUpper();

                    // Tilted comic Boss Title Stamp
                    float stampW = Mathf.Clamp(bossTitle.Length * 8.4f + 26f, 160f, bw);
                    Rect titleStampR = new Rect(bx + (bw - stampW) * 0.5f, centerTopY - 3f, stampW, 22f);
                    DrawTiltedStamp(titleStampR, -1.2f, ColInk, bossTitle, _microBadgeStyle, ColGold, 2f, 3f);

                    // Boss HP bar with crimson halftone fill + trailing white-gold damage-drain ghost bar
                    Rect bossBarR = new Rect(bx, centerTopY + 21f, bw, 28f);
                    DrawChunkyBar(bossBarR, boss.Hp / Mathf.Max(1f, boss.MaxHp), barCol,
                        $"{Mathf.CeilToInt(boss.Hp)} / {Mathf.CeilToInt(boss.MaxHp)} HP", _barLabelStyle,
                        ColSocket, 4f, 6f, ghostPct: _bossGhostPct, halftoneFill: true, animatedSheen: true, flashAlpha: 0f);

                    // Dramatic Skull/Crown Medallion overlapping left edge of Boss HP bar
                    Rect skullR = new Rect(bx - 26f, centerTopY + 10f, 46f, 46f);
                    DrawChunkyFramedBox(skullR, ColSocket, ColGold, 3f, 3f, 4f);
                    Texture2D skullTex = IconGenerator.GetBossSkullCrownTexture();
                    if (skullTex != null)
                    {
                        GUI.DrawTexture(new Rect(skullR.x + 3f, skullR.y + 3f, skullR.width - 6f, skullR.height - 6f), skullTex);
                    }

                    centerTopY += 60f;
                }
            }

            centerTopY = DrawActiveShutterBar(w, centerTopY);
            if (_gm.HackJobBannerTimer <= 0f && _gm.StageTitleCardTimer <= 0f)
            {
                centerTopY = DrawMallPaBanner(w, centerTopY);
                DrawTopCenterToast(w, centerTopY);
            }

            // --- BOTTOM-LEFT: Compact Loadout Dock (2 Weapons + 4 Items + Contextual Pickups) ---
            DrawLoadoutDock(s, h);

            // --- CONTEXTUAL WORLD TAGS, FLOATING DAMAGE/CRIT POPUPS & BOTTOM-CENTER [F] INTERACT STICKER ---
            DrawFloatingDamagePopups();
            DrawCoopWorldBadges();
            DrawWorldSegwayTags();
            DrawInteractSticker(w, h);

            // --- WAVE C & WAVE I JUICY CEREMONIES: HACKJOB FORGE, STAGE TITLE CARD & COMIC BOSS INTRO STRIP ---
            DrawHackJobForgeBanner(w, h);
            DrawStageTitleCard(w, h);
            DrawBossIntroStrip(w, h);

            // --- MAX-DIFFICULTY 4-DOOR BREACH IMPACT BANNER ---
            DrawAllDoorsMegaBanner(w, h);
        }

        private void DrawLoadoutDock(RunStats s, float screenH)
        {
            const float dockX = 18f;
            const float weaponSize = 60f;
            const float weaponGap = 10f;
            const float itemSize = 48f;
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
                float stripTopY = weaponY - 12f - rows * (chipH + 5f);

                for (int i = 0; i < s.PickupOrder.Count; i++)
                {
                    PickupId pid = s.PickupOrder[i];
                    int stacks = s.GetPickupStacks(pid);
                    int col = i % perRow;
                    int row = i / perRow;
                    Rect cr = new Rect(dockX + col * (chipW + chipGap), stripTopY + row * (chipH + 5f), chipW, chipH);
                    DrawChunkyBox(cr, ColCream, 3f, 4f);
                    GUI.DrawTexture(new Rect(cr.x + 4f, cr.y + 4f, 20f, 20f), IconGenerator.GetPickupIcon(pid));
                    DrawInkLabel(new Rect(cr.x + 25f, cr.y + 4f, 26f, 20f), $"\u00D7{stacks}", _microBadgeStyle, ColInk);
                }
            }

            // 2 Chunky Square Weapon Slots (with Purple/Orange rarity glow bursts & HackJob animated golden spark border!)
            for (int slot = 0; slot < RunStats.MaxWeaponSlots; slot++)
            {
                Rect wr = new Rect(dockX + slot * (weaponSize + weaponGap), weaponY, weaponSize, weaponSize);
                if (slot < s.Weapons.Count)
                {
                    var eq = s.Weapons[slot];
                    Rarity dispRar = _gm.GetWeaponDisplayRarity(eq.Data.id);
                    Color frameCol = eq.IsHackJob
                        ? ColOrange
                        : (dispRar >= Rarity.Good ? RarityColors.GetColor(dispRar) : eq.ActiveColor);

                    DrawRarityGlowAndSparks(wr, dispRar, eq.IsHackJob, slot * 1.3f);
                    DrawChunkyFramedBox(wr, ColSocket, frameCol, 4f, 3f, 6f);
                    GUI.DrawTexture(new Rect(wr.x + 7f, wr.y + 7f, wr.width - 14f, wr.height - 14f),
                        IconGenerator.GetWeaponIcon(eq.Data.id, eq.IsHackJob));

                    if (eq.IsHackJob)
                    {
                        Rect hjTag = new Rect(wr.x + 2f, wr.y + 2f, 22f, 14f);
                        DrawChunkyBox(hjTag, ColGold, 2f, 0f, 1f, false);
                        DrawInkLabel(hjTag, "HJ", _microBadgeStyle, ColInk);
                    }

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

            // 4 Compact Square Item Slots (with Purple/Orange rarity glow bursts & HackJob animated golden spark border!)
            float itemsStartX = dockX + RunStats.MaxWeaponSlots * (weaponSize + weaponGap) + 10f;
            for (int slot = 0; slot < RunStats.MaxItemSlots; slot++)
            {
                Rect ir = new Rect(itemsStartX + slot * (itemSize + itemGap), itemY, itemSize, itemSize);
                if (slot < s.EquippedItems.Count)
                {
                    var eq = s.EquippedItems[slot];
                    Rarity dispRar = _gm.GetItemDisplayRarity(eq.Data.id, eq.Data.rarity);
                    Color frameCol = eq.IsHackJob ? ColOrange : RarityColors.GetColor(dispRar);

                    DrawRarityGlowAndSparks(ir, dispRar, eq.IsHackJob, 2.6f + slot * 1.1f);
                    DrawChunkyFramedBox(ir, ColSocket, frameCol, 4f, 3f, 6f);
                    GUI.DrawTexture(new Rect(ir.x + 6f, ir.y + 6f, ir.width - 12f, ir.height - 12f),
                        IconGenerator.GetItemIcon(eq.Data.id));

                    // Bold LV.N corner badge
                    Rect lvR = new Rect(ir.xMax - 32f, ir.yMax - 17f, 30f, 15f);
                    DrawChunkyBox(lvR, eq.IsHackJob ? ColGold : ColCream, 2f, 0f, 1f, false);
                    DrawInkLabel(lvR, $"LV.{eq.Level}", _microBadgeStyle, ColInk);

                    // Tiny baby count pip for GOD'S GIFT when > 1 baby, else HJ tag for evolved items
                    if (eq.Data.id == ItemId.GodsGift && s.GodsGiftBabyCount > 1)
                    {
                        Rect pipR = new Rect(ir.x + 2f, ir.y + 2f, 22f, 14f);
                        DrawChunkyBox(pipR, ColGold, 2f, 0f, 1f, false);
                        DrawInkLabel(pipR, $"{s.GodsGiftBabyCount}x", _microBadgeStyle, ColInk);
                    }
                    else if (eq.IsHackJob)
                    {
                        Rect hjTag = new Rect(ir.x + 2f, ir.y + 2f, 20f, 13f);
                        DrawChunkyBox(hjTag, ColGold, 2f, 0f, 1f, false);
                        DrawInkLabel(hjTag, "HJ", _barSmallStyle, ColInk);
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
            DrawChunkyBox(r, ColSocket, 4f, 5f, 0.85f, false);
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

        private float DrawMallPaBanner(float screenW, float topY)
        {
            var events = _gm.MallEvents;
            if (events == null || !events.PaBannerActive || string.IsNullOrEmpty(events.PaBannerBody))
                return topY;

            float dur = MallEventManager.PaBannerDurationSec;
            float elapsed = dur - events.PaBannerTimer;
            float inT = Mathf.Clamp01(elapsed / 0.18f);
            float outT = Mathf.Clamp01(events.PaBannerTimer / 0.35f);
            float alpha = inT * outT;

            float maxW = Mathf.Max(260f, screenW - 470f);
            float bw = Mathf.Clamp(events.PaBannerBody.Length * 9.2f + 48f, 260f, Mathf.Min(490f, maxW));
            const float bh = 54f;
            float bx = (screenW - bw) * 0.5f;
            float by = topY + 4f - (1f - inT) * 18f;
            Rect r = new Rect(bx, by, bw, bh);

            Color accent = events.PaBannerIsEnding
                ? ColOrange
                : (events.PaBannerIsClaimed ? ColGreen : new Color(0.96f, 0.14f, 0.54f));
            Color headerBg = events.PaBannerIsEnding ? ColSocket : ColInk;

            Matrix4x4 prevMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-1.1f, r.center);

            // Hand-inked comic PA ticker box with subtle halftone sheen
            DrawChunkyFramedBox(r, ColCream, accent, 4f, 3f, 5f, alpha);
            DrawHalftoneOverlay(new Rect(r.x + 7f, r.y + 7f, r.width - 14f, r.height - 14f), WithAlpha(ColGold, 0.22f * alpha), 24f);

            // Tilted header badge ("MALL PA · FLASH SALE")
            float hdrW = Mathf.Clamp(events.PaBannerHeader.Length * 7.8f + 22f, 138f, bw - 24f);
            Rect hdrR = new Rect(r.x + 12f, r.y - 10f, hdrW, 20f);
            DrawChunkyBox(hdrR, headerBg, 2f, 2f, alpha, false);
            DrawInkLabel(hdrR, events.PaBannerHeader, _microBadgeStyle, WithAlpha(ColGold, alpha));

            // Bold PA intercom ticker copy
            DrawInkLabel(new Rect(r.x + 12f, r.y + 15f, r.width - 24f, r.height - 20f),
                events.PaBannerBody, _badgeStyle, WithAlpha(ColInk, alpha));

            GUI.matrix = prevMat;
            return topY + bh + 12f;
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

            DrawChunkyFramedBox(tr, ColCream, accent, 4f, 3f, 5f, alpha);
            DrawInkLabel(new Rect(tr.x + 10f, tr.y + 4f, tr.width - 20f, tr.height - 8f),
                msg, _badgeStyle, WithAlpha(ColInk, alpha));
        }

        private static bool IsSuppressedBannerText(string text)
        {
            if (string.IsNullOrEmpty(text)) return true;
            return text.IndexOf("enters Mall #", System.StringComparison.OrdinalIgnoreCase) >= 0;
        }

        // =====================================================================
        // 2B. WAVE C JUICY CEREMONIES: HACKJOB FORGE STARBURST & STAGE TITLE CARD
        // =====================================================================
        private void DrawHackJobForgeBanner(float w, float h)
        {
            if (_gm.HackJobBannerTimer <= 0f) return;

            float dur = GameManager.HackJobBannerDuration;
            float elapsed = dur - _gm.HackJobBannerTimer;
            float inT = Mathf.Clamp01(elapsed / 0.22f);
            float outT = Mathf.Clamp01(_gm.HackJobBannerTimer / 0.35f);
            float alpha = inT * outT;
            float popScale = 1f + Mathf.Sin(inT * Mathf.PI) * 0.14f;

            float bannerW = Mathf.Clamp(470f, 320f, w - 64f);
            float bannerH = 84f;
            float bx = (w - bannerW) * 0.5f;
            float by = 78f - (1f - inT) * 28f;
            Rect r = new Rect(bx, by, bannerW, bannerH);

            Matrix4x4 prevMat = GUI.matrix;
            Vector2 pivot = r.center;
            GUIUtility.RotateAroundPivot(-1.5f, pivot);
            GUIUtility.ScaleAroundPivot(new Vector2(popScale, popScale), pivot);

            // Animated radial comic starburst ribbons behind the banner!
            for (int ray = 0; ray < 8; ray++)
            {
                float ang = ray * 22.5f + elapsed * 38f;
                Matrix4x4 rayPrev = GUI.matrix;
                GUIUtility.RotateAroundPivot(ang, new Vector2(r.x + 48f, r.center.y));
                Color rayCol = (ray % 2 == 0) ? ColGold : ColOrange;
                DrawRect(new Rect(r.x - 10f, r.center.y - 6f, 116f, 12f), WithAlpha(rayCol, alpha * 0.65f));
                GUI.matrix = rayPrev;
            }

            // Double-ringed comic ribbon with orange/gold halftone backdrop
            DrawChunkyFramedBox(r, ColCream, ColOrange, 4f, 5f, 7f, alpha);
            Rect innerFill = new Rect(r.x + 9f, r.y + 9f, r.width - 18f, r.height - 18f);
            DrawHalftoneOverlay(innerFill, WithAlpha(ColOrange, 0.22f * alpha), 28f);

            // Oversized evolved HackJob icon medallion on left
            Rect iconBox = new Rect(r.x + 14f, r.y + 10f, 64f, 64f);
            DrawChunkyFramedBox(iconBox, ColSocket, ColGold, 3f, 3f, 4f, alpha);
            Texture2D iconTex = _gm.HackJobBannerIsItem
                ? IconGenerator.GetItemIcon(_gm.HackJobBannerItemId)
                : IconGenerator.GetWeaponIcon(_gm.HackJobBannerWeaponId, true);
            if (iconTex != null)
            {
                Color prevGui = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(iconBox.x + 5f, iconBox.y + 5f, iconBox.width - 10f, iconBox.height - 10f), iconTex);
                GUI.color = prevGui;
            }

            // Bold comic starburst kicker + evolved HackJob name
            float textX = iconBox.xMax + 12f;
            float textW = r.xMax - textX - 14f;
            Rect kickerR = new Rect(textX, r.y + 12f, Mathf.Min(166f, textW), 20f);
            DrawChunkyBox(kickerR, ColRed, 2f, 2f, alpha, false);
            DrawInkLabel(kickerR, "HACKJOB FORGED!", _microBadgeStyle, WithAlpha(ColGold, alpha));

            DrawOutlinedLabel(new Rect(textX, r.y + 33f, textW, 28f),
                _gm.HackJobBannerName, _cardTitleStyle, ColGold, ColInk, 2, alpha);
            DrawInkLabel(new Rect(textX, r.y + 58f, textW, 16f),
                _gm.HackJobBannerSubtitle, _microBadgeStyle, WithAlpha(ColInk, alpha));

            // Flying comic spark & duct-tape confetti flecks around the banner
            for (int sp = 0; sp < 10; sp++)
            {
                float seed = sp * 1.73f;
                float dist = 16f + elapsed * (55f + (sp % 3) * 28f);
                float sx = (sp < 5 ? r.x : r.xMax) + Mathf.Cos(seed + elapsed * 3f) * dist * 0.55f;
                float sy = r.center.y + Mathf.Sin(seed * 2.1f) * dist * 0.45f;
                float sz = 6f + (sp % 3) * 2f;
                Color spCol = (sp % 3 == 0) ? ColGold : (sp % 3 == 1 ? Color.white : new Color(0.76f, 0.78f, 0.84f));
                DrawRect(new Rect(sx - sz * 0.5f - 1f, sy - sz * 0.5f - 1f, sz + 2f, sz + 2f), WithAlpha(ColInk, alpha));
                DrawRect(new Rect(sx - sz * 0.5f, sy - sz * 0.5f, sz, sz), WithAlpha(spCol, alpha));
            }

            GUI.matrix = prevMat;
        }

        private void DrawStageTitleCard(float w, float h)
        {
            if (_gm.StageTitleCardTimer <= 0f) return;

            float dur = GameManager.StageTitleCardDuration;
            float elapsed = dur - _gm.StageTitleCardTimer;
            float inT = Mathf.Clamp01(elapsed / 0.24f);
            float outT = Mathf.Clamp01(_gm.StageTitleCardTimer / 0.30f);
            float alpha = inT * outT;
            float slideX = (1f - inT) * -90f + (1f - outT) * 90f;

            float bandH = 104f;
            float bandY = h * 0.24f;
            Rect bandR = new Rect(-10f + slideX, bandY, w + 20f, bandH);

            // Hard comic drop shadow + thick ink ribbon + dark comic slate fill
            DrawRect(new Rect(bandR.x, bandR.y + 8f, bandR.width, bandR.height), WithAlpha(ColInk, alpha * 0.95f));
            DrawRect(bandR, WithAlpha(ColInk, alpha));
            Rect coreR = new Rect(bandR.x, bandR.y + 6f, bandR.width, bandR.height - 12f);
            DrawRect(coreR, WithAlpha(ColSocket, alpha * 0.97f));

            // Accent halftone stripes top & bottom
            Color accent = _gm.StageTitleCardAccent;
            DrawRect(new Rect(coreR.x, coreR.y, coreR.width, 10f), WithAlpha(accent, alpha));
            DrawRect(new Rect(coreR.x, coreR.yMax - 10f, coreR.width, 10f), WithAlpha(accent, alpha));
            DrawHalftoneOverlay(coreR, WithAlpha(accent, 0.22f * alpha), 26f);

            // Biome icon medallion + Headline centered in band
            const float icoSz = 66f;
            float contentW = Mathf.Min(w - 64f, 680f);
            float startX = (w - contentW) * 0.5f + slideX;
            Rect icoR = new Rect(startX, bandY + (bandH - icoSz) * 0.5f, icoSz, icoSz);
            DrawChunkyFramedBox(icoR, ColSocket, accent, 3f, 3f, 4f, alpha);
            Texture2D bioTex = IconGenerator.GetBiomeIcon(_gm.StageTitleCardBiome);
            if (bioTex != null)
            {
                Color prevGui = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(icoR.x + 5f, icoR.y + 5f, icoR.width - 10f, icoR.height - 10f), bioTex);
                GUI.color = prevGui;
            }

            float textX = icoR.xMax + 18f;
            float textW = Mathf.Max(220f, contentW - icoSz - 24f);
            _headerStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(w * 0.025f), 20, 32);
            DrawOutlinedLabel(new Rect(textX, bandY + 18f, textW, 40f),
                _gm.StageTitleCardHeadline, _headerStyle, ColGold, ColInk, 3, alpha);
            _headerStyle.fontSize = 32;

            DrawOutlinedLabel(new Rect(textX, bandY + 58f, textW, 24f),
                $"\u2605  {_gm.StageTitleCardSubtitle}  \u2605", _badgeStyle, ColCream, ColInk, 2, alpha);
        }

        private void DrawBossIntroStrip(float w, float h)
        {
            if (_bossIntroTimer <= 0f || string.IsNullOrEmpty(_bossIntroName)) return;

            float dur = BossIntroStripDuration;
            float elapsed = dur - _bossIntroTimer;
            float inT = Mathf.Clamp01(elapsed / 0.18f);
            float outT = Mathf.Clamp01(_bossIntroTimer / 0.28f);
            float alpha = inT * outT;
            float slideX = (1f - inT) * 110f - (1f - outT) * 90f;
            float popScale = 1f + Mathf.Sin(inT * Mathf.PI) * 0.08f;

            Color accent;
            switch (_bossIntroStageIndex)
            {
                case 2:  accent = new Color(0.92f, 0.14f, 0.20f); break; // Crimson Mega-Santa
                case 3:  accent = new Color(0.97f, 0.80f, 0.12f); break; // Hazard Yellow Colossus
                case 4:  accent = new Color(0.18f, 0.80f, 1.00f); break; // Electric-Blue Shift Warden
                default: accent = new Color(0.66f, 0.14f, 0.26f); break; // Maroon Mall Manager
            }

            float stripW = Mathf.Clamp(560f, 340f, w - 56f);
            const float stripH = 88f;
            float sx = (w - stripW) * 0.5f + slideX;
            float sy = h * 0.16f;
            Rect r = new Rect(sx, sy, stripW, stripH);

            Matrix4x4 prevMat = GUI.matrix;
            Vector2 pivot = r.center;
            GUIUtility.RotateAroundPivot(-1.8f, pivot);
            GUIUtility.ScaleAroundPivot(new Vector2(popScale, popScale), pivot);

            // Hard comic drop shadow + thick ink ribbon + deep slate core + halftone accent bars
            DrawRect(new Rect(r.x + 6f, r.y + 8f, r.width, r.height), WithAlpha(ColInk, alpha * 0.94f));
            DrawRect(r, WithAlpha(ColInk, alpha));
            Rect inner = new Rect(r.x + 5f, r.y + 5f, r.width - 10f, r.height - 10f);
            DrawRect(inner, WithAlpha(ColSocket, alpha * 0.97f));
            DrawRect(new Rect(inner.x, inner.y, inner.width, 8f), WithAlpha(accent, alpha));
            DrawRect(new Rect(inner.x, inner.yMax - 8f, inner.width, 8f), WithAlpha(ColGold, alpha));
            DrawHalftoneOverlay(inner, WithAlpha(accent, 0.22f * alpha), 24f);

            // Skull/Crown boss medallion on left
            Rect badgeR = new Rect(inner.x + 12f, inner.y + 12f, 54f, 54f);
            DrawChunkyFramedBox(badgeR, ColInk, ColGold, 3f, 2f, 3f, alpha);
            Texture2D skullTex = IconGenerator.GetBossSkullCrownTexture();
            if (skullTex != null)
            {
                Color prevGui = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                GUI.DrawTexture(new Rect(badgeR.x + 4f, badgeR.y + 4f, badgeR.width - 8f, badgeR.height - 8f), skullTex);
                GUI.color = prevGui;
            }

            // Stage Boss stamp kicker + Giant Boss Name + Punchy Tagline
            float textX = badgeR.xMax + 14f;
            float textW = inner.xMax - textX - 14f;
            Rect kickerR = new Rect(textX, inner.y + 10f, Mathf.Min(156f, textW), 18f);
            DrawChunkyBox(kickerR, ColRed, 2f, 2f, alpha, false);
            DrawInkLabel(kickerR, $"STAGE {_bossIntroStageIndex} BOSS", _microBadgeStyle, WithAlpha(ColGold, alpha));

            DrawOutlinedLabel(new Rect(textX, inner.y + 28f, textW, 28f),
                _bossIntroName, _cardTitleStyle, ColGold, ColInk, 2, alpha);
            DrawOutlinedLabel(new Rect(textX, inner.y + 54f, textW, 20f),
                $"\"{_bossIntroTagline}\"", _badgeStyle, ColCream, ColInk, 2, alpha);

            GUI.matrix = prevMat;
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

            // Punchy comic screen-space shake over the first 1.0s (scaled by ShakeScale setting; 0% = rock steady!)
            float shakeScale = _gm.Meta != null ? Mathf.Clamp01(_gm.Meta.ShakeScale) : 1.0f;
            float shakeFactor = Mathf.Clamp01(1f - elapsed / 1.0f);
            float shakeMag = shakeFactor * shakeFactor * 14f * shakeScale;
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

        /// <summary>
        /// Wave J (Spec 035 / T-038): Compact tilted hand-inked Arcade Kill-Combo sticker tucked cleanly
        /// under the minimap & Flash-Sale pill. Strictly hidden when ComboCount < 5; zero banned copy!
        /// </summary>
        private void DrawComboSticker(RunStats s, float rightX, float topY, float width)
        {
            if (s == null || s.ComboCount < RunStats.ComboVisibleMinCount) return;

            int count = s.ComboCount;
            string text = RunStats.FormatComboStickerText(count);
            if (string.IsNullOrEmpty(text)) return;

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 7.5f);
            Color fillCol;
            Color txtCol = ColInk;
            if (count >= 70)
            {
                fillCol = Color.Lerp(ColGold, ColCyan, pulse);
            }
            else if (count >= 35)
            {
                fillCol = new Color(0.95f, 0.22f, 0.64f); // Hot Magenta
                txtCol = Color.white;
            }
            else if (count >= 15)
            {
                fillCol = ColOrange; // Tangerine Orange
            }
            else
            {
                fillCol = ColGold; // Warm Gold
            }

            float stickerW = Mathf.Max(width, count >= 70 ? 186f : 156f);
            float stickerX = (rightX + width) - stickerW;
            const float stickerH = 38f;
            Rect r = new Rect(stickerX, topY, stickerW, stickerH);

            float popFrac = _gm != null ? Mathf.Clamp01(_gm.ComboPopTimer / 0.24f) : 0f;
            float popScale = 1f + Mathf.Sin(popFrac * Mathf.PI) * 0.14f;

            Matrix4x4 prevMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-2.4f, r.center);
            GUIUtility.ScaleAroundPivot(new Vector2(popScale, popScale), r.center);

            DrawChunkyBox(r, fillCol, 3f, 4f, 0.98f, false);
            DrawHalftoneStrip(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, 8f), Color.white, 0.20f);
            Rect labelR = new Rect(r.x + 4f, r.y + 3f, r.width - 8f, r.height - 13f);
            if (txtCol == Color.white)
            {
                DrawOutlinedLabel(labelR, text, _badgeStyle, Color.white, ColInk, 2);
            }
            else
            {
                DrawInkLabel(labelR, text, _badgeStyle, ColInk);
            }

            // Razor-thin comic decay bar along bottom edge of sticker
            float decayFrac = Mathf.Clamp01(s.ComboTimer / RunStats.ComboDecayDuration);
            Rect trackR = new Rect(r.x + 6f, r.yMax - 9f, r.width - 12f, 5f);
            DrawRect(trackR, ColInk);
            if (decayFrac > 0.01f)
            {
                Color barCol = decayFrac < 0.28f ? ColRed : (count >= 35 ? ColGold : ColCream);
                DrawRect(new Rect(trackR.x + 1f, trackR.y + 1f, (trackR.width - 2f) * decayFrac, trackR.height - 2f), barCol);
            }
            GUI.matrix = prevMat;

            // Brief comic Mall Bucks milestone pop badge directly below sticker
            if (_gm != null && _gm.ComboMilestoneTimer > 0f && !string.IsNullOrEmpty(_gm.ComboMilestoneText))
            {
                Rect mRect = new Rect(stickerX + 8f, r.yMax + 5f, stickerW - 16f, 22f);
                DrawTiltedStamp(mRect, 1.8f, ColBucks, _gm.ComboMilestoneText, _microBadgeStyle, ColInk, 2f, 2f);
            }
        }

        private void DrawFloatingDamagePopups()
        {
            if (_gm != null && _gm.Meta != null && !_gm.Meta.ShowDamageNumbers) return;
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
                Rect r = new Rect(gx - 48f, gy - 16f, 96f, 32f);
                if (p.IsCrit)
                {
                    DrawOutlinedLabel(r, p.Text, _critPopupStyle, ColGold, ColInk, 2, alpha);
                }
                else if (p.IsHighGround)
                {
                    DrawOutlinedLabel(r, p.Text, _dmgPopupStyle, ColGold, ColInk, 2, alpha);
                }
                else
                {
                    DrawOutlinedLabel(r, p.Text, _dmgPopupStyle, ColCream, ColInk, 1, alpha);
                }
            }
        }

        private void DrawCoopWorldBadges()
        {
            if (!_gm.CoopEnabled || _gm.CoopPartner == null || !_gm.CoopPartner.IsActive) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            int reviveCost = _gm.CurrentReviveCost;
            bool canAfford = _gm.Meta != null && _gm.Meta.MallBucks >= reviveCost;
            bool highContrast = _gm.Meta != null && _gm.Meta.HighContrastTelegraphs;
            string fGlyph = GetGlyph("interact");
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f);

            // 1. Cyan P2 overhead badge (or pulsing downed revive prompt over P2!)
            Vector3 p2Head = _gm.CoopPartner.transform.position + Vector3.up * (_gm.CoopPartner.IsDowned ? 1.85f : 2.28f);
            Vector3 sp2 = cam.WorldToScreenPoint(p2Head);
            if (sp2.z > 0.1f)
            {
                float gx = sp2.x;
                float gy = Screen.height - sp2.y;
                if (gx >= -80f && gx <= Screen.width + 80f && gy >= -30f && gy <= Screen.height + 30f)
                {
                    if (_gm.CoopPartner.IsDowned)
                    {
                        string lbl = canAfford
                            ? $"P2 DOWN  \u2022  {fGlyph} REVIVE \u2014 \uD83D\uDCB5 {reviveCost}"
                            : $"P2 DOWN  \u2022  NOT ENOUGH \uD83D\uDCB5 (NEED {reviveCost})";
                        float bw = Mathf.Clamp(lbl.Length * 7.6f + 22f, 180f, 300f);
                        Rect r = new Rect(gx - bw * 0.5f, gy - 14f, bw, 26f);
                        Color fill = highContrast
                            ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, pulse * 0.5f)
                            : (canAfford ? Color.Lerp(ColGold, ColCyan, pulse * 0.5f) : Color.Lerp(ColRed, ColOrange, pulse * 0.4f));
                        DrawChunkyBox(r, fill, 3f, 3f, 0.98f, false);
                        DrawInkLabel(r, lbl, _microBadgeStyle, (canAfford || highContrast) ? ColInk : Color.white);
                    }
                    else
                    {
                        Rect r = new Rect(gx - 18f, gy - 10f, 36f, 18f);
                        DrawChunkyBox(r, ColCyan, 2f, 2f, 0.94f, false);
                        DrawInkLabel(r, "P2", _microBadgeStyle, ColInk);
                    }
                }
            }

            // 2. Pulsing downed revive prompt over P1 if P1 is downed!
            if (_gm.Player != null && _gm.Player.IsDowned)
            {
                Vector3 p1Head = _gm.Player.transform.position + Vector3.up * 1.85f;
                Vector3 sp1 = cam.WorldToScreenPoint(p1Head);
                if (sp1.z > 0.1f)
                {
                    float gx = sp1.x;
                    float gy = Screen.height - sp1.y;
                    if (gx >= -80f && gx <= Screen.width + 80f && gy >= -30f && gy <= Screen.height + 30f)
                    {
                        string lbl = canAfford
                            ? $"P1 DOWN  \u2022  {fGlyph}/[H] REVIVE \u2014 \uD83D\uDCB5 {reviveCost}"
                            : $"P1 DOWN  \u2022  NOT ENOUGH \uD83D\uDCB5 (NEED {reviveCost})";
                        float bw = Mathf.Clamp(lbl.Length * 7.6f + 22f, 180f, 310f);
                        Rect r = new Rect(gx - bw * 0.5f, gy - 14f, bw, 26f);
                        Color fill = highContrast
                            ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, pulse * 0.5f)
                            : (canAfford ? Color.Lerp(ColGold, ColCyan, pulse * 0.5f) : Color.Lerp(ColRed, ColOrange, pulse * 0.4f));
                        DrawChunkyBox(r, fill, 3f, 3f, 0.98f, false);
                        DrawInkLabel(r, lbl, _microBadgeStyle, (canAfford || highContrast) ? ColInk : Color.white);
                    }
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

            string fGlyph = GetGlyph("interact");
            string prompt = null;
            Color fill = ColGold;

            // Priority 0 (2P Co-op): Revive downed ally within 3.5u!
            if (_gm.CoopEnabled && _gm.CanReviveDownedAlly(out int downedNum, out int reviveCost, out bool canAffordRevive, out _))
            {
                if (canAffordRevive)
                {
                    prompt = downedNum == 2
                        ? $"{fGlyph} REVIVE P2 \u2014 \uD83D\uDCB5 {reviveCost}"
                        : $"{fGlyph}/[H] REVIVE P1 \u2014 \uD83D\uDCB5 {reviveCost}";
                    fill = ColCyan;
                }
                else
                {
                    prompt = $"NOT ENOUGH \uD83D\uDCB5 (NEED {reviveCost})";
                    fill = ColRed;
                }
            }
            // Priority 1: Segway ride / park
            else if (_gm.Segways != null && !string.IsNullOrEmpty(_gm.Segways.InteractPrompt))
            {
                if (_gm.Segways.IsMounted)
                {
                    prompt = $"{fGlyph} PARK";
                    fill = ColCyan;
                }
                else if (_gm.Segways.NearestMountableSegway != null)
                {
                    int pct = Mathf.RoundToInt(_gm.Segways.NearestMountableSegway.BatteryPercent);
                    prompt = $"{fGlyph} RIDE {pct}%";
                    fill = ColGold;
                }
                else
                {
                    prompt = _gm.Segways.InteractPrompt.ToUpper().Replace("[F]", fGlyph);
                }
            }
            // Priority 2: Active Flash-Sale Register Crate ([F]/[X] P1 / [H] or Gamepad X P2 -> opens P1 High-Rarity Draft!)
            else if (_gm.MallEvents != null && _gm.MallEvents.HasActiveFlashSale && _gm.MallEvents.IsPlayerNearCrate)
            {
                prompt = _gm.CoopEnabled ? $"{fGlyph}/[H] FLASH SALE CRATE" : $"{fGlyph} FLASH SALE CRATE";
                fill = ColGold;
            }
            // Priority 3: Heavy Steel Stage Exit Door (Call Stage Boss / Enter Next Stage!)
            else if (_gm.IsNearStageExitDoor)
            {
                if (_gm.ExitDoorState == StageExitState.Ready)
                {
                    prompt = $"{fGlyph} CALL STAGE BOSS";
                    fill = ColGold;
                }
                else if (_gm.ExitDoorState == StageExitState.BossActive)
                {
                    prompt = "DEFEAT STAGE BOSS!";
                    fill = ColRed;
                }
                else if (_gm.ExitDoorState == StageExitState.Unlocked && _gm.CurrentStageIndex < 4)
                {
                    prompt = $"{fGlyph} ENTER STAGE {_gm.CurrentStageIndex + 1}";
                    fill = ColGreen;
                }
            }
            // Priority 4: Playable Retro 90s Mall Jukebox ([F]/[X] within 3.6u -> cycles 4 procedural synth tracks!)
            else if (_gm.IsNearJukebox)
            {
                prompt = $"{fGlyph} \u266A JUKEBOX: NEXT TRACK";
                fill = new Color(1.00f, 0.24f, 0.78f);
            }
            // Priority 5: Closed Glass Mall Entrance Door
            else if (_gm.Horde != null && _gm.Horde.NearestClosedDoorIndex >= 0)
            {
                prompt = $"{fGlyph} BREACH";
                fill = ColRed;
            }

            if (string.IsNullOrEmpty(prompt)) return;

            float pw = Mathf.Clamp(prompt.Length * 11f + 34f, 168f, 340f);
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

            // 4B. SIGNAL ICON #3B (Spec 031): Active Timed Flash-Sale Register Crate (pulsing gold diamond/starburst, rim-clamped!)
            if (_gm.MallEvents != null && _gm.MallEvents.HasActiveFlashSale)
            {
                Vector3 fsPos = _gm.MallEvents.ActiveCratePosition;
                float fsp = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8.5f);
                Color fsOuter = Color.Lerp(ColGold, new Color(1.00f, 0.96f, 0.52f, 1f), fsp);
                Color fsCore = new Color(0.96f, 0.14f, 0.54f, 1f);
                float fsSize = 11.0f + fsp * 2.5f;
                // Overlapping square + rotated 45-deg diamond creates a crisp 8-point comic gold starburst!
                DrawMinimapClampedBeacon(
                    ToX(fsPos.x), ToY(fsPos.z),
                    iw, ih, fsSize * 0.86f, fsOuter, fsCore, isDiamond: false);
                DrawMinimapClampedBeacon(
                    ToX(fsPos.x), ToY(fsPos.z),
                    iw, ih, fsSize, fsOuter, ColCream, isDiamond: true);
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

            // 6. SIGNAL ICON #5 (2P Co-op ONLY): Cyan P2 Support Partner directional arrow on minimap!
            if (_gm.CoopEnabled && _gm.CoopPartner != null && _gm.CoopPartner.IsActive)
            {
                Vector3 p2Pos = _gm.CoopPartner.transform.position;
                float p2X = Mathf.Clamp(ToX(p2Pos.x), 9f, iw - 9f);
                float p2Y = Mathf.Clamp(ToY(p2Pos.z), 9f, ih - 9f);
                Vector3 p2Dir = _gm.CoopPartner.FacingDirection;
                p2Dir.y = 0f;
                if (p2Dir.sqrMagnitude < 0.001f) p2Dir = Vector3.forward;
                p2Dir.Normalize();
                float p2Ang = Mathf.Atan2(p2Dir.x, p2Dir.z) * Mathf.Rad2Deg;
                DrawMinimapPartnerArrow(p2X, p2Y, p2Ang, _gm.CoopPartner.IsDowned);
            }

            GUI.EndGroup();
        }

        private void DrawMinimapPartnerArrow(float cx, float cy, float angleDeg, bool isDowned)
        {
            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, new Vector2(cx, cy));

            Color fill = isDowned
                ? Color.Lerp(ColRed, ColGold, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f))
                : ColCyan;

            DrawRect(new Rect(cx - 5.5f, cy - 1.5f, 11f, 6.5f), ColInk);
            DrawRect(new Rect(cx - 4.0f, cy - 5.0f, 8f, 5.5f), ColInk);
            DrawRect(new Rect(cx - 2.0f, cy - 7.5f, 4f, 4.0f), ColInk);

            DrawRect(new Rect(cx - 3.8f, cy - 0.2f, 7.6f, 3.8f), fill);
            DrawRect(new Rect(cx - 2.5f, cy - 3.4f, 5.0f, 4.0f), fill);
            DrawRect(new Rect(cx - 1.2f, cy - 6.0f, 2.4f, 3.0f), Color.white);

            GUI.matrix = prev;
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
        // 3. 3-CHOICE DRAFT MODAL (with Reroll [R] & Banish [B] — Spec 025)
        // =====================================================================
        private void DrawDraftModal()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), ColBackdrop);

            // Short punchy comic header — NO subtitle essay!
            bool banishMode = _gm.BanishModeActive;
            string header = banishMode ? "BANISH A CARD!" : ResolveShortDraftHeader();
            float headerY = Mathf.Max(18f, h * 0.06f);
            DrawOutlinedLabel(new Rect(0, headerY, w, 46f), header, _headerStyle,
                banishMode ? ColRed : (header == "HACKJOB!" ? ColOrange : ColGold), ColInk, 3);

            float extraTopOffset = 0f;

            // Spec 030: 30-second chunky comic countdown bar ONLY in 2P Co-op (Solo remains 100% untimed!)
            if (_gm.IsCoopDraftTimerActive)
            {
                float rem = Mathf.Clamp(_gm.CoopDraftTimeRemaining, 0f, GameManager.CoopChoiceTimerSec);
                float pct = rem / Mathf.Max(1f, GameManager.CoopChoiceTimerSec);
                Color timerCol = rem < 5f
                    ? Color.Lerp(ColRed, ColOrange, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f))
                    : (rem < 10f ? ColOrange : ColCyan);
                float tw = Mathf.Min(440f, w - 80f);
                Rect timerR = new Rect((w - tw) * 0.5f, headerY + 46f, tw, 24f);
                DrawChunkyBar(timerR, pct, timerCol,
                    $"P1 HOST DRAFT  \u2022  AUTO-PICK IN {Mathf.CeilToInt(rem)}s", _microBadgeStyle,
                    ColSocket, 3f, 4f, ghostPct: -1f, halftoneFill: false, animatedSheen: true, flashAlpha: 0f);
                extraTopOffset += 30f;
            }

            if (banishMode)
            {
                float bw = Mathf.Min(560f, w - 40f);
                Rect br = new Rect((w - bw) * 0.5f, headerY + 46f + extraTopOffset, bw, 26f);
                DrawChunkyBox(br, ColRed, 3f, 3f, 0.96f, false);
                DrawInkLabel(br, "PICK AN UNOWNED CARD [1-3] TO BANISH FOR THIS RUN (ESC TO CANCEL)", _microBadgeStyle, Color.white);
                extraTopOffset += 30f;
            }

            int n = _gm.ActiveChoices != null ? _gm.ActiveChoices.Count : 0;
            if (n == 0) return;

            float gap = 18f;
            float cardW = Mathf.Clamp((w - 80f - (n - 1) * gap) / n, 200f, 258f);
            float cardH = 268f;
            float totalW = n * cardW + (n - 1) * gap;
            float startX = (w - totalW) * 0.5f;
            float startY = Mathf.Clamp(headerY + 56f + extraTopOffset, 96f, (h - cardH) * 0.5f - 4f);

            for (int i = 0; i < n; i++)
            {
                var c = _gm.ActiveChoices[i];
                bool isHj = c.Kind == DraftCardKind.HackJobEvolution;
                bool canBanish = _gm.CanBanishChoice(i);
                Color rarCol = banishMode
                    ? (canBanish ? ColRed : new Color(0.45f, 0.44f, 0.50f))
                    : (isHj ? ColOrange : RarityColors.GetColor(c.Rarity));
                string rarLabel = RarityColors.GetLabel(c.Rarity).ToUpper();

                Rect r = new Rect(startX + i * (cardW + gap), startY, cardW, cardH);
                bool hover = Event.current != null && r.Contains(Event.current.mousePosition);
                bool pressed = hover && IsPrimaryPointerHeld();
                bool interactive = !banishMode || canBanish;
                Rect drawR = (hover && interactive) ? new Rect(r.x, r.y - 4f, r.width, r.height) : r;

                Color cardBg = banishMode && !canBanish
                    ? new Color(0.76f, 0.75f, 0.78f)
                    : (isHj ? ColCreamWarm : ColCream);
                if (!banishMode)
                {
                    DrawRarityGlowAndSparks(drawR, c.Rarity, isHj, i * 1.4f);
                }
                DrawChunkyFramedBox(drawR, cardBg, rarCol, 4f, 5f, (hover && interactive) ? 8f : 6f);
                Rect cardInner = new Rect(drawR.x + 9f, drawR.y + 9f, drawR.width - 18f, drawR.height - 18f);
                DrawHalftoneOverlay(cardInner, WithAlpha(rarCol, isHj ? 0.16f : 0.10f), 28f);
                DrawCornerTapeAccents(drawR, 18f, 0.80f);

                // Top-left hotkey badge [1] [2] [3]
                Rect keyR = new Rect(drawR.x + 14f, drawR.y + 14f, 30f, 22f);
                DrawChunkyBox(keyR, ColInk, 2f, 2f, 1f, false);
                DrawInkLabel(keyR, $"{i + 1}", _badgeStyle, banishMode && canBanish ? ColRed : ColGold);

                // Top-right tilted comic rarity stamp
                Rect stampR = new Rect(drawR.xMax - 88f, drawR.y + 14f, 74f, 22f);
                DrawTiltedStamp(stampR, 1.8f, rarCol, rarLabel, _microBadgeStyle, banishMode && canBanish ? Color.white : ColInk, 2f, 2f);

                // Big centered icon (70x70)
                float iconSize = 70f;
                Rect iconR = new Rect(drawR.x + (drawR.width - iconSize) * 0.5f, drawR.y + 42f, iconSize, iconSize);
                DrawChunkyBox(iconR, ColSocket, 4f, 4f, 1f, false);
                Texture2D iconTex = ResolveDraftIcon(c);
                if (iconTex != null)
                {
                    GUI.DrawTexture(new Rect(iconR.x + 5f, iconR.y + 5f, iconR.width - 10f, iconR.height - 10f), iconTex);
                }

                // Bold card title
                DrawInkLabel(new Rect(drawR.x + 14f, drawR.y + 120f, drawR.width - 28f, 38f),
                    c.Title.ToUpper(), _cardTitleStyle, ColInk);

                // 1 short stat/recipe line
                string shortStat = GetShortDraftLine(c);
                Rect statPill = new Rect(drawR.x + 16f, drawR.y + 162f, drawR.width - 32f, 34f);
                DrawChunkyBox(statPill, isHj ? ColOrange : new Color(0.95f, 0.90f, 0.76f), 2f, 2f, 1f, false);
                DrawInkLabel(new Rect(statPill.x + 6f, statPill.y + 2f, statPill.width - 12f, statPill.height - 4f),
                    shortStat, _smallCenterStyle, isHj ? Color.white : ColInk);

                // Bottom chunky action button visual (single GUI.Button hit area on full card)
                Rect btnR = new Rect(drawR.x + 18f, drawR.yMax - 52f, drawR.width - 36f, 36f);
                string btnLbl = banishMode
                    ? (canBanish ? "BANISH!" : "OWNED / LOCKED")
                    : (isHj ? "FORGE!" : "TAKE!");
                Color btnCol = banishMode
                    ? (canBanish ? ColRed : new Color(0.62f, 0.60f, 0.64f))
                    : (isHj ? ColOrange : ColGold);
                Color btnTxt = (banishMode && canBanish) ? Color.white : ColInk;
                DrawChunkyButtonVisual(btnR, btnLbl, btnCol, btnTxt, _btnStyle, banishMode && canBanish, 4f, 6f, hover && interactive, pressed && interactive);

                if (GUI.Button(r, GUIContent.none, _invisibleBtnStyle))
                {
                    if (banishMode)
                    {
                        if (canBanish) _gm.TryBanishDraftChoice(i);
                    }
                    else
                    {
                        _gm.SelectDraftChoice(i);
                    }
                }
            }

            // Chunky REROLL and BANISH action bar below the 3 draft cards (dynamic KB+M / Xbox+Deck glyphs!)
            int rerolls = _gm.Stats != null ? _gm.Stats.RerollsLeft : 0;
            int banishes = _gm.Stats != null ? _gm.Stats.BanishesLeft : 0;
            float actionY = Mathf.Min(h - 60f, startY + cardH + 20f);
            float btnW = 212f;
            float btnGap = 16f;
            float rowX = (w - (btnW * 2f + btnGap)) * 0.5f;
            string rerollGlyph = GetGlyph("reroll");
            string banishGlyph = GetGlyph("banish");

            Color rerollCol = rerolls > 0 ? ColCyan : new Color(0.54f, 0.54f, 0.58f);
            if (DrawChunkyButton(new Rect(rowX, actionY, btnW, 42f), $"REROLL ({rerolls})  {rerollGlyph}", rerollCol, ColInk, _btnStyle, false, 4f, 6f))
            {
                _gm.TryRerollDraft();
            }

            Color banishCol = banishMode ? ColRed : (banishes > 0 ? ColOrange : new Color(0.54f, 0.54f, 0.58f));
            string banishTxt = banishMode ? $"CANCEL BANISH {banishGlyph}" : $"BANISH ({banishes})  {banishGlyph}";
            if (DrawChunkyButton(new Rect(rowX + btnW + btnGap, actionY, btnW, 42f), banishTxt, banishCol,
                banishMode ? Color.white : ColInk, _btnStyle, banishMode, 4f, 6f))
            {
                _gm.ToggleBanishMode();
            }
        }

        // =====================================================================
        // 4. PAUSE MODAL + EXPANDED SETTINGS MODAL (Spec 025 + Spec 032 Steam Deck UX)
        // =====================================================================
        private void DrawPauseModal()
        {
            float w = Screen.width, h = Screen.height;
            if (_gm.SettingsModalOpen)
            {
                DrawSettingsModal(w, h);
                return;
            }

            DrawRect(new Rect(0, 0, w, h), ColBackdrop);

            float boxW = Mathf.Min(460f, w - 36f);
            float boxH = 392f;
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            Rect pauseR = new Rect(bx, by, boxW, boxH);
            DrawChunkyBox(pauseR, ColCream, 4f, 6f);
            DrawHalftoneStrip(new Rect(bx + 4f, by + 4f, boxW - 8f, 14f), ColGold, 0.22f);
            DrawCornerTapeAccents(pauseR, 20f, 0.85f);

            DrawOutlinedLabel(new Rect(bx, by + 24f, boxW, 42f), "PAUSED", _headerStyle, ColGold, ColInk, 3);

            // Primary action buttons: RESUME, RESTART, MENU
            float pad = 22f;
            float innerW = boxW - pad * 2f;
            if (DrawChunkyButton(new Rect(bx + pad, by + 74f, innerW, 44f), "RESUME", ColGreen, ColInk, _btnBigStyle))
            {
                _gm.TogglePause();
            }

            float halfW = (innerW - 12f) * 0.5f;
            if (DrawChunkyButton(new Rect(bx + pad, by + 128f, halfW, 38f), "RESTART", ColGold, ColInk, _btnStyle))
            {
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + halfW + 12f, by + 128f, halfW, 38f), "MENU", ColRed, Color.white, _btnStyle, true))
            {
                _gm.ReturnToCharacterSelect();
            }

            // Settings & Quick Music Toggle row
            bool musicOn = _gm.Meta == null || _gm.Meta.MusicEnabled;
            if (DrawChunkyButton(new Rect(bx + pad, by + 176f, halfW, 38f), "SETTINGS", ColCyan, ColInk, _btnStyle))
            {
                _confirmResetSave = false;
                _gm.OpenSettingsModal();
            }
            if (DrawChunkyButton(new Rect(bx + pad + halfW + 12f, by + 176f, halfW, 38f),
                musicOn ? $"MUSIC: ON {GetGlyph("music")}" : $"MUSIC: OFF {GetGlyph("music")}",
                musicOn ? ColGreen : ColOrange, ColInk, _btnSmallStyle))
            {
                _gm.ToggleMusic(showToast: true);
            }

            // Clean Spec 023 Control Mode Badge (Mouse-Steer Only, ZERO crosshair, 180-deg Auto-Fire!)
            float togY = by + 226f;
            Rect modePill = new Rect(bx + pad, togY, innerW, 34f);
            DrawChunkyBox(modePill, ColCreamWarm, 3f, 3f);
            DrawInkLabel(modePill, "MOUSE-STEER CAMERA  \u2022  180\u00B0 AUTO-FIRE  \u2022  ZERO CROSSHAIR", _microBadgeStyle, ColInk);

            // Dynamic keybind cheat-sheet (adapts cleanly to KB+Mouse vs Xbox / Steam Deck glyphs!)
            Rect keyBox = new Rect(bx + pad, by + 272f, innerW, 96f);
            DrawChunkyBox(keyBox, ColSocket, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(keyBox.x + 8f, keyBox.y + 8f, keyBox.width - 16f, 80f),
                $"{GetGlyph("move")} Move  \u2022  Auto-Fire Front 180\u00B0  \u2022  {GetGlyph("e")} Camera Turn\n" +
                $"{GetGlyph("hop")} Hop  \u2022  {GetGlyph("slide")} Slide  \u2022  {GetGlyph("interact")} Segway / Doors / Stage Exit\n" +
                $"{GetGlyph("reroll")} Reroll  \u2022  {GetGlyph("banish")} Banish  \u2022  {GetGlyph("music")} Music  \u2022  {GetGlyph("pause")} Pause",
                _smallCenterStyle, ColCream);
        }

        private void DrawSettingsModal(float w, float h)
        {
            DrawRect(new Rect(0, 0, w, h), ColBackdrop);

            float boxW = Mathf.Min(540f, w - 32f);
            float boxH = Mathf.Min(612f, h - 20f);
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            Rect setR = new Rect(bx, by, boxW, boxH);
            DrawChunkyBox(setR, ColCream, 4f, 6f);
            DrawHalftoneStrip(new Rect(bx + 4f, by + 4f, boxW - 8f, 12f), ColCyan, 0.22f);
            DrawCornerTapeAccents(setR, 20f, 0.85f);

            DrawOutlinedLabel(new Rect(bx, by + 18f, boxW, 36f), "SETTINGS & ACCESSIBILITY", _headerStyle, ColGold, ColInk, 3);

            float pad = 20f;
            float innerW = boxW - pad * 2f;
            float rowY = by + 60f;
            float halfW = (innerW - 10f) * 0.5f;

            // 1. Mouse Sensitivity (0.40x - 2.20x)
            float curSens = _gm.Meta != null ? _gm.Meta.MouseSensitivity : 1.0f;
            Rect sensBox = new Rect(bx + pad, rowY, innerW, 56f);
            DrawChunkyBox(sensBox, ColCreamWarm, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(sensBox.x + 10f, sensBox.y + 4f, sensBox.width - 20f, 18f),
                $"MOUSE SENSITIVITY:  {curSens:0.00}x  (0.40x \u2013 2.20x)", _microBadgeStyle, ColInk);

            float sBtnW = 36f;
            if (DrawChunkyButton(new Rect(sensBox.x + 10f, sensBox.y + 24f, sBtnW, 24f), "-", ColGold, ColInk, _btnSmallStyle, false, 2f, 2f))
            {
                _gm.SetMouseSensitivity(Mathf.Round((curSens - 0.1f) * 10f) / 10f);
            }
            Rect sliderR = new Rect(sensBox.x + 16f + sBtnW, sensBox.y + 29f, sensBox.width - 32f - sBtnW * 2f, 18f);
            float newSens = GUI.HorizontalSlider(sliderR, curSens, 0.4f, 2.2f);
            if (Mathf.Abs(newSens - curSens) > 0.005f)
            {
                _gm.SetMouseSensitivity(Mathf.Round(newSens * 20f) / 20f);
            }
            if (DrawChunkyButton(new Rect(sensBox.xMax - 10f - sBtnW, sensBox.y + 24f, sBtnW, 24f), "+", ColGold, ColInk, _btnSmallStyle, false, 2f, 2f))
            {
                _gm.SetMouseSensitivity(Mathf.Round((curSens + 0.1f) * 10f) / 10f);
            }
            rowY += 64f;

            // 2. Music ON/OFF & SFX ON/OFF
            bool musicOn = _gm.Meta == null || _gm.Meta.MusicEnabled;
            bool sfxOn = _gm.Meta == null || _gm.Meta.SfxEnabled;
            if (DrawChunkyButton(new Rect(bx + pad, rowY, halfW, 36f),
                musicOn ? "90s SYNTH MUSIC: ON" : "90s SYNTH MUSIC: OFF",
                musicOn ? ColGreen : ColOrange, ColInk, _microBadgeStyle, false, 3f, 3f))
            {
                _gm.SetMusicEnabled(!musicOn, showToast: false);
            }
            if (DrawChunkyButton(new Rect(bx + pad + halfW + 10f, rowY, halfW, 36f),
                sfxOn ? "SFX AUDIO: ON" : "SFX AUDIO: OFF",
                sfxOn ? ColGreen : ColOrange, ColInk, _microBadgeStyle, false, 3f, 3f))
            {
                _gm.SetSfxEnabled(!sfxOn);
            }
            rowY += 44f;

            // 3. Camera Distance Preset (Tight / Normal / Wide)
            CameraDistancePreset curCam = _gm.Meta != null ? _gm.Meta.CameraDistance : CameraDistancePreset.Normal;
            Rect camBox = new Rect(bx + pad, rowY, innerW, 56f);
            DrawChunkyBox(camBox, ColCreamWarm, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(camBox.x + 10f, camBox.y + 4f, camBox.width - 20f, 18f),
                "CAMERA DISTANCE", _microBadgeStyle, ColInk);
            float thirdGap = 8f;
            float thirdW = (camBox.width - 20f - thirdGap * 2f) / 3f;
            if (DrawChunkyButton(new Rect(camBox.x + 10f, camBox.y + 23f, thirdW, 26f), "TIGHT",
                curCam == CameraDistancePreset.Tight ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                _gm.SetCameraDistance(CameraDistancePreset.Tight);
            if (DrawChunkyButton(new Rect(camBox.x + 10f + thirdW + thirdGap, camBox.y + 23f, thirdW, 26f), "NORMAL",
                curCam == CameraDistancePreset.Normal ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                _gm.SetCameraDistance(CameraDistancePreset.Normal);
            if (DrawChunkyButton(new Rect(camBox.x + 10f + (thirdW + thirdGap) * 2f, camBox.y + 23f, thirdW, 26f), "WIDE",
                curCam == CameraDistancePreset.Wide ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                _gm.SetCameraDistance(CameraDistancePreset.Wide);
            rowY += 64f;

            // 4. Spec 032: Screen Shake (0% / 25% / 50% / 75% / 100%)
            float curShake = _gm.Meta != null ? _gm.Meta.ShakeScale : 1.0f;
            Rect shakeBox = new Rect(bx + pad, rowY, innerW, 56f);
            DrawChunkyBox(shakeBox, ColCreamWarm, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(shakeBox.x + 10f, shakeBox.y + 4f, shakeBox.width - 20f, 18f),
                $"SCREEN SHAKE:  {Mathf.RoundToInt(curShake * 100f)}%", _microBadgeStyle, ColInk);
            float[] shakeSteps = { 0f, 0.25f, 0.50f, 0.75f, 1.00f };
            float shGap = 6f;
            float shW = (shakeBox.width - 20f - shGap * 4f) / 5f;
            for (int si = 0; si < shakeSteps.Length; si++)
            {
                float stepVal = shakeSteps[si];
                bool activeStep = Mathf.Abs(curShake - stepVal) < 0.08f;
                if (DrawChunkyButton(new Rect(shakeBox.x + 10f + si * (shW + shGap), shakeBox.y + 23f, shW, 26f),
                    $"{Mathf.RoundToInt(stepVal * 100f)}%", activeStep ? ColGold : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                {
                    _gm.SetShakeScale(stepVal);
                }
            }
            rowY += 64f;

            // 5. Spec 032: Damage Numbers ON/OFF & High-Contrast Colorblind Telegraphs OFF/ON
            bool dmgNumsOn = _gm.Meta == null || _gm.Meta.ShowDamageNumbers;
            bool highContrastOn = _gm.Meta != null && _gm.Meta.HighContrastTelegraphs;
            if (DrawChunkyButton(new Rect(bx + pad, rowY, halfW, 38f),
                dmgNumsOn ? "DAMAGE NUMBERS: ON" : "DAMAGE NUMBERS: OFF",
                dmgNumsOn ? ColGreen : ColOrange, ColInk, _microBadgeStyle, false, 3f, 3f))
            {
                _gm.SetShowDamageNumbers(!dmgNumsOn);
            }
            if (DrawChunkyButton(new Rect(bx + pad + halfW + 10f, rowY, halfW, 38f),
                highContrastOn ? "HIGH-CONTRAST TELEGRAPHS: ON" : "HIGH-CONTRAST TELEGRAPHS: OFF",
                highContrastOn ? HighContrastTelegraphPalette.ElectricCyan : ColCream, ColInk, _microBadgeStyle, false, 3f, 3f))
            {
                _gm.SetHighContrastTelegraphs(!highContrastOn);
            }
            rowY += 46f;

            // 6. Spec 032: Button Glyphs (AUTO / KB+MOUSE / XBOX)
            string curGlyphMode = _gm.Meta != null ? _gm.Meta.InputGlyphMode : MetaProgression.GlyphModeAuto;
            string activeGlyphLbl = _gm.GetActiveGlyphMode() == MetaProgression.GlyphModeGamepad ? "XBOX / DECK" : "KB+MOUSE";
            Rect glyphBox = new Rect(bx + pad, rowY, innerW, 56f);
            DrawChunkyBox(glyphBox, ColCreamWarm, 3f, 3f, 1f, false);
            DrawInkLabel(new Rect(glyphBox.x + 10f, glyphBox.y + 4f, glyphBox.width - 20f, 18f),
                $"BUTTON GLYPHS  (ACTIVE: {activeGlyphLbl})", _microBadgeStyle, ColInk);
            if (DrawChunkyButton(new Rect(glyphBox.x + 10f, glyphBox.y + 23f, thirdW, 26f), "AUTO",
                curGlyphMode == MetaProgression.GlyphModeAuto ? ColGreen : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                _gm.SetInputGlyphMode(MetaProgression.GlyphModeAuto);
            if (DrawChunkyButton(new Rect(glyphBox.x + 10f + thirdW + thirdGap, glyphBox.y + 23f, thirdW, 26f), "KB+MOUSE",
                curGlyphMode == MetaProgression.GlyphModeKbm ? ColCyan : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                _gm.SetInputGlyphMode(MetaProgression.GlyphModeKbm);
            if (DrawChunkyButton(new Rect(glyphBox.x + 10f + (thirdW + thirdGap) * 2f, glyphBox.y + 23f, thirdW, 26f), "XBOX / DECK",
                curGlyphMode == MetaProgression.GlyphModeGamepad ? ColGold : ColCream, ColInk, _microBadgeStyle, false, 2f, 2f))
                _gm.SetInputGlyphMode(MetaProgression.GlyphModeGamepad);
            rowY += 64f;

            // 7. Reset Save (with 2-step confirmation)
            if (!_confirmResetSave)
            {
                if (DrawChunkyButton(new Rect(bx + pad, rowY, innerW, 34f), "RESET SAVE DATA",
                    new Color(0.92f, 0.34f, 0.36f), Color.white, _microBadgeStyle, true, 3f, 3f))
                {
                    _confirmResetSave = true;
                }
            }
            else
            {
                if (DrawChunkyButton(new Rect(bx + pad, rowY, halfW, 34f), "CONFIRM RESET?",
                    ColRed, Color.white, _microBadgeStyle, true, 3f, 3f))
                {
                    _confirmResetSave = false;
                    _gm.ResetAllSaveData();
                }
                if (DrawChunkyButton(new Rect(bx + pad + halfW + 10f, rowY, halfW, 34f), "CANCEL",
                    ColCreamWarm, ColInk, _microBadgeStyle, false, 3f, 3f))
                {
                    _confirmResetSave = false;
                }
            }
            rowY += 42f;

            // 8. Close button
            float doneH = Mathf.Clamp(setR.yMax - rowY - 14f, 34f, 42f);
            if (DrawChunkyButton(new Rect(bx + pad, rowY, innerW, doneH), $"DONE  {GetGlyph("back")}", ColGold, ColInk, _btnStyle))
            {
                _confirmResetSave = false;
                _gm.CloseSettingsModal();
            }
        }

        // =====================================================================
        // 5. GAME OVER MODAL (Wave C: Animated Mall Bucks Roll-Up + Final Loadout Strip)
        // =====================================================================
        private void DrawGameOver()
        {
            float w = Screen.width, h = Screen.height;
            DrawRect(new Rect(0, 0, w, h), ColOverDim);

            var s = _gm.Stats;
            float totalTime = s != null ? Mathf.Max(s.TotalRunElapsedTime, s.ElapsedTime) : 0f;
            int mins = Mathf.FloorToInt(totalTime / 60f);
            int secs = Mathf.FloorToInt(totalTime % 60f);
            int kills = s != null ? s.Kills : 0;
            int level = s != null ? s.Level : 1;
            int hjCount = s != null ? s.HackJobsForged : 0;
            bool isDaily = s != null && s.IsDailyShift;

            float boxW = Mathf.Min(640f, w - 32f);
            float boxH = Mathf.Min(h - 24f, isDaily ? 516f : 486f);
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            Rect cardR = new Rect(bx, by, boxW, boxH);
            DrawChunkyBox(cardR, ColCream, 4f, 6f);
            DrawHalftoneStrip(new Rect(bx + 4f, by + 4f, boxW - 8f, 14f), ColRed, 0.24f);
            DrawCornerTapeAccents(cardR, 22f, 0.85f);

            DrawOutlinedLabel(new Rect(bx, by + 22f, boxW, 44f), "OVERRUN!", _headerStyle, ColRed, ColInk, 3);

            float curY = by + 70f;
            float pad = 20f;
            float innerW = boxW - pad * 2f;

            if (isDaily)
            {
                float dw = Mathf.Min(440f, innerW);
                Rect dr = new Rect(bx + (boxW - dw) * 0.5f, curY, dw, 24f);
                DrawTiltedStamp(dr, -0.8f, _gm.LastRunWasDailyRecord ? ColGold : ColOrange,
                    _gm.LastRunWasDailyRecord
                        ? $"NEW DAILY RECORD!  SCORE {_gm.LastDailyScore}  ({s.DailyShiftDate})"
                        : $"DAILY SHIFT {s.DailyShiftDate}  \u2022  SCORE {_gm.LastDailyScore}",
                    _microBadgeStyle, ColInk, 2f, 2f);
                curY += 30f;
            }

            // Compact 5 chunky stat tiles (Time, Kills, Max Combo, Level, HackJobs)
            int maxCombo = s != null ? s.MaxCombo : 0;
            float tileGap = 8f;
            float tileW = (innerW - tileGap * 4f) * 0.20f;
            float tileH = 74f;
            DrawStatTile(new Rect(bx + pad, curY, tileW, tileH), "TIME", $"{mins:00}:{secs:00}", ColCyan);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap), curY, tileW, tileH), "KILLS", $"{kills}", ColRed);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 2f, curY, tileW, tileH), "MAX COMBO", $"x{maxCombo}", ColGold);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 3f, curY, tileW, tileH), "LEVEL", $"LV {level}", ColGreen);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 4f, curY, tileW, tileH), "HACKJOBS", $"{hjCount}", ColOrange);
            curY += tileH + 10f;

            // Animated Mall Bucks Count-Up Roll-Up Ledger
            float bucksH = 128f;
            DrawRunBucksBreakdownPanel(new Rect(bx + pad, curY, innerW, bucksH), isVictory: false);
            curY += bucksH + 10f;

            // Visual Final Equipped Loadout Strip (2 Weapons + 4 Items + Top Pickups)
            float btnH = 46f;
            float btnY = by + boxH - btnH - 16f;
            float loadoutH = Mathf.Clamp(btnY - curY - 10f, 84f, 118f);
            DrawRunSummaryLoadoutStrip(new Rect(bx + pad, curY, innerW, loadoutH), s);

            // AGAIN! / LOBBY buttons
            float btnW = (innerW - 14f) * 0.5f;
            if (DrawChunkyButton(new Rect(bx + pad, btnY, btnW, btnH), "AGAIN!", ColGold, ColInk, _btnBigStyle, false, 4f, 6f))
            {
                if (!isDaily) _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + btnW + 14f, btnY, btnW, btnH), "LOBBY", ColCreamWarm, ColInk, _btnBigStyle, false, 4f, 6f))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        // =====================================================================
        // 5B. VICTORY / SHIFT COMPLETE MODAL (Wave C: Animated Roll-Up + Final Loadout Strip)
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
            int maxCombo = s != null ? s.MaxCombo : 0;
            int hjCount = s != null ? s.HackJobsForged : 0;
            int shiftTier = _gm.Meta != null ? _gm.Meta.SelectedShiftTier : 1;
            bool isDaily = s != null && s.IsDailyShift;

            float boxW = Mathf.Min(660f, w - 32f);
            float boxH = Mathf.Min(h - 24f, isDaily ? 548f : 518f);
            float bx = (w - boxW) * 0.5f;
            float by = (h - boxH) * 0.5f;

            Rect cardR = new Rect(bx, by, boxW, boxH);
            DrawChunkyBox(cardR, ColCream, 4f, 6f);
            DrawHalftoneStrip(new Rect(bx + 4f, by + 4f, boxW - 8f, 14f), ColGreen, 0.24f);
            DrawCornerTapeAccents(cardR, 22f, 0.85f);

            DrawOutlinedLabel(new Rect(bx, by + 22f, boxW, 44f), "SHIFT COMPLETE!", _headerStyle, ColGold, ColInk, 3);

            float pad = 20f;
            float innerW = boxW - pad * 2f;
            float curY = by + 68f;

            // Shift Tier Unlock Celebration Stamp
            float tierW = Mathf.Min(460f, innerW);
            Rect tierR = new Rect(bx + (boxW - tierW) * 0.5f, curY, tierW, 26f);
            string tierTxt = _gm.UnlockedNewShiftTierThisRun
                ? $"SHIFT TIER {shiftTier} UNLOCKED!  +${_gm.VictoryPayoutBucks} BONUS"
                : $"ALL 4 MALL BIOMES CLEARED  \u2022  SHIFT TIER {shiftTier}";
            DrawTiltedStamp(tierR, -0.8f, _gm.UnlockedNewShiftTierThisRun ? ColGold : ColCyan, tierTxt, _badgeStyle, ColInk, 3f, 3f);
            curY += 32f;

            if (isDaily)
            {
                Rect dr = new Rect(bx + (boxW - tierW) * 0.5f, curY, tierW, 24f);
                DrawChunkyBox(dr, _gm.LastRunWasDailyRecord ? ColGold : ColOrange, 2f, 2f, 1f, false);
                string dTxt = _gm.LastRunWasDailyRecord
                    ? $"NEW DAILY RECORD!  SCORE {_gm.LastDailyScore}  ({s.DailyShiftDate})"
                    : $"DAILY SHIFT {s.DailyShiftDate}  \u2022  SCORE {_gm.LastDailyScore}";
                DrawInkLabel(dr, dTxt, _microBadgeStyle, ColInk);
                curY += 28f;
            }

            // 5 chunky stat tiles (Total Time, Kills, Max Combo, Stages, HackJobs)
            float tileGap = 8f;
            float tileW = (innerW - tileGap * 4f) * 0.20f;
            float tileH = 74f;
            DrawStatTile(new Rect(bx + pad, curY, tileW, tileH), "TIME", $"{mins:00}:{secs:00}", ColCyan);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap), curY, tileW, tileH), "KILLS", $"{kills}", ColRed);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 2f, curY, tileW, tileH), "MAX COMBO", $"x{maxCombo}", ColGold);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 3f, curY, tileW, tileH), "STAGES", "4/4", ColGreen);
            DrawStatTile(new Rect(bx + pad + (tileW + tileGap) * 4f, curY, tileW, tileH), "HACKJOBS", $"{hjCount}", ColOrange);
            curY += tileH + 10f;

            // Animated Mall Bucks Count-Up Roll-Up Ledger
            float bucksH = 128f;
            DrawRunBucksBreakdownPanel(new Rect(bx + pad, curY, innerW, bucksH), isVictory: true);
            curY += bucksH + 10f;

            // Visual Final Equipped Loadout Strip (2 Weapons + 4 Items + Top Pickups)
            float btnH = 48f;
            float btnY = by + boxH - btnH - 16f;
            float loadoutH = Mathf.Clamp(btnY - curY - 10f, 84f, 118f);
            DrawRunSummaryLoadoutStrip(new Rect(bx + pad, curY, innerW, loadoutH), s);

            // NEW RUN! / LOBBY buttons
            float btnW = (innerW - 14f) * 0.5f;
            if (DrawChunkyButton(new Rect(bx + pad, btnY, btnW, btnH), "NEW RUN!", ColGreen, ColInk, _btnBigStyle, false, 4f, 6f))
            {
                if (!isDaily) _gm.RerollMallSeed();
                _gm.StartRun(_gm.SelectedCharacter);
            }
            if (DrawChunkyButton(new Rect(bx + pad + btnW + 14f, btnY, btnW, btnH), "LOBBY", ColGold, ColInk, _btnBigStyle, false, 4f, 6f))
            {
                _gm.ReturnToCharacterSelect();
            }
        }

        private void DrawRunBucksBreakdownPanel(Rect r, bool isVictory)
        {
            var bd = _gm.RunBucks;
            var s = _gm.Stats;
            int totalEarned = Mathf.Max(bd.TotalBucks, s != null ? s.MallBucksEarned : 0);

            // Cubic ease-out count-up roll-up over 1.35s!
            float rawT = Mathf.Clamp01(_runSummaryTimer / 1.35f);
            float ease = 1f - Mathf.Pow(1f - rawT, 3f);

            int showKills = Mathf.RoundToInt((bd.KillsBucks + bd.ComboBucks) * ease);
            int showBoss = Mathf.RoundToInt((bd.BossBountiesBucks + bd.StageBonusBucks) * ease);
            int showDoors = Mathf.RoundToInt(bd.BreachedDoorsBucks * ease);
            int showChal = Mathf.RoundToInt(bd.ChallengesBucks * ease);
            int showTotal = Mathf.RoundToInt(totalEarned * ease);

            DrawChunkyBox(r, ColSocket, 4f, 5f, 1f, false, true, new Color(1f, 0.85f, 0.25f, 0.06f));
            DrawHalftoneStrip(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 22f), ColBucks, 0.20f);

            string multNote = $"SHIFT TIER {Mathf.Max(1, bd.ShiftTier)} (\u00D7{Mathf.Max(1f, bd.ShiftTierMultiplier):0.0}x)";
            if (bd.SecurityDeskMultiplier > 1.01f)
            {
                multNote += $" \u2022 DESK \u00D7{bd.SecurityDeskMultiplier:0.00}x";
            }
            DrawInkLabel(new Rect(r.x + 10f, r.y + 5f, r.width - 20f, 20f),
                $"MALL BUCKS PAYOUT BREAKDOWN  \u2022  {multNote}", _microBadgeStyle, ColInk);

            // Left side: 4 crisp breakdown rows (Kills & Combos, Boss Bounties, Breached Doors, Challenges)
            float leftX = r.x + 12f;
            float leftW = r.width * 0.60f;
            float rowY = r.y + 32f;
            const float rowH = 21f;

            string killsRowLbl = bd.ComboBucks > 0
                ? $"KILLS ({(s != null ? s.Kills : 0)}) + COMBO (+${bd.ComboBucks})"
                : $"KILLS BONUS ({(s != null ? s.Kills : 0)})";
            DrawBucksRow(new Rect(leftX, rowY, leftW, rowH), killsRowLbl, $"+${showKills}", ColCream);
            DrawBucksRow(new Rect(leftX, rowY + rowH, leftW, rowH),
                isVictory ? $"BOSSES & STAGE CLEAR ({bd.BossKillsCount})" : $"BOSS BOUNTIES ({bd.BossKillsCount})",
                $"+${showBoss}", ColGold);
            DrawBucksRow(new Rect(leftX, rowY + rowH * 2f, leftW, rowH),
                $"BREACHED DOORS ({bd.BreachedDoorsCount}/4)", $"+${showDoors}", ColOrange);
            DrawBucksRow(new Rect(leftX, rowY + rowH * 3f, leftW, rowH),
                $"SHIFT CHALLENGES ({bd.CompletedChallengesCount})", $"+${showChal}", ColCyan);

            // Right side: Highlighted animated Total Earned sticker with elastic pop on completion!
            float totX = leftX + leftW + 12f;
            float totW = Mathf.Max(120f, r.xMax - totX - 12f);
            Rect totR = new Rect(totX, r.y + 36f, totW, r.height - 48f);

            float finishPop = rawT >= 0.99f
                ? 1f + Mathf.Exp(-Mathf.Max(0f, _runSummaryTimer - 1.35f) * 6f) * Mathf.Sin(Mathf.Max(0f, _runSummaryTimer - 1.35f) * 24f) * 0.14f
                : 1f;
            Matrix4x4 prevTotMat = GUI.matrix;
            GUIUtility.RotateAroundPivot(-1.5f, totR.center);
            GUIUtility.ScaleAroundPivot(new Vector2(finishPop, finishPop), totR.center);
            DrawChunkyFramedBox(totR, ColBucks, ColGold, 3f, 3f, 4f);
            DrawHalftoneOverlay(new Rect(totR.x + 6f, totR.y + 6f, totR.width - 12f, totR.height - 12f),
                new Color(0.078f, 0.071f, 0.114f, 0.14f), 24f);
            DrawInkLabel(new Rect(totR.x + 6f, totR.y + 8f, totR.width - 12f, 16f), "TOTAL EARNED", _barSmallStyle, ColInk);
            DrawOutlinedLabel(new Rect(totR.x + 4f, totR.y + 24f, totR.width - 8f, totR.height - 30f),
                $"\uD83D\uDCB5 +${showTotal}", _statValStyle, ColCream, ColInk, 2);
            GUI.matrix = prevTotMat;
        }

        private void DrawBucksRow(Rect r, string label, string value, Color valCol)
        {
            DrawInkLabel(new Rect(r.x, r.y, r.width * 0.68f, r.height), label, _microBadgeStyle, ColCream);
            DrawInkLabel(new Rect(r.x + r.width * 0.68f, r.y, r.width * 0.32f, r.height), value, _badgeStyle, valCol);
        }

        private void DrawRunSummaryLoadoutStrip(Rect r, RunStats s)
        {
            DrawChunkyBox(r, ColCreamWarm, 3f, 4f, 1f, true, true, new Color(0.078f, 0.071f, 0.114f, 0.07f));
            DrawInkLabel(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 16f),
                "FINAL EQUIPPED LOADOUT  (2 WEAPONS  \u2022  4 ITEMS  \u2022  TOP PICKUPS)", _barSmallStyle, ColInk);

            if (s == null) return;

            float slotY = r.y + 24f;
            float slotSz = Mathf.Clamp(r.height - 34f, 42f, 56f);
            float curX = r.x + 12f;

            // 2 Weapons
            for (int i = 0; i < RunStats.MaxWeaponSlots; i++)
            {
                Rect wr = new Rect(curX, slotY, slotSz, slotSz);
                if (i < s.Weapons.Count)
                {
                    var eq = s.Weapons[i];
                    Rarity dispRar = _gm.GetWeaponDisplayRarity(eq.Data.id);
                    Color frameCol = eq.IsHackJob
                        ? ColOrange
                        : (dispRar >= Rarity.Good ? RarityColors.GetColor(dispRar) : eq.ActiveColor);
                    DrawRarityGlowAndSparks(wr, dispRar, eq.IsHackJob, i * 1.2f);
                    DrawChunkyFramedBox(wr, ColSocket, frameCol, 3f, 3f, 3f);
                    GUI.DrawTexture(new Rect(wr.x + 6f, wr.y + 6f, wr.width - 12f, wr.height - 12f),
                        IconGenerator.GetWeaponIcon(eq.Data.id, eq.IsHackJob));
                    Rect lvR = new Rect(wr.xMax - 28f, wr.yMax - 15f, 26f, 13f);
                    DrawChunkyBox(lvR, eq.IsHackJob ? ColGold : ColCream, 2f, 0f, 1f, false);
                    DrawInkLabel(lvR, $"L{eq.Level}", _barSmallStyle, ColInk);
                }
                else
                {
                    DrawEmptySocket(wr);
                }
                curX += slotSz + 7f;
            }

            // Divider pip
            DrawRect(new Rect(curX + 1f, slotY + 6f, 3f, slotSz - 12f), WithAlpha(ColInk, 0.35f));
            curX += 10f;

            // 4 Items
            float itemSz = Mathf.Max(38f, slotSz - 4f);
            float itemY = slotY + (slotSz - itemSz) * 0.5f;
            for (int i = 0; i < RunStats.MaxItemSlots; i++)
            {
                Rect ir = new Rect(curX, itemY, itemSz, itemSz);
                if (i < s.EquippedItems.Count)
                {
                    var eq = s.EquippedItems[i];
                    Rarity dispRar = _gm.GetItemDisplayRarity(eq.Data.id, eq.Data.rarity);
                    Color frameCol = eq.IsHackJob ? ColOrange : RarityColors.GetColor(dispRar);
                    DrawRarityGlowAndSparks(ir, dispRar, eq.IsHackJob, 2.2f + i * 0.9f);
                    DrawChunkyFramedBox(ir, ColSocket, frameCol, 3f, 3f, 3f);
                    GUI.DrawTexture(new Rect(ir.x + 5f, ir.y + 5f, ir.width - 10f, ir.height - 10f),
                        IconGenerator.GetItemIcon(eq.Data.id));
                    Rect lvR = new Rect(ir.xMax - 26f, ir.yMax - 14f, 24f, 12f);
                    DrawChunkyBox(lvR, eq.IsHackJob ? ColGold : ColCream, 2f, 0f, 1f, false);
                    DrawInkLabel(lvR, $"L{eq.Level}", _barSmallStyle, ColInk);
                }
                else
                {
                    DrawEmptySocket(ir);
                }
                curX += itemSz + 6f;
            }

            // Top Pickups (sorted by highest stack count, up to 6 chips on the right)
            float remW = r.xMax - curX - 10f;
            if (remW >= 54f && s.PickupOrder != null && s.PickupOrder.Count > 0)
            {
                DrawRect(new Rect(curX, slotY + 6f, 3f, slotSz - 12f), WithAlpha(ColInk, 0.35f));
                curX += 9f;
                remW = r.xMax - curX - 8f;

                var topPickups = new List<PickupId>(s.PickupOrder);
                topPickups.Sort((a, b) => s.GetPickupStacks(b).CompareTo(s.GetPickupStacks(a)));

                const float chipW = 48f;
                const float chipH = 24f;
                const float chipGap = 5f;
                int cols = Mathf.Max(1, Mathf.FloorToInt((remW + chipGap) / (chipW + chipGap)));
                int maxShow = Mathf.Min(topPickups.Count, cols * 2);
                for (int i = 0; i < maxShow; i++)
                {
                    PickupId pid = topPickups[i];
                    int st = s.GetPickupStacks(pid);
                    int col = i % cols;
                    int row = i / cols;
                    Rect cr = new Rect(curX + col * (chipW + chipGap), slotY + row * (chipH + 4f), chipW, chipH);
                    DrawChunkyBox(cr, ColCream, 2f, 2f, 1f, false);
                    GUI.DrawTexture(new Rect(cr.x + 3f, cr.y + 3f, 18f, 18f), IconGenerator.GetPickupIcon(pid));
                    DrawInkLabel(new Rect(cr.x + 22f, cr.y + 3f, 24f, 18f), $"\u00D7{st}", _barSmallStyle, ColInk);
                }
            }
        }

        private void DrawStatTile(Rect r, string label, string value, Color accent)
        {
            DrawChunkyBox(r, ColSocket, 4f, 5f, 1f, false);
            DrawHalftoneStrip(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 20f), accent, 0.22f);
            DrawInkLabel(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, 20f), label, _microBadgeStyle, ColInk);
            DrawOutlinedLabel(new Rect(r.x + 4f, r.y + 28f, r.width - 8f, r.height - 34f), value, _statValStyle, ColCream, ColInk, 2);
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
                case CharacterId.OfficerPaul:   return "Starts on 100% Segway • +30% eff / +50% ram";
                case CharacterId.JanitorLou:    return "+40% Food Heal • Soapy slide knockback";
                case CharacterId.NyxGoth:       return "+18% Crit / +35% DMG • Violet crit pulse";
                case CharacterId.BoomerBob:     return "+25% Blast • +50% Shutter & Glass DMG";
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
            if (c.Kind == DraftCardKind.HackJobEvolution)
            {
                return c.HasItemIcon
                    ? IconGenerator.GetItemIcon(c.ItemId)
                    : IconGenerator.GetWeaponIcon(c.WeaponId, true);
            }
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
        // 7. CRISP HAND-INKED COMIC-ARCADE IMGUI DRAWING PRIMITIVES (WAVE C)
        // =====================================================================
        private void DrawChunkyBox(Rect r, Color fill, float borderWidth = 4f, float shadowY = 6f,
            float alpha = 1f, bool innerHighlight = true, bool withHalftone = false, Color? halftoneColor = null)
        {
            // Hard offset comic drop-shadow (6px deep solid #14121d!)
            if (shadowY > 0.1f)
            {
                DrawRect(new Rect(r.x, r.y + shadowY, r.width, r.height), WithAlpha(ColInk, alpha));
            }

            // Solid thick #14121d outer ink outline
            DrawRect(r, WithAlpha(ColInk, alpha));

            // Inner flat saturated fill
            Rect inner = new Rect(r.x + borderWidth, r.y + borderWidth,
                Mathf.Max(0f, r.width - borderWidth * 2f), Mathf.Max(0f, r.height - borderWidth * 2f));
            DrawRect(inner, WithAlpha(fill, alpha));

            if (withHalftone && inner.width >= 8f && inner.height >= 8f)
            {
                Color htCol = halftoneColor ?? new Color(0.078f, 0.071f, 0.114f, 0.14f * alpha);
                DrawHalftoneOverlay(inner, htCol, 28f);
            }

            // Double-ringed 2px crisp white inner highlight rim + subtle bottom bevel
            if (innerHighlight && inner.height >= 6f && inner.width >= 6f)
            {
                Color rimBright = new Color(1f, 1f, 1f, 0.46f * alpha);
                Color rimSoft = new Color(1f, 1f, 1f, 0.24f * alpha);
                DrawRect(new Rect(inner.x, inner.y, inner.width, 2f), rimBright);
                DrawRect(new Rect(inner.x, inner.y, 2f, inner.height), rimSoft);
                DrawRect(new Rect(inner.xMax - 2f, inner.y, 2f, inner.height), rimSoft);
                DrawRect(new Rect(inner.x, inner.yMax - 2f, inner.width, 2f), new Color(0f, 0f, 0f, 0.15f * alpha));
            }
        }

        private void DrawChunkyFramedBox(Rect r, Color fill, Color frameColor,
            float inkWidth = 4f, float frameWidth = 3f, float shadowY = 6f, float alpha = 1f)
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

            // Crisp 2px white inner highlight rim on the accent frame
            if (frameR.height >= 6f && frameR.width >= 6f)
            {
                DrawRect(new Rect(frameR.x, frameR.y, frameR.width, 2f), new Color(1f, 1f, 1f, 0.48f * alpha));
                DrawRect(new Rect(frameR.x, frameR.y, 2f, frameR.height), new Color(1f, 1f, 1f, 0.26f * alpha));
            }

            // Inner core fill
            Rect inner = new Rect(frameR.x + frameWidth, frameR.y + frameWidth,
                Mathf.Max(0f, frameR.width - frameWidth * 2f), Mathf.Max(0f, frameR.height - frameWidth * 2f));
            DrawRect(inner, WithAlpha(fill, alpha));
        }

        private void DrawChunkyBar(Rect r, float pct, Color fill, string label = null,
            GUIStyle labelStyle = null, Color? trackColor = null, float borderWidth = 4f, float shadowY = 6f,
            float ghostPct = -1f, bool halftoneFill = false, bool animatedSheen = false, float flashAlpha = 0f)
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

            // Double-ringed crisp 2px inner white rim around track
            if (inner.width >= 6f && inner.height >= 6f)
            {
                DrawRect(new Rect(inner.x, inner.y, inner.width, 2f), new Color(1f, 1f, 1f, 0.22f));
                DrawRect(new Rect(inner.x, inner.y, 2f, inner.height), new Color(1f, 1f, 1f, 0.16f));
            }

            // Smooth trailing white-gold damage-drain ghost bar behind active fill!
            float clamped = Mathf.Clamp01(pct);
            if (ghostPct > clamped + 0.004f && inner.height > 0.5f)
            {
                float ghostW = inner.width * Mathf.Clamp01(ghostPct);
                Rect ghostR = new Rect(inner.x, inner.y, ghostW, inner.height);
                DrawRect(ghostR, ColGhostGold);
                DrawRect(new Rect(ghostR.x, ghostR.y, ghostR.width, Mathf.Max(2f, inner.height * 0.30f)),
                    new Color(1f, 1f, 1f, 0.55f));
            }

            // Clamped bar fill + optional crimson halftone overlay + glossy comic sheen + golden flash
            float fillW = inner.width * clamped;
            if (fillW > 0.5f && inner.height > 0.5f)
            {
                Rect fillR = new Rect(inner.x, inner.y, fillW, inner.height);
                DrawRect(fillR, fill);

                if (halftoneFill)
                {
                    DrawHalftoneOverlay(fillR, new Color(0.28f, 0.02f, 0.06f, 0.36f), 20f);
                }

                float shineH = Mathf.Max(2f, inner.height * 0.34f);
                DrawRect(new Rect(fillR.x, fillR.y, fillR.width, shineH), new Color(1f, 1f, 1f, 0.42f));

                if (animatedSheen && fillR.width > 18f)
                {
                    float cycle = (Time.unscaledTime * 0.65f) % 1.6f;
                    if (cycle < 1.0f)
                    {
                        float sheenW = Mathf.Min(26f, fillR.width * 0.30f);
                        float sheenX = fillR.x + (fillR.width - sheenW) * cycle;
                        DrawRect(new Rect(sheenX, fillR.y, sheenW, fillR.height), new Color(1f, 1f, 1f, 0.24f));
                        DrawRect(new Rect(sheenX + sheenW * 0.25f, fillR.y, sheenW * 0.35f, fillR.height), new Color(1f, 1f, 1f, 0.30f));
                    }
                }

                float shadeH = Mathf.Max(2f, inner.height * 0.22f);
                DrawRect(new Rect(fillR.x, fillR.yMax - shadeH, fillR.width, shadeH), new Color(0f, 0f, 0f, 0.20f));
            }

            // Electric golden XP shimmer flash on coin pickup!
            if (flashAlpha > 0.01f && inner.width > 1f && inner.height > 1f)
            {
                DrawRect(inner, WithAlpha(ColGold, flashAlpha * 0.52f));
                DrawRect(new Rect(inner.x, inner.y, inner.width, Mathf.Max(2f, inner.height * 0.35f)),
                    new Color(1f, 1f, 1f, flashAlpha * 0.65f));
            }

            if (!string.IsNullOrEmpty(label))
            {
                DrawOutlinedLabel(r, label, labelStyle ?? _barLabelStyle, Color.white, ColInk, 2);
            }
        }

        private void DrawHalftoneOverlay(Rect r, Color tint, float tileSize = 28f)
        {
            if (r.width <= 0.5f || r.height <= 0.5f) return;
            Texture2D ht = IconGenerator.GetHalftoneTexture();
            if (ht == null) return;
            Color prev = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(r, ht, new Rect(0f, 0f, r.width / tileSize, r.height / tileSize));
            GUI.color = prev;
        }

        private void DrawHalftoneStrip(Rect r, Color baseColor, float dotAlpha = 0.20f)
        {
            DrawRect(r, baseColor);
            DrawHalftoneOverlay(r, new Color(0.078f, 0.071f, 0.114f, dotAlpha), 22f);
            DrawRect(new Rect(r.x, r.y, r.width, 2f), new Color(1f, 1f, 1f, 0.40f));
            DrawRect(new Rect(r.x, r.yMax, r.width, 3f), ColInk);
        }

        private void DrawCornerTapeAccents(Rect r, float size = 20f, float alpha = 0.85f)
        {
            Texture2D tape = IconGenerator.GetCornerTapeTexture();
            if (tape == null) return;
            Color prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            // Top-left tape strip
            GUI.DrawTexture(new Rect(r.x - size * 0.22f, r.y - size * 0.22f, size, size), tape);
            // Top-right mirrored tape strip
            Matrix4x4 prevMat = GUI.matrix;
            Vector2 trCenter = new Vector2(r.xMax - size * 0.28f, r.y + size * 0.28f);
            GUIUtility.RotateAroundPivot(90f, trCenter);
            GUI.DrawTexture(new Rect(trCenter.x - size * 0.5f, trCenter.y - size * 0.5f, size, size), tape);
            GUI.matrix = prevMat;
            GUI.color = prev;
        }

        private void DrawTiltedStamp(Rect r, float angleDeg, Color fill, string text, GUIStyle style,
            Color textColor, float borderWidth = 3f, float shadowY = 3f)
        {
            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(angleDeg, r.center);
            DrawChunkyBox(r, fill, borderWidth, shadowY, 1f, true, true, new Color(0.078f, 0.071f, 0.114f, 0.12f));
            DrawInkLabel(r, text, style, textColor);
            GUI.matrix = prev;
        }

        private void DrawRarityGlowAndSparks(Rect r, Rarity rarity, bool isHackJob, float phaseOffset)
        {
            if (!isHackJob && rarity < Rarity.Nice) return;

            float t = Time.unscaledTime;
            float pulse = 0.55f + 0.45f * Mathf.Sin(t * 5.2f + phaseOffset);
            Color glowCol = isHackJob
                ? Color.Lerp(ColOrange, ColGold, pulse)
                : (rarity >= Rarity.OhWow ? ColOrange : ColPurple);

            // Outer glowing comic halo behind frame
            float pad = isHackJob ? 4.5f : 3.5f;
            DrawRect(new Rect(r.x - pad, r.y - pad, r.width + pad * 2f, r.height + pad * 2f),
                WithAlpha(glowCol, 0.30f + pulse * 0.34f));

            // 4-corner comic glow star bursts for Purple (Nice), Orange (Oh wow.), and HackJobs!
            float burstSz = (isHackJob ? 9f : 7f) + pulse * 2.5f;
            Vector2[] corners =
            {
                new Vector2(r.x, r.y),
                new Vector2(r.xMax, r.y),
                new Vector2(r.x, r.yMax),
                new Vector2(r.xMax, r.yMax)
            };
            for (int c = 0; c < 4; c++)
            {
                float cPulse = 0.6f + 0.4f * Mathf.Sin(t * 6.5f + phaseOffset + c * 1.57f);
                float sz = burstSz * cPulse;
                DrawRect(new Rect(corners[c].x - sz * 0.5f, corners[c].y - 1.5f, sz, 3f), WithAlpha(glowCol, 0.90f));
                DrawRect(new Rect(corners[c].x - 1.5f, corners[c].y - sz * 0.5f, 3f, sz), WithAlpha(glowCol, 0.90f));
                DrawRect(new Rect(corners[c].x - 1.5f, corners[c].y - 1.5f, 3f, 3f), Color.white);
            }

            // Animated orbiting golden sparks around forged HackJob perimeter!
            if (isHackJob)
            {
                float perim = (r.width + r.height) * 2f;
                for (int s = 0; s < 4; s++)
                {
                    float u = ((t * 0.55f + phaseOffset * 0.25f + s * 0.25f) % 1f) * perim;
                    float px, py;
                    if (u < r.width)
                    {
                        px = r.x + u;
                        py = r.y;
                    }
                    else if (u < r.width + r.height)
                    {
                        px = r.xMax;
                        py = r.y + (u - r.width);
                    }
                    else if (u < r.width * 2f + r.height)
                    {
                        px = r.xMax - (u - r.width - r.height);
                        py = r.yMax;
                    }
                    else
                    {
                        px = r.x;
                        py = r.yMax - (u - r.width * 2f - r.height);
                    }
                    DrawRect(new Rect(px - 3.5f, py - 3.5f, 7f, 7f), ColInk);
                    DrawRect(new Rect(px - 2.2f, py - 2.2f, 4.4f, 4.4f), (s % 2 == 0) ? ColGold : Color.white);
                }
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
            DrawChunkyBox(drawR, curFill, borderWidth, curShadow, 1f, true, hover, new Color(1f, 1f, 1f, 0.16f));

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
            GUIStyle style = null, bool outlinedText = false, float borderWidth = 4f, float shadowY = 6f)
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
