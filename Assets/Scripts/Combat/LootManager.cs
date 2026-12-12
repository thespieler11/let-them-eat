using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Mall;
using LetThemEat.Player;

namespace LetThemEat.Combat
{
    public struct XpCoin
    {
        public bool Active;
        public Vector3 Position;
        public Vector3 Velocity;
        public float FloorY;
        public float SpinPhase;
        public int Value;
        public bool Magnetized;
        public bool Landed;
    }

    public class LootCrate
    {
        public Vector3 Position;
        public bool Opened;
        public bool IsBossCrate;
        public bool ForceDraft;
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

    public class FoodPickup
    {
        public Vector3 Position;
        public float HealAmount;
        public string Label;
        public bool Eaten;
        public GameObject Visual;
    }

    /// <summary>
    /// Manages GPU-instanced Spinning Gold XP Coins (replacing diamond XP gems), 1F/2F Store Chests,
    /// Miniboss Supply Crates, SEARS-style Anchor Department Store Risk Shrines, AND finite one-time Food Court Pickups!
    /// </summary>
    public class LootManager : MonoBehaviour
    {
        private const int MaxCoins = 500;
        private readonly XpCoin[] _coins = new XpCoin[MaxCoins];
        public readonly List<LootCrate> Crates = new List<LootCrate>();
        public readonly List<RiskShrine> Shrines = new List<RiskShrine>();
        public readonly List<FoodPickup> FoodPickups = new List<FoodPickup>();

        public string LastFoodEatenMessage { get; private set; } = "";
        public float LastFoodEatenTimer { get; private set; }

        public event Action OnLevelUp;
        public event Action<LootCrate> OnCrateCollected;
        public event Action<RiskShrine> OnRiskShrineActivated;
        public event Action<Vector3> OnChestSegwaySpawned;
        public event Action<FoodPickup> OnFoodEaten;
        public event Action<Vector3> OnXpCoinMagnetized; // Wave K: Vex Sixer magenta XP magnet glitch-spark aura

        private MallGenerator _mall;
        private PlayerController _player;
        private CoopPartnerController _coopPartner;
        private RunStats _stats;
        private float _vexGlitchVfxCooldown;

        public void SetCoopPartner(CoopPartnerController partner)
        {
            _coopPartner = partner;
        }
        private Transform _crateRoot;
        private Mesh _coinMesh;
        private Material _coinMat;
        private MaterialPropertyBlock _mpb;
        private readonly Matrix4x4[] _coinMatrices = new Matrix4x4[MaxCoins];
        private readonly Vector4[] _coinColors = new Vector4[MaxCoins];
        private readonly Matrix4x4[] _glintMatrices = new Matrix4x4[MaxCoins];
        private readonly Vector4[] _glintColors = new Vector4[MaxCoins];
        private int _totalCoinsSpawned;
        private int _totalCoinsCollected;

