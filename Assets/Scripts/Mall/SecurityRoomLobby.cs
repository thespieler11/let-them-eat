using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Player;

namespace LetThemEat.Mall
{
    public enum LobbyStationKind
    {
        None = 0,
        Lockers = 1,
        Upgrades = 2,
        Codex = 3,
        PatrolDoor = 4
    }

    /// <summary>
    /// Physically walkable 3D Mall Security / Control Room Lobby (Spec 019 + #152).
    /// The player spawns directly inside the Control Room and walks around with WASD / Left Stick
    /// to interact with:
    ///   - Character Lockers ([F] LOCKERS -> Character Select with 4 cartoon portraits)
    ///   - Storefront Rentals Diorama Table ([F] UPGRADES -> Mall Bucks Lv.0-5 permanent upgrades)
    ///   - Corkboard Evidence Board & CRT Terminal ([F] CODEX -> HackJob Codex 0/9 & Shift Checklist)
    ///   - PATROL Security Door ([F] START PATROL -> launch run into the Mall)
    /// Also features a wall of 6 live animated CCTV monitors showing Romero zombies shambling in the mall,
    /// a security desk with coffee mug & pink donut box, and a cosmetic Segway charging dock.
    /// </summary>
    public class SecurityRoomLobby : MonoBehaviour
    {
        public static readonly Vector3 DefaultRoomOrigin = new Vector3(28.8f, 0f, -46.4f);

        private const float RoomHalfW = 6.8f;
        private const float RoomHalfD = 5.4f;
        private const float RoomHeight = 4.6f;
        private const float PlayerRadius = 0.55f;
        private const float WalkSpeed = 6.4f;

        // Interactive station local positions inside the attached Control Room (North +Z opens straight onto Grand Court!)
        private static readonly Vector3 LockersPos    = new Vector3(5.45f, 0f, 0.70f);
        private static readonly Vector3 DioramaPos    = new Vector3(-2.55f, 0f, -2.05f);
        private static readonly Vector3 CodexPos      = new Vector3(-5.65f, 0f, -0.25f);
        private static readonly Vector3 PatrolDoorPos = new Vector3(0.00f, 0f, 4.55f);

        // Rectangular solid furniture obstacles in local XZ (minX, maxX, minZ, maxZ)
        private static readonly Rect DeskObstacle    = Rect.MinMaxRect(-6.10f, -1.95f, 2.75f, 4.45f);
        private static readonly Rect DioramaObstacle = Rect.MinMaxRect(-3.95f, -1.15f, -3.15f, -0.95f);
        private static readonly Rect LockerObstacle  = Rect.MinMaxRect(5.80f, 6.85f, -1.25f, 2.65f);

        public bool IsActive { get; private set; }
        public bool IsUsingCC0SurvivorModel { get; private set; }
        public LobbyStationKind NearestStation { get; private set; } = LobbyStationKind.None;
        public string NearestStationPrompt { get; private set; } = "";
        public Vector3 PlayerLocalPos => _playerLocalPos;
        public Vector3 RoomWorldOrigin => _roomOrigin;
        public Vector3 PlayerWorldPos => _roomOrigin + _playerLocalPos;
        public float PlayerYaw => _playerYaw;
        public bool IsPatrolDoorOpen => _patrolDoorOpen;
        public bool IsPatrolDoorSlammed => _patrolDoorSlammed;
        public bool CoopPreviewEnabled { get; private set; }
        public Vector3 P2LocalPos => _p2LocalPos;
        public Vector3 P2WorldPos => _roomOrigin + _p2LocalPos;
        public float P2Yaw => _p2Yaw;
        public Vector3 GetP2BadgeWorldPosition() => _roomOrigin + _p2LocalPos + Vector3.up * 2.25f;

        private Vector3 _roomOrigin = DefaultRoomOrigin;
        private GameObject _root;
        private Transform _avatarRoot;
        private Transform _avatarVisual;
        private Transform _p2AvatarRoot;
        private Transform _p2AvatarVisual;
        private CharacterData _p2PreviewCharData;
        private Transform _dioramaShopsRoot;
        private Transform _codexCardsRoot;
        private Transform _checklistRoot;
        private Transform _patrolDoorLeafLPivot;
        private Transform _patrolDoorLeafRPivot;
        private MeshRenderer _patrolSignRenderer;
        private readonly List<Transform> _flagshipSpinners = new List<Transform>();
        private readonly Dictionary<LobbyStationKind, MeshRenderer> _stationRings = new Dictionary<LobbyStationKind, MeshRenderer>();

        private bool _patrolDoorOpen;
        private bool _patrolDoorSlammed;
        private float _doorOpenAngle; // 0 = closed, 108 = wide open into Grand Court

        // Live animated CCTV security monitor textures (6 screens)
        private const int CctvCount = 6;
        private const int CctvW = 64;
        private const int CctvH = 48;
        private readonly Texture2D[] _cctvTextures = new Texture2D[CctvCount];
        private readonly Color32[] _cctvPixelBuf = new Color32[CctvW * CctvH];
        private float _cctvAnimTimer;
        private float _cctvClock;

        private CharacterId _displayedCharId = (CharacterId)(-1);
        private Vector3 _playerLocalPos = new Vector3(0.4f, 0f, 0.25f);
        private float _playerYaw = 0f;
        private float _walkBobPhase;
        private Vector3 _p2LocalPos = new Vector3(1.95f, 0f, 0.05f);
        private float _p2Yaw = 0f;
        private float _p2WalkBobPhase;
        private Vector3 _camSmoothPos;
        private Vector3 _camSmoothLook;
        private bool _camInit;
        private bool _built;

        public void AttachToMall(MallGenerator mall)
        {
            if (mall != null)
            {
                _roomOrigin = mall.ControlRoomOrigin;
            }
            if (_root != null)
            {
                _root.transform.position = _roomOrigin;
            }
        }

        public void EnsureBuilt(MetaProgression meta, GameDatabase db, CharacterData initialChar, MallGenerator mall = null)
        {
            if (mall != null) _roomOrigin = mall.ControlRoomOrigin;
            if (!_built)
            {
                BuildRoomGeometry();
                _built = true;
            }
            else if (_root != null)
            {
                _root.transform.position = _roomOrigin;
            }
            SetSelectedCharacter(initialChar);
            RefreshMetaVisuals(meta, db);
        }

        public void EnterLobby(Camera cam, MetaProgression meta, GameDatabase db, CharacterData selectedChar, MallGenerator mall = null)
        {
            EnsureBuilt(meta, db, selectedChar, mall);
            IsActive = true;
            _patrolDoorOpen = false;
            _patrolDoorSlammed = false;
            _doorOpenAngle = 0f;
            ApplyPatrolDoorAngles();

            if (_root != null) _root.SetActive(true);
            if (_avatarRoot != null) _avatarRoot.gameObject.SetActive(true);

            // Spawn player physically inside the attached Control Room facing North toward the PATROL door & CCTV bank!
            _playerLocalPos = new Vector3(0.4f, 0f, 0.4f);
            _playerYaw = 0f;
            _walkBobPhase = 0f;
            _p2LocalPos = ResolveRoomCollision(new Vector3(1.95f, 0f, 0.15f));
            _p2Yaw = 0f;
            _p2WalkBobPhase = 0f;
            if (_p2AvatarRoot != null) _p2AvatarRoot.gameObject.SetActive(CoopPreviewEnabled);
            _camInit = false;
            SyncAvatarTransform(0f);
            SyncP2AvatarTransform(0f);
            UpdateNearestStation();

            // Keep pure pitch-black void outside the mall at all times
            RenderSettings.fogColor = Color.black;

            if (cam != null)
            {
                UpdateLobbyCamera(cam, 0.016f, LobbyStationKind.None, snap: true);
            }
        }

        public void SetCoopEnabled(bool enabled, CharacterData p1Char)
        {
            CoopPreviewEnabled = enabled;
            if (!_built || _p2AvatarRoot == null) return;

            if (enabled)
            {
                RebuildP2LobbyVisual(p1Char);
                _p2LocalPos = ResolveRoomCollision(_playerLocalPos + new Vector3(1.55f, 0f, -0.25f));
                _p2Yaw = _playerYaw;
                SyncP2AvatarTransform(0f);
                _p2AvatarRoot.gameObject.SetActive(IsActive);
            }
            else
            {
                _p2AvatarRoot.gameObject.SetActive(false);
            }
        }

