using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Horde
{
    public enum ZombieKind
    {
        Shambler,
        Jogger,
        MallCop,
        AnkleBiter,
        BossBigChomp,
        BossManagerKaren,
        BossJanitorJuggernaut,
        Mastermind,
        StageBossMallManager,
        StageBossMegaSanta,
        StageBossMaintenanceColossus,
        StageBossShiftWarden
    }

    public struct ZombieUnit
    {
        public bool Alive;
        public ZombieKind Kind;
        public bool IsBoss;
        public bool IsStageBoss;
        public int StageBossStageIndex;
        public bool IsMastermind;
        public bool IsMastermindBuffed;
        public Vector3 Position;
        public Vector3 KnockVel;
        public float Hp;
        public float MaxHp;
        public float Speed;
        public float Radius;
        public float Damage;
        public float Scale;
        public float HitFlash;
        public float WobblePhase;
        public float FlankAngle;
        public float FlankPhase;
        public float AbilityTimer;
        public float VerticalVel;
        public float StumbleTimer;
        public float StumbleCooldown;
        public int BloodySteps;
        public float StepDistAccum;
        public sbyte NextFootSide;
        public bool FallingFrom2F;
        public bool RailingDiver;
        public Color BodyColor;
        public string DisplayName;

        // Spec 031 Mall Elite Zombie Archetypes state
        public ZombieArchetype Archetype;
        public Vector3 FacingDir;
        public bool CartIntact;
        public float CartRecoverTimer;
        public bool ShieldIntact;
        public float TelegraphTimer;
        public float TelegraphMax;
        public Vector3 TelegraphDir;

        public bool IsElite => ZombieController.IsMallElite(Archetype);
    }

    /// <summary>
    /// High-performance GPU-Instanced Horde Manager supporting 1,200 simultaneous cartoony zombies
    /// using Graphics.RenderMeshInstanced + spatial hash grid separation + MallNavGrid flow-field!
    /// Includes 10-minute pacing, swarmy flanking AI, dynamic organic multi-lobe blood & footprints,
    /// non-linear XP coin drop taper, and 10:00 Overtime Mastermind psychic aura overlords (spec 020).
    /// </summary>
    public class HordeManager : MonoBehaviour
    {
        private struct BangingZombie
        {
            public int DoorIndex;
            public Vector3 BasePos;
            public float Scale;
            public float Phase;
            public float Speed;
            public Color BodyColor;
            public ZombieKind Kind;
        }

        private struct SplatDecal
        {
            public bool Active;
            public Vector3 Position;
            public float Scale;
            public float Age;
            public float Lifetime;
            public float Yaw;
            public Color Color;
        }

        private struct BloodParticle
        {
            public bool Active;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Scale;
            public float Life;
            public float MaxLife;
            public Color Color;
        }

        private struct BloodDecal
        {
            public bool Active;
            public Vector3 Position;
            public float InitialRadius;
            public float Radius;
            public float TargetRadius;
            public float SpreadTimer;
            public float SpreadDuration;
            public float Aspect;
            public float Age;
            public float Yaw;
            public int MergeCount;
            public int LobeCount;
            public Vector2 LobeOff0;
            public Vector2 LobeOff1;
            public Vector2 LobeOff2;
            public Vector2 LobeOff3;
            public float LobeScale0;
            public float LobeScale1;
            public float LobeScale2;
            public float LobeScale3;
            public Color Color;

            public bool IsSpreading => Active && (SpreadTimer < SpreadDuration || Radius < TargetRadius - 0.025f);
        }

        private struct BloodFootprint
        {
            public bool Active;
            public Vector3 Position;
            public float Yaw;
            public float Scale;
            public float Alpha;
            public float Age;
            public bool IsZombie;
        }

        public enum ZombieAccessoryKind
        {
            BaseballCap = 0,
            CrookedTie = 1,
            Sunglasses = 2,
            ShoppingBag = 3
        }

        private struct FlyingAccessory
        {
            public bool Active;
            public ZombieAccessoryKind Kind;
            public Vector3 Position;
            public Vector3 Velocity;
            public Vector3 Angles;
            public Vector3 Spin;
            public float Scale;
            public float Life;
            public float MaxLife;
            public Color PrimaryColor;
            public Color AccentColor;
        }

        private struct BossTelegraphRing
        {
            public bool Active;
            public int OwnerZombieIdx;
            public ZombieKind AttackKind;
            public bool FollowOwner;
            public bool RequiresGrounded;
            public Vector3 Position;
            public float MaxRadius;
            public float Damage;
            public float Knockback;
            public float ShockwaveDuration;
            public float Age;
            public float Duration;
            public Color ShockwaveColor;
        }

        private struct BossHazardEffect
        {
            public bool Active;
            public bool IsGiftBomb;
            public bool RequiresGrounded;
            public Vector3 Position;
            public float Radius;
            public float MaxRadius;
            public float Damage;
            public float Knockback;
            public float Age;
            public float Duration;
            public bool DealtDamage;
            public Color Color;
        }

        private struct GreasePoolHazard
        {
            public bool Active;
            public Vector3 Position;
            public float Radius;
            public float Age;
            public float Lifetime;
            public float TickTimer;
            public float SteamTimer;
            public float Yaw;
        }

        private struct RollingCartHazard
        {
            public bool Active;
            public bool IsDecoupledTumble;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Yaw;
            public float RollAngle;
            public float PitchAngle;
            public float SpinSpeed;
            public float Traveled;
            public float MaxTravel;
            public float Age;
            public float Lifetime;
            public float WheelSpin;
            public bool HitP1;
            public bool HitP2;
        }

        private struct EliteSparkParticle
        {
            public bool Active;
            public bool IsSteam;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Scale;
            public float Life;
            public float MaxLife;
            public Color Color;
        }

        public const int MaxZombies = 1200;
        public const int MaxSplats = 48;
        public const int MaxBloodParticles = 280;
        public const int MaxBloodDecals = 500;
        public const int MaxBloodFootprints = 320;
        public const int MaxBossHazards = 24;
        public const int MaxBossTelegraphs = 12;
        public const int MaxFlyingAccessories = 64;
        public const int MaxGreasePools = ZombieController.MaxActiveGreasePools;
        public const int MaxRollingCarts = 12;
        public const int MaxEliteSparks = 96;
        public const float BossTelegraphDuration = 0.85f;
        private const float BloodMergeRadius = 2.4f;
        private const float BloodMaxPuddleRadius = 3.65f;

        public readonly ZombieUnit[] Zombies = new ZombieUnit[MaxZombies];
        public RomeroZombieConfig RomeroCfg { get; private set; } = new RomeroZombieConfig();
        public PacingConfig PacingCfg { get; private set; } = new PacingConfig();
        public StageBiomeConfig ActiveBiome { get; private set; }
        public int AliveCount { get; private set; }
        public int ActiveBossIndex { get; private set; } = -1;
        public int ActiveStageBossIndex { get; private set; } = -1;
        public bool IsStageBossAlive => ActiveStageBossIndex >= 0 && ActiveStageBossIndex < MaxZombies && Zombies[ActiveStageBossIndex].Alive;
        public string ActiveStageBossName => IsStageBossAlive ? Zombies[ActiveStageBossIndex].DisplayName : (ActiveBiome != null ? ActiveBiome.stageBossName : "THE MALL MANAGER");
        public string ActiveStageBossTagline
        {
            get
            {
                int stageIdx = IsStageBossAlive
                    ? Zombies[ActiveStageBossIndex].StageBossStageIndex
                    : (ActiveBiome != null ? ActiveBiome.stageIndex : 1);
                ZombieController.GetStageBossIdentity(stageIdx, out _, out string fallbackTagline);
                if (!IsStageBossAlive && ActiveBiome != null && !string.IsNullOrEmpty(ActiveBiome.stageBossTagline))
                    return ActiveBiome.stageBossTagline;
                return fallbackTagline;
            }
        }
        public int ActiveMastermindCount { get; private set; }
        public int BuffedZombieCount { get; private set; }
        public int ActiveFlyingAccessoriesCount { get; private set; }
        public int ActiveBossTelegraphsCount { get; private set; }
        public int ActiveGreasePoolsCount { get; private set; }
        public int ActiveRollingCartsCount { get; private set; }
        public bool HighContrastTelegraphs { get; set; }
        public int DoorsBreached { get; private set; }
        public int NearestClosedDoorIndex { get; private set; } = -1;
        public bool IsUsingCC0ZombieModels { get; private set; }
        public bool IsOvertime => _stats != null && PacingCfg != null && _stats.ElapsedTime >= PacingCfg.targetRunDurationSec;

        public float StageHpMult => ActiveBiome != null ? ActiveBiome.zombieHpMult : 1.0f;
        public float StageDamageMult => ActiveBiome != null ? ActiveBiome.zombieDamageMult : 1.0f;
        public float StageSpeedMult => ActiveBiome != null ? ActiveBiome.zombieSpeedMult : 1.0f;
        public float ShiftTierHpMult => MetaProgression.GetShiftTierHpMult(_stats != null ? _stats.ShiftTier : 1);
        public float ShiftTierHordeMult => MetaProgression.GetShiftTierHordeMult(_stats != null ? _stats.ShiftTier : 1);
        public float ShiftTierSpeedMult => MetaProgression.GetShiftTierSpeedMult(_stats != null ? _stats.ShiftTier : 1);
        public float ShiftTierMastermindIntervalMult => MetaProgression.GetShiftTierMastermindIntervalMult(_stats != null ? _stats.ShiftTier : 1);

        public event Action<Vector3, int, bool> OnZombieKilled; // pos, xpValue, isBoss
        public event Action<Vector3, ZombieArchetype, int> OnEliteKilled; // pos, archetype, extraXpCoinDrops
        public event Action<Vector3, float, bool> OnDamageDealt; // hitPos, damage, isCrit
        public event Action<Vector3, float, bool, bool> OnDamageDealtTagged; // hitPos, damage, isCrit, isHighGround
        public event Action<Vector3, string> OnBossCrateDropped;
        public event Action<int, string, string> OnStageBossSpawned; // stageIndex, bossName, tagline
        public event Action<Vector3, string, int> OnStageBossDefeated; // pos, bossName, stageIndex
        public event Action<Vector3> OnMastermindKilled;
        public event Action<Vector3, float> OnNyxCritPulse; // pos, radius
        public event Action<Vector3, Vector3> OnChefBuckCleaverSpark; // hitPos, impactDir
        public event Action<string> OnAnnouncement;
        public event Action<Vector3> OnFloor2Splat;
        public event Action<int, int> OnDoorBreached; // doorsBreached, totalDoors

        private MallGenerator _mall;
        private MallNavGrid _navGrid;
        private PlayerController _player;
        private CoopPartnerController _coopPartner;
        private RunStats _stats;

        public void SetCoopPartner(CoopPartnerController partner)
        {
            _coopPartner = partner;
        }

        private bool IsCoopActive => _coopPartner != null && _coopPartner.IsActive;

        private Vector3 GetNearestLivingPlayerPos(Vector3 fromPos)
        {
            bool p1Alive = _player != null && !_player.IsDowned;
            bool p2Alive = IsCoopActive && !_coopPartner.IsDowned;
            if (p1Alive && !p2Alive) return _player.transform.position;
            if (!p1Alive && p2Alive) return _coopPartner.transform.position;
            if (!p1Alive && !p2Alive) return _player != null ? _player.transform.position : Vector3.zero;

            Vector3 p1 = _player.transform.position;
            Vector3 p2 = _coopPartner.transform.position;
            float d1Sq = (p1.x - fromPos.x) * (p1.x - fromPos.x) + (p1.z - fromPos.z) * (p1.z - fromPos.z)
                + Mathf.Abs(p1.y - fromPos.y) * Mathf.Abs(p1.y - fromPos.y) * 9f;
            float d2Sq = (p2.x - fromPos.x) * (p2.x - fromPos.x) + (p2.z - fromPos.z) * (p2.z - fromPos.z)
                + Mathf.Abs(p2.y - fromPos.y) * Mathf.Abs(p2.y - fromPos.y) * 9f;
            return d2Sq < d1Sq ? p2 : p1;
        }

        // GPU Instancing buffers (1023 max per draw batch in Unity; flushed automatically for 1200+ horde!)
        private Mesh _cubeMesh;
        private Mesh _splatMesh;
        private Mesh _zombieMesh;
        private Mesh _bossZombieMesh;
        private Mesh _mastermindMesh;
        private Mesh _auraRingMesh;
        private Mesh _bevelChunkyMesh;
        private Mesh _bevelHeadMesh;
        private Mesh _bevelTightMesh;
        private Mesh _organicTorsoMesh;
        private Mesh _organicCapsuleMesh;
        private Mesh _organicHeadMesh;
        private Mesh _organicBootMesh;
        private Mesh _organicCylMesh;
        private Material _instancedMat;
        private Material _bloodDecalMat;
        private Material _mastermindAuraMat;
        private readonly Matrix4x4[] _bodyMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _bodyColors = new Vector4[1023];
        private readonly Matrix4x4[] _headMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _headColors = new Vector4[1023];
        private readonly Matrix4x4[] _tightMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _tightColors = new Vector4[1023];
        private readonly Matrix4x4[] _torsoMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _torsoColors = new Vector4[1023];
        private readonly Matrix4x4[] _capsuleMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _capsuleColors = new Vector4[1023];
        private readonly Matrix4x4[] _orgHeadMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _orgHeadColors = new Vector4[1023];
        private readonly Matrix4x4[] _bootMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _bootColors = new Vector4[1023];
        private readonly Matrix4x4[] _cylMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _cylColors = new Vector4[1023];
        private readonly Matrix4x4[] _bossMatrices = new Matrix4x4[256];
        private readonly Vector4[] _bossColors = new Vector4[256];
        private readonly Matrix4x4[] _mastermindMatrices = new Matrix4x4[32];
        private readonly Vector4[] _mastermindColors = new Vector4[32];
        private int _chunkyCount;
        private int _headCount;
        private int _tightCount;
        private int _torsoCount;
        private int _capsuleCount;
        private int _orgHeadCount;
        private int _bootCount;
        private int _cylCount;
        private MaterialPropertyBlock _bodyMpb;
        private MaterialPropertyBlock _headMpb;
        private MaterialPropertyBlock _tightMpb;
        private MaterialPropertyBlock _torsoMpb;
        private MaterialPropertyBlock _capsuleMpb;
        private MaterialPropertyBlock _orgHeadMpb;
        private MaterialPropertyBlock _bootMpb;
        private MaterialPropertyBlock _cylMpb;
        private MaterialPropertyBlock _bossMpb;
        private MaterialPropertyBlock _mastermindMpb;

        // Pooled 2F splat pancake puddles rendered via Graphics.RenderMeshInstanced
        private readonly SplatDecal[] _splats = new SplatDecal[MaxSplats];
        private readonly Matrix4x4[] _splatMatrices = new Matrix4x4[MaxSplats];
        private readonly Vector4[] _splatColors = new Vector4[MaxSplats];
        private MaterialPropertyBlock _splatMpb;
        private int _splatWriteCursor;

        // Pooled dynamic directional blood droplets, organic multi-lobe oozing puddles & bloody footprints (spec 020)
        private readonly BloodParticle[] _bloodParticles = new BloodParticle[MaxBloodParticles];
        private readonly Matrix4x4[] _bloodPartMatrices = new Matrix4x4[MaxBloodParticles];
        private readonly Vector4[] _bloodPartColors = new Vector4[MaxBloodParticles];
        private MaterialPropertyBlock _bloodPartMpb;

        private readonly BloodDecal[] _bloodDecals = new BloodDecal[MaxBloodDecals];
        private readonly Matrix4x4[] _bloodDecalMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _bloodDecalColors = new Vector4[1023];
        private MaterialPropertyBlock _bloodDecalMpb;
        private int _bloodDecalCursor;
        private int _totalBloodDecalsSpawned;

        private readonly BloodFootprint[] _bloodFootprints = new BloodFootprint[MaxBloodFootprints];
        private readonly Matrix4x4[] _footprintMatrices = new Matrix4x4[MaxBloodFootprints];
        private readonly Vector4[] _footprintColors = new Vector4[MaxBloodFootprints];
        private MaterialPropertyBlock _footprintMpb;
        private int _footprintCursor;

        // Pooled Stage Boss shockwave rings, crimson-gold telegraph danger rings & explosive gift-box blasts (spec 021 + 029)
        private readonly BossHazardEffect[] _bossHazards = new BossHazardEffect[MaxBossHazards];
        private readonly BossTelegraphRing[] _bossTelegraphs = new BossTelegraphRing[MaxBossTelegraphs];
        private readonly Matrix4x4[] _hazardCubeMatrices = new Matrix4x4[MaxBossHazards * 2];
        private readonly Vector4[] _hazardCubeColors = new Vector4[MaxBossHazards * 2];
        private MaterialPropertyBlock _hazardMpb;
        private MaterialPropertyBlock _telegraphOuterMpb;
        private MaterialPropertyBlock _telegraphInnerMpb;

        // Pooled flying tumbling zombie accessories on kill (caps, crooked ties, sunglasses, shopping bags — spec 029!)
        private readonly FlyingAccessory[] _flyingAccessories = new FlyingAccessory[MaxFlyingAccessories];
        private readonly Matrix4x4[] _accMatrices = new Matrix4x4[MaxFlyingAccessories * 4];
        private readonly Vector4[] _accColors = new Vector4[MaxFlyingAccessories * 4];
        private MaterialPropertyBlock _accMpb;
        private int _accessoryWriteCursor;

        // Spec 031 pooled Sizzling Fryer Grease Pools (max 8), Rolling/Decoupled Shopping Carts & Ricochet/Shatter/Steam VFX
        private readonly GreasePoolHazard[] _greasePools = new GreasePoolHazard[MaxGreasePools];
        private readonly RollingCartHazard[] _rollingCarts = new RollingCartHazard[MaxRollingCarts];
        private readonly EliteSparkParticle[] _eliteSparks = new EliteSparkParticle[MaxEliteSparks];
        private readonly Matrix4x4[] _greaseMatrices = new Matrix4x4[MaxGreasePools * 4];
        private readonly Vector4[] _greaseColors = new Vector4[MaxGreasePools * 4];
        private readonly Matrix4x4[] _sparkMatrices = new Matrix4x4[MaxEliteSparks];
        private readonly Vector4[] _sparkColors = new Vector4[MaxEliteSparks];
        private MaterialPropertyBlock _greaseMpb;
        private MaterialPropertyBlock _sparkMpb;
        private int _greaseWriteCursor;
        private int _cartWriteCursor;
        private int _sparkWriteCursor;

        // Player bloody boot tracking
        private int _playerBloodySteps;
        private Vector3 _playerLastFootPos;
        private float _playerStepAccum;
        private sbyte _playerFootSide = 1;
        private bool _playerFootInit;

        // Mastermind active aura tracking
        private readonly List<Vector3> _mastermindPositions = new List<Vector3>(16);

        // Spatial Hash Grid for O(1) neighbor separation & projectile hit queries
        private const float CellSize = 3.2f;
        private readonly Dictionary<long, List<int>> _spatialGrid = new Dictionary<long, List<int>>(512);
        private readonly Stack<List<int>> _listPool = new Stack<List<int>>(512);
        private readonly List<BangingZombie> _bangingHorde = new List<BangingZombie>(128);

        private float _spawnAccum;
        private float _flowRefreshTimer;
        private float _bossTimer = 45f;
        private float _swarmTimer = 60f;
        private float _breachSurgeTimer = 18f;
        private float _doorHintCooldown;
        private int _bossCycle;
        private bool _overtimeTriggered;
        private int _overtimeMastermindsSpawned;
        private float _nextMastermindTimer;
        private readonly float[] _lastRamTimes = new float[MaxZombies];

        public void Initialize(MallGenerator mall, PlayerController player, RunStats stats, RomeroZombieConfig romeroCfg = null, PacingConfig pacingCfg = null, StageBiomeConfig biomeConfig = null)
        {
            _mall = mall;
            _player = player;
            _stats = stats;
            var db = GameDatabase.EnsureLoaded();
            RomeroCfg = romeroCfg ?? db.RomeroZombies ?? new RomeroZombieConfig();
            PacingCfg = pacingCfg ?? db.Pacing ?? new PacingConfig();
            ActiveBiome = biomeConfig ?? (mall != null && mall.ActiveBiome != null ? mall.ActiveBiome : db.GetStageBiome(stats != null ? stats.CurrentStageIndex : 1));
            float navCell = (mall != null && mall.ScaleConfig != null) ? mall.ScaleConfig.navGridCellSize : 4.5f;
            _navGrid = new MallNavGrid(mall, navCell);
            _navGrid.RebuildFlowField(player != null ? player.transform.position : Vector3.zero);

            for (int i = 0; i < MaxZombies; i++)
            {
                Zombies[i].Alive = false;
                Zombies[i].IsStageBoss = false;
                Zombies[i].Archetype = ZombieArchetype.Normal;
                Zombies[i].CartIntact = false;
                Zombies[i].ShieldIntact = false;
                Zombies[i].TelegraphTimer = 0f;
                _lastRamTimes[i] = -10f;
            }
            for (int i = 0; i < MaxSplats; i++) _splats[i].Active = false;
            for (int i = 0; i < MaxBloodParticles; i++) _bloodParticles[i].Active = false;
            for (int i = 0; i < MaxBloodDecals; i++) _bloodDecals[i].Active = false;
            for (int i = 0; i < MaxBloodFootprints; i++) _bloodFootprints[i].Active = false;
            for (int i = 0; i < MaxBossHazards; i++) _bossHazards[i].Active = false;
            for (int i = 0; i < MaxBossTelegraphs; i++) _bossTelegraphs[i].Active = false;
            for (int i = 0; i < MaxFlyingAccessories; i++) _flyingAccessories[i].Active = false;
            for (int i = 0; i < MaxGreasePools; i++) _greasePools[i].Active = false;
            for (int i = 0; i < MaxRollingCarts; i++) _rollingCarts[i].Active = false;
            for (int i = 0; i < MaxEliteSparks; i++) _eliteSparks[i].Active = false;
            _splatWriteCursor = 0;
            _bloodDecalCursor = 0;
            _footprintCursor = 0;
            _accessoryWriteCursor = 0;
            _greaseWriteCursor = 0;
            _cartWriteCursor = 0;
            _sparkWriteCursor = 0;
            _totalBloodDecalsSpawned = 0;
            _playerBloodySteps = 0;
            _playerStepAccum = 0f;
            _playerFootInit = false;
            AliveCount = 0;
            ActiveBossIndex = -1;
            ActiveStageBossIndex = -1;
            ActiveMastermindCount = 0;
            BuffedZombieCount = 0;
            ActiveFlyingAccessoriesCount = 0;
            ActiveBossTelegraphsCount = 0;
            ActiveGreasePoolsCount = 0;
            ActiveRollingCartsCount = 0;
            DoorsBreached = 0;
            NearestClosedDoorIndex = -1;
            _spawnAccum = 0f;
            _bossTimer = 42f;
            _swarmTimer = 55f;
            _breachSurgeTimer = 18f;
            _doorHintCooldown = 0f;
            _bossCycle = 0;
            _overtimeTriggered = false;
            _overtimeMastermindsSpawned = 0;
            _nextMastermindTimer = 45f;

            EnsureRenderResources();
            PopulateBangingGlassHordes();

            // Immediate starter pack so shambling crowds surround you quickly!
            SpawnWaveBurst(Mathf.RoundToInt(34f * RomeroCfg.hordeCapMultiplier), false);

            // Spec 024: Actively populate widened 2nd floor (24-30 Romero zombies shambling across 2F at stage start!)
            SeedFloor2StarterPack(UnityEngine.Random.Range(24, 31));
        }

        public int CountFloor2Zombies()
        {
            float thresholdY = (_mall != null ? _mall.Floor2Y : 14.5f) - 2.0f;
            int count = 0;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (Zombies[i].Alive && Zombies[i].Position.y >= thresholdY)
                    count++;
            }
            return count;
        }

        public bool ShouldDropXpCoin(bool isBossOrMastermind)
        {
            if (isBossOrMastermind) return true;
            float elapsed = _stats != null ? _stats.ElapsedTime : 0f;
            float chance = PacingCfg != null ? PacingCfg.ComputeXpDropChance(elapsed, AliveCount) : 0.85f;
            return UnityEngine.Random.value < chance;
        }

        public void SyncToElapsedTime(float elapsedSec)
        {
            if (_stats != null) _stats.ElapsedTime = Mathf.Max(0f, elapsedSec);
            if (PacingCfg != null && elapsedSec >= PacingCfg.targetRunDurationSec)
            {
                if (!_overtimeTriggered)
                {
                    _overtimeTriggered = true;
                    _overtimeMastermindsSpawned = 0;
                    SpawnMastermind();
                    _nextMastermindTimer = GetNextMastermindInterval();
                }
            }
            else
            {
                _overtimeTriggered = false;
            }
        }

        public PacingDebugState DebugGetPacingState()
        {
            float elapsed = _stats != null ? _stats.ElapsedTime : 0f;
            var pc = PacingCfg ?? new PacingConfig();
            return new PacingDebugState
            {
                ElapsedSec = elapsed,
                Overtime = elapsed >= pc.targetRunDurationSec,
                XpDropChance = pc.ComputeXpDropChance(elapsed, AliveCount),
                SpeedMult = pc.ComputeSpeedMult(elapsed) * StageSpeedMult * ShiftTierSpeedMult,
                HpMult = pc.ComputeHpMult(elapsed) * StageHpMult * ShiftTierHpMult,
                MastermindCount = ActiveMastermindCount,
                BuffedZombieCount = BuffedZombieCount
            };
        }

        private float GetNextMastermindInterval()
        {
            var intervals = (PacingCfg != null && PacingCfg.overtimeSpawnIntervals != null && PacingCfg.overtimeSpawnIntervals.Length > 0)
                ? PacingCfg.overtimeSpawnIntervals
                : new float[] { 45f, 35f, 25f, 18f };
            int idx = Mathf.Clamp(_overtimeMastermindsSpawned - 1, 0, intervals.Length - 1);
            return Mathf.Max(8f, intervals[idx] * ShiftTierMastermindIntervalMult);
        }

        private float RollRomeroSpeed(ZombieKind kind)
        {
            var cfg = RomeroCfg ?? new RomeroZombieConfig();
            switch (kind)
            {
                case ZombieKind.Shambler:
                    return UnityEngine.Random.Range(cfg.shamblerSpeedMin, cfg.shamblerSpeedMax);
                case ZombieKind.Jogger: // Romero Lurcher (formerly Sprinter — NO fast sprinters!)
                    return UnityEngine.Random.Range(cfg.lurcherSpeedMin, cfg.lurcherSpeedMax);
                case ZombieKind.MallCop: // Heavy / Brute
                    return UnityEngine.Random.Range(cfg.bruteSpeedMin, cfg.bruteSpeedMax);
                case ZombieKind.AnkleBiter: // Small
                    return UnityEngine.Random.Range(cfg.smallSpeedMin, cfg.smallSpeedMax);
                case ZombieKind.BossBigChomp:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.45f);
                case ZombieKind.BossManagerKaren:
                    return cfg.minibossSpeedMax;
                case ZombieKind.BossJanitorJuggernaut:
                    return cfg.minibossSpeedMin;
                case ZombieKind.Mastermind:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.65f);
                case ZombieKind.StageBossMallManager:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.72f);
                case ZombieKind.StageBossMegaSanta:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.58f);
                case ZombieKind.StageBossMaintenanceColossus:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.46f);
                case ZombieKind.StageBossShiftWarden:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.85f);
                default:
                    return UnityEngine.Random.Range(cfg.shamblerSpeedMin, cfg.shamblerSpeedMax);
            }
        }

        private float RollFlankAngle()
        {
            float maxA = PacingCfg != null ? PacingCfg.flankAngleMaxRad : 0.85f;
            return UnityEngine.Random.Range(-maxA, maxA);
        }

        public ZombieSpeedsDebugState DebugGetZombieSpeeds(int maxSamples = 24)
        {
            var samples = new List<float>(Mathf.Max(1, maxSamples));
            float minS = float.MaxValue;
            float maxS = 0f;
            float sumS = 0f;
            int active = 0;
            float paceSpeedMult = (PacingCfg != null && _stats != null ? PacingCfg.ComputeSpeedMult(_stats.ElapsedTime) : 1f) * StageSpeedMult;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                float spd = Zombies[i].Speed * paceSpeedMult * (Zombies[i].IsMastermindBuffed ? (1f + (PacingCfg != null ? PacingCfg.mastermindAuraSpeedBonus : 0.45f)) : 1f);
                active++;
                sumS += spd;
                if (spd < minS) minS = spd;
                if (spd > maxS) maxS = spd;
                if (samples.Count < maxSamples) samples.Add(spd);
            }

            return new ZombieSpeedsDebugState
            {
                SampleSpeeds = samples.ToArray(),
                MinActiveSpeed = active > 0 ? minS : 0f,
                MaxActiveSpeed = active > 0 ? maxS : 0f,
                AvgActiveSpeed = active > 0 ? sumS / active : 0f,
                ActiveCount = active,
                Config = RomeroCfg
            };
        }

        public BloodDecalsDebugState DebugGetBloodDecals(int maxSamples = 24)
        {
            var samples = new List<Vector3>(Mathf.Max(1, maxSamples));
            int active = 0;
            int spreading = 0;
            int footprints = 0;
            float maxRad = 0f;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                active++;
                if (_bloodDecals[i].IsSpreading) spreading++;
                float r = Mathf.Max(_bloodDecals[i].Radius, _bloodDecals[i].TargetRadius);
                if (r > maxRad) maxRad = r;
                if (samples.Count < maxSamples) samples.Add(_bloodDecals[i].Position);
            }
            for (int i = 0; i < MaxBloodFootprints; i++)
            {
                if (_bloodFootprints[i].Active) footprints++;
            }
            return new BloodDecalsDebugState
            {
                ActiveCount = active,
                TotalSpawned = _totalBloodDecalsSpawned,
                MaxPoolSize = MaxBloodDecals,
                Persistent = true,
                MaxRadius = maxRad,
                SpreadingCount = spreading,
                FootprintCount = footprints,
                SamplePositions = samples.ToArray()
            };
        }

        private void PopulateBangingGlassHordes()
        {
            _bangingHorde.Clear();
            if (_mall == null || _mall.GlassDoors == null) return;

            // Dead Rising Entrance Plaza crowd pressing across the ENTIRE 24u-wide commercial glass bank!
            const int perDoor = 26;
            const int cols = 9;
            for (int d = 0; d < _mall.GlassDoors.Count; d++)
            {
                var door = _mall.GlassDoors[d];
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);

                for (int k = 0; k < perDoor; k++)
                {
                    int row = k / cols;
                    int col = k % cols;
                    float frac = (col / (float)(cols - 1)) * 2f - 1f; // -1..+1 across full 24u width
                    float lateral = frac * (door.DoorWidth * 0.45f) + UnityEngine.Random.Range(-0.55f, 0.55f);
                    lateral = Mathf.Clamp(lateral, -door.DoorWidth * 0.47f, door.DoorWidth * 0.47f);
                    float distOut = 1.15f + row * 1.35f + UnityEngine.Random.Range(-0.20f, 0.35f);

                    float r = UnityEngine.Random.value;
                    ZombieKind kind = r < 0.22f ? ZombieKind.MallCop : (r < 0.56f ? ZombieKind.Jogger : ZombieKind.Shambler);
                    Color cloth = kind == ZombieKind.MallCop
                        ? new Color(0.18f, 0.26f, 0.44f)
                        : (kind == ZombieKind.Jogger ? new Color(0.56f, 0.22f, 0.28f) : PickRetroMallCloth());
                    float scale = kind == ZombieKind.MallCop ? 1.28f : (kind == ZombieKind.Jogger ? 0.94f : 1.0f);

                    _bangingHorde.Add(new BangingZombie
                    {
                        DoorIndex = d,
                        BasePos = door.DoorCenter + outward * distOut + tangent * lateral,
                        Scale = scale,
                        Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                        Speed = UnityEngine.Random.Range(2.2f, 3.4f),
                        BodyColor = cloth,
                        Kind = kind
                    });
                }
            }
        }

        private static bool IsZombiePropMeshName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("axe") || n.Contains("blade") || n.Contains("sword") ||
                   n.Contains("shield") || n.Contains("arrow") || n.Contains("crossbow") ||
                   n.Contains("quiver") || n.Contains("staff") || n.Contains("weapon");
        }

        private static Mesh ExtractNormalizedCC0ZombieMesh(string resourcePath, float targetHeight)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;

            var tempRoot = UnityEngine.Object.Instantiate(prefab);
            tempRoot.transform.position = Vector3.zero;
            tempRoot.transform.rotation = Quaternion.identity;
            tempRoot.transform.localScale = Vector3.one;

            var combines = new List<CombineInstance>();
            var bakedTempMeshes = new List<Mesh>();

            var skinned = tempRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                var smr = skinned[i];
                if (smr == null || smr.sharedMesh == null) continue;
                if (IsZombiePropMeshName(smr.gameObject.name)) continue;

                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                bakedTempMeshes.Add(baked);

                Matrix4x4 mtx = tempRoot.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                int subCount = Mathf.Max(1, baked.subMeshCount);
                for (int s = 0; s < subCount; s++)
                {
                    combines.Add(new CombineInstance { mesh = baked, subMeshIndex = s, transform = mtx });
                }
            }

            if (combines.Count == 0)
            {
                var filters = tempRoot.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    var mf = filters[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (IsZombiePropMeshName(mf.gameObject.name)) continue;

                    Matrix4x4 mtx = tempRoot.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    int subCount = Mathf.Max(1, mf.sharedMesh.subMeshCount);
                    for (int s = 0; s < subCount; s++)
                    {
                        combines.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = mtx });
                    }
                }
            }

            UnityEngine.Object.Destroy(tempRoot);

            if (combines.Count == 0)
            {
                for (int i = 0; i < bakedTempMeshes.Count; i++) UnityEngine.Object.Destroy(bakedTempMeshes[i]);
                return null;
            }

            var combined = new Mesh { name = $"CC0_{prefab.name}_Instanced" };
            combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            combined.CombineMeshes(combines.ToArray(), mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);

            for (int i = 0; i < bakedTempMeshes.Count; i++) UnityEngine.Object.Destroy(bakedTempMeshes[i]);

            combined.RecalculateBounds();
            Bounds b = combined.bounds;
            if (b.size.y > 0.05f)
            {
                float scale = targetHeight / b.size.y;
                var verts = combined.vertices;
                Vector3 centerXZ = new Vector3(b.center.x, b.min.y, b.center.z);
                for (int v = 0; v < verts.Length; v++)
                {
                    verts[v] = (verts[v] - centerXZ) * scale;
                }
                combined.vertices = verts;
                combined.RecalculateBounds();
                if (combined.normals == null || combined.normals.Length != verts.Length)
                    combined.RecalculateNormals();
            }

            return combined;
        }

        /// <summary>
        /// Smooth non-voxel sculpted Romero zombie mesh (capsules + spheres combined for single-draw GPU instancing)
        /// used as fallback if the KayKit CC0 FBX prefabs have not been imported yet.
        /// </summary>
        private static Mesh BuildSmoothZombieFallbackMesh(bool isBoss)
        {
            var tmpCap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Mesh capMesh = tmpCap.GetComponent<MeshFilter>().sharedMesh;
            var tmpSph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh sphMesh = tmpSph.GetComponent<MeshFilter>().sharedMesh;

            float w = isBoss ? 1.16f : 1.0f;
            var parts = new List<CombineInstance>
            {
                // Legs
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(-0.17f * w, 0.34f, 0f), Quaternion.identity, new Vector3(0.22f * w, 0.34f, 0.22f * w)) },
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(0.17f * w, 0.34f, 0f), Quaternion.identity, new Vector3(0.22f * w, 0.34f, 0.22f * w)) },
                // Hunched Torso
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(0f, 0.96f, 0.04f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.68f * w, 0.54f, 0.44f * w)) },
                // Rounded Skull/Head
                new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0f, 1.62f, 0.12f), Quaternion.identity, new Vector3(0.56f, 0.58f, 0.54f)) },
                // Outstretched Romero Shambling Arms
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(-0.40f * w, 1.14f, 0.36f), Quaternion.Euler(78f, -6f, 0f), new Vector3(0.18f * w, 0.36f, 0.18f * w)) },
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(0.40f * w, 1.14f, 0.36f), Quaternion.Euler(78f, 6f, 0f), new Vector3(0.18f * w, 0.36f, 0.18f * w)) }
            };

            if (isBoss)
            {
                // Heavy armored pauldrons for boss silhouette
                parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(-0.48f, 1.32f, 0.04f), Quaternion.identity, new Vector3(0.38f, 0.32f, 0.38f)) });
                parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0.48f, 1.32f, 0.04f), Quaternion.identity, new Vector3(0.38f, 0.32f, 0.38f)) });
            }

            var mesh = new Mesh { name = isBoss ? "SmoothBossZombieFallback" : "SmoothZombieFallback" };
            mesh.CombineMeshes(parts.ToArray(), mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            UnityEngine.Object.Destroy(tmpCap);
            UnityEngine.Object.Destroy(tmpSph);
            return mesh;
        }

        private static Mesh BuildMastermindMesh(Mesh baseBossMesh)
        {
            var tmpSph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh sphMesh = tmpSph.GetComponent<MeshFilter>().sharedMesh;
            var tmpCube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Mesh cubeMesh = tmpCube.GetComponent<MeshFilter>().sharedMesh;

            var parts = new List<CombineInstance>();
            if (baseBossMesh != null)
            {
                parts.Add(new CombineInstance { mesh = baseBossMesh, transform = Matrix4x4.identity });
            }
            // Oversized pulsating exposed brain dome + jagged psychic crown spikes + towering horned collar!
            parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0f, 2.04f, 0.04f), Quaternion.identity, new Vector3(0.76f, 0.62f, 0.72f)) });
            parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(-0.20f, 2.12f, 0.02f), Quaternion.identity, new Vector3(0.46f, 0.44f, 0.56f)) });
            parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0.20f, 2.12f, 0.02f), Quaternion.identity, new Vector3(0.46f, 0.44f, 0.56f)) });
            // 5 jagged crown spires ringing the cranium
            for (int c = 0; c < 5; c++)
            {
                float a = (c / 5f) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * 0.36f, 2.38f, Mathf.Sin(a) * 0.36f);
                Quaternion r = Quaternion.Euler(Mathf.Sin(a) * 18f, -a * Mathf.Rad2Deg, -Mathf.Cos(a) * 18f);
                parts.Add(new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(p, r, new Vector3(0.11f, 0.52f, 0.11f)) });
            }
            // Floating psychic collar horns behind shoulders
            parts.Add(new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(-0.62f, 1.72f, -0.14f), Quaternion.Euler(-12f, 0f, 26f), new Vector3(0.18f, 0.78f, 0.18f)) });
            parts.Add(new CombineInstance { mesh = cubeMesh, transform = Matrix4x4.TRS(new Vector3(0.62f, 1.72f, -0.14f), Quaternion.Euler(-12f, 0f, -26f), new Vector3(0.18f, 0.78f, 0.18f)) });

            var mesh = new Mesh { name = "MastermindOverlordMesh" };
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(parts.ToArray(), mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            UnityEngine.Object.Destroy(tmpSph);
            UnityEngine.Object.Destroy(tmpCube);
            return mesh;
        }

        private static Mesh BuildAuraRingMesh(int segments = 48, float innerRatio = 0.935f)
        {
            var verts = new Vector3[segments * 2];
            var norms = new Vector3[segments * 2];
            var tris = new int[segments * 6];

            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                float ca = Mathf.Cos(a);
                float sa = Mathf.Sin(a);
                verts[i * 2] = new Vector3(ca * innerRatio, 0f, sa * innerRatio);
                verts[i * 2 + 1] = new Vector3(ca, 0f, sa);
                norms[i * 2] = Vector3.up;
                norms[i * 2 + 1] = Vector3.up;

                int next = (i + 1) % segments;
                int t = i * 6;
                tris[t] = i * 2;
                tris[t + 1] = next * 2 + 1;
                tris[t + 2] = i * 2 + 1;
                tris[t + 3] = i * 2;
                tris[t + 4] = next * 2;
                tris[t + 5] = next * 2 + 1;
            }

            var mesh = new Mesh { name = "MastermindAuraRingMesh" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void EnsureRenderResources()
        {
            if (_cubeMesh != null && _organicTorsoMesh != null && _organicCapsuleMesh != null && _organicHeadMesh != null && _instancedMat != null) return;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            var tmpCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _splatMesh = tmpCyl.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmpCyl);

            // Chunky beveled + smooth sculpted organic revolved meshes (Spec 024 + Spec 026)
            _bevelChunkyMesh = ProceduralBevelMesh.GetMesh(BevelStyle.Chunky);
            _bevelHeadMesh = ProceduralBevelMesh.GetMesh(BevelStyle.Head);
            _bevelTightMesh = ProceduralBevelMesh.GetMesh(BevelStyle.Tight);
            _organicTorsoMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Torso);
            _organicCapsuleMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Capsule);
            _organicHeadMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Head);
            _organicBootMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Boot);
            _organicCylMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Cylinder);

            // Preserve CC0 zombie presence tracking while rendering smooth sculpted organic rigs
            _zombieMesh = ExtractNormalizedCC0ZombieMesh("Models/Zombies/ZombieSmooth", 1.88f);
            _bossZombieMesh = ExtractNormalizedCC0ZombieMesh("Models/Zombies/Zombie", 2.04f);
            IsUsingCC0ZombieModels = _zombieMesh != null || _bossZombieMesh != null;

            if (_zombieMesh == null) _zombieMesh = _organicTorsoMesh;
            if (_bossZombieMesh == null) _bossZombieMesh = _organicTorsoMesh;
            _mastermindMesh = _organicHeadMesh;
            _auraRingMesh = BuildAuraRingMesh();

            var shader = Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _instancedMat = new Material(shader);
            _instancedMat.enableInstancing = true;
            if (_instancedMat.HasProperty("_CavityAO")) _instancedMat.SetFloat("_CavityAO", 0.24f);
            if (_instancedMat.HasProperty("_BevelSheen")) _instancedMat.SetFloat("_BevelSheen", 0.22f);

            // Glossy wet-specular crimson blood material (catches overhead skylight sheen on matte-to-medium tiles!)
            _bloodDecalMat = new Material(shader);
            _bloodDecalMat.enableInstancing = true;
            if (_bloodDecalMat.HasProperty("_WetSpecular")) _bloodDecalMat.SetFloat("_WetSpecular", 1.32f);
            if (_bloodDecalMat.HasProperty("_BevelSheen")) _bloodDecalMat.SetFloat("_BevelSheen", 0.42f);
            if (_bloodDecalMat.HasProperty("_CavityAO")) _bloodDecalMat.SetFloat("_CavityAO", 0.06f);
            if (_bloodDecalMat.HasProperty("_RimDarken")) _bloodDecalMat.SetFloat("_RimDarken", 0.05f);
            if (_bloodDecalMat.HasProperty("_Smoothness")) _bloodDecalMat.SetFloat("_Smoothness", 0.96f);
            if (_bloodDecalMat.HasProperty("_Metallic")) _bloodDecalMat.SetFloat("_Metallic", 0.10f);

            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? shader;
            _mastermindAuraMat = new Material(unlitShader);
            Color auraCol = new Color(0.86f, 0.14f, 0.94f, 0.85f);
            _mastermindAuraMat.color = auraCol;
            if (_mastermindAuraMat.HasProperty("_BaseColor")) _mastermindAuraMat.SetColor("_BaseColor", auraCol);

            _bodyMpb = new MaterialPropertyBlock();
            _headMpb = new MaterialPropertyBlock();
            _tightMpb = new MaterialPropertyBlock();
            _torsoMpb = new MaterialPropertyBlock();
            _capsuleMpb = new MaterialPropertyBlock();
            _orgHeadMpb = new MaterialPropertyBlock();
            _bootMpb = new MaterialPropertyBlock();
            _cylMpb = new MaterialPropertyBlock();
            _bossMpb = new MaterialPropertyBlock();
            _mastermindMpb = new MaterialPropertyBlock();
            _splatMpb = new MaterialPropertyBlock();
            _bloodPartMpb = new MaterialPropertyBlock();
            _bloodDecalMpb = new MaterialPropertyBlock();
            _footprintMpb = new MaterialPropertyBlock();
            _hazardMpb = new MaterialPropertyBlock();
            _telegraphOuterMpb = new MaterialPropertyBlock();
            _telegraphInnerMpb = new MaterialPropertyBlock();
            _accMpb = new MaterialPropertyBlock();
            _greaseMpb = new MaterialPropertyBlock();
            _sparkMpb = new MaterialPropertyBlock();
        }

        /// <summary>
        /// Ambient live-mall roaming while the survivor is preparing inside the physically attached Control Room.
        /// Zombies shamble visibly around the live mall outside the closed PATROL door without hurting the player or advancing pacing!
        /// </summary>
        public void TickAmbientInLobby(float dt)
        {
            if (_mall == null || _player == null) return;
            RebuildSpatialHash();
            float safeDt = Mathf.Min(dt, 0.05f);
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];
                z.WobblePhase += safeDt * z.Speed * 1.45f;
                z.FlankPhase += safeDt * 0.45f;
                float ang = z.FlankAngle + Mathf.Sin(z.FlankPhase) * 0.85f;
                Vector2 wander = new Vector2(Mathf.Sin(ang), Mathf.Cos(ang));
                Vector2 sep = ComputeSeparation(i, z.Position.x, z.Position.z, z.Radius);
                z.Position.x += (wander.x * z.Speed * 0.45f + sep.x * 0.5f) * safeDt;
                z.Position.z += (wander.y * z.Speed * 0.45f + sep.y * 0.5f) * safeDt;
                Vector2 res = _mall.ResolveWallsXZ(z.Position.x, z.Position.z, z.Radius, z.Position.y);
                z.Position.x = res.x;
                z.Position.z = res.y;
                z.Position.y = _mall.SampleFloorHeight(z.Position.x, z.Position.z, out _, z.Position.y);
            }
            RenderInstancedHorde();
        }

        public void Tick(float dt, bool interactConsumed = false)
        {
            if (_player == null || _stats == null) return;

            UpdateGlassDoorsAndBreaches(dt, interactConsumed);

            // Refresh BFS Flow-Field ~5 times per second so zombies pour around corners & into store doors!
            _flowRefreshTimer -= dt;
            if (_flowRefreshTimer <= 0f)
            {
                _flowRefreshTimer = 0.22f;
                Vector3 flowTarget = (_player.IsDowned && IsCoopActive && !_coopPartner.IsDowned)
                    ? _coopPartner.transform.position
                    : _player.transform.position;
                _navGrid.RebuildFlowField(flowTarget);
            }

            // 10-MINUTE QUANTITY-FIRST PACING CURVE (steep horde cap & spawn rate ramp, moderate HP, steady speed ramp!)
            // 2P Co-op scales +35% spawn rate & +25% horde cap cleanly (Solo = 1.0x untouched!)
            float elapsed = _stats.ElapsedTime;
            float mins = elapsed / 60f;
            float t10 = Mathf.Clamp01(elapsed / (PacingCfg != null ? PacingCfg.targetRunDurationSec : 600f));
            float coopCapMult = IsCoopActive ? 1.25f : 1.0f;
            float coopRateMult = IsCoopActive ? 1.35f : 1.0f;
            float capMult = (RomeroCfg != null ? RomeroCfg.hordeCapMultiplier : 1.25f) * ShiftTierHordeMult * coopCapMult;
            float rateMult = (RomeroCfg != null ? RomeroCfg.spawnRateMultiplier : 1.25f) * ShiftTierHordeMult * coopRateMult;
            float breachRateMult = 1f + DoorsBreached * 0.45f;
            int breachCapBonus = Mathf.RoundToInt(DoorsBreached * 95f * capMult);

            // Steep quantity ramp: ~55 at 0:00 -> ~270 at 3:00 -> ~560 at 6:00 -> ~980 at 10:00!
            int baseCap = Mathf.RoundToInt((46f + t10 * 520f + t10 * t10 * 320f + Mathf.Max(0f, mins - 10f) * 60f) * capMult);
            int targetCap = Mathf.Min(MaxZombies - 20, baseCap + breachCapBonus);
            float spawnRate = (5.8f + t10 * 24f + t10 * t10 * 26f + Mathf.Max(0f, mins - 10f) * 5f) * rateMult * breachRateMult;
            if (AliveCount < targetCap)
            {
                _spawnAccum += spawnRate * dt;
                while (_spawnAccum >= 1f && AliveCount < targetCap)
                {
                    _spawnAccum -= 1f;
                    SpawnSingleRegular(mins);
                }
            }

            // 10:00 OVERTIME — MASTERMIND OVERLORDS (immediate at 600s, then accelerating 45s -> 35s -> 25s -> 18s!)
            float targetDur = PacingCfg != null ? PacingCfg.targetRunDurationSec : 600f;
            if (elapsed >= targetDur)
            {
                if (!_overtimeTriggered)
                {
                    _overtimeTriggered = true;
                    _overtimeMastermindsSpawned = 0;
                    SpawnMastermind();
                    _nextMastermindTimer = GetNextMastermindInterval();
                }
                else
                {
                    _nextMastermindTimer -= dt;
                    if (_nextMastermindTimer <= 0f)
                    {
                        SpawnMastermind();
                        _nextMastermindTimer = GetNextMastermindInterval();
                    }
                }
            }

            // Periodic Breach Surges pouring out of every open full-width Glass Entrance from the daytime parking lot!
            if (DoorsBreached > 0)
            {
                _breachSurgeTimer -= dt;
                if (_breachSurgeTimer <= 0f)
                {
                    _breachSurgeTimer = Mathf.Max(10f, 22f - DoorsBreached * 2.5f);
                    SpawnBreachSurges(mins);
                }
            }

            // Periodic "BLACK FRIDAY RUSH!" Swarm Waves
            _swarmTimer -= dt;
            if (_swarmTimer <= 0f)
            {
                _swarmTimer = 55f;
                int burst = Mathf.Min(120, Mathf.RoundToInt((38f + mins * 18f + DoorsBreached * 12f) * capMult));
                SpawnWaveBurst(burst, true);
                OnAnnouncement?.Invoke("BLACK FRIDAY RUSH! RELENTLESS HORDE CLOSING IN!");
            }

            // Periodic Unique Miniboss Zombie Spawns!
            _bossTimer -= dt;
            if (_bossTimer <= 0f && ActiveBossIndex < 0)
            {
                _bossTimer = 52f;
                SpawnNextMiniboss(mins);
            }

            RebuildSpatialHash();
            UpdateMastermindAuras();
            UpdateZombies(dt);
            UpdateGreasePools(dt);
            UpdateRollingCarts(dt);
            UpdateEliteSparks(dt);
            UpdateBossTelegraphs(dt);
            UpdateBossHazards(dt);
            UpdatePlayerBloodyFootprints(dt);
            UpdateSplats(dt);
            UpdateBloodVfx(dt);
            UpdateFlyingAccessories(dt);
            RenderInstancedHorde();
        }

        private void UpdateGlassDoorsAndBreaches(float dt, bool interactConsumed)
        {
            if (_mall == null || _mall.GlassDoors == null || _mall.GlassDoors.Count == 0) return;

            if (_doorHintCooldown > 0f) _doorHintCooldown -= dt;
            Vector3 pPos = _player.transform.position;
            float bestPerpDist = 9.0f;
            NearestClosedDoorIndex = -1;

            float t = Time.time;
            for (int d = 0; d < _mall.GlassDoors.Count; d++)
            {
                var door = _mall.GlassDoors[d];
                if (!door.IsOpen)
                {
                    // Subtle periodic door rattle as the packed horde bangs against the 24u glass bank!
                    if (door.FrameRoot != null)
                    {
                        float bangWave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 4.4f + d * 1.7f)), 6f);
                        float rattle = bangWave * 0.08f * Mathf.Sin(t * 42f + d * 3.1f);
                        door.FrameRoot.position = door.FrameBasePos + door.InwardNormal * rattle;
                    }

                    // Allow opening from anywhere along the 24u-wide glass entrance bank!
                    Vector3 rel = pPos - door.DoorCenter;
                    Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);
                    float alongInward = rel.x * door.InwardNormal.x + rel.z * door.InwardNormal.z;
                    float lateral = Mathf.Abs(rel.x * tangent.x + rel.z * tangent.z);
                    if (Mathf.Abs(pPos.y) < 2.2f && alongInward > -2.0f && alongInward < bestPerpDist && lateral <= door.DoorWidth * 0.5f + 1.5f)
                    {
                        bestPerpDist = alongInward;
                        NearestClosedDoorIndex = d;
                    }
                }
                else if (door.StatusBeaconRenderer != null && door.StatusBeaconRenderer.sharedMaterial != null)
                {
                    // Pulsing crimson breach beacon on open mall entrances
                    float pulse = 0.70f + 0.30f * Mathf.Sin(t * 6.5f + d);
                    Color crimson = new Color(1.00f * pulse, 0.14f * pulse, 0.20f * pulse);
                    var mat = door.StatusBeaconRenderer.sharedMaterial;
                    mat.color = crimson;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", crimson);
                }
            }

            if (NearestClosedDoorIndex >= 0)
            {
                if (_doorHintCooldown <= 0f)
                {
                    _doorHintCooldown = 8.0f;
                    var nearDoor = _mall.GlassDoors[NearestClosedDoorIndex];
                    OnAnnouncement?.Invoke($"{ControlInput.GetActionGlyph("interact")} OPEN {nearDoor.DoorName} — UNLEASH HORDE (+25% XP, +15% LUCK, CRATE!)");
                }

                if (!interactConsumed && ControlInput.InteractDown)
                {
                    BreachGlassDoor(NearestClosedDoorIndex);
                }
            }
        }

        public bool BreachGlassDoor(int doorIndex)
        {
            if (_mall == null || _stats == null || !_mall.OpenGlassDoor(doorIndex)) return false;

            var door = _mall.GlassDoors[doorIndex];
            DoorsBreached++;
            _doorHintCooldown = 2.0f;

            // Rebuild flow-field immediately so zombies path cleanly from the daytime parking lot into the mall
            float navCell = (_mall.ScaleConfig != null) ? _mall.ScaleConfig.navGridCellSize : 3.6f;
            _navGrid = new MallNavGrid(_mall, navCell);
            _navGrid.RebuildFlowField(_player.transform.position);

            // Loud shatter/alarm audio + punchy screen shake
            AudioSynth.Instance?.PlayExplosion();
            AudioSynth.Instance?.PlayBossSpawn();
            _player.ScreenShake = Mathf.Min(1.1f, _player.ScreenShake + 0.50f);

            // Unleash the packed banging horde straight across the 34u threshold into the mall!
            float hpScale = ComputeCurrentHpScale();
            for (int i = 0; i < _bangingHorde.Count && AliveCount < MaxZombies - 2; i++)
            {
                if (_bangingHorde[i].DoorIndex != doorIndex) continue;
                var b = _bangingHorde[i];
                SpawnBreachZombie(b.BasePos, door.InwardNormal * 6.5f, b.Kind, b.BodyColor, hpScale);
            }

            // Escalating Risk/Reward bonuses + immediate Breach Supply Crate drop right inside the entrance
            _stats.XpGainMult += 0.25f;
            _stats.Luck += 0.15f;
            OnBossCrateDropped?.Invoke(door.InsideDropPos, $"{door.DoorName} BREACH CRATE");
            OnDoorBreached?.Invoke(DoorsBreached, _mall.GlassDoors.Count);
            OnAnnouncement?.Invoke(
                $"DOORS BREACHED {DoorsBreached}/{_mall.GlassDoors.Count}: {door.DoorName}! +25% XP, +15% LUCK & SUPPLY CRATE!");
            return true;
        }

        private float ComputeCurrentHpScale()
        {
            float elapsed = _stats != null ? _stats.ElapsedTime : 0f;
            float baseHp = PacingCfg != null ? PacingCfg.ComputeHpMult(elapsed) : (1f + (elapsed / 60f) * 0.24f);
            float coopHpMult = IsCoopActive ? 1.25f : 1.0f;
            return (baseHp + DoorsBreached * 0.08f) * StageHpMult * ShiftTierHpMult * coopHpMult;
        }

        private void SpawnBreachSurges(float mins)
        {
            if (_mall == null || _mall.GlassDoors == null) return;
            float hpScale = ComputeCurrentHpScale();
            int perOpenDoor = 6 + DoorsBreached * 2;

            for (int d = 0; d < _mall.GlassDoors.Count; d++)
            {
                var door = _mall.GlassDoors[d];
                if (!door.IsOpen) continue;
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);

                for (int k = 0; k < perOpenDoor && AliveCount < MaxZombies - 4; k++)
                {
                    // Spawn zombies out in the parking lot and shamble INWARD into the mall!
                    float lat = UnityEngine.Random.Range(-door.DoorWidth * 0.44f, door.DoorWidth * 0.44f);
                    float outDist = UnityEngine.Random.Range(4.5f, 14.0f);
                    Vector3 pos = door.DoorCenter + outward * outDist + tangent * lat;
                    if (TryRollOrganicEliteArchetype(pos, fromBreachDoor: true, out ZombieArchetype breachElite))
                    {
                        SpawnEliteAt(breachElite, new Vector3(pos.x, 0f, pos.z), door.InwardNormal * 5.2f);
                        continue;
                    }
                    float r = UnityEngine.Random.value;
                    ZombieKind kind = r < (0.20f + DoorsBreached * 0.06f)
                        ? ZombieKind.MallCop
                        : (r < (0.58f + DoorsBreached * 0.06f) ? ZombieKind.Jogger : ZombieKind.Shambler);
                    Color cloth = kind == ZombieKind.MallCop
                        ? new Color(0.18f, 0.26f, 0.44f)
                        : (kind == ZombieKind.Jogger ? new Color(0.56f, 0.22f, 0.28f) : PickRetroMallCloth());
                    SpawnBreachZombie(pos, door.InwardNormal * 5.2f, kind, cloth, hpScale);
                }
            }
        }

        private void SpawnBreachZombie(Vector3 pos, Vector3 burstVel, ZombieKind kind, Color cloth, float hpScale)
        {
            int slot = FindFreeSlot();
            if (slot < 0) return;

            var z = new ZombieUnit
            {
                Alive = true,
                Kind = kind,
                Archetype = ZombieArchetype.Normal,
                IsBoss = false,
                IsStageBoss = false,
                IsMastermind = false,
                Position = new Vector3(pos.x, 0f, pos.z),
                FacingDir = Vector3.forward,
                KnockVel = burstVel,
                WobblePhase = UnityEngine.Random.value * 6.28f,
                FlankAngle = RollFlankAngle(),
                FlankPhase = UnityEngine.Random.value * 6.28f,
                NextFootSide = (sbyte)(UnityEngine.Random.value < 0.5f ? -1 : 1),
                BodyColor = cloth
            };
            z.RailingDiver = !z.IsBoss && UnityEngine.Random.value < 0.34f;
            z.Speed = RollRomeroSpeed(kind);
            float dmgMult = StageDamageMult;

            switch (kind)
            {
                case ZombieKind.MallCop:
                    z.MaxHp = 84f * hpScale; z.Radius = 0.72f; z.Damage = 16f * dmgMult; z.Scale = 1.32f;
                    break;
                case ZombieKind.Jogger:
                    z.MaxHp = 22f * hpScale; z.Radius = 0.45f; z.Damage = 8f * dmgMult; z.Scale = 0.92f;
                    break;
                default:
                    z.MaxHp = 32f * hpScale; z.Radius = 0.52f; z.Damage = 10f * dmgMult; z.Scale = 1.0f;
                    break;
            }
            z.Hp = z.MaxHp;
            Zombies[slot] = z;
            AliveCount++;
        }

        private void SpawnWaveBurst(int count, bool fastBias)
        {
            float mins = _stats.ElapsedTime / 60f;
            for (int i = 0; i < count && AliveCount < MaxZombies - 5; i++)
            {
                SpawnSingleRegular(mins, fastBias);
            }
        }

        private static readonly Color[] RetroMallClothes =
        {
            new Color(0.52f, 0.20f, 0.24f), // Burgundy sweater
            new Color(0.26f, 0.36f, 0.50f), // Faded denim jacket
            new Color(0.34f, 0.42f, 0.28f), // Olive utility jacket
            new Color(0.66f, 0.52f, 0.22f)  // Retro mustard tee
        };

        private static Color PickRetroMallCloth()
        {
            return RetroMallClothes[UnityEngine.Random.Range(0, RetroMallClothes.Length)];
        }

        public ActiveElitesDebugCounts GetActiveElitesCounts()
        {
            int cart = 0, fryer = 0, riot = 0;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                switch (Zombies[i].Archetype)
                {
                    case ZombieArchetype.CartPusher: cart++; break;
                    case ZombieArchetype.FryerBrute: fryer++; break;
                    case ZombieArchetype.RiotCop:    riot++; break;
                }
            }
            return new ActiveElitesDebugCounts
            {
                CartPusher = cart,
                FryerBrute = fryer,
                RiotCop = riot,
                Total = cart + fryer + riot
            };
        }

        private int GetMaxActiveElitesCap()
        {
            int stage = _stats != null ? Mathf.Max(1, _stats.CurrentStageIndex) : 1;
            float elapsed = _stats != null ? _stats.ElapsedTime : 0f;
            int scaled = 6 + (stage - 1) + Mathf.FloorToInt(elapsed / 240f);
            return Mathf.Clamp(scaled, 6, 10);
        }

        private bool IsNearFoodCourtOrRotunda(Vector3 pos)
        {
            if (_mall == null) return false;
            if (_mall.IsPointInFoodCourt(pos, 10.0f, 3.0f)) return true;
            if (_mall.Rotundas != null)
            {
                for (int i = 0; i < _mall.Rotundas.Count; i++)
                {
                    var rot = _mall.Rotundas[i];
                    float dx = pos.x - rot.Center.x;
                    float dz = pos.z - rot.Center.z;
                    float r = rot.Radius + 8.0f;
                    if (dx * dx + dz * dz <= r * r) return true;
                }
            }
            return false;
        }

        private bool TryRollOrganicEliteArchetype(Vector3 spawnPos, bool fromBreachDoor, out ZombieArchetype archetype)
        {
            archetype = ZombieArchetype.Normal;
            if (_stats == null || AliveCount < 10) return false;

            var counts = GetActiveElitesCounts();
            int hardCap = GetMaxActiveElitesCap();
            int pctCap = Mathf.FloorToInt(AliveCount * 0.12f);
            if (counts.Total >= hardCap || counts.Total >= pctCap) return false;

            float elapsed = _stats.ElapsedTime;
            int stage = Mathf.Max(1, _stats.CurrentStageIndex);

            bool allowCart  = stage >= 2 ? elapsed >= 35f : elapsed >= 90f;
            bool allowFryer = stage >= 2 ? elapsed >= 60f : elapsed >= 165f;
            bool allowRiot  = stage >= 2 ? elapsed >= 90f : elapsed >= 240f;
            if (!allowCart && !allowFryer && !allowRiot) return false;

            float spawnChance = fromBreachDoor ? 0.14f : 0.085f;
            if (UnityEngine.Random.value > spawnChance) return false;

            float wCart  = allowCart  ? 1.0f : 0f;
            float wFryer = allowFryer ? (IsNearFoodCourtOrRotunda(spawnPos) ? 1.85f : 1.0f) : 0f;
            float wRiot  = allowRiot  ? (fromBreachDoor ? 2.10f : 1.0f) : 0f;
            float sum = wCart + wFryer + wRiot;
            if (sum <= 0.001f) return false;

            float roll = UnityEngine.Random.value * sum;
            if (roll < wCart) archetype = ZombieArchetype.CartPusher;
            else if (roll < wCart + wFryer) archetype = ZombieArchetype.FryerBrute;
            else archetype = ZombieArchetype.RiotCop;
            return true;
        }

        public int SpawnEliteAt(ZombieArchetype archetype, Vector3 spawnPos, Vector3 initialKnockVel = default)
        {
            if (!ZombieController.IsMallElite(archetype)) return -1;
            int slot = FindFreeSlot();
            if (slot < 0)
            {
                // Recycle a normal regular zombie if horde is full so Flash-Sale/Debug elites always spawn cleanly
                for (int i = 0; i < MaxZombies; i++)
                {
                    if (Zombies[i].Alive && !Zombies[i].IsBoss && !Zombies[i].IsElite)
                    {
                        Zombies[i].Alive = false;
                        AliveCount = Mathf.Max(0, AliveCount - 1);
                        slot = i;
                        break;
                    }
                }
            }
            if (slot < 0) return -1;

            float hpScale = ComputeCurrentHpScale();
            float dmgMult = StageDamageMult;
            float baseSpeed = RollRomeroSpeed(ZombieKind.Shambler);

            var z = new ZombieUnit
            {
                Alive = true,
                Position = spawnPos,
                KnockVel = initialKnockVel,
                WobblePhase = UnityEngine.Random.value * 6.28f,
                FlankAngle = RollFlankAngle() * 0.55f,
                FlankPhase = UnityEngine.Random.value * 6.28f,
                NextFootSide = (sbyte)(UnityEngine.Random.value < 0.5f ? -1 : 1)
            };
            ZombieController.ConfigureEliteUnit(ref z, archetype, baseShamblerHp: 32f, baseShamblerSpeed: baseSpeed, hpScale: hpScale, dmgMult: dmgMult);

            Vector3 target = GetNearestLivingPlayerPos(spawnPos);
            Vector3 toP = new Vector3(target.x - spawnPos.x, 0f, target.z - spawnPos.z);
            z.FacingDir = toP.sqrMagnitude > 0.01f ? toP.normalized : Vector3.forward;

            Zombies[slot] = z;
            AliveCount++;
            return slot;
        }

        /// <summary>
        /// Spec 031 Debug hook: spawns 'cart_pusher' | 'fryer_brute' | 'riot_cop' 7u ahead of P1 for deterministic testing.
        /// </summary>
        public int DebugSpawnElite(string type)
        {
            if (!ZombieController.TryParseEliteArchetype(type, out ZombieArchetype archetype))
            {
                archetype = ZombieArchetype.CartPusher;
            }
            Vector3 origin = _player != null ? _player.transform.position : Vector3.zero;
            Vector3 fwd = _player != null ? _player.FacingDirection : Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();

            Vector3 raw = origin + fwd * 7.0f;
            if (_mall != null)
            {
                Vector2 safeXZ = _mall.ResolveWallsXZ(raw.x, raw.z, 0.85f, origin.y);
                float safeY = _mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, origin.y);
                raw = new Vector3(safeXZ.x, safeY, safeXZ.y);
            }
            return SpawnEliteAt(archetype, raw);
        }

        /// <summary>
        /// Spec 031 Flash-Sale ambush pack: 6-9 mall-shopper zombies (+2 in 2P Co-op) + 1 random Mall Elite guarding the store entrance.
        /// </summary>
        public void SpawnFlashSaleAmbush(Vector3 center, bool coopActive)
        {
            if (_mall == null || _stats == null) return;
            float mins = _stats.ElapsedTime / 60f;
            int shopperCount = UnityEngine.Random.Range(6, 10) + (coopActive ? 2 : 0);

            for (int i = 0; i < shopperCount && AliveCount < MaxZombies - 3; i++)
            {
                float ang = (i / (float)shopperCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float dist = UnityEngine.Random.Range(2.8f, 6.2f);
                Vector2 res = _mall.ResolveWallsXZ(center.x + Mathf.Cos(ang) * dist, center.z + Mathf.Sin(ang) * dist, 0.7f, center.y);
                float fy = _mall.SampleFloorHeight(res.x, res.y, out _, center.y);
                SpawnSingleRegularAt(mins, new Vector3(res.x, fy, res.y), fastBias: false, allowEliteRoll: false);
            }

            // Guarantee 1 random Mall Elite guardian!
            ZombieArchetype[] elitePool = { ZombieArchetype.CartPusher, ZombieArchetype.FryerBrute, ZombieArchetype.RiotCop };
            ZombieArchetype chosen = elitePool[UnityEngine.Random.Range(0, elitePool.Length)];
            float eAng = UnityEngine.Random.value * Mathf.PI * 2f;
            Vector2 eXZ = _mall.ResolveWallsXZ(center.x + Mathf.Cos(eAng) * 3.6f, center.z + Mathf.Sin(eAng) * 3.6f, 0.85f, center.y);
            float eY = _mall.SampleFloorHeight(eXZ.x, eXZ.y, out _, center.y);
            SpawnEliteAt(chosen, new Vector3(eXZ.x, eY, eXZ.y));
        }

        private void SeedFloor2StarterPack(int count)
        {
            if (_mall == null || count <= 0) return;
            float mins = _stats != null ? _stats.ElapsedTime / 60f : 0f;
            for (int i = 0; i < count && AliveCount < MaxZombies - 5; i++)
            {
                if (TryPickFloor2SpawnPosition(allowAnywhereOnMall: true, out Vector3 f2Pos))
                {
                    SpawnSingleRegularAt(mins, f2Pos, fastBias: false, allowEliteRoll: false);
                }
            }
        }

        private void SpawnSingleRegular(float mins, bool fastBias = false)
        {
            Vector3 spawnPos = PickSpawnPosition();
            SpawnSingleRegularAt(mins, spawnPos, fastBias, allowEliteRoll: true);
        }

        private void SpawnSingleRegularAt(float mins, Vector3 spawnPos, bool fastBias = false, bool allowEliteRoll = true)
        {
            if (allowEliteRoll && TryRollOrganicEliteArchetype(spawnPos, fromBreachDoor: false, out ZombieArchetype eliteArchetype))
            {
                SpawnEliteAt(eliteArchetype, spawnPos);
                return;
            }

            int slot = FindFreeSlot();
            if (slot < 0) return;

            float r = UnityEngine.Random.value;
            float lurcherChance = (fastBias ? 0.42f : 0.20f) + DoorsBreached * 0.05f;
            float copChance = lurcherChance + 0.14f + DoorsBreached * 0.05f;
            float biterChance = copChance + 0.14f;

            ZombieKind kind = ZombieKind.Shambler;
            if (r < lurcherChance) kind = ZombieKind.Jogger;
            else if (r < copChance && (mins > 0.4f || DoorsBreached > 0)) kind = ZombieKind.MallCop;
            else if (r < biterChance) kind = ZombieKind.AnkleBiter;

            float hpScale = ComputeCurrentHpScale();
            float dmgMult = StageDamageMult;
            var z = new ZombieUnit
            {
                Alive = true,
                Kind = kind,
                Archetype = ZombieArchetype.Normal,
                IsBoss = false,
                IsStageBoss = false,
                IsMastermind = false,
                Position = spawnPos,
                FacingDir = Vector3.forward,
                WobblePhase = UnityEngine.Random.value * 6.28f,
                FlankAngle = RollFlankAngle(),
                FlankPhase = UnityEngine.Random.value * 6.28f,
                NextFootSide = (sbyte)(UnityEngine.Random.value < 0.5f ? -1 : 1)
            };
            z.RailingDiver = !z.IsBoss && UnityEngine.Random.value < 0.34f;
            z.Speed = RollRomeroSpeed(kind);

            switch (kind)
            {
                case ZombieKind.Shambler:
                    z.MaxHp = 32f * hpScale; z.Radius = 0.52f; z.Damage = 10f * dmgMult; z.Scale = 1.0f;
                    z.BodyColor = PickRetroMallCloth();
                    break;
                case ZombieKind.Jogger:
                    z.MaxHp = 22f * hpScale; z.Radius = 0.45f; z.Damage = 8f * dmgMult; z.Scale = 0.92f;
                    z.BodyColor = new Color(0.56f, 0.22f, 0.28f); // Grounded burgundy retro windbreaker
                    break;
                case ZombieKind.MallCop:
                    z.MaxHp = 84f * hpScale; z.Radius = 0.72f; z.Damage = 16f * dmgMult; z.Scale = 1.32f;
                    z.BodyColor = new Color(0.18f, 0.26f, 0.44f); // Navy mall cop uniform
                    break;
                case ZombieKind.AnkleBiter:
                    z.MaxHp = 16f * hpScale; z.Radius = 0.38f; z.Damage = 7f * dmgMult; z.Scale = 0.68f;
                    z.BodyColor = new Color(0.62f, 0.48f, 0.22f); // Faded mustard mall hoodie
                    break;
            }
            z.Hp = z.MaxHp;
            Zombies[slot] = z;
            AliveCount++;
        }

        public void SpawnNextMiniboss(float mins, Vector3? overrideSpawnPos = null, bool announce = true)
        {
            int slot = FindFreeSlot();
            if (slot < 0) return;

            int pick = _bossCycle % 3;
            _bossCycle++;
            float hpScale = ComputeCurrentHpScale() * 1.15f;
            float dmgMult = StageDamageMult;

            var z = new ZombieUnit
            {
                Alive = true,
                Archetype = ZombieArchetype.Boss,
                FacingDir = Vector3.forward,
                IsBoss = true,
                IsStageBoss = false,
                IsMastermind = false,
                Position = overrideSpawnPos ?? PickSpawnPosition(),
                WobblePhase = 0f,
                FlankAngle = 0f,
                FlankPhase = UnityEngine.Random.value * 6.28f,
                NextFootSide = 1,
                AbilityTimer = 3.5f
            };

            if (pick == 0)
            {
                z.Kind = ZombieKind.BossBigChomp;
                z.DisplayName = "BIG CHOMP — Food Court Glutton";
                z.MaxHp = 620f * hpScale; z.Radius = 1.45f; z.Damage = 24f * dmgMult; z.Scale = 2.45f;
                z.BodyColor = new Color(0.72f, 0.34f, 0.18f); // Burnt food-court apron orange
            }
            else if (pick == 1)
            {
                z.Kind = ZombieKind.BossManagerKaren;
                z.DisplayName = "MANAGER KAREN — Mega-Screamer";
                z.MaxHp = 520f * hpScale; z.Radius = 1.25f; z.Damage = 20f * dmgMult; z.Scale = 2.20f;
                z.BodyColor = new Color(0.58f, 0.20f, 0.38f); // Deep plum manager blazer
            }
            else
            {
                z.Kind = ZombieKind.BossJanitorJuggernaut;
                z.DisplayName = "JANITOR JUGGERNAUT — Floor Buffer";
                z.MaxHp = 840f * hpScale; z.Radius = 1.55f; z.Damage = 28f * dmgMult; z.Scale = 2.60f;
                z.BodyColor = new Color(0.22f, 0.42f, 0.44f); // Industrial slate-teal coveralls
            }

            z.Speed = RollRomeroSpeed(z.Kind);
            z.Hp = z.MaxHp;
            Zombies[slot] = z;
            AliveCount++;
            if (!IsStageBossAlive) ActiveBossIndex = slot;
            AudioSynth.Instance?.PlayBossSpawn();
            if (announce)
            {
                OnAnnouncement?.Invoke($"MINIBOSS ARRIVED: {z.DisplayName}! Kill for Supply Crate!");
            }
        }

        /// <summary>
        /// Spawns the active biome's Stage Boss (Spec 021 §2 & §3) when the player pulls the Stage Exit Door lever:
        /// Stage 1: THE MALL MANAGER | Stage 2: BLACK FRIDAY MEGA-SANTA | Stage 3: MAINTENANCE COLOSSUS | Stage 4: THE SHIFT WARDEN
        /// </summary>
        public int SpawnStageBoss(StageBiomeConfig biome = null, Vector3? overrideSpawnPos = null, bool forceReplace = false)
        {
            if (IsStageBossAlive)
            {
                if (!forceReplace) return ActiveStageBossIndex;
                Zombies[ActiveStageBossIndex].Alive = false;
                Zombies[ActiveStageBossIndex].IsStageBoss = false;
                AliveCount = Mathf.Max(0, AliveCount - 1);
                if (ActiveBossIndex == ActiveStageBossIndex) ActiveBossIndex = -1;
                ActiveStageBossIndex = -1;
            }

            var cfg = biome ?? ActiveBiome ?? GameDatabase.EnsureLoaded().GetStageBiome(1);
            int slot = FindFreeSlot();
            if (slot < 0)
            {
                for (int i = 0; i < MaxZombies; i++)
                {
                    if (Zombies[i].Alive && !Zombies[i].IsBoss)
                    {
                        Zombies[i].Alive = false;
                        AliveCount = Mathf.Max(0, AliveCount - 1);
                        slot = i;
                        break;
                    }
                }
            }
            if (slot < 0) return -1;

            ZombieKind bossKind;
            switch (cfg.biomeType)
            {
                case MallBiomeType.BlackFriday:   bossKind = ZombieKind.StageBossMegaSanta; break;
                case MallBiomeType.FloodedMall:   bossKind = ZombieKind.StageBossMaintenanceColossus; break;
                case MallBiomeType.BackroomsWing: bossKind = ZombieKind.StageBossShiftWarden; break;
                default:                          bossKind = ZombieKind.StageBossMallManager; break;
            }

            Vector3 spawnPos;
            if (overrideSpawnPos.HasValue)
            {
                spawnPos = overrideSpawnPos.Value;
            }
            else if (_mall != null)
            {
                Vector3 raw = _mall.StageExitDoorPos + _mall.StageExitDoorNormal * 9.5f;
                Vector2 res = _mall.ResolveWallsXZ(raw.x, raw.z, 1.8f, 0f);
                float fy = _mall.SampleFloorHeight(res.x, res.y, out _, 0f);
                spawnPos = new Vector3(res.x, fy, res.y);
            }
            else
            {
                spawnPos = PickSpawnPosition();
            }

            float elapsed = _stats != null ? _stats.ElapsedTime : 0f;
            float timeHpScale = PacingCfg != null ? (0.85f + 0.55f * PacingCfg.ComputeHpMult(elapsed)) : 1.0f;

            ZombieController.GetStageBossIdentity(cfg.stageIndex, out string canonicalName, out string canonicalTagline);
            string bossName = !string.IsNullOrEmpty(cfg.stageBossName) ? cfg.stageBossName : canonicalName;
            string bossTagline = !string.IsNullOrEmpty(cfg.stageBossTagline) ? cfg.stageBossTagline : canonicalTagline;

            var z = new ZombieUnit
            {
                Alive = true,
                Kind = bossKind,
                Archetype = ZombieArchetype.Boss,
                FacingDir = Vector3.forward,
                IsBoss = true,
                IsStageBoss = true,
                StageBossStageIndex = cfg.stageIndex,
                IsMastermind = false,
                IsMastermindBuffed = false,
                DisplayName = $"{bossName} — {cfg.stageBossTitle}",
                Position = spawnPos,
                MaxHp = cfg.stageBossBaseHp * timeHpScale * ShiftTierHpMult * (IsCoopActive ? 1.25f : 1.0f),
                Radius = 1.72f,
                Damage = cfg.stageBossDamage,
                Scale = cfg.stageBossScale,
                WobblePhase = 0f,
                FlankAngle = 0f,
                FlankPhase = UnityEngine.Random.value * 6.28f,
                NextFootSide = 1,
                AbilityTimer = 2.6f,
                BodyColor = cfg.stageBossColor
            };
            z.Speed = RollRomeroSpeed(bossKind);
            z.Hp = z.MaxHp;

            Zombies[slot] = z;
            AliveCount++;
            ActiveStageBossIndex = slot;
            ActiveBossIndex = slot;

            AudioSynth.Instance?.PlayBossHorn();
            if (_player != null)
            {
                _player.ScreenShake = Mathf.Min(1.1f, _player.ScreenShake + 0.55f);
            }
            OnStageBossSpawned?.Invoke(cfg.stageIndex, bossName, bossTagline);
            OnAnnouncement?.Invoke($"STAGE {cfg.stageIndex} BOSS: {bossName} — \"{bossTagline}\"");
            return slot;
        }

        public bool DebugKillStageBoss()
        {
            if (!IsStageBossAlive) return false;
            int idx = ActiveStageBossIndex;
            return DamageZombie(idx, Zombies[idx].MaxHp * 5f, Vector3.zero, canProcItems: false);
        }

        private void SpawnBossAttackTelegraph(
            int ownerIdx,
            ZombieKind attackKind,
            Vector3 pos,
            float maxRadius,
            float damage,
            float knockback,
            Color shockwaveColor,
            bool requiresGrounded,
            float shockwaveDuration,
            bool followOwner,
            float telegraphDuration = BossTelegraphDuration)
        {
            int slot = -1;
            for (int i = 0; i < MaxBossTelegraphs; i++)
            {
                if (!_bossTelegraphs[i].Active) { slot = i; break; }
            }
            if (slot < 0) slot = 0;

            _bossTelegraphs[slot] = new BossTelegraphRing
            {
                Active = true,
                OwnerZombieIdx = ownerIdx,
                AttackKind = attackKind,
                FollowOwner = followOwner,
                RequiresGrounded = requiresGrounded,
                Position = new Vector3(pos.x, pos.y + 0.08f, pos.z),
                MaxRadius = maxRadius,
                Damage = damage,
                Knockback = knockback,
                ShockwaveDuration = shockwaveDuration,
                Age = 0f,
                Duration = Mathf.Max(0.25f, telegraphDuration),
                ShockwaveColor = shockwaveColor
            };
        }

        private void SpawnMegaSantaTelegraphs(int ownerIdx, float damage)
        {
            if (_player == null) return;
            Vector3 pPos = _player.transform.position;
            Color giftRed = new Color(0.96f, 0.16f, 0.22f);

            for (int k = 0; k < 3; k++)
            {
                float ang = (k / 3f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.4f, 0.4f);
                float dist = (k == 0) ? UnityEngine.Random.Range(0.4f, 2.2f) : UnityEngine.Random.Range(3.2f, 6.2f);
                Vector3 raw = pPos + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist);
                if (_mall != null)
                {
                    Vector2 res = _mall.ResolveWallsXZ(raw.x, raw.z, 0.8f, pPos.y);
                    float fy = _mall.SampleFloorHeight(res.x, res.y, out _, pPos.y);
                    raw = new Vector3(res.x, fy, res.y);
                }
                SpawnBossAttackTelegraph(
                    ownerIdx,
                    ZombieKind.StageBossMegaSanta,
                    raw,
                    maxRadius: 4.6f,
                    damage: damage,
                    knockback: 13.5f,
                    shockwaveColor: giftRed,
                    requiresGrounded: false,
                    shockwaveDuration: 0.45f,
                    followOwner: false,
                    telegraphDuration: BossTelegraphDuration + k * 0.08f);
            }
            AudioSynth.Instance?.PlayBossSpawn();
        }

        public bool DebugTriggerBossTelegraph(Vector3? worldPos = null)
        {
            Vector3 center = worldPos.HasValue
                ? worldPos.Value
                : (_player != null ? _player.transform.position + _player.FacingDirection * 6.0f : Vector3.zero);
            if (_mall != null)
            {
                float fy = _mall.SampleFloorHeight(center.x, center.z, out _, center.y);
                center.y = fy;
            }
            SpawnBossAttackTelegraph(
                ownerIdx: -1,
                attackKind: ZombieKind.StageBossMallManager,
                pos: center,
                maxRadius: 10.5f,
                damage: 0f,
                knockback: 6.0f,
                shockwaveColor: new Color(1.00f, 0.78f, 0.16f),
                requiresGrounded: false,
                shockwaveDuration: 0.55f,
                followOwner: false,
                telegraphDuration: BossTelegraphDuration);
            ActiveBossTelegraphsCount = CountActiveBossTelegraphs();
            return true;
        }

        private int CountActiveBossTelegraphs()
        {
            int count = 0;
            for (int i = 0; i < MaxBossTelegraphs; i++)
                if (_bossTelegraphs[i].Active) count++;
            return count;
        }

        private void UpdateBossTelegraphs(float dt)
        {
            int activeCount = 0;
            for (int i = 0; i < MaxBossTelegraphs; i++)
            {
                if (!_bossTelegraphs[i].Active) continue;
                ref var tg = ref _bossTelegraphs[i];

                // Cancel telegraph cleanly if the Stage Boss was killed during the 0.85s windup
                if (tg.OwnerZombieIdx >= 0)
                {
                    if (tg.OwnerZombieIdx >= MaxZombies || !Zombies[tg.OwnerZombieIdx].Alive)
                    {
                        tg.Active = false;
                        continue;
                    }
                    if (tg.FollowOwner)
                    {
                        Vector3 zPos = Zombies[tg.OwnerZombieIdx].Position;
                        tg.Position = new Vector3(zPos.x, zPos.y + 0.08f, zPos.z);
                    }
                }

                tg.Age += dt;
                if (tg.Age >= tg.Duration)
                {
                    tg.Active = false;
                    if (tg.AttackKind == ZombieKind.StageBossMegaSanta)
                    {
                        SpawnSingleMegaSantaGiftBomb(tg.Position, tg.MaxRadius, tg.Damage, tg.Knockback, tg.ShockwaveColor);
                    }
                    else
                    {
                        if (tg.OwnerZombieIdx >= 0 && tg.OwnerZombieIdx < MaxZombies && Zombies[tg.OwnerZombieIdx].Alive && _player != null)
                        {
                            Vector3 toP = _player.transform.position - Zombies[tg.OwnerZombieIdx].Position;
                            toP.y = 0f;
                            if (toP.sqrMagnitude > 0.01f)
                            {
                                float lunge = tg.AttackKind == ZombieKind.StageBossShiftWarden ? 10.5f
                                    : (tg.AttackKind == ZombieKind.StageBossMaintenanceColossus ? 7.2f : 8.0f);
                                Zombies[tg.OwnerZombieIdx].KnockVel += toP.normalized * lunge;
                            }
                        }
                        SpawnBossShockwave(tg.Position, tg.MaxRadius, tg.Damage, tg.Knockback, tg.ShockwaveColor, tg.RequiresGrounded, tg.ShockwaveDuration);
                    }
                    continue;
                }
                activeCount++;
            }
            ActiveBossTelegraphsCount = activeCount;
        }

        private void SpawnSingleMegaSantaGiftBomb(Vector3 pos, float maxRadius, float damage, float knockback, Color color)
        {
            int slot = -1;
            for (int i = 0; i < MaxBossHazards; i++)
            {
                if (!_bossHazards[i].Active) { slot = i; break; }
            }
            if (slot < 0) slot = 0;

            _bossHazards[slot] = new BossHazardEffect
            {
                Active = true,
                IsGiftBomb = true,
                RequiresGrounded = false,
                Position = new Vector3(pos.x, pos.y, pos.z),
                Radius = 0.75f,
                MaxRadius = maxRadius,
                Damage = damage,
                Knockback = knockback,
                Age = 0f,
                Duration = 0.42f,
                DealtDamage = false,
                Color = color
            };
        }

        private void SpawnBossShockwave(Vector3 center, float maxRadius, float damage, float knockback, Color color, bool requiresGrounded, float duration = 0.65f)
        {
            int slot = -1;
            for (int i = 0; i < MaxBossHazards; i++)
            {
                if (!_bossHazards[i].Active) { slot = i; break; }
            }
            if (slot < 0) slot = 0;

            _bossHazards[slot] = new BossHazardEffect
            {
                Active = true,
                IsGiftBomb = false,
                RequiresGrounded = requiresGrounded,
                Position = new Vector3(center.x, center.y + 0.08f, center.z),
                Radius = 1.2f,
                MaxRadius = maxRadius,
                Damage = damage,
                Knockback = knockback,
                Age = 0f,
                Duration = duration,
                DealtDamage = false,
                Color = color
            };
            AudioSynth.Instance?.PlayBossShockwave();
            if (_player != null)
            {
                _player.ScreenShake = Mathf.Min(1.0f, _player.ScreenShake + 0.32f);
                _player.TriggerCombatFlashLight(center + Vector3.up * 0.75f, color, intensity: 7.5f, range: Mathf.Max(14f, maxRadius * 1.4f), duration: 0.16f);
            }
        }

        private void SpawnMegaSantaGiftBombs(Vector3 bossPos, float damage)
        {
            SpawnMegaSantaTelegraphs(-1, damage);
        }

        private void SpawnFlyingAccessory(Vector3 deathPos, Vector3 impactDir, ZombieKind kind, float scale)
        {
            int slot = -1;
            for (int i = 0; i < MaxFlyingAccessories; i++)
            {
                int cand = (_accessoryWriteCursor + i) % MaxFlyingAccessories;
                if (!_flyingAccessories[cand].Active) { slot = cand; break; }
            }
            if (slot < 0) slot = _accessoryWriteCursor % MaxFlyingAccessories;
            _accessoryWriteCursor = (slot + 1) % MaxFlyingAccessories;

            ZombieAccessoryKind accKind;
            Color primary;
            Color accent;

            if (kind == ZombieKind.MallCop)
            {
                accKind = UnityEngine.Random.value < 0.65f ? ZombieAccessoryKind.BaseballCap : ZombieAccessoryKind.Sunglasses;
                primary = accKind == ZombieAccessoryKind.BaseballCap ? new Color(0.12f, 0.22f, 0.46f) : new Color(0.08f, 0.09f, 0.12f);
                accent = new Color(1.00f, 0.80f, 0.18f);
            }
            else if (kind == ZombieKind.StageBossMallManager || kind == ZombieKind.BossManagerKaren)
            {
                accKind = ZombieAccessoryKind.CrookedTie;
                primary = new Color(0.88f, 0.14f, 0.18f);
                accent = new Color(0.98f, 0.86f, 0.26f);
            }
            else
            {
                int roll = UnityEngine.Random.Range(0, 4);
                accKind = (ZombieAccessoryKind)roll;
                switch (accKind)
                {
                    case ZombieAccessoryKind.BaseballCap:
                        Color[] capCols = { new Color(0.92f, 0.18f, 0.22f), new Color(0.16f, 0.52f, 0.94f), new Color(0.18f, 0.76f, 0.34f), new Color(0.98f, 0.66f, 0.12f) };
                        primary = capCols[UnityEngine.Random.Range(0, capCols.Length)];
                        accent = new Color(0.96f, 0.96f, 0.98f);
                        break;
                    case ZombieAccessoryKind.CrookedTie:
                        Color[] tieCols = { new Color(0.86f, 0.14f, 0.22f), new Color(0.18f, 0.30f, 0.66f), new Color(0.68f, 0.18f, 0.78f) };
                        primary = tieCols[UnityEngine.Random.Range(0, tieCols.Length)];
                        accent = new Color(0.96f, 0.84f, 0.30f);
                        break;
                    case ZombieAccessoryKind.Sunglasses:
                        primary = new Color(0.07f, 0.08f, 0.11f);
                        accent = UnityEngine.Random.value < 0.5f ? new Color(0.98f, 0.24f, 0.56f) : new Color(0.24f, 0.88f, 1.00f);
                        break;
                    default: // ShoppingBag
                        Color[] bagCols = { new Color(0.98f, 0.34f, 0.58f), new Color(0.20f, 0.84f, 0.98f), new Color(1.00f, 0.78f, 0.18f), new Color(0.84f, 0.70f, 0.50f) };
                        primary = bagCols[UnityEngine.Random.Range(0, bagCols.Length)];
                        accent = new Color(0.96f, 0.96f, 0.98f);
                        break;
                }
            }

            Vector3 flatImp = new Vector3(impactDir.x, 0f, impactDir.z);
            if (flatImp.sqrMagnitude < 0.01f)
            {
                float a = UnityEngine.Random.value * Mathf.PI * 2f;
                flatImp = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            }
            else
            {
                flatImp.Normalize();
            }

            Vector3 side = new Vector3(flatImp.z, 0f, -flatImp.x);
            Vector3 vel = flatImp * UnityEngine.Random.Range(3.2f, 6.8f)
                + side * UnityEngine.Random.Range(-2.6f, 2.6f)
                + Vector3.up * UnityEngine.Random.Range(5.0f, 8.2f);
            float maxLife = UnityEngine.Random.Range(2.8f, 4.2f);
            float spawnY = accKind == ZombieAccessoryKind.ShoppingBag ? (0.85f * scale) : (1.58f * scale);

            _flyingAccessories[slot] = new FlyingAccessory
            {
                Active = true,
                Kind = accKind,
                Position = deathPos + Vector3.up * spawnY,
                Velocity = vel,
                Angles = new Vector3(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f)),
                Spin = new Vector3(UnityEngine.Random.Range(-560f, 560f), UnityEngine.Random.Range(-480f, 480f), UnityEngine.Random.Range(-520f, 520f)),
                Scale = Mathf.Clamp(scale, 0.75f, 1.85f),
                Life = maxLife,
                MaxLife = maxLife,
                PrimaryColor = primary,
                AccentColor = accent
            };
        }

        private void UpdateFlyingAccessories(float dt)
        {
            int active = 0;
            for (int i = 0; i < MaxFlyingAccessories; i++)
            {
                if (!_flyingAccessories[i].Active) continue;
                ref var fa = ref _flyingAccessories[i];
                fa.Life -= dt;
                if (fa.Life <= 0f)
                {
                    fa.Active = false;
                    continue;
                }

                fa.Velocity.y -= 21.5f * dt;
                fa.Position += fa.Velocity * dt;
                fa.Angles += fa.Spin * dt;

                float floorY = _mall != null ? _mall.SampleFloorHeight(fa.Position.x, fa.Position.z, out _, fa.Position.y) : 0f;
                float restY = floorY + 0.10f * fa.Scale;
                if (fa.Position.y <= restY)
                {
                    fa.Position.y = restY;
                    if (fa.Velocity.y < -1.1f)
                    {
                        fa.Velocity.y = -fa.Velocity.y * 0.42f;
                        fa.Velocity.x *= 0.68f;
                        fa.Velocity.z *= 0.68f;
                        fa.Spin *= 0.60f;
                    }
                    else
                    {
                        fa.Velocity.y = 0f;
                        float drag = Mathf.Exp(-6.5f * dt);
                        fa.Velocity.x *= drag;
                        fa.Velocity.z *= drag;
                        fa.Spin *= Mathf.Exp(-7.5f * dt);
                    }
                }
                active++;
            }
            ActiveFlyingAccessoriesCount = active;
        }

        private void UpdateBossHazards(float dt)
        {
            if (_player == null) return;
            Vector3 pPos = _player.transform.position;
            bool p2Alive = IsCoopActive && !_coopPartner.IsDowned;
            Vector3 p2Pos = p2Alive ? _coopPartner.transform.position : pPos;

            for (int i = 0; i < MaxBossHazards; i++)
            {
                if (!_bossHazards[i].Active) continue;
                ref var h = ref _bossHazards[i];
                h.Age += dt;
                float u = Mathf.Clamp01(h.Age / Mathf.Max(0.05f, h.Duration));

                if (h.IsGiftBomb)
                {
                    // Pulsing explosive gift box that detonates at end of fuse!
                    if (h.Age >= h.Duration)
                    {
                        AudioSynth.Instance?.PlayExplosion();
                        _player.ScreenShake = Mathf.Min(1.0f, _player.ScreenShake + 0.36f);
                        _player.TriggerCombatFlashLight(h.Position + Vector3.up * 0.6f, new Color(1.00f, 0.52f, 0.14f), intensity: 8.5f, range: 15.0f, duration: 0.18f);
                        float dx = pPos.x - h.Position.x;
                        float dz = pPos.z - h.Position.z;
                        if (!_player.IsDowned && Mathf.Abs(pPos.y - h.Position.y) < 2.8f && dx * dx + dz * dz <= h.MaxRadius * h.MaxRadius)
                        {
                            Vector3 push = new Vector3(dx, 0f, dz);
                            _player.TryTakeDamage(h.Damage, push, out _);
                        }
                        if (p2Alive)
                        {
                            float dx2 = p2Pos.x - h.Position.x;
                            float dz2 = p2Pos.z - h.Position.z;
                            if (Mathf.Abs(p2Pos.y - h.Position.y) < 2.8f && dx2 * dx2 + dz2 * dz2 <= h.MaxRadius * h.MaxRadius)
                            {
                                _coopPartner.TryTakeDamage(h.Damage, new Vector3(dx2, 0f, dz2), out _);
                            }
                        }
                        // Convert into brief expanding blast ring visual
                        h.IsGiftBomb = false;
                        h.Age = 0f;
                        h.Duration = 0.28f;
                        h.Radius = h.MaxRadius * 0.45f;
                        h.DealtDamage = true;
                        h.Color = new Color(1.00f, 0.54f, 0.12f);
                    }
                }
                else
                {
                    h.Radius = Mathf.Lerp(1.2f, h.MaxRadius, u);
                    if (!h.DealtDamage && h.Damage > 0.01f)
                    {
                        bool hitAny = false;
                        if (!_player.IsDowned && (!h.RequiresGrounded || _player.IsGrounded) && Mathf.Abs(pPos.y - h.Position.y) < 2.4f)
                        {
                            float dx = pPos.x - h.Position.x;
                            float dz = pPos.z - h.Position.z;
                            float dist = Mathf.Sqrt(dx * dx + dz * dz);
                            if (Mathf.Abs(dist - h.Radius) < 1.35f)
                            {
                                hitAny = true;
                                Vector3 push = dist > 0.01f ? new Vector3(dx / dist, 0f, dz / dist) : Vector3.forward;
                                _player.TryTakeDamage(h.Damage, push * h.Knockback, out _);
                            }
                        }
                        if (p2Alive && (!h.RequiresGrounded || _coopPartner.IsGrounded) && Mathf.Abs(p2Pos.y - h.Position.y) < 2.4f)
                        {
                            float dx2 = p2Pos.x - h.Position.x;
                            float dz2 = p2Pos.z - h.Position.z;
                            float dist2 = Mathf.Sqrt(dx2 * dx2 + dz2 * dz2);
                            if (Mathf.Abs(dist2 - h.Radius) < 1.35f)
                            {
                                hitAny = true;
                                Vector3 push2 = dist2 > 0.01f ? new Vector3(dx2 / dist2, 0f, dz2 / dist2) : Vector3.forward;
                                _coopPartner.TryTakeDamage(h.Damage, push2 * h.Knockback, out _);
                            }
                        }
                        if (hitAny) h.DealtDamage = true;
                    }

                    if (h.Age >= h.Duration)
                    {
                        h.Active = false;
                    }
                }
            }
        }

        // =====================================================================
        // SPEC 031: SIZZLING FRYER GREASE POOLS, ROLLING CARTS & SHIELD VFX
        // =====================================================================
        private void SpawnGreasePool(Vector3 pos)
        {
            float floorY = _mall != null ? _mall.SampleFloorHeight(pos.x, pos.z, out _, pos.y) : pos.y;
            int slot = -1;
            int oldestIdx = 0;
            float oldestAge = -1f;
            for (int i = 0; i < MaxGreasePools; i++)
            {
                if (!_greasePools[i].Active) { slot = i; break; }
                if (_greasePools[i].Age > oldestAge) { oldestAge = _greasePools[i].Age; oldestIdx = i; }
            }
            if (slot < 0) slot = oldestIdx;
            _greaseWriteCursor = (slot + 1) % MaxGreasePools;

            _greasePools[slot] = new GreasePoolHazard
            {
                Active = true,
                Position = new Vector3(pos.x, floorY + 0.032f, pos.z),
                Radius = ZombieController.GreasePoolRadius,
                Age = 0f,
                Lifetime = ZombieController.GreasePoolLifetime,
                TickTimer = 0.20f,
                SteamTimer = 0.08f,
                Yaw = UnityEngine.Random.Range(0f, 360f)
            };

            // Splash burst of hot golden grease droplets!
            SpawnEliteSparkBurst(
                new Vector3(pos.x, floorY + 0.35f, pos.z),
                Vector3.up,
                10,
                new Color(1.00f, 0.72f, 0.12f));
        }

        private bool IsStandingInGreasePool(Vector3 pos)
        {
            for (int i = 0; i < MaxGreasePools; i++)
            {
                if (!_greasePools[i].Active) continue;
                ref var g = ref _greasePools[i];
                if (Mathf.Abs(pos.y - g.Position.y) > 1.4f) continue;
                float dx = pos.x - g.Position.x;
                float dz = pos.z - g.Position.z;
                if (dx * dx + dz * dz <= g.Radius * g.Radius) return true;
            }
            return false;
        }

        private void UpdateGreasePools(float dt)
        {
            int active = 0;
            bool p1Eligible = _player != null && !_player.IsDowned && _player.IsGrounded && !_player.IsMountedOnSegway;
            bool p2Eligible = IsCoopActive && !_coopPartner.IsDowned && _coopPartner.IsGrounded;
            Vector3 p1Pos = _player != null ? _player.transform.position : Vector3.zero;
            Vector3 p2Pos = p2Eligible ? _coopPartner.transform.position : Vector3.zero;

            for (int i = 0; i < MaxGreasePools; i++)
            {
                if (!_greasePools[i].Active) continue;
                ref var g = ref _greasePools[i];
                g.Age += dt;
                if (g.Age >= g.Lifetime)
                {
                    g.Active = false;
                    continue;
                }
                active++;

                // Rising steam puffs above sizzling golden grease!
                g.SteamTimer -= dt;
                if (g.SteamTimer <= 0f)
                {
                    g.SteamTimer = UnityEngine.Random.Range(0.24f, 0.42f);
                    float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                    float dist = UnityEngine.Random.Range(0f, g.Radius * 0.78f);
                    Vector3 puffPos = g.Position + new Vector3(Mathf.Cos(ang) * dist, 0.14f, Mathf.Sin(ang) * dist);
                    SpawnGreaseSteamPuff(puffPos);
                }

                // 6 dmg/s (3.0 dmg every 0.50s) to grounded non-Segway players standing inside sizzling grease!
                g.TickTimer -= dt;
                if (g.TickTimer <= 0f)
                {
                    g.TickTimer = 0.50f;
                    float tickDmg = ZombieController.GreasePoolDamagePerSec * 0.50f;
                    float rSq = g.Radius * g.Radius;
                    if (p1Eligible && Mathf.Abs(p1Pos.y - g.Position.y) < 1.4f)
                    {
                        float dx = p1Pos.x - g.Position.x;
                        float dz = p1Pos.z - g.Position.z;
                        if (dx * dx + dz * dz <= rSq)
                        {
                            _player.ApplyHazardDamage(tickDmg);
                        }
                    }
                    if (p2Eligible && Mathf.Abs(p2Pos.y - g.Position.y) < 1.4f)
                    {
                        float dx2 = p2Pos.x - g.Position.x;
                        float dz2 = p2Pos.z - g.Position.z;
                        if (dx2 * dx2 + dz2 * dz2 <= rSq)
                        {
                            _coopPartner.ApplyHazardDamage(tickDmg);
                        }
                    }
                }
            }
            ActiveGreasePoolsCount = active;
        }

        private bool HasOpenCartLane(Vector3 startPos, Vector3 dirXZ)
        {
            if (_mall == null) return true;
            for (int s = 1; s <= 4; s++)
            {
                Vector3 probe = startPos + dirXZ * (s * 1.9f);
                Vector2 res = _mall.ResolveWallsXZ(probe.x, probe.z, 0.65f, startPos.y);
                if (Mathf.Abs(res.x - probe.x) > 0.35f || Mathf.Abs(res.y - probe.z) > 0.35f)
                    return false;
            }
            return true;
        }

        private void SpawnRollingCartLunge(Vector3 startPos, Vector3 dirXZ)
        {
            int slot = -1;
            for (int i = 0; i < MaxRollingCarts; i++)
            {
                int cand = (_cartWriteCursor + i) % MaxRollingCarts;
                if (!_rollingCarts[cand].Active) { slot = cand; break; }
            }
            if (slot < 0) slot = _cartWriteCursor % MaxRollingCarts;
            _cartWriteCursor = (slot + 1) % MaxRollingCarts;

            Vector3 flat = new Vector3(dirXZ.x, 0f, dirXZ.z);
            if (flat.sqrMagnitude < 0.001f) flat = Vector3.forward;
            flat.Normalize();

            float floorY = _mall != null ? _mall.SampleFloorHeight(startPos.x, startPos.z, out _, startPos.y) : startPos.y;
            _rollingCarts[slot] = new RollingCartHazard
            {
                Active = true,
                IsDecoupledTumble = false,
                Position = new Vector3(startPos.x + flat.x * 1.05f, floorY, startPos.z + flat.z * 1.05f),
                Velocity = flat * ZombieController.CartLungeSpeed,
                Yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg,
                RollAngle = 0f,
                PitchAngle = 0f,
                SpinSpeed = 0f,
                Traveled = 0f,
                MaxTravel = ZombieController.CartLungeMaxTravel,
                Age = 0f,
                Lifetime = ZombieController.CartLungeDuration,
                WheelSpin = 0f,
                HitP1 = false,
                HitP2 = false
            };
        }

        private void SpawnDecoupledCart(Vector3 deathPos, Vector3 facingDir, Vector3 impactDir)
        {
            int slot = -1;
            for (int i = 0; i < MaxRollingCarts; i++)
            {
                int cand = (_cartWriteCursor + i) % MaxRollingCarts;
                if (!_rollingCarts[cand].Active) { slot = cand; break; }
            }
            if (slot < 0) slot = _cartWriteCursor % MaxRollingCarts;
            _cartWriteCursor = (slot + 1) % MaxRollingCarts;

            Vector3 fwd = new Vector3(facingDir.x, 0f, facingDir.z);
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            fwd.Normalize();
            Vector3 push = new Vector3(impactDir.x, 0f, impactDir.z);
            if (push.sqrMagnitude < 0.001f) push = fwd;
            else push.Normalize();

            Vector3 launchDir = (fwd * 0.55f + push * 0.45f).normalized;
            float floorY = _mall != null ? _mall.SampleFloorHeight(deathPos.x, deathPos.z, out _, deathPos.y) : deathPos.y;
            _rollingCarts[slot] = new RollingCartHazard
            {
                Active = true,
                IsDecoupledTumble = true,
                Position = new Vector3(deathPos.x + fwd.x * 0.95f, floorY, deathPos.z + fwd.z * 0.95f),
                Velocity = launchDir * UnityEngine.Random.Range(5.8f, 8.6f),
                Yaw = Mathf.Atan2(fwd.x, fwd.z) * Mathf.Rad2Deg,
                RollAngle = 0f,
                PitchAngle = 0f,
                SpinSpeed = UnityEngine.Random.Range(-155f, 155f),
                Traveled = 0f,
                MaxTravel = 99f,
                Age = 0f,
                Lifetime = ZombieController.CartDecoupleLifetime,
                WheelSpin = 0f,
                HitP1 = true,
                HitP2 = true
            };
            AudioSynth.Instance?.PlayPropClatter(0.75f);
        }

        private void UpdateRollingCarts(float dt)
        {
            int active = 0;
            bool p1Alive = _player != null && !_player.IsDowned;
            bool p2Alive = IsCoopActive && !_coopPartner.IsDowned;
            Vector3 p1Pos = p1Alive ? _player.transform.position : Vector3.zero;
            Vector3 p2Pos = p2Alive ? _coopPartner.transform.position : Vector3.zero;

            for (int i = 0; i < MaxRollingCarts; i++)
            {
                if (!_rollingCarts[i].Active) continue;
                ref var c = ref _rollingCarts[i];
                c.Age += dt;
                if (c.Age >= c.Lifetime)
                {
                    c.Active = false;
                    continue;
                }

                float speed = new Vector2(c.Velocity.x, c.Velocity.z).magnitude;
                c.WheelSpin += speed * 260f * dt;

                if (c.IsDecoupledTumble)
                {
                    // Decoupled cart on CartPusher death: tumbles, tips onto its side & rattles to a halt over 3.5s
                    float drag = Mathf.Exp(-2.8f * dt);
                    c.Velocity *= drag;
                    c.Position.x += c.Velocity.x * dt;
                    c.Position.z += c.Velocity.z * dt;
                    c.Yaw += c.SpinSpeed * dt;
                    c.SpinSpeed *= Mathf.Exp(-2.2f * dt);
                    float tipTarget = c.SpinSpeed >= 0f ? 68f : -68f;
                    c.RollAngle = Mathf.Lerp(c.RollAngle, tipTarget, Mathf.Clamp01(dt * 4.2f));
                    if (_mall != null)
                    {
                        Vector2 res = _mall.ResolveWallsXZ(c.Position.x, c.Position.z, 0.65f, c.Position.y);
                        if (Mathf.Abs(res.x - c.Position.x) > 0.05f || Mathf.Abs(res.y - c.Position.z) > 0.05f)
                        {
                            c.Velocity *= -0.35f;
                        }
                        c.Position.x = res.x;
                        c.Position.z = res.y;
                        c.Position.y = _mall.SampleFloorHeight(c.Position.x, c.Position.z, out _, c.Position.y);
                    }
                    active++;
                    continue;
                }

                // Active straight rolling cart bowling lunge (~13.5u/s, ~11u travel, 0.9s duration)!
                Vector3 stepVec = c.Velocity * dt;
                float stepDist = new Vector2(stepVec.x, stepVec.z).magnitude;
                c.Position.x += stepVec.x;
                c.Position.z += stepVec.z;
                c.Traveled += stepDist;

                if (_mall != null)
                {
                    // Knock nearby physics props & tables aside!
                    _mall.ApplyPhysicsPropImpulse(c.Position, c.Velocity * 1.15f, 1.45f, verticalBoost: 3.4f, torqueScale: 1.4f, radial: false, playAudio: true);

                    Vector2 res = _mall.ResolveWallsXZ(c.Position.x, c.Position.z, 0.68f, c.Position.y);
                    bool hitWall = Mathf.Abs(res.x - c.Position.x) > 0.12f || Mathf.Abs(res.y - c.Position.z) > 0.12f;
                    c.Position.x = res.x;
                    c.Position.z = res.y;
                    c.Position.y = _mall.SampleFloorHeight(c.Position.x, c.Position.z, out _, c.Position.y);
                    if (hitWall || c.Traveled >= c.MaxTravel)
                    {
                        // Convert into brief tumbling settle on wall crash or end of travel
                        c.IsDecoupledTumble = true;
                        c.Age = 0f;
                        c.Lifetime = 1.6f;
                        c.Velocity *= hitWall ? -0.30f : 0.35f;
                        c.SpinSpeed = UnityEngine.Random.Range(-140f, 140f);
                        if (hitWall) AudioSynth.Instance?.PlayPropClatter(0.85f);
                        active++;
                        continue;
                    }
                }
                else if (c.Traveled >= c.MaxTravel)
                {
                    c.Active = false;
                    continue;
                }

                // Grounded players take 14 dmg + shove; hopping with [SPACE]/[U] cleanly vaults over the rolling cart!
                float cartHitR = 1.15f;
                float cartHitRSq = cartHitR * cartHitR;
                Vector3 shoveDir = speed > 0.1f ? (c.Velocity / speed) : Vector3.forward;
                if (p1Alive && !c.HitP1 && _player.IsGrounded && Mathf.Abs(p1Pos.y - c.Position.y) < 1.35f)
                {
                    float dx = p1Pos.x - c.Position.x;
                    float dz = p1Pos.z - c.Position.z;
                    if (dx * dx + dz * dz <= cartHitRSq)
                    {
                        c.HitP1 = true;
                        _player.TryTakeDamage(ZombieController.CartLungeDamage * StageDamageMult, shoveDir * 12f, out _);
                        AudioSynth.Instance?.PlayPropClatter(0.95f);
                    }
                }
                if (p2Alive && !c.HitP2 && _coopPartner.IsGrounded && Mathf.Abs(p2Pos.y - c.Position.y) < 1.35f)
                {
                    float dx2 = p2Pos.x - c.Position.x;
                    float dz2 = p2Pos.z - c.Position.z;
                    if (dx2 * dx2 + dz2 * dz2 <= cartHitRSq)
                    {
                        c.HitP2 = true;
                        _coopPartner.TryTakeDamage(ZombieController.CartLungeDamage * StageDamageMult, shoveDir * 12f, out _);
                        AudioSynth.Instance?.PlayPropClatter(0.95f);
                    }
                }
                active++;
            }
            ActiveRollingCartsCount = active;
        }

        private void SpawnEliteSparkBurst(Vector3 origin, Vector3 biasDir, int count, Color color)
        {
            Vector3 flatBias = new Vector3(biasDir.x, 0f, biasDir.z);
            if (flatBias.sqrMagnitude > 0.001f) flatBias.Normalize();

            for (int k = 0; k < count; k++)
            {
                int slot = _sparkWriteCursor % MaxEliteSparks;
                _sparkWriteCursor = (_sparkWriteCursor + 1) % MaxEliteSparks;
                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                Vector3 spread = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang)) * UnityEngine.Random.Range(1.8f, 6.2f);
                Vector3 vel = flatBias * UnityEngine.Random.Range(3.0f, 7.2f) + spread + Vector3.up * UnityEngine.Random.Range(2.4f, 6.4f);
                float life = UnityEngine.Random.Range(0.22f, 0.52f);
                _eliteSparks[slot] = new EliteSparkParticle
                {
                    Active = true,
                    IsSteam = false,
                    Position = origin,
                    Velocity = vel,
                    Scale = UnityEngine.Random.Range(0.11f, 0.24f),
                    Life = life,
                    MaxLife = life,
                    Color = color
                };
            }
        }

        private void SpawnGreaseSteamPuff(Vector3 origin)
        {
            int slot = _sparkWriteCursor % MaxEliteSparks;
            _sparkWriteCursor = (_sparkWriteCursor + 1) % MaxEliteSparks;
            float life = UnityEngine.Random.Range(0.45f, 0.85f);
            _eliteSparks[slot] = new EliteSparkParticle
            {
                Active = true,
                IsSteam = true,
                Position = origin,
                Velocity = new Vector3(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(1.4f, 2.6f), UnityEngine.Random.Range(-0.45f, 0.45f)),
                Scale = UnityEngine.Random.Range(0.16f, 0.30f),
                Life = life,
                MaxLife = life,
                Color = new Color(1.00f, 0.94f, 0.72f, 0.75f)
            };
        }

        private void UpdateEliteSparks(float dt)
        {
            for (int i = 0; i < MaxEliteSparks; i++)
            {
                if (!_eliteSparks[i].Active) continue;
                ref var sp = ref _eliteSparks[i];
                sp.Life -= dt;
                if (sp.Life <= 0f) { sp.Active = false; continue; }
                if (sp.IsSteam)
                {
                    sp.Position += sp.Velocity * dt;
                    sp.Velocity.x *= Mathf.Clamp01(1f - 1.5f * dt);
                    sp.Velocity.z *= Mathf.Clamp01(1f - 1.5f * dt);
                }
                else
                {
                    sp.Velocity.y -= 19.5f * dt;
                    sp.Position += sp.Velocity * dt;
                }
            }
        }

        /// <summary>
        /// Spawns a towering 10:00 Overtime MASTERMIND ZOMBIE emitting an 18u psychic crimson-violet aura
        /// that grants nearby zombies +45% speed, 35% damage reduction, and a pulsing violet-crimson glow!
        /// </summary>
        public int SpawnMastermind(Vector3? overrideSpawnPos = null)
        {
            int slot = FindFreeSlot();
            if (slot < 0)
            {
                // Recycle a regular non-boss zombie slot if the horde is at max capacity so Mastermind ALWAYS spawns!
                for (int i = 0; i < MaxZombies; i++)
                {
                    if (Zombies[i].Alive && !Zombies[i].IsBoss)
                    {
                        Zombies[i].Alive = false;
                        AliveCount = Mathf.Max(0, AliveCount - 1);
                        slot = i;
                        break;
                    }
                }
            }
            if (slot < 0) return -1;

            _overtimeMastermindsSpawned++;
            float hpScale = ComputeCurrentHpScale() * (1.25f + _overtimeMastermindsSpawned * 0.12f);

            var z = new ZombieUnit
            {
                Alive = true,
                Kind = ZombieKind.Mastermind,
                Archetype = ZombieArchetype.Mastermind,
                FacingDir = Vector3.forward,
                IsBoss = true,
                IsStageBoss = false,
                IsMastermind = true,
                IsMastermindBuffed = false,
                DisplayName = _overtimeMastermindsSpawned > 1
                    ? $"MASTERMIND #{_overtimeMastermindsSpawned} — Psychic Overlord"
                    : "MASTERMIND — Psychic Overlord",
                Position = overrideSpawnPos ?? PickSpawnPosition(),
                MaxHp = 1150f * hpScale,
                Radius = 1.62f,
                Damage = 32f * StageDamageMult,
                Scale = 2.85f,
                WobblePhase = 0f,
                FlankAngle = 0f,
                FlankPhase = UnityEngine.Random.value * 6.28f,
                NextFootSide = 1,
                AbilityTimer = 3.2f,
                BodyColor = new Color(0.68f, 0.14f, 0.86f) // Psychic crimson-violet mantle
            };
            z.Speed = RollRomeroSpeed(ZombieKind.Mastermind);
            z.Hp = z.MaxHp;

            Zombies[slot] = z;
            AliveCount++;
            if (!IsStageBossAlive) ActiveBossIndex = slot;
            UpdateMastermindAuras();

            AudioSynth.Instance?.PlayMastermindHorn();
            if (_player != null)
            {
                _player.ScreenShake = Mathf.Min(1.0f, _player.ScreenShake + 0.42f);
            }
            OnAnnouncement?.Invoke("OVERTIME — MASTERMIND! PSYCHIC AURA BUFFING NEARBY HORDE!");
            return slot;
        }

        public void SpawnAnchorAmbush(Vector3 center, string storeName)
        {
            if (_mall == null || _stats == null) return;

            float mins = _stats.ElapsedTime / 60f;
            float hpScale = ComputeCurrentHpScale() * 1.1f;
            float dmgMult = StageDamageMult;
            const int ambushCount = 28;

            for (int i = 0; i < ambushCount && AliveCount < MaxZombies - 2; i++)
            {
                int slot = FindFreeSlot();
                if (slot < 0) break;

                float angle = (i / (float)ambushCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float dist = UnityEngine.Random.Range(6.5f, 14.5f);
                Vector2 resolved = _mall.ResolveWallsXZ(
                    center.x + Mathf.Cos(angle) * dist,
                    center.z + Mathf.Sin(angle) * dist,
                    0.75f,
                    center.y);
                float floorY = _mall.SampleFloorHeight(resolved.x, resolved.y, out _, center.y);

                float r = UnityEngine.Random.value;
                ZombieKind kind = r < 0.45f
                    ? ZombieKind.MallCop
                    : (r < 0.85f ? ZombieKind.Jogger : ZombieKind.AnkleBiter);

                var z = new ZombieUnit
                {
                    Alive = true,
                    Kind = kind,
                    IsBoss = false,
                    IsStageBoss = false,
                    IsMastermind = false,
                    Position = new Vector3(resolved.x, floorY, resolved.y),
                    WobblePhase = UnityEngine.Random.value * 6.28f,
                    FlankAngle = RollFlankAngle(),
                    FlankPhase = UnityEngine.Random.value * 6.28f,
                    NextFootSide = (sbyte)(UnityEngine.Random.value < 0.5f ? -1 : 1)
                };
                z.RailingDiver = !z.IsBoss && UnityEngine.Random.value < 0.34f;
                z.Speed = RollRomeroSpeed(kind);

                switch (kind)
                {
                    case ZombieKind.MallCop:
                        z.MaxHp = 84f * hpScale; z.Radius = 0.72f; z.Damage = 16f * dmgMult; z.Scale = 1.32f;
                        z.BodyColor = new Color(0.18f, 0.26f, 0.44f); // Navy mall cop uniform
                        break;
                    case ZombieKind.Jogger:
                        z.MaxHp = 22f * hpScale; z.Radius = 0.45f; z.Damage = 8f * dmgMult; z.Scale = 0.92f;
                        z.BodyColor = new Color(0.56f, 0.22f, 0.28f); // Burgundy retro tracksuit
                        break;
                    default:
                        z.MaxHp = 16f * hpScale; z.Radius = 0.38f; z.Damage = 7f * dmgMult; z.Scale = 0.68f;
                        z.BodyColor = new Color(0.62f, 0.48f, 0.22f); // Faded mustard mall hoodie
                        break;
                }

                z.Hp = z.MaxHp;
                Zombies[slot] = z;
                AliveCount++;
            }

            float bossAngle = UnityEngine.Random.value * Mathf.PI * 2f;
            Vector2 bossXZ = _mall.ResolveWallsXZ(
                center.x + Mathf.Cos(bossAngle) * 9.0f,
                center.z + Mathf.Sin(bossAngle) * 9.0f,
                1.5f,
                center.y);
            float bossY = _mall.SampleFloorHeight(bossXZ.x, bossXZ.y, out _, center.y);
            Vector3 bossPos = new Vector3(bossXZ.x, bossY, bossXZ.y);

            SpawnNextMiniboss(mins, bossPos, false);
            string label = string.IsNullOrEmpty(storeName) ? "ANCHOR STORE" : storeName.ToUpper();
            OnAnnouncement?.Invoke($"ANCHOR STORE AMBUSH AT {label}! 28 ELITES + MINIBOSS INCOMING!");
        }

        private bool TryPickFloor2SpawnPosition(bool allowAnywhereOnMall, out Vector3 result)
        {
            result = Vector3.zero;
            if (_mall == null) return false;

            Vector3 pPos = _player != null ? _player.transform.position : Vector3.zero;
            float floor2Y = _mall.Floor2Y;
            float wellHalf = _mall.WellHalf;
            float mezOuter = _mall.MezOuter;

            // 1. Prefer registered 2F spawn points across Grand Court balconies, 9.2u corridor walkways & 8.5u rotunda rings!
            if (_mall.Floor2SpawnPoints != null && _mall.Floor2SpawnPoints.Count > 0)
            {
                int count = _mall.Floor2SpawnPoints.Count;
                if (allowAnywhereOnMall)
                {
                    for (int attempt = 0; attempt < 10; attempt++)
                    {
                        Vector3 basePt = _mall.Floor2SpawnPoints[UnityEngine.Random.Range(0, count)];
                        float jx = UnityEngine.Random.Range(-2.4f, 2.4f);
                        float jz = UnityEngine.Random.Range(-2.4f, 2.4f);
                        Vector2 res = _mall.ResolveWallsXZ(basePt.x + jx, basePt.z + jz, 0.75f, floor2Y);
                        float fy = _mall.SampleFloorHeight(res.x, res.y, out _, floor2Y);
                        if (fy >= floor2Y - 0.5f && _mall.IsWalkableOnFloor2(res.x, res.y))
                        {
                            result = new Vector3(res.x, fy, res.y);
                            return true;
                        }
                    }
                }
                else
                {
                    int bestF2 = -1;
                    float bestF2Score = float.MaxValue;
                    for (int k = 0; k < count; k++)
                    {
                        Vector3 pt = _mall.Floor2SpawnPoints[k];
                        float dx = pt.x - pPos.x;
                        float dz = pt.z - pPos.z;
                        float dSq = dx * dx + dz * dz;
                        if (dSq < 12f * 12f || dSq > 78f * 78f) continue;
                        float sc = dSq * UnityEngine.Random.Range(0.65f, 1.45f);
                        if (sc < bestF2Score)
                        {
                            bestF2Score = sc;
                            bestF2 = k;
                        }
                    }
                    if (bestF2 >= 0)
                    {
                        Vector3 pt = _mall.Floor2SpawnPoints[bestF2];
                        float jx = UnityEngine.Random.Range(-2.0f, 2.0f);
                        float jz = UnityEngine.Random.Range(-2.0f, 2.0f);
                        Vector2 res = _mall.ResolveWallsXZ(pt.x + jx, pt.z + jz, 0.75f, floor2Y);
                        float fy = _mall.SampleFloorHeight(res.x, res.y, out _, floor2Y);
                        if (fy >= floor2Y - 0.5f && _mall.IsWalkableOnFloor2(res.x, res.y))
                        {
                            result = new Vector3(res.x, fy, res.y);
                            return true;
                        }
                        result = pt;
                        return true;
                    }
                }
            }

            // 2. Fallback: sample directly onto the wide Grand Court 2F mezzanine ring!
            for (int tries = 0; tries < 8; tries++)
            {
                int side = UnityEngine.Random.Range(0, 4);
                float band = UnityEngine.Random.Range(wellHalf + 2.5f, Mathf.Max(wellHalf + 3.0f, mezOuter - 2.5f));
                float along = UnityEngine.Random.Range(-mezOuter + 3.5f, mezOuter - 3.5f);
                float sx = (side == 0) ? band : (side == 1 ? -band : along);
                float sz = (side == 2) ? band : (side == 3 ? -band : along);
                Vector2 res = _mall.ResolveWallsXZ(sx, sz, 0.8f, floor2Y);
                float fy = _mall.SampleFloorHeight(res.x, res.y, out _, floor2Y);
                float dx = res.x - pPos.x;
                float dz = res.y - pPos.z;
                if (fy >= floor2Y - 0.5f && (allowAnywhereOnMall || (dx * dx + dz * dz) > 12f * 12f))
                {
                    result = new Vector3(res.x, fy, res.y);
                    return true;
                }
            }

            return false;
        }

        private Vector3 PickSpawnPosition()
        {
            Vector3 pPos = _player.transform.position;
            float floor2Y = _mall != null ? _mall.Floor2Y : 14.5f;
            bool playerOnFloor2 = pPos.y >= floor2Y - 1.5f;

            float minR = RomeroCfg != null ? RomeroCfg.zoneSpawnRadiusMin : 24f;
            float maxR = RomeroCfg != null ? RomeroCfg.zoneSpawnRadiusMax : 44f;

            // Spec 022: Route ~25% of wave spawns to Floor 2 (ramping to ~55% when the player is on Floor 2!)
            float floor2Chance = playerOnFloor2 ? 0.55f : 0.25f;
            if (UnityEngine.Random.value < floor2Chance)
            {
                if (TryPickFloor2SpawnPosition(allowAnywhereOnMall: false, out Vector3 f2Pos))
                {
                    return f2Pos;
                }
                if (TryPickFloor2SpawnPosition(allowAnywhereOnMall: true, out Vector3 f2AnyPos))
                {
                    return f2AnyPos;
                }
            }

            // When exterior doors are open, regularly spawn shamblers out in the sunlit daytime parking lot so they walk INTO the mall!
            if (DoorsBreached > 0 && _mall != null && _mall.GlassDoors != null && UnityEngine.Random.value < 0.36f)
            {
                var openDoors = new List<GlassDoorInfo>(4);
                for (int d = 0; d < _mall.GlassDoors.Count; d++)
                    if (_mall.GlassDoors[d].IsOpen) openDoors.Add(_mall.GlassDoors[d]);
                if (openDoors.Count > 0)
                {
                    var chosenDoor = openDoors[UnityEngine.Random.Range(0, openDoors.Count)];
                    Vector3 outward = -chosenDoor.InwardNormal;
                    Vector3 tangent = new Vector3(-chosenDoor.InwardNormal.z, 0f, chosenDoor.InwardNormal.x);
                    float lat = UnityEngine.Random.Range(-chosenDoor.DoorWidth * 0.44f, chosenDoor.DoorWidth * 0.44f);
                    float outDist = UnityEngine.Random.Range(4.0f, 13.5f);
                    Vector3 extPos = chosenDoor.DoorCenter + outward * outDist + tangent * lat;
                    return new Vector3(extPos.x, 0f, extPos.z);
                }
            }

            // Zone-aware ring around the player's current mall wing/zone so crowds steadily close in!
            for (int tries = 0; tries < 14; tries++)
            {
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                float dist = UnityEngine.Random.Range(minR, maxR);
                Vector3 candidate = new Vector3(pPos.x + Mathf.Cos(angle) * dist, 0f, pPos.z + Mathf.Sin(angle) * dist);
                Vector2 resolved = _mall.ResolveWallsXZ(candidate.x, candidate.z, 0.8f, 0f);
                if (!_mall.IsPointInsideMallInterior(resolved.x, resolved.y, -0.5f)) continue;
                float dx = resolved.x - pPos.x;
                float dz = resolved.y - pPos.z;
                if (dx * dx + dz * dz > 16f * 16f)
                {
                    return new Vector3(resolved.x, 0f, resolved.y);
                }
            }

            // Fallback: pick among the closest offscreen mall spawn points to the player
            var pts = _mall.ZombieSpawnPoints;
            if (pts != null && pts.Count > 0)
            {
                int bestIdx = UnityEngine.Random.Range(0, pts.Count);
                float bestScore = float.MaxValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 pt = pts[i];
                    float dSq = (pt.x - pPos.x) * (pt.x - pPos.x) + (pt.z - pPos.z) * (pt.z - pPos.z);
                    if (dSq < 15f * 15f) continue;
                    float jittered = dSq * UnityEngine.Random.Range(0.75f, 1.35f);
                    if (jittered < bestScore)
                    {
                        bestScore = jittered;
                        bestIdx = i;
                    }
                }
                return pts[bestIdx];
            }
            return new Vector3(32f, 0f, 0f);
        }

        private int FindFreeSlot()
        {
            for (int i = 0; i < MaxZombies; i++)
                if (!Zombies[i].Alive) return i;
            return -1;
        }

        private void RebuildSpatialHash()
        {
            foreach (var kv in _spatialGrid)
            {
                kv.Value.Clear();
                _listPool.Push(kv.Value);
            }
            _spatialGrid.Clear();

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                long key = CellKey(Zombies[i].Position.x, Zombies[i].Position.z);
                if (!_spatialGrid.TryGetValue(key, out var list))
                {
                    list = _listPool.Count > 0 ? _listPool.Pop() : new List<int>(16);
                    _spatialGrid[key] = list;
                }
                list.Add(i);
            }
        }

        private static long CellKey(float x, float z)
        {
            int cx = Mathf.FloorToInt(x / CellSize);
            int cz = Mathf.FloorToInt(z / CellSize);
            return ((long)cx << 32) ^ (uint)cz;
        }

        private Vector2 ComputeAtriumDiveDir(Vector3 pos, Vector2 moveDir)
        {
            // 1. If on a Circular Rotunda 2F perimeter ring balcony, dive radially inward toward rotunda center!
            if (_mall != null && _mall.Rotundas != null)
            {
                for (int r = 0; r < _mall.Rotundas.Count; r++)
                {
                    var rot = _mall.Rotundas[r];
                    float dx = rot.Center.x - pos.x;
                    float dz = rot.Center.z - pos.z;
                    float distSq = dx * dx + dz * dz;
                    float maxR = rot.Radius + 2.5f;
                    if (distSq <= maxR * maxR && distSq > 1.0f)
                    {
                        Vector2 radIn = new Vector2(dx, dz).normalized;
                        Vector2 mix = radIn * 0.80f + moveDir * 0.20f;
                        return mix.sqrMagnitude > 0.001f ? mix.normalized : radIn;
                    }
                }
            }

            // 2. If on Grand Court 2F mezzanine, dive inward toward central atrium well
            float wellHalf = _mall != null ? _mall.WellHalf : 25.0f;
            float mezOuter = _mall != null ? _mall.MezOuter : 41.0f;
            float ax = Mathf.Abs(pos.x);
            float az = Mathf.Abs(pos.z);
            if (ax <= mezOuter + 1.5f && az <= mezOuter + 1.5f)
            {
                Vector2 inward;
                float edge = wellHalf - 0.8f;
                float span = wellHalf - 0.2f;
                if (ax >= edge && az < span)
                    inward = new Vector2(-Mathf.Sign(pos.x), 0f);
                else if (az >= edge && ax < span)
                    inward = new Vector2(0f, -Mathf.Sign(pos.z));
                else
                {
                    inward = new Vector2(-pos.x, -pos.z);
                    if (inward.sqrMagnitude > 0.001f) inward.Normalize();
                    else inward = Vector2.down;
                }
                Vector2 blended = inward * 0.75f + moveDir * 0.25f;
                return blended.sqrMagnitude > 0.001f ? blended.normalized : inward;
            }

            // 3. Otherwise on a 2F corridor-perimeter balcony walkway: dive inward toward the open corridor centerline!
            Vector2 corridorIn = moveDir.sqrMagnitude > 0.001f ? moveDir.normalized : Vector2.down;
            if (_mall != null)
            {
                // Probe 2.2u left/right/up/down for the drop-off into open Floor 1 well
                Vector2[] dirs = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
                for (int d = 0; d < dirs.Length; d++)
                {
                    float tx = pos.x + dirs[d].x * 2.4f;
                    float tz = pos.z + dirs[d].y * 2.4f;
                    if (!_mall.IsWalkableOnFloor2(tx, tz) && _mall.IsPointInsideMallInterior(tx, tz, -0.5f))
                    {
                        corridorIn = dirs[d];
                        break;
                    }
                }
            }
            Vector2 cBlend = corridorIn * 0.80f + moveDir * 0.20f;
            return cBlend.sqrMagnitude > 0.001f ? cBlend.normalized : corridorIn;
        }

        private void UpdateMastermindAuras()
        {
            _mastermindPositions.Clear();
            for (int i = 0; i < MaxZombies; i++)
            {
                if (Zombies[i].Alive && Zombies[i].IsMastermind)
                {
                    _mastermindPositions.Add(Zombies[i].Position);
                }
            }
            ActiveMastermindCount = _mastermindPositions.Count;

            int buffed = 0;
            float auraR = PacingCfg != null ? PacingCfg.mastermindAuraRadius : 18.0f;
            float auraRSq = auraR * auraR;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];
                if (z.IsMastermind || ActiveMastermindCount == 0)
                {
                    z.IsMastermindBuffed = false;
                    continue;
                }
                bool inAura = false;
                for (int m = 0; m < _mastermindPositions.Count; m++)
                {
                    Vector3 mp = _mastermindPositions[m];
                    if (Mathf.Abs(z.Position.y - mp.y) > 5.5f) continue;
                    float dx = z.Position.x - mp.x;
                    float dz = z.Position.z - mp.z;
                    if (dx * dx + dz * dz <= auraRSq)
                    {
                        inAura = true;
                        break;
                    }
                }
                z.IsMastermindBuffed = inAura;
                if (inAura) buffed++;
            }
            BuffedZombieCount = buffed;
        }

        private void UpdateZombies(float dt)
        {
            const float zombieGravity = 26f;
            Vector3 p1Pos = _player.transform.position;
            bool p1Alive = !_player.IsDowned;
            bool p2Alive = IsCoopActive && !_coopPartner.IsDowned;
            Vector3 p2Pos = p2Alive ? _coopPartner.transform.position : p1Pos;
            float floor2Y = _mall != null ? _mall.Floor2Y : 14.5f;
            bool anyPlayerOnFloor1 = (p1Alive && p1Pos.y < (floor2Y - 2.0f)) || (p2Alive && p2Pos.y < (floor2Y - 2.0f));
            float shambleFreq = RomeroCfg != null ? RomeroCfg.shamblingFreqScale : 1.65f;

            float elapsed = _stats != null ? _stats.ElapsedTime : 0f;
            float paceSpeedMult = (PacingCfg != null ? PacingCfg.ComputeSpeedMult(elapsed) : 1.0f) * StageSpeedMult * ShiftTierSpeedMult;
            float flankMax = PacingCfg != null ? PacingCfg.flankAngleMaxRad : 0.85f;
            float flankMinDist = PacingCfg != null ? PacingCfg.flankMinDist : 4.5f;
            float flankDrift = PacingCfg != null ? PacingCfg.flankDriftSpeed : 0.55f;
            float auraSpeedBonus = PacingCfg != null ? PacingCfg.mastermindAuraSpeedBonus : 0.45f;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];

                if (z.HitFlash > 0f) z.HitFlash = Mathf.Max(0f, z.HitFlash - dt * 5.5f);
                if (z.StumbleTimer > 0f) z.StumbleTimer = Mathf.Max(0f, z.StumbleTimer - dt);
                if (z.StumbleCooldown > 0f) z.StumbleCooldown = Mathf.Max(0f, z.StumbleCooldown - dt);
                z.WobblePhase += dt * (z.Speed * paceSpeedMult * (z.FallingFrom2F ? 4.8f : shambleFreq));
                z.FlankPhase += dt * (flankDrift + (i % 7) * 0.045f);

                // 2-Floor Flow-field steering targeting the nearest living player (P1 or P2)!
                Vector3 targetPos = GetNearestLivingPlayerPos(z.Position);
                Vector3 toPlayer = targetPos - z.Position;
                float distToPlayer = new Vector2(toPlayer.x, toPlayer.z).magnitude;
                bool sameFloor = Mathf.Abs(targetPos.y - z.Position.y) < 3.0f;

                Vector2 moveDir;
                if (distToPlayer < 7.5f && sameFloor)
                {
                    moveDir = distToPlayer > 0.01f ? new Vector2(toPlayer.x / distToPlayer, toPlayer.z / distToPlayer) : Vector2.zero;
                }
                else
                {
                    Vector2 flow = _navGrid.SampleFlow(z.Position.x, z.Position.z, z.Position.y);
                    if (flow.sqrMagnitude < 0.01f)
                        moveDir = distToPlayer > 0.01f ? new Vector2(toPlayer.x / distToPlayer, toPlayer.z / distToPlayer) : Vector2.zero;
                    else
                        moveDir = flow;
                }

                // SWARMY FLANKING AI (spec 020): fan out wide across corridors/rotundas to encircle instead of conga-lining!
                if (!z.FallingFrom2F && !z.IsMastermind && distToPlayer > flankMinDist && moveDir.sqrMagnitude > 0.001f)
                {
                    float flankWeight = Mathf.Clamp01((distToPlayer - flankMinDist) / 7.5f);
                    float driftAngle = Mathf.Clamp(z.FlankAngle + Mathf.Sin(z.FlankPhase) * 0.28f, -flankMax, flankMax);
                    float weaveNoise = Mathf.Sin(z.WobblePhase * 0.55f + z.FlankPhase) * 0.14f;
                    float totalRot = (driftAngle + weaveNoise) * flankWeight;
                    float cRot = Mathf.Cos(totalRot);
                    float sRot = Mathf.Sin(totalRot);
                    moveDir = new Vector2(
                        moveDir.x * cRot - moveDir.y * sRot,
                        moveDir.x * sRot + moveDir.y * cRot);
                }

                // Update normalized XZ FacingDir for directional shield/cart mitigation & visual orientation
                if (z.TelegraphTimer > 0f && z.Archetype == ZombieArchetype.CartPusher && z.TelegraphDir.sqrMagnitude > 0.01f)
                {
                    z.FacingDir = z.TelegraphDir;
                }
                else if (distToPlayer > 0.05f && sameFloor)
                {
                    Vector3 desiredFace = new Vector3(toPlayer.x / distToPlayer, 0f, toPlayer.z / distToPlayer);
                    z.FacingDir = Vector3.Slerp(z.FacingDir.sqrMagnitude > 0.01f ? z.FacingDir : desiredFace, desiredFace, Mathf.Clamp01(dt * 7.5f));
                    z.FacingDir.y = 0f;
                    if (z.FacingDir.sqrMagnitude > 0.001f) z.FacingDir.Normalize();
                }
                else if (moveDir.sqrMagnitude > 0.01f)
                {
                    Vector3 desiredFace = new Vector3(moveDir.x, 0f, moveDir.y).normalized;
                    z.FacingDir = Vector3.Slerp(z.FacingDir.sqrMagnitude > 0.01f ? z.FacingDir : desiredFace, desiredFace, Mathf.Clamp01(dt * 6.5f));
                    z.FacingDir.y = 0f;
                    if (z.FacingDir.sqrMagnitude > 0.001f) z.FacingDir.Normalize();
                }

                // Speed multipliers: 10-min pacing * Stage multiplier + Mastermind aura (+45%) + bosses/elites/stumble
                float speedMult = paceSpeedMult;
                if (z.IsMastermindBuffed)
                {
                    speedMult *= (1f + auraSpeedBonus);
                }
                if (z.IsBoss)
                {
                    z.AbilityTimer -= dt;
                    if (z.AbilityTimer <= 0f)
                    {
                        if (z.IsStageBoss)
                        {
                            switch (z.Kind)
                            {
                                case ZombieKind.StageBossMallManager:
                                    // 0.85s crimson-gold telegraph -> Megaphone shockwave roar!
                                    z.AbilityTimer = 4.6f;
                                    SpawnBossAttackTelegraph(i, z.Kind, z.Position, 11.0f, z.Damage * 0.72f, 12.5f, new Color(1.00f, 0.78f, 0.16f), requiresGrounded: false, shockwaveDuration: 0.62f, followOwner: true);
                                    break;
                                case ZombieKind.StageBossMegaSanta:
                                    // 0.85s crimson-gold target rings -> Festive explosive gift-box bombs!
                                    z.AbilityTimer = 4.4f;
                                    z.KnockVel += new Vector3(moveDir.x, 0f, moveDir.y) * 5.0f;
                                    SpawnMegaSantaTelegraphs(i, z.Damage * 0.85f);
                                    break;
                                case ZombieKind.StageBossMaintenanceColossus:
                                    // 0.85s crimson-gold telegraph -> Heavy boiler ground-slam shockwave (hoppable!)
                                    z.AbilityTimer = 4.8f;
                                    SpawnBossAttackTelegraph(i, z.Kind, z.Position, 13.0f, z.Damage * 0.80f, 15.0f, new Color(0.24f, 0.94f, 0.84f), requiresGrounded: true, shockwaveDuration: 0.72f, followOwner: true);
                                    break;
                                case ZombieKind.StageBossShiftWarden:
                                    // 0.85s crimson-gold telegraph -> Armored overlord vault-shockwave + lunge!
                                    z.AbilityTimer = 4.1f;
                                    SpawnBossAttackTelegraph(i, z.Kind, z.Position, 12.0f, z.Damage * 0.82f, 14.0f, new Color(1.00f, 0.86f, 0.22f), requiresGrounded: false, shockwaveDuration: 0.60f, followOwner: true);
                                    break;
                                default:
                                    z.AbilityTimer = 4.4f;
                                    z.KnockVel += new Vector3(moveDir.x, 0f, moveDir.y) * 8.0f;
                                    break;
                            }
                        }
                        else
                        {
                            z.AbilityTimer = z.IsMastermind ? 3.8f : 4.6f;
                            z.KnockVel += new Vector3(moveDir.x, 0f, moveDir.y) * (z.IsMastermind ? 8.5f : 7.5f);
                        }
                    }
                }
                else if (z.Archetype == ZombieArchetype.CartPusher)
                {
                    if (z.CartRecoverTimer > 0f)
                    {
                        z.CartRecoverTimer = Mathf.Max(0f, z.CartRecoverTimer - dt);
                    }
                    if (z.TelegraphTimer > 0f)
                    {
                        // 0.7s wheel-squeak windup telegraph before straight rolling cart lunge!
                        speedMult *= 0.18f;
                        z.TelegraphTimer -= dt;
                        if (z.TelegraphTimer <= 0f)
                        {
                            z.TelegraphTimer = 0f;
                            SpawnRollingCartLunge(z.Position, z.TelegraphDir);
                            z.CartRecoverTimer = 2.4f;
                            z.AbilityTimer = ZombieController.CartPusherCooldownSec;
                            AudioSynth.Instance?.PlayPropClatter(0.80f);
                        }
                    }
                    else if (z.CartIntact && z.CartRecoverTimer <= 0f && !z.FallingFrom2F && sameFloor)
                    {
                        z.AbilityTimer -= dt;
                        if (z.AbilityTimer <= 0f && distToPlayer >= 6.0f && distToPlayer <= 15.0f)
                        {
                            Vector3 lungeDir = new Vector3(toPlayer.x / distToPlayer, 0f, toPlayer.z / distToPlayer);
                            if (HasOpenCartLane(z.Position, lungeDir))
                            {
                                z.TelegraphTimer = ZombieController.CartPusherTelegraphSec;
                                z.TelegraphMax = ZombieController.CartPusherTelegraphSec;
                                z.TelegraphDir = lungeDir;
                                z.FacingDir = lungeDir;
                                AudioSynth.Instance?.PlayCartSqueak();
                            }
                            else
                            {
                                z.AbilityTimer = 1.2f;
                            }
                        }
                    }
                }
                else if (z.Archetype == ZombieArchetype.FryerBrute)
                {
                    if (z.TelegraphTimer > 0f)
                    {
                        // 0.8s sizzling amber telegraph before splashing a 3.0u Sizzling Fryer Grease Pool!
                        speedMult *= 0.22f;
                        z.TelegraphTimer -= dt;
                        if (z.TelegraphTimer <= 0f)
                        {
                            z.TelegraphTimer = 0f;
                            SpawnGreasePool(z.Position);
                            z.AbilityTimer = ZombieController.FryerBruteCooldownSec;
                            AudioSynth.Instance?.PlaySoapSplash();
                        }
                    }
                    else if (!z.FallingFrom2F && sameFloor)
                    {
                        z.AbilityTimer -= dt;
                        if (z.AbilityTimer <= 0f && distToPlayer <= 9.0f)
                        {
                            z.TelegraphTimer = ZombieController.FryerBruteTelegraphSec;
                            z.TelegraphMax = ZombieController.FryerBruteTelegraphSec;
                        }
                    }
                }
                else if (z.FallingFrom2F)
                {
                    speedMult = 0.25f;
                }
                else if (z.StumbleTimer > 0f)
                {
                    speedMult *= 0.55f;
                }

                // Stronger Boids separation via spatial hash (skip while diving through mid-air!)
                Vector2 sep = z.FallingFrom2F ? Vector2.zero : ComputeSeparation(i, z.Position.x, z.Position.z, z.Radius);

                float prevX = z.Position.x;
                float prevZ = z.Position.z;
                z.Position.x += (moveDir.x * z.Speed * speedMult + sep.x + z.KnockVel.x) * dt;
                z.Position.z += (moveDir.y * z.Speed * speedMult + sep.y + z.KnockVel.z) * dt;
                bool slidingInGrease = !z.FallingFrom2F && ActiveGreasePoolsCount > 0 && z.KnockVel.sqrMagnitude > 1.2f && IsStandingInGreasePool(z.Position);
                float knockDrag = z.FallingFrom2F ? 1.6f : (slidingInGrease ? 3.2f : 9f);
                z.KnockVel = Vector3.Lerp(z.KnockVel, Vector3.zero, Mathf.Clamp01(knockDrag * dt));

                // Shambling Romero zombies gently bump & tip Food Court chairs/tables/trash cans without getting stuck!
                if (!z.FallingFrom2F && _mall != null && _mall.PhysicsProps.Count > 0)
                {
                    Vector3 zVel = new Vector3(moveDir.x * z.Speed * speedMult + z.KnockVel.x, 0f, moveDir.y * z.Speed * speedMult + z.KnockVel.z);
                    _mall.TryZombieBumpPhysicsProps(z.Position, zVel, z.Radius, z.IsBoss ? 2.2f : 1.0f);
                }

                bool ignoreLowObstacles = !z.IsBoss && z.StumbleTimer > 0f;
                bool ignoreRailings = !z.IsBoss && z.FallingFrom2F;
                Vector2 resolved = _mall.ResolveWallsXZ(
                    z.Position.x,
                    z.Position.z,
                    z.Radius,
                    z.Position.y,
                    ignoreLowObstacles,
                    ignoreRailings,
                    out bool hitLowObstacle,
                    out bool hitRailing);
                z.Position.x = resolved.x;
                z.Position.z = resolved.y;

                // Regular zombies clumsily stumble-clamber over low Floor 1 obstacles (fountain rim & planters)
                if (hitLowObstacle && !z.IsBoss && !z.FallingFrom2F && z.StumbleCooldown <= 0f && z.Position.y < 1.5f)
                {
                    z.StumbleTimer = 0.52f;
                    z.StumbleCooldown = 1.1f;
                    z.VerticalVel = 5.4f;
                }

                // ~1/3 RailingDiver regular zombies dumbly tumble straight over 2F railings & splat on Floor 1 impact!
                if (hitRailing && !z.IsBoss && z.RailingDiver && !z.FallingFrom2F && z.Position.y >= (floor2Y - 1.0f) && anyPlayerOnFloor1)
                {
                    z.FallingFrom2F = true;
                    z.StumbleTimer = 0.9f;
                    z.VerticalVel = 3.2f;
                    Vector2 diveDir = ComputeAtriumDiveDir(z.Position, moveDir);
                    z.KnockVel = new Vector3(diveDir.x * 6.8f, 0f, diveDir.y * 6.8f);
                }

                float floorY = _mall.SampleFloorHeight(z.Position.x, z.Position.z, out _, z.Position.y);

                if (z.FallingFrom2F || z.VerticalVel != 0f || z.Position.y > floorY + 0.45f)
                {
                    z.VerticalVel -= zombieGravity * dt;
                    z.Position.y += z.VerticalVel * dt;

                    if (z.Position.y <= floorY)
                    {
                        if (z.FallingFrom2F && floorY < 1.5f)
                        {
                            // Instant cartoon pancake SPLAT death on Floor 1 impact!
                            Vector3 splatPos = new Vector3(z.Position.x, floorY, z.Position.z);
                            int xp = z.Kind == ZombieKind.MallCop ? 10 : 4;
                            float splatScale = z.Scale;

                            z.Alive = false;
                            z.FallingFrom2F = false;
                            z.VerticalVel = 0f;
                            AliveCount = Mathf.Max(0, AliveCount - 1);
                            _stats.Kills++;
                            AudioSynth.Instance?.PlayBigSplat();
                            SpawnSplatDecal(splatPos, splatScale);
                            SpawnBloodDecal(splatPos, splatScale * 1.15f, Vector3.zero);
                            SpawnFlyingAccessory(splatPos, Vector3.zero, z.Kind, splatScale);
                            OnFloor2Splat?.Invoke(splatPos);
                            OnZombieKilled?.Invoke(splatPos, xp, false);
                            continue;
                        }

                        z.Position.y = floorY;
                        z.VerticalVel = 0f;
                        if (z.FallingFrom2F && z.StumbleTimer <= 0f)
                        {
                            z.FallingFrom2F = false;
                        }
                    }
                }
                else
                {
                    z.Position.y = floorY;
                    z.VerticalVel = 0f;

                    // Track bloody footprints when grounded zombies walk through wet blood puddles!
                    float stepDx = z.Position.x - prevX;
                    float stepDz = z.Position.z - prevZ;
                    float stepLen = Mathf.Sqrt(stepDx * stepDx + stepDz * stepDz);
                    if (stepLen > 0.005f)
                    {
                        if (z.BloodySteps <= 0 && ((i + Time.frameCount) & 3) == 0 && IsStandingInBloodPuddle(z.Position))
                        {
                            z.BloodySteps = UnityEngine.Random.Range(4, 7);
                            z.StepDistAccum = 0f;
                        }
                        if (z.BloodySteps > 0)
                        {
                            z.StepDistAccum += stepLen;
                            if (z.StepDistAccum >= 0.92f)
                            {
                                z.StepDistAccum = 0f;
                                float yaw = Mathf.Atan2(stepDx, stepDz) * Mathf.Rad2Deg;
                                float alpha = Mathf.Clamp(0.24f + z.BloodySteps * 0.11f, 0.22f, 0.85f);
                                StampBloodFootprint(z.Position, yaw, z.NextFootSide, z.Scale * 0.92f, alpha, isZombie: true);
                                z.NextFootSide = (sbyte)(z.NextFootSide >= 0 ? -1 : 1);
                                z.BloodySteps--;
                            }
                        }
                    }
                }

                // Player contact damage (checks both living P1 and living P2; skips downed/airborne/rammed!)
                float contactDist = z.Radius + 0.58f;
                float contactDistSq = contactDist * contactDist;
                bool recentlyRammed = (Time.time - _lastRamTimes[i]) < 0.35f;
                if (!z.FallingFrom2F && !recentlyRammed)
                {
                    if (p1Alive)
                    {
                        float d1x = p1Pos.x - z.Position.x;
                        float d1z = p1Pos.z - z.Position.z;
                        float dy1 = p1Pos.y - z.Position.y;
                        if ((d1x * d1x + d1z * d1z) < contactDistSq && dy1 > -1.8f && dy1 < z.Scale * 1.45f)
                        {
                            Vector3 pushDir = new Vector3(d1x, 0f, d1z);
                            if (_player.TryTakeDamage(z.Damage, pushDir, out float thorns))
                            {
                                if (thorns > 0f) DamageZombie(i, thorns, -pushDir.normalized * 8f, false);
                                if (_stats.Character.id == CharacterId.SargeantSlaw)
                                {
                                    DamageInRadius(p1Pos, 5.5f, 18f + thorns, 11f, false);
                                }
                            }
                        }
                    }

                    if (p2Alive)
                    {
                        float d2x = p2Pos.x - z.Position.x;
                        float d2z = p2Pos.z - z.Position.z;
                        float dy2 = p2Pos.y - z.Position.y;
                        if ((d2x * d2x + d2z * d2z) < contactDistSq && dy2 > -1.8f && dy2 < z.Scale * 1.45f)
                        {
                            Vector3 pushDir2 = new Vector3(d2x, 0f, d2z);
                            if (_coopPartner.TryTakeDamage(z.Damage, pushDir2, out float thorns2))
                            {
                                if (thorns2 > 0f) DamageZombie(i, thorns2, -pushDir2.normalized * 8f, false);
                                if (_stats.Character.id == CharacterId.SargeantSlaw)
                                {
                                    DamageInRadius(p2Pos, 5.5f, 18f + thorns2, 11f, false);
                                }
                            }
                        }
                    }
                }
            }
        }

        private Vector2 ComputeSeparation(int selfIdx, float x, float z, float radius)
        {
            int cx = Mathf.FloorToInt(x / CellSize);
            int cz = Mathf.FloorToInt(z / CellSize);
            float sx = 0f, sz = 0f;
            int checkedCount = 0;
            float sepMinR = PacingCfg != null ? PacingCfg.separationRadius : 1.70f;
            float sepStr = PacingCfg != null ? PacingCfg.separationStrength : 10.5f;

            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    long key = ((long)(cx + dx) << 32) ^ (uint)(cz + dz);
                    if (!_spatialGrid.TryGetValue(key, out var list)) continue;
                    for (int k = 0; k < list.Count && checkedCount < 14; k++)
                    {
                        int other = list[k];
                        if (other == selfIdx) continue;
                        checkedCount++;
                        float ox = x - Zombies[other].Position.x;
                        float oz = z - Zombies[other].Position.z;
                        float minDist = Mathf.Max(radius + Zombies[other].Radius, sepMinR);
                        float dSq = ox * ox + oz * oz;
                        if (dSq > 0.0001f && dSq < minDist * minDist)
                        {
                            float d = Mathf.Sqrt(dSq);
                            float falloff = (minDist - d) / minDist;
                            float push = falloff * (0.45f + 0.55f * falloff) * sepStr;
                            sx += (ox / d) * push;
                            sz += (oz / d) * push;
                        }
                    }
                }
            }
            return new Vector2(sx, sz);
        }

        public int FindNearestZombie(Vector3 pos, float maxRange, int excludeIdx = -1)
        {
            int best = -1;
            float bestSq = maxRange * maxRange;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive || i == excludeIdx) continue;
                float dx = Zombies[i].Position.x - pos.x;
                float dz = Zombies[i].Position.z - pos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = i;
                }
            }
            return best;
        }

        public void DamageInRadius(
            Vector3 center,
            float radius,
            float baseDmg,
            float knockback,
            bool canProcItems = true,
            ZombieDamageFlags damageFlags = ZombieDamageFlags.None,
            float? highGroundShooterY = null)
        {
            float rSq = radius * radius;
            float floor2Y = _mall != null ? _mall.Floor2Y : 14.5f;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                float dx = Zombies[i].Position.x - center.x;
                float dz = Zombies[i].Position.z - center.z;
                if (dx * dx + dz * dz <= rSq)
                {
                    bool isHighGround = highGroundShooterY.HasValue &&
                        highGroundShooterY.Value >= (floor2Y - 2.0f) &&
                        Zombies[i].Position.y < (floor2Y - 4.0f);
                    float effDmg = isHighGround ? baseDmg * 1.15f : baseDmg;
                    Vector3 kb = new Vector3(dx, 0f, dz).normalized * knockback;
                    DamageZombie(i, effDmg, kb, canProcItems, damageFlags, center, isHighGround);
                }
            }
        }

        /// <summary>
        /// Wave K (Spec 036): Instantly shatters all Riot Cop polycarbonate shields within blast radius
        /// (used by explosive Propane Grill Tanks!).
        /// </summary>
        public int ShatterRiotShieldsInRadius(Vector3 center, float radius)
        {
            float rSq = radius * radius;
            int shattered = 0;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];
                if (z.Archetype != ZombieArchetype.RiotCop || !z.ShieldIntact) continue;
                if (Mathf.Abs(z.Position.y - center.y) > 3.0f) continue;

                float dx = z.Position.x - center.x;
                float dz = z.Position.z - center.z;
                if (dx * dx + dz * dz <= rSq)
                {
                    z.ShieldIntact = false;
                    Vector3 outDir = new Vector3(dx, 0f, dz);
                    if (outDir.sqrMagnitude < 0.001f) outDir = Vector3.forward;
                    outDir.Normalize();
                    Vector3 shardPos = z.Position + Vector3.up * (1.0f * z.Scale) + z.FacingDir * 0.65f;
                    SpawnEliteSparkBurst(shardPos, outDir, 16, new Color(0.42f, 0.84f, 1.00f));
                    SpawnEliteSparkBurst(shardPos, -outDir, 8, new Color(1.00f, 0.82f, 0.18f));
                    shattered++;
                }
            }
            if (shattered > 0)
            {
                AudioSynth.Instance?.PlayShieldShatter();
            }
            return shattered;
        }

        /// <summary>
        /// Wave K (Spec 036): Mop-Bucket Lou soapy slide splash — visibly slips, knocks & tumbles nearby zombies!
        /// </summary>
        public int ApplySoapSlipInRadius(Vector3 center, float radius, float baseDmg, float knockback)
        {
            float rSq = radius * radius;
            int slipped = 0;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                if (Mathf.Abs(Zombies[i].Position.y - center.y) > 2.4f) continue;
                float dx = Zombies[i].Position.x - center.x;
                float dz = Zombies[i].Position.z - center.z;
                if (dx * dx + dz * dz <= rSq)
                {
                    Vector3 outDir = new Vector3(dx, 0f, dz);
                    if (outDir.sqrMagnitude < 0.001f) outDir = Vector3.forward;
                    outDir.Normalize();
                    // Add lateral slip spin impulse + momentary wobble flash
                    Vector3 slipSide = new Vector3(-outDir.z, 0f, outDir.x) * ((i % 2 == 0) ? 1f : -1f);
                    Zombies[i].KnockVel += (outDir * knockback + slipSide * (knockback * 0.42f));
                    Zombies[i].AttackCooldown = Mathf.Max(Zombies[i].AttackCooldown, 0.65f);
                    DamageZombie(i, baseDmg, outDir * (knockback * 0.35f), canProcItems: false, ZombieDamageFlags.Melee, center);
                    slipped++;
                }
            }
            return slipped;
        }

        public bool DamageZombie(
            int idx,
            float baseDmg,
            Vector3 knockImpulse,
            bool canProcItems = true,
            ZombieDamageFlags damageFlags = ZombieDamageFlags.Bullet,
            Vector3? impactOrigin = null,
            bool isHighGround = false)
        {
            if (idx < 0 || idx >= MaxZombies || !Zombies[idx].Alive) return false;
            ref var z = ref Zombies[idx];

            // Compute directional impact vector (travel direction of attack -> zombie)
            Vector3 impactDir = Vector3.zero;
            if (impactOrigin.HasValue)
            {
                impactDir = new Vector3(z.Position.x - impactOrigin.Value.x, 0f, z.Position.z - impactOrigin.Value.z);
            }
            if (impactDir.sqrMagnitude < 0.001f)
            {
                impactDir = new Vector3(knockImpulse.x, 0f, knockImpulse.z);
            }
            if (impactDir.sqrMagnitude < 0.001f && _player != null)
            {
                impactDir = new Vector3(z.Position.x - _player.transform.position.x, 0f, z.Position.z - _player.transform.position.z);
            }
            if (impactDir.sqrMagnitude > 0.001f) impactDir.Normalize();
            else impactDir = Vector3.forward;

            // Spec 031 directional shield/cart bumper mitigation, 1.25x flank backstab crit & shield-breaker counterplay!
            ZombieController.EvaluateDirectionalHit(
                in z,
                impactDir,
                damageFlags,
                out float eliteDirMult,
                out float kbResist,
                out bool isFlankCrit,
                out bool ricocheted,
                out bool shieldBreakerHit);

            bool isCrit = isFlankCrit || (UnityEngine.Random.value < _stats.CritChance);
            float mult = _stats.ComputeDamageMultiplier(!_player.IsGrounded, z.IsBoss || z.IsElite || z.Kind == ZombieKind.MallCop);
            float dmg = baseDmg * mult * (isCrit ? _stats.CritDamage : 1f) * eliteDirMult;

            // Mastermind psychic aura grants nearby zombies 35% damage reduction!
            if (z.IsMastermindBuffed)
            {
                float armor = PacingCfg != null ? Mathf.Clamp(PacingCfg.mastermindAuraArmor, 0f, 0.75f) : 0.35f;
                dmg *= (1f - armor);
            }

            z.Hp -= dmg;
            z.HitFlash = 1f;
            z.KnockVel += knockImpulse * kbResist * _stats.KnockbackMult;

            Vector3 hitOrigin = z.Position + Vector3.up * (0.95f * z.Scale);

            // Metallic/polycarbonate ricochet sparks & clink SFX on frontal Cart/Riot Shield block!
            if (ricocheted)
            {
                Vector3 sparkPos = hitOrigin + z.FacingDir * (0.55f * z.Scale);
                Color sparkCol = z.Archetype == ZombieArchetype.RiotCop
                    ? new Color(0.72f, 0.94f, 1.00f)
                    : new Color(1.00f, 0.90f, 0.42f);
                SpawnEliteSparkBurst(sparkPos, -impactDir, 7, sparkCol);
                AudioSynth.Instance?.PlayShieldClink();
            }

            // Shield Breaker permanent shatter when Riot Cop drops below 40% HP!
            if (z.Archetype == ZombieArchetype.RiotCop && z.ShieldIntact && shieldBreakerHit &&
                (z.Hp / Mathf.Max(1f, z.MaxHp)) < ZombieController.RiotCopShatterHpRatio)
            {
                z.ShieldIntact = false;
                Vector3 shardPos = hitOrigin + z.FacingDir * 0.65f;
                SpawnEliteSparkBurst(shardPos, impactDir, 14, new Color(0.42f, 0.84f, 1.00f));
                SpawnEliteSparkBurst(shardPos, -impactDir, 6, new Color(1.00f, 0.82f, 0.18f));
                AudioSynth.Instance?.PlayShieldShatter();
                if (_player != null) _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.16f);
            }

            // Directional juicy crimson blood droplet burst & directional floor splatter streak behind the zombie!
            Vector3 dmgPopupPos = hitOrigin + Vector3.up * 0.55f;
            OnDamageDealt?.Invoke(dmgPopupPos, dmg, isCrit);
            OnDamageDealtTagged?.Invoke(dmgPopupPos, dmg, isCrit, isHighGround);
            SpawnBloodBurst(hitOrigin, impactDir * Mathf.Max(5.5f, knockImpulse.magnitude), isCrit ? 9 : 5);
            if (UnityEngine.Random.value < 0.46f)
            {
                Vector3 hitSplatterPos = z.Position + impactDir * UnityEngine.Random.Range(0.35f, 1.15f);
                SpawnBloodDecal(hitSplatterPos, z.Scale * 0.64f, impactDir);
            }

            // Deep Fryer Oil item proc: explosive AoE splash!
            if (canProcItems && _stats.DeepFryerProcChance > 0f && UnityEngine.Random.value < _stats.DeepFryerProcChance)
            {
                DamageInRadius(z.Position, 3.8f, dmg * 0.65f, 4f, false, ZombieDamageFlags.Explosive);
            }

            // Wave K (Spec 036): Chef Buck signature warm golden cleaver-spark glint on heavy/crit hits!
            if (_stats.Character != null && _stats.Character.id == CharacterId.ChefBuck && (isCrit || dmg >= 44f))
            {
                OnChefBuckCleaverSpark?.Invoke(hitOrigin, impactDir);
            }

            // Nyx (EDGE LORD): Crits unleash a crackling violet-cyan electric shock-pulse damaging nearby zombies!
            if (isCrit && canProcItems && _stats.Character != null && _stats.Character.id == CharacterId.NyxGoth)
            {
                const float pulseRad = 4.2f;
                Vector3 pulsePos = z.Position;
                DamageInRadius(pulsePos, pulseRad, dmg * 0.45f, 6.5f, false, ZombieDamageFlags.Explosive);
                OnNyxCritPulse?.Invoke(pulsePos, pulseRad);
                AudioSynth.Instance?.PlayNyxPulse();
            }

            if (z.Hp <= 0f)
            {
                Vector3 deathPos = z.Position;
                float deathScale = z.Scale;
                bool wasBoss = z.IsBoss;
                bool wasStageBoss = z.IsStageBoss;
                int stageBossStageIdx = z.StageBossStageIndex;
                bool wasMastermind = z.IsMastermind;
                ZombieArchetype deadArchetype = z.Archetype;
                bool wasElite = ZombieController.IsMallElite(deadArchetype);
                bool hadAttachedCart = deadArchetype == ZombieArchetype.CartPusher && z.CartIntact && z.CartRecoverTimer <= 0f;
                Vector3 deadFacing = z.FacingDir;
                string bossName = z.DisplayName;
                int xp = wasStageBoss ? 95 : (wasMastermind ? 65 : (wasBoss ? 45 : (wasElite ? 12 : (z.Kind == ZombieKind.MallCop ? 10 : 4))));

                z.Alive = false;
                z.IsStageBoss = false;
                z.IsMastermind = false;
                z.IsMastermindBuffed = false;
                z.Archetype = ZombieArchetype.Normal;
                z.CartIntact = false;
                z.ShieldIntact = false;
                z.TelegraphTimer = 0f;
                AliveCount--;
                _stats.Kills++;
                AudioSynth.Instance?.PlaySplat();
                AudioSynth.Instance?.PlayKillCombo(isCrit, wasBoss || wasStageBoss || wasMastermind || wasElite);

                // Wave K (Spec 036): Nyx crackling violet-cyan electric crit shock-ring arcs outward around her on critical kills!
                if (isCrit && _player != null && _stats.Character != null && _stats.Character.id == CharacterId.NyxGoth)
                {
                    OnNyxCritPulse?.Invoke(_player.transform.position, 4.4f);
                }

                // Spec 031 Elite death reactions!
                if (hadAttachedCart)
                {
                    SpawnDecoupledCart(deathPos, deadFacing, impactDir);
                }
                else if (deadArchetype == ZombieArchetype.FryerBrute)
                {
                    // Fryer Brute ALWAYS splashes a temporary 3.0u Sizzling Fryer Grease Pool on death!
                    SpawnGreasePool(deathPos);
                }

                // Big directional crimson blood fountain + organic multi-lobe oozing puddle + directional impact streaks!
                SpawnBloodBurst(deathPos + Vector3.up * (0.95f * deathScale), impactDir * Mathf.Max(7.5f, knockImpulse.magnitude * 1.2f), wasBoss ? 22 : (wasElite ? 17 : 13));
                SpawnBloodDecal(deathPos + impactDir * (0.38f * deathScale), deathScale * (wasBoss ? 1.95f : 1.24f), impactDir);
                // Pop off a tumbling 3D mall zombie accessory (baseball cap, crooked tie, sunglasses, or shopping bag — Spec 029!)
                SpawnFlyingAccessory(deathPos, impactDir, z.Kind, deathScale);
                if (wasBoss || wasElite) SpawnFlyingAccessory(deathPos, -impactDir, z.Kind, deathScale * 1.15f);
                // Directional impact streak drops sprayed behind the zombie along the weapon vector
                int satellites = wasBoss ? 4 : 2;
                for (int s = 0; s < satellites; s++)
                {
                    float spreadDeg = UnityEngine.Random.Range(-28f, 28f);
                    Vector3 streakDir = Quaternion.Euler(0f, spreadDeg, 0f) * impactDir;
                    float dist = UnityEngine.Random.Range(0.75f, 2.25f) * deathScale;
                    SpawnBloodDecal(deathPos + streakDir * dist, deathScale * UnityEngine.Random.Range(0.36f, 0.58f), streakDir);
                }

                // Overclocked Microwave chain-lightning proc on kill!
                if (canProcItems && _stats.MicrowaveChainChance > 0f && UnityEngine.Random.value < _stats.MicrowaveChainChance)
                {
                    DamageInRadius(deathPos, 6.5f, dmg * 1.1f, 5f, false, ZombieDamageFlags.Explosive);
                }

                if (wasStageBoss)
                {
                    if (ActiveStageBossIndex == idx) ActiveStageBossIndex = -1;
                    _stats.StageBossKills++;
                    OnStageBossDefeated?.Invoke(deathPos, bossName, stageBossStageIdx);
                }

                if (wasBoss)
                {
                    if (ActiveBossIndex == idx)
                    {
                        ActiveBossIndex = IsStageBossAlive ? ActiveStageBossIndex : -1;
                        if (ActiveBossIndex < 0)
                        {
                            for (int b = 0; b < MaxZombies; b++)
                            {
                                if (Zombies[b].Alive && Zombies[b].IsBoss)
                                {
                                    ActiveBossIndex = b;
                                    break;
                                }
                            }
                        }
                    }
                    _stats.MinibossKills++;
                    if (!wasStageBoss || stageBossStageIdx < 4)
                    {
                        OnBossCrateDropped?.Invoke(deathPos, bossName);
                    }
                }
                if (wasMastermind)
                {
                    _stats.MastermindsSlainThisRun++;
                    UpdateMastermindAuras();
                    OnMastermindKilled?.Invoke(deathPos);
                }
                if (wasElite)
                {
                    // Drop 2-4 XP coins total (1 guaranteed via OnZombieKilled + 1-3 extra via OnEliteKilled!)
                    int totalCoins = UnityEngine.Random.Range(2, 5);
                    OnEliteKilled?.Invoke(deathPos, deadArchetype, totalCoins - 1);
                }
                OnZombieKilled?.Invoke(deathPos, xp, wasBoss || wasMastermind || wasStageBoss || wasElite);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Mall Cop Segway ramming hook: knocks back zombies hit at speed and deals small damage
        /// (per-zombie cooldown, never kills minibosses outright, no damage to player).
        /// </summary>
        public int ApplySegwayRam(
            Vector3 segwayPos,
            Vector3 moveDir,
            float speed,
            float radius,
            float damage,
            float knockback,
            float perZombieCooldown)
        {
            if (_player == null || _stats == null) return 0;
            float now = Time.time;
            Vector3 flatDir = new Vector3(moveDir.x, 0f, moveDir.z);
            if (flatDir.sqrMagnitude > 0.001f) flatDir.Normalize();
            float speedBonus = Mathf.Clamp(speed / 12f, 0.85f, 1.65f);
            int hits = 0;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];
                if (z.FallingFrom2F) continue;
                if (now - _lastRamTimes[i] < perZombieCooldown) continue;
                if (Mathf.Abs(z.Position.y - segwayPos.y) > 1.85f) continue;

                float dx = z.Position.x - segwayPos.x;
                float dz = z.Position.z - segwayPos.z;
                float hitR = z.Radius + radius;
                float dSq = dx * dx + dz * dz;
                if (dSq > hitR * hitR) continue;

                _lastRamTimes[i] = now;
                hits++;

                Vector3 away = dSq > 0.0004f ? new Vector3(dx, 0f, dz).normalized : flatDir;
                Vector3 impulseDir = (flatDir * 0.65f + away * 0.35f);
                if (impulseDir.sqrMagnitude < 0.001f) impulseDir = away;
                impulseDir.Normalize();
                Vector3 knockImpulse = impulseDir * (knockback * speedBonus);

                if (z.IsBoss)
                {
                    // Never kill bosses outright from Segway ramming; chip safely & nudge
                    float safeChip = Mathf.Max(0f, Mathf.Min(damage * 0.45f, z.Hp - 1f));
                    z.Hp -= safeChip;
                    z.HitFlash = 0.65f;
                    z.KnockVel += knockImpulse * 0.25f;
                    SpawnBloodBurst(z.Position + Vector3.up * 1.4f, knockImpulse, 5);
                }
                else
                {
                    DamageZombie(i, damage, knockImpulse, canProcItems: false);
                }
            }

            return hits;
        }

        private void SpawnBloodBurst(Vector3 origin, Vector3 impulseDir, int count)
        {
            Vector3 flatImp = new Vector3(impulseDir.x, 0f, impulseDir.z);
            float impMag = flatImp.magnitude;
            Vector3 dir = impMag > 0.05f ? (flatImp / impMag) : Vector3.zero;
            bool hasDir = dir.sqrMagnitude > 0.01f;
            Vector3 bias = hasDir ? dir * Mathf.Clamp(impMag * 0.75f, 4.8f, 9.5f) : Vector3.zero;

            int spawned = 0;
            for (int i = 0; i < MaxBloodParticles && spawned < count; i++)
            {
                if (_bloodParticles[i].Active) continue;
                Vector3 vel;
                if (hasDir && spawned < (count * 3) / 4)
                {
                    // Directional splatter spray cone along weapon impact velocity!
                    float coneYaw = UnityEngine.Random.Range(-34f, 34f);
                    Vector3 coneDir = Quaternion.Euler(0f, coneYaw, 0f) * dir;
                    float spd = UnityEngine.Random.Range(4.2f, 9.8f);
                    vel = bias * 0.45f + coneDir * spd + Vector3.up * UnityEngine.Random.Range(2.4f, 6.4f);
                }
                else
                {
                    float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                    float horiz = UnityEngine.Random.Range(1.6f, 5.2f);
                    vel = bias * 0.35f + new Vector3(Mathf.Cos(ang) * horiz, UnityEngine.Random.Range(2.8f, 6.6f), Mathf.Sin(ang) * horiz);
                }
                float tone = UnityEngine.Random.value;
                Color bloodCol = tone < 0.45f
                    ? new Color(0.88f, 0.07f, 0.13f)   // Vivid comic crimson
                    : (tone < 0.80f ? new Color(0.70f, 0.04f, 0.09f) : new Color(0.96f, 0.16f, 0.19f)); // Scarlet highlight
                float life = UnityEngine.Random.Range(0.28f, 0.56f);
                _bloodParticles[i] = new BloodParticle
                {
                    Active = true,
                    Position = origin,
                    Velocity = vel,
                    Scale = UnityEngine.Random.Range(0.13f, 0.25f),
                    Life = life,
                    MaxLife = life,
                    Color = bloodCol
                };
                spawned++;
            }
        }

        private void SpawnBloodDecal(Vector3 pos, float sizeScale, Vector3 impactDir = default)
        {
            float floorY = _mall != null ? _mall.SampleFloorHeight(pos.x, pos.z, out _, pos.y) : pos.y;
            float baseR = Mathf.Clamp(sizeScale * UnityEngine.Random.Range(0.78f, 1.18f), 0.45f, 2.25f);
            float targetY = floorY + 0.022f;

            Vector3 flatDir = new Vector3(impactDir.x, 0f, impactDir.z);
            bool hasDir = flatDir.sqrMagnitude > 0.01f;
            float yaw = hasDir
                ? (Mathf.Atan2(flatDir.x, flatDir.z) * Mathf.Rad2Deg + UnityEngine.Random.Range(-14f, 14f))
                : UnityEngine.Random.Range(0f, 360f);
            float aspect = hasDir
                ? UnityEngine.Random.Range(1.32f, 1.92f)   // Elongated directional splatter streak!
                : UnityEngine.Random.Range(0.82f, 1.24f);

            // Merge into an existing nearby puddle within ~2.4u on the same floor to grow glossy crimson pools!
            int mergeIdx = -1;
            float bestDistSq = BloodMergeRadius * BloodMergeRadius;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                if (Mathf.Abs(_bloodDecals[i].Position.y - targetY) > 0.85f) continue;
                float dx = _bloodDecals[i].Position.x - pos.x;
                float dz = _bloodDecals[i].Position.z - pos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    mergeIdx = i;
                }
            }

            if (mergeIdx >= 0)
            {
                ref var existing = ref _bloodDecals[mergeIdx];
                float curR = existing.TargetRadius;
                float grown = Mathf.Sqrt(curR * curR + baseR * baseR * 0.68f);
                existing.InitialRadius = existing.Radius;
                existing.TargetRadius = Mathf.Min(BloodMaxPuddleRadius, Mathf.Max(curR + 0.16f, grown));
                existing.SpreadTimer = 0f;
                existing.SpreadDuration = UnityEngine.Random.Range(0.95f, 1.35f);
                existing.MergeCount++;
                if (existing.LobeCount < 4) existing.LobeCount++;
                existing.Position = new Vector3(
                    Mathf.Lerp(existing.Position.x, pos.x, 0.14f),
                    targetY,
                    Mathf.Lerp(existing.Position.z, pos.z, 0.14f));
                float deepFrac = Mathf.Clamp01(existing.MergeCount / 8f);
                existing.Color = Color.Lerp(existing.Color, new Color(0.44f, 0.020f, 0.050f, 1f), deepFrac * 0.35f);
                _totalBloodDecalsSpawned++;
                return;
            }

            // Allocate an unused slot first; if completely full, recycle the smallest tiny droplet
            int slot = -1;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                int cand = (_bloodDecalCursor + i) % MaxBloodDecals;
                if (!_bloodDecals[cand].Active)
                {
                    slot = cand;
                    break;
                }
            }
            if (slot < 0)
            {
                slot = _bloodDecalCursor;
                float smallestR = float.MaxValue;
                for (int i = 0; i < MaxBloodDecals; i++)
                {
                    if (_bloodDecals[i].TargetRadius < smallestR)
                    {
                        smallestR = _bloodDecals[i].TargetRadius;
                        slot = i;
                    }
                }
            }

            // Generate 2-4 randomized irregular organic lobe offsets & scales so no two puddles look alike!
            int lobes = UnityEngine.Random.Range(2, 5);
            Vector2 RollLobe(int lobeIdx)
            {
                float a = (lobeIdx / (float)Mathf.Max(2, lobes)) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.55f, 0.55f);
                float d = UnityEngine.Random.Range(0.32f, 0.72f);
                return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
            }

            float tint = UnityEngine.Random.Range(-0.05f, 0.06f);
            float startR = Mathf.Max(0.18f, baseR * 0.26f);
            _bloodDecals[slot] = new BloodDecal
            {
                Active = true,
                Position = new Vector3(pos.x, targetY, pos.z),
                InitialRadius = startR,
                Radius = startR,
                TargetRadius = baseR,
                SpreadTimer = 0f,
                SpreadDuration = UnityEngine.Random.Range(1.05f, 1.45f),
                Aspect = aspect,
                Age = 0f,
                Yaw = yaw,
                MergeCount = 0,
                LobeCount = lobes,
                LobeOff0 = RollLobe(0),
                LobeOff1 = RollLobe(1),
                LobeOff2 = RollLobe(2),
                LobeOff3 = RollLobe(3),
                LobeScale0 = UnityEngine.Random.Range(0.42f, 0.72f),
                LobeScale1 = UnityEngine.Random.Range(0.36f, 0.66f),
                LobeScale2 = UnityEngine.Random.Range(0.30f, 0.58f),
                LobeScale3 = UnityEngine.Random.Range(0.24f, 0.50f),
                Color = new Color(
                    Mathf.Clamp01(0.68f + tint),
                    Mathf.Clamp01(0.038f + Mathf.Max(0f, tint * 0.18f)),
                    Mathf.Clamp01(0.075f + Mathf.Max(0f, tint * 0.18f)),
                    1f)
            };
            _bloodDecalCursor = (slot + 1) % MaxBloodDecals;
            _totalBloodDecalsSpawned++;
        }

        private bool IsStandingInBloodPuddle(Vector3 pos)
        {
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                ref var bd = ref _bloodDecals[i];
                if (Mathf.Abs(bd.Position.y - pos.y) > 0.90f) continue;
                float r = bd.Radius * 0.55f + 0.35f;
                float dx = pos.x - bd.Position.x;
                float dz = pos.z - bd.Position.z;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }

        private void StampBloodFootprint(Vector3 pos, float yawDeg, sbyte footSide, float scale, float alpha, bool isZombie)
        {
            float floorY = _mall != null ? _mall.SampleFloorHeight(pos.x, pos.z, out _, pos.y) : pos.y;
            float rad = yawDeg * Mathf.Deg2Rad;
            Vector3 right = new Vector3(Mathf.Cos(rad), 0f, -Mathf.Sin(rad));
            Vector3 footPos = new Vector3(pos.x, floorY + 0.025f, pos.z) + right * (footSide * 0.18f * scale);

            _bloodFootprints[_footprintCursor] = new BloodFootprint
            {
                Active = true,
                Position = footPos,
                Yaw = yawDeg + footSide * 6f,
                Scale = Mathf.Clamp(scale, 0.65f, 1.55f),
                Alpha = Mathf.Clamp(alpha, 0.20f, 0.90f),
                Age = 0f,
                IsZombie = isZombie
            };
            _footprintCursor = (_footprintCursor + 1) % MaxBloodFootprints;
        }

        private void UpdatePlayerBloodyFootprints(float dt)
        {
            if (_player == null) return;
            Vector3 pPos = _player.transform.position;
            if (!_playerFootInit)
            {
                _playerLastFootPos = pPos;
                _playerFootInit = true;
                return;
            }
            if (!_player.IsGrounded || _player.IsMountedOnSegway)
            {
                _playerLastFootPos = pPos;
                return;
            }

            float dx = pPos.x - _playerLastFootPos.x;
            float dz = pPos.z - _playerLastFootPos.z;
            float stepDist = Mathf.Sqrt(dx * dx + dz * dz);
            _playerLastFootPos = pPos;

            if (IsStandingInBloodPuddle(pPos))
            {
                _playerBloodySteps = UnityEngine.Random.Range(4, 7); // 4-6 fading crimson boot steps!
            }

            if (_playerBloodySteps > 0 && stepDist > 0.005f)
            {
                _playerStepAccum += stepDist;
                if (_playerStepAccum >= 0.82f)
                {
                    _playerStepAccum = 0f;
                    float yaw = Mathf.Atan2(dx, dz) * Mathf.Rad2Deg;
                    float alpha = Mathf.Clamp(0.28f + _playerBloodySteps * 0.12f, 0.25f, 0.90f);
                    StampBloodFootprint(pPos, yaw, _playerFootSide, 1.0f, alpha, isZombie: false);
                    _playerFootSide = (sbyte)(_playerFootSide >= 0 ? -1 : 1);
                    _playerBloodySteps--;
                }
            }
        }

        private void UpdateBloodVfx(float dt)
        {
            for (int i = 0; i < MaxBloodParticles; i++)
            {
                if (!_bloodParticles[i].Active) continue;
                ref var bp = ref _bloodParticles[i];
                bp.Life -= dt;
                if (bp.Life <= 0f) { bp.Active = false; continue; }
                bp.Velocity.y -= 21.0f * dt;
                bp.Position += bp.Velocity * dt;
                float floorY = _mall != null ? _mall.SampleFloorHeight(bp.Position.x, bp.Position.z, out _, bp.Position.y) : 0f;
                if (bp.Position.y <= floorY + 0.05f)
                {
                    bp.Position.y = floorY + 0.05f;
                    bp.Velocity.x *= 0.35f;
                    bp.Velocity.z *= 0.35f;
                    bp.Velocity.y = 0f;
                }
            }

            // Dynamic oozing/spreading blood puddles (~1.2s smooth cubic ease-out, persistent — NEVER auto-fade!)
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                ref var bd = ref _bloodDecals[i];
                bd.Age += dt;
                if (bd.SpreadTimer < bd.SpreadDuration)
                {
                    bd.SpreadTimer = Mathf.Min(bd.SpreadDuration, bd.SpreadTimer + dt);
                    float u = Mathf.Clamp01(bd.SpreadTimer / Mathf.Max(0.05f, bd.SpreadDuration));
                    float easeOut = 1f - (1f - u) * (1f - u) * (1f - u);
                    bd.Radius = Mathf.Lerp(bd.InitialRadius, bd.TargetRadius, easeOut);
                }
                else if (bd.Radius < bd.TargetRadius)
                {
                    bd.Radius = Mathf.Lerp(bd.Radius, bd.TargetRadius, Mathf.Clamp01(dt * 4.5f));
                }
            }

            // Gently age footprints (stay clearly visible across the glossy white tiles!)
            for (int i = 0; i < MaxBloodFootprints; i++)
            {
                if (!_bloodFootprints[i].Active) continue;
                _bloodFootprints[i].Age += dt;
            }
        }

        private void SpawnSplatDecal(Vector3 pos, float zombieScale)
        {
            float tint = UnityEngine.Random.Range(-0.04f, 0.05f);
            _splats[_splatWriteCursor] = new SplatDecal
            {
                Active = true,
                Position = new Vector3(pos.x, pos.y + 0.03f, pos.z),
                Scale = Mathf.Max(0.95f, zombieScale * 1.48f),
                Age = 0f,
                Lifetime = 7.0f,
                Yaw = UnityEngine.Random.Range(0f, 360f),
                Color = new Color(
                    Mathf.Clamp01(0.36f + tint),
                    Mathf.Clamp01(0.58f + tint * 0.6f),
                    0.22f,
                    1f)
            };
            _splatWriteCursor = (_splatWriteCursor + 1) % MaxSplats;
        }

        private void UpdateSplats(float dt)
        {
            for (int i = 0; i < MaxSplats; i++)
            {
                if (!_splats[i].Active) continue;
                _splats[i].Age += dt;
                if (_splats[i].Age >= _splats[i].Lifetime)
                {
                    _splats[i].Active = false;
                }
            }
        }

        private void FlushOrganicBatch(Mesh mesh, MaterialPropertyBlock mpb, Matrix4x4[] matrices, Vector4[] colors, ref int count)
        {
            if (count <= 0 || mesh == null || _instancedMat == null || mpb == null)
            {
                count = 0;
                return;
            }
            var rp = new RenderParams(_instancedMat)
            {
                matProps = mpb,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                receiveShadows = true
            };
            mpb.SetVectorArray("_BaseColor", colors);
            Graphics.RenderMeshInstanced(rp, mesh, 0, matrices, count);
            count = 0;
        }

        private void FlushChunkyBatch() => FlushOrganicBatch(_bevelChunkyMesh, _bodyMpb, _bodyMatrices, _bodyColors, ref _chunkyCount);
        private void FlushHeadBatch() => FlushOrganicBatch(_bevelHeadMesh, _headMpb, _headMatrices, _headColors, ref _headCount);
        private void FlushTightBatch() => FlushOrganicBatch(_bevelTightMesh, _tightMpb, _tightMatrices, _tightColors, ref _tightCount);
        private void FlushTorsoBatch() => FlushOrganicBatch(_organicTorsoMesh, _torsoMpb, _torsoMatrices, _torsoColors, ref _torsoCount);
        private void FlushCapsuleBatch() => FlushOrganicBatch(_organicCapsuleMesh, _capsuleMpb, _capsuleMatrices, _capsuleColors, ref _capsuleCount);
        private void FlushOrgHeadBatch() => FlushOrganicBatch(_organicHeadMesh, _orgHeadMpb, _orgHeadMatrices, _orgHeadColors, ref _orgHeadCount);
        private void FlushBootBatch() => FlushOrganicBatch(_organicBootMesh, _bootMpb, _bootMatrices, _bootColors, ref _bootCount);
        private void FlushCylBatch() => FlushOrganicBatch(_organicCylMesh, _cylMpb, _cylMatrices, _cylColors, ref _cylCount);

        private void PushBevelPart(BevelStyle style, Matrix4x4 mtx, Color col)
        {
            if (style == BevelStyle.Head)
            {
                _headMatrices[_headCount] = mtx;
                _headColors[_headCount] = col;
                _headCount++;
                if (_headCount >= 1023) FlushHeadBatch();
            }
            else if (style == BevelStyle.Tight)
            {
                _tightMatrices[_tightCount] = mtx;
                _tightColors[_tightCount] = col;
                _tightCount++;
                if (_tightCount >= 1023) FlushTightBatch();
            }
            else
            {
                _bodyMatrices[_chunkyCount] = mtx;
                _bodyColors[_chunkyCount] = col;
                _chunkyCount++;
                if (_chunkyCount >= 1023) FlushChunkyBatch();
            }
        }

        private void PushOrganicPart(OrganicMeshKind kind, Matrix4x4 mtx, Color col)
        {
            switch (kind)
            {
                case OrganicMeshKind.Torso:
                    _torsoMatrices[_torsoCount] = mtx;
                    _torsoColors[_torsoCount] = col;
                    _torsoCount++;
                    if (_torsoCount >= 1023) FlushTorsoBatch();
                    break;
                case OrganicMeshKind.Head:
                case OrganicMeshKind.Sphere:
                    _orgHeadMatrices[_orgHeadCount] = mtx;
                    _orgHeadColors[_orgHeadCount] = col;
                    _orgHeadCount++;
                    if (_orgHeadCount >= 1023) FlushOrgHeadBatch();
                    break;
                case OrganicMeshKind.Boot:
                    _bootMatrices[_bootCount] = mtx;
                    _bootColors[_bootCount] = col;
                    _bootCount++;
                    if (_bootCount >= 1023) FlushBootBatch();
                    break;
                case OrganicMeshKind.Cylinder:
                    _cylMatrices[_cylCount] = mtx;
                    _cylColors[_cylCount] = col;
                    _cylCount++;
                    if (_cylCount >= 1023) FlushCylBatch();
                    break;
                default:
                    _capsuleMatrices[_capsuleCount] = mtx;
                    _capsuleColors[_capsuleCount] = col;
                    _capsuleCount++;
                    if (_capsuleCount >= 1023) FlushCapsuleBatch();
                    break;
            }
        }

        private void EmitArticulatedRomeroZombie(
            int seedIdx,
            Vector3 pos,
            float yawDeg,
            float scale,
            float wobblePhase,
            float hitFlash,
            float stumbleTimer,
            bool fallingFrom2F,
            ZombieKind kind,
            bool isBoss,
            bool isStageBoss,
            int stageBossIdx,
            bool isMastermind,
            bool isMastermindBuffed,
            Color clothColor,
            float pulse,
            bool detailed,
            ZombieArchetype archetype = ZombieArchetype.Normal,
            bool cartAttached = false,
            bool shieldIntact = false,
            bool telegraphActive = false)
        {
            float swayAmp = RomeroCfg != null ? RomeroCfg.shamblingSwayDeg : 16f;
            float leanAmp = RomeroCfg != null ? RomeroCfg.shamblingForwardLeanDeg : 14f;
            float dragBobAmp = RomeroCfg != null ? RomeroCfg.shamblingDragBob : 0.10f;

            float sinW = Mathf.Sin(wobblePhase);
            float cosW = Mathf.Cos(wobblePhase);
            float dragWave = Mathf.Sin(wobblePhase * 2f + 0.6f);
            float shambleRoll = sinW * swayAmp + dragWave * 4.2f;
            float shamblePitch = leanAmp + Mathf.Sin(wobblePhase * 2f) * 4.5f - hitFlash * 22f;
            float dragBob = Mathf.Pow(Mathf.Abs(sinW), 1.6f) * dragBobAmp * scale;

            Quaternion rootRot;
            Vector3 rootPos;
            bool flailing = false;

            if (fallingFrom2F)
            {
                float tumblePitch = wobblePhase * 125f;
                float tumbleRoll = Mathf.Sin(wobblePhase * 1.35f) * 38f;
                rootRot = Quaternion.Euler(tumblePitch, yawDeg, tumbleRoll);
                Vector3 pivot = pos + new Vector3(0f, 0.95f * scale, 0f);
                rootPos = pivot - rootRot * new Vector3(0f, 0.95f * scale, 0f);
                flailing = true;
            }
            else if (stumbleTimer > 0f)
            {
                float stumbleFrac = Mathf.Clamp01(stumbleTimer / 0.52f);
                float pitch = 28f * Mathf.Sin(stumbleFrac * Mathf.PI) + 12f * stumbleFrac;
                float stumbleRoll = Mathf.Sin(wobblePhase * 2.1f) * 24f;
                rootRot = Quaternion.Euler(pitch, yawDeg, stumbleRoll);
                rootPos = pos + new Vector3(0f, dragBob * 0.5f, 0f);
                flailing = true;
            }
            else
            {
                float hoverY = isMastermind ? (0.28f + 0.14f * Mathf.Sin(Time.time * 3.8f + seedIdx)) * scale : 0f;
                rootRot = Quaternion.Euler(shamblePitch * 0.45f, yawDeg, shambleRoll * 0.45f);
                rootPos = pos + new Vector3(0f, dragBob + hoverY, 0f);
            }

            // Spec 026 + Spec 031 Archetype Sculpted Silhouettes:
            // FryerBrute (1.22x stocky kitchen girth), RiotCop (chunky armored navy), CartPusher, Brutes, Ankle-Biters, Bosses!
            bool isMallElite = ZombieController.IsMallElite(archetype);
            bool isBrute = (kind == ZombieKind.MallCop) || isBoss || archetype == ZombieArchetype.FryerBrute || archetype == ZombieArchetype.RiotCop;
            bool isBiter = (kind == ZombieKind.AnkleBiter) && !isMallElite;
            float torsoW = isMastermind ? 0.92f
                : (isBoss ? 1.18f
                : (archetype == ZombieArchetype.FryerBrute ? 1.24f
                : (archetype == ZombieArchetype.RiotCop ? 1.12f
                : (isBrute ? 1.06f : (isBiter ? 0.86f : 0.82f)))));
            float torsoH = isBiter ? 0.56f : (isBoss ? 0.80f : (archetype == ZombieArchetype.FryerBrute ? 0.76f : 0.72f));
            float torsoD = archetype == ZombieArchetype.FryerBrute ? 0.82f : (isBrute ? 0.72f : 0.58f);
            float legH = isBiter ? 0.34f : 0.48f;
            float headS = isMastermind ? 0.86f : (isBiter ? 0.84f : (isBoss ? 0.78f : 0.74f));
            float hipY = legH + 0.14f;

            // 6 Distinct Mall-Shopper Outfits (0=Office Tie, 1=Ragged Hoodie, 2=Security, 3=Hawaiian, 4=Chef Apron, 5=90s Tracksuit)
            int outfit = (kind == ZombieKind.MallCop) ? 2 : (Mathf.Abs(seedIdx) % 6);

            // Stylized undead palette with 6 distinct shopper garment themes + hit-flash & Mastermind aura glow
            Color skinBase = isMastermind
                ? Color.Lerp(new Color(0.56f, 0.14f, 0.78f), new Color(0.96f, 0.28f, 0.92f), pulse * 0.45f)
                : (isBoss ? new Color(0.42f, 0.62f, 0.36f) : new Color(0.49f, 0.69f, 0.42f));
            Color skinDark = Color.Lerp(skinBase, new Color(0.16f, 0.26f, 0.15f), 0.38f);
            Color shirtCol = clothColor;
            Color pantsCol = new Color(0.20f, 0.22f, 0.28f);
            Color shoeCol = new Color(0.13f, 0.14f, 0.18f);
            Color cuffBlood = new Color(0.52f, 0.08f, 0.10f);

            if (isMastermind)
            {
                shirtCol = new Color(0.24f, 0.08f, 0.34f);
                pantsCol = new Color(0.14f, 0.06f, 0.22f);
            }
            else if (isStageBoss)
            {
                ZombieController.GetStageBossGarmentColors(stageBossIdx, out shirtCol, out pantsCol, out _);
            }
            else if (archetype == ZombieArchetype.RiotCop)
            {
                shirtCol = new Color(0.11f, 0.17f, 0.34f);
                pantsCol = new Color(0.08f, 0.11f, 0.22f);
                shoeCol = new Color(0.07f, 0.08f, 0.12f);
            }
            else if (archetype == ZombieArchetype.FryerBrute)
            {
                shirtCol = new Color(0.92f, 0.89f, 0.82f);
                pantsCol = new Color(0.18f, 0.19f, 0.22f);
            }
            else if (archetype == ZombieArchetype.CartPusher)
            {
                shirtCol = clothColor;
                pantsCol = new Color(0.22f, 0.30f, 0.46f);
                shoeCol = new Color(0.86f, 0.88f, 0.92f);
            }
            else if (!isBoss)
            {
                switch (outfit)
                {
                    case 0: // Office Shopper (dress shirt + crooked crimson tie)
                        shirtCol = Color.Lerp(clothColor, new Color(0.82f, 0.86f, 0.90f), 0.45f);
                        pantsCol = new Color(0.18f, 0.20f, 0.26f);
                        break;
                    case 1: // Ragged Hoodie Shopper
                        shirtCol = Color.Lerp(clothColor, new Color(0.56f, 0.22f, 0.28f), 0.35f);
                        pantsCol = new Color(0.16f, 0.22f, 0.34f);
                        shoeCol = new Color(0.76f, 0.78f, 0.82f);
                        break;
                    case 2: // Mall Security Shirt
                        shirtCol = new Color(0.20f, 0.34f, 0.58f);
                        pantsCol = new Color(0.11f, 0.15f, 0.26f);
                        break;
                    case 3: // Hawaiian Tourist
                        shirtCol = (seedIdx % 2 == 0) ? new Color(0.90f, 0.36f, 0.30f) : new Color(0.16f, 0.70f, 0.66f);
                        pantsCol = new Color(0.68f, 0.58f, 0.40f);
                        break;
                    case 4: // Food Court Chef Apron
                        shirtCol = new Color(0.88f, 0.87f, 0.82f);
                        pantsCol = new Color(0.18f, 0.20f, 0.22f);
                        break;
                    default: // 90s Tracksuit
                        shirtCol = (seedIdx % 2 == 0) ? new Color(0.22f, 0.68f, 0.54f) : new Color(0.54f, 0.24f, 0.72f);
                        pantsCol = Color.Lerp(shirtCol, Color.black, 0.25f);
                        shoeCol = new Color(0.90f, 0.92f, 0.95f);
                        break;
                }
            }

            Color socketCol = new Color(0.08f, 0.10f, 0.08f);
            Color pupilCol = (isMastermind || isBoss)
                ? Color.Lerp(new Color(1.00f, 0.22f, 0.18f), new Color(1.00f, 0.86f, 0.18f), pulse)
                : new Color(0.88f, 0.96f, 0.42f); // Eerie pale-glowing undead pupils inside dark sunken sockets!

            if (isMastermindBuffed)
            {
                Color violetRim = new Color(0.94f, 0.18f, 0.90f);
                float auraMix = 0.30f + 0.16f * pulse;
                skinBase = Color.Lerp(skinBase, violetRim, auraMix);
                shirtCol = Color.Lerp(shirtCol, violetRim, auraMix * 0.85f);
            }
            if (hitFlash > 0.001f)
            {
                skinBase = Color.Lerp(skinBase, Color.white, hitFlash);
                skinDark = Color.Lerp(skinDark, Color.white, hitFlash);
                shirtCol = Color.Lerp(shirtCol, Color.white, hitFlash);
                pantsCol = Color.Lerp(pantsCol, Color.white, hitFlash);
            }

            Matrix4x4 rootMtx = Matrix4x4.TRS(rootPos, rootRot, Vector3.one * scale);

            // 1. TWO-SEGMENT ARTICULATED ORGANIC LEGS (Romero asymmetric dragging limp + chunky rounded shoes!)
            float legLSwing = flailing ? (sinW * 55f) : (sinW * 34f);
            float legRSwing = flailing ? (-sinW * 55f) : (-10f + Mathf.Sin(wobblePhase - 0.55f) * 11f);
            float legRRoll = flailing ? 12f : -8f;
            float kneeLBend = flailing ? 28f : Mathf.Max(4f, -cosW * 26f + 8f);
            float kneeRBend = flailing ? 24f : 16f; // Dragging right leg stays slightly crooked!
            float hipX = torsoW * 0.26f;
            float segH = legH * 0.54f;

            // Smooth rounded pelvis pill
            PushOrganicPart(OrganicMeshKind.Capsule, rootMtx * Matrix4x4.TRS(new Vector3(0f, hipY - 0.02f, 0f), Quaternion.Euler(0f, 0f, 90f), new Vector3(torsoD * 0.64f, torsoW * 0.82f, torsoD * 0.72f)), pantsCol);

            // Left Leg (Upper Thigh -> Knee -> Lower Shin -> Chunky Boot)
            Matrix4x4 legLPivot = rootMtx * Matrix4x4.TRS(new Vector3(-hipX, hipY, 0f), Quaternion.Euler(legLSwing, 0f, 0f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, legLPivot * Matrix4x4.TRS(new Vector3(0f, -segH * 0.52f, 0f), Quaternion.identity, new Vector3(0.27f, segH * 1.12f, 0.28f)), pantsCol);
            Matrix4x4 shinLPivot = legLPivot * Matrix4x4.TRS(new Vector3(0f, -segH, 0f), Quaternion.Euler(kneeLBend, 0f, 0f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, shinLPivot * Matrix4x4.TRS(new Vector3(0f, -segH * 0.48f, 0f), Quaternion.identity, new Vector3(0.23f, segH * 1.08f, 0.24f)), outfit == 3 ? skinBase : Color.Lerp(pantsCol, Color.black, 0.10f));
            if (detailed)
                PushOrganicPart(OrganicMeshKind.Boot, shinLPivot * Matrix4x4.TRS(new Vector3(0f, -segH - 0.02f, 0.06f), Quaternion.identity, new Vector3(0.30f, 0.20f, 0.42f)), shoeCol);

            // Right Dragging Leg (Upper Thigh -> Knee -> Lower Shin -> Chunky Boot)
            Matrix4x4 legRPivot = rootMtx * Matrix4x4.TRS(new Vector3(hipX, hipY, 0f), Quaternion.Euler(legRSwing, 0f, legRRoll), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, legRPivot * Matrix4x4.TRS(new Vector3(0f, -segH * 0.52f, 0f), Quaternion.identity, new Vector3(0.27f, segH * 1.12f, 0.28f)), pantsCol);
            Matrix4x4 shinRPivot = legRPivot * Matrix4x4.TRS(new Vector3(0f, -segH, 0f), Quaternion.Euler(kneeRBend, 0f, 0f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, shinRPivot * Matrix4x4.TRS(new Vector3(0f, -segH * 0.48f, 0f), Quaternion.identity, new Vector3(0.23f, segH * 1.08f, 0.24f)), outfit == 3 ? skinBase : Color.Lerp(pantsCol, Color.black, 0.10f));
            if (detailed)
                PushOrganicPart(OrganicMeshKind.Boot, shinRPivot * Matrix4x4.TRS(new Vector3(0f, -segH - 0.02f, 0.06f), Quaternion.identity, new Vector3(0.30f, 0.20f, 0.42f)), shoeCol);

            // 2. HUNCHED SMOOTH SCULPTED ORGANIC TORSO & ROUNDED SHOULDERS
            Quaternion torsoLocalRot = Quaternion.Euler(shamblePitch * 0.62f + 6f, sinW * 7f, shambleRoll * 0.55f);
            Matrix4x4 torsoPivot = rootMtx * Matrix4x4.TRS(new Vector3(0f, hipY, 0f), torsoLocalRot, Vector3.one);
            PushOrganicPart(OrganicMeshKind.Torso, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.52f, 0f), Quaternion.identity, new Vector3(torsoW, torsoH * 1.08f, torsoD)), shirtCol);
            // Rounded hunched upper-back & shoulder caps (zero box edges!)
            float armX = torsoW * 0.47f + 0.08f;
            PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.84f, -torsoD * 0.18f), Quaternion.identity, new Vector3(torsoW * 0.64f, torsoH * 0.34f, torsoD * 0.52f)), Color.Lerp(shirtCol, Color.black, 0.10f));
            PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX + 0.04f, torsoH - 0.10f, 0.03f), Quaternion.identity, new Vector3(0.30f, 0.28f, 0.30f)), shirtCol);
            PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX - 0.04f, torsoH - 0.10f, 0.03f), Quaternion.identity, new Vector3(0.30f, 0.28f, 0.30f)), shirtCol);

            // Distinct Outfit Garment Details (6 Mall-Shopper Variants!)
            if (detailed && !isMastermind)
            {
                // Cylindrical belt around tapered waist
                PushOrganicPart(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, 0.07f, 0.01f), Quaternion.identity, new Vector3(torsoW * 0.84f, 0.11f, torsoD * 0.84f)), shoeCol);

                if (!isBoss && !isStageBoss)
                {
                    if (outfit == 0)
                    {
                        // Office Shopper: crooked bloodstained crimson tie + collar!
                        PushBevelPart(BevelStyle.Tight, torsoPivot * Matrix4x4.TRS(new Vector3(0.03f, torsoH * 0.54f, torsoD * 0.50f), Quaternion.Euler(0f, 0f, -10f), new Vector3(0.13f, 0.36f, 0.05f)), new Color(0.68f, 0.12f, 0.14f));
                    }
                    else if (outfit == 1)
                    {
                        // Ragged Hoodie: bunched hood collar + front kangaroo pocket!
                        PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.90f, -torsoD * 0.24f), Quaternion.identity, new Vector3(torsoW * 0.72f, 0.24f, 0.36f)), Color.Lerp(shirtCol, Color.black, 0.16f));
                        PushOrganicPart(OrganicMeshKind.Capsule, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.28f, torsoD * 0.44f), Quaternion.Euler(0f, 0f, 90f), new Vector3(0.18f, 0.42f, 0.12f)), Color.Lerp(shirtCol, Color.white, 0.10f));
                    }
                    else if (outfit == 2)
                    {
                        // Mall Security: shiny brass chest badge!
                        PushOrganicPart(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0.18f, torsoH * 0.68f, torsoD * 0.48f), Quaternion.Euler(90f, 0f, 0f), new Vector3(0.14f, 0.05f, 0.14f)), new Color(1.00f, 0.82f, 0.20f));
                    }
                    else if (outfit == 3)
                    {
                        // Hawaiian Tourist: bright floral chest accent blotches!
                        Color flowerCol = (seedIdx % 2 == 0) ? new Color(1.00f, 0.84f, 0.22f) : new Color(1.00f, 0.48f, 0.62f);
                        PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-0.14f, torsoH * 0.58f, torsoD * 0.46f), Quaternion.identity, new Vector3(0.18f, 0.18f, 0.08f)), flowerCol);
                        PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(0.15f, torsoH * 0.38f, torsoD * 0.46f), Quaternion.identity, new Vector3(0.16f, 0.16f, 0.08f)), flowerCol);
                    }
                    else if (outfit == 4)
                    {
                        // Food Court Chef: stained white apron bib + red neckerchief!
                        PushOrganicPart(OrganicMeshKind.Torso, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.38f, 0.09f), Quaternion.identity, new Vector3(torsoW * 0.80f, torsoH * 0.72f, torsoD * 0.86f)), new Color(0.95f, 0.92f, 0.86f));
                        PushOrganicPart(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.92f, 0.04f), Quaternion.identity, new Vector3(0.46f, 0.10f, 0.40f)), new Color(0.84f, 0.16f, 0.16f));
                    }
                    else
                    {
                        // 90s Tracksuit: bright retro horizontal racing stripe!
                        PushOrganicPart(OrganicMeshKind.Cylinder, torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH * 0.58f, 0.01f), Quaternion.identity, new Vector3(torsoW * 0.96f, 0.10f, torsoD * 0.96f)), new Color(0.96f, 0.94f, 0.26f));
                    }
                }
            }

            // 3. OVERSIZED SCULPTED ORGANIC ZOMBIE HEAD w/ brow ridge, sunken sockets, eerie pupils & crooked jaw!
            float sideTilt = (seedIdx % 2 == 0) ? 10f : -10f;
            Quaternion headLocalRot = Quaternion.Euler(-8f + dragWave * 5f - hitFlash * 16f, cosW * 8f, sideTilt + Mathf.Sin(wobblePhase + 0.8f) * 14f);
            Matrix4x4 headPivot = torsoPivot * Matrix4x4.TRS(new Vector3(0f, torsoH + 0.02f, 0.06f), headLocalRot, Vector3.one);
            PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.48f, 0f), Quaternion.identity, new Vector3(headS * 1.06f, headS * 1.00f, headS * 1.02f)), skinBase);

            if (detailed)
            {
                float faceZ = headS * 0.46f;
                // Sculpted rounded brow ridge
                PushOrganicPart(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.64f, faceZ), Quaternion.Euler(0f, 0f, 90f), new Vector3(headS * 0.16f, headS * 0.74f, 0.14f)), skinDark);
                // Sunken dark eye sockets + eerie pale/glowing undead pupils!
                PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.20f, headS * 0.50f, faceZ + 0.01f), Quaternion.identity, new Vector3(headS * 0.21f, headS * 0.22f, 0.10f)), socketCol);
                PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.20f, headS * 0.50f, faceZ + 0.01f), Quaternion.identity, new Vector3(headS * 0.21f, headS * 0.22f, 0.10f)), socketCol);
                PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(-headS * 0.19f, headS * 0.50f, faceZ + 0.055f), Quaternion.identity, new Vector3(headS * 0.09f, headS * 0.09f, 0.06f)), pupilCol);
                PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(headS * 0.19f, headS * 0.50f, faceZ + 0.055f), Quaternion.identity, new Vector3(headS * 0.09f, headS * 0.09f, 0.06f)), pupilCol);
                // Crooked hanging zombie jaw + pale teeth strip
                float jawTilt = (seedIdx % 2 == 0) ? 7f : -7f;
                PushOrganicPart(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.21f, faceZ * 0.86f), Quaternion.Euler(14f, 0f, 90f + jawTilt), new Vector3(headS * 0.20f, headS * 0.44f, headS * 0.24f)), new Color(0.24f, 0.06f, 0.08f));
                PushOrganicPart(OrganicMeshKind.Capsule, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.26f, faceZ * 0.96f), Quaternion.Euler(0f, 0f, 90f + jawTilt), new Vector3(headS * 0.065f, headS * 0.30f, headS * 0.07f)), new Color(0.92f, 0.90f, 0.78f));
            }

            // 4. TWO-SEGMENT ARTICULATED ORGANIC REACHING OUTSTRETCHED ARMS (+ bloodstained cuffs & grasping claw hands!)
            float armLPitch = flailing ? (-132f + sinW * 24f) : (-76f + Mathf.Sin(wobblePhase * 1.15f) * 18f);
            float armRPitch = flailing ? (-112f - cosW * 24f) : (-64f + Mathf.Cos(wobblePhase * 1.05f + 0.9f) * 20f);
            float armLYaw = 8f + cosW * 8f;
            float armRYaw = -8f + sinW * 8f;

            // Left Reaching Arm (Upper Sleeve Capsule -> Elbow Bend -> Forearm Skin Capsule -> Grasping Rounded Hand)
            Matrix4x4 armLPivot = torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.12f, 0.06f), Quaternion.Euler(armLPitch, armLYaw, -6f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, armLPivot * Matrix4x4.TRS(new Vector3(0f, -0.17f, 0f), Quaternion.identity, new Vector3(0.24f, 0.34f, 0.24f)), shirtCol);
            Matrix4x4 elbowLPivot = armLPivot * Matrix4x4.TRS(new Vector3(0f, -0.32f, 0f), Quaternion.Euler(-22f, 0f, 4f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, elbowLPivot * Matrix4x4.TRS(new Vector3(0f, -0.15f, 0f), Quaternion.identity, new Vector3(0.20f, 0.32f, 0.20f)), skinBase);
            if (detailed)
            {
                PushOrganicPart(OrganicMeshKind.Cylinder, elbowLPivot * Matrix4x4.TRS(new Vector3(0f, -0.02f, 0f), Quaternion.identity, new Vector3(0.23f, 0.07f, 0.23f)), cuffBlood);
                PushOrganicPart(OrganicMeshKind.Head, elbowLPivot * Matrix4x4.TRS(new Vector3(0f, -0.33f, 0.03f), Quaternion.identity, new Vector3(0.21f, 0.22f, 0.19f)), skinDark);
            }

            // Right Reaching Arm (Upper Sleeve Capsule -> Elbow Bend -> Forearm Skin Capsule -> Grasping Rounded Hand)
            Matrix4x4 armRPivot = torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.12f, 0.06f), Quaternion.Euler(armRPitch, armRYaw, 6f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, armRPivot * Matrix4x4.TRS(new Vector3(0f, -0.17f, 0f), Quaternion.identity, new Vector3(0.24f, 0.34f, 0.24f)), shirtCol);
            Matrix4x4 elbowRPivot = armRPivot * Matrix4x4.TRS(new Vector3(0f, -0.32f, 0f), Quaternion.Euler(-18f, 0f, -4f), Vector3.one);
            PushOrganicPart(OrganicMeshKind.Capsule, elbowRPivot * Matrix4x4.TRS(new Vector3(0f, -0.15f, 0f), Quaternion.identity, new Vector3(0.20f, 0.32f, 0.20f)), skinBase);
            if (detailed)
            {
                PushOrganicPart(OrganicMeshKind.Cylinder, elbowRPivot * Matrix4x4.TRS(new Vector3(0f, -0.02f, 0f), Quaternion.identity, new Vector3(0.23f, 0.07f, 0.23f)), cuffBlood);
                PushOrganicPart(OrganicMeshKind.Head, elbowRPivot * Matrix4x4.TRS(new Vector3(0f, -0.33f, 0.03f), Quaternion.identity, new Vector3(0.21f, 0.22f, 0.19f)), skinDark);
            }

            // 5. ARCHETYPE / OUTFIT HEADGEAR / STAGE BOSS / MASTERMIND SILHOUETTE SIGNATURES
            if (isMastermind)
            {
                Color psyGlow = Color.Lerp(new Color(0.96f, 0.16f, 0.86f), new Color(1.00f, 0.45f, 0.98f), pulse);
                PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.94f, -0.04f), Quaternion.identity, new Vector3(headS * 1.24f, headS * 0.62f, headS * 1.22f)), psyGlow);
                PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX - 0.22f, torsoH + 0.14f + sinW * 0.09f, 0f), Quaternion.identity, Vector3.one * 0.36f), psyGlow);
                PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX + 0.22f, torsoH + 0.14f - sinW * 0.09f, 0f), Quaternion.identity, Vector3.one * 0.36f), psyGlow);
            }
            else if (isStageBoss)
            {
                ZombieController.EmitStageBossParts(
                    stageBossIdx,
                    rootMtx,
                    torsoPivot,
                    headPivot,
                    elbowLPivot,
                    elbowRPivot,
                    torsoW,
                    torsoH,
                    torsoD,
                    headS,
                    hitFlash,
                    pulse,
                    PushOrganicPart,
                    PushBevelPart);
            }
            else if (isBoss)
            {
                Color armorCol = new Color(0.16f, 0.22f, 0.38f);
                // Smooth sculpted armored pauldrons + miniboss helm
                PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.46f, 0.40f, 0.46f)), armorCol);
                PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX, torsoH - 0.04f, 0f), Quaternion.identity, new Vector3(0.46f, 0.40f, 0.46f)), armorCol);
                PushOrganicPart(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.96f, 0f), Quaternion.identity, new Vector3(headS * 0.98f, headS * 0.34f, headS * 0.98f)), armorCol);
            }
            else if (archetype == ZombieArchetype.CartPusher)
            {
                if (cartAttached)
                {
                    // Chunky tubular-chrome 3D shopping cart pushed ahead of the zombie!
                    Matrix4x4 cartMtx = Matrix4x4.TRS(
                        pos + Quaternion.Euler(0f, yawDeg, 0f) * new Vector3(0f, 0f, 1.18f * scale),
                        Quaternion.Euler(0f, yawDeg, 0f),
                        Vector3.one * Mathf.Clamp(scale, 0.95f, 1.18f));
                    ZombieController.EmitShoppingCartParts(
                        cartMtx,
                        wobblePhase * 120f,
                        hitFlash,
                        telegraphActive,
                        pulse,
                        PushOrganicPart,
                        PushBevelPart,
                        HighContrastTelegraphs);
                }
            }
            else if (archetype == ZombieArchetype.FryerBrute)
            {
                ZombieController.EmitFryerBruteProps(
                    torsoPivot,
                    headPivot,
                    elbowRPivot,
                    torsoW,
                    torsoH,
                    torsoD,
                    headS,
                    hitFlash,
                    telegraphActive,
                    pulse,
                    PushOrganicPart,
                    PushBevelPart,
                    HighContrastTelegraphs);
            }
            else if (archetype == ZombieArchetype.RiotCop)
            {
                ZombieController.EmitRiotCopProps(
                    rootMtx,
                    torsoPivot,
                    headPivot,
                    torsoW,
                    torsoH,
                    torsoD,
                    headS,
                    shieldIntact,
                    hitFlash,
                    pulse,
                    PushOrganicPart,
                    PushBevelPart);
            }
            else if (detailed && (kind == ZombieKind.MallCop || outfit == 2))
            {
                // Chunky mall security shoulder pads & smooth rounded security cap + brim
                Color copNavy = new Color(0.10f, 0.18f, 0.36f);
                PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(-armX + 0.02f, torsoH - 0.08f, 0f), Quaternion.identity, new Vector3(0.34f, 0.30f, 0.34f)), copNavy);
                PushOrganicPart(OrganicMeshKind.Head, torsoPivot * Matrix4x4.TRS(new Vector3(armX - 0.02f, torsoH - 0.08f, 0f), Quaternion.identity, new Vector3(0.34f, 0.30f, 0.34f)), copNavy);
                PushOrganicPart(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.90f, 0f), Quaternion.identity, new Vector3(headS * 1.04f, headS * 0.24f, headS * 1.04f)), copNavy);
                PushOrganicPart(OrganicMeshKind.Boot, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.82f, headS * 0.42f), Quaternion.Euler(10f, 0f, 0f), new Vector3(headS * 0.80f, headS * 0.10f, headS * 0.42f)), shoeCol);
            }
            else if (detailed && outfit == 4)
            {
                // Food Court Chef zombie: plump crooked white chef toque!
                PushOrganicPart(OrganicMeshKind.Cylinder, headPivot * Matrix4x4.TRS(new Vector3(0f, headS * 0.92f, 0f), Quaternion.Euler(0f, 0f, -8f), new Vector3(headS * 0.84f, headS * 0.24f, headS * 0.84f)), Color.white);
                PushOrganicPart(OrganicMeshKind.Head, headPivot * Matrix4x4.TRS(new Vector3(0.04f, headS * 1.18f, 0f), Quaternion.Euler(0f, 0f, -8f), new Vector3(headS * 1.02f, headS * 0.48f, headS * 1.00f)), Color.white);
            }
        }

        private void FlushBloodDecalBatch(Material bloodMat, ref int count)
        {
            if (count <= 0 || _splatMesh == null) return;
            var rp = new RenderParams(bloodMat)
            {
                matProps = _bloodDecalMpb,
                shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                receiveShadows = true
            };
            _bloodDecalMpb.SetVectorArray("_BaseColor", _bloodDecalColors);
            Graphics.RenderMeshInstanced(rp, _splatMesh, 0, _bloodDecalMatrices, count);
            count = 0;
        }

        private void RenderInstancedHorde()
        {
            _chunkyCount = 0;
            _headCount = 0;
            _tightCount = 0;
            _torsoCount = 0;
            _capsuleCount = 0;
            _orgHeadCount = 0;
            _bootCount = 0;
            _cylCount = 0;

            Vector3 pPos = _player.transform.position;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f);
            const float maxDrawDistSq = 142f * 142f;
            const float detailDistSq = 68f * 68f;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];

                float dx = z.Position.x - pPos.x;
                float dz = z.Position.z - pPos.z;
                float distSq = dx * dx + dz * dz;
                bool isElite = z.IsElite;
                if (!z.IsBoss && !z.IsMastermind && !isElite && distSq > maxDrawDistSq) continue;

                float yaw;
                if (isElite && z.FacingDir.sqrMagnitude > 0.001f)
                {
                    yaw = Mathf.Atan2(z.FacingDir.x, z.FacingDir.z) * Mathf.Rad2Deg;
                }
                else
                {
                    Vector3 look = pPos - z.Position;
                    yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                }
                bool detailed = z.IsBoss || z.IsMastermind || isElite || distSq < detailDistSq;
                bool cartAttached = z.Archetype == ZombieArchetype.CartPusher && z.CartIntact && z.CartRecoverTimer <= 0f;

                EmitArticulatedRomeroZombie(
                    i,
                    z.Position,
                    yaw,
                    z.Scale,
                    z.WobblePhase,
                    z.HitFlash,
                    z.StumbleTimer,
                    z.FallingFrom2F,
                    z.Kind,
                    z.IsBoss,
                    z.IsStageBoss,
                    z.StageBossStageIndex,
                    z.IsMastermind,
                    z.IsMastermindBuffed,
                    z.BodyColor,
                    pulse,
                    detailed,
                    z.Archetype,
                    cartAttached,
                    z.ShieldIntact,
                    z.TelegraphTimer > 0f);

                // Render readable comic ground telegraphs for CartPusher (lunge lane) & FryerBrute (3.0u grease windup ring)!
                if (z.TelegraphTimer > 0f)
                {
                    float u = 1f - Mathf.Clamp01(z.TelegraphTimer / Mathf.Max(0.05f, z.TelegraphMax));
                    float warnFlash = 0.5f + 0.5f * Mathf.Sin(Time.time * 22f);
                    Color warnCol = ZombieController.ResolveTelegraphOuterColor(
                        HighContrastTelegraphs,
                        new Color(1.00f, 0.58f, 0.06f, 0.92f),
                        new Color(1.00f, 0.92f, 0.22f, 0.98f),
                        warnFlash);
                    Color innerWarnCol = ZombieController.ResolveTelegraphInnerColor(
                        HighContrastTelegraphs,
                        new Color(1.00f, 0.42f, 0.04f, 0.85f),
                        new Color(1.00f, 0.72f, 0.14f, 0.92f),
                        u);
                    if (z.Archetype == ZombieArchetype.CartPusher)
                    {
                        // Pulsing lane arrow segments ahead of the shopping cart (double-stroked Cyan/Yellow in High-Contrast mode!)
                        Vector3 lDir = z.TelegraphDir.sqrMagnitude > 0.01f ? z.TelegraphDir.normalized : z.FacingDir;
                        Quaternion lRot = Quaternion.Euler(0f, Mathf.Atan2(lDir.x, lDir.z) * Mathf.Rad2Deg, 0f);
                        for (int seg = 0; seg < 4; seg++)
                        {
                            float dAlong = 2.0f + seg * 2.4f;
                            Vector3 segPos = z.Position + lDir * dAlong + Vector3.up * 0.08f;
                            float segW = seg == 3 ? 1.55f : 0.95f;
                            float segL = seg == 3 ? 1.45f : 1.75f;
                            if (HighContrastTelegraphs)
                            {
                                PushBevelPart(BevelStyle.Tight, Matrix4x4.TRS(segPos, lRot, new Vector3(segW + 0.34f, 0.045f, segL + 0.26f)), HighContrastTelegraphPalette.ElectricCyan);
                                PushBevelPart(BevelStyle.Tight, Matrix4x4.TRS(segPos + Vector3.up * 0.025f, lRot, new Vector3(segW * 0.78f, 0.055f, segL * 0.80f)), HighContrastTelegraphPalette.CanaryYellow);
                            }
                            else
                            {
                                PushBevelPart(BevelStyle.Tight, Matrix4x4.TRS(segPos, lRot, new Vector3(segW, 0.05f, segL)), warnCol);
                            }
                        }
                    }
                    else if (z.Archetype == ZombieArchetype.FryerBrute && _auraRingMesh != null && _mastermindAuraMat != null && _telegraphOuterMpb != null && _telegraphInnerMpb != null)
                    {
                        float rMax = ZombieController.GreasePoolRadius;
                        _telegraphOuterMpb.SetColor("_BaseColor", warnCol);
                        _telegraphOuterMpb.SetColor("_Color", warnCol);
                        Graphics.DrawMesh(_auraRingMesh, Matrix4x4.TRS(new Vector3(z.Position.x, z.Position.y + 0.07f, z.Position.z), Quaternion.identity, new Vector3(rMax, 1.25f, rMax)), _mastermindAuraMat, 0, null, 0, _telegraphOuterMpb);

                        float rInner = Mathf.Lerp(0.6f, rMax, u);
                        _telegraphInnerMpb.SetColor("_BaseColor", innerWarnCol);
                        _telegraphInnerMpb.SetColor("_Color", innerWarnCol);
                        Graphics.DrawMesh(_auraRingMesh, Matrix4x4.TRS(new Vector3(z.Position.x, z.Position.y + 0.09f, z.Position.z), Quaternion.identity, new Vector3(rInner, 1.05f, rInner)), _mastermindAuraMat, 0, null, 0, _telegraphInnerMpb);
                    }
                }
            }

            // Render active Spec 031 Rolling Cart lunges & Decoupled tumbling shopping carts!
            for (int i = 0; i < MaxRollingCarts; i++)
            {
                if (!_rollingCarts[i].Active) continue;
                ref var rc = ref _rollingCarts[i];
                float fadeScale = rc.IsDecoupledTumble && (rc.Lifetime - rc.Age) < 0.7f
                    ? Mathf.Clamp01((rc.Lifetime - rc.Age) / 0.7f)
                    : 1.0f;
                if (fadeScale <= 0.02f) continue;

                Quaternion cartRot = Quaternion.Euler(rc.PitchAngle, rc.Yaw, rc.RollAngle);
                Matrix4x4 cartMtx = Matrix4x4.TRS(rc.Position, cartRot, Vector3.one * (1.06f * fadeScale));
                ZombieController.EmitShoppingCartParts(
                    cartMtx,
                    rc.WheelSpin,
                    0f,
                    !rc.IsDecoupledTumble,
                    pulse,
                    PushOrganicPart,
                    PushBevelPart,
                    HighContrastTelegraphs);
            }

            // Render packed banging hordes visibly pressing & slamming across all 4 full-width Glass Doors
            if (_mall != null && _mall.GlassDoors != null && _bangingHorde.Count > 0)
            {
                float t = Time.time;
                for (int i = 0; i < _bangingHorde.Count; i++)
                {
                    var b = _bangingHorde[i];
                    if (b.DoorIndex < 0 || b.DoorIndex >= _mall.GlassDoors.Count) continue;
                    var door = _mall.GlassDoors[b.DoorIndex];
                    if (door.IsOpen) continue;

                    float dx = b.BasePos.x - pPos.x;
                    float dz = b.BasePos.z - pPos.z;
                    float distSq = dx * dx + dz * dz;
                    if (distSq > maxDrawDistSq) continue;

                    float wave = Mathf.Sin(t * b.Speed + b.Phase);
                    float slam = Mathf.Pow(Mathf.Max(0f, wave), 4f);
                    float lunge = slam * 0.44f;
                    float yaw = Mathf.Atan2(door.InwardNormal.x, door.InwardNormal.z) * Mathf.Rad2Deg;
                    Vector3 pos = b.BasePos + door.InwardNormal * lunge;

                    EmitArticulatedRomeroZombie(
                        1000 + i,
                        pos,
                        yaw,
                        b.Scale,
                        t * b.Speed + b.Phase,
                        0f,
                        slam > 0.35f ? 0.25f : 0f,
                        false,
                        b.Kind,
                        false,
                        false,
                        0,
                        false,
                        false,
                        b.BodyColor,
                        pulse,
                        distSq < detailDistSq);
                }
            }

            FlushTorsoBatch();
            FlushCapsuleBatch();
            FlushOrgHeadBatch();
            FlushBootBatch();
            FlushCylBatch();
            FlushChunkyBatch();
            FlushHeadBatch();
            FlushTightBatch();

            // Render pulsing crimson-violet 18u psychic floor aura rings around every active Mastermind!
            if (_auraRingMesh != null && _mastermindAuraMat != null && _mastermindPositions.Count > 0)
            {
                float auraR = PacingCfg != null ? PacingCfg.mastermindAuraRadius : 18.0f;
                Color ringCol = Color.Lerp(new Color(0.84f, 0.10f, 0.36f, 0.85f), new Color(0.76f, 0.18f, 1.00f, 0.90f), pulse);
                _mastermindAuraMat.color = ringCol;
                if (_mastermindAuraMat.HasProperty("_BaseColor")) _mastermindAuraMat.SetColor("_BaseColor", ringCol);

                for (int m = 0; m < _mastermindPositions.Count; m++)
                {
                    Vector3 mp = _mastermindPositions[m];
                    float outerR = auraR * (0.985f + 0.025f * pulse);
                    float innerWaveR = auraR * ((Time.time * 0.48f + m * 0.33f) % 1.0f);
                    Matrix4x4 outerMtx = Matrix4x4.TRS(new Vector3(mp.x, mp.y + 0.06f, mp.z), Quaternion.Euler(0f, Time.time * 18f, 0f), new Vector3(outerR, 1f, outerR));
                    Graphics.DrawMesh(_auraRingMesh, outerMtx, _mastermindAuraMat, 0);
                    if (innerWaveR > 1.5f)
                    {
                        Matrix4x4 innerMtx = Matrix4x4.TRS(new Vector3(mp.x, mp.y + 0.055f, mp.z), Quaternion.identity, new Vector3(innerWaveR, 1f, innerWaveR));
                        Graphics.DrawMesh(_auraRingMesh, innerMtx, _mastermindAuraMat, 0);
                    }
                }
            }

            // Render pooled Floor 1 olive-green 2F railing pancake splat decals (~7s fade)
            int splatBatch = 0;
            for (int i = 0; i < MaxSplats; i++)
            {
                if (!_splats[i].Active) continue;
                ref var s = ref _splats[i];

                float lifeFrac = Mathf.Clamp01(s.Age / Mathf.Max(0.01f, s.Lifetime));
                float pop = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(s.Age / 0.12f));
                float fade = lifeFrac < 0.72f ? 1f : Mathf.Clamp01(1f - (lifeFrac - 0.72f) / 0.28f);
                float radiusScale = s.Scale * pop * Mathf.Lerp(0.15f, 1f, fade);

                _splatMatrices[splatBatch] = Matrix4x4.TRS(
                    s.Position,
                    Quaternion.Euler(0f, s.Yaw, 0f),
                    new Vector3(radiusScale, 0.024f, radiusScale * 0.86f));

                Color fadeCol = Color.Lerp(new Color(0.24f, 0.34f, 0.18f, fade), s.Color, fade);
                fadeCol.a = fade;
                _splatColors[splatBatch] = fadeCol;
                splatBatch++;
            }

            if (splatBatch > 0 && _splatMesh != null)
            {
                var rpSplat = new RenderParams(_bloodDecalMat != null ? _bloodDecalMat : _instancedMat)
                {
                    matProps = _splatMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true
                };
                _splatMpb.SetVectorArray("_BaseColor", _splatColors);
                Graphics.RenderMeshInstanced(rpSplat, _splatMesh, 0, _splatMatrices, splatBatch);
            }

            // Render dynamic organic multi-lobe persistent glossy crimson blood puddles (main + 2-4 lobes + wet core!)
            int bloodDecalBatch = 0;
            Material bloodMat = _bloodDecalMat != null ? _bloodDecalMat : _instancedMat;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                ref var bd = ref _bloodDecals[i];

                if (bloodDecalBatch >= 1016)
                {
                    FlushBloodDecalBatch(bloodMat, ref bloodDecalBatch);
                }

                float sx = bd.Radius;
                float sz = bd.Radius * bd.Aspect;
                Quaternion rot = Quaternion.Euler(0f, bd.Yaw, 0f);

                // Main glossy crimson puddle
                _bloodDecalMatrices[bloodDecalBatch] = Matrix4x4.TRS(
                    bd.Position,
                    rot,
                    new Vector3(sx, 0.018f, sz));
                _bloodDecalColors[bloodDecalBatch] = bd.Color;
                bloodDecalBatch++;

                // 2-4 irregular organic satellite lobes expanding smoothly with the puddle
                for (int l = 0; l < bd.LobeCount && bloodDecalBatch < 1022; l++)
                {
                    Vector2 off = l == 0 ? bd.LobeOff0 : (l == 1 ? bd.LobeOff1 : (l == 2 ? bd.LobeOff2 : bd.LobeOff3));
                    float lScale = l == 0 ? bd.LobeScale0 : (l == 1 ? bd.LobeScale1 : (l == 2 ? bd.LobeScale2 : bd.LobeScale3));
                    Vector3 worldOff = rot * new Vector3(off.x * sx * 0.62f, 0f, off.y * sz * 0.62f);
                    float lsx = sx * lScale;
                    float lsz = sz * lScale * 0.92f;
                    _bloodDecalMatrices[bloodDecalBatch] = Matrix4x4.TRS(
                        bd.Position + worldOff,
                        rot,
                        new Vector3(lsx, 0.017f, lsz));
                    _bloodDecalColors[bloodDecalBatch] = bd.Color;
                    bloodDecalBatch++;
                }

                // Glossy wet dark-crimson inner core (grows deeper as nearby kills merge into the puddle!)
                if (bd.Radius >= 0.56f && bloodDecalBatch < 1023)
                {
                    float coreScale = Mathf.Lerp(0.52f, 0.74f, Mathf.Clamp01(bd.MergeCount / 6f));
                    _bloodDecalMatrices[bloodDecalBatch] = Matrix4x4.TRS(
                        bd.Position + new Vector3(0f, 0.005f, 0f),
                        rot,
                        new Vector3(sx * coreScale, 0.018f, sz * coreScale));
                    _bloodDecalColors[bloodDecalBatch] = new Color(0.28f, 0.012f, 0.028f, 1f);
                    bloodDecalBatch++;
                }
            }

            FlushBloodDecalBatch(bloodMat, ref bloodDecalBatch);

            // Render glossy wet crimson footprints trailed across the white ceramic tiles by player & zombies!
            int footBatch = 0;
            for (int i = 0; i < MaxBloodFootprints; i++)
            {
                if (!_bloodFootprints[i].Active) continue;
                ref var fp = ref _bloodFootprints[i];
                _footprintMatrices[footBatch] = Matrix4x4.TRS(
                    fp.Position,
                    Quaternion.Euler(0f, fp.Yaw, 0f),
                    new Vector3(0.24f * fp.Scale, 0.014f, 0.44f * fp.Scale));
                Color fCol = Color.Lerp(new Color(0.72f, 0.22f, 0.24f, 1f), new Color(0.50f, 0.025f, 0.055f, 1f), fp.Alpha);
                _footprintColors[footBatch] = fCol;
                footBatch++;
            }
            if (footBatch > 0 && _splatMesh != null)
            {
                var rpFoot = new RenderParams(bloodMat)
                {
                    matProps = _footprintMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true
                };
                _footprintMpb.SetVectorArray("_BaseColor", _footprintColors);
                Graphics.RenderMeshInstanced(rpFoot, _splatMesh, 0, _footprintMatrices, footBatch);
            }

            // Render airborne juicy directional crimson blood droplet streaks oriented along velocity!
            int bloodPartBatch = 0;
            for (int i = 0; i < MaxBloodParticles; i++)
            {
                if (!_bloodParticles[i].Active) continue;
                ref var bp = ref _bloodParticles[i];
                float frac = Mathf.Clamp01(bp.Life / Mathf.Max(0.01f, bp.MaxLife));
                float s = bp.Scale * Mathf.Lerp(0.35f, 1.0f, frac);
                float spd = bp.Velocity.magnitude;
                Quaternion streakRot = spd > 0.35f
                    ? Quaternion.LookRotation(bp.Velocity / spd, Vector3.up)
                    : Quaternion.Euler(Time.time * 420f + i * 31f, Time.time * 360f + i * 19f, 0f);
                float stretch = Mathf.Clamp(1.0f + spd * 0.18f, 1.0f, 2.8f);
                _bloodPartMatrices[bloodPartBatch] = Matrix4x4.TRS(
                    bp.Position,
                    streakRot,
                    new Vector3(s * 0.72f, s * 0.72f, s * stretch));
                _bloodPartColors[bloodPartBatch] = bp.Color;
                bloodPartBatch++;
            }

            if (bloodPartBatch > 0 && _bevelHeadMesh != null)
            {
                var rpBp = new RenderParams(bloodMat)
                {
                    matProps = _bloodPartMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true
                };
                _bloodPartMpb.SetVectorArray("_BaseColor", _bloodPartColors);
                Graphics.RenderMeshInstanced(rpBp, _bevelHeadMesh, 0, _bloodPartMatrices, bloodPartBatch);
            }

            // Render Stage Boss shockwave rings & pulsing Black Friday Mega-Santa gift-box bombs (Spec 021)
            int giftBatch = 0;
            for (int i = 0; i < MaxBossHazards; i++)
            {
                if (!_bossHazards[i].Active) continue;
                ref var h = ref _bossHazards[i];
                if (h.IsGiftBomb)
                {
                    float u = Mathf.Clamp01(h.Age / Mathf.Max(0.05f, h.Duration));
                    float warnPulse = 0.5f + 0.5f * Mathf.Sin(Time.time * (10f + u * 22f));
                    float sz = 0.85f + warnPulse * 0.22f;
                    Vector3 boxPos = h.Position + Vector3.up * (sz * 0.5f);
                    if (giftBatch + 2 <= _hazardCubeMatrices.Length)
                    {
                        _hazardCubeMatrices[giftBatch] = Matrix4x4.TRS(boxPos, Quaternion.Euler(0f, Time.time * 90f + i * 35f, 0f), new Vector3(sz, sz, sz));
                        _hazardCubeColors[giftBatch] = Color.Lerp(h.Color, Color.white, warnPulse * 0.45f);
                        giftBatch++;
                        _hazardCubeMatrices[giftBatch] = Matrix4x4.TRS(boxPos, Quaternion.Euler(0f, Time.time * 90f + i * 35f, 0f), new Vector3(sz * 1.08f, sz * 1.06f, sz * 0.22f));
                        _hazardCubeColors[giftBatch] = new Color(1.00f, 0.84f, 0.18f);
                        giftBatch++;
                    }
                    // Telegraph blast radius ring on floor
                    if (_auraRingMesh != null && _mastermindAuraMat != null)
                    {
                        Color bombCol = HighContrastTelegraphs
                            ? HighContrastTelegraphPalette.ElectricCyan
                            : new Color(1.00f, 0.24f, 0.16f, 0.85f);
                        _mastermindAuraMat.color = bombCol;
                        if (_mastermindAuraMat.HasProperty("_BaseColor")) _mastermindAuraMat.SetColor("_BaseColor", bombCol);
                        Matrix4x4 rMtx = Matrix4x4.TRS(new Vector3(h.Position.x, h.Position.y + 0.06f, h.Position.z), Quaternion.identity, new Vector3(h.MaxRadius, 1f, h.MaxRadius));
                        Graphics.DrawMesh(_auraRingMesh, rMtx, _mastermindAuraMat, 0);
                        if (HighContrastTelegraphs)
                        {
                            _mastermindAuraMat.color = HighContrastTelegraphPalette.CanaryYellow;
                            if (_mastermindAuraMat.HasProperty("_BaseColor")) _mastermindAuraMat.SetColor("_BaseColor", HighContrastTelegraphPalette.CanaryYellow);
                            Matrix4x4 rInnerMtx = Matrix4x4.TRS(new Vector3(h.Position.x, h.Position.y + 0.08f, h.Position.z), Quaternion.identity, new Vector3(h.MaxRadius * 0.92f, 1f, h.MaxRadius * 0.92f));
                            Graphics.DrawMesh(_auraRingMesh, rInnerMtx, _mastermindAuraMat, 0);
                        }
                    }
                }
                else if (_auraRingMesh != null && _mastermindAuraMat != null)
                {
                    Color waveCol = HighContrastTelegraphs ? HighContrastTelegraphPalette.ElectricCyan : h.Color;
                    _mastermindAuraMat.color = waveCol;
                    if (_mastermindAuraMat.HasProperty("_BaseColor")) _mastermindAuraMat.SetColor("_BaseColor", waveCol);
                    Matrix4x4 rMtx = Matrix4x4.TRS(new Vector3(h.Position.x, h.Position.y + 0.08f, h.Position.z), Quaternion.identity, new Vector3(h.Radius, 1f, h.Radius));
                    Graphics.DrawMesh(_auraRingMesh, rMtx, _mastermindAuraMat, 0);
                }
            }
            if (giftBatch > 0 && _cubeMesh != null && _hazardMpb != null)
            {
                var rpHaz = new RenderParams(_instancedMat) { matProps = _hazardMpb };
                _hazardMpb.SetVectorArray("_BaseColor", _hazardCubeColors);
                Graphics.RenderMeshInstanced(rpHaz, _cubeMesh, 0, _hazardCubeMatrices, giftBatch);
            }

            // Render pulsing Stage Boss Attack Telegraph Danger Rings (~0.85s windup warning — Spec 029 + Spec 032 High-Contrast!)
            if (_auraRingMesh != null && _mastermindAuraMat != null && _telegraphOuterMpb != null && _telegraphInnerMpb != null)
            {
                for (int i = 0; i < MaxBossTelegraphs; i++)
                {
                    if (!_bossTelegraphs[i].Active) continue;
                    ref var tg = ref _bossTelegraphs[i];
                    float u = Mathf.Clamp01(tg.Age / Mathf.Max(0.05f, tg.Duration));
                    float flash = 0.5f + 0.5f * Mathf.Sin(Time.time * (14f + u * 26f));
                    Color outerCol = ZombieController.ResolveTelegraphOuterColor(
                        HighContrastTelegraphs,
                        new Color(1.00f, 0.10f, 0.10f, 0.94f),
                        new Color(1.00f, 0.84f, 0.16f, 0.98f),
                        flash);
                    Color innerCol = ZombieController.ResolveTelegraphInnerColor(
                        HighContrastTelegraphs,
                        new Color(1.00f, 0.78f, 0.12f, 0.82f),
                        new Color(1.00f, 0.22f, 0.10f, 0.94f),
                        u);

                    _telegraphOuterMpb.SetColor("_BaseColor", outerCol);
                    _telegraphOuterMpb.SetColor("_Color", outerCol);
                    Matrix4x4 outerMtx = Matrix4x4.TRS(
                        new Vector3(tg.Position.x, tg.Position.y + 0.06f, tg.Position.z),
                        Quaternion.Euler(0f, Time.time * 45f, 0f),
                        new Vector3(tg.MaxRadius, 1.35f, tg.MaxRadius));
                    Graphics.DrawMesh(_auraRingMesh, outerMtx, _mastermindAuraMat, 0, null, 0, _telegraphOuterMpb);

                    if (HighContrastTelegraphs)
                    {
                        // Double-stroked Canary Yellow inner accent ring paired with Electric Cyan outer ring!
                        _telegraphInnerMpb.SetColor("_BaseColor", HighContrastTelegraphPalette.CanaryYellow);
                        _telegraphInnerMpb.SetColor("_Color", HighContrastTelegraphPalette.CanaryYellow);
                        Matrix4x4 rimMtx = Matrix4x4.TRS(
                            new Vector3(tg.Position.x, tg.Position.y + 0.08f, tg.Position.z),
                            Quaternion.Euler(0f, -Time.time * 45f, 0f),
                            new Vector3(tg.MaxRadius * 0.93f, 1.25f, tg.MaxRadius * 0.93f));
                        Graphics.DrawMesh(_auraRingMesh, rimMtx, _mastermindAuraMat, 0, null, 0, _telegraphInnerMpb);
                    }

                    float chargeR = Mathf.Lerp(Mathf.Max(0.9f, tg.MaxRadius * 0.16f), tg.MaxRadius, u);
                    _telegraphInnerMpb.SetColor("_BaseColor", innerCol);
                    _telegraphInnerMpb.SetColor("_Color", innerCol);
                    Matrix4x4 innerMtx = Matrix4x4.TRS(
                        new Vector3(tg.Position.x, tg.Position.y + 0.09f, tg.Position.z),
                        Quaternion.Euler(0f, -Time.time * 90f, 0f),
                        new Vector3(chargeR, 1.0f, chargeR));
                    Graphics.DrawMesh(_auraRingMesh, innerMtx, _mastermindAuraMat, 0, null, 0, _telegraphInnerMpb);
                }
            }

            // Render flying tumbling zombie accessories on kill (baseball cap, crooked tie, sunglasses, shopping bag — Spec 029!)
            int accBatch = 0;
            for (int i = 0; i < MaxFlyingAccessories && accBatch + 4 <= _accMatrices.Length; i++)
            {
                if (!_flyingAccessories[i].Active) continue;
                ref var fa = ref _flyingAccessories[i];
                float fadeScale = fa.Life < 0.45f ? Mathf.Clamp01(fa.Life / 0.45f) : 1.0f;
                float s = fa.Scale * fadeScale;
                if (s <= 0.02f) continue;

                Quaternion rot = Quaternion.Euler(fa.Angles);
                Vector3 pos = fa.Position;

                switch (fa.Kind)
                {
                    case ZombieAccessoryKind.BaseballCap:
                        // Cap dome crown + forward brim bill
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos, rot, new Vector3(0.36f * s, 0.20f * s, 0.36f * s));
                        _accColors[accBatch++] = fa.PrimaryColor;
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0f, -0.05f * s, 0.21f * s), rot, new Vector3(0.34f * s, 0.05f * s, 0.24f * s));
                        _accColors[accBatch++] = fa.AccentColor;
                        break;
                    case ZombieAccessoryKind.CrookedTie:
                        // Knot + long crooked office necktie blade
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0f, 0.18f * s, 0f), rot, new Vector3(0.14f * s, 0.12f * s, 0.09f * s));
                        _accColors[accBatch++] = fa.AccentColor;
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0f, -0.10f * s, 0f), rot, new Vector3(0.15f * s, 0.48f * s, 0.05f * s));
                        _accColors[accBatch++] = fa.PrimaryColor;
                        break;
                    case ZombieAccessoryKind.Sunglasses:
                        // Twin dark lenses + neon frame bridge
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(-0.12f * s, 0f, 0f), rot, new Vector3(0.15f * s, 0.11f * s, 0.06f * s));
                        _accColors[accBatch++] = fa.PrimaryColor;
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0.12f * s, 0f, 0f), rot, new Vector3(0.15f * s, 0.11f * s, 0.06f * s));
                        _accColors[accBatch++] = fa.PrimaryColor;
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0f, 0.03f * s, 0f), rot, new Vector3(0.42f * s, 0.045f * s, 0.05f * s));
                        _accColors[accBatch++] = fa.AccentColor;
                        break;
                    default: // ShoppingBag
                        // Boxy paper mall shopping tote + twin top handles
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos, rot, new Vector3(0.40f * s, 0.44f * s, 0.20f * s));
                        _accColors[accBatch++] = fa.PrimaryColor;
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0f, 0.26f * s, 0.06f * s), rot, new Vector3(0.20f * s, 0.10f * s, 0.04f * s));
                        _accColors[accBatch++] = fa.AccentColor;
                        _accMatrices[accBatch] = Matrix4x4.TRS(pos + rot * new Vector3(0f, 0.26f * s, -0.06f * s), rot, new Vector3(0.20f * s, 0.10f * s, 0.04f * s));
                        _accColors[accBatch++] = fa.AccentColor;
                        break;
                }
            }
            if (accBatch > 0 && _bevelTightMesh != null && _accMpb != null)
            {
                var rpAcc = new RenderParams(_instancedMat)
                {
                    matProps = _accMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                    receiveShadows = true
                };
                _accMpb.SetVectorArray("_BaseColor", _accColors);
                Graphics.RenderMeshInstanced(rpAcc, _bevelTightMesh, 0, _accMatrices, accBatch);
            }

            // Spec 031 + Spec 032: Render temporary glossy bubbling Sizzling Fryer Grease Pools (w/ Electric Cyan + Canary Yellow outline when HighContrastTelegraphs!)
            int greaseBatch = 0;
            for (int i = 0; i < MaxGreasePools && greaseBatch + 4 <= _greaseMatrices.Length; i++)
            {
                if (!_greasePools[i].Active) continue;
                ref var gp = ref _greasePools[i];
                float remain = gp.Lifetime - gp.Age;
                float spawnScale = Mathf.Clamp01(gp.Age / 0.18f);
                float fadeScale = remain < 0.85f ? Mathf.Clamp01(remain / 0.85f) : 1.0f;
                float rScale = gp.Radius * 2.0f * spawnScale * fadeScale;
                if (rScale <= 0.05f) continue;

                float sizzle = 0.5f + 0.5f * Mathf.Sin(Time.time * 11.5f + i * 2.1f);
                Quaternion gRot = Quaternion.Euler(0f, gp.Yaw, 0f);

                // Main glossy amber-gold sizzling puddle
                _greaseMatrices[greaseBatch] = Matrix4x4.TRS(gp.Position, gRot, new Vector3(rScale, 0.024f, rScale * 0.94f));
                _greaseColors[greaseBatch++] = Color.Lerp(new Color(0.92f, 0.54f, 0.06f, 0.96f), new Color(1.00f, 0.72f, 0.14f, 0.98f), sizzle * 0.45f);

                // Hot bright-gold inner bubbling shimmer core
                float coreScale = rScale * (0.62f + 0.08f * sizzle);
                _greaseMatrices[greaseBatch] = Matrix4x4.TRS(gp.Position + new Vector3(0f, 0.008f, 0f), gRot, new Vector3(coreScale, 0.022f, coreScale * 0.92f));
                _greaseColors[greaseBatch++] = new Color(1.00f, 0.82f, 0.22f, 0.98f);

                // Two animated popping oil bubbles on the puddle surface
                for (int b = 0; b < 2; b++)
                {
                    float bPhase = (Time.time * 2.6f + i * 1.3f + b * 0.5f) % 1.0f;
                    float bAng = gp.Yaw * Mathf.Deg2Rad + b * 2.7f + i;
                    float bDist = gp.Radius * 0.48f * fadeScale;
                    float bDia = (0.28f + 0.42f * Mathf.Sin(bPhase * Mathf.PI)) * fadeScale;
                    Vector3 bPos = gp.Position + new Vector3(Mathf.Cos(bAng) * bDist, 0.03f + bPhase * 0.04f, Mathf.Sin(bAng) * bDist);
                    _greaseMatrices[greaseBatch] = Matrix4x4.TRS(bPos, Quaternion.identity, new Vector3(bDia, 0.06f * fadeScale, bDia));
                    _greaseColors[greaseBatch++] = new Color(1.00f, 0.92f, 0.46f, 0.95f);
                }

                // High-contrast colorblind double-stroked outline around active sizzling grease hazard!
                if (HighContrastTelegraphs && _auraRingMesh != null && _mastermindAuraMat != null && _telegraphOuterMpb != null && _telegraphInnerMpb != null)
                {
                    float gRad = gp.Radius * spawnScale * fadeScale;
                    _telegraphOuterMpb.SetColor("_BaseColor", HighContrastTelegraphPalette.ElectricCyan);
                    _telegraphOuterMpb.SetColor("_Color", HighContrastTelegraphPalette.ElectricCyan);
                    Graphics.DrawMesh(_auraRingMesh, Matrix4x4.TRS(gp.Position + Vector3.up * 0.06f, Quaternion.identity, new Vector3(gRad, 1.15f, gRad)), _mastermindAuraMat, 0, null, 0, _telegraphOuterMpb);

                    _telegraphInnerMpb.SetColor("_BaseColor", HighContrastTelegraphPalette.CanaryYellow);
                    _telegraphInnerMpb.SetColor("_Color", HighContrastTelegraphPalette.CanaryYellow);
                    Graphics.DrawMesh(_auraRingMesh, Matrix4x4.TRS(gp.Position + Vector3.up * 0.08f, Quaternion.identity, new Vector3(gRad * 0.92f, 1.0f, gRad * 0.92f)), _mastermindAuraMat, 0, null, 0, _telegraphInnerMpb);
                }
            }
            if (greaseBatch > 0 && _splatMesh != null && _greaseMpb != null)
            {
                var rpGrease = new RenderParams(_bloodDecalMat != null ? _bloodDecalMat : _instancedMat)
                {
                    matProps = _greaseMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true
                };
                _greaseMpb.SetVectorArray("_BaseColor", _greaseColors);
                Graphics.RenderMeshInstanced(rpGrease, _splatMesh, 0, _greaseMatrices, greaseBatch);
            }

            // Spec 031: Render ricochet sparks, polycarbonate riot-shield shards & rising grease steam puffs
            int sparkBatch = 0;
            for (int i = 0; i < MaxEliteSparks; i++)
            {
                if (!_eliteSparks[i].Active) continue;
                ref var sp = ref _eliteSparks[i];
                float frac = Mathf.Clamp01(sp.Life / Mathf.Max(0.01f, sp.MaxLife));
                float s = sp.IsSteam
                    ? sp.Scale * Mathf.Lerp(1.65f, 0.55f, frac)
                    : sp.Scale * Mathf.Lerp(0.35f, 1.0f, frac);
                Quaternion rot = sp.IsSteam
                    ? Quaternion.identity
                    : Quaternion.Euler(Time.time * 540f + i * 29f, Time.time * 420f + i * 17f, 0f);
                _sparkMatrices[sparkBatch] = Matrix4x4.TRS(sp.Position, rot, new Vector3(s, s, s * (sp.IsSteam ? 1.0f : 1.65f)));
                _sparkColors[sparkBatch] = sp.Color;
                sparkBatch++;
            }
            if (sparkBatch > 0 && _bevelHeadMesh != null && _sparkMpb != null)
            {
                var rpSpark = new RenderParams(_instancedMat)
                {
                    matProps = _sparkMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = false
                };
                _sparkMpb.SetVectorArray("_BaseColor", _sparkColors);
                Graphics.RenderMeshInstanced(rpSpark, _bevelHeadMesh, 0, _sparkMatrices, sparkBatch);
            }
        }
    }
}