        public void Initialize(MallGenerator mall, PlayerController player, RunStats stats, int maxFoodMealsToSpawn = -1)
        {
            _mall = mall;
            _player = player;
            _stats = stats;

            for (int i = 0; i < MaxCoins; i++) _coins[i].Active = false;
            _totalCoinsSpawned = 0;
            _totalCoinsCollected = 0;
            Crates.Clear();
            Shrines.Clear();
            FoodPickups.Clear();
            LastFoodEatenMessage = "";
            LastFoodEatenTimer = 0f;

            if (_crateRoot != null) Destroy(_crateRoot.gameObject);
            _crateRoot = new GameObject("MallCratesAndShrines").transform;
            _crateRoot.SetParent(transform, false);

            if (_coinMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _coinMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _coinMat = new Material(shader);
                _coinMat.enableInstancing = true;
                if (_coinMat.HasProperty("_Metallic")) _coinMat.SetFloat("_Metallic", 0.86f);
                if (_coinMat.HasProperty("_Smoothness")) _coinMat.SetFloat("_Smoothness", 0.92f);
                _mpb = new MaterialPropertyBlock();
            }

            // Spawn store chests & risk shrines — strictly ZERO inside any FoodCourtZone!
            for (int i = 0; i < mall.Stores.Count; i++)
            {
                var store = mall.Stores[i];
                if (!mall.IsPointInFoodCourt(store.ChestPosition, 0.5f))
                {
                    SpawnCrate(store.ChestPosition, false, $"{store.StoreName} Chest");
                }
                if (store.BonusChestPositions != null)
                {
                    for (int b = 0; b < store.BonusChestPositions.Count; b++)
                    {
                        if (!mall.IsPointInFoodCourt(store.BonusChestPositions[b], 0.5f))
                        {
                            SpawnCrate(store.BonusChestPositions[b], false, $"{store.StoreName} Vault Chest #{b + 2}");
                        }
                    }
                }
                if (store.HasRiskShrine && !mall.IsPointInFoodCourt(store.RiskShrinePosition, 0.5f))
                {
                    SpawnRiskShrine(store.RiskShrinePosition, store.StoreName);
                }
            }

            // Spawn ONLY remaining un-eaten Food Court meals across this stage's Food Courts (Spec 021 §4: meals NEVER respawn across stages!)
            int mealBudget = maxFoodMealsToSpawn >= 0
                ? maxFoodMealsToSpawn
                : (_stats != null ? Mathf.Max(0, _stats.FoodMealsRemaining) : RunStats.BaseFoodMealsPerRun);

            if (mealBudget > 0 && mall.FoodCourts != null && mall.FoodCourts.Count > 0)
            {
                // Round-robin interleave across all Food Courts so remaining meals spread cleanly across 1F & 2F
                var interleaved = new List<Vector3>(24);
                int maxPerCourt = 0;
                for (int z = 0; z < mall.FoodCourts.Count; z++)
                {
                    var fc = mall.FoodCourts[z];
                    if (fc.FoodPositions != null && fc.FoodPositions.Count > maxPerCourt)
                        maxPerCourt = fc.FoodPositions.Count;
                }
                for (int p = 0; p < maxPerCourt; p++)
                {
                    for (int z = 0; z < mall.FoodCourts.Count; z++)
                    {
                        var fc = mall.FoodCourts[z];
                        if (fc.FoodPositions != null && p < fc.FoodPositions.Count)
                        {
                            interleaved.Add(fc.FoodPositions[p]);
                        }
                    }
                }

                int toSpawn = Mathf.Min(mealBudget, interleaved.Count);
                for (int i = 0; i < toSpawn; i++)
                {
                    int menuKind = ((i + mall.Seed) % 4 + 4) % 4;
                    SpawnFoodPickup(interleaved[i], menuKind);
                }
            }
        }

        public void SpawnXpCoin(Vector3 pos, int value)
        {
            float floorY = _mall != null ? _mall.SampleFloorHeight(pos.x, pos.z, out _, pos.y) : pos.y;
            for (int i = 0; i < MaxCoins; i++)
            {
                if (_coins[i].Active) continue;
                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                float spread = UnityEngine.Random.Range(1.3f, 3.0f);
                _coins[i] = new XpCoin
                {
                    Active = true,
                    Position = new Vector3(pos.x, floorY + 0.55f, pos.z),
                    Velocity = new Vector3(Mathf.Cos(ang) * spread, UnityEngine.Random.Range(5.0f, 7.0f), Mathf.Sin(ang) * spread),
                    FloorY = floorY,
                    SpinPhase = UnityEngine.Random.Range(0f, 360f),
                    Value = value,
                    Magnetized = false,
                    Landed = false
                };
                _totalCoinsSpawned++;
                return;
            }
        }

        // Backward-compatible alias for SpawnXpCoin
        public void SpawnXpGem(Vector3 pos, int value)
        {
            SpawnXpCoin(pos, value);
        }

        /// <summary>
        /// Spec 031: Spawns a guaranteed multi-coin burst (2-4 coins) when a Mall Elite Zombie is slain.
        /// </summary>
        public void SpawnEliteXpCoinBurst(Vector3 pos, int count, int valuePerCoin = 10)
        {
            int n = Mathf.Clamp(count, 1, 6);
            for (int i = 0; i < n; i++)
            {
                SpawnXpCoin(pos, valuePerCoin);
            }
        }

        public XpCoinDebugState DebugGetXpCoins(int maxSamples = 24)
        {
            var samples = new List<Vector3>(Mathf.Max(1, maxSamples));
            int active = 0;
            for (int i = 0; i < MaxCoins; i++)
            {
                if (!_coins[i].Active) continue;
                active++;
                if (samples.Count < maxSamples) samples.Add(_coins[i].Position);
            }
            return new XpCoinDebugState
            {
                ActiveCount = active,
                TotalSpawned = _totalCoinsSpawned,
                TotalCollected = _totalCoinsCollected,
                SamplePositions = samples.ToArray()
            };
        }

