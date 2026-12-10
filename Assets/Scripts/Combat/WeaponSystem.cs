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
        public bool IsBoomerang;
        public bool IsExplosive;
        public bool IsMolotov;
        public bool SpawnsFireOnHit;
        public bool ChainLightningOnHit;
        public bool BlueFire;
        public int LastHitIdx;
        public int LastShutterWallIdx;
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
        public bool IsBlueNapalm;
    }

    /// <summary>
    /// Auto-firing weapon system for all 8 Grounded Weapons AND their 8 evolved HACKJOBS!
    /// Example: Pump Shotgun + Silver Spraypaint -> Dragon's Breath Shotgun (piercing flames + ember pools!).
    /// </summary>
    public class WeaponSystem : MonoBehaviour
    {
        private const int MaxProjectiles = 380;
        private const int MaxFirePools = 48;

        private readonly Projectile[] _projs = new Projectile[MaxProjectiles];
        private readonly FirePool[] _pools = new FirePool[MaxFirePools];

        private PlayerController _player;
        private RunStats _stats;
        private HordeManager _horde;
        private MallGenerator _mall;

        private Mesh _cubeMesh;
        private Material _projMat;
        private MaterialPropertyBlock _mpb;
        private readonly Matrix4x4[] _matrices = new Matrix4x4[MaxProjectiles];
        private readonly Vector4[] _colors = new Vector4[MaxProjectiles];

        private float _orbitAngle;
        private float _auraFlash;
        private float _auraOrbitTick;
        private float _trikimboTimer;
        private float _goroRightTimer;
        private float _goroLeftTimer;

        public void Initialize(PlayerController player, RunStats stats, HordeManager horde, MallGenerator mall)
        {
            _player = player;
            _stats = stats;
            _horde = horde;
            _mall = mall;
            _trikimboTimer = 0f;
            _goroRightTimer = 0f;
            _goroLeftTimer = 0f;

            for (int i = 0; i < MaxProjectiles; i++) _projs[i].Active = false;
            for (int i = 0; i < MaxFirePools; i++) _pools[i].Active = false;

            if (_cubeMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _projMat = new Material(shader);
                _projMat.enableInstancing = true;
                _mpb = new MaterialPropertyBlock();
            }
        }

        public void Tick(float dt)
        {
            if (_player == null || _stats == null) return;
            _orbitAngle += dt * 4.4f;
            if (_auraFlash > 0f) _auraFlash = Mathf.Max(0f, _auraFlash - dt * 3f);

            // Main Dual-Wielding Arms: Slot 0 = Right Hand, Slot 1 = Left Hand
            for (int i = 0; i < _stats.Weapons.Count; i++)
            {
                var w = _stats.Weapons[i];

                // Tesla Riot Pole (HackJob Shock Baton) ALSO has orbiting arc coils!
                if (w.Data.id == WeaponId.ShockBaton && w.IsHackJob)
                {
                    _auraOrbitTick -= dt;
                    if (_auraOrbitTick <= 0f)
                    {
                        _auraOrbitTick = 0.16f;
                        float orbRad = 4.6f * w.SizeBonus * _stats.SizeMult;
                        for (int c = 0; c < 4; c++)
                        {
                            float a = _orbitAngle + c * (Mathf.PI * 0.5f);
                            Vector3 opos = _player.transform.position + new Vector3(Mathf.Cos(a) * orbRad, 0.8f, Mathf.Sin(a) * orbRad);
                            float coilDmg = w.Data.baseDamage * w.DamageBonus * 0.8f;
                            _horde.DamageInRadius(opos, 1.85f * _stats.SizeMult, coilDmg, 7.5f);
                            TryDamageShutter(opos, 1.85f * _stats.SizeMult, coilDmg);
                        }
                    }
                }

                w.Timer -= dt;
                if (w.Timer <= 0f && (_player.IsFiring || w.Data.isAura))
                {
                    float cd = (w.Data.baseCooldown * w.CooldownMult) / Mathf.Max(0.25f, _stats.AttackSpeedMult);
                    w.Timer = Mathf.Max(0.08f, cd);
                    int armIdx = i == 0 ? PlayerController.ArmRightMain : PlayerController.ArmLeftMain;
                    FireWeapon(w, armIdx, 1f, playSound: true);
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

            UpdateProjectiles(dt);
            UpdateFirePools(dt);
            RenderProjectiles();
        }

        private void TickExtraArm(ref float timer, EquippedWeapon copiedWeapon, int armIndex, float damageScale, float dt)
        {
            if (copiedWeapon == null) return;
            timer -= dt;
            if (timer <= 0f && (_player.IsFiring || copiedWeapon.Data.isAura))
            {
                float cd = (copiedWeapon.Data.baseCooldown * copiedWeapon.CooldownMult) / Mathf.Max(0.25f, _stats.AttackSpeedMult);
                timer = Mathf.Max(0.08f, cd);
                FireWeapon(copiedWeapon, armIndex, damageScale, playSound: false);
            }
        }

        private void FireWeapon(EquippedWeapon w, int armIndex, float damageScale = 1f, bool playSound = true)
        {
            Vector3 origin = _player.GetArmBarrelWorldPosition(armIndex);
            float dmg = w.Data.baseDamage * w.DamageBonus * damageScale;
            float size = w.Data.baseSize * w.SizeBonus * _stats.SizeMult;
            int count = Mathf.Max(1, w.Data.baseProjectiles + w.BonusProjectiles + _stats.BonusProjectiles);
            bool hj = w.IsHackJob;
            Color col = w.ActiveColor;

            if (w.Data.isAura)
            {
                float radius = w.Data.baseRange * size * (hj ? 1.45f : 1f);
                float auraDmg = dmg * (hj ? 1.35f : 1f);
                _horde.DamageInRadius(_player.transform.position, radius, auraDmg, w.Data.baseKnockback * (hj ? 1.4f : 1f));
                TryDamageShutter(_player.transform.position, radius, auraDmg);
                _player.TriggerArmMuzzleFlash(armIndex, col);
                _auraFlash = 1f;
                return;
            }

            _player.TriggerArmMuzzleFlash(armIndex, hj ? col : new Color(1.00f, 0.62f, 0.14f));

            // Twin-Stick Shooter: weapons fire strictly along the player's manually aimed direction!
            Vector3 aimDir = _player.AimDirection;
            aimDir.y = 0f;
            if (aimDir.sqrMagnitude < 0.001f) aimDir = Vector3.forward;
            aimDir.Normalize();

            switch (w.Data.id)
            {
                case WeaponId.PumpShotgun:
                    // Base: Grounded 12-gauge buckshot | HackJob: DRAGON'S BREATH SHOTGUN!
                    if (playSound) AudioSynth.Instance?.PlayShot(true);
                    int pellets = hj ? count + 3 : count;
                    float spread = hj ? 52f : 36f;
                    for (int i = 0; i < pellets; i++)
                    {
                        float t = pellets > 1 ? (i / (float)(pellets - 1) - 0.5f) : 0f;
                        Vector3 dir = Quaternion.Euler(0f, t * spread + Random.Range(-3.5f, 3.5f), 0f) * aimDir;
                        SpawnProj(w, origin, dir * (w.Data.baseProjectileSpeed * (hj ? 1.15f : 1f)),
                            dmg * (hj ? 1.25f : 1f), (hj ? 0.44f : 0.28f) * size, hj ? 0.56f : 0.44f,
                            0, hj ? 3 : 0, false, false, false, hj, false, false, col);
                    }
                    break;

                case WeaponId.SixShooter:
                    // Base: .357 Revolver | HackJob: VOLT-FANNER RAIL REVOLVER!
                    if (playSound) AudioSynth.Instance?.PlayShot(false);
                    int shots = hj ? count + 2 : count;
                    for (int i = 0; i < shots; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (i - (shots - 1) * 0.5f) * (hj ? 6f : 9f), 0f) * aimDir;
                        int bounces = w.Data.baseBounces + w.BonusBounces + _stats.BonusBounces + (hj ? 4 : 0);
                        SpawnProj(w, origin, dir * (w.Data.baseProjectileSpeed * (hj ? 1.3f : 1f)),
                            dmg, (hj ? 0.34f : 0.26f) * size, hj ? 1.0f : 0.82f,
                            bounces, 0, false, false, false, false, hj, false, col);
                    }
                    break;

                case WeaponId.HardwareHatchet:
                    // Base: Spinning Hardware Hatchet | HackJob: CHAINSAW BOOMERANG!
                    if (playSound) AudioSynth.Instance?.PlayShot(false);
                    int axes = hj ? count + 2 : count;
                    for (int i = 0; i < axes; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (i - (axes - 1) * 0.5f) * (hj ? 32f : 22f), 0f) * aimDir;
                        SpawnProj(w, origin, dir * (w.Data.baseProjectileSpeed * (hj ? 1.2f : 1f)),
                            dmg * (hj ? 1.3f : 1f), (hj ? 0.92f : 0.62f) * size, hj ? 1.55f : 1.30f,
                            0, 99, true, false, false, false, false, false, col);
                    }
                    break;

                case WeaponId.SubmachineGun:
                    // Base: 9mm SMG | HackJob: TWIN-TAPED BULLET HOSE!
                    if (playSound) AudioSynth.Instance?.PlayShot(false);
                    int rounds = hj ? count * 2 : count;
                    for (int i = 0; i < rounds; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, Random.Range(-7f, 7f) + (i - (rounds - 1) * 0.5f) * 4f, 0f) * aimDir;
                        SpawnProj(w, origin, dir * w.Data.baseProjectileSpeed,
                            dmg, (hj ? 0.30f : 0.23f) * size, 0.65f,
                            0, hj ? 3 : w.Data.basePierce, false, false, false, false, false, false, col);
                    }
                    break;

                case WeaponId.HuntingRifle:
                    // Base: High-Caliber Hunting Rifle | HackJob: ANTI-MATERIEL MALL CANNON!
                    if (playSound) AudioSynth.Instance?.PlayShot(true);
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (i - (count - 1) * 0.5f) * 5f, 0f) * aimDir;
                        SpawnProj(w, origin, dir * (w.Data.baseProjectileSpeed * (hj ? 1.25f : 1f)),
                            dmg * (hj ? 1.55f : 1f), (hj ? 0.52f : 0.32f) * size, 0.95f,
                            0, hj ? 18 : w.Data.basePierce, false, hj, false, false, false, false, col);
                    }
                    break;

                case WeaponId.NailGun:
                    // Base: Framing Nail Gun | HackJob: REBAR GATLING NAILER!
                    if (playSound) AudioSynth.Instance?.PlayShot(false);
                    int nails = hj ? count + 2 : count;
                    for (int i = 0; i < nails; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (i - (nails - 1) * 0.5f) * 7f, 0f) * aimDir;
                        SpawnProj(w, origin, dir * w.Data.baseProjectileSpeed,
                            dmg * (hj ? 1.25f : 1f), (hj ? 0.38f : 0.24f) * size, 0.62f,
                            0, hj ? 2 : w.Data.basePierce, false, hj, false, false, false, false, col);
                    }
                    break;

                case WeaponId.MolotovCocktail:
                    // Base: Molotov Cocktail | HackJob: NAPALM SUPER-SOAKER!
                    if (playSound) AudioSynth.Instance?.PlayShot(false);
                    int bottles = hj ? count + 2 : count;
                    for (int i = 0; i < bottles; i++)
                    {
                        Vector3 dir = Quaternion.Euler(0f, (i - (bottles - 1) * 0.5f) * 26f, 0f) * aimDir;
                        SpawnProj(w, origin, dir * (w.Data.baseProjectileSpeed * (hj ? 1.2f : 1f)),
                            dmg * (hj ? 1.35f : 1f), (hj ? 0.54f : 0.42f) * size, 0.65f,
                            0, 0, false, hj, true, false, false, hj, col);
                    }
                    break;
            }
        }

        private void SpawnProj(EquippedWeapon w, Vector3 pos, Vector3 vel, float dmg, float rad, float life,
            int bounces, int pierce, bool boom, bool explosive, bool molotov, bool fireOnHit, bool chainOnHit, bool blueFire, Color col)
        {
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (_projs[i].Active) continue;
                _projs[i] = new Projectile
                {
                    Active = true,
                    Source = w.Data.id,
                    IsHackJob = w.IsHackJob,
                    Position = pos,
                    Velocity = vel,
                    Damage = dmg,
                    Knockback = w.Data.baseKnockback,
                    Radius = rad,
                    Life = life,
                    BouncesLeft = bounces,
                    PierceLeft = pierce,
                    IsBoomerang = boom,
                    IsExplosive = explosive,
                    IsMolotov = molotov,
                    SpawnsFireOnHit = fireOnHit,
                    ChainLightningOnHit = chainOnHit,
                    BlueFire = blueFire,
                    LastHitIdx = -1,
                    LastShutterWallIdx = -1,
                    Color = col
                };
                return;
            }
        }

        private void UpdateProjectiles(float dt)
        {
            Vector3 pPos = _player.transform.position + Vector3.up * 1.1f;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (!_projs[i].Active) continue;
                ref var p = ref _projs[i];
                p.Life -= dt;
                if (p.Life <= 0f)
                {
                    if (p.IsMolotov) SpawnFirePool(p.Position, (p.BlueFire ? 5.0f : 3.6f) * _stats.SizeMult, p.Damage * 0.6f, p.BlueFire);
                    p.Active = false;
                    continue;
                }

                if (p.IsBoomerang && p.Life < 0.78f)
                {
                    Vector3 back = (pPos - p.Position).normalized;
                    p.Velocity = Vector3.Lerp(p.Velocity, back * 28f, dt * 6f);
                }

                p.Position += p.Velocity * dt;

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
                        _player.ScreenShake = Mathf.Min(1.2f, _player.ScreenShake + 0.55f);
                    }
                    if (p.IsExplosive) Explode(p.Position, 4.2f * _stats.SizeMult, p.Damage * 0.8f, p.Knockback);
                    if (p.IsMolotov) SpawnFirePool(p.Position, (p.BlueFire ? 5.0f : 3.6f) * _stats.SizeMult, p.Damage * 0.6f, p.BlueFire);

                    if (p.IsMolotov || p.PierceLeft <= 0)
                    {
                        p.Active = false;
                        continue;
                    }

                    p.PierceLeft--;
                    if (hitShutter != null) p.LastShutterWallIdx = hitShutter.WallIndex;
                    passingPiercedShutter = !shutterBroke;
                }

                if (!passingPiercedShutter)
                {
                    Vector2 res = _mall.ResolveWallsXZ(p.Position.x, p.Position.z, 0.1f);
                    if (Mathf.Abs(res.x - p.Position.x) > 0.05f || Mathf.Abs(res.y - p.Position.z) > 0.05f)
                    {
                        if (p.IsExplosive) Explode(p.Position, 4.2f * _stats.SizeMult, p.Damage * 0.8f, p.Knockback);
                        if (p.IsMolotov) SpawnFirePool(p.Position, (p.BlueFire ? 5.0f : 3.6f) * _stats.SizeMult, p.Damage * 0.6f, p.BlueFire);
                        p.Active = false;
                        continue;
                    }
                }

                int hit = _horde.FindNearestZombie(p.Position, p.Radius + 0.75f, p.LastHitIdx);
                if (hit >= 0)
                {
                    p.LastHitIdx = hit;
                    if (p.IsMolotov)
                    {
                        if (p.IsExplosive) Explode(p.Position, 4.4f * _stats.SizeMult, p.Damage, p.Knockback);
                        SpawnFirePool(p.Position, (p.BlueFire ? 5.2f : 3.8f) * _stats.SizeMult, p.Damage * 0.6f, p.BlueFire);
                        p.Active = false;
                        continue;
                    }

                    _horde.DamageZombie(hit, p.Damage, p.Velocity.normalized * p.Knockback);

                    // Dragon's Breath Shotgun incendiary ember puddle!
                    if (p.SpawnsFireOnHit && Random.value < 0.35f)
                    {
                        SpawnFirePool(p.Position, 2.7f * _stats.SizeMult, p.Damage * 0.45f, false);
                    }
                    // Volt-Fanner Rail Revolver chain lightning arc!
                    if (p.ChainLightningOnHit)
                    {
                        _horde.DamageInRadius(p.Position, 4.5f * _stats.SizeMult, p.Damage * 0.55f, 3.0f, false);
                    }
                    // Anti-Materiel Cannon / Rebar Gatling explosive impact!
                    if (p.IsExplosive)
                    {
                        Explode(p.Position, 3.8f * _stats.SizeMult, p.Damage * 0.7f, p.Knockback * 0.8f);
                    }

                    if (p.BouncesLeft > 0)
                    {
                        p.BouncesLeft--;
                        int next = _horde.FindNearestZombie(p.Position, 12f, hit);
                        if (next >= 0)
                        {
                            Vector3 dir = (_horde.Zombies[next].Position - p.Position);
                            dir.y = 0f;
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
            return baseDmg * mult * (isCrit ? _stats.CritDamage : 1f);
        }

        private void TryDamageShutter(Vector3 pos, float rad, float baseDmg)
        {
            if (_mall == null) return;
            if (_mall.DamageShutterAt(pos, rad, ComputeShutterDamage(baseDmg), out _, out bool justBroke))
            {
                AudioSynth.Instance?.PlayClang();
                if (justBroke)
                {
                    AudioSynth.Instance?.PlayShutterBreak();
                    _player.ScreenShake = Mathf.Min(1.2f, _player.ScreenShake + 0.55f);
                }
            }
        }

        private void Explode(Vector3 pos, float rad, float dmg, float kb)
        {
            AudioSynth.Instance?.PlayExplosion();
            _player.ScreenShake = Mathf.Min(1.1f, _player.ScreenShake + 0.30f);
            _horde.DamageInRadius(pos, rad, dmg, kb, false);
            TryDamageShutter(pos, rad, dmg);
        }

        private void SpawnFirePool(Vector3 pos, float rad, float dmgPerTick, bool blueNapalm)
        {
            for (int i = 0; i < MaxFirePools; i++)
            {
                if (_pools[i].Active) continue;
                _pools[i] = new FirePool
                {
                    Active = true,
                    Position = new Vector3(pos.x, 0.1f, pos.z),
                    Radius = rad,
                    DamagePerTick = dmgPerTick,
                    Life = blueNapalm ? 4.4f : 3.2f,
                    TickTimer = 0.05f,
                    IsBlueNapalm = blueNapalm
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
                    _horde.DamageInRadius(pool.Position, pool.Radius, pool.DamagePerTick, 1.5f, false);
                }
            }
        }

        private void RenderProjectiles()
        {
            int count = 0;
            for (int i = 0; i < MaxProjectiles; i++)
            {
                if (!_projs[i].Active) continue;
                float sz = _projs[i].Radius * 1.9f;
                _matrices[count] = Matrix4x4.TRS(_projs[i].Position, Quaternion.Euler(0f, Time.time * 420f, 0f), new Vector3(sz, sz, sz));
                _colors[count] = _projs[i].Color;
                count++;
            }

            // Orbiting Arc Coils for Tesla Riot Pole HackJob
            var baton = _stats.GetEquippedWeapon(WeaponId.ShockBaton);
            if (baton != null && baton.IsHackJob)
            {
                float orbRad = 4.6f * baton.SizeBonus * _stats.SizeMult;
                for (int c = 0; c < 4 && count < MaxProjectiles; c++)
                {
                    float a = _orbitAngle + c * (Mathf.PI * 0.5f);
                    Vector3 opos = _player.transform.position + new Vector3(Mathf.Cos(a) * orbRad, 0.9f, Mathf.Sin(a) * orbRad);
                    _matrices[count] = Matrix4x4.TRS(opos, Quaternion.Euler(0f, -a * Mathf.Rad2Deg, 0f), new Vector3(0.85f, 1.1f, 0.85f));
                    _colors[count] = baton.ActiveColor;
                    count++;
                }
            }

            // Fire / Blue Napalm Pools
            for (int i = 0; i < MaxFirePools && count < MaxProjectiles; i++)
            {
                if (!_pools[i].Active) continue;
                _matrices[count] = Matrix4x4.TRS(_pools[i].Position, Quaternion.identity, new Vector3(_pools[i].Radius * 1.9f, 0.14f, _pools[i].Radius * 1.9f));
                _colors[count] = _pools[i].IsBlueNapalm ? new Color(0.20f, 0.72f, 1.0f, 0.85f) : new Color(1f, 0.40f, 0.08f, 0.85f);
                count++;
            }

            // Shock Baton / Tesla Riot Pole pulse ring
            if (_auraFlash > 0f && count < MaxProjectiles)
            {
                float rad = baton != null ? baton.Data.baseRange * baton.SizeBonus * _stats.SizeMult * (baton.IsHackJob ? 1.45f : 1f) : 5.4f;
                _matrices[count] = Matrix4x4.TRS(_player.transform.position + Vector3.up * 0.25f, Quaternion.identity,
                    new Vector3(rad * 1.9f, 0.12f, rad * 1.9f));
                _colors[count] = baton != null && baton.IsHackJob ? new Color(0.55f, 0.96f, 1f, _auraFlash) : new Color(0.35f, 0.78f, 1f, _auraFlash);
                count++;
            }

            if (count > 0)
            {
                var rp = new RenderParams(_projMat) { matProps = _mpb };
                _mpb.SetVectorArray("_BaseColor", _colors);
                Graphics.RenderMeshInstanced(rp, _cubeMesh, 0, _matrices, count);
            }
        }
    }
}
