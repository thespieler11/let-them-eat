using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;

namespace LetThemEat.Player
{
    /// <summary>
    /// Twin-Stick Shooter + Megabonk 3D Movement Controller:
    /// - High elevated above-player camera overlooking both stories of the mall (Q/E rotates angle)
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
        public bool IsFiring { get; private set; }
        public bool IsGrounded { get; private set; }
        public bool IsSliding { get; private set; }
        public float CameraYaw { get; private set; }
        public float CameraPitch { get; private set; } = 48f; // High elevated above-player view!
        public float InvulnTimer { get; private set; }
        public float ScreenShake { get; set; }
        public string LastFallDamageText { get; private set; } = "";
        public float LastFallDamageTimer { get; private set; }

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
        private Transform _visualRoot;
        private Transform _armsRoot;
        private Transform _reticleVisual;
        private readonly Transform[] _barrelTips = new Transform[ArmCount];
        private readonly Transform[] _muzzleFlashes = new Transform[ArmCount];
        private readonly MeshRenderer[] _muzzleFlashRenderers = new MeshRenderer[ArmCount];
        private readonly float[] _muzzleFlashTimers = new float[ArmCount];
        private int _lastRigSignature = int.MinValue;
        private Camera _cam;

        public void Initialize(RunStats stats, MallGenerator mall, Camera cam)
        {
            Stats = stats;
            Mall = mall;
            _cam = cam;
            transform.position = new Vector3(0f, 0.2f, 5.0f);
            Velocity = Vector3.zero;
            AimDirection = Vector3.forward;
            CameraYaw = 0f;
            CameraPitch = 48f;
            InvulnTimer = 0f;
            IsGrounded = true;
            _jumpsUsed = 0;
            _airPeakY = 0.2f;
            _wasAirborne = false;
            LastFallDamageText = "";
            LastFallDamageTimer = 0f;
            _lastRigSignature = int.MinValue;
            for (int i = 0; i < ArmCount; i++) _muzzleFlashTimers[i] = 0f;

            BuildCharacterVisual(stats.Character);
            SyncArmRigIfNeeded();
            BuildAimReticle();
        }

        private static Shader ResolveToonShader()
        {
            return Shader.Find("LetThemEat/ToonMallURP")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
        }

        private void BuildCharacterVisual(CharacterData ch)
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _visualRoot = new GameObject("CharacterVisual").transform;
            _visualRoot.SetParent(transform, false);
            var shader = ResolveToonShader();

            CreatePart("Torso", new Vector3(0f, 0.95f, 0f), new Vector3(0.75f, 0.90f, 0.48f), ch.primaryColor, shader, _visualRoot);
            CreatePart("Head", new Vector3(0f, 1.72f, 0f), new Vector3(0.62f, 0.62f, 0.62f), new Color(1f, 0.85f, 0.72f), shader, _visualRoot);

            // Dark comic eyes on survivor head (Zombieville 3D arcade silhouette)
            Color eyeInk = new Color(0.08f, 0.09f, 0.12f);
            CreatePart("EyeL", new Vector3(-0.13f, 1.76f, 0.315f), new Vector3(0.10f, 0.13f, 0.05f), eyeInk, shader, _visualRoot);
            CreatePart("EyeR", new Vector3(0.13f, 1.76f, 0.315f), new Vector3(0.10f, 0.13f, 0.05f), eyeInk, shader, _visualRoot);

            CreatePart("Hat", new Vector3(0f, 2.15f, 0f), new Vector3(0.72f, 0.32f, 0.72f), ch.accentColor, shader, _visualRoot);
            CreatePart("LegL", new Vector3(-0.20f, 0.28f, 0f), new Vector3(0.26f, 0.56f, 0.30f), new Color(0.22f, 0.25f, 0.34f), shader, _visualRoot);
            CreatePart("LegR", new Vector3(0.20f, 0.28f, 0f), new Vector3(0.26f, 0.56f, 0.30f), new Color(0.22f, 0.25f, 0.34f), shader, _visualRoot);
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
            _armsRoot.SetParent(_visualRoot, false);
            for (int i = 0; i < ArmCount; i++)
            {
                _barrelTips[i] = null;
                _muzzleFlashes[i] = null;
                _muzzleFlashRenderers[i] = null;
                _muzzleFlashTimers[i] = 0f;
            }