        public void SpawnCrate(Vector3 pos, bool isBossCrate, string label, bool forceDraft = false)
        {
            // Strictly keep Food Courts loot-free!
            if (_mall != null && _mall.IsPointInFoodCourt(pos, 0.5f))
            {
                if (!isBossCrate) return;
                pos = NudgeOutsideFoodCourt(pos);
            }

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

            Crates.Add(new LootCrate { Position = pos, Opened = false, IsBossCrate = isBossCrate, ForceDraft = forceDraft || isBossCrate, Label = label, Visual = root });
        }

        private Vector3 NudgeOutsideFoodCourt(Vector3 pos)
        {
            if (_mall == null || _mall.FoodCourts == null) return pos;
            for (int i = 0; i < _mall.FoodCourts.Count; i++)
            {
                var fc = _mall.FoodCourts[i];
                if (Mathf.Abs(pos.y - fc.FloorY) > 1.8f) continue;
                if (pos.x < fc.BoundsXZ.xMin - 0.5f || pos.x > fc.BoundsXZ.xMax + 0.5f ||
                    pos.z < fc.BoundsXZ.yMin - 0.5f || pos.z > fc.BoundsXZ.yMax + 0.5f)
                    continue;

                float dL = Mathf.Abs(pos.x - fc.BoundsXZ.xMin);
                float dR = Mathf.Abs(fc.BoundsXZ.xMax - pos.x);
                float dB = Mathf.Abs(pos.z - fc.BoundsXZ.yMin);
                float dT = Mathf.Abs(fc.BoundsXZ.yMax - pos.z);
                float m = Mathf.Min(Mathf.Min(dL, dR), Mathf.Min(dB, dT));
                Vector3 pushed = pos;
                if (m == dL) pushed.x = fc.BoundsXZ.xMin - 2.0f;
                else if (m == dR) pushed.x = fc.BoundsXZ.xMax + 2.0f;
                else if (m == dB) pushed.z = fc.BoundsXZ.yMin - 2.0f;
                else pushed.z = fc.BoundsXZ.yMax + 2.0f;

                Vector2 safeXZ = _mall.ResolveWallsXZ(pushed.x, pushed.z, 0.8f, pos.y);
                float safeY = _mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, pos.y);
                return new Vector3(safeXZ.x, safeY, safeXZ.y);
            }
            return pos;
        }

