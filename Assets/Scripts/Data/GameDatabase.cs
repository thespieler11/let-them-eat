using System.Collections.Generic;
using UnityEngine;

namespace LetThemEat.Data
{
    /// <summary>
    /// Central catalog of Characters, Grounded Weapons + HackJob Evolutions,
    /// Catalyst & Utility Items (including Silver Spraypaint w/ paper bag!), and Stat Tomes.
    /// </summary>
    public class GameDatabase
    {
        public readonly List<CharacterData> Characters = new List<CharacterData>();
        public readonly List<WeaponData> Weapons = new List<WeaponData>();
        public readonly List<ItemData> Items = new List<ItemData>();
        public readonly List<StatTomeData> Tomes = new List<StatTomeData>();

        private readonly Dictionary<CharacterId, CharacterData> _charMap = new Dictionary<CharacterId, CharacterData>();
        private readonly Dictionary<WeaponId, WeaponData> _weaponMap = new Dictionary<WeaponId, WeaponData>();
        private readonly Dictionary<ItemId, ItemData> _itemMap = new Dictionary<ItemId, ItemData>();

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

        public Rarity RollRarity(float luckBonus)
        {
            float roll = Random.value * 100f;
            float leg = Mathf.Clamp(3f + luckBonus * 14f, 3f, 25f);
            float epic = Mathf.Clamp(11f + luckBonus * 18f, 11f, 35f);
            float rare = Mathf.Clamp(24f + luckBonus * 12f, 24f, 40f);
            float uncom = 30f;

            if (roll < leg) return Rarity.Legendary;
            if (roll < leg + epic) return Rarity.Epic;
            if (roll < leg + epic + rare) return Rarity.Rare;
            if (roll < leg + epic + rare + uncom) return Rarity.Uncommon;
            return Rarity.Common;
        }

