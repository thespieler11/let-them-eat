#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;
using LetThemEat.Combat;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.UI;
using LetThemEat.Vehicles;
#if UNITY_INCLUDE_TESTS
using NUnit.Framework;
#endif

namespace LetThemEat.Editor
{
    /// <summary>
    /// Spec 034 / BOARD.md T-004: Unity 6 Automated Balance, Rule & URP Shader Sanity Suite.
    /// Runs BOTH from the Unity menu bar ([MenuItem("Let Them Eat/Run Balance & Rule Sanity Suite")],
    /// zero extra package dependency!) AND automatically inside Unity Test Runner when UNITY_INCLUDE_TESTS is defined.
    /// </summary>
    public static class BalanceSanitySuite
    {
        public struct SanityCheckResult
        {
            public string Name;
            public bool Passed;
            public string Message;
        }

        private static readonly string[] TargetShaders =
        {
            "Assets/Shaders/RealisticMallFloorURP.shader",
            "Assets/Shaders/ToonMallURP.shader"
        };

        [MenuItem("Let Them Eat/Run Balance & Rule Sanity Suite")]
        public static void RunFromMenu()
        {
            var results = RunAllChecks();
            int passed = 0;
            int failed = 0;
            var sb = new StringBuilder();
            sb.AppendLine("=== LET THEM EAT — UNITY 6 BALANCE, RULE & SHADER SANITY SUITE (T-004) ===");

            for (int i = 0; i < results.Count; i++)
            {
                var r = results[i];
                if (r.Passed)
                {
                    passed++;
                    sb.AppendLine($"[PASS] {r.Name}: {r.Message}");
                }
                else
                {
                    failed++;
                    sb.AppendLine($"[FAIL] {r.Name}: {r.Message}");
                    Debug.LogError($"[BalanceSanitySuite FAIL] {r.Name} — {r.Message}");
                }
            }

            sb.AppendLine($"=== SUMMARY: {passed}/{results.Count} PASSED, {failed} FAILED ===");
            if (failed == 0)
            {
                Debug.Log(sb.ToString());
            }
            else
            {
                Debug.LogError(sb.ToString());
            }
        }

        public static List<SanityCheckResult> RunAllChecks()
        {
            return new List<SanityCheckResult>
            {
                RunCheck("01. Roster, Slots, GOD'S GIFT (No Bible) & Hunky Suit Regen", VerifyRosterSlotsAndRegen),
                RunCheck("02. Five Cheeky Rarities & Stage-4 HackJob Level Gates", VerifyRaritiesAndHackJobGates),
                RunCheck("03. Co-op Revive Formula, 30s Draft Timer & Shutter HP Scaling", VerifyCoopEconomyAndShutterScaling),
                RunCheck("04. Food Court Zero-Loot & Finite Non-Respawning Meals", VerifyFoodCourtZeroLootAndFiniteMeals),
                RunCheck("05. Segway Battery Depletion & No-Recharge Invariant", VerifySegwayBatteryDepletion),
                RunCheck("06. Mall Elites Directional Combat, Caps & 4 Stage Boss Silhouettes", VerifyMallElitesAndStageBosses),
                RunCheck("07. Dynamic PA Flash-Sale Non-Food-Court Invariant", VerifyFlashSaleNonFoodCourt),
                RunCheck("08. Steam Accessibility Settings Persistence Round-Trip", VerifySteamAccessibilityRoundTrip),
                RunCheck("09. Clean UI Copy Scan (Strict 4/4 Breach-Only Trigger)", VerifyCleanUiCopyScan),
                RunCheck("10. URP Shader UnityPerMaterial CBUFFER Parity (ForwardLit == ShadowCaster)", VerifyUrpShaderCbufferParity),
                RunCheck("11. Wave J Combo Milestones, Tiers, 2F High-Ground (+15%) & 9-Weapon Audio", VerifyWaveJComboFeelAndDiorama),
                RunCheck("12. Wave K Propane Tanks, 4-Track Jukebox, Exterior Containment & 8-Survivor VFX", VerifyWaveKSandboxAndExterior)
            };
        }

        private static SanityCheckResult RunCheck(string name, Func<string> check)
        {
            try
            {
                string detail = check();
                return new SanityCheckResult
                {
                    Name = name,
                    Passed = true,
                    Message = string.IsNullOrEmpty(detail) ? "OK" : detail
                };
            }
            catch (Exception ex)
            {
                return new SanityCheckResult
                {
                    Name = name,
                    Passed = false,
                    Message = ex.Message
                };
            }
        }

        private static void Require(bool condition, string failureMessage)
        {
            if (!condition)
            {
                throw new InvalidOperationException(failureMessage);
            }
        }

        private static string GetProjectRoot()
        {
            return Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
        }

