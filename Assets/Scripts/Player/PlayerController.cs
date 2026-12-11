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
        public string LastFallDamageText { get; private set; } = "";
        public float LastFallDamageTimer { get; private set; }

        // Mall Cop Segway mount state (world vehicle — never takes a weapon/item slot)
        public bool IsMountedOnSegway { get; private set; }
        public float SegwaySpeedMult { get; private set; } = 1f;
        public float SegwayAccel { get; private set; } = 7.5f;
        public float SegwayPlatformOffset { get; private set; } = 0.34f;
        public float SegwayLeanMaxPitch { get; private set; } = 12f;
        public float SegwayLeanMaxRoll { get; private set; } = 9f;
        public float SegwayLeanPitch { get; private set; }
        public float SegwayLeanRoll { get; private set; }
        public float SegwayTravelYaw { get; private set; }
        public bool IsUsingCC0Model { get; private set; }
        public bool IsUsingCC0WeaponModels { get; private set; }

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
        private readonly Transform[] _armPivots = new Transform[ArmCount];
        private readonly Vector3[] _armBaseLocalPos = new Vector3[ArmCount];
        private readonly float[] _armRecoilOffsets = new float[ArmCount];
        private readonly Vector3?[] _armAimOverrides = new Vector3?[ArmCount];
        private readonly Transform[] _barrelTips = new Transform[ArmCount];
        private readonly Transform[] _muzzleFlashes = new Transform[ArmCount];
        private readonly MeshRenderer[] _muzzleFlashRenderers = new MeshRenderer[ArmCount];
        private readonly float[] _muzzleFlashTimers = new float[ArmCount];
        private int _lastRigSignature = int.MinValue;
        private Camera _cam;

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
            IsGrounded = true;
            IsSliding = false;
            IsMountedOnSegway = false;
            SegwaySpeedMult = 1f;
            SegwayLeanPitch = 0f;
            SegwayLeanRoll = 0f;
            SegwayTravelYaw = 0f;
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
                _armAimOverrides[i] = null;
            }

            BuildCharacterVisual(stats.Character);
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
            float speedMult = 1f,
            float accel = 7.5f,
            float platformOffset = 0.34f,
            float leanMaxPitch = 12f,
            float leanMaxRoll = 9f,
            float initialYaw = 0f)
        {
            IsMountedOnSegway = mounted;
            SegwaySpeedMult = mounted ? Mathf.Max(1f, speedMult) : 1f;
            SegwayAccel = Mathf.Max(1f, accel);
            SegwayPlatformOffset = platformOffset;
            SegwayLeanMaxPitch = leanMaxPitch;
            SegwayLeanMaxRoll = leanMaxRoll;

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
            }
            else
            {
                SegwayLeanPitch = 0f;
                SegwayLeanRoll = 0f;
            }
        }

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
            go.GetComponent<MeshRenderer>().sharedMaterial = CreateStyledMaterial(shader, color, emissiveStrength);
            return go;
        }

        private static void AttachCharacterAccessories(CharacterData ch, Transform parent, Shader shader, float headTopY)
        {
            if (ch == null || parent == null) return;
            Color primary = ch.primaryColor;
            Color accent = ch.accentColor;

            if (ch.id == CharacterId.ChefBuck)
            {
                // Crisp white chef toque + red-trimmed apron strip
                CreateSmoothPart(PrimitiveType.Cylinder, "ChefToqueBand", new Vector3(0f, headTopY + 0.05f, 0f), new Vector3(0.42f, 0.12f, 0.42f), Color.white, shader, parent);
                CreateSmoothPart(PrimitiveType.Sphere, "ChefToquePuff", new Vector3(0f, headTopY + 0.24f, 0f), new Vector3(0.58f, 0.36f, 0.56f), Color.white, shader, parent);
                CreateSmoothPart(PrimitiveType.Cube, "ChefApronFront", new Vector3(0f, 0.88f, 0.22f), new Vector3(0.44f, 0.62f, 0.06f), new Color(0.98f, 0.96f, 0.92f), shader, parent);
                CreateSmoothPart(PrimitiveType.Cube, "ChefApronTrim", new Vector3(0f, 1.15f, 0.23f), new Vector3(0.46f, 0.06f, 0.07f), accent, shader, parent);
            }
            else if (ch.id == CharacterId.SargeantSlaw)
            {
                // Navy mall security peaked cap + gleaming gold badge
                Color navy = new Color(0.14f, 0.24f, 0.48f);
                CreateSmoothPart(PrimitiveType.Cylinder, "SecurityCapCrown", new Vector3(0f, headTopY + 0.04f, 0f), new Vector3(0.48f, 0.11f, 0.50f), navy, shader, parent);
                CreateSmoothPart(PrimitiveType.Cube, "SecurityCapVisor", new Vector3(0f, headTopY - 0.01f, 0.24f), new Vector3(0.40f, 0.04f, 0.22f), new Color(0.10f, 0.12f, 0.16f), shader, parent);
                CreateSmoothPart(PrimitiveType.Sphere, "SecurityCapBadge", new Vector3(0f, headTopY + 0.06f, 0.24f), new Vector3(0.11f, 0.11f, 0.06f), accent, shader, parent, null, 0.65f);
                CreateSmoothPart(PrimitiveType.Cube, "SecurityChestBadge", new Vector3(0.14f, 1.24f, 0.21f), new Vector3(0.10f, 0.12f, 0.05f), accent, shader, parent, null, 0.55f);
            }
            else if (ch.id == CharacterId.VexSixShooter)
            {
                // Retro neon cyan/purple arcade visor
                CreateSmoothPart(PrimitiveType.Capsule, "ArcadeVisor", new Vector3(0f, headTopY - 0.16f, 0.20f), new Vector3(0.38f, 0.09f, 0.12f), accent, shader, parent, new Vector3(0f, 0f, 90f), 0.85f);
            }
            else if (ch.id == CharacterId.SkaterTina)
            {
                // Punk yellow beanie + bright cuff + headphone earcups
                CreateSmoothPart(PrimitiveType.Sphere, "TinaBeanie", new Vector3(0f, headTopY + 0.04f, -0.02f), new Vector3(0.48f, 0.30f, 0.48f), accent, shader, parent);
                CreateSmoothPart(PrimitiveType.Cylinder, "TinaBeanieCuff", new Vector3(0f, headTopY - 0.03f, -0.01f), new Vector3(0.49f, 0.07f, 0.49f), new Color(0.95f, 0.78f, 0.12f), shader, parent);
                CreateSmoothPart(PrimitiveType.Sphere, "TinaEarL", new Vector3(-0.24f, headTopY - 0.16f, 0f), new Vector3(0.10f, 0.15f, 0.15f), primary, shader, parent);
                CreateSmoothPart(PrimitiveType.Sphere, "TinaEarR", new Vector3(0.24f, headTopY - 0.16f, 0f), new Vector3(0.10f, 0.15f, 0.15f), primary, shader, parent);
            }
        }

        /// <summary>
        /// Builds the survivor's 3D body visual using the real Quaternius CC0 FBX prefab in Resources/Models/Characters/
        /// styled with LetThemEat/ToonMallURP + survivor outfit tints + signature headgear accessories.
        /// Falls back cleanly to a smooth non-voxel capsule/sphere silhouette if the FBX has not been imported yet.
        /// Shared by PlayerController and SecurityRoomLobby!
        /// </summary>
        public static GameObject BuildSurvivorBodyVisual(CharacterData ch, Transform parent, out bool usedCC0)
        {
            usedCC0 = false;
            var shader = ResolveToonShader();
            Color primary = ch != null ? ch.primaryColor : Color.white;
            Color accent = ch != null ? ch.accentColor : Color.yellow;
            Color skin = new Color(1.00f, 0.84f, 0.70f);
            Color pants = new Color(0.20f, 0.24f, 0.34f);

            string modelPath = ResolveCharacterModelPath(ch);
            GameObject prefab = !string.IsNullOrEmpty(modelPath) ? Resources.Load<GameObject>(modelPath) : null;
            if (prefab != null)
            {
                var inst = Object.Instantiate(prefab, parent, false);
                inst.name = $"CC0_{prefab.name}";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;

                // Strip colliders & disable unassigned Animators so the mesh holds a crisp idle silhouette
                var colliders = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < colliders.Length; i++) Object.Destroy(colliders[i]);
                var animators = inst.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < animators.Length; i++)
                {
                    if (animators[i].runtimeAnimatorController == null) animators[i].enabled = false;
                }

                string texPath = ResolveCharacterTexturePath(ch);
                Texture2D cc0Tex = !string.IsNullOrEmpty(texPath) ? Resources.Load<Texture2D>(texPath) : null;

                var renderers = inst.GetComponentsInChildren<Renderer>(true);
                Bounds combined = default;
                bool hasBounds = false;

                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null) continue;
                    if (IsBuiltinMedievalPropName(r.gameObject.name))
                    {
                        r.enabled = false;
                        continue;
                    }

                    // Preserve Quaternius multi-material slots (skin, shirt, pants, shoes, hair) blended with survivor palette!
                    var srcMats = r.sharedMaterials;
                    if (srcMats != null && srcMats.Length > 0)
                    {
                        var styledMats = new Material[srcMats.Length];
                        for (int m = 0; m < srcMats.Length; m++)
                        {
                            var sm = srcMats[m];
                            string mName = sm != null ? sm.name.ToLowerInvariant() : "";
                            Color baseCol = Color.white;
                            if (sm != null)
                            {
                                if (sm.HasProperty("_BaseColor")) baseCol = sm.GetColor("_BaseColor");
                                else if (sm.HasProperty("_Color")) baseCol = sm.GetColor("_Color");
                            }

                            Color matTint = baseCol;
                            if (mName.Contains("skin") || mName.Contains("face"))
                            {
                                matTint = Color.Lerp(baseCol, skin, 0.35f);
                            }
                            else if (mName.Contains("shirt") || mName.Contains("jacket") || mName.Contains("torso") ||
                                     mName.Contains("sweater") || mName.Contains("suit") || mName.Contains("hood") || mName.Contains("top"))
                            {
                                matTint = Color.Lerp(baseCol, primary, 0.62f);
                            }
                            else if (mName.Contains("tie") || mName.Contains("accent") || mName.Contains("belt") || mName.Contains("collar"))
                            {
                                matTint = Color.Lerp(baseCol, accent, 0.70f);
                            }
                            else if (mName.Contains("pant") || mName.Contains("leg") || mName.Contains("jean"))
                            {
                                matTint = Color.Lerp(baseCol, pants, 0.40f);
                            }
                            else if (mName.Contains("hair") || mName.Contains("shoe") || mName.Contains("boot") || mName.Contains("eye"))
                            {
                                matTint = baseCol;
                            }
                            else
                            {
                                matTint = Color.Lerp(baseCol, primary, 0.25f);
                            }

                            var mat = CreateStyledMaterial(shader, matTint, 0f);
                            if (cc0Tex != null)
                            {
                                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", cc0Tex);
                                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", cc0Tex);
                            }
                            styledMats[m] = mat;
                        }
                        r.sharedMaterials = styledMats;
                    }

                    if (!hasBounds)
                    {
                        combined = r.bounds;
                        hasBounds = true;
                    }
                    else
                    {
                        combined.Encapsulate(r.bounds);
                    }
                }

                float finalTopY = 1.88f;
                if (hasBounds && combined.size.y > 0.05f)
                {
                    float targetHeight = 1.94f;
                    float scale = targetHeight / combined.size.y;
                    inst.transform.localScale = Vector3.one * scale;
                    Vector3 localCenter = parent.InverseTransformPoint(combined.center);
                    Vector3 localMin = parent.InverseTransformPoint(combined.min);
                    inst.transform.localPosition = new Vector3(
                        -localCenter.x * scale,
                        -localMin.y * scale,
                        -localCenter.z * scale);
                    finalTopY = targetHeight;
                }

                AttachCharacterAccessories(ch, parent, shader, finalTopY);
                usedCC0 = true;
                return inst;
            }

            // Smooth non-voxel sculpted capsule/sphere fallback (ZERO voxel boxes!)
            var fallback = new GameObject("SmoothSurvivorFallback");
            fallback.transform.SetParent(parent, false);

            // Legs & boots (smooth capsules)
            CreateSmoothPart(PrimitiveType.Capsule, "LegL", new Vector3(-0.18f, 0.34f, 0f), new Vector3(0.24f, 0.36f, 0.24f), pants, shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Capsule, "LegR", new Vector3(0.18f, 0.34f, 0f), new Vector3(0.24f, 0.36f, 0.24f), pants, shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Sphere, "BootL", new Vector3(-0.18f, 0.11f, 0.06f), new Vector3(0.26f, 0.18f, 0.34f), new Color(0.14f, 0.14f, 0.18f), shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Sphere, "BootR", new Vector3(0.18f, 0.11f, 0.06f), new Vector3(0.26f, 0.18f, 0.34f), new Color(0.14f, 0.14f, 0.18f), shader, fallback.transform);

            // Sculpted torso + belt + shoulders
            CreateSmoothPart(PrimitiveType.Capsule, "Torso", new Vector3(0f, 0.98f, 0f), new Vector3(0.74f, 0.56f, 0.50f), primary, shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Cylinder, "Belt", new Vector3(0f, 0.68f, 0f), new Vector3(0.72f, 0.08f, 0.50f), accent, shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Sphere, "ShoulderL", new Vector3(-0.42f, 1.24f, 0f), new Vector3(0.28f, 0.26f, 0.28f), accent, shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Sphere, "ShoulderR", new Vector3(0.42f, 1.24f, 0f), new Vector3(0.28f, 0.26f, 0.28f), accent, shader, fallback.transform);

            // Smooth rounded head + comic eyes
            CreateSmoothPart(PrimitiveType.Sphere, "Head", new Vector3(0f, 1.68f, 0f), new Vector3(0.62f, 0.64f, 0.60f), skin, shader, fallback.transform);
            Color eyeInk = new Color(0.08f, 0.09f, 0.12f);
            CreateSmoothPart(PrimitiveType.Sphere, "EyeL", new Vector3(-0.13f, 1.72f, 0.26f), new Vector3(0.10f, 0.13f, 0.08f), eyeInk, shader, fallback.transform);
            CreateSmoothPart(PrimitiveType.Sphere, "EyeR", new Vector3(0.13f, 1.72f, 0.26f), new Vector3(0.10f, 0.13f, 0.08f), eyeInk, shader, fallback.transform);

            // Character-distinct smooth headgear
            if (ch != null && ch.id == CharacterId.ChefBuck)
            {
                CreateSmoothPart(PrimitiveType.Cylinder, "ChefBand", new Vector3(0f, 1.98f, 0f), new Vector3(0.56f, 0.14f, 0.56f), Color.white, shader, fallback.transform);
                CreateSmoothPart(PrimitiveType.Sphere, "ChefPuff", new Vector3(0f, 2.22f, 0f), new Vector3(0.74f, 0.44f, 0.70f), Color.white, shader, fallback.transform);
            }
            else if (ch != null && ch.id == CharacterId.SargeantSlaw)
            {
                CreateSmoothPart(PrimitiveType.Cylinder, "CopCap", new Vector3(0f, 2.02f, 0f), new Vector3(0.66f, 0.14f, 0.66f), primary, shader, fallback.transform);
                CreateSmoothPart(PrimitiveType.Sphere, "CopBadge", new Vector3(0f, 2.04f, 0.30f), new Vector3(0.16f, 0.16f, 0.08f), accent, shader, fallback.transform, null, 0.4f);
            }
            else if (ch != null && ch.id == CharacterId.VexSixShooter)
            {
                CreateSmoothPart(PrimitiveType.Capsule, "ArcadeVisor", new Vector3(0f, 1.74f, 0.24f), new Vector3(0.46f, 0.12f, 0.16f), accent, shader, fallback.transform, new Vector3(0f, 0f, 90f), 0.7f);
                CreateSmoothPart(PrimitiveType.Sphere, "HairCrest", new Vector3(0f, 2.02f, -0.02f), new Vector3(0.58f, 0.28f, 0.62f), primary, shader, fallback.transform);
            }
            else
            {
                CreateSmoothPart(PrimitiveType.Sphere, "SkaterHood", new Vector3(0f, 1.96f, -0.04f), new Vector3(0.68f, 0.44f, 0.68f), primary, shader, fallback.transform);
                CreateSmoothPart(PrimitiveType.Sphere, "HeadphoneL", new Vector3(-0.34f, 1.72f, 0f), new Vector3(0.14f, 0.22f, 0.22f), accent, shader, fallback.transform);
                CreateSmoothPart(PrimitiveType.Sphere, "HeadphoneR", new Vector3(0.34f, 1.72f, 0f), new Vector3(0.14f, 0.22f, 0.22f), accent, shader, fallback.transform);
            }

            return fallback;
        }

        private void BuildCharacterVisual(CharacterData ch)
        {
            if (_visualRoot != null) Destroy(_visualRoot.gameObject);
            _visualRoot = new GameObject("CharacterVisual").transform;
            _visualRoot.SetParent(transform, false);

            BuildSurvivorBodyVisual(ch, _visualRoot, out bool usedCC0);
            IsUsingCC0Model = usedCC0;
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
                _armPivots[i] = null;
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
            if (armIndex >= 0 && armIndex < ArmCount)
            {
                _armPivots[armIndex] = armPivot;
                _armBaseLocalPos[armIndex] = shoulderPos;
                _armRecoilOffsets[armIndex] = 0f;
            }

            if (weapon == null)
            {
                // Relaxed empty left arm hanging cleanly at side (smooth non-voxel capsules)
                CreateSmoothPart(PrimitiveType.Capsule, "IdleUpperArm", new Vector3(0f, -0.14f, 0f), new Vector3(0.19f, 0.20f, 0.19f), sleeveCol, shader, armPivot);
                CreateSmoothPart(PrimitiveType.Sphere, "IdleHand", new Vector3(0f, -0.34f, 0.02f), new Vector3(0.18f, 0.17f, 0.18f), skinCol, shader, armPivot);
                return;
            }

            if (isGutArm)
            {
                // Hilarious 3rd arm sprouting straight forward out of the belly!
                CreateSmoothPart(PrimitiveType.Capsule, "GutSleeve", new Vector3(0f, 0f, 0.12f), new Vector3(0.19f, 0.16f, 0.19f), sleeveCol, shader, armPivot, new Vector3(90f, 0f, 0f));
                CreateSmoothPart(PrimitiveType.Capsule, "GutForearm", new Vector3(0f, 0f, 0.32f), new Vector3(0.16f, 0.15f, 0.16f), skinCol, shader, armPivot, new Vector3(90f, 0f, 0f));
            }
            else
            {
                // Extended shooting arm aiming forward (+Z)
                CreateSmoothPart(PrimitiveType.Capsule, "ShoulderSleeve", new Vector3(0f, 0.02f, 0.08f), new Vector3(0.20f, 0.17f, 0.20f), sleeveCol, shader, armPivot, new Vector3(90f, 0f, 0f));
                CreateSmoothPart(PrimitiveType.Capsule, "Forearm", new Vector3(0f, -0.01f, 0.30f), new Vector3(0.17f, 0.16f, 0.17f), skinCol, shader, armPivot, new Vector3(90f, 0f, 0f));
            }

            var handMount = new GameObject("HandWeaponMount").transform;
            handMount.SetParent(armPivot, false);
            handMount.localPosition = new Vector3(0f, 0.01f, 0.44f);

            float barrelTipZ = BuildWeaponModel(weapon.Data.id, weapon.IsHackJob, handMount, shader);

            var tip = new GameObject("BarrelTip").transform;
            tip.SetParent(handMount, false);
            tip.localPosition = new Vector3(0f, 0.02f, barrelTipZ);
            _barrelTips[armIndex] = tip;

            // Chunky 3D cartoon muzzle flash starburst (3 crossed spiky star rays + hot white core)
            Color flashCol = weapon.IsHackJob ? weapon.ActiveColor : new Color(1.00f, 0.78f, 0.16f);
            var flashRoot = new GameObject("MuzzleFlashStarburst").transform;
            flashRoot.SetParent(handMount, false);
            flashRoot.localPosition = new Vector3(0f, 0.02f, barrelTipZ + 0.14f);
            var rayA = CreatePart("FlashRayA", Vector3.zero, new Vector3(0.46f, 0.12f, 0.12f), flashCol, shader, flashRoot, 1.85f);
            var rayB = CreatePart("FlashRayB", Vector3.zero, new Vector3(0.12f, 0.46f, 0.12f), flashCol, shader, flashRoot, 1.85f);
            var rayC = CreatePart("FlashRayC", new Vector3(0f, 0f, 0.08f), new Vector3(0.16f, 0.16f, 0.48f), flashCol, shader, flashRoot, 1.85f);
            rayA.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            rayB.transform.localRotation = Quaternion.Euler(0f, 0f, 22f);
            CreatePart("FlashCore", Vector3.zero, new Vector3(0.22f, 0.22f, 0.22f), new Color(1.00f, 0.98f, 0.86f), shader, flashRoot, 2.20f);

            _muzzleFlashes[armIndex] = flashRoot;
            _muzzleFlashRenderers[armIndex] = rayC.GetComponent<MeshRenderer>();
            flashRoot.gameObject.SetActive(false);
        }

        private bool TryBuildCC0WeaponPrefab(WeaponId id, bool isHackJob, Transform handMount, Shader shader, out float barrelTipZ)
        {
            barrelTipZ = 0.78f;
            string weaponPath = ResolveWeaponModelPath(id);
            if (string.IsNullOrEmpty(weaponPath)) return false;

            GameObject prefab = Resources.Load<GameObject>(weaponPath);
            if (prefab == null) return false;

            var inst = Object.Instantiate(prefab, handMount, false);
            inst.name = $"CC0_{prefab.name}";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.localRotation = Quaternion.identity;
            inst.transform.localScale = Vector3.one;

            var cols = inst.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < cols.Length; i++) Object.Destroy(cols[i]);
            var anims = inst.GetComponentsInChildren<Animator>(true);
            for (int i = 0; i < anims.Length; i++)
            {
                if (anims[i].runtimeAnimatorController == null) anims[i].enabled = false;
            }

            // Style Quaternius weapon materials with ToonMallURP while preserving metallic/wood contrast
            var renderers = inst.GetComponentsInChildren<Renderer>(true);
            Bounds combined = default;
            bool hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null) continue;
                var srcMats = r.sharedMaterials;
                if (srcMats != null && srcMats.Length > 0)
                {
                    var styled = new Material[srcMats.Length];
                    for (int m = 0; m < srcMats.Length; m++)
                    {
                        var sm = srcMats[m];
                        Color col = new Color(0.24f, 0.27f, 0.33f);
                        if (sm != null)
                        {
                            if (sm.HasProperty("_BaseColor")) col = sm.GetColor("_BaseColor");
                            else if (sm.HasProperty("_Color")) col = sm.GetColor("_Color");
                        }
                        if (isHackJob)
                        {
                            Color hjGlow = id == WeaponId.Sniper
                                ? new Color(1.00f, 0.26f, 0.36f)
                                : new Color(1.00f, 0.42f, 0.10f);
                            col = Color.Lerp(col, hjGlow, 0.28f);
                        }
                        styled[m] = CreateStyledMaterial(shader, col, isHackJob ? 0.25f : 0f);
                    }
                    r.sharedMaterials = styled;
                }
                if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                else combined.Encapsulate(r.bounds);
            }

            float targetLen = id == WeaponId.Pistol ? 0.56f
                : (id == WeaponId.Sniper ? 1.12f
                : (id == WeaponId.SMG ? 0.72f : 0.90f));

            if (hasBounds)
            {
                Vector3 localSize = handMount.InverseTransformVector(combined.size);
                localSize = new Vector3(Mathf.Abs(localSize.x), Mathf.Abs(localSize.y), Mathf.Abs(localSize.z));
                // Orient the gun's longest horizontal axis along +Z (barrel forward)
                if (localSize.x > localSize.z * 1.15f)
                {
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                }
                float maxAxis = Mathf.Max(0.05f, Mathf.Max(localSize.x, Mathf.Max(localSize.y, localSize.z)));
                float scale = targetLen / maxAxis;
                inst.transform.localScale = Vector3.one * scale;
                inst.transform.localPosition = new Vector3(0f, 0.02f, targetLen * 0.28f);
            }

            barrelTipZ = targetLen * 0.86f;

            // Layer signature HackJob attachments cleanly onto the real Quaternius 3D gun!
            if (isHackJob)
            {
                if (id == WeaponId.Shotgun)
                {
                    CreatePart("DragonSprayCan", new Vector3(0.14f, 0.02f, barrelTipZ * 0.52f), new Vector3(0.12f, 0.18f, 0.24f), new Color(0.86f, 0.90f, 0.95f), shader, handMount, 0.35f);
                    CreatePart("DragonIgniteCage", new Vector3(0f, 0.06f, barrelTipZ + 0.06f), new Vector3(0.22f, 0.20f, 0.18f), new Color(1.00f, 0.36f, 0.06f), shader, handMount, 1.55f);
                    barrelTipZ += 0.14f;
                }
                else if (id == WeaponId.Pistol)
                {
                    CreatePart("PistolPPBarrel", new Vector3(0f, 0.05f, barrelTipZ + 0.08f), new Vector3(0.24f, 0.24f, 0.24f), new Color(1.00f, 0.44f, 0.08f), shader, handMount, 1.60f);
                    barrelTipZ += 0.20f;
                }
                else if (id == WeaponId.Sniper)
                {
                    CreatePart("BarretteBrake", new Vector3(0f, 0.04f, barrelTipZ + 0.08f), new Vector3(0.28f, 0.18f, 0.20f), new Color(1.00f, 0.22f, 0.34f), shader, handMount, 1.50f);
                    barrelTipZ += 0.18f;
                }
            }

            IsUsingCC0WeaponModels = true;
            return true;
        }

        private float BuildWeaponModel(WeaponId id, bool isHackJob, Transform handMount, Shader shader)
        {
            if (TryBuildCC0WeaponPrefab(id, isHackJob, handMount, shader, out float cc0BarrelTipZ))
            {
                return cc0BarrelTipZ;
            }

            Color gunSteel = new Color(0.24f, 0.27f, 0.33f);
            Color darkSteel = new Color(0.14f, 0.16f, 0.21f);
            Color chrome = new Color(0.86f, 0.90f, 0.95f);
            Color wood = new Color(0.60f, 0.35f, 0.16f);
            Color brightWood = new Color(0.84f, 0.44f, 0.14f);
            Color gold = new Color(1.00f, 0.80f, 0.18f);

            switch (id)
            {
                case WeaponId.Shotgun:
                    // Chunky cartoon double-wide shotgun barrel + oversized pump grip + brass shell rack
                    CreatePart("ShotgunStock", new Vector3(0f, -0.04f, -0.08f), new Vector3(0.18f, 0.22f, 0.28f), wood, shader, handMount);
                    CreatePart("ShotgunReceiver", new Vector3(0f, 0.02f, 0.16f), new Vector3(0.24f, 0.22f, 0.36f), gunSteel, shader, handMount);
                    CreatePart("ShotgunShellStrip", new Vector3(0.13f, 0.03f, 0.16f), new Vector3(0.05f, 0.10f, 0.24f), new Color(0.92f, 0.18f, 0.16f), shader, handMount);
                    CreatePart("ShotgunBarrelL", new Vector3(-0.065f, 0.07f, 0.50f), new Vector3(0.11f, 0.12f, 0.62f), darkSteel, shader, handMount);
                    CreatePart("ShotgunBarrelR", new Vector3(0.065f, 0.07f, 0.50f), new Vector3(0.11f, 0.12f, 0.62f), darkSteel, shader, handMount);
                    CreatePart("ShotgunPump", new Vector3(0f, -0.05f, 0.46f), new Vector3(0.24f, 0.16f, 0.32f), brightWood, shader, handMount);
                    if (isHackJob)
                    {
                        CreatePart("DragonSprayCan", new Vector3(0.16f, 0.02f, 0.44f), new Vector3(0.14f, 0.20f, 0.26f), chrome, shader, handMount, 0.35f);
                        CreatePart("DragonCanCap", new Vector3(0.16f, 0.14f, 0.44f), new Vector3(0.10f, 0.08f, 0.10f), new Color(1.00f, 0.38f, 0.06f), shader, handMount, 1.35f);
                        CreatePart("DragonIgniteCage", new Vector3(0f, 0.07f, 0.84f), new Vector3(0.26f, 0.22f, 0.20f), new Color(1.00f, 0.36f, 0.06f), shader, handMount, 1.55f);
                        return 0.94f;
                    }
                    return 0.84f;

                case WeaponId.Pistol:
                    CreatePart("PistolGrip", new Vector3(0f, -0.10f, 0.02f), new Vector3(0.15f, 0.24f, 0.15f), darkSteel, shader, handMount);
                    CreatePart("PistolGuard", new Vector3(0f, -0.06f, 0.14f), new Vector3(0.08f, 0.09f, 0.14f), gunSteel, shader, handMount);
                    CreatePart("PistolSlide", new Vector3(0f, 0.06f, 0.22f), new Vector3(0.18f, 0.19f, 0.40f), isHackJob ? new Color(0.38f, 0.16f, 0.12f) : chrome, shader, handMount);
                    CreatePart("PistolRearSight", new Vector3(0f, 0.17f, 0.06f), new Vector3(0.14f, 0.06f, 0.06f), darkSteel, shader, handMount);
                    CreatePart("PistolFrontSight", new Vector3(0f, 0.17f, 0.38f), new Vector3(0.06f, 0.06f, 0.06f), new Color(1.00f, 0.28f, 0.16f), shader, handMount, 0.85f);
                    if (isHackJob)
                    {
                        CreatePart("PistolPPBarrel", new Vector3(0f, 0.06f, 0.50f), new Vector3(0.26f, 0.26f, 0.28f), new Color(1.00f, 0.44f, 0.08f), shader, handMount, 1.60f);
                        CreatePart("PistolPPGlowRing", new Vector3(0f, 0.06f, 0.64f), new Vector3(0.28f, 0.28f, 0.08f), new Color(1.00f, 0.82f, 0.16f), shader, handMount, 1.80f);
                        return 0.70f;
                    }
                    return 0.46f;

                case WeaponId.BrassKnuckles:
                    CreatePart("KnucklePalmBar", new Vector3(0f, -0.02f, 0.06f), new Vector3(0.32f, 0.16f, 0.12f), gold, shader, handMount, 0.55f);
                    CreatePart("KnuckleFrontBridge", new Vector3(0f, 0.02f, 0.18f), new Vector3(0.36f, 0.20f, 0.12f), new Color(1.00f, 0.88f, 0.30f), shader, handMount, 0.90f);
                    for (int s = 0; s < 4; s++)
                    {
                        float sx = -0.12f + s * 0.08f;
                        CreatePart($"KnuckleStud_{s}", new Vector3(sx, 0.02f, 0.26f), new Vector3(0.065f, 0.12f, 0.08f), new Color(1.00f, 0.95f, 0.56f), shader, handMount, 1.15f);
                    }
                    return 0.32f;

                case WeaponId.Sniper:
                    CreatePart("SniperStock", new Vector3(0f, -0.02f, 0.00f), new Vector3(0.18f, 0.20f, 0.40f), wood, shader, handMount);
                    CreatePart("SniperReceiver", new Vector3(0f, 0.04f, 0.28f), new Vector3(0.18f, 0.18f, 0.36f), gunSteel, shader, handMount);
                    CreatePart("SniperScopeMount", new Vector3(0f, 0.15f, 0.28f), new Vector3(0.10f, 0.08f, 0.22f), darkSteel, shader, handMount);
                    CreatePart("SniperScopeTube", new Vector3(0f, 0.22f, 0.30f), new Vector3(0.16f, 0.16f, 0.44f), gunSteel, shader, handMount);
                    CreatePart("SniperScopeLensF", new Vector3(0f, 0.22f, 0.53f), new Vector3(0.18f, 0.18f, 0.06f), new Color(0.28f, 0.94f, 1.00f), shader, handMount, 1.40f);
                    if (isHackJob)
                    {
                        CreatePart("BarretteBarrelL", new Vector3(-0.085f, 0.05f, 0.66f), new Vector3(0.10f, 0.11f, 0.96f), darkSteel, shader, handMount);
                        CreatePart("BarretteBarrelR", new Vector3(0.085f, 0.05f, 0.66f), new Vector3(0.10f, 0.11f, 0.96f), darkSteel, shader, handMount);
                        CreatePart("BarretteBrake", new Vector3(0f, 0.05f, 1.18f), new Vector3(0.32f, 0.20f, 0.22f), new Color(1.00f, 0.22f, 0.34f), shader, handMount, 1.50f);
                        return 1.30f;
                    }
                    CreatePart("SniperBarrel", new Vector3(0f, 0.05f, 0.64f), new Vector3(0.12f, 0.12f, 0.90f), darkSteel, shader, handMount);
                    CreatePart("SniperMuzzleBrake", new Vector3(0f, 0.05f, 1.10f), new Vector3(0.22f, 0.16f, 0.16f), chrome, shader, handMount);
                    return 1.18f;

                case WeaponId.AR:
                    CreatePart("ArStock", new Vector3(0f, 0.00f, -0.06f), new Vector3(0.16f, 0.20f, 0.28f), darkSteel, shader, handMount);
                    CreatePart("ArReceiver", new Vector3(0f, 0.04f, 0.22f), new Vector3(0.20f, 0.21f, 0.42f), gunSteel, shader, handMount);
                    CreatePart("ArMag", new Vector3(0f, -0.16f, 0.28f), new Vector3(0.11f, 0.28f, 0.14f), darkSteel, shader, handMount);
                    CreatePart("ArShroud", new Vector3(0f, 0.05f, 0.54f), new Vector3(0.16f, 0.16f, 0.32f), new Color(0.28f, 0.33f, 0.40f), shader, handMount);
                    CreatePart("ArBarrel", new Vector3(0f, 0.05f, 0.76f), new Vector3(0.11f, 0.11f, 0.28f), darkSteel, shader, handMount);
                    CreatePart("ArCarryHandle", new Vector3(0f, 0.18f, 0.22f), new Vector3(0.11f, 0.10f, 0.30f), chrome, shader, handMount);
                    return 0.90f;

                case WeaponId.SMG:
                    CreatePart("SmgBody", new Vector3(0f, 0.04f, 0.18f), new Vector3(0.20f, 0.21f, 0.38f), gunSteel, shader, handMount);
                    CreatePart("SmgStripe", new Vector3(0f, 0.08f, 0.18f), new Vector3(0.22f, 0.06f, 0.32f), gold, shader, handMount, 0.45f);
                    CreatePart("SmgDrumMag", new Vector3(0f, -0.14f, 0.24f), new Vector3(0.26f, 0.26f, 0.18f), darkSteel, shader, handMount);
                    CreatePart("SmgBarrel", new Vector3(0f, 0.05f, 0.44f), new Vector3(0.12f, 0.12f, 0.22f), darkSteel, shader, handMount);
                    return 0.58f;

                case WeaponId.GrenadeLauncher:
                    CreatePart("GlStock", new Vector3(0f, -0.02f, -0.04f), new Vector3(0.18f, 0.20f, 0.26f), wood, shader, handMount);
                    CreatePart("GlTube", new Vector3(0f, 0.07f, 0.36f), new Vector3(0.24f, 0.24f, 0.58f),
                        isHackJob ? new Color(0.24f, 0.38f, 0.22f) : new Color(0.32f, 0.48f, 0.28f), shader, handMount);
                    CreatePart("GlRotaryDrum", new Vector3(0f, -0.04f, 0.24f), new Vector3(0.32f, 0.28f, 0.26f), darkSteel, shader, handMount);
                    CreatePart("GlMuzzleRing", new Vector3(0f, 0.07f, 0.66f), new Vector3(0.28f, 0.28f, 0.10f), isHackJob ? gold : gunSteel, shader, handMount, isHackJob ? 1.35f : 0f);
                    if (isHackJob)
                    {
                        CreatePart("ChinaLakeStarL", new Vector3(-0.14f, 0.07f, 0.40f), new Vector3(0.05f, 0.16f, 0.16f), gold, shader, handMount, 1.35f);
                        CreatePart("ChinaLakeStarR", new Vector3(0.14f, 0.07f, 0.40f), new Vector3(0.05f, 0.16f, 0.16f), gold, shader, handMount, 1.35f);
                    }
                    return 0.76f;

                case WeaponId.FlameThrower:
                    CreatePart("FlameTank", new Vector3(0f, -0.08f, 0.16f), new Vector3(0.28f, 0.26f, 0.38f),
                        isHackJob ? new Color(0.92f, 0.18f, 0.24f) : new Color(0.96f, 0.22f, 0.14f), shader, handMount);
                    CreatePart("FlameTankBand", new Vector3(0f, -0.08f, 0.16f), new Vector3(0.30f, 0.28f, 0.10f), gold, shader, handMount);
                    CreatePart("FlamePipe", new Vector3(0f, 0.06f, 0.46f), new Vector3(0.15f, 0.15f, 0.56f), gunSteel, shader, handMount);
                    if (isHackJob)
                    {
                        CreatePart("HooverNozzleNeck", new Vector3(0f, 0.06f, 0.76f), new Vector3(0.26f, 0.22f, 0.16f), chrome, shader, handMount);
                        CreatePart("HooverFunnel", new Vector3(0f, 0.06f, 0.90f), new Vector3(0.42f, 0.28f, 0.18f), new Color(0.24f, 0.90f, 1.00f), shader, handMount, 1.55f);
                        return 1.02f;
                    }
                    CreatePart("FlamePilot", new Vector3(0f, 0.08f, 0.78f), new Vector3(0.18f, 0.18f, 0.18f), new Color(1.00f, 0.54f, 0.08f), shader, handMount, 1.65f);
                    return 0.84f;

                case WeaponId.ChastityBelt:
                    CreatePart("BeltLockBody", new Vector3(0f, 0.02f, 0.20f), new Vector3(0.34f, 0.34f, 0.16f), chrome, shader, handMount, 0.55f);
                    CreatePart("BeltLockArch", new Vector3(0f, 0.24f, 0.20f), new Vector3(0.24f, 0.16f, 0.10f), gunSteel, shader, handMount);
                    CreatePart("BeltKeyhole", new Vector3(0f, 0.02f, 0.29f), new Vector3(0.08f, 0.14f, 0.05f), darkSteel, shader, handMount);
                    CreatePart("BeltAuraRim", new Vector3(0f, 0.02f, 0.20f), new Vector3(0.38f, 0.08f, 0.18f), new Color(0.44f, 0.84f, 1.00f), shader, handMount, 1.25f);
                    return 0.36f;

                default:
                    CreatePart("DefaultGun", new Vector3(0f, 0.02f, 0.24f), new Vector3(0.18f, 0.20f, 0.58f), gunSteel, shader, handMount);
                    return 0.58f;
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
            // Snappy backward weapon recoil kick (Spec 023 combat juice!)
            _armRecoilOffsets[armIndex] = Mathf.Min(0.24f, _armRecoilOffsets[armIndex] + 0.16f);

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

            // Clean 3rd-Person Mouse-Steer Camera & Facing (Spec 023):
            // Mouse X turns BOTH player facing AND camera yaw locked directly behind the player (CameraYaw == FacingYaw,
            // zero deadzone lag, zero rubber-banding). Mouse Y gently tilts pitch inside 20..42 deg (default 30 deg).
            // Clean fallback steering via Q/E, LB/RB, or Gamepad Right Stick when pointer lock is not active.
            var camCfg = CameraCfg ?? new CameraConfig();
            var ctrlCfg = ControlCfg ?? new ControlConfig();
            float yawSens = ctrlCfg.mouseYawSensitivity > 0.05f ? ctrlCfg.mouseYawSensitivity : 2.4f;
            float pitchSens = ctrlCfg.mousePitchSensitivity > 0.05f ? ctrlCfg.mousePitchSensitivity : 1.6f;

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

            // Spec 023: Never display crosshair reticle or floor aim-cone clutter
            if (_reticleVisual != null && _reticleVisual.gameObject.activeSelf)
            {
                _reticleVisual.gameObject.SetActive(false);
            }

            // Skater Tina momentum passive
            if (Stats.Character.id == CharacterId.SkaterTina)
            {
                if (moveInput.sqrMagnitude > 0.05f || IsSliding)
                    Stats.SkaterMomentumSpeed = Mathf.Min(10f, Stats.SkaterMomentumSpeed + dt * 1.5f);
                else
                    Stats.SkaterMomentumSpeed = Mathf.Max(0f, Stats.SkaterMomentumSpeed - dt * 3.0f);
            }

            // Slide trigger (LeftCtrl / LeftShift / Gamepad B) — disabled while mounted on a Segway!
            if (IsMountedOnSegway)
            {
                IsSliding = false;
                _slideTimer = 0f;
                float spd = Stats.EffectiveMoveSpeed * SegwaySpeedMult;
                float accel = SegwayAccel;
                Velocity.x = Mathf.Lerp(Velocity.x, moveInput.x * spd, Mathf.Clamp01(accel * dt));
                Velocity.z = Mathf.Lerp(Velocity.z, moveInput.z * spd, Mathf.Clamp01(accel * dt));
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
                int smashed = Mall.DamageStorefrontWindowsInRadius(pos + smashDir * 0.55f, smashRad, smashDmg, Velocity);
                if (smashed > 0)
                {
                    ScreenShake = Mathf.Min(0.55f, ScreenShake + (IsMountedOnSegway ? 0.18f : 0.16f));
                }
            }

            Vector2 resolved = Mall.ResolvePlayerWallsXZ(pos.x, pos.z, pRad, pos.y, _lastValidInteriorXZ);
            pos.x = resolved.x;
            pos.z = resolved.y;

            // Segways cannot fall off 2F balcony ledges (escalator slopes remain completely smooth!)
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

            float floorY = Mall.SampleFloorHeight(pos.x, pos.z, out Vector3 floorNormal, pos.y);
            pos.y += Velocity.y * dt;

            // Keep downhill escalator walking/sliding/riding smoothly glued to the ramp without triggering false airtime
            float snapTol = IsMountedOnSegway ? 0.85f : 0.45f;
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

            // Update Segway travel yaw & lean tilt while mounted
            Vector3 flatVel = new Vector3(Velocity.x, 0f, Velocity.z);
            float flatSpeed = flatVel.magnitude;
            if (IsMountedOnSegway)
            {
                float maxRideSpd = Mathf.Max(1f, Stats.EffectiveMoveSpeed * SegwaySpeedMult);
                if (flatSpeed > 0.35f)
                {
                    float desiredYaw = Mathf.Atan2(flatVel.x, flatVel.z) * Mathf.Rad2Deg;
                    float yawDelta = Mathf.DeltaAngle(SegwayTravelYaw, desiredYaw);
                    SegwayTravelYaw = Mathf.MoveTowardsAngle(SegwayTravelYaw, desiredYaw, 360f * dt);

                    float targetPitch = Mathf.Clamp01(flatSpeed / maxRideSpd) * SegwayLeanMaxPitch;
                    float targetRoll = Mathf.Clamp(-yawDelta * 0.22f, -SegwayLeanMaxRoll, SegwayLeanMaxRoll);
                    SegwayLeanPitch = Mathf.Lerp(SegwayLeanPitch, targetPitch, Mathf.Clamp01(10f * dt));
                    SegwayLeanRoll = Mathf.Lerp(SegwayLeanRoll, targetRoll, Mathf.Clamp01(10f * dt));
                }
                else
                {
                    SegwayLeanPitch = Mathf.Lerp(SegwayLeanPitch, 0f, Mathf.Clamp01(8f * dt));
                    SegwayLeanRoll = Mathf.Lerp(SegwayLeanRoll, 0f, Mathf.Clamp01(8f * dt));
                }
            }

            // Face active aim/target direction (weapons work identically while riding a Segway!)
            Vector3 bodyFace = VisualFacingDirection.sqrMagnitude > 0.01f ? VisualFacingDirection : AimDirection;
            bodyFace.y = 0f;
            if (bodyFace.sqrMagnitude > 0.01f)
            {
                Quaternion aimRot = Quaternion.LookRotation(bodyFace.normalized, Vector3.up);
                if (IsMountedOnSegway)
                {
                    // Subtle rider lean tilt on top of facing
                    Quaternion lean = Quaternion.Euler(SegwayLeanPitch * 0.45f, 0f, SegwayLeanRoll * 0.45f);
                    _visualRoot.rotation = Quaternion.Slerp(_visualRoot.rotation, aimRot * lean, Mathf.Clamp01(18f * dt));
                }
                else
                {
                    _visualRoot.rotation = Quaternion.Slerp(_visualRoot.rotation, aimRot, Mathf.Clamp01(20f * dt));
                }
            }

            // Subtle per-arm yaw toward independent auto targets (or straight forward in manual/idle)
            Vector3 visualFwd = _visualRoot != null ? _visualRoot.forward : Vector3.forward;
            visualFwd.y = 0f;
            if (visualFwd.sqrMagnitude < 0.001f) visualFwd = Vector3.forward;
            visualFwd.Normalize();
            float baseYaw = Mathf.Atan2(visualFwd.x, visualFwd.z) * Mathf.Rad2Deg;
            for (int a = 0; a < ArmCount; a++)
            {
                var pivot = _armPivots[a];
                if (pivot == null) continue;
                Quaternion desiredLocal = Quaternion.identity;
                if (_armAimOverrides[a].HasValue)
                {
                    Vector3 d = _armAimOverrides[a].Value;
                    d.y = 0f;
                    if (d.sqrMagnitude > 0.001f)
                    {
                        float armYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                        float relYaw = Mathf.Clamp(Mathf.DeltaAngle(baseYaw, armYaw), -75f, 75f);
                        desiredLocal = Quaternion.Euler(0f, relYaw, 0f);
                    }
                }
                pivot.localRotation = Quaternion.Slerp(pivot.localRotation, desiredLocal, Mathf.Clamp01(22f * dt));

                // Smooth spring-back weapon recoil kick along local -Z
                if (_armRecoilOffsets[a] > 0.0005f)
                {
                    _armRecoilOffsets[a] = Mathf.MoveTowards(_armRecoilOffsets[a], 0f, dt * 1.45f);
                }
                else
                {
                    _armRecoilOffsets[a] = 0f;
                }
                Vector3 basePos = _armBaseLocalPos[a];
                pivot.localPosition = new Vector3(basePos.x, basePos.y, basePos.z - _armRecoilOffsets[a]);
            }

            if (IsMountedOnSegway)
            {
                float humBuzz = flatSpeed > 0.5f ? Mathf.Sin(Time.time * 28f) * 0.012f : 0f;
                _visualRoot.localPosition = new Vector3(0f, SegwayPlatformOffset + humBuzz, 0f);
                _visualRoot.localScale = Vector3.one;
            }
            else
            {
                float bob = IsGrounded && flatVel.sqrMagnitude > 1f ? Mathf.Abs(Mathf.Sin(Time.time * 14f)) * 0.14f : 0f;
                _visualRoot.localPosition = new Vector3(0f, bob, 0f);
                _visualRoot.localScale = IsSliding ? new Vector3(1.15f, 0.62f, 1.2f) : Vector3.one;
            }

            // Clean 3rd-Person Mouse-Steer Camera (Spec 023): rock-steady below Floor2Y = 14.5 with zero height pumping!
            UpdateDynamicCamera(dt, flatSpeed);
        }

        private void UpdateDynamicCamera(float dt, float flatSpeed)
        {
            if (_cam == null || Mall == null) return;
            var cfg = CameraCfg ?? new CameraConfig();
            Vector3 pos = transform.position;
            float floor2Y = Mall.Floor2Y;
            float roofLimitY = (Mall.ScaleConfig != null ? Mall.ScaleConfig.roofHeight : 28.0f) - 1.5f;

            bool onFloor2 = pos.y >= floor2Y - cfg.floor2PlayerThresholdOffset;
            float maxUnder2FY = floor2Y - cfg.under2FMaxHeightOffset;

            float minPitch = cfg.pitchMinDeg > 5f ? cfg.pitchMinDeg : 20f;
            float maxPitch = cfg.pitchMaxDeg > minPitch ? cfg.pitchMaxDeg : 42f;
            float targetPitch = Mathf.Clamp(_userPitchDeg, minPitch, maxPitch);
            float targetDist = cfg.atriumDist;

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
                targetDist = Mathf.Lerp(targetDist, cfg.floor2Dist, climbT);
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
            Vector3 desiredAimLook = lookFwd * aimMax;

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

            // Comfortable capped screen shake (<= 1.1 hard ceiling, gentle visual amplitude so rapid combat stays smooth!)
            if (ScreenShake > 1.1f) ScreenShake = 1.1f;
            if (ScreenShake > 0f) ScreenShake = Mathf.Max(0f, ScreenShake - safeDt * 3.4f);
            Vector3 shakeOffset = UnityEngine.Random.insideUnitSphere * (ScreenShake * 0.22f);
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
            ScreenShake = Mathf.Min(0.55f, ScreenShake + (reduced > 0f ? 0.36f : 0.18f));
            Velocity += knockDir.normalized * 6.5f;
            AudioSynth.Instance?.PlayHurt();

            if (Stats.Character.id == CharacterId.SkaterTina) Stats.SkaterMomentumSpeed *= 0.5f;
            thornsReflect = Stats.Thorns;
            return true;
        }
    }
}