        private void PopulateDefaults()
        {
            // --- 4 CHEEKY SURVIVOR CHARACTERS ---
            AddChar(CharacterId.ChefBuck, "Chef Buck", "The Line Cook",
                "Grabbed the mall sporting-goods 12-gauge after the Food Court ran out of brisket.",
                WeaponId.PumpShotgun, "Order Up!", "+2.5% Attack Speed & +2% Knockback per level.",
                new Color(0.96f, 0.94f, 0.88f), new Color(0.95f, 0.28f, 0.22f),
                125f, 10.8f, 0.04f, 1, 0.08f);

            AddChar(CharacterId.SargeantSlaw, "Sgt. Slaw", "Mall Cop Deluxe",
                "His Segway broke, so now he patrols on pure spite, donuts, and Kevlar.",
                WeaponId.ShockBaton, "Mall Security", "+2.5% Armor & +4 Thorns/lv. Taking a hit triggers a riot knockback blast.",
                new Color(0.20f, 0.44f, 0.88f), new Color(1.00f, 0.82f, 0.16f),
                165f, 9.6f, 0.14f, 1, 0.06f);

            AddChar(CharacterId.VexSixShooter, "Vex 'Sixer'", "Arcade Rat",
                "Beat every light-gun cabinet in the arcade, then traded his tickets for a real .357.",
                WeaponId.SixShooter, "Crit Happens", "+2.5% Crit Chance & +4% Crit Damage per level.",
                new Color(0.75f, 0.22f, 0.92f), new Color(0.18f, 0.96f, 0.88f),
                100f, 11.6f, 0.0f, 1, 0.18f);

            AddChar(CharacterId.SkaterTina, "Skater Tina", "Food Court Roller",
                "Never takes off her skates. Raided the hardware store for hatchets and duct tape.",
                WeaponId.HardwareHatchet, "Meals on Wheels", "Builds bonus speed while moving/sliding. Gain extra Damage directly from current Speed!",
                new Color(1.00f, 0.42f, 0.66f), new Color(0.98f, 0.88f, 0.25f),
                108f, 12.4f, 0.0f, 2, 0.10f);

            // --- 8 GROUNDED WEAPONS + THEIR HACKJOB EVOLUTIONS ---
            AddWeapon(WeaponId.PumpShotgun, "Pump Shotgun",
                "Grounded 12-gauge pump action. Wide buckshot spread with punchy knockback to clear store doorways.",
                new Color(1.00f, 0.64f, 0.22f), 17f, 0.92f, 14f, 36f, 1.0f, 10.5f, 5, 0, 0, false, false, false,
                ItemId.SilverSpraypaint, "Dragon's Breath Shotgun",
                "HACKJOB: Duct-taped aerosol igniter blasts piercing incendiary magnesium shells & flaming puddles!",
                new Color(1.00f, 0.34f, 0.06f));

            AddWeapon(WeaponId.SixShooter, "Six-Shooter Revolver",
                "Heavy chrome .357 revolver. Fast auto-aiming shots with high crit and ricochet rounds.",
                new Color(0.92f, 0.88f, 0.68f), 24f, 0.56f, 24f, 46f, 1.0f, 4.0f, 2, 2, 0, false, false, false,
                ItemId.CarBattery, "Volt-Fanner Rail Revolver",
                "HACKJOB: Jumper-cabled .357 fans hyper-velocity electrified slugs that ricochet 5x & arc lightning!",
                new Color(0.24f, 0.92f, 1.00f));

            AddWeapon(WeaponId.ShockBaton, "Shock Baton",
                "Mall-security stun baton pulsing a 360-degree electric shock ring to stagger crowds.",
                new Color(0.40f, 0.76f, 1.00f), 16f, 0.58f, 5.4f, 0f, 1.0f, 6.5f, 1, 0, 99, true, false, false,
                ItemId.DuctTape, "Tesla Riot Pole",
                "HACKJOB: Three batons duct-taped to a broomstick — huge shock rings PLUS orbiting arc coils!",
                new Color(0.55f, 0.95f, 1.00f));

            AddWeapon(WeaponId.HardwareHatchet, "Hardware Hatchet",
                "Heavy hardware-store hatchet hurled in a spinning arc that cleaves crowds and flies back.",
                new Color(0.84f, 0.88f, 0.92f), 22f, 0.86f, 17f, 24f, 1.15f, 4.5f, 2, 0, 99, false, true, false,
                ItemId.BouncySneakers, "Chainsaw Boomerang",
                "HACKJOB: Zip-tied mini-chainsaws whip through entire hallways in a shredding storm!",
                new Color(1.00f, 0.78f, 0.14f));

            AddWeapon(WeaponId.SubmachineGun, "9mm SMG",
                "Compact mall-armory submachine gun spitting a rapid brass stream of lead.",
                new Color(1.00f, 0.86f, 0.32f), 13f, 0.24f, 20f, 44f, 0.90f, 3.2f, 1, 0, 1, false, false, false,
                ItemId.DoubleStackMag, "Twin-Taped Bullet Hose",
                "HACKJOB: Two SMGs taped side-by-side — relentless twin torrents of piercing high-crit lead!",
                new Color(1.00f, 0.50f, 0.16f));

            AddWeapon(WeaponId.HuntingRifle, "Hunting Rifle",
                "High-caliber bolt-action rifle that punches straight through entire hallway lines.",
                new Color(0.95f, 0.72f, 0.35f), 42f, 1.15f, 28f, 56f, 1.05f, 7.5f, 1, 0, 7, false, false, false,
                ItemId.CrackedBinoculars, "Anti-Materiel Mall Cannon",
                "HACKJOB: Taped-up .50-cal monster that pierces entire corridors and detonates on every hit!",
                new Color(1.00f, 0.25f, 0.35f));

            AddWeapon(WeaponId.NailGun, "Framing Nail Gun",
                "Pneumatic hardware-store nailer firing punchy volleys of steel framing spikes.",
                new Color(0.76f, 0.82f, 0.88f), 15f, 0.42f, 17f, 38f, 0.92f, 5.0f, 3, 0, 1, false, false, false,
                ItemId.RustyCrowbar, "Rebar Gatling Nailer",
                "HACKJOB: Overpressurized compressor rig launching explosive rebar salvos that shred bosses!",
                new Color(0.98f, 0.36f, 0.22f));

            AddWeapon(WeaponId.MolotovCocktail, "Molotov Cocktail",
                "Glass bottle, rag, and lawnmower gas. Lobs into dense packs leaving burning puddles.",
                new Color(1.00f, 0.42f, 0.10f), 20f, 1.25f, 16f, 18f, 1.20f, 2.5f, 1, 0, 0, false, false, true,
                ItemId.LighterFluid, "Napalm Super-Soaker",
                "HACKJOB: Pressurized blue-flame napalm blasts carpeting hallways in giant inferno pools!",
                new Color(0.24f, 0.72f, 1.00f));

            // --- 8 HACKJOB CATALYST ITEMS ---
            AddCatalyst(ItemId.SilverSpraypaint, "Silver Spraypaint",
                "+28 Max HP & heal 35 HP right now. (Comes with a trusty brown paper bag. Witness me!)",
                Rarity.Common, new Color(0.82f, 0.86f, 0.92f), WeaponId.PumpShotgun);

            AddCatalyst(ItemId.CarBattery, "12V Car Battery",
                "+15% Attack Speed across all weapons. Heavy, buzzy, and definitely OSHA-illegal.",
                Rarity.Common, new Color(0.26f, 0.84f, 1.00f), WeaponId.SixShooter);

            AddCatalyst(ItemId.DuctTape, "Heavy-Duty Duct Tape",
                "+22% Weapon Area/Size & +18% Knockback. Fixes literally anything.",
                Rarity.Common, new Color(0.76f, 0.80f, 0.86f), WeaponId.ShockBaton);

            AddCatalyst(ItemId.BouncySneakers, "Bouncy Mall Sneakers",
                "+1 Extra Mid-Air Jump & +10% Move Speed! Leap right over zombie doorway traps.",
                Rarity.Common, new Color(0.36f, 0.80f, 1.00f), WeaponId.HardwareHatchet);

            AddCatalyst(ItemId.DoubleStackMag, "Taped Double-Mag",
                "+1 Projectile Count to EVERY weapon! Two mags taped upside-down for speed.",
                Rarity.Rare, new Color(0.98f, 0.74f, 0.20f), WeaponId.SubmachineGun);

            AddCatalyst(ItemId.CrackedBinoculars, "Cracked Binoculars",
                "+14% Crit Chance & +25% Crit Damage. Taped straight onto the receiver.",
                Rarity.Rare, new Color(0.96f, 0.40f, 0.56f), WeaponId.HuntingRifle);

            AddCatalyst(ItemId.RustyCrowbar, "Rusty Prybar",
                "+18% All Weapon Damage & +30% Damage to Mall Cops & Minibosses.",
                Rarity.Rare, new Color(0.92f, 0.28f, 0.24f), WeaponId.NailGun);

            AddCatalyst(ItemId.LighterFluid, "Lighter Fluid Can",
                "+35% Pickup Radius & 18% chance on hit to ignite a fiery grease blast!",
                Rarity.Common, new Color(1.00f, 0.82f, 0.16f), WeaponId.MolotovCocktail);

            // --- BONUS UTILITY MALL ITEMS ---
            AddItem(ItemId.EnergySlushie, "Neon Energy Slushie", "+12% Move Speed & stronger ramp slide boost.", Rarity.Common, new Color(0.20f, 0.95f, 0.78f));
            AddItem(ItemId.CouponBook, "Mall Coupon Book", "+22% XP & Gold Gain.", Rarity.Common, new Color(0.98f, 0.82f, 0.24f));
            AddItem(ItemId.VampireSmoothie, "Berry Vampire Smoothie", "Heal 2 HP every 8 zombies fed lead.", Rarity.Rare, new Color(0.84f, 0.18f, 0.46f));
            AddItem(ItemId.NitroCartWheels, "Nitro Cart Wheels", "+35% Damage while airborne & +1 Extra Jump.", Rarity.Epic, new Color(0.24f, 0.92f, 1.00f));
            AddItem(ItemId.GoldenBuffet, "THE GOLDEN BUFFET", "+2 Projectiles, +28% Damage & +22% Attack Speed!", Rarity.Legendary, new Color(1.00f, 0.84f, 0.16f));
            AddItem(ItemId.VipMallPass, "VIP Mall Pass", "+2 Instant Levels, +35% Luck, +15% Damage & Move Speed!", Rarity.Legendary, new Color(1.00f, 0.72f, 0.20f));

            // --- 7 STAT TOMES ---
            Tomes.Add(new StatTomeData { id = StatTomeId.LeadTome, displayName = "Lead Seasoning Tome", description = "Boosts all weapon Damage.", color = new Color(1.0f, 0.38f, 0.25f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.TriggerFingerTome, displayName = "Trigger Finger Tome", description = "Boosts all weapon Attack Speed.", color = new Color(1.0f, 0.82f, 0.22f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.QuantityTome, displayName = "Second Helping Tome", description = "Adds +1 Projectile Count to every weapon.", color = new Color(0.32f, 0.88f, 1.0f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.CardioTome, displayName = "Mall Walker Tome", description = "Boosts Move Speed & Slide Boost.", color = new Color(0.38f, 0.96f, 0.56f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.ThiccTome, displayName = "Buffet Plate Tome", description = "Boosts Max HP, Armor & heals you.", color = new Color(0.96f, 0.44f, 0.64f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.MagnetTome, displayName = "Hoover Tome", description = "Boosts Pickup Radius & XP Gain.", color = new Color(0.74f, 0.48f, 1.0f) });
            Tomes.Add(new StatTomeData { id = StatTomeId.CritTome, displayName = "Chef's Kiss Tome", description = "Boosts Crit Chance & Crit Damage.", color = new Color(1.0f, 0.62f, 0.18f) });
        }

        private void AddChar(CharacterId id, string name, string title, string bio, WeaponId startWeapon,
            string buffName, string buffDesc, Color primary, Color accent, float hp, float spd, float armor, int extraJumps, float crit)
        {
            var c = ScriptableObject.CreateInstance<CharacterData>();
            c.id = id; c.displayName = name; c.title = title; c.cheekyBio = bio;
            c.startingWeapon = startWeapon; c.uniqueBuffName = buffName; c.uniqueBuffDescription = buffDesc;
            c.primaryColor = primary; c.accentColor = accent;
            c.baseMaxHp = hp; c.baseMoveSpeed = spd; c.baseArmor = armor;
            c.baseExtraJumps = extraJumps; c.baseCritChance = crit;
            Characters.Add(c);
            _charMap[id] = c;
        }

        private void AddWeapon(WeaponId id, string name, string desc, Color tint, float dmg, float cd,
            float range, float projSpd, float size, float kb, int projs, int bounces, int pierce,
            bool aura, bool boom, bool molotov, ItemId catalyst, string hackJobName, string hackJobDesc, Color hackJobCol)
        {
            var w = ScriptableObject.CreateInstance<WeaponData>();
            w.id = id; w.displayName = name; w.description = desc; w.tintColor = tint;
            w.baseDamage = dmg; w.baseCooldown = cd; w.baseRange = range;
            w.baseProjectileSpeed = projSpd; w.baseSize = size; w.baseKnockback = kb;
            w.baseProjectiles = projs; w.baseBounces = bounces; w.basePierce = pierce;
            w.isAura = aura; w.isBoomerang = boom; w.isMolotov = molotov;
            w.catalystItem = catalyst; w.requiredWeaponLevel = 3; w.requiredItemLevel = 1;
            w.hackJobName = hackJobName; w.hackJobDescription = hackJobDesc; w.hackJobColor = hackJobCol;
            Weapons.Add(w);
            _weaponMap[id] = w;
        }

        private void AddCatalyst(ItemId id, string name, string desc, Rarity rarity, Color color, WeaponId pairsWith)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.id = id; item.displayName = name; item.description = desc;
            item.rarity = rarity; item.iconColor = color;
            item.isHackJobCatalyst = true; item.pairsWithWeapon = pairsWith;
            Items.Add(item);
            _itemMap[id] = item;
        }

        private void AddItem(ItemId id, string name, string desc, Rarity rarity, Color color)
        {
            var item = ScriptableObject.CreateInstance<ItemData>();
            item.id = id; item.displayName = name; item.description = desc;
            item.rarity = rarity; item.iconColor = color;
            item.isHackJobCatalyst = false;
            Items.Add(item);
            _itemMap[id] = item;
        }
    }
}
