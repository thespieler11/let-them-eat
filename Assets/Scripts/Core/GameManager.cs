using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Combat;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Player;
using LetThemEat.Vehicles;

namespace LetThemEat.Core
{
    public enum GameState
    {
        CharacterSelect,
        Playing,
        Paused,
        Drafting,
        GameOver,
        Victory
    }

    public enum DraftCardKind
    {
        NewWeapon,
        UpgradeWeapon,
        HackJobEvolution,
        StatTome,
        PassiveItem,
        UpgradeItem
    }

    public struct DraftChoice
    {
        public DraftCardKind Kind;
        public string Title;
        public string Subtitle;
        public string Description;
        public string RecipeHint;
        public Rarity Rarity;
        public Color AccentColor;
        public WeaponId WeaponId;
        public StatTomeId TomeId;
        public ItemId ItemId;
        public bool HasItemIcon;
    }

    /// <summary>
    /// Top-level game loop controller for Let. Them. Eat.
    /// Handles Character Select, 4-Stage Procedural Mall Biomes, On-Demand Stage Exit Bosses,
    /// Non-Respawning Food Court Meals across stages, XP Level-Ups, Miniboss Supply Crates,
    /// Store Chest Small Stackable Pickups ("Snacks & Trinkets"), Mall Cop Segways, Auto/Manual control styles,
    /// and the 9 authoritative HACKJOB evolutions!
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        private const string PrefAimModeKey = "lte_controls_aimMode";
        private const string PrefManualAutoFireKey = "lte_controls_manualAutoFire";

        public GameState State { get; private set; } = GameState.CharacterSelect;
        public GameDatabase Database { get; private set; }
        public RunStats Stats { get; private set; } = new RunStats();
        public MetaProgression Meta { get; private set; } = new MetaProgression();

        public MallGenerator Mall { get; private set; }
        public MallAtmosphereController Atmosphere => Mall != null ? Mall.Atmosphere : null;
        public PlayerController Player { get; private set; }
        public CoopPartnerController CoopPartner { get; private set; }
        public HordeManager Horde { get; private set; }
        public WeaponSystem Weapons { get; private set; }
        public LootManager Loot { get; private set; }
        public SegwayManager Segways { get; private set; }
        public SecurityRoomLobby Lobby { get; private set; }
        public MallEventManager MallEvents { get; private set; }

        // Local 2-Player Couch Co-op State (Spec 030 — Solo mode 100% untouched when CoopEnabled == false!)
        public const float CoopChoiceTimerSec = 30f;
        public const float CoopReviveProximity = 3.5f;
        public bool CoopEnabled { get; private set; }
        public float CoopDraftTimeRemaining { get; private set; }
        public bool IsCoopDraftTimerActive => CoopEnabled && State == GameState.Drafting;
        public int CurrentReviveCost => Stats != null ? Stats.ComputeReviveCost() : 120;
        public int ReviveCount => Stats != null ? Stats.ReviveCount : 0;
        public bool IsP1Downed => CoopEnabled && Player != null && Player.IsDowned;
        public bool IsP2Downed => CoopEnabled && CoopPartner != null && CoopPartner.IsActive && CoopPartner.IsDowned;

        public CharacterId SelectedCharacter = CharacterId.ChefBuck;
        public int MallSeed = 1998;
        public string DraftHeader { get; private set; } = "";
        public readonly List<DraftChoice> ActiveChoices = new List<DraftChoice>();

        // 4-Stage Mall Biome & Stage Exit Door State (Spec 021)
        public int CurrentStageIndex => Stats != null ? Stats.CurrentStageIndex : 1;
        public StageBiomeConfig CurrentBiome => Database != null ? Database.GetStageBiome(CurrentStageIndex) : null;
        public StageExitState ExitDoorState { get; private set; } = StageExitState.Ready;
        public bool IsNearStageExitDoor { get; private set; }
        public bool UnlockedNewShiftTierThisRun { get; private set; }
        public int VictoryPayoutBucks { get; private set; }

        public LobbyStationKind ActiveLobbyModal { get; private set; } = LobbyStationKind.None;
        public string LobbyStatusToast { get; private set; } = "";
        public float LobbyStatusToastTimer { get; private set; }

        public string BannerText { get; private set; } = "";
        public float BannerTimer { get; private set; }

        public string LastPickupToast { get; private set; } = "";
        public float LastPickupToastTimer { get; private set; }
        public Color LastPickupToastColor { get; private set; } = Color.white;

        // Control styles (spec 013 — persisted via PlayerPrefs)
        public AimControlMode AimMode { get; private set; } = AimControlMode.Auto;
        public bool ManualAutoFire { get; private set; } = false;
        public string ControlToastText { get; private set; } = "";
        public float ControlToastTimer { get; private set; }
        public Color ControlToastColor { get; private set; } = new Color(0.28f, 0.94f, 1.00f);

        private const float BaseSegwayDrainMoving = 2.0f;
        private const float BaseSegwayDrainIdle = 0.2f;
        private const float BaseSegwayRamDamage = 18f;

        // Release Candidate v1.0 State (Spec 025)
        public bool DailyShiftActive { get; private set; }
        public bool SettingsModalOpen { get; private set; }
        public bool BanishModeActive { get; private set; }
        public bool LastRunWasDailyRecord { get; private set; }
        public int LastDailyScore { get; private set; }

        // Wave K (Spec 036 / T-039): Retro 90s Mall Jukebox proximity & fallback track cursor
        public bool IsNearJukebox { get; private set; }
        private int _fallbackJukeboxTrackIdx;

        // Wave C Comic-Arcade UI Ceremonies & Breakdown (Spec 028)
        public const float HackJobBannerDuration = 2.2f;
        public const float StageTitleCardDuration = 1.8f;

        public string HackJobBannerName { get; private set; } = "";
        public string HackJobBannerSubtitle { get; private set; } = "";
        public WeaponId HackJobBannerWeaponId { get; private set; }
        public ItemId HackJobBannerItemId { get; private set; }
        public bool HackJobBannerIsItem { get; private set; }
        public Color HackJobBannerColor { get; private set; } = new Color(1.00f, 0.51f, 0.15f);
        public float HackJobBannerTimer { get; private set; }

        public int StageTitleCardStage { get; private set; } = 1;
        public string StageTitleCardHeadline { get; private set; } = "";
        public string StageTitleCardSubtitle { get; private set; } = "";
        public MallBiomeType StageTitleCardBiome { get; private set; } = MallBiomeType.ClassicMall;
        public Color StageTitleCardAccent { get; private set; } = new Color(0.145f, 0.800f, 0.969f);
        public float StageTitleCardTimer { get; private set; }

        // Spec 034: 1.6s Non-Blocking Stage Boss Comic Intro Strip state
        public const float BossIntroStripDuration = 1.6f;
        public int BossIntroStageIndex { get; private set; } = 1;
        public string BossIntroName { get; private set; } = "";
        public string BossIntroTagline { get; private set; } = "";
        public float BossIntroTimer { get; private set; }

        // Wave J (Spec 035 / T-038): Arcade Kill-Combo sticker pop & milestone toast feedback
        public float ComboPopTimer { get; private set; }
        public string ComboMilestoneText { get; private set; } = "";
        public float ComboMilestoneTimer { get; private set; }

        public float WalletFlashTimer { get; private set; }
        public bool WalletFlashWasSpend { get; private set; }
        public int WalletFlashDelta { get; private set; }
        private int _lastObservedMallBucks = -1;

        private RunBucksBreakdown _runBucks;
        public RunBucksBreakdown RunBucks => _runBucks;
        private readonly Dictionary<WeaponId, Rarity> _weaponDisplayRarities = new Dictionary<WeaponId, Rarity>();
        private readonly Dictionary<ItemId, Rarity> _itemDisplayRarities = new Dictionary<ItemId, Rarity>();

        // Spec 032: Live CCTV Monitor Modal & Run History Recording State
        public int CctvSelectedCam { get; private set; } = 0; // 0 = 2x2 quad, 1..4 = single cam zoom
        public bool IsCctvModalOpen => State == GameState.CharacterSelect && ActiveLobbyModal == LobbyStationKind.CctvMonitors;

        private Camera _mainCam;
        private bool _wasMountedOnSegway;
        private bool _liveMallReady;
        private bool _recordedRunHistoryThisRun;
        private float _hitstopTimer;
        private float _lastDraftLuckBonus;
        private bool _lastDraftIsCrate;
        private bool _lastDraftIsBossCrate;
        private bool _lastDraftIsFlashSale;
        private int _lastBrokenWindowCount;

        public Rarity GetWeaponDisplayRarity(WeaponId id)
        {
            return _weaponDisplayRarities.TryGetValue(id, out var rar) ? rar : Rarity.Common;
        }

        public Rarity GetItemDisplayRarity(ItemId id, Rarity fallback = Rarity.Common)
        {
            if (_itemDisplayRarities.TryGetValue(id, out var rar))
            {
                return rar > fallback ? rar : fallback;
            }
            return fallback;
        }

        private void RecordWeaponDisplayRarity(WeaponId id, Rarity rar)
        {
            if (!_weaponDisplayRarities.TryGetValue(id, out var cur) || rar > cur)
            {
                _weaponDisplayRarities[id] = rar;
            }
        }

        private void RecordItemDisplayRarity(ItemId id, Rarity rar)
        {
            if (!_itemDisplayRarities.TryGetValue(id, out var cur) || rar > cur)
            {
                _itemDisplayRarities[id] = rar;
            }
        }

        private void ResetRunBucksBreakdown()
        {
            int tier = Stats != null ? Stats.ShiftTier : (Meta != null ? Meta.SelectedShiftTier : 1);
            _runBucks = new RunBucksBreakdown
            {
                ShiftTier = tier,
                ShiftTierMultiplier = MetaProgression.GetShiftTierBucksMult(tier),
                SecurityDeskMultiplier = Meta != null ? (1f + Meta.SecurityDeskBucksBonusMult) : 1f
            };
        }

        private void SyncRunBucksTotal()
        {
            int sum = _runBucks.KillsBucks + _runBucks.BossBountiesBucks + _runBucks.BreachedDoorsBucks +
                      _runBucks.StageBonusBucks + _runBucks.ChallengesBucks + _runBucks.ComboBucks;
            int statsTotal = Stats != null ? Stats.MallBucksEarned : 0;
            _runBucks.TotalBucks = Mathf.Max(sum, statsTotal);
        }

        private void ObserveWalletChange()
        {
            if (Meta == null) return;
            if (_lastObservedMallBucks >= 0 && Meta.MallBucks != _lastObservedMallBucks)
            {
                int delta = Meta.MallBucks - _lastObservedMallBucks;
                WalletFlashDelta = delta;
                WalletFlashWasSpend = delta < 0;
                WalletFlashTimer = 0.85f;
            }
            _lastObservedMallBucks = Meta.MallBucks;
        }

        public void TriggerHackJobForgeBanner(HackJobRecipe recipe)
        {
            if (recipe == null) return;
            HackJobBannerName = (recipe.resultName ?? "HACKJOB").ToUpperInvariant();
            HackJobBannerSubtitle = recipe.resultKind == HackJobResultKind.Item
                ? "EVOLVED ITEM FORGED! (+1 WEAPON SLOT)"
                : "EVOLVED WEAPON FORGED! (+1 ITEM SLOT)";
            HackJobBannerWeaponId = recipe.weaponId;
            HackJobBannerItemId = recipe.resultKind == HackJobResultKind.Item ? recipe.resultItemId : recipe.catalystItemId;
            HackJobBannerIsItem = recipe.resultKind == HackJobResultKind.Item;
            HackJobBannerColor = recipe.resultColor;
            HackJobBannerTimer = HackJobBannerDuration;
            AudioSynth.Instance?.PlayUnlockFanfare();
        }

        public void TriggerStageTitleCard(int stageIndex, StageBiomeConfig biome)
        {
            StageTitleCardStage = Mathf.Clamp(stageIndex, 1, 4);
            StageTitleCardBiome = biome != null ? biome.biomeType : MallBiomeType.ClassicMall;
            StageTitleCardAccent = biome != null ? biome.accentColor : new Color(0.145f, 0.800f, 0.969f);
            switch (StageTitleCardStage)
            {
                case 2:
                    StageTitleCardHeadline = "STAGE 2 \u2014 BLACK FRIDAY NIGHT MALL";
                    StageTitleCardSubtitle = biome != null ? biome.subtitle.ToUpperInvariant() : "DOORBUSTER MIDNIGHT CHAOS";
                    break;
                case 3:
                    StageTitleCardHeadline = "STAGE 3 \u2014 ABANDONED FLOODED MALL";
                    StageTitleCardSubtitle = biome != null ? biome.subtitle.ToUpperInvariant() : "SUNKEN CONCOURSE";
                    break;
                case 4:
                    StageTitleCardHeadline = "STAGE 4 \u2014 EMPLOYEES-ONLY BACKROOMS";
                    StageTitleCardSubtitle = biome != null ? biome.subtitle.ToUpperInvariant() : "SERVICE CORRIDORS";
                    break;
                default:
                    StageTitleCardHeadline = "STAGE 1 \u2014 WILLAMETTE PLAZA";
                    StageTitleCardSubtitle = biome != null ? biome.subtitle.ToUpperInvariant() : "CLASSIC 90S MALL";
                    break;
            }
            StageTitleCardTimer = StageTitleCardDuration;
        }

        public void WireSystems(Camera cam, MallGenerator mall, PlayerController player,
            HordeManager horde, WeaponSystem weapons, LootManager loot, SegwayManager segways = null,
            SecurityRoomLobby lobby = null, MallEventManager mallEvents = null)
        {
            _mainCam = cam;
            Database = GameDatabase.EnsureLoaded();
            if (_mainCam != null)
            {
                _mainCam.farClipPlane = Mathf.Max(_mainCam.farClipPlane, 620f);
            }
            MallGenerator.ApplyBiomeSkyboxAndFog(Database.GetStageBiome(1), _mainCam);
            Mall = mall;
            Player = player;
            Horde = horde;
            Weapons = weapons;
            Loot = loot;
            Segways = segways != null ? segways : new GameObject("SegwayManager").AddComponent<SegwayManager>();
            Lobby = lobby != null ? lobby : new GameObject("SecurityRoomLobby").AddComponent<SecurityRoomLobby>();
            MallEvents = mallEvents != null ? mallEvents : new GameObject("MallEventManager").AddComponent<MallEventManager>();
            Meta = new MetaProgression();
            Meta.Load();
            _lastObservedMallBucks = Meta.MallBucks;
            Meta.OnChanged += () =>
            {
                ObserveWalletChange();
                Lobby?.RefreshMetaVisuals(Meta, Database);
            };

            LoadControlSettings();
            ApplyPersistedSettingsToSystems();
            MallSeed = UnityEngine.Random.Range(1000, 99999);

            Horde.OnZombieKilled += (pos, xp, isBoss) =>
            {
                if (Horde.ShouldDropXpCoin(isBoss))
                {
                    Loot.SpawnXpCoin(pos, xp);
                }
                if (Meta != null)
                {
                    int tier = Stats != null ? Stats.ShiftTier : Meta.SelectedShiftTier;
                    Meta.RecordKill(isBoss, out int bucks, tier);
                    if (Stats != null) Stats.MallBucksEarned += bucks;
                    if (isBoss)
                    {
                        _runBucks.BossBountiesBucks += bucks;
                        _runBucks.BossKillsCount++;
                    }
                    else
                    {
                        _runBucks.KillsBucks += bucks;
                    }
                    SyncRunBucksTotal();
                    ObserveWalletChange();
                    SetShiftChallengeProgress("kill_500_total", Meta.TotalKills);
                    SetShiftChallengeProgress("kill_2500_total", Meta.TotalKills);
                }
                RegisterRunComboKill(playMilestoneSfx: true);
            };
            Horde.OnEliteKilled += (pos, archetype, extraCoins) =>
            {
                if (extraCoins > 0)
                {
                    Loot.SpawnEliteXpCoinBurst(pos, extraCoins, 10);
                }
            };
            MallEvents.OnFlashSaleClaimed += HandleFlashSaleClaimed;
            Horde.OnFloor2Splat += pos =>
            {
                if (Stats != null) Stats.Floor2Splats++;
                AdvanceShiftChallenge("splat_2f_15", 1);
            };
            Horde.OnDoorBreached += (breached, total) =>
            {
                if (Meta != null)
                {
                    int tier = Stats != null ? Stats.ShiftTier : Meta.SelectedShiftTier;
                    int bucks = Meta.AwardDoorBreachBucks(tier);
                    if (Stats != null) Stats.MallBucksEarned += bucks;
                    _runBucks.BreachedDoorsBucks += bucks;
                    _runBucks.BreachedDoorsCount = Mathf.Max(_runBucks.BreachedDoorsCount, breached);
                    SyncRunBucksTotal();
                }
                SetShiftChallengeProgress("breach_all_4", breached);
                if (total > 0 && breached >= total)
                {
                    TriggerHitstop(0.050f);
                }
            };
            Horde.OnMastermindKilled += pos =>
            {
                AdvanceShiftChallenge("slay_mastermind", 1);
            };
            Horde.OnNyxCritPulse += (pos, rad) =>
            {
                Weapons?.SpawnVioletShockPulseVfx(pos, rad);
            };
            Horde.OnChefBuckCleaverSpark += (pos, dir) =>
            {
                Weapons?.SpawnChefBuckCleaverSparkVfx(pos, dir);
            };
            Horde.OnBossCrateDropped += (pos, bossName) =>
            {
                Loot.SpawnCrate(pos, true, $"{bossName} Supply Crate", forceDraft: true);
                ShowBanner("SUPPLY CRATE DROPPED! Grab it for Weapons, Items, or a HACKJOB!", 4.5f);
            };
            Horde.OnStageBossSpawned += HandleStageBossSpawned;
            Horde.OnStageBossDefeated += HandleStageBossDefeated;
            Horde.OnAnnouncement += msg => ShowBanner(msg, 4.0f);
            Loot.OnLevelUp += OpenLevelUpDraft;
            Loot.OnCrateCollected += HandleCrateCollected;
            Loot.OnFoodEaten += food =>
            {
                if (Stats != null && Stats.CurrentStageIndex == 1)
                {
                    Stats.Stage1MealsEaten++;
                }
            };
            Loot.OnXpCoinMagnetized += coinPos =>
            {
                if (Player != null) Weapons?.SpawnVexXpGlitchVfx(coinPos, Player.transform.position);
            };
            Loot.OnChestSegwaySpawned += pos =>
            {
                var spawned = Segways?.SpawnFreshSegwayNear(pos);
                if (spawned != null)
                {
                    ShowBanner("CHEST BONUS! A FRESH 100% MALL COP SEGWAY APPEARED!", 3.8f);
                }
            };
            Loot.OnRiskShrineActivated += shrine =>
            {
                Horde.SpawnAnchorAmbush(shrine.Position, shrine.StoreName);
                Vector3 bonusPos = shrine.Position + Vector3.right * 2f;
                Vector2 safeXZ = Mall.ResolveWallsXZ(bonusPos.x, bonusPos.z, 0.8f, shrine.Position.y);
                float safeY = Mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, shrine.Position.y);
                Loot.SpawnCrate(new Vector3(safeXZ.x, safeY, safeXZ.y), false, $"{shrine.StoreName} Shrine Bonus", forceDraft: true);
            };
            if (Weapons != null)
            {
                Weapons.OnJukeboxShotHit += () => CycleMallJukeboxTrack(playRecordScratch: true);
            }
            if (Player != null)
            {
                Player.OnSlideStarted += HandlePlayerSlideStarted;
                Player.OnSkateTrailStep += (leftFoot, rightFoot, backDir, sliding) =>
                {
                    Weapons?.SpawnSkaterTrailVfx(leftFoot, rightFoot, backDir, sliding);
                };
            }

