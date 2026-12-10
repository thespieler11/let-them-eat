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
        public const int MaxZombies = 1000;
        public readonly ZombieUnit[] Zombies = new ZombieUnit[MaxZombies];
        public int AliveCount { get; private set; }
        public int ActiveBossIndex { get; private set; } = -1;

        public event Action<Vector3, int, bool> OnZombieKilled; // pos, xpValue, isBoss
        public event Action<Vector3, string> OnBossCrateDropped;
        public event Action<string> OnAnnouncement;

        private MallGenerator _mall;
        private MallNavGrid _navGrid;
        private PlayerController _player;
        private RunStats _stats;

        // GPU Instancing buffers (1023 max per batch in Unity)
        private Mesh _cubeMesh;
        private Material _instancedMat;
        private readonly Matrix4x4[] _bodyMatrices = new Matrix4x4[1023];
        private readonly Matrix4x4[] _headMatrices = new Matrix4x4[1023];
        private readonly Vector4[] _bodyColors = new Vector4[1023];
        private readonly Vector4[] _headColors = new Vector4[1023];
        private MaterialPropertyBlock _bodyMpb;
        private MaterialPropertyBlock _headMpb;

        // Spatial Hash Grid for O(1) neighbor separation & projectile hit queries
        private const float CellSize = 3.0f;
        private readonly Dictionary<long, List<int>> _spatialGrid = new Dictionary<long, List<int>>(512);
        private readonly Stack<List<int>> _listPool = new Stack<List<int>>(512);

        private float _spawnAccum;
        private float _flowRefreshTimer;
        private float _bossTimer = 45f;
        private float _swarmTimer = 60f;
        private int _bossCycle;

        public void Initialize(MallGenerator mall, PlayerController player, RunStats stats)
        {
            _mall = mall;
            _player = player;
            _stats = stats;
            _navGrid = new MallNavGrid(mall, 2.0f);
            _navGrid.RebuildFlowField(player.transform.position);

            for (int i = 0; i < MaxZombies; i++) Zombies[i].Alive = false;
            AliveCount = 0;
            ActiveBossIndex = -1;
            _spawnAccum = 0f;
            _bossTimer = 42f;
            _swarmTimer = 55f;
            _bossCycle = 0;

            EnsureRenderResources();

            // Immediate starter pack so action starts within 1 second!
            SpawnWaveBurst(28, false);
        }

        private void EnsureRenderResources()
        {
            if (_cubeMesh != null) return;
            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _instancedMat = new Material(shader);
            _instancedMat.enableInstancing = true;
            _bodyMpb = new MaterialPropertyBlock();
            _headMpb = new MaterialPropertyBlock();
        }

        public void Tick(float dt)
        {
            if (_player == null || _stats == null) return;

            // Refresh BFS Flow-Field ~5 times per second so zombies pour around corners & into store doors!
            _flowRefreshTimer -= dt;
            if (_flowRefreshTimer <= 0f)
            {
                _flowRefreshTimer = 0.22f;
                _navGrid.RebuildFlowField(_player.transform.position);
            }

            // Escalating Horde Spawner (ramps from ~35 zombies up to 500+!)
            float mins = _stats.ElapsedTime / 60f;
            int targetCap = Mathf.Min(MaxZombies - 20, Mathf.RoundToInt(48 + mins * 85f));
            float spawnRate = 5.5f + mins * 7.5f;
            if (AliveCount < targetCap)
            {
                _spawnAccum += spawnRate * dt;
                while (_spawnAccum >= 1f && AliveCount < targetCap)
                {
                    _spawnAccum -= 1f;
                    SpawnSingleRegular(mins);
                }
            }

            // Periodic "BLACK FRIDAY RUSH!" Swarm Waves
            _swarmTimer -= dt;
            if (_swarmTimer <= 0f)
            {
                _swarmTimer = 55f;
                int burst = Mathf.Min(90, 35 + Mathf.RoundToInt(mins * 18f));
                SpawnWaveBurst(burst, true);
                OnAnnouncement?.Invoke("BLACK FRIDAY RUSH! MASSIVE HORDE INCOMING!");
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
            RenderInstancedHorde();
        }

        private void SpawnWaveBurst(int count, bool fastBias)
        {
            float mins = _stats.ElapsedTime / 60f;
            for (int i = 0; i < count && AliveCount < MaxZombies - 5; i++)
            {
                SpawnSingleRegular(mins, fastBias);
            }
        }

        private void SpawnSingleRegular(float mins, bool fastBias = false)
        {
            int slot = FindFreeSlot();
            if (slot < 0) return;

            Vector3 spawnPos = PickSpawnPosition();
            float r = UnityEngine.Random.value;
            ZombieKind kind = ZombieKind.Shambler;
            if (fastBias && r < 0.45f) kind = ZombieKind.Jogger;
            else if (r < 0.20f) kind = ZombieKind.Jogger;
            else if (r < 0.34f && mins > 0.4f) kind = ZombieKind.MallCop;
            else if (r < 0.48f) kind = ZombieKind.AnkleBiter;

            float hpScale = 1f + mins * 0.42f;
            var z = new ZombieUnit
            {
                Alive = true,
                Kind = kind,
                IsBoss = false,
                Position = spawnPos,
                WobblePhase = UnityEngine.Random.value * 6.28f
            };

            switch (kind)
            {
                case ZombieKind.Shambler:
                    z.MaxHp = 26f * hpScale; z.Speed = 4.5f; z.Radius = 0.52f; z.Damage = 10f; z.Scale = 1.0f;
                    z.BodyColor = new Color(0.28f, 0.72f, 0.34f);
                    break;
                case ZombieKind.Jogger:
                    z.MaxHp = 18f * hpScale; z.Speed = 7.4f; z.Radius = 0.45f; z.Damage = 8f; z.Scale = 0.92f;
                    z.BodyColor = new Color(0.95f, 0.26f, 0.62f); // neon 90s tracksuit!
                    break;
                case ZombieKind.MallCop:
                    z.MaxHp = 78f * hpScale; z.Speed = 3.8f; z.Radius = 0.72f; z.Damage = 16f; z.Scale = 1.32f;
                    z.BodyColor = new Color(0.22f, 0.42f, 0.85f);
                    break;
                case ZombieKind.AnkleBiter:
                    z.MaxHp = 14f * hpScale; z.Speed = 6.8f; z.Radius = 0.38f; z.Damage = 7f; z.Scale = 0.68f;
                    z.BodyColor = new Color(0.62f, 0.95f, 0.24f);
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
                z.MaxHp = 620f * hpScale; z.Speed = 4.6f; z.Radius = 1.45f; z.Damage = 24f; z.Scale = 2.45f;
                z.BodyColor = new Color(0.96f, 0.42f, 0.16f);
            }
            else if (pick == 1)
            {
                z.Kind = ZombieKind.BossManagerKaren;
                z.DisplayName = "MANAGER KAREN — Mega-Screamer";
                z.MaxHp = 520f * hpScale; z.Speed = 6.2f; z.Radius = 1.25f; z.Damage = 20f; z.Scale = 2.20f;
                z.BodyColor = new Color(0.92f, 0.18f, 0.78f);
            }
            else
            {
                z.Kind = ZombieKind.BossJanitorJuggernaut;
                z.DisplayName = "JANITOR JUGGERNAUT — Floor Buffer";
                z.MaxHp = 840f * hpScale; z.Speed = 4.1f; z.Radius = 1.55f; z.Damage = 28f; z.Scale = 2.60f;
                z.BodyColor = new Color(0.20f, 0.80f, 0.76f);
            }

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
            const int ambushCount = 24;

            for (int i = 0; i < ambushCount && AliveCount < MaxZombies - 2; i++)
            {
                int slot = FindFreeSlot();
                if (slot < 0) break;

                float angle = (i / (float)ambushCount) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float dist = UnityEngine.Random.Range(5.5f, 11.5f);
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

                switch (kind)
                {
                    case ZombieKind.MallCop:
                        z.MaxHp = 78f * hpScale; z.Speed = 4.3f; z.Radius = 0.72f; z.Damage = 16f; z.Scale = 1.32f;
                        z.BodyColor = new Color(0.22f, 0.42f, 0.85f);
                        break;
                    case ZombieKind.Jogger:
                        z.MaxHp = 18f * hpScale; z.Speed = 8.1f; z.Radius = 0.45f; z.Damage = 8f; z.Scale = 0.92f;
                        z.BodyColor = new Color(0.95f, 0.26f, 0.62f);
                        break;
                    default:
                        z.MaxHp = 14f * hpScale; z.Speed = 7.4f; z.Radius = 0.38f; z.Damage = 7f; z.Scale = 0.68f;
                        z.BodyColor = new Color(0.62f, 0.95f, 0.24f);
                        break;
                }

                z.Hp = z.MaxHp;
                Zombies[slot] = z;
                AliveCount++;
            }

            float bossAngle = UnityEngine.Random.value * Mathf.PI * 2f;
            Vector2 bossXZ = _mall.ResolveWallsXZ(
                center.x + Mathf.Cos(bossAngle) * 7.5f,
                center.z + Mathf.Sin(bossAngle) * 7.5f,
                1.5f,
                center.y);
            float bossY = _mall.SampleFloorHeight(bossXZ.x, bossXZ.y, out _, center.y);
            Vector3 bossPos = new Vector3(bossXZ.x, bossY, bossXZ.y);

            SpawnNextMiniboss(mins, bossPos, false);
            string label = string.IsNullOrEmpty(storeName) ? "ANCHOR STORE" : storeName.ToUpper();
            OnAnnouncement?.Invoke($"ANCHOR STORE AMBUSH AT {label}! 24 ELITES + MINIBOSS INCOMING!");
        }

        private Vector3 PickSpawnPosition()
        {
            Vector3 pPos = _player.transform.position;
            // Pick a ring around the player OR a distant mall concourse spawn point
            for (int tries = 0; tries < 8; tries++)
            {
                float angle = UnityEngine.Random.value * Mathf.PI * 2f;
                float dist = UnityEngine.Random.Range(20f, 34f);
                Vector3 candidate = new Vector3(pPos.x + Mathf.Cos(angle) * dist, 0f, pPos.z + Mathf.Sin(angle) * dist);
                Vector2 resolved = _mall.ResolveWallsXZ(candidate.x, candidate.z, 0.8f);
                if ((new Vector2(resolved.x - pPos.x, resolved.y - pPos.z)).sqrMagnitude > 14f * 14f)
                {
                    return new Vector3(resolved.x, 0f, resolved.y);
                }
            }
            var pts = _mall.ZombieSpawnPoints;
            return pts.Count > 0 ? pts[UnityEngine.Random.Range(0, pts.Count)] : new Vector3(24f, 0f, 0f);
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

        private void UpdateZombies(float dt)
        {
            Vector3 pPos = _player.transform.position;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];

                if (z.HitFlash > 0f) z.HitFlash = Mathf.Max(0f, z.HitFlash - dt * 5.5f);
                z.WobblePhase += dt * (z.Speed * 2.2f);

                // Flow-field steering around mall walls & into store doors + direct pursuit when close
                Vector3 toPlayer = pPos - z.Position;
                float distToPlayer = new Vector2(toPlayer.x, toPlayer.z).magnitude;

                Vector2 moveDir;
                if (distToPlayer < 6.5f)
                {
                    moveDir = distToPlayer > 0.01f ? new Vector2(toPlayer.x / distToPlayer, toPlayer.z / distToPlayer) : Vector2.zero;
                }
                else
                {
                    Vector2 flow = _navGrid.SampleFlow(z.Position.x, z.Position.z);
                    if (flow.sqrMagnitude < 0.01f)
                        moveDir = distToPlayer > 0.01f ? new Vector2(toPlayer.x / distToPlayer, toPlayer.z / distToPlayer) : Vector2.zero;
                    else
                        moveDir = flow;
                }

                // Miniboss special burst lunge!
                float speedMult = 1f;
                if (z.IsBoss)
                {
                    z.AbilityTimer -= dt;
                    if (z.AbilityTimer <= 0f)
                    {
                        z.AbilityTimer = 4.2f;
                        z.KnockVel += new Vector3(moveDir.x, 0f, moveDir.y) * 14f;
                    }
                }

                // Lightweight neighbor separation via spatial hash (keeps 500+ zombies looking like a real teeming crowd!)
                Vector2 sep = ComputeSeparation(i, z.Position.x, z.Position.z, z.Radius);

                z.Position.x += (moveDir.x * z.Speed * speedMult + sep.x + z.KnockVel.x) * dt;
                z.Position.z += (moveDir.y * z.Speed * speedMult + sep.y + z.KnockVel.z) * dt;
                z.KnockVel = Vector3.Lerp(z.KnockVel, Vector3.zero, Mathf.Clamp01(9f * dt));

                Vector2 resolved = _mall.ResolveWallsXZ(z.Position.x, z.Position.z, z.Radius, z.Position.y);
                z.Position.x = resolved.x;
                z.Position.z = resolved.y;
                z.Position.y = _mall.SampleFloorHeight(z.Position.x, z.Position.z, out _, z.Position.y);

                // Player contact damage (skip if player jumped cleanly OVER the zombie's head or is on a different floor!)
                float contactDist = z.Radius + 0.58f;
                float dy = pPos.y - z.Position.y;
                if (distToPlayer < contactDist && dy > -1.8f && dy < z.Scale * 1.45f)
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

            // Deep Fryer Oil item proc: explosive AoE splash!
            if (canProcItems && _stats.DeepFryerProcChance > 0f && UnityEngine.Random.value < _stats.DeepFryerProcChance)
            {
                DamageInRadius(z.Position, 3.8f, dmg * 0.65f, 4f, false);
            }

            if (z.Hp <= 0f)
            {
                Vector3 deathPos = z.Position;
                bool wasBoss = z.IsBoss;
                string bossName = z.DisplayName;
                int xp = wasBoss ? 45 : (z.Kind == ZombieKind.MallCop ? 10 : 4);

                z.Alive = false;
                AliveCount--;
                _stats.Kills++;
                AudioSynth.Instance?.PlaySplat();

                // Vampire Smoothie sustain
                if (_stats.VampireHealPerKills > 0)
                {
                    _stats.VampireKillCounter++;
                    if (_stats.VampireKillCounter >= 8)
                    {
                        _stats.VampireKillCounter = 0;
                        _stats.CurrentHp = Mathf.Min(_stats.MaxHp, _stats.CurrentHp + _stats.VampireHealPerKills);
                    }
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

        private void RenderInstancedHorde()
        {
            if (AliveCount <= 0) return;

            int batch = 0;
            Vector3 pPos = _player.transform.position;

            for (int i = 0; i < MaxZombies; i++)
            {
                if (!Zombies[i].Alive) continue;
                ref var z = ref Zombies[i];

                float wobble = Mathf.Sin(z.WobblePhase) * 11f;
                float hop = Mathf.Abs(Mathf.Sin(z.WobblePhase)) * 0.16f * z.Scale;
                Vector3 look = pPos - z.Position;
                float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
                Quaternion rot = Quaternion.Euler(0f, yaw, wobble);

                // Torso matrix
                Vector3 bodyPos = z.Position + new Vector3(0f, 0.65f * z.Scale + hop, 0f);
                Vector3 bodyScale = new Vector3(0.72f, 0.92f, 0.48f) * z.Scale;
                _bodyMatrices[batch] = Matrix4x4.TRS(bodyPos, rot, bodyScale);

                // Head matrix (classic goofy blocky green zombie head!)
                Vector3 headPos = z.Position + new Vector3(0f, 1.38f * z.Scale + hop, 0f);
                Vector3 headScale = new Vector3(0.62f, 0.62f, 0.62f) * z.Scale;
                _headMatrices[batch] = Matrix4x4.TRS(headPos, rot, headScale);

                Color bodyCol = Color.Lerp(z.BodyColor, Color.white, z.HitFlash);
                Color headCol = Color.Lerp(z.IsBoss ? new Color(0.50f, 0.92f, 0.28f) : new Color(0.46f, 0.86f, 0.34f), Color.white, z.HitFlash);
                _bodyColors[batch] = bodyCol;
                _headColors[batch] = headCol;

                batch++;
                if (batch >= 1023) break;
            }

            if (batch > 0)
            {
                var rpBody = new RenderParams(_instancedMat) { matProps = _bodyMpb };
                _bodyMpb.SetVectorArray("_BaseColor", _bodyColors);
                Graphics.RenderMeshInstanced(rpBody, _cubeMesh, 0, _bodyMatrices, batch);

                var rpHead = new RenderParams(_instancedMat) { matProps = _headMpb };
                _headMpb.SetVectorArray("_BaseColor", _headColors);
                Graphics.RenderMeshInstanced(rpHead, _cubeMesh, 0, _headMatrices, batch);
            }
        }
    }
}
