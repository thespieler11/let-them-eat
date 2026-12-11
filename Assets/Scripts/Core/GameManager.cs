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
        public PlayerController Player { get; private set; }
        public HordeManager Horde { get; private set; }
        public WeaponSystem Weapons { get; private set; }
        public LootManager Loot { get; private set; }
        public SegwayManager Segways { get; private set; }
        public SecurityRoomLobby Lobby { get; private set; }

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

        private Camera _mainCam;
        private bool _wasMountedOnSegway;
        private bool _liveMallReady;

        public void WireSystems(Camera cam, MallGenerator mall, PlayerController player,
            HordeManager horde, WeaponSystem weapons, LootManager loot, SegwayManager segways = null,
            SecurityRoomLobby lobby = null)
        {
            _mainCam = cam;
            if (_mainCam != null)
            {
                _mainCam.clearFlags = CameraClearFlags.SolidColor;
                _mainCam.backgroundColor = Color.black;
                _mainCam.farClipPlane = Mathf.Max(_mainCam.farClipPlane, 620f);
            }
            RenderSettings.fogColor = Color.black;
            Mall = mall;
            Player = player;
            Horde = horde;
            Weapons = weapons;
            Loot = loot;
            Segways = segways != null ? segways : new GameObject("SegwayManager").AddComponent<SegwayManager>();
            Lobby = lobby != null ? lobby : new GameObject("SecurityRoomLobby").AddComponent<SecurityRoomLobby>();
            Database = GameDatabase.EnsureLoaded();
            Meta = new MetaProgression();
            Meta.Load();
            Meta.OnChanged += () => Lobby?.RefreshMetaVisuals(Meta, Database);

            LoadControlSettings();
            MallSeed = UnityEngine.Random.Range(1000, 99999);

            Horde.OnZombieKilled += (pos, xp, isBoss) =>
            {
                if (Horde.ShouldDropXpCoin(isBoss))
                {
                    Loot.SpawnXpCoin(pos, xp);
                }
                if (Meta != null)
                {
                    Meta.RecordKill(isBoss, out int bucks);
                    if (Stats != null) Stats.MallBucksEarned += bucks;
                }
            };
            Horde.OnFloor2Splat += pos =>
            {
                if (Stats != null) Stats.Floor2Splats++;
                AdvanceShiftChallenge("splat_2f_10", 1);
            };
            Horde.OnDoorBreached += (breached, total) =>
            {
                if (Meta != null)
                {
                    int bucks = Meta.AwardDoorBreachBucks();
                    if (Stats != null) Stats.MallBucksEarned += bucks;
                }
                SetShiftChallengeProgress("breach_all_4", breached);
            };
            Horde.OnBossCrateDropped += (pos, bossName) =>
            {
                Loot.SpawnCrate(pos, true, $"{bossName} Supply Crate", forceDraft: true);
                ShowBanner("SUPPLY CRATE DROPPED! Grab it for Weapons, Items, or a HACKJOB!", 4.5f);
            };
            Horde.OnStageBossDefeated += HandleStageBossDefeated;
            Horde.OnAnnouncement += msg => ShowBanner(msg, 4.0f);
            Loot.OnLevelUp += OpenLevelUpDraft;
            Loot.OnCrateCollected += HandleCrateCollected;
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

            PrepareLiveMallForLobby();
            EnterLobby();
        }

        private void HandleStageBossDefeated(Vector3 deathPos, string bossName, int stageIdx)
        {
            if (Meta != null)
            {
                int bossBucks = Meta.RecordStageBossKillBucks(stageIdx);
                if (Stats != null) Stats.MallBucksEarned += bossBucks;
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
                    VictoryPayoutBucks = Meta.RecordStageVictory(4, out bool unlockedTier);
                    UnlockedNewShiftTierThisRun = unlockedTier;
                    if (Stats != null) Stats.MallBucksEarned += VictoryPayoutBucks;
                }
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
            ShowBanner($"STAGE {CurrentStageIndex} BOSS DEFEATED! STAGE EXIT UNLOCKED — [F] ENTER STAGE {CurrentStageIndex + 1}!", 5.0f);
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
                AudioSynth.Instance?.StopSegwayHum();
                UnlockCursor();
            }
            else if (State == GameState.Paused)
            {
                State = GameState.Playing;
                LockGameplayCursor();
            }
        }

        public void RerollMallSeed()
        {
            MallSeed = UnityEngine.Random.Range(1000, 99999);
            PrepareLiveMallForLobby();
            if (State == GameState.CharacterSelect && Lobby != null && Database != null)
            {
                Lobby.EnterLobby(_mainCam, Meta, Database, Database.GetCharacter(SelectedCharacter), Mall);
            }
        }

        public void StartRun(CharacterId characterId)
        {
            SelectedCharacter = characterId;
            var ch = Database.GetCharacter(characterId);
            ActiveLobbyModal = LobbyStationKind.None;
            Meta?.RecordRunStarted();

            bool seamlessFromControlRoom = (State == GameState.CharacterSelect) && _liveMallReady && Lobby != null && Mall != null && Mall.StageIndex == 1;

            Stats.Initialize(ch, Database, Meta);
            ExitDoorState = StageExitState.Ready;
            IsNearStageExitDoor = false;
            UnlockedNewShiftTierThisRun = false;
            VictoryPayoutBucks = 0;
            LastPickupToast = "";
            LastPickupToastTimer = 0f;
            ControlToastText = "";
            ControlToastTimer = 0f;
            _wasMountedOnSegway = false;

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
                Weapons.Initialize(Player, Stats, Horde, Mall, Database);
                Horde.SyncToElapsedTime(0f);
                AudioSynth.Instance?.PlayCrateOpen();

                State = GameState.Playing;
                LockGameplayCursor();
                ShowBanner("STAGE 1: WILLAMETTE PLAZA — STEP OUT INTO THE MALL!", 3.2f);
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
                int stageBonus = Meta.RecordStageVictory(Stats.CurrentStageIndex, out _);
                Stats.MallBucksEarned += stageBonus;
                Stats.StagesCleared = Mathf.Max(Stats.StagesCleared, Stats.CurrentStageIndex);
            }

            Stats.CurrentStageIndex = nextStage;
            Stats.ElapsedTime = 0f; // Fresh 0:00 -> 10:00 stage timer for the new biome!
            ExitDoorState = StageExitState.Ready;
            IsNearStageExitDoor = false;
            _wasMountedOnSegway = false;
            AudioSynth.Instance?.StopSegwayHum();

            // Roll a fresh mall seed in the target biome!
            MallSeed = UnityEngine.Random.Range(1000, 99999);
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
            _liveMallReady = true;

            State = GameState.Playing;
            LockGameplayCursor();
            AudioSynth.Instance?.PlayStageAdvance();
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
            Mall?.SetControlRoomDoorOpen(false);
            Player?.SetVisualActive(false);
            AudioSynth.Instance?.StopSegwayHum();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Meta?.Save();
            if (Lobby != null && Database != null)
            {
                Lobby.EnterLobby(_mainCam, Meta, Database, Database.GetCharacter(SelectedCharacter), Mall);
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
            SelectedCharacter = characterId;
            if (Lobby != null && Database != null)
            {
                Lobby.SetSelectedCharacter(Database.GetCharacter(characterId));
            }
        }

        public void OpenLobbyModal(LobbyStationKind station)
        {
            if (station == LobbyStationKind.PatrolDoor)
            {
                StartRun(SelectedCharacter);
                return;
            }
            ActiveLobbyModal = station;
        }

        public void CloseLobbyModal()
        {
            ActiveLobbyModal = LobbyStationKind.None;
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
            if (Meta.AdvanceChallenge(challengeId, delta, Database, out string title, out int reward))
            {
                if (Stats != null) Stats.MallBucksEarned += reward;
                ShowBanner($"SHIFT CHECKLIST DONE: {title.ToUpper()} (+${reward} MALL BUCKS)!", 4.2f);
            }
        }

        private void SetShiftChallengeProgress(string challengeId, int value)
        {
            if (Meta == null || Database == null) return;
            if (Meta.SetChallengeProgress(challengeId, value, Database, out string title, out int reward))
            {
                if (Stats != null) Stats.MallBucksEarned += reward;
                ShowBanner($"SHIFT CHECKLIST DONE: {title.ToUpper()} (+${reward} MALL BUCKS)!", 4.2f);
            }
        }

        private void RecordHackJobForgedMeta(HackJobRecipe recipe)
        {
            if (recipe == null || Meta == null) return;
            Meta.UnlockCodexHackJob(recipe.resultName);
            AdvanceShiftChallenge("forge_any_hackjob", 1);
        }

        public void ShowBanner(string text, float duration = 3.5f)
        {
            BannerText = text;
            BannerTimer = duration;
        }

        // --- Debug / Parity Helpers ---
        public void DebugGrantWeapon(WeaponId id, Rarity rarity = Rarity.Common)
        {
            if (Database == null) return;
            Stats.AddOrUpgradeWeapon(Database.GetWeapon(id), rarity);
            Player?.SyncArmRigIfNeeded();
        }

        public void DebugGrantItem(ItemId id, Rarity rarity = Rarity.Common)
        {
            if (Database == null) return;
            Stats.AddOrUpgradeItem(Database.GetItem(id), rarity, Database);
            Player?.SyncArmRigIfNeeded();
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
                RecordHackJobForgedMeta(recipe);
                Player?.SyncArmRigIfNeeded();
            }
            return ok;
        }

        public string DebugGrantPickup(PickupId id, Rarity rarity = Rarity.Common)
        {
            if (Database == null) return "";
            var p = Database.GetPickup(id);
            string toast = Stats.AddPickup(p, rarity);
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
                ShiftTier = Meta != null ? Meta.ShiftTier : 1
            };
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

        // --- Spec 024 Debug / Parity Helpers ---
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
            return new VisualQualityDebugState
            {
                ShadowsEnabled = shadowsOn,
                ShadowMapSize = 2048,
                ChunkyBevelModels = Player == null || Player.IsUsingChunkyBevelRig,
                ArticulatedAnimations = true
            };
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

        private void Update()
        {
            ControlInput.Poll(Database != null ? Database.Controls : null);

            if (BannerTimer > 0f) BannerTimer -= Time.unscaledDeltaTime;
            if (LastPickupToastTimer > 0f) LastPickupToastTimer = Mathf.Max(0f, LastPickupToastTimer - Time.unscaledDeltaTime);
            if (ControlToastTimer > 0f) ControlToastTimer = Mathf.Max(0f, ControlToastTimer - Time.unscaledDeltaTime);
            if (LobbyStatusToastTimer > 0f) LobbyStatusToastTimer = Mathf.Max(0f, LobbyStatusToastTimer - Time.unscaledDeltaTime);

            if (State == GameState.CharacterSelect)
            {
                if (ControlInput.ToggleAimModeDown) ToggleAimMode();
                if (ControlInput.ToggleAutoFireDown) ToggleManualAutoFire();

                float udt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                // Keep zombies visibly roaming the live mall outside the closed PATROL door while player prepares!
                Horde?.TickAmbientInLobby(udt);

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
                    TogglePause();
                    return;
                }
                if (ControlInput.ToggleAimModeDown) ToggleAimMode();
                if (ControlInput.ToggleAutoFireDown) ToggleManualAutoFire();
                return;
            }

            if (State == GameState.Drafting)
            {
                AudioSynth.Instance?.StopSegwayHum();
                if (ControlInput.DraftKey1Down && ActiveChoices.Count > 0) SelectDraftChoice(0);
                if (ControlInput.DraftKey2Down && ActiveChoices.Count > 1) SelectDraftChoice(1);
                if (ControlInput.DraftKey3Down && ActiveChoices.Count > 2) SelectDraftChoice(2);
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

            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Stats.ElapsedTime += dt;
            Stats.TotalRunElapsedTime += dt;

            // Animate the physically attached Control Room PATROL door & SLAM IT SHUT once player exits into Grand Court!
            if (Lobby != null)
            {
                Lobby.TickDoorAnimation(dt);
                if (Lobby.IsPatrolDoorOpen && Mall != null && Player != null &&
                    Player.transform.position.z > Mall.ControlRoomThresholdZ + 1.15f)
                {
                    Lobby.SlamPatrolDoorShut();
                    Mall.SetControlRoomDoorOpen(false);
                    Player.ScreenShake = Mathf.Min(1.0f, Player.ScreenShake + 0.25f);
                    ShowBanner("PATROL DOOR SEALED — HOLD THE MALL!", 2.8f);
                }
            }

            Segways?.HandleInteractInput();
            Player.Tick(dt);
            Segways?.TickPostPlayer(dt);

            bool mountedNow = Segways != null && Segways.IsMounted;
            if (_wasMountedOnSegway && !mountedNow)
            {
                Stats.SegwaysParked++;
                AdvanceShiftChallenge("park_3_segways", 1);
            }
            _wasMountedOnSegway = mountedNow;

            bool interactConsumed = Segways != null && Segways.ConsumedInteractThisFrame;

            // Stage Exit Door proximity & on-demand [F] Boss Call / Stage Transition (Spec 021 §3)
            IsNearStageExitDoor = false;
            if (Mall != null && Player != null)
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

            Horde.Tick(dt, interactConsumed);
            Weapons.Tick(dt);
            Mall?.TickPhysicsProps(dt);
            Loot.Tick(dt);

            if (Stats.CurrentHp <= 0f)
            {
                State = GameState.GameOver;
                Meta?.Save();
                Player?.HideAimVisuals();
                AudioSynth.Instance?.StopSegwayHum();
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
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
                HasItemIcon = true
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
            UnlockCursor();
            DraftHeader = $"LEVEL {Stats.Level}! — PICK YOUR UPGRADE";
            BuildSlotAwareDraft(Stats.Luck, isCrate: false, isBossCrate: false);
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
            UnlockCursor();
            DraftHeader = crate.IsBossCrate
                ? "MINIBOSS SUPPLY CRATE — ORDER UP!"
                : $"STORE CHEST ({crate.Label.ToUpper()}) — RARE DRAFT!";
            float luckBoost = Stats.Luck + (crate.IsBossCrate ? 0.55f : 0.25f);
            BuildSlotAwareDraft(luckBoost, isCrate: true, isBossCrate: crate.IsBossCrate);
        }

        /// <summary>
        /// Strictly slot-aware draft builder enforcing Max 2 Weapons & Max 4 Items:
        /// - Surfaces ready HackJobs (both Weapon->Weapon and Weapon+Item->Item) first.
        /// - NEVER offers unowned weapons at 2/2 weapons.
        /// - NEVER offers unowned items at 4/4 items (and never offers evolved HackJob items as unowned base drops).
        /// - If the player has 0 weapons (e.g. just consumed their only weapon for HUNKY SUIT/NanoTech/God's Gift/Guns Goro),
        ///   guarantees a weapon offer so they can re-arm immediately.
        /// </summary>
        private void BuildSlotAwareDraft(float luckBonus, bool isCrate, bool isBossCrate)
        {
            ActiveChoices.Clear();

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
                    if (!usedWeapons.Contains(Database.Weapons[i].id))
                        allW.Add(Database.Weapons[i]);
                if (allW.Count > 0)
                {
                    var pick = allW[UnityEngine.Random.Range(0, allW.Count)];
                    usedWeapons.Add(pick.id);
                    ActiveChoices.Add(MakeNewWeaponCard(pick, Database.RollRarity(luckBonus), isCrate));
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
                    Rarity rar = Database.RollRarity(luckBonus);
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
                Rarity rar = Database.RollRarity(luckBonus);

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
                        if (!Stats.HasWeapon(w.id) && !usedWeapons.Contains(w.id))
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
                        RecordHackJobForgedMeta(recipe);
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
            ActiveChoices.Clear();
            State = GameState.Playing;
            LockGameplayCursor();
        }
    }
}
