using System.Collections.Generic;
using UnityEngine;

namespace LetThemEat.Mall
{
    public struct WallBox
    {
        public float MinX, MaxX, MinZ, MaxZ;
        public float MinY, MaxY;
        public bool IsStoreWall;

        public bool ContainsXZ(float x, float z, float radius)
        {
            return x + radius > MinX && x - radius < MaxX && z + radius > MinZ && z - radius < MaxZ;
        }

        public bool BlocksAtHeight(float y) => y >= MinY - 0.1f && y < MaxY - 0.1f;
    }

    public struct RampVolume
    {
        public float MinX, MaxX, MinZ, MaxZ;
        public float LowY, HighY;
        /// <summary>0=+X, 1=-X, 2=+Z, 3=-Z ascending direction; -1 = flat upper floor slab</summary>
        public int AscendDir;

        public bool SampleHeight(float x, float z, float currentY, out float y, out Vector3 slopeNormal)
        {
            y = 0f;
            slopeNormal = Vector3.up;
            if (x < MinX || x > MaxX || z < MinZ || z > MaxZ) return false;
            if (AscendDir < 0)
            {
                // Upper 2nd-story floor deck: only land on it if player is near or above the deck height!
                if (currentY + 1.35f < HighY) return false;
                y = HighY;
                return true;
            }
            float t = 0f;
            switch (AscendDir)
            {
                case 0: t = Mathf.InverseLerp(MinX, MaxX, x); slopeNormal = new Vector3(-(HighY - LowY), MaxX - MinX, 0f).normalized; break;
                case 1: t = Mathf.InverseLerp(MaxX, MinX, x); slopeNormal = new Vector3((HighY - LowY), MaxX - MinX, 0f).normalized; break;
                case 2: t = Mathf.InverseLerp(MinZ, MaxZ, z); slopeNormal = new Vector3(0f, MaxZ - MinZ, -(HighY - LowY)).normalized; break;
                case 3: t = Mathf.InverseLerp(MaxZ, MinZ, z); slopeNormal = new Vector3(0f, MaxZ - MinZ, (HighY - LowY)).normalized; break;
            }
            float sample = Mathf.Lerp(LowY, HighY, Mathf.Clamp01(t));
            if (currentY + 1.5f < sample) return false;
            y = sample;
            return true;
        }
    }

    public struct StoreRoomInfo
    {
        public string StoreName;
        public Rect BoundsXZ;
        public Vector3 ChestPosition;
        public Vector3 DoorwayPosition;
        public Color ThemeColor;
        public bool IsAnchorDepartmentStore;
        public bool HasRiskShrine;
        public Vector3 RiskShrinePosition;
        public int FloorLevel;
    }

    /// <summary>
    /// Procedurally generates a 2-STORY American Megamall inspired by Mall of America & Woodfield Mall:
    /// - Floor 1: Sunlit Grand Court Atrium, 4 concourse wings, enterable inline stores w/ chests
    /// - Floor 2 (Y = 4.6): Wrap-around upper mezzanine balcony walkways overlooking the Grand Court,
    ///   connected by 4 criss-cross sloped escalators (amazing for Megabonk slide boosts & tactical drops!)
    /// - Large Anchor Department Stores (SEARS-style) at wing ends containing High-Risk Ambush Shrines!
    /// - Pinned hook: locked yellow "EMPLOYEES ONLY" maintenance door reserved for the future Backrooms area.
    /// </summary>
    public class MallGenerator : MonoBehaviour
    {
        public const float SecondFloorY = 4.6f;

        public int Seed { get; private set; }
        public float HalfExtent { get; private set; } = 74f;

        public readonly List<WallBox> Walls = new List<WallBox>();
        public readonly List<RampVolume> Ramps = new List<RampVolume>();
        public readonly List<StoreRoomInfo> Stores = new List<StoreRoomInfo>();
        public readonly List<Vector3> ZombieSpawnPoints = new List<Vector3>();
        public Vector3 BackroomsDoorPosition { get; private set; }

        private GameObject _mallRoot;
        private Shader _litShader;