        private void RebuildP2LobbyVisual(CharacterData p1Char)
        {
            if (_p2AvatarRoot == null) return;
            if (_p2AvatarVisual != null) Destroy(_p2AvatarVisual.gameObject);
            if (_p2PreviewCharData != null) Destroy(_p2PreviewCharData);

            _p2PreviewCharData = CoopPartnerController.CreatePartnerCharacterPreset(p1Char);
            var holder = new GameObject("LobbyP2PartnerVisual");
            holder.transform.SetParent(_p2AvatarRoot, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            _p2AvatarVisual = holder.transform;

            PlayerController.BuildSurvivorBodyVisual(_p2PreviewCharData, _p2AvatarVisual, out _);

            Shader toon = ResolveToonShader();
            Color p2Cyan = new Color(0.145f, 0.840f, 0.985f);
            ProceduralOrganicMesh.CreatePart(
                "LobbyP2CyanRing",
                OrganicMeshKind.Cylinder,
                _p2AvatarVisual,
                new Vector3(0f, 0.035f, 0f),
                new Vector3(1.52f, 0.03f, 1.52f),
                CreateMaterial(toon, p2Cyan, 1.45f),
                Quaternion.identity,
                castShadows: false);
        }

        /// <summary>
        /// Seamless transition from Control Room lobby into the live run:
        /// hides the duplicate lobby avatar, swings the physical PATROL door wide open directly onto
        /// the Grand Court tiles, and keeps the Control Room physically attached to the mall!
        /// </summary>
        public void HandOffToLivePlayer()
        {
            IsActive = false;
            if (_avatarRoot != null) _avatarRoot.gameObject.SetActive(false);
            if (_p2AvatarRoot != null) _p2AvatarRoot.gameObject.SetActive(false);
            if (_root != null) _root.SetActive(true);
            OpenPatrolDoor();
        }

        public void ExitLobby()
        {
            IsActive = false;
            if (_avatarRoot != null) _avatarRoot.gameObject.SetActive(false);
            if (_p2AvatarRoot != null) _p2AvatarRoot.gameObject.SetActive(false);
            if (_root != null) _root.SetActive(true);
        }

        public void OpenPatrolDoor()
        {
            _patrolDoorOpen = true;
            _patrolDoorSlammed = false;
            SetPatrolSignColor(new Color(0.24f, 0.96f, 0.44f));
        }

        public void SlamPatrolDoorShut()
        {
            if (!_patrolDoorOpen && _patrolDoorSlammed) return;
            _patrolDoorOpen = false;
            _patrolDoorSlammed = true;
            SetPatrolSignColor(new Color(1.00f, 0.22f, 0.24f));
            AudioSynth.Instance?.PlayDoorSlam();
        }

        public void TickDoorAnimation(float dt)
        {
            if (!_built) return;
            float targetAngle = _patrolDoorOpen ? 108f : 0f;
            float speed = _patrolDoorOpen ? 360f : 560f;
            _doorOpenAngle = Mathf.MoveTowards(_doorOpenAngle, targetAngle, speed * Mathf.Max(0.001f, dt));
            ApplyPatrolDoorAngles();

            // Keep CCTV monitors and flagship spinners subtly alive while the room sits attached to the mall!
            for (int i = 0; i < _flagshipSpinners.Count; i++)
            {
                if (_flagshipSpinners[i] != null)
                    _flagshipSpinners[i].Rotate(0f, 90f * dt, 0f, Space.Self);
            }
        }

        private void ApplyPatrolDoorAngles()
        {
            // Doors swing outward (+Z) into the Grand Court!
            if (_patrolDoorLeafLPivot != null)
                _patrolDoorLeafLPivot.localRotation = Quaternion.Euler(0f, -_doorOpenAngle, 0f);
            if (_patrolDoorLeafRPivot != null)
                _patrolDoorLeafRPivot.localRotation = Quaternion.Euler(0f, _doorOpenAngle, 0f);
        }

        private void SetPatrolSignColor(Color col)
        {
            if (_patrolSignRenderer == null || _patrolSignRenderer.sharedMaterial == null) return;
            var mat = _patrolSignRenderer.sharedMaterial;
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * 1.5f);
        }

        public void SetSelectedCharacter(CharacterData ch)
        {
            if (ch == null) return;
            if (_avatarRoot == null) return;
            if (_displayedCharId == ch.id && _avatarVisual != null) return;

            _displayedCharId = ch.id;
            if (_avatarVisual != null) Destroy(_avatarVisual.gameObject);

            var holder = new GameObject($"LobbySurvivor_{ch.id}");
            holder.transform.SetParent(_avatarRoot, false);
            holder.transform.localPosition = Vector3.zero;
            holder.transform.localRotation = Quaternion.identity;
            _avatarVisual = holder.transform;

            PlayerController.BuildSurvivorBodyVisual(ch, _avatarVisual, out bool usedCC0);
            IsUsingCC0SurvivorModel = usedCC0;
            if (CoopPreviewEnabled && _p2AvatarRoot != null)
            {
                RebuildP2LobbyVisual(ch);
            }
        }

        public void RefreshMetaVisuals(MetaProgression meta, GameDatabase db)
        {
            if (!_built || meta == null || db == null) return;
            RebuildDioramaShops(meta, db);
            RebuildEvidenceBoardCards(meta, db);
            RebuildShiftChecklistBars(meta, db);
        }

        public Vector3 GetStationWorldPosition(LobbyStationKind kind)
        {
            switch (kind)
            {
                case LobbyStationKind.Lockers:    return _roomOrigin + LockersPos + new Vector3(0.4f, 2.55f, 0f);
                case LobbyStationKind.Upgrades:   return _roomOrigin + DioramaPos + new Vector3(0f, 1.95f, 0f);
                case LobbyStationKind.Codex:      return _roomOrigin + CodexPos + new Vector3(-0.6f, 2.55f, 0f);
                case LobbyStationKind.PatrolDoor: return _roomOrigin + PatrolDoorPos + new Vector3(0f, 3.15f, 0.35f);
                default:                          return _roomOrigin;
            }
        }

        public void Tick(float dt, Camera cam, LobbyStationKind openStationModal)
        {
            if (!IsActive || !_built) return;

            TickDoorAnimation(dt);

            // Animate 6 CCTV monitors showing Romero zombies shambling across the mall (~12 FPS refresh)
            _cctvClock += dt;
            _cctvAnimTimer -= dt;
            if (_cctvAnimTimer <= 0f)
            {
                _cctvAnimTimer = 0.085f;
                UpdateAllCctvMonitors(_cctvClock);
            }

            // Walkable Control Room movement (paused while inspecting a station overlay modal!)
            float moveSpeedNow = 0f;
            float p2MoveSpeedNow = 0f;
            if (openStationModal == LobbyStationKind.None)
            {
                Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
                camFwd.y = 0f;
                if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
                camFwd.Normalize();
                Vector3 camRight = new Vector3(camFwd.z, 0f, -camFwd.x);

                Vector2 move = ControlInput.MoveAxes;
                if (move.sqrMagnitude > 0.01f)
                {
                    if (move.sqrMagnitude > 1f) move.Normalize();
                    Vector3 dir = camFwd * move.y + camRight * move.x;
                    if (dir.sqrMagnitude > 0.001f)
                    {
                        dir.Normalize();
                        Vector3 next = _playerLocalPos + dir * (WalkSpeed * dt);
                        _playerLocalPos = ResolveRoomCollision(next);
                        float targetYaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                        _playerYaw = Mathf.LerpAngle(_playerYaw, targetYaw, Mathf.Clamp01(14f * dt));
                        moveSpeedNow = WalkSpeed * move.magnitude;
                        _walkBobPhase += dt * 13f;
                    }
                }

                // P2 walks freely inside Control Room (strictly NO station choices!)
                if (CoopPreviewEnabled)
                {
                    Vector2 p2Move = ControlInput.P2MoveAxes;
                    if (p2Move.sqrMagnitude > 0.01f)
                    {
                        if (p2Move.sqrMagnitude > 1f) p2Move.Normalize();
                        Vector3 dir2 = camFwd * p2Move.y + camRight * p2Move.x;
                        if (dir2.sqrMagnitude > 0.001f)
                        {
                            dir2.Normalize();
                            Vector3 next2 = _p2LocalPos + dir2 * (WalkSpeed * dt);
                            _p2LocalPos = ResolveRoomCollision(next2);
                            float targetYaw2 = Mathf.Atan2(dir2.x, dir2.z) * Mathf.Rad2Deg;
                            _p2Yaw = Mathf.LerpAngle(_p2Yaw, targetYaw2, Mathf.Clamp01(14f * dt));
                            p2MoveSpeedNow = WalkSpeed * p2Move.magnitude;
                            _p2WalkBobPhase += dt * 13f;
                        }
                    }
                }
            }

            SyncAvatarTransform(moveSpeedNow);
            if (CoopPreviewEnabled) SyncP2AvatarTransform(p2MoveSpeedNow);
            UpdateNearestStation();
            UpdateStationRingHighlights();

            if (cam != null)
            {
                UpdateLobbyCamera(cam, dt, openStationModal, snap: false);
            }
        }

