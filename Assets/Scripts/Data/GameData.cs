using System;
using UnityEngine;

namespace LetThemEat.Data
{
    public enum Rarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }

    public enum WeaponId
    {
        PumpShotgun,
        SixShooter,
        ShockBaton,
        HardwareHatchet,
        SubmachineGun,
        HuntingRifle,
        NailGun,
        MolotovCocktail
    }

    public enum CharacterId
    {
        ChefBuck,
        SargeantSlaw,
        VexSixShooter,
        SkaterTina
    }

    public enum ItemId
    {
        // --- 8 HackJob Catalyst Items (1 paired with each Grounded Weapon!) ---
        SilverSpraypaint,   // + Pump Shotgun     -> Dragon's Breath Shotgun (HP boost; spray can + brown paper bag!)
        CarBattery,         // + Six-Shooter      -> Volt-Fanner Rail Revolver (Attack Speed)
        DuctTape,           // + Shock Baton      -> Tesla Riot Pole (Area / Size & Knockback)
        BouncySneakers,     // + Hardware Hatchet -> Chainsaw Boomerang (Extra Jump & Move Speed)
        DoubleStackMag,     // + 9mm SMG          -> Twin-Taped Bullet Hose (+1 Projectile Count)
        CrackedBinoculars,  // + Hunting Rifle    -> Anti-Materiel Mall Cannon (Crit Chance & Crit Damage)
        RustyCrowbar,       // + Framing Nail Gun -> Rebar Gatling Nailer (Damage & Elite/Boss Damage)
        LighterFluid,       // + Molotov Cocktail -> Napalm Super-Soaker (Pickup Radius & Burn Blast Proc)

        // --- Utility & Cheeky Mall Bonus Items ---
        EnergySlushie,
        CouponBook,
        VampireSmoothie,
        NitroCartWheels,
        GoldenBuffet,
        VipMallPass
    }

    public enum StatTomeId
    {
        LeadTome,
        TriggerFingerTome,
        QuantityTome,
        CardioTome,
        ThiccTome,
        MagnetTome,
        CritTome
    }

    public static class RarityColors
    {
        public static Color GetColor(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common:    return new Color(0.56f, 0.85f, 0.45f);
                case Rarity.Uncommon:  return new Color(0.32f, 0.72f, 1.00f);
                case Rarity.Rare:      return new Color(0.68f, 0.42f, 1.00f);
                case Rarity.Epic:      return new Color(1.00f, 0.34f, 0.56f);
                case Rarity.Legendary: return new Color(1.00f, 0.80f, 0.18f);
                default:               return Color.white;
            }
        }

        public static float GetMultiplier(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common:    return 1.0f;
                case Rarity.Uncommon:  return 1.35f;
                case Rarity.Rare:      return 1.75f;
                case Rarity.Epic:      return 2.25f;
                case Rarity.Legendary: return 3.0f;
                default:               return 1.0f;
            }
        }
    }

    [CreateAssetMenu(menuName = "LetThemEat/Character Data")]
    public class CharacterData : ScriptableObject
    {
        public CharacterId id;
        public string displayName;
        public string title;
        [TextArea] public string cheekyBio;
        public WeaponId startingWeapon;
        public string uniqueBuffName;
        [TextArea] public string uniqueBuffDescription;
        public Color primaryColor = Color.white;
        public Color accentColor = Color.yellow;
        public float baseMaxHp = 120f;
        public float baseMoveSpeed = 10.5f;
        public float baseArmor = 0f;
        public int baseExtraJumps = 1;
        public float baseCritChance = 0.08f;
    }

    [CreateAssetMenu(menuName = "LetThemEat/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        public WeaponId id;
        public string displayName;
        [TextArea] public string description;
        public Color tintColor = Color.yellow;
        public float baseDamage = 18f;
        public float baseCooldown = 0.85f;
        public float baseRange = 16f;
        public float baseProjectileSpeed = 30f;
        public float baseSize = 1f;
        public float baseKnockback = 5f;
        public int baseProjectiles = 1;
        public int baseBounces = 0;
        public int basePierce = 0;
        public bool isAura;
        public bool isBoomerang;
        public bool isMolotov;

        [Header("HackJob Evolution (Survivor.io Style)")]
        public ItemId catalystItem;
        public int requiredWeaponLevel = 3;
        public int requiredItemLevel = 1;
        public string hackJobName;
        [TextArea] public string hackJobDescription;
        public Color hackJobColor = new Color(1f, 0.42f, 0.12f);
    }

    [CreateAssetMenu(menuName = "LetThemEat/Item Data")]
    public class ItemData : ScriptableObject
    {
        public ItemId id;
        public string displayName;
        [TextArea] public string description;
        public Rarity rarity;
        public Color iconColor = Color.white;
        public bool isHackJobCatalyst;
        public WeaponId pairsWithWeapon;
    }

    [Serializable]
    public class StatTomeData
    {
        public StatTomeId id;
        public string displayName;
        public string description;
        public Color color;
    }
}