        private static readonly string[] InlineStoreNames =
        {
            "HARDWARE DEPOT", "SPORTING GOODS", "SNEAKER PALACE", "ARCADE 99",
            "PAINT & AUTO", "FOOD COURT GRILL", "OPTICAL OUTLET", "SURPLUS GEAR",
            "MALL PHARMACY", "CAMPING WORLD", "WORKBENCH PLUS", "SKATE SHOP"
        };

        private static readonly string[] AnchorStoreNames =
        {
            "SEARS-ISH ANCHOR", "WOODFIELD DEPT. STORE", "MEGA-PENNEY ANCHOR", "NORTHSTAR DEPT."
        };

        private static readonly Color[] NeonColors =
        {
            new Color(1.00f, 0.30f, 0.45f),
            new Color(0.18f, 0.88f, 0.96f),
            new Color(1.00f, 0.78f, 0.16f),
            new Color(0.62f, 0.36f, 1.00f),
            new Color(0.28f, 0.95f, 0.54f),
            new Color(1.00f, 0.52f, 0.16f)
        };

        public void Generate(int seed)
        {
            Seed = seed;
            if (_mallRoot != null) Destroy(_mallRoot);
            _mallRoot = new GameObject($"Procedural2StoryMall_Seed_{seed}");
            _mallRoot.transform.SetParent(transform, false);

            Walls.Clear();
            Ramps.Clear();
            Stores.Clear();
            ZombieSpawnPoints.Clear();

            _litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var rng = new System.Random(seed);

            HalfExtent = 74f;
            float atr = 18f;

            // 1. Floor 1 Ground Slab (Bright retro terrazzo)
            CreateBox("MallGroundFloor", new Vector3(0f, -0.5f, 0f), new Vector3(HalfExtent * 2f + 12f, 1f, HalfExtent * 2f + 12f), new Color(0.84f, 0.82f, 0.77f));
            // Grand Court Atrium Center Tile
            CreateBox("GrandCourtTile", new Vector3(0f, 0.02f, 0f), new Vector3(28f, 0.05f, 28f), new Color(0.95f, 0.87f, 0.72f));
            CreateBox("GrandCourtFountainPad", new Vector3(0f, 0.04f, 0f), new Vector3(11f, 0.05f, 11f), new Color(0.24f, 0.78f, 0.84f));

            // 4 Grand Court Support Columns spanning both stories!
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * 14f;
                float sz = (i < 2 ? -1f : 1f) * 14f;
                AddWallBox(sx - 1.0f, sx + 1.0f, sz - 1.0f, sz + 1.0f, 0f, 10.5f, new Color(0.90f, 0.89f, 0.86f), false);
            }

            // 2. FULL 2ND-STORY MEZZANINE RING OVERLOOKING THE GRAND COURT (Woodfield / MOA style!)
            BuildUpperDeck(-24f, 24f, 16f, 23f, new Color(0.76f, 0.80f, 0.88f));   // North Balcony
            BuildUpperDeck(-24f, 24f, -23f, -16f, new Color(0.76f, 0.80f, 0.88f)); // South Balcony
            BuildUpperDeck(16f, 23f, -16f, 16f, new Color(0.76f, 0.80f, 0.88f));   // East Balcony
            BuildUpperDeck(-23f, -16f, -16f, 16f, new Color(0.76f, 0.80f, 0.88f)); // West Balcony

            // Upper floor chests perched on the 2nd-story balconies!
            Stores.Add(new StoreRoomInfo
            {
                StoreName = "2F NORTH OVERLOOK KIOSK",
                BoundsXZ = new Rect(-6f, 17f, 12f, 5f),
                ChestPosition = new Vector3(0f, SecondFloorY, 19.5f),
                DoorwayPosition = new Vector3(0f, SecondFloorY, 16.5f),
                ThemeColor = new Color(0.22f, 0.92f, 1f),
                FloorLevel = 2
            });
            Stores.Add(new StoreRoomInfo
            {
                StoreName = "2F SOUTH OVERLOOK KIOSK",
                BoundsXZ = new Rect(-6f, -22f, 12f, 5f),
                ChestPosition = new Vector3(0f, SecondFloorY, -19.5f),
                DoorwayPosition = new Vector3(0f, SecondFloorY, -16.5f),
                ThemeColor = new Color(1.0f, 0.42f, 0.62f),
                FloorLevel = 2
            });

