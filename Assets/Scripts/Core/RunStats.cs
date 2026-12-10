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
        public float XpToNextLevel = 22f;
        public int Gold = 0;
        public int Kills = 0;
        public int MinibossKills = 0;
        public int ChestsOpened = 0;
        public int HackJobsForged = 0;
        public float ElapsedTime = 0f;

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
        public float PickupRadius = 4.6f;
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
        public float DeepFryerProcChance = 0f;
        public float MicrowaveChainChance = 0f;
        public float SkaterMomentumSpeed = 0f;
        public float ExtraArmDamageBonus = 0f;

        public const int MaxWeaponSlots = 2;
        public const int MaxItemSlots = 4;
        public readonly List<EquippedWeapon> Weapons = new List<EquippedWeapon>();
        public readonly List<EquippedItem> EquippedItems = new List<EquippedItem>();
        public readonly Dictionary<ItemId, int> Items = new Dictionary<ItemId, int>();

        public bool HasOpenWeaponSlot => Weapons.Count < MaxWeaponSlots;
        public bool HasOpenItemSlot => EquippedItems.Count < MaxItemSlots;
        public int TrikimboLevel => GetItemLevel(ItemId.GunsTrikimbo);
        public int GunsGoroLevel => GetItemLevel(ItemId.GunsGoro);
        public bool HasGunsGoro => GunsGoroLevel > 0;
        public bool HasGunsTrikimbo => TrikimboLevel > 0 && !HasGunsGoro;
        public float ExtraArmDamageMult => 1f + ExtraArmDamageBonus;

        public void Initialize(CharacterData character, GameDatabase db)
        {
            Character = character;
            Level = 1;
            CurrentXp = 0f;
            XpToNextLevel = 22f;
            Gold = 0;
            Kills = 0;
            MinibossKills = 0;
            ChestsOpened = 0;
            HackJobsForged = 0;
            ElapsedTime = 0f;

            MaxHp = character.baseMaxHp;
            CurrentHp = MaxHp;
            MoveSpeed = character.baseMoveSpeed;
            Armor = character.baseArmor;
            Thorns = 0f;
            DamageMult = 1f;
            AttackSpeedMult = 1f;
            SizeMult = 1f;
            KnockbackMult = 1f;
            CritChance = character.baseCritChance;
            CritDamage = 1.80f;
            PickupRadius = 4.6f;
            XpGainMult = 1f;
            GoldGainMult = 1f;
            Luck = 0f;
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

            Weapons.Clear();
            EquippedItems.Clear();
            Items.Clear();
            AddOrUpgradeWeapon(db.GetWeapon(character.startingWeapon), Rarity.Common);
        }

        /// <summary>
        /// Exact Guns Trikimbo 3rd-gut-arm target copy logic:
        /// - Copies Weapon 1 (Weapons[0]) while Weapon 1 is NOT evolved.
        /// - If Weapon 1 IS evolved and Weapon 2 (Weapons[1]) exists and is NOT evolved -> copies Weapon 2.
        /// - If BOTH weapons are evolved -> copies the evolution of Weapon 2 (Weapons[1]).
        /// - If only 1 weapon exists and is evolved -> copies Weapon 1.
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

        /// <summary>
        /// Checks if an equipped weapon meets its HackJob evolution requirements:
        /// Weapon level >= requiredWeaponLevel AND compatible Catalyst Item >= requiredItemLevel.
        /// </summary>
        public bool CanForgeHackJob(EquippedWeapon w)
        {
            if (w == null || w.IsHackJob) return false;
            return w.Level >= w.Data.requiredWeaponLevel && GetItemLevel(w.Data.catalystItem) >= w.Data.requiredItemLevel;
        }

        public List<EquippedWeapon> GetReadyHackJobs()
        {
            var ready = new List<EquippedWeapon>();
            for (int i = 0; i < Weapons.Count; i++)
                if (CanForgeHackJob(Weapons[i])) ready.Add(Weapons[i]);
            return ready;
        }

        /// <summary>
        /// Forges a Weapon HackJob: CONSUMES the catalyst item (freeing 1 item slot; stats already gained remain!)
        /// and resets the evolved HackJob weapon to Level 1 with strong evolved base power.
        /// </summary>
        public void ForgeHackJob(WeaponId id)
        {
            var w = GetEquippedWeapon(id);
            if (w == null || w.IsHackJob || !CanForgeHackJob(w)) return;

            ConsumeItem(w.Data.catalystItem);

            w.IsHackJob = true;
            w.Level = 1; // Starts at Lv.1 as a freshly forged HackJob weapon!
            w.DamageBonus = Mathf.Max(w.DamageBonus + 0.65f, 2.15f);
            w.CooldownMult = Mathf.Max(0.24f, w.CooldownMult * 0.72f);
            w.SizeBonus = Mathf.Max(w.SizeBonus + 0.25f, 1.35f);
            w.BonusProjectiles += 2;
            HackJobsForged++;
        }

        /// <summary>
        /// Checks if an Item + Item HackJob recipe can be forged (both base items meet their per-recipe required levels and result not yet equipped).
        /// </summary>
        public bool CanForgeItemHackJob(ItemHackJobRecipe recipe)
        {
            if (recipe == null) return false;
            if (HasItem(recipe.resultItem)) return false;
            return GetItemLevel(recipe.ingredientA) >= recipe.requiredItemALevel
                && GetItemLevel(recipe.ingredientB) >= recipe.requiredItemBLevel;
        }

        public List<ItemHackJobRecipe> GetReadyItemHackJobs(GameDatabase db)
        {
            var ready = new List<ItemHackJobRecipe>();
            if (db == null) return ready;
            for (int i = 0; i < db.ItemHackJobs.Count; i++)
                if (CanForgeItemHackJob(db.ItemHackJobs[i])) ready.Add(db.ItemHackJobs[i]);
            return ready;
        }

        /// <summary>
        /// Forges an Item + Item HackJob: CONSUMES BOTH base items (freeing 1 net item slot!)
        /// and equips the resulting HackJob Item at Level 1 with strong evolved power.
        /// </summary>
        public bool ForgeItemHackJob(ItemHackJobRecipe recipe, GameDatabase db)
        {
            if (db == null || !CanForgeItemHackJob(recipe)) return false;

            ConsumeItem(recipe.ingredientA);
            ConsumeItem(recipe.ingredientB);

            var resultData = db.GetItem(recipe.resultItem);
            if (resultData == null) return false;

            EquippedItems.Add(new EquippedItem(resultData, 1));
            Items[resultData.id] = 1;
            ApplyItemEffects(resultData.id, 1f, isInitialForge: true);
            HackJobsForged++;
            return true;
        }

        public float ComputeDamageMultiplier(bool isAirborne, bool isEliteOrBoss)
        {
            float mult = DamageMult;
            if (Character.id == CharacterId.SkaterTina) mult += SkaterMomentumSpeed * 0.05f;
            if (isAirborne && AirborneDamageBonus > 0f) mult += AirborneDamageBonus;
            if (isEliteOrBoss) mult *= EliteDamageMult;
            return mult;
        }

        public void ApplyLevelUpCharacterPassive()
        {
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
            }
        }

        public bool HasWeapon(WeaponId id) => GetEquippedWeapon(id) != null;

        public EquippedWeapon GetEquippedWeapon(WeaponId id)
        {
            for (int i = 0; i < Weapons.Count; i++)
                if (Weapons[i].Data.id == id) return Weapons[i];
            return null;
        }

        public void AddOrUpgradeWeapon(WeaponData data, Rarity rarity)
        {
            var existing = GetEquippedWeapon(data.id);
            if (existing == null)
            {
                if (Weapons.Count < MaxWeaponSlots) Weapons.Add(new EquippedWeapon(data));
                return;
            }

            float m = RarityColors.GetMultiplier(rarity);
            existing.Level++;
            existing.DamageBonus += 0.20f * m;
            existing.CooldownMult = Mathf.Max(0.24f, existing.CooldownMult * (1f - 0.055f * Mathf.Min(m, 2f)));
            existing.SizeBonus += 0.07f * m;
            if (rarity >= Rarity.Good || existing.Level % 2 == 0) existing.BonusProjectiles += 1;
            if (rarity >= Rarity.Nice && data.baseBounces > 0) existing.BonusBounces += 1;
        }

        public void ApplyTome(StatTomeId tome, Rarity rarity)
        {
            float m = RarityColors.GetMultiplier(rarity);
            switch (tome)
            {
                case StatTomeId.LeadTome:          DamageMult += 0.15f * m; break;
                case StatTomeId.TriggerFingerTome: AttackSpeedMult += 0.13f * m; break;
                case StatTomeId.QuantityTome:      BonusProjectiles += (rarity >= Rarity.Nice ? 2 : 1); break;
                case StatTomeId.CardioTome:        MoveSpeed += 0.80f * m; SlideBoost += 0.10f * m; break;
                case StatTomeId.ThiccTome:
                    float hpAdd = 24f * m;
                    MaxHp += hpAdd;
                    Armor = Mathf.Min(0.75f, Armor + 0.03f * m);
                    break;
                case StatTomeId.MagnetTome:        PickupRadius += 1.7f * m; XpGainMult += 0.14f * m; break;
                case StatTomeId.CritTome:          CritChance += 0.08f * m; CritDamage += 0.20f * m; break;
            }
        }

        public bool AddItem(ItemData item) => AddOrUpgradeItem(item, item != null ? item.rarity : Rarity.Common);

        public bool AddOrUpgradeItem(ItemData item, Rarity rarity)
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
            ApplyItemEffects(item.id, m, isInitialForge: false);
            return true;
        }

        private void ApplyItemEffects(ItemId id, float m, bool isInitialForge)
        {
            switch (id)
            {
                case ItemId.SilverSpraypaint:
                    MaxHp += 28f * m;
                    break;
                case ItemId.CarBattery:
                    AttackSpeedMult += 0.15f * m;
                    break;
                case ItemId.DuctTape:
                    SizeMult += 0.18f * m;
                    KnockbackMult += 0.16f * m;
                    break;
                case ItemId.BouncySneakers:
                    MoveSpeed += (Character != null ? Character.baseMoveSpeed : 10f) * 0.14f * m;
                    JumpBoost = Mathf.Clamp(JumpBoost + 0.10f * m, 0f, 0.45f);
                    FallDamageResist = Mathf.Clamp(FallDamageResist + 0.25f * m, 0f, 0.75f);
                    break;
                case ItemId.DoubleStackMag:
                    BonusProjectiles += (m >= 2.25f ? 2 : 1);
                    break;
                case ItemId.CrackedBinoculars:
                    CritChance += 0.10f * m;
                    CritDamage += 0.22f * m;
                    break;
                case ItemId.RustyCrowbar:
                    DamageMult += 0.15f * m;
                    EliteDamageMult += 0.25f * m;
                    break;
                case ItemId.LighterFluid:
                    PickupRadius += 1.4f * m;
                    DeepFryerProcChance = Mathf.Min(0.88f, DeepFryerProcChance + 0.14f * m);
                    break;
                case ItemId.EnergySlushie:
                    MoveSpeed += 1.05f * m;
                    SlideBoost += 0.16f * m;
                    break;
                case ItemId.CouponBook:
                    XpGainMult += 0.20f * m;
                    GoldGainMult += 0.20f * m;
                    break;
                case ItemId.VampireSmoothie:
                    AttackSpeedMult += 0.14f * m;
                    MoveSpeed += (Character != null ? Character.baseMoveSpeed : 10f) * 0.10f * m;
                    break;
                case ItemId.NitroCartWheels:
                    AirborneDamageBonus += 0.35f * m;
                    SlideBoost += 0.20f * m;
                    FallDamageResist = Mathf.Clamp(FallDamageResist + 0.30f * m, 0f, 0.75f);
                    break;
                case ItemId.GoldenBuffet:
                    BonusProjectiles += (m >= 2.25f ? 2 : 1);
                    DamageMult += 0.22f * m;
                    AttackSpeedMult += 0.18f * m;
                    break;
                case ItemId.VipMallPass:
                    Luck += 0.28f * m;
                    DamageMult += 0.14f * m;
                    MoveSpeed += 0.95f * m;
                    break;

                // --- 4 ITEM + ITEM HACKJOB EVOLVED ITEMS ---
                case ItemId.ChromeInfernoInhaler:
                    if (isInitialForge)
                    {
                        MaxHp += 60f;
                        DamageMult += 0.24f;
                        DeepFryerProcChance = Mathf.Min(0.92f, DeepFryerProcChance + 0.35f);
                    }
                    else
                    {
                        float hpGain = 36f * m;
                        MaxHp += hpGain;
                        DamageMult += 0.16f * m;
                        DeepFryerProcChance = Mathf.Min(0.95f, DeepFryerProcChance + 0.12f * m);
                    }
                    break;
                case ItemId.OverchargedTaserRig:
                    if (isInitialForge)
                    {
                        AttackSpeedMult += 0.28f;
                        SizeMult += 0.25f;
                        KnockbackMult += 0.20f;
                        MicrowaveChainChance = Mathf.Min(0.92f, MicrowaveChainChance + 0.45f);
                    }
                    else
                    {
                        AttackSpeedMult += 0.16f * m;
                        SizeMult += 0.14f * m;
                        KnockbackMult += 0.12f * m;
                        MicrowaveChainChance = Mathf.Min(0.95f, MicrowaveChainChance + 0.14f * m);
                    }
                    break;
                case ItemId.TurboHeelys:
                    if (isInitialForge)
                    {
                        ExtraJumps = Mathf.Max(ExtraJumps, 1);
                        MoveSpeed *= 1.25f;
                        AirborneDamageBonus += 0.35f;
                        SlideBoost += 0.25f;
                        FallDamageResist = Mathf.Clamp(FallDamageResist + 0.50f, 0f, 0.75f);
                        JumpBoost = Mathf.Clamp(JumpBoost + 0.12f, 0f, 0.45f);
                    }
                    else
                    {
                        ExtraJumps = Mathf.Max(ExtraJumps, 1);
                        MoveSpeed += 1.25f * m;
                        AirborneDamageBonus += 0.22f * m;
                        SlideBoost += 0.16f * m;
                        FallDamageResist = Mathf.Clamp(FallDamageResist + 0.12f * m, 0f, 0.75f);
                        JumpBoost = Mathf.Clamp(JumpBoost + 0.05f * m, 0f, 0.45f);
                    }
                    break;
                case ItemId.DuctTapeAimbotScope:
                    if (isInitialForge)
                    {
                        BonusProjectiles += 2;
                        CritChance += 0.22f;
                        CritDamage += 0.45f;
                    }
                    else
                    {
                        BonusProjectiles += (m >= 2.25f ? 2 : 1);
                        CritChance += 0.10f * m;
                        CritDamage += 0.24f * m;
                    }
                    break;
                case ItemId.GunsTrikimbo:
                    ExtraArmDamageBonus += 0.08f * m;
                    break;
                case ItemId.BrassKnuckles:
                    DamageMult += 0.12f * m;
                    KnockbackMult += 0.18f * m;
                    Thorns += 4f * m;
                    break;
                case ItemId.GunsGoro:
                    if (isInitialForge)
                    {
                        ExtraArmDamageBonus = Mathf.Max(ExtraArmDamageBonus, 0.10f);
                        DamageMult += 0.12f;
                        KnockbackMult += 0.18f;
                    }
                    else
                    {
                        ExtraArmDamageBonus += 0.10f * m;
                        DamageMult += 0.06f * m;
                    }
                    break;
            }
        }
    }
}
