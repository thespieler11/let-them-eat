using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Combat
{
    public struct XpGem
    {
        public bool Active;
        public Vector3 Position;
        public int Value;
        public bool Magnetized;
    }

    public class LootCrate
    {
        public Vector3 Position;
        public bool Opened;
        public bool IsBossCrate;
        public string Label;
        public GameObject Visual;
    }

    public class RiskShrine
    {
        public Vector3 Position;
        public bool Triggered;
        public string StoreName;
        public GameObject Visual;
    }

    /// <summary>
    /// Manages GPU-instanced XP Gems, 1F/2F Store Chests, Miniboss Supply Crates,
    /// AND SEARS-style Anchor Department Store Risk Shrines (triggers an elite ambush for a Legendary/HackJob crate!).
    /// </summary>
    public class LootManager : MonoBehaviour
    {
        private const int MaxGems = 500;
        private readonly XpGem[] _gems = new XpGem[MaxGems];
        public readonly List<LootCrate> Crates = new List<LootCrate>();
        public readonly List<RiskShrine> Shrines = new List<RiskShrine>();

        public event Action OnLevelUp;
        public event Action<LootCrate> OnCrateCollected;
        public event Action<RiskShrine> OnRiskShrineActivated;

        private PlayerController _player;
        private RunStats _stats;
        private Transform _crateRoot;
        private Mesh _cubeMesh;
        private Material _gemMat;
        private MaterialPropertyBlock _mpb;
        private readonly Matrix4x4[] _gemMatrices = new Matrix4x4[MaxGems];
        private readonly Vector4[] _gemColors = new Vector4[MaxGems];

        public void Initialize(MallGenerator mall, PlayerController player, RunStats stats)
        {
            _player = player;
            _stats = stats;

            for (int i = 0; i < MaxGems; i++) _gems[i].Active = false;
            Crates.Clear();
            Shrines.Clear();
            if (_crateRoot != null) Destroy(_crateRoot.gameObject);
            _crateRoot = new GameObject("MallCratesAndShrines").transform;
            _crateRoot.SetParent(transform, false);

            if (_cubeMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _cubeMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _gemMat = new Material(shader);
                _gemMat.enableInstancing = true;
                _mpb = new MaterialPropertyBlock();
            }

            for (int i = 0; i < mall.Stores.Count; i++)
            {
                var store = mall.Stores[i];
                SpawnCrate(store.ChestPosition, false, $"{store.StoreName} Chest");
                if (store.BonusChestPositions != null)
                {
                    for (int b = 0; b < store.BonusChestPositions.Count; b++)
                    {
                        SpawnCrate(store.BonusChestPositions[b], false, $"{store.StoreName} Vault Chest #{b + 2}");
                    }
                }
                if (store.HasRiskShrine)
                {
                    SpawnRiskShrine(store.RiskShrinePosition, store.StoreName);
                }
            }
        }

        public void SpawnXpGem(Vector3 pos, int value)
        {
            for (int i = 0; i < MaxGems; i++)
            {
                if (_gems[i].Active) continue;
                _gems[i] = new XpGem { Active = true, Position = new Vector3(pos.x, pos.y + 0.45f, pos.z), Value = value };
                return;
            }
        }

        public void SpawnCrate(Vector3 pos, bool isBossCrate, string label)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var root = new GameObject(isBossCrate ? "BossSupplyCrate" : "StoreChest");
            root.transform.SetParent(_crateRoot, false);
            root.transform.position = pos;

            Color boxCol = isBossCrate ? new Color(1.00f, 0.80f, 0.14f) : new Color(0.24f, 0.88f, 1.00f);
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.SetParent(root.transform, false);
            box.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            box.transform.localScale = isBossCrate ? new Vector3(1.45f, 1.25f, 1.45f) : new Vector3(1.15f, 0.95f, 1.15f);
            Destroy(box.GetComponent<Collider>());
            box.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = boxCol };

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 6.5f, 0f);
            beam.transform.localScale = new Vector3(isBossCrate ? 0.45f : 0.22f, 6.5f, isBossCrate ? 0.45f : 0.22f);
            Destroy(beam.GetComponent<Collider>());
            beam.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = new Color(boxCol.r, boxCol.g, boxCol.b, 0.55f) };

            Crates.Add(new LootCrate { Position = pos, Opened = false, IsBossCrate = isBossCrate, Label = label, Visual = root });
        }

        private void SpawnRiskShrine(Vector3 pos, string storeName)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var root = new GameObject("AnchorRiskShrine");
            root.transform.SetParent(_crateRoot, false);
            root.transform.position = pos;

            Color shrineCol = new Color(1.00f, 0.18f, 0.34f);
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ped.transform.SetParent(root.transform, false);
            ped.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            ped.transform.localScale = new Vector3(1.4f, 2.2f, 1.4f);
            Destroy(ped.GetComponent<Collider>());
            ped.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = shrineCol };

            var beam = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            beam.transform.SetParent(root.transform, false);
            beam.transform.localPosition = new Vector3(0f, 7.5f, 0f);
            beam.transform.localScale = new Vector3(0.40f, 7.5f, 0.40f);
            Destroy(beam.GetComponent<Collider>());
            beam.GetComponent<MeshRenderer>().sharedMaterial = new Material(shader) { color = new Color(1f, 0.2f, 0.35f, 0.55f) };

            Shrines.Add(new RiskShrine { Position = pos, Triggered = false, StoreName = storeName, Visual = root });
        }

        public void Tick(float dt)
        {
            if (_player == null || _stats == null) return;
            Vector3 pPos = _player.transform.position;
            float magSq = _stats.PickupRadius * _stats.PickupRadius;

            int renderCount = 0;
            float spin = Time.time * 120f;

            for (int i = 0; i < MaxGems; i++)
            {
                if (!_gems[i].Active) continue;
                ref var g = ref _gems[i];
                Vector3 toP = (pPos + Vector3.up * 0.9f) - g.Position;
                float dSq = toP.sqrMagnitude;
                if (dSq < magSq) g.Magnetized = true;
                if (g.Magnetized) g.Position += toP.normalized * (24f * dt);

                if (dSq < 1.15f * 1.15f)
                {
                    g.Active = false;
                    _stats.CurrentXp += g.Value * _stats.XpGainMult;
                    _stats.Gold += Mathf.RoundToInt(Mathf.Max(1, g.Value / 2) * _stats.GoldGainMult);
                    AudioSynth.Instance?.PlayXp();

                    if (_stats.CurrentXp >= _stats.XpToNextLevel)
                    {
                        _stats.CurrentXp -= _stats.XpToNextLevel;
                        _stats.Level++;
                        _stats.XpToNextLevel = Mathf.Round(_stats.XpToNextLevel * 1.26f + 12f);
                        _stats.ApplyLevelUpCharacterPassive();
                        OnLevelUp?.Invoke();
                    }
                    continue;
                }

                _gemMatrices[renderCount] = Matrix4x4.TRS(
                    g.Position + Vector3.up * (Mathf.Sin(Time.time * 5f + i) * 0.12f),
                    Quaternion.Euler(45f, spin + i * 25f, 45f),
                    Vector3.one * (g.Value >= 10 ? 0.52f : 0.34f));
                _gemColors[renderCount] = g.Value >= 10 ? new Color(1.0f, 0.82f, 0.18f) : new Color(0.24f, 0.96f, 0.68f);
                renderCount++;
            }

            if (renderCount > 0)
            {
                var rp = new RenderParams(_gemMat) { matProps = _mpb };
                _mpb.SetVectorArray("_BaseColor", _gemColors);
                Graphics.RenderMeshInstanced(rp, _cubeMesh, 0, _gemMatrices, renderCount);
            }

            // Crate & Store Chest pickup (height-aware for 2-story mall!)
            for (int i = 0; i < Crates.Count; i++)
            {
                var c = Crates[i];
                if (c.Opened) continue;
                if (c.Visual != null) c.Visual.transform.Rotate(0f, 48f * dt, 0f);
                if (Mathf.Abs(pPos.y - c.Position.y) < 2.2f &&
                    (pPos.x - c.Position.x) * (pPos.x - c.Position.x) + (pPos.z - c.Position.z) * (pPos.z - c.Position.z) < 2.2f * 2.2f)
                {
                    c.Opened = true;
                    _stats.ChestsOpened++;
                    if (c.Visual != null) Destroy(c.Visual);
                    AudioSynth.Instance?.PlayCrateOpen();
                    OnCrateCollected?.Invoke(c);
                    break;
                }
            }

            // Anchor Department Store Risk Shrines!
            for (int i = 0; i < Shrines.Count; i++)
            {
                var s = Shrines[i];
                if (s.Triggered) continue;
                if (s.Visual != null) s.Visual.transform.Rotate(0f, -60f * dt, 0f);
                if (Mathf.Abs(pPos.y - s.Position.y) < 2.2f &&
                    (pPos.x - s.Position.x) * (pPos.x - s.Position.x) + (pPos.z - s.Position.z) * (pPos.z - s.Position.z) < 2.6f * 2.6f)
                {
                    s.Triggered = true;
                    if (s.Visual != null) Destroy(s.Visual);
                    AudioSynth.Instance?.PlayBossSpawn();
                    OnRiskShrineActivated?.Invoke(s);
                    break;
                }
            }
        }
    }
}