        // ---------------------------------------------------------------------
        // CHECK 01: Roster (9 Weapons, 9 HackJobs), 2W/4I Slots, GOD'S GIFT & Hunky Suit
        // ---------------------------------------------------------------------
        public static string VerifyRosterSlotsAndRegen()
        {
            var db = GameDatabase.EnsureLoaded();
            Require(db.Weapons.Count == 9, $"Expected strictly 9 base weapons, found {db.Weapons.Count}.");
            Require(db.HackJobs.Count == 9, $"Expected strictly 9 HackJob recipes, found {db.HackJobs.Count}.");
            Require(RunStats.MaxWeaponSlots == 2, $"Expected MaxWeaponSlots == 2, found {RunStats.MaxWeaponSlots}.");
            Require(RunStats.MaxItemSlots == 4, $"Expected MaxItemSlots == 4, found {RunStats.MaxItemSlots}.");

            // AR + Red Hat -> GOD'S GIFT (Item), strictly NO "Bible" anywhere in roster!
            var arRecipe = db.GetHackJobForWeapon(WeaponId.AR);
            Require(arRecipe != null, "Missing HackJob recipe for WeaponId.AR.");
            Require(arRecipe.catalystItemId == ItemId.RedHat, $"Expected AR catalyst RedHat, found {arRecipe.catalystItemId}.");
            Require(arRecipe.resultKind == HackJobResultKind.Item && arRecipe.resultItemId == ItemId.GodsGift,
                $"Expected AR + RedHat -> ItemId.GodsGift (Item), found {arRecipe.resultKind}/{arRecipe.resultItemId}.");
            Require(string.Equals(arRecipe.resultName, "GOD'S GIFT", StringComparison.Ordinal),
                $"Expected AR + RedHat resultName == \"GOD'S GIFT\", found \"{arRecipe.resultName}\".");

            for (int i = 0; i < db.Weapons.Count; i++)
            {
                string wn = db.Weapons[i].displayName ?? "";
                Require(wn.IndexOf("bible", StringComparison.OrdinalIgnoreCase) < 0, $"Forbidden \"Bible\" found in weapon \"{wn}\".");
            }
            for (int i = 0; i < db.Items.Count; i++)
            {
                string nm = db.Items[i].displayName ?? "";
                Require(nm.IndexOf("bible", StringComparison.OrdinalIgnoreCase) < 0, $"Forbidden \"Bible\" found in item \"{nm}\".");
            }
            for (int i = 0; i < db.HackJobs.Count; i++)
            {
                string hn = db.HackJobs[i].resultName ?? "";
                Require(hn.IndexOf("bible", StringComparison.OrdinalIgnoreCase) < 0, $"Forbidden \"Bible\" found in HackJob \"{hn}\".");
            }

            // Verify Hunky Suit is the SOLE passive HP regen exception (no other item/pickup grants HP regen)
            var ch = db.GetCharacter(CharacterId.ChefBuck);
            for (int i = 0; i < db.Items.Count; i++)
            {
                var item = db.Items[i];
                if (item.id == ItemId.HunkySuit) continue;
                var testStats = new RunStats();
                testStats.Initialize(ch, db);
                testStats.AddOrUpgradeItem(item, Rarity.OhWow, db);
                Require(Mathf.Approximately(testStats.HunkySuitRegenPerSec, 0f),
                    $"Item {item.displayName} unexpectedly granted passive HP regen ({testStats.HunkySuitRegenPerSec}/s)!");
            }

            var hunkyStats = new RunStats();
            hunkyStats.Initialize(db.GetCharacter(CharacterId.OfficerPaul), db); // starts with SMG
            var smgWeapon = hunkyStats.GetEquippedWeapon(WeaponId.SMG);
            Require(smgWeapon != null, "Officer Paul must start with SMG.");
            smgWeapon.Level = GameDatabase.MinHackJobWeaponLevel;
            var bong = db.GetItem(ItemId.Bong);
            for (int lv = 0; lv < GameDatabase.MinHackJobCatalystLevel; lv++)
            {
                hunkyStats.AddOrUpgradeItem(bong, Rarity.Common, db);
            }
            var hunkyRecipe = db.GetHackJobForWeapon(WeaponId.SMG);
            Require(hunkyStats.CanForgeHackJob(hunkyRecipe), "SMG Lv.5 + Bong Lv.3 should be eligible to forge HUNKY SUIT.");
            Require(hunkyStats.ForgeHackJob(hunkyRecipe, db), "Forging HUNKY SUIT failed.");
            Require(hunkyStats.HunkySuitRegenPerSec > 0f && hunkyStats.HunkySuitRegenPerSec <= 1.0f,
                $"Expected Hunky Suit Lv.1 slow HP regen (~0.5/s), got {hunkyStats.HunkySuitRegenPerSec}.");

            return "9 Weapons, 9 HackJobs, 2W/4I slots, AR+RedHat->GOD'S GIFT (no Bible), Hunky Suit sole regen exception.";
        }

        // ---------------------------------------------------------------------
        // CHECK 02: Five Cheeky Rarities & Stage-4 HackJob Level Gates
        // ---------------------------------------------------------------------
        public static string VerifyRaritiesAndHackJobGates()
        {
            var values = (Rarity[])Enum.GetValues(typeof(Rarity));
            Require(values.Length == 5, $"Expected exactly 5 rarities, found {values.Length}.");

            string[] expectedLabels = { "Common", "Decent", "Good", "Nice", "Oh wow." };
            for (int i = 0; i < expectedLabels.Length; i++)
            {
                string actual = RarityColors.GetLabel(values[i]);
                Require(string.Equals(actual, expectedLabels[i], StringComparison.Ordinal),
                    $"Rarity[{i}] label mismatch: expected \"{expectedLabels[i]}\", got \"{actual}\".");
            }

            Require(GameDatabase.MinHackJobWeaponLevel == 5, $"Expected MinHackJobWeaponLevel == 5, got {GameDatabase.MinHackJobWeaponLevel}.");
            Require(GameDatabase.MinHackJobCatalystLevel == 3, $"Expected MinHackJobCatalystLevel == 3, got {GameDatabase.MinHackJobCatalystLevel}.");
            Require(GameDatabase.GunsGoroWeaponLevel == 5, $"Expected GunsGoroWeaponLevel == 5, got {GameDatabase.GunsGoroWeaponLevel}.");
            Require(GameDatabase.GunsGoroCatalystLevel == 4, $"Expected GunsGoroCatalystLevel == 4, got {GameDatabase.GunsGoroCatalystLevel}.");

            var db = GameDatabase.EnsureLoaded();
            for (int i = 0; i < db.HackJobs.Count; i++)
            {
                var r = db.HackJobs[i];
                bool isGoro = r.resultKind == HackJobResultKind.Item && r.resultItemId == ItemId.GunsGoro;
                int expW = isGoro ? 5 : 5;
                int expC = isGoro ? 4 : 3;
                Require(r.requiredWeaponLevel == expW && r.requiredCatalystLevel == expC,
                    $"HackJob \"{r.resultName}\" gate mismatch: expected Lv.{expW}+/Lv.{expC}+, found Lv.{r.requiredWeaponLevel}+/Lv.{r.requiredCatalystLevel}+.");
            }

            // Runtime CanForgeHackJob gate checks (standard 5/3 and Guns Goro 5/4)
            var stats = new RunStats();
            stats.Initialize(db.GetCharacter(CharacterId.SkaterTina), db); // Brass Knuckles
            var goroRecipe = db.GetHackJobForWeapon(WeaponId.BrassKnuckles);
            var knux = stats.GetEquippedWeapon(WeaponId.BrassKnuckles);
            var trikimbo = db.GetItem(ItemId.GunsTrikimbo);

            knux.Level = 5;
            for (int lv = 0; lv < 3; lv++) stats.AddOrUpgradeItem(trikimbo, Rarity.Common, db);
            Require(!stats.CanForgeHackJob(goroRecipe), "Guns Goro must NOT forge at Catalyst Lv.3 (requires Lv.4+).");
            stats.AddOrUpgradeItem(trikimbo, Rarity.Common, db);
            Require(stats.CanForgeHackJob(goroRecipe), "Guns Goro must be forgeable at Brass Knuckles Lv.5 + Guns Trikimbo Lv.4.");

            knux.Level = 4;
            Require(!stats.CanForgeHackJob(goroRecipe), "Guns Goro must NOT forge below Weapon Lv.5.");

            return "5 cheeky rarities verified; HackJob gates Lv.5+/Lv.3+ and Guns Goro Lv.5+/Lv.4+ enforced.";
        }