        private void SpawnFoodPickup(Vector3 pos, int menuKind)
        {
            string label;
            float heal;
            Color trayColor;
            switch (menuKind)
            {
                case 0:
                    label = "Mall Pretzel";
                    heal = 25f;
                    trayColor = new Color(0.18f, 0.62f, 0.84f); // Mall-blue tray
                    break;
                case 1:
                    label = "Pizza Slice";
                    heal = 35f;
                    trayColor = new Color(0.86f, 0.22f, 0.22f); // Classic pizzeria red tray
                    break;
                case 2:
                    label = "Food Court Burger";
                    heal = 50f;
                    trayColor = new Color(0.95f, 0.64f, 0.14f); // Diner gold tray
                    break;
                default:
                    label = "Combo Tray";
                    heal = 40f;
                    trayColor = new Color(0.22f, 0.78f, 0.42f); // Diner green tray
                    break;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var root = new GameObject($"FoodPickup_{label.Replace(" ", "")}");
            root.transform.SetParent(_crateRoot, false);
            root.transform.position = pos;

            // Elevated tray pivot sitting cleanly right above the cafeteria tabletop (Y = +0.84f)
            var trayRoot = new GameObject("FoodTrayVisual").transform;
            trayRoot.SetParent(root.transform, false);
            trayRoot.localPosition = new Vector3(0f, 0.84f, 0f);

            // Cafeteria serving tray + parchment paper liner
            CreateFoodPart(PrimitiveType.Cube, "TrayBase", trayRoot, Vector3.zero, new Vector3(0.96f, 0.06f, 0.72f), Quaternion.identity, shader, trayColor);
            CreateFoodPart(PrimitiveType.Cube, "TrayPaper", trayRoot, new Vector3(0f, 0.038f, 0f), new Vector3(0.82f, 0.02f, 0.58f), Quaternion.identity, shader, new Color(0.98f, 0.96f, 0.90f));

            // Bright floating green healing cross beacon above the tray so food is unmistakable!
            Color healGreen = new Color(0.22f, 1.00f, 0.42f);
            CreateFoodPart(PrimitiveType.Cube, "HealCrossH", trayRoot, new Vector3(0f, 0.86f, 0f), new Vector3(0.46f, 0.13f, 0.12f), Quaternion.identity, shader, healGreen, emissive: 1.3f);
            CreateFoodPart(PrimitiveType.Cube, "HealCrossV", trayRoot, new Vector3(0f, 0.86f, 0f), new Vector3(0.13f, 0.46f, 0.12f), Quaternion.identity, shader, healGreen, emissive: 1.3f);

            if (menuKind == 0)
            {
                // MALL PRETZEL (+25 HP): Warm golden-brown twisted knot + white coarse salt crystals
                Color dough = new Color(0.76f, 0.46f, 0.16f);
                CreateFoodPart(PrimitiveType.Cube, "PretzelLoopL", trayRoot, new Vector3(-0.18f, 0.14f, 0.06f), new Vector3(0.14f, 0.12f, 0.44f), Quaternion.Euler(0f, 24f, 0f), shader, dough);
                CreateFoodPart(PrimitiveType.Cube, "PretzelLoopR", trayRoot, new Vector3(0.18f, 0.14f, 0.06f), new Vector3(0.14f, 0.12f, 0.44f), Quaternion.Euler(0f, -24f, 0f), shader, dough);
                CreateFoodPart(PrimitiveType.Cube, "PretzelCrossA", trayRoot, new Vector3(0f, 0.18f, 0.0f), new Vector3(0.50f, 0.11f, 0.13f), Quaternion.Euler(0f, 34f, 0f), shader, dough);
                CreateFoodPart(PrimitiveType.Cube, "PretzelCrossB", trayRoot, new Vector3(0f, 0.18f, 0.0f), new Vector3(0.50f, 0.11f, 0.13f), Quaternion.Euler(0f, -34f, 0f), shader, dough);
                CreateFoodPart(PrimitiveType.Cube, "PretzelArcTop", trayRoot, new Vector3(0f, 0.14f, 0.21f), new Vector3(0.48f, 0.12f, 0.13f), Quaternion.identity, shader, dough);
                // Coarse salt flakes
                CreateFoodPart(PrimitiveType.Cube, "Salt1", trayRoot, new Vector3(-0.14f, 0.24f, 0.12f), Vector3.one * 0.055f, Quaternion.identity, shader, Color.white);
                CreateFoodPart(PrimitiveType.Cube, "Salt2", trayRoot, new Vector3(0.12f, 0.24f, 0.06f), Vector3.one * 0.055f, Quaternion.identity, shader, Color.white);
                CreateFoodPart(PrimitiveType.Cube, "Salt3", trayRoot, new Vector3(0.0f, 0.24f, -0.10f), Vector3.one * 0.055f, Quaternion.identity, shader, Color.white);
            }
            else if (menuKind == 1)
            {
                // PIZZA SLICE (+35 HP): Golden crust + stepped cheesy triangle + bright red pepperoni discs
                Color crust = new Color(0.84f, 0.56f, 0.24f);
                Color cheese = new Color(1.00f, 0.84f, 0.22f);
                Color sauce = new Color(0.86f, 0.18f, 0.12f);
                Color pep = new Color(0.76f, 0.12f, 0.10f);

                CreateFoodPart(PrimitiveType.Cube, "PizzaCrust", trayRoot, new Vector3(0f, 0.13f, -0.22f), new Vector3(0.58f, 0.13f, 0.14f), Quaternion.identity, shader, crust);
                CreateFoodPart(PrimitiveType.Cube, "PizzaBase1", trayRoot, new Vector3(0f, 0.10f, -0.08f), new Vector3(0.50f, 0.07f, 0.18f), Quaternion.identity, shader, sauce);
                CreateFoodPart(PrimitiveType.Cube, "PizzaCheese1", trayRoot, new Vector3(0f, 0.135f, -0.07f), new Vector3(0.46f, 0.04f, 0.17f), Quaternion.identity, shader, cheese);
                CreateFoodPart(PrimitiveType.Cube, "PizzaBase2", trayRoot, new Vector3(0f, 0.10f, 0.08f), new Vector3(0.34f, 0.07f, 0.18f), Quaternion.identity, shader, sauce);
                CreateFoodPart(PrimitiveType.Cube, "PizzaCheese2", trayRoot, new Vector3(0f, 0.135f, 0.08f), new Vector3(0.30f, 0.04f, 0.17f), Quaternion.identity, shader, cheese);
                CreateFoodPart(PrimitiveType.Cube, "PizzaTip", trayRoot, new Vector3(0f, 0.115f, 0.22f), new Vector3(0.16f, 0.07f, 0.14f), Quaternion.identity, shader, cheese);

                CreateFoodPart(PrimitiveType.Cylinder, "Pep1", trayRoot, new Vector3(-0.11f, 0.165f, -0.07f), new Vector3(0.11f, 0.02f, 0.11f), Quaternion.identity, shader, pep);
                CreateFoodPart(PrimitiveType.Cylinder, "Pep2", trayRoot, new Vector3(0.11f, 0.165f, -0.05f), new Vector3(0.11f, 0.02f, 0.11f), Quaternion.identity, shader, pep);
                CreateFoodPart(PrimitiveType.Cylinder, "Pep3", trayRoot, new Vector3(0.0f, 0.165f, 0.10f), new Vector3(0.11f, 0.02f, 0.11f), Quaternion.identity, shader, pep);
            }
            else if (menuKind == 2)
            {
                // FOOD COURT BURGER (+50 HP): Tall deluxe double-decker cheeseburger!
                Color bun = new Color(0.88f, 0.60f, 0.24f);
                Color patty = new Color(0.36f, 0.18f, 0.10f);
                Color cheddar = new Color(1.00f, 0.78f, 0.12f);
                Color lettuce = new Color(0.28f, 0.84f, 0.26f);
                Color tomato = new Color(0.94f, 0.20f, 0.16f);

                CreateFoodPart(PrimitiveType.Cylinder, "BottomBun", trayRoot, new Vector3(0f, 0.11f, 0f), new Vector3(0.50f, 0.07f, 0.50f), Quaternion.identity, shader, bun);
                CreateFoodPart(PrimitiveType.Cylinder, "BeefPatty", trayRoot, new Vector3(0f, 0.21f, 0f), new Vector3(0.52f, 0.08f, 0.52f), Quaternion.identity, shader, patty);
                CreateFoodPart(PrimitiveType.Cube, "CheddarSlice", trayRoot, new Vector3(0f, 0.28f, 0f), new Vector3(0.46f, 0.04f, 0.46f), Quaternion.Euler(0f, 35f, 0f), shader, cheddar);
                CreateFoodPart(PrimitiveType.Cylinder, "Lettuce", trayRoot, new Vector3(0f, 0.32f, 0f), new Vector3(0.54f, 0.035f, 0.54f), Quaternion.identity, shader, lettuce);
                CreateFoodPart(PrimitiveType.Cylinder, "Tomato", trayRoot, new Vector3(0f, 0.36f, 0f), new Vector3(0.42f, 0.035f, 0.42f), Quaternion.identity, shader, tomato);
                CreateFoodPart(PrimitiveType.Sphere, "TopBun", trayRoot, new Vector3(0f, 0.42f, 0f), new Vector3(0.52f, 0.26f, 0.52f), Quaternion.identity, shader, bun);
            }
            else
            {
                // COMBO TRAY (+40 HP): Mini burger + red carton of golden fries + soda cup with straw!
                Color bun = new Color(0.88f, 0.60f, 0.24f);
                Color patty = new Color(0.36f, 0.18f, 0.10f);
                Color cheddar = new Color(1.00f, 0.78f, 0.12f);
                Color fryBox = new Color(0.90f, 0.16f, 0.16f);
                Color fryGold = new Color(1.00f, 0.84f, 0.18f);
                Color cupCol = new Color(0.18f, 0.78f, 0.96f);

                // Mini burger (left side of tray)
                CreateFoodPart(PrimitiveType.Cylinder, "ComboBunB", trayRoot, new Vector3(-0.22f, 0.10f, 0.04f), new Vector3(0.32f, 0.05f, 0.32f), Quaternion.identity, shader, bun);
                CreateFoodPart(PrimitiveType.Cylinder, "ComboPatty", trayRoot, new Vector3(-0.22f, 0.17f, 0.04f), new Vector3(0.34f, 0.06f, 0.34f), Quaternion.identity, shader, patty);
                CreateFoodPart(PrimitiveType.Cube, "ComboCheese", trayRoot, new Vector3(-0.22f, 0.22f, 0.04f), new Vector3(0.30f, 0.03f, 0.30f), Quaternion.Euler(0f, 20f, 0f), shader, cheddar);
                CreateFoodPart(PrimitiveType.Sphere, "ComboBunT", trayRoot, new Vector3(-0.22f, 0.27f, 0.04f), new Vector3(0.34f, 0.18f, 0.34f), Quaternion.identity, shader, bun);

                // Golden fries in red carton (center-right)
                CreateFoodPart(PrimitiveType.Cube, "FryCarton", trayRoot, new Vector3(0.06f, 0.17f, -0.06f), new Vector3(0.20f, 0.24f, 0.16f), Quaternion.identity, shader, fryBox);
                CreateFoodPart(PrimitiveType.Cube, "Fry1", trayRoot, new Vector3(0.01f, 0.32f, -0.06f), new Vector3(0.05f, 0.16f, 0.05f), Quaternion.Euler(0f, 0f, 10f), shader, fryGold);
                CreateFoodPart(PrimitiveType.Cube, "Fry2", trayRoot, new Vector3(0.06f, 0.34f, -0.05f), new Vector3(0.05f, 0.18f, 0.05f), Quaternion.identity, shader, fryGold);
                CreateFoodPart(PrimitiveType.Cube, "Fry3", trayRoot, new Vector3(0.11f, 0.32f, -0.07f), new Vector3(0.05f, 0.16f, 0.05f), Quaternion.Euler(0f, 0f, -10f), shader, fryGold);

                // Tall mall soda cup + lid + straw (far right)
                CreateFoodPart(PrimitiveType.Cylinder, "SodaCup", trayRoot, new Vector3(0.28f, 0.23f, 0.08f), new Vector3(0.18f, 0.19f, 0.18f), Quaternion.identity, shader, cupCol);
                CreateFoodPart(PrimitiveType.Cylinder, "SodaLid", trayRoot, new Vector3(0.28f, 0.43f, 0.08f), new Vector3(0.20f, 0.025f, 0.20f), Quaternion.identity, shader, Color.white);
                CreateFoodPart(PrimitiveType.Cylinder, "SodaStraw", trayRoot, new Vector3(0.28f, 0.54f, 0.08f), new Vector3(0.03f, 0.12f, 0.03f), Quaternion.Euler(0f, 0f, -14f), shader, fryBox);
            }

            FoodPickups.Add(new FoodPickup
            {
                Position = pos,
                HealAmount = heal,
                Label = label,
                Eaten = false,
                Visual = root
            });
        }

        private static GameObject CreateFoodPart(
            PrimitiveType primitive,
            string partName,
            Transform parent,
            Vector3 localPos,
            Vector3 localScale,
            Quaternion localRot,
            Shader shader,
            Color color,
            float emissive = 0f)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = partName;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (emissive > 0f)
            {
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissive);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * emissive);
                }
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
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
            if (LastFoodEatenTimer > 0f) LastFoodEatenTimer = Mathf.Max(0f, LastFoodEatenTimer - dt);
            if (_vexGlitchVfxCooldown > 0f) _vexGlitchVfxCooldown = Mathf.Max(0f, _vexGlitchVfxCooldown - dt);
            bool isVexSixer = _stats.Character != null && _stats.Character.id == CharacterId.VexSixShooter;

