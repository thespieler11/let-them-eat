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
    /// - Space = Jump / Multi-Jump | Shift/Ctrl = Slope-Boosted Slide down 2-story escalators!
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

        private int _jumpsUsed;
        private float _slideTimer;
        private Vector3 _slideDir;
        private Transform _visualRoot;
        private Transform _reticleVisual;
        private Transform _muzzleFlash;
        private float _muzzleFlashTimer;
        private float _muzzlePulseCooldown;
        private Camera _cam;

        public void Initialize(RunStats stats, MallGenerator mall, Camera cam)
        {
            Stats = stats;
            Mall = mall;
            _cam = cam;
            transform.position = new Vector3(0f, 0.2f, 0f);
            Velocity = Vector3.zero;
            AimDirection = Vector3.forward;
            CameraYaw = 0f;
            CameraPitch = 48f;
            InvulnTimer = 0f;
            _muzzleFlashTimer = 0f;
            _muzzlePulseCooldown = 0f;

            BuildCharacterVisual(stats.Character);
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
            CreatePart("WeaponProp", new Vector3(0.48f, 1.05f, 0.55f), new Vector3(0.20f, 0.22f, 0.95f), new Color(0.24f, 0.26f, 0.30f), shader, _visualRoot);

            // Brief glowing orange muzzle-flash cube at weapon barrel tip
            var flashGo = CreatePart("MuzzleFlash", new Vector3(0.48f, 1.06f, 1.12f), new Vector3(0.32f, 0.32f, 0.36f),
                new Color(1.00f, 0.56f, 0.12f), shader, _visualRoot, 1.35f);
            _muzzleFlash = flashGo.transform;
            _muzzleFlash.gameObject.SetActive(false);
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

            if (_muzzleFlash != null)
            {
                if (_muzzlePulseCooldown > 0f) _muzzlePulseCooldown -= dt;
                if (IsFiring && _muzzlePulseCooldown <= 0f)
                {
                    _muzzleFlashTimer = 0.048f;
                    _muzzlePulseCooldown = 0.11f;
                    _muzzleFlash.localRotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
                }
                if (_muzzleFlashTimer > 0f)
                {
                    _muzzleFlashTimer -= dt;
                    float pulse = Mathf.Clamp01(_muzzleFlashTimer / 0.048f);
                    float s = Mathf.Lerp(0.55f, 1.15f, pulse);
                    _muzzleFlash.localScale = new Vector3(0.32f * s, 0.32f * s, 0.38f * s);
                    if (!_muzzleFlash.gameObject.activeSelf) _muzzleFlash.gameObject.SetActive(true);
                }
                else if (_muzzleFlash.gameObject.activeSelf)
                {
                    _muzzleFlash.gameObject.SetActive(false);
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

            // Jump & Multi-Jump
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (IsGrounded || _jumpsUsed < Stats.ExtraJumps)
                {
                    Velocity.y = 12.2f;
                    if (!IsGrounded) _jumpsUsed++;
                    IsGrounded = false;
                    AudioSynth.Instance?.PlayJump();
                }
            }

            Velocity.y -= 28f * dt;

            Vector3 pos = transform.position;
            pos.x += Velocity.x * dt;
            pos.z += Velocity.z * dt;
            Vector2 resolved = Mall.ResolveWallsXZ(pos.x, pos.z, 0.55f, pos.y);
            pos.x = resolved.x;
            pos.z = resolved.y;

            float floorY = Mall.SampleFloorHeight(pos.x, pos.z, out Vector3 floorNormal, pos.y);
            pos.y += Velocity.y * dt;
            if (pos.y <= floorY)
            {
                pos.y = floorY;
                Velocity.y = 0f;
                IsGrounded = true;
                _jumpsUsed = 0;

                if (IsSliding && floorNormal.y < 0.99f)
                {
                    Vector3 downhill = new Vector3(floorNormal.x, 0f, floorNormal.z).normalized;
                    Velocity.x += downhill.x * 28f * dt;
                    Velocity.z += downhill.z * 28f * dt;
                }
            }
            else
            {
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
            Stats.CurrentHp = Mathf.Max(0f, Stats.CurrentHp - reduced);
            InvulnTimer = 0.42f;
            ScreenShake = Mathf.Min(1.2f, ScreenShake + 0.65f);
            Velocity += knockDir.normalized * 6.5f;
            AudioSynth.Instance?.PlayHurt();

            if (Stats.Character.id == CharacterId.SkaterTina) Stats.SkaterMomentumSpeed *= 0.5f;
            thornsReflect = Stats.Thorns;
            return true;
        }
    }
}