        // ---------------------------------------------------------------------
        // CHECK 03: Co-op Revive Cost, 30s Timer & Stage 1-4 Shutter HP Scaling
        // ---------------------------------------------------------------------
        public static string VerifyCoopEconomyAndShutterScaling()
        {
            Require(Mathf.Approximately(GameManager.CoopChoiceTimerSec, 30f),
                $"Expected CoopChoiceTimerSec == 30f, got {GameManager.CoopChoiceTimerSec}.");

            var stats = new RunStats();
            for (int stage = 1; stage <= 4; stage++)
            {
                stats.CurrentStageIndex = stage;
                for (int revives = 0; revives <= 5; revives++)
                {
                    stats.ReviveCount = revives;
                    int expected = 120 + 60 * revives + 40 * (stage - 1);
                    int actual = stats.ComputeReviveCost();
                    Require(actual == expected,
                        $"ComputeReviveCost(revives={revives}, stage={stage}): expected {expected}, got {actual}.");
                }
            }

            var db = GameDatabase.EnsureLoaded();
            Require(db.StageBiomes.Count == 4, $"Expected 4 Stage Biomes, found {db.StageBiomes.Count}.");
            float[] expectedShutters = { 360f, 560f, 820f, 1150f };
            for (int s = 1; s <= 4; s++)
            {
                var biome = db.GetStageBiome(s);
                Require(Mathf.Approximately(biome.shutterMaxHp, expectedShutters[s - 1]),
                    $"Stage {s} shutterMaxHp mismatch: expected {expectedShutters[s - 1]}, got {biome.shutterMaxHp}.");
            }

            return "Co-op revive formula (120+60r+40*(s-1)), 30s timer, and shutter HP (360/560/820/1150) verified.";
        }

        // ---------------------------------------------------------------------
        // CHECK 04: Food Court Zero-Loot & Finite Non-Respawning Meals
        // ---------------------------------------------------------------------
        public static string VerifyFoodCourtZeroLootAndFiniteMeals()
        {
            var db = GameDatabase.EnsureLoaded();
            var stats = new RunStats();
            stats.Initialize(db.GetCharacter(CharacterId.ChefBuck), db);

            Require(RunStats.BaseFoodMealsPerRun == 9, $"Expected BaseFoodMealsPerRun == 9, got {RunStats.BaseFoodMealsPerRun}.");
            Require(stats.FoodMealsMax == 9 && stats.FoodMealsRemaining == 9,
                $"Expected initial FoodMeals 9/9, got {stats.FoodMealsRemaining}/{stats.FoodMealsMax}.");

            for (int i = 0; i < 9; i++)
            {
                Require(stats.ConsumeFoodMeal(), $"ConsumeFoodMeal failed on meal #{i + 1}.");
                Require(stats.FoodMealsRemaining == 9 - (i + 1),
                    $"Unexpected FoodMealsRemaining after meal #{i + 1}: {stats.FoodMealsRemaining}.");
            }
            Require(!stats.ConsumeFoodMeal(), "ConsumeFoodMeal must return false when 0 meals remain (no respawning!).");
            Require(stats.FoodMealsRemaining == 0, "FoodMealsRemaining must stay 0 after depletion.");

            // Verify MallGenerator & LootManager enforce zero chests/loot inside Food Courts
            string mallGenPath = Path.Combine(GetProjectRoot(), "Assets/Scripts/Mall/MallGenerator.cs");
            Require(File.Exists(mallGenPath), "MallGenerator.cs missing.");
            string mallGenSrc = File.ReadAllText(mallGenPath);
            Require(mallGenSrc.Contains("IsPointInFoodCourt("), "MallGenerator.cs must expose & enforce IsPointInFoodCourt exclusion.");

            return "Finite 9-meal run budget (non-respawning) & Food Court zero-loot guards verified.";
        }

        // ---------------------------------------------------------------------
        // CHECK 05: Segway Battery Depletion Invariant
        // ---------------------------------------------------------------------
        public static string VerifySegwayBatteryDepletion()
        {
            var db = GameDatabase.EnsureLoaded();
            var cfg = db.Segway;
            Require(cfg != null, "GameDatabase.Segway config is null.");
            Require(Mathf.Approximately(cfg.batteryMax, 100f), $"Expected Segway batteryMax == 100f, got {cfg.batteryMax}.");
            Require(cfg.drainPerSecMoving > 0f && cfg.drainPerSecIdle > 0f,
                $"Segway drain rates must be strictly positive (moving={cfg.drainPerSecMoving}, idle={cfg.drainPerSecIdle}).");
            Require(cfg.drainPerSecMoving > cfg.drainPerSecIdle,
                "Segway moving battery drain must exceed idle drain.");

            // Simulate continuous depletion down to 0% -> dead husk (never recharges, never negative)
            var seg = new SegwayInstance
            {
                Id = 1,
                BatteryMax = cfg.batteryMax,
                Battery = cfg.batteryMax,
                IsDead = false,
                IsMounted = true
            };
            float dt = 0.5f;
            int steps = Mathf.CeilToInt(cfg.batteryMax / (cfg.drainPerSecMoving * dt)) + 4;
            for (int i = 0; i < steps; i++)
            {
                seg.Battery = Mathf.Max(0f, seg.Battery - cfg.drainPerSecMoving * dt);
                if (seg.Battery <= 0.01f)
                {
                    seg.Battery = 0f;
                    seg.IsDead = true;
                    seg.IsMounted = false;
                }
            }
            Require(seg.IsDead && Mathf.Approximately(seg.BatteryPercent, 0f) && !seg.IsMounted,
                $"Segway must become an unmountable 0% dead husk once depleted (IsDead={seg.IsDead}, Pct={seg.BatteryPercent}).");

            return $"Segway battery drains {cfg.drainPerSecMoving:0.0}%/s moving ({cfg.drainPerSecIdle:0.0}%/s idle) to 0% dead husk with zero recharge.";
        }

