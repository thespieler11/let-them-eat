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
        public int ExtraJumps = 1;
        public float DeepFryerProcChance = 0f;
        public float MicrowaveChainChance = 0f;
        public int VampireHealPerKills = 0;
        public int VampireKillCounter = 0;
        public float SkaterMomentumSpeed = 0f;

        public const int MaxWeaponSlots = 4;
        public readonly List<EquippedWeapon> Weapons = new List<EquippedWeapon>();
        public readonly Dictionary<ItemId, int> Items = new Dictionary<ItemId, int>();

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
            DeepFryerProcChance = 0f;
            MicrowaveChainChance = 0f;
            VampireHealPerKills = 0;
            VampireKillCounter = 0;
            SkaterMomentumSpeed = 0f;

            Weapons.Clear();
            Items.Clear();
            AddOrUpgradeWeapon(db.GetWeapon(character.startingWeapon), Rarity.Common);
        }

        public float EffectiveMoveSpeed => MoveSpeed + SkaterMomentumSpeed;

        public int GetItemLevel(ItemId id) => Items.TryGetValue(id, out int lv) ? lv : 0;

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

        public void ForgeHackJob(WeaponId id)
        {
            var w = GetEquippedWeapon(id);
            if (w == null || w.IsHackJob) return;
            w.IsHackJob = true;
            w.Level++;
            w.DamageBonus += 0.65f;
            w.CooldownMult *= 0.72f;
            w.SizeBonus += 0.25f;
            w.BonusProjectiles += 2;
            HackJobsForged++;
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
            if (rarity >= Rarity.Rare || existing.Level % 2 == 0) existing.BonusProjectiles += 1;
            if (rarity >= Rarity.Epic && data.baseBounces > 0) existing.BonusBounces += 1;
        }

        public void ApplyTome(StatTomeId tome, Rarity rarity)
        {
            float m = RarityColors.GetMultiplier(rarity);
            switch (tome)
            {
                case StatTomeId.LeadTome:          DamageMult += 0.15f * m; break;
                case StatTomeId.TriggerFingerTome: AttackSpeedMult += 0.13f * m; break;
                case StatTomeId.QuantityTome:      BonusProjectiles += (rarity >= Rarity.Epic ? 2 : 1); break;
                case StatTomeId.CardioTome:        MoveSpeed += 0.80f * m; SlideBoost += 0.10f * m; break;
                case StatTomeId.ThiccTome:
                    float hpAdd = 24f * m;
                    MaxHp += hpAdd;
                    CurrentHp = Mathf.Min(MaxHp, CurrentHp + hpAdd + 15f);
                    Armor = Mathf.Min(0.75f, Armor + 0.03f * m);
                    break;
                case StatTomeId.MagnetTome:        PickupRadius += 1.7f * m; XpGainMult += 0.14f * m; break;
                case StatTomeId.CritTome:          CritChance += 0.08f * m; CritDamage += 0.20f * m; break;
            }
        }

        public void AddItem(ItemData item)
        {
            if (Items.ContainsKey(item.id)) Items[item.id]++;
            else Items[item.id] = 1;

            switch (item.id)
            {
                case ItemId.SilverSpraypaint:
                    MaxHp += 28f;
                    CurrentHp = Mathf.Min(MaxHp, CurrentHp + 35f);
                    break;
                case ItemId.CarBattery:
                    AttackSpeedMult += 0.15f;
                    break;
                case ItemId.DuctTape:
                    SizeMult += 0.22f;
                    KnockbackMult += 0.18f;
                    break;
                case ItemId.BouncySneakers:
                    ExtraJumps += 1;
                    MoveSpeed *= 1.10f;
                    break;
                case ItemId.DoubleStackMag:
                    BonusProjectiles += 1;
                    break;
                case ItemId.CrackedBinoculars:
                    CritChance += 0.14f;
                    CritDamage += 0.25f;
                    break;
                case ItemId.RustyCrowbar:
                    DamageMult += 0.18f;
                    EliteDamageMult += 0.30f;
                    break;
                case ItemId.LighterFluid:
                    PickupRadius *= 1.35f;
                    DeepFryerProcChance = Mathf.Min(0.85f, DeepFryerProcChance + 0.18f);
                    break;
                case ItemId.EnergySlushie:
                    MoveSpeed *= 1.12f;
                    SlideBoost += 0.18f;
                    break;
                case ItemId.CouponBook:
                    XpGainMult += 0.22f;
                    GoldGainMult += 0.22f;
                    break;
                case ItemId.VampireSmoothie:
                    VampireHealPerKills += 2;
                    break;
                case ItemId.NitroCartWheels:
                    AirborneDamageBonus += 0.35f;
                    ExtraJumps += 1;
                    break;
                case ItemId.GoldenBuffet:
                    BonusProjectiles += 2;
                    DamageMult += 0.28f;
                    AttackSpeedMult += 0.22f;
                    break;
                case ItemId.VipMallPass:
                    Luck += 0.35f;
                    DamageMult += 0.15f;
                    MoveSpeed *= 1.12f;
                    break;
            }
        }
    }
}
