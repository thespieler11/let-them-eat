using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Core
{
    public class EquippedWeapon
    {
        public WeaponData Data;
        public int Level = 1;
        public bool IsHackJob = false;
        public float DamageBonus = 1f;
        public float CooldownMult = 1f;
        public float SizeBonus = 1f;
        public int BonusProjectiles = 0;
        public int BonusBounces = 0;
        public float Timer = 0f;
        public int BarrelToggle = 0;

        public string ActiveName => IsHackJob ? Data.hackJobName : Data.displayName;
        public Color ActiveColor => IsHackJob ? Data.hackJobColor : Data.tintColor;

        public EquippedWeapon(WeaponData data)
        {
            Data = data;
        }
    }

    public class EquippedItem
    {
        public ItemData Data;
        public int Level = 1;

        public bool IsHackJob => Data != null && Data.isHackJobItem;

        public EquippedItem(ItemData data, int level = 1)
        {
            Data = data;
            Level = level;
        }
    }

    public class RunStats
    {
        public CharacterData Character;
        public int Level = 1;
        public float CurrentXp = 0f;
        public float XpToNextLevel = 26f;
        public const float InitialXpToNextLevel = 26f;

        public static int ComputeNextXpThreshold(float currentXpToNext)
        {
            return Mathf.FloorToInt(currentXpToNext * 1.10f + 14f);
        }

        public int Gold = 0;
        public int Kills = 0;
        public int MinibossKills = 0;
        public int ChestsOpened = 0;
        public int HackJobsForged = 0;
        public int TotalPickupsCollected = 0;
        public int MallBucksEarned = 0;
        public int Floor2Splats = 0;
        public int SegwaysParked = 0;
        public int PharmacyBonusFoodItems = 0;
        public float ElapsedTime = 0f;
        public float TotalRunElapsedTime = 0f;

        // Multi-stage progression & non-respawning Food Court meal budget (Spec 021)
        public const int BaseFoodMealsPerRun = 9;
        public int CurrentStageIndex = 1;
        public int StagesCleared = 0;
        public int StageBossKills = 0;
        public int FoodMealsMax = BaseFoodMealsPerRun;
        public int FoodMealsRemaining = BaseFoodMealsPerRun;
        public int Stage1MealsEaten = 0;
        public int WindowsSmashedThisRun = 0;
        public int MastermindsSlainThisRun = 0;
        public bool RunVictory = false;

        // Release Candidate v1.0: Shift Tier Ascension, Daily Shift, Draft Reroll & Banish (Spec 025)
        public int ShiftTier = 1;
        public bool IsDailyShift = false;
        public string DailyShiftDate = "";
        public int RerollsLeft = 1;
        public int BanishesLeft = 1;
        public readonly HashSet<WeaponId> BanishedWeapons = new HashSet<WeaponId>();
        public readonly HashSet<ItemId> BanishedItems = new HashSet<ItemId>();

        // Local 2-Player Couch Co-op run state (Spec 030 — zero impact on Solo)
        public bool CoopEnabled = false;
        public int ReviveCount = 0;
        public int ReviveBucksSpent = 0;
        public bool P1Downed = false;
        public bool P2Downed = false;

        // Wave J (Spec 035 / T-038): Arcade Kill-Combo System (3.8s decay, economic Mall Bucks milestones)
        public const float ComboDecayDuration = 3.8f;
        public const int ComboVisibleMinCount = 5;
        public int ComboCount = 0;
        public float ComboTimer = 0f;
        public int MaxCombo = 0;
        public int ComboBucksEarned = 0;
        public int LastComboMilestone = 0;

        public static string GetComboTierLabel(int count)
        {
            if (count >= 70) return "MALL LEGEND!";
            if (count >= 35) return "SAVAGE!";
            if (count >= 15) return "HOT!";
            if (count >= ComboVisibleMinCount) return "COMBO";
            return "NONE";
        }

        public static string FormatComboStickerText(int count)
        {
            if (count < ComboVisibleMinCount) return "";
            if (count >= 70) return $"x{count} \u00B7 MALL LEGEND!";
            if (count >= 35) return $"x{count} \u00B7 SAVAGE!";
            if (count >= 15) return $"x{count} \u00B7 HOT!";
            return $"x{count}";
        }

        public static int GetComboMilestoneReward(int comboCount)
        {
            if (comboCount == 25) return 3;
            if (comboCount == 50) return 5;
            if (comboCount == 100) return 8;
            if (comboCount == 150) return 10;
            if (comboCount >= 200 && (comboCount % 50) == 0) return 10;
            return 0;
        }

        public int RegisterComboKill(out int milestoneHit)
        {
            milestoneHit = 0;
            ComboCount++;
            ComboTimer = ComboDecayDuration;
            if (ComboCount > MaxCombo) MaxCombo = ComboCount;

            int reward = GetComboMilestoneReward(ComboCount);
            if (reward > 0 && ComboCount > LastComboMilestone)
            {
                LastComboMilestone = ComboCount;
                milestoneHit = ComboCount;
                ComboBucksEarned += reward;
                return reward;
            }
            return 0;
        }

        public void TickCombo(float dt)
        {
            if (ComboCount <= 0)
            {
                ComboTimer = 0f;
                return;
            }
            ComboTimer -= dt;
            if (ComboTimer <= 0f)
            {
                ResetCombo();
            }
        }

        public void ResetCombo()
        {
            ComboCount = 0;
            ComboTimer = 0f;
            LastComboMilestone = 0;
        }

        public int ComputeReviveCost()
        {
            return 120 + 60 * Mathf.Max(0, ReviveCount) + 40 * Mathf.Max(0, CurrentStageIndex - 1);
        }

        public float MaxHp;
        public float CurrentHp;
        public float MoveSpeed;
        public float Armor;
        public float Thorns;
        public float DamageMult = 1f;
        public float AttackSpeedMult = 1f;
        public float SizeMult = 1f;
        public float KnockbackMult = 1f;
        public float CritChance = 0.08f;
        public float CritDamage = 1.80f;
        public float PickupRadius = 5.4f;
        public float XpGainMult = 1f;
        public float GoldGainMult = 1f;
        public float Luck = 0f;
        public float EliteDamageMult = 1f;
        public float AirborneDamageBonus = 0f;
        public float SlideBoost = 1f;
        public int BonusProjectiles = 0;
        public int BonusBounces = 0;
        public int ExtraJumps = 0;
        public float FallDamageResist = 0f;
        public float JumpBoost = 0f;

        // Kept at 0f for HordeManager compatibility (no longer granted by removed items)
        public float DeepFryerProcChance = 0f;
        public float MicrowaveChainChance = 0f;

        public float SkaterMomentumSpeed = 0f;
        public float ExtraArmDamageBonus = 0f;

        // HUNKY SUIT deliberate user-requested slow passive HP regen exception (still NO lifesteal!)
        public float HunkySuitRegenPerSec = 0f;

        // NanoTech Energy Shield (absorbs damage; thorns still reflect on hit)
        public float MaxShield = 0f;
        public float CurrentShield = 0f;
        public float ShieldRechargeDelay = 3.5f;
        public float ShieldRechargeRate = 8.0f;
        public float ShieldDelayTimer = 0f;

        // GOD'S GIFT (AR + Red Hat) independent diaper baby companion stats
        public int GodsGiftBabyCount = 0;
        public float GodsGiftDamage = 18f;
        public float GodsGiftCrawlSpeed = 4.2f;
        public float GodsGiftCooldown = 1.35f;
        public float GodsGiftRange = 17.5f;
        public float GodsGiftProjSpeed = 36f;

        public const int MaxWeaponSlots = 2;
        public const int MaxItemSlots = 4;
        public readonly List<EquippedWeapon> Weapons = new List<EquippedWeapon>();
        public readonly List<EquippedItem> EquippedItems = new List<EquippedItem>();
        public readonly Dictionary<ItemId, int> Items = new Dictionary<ItemId, int>();

        // Slot-free Small Stackable Pickups ("Snacks & Trinkets") from store chests
        public readonly Dictionary<PickupId, int> PickupStacks = new Dictionary<PickupId, int>();
        public readonly List<PickupId> PickupOrder = new List<PickupId>();

        public bool HasOpenWeaponSlot => Weapons.Count < MaxWeaponSlots;
        public bool HasOpenItemSlot => EquippedItems.Count < MaxItemSlots;
        public int TrikimboLevel => GetItemLevel(ItemId.GunsTrikimbo);
        public int GunsGoroLevel => GetItemLevel(ItemId.GunsGoro);
        public int GodsGiftLevel => GetItemLevel(ItemId.GodsGift);
        public int HunkySuitLevel => GetItemLevel(ItemId.HunkySuit);
        public int NanoTechLevel => GetItemLevel(ItemId.NanoTech);
        public bool HasGunsGoro => GunsGoroLevel > 0;
        public bool HasGunsTrikimbo => TrikimboLevel > 0 && !HasGunsGoro;
        public bool HasGodsGift => GodsGiftLevel > 0;
        public float ExtraArmDamageMult => 1f + ExtraArmDamageBonus;

        public void Initialize(CharacterData character, GameDatabase db, MetaProgression meta = null)
        {
            Character = character;
            Level = 1;
            CurrentXp = 0f;
            XpToNextLevel = InitialXpToNextLevel;
            Gold = 0;
            Kills = 0;
            MinibossKills = 0;
            ChestsOpened = 0;
            HackJobsForged = 0;
            TotalPickupsCollected = 0;
            MallBucksEarned = 0;
            Floor2Splats = 0;
            SegwaysParked = 0;
            PharmacyBonusFoodItems = meta != null ? meta.PharmacyBonusFoodItems : 0;
            ElapsedTime = 0f;
            TotalRunElapsedTime = 0f;
            CurrentStageIndex = 1;
            StagesCleared = 0;
            StageBossKills = 0;
            FoodMealsMax = BaseFoodMealsPerRun + PharmacyBonusFoodItems;
            FoodMealsRemaining = FoodMealsMax;
            Stage1MealsEaten = 0;
            WindowsSmashedThisRun = 0;
            MastermindsSlainThisRun = 0;
            RunVictory = false;

            ShiftTier = meta != null ? Mathf.Max(1, meta.SelectedShiftTier) : 1;
            IsDailyShift = false;
            DailyShiftDate = "";
            RerollsLeft = 1 + (meta != null ? meta.MallOfficeBonusRerolls : 0);
            BanishesLeft = 1 + (meta != null ? meta.MallOfficeBonusBanishes : 0);
            BanishedWeapons.Clear();
            BanishedItems.Clear();

            ReviveCount = 0;
            ReviveBucksSpent = 0;
            P1Downed = false;
            P2Downed = false;

            ComboCount = 0;
            ComboTimer = 0f;
            MaxCombo = 0;
            ComboBucksEarned = 0;
            LastComboMilestone = 0;

            float metaHpBonus = meta != null ? meta.MaxHpBonus : 0f;
            float metaSpeedMult = meta != null ? (1f + meta.MoveSpeedBonusMult) : 1f;
            float metaDamageMult = meta != null ? (1f + meta.DamageBonusMult + meta.CodexMasteryDamageBonusMult) : 1f;
            float metaXpMult = meta != null ? (1f + meta.XpGainBonusMult) : 1f;
            float metaLuckBonus = meta != null ? meta.LuckBonus : 0f;
            float weaponMasteryCritDmg = meta != null ? meta.WeaponMasteryCritDamageBonus : 0f;

            MaxHp = character.baseMaxHp + metaHpBonus;
            CurrentHp = MaxHp;
            MoveSpeed = character.baseMoveSpeed * metaSpeedMult;
            Armor = character.baseArmor;
            Thorns = 0f;
            DamageMult = metaDamageMult;
            AttackSpeedMult = 1f;
            SizeMult = 1f;
            KnockbackMult = 1f;
            CritChance = character.baseCritChance;
            CritDamage = (character.baseCritDamage > 0.5f ? character.baseCritDamage : 1.80f) + weaponMasteryCritDmg;
            PickupRadius = 5.4f;
            XpGainMult = metaXpMult;
            GoldGainMult = 1f;
            Luck = metaLuckBonus;
            EliteDamageMult = 1f;
            AirborneDamageBonus = 0f;
            SlideBoost = 1f;
            BonusProjectiles = 0;
            BonusBounces = 0;
            ExtraJumps = character.baseExtraJumps;
            FallDamageResist = 0f;
            JumpBoost = 0f;
            DeepFryerProcChance = 0f;
            MicrowaveChainChance = 0f;
            SkaterMomentumSpeed = 0f;
            ExtraArmDamageBonus = 0f;

            HunkySuitRegenPerSec = 0f;
            MaxShield = 0f;
            CurrentShield = 0f;
            ShieldRechargeDelay = db != null ? db.NanoTechRechargeDelay : 3.5f;
            ShieldRechargeRate = db != null ? db.NanoTechRechargeRate : 8.0f;
            ShieldDelayTimer = 0f;

            GodsGiftBabyCount = 0;
            GodsGiftDamage = db != null ? db.GodsGiftBaseDamage : 18f;
            GodsGiftCrawlSpeed = db != null ? db.GodsGiftBaseCrawlSpeed : 4.2f;
            GodsGiftCooldown = db != null ? db.GodsGiftBaseCooldown : 1.35f;
            GodsGiftRange = db != null ? db.GodsGiftBaseRange : 17.5f;
            GodsGiftProjSpeed = db != null ? db.GodsGiftProjSpeed : 36f;

            Weapons.Clear();
            EquippedItems.Clear();
            Items.Clear();
            PickupStacks.Clear();
            PickupOrder.Clear();

            AddOrUpgradeWeapon(db.GetWeapon(character.startingWeapon), Rarity.Common);
        }

        /// <summary>
        /// Exact Guns Trikimbo 3rd-gut-arm target copy logic:
        /// - Copies Weapon 1 (Weapons[0]) while Weapon 1 is NOT evolved.
        /// - If Weapon 1 IS evolved and Weapon 2 (Weapons[1]) exists -> copies Weapon 2.
        /// - If only 1 weapon exists -> copies Weapon 1.
        /// </summary>
        public EquippedWeapon GetTrikimboTarget()
        {
            if (Weapons.Count == 0) return null;
            var w0 = Weapons[0];
            if (!w0.IsHackJob) return w0;
            if (Weapons.Count > 1) return Weapons[1];
            return w0;
        }

        public EquippedWeapon GetGoroLowerRightTarget()
        {
            return Weapons.Count > 0 ? Weapons[0] : null;
        }

        public EquippedWeapon GetGoroLowerLeftTarget()
        {
            if (Weapons.Count > 1) return Weapons[1];
            return Weapons.Count > 0 ? Weapons[0] : null;
        }

        public float EffectiveMoveSpeed => MoveSpeed + SkaterMomentumSpeed;

        public bool HasItem(ItemId id) => GetEquippedItem(id) != null;

        public EquippedItem GetEquippedItem(ItemId id)
        {
            for (int i = 0; i < EquippedItems.Count; i++)
                if (EquippedItems[i].Data.id == id) return EquippedItems[i];
            return null;
        }

        public int GetItemLevel(ItemId id)
        {
            var eq = GetEquippedItem(id);
            return eq != null ? eq.Level : 0;
        }

        public int GetPickupStacks(PickupId id)
        {
            return PickupStacks.TryGetValue(id, out int count) ? count : 0;
        }

        private bool ConsumeItem(ItemId id)
        {
            for (int i = 0; i < EquippedItems.Count; i++)
            {
                if (EquippedItems[i].Data.id == id)
                {
                    EquippedItems.RemoveAt(i);
                    Items.Remove(id);
                    return true;
                }
            }
            Items.Remove(id);
            return false;
        }

        private bool ConsumeWeapon(WeaponId id)
        {
            for (int i = 0; i < Weapons.Count; i++)
            {
                if (Weapons[i].Data.id == id)
                {
                    Weapons.RemoveAt(i);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Checks if a HackJob recipe (weapon->weapon OR weapon+item->item) meets requirements:
        /// Equipped unevolved weapon >= requiredWeaponLevel AND catalyst item >= requiredCatalystLevel.
        /// </summary>
        public bool CanForgeHackJob(HackJobRecipe recipe)
        {
            if (recipe == null) return false;
            var w = GetEquippedWeapon(recipe.weaponId);
            if (w == null || w.IsHackJob) return false;
            if (w.Level < recipe.requiredWeaponLevel) return false;
            if (GetItemLevel(recipe.catalystItemId) < recipe.requiredCatalystLevel) return false;
            if (recipe.resultKind == HackJobResultKind.Item && HasItem(recipe.resultItemId)) return false;
            return true;
        }

        public List<HackJobRecipe> GetReadyHackJobs(GameDatabase db)
        {
            var ready = new List<HackJobRecipe>();
            if (db == null) return ready;
            for (int i = 0; i < db.HackJobs.Count; i++)
            {
                if (CanForgeHackJob(db.HackJobs[i]))
                    ready.Add(db.HackJobs[i]);
            }
            return ready;
        }

        /// <summary>
        /// Forges any of the 9 HackJobs:
        /// - Weapon result: replaces weapon in-place at Lv1; consumes catalyst (frees 1 item slot).
        /// - Item result (Hunky Suit, NanoTech, God's Gift, Guns Goro): consumes BOTH weapon (frees 1 weapon slot)
        ///   AND catalyst (frees 1 item slot); equips the resulting HackJob Item at Lv1 in an item slot.
        /// </summary>
        public bool ForgeHackJob(HackJobRecipe recipe, GameDatabase db)
        {
            if (recipe == null || db == null || !CanForgeHackJob(recipe)) return false;

            var w = GetEquippedWeapon(recipe.weaponId);
            if (w == null) return false;

            if (recipe.resultKind == HackJobResultKind.Weapon)
            {
                ConsumeItem(recipe.catalystItemId);

                w.IsHackJob = true;
                w.Level = 1; // Starts at Lv.1 as a freshly forged HackJob weapon!
                w.DamageBonus = Mathf.Max(w.DamageBonus * w.Data.hackJobDamageMult, w.Data.hackJobDamageMult * 1.45f);
                w.CooldownMult = Mathf.Max(0.24f, w.CooldownMult * w.Data.hackJobCooldownMult);
                w.SizeBonus = Mathf.Max(w.SizeBonus + 0.18f, 1.25f);
                HackJobsForged++;
                return true;
            }
            else
            {
                ConsumeWeapon(recipe.weaponId);
                ConsumeItem(recipe.catalystItemId);

                var resultData = db.GetItem(recipe.resultItemId);
                if (resultData == null) return false;

                if (EquippedItems.Count < MaxItemSlots)
                {
                    EquippedItems.Add(new EquippedItem(resultData, 1));
                    Items[resultData.id] = 1;
                }
                ApplyItemEffects(resultData, 1f, isInitialForge: true, db);
                HackJobsForged++;
                return true;
            }
        }

        public float ComputeDamageMultiplier(bool isAirborne, bool isEliteOrBoss)
        {
            float mult = DamageMult;
            if (Character != null && Character.id == CharacterId.SkaterTina) mult += SkaterMomentumSpeed * 0.05f;
            if (isAirborne && AirborneDamageBonus > 0f) mult += AirborneDamageBonus;
            if (isEliteOrBoss) mult *= EliteDamageMult;
            return mult;
        }

        public void ApplyLevelUpCharacterPassive()
        {
            if (Character == null) return;
            switch (Character.id)
            {
                case CharacterId.ChefBuck:
                    AttackSpeedMult += 0.025f;
                    KnockbackMult += 0.02f;
                    break;
                case CharacterId.SargeantSlaw:
                    Armor = Mathf.Min(0.75f, Armor + 0.025f);
                    Thorns += 4f;
                    break;
                case CharacterId.VexSixShooter:
                    CritChance += 0.025f;
                    CritDamage += 0.04f;
                    break;
                case CharacterId.SkaterTina:
                    MoveSpeed += 0.16f;
                    break;
                case CharacterId.OfficerPaul:
                    MoveSpeed += 0.10f;
                    AttackSpeedMult += 0.02f;
                    break;
                case CharacterId.JanitorLou:
                    MaxHp += 4f;
                    KnockbackMult += 0.025f;
                    break;
                case CharacterId.NyxGoth:
                    CritChance += 0.015f;
                    CritDamage += 0.04f;
                    break;
                case CharacterId.BoomerBob:
                    DamageMult += 0.025f;
                    SizeMult += 0.015f;
                    break;
            }
        }

        public bool HasWeapon(WeaponId id) => GetEquippedWeapon(id) != null;

        public EquippedWeapon GetEquippedWeapon(WeaponId id)
        {
            for (int i = 0; i < Weapons.Count; i++)
                if (Weapons[i].Data.id == id) return Weapons[i];
            return null;
        }

        public bool ConsumeFoodMeal()
        {
            if (FoodMealsRemaining <= 0) return false;
            FoodMealsRemaining = Mathf.Max(0, FoodMealsRemaining - 1);
            return true;
        }

        public void AddOrUpgradeWeapon(WeaponData data, Rarity rarity)
        {
            if (data == null) return;
            var existing = GetEquippedWeapon(data.id);
            if (existing == null)
            {
                if (Weapons.Count < MaxWeaponSlots) Weapons.Add(new EquippedWeapon(data));
                return;
            }

            // Spec 021 §5: Modest, steady base weapon level-ups (+12.5-15% dmg/lv for Common/Decent)
            // while Blue (Good) / Purple (Nice) / Orange ("Oh wow.") rolls feel genuinely transformative!
            existing.Level++;
            float dmgGain;
            float cdReduction;
            float sizeGain;
            switch (rarity)
            {
                case Rarity.Common:
                    dmgGain = 0.125f;
                    cdReduction = 0.035f;
                    sizeGain = 0.035f;
                    break;
                case Rarity.Decent:
                    dmgGain = 0.150f;
                    cdReduction = 0.045f;
                    sizeGain = 0.045f;
                    break;
                case Rarity.Good:
                    dmgGain = 0.210f;
                    cdReduction = 0.060f;
                    sizeGain = 0.060f;
                    break;
                case Rarity.Nice:
                    dmgGain = 0.290f;
                    cdReduction = 0.080f;
                    sizeGain = 0.080f;
                    break;
                case Rarity.OhWow:
                    dmgGain = 0.400f;
                    cdReduction = 0.105f;
                    sizeGain = 0.105f;
                    break;
                default:
                    dmgGain = 0.130f;
                    cdReduction = 0.035f;
                    sizeGain = 0.035f;
                    break;
            }

            existing.DamageBonus += dmgGain;
            existing.CooldownMult = Mathf.Max(0.28f, existing.CooldownMult * (1f - cdReduction));
            existing.SizeBonus += sizeGain;
            if ((rarity >= Rarity.Nice || existing.Level % 4 == 0) &&
                data.behavior != WeaponBehaviorKind.MeleeArc &&
                data.behavior != WeaponBehaviorKind.DefensiveAura &&
                data.behavior != WeaponBehaviorKind.FlameCone)
            {
                existing.BonusProjectiles += 1;
            }
            if (rarity >= Rarity.Nice && data.baseBounces > 0) existing.BonusBounces += 1;
        }

        public void ApplyTome(StatTomeId tome, Rarity rarity)
        {
            float m = RarityColors.GetMultiplier(rarity);
            switch (tome)
            {
                case StatTomeId.LeadTome:          DamageMult += 0.11f * m; break;
                case StatTomeId.TriggerFingerTome: AttackSpeedMult += 0.10f * m; break;
                case StatTomeId.QuantityTome:      BonusProjectiles += (rarity >= Rarity.OhWow ? 2 : 1); break;
                case StatTomeId.CardioTome:        MoveSpeed += 0.65f * m; SlideBoost += 0.08f * m; break;
                case StatTomeId.ThiccTome:
                    float hpAdd = 20f * m;
                    MaxHp += hpAdd;
                    Armor = Mathf.Min(0.70f, Armor + 0.025f * m);
                    break;
                case StatTomeId.MagnetTome:        PickupRadius += 1.4f * m; XpGainMult += 0.12f * m; break;
                case StatTomeId.CritTome:          CritChance += 0.06f * m; CritDamage += 0.16f * m; break;
            }
        }

        public bool AddItem(ItemData item, GameDatabase db = null) =>
            AddOrUpgradeItem(item, item != null ? item.rarity : Rarity.Common, db);

        public bool AddOrUpgradeItem(ItemData item, Rarity rarity, GameDatabase db = null)
        {
            if (item == null) return false;
            var existing = GetEquippedItem(item.id);
            if (existing == null)
            {
                if (EquippedItems.Count >= MaxItemSlots) return false;
                existing = new EquippedItem(item, 1);
                EquippedItems.Add(existing);
                Items[item.id] = 1;
            }
            else
            {
                existing.Level++;
                Items[item.id] = existing.Level;
            }

            float m = RarityColors.GetMultiplier(rarity);
            ApplyItemEffects(item, m, isInitialForge: false, db);
            return true;
        }

        /// <summary>
        /// Applies an instant slot-free Small Stackable Pickup ("Snack / Trinket") from a chest.
        /// Stacks unlimited; each stack gives a small rarity-scaled bonus (NO healing!).
        /// </summary>
        public string AddPickup(PickupData pickup, Rarity rarity)
        {
            if (pickup == null) return "";

            if (!PickupStacks.TryGetValue(pickup.id, out int count))
            {
                count = 0;
                PickupOrder.Add(pickup.id);
            }
            count++;
            PickupStacks[pickup.id] = count;
            TotalPickupsCollected++;

            float m = RarityColors.GetMultiplier(rarity);
            float v = pickup.baseValue * m;
            string detail;

            switch (pickup.id)
            {
                case PickupId.SnackCrumbs:
                    DamageMult += v;
                    detail = $"+{v * 100f:0.0}% DMG";
                    break;
                case PickupId.SneakerLace:
                    float spdAdd = (Character != null ? Character.baseMoveSpeed : 10f) * v;
                    MoveSpeed += spdAdd;
                    detail = $"+{v * 100f:0.0}% SPD";
                    break;
                case PickupId.LuckyPenny:
                    Luck += v;
                    detail = $"+{v * 100f:0.0}% LUCK";
                    break;
                case PickupId.RubberBand:
                    AttackSpeedMult += v;
                    detail = $"+{v * 100f:0.0}% ASPD";
                    break;
                case PickupId.MallMapScrap:
                    PickupRadius += v;
                    detail = $"+{v:0.00} MAG";
                    break;
                case PickupId.BandAidBox:
                    // Max HP ONLY — strictly NO heal!
                    MaxHp += v;
                    detail = $"+{Mathf.RoundToInt(v)} MAX HP";
                    break;
                case PickupId.ShinyButton:
                    CritChance += v;
                    detail = $"+{v * 100f:0.0}% CRIT";
                    break;
                case PickupId.GumWad:
                    KnockbackMult += v;
                    detail = $"+{v * 100f:0.0}% KB";
                    break;
                case PickupId.TinyOrbitingFork:
                    detail = $"ORBIT FORK x{count}";
                    break;
                case PickupId.PartyPopper:
                    detail = $"PARTY POPPER x{count}";
                    break;
                case PickupId.MiniMouseTrap:
                    detail = $"MOUSE-TRAP x{count}";
                    break;
                default:
                    detail = pickup.shortEffect;
                    break;
            }

            return $"{pickup.displayName.ToUpper()} x{count} ({detail}) [{RarityColors.GetLabel(rarity)}]";
        }

        private void ApplyItemEffects(ItemData item, float m, bool isInitialForge, GameDatabase db)
        {
            float p = item.primaryValue;
            float s = item.secondaryValue;
            float t = item.tertiaryValue;

            switch (item.id)
            {
                // --- 9 HackJob Catalysts (small passive effects before forging) ---
                case ItemId.SilverSpraypaint:
                    MaxHp += p * m;
                    break;
                case ItemId.Gunpowder:
                    DamageMult += p * m;
                    break;
                case ItemId.ExtraFinger:
                    AttackSpeedMult += p * m;
                    break;
                case ItemId.RedHat:
                    Luck += p * m;
                    break;
                case ItemId.Bong:
                    MaxHp += p * m;
                    Armor = Mathf.Min(0.75f, Armor + s * m);
                    break;
                case ItemId.BlackwaterContract:
                    EliteDamageMult += p * m;
                    GoldGainMult += s * m;
                    break;
                case ItemId.Vacuum:
                    PickupRadius += p * m;
                    break;
                case ItemId.BedBugs:
                    Thorns += p * m;
                    KnockbackMult += s * m;
                    break;
                case ItemId.GunsTrikimbo:
                    ExtraArmDamageBonus += p * m;
                    break;

                // --- 6 Kept Utility Items ---
                case ItemId.EnergySlushie:
                    MoveSpeed += p * m;
                    SlideBoost += s * m;
                    break;
                case ItemId.CouponBook:
                    XpGainMult += p * m;
                    GoldGainMult += s * m;
                    break;
                case ItemId.BerryBlastSmoothie:
                    AttackSpeedMult += p * m;
                    MoveSpeed += (Character != null ? Character.baseMoveSpeed : 10f) * s * m;
                    break;
                case ItemId.NitroCartWheels:
                    AirborneDamageBonus += p * m;
                    SlideBoost += s * m;
                    FallDamageResist = Mathf.Clamp(FallDamageResist + t * m, 0f, 0.75f);
                    break;
                case ItemId.GoldenBuffet:
                    BonusProjectiles += (m >= 2.25f ? 2 : 1);
                    DamageMult += p * m;
                    AttackSpeedMult += s * m;
                    break;
                case ItemId.VipMallPass:
                    Luck += p * m;
                    DamageMult += s * m;
                    MoveSpeed += t * m;
                    break;

                // --- 4 Weapon + Catalyst -> ITEM HackJob Results ---
                case ItemId.HunkySuit:
                    // Deliberate slow passive HP regen exception (~0.5 HP/s at Lv1, scaling w/ upgrades; NO lifesteal)
                    if (isInitialForge)
                    {
                        HunkySuitRegenPerSec = Mathf.Max(HunkySuitRegenPerSec, p);
                        Armor = Mathf.Min(0.75f, Armor + s);
                        MaxHp += t;
                    }
                    else
                    {
                        HunkySuitRegenPerSec += (p * 0.45f) * m;
                        Armor = Mathf.Min(0.75f, Armor + (s * 0.35f) * m);
                        MaxHp += (t * 0.6f) * m;
                    }
                    break;

                case ItemId.NanoTech:
                    if (isInitialForge)
                    {
                        MaxShield += p;
                        CurrentShield = MaxShield;
                        Thorns += s;
                        ShieldRechargeRate = Mathf.Max(ShieldRechargeRate, t);
                        if (db != null) ShieldRechargeDelay = db.NanoTechRechargeDelay;
                    }
                    else
                    {
                        float addShield = (p * 0.45f) * m;
                        MaxShield += addShield;
                        CurrentShield = Mathf.Min(MaxShield, CurrentShield + addShield);
                        Thorns += (s * 0.45f) * m;
                        ShieldRechargeRate += 1.5f * m;
                    }
                    break;

                case ItemId.GodsGift:
                {
                    int maxBabies = db != null ? db.GodsGiftMaxBabies : 4;
                    if (isInitialForge)
                    {
                        GodsGiftBabyCount = Mathf.Max(1, GodsGiftBabyCount);
                        GodsGiftDamage = p;
                        GodsGiftCrawlSpeed = s;
                        GodsGiftCooldown = t;
                        if (db != null)
                        {
                            GodsGiftRange = db.GodsGiftBaseRange;
                            GodsGiftProjSpeed = db.GodsGiftProjSpeed;
                        }
                    }
                    else
                    {
                        // Upgrades scale baby crawl speed, fire rate, and pistol damage
                        GodsGiftDamage += (p * 0.24f) * m;
                        GodsGiftCrawlSpeed = Mathf.Min(11.5f, GodsGiftCrawlSpeed + 0.55f * m);
                        GodsGiftCooldown = Mathf.Max(0.32f, GodsGiftCooldown * (1f - 0.08f * Mathf.Min(m, 2.2f)));

                        // LUCKY upgrades can add extra independent diaper babies (scales w/ Lv, rarity, & Luck up to cap)
                        if (GodsGiftBabyCount < maxBabies)
                        {
                            float baseChance = db != null ? db.GodsGiftExtraBabyBaseChance : 0.22f;
                            float extraChance = Mathf.Clamp01(baseChance + (m - 1f) * 0.28f + Luck * 0.35f + GodsGiftLevel * 0.04f);
                            if (UnityEngine.Random.value < extraChance)
                            {
                                GodsGiftBabyCount = Mathf.Min(maxBabies, GodsGiftBabyCount + 1);
                            }
                        }
                    }
                    break;
                }

                case ItemId.GunsGoro:
                    if (isInitialForge)
                    {
                        ExtraArmDamageBonus = Mathf.Max(ExtraArmDamageBonus, p);
                        DamageMult += s;
                        KnockbackMult += t;
                    }
                    else
                    {
                        ExtraArmDamageBonus += p * m;
                        DamageMult += (s * 0.5f) * m;
                    }
                    break;
            }
        }
    }
}
