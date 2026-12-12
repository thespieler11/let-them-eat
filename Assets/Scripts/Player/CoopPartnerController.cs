using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;

namespace LetThemEat.Player
{
    /// <summary>
    /// Local 2-Player Couch Co-op P2 Support Partner Controller (Spec 030):
    /// - Strict SUPPORT role: moves, hops, slides, smashes glass, opens chests (draft strictly for P1!),
    ///   collects shared XP coins, heals independently at finite Food Courts, and fires live copies of the
    ///   team's shared 2W/4I loadout (including HackJobs, Trikimbo 3rd arm & Guns Goro 4 arms) via 180-deg auto-fire.
    /// - Sculpted organic chunky Zombieville 3D x Minigore partner rig with glowing cyan P2 ground ring.
    /// - Independent HP, shield, position, downed kneeling state, airtight interior containment, and 26u soft leash!
    /// </summary>
    public class CoopPartnerController : MonoBehaviour
    {
        public const float MaxCoopLeashDist = 26.0f;
        private const float HardSnapLeashDist = 42.0f;
        private const int ArmCount = 5;

        public RunStats Stats { get; private set; }
        public MallGenerator Mall { get; private set; }
        public PlayerController HostPlayer { get; private set; }

        public bool IsActive { get; private set; }
        public bool IsDowned { get; private set; }
        public bool HighContrastTelegraphs = false;
        public float MaxHp => Stats != null ? Stats.MaxHp : 120f;
        public float CurrentHp { get; set; } = 120f;
        public float CurrentShield { get; set; }
        public float ShieldDelayTimer { get; set; }
        public float InvulnTimer { get; private set; }

