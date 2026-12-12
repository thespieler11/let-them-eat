using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Core
{
    /// <summary>
    /// Persistent Account Meta-Progression for Release Candidate v1.0 (Spec 025):
    /// - Mall Bucks currency (starts new accounts with 150, earned in-run with Security Desk & Shift Tier bonuses)
    /// - 8 permanent Storefront Rental upgrades (Shoe Shop, Vitamin Shop, Mall Gym, Pharmacy, Arcade, Pawn Shop, Mall Office, Security Desk; Lv.0-5)
    /// - 8 Survivors (4 starters + 4 unlockables via Shift Challenge OR Mall Bucks)
    /// - Selectable Shift Tier Ascension (1 .. MaxUnlockedShiftTier)
    /// - Daily Seeded Mall Challenge (UTC YYYYMMDD) + Personal Best tracking
    /// - 3-Tab Evidence Board: HackJob Codex (0/9, +1.5% DMG each), Weapon Mastery (0/9, +2% Crit DMG each), Shift Checklist (0/12)
    /// - Persisted Settings (Mouse Sensitivity, Music, SFX, Camera Distance) + Reset Save
    /// Persisted via PlayerPrefs JSON under key "lte_meta_v1".
    /// </summary>
    public class MetaProgression
    {
        public const string SavePrefKey = "lte_meta_v1";
        public const int StartingMallBucks = 150;
        public const int StorefrontCount = 8;
        public const int MaxStorefrontLevel = 5;
        public const int MaxRunHistoryEntries = 10;
        public const string GlyphModeAuto = "auto";
        public const string GlyphModeKbm = "kbm";
        public const string GlyphModeGamepad = "gamepad";

        [Serializable]
        private class SavePayload
        {
            public int version = 3;
            public int mallBucks = StartingMallBucks;
            public int totalKills = 0;
            public int totalRuns = 0;
            public int shiftTier = 1;
            public int maxUnlockedShiftTier = 1;
            public int highestStageCleared = 0;
            public int totalVictories = 0;
            public int[] storefrontLevels = new int[StorefrontCount];
            public List<string> unlockedCodexHackJobs = new List<string>();
            public List<string> masteredWeapons = new List<string>();
            public List<string> unlockedCharacters = new List<string>();
            public List<string> completedChallenges = new List<string>();
            public List<string> challengeProgressKeys = new List<string>();
            public List<int> challengeProgressVals = new List<int>();

            // Daily Shift Personal Best (UTC YYYYMMDD)
            public string dailyBestDate = "";
            public int dailyBestStage = 0;
            public float dailyBestTimeSec = 0f;
            public int dailyBestKills = 0;
            public int dailyBestScore = 0;

            // Persisted Settings
            public float mouseSensitivity = 1.0f;
            public bool musicEnabled = true;
            public bool sfxEnabled = true;
            public int cameraDistance = (int)CameraDistancePreset.Normal;

            // Spec 032: Persistent Run History (cap 10), All-Time Best Run & Steam Deck Accessibility Settings
            public List<RunHistoryEntry> runHistory = new List<RunHistoryEntry>();
            public BestRunStats bestRun;
            public float shakeScale = 1.0f;
            public bool showDamageNumbers = true;
            public bool highContrastTelegraphs = false;
            public string inputGlyphMode = GlyphModeAuto;
        }

        public int MallBucks { get; private set; } = StartingMallBucks;
        public int TotalKills { get; private set; }
        public int TotalRuns { get; private set; }
        public int SelectedShiftTier { get; private set; } = 1;
        public int MaxUnlockedShiftTier { get; private set; } = 1;
        public int ShiftTier => SelectedShiftTier;
        public int HighestStageCleared { get; private set; }
        public int TotalVictories { get; private set; }

        // Daily Shift Personal Best
        public string DailyBestDate { get; private set; } = "";
        public int DailyBestStage { get; private set; }
        public float DailyBestTimeSec { get; private set; }
        public int DailyBestKills { get; private set; }
        public int DailyBestScore { get; private set; }

        // Persisted Settings
        public float MouseSensitivity { get; private set; } = 1.0f;
        public bool MusicEnabled { get; private set; } = true;
        public bool SfxEnabled { get; private set; } = true;
        public CameraDistancePreset CameraDistance { get; private set; } = CameraDistancePreset.Normal;
        public float ShakeScale { get; private set; } = 1.0f;
        public bool ShowDamageNumbers { get; private set; } = true;
        public bool HighContrastTelegraphs { get; private set; } = false;
        public string InputGlyphMode { get; private set; } = GlyphModeAuto;

        // Persistent Run History (newest first, cap 10) & All-Time Best Shift
        public IReadOnlyList<RunHistoryEntry> RunHistory => _runHistory;
        public BestRunStats BestRun { get; private set; }

        private readonly int[] _storefrontLevels = new int[StorefrontCount];
        private readonly HashSet<string> _codexHackJobs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _codexOrdered = new List<string>();
        private readonly HashSet<WeaponId> _masteredWeapons = new HashSet<WeaponId>();
        private readonly HashSet<CharacterId> _unlockedCharacters = new HashSet<CharacterId>();
        private readonly HashSet<string> _completedChallenges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _challengeProgress = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        private readonly List<RunHistoryEntry> _runHistory = new List<RunHistoryEntry>();

        public event Action OnChanged;

        // --- Computed Permanent Storefront Rental Bonuses (Applied to RunStats, Draft & Payouts) ---
        public float MoveSpeedBonusMult => Mathf.Min(0.125f, GetStorefrontLevel(StorefrontId.ShoeShop) * 0.025f);
        public float MaxHpBonus => Mathf.Min(30f, GetStorefrontLevel(StorefrontId.VitaminShop) * 6f);
        public float DamageBonusMult => Mathf.Min(0.15f, GetStorefrontLevel(StorefrontId.MallGym) * 0.03f);
        public int PharmacyBonusFoodItems
        {
            get
            {
                int lv = GetStorefrontLevel(StorefrontId.Pharmacy);
                if (lv >= 4) return 2;
                if (lv >= 2) return 1;
                return 0;
            }
        }
        public float XpGainBonusMult => Mathf.Min(0.15f, GetStorefrontLevel(StorefrontId.Arcade) * 0.03f);
        public float LuckBonus => Mathf.Min(0.15f, GetStorefrontLevel(StorefrontId.PawnShop) * 0.03f);

        // Mall Office (Lv.1/3/5 -> +1 Reroll, Lv.2/4 -> +1 Banish; capped 3 bonus rerolls / 2 bonus banishes)
        public int MallOfficeBonusRerolls
        {
            get
            {
                int lv = GetStorefrontLevel(StorefrontId.MallOffice);
                if (lv >= 5) return 3;
                if (lv >= 3) return 2;
                if (lv >= 1) return 1;
                return 0;
            }
        }
        public int MallOfficeBonusBanishes
        {
            get
            {
                int lv = GetStorefrontLevel(StorefrontId.MallOffice);
                if (lv >= 4) return 2;
                if (lv >= 2) return 1;
                return 0;
            }
        }

        // Security Desk (+15% Mall Bucks/lv cap +75%, +10% Boss Bounty/lv cap +50%)
        public float SecurityDeskBucksBonusMult => Mathf.Min(0.75f, GetStorefrontLevel(StorefrontId.SecurityDesk) * 0.15f);
        public float SecurityDeskBossBountyMult => Mathf.Min(0.50f, GetStorefrontLevel(StorefrontId.SecurityDesk) * 0.10f);

        // Evidence Board Mastery Bonuses (Spec 025)
        public int UnlockedCodexCount => _codexHackJobs.Count;
        public float CodexMasteryDamageBonusMult => UnlockedCodexCount * 0.015f; // +1.5% permanent Account DMG per HackJob
        public int MasteredWeaponCount => _masteredWeapons.Count;
        public float WeaponMasteryCritDamageBonus => MasteredWeaponCount * 0.02f; // +2% permanent Crit DMG per Orange weapon

        // --- Shift Tier Ascension Scaling Helpers (Spec 025) ---
        public static float GetShiftTierHpMult(int tier) => 1f + Mathf.Max(0, tier - 1) * 0.18f;
        public static float GetShiftTierHordeMult(int tier) => 1f + Mathf.Max(0, tier - 1) * 0.12f;
        public static float GetShiftTierSpeedMult(int tier) => 1f + Mathf.Max(0, tier - 1) * 0.08f;
        public static float GetShiftTierMastermindIntervalMult(int tier) => Mathf.Max(0.45f, 1f - Mathf.Max(0, tier - 1) * 0.10f);
        public static float GetShiftTierBucksMult(int tier) => 1f + Mathf.Max(0, tier - 1) * 0.30f;

        public float ComputeActiveBucksMultiplier(bool isBossBounty = false, int activeShiftTier = -1)
        {
            int tier = activeShiftTier > 0 ? activeShiftTier : SelectedShiftTier;
            float mult = (1f + SecurityDeskBucksBonusMult) * GetShiftTierBucksMult(tier);
            if (isBossBounty) mult *= (1f + SecurityDeskBossBountyMult);
            return mult;
        }

        public static string GetTodayUtcDateKey()
        {
            return DateTime.UtcNow.ToString("yyyyMMdd");
        }

        public static int GetTodayUtcSeed()
        {
            string key = GetTodayUtcDateKey();
            return int.TryParse(key, out int seed) ? seed : 20261211;
        }

        public bool HasDailyBestForToday()
        {
            return !string.IsNullOrEmpty(DailyBestDate) && DailyBestDate == GetTodayUtcDateKey() && DailyBestScore > 0;
        }

        public bool RecordDailyShiftResult(int stageReached, float elapsedSec, int kills, int score)
        {
            string today = GetTodayUtcDateKey();
            bool isNewRecord = (DailyBestDate != today) || (score > DailyBestScore);
            if (isNewRecord)
            {
                DailyBestDate = today;
                DailyBestStage = Mathf.Clamp(stageReached, 1, 4);
                DailyBestTimeSec = Mathf.Max(0f, elapsedSec);
                DailyBestKills = Mathf.Max(0, kills);
                DailyBestScore = Mathf.Max(1, score);
                Save();
                OnChanged?.Invoke();
            }
            return isNewRecord;
        }

        public void Load()
        {
            ResetInMemoryToDefaults(keepSettings: false);

            if (!PlayerPrefs.HasKey(SavePrefKey))
            {
                Save();
                return;
            }

            string raw = PlayerPrefs.GetString(SavePrefKey, "");
            if (string.IsNullOrEmpty(raw))
            {
                Save();
                return;
            }

            try
            {
                var payload = JsonUtility.FromJson<SavePayload>(raw);
                if (payload == null) return;

                MallBucks = Mathf.Max(0, payload.mallBucks);
                TotalKills = Mathf.Max(0, payload.totalKills);
                TotalRuns = Mathf.Max(0, payload.totalRuns);
                HighestStageCleared = Mathf.Max(0, payload.highestStageCleared);
                TotalVictories = Mathf.Max(0, payload.totalVictories);

                int savedShift = Mathf.Max(1, payload.shiftTier);
                int savedMax = Mathf.Max(savedShift, payload.maxUnlockedShiftTier);
                MaxUnlockedShiftTier = Mathf.Max(1, savedMax);
                SelectedShiftTier = Mathf.Clamp(savedShift, 1, MaxUnlockedShiftTier);

                if (payload.storefrontLevels != null)
                {
                    int len = Mathf.Min(StorefrontCount, payload.storefrontLevels.Length);
                    for (int i = 0; i < len; i++)
                    {
                        _storefrontLevels[i] = Mathf.Clamp(payload.storefrontLevels[i], 0, MaxStorefrontLevel);
                    }
                }

                if (payload.unlockedCodexHackJobs != null)
                {
                    for (int i = 0; i < payload.unlockedCodexHackJobs.Count; i++)
                    {
                        string name = payload.unlockedCodexHackJobs[i];
                        if (!string.IsNullOrEmpty(name) && _codexHackJobs.Add(name))
                        {
                            _codexOrdered.Add(name);
                        }
                    }
                }

                if (payload.masteredWeapons != null)
                {
                    for (int i = 0; i < payload.masteredWeapons.Count; i++)
                    {
                        if (Enum.TryParse<WeaponId>(payload.masteredWeapons[i], true, out var wid))
                        {
                            _masteredWeapons.Add(wid);
                        }
                    }
                }

                EnsureStarterCharactersUnlocked();
                if (payload.unlockedCharacters != null)
                {
                    for (int i = 0; i < payload.unlockedCharacters.Count; i++)
                    {
                        if (Enum.TryParse<CharacterId>(payload.unlockedCharacters[i], true, out var cid))
                        {
                            _unlockedCharacters.Add(cid);
                        }
                    }
                }

                if (payload.completedChallenges != null)
                {
                    for (int i = 0; i < payload.completedChallenges.Count; i++)
                    {
                        string id = payload.completedChallenges[i];
                        if (!string.IsNullOrEmpty(id)) _completedChallenges.Add(id);
                    }
                }

                if (payload.challengeProgressKeys != null && payload.challengeProgressVals != null)
                {
                    int n = Mathf.Min(payload.challengeProgressKeys.Count, payload.challengeProgressVals.Count);
                    for (int i = 0; i < n; i++)
                    {
                        string key = payload.challengeProgressKeys[i];
                        if (!string.IsNullOrEmpty(key))
                            _challengeProgress[key] = Mathf.Max(0, payload.challengeProgressVals[i]);
                    }
                }

                // Migrate legacy "splat_2f_10" progress into RC "splat_2f_15" cleanly
                if (_challengeProgress.TryGetValue("splat_2f_10", out int legacySplats) &&
                    (!_challengeProgress.TryGetValue("splat_2f_15", out int curSplats) || legacySplats > curSplats))
                {
                    _challengeProgress["splat_2f_15"] = legacySplats;
                }

                DailyBestDate = payload.dailyBestDate ?? "";
                DailyBestStage = Mathf.Clamp(payload.dailyBestStage, 0, 4);
                DailyBestTimeSec = Mathf.Max(0f, payload.dailyBestTimeSec);
                DailyBestKills = Mathf.Max(0, payload.dailyBestKills);
                DailyBestScore = Mathf.Max(0, payload.dailyBestScore);

                // Settings (handle v1/v2 saves cleanly so defaults stay sane on upgrade)
                MouseSensitivity = payload.version >= 2
                    ? Mathf.Clamp(payload.mouseSensitivity, 0.4f, 2.2f)
                    : 1.0f;
                MusicEnabled = payload.version >= 2 ? payload.musicEnabled : true;
                SfxEnabled = payload.version >= 2 ? payload.sfxEnabled : true;
                CameraDistance = (CameraDistancePreset)Mathf.Clamp(
                    payload.version >= 2 ? payload.cameraDistance : (int)CameraDistancePreset.Normal,
                    0, 2);

                ShakeScale = payload.version >= 3 ? Mathf.Clamp01(payload.shakeScale) : 1.0f;
                ShowDamageNumbers = payload.version >= 3 ? payload.showDamageNumbers : true;
                HighContrastTelegraphs = payload.version >= 3 ? payload.highContrastTelegraphs : false;
                InputGlyphMode = payload.version >= 3
                    ? NormalizeInputGlyphMode(payload.inputGlyphMode)
                    : GlyphModeAuto;

                _runHistory.Clear();
                if (payload.runHistory != null)
                {
                    int limit = Mathf.Min(MaxRunHistoryEntries, payload.runHistory.Count);
                    for (int i = 0; i < limit; i++)
                    {
                        var entry = payload.runHistory[i];
                        if (entry != null)
                        {
                            if (entry.Weapons == null) entry.Weapons = new List<RunHistoryLoadoutSlot>();
                            if (entry.Items == null) entry.Items = new List<RunHistoryLoadoutSlot>();
                            _runHistory.Add(entry);
                        }
                    }
                }
                BestRun = new BestRunStats
                {
                    BestStage = Mathf.Max(0, payload.bestRun.BestStage),
                    BestKills = Mathf.Max(0, payload.bestRun.BestKills),
                    BestCombo = Mathf.Max(0, payload.bestRun.BestCombo),
                    BestTimeSec = Mathf.Max(0f, payload.bestRun.BestTimeSec),
                    BestBucks = Mathf.Max(0, payload.bestRun.BestBucks)
                };
                MergeBestRunFromHistory();
            }
            catch
            {
                ResetInMemoryToDefaults(keepSettings: false);
                Save();
            }
        }

        private void EnsureStarterCharactersUnlocked()
        {
            _unlockedCharacters.Add(CharacterId.ChefBuck);
            _unlockedCharacters.Add(CharacterId.SargeantSlaw);
            _unlockedCharacters.Add(CharacterId.VexSixShooter);
            _unlockedCharacters.Add(CharacterId.SkaterTina);
        }

        private void ResetInMemoryToDefaults(bool keepSettings)
        {
            float prevSens = MouseSensitivity;
            bool prevMusic = MusicEnabled;
            bool prevSfx = SfxEnabled;
            CameraDistancePreset prevCam = CameraDistance;
            float prevShake = ShakeScale;
            bool prevDmgNums = ShowDamageNumbers;
            bool prevHighContrast = HighContrastTelegraphs;
            string prevGlyphs = InputGlyphMode;

            MallBucks = StartingMallBucks;
            TotalKills = 0;
            TotalRuns = 0;
            SelectedShiftTier = 1;
            MaxUnlockedShiftTier = 1;
            HighestStageCleared = 0;
            TotalVictories = 0;
            for (int i = 0; i < StorefrontCount; i++) _storefrontLevels[i] = 0;
            _codexHackJobs.Clear();
            _codexOrdered.Clear();
            _masteredWeapons.Clear();
            _unlockedCharacters.Clear();
            EnsureStarterCharactersUnlocked();
            _completedChallenges.Clear();
            _challengeProgress.Clear();
            _runHistory.Clear();
            BestRun = default;
            DailyBestDate = "";
            DailyBestStage = 0;
            DailyBestTimeSec = 0f;
            DailyBestKills = 0;
            DailyBestScore = 0;

            if (keepSettings)
            {
                MouseSensitivity = prevSens;
                MusicEnabled = prevMusic;
                SfxEnabled = prevSfx;
                CameraDistance = prevCam;
                ShakeScale = prevShake;
                ShowDamageNumbers = prevDmgNums;
                HighContrastTelegraphs = prevHighContrast;
                InputGlyphMode = NormalizeInputGlyphMode(prevGlyphs);
            }
            else
            {
                MouseSensitivity = 1.0f;
                MusicEnabled = true;
                SfxEnabled = true;
                CameraDistance = CameraDistancePreset.Normal;
                ShakeScale = 1.0f;
                ShowDamageNumbers = true;
                HighContrastTelegraphs = false;
                InputGlyphMode = GlyphModeAuto;
            }
        }

        public void ResetSave(bool keepSettings = true)
        {
            ResetInMemoryToDefaults(keepSettings);
            Save();
            OnChanged?.Invoke();
        }

        public void Save()
        {
            var payload = new SavePayload
            {
                version = 3,
                mallBucks = MallBucks,
                totalKills = TotalKills,
                totalRuns = TotalRuns,
                shiftTier = SelectedShiftTier,
                maxUnlockedShiftTier = MaxUnlockedShiftTier,
                highestStageCleared = HighestStageCleared,
                totalVictories = TotalVictories,
                storefrontLevels = new int[StorefrontCount],
                unlockedCodexHackJobs = new List<string>(_codexOrdered),
                masteredWeapons = new List<string>(),
                unlockedCharacters = new List<string>(),
                completedChallenges = new List<string>(_completedChallenges),
                challengeProgressKeys = new List<string>(),
                challengeProgressVals = new List<int>(),
                dailyBestDate = DailyBestDate ?? "",
                dailyBestStage = DailyBestStage,
                dailyBestTimeSec = DailyBestTimeSec,
                dailyBestKills = DailyBestKills,
                dailyBestScore = DailyBestScore,
                mouseSensitivity = MouseSensitivity,
                musicEnabled = MusicEnabled,
                sfxEnabled = SfxEnabled,
                cameraDistance = (int)CameraDistance,
                runHistory = new List<RunHistoryEntry>(_runHistory),
                bestRun = BestRun,
                shakeScale = ShakeScale,
                showDamageNumbers = ShowDamageNumbers,
                highContrastTelegraphs = HighContrastTelegraphs,
                inputGlyphMode = NormalizeInputGlyphMode(InputGlyphMode)
            };

            for (int i = 0; i < StorefrontCount; i++)
                payload.storefrontLevels[i] = _storefrontLevels[i];

            foreach (var wid in _masteredWeapons)
                payload.masteredWeapons.Add(wid.ToString());

            foreach (var cid in _unlockedCharacters)
                payload.unlockedCharacters.Add(cid.ToString());

            foreach (var kv in _challengeProgress)
            {
                payload.challengeProgressKeys.Add(kv.Key);
                payload.challengeProgressVals.Add(kv.Value);
            }

            string json = JsonUtility.ToJson(payload);
            PlayerPrefs.SetString(SavePrefKey, json);
            PlayerPrefs.Save();
        }

        // --- Settings Mutators ---
        public static string NormalizeInputGlyphMode(string mode)
        {
            if (string.IsNullOrEmpty(mode)) return GlyphModeAuto;
            string m = mode.Trim().ToLowerInvariant();
            if (m == "kbm" || m == "kb+mouse" || m == "keyboard" || m == "mouse") return GlyphModeKbm;
            if (m == "gamepad" || m == "xbox" || m == "deck" || m == "steamdeck" || m == "controller") return GlyphModeGamepad;
            return GlyphModeAuto;
        }

        public void SetMouseSensitivity(float value, bool persist = true)
        {
            MouseSensitivity = Mathf.Clamp(value, 0.4f, 2.2f);
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetMusicEnabled(bool enabled, bool persist = true)
        {
            MusicEnabled = enabled;
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetSfxEnabled(bool enabled, bool persist = true)
        {
            SfxEnabled = enabled;
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetCameraDistance(CameraDistancePreset preset, bool persist = true)
        {
            CameraDistance = preset;
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetShakeScale(float scale, bool persist = true)
        {
            ShakeScale = Mathf.Clamp01(scale);
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetShowDamageNumbers(bool enabled, bool persist = true)
        {
            ShowDamageNumbers = enabled;
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetHighContrastTelegraphs(bool enabled, bool persist = true)
        {
            HighContrastTelegraphs = enabled;
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void SetInputGlyphMode(string mode, bool persist = true)
        {
            InputGlyphMode = NormalizeInputGlyphMode(mode);
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void RecordRunHistory(RunHistoryEntry entry, bool persist = true)
        {
            if (entry == null) return;
            if (string.IsNullOrEmpty(entry.Id))
            {
                entry.Id = $"run_{DateTime.UtcNow.Ticks}_{_runHistory.Count}";
            }
            if (string.IsNullOrEmpty(entry.Timestamp))
            {
                entry.Timestamp = DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm");
            }
            if (entry.Weapons == null) entry.Weapons = new List<RunHistoryLoadoutSlot>();
            if (entry.Items == null) entry.Items = new List<RunHistoryLoadoutSlot>();

            _runHistory.Insert(0, entry);
            while (_runHistory.Count > MaxRunHistoryEntries)
            {
                _runHistory.RemoveAt(_runHistory.Count - 1);
            }

            UpdateBestRunWithEntry(entry);
            if (persist) Save();
            OnChanged?.Invoke();
        }

        private void UpdateBestRunWithEntry(RunHistoryEntry entry)
        {
            if (entry == null) return;
            var b = BestRun;
            if (entry.StageReached > b.BestStage) b.BestStage = entry.StageReached;
            if (entry.Kills > b.BestKills) b.BestKills = entry.Kills;
            if (entry.MaxCombo > b.BestCombo) b.BestCombo = entry.MaxCombo;
            if (entry.TimeSec > b.BestTimeSec) b.BestTimeSec = entry.TimeSec;
            if (entry.MallBucksEarned > b.BestBucks) b.BestBucks = entry.MallBucksEarned;
            BestRun = b;
        }

        public bool RecordBestCombo(int combo, bool persist = false)
        {
            if (combo <= BestRun.BestCombo) return false;
            var b = BestRun;
            b.BestCombo = combo;
            BestRun = b;
            if (persist) Save();
            OnChanged?.Invoke();
            return true;
        }

        private void MergeBestRunFromHistory()
        {
            for (int i = 0; i < _runHistory.Count; i++)
            {
                UpdateBestRunWithEntry(_runHistory[i]);
            }
        }

        public static float GetCameraDistanceMultiplier(CameraDistancePreset preset)
        {
            switch (preset)
            {
                case CameraDistancePreset.Tight: return 0.84f;
                case CameraDistancePreset.Wide:  return 1.20f;
                default:                         return 1.00f;
            }
        }

        // --- Shift Tier Selection ---
        public bool SetSelectedShiftTier(int tier, bool allowUnlockUpToTier = false)
        {
            int clamped = Mathf.Max(1, tier);
            if (allowUnlockUpToTier && clamped > MaxUnlockedShiftTier)
            {
                MaxUnlockedShiftTier = clamped;
            }
            clamped = Mathf.Clamp(clamped, 1, MaxUnlockedShiftTier);
            if (clamped == SelectedShiftTier && !allowUnlockUpToTier) return false;
            SelectedShiftTier = clamped;
            Save();
            OnChanged?.Invoke();
            return true;
        }

        // --- Survivor Unlocks ---
        public bool IsCharacterUnlocked(CharacterId id)
        {
            EnsureStarterCharactersUnlocked();
            return _unlockedCharacters.Contains(id);
        }

        public bool UnlockCharacter(CharacterId id, bool persist = true)
        {
            EnsureStarterCharactersUnlocked();
            if (_unlockedCharacters.Add(id))
            {
                if (persist) Save();
                OnChanged?.Invoke();
                return true;
            }
            return false;
        }

        public void UnlockAllCharacters()
        {
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
            {
                _unlockedCharacters.Add(id);
            }
            Save();
            OnChanged?.Invoke();
        }

        public string[] GetUnlockedCharactersArray()
        {
            EnsureStarterCharactersUnlocked();
            var list = new List<string>(_unlockedCharacters.Count);
            foreach (CharacterId id in Enum.GetValues(typeof(CharacterId)))
            {
                if (_unlockedCharacters.Contains(id))
                    list.Add(id.ToString());
            }
            return list.ToArray();
        }

        public bool TryBuyCharacterUnlock(CharacterId id, GameDatabase db, out string statusMessage)
        {
            statusMessage = "";
            if (IsCharacterUnlocked(id))
            {
                statusMessage = "SURVIVOR ALREADY UNLOCKED!";
                return false;
            }
            var ch = db != null ? db.GetCharacter(id) : null;
            if (ch == null)
            {
                statusMessage = "Unknown survivor";
                return false;
            }
            int cost = Mathf.Max(0, ch.unlockCostBucks);
            if (MallBucks < cost)
            {
                statusMessage = $"NEED ${cost} MALL BUCKS!";
                return false;
            }
            MallBucks -= cost;
            _unlockedCharacters.Add(id);
            Save();
            OnChanged?.Invoke();
            statusMessage = $"UNLOCKED {ch.displayName.ToUpper()}!";
            return true;
        }

        // --- Weapon Mastery (0/9 Orange "Oh wow.") ---
        public bool IsWeaponMastered(WeaponId id)
        {
            return _masteredWeapons.Contains(id);
        }

        public bool RecordWeaponMastery(WeaponId id)
        {
            if (_masteredWeapons.Add(id))
            {
                Save();
                OnChanged?.Invoke();
                return true;
            }
            return false;
        }

        public string[] GetMasteredWeaponsArray()
        {
            var list = new List<string>(_masteredWeapons.Count);
            foreach (WeaponId wid in Enum.GetValues(typeof(WeaponId)))
            {
                if (_masteredWeapons.Contains(wid))
                    list.Add(wid.ToString());
            }
            return list.ToArray();
        }

        // --- Storefront Upgrades ---
        public int GetStorefrontLevel(StorefrontId id)
        {
            int idx = (int)id;
            if (idx < 0 || idx >= StorefrontCount) return 0;
            return _storefrontLevels[idx];
        }

        public int GetStorefrontLevel(string key, GameDatabase db)
        {
            var sf = db != null ? db.GetStorefrontByKey(key) : null;
            return sf != null ? GetStorefrontLevel(sf.id) : 0;
        }

        public Dictionary<string, int> BuildStorefrontLevelsDictionary(GameDatabase db)
        {
            var dict = new Dictionary<string, int>(StorefrontCount);
            if (db != null && db.Storefronts != null && db.Storefronts.Count > 0)
            {
                for (int i = 0; i < db.Storefronts.Count; i++)
                {
                    var sf = db.Storefronts[i];
                    dict[sf.key] = GetStorefrontLevel(sf.id);
                }
            }
            else
            {
                dict["shoe_shop"] = GetStorefrontLevel(StorefrontId.ShoeShop);
                dict["vitamin_shop"] = GetStorefrontLevel(StorefrontId.VitaminShop);
                dict["mall_gym"] = GetStorefrontLevel(StorefrontId.MallGym);
                dict["pharmacy"] = GetStorefrontLevel(StorefrontId.Pharmacy);
                dict["arcade"] = GetStorefrontLevel(StorefrontId.Arcade);
                dict["pawn_shop"] = GetStorefrontLevel(StorefrontId.PawnShop);
                dict["mall_office"] = GetStorefrontLevel(StorefrontId.MallOffice);
                dict["security_desk"] = GetStorefrontLevel(StorefrontId.SecurityDesk);
            }
            return dict;
        }

        public static string GetStorefrontTierLabel(int level)
        {
            switch (Mathf.Clamp(level, 0, MaxStorefrontLevel))
            {
                case 0: return "SHUTTERED";
                case 1: return "OPEN";
                case 2: return "POPULAR";
                case 3: return "BOUTIQUE";
                case 4: return "FLAGSHIP";
                default: return "\u2605 DELUXE \u2605";
            }
        }

        public void SetStorefrontLevelsForDebug(int[] levels, bool persist = false)
        {
            if (levels == null) return;
            int n = Mathf.Min(StorefrontCount, levels.Length);
            for (int i = 0; i < n; i++)
            {
                _storefrontLevels[i] = Mathf.Clamp(levels[i], 0, MaxStorefrontLevel);
            }
            if (persist) Save();
            OnChanged?.Invoke();
        }

        public void GetDioramaCounts(out int upgradedBays, out int deluxeBays)
        {
            upgradedBays = 0;
            deluxeBays = 0;
            for (int i = 0; i < StorefrontCount; i++)
            {
                if (_storefrontLevels[i] >= 1) upgradedBays++;
                if (_storefrontLevels[i] >= MaxStorefrontLevel) deluxeBays++;
            }
        }

        public string FormatCurrentStorefrontBonus(StorefrontUpgradeData sf)
        {
            if (sf == null) return "";
            int lv = GetStorefrontLevel(sf.id);
            switch (sf.id)
            {
                case StorefrontId.ShoeShop:
                    return $"+{lv * 2.5f:0.#}% SPD";
                case StorefrontId.VitaminShop:
                    return $"+{lv * 6} MAX HP";
                case StorefrontId.MallGym:
                    return $"+{lv * 3}% DMG";
                case StorefrontId.Pharmacy:
                    int bonus = lv >= 4 ? 2 : (lv >= 2 ? 1 : 0);
                    return $"+{bonus} FOOD";
                case StorefrontId.Arcade:
                    return $"+{lv * 3}% XP";
                case StorefrontId.PawnShop:
                    return $"+{lv * 3}% LUCK";
                case StorefrontId.MallOffice:
                    return $"+{MallOfficeBonusRerolls} RR / +{MallOfficeBonusBanishes} BN";
                case StorefrontId.SecurityDesk:
                    return $"+{lv * 15}% BUCKS";
                default:
                    return $"LV.{lv}";
            }
        }

        public int GrantMallBucks(int amount, bool persist = true)
        {
            if (amount == 0) return MallBucks;
            MallBucks = Mathf.Max(0, MallBucks + amount);
            if (persist) Save();
            OnChanged?.Invoke();
            return MallBucks;
        }

        /// <summary>
        /// Immediately deducts account Mall Bucks (e.g. expensive 2P Co-op revive cost) and persists to save data.
        /// Returns false without mutating balance if funds are insufficient.
        /// </summary>
        public bool TrySpendMallBucks(int cost, bool persist = true)
        {
            if (cost <= 0) return true;
            if (MallBucks < cost) return false;
            MallBucks -= cost;
            if (persist) Save();
            OnChanged?.Invoke();
            return true;
        }

        public void RecordRunStarted()
        {
            TotalRuns++;
            Save();
        }

        public void RecordKill(bool isBoss, out int bucksAwarded, int activeShiftTier = -1)
        {
            TotalKills++;
            int baseBucks = isBoss ? 25 : 1;
            float mult = ComputeActiveBucksMultiplier(isBossBounty: isBoss, activeShiftTier: activeShiftTier);
            bucksAwarded = Mathf.Max(1, Mathf.RoundToInt(baseBucks * mult));
            MallBucks += bucksAwarded;
            if (isBoss || (TotalKills % 15) == 0)
            {
                Save();
            }
        }

        public int AwardDoorBreachBucks(int activeShiftTier = -1)
        {
            float mult = ComputeActiveBucksMultiplier(isBossBounty: false, activeShiftTier: activeShiftTier);
            int reward = Mathf.Max(30, Mathf.RoundToInt(30f * mult));
            MallBucks += reward;
            Save();
            OnChanged?.Invoke();
            return reward;
        }

        public int RecordStageBossKillBucks(int stageIndex, int activeShiftTier = -1)
        {
            int baseReward = 60 + Mathf.Max(1, stageIndex) * 35;
            float mult = ComputeActiveBucksMultiplier(isBossBounty: true, activeShiftTier: activeShiftTier);
            int reward = Mathf.RoundToInt(baseReward * mult);
            MallBucks += reward;
            Save();
            OnChanged?.Invoke();
            return reward;
        }

        public int RecordStageVictory(int clearedStageIndex, out bool unlockedNewTier, int activeShiftTier = -1)
        {
            unlockedNewTier = false;
            int tier = activeShiftTier > 0 ? activeShiftTier : SelectedShiftTier;
            int clamped = Mathf.Clamp(clearedStageIndex, 1, 4);
            if (clamped > HighestStageCleared) HighestStageCleared = clamped;

            int basePayout;
            if (clamped >= 4)
            {
                TotalVictories++;
                if (tier >= MaxUnlockedShiftTier)
                {
                    MaxUnlockedShiftTier = tier + 1;
                    SelectedShiftTier = MaxUnlockedShiftTier;
                    unlockedNewTier = true;
                }
                basePayout = 350 + (tier - 1) * 100;
            }
            else
            {
                basePayout = 75 * clamped;
            }

            float mult = ComputeActiveBucksMultiplier(isBossBounty: clamped >= 4, activeShiftTier: tier);
            int payout = Mathf.RoundToInt(basePayout * mult);

            MallBucks += payout;
            Save();
            OnChanged?.Invoke();
            return payout;
        }

        public bool TryBuyStorefrontUpgrade(StorefrontId id, GameDatabase db, out string statusMessage)
        {
            statusMessage = "";
            if (db == null)
            {
                statusMessage = "Database unavailable";
                return false;
            }
            var sf = db.GetStorefront(id);
            if (sf == null)
            {
                statusMessage = "Unknown storefront";
                return false;
            }

            int idx = (int)id;
            int curLv = _storefrontLevels[idx];
            if (curLv >= sf.maxLevel)
            {
                statusMessage = $"{sf.displayName.ToUpper()} ALREADY MAXED!";
                return false;
            }

            int cost = sf.GetCostForNextLevel(curLv);
            if (MallBucks < cost)
            {
                statusMessage = $"NEED ${cost} MALL BUCKS!";
                return false;
            }

            MallBucks -= cost;
            _storefrontLevels[idx] = curLv + 1;
            Save();
            OnChanged?.Invoke();
            statusMessage = $"{sf.displayName.ToUpper()} LV.{curLv + 1} ({GetStorefrontTierLabel(curLv + 1)})!";
            return true;
        }

        public bool TryBuyStorefrontUpgrade(string storefrontKey, GameDatabase db, out string statusMessage)
        {
            statusMessage = "";
            var sf = db != null ? db.GetStorefrontByKey(storefrontKey) : null;
            if (sf == null)
            {
                statusMessage = $"Unknown storefront: {storefrontKey}";
                return false;
            }
            return TryBuyStorefrontUpgrade(sf.id, db, out statusMessage);
        }

        public bool UnlockCodexHackJob(string hackJobName)
        {
            if (string.IsNullOrEmpty(hackJobName)) return false;
            if (_codexHackJobs.Add(hackJobName))
            {
                _codexOrdered.Add(hackJobName);
                Save();
                OnChanged?.Invoke();
                return true;
            }
            return false;
        }

        public bool IsCodexHackJobUnlocked(string hackJobName)
        {
            if (string.IsNullOrEmpty(hackJobName)) return false;
            return _codexHackJobs.Contains(hackJobName);
        }

        public string[] GetUnlockedCodexArray()
        {
            return _codexOrdered.ToArray();
        }

        public int GetChallengeProgress(string challengeId)
        {
            if (string.IsNullOrEmpty(challengeId)) return 0;
            return _challengeProgress.TryGetValue(challengeId, out int val) ? val : 0;
        }

        public bool IsChallengeCompleted(string challengeId)
        {
            if (string.IsNullOrEmpty(challengeId)) return false;
            return _completedChallenges.Contains(challengeId);
        }

        public string[] GetCompletedChallengesArray()
        {
            var arr = new string[_completedChallenges.Count];
            _completedChallenges.CopyTo(arr);
            return arr;
        }

        public bool AdvanceChallenge(string challengeId, int delta, GameDatabase db,
            out string completedTitle, out int rewardBucks, out bool unlockedChar, out CharacterId unlockedCharId)
        {
            completedTitle = null;
            rewardBucks = 0;
            unlockedChar = false;
            unlockedCharId = CharacterId.ChefBuck;
            if (string.IsNullOrEmpty(challengeId) || delta <= 0) return false;
            int cur = GetChallengeProgress(challengeId) + delta;
            return SetChallengeProgress(challengeId, cur, db, out completedTitle, out rewardBucks, out unlockedChar, out unlockedCharId);
        }

        public bool SetChallengeProgress(string challengeId, int value, GameDatabase db,
            out string completedTitle, out int rewardBucks, out bool unlockedChar, out CharacterId unlockedCharId)
        {
            completedTitle = null;
            rewardBucks = 0;
            unlockedChar = false;
            unlockedCharId = CharacterId.ChefBuck;
            if (string.IsNullOrEmpty(challengeId)) return false;

            int prev = GetChallengeProgress(challengeId);
            int next = Mathf.Max(prev, value);
            _challengeProgress[challengeId] = next;

            var ch = db != null ? db.GetShiftChallenge(challengeId) : null;
            if (ch != null && !_completedChallenges.Contains(challengeId) && next >= ch.targetCount)
            {
                _completedChallenges.Add(challengeId);
                MallBucks += ch.rewardBucks;
                completedTitle = ch.title;
                rewardBucks = ch.rewardBucks;
                if (ch.hasCharacterUnlock && UnlockCharacter(ch.unlocksCharacter, persist: false))
                {
                    unlockedChar = true;
                    unlockedCharId = ch.unlocksCharacter;
                }
                Save();
                OnChanged?.Invoke();
                return true;
            }

            if (next != prev)
            {
                Save();
                OnChanged?.Invoke();
            }
            return false;
        }

        // Backward-compatible overloads
        public bool AdvanceChallenge(string challengeId, int delta, GameDatabase db, out string completedTitle, out int rewardBucks)
        {
            return AdvanceChallenge(challengeId, delta, db, out completedTitle, out rewardBucks, out _, out _);
        }

        public bool SetChallengeProgress(string challengeId, int value, GameDatabase db, out string completedTitle, out int rewardBucks)
        {
            return SetChallengeProgress(challengeId, value, db, out completedTitle, out rewardBucks, out _, out _);
        }
    }
}
