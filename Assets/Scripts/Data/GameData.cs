using System;
using System.Collections.Generic;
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
        Shotgun,
        Pistol,
        BrassKnuckles,
        Sniper,
        AR,
        SMG,
        GrenadeLauncher,
        FlameThrower,
        ChastityBelt
    }

    public enum WeaponBehaviorKind
    {
        Shotgun,
        Pistol,
        MeleeArc,
        Sniper,
        AutoRifle,
        Smg,
        GrenadeLauncher,
        FlameCone,
        DefensiveAura
    }

    public enum CharacterId
    {
        ChefBuck,
        SargeantSlaw,
        VexSixShooter,
        SkaterTina,
        OfficerPaul,
        JanitorLou,
        NyxGoth,
        BoomerBob
    }

    public enum ItemId
    {
        // --- 9 HackJob Catalyst Items (1 paired with each Weapon!) ---
        SilverSpraypaint,   // + Shotgun          -> Dragon's Breath Shotgun (weapon)
        Gunpowder,          // + Pistol           -> Pistol +PP (weapon)
        ExtraFinger,        // + Sniper           -> Double Barrel Barrette (weapon)
        RedHat,             // + AR               -> GOD'S GIFT (ITEM)
        Bong,               // + SMG              -> HUNKY SUIT (ITEM)
        BlackwaterContract, // + Grenade Launcher -> Metal of Honor (weapon)
        Vacuum,             // + Flame Thrower    -> Horde Hoover (weapon)
        BedBugs,            // + Chastity Belt    -> NanoTech (ITEM)
        GunsTrikimbo,       // + Brass Knuckles   -> Guns Goro (ITEM) (3rd gut arm; MW2 Xbox 360 box!)

        // --- 6 Non-HackJob Utility Items ---
        EnergySlushie,
        CouponBook,
        BerryBlastSmoothie,
        NitroCartWheels,
        GoldenBuffet,
        VipMallPass,

        // --- 4 Weapon + Catalyst -> ITEM HackJob Results ---
        HunkySuit,          // SMG + Bong
        NanoTech,           // Chastity Belt + Bed Bugs
        GodsGift,           // AR + Red Hat
        GunsGoro            // Brass Knuckles (weapon Lv5+) + Guns Trikimbo (item Lv4+)
    }

    public enum HackJobResultKind
    {
        Weapon,
        Item
    }

    public enum PickupId
    {
        SnackCrumbs,
        SneakerLace,
        LuckyPenny,
        RubberBand,
        MallMapScrap,
        BandAidBox,
        ShinyButton,
        GumWad,
        TinyOrbitingFork,
        PartyPopper,
        MiniMouseTrap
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
        public int baseExtraJumps = 0;
        public float baseCritChance = 0.08f;
        public float baseCritDamage = 1.80f;
        public bool starterUnlocked = true;
        public int unlockCostBucks = 0;
        public string unlockChallengeId = "";
        public string unlockRequirementText = "";
        public string modelResourcePath = "";
        public string modelTexturePath = "";
        public string portraitResourcePath = "";
    }

    [CreateAssetMenu(menuName = "LetThemEat/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        public WeaponId id;
        public WeaponBehaviorKind behavior;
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
        public float spreadAngle = 0f;
        public float explosionRadius = 0f;
        public float burnDps = 0f;
        public float burnDuration = 0f;
        public float pullStrength = 0f;
        public int starBurstCount = 0;
        public bool isAura;

        [Header("HackJob Evolution (Weapon + Catalyst)")]
        public ItemId catalystItem;
        public int requiredWeaponLevel = 5;
        public int requiredItemLevel = 3;
        public HackJobResultKind hackJobResultKind = HackJobResultKind.Weapon;
        public ItemId hackJobResultItem;
        public string hackJobName;
        [TextArea] public string hackJobDescription;
        public Color hackJobColor = new Color(1f, 0.42f, 0.12f);

        [Header("Weapon HackJob Tunables")]
        public float hackJobDamageMult = 1.35f;
        public float hackJobCooldownMult = 0.82f;
        public float hackJobProjectileSpeedMult = 1.0f;
        public float hackJobRangeMult = 1.15f;
        public int hackJobPierce = 0;
        public float hackJobSpreadAngle = 0f;
        public float hackJobExplosionRadius = 0f;
        public float hackJobBurnDps = 0f;
        public float hackJobBurnDuration = 0f;
        public float hackJobPullStrength = 0f;
        public int hackJobStarBurstCount = 0;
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

        // Data-driven effect tunables
        public float primaryValue;
        public float secondaryValue;
        public float tertiaryValue;
    }

    [Serializable]
    public class HackJobRecipe
    {
        public WeaponId weaponId;
        public ItemId catalystItemId;
        public int requiredWeaponLevel = 5;
        public int requiredCatalystLevel = 3;
        public HackJobResultKind resultKind = HackJobResultKind.Weapon;
        public ItemId resultItemId;
        public string resultName;
        public string resultDescription;
        public Color resultColor = new Color(1f, 0.42f, 0.12f);
    }

    [Serializable]
    public class PickupData
    {
        public PickupId id;
        public string displayName;
        public string shortEffect;
        public string description;
        public Color iconColor = Color.white;
        public float baseValue;
        public float secondaryValue;
        public float tertiaryValue;
        public bool isPassiveEffect;
        public float dropWeight = 1f;
    }

    [Serializable]
    public class StatTomeData
    {
        public StatTomeId id;
        public string displayName;
        public string description;
        public Color color;
    }

    [Serializable]
    public class SegwayConfig
    {
        public float batteryMax = 100f;
        public float drainPerSecMoving = 2.0f;
        public float drainPerSecIdle = 0.2f;
        public float speedMultiplier = 2.0f;
        public float accel = 9.0f;
        public float coastDecel = 5.5f;
        public float brakeDecel = 14.0f;
        public float reverseMaxSpeedMult = 0.55f;
        public float turnRateLowSpeed = 2.15f;
        public float turnRateHighSpeed = 0.68f;
        public float lateralGrip = 6.5f;
        public float turnSmoothAccel = 9.0f;
        public float leanMaxPitchDeg = 14f;
        public float leanMaxRollDeg = 11f;
        public float mountRange = 2.2f;
        public float labelRange = 6.0f;
        public float rammingDamage = 18f;
        public float rammingKnockback = 19f;
        public float rammingMinSpeed = 7.0f;
        public float rammingRadius = 1.25f;
        public float rammingPerZombieCooldown = 0.55f;
        public float lowBatteryThreshold = 15f;
        public float lowBatteryBeepInterval = 1.6f;
        public float chestSegwayChance = 0.04f;
        public float spawnBatteryMin = 70f;
        public float spawnBatteryMax = 100f;
        public float platformHeightOffset = 0.34f;
        public float movingSpeedThreshold = 0.45f;
    }

    /// <summary>
    /// Control styles per spec 013 (NO-AMMO invariant: all weapons have unlimited ammo, fire-rate/cooldown only).
    /// </summary>
    public enum AimControlMode
    {
        Auto = 0,
        Manual = 1
    }

    [Serializable]
    public class ControlConfig
    {
        public AimControlMode defaultAimMode = AimControlMode.Auto;
        public bool defaultManualAutoFire = false;
        public bool mouseSteerOnly = true;
        public bool hasCrosshair = false;
        public bool autoFireCone = true;
        public float autoConeHalfAngleDeg = 90f;
        public bool autoSpreadTargets = true;
        public float triggerThreshold = 0.3f;
        public float aimDeadzone = 0.25f;
        public bool showAutoCone = false;
        public float facingTurnSmooth = 16f;
        public float autoConeVisualRadius = 9.5f;
        public float mouseYawSensitivity = 2.4f;
        public float mousePitchSensitivity = 1.6f;
        public float pitchMinDeg = 20f;
        public float pitchMaxDeg = 42f;
        public float defaultPitchDeg = 30f;
    }

    public struct FakeGamepadState
    {
        public Vector2 LeftStick;
        public Vector2 RightStick;
        public float RightTrigger;
        public bool ButtonA;       // Hop
        public bool ButtonB;       // Slide
        public bool ButtonX;       // Interact [F]
        public bool ButtonY;       // Toggle Manual Auto-Fire
        public bool ButtonBack;    // Toggle Auto/Manual
        public bool ButtonStart;   // Pause
        public bool LeftBumper;    // Rotate Camera Left
        public bool RightBumper;   // Rotate Camera Right
    }

    public struct ControlsDebugState
    {
        public AimControlMode AimMode;
        public string AimModeName;
        public bool ManualAutoFire;
        public Vector3 Facing;
        public Vector3 Aim;
        public bool Firing;
        public int[] AutoTargetIds;
    }

    /// <summary>
    /// Mega-Scale sprawling 2-story Mall scale configuration (Spec 024: wider 13u 2F, 12.5u rotunda rings, 50u mezOuter & 13u grand staircases w/ landings).
    /// </summary>
    [Serializable]
    public class MallScaleConfig
    {
        public float halfExtent = 250f;
        public float corridorLength = 224f;
        public float floor2Y = 14.5f;
        public float wellHalf = 25.0f;
        public float mezOuter = 50.0f;
        public float wingHalfW = 17.0f;
        public float walkway2FWidth = 13.0f;
        public float rotunda2FBalconyWidth = 12.5f;
        public float staircaseWidth = 13.0f;
        public bool staircaseHasLandings = true;
        public float exteriorDoorSpan = 34.0f;
        public float navGridCellSize = 4.5f;
        public float fallDamageMinDrop = 3.2f;
        public float fallDamageCap = 30f;
        public float roofHeight = 28.0f;
    }

    public enum MallLayoutType
    {
        LongSpine = 0,
        HMall = 1,
        AsymCross = 2
    }

    public enum StoreShapeType
    {
        LShape = 0,
        RecessedEntry = 1,
        WideFlagship = 2,
        DeepAisle = 3
    }

    /// <summary>
    /// 4 distinct procedural Anchor Megastore themes showcased across every mall layout (Spec 033 / T-036).
    /// </summary>
    public enum AnchorTheme
    {
        SearsMegastore = 0,
        LawnAndGarden = 1,
        RetroElectronics = 2,
        SportingLodge = 3
    }

    public static class AnchorThemeNames
    {
        public static string GetCode(AnchorTheme theme)
        {
            switch (theme)
            {
                case AnchorTheme.LawnAndGarden:    return "ANCHOR_GARDEN";
                case AnchorTheme.RetroElectronics: return "ANCHOR_ELECTRONICS";
                case AnchorTheme.SportingLodge:    return "ANCHOR_SPORTING";
                default:                           return "ANCHOR_SEARS";
            }
        }

        public static string GetDisplayName(AnchorTheme theme)
        {
            switch (theme)
            {
                case AnchorTheme.LawnAndGarden:    return "LAWN & GARDEN MEGA-CENTER";
                case AnchorTheme.RetroElectronics: return "MEGA-BYTES ELECTRONICS";
                case AnchorTheme.SportingLodge:    return "APEX OUTDOOR LODGE";
                default:                           return "SEARS-ISH MEGASTORE";
            }
        }
    }

    [Serializable]
    public struct StoreShapeCounts
    {
        public int LShape;
        public int RecessedEntry;
        public int WideFlagship;
        public int DeepAisle;

        public int Total => LShape + RecessedEntry + WideFlagship + DeepAisle;
    }

    public static class MallLayoutNames
    {
        public static string GetName(MallLayoutType layout)
        {
            switch (layout)
            {
                case MallLayoutType.LongSpine: return "LONG_SPINE";
                case MallLayoutType.HMall:     return "H_MALL";
                case MallLayoutType.AsymCross: return "ASYM_CROSS";
                default:                       return "LONG_SPINE";
            }
        }

        public static bool TryParse(string name, out MallLayoutType layout)
        {
            layout = MallLayoutType.LongSpine;
            if (string.IsNullOrEmpty(name)) return false;
            string norm = name.Trim().ToUpperInvariant().Replace("-", "_").Replace(" ", "_");
            if (norm == "LONG_SPINE" || norm == "LONGSPINE")
            {
                layout = MallLayoutType.LongSpine;
                return true;
            }
            if (norm == "H_MALL" || norm == "HMALL")
            {
                layout = MallLayoutType.HMall;
                return true;
            }
            if (norm == "ASYM_CROSS" || norm == "ASYMCROSS" || norm == "CROSS")
            {
                layout = MallLayoutType.AsymCross;
                return true;
            }
            return false;
        }
    }

    /// <summary>
    /// Clean 3rd-Person Mouse-Steer Camera configuration (Spec 023).
    /// Mouse X turns BOTH player facing AND camera yaw locked behind the player (CameraYaw == FacingYaw,
    /// zero deadzone lag, zero wobble). Mouse Y gently tilts pitch inside 20..42 deg (default 30 deg).
    /// Floor 1 stays rock-steady below Floor2Y = 14.5 (camY = 10.2, dist = 16.5, forward look-ahead = 2.0u).
    /// </summary>
    [Serializable]
    public class CameraConfig
    {
        // Floor 1 unified rock-steady framing (comfortably below Floor2Y = 14.5 everywhere!)
        public float under2FMaxHeightOffset = 2.2f;
        public float under2FTargetY = 10.2f;
        public float under2FPitchDeg = 30f;
        public float under2FDist = 16.5f;

        // Open Grand Court atrium (matches Floor 1 rock-steady height -> ZERO vertical bobbing!)
        public float atriumTargetY = 10.2f;
        public float atriumPitchDeg = 30f;
        public float atriumDist = 16.5f;

        // Floor 2 mezzanine elevated view (smoothly rises by Floor2Y only on escalators/2F)
        public float floor2HeightAboveDeck = 10.2f;
        public float floor2PitchDeg = 30f;
        public float floor2Dist = 16.5f;
        public float floor2PlayerThresholdOffset = 1.5f;

        // Mouse-steer pitch window (Spec 023: 20..42 deg, default 30 deg)
        public float pitchMinDeg = 20f;
        public float pitchMaxDeg = 42f;
        public float defaultPitchDeg = 30f;

        // Direct Mouse-Steer locked behind player (CameraYaw == FacingYaw, zero deadzone lag!)
        public bool cameraFollowLook = true;
        public bool cameraFollowFacing = true;
        public float lookFollowSpeed = 12.0f;
        public float lookFollowMaxRadPerSec = 12.0f;
        public float lookFollowDeadzoneDeg = 0f;
        public float facingFollowSpeed = 12.0f;
        public float backpedalDotThreshold = -1.0f;
        public float manualOverrideHoldSec = 0f;
        public float facingMoveMinMag = 0.15f;

        // Clean forward look-ahead down the mall corridor (~2.0u)
        public float aimLookAheadMax = 2.0f;
        public float aimLookDamp = 8.0f;

        // Calm, responsive exponential damping
        public float posSmoothRate = 10.0f;
        public float heightSmoothRate = 4.2f;
        public float pitchSmoothRate = 8.0f;
        public float distSmoothRate = 4.2f;
        public float velocityLeadMax = 0.35f;
        public float velocityLeadScale = 0.03f;
        public float velocityLeadSmooth = 4.0f;
        public float segwayZoomOutDist = 2.0f;
        public float wallPullbackMargin = 0.85f;
        public float minPullbackDist = 4.5f;
    }

    /// <summary>
    /// 10-Minute Pacing Curve, Swarmy Flanking AI, Non-Linear XP Coin Taper & 10:00 Overtime Masterminds (spec 020).
    /// </summary>
    [Serializable]
    public class PacingConfig
    {
        public float targetRunDurationSec = 600f;
        public float hpMultStart = 1.0f;
        public float hpMultAt600 = 2.4f;
        public float overtimeHpPerMin = 0.22f;

        public float speedMultStart = 0.80f;
        public float speedMultAt600 = 1.55f;
        public float speedMultCap = 1.65f;

        public float xpDropChanceStart = 0.85f;
        public float xpDropChanceMid = 0.48f;
        public float xpDropChanceAt600 = 0.22f;
        public float xpDropChanceMin = 0.18f;

        public float flankAngleMaxRad = 0.85f;
        public float flankMinDist = 4.5f;
        public float flankDriftSpeed = 0.55f;
        public float separationRadius = 1.70f;
        public float separationStrength = 10.5f;

        public float mastermindAuraRadius = 18.0f;
        public float mastermindAuraSpeedBonus = 0.45f;
        public float mastermindAuraArmor = 0.35f;
        public float[] overtimeSpawnIntervals = new float[] { 45f, 35f, 25f, 18f };

        public float ComputeHpMult(float elapsedSec)
        {
            float t = Mathf.Clamp01(elapsedSec / Mathf.Max(1f, targetRunDurationSec));
            float baseMult = Mathf.Lerp(hpMultStart, hpMultAt600, Mathf.Pow(t, 1.15f));
            if (elapsedSec > targetRunDurationSec)
            {
                float overtimeMins = (elapsedSec - targetRunDurationSec) / 60f;
                baseMult += overtimeMins * overtimeHpPerMin;
            }
            return baseMult;
        }

        public float ComputeSpeedMult(float elapsedSec)
        {
            float t = Mathf.Clamp01(elapsedSec / Mathf.Max(1f, targetRunDurationSec));
            float mult = Mathf.Lerp(speedMultStart, speedMultAt600, t);
            if (elapsedSec > targetRunDurationSec)
            {
                float otFrac = Mathf.Clamp01((elapsedSec - targetRunDurationSec) / 180f);
                mult = Mathf.Lerp(speedMultAt600, speedMultCap, otFrac);
            }
            return Mathf.Clamp(mult, speedMultStart, speedMultCap);
        }

        public float ComputeXpDropChance(float elapsedSec, int activeHordeCount = 0)
        {
            float halfDur = targetRunDurationSec * 0.5f;
            float chance;
            if (elapsedSec <= halfDur)
            {
                float t = Mathf.Clamp01(elapsedSec / Mathf.Max(1f, halfDur));
                chance = Mathf.Lerp(xpDropChanceStart, xpDropChanceMid, t);
            }
            else
            {
                float t = Mathf.Clamp01((elapsedSec - halfDur) / Mathf.Max(1f, halfDur));
                chance = Mathf.Lerp(xpDropChanceMid, xpDropChanceAt600, t);
            }
            if (activeHordeCount > 240)
            {
                float hordeExcess = Mathf.Clamp01((activeHordeCount - 240f) / 600f);
                chance -= hordeExcess * 0.04f;
            }
            return Mathf.Clamp(chance, xpDropChanceMin, 1.0f);
        }
    }

    public struct PacingDebugState
    {
        public float ElapsedSec;
        public bool Overtime;
        public float XpDropChance;
        public float SpeedMult;
        public float HpMult;
        public int MastermindCount;
        public int BuffedZombieCount;
    }

    /// <summary>
    /// George A. Romero (Dawn of the Dead) slow shambling zombie speeds, gait & horde pressure (spec 014).
    /// NO fast sprinters: all zombies shamble/lurch relentlessly slower than a walking survivor.
    /// </summary>
    [Serializable]
    public class RomeroZombieConfig
    {
        public float shamblerSpeedMin = 1.8f;
        public float shamblerSpeedMax = 2.3f;
        public float lurcherSpeedMin = 2.5f;
        public float lurcherSpeedMax = 3.1f;
        public float bruteSpeedMin = 1.4f;
        public float bruteSpeedMax = 1.8f;
        public float smallSpeedMin = 2.2f;
        public float smallSpeedMax = 2.7f;
        public float minibossSpeedMin = 1.9f;
        public float minibossSpeedMax = 2.6f;

        public float hordeCapMultiplier = 1.25f;
        public float spawnRateMultiplier = 1.25f;
        public float zoneSpawnRadiusMin = 26f;
        public float zoneSpawnRadiusMax = 52f;

        public float shamblingSwayDeg = 16f;
        public float shamblingForwardLeanDeg = 14f;
        public float shamblingDragBob = 0.10f;
        public float shamblingFreqScale = 1.65f;
    }

    public enum RotundaType
    {
        ShopRotunda = 0,
        FoodCourtRotunda = 1
    }

    public enum PhysicsPropKind
    {
        Table = 0,
        Chair = 1,
        TrashCan = 2,
        WetFloorCone = 3,
        CardboardStandee = 4,
        SodaCan = 5,
        GlassDisplayCase = 6,
        PottedFern = 7,
        VendingMachine = 8
    }

    public struct RotundaDebugInfo
    {
        public RotundaType Type;
        public string TypeName;
        public float X;
        public float Z;
        public float Radius;
    }

    public struct PhysicsPropDebugInfo
    {
        public int Id;
        public string Kind;
        public float X;
        public float Y;
        public float Z;
        public float Vx;
        public float Vy;
        public float Vz;
        public bool Flipped;
    }

    public struct MallDimensionsDebugState
    {
        public float HalfExtent;
        public float Floor2Y;
        public float WellHalf;
        public float MezOuter;
        public float WingHalfW;
        public int ExteriorDoorCount;
        public float ExteriorDoorSpan;
        public MallLayoutType LayoutType;
        public string LayoutTypeName;
        public StoreShapeCounts StoreShapeCounts;
        public int BathroomCount;
        public int RotundaCount;
        public RotundaDebugInfo[] Rotundas;
        public int PhysicsPropCount;
        public int Floor2WalkwayCount;
    }

    public struct ExteriorDoorDebugInfo
    {
        public int Index;
        public string DoorName;
        public Vector3 DoorCenter;
        public Vector3 InwardNormal;
        public float DoorWidth;
        public bool IsOpen;
        public float PlayerThresholdLimit;
        public bool PlayerBlockedFromExit;
    }

    public struct XpCoinDebugState
    {
        public int ActiveCount;
        public int TotalSpawned;
        public int TotalCollected;
        public Vector3[] SamplePositions;
    }

    public struct BloodDecalsDebugState
    {
        public int ActiveCount;
        public int TotalSpawned;
        public int MaxPoolSize;
        public bool Persistent;
        public float MaxRadius;
        public int SpreadingCount;
        public int FootprintCount;
        public Vector3[] SamplePositions;
    }

    public struct CameraDebugState
    {
        public Vector3 Pos;
        public float Pitch;
        public float Dist;
        public float CamYaw;
        public float FacingYaw;
        public bool FollowingFacing;
        public bool UnderFloor2;
        public Vector3 AimLookAhead;
        public int OccludedEscalators;
        public int OccludedDeckPieces;
        public int OccludedStores;
        public string[] OccludedStoreIds;
    }

    public struct ZombieSpeedsDebugState
    {
        public float[] SampleSpeeds;
        public float MinActiveSpeed;
        public float MaxActiveSpeed;
        public float AvgActiveSpeed;
        public int ActiveCount;
        public RomeroZombieConfig Config;
    }

    /// <summary>
    /// 8 permanent Security Room Storefront Rental upgrade nodes (Lv. 0-5, Spec 025 RC v1.0).
    /// </summary>
    public enum StorefrontId
    {
        ShoeShop = 0,
        VitaminShop = 1,
        MallGym = 2,
        Pharmacy = 3,
        Arcade = 4,
        PawnShop = 5,
        MallOffice = 6,
        SecurityDesk = 7
    }

    public enum CameraDistancePreset
    {
        Tight = 0,
        Normal = 1,
        Wide = 2
    }

    [Serializable]
    public class StorefrontUpgradeData
    {
        public StorefrontId id;
        public string key;
        public string displayName;
        public string perkShort;
        public string perkDescription;
        public Color accentColor = Color.yellow;
        public int maxLevel = 5;
        public int baseCost = 50;
        public int costStep = 45;
        public float perkPerLevel = 0.03f;

        public int GetCostForNextLevel(int currentLevel)
        {
            if (currentLevel >= maxLevel) return 0;
            return baseCost + currentLevel * costStep + currentLevel * currentLevel * 10;
        }
    }

    [Serializable]
    public class ShiftChallengeData
    {
        public string id;
        public string title;
        public string description;
        public int targetCount = 1;
        public int rewardBucks = 100;
        public bool hasCharacterUnlock = false;
        public CharacterId unlocksCharacter = CharacterId.ChefBuck;
    }

    public struct LobbyDebugState
    {
        public bool InLobby;
        public int MallBucks;
        public Dictionary<string, int> StorefrontLevels;
        public string[] CodexHackJobs;
        public int CodexUnlockedCount;
        public int CodexTotalCount;
        public bool UsingCC0Models;
        public int PortraitCount;
        public int TotalLifetimeKills;
        public string[] CompletedChallenges;
        public int ShiftTier;
        public int MaxUnlockedShiftTier;
        public bool DailyShiftActive;
        public int UnlockedSurvivorCount;
        public int MasteredWeaponCount;
    }

    public struct RCStateDebugState
    {
        public string Version;
        public int SurvivorCount;
        public string[] UnlockedSurvivors;
        public int StorefrontCount;
        public int ChallengeCount;
        public int RerollsLeft;
        public int BanishesLeft;
        public int ShiftTier;
        public int MaxUnlockedShiftTier;
        public bool DailyShiftActive;
        public string DailyShiftDate;
        public bool MusicEnabled;
        public bool SfxEnabled;
        public float MouseSens;
        public string CameraDistance;
        public int MasteredWeaponCount;
    }

    /// <summary>
    /// 4 Distinct Mall Biomes / Stages (Spec 021):
    /// Stage 1: Classic 90s Mall (Willamette Plaza)
    /// Stage 2: Black Friday Night Mall
    /// Stage 3: Abandoned / Flooded Dead Mall
    /// Stage 4: Employees-Only Backrooms Wing
    /// </summary>
    public enum MallBiomeType
    {
        ClassicMall = 0,
        BlackFriday = 1,
        FloodedMall = 2,
        BackroomsWing = 3
    }

    /// <summary>
    /// On-demand Stage Exit Door state machine (Spec 021):
    /// Ready -> press [F] to call Stage Boss -> BossActive -> defeat Stage Boss -> Unlocked -> [F] enter Stage N+1.
    /// </summary>
    public enum StageExitState
    {
        Ready = 0,
        BossActive = 1,
        Unlocked = 2
    }

    [Serializable]
    public class StageBiomeConfig
    {
        public int stageIndex = 1;
        public MallBiomeType biomeType = MallBiomeType.ClassicMall;
        public string biomeKey = "CLASSIC_MALL";
        public string displayName = "Classic 90s Mall";
        public string shortName = "WILLAMETTE";
        public string subtitle = "Willamette Plaza";

        // Per-stage scaling (Spec 021 §2 & §5)
        public float shutterMaxHp = 360f;
        public float zombieHpMult = 1.0f;
        public float zombieDamageMult = 1.0f;
        public float zombieSpeedMult = 1.0f;

        // Stage Boss identity & combat tunables
        public string stageBossName = "THE MALL MANAGER";
        public string stageBossTitle = "Megaphone Enforcer";
        public string stageBossTagline = "NO REFUNDS!";
        public float stageBossBaseHp = 1850f;
        public float stageBossDamage = 28f;
        public float stageBossScale = 2.95f;
        public Color stageBossColor = new Color(0.50f, 0.10f, 0.18f);

        // Biome visual & lighting identity
        public Color floorTint = new Color(0.941f, 0.949f, 0.961f);
        public Color atriumInlayTint = new Color(0.965f, 0.960f, 0.942f);
        public Color runnerNsTint = new Color(0.955f, 0.950f, 0.942f);
        public Color runnerEwTint = new Color(0.940f, 0.955f, 0.968f);
        public Color wallTint = new Color(0.86f, 0.87f, 0.89f);
        public Color lightTint = new Color(0.955f, 0.978f, 1.000f);
        public Color ambientTint = new Color(0.44f, 0.47f, 0.52f);
        public Color directionalLightColor = new Color(0.97f, 0.985f, 1.00f);
        public float directionalLightIntensity = 1.22f;
        public Color ceilingFixtureColor = new Color(0.96f, 0.985f, 1.00f);
        public Color accentColor = new Color(0.24f, 0.84f, 1.00f);
        public float floorSmoothness = 0.68f;
        public float ceilingStripIntensity = 0.66f;
        public Color shutterSlatLight = new Color(0.58f, 0.62f, 0.68f);
        public Color shutterSlatDark = new Color(0.42f, 0.46f, 0.52f);
        public Color shutterHazardColor = new Color(1.00f, 0.70f, 0.10f);
        public Color exteriorSkyColor = new Color(0.44f, 0.78f, 1.00f);
        public Color exteriorHorizonColor = new Color(0.74f, 0.91f, 1.00f);
        public float exteriorLightIntensity = 3.1f;
    }

    public struct StageDebugState
    {
        public int StageIndex;
        public MallBiomeType BiomeType;
        public string BiomeName;
        public string BiomeKey;
        public float ShutterHp;
        public StageExitState ExitDoorState;
        public string ExitDoorStateName;
        public bool StageBossAlive;
        public string StageBossName;
        public int FoodMealsRemaining;
        public int ShiftTier;
        public Vector3 StageExitDoorPos;
    }

    public struct MinimapConfigDebugState
    {
        public float SizePx;
        public float ProximityRadius;
        public bool ShowsRegularZombies;
    }

    public struct Floor2StatsDebugState
    {
        public float WalkwayWidth;
        public float RotundaRingWidth;
        public float RotundaBalconyWidth;
        public float MezOuter;
        public float StaircaseWidth;
        public bool StaircaseHasLandings;
        public int Floor2ZombieCount;
        public int Floor2SpawnPointCount;
    }

    public struct VisualQualityDebugState
    {
        public bool ShadowsEnabled;
        public int ShadowMapSize;
        public bool ChunkyBevelModels;
        public bool ArticulatedAnimations;
        public bool SkyboxEnabled;
        public string SkyboxBiome;
        public bool OrganicSculptedModels;
        public bool HighDetailGuns;
    }

    public struct UIStyleDebugState
    {
        public bool ComicHalftone;
        public bool DamageGhostBar;
        public bool StageTitleCards;
        public bool RunSummaryLoadout;
        public int IconCount;
    }

    public struct JuiceDebugState
    {
        public int DestructiblePropCount;
        public int ActiveFlyingAccessories;
        public bool MuzzleLightActive;
        public string BiomeMusicTrack;
        public int BossTelegraphsActive;
    }

    /// <summary>
    /// Local 2-Player Couch Co-op runtime & debug state parity struct (Spec 030).
    /// </summary>
    public struct CoopDebugState
    {
        public bool Enabled;
        public bool P2Active;
        public bool P1Downed;
        public bool P2Downed;
        public int ReviveCost;
        public int ReviveCount;
        public float CoopChoiceTimerSec;
        public bool SharedLoadout;
        public float P2Hp;
        public float P2MaxHp;
        public Vector3 P2Pos;
        public float PlayerSeparation;
    }

    /// <summary>
    /// Spec 031 Romero-paced Mall Elite Zombie archetypes alongside Normal, Mastermind, and Boss.
    /// </summary>
    public enum ZombieArchetype
    {
        Normal = 0,
        CartPusher = 1,
        FryerBrute = 2,
        RiotCop = 3,
        Mastermind = 4,
        Boss = 5
    }

    /// <summary>
    /// Damage source flags for Spec 031 directional shield mitigation & shield-breaker counterplay.
    /// </summary>
    [Flags]
    public enum ZombieDamageFlags
    {
        None = 0,
        Bullet = 1 << 0,
        Explosive = 1 << 1,
        Flame = 1 << 2,
        Melee = 1 << 3,
        PistolPP = 1 << 4,
        ShieldBreaker = Explosive | Flame | Melee | PistolPP
    }

    public struct ActiveElitesDebugCounts
    {
        public int CartPusher;
        public int FryerBrute;
        public int RiotCop;
        public int Total;
    }

    /// <summary>
    /// Spec 031 Mall Elite Zombie & Dynamic PA Flash-Sale debug parity struct.
    /// </summary>
    public struct MallEventsDebugState
    {
        public bool ActiveFlashSale;
        public string FlashSaleStoreName;
        public float FlashSaleTimeLeft;
        public int FlashSalesCompleted;
        public bool FlashSaleInFoodCourt;
        public ActiveElitesDebugCounts ActiveElites;
        public int ActiveGreasePools;
        public int ActiveRollingCarts;
    }

    [Serializable]
    public struct RunBucksBreakdown
    {
        public int KillsBucks;
        public int BossBountiesBucks;
        public int BreachedDoorsBucks;
        public int StageBonusBucks;
        public int ChallengesBucks;
        public int ComboBucks;
        public int ShiftTier;
        public float ShiftTierMultiplier;
        public float SecurityDeskMultiplier;
        public int TotalBucks;
        public int BossKillsCount;
        public int BreachedDoorsCount;
        public int CompletedChallengesCount;
    }

    // --- Spec 032: Persistent Run History, Accessibility & Steam Deck Polish Data ---
    [Serializable]
    public struct RunHistoryLoadoutSlot
    {
        public string Id;
        public string Name;
        public int Level;
        public Rarity Rarity;
        public bool IsHackJob;
        public bool IsWeapon;
    }

    [Serializable]
    public class RunHistoryEntry
    {
        public string Id = "";
        public string Timestamp = "";
        public CharacterId SurvivorId = CharacterId.ChefBuck;
        public string SurvivorName = "Chef Buck";
        public bool Victory;
        public int StageReached = 1;
        public float TimeSec;
        public int Kills;
        public int MaxCombo;
        public int MallBucksEarned;
        public string Mode = "SOLO";
        public int ShiftTier = 1;
        public List<RunHistoryLoadoutSlot> Weapons = new List<RunHistoryLoadoutSlot>();
        public List<RunHistoryLoadoutSlot> Items = new List<RunHistoryLoadoutSlot>();
        public int HackJobsCount;
    }

    [Serializable]
    public struct BestRunStats
    {
        public int BestStage;
        public int BestKills;
        public int BestCombo;
        public float BestTimeSec;
        public int BestBucks;
    }

    [Serializable]
    public struct SteamPolishSettingsState
    {
        public float ShakeScale;
        public bool ShowDamageNumbers;
        public bool HighContrastTelegraphs;
        public string InputGlyphMode;
    }

    [Serializable]
    public struct SteamPolishDebugState
    {
        public int CctvActiveCams;
        public int CctvFrameCount;
        public bool CctvModalOpen;
        public int CctvSelectedCam;
        public int RunHistoryCount;
        public BestRunStats BestRun;
        public SteamPolishSettingsState Settings;
        public string ActiveGlyphMode;
        public int ControlRoomSignposts;
    }

    public static class HighContrastTelegraphPalette
    {
        // Electric Cyan (#00F5FF) + Canary Yellow (#FFEE00) for red-green colorblind clarity (Spec 032)
        public static readonly Color ElectricCyan = new Color(0.000f, 0.961f, 1.000f, 0.98f);
        public static readonly Color CanaryYellow = new Color(1.000f, 0.933f, 0.000f, 0.98f);
    }

    public struct SegwayDynamicsDebugState
    {
        public float Speed;
        public float HeadingYaw;
        public float TurnRateCurrent;
        public float PitchLean;
        public float BankLean;
        public float TurnRateHighSpeed;
        public float TurnRateLowSpeed;
        public float Accel;
        public float CoastDecel;
        public float BrakeDecel;
        public float SpeedMult;
    }

    public struct StorefrontWindowsDebugState
    {
        public int Total;
        public int Intact;
        public int Broken;
    }

    public struct HackJobRequirementsDebugState
    {
        public int MinWeaponLevel;
        public int MinCatalystLevel;
        public int GunsGoroWeaponLevel;
        public int GunsGoroCatalystLevel;
    }

    // --- Spec 023 Debug & Parity State Structs ---
    public struct ModelManifestDebugState
    {
        public string Source;
        public int Survivors;
        public int Zombies;
        public int Weapons;
        public int Props;
        public int PropsPlacedInMall;
        public string[] SurvivorPaths;
        public string[] ZombiePaths;
        public string[] WeaponPaths;
        public string[] PropPaths;
    }

    public struct ControlModeDebugState
    {
        public bool MouseSteerOnly;
        public bool HasCrosshair;
        public bool AutoFireCone;
        public bool CursorLocked;
        public float CameraYaw;
        public float FacingYaw;
        public float CameraPitch;
    }

    public struct StoreThemesDebugState
    {
        public int Bookstore;
        public int GunStore;
        public int SearsAnchor;
        public int ClothingStore;
        public int ShoeStore;
        public int SportsStore;
        public int GamesStore;
        public int MusicStore;
        public int ToyStore;
        public int Pharmacy;
        public int UniqueThemeCount;
        public int TotalThemedStores;
        public Dictionary<string, int> Counts;
    }

    public struct MallBeautyDebugState
    {
        public bool SkyboxEnabled;
        public bool TerrazzoMaterials;
        public bool WoodPlankMaterials;
        public int SkylightArchCount;
        public int ChandelierCount;
        public int KioskCount;
        public int DirectoryCount;
        public int PlanterCount;
        public int StairLedCount;
    }

    public struct MallArchitectureDebugState
    {
        public string[] AnchorThemes;
        public int AnchorCount;
        public int DistinctAnchorThemeCount;
        public int StageIndex;
        public string BiomeName;
        public int ActiveAtmosParticles;
        public int HolidayBulbsCount;
        public int VineStrandsCount;
        public int HvacPipeCount;
        public int PayphoneCount;
        public int PromoBannerCount;
        public int CurvedBenchCount;
        public int TwinBinCount;
        public bool CeramicTilesPreserved;
    }

    public struct BalanceSimulationDebugState
    {
        public float EarlyShamblerHp;
        public float EarlyShamblerTtkSec;
        public float Level2TimeSec;
        public int Stage1EndLevel;
        public int Stage1HackJobs;
        public int Stage2EndLevel;
        public int Stage2HackJobs;
        public int Stage3EndLevel;
        public int Stage3HackJobs;
        public int Stage4EndLevel;
        public int Stage4HackJobs;
        public float Stage1BossTtkSec;
        public float Stage2BossTtkSec;
        public float Stage3BossTtkSec;
        public float Stage4BossTtkSec;
        public bool AllTargetsMet;
        public string Summary;
    }

    /// <summary>
    /// Spec 034 / T-037 debug parity struct for the 4 sculpted Stage Boss silhouettes,
    /// non-blocking Comic Boss Intro Strip, and 7 signature HackJob VFX polish systems.
    /// </summary>
    public struct BossAndVfxDebugState
    {
        public int BossVariants;
        public string ActiveBossName;
        public string ActiveBossTagline;
        public int ActiveBossStageIndex;
        public bool BossIntroVisible;
        public int HackJobVfxCatalog;
    }

    /// <summary>
    /// Spec 035 / Wave J (T-038) debug parity struct for Arcade Kill-Combo,
    /// 9-Weapon Audio/Recoil Polish, 2F High-Ground Bonus (+15%), and 5-Tier Evolving Storefront Diorama.
    /// </summary>
    public struct ComboAndFeelDebugState
    {
        public int ComboCount;
        public int MaxCombo;
        public string ComboTier;
        public float ComboTimer;
        public int ComboBucksEarned;
        public int HighGroundBonusPct;
        public int WeaponAudioProfiles;
        public Dictionary<string, int> DioramaLevels;
        public int DioramaUpgradedBays;
        public int DioramaDeluxeBays;
        public int BestCombo;
    }

    /// <summary>
    /// Spec 036 / Wave K (T-039) debug parity struct for Interactive Explosive Propane Grill Tanks,
    /// Playable Retro 90s Mall Jukebox, Enriched Exterior Parking-Lot Panorama (100% airtight containment),
    /// and 8-Survivor Signature Combat VFX.
    /// </summary>
    public struct SandboxAndExteriorDebugState
    {
        public int PropaneTanksTotal;
        public int PropaneTanksIntact;
        public int PropaneDetonations;
        public int JukeboxTrackIndex;
        public string JukeboxTrackName;
        public int ExteriorCarsCount;
        public int ExteriorLightPolesCount;
        public bool ExteriorContainmentIntact;
        public int SurvivorVfxCatalog;
        public string ActiveSurvivorVfxId;
    }

    /// <summary>
    /// Canonical 8-Survivor Signature Combat VFX catalog (Spec 036 / Wave K):
    /// Ensures every playable survivor has a distinct, readable visual signature in combat.
    /// </summary>
    public static class SurvivorSignatureVfxCatalog
    {
        public const int CatalogCount = 8;

        public static string GetVfxId(CharacterId id)
        {
            switch (id)
            {
                case CharacterId.ChefBuck:      return "chef_buck_gold_cleaver_spark";
                case CharacterId.SargeantSlaw:  return "sgt_slaw_brass_shell_arcs";
                case CharacterId.SkaterTina:    return "skater_tina_teal_skate_trails";
                case CharacterId.VexSixShooter: return "vex_sixer_magenta_xp_glitch";
                case CharacterId.OfficerPaul:   return "officer_paul_segway_lightbar";
                case CharacterId.JanitorLou:    return "janitor_lou_soapy_splash_ring";
                case CharacterId.NyxGoth:       return "nyx_goth_electric_crit_ring";
                case CharacterId.BoomerBob:     return "boomer_bob_double_shock_ring";
                default:                        return "chef_buck_gold_cleaver_spark";
            }
        }

        public static Color GetVfxAccentColor(CharacterId id)
        {
            switch (id)
            {
                case CharacterId.ChefBuck:      return new Color(1.00f, 0.84f, 0.22f); // Warm golden cleaver-spark
                case CharacterId.SargeantSlaw:  return new Color(0.98f, 0.82f, 0.30f); // Polished tactical brass
                case CharacterId.SkaterTina:    return new Color(0.32f, 0.96f, 0.90f); // Pastel-teal skate trail
                case CharacterId.VexSixShooter: return new Color(1.00f, 0.16f, 0.88f); // Neon-magenta arcade glitch
                case CharacterId.OfficerPaul:   return new Color(0.18f, 0.56f, 1.00f); // Red-blue Mall Cop lightbar
                case CharacterId.JanitorLou:    return new Color(0.42f, 0.94f, 1.00f); // Foamy cyan-white soap splash
                case CharacterId.NyxGoth:       return new Color(0.68f, 0.22f, 1.00f); // Violet-cyan electric crit ring
                case CharacterId.BoomerBob:     return new Color(1.00f, 0.60f, 0.14f); // Orange-gold double shock-ring
                default:                        return new Color(1.00f, 0.84f, 0.22f);
            }
        }
    }

    /// <summary>
    /// Reusable chamfered / rounded-box procedural mesh generator (Spec 024):
    /// Replaces razor-sharp voxel cubes across survivors, Romero zombies, Segways, columns, benches,
    /// staircases, planters, and architectural moldings with thick, smooth beveled-edge geometry
    /// featuring analytical rounded-SDF normals for chunky Zombieville 3D x Minigore depth!
    /// </summary>
    public enum BevelStyle
    {
        Tight = 0,   // Architectural trim, columns, stairs, benches, counters (r = 0.11)
        Chunky = 1,  // Character & zombie torsos, limbs, boots, props (r = 0.22)
        Head = 2     // Oversized Minigore sculpted rounded-pill heads & shoulders (r = 0.34)
    }

    public static class ProceduralBevelMesh
    {
        private static Mesh _tightMesh;
        private static Mesh _chunkyMesh;
        private static Mesh _headMesh;

        public static Mesh GetMesh(BevelStyle style = BevelStyle.Chunky)
        {
            switch (style)
            {
                case BevelStyle.Tight:
                    if (_tightMesh == null) _tightMesh = BuildRoundedBoxMesh("BevelBox_Tight", 0.11f, 4);
                    return _tightMesh;
                case BevelStyle.Head:
                    if (_headMesh == null) _headMesh = BuildRoundedBoxMesh("BevelBox_Head", 0.34f, 6);
                    return _headMesh;
                default:
                    if (_chunkyMesh == null) _chunkyMesh = BuildRoundedBoxMesh("BevelBox_Chunky", 0.22f, 4);
                    return _chunkyMesh;
            }
        }

        public static void ApplyTo(GameObject go, BevelStyle style = BevelStyle.Chunky, bool castShadows = true)
        {
            if (go == null) return;
            var mf = go.GetComponent<MeshFilter>();
            if (mf != null) mf.sharedMesh = GetMesh(style);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.shadowCastingMode = castShadows
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }
        }

        public static GameObject CreateBevelBox(
            string name,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            BevelStyle style = BevelStyle.Chunky,
            Quaternion? localRot = null,
            bool castShadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot.HasValue ? localRot.Value : Quaternion.identity;
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetMesh(style);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>
        /// Builds a watertight unit [-0.5, +0.5]^3 rounded-bevel cube mesh by projecting a
        /// bevel-clustered 6-face grid onto an exact rounded-box SDF surface with analytical smooth normals.
        /// </summary>
        public static Mesh BuildRoundedBoxMesh(string meshName, float bevelRadius, int subdivs = 4)
        {
            float r = Mathf.Clamp(bevelRadius, 0.04f, 0.44f);
            float halfInner = 0.5f - r;
            int n = Mathf.Max(2, subdivs);
            int row = n + 1;

            // Cluster grid samples near the outer bevel fillet while keeping flat centers crisp
            float[] axisT = new float[row];
            for (int i = 0; i < row; i++)
            {
                float u = (i / (float)n) * 2f - 1f; // -1 .. +1
                float absU = Mathf.Abs(u);
                // Smoothly pull outer samples toward +/-0.5 so bevel shoulders capture highlights cleanly
                float shaped = Mathf.Sign(u) * Mathf.Pow(absU, 0.72f);
                axisT[i] = shaped * 0.5f;
            }

            Vector3[] faceNormals =
            {
                Vector3.right, Vector3.left,
                Vector3.up, Vector3.down,
                Vector3.forward, Vector3.back
            };
            Vector3[] faceU =
            {
                Vector3.back, Vector3.forward,
                Vector3.right, Vector3.right,
                Vector3.right, Vector3.left
            };
            Vector3[] faceV =
            {
                Vector3.up, Vector3.up,
                Vector3.forward, Vector3.back,
                Vector3.up, Vector3.up
            };

            int vertsPerFace = row * row;
            var verts = new Vector3[6 * vertsPerFace];
            var norms = new Vector3[6 * vertsPerFace];
            var uvs = new Vector2[6 * vertsPerFace];
            var tris = new int[6 * n * n * 6];

            int vCursor = 0;
            int tCursor = 0;

            for (int f = 0; f < 6; f++)
            {
                Vector3 fn = faceNormals[f];
                Vector3 fu = faceU[f];
                Vector3 fv = faceV[f];
                int baseV = vCursor;

                for (int iy = 0; iy < row; iy++)
                {
                    float vCoord = axisT[iy];
                    for (int ix = 0; ix < row; ix++)
                    {
                        float uCoord = axisT[ix];
                        Vector3 cubePt = fn * 0.5f + fu * uCoord + fv * vCoord;
                        Vector3 clamped = new Vector3(
                            Mathf.Clamp(cubePt.x, -halfInner, halfInner),
                            Mathf.Clamp(cubePt.y, -halfInner, halfInner),
                            Mathf.Clamp(cubePt.z, -halfInner, halfInner));

                        Vector3 delta = cubePt - clamped;
                        Vector3 outN = delta.sqrMagnitude > 1e-8f ? delta.normalized : fn;
                        Vector3 outP = clamped + outN * r;

                        verts[vCursor] = outP;
                        norms[vCursor] = outN;
                        uvs[vCursor] = new Vector2(uCoord + 0.5f, vCoord + 0.5f);
                        vCursor++;
                    }
                }

                // Determine outward winding once per face (Unity front-face = clockwise looking at face)
                Vector3 sampleA = verts[baseV];
                Vector3 sampleB = verts[baseV + 1];
                Vector3 sampleC = verts[baseV + row];
                bool flipWinding = Vector3.Dot(Vector3.Cross(sampleB - sampleA, sampleC - sampleA), fn) < 0f;

                for (int iy = 0; iy < n; iy++)
                {
                    for (int ix = 0; ix < n; ix++)
                    {
                        int i00 = baseV + iy * row + ix;
                        int i10 = i00 + 1;
                        int i01 = i00 + row;
                        int i11 = i01 + 1;

                        if (!flipWinding)
                        {
                            tris[tCursor++] = i00;
                            tris[tCursor++] = i10;
                            tris[tCursor++] = i11;
                            tris[tCursor++] = i00;
                            tris[tCursor++] = i11;
                            tris[tCursor++] = i01;
                        }
                        else
                        {
                            tris[tCursor++] = i00;
                            tris[tCursor++] = i11;
                            tris[tCursor++] = i10;
                            tris[tCursor++] = i00;
                            tris[tCursor++] = i01;
                            tris[tCursor++] = i11;
                        }
                    }
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    /// <summary>
    /// Smooth organic revolved/lathe 3D mesh primitives (Spec 026):
    /// Eliminates flat Roblox-style blockiness across all 8 survivors, Romero zombies, Stage Bosses,
    /// and high-detail chunky cartoon 3D guns using analytical outward vertex normals!
    /// </summary>
    public enum OrganicMeshKind
    {
        Capsule = 0,
        Torso = 1,
        Head = 2,
        Cylinder = 3,
        Boot = 4,
        Sphere = 5
    }

    public static class ProceduralOrganicMesh
    {
        private static Mesh _capsuleMesh;
        private static Mesh _torsoMesh;
        private static Mesh _headMesh;
        private static Mesh _cylinderMesh;
        private static Mesh _bootMesh;
        private static Mesh _sphereMesh;

        public static Mesh GetMesh(OrganicMeshKind kind)
        {
            switch (kind)
            {
                case OrganicMeshKind.Torso:
                    if (_torsoMesh == null) _torsoMesh = CreateTaperedTorsoMesh();
                    return _torsoMesh;
                case OrganicMeshKind.Head:
                    if (_headMesh == null) _headMesh = CreateSculptedHeadMesh();
                    return _headMesh;
                case OrganicMeshKind.Cylinder:
                    if (_cylinderMesh == null) _cylinderMesh = CreateCylinderMesh();
                    return _cylinderMesh;
                case OrganicMeshKind.Boot:
                    if (_bootMesh == null) _bootMesh = CreateChunkyBootMesh();
                    return _bootMesh;
                case OrganicMeshKind.Sphere:
                    if (_sphereMesh == null) _sphereMesh = CreateSphereMesh();
                    return _sphereMesh;
                default:
                    if (_capsuleMesh == null) _capsuleMesh = CreateCapsuleMesh();
                    return _capsuleMesh;
            }
        }

        public static GameObject CreatePart(
            string name,
            OrganicMeshKind kind,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Material material,
            Quaternion? localRot = null,
            bool castShadows = true)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot.HasValue ? localRot.Value : Quaternion.identity;
            go.transform.localScale = localScale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetMesh(kind);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>
        /// Helper for smooth closed revolved/lathe meshes around Y (theta=0 along +Z, x=sin, z=cos).
        /// Computes analytical smooth normals from finite-difference surface tangents dP/dTheta x dP/dRing.
        /// </summary>
        private static Mesh BuildLatheSurface(
            string meshName,
            int radialSegments,
            int ringCount,
            Func<int, float, Vector3> samplePoint)
        {
            int cols = radialSegments + 1;
            int rows = ringCount;
            int vertCount = rows * cols;
            var verts = new Vector3[vertCount];
            var norms = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];

            for (int r = 0; r < rows; r++)
            {
                float v = r / (float)(rows - 1);
                for (int s = 0; s <= radialSegments; s++)
                {
                    float u = s / (float)radialSegments;
                    float theta = u * Mathf.PI * 2f;
                    int idx = r * cols + s;
                    verts[idx] = samplePoint(r, theta);
                    uvs[idx] = new Vector2(u, v);
                }
            }

            // Compute analytical smooth normals from parametric surface tangents
            for (int r = 0; r < rows; r++)
            {
                for (int s = 0; s <= radialSegments; s++)
                {
                    int idx = r * cols + s;
                    if (r == 0)
                    {
                        norms[idx] = Vector3.down;
                        continue;
                    }
                    if (r == rows - 1)
                    {
                        norms[idx] = Vector3.up;
                        continue;
                    }

                    int sPrev = (s == 0) ? radialSegments - 1 : s - 1;
                    int sNext = (s == radialSegments) ? 1 : s + 1;
                    Vector3 dTheta = verts[r * cols + sNext] - verts[r * cols + sPrev];
                    Vector3 dRing = verts[(r + 1) * cols + s] - verts[(r - 1) * cols + s];
                    Vector3 n = Vector3.Cross(dTheta, dRing);
                    if (n.sqrMagnitude < 1e-10f)
                    {
                        Vector3 p = verts[idx];
                        n = new Vector3(p.x, p.y * 0.25f, p.z);
                    }
                    norms[idx] = n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.up;
                }
            }

            var tris = new int[(rows - 1) * radialSegments * 6];
            int t = 0;
            for (int r = 0; r < rows - 1; r++)
            {
                for (int s = 0; s < radialSegments; s++)
                {
                    int i00 = r * cols + s;
                    int i10 = i00 + 1;
                    int i01 = i00 + cols;
                    int i11 = i01 + 1;

                    tris[t++] = i00;
                    tris[t++] = i10;
                    tris[t++] = i11;

                    tris[t++] = i00;
                    tris[t++] = i11;
                    tris[t++] = i01;
                }
            }

            var mesh = new Mesh { name = meshName };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>
        /// Smooth 12-segment unit capsule (y in [-0.5, +0.5], XZ radius 0.5) with smooth hemispherical dome caps.
        /// Used for upper arms, forearms, thighs, shins, necks, shoulder deltoids, claws, and rounded gear.
        /// </summary>
        public static Mesh CreateCapsuleMesh(string meshName = "Organic_Capsule", int radialSegments = 12, int capRings = 4)
        {
            int segs = Mathf.Max(8, radialSegments);
            int cap = Mathf.Max(3, capRings);
            int totalRings = cap * 2 + 2; // bottom pole .. bottom eq .. top eq .. top pole
            const float capH = 0.25f;
            const float cylHalf = 0.25f;
            const float rad = 0.5f;

            float[] ringY = new float[totalRings];
            float[] ringR = new float[totalRings];
            int cursor = 0;

            for (int i = 0; i <= cap; i++)
            {
                float a = -Mathf.PI * 0.5f + (i / (float)cap) * (Mathf.PI * 0.5f);
                ringY[cursor] = -cylHalf + Mathf.Sin(a) * capH;
                ringR[cursor] = Mathf.Cos(a) * rad;
                cursor++;
            }
            for (int i = 0; i <= cap; i++)
            {
                float a = (i / (float)cap) * (Mathf.PI * 0.5f);
                ringY[cursor] = cylHalf + Mathf.Sin(a) * capH;
                ringR[cursor] = Mathf.Cos(a) * rad;
                cursor++;
            }

            return BuildLatheSurface(meshName, segs, totalRings, (r, theta) =>
            {
                float rr = ringR[r];
                return new Vector3(Mathf.Sin(theta) * rr, ringY[r], Mathf.Cos(theta) * rr);
            });
        }

        /// <summary>
        /// Smooth 14-segment revolved barrel-chested / tapered-waist organic torso silhouette
        /// (y in [-0.5, +0.5], XZ bounds ~[-0.5, +0.5]) for plump toy-vinyl Minigore / Brawl Stars style.
        /// </summary>
        public static Mesh CreateTaperedTorsoMesh(string meshName = "Organic_TaperedTorso", int radialSegments = 14)
        {
            int segs = Mathf.Max(10, radialSegments);
            // Profile from bottom pelvic pole (-0.5) through tapered waist, broad barrel chest & rounded shoulders to top pole (+0.5)
            float[] py = { -0.50f, -0.45f, -0.34f, -0.18f,  0.00f,  0.18f,  0.34f,  0.44f,  0.49f,  0.50f };
            float[] rx = {  0.00f,  0.30f,  0.41f,  0.41f,  0.46f,  0.50f,  0.49f,  0.38f,  0.18f,  0.00f };
            float[] rz = {  0.00f,  0.28f,  0.40f,  0.41f,  0.48f,  0.50f,  0.45f,  0.35f,  0.18f,  0.00f };
            float[] cz = {  0.00f,  0.00f,  0.01f,  0.02f,  0.03f,  0.025f, 0.005f,-0.01f,  0.00f,  0.00f };

            return BuildLatheSurface(meshName, segs, py.Length, (r, theta) =>
            {
                float st = Mathf.Sin(theta);
                float ct = Mathf.Cos(theta);
                // Slight organic pectoral fullness on front (+Z) and subtle rounded upper-back taper
                float chestBoost = (r >= 4 && r <= 6 && ct > 0f) ? (ct * ct * 0.035f) : 0f;
                return new Vector3(
                    st * rx[r],
                    py[r],
                    ct * (rz[r] + chestBoost) + cz[r]);
            });
        }

        /// <summary>
        /// Organic egg/pear-sculpted stylized character & zombie head (y in [-0.5, +0.5]):
        /// Softly tapered lower jaw & chin, plump rounded cheeks, and broad smooth cranium dome!
        /// </summary>
        public static Mesh CreateSculptedHeadMesh(string meshName = "Organic_SculptedHead", int radialSegments = 16)
        {
            int segs = Mathf.Max(12, radialSegments);
            float[] py = { -0.50f, -0.46f, -0.36f, -0.22f, -0.06f,  0.10f,  0.25f,  0.38f,  0.46f,  0.50f };
            float[] rx = {  0.00f,  0.22f,  0.37f,  0.45f,  0.49f,  0.50f,  0.48f,  0.40f,  0.24f,  0.00f };
            float[] rz = {  0.00f,  0.22f,  0.37f,  0.46f,  0.50f,  0.50f,  0.48f,  0.41f,  0.24f,  0.00f };
            float[] cz = {  0.00f,  0.03f,  0.035f, 0.025f, 0.015f, 0.00f, -0.01f, -0.015f,-0.01f,  0.00f };

            return BuildLatheSurface(meshName, segs, py.Length, (r, theta) =>
            {
                float st = Mathf.Sin(theta);
                float ct = Mathf.Cos(theta);
                // Subtle soft cheek fullness & gentle chin forward contour on +Z
                float cheek = (r >= 2 && r <= 4) ? (Mathf.Abs(st) * 0.025f) : 0f;
                float faceFwd = (r >= 1 && r <= 3 && ct > 0f) ? (ct * 0.022f) : 0f;
                return new Vector3(
                    st * (rx[r] + cheek),
                    py[r],
                    ct * (rz[r] + faceFwd) + cz[r]);
            });
        }

        /// <summary>
        /// Smooth 14-segment chamfer-rimmed cylinder (y in [-0.5, +0.5], XZ radius 0.5).
        /// Ideal for gun barrels, fluted sniper tubes, scopes, rotary drums, fuel canisters & suppressor tips!
        /// </summary>
        public static Mesh CreateCylinderMesh(string meshName = "Organic_Cylinder", int radialSegments = 14)
        {
            int segs = Mathf.Max(10, radialSegments);
            // Subtle end-cap bevel rings catch bright specular rim highlights at barrel muzzles & drum rims
            float[] py = { -0.50f, -0.50f, -0.455f, -0.18f,  0.18f,  0.455f,  0.50f,  0.50f };
            float[] rr = {  0.00f,  0.44f,  0.50f,   0.50f,  0.50f,  0.50f,   0.44f,  0.00f };

            return BuildLatheSurface(meshName, segs, py.Length, (r, theta) =>
            {
                float rad = rr[r];
                return new Vector3(Mathf.Sin(theta) * rad, py[r], Mathf.Cos(theta) * rad);
            });
        }

        /// <summary>
        /// Chunky rounded cartoon sneaker/boot oriented along +Z (heel at -0.5, bulbous rounded toe-cap at +0.5,
        /// grounded sole at y = -0.5, ankle collar at y = +0.5, width in [-0.5, +0.5]).
        /// </summary>
        public static Mesh CreateChunkyBootMesh(string meshName = "Organic_ChunkyBoot", int radialSegments = 14)
        {
            int segs = Mathf.Max(10, radialSegments);
            // Built along Y then sculpted with forward bulbous toe-box projection along +Z
            float[] py = { -0.50f, -0.47f, -0.34f, -0.14f,  0.08f,  0.28f,  0.43f,  0.50f };
            float[] rx = {  0.00f,  0.44f,  0.50f,  0.49f,  0.45f,  0.39f,  0.33f,  0.00f };
            float[] rz = {  0.00f,  0.45f,  0.50f,  0.49f,  0.43f,  0.33f,  0.27f,  0.00f };
            float[] cz = {  0.00f,  0.01f,  0.02f,  0.01f, -0.04f, -0.12f, -0.14f, -0.14f };

            return BuildLatheSurface(meshName, segs, py.Length, (r, theta) =>
            {
                float st = Mathf.Sin(theta);
                float ct = Mathf.Cos(theta);
                // Bulbous rounded cartoon sneaker toe-cap on lower front (+Z)
                float toeBulge = (r >= 1 && r <= 4 && ct > 0f) ? (Mathf.Pow(ct, 1.5f) * 0.08f) : 0f;
                return new Vector3(
                    st * rx[r],
                    py[r],
                    ct * (rz[r] + toeBulge) + cz[r]);
            });
        }

        /// <summary>
        /// Smooth 16-segment unit sphere (radius 0.5, diameter 1.0) with analytical smooth outward normals.
        /// Used for frosted-glass chandelier globes, sculpted Christmas ornaments/boughs, curved palm frond crowns, and ficus shrubs.
        /// </summary>
        public static Mesh CreateSphereMesh(string meshName = "Organic_Sphere", int radialSegments = 16, int latitudeRings = 12)
        {
            int segs = Mathf.Max(10, radialSegments);
            int rings = Mathf.Max(8, latitudeRings);
            const float rad = 0.5f;

            return BuildLatheSurface(meshName, segs, rings, (r, theta) =>
            {
                float phi = -Mathf.PI * 0.5f + (r / (float)(rings - 1)) * Mathf.PI;
                float rr = Mathf.Cos(phi) * rad;
                float yy = Mathf.Sin(phi) * rad;
                return new Vector3(Mathf.Sin(theta) * rr, yy, Mathf.Cos(theta) * rr);
            });
        }
    }
}