            var shader = ResolveToonShader();
            Color sleeveCol = Stats.Character != null ? Stats.Character.primaryColor : Color.white;
            Color skinCol = new Color(1f, 0.85f, 0.72f);

            // 1. Right Hand (Weapon Slot 1)
            EquippedWeapon wRight = Stats.Weapons.Count > 0 ? Stats.Weapons[0] : null;
            BuildArmWithWeapon(ArmRightMain, "RightArm", new Vector3(0.49f, 1.06f, 0.08f), isGutArm: false, wRight, sleeveCol, skinCol, shader);

            // 2. Left Hand (Weapon Slot 2 — or resting empty arm if only 1 weapon equipped)
            EquippedWeapon wLeft = Stats.Weapons.Count > 1 ? Stats.Weapons[1] : null;
            BuildArmWithWeapon(ArmLeftMain, "LeftArm", new Vector3(-0.49f, 1.06f, 0.08f), isGutArm: false, wLeft, sleeveCol, skinCol, shader);

            // 3. Guns Goro (4 Arms! Lower Right + Lower Left directly beneath main arms — removes gut arm!)
            if (Stats.HasGunsGoro)
            {
                BuildArmWithWeapon(ArmGoroRight, "GoroLowerRightArm", new Vector3(0.55f, 0.70f, 0.06f), isGutArm: false, Stats.GetGoroLowerRightTarget(), sleeveCol, skinCol, shader);
                BuildArmWithWeapon(ArmGoroLeft, "GoroLowerLeftArm", new Vector3(-0.55f, 0.70f, 0.06f), isGutArm: false, Stats.GetGoroLowerLeftTarget(), sleeveCol, skinCol, shader);
            }
            // 4. Guns Trikimbo (3rd Gut Arm sprouting straight out of the belly!)
            else if (Stats.HasGunsTrikimbo)
            {
                BuildArmWithWeapon(ArmGutTrikimbo, "TrikimboGutArm", new Vector3(0f, 0.80f, 0.24f), isGutArm: true, Stats.GetTrikimboTarget(), sleeveCol, skinCol, shader);
            }
        }

        private void BuildArmWithWeapon(int armIndex, string armName, Vector3 shoulderPos, bool isGutArm, EquippedWeapon weapon, Color sleeveCol, Color skinCol, Shader shader)
        {
            var armPivot = new GameObject(armName).transform;
            armPivot.SetParent(_armsRoot, false);
            armPivot.localPosition = shoulderPos;

            if (weapon == null)
            {
                // Relaxed empty left arm hanging cleanly at side
                CreatePart("IdleUpperArm", new Vector3(0f, -0.14f, 0f), new Vector3(0.20f, 0.34f, 0.22f), sleeveCol, shader, armPivot);
                CreatePart("IdleHand", new Vector3(0f, -0.34f, 0.02f), new Vector3(0.18f, 0.16f, 0.18f), skinCol, shader, armPivot);
                return;
            }

            if (isGutArm)
            {
                // Hilarious 3rd arm sprouting straight forward out of the belly!
                CreatePart("GutSleeve", new Vector3(0f, 0f, 0.12f), new Vector3(0.20f, 0.20f, 0.26f), sleeveCol, shader, armPivot);
                CreatePart("GutForearm", new Vector3(0f, 0f, 0.32f), new Vector3(0.17f, 0.17f, 0.26f), skinCol, shader, armPivot);
            }
            else
            {
                // Extended shooting arm aiming forward (+Z)
                CreatePart("ShoulderSleeve", new Vector3(0f, 0.02f, 0.06f), new Vector3(0.22f, 0.22f, 0.28f), sleeveCol, shader, armPivot);
                CreatePart("Forearm", new Vector3(0f, -0.01f, 0.30f), new Vector3(0.18f, 0.18f, 0.30f), skinCol, shader, armPivot);
            }

            var handMount = new GameObject("HandWeaponMount").transform;
            handMount.SetParent(armPivot, false);
            handMount.localPosition = new Vector3(0f, 0.01f, 0.44f);

            float barrelTipZ = BuildWeaponModel(weapon.Data.id, weapon.IsHackJob, handMount, shader);

            var tip = new GameObject("BarrelTip").transform;
            tip.SetParent(handMount, false);
            tip.localPosition = new Vector3(0f, 0.02f, barrelTipZ);
            _barrelTips[armIndex] = tip;

            Color flashCol = weapon.IsHackJob ? weapon.ActiveColor : new Color(1.00f, 0.62f, 0.14f);
            var flashGo = CreatePart("MuzzleFlash", new Vector3(0f, 0.02f, barrelTipZ + 0.12f), new Vector3(0.28f, 0.28f, 0.34f),
                flashCol, shader, handMount, 1.45f);
            _muzzleFlashes[armIndex] = flashGo.transform;
            _muzzleFlashRenderers[armIndex] = flashGo.GetComponent<MeshRenderer>();
            flashGo.SetActive(false);
        }

        private float BuildWeaponModel(WeaponId id, bool isHackJob, Transform handMount, Shader shader)
        {
            Color gunSteel = new Color(0.22f, 0.25f, 0.30f);
            Color darkSteel = new Color(0.14f, 0.16f, 0.20f);
            Color chrome = new Color(0.82f, 0.86f, 0.92f);
            Color wood = new Color(0.54f, 0.32f, 0.16f);
            Color gold = new Color(0.96f, 0.78f, 0.20f);

            switch (id)
            {
                case WeaponId.Shotgun:
                    CreatePart("ShotgunStock", new Vector3(0f, -0.02f, -0.06f), new Vector3(0.14f, 0.16f, 0.24f), wood, shader, handMount);
                    CreatePart("ShotgunReceiver", new Vector3(0f, 0.02f, 0.16f), new Vector3(0.16f, 0.16f, 0.34f), gunSteel, shader, handMount);
                    CreatePart("ShotgunBarrel", new Vector3(0f, 0.05f, 0.48f), new Vector3(0.11f, 0.11f, 0.56f), darkSteel, shader, handMount);
                    CreatePart("ShotgunPump", new Vector3(0f, -0.04f, 0.44f), new Vector3(0.15f, 0.12f, 0.28f), new Color(0.76f, 0.38f, 0.14f), shader, handMount);
                    if (isHackJob)
                    {
                        CreatePart("DragonCanister", new Vector3(0.11f, 0.02f, 0.46f), new Vector3(0.10f, 0.14f, 0.22f), chrome, shader, handMount);
                        CreatePart("DragonIgniteTip", new Vector3(0f, 0.05f, 0.78f), new Vector3(0.16f, 0.16f, 0.16f), new Color(1.00f, 0.36f, 0.06f), shader, handMount, 1.35f);
                    }
                    return 0.82f;

                case WeaponId.Pistol:
                    CreatePart("PistolGrip", new Vector3(0f, -0.08f, 0.02f), new Vector3(0.10f, 0.18f, 0.11f), darkSteel, shader, handMount);
                    CreatePart("PistolSlide", new Vector3(0f, 0.04f, 0.20f), new Vector3(0.11f, 0.12f, 0.34f), isHackJob ? new Color(0.32f, 0.16f, 0.14f) : chrome, shader, handMount);
                    if (isHackJob)
                    {
                        // Pistol +PP oversized glowing magma fireball barrel!
                        CreatePart("PistolPPBarrel", new Vector3(0f, 0.04f, 0.44f), new Vector3(0.17f, 0.17f, 0.24f), new Color(1.00f, 0.46f, 0.08f), shader, handMount, 1.45f);
                        return 0.60f;
                    }
                    return 0.42f;

                case WeaponId.BrassKnuckles:
                    CreatePart("KnuckleBar", new Vector3(0f, 0f, 0.06f), new Vector3(0.24f, 0.14f, 0.10f), gold, shader, handMount, 0.45f);
                    CreatePart("KnuckleFront", new Vector3(0f, 0.01f, 0.15f), new Vector3(0.26f, 0.16f, 0.09f), new Color(1.00f, 0.86f, 0.30f), shader, handMount, 0.85f);
                    return 0.24f;

                case WeaponId.Sniper:
                    CreatePart("SniperStock", new Vector3(0f, -0.01f, 0.02f), new Vector3(0.13f, 0.15f, 0.36f), wood, shader, handMount);
                    CreatePart("SniperScope", new Vector3(0f, 0.15f, 0.26f), new Vector3(0.09f, 0.09f, 0.34f), gunSteel, shader, handMount);
                    if (isHackJob)
                    {
                        // Double Barrel Barrette: twin heavy side-by-side barrels!
                        CreatePart("BarretteBarrelL", new Vector3(-0.07f, 0.04f, 0.58f), new Vector3(0.08f, 0.09f, 0.92f), darkSteel, shader, handMount);
                        CreatePart("BarretteBarrelR", new Vector3(0.07f, 0.04f, 0.58f), new Vector3(0.08f, 0.09f, 0.92f), darkSteel, shader, handMount);
                        CreatePart("BarretteBrake", new Vector3(0f, 0.04f, 1.08f), new Vector3(0.24f, 0.15f, 0.18f), new Color(1.00f, 0.24f, 0.34f), shader, handMount, 1.35f);
                        return 1.18f;
                    }
                    CreatePart("SniperBarrel", new Vector3(0f, 0.04f, 0.56f), new Vector3(0.09f, 0.09f, 0.86f), darkSteel, shader, handMount);
                    return 1.00f;

                case WeaponId.AR:
                    CreatePart("ArStock", new Vector3(0f, 0f, -0.04f), new Vector3(0.12f, 0.15f, 0.24f), darkSteel, shader, handMount);
                    CreatePart("ArReceiver", new Vector3(0f, 0.03f, 0.20f), new Vector3(0.14f, 0.16f, 0.38f), gunSteel, shader, handMount);
                    CreatePart("ArMag", new Vector3(0f, -0.14f, 0.24f), new Vector3(0.08f, 0.24f, 0.10f), darkSteel, shader, handMount);
                    CreatePart("ArBarrel", new Vector3(0f, 0.04f, 0.56f), new Vector3(0.09f, 0.09f, 0.42f), darkSteel, shader, handMount);
                    CreatePart("ArSight", new Vector3(0f, 0.14f, 0.20f), new Vector3(0.08f, 0.07f, 0.20f), chrome, shader, handMount);
                    return 0.78f;

                case WeaponId.SMG:
                    CreatePart("SmgBody", new Vector3(0f, 0.02f, 0.18f), new Vector3(0.14f, 0.16f, 0.34f), gunSteel, shader, handMount);
                    CreatePart("SmgMag", new Vector3(0f, -0.14f, 0.24f), new Vector3(0.08f, 0.24f, 0.09f), darkSteel, shader, handMount);
                    CreatePart("SmgBarrel", new Vector3(0f, 0.04f, 0.40f), new Vector3(0.08f, 0.08f, 0.18f), darkSteel, shader, handMount);
                    return 0.52f;

                case WeaponId.GrenadeLauncher:
                    CreatePart("GlStock", new Vector3(0f, -0.02f, -0.02f), new Vector3(0.14f, 0.15f, 0.22f), wood, shader, handMount);
                    CreatePart("GlTube", new Vector3(0f, 0.05f, 0.34f), new Vector3(0.18f, 0.18f, 0.54f),
                        isHackJob ? new Color(0.28f, 0.40f, 0.24f) : new Color(0.32f, 0.46f, 0.28f), shader, handMount);
                    CreatePart("GlDrum", new Vector3(0f, -0.04f, 0.22f), new Vector3(0.22f, 0.18f, 0.20f), darkSteel, shader, handMount);
                    if (isHackJob)
                    {
                        // Metal of Honor China Lake gold star collar
                        CreatePart("ChinaLakeCollar", new Vector3(0f, 0.05f, 0.62f), new Vector3(0.22f, 0.22f, 0.12f), gold, shader, handMount, 1.25f);
                    }
                    return 0.70f;

                case WeaponId.FlameThrower:
                    CreatePart("FlameTank", new Vector3(0f, -0.08f, 0.16f), new Vector3(0.20f, 0.18f, 0.32f),
                        isHackJob ? new Color(0.84f, 0.20f, 0.24f) : new Color(0.92f, 0.34f, 0.12f), shader, handMount);
                    CreatePart("FlamePipe", new Vector3(0f, 0.04f, 0.42f), new Vector3(0.11f, 0.11f, 0.54f), gunSteel, shader, handMount);
                    if (isHackJob)
                    {
                        // Horde Hoover wide glowing vacuum-flame funnel!
                        CreatePart("HooverFunnel", new Vector3(0f, 0.04f, 0.74f), new Vector3(0.28f, 0.22f, 0.18f), new Color(0.26f, 0.88f, 1.00f), shader, handMount, 1.40f);
                        return 0.86f;
                    }
                    CreatePart("FlamePilot", new Vector3(0f, 0.06f, 0.70f), new Vector3(0.12f, 0.12f, 0.12f), new Color(1.00f, 0.56f, 0.10f), shader, handMount, 1.50f);
                    return 0.76f;

                case WeaponId.ChastityBelt:
                    // Comical heavy iron padlock-buckler emitting the defensive aura ring
                    CreatePart("BeltLockBody", new Vector3(0f, 0.02f, 0.18f), new Vector3(0.26f, 0.26f, 0.12f), chrome, shader, handMount, 0.55f);
                    CreatePart("BeltLockArch", new Vector3(0f, 0.18f, 0.18f), new Vector3(0.18f, 0.12f, 0.08f), gunSteel, shader, handMount);
                    CreatePart("BeltKeyhole", new Vector3(0f, 0.02f, 0.25f), new Vector3(0.06f, 0.10f, 0.04f), darkSteel, shader, handMount);
                    return 0.30f;

                default:
                    CreatePart("DefaultGun", new Vector3(0f, 0.02f, 0.24f), new Vector3(0.16f, 0.18f, 0.56f), gunSteel, shader, handMount);
                    return 0.56f;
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

        public void TriggerArmMuzzleFlash(int armIndex, Color flashColor)
        {
            if (armIndex < 0 || armIndex >= ArmCount) return;
            var mf = _muzzleFlashes[armIndex];
            if (mf == null) return;

            _muzzleFlashTimers[armIndex] = 0.055f;
            mf.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            var mr = _muzzleFlashRenderers[armIndex];
            if (mr != null && mr.sharedMaterial != null)
            {
                var mat = mr.sharedMaterial;
                mat.color = flashColor;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", flashColor);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", flashColor * 1.65f);
            }
            if (!mf.gameObject.activeSelf) mf.gameObject.SetActive(true);
        }

        private void BuildAimReticle()
        {
            if (_reticleVisual != null) Destroy(_reticleVisual.gameObject);
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "TwinStickReticle";
            Destroy(go.GetComponent<Collider>());
            go.transform.localScale = new Vector3(0.85f, 0.08f, 0.85f);
            var shader = ResolveToonShader();
            var mat = CreateStyledMaterial(shader, new Color(1f, 0.85f, 0.16f), 0.9f);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            _reticleVisual = go.transform;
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
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            Destroy(go.GetComponent<Collider>());
            go.GetComponent<MeshRenderer>().sharedMaterial = CreateStyledMaterial(shader, color, emissiveStrength);
            return go;
        }

        public void Tick(float dt)
        {
            if (Stats == null || Mall == null) return;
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

            // Optional camera angle rotation (Q/E or Right-Mouse drag)
            if (Input.GetMouseButton(1)) CameraYaw += Input.GetAxis("Mouse X") * 3.0f;
            if (Input.GetKey(KeyCode.Q)) CameraYaw -= 110f * dt;
            if (Input.GetKey(KeyCode.E)) CameraYaw += 110f * dt;

            // LEFT STICK (WASD) — Movement relative to camera
            float h = (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f);
            float v = (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f);
            Vector3 camFwd = Quaternion.Euler(0f, CameraYaw, 0f) * Vector3.forward;
            Vector3 camRight = Quaternion.Euler(0f, CameraYaw, 0f) * Vector3.right;
            Vector3 moveInput = camFwd * v + camRight * h;
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            // RIGHT STICK (Mouse Ground Raycast OR Arrow Keys) — Twin-Stick Aiming & Firing!
            float aimH = (Input.GetKey(KeyCode.RightArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
            float aimV = (Input.GetKey(KeyCode.UpArrow) ? 1f : 0f) - (Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
            bool arrowAiming = Mathf.Abs(aimH) > 0.1f || Mathf.Abs(aimV) > 0.1f;

            if (arrowAiming)
            {
                AimDirection = (camFwd * aimV + camRight * aimH).normalized;
                AimWorldPoint = transform.position + AimDirection * 7.5f;
                IsFiring = true;
            }
            else
            {
                Ray ray = _cam.ScreenPointToRay(Input.mousePosition);
                Plane playerPlane = new Plane(Vector3.up, new Vector3(0f, transform.position.y + 0.8f, 0f));
                if (playerPlane.Raycast(ray, out float enter))
                {
                    AimWorldPoint = ray.GetPoint(enter);
                    Vector3 toAim = AimWorldPoint - transform.position;
                    toAim.y = 0f;
                    if (toAim.sqrMagnitude > 0.04f) AimDirection = toAim.normalized;
                }
                IsFiring = Input.GetMouseButton(0);
            }

            // Update independent muzzle flashes across all active arms (Right, Left, Trikimbo Gut, Goro Lower R/L)
            for (int a = 0; a < ArmCount; a++)
            {
                var mf = _muzzleFlashes[a];
                if (mf == null) continue;
                if (_muzzleFlashTimers[a] > 0f)
                {
                    _muzzleFlashTimers[a] -= dt;
                    float pulse = Mathf.Clamp01(_muzzleFlashTimers[a] / 0.055f);
                    float s = Mathf.Lerp(0.55f, 1.20f, pulse);
                    mf.localScale = new Vector3(0.28f * s, 0.28f * s, 0.34f * s);
                    if (!mf.gameObject.activeSelf) mf.gameObject.SetActive(true);
                }
                else if (mf.gameObject.activeSelf)
                {
                    mf.gameObject.SetActive(false);
                }
            }

            if (_reticleVisual != null)
            {
                _reticleVisual.position = new Vector3(AimWorldPoint.x, transform.position.y + 0.15f, AimWorldPoint.z);
                _reticleVisual.Rotate(0f, 180f * dt, 0f);
            }

            // Skater Tina momentum passive
            if (Stats.Character.id == CharacterId.SkaterTina)
            {
                if (moveInput.sqrMagnitude > 0.05f || IsSliding)
                    Stats.SkaterMomentumSpeed = Mathf.Min(10f, Stats.SkaterMomentumSpeed + dt * 1.5f);
                else
                    Stats.SkaterMomentumSpeed = Mathf.Max(0f, Stats.SkaterMomentumSpeed - dt * 3.0f);
            }

            // Slide trigger (LeftCtrl / LeftShift)
            bool slideHeld = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.LeftShift);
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

            // Crisp, grounded Mild Hop (single hop by default to vault low walls & 2F railings)
            if (Input.GetKeyDown(KeyCode.Space))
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

            Vector3 pos = transform.position;
            pos.x += Velocity.x * dt;
            pos.z += Velocity.z * dt;
            Vector2 resolved = Mall.ResolveWallsXZ(pos.x, pos.z, 0.55f, pos.y);
            pos.x = resolved.x;
            pos.z = resolved.y;

            float floorY = Mall.SampleFloorHeight(pos.x, pos.z, out Vector3 floorNormal, pos.y);
            pos.y += Velocity.y * dt;

            // Keep downhill escalator walking/sliding smoothly glued to the ramp without triggering false airtime
            bool snapToEscalatorSlope = wasGroundedBeforeStep && Velocity.y <= 0f && floorNormal.y < 0.99f && pos.y > floorY && (pos.y - floorY) <= 0.45f;
            if (pos.y <= floorY || snapToEscalatorSlope)
            {
                if (_wasAirborne && !snapToEscalatorSlope)
                {
                    float drop = _airPeakY - floorY;
                    if (drop >= 3.2f)
                    {
                        float resist = Mathf.Clamp(Stats.FallDamageResist, 0f, 0.75f);
                        float fallDmg = Mathf.Max(6f, (12f + (drop - 3.2f) * 3.2f) * (1f - resist));
                        Stats.CurrentHp = Mathf.Max(0f, Stats.CurrentHp - fallDmg);
                        AudioSynth.Instance?.PlayLandThud();
                        ScreenShake = Mathf.Min(1.2f, ScreenShake + 0.55f);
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

            // Face Twin-Stick Aim Direction!
            if (AimDirection.sqrMagnitude > 0.01f)
            {
                Quaternion targetRot = Quaternion.LookRotation(AimDirection, Vector3.up);
                _visualRoot.rotation = Quaternion.Slerp(_visualRoot.rotation, targetRot, Mathf.Clamp01(20f * dt));
            }
            Vector3 flatVel = new Vector3(Velocity.x, 0f, Velocity.z);
            float bob = IsGrounded && flatVel.sqrMagnitude > 1f ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.14f : 0f;
            _visualRoot.localPosition = new Vector3(0f, bob, 0f);
            _visualRoot.localScale = IsSliding ? new Vector3(1.15f, 0.62f, 1.2f) : Vector3.one;

            // Elevated Above-Player Camera (Megabonk / Twin-Stick overhead angle!)
            if (ScreenShake > 0f) ScreenShake = Mathf.Max(0f, ScreenShake - dt * 2.8f);
            Vector3 shakeOffset = UnityEngine.Random.insideUnitSphere * (ScreenShake * 0.35f);
            Quaternion camRot = Quaternion.Euler(CameraPitch, CameraYaw, 0f);
            Vector3 desiredCam = pos + Vector3.up * 2.5f - camRot * Vector3.forward * 21.5f + shakeOffset;
            _cam.transform.position = Vector3.Lerp(_cam.transform.position, desiredCam, Mathf.Clamp01(12f * dt));
            _cam.transform.LookAt(pos + Vector3.up * 1.0f);
        }

        public bool TryTakeDamage(float rawDamage, Vector3 knockDir, out float thornsReflect)
        {
            thornsReflect = 0f;
            if (InvulnTimer > 0f) return false;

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
            ScreenShake = Mathf.Min(1.2f, ScreenShake + (reduced > 0f ? 0.65f : 0.30f));
            Velocity += knockDir.normalized * 6.5f;
            AudioSynth.Instance?.PlayHurt();

            if (Stats.Character.id == CharacterId.SkaterTina) Stats.SkaterMomentumSpeed *= 0.5f;
            thornsReflect = Stats.Thorns;
            return true;
        }
    }
}