            bool p1Alive = !_player.IsDowned;
            bool p2Alive = _coopPartner != null && _coopPartner.IsActive && !_coopPartner.IsDowned;
            Vector3 pPos = _player.transform.position;
            Vector3 p2Pos = p2Alive ? _coopPartner.transform.position : pPos;
            float magSq = _stats.PickupRadius * _stats.PickupRadius;

            int renderCount = 0;
            float spin = Time.time * 240f;

            for (int i = 0; i < MaxCoins; i++)
            {
                if (!_coins[i].Active) continue;
                ref var c = ref _coins[i];

                // Short cartoon pop-out arc + light bounce on the glossy mall tiles before settling
                if (!c.Landed && !c.Magnetized)
                {
                    c.Velocity.y -= 21.0f * dt;
                    c.Position += c.Velocity * dt;
                    float restY = c.FloorY + 0.34f;
                    if (c.Position.y <= restY)
                    {
                        c.Position.y = restY;
                        if (Mathf.Abs(c.Velocity.y) > 1.8f)
                        {
                            c.Velocity.y = Mathf.Abs(c.Velocity.y) * 0.36f;
                            c.Velocity.x *= 0.45f;
                            c.Velocity.z *= 0.45f;
                        }
                        else
                        {
                            c.Velocity = Vector3.zero;
                            c.Landed = true;
                        }
                    }
                }

                // Magnetize toward whichever living player (P1 or P2) is closer; XP & Gold are 100% shared!
                Vector3 toP1 = (pPos + Vector3.up * 0.9f) - c.Position;
                float d1Sq = p1Alive ? toP1.sqrMagnitude : float.MaxValue;
                Vector3 toTarget = toP1;
                float dSq = d1Sq;
                if (p2Alive)
                {
                    Vector3 toP2 = (p2Pos + Vector3.up * 0.9f) - c.Position;
                    float d2Sq = toP2.sqrMagnitude;
                    if (d2Sq < dSq)
                    {
                        dSq = d2Sq;
                        toTarget = toP2;
                    }
                }
                bool justMagnetized = false;
                if (!c.Magnetized && dSq < magSq)
                {
                    c.Magnetized = true;
                    justMagnetized = true;
                }
                if (c.Magnetized && dSq < float.MaxValue * 0.5f && toTarget.sqrMagnitude > 0.0001f)
                {
                    c.Position += toTarget.normalized * (26f * dt);
                    if (isVexSixer && _vexGlitchVfxCooldown <= 0f && (justMagnetized || dSq < 6.0f * 6.0f))
                    {
                        _vexGlitchVfxCooldown = 0.065f;
                        OnXpCoinMagnetized?.Invoke(c.Position);
                    }
                }

                if (dSq < 1.18f * 1.18f)
                {
                    c.Active = false;
                    _totalCoinsCollected++;
                    _stats.CurrentXp += c.Value * _stats.XpGainMult;
                    _stats.Gold += Mathf.RoundToInt(Mathf.Max(1, c.Value / 2) * _stats.GoldGainMult);
                    AudioSynth.Instance?.PlayCoinClink();

                    if (_stats.CurrentXp >= _stats.XpToNextLevel)
                    {
                        _stats.CurrentXp -= _stats.XpToNextLevel;
                        _stats.Level++;
                        _stats.XpToNextLevel = RunStats.ComputeNextXpThreshold(_stats.XpToNextLevel);
                        _stats.ApplyLevelUpCharacterPassive();
                        OnLevelUp?.Invoke();
                    }
                    continue;
                }

                bool isBigCoin = c.Value >= 10;
                float bob = c.Landed ? Mathf.Sin(Time.time * 4.8f + i * 0.7f) * 0.08f : 0f;
                Vector3 drawPos = c.Position + Vector3.up * bob;
                Quaternion coinRot = Quaternion.Euler(90f, spin + c.SpinPhase, 0f);
                float dia = isBigCoin ? 0.62f : 0.44f;
                float thick = isBigCoin ? 0.085f : 0.062f;

                // Chunky metallic gold coin disc stood upright & spinning smoothly
                _coinMatrices[renderCount] = Matrix4x4.TRS(drawPos, coinRot, new Vector3(dia, thick, dia));
                _coinColors[renderCount] = isBigCoin
                    ? new Color(1.00f, 0.72f, 0.08f)   // Rich big bullion gold
                    : new Color(1.00f, 0.82f, 0.14f);  // Bright arcade gold coin

                // Inner gleaming bright-gold highlight face glint
                _glintMatrices[renderCount] = Matrix4x4.TRS(drawPos, coinRot, new Vector3(dia * 0.68f, thick * 1.18f, dia * 0.68f));
                _glintColors[renderCount] = new Color(1.00f, 0.96f, 0.56f);
                renderCount++;
            }