        private Vector3 ResolveRoomCollision(Vector3 pos)
        {
            pos.x = Mathf.Clamp(pos.x, -RoomHalfW + PlayerRadius + 0.15f, RoomHalfW - PlayerRadius - 0.15f);
            pos.z = Mathf.Clamp(pos.z, -RoomHalfD + PlayerRadius + 0.15f, RoomHalfD - PlayerRadius - 0.15f);
            pos.y = 0f;

            pos = PushOutOfRect(pos, DeskObstacle, PlayerRadius);
            pos = PushOutOfRect(pos, DioramaObstacle, PlayerRadius);
            pos = PushOutOfRect(pos, LockerObstacle, PlayerRadius);
            return pos;
        }

        private static Vector3 PushOutOfRect(Vector3 p, Rect r, float rad)
        {
            float cx = Mathf.Clamp(p.x, r.xMin, r.xMax);
            float cz = Mathf.Clamp(p.z, r.yMin, r.yMax);
            float dx = p.x - cx;
            float dz = p.z - cz;
            float distSq = dx * dx + dz * dz;
            if (distSq >= rad * rad) return p;

            if (distSq > 0.00001f)
            {
                float d = Mathf.Sqrt(distSq);
                p.x = cx + (dx / d) * rad;
                p.z = cz + (dz / d) * rad;
            }
            else
            {
                float dLeft = Mathf.Abs(p.x - r.xMin);
                float dRight = Mathf.Abs(r.xMax - p.x);
                float dBot = Mathf.Abs(p.z - r.yMin);
                float dTop = Mathf.Abs(r.yMax - p.z);
                float m = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBot, dTop));
                if (m == dLeft) p.x = r.xMin - rad;
                else if (m == dRight) p.x = r.xMax + rad;
                else if (m == dBot) p.z = r.yMin - rad;
                else p.z = r.yMax + rad;
            }
            return p;
        }

        private void SyncAvatarTransform(float moveSpeed)
        {
            if (_avatarRoot == null) return;
            float bob = moveSpeed > 0.25f ? Mathf.Abs(Mathf.Sin(_walkBobPhase)) * 0.11f : Mathf.Sin(Time.unscaledTime * 2.2f) * 0.015f;
            _avatarRoot.localPosition = new Vector3(_playerLocalPos.x, bob, _playerLocalPos.z);
            _avatarRoot.localRotation = Quaternion.Euler(0f, _playerYaw, 0f);
        }

        private void SyncP2AvatarTransform(float moveSpeed)
        {
            if (_p2AvatarRoot == null) return;
            float bob = moveSpeed > 0.25f ? Mathf.Abs(Mathf.Sin(_p2WalkBobPhase)) * 0.11f : Mathf.Sin(Time.unscaledTime * 2.2f + 1.1f) * 0.015f;
            _p2AvatarRoot.localPosition = new Vector3(_p2LocalPos.x, bob, _p2LocalPos.z);
            _p2AvatarRoot.localRotation = Quaternion.Euler(0f, _p2Yaw, 0f);
        }

        private void UpdateNearestStation()
        {
            NearestStation = LobbyStationKind.None;
            NearestStationPrompt = "";

            float bestDist = 3.05f;
            CheckStationCandidate(LobbyStationKind.Lockers, LockersPos, "[F] LOCKERS", 2.85f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.Upgrades, DioramaPos, "[F] UPGRADES", 3.05f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.Codex, CodexPos, "[F] CODEX", 2.85f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.PatrolDoor, PatrolDoorPos, "[F] START PATROL", 3.00f, ref bestDist);
        }

        private void CheckStationCandidate(LobbyStationKind kind, Vector3 stationLocalPos, string prompt, float radius, ref float bestDist)
        {
            float dx = _playerLocalPos.x - stationLocalPos.x;
            float dz = _playerLocalPos.z - stationLocalPos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist <= radius && dist < bestDist)
            {
                bestDist = dist;
                NearestStation = kind;
                NearestStationPrompt = prompt;
            }
        }

        private void UpdateStationRingHighlights()
        {
            float pulse = 0.72f + 0.28f * Mathf.Sin(Time.unscaledTime * 5.2f);
            foreach (var kv in _stationRings)
            {
                if (kv.Value == null || kv.Value.sharedMaterial == null) continue;
                bool active = kv.Key == NearestStation;
                Color baseCol = GetStationColor(kv.Key);
                Color col = active ? Color.Lerp(baseCol, Color.white, 0.35f * pulse) : baseCol * 0.55f;
                var mat = kv.Value.sharedMaterial;
                mat.color = col;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", active ? 1.45f : 0.45f);
            }
        }

        private static Color GetStationColor(LobbyStationKind kind)
        {
            switch (kind)
            {
                case LobbyStationKind.Lockers:    return new Color(0.22f, 0.88f, 1.00f);
                case LobbyStationKind.Upgrades:   return new Color(1.00f, 0.82f, 0.20f);
                case LobbyStationKind.Codex:      return new Color(0.96f, 0.36f, 0.42f);
                case LobbyStationKind.PatrolDoor: return new Color(0.32f, 0.94f, 0.42f);
                default:                          return Color.white;
            }
        }

        private void UpdateLobbyCamera(Camera cam, float dt, LobbyStationKind openModal, bool snap)
        {
            Vector3 desiredLocalPos;
            Vector3 desiredLocalLook;

            if (openModal == LobbyStationKind.Lockers)
            {
                desiredLocalPos = new Vector3(1.1f, 3.1f, -1.6f);
                desiredLocalLook = new Vector3(5.4f, 1.4f, 0.7f);
            }
            else if (openModal == LobbyStationKind.Upgrades)
            {
                desiredLocalPos = new Vector3(0.1f, 3.8f, -4.6f);
                desiredLocalLook = new Vector3(-2.55f, 1.15f, -2.05f);
            }
            else if (openModal == LobbyStationKind.Codex)
            {
                desiredLocalPos = new Vector3(-1.2f, 2.95f, -2.4f);
                desiredLocalLook = new Vector3(-6.4f, 1.85f, -0.25f);
            }
            else
            {
                // Cozy isometric-tilted Control Room camera looking North (+Z) toward the PATROL door & live mall!
                desiredLocalPos = new Vector3(
                    Mathf.Clamp(_playerLocalPos.x * 0.45f, -2.8f, 2.8f),
                    6.45f,
                    Mathf.Clamp(_playerLocalPos.z * 0.35f - 7.65f, -8.8f, -5.2f));
                desiredLocalLook = new Vector3(
                    Mathf.Clamp(_playerLocalPos.x * 0.55f, -3.4f, 3.4f),
                    1.35f,
                    Mathf.Clamp(_playerLocalPos.z * 0.50f + 1.65f, -1.6f, 3.8f));
            }

            Vector3 targetPos = _roomOrigin + desiredLocalPos;
            Vector3 targetLook = _roomOrigin + desiredLocalLook;

            if (snap || !_camInit)
            {
                _camSmoothPos = targetPos;
                _camSmoothLook = targetLook;
                _camInit = true;
            }
            else
            {
                float alpha = 1f - Mathf.Exp(-5.5f * Mathf.Max(0.001f, dt));
                _camSmoothPos = Vector3.Lerp(_camSmoothPos, targetPos, alpha);
                _camSmoothLook = Vector3.Lerp(_camSmoothLook, targetLook, alpha);
            }

            cam.transform.position = _camSmoothPos;
            cam.transform.LookAt(_camSmoothLook);
        }

        // =====================================================================
        // PROCEDURAL 3D PHYSICALLY ATTACHED SECURITY ROOM ARCHITECTURE & PROPS
        // =====================================================================
        private void BuildRoomGeometry()
        {
            _root = new GameObject("MallSecurityControlRoom");
            _root.transform.SetParent(transform, false);
            _root.transform.position = _roomOrigin;

            Shader toon = ResolveToonShader();

            // 1. Floor (checkered scuffed security office linoleum tiles meeting the Grand Court threshold flush!)
            CreateBox("SecurityFloorBase", new Vector3(0f, -0.12f, 0f), new Vector3(RoomHalfW * 2f + 0.6f, 0.24f, RoomHalfD * 2f + 0.8f),
                new Color(0.24f, 0.27f, 0.32f), toon, _root.transform);
            for (int gx = -3; gx <= 3; gx++)
            {
                for (int gz = -2; gz <= 2; gz++)
                {
                    bool alt = ((gx + gz) & 1) == 0;
                    Color tileCol = alt ? new Color(0.32f, 0.35f, 0.40f) : new Color(0.26f, 0.29f, 0.34f);
                    CreateBox($"FloorTile_{gx}_{gz}", new Vector3(gx * 1.90f, 0.005f, gz * 2.02f),
                        new Vector3(1.82f, 0.02f, 1.94f), tileCol, toon, _root.transform);
                }
            }

            // 2. Walls (North wall split cleanly around the PATROL Doorway opening straight onto Grand Court!)
            Color wallMain = new Color(0.36f, 0.40f, 0.46f);
            Color wainscot = new Color(0.22f, 0.26f, 0.33f);
            // North wall Left & Right flanking the 3.1u PATROL door portal
            CreateBox("WallNorthL", new Vector3(-4.25f, RoomHeight * 0.5f, RoomHalfD + 0.12f),
                new Vector3(5.50f, RoomHeight, 0.28f), wallMain, toon, _root.transform);
            CreateBox("WallNorthR", new Vector3(4.25f, RoomHeight * 0.5f, RoomHalfD + 0.12f),
                new Vector3(5.50f, RoomHeight, 0.28f), wallMain, toon, _root.transform);
            CreateBox("WallNorthLintel", new Vector3(0f, 3.85f, RoomHalfD + 0.12f),
                new Vector3(3.20f, 1.50f, 0.28f), wallMain, toon, _root.transform);
            CreateBox("WainscotNorthL", new Vector3(-4.25f, 0.65f, RoomHalfD - 0.02f),
                new Vector3(5.30f, 1.30f, 0.08f), wainscot, toon, _root.transform);
            CreateBox("WainscotNorthR", new Vector3(4.25f, 0.65f, RoomHalfD - 0.02f),
                new Vector3(5.30f, 1.30f, 0.08f), wainscot, toon, _root.transform);
            // West wall
            CreateBox("WallWest", new Vector3(-RoomHalfW - 0.15f, RoomHeight * 0.5f, 0f),
                new Vector3(0.30f, RoomHeight, RoomHalfD * 2f + 0.6f), wallMain, toon, _root.transform);
            CreateBox("WainscotWest", new Vector3(-RoomHalfW + 0.02f, 0.65f, 0f),
                new Vector3(0.08f, 1.30f, RoomHalfD * 2f), wainscot, toon, _root.transform);
            // East wall
            CreateBox("WallEast", new Vector3(RoomHalfW + 0.15f, RoomHeight * 0.5f, 0f),
                new Vector3(0.30f, RoomHeight, RoomHalfD * 2f + 0.6f), wallMain, toon, _root.transform);
            CreateBox("WainscotEast", new Vector3(RoomHalfW - 0.02f, 0.65f, 0f),
                new Vector3(0.08f, 1.30f, RoomHalfD * 2f), wainscot, toon, _root.transform);
            // Low South cutaway wall (keeps camera view open into the room from the South!)
            CreateBox("SouthCurbWall", new Vector3(0f, 0.42f, -RoomHalfD - 0.12f),
                new Vector3(RoomHalfW * 2f + 0.6f, 0.84f, 0.24f), wainscot, toon, _root.transform);

            // Overhead fluorescent light fixture bar
            CreateBox("CeilingLightBar", new Vector3(0f, RoomHeight - 0.12f, 1.2f),
                new Vector3(6.2f, 0.12f, 0.45f), new Color(0.96f, 0.99f, 1.00f), toon, _root.transform, 1.35f);

            // Warm interior office lights
            AddPointLight("OfficeOverheadLight", new Vector3(0f, 4.1f, 0.5f), new Color(0.95f, 0.97f, 1.00f), 2.1f, 20f);
            AddPointLight("CctvMonitorGlow", new Vector3(-4.0f, 2.6f, 3.8f), new Color(0.36f, 0.92f, 0.64f), 1.35f, 11f);
            AddPointLight("PatrolExitGlow", new Vector3(0f, 3.2f, 4.6f), new Color(0.32f, 0.96f, 0.48f), 1.25f, 10f);

            // 3. Wall of 6 Glowing Animated CCTV Monitors (North-West wall right beside PATROL door!)
            BuildCctvMonitorWall(toon);

            // 4. Security Desk with Coffee Mug, Pink Donut Box & CRT Codex Terminal (below CCTV bank!)
            BuildSecurityDesk(toon);

            // 5. Corkboard Evidence Board with Red String & Shift Checklist Clipboard (West wall)
            BuildEvidenceBoardAndChecklist(toon);

            // 6. Miniature Storefront Rentals Diorama Table (Southwest)
            BuildStorefrontDioramaTable(toon);

            // 7. Character Lockers Bank (East wall) + Cosmetic Segway Charging Dock (SE corner)
            BuildCharacterLockersAndSegwayDock(toon);

            // 8. Heavy Reinforced PATROL Security Door on North wall opening directly onto Grand Court white tiles!
            BuildPatrolDoor(toon);

            // 9. Interactive floor highlight rings at each of the 4 stations
            BuildStationFloorRing(LobbyStationKind.Lockers, LockersPos, 1.35f, toon);
            BuildStationFloorRing(LobbyStationKind.Upgrades, DioramaPos + new Vector3(0f, 0f, 1.55f), 1.15f, toon);
            BuildStationFloorRing(LobbyStationKind.Codex, CodexPos, 1.30f, toon);
            BuildStationFloorRing(LobbyStationKind.PatrolDoor, PatrolDoorPos - new Vector3(0f, 0f, 0.45f), 1.45f, toon);

            // 10. Walkable Player Survivor Avatar Root + optional 2P Co-op Partner Avatar Root
            _avatarRoot = new GameObject("LobbyPlayerAvatar").transform;
            _avatarRoot.SetParent(_root.transform, false);
            _avatarRoot.localPosition = _playerLocalPos;

            _p2AvatarRoot = new GameObject("LobbyP2PartnerAvatar").transform;
            _p2AvatarRoot.SetParent(_root.transform, false);
            _p2AvatarRoot.localPosition = _p2LocalPos;
            _p2AvatarRoot.gameObject.SetActive(false);
        }

        private void BuildCctvMonitorWall(Shader toon)
        {
            var wallRoot = new GameObject("CctvMonitorBank").transform;
            wallRoot.SetParent(_root.transform, false);
            wallRoot.localPosition = new Vector3(-4.10f, 2.52f, RoomHalfD - 0.34f);

            // Heavy steel monitor rack backing
            CreateBox("CctvRackFrame", new Vector3(0f, 0f, 0.16f), new Vector3(4.5f, 2.25f, 0.26f),
                new Color(0.14f, 0.16f, 0.20f), toon, wallRoot);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");

            for (int i = 0; i < CctvCount; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float mx = (col - 1) * 1.42f;
                float my = (row == 0 ? 0.50f : -0.50f);

                // Chunky CRT casing
                CreateBox($"CctvCase_{i}", new Vector3(mx, my, 0.04f), new Vector3(1.26f, 0.88f, 0.38f),
                    new Color(0.20f, 0.22f, 0.27f), toon, wallRoot);
                // Recording LED
                CreateBox($"CctvLed_{i}", new Vector3(mx + 0.50f, my - 0.34f, -0.16f), new Vector3(0.08f, 0.06f, 0.04f),
                    new Color(1.00f, 0.20f, 0.22f), toon, wallRoot, 1.6f);

                // Live animated CRT screen quad
                var tex = new Texture2D(CctvW, CctvH, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _cctvTextures[i] = tex;

                var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                screen.name = $"CctvScreen_{i}";
                screen.transform.SetParent(wallRoot, false);
                screen.transform.localPosition = new Vector3(mx, my + 0.02f, -0.165f);
                screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                screen.transform.localScale = new Vector3(1.10f, 0.70f, 1f);
                Destroy(screen.GetComponent<Collider>());

                var mat = new Material(unlit);
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                mat.color = Color.white;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
                screen.GetComponent<MeshRenderer>().sharedMaterial = mat;
            }

            UpdateAllCctvMonitors(0f);
        }

        private void UpdateAllCctvMonitors(float t)
        {
            for (int m = 0; m < CctvCount; m++)
            {
                var tex = _cctvTextures[m];
                if (tex == null) continue;

                // Dark green-teal CRT security camera background with scanlines & mall corridor perspective floor
                for (int y = 0; y < CctvH; y++)
                {
                    bool scan = (y & 1) == 0;
                    bool isFloor = y < 18;
                    byte r = (byte)(isFloor ? 14 : 10);
                    byte g = (byte)((isFloor ? 48 : 34) + (scan ? 6 : 0));
                    byte b = (byte)((isFloor ? 38 : 30) + (scan ? 4 : 0));
                    var c = new Color32(r, g, b, 255);
                    int rowOffset = y * CctvW;
                    for (int x = 0; x < CctvW; x++)
                    {
                        _cctvPixelBuf[rowOffset + x] = c;
                    }
                }

                // Mall corridor pillars in background
                Color32 pillarCol = new Color32(24, 72, 56, 255);
                for (int p = 0; p < 2; p++)
                {
                    int px = 12 + p * 36 + (m % 2) * 4;
                    FillPixelRect(px, 16, 4, 24, pillarCol);
                }

                // 3 animated shambling Romero zombie silhouettes per CCTV feed!
                Color32 zomCol = new Color32(95, 225, 130, 255);
                Color32 zomHi = new Color32(150, 255, 175, 255);
                for (int z = 0; z < 3; z++)
                {
                    float speed = 3.6f + ((m + z) % 3) * 1.4f;
                    float dir = ((m + z) % 2 == 0) ? 1f : -1f;
                    float rawX = (t * speed * dir + m * 17f + z * 23f) % (CctvW + 14f);
                    if (rawX < 0f) rawX += (CctvW + 14f);
                    int zx = Mathf.RoundToInt(rawX) - 7;
                    int sway = Mathf.RoundToInt(Mathf.Sin(t * 4.5f + z * 2.1f + m) * 1.5f);
                    int zy = 8 + (z % 2) * 5;

                    // Legs, hunched torso, head, outstretched Romero arms
                    FillPixelRect(zx - 1, zy, 2, 5, zomCol);
                    FillPixelRect(zx + 2, zy, 2, 5, zomCol);
                    FillPixelRect(zx - 1 + sway, zy + 5, 5, 7, zomCol);
                    FillPixelRect(zx + sway, zy + 12, 4, 4, zomHi);
                    int armX = dir > 0f ? zx + 4 + sway : zx - 4 + sway;
                    FillPixelRect(armX, zy + 9, 4, 2, zomHi);
                }

                // Blinking REC dot in top-right corner
                if (((int)(t * 2.2f + m) & 1) == 0)
                {
                    FillPixelRect(CctvW - 7, CctvH - 7, 4, 4, new Color32(255, 70, 75, 255));
                }

                tex.SetPixels32(_cctvPixelBuf);
                tex.Apply(false, false);
            }
        }

        private void FillPixelRect(int x0, int y0, int w, int h, Color32 col)
        {
            int xMin = Mathf.Max(0, x0);
            int yMin = Mathf.Max(0, y0);
            int xMax = Mathf.Min(CctvW, x0 + w);
            int yMax = Mathf.Min(CctvH, y0 + h);
            for (int y = yMin; y < yMax; y++)
            {
                int row = y * CctvW;
                for (int x = xMin; x < xMax; x++)
                {
                    _cctvPixelBuf[row + x] = col;
                }
            }
        }

        private void BuildSecurityDesk(Shader toon)
        {
            var desk = new GameObject("SecurityDesk").transform;
            desk.SetParent(_root.transform, false);
            desk.localPosition = new Vector3(-4.05f, 0f, 3.60f);

            Color deskWood = new Color(0.46f, 0.32f, 0.21f);
            Color deskSteel = new Color(0.24f, 0.27f, 0.32f);
            CreateBox("DeskTop", new Vector3(0f, 0.96f, 0f), new Vector3(3.9f, 0.14f, 1.45f), deskWood, toon, desk);
            CreateBox("DeskPedestalL", new Vector3(-1.55f, 0.45f, 0f), new Vector3(0.75f, 0.90f, 1.25f), deskSteel, toon, desk);
            CreateBox("DeskPedestalR", new Vector3(1.55f, 0.45f, 0f), new Vector3(0.75f, 0.90f, 1.25f), deskSteel, toon, desk);
            CreateBox("DeskModesty", new Vector3(0f, 0.48f, -0.54f), new Vector3(2.4f, 0.80f, 0.12f), deskSteel, toon, desk);

            // Security swivel chair tucked behind desk
            CreatePrim(PrimitiveType.Cylinder, "ChairBase", new Vector3(0f, 0.18f, -1.05f), new Vector3(0.62f, 0.18f, 0.62f), new Color(0.16f, 0.17f, 0.20f), toon, desk);
            CreateBox("ChairSeat", new Vector3(0f, 0.54f, -1.05f), new Vector3(0.70f, 0.14f, 0.68f), new Color(0.20f, 0.26f, 0.42f), toon, desk);
            CreateBox("ChairBack", new Vector3(0f, 1.02f, -1.36f), new Vector3(0.66f, 0.88f, 0.14f), new Color(0.20f, 0.26f, 0.42f), toon, desk);

            // Coffee mug
            CreatePrim(PrimitiveType.Cylinder, "CoffeeMug", new Vector3(0.65f, 1.15f, -0.18f), new Vector3(0.20f, 0.13f, 0.20f), new Color(0.96f, 0.92f, 0.84f), toon, desk);
            CreatePrim(PrimitiveType.Cylinder, "CoffeeFill", new Vector3(0.65f, 1.24f, -0.18f), new Vector3(0.16f, 0.03f, 0.16f), new Color(0.24f, 0.14f, 0.08f), toon, desk);

            // Pink open donut box with frosted cartoon donuts!
            CreateBox("DonutBoxBase", new Vector3(1.28f, 1.10f, 0.05f), new Vector3(0.68f, 0.14f, 0.56f), new Color(0.98f, 0.64f, 0.76f), toon, desk);
            var lid = CreateBox("DonutBoxLid", new Vector3(1.28f, 1.36f, 0.33f), new Vector3(0.68f, 0.48f, 0.05f), new Color(0.98f, 0.70f, 0.80f), toon, desk);
            lid.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Color[] frosting = { new Color(1.00f, 0.40f, 0.72f), new Color(0.45f, 0.24f, 0.12f), new Color(1.00f, 0.84f, 0.22f), new Color(0.32f, 0.88f, 1.00f) };
            for (int d = 0; d < 4; d++)
            {
                float dx = 1.12f + (d % 2) * 0.30f;
                float dz = -0.06f + (d / 2) * 0.22f;
                CreatePrim(PrimitiveType.Cylinder, $"Donut_{d}", new Vector3(dx, 1.19f, dz), new Vector3(0.20f, 0.05f, 0.20f), frosting[d], toon, desk);
            }

            // Chunky CRT Codex Terminal on left side of desk
            CreateBox("CrtTerminalBody", new Vector3(-1.25f, 1.34f, 0.10f), new Vector3(0.86f, 0.64f, 0.72f), new Color(0.76f, 0.74f, 0.66f), toon, desk);
            CreateBox("CrtTerminalScreen", new Vector3(-1.25f, 1.38f, -0.27f), new Vector3(0.66f, 0.44f, 0.04f), new Color(0.18f, 0.92f, 0.48f), toon, desk, 1.35f);
            CreateBox("CrtKeyboard", new Vector3(-1.25f, 1.06f, -0.45f), new Vector3(0.82f, 0.08f, 0.30f), new Color(0.82f, 0.80f, 0.72f), toon, desk);
        }

        private void BuildEvidenceBoardAndChecklist(Shader toon)
        {
            var boardRoot = new GameObject("EvidenceBoardStation").transform;
            boardRoot.SetParent(_root.transform, false);
            boardRoot.localPosition = new Vector3(-RoomHalfW + 0.12f, 2.05f, 0.05f);

            // Framed corkboard on West wall
            CreateBox("CorkFrame", Vector3.zero, new Vector3(0.10f, 1.85f, 3.10f), new Color(0.42f, 0.28f, 0.16f), toon, boardRoot);
            CreateBox("CorkSurface", new Vector3(0.04f, 0f, 0f), new Vector3(0.06f, 1.65f, 2.90f), new Color(0.74f, 0.56f, 0.34f), toon, boardRoot);

            // Red string crisscrossing evidence pins!
            Vector3[] pinCoords =
            {
                new Vector3(0.09f, 0.48f, -1.05f),
                new Vector3(0.09f, 0.10f, -0.35f),
                new Vector3(0.09f, 0.52f, 0.35f),
                new Vector3(0.09f, -0.36f, 0.95f),
                new Vector3(0.09f, -0.42f, -0.82f),
                new Vector3(0.09f, 0.05f, 0.10f)
            };
            Color redString = new Color(0.96f, 0.14f, 0.18f);
            for (int i = 0; i < pinCoords.Length - 1; i++)
            {
                CreateStringSegment($"EvidenceString_{i}", pinCoords[i], pinCoords[i + 1], redString, toon, boardRoot);
            }
            CreateStringSegment("EvidenceString_Cross", pinCoords[0], pinCoords[3], redString, toon, boardRoot);

            _codexCardsRoot = new GameObject("CodexPhotoCards").transform;
            _codexCardsRoot.SetParent(boardRoot, false);

            // Shift Checklist Clipboard mounted right next to Evidence Board
            var clipBoard = new GameObject("ShiftChecklistClipboard").transform;
            clipBoard.SetParent(_root.transform, false);
            clipBoard.localPosition = new Vector3(-RoomHalfW + 0.12f, 1.85f, -1.05f);
            CreateBox("ClipboardWood", Vector3.zero, new Vector3(0.08f, 1.15f, 0.85f), new Color(0.54f, 0.36f, 0.20f), toon, clipBoard);
            CreateBox("ClipboardPaper", new Vector3(0.04f, -0.04f, 0f), new Vector3(0.04f, 0.94f, 0.72f), new Color(0.98f, 0.95f, 0.86f), toon, clipBoard);
            CreateBox("ClipboardClip", new Vector3(0.06f, 0.50f, 0f), new Vector3(0.08f, 0.14f, 0.34f), new Color(0.76f, 0.80f, 0.86f), toon, clipBoard);

            _checklistRoot = new GameObject("ChecklistStatusBars").transform;
            _checklistRoot.SetParent(clipBoard, false);
        }

        private void RebuildEvidenceBoardCards(MetaProgression meta, GameDatabase db)
        {
            if (_codexCardsRoot == null) return;
            for (int i = _codexCardsRoot.childCount - 1; i >= 0; i--)
                Destroy(_codexCardsRoot.GetChild(i).gameObject);

            Shader toon = ResolveToonShader();
            int count = db.HackJobs != null ? db.HackJobs.Count : 9;
            for (int i = 0; i < count; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float py = 0.48f - row * 0.48f;
                float pz = -0.95f + col * 0.95f;
                bool unlocked = db.HackJobs != null && i < db.HackJobs.Count && meta.IsCodexHackJobUnlocked(db.HackJobs[i].resultName);
                Color cardCol = unlocked
                    ? (db.HackJobs != null && i < db.HackJobs.Count ? db.HackJobs[i].resultColor : new Color(1f, 0.82f, 0.20f))
                    : new Color(0.24f, 0.22f, 0.28f);

                CreateBox($"CodexCard_{i}", new Vector3(0.08f, py, pz), new Vector3(0.03f, 0.34f, 0.52f),
                    unlocked ? new Color(0.98f, 0.95f, 0.84f) : new Color(0.32f, 0.30f, 0.36f), toon, _codexCardsRoot);
                CreateBox($"CodexPhoto_{i}", new Vector3(0.095f, py + 0.02f, pz), new Vector3(0.02f, 0.22f, 0.40f),
                    cardCol, toon, _codexCardsRoot, unlocked ? 0.95f : 0f);
                CreatePrim(PrimitiveType.Sphere, $"CodexPin_{i}", new Vector3(0.11f, py + 0.14f, pz),
                    new Vector3(0.07f, 0.07f, 0.07f), unlocked ? new Color(1.00f, 0.82f, 0.18f) : new Color(0.95f, 0.18f, 0.22f), toon, _codexCardsRoot, 0.6f);
            }
        }

        private void RebuildShiftChecklistBars(MetaProgression meta, GameDatabase db)
        {
            if (_checklistRoot == null || db.ShiftChallenges == null) return;
            for (int i = _checklistRoot.childCount - 1; i >= 0; i--)
                Destroy(_checklistRoot.GetChild(i).gameObject);

            Shader toon = ResolveToonShader();
            int total = db.ShiftChallenges.Count;
            int rowsPerCol = Mathf.Max(1, Mathf.CeilToInt(total / 2f));
            for (int i = 0; i < total; i++)
            {
                var ch = db.ShiftChallenges[i];
                bool done = meta.IsChallengeCompleted(ch.id);
                int col = i / rowsPerCol;
                int row = i % rowsPerCol;
                float cy = 0.33f - row * 0.135f;
                float czBase = col == 0 ? -0.17f : 0.17f;
                CreateBox($"CheckBox_{i}", new Vector3(0.07f, cy, czBase - 0.11f), new Vector3(0.03f, 0.065f, 0.065f),
                    done ? new Color(0.28f, 0.92f, 0.36f) : new Color(0.22f, 0.22f, 0.28f), toon, _checklistRoot, done ? 1.1f : 0f);
                CreateBox($"CheckLine_{i}", new Vector3(0.07f, cy, czBase + 0.04f), new Vector3(0.025f, 0.042f, 0.19f),
                    done ? new Color(0.24f, 0.72f, 0.30f) : new Color(0.42f, 0.42f, 0.48f), toon, _checklistRoot);
            }
        }

        private void BuildStorefrontDioramaTable(Shader toon)
        {
            var tableRoot = new GameObject("StorefrontDioramaTable").transform;
            tableRoot.SetParent(_root.transform, false);
            tableRoot.localPosition = DioramaPos;

            // Architectural blueprint / miniature mall display table (sized cleanly for 8 miniature shops!)
            CreateBox("TableTop", new Vector3(0f, 0.86f, 0f), new Vector3(3.05f, 0.14f, 2.05f), new Color(0.22f, 0.26f, 0.34f), toon, tableRoot);
            CreateBox("TableRim", new Vector3(0f, 0.93f, 0f), new Vector3(3.12f, 0.05f, 2.12f), new Color(0.96f, 0.78f, 0.22f), toon, tableRoot, 0.35f);
            CreateBox("MiniMallFloor", new Vector3(0f, 0.95f, 0f), new Vector3(2.85f, 0.03f, 1.85f), new Color(0.84f, 0.86f, 0.90f), toon, tableRoot);
            CreateBox("MiniFountain", new Vector3(0f, 1.02f, 0f), new Vector3(0.32f, 0.12f, 0.32f), new Color(0.22f, 0.84f, 1.00f), toon, tableRoot, 0.75f);

            // 4 sturdy table legs
            CreateBox("LegFL", new Vector3(-1.32f, 0.42f, -0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);
            CreateBox("LegFR", new Vector3(1.32f, 0.42f, -0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);
            CreateBox("LegBL", new Vector3(-1.32f, 0.42f, 0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);
            CreateBox("LegBR", new Vector3(1.32f, 0.42f, 0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);

            _dioramaShopsRoot = new GameObject("DioramaMiniStorefronts").transform;
            _dioramaShopsRoot.SetParent(tableRoot, false);
        }

        private void RebuildDioramaShops(MetaProgression meta, GameDatabase db)
        {
            if (_dioramaShopsRoot == null) return;
            _flagshipSpinners.Clear();
            for (int i = _dioramaShopsRoot.childCount - 1; i >= 0; i--)
                Destroy(_dioramaShopsRoot.GetChild(i).gameObject);

            Shader toon = ResolveToonShader();
            // 8 miniature storefront slots (2 rows of 4 across the Security Room diorama table!)
            Vector3[] slots =
            {
                new Vector3(-1.02f, 0.97f,  0.56f),
                new Vector3(-0.34f, 0.97f,  0.56f),
                new Vector3( 0.34f, 0.97f,  0.56f),
                new Vector3( 1.02f, 0.97f,  0.56f),
                new Vector3(-1.02f, 0.97f, -0.56f),
                new Vector3(-0.34f, 0.97f, -0.56f),
                new Vector3( 0.34f, 0.97f, -0.56f),
                new Vector3( 1.02f, 0.97f, -0.56f)
            };

            int count = Mathf.Min(slots.Length, db.Storefronts.Count);
            for (int i = 0; i < count; i++)
            {
                var sf = db.Storefronts[i];
                int lv = meta.GetStorefrontLevel(sf.id);
                bool northRow = i < 4;
                float faceSign = northRow ? -1f : 1f;

                var shop = new GameObject($"MiniShop_{sf.key}_Lv{lv}").transform;
                shop.SetParent(_dioramaShopsRoot, false);
                shop.localPosition = slots[i];

                float h = 0.34f + lv * 0.055f;
                Color bodyCol = lv == 0
                    ? new Color(0.28f, 0.28f, 0.32f)
                    : (lv >= 4 ? new Color(0.95f, 0.93f, 0.86f) : Color.Lerp(new Color(0.76f, 0.78f, 0.82f), sf.accentColor, 0.22f));

                // Core miniature storefront block
                CreateBox("Body", new Vector3(0f, h * 0.5f, 0f), new Vector3(0.56f, h, 0.42f), bodyCol, toon, shop);

                if (lv == 0)
                {
                    // Lv.0: Crossed wooden boarded-up planks
                    var p1 = CreateBox("Board1", new Vector3(0f, h * 0.45f, faceSign * 0.22f), new Vector3(0.48f, 0.055f, 0.03f), new Color(0.56f, 0.38f, 0.20f), toon, shop);
                    p1.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
                    var p2 = CreateBox("Board2", new Vector3(0f, h * 0.45f, faceSign * 0.225f), new Vector3(0.48f, 0.055f, 0.03f), new Color(0.50f, 0.33f, 0.16f), toon, shop);
                    p2.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);
                }
                else
                {
                    // Lv.1+: Open clean illuminated display window
                    CreateBox("WindowGlow", new Vector3(0f, h * 0.42f, faceSign * 0.215f), new Vector3(0.42f, h * 0.48f, 0.03f),
                        Color.Lerp(new Color(1.00f, 0.94f, 0.72f), sf.accentColor, lv >= 3 ? 0.35f : 0.10f), toon, shop, 0.65f + lv * 0.18f);
                }

                if (lv >= 2)
                {
                    // Lv.2+: Glowing neon storefront sign + awning
                    CreateBox("NeonSign", new Vector3(0f, h + 0.06f, faceSign * 0.17f), new Vector3(0.50f, 0.095f, 0.07f),
                        sf.accentColor, toon, shop, 1.45f);
                    CreateBox("Awning", new Vector3(0f, h * 0.76f, faceSign * 0.26f), new Vector3(0.54f, 0.05f, 0.13f),
                        sf.accentColor, toon, shop, 0.25f);
                }

                if (lv >= 4)
                {
                    // Lv.4+: Deluxe marble & gold corner pillars
                    Color gold = new Color(1.00f, 0.82f, 0.20f);
                    CreateBox("GoldPillarL", new Vector3(-0.26f, h * 0.5f, faceSign * 0.21f), new Vector3(0.055f, h, 0.055f), gold, toon, shop, 0.8f);
                    CreateBox("GoldPillarR", new Vector3(0.26f, h * 0.5f, faceSign * 0.21f), new Vector3(0.055f, h, 0.055f), gold, toon, shop, 0.8f);
                    CreateBox("GoldCrownTrim", new Vector3(0f, h + 0.13f, 0f), new Vector3(0.58f, 0.04f, 0.44f), gold, toon, shop, 0.9f);
                }

                if (lv >= 5)
                {
                    // Lv.5 Flagship: spinning golden rooftop mascot emblem!
                    var spinner = new GameObject("FlagshipMascotSpinner").transform;
                    spinner.SetParent(shop, false);
                    spinner.localPosition = new Vector3(0f, h + 0.26f, 0f);
                    CreatePrim(PrimitiveType.Sphere, "MascotCore", Vector3.zero, new Vector3(0.16f, 0.16f, 0.16f), new Color(1.00f, 0.86f, 0.22f), toon, spinner, 1.6f);
                    CreateBox("MascotRing", Vector3.zero, new Vector3(0.28f, 0.05f, 0.08f), sf.accentColor, toon, spinner, 1.6f);
                    _flagshipSpinners.Add(spinner);
                }
            }
        }

        private void BuildCharacterLockersAndSegwayDock(Shader toon)
        {
            var lockerRoot = new GameObject("CharacterLockerBank").transform;
            lockerRoot.SetParent(_root.transform, false);
            lockerRoot.localPosition = new Vector3(RoomHalfW - 0.50f, 0f, 0.90f);

            Color steel = new Color(0.26f, 0.34f, 0.46f);
            Color steelDark = new Color(0.16f, 0.20f, 0.28f);
            // 8 industrial character lockers (4 double-stacked locker bays = 1 per survivor!)
            for (int col = 0; col < 4; col++)
            {
                float lz = -1.35f + col * 0.90f;
                for (int tier = 0; tier < 2; tier++)
                {
                    int idx = tier * 4 + col;
                    float ly = tier == 0 ? 0.68f : 2.04f;
                    CreateBox($"LockerUnit_{idx}", new Vector3(0f, ly, lz), new Vector3(0.76f, 1.32f, 0.82f), steel, toon, lockerRoot);
                    CreateBox($"LockerVent_{idx}", new Vector3(-0.39f, ly + 0.40f, lz), new Vector3(0.03f, 0.16f, 0.46f), steelDark, toon, lockerRoot);
                    CreateBox($"LockerHandle_{idx}", new Vector3(-0.40f, ly, lz + 0.26f), new Vector3(0.05f, 0.18f, 0.06f), new Color(0.95f, 0.82f, 0.24f), toon, lockerRoot);
                }
            }

            // Open locker door swinging outward for lived-in security room character
            var openDoor = CreateBox("OpenLockerDoor", new Vector3(-0.68f, 2.04f, 0.02f), new Vector3(0.05f, 1.24f, 0.72f), steel, toon, lockerRoot);
            openDoor.transform.localRotation = Quaternion.Euler(0f, 48f, 0f);

            // Overhead glowing "LOCKERS" sign bar
            CreateBox("LockersHeaderGlow", new Vector3(-0.35f, 2.86f, 0f), new Vector3(0.14f, 0.24f, 3.20f),
                new Color(0.22f, 0.88f, 1.00f), toon, lockerRoot, 1.3f);

            // Cosmetic Segway Charging Dock in SE corner (purely cosmetic per META_PROGRESSION.md)
            var dock = new GameObject("CosmeticSegwayDock").transform;
            dock.SetParent(_root.transform, false);
            dock.localPosition = new Vector3(5.25f, 0f, -3.95f);
            CreateBox("DockPad", new Vector3(0f, 0.08f, 0f), new Vector3(1.45f, 0.16f, 1.15f), new Color(0.20f, 0.22f, 0.26f), toon, dock);
            CreateBox("DockPost", new Vector3(0f, 0.70f, -0.42f), new Vector3(0.32f, 1.25f, 0.24f), new Color(0.28f, 0.32f, 0.38f), toon, dock);
            CreateBox("DockLed", new Vector3(0f, 1.12f, -0.28f), new Vector3(0.22f, 0.10f, 0.04f), new Color(0.28f, 0.96f, 0.42f), toon, dock, 1.5f);
        }

        private void BuildPatrolDoor(Shader toon)
        {
            var doorRoot = new GameObject("PatrolExitDoor").transform;
            doorRoot.SetParent(_root.transform, false);
            // Mounted flush into the North Control Room wall (Z = +RoomHalfD), opening directly onto the Grand Court white tiles!
            doorRoot.localPosition = new Vector3(PatrolDoorPos.x, 0f, RoomHalfD + 0.04f);

            // Heavy steel security door frame + lintel
            CreateBox("DoorFrameL", new Vector3(-1.55f, 1.55f, 0f), new Vector3(0.26f, 3.10f, 0.44f), new Color(0.18f, 0.20f, 0.24f), toon, doorRoot);
            CreateBox("DoorFrameR", new Vector3(1.55f, 1.55f, 0f), new Vector3(0.26f, 3.10f, 0.44f), new Color(0.18f, 0.20f, 0.24f), toon, doorRoot);
            CreateBox("DoorLintel", new Vector3(0f, 3.12f, 0f), new Vector3(3.36f, 0.30f, 0.48f), new Color(0.18f, 0.20f, 0.24f), toon, doorRoot);

            // Hinged Left & Right heavy steel double-door leaves that physically swing open (+Z) into Grand Court!
            _patrolDoorLeafLPivot = new GameObject("PatrolDoorPivotL").transform;
            _patrolDoorLeafLPivot.SetParent(doorRoot, false);
            _patrolDoorLeafLPivot.localPosition = new Vector3(-1.42f, 0f, 0f);
            CreateBox("DoorLeafL", new Vector3(0.70f, 1.48f, 0f), new Vector3(1.36f, 2.94f, 0.16f), new Color(0.32f, 0.36f, 0.42f), toon, _patrolDoorLeafLPivot);
            CreateBox("PushBarL_In", new Vector3(0.70f, 1.18f, -0.11f), new Vector3(1.06f, 0.11f, 0.08f), new Color(0.86f, 0.88f, 0.92f), toon, _patrolDoorLeafLPivot);
            CreateBox("PushBarL_Out", new Vector3(0.70f, 1.18f, 0.11f), new Vector3(1.06f, 0.11f, 0.08f), new Color(0.86f, 0.88f, 0.92f), toon, _patrolDoorLeafLPivot);
            CreateBox("DoorStripeL", new Vector3(0.70f, 1.78f, -0.09f), new Vector3(1.26f, 0.18f, 0.03f), new Color(1.00f, 0.80f, 0.16f), toon, _patrolDoorLeafLPivot, 0.35f);

            _patrolDoorLeafRPivot = new GameObject("PatrolDoorPivotR").transform;
            _patrolDoorLeafRPivot.SetParent(doorRoot, false);
            _patrolDoorLeafRPivot.localPosition = new Vector3(1.42f, 0f, 0f);
            CreateBox("DoorLeafR", new Vector3(-0.70f, 1.48f, 0f), new Vector3(1.36f, 2.94f, 0.16f), new Color(0.32f, 0.36f, 0.42f), toon, _patrolDoorLeafRPivot);
            CreateBox("PushBarR_In", new Vector3(-0.70f, 1.18f, -0.11f), new Vector3(1.06f, 0.11f, 0.08f), new Color(0.86f, 0.88f, 0.92f), toon, _patrolDoorLeafRPivot);
            CreateBox("PushBarR_Out", new Vector3(-0.70f, 1.18f, 0.11f), new Vector3(1.06f, 0.11f, 0.08f), new Color(0.86f, 0.88f, 0.92f), toon, _patrolDoorLeafRPivot);
            CreateBox("DoorStripeR", new Vector3(-0.70f, 1.78f, -0.09f), new Vector3(1.26f, 0.18f, 0.03f), new Color(1.00f, 0.80f, 0.16f), toon, _patrolDoorLeafRPivot, 0.35f);

            // Glowing PATROL lightbox above door (visible from both inside Control Room & Grand Court!)
            var signGo = CreateBox("PatrolSignBox", new Vector3(0f, 3.52f, 0f), new Vector3(2.40f, 0.48f, 0.36f),
                new Color(1.00f, 0.24f, 0.24f), toon, doorRoot, 1.55f);
            _patrolSignRenderer = signGo.GetComponent<MeshRenderer>();

            // Hazard stripe threshold mat bridging directly onto Grand Court tiles
            for (int s = -2; s <= 2; s++)
            {
                Color stripe = (s & 1) == 0 ? new Color(1.00f, 0.80f, 0.16f) : new Color(0.12f, 0.12f, 0.16f);
                CreateBox($"Hazard_{s}", new Vector3(s * 0.54f, 0.025f, -0.35f), new Vector3(0.52f, 0.03f, 0.62f), stripe, toon, doorRoot);
                CreateBox($"HazardMallSide_{s}", new Vector3(s * 0.54f, 0.025f, 0.45f), new Vector3(0.52f, 0.03f, 0.62f), stripe, toon, doorRoot);
            }
        }

        private void BuildStationFloorRing(LobbyStationKind kind, Vector3 localPos, float radius, Shader toon)
        {
            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = $"StationFloorRing_{kind}";
            ring.transform.SetParent(_root.transform, false);
            ring.transform.localPosition = new Vector3(localPos.x, 0.022f, localPos.z);
            ring.transform.localScale = new Vector3(radius * 2f, 0.015f, radius * 2f);
            Destroy(ring.GetComponent<Collider>());
            var mr = ring.GetComponent<MeshRenderer>();
            mr.sharedMaterial = CreateMaterial(toon, GetStationColor(kind) * 0.65f, 0.6f);
            _stationRings[kind] = mr;
        }

        private void AddPointLight(string name, Vector3 localPos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root.transform, false);
            go.transform.localPosition = localPos;
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = color;
            lt.intensity = intensity;
            lt.range = range;
        }

        private static Shader ResolveToonShader()
        {
            return Shader.Find("LetThemEat/ToonMallURP")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
        }

        private static Material CreateMaterial(Shader shader, Color color, float emissiveStrength = 0f)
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
                    mat.SetColor("_EmissionColor", color * (1.1f * emissiveStrength));
                }
            }
            return mat;
        }

        private static GameObject CreateBox(string name, Vector3 localPos, Vector3 scale, Color color, Shader shader, Transform parent, float emissive = 0f)
        {
            return CreatePrim(PrimitiveType.Cube, name, localPos, scale, color, shader, parent, emissive);
        }

        private static GameObject CreatePrim(PrimitiveType prim, string name, Vector3 localPos, Vector3 scale, Color color, Shader shader, Transform parent, float emissive = 0f)
        {
            var go = GameObject.CreatePrimitive(prim);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = CreateMaterial(shader, color, emissive);
            return go;
        }

        private static void CreateStringSegment(string name, Vector3 a, Vector3 b, Color color, Shader shader, Transform parent)
        {
            Vector3 mid = (a + b) * 0.5f;
            Vector3 diff = b - a;
            float len = diff.magnitude;
            if (len < 0.01f) return;

            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = mid;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, diff.normalized);
            go.transform.localScale = new Vector3(0.018f, len * 0.5f, 0.018f);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = CreateMaterial(shader, color, 0.65f);
        }

        private void OnDestroy()
        {
            if (_p2PreviewCharData != null)
            {
                Destroy(_p2PreviewCharData);
                _p2PreviewCharData = null;
            }
            for (int i = 0; i < CctvCount; i++)
            {
                if (_cctvTextures[i] != null)
                {
                    Destroy(_cctvTextures[i]);
                    _cctvTextures[i] = null;
                }
            }
        }
    }
}
