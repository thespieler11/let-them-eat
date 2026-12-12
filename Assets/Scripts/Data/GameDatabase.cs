using System.Collections.Generic;
using UnityEngine;

namespace LetThemEat.Data
{
    /// <summary>
    /// Central data-driven catalog of Characters, the 9 Weapons, 9 HackJob Recipes
    /// (weapon->weapon & weapon+item->item), 9 Catalysts + 6 Utility Items + 4 HackJob Items,
    /// Small Stackable Pickups ("Snacks & Trinkets"), and Stat Tomes.
    /// </summary>
    public class GameDatabase
    {
        // Stage-Paced HackJob thresholds (Spec 022: Stage 1 = 0-1 HackJob, Stage 4 = full 3-4 HackJob build)
        public const int MinHackJobWeaponLevel = 5;
        public const int MinHackJobCatalystLevel = 3;
        public const int GunsGoroWeaponLevel = 5;
        public const int GunsGoroCatalystLevel = 4;

        // Chest roll tunables (store chests mostly roll Small Stackable Pickups; rare chance for draft)
        public float ChestSmallPickupChance = 0.78f;

        // GOD'S GIFT (AR + Red Hat) baby companion tunables
        public float GodsGiftBaseDamage = 18f;
        public float GodsGiftBaseCooldown = 1.35f;
        public float GodsGiftBaseCrawlSpeed = 4.2f;
        public float GodsGiftBaseRange = 17.5f;
        public float GodsGiftProjSpeed = 36f;
        public int GodsGiftMaxBabies = 4;
        public float GodsGiftExtraBabyBaseChance = 0.22f;

        // NanoTech Shield tunables
        public float NanoTechRechargeDelay = 3.5f;
        public float NanoTechRechargeRate = 8.0f;

        // Mall Cop Segway world vehicle tunables
        public SegwayConfig Segway = new SegwayConfig();

        // Control styles & twin-stick tunables (spec 013 — unlimited ammo, fire-rate/cooldown only)
        public ControlConfig Controls = new ControlConfig();

        // Mega-Scale Mall (HalfExtent=250, Floor2Y=14.5, 4x 34u doors), rock-steady aim-pointing camera, Romero zombies & 10-min pacing (spec 020)
        public MallScaleConfig MallScale = new MallScaleConfig();
        public CameraConfig Camera = new CameraConfig();
        public RomeroZombieConfig RomeroZombies = new RomeroZombieConfig();
        public PacingConfig Pacing = new PacingConfig();

        public readonly List<CharacterData> Characters = new List<CharacterData>();
        public readonly List<WeaponData> Weapons = new List<WeaponData>();
        public readonly List<ItemData> Items = new List<ItemData>();
        public readonly List<HackJobRecipe> HackJobs = new List<HackJobRecipe>();
        public readonly List<PickupData> Pickups = new List<PickupData>();
        public readonly List<StatTomeData> Tomes = new List<StatTomeData>();
        public readonly List<StorefrontUpgradeData> Storefronts = new List<StorefrontUpgradeData>();
        public readonly List<ShiftChallengeData> ShiftChallenges = new List<ShiftChallengeData>();
        public readonly List<StageBiomeConfig> StageBiomes = new List<StageBiomeConfig>();

        private readonly Dictionary<CharacterId, CharacterData> _charMap = new Dictionary<CharacterId, CharacterData>();
        private readonly Dictionary<WeaponId, WeaponData> _weaponMap = new Dictionary<WeaponId, WeaponData>();
        private readonly Dictionary<ItemId, ItemData> _itemMap = new Dictionary<ItemId, ItemData>();
        private readonly Dictionary<PickupId, PickupData> _pickupMap = new Dictionary<PickupId, PickupData>();
        private readonly Dictionary<WeaponId, HackJobRecipe> _recipeByWeapon = new Dictionary<WeaponId, HackJobRecipe>();
        private readonly Dictionary<ItemId, HackJobRecipe> _recipeByCatalyst = new Dictionary<ItemId, HackJobRecipe>();
        private readonly Dictionary<ItemId, HackJobRecipe> _recipeByResultItem = new Dictionary<ItemId, HackJobRecipe>();
        private readonly Dictionary<StorefrontId, StorefrontUpgradeData> _storefrontById = new Dictionary<StorefrontId, StorefrontUpgradeData>();
        private readonly Dictionary<string, StorefrontUpgradeData> _storefrontByKey = new Dictionary<string, StorefrontUpgradeData>();
        private readonly Dictionary<string, ShiftChallengeData> _challengeById = new Dictionary<string, ShiftChallengeData>();
        private readonly Dictionary<MallBiomeType, StageBiomeConfig> _biomeByType = new Dictionary<MallBiomeType, StageBiomeConfig>();

        public static GameDatabase Instance { get; private set; }

        public static GameDatabase EnsureLoaded()
        {
            if (Instance == null)
            {
                Instance = new GameDatabase();
                Instance.PopulateDefaults();
            }
            return Instance;
        }

        public CharacterData GetCharacter(CharacterId id) => _charMap[id];
        public WeaponData GetWeapon(WeaponId id) => _weaponMap[id];
        public ItemData GetItem(ItemId id) => _itemMap[id];
        public PickupData GetPickup(PickupId id) => _pickupMap[id];

        public StageBiomeConfig GetStageBiome(int stageIndex)
        {
            if (StageBiomes.Count == 0) return new StageBiomeConfig();
            int idx = Mathf.Clamp(stageIndex - 1, 0, StageBiomes.Count - 1);
            return StageBiomes[idx];
        }

        public StageBiomeConfig GetStageBiome(MallBiomeType type)
        {
            if (_biomeByType.TryGetValue(type, out var b)) return b;
            return GetStageBiome(1);
        }

        public StorefrontUpgradeData GetStorefront(StorefrontId id)
        {
            _storefrontById.TryGetValue(id, out var sf);
            return sf;
        }

        public StorefrontUpgradeData GetStorefrontByKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            string norm = key.Trim().ToLowerInvariant().Replace(" ", "_").Replace("-", "_");
            if (_storefrontByKey.TryGetValue(norm, out var sf)) return sf;
            // Friendly alias matching (e.g. "shoes", "gym", "vitamins", "ShoeShop")
            if (norm == "shoe" || norm == "shoes" || norm == "shoeshop") return GetStorefront(StorefrontId.ShoeShop);
            if (norm == "vitamin" || norm == "vitamins" || norm == "vitaminshop") return GetStorefront(StorefrontId.VitaminShop);
            if (norm == "gym" || norm == "mallgym") return GetStorefront(StorefrontId.MallGym);
            if (norm == "pharmacy" || norm == "pharma") return GetStorefront(StorefrontId.Pharmacy);
            if (norm == "arcade") return GetStorefront(StorefrontId.Arcade);
            if (norm == "pawn" || norm == "pawnshop") return GetStorefront(StorefrontId.PawnShop);
            if (norm == "office" || norm == "malloffice" || norm == "mall_office") return GetStorefront(StorefrontId.MallOffice);
            if (norm == "security" || norm == "desk" || norm == "securitydesk" || norm == "security_desk") return GetStorefront(StorefrontId.SecurityDesk);
            return null;
        }

        public ShiftChallengeData GetShiftChallenge(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            _challengeById.TryGetValue(id, out var ch);
            return ch;
        }

        public HackJobRecipe GetHackJobForWeapon(WeaponId id)
        {
            _recipeByWeapon.TryGetValue(id, out var r);
            return r;
        }

