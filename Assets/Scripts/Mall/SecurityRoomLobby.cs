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
        public static readonly Vector3 RoomOrigin = new Vector3(0f, -120f, 0f);

        private const float RoomHalfW = 6.6f;
        private const float RoomHalfD = 5.2f;
        private const float RoomHeight = 4.6f;
        private const float PlayerRadius = 0.55f;
        private const float WalkSpeed = 6.4f;

        // Interactive station local positions inside the Control Room
        private static readonly Vector3 LockersPos    = new Vector3(5.35f, 0f, 0.90f);
        private static readonly Vector3 DioramaPos    = new Vector3(-2.75f, 0f, -1.65f);
        private static readonly Vector3 CodexPos      = new Vector3(-5.55f, 0f, 1.40f);
        private static readonly Vector3 PatrolDoorPos = new Vector3(2.30f, 0f, -4.65f);

        // Rectangular solid furniture obstacles in local XZ (minX, maxX, minZ, maxZ)
        private static readonly Rect DeskObstacle    = Rect.MinMaxRect(-2.65f, 2.65f, 2.55f, 4.35f);
        private static readonly Rect DioramaObstacle = Rect.MinMaxRect(-4.15f, -1.35f, -2.75f, -0.55f);
        private static readonly Rect LockerObstacle  = Rect.MinMaxRect(5.65f, 6.65f, -1.05f, 2.85f);

        public bool IsActive { get; private set; }
        public bool IsUsingCC0SurvivorModel { get; private set; }
        public LobbyStationKind NearestStation { get; private set; } = LobbyStationKind.None;
        public string NearestStationPrompt { get; private set; } = "";
        public Vector3 PlayerLocalPos => _playerLocalPos;

        private GameObject _root;
        private Transform _avatarRoot;
        private Transform _avatarVisual;
        private Transform _dioramaShopsRoot;
        private Transform _codexCardsRoot;
        private Transform _checklistRoot;
        private readonly List<Transform> _flagshipSpinners = new List<Transform>();
        private readonly Dictionary<LobbyStationKind, MeshRenderer> _stationRings = new Dictionary<LobbyStationKind, MeshRenderer>();

        // Live animated CCTV security monitor textures (6 screens)
        private const int CctvCount = 6;
        private const int CctvW = 64;
        private const int CctvH = 48;
        private readonly Texture2D[] _cctvTextures = new Texture2D[CctvCount];
        private readonly Color32[] _cctvPixelBuf = new Color32[CctvW * CctvH];
        private float _cctvAnimTimer;
        private float _cctvClock;

        private CharacterId _displayedCharId = (CharacterId)(-1);
        private Vector3 _playerLocalPos = new Vector3(0f, 0f, 0.1f);
        private float _playerYaw = 180f;
        private float _walkBobPhase;
        private Vector3 _camSmoothPos;
        private Vector3 _camSmoothLook;
        private bool _camInit;
        private bool _built;

        // Saved RenderSettings while in the interior Control Room
        private bool _savedFog;
        private Color _savedAmbient;
        private bool _hasSavedRenderSettings;

        public void EnsureBuilt(MetaProgression meta, GameDatabase db, CharacterData initialChar)
        {
            if (!_built)
            {
                BuildRoomGeometry();
                _built = true;
            }
            SetSelectedCharacter(initialChar);
            RefreshMetaVisuals(meta, db);
        }

        public void EnterLobby(Camera cam, MetaProgression meta, GameDatabase db, CharacterData selectedChar)
        {
            EnsureBuilt(meta, db, selectedChar);
            IsActive = true;
            if (_root != null) _root.SetActive(true);

            // Reset player comfortably in the center of the Control Room facing the CCTV wall & stations
            _playerLocalPos = new Vector3(0.4f, 0f, 0.25f);
            _playerYaw = 20f;
            _walkBobPhase = 0f;
            _camInit = false;
            SyncAvatarTransform(0f);
            UpdateNearestStation();

            if (!_hasSavedRenderSettings)
            {
                _savedFog = RenderSettings.fog;
                _savedAmbient = RenderSettings.ambientLight;
                _hasSavedRenderSettings = true;
            }
            RenderSettings.fog = false;
            RenderSettings.ambientLight = new Color(0.36f, 0.40f, 0.48f);

            if (cam != null)
            {
                UpdateLobbyCamera(cam, 0.016f, LobbyStationKind.None, snap: true);
            }
        }

        public void ExitLobby()
        {
            IsActive = false;
            if (_root != null) _root.SetActive(false);

            if (_hasSavedRenderSettings)
            {
                RenderSettings.fog = _savedFog;
                RenderSettings.ambientLight = _savedAmbient;
                _hasSavedRenderSettings = false;
            }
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
                case LobbyStationKind.Lockers:    return RoomOrigin + LockersPos + new Vector3(0.4f, 2.55f, 0f);
                case LobbyStationKind.Upgrades:   return RoomOrigin + DioramaPos + new Vector3(0f, 1.95f, 0f);
                case LobbyStationKind.Codex:      return RoomOrigin + CodexPos + new Vector3(-0.6f, 2.55f, 0f);
                case LobbyStationKind.PatrolDoor: return RoomOrigin + PatrolDoorPos + new Vector3(0f, 3.05f, -0.35f);
                default:                          return RoomOrigin;
            }
        }

        public void Tick(float dt, Camera cam, LobbyStationKind openStationModal)
        {
            if (!IsActive || !_built) return;

            // Animate flagship rooftop spinners on maxed-out Lv.5 miniature storefronts
            for (int i = 0; i < _flagshipSpinners.Count; i++)
            {
                if (_flagshipSpinners[i] != null)
                {
                    _flagshipSpinners[i].Rotate(0f, 110f * dt, 0f, Space.Self);
                }
            }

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
            if (openStationModal == LobbyStationKind.None)
            {
                Vector2 move = ControlInput.MoveAxes;
                if (move.sqrMagnitude > 0.01f)
                {
                    if (move.sqrMagnitude > 1f) move.Normalize();
                    // Move relative to the lobby camera's XZ forward/right
                    Vector3 camFwd = cam != null ? cam.transform.forward : Vector3.forward;
                    camFwd.y = 0f;
                    if (camFwd.sqrMagnitude < 0.001f) camFwd = Vector3.forward;
                    camFwd.Normalize();
                    Vector3 camRight = new Vector3(camFwd.z, 0f, -camFwd.x);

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
            }

            SyncAvatarTransform(moveSpeedNow);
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

        private void UpdateNearestStation()
        {
            NearestStation = LobbyStationKind.None;
            NearestStationPrompt = "";

            float bestDist = 2.65f;
            CheckStationCandidate(LobbyStationKind.Lockers, LockersPos, "[F] LOCKERS", 2.75f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.Upgrades, DioramaPos, "[F] UPGRADES", 2.95f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.Codex, CodexPos, "[F] CODEX", 2.85f, ref bestDist);
            CheckStationCandidate(LobbyStationKind.PatrolDoor, PatrolDoorPos, "[F] START PATROL", 2.65f, ref bestDist);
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
                desiredLocalPos = new Vector3(1.1f, 3.0f, -1.6f);
                desiredLocalLook = new Vector3(5.2f, 1.4f, 0.9f);
            }
            else if (openModal == LobbyStationKind.Upgrades)
            {
                desiredLocalPos = new Vector3(-0.1f, 3.6f, -4.3f);
                desiredLocalLook = new Vector3(-2.75f, 1.15f, -1.65f);
            }
            else if (openModal == LobbyStationKind.Codex)
            {
                desiredLocalPos = new Vector3(-1.3f, 2.85f, -1.1f);
                desiredLocalLook = new Vector3(-6.2f, 1.85f, 1.3f);
            }
            else
            {
                // Cozy isometric-tilted Control Room camera following the walking survivor while keeping CCTV monitors visible!
                desiredLocalPos = new Vector3(
                    Mathf.Clamp(_playerLocalPos.x * 0.42f, -2.8f, 2.8f),
                    5.45f,
                    Mathf.Clamp(_playerLocalPos.z * 0.35f - 6.85f, -7.8f, -5.0f));
                desiredLocalLook = new Vector3(
                    Mathf.Clamp(_playerLocalPos.x * 0.55f, -3.4f, 3.4f),
                    1.35f,
                    Mathf.Clamp(_playerLocalPos.z * 0.50f + 1.15f, -1.6f, 2.8f));
            }

            Vector3 targetPos = RoomOrigin + desiredLocalPos;
            Vector3 targetLook = RoomOrigin + desiredLocalLook;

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
        // PROCEDURAL 3D SECURITY ROOM ARCHITECTURE & PROPS
        // =====================================================================
        private void BuildRoomGeometry()
        {
            _root = new GameObject("MallSecurityControlRoom");
            _root.transform.SetParent(transform, false);
            _root.transform.position = RoomOrigin;

            Shader toon = ResolveToonShader();

            // 1. Floor (checkered scuffed security office linoleum tiles)
            CreateBox("SecurityFloorBase", new Vector3(0f, -0.12f, 0f), new Vector3(RoomHalfW * 2f + 0.6f, 0.24f, RoomHalfD * 2f + 0.6f),
                new Color(0.24f, 0.27f, 0.32f), toon, _root.transform);
            for (int gx = -3; gx <= 3; gx++)
            {
                for (int gz = -2; gz <= 2; gz++)
                {
                    bool alt = ((gx + gz) & 1) == 0;
                    Color tileCol = alt ? new Color(0.32f, 0.35f, 0.40f) : new Color(0.26f, 0.29f, 0.34f);
                    CreateBox($"FloorTile_{gx}_{gz}", new Vector3(gx * 1.85f, 0.005f, gz * 1.95f),
                        new Vector3(1.78f, 0.02f, 1.88f), tileCol, toon, _root.transform);
                }
            }

            // 2. Walls (North CCTV wall, West Evidence wall, East Locker wall, South low cutaway wall + PATROL door)
            Color wallMain = new Color(0.36f, 0.40f, 0.46f);
            Color wainscot = new Color(0.22f, 0.26f, 0.33f);
            // North wall
            CreateBox("WallNorth", new Vector3(0f, RoomHeight * 0.5f, RoomHalfD + 0.15f),
                new Vector3(RoomHalfW * 2f + 0.6f, RoomHeight, 0.30f), wallMain, toon, _root.transform);
            CreateBox("WainscotNorth", new Vector3(0f, 0.65f, RoomHalfD - 0.02f),
                new Vector3(RoomHalfW * 2f, 1.30f, 0.08f), wainscot, toon, _root.transform);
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
            // Low South curb rail (keeps camera view open into the room!)
            CreateBox("SouthCurbLeft", new Vector3(-3.3f, 0.35f, -RoomHalfD - 0.12f),
                new Vector3(6.6f, 0.70f, 0.24f), wainscot, toon, _root.transform);
            CreateBox("SouthCurbRight", new Vector3(5.3f, 0.35f, -RoomHalfD - 0.12f),
                new Vector3(2.8f, 0.70f, 0.24f), wainscot, toon, _root.transform);

            // Overhead fluorescent light fixture bar (North ceiling edge, out of camera sightline)
            CreateBox("CeilingLightBar", new Vector3(0f, RoomHeight - 0.12f, 1.6f),
                new Vector3(6.2f, 0.12f, 0.45f), new Color(0.96f, 0.99f, 1.00f), toon, _root.transform, 1.35f);

            // Warm interior office lights (main fluorescent + cool CCTV monitor bounce + red PATROL beacon)
            AddPointLight("OfficeOverheadLight", new Vector3(0f, 4.1f, 0.5f), new Color(0.95f, 0.97f, 1.00f), 2.1f, 20f);
            AddPointLight("CctvMonitorGlow", new Vector3(0f, 2.6f, 3.6f), new Color(0.36f, 0.92f, 0.64f), 1.35f, 11f);
            AddPointLight("PatrolExitGlow", new Vector3(2.3f, 3.2f, -4.4f), new Color(1.00f, 0.30f, 0.24f), 1.15f, 9f);

            // 3. Wall of 6 Glowing Animated CCTV Monitors (North wall)
            BuildCctvMonitorWall(toon);

            // 4. Security Desk with Coffee Mug, Pink Donut Box, Radio & CRT Codex Terminal
            BuildSecurityDesk(toon);

            // 5. Corkboard Evidence Board with Red String & Shift Checklist Clipboard (West wall)
            BuildEvidenceBoardAndChecklist(toon);

            // 6. Miniature Storefront Rentals Diorama Table (Southwest)
            BuildStorefrontDioramaTable(toon);

            // 7. Character Lockers Bank (East wall) + Cosmetic Segway Charging Dock (NE corner)
            BuildCharacterLockersAndSegwayDock(toon);

            // 8. Big PATROL Security Door (South-East)
            BuildPatrolDoor(toon);

            // 9. Interactive floor highlight rings at each of the 4 stations
            BuildStationFloorRing(LobbyStationKind.Lockers, LockersPos, 1.35f, toon);
            BuildStationFloorRing(LobbyStationKind.Upgrades, DioramaPos + new Vector3(0f, 0f, 1.55f), 1.15f, toon);
            BuildStationFloorRing(LobbyStationKind.Codex, CodexPos, 1.30f, toon);
            BuildStationFloorRing(LobbyStationKind.PatrolDoor, PatrolDoorPos + new Vector3(0f, 0f, 0.55f), 1.35f, toon);

            // 10. Walkable Player Survivor Avatar Root
            _avatarRoot = new GameObject("LobbyPlayerAvatar").transform;
            _avatarRoot.SetParent(_root.transform, false);
            _avatarRoot.localPosition = _playerLocalPos;
        }

        private void BuildCctvMonitorWall(Shader toon)
        {
            var wallRoot = new GameObject("CctvMonitorBank").transform;
            wallRoot.SetParent(_root.transform, false);
            wallRoot.localPosition = new Vector3(0f, 2.38f, RoomHalfD - 0.36f);

            // Heavy steel monitor rack backing
            CreateBox("CctvRackFrame", new Vector3(0f, 0f, 0.16f), new Vector3(5.6f, 2.55f, 0.26f),
                new Color(0.14f, 0.16f, 0.20f), toon, wallRoot);

            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture") ?? Shader.Find("Standard");

            for (int i = 0; i < CctvCount; i++)
            {
                int col = i % 3;
                int row = i / 3;
                float mx = (col - 1) * 1.72f;
                float my = (row == 0 ? 0.58f : -0.58f);

                // Chunky CRT casing
                CreateBox($"CctvCase_{i}", new Vector3(mx, my, 0.04f), new Vector3(1.52f, 1.04f, 0.42f),
                    new Color(0.20f, 0.22f, 0.27f), toon, wallRoot);
                // Recording LED
                CreateBox($"CctvLed_{i}", new Vector3(mx + 0.62f, my - 0.42f, -0.18f), new Vector3(0.08f, 0.06f, 0.04f),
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
                screen.transform.localPosition = new Vector3(mx, my + 0.02f, -0.185f);
                screen.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                screen.transform.localScale = new Vector3(1.32f, 0.82f, 1f);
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
            desk.localPosition = new Vector3(0f, 0f, 3.45f);

            Color deskWood = new Color(0.46f, 0.32f, 0.21f);
            Color deskSteel = new Color(0.24f, 0.27f, 0.32f);
            CreateBox("DeskTop", new Vector3(0f, 0.96f, 0f), new Vector3(5.1f, 0.14f, 1.55f), deskWood, toon, desk);
            CreateBox("DeskPedestalL", new Vector3(-2.05f, 0.45f, 0f), new Vector3(0.85f, 0.90f, 1.35f), deskSteel, toon, desk);
            CreateBox("DeskPedestalR", new Vector3(2.05f, 0.45f, 0f), new Vector3(0.85f, 0.90f, 1.35f), deskSteel, toon, desk);
            CreateBox("DeskModesty", new Vector3(0f, 0.48f, -0.58f), new Vector3(3.4f, 0.80f, 0.12f), deskSteel, toon, desk);

            // Security swivel chair tucked behind desk
            CreatePrim(PrimitiveType.Cylinder, "ChairBase", new Vector3(0f, 0.18f, -1.15f), new Vector3(0.65f, 0.18f, 0.65f), new Color(0.16f, 0.17f, 0.20f), toon, desk);
            CreateBox("ChairSeat", new Vector3(0f, 0.54f, -1.15f), new Vector3(0.74f, 0.14f, 0.72f), new Color(0.20f, 0.26f, 0.42f), toon, desk);
            CreateBox("ChairBack", new Vector3(0f, 1.02f, -1.46f), new Vector3(0.70f, 0.88f, 0.14f), new Color(0.20f, 0.26f, 0.42f), toon, desk);

            // Coffee mug
            CreatePrim(PrimitiveType.Cylinder, "CoffeeMug", new Vector3(0.95f, 1.15f, -0.20f), new Vector3(0.20f, 0.13f, 0.20f), new Color(0.96f, 0.92f, 0.84f), toon, desk);
            CreatePrim(PrimitiveType.Cylinder, "CoffeeFill", new Vector3(0.95f, 1.24f, -0.20f), new Vector3(0.16f, 0.03f, 0.16f), new Color(0.24f, 0.14f, 0.08f), toon, desk);

            // Pink open donut box with frosted cartoon donuts!
            CreateBox("DonutBoxBase", new Vector3(1.65f, 1.10f, 0.05f), new Vector3(0.68f, 0.14f, 0.56f), new Color(0.98f, 0.64f, 0.76f), toon, desk);
            var lid = CreateBox("DonutBoxLid", new Vector3(1.65f, 1.36f, 0.33f), new Vector3(0.68f, 0.48f, 0.05f), new Color(0.98f, 0.70f, 0.80f), toon, desk);
            lid.transform.localRotation = Quaternion.Euler(-22f, 0f, 0f);
            Color[] frosting = { new Color(1.00f, 0.40f, 0.72f), new Color(0.45f, 0.24f, 0.12f), new Color(1.00f, 0.84f, 0.22f), new Color(0.32f, 0.88f, 1.00f) };
            for (int d = 0; d < 4; d++)
            {
                float dx = 1.49f + (d % 2) * 0.30f;
                float dz = -0.06f + (d / 2) * 0.22f;
                CreatePrim(PrimitiveType.Cylinder, $"Donut_{d}", new Vector3(dx, 1.19f, dz), new Vector3(0.20f, 0.05f, 0.20f), frosting[d], toon, desk);
            }

            // Chunky CRT Codex Terminal on left side of desk
            CreateBox("CrtTerminalBody", new Vector3(-1.65f, 1.34f, 0.10f), new Vector3(0.86f, 0.64f, 0.72f), new Color(0.76f, 0.74f, 0.66f), toon, desk);
            CreateBox("CrtTerminalScreen", new Vector3(-1.65f, 1.38f, -0.27f), new Vector3(0.66f, 0.44f, 0.04f), new Color(0.18f, 0.92f, 0.48f), toon, desk, 1.35f);
            CreateBox("CrtKeyboard", new Vector3(-1.65f, 1.06f, -0.45f), new Vector3(0.82f, 0.08f, 0.30f), new Color(0.82f, 0.80f, 0.72f), toon, desk);
        }

        private void BuildEvidenceBoardAndChecklist(Shader toon)
        {
            var boardRoot = new GameObject("EvidenceBoardStation").transform;
            boardRoot.SetParent(_root.transform, false);
            boardRoot.localPosition = new Vector3(-RoomHalfW + 0.12f, 2.05f, 1.35f);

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
            for (int i = 0; i < db.ShiftChallenges.Count; i++)
            {
                var ch = db.ShiftChallenges[i];
                bool done = meta.IsChallengeCompleted(ch.id);
                float cy = 0.26f - i * 0.20f;
                CreateBox($"CheckBox_{i}", new Vector3(0.07f, cy, -0.22f), new Vector3(0.03f, 0.10f, 0.10f),
                    done ? new Color(0.28f, 0.92f, 0.36f) : new Color(0.22f, 0.22f, 0.28f), toon, _checklistRoot, done ? 1.1f : 0f);
                CreateBox($"CheckLine_{i}", new Vector3(0.07f, cy, 0.08f), new Vector3(0.025f, 0.06f, 0.40f),
                    done ? new Color(0.24f, 0.72f, 0.30f) : new Color(0.42f, 0.42f, 0.48f), toon, _checklistRoot);
            }
        }

        private void BuildStorefrontDioramaTable(Shader toon)
        {
            var tableRoot = new GameObject("StorefrontDioramaTable").transform;
            tableRoot.SetParent(_root.transform, false);
            tableRoot.localPosition = DioramaPos;

            // Architectural blueprint / miniature mall display table
            CreateBox("TableTop", new Vector3(0f, 0.86f, 0f), new Vector3(2.75f, 0.14f, 2.05f), new Color(0.22f, 0.26f, 0.34f), toon, tableRoot);
            CreateBox("TableRim", new Vector3(0f, 0.93f, 0f), new Vector3(2.82f, 0.05f, 2.12f), new Color(0.96f, 0.78f, 0.22f), toon, tableRoot, 0.35f);
            CreateBox("MiniMallFloor", new Vector3(0f, 0.95f, 0f), new Vector3(2.55f, 0.03f, 1.85f), new Color(0.84f, 0.86f, 0.90f), toon, tableRoot);
            CreateBox("MiniFountain", new Vector3(0f, 1.02f, 0f), new Vector3(0.36f, 0.12f, 0.36f), new Color(0.22f, 0.84f, 1.00f), toon, tableRoot, 0.75f);

            // 4 sturdy table legs
            CreateBox("LegFL", new Vector3(-1.20f, 0.42f, -0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);
            CreateBox("LegFR", new Vector3(1.20f, 0.42f, -0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);
            CreateBox("LegBL", new Vector3(-1.20f, 0.42f, 0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);
            CreateBox("LegBR", new Vector3(1.20f, 0.42f, 0.86f), new Vector3(0.14f, 0.84f, 0.14f), new Color(0.18f, 0.20f, 0.24f), toon, tableRoot);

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
            Vector3[] slots =
            {
                new Vector3(-0.82f, 0.97f, 0.56f),
                new Vector3(0.00f,  0.97f, 0.56f),
                new Vector3(0.82f,  0.97f, 0.56f),
                new Vector3(-0.82f, 0.97f, -0.56f),
                new Vector3(0.00f,  0.97f, -0.56f),
                new Vector3(0.82f,  0.97f, -0.56f)
            };

            int count = Mathf.Min(slots.Length, db.Storefronts.Count);
            for (int i = 0; i < count; i++)
            {
                var sf = db.Storefronts[i];
                int lv = meta.GetStorefrontLevel(sf.id);
                bool northRow = i < 3;
                float faceSign = northRow ? -1f : 1f;

                var shop = new GameObject($"MiniShop_{sf.key}_Lv{lv}").transform;
                shop.SetParent(_dioramaShopsRoot, false);
                shop.localPosition = slots[i];

                float h = 0.34f + lv * 0.055f;
                Color bodyCol = lv == 0
                    ? new Color(0.28f, 0.28f, 0.32f)
                    : (lv >= 4 ? new Color(0.95f, 0.93f, 0.86f) : Color.Lerp(new Color(0.76f, 0.78f, 0.82f), sf.accentColor, 0.22f));

                // Core miniature storefront block
                CreateBox("Body", new Vector3(0f, h * 0.5f, 0f), new Vector3(0.64f, h, 0.44f), bodyCol, toon, shop);

                if (lv == 0)
                {
                    // Lv.0: Crossed wooden boarded-up planks
                    var p1 = CreateBox("Board1", new Vector3(0f, h * 0.45f, faceSign * 0.23f), new Vector3(0.56f, 0.06f, 0.03f), new Color(0.56f, 0.38f, 0.20f), toon, shop);
                    p1.transform.localRotation = Quaternion.Euler(0f, 0f, 16f);
                    var p2 = CreateBox("Board2", new Vector3(0f, h * 0.45f, faceSign * 0.235f), new Vector3(0.56f, 0.06f, 0.03f), new Color(0.50f, 0.33f, 0.16f), toon, shop);
                    p2.transform.localRotation = Quaternion.Euler(0f, 0f, -16f);
                }
                else
                {
                    // Lv.1+: Open clean illuminated display window
                    CreateBox("WindowGlow", new Vector3(0f, h * 0.42f, faceSign * 0.225f), new Vector3(0.48f, h * 0.48f, 0.03f),
                        Color.Lerp(new Color(1.00f, 0.94f, 0.72f), sf.accentColor, lv >= 3 ? 0.35f : 0.10f), toon, shop, 0.65f + lv * 0.18f);
                }

                if (lv >= 2)
                {
                    // Lv.2+: Glowing neon storefront sign + awning
                    CreateBox("NeonSign", new Vector3(0f, h + 0.06f, faceSign * 0.18f), new Vector3(0.58f, 0.10f, 0.07f),
                        sf.accentColor, toon, shop, 1.45f);
                    CreateBox("Awning", new Vector3(0f, h * 0.76f, faceSign * 0.27f), new Vector3(0.62f, 0.05f, 0.14f),
                        sf.accentColor, toon, shop, 0.25f);
                }

                if (lv >= 4)
                {
                    // Lv.4+: Deluxe marble & gold corner pillars
                    Color gold = new Color(1.00f, 0.82f, 0.20f);
                    CreateBox("GoldPillarL", new Vector3(-0.30f, h * 0.5f, faceSign * 0.22f), new Vector3(0.06f, h, 0.06f), gold, toon, shop, 0.8f);
                    CreateBox("GoldPillarR", new Vector3(0.30f, h * 0.5f, faceSign * 0.22f), new Vector3(0.06f, h, 0.06f), gold, toon, shop, 0.8f);
                    CreateBox("GoldCrownTrim", new Vector3(0f, h + 0.13f, 0f), new Vector3(0.66f, 0.04f, 0.46f), gold, toon, shop, 0.9f);
                }

                if (lv >= 5)
                {
                    // Lv.5 Flagship: spinning golden rooftop mascot emblem!
                    var spinner = new GameObject("FlagshipMascotSpinner").transform;
                    spinner.SetParent(shop, false);
                    spinner.localPosition = new Vector3(0f, h + 0.26f, 0f);
                    CreatePrim(PrimitiveType.Sphere, "MascotCore", Vector3.zero, new Vector3(0.18f, 0.18f, 0.18f), new Color(1.00f, 0.86f, 0.22f), toon, spinner, 1.6f);
                    CreateBox("MascotRing", Vector3.zero, new Vector3(0.32f, 0.05f, 0.09f), sf.accentColor, toon, spinner, 1.6f);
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
            // 4 tall industrial lockers (1 per survivor!)
            for (int i = 0; i < 4; i++)
            {
                float lz = -1.35f + i * 0.90f;
                CreateBox($"LockerUnit_{i}", new Vector3(0f, 1.35f, lz), new Vector3(0.76f, 2.70f, 0.82f), steel, toon, lockerRoot);
                CreateBox($"LockerVent_{i}", new Vector3(-0.39f, 2.15f, lz), new Vector3(0.03f, 0.22f, 0.46f), steelDark, toon, lockerRoot);
                CreateBox($"LockerHandle_{i}", new Vector3(-0.40f, 1.32f, lz + 0.26f), new Vector3(0.05f, 0.22f, 0.06f), new Color(0.95f, 0.82f, 0.24f), toon, lockerRoot);
            }

            // Open locker door swinging outward on locker #2 for lived-in security room character
            var openDoor = CreateBox("OpenLockerDoor", new Vector3(-0.68f, 1.35f, 0.02f), new Vector3(0.05f, 2.55f, 0.72f), steel, toon, lockerRoot);
            openDoor.transform.localRotation = Quaternion.Euler(0f, 48f, 0f);

            // Overhead glowing "LOCKERS" sign bar
            CreateBox("LockersHeaderGlow", new Vector3(-0.35f, 2.86f, 0f), new Vector3(0.14f, 0.24f, 2.80f),
                new Color(0.22f, 0.88f, 1.00f), toon, lockerRoot, 1.3f);

            // Cosmetic Segway Charging Dock in NE corner (purely cosmetic per META_PROGRESSION.md)
            var dock = new GameObject("CosmeticSegwayDock").transform;
            dock.SetParent(_root.transform, false);
            dock.localPosition = new Vector3(5.20f, 0f, 4.15f);
            CreateBox("DockPad", new Vector3(0f, 0.08f, 0f), new Vector3(1.45f, 0.16f, 1.15f), new Color(0.20f, 0.22f, 0.26f), toon, dock);
            CreateBox("DockPost", new Vector3(0f, 0.70f, 0.42f), new Vector3(0.32f, 1.25f, 0.24f), new Color(0.28f, 0.32f, 0.38f), toon, dock);
            CreateBox("DockLed", new Vector3(0f, 1.12f, 0.28f), new Vector3(0.22f, 0.10f, 0.04f), new Color(0.28f, 0.96f, 0.42f), toon, dock, 1.5f);
        }

        private void BuildPatrolDoor(Shader toon)
        {
            var doorRoot = new GameObject("PatrolExitDoor").transform;
            doorRoot.SetParent(_root.transform, false);
            doorRoot.localPosition = new Vector3(PatrolDoorPos.x, 0f, -RoomHalfD - 0.06f);

            // Heavy steel security door frame + double doors + yellow/black hazard threshold
            CreateBox("DoorFrameL", new Vector3(-1.35f, 1.50f, 0f), new Vector3(0.24f, 3.00f, 0.34f), new Color(0.18f, 0.20f, 0.24f), toon, doorRoot);
            CreateBox("DoorFrameR", new Vector3(1.35f, 1.50f, 0f), new Vector3(0.24f, 3.00f, 0.34f), new Color(0.18f, 0.20f, 0.24f), toon, doorRoot);
            CreateBox("DoorLintel", new Vector3(0f, 3.02f, 0f), new Vector3(2.94f, 0.28f, 0.38f), new Color(0.18f, 0.20f, 0.24f), toon, doorRoot);

            CreateBox("DoorLeafL", new Vector3(-0.60f, 1.44f, -0.02f), new Vector3(1.16f, 2.82f, 0.14f), new Color(0.32f, 0.36f, 0.42f), toon, doorRoot);
            CreateBox("DoorLeafR", new Vector3(0.60f, 1.44f, -0.02f), new Vector3(1.16f, 2.82f, 0.14f), new Color(0.32f, 0.36f, 0.42f), toon, doorRoot);
            CreateBox("PushBarL", new Vector3(-0.60f, 1.18f, 0.09f), new Vector3(0.92f, 0.10f, 0.08f), new Color(0.86f, 0.88f, 0.92f), toon, doorRoot);
            CreateBox("PushBarR", new Vector3(0.60f, 1.18f, 0.09f), new Vector3(0.92f, 0.10f, 0.08f), new Color(0.86f, 0.88f, 0.92f), toon, doorRoot);

            // Glowing red/gold PATROL lightbox above door
            CreateBox("PatrolSignBox", new Vector3(0f, 3.40f, 0.04f), new Vector3(2.10f, 0.48f, 0.26f),
                new Color(1.00f, 0.24f, 0.24f), toon, doorRoot, 1.55f);

            // Hazard stripe threshold mat
            for (int s = -2; s <= 2; s++)
            {
                Color stripe = (s & 1) == 0 ? new Color(1.00f, 0.80f, 0.16f) : new Color(0.12f, 0.12f, 0.16f);
                CreateBox($"Hazard_{s}", new Vector3(s * 0.48f, 0.02f, 0.35f), new Vector3(0.46f, 0.03f, 0.56f), stripe, toon, doorRoot);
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