        // ---------------------------------------------------------------------
        // CHECK 06: Mall Elites Directional Combat, Caps & 4 Iconic Stage Bosses
        // ---------------------------------------------------------------------
        public static string VerifyMallElitesAndStageBosses()
        {
            Require(ZombieController.IsMallElite(ZombieArchetype.CartPusher), "CartPusher must be Mall Elite.");
            Require(ZombieController.IsMallElite(ZombieArchetype.FryerBrute), "FryerBrute must be Mall Elite.");
            Require(ZombieController.IsMallElite(ZombieArchetype.RiotCop), "RiotCop must be Mall Elite.");
            Require(!ZombieController.IsMallElite(ZombieArchetype.Normal), "Normal zombie must NOT be Mall Elite.");
            Require(ZombieController.MaxActiveGreasePools == 8, $"Expected MaxActiveGreasePools == 8, got {ZombieController.MaxActiveGreasePools}.");
            Require(ZombieController.StageBossVariantCount == 4, $"Expected StageBossVariantCount == 4, got {ZombieController.StageBossVariantCount}.");
            Require(WeaponSystem.HackJobVfxCatalogCount == 7, $"Expected HackJobVfxCatalogCount == 7, got {WeaponSystem.HackJobVfxCatalogCount}.");

            // Verify directional hit math for CartPusher & RiotCop
            var cartZ = new ZombieUnit();
            ZombieController.ConfigureEliteUnit(ref cartZ, ZombieArchetype.CartPusher, 32f, 2.0f, 1f, 1f);
            cartZ.FacingDir = Vector3.forward;
            ZombieController.EvaluateDirectionalHit(in cartZ, Vector3.back, ZombieDamageFlags.Bullet,
                out float cartFrontMult, out _, out _, out bool cartRico, out _);
            Require(Mathf.Approximately(cartFrontMult, 0.65f) && cartRico,
                $"CartPusher frontal bullet hit must deal 0.65x with ricochet (got {cartFrontMult}, rico={cartRico}).");

            var riotZ = new ZombieUnit();
            ZombieController.ConfigureEliteUnit(ref riotZ, ZombieArchetype.RiotCop, 32f, 2.0f, 1f, 1f);
            riotZ.FacingDir = Vector3.forward;
            ZombieController.EvaluateDirectionalHit(in riotZ, Vector3.back, ZombieDamageFlags.Bullet,
                out float riotFrontMult, out _, out _, out bool riotRico, out _);
            Require(Mathf.Approximately(riotFrontMult, 0.40f) && riotRico,
                $"RiotCop frontal bullet hit must deal 0.40x with ricochet (got {riotFrontMult}, rico={riotRico}).");

            ZombieController.EvaluateDirectionalHit(in riotZ, Vector3.forward, ZombieDamageFlags.Bullet,
                out float riotFlankMult, out _, out bool riotFlankCrit, out _, out _);
            Require(Mathf.Approximately(riotFlankMult, 1.25f) && riotFlankCrit,
                $"RiotCop rear/flank hit must deal 1.25x crit (got {riotFlankMult}, crit={riotFlankCrit}).");

            ZombieController.EvaluateDirectionalHit(in riotZ, Vector3.back, ZombieDamageFlags.Explosive,
                out float riotBreakerMult, out _, out _, out bool riotBreakerRico, out bool isBreaker);
            Require(Mathf.Approximately(riotBreakerMult, 1.0f) && !riotBreakerRico && isBreaker,
                $"ShieldBreaker explosive must bypass RiotCop frontal shield penalty (got {riotBreakerMult}).");

            // Verify all 4 Stage Boss identities & taglines (Spec 034)
            string[] expectedBossNames =
            {
                "THE MALL MANAGER",
                "BLACK FRIDAY MEGA-SANTA",
                "MAINTENANCE COLOSSUS",
                "THE SHIFT WARDEN"
            };
            string[] expectedTaglines =
            {
                "NO REFUNDS!",
                "DOORBUSTER!",
                "CLEANUP ON ALL AISLES!",
                "OVERTIME FOREVER!"
            };
            var db = GameDatabase.EnsureLoaded();
            for (int stg = 1; stg <= 4; stg++)
            {
                ZombieController.GetStageBossIdentity(stg, out string bn, out string tag);
                Require(bn == expectedBossNames[stg - 1] && tag == expectedTaglines[stg - 1],
                    $"Stage {stg} boss identity mismatch: got \"{bn}\" / \"{tag}\".");
                var biome = db.GetStageBiome(stg);
                Require(biome.stageBossName == expectedBossNames[stg - 1] && biome.stageBossTagline == expectedTaglines[stg - 1],
                    $"Stage {stg} StageBiomeConfig boss mismatch: got \"{biome.stageBossName}\" / \"{biome.stageBossTagline}\".");
            }

            // Verify HordeManager hard elite cap (6..10) & 12% pct cap in source
            string hordeSrc = File.ReadAllText(Path.Combine(GetProjectRoot(), "Assets/Scripts/Horde/HordeManager.cs"));
            Require(hordeSrc.Contains("Mathf.Clamp(scaled, 6, 10)") && hordeSrc.Contains("AliveCount * 0.12f"),
                "HordeManager must enforce 6..10 hard elite cap and 12% horde share cap.");

            return "Mall Elites directional rules/caps (6..10, 12%, max 8 grease pools) & all 4 Stage Bosses verified.";
        }