            // 4 Wide Sloped Escalators connecting Floor 1 <-> Floor 2!
            BuildEscalator(5.5f, 16f, -15f, -3f, 2, new Color(0.24f, 0.82f, 0.96f));   // Ascends +Z to North Balcony
            BuildEscalator(-16f, -5.5f, 3f, 15f, 3, new Color(1.00f, 0.44f, 0.58f));   // Ascends -Z to South Balcony
            BuildEscalator(3f, 15f, 5.5f, 16f, 0, new Color(0.32f, 0.90f, 0.62f));     // Ascends +X to East Balcony
            BuildEscalator(-15f, -3f, -16f, -5.5f, 1, new Color(1.00f, 0.78f, 0.20f)); // Ascends -X to West Balcony

            // 3. Four Randomized Concourse Wings (Floor 1)
            float wingHalfW = 7.6f;
            float northLen = 38f + rng.Next(0, 10);
            float southLen = 38f + rng.Next(0, 10);
            float eastLen  = 38f + rng.Next(0, 10);
            float westLen  = 38f + rng.Next(0, 10);

            CreateBox("RunnerN", new Vector3(0f, 0.02f, (atr + northLen) * 0.5f), new Vector3(5.8f, 0.04f, northLen - atr), new Color(0.96f, 0.50f, 0.36f));
            CreateBox("RunnerS", new Vector3(0f, 0.02f, -(atr + southLen) * 0.5f), new Vector3(5.8f, 0.04f, southLen - atr), new Color(0.96f, 0.50f, 0.36f));
            CreateBox("RunnerE", new Vector3((atr + eastLen) * 0.5f, 0.02f, 0f), new Vector3(eastLen - atr, 0.04f, 5.8f), new Color(0.30f, 0.80f, 0.68f));
            CreateBox("RunnerW", new Vector3(-(atr + westLen) * 0.5f, 0.02f, 0f), new Vector3(westLen - atr, 0.04f, 5.8f), new Color(0.30f, 0.80f, 0.68f));

            // 4. Enterable Inline Stores along Concourses
            int idx = 0;
            BuildWingStoresZ(atr + 5f, northLen - 2f,  wingHalfW, +1, rng, ref idx);
            BuildWingStoresZ(atr + 5f, northLen - 2f, -wingHalfW, -1, rng, ref idx);
            BuildWingStoresZ(-(southLen - 2f), -(atr + 5f),  wingHalfW, +1, rng, ref idx);
            BuildWingStoresZ(-(southLen - 2f), -(atr + 5f), -wingHalfW, -1, rng, ref idx);
            BuildWingStoresX(atr + 5f, eastLen - 2f,   wingHalfW, +1, rng, ref idx);
            BuildWingStoresX(atr + 5f, eastLen - 2f,  -wingHalfW, -1, rng, ref idx);
            BuildWingStoresX(-(westLen - 2f), -(atr + 5f),   wingHalfW, +1, rng, ref idx);
            BuildWingStoresX(-(westLen - 2f), -(atr + 5f),  -wingHalfW, -1, rng, ref idx);

            // 5. TWO MASSIVE ANCHOR DEPARTMENT STORES (SEARS-Style!) at North & South Wing Ends with RISK SHRINES!
            BuildAnchorDepartmentStore(-14f, 14f, northLen, northLen + 20f, doorSide: 2, AnchorStoreNames[rng.Next(0, 2)], new Color(0.20f, 0.52f, 0.96f));
            BuildAnchorDepartmentStore(-14f, 14f, -(southLen + 20f), -southLen, doorSide: 3, AnchorStoreNames[2 + rng.Next(0, 2)], new Color(0.95f, 0.28f, 0.36f));

