using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Mall
{
    public struct WallBox
    {
        public float MinX, MaxX, MinZ, MaxZ;
        public float MinY, MaxY;
        public bool IsStoreWall;
        public bool IsLowObstacle;
        public bool IsRailing;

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

    public enum StoreLightStyle
    {
        BrightWhite,
        WarmWhite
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
        public StoreLightStyle LightStyle;
        public bool IsGatedStore;
        public List<Vector3> BonusChestPositions;
    }

    public class StoreShutterInfo
    {
        public string StoreName;
        public float MinX, MaxX, MinZ, MaxZ;
        public Vector3 Center;
        public float Hp;
        public float MaxHp;
        public bool Broken;
        public int WallIndex;
        public GameObject VisualRoot;
        public float HitFlash;

        // Visual feedback state for impact shake & spark flash recovery
        public Vector3 BaseVisualPos;
        public Vector3 BaseVisualScale = Vector3.one;
        public List<MeshRenderer> SlatRenderers;
        public List<Color> SlatBaseColors;
    }

    public class GlassDoorInfo
    {
        public string DoorName;
        public Vector3 DoorCenter;
        public Vector3 InwardNormal;
        public Vector3 VestibuleCenter;
        public Vector3 InsideDropPos;
        public float DoorWidth = 6.2f;
        public bool IsOpen;
        public int BlockingWallIndex;
        public Transform LeftLeafPivot;
        public Transform RightLeafPivot;
        public Transform FrameRoot;
        public Vector3 FrameBasePos;
        public MeshRenderer StatusBeaconRenderer;
    }

    public struct FoodCourtZone
    {
        public string ZoneName;
        public Rect BoundsXZ;
        public float FloorY;
        public List<Vector3> FoodPositions;
    }

    public struct SegwaySpawnPoint
    {
        public Vector3 Position;
        public float Yaw;
        public string ZoneLabel;
    }

    /// <summary>
    /// Tracks a group of renderers belonging to an escalator or 2F mezzanine deck/railing segment
    /// so the dynamic below-2F camera can hide occluding geometry intersecting the camera->player sightline.
    /// </summary>
    public class OccluderGroup
    {
        public string Label;
        public bool IsEscalator;
        public Bounds WorldBounds;
        public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>();
        public bool CurrentlyOccluding;
        public float KeepHiddenTimer;
    }

    /// <summary>
    /// Procedurally generates a sprawling 2-STORY American Megamall inspired by Mall of America & Woodfield Mall:
    /// - Floor 1: Brightly-lit glossy terrazzo Grand Court Atrium (36x36 open well), 4 wide 24u concourse wings,
    ///   enterable inline stores with unique Warm White (2900K) vs Bright White (6000K) interior lighting & chests
    /// - Floor 2 (Y = 8.8): Wrap-around 13u-wide upper mezzanine balcony walkways overlooking the Grand Court,
    ///   connected by 4 outer-edge brushed-steel escalators (clear sightlines + awesome slide boosts & tactical drops!)
    /// - Large Anchor Department Stores (SEARS-style) at wing ends containing High-Risk Ambush Shrines!
    /// - Gated / Shuttered High-Value Gun Stores with destructible steel security shutters & 3x Supply Chests!
    /// - 2 Dedicated No-Loot Food Court Healing Zones (1F warm dining alcove + 2F balcony terrace) with finite food!
    /// - 4 Dead-End Double Glass Mall Doors with exterior vestibules & banging hordes (openable with [F]!).
    /// - Pinned hook: locked yellow "EMPLOYEES ONLY" maintenance door reserved for the future Backrooms area.
    /// </summary>
    public class MallGenerator : MonoBehaviour
    {
        public const float SecondFloorY = 8.8f;
        public const float DefaultShutterMaxHp = 360f;

        public int Seed { get; private set; }
        public MallScaleConfig ScaleConfig { get; private set; } = new MallScaleConfig();
        public float HalfExtent { get; private set; } = 118f;
        public float Floor2Y { get; private set; } = 8.8f;
        public float WellHalf { get; private set; } = 18.0f;
        public float MezOuter { get; private set; } = 31.0f;
        public float WingHalfW { get; private set; } = 12.0f;

        public readonly List<WallBox> Walls = new List<WallBox>();
        public readonly List<RampVolume> Ramps = new List<RampVolume>();
        public readonly List<StoreRoomInfo> Stores = new List<StoreRoomInfo>();
        public readonly List<StoreShutterInfo> Shutters = new List<StoreShutterInfo>();
        public readonly List<GlassDoorInfo> GlassDoors = new List<GlassDoorInfo>();
        public readonly List<FoodCourtZone> FoodCourts = new List<FoodCourtZone>();
        public readonly List<Vector3> ZombieSpawnPoints = new List<Vector3>();
        public readonly List<SegwaySpawnPoint> SegwaySpawnPoints = new List<SegwaySpawnPoint>();
        public readonly List<OccluderGroup> EscalatorOccluders = new List<OccluderGroup>();
        public readonly List<OccluderGroup> UpperFloorOccluders = new List<OccluderGroup>();
        public Vector3 BackroomsDoorPosition { get; private set; }

        public StoreShutterInfo LastHitShutter { get; private set; }
        public float LastHitShutterTimer { get; private set; }

        public int BreachedDoorCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < GlassDoors.Count; i++)
                    if (GlassDoors[i].IsOpen) count++;
                return count;
            }
        }

        private GameObject _mallRoot;
        private Shader _litShader;
        private Shader _floorShader;
        private Transform _fountainWaterTransform;
        private Transform _fountainJetTransform;

        // Realistic shopping mall architectural & color-temperature lighting palette
        private static readonly Color BrightWhiteLightColor = new Color(0.941f, 0.969f, 1.000f); // #F0F7FF (6000K crisp retail)
        private static readonly Color WarmWhiteLightColor   = new Color(1.000f, 0.894f, 0.710f); // #FFE4B5 (2900K cozy boutique)
        private static readonly Color MallTerrazzoColor     = new Color(0.76f, 0.78f, 0.80f);
        private static readonly Color GrandCourtInlayColor  = new Color(0.80f, 0.77f, 0.72f);
        private static readonly Color MallPlasterWallColor  = new Color(0.82f, 0.83f, 0.85f);
        private static readonly Color DarkGraniteBaseboard  = new Color(0.18f, 0.20f, 0.24f);
        private static readonly Color CeilingFixtureWhite   = new Color(0.96f, 0.985f, 1.00f);
        private static readonly Color HazardAmberColor      = new Color(1.00f, 0.70f, 0.10f);
        private static readonly Color HazardBlackColor      = new Color(0.11f, 0.12f, 0.14f);

        private static readonly string[] InlineStoreNames =
        {
            "HARDWARE DEPOT", "SPORTING GOODS", "SNEAKER PALACE", "ARCADE 99",
            "PAINT & AUTO", "COFFEE ROASTERS", "OPTICAL OUTLET", "SURPLUS GEAR",
            "MALL PHARMACY", "CAMPING WORLD", "WORKBENCH PLUS", "SKATE SHOP"
        };

        private static readonly string[] GatedStoreNames =
        {
            "GUNS & AMMO", "PAWN & FIREARMS", "SURPLUS ARMORY"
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

        private struct InlineStoreSlot
        {
            public float MinX, MaxX, MinZ, MaxZ;
            public int DoorSide;
            public int WingId;
        }

        public void Generate(int seed, MallScaleConfig scaleConfig = null)
        {
            Seed = seed;
            if (_mallRoot != null) Destroy(_mallRoot);
            _mallRoot = new GameObject($"Procedural2StoryMall_Seed_{seed}");
            _mallRoot.transform.SetParent(transform, false);

            Walls.Clear();
            Ramps.Clear();
            Stores.Clear();
            Shutters.Clear();
            GlassDoors.Clear();
            FoodCourts.Clear();
            ZombieSpawnPoints.Clear();
            SegwaySpawnPoints.Clear();
            EscalatorOccluders.Clear();
            UpperFloorOccluders.Clear();
            LastHitShutter = null;
            LastHitShutterTimer = 0f;
            _fountainWaterTransform = null;
            _fountainJetTransform = null;

            _litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _floorShader = Shader.Find("LetThemEat/RealisticMallFloorURP");
            var rng = new System.Random(seed);

            ScaleConfig = scaleConfig ?? GameDatabase.EnsureLoaded().MallScale ?? new MallScaleConfig();
            HalfExtent = ScaleConfig.halfExtent;
            Floor2Y = ScaleConfig.floor2Y;
            WellHalf = ScaleConfig.wellHalf;
            MezOuter = ScaleConfig.mezOuter;
            WingHalfW = ScaleConfig.wingHalfW;
            float atr = MezOuter;

            // 1. Floor 1 Ground Slab (Glossy polished stone/marble terrazzo across the 236x236 footprint)
            CreateFloorBox("MallGroundFloor",
                new Vector3(0f, -0.5f, 0f),
                new Vector3(HalfExtent * 2f + 16f, 1f, HalfExtent * 2f + 16f),
                MallTerrazzoColor, BrightWhiteLightColor, smoothness: 0.90f, tileScale: 0.55f, ceilingStripIntensity: 0.78f);

            // Grand Court Atrium Center Tile (Warm stone inlay + polished slate-marble centerpiece)
            CreateFloorBox("GrandCourtTile",
                new Vector3(0f, 0.02f, 0f),
                new Vector3(WellHalf * 2f + 8f, 0.05f, WellHalf * 2f + 8f),
                GrandCourtInlayColor, new Color(0.98f, 0.97f, 0.95f), smoothness: 0.90f, tileScale: 0.45f, ceilingStripIntensity: 0.72f,
                groutColor: new Color(0.48f, 0.45f, 0.41f));
            CreateFloorBox("GrandCourtFountainPad",
                new Vector3(0f, 0.04f, 0f),
                new Vector3(16f, 0.05f, 16f),
                new Color(0.54f, 0.60f, 0.64f), BrightWhiteLightColor, smoothness: 0.92f, tileScale: 0.75f, ceilingStripIntensity: 0.80f,
                groutColor: new Color(0.32f, 0.36f, 0.40f));

            // Grand Court Center Fountain at (0, 0) — scaled horizontally, keeps hoppable low stone rim (MaxY = 0.85f)
            BuildGrandCourtFountain();

            // 4 Grand Court Support Columns at the mezzanine inner corners (clear of open atrium & outer-edge escalators)
            float colOff = WellHalf + 1.3f;
            float colTop = Floor2Y + 12.0f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * colOff;
                float sz = (i < 2 ? -1f : 1f) * colOff;
                AddWallBox(sx - 1.15f, sx + 1.15f, sz - 1.15f, sz + 1.15f, 0f, colTop, MallPlasterWallColor, false);
            }

            // 2. FULL 2ND-STORY MEZZANINE RING OVERLOOKING THE GRAND COURT (13u-wide balconies, Y = 8.8!)
            BuildUpperDeck("UpperDeckNorth", -MezOuter, MezOuter, WellHalf, MezOuter, MallTerrazzoColor);
            BuildUpperDeck("UpperDeckSouth", -MezOuter, MezOuter, -MezOuter, -WellHalf, MallTerrazzoColor);
            BuildUpperDeck("UpperDeckEast", WellHalf, MezOuter, -WellHalf, WellHalf, MallTerrazzoColor);
            BuildUpperDeck("UpperDeckWest", -MezOuter, -WellHalf, -WellHalf, WellHalf, MallTerrazzoColor);

            // Upper floor chests perched on the 2nd-story balconies!
            float mezMid = (WellHalf + MezOuter) * 0.5f;
            Stores.Add(new StoreRoomInfo
            {
                StoreName = "2F NORTH OVERLOOK KIOSK",
                BoundsXZ = new Rect(-8f, WellHalf + 2.5f, 16f, 8f),
                ChestPosition = new Vector3(0f, Floor2Y, mezMid),
                DoorwayPosition = new Vector3(0f, Floor2Y, WellHalf + 1.2f),
                ThemeColor = new Color(0.22f, 0.92f, 1f),
                FloorLevel = 2,
                LightStyle = StoreLightStyle.BrightWhite
            });
            Stores.Add(new StoreRoomInfo
            {
                StoreName = "2F SOUTH OVERLOOK KIOSK",
                BoundsXZ = new Rect(-8f, -MezOuter + 2.5f, 16f, 8f),
                ChestPosition = new Vector3(0f, Floor2Y, -mezMid),
                DoorwayPosition = new Vector3(0f, Floor2Y, -WellHalf - 1.2f),
                ThemeColor = new Color(1.0f, 0.42f, 0.62f),
                FloorLevel = 2,
                LightStyle = StoreLightStyle.WarmWhite
            });

            // 4 Wide Sloped Brushed-Steel Escalators hugging the outer edges/corners of the enlarged wellHalf=18 atrium!
            // Leaves the entire central plaza & all 4 concourse centerlines 100% open; spans 0 -> Floor2Y (8.8).
            Color escalatorRailTrim = new Color(0.76f, 0.78f, 0.82f);
            float escW = 4.2f;
            float escStart = 1.0f;
            BuildEscalator("EscalatorEastNE",  WellHalf - escW, WellHalf, escStart, WellHalf, 2, escalatorRailTrim);       // Ascends +Z into North Balcony
            BuildEscalator("EscalatorWestSW",  -WellHalf, -WellHalf + escW, -WellHalf, -escStart, 3, escalatorRailTrim);   // Ascends -Z into South Balcony
            BuildEscalator("EscalatorNorthNW", -WellHalf, -escStart, WellHalf - escW, WellHalf, 1, escalatorRailTrim);     // Ascends -X into West Balcony
            BuildEscalator("EscalatorSouthSE", escStart, WellHalf, -WellHalf, -WellHalf + escW, 0, escalatorRailTrim);     // Ascends +X into East Balcony

            // 2F Inner Glass Balcony Railings along atrium edges (clean open gaps at all 4 escalator landings; hop over to drop to 1F!)
            BuildUpperBalconyRailings(escW);

            // 3. Four Spacious Randomized Concourse Wings (Floor 1 — 24u-wide grand concourses)
            float wingHalfW = WingHalfW;
            float northLen = 68f + rng.Next(0, 12);
            float southLen = 68f + rng.Next(0, 12);
            float eastLen  = 78f + rng.Next(0, 14);
            float westLen  = 78f + rng.Next(0, 14);

            // Polished stone concourse centerpiece runners
            Color nsRunnerCol = new Color(0.71f, 0.68f, 0.63f);
            Color ewRunnerCol = new Color(0.68f, 0.71f, 0.75f);
            CreateFloorBox("RunnerN", new Vector3(0f, 0.02f, (atr + northLen) * 0.5f), new Vector3(8.6f, 0.04f, northLen - atr), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.90f, tileScale: 0.68f, ceilingStripIntensity: 0.80f);
            CreateFloorBox("RunnerS", new Vector3(0f, 0.02f, -(atr + southLen) * 0.5f), new Vector3(8.6f, 0.04f, southLen - atr), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.90f, tileScale: 0.68f, ceilingStripIntensity: 0.80f);
            CreateFloorBox("RunnerE", new Vector3((atr + eastLen) * 0.5f, 0.02f, 0f), new Vector3(eastLen - atr, 0.04f, 8.6f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.90f, tileScale: 0.68f, ceilingStripIntensity: 0.80f);
            CreateFloorBox("RunnerW", new Vector3(-(atr + westLen) * 0.5f, 0.02f, 0f), new Vector3(westLen - atr, 0.04f, 8.6f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.90f, tileScale: 0.68f, ceilingStripIntensity: 0.80f);

            // 4 Low Hoppable Mall Planters/Benches centered along the wide concourses (clear of doorways, Food Courts & escalators)
            BuildConcoursePlanters();

            // Glowing bright-white ceiling fixture trim bars along concourses & Grand Court mezzanine perimeter
            BuildConcourseCeilingFixtures(atr, wingHalfW, northLen, southLen, eastLen, westLen);

            // 4. Enterable Inline Stores along Concourses (designate 2-3 Gated Gun/Armory Stores spread across wings!)
            var inlineSlots = new List<InlineStoreSlot>();
            CollectWingStoresZ(atr + 4f, northLen - 2f,  wingHalfW, +1, 0, rng, inlineSlots);
            CollectWingStoresZ(atr + 4f, northLen - 2f, -wingHalfW, -1, 0, rng, inlineSlots);
            CollectWingStoresZ(-(southLen - 2f), -(atr + 4f),  wingHalfW, +1, 1, rng, inlineSlots);
            CollectWingStoresZ(-(southLen - 2f), -(atr + 4f), -wingHalfW, -1, 1, rng, inlineSlots);
            CollectWingStoresX(atr + 4f, eastLen - 2f,   wingHalfW, +1, 2, rng, inlineSlots);
            CollectWingStoresX(atr + 4f, eastLen - 2f,  -wingHalfW, -1, 2, rng, inlineSlots);
            CollectWingStoresX(-(westLen - 2f), -(atr + 4f),   wingHalfW, +1, 3, rng, inlineSlots);
            CollectWingStoresX(-(westLen - 2f), -(atr + 4f),  -wingHalfW, -1, 3, rng, inlineSlots);

            int foodCourtSlotIndex = -1;
            if (inlineSlots.Count > 0)
            {
                // Pick one spacious Floor 1 inline slot for the dedicated warm-lit Dining Court Alcove (ZERO chests/shutters/shrines!)
                float bestArea = -1f;
                for (int i = 0; i < inlineSlots.Count; i++)
                {
                    var s = inlineSlots[i];
                    float area = (s.MaxX - s.MinX) * (s.MaxZ - s.MinZ);
                    if (area > bestArea) bestArea = area;
                }
                var bigCandidates = new List<int>();
                for (int i = 0; i < inlineSlots.Count; i++)
                {
                    var s = inlineSlots[i];
                    float area = (s.MaxX - s.MinX) * (s.MaxZ - s.MinZ);
                    if (area >= bestArea - 32f) bigCandidates.Add(i);
                }
                foodCourtSlotIndex = bigCandidates[rng.Next(0, bigCandidates.Count)];
            }

            int availableInlineCount = inlineSlots.Count - (foodCourtSlotIndex >= 0 ? 1 : 0);
            int gatedTarget = Mathf.Min(availableInlineCount, rng.Next(2, 4)); // Guaranteed 2 or 3 gated stores
            var gatedIndices = new HashSet<int>();
            var usedWings = new HashSet<int>();
            var candidateOrder = new List<int>(availableInlineCount);
            for (int i = 0; i < inlineSlots.Count; i++)
            {
                if (i == foodCourtSlotIndex) continue;
                candidateOrder.Add(i);
            }
            for (int i = candidateOrder.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                int tmp = candidateOrder[i];
                candidateOrder[i] = candidateOrder[j];
                candidateOrder[j] = tmp;
            }
            // First pass: pick from distinct concourse wings so gated stores are spread around the mall
            for (int i = 0; i < candidateOrder.Count && gatedIndices.Count < gatedTarget; i++)
            {
                int slotIdx = candidateOrder[i];
                if (usedWings.Add(inlineSlots[slotIdx].WingId))
                    gatedIndices.Add(slotIdx);
            }
            // Fallback pass if needed
            for (int i = 0; i < candidateOrder.Count && gatedIndices.Count < gatedTarget; i++)
            {
                gatedIndices.Add(candidateOrder[i]);
            }

            // Shuffle GatedStoreNames so each gated store gets a distinct iconic firearm/armory name
            var shuffledGatedNames = new List<string>(GatedStoreNames);
            for (int i = shuffledGatedNames.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                string tmp = shuffledGatedNames[i];
                shuffledGatedNames[i] = shuffledGatedNames[j];
                shuffledGatedNames[j] = tmp;
            }

            int idx = 0;
            int gatedBuilt = 0;
            for (int i = 0; i < inlineSlots.Count; i++)
            {
                var slot = inlineSlots[i];
                if (i == foodCourtSlotIndex)
                {
                    BuildFloor1FoodCourtAlcove(slot, rng);
                    continue;
                }
                bool isGated = gatedIndices.Contains(i);
                string gatedName = isGated ? shuffledGatedNames[gatedBuilt++ % shuffledGatedNames.Count] : null;
                BuildInlineStore(slot.MinX, slot.MaxX, slot.MinZ, slot.MaxZ, slot.DoorSide, rng, ref idx, isGated, gatedName);
            }

            // Dedicated Floor 2 Upper Balcony Terrace Food Court (NO LOOT — finite healing food pickups only!)
            BuildFloor2BalconyFoodCourt(rng);

            // 5. TWO MASSIVE ANCHOR DEPARTMENT STORES (SEARS-Style!) at North & South Wing Ends with RISK SHRINES + Side Double Glass Exits!
            BuildAnchorDepartmentStore(-22f, 22f, northLen, northLen + 30f, doorSide: 2, AnchorStoreNames[rng.Next(0, 2)], new Color(0.20f, 0.58f, 0.98f), glassExitSide: +1, glassExitName: "NORTH ANCHOR EXIT", lightStyle: StoreLightStyle.BrightWhite);
            BuildAnchorDepartmentStore(-22f, 22f, -(southLen + 30f), -southLen, doorSide: 3, AnchorStoreNames[2 + rng.Next(0, 2)], new Color(0.96f, 0.28f, 0.36f), glassExitSide: -1, glassExitName: "SOUTH ANCHOR EXIT", lightStyle: StoreLightStyle.WarmWhite);

            // 6. East & West Wing Dead-End Walls with Double Glass Mall Entrance Doors + Exterior Vestibules!
            Color endWallCol = MallPlasterWallColor;
            float glassHalfW = 4.2f;
            float endWallH = 12.5f;

            // East Wing Dead-End Double Glass Entrance
            AddWallBox(eastLen, eastLen + 1.6f, -wingHalfW - 18f, -glassHalfW, 0f, endWallH, endWallCol, false);
            AddWallBox(eastLen, eastLen + 1.6f, glassHalfW, wingHalfW + 18f, 0f, endWallH, endWallCol, false);
            CreateBox("EastExitTransom", new Vector3(eastLen + 0.8f, 8.85f, 0f), new Vector3(1.6f, 7.3f, glassHalfW * 2f), endWallCol);
            BuildGlassEntranceDoor("EAST PARKING EXIT", new Vector3(eastLen + 0.70f, 0f, 0f), Vector3.left, glassHalfW * 2f);

            // West Wing Dead-End Double Glass Entrance
            AddWallBox(-westLen - 1.6f, -westLen, -wingHalfW - 18f, -glassHalfW, 0f, endWallH, endWallCol, false);
            AddWallBox(-westLen - 1.6f, -westLen, glassHalfW, wingHalfW + 18f, 0f, endWallH, endWallCol, false);
            CreateBox("WestExitTransom", new Vector3(-westLen - 0.8f, 8.85f, 0f), new Vector3(1.6f, 7.3f, glassHalfW * 2f), endWallCol);
            BuildGlassEntranceDoor("WEST PARKING EXIT", new Vector3(-westLen - 0.70f, 0f, 0f), Vector3.right, glassHalfW * 2f);

            // TODO(Backrooms): Pinned secret "EMPLOYEES ONLY" buzzing yellow maintenance door tucked on the solid West Wing side wall (clear of glass exit)
            BackroomsDoorPosition = new Vector3(-westLen + 0.15f, 0f, -8.5f);
            CreateBox("PinnedBackroomsDoor", new Vector3(-westLen + 0.15f, 1.9f, -8.5f), new Vector3(0.45f, 3.8f, 2.6f), new Color(0.92f, 0.78f, 0.24f), 0.35f);

            // Outer Containment Perimeter (236x236 footprint)
            float b = HalfExtent;
            float outerH = Floor2Y + 8.0f;
            Color outerWallCol = new Color(0.72f, 0.74f, 0.78f);
            AddWallBox(-b, b, b - 1.4f, b + 1.4f, 0f, outerH, outerWallCol, false);
            AddWallBox(-b, b, -b - 1.4f, -b + 1.4f, 0f, outerH, outerWallCol, false);
            AddWallBox(b - 1.4f, b + 1.4f, -b, b, 0f, outerH, outerWallCol, false);
            AddWallBox(-b - 1.4f, -b + 1.4f, -b, b, 0f, outerH, outerWallCol, false);

            // Zone-distributed spawn points across all 4 wings, mid-concourses & 2F mezzanine corners
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, northLen - 5f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -(southLen - 5f)));
            ZombieSpawnPoints.Add(new Vector3(eastLen - 5f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-(westLen - 5f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, (atr + northLen) * 0.5f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -(atr + southLen) * 0.5f));
            ZombieSpawnPoints.Add(new Vector3((atr + eastLen) * 0.5f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-(atr + westLen) * 0.5f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(mezMid, Floor2Y, mezMid));
            ZombieSpawnPoints.Add(new Vector3(-mezMid, Floor2Y, -mezMid));

            PopulateSegwaySpawnPoints(northLen, southLen, eastLen, westLen);
        }

        private void PopulateSegwaySpawnPoints(float northLen, float southLen, float eastLen, float westLen)
        {
            // (1) 4 Concourse wings' security kiosks / dead-end-near-door areas (1 per wing)
            TryAddSegwaySpawnPoint(new Vector3(-6.8f, 0f, 38.0f), 160f, "North Wing Security");
            TryAddSegwaySpawnPoint(new Vector3(6.8f, 0f, -38.0f), -20f, "South Wing Security");
            TryAddSegwaySpawnPoint(new Vector3(eastLen - 5.5f, 0f, 6.2f), -110f, "East Exit Security");
            TryAddSegwaySpawnPoint(new Vector3(-(westLen - 5.5f), 0f, 6.2f), 110f, "West Exit Security");

            // (2) 1 at Grand Court near the center fountain (outside 8.4x8.4 fountain)
            TryAddSegwaySpawnPoint(new Vector3(6.8f, 0f, 6.5f), -135f, "Grand Court Fountain");

            // (3) 1 at each Anchor Dept Store entrance
            TryAddSegwaySpawnPoint(new Vector3(7.0f, 0f, northLen - 3.6f), 180f, "North Anchor Entrance");
            TryAddSegwaySpawnPoint(new Vector3(-7.0f, 0f, -(southLen - 3.6f)), 0f, "South Anchor Entrance");

            // (4) 1 on 2F near each escalator top (guaranteed outside 2F Food Court terrace!)
            float mezMid = (WellHalf + MezOuter) * 0.5f;
            TryAddSegwaySpawnPoint(new Vector3(WellHalf - 2.1f, Floor2Y, WellHalf + 4.8f), -90f, "2F North Escalator Top");
            TryAddSegwaySpawnPoint(new Vector3(-(WellHalf - 2.1f), Floor2Y, -(WellHalf + 4.8f)), 90f, "2F South Escalator Top");
            TryAddSegwaySpawnPoint(new Vector3(mezMid, Floor2Y, -(WellHalf - 2.4f)), 180f, "2F East Escalator Top",
                fallbackPos: new Vector3(mezMid, Floor2Y, -MezOuter + 3.2f));
            TryAddSegwaySpawnPoint(new Vector3(-mezMid, Floor2Y, WellHalf - 2.4f), 0f, "2F West Escalator Top",
                fallbackPos: new Vector3(-mezMid, Floor2Y, MezOuter - 3.2f));
        }

        private void TryAddSegwaySpawnPoint(Vector3 candidate, float yaw, string label, Vector3? fallbackPos = null)
        {
            Vector3 chosen = candidate;
            if (IsPointInFoodCourt(chosen, 1.0f))
            {
                if (fallbackPos.HasValue && !IsPointInFoodCourt(fallbackPos.Value, 1.0f))
                    chosen = fallbackPos.Value;
                else
                    return;
            }

            Vector2 safeXZ = ResolveWallsXZ(chosen.x, chosen.z, 0.85f, chosen.y);
            float floorY = SampleFloorHeight(safeXZ.x, safeXZ.y, out _, chosen.y);
            Vector3 finalPos = new Vector3(safeXZ.x, floorY, safeXZ.y);
            if (IsPointInFoodCourt(finalPos, 0.8f)) return;

            SegwaySpawnPoints.Add(new SegwaySpawnPoint
            {
                Position = finalPos,
                Yaw = yaw,
                ZoneLabel = label
            });
        }

        private void BuildConcourseCeilingFixtures(float atr, float wingHalfW, float northLen, float southLen, float eastLen, float westLen)
        {
            // Keep concourse ceiling trim high (just below Floor2Y) so below-2F camera never clips fixtures
            float trimY = Floor2Y - 0.82f;
            float fixtureH = 0.18f;
            float fixtureW = 0.30f;

            // North & South concourse glowing bright-white ceiling fixture trim bars along both fascia edges
            BuildConcourseWingLightsZ(atr + 3.5f, northLen - 1.5f, wingHalfW, trimY, fixtureW, fixtureH);
            BuildConcourseWingLightsZ(-(southLen - 1.5f), -(atr + 3.5f), wingHalfW, trimY, fixtureW, fixtureH);

            // East & West concourse glowing bright-white ceiling fixture trim bars along both fascia edges
            BuildConcourseWingLightsX(atr + 3.5f, eastLen - 1.5f, wingHalfW, trimY, fixtureW, fixtureH);
            BuildConcourseWingLightsX(-(westLen - 1.5f), -(atr + 3.5f), wingHalfW, trimY, fixtureW, fixtureH);

            // Grand Court 2F mezzanine inner soffit bright-white cove light bars (tracked in UpperFloorOccluders)
            float coveY = Floor2Y - 0.36f;
            float coveSpan = WellHalf * 2f - 0.4f;
            RegisterUpperOccluderBox("AtriumCoveLightN", new Vector3(0f, coveY, WellHalf + 0.05f), new Vector3(coveSpan, 0.16f, 0.24f), CeilingFixtureWhite, 1.35f);
            RegisterUpperOccluderBox("AtriumCoveLightS", new Vector3(0f, coveY, -WellHalf - 0.05f), new Vector3(coveSpan, 0.16f, 0.24f), CeilingFixtureWhite, 1.35f);
            RegisterUpperOccluderBox("AtriumCoveLightE", new Vector3(WellHalf + 0.05f, coveY, 0f), new Vector3(0.24f, 0.16f, coveSpan), CeilingFixtureWhite, 1.35f);
            RegisterUpperOccluderBox("AtriumCoveLightW", new Vector3(-WellHalf - 0.05f, coveY, 0f), new Vector3(0.24f, 0.16f, coveSpan), CeilingFixtureWhite, 1.35f);
        }

        private void RegisterUpperOccluderBox(string name, Vector3 pos, Vector3 scale, Color color, float emissiveStrength = 0f)
        {
            var go = CreateBox(name, pos, scale, color, emissiveStrength);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                var grp = new OccluderGroup
                {
                    Label = name,
                    IsEscalator = false,
                    WorldBounds = new Bounds(pos, scale)
                };
                grp.Renderers.Add(mr);
                UpperFloorOccluders.Add(grp);
            }
        }

        private void BuildConcourseWingLightsZ(float zMin, float zMax, float wingHalfW, float y, float width, float height)
        {
            float span = zMax - zMin;
            if (span < 2f) return;
            float midZ = (zMin + zMax) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (wingHalfW - 0.24f);
                CreateBox("ConcourseCeilingTrimZ", new Vector3(x, y, midZ), new Vector3(width, height, span), CeilingFixtureWhite, 1.40f);
                for (float z = zMin + 4.5f; z <= zMax - 3.0f; z += 9.5f)
                {
                    CreateBox("ConcourseLightSconceZ", new Vector3(side * (wingHalfW - 1.25f), y + 0.14f, z), new Vector3(1.85f, 0.14f, 0.32f), CeilingFixtureWhite, 1.45f);
                }
            }
        }

        private void BuildConcourseWingLightsX(float xMin, float xMax, float wingHalfW, float y, float width, float height)
        {
            float span = xMax - xMin;
            if (span < 2f) return;
            float midX = (xMin + xMax) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = side * (wingHalfW - 0.24f);
                CreateBox("ConcourseCeilingTrimX", new Vector3(midX, y, z), new Vector3(span, height, width), CeilingFixtureWhite, 1.40f);
                for (float x = xMin + 4.5f; x <= xMax - 3.0f; x += 9.5f)
                {
                    CreateBox("ConcourseLightSconceX", new Vector3(x, y + 0.14f, side * (wingHalfW - 1.25f)), new Vector3(0.32f, 0.14f, 1.85f), CeilingFixtureWhite, 1.45f);
                }
            }
        }

        private void BuildUpperDeck(string label, float minX, float maxX, float minZ, float maxZ, Color color)
        {
            Ramps.Add(new RampVolume { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, LowY = Floor2Y, HighY = Floor2Y, AscendDir = -1 });
            Vector3 center = new Vector3((minX + maxX) * 0.5f, Floor2Y - 0.28f, (minZ + maxZ) * 0.5f);
            Vector3 scale = new Vector3(maxX - minX, 0.56f, maxZ - minZ);
            var go = CreateFloorBox(label, center, scale,
                color, BrightWhiteLightColor, smoothness: 0.89f, tileScale: 0.65f, ceilingStripIntensity: 0.74f);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                var grp = new OccluderGroup
                {
                    Label = label,
                    IsEscalator = false,
                    WorldBounds = new Bounds(center, scale)
                };
                grp.Renderers.Add(mr);
                UpperFloorOccluders.Add(grp);
            }
        }

        private void BuildEscalator(string label, float minX, float maxX, float minZ, float maxZ, int dir, Color railAccent)
        {
            Ramps.Add(new RampVolume { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, LowY = 0f, HighY = Floor2Y, AscendDir = dir });
            float cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f;
            float dx = maxX - minX, dz = maxZ - minZ;
            bool alongX = (dir == 0 || dir == 1);
            float run = alongX ? dx : dz;
            float hyp = Mathf.Sqrt(run * run + Floor2Y * Floor2Y);
            float ang = Mathf.Atan2(Floor2Y, run) * Mathf.Rad2Deg;

            Quaternion slopeRot;
            if (dir == 0) slopeRot = Quaternion.Euler(0f, 0f, ang);
            else if (dir == 1) slopeRot = Quaternion.Euler(0f, 0f, -ang);
            else if (dir == 2) slopeRot = Quaternion.Euler(-ang, 0f, 0f);
            else slopeRot = Quaternion.Euler(ang, 0f, 0f);

            var occ = new OccluderGroup
            {
                Label = label,
                IsEscalator = true,
                WorldBounds = new Bounds(
                    new Vector3(cx, (Floor2Y + 0.9f) * 0.5f, cz),
                    new Vector3(dx, Floor2Y + 0.9f, dz))
            };

            // Brushed-steel escalator deck
            Color brushedSteel = new Color(0.62f, 0.65f, 0.70f);
            var go = CreateBox(label, new Vector3(cx, Floor2Y * 0.5f - 0.12f, cz),
                alongX ? new Vector3(hyp, 0.34f, dz) : new Vector3(dx, 0.34f, hyp),
                brushedSteel, smoothness: 0.64f, metallic: 0.78f);
            go.transform.rotation = slopeRot;
            var deckMr = go.GetComponent<MeshRenderer>();
            if (deckMr != null) occ.Renderers.Add(deckMr);

            // Brushed-steel balustrade & dark rubber handrail (visual only — zero collision changes)
            float railOffset = (alongX ? dz : dx) * 0.5f - 0.18f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 railPos = alongX
                    ? new Vector3(cx, Floor2Y * 0.5f + 0.45f, cz + side * railOffset)
                    : new Vector3(cx + side * railOffset, Floor2Y * 0.5f + 0.45f, cz);
                Vector3 railScale = alongX
                    ? new Vector3(hyp, 0.24f, 0.24f)
                    : new Vector3(0.24f, 0.24f, hyp);
                var rail = CreateBox("EscalatorSafetyRail", railPos, railScale, railAccent, smoothness: 0.66f, metallic: 0.72f);
                rail.transform.rotation = slopeRot;
                var railMr = rail.GetComponent<MeshRenderer>();
                if (railMr != null) occ.Renderers.Add(railMr);

                Vector3 capPos = railPos + Vector3.up * 0.14f;
                Vector3 capScale = alongX
                    ? new Vector3(hyp, 0.08f, 0.26f)
                    : new Vector3(0.26f, 0.08f, hyp);
                var cap = CreateBox("EscalatorHandrailCap", capPos, capScale, DarkGraniteBaseboard, smoothness: 0.52f, metallic: 0.08f);
                cap.transform.rotation = slopeRot;
                var capMr = cap.GetComponent<MeshRenderer>();
                if (capMr != null) occ.Renderers.Add(capMr);
            }

            EscalatorOccluders.Add(occ);
        }

        private void BuildAnchorDepartmentStore(float minX, float maxX, float minZ, float maxZ, int doorSide, string storeName, Color theme, int glassExitSide, string glassExitName, StoreLightStyle lightStyle)
        {
            float t = 1.0f, h = 12.5f, doorW = 12.0f, glassHalfW = 4.2f;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            Color wallCol = MallPlasterWallColor;

            Color lightColor = GetStoreLightColor(lightStyle);
            Color baseTile = lightStyle == StoreLightStyle.WarmWhite
                ? new Color(0.76f, 0.67f, 0.54f)   // Warm travertine/wood-toned glossy tiles
                : new Color(0.84f, 0.86f, 0.89f);  // Bright glossy retail porcelain tiles
            Color groutCol = lightStyle == StoreLightStyle.WarmWhite
                ? new Color(0.45f, 0.39f, 0.31f)
                : new Color(0.43f, 0.46f, 0.51f);
            Color anchorFloor = Color.Lerp(baseTile, theme, 0.08f);

            CreateFloorBox("AnchorFloor",
                new Vector3(midX, 0.03f, midZ),
                new Vector3(maxX - minX - 1f, 0.05f, maxZ - minZ - 1f),
                anchorFloor, lightColor, smoothness: 0.90f, tileScale: 0.58f, ceilingStripIntensity: 0.82f, groutColor: groutCol);

            // Real Unity Point Light + glowing interior ceiling light strip meshes matching store color temperature
            CreateStorePointLight($"{storeName}_AnchorLight", new Vector3(midX, 8.6f, midZ), lightColor, range: 38f, intensity: 2.1f);
            BuildStoreCeilingLightStrips(minX + t + 0.45f, maxX - t - 0.45f, minZ + t + 0.45f, maxZ - t - 0.45f, h - 0.65f, lightColor, isAnchor: true);

            // Department Store interior display pillars (scaled cleanly for the 44x30 department store)
            AddWallBox(midX - 10.6f, midX - 8.4f, midZ - 2.0f, midZ + 2.0f, 0f, h - 0.4f, wallCol, true);
            AddWallBox(midX + 8.4f, midX + 10.6f, midZ - 2.0f, midZ + 2.0f, 0f, h - 0.4f, wallCol, true);

            if (doorSide == 2)
            {
                AddWallBox(minX, midX - doorW * 0.5f, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorNeonSign", new Vector3(midX, h + 0.75f, minZ - 0.1f), new Vector3(20f, 1.5f, 0.6f), theme, 0.85f);
            }
            else
            {
                AddWallBox(minX, midX - doorW * 0.5f, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                CreateBox("AnchorNeonSign", new Vector3(midX, h + 0.75f, maxZ + 0.1f), new Vector3(20f, 1.5f, 0.6f), theme, 0.85f);
            }

            // Side walls: place exterior Double Glass Vestibule on glassExitSide (+1 = East, -1 = West)
            if (glassExitSide > 0)
            {
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, midZ - glassHalfW, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, midZ + glassHalfW, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorExitTransom", new Vector3(maxX - t * 0.5f, 8.85f, midZ), new Vector3(t, 7.3f, glassHalfW * 2f), wallCol);
                BuildGlassEntranceDoor(glassExitName, new Vector3(maxX - t * 0.5f, 0f, midZ), Vector3.left, glassHalfW * 2f);
            }
            else
            {
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, midZ - glassHalfW, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, midZ + glassHalfW, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorExitTransom", new Vector3(minX + t * 0.5f, 8.85f, midZ), new Vector3(t, 7.3f, glassHalfW * 2f), wallCol);
                BuildGlassEntranceDoor(glassExitName, new Vector3(minX + t * 0.5f, 0f, midZ), Vector3.right, glassHalfW * 2f);
            }

            Vector3 chestPos = new Vector3(midX - 13.5f, 0f, midZ);
            Vector3 shrinePos = new Vector3(midX + 13.5f, 0f, midZ);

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
                FloorLevel = 1,
                LightStyle = lightStyle
            });
        }

        private void BuildGlassEntranceDoor(string doorName, Vector3 doorCenter, Vector3 inwardNormal, float doorWidth)
        {
            inwardNormal.y = 0f;
            inwardNormal.Normalize();
            Vector3 outward = -inwardNormal;
            Vector3 tangent = new Vector3(-inwardNormal.z, 0f, inwardNormal.x);

            float halfW = doorWidth * 0.5f;
            float vestDepth = 9.5f;
            float wallT = 0.95f;
            float vestHalfW = halfW + 1.45f;

            // Exterior vestibule dark concrete floor + backlit dusk parking-lot ceiling glow
            Vector3 vestCenter = doorCenter + outward * (vestDepth * 0.5f + 0.45f);
            bool alongX = Mathf.Abs(inwardNormal.x) > 0.5f;
            Vector3 vestFloorScale = alongX
                ? new Vector3(vestDepth + 0.9f, 0.06f, vestHalfW * 2f + 0.7f)
                : new Vector3(vestHalfW * 2f + 0.7f, 0.06f, vestDepth + 0.9f);
            CreateBox($"{doorName}_VestibuleFloor", new Vector3(vestCenter.x, 0.02f, vestCenter.z), vestFloorScale, new Color(0.20f, 0.23f, 0.28f));

            Vector3 lampScale = alongX ? new Vector3(2.8f, 0.18f, doorWidth * 0.74f) : new Vector3(doorWidth * 0.74f, 0.18f, 2.8f);
            CreateBox($"{doorName}_ParkingLight", new Vector3(vestCenter.x, 6.4f, vestCenter.z), lampScale, new Color(0.55f, 0.78f, 0.96f), 0.75f);

            // Exterior vestibule containment walls (3-sided alcove behind the glass)
            Color vestWallCol = new Color(0.32f, 0.35f, 0.42f);
            AddOrientedWallBox(doorCenter + outward * (vestDepth + wallT * 0.5f),
                alongX ? wallT : vestHalfW * 2f + wallT,
                alongX ? vestHalfW * 2f + wallT : wallT,
                0f, 7.2f, vestWallCol, false);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 sideCenter = doorCenter + outward * (vestDepth * 0.5f + 0.4f) + tangent * (side * (vestHalfW + wallT * 0.5f));
                AddOrientedWallBox(sideCenter,
                    alongX ? vestDepth + 0.8f : wallT,
                    alongX ? wallT : vestDepth + 0.8f,
                    0f, 7.2f, vestWallCol, false);
            }

            // Blocking WallBox across the closed glass threshold (disabled on OpenGlassDoor without shifting indices)
            int blockingIdx = Walls.Count;
            float blockSX = alongX ? 1.05f : doorWidth;
            float blockSZ = alongX ? doorWidth : 1.05f;
            Walls.Add(new WallBox
            {
                MinX = doorCenter.x - blockSX * 0.5f,
                MaxX = doorCenter.x + blockSX * 0.5f,
                MinZ = doorCenter.z - blockSZ * 0.5f,
                MaxZ = doorCenter.z + blockSZ * 0.5f,
                MinY = 0f,
                MaxY = 5.2f,
                IsStoreWall = false
            });

            // Double glass door visual frame & hinged panels (local +Z = inward into mall)
            var frameRoot = new GameObject($"{doorName}_DoubleGlassFrame").transform;
            frameRoot.SetParent(_mallRoot.transform, false);
            frameRoot.position = doorCenter;
            frameRoot.rotation = Quaternion.LookRotation(inwardNormal, Vector3.up);

            Color aluminum = new Color(0.60f, 0.65f, 0.72f);
            Color darkTrim = new Color(0.24f, 0.27f, 0.33f);
            Material glassMat = CreateGlassMaterial(new Color(0.55f, 0.82f, 0.96f, 0.34f));

            // Outer door jambs & transom header
            CreateLocalBox("LeftJamb", frameRoot, new Vector3(-halfW - 0.14f, 2.6f, 0f), new Vector3(0.28f, 5.2f, 0.48f), darkTrim);
            CreateLocalBox("RightJamb", frameRoot, new Vector3(halfW + 0.14f, 2.6f, 0f), new Vector3(0.28f, 5.2f, 0.48f), darkTrim);
            CreateLocalBox("TopHeader", frameRoot, new Vector3(0f, 5.06f, 0f), new Vector3(doorWidth + 0.56f, 0.32f, 0.50f), darkTrim);

            // Overhead status beacon bar (sky-blue when closed -> pulsing crimson when breached!)
            var beaconGo = CreateLocalBox("DoorStatusBeacon", frameRoot, new Vector3(0f, 5.46f, 0.14f), new Vector3(doorWidth * 0.76f, 0.34f, 0.26f), new Color(0.32f, 0.86f, 1.0f), 0.95f);

            // Left & Right hinged double glass door leaves
            float leafW = halfW - 0.08f;
            Transform leftPivot = BuildGlassDoorLeaf("LeftGlassLeaf", frameRoot, new Vector3(-halfW, 0f, 0f), +1f, leafW, aluminum, glassMat);
            Transform rightPivot = BuildGlassDoorLeaf("RightGlassLeaf", frameRoot, new Vector3(halfW, 0f, 0f), -1f, leafW, aluminum, glassMat);

            GlassDoors.Add(new GlassDoorInfo
            {
                DoorName = doorName,
                DoorCenter = doorCenter,
                InwardNormal = inwardNormal,
                VestibuleCenter = doorCenter + outward * 4.2f,
                InsideDropPos = doorCenter + inwardNormal * 4.2f,
                DoorWidth = doorWidth,
                IsOpen = false,
                BlockingWallIndex = blockingIdx,
                LeftLeafPivot = leftPivot,
                RightLeafPivot = rightPivot,
                FrameRoot = frameRoot,
                FrameBasePos = doorCenter,
                StatusBeaconRenderer = beaconGo.GetComponent<MeshRenderer>()
            });
        }

        private Transform BuildGlassDoorLeaf(string leafName, Transform parent, Vector3 hingeLocalPos, float dirSign, float leafW, Color aluminum, Material glassMat)
        {
            var pivot = new GameObject(leafName).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = hingeLocalPos;
            pivot.localRotation = Quaternion.identity;

            float cx = dirSign * (leafW * 0.5f);

            // Translucent tinted glass pane
            var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pane.name = "GlassPane";
            pane.transform.SetParent(pivot, false);
            pane.transform.localPosition = new Vector3(cx, 2.48f, 0f);
            pane.transform.localScale = new Vector3(leafW - 0.18f, 4.44f, 0.09f);
            var col = pane.GetComponent<Collider>();
            if (col != null) Destroy(col);
            pane.GetComponent<MeshRenderer>().sharedMaterial = glassMat;

            // Metallic aluminum frame rails & stiles
            CreateLocalBox("TopRail", pivot, new Vector3(cx, 4.76f, 0f), new Vector3(leafW, 0.24f, 0.16f), aluminum);
            CreateLocalBox("KickPlate", pivot, new Vector3(cx, 0.26f, 0f), new Vector3(leafW, 0.46f, 0.18f), aluminum);
            CreateLocalBox("HingeStile", pivot, new Vector3(dirSign * 0.09f, 2.48f, 0f), new Vector3(0.18f, 4.84f, 0.16f), aluminum);
            CreateLocalBox("MeetingStile", pivot, new Vector3(dirSign * (leafW - 0.09f), 2.48f, 0f), new Vector3(0.18f, 4.84f, 0.16f), aluminum);

            // Horizontal aluminum push-bar across waist height
            CreateLocalBox("AluminumPushBar", pivot, new Vector3(cx, 1.50f, 0f), new Vector3(leafW * 0.80f, 0.14f, 0.30f), new Color(0.78f, 0.82f, 0.88f));
            return pivot;
        }

        public bool OpenGlassDoor(int index)
        {
            if (index < 0 || index >= GlassDoors.Count) return false;
            var door = GlassDoors[index];
            if (door.IsOpen) return false;

            door.IsOpen = true;
            if (door.BlockingWallIndex >= 0 && door.BlockingWallIndex < Walls.Count)
            {
                var w = Walls[door.BlockingWallIndex];
                w.MinY = -999f;
                w.MaxY = -999f;
                Walls[door.BlockingWallIndex] = w;
            }

            if (door.FrameRoot != null) door.FrameRoot.position = door.FrameBasePos;
            if (door.LeftLeafPivot != null) door.LeftLeafPivot.localRotation = Quaternion.Euler(0f, -108f, 0f);
            if (door.RightLeafPivot != null) door.RightLeafPivot.localRotation = Quaternion.Euler(0f, 108f, 0f);

            if (door.StatusBeaconRenderer != null && door.StatusBeaconRenderer.sharedMaterial != null)
            {
                Color crimson = new Color(1.00f, 0.16f, 0.22f);
                var mat = door.StatusBeaconRenderer.sharedMaterial;
                mat.color = crimson;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", crimson);
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", 1.15f);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", crimson * 1.4f);
            }

            ZombieSpawnPoints.Add(door.VestibuleCenter);
            return true;
        }

        private void AddOrientedWallBox(Vector3 center, float sizeX, float sizeZ, float minY, float maxY, Color color, bool isStore)
        {
            AddWallBox(center.x - sizeX * 0.5f, center.x + sizeX * 0.5f, center.z - sizeZ * 0.5f, center.z + sizeZ * 0.5f, minY, maxY, color, isStore);
        }

        private Material CreateGlassMaterial(Color tint)
        {
            Shader glassShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(glassShader);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // URP Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);       // Built-in Standard Transparent
            if (mat.HasProperty("_SrcBlend")) mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetInt("_ZWrite", 0);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        private GameObject CreateLocalBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, float emissiveStrength = 0f, float smoothness = 0.25f, float metallic = 0f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mat = new Material(_litShader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissiveStrength > 0f)
            {
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissiveStrength);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * (1.2f * emissiveStrength));
                }
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void CollectWingStoresZ(float zStart, float zEnd, float wallX, int dirX, int wingId, System.Random rng, List<InlineStoreSlot> slots)
        {
            float cursor = zStart;
            while (cursor + 14f < zEnd)
            {
                float len = Mathf.Min(zEnd - cursor, rng.Next(14, 20));
                float depth = rng.Next(13, 18);
                float xA = wallX, xB = wallX + dirX * depth;
                slots.Add(new InlineStoreSlot
                {
                    MinX = Mathf.Min(xA, xB),
                    MaxX = Mathf.Max(xA, xB),
                    MinZ = cursor + 0.6f,
                    MaxZ = cursor + len - 0.6f,
                    DoorSide = dirX > 0 ? 0 : 1,
                    WingId = wingId
                });
                cursor += len;
            }
        }

        private void CollectWingStoresX(float xStart, float xEnd, float wallZ, int dirZ, int wingId, System.Random rng, List<InlineStoreSlot> slots)
        {
            float cursor = xStart;
            while (cursor + 14f < xEnd)
            {
                float len = Mathf.Min(xEnd - cursor, rng.Next(14, 20));
                float depth = rng.Next(13, 18);
                float zA = wallZ, zB = wallZ + dirZ * depth;
                slots.Add(new InlineStoreSlot
                {
                    MinX = cursor + 0.6f,
                    MaxX = cursor + len - 0.6f,
                    MinZ = Mathf.Min(zA, zB),
                    MaxZ = Mathf.Max(zA, zB),
                    DoorSide = dirZ > 0 ? 2 : 3,
                    WingId = wingId
                });
                cursor += len;
            }
        }

        private void BuildInlineStore(float minX, float maxX, float minZ, float maxZ, int doorSide, System.Random rng, ref int idx, bool isGated = false, string gatedStoreName = null)
        {
            Color theme = isGated ? HazardAmberColor : NeonColors[idx % NeonColors.Length];
            string storeName = isGated && !string.IsNullOrEmpty(gatedStoreName)
                ? gatedStoreName
                : InlineStoreNames[(idx + rng.Next(0, InlineStoreNames.Length)) % InlineStoreNames.Length];
            StoreLightStyle lightStyle = isGated
                ? StoreLightStyle.BrightWhite
                : (((idx + (Seed & 1)) % 2 == 0) ? StoreLightStyle.WarmWhite : StoreLightStyle.BrightWhite);
            idx++;

            float t = 0.85f, h = 7.8f, doorW = 6.0f;
            Color wallCol = MallPlasterWallColor;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;

            // Per-store color temperature lighting & glossy interior tile floor
            Color lightColor = GetStoreLightColor(lightStyle);
            Color baseTile = lightStyle == StoreLightStyle.WarmWhite
                ? new Color(0.74f, 0.64f, 0.50f)   // Warm wood/travertine glossy tiles
                : new Color(0.84f, 0.87f, 0.90f);  // Crisp bright glossy porcelain tiles
            Color groutCol = lightStyle == StoreLightStyle.WarmWhite
                ? new Color(0.44f, 0.37f, 0.29f)
                : new Color(0.44f, 0.47f, 0.52f);
            float tileScale = lightStyle == StoreLightStyle.WarmWhite ? 0.78f : 0.70f;
            Color storeFloor = Color.Lerp(baseTile, theme, isGated ? 0.08f : 0.10f);

            CreateFloorBox("StoreFloor",
                new Vector3(midX, 0.03f, midZ),
                new Vector3(maxX - minX - 0.5f, 0.04f, maxZ - minZ - 0.5f),
                storeFloor, lightColor, smoothness: 0.89f, tileScale: tileScale, ceilingStripIntensity: 0.78f, groutColor: groutCol);

            // Real Unity Point Light + glowing interior ceiling light strip meshes matching store color temperature
            CreateStorePointLight($"{storeName}_StoreLight", new Vector3(midX, 6.2f, midZ), lightColor, range: 22f, intensity: isGated ? 2.2f : 1.9f);
            BuildStoreCeilingLightStrips(minX + t + 0.30f, maxX - t - 0.30f, minZ + t + 0.30f, maxZ - t - 0.30f, h - 0.20f, lightColor, isAnchor: false);

            Vector3 doorPos, chestPos;
            List<Vector3> bonusChests = isGated ? new List<Vector3>(2) : null;
            float latZ = Mathf.Clamp((maxZ - minZ) * 0.5f - 2.6f, 2.0f, 3.8f);
            float latX = Mathf.Clamp((maxX - minX) * 0.5f - 2.6f, 2.0f, 3.8f);

            if (doorSide == 0)
            {
                AddWallBox(minX, minX + t, minZ, midZ - doorW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, midZ + doorW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                if (isGated)
                {
                    BuildGatedHazardHeader(new Vector3(minX - 0.14f, h + 0.52f, midZ), maxZ - minZ - 0.6f, alongZ: true);
                    BuildSecurityShutter(storeName, minX, minX + t, midZ - doorW * 0.5f, midZ + doorW * 0.5f, h, alongZ: true);
                }
                else
                {
                    CreateBox("NeonSign", new Vector3(minX - 0.12f, h + 0.52f, midZ), new Vector3(0.45f, 1.0f, maxZ - minZ - 0.7f), theme, 0.85f);
                }
                doorPos = new Vector3(minX, 0f, midZ);
                chestPos = new Vector3(maxX - 3.4f, 0f, midZ);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(maxX - 5.4f, 0f, midZ - latZ));
                    bonusChests.Add(new Vector3(maxX - 5.4f, 0f, midZ + latZ));
                }
            }
            else if (doorSide == 1)
            {
                AddWallBox(maxX - t, maxX, minZ, midZ - doorW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, midZ + doorW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                if (isGated)
                {
                    BuildGatedHazardHeader(new Vector3(maxX + 0.14f, h + 0.52f, midZ), maxZ - minZ - 0.6f, alongZ: true);
                    BuildSecurityShutter(storeName, maxX - t, maxX, midZ - doorW * 0.5f, midZ + doorW * 0.5f, h, alongZ: true);
                }
                else
                {
                    CreateBox("NeonSign", new Vector3(maxX + 0.12f, h + 0.52f, midZ), new Vector3(0.45f, 1.0f, maxZ - minZ - 0.7f), theme, 0.85f);
                }
                doorPos = new Vector3(maxX, 0f, midZ);
                chestPos = new Vector3(minX + 3.4f, 0f, midZ);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(minX + 5.4f, 0f, midZ - latZ));
                    bonusChests.Add(new Vector3(minX + 5.4f, 0f, midZ + latZ));
                }
            }
            else if (doorSide == 2)
            {
                AddWallBox(minX, midX - doorW * 0.5f, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                if (isGated)
                {
                    BuildGatedHazardHeader(new Vector3(midX, h + 0.52f, minZ - 0.14f), maxX - minX - 0.6f, alongZ: false);
                    BuildSecurityShutter(storeName, midX - doorW * 0.5f, midX + doorW * 0.5f, minZ, minZ + t, h, alongZ: false);
                }
                else
                {
                    CreateBox("NeonSign", new Vector3(midX, h + 0.52f, minZ - 0.12f), new Vector3(maxX - minX - 0.7f, 1.0f, 0.45f), theme, 0.85f);
                }
                doorPos = new Vector3(midX, 0f, minZ);
                chestPos = new Vector3(midX, 0f, maxZ - 3.4f);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(midX - latX, 0f, maxZ - 5.4f));
                    bonusChests.Add(new Vector3(midX + latX, 0f, maxZ - 5.4f));
                }
            }
            else
            {
                AddWallBox(minX, midX - doorW * 0.5f, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(midX + doorW * 0.5f, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                if (isGated)
                {
                    BuildGatedHazardHeader(new Vector3(midX, h + 0.52f, maxZ + 0.14f), maxX - minX - 0.6f, alongZ: false);
                    BuildSecurityShutter(storeName, midX - doorW * 0.5f, midX + doorW * 0.5f, maxZ - t, maxZ, h, alongZ: false);
                }
                else
                {
                    CreateBox("NeonSign", new Vector3(midX, h + 0.52f, maxZ + 0.12f), new Vector3(maxX - minX - 0.7f, 1.0f, 0.45f), theme, 0.85f);
                }
                doorPos = new Vector3(midX, 0f, maxZ);
                chestPos = new Vector3(midX, 0f, minZ + 3.4f);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(midX - latX, 0f, minZ + 5.4f));
                    bonusChests.Add(new Vector3(midX + latX, 0f, minZ + 5.4f));
                }
            }

            Stores.Add(new StoreRoomInfo
            {
                StoreName = storeName,
                BoundsXZ = new Rect(minX, minZ, maxX - minX, maxZ - minZ),
                ChestPosition = chestPos,
                DoorwayPosition = doorPos,
                ThemeColor = theme,
                FloorLevel = 1,
                LightStyle = lightStyle,
                IsGatedStore = isGated,
                BonusChestPositions = bonusChests
            });
        }

        private void BuildGatedHazardHeader(Vector3 center, float span, bool alongZ)
        {
            // Dark gunmetal backing signboard
            Vector3 backScale = alongZ ? new Vector3(0.46f, 1.02f, span) : new Vector3(span, 1.02f, 0.46f);
            CreateBox("GatedHeaderBacking", center, backScale, HazardBlackColor, smoothness: 0.42f, metallic: 0.55f);

            // Top & bottom glowing amber hazard rails
            Vector3 railScale = alongZ ? new Vector3(0.52f, 0.18f, span + 0.08f) : new Vector3(span + 0.08f, 0.18f, 0.52f);
            CreateBox("GatedHeaderTopRail", center + Vector3.up * 0.42f, railScale, HazardAmberColor, emissiveStrength: 1.05f, smoothness: 0.50f);
            CreateBox("GatedHeaderBotRail", center - Vector3.up * 0.42f, railScale, HazardAmberColor, emissiveStrength: 1.05f, smoothness: 0.50f);

            // Alternating amber/black hazard blocks across the signboard face
            int stripes = Mathf.Max(5, Mathf.FloorToInt(span / 1.15f));
            float step = span / stripes;
            for (int i = 0; i < stripes; i++)
            {
                if (i % 2 != 0) continue;
                float offset = -span * 0.5f + (i + 0.5f) * step;
                Vector3 stripePos = alongZ
                    ? new Vector3(center.x, center.y, center.z + offset)
                    : new Vector3(center.x + offset, center.y, center.z);
                Vector3 stripeScale = alongZ
                    ? new Vector3(0.54f, 0.56f, step * 0.72f)
                    : new Vector3(step * 0.72f, 0.56f, 0.54f);
                CreateBox("GatedHazardBlock", stripePos, stripeScale, HazardAmberColor, emissiveStrength: 0.90f, smoothness: 0.45f);
            }
        }

        private void BuildSecurityShutter(string storeName, float minX, float maxX, float minZ, float maxZ, float height, bool alongZ)
        {
            int wallIndex = Walls.Count;
            Walls.Add(new WallBox
            {
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                MinY = 0f,
                MaxY = height,
                IsStoreWall = true
            });

            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float doorSpan = alongZ ? (maxZ - minZ) : (maxX - minX);
            float wallThick = alongZ ? (maxX - minX) : (maxZ - minZ);

            // Permanent overhead steel shutter roll-box housing (stays mounted after breach)
            Vector3 hoodPos = new Vector3(cx, height - 0.24f, cz);
            Vector3 hoodScale = alongZ
                ? new Vector3(wallThick + 0.16f, 0.50f, doorSpan + 0.24f)
                : new Vector3(doorSpan + 0.24f, 0.50f, wallThick + 0.16f);
            CreateBox($"{storeName}_ShutterHood", hoodPos, hoodScale, new Color(0.20f, 0.22f, 0.26f), smoothness: 0.55f, metallic: 0.80f);

            // Destructible shutter visual root (corrugated steel slats + side tracks)
            var visualRoot = new GameObject($"{storeName}_SecurityShutter");
            visualRoot.transform.SetParent(_mallRoot.transform, false);
            Vector3 basePos = new Vector3(cx, 0f, cz);
            visualRoot.transform.position = basePos;

            var slatRenderers = new List<MeshRenderer>(16);
            var slatBaseColors = new List<Color>(16);

            Color trackSteel = new Color(0.18f, 0.20f, 0.24f);
            Color slatLight = new Color(0.58f, 0.62f, 0.68f);
            Color slatDark  = new Color(0.42f, 0.46f, 0.52f);

            // Left & right vertical steel side guide tracks
            float trackOffset = doorSpan * 0.5f - 0.11f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 trackLocal = alongZ
                    ? new Vector3(0f, (height - 0.46f) * 0.5f, side * trackOffset)
                    : new Vector3(side * trackOffset, (height - 0.46f) * 0.5f, 0f);
                Vector3 trackScale = alongZ
                    ? new Vector3(wallThick * 0.78f, height - 0.46f, 0.22f)
                    : new Vector3(0.22f, height - 0.46f, wallThick * 0.78f);
                var trk = CreateLocalBox("ShutterSideTrack", visualRoot.transform, trackLocal, trackScale, trackSteel, 0f, smoothness: 0.60f, metallic: 0.85f);
                slatRenderers.Add(trk.GetComponent<MeshRenderer>());
                slatBaseColors.Add(trackSteel);
            }

            // Corrugated horizontal steel slats filling the doorway
            const int slatCount = 9;
            float usableH = height - 0.54f;
            float slatStep = usableH / slatCount;
            float slatSpan = doorSpan - 0.28f;
            for (int i = 0; i < slatCount; i++)
            {
                float y = 0.22f + i * slatStep + slatStep * 0.42f;
                bool isHazardBand = (i == 3);
                Color col = isHazardBand ? HazardAmberColor : (i % 2 == 0 ? slatLight : slatDark);
                float depth = (i % 2 == 0) ? wallThick * 0.46f : wallThick * 0.34f;
                float emissive = isHazardBand ? 0.55f : 0f;

                Vector3 slatScale = alongZ
                    ? new Vector3(depth, slatStep * 0.84f, slatSpan)
                    : new Vector3(slatSpan, slatStep * 0.84f, depth);
                var slat = CreateLocalBox($"ShutterSlat_{i}", visualRoot.transform, new Vector3(0f, y, 0f), slatScale, col, emissive, smoothness: 0.62f, metallic: isHazardBand ? 0.35f : 0.86f);
                slatRenderers.Add(slat.GetComponent<MeshRenderer>());
                slatBaseColors.Add(col);
            }

            // Heavy bottom steel lock bar
            Vector3 botScale = alongZ
                ? new Vector3(wallThick * 0.66f, 0.24f, slatSpan)
                : new Vector3(slatSpan, 0.24f, wallThick * 0.66f);
            var botBar = CreateLocalBox("ShutterBottomLockBar", visualRoot.transform, new Vector3(0f, 0.12f, 0f), botScale, HazardBlackColor, 0f, smoothness: 0.55f, metallic: 0.82f);
            slatRenderers.Add(botBar.GetComponent<MeshRenderer>());
            slatBaseColors.Add(HazardBlackColor);

            Shutters.Add(new StoreShutterInfo
            {
                StoreName = storeName,
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                Center = new Vector3(cx, 1.4f, cz),
                Hp = DefaultShutterMaxHp,
                MaxHp = DefaultShutterMaxHp,
                Broken = false,
                WallIndex = wallIndex,
                VisualRoot = visualRoot,
                HitFlash = 0f,
                BaseVisualPos = basePos,
                BaseVisualScale = Vector3.one,
                SlatRenderers = slatRenderers,
                SlatBaseColors = slatBaseColors
            });
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);

            if (_fountainWaterTransform != null)
            {
                float waveY = 0.28f + Mathf.Sin(Time.time * 2.4f) * 0.025f;
                var wp = _fountainWaterTransform.position;
                _fountainWaterTransform.position = new Vector3(wp.x, waveY, wp.z);
            }
            if (_fountainJetTransform != null)
            {
                float pulse = 1f + Mathf.Sin(Time.time * 6.5f) * 0.08f;
                _fountainJetTransform.localScale = new Vector3(0.32f, 1.35f * pulse, 0.32f);
            }

            if (LastHitShutterTimer > 0f)
            {
                LastHitShutterTimer = Mathf.Max(0f, LastHitShutterTimer - dt);
                if (LastHitShutter != null && LastHitShutter.Broken)
                    LastHitShutterTimer = 0f;
            }

            for (int i = 0; i < Shutters.Count; i++)
            {
                var s = Shutters[i];
                if (s.Broken || s.VisualRoot == null || s.HitFlash <= 0f) continue;

                s.HitFlash = Mathf.Max(0f, s.HitFlash - dt * 5.5f);
                float f = s.HitFlash;

                if (f > 0.001f)
                {
                    float jitter = f * 0.075f;
                    s.VisualRoot.transform.position = s.BaseVisualPos + new Vector3(
                        UnityEngine.Random.Range(-jitter, jitter),
                        UnityEngine.Random.Range(-jitter * 0.4f, jitter * 0.4f),
                        UnityEngine.Random.Range(-jitter, jitter));
                    s.VisualRoot.transform.localScale = new Vector3(
                        s.BaseVisualScale.x * (1f + f * 0.03f),
                        s.BaseVisualScale.y * (1f - f * 0.015f),
                        s.BaseVisualScale.z * (1f + f * 0.03f));
                }
                else
                {
                    s.VisualRoot.transform.position = s.BaseVisualPos;
                    s.VisualRoot.transform.localScale = s.BaseVisualScale;
                }

                ApplyShutterFlash(s, f);
            }
        }

        private static void ApplyShutterFlash(StoreShutterInfo s, float flash)
        {
            if (s.SlatRenderers == null || s.SlatBaseColors == null) return;
            Color sparkTint = new Color(1.00f, 0.92f, 0.65f);
            int count = Mathf.Min(s.SlatRenderers.Count, s.SlatBaseColors.Count);
            for (int i = 0; i < count; i++)
            {
                var mr = s.SlatRenderers[i];
                if (mr == null || mr.sharedMaterial == null) continue;
                Color c = Color.Lerp(s.SlatBaseColors[i], sparkTint, flash * 0.72f);
                var mat = mr.sharedMaterial;
                mat.color = c;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            }
        }

        public bool DamageShutterAt(Vector3 point, float radius, float dmg, out StoreShutterInfo hitShutter, out bool justBroke)
        {
            hitShutter = null;
            justBroke = false;
            if (dmg <= 0f || point.y < -0.5f || point.y > Floor2Y) return false;

            float r = Mathf.Max(0.12f, radius);
            float rSq = r * r;

            for (int i = 0; i < Shutters.Count; i++)
            {
                var s = Shutters[i];
                if (s.Broken) continue;

                float nearestX = Mathf.Clamp(point.x, s.MinX, s.MaxX);
                float nearestZ = Mathf.Clamp(point.z, s.MinZ, s.MaxZ);
                float dx = point.x - nearestX;
                float dz = point.z - nearestZ;
                if (dx * dx + dz * dz > rSq) continue;

                s.Hp = Mathf.Max(0f, s.Hp - dmg);
                s.HitFlash = 1f;
                LastHitShutter = s;
                LastHitShutterTimer = 3.5f;
                hitShutter = s;

                if (s.VisualRoot != null)
                {
                    s.VisualRoot.transform.position = s.BaseVisualPos + new Vector3(
                        UnityEngine.Random.Range(-0.08f, 0.08f),
                        UnityEngine.Random.Range(-0.03f, 0.03f),
                        UnityEngine.Random.Range(-0.08f, 0.08f));
                    s.VisualRoot.transform.localScale = new Vector3(
                        s.BaseVisualScale.x * 1.03f,
                        s.BaseVisualScale.y * 0.985f,
                        s.BaseVisualScale.z * 1.03f);
                    ApplyShutterFlash(s, 1f);
                }

                if (s.Hp <= 0f)
                {
                    s.Broken = true;
                    justBroke = true;
                    LastHitShutterTimer = 0f;

                    if (s.WallIndex >= 0 && s.WallIndex < Walls.Count)
                    {
                        var w = Walls[s.WallIndex];
                        w.MinY = -1000f;
                        w.MaxY = -999f;
                        Walls[s.WallIndex] = w;
                    }

                    if (s.VisualRoot != null)
                    {
                        Destroy(s.VisualRoot);
                        s.VisualRoot = null;
                    }
                }

                return true;
            }

            return false;
        }

        private static Color GetStoreLightColor(StoreLightStyle style)
        {
            return style == StoreLightStyle.WarmWhite ? WarmWhiteLightColor : BrightWhiteLightColor;
        }

        private void CreateStorePointLight(string lightName, Vector3 pos, Color color, float range, float intensity)
        {
            var go = new GameObject(lightName);
            go.transform.SetParent(_mallRoot.transform, false);
            go.transform.position = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = range;
            light.intensity = intensity;
            light.shadows = LightShadows.None;
        }

        private void BuildStoreCeilingLightStrips(float innerMinX, float innerMaxX, float innerMinZ, float innerMaxZ, float stripY, Color lightColor, bool isAnchor)
        {
            float spanX = innerMaxX - innerMinX;
            float spanZ = innerMaxZ - innerMinZ;
            if (spanX < 1.5f || spanZ < 1.5f) return;

            float midX = (innerMinX + innerMaxX) * 0.5f;
            float midZ = (innerMinZ + innerMaxZ) * 0.5f;
            float barW = isAnchor ? 0.34f : 0.22f;
            float barH = isAnchor ? 0.18f : 0.13f;
            float glow = 1.45f;

            // Slim upper interior perimeter ceiling light strips (leaves elevated camera sightline clear)
            CreateBox("StoreCeilingStripL", new Vector3(innerMinX + barW * 0.5f, stripY, midZ), new Vector3(barW, barH, spanZ), lightColor, glow);
            CreateBox("StoreCeilingStripR", new Vector3(innerMaxX - barW * 0.5f, stripY, midZ), new Vector3(barW, barH, spanZ), lightColor, glow);
            CreateBox("StoreCeilingStripB", new Vector3(midX, stripY, innerMinZ + barW * 0.5f), new Vector3(spanX, barH, barW), lightColor, glow);
            CreateBox("StoreCeilingStripF", new Vector3(midX, stripY, innerMaxZ - barW * 0.5f), new Vector3(spanX, barH, barW), lightColor, glow);

            if (isAnchor)
            {
                // Twin slim overhead fluorescent rows running along the anchor department store depth
                float offsetX = spanX * 0.24f;
                CreateBox("AnchorCeilingRowL", new Vector3(midX - offsetX, stripY, midZ), new Vector3(barW, barH, spanZ * 0.82f), lightColor, glow);
                CreateBox("AnchorCeilingRowR", new Vector3(midX + offsetX, stripY, midZ), new Vector3(barW, barH, spanZ * 0.82f), lightColor, glow);
            }
            else
            {
                // Single slim centered ceiling light bar matching the store's long axis
                if (spanX >= spanZ)
                    CreateBox("StoreCeilingCenterStrip", new Vector3(midX, stripY, midZ), new Vector3(spanX * 0.72f, barH, barW), lightColor, glow);
                else
                    CreateBox("StoreCeilingCenterStrip", new Vector3(midX, stripY, midZ), new Vector3(barW, barH, spanZ * 0.72f), lightColor, glow);
            }
        }

        private void AddWallBox(float minX, float maxX, float minZ, float maxZ, float minY, float maxY, Color color, bool isStore)
        {
            if (maxX - minX < 0.2f || maxZ - minZ < 0.2f) return;
            Walls.Add(new WallBox { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, MinY = minY, MaxY = maxY, IsStoreWall = isStore });
            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float sx = maxX - minX;
            float sz = maxZ - minZ;
            CreateBox("MallWall", new Vector3(cx, (minY + maxY) * 0.5f, cz),
                new Vector3(sx, maxY - minY, sz), color, smoothness: 0.22f, metallic: 0f);

            // Architectural dark granite baseboard trim along floor-level walls (visual only — zero collision impact)
            if (minY <= 0.05f && (maxY - minY) >= 0.8f)
            {
                CreateBox("DarkGraniteBaseboard",
                    new Vector3(cx, 0.16f, cz),
                    new Vector3(sx + 0.08f, 0.32f, sz + 0.08f),
                    DarkGraniteBaseboard, smoothness: 0.72f, metallic: 0.06f);
            }
        }

        private GameObject CreateFloorBox(
            string name,
            Vector3 pos,
            Vector3 scale,
            Color baseColor,
            Color lightTint,
            float smoothness = 0.88f,
            float tileScale = 0.65f,
            float ceilingStripIntensity = 0.70f,
            Color? groutColor = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_mallRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            Shader shader = _floorShader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);

            if (_floorShader != null)
            {
                if (mat.HasProperty("_LightTint")) mat.SetColor("_LightTint", lightTint);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_TileScale")) mat.SetFloat("_TileScale", tileScale);
                if (mat.HasProperty("_CeilingStripIntensity")) mat.SetFloat("_CeilingStripIntensity", ceilingStripIntensity);
                if (groutColor.HasValue && mat.HasProperty("_GroutColor")) mat.SetColor("_GroutColor", groutColor.Value);
            }
            else
            {
                // Fallback to glossy URP Lit floor parameters
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.08f);
            }

            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color color, float emissiveStrength = 0f, float smoothness = 0.25f, float metallic = 0f)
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
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissiveStrength > 0f)
            {
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissiveStrength);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * (1.35f * emissiveStrength));
                }
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        public Vector2 ResolveWallsXZ(float x, float z, float radius, float currentY = 0f)
        {
            return ResolveWallsXZ(x, z, radius, currentY, false, false, out _, out _);
        }

        public Vector2 ResolveWallsXZ(
            float x,
            float z,
            float radius,
            float currentY,
            bool ignoreLowObstacles,
            bool ignoreRailings,
            out bool hitLowObstacle,
            out bool hitRailing)
        {
            hitLowObstacle = false;
            hitRailing = false;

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
                    if (w.IsLowObstacle)
                    {
                        hitLowObstacle = true;
                        if (ignoreLowObstacles) continue;
                    }
                    if (w.IsRailing)
                    {
                        hitRailing = true;
                        if (ignoreRailings) continue;
                    }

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

        public bool IsPointInFoodCourt(Vector3 pos, float margin = 0f, float yTolerance = 1.8f)
        {
            for (int i = 0; i < FoodCourts.Count; i++)
            {
                var fc = FoodCourts[i];
                if (Mathf.Abs(pos.y - fc.FloorY) > yTolerance) continue;
                if (pos.x >= fc.BoundsXZ.xMin - margin && pos.x <= fc.BoundsXZ.xMax + margin &&
                    pos.z >= fc.BoundsXZ.yMin - margin && pos.z <= fc.BoundsXZ.yMax + margin)
                    return true;
            }
            return false;
        }

        public bool TryGetFoodCourtAt(Vector3 pos, out FoodCourtZone zone, float yTolerance = 1.8f)
        {
            for (int i = 0; i < FoodCourts.Count; i++)
            {
                var fc = FoodCourts[i];
                if (Mathf.Abs(pos.y - fc.FloorY) > yTolerance) continue;
                if (pos.x >= fc.BoundsXZ.xMin && pos.x <= fc.BoundsXZ.xMax &&
                    pos.z >= fc.BoundsXZ.yMin && pos.z <= fc.BoundsXZ.yMax)
                {
                    zone = fc;
                    return true;
                }
            }
            zone = default;
            return false;
        }

        private void BuildFloor1FoodCourtAlcove(InlineStoreSlot slot, System.Random rng)
        {
            float minX = slot.MinX, maxX = slot.MaxX, minZ = slot.MinZ, maxZ = slot.MaxZ;
            int doorSide = slot.DoorSide;
            float t = 0.85f, h = 7.8f;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            float spanX = maxX - minX, spanZ = maxZ - minZ;

            Color wallCol = new Color(0.86f, 0.82f, 0.76f); // Warm dining-court plaster
            Color diningFloorCol = new Color(0.84f, 0.72f, 0.54f); // Warm terracotta-cream glossy tile
            Color diningGroutCol = new Color(0.50f, 0.40f, 0.29f);
            Color foodSignGreen = new Color(0.24f, 0.92f, 0.46f);
            Color foodSignAmber = new Color(1.00f, 0.76f, 0.26f);

            // Warm glossy terracotta dining floor + 2900K cozy PointLight + warm ceiling strips
            CreateFloorBox("FoodCourt1F_Floor",
                new Vector3(midX, 0.035f, midZ),
                new Vector3(spanX - 0.5f, 0.05f, spanZ - 0.5f),
                diningFloorCol, WarmWhiteLightColor, smoothness: 0.87f, tileScale: 0.74f, ceilingStripIntensity: 0.80f, groutColor: diningGroutCol);

            CreateStorePointLight("FoodCourt1F_WarmLight", new Vector3(midX, 6.4f, midZ), WarmWhiteLightColor, range: 28f, intensity: 2.45f);
            BuildStoreCeilingLightStrips(minX + t + 0.30f, maxX - t - 0.30f, minZ + t + 0.30f, maxZ - t - 0.30f, h - 0.20f, WarmWhiteLightColor, isAnchor: false);

            // Wide open archway on doorSide (no shutter, no loot chests, no risk shrines!)
            bool doorAlongZ = (doorSide == 0 || doorSide == 1);
            float frontSpan = doorAlongZ ? spanZ : spanX;
            float archW = Mathf.Clamp(frontSpan - 2.6f, 7.2f, 11.2f);

            if (doorSide == 0)
            {
                AddWallBox(minX, minX + t, minZ, midZ - archW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, midZ + archW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                CreateBox("FoodCourtSign1F", new Vector3(minX - 0.14f, h + 0.56f, midZ), new Vector3(0.48f, 1.05f, spanZ - 0.6f), foodSignGreen, 1.05f);
                CreateBox("FoodCourtTrim1F", new Vector3(minX - 0.16f, h + 0.02f, midZ), new Vector3(0.50f, 0.24f, spanZ - 0.4f), foodSignAmber, 0.85f);
                BuildFoodCourtCounter(new Vector3(maxX - t - 0.65f, 0f, midZ), new Vector3(1.10f, 1.02f, spanZ - 3.2f), alongZ: true);
            }
            else if (doorSide == 1)
            {
                AddWallBox(maxX - t, maxX, minZ, midZ - archW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, midZ + archW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                CreateBox("FoodCourtSign1F", new Vector3(maxX + 0.14f, h + 0.56f, midZ), new Vector3(0.48f, 1.05f, spanZ - 0.6f), foodSignGreen, 1.05f);
                CreateBox("FoodCourtTrim1F", new Vector3(maxX + 0.16f, h + 0.02f, midZ), new Vector3(0.50f, 0.24f, spanZ - 0.4f), foodSignAmber, 0.85f);
                BuildFoodCourtCounter(new Vector3(minX + t + 0.65f, 0f, midZ), new Vector3(1.10f, 1.02f, spanZ - 3.2f), alongZ: true);
            }
            else if (doorSide == 2)
            {
                AddWallBox(minX, midX - archW * 0.5f, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(midX + archW * 0.5f, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("FoodCourtSign1F", new Vector3(midX, h + 0.56f, minZ - 0.14f), new Vector3(spanX - 0.6f, 1.05f, 0.48f), foodSignGreen, 1.05f);
                CreateBox("FoodCourtTrim1F", new Vector3(midX, h + 0.02f, minZ - 0.16f), new Vector3(spanX - 0.4f, 0.24f, 0.50f), foodSignAmber, 0.85f);
                BuildFoodCourtCounter(new Vector3(midX, 0f, maxZ - t - 0.65f), new Vector3(spanX - 3.2f, 1.02f, 1.10f), alongZ: false);
            }
            else
            {
                AddWallBox(minX, midX - archW * 0.5f, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(midX + archW * 0.5f, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("FoodCourtSign1F", new Vector3(midX, h + 0.56f, maxZ + 0.14f), new Vector3(spanX - 0.6f, 1.05f, 0.48f), foodSignGreen, 1.05f);
                CreateBox("FoodCourtTrim1F", new Vector3(midX, h + 0.02f, maxZ + 0.16f), new Vector3(spanX - 0.4f, 0.24f, 0.50f), foodSignAmber, 0.85f);
                BuildFoodCourtCounter(new Vector3(midX, 0f, minZ + t + 0.65f), new Vector3(spanX - 3.2f, 1.02f, 1.10f), alongZ: false);
            }

            // Populate 5-6 finite FoodPositions on cafeteria tables inside the larger dining alcove
            int foodCount = rng.Next(5, 7);
            var foodPositions = new List<Vector3>(foodCount);

            float innerW = (doorAlongZ ? spanZ : spanX) - 2f * t;
            float frontEdge = doorSide == 0 ? (minX + t) : (doorSide == 1 ? (maxX - t) : (doorSide == 2 ? (minZ + t) : (maxZ - t)));
            float backEdge  = doorSide == 0 ? (maxX - t) : (doorSide == 1 ? (minX + t) : (doorSide == 2 ? (maxZ - t) : (minZ + t)));

            Vector2[] layout =
            {
                new Vector2(-0.27f, 0.25f),
                new Vector2( 0.27f, 0.25f),
                new Vector2(-0.27f, 0.54f),
                new Vector2( 0.27f, 0.54f),
                new Vector2(-0.14f, 0.77f),
                new Vector2( 0.18f, 0.77f)
            };

            for (int i = 0; i < foodCount; i++)
            {
                float lat = layout[i].x * innerW;
                float depthCoord = Mathf.Lerp(frontEdge, backEdge, layout[i].y);
                Vector3 pos = doorAlongZ
                    ? new Vector3(depthCoord, 0f, midZ + lat)
                    : new Vector3(midX + lat, 0f, depthCoord);
                foodPositions.Add(pos);
                BuildCafeteriaTable(pos, i >= 4);
            }

            FoodCourts.Add(new FoodCourtZone
            {
                ZoneName = "1F DINING COURT",
                BoundsXZ = new Rect(minX, minZ, spanX, spanZ),
                FloorY = 0f,
                FoodPositions = foodPositions
            });
        }

        private void BuildFloor2BalconyFoodCourt(System.Random rng)
        {
            // Place on either East or West 2F upper mezzanine terrace, completely clear of outer-edge escalators & 2F kiosks
            bool eastTerrace = rng.Next(0, 2) == 0;
            float minX = eastTerrace ? (WellHalf + 1.2f) : -(MezOuter - 1.2f);
            float maxX = eastTerrace ? (MezOuter - 1.2f) : -(WellHalf + 1.2f);
            float minZ = eastTerrace ? -8.5f : -11.5f;
            float maxZ = eastTerrace ? 11.5f : 8.5f;
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;
            float spanX = maxX - minX;
            float spanZ = maxZ - minZ;

            Color terraceFloorCol = new Color(0.83f, 0.71f, 0.53f);
            Color terraceGroutCol = new Color(0.49f, 0.39f, 0.28f);
            Color foodSignGreen = new Color(0.24f, 0.92f, 0.46f);
            Color foodSignAmber = new Color(1.00f, 0.76f, 0.26f);

            // Warm 2F terrace dining floor overlay + 2900K cozy PointLight + glowing terrace canopy bar
            CreateFloorBox("FoodCourt2F_TerraceFloor",
                new Vector3(midX, Floor2Y + 0.03f, midZ),
                new Vector3(spanX, 0.05f, spanZ),
                terraceFloorCol, WarmWhiteLightColor, smoothness: 0.87f, tileScale: 0.76f, ceilingStripIntensity: 0.78f, groutColor: terraceGroutCol);

            CreateStorePointLight("FoodCourt2F_WarmLight", new Vector3(midX, Floor2Y + 5.2f, midZ), WarmWhiteLightColor, range: 26f, intensity: 2.35f);

            float outerX = eastTerrace ? (maxX - 0.25f) : (minX + 0.25f);
            CreateBox("FoodCourtSign2F", new Vector3(outerX, Floor2Y + 4.3f, midZ), new Vector3(0.38f, 0.86f, spanZ - 1.4f), foodSignGreen, 1.05f);
            CreateBox("FoodCourtTrim2F", new Vector3(outerX, Floor2Y + 3.74f, midZ), new Vector3(0.40f, 0.20f, spanZ - 1.2f), foodSignAmber, 0.85f);
            CreateBox("FoodCourtPergolaBar2F", new Vector3(midX, Floor2Y + 4.75f, midZ), new Vector3(0.30f, 0.18f, spanZ - 1.6f), WarmWhiteLightColor, 1.35f);

            // Visual terrace railing trim along the outer edge of the dining balcony
            CreateBox("FoodCourtTerraceRail2F", new Vector3(outerX, Floor2Y + 0.55f, midZ), new Vector3(0.24f, 1.10f, spanZ - 0.4f), new Color(0.55f, 0.44f, 0.32f), smoothness: 0.45f);

            // Populate 5-6 finite FoodPositions on cozy bistro tables along the 2F balcony terrace
            int foodCount = rng.Next(5, 7);
            var foodPositions = new List<Vector3>(foodCount);
            for (int i = 0; i < foodCount; i++)
            {
                float frac = foodCount > 1 ? i / (float)(foodCount - 1) : 0.5f;
                float fz = Mathf.Lerp(minZ + 2.2f, maxZ - 2.2f, frac);
                float fx = midX + ((i % 2 == 0) ? -1.45f : 1.45f);
                Vector3 pos = new Vector3(fx, Floor2Y, fz);
                foodPositions.Add(pos);
                BuildCafeteriaTable(pos, isSmallBistro: true);
            }

            FoodCourts.Add(new FoodCourtZone
            {
                ZoneName = eastTerrace ? "2F EAST TERRACE FOOD COURT" : "2F WEST TERRACE FOOD COURT",
                BoundsXZ = new Rect(minX, minZ, spanX, spanZ),
                FloorY = Floor2Y,
                FoodPositions = foodPositions
            });
        }

        private void BuildFoodCourtCounter(Vector3 baseCenter, Vector3 size, bool alongZ)
        {
            // Visual-only warm food service counter + stainless top + glowing menu board
            Color counterBase = new Color(0.62f, 0.36f, 0.22f);
            Color stainlessTop = new Color(0.80f, 0.83f, 0.86f);
            Color menuGlow = new Color(1.00f, 0.84f, 0.46f);

            CreateBox("FoodCourtCounterBase", new Vector3(baseCenter.x, size.y * 0.5f, baseCenter.z), size, counterBase, smoothness: 0.35f);
            CreateBox("FoodCourtCounterTop", new Vector3(baseCenter.x, size.y + 0.05f, baseCenter.z),
                new Vector3(size.x + 0.14f, 0.10f, size.z + 0.14f), stainlessTop, smoothness: 0.72f, metallic: 0.65f);

            Vector3 menuScale = alongZ
                ? new Vector3(0.14f, 1.15f, Mathf.Max(2.6f, size.z * 0.75f))
                : new Vector3(Mathf.Max(2.6f, size.x * 0.75f), 1.15f, 0.14f);
            CreateBox("FoodCourtMenuBoard", new Vector3(baseCenter.x, 3.10f, baseCenter.z), menuScale, menuGlow, 0.75f);
        }

        private void BuildCafeteriaTable(Vector3 floorPos, bool isSmallBistro)
        {
            // Visual-only cafeteria dining table (zero WallBox collision so players smoothly scoop food while kiting!)
            float topW = isSmallBistro ? 1.25f : 1.55f;
            float topD = isSmallBistro ? 1.25f : 1.35f;
            Color legCol = new Color(0.24f, 0.26f, 0.30f);
            Color topCol = new Color(0.92f, 0.86f, 0.74f);
            Color seatCol = new Color(0.84f, 0.34f, 0.24f);

            // Pedestal base & center column
            CreateBox("CafeteriaTableBase", floorPos + new Vector3(0f, 0.05f, 0f), new Vector3(0.65f, 0.10f, 0.65f), legCol, smoothness: 0.50f, metallic: 0.65f);
            CreateBox("CafeteriaTableLeg", floorPos + new Vector3(0f, 0.38f, 0f), new Vector3(0.18f, 0.64f, 0.18f), legCol, smoothness: 0.55f, metallic: 0.72f);

            // Warm tabletop at Y = floorPos.y + 0.72f (food trays sit neatly on top!)
            CreateBox("CafeteriaTableTop", floorPos + new Vector3(0f, 0.72f, 0f), new Vector3(topW, 0.10f, topD), topCol, smoothness: 0.58f);

            // Two colorful diner stools flanking the table
            float stoolOff = topW * 0.5f + 0.26f;
            CreateBox("CafeteriaStoolL", floorPos + new Vector3(-stoolOff, 0.44f, 0f), new Vector3(0.36f, 0.09f, 0.36f), seatCol, smoothness: 0.45f);
            CreateBox("CafeteriaStoolPostL", floorPos + new Vector3(-stoolOff, 0.22f, 0f), new Vector3(0.09f, 0.40f, 0.09f), legCol, metallic: 0.6f);
            CreateBox("CafeteriaStoolR", floorPos + new Vector3(stoolOff, 0.44f, 0f), new Vector3(0.36f, 0.09f, 0.36f), seatCol, smoothness: 0.45f);
            CreateBox("CafeteriaStoolPostR", floorPos + new Vector3(stoolOff, 0.22f, 0f), new Vector3(0.09f, 0.40f, 0.09f), legCol, metallic: 0.6f);
        }

        private void BuildGrandCourtFountain()
        {
            // 8.4 x 8.4 grand centerpiece fountain (scaled horizontally for wellHalf=18; keeps hoppable rimH = 0.85f!)
            const float half = 4.2f;
            const float rimT = 0.68f;
            const float rimH = 0.85f;
            float innerHalf = half - rimT; // 3.52f

            Color stoneRim = new Color(0.84f, 0.81f, 0.75f);
            Color stoneCap = new Color(0.90f, 0.88f, 0.84f);
            Color basinFloor = new Color(0.11f, 0.30f, 0.42f);
            Color aquaGlow = new Color(0.24f, 0.84f, 1.00f);

            // 4 Hoppable stone rim WallBoxes (walk around OR mild-hop straight over!)
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = innerHalf, MaxZ = half, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = -half, MaxZ = -innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = innerHalf, MaxX = half, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = -innerHalf, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });

            // Center stone jet pedestal (also low enough at 0.85f to hop straight over if vaulting across!)
            Walls.Add(new WallBox { MinX = -0.55f, MaxX = 0.55f, MinZ = -0.55f, MaxZ = 0.55f, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });

            // Visual stone rim segments + polished overhanging coping lips
            float rimMid = half - rimT * 0.5f;
            CreateBox("FountainRimN", new Vector3(0f, rimH * 0.5f, rimMid), new Vector3(half * 2f, rimH, rimT), stoneRim, smoothness: 0.48f);
            CreateBox("FountainRimS", new Vector3(0f, rimH * 0.5f, -rimMid), new Vector3(half * 2f, rimH, rimT), stoneRim, smoothness: 0.48f);
            CreateBox("FountainRimE", new Vector3(rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), stoneRim, smoothness: 0.48f);
            CreateBox("FountainRimW", new Vector3(-rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), stoneRim, smoothness: 0.48f);

            // Polished stone coping top caps
            float capY = rimH - 0.03f;
            CreateBox("FountainCapN", new Vector3(0f, capY, rimMid), new Vector3(half * 2f + 0.16f, 0.08f, rimT + 0.16f), stoneCap, smoothness: 0.72f);
            CreateBox("FountainCapS", new Vector3(0f, capY, -rimMid), new Vector3(half * 2f + 0.16f, 0.08f, rimT + 0.16f), stoneCap, smoothness: 0.72f);
            CreateBox("FountainCapE", new Vector3(rimMid, capY, 0f), new Vector3(rimT + 0.16f, 0.08f, innerHalf * 2f + 0.16f), stoneCap, smoothness: 0.72f);
            CreateBox("FountainCapW", new Vector3(-rimMid, capY, 0f), new Vector3(rimT + 0.16f, 0.08f, innerHalf * 2f + 0.16f), stoneCap, smoothness: 0.72f);

            // Dark granite outer toe-kick base skirt
            CreateBox("FountainBaseN", new Vector3(0f, 0.10f, half + 0.03f), new Vector3(half * 2f + 0.14f, 0.20f, 0.09f), DarkGraniteBaseboard, smoothness: 0.70f);
            CreateBox("FountainBaseS", new Vector3(0f, 0.10f, -half - 0.03f), new Vector3(half * 2f + 0.14f, 0.20f, 0.09f), DarkGraniteBaseboard, smoothness: 0.70f);
            CreateBox("FountainBaseE", new Vector3(half + 0.03f, 0.10f, 0f), new Vector3(0.09f, 0.20f, half * 2f + 0.14f), DarkGraniteBaseboard, smoothness: 0.70f);
            CreateBox("FountainBaseW", new Vector3(-half - 0.03f, 0.10f, 0f), new Vector3(0.09f, 0.20f, half * 2f + 0.14f), DarkGraniteBaseboard, smoothness: 0.70f);

            // Deep slate-blue tiled basin floor + underwater aqua rim accent strips
            CreateBox("FountainBasinFloor", new Vector3(0f, 0.09f, 0f), new Vector3(innerHalf * 2f + 0.06f, 0.08f, innerHalf * 2f + 0.06f), basinFloor, smoothness: 0.85f);
            CreateBox("FountainLightRingN", new Vector3(0f, 0.20f, innerHalf - 0.06f), new Vector3(innerHalf * 2f - 0.12f, 0.06f, 0.09f), aquaGlow, emissiveStrength: 1.05f);
            CreateBox("FountainLightRingS", new Vector3(0f, 0.20f, -innerHalf + 0.06f), new Vector3(innerHalf * 2f - 0.12f, 0.06f, 0.09f), aquaGlow, emissiveStrength: 1.05f);
            CreateBox("FountainLightRingE", new Vector3(innerHalf - 0.06f, 0.20f, 0f), new Vector3(0.09f, 0.06f, innerHalf * 2f - 0.12f), aquaGlow, emissiveStrength: 1.05f);
            CreateBox("FountainLightRingW", new Vector3(-innerHalf + 0.06f, 0.20f, 0f), new Vector3(0.09f, 0.06f, innerHalf * 2f - 0.12f), aquaGlow, emissiveStrength: 1.05f);

            // Shimmering translucent blue water basin at Y = 0.28f
            Material waterMat = CreateGlassMaterial(new Color(0.14f, 0.68f, 0.96f, 0.56f));
            var waterGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterGo.name = "GrandCourtFountainWater";
            waterGo.transform.SetParent(_mallRoot.transform, false);
            waterGo.transform.position = new Vector3(0f, 0.28f, 0f);
            waterGo.transform.localScale = new Vector3(innerHalf * 2f + 0.04f, 0.14f, innerHalf * 2f + 0.04f);
            var waterCol = waterGo.GetComponent<Collider>();
            if (waterCol != null) Destroy(waterCol);
            waterGo.GetComponent<MeshRenderer>().sharedMaterial = waterMat;
            _fountainWaterTransform = waterGo.transform;

            // Center tiered stone pillar & shimmering aqua water jet plume
            CreateBox("FountainCenterPedestal", new Vector3(0f, 0.425f, 0f), new Vector3(1.10f, 0.85f, 1.10f), stoneRim, smoothness: 0.56f);
            CreateBox("FountainCenterTier", new Vector3(0f, 0.98f, 0f), new Vector3(0.74f, 0.26f, 0.74f), stoneCap, smoothness: 0.72f);
            CreateBox("FountainNozzle", new Vector3(0f, 1.20f, 0f), new Vector3(0.30f, 0.20f, 0.30f), new Color(0.70f, 0.74f, 0.78f), smoothness: 0.75f, metallic: 0.82f);

            var jetGo = CreateBox("FountainCenterJetPlume", new Vector3(0f, 2.20f, 0f), new Vector3(0.42f, 1.85f, 0.42f), new Color(0.56f, 0.92f, 1.00f), emissiveStrength: 0.95f, smoothness: 0.92f);
            _fountainJetTransform = jetGo.transform;
            CreateBox("FountainSprayCrown", new Vector3(0f, 3.15f, 0f), new Vector3(1.05f, 0.30f, 1.05f), new Color(0.80f, 0.96f, 1.00f), emissiveStrength: 0.85f, smoothness: 0.90f);
        }

        private void BuildConcoursePlanters()
        {
            // 4 Low Hoppable Mall Planters/Benches (MinY = 0f, MaxY = 0.78f) centered in the 4 wide 24u concourses
            // Placed at +/-48.5 along each concourse centerline: completely clear of doorways (+/-12), Food Courts, mezzanine (<=31), and wing ends (>=68)!
            BuildPlanterBench(new Vector3(0f, 0f, 48.5f), alongZ: true);
            BuildPlanterBench(new Vector3(0f, 0f, -48.5f), alongZ: true);
            BuildPlanterBench(new Vector3(48.5f, 0f, 0f), alongZ: false);
            BuildPlanterBench(new Vector3(-48.5f, 0f, 0f), alongZ: false);
        }

        private void BuildPlanterBench(Vector3 center, bool alongZ)
        {
            const float maxY = 0.78f;
            float sizeX = alongZ ? 2.1f : 6.4f;
            float sizeZ = alongZ ? 6.4f : 2.1f;

            Walls.Add(new WallBox
            {
                MinX = center.x - sizeX * 0.5f,
                MaxX = center.x + sizeX * 0.5f,
                MinZ = center.z - sizeZ * 0.5f,
                MaxZ = center.z + sizeZ * 0.5f,
                MinY = 0f,
                MaxY = maxY,
                IsStoreWall = false,
                IsLowObstacle = true
            });

            Color curbStone = new Color(0.80f, 0.77f, 0.71f);
            Color woodBench = new Color(0.60f, 0.38f, 0.20f);
            Color soilDark  = new Color(0.24f, 0.17f, 0.12f);
            Color shrubMain = new Color(0.18f, 0.56f, 0.28f);
            Color shrubHi   = new Color(0.28f, 0.72f, 0.36f);

            // Stone planter body & dark granite toe-kick
            CreateBox("MallPlanterBase", new Vector3(center.x, 0.09f, center.z), new Vector3(sizeX + 0.08f, 0.18f, sizeZ + 0.08f), DarkGraniteBaseboard, smoothness: 0.68f);
            CreateBox("MallPlanterCurb", new Vector3(center.x, 0.39f, center.z), new Vector3(sizeX * 0.76f, 0.72f, sizeZ * 0.96f), curbStone, smoothness: 0.45f);
            CreateBox("MallPlanterSoil", new Vector3(center.x, 0.72f, center.z), new Vector3(sizeX * 0.64f, 0.08f, sizeZ * 0.86f), soilDark, smoothness: 0.12f);

            // Warm wooden mall bench slats running along both long sides at seating height (Y = 0.44f)
            float seatOffset = (alongZ ? sizeX : sizeZ) * 0.5f - 0.18f;
            float seatLen = (alongZ ? sizeZ : sizeX) - 0.36f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 seatPos = alongZ
                    ? new Vector3(center.x + side * seatOffset, 0.44f, center.z)
                    : new Vector3(center.x, 0.44f, center.z + side * seatOffset);
                Vector3 seatScale = alongZ
                    ? new Vector3(0.42f, 0.10f, seatLen)
                    : new Vector3(seatLen, 0.10f, 0.42f);
                CreateBox("MallBenchSeat", seatPos, seatScale, woodBench, smoothness: 0.42f);
            }

            // Compact stylized low greenery bushes tucked cleanly along the planter spine (stays low & vaultable!)
            for (int i = -1; i <= 1; i++)
            {
                float off = i * 1.75f;
                Vector3 shrubPos = alongZ
                    ? new Vector3(center.x, 0.88f, center.z + off)
                    : new Vector3(center.x + off, 0.88f, center.z);
                float h = (i == 0) ? 0.36f : 0.28f;
                float w = (i == 0) ? 1.05f : 0.86f;
                CreateBox("MallPlanterShrub", shrubPos, new Vector3(w, h, w), i == 0 ? shrubHi : shrubMain, smoothness: 0.20f);
            }
        }

        private void BuildUpperBalconyRailings(float escW)
        {
            // 2F Inner Glass Balcony Railings (MinY = Floor2Y, MaxY = Floor2Y + 0.92f)
            // Protect every exposed inner atrium edge around wellHalf=18 while leaving clean open gaps at all 4 corner escalator landings!
            const float thick = 0.28f;
            float w = WellHalf;
            float gap = escW + 0.35f;
            Material glassMat = CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f));

            // North Balcony inner edge (Z = +w): open gap X in [w - gap, w] for EscalatorEastNE top landing
            BuildGlassBalconyRailing("RailingNorth", -w, w - gap, w, w + thick, alongX: true, glassMat);

            // South Balcony inner edge (Z = -w): open gap X in [-w, -w + gap] for EscalatorWestSW top landing
            BuildGlassBalconyRailing("RailingSouth", -w + gap, w, -w - thick, -w, alongX: true, glassMat);

            // East Balcony inner edge (X = +w): open gap Z in [-w, -w + gap] for EscalatorSouthSE top landing
            BuildGlassBalconyRailing("RailingEast", w, w + thick, -w + gap, w, alongX: false, glassMat);

            // West Balcony inner edge (X = -w): open gap Z in [w - gap, w] for EscalatorNorthNW top landing
            BuildGlassBalconyRailing("RailingWest", -w - thick, -w, -w, w - gap, alongX: false, glassMat);
        }

        private void BuildGlassBalconyRailing(string label, float minX, float maxX, float minZ, float maxZ, bool alongX, Material glassMat)
        {
            const float railH = 0.92f;
            float baseY = Floor2Y;

            Walls.Add(new WallBox
            {
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                MinY = baseY,
                MaxY = baseY + railH,
                IsStoreWall = false,
                IsRailing = true
            });

            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float span = alongX ? (maxX - minX) : (maxZ - minZ);
            Color brushedSteel = new Color(0.76f, 0.80f, 0.86f);
            Color darkChannel  = new Color(0.24f, 0.27f, 0.32f);

            var occ = new OccluderGroup
            {
                Label = label,
                IsEscalator = false,
                WorldBounds = new Bounds(
                    new Vector3(cx, baseY + railH * 0.5f, cz),
                    new Vector3(Mathf.Max(0.4f, maxX - minX), railH, Mathf.Max(0.4f, maxZ - minZ)))
            };

            // Bottom steel mounting shoe channel
            Vector3 shoeScale = alongX ? new Vector3(span, 0.10f, 0.22f) : new Vector3(0.22f, 0.10f, span);
            var shoeGo = CreateBox("BalconyRailBaseShoe", new Vector3(cx, baseY + 0.05f, cz), shoeScale, darkChannel, smoothness: 0.58f, metallic: 0.78f);
            occ.Renderers.Add(shoeGo.GetComponent<MeshRenderer>());

            // Translucent tempered glass panel
            var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pane.name = "BalconyGlassPanel";
            pane.transform.SetParent(_mallRoot.transform, false);
            pane.transform.position = new Vector3(cx, baseY + 0.47f, cz);
            pane.transform.localScale = alongX ? new Vector3(span - 0.08f, 0.74f, 0.08f) : new Vector3(0.08f, 0.74f, span - 0.08f);
            var paneCol = pane.GetComponent<Collider>();
            if (paneCol != null) Destroy(paneCol);
            var paneMr = pane.GetComponent<MeshRenderer>();
            paneMr.sharedMaterial = glassMat;
            occ.Renderers.Add(paneMr);

            // Polished chrome top handrail bar at Floor2Y + 0.88f
            Vector3 topScale = alongX ? new Vector3(span + 0.06f, 0.08f, 0.18f) : new Vector3(0.18f, 0.08f, span + 0.06f);
            var topGo = CreateBox("BalconyTopHandrail", new Vector3(cx, baseY + railH - 0.04f, cz), topScale, brushedSteel, smoothness: 0.82f, metallic: 0.88f);
            occ.Renderers.Add(topGo.GetComponent<MeshRenderer>());

            // Vertical brushed-steel stanchion posts at segment ends and evenly spaced intervals
            int postSegments = Mathf.Max(1, Mathf.RoundToInt(span / 4.2f));
            for (int i = 0; i <= postSegments; i++)
            {
                float frac = i / (float)postSegments;
                float px = alongX ? Mathf.Lerp(minX + 0.07f, maxX - 0.07f, frac) : cx;
                float pz = alongX ? cz : Mathf.Lerp(minZ + 0.07f, maxZ - 0.07f, frac);
                var stGo = CreateBox("BalconyStanchion", new Vector3(px, baseY + railH * 0.48f, pz), new Vector3(0.12f, railH - 0.04f, 0.12f), brushedSteel, smoothness: 0.76f, metallic: 0.85f);
                occ.Renderers.Add(stGo.GetComponent<MeshRenderer>());
            }

            UpperFloorOccluders.Add(occ);
        }

        // --- Dynamic Camera Zone & Zero-Occlusion Sightline Helpers (spec 014) ---

        public bool IsPointInOpenAtrium(float x, float z, float margin = 1.5f)
        {
            float limit = Mathf.Max(1f, WellHalf - margin);
            return Mathf.Abs(x) < limit && Mathf.Abs(z) < limit;
        }

        public bool IsUnderSecondFloorOverhang(float x, float z)
        {
            return Mathf.Abs(x) <= MezOuter + 1.0f && Mathf.Abs(z) <= MezOuter + 1.0f && !IsPointInOpenAtrium(x, z, 0.5f);
        }

        public float RaycastCameraWallPullback(Vector3 target, Vector3 desiredCam, float margin, float minDist)
        {
            Vector3 seg = desiredCam - target;
            float totalDist = seg.magnitude;
            if (totalDist < 0.01f) return 1f;

            float bestT = 1f;
            for (int i = 0; i < Walls.Count; i++)
            {
                var w = Walls[i];
                if (w.IsLowObstacle || w.IsRailing) continue;
                if (w.MaxY <= w.MinY) continue;
                // Skip outer containment walls only? No, pulling back inside perimeter prevents camera from clipping outside mall!
                if (SegmentIntersectsAABB(target, desiredCam,
                    new Vector3(w.MinX, w.MinY, w.MinZ),
                    new Vector3(w.MaxX, w.MaxY, w.MaxZ),
                    out float hitT))
                {
                    if (hitT > 0.02f && hitT < bestT)
                        bestT = hitT;
                }
            }

            if (bestT < 1f)
            {
                float hitDist = Mathf.Max(minDist, bestT * totalDist - margin);
                return Mathf.Clamp01(hitDist / totalDist);
            }
            return 1f;
        }

        public void UpdateSightlineOcclusion(
            Vector3 camPos,
            Vector3 playerPos,
            bool playerOnFloor1,
            float dt,
            out int occludedEscalators,
            out int occludedDeckPieces)
        {
            occludedEscalators = 0;
            occludedDeckPieces = 0;

            Vector3 pHead = playerPos + Vector3.up * 1.15f;
            Vector3 pFeet = playerPos + Vector3.up * 0.35f;

            // 1. Escalators: NEVER block camera -> player sightline on Floor 1!
            for (int i = 0; i < EscalatorOccluders.Count; i++)
            {
                var grp = EscalatorOccluders[i];
                bool hideNow = false;
                if (playerOnFloor1)
                {
                    bool playerStandingOnIt = playerPos.y > 0.25f &&
                        playerPos.x >= grp.WorldBounds.min.x - 0.35f && playerPos.x <= grp.WorldBounds.max.x + 0.35f &&
                        playerPos.z >= grp.WorldBounds.min.z - 0.35f && playerPos.z <= grp.WorldBounds.max.z + 0.35f;

                    if (!playerStandingOnIt)
                    {
                        Vector3 pad = new Vector3(0.85f, 0.45f, 0.85f);
                        Vector3 bMin = grp.WorldBounds.min - pad;
                        Vector3 bMax = grp.WorldBounds.max + pad;
                        if (SegmentIntersectsAABB(camPos, pHead, bMin, bMax, out float t1) && t1 < 0.98f)
                            hideNow = true;
                        else if (SegmentIntersectsAABB(camPos, pFeet, bMin, bMax, out float t2) && t2 < 0.98f)
                            hideNow = true;
                    }
                }

                if (hideNow)
                {
                    grp.KeepHiddenTimer = 0.14f;
                }
                else if (grp.KeepHiddenTimer > 0f)
                {
                    grp.KeepHiddenTimer = playerOnFloor1 ? Mathf.Max(0f, grp.KeepHiddenTimer - dt) : 0f;
                }

                bool shouldHide = playerOnFloor1 && grp.KeepHiddenTimer > 0f;
                grp.CurrentlyOccluding = shouldHide;
                if (shouldHide) occludedEscalators++;
                SetGroupRenderersVisible(grp, !shouldHide);
            }

            // 2. 2F Mezzanine Deck & Railings: hide any piece crossing camera -> player sightline during atrium/overhang glide
            for (int i = 0; i < UpperFloorOccluders.Count; i++)
            {
                var grp = UpperFloorOccluders[i];
                bool hideNow = false;
                if (playerOnFloor1)
                {
                    Vector3 pad = new Vector3(0.35f, 0.25f, 0.35f);
                    Vector3 bMin = grp.WorldBounds.min - pad;
                    Vector3 bMax = grp.WorldBounds.max + pad;
                    if (SegmentIntersectsAABB(camPos, pHead, bMin, bMax, out float t) && t > 0.01f && t < 0.98f)
                        hideNow = true;
                }

                if (hideNow)
                {
                    grp.KeepHiddenTimer = 0.12f;
                }
                else if (grp.KeepHiddenTimer > 0f)
                {
                    grp.KeepHiddenTimer = playerOnFloor1 ? Mathf.Max(0f, grp.KeepHiddenTimer - dt) : 0f;
                }

                bool shouldHide = playerOnFloor1 && grp.KeepHiddenTimer > 0f;
                grp.CurrentlyOccluding = shouldHide;
                if (shouldHide) occludedDeckPieces++;
                SetGroupRenderersVisible(grp, !shouldHide);
            }
        }

        private static void SetGroupRenderersVisible(OccluderGroup grp, bool visible)
        {
            for (int i = 0; i < grp.Renderers.Count; i++)
            {
                var mr = grp.Renderers[i];
                if (mr != null && mr.enabled != visible)
                    mr.enabled = visible;
            }
        }

        private static bool SegmentIntersectsAABB(Vector3 a, Vector3 b, Vector3 bMin, Vector3 bMax, out float tHit)
        {
            tHit = 0f;
            Vector3 d = b - a;
            float tMin = 0f;
            float tMax = 1f;

            for (int axis = 0; axis < 3; axis++)
            {
                float origin = a[axis];
                float dir = d[axis];
                float minV = bMin[axis];
                float maxV = bMax[axis];

                if (Mathf.Abs(dir) < 1e-6f)
                {
                    if (origin < minV || origin > maxV) return false;
                }
                else
                {
                    float invD = 1f / dir;
                    float t0 = (minV - origin) * invD;
                    float t1 = (maxV - origin) * invD;
                    if (t0 > t1)
                    {
                        float tmp = t0;
                        t0 = t1;
                        t1 = tmp;
                    }
                    if (t0 > tMin) tMin = t0;
                    if (t1 < tMax) tMax = t1;
                    if (tMin > tMax) return false;
                }
            }

            tHit = tMin;
            return tMax >= 0f && tMin <= 1f;
        }
    }
}