        public HackJobRecipe GetHackJobForCatalyst(ItemId id)
        {
            _recipeByCatalyst.TryGetValue(id, out var r);
            return r;
        }

        public HackJobRecipe GetHackJobByResultItem(ItemId id)
        {
            _recipeByResultItem.TryGetValue(id, out var r);
            return r;
        }

        public Rarity RollRarity(float luckBonus)
        {
            // Spec 021 §5: Base odds 68% Common / 22% Decent / 7% Good / 2.5% Nice / 0.5% OhWow,
            // scaling meaningfully with Luck (Pawn Shop, Lucky Penny, breached doors) so smart/lucky builds can pop off.
            float luck = Mathf.Max(0f, luckBonus);
            float ohWow  = Mathf.Clamp(0.5f + luck * 9.5f, 0.5f, 18f);
            float nice   = Mathf.Clamp(2.5f + luck * 15.0f, 2.5f, 28f);
            float good   = Mathf.Clamp(7.0f + luck * 20.0f, 7.0f, 34f);
            float decent = Mathf.Clamp(22.0f + luck * 8.0f, 22.0f, 32f);

            float roll = UnityEngine.Random.value * 100f;
            if (roll < ohWow) return Rarity.OhWow;
            if (roll < ohWow + nice) return Rarity.Nice;
            if (roll < ohWow + nice + good) return Rarity.Good;
            if (roll < ohWow + nice + good + decent) return Rarity.Decent;
            return Rarity.Common;
        }

        /// <summary>
        /// Spec 031 Flash-Sale High-Rarity roll: guaranteed minimum Good (Blue) with boosted Nice (Purple) & Oh wow. (Orange) odds.
        /// </summary>
        public Rarity RollHighRarity(float luckBonus)
        {
            float luck = Mathf.Max(0f, luckBonus);
            float ohWow = Mathf.Clamp(16.0f + luck * 18.0f, 16.0f, 44.0f);
            float nice  = Mathf.Clamp(38.0f + luck * 14.0f, 38.0f, 52.0f);
            float roll = UnityEngine.Random.value * 100f;
            if (roll < ohWow) return Rarity.OhWow;
            if (roll < ohWow + nice) return Rarity.Nice;
            return Rarity.Good;
        }

        public PickupData RollRandomPickup()
        {
            if (Pickups.Count == 0) return null;
            float totalWeight = 0f;
            for (int i = 0; i < Pickups.Count; i++)
                totalWeight += Mathf.Max(0.01f, Pickups[i].dropWeight);

            float roll = UnityEngine.Random.value * totalWeight;
            float accum = 0f;
            for (int i = 0; i < Pickups.Count; i++)
            {
                accum += Mathf.Max(0.01f, Pickups[i].dropWeight);
                if (roll <= accum) return Pickups[i];
            }
            return Pickups[Pickups.Count - 1];
        }

