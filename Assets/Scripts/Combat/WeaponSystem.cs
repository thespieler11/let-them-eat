using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Combat
{
    public struct Projectile
    {
        public bool Active;
        public WeaponId Source;
        public bool IsHackJob;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Damage;
        public float Knockback;
        public float Radius;
        public float Life;
        public int BouncesLeft;
        public int PierceLeft;
        public bool IsLobbed;
        public bool IsExplosive;
        public float ExplosionRadius;
        public bool SpawnsFireOnHit;
        public bool AppliesBurn;
        public float BurnDps;
        public float BurnDuration;
        public bool SpawnsStarBurst;
        public int StarBurstCount;
        public bool IsStar;
        public int LastHitIdx;
        public int LastShutterWallIdx;
        public float ShooterY;
        public Color Color;
    }

    public struct FirePool
    {
        public bool Active;
        public Vector3 Position;
        public float Radius;
        public float DamagePerTick;
        public float Life;
        public float TickTimer;
    }

    public struct BabyCompanion
    {
        public bool Active;
        public Vector3 Position;
        public float AimYaw;
        public float CrawlPhase;
        public float FireTimer;
    }

    public struct MouseTrap
    {
        public bool Active;
        public Vector3 Position;
        public float Damage;
        public float TriggerRadius;
        public float Life;
    }

    public struct VfxPuff
    {
        public bool Active;
        public Vector3 Position;
        public Vector3 Velocity;
        public float Scale;
        public float Life;
        public float MaxLife;
        public Color Color;
        public bool IsSmoke;
        public bool IsEmber;
    }

    public struct ShellCasing
    {
        public bool Active;
        public Vector3 Position;
        public Vector3 Velocity;
        public Vector3 Spin;
        public Vector3 Angles;
        public Vector3 Scale;
        public float Life;
        public Color Color;
    }

    public struct ExplosionEffect
    {
        public bool Active;
        public Vector3 Position;
        public float Radius;
        public float Age;
        public float Duration;
        public Color CoreColor;
        public Color RingColor;
    }

    /// <summary>
    /// Auto-Aim (180° forward cone) + Manual Twin-Stick weapon system supporting all 9 authoritative Weapons,
    /// their 5 Weapon HackJobs, GOD'S GIFT diaper baby companions, Guns Trikimbo / Guns Goro extra arms,
    /// distinct red shotgun hulls vs brass rifle/pistol casings, lingering gunsmoke, ember trails,
    /// dynamic transient muzzle/explosion lighting, stretched bullet tracers, and layered cartoon explosions.
    /// NO-AMMO INVARIANT: every weapon has unlimited ammo and uses fire-rate/cooldown only.
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        private const int MaxProjectiles = 420;
        private const int MaxFirePools = 48;
        private const int MaxBabies = 4;
        private const int MaxMouseTraps = 8;
        private const int MaxVfxPuffs = 320;
        private const int MaxCasings = 96;
        private const int MaxExplosions = 24;
        private const int RenderBatchLimit = 1023;

        private readonly Projectile[] _projs = new Projectile[MaxProjectiles];
        private readonly FirePool[] _pools = new FirePool[MaxFirePools];
        private readonly BabyCompanion[] _babies = new BabyCompanion[MaxBabies];
        private readonly MouseTrap[] _traps = new MouseTrap[MaxMouseTraps];
        private readonly VfxPuff[] _puffs = new VfxPuff[MaxVfxPuffs];
        private readonly ShellCasing[] _casings = new ShellCasing[MaxCasings];
        private readonly ExplosionEffect[] _explosions = new ExplosionEffect[MaxExplosions];

        private readonly float[] _burnTimers = new float[HordeManager.MaxZombies];
        private readonly float[] _burnDps = new float[HordeManager.MaxZombies];
        private float _burnTickAccum;

        private PlayerController _player;
        private CoopPartnerController _coopPartner;
        private RunStats _stats;
        private HordeManager _horde;
        private MallGenerator _mall;
        private GameDatabase _db;

        private Mesh _cubeMesh;
        private Mesh _cylMesh;
        private Mesh _headMesh;
        private Material _projMat;
        private MaterialPropertyBlock _mpb;
        private MaterialPropertyBlock _cylMpb;
        private MaterialPropertyBlock _headMpb;
        private readonly Matrix4x4[] _matrices = new Matrix4x4[RenderBatchLimit];
        private readonly Vector4[] _colors = new Vector4[RenderBatchLimit];
        private readonly Matrix4x4[] _cylMatrices = new Matrix4x4[RenderBatchLimit];
        private readonly Vector4[] _cylColors = new Vector4[RenderBatchLimit];
        private readonly Matrix4x4[] _headMatrices = new Matrix4x4[RenderBatchLimit];
        private readonly Vector4[] _headColors = new Vector4[RenderBatchLimit];
        private readonly Matrix4x4[] _ringMatrices = new Matrix4x4[MaxExplosions * 2];
        private readonly Vector4[] _ringColors = new Vector4[MaxExplosions * 2];

        public const int HackJobVfxCatalogCount = 7;

        // Wave J (Spec 035 / T-038): +15% 2F High-Ground tactical bonus (shooter >= Floor2Y - 2f vs 1F zombie < Floor2Y - 4f)
        public const float HighGroundDamageBonusMult = 1.15f;
        public const int HighGroundBonusPct = 15;

        public static bool IsHighGroundShot(float shooterY, float targetY, float floor2Y)
        {
            return shooterY >= (floor2Y - 2.0f) && targetY < (floor2Y - 4.0f);
        }

        public static float ApplyHighGroundBonus(float baseDamage, float shooterY, float targetY, float floor2Y, out bool isHighGround)
        {
            isHighGround = IsHighGroundShot(shooterY, targetY, floor2Y);
            return isHighGround ? baseDamage * HighGroundDamageBonusMult : baseDamage;
        }

        private float _orbitAngle;
        private float _auraFlash;
        private float _auraLastRadius = 3.9f;
        private float _trikimboTimer;
        private float _goroRightTimer;
        private float _goroLeftTimer;
        private float _nanoShieldPrevValue;
        private float _nanoShieldShockTimer;
        private float _p2NanoShieldPrevValue;
        private float _p2NanoShieldShockTimer;

        // Per-weapon-slot Auto-Aim / Manual targeting state (P1)
        private readonly int[] _slotAutoTargetIdx = new int[RunStats.MaxWeaponSlots];
        private readonly Vector3[] _slotAimDirs = new Vector3[RunStats.MaxWeaponSlots];
        private readonly bool[] _slotShouldFire = new bool[RunStats.MaxWeaponSlots];
        public bool IsAnyWeaponFiring { get; private set; }

        // Independent P2 Support Partner timers & 180-deg auto-fire targeting (live copies of shared 2W/4I loadout!)
        private readonly float[] _p2WeaponTimers = new float[RunStats.MaxWeaponSlots];
        private readonly int[] _p2SlotAutoTargetIdx = new int[RunStats.MaxWeaponSlots];
        private readonly Vector3[] _p2SlotAimDirs = new Vector3[RunStats.MaxWeaponSlots];
        private readonly bool[] _p2SlotShouldFire = new bool[RunStats.MaxWeaponSlots];
        private float _p2TrikimboTimer;
        private float _p2GoroRightTimer;
        private float _p2GoroLeftTimer;

        // Small Stackable Pickup passive timers
        private float _forkTickTimer;
        private float _partyPopperTimer;
        private float _mouseTrapTimer;

        // Wave K (Spec 036 / T-039): Shooting the Retro 90s Mall Jukebox triggers record-scratch track cycle!
        public event System.Action OnJukeboxShotHit;

        public void SetCoopPartner(CoopPartnerController partner)
        {
            _coopPartner = partner;
        }

        public int[] GetCurrentAutoTargetIds()
        {
            int count = 0;
            for (int i = 0; i < _slotAutoTargetIdx.Length; i++)
            {
                if (_slotAutoTargetIdx[i] >= 0) count++;
            }
            if (count == 0) return System.Array.Empty<int>();
            var ids = new int[count];
            int cursor = 0;
            for (int i = 0; i < _slotAutoTargetIdx.Length; i++)
            {
                if (_slotAutoTargetIdx[i] >= 0) ids[cursor++] = _slotAutoTargetIdx[i];
            }
            return ids;
        }

        public void Initialize(PlayerController player, RunStats stats, HordeManager horde, MallGenerator mall, GameDatabase db = null)
        {
            _player = player;
            _stats = stats;
            _horde = horde;
            _mall = mall;
            _db = db ?? GameDatabase.EnsureLoaded();
            _trikimboTimer = 0f;
            _goroRightTimer = 0f;
            _goroLeftTimer = 0f;
            _p2TrikimboTimer = 0f;
            _p2GoroRightTimer = 0f;
            _p2GoroLeftTimer = 0f;
            _burnTickAccum = 0f;
            _forkTickTimer = 0f;
            _partyPopperTimer = 2.5f;
            _mouseTrapTimer = 3.0f;
            _auraFlash = 0f;
            _nanoShieldPrevValue = stats != null ? stats.CurrentShield : 0f;
            _nanoShieldShockTimer = 0f;
            _p2NanoShieldPrevValue = 0f;
            _p2NanoShieldShockTimer = 0f;
            IsAnyWeaponFiring = false;
            for (int i = 0; i < RunStats.MaxWeaponSlots; i++)
            {
                _slotAutoTargetIdx[i] = -1;
                _slotAimDirs[i] = Vector3.forward;
                _slotShouldFire[i] = false;
                _p2WeaponTimers[i] = 0f;
                _p2SlotAutoTargetIdx[i] = -1;
                _p2SlotAimDirs[i] = Vector3.forward;
                _p2SlotShouldFire[i] = false;
            }

            for (int i = 0; i < MaxProjectiles; i++) _projs[i].Active = false;
            for (int i = 0; i < MaxFirePools; i++) _pools[i].Active = false;
            for (int i = 0; i < MaxBabies; i++) _babies[i].Active = false;
            for (int i = 0; i < MaxMouseTraps; i++) _traps[i].Active = false;
            for (int i = 0; i < MaxVfxPuffs; i++) _puffs[i].Active = false;
            for (int i = 0; i < MaxCasings; i++) _casings[i].Active = false;
            for (int i = 0; i < MaxExplosions; i++) _explosions[i].Active = false;
            for (int i = 0; i < _burnTimers.Length; i++) { _burnTimers[i] = 0f; _burnDps[i] = 0f; }

            if (_cubeMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
                _cylMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Cylinder);
                _headMesh = ProceduralOrganicMesh.GetMesh(OrganicMeshKind.Head);
                var shader = Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _projMat = new Material(shader);
                _projMat.enableInstancing = true;
                if (_projMat.HasProperty("_BevelSheen")) _projMat.SetFloat("_BevelSheen", 0.24f);
                _mpb = new MaterialPropertyBlock();
                _cylMpb = new MaterialPropertyBlock();
                _headMpb = new MaterialPropertyBlock();
            }
        }

        public void Tick(float dt)
        {
            if (_player == null || _stats == null) return;
            _orbitAngle += dt * 4.4f;
            if (_auraFlash > 0f) _auraFlash = Mathf.Max(0f, _auraFlash - dt * 3f);

            int weaponCount = Mathf.Min(_stats.Weapons.Count, RunStats.MaxWeaponSlots);

            // --- P1 (Host) Firing (skipped while P1 is downed in 2P Co-op) ---
            if (!_player.IsDowned)
            {
                ResolveWeaponTargeting();

                // Main Dual-Wielding Arms: Slot 0 = Right Hand, Slot 1 = Left Hand
                for (int i = 0; i < weaponCount; i++)
                {
                    var w = _stats.Weapons[i];
                    w.Timer -= dt;
                    if (w.Timer <= 0f && _slotShouldFire[i])
                    {
                        float cd = (w.Data.baseCooldown * w.CooldownMult) / Mathf.Max(0.25f, _stats.AttackSpeedMult);
                        w.Timer = Mathf.Max(0.06f, cd);
                        int armIdx = i == 0 ? PlayerController.ArmRightMain : PlayerController.ArmLeftMain;
                        FireWeapon(w, armIdx, _slotAimDirs[i], 1f, playSound: true, isPartner: false);
                    }
                }

                // Extra-Arm Firing: Guns Goro (4 Arms!) OR Guns Trikimbo (3rd Gut Arm!)
                if (_stats.HasGunsGoro)
                {
                    TickExtraArm(ref _goroRightTimer, _stats.GetGoroLowerRightTarget(), PlayerController.ArmGoroRight, _stats.ExtraArmDamageMult, dt);
                    TickExtraArm(ref _goroLeftTimer, _stats.GetGoroLowerLeftTarget(), PlayerController.ArmGoroLeft, _stats.ExtraArmDamageMult, dt);
                }
                else if (_stats.HasGunsTrikimbo)
                {
                    TickExtraArm(ref _trikimboTimer, _stats.GetTrikimboTarget(), PlayerController.ArmGutTrikimbo, _stats.ExtraArmDamageMult, dt);
                }
            }
            else
            {
                IsAnyWeaponFiring = false;
            }

            // --- P2 Support Partner Firing (live duplicates of shared 2W/4I weapons + Trikimbo/Goro arms!) ---
            if (_coopPartner != null && _coopPartner.IsActive && !_coopPartner.IsDowned)
            {
                ResolveP2WeaponTargeting();

                for (int i = 0; i < weaponCount; i++)
                {
                    var w = _stats.Weapons[i];
                    _p2WeaponTimers[i] -= dt;
                    if (_p2WeaponTimers[i] <= 0f && _p2SlotShouldFire[i])
                    {
                        float cd = (w.Data.baseCooldown * w.CooldownMult) / Mathf.Max(0.25f, _stats.AttackSpeedMult);
                        _p2WeaponTimers[i] = Mathf.Max(0.06f, cd);
                        int armIdx = i == 0 ? PlayerController.ArmRightMain : PlayerController.ArmLeftMain;
                        FireWeapon(w, armIdx, _p2SlotAimDirs[i], 1f, playSound: !IsAnyWeaponFiring, isPartner: true);
                    }
                }

                if (_stats.HasGunsGoro)
                {
                    TickP2ExtraArm(ref _p2GoroRightTimer, _stats.GetGoroLowerRightTarget(), PlayerController.ArmGoroRight, _stats.ExtraArmDamageMult, dt);
                    TickP2ExtraArm(ref _p2GoroLeftTimer, _stats.GetGoroLowerLeftTarget(), PlayerController.ArmGoroLeft, _stats.ExtraArmDamageMult, dt);
                }
                else if (_stats.HasGunsTrikimbo)
                {
                    TickP2ExtraArm(ref _p2TrikimboTimer, _stats.GetTrikimboTarget(), PlayerController.ArmGutTrikimbo, _stats.ExtraArmDamageMult, dt);
                }
            }

            UpdateBabyCompanions(dt);
            UpdatePickupPassives(dt);
            UpdateBurnDoTs(dt);
            UpdateProjectiles(dt);
            UpdateFirePools(dt);
            UpdateMouseTraps(dt);
            UpdateVfxPuffs(dt);
            UpdateShellCasings(dt);
            UpdateExplosions(dt);
            UpdateNanoTechShieldVfx(dt);
            RenderProjectiles();
        }

        private void UpdateNanoTechShieldVfx(float dt)
        {
            if (_nanoShieldShockTimer > 0f)
                _nanoShieldShockTimer = Mathf.Max(0f, _nanoShieldShockTimer - dt);
            if (_p2NanoShieldShockTimer > 0f)
                _p2NanoShieldShockTimer = Mathf.Max(0f, _p2NanoShieldShockTimer - dt);

            if (_stats == null || _stats.MaxShield <= 0f)
            {
                _nanoShieldPrevValue = 0f;
                _p2NanoShieldPrevValue = 0f;
                return;
            }

            if (_stats.CurrentShield < _nanoShieldPrevValue - 0.1f && _player != null)
            {
                _nanoShieldShockTimer = 0.36f;
                SpawnNanoTechContactShock(_player.transform.position);
            }
            _nanoShieldPrevValue = _stats.CurrentShield;

            if (_coopPartner != null && _coopPartner.IsActive)
            {
                if (_coopPartner.CurrentShield < _p2NanoShieldPrevValue - 0.1f)
                {
                    _p2NanoShieldShockTimer = 0.36f;
                    SpawnNanoTechContactShock(_coopPartner.transform.position);
                }
                _p2NanoShieldPrevValue = _coopPartner.CurrentShield;
            }
        }

        private void SpawnNanoTechContactShock(Vector3 pos)
        {
            SpawnRingEffect(pos + Vector3.up * 0.95f, 2.35f, 0.24f, new Color(0.84f, 0.99f, 1.00f), new Color(0.08f, 0.92f, 1.00f));
            for (int i = 0; i < 6; i++)
            {
                float ang = i * (Mathf.PI * 2f / 6f) + _orbitAngle;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0.35f, Mathf.Sin(ang));
                SpawnVfxPuff(pos + Vector3.up * 1.05f + dir * 1.15f, dir * 5.2f, 0.18f, 0.24f, new Color(0.32f, 0.98f, 1.00f), isSmoke: false, isEmber: true);
            }
        }

        private float GetWeaponEffectiveRange(EquippedWeapon w)
        {
            if (w == null || w.Data == null) return 0f;
            float size = w.Data.baseSize * w.SizeBonus * (_stats != null ? _stats.SizeMult : 1f);
            float hjMult = w.IsHackJob ? w.Data.hackJobRangeMult : 1f;
            switch (w.Data.behavior)
            {
                case WeaponBehaviorKind.MeleeArc:
                    return w.Data.baseRange * size;
                case WeaponBehaviorKind.FlameCone:
                    return w.Data.baseRange * size * hjMult;
                case WeaponBehaviorKind.DefensiveAura:
                    return w.Data.baseRange * size;
                default:
                    return w.Data.baseRange * hjMult;
            }
        }

        private static bool IsSingleTargetAutoSpreadEligible(EquippedWeapon w)
        {
            if (w == null || w.Data == null || w.Data.isAura) return false;
            bool hj = w.IsHackJob;
            int pierce = hj ? w.Data.hackJobPierce : w.Data.basePierce;
            float expRad = hj ? w.Data.hackJobExplosionRadius : w.Data.explosionRadius;
            if (pierce > 0 || expRad > 0.05f) return false;

            switch (w.Data.behavior)
            {
                case WeaponBehaviorKind.Pistol:
                case WeaponBehaviorKind.AutoRifle:
                case WeaponBehaviorKind.Smg:
                    return true;
                default:
                    return false;
            }
        }

        private void FindClosestTwoInCone(Vector3 origin, Vector3 facingXZ, float maxRange, float cosHalfAngle, out int closestIdx, out int secondIdx)
        {
            closestIdx = -1;
            secondIdx = -1;
            if (_horde == null) return;

            float bestSq = float.MaxValue;
            float secondSq = float.MaxValue;
            float cosThresh = cosHalfAngle - 0.001f;

            for (int i = 0; i < HordeManager.MaxZombies; i++)
            {
                if (!_horde.Zombies[i].Alive) continue;
                Vector3 zPos = _horde.Zombies[i].Position;
                if (Mathf.Abs(zPos.y - origin.y) > 3.2f) continue;

                float dx = zPos.x - origin.x;
                float dz = zPos.z - origin.z;
                float dSq = dx * dx + dz * dz;
                float effRange = maxRange + _horde.Zombies[i].Radius;
                if (dSq > effRange * effRange) continue;

                if (dSq > 0.0001f)
                {
                    float invDist = 1f / Mathf.Sqrt(dSq);
                    float dot = (dx * facingXZ.x + dz * facingXZ.z) * invDist;
                    if (dot < cosThresh) continue;
                }

                if (dSq < bestSq)
                {
                    secondSq = bestSq;
                    secondIdx = closestIdx;
                    bestSq = dSq;
                    closestIdx = i;
                }
                else if (dSq < secondSq)
                {
                    secondSq = dSq;
                    secondIdx = i;
                }
            }
        }

        private void ResolveWeaponTargeting()
        {
            ControlConfig cfg = _player.ControlCfg ?? (_db != null ? _db.Controls : null);

            Vector3 facingXZ = _player.FacingDirection;
            facingXZ.y = 0f;
            if (facingXZ.sqrMagnitude < 0.001f) facingXZ = Vector3.forward;
            facingXZ.Normalize();

            _player.ClearArmAimDirections();
            for (int i = 0; i < RunStats.MaxWeaponSlots; i++)
            {
                _slotAutoTargetIdx[i] = -1;
                _slotAimDirs[i] = facingXZ;
                _slotShouldFire[i] = false;
            }

            int weaponCount = Mathf.Min(_stats.Weapons.Count, RunStats.MaxWeaponSlots);

            // Always hide legacy floor auto-aim cone & reticle rings (Spec 023: ZERO crosshair / ZERO floor cone clutter!)
            _player.UpdateAutoConeVisual(0f, visible: false);
            _player.UpdateAutoTargetRings(false, Vector3.zero, 0.5f, false, Vector3.zero, 0.5f);

            // Holding LMB / RT fires straight ahead along facing direction (great for smashing storefront glass & shutters!)
            if (_player.IsManualTriggerHeld)
            {
                for (int i = 0; i < weaponCount; i++)
                {
                    _slotAimDirs[i] = facingXZ;
                    _slotShouldFire[i] = true;
                }
                _player.VisualFacingDirection = facingXZ;
                IsAnyWeaponFiring = weaponCount > 0;
                return;
            }

            // Clean effortless Auto-Fire in 180-deg forward cone (±autoConeHalfAngleDeg) ahead of facing direction!
            float halfAngleDeg = cfg != null ? cfg.autoConeHalfAngleDeg : 90f;
            float cosHalf = Mathf.Cos(Mathf.Clamp(halfAngleDeg, 1f, 180f) * Mathf.Deg2Rad);
            bool spreadTargets = cfg == null || cfg.autoSpreadTargets;

            Vector3 pPos = _player.transform.position;
            bool anyAutoLocked = false;

            for (int i = 0; i < weaponCount; i++)
            {
                var w = _stats.Weapons[i];
                float wRange = GetWeaponEffectiveRange(w);

                if (w.Data.isAura)
                {
                    _slotAutoTargetIdx[i] = -1;
                    _slotAimDirs[i] = facingXZ;
                    _slotShouldFire[i] = true;
                    continue;
                }

                FindClosestTwoInCone(pPos, facingXZ, wRange, cosHalf, out int c1, out int c2);
                int chosen = c1;

                if (i == 1 && spreadTargets && IsSingleTargetAutoSpreadEligible(w) &&
                    _slotAutoTargetIdx[0] >= 0 && chosen == _slotAutoTargetIdx[0] && c2 >= 0)
                {
                    chosen = c2;
                }

                if (chosen >= 0)
                {
                    _slotAutoTargetIdx[i] = chosen;
                    Vector3 toZ = _horde.Zombies[chosen].Position - pPos;
                    toZ.y = 0f;
                    Vector3 dir = toZ.sqrMagnitude > 0.0001f ? toZ.normalized : facingXZ;
                    _slotAimDirs[i] = dir;
                    _slotShouldFire[i] = true;
                    anyAutoLocked = true;
                    int armIdx = i == 0 ? PlayerController.ArmRightMain : PlayerController.ArmLeftMain;
                    _player.SetArmAimDirection(armIdx, dir);
                }
                else
                {
                    _slotAutoTargetIdx[i] = -1;
                    _slotAimDirs[i] = facingXZ;
                    _slotShouldFire[i] = false;
                }
            }

            // Mirror extra arms' visual aim directions to match their source weapon's target
            if (_stats.HasGunsGoro)
            {
                SyncExtraArmVisualAim(_stats.GetGoroLowerRightTarget(), PlayerController.ArmGoroRight);
                SyncExtraArmVisualAim(_stats.GetGoroLowerLeftTarget(), PlayerController.ArmGoroLeft);
            }
            else if (_stats.HasGunsTrikimbo)
            {
                SyncExtraArmVisualAim(_stats.GetTrikimboTarget(), PlayerController.ArmGutTrikimbo);
            }

            // Keep player body cleanly aligned with mouse-steer facing (arms swivel independently to targets)
            _player.VisualFacingDirection = facingXZ;
            IsAnyWeaponFiring = anyAutoLocked;
        }

        private int ResolveSlotIndexForWeapon(EquippedWeapon weapon)
        {
            if (weapon == null || _stats == null) return -1;
            int count = Mathf.Min(_stats.Weapons.Count, RunStats.MaxWeaponSlots);
            for (int i = 0; i < count; i++)
            {
                if (_stats.Weapons[i] == weapon) return i;
            }
            return -1;
        }

        private void SyncExtraArmVisualAim(EquippedWeapon copiedWeapon, int armIndex)
        {
            int srcSlot = ResolveSlotIndexForWeapon(copiedWeapon);
            if (srcSlot >= 0 && _slotAutoTargetIdx[srcSlot] >= 0)
            {
                _player.SetArmAimDirection(armIndex, _slotAimDirs[srcSlot]);
            }
        }

        private void ResolveP2WeaponTargeting()
        {
            if (_coopPartner == null) return;
            ControlConfig cfg = _player != null && _player.ControlCfg != null ? _player.ControlCfg : (_db != null ? _db.Controls : null);

            Vector3 facingXZ = _coopPartner.FacingDirection;
            facingXZ.y = 0f;
            if (facingXZ.sqrMagnitude < 0.001f) facingXZ = Vector3.forward;
            facingXZ.Normalize();

            _coopPartner.ClearArmAimDirections();
            for (int i = 0; i < RunStats.MaxWeaponSlots; i++)
            {
                _p2SlotAutoTargetIdx[i] = -1;
                _p2SlotAimDirs[i] = facingXZ;
                _p2SlotShouldFire[i] = false;
            }

            int weaponCount = Mathf.Min(_stats.Weapons.Count, RunStats.MaxWeaponSlots);
            if (_coopPartner.IsManualTriggerHeld)
            {
                for (int i = 0; i < weaponCount; i++)
                {
                    _p2SlotAimDirs[i] = facingXZ;
                    _p2SlotShouldFire[i] = true;
                }
                _coopPartner.VisualFacingDirection = facingXZ;
                return;
            }

            float halfAngleDeg = cfg != null ? cfg.autoConeHalfAngleDeg : 90f;
            float cosHalf = Mathf.Cos(Mathf.Clamp(halfAngleDeg, 1f, 180f) * Mathf.Deg2Rad);
            bool spreadTargets = cfg == null || cfg.autoSpreadTargets;
            Vector3 p2Pos = _coopPartner.transform.position;

            for (int i = 0; i < weaponCount; i++)
            {
                var w = _stats.Weapons[i];
                float wRange = GetWeaponEffectiveRange(w);
                if (w.Data.isAura)
                {
                    _p2SlotAutoTargetIdx[i] = -1;
                    _p2SlotAimDirs[i] = facingXZ;
                    _p2SlotShouldFire[i] = true;
                    continue;
                }

                FindClosestTwoInCone(p2Pos, facingXZ, wRange, cosHalf, out int c1, out int c2);
                int chosen = c1;
                if (i == 1 && spreadTargets && IsSingleTargetAutoSpreadEligible(w) &&
                    _p2SlotAutoTargetIdx[0] >= 0 && chosen == _p2SlotAutoTargetIdx[0] && c2 >= 0)
                {
                    chosen = c2;
                }

                if (chosen >= 0)
                {
                    _p2SlotAutoTargetIdx[i] = chosen;
                    Vector3 toZ = _horde.Zombies[chosen].Position - p2Pos;
                    toZ.y = 0f;
                    Vector3 dir = toZ.sqrMagnitude > 0.0001f ? toZ.normalized : facingXZ;
                    _p2SlotAimDirs[i] = dir;
                    _p2SlotShouldFire[i] = true;
                    int armIdx = i == 0 ? PlayerController.ArmRightMain : PlayerController.ArmLeftMain;
                    _coopPartner.SetArmAimDirection(armIdx, dir);
                }
                else
                {
                    _p2SlotAutoTargetIdx[i] = -1;
                    _p2SlotAimDirs[i] = facingXZ;
                    _p2SlotShouldFire[i] = false;
                }
            }

            if (_stats.HasGunsGoro)
            {
                SyncP2ExtraArmVisualAim(_stats.GetGoroLowerRightTarget(), PlayerController.ArmGoroRight);
                SyncP2ExtraArmVisualAim(_stats.GetGoroLowerLeftTarget(), PlayerController.ArmGoroLeft);
            }
            else if (_stats.HasGunsTrikimbo)
            {
                SyncP2ExtraArmVisualAim(_stats.GetTrikimboTarget(), PlayerController.ArmGutTrikimbo);
            }

            _coopPartner.VisualFacingDirection = facingXZ;
        }

        private void SyncP2ExtraArmVisualAim(EquippedWeapon copiedWeapon, int armIndex)
        {
            if (_coopPartner == null) return;
            int srcSlot = ResolveSlotIndexForWeapon(copiedWeapon);
            if (srcSlot >= 0 && _p2SlotAutoTargetIdx[srcSlot] >= 0)
            {
                _coopPartner.SetArmAimDirection(armIndex, _p2SlotAimDirs[srcSlot]);
            }
        }

        private void TickP2ExtraArm(ref float timer, EquippedWeapon copiedWeapon, int armIndex, float damageScale, float dt)
        {
            if (copiedWeapon == null || _coopPartner == null) return;
            timer -= dt;
            int srcSlot = ResolveSlotIndexForWeapon(copiedWeapon);
            bool shouldFire = srcSlot >= 0 ? _p2SlotShouldFire[srcSlot] : (_coopPartner.IsFiring || copiedWeapon.Data.isAura);
            Vector3 fireDir = srcSlot >= 0 ? _p2SlotAimDirs[srcSlot] : _coopPartner.AimDirection;

            if (timer <= 0f && shouldFire)
            {
                float cd = (copiedWeapon.Data.baseCooldown * copiedWeapon.CooldownMult) / Mathf.Max(0.25f, _stats.AttackSpeedMult);
                timer = Mathf.Max(0.06f, cd);
                FireWeapon(copiedWeapon, armIndex, fireDir, damageScale, playSound: false, isPartner: true);
            }
        }

        private void TickExtraArm(ref float timer, EquippedWeapon copiedWeapon, int armIndex, float damageScale, float dt)
        {
            if (copiedWeapon == null) return;
            timer -= dt;
            int srcSlot = ResolveSlotIndexForWeapon(copiedWeapon);
            bool shouldFire = srcSlot >= 0 ? _slotShouldFire[srcSlot] : (_player.IsFiring || copiedWeapon.Data.isAura);
            Vector3 fireDir = srcSlot >= 0 ? _slotAimDirs[srcSlot] : _player.AimDirection;

            if (timer <= 0f && shouldFire)
            {
                float cd = (copiedWeapon.Data.baseCooldown * copiedWeapon.CooldownMult) / Mathf.Max(0.25f, _stats.AttackSpeedMult);
                timer = Mathf.Max(0.06f, cd);
                FireWeapon(copiedWeapon, armIndex, fireDir, damageScale, playSound: false, isPartner: false);
            }
        }

        private void TriggerShooterArmFlash(bool isPartner, int armIndex, Color flashCol, WeaponId weaponId = WeaponId.Pistol, bool isHackJob = false, int comboStep = 0)
        {
            if (isPartner && _coopPartner != null) _coopPartner.TriggerArmMuzzleFlash(armIndex, flashCol, weaponId, isHackJob, comboStep);
            else _player?.TriggerArmMuzzleFlash(armIndex, flashCol, weaponId, isHackJob, comboStep);
        }

        private void FireWeapon(EquippedWeapon w, int armIndex, Vector3 fireDir, float damageScale = 1f, bool playSound = true, bool isPartner = false)
        {
            bool useP2 = isPartner && _coopPartner != null;
            Vector3 origin = useP2 ? _coopPartner.GetArmBarrelWorldPosition(armIndex) : _player.GetArmBarrelWorldPosition(armIndex);
            Vector3 shooterPos = useP2 ? _coopPartner.transform.position : _player.transform.position;
            float floor2Y = _mall != null ? _mall.Floor2Y : 14.5f;
            float dmg = w.Data.baseDamage * w.DamageBonus * damageScale;
            float size = w.Data.baseSize * w.SizeBonus * _stats.SizeMult;
            int count = Mathf.Max(1, w.Data.baseProjectiles + w.BonusProjectiles + _stats.BonusProjectiles);
            bool hj = w.IsHackJob;
            Color col = w.ActiveColor;

            Vector3 aimDir = fireDir;
            aimDir.y = 0f;
            if (aimDir.sqrMagnitude < 0.001f) aimDir = Vector3.forward;
            aimDir.Normalize();
            Vector3 aimRight = new Vector3(aimDir.z, 0f, -aimDir.x);

            switch (w.Data.behavior)
            {
                case WeaponBehaviorKind.DefensiveAura:
                {
                    // Chastity Belt: close-range damaging iron ring + heavy knockback of touchers
                    float radius = w.Data.baseRange * size;
                    _auraLastRadius = radius;
                    _horde.DamageInRadius(shooterPos, radius, dmg, w.Data.baseKnockback, true, ZombieDamageFlags.Melee, shooterPos.y);
                    TryDamageShutter(shooterPos, radius, dmg);
                    _mall?.ApplyPhysicsPropImpulse(shooterPos, Vector3.forward * 10.5f, radius, verticalBoost: 4.5f, torqueScale: 1.35f, radial: true);
                    TriggerShooterArmFlash(useP2, armIndex, col, w.Data.id, hj);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, hj);
                    if (!useP2) _auraFlash = 1f;
                    break;
                }

                case WeaponBehaviorKind.Shotgun:
                {
                    // Base: 6-pellet buckshot cone | HackJob: Dragon's Breath Shotgun (bright golden-orange flame cone + trailing cinder sparks + floor scorch shimmer!)
                    Color flashCol = hj ? new Color(1.00f, 0.56f, 0.12f) : new Color(1.00f, 0.72f, 0.18f);
                    TriggerShooterArmFlash(useP2, armIndex, flashCol, w.Data.id, hj);
                    _player.TriggerCombatFlashLight(origin, flashCol, hj ? 7.2f : 5.2f, hj ? 14.5f : 12.0f, hj ? 0.13f : 0.095f);
                    EjectShellCasing(origin - aimDir * 0.25f, aimRight, isShotgunHull: true, isRifle: false);
                    SpawnVfxPuff(origin + aimDir * 0.28f, aimDir * 4.2f + Vector3.up * 0.8f, hj ? 0.62f : 0.38f, 0.16f, hj ? new Color(1.00f, 0.62f, 0.14f) : new Color(1.00f, 0.92f, 0.62f));
                    // Lingering wispy gunsmoke puffs on Shotgun fire + bright golden-orange Dragon's Breath ember cone!
                    SpawnGunsmokeBurst(origin + aimDir * 0.34f, aimDir, count: hj ? 4 : 3);
                    if (hj)
                    {
                        SpawnEmberBurst(origin + aimDir * 0.48f, aimDir, count: 10, cyanAccent: false);
                        for (int f = -1; f <= 1; f++)
                        {
                            Vector3 fDir = Quaternion.Euler(0f, f * 18f, 0f) * aimDir;
                            SpawnVfxPuff(origin + fDir * 0.65f, fDir * 11.5f + Vector3.up * 0.35f, 0.44f * size, 0.22f,
                                f == 0 ? new Color(1.00f, 0.86f, 0.24f) : new Color(1.00f, 0.48f, 0.08f));
                        }
                    }
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, hj);
                    int pellets = hj ? count + 2 : count;
                    float spread = hj ? w.Data.hackJobSpreadAngle : w.Data.spreadAngle;
                    float speed = w.Data.baseProjectileSpeed * (hj ? w.Data.hackJobProjectileSpeedMult : 1f);
                    float life = (w.Data.baseRange * (hj ? w.Data.hackJobRangeMult : 1f)) / Mathf.Max(1f, speed);
                    int pierce = hj ? w.Data.hackJobPierce : w.Data.basePierce;
                    Color tracerCol = hj ? new Color(1.00f, 0.54f, 0.10f) : new Color(1.00f, 0.86f, 0.30f);

                    for (int i = 0; i < pellets; i++)
                    {
                        float t = pellets > 1 ? (i / (float)(pellets - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, t * spread + UnityEngine.Random.Range(-3.2f, 3.2f), 0f) * aimDir;
                        Color pelletCol = hj && (i % 2 == 0) ? new Color(1.00f, 0.78f, 0.18f) : tracerCol;
                        SpawnProj(w.Data.id, hj, origin, dir * speed, dmg, w.Data.baseKnockback,
                            (hj ? 0.42f : 0.25f) * size, life, 0, pierce,
                            isLobbed: false, isExplosive: false, expRad: 0f,
                            spawnsFire: hj, appliesBurn: hj, burnDps: w.Data.hackJobBurnDps, burnDur: w.Data.hackJobBurnDuration,
                            starBurst: false, starCount: 0, isStar: false, col: pelletCol, shooterY: shooterPos.y);
                    }
                    break;
                }

                case WeaponBehaviorKind.Pistol:
                {
                    // Base: fast accurate single shot | HackJob: Pistol +PP (oversized pulsing magma-orange fireball + rising dark smoke rings!)
                    Color flashCol = hj ? new Color(1.00f, 0.44f, 0.08f) : new Color(1.00f, 0.80f, 0.22f);
                    TriggerShooterArmFlash(useP2, armIndex, flashCol, w.Data.id, hj);
                    if (hj)
                    {
                        _player.TriggerCombatFlashLight(origin, flashCol, 6.4f, 13.5f, 0.12f);
                        SpawnEmberBurst(origin + aimDir * 0.34f, aimDir, count: 6, cyanAccent: false);
                        SpawnVfxPuff(origin + aimDir * 0.26f, aimDir * 2.2f + Vector3.up * 1.4f, 0.32f, 0.48f, new Color(0.24f, 0.22f, 0.26f, 0.85f), isSmoke: true, isEmber: false);
                    }
                    EjectShellCasing(origin - aimDir * 0.20f, aimRight, isShotgunHull: false, isRifle: false);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, hj);
                    float speed = w.Data.baseProjectileSpeed * (hj ? w.Data.hackJobProjectileSpeedMult : 1f);
                    float life = (w.Data.baseRange * (hj ? w.Data.hackJobRangeMult : 1f)) / Mathf.Max(1f, speed);
                    Color tracerCol = hj ? new Color(1.00f, 0.40f, 0.06f) : new Color(1.00f, 0.90f, 0.36f);
                    float bobExpMult = (_stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob) ? 1.25f : 1f;

                    for (int i = 0; i < count; i++)
                    {
                        float fan = (i - (count - 1) * 0.5f) * (hj ? 8f : 4f);
                        float jitter = UnityEngine.Random.Range(-w.Data.spreadAngle, w.Data.spreadAngle);
                        Vector3 dir = Quaternion.Euler(0f, fan + jitter, 0f) * aimDir;
                        SpawnProj(w.Data.id, hj, origin, dir * speed, dmg, w.Data.baseKnockback * (hj ? 1.5f : 1f),
                            (hj ? 0.70f : 0.22f) * size, life, 0, w.Data.basePierce,
                            isLobbed: false, isExplosive: hj, expRad: hj ? w.Data.hackJobExplosionRadius * size * bobExpMult : 0f,
                            spawnsFire: hj, appliesBurn: hj, burnDps: w.Data.hackJobBurnDps, burnDur: w.Data.hackJobBurnDuration,
                            starBurst: false, starCount: 0, isStar: false, col: tracerCol, shooterY: shooterPos.y);
                    }
                    break;
                }

                case WeaponBehaviorKind.MeleeArc:
                {
                    // Brass Knuckles: short-range, high-DPS 3-hit melee punch combo sweeping an arc in front!
                    w.BarrelToggle = (w.BarrelToggle + 1) % 3;
                    bool isFinisher = (w.BarrelToggle == 2);
                    float comboDmg = dmg * (isFinisher ? 1.45f : 1.0f);
                    float comboKb = w.Data.baseKnockback * (isFinisher ? 1.45f : 1.0f);
                    float reach = w.Data.baseRange * size * (isFinisher ? 1.15f : 1.0f);
                    float halfConeCos = Mathf.Cos(w.Data.spreadAngle * 0.5f * Mathf.Deg2Rad);

                    TriggerShooterArmFlash(useP2, armIndex, col, w.Data.id, hj, w.BarrelToggle);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, isFinisher);

                    Vector3 pPos = shooterPos;
                    for (int zIdx = 0; zIdx < HordeManager.MaxZombies; zIdx++)
                    {
                        if (!_horde.Zombies[zIdx].Alive) continue;
                        Vector3 zPos = _horde.Zombies[zIdx].Position;
                        if (Mathf.Abs(zPos.y - pPos.y) > 2.4f) continue;
                        Vector3 toZ = zPos - pPos;
                        toZ.y = 0f;
                        float dSq = toZ.sqrMagnitude;
                        float effReach = reach + _horde.Zombies[zIdx].Radius;
                        if (dSq > effReach * effReach) continue;

                        if (dSq < 1.1f * 1.1f || Vector3.Dot(toZ.normalized, aimDir) >= halfConeCos)
                        {
                            Vector3 kbVec = (dSq > 0.01f ? toZ.normalized : aimDir) * comboKb;
                            float effDmg = ApplyHighGroundBonus(comboDmg, pPos.y, zPos.y, floor2Y, out bool isHighGround);
                            _horde.DamageZombie(zIdx, effDmg, kbVec, canProcItems: true, damageFlags: ZombieDamageFlags.Melee, impactOrigin: pPos, isHighGround: isHighGround);
                        }
                    }

                    // Also punch destructible shutters & smash mall destructible props in melee reach!
                    TryDamageShutter(pPos + aimDir * (reach * 0.55f), reach * 0.65f, comboDmg);
                    _mall?.ApplyPhysicsPropImpulse(pPos + aimDir * (reach * 0.50f), aimDir * (comboKb * 1.1f), reach * 0.72f, verticalBoost: 4.2f, torqueScale: 1.4f, radial: false);

                    // Golden punch-arc visual puffs sweeping across the melee arc
                    int arcSteps = isFinisher ? 7 : 5;
                    for (int s = 0; s < arcSteps; s++)
                    {
                        float f = arcSteps > 1 ? (s / (float)(arcSteps - 1) - 0.5f) : 0f;
                        Vector3 pDir = Quaternion.Euler(0f, f * w.Data.spreadAngle * 0.85f, 0f) * aimDir;
                        Vector3 puffPos = pPos + Vector3.up * 1.05f + pDir * (reach * (isFinisher ? 0.72f : 0.62f));
                        SpawnVfxPuff(puffPos, pDir * 5.5f, isFinisher ? 0.52f : 0.36f, 0.14f, col);
                    }
                    break;
                }

                case WeaponBehaviorKind.Sniper:
                {
                    // Base: slow huge dmg pierces 1 | HackJob: Double Barrel Barrette (alternating heavy brass-gold rail tracers + bright twin muzzle flashes!)
                    Vector3 barrelOrigin = origin;
                    if (hj)
                    {
                        w.BarrelToggle = (w.BarrelToggle + 1) & 1;
                        float side = w.BarrelToggle == 0 ? 0.24f : -0.24f;
                        barrelOrigin += aimRight * side;
                    }

                    Color flashCol = hj ? new Color(1.00f, 0.86f, 0.24f) : new Color(0.76f, 0.96f, 1.00f);
                    TriggerShooterArmFlash(useP2, armIndex, flashCol, w.Data.id, hj);
                    _player.TriggerCombatFlashLight(barrelOrigin, flashCol, hj ? 6.8f : 5.4f, hj ? 14.5f : 12.0f, 0.11f);
                    EjectShellCasing(barrelOrigin - aimDir * 0.35f, aimRight, isShotgunHull: false, isRifle: true);
                    SpawnVfxPuff(barrelOrigin + aimDir * 0.38f, aimDir * 6.4f, hj ? 0.56f : 0.38f, 0.16f, hj ? new Color(1.00f, 0.90f, 0.36f) : new Color(0.84f, 0.98f, 1.00f));
                    if (hj)
                    {
                        // Twin muzzle flash accent spark on the alternating barrel lip
                        SpawnVfxPuff(barrelOrigin + aimDir * 0.72f, aimDir * 9.5f, 0.30f, 0.12f, new Color(1.00f, 0.98f, 0.80f));
                    }
                    // Lingering wispy gunsmoke on high-caliber Sniper blast!
                    SpawnGunsmokeBurst(barrelOrigin + aimDir * 0.42f, aimDir, count: 3);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, hj);

                    float speed = w.Data.baseProjectileSpeed * (hj ? w.Data.hackJobProjectileSpeedMult : 1f);
                    float life = (w.Data.baseRange * (hj ? w.Data.hackJobRangeMult : 1f)) / Mathf.Max(1f, speed);
                    int pierce = hj ? w.Data.hackJobPierce : w.Data.basePierce;
                    Color railCol = hj ? new Color(1.00f, 0.84f, 0.22f) : new Color(0.82f, 0.98f, 1.00f);

                    for (int i = 0; i < count; i++)
                    {
                        float fan = (i - (count - 1) * 0.5f) * 3.5f;
                        Vector3 dir = Quaternion.Euler(0f, fan, 0f) * aimDir;
                        SpawnProj(w.Data.id, hj, barrelOrigin, dir * speed, dmg, w.Data.baseKnockback * (hj ? 1.25f : 1f),
                            (hj ? 0.42f : 0.28f) * size, life, 0, pierce,
                            isLobbed: false, isExplosive: false, expRad: 0f,
                            spawnsFire: false, appliesBurn: false, burnDps: 0f, burnDur: 0f,
                            starBurst: false, starCount: 0, isStar: false, col: railCol, shooterY: shooterPos.y);
                    }
                    break;
                }

                case WeaponBehaviorKind.AutoRifle:
                {
                    // AR: medium-rate steady full-auto
                    TriggerShooterArmFlash(useP2, armIndex, new Color(1.00f, 0.80f, 0.22f), w.Data.id, false);
                    EjectShellCasing(origin - aimDir * 0.26f, aimRight, isShotgunHull: false, isRifle: true);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, false);
                    float speed = w.Data.baseProjectileSpeed;
                    float life = w.Data.baseRange / Mathf.Max(1f, speed);
                    Color tracerCol = new Color(1.00f, 0.88f, 0.34f);

                    for (int i = 0; i < count; i++)
                    {
                        float fan = (i - (count - 1) * 0.5f) * 4.5f;
                        float jitter = UnityEngine.Random.Range(-w.Data.spreadAngle, w.Data.spreadAngle);
                        Vector3 dir = Quaternion.Euler(0f, fan + jitter, 0f) * aimDir;
                        SpawnProj(w.Data.id, false, origin, dir * speed, dmg, w.Data.baseKnockback,
                            0.24f * size, life, 0, w.Data.basePierce,
                            isLobbed: false, isExplosive: false, expRad: 0f,
                            spawnsFire: false, appliesBurn: false, burnDps: 0f, burnDur: 0f,
                            starBurst: false, starCount: 0, isStar: false, col: tracerCol, shooterY: shooterPos.y);
                    }
                    break;
                }

                case WeaponBehaviorKind.Smg:
                {
                    // SMG: very fast, low dmg, wild spread
                    TriggerShooterArmFlash(useP2, armIndex, new Color(1.00f, 0.86f, 0.28f), w.Data.id, false);
                    EjectShellCasing(origin - aimDir * 0.20f, aimRight, isShotgunHull: false, isRifle: false);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, false);
                    float speed = w.Data.baseProjectileSpeed;
                    float life = w.Data.baseRange / Mathf.Max(1f, speed);
                    Color tracerCol = new Color(1.00f, 0.90f, 0.32f);

                    for (int i = 0; i < count; i++)
                    {
                        float fan = (i - (count - 1) * 0.5f) * 5.0f;
                        float jitter = UnityEngine.Random.Range(-w.Data.spreadAngle, w.Data.spreadAngle);
                        Vector3 dir = Quaternion.Euler(0f, fan + jitter, 0f) * aimDir;
                        SpawnProj(w.Data.id, false, origin, dir * speed, dmg, w.Data.baseKnockback,
                            0.20f * size, life, 0, w.Data.basePierce,
                            isLobbed: false, isExplosive: false, expRad: 0f,
                            spawnsFire: false, appliesBurn: false, burnDps: 0f, burnDur: 0f,
                            starBurst: false, starCount: 0, isStar: false, col: tracerCol, shooterY: shooterPos.y);
                    }
                    break;
                }

                case WeaponBehaviorKind.GrenadeLauncher:
                {
                    // Base: lobbed AoE grenade | HackJob: Metal of Honor (olive-green China Lake grenades -> spinning silver shuriken bursts!)
                    Color flashCol = hj ? new Color(1.00f, 0.82f, 0.24f) : new Color(1.00f, 0.62f, 0.14f);
                    Color grenadeCol = hj ? new Color(0.36f, 0.56f, 0.22f) : col;
                    TriggerShooterArmFlash(useP2, armIndex, flashCol, w.Data.id, hj);
                    _player.TriggerCombatFlashLight(origin, flashCol, 5.8f, 12.5f, 0.105f);
                    // Lingering wispy propellant smoke cloud on Grenade Launcher thump!
                    SpawnGunsmokeBurst(origin + aimDir * 0.35f, aimDir, count: 4);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, hj);
                    float speed = w.Data.baseProjectileSpeed * (hj ? w.Data.hackJobProjectileSpeedMult : 1f);
                    float bobExpMult = (_stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob) ? 1.25f : 1f;
                    float expRad = (hj ? w.Data.hackJobExplosionRadius : w.Data.explosionRadius) * size * bobExpMult;

                    for (int i = 0; i < count; i++)
                    {
                        float fan = (i - (count - 1) * 0.5f) * 14f + UnityEngine.Random.Range(-w.Data.spreadAngle, w.Data.spreadAngle);
                        Vector3 dir = Quaternion.Euler(0f, fan, 0f) * aimDir;
                        Vector3 vel = dir * speed + Vector3.up * 7.6f;
                        SpawnProj(w.Data.id, hj, origin, vel, dmg, w.Data.baseKnockback,
                            (hj ? 0.46f : 0.36f) * size, 1.35f, 0, 0,
                            isLobbed: true, isExplosive: true, expRad: expRad,
                            spawnsFire: false, appliesBurn: false, burnDps: 0f, burnDur: 0f,
                            starBurst: hj, starCount: hj ? w.Data.hackJobStarBurstCount : 0, isStar: false, col: grenadeCol, shooterY: shooterPos.y);
                    }
                    break;
                }

                case WeaponBehaviorKind.FlameCone:
                {
                    // Base: short cone continuous burn DoT | HackJob: Horde Hoover (swirling blue-and-orange vortex suction ribbons!)
                    Color flashCol = hj ? new Color(0.28f, 0.86f, 1.00f) : new Color(1.00f, 0.52f, 0.12f);
                    TriggerShooterArmFlash(useP2, armIndex, col, w.Data.id, hj);
                    if (playSound) AudioSynth.Instance?.PlayWeaponShot(w.Data.id, hj);
                    _player.TriggerCombatFlashLight(origin + aimDir * 0.7f, flashCol, 5.4f, 12.2f, 0.10f);
                    float range = w.Data.baseRange * size * (hj ? w.Data.hackJobRangeMult : 1f);
                    float coneAngle = hj ? w.Data.hackJobSpreadAngle : w.Data.spreadAngle;
                    float halfConeCos = Mathf.Cos(coneAngle * 0.5f * Mathf.Deg2Rad);
                    float burnDps = (hj ? w.Data.hackJobBurnDps : w.Data.burnDps) * w.DamageBonus * damageScale;
                    float burnDur = hj ? w.Data.hackJobBurnDuration : w.Data.burnDuration;

                    Vector3 pPos = shooterPos;
                    for (int zIdx = 0; zIdx < HordeManager.MaxZombies; zIdx++)
                    {
                        if (!_horde.Zombies[zIdx].Alive) continue;
                        Vector3 zPos = _horde.Zombies[zIdx].Position;
                        if (Mathf.Abs(zPos.y - pPos.y) > 2.6f) continue;

                        Vector3 toZ = zPos - pPos;
                        toZ.y = 0f;
                        float dist = toZ.magnitude;
                        if (dist > range + _horde.Zombies[zIdx].Radius) continue;

                        Vector3 dirToZ = dist > 0.01f ? toZ / dist : aimDir;
                        if (dist < 1.3f || Vector3.Dot(dirToZ, aimDir) >= halfConeCos)
                        {
                            // Apply direct flame hit + continuous burn DoT
                            Vector3 kbVec = hj ? Vector3.zero : dirToZ * w.Data.baseKnockback;
                            float effDmg = ApplyHighGroundBonus(dmg, pPos.y, zPos.y, floor2Y, out bool isHighGround);
                            _horde.DamageZombie(zIdx, effDmg, kbVec, canProcItems: true, damageFlags: ZombieDamageFlags.Flame, impactOrigin: pPos, isHighGround: isHighGround);
                            ApplyBurn(zIdx, burnDps, burnDur);

                            // Horde Hoover: PULL zombies toward player while torching them (stop short at ~2.2u so no cheap tele-hit)
                            if (hj && dist > 2.2f)
                            {
                                float pullResist = _horde.Zombies[zIdx].IsBoss ? 0.25f : 1f;
                                Vector3 pullVec = -dirToZ * (w.Data.hackJobPullStrength * pullResist);
                                _horde.Zombies[zIdx].KnockVel = Vector3.Lerp(_horde.Zombies[zIdx].KnockVel, pullVec, 0.55f);
                            }
                        }
                    }

                    // Flame cone also scorches destructible store shutters & pushes/vacuums mall physics props!
                    TryDamageShutter(pPos + aimDir * (range * 0.52f), range * 0.45f, dmg);
                    _mall?.ApplyPhysicsPropImpulse(pPos + aimDir * (range * 0.50f), (hj ? -aimDir * 4.5f : aimDir * 2.8f), range * 0.48f, verticalBoost: 1.2f, torqueScale: 0.7f, radial: false, playAudio: false);

                    // Visual flame / swirling blue-and-orange vortex suction ribbons spiraling inward!
                    int puffs = hj ? 7 : 4;
                    for (int p = 0; p < puffs; p++)
                    {
                        float spread = UnityEngine.Random.Range(-coneAngle * 0.48f, coneAngle * 0.48f);
                        Vector3 pDir = Quaternion.Euler(0f, spread, 0f) * aimDir;
                        if (hj)
                        {
                            float ribbonDist = UnityEngine.Random.Range(range * 0.35f, range * 0.95f);
                            Vector3 tangent = Vector3.Cross(Vector3.up, pDir);
                            float swirlSign = (p % 2 == 0) ? 1f : -1f;
                            Vector3 startPos = origin + pDir * ribbonDist + Vector3.up * UnityEngine.Random.Range(-0.22f, 0.45f);
                            Vector3 swirlVel = -pDir * 15.5f + tangent * (swirlSign * 6.8f);
                            Color ribbonCol = (p % 2 == 0)
                                ? new Color(0.24f, 0.82f, 1.00f, 0.82f)
                                : new Color(1.00f, 0.52f, 0.12f, 0.85f);
                            SpawnVfxPuff(startPos, swirlVel, 0.36f * size, 0.26f, ribbonCol);
                        }
                        else
                        {
                            Color flameCol = UnityEngine.Random.value < 0.5f ? new Color(1.00f, 0.42f, 0.08f) : new Color(1.00f, 0.78f, 0.16f);
                            SpawnVfxPuff(origin + pDir * 0.4f, pDir * (range * 2.2f), 0.44f * size, 0.26f, flameCol);
                        }
                    }
                    SpawnEmberBurst(origin + aimDir * 0.65f, aimDir, count: hj ? 6 : 4, cyanAccent: hj);
                    break;
                }
            }
        }

        private void ApplyBurn(int zombieIdx, float dps, float duration)
        {
            if (zombieIdx < 0 || zombieIdx >= _burnTimers.Length) return;
            _burnTimers[zombieIdx] = Mathf.Max(_burnTimers[zombieIdx], duration);
            _burnDps[zombieIdx] = Mathf.Max(_burnDps[zombieIdx], dps);
        }

        private void UpdateBurnDoTs(float dt)
        {
            _burnTickAccum += dt;
            if (_burnTickAccum < 0.25f) return;
            float step = _burnTickAccum;
            _burnTickAccum = 0f;

            for (int i = 0; i < HordeManager.MaxZombies; i++)
            {
                if (_burnTimers[i] <= 0f) continue;
                if (!_horde.Zombies[i].Alive)
                {
                    _burnTimers[i] = 0f;
                    continue;
                }
                _burnTimers[i] -= step;
                _horde.DamageZombie(i, _burnDps[i] * step, Vector3.zero, canProcItems: false, damageFlags: ZombieDamageFlags.Flame);
            }
        }

        private void UpdateBabyCompanions(float dt)
        {
            int desired = _stats.HasGodsGift ? Mathf.Clamp(_stats.GodsGiftBabyCount, 0, MaxBabies) : 0;
            Vector3 pPos = _player.transform.position;

            // Spawn any newly unlocked independent diaper babies right beside the player
            for (int i = 0; i < desired; i++)
            {
                if (!_babies[i].Active)
                {
                    float ang = i * (Mathf.PI * 2f / Mathf.Max(1, desired)) + 0.6f;
                    Vector3 startPos = pPos + new Vector3(Mathf.Cos(ang) * 2.0f, 0f, Mathf.Sin(ang) * 2.0f);
                    if (_mall != null)
                    {
                        Vector2 safeXZ = _mall.ResolveWallsXZ(startPos.x, startPos.z, 0.45f, pPos.y);
                        float safeY = _mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, pPos.y);
                        startPos = new Vector3(safeXZ.x, safeY, safeXZ.y);
                    }
                    _babies[i] = new BabyCompanion
                    {
                        Active = true,
                        Position = startPos,
                        AimYaw = 0f,
                        CrawlPhase = i * 1.7f,
                        FireTimer = 0.35f + i * 0.25f
                    };
                }
            }
            for (int i = desired; i < MaxBabies; i++)
            {
                _babies[i].Active = false;
            }

            if (desired <= 0) return;

            float crawlSpeed = Mathf.Max(1.5f, _stats.GodsGiftCrawlSpeed);
            float baseCd = Mathf.Max(0.25f, _stats.GodsGiftCooldown / Mathf.Max(0.25f, _stats.AttackSpeedMult));

            for (int i = 0; i < desired; i++)
            {
                ref var b = ref _babies[i];
                if (!b.Active) continue;

                // Each baby follows its own slight radial slot behind/around the player so multiples spread out cleanly
                float slotAngle = i * (Mathf.PI * 2f / desired) + 2.35f;
                Vector3 desiredSpot = pPos + new Vector3(Mathf.Cos(slotAngle) * 2.4f, 0f, Mathf.Sin(slotAngle) * 2.4f);
                Vector3 toTarget = desiredSpot - b.Position;
                Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
                float dist = flatToTarget.magnitude;

                // Catch-up warp if baby got left very far away (e.g. player jumped off 2F balcony)
                if (dist > 26f || Mathf.Abs(pPos.y - b.Position.y) > 7.5f)
                {
                    Vector3 warpPos = desiredSpot;
                    if (_mall != null)
                    {
                        Vector2 safeXZ = _mall.ResolveWallsXZ(warpPos.x, warpPos.z, 0.45f, pPos.y);
                        float safeY = _mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, pPos.y);
                        warpPos = new Vector3(safeXZ.x, safeY, safeXZ.y);
                    }
                    b.Position = warpPos;
                }
                else if (dist > 0.65f)
                {
                    Vector3 dir = flatToTarget / dist;
                    float step = Mathf.Min(dist, crawlSpeed * dt);
                    b.Position.x += dir.x * step;
                    b.Position.z += dir.z * step;
                    b.CrawlPhase += dt * (crawlSpeed * 2.6f);

                    if (_mall != null)
                    {
                        Vector2 resolved = _mall.ResolveWallsXZ(b.Position.x, b.Position.z, 0.42f, b.Position.y);
                        b.Position.x = resolved.x;
                        b.Position.z = resolved.y;
                        b.Position.y = _mall.SampleFloorHeight(b.Position.x, b.Position.z, out _, b.Position.y);
                    }
                    b.AimYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                }

                // Independent slow pistol fire at nearest zombie within range!
                b.FireTimer -= dt;
                if (b.FireTimer <= 0f)
                {
                    int target = _horde.FindNearestZombie(b.Position, _stats.GodsGiftRange);
                    if (target >= 0)
                    {
                        Vector3 toZ = _horde.Zombies[target].Position - b.Position;
                        toZ.y = 0f;
                        if (toZ.sqrMagnitude > 0.001f)
                        {
                            toZ.Normalize();
                            b.AimYaw = Mathf.Atan2(toZ.x, toZ.z) * Mathf.Rad2Deg;
                            b.FireTimer = baseCd;

                            float life = _stats.GodsGiftRange / Mathf.Max(1f, _stats.GodsGiftProjSpeed);
                            Vector3 muzzle = b.Position + Vector3.up * 0.52f + toZ * 0.48f;
                            SpawnVfxPuff(muzzle, toZ * 2.8f + Vector3.up * 1.1f, 0.24f, 0.20f, new Color(0.98f, 0.98f, 1.00f, 0.92f), isSmoke: true, isEmber: false);
                            SpawnProj(WeaponId.Pistol, true, muzzle, toZ * _stats.GodsGiftProjSpeed,
                                _stats.GodsGiftDamage, 3.8f, 0.24f * _stats.SizeMult, life, 0, 0,
                                isLobbed: false, isExplosive: false, expRad: 0f,
                                spawnsFire: false, appliesBurn: false, burnDps: 0f, burnDur: 0f,
                                starBurst: false, starCount: 0, isStar: false, col: new Color(1.00f, 0.90f, 0.34f));
                        }
                    }
                    else
                    {
                        b.FireTimer = 0.20f;
                    }
                }
            }
        }

        private void UpdatePickupPassives(float dt)
        {
            if (_db == null) return;

            // 1. Tiny Orbiting Fork (mild passive)
            int forkStacks = _stats.GetPickupStacks(PickupId.TinyOrbitingFork);
            if (forkStacks > 0)
            {
                _forkTickTimer -= dt;
                if (_forkTickTimer <= 0f)
                {
                    var pData = _db.GetPickup(PickupId.TinyOrbitingFork);
                    _forkTickTimer = Mathf.Max(0.14f, pData.tertiaryValue);
                    int forkCount = Mathf.Clamp(1 + (forkStacks - 1) / 3, 1, 3);
                    float orbRad = pData.secondaryValue * _stats.SizeMult;
                    float dmg = pData.baseValue + (forkStacks - 1) * 1.5f;
                    for (int f = 0; f < forkCount; f++)
                    {
                        float a = _orbitAngle * 1.25f + f * (Mathf.PI * 2f / forkCount);
                        Vector3 fPos = _player.transform.position + new Vector3(Mathf.Cos(a) * orbRad, 0.85f, Mathf.Sin(a) * orbRad);
                        _horde.DamageInRadius(fPos, 1.15f * _stats.SizeMult, dmg, 2.5f, canProcItems: false);
                    }
                }
            }

            // 2. Party Popper (occasional small free burst)
            int popStacks = _stats.GetPickupStacks(PickupId.PartyPopper);
            if (popStacks > 0)
            {
                _partyPopperTimer -= dt;
                if (_partyPopperTimer <= 0f)
                {
                    var pData = _db.GetPickup(PickupId.PartyPopper);
                    _partyPopperTimer = Mathf.Max(2.2f, pData.secondaryValue - (popStacks - 1) * 0.28f);
                    float dmg = pData.baseValue + (popStacks - 1) * 2.2f;
                    float rad = pData.tertiaryValue * _stats.SizeMult;
                    Vector3 center = _player.transform.position;
                    _horde.DamageInRadius(center, rad, dmg, 5.5f, canProcItems: false);
                    TryDamageShutter(center, rad, dmg);
                    for (int c = 0; c < 10; c++)
                    {
                        float a = c * (Mathf.PI * 2f / 10f);
                        Vector3 dir = new Vector3(Mathf.Cos(a), 0.35f, Mathf.Sin(a));
                        Color confetti = (c % 3 == 0) ? new Color(1.00f, 0.32f, 0.72f)
                            : ((c % 3 == 1) ? new Color(0.28f, 0.92f, 1.00f) : new Color(1.00f, 0.88f, 0.20f));
                        SpawnVfxPuff(center + Vector3.up * 1.0f, dir * 8.5f, 0.26f, 0.32f, confetti);
                    }
                }
            }

            // 3. Mini Mouse-Trap (drops small trap under player)
            int trapStacks = _stats.GetPickupStacks(PickupId.MiniMouseTrap);
            if (trapStacks > 0)
            {
                _mouseTrapTimer -= dt;
                if (_mouseTrapTimer <= 0f)
                {
                    var pData = _db.GetPickup(PickupId.MiniMouseTrap);
                    _mouseTrapTimer = Mathf.Max(2.4f, pData.secondaryValue - (trapStacks - 1) * 0.30f);
                    SpawnMouseTrap(_player.transform.position, pData.baseValue + (trapStacks - 1) * 2.5f, pData.tertiaryValue);
                }
            }
        }

        private void SpawnMouseTrap(Vector3 pos, float dmg, float rad)
        {
            int slot = -1;
            int oldest = 0;
            float lowestLife = float.MaxValue;
            for (int i = 0; i < MaxMouseTraps; i++)
            {
                if (!_traps[i].Active) { slot = i; break; }
                if (_traps[i].Life < lowestLife) { lowestLife = _traps[i].Life; oldest = i; }
            }
            if (slot < 0) slot = oldest;
            _traps[slot] = new MouseTrap
            {
                Active = true,
                Position = new Vector3(pos.x, pos.y + 0.08f, pos.z),
                Damage = dmg,
                TriggerRadius = rad,
                Life = 18f
            };
        }

        private void UpdateMouseTraps(float dt)
        {
            for (int i = 0; i < MaxMouseTraps; i++)
            {
                if (!_traps[i].Active) continue;
                ref var tr = ref _traps[i];
                tr.Life -= dt;
                if (tr.Life <= 0f) { tr.Active = false; continue; }

                int hit = _horde.FindNearestZombie(tr.Position, tr.TriggerRadius);
                if (hit >= 0 && Mathf.Abs(_horde.Zombies[hit].Position.y - tr.Position.y) < 1.8f)
                {
                    _horde.DamageInRadius(tr.Position, tr.TriggerRadius * 1.25f, tr.Damage, 7.5f, canProcItems: false);
                    AudioSynth.Instance?.PlayClang();
                    SpawnVfxPuff(tr.Position + Vector3.up * 0.3f, Vector3.up * 4.5f, 0.36f, 0.22f, new Color(0.95f, 0.74f, 0.24f));
                    tr.Active = false;
                }
            }
        }

        private void SpawnStarBurst(Vector3 center, int count, float starDmg, float starKb)
        {
            int n = Mathf.Max(6, count);
            float step = 360f / n;
            Color starSilver = new Color(0.88f, 0.93f, 1.00f);
            for (int i = 0; i < n; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, i * step, 0f) * Vector3.forward;
                SpawnProj(WeaponId.GrenadeLauncher, true, center + Vector3.up * 0.45f, dir * 34f,
                    starDmg, starKb, 0.32f * _stats.SizeMult, 0.62f, 0, 1,
                    isLobbed: false, isExplosive: false, expRad: 0f,
                    spawnsFire: false, appliesBurn: false, burnDps: 0f, burnDur: 0f,
                    starBurst: false, starCount: 0, isStar: true, col: starSilver);
            }
        }

        private void SpawnProj(WeaponId src, bool isHj, Vector3 pos, Vector3 vel, float dmg, float kb, float rad, float life,
            int bounces, int pierce, bool isLobbed, bool isExplosive, float expRad,
            bool spawnsFire, bool appliesBurn, float burnDps, float burnDur,
            bool starBurst, int starCount, bool isStar, Color col, float shooterY = float.NaN)
        {
            float effShooterY = float.IsNaN(shooterY) ? Mathf.Max(0f, pos.y - 1.0f) : shooterY;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (_projs[i].Active) continue;
                _projs[i] = new Projectile
                {
                    Active = true,
                    Source = src,
                    IsHackJob = isHj,
                    Position = pos,
                    Velocity = vel,
                    Damage = dmg,
                    Knockback = kb,
                    Radius = rad,
                    Life = life,
                    BouncesLeft = bounces,
                    PierceLeft = pierce,
                    IsLobbed = isLobbed,
                    IsExplosive = isExplosive,
                    ExplosionRadius = expRad,
                    SpawnsFireOnHit = spawnsFire,
                    AppliesBurn = appliesBurn,
                    BurnDps = burnDps,
                    BurnDuration = burnDur,
                    SpawnsStarBurst = starBurst,
                    StarBurstCount = starCount,
                    IsStar = isStar,
                    LastHitIdx = -1,
                    LastShutterWallIdx = -1,
                    ShooterY = effShooterY,
                    Color = col
                };
                return;
            }
        }

        private void SpawnVfxPuff(Vector3 pos, Vector3 vel, float scale, float life, Color col, bool isSmoke = false, bool isEmber = false)
        {
            for (int i = 0; i < MaxVfxPuffs; i++)
            {
                if (_puffs[i].Active) continue;
                _puffs[i] = new VfxPuff
                {
                    Active = true,
                    Position = pos,
                    Velocity = vel,
                    Scale = scale,
                    Life = life,
                    MaxLife = Mathf.Max(0.01f, life),
                    Color = col,
                    IsSmoke = isSmoke,
                    IsEmber = isEmber
                };
                return;
            }
        }

        private void SpawnGunsmokeBurst(Vector3 origin, Vector3 aimDir, int count)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 drift = aimDir * UnityEngine.Random.Range(1.2f, 3.2f)
                    + Vector3.up * UnityEngine.Random.Range(0.7f, 1.8f)
                    + new Vector3(UnityEngine.Random.Range(-1.1f, 1.1f), 0f, UnityEngine.Random.Range(-1.1f, 1.1f));
                float shade = UnityEngine.Random.Range(0.76f, 0.90f);
                SpawnVfxPuff(
                    origin + new Vector3(UnityEngine.Random.Range(-0.14f, 0.14f), UnityEngine.Random.Range(-0.08f, 0.12f), UnityEngine.Random.Range(-0.14f, 0.14f)),
                    drift,
                    UnityEngine.Random.Range(0.24f, 0.42f),
                    UnityEngine.Random.Range(0.48f, 0.78f),
                    new Color(shade, shade, shade + 0.03f, 0.80f),
                    isSmoke: true,
                    isEmber: false);
            }
        }

        private void SpawnEmberBurst(Vector3 origin, Vector3 aimDir, int count, bool cyanAccent)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(0f, UnityEngine.Random.Range(-32f, 32f), 0f) * aimDir;
                Vector3 vel = dir * UnityEngine.Random.Range(4.0f, 10.5f)
                    + Vector3.up * UnityEngine.Random.Range(1.2f, 4.2f)
                    + new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), 0f, UnityEngine.Random.Range(-1.2f, 1.2f));
                Color emberCol = (cyanAccent && (i % 3 == 0))
                    ? new Color(0.44f, 0.94f, 1.00f)
                    : ((i % 2 == 0) ? new Color(1.00f, 0.86f, 0.22f) : new Color(1.00f, 0.42f, 0.08f));
                SpawnVfxPuff(
                    origin,
                    vel,
                    UnityEngine.Random.Range(0.10f, 0.18f),
                    UnityEngine.Random.Range(0.32f, 0.62f),
                    emberCol,
                    isSmoke: false,
                    isEmber: true);
            }
        }

        private void UpdateVfxPuffs(float dt)
        {
            for (int i = 0; i < MaxVfxPuffs; i++)
            {
                if (!_puffs[i].Active) continue;
                ref var p = ref _puffs[i];
                p.Life -= dt;
                if (p.Life <= 0f) { p.Active = false; continue; }
                if (p.IsSmoke)
                {
                    p.Velocity.y += 1.45f * dt;
                    p.Position += p.Velocity * dt;
                    p.Velocity *= Mathf.Clamp01(1f - 2.4f * dt);
                }
                else if (p.IsEmber)
                {
                    p.Velocity.y += (Mathf.Sin(Time.time * 18f + i * 1.9f) * 3.5f - 4.2f) * dt;
                    p.Position += p.Velocity * dt;
                    p.Velocity *= Mathf.Clamp01(1f - 2.1f * dt);
                }
                else
                {
                    p.Position += p.Velocity * dt;
                    p.Velocity *= Mathf.Clamp01(1f - 3.5f * dt);
                }
            }
        }

        private void DetonateProjectile(ref Projectile p)
        {
            float rad = p.ExplosionRadius > 0.1f ? p.ExplosionRadius : 3.8f * _stats.SizeMult;
            Explode(p.Position, rad, p.Damage, p.Knockback, p.ShooterY);
            if (p.SpawnsFireOnHit)
            {
                SpawnFirePool(p.Position, Mathf.Max(2.4f, rad * 0.85f), p.Damage * 0.42f);
            }
            if (p.SpawnsStarBurst && p.StarBurstCount > 0)
            {
                SpawnStarBurst(p.Position, p.StarBurstCount, p.Damage * 0.55f, p.Knockback * 0.55f);
            }
        }

        private void UpdateProjectiles(float dt)
        {
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (!_projs[i].Active) continue;
                ref var p = ref _projs[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    if (p.IsExplosive || p.IsLobbed) DetonateProjectile(ref p);
                    p.Active = false;
                    continue;
                }

                if (p.IsLobbed)
                {
                    p.Velocity.y -= 22f * dt;
                }

                p.Position += p.Velocity * dt;

                // Incendiary Dragon's Breath cinder trails & Pistol +PP rising dark-smoke rings!
                if (p.IsExplosive && p.Source == WeaponId.Pistol)
                {
                    if (UnityEngine.Random.value < 0.42f)
                    {
                        SpawnVfxPuff(
                            p.Position - p.Velocity.normalized * 0.25f,
                            -p.Velocity * 0.08f + Vector3.up * UnityEngine.Random.Range(1.8f, 3.4f),
                            UnityEngine.Random.Range(0.20f, 0.34f),
                            UnityEngine.Random.Range(0.36f, 0.58f),
                            new Color(0.20f, 0.19f, 0.23f, 0.84f),
                            isSmoke: true,
                            isEmber: false);
                    }
                    if (UnityEngine.Random.value < 0.35f)
                    {
                        SpawnVfxPuff(
                            p.Position,
                            -p.Velocity * 0.12f + Vector3.up * UnityEngine.Random.Range(1.4f, 3.0f),
                            UnityEngine.Random.Range(0.11f, 0.19f),
                            UnityEngine.Random.Range(0.24f, 0.44f),
                            UnityEngine.Random.value < 0.5f ? new Color(1.00f, 0.84f, 0.22f) : new Color(1.00f, 0.42f, 0.08f),
                            isSmoke: false,
                            isEmber: true);
                    }
                }
                else if (p.SpawnsFireOnHit && UnityEngine.Random.value < 0.42f)
                {
                    SpawnVfxPuff(
                        p.Position,
                        -p.Velocity * 0.10f + Vector3.up * UnityEngine.Random.Range(1.2f, 2.8f),
                        UnityEngine.Random.Range(0.10f, 0.18f),
                        UnityEngine.Random.Range(0.24f, 0.46f),
                        UnityEngine.Random.value < 0.55f ? new Color(1.00f, 0.84f, 0.22f) : new Color(1.00f, 0.44f, 0.08f),
                        isSmoke: false,
                        isEmber: true);
                }

                // Lobbed grenade floor detonation!
                if (p.IsLobbed && _mall != null)
                {
                    float floorY = _mall.SampleFloorHeight(p.Position.x, p.Position.z, out _, p.Position.y);
                    if (p.Position.y <= floorY + 0.15f)
                    {
                        p.Position.y = floorY + 0.15f;
                        DetonateProjectile(ref p);
                        p.Active = false;
                        continue;
                    }
                }

                // Destructible Gated Store Security Shutters (checked BEFORE generic wall-stop!)
                bool passingPiercedShutter = false;
                if (_mall != null && p.LastShutterWallIdx >= 0 && _mall.Shutters != null)
                {
                    float passRad = Mathf.Max(p.Radius, 0.28f) + 0.12f;
                    float passRadSq = passRad * passRad;
                    for (int sIdx = 0; sIdx < _mall.Shutters.Count; sIdx++)
                    {
                        var sh = _mall.Shutters[sIdx];
                        if (sh.Broken || sh.WallIndex != p.LastShutterWallIdx) continue;
                        float nx = Mathf.Clamp(p.Position.x, sh.MinX, sh.MaxX);
                        float nz = Mathf.Clamp(p.Position.z, sh.MinZ, sh.MaxZ);
                        float dx = p.Position.x - nx;
                        float dz = p.Position.z - nz;
                        if (dx * dx + dz * dz <= passRadSq)
                        {
                            passingPiercedShutter = true;
                            break;
                        }
                    }
                }

                if (!passingPiercedShutter && _mall != null &&
                    _mall.DamageShutterAt(p.Position, Mathf.Max(p.Radius, 0.28f), ComputeShutterDamage(p.Damage), out var hitShutter, out bool shutterBroke))
                {
                    AudioSynth.Instance?.PlayClang();
                    if (shutterBroke)
                    {
                        AudioSynth.Instance?.PlayShutterBreak();
                        _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.35f);
                        if (_stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob)
                        {
                            SpawnBoomerBobDoubleShockRing(p.Position, 4.2f);
                        }
                    }
                    if (p.IsExplosive || p.IsLobbed) DetonateProjectile(ref p);

                    if (p.IsLobbed || p.IsExplosive || p.PierceLeft <= 0)
                    {
                        p.Active = false;
                        continue;
                    }

                    p.PierceLeft--;
                    if (hitShutter != null) p.LastShutterWallIdx = hitShutter.WallIndex;
                    passingPiercedShutter = !shutterBroke;
                }

                // Player-breakable Storefront Glass Display Windows (Spec 022 — zombies CANNOT break these!)
                if (!passingPiercedShutter && _mall != null &&
                    _mall.DamageStorefrontWindowAt(p.Position, Mathf.Max(p.Radius, 0.30f), ComputeShutterDamage(p.Damage), p.Velocity, out _, out bool winBroke))
                {
                    if (winBroke)
                    {
                        _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.14f);
                        if (_stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob)
                        {
                            SpawnBoomerBobDoubleShockRing(p.Position, 3.6f);
                        }
                        if (p.IsExplosive || p.IsLobbed)
                        {
                            DetonateProjectile(ref p);
                            p.Active = false;
                            continue;
                        }
                        // Shattering gunfire punches right through the broken glass pane!
                        passingPiercedShutter = true;
                    }
                    else
                    {
                        if (p.IsExplosive || p.IsLobbed)
                        {
                            DetonateProjectile(ref p);
                            p.Active = false;
                            continue;
                        }
                        if (p.PierceLeft <= 0)
                        {
                            p.Active = false;
                            continue;
                        }
                        p.PierceLeft--;
                        passingPiercedShutter = true;
                    }
                }

                // Wave K (Spec 036): Interactive Explosive Propane Grill Tanks (35 HP trigger -> 0.35s hiss -> 7.5u chain blast!)
                if (_mall != null && _mall.PropaneTanks.Count > 0 &&
                    _mall.DamagePropaneTankAt(p.Position, Mathf.Max(p.Radius, 0.34f), p.Damage, out _))
                {
                    SpawnEmberBurst(p.Position, -p.Velocity.normalized, count: 4, cyanAccent: false);
                    if (p.IsExplosive || p.IsLobbed) DetonateProjectile(ref p);
                    if (p.PierceLeft <= 0 || p.IsExplosive || p.IsLobbed)
                    {
                        p.Active = false;
                        continue;
                    }
                    p.PierceLeft--;
                }

                // Wave K (Spec 036): Shooting the Retro 90s Mall Jukebox once triggers a playful record-scratch track cycle!
                if (_mall != null && _mall.HasJukebox &&
                    _mall.TryHitJukeboxByShot(p.Position, Mathf.Max(p.Radius, 0.34f)))
                {
                    OnJukeboxShotHit?.Invoke();
                    SpawnEmberBurst(p.Position, -p.Velocity.normalized, count: 3, cyanAccent: true);
                    p.Active = false;
                    continue;
                }

                // Projectiles knocking through destructible mall props (vending machines, glass cases, ferns, cones, standees, tables, chairs, cans)!
                if (_mall != null && _mall.PhysicsProps.Count > 0)
                {
                    _mall.TryProjectileHitPhysicsProps(p.Position, p.Velocity, Mathf.Max(p.Radius, 0.22f), p.Knockback, ComputeShutterDamage(p.Damage));
                }

                if (!passingPiercedShutter && _mall != null)
                {
                    Vector2 res = _mall.ResolveWallsXZ(p.Position.x, p.Position.z, 0.1f, p.Position.y);
                    if (Mathf.Abs(res.x - p.Position.x) > 0.05f || Mathf.Abs(res.y - p.Position.z) > 0.05f)
                    {
                        if (p.IsExplosive || p.IsLobbed) DetonateProjectile(ref p);
                        p.Active = false;
                        continue;
                    }
                }

                int hit = _horde.FindNearestZombie(p.Position, p.Radius + 0.75f, p.LastHitIdx);
                if (hit >= 0)
                {
                    p.LastHitIdx = hit;

                    if (p.IsLobbed)
                    {
                        DetonateProjectile(ref p);
                        p.Active = false;
                        continue;
                    }

                    Vector3 horizVel = new Vector3(p.Velocity.x, 0f, p.Velocity.z);
                    Vector3 kbDir = horizVel.sqrMagnitude > 0.001f ? horizVel.normalized : Vector3.forward;
                    ZombieDamageFlags pFlags = ZombieDamageFlags.Bullet;
                    if (p.Source == WeaponId.Pistol && p.IsHackJob)
                        pFlags = ZombieDamageFlags.PistolPP | ZombieDamageFlags.Explosive;
                    else if (p.IsExplosive || p.Source == WeaponId.GrenadeLauncher)
                        pFlags = ZombieDamageFlags.Explosive;
                    else if (p.Source == WeaponId.Shotgun && p.IsHackJob)
                        pFlags = ZombieDamageFlags.Flame;
                    Vector3 projImpactOrigin = p.Position - kbDir * 1.6f;
                    float floor2Y = _mall != null ? _mall.Floor2Y : 14.5f;
                    float targetY = _horde.Zombies[hit].Position.y;
                    float effDmg = ApplyHighGroundBonus(p.Damage, p.ShooterY, targetY, floor2Y, out bool isHighGround);
                    _horde.DamageZombie(hit, effDmg, kbDir * p.Knockback, canProcItems: true, damageFlags: pFlags, impactOrigin: projImpactOrigin, isHighGround: isHighGround);

                    if (p.AppliesBurn && p.BurnDuration > 0f)
                    {
                        ApplyBurn(hit, p.BurnDps, p.BurnDuration);
                    }

                    if (p.IsExplosive)
                    {
                        DetonateProjectile(ref p);
                        p.Active = false;
                        continue;
                    }

                    // Dragon's Breath incendiary ember puddle
                    if (p.SpawnsFireOnHit && UnityEngine.Random.value < 0.35f)
                    {
                        SpawnFirePool(p.Position, 2.6f * _stats.SizeMult, p.Damage * 0.45f);
                    }

                    if (p.BouncesLeft > 0)
                    {
                        p.BouncesLeft--;
                        int next = _horde.FindNearestZombie(p.Position, 12f, hit);
                        if (next >= 0)
                        {
                            Vector3 dir = (_horde.Zombies[next].Position - p.Position);
                            dir.y = 0f;
                            if (dir.sqrMagnitude > 0.001f)
                                p.Velocity = dir.normalized * p.Velocity.magnitude;
                        }
                    }
                    else if (p.PierceLeft > 0)
                    {
                        p.PierceLeft--;
                    }
                    else
                    {
                        p.Active = false;
                    }
                }
            }
        }

        private float ComputeShutterDamage(float baseDmg)
        {
            if (_stats == null || _player == null) return baseDmg;
            bool isCrit = UnityEngine.Random.value < _stats.CritChance;
            float mult = _stats.ComputeDamageMultiplier(!_player.IsGrounded, false);
            if (_stats.Character != null && _stats.Character.id == CharacterId.BoomerBob)
                mult *= 1.50f;
            return baseDmg * mult * (isCrit ? _stats.CritDamage : 1f);
        }

        private void TryDamageShutter(Vector3 pos, float rad, float baseDmg)
        {
            if (_mall == null) return;
            float computedDmg = ComputeShutterDamage(baseDmg);
            bool isBob = _stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob;
            if (_mall.DamageShutterAt(pos, rad, computedDmg, out _, out bool justBroke))
            {
                AudioSynth.Instance?.PlayClang();
                if (justBroke)
                {
                    AudioSynth.Instance?.PlayShutterBreak();
                    _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.35f);
                    if (isBob) SpawnBoomerBobDoubleShockRing(pos, Mathf.Max(3.8f, rad));
                }
            }
            // Also smash nearby player-breakable Storefront Glass (melee, explosions, flame cone, aura — Spec 022!)
            Vector3 pushDir = _player != null ? (pos - _player.transform.position) : Vector3.zero;
            int brokenGlass = _mall.DamageStorefrontWindowsInRadius(pos, rad, computedDmg, pushDir);
            if (brokenGlass > 0 && _player != null)
            {
                _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.16f);
                if (isBob) SpawnBoomerBobDoubleShockRing(pos, Mathf.Max(3.4f, rad));
            }
            // Wave K (Spec 036): Melee, flame cone, aura, and explosions also damage explosive Propane Grill Tanks!
            if (_mall.PropaneTanks.Count > 0)
            {
                _mall.DamagePropaneTankAt(pos, rad, baseDmg, out _);
            }
        }

        private void EjectShellCasing(Vector3 origin, Vector3 rightDir, bool isShotgunHull, bool isRifle = false)
        {
            bool isSgtSlaw = _stats != null && _stats.Character != null && _stats.Character.id == CharacterId.SargeantSlaw;
            int ejectCount = isSgtSlaw ? 2 : 1;

            // Wave K (Spec 036): Sgt. Slaw signature olive-gold tactical muzzle glint + extra-crisp twin brass shell arcs!
            if (isSgtSlaw)
            {
                SpawnVfxPuff(
                    origin + Vector3.up * 0.08f,
                    rightDir * 2.2f + Vector3.up * 1.4f,
                    0.24f,
                    0.16f,
                    new Color(0.68f, 0.86f, 0.34f),
                    isSmoke: false,
                    isEmber: true);
            }

            for (int e = 0; e < ejectCount; e++)
            {
                for (int i = 0; i < MaxCasings; i++)
                {
                    if (_casings[i].Active) continue;
                    float arcBoost = isSgtSlaw ? (1.28f + e * 0.16f) : 1.0f;
                    Vector3 ejectVel = rightDir * (UnityEngine.Random.Range(3.2f, 5.4f) * arcBoost)
                        + Vector3.up * (UnityEngine.Random.Range(3.0f, 4.8f) * arcBoost)
                        + new Vector3(UnityEngine.Random.Range(-1.0f, 1.0f), 0f, UnityEngine.Random.Range(-1.0f, 1.0f));
                    Vector3 casingScale = isShotgunHull
                        ? new Vector3(0.115f, 0.27f, 0.115f)
                        : (isRifle
                            ? new Vector3(0.072f, 0.23f, 0.072f)
                            : new Vector3(0.056f, 0.14f, 0.056f));
                    if (isSgtSlaw) casingScale *= 1.18f;
                    Color casingCol = isShotgunHull && !isSgtSlaw
                        ? new Color(0.92f, 0.14f, 0.12f)
                        : (isSgtSlaw ? new Color(1.00f, 0.88f, 0.32f) : new Color(0.98f, 0.80f, 0.24f));
                    _casings[i] = new ShellCasing
                    {
                        Active = true,
                        Position = origin,
                        Velocity = ejectVel,
                        Spin = new Vector3(
                            UnityEngine.Random.Range(420f, 840f),
                            UnityEngine.Random.Range(320f, 720f),
                            UnityEngine.Random.Range(360f, 760f)),
                        Angles = new Vector3(
                            UnityEngine.Random.Range(0f, 360f),
                            UnityEngine.Random.Range(0f, 360f),
                            UnityEngine.Random.Range(0f, 360f)),
                        Scale = casingScale,
                        Life = isShotgunHull ? 1.15f : (isSgtSlaw ? 1.12f : 0.95f),
                        Color = casingCol
                    };
                    break;
                }
            }
        }

        private void UpdateShellCasings(float dt)
        {
            for (int i = 0; i < MaxCasings; i++)
            {
                if (!_casings[i].Active) continue;
                ref var c = ref _casings[i];
                c.Life -= dt;
                if (c.Life <= 0f) { c.Active = false; continue; }

                c.Velocity.y -= 19.5f * dt;
                c.Position += c.Velocity * dt;
                c.Angles += c.Spin * dt;

                float floorY = _mall != null ? _mall.SampleFloorHeight(c.Position.x, c.Position.z, out _, c.Position.y) : 0f;
                if (c.Position.y <= floorY + 0.05f)
                {
                    c.Position.y = floorY + 0.05f;
                    c.Velocity.y = Mathf.Abs(c.Velocity.y) * 0.34f;
                    c.Velocity.x *= 0.62f;
                    c.Velocity.z *= 0.62f;
                    c.Spin *= 0.55f;
                }
            }
        }

        private void SpawnExplosionEffect(Vector3 pos, float rad)
        {
            SpawnRingEffect(pos, rad, 0.32f, new Color(1.00f, 0.95f, 0.58f), new Color(1.00f, 0.46f, 0.10f));
        }

        private void SpawnRingEffect(Vector3 pos, float rad, float dur, Color coreCol, Color ringCol)
        {
            for (int i = 0; i < MaxExplosions; i++)
            {
                if (_explosions[i].Active) continue;
                _explosions[i] = new ExplosionEffect
                {
                    Active = true,
                    Position = pos,
                    Radius = rad,
                    Age = 0f,
                    Duration = dur,
                    CoreColor = coreCol,
                    RingColor = ringCol
                };
                return;
            }
        }

        /// <summary>Wave K (Spec 036): Chef Buck signature warm golden cleaver-spark glint on heavy/crit hits.</summary>
        public void SpawnChefBuckCleaverSparkVfx(Vector3 pos, Vector3 impactDir)
        {
            Vector3 dir = impactDir.sqrMagnitude > 0.001f ? impactDir.normalized : Vector3.forward;
            for (int i = 0; i < 7; i++)
            {
                float spread = (i - 3) * 0.32f;
                Vector3 sparkDir = Quaternion.Euler(0f, spread * Mathf.Rad2Deg, 0f) * (-dir);
                Vector3 vel = sparkDir * UnityEngine.Random.Range(4.0f, 8.2f) + Vector3.up * UnityEngine.Random.Range(1.8f, 4.4f);
                Color col = (i % 2 == 0) ? new Color(1.00f, 0.86f, 0.22f) : new Color(1.00f, 0.98f, 0.72f);
                SpawnVfxPuff(pos, vel, UnityEngine.Random.Range(0.16f, 0.28f), UnityEngine.Random.Range(0.20f, 0.34f), col, isSmoke: false, isEmber: true);
            }
            _player?.TriggerCombatFlashLight(pos, new Color(1.00f, 0.84f, 0.24f), intensity: 4.8f, range: 9.5f, duration: 0.09f);
        }

        /// <summary>Wave K (Spec 036): Skater Tina signature pastel-teal skate-wheel speed trail ribbons behind her sneakers.</summary>
        public void SpawnSkaterTrailVfx(Vector3 leftFoot, Vector3 rightFoot, Vector3 backDir, bool isSliding)
        {
            Color trailA = new Color(0.30f, 0.96f, 0.90f);
            Color trailB = new Color(0.72f, 0.99f, 0.96f);
            float scale = isSliding ? 0.28f : 0.20f;
            float life = isSliding ? 0.36f : 0.26f;
            Vector3 drift = backDir * (isSliding ? 2.4f : 1.4f) + Vector3.up * 0.25f;
            SpawnVfxPuff(leftFoot, drift, scale, life, trailA, isSmoke: false, isEmber: false);
            SpawnVfxPuff(rightFoot, drift, scale, life, trailB, isSmoke: false, isEmber: false);
        }

        /// <summary>Wave K (Spec 036): Vex Sixer signature neon-magenta arcade glitch-spark aura when XP coins magnetize in.</summary>
        public void SpawnVexXpGlitchVfx(Vector3 coinPos, Vector3 playerPos)
        {
            Color neonMagenta = new Color(1.00f, 0.16f, 0.88f);
            Color glitchCyan = new Color(0.26f, 0.96f, 1.00f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 p = (i < 2) ? coinPos : (playerPos + new Vector3(UnityEngine.Random.Range(-0.55f, 0.55f), UnityEngine.Random.Range(0.55f, 1.45f), UnityEngine.Random.Range(-0.55f, 0.55f)));
                Vector3 vel = new Vector3(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(1.6f, 3.8f), UnityEngine.Random.Range(-2.2f, 2.2f));
                Color col = (i % 2 == 0) ? neonMagenta : glitchCyan;
                SpawnVfxPuff(p, vel, UnityEngine.Random.Range(0.14f, 0.24f), UnityEngine.Random.Range(0.22f, 0.36f), col, isSmoke: false, isEmber: true);
            }
        }

        /// <summary>Wave K (Spec 036): Boomer Bob signature extra-chunky orange-gold double shock-ring on explosions & shatters.</summary>
        public void SpawnBoomerBobDoubleShockRing(Vector3 pos, float radius)
        {
            SpawnRingEffect(pos + Vector3.up * 0.28f, radius * 0.95f, 0.28f, new Color(1.00f, 0.96f, 0.62f), new Color(1.00f, 0.54f, 0.10f));
            SpawnRingEffect(pos + Vector3.up * 0.42f, radius * 1.42f, 0.44f, new Color(1.00f, 0.84f, 0.22f), new Color(1.00f, 0.76f, 0.14f));
            for (int i = 0; i < 8; i++)
            {
                float ang = (i / 8f) * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * radius * 1.9f, UnityEngine.Random.Range(2.2f, 5.2f), Mathf.Sin(ang) * radius * 1.9f);
                Color col = (i % 2 == 0) ? new Color(1.00f, 0.78f, 0.16f) : new Color(1.00f, 0.44f, 0.08f);
                SpawnVfxPuff(pos + Vector3.up * 0.45f, vel, UnityEngine.Random.Range(0.18f, 0.30f), 0.34f, col, isSmoke: false, isEmber: true);
            }
        }

        /// <summary>Wave K (Spec 036): Mop-Bucket Lou chunky foamy cyan-white dual soapy splash ring + bubble puffs.</summary>
        public void SpawnSoapSplashVfx(Vector3 pos, float radius)
        {
            SpawnRingEffect(pos + Vector3.up * 0.16f, radius, 0.36f, new Color(0.94f, 0.99f, 1.00f), new Color(0.28f, 0.90f, 1.00f));
            SpawnRingEffect(pos + Vector3.up * 0.26f, radius * 1.24f, 0.44f, new Color(0.98f, 1.00f, 1.00f), new Color(0.76f, 0.98f, 1.00f));
            for (int i = 0; i < 18; i++)
            {
                float ang = (i / 18f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float spd = UnityEngine.Random.Range(radius * 1.05f, radius * 2.25f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * spd, UnityEngine.Random.Range(2.0f, 5.2f), Mathf.Sin(ang) * spd);
                Color col = (i % 2 == 0) ? new Color(0.96f, 0.99f, 1.00f) : new Color(0.32f, 0.92f, 1.00f);
                SpawnVfxPuff(pos + Vector3.up * 0.35f, vel, UnityEngine.Random.Range(0.26f, 0.48f), UnityEngine.Random.Range(0.32f, 0.54f), col);
            }
        }

        /// <summary>Wave K (Spec 036): Nyx crackling violet-cyan electric crit shock-pulse ring arcing outward.</summary>
        public void SpawnVioletShockPulseVfx(Vector3 pos, float radius)
        {
            SpawnRingEffect(pos + Vector3.up * 0.30f, radius, 0.30f, new Color(0.72f, 0.98f, 1.00f), new Color(0.62f, 0.14f, 0.98f));
            SpawnRingEffect(pos + Vector3.up * 0.44f, radius * 0.78f, 0.24f, new Color(0.92f, 0.78f, 1.00f), new Color(0.20f, 0.94f, 1.00f));
            _player?.TriggerCombatFlashLight(pos + Vector3.up * 0.7f, new Color(0.64f, 0.26f, 1.00f), intensity: 6.4f, range: 13.0f, duration: 0.16f);
            for (int i = 0; i < 12; i++)
            {
                float ang = (i / 12f) * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * radius * 2.0f, UnityEngine.Random.Range(1.4f, 3.8f), Mathf.Sin(ang) * radius * 2.0f);
                Color col = (i % 2 == 0) ? new Color(0.68f, 0.18f, 1.00f) : new Color(0.22f, 0.94f, 1.00f);
                SpawnVfxPuff(pos + Vector3.up * 0.55f, vel, UnityEngine.Random.Range(0.20f, 0.36f), 0.30f, col, isSmoke: false, isEmber: true);
            }
        }

        /// <summary>
        /// Wave K (Spec 036 / T-039): Executes full Propane Grill Tank detonation!
        /// 7.5u blast radius, 160 * stageScale AoE damage, instant Riot Cop shield shatter,
        /// fiery rising embers, transient flash light, ShakeScale-respecting trauma, and capped 10 dmg player self-nudge (< 3.2u).
        /// </summary>
        public void ExecutePropaneTankDetonation(PropaneTankInfo tank)
        {
            if (tank == null) return;
            Vector3 pos = tank.Position;
            float rad = MallGenerator.PropaneBlastRadius;
            float stageScale = _horde != null ? _horde.StageHpMult : 1.0f;
            float dmg = MallGenerator.PropaneBaseBlastDamage * stageScale;

            AudioSynth.Instance?.PlayExplosion();
            if (_player != null)
            {
                if (_player.ShakeScale > 0.001f)
                {
                    _player.ScreenShake = Mathf.Min(0.85f, _player.ScreenShake + 0.52f);
                }
                _player.TriggerCombatFlashLight(
                    pos + Vector3.up * 0.85f,
                    new Color(1.00f, 0.54f, 0.10f),
                    intensity: 12.5f,
                    range: 24.0f,
                    duration: 0.30f);
                // Capped minor 10 dmg self-nudge if standing < 3.2u (0 dmg outside 3.2u, never unfair one-shot!)
                _player.ApplyPropaneSelfNudge(pos, MallGenerator.PropanePlayerSelfNudgeMaxDamage);
            }

            // Instant Riot Cop polycarbonate shield shatter + massive 7.5u explosive AoE damage & knockback!
            _horde?.ShatterRiotShieldsInRadius(pos, rad);
            _horde?.DamageInRadius(pos, rad, dmg, 18.5f, false, ZombieDamageFlags.Explosive);
            TryDamageShutter(pos, rad, dmg);
            _mall?.ApplyPhysicsPropImpulse(pos, Vector3.forward * 22f, rad * 1.45f, verticalBoost: 9.2f, torqueScale: 2.1f, radial: true);

            // Layered fiery cartoon blast shockwaves, rising fireballs, smoke plumes & fiery embers
            SpawnExplosionEffect(pos + Vector3.up * 0.35f, rad);
            SpawnRingEffect(pos + Vector3.up * 0.22f, rad * 1.18f, 0.42f, new Color(1.00f, 0.90f, 0.46f), new Color(1.00f, 0.38f, 0.06f));
            if (_stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob)
            {
                SpawnBoomerBobDoubleShockRing(pos, rad);
            }

            const int puffCount = 16;
            for (int i = 0; i < puffCount; i++)
            {
                float ang = (i / (float)puffCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.20f, 0.20f);
                float outSpd = UnityEngine.Random.Range(rad * 1.15f, rad * 2.45f);
                float upSpd = UnityEngine.Random.Range(3.2f, 8.2f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * outSpd, upSpd, Mathf.Sin(ang) * outSpd);
                bool isSmoke = (i % 3 == 0);
                Color puffCol = isSmoke
                    ? new Color(0.88f, 0.90f, 0.92f)
                    : ((i % 3 == 1) ? new Color(1.00f, 0.46f, 0.08f) : new Color(1.00f, 0.86f, 0.20f));
                float pScale = UnityEngine.Random.Range(rad * 0.24f, rad * 0.44f);
                float pLife = isSmoke ? UnityEngine.Random.Range(0.55f, 0.85f) : UnityEngine.Random.Range(0.26f, 0.42f);
                SpawnVfxPuff(pos + Vector3.up * 0.55f, vel, pScale, pLife, puffCol, isSmoke: isSmoke, isEmber: false);
            }
            for (int e = 0; e < 14; e++)
            {
                float ang = (e / 14f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.25f, 0.25f);
                Vector3 eVel = new Vector3(Mathf.Cos(ang) * UnityEngine.Random.Range(4.0f, 10.5f), UnityEngine.Random.Range(4.5f, 9.5f), Mathf.Sin(ang) * UnityEngine.Random.Range(4.0f, 10.5f));
                Color eCol = (e % 2 == 0) ? new Color(1.00f, 0.84f, 0.18f) : new Color(1.00f, 0.42f, 0.06f);
                SpawnVfxPuff(pos + Vector3.up * 0.65f, eVel, UnityEngine.Random.Range(0.14f, 0.24f), UnityEngine.Random.Range(0.42f, 0.72f), eCol, isSmoke: false, isEmber: true);
            }
        }

        public void SpawnReviveDefibVfx(Vector3 pos)
        {
            SpawnRingEffect(pos + Vector3.up * 0.35f, 4.8f, 0.42f, new Color(1.00f, 0.96f, 0.65f), new Color(0.16f, 0.90f, 1.00f));
            _player?.TriggerCombatFlashLight(pos + Vector3.up * 0.8f, new Color(0.24f, 0.92f, 1.00f), intensity: 8.5f, range: 15.0f, duration: 0.22f);
            for (int i = 0; i < 14; i++)
            {
                float ang = (i / 14f) * Mathf.PI * 2f;
                Vector3 vel = new Vector3(Mathf.Cos(ang) * UnityEngine.Random.Range(4.0f, 8.5f), UnityEngine.Random.Range(2.4f, 6.2f), Mathf.Sin(ang) * UnityEngine.Random.Range(4.0f, 8.5f));
                Color col = (i % 2 == 0) ? new Color(0.22f, 0.94f, 1.00f) : new Color(1.00f, 0.88f, 0.24f);
                SpawnVfxPuff(pos + Vector3.up * 0.75f, vel, UnityEngine.Random.Range(0.16f, 0.28f), UnityEngine.Random.Range(0.32f, 0.52f), col, isSmoke: false, isEmber: true);
            }
        }

        private void UpdateExplosions(float dt)
        {
            for (int i = 0; i < MaxExplosions; i++)
            {
                if (!_explosions[i].Active) continue;
                _explosions[i].Age += dt;
                if (_explosions[i].Age >= _explosions[i].Duration)
                    _explosions[i].Active = false;
            }
        }

        private void Explode(Vector3 pos, float rad, float dmg, float kb, float? shooterY = null)
        {
            AudioSynth.Instance?.PlayExplosion();
            _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.26f);
            _player.TriggerCombatFlashLight(
                pos + Vector3.up * 0.55f,
                new Color(1.00f, 0.64f, 0.16f),
                intensity: 9.2f,
                range: Mathf.Max(14.0f, rad * 3.2f),
                duration: 0.20f);
            _horde.DamageInRadius(pos, rad, dmg, kb, false, ZombieDamageFlags.Explosive, shooterY);
            TryDamageShutter(pos, rad, dmg);
            _mall?.ApplyPhysicsPropImpulse(pos, Vector3.forward * Mathf.Max(12f, kb * 1.45f), rad * 1.35f, verticalBoost: 7.4f, torqueScale: 1.75f, radial: true);

            // Layered cartoon explosion:
            // 1. Bright core flash + expanding shockwave ring (plus Boomer Bob extra orange-gold double shock-ring!)
            SpawnExplosionEffect(pos + Vector3.up * 0.35f, rad);
            if (_stats != null && _stats.Character != null && _stats.Character.id == CharacterId.BoomerBob)
            {
                SpawnBoomerBobDoubleShockRing(pos, rad);
            }

            // 2. Chunky rising cartoon fireballs, bright comic smoke puffs & sparkling ember burst!
            int puffCount = 12;
            for (int i = 0; i < puffCount; i++)
            {
                float ang = (i / (float)puffCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.22f, 0.22f);
                float outSpd = UnityEngine.Random.Range(rad * 1.15f, rad * 2.4f);
                float upSpd = UnityEngine.Random.Range(2.4f, 6.4f);
                Vector3 vel = new Vector3(Mathf.Cos(ang) * outSpd, upSpd, Mathf.Sin(ang) * outSpd);
                Color puffCol;
                bool isSmoke = (i % 3 == 0);
                if (isSmoke) puffCol = new Color(0.92f, 0.93f, 0.95f);          // Lingering comic white smoke cloud
                else if (i % 3 == 1) puffCol = new Color(1.00f, 0.52f, 0.10f);  // Fiery cartoon orange blast
                else puffCol = new Color(1.00f, 0.86f, 0.22f);                  // Sunny cartoon yellow burst
                float pScale = UnityEngine.Random.Range(rad * 0.26f, rad * 0.48f);
                float pLife = isSmoke ? UnityEngine.Random.Range(0.46f, 0.72f) : UnityEngine.Random.Range(0.20f, 0.34f);
                SpawnVfxPuff(pos + Vector3.up * 0.45f, vel, pScale, pLife, puffCol, isSmoke: isSmoke, isEmber: false);
            }
            SpawnEmberBurst(pos + Vector3.up * 0.50f, Vector3.forward, count: 6, cyanAccent: false);
        }

        private void SpawnFirePool(Vector3 pos, float rad, float dmgPerTick)
        {
            float floorY = _mall != null ? _mall.SampleFloorHeight(pos.x, pos.z, out _, pos.y) : pos.y;
            for (int i = 0; i < MaxFirePools; i++)
            {
                if (_pools[i].Active) continue;
                _pools[i] = new FirePool
                {
                    Active = true,
                    Position = new Vector3(pos.x, floorY + 0.08f, pos.z),
                    Radius = rad,
                    DamagePerTick = dmgPerTick,
                    Life = 3.2f,
                    TickTimer = 0.05f
                };
                return;
            }
        }

        private void UpdateFirePools(float dt)
        {
            for (int i = 0; i < MaxFirePools; i++)
            {
                if (!_pools[i].Active) continue;
                ref var pool = ref _pools[i];
                pool.Life -= dt;
                if (pool.Life <= 0f) { pool.Active = false; continue; }
                pool.TickTimer -= dt;
                if (pool.TickTimer <= 0f)
                {
                    pool.TickTimer = 0.28f;
                    _horde.DamageInRadius(pool.Position, pool.Radius, pool.DamagePerTick, 1.2f, false, ZombieDamageFlags.Flame);
                    // Emit sparkling rising embers from burning fire pools
                    float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                    float dist = UnityEngine.Random.Range(0f, pool.Radius * 0.75f);
                    Vector3 emberPos = pool.Position + new Vector3(Mathf.Cos(ang) * dist, 0.16f, Mathf.Sin(ang) * dist);
                    SpawnVfxPuff(
                        emberPos,
                        new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(2.4f, 4.4f), UnityEngine.Random.Range(-1.2f, 1.2f)),
                        UnityEngine.Random.Range(0.10f, 0.17f),
                        UnityEngine.Random.Range(0.32f, 0.56f),
                        UnityEngine.Random.value < 0.5f ? new Color(1.00f, 0.86f, 0.22f) : new Color(1.00f, 0.44f, 0.08f),
                        isSmoke: false,
                        isEmber: true);
                }
            }
        }

        private void RenderProjectiles()
        {
            int count = 0;
            int cylCount = 0;
            int headCount = 0;

            // 1. Projectiles — stretched smooth cylindrical tracer streaks, spinning stars, magma fireballs & lobbed 40mm grenades
            for (int i = 0; i < MaxProjectiles && count + 3 <= RenderBatchLimit && cylCount + 3 <= RenderBatchLimit && headCount + 2 <= RenderBatchLimit; i++)
            {
                if (!_projs[i].Active) continue;
                ref var p = ref _projs[i];
                float sz = p.Radius * 1.9f;

                if (p.IsStar)
                {
                    // Spinning 4-point Metal of Honor metallic silver shuriken star + crisp metallic center glint!
                    float spin = Time.time * 1260f + i * 37f;
                    float glint = 0.5f + 0.5f * Mathf.Sin(Time.time * 28f + i * 2.3f);
                    Color bladeSilver = Color.Lerp(new Color(0.80f, 0.86f, 0.94f), Color.white, glint * 0.55f);
                    _matrices[count] = Matrix4x4.TRS(p.Position, Quaternion.Euler(0f, spin, 0f), new Vector3(sz * 1.95f, sz * 0.22f, sz * 0.44f));
                    _colors[count] = bladeSilver;
                    count++;
                    _matrices[count] = Matrix4x4.TRS(p.Position, Quaternion.Euler(0f, spin + 90f, 0f), new Vector3(sz * 1.95f, sz * 0.22f, sz * 0.44f));
                    _colors[count] = Color.Lerp(new Color(0.92f, 0.96f, 1.00f), Color.white, glint * 0.7f);
                    count++;
                    _cylMatrices[cylCount] = Matrix4x4.TRS(p.Position, Quaternion.identity, new Vector3(sz * 0.52f, sz * 0.26f, sz * 0.52f));
                    _cylColors[cylCount] = Color.Lerp(new Color(0.96f, 0.98f, 1.00f), new Color(1.00f, 0.94f, 0.60f), glint);
                    cylCount++;
                }
                else if (p.IsLobbed)
                {
                    // Tumbling chunky smooth cylindrical 40mm olive-green grenade
                    float spin = Time.time * 520f + i * 29f;
                    _cylMatrices[cylCount] = Matrix4x4.TRS(p.Position, Quaternion.Euler(spin, spin * 0.6f, 0f), new Vector3(sz * 0.88f, sz * 1.30f, sz * 0.88f));
                    _cylColors[cylCount] = p.Color;
                    cylCount++;
                }
                else if (p.IsExplosive && p.Source == WeaponId.Pistol)
                {
                    // Pistol +PP oversized pulsing magma-orange plasma fireball with hot white-gold core!
                    float spin = Time.time * 540f + i * 19f;
                    float pulseScale = 1.0f + 0.16f * Mathf.Sin(Time.time * 24f + i * 1.7f);
                    _headMatrices[headCount] = Matrix4x4.TRS(p.Position, Quaternion.Euler(spin, spin * 0.7f, 0f), Vector3.one * (sz * 1.24f * pulseScale));
                    _headColors[headCount] = Color.Lerp(p.Color, new Color(1.00f, 0.58f, 0.10f), 0.35f * pulseScale);
                    headCount++;
                    _headMatrices[headCount] = Matrix4x4.TRS(p.Position, Quaternion.Euler(-spin, spin, 0f), new Vector3(sz * 0.78f * pulseScale, sz * 0.78f * pulseScale, sz * 1.52f * pulseScale));
                    _headColors[headCount] = new Color(1.00f, 0.96f, 0.44f);
                    headCount++;
                }
                else
                {
                    // Stretched glowing smooth cylindrical ballistic bullet tracer streak oriented along velocity!
                    Vector3 vel = p.Velocity;
                    Quaternion dirRot = vel.sqrMagnitude > 0.01f ? Quaternion.LookRotation(vel.normalized, Vector3.up) : Quaternion.identity;
                    float streakLen = p.Source == WeaponId.Sniper
                        ? (p.IsHackJob ? 4.4f : 3.0f)
                        : (p.Source == WeaponId.Shotgun ? (p.IsHackJob ? 2.15f : 1.35f) : 1.85f);
                    float thickness = Mathf.Max(0.11f, sz * (p.Source == WeaponId.Sniper && p.IsHackJob ? 0.42f : 0.34f));
                    _cylMatrices[cylCount] = Matrix4x4.TRS(p.Position, dirRot * Quaternion.Euler(90f, 0f, 0f), new Vector3(thickness, streakLen, thickness));
                    _cylColors[cylCount] = p.Color;
                    cylCount++;

                    // Double Barrel Barrette hot inner white-gold piercing rail core!
                    if (p.Source == WeaponId.Sniper && p.IsHackJob)
                    {
                        _cylMatrices[cylCount] = Matrix4x4.TRS(p.Position, dirRot * Quaternion.Euler(90f, 0f, 0f), new Vector3(thickness * 0.48f, streakLen * 1.18f, thickness * 0.48f));
                        _cylColors[cylCount] = new Color(1.00f, 0.98f, 0.80f);
                        cylCount++;
                    }
                }
            }

            // 2. Ejecting smooth cylindrical red shotgun hulls vs brass rifle/pistol shell casings
            for (int i = 0; i < MaxCasings && cylCount < RenderBatchLimit; i++)
            {
                if (!_casings[i].Active) continue;
                ref var c = ref _casings[i];
                Vector3 sc = c.Scale.sqrMagnitude > 0.0001f ? c.Scale : new Vector3(0.085f, 0.20f, 0.085f);
                _cylMatrices[cylCount] = Matrix4x4.TRS(c.Position, Quaternion.Euler(c.Angles), sc);
                _cylColors[cylCount] = c.Color;
                cylCount++;
            }

            // 3. GOD'S GIFT Extra-Cute Chunky Sculpted Crawling Pistol Baby (Red Hat cap, animated chubby arms/legs, diaper, golden halo, silver pistol!)
            for (int i = 0; i < MaxBabies && headCount + 9 <= RenderBatchLimit && cylCount + 3 <= RenderBatchLimit; i++)
            {
                if (!_babies[i].Active) continue;
                ref var b = ref _babies[i];
                float crawlSin = Mathf.Sin(b.CrawlPhase);
                float crawlCos = Mathf.Cos(b.CrawlPhase);
                float wobble = crawlSin * 11f;
                float hop = Mathf.Abs(crawlSin) * 0.07f;
                Quaternion rot = Quaternion.Euler(0f, b.AimYaw, wobble);
                Vector3 fwd = rot * Vector3.forward;
                Vector3 right = rot * Vector3.right;
                Color skinPeach = new Color(1.00f, 0.85f, 0.72f);
                Color redCap = new Color(0.94f, 0.12f, 0.16f);
                Color silverGun = new Color(0.84f, 0.88f, 0.94f);

                // Plump white diaper + chubby peach torso + big cute round head
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.24f + hop) - fwd * 0.16f, rot, new Vector3(0.46f, 0.34f, 0.40f));
                _headColors[headCount] = new Color(0.98f, 0.98f, 1.00f);
                headCount++;
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.29f + hop) + fwd * 0.12f, rot, new Vector3(0.42f, 0.34f, 0.34f));
                _headColors[headCount] = skinPeach;
                headCount++;
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.64f + hop) + fwd * 0.18f, rot, new Vector3(0.52f, 0.48f, 0.48f));
                _headColors[headCount] = skinPeach;
                headCount++;

                // Vivid Red Hat cap dome + forward curved red cap brim!
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.82f + hop) + fwd * 0.16f, rot, new Vector3(0.55f, 0.28f, 0.54f));
                _headColors[headCount] = redCap;
                headCount++;
                _cylMatrices[cylCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.76f + hop) + fwd * 0.42f, rot * Quaternion.Euler(10f, 0f, 0f), new Vector3(0.46f, 0.06f, 0.28f));
                _cylColors[cylCount] = redCap;
                cylCount++;

                // Chubby animated crawling arms & legs oscillating with CrawlPhase!
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.18f + hop * 0.4f) - right * 0.24f + fwd * (0.20f + crawlSin * 0.10f), rot, new Vector3(0.18f, 0.20f, 0.22f));
                _headColors[headCount] = skinPeach;
                headCount++;
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.26f + hop * 0.4f) + right * 0.24f + fwd * (0.28f - crawlSin * 0.06f), rot, new Vector3(0.18f, 0.20f, 0.24f));
                _headColors[headCount] = skinPeach;
                headCount++;
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.14f + hop * 0.3f) - right * 0.22f - fwd * (0.28f - crawlCos * 0.10f), rot, new Vector3(0.20f, 0.18f, 0.26f));
                _headColors[headCount] = skinPeach;
                headCount++;
                _headMatrices[headCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.14f + hop * 0.3f) + right * 0.22f - fwd * (0.28f + crawlCos * 0.10f), rot, new Vector3(0.20f, 0.18f, 0.26f));
                _headColors[headCount] = skinPeach;
                headCount++;

                // Glowing golden halo hovering above Red Hat!
                _cylMatrices[cylCount] = Matrix4x4.TRS(b.Position + Vector3.up * (1.06f + hop * 0.5f) + fwd * 0.16f, Quaternion.Euler(0f, Time.time * 95f, 0f), new Vector3(0.46f, 0.065f, 0.46f));
                _cylColors[cylCount] = new Color(1.00f, 0.90f, 0.24f);
                cylCount++;
                // Tiny oversized chunky metallic silver pistol held forward!
                _cylMatrices[cylCount] = Matrix4x4.TRS(b.Position + Vector3.up * (0.42f + hop) + right * 0.18f + fwd * 0.50f, rot * Quaternion.Euler(90f, 0f, 0f), new Vector3(0.13f, 0.38f, 0.16f));
                _cylColors[cylCount] = silverGun;
                cylCount++;
            }

            // 4. Tiny Orbiting Fork(s) from Small Stackable Pickup
            int forkStacks = _stats.GetPickupStacks(PickupId.TinyOrbitingFork);
            if (forkStacks > 0 && _db != null)
            {
                var pData = _db.GetPickup(PickupId.TinyOrbitingFork);
                int forkCount = Mathf.Clamp(1 + (forkStacks - 1) / 3, 1, 3);
                float orbRad = pData.secondaryValue * _stats.SizeMult;
                for (int f = 0; f < forkCount && count < RenderBatchLimit; f++)
                {
                    float a = _orbitAngle * 1.25f + f * (Mathf.PI * 2f / forkCount);
                    Vector3 fPos = _player.transform.position + new Vector3(Mathf.Cos(a) * orbRad, 0.90f, Mathf.Sin(a) * orbRad);
                    _matrices[count] = Matrix4x4.TRS(fPos, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.22f, 0.14f, 0.68f));
                    _colors[count] = pData.iconColor;
                    count++;
                }
            }

            // 4B. NanoTech Orbiting Glowing Cyan-Teal Hexagonal Energy Shield Segments (rotates gently; flares bright electric-cyan on contact shock!)
            if (_stats != null && _stats.MaxShield > 0f && _stats.CurrentShield > 0.01f && _player != null && count + 12 <= RenderBatchLimit)
            {
                EmitNanoTechHexShieldSegments(_player.transform.position, _nanoShieldShockTimer, ref count);
                if (_coopPartner != null && _coopPartner.IsActive && !_coopPartner.IsDowned && _coopPartner.CurrentShield > 0.01f && count + 6 <= RenderBatchLimit)
                {
                    EmitNanoTechHexShieldSegments(_coopPartner.transform.position, _p2NanoShieldShockTimer, ref count);
                }
            }

            // 5. Mini Mouse-Traps on the floor
            for (int i = 0; i < MaxMouseTraps && count < RenderBatchLimit; i++)
            {
                if (!_traps[i].Active) continue;
                _matrices[count] = Matrix4x4.TRS(_traps[i].Position, Quaternion.identity, new Vector3(0.62f, 0.12f, 0.44f));
                _colors[count] = new Color(0.84f, 0.62f, 0.30f);
                count++;
            }

            // 6. Dragon's Breath & Fire Pools (outer floor scorch shimmer + pulsing golden-orange ember core!)
            for (int i = 0; i < MaxFirePools && cylCount + 2 <= RenderBatchLimit; i++)
            {
                if (!_pools[i].Active) continue;
                float shimmer = 0.88f + 0.16f * Mathf.Sin(Time.time * 16f + i * 2.1f);
                float lifeFade = Mathf.Clamp01(_pools[i].Life / 0.8f);
                _cylMatrices[cylCount] = Matrix4x4.TRS(_pools[i].Position, Quaternion.identity, new Vector3(_pools[i].Radius * 2.05f * shimmer, 0.07f, _pools[i].Radius * 2.05f * shimmer));
                _cylColors[cylCount] = new Color(0.32f, 0.14f, 0.06f, 0.68f * lifeFade);
                cylCount++;
                _cylMatrices[cylCount] = Matrix4x4.TRS(_pools[i].Position + Vector3.up * 0.04f, Quaternion.identity, new Vector3(_pools[i].Radius * 1.48f * shimmer, 0.11f, _pools[i].Radius * 1.48f * shimmer));
                _cylColors[cylCount] = Color.Lerp(new Color(1.00f, 0.44f, 0.08f, 0.88f * lifeFade), new Color(1.00f, 0.84f, 0.22f, 0.92f * lifeFade), 0.5f + 0.5f * Mathf.Sin(Time.time * 12f + i));
                cylCount++;
            }

            // 7. Chastity Belt defensive aura pulse ring (smooth cylindrical energy wave)
            if (_auraFlash > 0f && cylCount < RenderBatchLimit)
            {
                _cylMatrices[cylCount] = Matrix4x4.TRS(_player.transform.position + Vector3.up * 0.25f, Quaternion.identity,
                    new Vector3(_auraLastRadius * 1.9f, 0.10f, _auraLastRadius * 1.9f));
                _cylColors[cylCount] = new Color(0.76f, 0.84f, 0.96f, _auraFlash);
                cylCount++;
            }

            // 8. Short-lived VFX puffs (lingering wispy gunsmoke, sparkling embers, explosion clouds, flames, vacuum streaks, punch arcs)
            for (int i = 0; i < MaxVfxPuffs && headCount < RenderBatchLimit; i++)
            {
                if (!_puffs[i].Active) continue;
                ref var vp = ref _puffs[i];
                float frac = Mathf.Clamp01(vp.Life / vp.MaxLife);
                float s = vp.IsSmoke
                    ? vp.Scale * Mathf.Lerp(1.65f, 0.58f, frac) * Mathf.Clamp01(frac * 2.4f)
                    : (vp.IsEmber
                        ? vp.Scale * Mathf.Lerp(0.25f, 1.15f, frac) * (0.85f + 0.25f * Mathf.Sin(Time.time * 36f + i))
                        : vp.Scale * Mathf.Lerp(0.32f, 1.08f, frac));
                _headMatrices[headCount] = Matrix4x4.TRS(vp.Position, Quaternion.Euler(Time.time * 180f + i * 17f, Time.time * 280f + i * 23f, 0f), new Vector3(s, s, s));
                _headColors[headCount] = vp.Color;
                headCount++;
            }

            if (count > 0 && _cubeMesh != null)
            {
                var rp = new RenderParams(_projMat)
                {
                    matProps = _mpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                    receiveShadows = true
                };
                _mpb.SetVectorArray("_BaseColor", _colors);
                Graphics.RenderMeshInstanced(rp, _cubeMesh, 0, _matrices, count);
            }

            if (cylCount > 0 && _cylMesh != null)
            {
                var rpCyl = new RenderParams(_projMat)
                {
                    matProps = _cylMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On,
                    receiveShadows = true
                };
                _cylMpb.SetVectorArray("_BaseColor", _cylColors);
                Graphics.RenderMeshInstanced(rpCyl, _cylMesh, 0, _cylMatrices, cylCount);
            }

            if (headCount > 0 && _headMesh != null)
            {
                var rpHead = new RenderParams(_projMat)
                {
                    matProps = _headMpb,
                    shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off,
                    receiveShadows = true
                };
                _headMpb.SetVectorArray("_BaseColor", _headColors);
                Graphics.RenderMeshInstanced(rpHead, _headMesh, 0, _headMatrices, headCount);
            }

            // 9. Layered cartoon explosion shockwave rings & glowing core flashes (cylinder mesh instanced pass)
            int ringCount = 0;
            for (int i = 0; i < MaxExplosions && ringCount + 2 <= _ringMatrices.Length; i++)
            {
                if (!_explosions[i].Active) continue;
                ref var ex = ref _explosions[i];
                float t = Mathf.Clamp01(ex.Age / Mathf.Max(0.01f, ex.Duration));

                // Expanding orange-gold shockwave disc ring
                float ringR = Mathf.Lerp(ex.Radius * 0.35f, ex.Radius * 2.15f, 1f - (1f - t) * (1f - t));
                float ringH = Mathf.Lerp(0.28f, 0.04f, t);
                _ringMatrices[ringCount] = Matrix4x4.TRS(ex.Position, Quaternion.identity, new Vector3(ringR, ringH, ringR));
                _ringColors[ringCount] = Color.Lerp(ex.RingColor, new Color(1.00f, 0.85f, 0.32f), 1f - t);
                ringCount++;

                // Bright white-yellow core flash (first half of explosion)
                if (t < 0.65f)
                {
                    float coreT = t / 0.65f;
                    float coreS = ex.Radius * Mathf.Lerp(0.95f, 0.15f, coreT);
                    _ringMatrices[ringCount] = Matrix4x4.TRS(ex.Position + Vector3.up * 0.35f, Quaternion.identity, new Vector3(coreS, coreS * 0.65f, coreS));
                    _ringColors[ringCount] = ex.CoreColor;
                    ringCount++;
                }
            }

            if (ringCount > 0 && _cylMesh != null)
            {
                var rpRing = new RenderParams(_projMat) { matProps = _mpb };
                _mpb.SetVectorArray("_BaseColor", _ringColors);
                Graphics.RenderMeshInstanced(rpRing, _cylMesh, 0, _ringMatrices, ringCount);
            }
        }

        private void EmitNanoTechHexShieldSegments(Vector3 centerPos, float shockTimer, ref int count)
        {
            const int hexSegments = 6;
            float shock01 = Mathf.Clamp01(shockTimer / 0.36f);
            float baseRadius = 1.28f + shock01 * 0.24f;
            float orbitRot = Time.time * 1.15f;
            Color idleTeal = new Color(0.14f, 0.86f, 0.94f, 0.72f);
            Color shockCyan = new Color(0.68f, 0.99f, 1.00f, 0.96f);

            for (int seg = 0; seg < hexSegments && count < RenderBatchLimit; seg++)
            {
                float ang = orbitRot + seg * (Mathf.PI * 2f / hexSegments);
                float bobY = 0.98f + Mathf.Sin(Time.time * 3.4f + seg * 1.05f) * 0.14f;
                Vector3 segPos = centerPos + new Vector3(Mathf.Cos(ang) * baseRadius, bobY, Mathf.Sin(ang) * baseRadius);
                float yawDeg = -ang * Mathf.Rad2Deg + 90f;
                float tiltDeg = 12f * Mathf.Sin(Time.time * 2.2f + seg);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 6.5f + seg * 1.2f);
                Color segCol = Color.Lerp(idleTeal, shockCyan, Mathf.Clamp01(shock01 * 0.85f + pulse * 0.25f));
                float segScale = 1.0f + shock01 * 0.22f;
                _matrices[count] = Matrix4x4.TRS(
                    segPos,
                    Quaternion.Euler(tiltDeg, yawDeg, 30f),
                    new Vector3(0.56f * segScale, 0.48f * segScale, 0.08f));
                _colors[count] = segCol;
                count++;
            }
        }
    }
}