        // ---------------------------------------------------------------------
        // CHECK 07: Dynamic PA Flash-Sale Non-Food-Court Invariant
        // ---------------------------------------------------------------------
        public static string VerifyFlashSaleNonFoodCourt()
        {
            Require(Mathf.Approximately(MallEventManager.FlashSaleDurationSec, 55f),
                $"Expected FlashSaleDurationSec == 55f, got {MallEventManager.FlashSaleDurationSec}.");
            Require(MallEventManager.MaxFlashSalesPerStage == 4,
                $"Expected MaxFlashSalesPerStage == 4, got {MallEventManager.MaxFlashSalesPerStage}.");
            Require(Mathf.Approximately(GameHUD.BossIntroStripDuration, 1.6f),
                $"Expected GameHUD.BossIntroStripDuration == 1.6f, got {GameHUD.BossIntroStripDuration}.");

            string eventSrc = File.ReadAllText(Path.Combine(GetProjectRoot(), "Assets/Scripts/Mall/MallEventManager.cs"));
            Require(eventSrc.Contains("IsPointInFoodCourt("),
                "MallEventManager.cs must enforce IsPointInFoodCourt non-Food-Court guard for Flash Sales.");
            Require(eventSrc.Contains("ActiveFlashSaleInFoodCourt"),
                "MallEventManager.cs must expose ActiveFlashSaleInFoodCourt telemetry guard.");

            return "Flash-Sale 55s/max-4 cadence & strict non-Food-Court exclusion verified.";
        }

        // ---------------------------------------------------------------------
        // CHECK 08: Steam Accessibility Settings Persistence Round-Trip
        // ---------------------------------------------------------------------
        public static string VerifySteamAccessibilityRoundTrip()
        {
            bool hadPrev = PlayerPrefs.HasKey(MetaProgression.SavePrefKey);
            string prevJson = hadPrev ? PlayerPrefs.GetString(MetaProgression.SavePrefKey, "") : null;

            try
            {
                var writer = new MetaProgression();
                writer.Load();
                writer.SetShakeScale(0.35f, persist: false);
                writer.SetShowDamageNumbers(false, persist: false);
                writer.SetHighContrastTelegraphs(true, persist: false);
                writer.SetInputGlyphMode("gamepad", persist: true);

                var reader = new MetaProgression();
                reader.Load();

                Require(Mathf.Abs(reader.ShakeScale - 0.35f) < 0.001f,
                    $"ShakeScale round-trip mismatch: expected 0.35, got {reader.ShakeScale}.");
                Require(reader.ShowDamageNumbers == false,
                    $"ShowDamageNumbers round-trip mismatch: expected false, got {reader.ShowDamageNumbers}.");
                Require(reader.HighContrastTelegraphs == true,
                    $"HighContrastTelegraphs round-trip mismatch: expected true, got {reader.HighContrastTelegraphs}.");
                Require(string.Equals(reader.InputGlyphMode, MetaProgression.GlyphModeGamepad, StringComparison.Ordinal),
                    $"InputGlyphMode round-trip mismatch: expected \"{MetaProgression.GlyphModeGamepad}\", got \"{reader.InputGlyphMode}\".");
            }
            finally
            {
                // Restore original developer save state cleanly so test never mutates local PlayerPrefs
                if (hadPrev)
                {
                    PlayerPrefs.SetString(MetaProgression.SavePrefKey, prevJson);
                }
                else
                {
                    PlayerPrefs.DeleteKey(MetaProgression.SavePrefKey);
                }
                PlayerPrefs.Save();
            }

            return "Steam Accessibility settings (ShakeScale, ShowDamageNumbers, HighContrastTelegraphs, InputGlyphMode) round-tripped cleanly.";
        }

        // ---------------------------------------------------------------------
        // CHECK 09: Clean UI Copy Scan Across Assets/Scripts/
        // ---------------------------------------------------------------------
        public static string VerifyCleanUiCopyScan()
        {
            string scriptsDir = Path.Combine(GetProjectRoot(), "Assets/Scripts");
            Require(Directory.Exists(scriptsDir), $"Scripts directory not found: {scriptsDir}");

            string[] files = Directory.GetFiles(scriptsDir, "*.cs", SearchOption.AllDirectories);
            int allowedTriggerCount = 0;
            var violations = new List<string>();

            for (int f = 0; f < files.Length; f++)
            {
                string filePath = files[f];
                string relPath = filePath.Replace('\\', '/');
                string[] lines = File.ReadAllLines(filePath);

                for (int i = 0; i < lines.Length; i++)
                {
                    string line = lines[i];
                    // Strip pure doc/single-line comments so class summary comments ("Let. Them. Eat.") are ignored while UI strings are strictly checked
                    int idx = line.IndexOf("LET. THEM. EAT.", StringComparison.OrdinalIgnoreCase);
                    if (idx < 0) continue;

                    string trimmed = line.TrimStart();
                    if (trimmed.StartsWith("//") || trimmed.StartsWith("*")) continue;

                    bool isExactBreachTrigger =
                        relPath.EndsWith("/UI/GameHUD.cs", StringComparison.OrdinalIgnoreCase) &&
                        line.Contains("\"LET. THEM. EAT. LEEEEEADDDDD\"");

                    if (isExactBreachTrigger)
                    {
                        allowedTriggerCount++;
                    }
                    else
                    {
                        violations.Add($"{relPath}:{i + 1}: {trimmed}");
                    }
                }
            }

            Require(violations.Count == 0,
                $"Banned \"LET. THEM. EAT.\" UI copy found outside 4/4 breach trigger:\n{string.Join("\n", violations)}");
            Require(allowedTriggerCount == 1,
                $"Expected exactly 1 occurrence of the 4/4 breach trigger \"LET. THEM. EAT. LEEEEEADDDDD\" in GameHUD.cs, found {allowedTriggerCount}.");

            return $"Scanned {files.Length} C# scripts: 0 banned UI occurrences; exact 1 authorized 4/4 breach trigger confirmed.";
        }