        private void PopulateDefaults()
        {
            // --- 4 SURVIVOR CHARACTERS (Real Quaternius CC0 Modern Survivors & Cartoon Portraits per Spec 023) ---
            AddChar(CharacterId.ChefBuck, "Chef Buck", "The Line Cook",
                "Grabbed the mall sporting-goods 12-gauge after the Food Court ran out of brisket.",
                WeaponId.Shotgun, "Order Up!", "+2.5% Attack Speed & +2% Knockback per level.",
                new Color(0.96f, 0.94f, 0.88f), new Color(0.95f, 0.28f, 0.22f),
                125f, 10.8f, 0.04f, 0, 0.08f,
                "Models/Characters/Smooth_Male_Shirt", "", "Portraits/chef_buck");

            AddChar(CharacterId.SargeantSlaw, "Sgt. Slaw", "Mall Cop Deluxe",
                "His Segway broke, so now he patrols with an armory AR, donuts, and Kevlar.",
                WeaponId.AR, "Mall Security", "+2.5% Armor & +4 Thorns/lv. Taking a hit triggers a riot knockback blast.",
                new Color(0.20f, 0.44f, 0.88f), new Color(1.00f, 0.82f, 0.16f),
                165f, 9.6f, 0.14f, 0, 0.06f,
                "Models/Characters/Smooth_Male_Suit", "", "Portraits/sgt_slaw");

            AddChar(CharacterId.VexSixShooter, "Vex 'Sixer'", "Arcade Rat",
                "Beat every light-gun cabinet in the arcade, then traded his tickets for a real pistol.",
                WeaponId.Pistol, "Crit Happens", "+2.5% Crit Chance & +4% Crit Damage per level.",
                new Color(0.20f, 0.78f, 0.82f), new Color(0.68f, 0.24f, 0.96f),
                100f, 11.6f, 0.0f, 0, 0.18f,
                "Models/Characters/Smooth_Male_Casual", "", "Portraits/vex_sixer");

            AddChar(CharacterId.SkaterTina, "Skater Tina", "Food Court Roller",
                "Never takes off her skates. Raided the pawn shop for heavy brass knuckles.",
                WeaponId.BrassKnuckles, "Meals on Wheels", "Builds bonus speed while moving/sliding. Gain extra Damage directly from current Speed!",
                new Color(0.88f, 0.20f, 0.28f), new Color(0.98f, 0.86f, 0.18f),
                108f, 12.4f, 0.0f, 0, 0.10f,
                "Models/Characters/Smooth_Female_Alternative", "", "Portraits/skater_tina");

            // --- 4 UNLOCKABLE SURVIVORS (Spec 025 RC v1.0: Challenge OR Mall Bucks unlock; strictly 0 new base weapons!) ---
            AddChar(CharacterId.OfficerPaul, "Officer Paul", "Mall Cop",
                "Swore an oath to protect the Food Court from shoplifters and the undead alike — without ever stepping off his Segway.",
                WeaponId.SMG, "SEGWAY PATROL", "Starts mounted on a 100% Mall Cop Segway outside PATROL door +30% battery efficiency & +50% Segway ram damage!",
                new Color(0.32f, 0.62f, 0.92f), new Color(0.76f, 0.98f, 0.16f),
                135f, 10.4f, 0.08f, 0, 0.08f,
                "Models/Characters/Smooth_Male_Suit", "", "Portraits/officer_paul",
                baseCritDmg: 1.80f, starterUnlocked: false, unlockCostBucks: 450,
                unlockChallengeId: "park_3_segways", unlockReqText: "Ride/park 3 Segways or $450");

            AddChar(CharacterId.JanitorLou, "Mop-Bucket Lou", "Mall Janitor",
                "Cleaned up three Black Fridays and a broken chili fountain. Nothing in this mall scares him.",
                WeaponId.FlameThrower, "SLIPPERY FLOOR", "+40% Food Court healing value + every Slide unleashes a soapy knockback splash burst!",
                new Color(0.16f, 0.56f, 0.58f), new Color(0.95f, 0.78f, 0.22f),
                140f, 10.8f, 0.06f, 0, 0.08f,
                "Models/Characters/Smooth_Male_Shirt", "", "Portraits/janitor_lou",
                baseCritDmg: 1.80f, starterUnlocked: false, unlockCostBucks: 550,
                unlockChallengeId: "splat_2f_15", unlockReqText: "Splat 15 off 2F or $550");

            AddChar(CharacterId.NyxGoth, "Nyx", "Mall Goth",
                "Was already hanging out at Hot Topic after closing. Brought a bolt-action sniper for the poseurs.",
                WeaponId.Sniper, "EDGE LORD", "+18% Crit Chance & +35% Crit Damage + crits trigger a dark violet shock-pulse damaging nearby zombies!",
                new Color(0.14f, 0.12f, 0.18f), new Color(0.72f, 0.22f, 0.98f),
                102f, 11.5f, 0.0f, 0, 0.26f,
                "Models/Characters/Smooth_Female_Alternative", "", "Portraits/nyx_goth",
                baseCritDmg: 2.15f, starterUnlocked: false, unlockCostBucks: 650,
                unlockChallengeId: "reach_stage_2", unlockReqText: "Reach Stage 2 or $650");

            AddChar(CharacterId.BoomerBob, "Boomer Bob", "Maintenance Chief",
                "Built half the shutters in Willamette Plaza — and knows the fastest way to blow all of them wide open.",
                WeaponId.GrenadeLauncher, "DEMOLITION CREW", "+25% Explosion Radius & +50% damage vs. Security Shutters and Breakable Storefront Glass!",
                new Color(0.96f, 0.44f, 0.10f), new Color(1.00f, 0.84f, 0.12f),
                150f, 9.9f, 0.10f, 0, 0.08f,
                "Models/Characters/Smooth_Male_Casual", "", "Portraits/boomer_bob",
                baseCritDmg: 1.80f, starterUnlocked: false, unlockCostBucks: 800,
                unlockChallengeId: "breach_all_4", unlockReqText: "Breach all 4 doors or $800");

            // --- 9 AUTHORITATIVE WEAPONS (Spec 023: Tuned for snappy 2-3 shot early Stage 1 shambler kills, TTK ~0.6-1.1s) ---
            // 1. Shotgun -> Dragon's Breath Shotgun (weapon)
            var wShotgun = AddWeapon(WeaponId.Shotgun, WeaponBehaviorKind.Shotgun, "Shotgun",
                "Cone of 6 buckshot pellets. Short range, punchy pump fire, heavy doorway knockback.",
                new Color(1.00f, 0.64f, 0.22f),
                dmg: 12f, cd: 0.92f, range: 13.5f, projSpd: 36f, size: 1.0f, kb: 10.5f,
                projs: 6, bounces: 0, pierce: 0, spread: 38f, isAura: false);
            wShotgun.hackJobDamageMult = 1.32f;
            wShotgun.hackJobCooldownMult = 0.86f;
            wShotgun.hackJobProjectileSpeedMult = 1.12f;
            wShotgun.hackJobRangeMult = 1.25f;
            wShotgun.hackJobPierce = 2;
            wShotgun.hackJobSpreadAngle = 50f;
            wShotgun.hackJobBurnDps = 12f;
            wShotgun.hackJobBurnDuration = 3.2f;

            // 2. Pistol -> Pistol +PP (weapon)
            var wPistol = AddWeapon(WeaponId.Pistol, WeaponBehaviorKind.Pistol, "Pistol",
                "Single-shot sidearm. Fast, accurate, reliable — pops heads cleanly down any aisle.",
                new Color(0.92f, 0.90f, 0.72f),
                dmg: 14.5f, cd: 0.32f, range: 22f, projSpd: 46f, size: 1.0f, kb: 3.5f,
                projs: 1, bounces: 0, pierce: 0, spread: 1.5f, isAura: false);
            wPistol.hackJobDamageMult = 2.10f;
            wPistol.hackJobCooldownMult = 1.35f; // slower, heavier fireball shots
            wPistol.hackJobProjectileSpeedMult = 0.52f; // noticeably slower fireball projectiles
            wPistol.hackJobRangeMult = 1.15f;
            wPistol.hackJobExplosionRadius = 2.9f;
            wPistol.hackJobBurnDps = 10f;
            wPistol.hackJobBurnDuration = 2.4f;

            // 3. Brass Knuckles -> Guns Goro (ITEM, + Guns Trikimbo Lv4+)
            var wKnuckles = AddWeapon(WeaponId.BrassKnuckles, WeaponBehaviorKind.MeleeArc, "Brass Knuckles",
                "Melee punch combo! Short range, high DPS, slams an arc right in front of you.",
                new Color(0.96f, 0.78f, 0.22f),
                dmg: 22f, cd: 0.36f, range: 3.8f, projSpd: 0f, size: 1.0f, kb: 9.5f,
                projs: 1, bounces: 0, pierce: 99, spread: 115f, isAura: false);

            // 4. Sniper -> Double Barrel Barrette (weapon)
            var wSniper = AddWeapon(WeaponId.Sniper, WeaponBehaviorKind.Sniper, "Sniper",
                "Slow, huge-damage bolt-action rifle that pierces 1 zombie cleanly.",
                new Color(0.95f, 0.72f, 0.35f),
                dmg: 58f, cd: 1.25f, range: 30f, projSpd: 62f, size: 1.0f, kb: 8.5f,
                projs: 1, bounces: 0, pierce: 1, spread: 0.5f, isAura: false);
            wSniper.hackJobDamageMult = 1.55f;
            wSniper.hackJobCooldownMult = 0.62f; // alternating twin barrels fire noticeably quicker!
            wSniper.hackJobProjectileSpeedMult = 1.18f;
            wSniper.hackJobRangeMult = 1.20f;
            wSniper.hackJobPierce = 3;

            // 5. AR -> GOD'S GIFT (ITEM)
            var wAr = AddWeapon(WeaponId.AR, WeaponBehaviorKind.AutoRifle, "AR",
                "Medium-rate full-auto assault rifle with steady, controllable hallway fire.",
                new Color(0.86f, 0.90f, 0.96f),
                dmg: 14f, cd: 0.24f, range: 23f, projSpd: 48f, size: 0.95f, kb: 4.0f,
                projs: 1, bounces: 0, pierce: 0, spread: 3.5f, isAura: false);

            // 6. SMG -> HUNKY SUIT (ITEM)
            var wSmg = AddWeapon(WeaponId.SMG, WeaponBehaviorKind.Smg, "SMG",
                "Very fast bullet hose with low per-round damage and wild spray spread.",
                new Color(1.00f, 0.86f, 0.32f),
                dmg: 8.5f, cd: 0.12f, range: 17f, projSpd: 44f, size: 0.85f, kb: 2.2f,
                projs: 1, bounces: 0, pierce: 0, spread: 14.5f, isAura: false);

            // 7. Grenade Launcher -> Metal of Honor (weapon)
            var wGrenade = AddWeapon(WeaponId.GrenadeLauncher, WeaponBehaviorKind.GrenadeLauncher, "Grenade Launcher",
                "Lobbed 40mm grenade arcing into packs for a chunky AoE explosion.",
                new Color(0.42f, 0.68f, 0.34f),
                dmg: 38f, cd: 1.38f, range: 18f, projSpd: 21f, size: 1.0f, kb: 10.0f,
                projs: 1, bounces: 0, pierce: 0, spread: 4f, isAura: false);
            wGrenade.explosionRadius = 4.2f;
            wGrenade.hackJobDamageMult = 1.35f;
            wGrenade.hackJobCooldownMult = 0.82f;
            wGrenade.hackJobProjectileSpeedMult = 1.12f;
            wGrenade.hackJobRangeMult = 1.15f;
            wGrenade.hackJobExplosionRadius = 4.8f;
            wGrenade.hackJobStarBurstCount = 12;

            // 8. Flame Thrower -> Horde Hoover (weapon)
            var wFlame = AddWeapon(WeaponId.FlameThrower, WeaponBehaviorKind.FlameCone, "Flame Thrower",
                "Short blazing cone applying continuous burn damage-over-time to crowds.",
                new Color(1.00f, 0.44f, 0.10f),
                dmg: 8.5f, cd: 0.15f, range: 7.8f, projSpd: 18f, size: 1.0f, kb: 1.2f,
                projs: 1, bounces: 0, pierce: 99, spread: 46f, isAura: false);
            wFlame.burnDps = 10f;
            wFlame.burnDuration = 2.8f;
            wFlame.hackJobDamageMult = 1.30f;
            wFlame.hackJobCooldownMult = 0.90f;
            wFlame.hackJobRangeMult = 1.38f;
            wFlame.hackJobSpreadAngle = 56f;
            wFlame.hackJobBurnDps = 16f;
            wFlame.hackJobBurnDuration = 3.5f;
            wFlame.hackJobPullStrength = 17.5f;

            // 9. Chastity Belt -> NanoTech (ITEM)
            var wChastity = AddWeapon(WeaponId.ChastityBelt, WeaponBehaviorKind.DefensiveAura, "Chastity Belt",
                "Defensive aura weapon: pulsing iron ring around you damages & blasts away touchers.",
                new Color(0.76f, 0.82f, 0.92f),
                dmg: 15f, cd: 0.56f, range: 3.9f, projSpd: 0f, size: 1.0f, kb: 12.5f,
                projs: 1, bounces: 0, pierce: 99, spread: 360f, isAura: true);

            // --- 9 HACKJOB CATALYST ITEMS (each has a small passive effect before forging!) ---
            AddCatalyst(ItemId.SilverSpraypaint, "Silver Spraypaint",
                "+22 Max HP. (Comes with a trusty brown paper bag. Witness me!)",
                Rarity.Common, new Color(0.82f, 0.86f, 0.92f), WeaponId.Shotgun, 22f);

            AddCatalyst(ItemId.Gunpowder, "Gunpowder",
                "+9% All Weapon Damage. Freshly scooped black powder pouch.",
                Rarity.Common, new Color(0.32f, 0.34f, 0.40f), WeaponId.Pistol, 0.09f);

            AddCatalyst(ItemId.ExtraFinger, "Extra Finger",
                "+10% Attack Speed. A spare cartoon trigger finger — don't ask where you found it.",
                Rarity.Decent, new Color(0.98f, 0.78f, 0.66f), WeaponId.Sniper, 0.10f);

            AddCatalyst(ItemId.RedHat, "Red Hat",
                "+8% Luck. Bold crimson mall cap with suspiciously lucky vibes.",
                Rarity.Common, new Color(0.95f, 0.18f, 0.20f), WeaponId.AR, 0.08f);

            AddCatalyst(ItemId.Bong, "Bong",
                "+16 Max HP & +5% Armor. Suspiciously pristine glass souvenir.",
                Rarity.Decent, new Color(0.32f, 0.88f, 0.72f), WeaponId.SMG, 16f, 0.05f);

            AddCatalyst(ItemId.BlackwaterContract, "Blackwater Contract",
                "+14% Elite/Boss Damage & +12% Gold Gain. Signed in mall food-court ketchup.",
                Rarity.Good, new Color(0.92f, 0.86f, 0.70f), WeaponId.GrenadeLauncher, 0.14f, 0.12f);

            AddCatalyst(ItemId.Vacuum, "Vacuum",
                "+25% Pickup Radius. Upright appliance-aisle floor sucker.",
                Rarity.Common, new Color(0.88f, 0.26f, 0.26f), WeaponId.FlameThrower, 1.35f);

            AddCatalyst(ItemId.BedBugs, "Bed Bugs",
                "+6 Thorns & +10% Knockback. Unopened mattress-store specimen jar.",
                Rarity.Common, new Color(0.68f, 0.32f, 0.22f), WeaponId.ChastityBelt, 6f, 0.10f);

            AddCatalyst(ItemId.GunsTrikimbo, "Guns Trikimbo",
                "Sprouts a 3rd gut arm visibly holding & firing a live copy of your weapon (+8% extra-arm dmg/lv)!",
                Rarity.Good, new Color(0.45f, 0.88f, 0.22f), WeaponId.BrassKnuckles, 0.08f);

            // --- 6 KEPT NON-HACKJOB UTILITY ITEMS ---
            AddItem(ItemId.EnergySlushie, "Neon Energy Slushie",
                "+12% Move Speed & stronger ramp slide boost.",
                Rarity.Common, new Color(0.20f, 0.95f, 0.78f), 1.05f, 0.16f);

            AddItem(ItemId.CouponBook, "Mall Coupon Book",
                "+22% XP & Gold Gain.",
                Rarity.Decent, new Color(0.98f, 0.82f, 0.24f), 0.22f, 0.22f);

            AddItem(ItemId.BerryBlastSmoothie, "Berry Blast Smoothie",
                "+14% Attack Speed & +10% Move Speed per level. Pure sugar-rush octane!",
                Rarity.Good, new Color(0.84f, 0.18f, 0.46f), 0.14f, 0.10f);

            AddItem(ItemId.NitroCartWheels, "Nitro Cart Wheels",
                "+35% Airborne Damage, +20% Slide Boost & -30% Fall Damage. Built for daring 2F drops!",
                Rarity.Nice, new Color(0.24f, 0.92f, 1.00f), 0.35f, 0.20f, 0.30f);

            AddItem(ItemId.GoldenBuffet, "THE GOLDEN BUFFET",
                "+1/+2 Projectiles, +22% Damage & +18% Attack Speed!",
                Rarity.OhWow, new Color(1.00f, 0.84f, 0.16f), 0.22f, 0.18f);

            AddItem(ItemId.VipMallPass, "VIP Mall Pass",
                "+2 Instant Levels, +28% Luck, +14% Damage & Move Speed!",
                Rarity.OhWow, new Color(1.00f, 0.72f, 0.20f), 0.28f, 0.14f, 0.95f);

            // --- 4 WEAPON + CATALYST -> ITEM HACKJOB EVOLVED ITEMS ---
            // HUNKY SUIT: deliberate user-requested slow HP regen exception (~0.5 HP/s at Lv1) + decent armor
            AddHackJobItem(ItemId.HunkySuit, "HUNKY SUIT",
                "HACKJOB ITEM: Slowly regenerates HP (~0.5 HP/s at Lv1, scales w/ upgrades) + +18% Armor! Food Courts still main heal.",
                new Color(0.32f, 0.92f, 0.56f), primary: 0.50f, secondary: 0.18f, tertiary: 25f);

            // NanoTech: regenerating shield + thorns
            AddHackJobItem(ItemId.NanoTech, "NanoTech",
                "HACKJOB ITEM: Regenerating Energy Shield (+45 Shield at Lv1) + heavy Thorns (+18) blasting touchers!",
                new Color(0.22f, 0.92f, 1.00f), primary: 45f, secondary: 18f, tertiary: 8f);

            // GOD'S GIFT: diaper baby companion with halo & pistol; upgrades boost crawl speed/fire rate/dmg & lucky upgrades add extra babies!
            AddHackJobItem(ItemId.GodsGift, "GOD'S GIFT",
                "HACKJOB ITEM: Diaper baby companion with a halo & pistol! Crawls after you & shoots zombies; upgrades boost speed/fire/dmg & LUCKY upgrades add extra babies!",
                new Color(1.00f, 0.88f, 0.36f), primary: GodsGiftBaseDamage, secondary: GodsGiftBaseCrawlSpeed, tertiary: GodsGiftBaseCooldown);

            // Guns Goro: 4 arms copying BOTH weapons!
            AddHackJobItem(ItemId.GunsGoro, "Guns Goro",
                "HACKJOB ITEM: 4 Arms! Copies BOTH of your equipped weapons into a lower pair of arms (+10% extra-arm dmg/lv)!",
                new Color(1.00f, 0.56f, 0.16f), primary: 0.10f, secondary: 0.12f, tertiary: 0.18f);

            // --- 9 AUTHORITATIVE HACKJOB RECIPES (Spec 022: Stage-Paced — Base Weapon Lv.5+ & Catalyst Lv.3+; Guns Goro Lv.5+/Lv.4+) ---
            // Weapon -> Weapon (5)
            AddWeaponHackJobRecipe(WeaponId.Shotgun, ItemId.SilverSpraypaint, MinHackJobWeaponLevel, MinHackJobCatalystLevel,
                "Dragon's Breath Shotgun",
                "HACKJOB WEAPON: Incendiary buckshot cone igniting zombies & leaving blazing ember pools! Starts Lv.1.",
                new Color(1.00f, 0.34f, 0.06f));

            AddWeaponHackJobRecipe(WeaponId.Pistol, ItemId.Gunpowder, MinHackJobWeaponLevel, MinHackJobCatalystLevel,
                "Pistol +PP",
                "HACKJOB WEAPON: Launches large, slower fireball projectiles that detonate in a fiery blast! Starts Lv.1.",
                new Color(1.00f, 0.48f, 0.10f));

            AddWeaponHackJobRecipe(WeaponId.Sniper, ItemId.ExtraFinger, MinHackJobWeaponLevel, MinHackJobCatalystLevel,
                "Double Barrel Barrette",
                "HACKJOB WEAPON: Higher damage, pierces 3 zombies, alternates twin heavy barrels! Starts Lv.1.",
                new Color(1.00f, 0.26f, 0.36f));

            AddWeaponHackJobRecipe(WeaponId.GrenadeLauncher, ItemId.BlackwaterContract, MinHackJobWeaponLevel, MinHackJobCatalystLevel,
                "Metal of Honor",
                "HACKJOB WEAPON: China Lake launcher! Exploding grenades burst into Chinese throwing stars in all directions! Starts Lv.1.",
                new Color(0.98f, 0.78f, 0.18f));

            AddWeaponHackJobRecipe(WeaponId.FlameThrower, ItemId.Vacuum, MinHackJobWeaponLevel, MinHackJobCatalystLevel,
                "Horde Hoover",
                "HACKJOB WEAPON: Swirling vacuum-flame cone PULLS zombies toward you while torching them! Starts Lv.1.",
                new Color(0.28f, 0.86f, 1.00f));

            // Weapon + Catalyst -> ITEM (4) — consumes BOTH weapon (frees weapon slot) & catalyst (frees item slot)
            AddItemResultHackJobRecipe(WeaponId.SMG, ItemId.Bong, MinHackJobWeaponLevel, MinHackJobCatalystLevel, ItemId.HunkySuit);
            AddItemResultHackJobRecipe(WeaponId.ChastityBelt, ItemId.BedBugs, MinHackJobWeaponLevel, MinHackJobCatalystLevel, ItemId.NanoTech);
            AddItemResultHackJobRecipe(WeaponId.AR, ItemId.RedHat, MinHackJobWeaponLevel, MinHackJobCatalystLevel, ItemId.GodsGift);
            AddItemResultHackJobRecipe(WeaponId.BrassKnuckles, ItemId.GunsTrikimbo, GunsGoroWeaponLevel, GunsGoroCatalystLevel, ItemId.GunsGoro);

            // --- 11 SLOT-FREE SMALL STACKABLE PICKUPS ("Snacks & Trinkets" — from store chests!) ---
            AddPickup(PickupId.SnackCrumbs, "Snack Crumbs", "+DMG",
                "Tiny +2.5% Weapon Damage per stack (rarity-scaled).",
                new Color(0.96f, 0.74f, 0.32f), baseVal: 0.025f, weight: 1.2f);

            AddPickup(PickupId.SneakerLace, "Sneaker Lace", "+SPD",
                "Tiny +2% Move Speed per stack (rarity-scaled).",
                new Color(0.32f, 0.86f, 1.00f), baseVal: 0.020f, weight: 1.1f);

            AddPickup(PickupId.LuckyPenny, "Lucky Penny", "+LUCK",
                "Tiny +3% Luck per stack (rarity-scaled).",
                new Color(0.88f, 0.56f, 0.28f), baseVal: 0.030f, weight: 1.1f);

            AddPickup(PickupId.RubberBand, "Rubber Band", "+ASPD",
                "Tiny +2.5% Attack Speed per stack (rarity-scaled).",
                new Color(0.94f, 0.82f, 0.44f), baseVal: 0.025f, weight: 1.2f);

            AddPickup(PickupId.MallMapScrap, "Mall Map Scrap", "+MAG",
                "Tiny +0.40u Pickup Radius per stack (rarity-scaled).",
                new Color(0.56f, 0.90f, 0.64f), baseVal: 0.40f, weight: 1.0f);

            AddPickup(PickupId.BandAidBox, "Band-Aid Box", "+MaxHP",
                "Tiny +5 Max HP per stack (rarity-scaled, NO heal).",
                new Color(0.98f, 0.62f, 0.58f), baseVal: 5.0f, weight: 1.1f);

            AddPickup(PickupId.ShinyButton, "Shiny Button", "+CRIT",
                "Tiny +1.5% Crit Chance per stack (rarity-scaled).",
                new Color(0.98f, 0.88f, 0.32f), baseVal: 0.015f, weight: 1.1f);

            AddPickup(PickupId.GumWad, "Gum Wad", "+KB",
                "Tiny +3% Knockback per stack (rarity-scaled).",
                new Color(1.00f, 0.48f, 0.72f), baseVal: 0.030f, weight: 1.0f);

            // 3 Mild weapon-like passives (slot-free, intentionally weak & tunable!)
            AddPickup(PickupId.TinyOrbitingFork, "Tiny Orbiting Fork", "ORBIT",
                "Mild passive: tiny orbiting cafeteria fork pokes nearby zombies.",
                new Color(0.84f, 0.88f, 0.94f), baseVal: 4.5f, secVal: 2.65f, tertVal: 0.24f, passive: true, weight: 0.65f);

            AddPickup(PickupId.PartyPopper, "Party Popper", "POP!",
                "Mild passive: occasional small confetti burst around you.",
                new Color(1.00f, 0.36f, 0.82f), baseVal: 7.0f, secVal: 5.2f, tertVal: 3.6f, passive: true, weight: 0.65f);

            AddPickup(PickupId.MiniMouseTrap, "Mini Mouse-Trap", "SNAP",
                "Mild passive: periodically drops a tiny mouse-trap under your feet.",
                new Color(0.82f, 0.60f, 0.30f), baseVal: 9.5f, secVal: 5.6f, tertVal: 1.3f, passive: true, weight: 0.65f);

            // --- 7 STAT TOMES ---
            Tomes.Add(new StatTomeData { id = StatTomeId.LeadTome, displayName = "Lead Seasoning Tome", description = "Boosts all weapon Damage.", color = new Color(1.0f, 0.38f, 0.25f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.TriggerFingerTome, displayName = "Trigger Finger Tome", description = "Boosts all weapon Attack Speed.", color = new Color(1.0f, 0.82f, 0.22f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.QuantityTome, displayName = "Second Helping Tome", description = "Adds +1 Projectile Count to every weapon.", color = new Color(0.32f, 0.88f, 1.0f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.CardioTome, displayName = "Mall Walker Tome", description = "Boosts Move Speed & Slide Boost.", color = new Color(0.38f, 0.96f, 0.56f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.ThiccTome, displayName = "Buffet Plate Tome", description = "Boosts Max HP & Armor.", color = new Color(0.96f, 0.44f, 0.64f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.MagnetTome, displayName = "Hoover Tome", description = "Boosts Pickup Radius & XP Gain.", color = new Color(0.74f, 0.48f, 1.0f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.CritTome, displayName = "Chef's Kiss Tome", description = "Boosts Crit Chance & Crit Damage.", color = new Color(1.0f, 0.62f, 0.18f) });

            // --- 8 SECURITY ROOM STOREFRONT RENTALS (Permanent Meta Upgrades Lv.0-5, Spec 025 RC v1.0) ---
            AddStorefront(StorefrontId.ShoeShop, "shoe_shop", "Shoe Shop",
                "+2.5% Speed/lv", "+2.5% Move Speed per level (cap +12.5%).",
                new Color(0.18f, 0.84f, 0.98f), baseCost: 50, costStep: 40, perkPerLevel: 0.025f);
            AddStorefront(StorefrontId.VitaminShop, "vitamin_shop", "Vitamin Shop",
                "+6 Max HP/lv", "+6 Max HP per level (cap +30, no free heal).",
                new Color(0.34f, 0.86f, 0.30f), baseCost: 50, costStep: 40, perkPerLevel: 6f);
            AddStorefront(StorefrontId.MallGym, "mall_gym", "Mall Gym",
                "+3% DMG/lv", "+3% Weapon Damage per level (cap +15%).",
                new Color(1.00f, 0.34f, 0.28f), baseCost: 60, costStep: 45, perkPerLevel: 0.03f);
            AddStorefront(StorefrontId.Pharmacy, "pharmacy", "Pharmacy",
                "+Food at Lv2/4", "+1 Food Court heal item at Lv.2 & Lv.4 (cap +2).",
                new Color(0.20f, 0.92f, 0.72f), baseCost: 65, costStep: 50, perkPerLevel: 1f);
            AddStorefront(StorefrontId.Arcade, "arcade", "Arcade",
                "+3% XP/lv", "+3% XP Gain per level (cap +15%).",
                new Color(0.76f, 0.36f, 1.00f), baseCost: 55, costStep: 42, perkPerLevel: 0.03f);
            AddStorefront(StorefrontId.PawnShop, "pawn_shop", "Pawn Shop",
                "+3% Luck/lv", "+3% Luck for better rarities per level (cap +15%).",
                new Color(1.00f, 0.80f, 0.20f), baseCost: 55, costStep: 42, perkPerLevel: 0.03f);
            AddStorefront(StorefrontId.MallOffice, "mall_office", "Mall Office",
                "+Reroll/Banish", "+1 Reroll at Lv.1/3/5 & +1 Banish at Lv.2/4 (cap +3/+2).",
                new Color(0.34f, 0.66f, 1.00f), baseCost: 75, costStep: 55, perkPerLevel: 1f);
            AddStorefront(StorefrontId.SecurityDesk, "security_desk", "Security Desk",
                "+15% Bucks/lv", "+15% Mall Bucks payout (cap +75%) & +10% Boss Bounty/lv.",
                new Color(0.24f, 0.86f, 0.46f), baseCost: 70, costStep: 55, perkPerLevel: 0.15f);

            // --- 12 SHIFT CHECKLIST CHALLENGES (Spec 025 RC v1.0 — Mall Bucks & Character Unlocks!) ---
            AddShiftChallenge("splat_2f_15", "2F Splat Squad", "Splat 15 Zombies off 2F railings", 15, 140, true, CharacterId.JanitorLou);
            AddShiftChallenge("breach_all_4", "Full Black Friday", "Breach all 4 Exterior Doors in one run", 4, 180, true, CharacterId.BoomerBob);
            AddShiftChallenge("forge_any_hackjob", "Mall Tinkerer", "Forge your first HackJob", 1, 100);
            AddShiftChallenge("forge_3_hackjobs_run", "Master Tinkerer", "Forge 3 HackJobs in a single run", 3, 250);
            AddShiftChallenge("reach_stage_2", "Midnight Shopper", "Reach Stage 2 (Black Friday Night Mall)", 1, 160, true, CharacterId.NyxGoth);
            AddShiftChallenge("beat_stage_4", "Employee of the Month", "Beat Stage 4 (Defeat The Shift Warden)", 1, 320);
            AddShiftChallenge("smash_25_windows", "Window Shopper", "Smash 25 Storefront Display Windows", 25, 130);
            AddShiftChallenge("park_3_segways", "Valet Patrol", "Ride & park 3 Mall Cop Segways", 3, 120, true, CharacterId.OfficerPaul);
            AddShiftChallenge("slay_mastermind", "Overtime Crusher", "Slay an Overtime Mastermind", 1, 220);
            AddShiftChallenge("no_food_stage1", "Fasting Shift", "Clear Stage 1 eating 0 Food Court meals", 1, 200);
            AddShiftChallenge("kill_500_total", "Cleanup on Aisle 5", "Kill 500 Total Zombies across runs", 500, 150);
            AddShiftChallenge("kill_2500_total", "Mall Exterminator", "Kill 2,500 Total Zombies across runs", 2500, 350);

            // --- 4 DISTINCT MALL BIOMES / STAGES (Spec 021) ---
            PopulateStageBiomes();
        }

        private void PopulateStageBiomes()
        {
            StageBiomes.Clear();
            _biomeByType.Clear();

            // Stage 1 — Classic 90s Mall (Willamette Plaza)
            AddStageBiome(new StageBiomeConfig
            {
                stageIndex = 1,
                biomeType = MallBiomeType.ClassicMall,
                biomeKey = "CLASSIC_MALL",
                displayName = "Classic 90s Mall",
                shortName = "WILLAMETTE",
                subtitle = "Willamette Plaza",
                shutterMaxHp = 360f,
                zombieHpMult = 1.0f,
                zombieDamageMult = 1.0f,
                zombieSpeedMult = 1.0f,
                stageBossName = "THE MALL MANAGER",
                stageBossTitle = "Megaphone Enforcer",
                stageBossTagline = "NO REFUNDS!",
                stageBossBaseHp = 1950f,
                stageBossDamage = 28f,
                stageBossScale = 2.95f,
                stageBossColor = new Color(0.50f, 0.10f, 0.18f),
                floorTint = new Color(0.941f, 0.949f, 0.961f),
                atriumInlayTint = new Color(0.965f, 0.960f, 0.942f),
                runnerNsTint = new Color(0.955f, 0.950f, 0.942f),
                runnerEwTint = new Color(0.940f, 0.955f, 0.968f),
                wallTint = new Color(0.86f, 0.87f, 0.89f),
                lightTint = new Color(0.955f, 0.978f, 1.000f),
                ambientTint = new Color(0.44f, 0.47f, 0.52f),
                directionalLightColor = new Color(0.97f, 0.985f, 1.00f),
                directionalLightIntensity = 1.22f,
                ceilingFixtureColor = new Color(0.96f, 0.985f, 1.00f),
                accentColor = new Color(0.24f, 0.84f, 1.00f),
                floorSmoothness = 0.68f,
                ceilingStripIntensity = 0.66f,
                shutterSlatLight = new Color(0.58f, 0.62f, 0.68f),
                shutterSlatDark = new Color(0.42f, 0.46f, 0.52f),
                shutterHazardColor = new Color(1.00f, 0.70f, 0.10f),
                exteriorSkyColor = new Color(0.44f, 0.78f, 1.00f),
                exteriorHorizonColor = new Color(0.74f, 0.91f, 1.00f),
                exteriorLightIntensity = 3.1f
            });

            // Stage 2 — Black Friday Night Mall
            AddStageBiome(new StageBiomeConfig
            {
                stageIndex = 2,
                biomeType = MallBiomeType.BlackFriday,
                biomeKey = "BLACK_FRIDAY",
                displayName = "Black Friday Night Mall",
                shortName = "BLACK FRIDAY",
                subtitle = "Midnight Doorbuster",
                shutterMaxHp = 560f,
                zombieHpMult = 1.55f,
                zombieDamageMult = 1.25f,
                zombieSpeedMult = 1.12f,
                stageBossName = "BLACK FRIDAY MEGA-SANTA",
                stageBossTitle = "Gift-Bomb Juggernaut",
                stageBossTagline = "DOORBUSTER!",
                stageBossBaseHp = 3400f,
                stageBossDamage = 36f,
                stageBossScale = 3.20f,
                stageBossColor = new Color(0.84f, 0.10f, 0.16f),
                floorTint = new Color(0.88f, 0.90f, 0.95f),
                atriumInlayTint = new Color(0.92f, 0.88f, 0.86f),
                runnerNsTint = new Color(0.90f, 0.82f, 0.84f),
                runnerEwTint = new Color(0.86f, 0.88f, 0.95f),
                wallTint = new Color(0.76f, 0.78f, 0.85f),
                lightTint = new Color(0.76f, 0.86f, 1.00f),
                ambientTint = new Color(0.30f, 0.36f, 0.48f),
                directionalLightColor = new Color(0.78f, 0.86f, 1.00f),
                directionalLightIntensity = 1.08f,
                ceilingFixtureColor = new Color(1.00f, 0.90f, 0.68f),
                accentColor = new Color(0.92f, 0.16f, 0.22f),
                floorSmoothness = 0.72f,
                ceilingStripIntensity = 0.62f,
                shutterSlatLight = new Color(0.54f, 0.50f, 0.56f),
                shutterSlatDark = new Color(0.36f, 0.34f, 0.42f),
                shutterHazardColor = new Color(0.96f, 0.20f, 0.24f),
                exteriorSkyColor = new Color(0.10f, 0.16f, 0.34f),
                exteriorHorizonColor = new Color(0.20f, 0.28f, 0.50f),
                exteriorLightIntensity = 1.85f
            });

            // Stage 3 — Abandoned / Flooded Dead Mall
            AddStageBiome(new StageBiomeConfig
            {
                stageIndex = 3,
                biomeType = MallBiomeType.FloodedMall,
                biomeKey = "FLOODED_MALL",
                displayName = "Abandoned Flooded Mall",
                shortName = "FLOODED",
                subtitle = "Dead Mall Concourse",
                shutterMaxHp = 820f,
                zombieHpMult = 2.35f,
                zombieDamageMult = 1.55f,
                zombieSpeedMult = 1.24f,
                stageBossName = "MAINTENANCE COLOSSUS",
                stageBossTitle = "Hazmat Boiler Giant",
                stageBossTagline = "CLEANUP ON ALL AISLES!",
                stageBossBaseHp = 5800f,
                stageBossDamage = 46f,
                stageBossScale = 3.35f,
                stageBossColor = new Color(0.96f, 0.78f, 0.12f),
                floorTint = new Color(0.82f, 0.87f, 0.86f),
                atriumInlayTint = new Color(0.78f, 0.84f, 0.82f),
                runnerNsTint = new Color(0.76f, 0.83f, 0.81f),
                runnerEwTint = new Color(0.74f, 0.84f, 0.85f),
                wallTint = new Color(0.68f, 0.75f, 0.74f),
                lightTint = new Color(0.60f, 0.92f, 0.88f),
                ambientTint = new Color(0.24f, 0.36f, 0.38f),
                directionalLightColor = new Color(0.66f, 0.90f, 0.88f),
                directionalLightIntensity = 0.94f,
                ceilingFixtureColor = new Color(0.56f, 0.96f, 0.90f),
                accentColor = new Color(0.22f, 0.88f, 0.78f),
                floorSmoothness = 0.74f,
                ceilingStripIntensity = 0.54f,
                shutterSlatLight = new Color(0.46f, 0.52f, 0.50f),
                shutterSlatDark = new Color(0.30f, 0.36f, 0.34f),
                shutterHazardColor = new Color(0.86f, 0.58f, 0.12f),
                exteriorSkyColor = new Color(0.18f, 0.28f, 0.32f),
                exteriorHorizonColor = new Color(0.32f, 0.44f, 0.46f),
                exteriorLightIntensity = 1.55f
            });

            // Stage 4 — Employees-Only Backrooms Wing
            AddStageBiome(new StageBiomeConfig
            {
                stageIndex = 4,
                biomeType = MallBiomeType.BackroomsWing,
                biomeKey = "BACKROOMS_WING",
                displayName = "Backrooms Wing",
                shortName = "BACKROOMS",
                subtitle = "Employees Only — Level B1",
                shutterMaxHp = 1150f,
                zombieHpMult = 3.40f,
                zombieDamageMult = 1.95f,
                zombieSpeedMult = 1.36f,
                stageBossName = "THE SHIFT WARDEN",
                stageBossTitle = "Armored Security Overlord",
                stageBossTagline = "OVERTIME FOREVER!",
                stageBossBaseHp = 9200f,
                stageBossDamage = 58f,
                stageBossScale = 3.55f,
                stageBossColor = new Color(0.16f, 0.19f, 0.24f),
                floorTint = new Color(0.84f, 0.78f, 0.48f),
                atriumInlayTint = new Color(0.88f, 0.80f, 0.44f),
                runnerNsTint = new Color(0.80f, 0.73f, 0.42f),
                runnerEwTint = new Color(0.82f, 0.75f, 0.44f),
                wallTint = new Color(0.86f, 0.78f, 0.44f),
                lightTint = new Color(1.00f, 0.92f, 0.56f),
                ambientTint = new Color(0.46f, 0.41f, 0.22f),
                directionalLightColor = new Color(1.00f, 0.90f, 0.58f),
                directionalLightIntensity = 1.06f,
                ceilingFixtureColor = new Color(1.00f, 0.94f, 0.62f),
                accentColor = new Color(1.00f, 0.78f, 0.16f),
                floorSmoothness = 0.54f,
                ceilingStripIntensity = 0.72f,
                shutterSlatLight = new Color(0.34f, 0.38f, 0.44f),
                shutterSlatDark = new Color(0.20f, 0.23f, 0.28f),
                shutterHazardColor = new Color(1.00f, 0.76f, 0.10f),
                exteriorSkyColor = new Color(0.26f, 0.22f, 0.10f),
                exteriorHorizonColor = new Color(0.44f, 0.38f, 0.16f),
                exteriorLightIntensity = 1.40f
            });
        }

        private void AddStageBiome(StageBiomeConfig cfg)
        {
            if (cfg == null) return;
            StageBiomes.Add(cfg);
            _biomeByType[cfg.biomeType] = cfg;
        }

        private void AddStorefront(StorefrontId id, string key, string name, string perkShort, string perkDesc,
            Color accent, int baseCost, int costStep, float perkPerLevel)
        {
            var sf = new StorefrontUpgradeData
            {
                id = id,
                key = key,
                displayName = name,
                perkShort = perkShort,
                perkDescription = perkDesc,
                accentColor = accent,
                maxLevel = 5,
                baseCost = baseCost,
                costStep = costStep,
                perkPerLevel = perkPerLevel
            };
            Storefronts.Add(sf);
            _storefrontById[id] = sf;
            _storefrontByKey[key] = sf;
        }

        private void AddShiftChallenge(string id, string title, string desc, int target, int rewardBucks,
            bool hasCharUnlock = false, CharacterId unlocksChar = CharacterId.ChefBuck)
        {
            var ch = new ShiftChallengeData
            {
                id = id,
                title = title,
                description = desc,
                targetCount = target,
                rewardBucks = rewardBucks,
                hasCharacterUnlock = hasCharUnlock,
                unlocksCharacter = unlocksChar
            };
            ShiftChallenges.Add(ch);
            _challengeById[id] = ch;
        }

        private void AddChar(CharacterId id, string name, string title, string bio, WeaponId startWeapon,
            string buffName, string buffDesc, Color primary, Color accent, float hp, float spd, float armor, int extraJumps, float crit,
            string modelPath = "", string modelTexPath = "", string portraitPath = "",
            float baseCritDmg = 1.80f, bool starterUnlocked = true, int unlockCostBucks = 0,
            string unlockChallengeId = "", string unlockReqText = "")
        {
            var c = ScriptableObject.CreateInstance<CharacterData>();
            c.id = id; c.displayName = name; c.title = title; c.cheekyBio = bio;
            c.startingWeapon = startWeapon; c.uniqueBuffName = buffName; c.uniqueBuffDescription = buffDesc;
            c.primaryColor = primary; c.accentColor = accent;
            c.baseMaxHp = hp; c.baseMoveSpeed = spd; c.baseArmor = armor;
            c.baseExtraJumps = extraJumps; c.baseCritChance = crit;
            c.baseCritDamage = baseCritDmg;
            c.starterUnlocked = starterUnlocked;
            c.unlockCostBucks = unlockCostBucks;
            c.unlockChallengeId = unlockChallengeId;
            c.unlockRequirementText = unlockReqText;
            c.modelResourcePath = modelPath;
            c.modelTexturePath = modelTexPath;
            c.portraitResourcePath = portraitPath;
            Characters.Add(c);
            _charMap[id] = c;
        }

        private WeaponData AddWeapon(WeaponId id, WeaponBehaviorKind behavior, string name, string desc, Color tint,
            float dmg, float cd, float range, float projSpd, float size, float kb,
            int projs, int bounces, int pierce, float spread, bool isAura)
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.id = id;
            w.behavior = behavior;
            w.displayName = name;
            w.description = desc;
            w.tintColor = tint;
            w.baseDamage = dmg;
            w.baseCooldown = cd;
            w.baseRange = range;
            w.baseProjectileSpeed = projSpd;
            w.baseSize = size;
            w.baseKnockback = kb;
            w.baseProjectiles = projs;
            w.baseBounces = bounces;
            w.basePierce = pierce;
            w.spreadAngle = spread;
            w.isAura = isAura;
            Weapons.Add(w);
            _weaponMap[id] = w;
            return w;
        }

        private void AddCatalyst(ItemId id, string name, string desc, Rarity rarity, Color color, WeaponId pairsWith,
            float primary = 0f, float secondary = 0f, float tertiary = 0f)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.id = id; item.displayName = name; item.description = desc;
            item.rarity = rarity; item.iconColor = color;
            item.isHackJobCatalyst = true; item.pairsWithWeapon = pairsWith;
            item.isHackJobItem = false;
            item.primaryValue = primary; item.secondaryValue = secondary; item.tertiaryValue = tertiary;
            Items.Add(item);
            _itemMap[id] = item;
        }

        private void AddItem(ItemId id, string name, string desc, Rarity rarity, Color color,
            float primary = 0f, float secondary = 0f, float tertiary = 0f)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.id = id; item.displayName = name; item.description = desc;
            item.rarity = rarity; item.iconColor = color;
            item.isHackJobCatalyst = false;
            item.isHackJobItem = false;
            item.primaryValue = primary; item.secondaryValue = secondary; item.tertiaryValue = tertiary;
            Items.Add(item);
            _itemMap[id] = item;
        }

        private void AddHackJobItem(ItemId id, string name, string desc, Color color,
            float primary = 0f, float secondary = 0f, float tertiary = 0f)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.id = id; item.displayName = name; item.description = desc;
            item.rarity = Rarity.OhWow; item.iconColor = color;
            item.isHackJobCatalyst = false;
            item.isHackJobItem = true;
            item.primaryValue = primary; item.secondaryValue = secondary; item.tertiaryValue = tertiary;
            Items.Add(item);
            _itemMap[id] = item;
        }

        private void AddWeaponHackJobRecipe(WeaponId weaponId, ItemId catalystId, int reqWeaponLv, int reqCatLv,
            string resultName, string resultDesc, Color resultColor)
        {
            var r = new HackJobRecipe
            {
                weaponId = weaponId,
                catalystItemId = catalystId,
                requiredWeaponLevel = reqWeaponLv,
                requiredCatalystLevel = reqCatLv,
                resultKind = HackJobResultKind.Weapon,
                resultName = resultName,
                resultDescription = resultDesc,
                resultColor = resultColor
            };
            HackJobs.Add(r);
            _recipeByWeapon[weaponId] = r;
            _recipeByCatalyst[catalystId] = r;

            var w = _weaponMap[weaponId];
            w.catalystItem = catalystId;
            w.requiredWeaponLevel = reqWeaponLv;
            w.requiredItemLevel = reqCatLv;
            w.hackJobResultKind = HackJobResultKind.Weapon;
            w.hackJobName = resultName;
            w.hackJobDescription = resultDesc;
            w.hackJobColor = resultColor;
        }

        private void AddItemResultHackJobRecipe(WeaponId weaponId, ItemId catalystId, int reqWeaponLv, int reqCatLv, ItemId resultItemId)
        {
            var resItem = _itemMap[resultItemId];
            var r = new HackJobRecipe
            {
                weaponId = weaponId,
                catalystItemId = catalystId,
                requiredWeaponLevel = reqWeaponLv,
                requiredCatalystLevel = reqCatLv,
                resultKind = HackJobResultKind.Item,
                resultItemId = resultItemId,
                resultName = resItem.displayName,
                resultDescription = resItem.description,
                resultColor = resItem.iconColor
            };
            HackJobs.Add(r);
            _recipeByWeapon[weaponId] = r;
            _recipeByCatalyst[catalystId] = r;
            _recipeByResultItem[resultItemId] = r;

            var w = _weaponMap[weaponId];
            w.catalystItem = catalystId;
            w.requiredWeaponLevel = reqWeaponLv;
            w.requiredItemLevel = reqCatLv;
            w.hackJobResultKind = HackJobResultKind.Item;
            w.hackJobResultItem = resultItemId;
            w.hackJobName = resItem.displayName;
            w.hackJobDescription = resItem.description;
            w.hackJobColor = resItem.iconColor;
        }

        private void AddPickup(PickupId id, string name, string shortEffect, string desc, Color color,
            float baseVal, float secVal = 0f, float tertVal = 0f, bool passive = false, float weight = 1f)
        {
            var p = new PickupData
            {
                id = id,
                displayName = name,
                shortEffect = shortEffect,
                description = desc,
                iconColor = color,
                baseValue = baseVal,
                secondaryValue = secVal,
                tertiaryValue = tertVal,
                isPassiveEffect = passive,
                dropWeight = weight
            };
            Pickups.Add(p);
            _pickupMap[id] = p;
        }
    }
}
