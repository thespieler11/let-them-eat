using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;

namespace LetThemEat.Player
{
    /// <summary>
    /// Twin-Stick Shooter + Megabonk 3D Movement Controller:
    /// - Dynamic facing-follow & below-2F camera overlooking both stories of the mall (Q/E/LB/RB/RMB overrides angle)
    /// - WASD moves relative to camera (Left Stick)
    /// - Mouse cursor raycasts onto player's floor plane (or Arrow Keys) to aim 360 degrees (Right Stick)
    /// - Left-Click Hold (or Arrow Keys) fires weapons strictly in your aimed direction!
    /// - Space = Mild Hop (Vault low walls & 2F railings — watch fall dmg!) | Shift/Ctrl = Slope-Boosted Slide down 2-story escalators!
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        public RunStats Stats { get; private set; }
        public MallGenerator Mall { get; private set; }

        public Vector3 Velocity;
        public Vector3 AimDirection { get; private set; } = Vector3.forward;
        public Vector3 AimWorldPoint { get; private set; }
        public Vector3 FacingDirection { get; private set; } = Vector3.forward;
        public Vector3 VisualFacingDirection { get; set; } = Vector3.forward;
        public AimControlMode AimMode { get; private set; } = AimControlMode.Auto;
        public bool ManualAutoFire { get; private set; } = false;
        public ControlConfig ControlCfg { get; private set; } = new ControlConfig();
        public bool IsFiring { get; private set; }
        public bool IsManualTriggerHeld { get; private set; }
        public bool IsManualOverrideActive { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsSliding { get; private set; }
        public float CameraYaw { get; private set; }
        public float FacingYaw { get; private set; }
        public bool IsCameraFollowingFacing { get; private set; } = true;
        public float CameraPitch { get; private set; } = 30f; // Clean 3rd-person mouse-steer pitch (Spec 023: 20..42 deg)
        public CameraConfig CameraCfg { get; private set; } = new CameraConfig();
        public Vector3 CurrentCameraPos { get; private set; }
        public float CurrentCameraDist { get; private set; } = 16.5f;
        public bool CameraUnderFloor2 { get; private set; }
        public int OccludedEscalatorCount { get; private set; }
        public int OccludedDeckPieceCount { get; private set; }
        public int OccludedStoreCount { get; private set; }
        public string[] OccludedStoreIds { get; private set; } = System.Array.Empty<string>();
        public float InvulnTimer { get; private set; }
        public float ScreenShake { get; set; }
        public float ShakeScale = 1.0f;
        public bool HighContrastTelegraphs = false;
        public float MouseSensitivityMult = 1.0f;
        public float CameraDistanceMult = 1.0f;
        public CoopPartnerController CoopPartner { get; set; }
        public bool IsDowned { get; private set; }
        private GameObject _p1DownedRingRoot;
        private MeshRenderer _p1DownedRingOuter;
        private MeshRenderer _p1DownedRingInner;
        public event System.Action<Vector3, Vector3> OnSlideStarted;
        public event System.Action<Vector3, Vector3, Vector3, bool> OnSkateTrailStep; // leftFoot, rightFoot, backDir, isSliding
        private float _skateTrailTimer;
        public string LastFallDamageText { get; private set; } = "";
        public float LastFallDamageTimer { get; private set; }

        // Mall Cop Segway mount state & real-world momentum/wide-arc gyro dynamics (Spec 024)
        public bool IsMountedOnSegway { get; private set; }
        public float SegwaySpeedMult { get; private set; } = 2.0f;
        public float SegwayAccel { get; private set; } = 9.0f;
        public float SegwayCoastDecel { get; private set; } = 5.5f;
        public float SegwayBrakeDecel { get; private set; } = 14.0f;
        public float SegwayReverseSpeedMult { get; private set; } = 0.55f;
        public float SegwayTurnRateLowSpeed { get; private set; } = 2.15f;
        public float SegwayTurnRateHighSpeed { get; private set; } = 0.68f;
        public float SegwayLateralGrip { get; private set; } = 6.5f;
        public float SegwayPlatformOffset { get; private set; } = 0.34f;
        public float SegwayLeanMaxPitch { get; private set; } = 14f;
        public float SegwayLeanMaxRoll { get; private set; } = 11f;
        public float SegwayLeanPitch { get; private set; }
        public float SegwayLeanRoll { get; private set; }
        public float SegwayTravelYaw { get; private set; }
        public float SegwayForwardSpeed { get; private set; }
        public float SegwayTurnRateCurrent { get; private set; }
        public float SegwaySpeed => Mathf.Abs(SegwayForwardSpeed);
        public bool IsUsingCC0Model { get; private set; }
        public bool IsUsingCC0WeaponModels { get; private set; }
        public bool IsUsingChunkyBevelRig { get; private set; } = true;
        public bool IsUsingOrganicSculptedRig { get; private set; } = true;
        public bool IsUsingHighDetailGuns { get; private set; } = true;

        public class SurvivorRigRefs
        {
            public Transform PelvisPivot;
            public Transform TorsoPivot;
            public Transform HeadPivot;
            public Transform LeftLegPivot;
            public Transform RightLegPivot;
            public Transform LeftShinPivot;
            public Transform RightShinPivot;
            public Transform LeftBootPivot;
            public Transform RightBootPivot;
            public Transform LeftShoulderCap;
            public Transform RightShoulderCap;
        }

        public const int ArmRightMain = 0;
        public const int ArmLeftMain = 1;
        public const int ArmGutTrikimbo = 2;
        public const int ArmGoroRight = 3;
        public const int ArmGoroLeft = 4;
        private const int ArmCount = 5;

        private int _jumpsUsed;
        private float _airPeakY;
        private bool _wasAirborne;
        private float _slideTimer;
        private Vector3 _slideDir;
        private float _segwayHeadingRad;
        private float _segwayLateralSpeed;
        private Transform _visualRoot;
        private Transform _armsRoot;
        private SurvivorRigRefs _rig;
        private float _animStridePhase;
        private float _animIdlePhase;
        private float _hitStaggerTimer;
        private Transform _reticleVisual;
        private readonly Transform[] _armPivots = new Transform[ArmCount];
        private readonly Vector3[] _armBaseLocalPos = new Vector3[ArmCount];
        private readonly float[] _armRecoilOffsets = new float[ArmCount];
        private readonly float[] _armRecoilPitch = new float[ArmCount];
        private readonly float[] _armRecoilYaw = new float[ArmCount];
        private readonly float[] _armRecoilTimer = new float[ArmCount];
        private readonly float[] _armRecoilDuration = new float[ArmCount];
        private readonly float[] _armRecoilStrength = new float[ArmCount];
        private readonly bool[] _armIsMeleePunch = new bool[ArmCount];
        private readonly int[] _armPunchComboStep = new int[ArmCount];
        private readonly int[] _armAltShotParity = new int[ArmCount];
        private readonly Transform[] _armLiveAccents = new Transform[ArmCount];
        private readonly Vector3?[] _armAimOverrides = new Vector3?[ArmCount];
        private readonly Transform[] _barrelTips = new Transform[ArmCount];
        private readonly Transform[] _muzzleFlashes = new Transform[ArmCount];
        private readonly MeshRenderer[] _muzzleFlashRenderers = new MeshRenderer[ArmCount];
        private readonly float[] _muzzleFlashTimers = new float[ArmCount];
        private int _lastRigSignature = int.MinValue;
        private Camera _cam;

        // Wave D Dynamic Transient Muzzle & Explosion Point Light (Spec 029)
        public Light MuzzleFlashLight { get; private set; }
        public bool IsMuzzleLightActive => MuzzleFlashLight != null && MuzzleFlashLight.enabled && _muzzleLightTimer > 0f;
        private float _muzzleLightTimer;
        private float _muzzleLightMaxDur = 0.085f;
        private float _muzzleLightPeakIntensity = 4.6f;
        private Vector3 _muzzleLightWorldPos;

        // Clean 3rd-Person Mouse-Steer Camera state (Spec 023)
        private float _userPitchDeg = 30f;
        private float _camCurrentPitch = 30f;
        private float _camCurrentDist = 16.5f;
        private float _camCurrentHeight = 10.2f;
        private Vector3 _camLeadOffset;
        private Vector3 _camAimLookAhead;
        private Vector3 _camBasePos;
        private bool _camInitialized;
        private Vector2 _lastValidInteriorXZ = new Vector2(0f, 7.5f);
        private readonly List<string> _occludedStoreIdsBuf = new List<string>(16);

        // Legacy fields kept null (Spec 023: ZERO crosshair reticle, ZERO floor auto-aim cone clutter!)
        private GameObject _autoConeRoot;
        private readonly GameObject[] _autoTargetRings = new GameObject[2];

        public void Initialize(
            RunStats stats,
            MallGenerator mall,
            Camera cam,
            CameraConfig cameraCfg = null,
            Vector3? spawnWorldPos = null,
            float initialYaw = 0f,
            bool preserveCurrentCameraPos = false)
        {
            Stats = stats;
            Mall = mall;
            _cam = cam;
            CameraCfg = cameraCfg ?? GameDatabase.EnsureLoaded().Camera ?? new CameraConfig();
            Vector3 startPos = spawnWorldPos.HasValue ? spawnWorldPos.Value : new Vector3(0f, 0.2f, 7.5f);
            transform.position = startPos;
            _lastValidInteriorXZ = new Vector2(startPos.x, startPos.z);
            Velocity = Vector3.zero;
            Vector3 initFwd = Quaternion.Euler(0f, initialYaw, 0f) * Vector3.forward;
            AimDirection = initFwd;
            FacingDirection = initFwd;
            VisualFacingDirection = initFwd;
            AimWorldPoint = transform.position + initFwd * 7.5f;
            IsFiring = false;
            IsManualTriggerHeld = false;
            IsManualOverrideActive = false;
            CameraYaw = initialYaw;
            FacingYaw = initialYaw;
            IsCameraFollowingFacing = true;
            _userPitchDeg = Mathf.Clamp(CameraCfg.defaultPitchDeg, CameraCfg.pitchMinDeg, CameraCfg.pitchMaxDeg);
            CameraPitch = _userPitchDeg;
            _camCurrentPitch = _userPitchDeg;
            _camCurrentDist = CameraCfg.atriumDist;
            _camCurrentHeight = CameraCfg.atriumTargetY;
            _camLeadOffset = Vector3.zero;
            _camAimLookAhead = Vector3.zero;
            if (preserveCurrentCameraPos && _cam != null)
            {
                _camBasePos = _cam.transform.position;
                _camInitialized = true;
            }
            else
            {
                _camInitialized = false;
            }
            CurrentCameraDist = CameraCfg.atriumDist;
            CameraUnderFloor2 = false;
            OccludedEscalatorCount = 0;
            OccludedDeckPieceCount = 0;
            OccludedStoreCount = 0;
            OccludedStoreIds = System.Array.Empty<string>();
            _occludedStoreIdsBuf.Clear();
            InvulnTimer = 0f;
            IsDowned = false;
            UpdateP1DownedRingVisual();
            IsGrounded = true;
            IsSliding = false;
            IsMountedOnSegway = false;
            SegwaySpeedMult = 1f;
            SegwayLeanPitch = 0f;
            SegwayLeanRoll = 0f;
            SegwayTravelYaw = initialYaw;
            SegwayForwardSpeed = 0f;
            SegwayTurnRateCurrent = 0f;
            _segwayHeadingRad = initialYaw * Mathf.Deg2Rad;
            _segwayLateralSpeed = 0f;
            _animStridePhase = 0f;
            _animIdlePhase = 0f;
            _hitStaggerTimer = 0f;
            _jumpsUsed = 0;
            _airPeakY = startPos.y;
            _wasAirborne = false;
            LastFallDamageText = "";
            LastFallDamageTimer = 0f;
            _lastRigSignature = int.MinValue;
            for (int i = 0; i < ArmCount; i++)
            {
                _muzzleFlashTimers[i] = 0f;
                _armRecoilOffsets[i] = 0f;
                _armRecoilPitch[i] = 0f;
                _armRecoilYaw[i] = 0f;
                _armRecoilTimer[i] = 0f;
                _armRecoilDuration[i] = 0.18f;
                _armRecoilStrength[i] = 1f;
                _armIsMeleePunch[i] = false;
                _armPunchComboStep[i] = 0;
                _armAimOverrides[i] = null;
            }

            BuildCharacterVisual(stats.Character);
            EnsureMuzzleFlashLight();
            _muzzleLightTimer = 0f;
            if (MuzzleFlashLight != null)
            {
                MuzzleFlashLight.intensity = 0f;
                MuzzleFlashLight.enabled = false;
            }
            SyncArmRigIfNeeded();
            HideAimVisuals();
            if (!preserveCurrentCameraPos)
            {
                UpdateDynamicCamera(0.016f, 0f);
            }
        }

        public void SetVisualActive(bool active)
        {
            if (_visualRoot != null && _visualRoot.gameObject.activeSelf != active)
                _visualRoot.gameObject.SetActive(active);
            if (!active) HideAimVisuals();
        }

        public CameraDebugState GetCameraDebugState()
        {
            return new CameraDebugState
            {
                Pos = CurrentCameraPos,
                Pitch = CameraPitch,
                Dist = CurrentCameraDist,
                CamYaw = CameraYaw,
                FacingYaw = FacingYaw,
                FollowingFacing = IsCameraFollowingFacing,
                UnderFloor2 = CameraUnderFloor2,
                AimLookAhead = _camAimLookAhead,
                OccludedEscalators = OccludedEscalatorCount,
                OccludedDeckPieces = OccludedDeckPieceCount,
                OccludedStores = OccludedStoreCount,
                OccludedStoreIds = OccludedStoreIds ?? System.Array.Empty<string>()
            };
        }

        public void SetControlSettings(AimControlMode mode, bool manualAutoFire, ControlConfig cfg = null)
        {
            AimMode = mode;
            ManualAutoFire = manualAutoFire;
            if (cfg != null) ControlCfg = cfg;
            if (FacingDirection.sqrMagnitude < 0.001f) FacingDirection = Vector3.forward;
            if (AimDirection.sqrMagnitude < 0.001f) AimDirection = FacingDirection;
        }

        public void SetArmAimDirection(int armIndex, Vector3? worldDir)
        {
            if (armIndex >= 0 && armIndex < ArmCount)
                _armAimOverrides[armIndex] = worldDir;
        }

        public void ClearArmAimDirections()
        {
            for (int i = 0; i < ArmCount; i++) _armAimOverrides[i] = null;
        }

        public void HideAimVisuals()
        {
            if (_reticleVisual != null) _reticleVisual.gameObject.SetActive(false);
            if (_autoConeRoot != null) _autoConeRoot.SetActive(false);
            for (int i = 0; i < _autoTargetRings.Length; i++)
            {
                if (_autoTargetRings[i] != null) _autoTargetRings[i].SetActive(false);
            }
        }

        public void SetSegwayMounted(
            bool mounted,
            float speedMult = 2.0f,
            float accel = 9.0f,
            float platformOffset = 0.34f,
            float leanMaxPitch = 14f,
            float leanMaxRoll = 11f,
            float initialYaw = 0f,
            SegwayConfig cfg = null)
        {
            IsMountedOnSegway = mounted;
            SegwaySpeedMult = mounted ? Mathf.Max(1f, cfg != null ? cfg.speedMultiplier : speedMult) : 1f;
            SegwayAccel = Mathf.Max(1f, cfg != null ? cfg.accel : accel);
            SegwayCoastDecel = cfg != null ? Mathf.Max(0.5f, cfg.coastDecel) : 5.5f;
            SegwayBrakeDecel = cfg != null ? Mathf.Max(1f, cfg.brakeDecel) : 14.0f;
            SegwayReverseSpeedMult = cfg != null ? Mathf.Clamp(cfg.reverseMaxSpeedMult, 0.25f, 1.0f) : 0.55f;
            SegwayTurnRateLowSpeed = cfg != null ? Mathf.Max(0.4f, cfg.turnRateLowSpeed) : 2.15f;
            SegwayTurnRateHighSpeed = cfg != null ? Mathf.Max(0.15f, cfg.turnRateHighSpeed) : 0.68f;
            SegwayLateralGrip = cfg != null ? Mathf.Max(1.0f, cfg.lateralGrip) : 6.5f;
            SegwayPlatformOffset = cfg != null ? cfg.platformHeightOffset : platformOffset;
            SegwayLeanMaxPitch = cfg != null ? cfg.leanMaxPitchDeg : leanMaxPitch;
            SegwayLeanMaxRoll = cfg != null ? cfg.leanMaxRollDeg : leanMaxRoll;

            if (mounted)
            {
                // Disable slide & cancel any airborne state cleanly upon stepping onto the Segway
                IsSliding = false;
                _slideTimer = 0f;
                Velocity.y = 0f;
                IsGrounded = true;
                _wasAirborne = false;
                _jumpsUsed = 0;
                _airPeakY = transform.position.y;
                SegwayTravelYaw = initialYaw;
                _segwayHeadingRad = initialYaw * Mathf.Deg2Rad;
                Vector3 fwd = new Vector3(Mathf.Sin(_segwayHeadingRad), 0f, Mathf.Cos(_segwayHeadingRad));
                SegwayForwardSpeed = Vector3.Dot(new Vector3(Velocity.x, 0f, Velocity.z), fwd);
                _segwayLateralSpeed = 0f;
                SegwayTurnRateCurrent = 0f;
            }
            else
            {
                SegwayLeanPitch = 0f;
                SegwayLeanRoll = 0f;
                SegwayForwardSpeed = 0f;
                SegwayTurnRateCurrent = 0f;
                _segwayLateralSpeed = 0f;
            }
        }

        public SegwayDynamicsDebugState GetSegwayDynamics()
        {
            return new SegwayDynamicsDebugState
            {
                Speed = IsMountedOnSegway ? SegwaySpeed : new Vector2(Velocity.x, Velocity.z).magnitude,
                HeadingYaw = SegwayTravelYaw,
                TurnRateCurrent = SegwayTurnRateCurrent,
                PitchLean = SegwayLeanPitch,
                BankLean = SegwayLeanRoll,
                TurnRateHighSpeed = SegwayTurnRateHighSpeed,
                TurnRateLowSpeed = SegwayTurnRateLowSpeed,
                Accel = SegwayAccel,
                CoastDecel = SegwayCoastDecel,
                BrakeDecel = SegwayBrakeDecel,
                SpeedMult = IsMountedOnSegway ? SegwaySpeedMult : 1f
            };
        }

        public void SetDowned(bool downed)
        {
            IsDowned = downed;
            if (downed)
            {
                Velocity = Vector3.zero;
                IsSliding = false;
                _slideTimer = 0f;
                IsFiring = false;
                IsManualTriggerHeld = false;
                IsManualOverrideActive = false;
                if (Stats != null) Stats.P1Downed = true;
            }
            else
            {
                if (Stats != null) Stats.P1Downed = false;
            }
            UpdateP1DownedRingVisual();
        }

        public void Revive(float hpFraction = 0.5f, float invulnSec = 2.5f)
        {
            if (Stats != null)
            {
                Stats.CurrentHp = Mathf.Max(1f, Stats.MaxHp * Mathf.Clamp(hpFraction, 0.1f, 1f));
                Stats.P1Downed = false;
            }
            IsDowned = false;
            InvulnTimer = Mathf.Max(InvulnTimer, invulnSec);
            Velocity = Vector3.zero;
            UpdateP1DownedRingVisual();
        }

        private void EnsureP1DownedRing()
        {
            if (_p1DownedRingRoot != null) return;
            Shader toon = ResolveToonShader();
            _p1DownedRingRoot = new GameObject("P1DownedCoopRing");
            _p1DownedRingRoot.transform.SetParent(transform, false);
            _p1DownedRingRoot.transform.localPosition = Vector3.zero;

            var outer = ProceduralOrganicMesh.CreatePart(
                "OuterRing",
                OrganicMeshKind.Cylinder,
                _p1DownedRingRoot.transform,
                new Vector3(0f, 0.032f, 0f),
                new Vector3(2.25f, 0.025f, 2.25f),
                CreateStyledMaterial(toon, new Color(1.00f, 0.24f, 0.28f), 1.6f),
                Quaternion.identity,
                castShadows: false);
            _p1DownedRingOuter = outer.GetComponent<MeshRenderer>();

            var inner = ProceduralOrganicMesh.CreatePart(
                "InnerRing",
                OrganicMeshKind.Cylinder,
                _p1DownedRingRoot.transform,
                new Vector3(0f, 0.044f, 0f),
                new Vector3(1.55f, 0.020f, 1.55f),
                CreateStyledMaterial(toon, new Color(1.00f, 0.84f, 0.20f), 1.4f),
                Quaternion.identity,
                castShadows: false);
            _p1DownedRingInner = inner.GetComponent<MeshRenderer>();
        }

        private void UpdateP1DownedRingVisual()
        {
            if (!IsDowned)
            {
                if (_p1DownedRingRoot != null && _p1DownedRingRoot.activeSelf)
                    _p1DownedRingRoot.SetActive(false);
                return;
            }

            EnsureP1DownedRing();
            if (!_p1DownedRingRoot.activeSelf) _p1DownedRingRoot.SetActive(true);

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 9.0f);
            float scale = 1.0f + 0.14f * pulse;
            _p1DownedRingRoot.transform.localScale = new Vector3(scale, 1f, scale);

            Color outerCol = HighContrastTelegraphs
                ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, 0.35f * pulse)
                : Color.Lerp(new Color(1.00f, 0.24f, 0.28f), new Color(1.00f, 0.82f, 0.20f), 0.35f * pulse);
            Color innerCol = HighContrastTelegraphs
                ? Color.Lerp(HighContrastTelegraphPalette.CanaryYellow, HighContrastTelegraphPalette.ElectricCyan, 0.35f * pulse)
                : Color.Lerp(new Color(1.00f, 0.84f, 0.20f), Color.white, 0.25f * pulse);