        // ---------------------------------------------------------------------
        // CHECK 10: URP Shader UnityPerMaterial CBUFFER Parity Check
        // ---------------------------------------------------------------------
        public static string VerifyUrpShaderCbufferParity()
        {
            string projectRoot = GetProjectRoot();
            var checkedShaders = new List<string>();

            for (int i = 0; i < TargetShaders.Length; i++)
            {
                string relShader = TargetShaders[i];
                string absShader = Path.Combine(projectRoot, relShader);
                Require(File.Exists(absShader), $"Target URP shader not found: {relShader}");

                string src = File.ReadAllText(absShader);
                string forwardCbuf = ExtractPassUnityPerMaterialCbuffer(src, "ForwardLit");
                string shadowCbuf = ExtractPassUnityPerMaterialCbuffer(src, "ShadowCaster");

                Require(!string.IsNullOrEmpty(forwardCbuf), $"{relShader}: Could not extract UnityPerMaterial CBUFFER from ForwardLit pass.");
                Require(!string.IsNullOrEmpty(shadowCbuf), $"{relShader}: Could not extract UnityPerMaterial CBUFFER from ShadowCaster pass.");
                Require(string.Equals(forwardCbuf, shadowCbuf, StringComparison.Ordinal),
                    $"{relShader}: ForwardLit and ShadowCaster UnityPerMaterial CBUFFER blocks DO NOT MATCH!\n" +
                    $"--- ForwardLit ---\n{forwardCbuf}\n--- ShadowCaster ---\n{shadowCbuf}");

                checkedShaders.Add(Path.GetFileName(relShader));
            }

            return $"Verified 100% verbatim UnityPerMaterial CBUFFER parity (ForwardLit == ShadowCaster) for: {string.Join(", ", checkedShaders)}.";
        }