            // End walls for East & West wings + Pinned Secret Backrooms Maintenance Door!
            AddWallBox(eastLen, eastLen + 1.5f, -wingHalfW - 10f, wingHalfW + 10f, 0f, 9f, new Color(0.66f, 0.70f, 0.76f), false);
            AddWallBox(-westLen - 1.5f, -westLen, -wingHalfW - 10f, wingHalfW + 10f, 0f, 9f, new Color(0.66f, 0.70f, 0.76f), false);

            // TODO(Backrooms): Pinned secret "EMPLOYEES ONLY" buzzing yellow maintenance door on West Wing end-cap
            BackroomsDoorPosition = new Vector3(-westLen + 0.15f, 0f, 0f);
            CreateBox("PinnedBackroomsDoor", new Vector3(-westLen + 0.15f, 1.8f, 0f), new Vector3(0.4f, 3.6f, 2.4f), new Color(0.96f, 0.88f, 0.38f));

            // Outer Containment Perimeter
            float b = HalfExtent;
            AddWallBox(-b, b, b - 1.2f, b + 1.2f, 0f, 10f, new Color(0.58f, 0.62f, 0.70f), false);
            AddWallBox(-b, b, -b - 1.2f, -b + 1.2f, 0f, 10f, new Color(0.58f, 0.62f, 0.70f), false);
            AddWallBox(b - 1.2f, b + 1.2f, -b, b, 0f, 10f, new Color(0.58f, 0.62f, 0.70f), false);
            AddWallBox(-b - 1.2f, -b + 1.2f, -b, b, 0f, 10f, new Color(0.58f, 0.62f, 0.70f), false);

            ZombieSpawnPoints.Add(new Vector3(0f, 0f, northLen - 4f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -(southLen - 4f)));
            ZombieSpawnPoints.Add(new Vector3(eastLen - 4f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-(westLen - 4f), 0f, 0f));
        }

        private void BuildUpperDeck(float minX, float maxX, float minZ, float maxZ, Color color)
        {
            Ramps.Add(new RampVolume { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, LowY = SecondFloorY, HighY = SecondFloorY, AscendDir = -1 });
            CreateBox("UpperMezzanineDeck",
                new Vector3((minX + maxX) * 0.5f, SecondFloorY - 0.25f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX, 0.5f, maxZ - minZ), color);
        }

        private void BuildEscalator(float minX, float maxX, float minZ, float maxZ, int dir, Color accent)
        {
            Ramps.Add(new RampVolume { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, LowY = 0f, HighY = SecondFloorY, AscendDir = dir });
            float cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f;
            float dx = maxX - minX, dz = maxZ - minZ;
            bool alongX = (dir == 0 || dir == 1);
            float run = alongX ? dx : dz;
            float hyp = Mathf.Sqrt(run * run + SecondFloorY * SecondFloorY);
            float ang = Mathf.Atan2(SecondFloorY, run) * Mathf.Rad2Deg;

            var go = CreateBox("MallEscalator", new Vector3(cx, SecondFloorY * 0.5f - 0.1f, cz),
                alongX ? new Vector3(hyp, 0.32f, dz) : new Vector3(dx, 0.32f, hyp), accent);
            if (dir == 0) go.transform.rotation = Quaternion.Euler(0f, 0f, ang);
            else if (dir == 1) go.transform.rotation = Quaternion.Euler(0f, 0f, -ang);
            else if (dir == 2) go.transform.rotation = Quaternion.Euler(-ang, 0f, 0f);
            else go.transform.rotation = Quaternion.Euler(ang, 0f, 0f);
        }