            if (renderCount > 0 && _coinMesh != null)
            {
                var rp = new RenderParams(_coinMat) { matProps = _mpb };
                _mpb.SetVectorArray("_BaseColor", _coinColors);
                Graphics.RenderMeshInstanced(rp, _coinMesh, 0, _coinMatrices, renderCount);

                _mpb.SetVectorArray("_BaseColor", _glintColors);
                Graphics.RenderMeshInstanced(rp, _coinMesh, 0, _glintMatrices, renderCount);
            }

            // Crate & Store Chest pickup (height-aware for 2-story mall; P2 chests open drafts strictly for P1!)
            for (int i = 0; i < Crates.Count; i++)
            {
                var c = Crates[i];
                if (c.Opened) continue;
                if (c.Visual != null) c.Visual.transform.Rotate(0f, 48f * dt, 0f);
                bool p1Hit = p1Alive && Mathf.Abs(pPos.y - c.Position.y) < 2.2f &&
                    (pPos.x - c.Position.x) * (pPos.x - c.Position.x) + (pPos.z - c.Position.z) * (pPos.z - c.Position.z) < 2.2f * 2.2f;
                bool p2Hit = p2Alive && Mathf.Abs(p2Pos.y - c.Position.y) < 2.2f &&
                    (p2Pos.x - c.Position.x) * (p2Pos.x - c.Position.x) + (p2Pos.z - c.Position.z) * (p2Pos.z - c.Position.z) < 2.2f * 2.2f;
                if (p1Hit || p2Hit)
                {
                    c.Opened = true;
                    _stats.ChestsOpened++;
                    if (c.Visual != null) Destroy(c.Visual);
                    AudioSynth.Instance?.PlayCrateOpen();

                    // Rare chance from non-food-court chests to spawn a fresh 100% Mall Cop Segway nearby
                    if (!c.IsBossCrate && (_mall == null || !_mall.IsPointInFoodCourt(c.Position, 0.5f)))
                    {
                        var db = GameDatabase.EnsureLoaded();
                        float chance = db != null && db.Segway != null ? db.Segway.chestSegwayChance : 0.04f;
                        if (UnityEngine.Random.value < chance)
                        {
                            OnChestSegwaySpawned?.Invoke(c.Position);
                        }
                    }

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
                bool p1Hit = p1Alive && Mathf.Abs(pPos.y - s.Position.y) < 2.2f &&
                    (pPos.x - s.Position.x) * (pPos.x - s.Position.x) + (pPos.z - s.Position.z) * (pPos.z - s.Position.z) < 2.6f * 2.6f;
                bool p2Hit = p2Alive && Mathf.Abs(p2Pos.y - s.Position.y) < 2.2f &&
                    (p2Pos.x - s.Position.x) * (p2Pos.x - s.Position.x) + (p2Pos.z - s.Position.z) * (p2Pos.z - s.Position.z) < 2.6f * 2.6f;
                if (p1Hit || p2Hit)
                {
                    s.Triggered = true;
                    if (s.Visual != null) Destroy(s.Visual);
                    AudioSynth.Instance?.PlayBossSpawn();
                    OnRiskShrineActivated?.Invoke(s);
                    break;
                }
            }

            // Finite Food Court Healing Pickups — ONLY consumed if hurt and NEVER respawn!
            // P1 and P2 heal independently from the shared finite Food Court meal pool.
            for (int i = 0; i < FoodPickups.Count; i++)
            {
                var f = FoodPickups[i];
                if (f.Eaten) continue;

                if (f.Visual != null)
                {
                    f.Visual.transform.Rotate(0f, 34f * dt, 0f);
                    float bob = Mathf.Sin(Time.time * 3.2f + i * 1.1f) * 0.055f;
                    f.Visual.transform.position = new Vector3(f.Position.x, f.Position.y + bob, f.Position.z);
                }

                bool p1CanEat = p1Alive && _stats.CurrentHp < _stats.MaxHp &&
                    Mathf.Abs(pPos.y - f.Position.y) < 1.8f &&
                    (pPos.x - f.Position.x) * (pPos.x - f.Position.x) + (pPos.z - f.Position.z) * (pPos.z - f.Position.z) < 2.1f * 2.1f;

                if (p1CanEat)
                {
                    f.Eaten = true;
                    if (f.Visual != null)
                    {
                        Destroy(f.Visual);
                        f.Visual = null;
                    }
                    _stats.CurrentHp = Mathf.Min(_stats.MaxHp, _stats.CurrentHp + f.HealAmount);
                    _stats.ConsumeFoodMeal();
                    AudioSynth.Instance?.PlayChomp();
                    LastFoodEatenMessage = $"+{Mathf.RoundToInt(f.HealAmount)} HP — {f.Label.ToUpper()}! ({_stats.FoodMealsRemaining} LEFT)";
                    LastFoodEatenTimer = 2.5f;
                    OnFoodEaten?.Invoke(f);
                    continue;
                }

                bool p2CanEat = p2Alive && _coopPartner.CurrentHp < _coopPartner.MaxHp &&
                    Mathf.Abs(p2Pos.y - f.Position.y) < 1.8f &&
                    (p2Pos.x - f.Position.x) * (p2Pos.x - f.Position.x) + (p2Pos.z - f.Position.z) * (p2Pos.z - f.Position.z) < 2.1f * 2.1f;

                if (p2CanEat)
                {
                    f.Eaten = true;
                    if (f.Visual != null)
                    {
                        Destroy(f.Visual);
                        f.Visual = null;
                    }
                    _coopPartner.Heal(f.HealAmount);
                    _stats.ConsumeFoodMeal();
                    AudioSynth.Instance?.PlayChomp();
                    LastFoodEatenMessage = $"P2 +{Mathf.RoundToInt(f.HealAmount)} HP — {f.Label.ToUpper()}! ({_stats.FoodMealsRemaining} LEFT)";
                    LastFoodEatenTimer = 2.5f;
                    OnFoodEaten?.Invoke(f);
                }
            }
        }
    }
}
