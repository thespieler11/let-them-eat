using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Horde
{
    public enum ZombieKind
    {
        Shambler,
        Jogger,
        MallCop,
        AnkleBiter,
        BossBigChomp,
        BossManagerKaren,
        BossJanitorJuggernaut
    }

    public struct ZombieUnit
    {
        public bool Alive;
        public ZombieKind Kind;
        public bool IsBoss;
        public Vector3 Position;
        public Vector3 KnockVel;
        public float Hp;
        public float MaxHp;
        public float Speed;
        public float Radius;
        public float Damage;
        public float Scale;
        public float HitFlash;
        public float WobblePhase;
        public float AbilityTimer;
        public float VerticalVel;
        public float StumbleTimer;
        public float StumbleCooldown;
        public bool FallingFrom2F;
        public bool RailingDiver;
        public Color BodyColor;
        public string DisplayName;
    }

    /// <summary>
    /// High-performance GPU-Instanced Horde Manager supporting 1,000+ simultaneous cartoony zombies
    /// using Graphics.RenderMeshInstanced + spatial hash grid separation + MallNavGrid flow-field!
    /// Also spawns Unique Miniboss Zombies that drop Supply Crates on death.
    /// </summary>
    public class HordeManager : MonoBehaviour
    {
        private struct BangingZombie
        {
            public int DoorIndex;
            public Vector3 BasePos;
            public float Scale;
            public float Phase;
            public float Speed;
            public Color BodyColor;
            public ZombieKind Kind;
        }

        private struct SplatDecal
        {
            public bool Active;
            public Vector3 Position;
            public float Scale;
            public float Age;
            public float Lifetime;
            public float Yaw;
            public Color Color;
        }

        private struct BloodParticle
        {
            public bool Active;
            public Vector3 Position;
            public Vector3 Velocity;
            public float Scale;
            public float Life;
            public float MaxLife;
            public Color Color;
        }

        private struct BloodDecal
        {
            public bool Active;
            public Vector3 Position;
            public float Radius;
            public float TargetRadius;
            public float Aspect;
            public float Age;
            public float Yaw;
            public int MergeCount;
            public Color Color;
        }

        public const int MaxZombies = 1200;
        public const int MaxSplats = 48;
        public const int MaxBloodParticles = 240;
        public const int MaxBloodDecals = 450;
        private const float BloodMergeRadius = 2.2f;
        private const float BloodMaxPuddleRadius = 3.45f;
        public readonly ZombieUnit[] Zombies = new ZombieUnit[MaxZombies];
        public RomeroZombieConfig RomeroCfg { get; private set; } = new RomeroZombieConfig();
        public int AliveCount { get; private set; }
        public int ActiveBossIndex { get; private set; } = -1;
        public int DoorsBreached { get; private set; }
        public int NearestClosedDoorIndex { get; private set; } = -1;
        public bool IsUsingCC0ZombieModels { get; private set; }

        public event Action<Vector3, int, bool> OnZombieKilled; // pos, xpValue, isBoss
        public event Action<Vector3, string> OnBossCrateDropped;
        public event Action<string> OnAnnouncement;
        public event Action<Vector3> OnFloor2Splat;
        public event Action<int, int> OnDoorBreached; // doorsBreached, totalDoors

        private MallGenerator _mall;
        private MallNavGrid _navGrid;
        private PlayerController _player;
        private RunStats _stats;

        // GPU Instancing buffers (1023 max per draw batch in Unity; flushed automatically for 1200+ horde!)
        private Mesh _cubeMesh;
        private Mesh _splatMesh;
        private Mesh _zombieMesh;
        private Mesh _bossZombieMesh;
        private Material _instancedMat;
        private Material _bloodDecalMat;
        private readonly Matrix4x4[] _bodyMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _bodyColors = new Vector4[1023];
        private readonly Matrix4x4[] _bossMatrices = new Matrix4x4[64];
        private readonly Vector4[] _bossColors = new Vector4[64];
        private MaterialPropertyBlock _bodyMpb;
        private MaterialPropertyBlock _bossMpb;

        // Pooled 2F splat pancake puddles rendered via Graphics.RenderMeshInstanced
        private readonly SplatDecal[] _splats = new SplatDecal[MaxSplats];
        private readonly Matrix4x4[] _splatMatrices = new Matrix4x4[MaxSplats];
        private readonly Vector4[] _splatColors = new Vector4[MaxSplats];
        private MaterialPropertyBlock _splatMpb;
        private int _splatWriteCursor;

        // Pooled cartoon crimson blood droplet bursts & persistent growing floor blood puddles (spec 018)
        private readonly BloodParticle[] _bloodParticles = new BloodParticle[MaxBloodParticles];
        private readonly Matrix4x4[] _bloodPartMatrices = new Matrix4x4[MaxBloodParticles];
        private readonly Vector4[] _bloodPartColors = new Vector4[MaxBloodParticles];
        private MaterialPropertyBlock _bloodPartMpb;

        private readonly BloodDecal[] _bloodDecals = new BloodDecal[MaxBloodDecals];
        private readonly Matrix4x4[] _bloodDecalMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _bloodDecalColors = new Vector4[1023];
        private MaterialPropertyBlock _bloodDecalMpb;
        private int _bloodDecalCursor;
        private int _totalBloodDecalsSpawned;

        // Spatial Hash Grid for O(1) neighbor separation & projectile hit queries
        private const float CellSize = 3.0f;
        private readonly Dictionary<long, List<int>> _spatialGrid = new Dictionary<long, List<int>>(512);
        private readonly Stack<List<int>> _listPool = new Stack<List<int>>(512);
        private readonly List<BangingZombie> _bangingHorde = new List<BangingZombie>(128);

        private float _spawnAccum;
        private float _flowRefreshTimer;
        private float _bossTimer = 45f;
        private float _swarmTimer = 60f;
        private float _breachSurgeTimer = 18f;
        private float _doorHintCooldown;
        private int _bossCycle;
        private readonly float[] _lastRamTimes = new float[MaxZombies];

        public void Initialize(MallGenerator mall, PlayerController player, RunStats stats, RomeroZombieConfig romeroCfg = null)
        {
            _mall = mall;
            _player = player;
            _stats = stats;
            RomeroCfg = romeroCfg ?? GameDatabase.EnsureLoaded().RomeroZombies ?? new RomeroZombieConfig();
            float navCell = (mall != null && mall.ScaleConfig != null) ? mall.ScaleConfig.navGridCellSize : 3.6f;
            _navGrid = new MallNavGrid(mall, navCell);
            _navGrid.RebuildFlowField(player.transform.position);

            for (int i = 0; i < MaxZombies; i++)
            {
                Zombies[i].Alive = false;
                _lastRamTimes[i] = -10f;
            }
            for (int i = 0; i < MaxSplats; i++) _splats[i].Active = false;
            for (int i = 0; i < MaxBloodParticles; i++) _bloodParticles[i].Active = false;
            for (int i = 0; i < MaxBloodDecals; i++) _bloodDecals[i].Active = false;
            _splatWriteCursor = 0;
            _bloodDecalCursor = 0;
            _totalBloodDecalsSpawned = 0;
            AliveCount = 0;
            ActiveBossIndex = -1;
            DoorsBreached = 0;
            NearestClosedDoorIndex = -1;
            _spawnAccum = 0f;
            _bossTimer = 42f;
            _swarmTimer = 55f;
            _breachSurgeTimer = 18f;
            _doorHintCooldown = 0f;
            _bossCycle = 0;

            EnsureRenderResources();
            PopulateBangingGlassHordes();

            // Immediate starter pack (~+20% for the bigger mall) so shambling crowds surround you quickly!
            SpawnWaveBurst(Mathf.RoundToInt(28f * RomeroCfg.hordeCapMultiplier), false);
        }

        private float RollRomeroSpeed(ZombieKind kind)
        {
            var cfg = RomeroCfg ?? new RomeroZombieConfig();
            switch (kind)
            {
                case ZombieKind.Shambler:
                    return UnityEngine.Random.Range(cfg.shamblerSpeedMin, cfg.shamblerSpeedMax);
                case ZombieKind.Jogger: // Romero Lurcher (formerly Sprinter — NO fast sprinters!)
                    return UnityEngine.Random.Range(cfg.lurcherSpeedMin, cfg.lurcherSpeedMax);
                case ZombieKind.MallCop: // Heavy / Brute
                    return UnityEngine.Random.Range(cfg.bruteSpeedMin, cfg.bruteSpeedMax);
                case ZombieKind.AnkleBiter: // Small
                    return UnityEngine.Random.Range(cfg.smallSpeedMin, cfg.smallSpeedMax);
                case ZombieKind.BossBigChomp:
                    return Mathf.Lerp(cfg.minibossSpeedMin, cfg.minibossSpeedMax, 0.45f);
                case ZombieKind.BossManagerKaren:
                    return cfg.minibossSpeedMax;
                case ZombieKind.BossJanitorJuggernaut:
                    return cfg.minibossSpeedMin;
                default:
                    return UnityEngine.Random.Range(cfg.shamblerSpeedMin, cfg.shamblerSpeedMax);
            }
        }

        public ZombieSpeedsDebugState DebugGetZombieSpeeds(int maxSamples = 24)
        {
            var samples = new List<float>(Mathf.Max(1, maxSamples));
            float minS = float.MaxValue;
            float maxS = 0f;
            float sumS = 0f;
            int active = 0;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                float spd = Zombies[i].Speed;
                active++;
                sumS += spd;
                if (spd < minS) minS = spd;
                if (spd > maxS) maxS = spd;
                if (samples.Count < maxSamples) samples.Add(spd);
            }

            return new ZombieSpeedsDebugState
            {
                SampleSpeeds = samples.ToArray(),
                MinActiveSpeed = active > 0 ? minS : 0f,
                MaxActiveSpeed = active > 0 ? maxS : 0f,
                AvgActiveSpeed = active > 0 ? sumS / active : 0f,
                ActiveCount = active,
                Config = RomeroCfg
            };
        }

        public BloodDecalsDebugState DebugGetBloodDecals(int maxSamples = 24)
        {
            var samples = new List<Vector3>(Mathf.Max(1, maxSamples));
            int active = 0;
            float maxRad = 0f;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                active++;
                float r = Mathf.Max(_bloodDecals[i].Radius, _bloodDecals[i].TargetRadius);
                if (r > maxRad) maxRad = r;
                if (samples.Count < maxSamples) samples.Add(_bloodDecals[i].Position);
            }
            return new BloodDecalsDebugState
            {
                ActiveCount = active,
                TotalSpawned = _totalBloodDecalsSpawned,
                MaxPoolSize = MaxBloodDecals,
                Persistent = true,
                MaxRadius = maxRad,
                SamplePositions = samples.ToArray()
            };
        }

        private void PopulateBangingGlassHordes()
        {
            _bangingHorde.Clear();
            if (_mall == null || _mall.GlassDoors == null) return;

            // Dead Rising Entrance Plaza crowd pressing across the ENTIRE 24u-wide commercial glass bank!
            const int perDoor = 26;
            const int cols = 9;
            for (int d = 0; d < _mall.GlassDoors.Count; d++)
            {
                var door = _mall.GlassDoors[d];
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);

                for (int k = 0; k < perDoor; k++)
                {
                    int row = k / cols;
                    int col = k % cols;
                    float frac = (col / (float)(cols - 1)) * 2f - 1f; // -1..+1 across full 24u width
                    float lateral = frac * (door.DoorWidth * 0.45f) + UnityEngine.Random.Range(-0.55f, 0.55f);
                    lateral = Mathf.Clamp(lateral, -door.DoorWidth * 0.47f, door.DoorWidth * 0.47f);
                    float distOut = 1.15f + row * 1.35f + UnityEngine.Random.Range(-0.20f, 0.35f);

                    float r = UnityEngine.Random.value;
                    ZombieKind kind = r < 0.22f ? ZombieKind.MallCop : (r < 0.56f ? ZombieKind.Jogger : ZombieKind.Shambler);
                    Color cloth = kind == ZombieKind.MallCop
                        ? new Color(0.18f, 0.26f, 0.44f)
                        : (kind == ZombieKind.Jogger ? new Color(0.56f, 0.22f, 0.28f) : PickRetroMallCloth());
                    float scale = kind == ZombieKind.MallCop ? 1.28f : (kind == ZombieKind.Jogger ? 0.94f : 1.0f);

                    _bangingHorde.Add(new BangingZombie
                    {
                        DoorIndex = d,
                        BasePos = door.DoorCenter + outward * distOut + tangent * lateral,
                        Scale = scale,
                        Phase = UnityEngine.Random.Range(0f, Mathf.PI * 2f),
                        Speed = UnityEngine.Random.Range(2.2f, 3.4f),
                        BodyColor = cloth,
                        Kind = kind
                    });
                }
            }
        }

        private static bool IsZombiePropMeshName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            string n = name.ToLowerInvariant();
            return n.Contains("axe") || n.Contains("blade") || n.Contains("sword") ||
                   n.Contains("shield") || n.Contains("arrow") || n.Contains("crossbow") ||
                   n.Contains("quiver") || n.Contains("staff") || n.Contains("weapon");
        }

        private static Mesh ExtractNormalizedCC0ZombieMesh(string resourcePath, float targetHeight)
        {
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null) return null;

            var tempRoot = UnityEngine.Object.Instantiate(prefab);
            tempRoot.transform.position = Vector3.zero;
            tempRoot.transform.rotation = Quaternion.identity;
            tempRoot.transform.localScale = Vector3.one;

            var combines = new List<CombineInstance>();
            var bakedTempMeshes = new List<Mesh>();

            var skinned = tempRoot.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                var smr = skinned[i];
                if (smr == null || smr.sharedMesh == null) continue;
                if (IsZombiePropMeshName(smr.gameObject.name)) continue;

                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                bakedTempMeshes.Add(baked);

                Matrix4x4 mtx = tempRoot.transform.worldToLocalMatrix * smr.transform.localToWorldMatrix;
                int subCount = Mathf.Max(1, baked.subMeshCount);
                for (int s = 0; s < subCount; s++)
                {
                    combines.Add(new CombineInstance { mesh = baked, subMeshIndex = s, transform = mtx });
                }
            }

            if (combines.Count == 0)
            {
                var filters = tempRoot.GetComponentsInChildren<MeshFilter>(true);
                for (int i = 0; i < filters.Length; i++)
                {
                    var mf = filters[i];
                    if (mf == null || mf.sharedMesh == null) continue;
                    if (IsZombiePropMeshName(mf.gameObject.name)) continue;

                    Matrix4x4 mtx = tempRoot.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    int subCount = Mathf.Max(1, mf.sharedMesh.subMeshCount);
                    for (int s = 0; s < subCount; s++)
                    {
                        combines.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = s, transform = mtx });
                    }
                }
            }

            UnityEngine.Object.Destroy(tempRoot);

            if (combines.Count == 0)
            {
                for (int i = 0; i < bakedTempMeshes.Count; i++) UnityEngine.Object.Destroy(bakedTempMeshes[i]);
                return null;
            }

            var combined = new Mesh { name = $"CC0_{prefab.name}_Instanced" };
            combined.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            combined.CombineMeshes(combines.ToArray(), mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);

            for (int i = 0; i < bakedTempMeshes.Count; i++) UnityEngine.Object.Destroy(bakedTempMeshes[i]);

            combined.RecalculateBounds();
            Bounds b = combined.bounds;
            if (b.size.y > 0.05f)
            {
                float scale = targetHeight / b.size.y;
                var verts = combined.vertices;
                Vector3 centerXZ = new Vector3(b.center.x, b.min.y, b.center.z);
                for (int v = 0; v < verts.Length; v++)
                {
                    verts[v] = (verts[v] - centerXZ) * scale;
                }
                combined.vertices = verts;
                combined.RecalculateBounds();
                if (combined.normals == null || combined.normals.Length != verts.Length)
                    combined.RecalculateNormals();
            }

            return combined;
        }

        /// <summary>
        /// Smooth non-voxel sculpted Romero zombie mesh (capsules + spheres combined for single-draw GPU instancing)
        /// used as fallback if the KayKit CC0 FBX prefabs have not been imported yet.
        /// </summary>
        private static Mesh BuildSmoothZombieFallbackMesh(bool isBoss)
        {
            var tmpCap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Mesh capMesh = tmpCap.GetComponent<MeshFilter>().sharedMesh;
            var tmpSph = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Mesh sphMesh = tmpSph.GetComponent<MeshFilter>().sharedMesh;

            float w = isBoss ? 1.16f : 1.0f;
            var parts = new List<CombineInstance>
            {
                // Legs
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(-0.17f * w, 0.34f, 0f), Quaternion.identity, new Vector3(0.22f * w, 0.34f, 0.22f * w)) },
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(0.17f * w, 0.34f, 0f), Quaternion.identity, new Vector3(0.22f * w, 0.34f, 0.22f * w)) },
                // Hunched Torso
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(0f, 0.96f, 0.04f), Quaternion.Euler(10f, 0f, 0f), new Vector3(0.68f * w, 0.54f, 0.44f * w)) },
                // Rounded Skull/Head
                new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0f, 1.62f, 0.12f), Quaternion.identity, new Vector3(0.56f, 0.58f, 0.54f)) },
                // Outstretched Romero Shambling Arms
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(-0.40f * w, 1.14f, 0.36f), Quaternion.Euler(78f, -6f, 0f), new Vector3(0.18f * w, 0.36f, 0.18f * w)) },
                new CombineInstance { mesh = capMesh, transform = Matrix4x4.TRS(new Vector3(0.40f * w, 1.14f, 0.36f), Quaternion.Euler(78f, 6f, 0f), new Vector3(0.18f * w, 0.36f, 0.18f * w)) }
            };

            if (isBoss)
            {
                // Heavy armored pauldrons for boss silhouette
                parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(-0.48f, 1.32f, 0.04f), Quaternion.identity, new Vector3(0.38f, 0.32f, 0.38f)) });
                parts.Add(new CombineInstance { mesh = sphMesh, transform = Matrix4x4.TRS(new Vector3(0.48f, 1.32f, 0.04f), Quaternion.identity, new Vector3(0.38f, 0.32f, 0.38f)) });
            }

            var mesh = new Mesh { name = isBoss ? "SmoothBossZombieFallback" : "SmoothZombieFallback" };
            mesh.CombineMeshes(parts.ToArray(), mergeSubMeshes: true, useMatrices: true, hasLightmapData: false);
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();

            UnityEngine.Object.Destroy(tmpCap);
            UnityEngine.Object.Destroy(tmpSph);
            return mesh;
        }

        private void EnsureRenderResources()
        {
            if (_cubeMesh != null && _zombieMesh != null) return;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            var tmpCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _splatMesh = tmpCyl.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmpCyl);

            // Extract real KayKit CC0 undead meshes (Skeleton_Minion for horde, Skeleton_Warrior for Minibosses)
            _zombieMesh = ExtractNormalizedCC0ZombieMesh("Models/Zombies/Skeleton_Minion", 1.92f);
            _bossZombieMesh = ExtractNormalizedCC0ZombieMesh("Models/Zombies/Skeleton_Warrior", 2.08f);
            IsUsingCC0ZombieModels = _zombieMesh != null || _bossZombieMesh != null;

            if (_zombieMesh == null) _zombieMesh = BuildSmoothZombieFallbackMesh(isBoss: false);
            if (_bossZombieMesh == null) _bossZombieMesh = BuildSmoothZombieFallbackMesh(isBoss: true);

            var shader = Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _instancedMat = new Material(shader);
            _instancedMat.enableInstancing = true;
            Texture2D skelTex = Resources.Load<Texture2D>("Models/Zombies/skeleton_texture");
            if (skelTex != null)
            {
                if (_instancedMat.HasProperty("_BaseMap")) _instancedMat.SetTexture("_BaseMap", skelTex);
                if (_instancedMat.HasProperty("_MainTex")) _instancedMat.SetTexture("_MainTex", skelTex);
            }

            var litShader = Shader.Find("Universal Render Pipeline/Lit") ?? shader;
            _bloodDecalMat = new Material(litShader);
            _bloodDecalMat.enableInstancing = true;
            if (_bloodDecalMat.HasProperty("_Smoothness")) _bloodDecalMat.SetFloat("_Smoothness", 0.90f);
            if (_bloodDecalMat.HasProperty("_Metallic")) _bloodDecalMat.SetFloat("_Metallic", 0.08f);

            _bodyMpb = new MaterialPropertyBlock();
            _bossMpb = new MaterialPropertyBlock();
            _splatMpb = new MaterialPropertyBlock();
            _bloodPartMpb = new MaterialPropertyBlock();
            _bloodDecalMpb = new MaterialPropertyBlock();
        }

        public void Tick(float dt, bool interactConsumed = false)
        {
            if (_player == null || _stats == null) return;

            UpdateGlassDoorsAndBreaches(dt, interactConsumed);

            // Refresh BFS Flow-Field ~5 times per second so zombies pour around corners & into store doors!
            _flowRefreshTimer -= dt;
            if (_flowRefreshTimer <= 0f)
            {
                _flowRefreshTimer = 0.22f;
                _navGrid.RebuildFlowField(_player.transform.position);
            }

            // Relentless Romero Horde Spawner (+20% active cap & spawn pressure for the sprawling mall!)
            float mins = _stats.ElapsedTime / 60f;
            float capMult = RomeroCfg != null ? RomeroCfg.hordeCapMultiplier : 1.20f;
            float rateMult = RomeroCfg != null ? RomeroCfg.spawnRateMultiplier : 1.20f;
            float breachRateMult = 1f + DoorsBreached * 0.45f;
            int breachCapBonus = Mathf.RoundToInt(DoorsBreached * 95f * capMult);
            int baseCap = Mathf.RoundToInt((48f + mins * 85f) * capMult);
            int targetCap = Mathf.Min(MaxZombies - 20, baseCap + breachCapBonus);
            float spawnRate = (5.5f + mins * 7.5f) * rateMult * breachRateMult;
            if (AliveCount < targetCap)
            {
                _spawnAccum += spawnRate * dt;
                while (_spawnAccum >= 1f && AliveCount < targetCap)
                {
                    _spawnAccum -= 1f;
                    SpawnSingleRegular(mins);
                }
            }

            // Periodic Breach Surges pouring out of every open full-width Glass Entrance from the daytime parking lot!
            if (DoorsBreached > 0)
            {
                _breachSurgeTimer -= dt;
                if (_breachSurgeTimer <= 0f)
                {
                    _breachSurgeTimer = Mathf.Max(10f, 22f - DoorsBreached * 2.5f);
                    SpawnBreachSurges(mins);
                }
            }

            // Periodic "BLACK FRIDAY RUSH!" Swarm Waves
            _swarmTimer -= dt;
            if (_swarmTimer <= 0f)
            {
                _swarmTimer = 55f;
                int burst = Mathf.Min(110, Mathf.RoundToInt((35f + mins * 18f + DoorsBreached * 12f) * capMult));
                SpawnWaveBurst(burst, true);
                OnAnnouncement?.Invoke("BLACK FRIDAY RUSH! RELENTLESS HORDE CLOSING IN!");
            }

            // Periodic Unique Miniboss Zombie Spawns!
            _bossTimer -= dt;
            if (_bossTimer <= 0f && ActiveBossIndex < 0)
            {
                _bossTimer = 52f;
                SpawnNextMiniboss(mins);
            }

            RebuildSpatialHash();
            UpdateZombies(dt);
            UpdateSplats(dt);
            UpdateBloodVfx(dt);
            RenderInstancedHorde();
        }

        private void UpdateGlassDoorsAndBreaches(float dt, bool interactConsumed)
        {
            if (_mall == null || _mall.GlassDoors == null || _mall.GlassDoors.Count == 0) return;

            if (_doorHintCooldown > 0f) _doorHintCooldown -= dt;
            Vector3 pPos = _player.transform.position;
            float bestPerpDist = 9.0f;
            NearestClosedDoorIndex = -1;

            float t = Time.time;
            for (int d = 0; d < _mall.GlassDoors.Count; d++)
            {
                var door = _mall.GlassDoors[d];
                if (!door.IsOpen)
                {
                    // Subtle periodic door rattle as the packed horde bangs against the 24u glass bank!
                    if (door.FrameRoot != null)
                    {
                        float bangWave = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * 4.4f + d * 1.7f)), 6f);
                        float rattle = bangWave * 0.08f * Mathf.Sin(t * 42f + d * 3.1f);
                        door.FrameRoot.position = door.FrameBasePos + door.InwardNormal * rattle;
                    }

                    // Allow opening from anywhere along the 24u-wide glass entrance bank!
                    Vector3 rel = pPos - door.DoorCenter;
                    Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);
                    float alongInward = rel.x * door.InwardNormal.x + rel.z * door.InwardNormal.z;
                    float lateral = Mathf.Abs(rel.x * tangent.x + rel.z * tangent.z);
                    if (Mathf.Abs(pPos.y) < 2.2f && alongInward > -2.0f && alongInward < bestPerpDist && lateral <= door.DoorWidth * 0.5f + 1.5f)
                    {
                        bestPerpDist = alongInward;
                        NearestClosedDoorIndex = d;
                    }
                }
                else if (door.StatusBeaconRenderer != null && door.StatusBeaconRenderer.sharedMaterial != null)
                {
                    // Pulsing crimson breach beacon on open mall entrances
                    float pulse = 0.70f + 0.30f * Mathf.Sin(t * 6.5f + d);
                    Color crimson = new Color(1.00f * pulse, 0.14f * pulse, 0.20f * pulse);
                    var mat = door.StatusBeaconRenderer.sharedMaterial;
                    mat.color = crimson;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", crimson);
                }
            }

            if (NearestClosedDoorIndex >= 0)
            {
                if (_doorHintCooldown <= 0f)
                {
                    _doorHintCooldown = 8.0f;
                    var nearDoor = _mall.GlassDoors[NearestClosedDoorIndex];
                    OnAnnouncement?.Invoke($"[F] OPEN {nearDoor.DoorName} — UNLEASH HORDE (+25% XP, +15% LUCK, CRATE!)");
                }

                if (!interactConsumed && ControlInput.InteractDown)
                {
                    BreachGlassDoor(NearestClosedDoorIndex);
                }
            }
        }

        public bool BreachGlassDoor(int doorIndex)
        {
            if (_mall == null || _stats == null || !_mall.OpenGlassDoor(doorIndex)) return false;

            var door = _mall.GlassDoors[doorIndex];
            DoorsBreached++;
            _doorHintCooldown = 2.0f;

            // Rebuild flow-field immediately so zombies path cleanly from the daytime parking lot into the mall
            float navCell = (_mall.ScaleConfig != null) ? _mall.ScaleConfig.navGridCellSize : 3.6f;
            _navGrid = new MallNavGrid(_mall, navCell);
            _navGrid.RebuildFlowField(_player.transform.position);

            // Loud shatter/alarm audio + punchy screen shake
            AudioSynth.Instance?.PlayExplosion();
            AudioSynth.Instance?.PlayBossSpawn();
            _player.ScreenShake = Mathf.Min(1.1f, _player.ScreenShake + 0.50f);

            // Unleash the packed banging horde straight across the 24u threshold into the mall!
            float mins = _stats.ElapsedTime / 60f;
            float hpScale = 1f + mins * 0.46f + DoorsBreached * 0.10f;
            for (int i = 0; i < _bangingHorde.Count && AliveCount < MaxZombies - 2; i++)
            {
                if (_bangingHorde[i].DoorIndex != doorIndex) continue;
                var b = _bangingHorde[i];
                SpawnBreachZombie(b.BasePos, door.InwardNormal * 6.5f, b.Kind, b.BodyColor, hpScale);
            }

            // Escalating Risk/Reward bonuses + immediate Breach Supply Crate drop right inside the entrance
            _stats.XpGainMult += 0.25f;
            _stats.Luck += 0.15f;
            OnBossCrateDropped?.Invoke(door.InsideDropPos, $"{door.DoorName} BREACH CRATE");
            OnDoorBreached?.Invoke(DoorsBreached, _mall.GlassDoors.Count);
            OnAnnouncement?.Invoke(
                $"DOORS BREACHED {DoorsBreached}/{_mall.GlassDoors.Count}: {door.DoorName}! +25% XP, +15% LUCK & SUPPLY CRATE!");
            return true;
        }

        private void SpawnBreachSurges(float mins)
        {
            if (_mall == null || _mall.GlassDoors == null) return;
            float hpScale = 1f + mins * 0.44f + DoorsBreached * 0.08f;
            int perOpenDoor = 6 + DoorsBreached * 2;

            for (int d = 0; d < _mall.GlassDoors.Count; d++)
            {
                var door = _mall.GlassDoors[d];
                if (!door.IsOpen) continue;
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);

                for (int k = 0; k < perOpenDoor && AliveCount < MaxZombies - 4; k++)
                {
                    // Spawn zombies out in the sunlit daytime parking lot and shamble INWARD into the mall!
                    float lat = UnityEngine.Random.Range(-door.DoorWidth * 0.44f, door.DoorWidth * 0.44f);
                    float outDist = UnityEngine.Random.Range(4.5f, 14.0f);
                    Vector3 pos = door.DoorCenter + outward * outDist + tangent * lat;
                    float r = UnityEngine.Random.value;
                    ZombieKind kind = r < (0.20f + DoorsBreached * 0.06f)
                        ? ZombieKind.MallCop
                        : (r < (0.58f + DoorsBreached * 0.06f) ? ZombieKind.Jogger : ZombieKind.Shambler);
                    Color cloth = kind == ZombieKind.MallCop
                        ? new Color(0.18f, 0.26f, 0.44f)
                        : (kind == ZombieKind.Jogger ? new Color(0.56f, 0.22f, 0.28f) : PickRetroMallCloth());
                    SpawnBreachZombie(pos, door.InwardNormal * 5.2f, kind, cloth, hpScale);
                }
            }
        }

        private void SpawnBreachZombie(Vector3 pos, Vector3 burstVel, ZombieKind kind, Color cloth, float hpScale)
        {
            int slot = FindFreeSlot();
            if (slot < 0) return;

            var z = new ZombieUnit
            {
                Alive = true,
                Kind = kind,
                IsBoss = false,
                Position = new Vector3(pos.x, 0f, pos.z),
                KnockVel = burstVel,
                WobblePhase = UnityEngine.Random.value * 6.28f,
                BodyColor = cloth
            };
            z.RailingDiver = !z.IsBoss && UnityEngine.Random.value < 0.34f;
            z.Speed = RollRomeroSpeed(kind);

            switch (kind)
            {
                case ZombieKind.MallCop:
                    z.MaxHp = 78f * hpScale; z.Radius = 0.72f; z.Damage = 16f; z.Scale = 1.32f;
                    break;
                case ZombieKind.Jogger:
                    z.MaxHp = 18f * hpScale; z.Radius = 0.45f; z.Damage = 8f; z.Scale = 0.92f;
                    break;
                default:
                    z.MaxHp = 26f * hpScale; z.Radius = 0.52f; z.Damage = 10f; z.Scale = 1.0f;
                    break;
            }
            z.Hp = z.MaxHp;
            Zombies[slot] = z;
            AliveCount++;
        }

        private void SpawnWaveBurst(int count, bool fastBias)
        {
            float mins = _stats.ElapsedTime / 60f;
            for (int i = 0; i < count && AliveCount < MaxZombies - 5; i++)
            {
                SpawnSingleRegular(mins, fastBias);
            }
        }

        private static readonly Color[] RetroMallClothes =
        {
            new Color(0.52f, 0.20f, 0.24f), // Burgundy sweater
            new Color(0.26f, 0.36f, 0.50f), // Faded denim jacket
            new Color(0.34f, 0.42f, 0.28f), // Olive utility jacket
            new Color(0.66f, 0.52f, 0.22f)  // Retro mustard tee
        };

        private static Color PickRetroMallCloth()
        {
            return RetroMallClothes[UnityEngine.Random.Range(0, RetroMallClothes.Length)];
        }

        private void SpawnSingleRegular(float mins, bool fastBias = false)
        {
            int slot = FindFreeSlot();
            if (slot < 0) return;

            Vector3 spawnPos = PickSpawnPosition();
            float r = UnityEngine.Random.value;
            float lurcherChance = (fastBias ? 0.42f : 0.20f) + DoorsBreached * 0.05f;
            float copChance = lurcherChance + 0.14f + DoorsBreached * 0.05f;
            float biterChance = copChance + 0.14f;

            ZombieKind kind = ZombieKind.Shambler;
            if (r < lurcherChance) kind = ZombieKind.Jogger;
            else if (r < copChance && (mins > 0.4f || DoorsBreached > 0)) kind = ZombieKind.MallCop;
            else if (r < biterChance) kind = ZombieKind.AnkleBiter;

            float hpScale = 1f + mins * 0.42f + DoorsBreached * 0.08f;
            var z = new ZombieUnit
            {
                Alive = true,
                Kind = kind,
                IsBoss = false,
                Position = spawnPos,
                WobblePhase = UnityEngine.Random.value * 6.28f
            };
            z.RailingDiver = !z.IsBoss && UnityEngine.Random.value < 0.34f;
            z.Speed = RollRomeroSpeed(kind);

            switch (kind)
            {
                case ZombieKind.Shambler:
                    z.MaxHp = 26f * hpScale; z.Radius = 0.52f; z.Damage = 10f; z.Scale = 1.0f;
                    z.BodyColor = PickRetroMallCloth();
                    break;
                case ZombieKind.Jogger:
                    z.MaxHp = 18f * hpScale; z.Radius = 0.45f; z.Damage = 8f; z.Scale = 0.92f;
                    z.BodyColor = new Color(0.56f, 0.22f, 0.28f); // Grounded burgundy retro windbreaker
                    break;
                case ZombieKind.MallCop:
                    z.MaxHp = 78f * hpScale; z.Radius = 0.72f; z.Damage = 16f; z.Scale = 1.32f;
                    z.BodyColor = new Color(0.18f, 0.26f, 0.44f); // Navy mall cop uniform
                    break;
                case ZombieKind.AnkleBiter:
                    z.MaxHp = 14f * hpScale; z.Radius = 0.38f; z.Damage = 7f; z.Scale = 0.68f;
                    z.BodyColor = new Color(0.62f, 0.48f, 0.22f); // Faded mustard mall hoodie
                    break;
            }
            z.Hp = z.MaxHp;
            Zombies[slot] = z;
            AliveCount++;
        }

        public void SpawnNextMiniboss(float mins, Vector3? overrideSpawnPos = null, bool announce = true)
        {
            int slot = FindFreeSlot();
            if (slot < 0) return;

            int pick = _bossCycle % 3;
            _bossCycle++;
            float hpScale = 1f + mins * 0.65f;

            var z = new ZombieUnit
            {
                Alive = true,
                IsBoss = true,
                Position = overrideSpawnPos ?? PickSpawnPosition(),
                WobblePhase = 0f,
                AbilityTimer = 3.5f
            };

            if (pick == 0)
            {
                z.Kind = ZombieKind.BossBigChomp;
                z.DisplayName = "BIG CHOMP — Food Court Glutton";
                z.MaxHp = 620f * hpScale; z.Radius = 1.45f; z.Damage = 24f; z.Scale = 2.45f;
                z.BodyColor = new Color(0.72f, 0.34f, 0.18f); // Burnt food-court apron orange
            }
            else if (pick == 1)
            {
                z.Kind = ZombieKind.BossManagerKaren;
                z.DisplayName = "MANAGER KAREN — Mega-Screamer";
                z.MaxHp = 520f * hpScale; z.Radius = 1.25f; z.Damage = 20f; z.Scale = 2.20f;
                z.BodyColor = new Color(0.58f, 0.20f, 0.38f); // Deep plum manager blazer
            }
            else
            {
                z.Kind = ZombieKind.BossJanitorJuggernaut;
                z.DisplayName = "JANITOR JUGGERNAUT — Floor Buffer";
                z.MaxHp = 840f * hpScale; z.Radius = 1.55f; z.Damage = 28f; z.Scale = 2.60f;
                z.BodyColor = new Color(0.22f, 0.42f, 0.44f); // Industrial slate-teal coveralls
            }

            z.Speed = RollRomeroSpeed(z.Kind);
            z.Hp = z.MaxHp;
            Zombies[slot] = z;
            AliveCount++;
            ActiveBossIndex = slot;
            AudioSynth.Instance?.PlayBossSpawn();
            if (announce)
            {
                OnAnnouncement?.Invoke($"MINIBOSS ARRIVED: {z.DisplayName}! Kill for Supply Crate!");
            }
        }

        public void SpawnAnchorAmbush(Vector3 center, string storeName)
        {
            if (_mall == null || _stats == null) return;

            float mins = _stats.ElapsedTime / 60f;
            float hpScale = 1f + mins * 0.48f;
            const int ambushCount = 28;

            for (int i = 0; i < ambushCount && AliveCount < MaxZombies - 2; i++)
            {
                int slot = FindFreeSlot();
                if (slot < 0) break;

                float angle = (i / (float)ambushCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float dist = UnityEngine.Random.Range(6.5f, 14.5f);
                Vector2 resolved = _mall.ResolveWallsXZ(
                    center.x + Mathf.Cos(angle) * dist,
                    center.z + Mathf.Sin(angle) * dist,
                    0.75f,
                    center.y);
                float floorY = _mall.SampleFloorHeight(resolved.x, resolved.y, out _, center.y);

                float r = UnityEngine.Random.value;
                ZombieKind kind = r < 0.45f
                    ? ZombieKind.MallCop
                    : (r < 0.85f ? ZombieKind.Jogger : ZombieKind.AnkleBiter);

                var z = new ZombieUnit
                {
                    Alive = true,
                    Kind = kind,
                    IsBoss = false,
                    Position = new Vector3(resolved.x, floorY, resolved.y),
                    WobblePhase = UnityEngine.Random.value * 6.28f
                };
                z.RailingDiver = !z.IsBoss && UnityEngine.Random.value < 0.34f;
                z.Speed = RollRomeroSpeed(kind);

                switch (kind)
                {
                    case ZombieKind.MallCop:
                        z.MaxHp = 78f * hpScale; z.Radius = 0.72f; z.Damage = 16f; z.Scale = 1.32f;
                        z.BodyColor = new Color(0.18f, 0.26f, 0.44f); // Navy mall cop uniform
                        break;
                    case ZombieKind.Jogger:
                        z.MaxHp = 18f * hpScale; z.Radius = 0.45f; z.Damage = 8f; z.Scale = 0.92f;
                        z.BodyColor = new Color(0.56f, 0.22f, 0.28f); // Burgundy retro tracksuit
                        break;
                    default:
                        z.MaxHp = 14f * hpScale; z.Radius = 0.38f; z.Damage = 7f; z.Scale = 0.68f;
                        z.BodyColor = new Color(0.62f, 0.48f, 0.22f); // Faded mustard mall hoodie
                        break;
                }

                z.Hp = z.MaxHp;
                Zombies[slot] = z;
                AliveCount++;
            }

            float bossAngle = UnityEngine.Random.value * Mathf.PI * 2f;
            Vector2 bossXZ = _mall.ResolveWallsXZ(
                center.x + Mathf.Cos(bossAngle) * 9.0f,
                center.z + Mathf.Sin(bossAngle) * 9.0f,
                1.5f,
                center.y);
            float bossY = _mall.SampleFloorHeight(bossXZ.x, bossXZ.y, out _, center.y);
            Vector3 bossPos = new Vector3(bossXZ.x, bossY, bossXZ.y);

            SpawnNextMiniboss(mins, bossPos, false);
            string label = string.IsNullOrEmpty(storeName) ? "ANCHOR STORE" : storeName.ToUpper();
            OnAnnouncement?.Invoke($"ANCHOR STORE AMBUSH AT {label}! 28 ELITES + MINIBOSS INCOMING!");
        }

        private Vector3 PickSpawnPosition()
        {
            Vector3 pPos = _player.transform.position;
            float floor2Y = _mall != null ? _mall.Floor2Y : 8.8f;
            float wellHalf = _mall != null ? _mall.WellHalf : 18.0f;
            float mezOuter = _mall != null ? _mall.MezOuter : 31.0f;
            bool playerOnFloor2 = pPos.y >= floor2Y - 1.5f;

            float minR = RomeroCfg != null ? RomeroCfg.zoneSpawnRadiusMin : 24f;
            float maxR = RomeroCfg != null ? RomeroCfg.zoneSpawnRadiusMax : 44f;

            // Occasional 2F balcony / corridor-walkway / rotunda-balcony spawn when player is on Floor 2 OR below (feeds RailingDivers!)
            bool nearAtrium = Mathf.Abs(pPos.x) < mezOuter + 6f && Mathf.Abs(pPos.z) < mezOuter + 6f;
            if (playerOnFloor2 || ((nearAtrium || (_mall != null && _mall.Floor2SpawnPoints.Count > 0)) && UnityEngine.Random.value < 0.18f))
            {
                // Prefer nearby 2F corridor/rotunda walkway spawn points when available!
                if (_mall != null && _mall.Floor2SpawnPoints.Count > 0 && UnityEngine.Random.value < 0.65f)
                {
                    int bestF2 = -1;
                    float bestF2Score = float.MaxValue;
                    for (int k = 0; k < _mall.Floor2SpawnPoints.Count; k++)
                    {
                        Vector3 pt = _mall.Floor2SpawnPoints[k];
                        float dx = pt.x - pPos.x;
                        float dz = pt.z - pPos.z;
                        float dSq = dx * dx + dz * dz;
                        if (dSq < 13f * 13f || dSq > 58f * 58f) continue;
                        float sc = dSq * UnityEngine.Random.Range(0.75f, 1.35f);
                        if (sc < bestF2Score)
                        {
                            bestF2Score = sc;
                            bestF2 = k;
                        }
                    }
                    if (bestF2 >= 0) return _mall.Floor2SpawnPoints[bestF2];
                }

                for (int tries = 0; tries < 6; tries++)
                {
                    int side = UnityEngine.Random.Range(0, 4);
                    float band = UnityEngine.Random.Range(wellHalf + 2.0f, mezOuter - 2.0f);
                    float along = UnityEngine.Random.Range(-mezOuter + 3.0f, mezOuter - 3.0f);
                    float sx = (side == 0) ? band : (side == 1 ? -band : along);
                    float sz = (side == 2) ? band : (side == 3 ? -band : along);
                    Vector2 res = _mall.ResolveWallsXZ(sx, sz, 0.8f, floor2Y);
                    float fy = _mall.SampleFloorHeight(res.x, res.y, out _, floor2Y);
                    float dx = res.x - pPos.x;
                    float dz = res.y - pPos.z;
                    if (fy >= floor2Y - 0.5f && (dx * dx + dz * dz) > 14f * 14f)
                    {
                        return new Vector3(res.x, fy, res.y);
                    }
                }
            }

            // When exterior doors are open, regularly spawn shamblers out in the sunlit daytime parking lot so they walk INTO the mall!
            if (DoorsBreached > 0 && _mall != null && _mall.GlassDoors != null && UnityEngine.Random.value < 0.36f)
            {
                var openDoors = new List<GlassDoorInfo>(4);
                for (int d = 0; d < _mall.GlassDoors.Count; d++)
                    if (_mall.GlassDoors[d].IsOpen) openDoors.Add(_mall.GlassDoors[d]);
                if (openDoors.Count > 0)
                {
                    var chosenDoor = openDoors[UnityEngine.Random.Range(0, openDoors.Count)];
                    Vector3 outward = -chosenDoor.InwardNormal;
                    Vector3 tangent = new Vector3(-chosenDoor.InwardNormal.z, 0f, chosenDoor.InwardNormal.x);
                    float lat = UnityEngine.Random.Range(-chosenDoor.DoorWidth * 0.44f, chosenDoor.DoorWidth * 0.44f);
                    float outDist = UnityEngine.Random.Range(4.0f, 13.5f);
                    Vector3 extPos = chosenDoor.DoorCenter + outward * outDist + tangent * lat;
                    return new Vector3(extPos.x, 0f, extPos.z);
                }
            }

            // Zone-aware ring around the player's current mall wing/zone so crowds steadily close in!
            for (int tries = 0; tries < 14; tries++)
            {
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                float dist = UnityEngine.Random.Range(minR, maxR);
                Vector3 candidate = new Vector3(pPos.x + Mathf.Cos(angle) * dist, 0f, pPos.z + Mathf.Sin(angle) * dist);
                Vector2 resolved = _mall.ResolveWallsXZ(candidate.x, candidate.z, 0.8f, 0f);
                if (!_mall.IsPointInsideMallInterior(resolved.x, resolved.y, -0.5f)) continue;
                float dx = resolved.x - pPos.x;
                float dz = resolved.y - pPos.z;
                if (dx * dx + dz * dz > 16f * 16f)
                {
                    return new Vector3(resolved.x, 0f, resolved.y);
                }
            }

            // Fallback: pick among the closest offscreen mall spawn points to the player
            var pts = _mall.ZombieSpawnPoints;
            if (pts != null && pts.Count > 0)
            {
                int bestIdx = UnityEngine.Random.Range(0, pts.Count);
                float bestScore = float.MaxValue;
                for (int i = 0; i < pts.Count; i++)
                {
                    Vector3 pt = pts[i];
                    float dSq = (pt.x - pPos.x) * (pt.x - pPos.x) + (pt.z - pPos.z) * (pt.z - pPos.z);
                    if (dSq < 15f * 15f) continue;
                    float jittered = dSq * UnityEngine.Random.Range(0.75f, 1.35f);
                    if (jittered < bestScore)
                    {
                        bestScore = jittered;
                        bestIdx = i;
                    }
                }
                return pts[bestIdx];
            }
            return new Vector3(32f, 0f, 0f);
        }

        private int FindFreeSlot()
        {
            for (int i = 0; i < MaxZombies; i++)
                if (!Zombies[i].Alive) return i;
            return -1;
        }

        private void RebuildSpatialHash()
        {
            foreach (var kv in _spatialGrid)
            {
                kv.Value.Clear();
                _listPool.Push(kv.Value);
            }
            _spatialGrid.Clear();

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                long key = CellKey(Zombies[i].Position.x, Zombies[i].Position.z);
                if (!_spatialGrid.TryGetValue(key, out var list))
                {
                    list = _listPool.Count > 0 ? _listPool.Pop() : new List<int>(16);
                    _spatialGrid[key] = list;
                }
                list.Add(i);
            }
        }

        private static long CellKey(float x, float z)
        {
            int cx = Mathf.FloorToInt(x / CellSize);
            int cz = Mathf.FloorToInt(z / CellSize);
            return ((long)cx << 32) ^ (uint)cz;
        }

        private Vector2 ComputeAtriumDiveDir(Vector3 pos, Vector2 moveDir)
        {
            // 1. If on a Circular Rotunda 2F perimeter ring balcony, dive radially inward toward rotunda center!
            if (_mall != null && _mall.Rotundas != null)
            {
                for (int r = 0; r < _mall.Rotundas.Count; r++)
                {
                    var rot = _mall.Rotundas[r];
                    float dx = rot.Center.x - pos.x;
                    float dz = rot.Center.z - pos.z;
                    float distSq = dx * dx + dz * dz;
                    float maxR = rot.Radius + 2.5f;
                    if (distSq <= maxR * maxR && distSq > 1.0f)
                    {
                        Vector2 radIn = new Vector2(dx, dz).normalized;
                        Vector2 mix = radIn * 0.80f + moveDir * 0.20f;
                        return mix.sqrMagnitude > 0.001f ? mix.normalized : radIn;
                    }
                }
            }

            // 2. If on Grand Court 2F mezzanine, dive inward toward central atrium well
            float wellHalf = _mall != null ? _mall.WellHalf : 18.0f;
            float mezOuter = _mall != null ? _mall.MezOuter : 31.0f;
            float ax = Mathf.Abs(pos.x);
            float az = Mathf.Abs(pos.z);
            if (ax <= mezOuter + 1.5f && az <= mezOuter + 1.5f)
            {
                Vector2 inward;
                float edge = wellHalf - 0.8f;
                float span = wellHalf - 0.2f;
                if (ax >= edge && az < span)
                    inward = new Vector2(-Mathf.Sign(pos.x), 0f);
                else if (az >= edge && ax < span)
                    inward = new Vector2(0f, -Mathf.Sign(pos.z));
                else
                {
                    inward = new Vector2(-pos.x, -pos.z);
                    if (inward.sqrMagnitude > 0.001f) inward.Normalize();
                    else inward = Vector2.down;
                }
                Vector2 blended = inward * 0.75f + moveDir * 0.25f;
                return blended.sqrMagnitude > 0.001f ? blended.normalized : inward;
            }

            // 3. Otherwise on a 2F corridor-perimeter balcony walkway: dive inward toward the open corridor centerline!
            Vector2 corridorIn = moveDir.sqrMagnitude > 0.001f ? moveDir.normalized : Vector2.down;
            if (_mall != null)
            {
                // Probe 2.2u left/right/up/down for the drop-off into open Floor 1 well
                Vector2[] dirs = { Vector2.right, Vector2.left, Vector2.up, Vector2.down };
                for (int d = 0; d < dirs.Length; d++)
                {
                    float tx = pos.x + dirs[d].x * 2.4f;
                    float tz = pos.z + dirs[d].y * 2.4f;
                    if (!_mall.IsWalkableOnFloor2(tx, tz) && _mall.IsPointInsideMallInterior(tx, tz, -0.5f))
                    {
                        corridorIn = dirs[d];
                        break;
                    }
                }
            }
            Vector2 cBlend = corridorIn * 0.80f + moveDir * 0.20f;
            return cBlend.sqrMagnitude > 0.001f ? cBlend.normalized : corridorIn;
        }

        private void UpdateZombies(float dt)
        {
            const float zombieGravity = 26f;
            Vector3 pPos = _player.transform.position;
            float floor2Y = _mall != null ? _mall.Floor2Y : 8.8f;
            bool playerOnFloor1 = pPos.y < (floor2Y - 2.0f);
            float shambleFreq = RomeroCfg != null ? RomeroCfg.shamblingFreqScale : 1.65f;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];

                if (z.HitFlash > 0f) z.HitFlash = Mathf.Max(0f, z.HitFlash - dt * 5.5f);
                if (z.StumbleTimer > 0f) z.StumbleTimer = Mathf.Max(0f, z.StumbleTimer - dt);
                if (z.StumbleCooldown > 0f) z.StumbleCooldown = Mathf.Max(0f, z.StumbleCooldown - dt);
                z.WobblePhase += dt * (z.Speed * (z.FallingFrom2F ? 4.8f : shambleFreq));

                // 2-Floor Flow-field steering around mall walls, 2F walkways, rotundas & store doors
                Vector3 toPlayer = pPos - z.Position;
                float distToPlayer = new Vector2(toPlayer.x, toPlayer.z).magnitude;
                bool sameFloor = Mathf.Abs(pPos.y - z.Position.y) < 3.0f;

                Vector2 moveDir;
                if (distToPlayer < 6.5f && sameFloor)
                {
                    moveDir = distToPlayer > 0.01f ? new Vector2(toPlayer.x / distToPlayer, toPlayer.z / distToPlayer) : Vector2.zero;
                }
                else
                {
                    Vector2 flow = _navGrid.SampleFlow(z.Position.x, z.Position.z, z.Position.y);
                    if (flow.sqrMagnitude < 0.01f)
                        moveDir = distToPlayer > 0.01f ? new Vector2(toPlayer.x / distToPlayer, toPlayer.z / distToPlayer) : Vector2.zero;
                    else
                        moveDir = flow;
                }

                // Miniboss heavy juggernaut surge (slow, ominous Romero momentum)
                float speedMult = 1f;
                if (z.IsBoss)
                {
                    z.AbilityTimer -= dt;
                    if (z.AbilityTimer <= 0f)
                    {
                        z.AbilityTimer = 4.6f;
                        z.KnockVel += new Vector3(moveDir.x, 0f, moveDir.y) * 7.5f;
                    }
                }
                else if (z.FallingFrom2F)
                {
                    speedMult = 0.25f;
                }
                else if (z.StumbleTimer > 0f)
                {
                    // Clumsy slowdown while hobbling over a low Floor 1 obstacle
                    speedMult = 0.55f;
                }

                // Lightweight neighbor separation via spatial hash (skip while diving through mid-air!)
                Vector2 sep = z.FallingFrom2F ? Vector2.zero : ComputeSeparation(i, z.Position.x, z.Position.z, z.Radius);

                z.Position.x += (moveDir.x * z.Speed * speedMult + sep.x + z.KnockVel.x) * dt;
                z.Position.z += (moveDir.y * z.Speed * speedMult + sep.y + z.KnockVel.z) * dt;
                float knockDrag = z.FallingFrom2F ? 1.6f : 9f;
                z.KnockVel = Vector3.Lerp(z.KnockVel, Vector3.zero, Mathf.Clamp01(knockDrag * dt));

                // Shambling Romero zombies gently bump & tip Food Court chairs/tables/trash cans without getting stuck!
                if (!z.FallingFrom2F && _mall != null && _mall.PhysicsProps.Count > 0)
                {
                    Vector3 zVel = new Vector3(moveDir.x * z.Speed + z.KnockVel.x, 0f, moveDir.y * z.Speed + z.KnockVel.z);
                    _mall.TryZombieBumpPhysicsProps(z.Position, zVel, z.Radius, z.IsBoss ? 2.2f : 1.0f);
                }

                bool ignoreLowObstacles = !z.IsBoss && z.StumbleTimer > 0f;
                bool ignoreRailings = !z.IsBoss && z.FallingFrom2F;
                Vector2 resolved = _mall.ResolveWallsXZ(
                    z.Position.x,
                    z.Position.z,
                    z.Radius,
                    z.Position.y,
                    ignoreLowObstacles,
                    ignoreRailings,
                    out bool hitLowObstacle,
                    out bool hitRailing);
                z.Position.x = resolved.x;
                z.Position.z = resolved.y;

                // Regular zombies clumsily stumble-clamber over low Floor 1 obstacles (fountain rim & planters)
                if (hitLowObstacle && !z.IsBoss && !z.FallingFrom2F && z.StumbleCooldown <= 0f && z.Position.y < 1.5f)
                {
                    z.StumbleTimer = 0.52f;
                    z.StumbleCooldown = 1.1f;
                    z.VerticalVel = 5.4f;
                }

                // ~1/3 RailingDiver regular zombies dumbly tumble straight over 2F railings & splat on Floor 1 impact!
                if (hitRailing && !z.IsBoss && z.RailingDiver && !z.FallingFrom2F && z.Position.y >= (floor2Y - 1.0f) && playerOnFloor1)
                {
                    z.FallingFrom2F = true;
                    z.StumbleTimer = 0.9f;
                    z.VerticalVel = 3.2f;
                    Vector2 diveDir = ComputeAtriumDiveDir(z.Position, moveDir);
                    z.KnockVel = new Vector3(diveDir.x * 6.8f, 0f, diveDir.y * 6.8f);
                }

                float floorY = _mall.SampleFloorHeight(z.Position.x, z.Position.z, out _, z.Position.y);

                if (z.FallingFrom2F || z.VerticalVel != 0f || z.Position.y > floorY + 0.45f)
                {
                    z.VerticalVel -= zombieGravity * dt;
                    z.Position.y += z.VerticalVel * dt;

                    if (z.Position.y <= floorY)
                    {
                        if (z.FallingFrom2F && floorY < 1.5f)
                        {
                            // Instant cartoon pancake SPLAT death on Floor 1 impact!
                            Vector3 splatPos = new Vector3(z.Position.x, floorY, z.Position.z);
                            int xp = z.Kind == ZombieKind.MallCop ? 10 : 4;
                            float splatScale = z.Scale;

                            z.Alive = false;
                            z.FallingFrom2F = false;
                            z.VerticalVel = 0f;
                            AliveCount = Mathf.Max(0, AliveCount - 1);
                            _stats.Kills++;
                            AudioSynth.Instance?.PlayBigSplat();
                            SpawnSplatDecal(splatPos, splatScale);
                            OnFloor2Splat?.Invoke(splatPos);
                            OnZombieKilled?.Invoke(splatPos, xp, false);
                            continue;
                        }

                        z.Position.y = floorY;
                        z.VerticalVel = 0f;
                        if (z.FallingFrom2F && z.StumbleTimer <= 0f)
                        {
                            z.FallingFrom2F = false;
                        }
                    }
                }
                else
                {
                    z.Position.y = floorY;
                    z.VerticalVel = 0f;
                }

                // Player contact damage (skip if tumbling in mid-air, just rammed by Segway, or on another floor!)
                float contactDist = z.Radius + 0.58f;
                float dy = pPos.y - z.Position.y;
                bool recentlyRammed = (Time.time - _lastRamTimes[i]) < 0.35f;
                if (!z.FallingFrom2F && !recentlyRammed && distToPlayer < contactDist && dy > -1.8f && dy < z.Scale * 1.45f)
                {
                    Vector3 pushDir = new Vector3(pPos.x - z.Position.x, 0f, pPos.z - z.Position.z);
                    if (_player.TryTakeDamage(z.Damage, pushDir, out float thorns))
                    {
                        if (thorns > 0f) DamageZombie(i, thorns, -pushDir.normalized * 8f, false);
                        if (_stats.Character.id == CharacterId.SargeantSlaw)
                        {
                            DamageInRadius(pPos, 5.5f, 18f + thorns, 11f, false);
                        }
                    }
                }
            }
        }

        private Vector2 ComputeSeparation(int selfIdx, float x, float z, float radius)
        {
            int cx = Mathf.FloorToInt(x / CellSize);
            int cz = Mathf.FloorToInt(z / CellSize);
            float sx = 0f, sz = 0f;
            int checkedCount = 0;

            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    long key = ((long)(cx + dx) << 32) ^ (uint)(cz + dz);
                    if (!_spatialGrid.TryGetValue(key, out var list)) continue;
                    for (int k = 0; k < list.Count && checkedCount < 8; k++)
                    {
                        int other = list[k];
                        if (other == selfIdx) continue;
                        checkedCount++;
                        float ox = x - Zombies[other].Position.x;
                        float oz = z - Zombies[other].Position.z;
                        float minDist = radius + Zombies[other].Radius;
                        float dSq = ox * ox + oz * oz;
                        if (dSq > 0.0001f && dSq < minDist * minDist)
                        {
                            float d = Mathf.Sqrt(dSq);
                            float push = (minDist - d) / minDist * 6.5f;
                            sx += (ox / d) * push;
                            sz += (oz / d) * push;
                        }
                    }
                }
            }
            return new Vector2(sx, sz);
        }

        public int FindNearestZombie(Vector3 pos, float maxRange, int excludeIdx = -1)
        {
            int best = -1;
            float bestSq = maxRange * maxRange;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive || i == excludeIdx) continue;
                float dx = Zombies[i].Position.x - pos.x;
                float dz = Zombies[i].Position.z - pos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = i;
                }
            }
            return best;
        }

        public void DamageInRadius(Vector3 center, float radius, float baseDmg, float knockback, bool canProcItems = true)
        {
            float rSq = radius * radius;
            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                float dx = Zombies[i].Position.x - center.x;
                float dz = Zombies[i].Position.z - center.z;
                if (dx * dx + dz * dz <= rSq)
                {
                    Vector3 kb = new Vector3(dx, 0f, dz).normalized * knockback;
                    DamageZombie(i, baseDmg, kb, canProcItems);
                }
            }
        }

        public bool DamageZombie(int idx, float baseDmg, Vector3 knockImpulse, bool canProcItems = true)
        {
            if (idx < 0 || idx >= MaxZombies || !Zombies[idx].Alive) return false;
            ref var z = ref Zombies[idx];

            bool isCrit = UnityEngine.Random.value < _stats.CritChance;
            float mult = _stats.ComputeDamageMultiplier(!_player.IsGrounded, z.IsBoss || z.Kind == ZombieKind.MallCop);
            float dmg = baseDmg * mult * (isCrit ? _stats.CritDamage : 1f);

            z.Hp -= dmg;
            z.HitFlash = 1f;
            float kbResist = z.IsBoss ? 0.15f : (z.Kind == ZombieKind.MallCop ? 0.45f : 1f);
            z.KnockVel += knockImpulse * kbResist * _stats.KnockbackMult;

            // Juicy crimson cartoon blood droplet burst on every hit!
            Vector3 hitOrigin = z.Position + Vector3.up * (0.95f * z.Scale);
            SpawnBloodBurst(hitOrigin, knockImpulse, isCrit ? 7 : 4);
            if (UnityEngine.Random.value < 0.38f)
            {
                SpawnBloodDecal(z.Position, z.Scale * 0.62f);
            }

            // Deep Fryer Oil item proc: explosive AoE splash!
            if (canProcItems && _stats.DeepFryerProcChance > 0f && UnityEngine.Random.value < _stats.DeepFryerProcChance)
            {
                DamageInRadius(z.Position, 3.8f, dmg * 0.65f, 4f, false);
            }

            if (z.Hp <= 0f)
            {
                Vector3 deathPos = z.Position;
                float deathScale = z.Scale;
                bool wasBoss = z.IsBoss;
                string bossName = z.DisplayName;
                int xp = wasBoss ? 45 : (z.Kind == ZombieKind.MallCop ? 10 : 4);

                z.Alive = false;
                AliveCount--;
                _stats.Kills++;
                AudioSynth.Instance?.PlaySplat();

                // Big crimson cartoon blood fountain + lingering floor blood splatter decal on kill!
                SpawnBloodBurst(deathPos + Vector3.up * (0.95f * deathScale), knockImpulse, wasBoss ? 18 : 11);
                SpawnBloodDecal(deathPos, deathScale * (wasBoss ? 1.85f : 1.18f));
                // Satellite comic blood drops around main splatter
                int satellites = wasBoss ? 3 : 2;
                for (int s = 0; s < satellites; s++)
                {
                    float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                    float dist = UnityEngine.Random.Range(0.45f, 1.15f) * deathScale;
                    SpawnBloodDecal(deathPos + new Vector3(Mathf.Cos(ang) * dist, 0f, Mathf.Sin(ang) * dist), deathScale * UnityEngine.Random.Range(0.32f, 0.52f));
                }

                // Overclocked Microwave chain-lightning proc on kill!
                if (canProcItems && _stats.MicrowaveChainChance > 0f && UnityEngine.Random.value < _stats.MicrowaveChainChance)
                {
                    DamageInRadius(deathPos, 6.5f, dmg * 1.1f, 5f, false);
                }

                if (wasBoss)
                {
                    if (ActiveBossIndex == idx)
                    {
                        ActiveBossIndex = -1;
                        for (int b = 0; b < MaxZombies; b++)
                        {
                            if (Zombies[b].Alive && Zombies[b].IsBoss)
                            {
                                ActiveBossIndex = b;
                                break;
                            }
                        }
                    }
                    _stats.MinibossKills++;
                    OnBossCrateDropped?.Invoke(deathPos, bossName);
                }
                OnZombieKilled?.Invoke(deathPos, xp, wasBoss);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Mall Cop Segway ramming hook: knocks back zombies hit at speed and deals small damage
        /// (per-zombie cooldown, never kills minibosses outright, no damage to player).
        /// </summary>
        public int ApplySegwayRam(
            Vector3 segwayPos,
            Vector3 moveDir,
            float speed,
            float radius,
            float damage,
            float knockback,
            float perZombieCooldown)
        {
            if (_player == null || _stats == null) return 0;
            float now = Time.time;
            Vector3 flatDir = new Vector3(moveDir.x, 0f, moveDir.z);
            if (flatDir.sqrMagnitude > 0.001f) flatDir.Normalize();
            float speedBonus = Mathf.Clamp(speed / 12f, 0.85f, 1.65f);
            int hits = 0;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];
                if (z.FallingFrom2F) continue;
                if (now - _lastRamTimes[i] < perZombieCooldown) continue;
                if (Mathf.Abs(z.Position.y - segwayPos.y) > 1.85f) continue;

                float dx = z.Position.x - segwayPos.x;
                float dz = z.Position.z - segwayPos.z;
                float hitR = z.Radius + radius;
                float dSq = dx * dx + dz * dz;
                if (dSq > hitR * hitR) continue;

                _lastRamTimes[i] = now;
                hits++;

                Vector3 away = dSq > 0.0004f ? new Vector3(dx, 0f, dz).normalized : flatDir;
                Vector3 impulseDir = (flatDir * 0.65f + away * 0.35f);
                if (impulseDir.sqrMagnitude < 0.001f) impulseDir = away;
                impulseDir.Normalize();
                Vector3 knockImpulse = impulseDir * (knockback * speedBonus);

                if (z.IsBoss)
                {
                    // Never kill bosses outright from Segway ramming; chip safely & nudge
                    float safeChip = Mathf.Max(0f, Mathf.Min(damage * 0.45f, z.Hp - 1f));
                    z.Hp -= safeChip;
                    z.HitFlash = 0.65f;
                    z.KnockVel += knockImpulse * 0.25f;
                    SpawnBloodBurst(z.Position + Vector3.up * 1.4f, knockImpulse, 5);
                }
                else
                {
                    DamageZombie(i, damage, knockImpulse, canProcItems: false);
                }
            }

            return hits;
        }

        private void SpawnBloodBurst(Vector3 origin, Vector3 impulseDir, int count)
        {
            Vector3 bias = new Vector3(impulseDir.x, 0f, impulseDir.z);
            if (bias.sqrMagnitude > 0.01f) bias = bias.normalized * 4.5f;
            else bias = Vector3.zero;

            int spawned = 0;
            for (int i = 0; i < MaxBloodParticles && spawned < count; i++)
            {
                if (_bloodParticles[i].Active) continue;
                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                float horiz = UnityEngine.Random.Range(1.8f, 6.4f);
                Vector3 vel = bias + new Vector3(Mathf.Cos(ang) * horiz, UnityEngine.Random.Range(2.8f, 6.8f), Mathf.Sin(ang) * horiz);
                float tone = UnityEngine.Random.value;
                Color bloodCol = tone < 0.45f
                    ? new Color(0.88f, 0.08f, 0.14f)   // Vivid comic crimson
                    : (tone < 0.80f ? new Color(0.74f, 0.05f, 0.10f) : new Color(0.96f, 0.18f, 0.20f)); // Scarlet highlight
                float life = UnityEngine.Random.Range(0.28f, 0.56f);
                _bloodParticles[i] = new BloodParticle
                {
                    Active = true,
                    Position = origin,
                    Velocity = vel,
                    Scale = UnityEngine.Random.Range(0.14f, 0.28f),
                    Life = life,
                    MaxLife = life,
                    Color = bloodCol
                };
                spawned++;
            }
        }

        private void SpawnBloodDecal(Vector3 pos, float sizeScale)
        {
            float floorY = _mall != null ? _mall.SampleFloorHeight(pos.x, pos.z, out _, pos.y) : pos.y;
            float baseR = Mathf.Clamp(sizeScale * UnityEngine.Random.Range(0.76f, 1.16f), 0.42f, 2.20f);
            float targetY = floorY + 0.022f;

            // Merge into an existing nearby puddle within ~2.2u on the same floor to grow glossy crimson pools!
            int mergeIdx = -1;
            float bestDistSq = BloodMergeRadius * BloodMergeRadius;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                if (Mathf.Abs(_bloodDecals[i].Position.y - targetY) > 0.85f) continue;
                float dx = _bloodDecals[i].Position.x - pos.x;
                float dz = _bloodDecals[i].Position.z - pos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq <= bestDistSq)
                {
                    bestDistSq = dSq;
                    mergeIdx = i;
                }
            }

            if (mergeIdx >= 0)
            {
                ref var existing = ref _bloodDecals[mergeIdx];
                float curR = existing.TargetRadius;
                float grown = Mathf.Sqrt(curR * curR + baseR * baseR * 0.68f);
                existing.TargetRadius = Mathf.Min(BloodMaxPuddleRadius, Mathf.Max(curR + 0.14f, grown));
                existing.MergeCount++;
                // Gently shift puddle center toward fresh splatter & deepen its glossy dark-crimson tone
                existing.Position = new Vector3(
                    Mathf.Lerp(existing.Position.x, pos.x, 0.12f),
                    targetY,
                    Mathf.Lerp(existing.Position.z, pos.z, 0.12f));
                float deepFrac = Mathf.Clamp01(existing.MergeCount / 8f);
                existing.Color = Color.Lerp(existing.Color, new Color(0.46f, 0.025f, 0.055f, 1f), deepFrac * 0.35f);
                _totalBloodDecalsSpawned++;
                return;
            }

            // Allocate an unused slot first; if completely full, recycle the smallest tiny droplet
            int slot = -1;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                int cand = (_bloodDecalCursor + i) % MaxBloodDecals;
                if (!_bloodDecals[cand].Active)
                {
                    slot = cand;
                    break;
                }
            }
            if (slot < 0)
            {
                slot = _bloodDecalCursor;
                float smallestR = float.MaxValue;
                for (int i = 0; i < MaxBloodDecals; i++)
                {
                    if (_bloodDecals[i].TargetRadius < smallestR)
                    {
                        smallestR = _bloodDecals[i].TargetRadius;
                        slot = i;
                    }
                }
            }

            float tint = UnityEngine.Random.Range(-0.05f, 0.06f);
            _bloodDecals[slot] = new BloodDecal
            {
                Active = true,
                Position = new Vector3(pos.x, targetY, pos.z),
                Radius = baseR * 0.55f,
                TargetRadius = baseR,
                Aspect = UnityEngine.Random.Range(0.78f, 1.18f),
                Age = 0f,
                Yaw = UnityEngine.Random.Range(0f, 360f),
                MergeCount = 0,
                Color = new Color(
                    Mathf.Clamp01(0.68f + tint),
                    Mathf.Clamp01(0.04f + Mathf.Max(0f, tint * 0.18f)),
                    Mathf.Clamp01(0.08f + Mathf.Max(0f, tint * 0.18f)),
                    1f)
            };
            _bloodDecalCursor = (slot + 1) % MaxBloodDecals;
            _totalBloodDecalsSpawned++;
        }

        private void UpdateBloodVfx(float dt)
        {
            for (int i = 0; i < MaxBloodParticles; i++)
            {
                if (!_bloodParticles[i].Active) continue;
                ref var bp = ref _bloodParticles[i];
                bp.Life -= dt;
                if (bp.Life <= 0f) { bp.Active = false; continue; }
                bp.Velocity.y -= 21.0f * dt;
                bp.Position += bp.Velocity * dt;
                float floorY = _mall != null ? _mall.SampleFloorHeight(bp.Position.x, bp.Position.z, out _, bp.Position.y) : 0f;
                if (bp.Position.y <= floorY + 0.05f)
                {
                    bp.Position.y = floorY + 0.05f;
                    bp.Velocity.x *= 0.35f;
                    bp.Velocity.z *= 0.35f;
                    bp.Velocity.y = 0f;
                }
            }

            // Persistent blood puddles NEVER fade out during a run — only smoothly expand when merged!
            float growAlpha = Mathf.Clamp01(dt * 8.5f);
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                ref var bd = ref _bloodDecals[i];
                bd.Age += dt;
                if (bd.Radius < bd.TargetRadius)
                {
                    bd.Radius = Mathf.Lerp(bd.Radius, bd.TargetRadius, growAlpha);
                }
            }
        }

        private void SpawnSplatDecal(Vector3 pos, float zombieScale)
        {
            float tint = UnityEngine.Random.Range(-0.04f, 0.05f);
            _splats[_splatWriteCursor] = new SplatDecal
            {
                Active = true,
                Position = new Vector3(pos.x, pos.y + 0.03f, pos.z),
                Scale = Mathf.Max(0.95f, zombieScale * 1.48f),
                Age = 0f,
                Lifetime = 7.0f,
                Yaw = UnityEngine.Random.Range(0f, 360f),
                Color = new Color(
                    Mathf.Clamp01(0.36f + tint),
                    Mathf.Clamp01(0.58f + tint * 0.6f),
                    0.22f,
                    1f)
            };
            _splatWriteCursor = (_splatWriteCursor + 1) % MaxSplats;
        }

        private void UpdateSplats(float dt)
        {
            for (int i = 0; i < MaxSplats; i++)
            {
                if (!_splats[i].Active) continue;
                _splats[i].Age += dt;
                if (_splats[i].Age >= _splats[i].Lifetime)
                {
                    _splats[i].Active = false;
                }
            }
        }

        private void FlushZombieBatch(int batch)
        {
            if (batch <= 0 || _zombieMesh == null) return;

            var rpBody = new RenderParams(_instancedMat) { matProps = _bodyMpb };
            _bodyMpb.SetVectorArray("_BaseColor", _bodyColors);
            Graphics.RenderMeshInstanced(rpBody, _zombieMesh, 0, _bodyMatrices, batch);
        }

        private void FlushBossBatch(int batch)
        {
            if (batch <= 0) return;
            Mesh bossMesh = _bossZombieMesh != null ? _bossZombieMesh : _zombieMesh;
            if (bossMesh == null) return;

            var rpBoss = new RenderParams(_instancedMat) { matProps = _bossMpb };
            _bossMpb.SetVectorArray("_BaseColor", _bossColors);
            Graphics.RenderMeshInstanced(rpBoss, bossMesh, 0, _bossMatrices, batch);
        }

        private void RenderInstancedHorde()
        {
            int batch = 0;
            int bossBatch = 0;
            Vector3 pPos = _player.transform.position;
            Color regularSkin = new Color(0.46f, 0.66f, 0.40f); // Zombieville 3D sage-olive undead tint
            Color bossSkin = new Color(0.42f, 0.62f, 0.36f);

            float swayAmp = RomeroCfg != null ? RomeroCfg.shamblingSwayDeg : 16f;
            float leanAmp = RomeroCfg != null ? RomeroCfg.shamblingForwardLeanDeg : 14f;
            float dragBobAmp = RomeroCfg != null ? RomeroCfg.shamblingDragBob : 0.10f;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];

                // George A. Romero shambling lurch: heavy asymmetric side-to-side sway, hunched lean & uneven dead-leg drag bob
                float sinW = Mathf.Sin(z.WobblePhase);
                float dragWave = Mathf.Sin(z.WobblePhase * 2f + 0.6f);
                float shambleRoll = sinW * swayAmp + dragWave * 4.2f;
                float shamblePitch = leanAmp + Mathf.Sin(z.WobblePhase * 2f) * 4.5f;
                float dragBob = Mathf.Pow(Mathf.Abs(sinW), 1.6f) * dragBobAmp * z.Scale;

                Vector3 look = pPos - z.Position;
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;

                Quaternion rot;
                Vector3 rootPos;

                if (z.FallingFrom2F)
                {
                    // Wild head-over-heels cartoon tumble while plummeting off a 2F balcony railing!
                    float tumblePitch = z.WobblePhase * 125f;
                    float tumbleRoll = Mathf.Sin(z.WobblePhase * 1.35f) * 38f;
                    rot = Quaternion.Euler(tumblePitch, yaw, tumbleRoll);
                    Vector3 pivot = z.Position + new Vector3(0f, 0.95f * z.Scale, 0f);
                    rootPos = pivot - rot * new Vector3(0f, 0.95f * z.Scale, 0f);
                }
                else if (z.StumbleTimer > 0f)
                {
                    // Clumsy forward-pitch wobble while hobbling over low Floor 1 walls
                    float stumbleFrac = Mathf.Clamp01(z.StumbleTimer / 0.52f);
                    float pitch = 28f * Mathf.Sin(stumbleFrac * Mathf.PI) + 12f * stumbleFrac;
                    float stumbleRoll = Mathf.Sin(z.WobblePhase * 2.1f) * 24f;
                    rot = Quaternion.Euler(pitch, yaw, stumbleRoll);
                    rootPos = z.Position + new Vector3(0f, dragBob * 0.5f, 0f);
                }
                else
                {
                    rot = Quaternion.Euler(shamblePitch, yaw, shambleRoll);
                    rootPos = z.Position + new Vector3(0f, dragBob, 0f);
                }

                Vector3 unitScale = Vector3.one * z.Scale;
                Color baseTint = Color.Lerp(z.IsBoss ? bossSkin : regularSkin, z.BodyColor, z.IsBoss ? 0.55f : 0.42f);
                Color finalCol = Color.Lerp(baseTint, Color.white, z.HitFlash);

                if (z.IsBoss)
                {
                    _bossMatrices[bossBatch] = Matrix4x4.TRS(rootPos, rot, unitScale);
                    _bossColors[bossBatch] = finalCol;
                    bossBatch++;
                    if (bossBatch >= _bossMatrices.Length)
                    {
                        FlushBossBatch(bossBatch);
                        bossBatch = 0;
                    }
                }
                else
                {
                    _bodyMatrices[batch] = Matrix4x4.TRS(rootPos, rot, unitScale);
                    _bodyColors[batch] = finalCol;
                    batch++;
                    if (batch >= 1023)
                    {
                        FlushZombieBatch(batch);
                        batch = 0;
                    }
                }
            }

            // Render packed banging hordes visibly pressing & slamming across all 4 full-width 24u Glass Doors
            if (_mall != null && _mall.GlassDoors != null && _bangingHorde.Count > 0)
            {
                float t = Time.time;
                for (int i = 0; i < _bangingHorde.Count; i++)
                {
                    var b = _bangingHorde[i];
                    if (b.DoorIndex < 0 || b.DoorIndex >= _mall.GlassDoors.Count) continue;
                    var door = _mall.GlassDoors[b.DoorIndex];
                    if (door.IsOpen) continue;

                    float wave = Mathf.Sin(t * b.Speed + b.Phase);
                    float slam = Mathf.Pow(Mathf.Max(0f, wave), 4f);
                    float lunge = slam * 0.44f;
                    float hop = Mathf.Abs(wave) * 0.10f * b.Scale;
                    float yaw = Mathf.Atan2(door.InwardNormal.x, door.InwardNormal.z) * Mathf.Rad2Deg;
                    float pitchLean = 10f + slam * 20f;
                    float rollWobble = Mathf.Sin(t * (b.Speed * 1.15f) + b.Phase) * 14f;
                    Quaternion rot = Quaternion.Euler(pitchLean, yaw, rollWobble);

                    Vector3 pos = b.BasePos + door.InwardNormal * lunge + new Vector3(0f, hop, 0f);
                    _bodyMatrices[batch] = Matrix4x4.TRS(pos, rot, Vector3.one * b.Scale);
                    _bodyColors[batch] = Color.Lerp(regularSkin, b.BodyColor, 0.42f);
                    batch++;
                    if (batch >= 1023)
                    {
                        FlushZombieBatch(batch);
                        batch = 0;
                    }
                }
            }

            if (batch > 0)
            {
                FlushZombieBatch(batch);
            }
            if (bossBatch > 0)
            {
                FlushBossBatch(bossBatch);
            }

            // Render pooled Floor 1 olive-green 2F railing pancake splat decals (~7s fade)
            int splatBatch = 0;
            for (int i = 0; i < MaxSplats; i++)
            {
                if (!_splats[i].Active) continue;
                ref var s = ref _splats[i];

                float lifeFrac = Mathf.Clamp01(s.Age / Mathf.Max(0.01f, s.Lifetime));
                float pop = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(s.Age / 0.12f));
                float fade = lifeFrac < 0.72f ? 1f : Mathf.Clamp01(1f - (lifeFrac - 0.72f) / 0.28f);
                float radiusScale = s.Scale * pop * Mathf.Lerp(0.15f, 1f, fade);

                _splatMatrices[splatBatch] = Matrix4x4.TRS(
                    s.Position,
                    Quaternion.Euler(0f, s.Yaw, 0f),
                    new Vector3(radiusScale, 0.024f, radiusScale * 0.86f));

                Color fadeCol = Color.Lerp(new Color(0.24f, 0.34f, 0.18f, fade), s.Color, fade);
                fadeCol.a = fade;
                _splatColors[splatBatch] = fadeCol;
                splatBatch++;
            }

            if (splatBatch > 0 && _splatMesh != null)
            {
                var rpSplat = new RenderParams(_instancedMat) { matProps = _splatMpb };
                _splatMpb.SetVectorArray("_BaseColor", _splatColors);
                Graphics.RenderMeshInstanced(rpSplat, _splatMesh, 0, _splatMatrices, splatBatch);
            }

            // Render persistent glossy crimson blood puddles (wet dark-crimson core + crimson rim, zero auto-fade!)
            int bloodDecalBatch = 0;
            Material bloodMat = _bloodDecalMat != null ? _bloodDecalMat : _instancedMat;
            for (int i = 0; i < MaxBloodDecals; i++)
            {
                if (!_bloodDecals[i].Active) continue;
                ref var bd = ref _bloodDecals[i];

                float pop = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(bd.Age / 0.08f));
                float sx = bd.Radius * pop;
                float sz = bd.Radius * bd.Aspect * pop;
                Quaternion rot = Quaternion.Euler(0f, bd.Yaw, 0f);

                // Outer richer crimson rim
                _bloodDecalMatrices[bloodDecalBatch] = Matrix4x4.TRS(
                    bd.Position,
                    rot,
                    new Vector3(sx, 0.018f, sz));
                _bloodDecalColors[bloodDecalBatch] = bd.Color;
                bloodDecalBatch++;

                // Glossy wet dark-crimson inner core (grows deeper as nearby kills merge into the puddle!)
                if (bd.Radius >= 0.62f && bloodDecalBatch < 1023)
                {
                    float coreScale = Mathf.Lerp(0.56f, 0.76f, Mathf.Clamp01(bd.MergeCount / 6f));
                    _bloodDecalMatrices[bloodDecalBatch] = Matrix4x4.TRS(
                        bd.Position + new Vector3(0f, 0.005f, 0f),
                        rot,
                        new Vector3(sx * coreScale, 0.018f, sz * coreScale));
                    _bloodDecalColors[bloodDecalBatch] = new Color(0.34f, 0.015f, 0.035f, 1f);
                    bloodDecalBatch++;
                }

                if (bloodDecalBatch >= 1021 && _splatMesh != null)
                {
                    var rpFlush = new RenderParams(bloodMat) { matProps = _bloodDecalMpb };
                    _bloodDecalMpb.SetVectorArray("_BaseColor", _bloodDecalColors);
                    Graphics.RenderMeshInstanced(rpFlush, _splatMesh, 0, _bloodDecalMatrices, bloodDecalBatch);
                    bloodDecalBatch = 0;
                }
            }

            if (bloodDecalBatch > 0 && _splatMesh != null)
            {
                var rpBlood = new RenderParams(bloodMat) { matProps = _bloodDecalMpb };
                _bloodDecalMpb.SetVectorArray("_BaseColor", _bloodDecalColors);
                Graphics.RenderMeshInstanced(rpBlood, _splatMesh, 0, _bloodDecalMatrices, bloodDecalBatch);
            }

            // Render airborne juicy crimson cartoon blood droplet bursts
            int bloodPartBatch = 0;
            for (int i = 0; i < MaxBloodParticles; i++)
            {
                if (!_bloodParticles[i].Active) continue;
                ref var bp = ref _bloodParticles[i];
                float frac = Mathf.Clamp01(bp.Life / Mathf.Max(0.01f, bp.MaxLife));
                float s = bp.Scale * Mathf.Lerp(0.35f, 1.0f, frac);
                _bloodPartMatrices[bloodPartBatch] = Matrix4x4.TRS(
                    bp.Position,
                    Quaternion.Euler(Time.time * 420f + i * 31f, Time.time * 360f + i * 19f, 0f),
                    new Vector3(s, s, s));
                _bloodPartColors[bloodPartBatch] = bp.Color;
                bloodPartBatch++;
            }

            if (bloodPartBatch > 0 && _cubeMesh != null)
            {
                var rpBp = new RenderParams(_instancedMat) { matProps = _bloodPartMpb };
                _bloodPartMpb.SetVectorArray("_BaseColor", _bloodPartColors);
                Graphics.RenderMeshInstanced(rpBp, _cubeMesh, 0, _bloodPartMatrices, bloodPartBatch);
            }
        }
    }
}