        public Vector3 Velocity;
        public Vector3 FacingDirection { get; private set; } = Vector3.forward;
        public Vector3 AimDirection { get; private set; } = Vector3.forward;
        public Vector3 VisualFacingDirection { get; set; } = Vector3.forward;
        public float FacingYaw { get; private set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsSliding { get; private set; }
        public bool IsManualTriggerHeld { get; private set; }
        public bool IsFiring { get; private set; }

        private Transform _visualRoot;
        private Transform _armsRoot;
        private PlayerController.SurvivorRigRefs _rig;
        private GameObject _groundRingRoot;
        private MeshRenderer _groundRingOuterRenderer;
        private MeshRenderer _groundRingInnerRenderer;
        private CharacterData _partnerCharData;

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
        private readonly float[] _muzzleFlashTimers = new float[ArmCount];

        private int _lastRigSignature = int.MinValue;
        private float _lastSyncedMaxHp = 120f;
        private float _animStridePhase;
        private float _animIdlePhase;
        private float _hitStaggerTimer;
        private float _slideTimer;
        private Vector3 _slideDir;
        private int _jumpsUsed;
        private float _airPeakY;
        private bool _wasAirborne;
        private Vector2 _lastValidInteriorXZ = new Vector2(1.8f, 7.5f);

        private static readonly Color ColP2Cyan = new Color(0.145f, 0.840f, 0.985f);
        private static readonly Color ColP2Accent = new Color(1.000f, 0.860f, 0.240f);
        private static readonly Color ColDownedCrimson = new Color(1.000f, 0.240f, 0.280f);

        /// <summary>
        /// Creates a distinct cyan-themed partner survivor CharacterData so P2 always reads effortlessly
        /// beside any P1 survivor using the exact sculpted organic Zombieville 3D x Minigore rig!
        /// </summary>
        public static CharacterData CreatePartnerCharacterPreset(CharacterData p1Char)
        {
            var data = ScriptableObject.CreateInstance<CharacterData>();
            // Pick a contrasting sculpted silhouette relative to P1 so both players stand out immediately
            CharacterId baseId = (p1Char != null && p1Char.id == CharacterId.VexSixShooter)
                ? CharacterId.SkaterTina
                : CharacterId.VexSixShooter;
            data.id = baseId;
            data.displayName = "P2 Partner";
            data.title = "Support Survivor";
            data.primaryColor = ColP2Cyan;
            data.accentColor = ColP2Accent;
            data.baseMaxHp = p1Char != null ? p1Char.baseMaxHp : 120f;
            data.baseMoveSpeed = p1Char != null ? p1Char.baseMoveSpeed : 10.5f;
            return data;
        }

        public void Initialize(
            RunStats stats,
            MallGenerator mall,
            PlayerController hostPlayer,
            Vector3 spawnWorldPos,
            float initialYaw = 0f,
            bool preserveHp = false)
        {
            Stats = stats;
            Mall = mall;
            HostPlayer = hostPlayer;

            Vector3 safePos = ResolveSafeSpawnPos(spawnWorldPos);
            transform.position = safePos;
            _lastValidInteriorXZ = new Vector2(safePos.x, safePos.z);

            Velocity = Vector3.zero;
            FacingYaw = initialYaw;
            Vector3 initFwd = Quaternion.Euler(0f, initialYaw, 0f) * Vector3.forward;
            FacingDirection = initFwd;
            AimDirection = initFwd;
            VisualFacingDirection = initFwd;

            float teamMaxHp = stats != null ? Mathf.Max(1f, stats.MaxHp) : 120f;
            _lastSyncedMaxHp = teamMaxHp;
            if (!preserveHp)
            {
                CurrentHp = teamMaxHp;
                CurrentShield = stats != null ? stats.MaxShield : 0f;
                IsDowned = false;
            }
            else
            {
                CurrentHp = Mathf.Clamp(CurrentHp, 0f, teamMaxHp);
                if (CurrentHp <= 0f) IsDowned = true;
            }
            if (Stats != null) Stats.P2Downed = IsDowned;

            ShieldDelayTimer = 0f;
            InvulnTimer = 0f;
            IsGrounded = true;
            IsSliding = false;
            IsManualTriggerHeld = false;
            IsFiring = false;
            _slideTimer = 0f;
            _jumpsUsed = 0;
            _airPeakY = safePos.y;
            _wasAirborne = false;
            _animStridePhase = 0f;
            _animIdlePhase = 0f;
            _hitStaggerTimer = 0f;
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

            BuildPartnerVisual(stats != null ? stats.Character : null);
            SyncArmRigIfNeeded();
            SetActive(true);
        }

        public void SetActive(bool active)
        {
            IsActive = active;
            if (_visualRoot != null && _visualRoot.gameObject.activeSelf != active)
                _visualRoot.gameObject.SetActive(active);
            if (_groundRingRoot != null && _groundRingRoot.activeSelf != active)
                _groundRingRoot.SetActive(active);
            if (!active)
            {
                IsDowned = false;
                IsFiring = false;
                IsManualTriggerHeld = false;
                if (Stats != null) Stats.P2Downed = false;
            }
        }

        public void SnapNearPlayer(Vector3 p1Pos, float p1Yaw)
        {
            Vector3 right = Quaternion.Euler(0f, p1Yaw, 0f) * Vector3.right;
            Vector3 back = Quaternion.Euler(0f, p1Yaw, 0f) * Vector3.back;
            Vector3 desired = p1Pos + right * 1.65f + back * 0.45f;
            Vector3 safe = ResolveSafeSpawnPos(desired, p1Pos);
            transform.position = safe;
            _lastValidInteriorXZ = new Vector2(safe.x, safe.z);
            Velocity = Vector3.zero;
            IsGrounded = true;
            _wasAirborne = false;
            _airPeakY = safe.y;
            FacingYaw = p1Yaw;
            Vector3 fwd = Quaternion.Euler(0f, p1Yaw, 0f) * Vector3.forward;
            FacingDirection = fwd;
            AimDirection = fwd;
            VisualFacingDirection = fwd;
        }

        private Vector3 ResolveSafeSpawnPos(Vector3 desired, Vector3? fallbackAnchor = null)
        {
            if (Mall == null) return desired;
            Vector2 anchorXZ = fallbackAnchor.HasValue
                ? new Vector2(fallbackAnchor.Value.x, fallbackAnchor.Value.z)
                : _lastValidInteriorXZ;
            Vector2 res = Mall.ResolvePlayerWallsXZ(desired.x, desired.z, 0.55f, desired.y, anchorXZ);
            res = Mall.ClampPlayerToWalkableInterior(res.x, res.y, 0.55f, desired.y, anchorXZ);
            float fy = Mall.SampleFloorHeight(res.x, res.y, out _, desired.y);
            return new Vector3(res.x, fy, res.y);
        }

        public void SyncMaxHpWithTeam()
        {
            if (Stats == null) return;
            float newMax = Mathf.Max(1f, Stats.MaxHp);
            if (newMax > _lastSyncedMaxHp + 0.01f && !IsDowned && CurrentHp > 0f)
            {
                // Preserve missing HP ratio / add bonus HP identically to P1 when MaxHp increases!
                CurrentHp = Mathf.Min(newMax, CurrentHp + (newMax - _lastSyncedMaxHp));
            }
            _lastSyncedMaxHp = newMax;
            CurrentHp = Mathf.Clamp(CurrentHp, 0f, newMax);
        }

        public void ForceDown()
        {
            CurrentHp = 0f;
            IsDowned = true;
            Velocity = Vector3.zero;
            IsSliding = false;
            _slideTimer = 0f;
            IsFiring = false;
            IsManualTriggerHeld = false;
            if (Stats != null) Stats.P2Downed = true;
        }

        public void Revive(float hpFraction = 0.5f, float invulnSec = 2.5f)
        {
            SyncMaxHpWithTeam();
            CurrentHp = Mathf.Max(1f, MaxHp * Mathf.Clamp(hpFraction, 0.1f, 1f));
            IsDowned = false;
            InvulnTimer = Mathf.Max(InvulnTimer, invulnSec);
            Velocity = Vector3.zero;
            if (Stats != null) Stats.P2Downed = false;
        }

        public void Heal(float amount)
        {
            if (IsDowned || amount <= 0f) return;
            SyncMaxHpWithTeam();
            CurrentHp = Mathf.Min(MaxHp, CurrentHp + amount);
        }

        public bool TryTakeDamage(float rawDamage, Vector3 knockDir, out float thornsReflect)
        {
            thornsReflect = 0f;
            if (!IsActive || IsDowned || InvulnTimer > 0f || Stats == null) return false;

            float reduced = rawDamage * (1f - Mathf.Clamp(Stats.Armor, 0f, 0.75f));
            if (Stats.MaxShield > 0f)
            {
                ShieldDelayTimer = Stats.ShieldRechargeDelay;
                if (CurrentShield > 0f)
                {
                    float absorbed = Mathf.Min(CurrentShield, reduced);
                    CurrentShield -= absorbed;
                    reduced -= absorbed;
                }
            }

            if (reduced > 0f)
            {
                CurrentHp = Mathf.Max(0f, CurrentHp - reduced);
            }
            InvulnTimer = 0.42f;
            _hitStaggerTimer = 0.22f;
            if (knockDir.sqrMagnitude > 0.001f)
            {
                Velocity += knockDir.normalized * 6.0f;
            }
            AudioSynth.Instance?.PlayHurt();
            thornsReflect = Stats.Thorns;

            if (CurrentHp <= 0f)
            {
                ForceDown();
            }
            return true;
        }

        /// <summary>
        /// Continuous/tick floor hazard damage for P2 (Spec 031 Sizzling Fryer Grease Pool: 6 dmg/s).
        /// </summary>
        public bool ApplyHazardDamage(float rawDamage)
        {
            if (!IsActive || IsDowned || Stats == null || rawDamage <= 0f) return false;

            float reduced = rawDamage * (1f - Mathf.Clamp(Stats.Armor, 0f, 0.75f));
            if (Stats.MaxShield > 0f)
            {
                ShieldDelayTimer = Stats.ShieldRechargeDelay;
                if (CurrentShield > 0f)
                {
                    float absorbed = Mathf.Min(CurrentShield, reduced);
                    CurrentShield -= absorbed;
                    reduced -= absorbed;
                }
            }
            if (reduced > 0f)
            {
                CurrentHp = Mathf.Max(0f, CurrentHp - reduced);
            }
            if (CurrentHp <= 0f)
            {
                ForceDown();
            }
            return true;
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

        public Vector3 GetArmBarrelWorldPosition(int armIndex)
        {
            if (armIndex >= 0 && armIndex < ArmCount && _barrelTips[armIndex] != null)
            {
                Vector3 pos = _barrelTips[armIndex].position;
                pos.y = transform.position.y + 1.10f;
                return pos;
            }
            return transform.position + Vector3.up * 1.15f;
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
                bool isUppercut = (comboStep == 2);
                _armRecoilTimer[armIndex] = 1f;
                _armRecoilDuration[armIndex] = isUppercut ? 0.24f : 0.17f;
                _armRecoilStrength[armIndex] = isUppercut ? 1.35f : 1.0f;
                _armRecoilOffsets[armIndex] = isUppercut ? -0.46f : -0.36f;
                _armRecoilPitch[armIndex] = isUppercut ? 34f : 10f;
                _armRecoilYaw[armIndex] = (_armAltShotParity[armIndex] == 0 ? 1f : -1f) * (isUppercut ? 18f : 26f);

                if (armIndex == PlayerController.ArmRightMain && Stats != null && Stats.Weapons.Count <= 1 && _armAltShotParity[armIndex] == 1)
                {
                    _armIsMeleePunch[PlayerController.ArmLeftMain] = true;
                    _armPunchComboStep[PlayerController.ArmLeftMain] = comboStep;
                    _armRecoilTimer[PlayerController.ArmLeftMain] = 1f;
                    _armRecoilDuration[PlayerController.ArmLeftMain] = isUppercut ? 0.24f : 0.17f;
                    _armRecoilStrength[PlayerController.ArmLeftMain] = isUppercut ? 1.35f : 1.0f;
                    _armRecoilOffsets[PlayerController.ArmLeftMain] = isUppercut ? -0.46f : -0.36f;
                    _armRecoilPitch[PlayerController.ArmLeftMain] = isUppercut ? 34f : 10f;
                    _armRecoilYaw[PlayerController.ArmLeftMain] = -24f;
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
                    default:                       strength = 0.95f; dur = 0.15f; break;
                }
                if (isHackJob) strength *= 1.15f;

                _armRecoilTimer[armIndex] = 1f;
                _armRecoilDuration[armIndex] = dur;
                _armRecoilStrength[armIndex] = strength;
                _armRecoilOffsets[armIndex] = Mathf.Min(0.32f, 0.18f * strength);
                _armRecoilPitch[armIndex] = Mathf.Min(28f, 15f * strength);
                _armRecoilYaw[armIndex] = (_armAltShotParity[armIndex] == 0 ? 1f : -1f) * (4.2f * strength);
            }

            HostPlayer?.TriggerCombatFlashLight(GetArmBarrelWorldPosition(armIndex), flashColor, intensity: isKnuckles ? 2.8f : 4.0f, range: 10.5f, duration: 0.08f);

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

        private void BuildPartnerVisual(CharacterData p1Char)
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            if (_groundRingRoot != null) Destroy(_groundRingRoot);
            if (_partnerCharData != null) Destroy(_partnerCharData);

            _partnerCharData = CreatePartnerCharacterPreset(p1Char);

            _visualRoot = new GameObject("P2CharacterVisual").transform;
            _visualRoot.SetParent(transform, false);
            PlayerController.BuildSurvivorBodyVisual(_partnerCharData, _visualRoot, out _, out _rig);

            BuildGroundRing();
        }

        private void BuildGroundRing()
        {
            var shader = PlayerController.ResolveToonShaderPublic();
            _groundRingRoot = new GameObject("P2CyanGroundRing");
            _groundRingRoot.transform.SetParent(transform, false);
            _groundRingRoot.transform.localPosition = new Vector3(0f, 0.045f, 0f);

            var outer = ProceduralOrganicMesh.CreatePart(
                "P2RingOuter",
                OrganicMeshKind.Cylinder,
                _groundRingRoot.transform,
                Vector3.zero,
                new Vector3(1.56f, 0.03f, 1.56f),
                PlayerController.CreateStyledMaterialPublic(shader, ColP2Cyan, 1.45f),
                Quaternion.identity,
                castShadows: false);
            _groundRingOuterRenderer = outer.GetComponent<MeshRenderer>();

            var inner = ProceduralOrganicMesh.CreatePart(
                "P2RingInner",
                OrganicMeshKind.Cylinder,
                _groundRingRoot.transform,
                new Vector3(0f, 0.01f, 0f),
                new Vector3(1.22f, 0.035f, 1.22f),
                PlayerController.CreateStyledMaterialPublic(shader, new Color(0.06f, 0.16f, 0.24f), 0.2f),
                Quaternion.identity,
                castShadows: false);
            _groundRingInnerRenderer = inner.GetComponent<MeshRenderer>();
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
            _armsRoot = new GameObject("P2DualWieldArmsRig").transform;
            Transform armParent = (_rig != null && _rig.TorsoPivot != null) ? _rig.TorsoPivot : _visualRoot;
            float yOff = (_rig != null && _rig.TorsoPivot != null) ? -0.64f : 0f;
            _armsRoot.SetParent(armParent, false);
            _armsRoot.localPosition = new Vector3(0f, yOff, 0f);

            for (int i = 0; i < ArmCount; i++)
            {
                _armPivots[i] = null;
                _barrelTips[i] = null;
                _muzzleFlashes[i] = null;
                _muzzleFlashTimers[i] = 0f;
                _armRecoilYaw[i] = 0f;
                _armAltShotParity[i] = 0;
                _armLiveAccents[i] = null;
            }

            var shader = PlayerController.ResolveToonShaderPublic();
            Color sleeveCol = ColP2Cyan;
            Color skinCol = new Color(1f, 0.83f, 0.68f);

            EquippedWeapon wRight = Stats.Weapons.Count > 0 ? Stats.Weapons[0] : null;
            BuildArmWithWeapon(PlayerController.ArmRightMain, "P2RightArm", new Vector3(0.52f, 1.12f, 0.08f), false, wRight, sleeveCol, skinCol, shader);

            EquippedWeapon wLeft = Stats.Weapons.Count > 1 ? Stats.Weapons[1] : null;
            BuildArmWithWeapon(PlayerController.ArmLeftMain, "P2LeftArm", new Vector3(-0.52f, 1.12f, 0.08f), false, wLeft, sleeveCol, skinCol, shader);

            if (Stats.HasGunsGoro)
            {
                BuildArmWithWeapon(PlayerController.ArmGoroRight, "P2GoroLowerRightArm", new Vector3(0.58f, 0.76f, 0.06f), false, Stats.GetGoroLowerRightTarget(), sleeveCol, skinCol, shader);
                BuildArmWithWeapon(PlayerController.ArmGoroLeft, "P2GoroLowerLeftArm", new Vector3(-0.58f, 0.76f, 0.06f), false, Stats.GetGoroLowerLeftTarget(), sleeveCol, skinCol, shader);
            }
            else if (Stats.HasGunsTrikimbo)
            {
                BuildArmWithWeapon(PlayerController.ArmGutTrikimbo, "P2TrikimboGutArm", new Vector3(0f, 0.84f, 0.26f), true, Stats.GetTrikimboTarget(), sleeveCol, skinCol, shader);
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
                ProceduralOrganicMesh.CreatePart("P2IdleUpperArm", OrganicMeshKind.Capsule, armPivot, new Vector3(0f, -0.12f, 0f), new Vector3(0.24f, 0.28f, 0.24f), PlayerController.CreateStyledMaterialPublic(shader, sleeveCol));
                ProceduralOrganicMesh.CreatePart("P2IdleForearm", OrganicMeshKind.Capsule, armPivot, new Vector3(0f, -0.29f, 0.04f), new Vector3(0.20f, 0.24f, 0.20f), PlayerController.CreateStyledMaterialPublic(shader, skinCol), Quaternion.Euler(-14f, 0f, 0f));
                ProceduralOrganicMesh.CreatePart("P2IdleHand", OrganicMeshKind.Head, armPivot, new Vector3(0f, -0.40f, 0.07f), new Vector3(0.21f, 0.19f, 0.21f), PlayerController.CreateStyledMaterialPublic(shader, skinCol));
                return;
            }

            if (isGutArm)
            {
                ProceduralOrganicMesh.CreatePart("P2GutSleeve", OrganicMeshKind.Capsule, armPivot, new Vector3(0f, 0f, 0.14f), new Vector3(0.24f, 0.30f, 0.24f), PlayerController.CreateStyledMaterialPublic(shader, sleeveCol), Quaternion.Euler(90f, 0f, 0f));
                ProceduralOrganicMesh.CreatePart("P2GutForearm", OrganicMeshKind.Capsule, armPivot, new Vector3(0f, 0f, 0.34f), new Vector3(0.20f, 0.26f, 0.20f), PlayerController.CreateStyledMaterialPublic(shader, skinCol), Quaternion.Euler(90f, 0f, 0f));
                ProceduralOrganicMesh.CreatePart("P2GutFist", OrganicMeshKind.Head, armPivot, new Vector3(0f, 0f, 0.45f), new Vector3(0.20f, 0.20f, 0.19f), PlayerController.CreateStyledMaterialPublic(shader, skinCol));
            }
            else
            {
                ProceduralOrganicMesh.CreatePart("P2ShoulderSleeve", OrganicMeshKind.Capsule, armPivot, new Vector3(0f, 0.02f, 0.12f), new Vector3(0.26f, 0.32f, 0.26f), PlayerController.CreateStyledMaterialPublic(shader, sleeveCol), Quaternion.Euler(88f, 0f, 0f));
                ProceduralOrganicMesh.CreatePart("P2Forearm", OrganicMeshKind.Capsule, armPivot, new Vector3(0f, -0.01f, 0.33f), new Vector3(0.21f, 0.27f, 0.21f), PlayerController.CreateStyledMaterialPublic(shader, skinCol), Quaternion.Euler(92f, 0f, 0f));
                ProceduralOrganicMesh.CreatePart("P2ChunkyFist", OrganicMeshKind.Head, armPivot, new Vector3(0f, -0.01f, 0.46f), new Vector3(0.21f, 0.20f, 0.20f), PlayerController.CreateStyledMaterialPublic(shader, skinCol));
            }

            var handMount = new GameObject("P2HandWeaponMount").transform;
            handMount.SetParent(armPivot, false);
            handMount.localPosition = new Vector3(0f, 0.02f, 0.48f);

            float barrelTipZ = PlayerController.BuildWeaponModelStatic(weapon.Data.id, weapon.IsHackJob, handMount, shader, out Transform liveAccent, out _);
            if (armIndex >= 0 && armIndex < ArmCount && liveAccent != null)
            {
                _armLiveAccents[armIndex] = liveAccent;
            }

            var tip = new GameObject("P2BarrelTip").transform;
            tip.SetParent(handMount, false);
            tip.localPosition = new Vector3(0f, 0.02f, barrelTipZ);
            _barrelTips[armIndex] = tip;

            Color flashCol = weapon.IsHackJob ? weapon.ActiveColor : new Color(0.32f, 0.94f, 1.00f);
            var flashRoot = new GameObject("P2MuzzleFlashStarburst").transform;
            flashRoot.SetParent(handMount, false);
            flashRoot.localPosition = new Vector3(0f, 0.02f, barrelTipZ + 0.14f);
            ProceduralOrganicMesh.CreatePart("FlashRayA", OrganicMeshKind.Capsule, flashRoot, Vector3.zero, new Vector3(0.11f, 0.48f, 0.11f), PlayerController.CreateStyledMaterialPublic(shader, flashCol, 1.85f), Quaternion.Euler(0f, 0f, 68f), castShadows: false);
            ProceduralOrganicMesh.CreatePart("FlashRayB", OrganicMeshKind.Capsule, flashRoot, Vector3.zero, new Vector3(0.11f, 0.48f, 0.11f), PlayerController.CreateStyledMaterialPublic(shader, flashCol, 1.85f), Quaternion.Euler(0f, 0f, -22f), castShadows: false);
            ProceduralOrganicMesh.CreatePart("FlashRayC", OrganicMeshKind.Capsule, flashRoot, new Vector3(0f, 0f, 0.10f), new Vector3(0.16f, 0.50f, 0.16f), PlayerController.CreateStyledMaterialPublic(shader, flashCol, 1.85f), Quaternion.Euler(90f, 0f, 0f), castShadows: false);
            ProceduralOrganicMesh.CreatePart("FlashCore", OrganicMeshKind.Head, flashRoot, Vector3.zero, new Vector3(0.24f, 0.24f, 0.24f), PlayerController.CreateStyledMaterialPublic(shader, new Color(1.00f, 0.98f, 0.86f), 2.20f), Quaternion.identity, castShadows: false);

            _muzzleFlashes[armIndex] = flashRoot;
            flashRoot.gameObject.SetActive(false);
        }

        public void Tick(float dt)
        {
            if (!IsActive || Stats == null || Mall == null) return;
            SyncMaxHpWithTeam();
            SyncArmRigIfNeeded();

            if (InvulnTimer > 0f) InvulnTimer = Mathf.Max(0f, InvulnTimer - dt);

            // Pulse cyan P2 ground ring (switches to pulsing crimson when downed!)
            UpdateGroundRingVisual();

            // Decay muzzle flashes across arms
            for (int a = 0; a < ArmCount; a++)
            {
                var mf = _muzzleFlashes[a];
                if (mf == null) continue;
                if (_muzzleFlashTimers[a] > 0f)
                {
                    _muzzleFlashTimers[a] -= dt;
                    float pulse = Mathf.Clamp01(_muzzleFlashTimers[a] / 0.065f);
                    float s = Mathf.Lerp(0.55f, 1.30f, pulse);
                    mf.localScale = new Vector3(s, s, s);
                    if (!mf.gameObject.activeSelf) mf.gameObject.SetActive(true);
                }
                else if (mf.gameObject.activeSelf)
                {
                    mf.gameObject.SetActive(false);
                }
            }

            if (IsDowned)
            {
                Velocity = Vector3.zero;
                IsSliding = false;
                IsFiring = false;
                IsManualTriggerHeld = false;
                UpdateArticulatedAnimation(dt, 0f);
                return;
            }

            // HUNKY SUIT passive regen & NanoTech shield recharge independently for P2!
            if (Stats.HunkySuitRegenPerSec > 0f && CurrentHp > 0f && CurrentHp < MaxHp)
            {
                CurrentHp = Mathf.Min(MaxHp, CurrentHp + Stats.HunkySuitRegenPerSec * dt);
            }
            if (Stats.MaxShield > 0f)
            {
                if (ShieldDelayTimer > 0f)
                    ShieldDelayTimer = Mathf.Max(0f, ShieldDelayTimer - dt);
                else if (CurrentShield < Stats.MaxShield)
                    CurrentShield = Mathf.Min(Stats.MaxShield, CurrentShield + Stats.ShieldRechargeRate * dt);
            }

            // Movement strictly relative to shared camera yaw (HostPlayer.CameraYaw)
            float camYaw = HostPlayer != null ? HostPlayer.CameraYaw : 0f;
            Vector3 camFwd = Quaternion.Euler(0f, camYaw, 0f) * Vector3.forward;
            Vector3 camRight = Quaternion.Euler(0f, camYaw, 0f) * Vector3.right;

            Vector2 moveAxes = ControlInput.P2MoveAxes;
            Vector3 moveInput = camFwd * moveAxes.y + camRight * moveAxes.x;
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            // Facing smoothly follows P2 Right Stick (if deflected) or movement direction
            if (ControlInput.P2RightStickDeflected)
            {
                Vector3 rsDir = camFwd * ControlInput.P2RightStick.y + camRight * ControlInput.P2RightStick.x;
                rsDir.y = 0f;
                if (rsDir.sqrMagnitude > 0.001f)
                {
                    float targetYaw = Mathf.Atan2(rsDir.x, rsDir.z) * Mathf.Rad2Deg;
                    FacingYaw = Mathf.LerpAngle(FacingYaw, targetYaw, Mathf.Clamp01(18f * dt));
                }
            }
            else if (moveInput.sqrMagnitude > 0.04f)
            {
                float targetYaw = Mathf.Atan2(moveInput.x, moveInput.z) * Mathf.Rad2Deg;
                FacingYaw = Mathf.LerpAngle(FacingYaw, targetYaw, Mathf.Clamp01(16f * dt));
            }

            Vector3 lookFwd = Quaternion.Euler(0f, FacingYaw, 0f) * Vector3.forward;
            FacingDirection = lookFwd;
            AimDirection = lookFwd;
            VisualFacingDirection = lookFwd;

            bool manualTrigger = ControlInput.P2RightTriggerHeld;
            IsManualTriggerHeld = manualTrigger;
            IsFiring = manualTrigger;

            // Slide (Gamepad #2 B / Keyboard O)
            bool slideHeld = ControlInput.P2SlideHeld;
            if (slideHeld && !IsSliding && moveInput.sqrMagnitude > 0.05f && _slideTimer <= 0f)
            {
                IsSliding = true;
                _slideTimer = 0.55f;
                _slideDir = moveInput;
                float burst = Stats.EffectiveMoveSpeed * 1.65f * Stats.SlideBoost;
                Velocity.x = _slideDir.x * burst;
                Velocity.z = _slideDir.z * burst;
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

            // Mild Hop (Gamepad #2 A / Keyboard U)
            if (ControlInput.P2HopDown)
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
            const float pRad = 0.55f;

            // P2 sliding smashes straight through Storefront Display Glass!
            float preFlatSpeed = new Vector2(Velocity.x, Velocity.z).magnitude;
            if (pos.y < 3.0f && IsSliding && preFlatSpeed > 3.5f)
            {
                Vector3 smashDir = new Vector3(Velocity.x, 0f, Velocity.z) / Mathf.Max(0.001f, preFlatSpeed);
                float smashDmg = (Stats.Character != null && Stats.Character.id == CharacterId.BoomerBob) ? 67.5f : 45f;
                Mall.DamageStorefrontWindowsInRadius(pos + smashDir * 0.55f, 1.15f, smashDmg, Velocity);
            }

            // Gentle 26f Soft Leash keeping P2 cleanly framed on the shared couch co-op screen!
            if (HostPlayer != null)
            {
                Vector3 p1Pos = HostPlayer.transform.position;
                Vector2 diffXZ = new Vector2(pos.x - p1Pos.x, pos.z - p1Pos.z);
                float sep = diffXZ.magnitude;
                if (sep > HardSnapLeashDist)
                {
                    SnapNearPlayer(p1Pos, HostPlayer.FacingYaw);
                    return;
                }
                if (sep > MaxCoopLeashDist && sep > 0.01f)
                {
                    float excess = sep - MaxCoopLeashDist;
                    Vector2 inward = -diffXZ / sep;
                    float pull = Mathf.Min(excess, (14f + excess * 2.2f) * dt);
                    pos.x += inward.x * pull;
                    pos.z += inward.y * pull;
                }
            }

            Vector2 resolved = Mall.ResolvePlayerWallsXZ(pos.x, pos.z, pRad, pos.y, _lastValidInteriorXZ);
            pos.x = resolved.x;
            pos.z = resolved.y;

            // Airtight walkable interior containment!
            Vector2 finalXZ = Mall.ClampPlayerToWalkableInterior(pos.x, pos.z, pRad, pos.y, _lastValidInteriorXZ);
            pos.x = finalXZ.x;
            pos.z = finalXZ.y;
            if (Mall.IsInsidePlayableMall(pos.x, pos.z, 0.25f, Mall.ControlRoomAccessOpen))
            {
                _lastValidInteriorXZ = finalXZ;
            }

            float floorY = Mall.SampleFloorHeight(pos.x, pos.z, out Vector3 floorNormal, pos.y);
            pos.y += Velocity.y * dt;

            bool snapToSlope = wasGroundedBeforeStep && Velocity.y <= 0f && floorNormal.y < 0.99f && pos.y > floorY && (pos.y - floorY) <= 0.50f;
            if (pos.y <= floorY || snapToSlope)
            {
                if (_wasAirborne && !snapToSlope)
                {
                    float drop = _airPeakY - floorY;
                    float minDrop = Mall.ScaleConfig != null ? Mall.ScaleConfig.fallDamageMinDrop : 3.2f;
                    float capDmg = Mall.ScaleConfig != null ? Mall.ScaleConfig.fallDamageCap : 30f;
                    if (drop >= minDrop)
                    {
                        float resist = Mathf.Clamp(Stats.FallDamageResist, 0f, 0.75f);
                        float rawFall = Mathf.Min(capDmg, 12f + (drop - minDrop) * 2.6f);
                        float fallDmg = Mathf.Max(6f, rawFall * (1f - resist));
                        CurrentHp = Mathf.Max(0f, CurrentHp - fallDmg);
                        AudioSynth.Instance?.PlayLandThud();
                        if (CurrentHp <= 0f) ForceDown();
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

            // Push Food Court physics props
            if (Mall.PhysicsProps.Count > 0)
            {
                Mall.ApplyPhysicsPropPushFromMover(
                    pos,
                    Velocity,
                    IsSliding ? 0.82f : 0.65f,
                    IsSliding ? 1.55f : 0.85f,
                    IsSliding ? 1.35f : 0.45f,
                    playAudio: false);
            }

            float flatSpeed = new Vector2(Velocity.x, Velocity.z).magnitude;

            // Rotate P2 visual smoothly toward active facing
            Vector3 bodyFace = VisualFacingDirection.sqrMagnitude > 0.01f ? VisualFacingDirection : AimDirection;
            bodyFace.y = 0f;
            if (bodyFace.sqrMagnitude > 0.01f && _visualRoot != null)
            {
                Quaternion aimRot = Quaternion.LookRotation(bodyFace.normalized, Vector3.up);
                _visualRoot.rotation = Quaternion.Slerp(_visualRoot.rotation, aimRot, Mathf.Clamp01(20f * dt));
            }

            UpdateArticulatedAnimation(dt, flatSpeed);
            UpdateArmAnimations(dt, flatSpeed);
        }

        private void UpdateGroundRingVisual()
        {
            if (_groundRingOuterRenderer == null || _groundRingOuterRenderer.sharedMaterial == null) return;
            float pulse = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * (IsDowned ? 9.0f : 4.2f));
            Color col = IsDowned
                ? (HighContrastTelegraphs
                    ? Color.Lerp(HighContrastTelegraphPalette.ElectricCyan, HighContrastTelegraphPalette.CanaryYellow, 0.35f * pulse)
                    : Color.Lerp(ColDownedCrimson, ColP2Accent, 0.35f * pulse))
                : Color.Lerp(ColP2Cyan, Color.white, 0.22f * pulse);
            var mat = _groundRingOuterRenderer.sharedMaterial;
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * (IsDowned ? 1.9f : 1.45f));

            if (_groundRingInnerRenderer != null && _groundRingInnerRenderer.sharedMaterial != null)
            {
                Color innerCol = (IsDowned && HighContrastTelegraphs)
                    ? Color.Lerp(HighContrastTelegraphPalette.CanaryYellow, HighContrastTelegraphPalette.ElectricCyan, 0.25f * pulse)
                    : (IsDowned ? Color.Lerp(ColP2Accent, Color.white, 0.30f * pulse) : new Color(0.08f, 0.10f, 0.14f));
                var imat = _groundRingInnerRenderer.sharedMaterial;
                imat.color = innerCol;
                if (imat.HasProperty("_BaseColor")) imat.SetColor("_BaseColor", innerCol);
                if (imat.HasProperty("_EmissionColor")) imat.SetColor("_EmissionColor", innerCol * (IsDowned ? 1.7f : 0.4f));
            }

            if (_groundRingRoot != null)
            {
                float s = IsDowned ? (1.0f + 0.14f * pulse) : 1.0f;
                _groundRingRoot.transform.localScale = new Vector3(s, 1f, s);
            }
        }

        private void UpdateArmAnimations(float dt, float flatSpeed)
        {
            Vector3 visualFwd = _visualRoot != null ? _visualRoot.forward : Vector3.forward;
            visualFwd.y = 0f;
            if (visualFwd.sqrMagnitude < 0.001f) visualFwd = Vector3.forward;
            visualFwd.Normalize();
            float baseYaw = Mathf.Atan2(visualFwd.x, visualFwd.z) * Mathf.Rad2Deg;
            float runFrac = (IsGrounded && !IsSliding) ? Mathf.Clamp01(flatSpeed / Mathf.Max(1f, Stats.EffectiveMoveSpeed)) : 0f;
            float idleArmSwing = Mathf.Sin(_animStridePhase) * 32f * runFrac;

            for (int a = 0; a < ArmCount; a++)
            {
                var pivot = _armPivots[a];
                if (pivot == null) continue;

                float recoilSpring = 0f;
                if (_armRecoilTimer[a] > 0f)
                {
                    float dur = Mathf.Max(0.06f, _armRecoilDuration[a]);
                    _armRecoilTimer[a] = Mathf.Max(0f, _armRecoilTimer[a] - dt / dur);
                    float u = _armRecoilTimer[a];
                    recoilSpring = _armIsMeleePunch[a]
                        ? Mathf.Sin(u * Mathf.PI)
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

                if (_armLiveAccents[a] != null)
                {
                    float flick = 0.88f + 0.22f * Mathf.Sin(Time.time * 24f + a * 2.1f);
                    _armLiveAccents[a].localScale = new Vector3(flick, flick, flick);
                }

                bool isFreeEmptyLeftArm = (a == PlayerController.ArmLeftMain && Stats != null && Stats.Weapons.Count <= 1);
                Quaternion desiredLocal;
                if (isFreeEmptyLeftArm && !(_armIsMeleePunch[a] && _armRecoilTimer[a] > 0.01f))
                {
                    float swingX = IsSliding ? -34f : (!IsGrounded ? -24f : idleArmSwing);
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

            if (_visualRoot != null)
            {
                float strideBounce = IsGrounded && !IsSliding && flatSpeed > 0.5f
                    ? Mathf.Abs(Mathf.Sin(_animStridePhase)) * 0.14f * runFrac
                    : 0f;
                _visualRoot.localPosition = new Vector3(0f, strideBounce, 0f);
            }
        }

        private void UpdateArticulatedAnimation(float dt, float flatSpeed)
        {
            if (_rig == null) return;
            _animIdlePhase += dt * 2.8f;
            if (_hitStaggerTimer > 0f) _hitStaggerTimer = Mathf.Max(0f, _hitStaggerTimer - dt);

            float maxWalk = Stats != null ? Mathf.Max(1f, Stats.EffectiveMoveSpeed) : 10.5f;
            float speedFrac = Mathf.Clamp01(flatSpeed / maxWalk);
            if (!IsDowned && IsGrounded && !IsSliding && flatSpeed > 0.45f)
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
                // Kneeling downed pose awaiting Mall Bucks defibrillator revive!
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
            else if (IsSliding)
            {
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
                torsoRot = Quaternion.Euler(11f * speedFrac - totalRecoil * 24f - staggerAmt * 18f, -s * 10f * speedFrac, s * 4.5f * speedFrac);
                torsoScale = new Vector3(1f + breath * 0.015f, 1f + Mathf.Abs(s) * 0.03f * speedFrac, 1f);
                headRot = Quaternion.Euler(-7f * speedFrac + Mathf.Abs(s) * 4f * speedFrac, s * 4f * speedFrac, -s * 3.5f * speedFrac);
            }
            else
            {
                pelvisPos = new Vector3(0f, 0.60f + breath * 0.018f, 0f);
                torsoRot = Quaternion.Euler(breath * 2.2f - totalRecoil * 28f - staggerAmt * 18f, Mathf.Sin(_animIdlePhase * 0.55f) * 3.5f, Mathf.Sin(_animIdlePhase * 0.7f) * 1.8f);
                torsoScale = new Vector3(1f + breath * 0.024f, 1f + breath * 0.022f, 1f + breath * 0.020f);
                headRot = Quaternion.Euler(-breath * 2.0f + staggerAmt * 12f, Mathf.Sin(_animIdlePhase * 0.42f) * 7.5f, Mathf.Sin(_animIdlePhase * 0.63f) * 3.2f);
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
                _rig.HeadPivot.localRotation = Quaternion.Slerp(_rig.HeadPivot.localRotation, headRot, k);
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

        private void OnDestroy()
        {
            if (_partnerCharData != null)
            {
                Destroy(_partnerCharData);
                _partnerCharData = null;
            }
        }
    }
}