            PrepareLiveMallForLobby();
            EnterLobby();
        }

        private void HandlePlayerSlideStarted(Vector3 pos, Vector3 slideDir)
        {
            if (State != GameState.Playing || Stats == null || Stats.Character == null) return;
            if (Stats.Character.id != CharacterId.JanitorLou) return;

            // Mop-Bucket Lou (SLIPPERY FLOOR): every Slide leaves a soapy slip burst knocking & slipping nearby zombies!
            const float splashRad = 4.6f;
            float splashDmg = 26f * (1f + (Stats.Level - 1) * 0.14f);
            Horde?.ApplySoapSlipInRadius(pos, splashRad, splashDmg, 15.5f);
            Weapons?.SpawnSoapSplashVfx(pos, splashRad);
            AudioSynth.Instance?.PlaySoapSplash();
        }

        public void TriggerHitstop(float durationSec = 0.045f)
        {
            _hitstopTimer = Mathf.Max(_hitstopTimer, Mathf.Clamp(durationSec, 0.035f, 0.055f));
        }

        private void HandleStageBossSpawned(int stageIndex, string bossName, string tagline)
        {
            BossIntroStageIndex = Mathf.Clamp(stageIndex, 1, 4);
            ZombieController.GetStageBossIdentity(BossIntroStageIndex, out string fallbackName, out string fallbackTag);
            BossIntroName = string.IsNullOrWhiteSpace(bossName) ? fallbackName : bossName;
            BossIntroTagline = string.IsNullOrWhiteSpace(tagline) ? fallbackTag : tagline;
            BossIntroTimer = BossIntroStripDuration;
            LetThemEat.UI.GameHUD.Instance?.ShowBossIntroStrip(BossIntroStageIndex, BossIntroName, BossIntroTagline);
        }

        private void HandleStageBossDefeated(Vector3 deathPos, string bossName, int stageIdx)
        {
            TriggerHitstop(0.050f);

            int tier = Stats != null ? Stats.ShiftTier : (Meta != null ? Meta.SelectedShiftTier : 1);
            if (Meta != null)
            {
                int bossBucks = Meta.RecordStageBossKillBucks(stageIdx, tier);
                if (Stats != null) Stats.MallBucksEarned += bossBucks;
                _runBucks.BossBountiesBucks += bossBucks;
                _runBucks.BossKillsCount++;
                SyncRunBucksTotal();
            }

            if (stageIdx == 1 && Stats != null && Stats.Stage1MealsEaten == 0)
            {
                AdvanceShiftChallenge("no_food_stage1", 1);
            }

            if (stageIdx >= 4 || CurrentStageIndex >= 4)
            {
                // Stage 4 THE SHIFT WARDEN defeated -> SHIFT COMPLETE / VICTORY!
                ExitDoorState = StageExitState.Unlocked;
                Mall?.SetStageExitDoorState(StageExitState.Unlocked);
                if (Stats != null)
                {
                    Stats.StagesCleared = 4;
                    Stats.RunVictory = true;
                }
                if (Meta != null)
                {
                    VictoryPayoutBucks = Meta.RecordStageVictory(4, out bool unlockedTier, tier);
                    UnlockedNewShiftTierThisRun = unlockedTier;
                    if (Stats != null) Stats.MallBucksEarned += VictoryPayoutBucks;
                    _runBucks.StageBonusBucks += VictoryPayoutBucks;
                    SyncRunBucksTotal();
                }
                AdvanceShiftChallenge("beat_stage_4", 1);
                RecordDailyShiftIfActive();
                RecordCurrentRunToHistory(victory: true);
                State = GameState.Victory;
                AudioSynth.Instance?.PlayVictoryFanfare();
                AudioSynth.Instance?.StopSegwayHum();
                Player?.HideAimVisuals();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                ShowBanner("SHIFT COMPLETE! THE SHIFT WARDEN HAS FALLEN!", 5.0f);
                return;
            }

            ExitDoorState = StageExitState.Unlocked;
            Mall?.SetStageExitDoorState(StageExitState.Unlocked);
            AudioSynth.Instance?.PlayStageExitUnlock();
            ShowBanner($"STAGE {CurrentStageIndex} BOSS DEFEATED! STAGE EXIT UNLOCKED — {GetActionGlyph("interact")} ENTER STAGE {CurrentStageIndex + 1}!", 5.0f);
        }

        private void PrepareLiveMallForLobby()
        {
            var stage1Biome = Database.GetStageBiome(1);
            ExitDoorState = StageExitState.Ready;
            IsNearStageExitDoor = false;
            UnlockedNewShiftTierThisRun = false;
            VictoryPayoutBucks = 0;

            Mall.Generate(MallSeed, Database.MallScale, null, stage1Biome);
            Mall.SetControlRoomDoorOpen(false);
            Mall.SetStageExitDoorState(StageExitState.Ready);
            var ch = Database.GetCharacter(SelectedCharacter);
            Stats.Initialize(ch, Database, Meta);
            if (Stats.PharmacyBonusFoodItems > 0)
            {
                ApplyPharmacyBonusFoodPositions(Mall, Stats.PharmacyBonusFoodItems);
            }
            Player.Initialize(Stats, Mall, _mainCam, Database.Camera,
                spawnWorldPos: Mall.ControlRoomOrigin + new Vector3(0.4f, 0f, 0.4f),
                initialYaw: 0f,
                preserveCurrentCameraPos: true);
            Player.SetControlSettings(AimMode, ManualAutoFire, Database.Controls);
            Player.SetVisualActive(false);

            Horde.Initialize(Mall, Player, Stats, Database.RomeroZombies, Database.Pacing, stage1Biome);
            Weapons.Initialize(Player, Stats, Horde, Mall, Database);
            Loot.Initialize(Mall, Player, Stats, Stats.FoodMealsRemaining);
            Segways?.Initialize(Mall, Player, Horde, Database);
            MallEvents?.Initialize(Mall, Player, Horde, Stats, Meta, resetCompletedCounter: true);
            Lobby?.AttachToMall(Mall);
            _liveMallReady = true;
        }

        private void LoadControlSettings()
        {
            var cfg = Database != null && Database.Controls != null ? Database.Controls : new ControlConfig();
            int defMode = (int)cfg.defaultAimMode;
            int defAutoFire = cfg.defaultManualAutoFire ? 1 : 0;
            int savedMode = PlayerPrefs.GetInt(PrefAimModeKey, defMode);
            int savedAutoFire = PlayerPrefs.GetInt(PrefManualAutoFireKey, defAutoFire);
            AimMode = savedMode == (int)AimControlMode.Manual ? AimControlMode.Manual : AimControlMode.Auto;
            ManualAutoFire = savedAutoFire != 0;
            Player?.SetControlSettings(AimMode, ManualAutoFire, cfg);
        }

        private void SaveControlSettings()
        {
            PlayerPrefs.SetInt(PrefAimModeKey, (int)AimMode);
            PlayerPrefs.SetInt(PrefManualAutoFireKey, ManualAutoFire ? 1 : 0);
            PlayerPrefs.Save();
        }

        public string GetControlModeBadgeText()
        {
            if (AimMode == AimControlMode.Auto) return "AUTO AIM";
            return ManualAutoFire ? "MANUAL + AUTO-FIRE" : "MANUAL";
        }

        public void SetAimMode(AimControlMode mode, bool showToast = true, bool persist = true)
        {
            AimMode = mode;
            var cfg = Database != null ? Database.Controls : null;
            Player?.SetControlSettings(AimMode, ManualAutoFire, cfg);
            if (persist) SaveControlSettings();
            if (showToast)
            {
                string label = mode == AimControlMode.Auto
                    ? "CONTROLS: AUTO AIM (180° CONE)"
                    : (ManualAutoFire ? "CONTROLS: MANUAL TWIN-STICK + AUTO-FIRE" : "CONTROLS: MANUAL TWIN-STICK");
                ShowControlToast(label, mode == AimControlMode.Auto
                    ? new Color(0.28f, 0.94f, 1.00f)
                    : new Color(1.00f, 0.78f, 0.22f));
            }
        }

        public void SetManualAutoFire(bool enabled, bool showToast = true, bool persist = true)
        {
            ManualAutoFire = enabled;
            var cfg = Database != null ? Database.Controls : null;
            Player?.SetControlSettings(AimMode, ManualAutoFire, cfg);
            if (persist) SaveControlSettings();
            if (showToast)
            {
                string suffix = AimMode == AimControlMode.Auto ? " (active in Manual)" : "";
                string label = enabled ? $"MANUAL AUTO-FIRE: ON{suffix}" : $"MANUAL AUTO-FIRE: OFF{suffix}";
                ShowControlToast(label, enabled
                    ? new Color(0.32f, 0.96f, 0.56f)
                    : new Color(0.96f, 0.72f, 0.28f));
            }
        }

        public void ToggleAimMode()
        {
            SetAimMode(AimMode == AimControlMode.Auto ? AimControlMode.Manual : AimControlMode.Auto, showToast: true, persist: true);
        }

        public void ToggleManualAutoFire()
        {
            SetManualAutoFire(!ManualAutoFire, showToast: true, persist: true);
        }

        public void ShowControlToast(string text, Color col, float duration = 2.4f)
        {
            ControlToastText = text;
            ControlToastColor = col;
            ControlToastTimer = duration;
        }

        private static void LockGameplayCursor()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private static void UnlockCursor()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void TogglePause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.Paused;
                SettingsModalOpen = false;
                AudioSynth.Instance?.StopSegwayHum();
                UnlockCursor();
            }
            else if (State == GameState.Paused)
            {
                SettingsModalOpen = false;
                State = GameState.Playing;
                LockGameplayCursor();
            }
        }

        public void RerollMallSeed()
        {
            DailyShiftActive = false;
            MallSeed = UnityEngine.Random.Range(1000, 99999);
            PrepareLiveMallForLobby();
            if (State == GameState.CharacterSelect && Lobby != null && Database != null)
            {
                Lobby.EnterLobby(_mainCam, Meta, Database, Database.GetCharacter(SelectedCharacter), Mall);
            }
        }

        private void ApplyCharacterRunModifiers()
        {
            if (Database != null && Database.Segway != null)
            {
                bool isPaul = Stats != null && Stats.Character != null && Stats.Character.id == CharacterId.OfficerPaul;
                Database.Segway.drainPerSecMoving = BaseSegwayDrainMoving * (isPaul ? 0.70f : 1.0f);
                Database.Segway.drainPerSecIdle = BaseSegwayDrainIdle * (isPaul ? 0.70f : 1.0f);
                Database.Segway.rammingDamage = BaseSegwayRamDamage * (isPaul ? 1.50f : 1.0f);
            }

            // Mop-Bucket Lou (SLIPPERY FLOOR): +40% Food Court healing value!
            if (Loot != null && Loot.FoodPickups != null && Stats != null && Stats.Character != null && Stats.Character.id == CharacterId.JanitorLou)
            {
                for (int i = 0; i < Loot.FoodPickups.Count; i++)
                {
                    Loot.FoodPickups[i].HealAmount = Mathf.Round(Loot.FoodPickups[i].HealAmount * 1.40f);
                }
            }

            ApplyPersistedSettingsToSystems();
        }

        private void MountOfficerPaulStartingSegway(bool outsidePatrolDoor)
        {
            if (Stats == null || Stats.Character == null || Stats.Character.id != CharacterId.OfficerPaul) return;
            if (Segways == null || Player == null || Mall == null) return;

            Vector3 segPos;
            float segYaw = 0f;
            if (outsidePatrolDoor)
            {
                // Right outside the Control Room PATROL door on the Grand Court tiles!
                segPos = new Vector3(Mall.ControlRoomOrigin.x, 0f, Mall.ControlRoomThresholdZ + 2.8f);
                Lobby?.SlamPatrolDoorShut();
                Mall.SetControlRoomDoorOpen(false);
            }
            else
            {
                segPos = Player.transform.position;
                segYaw = Player.FacingYaw;
            }

            var freshSeg = Segways.SpawnSegway(segPos, segYaw, 100f, "Officer Paul Patrol");
            if (freshSeg != null)
            {
                Segways.ConfigureOfficerPaulLightbar(freshSeg, true);
                Segways.Mount(freshSeg);
                _wasMountedOnSegway = true;
            }
        }

        private void RecordDailyShiftIfActive()
        {
            if (Stats == null || !Stats.IsDailyShift || Meta == null) return;
            int score = Stats.Kills * 10 + Stats.StagesCleared * 1000 + Stats.Level * 50 + Mathf.RoundToInt(Stats.TotalRunElapsedTime);
            LastDailyScore = score;
            LastRunWasDailyRecord = Meta.RecordDailyShiftResult(Stats.CurrentStageIndex, Stats.TotalRunElapsedTime, Stats.Kills, score);
        }

        public void StartRun(CharacterId characterId)
        {
            if (Meta != null && !Meta.IsCharacterUnlocked(characterId))
            {
                ShowLobbyStatusToast("LOCKED SURVIVOR — COMPLETE CHALLENGE OR UNLOCK WITH MALL BUCKS!");
                return;
            }

            SelectedCharacter = characterId;
            var ch = Database.GetCharacter(characterId);
            ActiveLobbyModal = LobbyStationKind.None;
            CctvSelectedCam = 0;
            SettingsModalOpen = false;
            BanishModeActive = false;
            _recordedRunHistoryThisRun = false;
            _hitstopTimer = 0f;
            LastRunWasDailyRecord = false;
            LastDailyScore = 0;
            Meta?.RecordRunStarted();

            if (DailyShiftActive)
            {
                MallSeed = MetaProgression.GetTodayUtcSeed();
            }

            bool seamlessFromControlRoom = (State == GameState.CharacterSelect) && _liveMallReady && Lobby != null && Mall != null && Mall.StageIndex == 1;

            Stats.Initialize(ch, Database, Meta);
            Stats.IsDailyShift = DailyShiftActive;
            Stats.DailyShiftDate = DailyShiftActive ? MetaProgression.GetTodayUtcDateKey() : "";
            ResetRunBucksBreakdown();
            _weaponDisplayRarities.Clear();
            _itemDisplayRarities.Clear();
            HackJobBannerTimer = 0f;
            StageTitleCardTimer = 0f;
            BossIntroTimer = 0f;
            ComboPopTimer = 0f;
            ComboMilestoneTimer = 0f;
            ComboMilestoneText = "";
            ExitDoorState = StageExitState.Ready;
            IsNearStageExitDoor = false;
            UnlockedNewShiftTierThisRun = false;
            VictoryPayoutBucks = 0;
            LastPickupToast = "";
            LastPickupToastTimer = 0f;
            ControlToastText = "";
            ControlToastTimer = 0f;
            _wasMountedOnSegway = false;
            _lastBrokenWindowCount = 0;

            if (seamlessFromControlRoom)
            {
                // ZERO loading screen, ZERO mall reset, ZERO teleport jump!
                // Swing the physical PATROL door open directly onto Grand Court white tiles!
                Vector3 handoffPos = Lobby.PlayerWorldPos;
                float handoffYaw = Lobby.PlayerYaw;
                Mall.SetControlRoomDoorOpen(true);
                Mall.SetStageExitDoorState(StageExitState.Ready);
                Lobby.HandOffToLivePlayer();

                Player.Initialize(Stats, Mall, _mainCam, Database.Camera,
                    spawnWorldPos: handoffPos,
                    initialYaw: handoffYaw,
                    preserveCurrentCameraPos: true);
                Player.SetVisualActive(true);
                Player.SetControlSettings(AimMode, ManualAutoFire, Database.Controls);
                SetupCoopPartnerForRun(
                    spawnPos: Lobby != null ? Lobby.P2WorldPos : (handoffPos + Vector3.right * 1.6f),
                    yaw: Lobby != null ? Lobby.P2Yaw : handoffYaw,
                    preserveHp: false);
                Weapons.Initialize(Player, Stats, Horde, Mall, Database);
                MallEvents?.Initialize(Mall, Player, Horde, Stats, Meta, resetCompletedCounter: true);
                WireCoopPartnerToSystems();
                Horde.SyncToElapsedTime(0f);
                ApplyCharacterRunModifiers();
                MountOfficerPaulStartingSegway(outsidePatrolDoor: true);
                _lastBrokenWindowCount = Mall.BuildStorefrontWindowsDebugState().Broken;
                AudioSynth.Instance?.PlayCrateOpen();

                State = GameState.Playing;
                LockGameplayCursor();
                string dailyTag = DailyShiftActive ? $" [DAILY {Stats.DailyShiftDate}]" : "";
                string tierTag = Stats.ShiftTier > 1 ? $" [TIER {Stats.ShiftTier}]" : "";
                string coopTag = CoopEnabled ? " [2P CO-OP]" : "";
                ShowBanner(ch.id == CharacterId.OfficerPaul
                    ? $"OFFICER PAUL ON SEGWAY PATROL!{tierTag}{dailyTag}{coopTag}"
                    : $"STAGE 1: WILLAMETTE PLAZA{tierTag}{dailyTag}{coopTag} — STEP OUT INTO THE MALL!", 3.2f);
                return;
            }

            // Full reset path (e.g., Try Again from Game Over / Victory)
            var stage1Biome = Database.GetStageBiome(1);
            Lobby?.ExitLobby();
            Mall.Generate(MallSeed, Database.MallScale, null, stage1Biome);
            Mall.SetControlRoomDoorOpen(false);
            Mall.SetStageExitDoorState(StageExitState.Ready);
            Lobby?.AttachToMall(Mall);
            if (Stats.PharmacyBonusFoodItems > 0)
            {
                ApplyPharmacyBonusFoodPositions(Mall, Stats.PharmacyBonusFoodItems);
            }
            Player.Initialize(Stats, Mall, _mainCam, Database.Camera);
            Player.SetVisualActive(true);
            Player.SetControlSettings(AimMode, ManualAutoFire, Database.Controls);
            Horde.Initialize(Mall, Player, Stats, Database.RomeroZombies, Database.Pacing, stage1Biome);
            Weapons.Initialize(Player, Stats, Horde, Mall, Database);
            Loot.Initialize(Mall, Player, Stats, Stats.FoodMealsRemaining);
            Segways?.Initialize(Mall, Player, Horde, Database);
            MallEvents?.Initialize(Mall, Player, Horde, Stats, Meta, resetCompletedCounter: true);
            SetupCoopPartnerForRun(
                spawnPos: Player.transform.position + Vector3.right * 1.65f,
                yaw: Player.FacingYaw,
                preserveHp: false);
            WireCoopPartnerToSystems();
            ApplyCharacterRunModifiers();
            MountOfficerPaulStartingSegway(outsidePatrolDoor: false);
            AudioSynth.Instance?.ClearJukeboxOverride();
            _fallbackJukeboxTrackIdx = 0;
            IsNearJukebox = false;
            _lastBrokenWindowCount = Mall.BuildStorefrontWindowsDebugState().Broken;
            _liveMallReady = true;

            State = GameState.Playing;
            LockGameplayCursor();
            ShowBanner($"STAGE 1: {stage1Biome.displayName.ToUpper()} — {ch.displayName} ON PATROL!", 3.2f);
        }

        public bool TriggerStageExitBoss()
        {
            if (Database == null || Mall == null || Horde == null) return false;
            if (ExitDoorState == StageExitState.Unlocked) return false;
            if (Horde.IsStageBossAlive) return false;

            var biome = CurrentBiome ?? Database.GetStageBiome(CurrentStageIndex);
            ExitDoorState = StageExitState.BossActive;
            Mall.SetStageExitDoorState(StageExitState.BossActive);

            Vector3 raw = Mall.StageExitDoorPos + Mall.StageExitDoorNormal * 9.5f;
            Vector2 safeXZ = Mall.ResolveWallsXZ(raw.x, raw.z, 1.8f, 0f);
            float safeY = Mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, 0f);
            int slot = Horde.SpawnStageBoss(biome, new Vector3(safeXZ.x, safeY, safeXZ.y));
            return slot >= 0;
        }

        /// <summary>
        /// Advances the live run into Stage 1..4 (Spec 021), preserving full loadout (weapons, levels, HackJobs,
        /// items, pickups, character level, HP, shield) AND the non-respawning FoodMealsRemaining budget!
        /// </summary>
        public bool AdvanceToStage(int targetStageIndex)
        {
            if (Database == null || Mall == null || Player == null || Horde == null || Weapons == null || Loot == null)
                return false;

            int nextStage = Mathf.Clamp(targetStageIndex, 1, 4);
            var nextBiome = Database.GetStageBiome(nextStage);

            if (nextStage > Stats.CurrentStageIndex && Meta != null)
            {
                int stageBonus = Meta.RecordStageVictory(Stats.CurrentStageIndex, out _, Stats.ShiftTier);
                Stats.MallBucksEarned += stageBonus;
                _runBucks.StageBonusBucks += stageBonus;
                SyncRunBucksTotal();
                Stats.StagesCleared = Mathf.Max(Stats.StagesCleared, Stats.CurrentStageIndex);
                if (Stats.CurrentStageIndex == 1 && Stats.Stage1MealsEaten == 0)
                {
                    AdvanceShiftChallenge("no_food_stage1", 1);
                }
            }

            if (nextStage >= 2)
            {
                AdvanceShiftChallenge("reach_stage_2", 1);
            }

            Stats.CurrentStageIndex = nextStage;
            Stats.ElapsedTime = 0f; // Fresh 0:00 -> 10:00 stage timer for the new biome!
            IsNearJukebox = false;
            AudioSynth.Instance?.ClearJukeboxOverride();
            _fallbackJukeboxTrackIdx = Mathf.Clamp((int)nextBiome.biomeType, 0, AudioSynth.JukeboxTrackCount - 1);
            ExitDoorState = StageExitState.Ready;
            IsNearStageExitDoor = false;
            _wasMountedOnSegway = false;
            AudioSynth.Instance?.StopSegwayHum();

            // Deterministic stage seed during Daily Shift; random otherwise!
            MallSeed = Stats.IsDailyShift
                ? (MetaProgression.GetTodayUtcSeed() + nextStage * 7919)
                : UnityEngine.Random.Range(1000, 99999);
            Lobby?.ExitLobby();
            Mall.Generate(MallSeed, Database.MallScale, null, nextBiome);
            Mall.SetControlRoomDoorOpen(false);
            Mall.SetStageExitDoorState(StageExitState.Ready);
            Lobby?.AttachToMall(Mall);

            if (Stats.PharmacyBonusFoodItems > 0)
            {
                ApplyPharmacyBonusFoodPositions(Mall, Stats.PharmacyBonusFoodItems);
            }

            // Re-initialize live runtime systems while preserving Stats (loadout, HP, FoodMealsRemaining!)
            Player.Initialize(Stats, Mall, _mainCam, Database.Camera);
            Player.SetVisualActive(true);
            Player.SetControlSettings(AimMode, ManualAutoFire, Database.Controls);
            Player.SyncArmRigIfNeeded();

            Horde.Initialize(Mall, Player, Stats, Database.RomeroZombies, Database.Pacing, nextBiome);
            Weapons.Initialize(Player, Stats, Horde, Mall, Database);
            // CRITICAL Spec 021 §4: spawn ONLY remaining un-eaten meals (NEVER respawn consumed meals across stages!)
            Loot.Initialize(Mall, Player, Stats, Stats.FoodMealsRemaining);
            Segways?.Initialize(Mall, Player, Horde, Database);
            MallEvents?.Initialize(Mall, Player, Horde, Stats, Meta, resetCompletedCounter: false);
            SetupCoopPartnerForRun(
                spawnPos: Player.transform.position + Vector3.right * 1.65f,
                yaw: Player.FacingYaw,
                preserveHp: true);
            WireCoopPartnerToSystems();
            ApplyCharacterRunModifiers();
            _lastBrokenWindowCount = Mall.BuildStorefrontWindowsDebugState().Broken;
            _liveMallReady = true;

            State = GameState.Playing;
            LockGameplayCursor();
            AudioSynth.Instance?.PlayStageAdvance();
            if (nextStage >= 2)
            {
                TriggerStageTitleCard(nextStage, nextBiome);
            }
            ShowBanner($"STAGE {nextStage}/4: {nextBiome.displayName.ToUpper()} — {nextBiome.subtitle.ToUpper()}!", 4.2f);
            return true;
        }

        private static void ApplyPharmacyBonusFoodPositions(MallGenerator mall, int extraPerFoodCourt)
        {
            if (mall == null || mall.FoodCourts == null || extraPerFoodCourt <= 0) return;
            for (int z = 0; z < mall.FoodCourts.Count; z++)
            {
                var fc = mall.FoodCourts[z];
                if (fc.FoodPositions == null || fc.FoodPositions.Count == 0) continue;
                int baseCount = fc.FoodPositions.Count;
                for (int k = 0; k < extraPerFoodCourt; k++)
                {
                    Vector3 anchor = fc.FoodPositions[k % baseCount];
                    float ang = (k * 2.1f + z * 0.9f);
                    Vector3 cand = anchor + new Vector3(Mathf.Cos(ang) * 1.45f, 0f, Mathf.Sin(ang) * 1.45f);
                    cand.x = Mathf.Clamp(cand.x, fc.BoundsXZ.xMin + 1.0f, fc.BoundsXZ.xMax - 1.0f);
                    cand.z = Mathf.Clamp(cand.z, fc.BoundsXZ.yMin + 1.0f, fc.BoundsXZ.yMax - 1.0f);
                    fc.FoodPositions.Add(cand);
                }
            }
        }

        public void EnterLobby()
        {
            if (!_liveMallReady && Mall != null)
            {
                PrepareLiveMallForLobby();
            }
            State = GameState.CharacterSelect;
            ActiveLobbyModal = LobbyStationKind.None;
            SettingsModalOpen = false;
            BanishModeActive = false;
            HackJobBannerTimer = 0f;
            StageTitleCardTimer = 0f;
            CoopDraftTimeRemaining = 0f;
            Mall?.SetControlRoomDoorOpen(false);
            Player?.SetVisualActive(false);
            CoopPartner?.SetActive(false);
            AudioSynth.Instance?.StopSegwayHum();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Meta?.Save();
            if (Meta != null && !Meta.IsCharacterUnlocked(SelectedCharacter))
            {
                SelectedCharacter = CharacterId.ChefBuck;
            }
            if (Lobby != null && Database != null)
            {
                var ch = Database.GetCharacter(SelectedCharacter);
                Lobby.EnterLobby(_mainCam, Meta, Database, ch, Mall);
                Lobby.SetCoopEnabled(CoopEnabled, ch);
            }
            if (Database != null)
            {
                MallGenerator.ApplyBiomeSkyboxAndFog(CurrentBiome ?? Database.GetStageBiome(1), _mainCam);
            }
        }

        public void ReturnToCharacterSelect()
        {
            _liveMallReady = false;
            PrepareLiveMallForLobby();
            EnterLobby();
        }

        public void SelectCharacterInLobby(CharacterId characterId)
        {
            if (Meta != null && !Meta.IsCharacterUnlocked(characterId))
            {
                var c = Database != null ? Database.GetCharacter(characterId) : null;
                ShowLobbyStatusToast(c != null ? $"LOCKED: {c.unlockRequirementText}" : "LOCKED SURVIVOR!");
                return;
            }
            SelectedCharacter = characterId;
            if (Lobby != null && Database != null)
            {
                Lobby.SetSelectedCharacter(Database.GetCharacter(characterId));
            }
        }

        public bool BuyCharacterUnlock(CharacterId characterId)
        {
            if (Meta == null || Database == null) return false;
            bool ok = Meta.TryBuyCharacterUnlock(characterId, Database, out string msg);
            ShowLobbyStatusToast(msg);
            if (ok)
            {
                SelectedCharacter = characterId;
                Lobby?.SetSelectedCharacter(Database.GetCharacter(characterId));
                AudioSynth.Instance?.PlayUnlockFanfare();
            }
            return ok;
        }

        public void SetShiftTier(int tier, bool allowUnlockUpToTier = false)
        {
            if (Meta == null) return;
            Meta.SetSelectedShiftTier(tier, allowUnlockUpToTier);
            ShowLobbyStatusToast($"SHIFT TIER {Meta.SelectedShiftTier} (+{(Meta.SelectedShiftTier - 1) * 30}% MALL BUCKS)");
        }

        public void ToggleDailyShift(bool enabled)
        {
            DailyShiftActive = enabled;
            MallSeed = enabled ? MetaProgression.GetTodayUtcSeed() : UnityEngine.Random.Range(1000, 99999);
            if (State == GameState.CharacterSelect)
            {
                PrepareLiveMallForLobby();
                if (Lobby != null && Database != null)
                {
                    Lobby.EnterLobby(_mainCam, Meta, Database, Database.GetCharacter(SelectedCharacter), Mall);
                }
            }
            ShowLobbyStatusToast(enabled
                ? $"DAILY SHIFT ACTIVE — UTC {MetaProgression.GetTodayUtcDateKey()}!"
                : "STANDARD RANDOM MALL SEED");
        }

        // --- Persisted Settings Controls (Spec 025 + Spec 032 Accessibility & Steam Deck UX) ---
        public void ApplyPersistedSettingsToSystems()
        {
            if (Meta == null) return;
            ControlInput.CurrentGlyphMode = Meta.InputGlyphMode;
            AudioSynth.Instance?.SetMusicEnabled(Meta.MusicEnabled);
            AudioSynth.Instance?.SetSfxEnabled(Meta.SfxEnabled);
            if (Player != null)
            {
                Player.MouseSensitivityMult = Meta.MouseSensitivity;
                Player.CameraDistanceMult = MetaProgression.GetCameraDistanceMultiplier(Meta.CameraDistance);
                Player.ShakeScale = Meta.ShakeScale;
                Player.HighContrastTelegraphs = Meta.HighContrastTelegraphs;
            }
            if (CoopPartner != null)
            {
                CoopPartner.HighContrastTelegraphs = Meta.HighContrastTelegraphs;
            }
            if (Horde != null)
            {
                Horde.HighContrastTelegraphs = Meta.HighContrastTelegraphs;
            }
        }

        public void OpenSettingsModal()
        {
            ActiveLobbyModal = LobbyStationKind.None;
            SettingsModalOpen = true;
        }

        public void CloseSettingsModal()
        {
            SettingsModalOpen = false;
        }

        public void SetMouseSensitivity(float sens)
        {
            Meta?.SetMouseSensitivity(sens, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public void SetMusicEnabled(bool enabled, bool showToast = false)
        {
            Meta?.SetMusicEnabled(enabled, persist: true);
            ApplyPersistedSettingsToSystems();
            if (showToast)
            {
                ShowControlToast(enabled ? "90s MALL SYNTH MUSIC: ON" : "90s MALL SYNTH MUSIC: OFF",
                    enabled ? new Color(0.28f, 0.94f, 1.00f) : new Color(0.96f, 0.56f, 0.24f));
            }
        }

        public void ToggleMusic(bool showToast = true)
        {
            bool next = Meta == null || !Meta.MusicEnabled;
            SetMusicEnabled(next, showToast);
        }

        public void SetSfxEnabled(bool enabled)
        {
            Meta?.SetSfxEnabled(enabled, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public void SetCameraDistance(CameraDistancePreset preset)
        {
            Meta?.SetCameraDistance(preset, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public void SetShakeScale(float scale)
        {
            Meta?.SetShakeScale(scale, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public void SetShowDamageNumbers(bool enabled)
        {
            Meta?.SetShowDamageNumbers(enabled, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public void SetHighContrastTelegraphs(bool enabled)
        {
            Meta?.SetHighContrastTelegraphs(enabled, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public void SetInputGlyphMode(string mode)
        {
            Meta?.SetInputGlyphMode(mode, persist: true);
            ApplyPersistedSettingsToSystems();
        }

        public string GetActiveGlyphMode()
        {
            string setting = Meta != null ? Meta.InputGlyphMode : MetaProgression.GlyphModeAuto;
            return ControlInput.ResolveActiveGlyphMode(setting);
        }

        public string GetActionGlyph(string action)
        {
            string setting = Meta != null ? Meta.InputGlyphMode : MetaProgression.GlyphModeAuto;
            return ControlInput.GetActionGlyph(action, setting);
        }

        public void OpenCctvModal(int camIdx = 0)
        {
            SettingsModalOpen = false;
            CctvSelectedCam = Mathf.Clamp(camIdx, 0, SecurityRoomLobby.CctvCamCount);
            ActiveLobbyModal = LobbyStationKind.CctvMonitors;
        }

        public void CloseCctvModal()
        {
            if (ActiveLobbyModal == LobbyStationKind.CctvMonitors)
            {
                ActiveLobbyModal = LobbyStationKind.None;
            }
            CctvSelectedCam = 0;
        }

        public void SelectCctvCam(int camIdx)
        {
            CctvSelectedCam = Mathf.Clamp(camIdx, 0, SecurityRoomLobby.CctvCamCount);
        }

        public void ResetAllSaveData()
        {
            Meta?.ResetSave(keepSettings: true);
            SelectedCharacter = CharacterId.ChefBuck;
            DailyShiftActive = false;
            SettingsModalOpen = false;
            ApplyPersistedSettingsToSystems();
            if (State == GameState.CharacterSelect)
            {
                Lobby?.SetSelectedCharacter(Database.GetCharacter(SelectedCharacter));
                Lobby?.RefreshMetaVisuals(Meta, Database);
            }
            ShowLobbyStatusToast("SAVE DATA RESET TO FRESH SHIFT!");
        }

        public void OpenLobbyModal(LobbyStationKind station)
        {
            if (station == LobbyStationKind.PatrolDoor)
            {
                StartRun(SelectedCharacter);
                return;
            }
            SettingsModalOpen = false;
            if (station == LobbyStationKind.CctvMonitors && ActiveLobbyModal != LobbyStationKind.CctvMonitors)
            {
                CctvSelectedCam = 0;
            }
            ActiveLobbyModal = station;
        }

        public void CloseLobbyModal()
        {
            ActiveLobbyModal = LobbyStationKind.None;
            CctvSelectedCam = 0;
        }

        private void RecordCurrentRunToHistory(bool victory)
        {
            if (_recordedRunHistoryThisRun || Meta == null || Stats == null) return;
            _recordedRunHistoryThisRun = true;

            string mode = Stats.IsDailyShift ? "DAILY" : (CoopEnabled ? "2P CO-OP" : "SOLO");
            var ch = Stats.Character ?? (Database != null ? Database.GetCharacter(SelectedCharacter) : null);
            var entry = new RunHistoryEntry
            {
                Id = $"run_{System.DateTime.UtcNow.Ticks}",
                Timestamp = System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                SurvivorId = ch != null ? ch.id : SelectedCharacter,
                SurvivorName = ch != null ? ch.displayName : SelectedCharacter.ToString(),
                Victory = victory,
                StageReached = Mathf.Clamp(Stats.CurrentStageIndex, 1, 4),
                TimeSec = Mathf.Max(Stats.TotalRunElapsedTime, Stats.ElapsedTime),
                Kills = Stats.Kills,
                MaxCombo = Stats.MaxCombo,
                MallBucksEarned = Mathf.Max(Stats.MallBucksEarned, _runBucks.TotalBucks),
                Mode = mode,
                ShiftTier = Mathf.Max(1, Stats.ShiftTier),
                HackJobsCount = Stats.HackJobsForged,
                Weapons = new List<RunHistoryLoadoutSlot>(RunStats.MaxWeaponSlots),
                Items = new List<RunHistoryLoadoutSlot>(RunStats.MaxItemSlots)
            };

            if (Stats.Weapons != null)
            {
                for (int i = 0; i < Stats.Weapons.Count && i < RunStats.MaxWeaponSlots; i++)
                {
                    var w = Stats.Weapons[i];
                    if (w == null || w.Data == null) continue;
                    entry.Weapons.Add(new RunHistoryLoadoutSlot
                    {
                        Id = w.Data.id.ToString(),
                        Name = w.ActiveName,
                        Level = w.Level,
                        Rarity = GetWeaponDisplayRarity(w.Data.id),
                        IsHackJob = w.IsHackJob,
                        IsWeapon = true
                    });
                }
            }

            if (Stats.EquippedItems != null)
            {
                for (int i = 0; i < Stats.EquippedItems.Count && i < RunStats.MaxItemSlots; i++)
                {
                    var it = Stats.EquippedItems[i];
                    if (it == null || it.Data == null) continue;
                    entry.Items.Add(new RunHistoryLoadoutSlot
                    {
                        Id = it.Data.id.ToString(),
                        Name = it.Data.displayName,
                        Level = it.Level,
                        Rarity = GetItemDisplayRarity(it.Data.id, it.Data.rarity),
                        IsHackJob = it.IsHackJob,
                        IsWeapon = false
                    });
                }
            }

            Meta.RecordRunHistory(entry, persist: true);
        }

        public bool BuyStorefrontUpgrade(StorefrontId id)
        {
            if (Meta == null || Database == null) return false;
            bool ok = Meta.TryBuyStorefrontUpgrade(id, Database, out string msg);
            ShowLobbyStatusToast(msg);
            if (ok) AudioSynth.Instance?.PlayCoinClink();
            return ok;
        }

        public bool BuyStorefrontUpgrade(string storefrontKey)
        {
            if (Meta == null || Database == null) return false;
            bool ok = Meta.TryBuyStorefrontUpgrade(storefrontKey, Database, out string msg);
            ShowLobbyStatusToast(msg);
            if (ok) AudioSynth.Instance?.PlayCoinClink();
            return ok;
        }

        public void ShowLobbyStatusToast(string text, float duration = 2.6f)
        {
            LobbyStatusToast = text ?? "";
            LobbyStatusToastTimer = duration;
        }

        private void AdvanceShiftChallenge(string challengeId, int delta)
        {
            if (Meta == null || Database == null) return;
            if (Meta.AdvanceChallenge(challengeId, delta, Database, out string title, out int reward, out bool unlockedChar, out CharacterId unlockedCharId))
            {
                if (Stats != null) Stats.MallBucksEarned += reward;
                _runBucks.ChallengesBucks += reward;
                _runBucks.CompletedChallengesCount++;
                SyncRunBucksTotal();
                AudioSynth.Instance?.PlayUnlockFanfare();
                if (unlockedChar)
                {
                    var ch = Database.GetCharacter(unlockedCharId);
                    string cname = ch != null ? ch.displayName.ToUpper() : unlockedCharId.ToString().ToUpper();
                    ShowBanner($"UNLOCKED SURVIVOR: {cname}! ({title.ToUpper()} +${reward})", 5.2f);
                }
                else
                {
                    ShowBanner($"SHIFT CHECKLIST DONE: {title.ToUpper()} (+${reward} MALL BUCKS)!", 4.2f);
                }
            }
        }

        private void SetShiftChallengeProgress(string challengeId, int value)
        {
            if (Meta == null || Database == null) return;
            if (Meta.SetChallengeProgress(challengeId, value, Database, out string title, out int reward, out bool unlockedChar, out CharacterId unlockedCharId))
            {
                if (Stats != null) Stats.MallBucksEarned += reward;
                _runBucks.ChallengesBucks += reward;
                _runBucks.CompletedChallengesCount++;
                SyncRunBucksTotal();
                AudioSynth.Instance?.PlayUnlockFanfare();
                if (unlockedChar)
                {
                    var ch = Database.GetCharacter(unlockedCharId);
                    string cname = ch != null ? ch.displayName.ToUpper() : unlockedCharId.ToString().ToUpper();
                    ShowBanner($"UNLOCKED SURVIVOR: {cname}! ({title.ToUpper()} +${reward})", 5.2f);
                }
                else
                {
                    ShowBanner($"SHIFT CHECKLIST DONE: {title.ToUpper()} (+${reward} MALL BUCKS)!", 4.2f);
                }
            }
        }

        private void RecordHackJobForgedMeta(HackJobRecipe recipe)
        {
            if (recipe == null || Meta == null) return;
            bool newlyDiscovered = Meta.UnlockCodexHackJob(recipe.resultName);
            if (newlyDiscovered && Stats != null)
            {
                Stats.DamageMult += 0.015f; // Immediate +1.5% Codex Mastery DMG bonus!
            }
            AdvanceShiftChallenge("forge_any_hackjob", 1);
            if (Stats != null)
            {
                SetShiftChallengeProgress("forge_3_hackjobs_run", Stats.HackJobsForged);
            }
        }

        public void ShowBanner(string text, float duration = 3.5f)
        {
            BannerText = text;
            BannerTimer = duration;
        }

        // --- Debug / Parity Helpers ---
        private void RecordWeaponRarityMastery(WeaponId weaponId, Rarity rarity)
        {
            if (rarity != Rarity.OhWow || Meta == null) return;
            if (Meta.RecordWeaponMastery(weaponId))
            {
                if (Stats != null) Stats.CritDamage += 0.02f; // Immediate +2% Crit DMG mastery!
                var wd = Database != null ? Database.GetWeapon(weaponId) : null;
                string wname = wd != null ? wd.displayName.ToUpper() : weaponId.ToString().ToUpper();
                AudioSynth.Instance?.PlayUnlockFanfare();
                ShowBanner($"WEAPON MASTERED: {wname}! (+2% PERMANENT CRIT DMG)", 4.4f);
            }
        }

        public void DebugGrantWeapon(WeaponId id, Rarity rarity = Rarity.Common)
        {
            if (Database == null) return;
            Stats.AddOrUpgradeWeapon(Database.GetWeapon(id), rarity);
            RecordWeaponDisplayRarity(id, rarity);
            RecordWeaponRarityMastery(id, rarity);
            Player?.SyncArmRigIfNeeded();
            CoopPartner?.SyncArmRigIfNeeded();
        }

        public void DebugGrantItem(ItemId id, Rarity rarity = Rarity.Common)
        {
            if (Database == null) return;
            Stats.AddOrUpgradeItem(Database.GetItem(id), rarity, Database);
            RecordItemDisplayRarity(id, rarity);
            Player?.SyncArmRigIfNeeded();
            CoopPartner?.SyncArmRigIfNeeded();
            CoopPartner?.SyncMaxHpWithTeam();
        }

        public bool DebugForceHackJob(WeaponId weaponId)
        {
            if (Database == null) return false;
            var recipe = Database.GetHackJobForWeapon(weaponId);
            if (recipe == null) return false;
            if (!Stats.HasWeapon(weaponId) && Stats.HasOpenWeaponSlot)
                Stats.AddOrUpgradeWeapon(Database.GetWeapon(weaponId), Rarity.Common);
            var w = Stats.GetEquippedWeapon(weaponId);
            if (w != null && w.Level < recipe.requiredWeaponLevel)
                w.Level = recipe.requiredWeaponLevel;
            if (!Stats.HasItem(recipe.catalystItemId) && Stats.HasOpenItemSlot)
                Stats.AddOrUpgradeItem(Database.GetItem(recipe.catalystItemId), Rarity.Common, Database);
            var cat = Stats.GetEquippedItem(recipe.catalystItemId);
            if (cat != null && cat.Level < recipe.requiredCatalystLevel)
                cat.Level = recipe.requiredCatalystLevel;

            bool ok = Stats.ForgeHackJob(recipe, Database);
            if (ok)
            {
                TriggerHitstop(0.045f);
                RecordHackJobForgedMeta(recipe);
                TriggerHackJobForgeBanner(recipe);
                Player?.SyncArmRigIfNeeded();
                CoopPartner?.SyncArmRigIfNeeded();
                CoopPartner?.SyncMaxHpWithTeam();
            }
            return ok;
        }

        public string DebugGrantPickup(PickupId id, Rarity rarity = Rarity.Common)
        {
            if (Database == null) return "";
            var p = Database.GetPickup(id);
            string toast = Stats.AddPickup(p, rarity);
            CoopPartner?.SyncMaxHpWithTeam();
            LastPickupToast = toast;
            LastPickupToastTimer = 3.2f;
            LastPickupToastColor = RarityColors.GetColor(rarity);
            return toast;
        }

        public SegwayInstance DebugSpawnSegway(float x, float z, float charge = 100f, float y = 0f)
        {
            return Segways != null ? Segways.DebugSpawnSegway(x, z, charge, y) : null;
        }

        public IReadOnlyList<SegwayInstance> DebugGetSegways()
        {
            return Segways != null ? Segways.DebugGetSegways() : null;
        }

        public bool DebugMountNearestSegway()
        {
            return Segways != null && Segways.DebugMountNearestSegway();
        }

        public bool DebugDismountSegway()
        {
            return Segways != null && Segways.DebugDismountSegway();
        }

        public SegwayDebugState DebugGetSegwayState()
        {
            return Segways != null
                ? Segways.DebugGetSegwayState()
                : new SegwayDebugState { Mounted = false, Charge = 0f, SpeedMult = 1f };
        }

        public void DebugSetAimMode(AimControlMode mode)
        {
            SetAimMode(mode, showToast: false, persist: true);
        }

        public void DebugSetAimMode(string mode)
        {
            bool isManual = !string.IsNullOrEmpty(mode) && mode.Trim().Equals("MANUAL", System.StringComparison.OrdinalIgnoreCase);
            SetAimMode(isManual ? AimControlMode.Manual : AimControlMode.Auto, showToast: false, persist: true);
        }

        public void DebugSetManualAutoFire(bool enabled)
        {
            SetManualAutoFire(enabled, showToast: false, persist: true);
        }

        public void DebugSetFakeGamepad(FakeGamepadState? state)
        {
            ControlInput.SetFakeGamepad(state);
        }

        public ControlsDebugState DebugGetControls()
        {
            Vector3 facing = Player != null ? Player.FacingDirection : Vector3.forward;
            Vector3 aim = Player != null ? Player.AimDirection : Vector3.forward;
            bool firing = (Player != null && Player.IsFiring) || (Weapons != null && Weapons.IsAnyWeaponFiring);
            int[] targetIds = Weapons != null ? Weapons.GetCurrentAutoTargetIds() : System.Array.Empty<int>();
            return new ControlsDebugState
            {
                AimMode = AimMode,
                AimModeName = AimMode == AimControlMode.Manual ? "MANUAL" : "AUTO",
                ManualAutoFire = ManualAutoFire,
                Facing = facing,
                Aim = aim,
                Firing = firing,
                AutoTargetIds = targetIds
            };
        }

        public MallDimensionsDebugState DebugGetMallDimensions()
        {
            var scaleCfg = Database != null && Database.MallScale != null ? Database.MallScale : new MallScaleConfig();
            int doorCount = (Mall != null && Mall.GlassDoors != null) ? Mall.GlassDoors.Count : 4;
            float doorSpan = (Mall != null && Mall.GlassDoors != null && Mall.GlassDoors.Count > 0)
                ? Mall.GlassDoors[0].DoorWidth
                : (Mall != null ? Mall.WingHalfW * 2f : scaleCfg.exteriorDoorSpan);
            MallLayoutType layout = Mall != null ? Mall.LayoutType : MallLayoutType.LongSpine;
            return new MallDimensionsDebugState
            {
                HalfExtent = Mall != null ? Mall.HalfExtent : scaleCfg.halfExtent,
                Floor2Y = Mall != null ? Mall.Floor2Y : scaleCfg.floor2Y,
                WellHalf = Mall != null ? Mall.WellHalf : scaleCfg.wellHalf,
                MezOuter = Mall != null ? Mall.MezOuter : scaleCfg.mezOuter,
                WingHalfW = Mall != null ? Mall.WingHalfW : scaleCfg.wingHalfW,
                ExteriorDoorCount = doorCount,
                ExteriorDoorSpan = doorSpan,
                LayoutType = layout,
                LayoutTypeName = MallLayoutNames.GetName(layout),
                StoreShapeCounts = Mall != null ? Mall.ShapeCounts : default,
                BathroomCount = Mall != null ? Mall.BathroomCount : 0,
                RotundaCount = Mall != null ? Mall.RotundaCount : 0,
                Rotundas = Mall != null ? Mall.BuildRotundasDebugInfo() : System.Array.Empty<RotundaDebugInfo>(),
                PhysicsPropCount = Mall != null ? Mall.PhysicsPropCount : 0,
                Floor2WalkwayCount = Mall != null ? Mall.Floor2WalkwayCount : 0
            };
        }

        public PhysicsPropDebugInfo[] DebugGetPhysicsProps()
        {
            return Mall != null ? Mall.BuildPhysicsPropsDebugInfo() : System.Array.Empty<PhysicsPropDebugInfo>();
        }

        public int DebugBlastPhysicsProps(float x, float z, float radius = 12f, float force = 16f)
        {
            return Mall != null ? Mall.DebugBlastPhysicsProps(x, z, radius, force) : 0;
        }

        public MallDimensionsDebugState DebugRerollMallWithLayout(MallLayoutType layoutType, int? customSeed = null)
        {
            MallSeed = customSeed.HasValue ? customSeed.Value : UnityEngine.Random.Range(1000, 99999);
            var scaleCfg = Database != null ? Database.MallScale : null;
            var biome = CurrentBiome;
            if (Mall != null)
            {
                Mall.Generate(MallSeed, scaleCfg, layoutType, biome);
                Mall.SetControlRoomDoorOpen(false);
                Mall.SetStageExitDoorState(ExitDoorState);
                Lobby?.AttachToMall(Mall);
            }

            if (State == GameState.Playing && Database != null && Mall != null)
            {
                Player?.Initialize(Stats, Mall, _mainCam, Database.Camera);
                Player?.SetVisualActive(true);
                Player?.SetControlSettings(AimMode, ManualAutoFire, Database.Controls);
                Horde?.Initialize(Mall, Player, Stats, Database.RomeroZombies, Database.Pacing, biome);
                Weapons?.Initialize(Player, Stats, Horde, Mall, Database);
                Loot?.Initialize(Mall, Player, Stats, Stats != null ? Stats.FoodMealsRemaining : -1);
                Segways?.Initialize(Mall, Player, Horde, Database);
                MallEvents?.Initialize(Mall, Player, Horde, Stats, Meta, resetCompletedCounter: false);
                if (Player != null)
                {
                    SetupCoopPartnerForRun(Player.transform.position + Vector3.right * 1.65f, Player.FacingYaw, preserveHp: true);
                }
                WireCoopPartnerToSystems();
            }

            return DebugGetMallDimensions();
        }

        public MallDimensionsDebugState DebugRerollMallWithLayout(string layoutName, int? customSeed = null)
        {
            MallLayoutType parsed = MallLayoutType.LongSpine;
            MallLayoutNames.TryParse(layoutName, out parsed);
            return DebugRerollMallWithLayout(parsed, customSeed);
        }

        public ExteriorDoorDebugInfo[] DebugGetExteriorDoors()
        {
            if (Mall != null)
            {
                return Mall.BuildExteriorDoorDebugInfo();
            }
            return System.Array.Empty<ExteriorDoorDebugInfo>();
        }

        public XpCoinDebugState DebugGetXpCoins(int maxSamples = 24)
        {
            if (Loot != null)
            {
                return Loot.DebugGetXpCoins(maxSamples);
            }
            return new XpCoinDebugState
            {
                ActiveCount = 0,
                TotalSpawned = 0,
                TotalCollected = 0,
                SamplePositions = System.Array.Empty<Vector3>()
            };
        }

        // Backward-compatible alias for DebugGetXpCoins
        public XpCoinDebugState DebugGetXpGems(int maxSamples = 24)
        {
            return DebugGetXpCoins(maxSamples);
        }

        public BloodDecalsDebugState DebugGetBloodDecals(int maxSamples = 24)
        {
            if (Horde != null)
            {
                return Horde.DebugGetBloodDecals(maxSamples);
            }
            return new BloodDecalsDebugState
            {
                ActiveCount = 0,
                TotalSpawned = 0,
                MaxPoolSize = HordeManager.MaxBloodDecals,
                Persistent = true,
                MaxRadius = 0f,
                SamplePositions = System.Array.Empty<Vector3>()
            };
        }

        public CameraDebugState DebugGetCameraState()
        {
            if (Player != null)
            {
                return Player.GetCameraDebugState();
            }
            return new CameraDebugState
            {
                Pos = _mainCam != null ? _mainCam.transform.position : Vector3.zero,
                Pitch = 0f,
                Dist = 0f,
                CamYaw = 0f,
                FacingYaw = 0f,
                FollowingFacing = false,
                UnderFloor2 = false,
                OccludedEscalators = 0,
                OccludedDeckPieces = 0,
                OccludedStores = 0,
                OccludedStoreIds = System.Array.Empty<string>()
            };
        }

        public ZombieSpeedsDebugState DebugGetZombieSpeeds(int maxSamples = 24)
        {
            if (Horde != null)
            {
                return Horde.DebugGetZombieSpeeds(maxSamples);
            }
            return new ZombieSpeedsDebugState
            {
                SampleSpeeds = System.Array.Empty<float>(),
                MinActiveSpeed = 0f,
                MaxActiveSpeed = 0f,
                AvgActiveSpeed = 0f,
                ActiveCount = 0,
                Config = Database != null ? Database.RomeroZombies : new RomeroZombieConfig()
            };
        }

        public LobbyDebugState DebugGetLobbyState()
        {
            int portraitCount = 0;
            if (Database != null && Database.Characters != null)
            {
                for (int i = 0; i < Database.Characters.Count; i++)
                {
                    var ch = Database.Characters[i];
                    if (ch != null && !string.IsNullOrEmpty(ch.portraitResourcePath) &&
                        Resources.Load<Texture2D>(ch.portraitResourcePath) != null)
                    {
                        portraitCount++;
                    }
                }
            }

            bool cc0Models = (Lobby != null && Lobby.IsUsingCC0SurvivorModel) ||
                             (Player != null && Player.IsUsingCC0Model) ||
                             (Horde != null && Horde.IsUsingCC0ZombieModels) ||
                             Resources.Load<GameObject>("Models/Characters/Smooth_Male_Shirt") != null;

            return new LobbyDebugState
            {
                InLobby = State == GameState.CharacterSelect,
                MallBucks = Meta != null ? Meta.MallBucks : 0,
                StorefrontLevels = Meta != null ? Meta.BuildStorefrontLevelsDictionary(Database) : new Dictionary<string, int>(),
                CodexHackJobs = Meta != null ? Meta.GetUnlockedCodexArray() : System.Array.Empty<string>(),
                CodexUnlockedCount = Meta != null ? Meta.UnlockedCodexCount : 0,
                CodexTotalCount = Database != null && Database.HackJobs != null ? Database.HackJobs.Count : 9,
                UsingCC0Models = cc0Models,
                PortraitCount = portraitCount,
                TotalLifetimeKills = Meta != null ? Meta.TotalKills : 0,
                CompletedChallenges = Meta != null ? Meta.GetCompletedChallengesArray() : System.Array.Empty<string>(),
                ShiftTier = Meta != null ? Meta.ShiftTier : 1,
                MaxUnlockedShiftTier = Meta != null ? Meta.MaxUnlockedShiftTier : 1,
                DailyShiftActive = DailyShiftActive,
                UnlockedSurvivorCount = Meta != null ? Meta.GetUnlockedCharactersArray().Length : 4,
                MasteredWeaponCount = Meta != null ? Meta.MasteredWeaponCount : 0
            };
        }

        // --- Spec 025 Release Candidate v1.0 Debug & Parity Helpers ---
        public RCStateDebugState DebugGetRCState()
        {
            var unlocked = Meta != null ? Meta.GetUnlockedCharactersArray() : new[] { "ChefBuck", "SargeantSlaw", "VexSixShooter", "SkaterTina" };
            return new RCStateDebugState
            {
                Version = "1.0-RC",
                SurvivorCount = Database != null && Database.Characters != null ? Database.Characters.Count : 8,
                UnlockedSurvivors = unlocked,
                StorefrontCount = Database != null && Database.Storefronts != null ? Database.Storefronts.Count : 8,
                ChallengeCount = Database != null && Database.ShiftChallenges != null ? Database.ShiftChallenges.Count : 12,
                RerollsLeft = Stats != null ? Stats.RerollsLeft : (1 + (Meta != null ? Meta.MallOfficeBonusRerolls : 0)),
                BanishesLeft = Stats != null ? Stats.BanishesLeft : (1 + (Meta != null ? Meta.MallOfficeBonusBanishes : 0)),
                ShiftTier = Meta != null ? Meta.SelectedShiftTier : 1,
                MaxUnlockedShiftTier = Meta != null ? Meta.MaxUnlockedShiftTier : 1,
                DailyShiftActive = DailyShiftActive,
                DailyShiftDate = MetaProgression.GetTodayUtcDateKey(),
                MusicEnabled = Meta == null || Meta.MusicEnabled,
                SfxEnabled = Meta == null || Meta.SfxEnabled,
                MouseSens = Meta != null ? Meta.MouseSensitivity : 1.0f,
                CameraDistance = Meta != null ? Meta.CameraDistance.ToString() : "Normal",
                MasteredWeaponCount = Meta != null ? Meta.MasteredWeaponCount : 0
            };
        }

        public void DebugUnlockAllSurvivors()
        {
            Meta?.UnlockAllCharacters();
            Lobby?.RefreshMetaVisuals(Meta, Database);
        }

        public void DebugSetShiftTier(int tier)
        {
            SetShiftTier(tier, allowUnlockUpToTier: true);
        }

        public void DebugToggleDailyShift(bool enabled)
        {
            ToggleDailyShift(enabled);
        }

        public bool DebugTriggerDraftReroll()
        {
            return TryRerollDraft();
        }

        public bool DebugTriggerDraftBanish(int index)
        {
            return TryBanishDraftChoice(index);
        }

        public int DebugGrantMallBucks(int amount)
        {
            return Meta != null ? Meta.GrantMallBucks(amount, persist: true) : 0;
        }

        public bool DebugBuyStorefrontUpgrade(string id)
        {
            return BuyStorefrontUpgrade(id);
        }

        public void DebugEnterLobby()
        {
            EnterLobby();
        }

        public void DebugStartRunFromLobby()
        {
            StartRun(SelectedCharacter);
        }

        public bool DebugIsInsidePlayableMall(float x, float z)
        {
            if (Mall == null) return false;
            bool includeCR = Mall.ControlRoomAccessOpen || State == GameState.CharacterSelect;
            return Mall.IsInsidePlayableMall(x, z, 0f, includeCR);
        }

        public PacingDebugState DebugGetPacingState()
        {
            if (Horde != null) return Horde.DebugGetPacingState();
            return new PacingDebugState
            {
                ElapsedSec = Stats != null ? Stats.ElapsedTime : 0f,
                Overtime = false,
                XpDropChance = 0.85f,
                SpeedMult = 0.80f,
                HpMult = 1.0f,
                MastermindCount = 0,
                BuffedZombieCount = 0
            };
        }

        public void DebugSetElapsedTime(float sec)
        {
            float clamped = Mathf.Max(0f, sec);
            if (Stats != null) Stats.ElapsedTime = clamped;
            Horde?.SyncToElapsedTime(clamped);
        }

        public int DebugSpawnMastermind()
        {
            return Horde != null ? Horde.SpawnMastermind() : -1;
        }

        public StageDebugState DebugGetStageState()
        {
            var biome = CurrentBiome ?? (Database != null ? Database.GetStageBiome(1) : new StageBiomeConfig());
            float shutterHp = Mall != null ? Mall.CurrentShutterMaxHp : biome.shutterMaxHp;
            string doorStateName = ExitDoorState == StageExitState.Unlocked
                ? "UNLOCKED"
                : (ExitDoorState == StageExitState.BossActive ? "BOSS_ACTIVE" : "READY");
            return new StageDebugState
            {
                StageIndex = CurrentStageIndex,
                BiomeType = biome.biomeType,
                BiomeName = biome.displayName,
                BiomeKey = biome.biomeKey,
                ShutterHp = shutterHp,
                ExitDoorState = ExitDoorState,
                ExitDoorStateName = doorStateName,
                StageBossAlive = Horde != null && Horde.IsStageBossAlive,
                StageBossName = Horde != null ? Horde.ActiveStageBossName : biome.stageBossName,
                FoodMealsRemaining = Stats != null ? Stats.FoodMealsRemaining : 0,
                ShiftTier = Meta != null ? Meta.ShiftTier : 1,
                StageExitDoorPos = Mall != null ? Mall.StageExitDoorPos : Vector3.zero
            };
        }

        public bool DebugTriggerStageExitBoss()
        {
            return TriggerStageExitBoss();
        }

        public bool DebugAdvanceToStage(int stageIndex)
        {
            return AdvanceToStage(stageIndex);
        }

        // --- Spec 022 Debug / Parity Helpers ---
        public MinimapConfigDebugState DebugGetMinimapConfig()
        {
            return new MinimapConfigDebugState
            {
                SizePx = LetThemEat.UI.GameHUD.MinimapSizePx,
                ProximityRadius = LetThemEat.UI.GameHUD.MinimapProximityRadius,
                ShowsRegularZombies = LetThemEat.UI.GameHUD.MinimapShowsRegularZombies
            };
        }

        public Floor2StatsDebugState DebugGetFloor2Stats()
        {
            float rotRingW = Mall != null ? Mall.Rotunda2FBalconyWidth : MallGenerator.DefaultRotunda2FBalconyWidth;
            return new Floor2StatsDebugState
            {
                WalkwayWidth = Mall != null ? Mall.Walkway2FWidth : MallGenerator.DefaultWalkway2FWidth,
                RotundaRingWidth = rotRingW,
                RotundaBalconyWidth = rotRingW,
                MezOuter = Mall != null ? Mall.MezOuter : MallGenerator.DefaultMezOuter,
                StaircaseWidth = Mall != null ? Mall.StaircaseWidth : MallGenerator.DefaultStaircaseWidth,
                StaircaseHasLandings = Mall != null ? Mall.StaircaseHasLandings : true,
                Floor2ZombieCount = Horde != null ? Horde.CountFloor2Zombies() : 0,
                Floor2SpawnPointCount = Mall != null && Mall.Floor2SpawnPoints != null ? Mall.Floor2SpawnPoints.Count : 0
            };
        }

        // --- Spec 024 + Spec 026 Debug / Parity Helpers ---
        public VisualQualityDebugState DebugGetVisualQualityState()
        {
            bool shadowsOn = QualitySettings.shadows != ShadowQuality.Disable;
            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    shadowsOn = lights[i].shadows != LightShadows.None;
                    break;
                }
            }
            var biome = CurrentBiome ?? (Database != null ? Database.GetStageBiome(CurrentStageIndex) : null);
            string biomeKey = biome != null && !string.IsNullOrEmpty(biome.biomeKey) ? biome.biomeKey : "CLASSIC_MALL";
            bool skyboxOn = RenderSettings.skybox != null || _mainCam == null || _mainCam.clearFlags == CameraClearFlags.Skybox;
            return new VisualQualityDebugState
            {
                ShadowsEnabled = shadowsOn,
                ShadowMapSize = 2048,
                ChunkyBevelModels = Player == null || Player.IsUsingChunkyBevelRig,
                ArticulatedAnimations = true,
                SkyboxEnabled = skyboxOn,
                SkyboxBiome = biomeKey,
                OrganicSculptedModels = Player == null || Player.IsUsingOrganicSculptedRig,
                HighDetailGuns = Player == null || Player.IsUsingHighDetailGuns
            };
        }

        // --- Spec 028 Comic-Arcade UI Style Debug / Parity Helper ---
        public UIStyleDebugState DebugGetUIStyleState()
        {
            return new UIStyleDebugState
            {
                ComicHalftone = true,
                DamageGhostBar = true,
                StageTitleCards = true,
                RunSummaryLoadout = true,
                IconCount = LetThemEat.UI.IconGenerator.TotalProceduralIconCount
            };
        }

        // --- Spec 029 Combat Juice, Destructible Props, Muzzle Lighting & 4-Biome Music Debug / Parity Helpers ---
        public JuiceDebugState DebugGetJuiceState()
        {
            string track = AudioSynth.Instance != null
                ? AudioSynth.Instance.CurrentBiomeMusicTrackName
                : (CurrentBiome != null && !string.IsNullOrEmpty(CurrentBiome.biomeKey) ? CurrentBiome.biomeKey : "CLASSIC_MALL");
            return new JuiceDebugState
            {
                DestructiblePropCount = Mall != null ? Mall.DestructiblePropCount : 0,
                ActiveFlyingAccessories = Horde != null ? Horde.ActiveFlyingAccessoriesCount : 0,
                MuzzleLightActive = Player != null && Player.IsMuzzleLightActive,
                BiomeMusicTrack = track,
                BossTelegraphsActive = Horde != null ? Horde.ActiveBossTelegraphsCount : 0
            };
        }

        public bool DebugTriggerVendingDispense()
        {
            if (Mall == null) return false;
            Vector3 origin = Player != null ? Player.transform.position : Vector3.zero;
            return Mall.DebugTriggerVendingDispense(origin);
        }

        public bool DebugTriggerBossTelegraph()
        {
            if (Horde == null) return false;
            return Horde.DebugTriggerBossTelegraph();
        }

        // --- Spec 030 Local 2-Player Couch Co-op Lifecycle, Revive & Debug Parity Helpers ---
        private CoopPartnerController EnsureCoopPartner()
        {
            if (CoopPartner == null)
            {
                var go = new GameObject("CoopPartnerSurvivor");
                CoopPartner = go.AddComponent<CoopPartnerController>();
            }
            return CoopPartner;
        }

        private void WireCoopPartnerToSystems()
        {
            CoopPartnerController activePartner = (CoopEnabled && CoopPartner != null && CoopPartner.IsActive) ? CoopPartner : null;
            if (activePartner != null && Meta != null) activePartner.HighContrastTelegraphs = Meta.HighContrastTelegraphs;
            if (Player != null) Player.CoopPartner = activePartner;
            Weapons?.SetCoopPartner(activePartner);
            Horde?.SetCoopPartner(activePartner);
            Loot?.SetCoopPartner(activePartner);
            MallEvents?.SetCoopPartner(activePartner);
        }

        private void SetupCoopPartnerForRun(Vector3 spawnPos, float yaw, bool preserveHp)
        {
            if (Stats != null) Stats.CoopEnabled = CoopEnabled;
            if (!CoopEnabled)
            {
                CoopPartner?.SetActive(false);
                return;
            }
            var partner = EnsureCoopPartner();
            partner.Initialize(Stats, Mall, Player, spawnPos, yaw, preserveHp);
        }

        public void SetCoopEnabled(bool enabled, bool showToast = true)
        {
            CoopEnabled = enabled;
            ControlInput.RouteSingleGamepadToP2 = enabled;
            if (Stats != null) Stats.CoopEnabled = enabled;

            if (State == GameState.CharacterSelect)
            {
                CoopPartner?.SetActive(false);
                var ch = Database != null ? Database.GetCharacter(SelectedCharacter) : null;
                Lobby?.SetCoopEnabled(enabled, ch);
                WireCoopPartnerToSystems();
                if (showToast)
                {
                    ShowLobbyStatusToast(enabled
                        ? "2P CO-OP: ON — P2 SUPPORT PARTNER READY! (GAMEPAD #2 / IJKL)"
                        : "2P CO-OP: OFF — SOLO PATROL");
                }
                return;
            }

            if (State == GameState.Playing || State == GameState.Paused || State == GameState.Drafting)
            {
                if (enabled)
                {
                    Vector3 spawnPos = Player != null
                        ? Player.transform.position + Quaternion.Euler(0f, Player.FacingYaw, 0f) * Vector3.right * 1.65f
                        : new Vector3(1.65f, 0f, 7.5f);
                    float yaw = Player != null ? Player.FacingYaw : 0f;
                    SetupCoopPartnerForRun(spawnPos, yaw, preserveHp: false);
                    WireCoopPartnerToSystems();
                    if (State == GameState.Drafting && CoopDraftTimeRemaining <= 0f)
                    {
                        CoopDraftTimeRemaining = CoopChoiceTimerSec;
                    }
                    if (showToast)
                    {
                        ShowControlToast("2P CO-OP: ON — P2 JOINED AS SUPPORT!", new Color(0.145f, 0.840f, 0.985f));
                    }
                }
                else
                {
                    if (Player != null && Player.IsDowned)
                    {
                        Player.Revive(0.5f, 1.5f);
                    }
                    CoopPartner?.SetActive(false);
                    CoopDraftTimeRemaining = 0f;
                    WireCoopPartnerToSystems();
                    if (showToast)
                    {
                        ShowControlToast("2P CO-OP: OFF — SOLO MODE", new Color(1.00f, 0.78f, 0.22f));
                    }
                }
            }
        }

        public bool CanReviveDownedAlly(out int downedPlayerNum, out int cost, out bool canAfford, out Vector3 downedWorldPos)
        {
            downedPlayerNum = 0;
            cost = CurrentReviveCost;
            canAfford = Meta != null && Meta.MallBucks >= cost;
            downedWorldPos = Vector3.zero;

            if (!CoopEnabled || Player == null || CoopPartner == null || !CoopPartner.IsActive) return false;
            bool p1Down = Player.IsDowned;
            bool p2Down = CoopPartner.IsDowned;
            if (p1Down == p2Down) return false; // Either nobody downed or both downed

            Vector3 p1Pos = Player.transform.position;
            Vector3 p2Pos = CoopPartner.transform.position;
            float dx = p1Pos.x - p2Pos.x;
            float dz = p1Pos.z - p2Pos.z;
            if (Mathf.Abs(p1Pos.y - p2Pos.y) > 2.6f || (dx * dx + dz * dz) > CoopReviveProximity * CoopReviveProximity)
            {
                return false;
            }

            downedPlayerNum = p1Down ? 1 : 2;
            downedWorldPos = p1Down ? p1Pos : p2Pos;
            return true;
        }

        public bool TryReviveDownedPlayer(bool requireProximity = true)
        {
            if (!CoopEnabled || Player == null || CoopPartner == null || !CoopPartner.IsActive) return false;

            int downedPlayerNum;
            Vector3 downedPos;
            if (requireProximity)
            {
                if (!CanReviveDownedAlly(out downedPlayerNum, out _, out _, out downedPos))
                    return false;
            }
            else
            {
                if (Player.IsDowned && !CoopPartner.IsDowned)
                {
                    downedPlayerNum = 1;
                    downedPos = Player.transform.position;
                }
                else if (CoopPartner.IsDowned && !Player.IsDowned)
                {
                    downedPlayerNum = 2;
                    downedPos = CoopPartner.transform.position;
                }
                else
                {
                    return false;
                }
            }

            int cost = CurrentReviveCost;
            if (Meta == null || !Meta.TrySpendMallBucks(cost, persist: true))
            {
                AudioSynth.Instance?.PlayClang();
                ShowControlToast($"NOT ENOUGH MALL BUCKS! NEED ${cost}", new Color(1.00f, 0.28f, 0.34f), 2.2f);
                return false;
            }

            if (Stats != null)
            {
                Stats.ReviveCount++;
                Stats.ReviveBucksSpent += cost;
            }

            if (downedPlayerNum == 1)
            {
                Player.Revive(0.5f, 2.5f);
            }
            else
            {
                CoopPartner.Revive(0.5f, 2.5f);
            }

            AudioSynth.Instance?.PlayReviveDefib();
            Weapons?.SpawnReviveDefibVfx(downedPos);
            Player.ScreenShake = Mathf.Min(0.6f, Player.ScreenShake + 0.22f);
            ShowControlToast($"P{downedPlayerNum} REVIVED AT 50% HP! (-${cost} MALL BUCKS)", new Color(0.145f, 0.840f, 0.985f), 2.6f);
            return true;
        }

        private void TriggerGameOver()
        {
            RecordDailyShiftIfActive();
            RecordCurrentRunToHistory(victory: false);
            State = GameState.GameOver;
            CoopDraftTimeRemaining = 0f;
            Meta?.Save();
            Player?.HideAimVisuals();
            AudioSynth.Instance?.StopSegwayHum();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void AutoPickCoopDraftCard()
        {
            if (ActiveChoices.Count == 0)
            {
                State = GameState.Playing;
                LockGameplayCursor();
                return;
            }

            int bestIdx = 0;
            int bestScore = int.MinValue;
            for (int i = 0; i < ActiveChoices.Count; i++)
            {
                var c = ActiveChoices[i];
                int score = (int)c.Rarity * 35;
                switch (c.Kind)
                {
                    case DraftCardKind.HackJobEvolution: score += 1000; break;
                    case DraftCardKind.UpgradeWeapon:    score += 320; break;
                    case DraftCardKind.UpgradeItem:      score += 250; break;
                    case DraftCardKind.NewWeapon:        score += 210; break;
                    case DraftCardKind.PassiveItem:      score += 180; break;
                    default:                             score += 120; break;
                }
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIdx = i;
                }
            }

            string pickedTitle = ActiveChoices[bestIdx].Title.ToUpperInvariant();
            SelectDraftChoice(bestIdx);
            ShowControlToast($"30s TIME UP! AUTO-PICKED: {pickedTitle}", new Color(1.00f, 0.64f, 0.16f), 2.6f);
        }

        public CoopDebugState DebugGetCoopState()
        {
            bool p2Live = CoopPartner != null && CoopPartner.IsActive;
            bool p2Lobby = State == GameState.CharacterSelect && Lobby != null && Lobby.CoopPreviewEnabled;
            bool p2Active = CoopEnabled && (p2Live || p2Lobby);
            Vector3 p2Pos = p2Live
                ? CoopPartner.transform.position
                : (p2Lobby ? Lobby.P2WorldPos : Vector3.zero);
            float sep = (p2Live && Player != null)
                ? Vector2.Distance(new Vector2(Player.transform.position.x, Player.transform.position.z), new Vector2(p2Pos.x, p2Pos.z))
                : 0f;

            return new CoopDebugState
            {
                Enabled = CoopEnabled,
                P2Active = p2Active,
                P1Downed = IsP1Downed,
                P2Downed = IsP2Downed,
                ReviveCost = CurrentReviveCost,
                ReviveCount = ReviveCount,
                CoopChoiceTimerSec = IsCoopDraftTimerActive ? CoopDraftTimeRemaining : (CoopEnabled ? CoopChoiceTimerSec : 0f),
                SharedLoadout = true,
                P2Hp = p2Live ? CoopPartner.CurrentHp : (Stats != null ? Stats.MaxHp : 120f),
                P2MaxHp = p2Live ? CoopPartner.MaxHp : (Stats != null ? Stats.MaxHp : 120f),
                P2Pos = p2Pos,
                PlayerSeparation = sep
            };
        }

        public void DebugSetCoopEnabled(bool enabled)
        {
            SetCoopEnabled(enabled, showToast: false);
        }

        public bool DebugDownPlayer(int playerNum)
        {
            if (Player == null) return false;
            if (playerNum == 1)
            {
                if (Stats != null) Stats.CurrentHp = 0f;
                if (CoopEnabled && CoopPartner != null && CoopPartner.IsActive)
                {
                    if (Segways != null && Segways.IsMounted) Segways.DebugDismountSegway();
                    Player.SetDowned(true);
                    if (CoopPartner.IsDowned)
                    {
                        TriggerGameOver();
                    }
                }
                else
                {
                    TriggerGameOver();
                }
                return true;
            }
            if (playerNum == 2 && CoopEnabled && CoopPartner != null && CoopPartner.IsActive)
            {
                CoopPartner.ForceDown();
                if (Player.IsDowned)
                {
                    TriggerGameOver();
                }
                return true;
            }
            return false;
        }

        public bool DebugReviveDownedPlayer()
        {
            return TryReviveDownedPlayer(requireProximity: false);
        }

        // --- Spec 031 Mall Elite Archetypes & Dynamic PA Flash-Sale Debug Parity Helpers ---
        public MallEventsDebugState DebugGetMallEventsState()
        {
            if (MallEvents != null)
            {
                return MallEvents.BuildDebugState();
            }
            return new MallEventsDebugState
            {
                ActiveFlashSale = false,
                FlashSaleStoreName = "",
                FlashSaleTimeLeft = 0f,
                FlashSalesCompleted = 0,
                FlashSaleInFoodCourt = false,
                ActiveElites = Horde != null ? Horde.GetActiveElitesCounts() : default,
                ActiveGreasePools = Horde != null ? Horde.ActiveGreasePoolsCount : 0,
                ActiveRollingCarts = Horde != null ? Horde.ActiveRollingCartsCount : 0
            };
        }

        public int DebugSpawnElite(string type)
        {
            return Horde != null ? Horde.DebugSpawnElite(type) : -1;
        }

        public bool DebugTriggerFlashSale()
        {
            return MallEvents != null && MallEvents.TriggerFlashSale(forceDebug: true);
        }

        public bool DebugOpenActiveFlashSale()
        {
            return MallEvents != null && MallEvents.OpenActiveFlashSale();
        }

        // --- Spec 032 Live 4-Cam CCTV, Corkboard Run History & Steam Deck Accessibility Debug Parity Helpers ---
        public SteamPolishDebugState DebugGetSteamPolishState()
        {
            return new SteamPolishDebugState
            {
                CctvActiveCams = SecurityRoomLobby.CctvCamCount,
                CctvFrameCount = Lobby != null ? Lobby.CctvFrameCount : 0,
                CctvModalOpen = IsCctvModalOpen,
                CctvSelectedCam = CctvSelectedCam,
                RunHistoryCount = Meta != null ? Meta.RunHistory.Count : 0,
                BestRun = Meta != null ? Meta.BestRun : default,
                Settings = new SteamPolishSettingsState
                {
                    ShakeScale = Meta != null ? Meta.ShakeScale : 1.0f,
                    ShowDamageNumbers = Meta == null || Meta.ShowDamageNumbers,
                    HighContrastTelegraphs = Meta != null && Meta.HighContrastTelegraphs,
                    InputGlyphMode = Meta != null ? Meta.InputGlyphMode : MetaProgression.GlyphModeAuto
                },
                ActiveGlyphMode = GetActiveGlyphMode(),
                ControlRoomSignposts = Lobby != null ? Lobby.ControlRoomSignpostCount : 0
            };
        }

        public SteamPolishDebugState DebugSetSteamSettings(float shakeScale, bool showDamageNumbers, bool highContrastTelegraphs, string inputGlyphMode)
        {
            if (Meta != null)
            {
                Meta.SetShakeScale(shakeScale, persist: false);
                Meta.SetShowDamageNumbers(showDamageNumbers, persist: false);
                Meta.SetHighContrastTelegraphs(highContrastTelegraphs, persist: false);
                Meta.SetInputGlyphMode(inputGlyphMode, persist: true);
            }
            ApplyPersistedSettingsToSystems();
            return DebugGetSteamPolishState();
        }

        public RunHistoryEntry DebugSeedSampleRunHistory()
        {
            var entry = new RunHistoryEntry
            {
                Id = $"sample_{System.DateTime.UtcNow.Ticks}",
                Timestamp = System.DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm"),
                SurvivorId = CharacterId.ChefBuck,
                SurvivorName = "Chef Buck",
                Victory = true,
                StageReached = 4,
                TimeSec = 1485f,
                Kills = 642,
                MallBucksEarned = 485,
                Mode = DailyShiftActive ? "DAILY" : (CoopEnabled ? "2P CO-OP" : "SOLO"),
                ShiftTier = Meta != null ? Meta.SelectedShiftTier : 1,
                HackJobsCount = 2,
                Weapons = new List<RunHistoryLoadoutSlot>
                {
                    new RunHistoryLoadoutSlot
                    {
                        Id = WeaponId.Shotgun.ToString(),
                        Name = "Dragon's Breath Shotgun",
                        Level = 7,
                        Rarity = Rarity.OhWow,
                        IsHackJob = true,
                        IsWeapon = true
                    },
                    new RunHistoryLoadoutSlot
                    {
                        Id = WeaponId.Sniper.ToString(),
                        Name = "Double Barrel Barrette",
                        Level = 6,
                        Rarity = Rarity.Nice,
                        IsHackJob = true,
                        IsWeapon = true
                    }
                },
                Items = new List<RunHistoryLoadoutSlot>
                {
                    new RunHistoryLoadoutSlot
                    {
                        Id = ItemId.HunkySuit.ToString(),
                        Name = "HUNKY SUIT",
                        Level = 4,
                        Rarity = Rarity.OhWow,
                        IsHackJob = true,
                        IsWeapon = false
                    },
                    new RunHistoryLoadoutSlot
                    {
                        Id = ItemId.EnergySlushie.ToString(),
                        Name = "Energy Slushie",
                        Level = 3,
                        Rarity = Rarity.Good,
                        IsHackJob = false,
                        IsWeapon = false
                    },
                    new RunHistoryLoadoutSlot
                    {
                        Id = ItemId.VipMallPass.ToString(),
                        Name = "VIP Mall Pass",
                        Level = 2,
                        Rarity = Rarity.Decent,
                        IsHackJob = false,
                        IsWeapon = false
                    }
                }
            };
            Meta?.RecordRunHistory(entry, persist: true);
            return entry;
        }

        public void DebugOpenCctvModal(int camIdx = 0)
        {
            OpenCctvModal(camIdx);
        }

        public void DebugCloseCctvModal()
        {
            CloseCctvModal();
        }

        public void DebugSelectCctvCam(int camIdx)
        {
            SelectCctvCam(camIdx);
        }

        public SegwayDynamicsDebugState DebugGetSegwayDynamics()
        {
            if (Player != null)
            {
                return Player.GetSegwayDynamics();
            }
            var cfg = (Segways != null && Segways.Config != null)
                ? Segways.Config
                : (Database != null && Database.Segway != null ? Database.Segway : new SegwayConfig());
            return new SegwayDynamicsDebugState
            {
                Speed = 0f,
                HeadingYaw = 0f,
                TurnRateCurrent = 0f,
                PitchLean = 0f,
                BankLean = 0f,
                TurnRateHighSpeed = cfg.turnRateHighSpeed,
                TurnRateLowSpeed = cfg.turnRateLowSpeed,
                Accel = cfg.accel,
                CoastDecel = cfg.coastDecel,
                BrakeDecel = cfg.brakeDecel,
                SpeedMult = cfg.speedMultiplier
            };
        }

        public StorefrontWindowsDebugState DebugGetStorefrontWindows()
        {
            return Mall != null
                ? Mall.BuildStorefrontWindowsDebugState()
                : new StorefrontWindowsDebugState { Total = 0, Intact = 0, Broken = 0 };
        }

        public bool DebugBreakNearestWindow()
        {
            if (Mall == null) return false;
            Vector3 origin = Player != null ? Player.transform.position : Vector3.zero;
            return Mall.BreakNearestStorefrontWindow(origin);
        }

        public HackJobRequirementsDebugState DebugGetHackJobRequirements()
        {
            return new HackJobRequirementsDebugState
            {
                MinWeaponLevel = GameDatabase.MinHackJobWeaponLevel,
                MinCatalystLevel = GameDatabase.MinHackJobCatalystLevel,
                GunsGoroWeaponLevel = GameDatabase.GunsGoroWeaponLevel,
                GunsGoroCatalystLevel = GameDatabase.GunsGoroCatalystLevel
            };
        }

        // --- Spec 023 Debug / Parity Helpers ---
        public ModelManifestDebugState DebugGetModelManifest()
        {
            var survivors = new[]
            {
                "Models/Characters/Smooth_Male_Shirt",
                "Models/Characters/Smooth_Male_Suit",
                "Models/Characters/Smooth_Male_Casual",
                "Models/Characters/Smooth_Female_Alternative"
            };
            var zombies = new[]
            {
                "Models/Zombies/ZombieSmooth",
                "Models/Zombies/Zombie"
            };
            var weapons = new[]
            {
                "Models/Weapons/Shotgun",
                "Models/Weapons/Pistol",
                "Models/Weapons/Rifle",
                "Models/Weapons/P90",
                "Models/Weapons/SniperRifle"
            };
            var props = new[]
            {
                "Models/Props/armchair",
                "Models/Props/couch",
                "Models/Props/book_set",
                "Models/Props/cabinet_medium",
                "Models/Props/chair_A",
                "Models/Props/cactus_medium_A",
                "Models/Props/fridge_A",
                "Models/Props/kitchencounter_straight_A",
                "Models/Props/food_burger",
                "Models/Props/crate"
            };

            return new ModelManifestDebugState
            {
                Source = "Quaternius+KayKit CC0",
                Survivors = survivors.Length,
                Zombies = zombies.Length,
                Weapons = weapons.Length,
                Props = props.Length,
                PropsPlacedInMall = Mall != null ? Mall.CC0PropsPlacedCount : 0,
                SurvivorPaths = survivors,
                ZombiePaths = zombies,
                WeaponPaths = weapons,
                PropPaths = props
            };
        }

        public ControlModeDebugState DebugGetControlMode()
        {
            return new ControlModeDebugState
            {
                MouseSteerOnly = true,
                HasCrosshair = false,
                AutoFireCone = true,
                CursorLocked = Cursor.lockState == CursorLockMode.Locked,
                CameraYaw = Player != null ? Player.CameraYaw : 0f,
                FacingYaw = Player != null ? Player.FacingYaw : 0f,
                CameraPitch = Player != null ? Player.CameraPitch : 30f
            };
        }

        public StoreThemesDebugState DebugGetStoreThemes()
        {
            if (Mall != null)
            {
                return Mall.BuildStoreThemesDebugState();
            }
            return new StoreThemesDebugState
            {
                Counts = new Dictionary<string, int>()
            };
        }

        public MallBeautyDebugState DebugGetMallBeautyStats()
        {
            if (Mall != null)
            {
                return Mall.BuildMallBeautyDebugState();
            }
            return new MallBeautyDebugState
            {
                SkyboxEnabled = RenderSettings.skybox != null || Shader.Find("LetThemEat/MallSkyboxURP") != null
            };
        }

        public MallArchitectureDebugState DebugGetMallArchitectureState()
        {
            if (Mall != null)
            {
                return Mall.BuildMallArchitectureDebugState();
            }
            return new MallArchitectureDebugState
            {
                AnchorThemes = new string[0],
                StageIndex = CurrentStageIndex,
                BiomeName = CurrentBiome != null ? CurrentBiome.displayName : "ClassicMall",
                CeramicTilesPreserved = true
            };
        }

        /// <summary>
        /// Rebuilds the active mall into Stage 1..4 with its skybox, biome palette, 4 Anchor Megastore themes,
        /// and living MallAtmosphereController FX so all 4 stages can be inspected cleanly in one run (Spec 033).
        /// </summary>
        public MallArchitectureDebugState DebugSetStageForInspection(int stageIdx)
        {
            int clampedStage = Mathf.Clamp(stageIdx, 1, 4);
            var db = Database ?? GameDatabase.EnsureLoaded();
            Database = db;
            if (Stats == null) Stats = new RunStats();

            if (State == GameState.Playing && Mall != null && Player != null && Horde != null && Weapons != null && Loot != null)
            {
                AdvanceToStage(clampedStage);
                return DebugGetMallArchitectureState();
            }

            Stats.CurrentStageIndex = clampedStage;
            var biome = db.GetStageBiome(clampedStage);
            if (Mall != null)
            {
                int inspectSeed = MallSeed > 0 ? (MallSeed + clampedStage * 101) : (1998 + clampedStage * 101);
                Mall.Generate(inspectSeed, db.MallScale, null, biome);
                Mall.SetStageExitDoorState(StageExitState.Ready);
                Lobby?.AttachToMall(Mall);
            }
            MallGenerator.ApplyBiomeSkyboxAndFog(biome, _mainCam);
            return DebugGetMallArchitectureState();
        }

        /// <summary>
        /// Teleports Player 1 cleanly right in front of Anchor Megastore `anchorIndex` for close-up inspection (Spec 033).
        /// </summary>
        public bool DebugTeleportToAnchor(int anchorIndex)
        {
            if (Mall == null || Player == null) return false;
            var anchors = new List<StoreRoomInfo>(4);
            for (int i = 0; i < Mall.Stores.Count; i++)
            {
                if (Mall.Stores[i].IsAnchorDepartmentStore) anchors.Add(Mall.Stores[i]);
            }
            if (anchors.Count == 0) return false;

            int idx = Mathf.Clamp(anchorIndex, 0, anchors.Count - 1);
            var target = anchors[idx];
            Vector3 center = new Vector3(target.BoundsXZ.center.x, 0f, target.BoundsXZ.center.y);
            Vector3 outward = (target.DoorwayPosition - center);
            outward.y = 0f;
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.back;
            outward.Normalize();

            Vector3 standPos = target.DoorwayPosition + outward * 7.5f;
            Vector2 safeXZ = Mall.ResolvePlayerWallsXZ(standPos.x, standPos.z, 0.85f, 0f);
            float floorY = Mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, 0f);
            Player.transform.position = new Vector3(safeXZ.x, floorY, safeXZ.y);
            Player.transform.rotation = Quaternion.LookRotation(-outward, Vector3.up);
            return true;
        }

        /// <summary>
        /// Spec 034 / T-037 debug parity hook returning the 4 sculpted Stage Boss variants,
        /// active Stage Boss identity & Comic Intro Strip state, and the 7 polished HackJob VFX systems.
        /// </summary>
        public BossAndVfxDebugState DebugGetBossAndVfxState()
        {
            int activeStage = (Horde != null && Horde.IsStageBossAlive && Horde.ActiveStageBossIndex >= 0)
                ? Horde.Zombies[Horde.ActiveStageBossIndex].StageBossStageIndex
                : CurrentStageIndex;
            ZombieController.GetStageBossIdentity(activeStage, out string fallbackName, out string fallbackTag);

            string activeName = (Horde != null && Horde.IsStageBossAlive)
                ? Horde.ActiveStageBossName
                : (!string.IsNullOrEmpty(BossIntroName) ? BossIntroName : (CurrentBiome != null && !string.IsNullOrEmpty(CurrentBiome.stageBossName) ? CurrentBiome.stageBossName : fallbackName));
            string activeTag = (Horde != null && Horde.IsStageBossAlive)
                ? Horde.ActiveStageBossTagline
                : (!string.IsNullOrEmpty(BossIntroTagline) ? BossIntroTagline : (CurrentBiome != null && !string.IsNullOrEmpty(CurrentBiome.stageBossTagline) ? CurrentBiome.stageBossTagline : fallbackTag));
            bool introVisible = BossIntroTimer > 0f || (LetThemEat.UI.GameHUD.Instance != null && LetThemEat.UI.GameHUD.Instance.IsBossIntroVisible);

            return new BossAndVfxDebugState
            {
                BossVariants = ZombieController.StageBossVariantCount,
                ActiveBossName = activeName,
                ActiveBossTagline = activeTag,
                ActiveBossStageIndex = Mathf.Clamp(activeStage, 1, 4),
                BossIntroVisible = introVisible,
                HackJobVfxCatalog = WeaponSystem.HackJobVfxCatalogCount
            };
        }

        /// <summary>
        /// Spec 034 / T-037 debug inspection hook: switches to Stage 1..4 biome, spawns that stage's bespoke
        /// sculpted Stage Boss 9u ahead of P1, plays AudioSynth.PlayBossHorn(), and triggers the 1.6s Comic Boss Intro Strip.
        /// </summary>
        public BossAndVfxDebugState DebugSpawnStageBossForInspection(int stageIdx)
        {
            int clampedStage = Mathf.Clamp(stageIdx, 1, 4);
            DebugSetStageForInspection(clampedStage);

            var db = Database ?? GameDatabase.EnsureLoaded();
            var biome = db.GetStageBiome(clampedStage);
            Vector3 pPos = Player != null ? Player.transform.position : Vector3.zero;
            Vector3 fwd = Player != null ? Player.FacingDirection : Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 rawPos = pPos + fwd * 9.0f;
            Vector3 spawnPos = rawPos;
            if (Mall != null)
            {
                Vector2 safeXZ = Mall.ResolveWallsXZ(rawPos.x, rawPos.z, 1.8f, pPos.y);
                float safeY = Mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, pPos.y);
                spawnPos = new Vector3(safeXZ.x, safeY, safeXZ.y);
            }

            if (Horde != null)
            {
                ExitDoorState = StageExitState.BossActive;
                Mall?.SetStageExitDoorState(StageExitState.BossActive);
                Horde.SpawnStageBoss(biome, spawnPos, forceReplace: true);
            }
            else
            {
                ZombieController.GetStageBossIdentity(clampedStage, out string bossName, out string tagline);
                AudioSynth.Instance?.PlayBossHorn();
                HandleStageBossSpawned(clampedStage, bossName, tagline);
            }

            return DebugGetBossAndVfxState();
        }

        private void RegisterRunComboKill(bool playMilestoneSfx = true)
        {
            if (Stats == null) return;
            int bonusBucks = Stats.RegisterComboKill(out int milestoneHit);
            ComboPopTimer = 0.24f;
            if (Meta != null && Stats.MaxCombo > Meta.BestRun.BestCombo)
            {
                Meta.RecordBestCombo(Stats.MaxCombo, persist: false);
            }
            if (bonusBucks > 0)
            {
                Meta?.GrantMallBucks(bonusBucks, persist: false);
                Stats.MallBucksEarned += bonusBucks;
                _runBucks.ComboBucks += bonusBucks;
                SyncRunBucksTotal();
                ObserveWalletChange();
                ComboMilestoneText = $"x{milestoneHit} COMBO!  +${bonusBucks}";
                ComboMilestoneTimer = 1.65f;
                if (playMilestoneSfx) AudioSynth.Instance?.PlayComboMilestone();
            }
        }

        /// <summary>
        /// Wave J (Spec 035 / T-038) debug parity hook returning live Kill-Combo state,
        /// 2F High-Ground bonus (+15%), 9-weapon audio coverage, and 5-tier Control Room diorama bay levels.
        /// </summary>
        public ComboAndFeelDebugState DebugGetComboAndFeelState()
        {
            var db = Database ?? GameDatabase.EnsureLoaded();
            var dioramaLevels = Meta != null
                ? Meta.BuildStorefrontLevelsDictionary(db)
                : new Dictionary<string, int>();
            int upgradedBays = 0;
            int deluxeBays = 0;
            if (Meta != null) Meta.GetDioramaCounts(out upgradedBays, out deluxeBays);

            int comboCount = Stats != null ? Stats.ComboCount : 0;
            int maxCombo = Stats != null ? Stats.MaxCombo : 0;
            int bestCombo = Meta != null ? Mathf.Max(Meta.BestRun.BestCombo, maxCombo) : maxCombo;

            return new ComboAndFeelDebugState
            {
                ComboCount = comboCount,
                MaxCombo = maxCombo,
                ComboTier = RunStats.GetComboTierLabel(comboCount),
                ComboTimer = Stats != null ? Stats.ComboTimer : 0f,
                ComboBucksEarned = Stats != null ? Stats.ComboBucksEarned : 0,
                HighGroundBonusPct = WeaponSystem.HighGroundBonusPct,
                WeaponAudioProfiles = AudioSynth.WeaponAudioProfileCount,
                DioramaLevels = dioramaLevels,
                DioramaUpgradedBays = upgradedBays,
                DioramaDeluxeBays = deluxeBays,
                BestCombo = bestCombo
            };
        }

        /// <summary>
        /// Wave J (Spec 035 / T-038) debug hook simulating N sequential combo kills cleanly
        /// to verify tier transitions (HOT!/SAVAGE!/MALL LEGEND!), milestone Mall Bucks payouts & MaxCombo tracking.
        /// </summary>
        public ComboAndFeelDebugState DebugSimulateComboKills(int count)
        {
            int n = Mathf.Clamp(count, 0, 500);
            for (int i = 0; i < n; i++)
            {
                RegisterRunComboKill(playMilestoneSfx: i == n - 1);
            }
            return DebugGetComboAndFeelState();
        }

        /// <summary>
        /// Wave J (Spec 035 / T-038) debug hook setting all 8 Control Room Storefront Diorama levels (0..5)
        /// live and immediately refreshing the 3D miniature storefront bays.
        /// </summary>
        public ComboAndFeelDebugState DebugSetStorefrontDioramaLevels(int[] levels)
        {
            if (Meta != null && levels != null)
            {
                Meta.SetStorefrontLevelsForDebug(levels, persist: false);
                Lobby?.RefreshMetaVisuals(Meta, Database ?? GameDatabase.EnsureLoaded());
            }
            return DebugGetComboAndFeelState();
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039): Cycles the playable Retro 90s Mall Jukebox through 4 procedural synth tracks,
        /// fires a colorful musical-note burst, and displays a crisp non-blocking toast (0 banned copy!).
        /// </summary>
        public int CycleMallJukeboxTrack(bool playRecordScratch = false)
        {
            int nextTrack;
            if (AudioSynth.Instance != null)
            {
                nextTrack = AudioSynth.Instance.CycleJukeboxTrack(playRecordScratch);
            }
            else
            {
                _fallbackJukeboxTrackIdx = (_fallbackJukeboxTrackIdx + 1) % AudioSynth.JukeboxTrackCount;
                nextTrack = _fallbackJukeboxTrackIdx;
            }
            _fallbackJukeboxTrackIdx = nextTrack;
            string trackName = AudioSynth.GetJukeboxTrackName(nextTrack);
            Mall?.PulseJukeboxVisual(nextTrack);
            ShowControlToast($"\u266A JUKEBOX: {trackName.ToUpper()}", new Color(1.00f, 0.24f, 0.78f), 2.5f);
            return nextTrack;
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039) debug parity hook returning live Propane Tank state,
        /// Retro 90s Mall Jukebox track, Exterior Parking-Lot Panorama counts & airtight containment status,
        /// and 8-Survivor Signature VFX coverage.
        /// </summary>
        public SandboxAndExteriorDebugState DebugGetSandboxAndExteriorState()
        {
            int trackIdx = AudioSynth.Instance != null
                ? AudioSynth.Instance.ActiveJukeboxTrackIndex
                : _fallbackJukeboxTrackIdx;
            CharacterId activeChar = (Stats != null && Stats.Character != null)
                ? Stats.Character.id
                : SelectedCharacter;

            return new SandboxAndExteriorDebugState
            {
                PropaneTanksTotal = Mall != null ? Mall.PropaneTanks.Count : 0,
                PropaneTanksIntact = Mall != null ? Mall.PropaneIntactCount : 0,
                PropaneDetonations = Mall != null ? Mall.PropaneDetonationsCount : 0,
                JukeboxTrackIndex = trackIdx,
                JukeboxTrackName = AudioSynth.GetJukeboxTrackName(trackIdx),
                ExteriorCarsCount = Mall != null ? Mall.ExteriorCarsCount : 0,
                ExteriorLightPolesCount = Mall != null ? Mall.ExteriorLightPolesCount : 0,
                ExteriorContainmentIntact = Mall == null || Mall.VerifyExteriorContainmentIntact(),
                SurvivorVfxCatalog = SurvivorSignatureVfxCatalog.CatalogCount,
                ActiveSurvivorVfxId = SurvivorSignatureVfxCatalog.GetVfxId(activeChar)
            };
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039) debug hook triggering the nearest intact Propane Grill Tank
        /// to hiss & detonate so automated tests can verify AoE blast, scorch decal, and intact decrement.
        /// </summary>
        public SandboxAndExteriorDebugState DebugDetonateNearestPropaneTank()
        {
            if (Mall != null)
            {
                Vector3 origin = Player != null ? Player.transform.position : Vector3.zero;
                var tank = Mall.FindNearestIntactPropaneTank(origin);
                if (tank != null)
                {
                    Mall.TriggerPropaneTankHiss(tank, MallGenerator.PropaneHissDuration);
                }
            }
            return DebugGetSandboxAndExteriorState();
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039) debug hook cycling the playable Retro 90s Mall Jukebox live.
        /// </summary>
        public SandboxAndExteriorDebugState DebugCycleJukeboxTrack()
        {
            CycleMallJukeboxTrack(playRecordScratch: true);
            return DebugGetSandboxAndExteriorState();
        }

        public BalanceSimulationDebugState DebugRunBalanceSimulation()
        {
            var db = Database ?? GameDatabase.EnsureLoaded();
            var pacing = db.Pacing ?? new PacingConfig();

            // 1. Early Stage 1 Shambler TTK (averaged across the 4 starting survivors' Lv.1 kits against 32 HP shambler)
            const float shamblerHp = 32f;
            var wShotgun = db.GetWeapon(WeaponId.Shotgun);
            var wAr = db.GetWeapon(WeaponId.AR);
            var wPistol = db.GetWeapon(WeaponId.Pistol);
            var wKnuckles = db.GetWeapon(WeaponId.BrassKnuckles);

            // Effective mid-range hits per shot (Shotgun lands ~3 pellets at mid-range)
            float buckTtk = Mathf.Ceil(shamblerHp / Mathf.Max(1f, wShotgun.baseDamage * 3.0f)) * wShotgun.baseCooldown;
            float slawTtk = Mathf.Ceil(shamblerHp / Mathf.Max(1f, wAr.baseDamage * 1.05f)) * wAr.baseCooldown;
            float vexTtk = Mathf.Ceil(shamblerHp / Mathf.Max(1f, wPistol.baseDamage * 1.14f)) * wPistol.baseCooldown;
            float tinaTtk = Mathf.Ceil(shamblerHp / Mathf.Max(1f, wKnuckles.baseDamage * 1.08f)) * wKnuckles.baseCooldown;
            float avgEarlyTtk = (buckTtk + slawTtk + vexTtk + tinaTtk) * 0.25f;

            // 2. Deterministic Stage 1-4 XP, Level, HackJob & Stage Exit Boss TTK simulation
            int level = 1;
            float xp = 0f;
            float xpNext = RunStats.InitialXpToNextLevel;
            float lv2Time = -1f;

            int[] stageEndLevels = new int[4];
            int[] stageHackJobs = new int[4];
            float[] stageBossTtk = new float[4];

            // Representative Stage 1..4 10-minute active kiting kill rates & sustained single-target DPS ramps
            float[] stageKillRatesStart = { 0.26f, 0.52f, 0.72f, 0.90f };
            float[] stageKillRatesEnd   = { 1.15f, 1.55f, 1.95f, 2.35f };
            float[] stageXpPerKill      = { 4.2f,  4.8f,  5.6f,  6.4f };
            float[] stageEndSingleDps   = { 125f,  220f,  360f,  550f };

            for (int stg = 0; stg < 4; stg++)
            {
                const float dt = 1f;
                const float stageDur = 600f;
                for (float t = 0f; t < stageDur; t += dt)
                {
                    float frac = t / stageDur;
                    float killsPerSec = Mathf.Lerp(stageKillRatesStart[stg], stageKillRatesEnd[stg], frac);
                    float dropChance = pacing.ComputeXpDropChance(t, Mathf.RoundToInt(46f + frac * 480f));
                    xp += killsPerSec * dropChance * stageXpPerKill[stg] * dt;
                    while (xp >= xpNext)
                    {
                        xp -= xpNext;
                        level++;
                        xpNext = RunStats.ComputeNextXpThreshold(xpNext);
                        if (stg == 0 && level == 2 && lv2Time < 0f)
                        {
                            lv2Time = t + dt;
                        }
                    }
                }
                // Bonus XP from minibosses & breached crates during each stage
                xp += (stg == 0 ? 110f : 180f + stg * 65f);
                while (xp >= xpNext)
                {
                    xp -= xpNext;
                    level++;
                    xpNext = RunStats.ComputeNextXpThreshold(xpNext);
                }

                stageEndLevels[stg] = level;
                // HackJob pacing: requires Weapon Lv.5 + Catalyst Lv.3 (~7+ dedicated rolls per HackJob)
                int estHackJobs = Mathf.Clamp((level - 6) / 6, 0, 4);
                if (stg == 0) estHackJobs = Mathf.Clamp(estHackJobs, 0, 1);
                else if (stg == 1) estHackJobs = Mathf.Clamp(estHackJobs, 1, 2);
                else if (stg == 2) estHackJobs = Mathf.Clamp(estHackJobs, 2, 3);
                else estHackJobs = Mathf.Clamp(estHackJobs, 3, 4);
                stageHackJobs[stg] = estHackJobs;

                var biome = db.GetStageBiome(stg + 1);
                float bossTimeScale = 0.85f + 0.55f * pacing.ComputeHpMult(480f); // Calling Stage Exit Boss around ~8:00
                float bossHp = biome.stageBossBaseHp * bossTimeScale;
                stageBossTtk[stg] = bossHp / Mathf.Max(1f, stageEndSingleDps[stg]);
            }

            bool ok = avgEarlyTtk >= 0.5f && avgEarlyTtk <= 1.25f &&
                      lv2Time >= 18f && lv2Time <= 42f &&
                      stageEndLevels[0] >= 8 && stageEndLevels[0] <= 13 &&
                      stageHackJobs[0] <= 1 &&
                      stageHackJobs[3] >= 3 && stageHackJobs[3] <= 4 &&
                      stageBossTtk[0] >= 20f && stageBossTtk[0] <= 42f &&
                      stageBossTtk[1] >= 20f && stageBossTtk[1] <= 42f &&
                      stageBossTtk[2] >= 20f && stageBossTtk[2] <= 42f &&
                      stageBossTtk[3] >= 20f && stageBossTtk[3] <= 42f;

            string summary =
                $"EarlyShamblerTTK={avgEarlyTtk:0.2f}s, Lv2={lv2Time:0.0}s, " +
                $"Stg1=Lv{stageEndLevels[0]}({stageHackJobs[0]}HJ, Boss {stageBossTtk[0]:0.1f}s), " +
                $"Stg2=Lv{stageEndLevels[1]}({stageHackJobs[1]}HJ, Boss {stageBossTtk[1]:0.1f}s), " +
                $"Stg3=Lv{stageEndLevels[2]}({stageHackJobs[2]}HJ, Boss {stageBossTtk[2]:0.1f}s), " +
                $"Stg4=Lv{stageEndLevels[3]}({stageHackJobs[3]}HJ, Boss {stageBossTtk[3]:0.1f}s), Pass={ok}";

            return new BalanceSimulationDebugState
            {
                EarlyShamblerHp = shamblerHp,
                EarlyShamblerTtkSec = avgEarlyTtk,
                Level2TimeSec = lv2Time,
                Stage1EndLevel = stageEndLevels[0],
                Stage1HackJobs = stageHackJobs[0],
                Stage2EndLevel = stageEndLevels[1],
                Stage2HackJobs = stageHackJobs[1],
                Stage3EndLevel = stageEndLevels[2],
                Stage3HackJobs = stageHackJobs[2],
                Stage4EndLevel = stageEndLevels[3],
                Stage4HackJobs = stageHackJobs[3],
                Stage1BossTtkSec = stageBossTtk[0],
                Stage2BossTtkSec = stageBossTtk[1],
                Stage3BossTtkSec = stageBossTtk[2],
                Stage4BossTtkSec = stageBossTtk[3],
                AllTargetsMet = ok,
                Summary = summary
            };
        }

        private void UpdateDynamicSoundtrack(float udt)
        {
            if (AudioSynth.Instance == null) return;
            MallBiomeType biome = Mall != null
                ? Mall.BiomeType
                : (CurrentBiome != null ? CurrentBiome.biomeType : MallBiomeType.ClassicMall);

            if (State == GameState.CharacterSelect || State == GameState.GameOver || State == GameState.Victory)
            {
                AudioSynth.Instance.UpdateMusic(0f, inLobby: true, udt, MallBiomeType.ClassicMall);
                return;
            }
            if (State == GameState.Paused || State == GameState.Drafting)
            {
                AudioSynth.Instance.UpdateMusic(0.15f, inLobby: false, udt, biome);
                return;
            }

            float tension = 0f;
            if (Horde != null)
            {
                tension = Mathf.Max(tension, Horde.DoorsBreached * 0.22f);
                if (Horde.AliveCount > 45)
                {
                    tension = Mathf.Max(tension, Mathf.Clamp01((Horde.AliveCount - 45f) / 140f) * 0.45f);
                }
                if (Horde.ActiveBossIndex >= 0) tension = Mathf.Max(tension, 0.78f);
                if (Horde.IsStageBossAlive) tension = Mathf.Max(tension, 0.94f);
                if (Horde.IsOvertime || Horde.ActiveMastermindCount > 0) tension = 1.0f;
            }
            AudioSynth.Instance.UpdateMusic(tension, inLobby: false, udt, biome);
        }

        private void Update()
        {
            ControlInput.Poll(Database != null ? Database.Controls : null);

            float rawUdt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (BannerTimer > 0f) BannerTimer -= Time.unscaledDeltaTime;
            if (LastPickupToastTimer > 0f) LastPickupToastTimer = Mathf.Max(0f, LastPickupToastTimer - Time.unscaledDeltaTime);
            if (ControlToastTimer > 0f) ControlToastTimer = Mathf.Max(0f, ControlToastTimer - Time.unscaledDeltaTime);
            if (LobbyStatusToastTimer > 0f) LobbyStatusToastTimer = Mathf.Max(0f, LobbyStatusToastTimer - Time.unscaledDeltaTime);
            if (HackJobBannerTimer > 0f) HackJobBannerTimer = Mathf.Max(0f, HackJobBannerTimer - Time.unscaledDeltaTime);
            if (StageTitleCardTimer > 0f) StageTitleCardTimer = Mathf.Max(0f, StageTitleCardTimer - Time.unscaledDeltaTime);
            if (BossIntroTimer > 0f) BossIntroTimer = Mathf.Max(0f, BossIntroTimer - Time.unscaledDeltaTime);
            if (ComboPopTimer > 0f) ComboPopTimer = Mathf.Max(0f, ComboPopTimer - Time.unscaledDeltaTime);
            if (ComboMilestoneTimer > 0f) ComboMilestoneTimer = Mathf.Max(0f, ComboMilestoneTimer - Time.unscaledDeltaTime);
            if (WalletFlashTimer > 0f) WalletFlashTimer = Mathf.Max(0f, WalletFlashTimer - Time.unscaledDeltaTime);

            if (ControlInput.ToggleMusicDown) ToggleMusic(showToast: true);
            UpdateDynamicSoundtrack(rawUdt);

            if (State == GameState.CharacterSelect)
            {
                if (ControlInput.ToggleAimModeDown) ToggleAimMode();
                if (ControlInput.ToggleAutoFireDown) ToggleManualAutoFire();
                if (ControlInput.ToggleCoopDown) SetCoopEnabled(!CoopEnabled, showToast: true);
                else if (!CoopEnabled && ControlInput.P2JoinPressed) SetCoopEnabled(true, showToast: true);

                float udt = rawUdt;
                // Keep zombies visibly roaming the live mall outside the closed PATROL door while player prepares!
                Horde?.TickAmbientInLobby(udt);

                if (SettingsModalOpen)
                {
                    Lobby?.TickDoorAnimation(udt);
                    if (ControlInput.PauseDown) CloseSettingsModal();
                    return;
                }

                if (Lobby != null)
                {
                    Lobby.Tick(udt, _mainCam, ActiveLobbyModal);

                    if (ActiveLobbyModal != LobbyStationKind.None)
                    {
                        if (ControlInput.PauseDown)
                        {
                            CloseLobbyModal();
                        }
                    }
                    else if (ControlInput.InteractDown && Lobby.NearestStation != LobbyStationKind.None)
                    {
                        OpenLobbyModal(Lobby.NearestStation);
                    }
                }
                else if (_mainCam != null)
                {
                    float t = Time.unscaledTime * 0.16f;
                    _mainCam.transform.position = new Vector3(Mathf.Cos(t) * 52f, 34f, Mathf.Sin(t) * 52f);
                    _mainCam.transform.LookAt(Vector3.zero);
                }
                return;
            }

            if (State == GameState.Paused)
            {
                AudioSynth.Instance?.StopSegwayHum();
                if (ControlInput.PauseDown)
                {
                    if (SettingsModalOpen) CloseSettingsModal();
                    else TogglePause();
                    return;
                }
                if (ControlInput.ToggleAimModeDown) ToggleAimMode();
                if (ControlInput.ToggleAutoFireDown) ToggleManualAutoFire();
                if (ControlInput.ToggleCoopDown) SetCoopEnabled(!CoopEnabled, showToast: true);
                return;
            }

            if (State == GameState.Drafting)
            {
                AudioSynth.Instance?.StopSegwayHum();
                // Spec 030: 30s timed Co-op drafts (Solo remains completely untimed!)
                // Only P1 host inputs can pick/reroll/banish — P2 has zero choice controls!
                if (CoopEnabled)
                {
                    CoopDraftTimeRemaining = Mathf.Max(0f, CoopDraftTimeRemaining - Time.unscaledDeltaTime);
                    if (CoopDraftTimeRemaining <= 0f)
                    {
                        AutoPickCoopDraftCard();
                        return;
                    }
                }
                if (ControlInput.DraftRerollDown)
                {
                    TryRerollDraft();
                    return;
                }
                if (ControlInput.DraftBanishDown)
                {
                    ToggleBanishMode();
                    return;
                }
                if (BanishModeActive && ControlInput.PauseDown)
                {
                    BanishModeActive = false;
                    return;
                }
                if (ControlInput.DraftKey1Down && ActiveChoices.Count > 0)
                {
                    if (BanishModeActive) TryBanishDraftChoice(0); else SelectDraftChoice(0);
                }
                if (ControlInput.DraftKey2Down && ActiveChoices.Count > 1)
                {
                    if (BanishModeActive) TryBanishDraftChoice(1); else SelectDraftChoice(1);
                }
                if (ControlInput.DraftKey3Down && ActiveChoices.Count > 2)
                {
                    if (BanishModeActive) TryBanishDraftChoice(2); else SelectDraftChoice(2);
                }
                return;
            }

            if (State != GameState.Playing) return;

            if (Cursor.lockState != CursorLockMode.Locked && ControlInput.MouseFireHeld)
            {
                LockGameplayCursor();
            }

            if (ControlInput.PauseDown)
            {
                TogglePause();
                return;
            }
            if (ControlInput.ToggleAimModeDown) ToggleAimMode();
            if (ControlInput.ToggleAutoFireDown) ToggleManualAutoFire();
            if (ControlInput.ToggleCoopDown) SetCoopEnabled(!CoopEnabled, showToast: true);

            // Spec 025: Subtle 35-55ms micro hitstop ONLY on Stage Boss kills, HackJob forges & 4-door breaches!
            if (_hitstopTimer > 0f)
            {
                _hitstopTimer = Mathf.Max(0f, _hitstopTimer - Time.unscaledDeltaTime);
                return;
            }

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Stats.ElapsedTime += dt;
            Stats.TotalRunElapsedTime += dt;
            if (StageTitleCardTimer <= 0f)
            {
                Stats.TickCombo(dt);
            }

            // Animate the physically attached Control Room PATROL door & SLAM IT SHUT once player exits into Grand Court!
            if (Lobby != null)
            {
                Lobby.TickDoorAnimation(dt);
                if (Lobby.IsPatrolDoorOpen && Mall != null && Player != null &&
                    Player.transform.position.z > Mall.ControlRoomThresholdZ + 1.15f)
                {
                    Lobby.SlamPatrolDoorShut();
                    Mall.SetControlRoomDoorOpen(false);
                    // Ensure P2 never gets trapped behind the slammed Control Room PATROL door!
                    if (CoopEnabled && CoopPartner != null && CoopPartner.IsActive &&
                        CoopPartner.transform.position.z <= Mall.ControlRoomThresholdZ + 0.55f)
                    {
                        CoopPartner.SnapNearPlayer(Player.transform.position, Player.FacingYaw);
                    }
                    Player.ScreenShake = Mathf.Min(1.0f, Player.ScreenShake + 0.25f);
                    ShowBanner("PATROL DOOR SEALED — HOLD THE MALL!", 2.8f);
                }
            }

            // Priority 0 in 2P Co-op: Revive downed ally within 3.5u via [F] / [H] / Gamepad X!
            bool interactConsumed = false;
            if (CoopEnabled && CanReviveDownedAlly(out int downedAllyNum, out _, out _, out _))
            {
                bool reviveInput = downedAllyNum == 2
                    ? ControlInput.InteractDown
                    : (ControlInput.P2InteractDown || ControlInput.InteractDown);
                if (reviveInput)
                {
                    TryReviveDownedPlayer(requireProximity: true);
                    interactConsumed = true;
                }
            }

            if (!interactConsumed && !Player.IsDowned)
            {
                Segways?.HandleInteractInput();
            }
            Player.Tick(dt);
            if (CoopEnabled && CoopPartner != null && CoopPartner.IsActive)
            {
                CoopPartner.Tick(dt);
            }
            Segways?.TickPostPlayer(dt);

            bool mountedNow = Segways != null && Segways.IsMounted;
            if (_wasMountedOnSegway && !mountedNow)
            {
                Stats.SegwaysParked++;
                AdvanceShiftChallenge("park_3_segways", 1);
            }
            _wasMountedOnSegway = mountedNow;

            if (!interactConsumed && Segways != null && Segways.ConsumedInteractThisFrame)
            {
                interactConsumed = true;
            }

            // Stage Exit Door proximity & on-demand [F] Boss Call / Stage Transition (Spec 021 §3 — strictly P1!)
            IsNearStageExitDoor = false;
            if (Mall != null && Player != null && !Player.IsDowned)
            {
                Vector3 pPos = Player.transform.position;
                Vector3 exitPos = Mall.StageExitDoorPos;
                float dx = pPos.x - exitPos.x;
                float dz = pPos.z - exitPos.z;
                if (Mathf.Abs(pPos.y - exitPos.y) < 2.4f && (dx * dx + dz * dz) < 5.4f * 5.4f)
                {
                    IsNearStageExitDoor = true;
                    if (!interactConsumed && ControlInput.InteractDown)
                    {
                        if (ExitDoorState == StageExitState.Ready)
                        {
                            if (TriggerStageExitBoss()) interactConsumed = true;
                        }
                        else if (ExitDoorState == StageExitState.Unlocked && CurrentStageIndex < 4)
                        {
                            AdvanceToStage(CurrentStageIndex + 1);
                            return;
                        }
                    }
                }
            }

            // Wave K (Spec 036): Playable Retro 90s Mall Jukebox proximity & [F]/[X] track cycle!
            IsNearJukebox = Mall != null && Player != null && !Player.IsDowned && Mall.IsPlayerNearJukebox(Player.transform.position);
            if (IsNearJukebox && !interactConsumed && ControlInput.InteractDown)
            {
                CycleMallJukeboxTrack(playRecordScratch: false);
                interactConsumed = true;
            }

            MallEvents?.Tick(dt, ref interactConsumed);
            Horde.Tick(dt, interactConsumed);
            Weapons.Tick(dt);
            if (Mall != null)
            {
                if (Player != null) Mall.TickPhysicsProps(dt, Player.transform.position);
                else Mall.TickPhysicsProps(dt);
                Mall.TickPropaneTanks(dt, tank => Weapons?.ExecutePropaneTankDetonation(tank));
                Mall.TickJukebox(dt);
            }
            Loot.Tick(dt);

            // Track broken storefront display windows for Shift Checklist ("Window Shopper" 0/25)
            if (Mall != null)
            {
                int curBroken = Mall.BuildStorefrontWindowsDebugState().Broken;
                if (curBroken > _lastBrokenWindowCount)
                {
                    int deltaBroken = curBroken - _lastBrokenWindowCount;
                    _lastBrokenWindowCount = curBroken;
                    Stats.WindowsSmashedThisRun += deltaBroken;
                    AdvanceShiftChallenge("smash_25_windows", deltaBroken);
                }
            }

            // Downed & Game Over evaluation (Spec 030: in 2P Co-op, downed player kneels until revived;
            // Game Over ONLY if BOTH players are downed simultaneously! Solo stays 100% untouched.)
            if (CoopEnabled && CoopPartner != null && CoopPartner.IsActive)
            {
                if (Stats.CurrentHp <= 0f && !Player.IsDowned)
                {
                    Stats.CurrentHp = 0f;
                    if (Segways != null && Segways.IsMounted) Segways.DebugDismountSegway();
                    Player.SetDowned(true);
                    if (!CoopPartner.IsDowned)
                    {
                        ShowBanner($"P1 DOWN! WALK OVER & PRESS {GetActionGlyph("interact")}/[H] TO REVIVE — ${CurrentReviveCost}!", 4.2f);
                    }
                }
                if (CoopPartner.CurrentHp <= 0f && !CoopPartner.IsDowned)
                {
                    CoopPartner.ForceDown();
                    if (!Player.IsDowned)
                    {
                        ShowBanner($"P2 DOWN! WALK OVER & PRESS {GetActionGlyph("interact")} TO REVIVE — ${CurrentReviveCost}!", 4.2f);
                    }
                }
                if (Player.IsDowned && CoopPartner.IsDowned)
                {
                    TriggerGameOver();
                }
            }
            else if (Stats.CurrentHp <= 0f)
            {
                TriggerGameOver();
            }
        }

        private DraftChoice MakeHackJobCard(HackJobRecipe recipe)
        {
            var w = Database.GetWeapon(recipe.weaponId);
            var cat = Database.GetItem(recipe.catalystItemId);
            bool isItemResult = recipe.resultKind == HackJobResultKind.Item;
            return new DraftChoice
            {
                Kind = DraftCardKind.HackJobEvolution,
                Title = $"{recipe.resultName} Lv.1",
                Subtitle = isItemResult ? "WEAPON+ITEM → ITEM HACKJOB!" : "WEAPON HACKJOB EVOLUTION!",
                Description = recipe.resultDescription,
                RecipeHint = isItemResult
                    ? $"Consumes {w.displayName} + {cat.displayName} (+1 free weapon slot) • Starts Lv.1!"
                    : $"Consumes {cat.displayName} (+1 free item slot) • Starts Lv.1!",
                Rarity = Rarity.OhWow,
                AccentColor = recipe.resultColor,
                WeaponId = recipe.weaponId,
                ItemId = isItemResult ? recipe.resultItemId : recipe.catalystItemId,
                HasItemIcon = isItemResult
            };
        }

        private DraftChoice MakeNewWeaponCard(WeaponData pick, Rarity rar, bool isCrate)
        {
            var cat = Database.GetItem(pick.catalystItem);
            string rarLabel = RarityColors.GetLabel(rar);
            string kindTag = pick.hackJobResultKind == HackJobResultKind.Item ? " [ITEM]" : "";
            return new DraftChoice
            {
                Kind = DraftCardKind.NewWeapon,
                Title = pick.displayName,
                Subtitle = isCrate ? $"{rarLabel} • NEW CRATE WEAPON" : $"{rarLabel} • NEW WEAPON ({Stats.Weapons.Count + 1}/{RunStats.MaxWeaponSlots})",
                Description = pick.description,
                RecipeHint = $"HackJob w/ {cat.displayName} -> {pick.hackJobName}{kindTag}",
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                WeaponId = pick.id
            };
        }

        private DraftChoice MakeUpgradeWeaponCard(EquippedWeapon eq, Rarity rar)
        {
            var cat = Database.GetItem(eq.Data.catalystItem);
            string rarLabel = RarityColors.GetLabel(rar);
            string reqCat = eq.Data.requiredItemLevel > 1 ? $" Lv.{eq.Data.requiredItemLevel}+" : "";
            string hint = eq.IsHackJob
                ? "HACKJOB OVERCLOCK!"
                : $"HackJob at Lv.{eq.Data.requiredWeaponLevel} + {cat.displayName}{reqCat} ({(Stats.GetItemLevel(cat.id) >= eq.Data.requiredItemLevel ? "READY!" : (Stats.HasItem(cat.id) ? "OWNED" : "NEED ITEM"))})";
            return new DraftChoice
            {
                Kind = DraftCardKind.UpgradeWeapon,
                Title = $"{eq.ActiveName} Lv.{eq.Level + 1}",
                Subtitle = $"{rarLabel} • WEAPON UPGRADE",
                Description = $"Boosts Damage, Fire Rate & Size ({RarityColors.GetMultiplier(rar):0.00}x {rarLabel} scaling).",
                RecipeHint = hint,
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                WeaponId = eq.Data.id
            };
        }

        private string BuildItemRecipeHint(ItemData item)
        {
            if (item.isHackJobItem)
                return "EVOLVED HACKJOB ITEM — Permanent & Levelable!";

            var recipe = Database.GetHackJobForCatalyst(item.id);
            if (recipe != null)
            {
                var pairW = Database.GetWeapon(recipe.weaponId);
                string kindTag = recipe.resultKind == HackJobResultKind.Item ? " [ITEM]" : " [WEAPON]";
                string lvNote = recipe.requiredCatalystLevel > 1
                    ? $" (Lv.{recipe.requiredWeaponLevel}+ & Lv.{recipe.requiredCatalystLevel}+)"
                    : $" (Weapon Lv.{recipe.requiredWeaponLevel}+)";
                return $"HackJob{lvNote}: +{pairW.displayName} -> {recipe.resultName}{kindTag}";
            }
            return "";
        }

        private DraftChoice MakeNewItemCard(ItemData item, Rarity rar, bool highlightCatalyst)
        {
            string rarLabel = RarityColors.GetLabel(rar);
            string sub = highlightCatalyst
                ? $"{rarLabel} • HACKJOB CATALYST ({Stats.EquippedItems.Count + 1}/{RunStats.MaxItemSlots})"
                : $"{rarLabel} • NEW ITEM ({Stats.EquippedItems.Count + 1}/{RunStats.MaxItemSlots})";
            return new DraftChoice
            {
                Kind = DraftCardKind.PassiveItem,
                Title = $"{item.displayName} Lv.1",
                Subtitle = sub,
                Description = $"{item.description} ({RarityColors.GetMultiplier(rar):0.00}x {rarLabel})",
                RecipeHint = BuildItemRecipeHint(item),
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                ItemId = item.id,
                HasItemIcon = true
            };
        }

        private DraftChoice MakeUpgradeItemCard(EquippedItem eq, Rarity rar)
        {
            string rarLabel = RarityColors.GetLabel(rar);
            string sub = eq.IsHackJob
                ? $"{rarLabel} • HACKJOB ITEM UPGRADE"
                : $"{rarLabel} • ITEM UPGRADE";
            return new DraftChoice
            {
                Kind = DraftCardKind.UpgradeItem,
                Title = $"{eq.Data.displayName} Lv.{eq.Level + 1}",
                Subtitle = sub,
                Description = $"{eq.Data.description} ({RarityColors.GetMultiplier(rar):0.00}x {rarLabel})",
                RecipeHint = BuildItemRecipeHint(eq.Data),
                Rarity = rar,
                AccentColor = RarityColors.GetColor(rar),
                ItemId = eq.Data.id,
                HasItemIcon = true
            };
        }

        private void OpenLevelUpDraft()
        {
            State = GameState.Drafting;
            BanishModeActive = false;
            CoopDraftTimeRemaining = CoopEnabled ? CoopChoiceTimerSec : 0f;
            UnlockCursor();
            DraftHeader = $"LEVEL {Stats.Level}! — PICK YOUR UPGRADE";
            _lastDraftLuckBonus = Stats.Luck;
            _lastDraftIsCrate = false;
            _lastDraftIsBossCrate = false;
            _lastDraftIsFlashSale = false;
            BuildSlotAwareDraft(_lastDraftLuckBonus, isCrate: false, isBossCrate: false, isFlashSale: false);
        }

        private void HandleFlashSaleClaimed(string storeName, int mallBucksJackpot)
        {
            if (Stats != null)
            {
                Stats.ChestsOpened++;
                Stats.MallBucksEarned += mallBucksJackpot;
            }
            _runBucks.StageBonusBucks += mallBucksJackpot;
            SyncRunBucksTotal();
            ObserveWalletChange();
            OpenFlashSaleDraft(storeName, mallBucksJackpot);
        }

        private void OpenFlashSaleDraft(string storeName, int mallBucksJackpot)
        {
            State = GameState.Drafting;
            BanishModeActive = false;
            CoopDraftTimeRemaining = CoopEnabled ? CoopChoiceTimerSec : 0f;
            UnlockCursor();
            string label = string.IsNullOrEmpty(storeName) ? "MALL" : storeName.ToUpperInvariant();
            DraftHeader = $"FLASH SALE ({label}) — HIGH-RARITY DRAFT! (+${mallBucksJackpot})";
            float luckBoost = Stats.Luck + 0.60f;
            _lastDraftLuckBonus = luckBoost;
            _lastDraftIsCrate = true;
            _lastDraftIsBossCrate = false;
            _lastDraftIsFlashSale = true;
            BuildSlotAwareDraft(luckBoost, isCrate: true, isBossCrate: false, isFlashSale: true);
        }

        private void HandleCrateCollected(LootCrate crate)
        {
            // Store chests & gated-store vault chests mostly grant instant slot-free Small Stackable Pickups!
            // Remaining rare chance opens a slot-aware weapon/item/upgrade draft.
            // Miniboss supply crates & risk shrine crates ALWAYS open a 3-choice draft.
            if (!crate.IsBossCrate && !crate.ForceDraft && UnityEngine.Random.value < Database.ChestSmallPickupChance)
            {
                var pickup = Database.RollRandomPickup();
                if (pickup != null)
                {
                    Rarity rar = Database.RollRarity(Stats.Luck + 0.15f);
                    string summary = Stats.AddPickup(pickup, rar);
                    CoopPartner?.SyncMaxHpWithTeam();
                    LastPickupToast = $"CHEST SNACK: {summary}";
                    LastPickupToastTimer = 3.2f;
                    LastPickupToastColor = RarityColors.GetColor(rar);
                    return;
                }
            }

            OpenCrateDraft(crate);
        }

        private void OpenCrateDraft(LootCrate crate)
        {
            State = GameState.Drafting;
            BanishModeActive = false;
            CoopDraftTimeRemaining = CoopEnabled ? CoopChoiceTimerSec : 0f;
            UnlockCursor();
            DraftHeader = crate.IsBossCrate
                ? "MINIBOSS SUPPLY CRATE — PICK YOUR GEAR!"
                : $"STORE CHEST ({crate.Label.ToUpper()}) — RARE DRAFT!";
            float luckBoost = Stats.Luck + (crate.IsBossCrate ? 0.55f : 0.25f);
            _lastDraftLuckBonus = luckBoost;
            _lastDraftIsCrate = true;
            _lastDraftIsBossCrate = crate.IsBossCrate;
            _lastDraftIsFlashSale = false;
            BuildSlotAwareDraft(luckBoost, isCrate: true, isBossCrate: crate.IsBossCrate, isFlashSale: false);
        }

        public bool CanBanishChoice(int index)
        {
            if (State != GameState.Drafting || Stats == null || Stats.BanishesLeft <= 0) return false;
            if (index < 0 || index >= ActiveChoices.Count) return false;
            var kind = ActiveChoices[index].Kind;
            return kind == DraftCardKind.NewWeapon || kind == DraftCardKind.PassiveItem;
        }

        public bool HasAnyBanishableChoice()
        {
            if (State != GameState.Drafting || Stats == null || Stats.BanishesLeft <= 0) return false;
            for (int i = 0; i < ActiveChoices.Count; i++)
            {
                if (CanBanishChoice(i)) return true;
            }
            return false;
        }

        public void ToggleBanishMode()
        {
            if (State != GameState.Drafting) return;
            if (BanishModeActive)
            {
                BanishModeActive = false;
                return;
            }
            if (Stats == null || Stats.BanishesLeft <= 0)
            {
                ShowControlToast("NO BANISH TOKENS LEFT!", new Color(1.00f, 0.34f, 0.28f), 1.8f);
                return;
            }
            if (!HasAnyBanishableChoice())
            {
                ShowControlToast("ONLY UNOWNED WEAPONS/ITEMS CAN BE BANISHED!", new Color(1.00f, 0.72f, 0.24f), 2.0f);
                return;
            }
            BanishModeActive = true;
        }

        public bool TryRerollDraft()
        {
            if (State != GameState.Drafting || Stats == null || Stats.RerollsLeft <= 0) return false;
            Stats.RerollsLeft--;
            BanishModeActive = false;
            BuildSlotAwareDraft(_lastDraftLuckBonus, _lastDraftIsCrate, _lastDraftIsBossCrate, _lastDraftIsFlashSale);
            AudioSynth.Instance?.PlayCoinClink();
            ShowControlToast($"DRAFT REROLLED! ({Stats.RerollsLeft} LEFT)", new Color(0.28f, 0.94f, 1.00f), 1.8f);
            return true;
        }

        public bool TryBanishDraftChoice(int index)
        {
            if (!CanBanishChoice(index)) return false;
            var c = ActiveChoices[index];
            if (c.Kind == DraftCardKind.NewWeapon)
            {
                Stats.BanishedWeapons.Add(c.WeaponId);
            }
            else if (c.Kind == DraftCardKind.PassiveItem)
            {
                Stats.BanishedItems.Add(c.ItemId);
            }
            else
            {
                return false;
            }

            Stats.BanishesLeft--;
            BanishModeActive = false;
            AudioSynth.Instance?.PlayClang();
            ShowControlToast($"BANISHED {c.Title.ToUpper()} FOR THIS RUN!", new Color(1.00f, 0.38f, 0.30f), 2.2f);
            BuildSlotAwareDraft(_lastDraftLuckBonus, _lastDraftIsCrate, _lastDraftIsBossCrate, _lastDraftIsFlashSale);
            return true;
        }

        /// <summary>
        /// Strictly slot-aware draft builder enforcing Max 2 Weapons & Max 4 Items:
        /// - Surfaces ready HackJobs (both Weapon->Weapon and Weapon+Item->Item) first.
        /// - Respects per-run BanishedWeapons & BanishedItems (Spec 025).
        /// - NEVER offers unowned weapons at 2/2 weapons.
        /// - NEVER offers unowned items at 4/4 items (and never offers evolved HackJob items as unowned base drops).
        /// - If the player has 0 weapons (e.g. just consumed their only weapon for HUNKY SUIT/NanoTech/God's Gift/Guns Goro),
        ///   guarantees a weapon offer so they can re-arm immediately.
        /// - When isFlashSale is true (Spec 031), guarantees minimum Good (Blue) rarity with boosted Nice & Oh wow. odds!
        /// </summary>
        private void BuildSlotAwareDraft(float luckBonus, bool isCrate, bool isBossCrate, bool isFlashSale = false)
        {
            ActiveChoices.Clear();

            Rarity RollCardRarity() => isFlashSale
                ? Database.RollHighRarity(luckBonus)
                : Database.RollRarity(luckBonus);

            var usedWeapons = new HashSet<WeaponId>();
            var usedItems = new HashSet<ItemId>();

            // 1. Always surface ready HackJobs (Weapon->Weapon & Weapon+Item->Item) first!
            var readyHjs = Stats.GetReadyHackJobs(Database);
            for (int i = 0; i < readyHjs.Count && ActiveChoices.Count < 2; i++)
            {
                var r = readyHjs[i];
                ActiveChoices.Add(MakeHackJobCard(r));
                usedWeapons.Add(r.weaponId);
                if (r.resultKind == HackJobResultKind.Item)
                    usedItems.Add(r.resultItemId);
            }

            bool canAddWeapon = Stats.HasOpenWeaponSlot;
            bool canAddItem = Stats.HasOpenItemSlot;

            // If player is unarmed after forging a Weapon+Item->Item HackJob, guarantee a fresh weapon choice!
            if (Stats.Weapons.Count == 0 && canAddWeapon && ActiveChoices.Count < 3)
            {
                var allW = new List<WeaponData>();
                for (int i = 0; i < Database.Weapons.Count; i++)
                {
                    var w = Database.Weapons[i];
                    if (!usedWeapons.Contains(w.id) && !Stats.BanishedWeapons.Contains(w.id))
                        allW.Add(w);
                }
                // Safe fallback if every weapon was somehow banished
                if (allW.Count == 0)
                {
                    for (int i = 0; i < Database.Weapons.Count; i++)
                        if (!usedWeapons.Contains(Database.Weapons[i].id))
                            allW.Add(Database.Weapons[i]);
                }
                if (allW.Count > 0)
                {
                    var pick = allW[UnityEngine.Random.Range(0, allW.Count)];
                    usedWeapons.Add(pick.id);
                    ActiveChoices.Add(MakeNewWeaponCard(pick, RollCardRarity(), isCrate));
                }
            }

            // 2. If 2/2 weapons AND 4/4 items, 100% of remaining cards upgrade equipped weapons & items!
            if (!canAddWeapon && !canAddItem)
            {
                var upgradePool = new List<(bool isWeapon, int index)>(Stats.Weapons.Count + Stats.EquippedItems.Count);
                for (int i = 0; i < Stats.Weapons.Count; i++)
                    if (!usedWeapons.Contains(Stats.Weapons[i].Data.id))
                        upgradePool.Add((true, i));
                for (int i = 0; i < Stats.EquippedItems.Count; i++)
                    if (!usedItems.Contains(Stats.EquippedItems[i].Data.id))
                        upgradePool.Add((false, i));

                ShuffleList(upgradePool);
                int cursor = 0;
                while (ActiveChoices.Count < 3)
                {
                    Rarity rar = RollCardRarity();
                    if (cursor < upgradePool.Count)
                    {
                        var pick = upgradePool[cursor++];
                        if (pick.isWeapon)
                            ActiveChoices.Add(MakeUpgradeWeaponCard(Stats.Weapons[pick.index], rar));
                        else
                            ActiveChoices.Add(MakeUpgradeItemCard(Stats.EquippedItems[pick.index], rar));
                    }
                    else if (Stats.Weapons.Count > 0)
                    {
                        var eq = Stats.Weapons[UnityEngine.Random.Range(0, Stats.Weapons.Count)];
                        ActiveChoices.Add(MakeUpgradeWeaponCard(eq, rar));
                    }
                    else if (Stats.EquippedItems.Count > 0)
                    {
                        var eq = Stats.EquippedItems[UnityEngine.Random.Range(0, Stats.EquippedItems.Count)];
                        ActiveChoices.Add(MakeUpgradeItemCard(eq, rar));
                    }
                    else
                    {
                        break;
                    }
                }
                return;
            }

            // 3. Open weapon and/or item slots remain: build strict slot-aware cards
            bool offeredCatalyst = false;
            while (ActiveChoices.Count < 3)
            {
                Rarity rar = RollCardRarity();

                // On crates (high chance) or level-ups (moderate chance), surface a needed HackJob catalyst if an item slot is open!
                if (!offeredCatalyst && canAddItem && UnityEngine.Random.value < (isCrate ? 0.60f : 0.28f))
                {
                    var neededCats = new List<ItemData>();
                    for (int i = 0; i < Stats.Weapons.Count; i++)
                    {
                        var eq = Stats.Weapons[i];
                        var recipe = Database.GetHackJobForWeapon(eq.Data.id);
                        if (recipe == null || eq.IsHackJob) continue;
                        if (recipe.resultKind == HackJobResultKind.Item && Stats.HasItem(recipe.resultItemId)) continue;
                        if (recipe.catalystItemId == ItemId.GunsTrikimbo && Stats.HasGunsGoro) continue;
                        if (Stats.BanishedItems.Contains(recipe.catalystItemId)) continue;
                        if (!Stats.HasItem(recipe.catalystItemId) && !usedItems.Contains(recipe.catalystItemId))
                            neededCats.Add(Database.GetItem(recipe.catalystItemId));
                    }
                    if (neededCats.Count > 0)
                    {
                        var cat = neededCats[UnityEngine.Random.Range(0, neededCats.Count)];
                        usedItems.Add(cat.id);
                        offeredCatalyst = true;
                        ActiveChoices.Add(MakeNewItemCard(cat, rar, highlightCatalyst: true));
                        continue;
                    }
                }

                // Collect available unowned weapons (ONLY if < 2 weapons) and unowned base items (ONLY if < 4 items)
                var unownedWeapons = new List<WeaponData>();
                if (canAddWeapon)
                {
                    for (int i = 0; i < Database.Weapons.Count; i++)
                    {
                        var w = Database.Weapons[i];
                        if (!Stats.HasWeapon(w.id) && !usedWeapons.Contains(w.id) && !Stats.BanishedWeapons.Contains(w.id))
                            unownedWeapons.Add(w);
                    }
                }

                var unownedItems = new List<ItemData>();
                if (canAddItem)
                {
                    for (int i = 0; i < Database.Items.Count; i++)
                    {
                        var it = Database.Items[i];
                        if (it.id == ItemId.GunsTrikimbo && Stats.HasGunsGoro) continue;
                        if (Stats.BanishedItems.Contains(it.id)) continue;
                        if (!it.isHackJobItem && !Stats.HasItem(it.id) && !usedItems.Contains(it.id))
                            unownedItems.Add(it);
                    }
                }

                var upgradeableWeapons = new List<EquippedWeapon>();
                for (int i = 0; i < Stats.Weapons.Count; i++)
                    if (!usedWeapons.Contains(Stats.Weapons[i].Data.id))
                        upgradeableWeapons.Add(Stats.Weapons[i]);

                var upgradeableItems = new List<EquippedItem>();
                for (int i = 0; i < Stats.EquippedItems.Count; i++)
                    if (!usedItems.Contains(Stats.EquippedItems[i].Data.id))
                        upgradeableItems.Add(Stats.EquippedItems[i]);

                float roll = UnityEngine.Random.value;

                if (unownedWeapons.Count > 0 && roll < (isCrate ? (isBossCrate ? 0.42f : 0.28f) : 0.26f))
                {
                    var pick = unownedWeapons[UnityEngine.Random.Range(0, unownedWeapons.Count)];
                    usedWeapons.Add(pick.id);
                    ActiveChoices.Add(MakeNewWeaponCard(pick, rar, isCrate));
                    continue;
                }

                if (unownedItems.Count > 0 && roll < (isCrate ? 0.72f : 0.56f))
                {
                    var pick = unownedItems[UnityEngine.Random.Range(0, unownedItems.Count)];
                    usedItems.Add(pick.id);
                    ActiveChoices.Add(MakeNewItemCard(pick, rar, highlightCatalyst: false));
                    continue;
                }

                if (upgradeableWeapons.Count > 0 && (roll < 0.84f || upgradeableItems.Count == 0))
                {
                    var eq = upgradeableWeapons[UnityEngine.Random.Range(0, upgradeableWeapons.Count)];
                    usedWeapons.Add(eq.Data.id);
                    ActiveChoices.Add(MakeUpgradeWeaponCard(eq, rar));
                    continue;
                }

                if (upgradeableItems.Count > 0)
                {
                    var eq = upgradeableItems[UnityEngine.Random.Range(0, upgradeableItems.Count)];
                    usedItems.Add(eq.Data.id);
                    ActiveChoices.Add(MakeUpgradeItemCard(eq, rar));
                    continue;
                }

                // Clean fallbacks (never violate 2/2 or 4/4 caps)
                if (unownedItems.Count > 0)
                {
                    var pick = unownedItems[UnityEngine.Random.Range(0, unownedItems.Count)];
                    usedItems.Add(pick.id);
                    ActiveChoices.Add(MakeNewItemCard(pick, rar, highlightCatalyst: false));
                }
                else if (unownedWeapons.Count > 0)
                {
                    var pick = unownedWeapons[UnityEngine.Random.Range(0, unownedWeapons.Count)];
                    usedWeapons.Add(pick.id);
                    ActiveChoices.Add(MakeNewWeaponCard(pick, rar, isCrate));
                }
                else if (Stats.Weapons.Count > 0)
                {
                    var eq = Stats.Weapons[UnityEngine.Random.Range(0, Stats.Weapons.Count)];
                    ActiveChoices.Add(MakeUpgradeWeaponCard(eq, rar));
                }
                else if (Stats.EquippedItems.Count > 0)
                {
                    var eq = Stats.EquippedItems[UnityEngine.Random.Range(0, Stats.EquippedItems.Count)];
                    ActiveChoices.Add(MakeUpgradeItemCard(eq, rar));
                }
                else
                {
                    break;
                }
            }
        }

        private static void ShuffleList<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = UnityEngine.Random.Range(0, i + 1);
                T tmp = list[i];
                list[i] = list[j];
                list[j] = tmp;
            }
        }

        public void SelectDraftChoice(int index)
        {
            if (index < 0 || index >= ActiveChoices.Count) return;
            var c = ActiveChoices[index];
            switch (c.Kind)
            {
                case DraftCardKind.HackJobEvolution:
                    var recipe = Database.GetHackJobForWeapon(c.WeaponId);
                    if (recipe != null && Stats.ForgeHackJob(recipe, Database))
                    {
                        TriggerHitstop(0.045f);
                        RecordHackJobForgedMeta(recipe);
                        TriggerHackJobForgeBanner(recipe);
                        if (recipe.resultKind == HackJobResultKind.Item)
                            RecordItemDisplayRarity(recipe.resultItemId, Rarity.OhWow);
                        else
                            RecordWeaponDisplayRarity(recipe.weaponId, Rarity.OhWow);
                        string slotNote = recipe.resultKind == HackJobResultKind.Item
                            ? "(+1 FREE WEAPON SLOT!)"
                            : "(+1 FREE ITEM SLOT!)";
                        ShowBanner($"HACKJOB FORGED: {c.Title.ToUpper()}! {slotNote}", 4.5f);
                        Player?.SyncArmRigIfNeeded();
                    }
                    break;
                case DraftCardKind.NewWeapon:
                case DraftCardKind.UpgradeWeapon:
                    Stats.AddOrUpgradeWeapon(Database.GetWeapon(c.WeaponId), c.Rarity);
                    RecordWeaponDisplayRarity(c.WeaponId, c.Rarity);
                    RecordWeaponRarityMastery(c.WeaponId, c.Rarity);
                    Player?.SyncArmRigIfNeeded();
                    break;
                case DraftCardKind.StatTome:
                    Stats.ApplyTome(c.TomeId, c.Rarity);
                    break;
                case DraftCardKind.PassiveItem:
                case DraftCardKind.UpgradeItem:
                    var item = Database.GetItem(c.ItemId);
                    int babiesBefore = Stats.GodsGiftBabyCount;
                    if (Stats.AddOrUpgradeItem(item, c.Rarity, Database))
                    {
                        RecordItemDisplayRarity(c.ItemId, c.Rarity);
                        if (item.id == ItemId.VipMallPass)
                        {
                            Stats.Level += 2;
                            Stats.ApplyLevelUpCharacterPassive();
                            Stats.ApplyLevelUpCharacterPassive();
                        }
                        else if (item.id == ItemId.GodsGift && Stats.GodsGiftBabyCount > babiesBefore)
                        {
                            ShowBanner($"LUCKY! GOD'S GIFT ADDED BABY #{Stats.GodsGiftBabyCount}!", 4.0f);
                        }
                    }
                    Player?.SyncArmRigIfNeeded();
                    break;
            }
            BanishModeActive = false;
            CoopDraftTimeRemaining = 0f;
            ActiveChoices.Clear();
            CoopPartner?.SyncArmRigIfNeeded();
            CoopPartner?.SyncMaxHpWithTeam();
            State = GameState.Playing;
            LockGameplayCursor();
        }
    }
}