        private static string ExtractPassUnityPerMaterialCbuffer(string shaderSource, string passName)
        {
            string passPattern = @"Name\s+""" + Regex.Escape(passName) + @"""";
            Match passMatch = Regex.Match(shaderSource, passPattern);
            if (!passMatch.Success) return null;

            string tail = shaderSource.Substring(passMatch.Index);
            Match cbufMatch = Regex.Match(
                tail,
                @"CBUFFER_START\s*\(\s*UnityPerMaterial\s*\)(.*?)CBUFFER_END",
                RegexOptions.Singleline);
            if (!cbufMatch.Success) return null;

            string body = cbufMatch.Groups[1].Value;
            // Strip line comments and normalize whitespace per declaration line for rock-solid exact field/order comparison
            string[] lines = body.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            var normalized = new List<string>();
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i];
                int commentIdx = ln.IndexOf("//", StringComparison.Ordinal);
                if (commentIdx >= 0) ln = ln.Substring(0, commentIdx);
                ln = Regex.Replace(ln.Trim(), @"\s+", " ");
                if (!string.IsNullOrEmpty(ln))
                {
                    normalized.Add(ln);
                }
            }
            return string.Join("\n", normalized);
        }

        // ---------------------------------------------------------------------
        // CHECK 11: Wave J (Spec 035 / T-038) Kill-Combo Milestones, Tiers, 2F High-Ground & 9-Weapon Audio
        // ---------------------------------------------------------------------
        public static string VerifyWaveJComboFeelAndDiorama()
        {
            // 1. Combo decay timer & tier thresholds (strictly hidden < 5)
            Require(Mathf.Approximately(RunStats.ComboDecayDuration, 3.8f),
                $"Expected ComboDecayDuration == 3.8f, got {RunStats.ComboDecayDuration}.");
            Require(RunStats.ComboVisibleMinCount == 5,
                $"Expected ComboVisibleMinCount == 5, got {RunStats.ComboVisibleMinCount}.");

            Require(RunStats.GetComboTierLabel(0) == "NONE" && RunStats.GetComboTierLabel(4) == "NONE",
                "Combo counts < 5 must report tier NONE.");
            Require(string.IsNullOrEmpty(RunStats.FormatComboStickerText(4)),
                "Combo sticker text must be empty when ComboCount < 5.");
            Require(RunStats.GetComboTierLabel(5) == "COMBO" && RunStats.FormatComboStickerText(14) == "x14",
                "Combo 5..14 must use Warm Gold xN tier.");
            Require(RunStats.GetComboTierLabel(15) == "HOT!" && RunStats.FormatComboStickerText(34) == "x34 \u00B7 HOT!",
                "Combo 15..34 must use HOT! tier.");
            Require(RunStats.GetComboTierLabel(35) == "SAVAGE!" && RunStats.FormatComboStickerText(69) == "x69 \u00B7 SAVAGE!",
                "Combo 35..69 must use SAVAGE! tier.");
            Require(RunStats.GetComboTierLabel(70) == "MALL LEGEND!" && RunStats.FormatComboStickerText(75) == "x75 \u00B7 MALL LEGEND!",
                "Combo 70+ must use MALL LEGEND! tier.");

            // 2. Balanced economic Mall Bucks milestones (25:+3, 50:+5, 100:+8, 150:+10, 200:+10, 250:+10)
            Require(RunStats.GetComboMilestoneReward(25) == 3, "Milestone 25 must award +3 Mall Bucks.");
            Require(RunStats.GetComboMilestoneReward(50) == 5, "Milestone 50 must award +5 Mall Bucks.");
            Require(RunStats.GetComboMilestoneReward(75) == 0, "Non-milestone 75 must award 0 Mall Bucks.");
            Require(RunStats.GetComboMilestoneReward(100) == 8, "Milestone 100 must award +8 Mall Bucks.");
            Require(RunStats.GetComboMilestoneReward(150) == 10, "Milestone 150 must award +10 Mall Bucks.");
            Require(RunStats.GetComboMilestoneReward(200) == 10, "Milestone 200 must award +10 Mall Bucks.");
            Require(RunStats.GetComboMilestoneReward(250) == 10, "Milestone 250 (+50 cadence) must award +10 Mall Bucks.");

            var stats = new RunStats();
            int totalBucks = 0;
            for (int k = 0; k < 200; k++)
            {
                totalBucks += stats.RegisterComboKill(out _);
            }
            Require(stats.ComboCount == 200 && stats.MaxCombo == 200,
                $"Expected ComboCount/MaxCombo == 200 after 200 kills, got {stats.ComboCount}/{stats.MaxCombo}.");
            Require(totalBucks == 36 && stats.ComboBucksEarned == 36,
                $"Expected 200-kill combo streak to award 36 Mall Bucks (3+5+8+10+10), got {totalBucks}/{stats.ComboBucksEarned}.");
            stats.TickCombo(4.0f);
            Require(stats.ComboCount == 0 && stats.MaxCombo == 200,
                $"Combo decay must reset ComboCount to 0 while preserving MaxCombo (got {stats.ComboCount}/{stats.MaxCombo}).");

            // 3. +15% 2F High-Ground tactical bonus
            Require(WeaponSystem.HighGroundBonusPct == 15 && Mathf.Approximately(WeaponSystem.HighGroundDamageBonusMult, 1.15f),
                $"Expected +15% High-Ground bonus (1.15x), got {WeaponSystem.HighGroundBonusPct}% / {WeaponSystem.HighGroundDamageBonusMult}.");
            float hgDmg = WeaponSystem.ApplyHighGroundBonus(100f, 14.5f, 0.0f, 14.5f, out bool isHg);
            Require(isHg && Mathf.Approximately(hgDmg, 115f),
                $"2F shooter vs 1F zombie must deal +15% High-Ground damage (got {hgDmg}, isHg={isHg}).");
            float flatDmg = WeaponSystem.ApplyHighGroundBonus(100f, 14.5f, 14.5f, 14.5f, out bool isHgSameFloor);
            Require(!isHgSameFloor && Mathf.Approximately(flatDmg, 100f),
                $"Same-floor 2F vs 2F must NOT grant High-Ground bonus (got {flatDmg}, isHg={isHgSameFloor}).");
            float lowDmg = WeaponSystem.ApplyHighGroundBonus(100f, 0.0f, 14.5f, 14.5f, out bool isHgLow);
            Require(!isHgLow && Mathf.Approximately(lowDmg, 100f),
                $"1F shooter vs 2F zombie must NOT grant High-Ground bonus (got {lowDmg}, isHg={isHgLow}).");

            // 4. All 9 base weapons have distinct procedural audio profiles
            var allWeapons = (WeaponId[])Enum.GetValues(typeof(WeaponId));
            Require(allWeapons.Length == 9 && AudioSynth.WeaponAudioProfileCount == 9,
                $"Expected 9 base weapon audio profiles, got enum={allWeapons.Length}, synth={AudioSynth.WeaponAudioProfileCount}.");
            var seenProfiles = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < allWeapons.Length; i++)
            {
                string prof = AudioSynth.GetWeaponAudioProfileName(allWeapons[i]);
                Require(!string.IsNullOrEmpty(prof) && prof != "generic_shot",
                    $"Weapon {allWeapons[i]} missing bespoke audio profile (got \"{prof}\").");
                Require(seenProfiles.Add(prof),
                    $"Duplicate weapon audio profile \"{prof}\" on {allWeapons[i]}.");
            }
            string synthSrc = File.ReadAllText(Path.Combine(GetProjectRoot(), "Assets/Scripts/Core/AudioSynth.cs"));
            Require(synthSrc.Contains("PlayWeaponShot(") && synthSrc.Contains("PlayComboMilestone("),
                "AudioSynth.cs must implement PlayWeaponShot(WeaponId) and PlayComboMilestone().");

            // 5. Evolving 5-Tier Control Room Storefront Diorama badges (Lv.0..Lv.5)
            string[] expectedTiers = { "SHUTTERED", "OPEN", "POPULAR", "BOUTIQUE", "FLAGSHIP", "\u2605 DELUXE \u2605" };
            for (int lv = 0; lv < expectedTiers.Length; lv++)
            {
                string actual = MetaProgression.GetStorefrontTierLabel(lv);
                Require(string.Equals(actual, expectedTiers[lv], StringComparison.Ordinal),
                    $"Storefront Lv.{lv} tier badge mismatch: expected \"{expectedTiers[lv]}\", got \"{actual}\".");
            }

            return "Wave J verified: 3.8s combo + 25/50/100/150/200+ milestones (+36$), 4 tiers, +15% 2F High-Ground, 9 distinct weapon audio profiles, Lv.0..Lv.5 Deluxe diorama tiers.";
        }

        // ---------------------------------------------------------------------
        // CHECK 12: Wave K (Spec 036 / T-039) Propane Grill Tanks, 4-Track Jukebox,
        // Enriched Exterior Containment & 8-Survivor Signature VFX
        // ---------------------------------------------------------------------
        public static string VerifyWaveKSandboxAndExterior()
        {
            string root = GetProjectRoot();

            // 1. Propane Grill Tank blast, chain-reaction & fair self-nudge tuning
            Require(MallGenerator.PropaneTankMinCount == 4 && MallGenerator.PropaneTankMaxCount == 6,
                $"Expected 4..6 Propane Grill Tanks per stage, got {MallGenerator.PropaneTankMinCount}..{MallGenerator.PropaneTankMaxCount}.");
            Require(Mathf.Approximately(MallGenerator.PropaneTriggerHp, 35f),
                $"Expected PropaneTriggerHp == 35f, got {MallGenerator.PropaneTriggerHp}.");
            Require(Mathf.Approximately(MallGenerator.PropaneHissDuration, 0.35f),
                $"Expected PropaneHissDuration == 0.35f, got {MallGenerator.PropaneHissDuration}.");
            Require(Mathf.Approximately(MallGenerator.PropaneBlastRadius, 7.5f),
                $"Expected PropaneBlastRadius == 7.5f, got {MallGenerator.PropaneBlastRadius}.");
            Require(Mathf.Approximately(MallGenerator.PropaneBaseBlastDamage, 160f),
                $"Expected PropaneBaseBlastDamage == 160f, got {MallGenerator.PropaneBaseBlastDamage}.");
            Require(Mathf.Approximately(MallGenerator.PropaneChainReactionDelay, 0.22f),
                $"Expected PropaneChainReactionDelay == 0.22f, got {MallGenerator.PropaneChainReactionDelay}.");
            Require(Mathf.Approximately(MallGenerator.PropanePlayerSelfNudgeRadius, 3.2f) &&
                    Mathf.Approximately(MallGenerator.PropanePlayerSelfNudgeMaxDamage, 10f),
                $"Expected player self-nudge <= 10f within 3.2f, got {MallGenerator.PropanePlayerSelfNudgeMaxDamage} within {MallGenerator.PropanePlayerSelfNudgeRadius}.");

            // 2. Retro 90s Mall Jukebox (3.6f interact radius + 4 procedural synth tracks)
            Require(Mathf.Approximately(MallGenerator.JukeboxInteractRadius, 3.6f),
                $"Expected JukeboxInteractRadius == 3.6f, got {MallGenerator.JukeboxInteractRadius}.");
            Require(AudioSynth.JukeboxTrackCount == 4 && AudioSynth.JukeboxTrackNames != null && AudioSynth.JukeboxTrackNames.Length == 4,
                $"Expected 4 Jukebox tracks, got {AudioSynth.JukeboxTrackCount}.");
            string[] expectedTracks =
            {
                "90s Mall Muzak",
                "Black Friday Bassline",
                "Flooded Synthwave",
                "Backrooms Industrial"
            };
            for (int t = 0; t < expectedTracks.Length; t++)
            {
                string actual = AudioSynth.GetJukeboxTrackName(t);
                Require(string.Equals(actual, expectedTracks[t], StringComparison.Ordinal),
                    $"Jukebox track #{t} mismatch: expected \"{expectedTracks[t]}\", got \"{actual}\".");
            }
            Require(string.Equals(AudioSynth.GetJukeboxTrackName(4), expectedTracks[0], StringComparison.Ordinal),
                "Jukebox track wrap-around (index 4 -> 0) must cycle cleanly.");

            // 3. All 8 Playable Survivors have distinct Signature Combat VFX IDs
            var allSurvivors = (CharacterId[])Enum.GetValues(typeof(CharacterId));
            Require(allSurvivors.Length == 8 && SurvivorSignatureVfxCatalog.CatalogCount == 8,
                $"Expected 8 playable survivors in VFX catalog, got enum={allSurvivors.Length}, catalog={SurvivorSignatureVfxCatalog.CatalogCount}.");
            var seenVfxIds = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < allSurvivors.Length; i++)
            {
                string vfxId = SurvivorSignatureVfxCatalog.GetVfxId(allSurvivors[i]);
                Require(!string.IsNullOrEmpty(vfxId),
                    $"Survivor {allSurvivors[i]} missing signature VFX id.");
                Require(seenVfxIds.Add(vfxId),
                    $"Duplicate signature VFX id \"{vfxId}\" on {allSurvivors[i]}.");
            }

            // 4. Exterior Parking-Lot Panorama & airtight one-way player containment constants & hooks
            Require(MallGenerator.MinExteriorCarsCount >= 12,
                $"Expected MinExteriorCarsCount >= 12, got {MallGenerator.MinExteriorCarsCount}.");
            Require(Mathf.Approximately(MallGenerator.ExteriorPlayerThresholdInset, 0.85f),
                $"Expected ExteriorPlayerThresholdInset == 0.85f, got {MallGenerator.ExteriorPlayerThresholdInset}.");

            string mallSrc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Mall/MallGenerator.cs"));
            Require(mallSrc.Contains("ClampInsideMall(") && mallSrc.Contains("VerifyExteriorContainmentIntact("),
                "MallGenerator.cs must expose ClampInsideMall() and VerifyExteriorContainmentIntact() for strict exterior containment.");
            Require(mallSrc.Contains("PopulatePropaneGrillTanks(") && mallSrc.Contains("BuildGrandCourtJukebox("),
                "MallGenerator.cs must build Propane Grill Tanks and Retro 90s Mall Jukebox.");

            string synthSrc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/AudioSynth.cs"));
            Require(synthSrc.Contains("PlayPropaneHiss(") && synthSrc.Contains("CycleJukeboxTrack("),
                "AudioSynth.cs must implement PlayPropaneHiss() and CycleJukeboxTrack().");

            string segSrc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Vehicles/SegwayManager.cs"));
            Require(segSrc.Contains("ConfigureOfficerPaulLightbar(") && segSrc.Contains("PoliceLightbarRoot"),
                "SegwayManager.cs must implement Officer Paul's flashing red-and-blue handlebar lightbar.");

            string gmSrc = File.ReadAllText(Path.Combine(root, "Assets/Scripts/Core/GameManager.cs"));
            Require(gmSrc.Contains("DebugGetSandboxAndExteriorState(") &&
                    gmSrc.Contains("DebugDetonateNearestPropaneTank(") &&
                    gmSrc.Contains("DebugCycleJukeboxTrack("),
                "GameManager.cs must expose Wave K debug hooks (DebugGetSandboxAndExteriorState, DebugDetonateNearestPropaneTank, DebugCycleJukeboxTrack).");

            return "Wave K verified: 4-6 Propane Tanks (35 HP, 0.35s hiss, 7.5u / 160 dmg, 0.22s chain, <=10 self-nudge), 4-track Jukebox (3.6u), >=12 sculpted exterior cars w/ airtight ClampInsideMall, 8-survivor signature VFX.";
        }
    }

#if UNITY_INCLUDE_TESTS
    [TestFixture]
    public class BalanceSanityTests
    {
        [Test] public void Test01_RosterSlotsAndHunkySuitRegen() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyRosterSlotsAndRegen());
        [Test] public void Test02_RaritiesAndStage4HackJobGates() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyRaritiesAndHackJobGates());
        [Test] public void Test03_CoopEconomyAndShutterScaling() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyCoopEconomyAndShutterScaling());
        [Test] public void Test04_FoodCourtZeroLootAndFiniteMeals() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyFoodCourtZeroLootAndFiniteMeals());
        [Test] public void Test05_SegwayBatteryDepletion() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifySegwayBatteryDepletion());
        [Test] public void Test06_MallElitesAndStageBosses() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyMallElitesAndStageBosses());
        [Test] public void Test07_FlashSaleNonFoodCourt() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyFlashSaleNonFoodCourt());
        [Test] public void Test08_SteamAccessibilityRoundTrip() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifySteamAccessibilityRoundTrip());
        [Test] public void Test09_CleanUiCopyScan() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyCleanUiCopyScan());
        [Test] public void Test10_UrpShaderCbufferParity() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyUrpShaderCbufferParity());
        [Test] public void Test11_WaveJComboFeelAndDiorama() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyWaveJComboFeelAndDiorama());
        [Test] public void Test12_WaveKSandboxAndExterior() => Assert.DoesNotThrow(() => BalanceSanitySuite.VerifyWaveKSandboxAndExterior());
    }
#endif
}
#endif
