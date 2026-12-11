using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Core
{
    /// <summary>
    /// Persistent Account Meta-Progression for the Mall Security Room Lobby (Spec 019):
    /// - Mall Bucks currency (starts new accounts with 150, earned in-run from kills, minibosses, doors & challenges)
    /// - 6 permanent Storefront Rental upgrades (Shoe Shop, Vitamin Shop, Mall Gym, Pharmacy, Arcade, Pawn Shop, Lv.0-5)
    /// - HackJob Codex (0/9 — permanently unlocks each HackJob forged in-run)
    /// - 4 Shift Challenges with progress & bonus Mall Bucks rewards
    /// Persisted via PlayerPrefs JSON under key "lte_meta_v1".
    /// </summary>
    public class MetaProgression
    {
        public const string SavePrefKey = "lte_meta_v1";
        public const int StartingMallBucks = 150;
        public const int StorefrontCount = 6;
        public const int MaxStorefrontLevel = 5;

        [Serializable]
        private class SavePayload
        {
            public int version = 1;
            public int mallBucks = StartingMallBucks;
            public int totalKills = 0;
            public int totalRuns = 0;
            public int shiftTier = 1;
            public int highestStageCleared = 0;
            public int totalVictories = 0;
            public int[] storefrontLevels = new int[StorefrontCount];
            public List<string> unlockedCodexHackJobs = new List<string>();
            public List<string> completedChallenges = new List<string>();
            public List<string> challengeProgressKeys = new List<string>();
            public List<int> challengeProgressVals = new List<int>();
        }

        public int MallBucks { get; private set; } = StartingMallBucks;
        public int TotalKills { get; private set; }
        public int TotalRuns { get; private set; }
        public int ShiftTier { get; private set; } = 1;
        public int HighestStageCleared { get; private set; }
        public int TotalVictories { get; private set; }

        private readonly int[] _storefrontLevels = new int[StorefrontCount];
        private readonly HashSet<string> _codexHackJobs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _codexOrdered = new List<string>();
        private readonly HashSet<string> _completedChallenges = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, int> _challengeProgress = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public event Action OnChanged;

        // --- Computed Permanent Storefront Rental Bonuses (Applied to RunStats & Food Courts) ---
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

        public int UnlockedCodexCount => _codexHackJobs.Count;

        public void Load()
        {
            ResetInMemoryToDefaults();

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
                ShiftTier = Mathf.Max(1, payload.shiftTier);
                HighestStageCleared = Mathf.Max(0, payload.highestStageCleared);
                TotalVictories = Mathf.Max(0, payload.totalVictories);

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
            }
            catch
            {
                ResetInMemoryToDefaults();
                Save();
            }
        }

        private void ResetInMemoryToDefaults()
        {
            MallBucks = StartingMallBucks;
            TotalKills = 0;
            TotalRuns = 0;
            ShiftTier = 1;
            HighestStageCleared = 0;
            TotalVictories = 0;
            for (int i = 0; i < StorefrontCount; i++) _storefrontLevels[i] = 0;
            _codexHackJobs.Clear();
            _codexOrdered.Clear();
            _completedChallenges.Clear();
            _challengeProgress.Clear();
        }

        public void Save()
        {
            var payload = new SavePayload
            {
                version = 1,
                mallBucks = MallBucks,
                totalKills = TotalKills,
                totalRuns = TotalRuns,
                shiftTier = ShiftTier,
                highestStageCleared = HighestStageCleared,
                totalVictories = TotalVictories,
                storefrontLevels = new int[StorefrontCount],
                unlockedCodexHackJobs = new List<string>(_codexOrdered),
                completedChallenges = new List<string>(_completedChallenges),
                challengeProgressKeys = new List<string>(),
                challengeProgressVals = new List<int>()
            };

            for (int i = 0; i < StorefrontCount; i++)
                payload.storefrontLevels[i] = _storefrontLevels[i];

            foreach (var kv in _challengeProgress)
            {
                payload.challengeProgressKeys.Add(kv.Key);
                payload.challengeProgressVals.Add(kv.Value);
            }

            string json = JsonUtility.ToJson(payload);
            PlayerPrefs.SetString(SavePrefKey, json);
            PlayerPrefs.Save();
        }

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
            }
            return dict;
        }

        public static string GetStorefrontTierLabel(int level)
        {
            switch (Mathf.Clamp(level, 0, MaxStorefrontLevel))
            {
                case 0: return "BOARDED";
                case 1: return "CLEANED";
                case 2: return "NEON";
                case 3: return "POLISHED";
                case 4: return "DELUXE";
                default: return "FLAGSHIP";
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

        public void RecordRunStarted()
        {
            TotalRuns++;
            Save();
        }

        public void RecordKill(bool isBoss, out int bucksAwarded)
        {
            TotalKills++;
            bucksAwarded = isBoss ? 25 : 1;
            MallBucks += bucksAwarded;
            // Persist immediately on boss kills or every 15 regular kills to avoid disk thrashing mid-horde
            if (isBoss || (TotalKills % 15) == 0)
            {
                Save();
            }
        }

        public int AwardDoorBreachBucks()
        {
            const int reward = 30;
            MallBucks += reward;
            Save();
            OnChanged?.Invoke();
            return reward;
        }

        public int RecordStageBossKillBucks(int stageIndex)
        {
            int reward = 60 + Mathf.Max(1, stageIndex) * 35;
            MallBucks += reward;
            Save();
            OnChanged?.Invoke();
            return reward;
        }

        public int RecordStageVictory(int clearedStageIndex, out bool unlockedNewTier)
        {
            unlockedNewTier = false;
            int clamped = Mathf.Clamp(clearedStageIndex, 1, 4);
            if (clamped > HighestStageCleared) HighestStageCleared = clamped;

            int payout;
            if (clamped >= 4)
            {
                TotalVictories++;
                ShiftTier = Mathf.Max(1, ShiftTier) + 1;
                unlockedNewTier = true;
                payout = 350 + (ShiftTier - 1) * 100;
            }
            else
            {
                payout = 75 * clamped;
            }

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

        public bool AdvanceChallenge(string challengeId, int delta, GameDatabase db, out string completedTitle, out int rewardBucks)
        {
            completedTitle = null;
            rewardBucks = 0;
            if (string.IsNullOrEmpty(challengeId) || delta <= 0) return false;
            int cur = GetChallengeProgress(challengeId) + delta;
            return SetChallengeProgress(challengeId, cur, db, out completedTitle, out rewardBucks);
        }

        public bool SetChallengeProgress(string challengeId, int value, GameDatabase db, out string completedTitle, out int rewardBucks)
        {
            completedTitle = null;
            rewardBucks = 0;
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
    }
}
