using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Vehicles
{
    public struct SegwayDebugState
    {
        public bool Mounted;
        public float Charge;
        public float SpeedMult;
    }

    public class SegwayInstance
    {
        public int Id;
        public Vector3 Position;
        public float Yaw;
        public float Battery;
        public float BatteryMax;
        public bool IsDead;
        public bool IsMounted;
        public float WheelSpinAngle;
        public float BeaconPhase;
        public string ZoneLabel;

        public GameObject Root;
        public Transform BodyTiltPivot;
        public Transform LeftWheelPivot;
        public Transform RightWheelPivot;
        public MeshRenderer BeaconRenderer;
        public MeshRenderer HeadlightRenderer;
        public MeshRenderer[] LedBarRenderers;
        public GameObject ChargeRingRoot;
        public MeshRenderer[] ChargeRingRenderers;

        // Wave K (Spec 036): Officer Paul gleaming alternating red-and-blue Mall Cop handlebar lightbar
        public bool IsOfficerPaulCruiser;
        public GameObject PoliceLightbarRoot;
        public MeshRenderer PoliceRedLampRenderer;
        public MeshRenderer PoliceBlueLampRenderer;

        public float BatteryPercent => BatteryMax > 0f ? Mathf.Clamp((Battery / BatteryMax) * 100f, 0f, 100f) : 0f;
    }

    /// <summary>
    /// Manages Mall Cop Segways as temporary rideable world vehicles (never a weapon/item slot!):
    /// - Mount / dismount at will with [F], park anywhere (nudged clear of walls & store shutters)
    /// - Independent per-Segway battery (drains only while mounted; never recharges; 0% leaves a dead husk)
    /// - 1.85x speed, smooth wider turning & lean tilt, zombie ramming knockback + small damage
    /// - Procedural cartoon Mall Cop PT look built from primitives using LetThemEat/ToonMallURP
    /// - 4-bar handlebar LED gauge, flashing amber beacon, "SECURITY" platform sticker, ground charge ring
    /// </summary>
    public class SegwayManager : MonoBehaviour
    {
        public readonly List<SegwayInstance> Segways = new List<SegwayInstance>();
        public SegwayInstance MountedSegway { get; private set; }
        public SegwayInstance NearestMountableSegway { get; private set; }
        public bool IsMounted => MountedSegway != null;
        public bool ConsumedInteractThisFrame { get; private set; }
        public string InteractPrompt { get; private set; } = "";

        public string FloatingAlertText { get; private set; } = "";
        public float FloatingAlertTimer { get; private set; }
        public Color FloatingAlertColor { get; private set; } = new Color(1.00f, 0.34f, 0.24f);
        public SegwayConfig Config { get; private set; } = new SegwayConfig();

        private MallGenerator _mall;
        private PlayerController _player;
        private HordeManager _horde;
        private Transform _segwaysRoot;
        private int _nextId = 1;
        private float _lowBatBeepTimer;
        private static Texture2D _securityStickerTex;

        public void Initialize(MallGenerator mall, PlayerController player, HordeManager horde, GameDatabase db)
        {
            _mall = mall;
            _player = player;
            _horde = horde;
            Config = (db != null && db.Segway != null) ? db.Segway : new SegwayConfig();

            if (MountedSegway != null && _player != null)
            {
                _player.SetSegwayMounted(false);
            }
            MountedSegway = null;
            NearestMountableSegway = null;
            ConsumedInteractThisFrame = false;
            InteractPrompt = "";
            FloatingAlertText = "";
            FloatingAlertTimer = 0f;
            _lowBatBeepTimer = 0f;
            _nextId = 1;

            Segways.Clear();
            if (_segwaysRoot != null) Destroy(_segwaysRoot.gameObject);
            _segwaysRoot = new GameObject("MallCopSegways").transform;
            _segwaysRoot.SetParent(transform, false);

            AudioSynth.Instance?.StopSegwayHum();

            if (_mall != null && _mall.SegwaySpawnPoints != null)
            {
                for (int i = 0; i < _mall.SegwaySpawnPoints.Count; i++)
                {
                    var sp = _mall.SegwaySpawnPoints[i];
                    float charge = Mathf.Round(UnityEngine.Random.Range(Config.spawnBatteryMin, Config.spawnBatteryMax));
                    SpawnSegway(sp.Position, sp.Yaw, charge, sp.ZoneLabel);
                }
            }
        }

        public SegwayInstance SpawnSegway(Vector3 pos, float yaw, float initialBattery, string zoneLabel = "Mall Patrol")
        {
            if (_segwaysRoot == null)
            {
                _segwaysRoot = new GameObject("MallCopSegways").transform;
                _segwaysRoot.SetParent(transform, false);
            }

            Vector3 safePos = pos;
            if (_mall != null)
            {
                Vector2 resolved = _mall.ResolvePlayerWallsXZ(pos.x, pos.z, 0.72f, pos.y);
                float floorY = _mall.SampleFloorHeight(resolved.x, resolved.y, out _, pos.y);
                safePos = new Vector3(resolved.x, floorY, resolved.y);
            }

            float batMax = Mathf.Max(1f, Config.batteryMax);
            float clampedBat = Mathf.Clamp(initialBattery, 0f, batMax);
            bool dead = clampedBat <= 0.01f;

            var seg = new SegwayInstance
            {
                Id = _nextId++,
                Position = safePos,
                Yaw = yaw,
                Battery = dead ? 0f : clampedBat,
                BatteryMax = batMax,
                IsDead = dead,
                IsMounted = false,
                WheelSpinAngle = 0f,
                BeaconPhase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                ZoneLabel = zoneLabel
            };

            BuildSegwayVisual(seg);
            UpdateSegwayVisualState(seg, Time.time, playerDistSq: 999f, sameFloor: false);
            Segways.Add(seg);
            return seg;
        }

        public SegwayInstance SpawnFreshSegwayNear(Vector3 chestPos)
        {
            Vector3 spawnPos = chestPos;
            if (_mall != null)
            {
                Vector3 candidate = chestPos + new Vector3(1.65f, 0f, 0.45f);
                float[] angles = { 0f, 45f, 90f, 135f, 180f, 225f, 270f, 315f };
                bool found = false;
                for (int i = 0; i < angles.Length; i++)
                {
                    float rad = angles[i] * Mathf.Deg2Rad;
                    Vector3 test = new Vector3(chestPos.x + Mathf.Cos(rad) * 1.75f, chestPos.y, chestPos.z + Mathf.Sin(rad) * 1.75f);
                    Vector2 res = _mall.ResolvePlayerWallsXZ(test.x, test.z, 0.78f, chestPos.y);
                    float fy = _mall.SampleFloorHeight(res.x, res.y, out _, chestPos.y);
                    Vector3 res3 = new Vector3(res.x, fy, res.y);
                    if (Mathf.Abs(fy - chestPos.y) < 0.8f && !_mall.IsPointInFoodCourt(res3, 0.6f))
                    {
                        candidate = res3;
                        found = true;
                        break;
                    }
                }
                if (!found)
                {
                    Vector2 res = _mall.ResolvePlayerWallsXZ(chestPos.x, chestPos.z, 0.78f, chestPos.y);
                    float fy = _mall.SampleFloorHeight(res.x, res.y, out _, chestPos.y);
                    candidate = new Vector3(res.x, fy, res.y);
                }
                if (_mall.IsPointInFoodCourt(candidate, 0.5f)) return null;
                spawnPos = candidate;
            }

            float yaw = UnityEngine.Random.Range(0f, 360f);
            var seg = SpawnSegway(spawnPos, yaw, Config.batteryMax, "Chest Bonus Segway");
            ShowFloatingAlert("FRESH MALL COP SEGWAY SPAWNED!", new Color(0.28f, 0.94f, 1.00f), 2.8f);
            return seg;
        }

        public void HandleInteractInput()
        {
            ConsumedInteractThisFrame = false;
            if (_player == null) return;

            RefreshNearestMountable();

            if (ControlInput.InteractDown)
            {
                if (MountedSegway != null)
                {
                    Dismount(autoDead: false);
                    ConsumedInteractThisFrame = true;
                }
                else if (NearestMountableSegway != null)
                {
                    Mount(NearestMountableSegway);
                    ConsumedInteractThisFrame = true;
                }
            }
        }

        public void TickPostPlayer(float dt)
        {
            if (_player == null) return;

            if (FloatingAlertTimer > 0f)
                FloatingAlertTimer = Mathf.Max(0f, FloatingAlertTimer - dt);

            Vector3 pPos = _player.transform.position;
            float now = Time.time;

            if (MountedSegway != null)
            {
                var seg = MountedSegway;
                Vector3 flatVel = new Vector3(_player.Velocity.x, 0f, _player.Velocity.z);
                float horizSpeed = flatVel.magnitude;
                bool isMoving = horizSpeed > Config.movingSpeedThreshold;

                // Drain battery ONLY while mounted (moving vs idle mounted drain)
                float drainRate = isMoving ? Config.drainPerSecMoving : Config.drainPerSecIdle;
                seg.Battery = Mathf.Max(0f, seg.Battery - drainRate * dt);

                // Track player transform, spin wheels, apply lean tilt
                seg.Position = pPos;
                seg.Yaw = _player.SegwayTravelYaw;
                seg.WheelSpinAngle = (seg.WheelSpinAngle + (horizSpeed * dt / 0.28f) * Mathf.Rad2Deg) % 360f;

                if (seg.Root != null)
                {
                    seg.Root.transform.position = seg.Position;
                    seg.Root.transform.rotation = Quaternion.Euler(0f, seg.Yaw, 0f);
                }
                if (seg.BodyTiltPivot != null)
                {
                    seg.BodyTiltPivot.localRotation = Quaternion.Euler(_player.SegwayLeanPitch, 0f, _player.SegwayLeanRoll);
                }
                if (seg.LeftWheelPivot != null)
                    seg.LeftWheelPivot.localRotation = Quaternion.Euler(seg.WheelSpinAngle, 0f, 0f);
                if (seg.RightWheelPivot != null)
                    seg.RightWheelPivot.localRotation = Quaternion.Euler(seg.WheelSpinAngle, 0f, 0f);

                // Electric motor rolling hum (pitch rises with speed)
                float maxSpeed = Mathf.Max(1f, (_player.Stats != null ? _player.Stats.EffectiveMoveSpeed : 10f) * Config.speedMultiplier);
                AudioSynth.Instance?.UpdateSegwayHum(true, horizSpeed / maxSpeed, dt);

                // Low battery warning beeps (< 15%)
                if (seg.Battery > 0f && seg.BatteryPercent < Config.lowBatteryThreshold)
                {
                    _lowBatBeepTimer -= dt;
                    if (_lowBatBeepTimer <= 0f)
                    {
                        _lowBatBeepTimer = Config.lowBatteryBeepInterval;
                        AudioSynth.Instance?.PlaySegwayLowBattery();
                    }
                }
                else
                {
                    _lowBatBeepTimer = 0f;
                }

                // Segway ramming launches destructible mall props (cones, standees, tables, chairs, ferns, glass cases & sparking vending machines)!
                if (_mall != null && _mall.PhysicsProps.Count > 0 && horizSpeed > 0.8f)
                {
                    int propHits = _mall.ApplyPhysicsPropPushFromMover(
                        seg.Position,
                        flatVel,
                        Mathf.Max(1.05f, Config.rammingRadius),
                        1.95f,
                        1.65f,
                        playAudio: true);
                    if (propHits > 0 && horizSpeed >= Config.rammingMinSpeed * 0.70f)
                    {
                        _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.11f);
                    }
                }

                // Segway ramming smashes player-breakable Storefront Glass Display Windows (Spec 022)!
                if (_mall != null && horizSpeed >= Config.rammingMinSpeed * 0.72f)
                {
                    Vector3 segDir = flatVel / Mathf.Max(0.001f, horizSpeed);
                    float glassDmg = (_player.Stats != null && _player.Stats.Character != null && _player.Stats.Character.id == CharacterId.BoomerBob)
                        ? 82.5f : 55f;
                    int glassSmashed = _mall.DamageStorefrontWindowsInRadius(
                        seg.Position + segDir * 0.65f,
                        Mathf.Max(1.05f, Config.rammingRadius),
                        glassDmg,
                        flatVel);
                    if (glassSmashed > 0)
                    {
                        _player.ScreenShake = Mathf.Min(0.55f, _player.ScreenShake + 0.18f);
                    }
                }

                // Zombie ramming at speed (extra juicy punch at 2.0x straight-line top speed!)
                if (horizSpeed >= Config.rammingMinSpeed && _horde != null)
                {
                    float speedBoost = Mathf.Lerp(1.0f, 1.48f, Mathf.Clamp01((horizSpeed - Config.rammingMinSpeed) / Mathf.Max(2f, maxSpeed - Config.rammingMinSpeed)));
                    Vector3 moveDir = flatVel / Mathf.Max(0.001f, horizSpeed);
                    int ramHits = _horde.ApplySegwayRam(
                        seg.Position,
                        moveDir,
                        horizSpeed,
                        Config.rammingRadius,
                        Config.rammingDamage * speedBoost,
                        Config.rammingKnockback * speedBoost,
                        Config.rammingPerZombieCooldown);
                    if (ramHits > 0)
                    {
                        AudioSynth.Instance?.PlaySegwayRam();
                        _player.ScreenShake = Mathf.Min(0.50f, _player.ScreenShake + 0.14f * speedBoost);
                    }
                }

                // Battery depleted -> auto-dismount with sad beep-beep / wah-wah & "BATTERY DEAD"
                if (seg.Battery <= 0.001f)
                {
                    seg.Battery = 0f;
                    seg.IsDead = true;
                    Dismount(autoDead: true);
                }
            }
            else
            {
                AudioSynth.Instance?.UpdateSegwayHum(false, 0f, dt);
            }

            // Update visuals for every Segway in the mall (beacons, LEDs, nearby ground charge rings)
            for (int i = 0; i < Segways.Count; i++)
            {
                var seg = Segways[i];
                float dx = seg.Position.x - pPos.x;
                float dz = seg.Position.z - pPos.z;
                float dSq = dx * dx + dz * dz;
                bool sameFloor = Mathf.Abs(seg.Position.y - pPos.y) < 2.0f;
                UpdateSegwayVisualState(seg, now, dSq, sameFloor);
            }

            // Refresh prompt text for HUD
            RefreshNearestMountable();
            if (MountedSegway != null)
            {
                InteractPrompt = $"{ControlInput.GetActionGlyph("interact")} Park Segway";
            }
            else if (NearestMountableSegway != null)
            {
                InteractPrompt = $"{ControlInput.GetActionGlyph("interact")} Ride Segway ({Mathf.RoundToInt(NearestMountableSegway.BatteryPercent)}%)";
            }
            else
            {
                InteractPrompt = "";
            }
        }

        public void ConfigureOfficerPaulLightbar(SegwayInstance seg, bool enabled)
        {
            if (seg == null) return;
            seg.IsOfficerPaulCruiser = enabled;
            if (seg.PoliceLightbarRoot != null)
            {
                seg.PoliceLightbarRoot.SetActive(enabled);
            }
            if (seg.BeaconRenderer != null)
            {
                seg.BeaconRenderer.gameObject.SetActive(!enabled);
            }
        }

        public bool Mount(SegwayInstance seg)
        {
            if (seg == null || _player == null) return false;
            if (seg.IsDead || seg.Battery <= 0.01f) return false;
            if (MountedSegway != null) Dismount(autoDead: false);

            MountedSegway = seg;
            seg.IsMounted = true;
            _lowBatBeepTimer = 0f;

            // Wave K (Spec 036): Officer Paul rocks the gleaming red-and-blue Mall Cop handlebar lightbar!
            if (_player.Stats != null && _player.Stats.Character != null && _player.Stats.Character.id == CharacterId.OfficerPaul)
            {
                ConfigureOfficerPaulLightbar(seg, true);
            }

            // Snap player neatly onto the Segway platform with full Spec 024 momentum & wide-arc config
            _player.transform.position = new Vector3(seg.Position.x, seg.Position.y, seg.Position.z);
            _player.SetSegwayMounted(
                true,
                Config.speedMultiplier,
                Config.accel,
                Config.platformHeightOffset,
                Config.leanMaxPitchDeg,
                Config.leanMaxRollDeg,
                seg.Yaw,
                Config);

            AudioSynth.Instance?.PlaySegwayMount();
            return true;
        }

        public bool Dismount(bool autoDead)
        {
            if (MountedSegway == null || _player == null) return false;

            var seg = MountedSegway;
            MountedSegway = null;
            seg.IsMounted = false;

            Vector3 pPos = _player.transform.position;
            float facingYaw = _player.AimDirection.sqrMagnitude > 0.01f
                ? Mathf.Atan2(_player.AimDirection.x, _player.AimDirection.z) * Mathf.Rad2Deg
                : _player.SegwayTravelYaw;

            Vector3 parkPos = FindSafeParkPosition(pPos);
            seg.Position = parkPos;
            seg.Yaw = facingYaw;

            if (seg.Root != null)
            {
                seg.Root.transform.position = parkPos;
                seg.Root.transform.rotation = Quaternion.Euler(0f, facingYaw, 0f);
            }
            if (seg.BodyTiltPivot != null)
            {
                seg.BodyTiltPivot.localRotation = Quaternion.identity;
            }

            // Step player slightly behind/beside the parked Segway so they never clip inside a wall or shutter
            Vector3 playerStepPos = FindSafePlayerDismountPosition(parkPos, facingYaw);
            _player.transform.position = playerStepPos;
            _player.Velocity = new Vector3(_player.Velocity.x * 0.25f, 0f, _player.Velocity.z * 0.25f);
            _player.SetSegwayMounted(false);

            if (autoDead)
            {
                AudioSynth.Instance?.PlaySegwayDead();
                ShowFloatingAlert("BATTERY DEAD!", new Color(1.00f, 0.28f, 0.24f), 2.6f);
            }
            else
            {
                AudioSynth.Instance?.PlaySegwayDismount();
                AudioSynth.Instance?.UpdateSegwayHum(false, 0f, 1f);
            }

            return true;
        }

        public void ShowFloatingAlert(string msg, Color color, float duration = 2.4f)
        {
            FloatingAlertText = msg;
            FloatingAlertColor = color;
            FloatingAlertTimer = duration;
        }

        // --- Debug / Parity Helpers (matching Web __LTE_DEBUG__ Segway API) ---

        public SegwayInstance DebugSpawnSegway(float x, float z, float charge = 100f, float y = 0f)
        {
            float yaw = _player != null ? _player.SegwayTravelYaw : 0f;
            return SpawnSegway(new Vector3(x, y, z), yaw, charge, "Debug Segway");
        }

        public IReadOnlyList<SegwayInstance> DebugGetSegways()
        {
            return Segways;
        }

        public bool DebugMountNearestSegway()
        {
            if (_player == null || Segways.Count == 0) return false;
            Vector3 pPos = _player.transform.position;
            SegwayInstance best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < Segways.Count; i++)
            {
                var s = Segways[i];
                if (s.IsDead || s.Battery <= 0.01f || s.IsMounted) continue;
                float dx = s.Position.x - pPos.x;
                float dz = s.Position.z - pPos.z;
                float dy = s.Position.y - pPos.y;
                float dSq = dx * dx + dz * dz + dy * dy * 4f;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = s;
                }
            }
            return best != null && Mount(best);
        }

        public bool DebugDismountSegway()
        {
            return Dismount(autoDead: false);
        }

        public SegwayDebugState DebugGetSegwayState()
        {
            return new SegwayDebugState
            {
                Mounted = MountedSegway != null,
                Charge = MountedSegway != null ? MountedSegway.BatteryPercent : 0f,
                SpeedMult = MountedSegway != null ? Config.speedMultiplier : 1f
            };
        }

        private void RefreshNearestMountable()
        {
            NearestMountableSegway = null;
            if (_player == null || MountedSegway != null) return;

            Vector3 pPos = _player.transform.position;
            float bestDistSq = Config.mountRange * Config.mountRange;
            for (int i = 0; i < Segways.Count; i++)
            {
                var s = Segways[i];
                if (s.IsDead || s.Battery <= 0.01f || s.IsMounted) continue;
                if (Mathf.Abs(s.Position.y - pPos.y) > 1.85f) continue;

                float dx = s.Position.x - pPos.x;
                float dz = s.Position.z - pPos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    NearestMountableSegway = s;
                }
            }
        }

        private Vector3 FindSafeParkPosition(Vector3 desired)
        {
            if (_mall == null) return desired;

            Vector2 direct = _mall.ResolvePlayerWallsXZ(desired.x, desired.z, 0.75f, desired.y);
            float directY = _mall.SampleFloorHeight(direct.x, direct.y, out _, desired.y);
            if (Mathf.Abs(directY - desired.y) < 1.1f && _mall.IsInsidePlayableMall(direct.x, direct.y, 0.35f, _mall.ControlRoomAccessOpen))
                return new Vector3(direct.x, directY, direct.y);

            float[] radii = { 0.8f, 1.4f, 2.0f };
            for (int r = 0; r < radii.Length; r++)
            {
                for (int k = 0; k < 8; k++)
                {
                    float ang = k * 45f * Mathf.Deg2Rad;
                    float tx = desired.x + Mathf.Cos(ang) * radii[r];
                    float tz = desired.z + Mathf.Sin(ang) * radii[r];
                    Vector2 res = _mall.ResolvePlayerWallsXZ(tx, tz, 0.75f, desired.y);
                    float fy = _mall.SampleFloorHeight(res.x, res.y, out _, desired.y);
                    if (Mathf.Abs(fy - desired.y) < 1.0f && _mall.IsInsidePlayableMall(res.x, res.y, 0.35f, _mall.ControlRoomAccessOpen))
                        return new Vector3(res.x, fy, res.y);
                }
            }

            Vector2 clamped = _mall.ClampPlayerToWalkableInterior(direct.x, direct.y, 0.75f, desired.y);
            return new Vector3(clamped.x, desired.y, clamped.y);
        }

        private Vector3 FindSafePlayerDismountPosition(Vector3 parkPos, float facingYaw)
        {
            if (_mall == null) return parkPos;

            Vector3 backDir = Quaternion.Euler(0f, facingYaw, 0f) * Vector3.back;
            Vector3 rightDir = Quaternion.Euler(0f, facingYaw, 0f) * Vector3.right;
            Vector3[] offsets =
            {
                backDir * 0.85f,
                rightDir * 0.85f,
                -rightDir * 0.85f,
                -backDir * 0.85f,
                Vector3.zero
            };

            Vector2 parkXZ = new Vector2(parkPos.x, parkPos.z);
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 cand = parkPos + offsets[i];
                Vector2 res = _mall.ResolvePlayerWallsXZ(cand.x, cand.z, 0.58f, parkPos.y, parkXZ);
                float fy = _mall.SampleFloorHeight(res.x, res.y, out _, parkPos.y);
                if (Mathf.Abs(fy - parkPos.y) < 0.9f && _mall.IsInsidePlayableMall(res.x, res.y, 0.35f, _mall.ControlRoomAccessOpen))
                    return new Vector3(res.x, fy, res.y);
            }

            Vector2 safeFallback = _mall.ClampPlayerToWalkableInterior(parkPos.x, parkPos.z, 0.58f, parkPos.y, parkXZ);
            return new Vector3(safeFallback.x, parkPos.y, safeFallback.y);
        }

        // --- Procedural Mall Cop Segway PT Visual Construction (ToonMallURP + Primitives) ---

        private static Shader ResolveToonShader()
        {
            return Shader.Find("LetThemEat/ToonMallURP")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
        }

        private static Shader ResolveStickerShader()
        {
            return Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Unlit/Texture")
                ?? Shader.Find("Universal Render Pipeline/Lit")
                ?? Shader.Find("Standard");
        }

        private static Material CreateToonMaterial(Shader shader, Color color, float emissiveStrength = 0f)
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
                    mat.SetColor("_EmissionColor", color * (1.25f * emissiveStrength));
                }
            }
            return mat;
        }

        private static void ApplyColorAndEmission(MeshRenderer mr, Color color, float emissiveStrength)
        {
            if (mr == null || mr.sharedMaterial == null) return;
            var mat = mr.sharedMaterial;
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissiveStrength);
            if (mat.HasProperty("_EmissionColor"))
            {
                if (emissiveStrength > 0.01f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * (1.25f * emissiveStrength));
                }
                else
                {
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        private void BuildSegwayVisual(SegwayInstance seg)
        {
            var toonShader = ResolveToonShader();

            var root = new GameObject($"MallCopSegway_{seg.Id}");
            root.transform.SetParent(_segwaysRoot, false);
            root.transform.position = seg.Position;
            root.transform.rotation = Quaternion.Euler(0f, seg.Yaw, 0f);
            seg.Root = root;

            // Tilt pivot (leans slightly forward/back & banks on turns while mounted)
            var tiltPivot = new GameObject("BodyTiltPivot").transform;
            tiltPivot.SetParent(root.transform, false);
            tiltPivot.localPosition = new Vector3(0f, 0.28f, 0f);
            seg.BodyTiltPivot = tiltPivot;

            Color bodyWhite = new Color(0.95f, 0.96f, 0.99f);
            Color navyTrim  = new Color(0.10f, 0.19f, 0.38f);
            Color darkRubber = new Color(0.13f, 0.14f, 0.17f);
            Color treadBlack = new Color(0.08f, 0.09f, 0.11f);
            Color chromeSilver = new Color(0.82f, 0.86f, 0.91f);
            Color goldAccent = new Color(1.00f, 0.76f, 0.14f);

            // 1. Platform footplate deck (white body + navy trim + dark foot grip pads)
            CreatePart(PrimitiveType.Cube, "PlatformDeck", tiltPivot,
                new Vector3(0f, 0.00f, -0.02f), new Vector3(0.82f, 0.13f, 0.62f), Quaternion.identity, toonShader, bodyWhite);
            CreatePart(PrimitiveType.Cube, "NavyBumperFront", tiltPivot,
                new Vector3(0f, -0.01f, 0.30f), new Vector3(0.86f, 0.14f, 0.09f), Quaternion.identity, toonShader, navyTrim);
            CreatePart(PrimitiveType.Cube, "NavyBumperRear", tiltPivot,
                new Vector3(0f, -0.01f, -0.34f), new Vector3(0.84f, 0.12f, 0.08f), Quaternion.identity, toonShader, navyTrim);
            CreatePart(PrimitiveType.Cube, "GripPadL", tiltPivot,
                new Vector3(-0.22f, 0.072f, -0.05f), new Vector3(0.28f, 0.025f, 0.44f), Quaternion.identity, toonShader, darkRubber);
            CreatePart(PrimitiveType.Cube, "GripPadR", tiltPivot,
                new Vector3(0.22f, 0.072f, -0.05f), new Vector3(0.28f, 0.025f, 0.44f), Quaternion.identity, toonShader, darkRubber);

            // Wheel fenders (white arches with navy stripe)
            CreatePart(PrimitiveType.Cube, "FenderL", tiltPivot,
                new Vector3(-0.48f, 0.25f, 0f), new Vector3(0.20f, 0.08f, 0.54f), Quaternion.identity, toonShader, bodyWhite);
            CreatePart(PrimitiveType.Cube, "FenderStripeL", tiltPivot,
                new Vector3(-0.48f, 0.295f, 0f), new Vector3(0.18f, 0.025f, 0.50f), Quaternion.identity, toonShader, navyTrim);
            CreatePart(PrimitiveType.Cube, "FenderR", tiltPivot,
                new Vector3(0.48f, 0.25f, 0f), new Vector3(0.20f, 0.08f, 0.54f), Quaternion.identity, toonShader, bodyWhite);
            CreatePart(PrimitiveType.Cube, "FenderStripeR", tiltPivot,
                new Vector3(0.48f, 0.295f, 0f), new Vector3(0.18f, 0.025f, 0.50f), Quaternion.identity, toonShader, navyTrim);

            // 2. "SECURITY" Sticker on the platform (and front security shield)
            Material stickerMat = CreateSecurityStickerMaterial();
            CreateStickerQuad("PlatformSecuritySticker", tiltPivot,
                new Vector3(0f, 0.078f, 0.21f), new Vector3(0.60f, 0.015f, 0.14f), Quaternion.identity, stickerMat);

            // 3. Chunky Wheels with Tire Tread (Left & Right — independent spin pivots!)
            seg.LeftWheelPivot = BuildChunkyWheel("LeftWheel", root.transform, new Vector3(-0.50f, 0.28f, 0f), toonShader, darkRubber, treadBlack, chromeSilver, navyTrim);
            seg.RightWheelPivot = BuildChunkyWheel("RightWheel", root.transform, new Vector3(0.50f, 0.28f, 0f), toonShader, darkRubber, treadBlack, chromeSilver, navyTrim);

            // 4. Handlebar LeanSteer Column (white column + navy front security shield + gold trim)
            CreatePart(PrimitiveType.Cube, "ColumnBase", tiltPivot,
                new Vector3(0f, 0.15f, 0.22f), new Vector3(0.24f, 0.20f, 0.20f), Quaternion.identity, toonShader, navyTrim);
            CreatePart(PrimitiveType.Cube, "ColumnShaft", tiltPivot,
                new Vector3(0f, 0.64f, 0.24f), new Vector3(0.14f, 0.98f, 0.13f), Quaternion.Euler(4f, 0f, 0f), toonShader, bodyWhite);
            CreatePart(PrimitiveType.Cube, "ColumnNavyStripe", tiltPivot,
                new Vector3(0f, 0.64f, 0.295f), new Vector3(0.16f, 0.72f, 0.045f), Quaternion.Euler(4f, 0f, 0f), toonShader, navyTrim);
            CreatePart(PrimitiveType.Cube, "FrontSecurityShield", tiltPivot,
                new Vector3(0f, 0.66f, 0.34f), new Vector3(0.46f, 0.44f, 0.05f), Quaternion.Euler(4f, 0f, 0f), toonShader, bodyWhite);
            CreatePart(PrimitiveType.Cube, "FrontShieldTrim", tiltPivot,
                new Vector3(0f, 0.85f, 0.365f), new Vector3(0.44f, 0.055f, 0.03f), Quaternion.Euler(4f, 0f, 0f), toonShader, goldAccent, 0.35f);
            CreateStickerQuad("FrontSecurityBadge", tiltPivot,
                new Vector3(0f, 0.69f, 0.375f), new Vector3(0.40f, 0.13f, 0.015f), Quaternion.Euler(4f, 0f, 0f), stickerMat);

            // 5. Black Handlebar T + Rubber Handgrips
            CreatePart(PrimitiveType.Cube, "HandlebarStem", tiltPivot,
                new Vector3(0f, 1.12f, 0.26f), new Vector3(0.20f, 0.11f, 0.14f), Quaternion.identity, toonShader, darkRubber);
            CreatePart(PrimitiveType.Cube, "HandlebarTBar", tiltPivot,
                new Vector3(0f, 1.14f, 0.26f), new Vector3(0.84f, 0.075f, 0.075f), Quaternion.identity, toonShader, treadBlack);
            CreatePart(PrimitiveType.Cylinder, "HandleGripL", tiltPivot,
                new Vector3(-0.36f, 1.14f, 0.26f), new Vector3(0.10f, 0.12f, 0.10f), Quaternion.Euler(0f, 0f, 90f), toonShader, darkRubber);
            CreatePart(PrimitiveType.Cylinder, "HandleGripR", tiltPivot,
                new Vector3(0.36f, 1.14f, 0.26f), new Vector3(0.10f, 0.12f, 0.10f), Quaternion.Euler(0f, 0f, 90f), toonShader, darkRubber);

            // 6. Front Headlight (bezel + glowing warm-white lens)
            CreatePart(PrimitiveType.Cube, "HeadlightBezel", tiltPivot,
                new Vector3(0f, 0.44f, 0.35f), new Vector3(0.22f, 0.14f, 0.10f), Quaternion.identity, toonShader, darkRubber);
            var headlightGo = CreatePart(PrimitiveType.Cube, "HeadlightLens", tiltPivot,
                new Vector3(0f, 0.44f, 0.405f), new Vector3(0.17f, 0.10f, 0.03f), Quaternion.identity, toonShader, new Color(1.00f, 0.96f, 0.80f), 1.35f);
            seg.HeadlightRenderer = headlightGo.GetComponent<MeshRenderer>();

            // 7. Small Yellow-Orange Flashing Beacon on Top of Handlebar (replaced by Red-Blue Lightbar for Officer Paul!)
            CreatePart(PrimitiveType.Cylinder, "BeaconPost", tiltPivot,
                new Vector3(0f, 1.24f, 0.26f), new Vector3(0.09f, 0.07f, 0.09f), Quaternion.identity, toonShader, darkRubber);
            var beaconGo = CreatePart(PrimitiveType.Sphere, "FlashingBeaconDome", tiltPivot,
                new Vector3(0f, 1.36f, 0.26f), new Vector3(0.19f, 0.22f, 0.19f), Quaternion.identity, toonShader, new Color(1.00f, 0.66f, 0.08f), 1.6f);
            seg.BeaconRenderer = beaconGo.GetComponent<MeshRenderer>();

            // 7B. Wave K (Spec 036): Officer Paul gleaming alternating red-and-blue Mall Cop handlebar lightbar!
            var policeBar = new GameObject("OfficerPaulPoliceLightbar");
            policeBar.transform.SetParent(tiltPivot, false);
            policeBar.transform.localPosition = new Vector3(0f, 1.32f, 0.26f);
            CreatePart(PrimitiveType.Cube, "LightbarCrossbar", policeBar.transform,
                Vector3.zero, new Vector3(0.68f, 0.075f, 0.16f), Quaternion.identity, toonShader, chromeSilver, 0.12f);
            CreatePart(PrimitiveType.Cube, "LightbarCenterCap", policeBar.transform,
                new Vector3(0f, 0.065f, 0f), new Vector3(0.14f, 0.11f, 0.15f), Quaternion.identity, toonShader, chromeSilver, 0.15f);
            var redLampGo = CreatePart(PrimitiveType.Cube, "LightbarLensRed", policeBar.transform,
                new Vector3(-0.21f, 0.075f, 0f), new Vector3(0.24f, 0.13f, 0.16f), Quaternion.identity, toonShader, new Color(1.00f, 0.14f, 0.18f), 2.1f);
            var blueLampGo = CreatePart(PrimitiveType.Cube, "LightbarLensBlue", policeBar.transform,
                new Vector3(0.21f, 0.075f, 0f), new Vector3(0.24f, 0.13f, 0.16f), Quaternion.identity, toonShader, new Color(0.14f, 0.56f, 1.00f), 2.1f);
            seg.PoliceLightbarRoot = policeBar;
            seg.PoliceRedLampRenderer = redLampGo.GetComponent<MeshRenderer>();
            seg.PoliceBlueLampRenderer = blueLampGo.GetComponent<MeshRenderer>();
            policeBar.SetActive(false);

            // 8. 4-Bar Battery LED Meter on Handlebar Console (green -> yellow -> red; blinking <15%; grey when dead)
            CreatePart(PrimitiveType.Cube, "LedConsoleHousing", tiltPivot,
                new Vector3(0f, 1.165f, 0.20f), new Vector3(0.30f, 0.06f, 0.11f), Quaternion.Euler(-24f, 0f, 0f), toonShader, treadBlack);
            seg.LedBarRenderers = new MeshRenderer[4];
            for (int b = 0; b < 4; b++)
            {
                float bx = -0.096f + b * 0.064f;
                var ledGo = CreatePart(PrimitiveType.Cube, $"BatteryLed_{b}", tiltPivot,
                    new Vector3(bx, 1.195f, 0.185f), new Vector3(0.048f, 0.030f, 0.055f), Quaternion.Euler(-24f, 0f, 0f),
                    toonShader, new Color(0.22f, 0.96f, 0.42f), 1.35f);
                seg.LedBarRenderers[b] = ledGo.GetComponent<MeshRenderer>();
            }

            // 9. World-space ground charge ring (visible when parked & player within labelRange)
            var ringRoot = new GameObject("WorldChargeRing");
            ringRoot.transform.SetParent(root.transform, false);
            ringRoot.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            seg.ChargeRingRoot = ringRoot;
            seg.ChargeRingRenderers = new MeshRenderer[4];
            Vector3[] ringOffsets =
            {
                new Vector3(0f, 0f, 0.92f),
                new Vector3(0f, 0f, -0.92f),
                new Vector3(0.92f, 0f, 0f),
                new Vector3(-0.92f, 0f, 0f)
            };
            Vector3[] ringScales =
            {
                new Vector3(1.88f, 0.03f, 0.09f),
                new Vector3(1.88f, 0.03f, 0.09f),
                new Vector3(0.09f, 0.03f, 1.88f),
                new Vector3(0.09f, 0.03f, 1.88f)
            };
            for (int r = 0; r < 4; r++)
            {
                var segGo = CreatePart(PrimitiveType.Cube, $"ChargeRingEdge_{r}", ringRoot.transform,
                    ringOffsets[r], ringScales[r], Quaternion.identity, toonShader, new Color(0.24f, 0.94f, 0.46f), 0.9f);
                seg.ChargeRingRenderers[r] = segGo.GetComponent<MeshRenderer>();
            }
            ringRoot.SetActive(false);
        }

        private Transform BuildChunkyWheel(
            string name,
            Transform parent,
            Vector3 localPos,
            Shader shader,
            Color tireCol,
            Color treadCol,
            Color hubCol,
            Color nutCol)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = localPos;

            // Main chunky rubber tire (cylinder rotated so axle is along local X)
            CreatePart(PrimitiveType.Cylinder, "TireMain", pivot,
                Vector3.zero, new Vector3(0.56f, 0.095f, 0.56f), Quaternion.Euler(0f, 0f, 90f), shader, tireCol);
            // Alloy rim hubcap & navy center lug cap
            CreatePart(PrimitiveType.Cylinder, "AlloyHub", pivot,
                Vector3.zero, new Vector3(0.30f, 0.108f, 0.30f), Quaternion.Euler(0f, 0f, 90f), shader, hubCol);
            CreatePart(PrimitiveType.Cylinder, "CenterCap", pivot,
                Vector3.zero, new Vector3(0.11f, 0.118f, 0.11f), Quaternion.Euler(0f, 0f, 90f), shader, nutCol);

            // 6 chunky rubber tire tread cleats around wheel circumference so spin is super readable!
            const int treadCount = 6;
            const float treadR = 0.285f;
            for (int t = 0; t < treadCount; t++)
            {
                float ang = (t / (float)treadCount) * Mathf.PI * 2f;
                float cy = Mathf.Cos(ang) * treadR;
                float cz = Mathf.Sin(ang) * treadR;
                Quaternion rot = Quaternion.Euler(ang * Mathf.Rad2Deg, 0f, 0f);
                CreatePart(PrimitiveType.Cube, $"Tread_{t}", pivot,
                    new Vector3(0f, cy, cz), new Vector3(0.195f, 0.045f, 0.095f), rot, shader, treadCol);
            }

            return pivot;
        }

        private void UpdateSegwayVisualState(SegwayInstance seg, float now, float playerDistSq, bool sameFloor)
        {
            float pct = seg.BatteryPercent;
            bool dead = seg.IsDead || pct <= 0.01f;

            // 1. Yellow-orange flashing beacon on top (or Officer Paul's alternating Red-Blue Mall Cop Lightbar!)
            if (seg.IsOfficerPaulCruiser && seg.PoliceLightbarRoot != null)
            {
                if (!seg.PoliceLightbarRoot.activeSelf) seg.PoliceLightbarRoot.SetActive(true);
                if (seg.BeaconRenderer != null && seg.BeaconRenderer.gameObject.activeSelf)
                    seg.BeaconRenderer.gameObject.SetActive(false);

                if (dead)
                {
                    ApplyColorAndEmission(seg.PoliceRedLampRenderer, new Color(0.28f, 0.20f, 0.22f), 0f);
                    ApplyColorAndEmission(seg.PoliceBlueLampRenderer, new Color(0.20f, 0.24f, 0.30f), 0f);
                }
                else
                {
                    float strobeRate = seg.IsMounted ? 14.0f : 7.5f;
                    bool redPhase = Mathf.Sin(now * strobeRate + seg.BeaconPhase) > 0f;
                    Color redCol = redPhase ? new Color(1.00f, 0.14f, 0.18f) : new Color(0.45f, 0.08f, 0.10f);
                    Color blueCol = !redPhase ? new Color(0.14f, 0.56f, 1.00f) : new Color(0.08f, 0.18f, 0.44f);
                    ApplyColorAndEmission(seg.PoliceRedLampRenderer, redCol, redPhase ? 2.35f : 0.22f);
                    ApplyColorAndEmission(seg.PoliceBlueLampRenderer, blueCol, !redPhase ? 2.35f : 0.22f);
                }
            }
            else if (seg.BeaconRenderer != null)
            {
                if (dead)
                {
                    ApplyColorAndEmission(seg.BeaconRenderer, new Color(0.28f, 0.30f, 0.34f), 0f);
                }
                else
                {
                    float rate = seg.IsMounted ? 11.5f : 5.2f;
                    bool flashOn = Mathf.Sin(now * rate + seg.BeaconPhase) > 0f;
                    Color beaconCol = flashOn ? new Color(1.00f, 0.72f, 0.10f) : new Color(0.62f, 0.32f, 0.06f);
                    ApplyColorAndEmission(seg.BeaconRenderer, beaconCol, flashOn ? 1.85f : 0.25f);
                }
            }

            // 2. Front headlight (warm bright glow when alive, dark grey when dead)
            if (seg.HeadlightRenderer != null)
            {
                if (dead)
                    ApplyColorAndEmission(seg.HeadlightRenderer, new Color(0.22f, 0.24f, 0.28f), 0f);
                else
                    ApplyColorAndEmission(seg.HeadlightRenderer, new Color(1.00f, 0.96f, 0.80f), seg.IsMounted ? 1.75f : 0.95f);
            }

            // 3. 4-Bar Battery LED on handlebar column (green -> yellow -> red; blinking <15%; dark grey dead)
            if (seg.LedBarRenderers != null)
            {
                Color offCol = new Color(0.16f, 0.18f, 0.22f);
                Color litCol = GetBatteryColor(pct, dead);
                int litBars = dead ? 0 : Mathf.Clamp(Mathf.CeilToInt(pct / 25f), 1, 4);
                bool blinkOff = !dead && pct < Config.lowBatteryThreshold && (Mathf.Sin(now * 16f) < 0f);

                for (int b = 0; b < seg.LedBarRenderers.Length; b++)
                {
                    bool barLit = !dead && !blinkOff && b < litBars;
                    ApplyColorAndEmission(seg.LedBarRenderers[b], barLit ? litCol : offCol, barLit ? 1.45f : 0f);
                }
            }

            // 4. World-space ground charge ring when parked & player within labelRange
            if (seg.ChargeRingRoot != null)
            {
                float ringRange = Config.labelRange;
                bool showRing = !seg.IsMounted && sameFloor && playerDistSq <= ringRange * ringRange;
                if (seg.ChargeRingRoot.activeSelf != showRing)
                    seg.ChargeRingRoot.SetActive(showRing);

                if (showRing && seg.ChargeRingRenderers != null)
                {
                    Color ringCol = GetBatteryColor(pct, dead);
                    float pulse = dead ? 0f : (0.70f + 0.30f * Mathf.Sin(now * 4.5f + seg.BeaconPhase));
                    for (int r = 0; r < seg.ChargeRingRenderers.Length; r++)
                        ApplyColorAndEmission(seg.ChargeRingRenderers[r], ringCol, dead ? 0f : pulse);
                }
            }
        }

        public static Color GetBatteryColor(float percent, bool isDead)
        {
            if (isDead || percent <= 0.01f) return new Color(0.42f, 0.45f, 0.50f);
            if (percent > 50f) return new Color(0.24f, 0.94f, 0.46f);
            if (percent > 25f) return new Color(1.00f, 0.80f, 0.16f);
            return new Color(1.00f, 0.24f, 0.22f);
        }

        private static GameObject CreatePart(
            PrimitiveType primitive,
            string partName,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Shader shader,
            Color color,
            float emissiveStrength = 0f)
        {
            if (primitive == PrimitiveType.Cube)
            {
                return ProceduralBevelMesh.CreateBevelBox(
                    partName,
                    parent,
                    localPos,
                    localScale,
                    CreateToonMaterial(shader, color, emissiveStrength),
                    BevelStyle.Tight,
                    localRot,
                    castShadows: emissiveStrength < 1.2f);
            }

            var go = GameObject.CreatePrimitive(primitive);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = CreateToonMaterial(shader, color, emissiveStrength);
            mr.shadowCastingMode = emissiveStrength < 1.2f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        private static GameObject CreateStickerQuad(
            string partName,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private static Material CreateSecurityStickerMaterial()
        {
            var tex = GetSecurityStickerTexture();
            var shader = ResolveStickerShader();
            var mat = new Material(shader);
            mat.color = Color.white;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            return mat;
        }

        private static Texture2D GetSecurityStickerTexture()
        {
            if (_securityStickerTex != null) return _securityStickerTex;

            const int w = 96;
            const int h = 24;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            Color navy = new Color(0.08f, 0.16f, 0.34f, 1f);
            Color gold = new Color(1.00f, 0.78f, 0.14f, 1f);
            Color white = new Color(0.98f, 0.99f, 1.00f, 1f);

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool border = x < 2 || x >= w - 2 || y < 2 || y >= h - 2;
                    tex.SetPixel(x, y, border ? gold : navy);
                }
            }

            // Crisp 5x7 pixel font for "SECURITY" (8 chars * 10px = 80px wide, centered in 96px)
            string word = "SECURITY";
            int startX = 9;
            int startY = 5;
            for (int c = 0; c < word.Length; c++)
            {
                DrawPixelGlyph(tex, word[c], startX + c * 10, startY, white);
            }

            tex.Apply();
            _securityStickerTex = tex;
            return _securityStickerTex;
        }

        private static void DrawPixelGlyph(Texture2D tex, char ch, int ox, int oy, Color col)
        {
            string[] rows;
            switch (ch)
            {
                case 'S':
                    rows = new[] { ".XXX.", "X...X", "X....", ".XXX.", "....X", "X...X", ".XXX." };
                    break;
                case 'E':
                    rows = new[] { "XXXXX", "X....", "X....", "XXXX.", "X....", "X....", "XXXXX" };
                    break;
                case 'C':
                    rows = new[] { ".XXX.", "X...X", "X....", "X....", "X....", "X...X", ".XXX." };
                    break;
                case 'U':
                    rows = new[] { "X...X", "X...X", "X...X", "X...X", "X...X", "X...X", ".XXX." };
                    break;
                case 'R':
                    rows = new[] { "XXXX.", "X...X", "X...X", "XXXX.", "X.X..", "X..X.", "X...X" };
                    break;
                case 'I':
                    rows = new[] { "XXXXX", "..X..", "..X..", "..X..", "..X..", "..X..", "XXXXX" };
                    break;
                case 'T':
                    rows = new[] { "XXXXX", "..X..", "..X..", "..X..", "..X..", "..X..", "..X.." };
                    break;
                case 'Y':
                    rows = new[] { "X...X", "X...X", ".X.X.", "..X..", "..X..", "..X..", "..X.." };
                    break;
                default:
                    return;
            }

            // Texture2D y=0 is bottom, so row 0 (top of letter) maps to highest y
            for (int r = 0; r < rows.Length; r++)
            {
                int py = oy + (rows.Length - 1 - r) * 2;
                for (int c = 0; c < rows[r].Length; c++)
                {
                    if (rows[r][c] != 'X') continue;
                    int px = ox + c;
                    if (px >= 0 && px < tex.width)
                    {
                        if (py >= 0 && py < tex.height) tex.SetPixel(px, py, col);
                        if (py + 1 >= 0 && py + 1 < tex.height) tex.SetPixel(px, py + 1, col);
                    }
                }
            }
        }
    }
}
