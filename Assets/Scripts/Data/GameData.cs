using System;
using UnityEngine;

namespace LetThemEat.Data
{
    public enum Rarity
    {
        Common,
        Decent,
        Good,
        Nice,
        OhWow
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
        VipMallPass,
        GunsTrikimbo,       // 3rd gut arm copying weapon (crudely drawn MW2 Xbox 360 box!)
        BrassKnuckles,      // +12% Damage, +18% Knockback, +4 Thorns (pairs w/ Guns Trikimbo Lv.3+ -> Guns Goro!)

        // --- 5 Item + Item HackJob Evolved Items ---
        ChromeInfernoInhaler, // SilverSpraypaint + LighterFluid (Lv.2+)
        OverchargedTaserRig,  // CarBattery + DuctTape (Lv.2+)
        TurboHeelys,          // BouncySneakers + EnergySlushie (Lv.2+)
        DuctTapeAimbotScope,  // DoubleStackMag + CrackedBinoculars (Lv.2+)
        GunsGoro              // GunsTrikimbo (Lv.3+) + BrassKnuckles (Lv.3+) -> 4 Arms!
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
                case Rarity.Common: return new Color(0.945f, 0.961f, 0.976f); // White  #f1f5f9
                case Rarity.Decent: return new Color(0.290f, 0.871f, 0.502f); // Green  #4ade80
                case Rarity.Good:   return new Color(0.220f, 0.741f, 0.973f); // Blue   #38bdf8
                case Rarity.Nice:   return new Color(0.753f, 0.518f, 0.988f); // Purple #c084fc
                case Rarity.OhWow:  return new Color(0.984f, 0.573f, 0.235f); // Orange #fb923c
                default:            return new Color(0.945f, 0.961f, 0.976f);
            }
        }

        public static string GetLabel(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return "Common";
                case Rarity.Decent: return "Decent";
                case Rarity.Good:   return "Good";
                case Rarity.Nice:   return "Nice";
                case Rarity.OhWow:  return "Oh wow.";
                default:            return "Common";
            }
        }

        public static float GetMultiplier(Rarity r)
        {
            switch (r)
            {
                case Rarity.Common: return 1.0f;
                case Rarity.Decent: return 1.35f;
                case Rarity.Good:   return 1.75f;
                case Rarity.Nice:   return 2.25f;
                case Rarity.OhWow:  return 3.0f;
                default:            return 1.0f;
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
        public bool isHackJobItem;
    }

    [Serializable]
    public class ItemHackJobRecipe
    {
        public ItemId ingredientA;
        public ItemId ingredientB;
        public ItemId resultItem;
        public int requiredItemALevel = 2;
        public int requiredItemBLevel = 2;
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