        private void BuildAnchorDepartmentStore(float minX, float maxX, float minZ, float maxZ, int doorSide, string storeName, Color theme)
        {
            float t = 0.85f, h = 9.0f, doorW = 8.5f;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            Color wallCol = new Color(0.86f, 0.87f, 0.90f);

            CreateBox("AnchorFloor", new Vector3(midX, 0.03f, midZ), new Vector3(maxX - minX - 1f, 0.05f, maxZ - minZ - 1f), Color.Lerp(theme, Color.white, 0.74f));

            // Department Store interior display pillars
            AddWallBox(midX - 6.5f, midX - 5.0f, midZ - 1.5f, midZ + 1.5f, 0f, 8.8f, wallCol, true);
            AddWallBox(midX + 5.0f, midX + 6.5f, midZ - 1.5f, midZ + 1.5f, 0f, 8.8f, wallCol, true);

            if (doorSide == 2)
            {
                AddWallBox(minX, midX - doorW * 0.5f, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorNeonSign", new Vector3(midX, h + 0.6f, minZ - 0.1f), new Vector3(14f, 1.3f, 0.5f), theme);
            }
            else
            {
                AddWallBox(minX, midX - doorW * 0.5f, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorNeonSign", new Vector3(midX, h + 0.6f, maxZ + 0.1f), new Vector3(14f, 1.3f, 0.5f), theme);
            }

            Vector3 chestPos = new Vector3(midX - 8f, 0f, midZ);
            Vector3 shrinePos = new Vector3(midX + 8f, 0f, midZ);

            Stores.Add(new StoreRoomInfo
            {
                StoreName = storeName,
                BoundsXZ = new Rect(minX, minZ, maxX - minX, maxZ - minZ),
                ChestPosition = chestPos,
                DoorwayPosition = new Vector3(midX, 0f, doorSide == 2 ? minZ : maxZ),
                ThemeColor = theme,
                IsAnchorDepartmentStore = true,
                HasRiskShrine = true,
                RiskShrinePosition = shrinePos,
                FloorLevel = 1
            });
        }

        private void BuildWingStoresZ(float zStart, float zEnd, float wallX, int dirX, System.Random rng, ref int idx)
        {
            float cursor = zStart;
            while (cursor + 10f < zEnd)
            {
                float len = Mathf.Min(zEnd - cursor, rng.Next(10, 14));
                float depth = rng.Next(9, 13);
                float xA = wallX, xB = wallX + dirX * depth;
                BuildInlineStore(Mathf.Min(xA, xB), Mathf.Max(xA, xB), cursor + 0.5f, cursor + len - 0.5f, dirX > 0 ? 0 : 1, rng, ref idx);
                cursor += len;
            }
        }

        private void BuildWingStoresX(float xStart, float xEnd, float wallZ, int dirZ, System.Random rng, ref int idx)
        {
            float cursor = xStart;
            while (cursor + 10f < xEnd)
            {
                float len = Mathf.Min(xEnd - cursor, rng.Next(10, 14));
                float depth = rng.Next(9, 13);
                float zA = wallZ, zB = wallZ + dirZ * depth;
                BuildInlineStore(cursor + 0.5f, cursor + len - 0.5f, Mathf.Min(zA, zB), Mathf.Max(zA, zB), dirZ > 0 ? 2 : 3, rng, ref idx);
                cursor += len;
            }
        }

        private void BuildInlineStore(float minX, float maxX, float minZ, float maxZ, int doorSide, System.Random rng, ref int idx)
        {
            Color theme = NeonColors[idx % NeonColors.Length];
            string storeName = InlineStoreNames[(idx + rng.Next(0, InlineStoreNames.Length)) % InlineStoreNames.Length];
            idx++;

            float t = 0.7f, h = 4.5f, doorW = 4.2f;
            Color wallCol = new Color(0.90f, 0.89f, 0.85f);
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;

            CreateBox("StoreFloor", new Vector3(midX, 0.03f, midZ), new Vector3(maxX - minX - 0.5f, 0.04f, maxZ - minZ - 0.5f), Color.Lerp(theme, Color.white, 0.68f));

            Vector3 doorPos, chestPos;
            if (doorSide == 0)
            {
                AddWallBox(minX, minX + t, minZ, midZ - doorW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, midZ + doorW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                CreateBox("NeonSign", new Vector3(minX - 0.1f, h + 0.45f, midZ), new Vector3(0.4f, 0.85f, maxZ - minZ - 0.6f), theme);
                doorPos = new Vector3(minX, 0f, midZ); chestPos = new Vector3(maxX - 2.5f, 0f, midZ);
            }
            else if (doorSide == 1)
            {
                AddWallBox(maxX - t, maxX, minZ, midZ - doorW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, midZ + doorW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                CreateBox("NeonSign", new Vector3(maxX + 0.1f, h + 0.45f, midZ), new Vector3(0.4f, 0.85f, maxZ - minZ - 0.6f), theme);
                doorPos = new Vector3(maxX, 0f, midZ); chestPos = new Vector3(minX + 2.5f, 0f, midZ);
            }
            else if (doorSide == 2)
            {
                AddWallBox(minX, midX - doorW * 0.5f, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("NeonSign", new Vector3(midX, h + 0.45f, minZ - 0.1f), new Vector3(maxX - minX - 0.6f, 0.85f, 0.4f), theme);
                doorPos = new Vector3(midX, 0f, minZ); chestPos = new Vector3(midX, 0f, maxZ - 2.5f);
            }
            else
            {
                AddWallBox(minX, midX - doorW * 0.5f, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("NeonSign", new Vector3(midX, h + 0.45f, maxZ + 0.1f), new Vector3(maxX - minX - 0.6f, 0.85f, 0.4f), theme);
                doorPos = new Vector3(midX, 0f, maxZ); chestPos = new Vector3(midX, 0f, minZ + 2.5f);
            }

            Stores.Add(new StoreRoomInfo
            {
                StoreName = storeName, BoundsXZ = new Rect(minX, minZ, maxX - minX, maxZ - minZ),
                ChestPosition = chestPos, DoorwayPosition = doorPos, ThemeColor = theme, FloorLevel = 1
            });
        }

        private void AddWallBox(float minX, float maxX, float minZ, float maxZ, float minY, float maxY, Color color, bool isStore)
        {
            if (maxX - minX < 0.2f || maxZ - minZ < 0.2f) return;
            Walls.Add(new WallBox { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, MinY = minY, MaxY = maxY, IsStoreWall = isStore });
            CreateBox("MallWall", new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, (minZ + maxZ) * 0.5f),
                new Vector3(maxX - minX, maxY - minY, maxZ - minZ), color);
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_mallRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mat = new Material(_litShader);
            mat.color = color;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public Vector2 ResolveWallsXZ(float x, float z, float radius, float currentY = 0f)
        {
            float clamped = HalfExtent - 1.6f - radius;
            x = Mathf.Clamp(x, -clamped, clamped);
            z = Mathf.Clamp(z, -clamped, clamped);

            for (int i = 0; i < Walls.Count; i++)
            {
                var w = Walls[i];
                if (!w.BlocksAtHeight(currentY)) continue;
                if (x + radius <= w.MinX || x - radius >= w.MaxX || z + radius <= w.MinZ || z - radius >= w.MaxZ)
                    continue;

                float nearestX = Mathf.Clamp(x, w.MinX, w.MaxX);
                float nearestZ = Mathf.Clamp(z, w.MinZ, w.MaxZ);
                float dx = x - nearestX, dz = z - nearestZ;
                float distSq = dx * dx + dz * dz;
                if (distSq < radius * radius)
                {
                    if (distSq > 0.00001f)
                    {
                        float d = Mathf.Sqrt(distSq);
                        x += (dx / d) * (radius - d);
                        z += (dz / d) * (radius - d);
                    }
                    else
                    {
                        float dL = Mathf.Abs(x - w.MinX), dR = Mathf.Abs(w.MaxX - x);
                        float dB = Mathf.Abs(z - w.MinZ), dT = Mathf.Abs(w.MaxZ - z);
                        float m = Mathf.Min(Mathf.Min(dL, dR), Mathf.Min(dB, dT));
                        if (m == dL) x = w.MinX - radius;
                        else if (m == dR) x = w.MaxX + radius;
                        else if (m == dB) z = w.MinZ - radius;
                        else z = w.MaxZ + radius;
                    }
                }
            }
            return new Vector2(x, z);
        }

        public float SampleFloorHeight(float x, float z, out Vector3 normal, float currentY = 0f)
        {
            float bestY = 0f;
            normal = Vector3.up;
            for (int i = 0; i < Ramps.Count; i++)
            {
                if (Ramps[i].SampleHeight(x, z, currentY, out float ry, out Vector3 rn))
                {
                    if (ry > bestY) { bestY = ry; normal = rn; }
                }
            }
            return bestY;
        }
    }
}