            if (_p1DownedRingOuter != null && _p1DownedRingOuter.sharedMaterial != null)
            {
                var mat = _p1DownedRingOuter.sharedMaterial;
                mat.color = outerCol;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", outerCol);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", outerCol * 1.9f);
            }
            if (_p1DownedRingInner != null && _p1DownedRingInner.sharedMaterial != null)
            {
                var mat = _p1DownedRingInner.sharedMaterial;
                mat.color = innerCol;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", innerCol);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", innerCol * 1.8f);
            }
        }

        public static Shader ResolveToonShaderPublic() => ResolveToonShader();
        public static Material CreateStyledMaterialPublic(Shader shader, Color color, float emissiveStrength = 0f)
            => CreateStyledMaterial(shader, color, emissiveStrength);

        private static Shader ResolveToonShader()
        {
            return Shader.Find("LetThemEat/ToonMallURP")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
        }

        public static string ResolveCharacterModelPath(CharacterData ch)
        {
            if (ch != null && !string.IsNullOrEmpty(ch.modelResourcePath))
                return ch.modelResourcePath;
            if (ch == null) return "Models/Characters/Smooth_Male_Shirt";
            switch (ch.id)
            {
                case CharacterId.ChefBuck:      return "Models/Characters/Smooth_Male_Shirt";
                case CharacterId.SargeantSlaw:  return "Models/Characters/Smooth_Male_Suit";
                case CharacterId.VexSixShooter: return "Models/Characters/Smooth_Male_Casual";
                case CharacterId.SkaterTina:    return "Models/Characters/Smooth_Female_Alternative";
                case CharacterId.OfficerPaul:   return "Models/Characters/Smooth_Male_Suit";
                case CharacterId.JanitorLou:    return "Models/Characters/Smooth_Male_Shirt";
                case CharacterId.NyxGoth:       return "Models/Characters/Smooth_Female_Alternative";
                case CharacterId.BoomerBob:     return "Models/Characters/Smooth_Male_Casual";
                default:                        return "Models/Characters/Smooth_Male_Shirt";
            }
        }

        public static string ResolveCharacterTexturePath(CharacterData ch)
        {
            if (ch != null && !string.IsNullOrEmpty(ch.modelTexturePath))
                return ch.modelTexturePath;
            return "";
        }

        public static string ResolveWeaponModelPath(WeaponId id)
        {
            switch (id)
            {
                case WeaponId.Shotgun: return "Models/Weapons/Shotgun";
                case WeaponId.Pistol:  return "Models/Weapons/Pistol";
                case WeaponId.AR:      return "Models/Weapons/Rifle";
                case WeaponId.SMG:     return "Models/Weapons/P90";
                case WeaponId.Sniper:  return "Models/Weapons/SniperRifle";
                default:               return "";
            }
        }

        private static bool IsBuiltinMedievalPropName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("axe") || n.Contains("sword") || n.Contains("shield") ||
                   n.Contains("dagger") || n.Contains("crossbow") || n.Contains("arrow") ||
                   n.Contains("quiver") || n.Contains("mug") || n.Contains("staff") ||
                   n.Contains("wand") || n.Contains("spellbook") || n.Contains("smokebomb") ||
                   n.Contains("knife") || n.Contains("weapon");
        }

        private static GameObject CreateSmoothPart(
            PrimitiveType primitive,
            string name,
            Vector3 localPos,
            Vector3 scale,
            Color color,
            Shader shader,
            Transform parent,
            Vector3? eulerAngles = null,
            float emissiveStrength = 0f)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (eulerAngles.HasValue) go.transform.localRotation = Quaternion.Euler(eulerAngles.Value);
            var col = go.GetComponent<Collider>();
            if (col != null) Object.Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = CreateStyledMaterial(shader, color, emissiveStrength);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            mr.receiveShadows = true;
            return go;
        }

        private static GameObject CreateBevelPart(
            string name,
            Vector3 localPos,
            Vector3 scale,
            Color color,
            Shader shader,
            Transform parent,
            BevelStyle style = BevelStyle.Chunky,
            Vector3? eulerAngles = null,
            float emissiveStrength = 0f,
            bool castShadows = true)
        {
            Quaternion rot = eulerAngles.HasValue ? Quaternion.Euler(eulerAngles.Value) : Quaternion.identity;
            return ProceduralBevelMesh.CreateBevelBox(
                name,
                parent,
                localPos,
                scale,
                CreateStyledMaterial(shader, color, emissiveStrength),
                style,
                rot,
                castShadows);
        }

        private static GameObject CreateOrganicPart(
            string name,
            OrganicMeshKind kind,
            Vector3 localPos,
            Vector3 scale,
            Color color,
            Shader shader,
            Transform parent,
            Vector3? eulerAngles = null,
            float emissiveStrength = 0f,
            bool castShadows = true)
        {
            Quaternion rot = eulerAngles.HasValue ? Quaternion.Euler(eulerAngles.Value) : Quaternion.identity;
            return ProceduralOrganicMesh.CreatePart(
                name,
                kind,
                parent,
                localPos,
                scale,
                CreateStyledMaterial(shader, color, emissiveStrength),
                rot,
                castShadows);
        }

        private static GameObject CreateCylinderAlongZ(
            string name,
            Vector3 localPos,
            float diameterX,
            float diameterY,
            float lengthZ,
            Color color,
            Shader shader,
            Transform parent,
            float emissiveStrength = 0f,
            bool castShadows = true,
            Vector3? extraEuler = null)
        {
            Quaternion rot = Quaternion.Euler(90f, 0f, 0f);
            if (extraEuler.HasValue) rot = Quaternion.Euler(extraEuler.Value) * rot;
            return ProceduralOrganicMesh.CreatePart(
                name,
                OrganicMeshKind.Cylinder,
                parent,
                localPos,
                new Vector3(diameterX, lengthZ, diameterY),
                CreateStyledMaterial(shader, color, emissiveStrength),
                rot,
                castShadows);
        }

        /// <summary>
        /// Backward-compatible overload shared by SecurityRoomLobby and external callers.
        /// Builds the sculpted organic Zombieville 3D x Minigore articulated survivor rig!
        /// </summary>
        public static GameObject BuildSurvivorBodyVisual(CharacterData ch, Transform parent, out bool usedCC0)
        {
            return BuildSurvivorBodyVisual(ch, parent, out usedCC0, out _);
        }

        /// <summary>
        /// Builds a smooth sculpted organic Zombieville 3D x Minigore articulated 3D survivor rig (~1.96u tall, Spec 026):
        /// - Zero flat Roblox boxes: smooth revolved TaperedTorso, SculptedHead, two-segment Capsule limbs, ChunkyBoot sneakers
        /// - Oversized expressive sculpted egg/pear head (~36% body height) with brow ridge, comic eyes, ears & signature headgear
        /// - All 8 survivors with tailored sculpted outfits (aprons, vests, hoodies, coveralls, backpacks, helmets, beanies)
        /// - Real-time soft shadow casting & receiving enabled on every single part!
        /// </summary>
        public static GameObject BuildSurvivorBodyVisual(CharacterData ch, Transform parent, out bool usedCC0, out SurvivorRigRefs rig)
        {
            string modelPath = ResolveCharacterModelPath(ch);
            usedCC0 = !string.IsNullOrEmpty(modelPath) && Resources.Load<GameObject>(modelPath) != null;

            var shader = ResolveToonShader();
            Color primary = ch != null ? ch.primaryColor : new Color(0.95f, 0.95f, 0.96f);
            Color accent = ch != null ? ch.accentColor : new Color(1.00f, 0.78f, 0.16f);
            Color skin = new Color(1.00f, 0.83f, 0.68f);
            Color skinShadow = new Color(0.92f, 0.72f, 0.57f);
            Color pants = new Color(0.18f, 0.22f, 0.32f);
            Color bootDark = new Color(0.12f, 0.13f, 0.17f);
            Color bootSole = new Color(0.90f, 0.92f, 0.95f);
            Color eyeWhite = new Color(0.98f, 0.99f, 1.00f);
            Color eyeInk = new Color(0.07f, 0.08f, 0.11f);
            Color steel = new Color(0.76f, 0.80f, 0.86f);

            if (ch != null)
            {
                if (ch.id == CharacterId.ChefBuck) pants = new Color(0.20f, 0.22f, 0.26f);
                else if (ch.id == CharacterId.SargeantSlaw) pants = new Color(0.12f, 0.18f, 0.34f);
                else if (ch.id == CharacterId.VexSixShooter) pants = new Color(0.18f, 0.20f, 0.28f);
                else if (ch.id == CharacterId.SkaterTina) pants = new Color(0.16f, 0.17f, 0.24f);
                else if (ch.id == CharacterId.OfficerPaul) pants = new Color(0.14f, 0.20f, 0.36f);
                else if (ch.id == CharacterId.JanitorLou) pants = new Color(0.14f, 0.46f, 0.48f);
                else if (ch.id == CharacterId.NyxGoth) pants = new Color(0.10f, 0.09f, 0.14f);
                else if (ch.id == CharacterId.BoomerBob) pants = new Color(0.20f, 0.24f, 0.30f);
            }

            var root = new GameObject("OrganicSculptedSurvivorRig");
            root.transform.SetParent(parent, false);

            rig = new SurvivorRigRefs();

            // 1. Sculpted Pelvis / Hip Pivot (y = 0.60u)
            var pelvis = new GameObject("PelvisPivot").transform;
            pelvis.SetParent(root.transform, false);
            pelvis.localPosition = new Vector3(0f, 0.60f, 0f);
            rig.PelvisPivot = pelvis;

            CreateOrganicPart("HipPelvis", OrganicMeshKind.Capsule, new Vector3(0f, -0.02f, 0f), new Vector3(0.46f, 0.72f, 0.48f), pants, shader, pelvis, new Vector3(0f, 0f, 90f));

            // 2. Two-Segment Articulated Organic Legs & Chunky Cartoon Sneakers/Boots (Left & Right)
            for (int side = -1; side <= 1; side += 2)
            {
                bool isLeft = side < 0;
                var legPivot = new GameObject(isLeft ? "LeftLegPivot" : "RightLegPivot").transform;
                legPivot.SetParent(pelvis, false);
                legPivot.localPosition = new Vector3(side * 0.20f, -0.04f, 0f);
                if (isLeft) rig.LeftLegPivot = legPivot; else rig.RightLegPivot = legPivot;

                // Smooth organic upper thigh capsule
                CreateOrganicPart(isLeft ? "ThighL" : "ThighR", OrganicMeshKind.Capsule, new Vector3(0f, -0.12f, 0f), new Vector3(0.30f, 0.28f, 0.31f), pants, shader, legPivot);

                // Articulated knee/shin pivot for smooth two-segment leg bending!
                var shinPivot = new GameObject(isLeft ? "LeftShinPivot" : "RightShinPivot").transform;
                shinPivot.SetParent(legPivot, false);
                shinPivot.localPosition = new Vector3(0f, -0.22f, 0f);
                if (isLeft) rig.LeftShinPivot = shinPivot; else rig.RightShinPivot = shinPivot;

                // Smooth organic calf/shin capsule + rounded knee pad accent
                CreateOrganicPart(isLeft ? "ShinL" : "ShinR", OrganicMeshKind.Capsule, new Vector3(0f, -0.11f, -0.01f), new Vector3(0.26f, 0.27f, 0.27f), Color.Lerp(pants, Color.black, 0.08f), shader, shinPivot);
                CreateOrganicPart(isLeft ? "KneePadL" : "KneePadR", OrganicMeshKind.Head, new Vector3(0f, -0.02f, 0.13f), new Vector3(0.18f, 0.14f, 0.10f), Color.Lerp(pants, accent, 0.28f), shader, shinPivot);

                var bootPivot = new GameObject(isLeft ? "LeftBootPivot" : "RightBootPivot").transform;
                bootPivot.SetParent(shinPivot, false);
                bootPivot.localPosition = new Vector3(0f, -0.22f, 0.04f);
                if (isLeft) rig.LeftBootPivot = bootPivot; else rig.RightBootPivot = bootPivot;

                // Chunky rounded cartoon sneaker/boot + thick contrasting sole & rubber toe cap!
                Color shoeCol = (ch != null && ch.id == CharacterId.SkaterTina) ? primary
                    : ((ch != null && ch.id == CharacterId.BoomerBob) ? new Color(0.54f, 0.32f, 0.14f) : bootDark);
                CreateOrganicPart(isLeft ? "BootUpperL" : "BootUpperR", OrganicMeshKind.Boot, new Vector3(0f, -0.02f, 0.04f), new Vector3(0.32f, 0.22f, 0.46f), shoeCol, shader, bootPivot);
                CreateOrganicPart(isLeft ? "BootSoleL" : "BootSoleR", OrganicMeshKind.Boot, new Vector3(0f, -0.10f, 0.04f), new Vector3(0.35f, 0.08f, 0.49f), bootSole, shader, bootPivot);
                CreateOrganicPart(isLeft ? "BootToeCapL" : "BootToeCapR", OrganicMeshKind.Head, new Vector3(0f, -0.05f, 0.22f), new Vector3(0.26f, 0.13f, 0.16f), Color.Lerp(bootSole, shoeCol, 0.35f), shader, bootPivot);
            }

            // 3. Smooth Barrel-Chested / Tapered-Waist Organic Torso Pivot (y = 0.64u relative to root)
            var torso = new GameObject("TorsoPivot").transform;
            torso.SetParent(pelvis, false);
            torso.localPosition = new Vector3(0f, 0.04f, 0f);
            rig.TorsoPivot = torso;

            // Plump vinyl-smooth revolved torso silhouette (zero sharp box corners!)
            CreateOrganicPart("TorsoCore", OrganicMeshKind.Torso, new Vector3(0f, 0.35f, 0f), new Vector3(0.88f, 0.74f, 0.62f), primary, shader, torso);
            // Smooth cylindrical utility belt + metallic buckle
            CreateOrganicPart("UtilityBelt", OrganicMeshKind.Cylinder, new Vector3(0f, 0.06f, 0.01f), new Vector3(0.76f, 0.13f, 0.56f), bootDark, shader, torso);
            CreateBevelPart("BeltBuckle", new Vector3(0f, 0.06f, 0.29f), new Vector3(0.18f, 0.12f, 0.07f), accent, shader, torso, BevelStyle.Tight, null, 0.35f);
            // Smooth rounded neck cylinder/capsule
            CreateOrganicPart("NeckCollar", OrganicMeshKind.Capsule, new Vector3(0f, 0.70f, 0f), new Vector3(0.32f, 0.18f, 0.30f), skinShadow, shader, torso);

            // Broad smooth rounded organic shoulder deltoid caps
            Color shCol = (ch != null && ch.id == CharacterId.NyxGoth)
                ? accent
                : Color.Lerp(primary, accent, 0.22f);
            var shL = CreateOrganicPart("ShoulderCapL", OrganicMeshKind.Head, new Vector3(-0.46f, 0.56f, 0f), new Vector3(0.32f, 0.30f, 0.32f), shCol, shader, torso);
            var shR = CreateOrganicPart("ShoulderCapR", OrganicMeshKind.Head, new Vector3(0.46f, 0.56f, 0f), new Vector3(0.32f, 0.30f, 0.32f), shCol, shader, torso);
            rig.LeftShoulderCap = shL.transform;
            rig.RightShoulderCap = shR.transform;

            // Character-distinct sculpted torso garments & back gear (All 8 Survivors!)
            if (ch != null && ch.id == CharacterId.ChefBuck)
            {
                // Sculpted butcher apron shell + curved red neckerchief + brass coat buttons
                CreateOrganicPart("ChefApronShell", OrganicMeshKind.Torso, new Vector3(0f, 0.24f, 0.09f), new Vector3(0.72f, 0.58f, 0.54f), new Color(0.99f, 0.97f, 0.93f), shader, torso);
                CreateOrganicPart("ChefApronBand", OrganicMeshKind.Cylinder, new Vector3(0f, 0.50f, 0.04f), new Vector3(0.78f, 0.08f, 0.56f), accent, shader, torso);
                CreateOrganicPart("ChefButtonL", OrganicMeshKind.Head, new Vector3(-0.14f, 0.58f, 0.29f), new Vector3(0.08f, 0.08f, 0.06f), new Color(0.95f, 0.78f, 0.20f), shader, torso);
                CreateOrganicPart("ChefButtonR", OrganicMeshKind.Head, new Vector3(0.14f, 0.58f, 0.29f), new Vector3(0.08f, 0.08f, 0.06f), new Color(0.95f, 0.78f, 0.20f), shader, torso);
                CreateOrganicPart("ChefNeckerchief", OrganicMeshKind.Cylinder, new Vector3(0f, 0.65f, 0.04f), new Vector3(0.48f, 0.11f, 0.42f), accent, shader, torso);
            }
            else if (ch != null && ch.id == CharacterId.SargeantSlaw)
            {
                // Sculpted tactical kevlar vest + gold star badge + shoulder radio + rounded tactical pack
                Color vestCol = new Color(0.10f, 0.16f, 0.32f);
                CreateOrganicPart("KevlarVest", OrganicMeshKind.Torso, new Vector3(0f, 0.37f, 0f), new Vector3(0.94f, 0.56f, 0.68f), vestCol, shader, torso);
                CreateOrganicPart("SlawGoldBadge", OrganicMeshKind.Cylinder, new Vector3(0.20f, 0.48f, 0.33f), new Vector3(0.15f, 0.05f, 0.15f), accent, shader, torso, new Vector3(90f, 0f, 0f), 0.55f);
                CreateOrganicPart("SlawRadioMic", OrganicMeshKind.Capsule, new Vector3(-0.24f, 0.55f, 0.31f), new Vector3(0.11f, 0.16f, 0.10f), bootDark, shader, torso);
                CreateOrganicPart("SlawBackPack", OrganicMeshKind.Capsule, new Vector3(0f, 0.38f, -0.34f), new Vector3(0.54f, 0.52f, 0.28f), new Color(0.15f, 0.20f, 0.30f), shader, torso);
            }
            else if (ch != null && ch.id == CharacterId.VexSixShooter)
            {
                // Sculpted arcade bomber jacket collar + glowing tee chest + diagonal bandolier strap
                CreateOrganicPart("VexInnerTee", OrganicMeshKind.Capsule, new Vector3(0f, 0.36f, 0.26f), new Vector3(0.34f, 0.56f, 0.14f), accent, shader, torso, null, 0.40f);
                CreateOrganicPart("VexBandolier", OrganicMeshKind.Capsule, new Vector3(0f, 0.38f, 0.28f), new Vector3(0.12f, 0.78f, 0.12f), bootDark, shader, torso, new Vector3(0f, 0f, 52f));
                CreateOrganicPart("VexJacketCollar", OrganicMeshKind.Cylinder, new Vector3(0f, 0.66f, -0.02f), new Vector3(0.62f, 0.14f, 0.48f), Color.Lerp(primary, Color.black, 0.22f), shader, torso);
            }
            else if (ch != null && ch.id == CharacterId.SkaterTina)
            {
                // Sculpted punk hoodie pouch + plush hood collar + rounded backpack + curved skateboard strapped on back!
                CreateOrganicPart("TinaHoodiePocket", OrganicMeshKind.Capsule, new Vector3(0f, 0.20f, 0.28f), new Vector3(0.24f, 0.52f, 0.14f), Color.Lerp(primary, Color.white, 0.14f), shader, torso, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("TinaHoodCollar", OrganicMeshKind.Head, new Vector3(0f, 0.64f, -0.14f), new Vector3(0.64f, 0.24f, 0.38f), primary, shader, torso);
                CreateOrganicPart("TinaBackpack", OrganicMeshKind.Capsule, new Vector3(0f, 0.36f, -0.34f), new Vector3(0.52f, 0.54f, 0.28f), accent, shader, torso);
                CreateOrganicPart("TinaDeckBack", OrganicMeshKind.Capsule, new Vector3(0f, 0.42f, -0.47f), new Vector3(0.28f, 0.90f, 0.08f), new Color(0.20f, 0.88f, 0.96f), shader, torso, new Vector3(0f, 0f, 16f));
            }
            else if (ch != null && ch.id == CharacterId.OfficerPaul)
            {
                // Sculpted hi-vis lime safety vest over mall cop shirt + reflective bands + round badge + walkie!
                Color hiVisLime = new Color(0.76f, 0.98f, 0.16f);
                Color hiVisOrange = new Color(1.00f, 0.50f, 0.10f);
                CreateOrganicPart("PaulHiVisVest", OrganicMeshKind.Torso, new Vector3(0f, 0.37f, 0f), new Vector3(0.92f, 0.56f, 0.66f), hiVisLime, shader, torso, null, 0.28f);
                CreateOrganicPart("PaulReflectStripe1", OrganicMeshKind.Cylinder, new Vector3(0f, 0.22f, 0.01f), new Vector3(0.84f, 0.08f, 0.62f), hiVisOrange, shader, torso, null, 0.45f);
                CreateOrganicPart("PaulReflectStripe2", OrganicMeshKind.Cylinder, new Vector3(0f, 0.46f, 0.01f), new Vector3(0.90f, 0.07f, 0.65f), new Color(0.92f, 0.96f, 1.00f), shader, torso, null, 0.55f);
                CreateOrganicPart("PaulCopBadge", OrganicMeshKind.Cylinder, new Vector3(0.20f, 0.50f, 0.33f), new Vector3(0.15f, 0.05f, 0.15f), new Color(1.00f, 0.82f, 0.18f), shader, torso, new Vector3(90f, 0f, 0f), 0.65f);
                CreateOrganicPart("PaulWalkie", OrganicMeshKind.Capsule, new Vector3(-0.24f, 0.52f, 0.31f), new Vector3(0.11f, 0.18f, 0.10f), bootDark, shader, torso);
            }
            else if (ch != null && ch.id == CharacterId.JanitorLou)
            {
                // Sculpted teal patched coveralls + curved chest bib + name patch + dangling brass janitor key ring!
                Color patchCol = new Color(0.12f, 0.42f, 0.44f);
                Color brass = new Color(0.98f, 0.80f, 0.20f);
                CreateOrganicPart("LouCoverallBib", OrganicMeshKind.Torso, new Vector3(0f, 0.38f, 0.05f), new Vector3(0.80f, 0.60f, 0.58f), Color.Lerp(primary, Color.white, 0.08f), shader, torso);
                CreateBevelPart("LouPocketL", new Vector3(-0.18f, 0.24f, 0.31f), new Vector3(0.18f, 0.16f, 0.06f), patchCol, shader, torso, BevelStyle.Tight);
                CreateBevelPart("LouNamePatch", new Vector3(0.18f, 0.50f, 0.31f), new Vector3(0.22f, 0.10f, 0.05f), new Color(0.98f, 0.94f, 0.82f), shader, torso, BevelStyle.Tight);
                CreateOrganicPart("LouKeyRing", OrganicMeshKind.Cylinder, new Vector3(0.45f, 0.04f, 0.12f), new Vector3(0.15f, 0.05f, 0.15f), brass, shader, torso, new Vector3(0f, 0f, 90f), 0.55f);
                CreateOrganicPart("LouKeyDangle1", OrganicMeshKind.Capsule, new Vector3(0.47f, -0.09f, 0.14f), new Vector3(0.06f, 0.17f, 0.05f), brass, shader, torso, new Vector3(0f, 0f, -12f), 0.45f);
                CreateOrganicPart("LouKeyDangle2", OrganicMeshKind.Capsule, new Vector3(0.44f, -0.10f, 0.08f), new Vector3(0.05f, 0.15f, 0.05f), steel, shader, torso, new Vector3(0f, 0f, 14f));
            }
            else if (ch != null && ch.id == CharacterId.NyxGoth)
            {
                // Cylindrical spiked choker + glowing violet chest crest + striped shoulder sleeves!
                Color bandViolet = new Color(0.74f, 0.22f, 1.00f);
                CreateOrganicPart("NyxChoker", OrganicMeshKind.Cylinder, new Vector3(0f, 0.68f, 0f), new Vector3(0.40f, 0.10f, 0.38f), bootDark, shader, torso);
                CreateOrganicPart("NyxSpikeF", OrganicMeshKind.Head, new Vector3(0f, 0.68f, 0.21f), new Vector3(0.07f, 0.07f, 0.09f), steel, shader, torso, null, 0.45f);
                CreateOrganicPart("NyxSpikeL", OrganicMeshKind.Head, new Vector3(-0.18f, 0.68f, 0.12f), new Vector3(0.06f, 0.06f, 0.08f), steel, shader, torso, null, 0.45f);
                CreateOrganicPart("NyxSpikeR", OrganicMeshKind.Head, new Vector3(0.18f, 0.68f, 0.12f), new Vector3(0.06f, 0.06f, 0.08f), steel, shader, torso, null, 0.45f);
                CreateOrganicPart("NyxBandLogo", OrganicMeshKind.Head, new Vector3(0f, 0.40f, 0.30f), new Vector3(0.42f, 0.28f, 0.08f), bandViolet, shader, torso, null, 0.70f);
                CreateOrganicPart("NyxStripeBandL", OrganicMeshKind.Cylinder, new Vector3(-0.46f, 0.56f, 0f), new Vector3(0.34f, 0.08f, 0.34f), bootDark, shader, torso);
                CreateOrganicPart("NyxStripeBandR", OrganicMeshKind.Cylinder, new Vector3(0.46f, 0.56f, 0f), new Vector3(0.34f, 0.08f, 0.34f), bootDark, shader, torso);
            }
            else if (ch != null && ch.id == CharacterId.BoomerBob)
            {
                // Bright orange reflective utility jacket w/ cylindrical silver safety bands + tool pouches + twin cylindrical demo pack!
                Color reflectSilver = new Color(0.92f, 0.96f, 1.00f);
                Color hazardYel = new Color(1.00f, 0.84f, 0.12f);
                CreateOrganicPart("BobReflectBottom", OrganicMeshKind.Cylinder, new Vector3(0f, 0.20f, 0.01f), new Vector3(0.84f, 0.09f, 0.62f), reflectSilver, shader, torso, null, 0.50f);
                CreateOrganicPart("BobReflectChest", OrganicMeshKind.Cylinder, new Vector3(0f, 0.46f, 0.01f), new Vector3(0.90f, 0.09f, 0.64f), reflectSilver, shader, torso, null, 0.50f);
                CreateOrganicPart("BobToolPouchL", OrganicMeshKind.Capsule, new Vector3(-0.34f, 0.07f, 0.24f), new Vector3(0.20f, 0.20f, 0.16f), new Color(0.48f, 0.28f, 0.12f), shader, torso);
                CreateOrganicPart("BobToolPouchR", OrganicMeshKind.Capsule, new Vector3(0.34f, 0.07f, 0.24f), new Vector3(0.20f, 0.20f, 0.16f), new Color(0.48f, 0.28f, 0.12f), shader, torso);
                CreateOrganicPart("BobDemoCanL", OrganicMeshKind.Cylinder, new Vector3(-0.15f, 0.40f, -0.36f), new Vector3(0.24f, 0.52f, 0.24f), new Color(0.34f, 0.38f, 0.42f), shader, torso);
                CreateOrganicPart("BobDemoCanR", OrganicMeshKind.Cylinder, new Vector3(0.15f, 0.40f, -0.36f), new Vector3(0.24f, 0.52f, 0.24f), new Color(0.34f, 0.38f, 0.42f), shader, torso);
                CreateOrganicPart("BobDemoBandL", OrganicMeshKind.Cylinder, new Vector3(-0.15f, 0.44f, -0.36f), new Vector3(0.26f, 0.10f, 0.26f), hazardYel, shader, torso, null, 0.55f);
                CreateOrganicPart("BobDemoBandR", OrganicMeshKind.Cylinder, new Vector3(0.15f, 0.44f, -0.36f), new Vector3(0.26f, 0.10f, 0.26f), hazardYel, shader, torso, null, 0.55f);
            }

            // 4. Oversized Expressive Organic Sculpted Head Pivot (~36% of total body height — ZERO square head!)
            var headPivot = new GameObject("HeadPivot").transform;
            headPivot.SetParent(torso, false);
            headPivot.localPosition = new Vector3(0f, 0.72f, 0f);
            rig.HeadPivot = headPivot;

            Color headSkin = (ch != null && ch.id == CharacterId.NyxGoth) ? new Color(0.96f, 0.92f, 0.95f) : skin;
            Color headShadow = (ch != null && ch.id == CharacterId.NyxGoth) ? new Color(0.84f, 0.78f, 0.86f) : skinShadow;
            CreateOrganicPart("HeadSkull", OrganicMeshKind.Head, new Vector3(0f, 0.35f, 0f), new Vector3(0.76f, 0.72f, 0.72f), headSkin, shader, headPivot);
            // Smooth sculpted ears
            CreateOrganicPart("EarL", OrganicMeshKind.Head, new Vector3(-0.37f, 0.33f, -0.02f), new Vector3(0.12f, 0.19f, 0.15f), headShadow, shader, headPivot);
            CreateOrganicPart("EarR", OrganicMeshKind.Head, new Vector3(0.37f, 0.33f, -0.02f), new Vector3(0.12f, 0.19f, 0.15f), headShadow, shader, headPivot);
            // Sculpted rounded brow ridge & expressive cartoon nose
            CreateOrganicPart("BrowRidge", OrganicMeshKind.Capsule, new Vector3(0f, 0.47f, 0.31f), new Vector3(0.12f, 0.56f, 0.14f), headShadow, shader, headPivot, new Vector3(0f, 0f, 90f));
            CreateOrganicPart("Nose", OrganicMeshKind.Head, new Vector3(0f, 0.31f, 0.36f), new Vector3(0.15f, 0.14f, 0.13f), headShadow, shader, headPivot);
            // Expressive rounded comic eyes (white sclera + deep ink pupils)
            CreateOrganicPart("EyeWhiteL", OrganicMeshKind.Head, new Vector3(-0.15f, 0.37f, 0.33f), new Vector3(0.15f, 0.17f, 0.09f), eyeWhite, shader, headPivot);
            CreateOrganicPart("EyeWhiteR", OrganicMeshKind.Head, new Vector3(0.15f, 0.37f, 0.33f), new Vector3(0.15f, 0.17f, 0.09f), eyeWhite, shader, headPivot);
            CreateOrganicPart("EyePupilL", OrganicMeshKind.Head, new Vector3(-0.15f, 0.37f, 0.37f), new Vector3(0.085f, 0.115f, 0.06f), eyeInk, shader, headPivot);
            CreateOrganicPart("EyePupilR", OrganicMeshKind.Head, new Vector3(0.15f, 0.37f, 0.37f), new Vector3(0.085f, 0.115f, 0.06f), eyeInk, shader, headPivot);

            // 5. Signature Character Facial Details & Sculpted Headgear (All 8 Survivors!)
            if (ch != null && ch.id == CharacterId.ChefBuck)
            {
                Color stacheBrown = new Color(0.26f, 0.16f, 0.10f);
                CreateOrganicPart("BuckBrowL", OrganicMeshKind.Capsule, new Vector3(-0.16f, 0.49f, 0.37f), new Vector3(0.075f, 0.20f, 0.075f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, 80f));
                CreateOrganicPart("BuckBrowR", OrganicMeshKind.Capsule, new Vector3(0.16f, 0.49f, 0.37f), new Vector3(0.075f, 0.20f, 0.075f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, 100f));
                CreateOrganicPart("MustacheCore", OrganicMeshKind.Capsule, new Vector3(0f, 0.21f, 0.37f), new Vector3(0.13f, 0.44f, 0.13f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("MustacheCurlL", OrganicMeshKind.Head, new Vector3(-0.25f, 0.24f, 0.36f), new Vector3(0.16f, 0.12f, 0.11f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, -30f));
                CreateOrganicPart("MustacheCurlR", OrganicMeshKind.Head, new Vector3(0.25f, 0.24f, 0.36f), new Vector3(0.16f, 0.12f, 0.11f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, 30f));
                var toqueRoot = new GameObject("ChefToquePivot").transform;
                toqueRoot.SetParent(headPivot, false);
                toqueRoot.localPosition = new Vector3(0.03f, 0.65f, -0.02f);
                toqueRoot.localRotation = Quaternion.Euler(-4f, 0f, -8f);
                CreateOrganicPart("ChefToqueBand", OrganicMeshKind.Cylinder, new Vector3(0f, 0.11f, 0f), new Vector3(0.66f, 0.24f, 0.66f), Color.white, shader, toqueRoot);
                CreateOrganicPart("ChefToquePuffMain", OrganicMeshKind.Head, new Vector3(0f, 0.36f, 0f), new Vector3(0.88f, 0.46f, 0.86f), Color.white, shader, toqueRoot);
                CreateOrganicPart("ChefToquePuffL", OrganicMeshKind.Head, new Vector3(-0.24f, 0.39f, 0.10f), new Vector3(0.48f, 0.38f, 0.48f), Color.white, shader, toqueRoot);
                CreateOrganicPart("ChefToquePuffR", OrganicMeshKind.Head, new Vector3(0.24f, 0.37f, -0.08f), new Vector3(0.46f, 0.36f, 0.46f), Color.white, shader, toqueRoot);
            }
            else if (ch != null && ch.id == CharacterId.SargeantSlaw)
            {
                Color navyCap = new Color(0.10f, 0.18f, 0.38f);
                CreateOrganicPart("SlawHeroJaw", OrganicMeshKind.Capsule, new Vector3(0f, 0.13f, 0.08f), new Vector3(0.26f, 0.64f, 0.56f), skin, shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("SlawGrin", OrganicMeshKind.Capsule, new Vector3(0f, 0.16f, 0.38f), new Vector3(0.06f, 0.26f, 0.05f), new Color(0.32f, 0.18f, 0.16f), shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("AviatorLensL", OrganicMeshKind.Head, new Vector3(-0.16f, 0.37f, 0.37f), new Vector3(0.24f, 0.17f, 0.09f), new Color(0.06f, 0.10f, 0.16f), shader, headPivot);
                CreateOrganicPart("AviatorLensR", OrganicMeshKind.Head, new Vector3(0.16f, 0.37f, 0.37f), new Vector3(0.24f, 0.17f, 0.09f), new Color(0.06f, 0.10f, 0.16f), shader, headPivot);
                CreateOrganicPart("AviatorBridge", OrganicMeshKind.Capsule, new Vector3(0f, 0.41f, 0.38f), new Vector3(0.04f, 0.56f, 0.05f), steel, shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("SecurityCapBand", OrganicMeshKind.Cylinder, new Vector3(0f, 0.62f, 0f), new Vector3(0.76f, 0.16f, 0.74f), navyCap, shader, headPivot);
                CreateOrganicPart("SecurityCapCrown", OrganicMeshKind.Head, new Vector3(0f, 0.76f, -0.02f), new Vector3(0.86f, 0.24f, 0.82f), navyCap, shader, headPivot);
                CreateOrganicPart("SecurityCapVisor", OrganicMeshKind.Boot, new Vector3(0f, 0.56f, 0.36f), new Vector3(0.64f, 0.08f, 0.38f), bootDark, shader, headPivot, new Vector3(12f, 0f, 0f));
                CreateOrganicPart("SecurityCapBadge", OrganicMeshKind.Cylinder, new Vector3(0f, 0.72f, 0.39f), new Vector3(0.16f, 0.06f, 0.16f), accent, shader, headPivot, new Vector3(90f, 0f, 0f), 0.75f);
            }
            else if (ch != null && ch.id == CharacterId.VexSixShooter)
            {
                Color hairDark = new Color(0.16f, 0.12f, 0.24f);
                CreateBevelPart("VexBandAid", new Vector3(0.22f, 0.23f, 0.36f), new Vector3(0.16f, 0.06f, 0.04f), new Color(0.98f, 0.93f, 0.84f), shader, headPivot, BevelStyle.Tight, new Vector3(0f, 0f, -18f));
                CreateOrganicPart("VexSmirk", OrganicMeshKind.Capsule, new Vector3(0.03f, 0.16f, 0.36f), new Vector3(0.05f, 0.20f, 0.05f), eyeInk, shader, headPivot, new Vector3(0f, 0f, 98f));
                CreateOrganicPart("VexArcadeVisor", OrganicMeshKind.Capsule, new Vector3(0f, 0.38f, 0.35f), new Vector3(0.17f, 0.64f, 0.16f), accent, shader, headPivot, new Vector3(0f, 0f, 90f), 0.90f);
                CreateOrganicPart("VexSpikeL", OrganicMeshKind.Capsule, new Vector3(-0.18f, 0.58f, 0.30f), new Vector3(0.16f, 0.24f, 0.16f), hairDark, shader, headPivot, new Vector3(28f, 0f, 18f));
                CreateOrganicPart("VexSpikeM", OrganicMeshKind.Capsule, new Vector3(0f, 0.62f, 0.33f), new Vector3(0.18f, 0.26f, 0.18f), hairDark, shader, headPivot, new Vector3(34f, 0f, -4f));
                CreateOrganicPart("VexSpikeR", OrganicMeshKind.Capsule, new Vector3(0.18f, 0.57f, 0.30f), new Vector3(0.16f, 0.22f, 0.16f), hairDark, shader, headPivot, new Vector3(26f, 0f, -20f));
                CreateOrganicPart("VexCapDome", OrganicMeshKind.Head, new Vector3(0f, 0.66f, -0.04f), new Vector3(0.78f, 0.34f, 0.76f), primary, shader, headPivot);
                CreateOrganicPart("VexCapBackBrim", OrganicMeshKind.Boot, new Vector3(0f, 0.56f, -0.40f), new Vector3(0.56f, 0.08f, 0.38f), accent, shader, headPivot, new Vector3(-10f, 180f, 0f));
            }
            else if (ch != null && ch.id == CharacterId.OfficerPaul)
            {
                Color helmetBlue = new Color(0.16f, 0.42f, 0.86f);
                Color stacheBrown = new Color(0.34f, 0.20f, 0.10f);
                CreateOrganicPart("PaulStacheCore", OrganicMeshKind.Capsule, new Vector3(0f, 0.21f, 0.37f), new Vector3(0.14f, 0.48f, 0.13f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("PaulStacheL", OrganicMeshKind.Head, new Vector3(-0.26f, 0.18f, 0.36f), new Vector3(0.16f, 0.14f, 0.11f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, 26f));
                CreateOrganicPart("PaulStacheR", OrganicMeshKind.Head, new Vector3(0.26f, 0.18f, 0.36f), new Vector3(0.16f, 0.14f, 0.11f), stacheBrown, shader, headPivot, new Vector3(0f, 0f, -26f));
                CreateOrganicPart("PaulHelmetDome", OrganicMeshKind.Head, new Vector3(0f, 0.64f, -0.02f), new Vector3(0.86f, 0.44f, 0.84f), helmetBlue, shader, headPivot);
                CreateOrganicPart("PaulHelmetStripe", OrganicMeshKind.Capsule, new Vector3(0f, 0.80f, -0.02f), new Vector3(0.14f, 0.82f, 0.14f), accent, shader, headPivot, new Vector3(90f, 0f, 0f), 0.50f);
                CreateOrganicPart("PaulYellowVisor", OrganicMeshKind.Capsule, new Vector3(0f, 0.44f, 0.39f), new Vector3(0.22f, 0.70f, 0.16f), new Color(1.00f, 0.88f, 0.18f), shader, headPivot, new Vector3(8f, 0f, 90f), 0.70f);
                CreateOrganicPart("PaulChinStrap", OrganicMeshKind.Capsule, new Vector3(0f, 0.04f, 0.20f), new Vector3(0.07f, 0.56f, 0.10f), bootDark, shader, headPivot, new Vector3(0f, 0f, 90f));
            }
            else if (ch != null && ch.id == CharacterId.JanitorLou)
            {
                Color grayHair = new Color(0.56f, 0.58f, 0.62f);
                Color capGray = new Color(0.42f, 0.45f, 0.50f);
                CreateOrganicPart("LouBrowL", OrganicMeshKind.Capsule, new Vector3(-0.16f, 0.49f, 0.37f), new Vector3(0.085f, 0.22f, 0.085f), grayHair, shader, headPivot, new Vector3(0f, 0f, 82f));
                CreateOrganicPart("LouBrowR", OrganicMeshKind.Capsule, new Vector3(0.16f, 0.49f, 0.37f), new Vector3(0.085f, 0.22f, 0.085f), grayHair, shader, headPivot, new Vector3(0f, 0f, 98f));
                CreateOrganicPart("LouStache", OrganicMeshKind.Capsule, new Vector3(0f, 0.20f, 0.37f), new Vector3(0.11f, 0.38f, 0.10f), grayHair, shader, headPivot, new Vector3(0f, 0f, 90f));
                var capPivot = new GameObject("LouFlatCapPivot").transform;
                capPivot.SetParent(headPivot, false);
                capPivot.localPosition = new Vector3(0.03f, 0.62f, 0f);
                capPivot.localRotation = Quaternion.Euler(4f, 0f, -9f);
                CreateOrganicPart("LouCapCrown", OrganicMeshKind.Head, new Vector3(0f, 0.08f, -0.02f), new Vector3(0.82f, 0.24f, 0.82f), capGray, shader, capPivot);
                CreateOrganicPart("LouCapBrim", OrganicMeshKind.Boot, new Vector3(0f, -0.02f, 0.36f), new Vector3(0.62f, 0.07f, 0.34f), Color.Lerp(capGray, Color.black, 0.25f), shader, capPivot, new Vector3(12f, 0f, 0f));
            }
            else if (ch != null && ch.id == CharacterId.NyxGoth)
            {
                Color hairBlk = new Color(0.08f, 0.07f, 0.12f);
                Color hairVio = new Color(0.66f, 0.18f, 0.96f);
                CreateOrganicPart("NyxLip", OrganicMeshKind.Capsule, new Vector3(0f, 0.15f, 0.36f), new Vector3(0.055f, 0.17f, 0.05f), new Color(0.22f, 0.06f, 0.28f), shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("NyxHairTop", OrganicMeshKind.Head, new Vector3(0f, 0.64f, -0.04f), new Vector3(0.84f, 0.34f, 0.82f), hairBlk, shader, headPivot);
                CreateOrganicPart("NyxHairBack", OrganicMeshKind.Capsule, new Vector3(0f, 0.34f, -0.32f), new Vector3(0.76f, 0.62f, 0.28f), hairBlk, shader, headPivot);
                CreateOrganicPart("NyxSwoopBang", OrganicMeshKind.Capsule, new Vector3(-0.14f, 0.48f, 0.33f), new Vector3(0.26f, 0.48f, 0.19f), hairBlk, shader, headPivot, new Vector3(10f, 0f, 66f));
                CreateOrganicPart("NyxVioletStreak", OrganicMeshKind.Capsule, new Vector3(-0.22f, 0.44f, 0.37f), new Vector3(0.15f, 0.28f, 0.13f), hairVio, shader, headPivot, new Vector3(12f, 0f, -26f), 0.75f);
                CreateOrganicPart("NyxSideLockL", OrganicMeshKind.Capsule, new Vector3(-0.37f, 0.24f, 0.10f), new Vector3(0.16f, 0.44f, 0.24f), hairBlk, shader, headPivot);
                CreateOrganicPart("NyxSideLockR", OrganicMeshKind.Capsule, new Vector3(0.37f, 0.24f, 0.10f), new Vector3(0.16f, 0.44f, 0.24f), hairVio, shader, headPivot, null, 0.45f);
            }
            else if (ch != null && ch.id == CharacterId.BoomerBob)
            {
                Color fieryBeard = new Color(0.92f, 0.36f, 0.08f);
                Color hardHatYel = new Color(1.00f, 0.84f, 0.10f);
                CreateOrganicPart("BobBrowL", OrganicMeshKind.Capsule, new Vector3(-0.16f, 0.49f, 0.37f), new Vector3(0.085f, 0.23f, 0.085f), fieryBeard, shader, headPivot, new Vector3(0f, 0f, 76f));
                CreateOrganicPart("BobBrowR", OrganicMeshKind.Capsule, new Vector3(0.16f, 0.49f, 0.37f), new Vector3(0.085f, 0.23f, 0.085f), fieryBeard, shader, headPivot, new Vector3(0f, 0f, 104f));
                CreateOrganicPart("BobBeardMain", OrganicMeshKind.Head, new Vector3(0f, 0.11f, 0.26f), new Vector3(0.70f, 0.38f, 0.38f), fieryBeard, shader, headPivot);
                CreateOrganicPart("BobBeardPoint", OrganicMeshKind.Head, new Vector3(0f, -0.06f, 0.32f), new Vector3(0.44f, 0.24f, 0.24f), Color.Lerp(fieryBeard, Color.yellow, 0.15f), shader, headPivot);
                CreateOrganicPart("BobHardHatBrim", OrganicMeshKind.Cylinder, new Vector3(0f, 0.58f, 0.04f), new Vector3(0.90f, 0.08f, 0.92f), hardHatYel, shader, headPivot);
                CreateOrganicPart("BobHardHatDome", OrganicMeshKind.Head, new Vector3(0f, 0.74f, -0.02f), new Vector3(0.82f, 0.38f, 0.80f), hardHatYel, shader, headPivot);
                CreateOrganicPart("BobHardHatRidge", OrganicMeshKind.Capsule, new Vector3(0f, 0.90f, -0.02f), new Vector3(0.16f, 0.70f, 0.12f), hardHatYel, shader, headPivot, new Vector3(90f, 0f, 0f));
                CreateCylinderAlongZ("BobGoggleL", new Vector3(-0.18f, 0.67f, 0.39f), 0.20f, 0.16f, 0.12f, new Color(0.28f, 0.90f, 1.00f), shader, headPivot, 0.70f);
                CreateCylinderAlongZ("BobGoggleR", new Vector3(0.18f, 0.67f, 0.39f), 0.20f, 0.16f, 0.12f, new Color(0.28f, 0.90f, 1.00f), shader, headPivot, 0.70f);
                CreateOrganicPart("BobGoggleStrap", OrganicMeshKind.Cylinder, new Vector3(0f, 0.67f, 0f), new Vector3(0.84f, 0.06f, 0.82f), bootDark, shader, headPivot);
            }
            else
            {
                // Skater Tina: sculpted knit yellow beanie + folded cuff + pom-pom + punk headphones + side bangs!
                Color hairCol = new Color(0.18f, 0.10f, 0.22f);
                Color beanieCuff = Color.Lerp(accent, new Color(0.95f, 0.72f, 0.08f), 0.5f);
                CreateOrganicPart("TinaMouth", OrganicMeshKind.Capsule, new Vector3(0f, 0.16f, 0.36f), new Vector3(0.055f, 0.18f, 0.05f), new Color(0.76f, 0.22f, 0.38f), shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("TinaHairL", OrganicMeshKind.Capsule, new Vector3(-0.35f, 0.26f, 0.12f), new Vector3(0.16f, 0.38f, 0.22f), hairCol, shader, headPivot);
                CreateOrganicPart("TinaHairR", OrganicMeshKind.Capsule, new Vector3(0.35f, 0.26f, 0.12f), new Vector3(0.16f, 0.38f, 0.22f), hairCol, shader, headPivot);
                CreateOrganicPart("TinaBeanieCuff", OrganicMeshKind.Cylinder, new Vector3(0f, 0.58f, -0.01f), new Vector3(0.80f, 0.18f, 0.78f), beanieCuff, shader, headPivot);
                CreateOrganicPart("TinaBeanieDome", OrganicMeshKind.Head, new Vector3(0f, 0.75f, -0.04f), new Vector3(0.76f, 0.38f, 0.76f), accent, shader, headPivot, new Vector3(-8f, 0f, 0f));
                CreateOrganicPart("TinaBeaniePom", OrganicMeshKind.Head, new Vector3(0f, 0.96f, -0.08f), new Vector3(0.26f, 0.24f, 0.26f), Color.white, shader, headPivot);
                CreateOrganicPart("TinaEarCupL", OrganicMeshKind.Cylinder, new Vector3(-0.42f, 0.34f, 0f), new Vector3(0.26f, 0.15f, 0.26f), primary, shader, headPivot, new Vector3(0f, 0f, 90f));
                CreateOrganicPart("TinaEarCupR", OrganicMeshKind.Cylinder, new Vector3(0.42f, 0.34f, 0f), new Vector3(0.26f, 0.15f, 0.26f), primary, shader, headPivot, new Vector3(0f, 0f, 90f));
            }

            return root;
        }

        private void BuildCharacterVisual(CharacterData ch)
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _visualRoot = new GameObject("CharacterVisual").transform;
            _visualRoot.SetParent(transform, false);

            BuildSurvivorBodyVisual(ch, _visualRoot, out bool usedCC0, out _rig);
            IsUsingCC0Model = usedCC0;
            IsUsingChunkyBevelRig = true;
            IsUsingOrganicSculptedRig = true;
        }

        private int ComputeRigSignature()
        {
            if (Stats == null) return 0;
            int sig = Stats.Weapons.Count * 17;
            for (int i = 0; i < Stats.Weapons.Count; i++)
            {
                sig = sig * 31 + ((int)Stats.Weapons[i].Data.id + 1);
                sig = sig * 7 + (Stats.Weapons[i].IsHackJob ? 3 : 1);
            }
            sig = sig * 13 + (Stats.HasGunsGoro ? 5 : (Stats.HasGunsTrikimbo ? 3 : 1));
            var tri = Stats.GetTrikimboTarget();
            if (tri != null)
                sig = sig * 29 + ((int)tri.Data.id + 1) * (tri.IsHackJob ? 11 : 1);
            return sig;
        }

        public void SyncArmRigIfNeeded()
        {
            if (_visualRoot == null || Stats == null) return;
            int sig = ComputeRigSignature();
            if (sig == _lastRigSignature && _armsRoot != null) return;
            _lastRigSignature = sig;

            if (_armsRoot != null) Destroy(_armsRoot.gameObject);
            _armsRoot = new GameObject("DualWieldArmsRig").transform;
            Transform armParent = (_rig != null && _rig.TorsoPivot != null) ? _rig.TorsoPivot : _visualRoot;
            float yOff = (_rig != null && _rig.TorsoPivot != null) ? -0.64f : 0f;
            _armsRoot.SetParent(armParent, false);
            _armsRoot.localPosition = new Vector3(0f, yOff, 0f);

            for (int i = 0; i < ArmCount; i++)
            {
                _armPivots[i] = null;
                _barrelTips[i] = null;
                _muzzleFlashes[i] = null;
                _muzzleFlashRenderers[i] = null;
                _muzzleFlashTimers[i] = 0f;
                _armRecoilYaw[i] = 0f;
                _armAltShotParity[i] = 0;
                _armLiveAccents[i] = null;
            }

            var shader = ResolveToonShader();
            Color sleeveCol = Stats.Character != null ? Stats.Character.primaryColor : Color.white;
            Color skinCol = new Color(1f, 0.83f, 0.68f);

            // 1. Right Hand (Weapon Slot 1)
            EquippedWeapon wRight = Stats.Weapons.Count > 0 ? Stats.Weapons[0] : null;
            BuildArmWithWeapon(ArmRightMain, "RightArm", new Vector3(0.52f, 1.12f, 0.08f), isGutArm: false, wRight, sleeveCol, skinCol, shader);

            // 2. Left Hand (Weapon Slot 2 — or resting empty arm if only 1 weapon equipped)
            EquippedWeapon wLeft = Stats.Weapons.Count > 1 ? Stats.Weapons[1] : null;
            BuildArmWithWeapon(ArmLeftMain, "LeftArm", new Vector3(-0.52f, 1.12f, 0.08f), isGutArm: false, wLeft, sleeveCol, skinCol, shader);

            // 3. Guns Goro (4 Arms! Lower Right + Lower Left directly beneath main arms — removes gut arm!)
            if (Stats.HasGunsGoro)
            {
                BuildArmWithWeapon(ArmGoroRight, "GoroLowerRightArm", new Vector3(0.58f, 0.76f, 0.06f), isGutArm: false, Stats.GetGoroLowerRightTarget(), sleeveCol, skinCol, shader);
                BuildArmWithWeapon(ArmGoroLeft, "GoroLowerLeftArm", new Vector3(-0.58f, 0.76f, 0.06f), isGutArm: false, Stats.GetGoroLowerLeftTarget(), sleeveCol, skinCol, shader);
            }
            // 4. Guns Trikimbo (3rd Gut Arm sprouting straight out of the belly!)
            else if (Stats.HasGunsTrikimbo)
            {
                BuildArmWithWeapon(ArmGutTrikimbo, "TrikimboGutArm", new Vector3(0f, 0.84f, 0.26f), isGutArm: true, Stats.GetTrikimboTarget(), sleeveCol, skinCol, shader);
            }
        }

        private void BuildArmWithWeapon(int armIndex, string armName, Vector3 shoulderPos, bool isGutArm, EquippedWeapon weapon, Color sleeveCol, Color skinCol, Shader shader)
        {
            var armPivot = new GameObject(armName).transform;
            armPivot.SetParent(_armsRoot, false);
            armPivot.localPosition = shoulderPos;
            if (armIndex >= 0 && armIndex < ArmCount)
            {
                _armPivots[armIndex] = armPivot;
                _armBaseLocalPos[armIndex] = shoulderPos;
                _armRecoilOffsets[armIndex] = 0f;
                _armRecoilPitch[armIndex] = 0f;
                _armRecoilYaw[armIndex] = 0f;
            }

            if (weapon == null)
            {
                // Smooth two-segment organic free arm swinging dynamically at side during run/idle
                CreateOrganicPart("IdleUpperArm", OrganicMeshKind.Capsule, new Vector3(0f, -0.12f, 0f), new Vector3(0.24f, 0.28f, 0.24f), sleeveCol, shader, armPivot);
                CreateOrganicPart("IdleForearm", OrganicMeshKind.Capsule, new Vector3(0f, -0.29f, 0.04f), new Vector3(0.20f, 0.24f, 0.20f), skinCol, shader, armPivot, new Vector3(-14f, 0f, 0f));
                CreateOrganicPart("IdleHand", OrganicMeshKind.Head, new Vector3(0f, -0.40f, 0.07f), new Vector3(0.21f, 0.19f, 0.21f), skinCol, shader, armPivot);
                return;
            }

            if (isGutArm)
            {
                // Smooth sculpted 3rd belly arm sprouting forward!
                CreateOrganicPart("GutSleeve", OrganicMeshKind.Capsule, new Vector3(0f, 0f, 0.14f), new Vector3(0.24f, 0.30f, 0.24f), sleeveCol, shader, armPivot, new Vector3(90f, 0f, 0f));
                CreateOrganicPart("GutForearm", OrganicMeshKind.Capsule, new Vector3(0f, 0f, 0.34f), new Vector3(0.20f, 0.26f, 0.20f), skinCol, shader, armPivot, new Vector3(90f, 0f, 0f));
                CreateOrganicPart("GutFist", OrganicMeshKind.Head, new Vector3(0f, 0f, 0.45f), new Vector3(0.20f, 0.20f, 0.19f), skinCol, shader, armPivot);
            }
            else
            {
                // Smooth two-segment sculpted shooting arm aiming forward (+Z)
                CreateOrganicPart("ShoulderSleeve", OrganicMeshKind.Capsule, new Vector3(0f, 0.02f, 0.12f), new Vector3(0.26f, 0.32f, 0.26f), sleeveCol, shader, armPivot, new Vector3(88f, 0f, 0f));
                CreateOrganicPart("Forearm", OrganicMeshKind.Capsule, new Vector3(0f, -0.01f, 0.33f), new Vector3(0.21f, 0.27f, 0.21f), skinCol, shader, armPivot, new Vector3(92f, 0f, 0f));
                CreateOrganicPart("ChunkyFist", OrganicMeshKind.Head, new Vector3(0f, -0.01f, 0.46f), new Vector3(0.21f, 0.20f, 0.20f), skinCol, shader, armPivot);
            }

            var handMount = new GameObject("HandWeaponMount").transform;
            handMount.SetParent(armPivot, false);
            handMount.localPosition = new Vector3(0f, 0.02f, 0.48f);

            float barrelTipZ = BuildWeaponModel(weapon.Data.id, weapon.IsHackJob, handMount, shader, armIndex);

            var tip = new GameObject("BarrelTip").transform;
            tip.SetParent(handMount, false);
            tip.localPosition = new Vector3(0f, 0.02f, barrelTipZ);
            _barrelTips[armIndex] = tip;

            // Chunky 3D cartoon muzzle flash starburst (3 crossed spiky star rays + glowing core)
            Color flashCol = weapon.IsHackJob ? weapon.ActiveColor : new Color(1.00f, 0.78f, 0.16f);
            var flashRoot = new GameObject("MuzzleFlashStarburst").transform;
            flashRoot.SetParent(handMount, false);
            flashRoot.localPosition = new Vector3(0f, 0.02f, barrelTipZ + 0.14f);
            var rayA = CreateOrganicPart("FlashRayA", OrganicMeshKind.Capsule, Vector3.zero, new Vector3(0.11f, 0.48f, 0.11f), flashCol, shader, flashRoot, new Vector3(0f, 0f, 68f), 1.85f, castShadows: false);
            var rayB = CreateOrganicPart("FlashRayB", OrganicMeshKind.Capsule, Vector3.zero, new Vector3(0.11f, 0.48f, 0.11f), flashCol, shader, flashRoot, new Vector3(0f, 0f, -22f), 1.85f, castShadows: false);
            var rayC = CreateOrganicPart("FlashRayC", OrganicMeshKind.Capsule, new Vector3(0f, 0f, 0.10f), new Vector3(0.16f, 0.50f, 0.16f), flashCol, shader, flashRoot, new Vector3(90f, 0f, 0f), 1.85f, castShadows: false);
            CreateOrganicPart("FlashCore", OrganicMeshKind.Head, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), new Color(1.00f, 0.98f, 0.86f), shader, flashRoot, null, 2.20f, castShadows: false);

            _muzzleFlashes[armIndex] = flashRoot;
            _muzzleFlashRenderers[armIndex] = rayC.GetComponent<MeshRenderer>();
            flashRoot.gameObject.SetActive(false);
        }

        private float BuildWeaponModel(WeaponId id, bool isHackJob, Transform handMount, Shader shader, int armIndex = -1)
        {
            float barrelZ = BuildWeaponModelStatic(id, isHackJob, handMount, shader, out Transform liveAccent, out bool usedCC0);
            if (usedCC0) IsUsingCC0WeaponModels = true;
            IsUsingHighDetailGuns = true;
            if (armIndex >= 0 && armIndex < ArmCount && liveAccent != null)
            {
                _armLiveAccents[armIndex] = liveAccent;
            }
            return barrelZ;
        }

        public static float BuildWeaponModelStatic(WeaponId id, bool isHackJob, Transform handMount, Shader shader, out Transform liveAccent, out bool usedCC0)
        {
            liveAccent = null;
            string weaponPath = ResolveWeaponModelPath(id);
            usedCC0 = !string.IsNullOrEmpty(weaponPath) && Resources.Load<GameObject>(weaponPath) != null;

            Color gunSteel = new Color(0.24f, 0.27f, 0.34f);
            Color darkSteel = new Color(0.13f, 0.15f, 0.20f);
            Color gunMetal = new Color(0.34f, 0.38f, 0.46f);
            Color chrome = new Color(0.86f, 0.90f, 0.96f);
            Color wood = new Color(0.58f, 0.33f, 0.15f);
            Color brightWood = new Color(0.84f, 0.45f, 0.16f);
            Color brass = new Color(0.95f, 0.74f, 0.22f);
            Color gold = new Color(1.00f, 0.82f, 0.18f);
            Color moltenOrange = new Color(1.00f, 0.40f, 0.06f);
            Color cyanLens = new Color(0.24f, 0.94f, 1.00f);

            switch (id)
            {
                case WeaponId.Shotgun:
                    // High-Detail Shotgun: curved wood stock, sculpted receiver, brass shell port w/ 3 shells,
                    // fat stacked twin cylindrical barrels, ribbed pump forend & bead front sight!
                    CreateOrganicPart("ShotgunStock", OrganicMeshKind.Capsule, new Vector3(0f, -0.05f, -0.10f), new Vector3(0.16f, 0.36f, 0.21f), wood, shader, handMount, new Vector3(76f, 0f, 0f));
                    CreateBevelPart("ShotgunButtPad", new Vector3(0f, -0.08f, -0.26f), new Vector3(0.16f, 0.22f, 0.06f), darkSteel, shader, handMount, BevelStyle.Tight);
                    CreateBevelPart("ShotgunReceiver", new Vector3(0f, 0.02f, 0.16f), new Vector3(0.22f, 0.21f, 0.36f), gunSteel, shader, handMount, BevelStyle.Chunky);
                    CreateBevelPart("ShotgunEjectPort", new Vector3(0.115f, 0.05f, 0.18f), new Vector3(0.03f, 0.08f, 0.16f), brass, shader, handMount, BevelStyle.Tight);
                    // Side shell carrier with 3 smooth cylindrical red/brass shells
                    for (int sh = 0; sh < 3; sh++)
                    {
                        float sz = 0.07f + sh * 0.085f;
                        CreateOrganicPart($"ShotgunShellRed_{sh}", OrganicMeshKind.Cylinder, new Vector3(-0.125f, 0.03f, sz), new Vector3(0.055f, 0.11f, 0.055f), new Color(0.92f, 0.16f, 0.14f), shader, handMount);
                        CreateOrganicPart($"ShotgunShellBrass_{sh}", OrganicMeshKind.Cylinder, new Vector3(-0.125f, -0.03f, sz), new Vector3(0.058f, 0.04f, 0.058f), brass, shader, handMount);
                    }
                    // Fat stacked twin smooth cylindrical barrels (over/under + twin side punch!)
                    CreateCylinderAlongZ("ShotgunBarrelTop", new Vector3(0f, 0.095f, 0.56f), 0.135f, 0.135f, 0.72f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("ShotgunBarrelUnder", new Vector3(0f, -0.015f, 0.50f), 0.120f, 0.120f, 0.58f, gunMetal, shader, handMount);
                    CreateCylinderAlongZ("ShotgunBarrelClamp", new Vector3(0f, 0.04f, 0.76f), 0.15f, 0.22f, 0.08f, gunSteel, shader, handMount);
                    CreateOrganicPart("ShotgunBeadSight", OrganicMeshKind.Head, new Vector3(0f, 0.175f, 0.88f), new Vector3(0.045f, 0.045f, 0.045f), gold, shader, handMount, null, 0.65f);
                    // Ribbed wooden pump forend
                    CreateCylinderAlongZ("ShotgunPump", new Vector3(0f, -0.045f, 0.48f), 0.20f, 0.17f, 0.34f, brightWood, shader, handMount);
                    for (int rb = 0; rb < 3; rb++)
                    {
                        CreateCylinderAlongZ($"ShotgunPumpRib_{rb}", new Vector3(0f, -0.045f, 0.39f + rb * 0.09f), 0.215f, 0.185f, 0.035f, wood, shader, handMount);
                    }
                    if (isHackJob)
                    {
                        // DRAGON'S BREATH: molten-orange heat-shield vents + pressurized silver-spraypaint side canister + live flickering barrel embers!
                        CreateCylinderAlongZ("DragonHeatShield", new Vector3(0f, 0.105f, 0.60f), 0.175f, 0.175f, 0.50f, darkSteel, shader, handMount);
                        for (int v = 0; v < 4; v++)
                        {
                            CreateCylinderAlongZ($"DragonHeatVent_{v}", new Vector3(0f, 0.105f, 0.42f + v * 0.115f), 0.188f, 0.188f, 0.042f, moltenOrange, shader, handMount, 1.55f, castShadows: false);
                        }
                        // Pressurized Silver Spraypaint canister strapped to the right side!
                        CreateCylinderAlongZ("DragonSprayCan", new Vector3(0.175f, 0.02f, 0.46f), 0.145f, 0.145f, 0.30f, chrome, shader, handMount, 0.25f);
                        CreateCylinderAlongZ("DragonSprayBand", new Vector3(0.175f, 0.02f, 0.46f), 0.158f, 0.158f, 0.06f, brass, shader, handMount);
                        CreateCylinderAlongZ("DragonSprayNozzle", new Vector3(0.175f, 0.02f, 0.63f), 0.085f, 0.085f, 0.08f, moltenOrange, shader, handMount, 1.25f);
                        var emberCage = new GameObject("DragonEmberTip").transform;
                        emberCage.SetParent(handMount, false);
                        emberCage.localPosition = new Vector3(0f, 0.095f, 0.94f);
                        CreateCylinderAlongZ("DragonIgniteShroud", Vector3.zero, 0.21f, 0.21f, 0.14f, moltenOrange, shader, emberCage, 1.65f, castShadows: false);
                        CreateOrganicPart("DragonEmberCore", OrganicMeshKind.Head, new Vector3(0f, 0.02f, 0.05f), new Vector3(0.16f, 0.16f, 0.18f), new Color(1.00f, 0.82f, 0.22f), shader, emberCage, null, 1.95f, castShadows: false);
                        liveAccent = emberCage;
                        return 1.02f;
                    }
                    return 0.92f;

                case WeaponId.Pistol:
                    // High-Detail Pistol: angled ergonomic grip, beveled two-tone silver/charcoal slide,
                    // smooth cylindrical suppressor/muzzle tip, bright front iron sight!
                    CreateOrganicPart("PistolGrip", OrganicMeshKind.Capsule, new Vector3(0f, -0.11f, 0.01f), new Vector3(0.145f, 0.27f, 0.155f), darkSteel, shader, handMount, new Vector3(-16f, 0f, 0f));
                    CreateBevelPart("PistolLowerFrame", new Vector3(0f, 0.00f, 0.18f), new Vector3(0.155f, 0.10f, 0.36f), darkSteel, shader, handMount, BevelStyle.Tight);
                    CreateBevelPart("PistolGuard", new Vector3(0f, -0.065f, 0.14f), new Vector3(0.065f, 0.085f, 0.14f), gunSteel, shader, handMount, BevelStyle.Tight);
                    CreateBevelPart("PistolSlide", new Vector3(0f, 0.085f, 0.20f), new Vector3(0.175f, 0.145f, 0.42f), isHackJob ? new Color(0.32f, 0.14f, 0.12f) : chrome, shader, handMount, BevelStyle.Chunky);
                    CreateBevelPart("PistolRearSight", new Vector3(0f, 0.175f, 0.04f), new Vector3(0.13f, 0.055f, 0.055f), darkSteel, shader, handMount, BevelStyle.Tight);
                    CreateOrganicPart("PistolFrontSight", OrganicMeshKind.Head, new Vector3(0f, 0.175f, 0.38f), new Vector3(0.065f, 0.065f, 0.065f), new Color(1.00f, 0.30f, 0.14f), shader, handMount, null, 1.15f);
                    if (isHackJob)
                    {
                        // PISTOL +PP: oversized flared brass/magma fireball shroud + glowing orange side vents!
                        CreateCylinderAlongZ("PistolPPNeck", new Vector3(0f, 0.075f, 0.46f), 0.18f, 0.18f, 0.14f, brass, shader, handMount, 0.45f);
                        CreateCylinderAlongZ("PistolPPShroud", new Vector3(0f, 0.075f, 0.59f), 0.26f, 0.26f, 0.22f, darkSteel, shader, handMount);
                        CreateCylinderAlongZ("PistolPPVent1", new Vector3(0f, 0.075f, 0.54f), 0.275f, 0.275f, 0.045f, moltenOrange, shader, handMount, 1.75f, castShadows: false);
                        CreateCylinderAlongZ("PistolPPVent2", new Vector3(0f, 0.075f, 0.63f), 0.285f, 0.285f, 0.045f, moltenOrange, shader, handMount, 1.75f, castShadows: false);
                        var ppCrown = CreateCylinderAlongZ("PistolPPCrown", new Vector3(0f, 0.075f, 0.71f), 0.31f, 0.31f, 0.065f, gold, shader, handMount, 1.85f, castShadows: false);
                        liveAccent = ppCrown.transform;
                        return 0.76f;
                    }
                    // Smooth cylindrical suppressor / extended muzzle tip
                    CreateCylinderAlongZ("PistolSuppressor", new Vector3(0f, 0.075f, 0.52f), 0.115f, 0.115f, 0.24f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("PistolMuzzleTip", new Vector3(0f, 0.075f, 0.645f), 0.125f, 0.125f, 0.035f, gunMetal, shader, handMount);
                    return 0.67f;

                case WeaponId.BrassKnuckles:
                    // High-Detail Brass Knuckles: chunky sculpted 4-ring gleaming gold knuckle duster w/ metallic sheen & raised impact studs!
                    CreateOrganicPart("KnucklePalmBar", OrganicMeshKind.Capsule, new Vector3(0f, -0.02f, 0.04f), new Vector3(0.11f, 0.36f, 0.11f), brass, shader, handMount, new Vector3(0f, 0f, 90f), 0.45f);
                    CreateOrganicPart("KnuckleFrontBridge", OrganicMeshKind.Capsule, new Vector3(0f, 0.02f, 0.20f), new Vector3(0.12f, 0.40f, 0.12f), gold, shader, handMount, new Vector3(0f, 0f, 90f), 0.75f);
                    for (int s = 0; s < 4; s++)
                    {
                        float sx = -0.135f + s * 0.09f;
                        // 4 sculpted cylindrical finger rings + raised impact studs
                        CreateOrganicPart($"KnuckleRing_{s}", OrganicMeshKind.Cylinder, new Vector3(sx, 0.00f, 0.12f), new Vector3(0.095f, 0.16f, 0.15f), gold, shader, handMount, null, 0.55f);
                        CreateOrganicPart($"KnuckleStud_{s}", OrganicMeshKind.Head, new Vector3(sx, 0.025f, 0.275f), new Vector3(0.075f, 0.095f, 0.085f), new Color(1.00f, 0.96f, 0.58f), shader, handMount, null, 1.15f);
                    }
                    return 0.34f;

                case WeaponId.Sniper:
                    // High-Detail Sniper: sculpted cheek-rest stock, receiver, oversized twin-ring cylindrical scope
                    // w/ glowing cyan glass lenses, folded twin cylindrical bipod, long fluted barrel & muzzle brake!
                    CreateOrganicPart("SniperStock", OrganicMeshKind.Capsule, new Vector3(0f, -0.02f, -0.04f), new Vector3(0.16f, 0.44f, 0.20f), wood, shader, handMount, new Vector3(84f, 0f, 0f));
                    CreateOrganicPart("SniperCheekRest", OrganicMeshKind.Capsule, new Vector3(0f, 0.07f, -0.06f), new Vector3(0.15f, 0.22f, 0.10f), darkSteel, shader, handMount, new Vector3(90f, 0f, 0f));
                    CreateBevelPart("SniperReceiver", new Vector3(0f, 0.04f, 0.28f), new Vector3(0.18f, 0.18f, 0.38f), gunSteel, shader, handMount, BevelStyle.Chunky);
                    CreateOrganicPart("SniperBoltHandle", OrganicMeshKind.Capsule, new Vector3(0.13f, 0.06f, 0.22f), new Vector3(0.055f, 0.14f, 0.055f), chrome, shader, handMount, new Vector3(0f, 0f, 70f));
                    // Oversized twin-ring cylindrical sniper scope with glowing cyan lenses!
                    CreateOrganicPart("ScopeMountRear", OrganicMeshKind.Cylinder, new Vector3(0f, 0.155f, 0.18f), new Vector3(0.09f, 0.11f, 0.09f), darkSteel, shader, handMount);
                    CreateOrganicPart("ScopeMountFront", OrganicMeshKind.Cylinder, new Vector3(0f, 0.155f, 0.40f), new Vector3(0.09f, 0.11f, 0.09f), darkSteel, shader, handMount);
                    CreateCylinderAlongZ("SniperScopeTube", new Vector3(0f, 0.235f, 0.30f), 0.135f, 0.135f, 0.46f, gunSteel, shader, handMount);
                    CreateCylinderAlongZ("SniperScopeBellF", new Vector3(0f, 0.235f, 0.54f), 0.19f, 0.19f, 0.12f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("SniperScopeBellR", new Vector3(0f, 0.235f, 0.08f), 0.16f, 0.16f, 0.09f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("SniperScopeLensF", new Vector3(0f, 0.235f, 0.605f), 0.165f, 0.165f, 0.03f, cyanLens, shader, handMount, 1.50f, castShadows: false);
                    CreateCylinderAlongZ("SniperScopeLensR", new Vector3(0f, 0.235f, 0.03f), 0.135f, 0.135f, 0.03f, cyanLens, shader, handMount, 1.15f, castShadows: false);
                    // Folded twin cylindrical bipod legs underneath forend
                    CreateCylinderAlongZ("SniperBipodL", new Vector3(-0.075f, -0.085f, 0.66f), 0.055f, 0.055f, 0.32f, darkSteel, shader, handMount, 0f, true, new Vector3(-12f, -6f, 0f));
                    CreateCylinderAlongZ("SniperBipodR", new Vector3(0.075f, -0.085f, 0.66f), 0.055f, 0.055f, 0.32f, darkSteel, shader, handMount, 0f, true, new Vector3(-12f, 6f, 0f));

                    if (isHackJob)
                    {
                        // DOUBLE BARREL BARRETTE: bold side-by-side twin fluted cylindrical barrels + dual crimson brakes!
                        CreateCylinderAlongZ("BarretteBarrelL", new Vector3(-0.085f, 0.055f, 0.80f), 0.105f, 0.105f, 0.96f, darkSteel, shader, handMount);
                        CreateCylinderAlongZ("BarretteBarrelR", new Vector3(0.085f, 0.055f, 0.80f), 0.105f, 0.105f, 0.96f, darkSteel, shader, handMount);
                        CreateBevelPart("BarretteClampMid", new Vector3(0f, 0.055f, 0.72f), new Vector3(0.28f, 0.13f, 0.09f), gunMetal, shader, handMount, BevelStyle.Tight);
                        CreateBevelPart("BarretteClampTip", new Vector3(0f, 0.055f, 1.06f), new Vector3(0.28f, 0.13f, 0.09f), gunMetal, shader, handMount, BevelStyle.Tight);
                        CreateBevelPart("BarretteBrakeL", new Vector3(-0.085f, 0.055f, 1.32f), new Vector3(0.14f, 0.17f, 0.20f), new Color(1.00f, 0.22f, 0.34f), shader, handMount, BevelStyle.Tight, null, 1.45f);
                        CreateBevelPart("BarretteBrakeR", new Vector3(0.085f, 0.055f, 1.32f), new Vector3(0.14f, 0.17f, 0.20f), new Color(1.00f, 0.22f, 0.34f), shader, handMount, BevelStyle.Tight, null, 1.45f);
                        return 1.42f;
                    }
                    CreateCylinderAlongZ("SniperBarrel", new Vector3(0f, 0.055f, 0.78f), 0.11f, 0.11f, 0.92f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("SniperFluteRing1", new Vector3(0f, 0.055f, 0.62f), 0.13f, 0.13f, 0.05f, gunMetal, shader, handMount);
                    CreateCylinderAlongZ("SniperFluteRing2", new Vector3(0f, 0.055f, 0.92f), 0.13f, 0.13f, 0.05f, gunMetal, shader, handMount);
                    CreateBevelPart("SniperMuzzleBrake", new Vector3(0f, 0.055f, 1.26f), new Vector3(0.22f, 0.16f, 0.18f), chrome, shader, handMount, BevelStyle.Tight);
                    return 1.34f;

                case WeaponId.AR:
                    // High-Detail AR: chunky tactical upper/lower receiver, angled curved magazine,
                    // vented cylindrical barrel shroud + flash hider, red-dot optic rail!
                    CreateBevelPart("ArStock", new Vector3(0f, -0.01f, -0.10f), new Vector3(0.15f, 0.20f, 0.28f), darkSteel, shader, handMount, BevelStyle.Chunky);
                    CreateBevelPart("ArReceiverLower", new Vector3(0f, 0.01f, 0.20f), new Vector3(0.18f, 0.13f, 0.40f), darkSteel, shader, handMount, BevelStyle.Tight);
                    CreateBevelPart("ArReceiverUpper", new Vector3(0f, 0.09f, 0.22f), new Vector3(0.20f, 0.13f, 0.44f), gunSteel, shader, handMount, BevelStyle.Chunky);
                    CreateOrganicPart("ArCurvedMag", OrganicMeshKind.Capsule, new Vector3(0f, -0.17f, 0.29f), new Vector3(0.11f, 0.32f, 0.15f), darkSteel, shader, handMount, new Vector3(16f, 0f, 0f));
                    // Vented cylindrical handguard shroud + cooling rings
                    CreateCylinderAlongZ("ArVentedShroud", new Vector3(0f, 0.065f, 0.56f), 0.175f, 0.175f, 0.34f, gunMetal, shader, handMount);
                    for (int vr = 0; vr < 3; vr++)
                    {
                        CreateCylinderAlongZ($"ArShroudVent_{vr}", new Vector3(0f, 0.065f, 0.47f + vr * 0.09f), 0.188f, 0.188f, 0.03f, darkSteel, shader, handMount);
                    }
                    CreateCylinderAlongZ("ArBarrel", new Vector3(0f, 0.065f, 0.80f), 0.095f, 0.095f, 0.26f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("ArFlashHider", new Vector3(0f, 0.065f, 0.94f), 0.13f, 0.13f, 0.10f, chrome, shader, handMount);
                    // Top Picatinny rail + cylindrical red-dot optic
                    CreateBevelPart("ArOpticRail", new Vector3(0f, 0.17f, 0.24f), new Vector3(0.10f, 0.045f, 0.34f), darkSteel, shader, handMount, BevelStyle.Tight);
                    CreateCylinderAlongZ("ArRedDotTube", new Vector3(0f, 0.23f, 0.24f), 0.13f, 0.13f, 0.22f, darkSteel, shader, handMount);
                    CreateCylinderAlongZ("ArRedDotLens", new Vector3(0f, 0.23f, 0.355f), 0.105f, 0.105f, 0.025f, new Color(1.00f, 0.22f, 0.18f), shader, handMount, 1.50f, castShadows: false);
                    return 0.98f;

                case WeaponId.SMG:
                    // High-Detail SMG: stubby high-fire-rate receiver, fat vertical cylindrical drum magazine,
                    // perforated cylindrical heat-shroud barrel, wire folding stock!
                    CreateBevelPart("SmgReceiver", new Vector3(0f, 0.045f, 0.18f), new Vector3(0.20f, 0.20f, 0.38f), gunSteel, shader, handMount, BevelStyle.Chunky);
                    CreateBevelPart("SmgGoldStripe", new Vector3(0f, 0.09f, 0.18f), new Vector3(0.215f, 0.055f, 0.32f), gold, shader, handMount, BevelStyle.Tight, null, 0.45f);
                    // Fat vertical cylindrical drum magazine underneath!
                    CreateOrganicPart("SmgDrumMag", OrganicMeshKind.Cylinder, new Vector3(0f, -0.14f, 0.24f), new Vector3(0.28f, 0.22f, 0.28f), darkSteel, shader, handMount);
                    CreateOrganicPart("SmgDrumCap", OrganicMeshKind.Cylinder, new Vector3(0f, -0.14f, 0.24f), new Vector3(0.30f, 0.05f, 0.30f), brass, shader, handMount);
                    // Perforated cylindrical heat-shroud barrel
                    CreateCylinderAlongZ("SmgHeatShroud", new Vector3(0f, 0.055f, 0.46f), 0.145f, 0.145f, 0.24f, gunMetal, shader, handMount);
                    CreateCylinderAlongZ("SmgBarrelTip", new Vector3(0f, 0.055f, 0.59f), 0.10f, 0.10f, 0.09f, darkSteel, shader, handMount);
                    // Compact wire folding stock
                    CreateCylinderAlongZ("SmgFoldStockTop", new Vector3(0.06f, 0.09f, -0.10f), 0.04f, 0.04f, 0.24f, chrome, shader, handMount);
                    CreateCylinderAlongZ("SmgFoldStockBot", new Vector3(0.06f, -0.01f, -0.10f), 0.04f, 0.04f, 0.24f, chrome, shader, handMount);
                    CreateBevelPart("SmgFoldButt", new Vector3(0.06f, 0.04f, -0.22f), new Vector3(0.06f, 0.16f, 0.05f), darkSteel, shader, handMount, BevelStyle.Tight);
                    return 0.64f;

                case WeaponId.GrenadeLauncher:
                    // High-Detail Grenade Launcher: oversized fat cylindrical launch tube + thick 6-chamber revolving
                    // cylindrical drum + leaf sight; Metal of Honor adds China Lake pump tube + silver shuriken star racks!
                    CreateOrganicPart("GlStock", OrganicMeshKind.Capsule, new Vector3(0f, -0.03f, -0.08f), new Vector3(0.17f, 0.34f, 0.20f), wood, shader, handMount, new Vector3(80f, 0f, 0f));
                    Color glOlive = isHackJob ? new Color(0.24f, 0.40f, 0.22f) : new Color(0.32f, 0.50f, 0.28f);
                    CreateCylinderAlongZ("GlLaunchTube", new Vector3(0f, 0.085f, 0.46f), 0.23f, 0.23f, 0.62f, glOlive, shader, handMount);
                    CreateCylinderAlongZ("GlMuzzleCollar", new Vector3(0f, 0.085f, 0.77f), 0.27f, 0.27f, 0.09f, isHackJob ? gold : darkSteel, shader, handMount, isHackJob ? 1.15f : 0f);
                    // Thick 6-chamber revolving cylinder drum with 6 brass 40mm shell rings!
                    CreateCylinderAlongZ("GlRotaryDrum", new Vector3(0f, -0.02f, 0.22f), 0.34f, 0.34f, 0.26f, darkSteel, shader, handMount);
                    for (int ch = 0; ch < 6; ch++)
                    {
                        float ang = ch * (Mathf.PI * 2f / 6f);
                        float cx = Mathf.Cos(ang) * 0.115f;
                        float cy = -0.02f + Mathf.Sin(ang) * 0.115f;
                        CreateCylinderAlongZ($"GlDrumChamber_{ch}", new Vector3(cx, cy, 0.355f), 0.075f, 0.075f, 0.035f, brass, shader, handMount);
                    }
                    // Flip-up leaf ladder sight
                    CreateBevelPart("GlLeafSight", new Vector3(0f, 0.25f, 0.54f), new Vector3(0.12f, 0.14f, 0.04f), chrome, shader, handMount, BevelStyle.Tight);
                    if (isHackJob)
                    {
                        // METAL OF HONOR: China Lake under-barrel cylindrical pump tube + gleaming silver shuriken-star side racks!
                        CreateCylinderAlongZ("ChinaLakePumpTube", new Vector3(0f, -0.075f, 0.56f), 0.135f, 0.135f, 0.44f, darkSteel, shader, handMount);
                        CreateCylinderAlongZ("ChinaLakePumpGrip", new Vector3(0f, -0.075f, 0.54f), 0.19f, 0.19f, 0.22f, brightWood, shader, handMount);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            string sTag = side < 0 ? "L" : "R";
                            CreateBevelPart($"ShurikenStarA_{sTag}", new Vector3(side * 0.18f, 0.085f, 0.48f), new Vector3(0.035f, 0.20f, 0.055f), chrome, shader, handMount, BevelStyle.Tight, new Vector3(45f, 0f, 0f), 1.05f);
                            CreateBevelPart($"ShurikenStarB_{sTag}", new Vector3(side * 0.18f, 0.085f, 0.48f), new Vector3(0.035f, 0.055f, 0.20f), chrome, shader, handMount, BevelStyle.Tight, new Vector3(45f, 0f, 0f), 1.05f);
                        }
                        return 0.84f;
                    }
                    return 0.82f;

                case WeaponId.FlameThrower:
                    // High-Detail Flame Thrower: twin bright-red pressurized cylindrical fuel canisters w/ brass pressure rings
                    // + hose + cylindrical burner nozzle w/ live flickering blue-orange pilot flame;
                    // Horde Hoover adds chunky retro vacuum housing + wide glowing cyan suction bell mouth!
                    Color fuelRed = isHackJob ? new Color(0.90f, 0.16f, 0.24f) : new Color(0.96f, 0.20f, 0.12f);
                    CreateCylinderAlongZ("FuelTankL", new Vector3(-0.11f, -0.08f, 0.18f), 0.165f, 0.165f, 0.42f, fuelRed, shader, handMount);
                    CreateCylinderAlongZ("FuelTankR", new Vector3(0.11f, -0.08f, 0.18f), 0.165f, 0.165f, 0.42f, fuelRed, shader, handMount);
                    CreateCylinderAlongZ("FuelRingL", new Vector3(-0.11f, -0.08f, 0.18f), 0.180f, 0.180f, 0.055f, brass, shader, handMount);
                    CreateCylinderAlongZ("FuelRingR", new Vector3(0.11f, -0.08f, 0.18f), 0.180f, 0.180f, 0.055f, brass, shader, handMount);
                    CreateOrganicPart("FuelHose", OrganicMeshKind.Capsule, new Vector3(0f, -0.02f, 0.38f), new Vector3(0.075f, 0.22f, 0.075f), darkSteel, shader, handMount, new Vector3(45f, 0f, 0f));
                    CreateCylinderAlongZ("FlameNozzleBarrel", new Vector3(0f, 0.075f, 0.50f), 0.145f, 0.145f, 0.56f, gunSteel, shader, handMount);
                    CreateCylinderAlongZ("FlameNozzleTip", new Vector3(0f, 0.075f, 0.78f), 0.19f, 0.19f, 0.10f, darkSteel, shader, handMount);
                    if (isHackJob)
                    {
                        // HORDE HOOVER: chunky retro vacuum motor housing + wide glowing suction bell mouth!
                        CreateCylinderAlongZ("HooverMotorHousing", new Vector3(0f, 0.075f, 0.24f), 0.28f, 0.26f, 0.34f, new Color(0.16f, 0.72f, 0.84f), shader, handMount);
                        CreateCylinderAlongZ("HooverNozzleNeck", new Vector3(0f, 0.075f, 0.82f), 0.24f, 0.24f, 0.14f, chrome, shader, handMount);
                        var bellRoot = new GameObject("HooverSuctionBell").transform;
                        bellRoot.SetParent(handMount, false);
                        bellRoot.localPosition = new Vector3(0f, 0.075f, 0.96f);
                        CreateCylinderAlongZ("HooverBellMid", new Vector3(0f, 0f, -0.04f), 0.34f, 0.30f, 0.12f, new Color(0.18f, 0.76f, 0.92f), shader, bellRoot, 0.45f);
                        CreateCylinderAlongZ("HooverBellMouth", new Vector3(0f, 0f, 0.06f), 0.44f, 0.36f, 0.10f, cyanLens, shader, bellRoot, 1.55f, castShadows: false);
                        liveAccent = bellRoot;
                        return 1.06f;
                    }
                    // Live flickering blue-orange pilot flame at burner nozzle!
                    var pilotRoot = new GameObject("FlamePilotTip").transform;
                    pilotRoot.SetParent(handMount, false);
                    pilotRoot.localPosition = new Vector3(0f, 0.095f, 0.86f);
                    CreateOrganicPart("FlamePilotOuter", OrganicMeshKind.Head, Vector3.zero, new Vector3(0.16f, 0.20f, 0.18f), new Color(1.00f, 0.48f, 0.06f), shader, pilotRoot, null, 1.75f, castShadows: false);
                    CreateOrganicPart("FlamePilotBlueCore", OrganicMeshKind.Head, new Vector3(0f, -0.02f, -0.02f), new Vector3(0.09f, 0.12f, 0.11f), cyanLens, shader, pilotRoot, null, 2.00f, castShadows: false);
                    liveAccent = pilotRoot;
                    return 0.90f;

                case WeaponId.ChastityBelt:
                    // High-Detail Chastity Belt: sculpted riveted iron belt segment + oversized gleaming brass padlock + shimmering cyan energy ring!
                    CreateOrganicPart("IronBeltBand", OrganicMeshKind.Cylinder, new Vector3(0f, 0.02f, 0.12f), new Vector3(0.42f, 0.14f, 0.22f), gunMetal, shader, handMount);
                    for (int rv = -2; rv <= 2; rv++)
                    {
                        CreateOrganicPart($"IronRivet_{rv}", OrganicMeshKind.Head, new Vector3(rv * 0.085f, 0.02f, 0.22f), new Vector3(0.045f, 0.045f, 0.045f), chrome, shader, handMount);
                    }
                    CreateBevelPart("BeltPadlockBody", new Vector3(0f, 0.00f, 0.24f), new Vector3(0.26f, 0.28f, 0.13f), gold, shader, handMount, BevelStyle.Chunky, null, 0.45f);
                    CreateOrganicPart("BeltShackleL", OrganicMeshKind.Capsule, new Vector3(-0.075f, 0.19f, 0.24f), new Vector3(0.055f, 0.16f, 0.055f), chrome, shader, handMount);
                    CreateOrganicPart("BeltShackleR", OrganicMeshKind.Capsule, new Vector3(0.075f, 0.19f, 0.24f), new Vector3(0.055f, 0.16f, 0.055f), chrome, shader, handMount);
                    CreateOrganicPart("BeltShackleTop", OrganicMeshKind.Capsule, new Vector3(0f, 0.255f, 0.24f), new Vector3(0.055f, 0.20f, 0.055f), chrome, shader, handMount, new Vector3(0f, 0f, 90f));
                    CreateOrganicPart("BeltKeyhole", OrganicMeshKind.Capsule, new Vector3(0f, -0.01f, 0.31f), new Vector3(0.055f, 0.11f, 0.03f), darkSteel, shader, handMount);
                    var auraRing = CreateOrganicPart("BeltEnergyRing", OrganicMeshKind.Cylinder, new Vector3(0f, 0.02f, 0.20f), new Vector3(0.48f, 0.045f, 0.48f), cyanLens, shader, handMount, null, 1.45f, castShadows: false);
                    liveAccent = auraRing.transform;
                    return 0.38f;

                default:
                    CreateCylinderAlongZ("DefaultGunBarrel", new Vector3(0f, 0.04f, 0.36f), 0.14f, 0.14f, 0.56f, gunSteel, shader, handMount);
                    return 0.64f;
            }
        }

        public Vector3 GetArmBarrelWorldPosition(int armIndex)
        {
            if (armIndex >= 0 && armIndex < ArmCount && _barrelTips[armIndex] != null)
            {
                Vector3 pos = _barrelTips[armIndex].position;
                // Keep projectiles at consistent chest height relative to player floor level
                pos.y = transform.position.y + 1.10f;
                return pos;
            }
            return transform.position + Vector3.up * 1.15f;
        }

        private void EnsureMuzzleFlashLight()
        {
            if (MuzzleFlashLight != null) return;
            var go = new GameObject("MuzzleFlashLight");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.35f, 0.75f);
            MuzzleFlashLight = go.AddComponent<Light>();
            MuzzleFlashLight.type = LightType.Point;
            MuzzleFlashLight.shadows = LightShadows.None;
            MuzzleFlashLight.color = new Color(1.00f, 0.76f, 0.28f);
            MuzzleFlashLight.range = 12.0f;
            MuzzleFlashLight.intensity = 0f;
            MuzzleFlashLight.enabled = false;
        }

        public void TriggerCombatFlashLight(Vector3 worldPos, Color color, float intensity = 4.6f, float range = 12.0f, float duration = 0.09f)
        {
            EnsureMuzzleFlashLight();
            if (MuzzleFlashLight == null) return;

            float currentLive = (_muzzleLightTimer > 0f && _muzzleLightMaxDur > 0.001f)
                ? (_muzzleLightPeakIntensity * Mathf.Pow(Mathf.Clamp01(_muzzleLightTimer / _muzzleLightMaxDur), 1.45f))
                : 0f;
            if (currentLive > 0.1f && intensity < currentLive * 0.72f)
            {
                return;
            }

            _muzzleLightWorldPos = worldPos + Vector3.up * 0.28f;
            _muzzleLightPeakIntensity = Mathf.Clamp(intensity, 1.2f, 14.0f);
            _muzzleLightMaxDur = Mathf.Max(0.04f, duration);
            _muzzleLightTimer = _muzzleLightMaxDur;

            MuzzleFlashLight.transform.position = _muzzleLightWorldPos;
            MuzzleFlashLight.color = color;
            MuzzleFlashLight.range = Mathf.Clamp(range, 6.0f, 24.0f);
            MuzzleFlashLight.intensity = _muzzleLightPeakIntensity;
            MuzzleFlashLight.enabled = true;
        }

        public void TriggerArmMuzzleFlash(int armIndex, Color flashColor)
        {
            TriggerArmMuzzleFlash(armIndex, flashColor, WeaponId.Pistol, isHackJob: false, comboStep: 0);
        }

        public void TriggerArmMuzzleFlash(int armIndex, Color flashColor, WeaponId weaponId, bool isHackJob = false, int comboStep = 0)
        {
            if (armIndex < 0 || armIndex >= ArmCount) return;

            bool isKnuckles = (weaponId == WeaponId.BrassKnuckles);
            _armAltShotParity[armIndex] = 1 - _armAltShotParity[armIndex];
            _armIsMeleePunch[armIndex] = isKnuckles;
            _armPunchComboStep[armIndex] = comboStep;

            if (isKnuckles)
            {
                // Alternating chunky left-right forward jab / uppercut punch arc!
                bool isUppercut = (comboStep == 2);
                _armRecoilTimer[armIndex] = 1f;
                _armRecoilDuration[armIndex] = isUppercut ? 0.24f : 0.17f;
                _armRecoilStrength[armIndex] = isUppercut ? 1.35f : 1.0f;
                _armRecoilOffsets[armIndex] = isUppercut ? -0.46f : -0.36f; // Negative offset = chunky forward punch lunge!
                _armRecoilPitch[armIndex] = isUppercut ? 34f : 10f;
                _armRecoilYaw[armIndex] = (_armAltShotParity[armIndex] == 0 ? 1f : -1f) * (isUppercut ? 18f : 26f);

                // If Slot 0 holds Brass Knuckles and Left Arm is free, alternate punches across left/right arms!
                if (armIndex == ArmRightMain && Stats != null && Stats.Weapons.Count <= 1 && _armAltShotParity[armIndex] == 1)
                {
                    _armIsMeleePunch[ArmLeftMain] = true;
                    _armPunchComboStep[ArmLeftMain] = comboStep;
                    _armRecoilTimer[ArmLeftMain] = 1f;
                    _armRecoilDuration[ArmLeftMain] = isUppercut ? 0.24f : 0.17f;
                    _armRecoilStrength[ArmLeftMain] = isUppercut ? 1.35f : 1.0f;
                    _armRecoilOffsets[ArmLeftMain] = isUppercut ? -0.46f : -0.36f;
                    _armRecoilPitch[ArmLeftMain] = isUppercut ? 34f : 10f;
                    _armRecoilYaw[ArmLeftMain] = -24f;
                }
            }
            else
            {
                float strength;
                float dur;
                switch (weaponId)
                {
                    case WeaponId.Shotgun:         strength = 1.38f; dur = 0.22f; break;
                    case WeaponId.Sniper:          strength = 1.48f; dur = 0.25f; break;
                    case WeaponId.GrenadeLauncher: strength = 1.32f; dur = 0.24f; break;
                    case WeaponId.AR:              strength = 0.92f; dur = 0.14f; break;
                    case WeaponId.SMG:             strength = 0.64f; dur = 0.10f; break;
                    case WeaponId.FlameThrower:    strength = 0.45f; dur = 0.12f; break;
                    case WeaponId.ChastityBelt:    strength = 0.58f; dur = 0.18f; break;
                    default:                       strength = 0.95f; dur = 0.15f; break; // Pistol
                }
                if (isHackJob) strength *= 1.15f;

                _armRecoilTimer[armIndex] = 1f;
                _armRecoilDuration[armIndex] = dur;
                _armRecoilStrength[armIndex] = strength;
                _armRecoilOffsets[armIndex] = Mathf.Min(0.32f, 0.18f * strength);
                _armRecoilPitch[armIndex] = Mathf.Min(28f, 15f * strength);
                _armRecoilYaw[armIndex] = (_armAltShotParity[armIndex] == 0 ? 1f : -1f) * (4.2f * strength);
            }

            // Wave D: Transient dynamic Point Light illuminating ceramic tiles & nearby zombies on every shot!
            TriggerCombatFlashLight(GetArmBarrelWorldPosition(armIndex), flashColor, intensity: isKnuckles ? 3.2f : 4.5f, range: 11.5f, duration: 0.085f);

            var mf = _muzzleFlashes[armIndex];
            if (mf == null) return;

            _muzzleFlashTimers[armIndex] = 0.065f;
            mf.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            var renderers = mf.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null || mr.sharedMaterial == null) continue;
                if (mr.gameObject.name == "FlashCore") continue;
                var mat = mr.sharedMaterial;
                mat.color = flashColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", flashColor);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", flashColor * 1.85f);
            }
            if (!mf.gameObject.activeSelf) mf.gameObject.SetActive(true);
        }

        // Spec 023: ZERO crosshair reticle and ZERO floor auto-aim cone clutter — kept as safe no-ops for API compatibility.
        public void UpdateAutoConeVisual(float displayRange, bool visible)
        {
            if (_autoConeRoot != null && _autoConeRoot.activeSelf) _autoConeRoot.SetActive(false);
            if (_reticleVisual != null && _reticleVisual.gameObject.activeSelf) _reticleVisual.gameObject.SetActive(false);
        }

        public void UpdateAutoTargetRings(bool active0, Vector3 pos0, float rad0, bool active1, Vector3 pos1, float rad1)
        {
            for (int i = 0; i < _autoTargetRings.Length; i++)
            {
                if (_autoTargetRings[i] != null && _autoTargetRings[i].activeSelf)
                    _autoTargetRings[i].SetActive(false);
            }
        }

        private static Vector3 SmoothRotateXZ(Vector3 current, Vector3 target, float turnSpeed, float dt)
        {
            current.y = 0f;
            target.y = 0f;
            if (target.sqrMagnitude < 0.0001f) return current.sqrMagnitude > 0.0001f ? current.normalized : Vector3.forward;
            if (current.sqrMagnitude < 0.0001f) return target.normalized;

            float curYaw = Mathf.Atan2(current.x, current.z) * Mathf.Rad2Deg;
            float tgtYaw = Mathf.Atan2(target.x, target.z) * Mathf.Rad2Deg;
            float nextYaw = Mathf.LerpAngle(curYaw, tgtYaw, Mathf.Clamp01(turnSpeed * dt));
            float rad = nextYaw * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad), 0f, Mathf.Cos(rad));
        }

        private static Material CreateStyledMaterial(Shader shader, Color color, float emissiveStrength = 0f)
        {
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (emissiveStrength > 0f)
            {
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissiveStrength);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * (1.2f * emissiveStrength));
                }
            }
            return mat;
        }

        private GameObject CreatePart(string name, Vector3 localPos, Vector3 scale, Color color, Shader shader, Transform parent, float emissiveStrength = 0f)
        {
            bool castShadows = emissiveStrength < 1.2f;
            return ProceduralBevelMesh.CreateBevelBox(
                name,
                parent,
                localPos,
                scale,
                CreateStyledMaterial(shader, color, emissiveStrength),
                BevelStyle.Tight,
                Quaternion.identity,
                castShadows);
        }

        public void Tick(float dt)
        {
            if (Stats == null || Mall == null) return;
            ControlInput.Poll(ControlCfg);

            if (InvulnTimer > 0f) InvulnTimer -= dt;
            if (LastFallDamageTimer > 0f) LastFallDamageTimer = Mathf.Max(0f, LastFallDamageTimer - dt);

            // HUNKY SUIT deliberate user-requested slow passive HP regen exception (no lifesteal; Food Courts remain main heal)
            if (Stats.HunkySuitRegenPerSec > 0f && Stats.CurrentHp > 0f && Stats.CurrentHp < Stats.MaxHp)
            {
                Stats.CurrentHp = Mathf.Min(Stats.MaxHp, Stats.CurrentHp + Stats.HunkySuitRegenPerSec * dt);
            }

            // NanoTech Energy Shield recharge after brief delay
            if (Stats.MaxShield > 0f)
            {
                if (Stats.ShieldDelayTimer > 0f)
                    Stats.ShieldDelayTimer = Mathf.Max(0f, Stats.ShieldDelayTimer - dt);
                else if (Stats.CurrentShield < Stats.MaxShield)
                    Stats.CurrentShield = Mathf.Min(Stats.MaxShield, Stats.CurrentShield + Stats.ShieldRechargeRate * dt);
            }

            SyncArmRigIfNeeded();

            // When downed in 2P Co-op: P1 kneels in place (cannot move or shoot) while shared camera stays active!
            if (IsDowned)
            {
                Velocity = Vector3.zero;
                IsFiring = false;
                IsManualTriggerHeld = false;
                IsManualOverrideActive = false;
                IsSliding = false;
                for (int a = 0; a < ArmCount; a++)
                {
                    if (_muzzleFlashes[a] != null && _muzzleFlashes[a].gameObject.activeSelf)
                        _muzzleFlashes[a].gameObject.SetActive(false);
                }
                if (MuzzleFlashLight != null && _muzzleLightTimer > 0f)
                {
                    _muzzleLightTimer = Mathf.Max(0f, _muzzleLightTimer - dt);
                    if (_muzzleLightTimer <= 0f)
                    {
                        MuzzleFlashLight.intensity = 0f;
                        MuzzleFlashLight.enabled = false;
                    }
                }
                UpdateP1DownedRingVisual();
                UpdateArticulatedSurvivorAnimation(dt, 0f);
                UpdateDynamicCamera(dt, 0f);
                return;
            }

            // Clean 3rd-Person Mouse-Steer Camera & Facing (Spec 023):
            // Mouse X turns BOTH player facing AND camera yaw locked directly behind the player (CameraYaw == FacingYaw,
            // zero deadzone lag, zero rubber-banding). Mouse Y gently tilts pitch inside 20..42 deg (default 30 deg).
            // Clean fallback steering via Q/E, LB/RB, or Gamepad Right Stick when pointer lock is not active.
            var camCfg = CameraCfg ?? new CameraConfig();
            var ctrlCfg = ControlCfg ?? new ControlConfig();
            float sensScale = Mathf.Clamp(MouseSensitivityMult, 0.4f, 2.2f);
            float yawSens = (ctrlCfg.mouseYawSensitivity > 0.05f ? ctrlCfg.mouseYawSensitivity : 2.4f) * sensScale;
            float pitchSens = (ctrlCfg.mousePitchSensitivity > 0.05f ? ctrlCfg.mousePitchSensitivity : 1.6f) * sensScale;

            float yawDelta = 0f;
            float pitchDelta = 0f;

            bool pointerLocked = Cursor.lockState == CursorLockMode.Locked;
            if (!ControlInput.HasFakeGamepad && (pointerLocked || ControlInput.MouseRightHeld || Mathf.Abs(ControlInput.MouseDeltaX) > 0.001f))
            {
                yawDelta += ControlInput.MouseDeltaX * yawSens;
                pitchDelta -= ControlInput.MouseDeltaY * pitchSens;
            }
            if (Mathf.Abs(ControlInput.CameraRotate) > 0.01f)
            {
                yawDelta += ControlInput.CameraRotate * 120f * dt;
            }
            if (ControlInput.RightStickDeflected)
            {
                yawDelta += ControlInput.RightStick.x * 165f * dt;
                pitchDelta -= ControlInput.RightStick.y * 65f * dt;
            }
            if (ControlInput.ArrowAiming)
            {
                yawDelta += ControlInput.ArrowAxes.x * 135f * dt;
                pitchDelta -= ControlInput.ArrowAxes.y * 55f * dt;
            }

            if (Mathf.Abs(yawDelta) > 0.0001f)
            {
                FacingYaw = Mathf.DeltaAngle(0f, FacingYaw + yawDelta);
            }
            CameraYaw = FacingYaw;
            IsCameraFollowingFacing = true;

            float minPitch = camCfg.pitchMinDeg > 5f ? camCfg.pitchMinDeg : 20f;
            float maxPitch = camCfg.pitchMaxDeg > minPitch ? camCfg.pitchMaxDeg : 42f;
            _userPitchDeg = Mathf.Clamp(_userPitchDeg + pitchDelta, minPitch, maxPitch);

            // Facing & Aim cleanly follow CameraYaw / FacingYaw (NO crosshair, NO manual cursor raycast aiming!)
            Vector3 lookFwd = Quaternion.Euler(0f, FacingYaw, 0f) * Vector3.forward;
            Vector3 camFwd = lookFwd;
            Vector3 camRight = Quaternion.Euler(0f, FacingYaw, 0f) * Vector3.right;
            FacingDirection = lookFwd;
            AimDirection = lookFwd;
            VisualFacingDirection = lookFwd;
            AimWorldPoint = transform.position + lookFwd * 8.0f;

            // LEFT STICK / WASD — Movement strictly relative to camera facing!
            Vector2 moveAxes = ControlInput.MoveAxes;
            Vector3 moveInput = camFwd * moveAxes.y + camRight * moveAxes.x;
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            // Holding LMB / RT fires straight ahead along facing direction (great for smashing storefront glass & shutters!)
            bool manualTrigger = ControlInput.MouseFireHeld || ControlInput.RightTriggerHeld;
            IsManualTriggerHeld = manualTrigger;
            IsManualOverrideActive = manualTrigger;
            IsFiring = manualTrigger;

            // Update independent cartoon starburst muzzle flashes across all active arms
            for (int a = 0; a < ArmCount; a++)
            {
                var mf = _muzzleFlashes[a];
                if (mf == null) continue;
                if (_muzzleFlashTimers[a] > 0f)
                {
                    _muzzleFlashTimers[a] -= dt;
                    float pulse = Mathf.Clamp01(_muzzleFlashTimers[a] / 0.065f);
                    float s = Mathf.Lerp(0.55f, 1.32f, pulse);
                    mf.localScale = new Vector3(s, s, s);
                    if (!mf.gameObject.activeSelf) mf.gameObject.SetActive(true);
                }
                else if (mf.gameObject.activeSelf)
                {
                    mf.gameObject.SetActive(false);
                }
            }

            // Decay transient dynamic muzzle / explosion Point Light smoothly across ceramic floor tiles!
            if (MuzzleFlashLight != null && _muzzleLightTimer > 0f)
            {
                _muzzleLightTimer = Mathf.Max(0f, _muzzleLightTimer - dt);
                if (_muzzleLightTimer <= 0f)
                {
                    MuzzleFlashLight.intensity = 0f;
                    MuzzleFlashLight.enabled = false;
                }
                else
                {
                    float frac = Mathf.Clamp01(_muzzleLightTimer / Mathf.Max(0.01f, _muzzleLightMaxDur));
                    MuzzleFlashLight.transform.position = _muzzleLightWorldPos;
                    MuzzleFlashLight.intensity = _muzzleLightPeakIntensity * Mathf.Pow(frac, 1.45f);
                }
            }

            // Spec 023: Never display crosshair reticle or floor aim-cone clutter
            if (_reticleVisual != null && _reticleVisual.gameObject.activeSelf)
            {
                _reticleVisual.gameObject.SetActive(false);
            }

            // Skater Tina momentum passive & Wave K pastel-teal skate-wheel speed trail ribbons!
            if (Stats.Character.id == CharacterId.SkaterTina)
            {
                if (moveInput.sqrMagnitude > 0.05f || IsSliding)
                    Stats.SkaterMomentumSpeed = Mathf.Min(10f, Stats.SkaterMomentumSpeed + dt * 1.5f);
                else
                    Stats.SkaterMomentumSpeed = Mathf.Max(0f, Stats.SkaterMomentumSpeed - dt * 3.0f);

                Vector3 flatV = new Vector3(Velocity.x, 0f, Velocity.z);
                float spd = flatV.magnitude;
                if (!IsMountedOnSegway && IsGrounded && (IsSliding || spd > 5.8f))
                {
                    _skateTrailTimer -= dt;
                    if (_skateTrailTimer <= 0f)
                    {
                        _skateTrailTimer = IsSliding ? 0.035f : 0.055f;
                        Vector3 fwdDir = spd > 0.2f ? (flatV / spd) : new Vector3(Mathf.Sin(FacingYaw * Mathf.Deg2Rad), 0f, Mathf.Cos(FacingYaw * Mathf.Deg2Rad));
                        Vector3 sideDir = new Vector3(fwdDir.z, 0f, -fwdDir.x);
                        Vector3 baseFoot = transform.position + Vector3.up * 0.14f - fwdDir * 0.24f;
                        OnSkateTrailStep?.Invoke(baseFoot - sideDir * 0.24f, baseFoot + sideDir * 0.24f, -fwdDir, IsSliding);
                    }
                }
            }

            // Slide trigger (LeftCtrl / LeftShift / Gamepad B) — disabled while mounted on a Segway!
            float segwayTargetPitch = 0f;
            float segwayTargetRoll = 0f;
            if (IsMountedOnSegway)
            {
                IsSliding = false;
                _slideTimer = 0f;

                // Real-World Segway Momentum & Wide-Arc Gyro Dynamics (Spec 024):
                // - Weighty accel (9.0 u/s^2) up to fast 2.0x straight-line top speed
                // - Smooth coasting (5.5 u/s^2) & active braking (14.0 u/s^2, reverse through zero)
                // - Speed-dependent turn-rate clamp (2.15 rad/s low speed -> 0.68 rad/s top speed = sweeping wide arcs!)
                // - Subtle lateral gyro inertia (lateralGrip) + visible accel/brake pitch & turn bank lean!
                float maxRideSpd = Mathf.Max(1f, Stats.EffectiveMoveSpeed * SegwaySpeedMult);
                float maxRevSpd = maxRideSpd * SegwayReverseSpeedMult;
                Vector3 prevFlatVel = new Vector3(Velocity.x, 0f, Velocity.z);

                Vector3 segFwd = new Vector3(Mathf.Sin(_segwayHeadingRad), 0f, Mathf.Cos(_segwayHeadingRad));
                Vector3 segRight = new Vector3(segFwd.z, 0f, -segFwd.x);
                float speedFrac = Mathf.Clamp01(Mathf.Abs(SegwayForwardSpeed) / maxRideSpd);
                float maxTurnRate = Mathf.Lerp(SegwayTurnRateLowSpeed, SegwayTurnRateHighSpeed, speedFrac * 0.35f + speedFrac * speedFrac * 0.65f);

                float accelRatio = 0f;
                SegwayTurnRateCurrent = 0f;

                if (moveInput.sqrMagnitude > 0.04f)
                {
                    float inputMag = Mathf.Clamp01(moveInput.magnitude);
                    Vector3 desiredDir = moveInput / Mathf.Max(0.0001f, inputMag);
                    float fwdDot = Vector3.Dot(desiredDir, segFwd);
                    float desiredHeadingRad = Mathf.Atan2(desiredDir.x, desiredDir.z);
                    float angDiffRad = Mathf.DeltaAngle(_segwayHeadingRad * Mathf.Rad2Deg, desiredHeadingRad * Mathf.Rad2Deg) * Mathf.Deg2Rad;

                    if (fwdDot < -0.55f && SegwayForwardSpeed > 0.45f)
                    {
                        // Active braking: smoothly decelerate through zero instead of instant 180 snap!
                        float nextSpd = Mathf.MoveTowards(SegwayForwardSpeed, 0f, SegwayBrakeDecel * dt);
                        accelRatio = -1.0f;
                        SegwayForwardSpeed = nextSpd;
                        // Gentle steering authority while braking hard
                        float maxStep = maxTurnRate * 0.55f * dt;
                        float step = Mathf.Clamp(angDiffRad, -maxStep, maxStep);
                        _segwayHeadingRad += step;
                        SegwayTurnRateCurrent = dt > 0.0001f ? (step / dt) : 0f;
                    }
                    else if (fwdDot < -0.55f && SegwayForwardSpeed <= 0.45f)
                    {
                        // Smooth reverse once near zero speed
                        float targetRev = -maxRevSpd * inputMag;
                        float prevSpd = SegwayForwardSpeed;
                        SegwayForwardSpeed = Mathf.MoveTowards(SegwayForwardSpeed, targetRev, SegwayAccel * 0.72f * dt);
                        accelRatio = Mathf.Clamp((SegwayForwardSpeed - prevSpd) / Mathf.Max(0.01f, SegwayAccel * dt), -0.85f, 0.85f);
                        float revDesiredRad = Mathf.Atan2(-desiredDir.x, -desiredDir.z);
                        float revDiff = Mathf.DeltaAngle(_segwayHeadingRad * Mathf.Rad2Deg, revDesiredRad * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        float maxStep = SegwayTurnRateLowSpeed * 0.75f * dt;
                        float step = Mathf.Clamp(revDiff, -maxStep, maxStep);
                        _segwayHeadingRad += step;
                        SegwayTurnRateCurrent = dt > 0.0001f ? (step / dt) : 0f;
                    }
                    else
                    {
                        // Forward throttle + wide-arc speed-clamped steering!
                        float maxStep = maxTurnRate * dt;
                        float step = Mathf.Clamp(angDiffRad, -maxStep, maxStep);
                        _segwayHeadingRad += step;
                        SegwayTurnRateCurrent = dt > 0.0001f ? (step / dt) : 0f;

                        // Slight speed scrub on sharp steering demand so braking before a tight store turn feels natural
                        float turnScrub = Mathf.Lerp(1.0f, 0.84f, Mathf.Clamp01(Mathf.Abs(angDiffRad) / 1.4f) * speedFrac);
                        float targetSpd = maxRideSpd * inputMag * turnScrub;
                        float rate = (targetSpd > SegwayForwardSpeed) ? SegwayAccel : SegwayCoastDecel;
                        if (SegwayForwardSpeed < 0f) rate = SegwayBrakeDecel;
                        float prevSpd = SegwayForwardSpeed;
                        SegwayForwardSpeed = Mathf.MoveTowards(SegwayForwardSpeed, targetSpd, rate * dt);
                        accelRatio = Mathf.Clamp((SegwayForwardSpeed - prevSpd) / Mathf.Max(0.01f, SegwayAccel * dt), -1f, 1f);
                    }
                }
                else
                {
                    // Realistic coasting deceleration when throttle released
                    float prevSpd = SegwayForwardSpeed;
                    SegwayForwardSpeed = Mathf.MoveTowards(SegwayForwardSpeed, 0f, SegwayCoastDecel * dt);
                    accelRatio = Mathf.Abs(prevSpd) > 0.25f ? -Mathf.Sign(prevSpd) * 0.35f : 0f;
                }

                // Wrap heading & recompute basis vectors
                SegwayTravelYaw = Mathf.DeltaAngle(0f, _segwayHeadingRad * Mathf.Rad2Deg);
                _segwayHeadingRad = SegwayTravelYaw * Mathf.Deg2Rad;
                segFwd = new Vector3(Mathf.Sin(_segwayHeadingRad), 0f, Mathf.Cos(_segwayHeadingRad));
                segRight = new Vector3(segFwd.z, 0f, -segFwd.x);

                // Subtle lateral gyro inertia when carving wide sweeping arcs at speed
                float prevLat = Vector3.Dot(prevFlatVel, segRight);
                _segwayLateralSpeed = prevLat * Mathf.Exp(-SegwayLateralGrip * dt);

                Velocity.x = segFwd.x * SegwayForwardSpeed + segRight.x * _segwayLateralSpeed;
                Velocity.z = segFwd.z * SegwayForwardSpeed + segRight.z * _segwayLateralSpeed;

                float postSpeedFrac = Mathf.Clamp01(Mathf.Abs(SegwayForwardSpeed) / maxRideSpd);
                float cruisePitch = (SegwayForwardSpeed / maxRideSpd) * (SegwayLeanMaxPitch * 0.45f);
                segwayTargetPitch = Mathf.Clamp(accelRatio * (SegwayLeanMaxPitch * 0.72f) + cruisePitch, -SegwayLeanMaxPitch, SegwayLeanMaxPitch);
                segwayTargetRoll = Mathf.Clamp(-SegwayTurnRateCurrent * (0.45f + 0.85f * postSpeedFrac) * 9.5f, -SegwayLeanMaxRoll, SegwayLeanMaxRoll);
            }
            else
            {
                bool slideHeld = ControlInput.SlideHeld;
                if (slideHeld && !IsSliding && moveInput.sqrMagnitude > 0.05f && _slideTimer <= 0f)
                {
                    IsSliding = true;
                    _slideTimer = 0.55f;
                    _slideDir = moveInput;
                    float burst = Stats.EffectiveMoveSpeed * 1.65f * Stats.SlideBoost;
                    Velocity.x = _slideDir.x * burst;
                    Velocity.z = _slideDir.z * burst;
                    OnSlideStarted?.Invoke(transform.position, _slideDir);
                }
                if (IsSliding)
                {
                    _slideTimer -= dt;
                    if (!slideHeld || _slideTimer <= 0f) IsSliding = false;
                }
                else
                {
                    if (_slideTimer > -0.35f) _slideTimer -= dt;
                    float spd = Stats.EffectiveMoveSpeed;
                    float accel = IsGrounded ? 18f : 8f;
                    Velocity.x = Mathf.Lerp(Velocity.x, moveInput.x * spd, Mathf.Clamp01(accel * dt));
                    Velocity.z = Mathf.Lerp(Velocity.z, moveInput.z * spd, Mathf.Clamp01(accel * dt));
                }
            }

            // Crisp, grounded Mild Hop (Space / Gamepad A — DISABLED while mounted on Segway!)
            if (!IsMountedOnSegway && ControlInput.HopDown)
            {
                if (IsGrounded || _jumpsUsed < Stats.ExtraJumps)
                {
                    float hopScale = Mathf.Sqrt(1f + Mathf.Clamp(Stats.JumpBoost, 0f, 0.45f));
                    Velocity.y = (IsGrounded ? 8.8f : 7.6f) * hopScale;
                    if (!IsGrounded) _jumpsUsed++;
                    IsGrounded = false;
                    _wasAirborne = true;
                    _airPeakY = Mathf.Max(_airPeakY, transform.position.y);
                    AudioSynth.Instance?.PlayJump();
                }
            }

            bool wasGroundedBeforeStep = IsGrounded;
            Velocity.y -= 28f * dt;

            Vector3 prevPos = transform.position;
            Vector3 pos = prevPos;
            pos.x += Velocity.x * dt;
            pos.z += Velocity.z * dt;
            float pRad = IsMountedOnSegway ? 0.62f : 0.55f;

            // Player sliding or Segway ramming smashes straight through Storefront Display Glass BEFORE wall resolve (Spec 022)!
            float preFlatSpeed = new Vector2(Velocity.x, Velocity.z).magnitude;
            if (Mall != null && pos.y < 3.0f &&
                ((IsSliding && preFlatSpeed > 3.5f) || (IsMountedOnSegway && preFlatSpeed >= 5.5f)))
            {
                Vector3 smashDir = new Vector3(Velocity.x, 0f, Velocity.z) / Mathf.Max(0.001f, preFlatSpeed);
                float smashRad = IsMountedOnSegway ? 1.25f : 1.15f;
                float smashDmg = IsMountedOnSegway ? 55f : 45f;
                if (Stats != null && Stats.Character != null && Stats.Character.id == CharacterId.BoomerBob)
                    smashDmg *= 1.50f;
                int smashed = Mall.DamageStorefrontWindowsInRadius(pos + smashDir * 0.55f, smashRad, smashDmg, Velocity);
                if (smashed > 0)
                {
                    ScreenShake = Mathf.Min(0.55f, ScreenShake + (IsMountedOnSegway ? 0.18f : 0.16f));
                }
            }

            Vector2 resolved = Mall.ResolvePlayerWallsXZ(pos.x, pos.z, pRad, pos.y, _lastValidInteriorXZ);
            pos.x = resolved.x;
            pos.z = resolved.y;

            // Segways cannot fall off 2F balcony ledges (grand staircase slopes & mid-landings remain completely smooth!)
            if (IsMountedOnSegway && prevPos.y >= 2.0f)
            {
                float testY = Mall.SampleFloorHeight(pos.x, pos.z, out Vector3 testNorm, prevPos.y);
                if (testNorm.y > 0.99f && testY < prevPos.y - 1.25f)
                {
                    // Try sliding along X or Z independently before blocking the drop-off
                    float tryXY = Mall.SampleFloorHeight(pos.x, prevPos.z, out Vector3 normX, prevPos.y);
                    float tryZY = Mall.SampleFloorHeight(prevPos.x, pos.z, out Vector3 normZ, prevPos.y);
                    bool xSafe = !(normX.y > 0.99f && tryXY < prevPos.y - 1.25f);
                    bool zSafe = !(normZ.y > 0.99f && tryZY < prevPos.y - 1.25f);
                    if (xSafe) { pos.z = prevPos.z; Velocity.z = 0f; }
                    else if (zSafe) { pos.x = prevPos.x; Velocity.x = 0f; }
                    else { pos.x = prevPos.x; pos.z = prevPos.z; Velocity.x = 0f; Velocity.z = 0f; }
                }
            }

            // Final airtight walkable interior clamp after any ledge adjustment
            Vector2 finalXZ = Mall.ClampPlayerToWalkableInterior(pos.x, pos.z, pRad, pos.y, _lastValidInteriorXZ);
            pos.x = finalXZ.x;
            pos.z = finalXZ.y;
            if (Mall.IsInsidePlayableMall(pos.x, pos.z, 0.25f, Mall.ControlRoomAccessOpen))
            {
                _lastValidInteriorXZ = finalXZ;
            }

            // Sync Segway momentum with wall-blocked displacement so hitting a wall scrubs momentum authentically
            if (IsMountedOnSegway && dt > 0.0005f)
            {
                Vector3 actualHorizVel = new Vector3((pos.x - prevPos.x) / dt, 0f, (pos.z - prevPos.z) / dt);
                Vector3 segFwdAfter = new Vector3(Mathf.Sin(_segwayHeadingRad), 0f, Mathf.Cos(_segwayHeadingRad));
                float projectedSpd = Vector3.Dot(actualHorizVel, segFwdAfter);
                if (Mathf.Abs(projectedSpd) < Mathf.Abs(SegwayForwardSpeed) * 0.72f)
                {
                    SegwayForwardSpeed = Mathf.Lerp(SegwayForwardSpeed, projectedSpd, 0.65f);
                    _segwayLateralSpeed *= 0.45f;
                }
            }

            float floorY = Mall.SampleFloorHeight(pos.x, pos.z, out Vector3 floorNormal, pos.y);
            pos.y += Velocity.y * dt;

            // Keep downhill staircase walking/sliding/riding smoothly glued to the ramp without triggering false airtime
            float snapTol = IsMountedOnSegway ? 0.95f : 0.50f;
            bool snapToEscalatorSlope = wasGroundedBeforeStep && Velocity.y <= 0f && floorNormal.y < 0.99f && pos.y > floorY && (pos.y - floorY) <= snapTol;
            if (pos.y <= floorY || snapToEscalatorSlope)
            {
                if (_wasAirborne && !snapToEscalatorSlope && !IsMountedOnSegway)
                {
                    float drop = _airPeakY - floorY;
                    float minDrop = Mall != null && Mall.ScaleConfig != null ? Mall.ScaleConfig.fallDamageMinDrop : 3.2f;
                    float capDmg = Mall != null && Mall.ScaleConfig != null ? Mall.ScaleConfig.fallDamageCap : 30f;
                    if (drop >= minDrop)
                    {
                        float resist = Mathf.Clamp(Stats.FallDamageResist, 0f, 0.75f);
                        float rawFall = Mathf.Min(capDmg, 12f + (drop - minDrop) * 2.6f);
                        float fallDmg = Mathf.Max(6f, rawFall * (1f - resist));
                        Stats.CurrentHp = Mathf.Max(0f, Stats.CurrentHp - fallDmg);
                        AudioSynth.Instance?.PlayLandThud();
                        ScreenShake = Mathf.Min(0.55f, ScreenShake + 0.35f);
                        LastFallDamageText = $"-{Mathf.CeilToInt(fallDmg)} FALL DAMAGE!";
                        LastFallDamageTimer = 1.65f;
                    }
                }

                pos.y = floorY;
                Velocity.y = 0f;
                IsGrounded = true;
                _jumpsUsed = 0;
                _wasAirborne = false;
                _airPeakY = floorY;

                if (IsSliding && floorNormal.y < 0.99f)
                {
                    Vector3 downhill = new Vector3(floorNormal.x, 0f, floorNormal.z).normalized;
                    Velocity.x += downhill.x * 28f * dt;
                    Velocity.z += downhill.z * 28f * dt;
                }
            }
            else
            {
                if (!_wasAirborne)
                {
                    _wasAirborne = true;
                    _airPeakY = pos.y;
                }
                else if (pos.y > _airPeakY)
                {
                    _airPeakY = pos.y;
                }
                IsGrounded = false;
            }
            transform.position = pos;

            // Push & bowl through Food Court physics tables, chairs & trash cans while walking/sliding!
            if (!IsMountedOnSegway && Mall != null && Mall.PhysicsProps.Count > 0)
            {
                Mall.ApplyPhysicsPropPushFromMover(
                    pos,
                    Velocity,
                    IsSliding ? 0.82f : 0.65f,
                    IsSliding ? 1.55f : 0.85f,
                    IsSliding ? 1.35f : 0.45f,
                    playAudio: true);
            }

            // Smoothly damp Segway gyro pitch & turn bank lean
            Vector3 flatVel = new Vector3(Velocity.x, 0f, Velocity.z);
            float flatSpeed = flatVel.magnitude;
            if (IsMountedOnSegway)
            {
                SegwayLeanPitch = Mathf.Lerp(SegwayLeanPitch, segwayTargetPitch, Mathf.Clamp01(9.0f * dt));
                SegwayLeanRoll = Mathf.Lerp(SegwayLeanRoll, segwayTargetRoll, Mathf.Clamp01(9.0f * dt));
            }
            else
            {
                SegwayLeanPitch = Mathf.Lerp(SegwayLeanPitch, 0f, Mathf.Clamp01(10f * dt));
                SegwayLeanRoll = Mathf.Lerp(SegwayLeanRoll, 0f, Mathf.Clamp01(10f * dt));
            }

            // Face active aim/target direction (weapons work identically while riding a Segway!)
            Vector3 bodyFace = VisualFacingDirection.sqrMagnitude > 0.01f ? VisualFacingDirection : AimDirection;
            bodyFace.y = 0f;
            if (bodyFace.sqrMagnitude > 0.01f)
            {
                Quaternion aimRot = Quaternion.LookRotation(bodyFace.normalized, Vector3.up);
                if (IsMountedOnSegway)
                {
                    Quaternion lean = Quaternion.Euler(SegwayLeanPitch * 0.55f, 0f, SegwayLeanRoll * 0.55f);
                    _visualRoot.rotation = Quaternion.Slerp(_visualRoot.rotation, aimRot * lean, Mathf.Clamp01(18f * dt));
                }
                else
                {
                    _visualRoot.rotation = Quaternion.Slerp(_visualRoot.rotation, aimRot, Mathf.Clamp01(20f * dt));
                }
            }

            // Live Articulated Multi-Part Animations (Idle breathing, Run stride, Hop tuck, Knee-Slide, Segway gyro lean, Hit stagger!)
            UpdateArticulatedSurvivorAnimation(dt, flatSpeed);

            // Subtle per-arm yaw toward independent auto targets + recoil kickback & muzzle pitch jolt
            Vector3 visualFwd = _visualRoot != null ? _visualRoot.forward : Vector3.forward;
            visualFwd.y = 0f;
            if (visualFwd.sqrMagnitude < 0.001f) visualFwd = Vector3.forward;
            visualFwd.Normalize();
            float baseYaw = Mathf.Atan2(visualFwd.x, visualFwd.z) * Mathf.Rad2Deg;
            float runFrac = (!IsMountedOnSegway && IsGrounded && !IsSliding) ? Mathf.Clamp01(flatSpeed / Mathf.Max(1f, Stats.EffectiveMoveSpeed)) : 0f;
            float idleArmSwing = Mathf.Sin(_animStridePhase) * 32f * runFrac;

            for (int a = 0; a < ArmCount; a++)
            {
                var pivot = _armPivots[a];
                if (pivot == null) continue;

                // Wave J (Spec 035): Per-hand recoilTimer (0..1) spring-damped recovery + Brass Knuckles jab/uppercut arc!
                float recoilSpring = 0f;
                if (_armRecoilTimer[a] > 0f)
                {
                    float dur = Mathf.Max(0.06f, _armRecoilDuration[a]);
                    _armRecoilTimer[a] = Mathf.Max(0f, _armRecoilTimer[a] - dt / dur);
                    float u = _armRecoilTimer[a]; // 1 -> 0
                    recoilSpring = _armIsMeleePunch[a]
                        ? Mathf.Sin(u * Mathf.PI) // Snappy forward lunge out & whip back
                        : (u * u * (1f + 0.14f * Mathf.Sin((1f - u) * Mathf.PI * 2f)));
                }
                else
                {
                    _armRecoilOffsets[a] = 0f;
                    _armRecoilPitch[a] = 0f;
                    _armRecoilYaw[a] = 0f;
                    _armIsMeleePunch[a] = false;
                }

                float activeZOffset = _armRecoilOffsets[a] * recoilSpring;
                float activePitch = _armRecoilPitch[a] * recoilSpring;
                float activeYaw = _armRecoilYaw[a] * recoilSpring;
                float activeYLift = (_armIsMeleePunch[a] && _armPunchComboStep[a] == 2) ? (0.28f * recoilSpring) : 0f;

                // Live weapon accent animation (Flame Thrower pilot flame flicker, Dragon's Breath embers, Horde Hoover suction pulse)
                if (_armLiveAccents[a] != null)
                {
                    float flick = 0.88f + 0.22f * Mathf.Sin(Time.time * 24f + a * 2.1f) + 0.10f * Mathf.Cos(Time.time * 39f + a);
                    _armLiveAccents[a].localScale = new Vector3(flick, flick, flick);
                }

                bool isFreeEmptyLeftArm = (a == ArmLeftMain && Stats != null && Stats.Weapons.Count <= 1);
                Quaternion desiredLocal;
                if (isFreeEmptyLeftArm && !(_armIsMeleePunch[a] && _armRecoilTimer[a] > 0.01f))
                {
                    float swingX = IsSliding ? -34f : (!IsGrounded ? -24f : (IsMountedOnSegway ? -16f : idleArmSwing));
                    desiredLocal = Quaternion.Euler(swingX, 0f, 6f);
                }
                else
                {
                    float relYaw = 0f;
                    if (_armAimOverrides[a].HasValue)
                    {
                        Vector3 d = _armAimOverrides[a].Value;
                        d.y = 0f;
                        if (d.sqrMagnitude > 0.001f)
                        {
                            float armYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                            relYaw = Mathf.Clamp(Mathf.DeltaAngle(baseYaw, armYaw), -75f, 75f);
                        }
                    }
                    float bobPitch = Mathf.Sin(_animStridePhase * 2f + a * 0.8f) * 3.5f * runFrac;
                    float swayRoll = Mathf.Sin(_animIdlePhase * 1.9f + a) * 2.2f;
                    float punchPitch = isFreeEmptyLeftArm ? (-76f * recoilSpring - activePitch) : (-activePitch + bobPitch);
                    desiredLocal = Quaternion.Euler(punchPitch, relYaw + activeYaw, swayRoll);
                }

                pivot.localRotation = Quaternion.Slerp(pivot.localRotation, desiredLocal, Mathf.Clamp01(28f * dt));
                Vector3 basePos = _armBaseLocalPos[a];
                pivot.localPosition = new Vector3(basePos.x, basePos.y + activeYLift, basePos.z - activeZOffset);
            }

            if (IsMountedOnSegway)
            {
                float humBuzz = flatSpeed > 0.5f ? Mathf.Sin(Time.time * 28f) * 0.012f : 0f;
                _visualRoot.localPosition = new Vector3(0f, SegwayPlatformOffset + humBuzz, 0f);
                _visualRoot.localScale = Vector3.one;
            }
            else
            {
                float strideBounce = IsGrounded && !IsSliding && flatSpeed > 0.5f
                    ? Mathf.Abs(Mathf.Sin(_animStridePhase)) * 0.14f * runFrac
                    : 0f;
                _visualRoot.localPosition = new Vector3(0f, strideBounce, 0f);
                _visualRoot.localScale = Vector3.one;
            }

            // Clean 3rd-Person Mouse-Steer Camera (Spec 023): rock-steady below Floor2Y = 14.5 with zero height pumping!
            UpdateDynamicCamera(dt, flatSpeed);
        }

        private void UpdateArticulatedSurvivorAnimation(float dt, float flatSpeed)
        {
            if (_rig == null) return;
            _animIdlePhase += dt * 2.8f;
            if (_hitStaggerTimer > 0f) _hitStaggerTimer = Mathf.Max(0f, _hitStaggerTimer - dt);

            float maxWalk = Stats != null ? Mathf.Max(1f, Stats.EffectiveMoveSpeed) : 10.5f;
            float speedFrac = Mathf.Clamp01(flatSpeed / maxWalk);
            if (!IsMountedOnSegway && IsGrounded && !IsSliding && flatSpeed > 0.45f)
            {
                _animStridePhase += dt * (7.5f + speedFrac * 6.5f);
            }

            float breath = Mathf.Sin(_animIdlePhase);
            float staggerAmt = _hitStaggerTimer > 0f ? Mathf.Sin((_hitStaggerTimer / 0.22f) * Mathf.PI) : 0f;
            float totalRecoil = (_armRecoilOffsets[0] + _armRecoilOffsets[1]) * 0.5f;

            Vector3 pelvisPos = new Vector3(0f, 0.60f, 0f);
            Quaternion pelvisRot = Quaternion.identity;
            Quaternion torsoRot = Quaternion.identity;
            Vector3 torsoScale = Vector3.one;
            Quaternion headRot = Quaternion.identity;
            Quaternion legLRot = Quaternion.identity;
            Quaternion legRRot = Quaternion.identity;
            Quaternion shinLRot = Quaternion.identity;
            Quaternion shinRRot = Quaternion.identity;
            Quaternion bootLRot = Quaternion.identity;
            Quaternion bootRRot = Quaternion.identity;

            if (IsDowned)
            {
                // Kneeling downed pose awaiting revive!
                pelvisPos = new Vector3(0f, 0.30f + breath * 0.012f, 0f);
                pelvisRot = Quaternion.Euler(14f, 0f, 0f);
                torsoRot = Quaternion.Euler(30f + breath * 2.5f, 0f, 0f);
                headRot = Quaternion.Euler(22f, Mathf.Sin(_animIdlePhase * 0.5f) * 8f, 0f);
                legLRot = Quaternion.Euler(-54f, -10f, -6f);
                legRRot = Quaternion.Euler(-38f, 10f, 6f);
                shinLRot = Quaternion.Euler(96f, 0f, 0f);
                shinRRot = Quaternion.Euler(74f, 0f, 0f);
                bootLRot = Quaternion.Euler(-16f, 0f, 0f);
                bootRRot = Quaternion.Euler(-12f, 0f, 0f);
            }
            else if (IsMountedOnSegway)
            {
                // Planted wide-foot gyro stance leaning into acceleration, braking, and sweeping arcs!
                pelvisPos = new Vector3(0f, 0.58f + breath * 0.012f, 0f);
                legLRot = Quaternion.Euler(-12f, 0f, -5f);
                legRRot = Quaternion.Euler(-12f, 0f, 5f);
                shinLRot = Quaternion.Euler(14f, 0f, 0f);
                shinRRot = Quaternion.Euler(14f, 0f, 0f);
                bootLRot = Quaternion.Euler(-2f, 0f, 0f);
                bootRRot = Quaternion.Euler(-2f, 0f, 0f);
                torsoRot = Quaternion.Euler(SegwayLeanPitch * 0.72f - staggerAmt * 14f, 0f, SegwayLeanRoll * 0.68f);
                torsoScale = new Vector3(1f + breath * 0.018f, 1f + breath * 0.015f, 1f);
                headRot = Quaternion.Euler(-SegwayLeanPitch * 0.35f, Mathf.Sin(_animIdlePhase * 0.45f) * 5f, -SegwayLeanRoll * 0.32f);
            }
            else if (IsSliding)
            {
                // Dramatic low knee-slide pose!
                pelvisPos = new Vector3(0f, 0.28f, -0.05f);
                pelvisRot = Quaternion.Euler(-14f, 0f, 0f);
                torsoRot = Quaternion.Euler(-22f - staggerAmt * 10f, 0f, 6f);
                legLRot = Quaternion.Euler(-62f, -8f, -6f);
                legRRot = Quaternion.Euler(36f, 8f, 8f);
                shinLRot = Quaternion.Euler(24f, 0f, 0f);
                shinRRot = Quaternion.Euler(46f, 0f, 0f);
                bootLRot = Quaternion.Euler(18f, 0f, 0f);
                bootRRot = Quaternion.Euler(-18f, 0f, 0f);
                headRot = Quaternion.Euler(30f, 0f, -6f);
            }
            else if (!IsGrounded)
            {
                // Energetic hop with tucked two-segment knees & subtle forward lean
                pelvisPos = new Vector3(0f, 0.64f, 0f);
                torsoRot = Quaternion.Euler(12f - staggerAmt * 12f, 0f, 0f);
                legLRot = Quaternion.Euler(-48f, 0f, -4f);
                legRRot = Quaternion.Euler(-28f, 0f, 4f);
                shinLRot = Quaternion.Euler(48f, 0f, 0f);
                shinRRot = Quaternion.Euler(34f, 0f, 0f);
                bootLRot = Quaternion.Euler(12f, 0f, 0f);
                bootRRot = Quaternion.Euler(10f, 0f, 0f);
                headRot = Quaternion.Euler(-8f, 0f, 0f);
            }
            else if (speedFrac > 0.08f)
            {
                // Energetic Zombieville 3D x Minigore run stride + two-segment knee bend + hip counter-twist!
                float s = Mathf.Sin(_animStridePhase);
                float c = Mathf.Cos(_animStridePhase);
                float legSwing = 42f * speedFrac;
                legLRot = Quaternion.Euler(s * legSwing, 0f, -3f);
                legRRot = Quaternion.Euler(-s * legSwing, 0f, 3f);
                shinLRot = Quaternion.Euler(Mathf.Max(0f, -c) * 44f * speedFrac + 6f * speedFrac, 0f, 0f);
                shinRRot = Quaternion.Euler(Mathf.Max(0f, c) * 44f * speedFrac + 6f * speedFrac, 0f, 0f);
                bootLRot = Quaternion.Euler(Mathf.Max(0f, c) * 16f * speedFrac, 0f, 0f);
                bootRRot = Quaternion.Euler(Mathf.Max(0f, -c) * 16f * speedFrac, 0f, 0f);

                pelvisPos = new Vector3(0f, 0.59f + Mathf.Abs(c) * 0.045f * speedFrac, 0f);
                pelvisRot = Quaternion.Euler(0f, s * 8f * speedFrac, -s * 4.5f * speedFrac);
                torsoRot = Quaternion.Euler(
                    11f * speedFrac - totalRecoil * 24f - staggerAmt * 18f,
                    -s * 10f * speedFrac,
                    s * 4.5f * speedFrac);
                torsoScale = new Vector3(1f + breath * 0.015f, 1f + Mathf.Abs(s) * 0.03f * speedFrac, 1f);
                headRot = Quaternion.Euler(-7f * speedFrac + Mathf.Abs(s) * 4f * speedFrac, s * 4f * speedFrac, -s * 3.5f * speedFrac);
            }
            else
            {
                // Live idle breathing bob + gentle head look + weapon readiness sway!
                pelvisPos = new Vector3(0f, 0.60f + breath * 0.018f, 0f);
                torsoRot = Quaternion.Euler(
                    breath * 2.2f - totalRecoil * 28f - staggerAmt * 18f,
                    Mathf.Sin(_animIdlePhase * 0.55f) * 3.5f,
                    Mathf.Sin(_animIdlePhase * 0.7f) * 1.8f);
                torsoScale = new Vector3(1f + breath * 0.024f, 1f + breath * 0.022f, 1f + breath * 0.020f);
                headRot = Quaternion.Euler(
                    -breath * 2.0f + staggerAmt * 12f,
                    Mathf.Sin(_animIdlePhase * 0.42f) * 7.5f,
                    Mathf.Sin(_animIdlePhase * 0.63f) * 3.2f);
                legLRot = Quaternion.Euler(-4f, -4f, -2f);
                legRRot = Quaternion.Euler(-4f, 4f, 2f);
                shinLRot = Quaternion.Euler(6f, 0f, 0f);
                shinRRot = Quaternion.Euler(6f, 0f, 0f);
            }

            float k = Mathf.Clamp01(18f * dt);
            if (_rig.PelvisPivot != null)
            {
                _rig.PelvisPivot.localPosition = Vector3.Lerp(_rig.PelvisPivot.localPosition, pelvisPos, k);
                _rig.PelvisPivot.localRotation = Quaternion.Slerp(_rig.PelvisPivot.localRotation, pelvisRot, k);
            }
            if (_rig.TorsoPivot != null)
            {
                _rig.TorsoPivot.localRotation = Quaternion.Slerp(_rig.TorsoPivot.localRotation, torsoRot, k);
                _rig.TorsoPivot.localScale = Vector3.Lerp(_rig.TorsoPivot.localScale, torsoScale, k);
            }
            if (_rig.HeadPivot != null)
            {
                _rig.HeadPivot.localRotation = Quaternion.Slerp(_rig.HeadPivot.localRotation, headRot, k);
            }
            if (_rig.LeftLegPivot != null)
                _rig.LeftLegPivot.localRotation = Quaternion.Slerp(_rig.LeftLegPivot.localRotation, legLRot, k);
            if (_rig.RightLegPivot != null)
                _rig.RightLegPivot.localRotation = Quaternion.Slerp(_rig.RightLegPivot.localRotation, legRRot, k);
            if (_rig.LeftShinPivot != null)
                _rig.LeftShinPivot.localRotation = Quaternion.Slerp(_rig.LeftShinPivot.localRotation, shinLRot, k);
            if (_rig.RightShinPivot != null)
                _rig.RightShinPivot.localRotation = Quaternion.Slerp(_rig.RightShinPivot.localRotation, shinRRot, k);
            if (_rig.LeftBootPivot != null)
                _rig.LeftBootPivot.localRotation = Quaternion.Slerp(_rig.LeftBootPivot.localRotation, bootLRot, k);
            if (_rig.RightBootPivot != null)
                _rig.RightBootPivot.localRotation = Quaternion.Slerp(_rig.RightBootPivot.localRotation, bootRRot, k);
        }

        private void UpdateDynamicCamera(float dt, float flatSpeed)
        {
            if (_cam == null || Mall == null) return;
            var cfg = CameraCfg ?? new CameraConfig();
            Vector3 p1Pos = transform.position;
            bool coopActive = CoopPartner != null && CoopPartner.IsActive;
            Vector3 pos = p1Pos;
            float coopSepDist = 0f;
            if (coopActive)
            {
                Vector3 p2Pos = CoopPartner.transform.position;
                coopSepDist = Vector2.Distance(new Vector2(p1Pos.x, p1Pos.z), new Vector2(p2Pos.x, p2Pos.z));
                // Frame midpoint between P1 & P2 (gentle 55/45 bias toward living ally if one is downed!)
                float p2Weight = 0.5f;
                if (IsDowned && !CoopPartner.IsDowned) p2Weight = 0.58f;
                else if (!IsDowned && CoopPartner.IsDowned) p2Weight = 0.42f;
                pos = Vector3.Lerp(p1Pos, p2Pos, p2Weight);
            }

            float floor2Y = Mall.Floor2Y;
            float roofLimitY = (Mall.ScaleConfig != null ? Mall.ScaleConfig.roofHeight : 28.0f) - 1.5f;

            bool onFloor2 = pos.y >= floor2Y - cfg.floor2PlayerThresholdOffset;
            float maxUnder2FY = floor2Y - cfg.under2FMaxHeightOffset;

            float minPitch = cfg.pitchMinDeg > 5f ? cfg.pitchMinDeg : 20f;
            float maxPitch = cfg.pitchMaxDeg > minPitch ? cfg.pitchMaxDeg : 42f;
            float targetPitch = Mathf.Clamp(_userPitchDeg, minPitch, maxPitch);
            float distScale = Mathf.Clamp(CameraDistanceMult, 0.75f, 1.35f);
            float targetDist = cfg.atriumDist * distScale;

            // Dynamic Shared Co-op Camera pullback (+0..+9f as P1 & P2 separate, strictly capped below Floor2Y on Floor 1!)
            if (coopActive)
            {
                float coopPullback = Mathf.Clamp((coopSepDist - 4.0f) * 0.55f, 0f, 9.0f);
                targetDist += coopPullback;
            }

            // Compute gentle pitch-modulated height while keeping Floor 1 strictly rock-steady below Floor2Y = 14.5!
            float pitchOffsetY = Mathf.Sin(targetPitch * Mathf.Deg2Rad) * targetDist * 0.52f + 1.95f;
            float steadyFloor1Y = Mathf.Min(Mathf.Lerp(cfg.atriumTargetY, pitchOffsetY, 0.45f), maxUnder2FY);
            float targetCamY = onFloor2
                ? Mathf.Min(floor2Y + Mathf.Lerp(cfg.floor2HeightAboveDeck, pitchOffsetY, 0.45f), roofLimitY)
                : steadyFloor1Y;

            // Smoothly elevate ONLY while climbing an escalator from Floor 1 toward Floor 2
            if (!onFloor2 && pos.y > 1.8f)
            {
                float climbSpan = Mathf.Max(0.5f, (floor2Y - cfg.floor2PlayerThresholdOffset) - 1.8f);
                float climbT = Mathf.Clamp01((pos.y - 1.8f) / climbSpan);
                targetDist = Mathf.Lerp(targetDist, cfg.floor2Dist + (coopActive ? Mathf.Clamp((coopSepDist - 4.0f) * 0.55f, 0f, 9.0f) : 0f), climbT);
                targetCamY = Mathf.Lerp(steadyFloor1Y, Mathf.Min(floor2Y + cfg.floor2HeightAboveDeck, roofLimitY), climbT);
            }

            // Gentle speed zoom-out while riding a Mall Cop Segway
            if (IsMountedOnSegway)
            {
                float speedFrac = Mathf.Clamp01(flatSpeed / 7.5f + 0.35f);
                targetDist += cfg.segwayZoomOutDist * speedFrac;
            }

            // Clean forward look-ahead (~2.0u) straight down the mall corridor along player facing!
            Vector3 lookFwd = FacingDirection;
            lookFwd.y = 0f;
            if (lookFwd.sqrMagnitude < 0.001f) lookFwd = Vector3.forward;
            else lookFwd.Normalize();
            float aimMax = Mathf.Clamp(cfg.aimLookAheadMax, 0f, 4.0f);
            Vector3 desiredAimLook = lookFwd * (coopActive ? aimMax * 0.55f : aimMax);

            float safeDt = Mathf.Max(0.001f, dt);
            float aimAlpha = 1f - Mathf.Exp(-Mathf.Max(0.5f, cfg.aimLookDamp) * safeDt);
            float pitchAlpha = 1f - Mathf.Exp(-cfg.pitchSmoothRate * safeDt);
            float distAlpha = 1f - Mathf.Exp(-cfg.distSmoothRate * safeDt);
            float heightAlpha = 1f - Mathf.Exp(-cfg.heightSmoothRate * safeDt);
            float posAlpha = 1f - Mathf.Exp(-cfg.posSmoothRate * safeDt);

            if (!_camInitialized)
            {
                _camAimLookAhead = desiredAimLook;
                _camLeadOffset = desiredAimLook;
                _camCurrentPitch = targetPitch;
                _camCurrentDist = targetDist;
                _camCurrentHeight = targetCamY;
            }
            else
            {
                _camAimLookAhead = Vector3.Lerp(_camAimLookAhead, desiredAimLook, aimAlpha);
                _camLeadOffset = _camAimLookAhead;
                _camCurrentPitch = Mathf.Lerp(_camCurrentPitch, targetPitch, pitchAlpha);
                _camCurrentDist = Mathf.Lerp(_camCurrentDist, targetDist, distAlpha);
                _camCurrentHeight = Mathf.Lerp(_camCurrentHeight, targetCamY, heightAlpha);
            }
            CameraPitch = _camCurrentPitch;

            Vector3 lookTarget = pos + Vector3.up * 1.15f + _camAimLookAhead;
            Vector3 backDir = Quaternion.Euler(0f, CameraYaw, 0f) * Vector3.back;
            float pitchRad = _camCurrentPitch * Mathf.Deg2Rad;
            float horizDist = _camCurrentDist * Mathf.Cos(pitchRad);

            float desiredX = lookTarget.x + backDir.x * horizDist;
            float desiredZ = lookTarget.z + backDir.z * horizDist;

            bool camUnderOverhang = !onFloor2 && pos.y < 2.2f && Mall.IsUnderSecondFloorOverhang(desiredX, desiredZ);
            CameraUnderFloor2 = camUnderOverhang;

            float desiredY = _camCurrentHeight;
            if (!onFloor2 && pos.y < 2.2f)
            {
                desiredY = Mathf.Min(desiredY, maxUnder2FY);
            }
            else if (onFloor2)
            {
                desiredY = Mathf.Min(desiredY, roofLimitY);
            }
            desiredY = Mathf.Max(pos.y + 2.2f, desiredY);

            Vector3 desiredCam = new Vector3(desiredX, desiredY, desiredZ);

            // Wall / pillar collision pullback so camera never clips behind walls
            Vector3 rayOrigin = pos + Vector3.up * 1.25f;
            float pullbackT = Mall.RaycastCameraWallPullback(rayOrigin, desiredCam, cfg.wallPullbackMargin, cfg.minPullbackDist);
            desiredCam = Vector3.Lerp(rayOrigin, desiredCam, pullbackT);
            if (!onFloor2 && pos.y < 2.2f)
            {
                desiredCam.y = Mathf.Min(desiredCam.y, maxUnder2FY);
            }

            if (!_camInitialized)
            {
                _camBasePos = desiredCam;
                _camInitialized = true;
            }
            else
            {
                _camBasePos = Vector3.Lerp(_camBasePos, desiredCam, posAlpha);
                if (!onFloor2 && pos.y < 2.2f)
                {
                    _camBasePos.y = Mathf.Min(_camBasePos.y, maxUnder2FY);
                }
            }

            // Comfortable capped screen shake scaled by Steam Accessibility ShakeScale (0% = completely rock-steady!)
            if (ScreenShake > 1.1f) ScreenShake = 1.1f;
            if (ScreenShake > 0f) ScreenShake = Mathf.Max(0f, ScreenShake - safeDt * 3.4f);
            float shakeMult = Mathf.Clamp01(ShakeScale);
            Vector3 shakeOffset = shakeMult > 0.001f
                ? UnityEngine.Random.insideUnitSphere * (ScreenShake * 0.22f * shakeMult)
                : Vector3.zero;
            Vector3 finalCamPos = _camBasePos + shakeOffset;
            if (!onFloor2 && pos.y < 2.2f)
            {
                finalCamPos.y = Mathf.Min(finalCamPos.y, maxUnder2FY);
            }

            _cam.transform.position = finalCamPos;
            _cam.transform.LookAt(lookTarget);

            CurrentCameraPos = finalCamPos;
            CurrentCameraDist = Vector3.Distance(finalCamPos, lookTarget);

            // Explicit zero-occlusion check: hide escalators, 2F deck/railings, and occluding store walls/signs on Floor 1
            _occludedStoreIdsBuf.Clear();
            Mall.UpdateSightlineOcclusion(
                finalCamPos, pos, !onFloor2, safeDt,
                out int occEsc, out int occDeck, out int occStores, _occludedStoreIdsBuf);
            OccludedEscalatorCount = occEsc;
            OccludedDeckPieceCount = occDeck;
            OccludedStoreCount = occStores;
            OccludedStoreIds = _occludedStoreIdsBuf.Count > 0 ? _occludedStoreIdsBuf.ToArray() : System.Array.Empty<string>();
        }

        public bool TryTakeDamage(float rawDamage, Vector3 knockDir, out float thornsReflect)
        {
            thornsReflect = 0f;
            if (IsDowned || InvulnTimer > 0f) return false;

            float reduced = rawDamage * (1f - Mathf.Clamp(Stats.Armor, 0f, 0.75f));
            if (Stats.MaxShield > 0f)
            {
                Stats.ShieldDelayTimer = Stats.ShieldRechargeDelay;
                if (Stats.CurrentShield > 0f)
                {
                    float absorbed = Mathf.Min(Stats.CurrentShield, reduced);
                    Stats.CurrentShield -= absorbed;
                    reduced -= absorbed;
                }
            }

            if (reduced > 0f)
            {
                Stats.CurrentHp = Mathf.Max(0f, Stats.CurrentHp - reduced);
            }
            InvulnTimer = 0.42f;
            _hitStaggerTimer = 0.22f;
            ScreenShake = Mathf.Min(0.55f, ScreenShake + (reduced > 0f ? 0.36f : 0.18f));
            Velocity += knockDir.normalized * 6.5f;
            AudioSynth.Instance?.PlayHurt();

            if (Stats.Character.id == CharacterId.SkaterTina) Stats.SkaterMomentumSpeed *= 0.5f;
            thornsReflect = Stats.Thorns;
            return true;
        }

        /// <summary>
        /// Continuous/tick floor hazard damage (e.g. Spec 031 Sizzling Fryer Grease Pool: 6 dmg/s).
        /// Respects Downed state, Armor, and NanoTech shield without granting combat i-frame immunity.
        /// </summary>
        public bool ApplyHazardDamage(float rawDamage)
        {
            if (IsDowned || Stats == null || rawDamage <= 0f) return false;

            float reduced = rawDamage * (1f - Mathf.Clamp(Stats.Armor, 0f, 0.75f));
            if (Stats.MaxShield > 0f)
            {
                Stats.ShieldDelayTimer = Stats.ShieldRechargeDelay;
                if (Stats.CurrentShield > 0f)
                {
                    float absorbed = Mathf.Min(Stats.CurrentShield, reduced);
                    Stats.CurrentShield -= absorbed;
                    reduced -= absorbed;
                }
            }
            if (reduced > 0f)
            {
                Stats.CurrentHp = Mathf.Max(0f, Stats.CurrentHp - reduced);
            }
            return true;
        }

        /// <summary>
        /// Wave K (Spec 036): Propane tank close-range self-nudge (< 3.2u).
        /// Strictly capped at <= 10f damage and never unfairly one-shots (floors HP at 1f if alive).
        /// </summary>
        public bool ApplyPropaneSelfNudge(Vector3 blastCenter, float maxNudgeDmg = MallGenerator.PropanePlayerSelfNudgeMaxDamage)
        {
            if (IsDowned || Stats == null) return false;
            Vector3 delta = transform.position - blastCenter;
            if (Mathf.Abs(delta.y) > 2.6f) return false;
            delta.y = 0f;
            float dist = delta.magnitude;
            if (dist >= MallGenerator.PropanePlayerSelfNudgeRadius) return false;

            float falloff = 1f - Mathf.Clamp01(dist / MallGenerator.PropanePlayerSelfNudgeRadius);
            float dmg = Mathf.Clamp(Mathf.Round(maxNudgeDmg * Mathf.Lerp(0.45f, 1.0f, falloff)), 1f, MallGenerator.PropanePlayerSelfNudgeMaxDamage);
            if (Stats.CurrentShield > 0f)
            {
                float absorbed = Mathf.Min(Stats.CurrentShield, dmg);
                Stats.CurrentShield -= absorbed;
                dmg -= absorbed;
            }
            if (dmg > 0f && Stats.CurrentHp > 1f)
            {
                Stats.CurrentHp = Mathf.Max(1f, Stats.CurrentHp - dmg);
            }
            Vector3 pushDir = dist > 0.05f ? (delta / dist) : Vector3.back;
            Velocity += pushDir * 8.5f;
            _hitStaggerTimer = Mathf.Max(_hitStaggerTimer, 0.16f);
            return true;
        }
    }
}
