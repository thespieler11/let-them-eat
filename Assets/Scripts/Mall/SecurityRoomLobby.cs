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
        PatrolDoor = 4,
        CctvMonitors = 5
    }

    /// <summary>
    /// Physically walkable 3D Mall Security / Control Room Lobby (Spec 019 + #152 + Spec 032).
    /// The player spawns directly inside the Control Room and walks around with WASD / Left Stick
    /// to interact with:
    ///   - Character Lockers ([F]/[X] SURVIVORS -> Character Select with 8 cartoon portraits)
    ///   - Storefront Rentals Diorama Table ([F]/[X] MALL UPGRADES -> Mall Bucks Lv.0-5 permanent upgrades)
    ///   - Corkboard Evidence Board ([F]/[X] CODEX & LOG -> 4-Tab Evidence Board w/ Run History Log)
    ///   - 4-Feed CCTV Monitor Desk ([F]/[X] CCTV MONITORS -> Live 2x2 / zoomed CAM 01..04 viewer)
    ///   - PATROL Security Door ([F]/[X] ENTER MALL -> launch run into the Mall)
    /// Also features a back-wall 4-feed live animated CCTV monitor bank, 5 diegetic backlit overhead
    /// station signposts, security desk with coffee mug & pink donut box, and cosmetic Segway charging dock.
    /// </summary>
    public class SecurityRoomLobby : MonoBehaviour
    {
        public static readonly Vector3 DefaultRoomOrigin = new Vector3(28.8f, 0f, -46.4f);
        public const int CctvCamCount = 4;

        public static readonly string[] CctvCamNames =
        {
            "CAM 01 GRAND COURT",
            "CAM 02 FOOD COURT",
            "CAM 03 MAIN CONCOURSE",
            "CAM 04 EXTERIOR DOORS"
        };

        public static readonly string[] CctvCamSubtitles =
        {
            "FOUNTAIN ATRIUM · RADAR SWEEP",
            "NO LOOT · MEALS ONLY",
            "SKYLIGHT CORRIDOR · CART ALERT",
            "PARKING ENTRANCE · DAYLIGHT"
        };

        private const float RoomHalfW = 6.8f;
        private const float RoomHalfD = 5.4f;
        private const float RoomHeight = 4.6f;
        private const float PlayerRadius = 0.55f;
        private const float WalkSpeed = 6.4f;

        // Interactive station local positions inside the attached Control Room (North +Z opens straight onto Grand Court!)
        private static readonly Vector3 LockersPos    = new Vector3(5.45f, 0f, 0.70f);
        private static readonly Vector3 DioramaPos    = new Vector3(-2.55f, 0f, -2.05f);
        private static readonly Vector3 CodexPos      = new Vector3(-5.65f, 0f, -0.25f);
        private static readonly Vector3 CctvPos       = new Vector3(-3.85f, 0f, 2.10f);
        private static readonly Vector3 PatrolDoorPos = new Vector3(0.00f, 0f, 4.55f);

        // Rectangular solid furniture obstacles in local XZ (minX, maxX, minZ, maxZ)
        private static readonly Rect DeskObstacle    = Rect.MinMaxRect(-6.10f, -1.95f, 2.75f, 4.45f);
        private static readonly Rect DioramaObstacle = Rect.MinMaxRect(-3.95f, -1.15f, -3.15f, -0.95f);
        private static readonly Rect LockerObstacle  = Rect.MinMaxRect(5.80f, 6.85f, -1.25f, 2.65f);

        public bool IsActive { get; private set; }
        public bool IsUsingCC0SurvivorModel { get; private set; }
        public LobbyStationKind NearestStation { get; private set; } = LobbyStationKind.None;
        public string NearestStationPrompt { get; private set; } = "";
        public string NearestStationActionName { get; private set; } = "";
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
        public int CctvFrameCount { get; private set; }
        public int ControlRoomSignpostCount => _signpostCount;
        public Texture2D CctvQuadTexture => _cctvQuadTexture;
        public Texture2D GetCctvCamTexture(int camIndex)
        {
            if (camIndex < 0 || camIndex >= CctvCamCount) return _cctvQuadTexture;
            return _cctvCamTextures[camIndex];
        }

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
        private MeshRenderer _enterMallMarqueeRenderer;
        private readonly List<Transform> _flagshipSpinners = new List<Transform>();
        private readonly List<Transform> _deluxeSparkles = new List<Transform>();
        private readonly List<Transform> _deluxeChandeliers = new List<Transform>();
        private Texture2D _forLeaseTexture;
        public int DioramaUpgradedBayCount { get; private set; }
        public int DioramaDeluxeBayCount { get; private set; }
        private readonly Dictionary<LobbyStationKind, MeshRenderer> _stationRings = new Dictionary<LobbyStationKind, MeshRenderer>();
        private readonly List<Texture2D> _signpostTextures = new List<Texture2D>();
        private int _signpostCount;

        private bool _patrolDoorOpen;
        private bool _patrolDoorSlammed;
        private float _doorOpenAngle; // 0 = closed, 108 = wide open into Grand Court

        // Live animated 4-cam CCTV security monitor textures (~10 Hz, SRP Batcher clean!)
        private const int CctvW = 128;
        private const int CctvH = 96;
        private readonly Texture2D[] _cctvCamTextures = new Texture2D[CctvCamCount];
        private Texture2D _cctvQuadTexture;
        private readonly Color32[] _cctvPixelBuf = new Color32[CctvW * CctvH];
        private readonly Color32[] _cctvQuadBuf = new Color32[(CctvW * 2) * (CctvH * 2)];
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

            // Gently pulse the backlit green ENTER MALL -> marquee above the PATROL double doors
            if (_enterMallMarqueeRenderer != null && _enterMallMarqueeRenderer.sharedMaterial != null)
            {
                float pulse = 0.80f + 0.20f * Mathf.Sin(Time.unscaledTime * 3.8f);
                Color marqueeTint = _patrolDoorSlammed
                    ? new Color(1.00f, 0.36f, 0.34f)
                    : Color.Lerp(new Color(0.74f, 1.00f, 0.78f), Color.white, pulse * 0.65f);
                var m = _enterMallMarqueeRenderer.sharedMaterial;
                m.color = marqueeTint;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", marqueeTint);
            }

            // Keep flagship/deluxe diorama accents subtly alive while the room sits attached to the mall!
            float tNow = Time.unscaledTime;
            for (int i = 0; i < _flagshipSpinners.Count; i++)
            {
                if (_flagshipSpinners[i] != null)
                    _flagshipSpinners[i].Rotate(0f, 90f * dt, 0f, Space.Self);
            }
            for (int i = 0; i < _deluxeChandeliers.Count; i++)
            {
                var ch = _deluxeChandeliers[i];
                if (ch == null) continue;
                float sway = Mathf.Sin(tNow * 2.4f + i * 1.15f) * 4.5f;
                ch.localRotation = Quaternion.Euler(sway, tNow * 35f + i * 45f, sway * 0.5f);
            }
            for (int i = 0; i < _deluxeSparkles.Count; i++)
            {
                var sp = _deluxeSparkles[i];
                if (sp == null) continue;
                float twinkle = 0.52f + 0.58f * Mathf.Abs(Mathf.Sin(tNow * 4.6f + i * 1.37f));
                sp.localScale = Vector3.one * (0.042f * twinkle);
                sp.Rotate(0f, 130f * dt, 45f * dt, Space.Self);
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
                case LobbyStationKind.Lockers:      return _roomOrigin + LockersPos + new Vector3(0.4f, 2.55f, 0f);
                case LobbyStationKind.Upgrades:     return _roomOrigin + DioramaPos + new Vector3(0f, 1.95f, 0f);
                case LobbyStationKind.Codex:        return _roomOrigin + CodexPos + new Vector3(-0.6f, 2.55f, 0f);
                case LobbyStationKind.CctvMonitors: return _roomOrigin + new Vector3(-4.10f, 3.30f, RoomHalfD - 0.65f);
                case LobbyStationKind.PatrolDoor:   return _roomOrigin + PatrolDoorPos + new Vector3(0f, 3.15f, 0.35f);
                default:                            return _roomOrigin;
            }
        }

        public void Tick(float dt, Camera cam, LobbyStationKind openStationModal)
        {
            if (!IsActive || !_built) return;

            TickDoorAnimation(dt);

            // Animate 4-feed live CCTV monitor wall & quad Texture2D smoothly at ~10 Hz
            _cctvClock += dt;
            _cctvAnimTimer -= dt;
            if (_cctvAnimTimer <= 0f)
            {
                _cctvAnimTimer = 0.10f;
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
            NearestStationActionName = "";

            float bestDist = 3.05f;
            CheckStationCandidate(LobbyStationKind.Lockers, LockersPos, "SURVIVORS", 2.85f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.Upgrades, DioramaPos, "MALL UPGRADES", 3.05f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.Codex, CodexPos, "CODEX & LOG", 2.85f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.CctvMonitors, CctvPos, "CCTV MONITORS", 2.75f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.PatrolDoor, PatrolDoorPos, "ENTER MALL", 3.00f, ref bestDist);
        }

        private void CheckStationCandidate(LobbyStationKind kind, Vector3 stationLocalPos, string actionName, float radius, ref float bestDist)
        {
            float dx = _playerLocalPos.x - stationLocalPos.x;
            float dz = _playerLocalPos.z - stationLocalPos.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist <= radius && dist < bestDist)
            {
                bestDist = dist;
                NearestStation = kind;
                NearestStationActionName = actionName;
                NearestStationPrompt = $"{ControlInput.GetActionGlyph("interact")} {actionName}";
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
                case LobbyStationKind.Lockers:      return new Color(0.22f, 0.88f, 1.00f);
                case LobbyStationKind.Upgrades:     return new Color(1.00f, 0.82f, 0.20f);
                case LobbyStationKind.Codex:        return new Color(0.96f, 0.36f, 0.42f);
                case LobbyStationKind.CctvMonitors: return new Color(0.24f, 0.96f, 0.58f);
                case LobbyStationKind.PatrolDoor:   return new Color(0.32f, 0.94f, 0.42f);
                default:                            return Color.white;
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
            else if (openModal == LobbyStationKind.CctvMonitors)
            {
                desiredLocalPos = new Vector3(-3.85f, 2.75f, 0.25f);
                desiredLocalLook = new Vector3(-4.10f, 2.52f, RoomHalfD - 0.30f);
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

            // 3. Wall of 4 Live Animated CCTV Surveillance Monitors (North-West wall right beside PATROL door!)
            BuildCctvMonitorWall(toon);

            // 4. Security Desk with Coffee Mug, Pink Donut Box & Live Quad-Feed CRT Terminal (below CCTV bank!)
            BuildSecurityDesk(toon);

            // 5. Corkboard Evidence Board with Red String & Shift Checklist Clipboard (West wall)
            BuildEvidenceBoardAndChecklist(toon);

            // 6. Miniature Storefront Rentals Diorama Table (Southwest)
            BuildStorefrontDioramaTable(toon);

            // 7. Character Lockers Bank (East wall) + Cosmetic Segway Charging Dock (SE corner)
            BuildCharacterLockersAndSegwayDock(toon);

            // 8. Heavy Reinforced PATROL Security Door on North wall opening directly onto Grand Court white tiles!
            BuildPatrolDoor(toon);

            // 8B. 5 Crisp Diegetic Backlit Overhead Enamel Wall Signposts (Spec 032)
            BuildOverheadStationSignposts(toon);

            // 9. Interactive floor highlight rings at each of the 5 stations
            BuildStationFloorRing(LobbyStationKind.Lockers, LockersPos, 1.35f, toon);
            BuildStationFloorRing(LobbyStationKind.Upgrades, DioramaPos + new Vector3(0f, 0f, 1.55f), 1.15f, toon);
            BuildStationFloorRing(LobbyStationKind.Codex, CodexPos, 1.30f, toon);
            BuildStationFloorRing(LobbyStationKind.CctvMonitors, CctvPos, 1.15f, toon);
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
            wallRoot.localPosition = new Vector3(-4.10f, 2.46f, RoomHalfD - 0.34f);

            // Heavy steel monitor rack backing
            CreateBox("CctvRackFrame", new Vector3(0f, 0f, 0.16f), new Vector3(4.55f, 2.35f, 0.26f),
                new Color(0.14f, 0.16f, 0.20f), toon, wallRoot);

            Shader unlit = ResolveUnlitShader();

            // Unified 2x2 Quad CCTV Texture (256x192) for the Security Desk terminal & HUD modal
            _cctvQuadTexture = new Texture2D(CctvW * 2, CctvH * 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            // 4 chunky 2x2 back-wall CRT surveillance monitors (CAM 01..04)
            for (int i = 0; i < CctvCamCount; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float mx = (col == 0 ? -1.04f : 1.04f);
                float my = (row == 0 ? 0.54f : -0.54f);

                // Chunky CRT casing + dark bezel trim
                CreateBox($"CctvCase_{i}", new Vector3(mx, my, 0.04f), new Vector3(1.94f, 1.02f, 0.38f),
                    new Color(0.18f, 0.20f, 0.25f), toon, wallRoot);
                // Recording LED
                CreateBox($"CctvLed_{i}", new Vector3(mx + 0.80f, my - 0.40f, -0.16f), new Vector3(0.09f, 0.06f, 0.04f),
                    new Color(1.00f, 0.20f, 0.22f), toon, wallRoot, 1.6f);

                // Live animated CRT screen texture (128x96)
                var tex = new Texture2D(CctvW, CctvH, TextureFormat.RGBA32, false)
                {
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                _cctvCamTextures[i] = tex;

                var screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
                screen.name = $"CctvScreen_{i}";
                screen.transform.SetParent(wallRoot, false);
                screen.transform.localPosition = new Vector3(mx, my + 0.02f, -0.165f);
                screen.transform.localRotation = Quaternion.identity;
                screen.transform.localScale = new Vector3(1.74f, 0.84f, 1f);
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
            int frameIdx = CctvFrameCount++;
            int quadW = CctvW * 2;
            bool recOn = ((int)(t * 2.2f) & 1) == 0;
            int totalSecs = Mathf.FloorToInt(t) + 13 * 3600 + 42 * 60 + 18;
            int hh = (totalSecs / 3600) % 24;
            int mm = (totalSecs / 60) % 60;
            int ss = totalSecs % 60;
            string clockStr = $"{hh:00}:{mm:00}:{ss:00}";

            for (int camIdx = 0; camIdx < CctvCamCount; camIdx++)
            {
                var tex = _cctvCamTextures[camIdx];
                if (tex == null) continue;

                RenderCctvCamFrame(camIdx, t, frameIdx, recOn, clockStr);
                tex.SetPixels32(_cctvPixelBuf);
                tex.Apply(false, false);

                // Blit into unified 2x2 quad surveillance texture (CAM 01 TL, CAM 02 TR, CAM 03 BL, CAM 04 BR)
                int qCol = camIdx % 2;
                int qRowTop = camIdx / 2;
                int dstX0 = qCol * CctvW;
                int dstY0 = (1 - qRowTop) * CctvH; // Texture2D y=0 is bottom!
                for (int y = 0; y < CctvH; y++)
                {
                    int srcRow = y * CctvW;
                    int dstRow = (dstY0 + y) * quadW + dstX0;
                    for (int x = 0; x < CctvW; x++)
                    {
                        _cctvQuadBuf[dstRow + x] = _cctvPixelBuf[srcRow + x];
                    }
                }
            }

            // Crisp dark ink crosshair divider between the 4 quad feeds
            if (_cctvQuadTexture != null)
            {
                Color32 sep = new Color32(14, 18, 24, 255);
                int quadH = CctvH * 2;
                for (int y = 0; y < quadH; y++)
                {
                    int row = y * quadW;
                    _cctvQuadBuf[row + CctvW - 1] = sep;
                    _cctvQuadBuf[row + CctvW] = sep;
                }
                for (int x = 0; x < quadW; x++)
                {
                    _cctvQuadBuf[(CctvH - 1) * quadW + x] = sep;
                    _cctvQuadBuf[CctvH * quadW + x] = sep;
                }
                _cctvQuadTexture.SetPixels32(_cctvQuadBuf);
                _cctvQuadTexture.Apply(false, false);
            }
        }

        private void RenderCctvCamFrame(int camIdx, float t, int frameIdx, bool recOn, string clockStr)
        {
            // 1. Base phosphor security camera background with scanlines & subtle VHS static grain
            for (int y = 0; y < CctvH; y++)
            {
                bool scan = (y & 1) == 0;
                int row = y * CctvW;
                for (int x = 0; x < CctvW; x++)
                {
                    int hash = ((x * 73 + y * 151 + frameIdx * 37 + camIdx * 19) & 31);
                    int grain = (hash < 3) ? 8 : ((hash == 15) ? -6 : 0);

                    byte r, g, b;
                    if (camIdx == 3 && y > 54)
                    {
                        // CAM 04 EXTERIOR DOORS: warm sunlit parking lot exterior beyond glass doors
                        r = (byte)Mathf.Clamp(52 + (scan ? 6 : 0) + grain, 0, 255);
                        g = (byte)Mathf.Clamp(78 + (scan ? 8 : 0) + grain, 0, 255);
                        b = (byte)Mathf.Clamp(44 + (scan ? 4 : 0) + grain, 0, 255);
                    }
                    else
                    {
                        bool tileAlt = (((x / 10) + (y / 10)) & 1) == 0;
                        int baseG = (tileAlt ? 44 : 36) + (scan ? 7 : 0) + grain;
                        r = (byte)Mathf.Clamp(10 + grain / 2, 0, 255);
                        g = (byte)Mathf.Clamp(baseG, 0, 255);
                        b = (byte)Mathf.Clamp(26 + (scan ? 4 : 0) + grain / 2, 0, 255);
                    }
                    _cctvPixelBuf[row + x] = new Color32(r, g, b, 255);
                }
            }

            Color32 lineCol = new Color32(42, 118, 78, 255);
            Color32 brightWall = new Color32(58, 152, 98, 255);
            Color32 zomBlip = new Color32(126, 255, 148, 255);
            Color32 zomCore = new Color32(204, 255, 214, 255);

            if (camIdx == 0)
            {
                // CAM 01 — GRAND COURT: Overhead circular marble fountain + rotating green radar sweep + shamblers
                int cx = CctvW / 2;
                int cy = CctvH / 2 - 2;
                DrawPixelCircle(cx, cy, 18, new Color32(30, 92, 74, 255), filled: true);
                DrawPixelCircle(cx, cy, 18, brightWall, filled: false);
                DrawPixelCircle(cx, cy, 10, new Color32(64, 198, 178, 255), filled: true);
                DrawPixelCircle(cx, cy, 4, zomCore, filled: true);

                // Rotating sweep beam across Grand Court
                float sweepAng = t * 1.15f;
                float sCos = Mathf.Cos(sweepAng);
                float sSin = Mathf.Sin(sweepAng);
                for (int r = 10; r < 52; r++)
                {
                    int sx = cx + Mathf.RoundToInt(sCos * r);
                    int sy = cy + Mathf.RoundToInt(sSin * r);
                    if (sx >= 0 && sx < CctvW && sy >= 0 && sy < CctvH)
                    {
                        _cctvPixelBuf[sy * CctvW + sx] = new Color32(118, 255, 168, 255);
                    }
                }

                // 5 slow shambling Romero zombie blips orbiting the marble fountain
                for (int z = 0; z < 5; z++)
                {
                    float ang = t * (0.28f + z * 0.06f) * ((z & 1) == 0 ? 1f : -1f) + z * 1.35f;
                    float rad = 25f + (z % 3) * 7f + Mathf.Sin(t * 2.1f + z) * 2.2f;
                    int zx = cx + Mathf.RoundToInt(Mathf.Cos(ang) * rad);
                    int zy = cy + Mathf.RoundToInt(Mathf.Sin(ang) * rad * 0.72f);
                    FillPixelRect(zx - 2, zy - 2, 5, 5, zomBlip);
                    FillPixelRect(zx - 1, zy - 1, 3, 3, zomCore);
                }
            }
            else if (camIdx == 1)
            {
                // CAM 02 — FOOD COURT: Overhead counters, tables/chairs, and chunky glowing-amber Fryer Brute!
                FillPixelRect(8, 66, 112, 12, brightWall); // Food court counter strip
                for (int bay = 0; bay < 4; bay++)
                {
                    FillPixelRect(14 + bay * 27, 68, 18, 7, new Color32(28, 76, 54, 255));
                }
                // Scattered dining tables & chairs
                for (int tb = 0; tb < 6; tb++)
                {
                    int tx = 18 + (tb % 3) * 38;
                    int ty = 18 + (tb / 3) * 24;
                    FillPixelRect(tx, ty, 14, 10, lineCol);
                    FillPixelRect(tx - 3, ty + 3, 2, 4, brightWall);
                    FillPixelRect(tx + 15, ty + 3, 2, 4, brightWall);
                }
                // Chunky Fryer Brute shambling past with amber fryer glow
                int fx = 14 + Mathf.RoundToInt(Mathf.PingPong(t * 9.5f, 92f));
                int fy = 46 + Mathf.RoundToInt(Mathf.Sin(t * 3.8f) * 3f);
                FillPixelRect(fx - 4, fy - 4, 9, 9, new Color32(255, 178, 42, 255));
                FillPixelRect(fx - 2, fy - 2, 5, 5, new Color32(255, 240, 140, 255));
                // 3 shamblers near tables
                for (int z = 0; z < 3; z++)
                {
                    int zx = 16 + Mathf.RoundToInt(Mathf.Repeat(t * (5.2f + z * 1.4f) + z * 37f, 96f));
                    int zy = 14 + z * 12;
                    FillPixelRect(zx - 2, zy - 2, 4, 4, zomBlip);
                }
            }
            else if (camIdx == 2)
            {
                // CAM 03 — MAIN CONCOURSE: Long skylight corridor, bright floor light pools, Cart Pusher + shamblers
                FillPixelRect(0, 68, CctvW, 12, lineCol);
                FillPixelRect(0, 10, CctvW, 10, lineCol);
                // Bright skylight pools down the concourse center
                for (int p = 0; p < 3; p++)
                {
                    FillPixelRect(14 + p * 38, 30, 22, 28, new Color32(34, 96, 70, 255));
                }
                // Shopping Cart Pusher trundling along concourse with metallic cart rectangle ahead
                int cxPos = Mathf.RoundToInt(Mathf.Repeat(t * 14.0f, CctvW + 24f)) - 12;
                int cyPos = 42 + Mathf.RoundToInt(Mathf.Sin(t * 5.0f) * 2f);
                FillPixelRect(cxPos, cyPos - 3, 6, 6, zomBlip);
                FillPixelRect(cxPos + 7, cyPos - 4, 11, 8, new Color32(180, 242, 255, 255)); // Shopping cart!
                FillPixelRect(cxPos + 9, cyPos - 2, 7, 4, new Color32(255, 194, 58, 255)); // Groceries inside
                // 4 shamblers down concourse
                for (int z = 0; z < 4; z++)
                {
                    int zx = Mathf.RoundToInt(Mathf.Repeat(CctvW - (t * (4.5f + z * 1.1f) + z * 28f), CctvW));
                    int zy = 24 + (z % 2) * 30;
                    FillPixelRect(zx - 2, zy - 2, 4, 4, zomBlip);
                    FillPixelRect(zx - 1, zy - 1, 2, 2, zomCore);
                }
            }
            else
            {
                // CAM 04 — EXTERIOR DOORS: Wide glass entrance doors with warm daylight + crowd banging outside
                FillPixelRect(0, 50, CctvW, 5, new Color32(112, 236, 198, 255)); // Glass door mullions
                for (int mull = 16; mull < CctvW; mull += 24)
                {
                    FillPixelRect(mull, 48, 3, 9, brightWall);
                }
                // Crowd of 7 zombies crowding & slamming against the exterior glass doors
                for (int z = 0; z < 7; z++)
                {
                    int zx = 12 + z * 17 + Mathf.RoundToInt(Mathf.Sin(t * 3.1f + z * 1.7f) * 2.5f);
                    float slam = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 4.4f + z * 0.9f)), 3f);
                    int zy = 62 - Mathf.RoundToInt(slam * 7f) + (z & 1) * 5;
                    FillPixelRect(zx - 3, zy - 2, 6, 6, zomBlip);
                    FillPixelRect(zx - 1, zy, 3, 3, zomCore);
                }
            }

            // Crisp corner surveillance brackets
            FillPixelRect(3, CctvH - 5, 8, 2, brightWall);
            FillPixelRect(3, CctvH - 11, 2, 8, brightWall);
            FillPixelRect(CctvW - 11, 3, 8, 2, brightWall);
            FillPixelRect(CctvW - 5, 3, 2, 8, brightWall);

            // Top-left CAM 01..04 micro label + bottom-left timestamp
            DrawPixelString(5, CctvH - 12, $"CAM 0{camIdx + 1}", zomCore, 1, _cctvPixelBuf, CctvW, CctvH);
            DrawPixelString(5, 4, clockStr, new Color32(150, 240, 178, 255), 1, _cctvPixelBuf, CctvW, CctvH);

            // Blinking red REC indicator in top-right corner
            if (recOn)
            {
                FillPixelRect(CctvW - 28, CctvH - 11, 5, 5, new Color32(255, 58, 66, 255));
                DrawPixelString(CctvW - 21, CctvH - 12, "REC", new Color32(255, 92, 98, 255), 1, _cctvPixelBuf, CctvW, CctvH);
            }
        }

        private void DrawPixelCircle(int cx, int cy, int radius, Color32 col, bool filled)
        {
            int r2 = radius * radius;
            int inner2 = (radius - 1) * (radius - 1);
            int yMin = Mathf.Max(0, cy - radius);
            int yMax = Mathf.Min(CctvH - 1, cy + radius);
            int xMin = Mathf.Max(0, cx - radius);
            int xMax = Mathf.Min(CctvW - 1, cx + radius);
            for (int y = yMin; y <= yMax; y++)
            {
                int dy = y - cy;
                int row = y * CctvW;
                for (int x = xMin; x <= xMax; x++)
                {
                    int dx = x - cx;
                    int d2 = dx * dx + dy * dy;
                    if (filled ? (d2 <= r2) : (d2 <= r2 && d2 >= inner2))
                    {
                        _cctvPixelBuf[row + x] = col;
                    }
                }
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

        // =====================================================================
        // 5 DIEGETIC BACKLIT OVERHEAD STATION SIGNPOSTS (Spec 032)
        // =====================================================================
        private void BuildOverheadStationSignposts(Shader toon)
        {
            Shader unlit = ResolveUnlitShader();
            var signsRoot = new GameObject("OverheadStationSignposts").transform;
            signsRoot.SetParent(_root.transform, false);
            _signpostCount = 0;

            Color inkBorder = new Color(0.08f, 0.07f, 0.12f);
            Color creamText = new Color(1.00f, 0.97f, 0.88f);

            // 1. SURVIVORS (East wall above Character Lockers Bank, facing -X into room)
            BuildOverheadSignpost("Signpost_Survivors", "SURVIVORS",
                new Vector3(RoomHalfW - 0.86f, 3.18f, 0.90f), Quaternion.Euler(0f, 90f, 0f),
                2.50f, 0.50f, new Color(0.10f, 0.56f, 0.72f), inkBorder, creamText, toon, unlit, signsRoot, out _);

            // 2. MALL UPGRADES (Overhead twin-post placard above Storefront Diorama table, facing -Z)
            CreateBox("DioramaSignPostL", new Vector3(DioramaPos.x - 1.15f, 1.62f, DioramaPos.z + 0.96f),
                new Vector3(0.07f, 1.44f, 0.07f), new Color(0.18f, 0.20f, 0.26f), toon, signsRoot);
            CreateBox("DioramaSignPostR", new Vector3(DioramaPos.x + 1.15f, 1.62f, DioramaPos.z + 0.96f),
                new Vector3(0.07f, 1.44f, 0.07f), new Color(0.18f, 0.20f, 0.26f), toon, signsRoot);
            BuildOverheadSignpost("Signpost_MallUpgrades", "MALL UPGRADES",
                new Vector3(DioramaPos.x, 2.38f, DioramaPos.z + 0.96f), Quaternion.identity,
                2.65f, 0.50f, new Color(0.88f, 0.64f, 0.12f), inkBorder, inkBorder, toon, unlit, signsRoot, out _);

            // 3. CODEX & LOG (West wall above Evidence Corkboard, facing +X into room)
            BuildOverheadSignpost("Signpost_CodexLog", "CODEX & LOG",
                new Vector3(-RoomHalfW + 0.26f, 3.30f, 0.05f), Quaternion.Euler(0f, -90f, 0f),
                2.50f, 0.50f, new Color(0.86f, 0.32f, 0.18f), inkBorder, creamText, toon, unlit, signsRoot, out _);

            // 4. CCTV MONITORS (North-West wall above 4-Cam CCTV Monitor Bank, facing -Z)
            BuildOverheadSignpost("Signpost_CctvMonitors", "CCTV MONITORS",
                new Vector3(-4.10f, 3.92f, RoomHalfD - 0.18f), Quaternion.identity,
                2.80f, 0.50f, new Color(0.12f, 0.46f, 0.30f), inkBorder, new Color(0.72f, 1.00f, 0.78f), toon, unlit, signsRoot, out _);

            // 5. ENTER MALL -> (Warm glowing pulsing green marquee bar above PATROL Double Doors, facing -Z)
            BuildOverheadSignpost("Signpost_EnterMall", "ENTER MALL ->",
                new Vector3(PatrolDoorPos.x, 3.56f, RoomHalfD - 0.24f), Quaternion.identity,
                2.85f, 0.56f, new Color(0.16f, 0.78f, 0.32f), inkBorder, creamText, toon, unlit, signsRoot, out _enterMallMarqueeRenderer);
        }

        private void BuildOverheadSignpost(
            string objName,
            string label,
            Vector3 localPos,
            Quaternion localRot,
            float width,
            float height,
            Color bgCol,
            Color borderCol,
            Color textCol,
            Shader toon,
            Shader unlit,
            Transform parent,
            out MeshRenderer faceRenderer)
        {
            var holder = new GameObject(objName).transform;
            holder.SetParent(parent, false);
            holder.localPosition = localPos;
            holder.localRotation = localRot;

            // Chunky dark-ink enamel frame box
            CreateBox("Frame", Vector3.zero, new Vector3(width + 0.12f, height + 0.12f, 0.14f), borderCol, toon, holder);

            // Backlit procedural enamel face texture
            Texture2D tex = BuildSignpostTexture(label, bgCol, borderCol, textCol);
            _signpostTextures.Add(tex);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Face";
            quad.transform.SetParent(holder, false);
            quad.transform.localPosition = new Vector3(0f, 0f, -0.082f);
            quad.transform.localRotation = Quaternion.identity;
            quad.transform.localScale = new Vector3(width, height, 1f);
            Destroy(quad.GetComponent<Collider>());

            var mat = new Material(unlit);
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            faceRenderer = quad.GetComponent<MeshRenderer>();
            faceRenderer.sharedMaterial = mat;
            _signpostCount++;
        }

        private static Texture2D BuildSignpostTexture(string label, Color bgCol, Color borderCol, Color textCol)
        {
            const int tw = 256;
            const int th = 48;
            var buf = new Color32[tw * th];
            Color32 bg = bgCol;
            Color32 bgTop = Color.Lerp(bgCol, Color.white, 0.18f);
            Color32 border = borderCol;
            Color32 txt = textCol;
            Color32 shadow = new Color32(18, 16, 26, 255);

            for (int y = 0; y < th; y++)
            {
                bool isBorder = y < 4 || y >= th - 4;
                Color32 rowFill = y > th / 2 ? bgTop : bg;
                int row = y * tw;
                for (int x = 0; x < tw; x++)
                {
                    buf[row + x] = (isBorder || x < 4 || x >= tw - 4) ? border : rowFill;
                }
            }

            string upper = (label ?? "").ToUpperInvariant();
            int scale = 3;
            int charAdvance = 6 * scale;
            int totalW = Mathf.Max(1, upper.Length * charAdvance - scale);
            if (totalW > tw - 16)
            {
                scale = 2;
                charAdvance = 6 * scale;
                totalW = Mathf.Max(1, upper.Length * charAdvance - scale);
            }
            int startX = (tw - totalW) / 2;
            int startY = (th - 7 * scale) / 2;

            DrawPixelString(startX + 2, startY - 2, upper, shadow, scale, buf, tw, th);
            DrawPixelString(startX, startY, upper, txt, scale, buf, tw, th);

            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(buf);
            tex.Apply(false, false);
            return tex;
        }

        private static void DrawPixelString(string text, int x, int y, Color32 col, int scale, Color32[] buf, int bufW, int bufH)
        {
            DrawPixelString(x, y, text, col, scale, buf, bufW, bufH);
        }

        private static void DrawPixelString(int startX, int startY, string text, Color32 col, int scale, Color32[] buf, int bufW, int bufH)
        {
            if (string.IsNullOrEmpty(text)) return;
            int cx = startX;
            for (int i = 0; i < text.Length; i++)
            {
                byte[] rows = GetPixelGlyphRows(text[i]);
                if (rows != null)
                {
                    for (int r = 0; r < 7; r++)
                    {
                        byte bits = rows[r];
                        int pyBase = startY + (6 - r) * scale; // Flip row 0 to top of Texture2D!
                        for (int c = 0; c < 5; c++)
                        {
                            if ((bits & (1 << (4 - c))) == 0) continue;
                            int pxBase = cx + c * scale;
                            for (int sy = 0; sy < scale; sy++)
                            {
                                int py = pyBase + sy;
                                if (py < 0 || py >= bufH) continue;
                                int rowOff = py * bufW;
                                for (int sx = 0; sx < scale; sx++)
                                {
                                    int px = pxBase + sx;
                                    if (px >= 0 && px < bufW) buf[rowOff + px] = col;
                                }
                            }
                        }
                    }
                }
                cx += 6 * scale;
            }
        }

        private static byte[] GetPixelGlyphRows(char ch)
        {
            switch (char.ToUpperInvariant(ch))
            {
                case 'A': return new byte[] { 14, 17, 17, 31, 17, 17, 17 };
                case 'B': return new byte[] { 30, 17, 17, 30, 17, 17, 30 };
                case 'C': return new byte[] { 14, 17, 16, 16, 16, 17, 14 };
                case 'D': return new byte[] { 28, 18, 17, 17, 17, 18, 28 };
                case 'E': return new byte[] { 31, 16, 16, 30, 16, 16, 31 };
                case 'F': return new byte[] { 31, 16, 16, 30, 16, 16, 16 };
                case 'G': return new byte[] { 14, 17, 16, 23, 17, 17, 15 };
                case 'H': return new byte[] { 17, 17, 17, 31, 17, 17, 17 };
                case 'I': return new byte[] { 14,  4,  4,  4,  4,  4, 14 };
                case 'J': return new byte[] {  7,  2,  2,  2, 18, 18, 12 };
                case 'K': return new byte[] { 17, 18, 20, 24, 20, 18, 17 };
                case 'L': return new byte[] { 16, 16, 16, 16, 16, 16, 31 };
                case 'M': return new byte[] { 17, 27, 21, 21, 17, 17, 17 };
                case 'N': return new byte[] { 17, 25, 21, 19, 17, 17, 17 };
                case 'O': return new byte[] { 14, 17, 17, 17, 17, 17, 14 };
                case 'P': return new byte[] { 30, 17, 17, 30, 16, 16, 16 };
                case 'Q': return new byte[] { 14, 17, 17, 17, 21, 18, 13 };
                case 'R': return new byte[] { 30, 17, 17, 30, 20, 18, 17 };
                case 'S': return new byte[] { 15, 16, 16, 14,  1,  1, 30 };
                case 'T': return new byte[] { 31,  4,  4,  4,  4,  4,  4 };
                case 'U': return new byte[] { 17, 17, 17, 17, 17, 17, 14 };
                case 'V': return new byte[] { 17, 17, 17, 17, 17, 10,  4 };
                case 'W': return new byte[] { 17, 17, 17, 21, 21, 27, 17 };
                case 'X': return new byte[] { 17, 17, 10,  4, 10, 17, 17 };
                case 'Y': return new byte[] { 17, 17, 10,  4,  4,  4,  4 };
                case 'Z': return new byte[] { 31,  1,  2,  4,  8, 16, 31 };
                case '0': return new byte[] { 14, 17, 19, 21, 25, 17, 14 };
                case '1': return new byte[] {  4, 12,  4,  4,  4,  4, 14 };
                case '2': return new byte[] { 14, 17,  1,  6,  8, 16, 31 };
                case '3': return new byte[] { 30,  1,  1, 14,  1,  1, 30 };
                case '4': return new byte[] {  2,  6, 10, 18, 31,  2,  2 };
                case '5': return new byte[] { 31, 16, 30,  1,  1, 17, 14 };
                case '6': return new byte[] { 14, 16, 30, 17, 17, 17, 14 };
                case '7': return new byte[] { 31,  1,  2,  4,  8,  8,  8 };
                case '8': return new byte[] { 14, 17, 17, 14, 17, 17, 14 };
                case '9': return new byte[] { 14, 17, 17, 15,  1,  2, 12 };
                case '&': return new byte[] { 12, 18, 18, 12, 21, 18, 13 };
                case '-': return new byte[] {  0,  0,  0, 31,  0,  0,  0 };
                case '>': return new byte[] { 16,  8,  4,  2,  4,  8, 16 };
                case ':': return new byte[] {  0,  4,  4,  0,  4,  4,  0 };
                case '.': return new byte[] {  0,  0,  0,  0,  0,  6,  6 };
                default:  return null;
            }
        }

        private static Shader ResolveUnlitShader()
        {
            return Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");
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

            // Chunky CRT CCTV Console Terminal on left side of desk (bound to live 2x2 quad feed!)
            CreateBox("CrtTerminalBody", new Vector3(-1.25f, 1.34f, 0.10f), new Vector3(0.86f, 0.64f, 0.72f), new Color(0.76f, 0.74f, 0.66f), toon, desk);
            var deskScreen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            deskScreen.name = "CrtTerminalScreen";
            deskScreen.transform.SetParent(desk, false);
            deskScreen.transform.localPosition = new Vector3(-1.25f, 1.38f, -0.275f);
            deskScreen.transform.localRotation = Quaternion.identity;
            deskScreen.transform.localScale = new Vector3(0.68f, 0.48f, 1f);
            Destroy(deskScreen.GetComponent<Collider>());
            var deskScreenMat = new Material(ResolveUnlitShader());
            if (_cctvQuadTexture != null)
            {
                if (deskScreenMat.HasProperty("_BaseMap")) deskScreenMat.SetTexture("_BaseMap", _cctvQuadTexture);
                if (deskScreenMat.HasProperty("_MainTex")) deskScreenMat.SetTexture("_MainTex", _cctvQuadTexture);
            }
            deskScreenMat.color = Color.white;
            if (deskScreenMat.HasProperty("_BaseColor")) deskScreenMat.SetColor("_BaseColor", Color.white);
            deskScreen.GetComponent<MeshRenderer>().sharedMaterial = deskScreenMat;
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
            _deluxeSparkles.Clear();
            _deluxeChandeliers.Clear();
            DioramaUpgradedBayCount = 0;
            DioramaDeluxeBayCount = 0;

            for (int i = _dioramaShopsRoot.childCount - 1; i >= 0; i--)
                Destroy(_dioramaShopsRoot.GetChild(i).gameObject);

            Shader toon = ResolveToonShader();
            Shader unlit = ResolveUnlitShader();
            if (_forLeaseTexture == null)
            {
                _forLeaseTexture = BuildSignpostTexture(
                    "FOR LEASE",
                    new Color(0.84f, 0.14f, 0.18f),
                    new Color(0.10f, 0.09f, 0.14f),
                    new Color(1.00f, 0.96f, 0.88f));
                _signpostTextures.Add(_forLeaseTexture);
            }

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

            Color goldCol = new Color(1.00f, 0.82f, 0.22f);
            Color brassCol = new Color(0.86f, 0.68f, 0.24f);
            Color creamCol = new Color(0.98f, 0.95f, 0.86f);

            int count = Mathf.Min(slots.Length, db.Storefronts.Count);
            for (int i = 0; i < count; i++)
            {
                var sf = db.Storefronts[i];
                int lv = Mathf.Clamp(meta.GetStorefrontLevel(sf.id), 0, MetaProgression.MaxStorefrontLevel);
                if (lv >= 1) DioramaUpgradedBayCount++;
                if (lv >= MetaProgression.MaxStorefrontLevel) DioramaDeluxeBayCount++;

                bool northRow = i < 4;
                float faceSign = northRow ? -1f : 1f;

                var shop = new GameObject($"MiniShop_{sf.key}_Lv{lv}").transform;
                shop.SetParent(_dioramaShopsRoot, false);
                shop.localPosition = slots[i];

                float h = 0.34f + lv * 0.052f;
                Color bodyCol = lv == 0
                    ? new Color(0.30f, 0.31f, 0.36f)
                    : (lv >= 4
                        ? new Color(0.96f, 0.93f, 0.85f)
                        : Color.Lerp(new Color(0.76f, 0.78f, 0.84f), sf.accentColor, 0.18f + lv * 0.04f));

                // Core miniature storefront block
                CreateBox("Body", new Vector3(0f, h * 0.5f, 0f), new Vector3(0.56f, h, 0.42f), bodyCol, toon, shop);

                if (lv == 0)
                {
                    // Lv.0 (SHUTTERED): Closed gray ribbed mini-shutter, dim unlit showcase, tiny "FOR LEASE" placard
                    CreateBox("DimShowcaseBack", new Vector3(0f, h * 0.42f, faceSign * 0.212f), new Vector3(0.46f, h * 0.66f, 0.015f),
                        new Color(0.16f, 0.17f, 0.21f), toon, shop);
                    const int slats = 5;
                    for (int s = 0; s < slats; s++)
                    {
                        float sy = h * (0.16f + s * 0.135f);
                        Color slatCol = (s % 2 == 0) ? new Color(0.48f, 0.51f, 0.56f) : new Color(0.38f, 0.41f, 0.46f);
                        CreateBox($"ShutterSlat_{s}", new Vector3(0f, sy, faceSign * 0.222f), new Vector3(0.44f, 0.036f, 0.022f), slatCol, toon, shop);
                    }
                    CreateBox("ShutterBottomBar", new Vector3(0f, 0.04f, faceSign * 0.226f), new Vector3(0.46f, 0.032f, 0.028f),
                        new Color(0.28f, 0.30f, 0.35f), toon, shop);

                    // Tiny "FOR LEASE" placard centered on the closed shutter
                    CreateBox("ForLeaseBacking", new Vector3(0f, h * 0.48f, faceSign * 0.236f), new Vector3(0.30f, 0.105f, 0.014f),
                        new Color(0.12f, 0.11f, 0.16f), toon, shop);
                    var leaseQuad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    leaseQuad.name = "ForLeasePlacard";
                    leaseQuad.transform.SetParent(shop, false);
                    leaseQuad.transform.localPosition = new Vector3(0f, h * 0.48f, faceSign * 0.246f);
                    leaseQuad.transform.localRotation = faceSign < 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                    leaseQuad.transform.localScale = new Vector3(0.28f, 0.088f, 1f);
                    Destroy(leaseQuad.GetComponent<Collider>());
                    var leaseMat = new Material(unlit);
                    if (leaseMat.HasProperty("_BaseMap")) leaseMat.SetTexture("_BaseMap", _forLeaseTexture);
                    if (leaseMat.HasProperty("_MainTex")) leaseMat.SetTexture("_MainTex", _forLeaseTexture);
                    leaseMat.color = Color.white;
                    if (leaseMat.HasProperty("_BaseColor")) leaseMat.SetColor("_BaseColor", Color.white);
                    leaseQuad.GetComponent<MeshRenderer>().sharedMaterial = leaseMat;
                }
                else
                {
                    // Lv.1 (OPEN): Raised shutter hood, warm interior display glow, signature-colored striped mini-awning
                    CreateBox("RaisedShutterHood", new Vector3(0f, h * 0.80f, faceSign * 0.220f), new Vector3(0.48f, 0.055f, 0.045f),
                        new Color(0.44f, 0.47f, 0.54f), toon, shop);
                    Color glowCol = Color.Lerp(new Color(1.00f, 0.94f, 0.74f), sf.accentColor, lv >= 3 ? 0.26f : 0.08f);
                    CreateBox("WindowGlow", new Vector3(0f, h * 0.40f, faceSign * 0.214f), new Vector3(0.44f, h * 0.54f, 0.028f),
                        glowCol, toon, shop, 0.68f + lv * 0.16f);

                    // Signature-colored striped mini-awning (5 alternating accent & cream stripes)
                    var awningRoot = new GameObject("StripedAwning").transform;
                    awningRoot.SetParent(shop, false);
                    awningRoot.localPosition = new Vector3(0f, h * 0.72f, faceSign * 0.265f);
                    awningRoot.localRotation = Quaternion.Euler(faceSign * 14f, 0f, 0f);
                    const int stripes = 5;
                    float stripeW = 0.52f / stripes;
                    for (int st = 0; st < stripes; st++)
                    {
                        float sx = -0.26f + stripeW * (st + 0.5f);
                        Color stCol = (st % 2 == 0) ? sf.accentColor : creamCol;
                        CreateBox($"AwningStripe_{st}", new Vector3(sx, 0f, 0f), new Vector3(stripeW * 0.98f, 0.036f, 0.145f),
                            stCol, toon, awningRoot, 0.22f);
                    }
                }

                if (lv >= 2)
                {
                    // Lv.2 (POPULAR): Miniature glowing merchandise boxes/props arrayed in front display window
                    CreateBox("DisplayLedge", new Vector3(0f, 0.055f, faceSign * 0.245f), new Vector3(0.46f, 0.032f, 0.085f),
                        new Color(0.90f, 0.88f, 0.82f), toon, shop);
                    Color[] merchCols =
                    {
                        sf.accentColor,
                        new Color(1.00f, 0.80f, 0.24f),
                        new Color(0.28f, 0.88f, 1.00f),
                        Color.Lerp(sf.accentColor, Color.white, 0.42f)
                    };
                    for (int m = 0; m < 4; m++)
                    {
                        float mx = -0.15f + m * 0.10f;
                        float mh = 0.055f + (m % 2) * 0.032f;
                        CreateBox($"MerchProp_{m}", new Vector3(mx, 0.072f + mh * 0.5f, faceSign * 0.245f),
                            new Vector3(0.068f, mh, 0.056f), merchCols[m], toon, shop, 0.55f);
                    }
                }

                if (lv >= 3)
                {
                    // Lv.3 (BOUTIQUE): Bright emissive neon mini-sign along fascia + brass accent pilasters framing the bay
                    CreateBox("NeonSignFrame", new Vector3(0f, h + 0.055f, faceSign * 0.185f), new Vector3(0.52f, 0.105f, 0.055f),
                        new Color(0.14f, 0.13f, 0.19f), toon, shop);
                    CreateBox("NeonSign", new Vector3(0f, h + 0.055f, faceSign * 0.212f), new Vector3(0.46f, 0.068f, 0.032f),
                        sf.accentColor, toon, shop, 1.65f);
                    CreateBox("BrassPilasterL", new Vector3(-0.265f, h * 0.5f, faceSign * 0.215f), new Vector3(0.048f, h, 0.048f),
                        brassCol, toon, shop, 0.45f);
                    CreateBox("BrassPilasterR", new Vector3(0.265f, h * 0.5f, faceSign * 0.215f), new Vector3(0.048f, h, 0.048f),
                        brassCol, toon, shop, 0.45f);
                }

                if (lv >= 4)
                {
                    // Lv.4 (FLAGSHIP): Double-tier illuminated display pedestals + warm boutique spotlight spill on diorama shelf
                    CreateBox("FlagshipPedestalBaseL", new Vector3(-0.14f, 0.09f, faceSign * 0.295f), new Vector3(0.12f, 0.07f, 0.08f),
                        creamCol, toon, shop, 0.35f);
                    CreateBox("FlagshipPedestalTopL", new Vector3(-0.14f, 0.155f, faceSign * 0.295f), new Vector3(0.075f, 0.06f, 0.06f),
                        sf.accentColor, toon, shop, 1.05f);
                    CreateBox("FlagshipPedestalBaseR", new Vector3(0.14f, 0.09f, faceSign * 0.295f), new Vector3(0.12f, 0.07f, 0.08f),
                        creamCol, toon, shop, 0.35f);
                    CreateBox("FlagshipPedestalTopR", new Vector3(0.14f, 0.155f, faceSign * 0.295f), new Vector3(0.075f, 0.06f, 0.06f),
                        goldCol, toon, shop, 1.05f);

                    // Warm boutique spotlight spill pool on diorama table directly in front of the bay
                    var spill = CreatePrim(PrimitiveType.Cylinder, "BoutiqueSpotlightSpill",
                        new Vector3(0f, 0.008f, faceSign * 0.32f), new Vector3(0.52f, 0.008f, 0.28f),
                        new Color(1.00f, 0.90f, 0.58f), toon, shop, 0.95f);
                    spill.transform.localRotation = Quaternion.identity;
                }

                if (lv >= 5)
                {
                    // Lv.5 (★ DELUXE ★): Gleaming golden crown-trim cornice, miniature warm chandelier globe & twinkling gold sparkles!
                    CreateBox("DeluxeCrownCornice", new Vector3(0f, h + 0.125f, 0f), new Vector3(0.60f, 0.044f, 0.46f),
                        goldCol, toon, shop, 1.05f);
                    CreateBox("DeluxeCrownCrest", new Vector3(0f, h + 0.165f, faceSign * 0.20f), new Vector3(0.24f, 0.052f, 0.052f),
                        goldCol, toon, shop, 1.35f);

                    // Miniature suspended warm chandelier globe (smooth organic sphere + gold cap ring)
                    var chandelier = new GameObject("DeluxeChandelier").transform;
                    chandelier.SetParent(shop, false);
                    chandelier.localPosition = new Vector3(0f, h + 0.255f, faceSign * 0.06f);
                    CreateBox("ChandelierStem", new Vector3(0f, -0.055f, 0f), new Vector3(0.022f, 0.10f, 0.022f), goldCol, toon, chandelier, 0.9f);
                    CreateBox("ChandelierRing", Vector3.zero, new Vector3(0.18f, 0.026f, 0.18f), goldCol, toon, chandelier, 1.15f);
                    var globeMat = CreateMaterial(toon, new Color(1.00f, 0.95f, 0.72f), 1.75f);
                    ProceduralOrganicMesh.CreatePart("ChandelierGlobe", OrganicMeshKind.Sphere, chandelier,
                        new Vector3(0f, 0.01f, 0f), new Vector3(0.135f, 0.135f, 0.135f), globeMat);
                    _deluxeChandeliers.Add(chandelier);

                    // 3 animated twinkling gold diamond sparkle accents around the cornice & chandelier
                    Vector3[] sparklePos =
                    {
                        new Vector3(-0.27f, h + 0.20f, faceSign * 0.22f),
                        new Vector3( 0.27f, h + 0.20f, faceSign * 0.22f),
                        new Vector3( 0.00f, h + 0.36f, faceSign * 0.10f)
                    };
                    for (int spIdx = 0; spIdx < sparklePos.Length; spIdx++)
                    {
                        var spGo = CreateBox($"DeluxeSparkle_{spIdx}", sparklePos[spIdx], Vector3.one * 0.042f,
                            new Color(1.00f, 0.92f, 0.36f), toon, shop, 1.95f);
                        spGo.transform.localRotation = Quaternion.Euler(45f, 45f, 0f);
                        _deluxeSparkles.Add(spGo.transform);
                    }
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
            for (int i = 0; i < CctvCamCount; i++)
            {
                if (_cctvCamTextures[i] != null)
                {
                    Destroy(_cctvCamTextures[i]);
                    _cctvCamTextures[i] = null;
                }
            }
            if (_cctvQuadTexture != null)
            {
                Destroy(_cctvQuadTexture);
                _cctvQuadTexture = null;
            }
            for (int i = 0; i < _signpostTextures.Count; i++)
            {
                if (_signpostTextures[i] != null)
                {
                    Destroy(_signpostTextures[i]);
                }
            }
            _signpostTextures.Clear();
        }
    }
}
