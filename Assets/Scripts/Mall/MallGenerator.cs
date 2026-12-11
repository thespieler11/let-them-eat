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

    public enum StoreArchetype
    {
        Arcade,
        ToyStore,
        Clothing,
        Bookstore,
        RecordShop,
        Sports,
        Hardware,
        Pharmacy,
        GatedGunArmory,
        AnchorDepartment,
        FoodCourt,
        Kiosk
    }

    public struct StoreRoomInfo
    {
        public string StoreName;
        public StoreArchetype Archetype;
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
        public float DoorWidth = 24.0f;
        public float PlayerThresholdLimit;
        public bool IsOpen;
        public int BlockingWallIndex;
        public Transform LeftLeafPivot;
        public Transform RightLeafPivot;
        public List<Transform> ExtraLeftLeafPivots;
        public List<Transform> ExtraRightLeafPivots;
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
    /// Procedurally generates a Dead Rising 1 (Willamette Parkview) inspired 2-STORY Mega-Mall (HalfExtent = 196):
    /// - Floor 1: Chunky beveled glossy white ceramic tile Grand Court Atrium (36x36 open well) + 4 LONG 24u-wide
    ///   cardinal concourse corridors stretching to +/-176u!
    /// - 4 ALWAYS-PRESENT full-width (24u) commercial glass entrance banks at all 4 corridor dead-ends with visible
    ///   sunlit DAYTIME exterior parking lots (asphalt, stall lines, parked cars, lamp posts, daytime sky backdrop)
    ///   and a STRICT ONE-WAY player/Segway threshold blocker (zombies walk in; player can NEVER exit!).
    /// - Floor 2 (Y = 8.8): Wrap-around 13u-wide upper mezzanine balcony walkways overlooking the Grand Court,
    ///   connected by 4 outer-edge brushed-steel escalators.
    /// - 2 Massive SEARS-style Anchor Department Stores branching off the sides of corridors (never blocking entrances!)
    ///   with crimson Risk Shrines.
    /// - Distinct Store Personalities (Arcade, Toy Store, Clothing, Bookstore, Record Shop, Sports, Hardware, Pharmacy,
    ///   Gated Gun/Armory/Pawn) with unique facade/floor colors, lighting, and themed procedural interior props!
    /// - 2 Dedicated No-Loot Food Court Healing Zones (1F dining alcove + 2F balcony terrace) with finite food.
    /// </summary>
    public class MallGenerator : MonoBehaviour
    {
        public const float SecondFloorY = 8.8f;
        public const float DefaultShutterMaxHp = 360f;

        public int Seed { get; private set; }
        public MallScaleConfig ScaleConfig { get; private set; } = new MallScaleConfig();
        public float HalfExtent { get; private set; } = 196f;
        public float CorridorLength { get; private set; } = 176f;
        public float Floor2Y { get; private set; } = 8.8f;
        public float WellHalf { get; private set; } = 18.0f;
        public float MezOuter { get; private set; } = 31.0f;
        public float WingHalfW { get; private set; } = 12.0f;

        public readonly List<WallBox> Walls = new List<WallBox>();
        public readonly List<WallBox> PlayerOnlyWalls = new List<WallBox>();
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

        // Glossy white beveled mall architectural & lighting palette (spec 016)
        private static readonly Color BrightWhiteLightColor = new Color(0.955f, 0.978f, 1.000f); // 6000K crisp retail
        private static readonly Color WarmWhiteLightColor   = new Color(1.000f, 0.900f, 0.725f); // 2900K cozy boutique
        private static readonly Color MallTerrazzoColor     = new Color(0.949f, 0.957f, 0.969f); // #f2f4f7 glossy white ceramic
        private static readonly Color GrandCourtInlayColor  = new Color(0.965f, 0.960f, 0.942f); // Warm ivory-white ceramic atrium
        private static readonly Color MallPlasterWallColor  = new Color(0.86f, 0.87f, 0.89f);
        private static readonly Color DarkGraniteBaseboard  = new Color(0.18f, 0.20f, 0.24f);
        private static readonly Color CeilingFixtureWhite   = new Color(0.96f, 0.985f, 1.00f);
        private static readonly Color HazardAmberColor      = new Color(1.00f, 0.70f, 0.10f);
        private static readonly Color HazardBlackColor      = new Color(0.11f, 0.12f, 0.14f);

        private static readonly StoreArchetype[] InlineArchetypes =
        {
            StoreArchetype.Arcade,
            StoreArchetype.ToyStore,
            StoreArchetype.Clothing,
            StoreArchetype.Bookstore,
            StoreArchetype.RecordShop,
            StoreArchetype.Sports,
            StoreArchetype.Hardware,
            StoreArchetype.Pharmacy
        };

        private static readonly string[] GatedStoreNames =
        {
            "GUNS & AMMO", "PAWN & FIREARMS", "SURPLUS ARMORY"
        };

        private static readonly string[] AnchorStoreNames =
        {
            "SEARS-ISH ANCHOR", "WOODFIELD DEPT. STORE", "MEGA-PENNEY ANCHOR", "NORTHSTAR DEPT."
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
            PlayerOnlyWalls.Clear();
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
            CorridorLength = ScaleConfig.corridorLength > 40f ? ScaleConfig.corridorLength : Mathf.Max(140f, HalfExtent - 20f);
            Floor2Y = ScaleConfig.floor2Y;
            WellHalf = ScaleConfig.wellHalf;
            MezOuter = ScaleConfig.mezOuter;
            WingHalfW = ScaleConfig.wingHalfW;
            float atr = MezOuter;
            float doorSpan = WingHalfW * 2f; // Full corridor width = 24.0u!

            // 1. Floor 1 Ground Slab (Chunky beveled glossy white ceramic tiles across the sprawling 392x392 footprint)
            CreateFloorBox("MallGroundFloor",
                new Vector3(0f, -0.5f, 0f),
                new Vector3(CorridorLength * 2f + 12f, 1f, CorridorLength * 2f + 12f),
                MallTerrazzoColor, BrightWhiteLightColor, smoothness: 0.93f, tileScale: 0.52f, ceilingStripIntensity: 0.84f,
                groutColor: new Color(0.34f, 0.36f, 0.40f));

            // Grand Court Atrium Center Tile (Warm bright ivory-white ceramic inlay + glossy centerpiece pad)
            CreateFloorBox("GrandCourtTile",
                new Vector3(0f, 0.02f, 0f),
                new Vector3(WellHalf * 2f + 8f, 0.05f, WellHalf * 2f + 8f),
                GrandCourtInlayColor, new Color(0.99f, 0.985f, 0.97f), smoothness: 0.94f, tileScale: 0.45f, ceilingStripIntensity: 0.88f,
                groutColor: new Color(0.38f, 0.37f, 0.35f));
            CreateFloorBox("GrandCourtFountainPad",
                new Vector3(0f, 0.04f, 0f),
                new Vector3(16f, 0.05f, 16f),
                new Color(0.84f, 0.88f, 0.92f), BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.68f, ceilingStripIntensity: 0.90f,
                groutColor: new Color(0.32f, 0.36f, 0.40f));

            // Grand Court Center Fountain at (0, 0) — hoppable low stone rim (MaxY = 0.85f)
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
                Archetype = StoreArchetype.Kiosk,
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
                Archetype = StoreArchetype.Kiosk,
                BoundsXZ = new Rect(-8f, -MezOuter + 2.5f, 16f, 8f),
                ChestPosition = new Vector3(0f, Floor2Y, -mezMid),
                DoorwayPosition = new Vector3(0f, Floor2Y, -WellHalf - 1.2f),
                ThemeColor = new Color(1.0f, 0.42f, 0.62f),
                FloorLevel = 2,
                LightStyle = StoreLightStyle.WarmWhite
            });

            // 4 Wide Sloped Brushed-Steel Escalators hugging the outer edges/corners of the wellHalf=18 atrium!
            Color escalatorRailTrim = new Color(0.76f, 0.78f, 0.82f);
            float escW = 4.2f;
            float escStart = 1.0f;
            BuildEscalator("EscalatorEastNE",  WellHalf - escW, WellHalf, escStart, WellHalf, 2, escalatorRailTrim);       // Ascends +Z into North Balcony
            BuildEscalator("EscalatorWestSW",  -WellHalf, -WellHalf + escW, -WellHalf, -escStart, 3, escalatorRailTrim);   // Ascends -Z into South Balcony
            BuildEscalator("EscalatorNorthNW", -WellHalf, -escStart, WellHalf - escW, WellHalf, 1, escalatorRailTrim);     // Ascends -X into West Balcony
            BuildEscalator("EscalatorSouthSE", escStart, WellHalf, -WellHalf, -WellHalf + escW, 0, escalatorRailTrim);     // Ascends +X into East Balcony

            // 2F Inner Glass Balcony Railings along atrium edges (open gaps at all 4 escalator landings)
            BuildUpperBalconyRailings(escW);

            // 3. Four Long Dead Rising Cardinal Concourse Corridors stretching out to +/-176u!
            float wingHalfW = WingHalfW;
            float northLen = CorridorLength;
            float southLen = CorridorLength;
            float eastLen  = CorridorLength;
            float westLen  = CorridorLength;

            // Crisp glossy white ceramic corridor centerpiece runners with subtle warm/cool accent borders
            Color nsRunnerCol = new Color(0.96f, 0.955f, 0.945f);
            Color ewRunnerCol = new Color(0.945f, 0.96f, 0.975f);
            CreateFloorBox("RunnerN", new Vector3(0f, 0.02f, (atr + northLen) * 0.5f), new Vector3(9.2f, 0.04f, northLen - atr), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerS", new Vector3(0f, 0.02f, -(atr + southLen) * 0.5f), new Vector3(9.2f, 0.04f, southLen - atr), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerE", new Vector3((atr + eastLen) * 0.5f, 0.02f, 0f), new Vector3(eastLen - atr, 0.04f, 9.2f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerW", new Vector3(-(atr + westLen) * 0.5f, 0.02f, 0f), new Vector3(westLen - atr, 0.04f, 9.2f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));

            // Hoppable Mall Planters/Benches spaced cleanly down all 4 long corridors
            BuildConcoursePlanters();

            // Glowing bright-white ceiling fixture trim bars along concourses & Grand Court mezzanine perimeter
            BuildConcourseCeilingFixtures(atr, wingHalfW, northLen, southLen, eastLen, westLen);

            // 4. TWO MASSIVE SEARS-STYLE ANCHOR DEPARTMENT STORES branching off the SIDES of North & South corridors!
            // Placed cleanly off the sides so ALL 4 corridor dead-ends ALWAYS have full-width 24u exterior glass doors!
            float anchorNMinZ = 84f, anchorNMaxZ = 130f;
            float anchorSMinZ = -130f, anchorSMaxZ = -84f;
            BuildSideAnchorDepartmentStore(
                wingHalfW, wingHalfW + 42f, anchorNMinZ, anchorNMaxZ,
                doorSide: 0, AnchorStoreNames[rng.Next(0, 2)],
                new Color(0.20f, 0.58f, 0.98f), StoreLightStyle.BrightWhite);
            BuildSideAnchorDepartmentStore(
                -(wingHalfW + 42f), -wingHalfW, anchorSMinZ, anchorSMaxZ,
                doorSide: 1, AnchorStoreNames[2 + rng.Next(0, 2)],
                new Color(0.96f, 0.28f, 0.36f), StoreLightStyle.WarmWhite);

            // 5. Enterable Inline Stores along ALL 4 long corridors (skipping the 2 side-branching Anchor openings!)
            var inlineSlots = new List<InlineStoreSlot>();
            // North corridor East side (splits cleanly around North-East Anchor at [84..130])
            CollectWingStoresZ(atr + 3f, anchorNMinZ - 1f, wingHalfW, +1, 0, rng, inlineSlots);
            CollectWingStoresZ(anchorNMaxZ + 1f, northLen - 2f, wingHalfW, +1, 0, rng, inlineSlots);
            // North corridor West side (full run)
            CollectWingStoresZ(atr + 3f, northLen - 2f, -wingHalfW, -1, 0, rng, inlineSlots);

            // South corridor East side (full run)
            CollectWingStoresZ(-(southLen - 2f), -(atr + 3f), wingHalfW, +1, 1, rng, inlineSlots);
            // South corridor West side (splits cleanly around South-West Anchor at [-130..-84])
            CollectWingStoresZ(-(southLen - 2f), anchorSMinZ - 1f, -wingHalfW, -1, 1, rng, inlineSlots);
            CollectWingStoresZ(anchorSMaxZ + 1f, -(atr + 3f), -wingHalfW, -1, 1, rng, inlineSlots);

            // East & West corridors (full runs on both sides)
            CollectWingStoresX(atr + 3f, eastLen - 2f, wingHalfW, +1, 2, rng, inlineSlots);
            CollectWingStoresX(atr + 3f, eastLen - 2f, -wingHalfW, -1, 2, rng, inlineSlots);
            CollectWingStoresX(-(westLen - 2f), -(atr + 3f), wingHalfW, +1, 3, rng, inlineSlots);
            CollectWingStoresX(-(westLen - 2f), -(atr + 3f), -wingHalfW, -1, 3, rng, inlineSlots);

            // Seal corner transitions between MezOuter (31) and first stores + between last stores and corridor ends (176)
            BuildCorridorFlankSeals(atr, wingHalfW, northLen, southLen, eastLen, westLen, inlineSlots, anchorNMinZ, anchorNMaxZ, anchorSMinZ, anchorSMaxZ);

            int foodCourtSlotIndex = -1;
            if (inlineSlots.Count > 0)
            {
                // Pick a spacious Floor 1 inline slot closer to central mall for the dedicated warm-lit Dining Court Alcove
                float bestScore = -99999f;
                for (int i = 0; i < inlineSlots.Count; i++)
                {
                    var s = inlineSlots[i];
                    float area = (s.MaxX - s.MinX) * (s.MaxZ - s.MinZ);
                    float dist = Mathf.Sqrt(
                        ((s.MinX + s.MaxX) * 0.5f) * ((s.MinX + s.MaxX) * 0.5f) +
                        ((s.MinZ + s.MaxZ) * 0.5f) * ((s.MinZ + s.MaxZ) * 0.5f));
                    float score = area - dist * 1.15f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        foodCourtSlotIndex = i;
                    }
                }
            }

            int availableInlineCount = inlineSlots.Count - (foodCourtSlotIndex >= 0 ? 1 : 0);
            int gatedTarget = Mathf.Min(availableInlineCount, 3); // Guaranteed 3 gated Gun/Armory/Pawn stores spread across wings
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
            for (int i = 0; i < candidateOrder.Count && gatedIndices.Count < gatedTarget; i++)
            {
                int slotIdx = candidateOrder[i];
                if (usedWings.Add(inlineSlots[slotIdx].WingId))
                    gatedIndices.Add(slotIdx);
            }
            for (int i = 0; i < candidateOrder.Count && gatedIndices.Count < gatedTarget; i++)
            {
                gatedIndices.Add(candidateOrder[i]);
            }

            var shuffledGatedNames = new List<string>(GatedStoreNames);
            for (int i = shuffledGatedNames.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                string tmp = shuffledGatedNames[i];
                shuffledGatedNames[i] = shuffledGatedNames[j];
                shuffledGatedNames[j] = tmp;
            }

            // Build a balanced shuffled queue of all 8 distinct store archetypes so every personality shines across the mall!
            var archetypeOrder = new List<StoreArchetype>(InlineArchetypes);
            for (int i = archetypeOrder.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                var tmp = archetypeOrder[i];
                archetypeOrder[i] = archetypeOrder[j];
                archetypeOrder[j] = tmp;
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
                StoreArchetype arch = isGated
                    ? StoreArchetype.GatedGunArmory
                    : archetypeOrder[idx % archetypeOrder.Count];
                BuildInlineStore(slot.MinX, slot.MaxX, slot.MinZ, slot.MaxZ, slot.DoorSide, rng, ref idx, arch, isGated, gatedName);
            }

            // Dedicated Floor 2 Upper Balcony Terrace Food Court (NO LOOT — finite healing food pickups only!)
            BuildFloor2BalconyFoodCourt(rng);

            // 6. ALL 4 CORRIDOR DEAD-ENDS ALWAYS GET A FULL-WIDTH (24u) COMMERCIAL GLASS ENTRANCE BANK + DAYTIME EXTERIOR!
            BuildFullWidthCorridorEntrance("NORTH PLAZA ENTRANCE", new Vector3(0f, 0f, northLen), Vector3.back, doorSpan, rng);
            BuildFullWidthCorridorEntrance("SOUTH PLAZA ENTRANCE", new Vector3(0f, 0f, -southLen), Vector3.forward, doorSpan, rng);
            BuildFullWidthCorridorEntrance("EAST PLAZA ENTRANCE",  new Vector3(eastLen, 0f, 0f), Vector3.left, doorSpan, rng);
            BuildFullWidthCorridorEntrance("WEST PLAZA ENTRANCE",  new Vector3(-westLen, 0f, 0f), Vector3.right, doorSpan, rng);

            // TODO(Backrooms): Pinned secret "EMPLOYEES ONLY" buzzing yellow maintenance door tucked on the solid West corridor flank
            BackroomsDoorPosition = new Vector3(-westLen + 3.2f, 0f, -wingHalfW + 0.15f);
            CreateBox("PinnedBackroomsDoor", new Vector3(-westLen + 3.2f, 1.9f, -wingHalfW + 0.15f), new Vector3(2.6f, 3.8f, 0.45f), new Color(0.92f, 0.78f, 0.24f), 0.35f);

            // Zone-distributed spawn points across all 4 long corridors, mid-concourses, near doors & 2F mezzanine corners
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, northLen - 8f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -(southLen - 8f)));
            ZombieSpawnPoints.Add(new Vector3(eastLen - 8f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-(westLen - 8f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, 118f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -118f));
            ZombieSpawnPoints.Add(new Vector3(118f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-118f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, 64f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -64f));
            ZombieSpawnPoints.Add(new Vector3(64f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-64f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(mezMid, Floor2Y, mezMid));
            ZombieSpawnPoints.Add(new Vector3(-mezMid, Floor2Y, -mezMid));

            PopulateSegwaySpawnPoints(northLen, southLen, eastLen, westLen);
        }

        private void BuildCorridorFlankSeals(
            float atr,
            float wingHalfW,
            float northLen,
            float southLen,
            float eastLen,
            float westLen,
            List<InlineStoreSlot> slots,
            float anchorNMinZ,
            float anchorNMaxZ,
            float anchorSMinZ,
            float anchorSMaxZ)
        {
            const float sealT = 1.0f;
            const float sealH = 8.4f;
            Color wallCol = MallPlasterWallColor;

            // Corner pillars transitioning Grand Court Mezzanine (31u) into the 4 corridor walls (+/-12u)
            AddWallBox(wingHalfW, atr + 1.0f, atr - 1.0f, atr + 3.2f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 1.0f, -wingHalfW, atr - 1.0f, atr + 3.2f, 0f, sealH, wallCol, false);
            AddWallBox(wingHalfW, atr + 1.0f, -atr - 3.2f, -atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 1.0f, -wingHalfW, -atr - 3.2f, -atr + 1.0f, 0f, sealH, wallCol, false);

            AddWallBox(atr - 1.0f, atr + 3.2f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(atr - 1.0f, atr + 3.2f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 3.2f, -atr + 1.0f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 3.2f, -atr + 1.0f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);

            // Seal any remaining gaps along each corridor flank between MezOuter (atr) and CorridorLength
            SealCorridorSideZ(atr, northLen, wingHalfW, +1, slots, anchorNMinZ, anchorNMaxZ, sealT, sealH, wallCol);
            SealCorridorSideZ(atr, northLen, -wingHalfW, -1, slots, 9999f, 9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-southLen, -atr, wingHalfW, +1, slots, 9999f, 9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-southLen, -atr, -wingHalfW, -1, slots, anchorSMinZ, anchorSMaxZ, sealT, sealH, wallCol);

            SealCorridorSideX(atr, eastLen, wingHalfW, +1, slots, sealT, sealH, wallCol);
            SealCorridorSideX(atr, eastLen, -wingHalfW, -1, slots, sealT, sealH, wallCol);
            SealCorridorSideX(-westLen, -atr, wingHalfW, +1, slots, sealT, sealH, wallCol);
            SealCorridorSideX(-westLen, -atr, -wingHalfW, -1, slots, sealT, sealH, wallCol);
        }

        private void SealCorridorSideZ(float zMin, float zMax, float wallX, int dirX, List<InlineStoreSlot> slots, float skipMin, float skipMax, float t, float h, Color col)
        {
            var occupied = new List<Vector2>();
            if (skipMin < skipMax) occupied.Add(new Vector2(skipMin, skipMax));
            int expectSide = dirX > 0 ? 0 : 1;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.DoorSide != expectSide) continue;
                float sWallX = expectSide == 0 ? s.MinX : s.MaxX;
                if (Mathf.Abs(sWallX - wallX) > 1.5f) continue;
                if (s.MaxZ <= zMin || s.MinZ >= zMax) continue;
                occupied.Add(new Vector2(s.MinZ, s.MaxZ));
            }
            occupied.Sort((a, b) => a.x.CompareTo(b.x));
            float cur = zMin;
            float xA = dirX > 0 ? wallX : wallX - t;
            float xB = dirX > 0 ? wallX + t : wallX;
            for (int i = 0; i < occupied.Count; i++)
            {
                if (occupied[i].x > cur + 0.25f)
                    AddWallBox(xA, xB, cur, occupied[i].x, 0f, h, col, false);
                cur = Mathf.Max(cur, occupied[i].y);
            }
            if (zMax > cur + 0.25f)
                AddWallBox(xA, xB, cur, zMax, 0f, h, col, false);
        }

        private void SealCorridorSideX(float xMin, float xMax, float wallZ, int dirZ, List<InlineStoreSlot> slots, float t, float h, Color col)
        {
            var occupied = new List<Vector2>();
            int expectSide = dirZ > 0 ? 2 : 3;
            for (int i = 0; i < slots.Count; i++)
            {
                var s = slots[i];
                if (s.DoorSide != expectSide) continue;
                float sWallZ = expectSide == 2 ? s.MinZ : s.MaxZ;
                if (Mathf.Abs(sWallZ - wallZ) > 1.5f) continue;
                if (s.MaxX <= xMin || s.MinX >= xMax) continue;
                occupied.Add(new Vector2(s.MinX, s.MaxX));
            }
            occupied.Sort((a, b) => a.x.CompareTo(b.x));
            float cur = xMin;
            float zA = dirZ > 0 ? wallZ : wallZ - t;
            float zB = dirZ > 0 ? wallZ + t : wallZ;
            for (int i = 0; i < occupied.Count; i++)
            {
                if (occupied[i].x > cur + 0.25f)
                    AddWallBox(cur, occupied[i].x, zA, zB, 0f, h, col, false);
                cur = Mathf.Max(cur, occupied[i].y);
            }
            if (xMax > cur + 0.25f)
                AddWallBox(cur, xMax, zA, zB, 0f, h, col, false);
        }

        private void PopulateSegwaySpawnPoints(float northLen, float southLen, float eastLen, float westLen)
        {
            // (1) 4 Long Concourse Wings — mid-corridor security stations + near-entrance security kiosks
            TryAddSegwaySpawnPoint(new Vector3(-6.8f, 0f, 44.0f), 160f, "North Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(6.8f, 0f, -44.0f), -20f, "South Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(64.0f, 0f, 6.4f), -110f, "East Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(-64.0f, 0f, -6.4f), 70f, "West Wing Mid Security");

            TryAddSegwaySpawnPoint(new Vector3(-7.0f, 0f, northLen - 12f), 175f, "North Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(7.0f, 0f, -(southLen - 12f)), 5f, "South Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(eastLen - 12f, 0f, 6.8f), -95f, "East Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-(westLen - 12f), 0f, 6.8f), 95f, "West Plaza Entrance Security");

            // (2) 1 at Grand Court near the center fountain
            TryAddSegwaySpawnPoint(new Vector3(6.8f, 0f, 6.5f), -135f, "Grand Court Fountain");

            // (3) 1 near each side-branching Anchor Dept Store archway
            TryAddSegwaySpawnPoint(new Vector3(7.2f, 0f, 107f), -90f, "North-East Anchor Entrance");
            TryAddSegwaySpawnPoint(new Vector3(-7.2f, 0f, -107f), 90f, "South-West Anchor Entrance");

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

            Vector2 safeXZ = ResolvePlayerWallsXZ(chosen.x, chosen.z, 0.85f, chosen.y);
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

        private void BuildSideAnchorDepartmentStore(float minX, float maxX, float minZ, float maxZ, int doorSide, string storeName, Color theme, StoreLightStyle lightStyle)
        {
            float t = 1.0f, h = 12.5f, doorW = 14.0f;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            Color wallCol = MallPlasterWallColor;

            Color lightColor = GetStoreLightColor(lightStyle);
            Color baseTile = lightStyle == StoreLightStyle.WarmWhite
                ? new Color(0.84f, 0.77f, 0.66f)
                : new Color(0.92f, 0.94f, 0.96f);
            Color groutCol = lightStyle == StoreLightStyle.WarmWhite
                ? new Color(0.45f, 0.39f, 0.31f)
                : new Color(0.36f, 0.39f, 0.44f);
            Color anchorFloor = Color.Lerp(baseTile, theme, 0.06f);

            CreateFloorBox("AnchorFloor",
                new Vector3(midX, 0.03f, midZ),
                new Vector3(maxX - minX - 1f, 0.05f, maxZ - minZ - 1f),
                anchorFloor, lightColor, smoothness: 0.91f, tileScale: 0.56f, ceilingStripIntensity: 0.80f, groutColor: groutCol);

            CreateStorePointLight($"{storeName}_AnchorLight", new Vector3(midX, 8.6f, midZ), lightColor, range: 44f, intensity: 2.25f);
            BuildStoreCeilingLightStrips(minX + t + 0.45f, maxX - t - 0.45f, minZ + t + 0.45f, maxZ - t - 0.45f, h - 0.65f, lightColor, isAnchor: true);

            // Department Store interior display pillars & clothing/department display islands
            AddWallBox(midX - 2.0f, midX + 2.0f, midZ - 11.0f, midZ - 8.6f, 0f, h - 0.4f, wallCol, true);
            AddWallBox(midX - 2.0f, midX + 2.0f, midZ + 8.6f, midZ + 11.0f, 0f, h - 0.4f, wallCol, true);

            // Visual department store checkout & merchandise racks along the back/side walls
            Color deptRack = Color.Lerp(theme, new Color(0.25f, 0.28f, 0.34f), 0.55f);
            CreateBox("AnchorMerchWallN", new Vector3(midX, 1.4f, maxZ - 2.0f), new Vector3(18f, 2.8f, 1.0f), deptRack, smoothness: 0.40f);
            CreateBox("AnchorMerchWallS", new Vector3(midX, 1.4f, minZ + 2.0f), new Vector3(18f, 2.8f, 1.0f), deptRack, smoothness: 0.40f);

            // Outer walls with wide 14u archway facing the corridor (doorSide 0 = West-facing into North corridor, doorSide 1 = East-facing into South corridor)
            AddWallBox(minX, maxX, minZ, minZ + t, 0f, h, wallCol, true);
            AddWallBox(minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, true);

            Vector3 doorwayPos, chestPos, shrinePos;
            if (doorSide == 0)
            {
                AddWallBox(minX, minX + t, minZ, midZ - doorW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, midZ + doorW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorNeonSign", new Vector3(minX - 0.14f, h + 0.75f, midZ), new Vector3(0.6f, 1.6f, 22f), theme, 0.90f);
                doorwayPos = new Vector3(minX, 0f, midZ);
                chestPos = new Vector3(maxX - 8.5f, 0f, midZ - 11.0f);
                shrinePos = new Vector3(maxX - 8.5f, 0f, midZ + 11.0f);
            }
            else
            {
                AddWallBox(maxX - t, maxX, minZ, midZ - doorW * 0.5f, 0f, h, wallCol, true);
                AddWallBox(maxX - t, maxX, midZ + doorW * 0.5f, maxZ, 0f, h, wallCol, true);
                AddWallBox(minX, minX + t, minZ, maxZ, 0f, h, wallCol, true);
                CreateBox("AnchorNeonSign", new Vector3(maxX + 0.14f, h + 0.75f, midZ), new Vector3(0.6f, 1.6f, 22f), theme, 0.90f);
                doorwayPos = new Vector3(maxX, 0f, midZ);
                chestPos = new Vector3(minX + 8.5f, 0f, midZ + 11.0f);
                shrinePos = new Vector3(minX + 8.5f, 0f, midZ - 11.0f);
            }

            Stores.Add(new StoreRoomInfo
            {
                StoreName = storeName,
                Archetype = StoreArchetype.AnchorDepartment,
                BoundsXZ = new Rect(minX, minZ, maxX - minX, maxZ - minZ),
                ChestPosition = chestPos,
                DoorwayPosition = doorwayPos,
                ThemeColor = theme,
                IsAnchorDepartmentStore = true,
                HasRiskShrine = true,
                RiskShrinePosition = shrinePos,
                FloorLevel = 1,
                LightStyle = lightStyle
            });
        }

        private void BuildFullWidthCorridorEntrance(string doorName, Vector3 doorCenter, Vector3 inwardNormal, float doorWidth, System.Random rng)
        {
            inwardNormal.y = 0f;
            inwardNormal.Normalize();
            Vector3 outward = -inwardNormal;
            Vector3 tangent = new Vector3(-inwardNormal.z, 0f, inwardNormal.x);

            float halfW = doorWidth * 0.5f; // 12.0u -> spans entire 24.0u corridor width!
            bool alongX = Mathf.Abs(inwardNormal.x) > 0.5f;

            // Flanking masonry piers connecting the 24u commercial glass bank into the outer mall walls
            Color pierCol = MallPlasterWallColor;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pierCenter = doorCenter + tangent * (side * (halfW + 1.15f));
                AddOrientedWallBox(pierCenter, alongX ? 1.8f : 2.3f, alongX ? 2.3f : 1.8f, 0f, 12.5f, pierCol, false);
            }

            // Blocking WallBox across the entire 24u closed glass entrance (disabled on OpenGlassDoor so zombies flood in!)
            int blockingIdx = Walls.Count;
            float blockSX = alongX ? 1.10f : doorWidth;
            float blockSZ = alongX ? doorWidth : 1.10f;
            Walls.Add(new WallBox
            {
                MinX = doorCenter.x - blockSX * 0.5f,
                MaxX = doorCenter.x + blockSX * 0.5f,
                MinZ = doorCenter.z - blockSZ * 0.5f,
                MaxZ = doorCenter.z + blockSZ * 0.5f,
                MinY = 0f,
                MaxY = 6.4f,
                IsStoreWall = false
            });

            // PERMANENT PLAYER-ONLY ONE-WAY THRESHOLD BLOCKER (NEVER removed when door opens!)
            // Guarantees player & Segways can NEVER exit into the exterior parking lot even when doors are wide open!
            Vector3 playerBlockCenter = doorCenter + inwardNormal * 0.45f;
            float pBlockSX = alongX ? 0.90f : (doorWidth + 3.0f);
            float pBlockSZ = alongX ? (doorWidth + 3.0f) : 0.90f;
            PlayerOnlyWalls.Add(new WallBox
            {
                MinX = playerBlockCenter.x - pBlockSX * 0.5f,
                MaxX = playerBlockCenter.x + pBlockSX * 0.5f,
                MinZ = playerBlockCenter.z - pBlockSZ * 0.5f,
                MaxZ = playerBlockCenter.z + pBlockSZ * 0.5f,
                MinY = 0f,
                MaxY = 14.0f,
                IsStoreWall = false
            });

            // Commercial 24u-Wide Glass Entrance Bank Visual Frame (local +Z = inward into mall)
            var frameRoot = new GameObject($"{doorName}_FullWidthGlassBank").transform;
            frameRoot.SetParent(_mallRoot.transform, false);
            frameRoot.position = doorCenter;
            frameRoot.rotation = Quaternion.LookRotation(inwardNormal, Vector3.up);

            Color brushedSteel = new Color(0.72f, 0.76f, 0.82f);
            Color darkAluminum = new Color(0.22f, 0.25f, 0.30f);
            Material glassMat = CreateGlassMaterial(new Color(0.70f, 0.90f, 1.00f, 0.28f));

            // Heavy outer jambs, tall steel mullions, overhead glass transom & exterior steel vestibule canopy
            CreateLocalBox("LeftOuterJamb", frameRoot, new Vector3(-halfW - 0.16f, 4.4f, 0f), new Vector3(0.34f, 8.8f, 0.56f), darkAluminum, 0f, 0.55f, 0.75f);
            CreateLocalBox("RightOuterJamb", frameRoot, new Vector3(halfW + 0.16f, 4.4f, 0f), new Vector3(0.34f, 8.8f, 0.56f), darkAluminum, 0f, 0.55f, 0.75f);
            CreateLocalBox("MainTransomBeam", frameRoot, new Vector3(0f, 5.25f, 0f), new Vector3(doorWidth + 0.64f, 0.38f, 0.58f), darkAluminum, 0f, 0.55f, 0.78f);
            CreateLocalBox("UpperFasciaHeader", frameRoot, new Vector3(0f, 8.60f, 0f), new Vector3(doorWidth + 0.80f, 0.56f, 0.64f), brushedSteel, 0f, 0.65f, 0.80f);

            // Overhead translucent glass transom clerestory panes letting bright daytime sky shine into the corridor!
            var transomPane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            transomPane.name = "OverheadTransomGlass";
            transomPane.transform.SetParent(frameRoot, false);
            transomPane.transform.localPosition = new Vector3(0f, 6.88f, 0f);
            transomPane.transform.localScale = new Vector3(doorWidth - 0.3f, 2.86f, 0.10f);
            var transomCol = transomPane.GetComponent<Collider>();
            if (transomCol != null) Destroy(transomCol);
            transomPane.GetComponent<MeshRenderer>().sharedMaterial = glassMat;

            // Exterior brushed-steel vestibule entrance canopy overhanging the sunlit sidewalk
            CreateLocalBox("VestibuleCanopyRoof", frameRoot, new Vector3(0f, 5.55f, -3.2f), new Vector3(doorWidth + 1.2f, 0.34f, 6.4f), brushedSteel, 0f, 0.62f, 0.72f);
            CreateLocalBox("VestibuleCanopyRim", frameRoot, new Vector3(0f, 5.55f, -6.35f), new Vector3(doorWidth + 1.3f, 0.44f, 0.24f), darkAluminum, 0f, 0.55f, 0.80f);
            CreateLocalBox("CanopyPillarL", frameRoot, new Vector3(-halfW + 0.35f, 2.75f, -5.8f), new Vector3(0.42f, 5.5f, 0.42f), brushedSteel, 0f, 0.65f, 0.82f);
            CreateLocalBox("CanopyPillarR", frameRoot, new Vector3(halfW - 0.35f, 2.75f, -5.8f), new Vector3(0.42f, 5.5f, 0.42f), brushedSteel, 0f, 0.65f, 0.82f);

            // Overhead status beacon bar spanning the commercial entrance (sky-blue when closed -> pulsing crimson when breached!)
            var beaconGo = CreateLocalBox("DoorStatusBeacon", frameRoot, new Vector3(0f, 5.66f, 0.20f), new Vector3(doorWidth * 0.82f, 0.36f, 0.28f), new Color(0.32f, 0.86f, 1.0f), 1.05f);

            // Divide the 24u-wide entrance bank into 3 commercial double-door bays (each 8u wide = 6 tall glass leaves total!)
            // Vertical brushed-steel mullions at -4u and +4u (and clerestory mullions above)
            const int bayCount = 3;
            float bayW = doorWidth / bayCount; // 8.0u per double-door bay
            Transform mainLeftPivot = null;
            Transform mainRightPivot = null;
            var extraLefts = new List<Transform>(2);
            var extraRights = new List<Transform>(2);

            for (int b = 0; b < bayCount; b++)
            {
                float bayLeft = -halfW + b * bayW;
                float bayRight = bayLeft + bayW;
                if (b > 0)
                {
                    // Brushed steel structural mullion dividing double-door bays
                    CreateLocalBox($"SteelMullion_{b}", frameRoot, new Vector3(bayLeft, 4.4f, 0f), new Vector3(0.24f, 8.8f, 0.44f), brushedSteel, 0f, 0.72f, 0.85f);
                }

                float leafW = (bayW - 0.28f) * 0.5f;
                Transform lp = BuildGlassDoorLeaf($"Bay{b}_LeftLeaf", frameRoot, new Vector3(bayLeft + 0.12f, 0f, 0f), +1f, leafW, brushedSteel, glassMat);
                Transform rp = BuildGlassDoorLeaf($"Bay{b}_RightLeaf", frameRoot, new Vector3(bayRight - 0.12f, 0f, 0f), -1f, leafW, brushedSteel, glassMat);
                if (b == 1)
                {
                    mainLeftPivot = lp;
                    mainRightPivot = rp;
                }
                else
                {
                    extraLefts.Add(lp);
                    extraRights.Add(rp);
                }
            }

            // Build bright visible SUNLIT DAYTIME EXTERIOR PARKING LOT right outside the 24u glass doors!
            BuildDaytimeParkingLotExterior(doorName, doorCenter, outward, tangent, doorWidth, rng);

            float thresholdLimit = Mathf.Abs(alongX ? doorCenter.x : doorCenter.z) - 0.85f;
            GlassDoors.Add(new GlassDoorInfo
            {
                DoorName = doorName,
                DoorCenter = doorCenter,
                InwardNormal = inwardNormal,
                VestibuleCenter = doorCenter + outward * 7.5f,
                InsideDropPos = doorCenter + inwardNormal * 5.2f,
                DoorWidth = doorWidth,
                PlayerThresholdLimit = thresholdLimit,
                IsOpen = false,
                BlockingWallIndex = blockingIdx,
                LeftLeafPivot = mainLeftPivot,
                RightLeafPivot = mainRightPivot,
                ExtraLeftLeafPivots = extraLefts,
                ExtraRightLeafPivots = extraRights,
                FrameRoot = frameRoot,
                FrameBasePos = doorCenter,
                StatusBeaconRenderer = beaconGo.GetComponent<MeshRenderer>()
            });
        }

        private void BuildDaytimeParkingLotExterior(string doorName, Vector3 doorCenter, Vector3 outward, Vector3 tangent, float doorWidth, System.Random rng)
        {
            var extRoot = new GameObject($"{doorName}_DaytimeExterior").transform;
            extRoot.SetParent(_mallRoot.transform, false);
            extRoot.position = doorCenter;
            // Local +Z points OUTWARD into the sunlit parking lot
            extRoot.rotation = Quaternion.LookRotation(outward, Vector3.up);

            float halfW = doorWidth * 0.5f;

            // 1. Bright sunlit pale concrete entrance sidewalk & curb right outside the glass
            Color sidewalkCol = new Color(0.84f, 0.83f, 0.79f);
            Color curbCol = new Color(0.90f, 0.88f, 0.82f);
            Color asphaltCol = new Color(0.36f, 0.38f, 0.42f); // Sunlit daytime pale asphalt
            Color stallYellow = new Color(0.98f, 0.82f, 0.16f);
            Color crosswalkWhite = new Color(0.95f, 0.96f, 0.98f);

            CreateLocalBox("ExteriorSidewalk", extRoot, new Vector3(0f, -0.02f, 3.6f), new Vector3(doorWidth + 32f, 0.16f, 6.8f), sidewalkCol, 0f, 0.25f);
            CreateLocalBox("ExteriorCurb", extRoot, new Vector3(0f, 0.08f, 7.05f), new Vector3(doorWidth + 32f, 0.22f, 0.42f), curbCol, 0f, 0.30f);

            // 2. Expansive sunlit daytime asphalt parking lot stretching from Z=7 to Z=44
            CreateLocalBox("ParkingLotAsphalt", extRoot, new Vector3(0f, -0.10f, 26.0f), new Vector3(76f, 0.18f, 39f), asphaltCol, 0f, 0.20f);

            // Crisp white crosswalk stripes right outside the mall entrance doors
            for (int c = -4; c <= 4; c++)
            {
                CreateLocalBox($"Crosswalk_{c}", extRoot, new Vector3(c * 2.1f, 0.01f, 9.6f), new Vector3(1.1f, 0.03f, 3.4f), crosswalkWhite, 0.12f);
            }

            // Yellow painted parking stall lines along two rows (Z = 15..22 and Z = 28..35)
            for (int s = -6; s <= 6; s++)
            {
                float sx = s * 4.4f;
                CreateLocalBox($"StallLineA_{s}", extRoot, new Vector3(sx, 0.01f, 18.2f), new Vector3(0.22f, 0.03f, 6.8f), stallYellow, 0.10f);
                CreateLocalBox($"StallLineB_{s}", extRoot, new Vector3(sx, 0.01f, 31.8f), new Vector3(0.22f, 0.03f, 6.8f), stallYellow, 0.10f);
            }
            CreateLocalBox("StallSpineA", extRoot, new Vector3(0f, 0.01f, 21.6f), new Vector3(54f, 0.03f, 0.24f), stallYellow, 0.10f);
            CreateLocalBox("StallSpineB", extRoot, new Vector3(0f, 0.01f, 28.4f), new Vector3(54f, 0.03f, 0.24f), stallYellow, 0.10f);

            // 3. Colorful chunky cartoon parked cars out in the sunlit parking stalls (visual backdrop beyond zombie spawn lane)
            Color[] carColors =
            {
                new Color(0.92f, 0.22f, 0.24f), // Cherry red sedan
                new Color(0.98f, 0.78f, 0.16f), // Sunny yellow hatchback
                new Color(0.18f, 0.72f, 0.88f), // Teal compact SUV
                new Color(0.94f, 0.95f, 0.98f), // White mall van
                new Color(0.22f, 0.44f, 0.90f), // Cobalt blue coupe
                new Color(0.32f, 0.78f, 0.42f)  // Mint green wagon
            };
            float[] carSlotsX = { -15.4f, -6.6f, 6.6f, 15.4f, -11.0f, 11.0f };
            float[] carSlotsZ = { 18.4f, 18.4f, 18.4f, 18.4f, 31.6f, 31.6f };
            for (int c = 0; c < carSlotsX.Length; c++)
            {
                Color bodyCol = carColors[(c + rng.Next(0, carColors.Length)) % carColors.Length];
                float yawJitter = (c >= 4 ? 180f : 0f) + (rng.Next(-7, 8));
                BuildParkedCartoonCar(extRoot, new Vector3(carSlotsX[c], 0f, carSlotsZ[c]), yawJitter, bodyCol);
            }

            // 4. Tall parking-lot lamp posts + concrete bases
            Color poleCol = new Color(0.54f, 0.58f, 0.64f);
            Color bulbCol = new Color(1.00f, 0.97f, 0.86f);
            float[] lampX = { -18f, 0f, 18f };
            for (int l = 0; l < lampX.Length; l++)
            {
                Vector3 lp = new Vector3(lampX[l], 0f, 25.0f);
                CreateLocalBox($"LotLampBase_{l}", extRoot, lp + new Vector3(0f, 0.55f, 0f), new Vector3(0.9f, 1.1f, 0.9f), curbCol);
                CreateLocalBox($"LotLampPole_{l}", extRoot, lp + new Vector3(0f, 5.2f, 0f), new Vector3(0.28f, 9.4f, 0.28f), poleCol, 0f, 0.55f, 0.75f);
                CreateLocalBox($"LotLampArm_{l}", extRoot, lp + new Vector3(0f, 9.8f, 0f), new Vector3(2.8f, 0.22f, 0.26f), poleCol, 0f, 0.55f, 0.75f);
                CreateLocalBox($"LotLampHeadL_{l}", extRoot, lp + new Vector3(-1.2f, 9.65f, 0f), new Vector3(0.75f, 0.22f, 0.55f), bulbCol, 1.1f);
                CreateLocalBox($"LotLampHeadR_{l}", extRoot, lp + new Vector3(1.2f, 9.65f, 0f), new Vector3(0.75f, 0.22f, 0.55f), bulbCol, 1.1f);
            }

            // 5. Distant lush daytime greenery berm & stylized parkway trees along the parking lot perimeter
            Color grassCol = new Color(0.32f, 0.68f, 0.28f);
            Color leafLight = new Color(0.36f, 0.76f, 0.30f);
            Color leafDark = new Color(0.22f, 0.56f, 0.24f);
            Color trunkCol = new Color(0.46f, 0.30f, 0.16f);
            CreateLocalBox("DistantGrassBerm", extRoot, new Vector3(0f, 0.35f, 41.5f), new Vector3(84f, 0.9f, 6.5f), grassCol, 0f, 0.15f);
            for (int tr = -4; tr <= 4; tr++)
            {
                float tx = tr * 8.4f;
                CreateLocalBox($"TreeTrunk_{tr}", extRoot, new Vector3(tx, 2.2f, 41.2f), new Vector3(0.75f, 3.6f, 0.75f), trunkCol);
                CreateLocalBox($"TreeCrownA_{tr}", extRoot, new Vector3(tx, 5.2f, 41.2f), new Vector3(4.2f, 3.4f, 3.8f), (tr % 2 == 0) ? leafLight : leafDark);
                CreateLocalBox($"TreeCrownB_{tr}", extRoot, new Vector3(tx, 7.2f, 41.2f), new Vector3(2.8f, 2.2f, 2.6f), leafLight);
            }

            // 6. Bright SUNNY DAYTIME SKY BACKDROP + Puffy White Clouds + Warm Golden Sun Disc visible through every door!
            Color daySkyBlue = new Color(0.44f, 0.78f, 1.00f);
            Color dayHorizonBlue = new Color(0.74f, 0.91f, 1.00f);
            Color cloudWhite = new Color(0.99f, 0.99f, 1.00f);
            Color sunGold = new Color(1.00f, 0.95f, 0.62f);

            CreateLocalBox("DaytimeSkyBackdrop", extRoot, new Vector3(0f, 18.0f, 46.0f), new Vector3(96f, 34f, 0.5f), daySkyBlue, 0.95f);
            CreateLocalBox("DaytimeHorizonBand", extRoot, new Vector3(0f, 5.5f, 45.6f), new Vector3(96f, 9.5f, 0.4f), dayHorizonBlue, 0.92f);
            CreateLocalBox("DaytimeCloudL", extRoot, new Vector3(-16f, 17.5f, 44.8f), new Vector3(12f, 3.2f, 0.6f), cloudWhite, 0.98f);
            CreateLocalBox("DaytimeCloudM", extRoot, new Vector3(2f, 21.0f, 44.8f), new Vector3(15f, 3.8f, 0.6f), cloudWhite, 0.98f);
            CreateLocalBox("DaytimeCloudR", extRoot, new Vector3(19f, 16.0f, 44.8f), new Vector3(10f, 2.8f, 0.6f), cloudWhite, 0.98f);
            CreateLocalBox("DaytimeSunDisc", extRoot, new Vector3(14f, 23.5f, 44.5f), new Vector3(4.6f, 4.6f, 0.6f), sunGold, 1.45f);

            // Warm bright daytime sunlight pool right outside the entrance glass so sunlight spills into the mall vestibule!
            CreateStorePointLight($"{doorName}_DaytimeSunlight", doorCenter + outward * 9.5f + Vector3.up * 8.5f,
                new Color(1.00f, 0.97f, 0.88f), range: 44f, intensity: 3.1f);
        }

        private void BuildParkedCartoonCar(Transform parent, Vector3 localPos, float localYaw, Color bodyColor)
        {
            var car = new GameObject("ParkedCartoonCar").transform;
            car.SetParent(parent, false);
            car.localPosition = localPos;
            car.localRotation = Quaternion.Euler(0f, localYaw, 0f);

            Color cabinGlass = new Color(0.45f, 0.74f, 0.92f);
            Color tireCol = new Color(0.12f, 0.13f, 0.16f);
            Color bumperCol = new Color(0.76f, 0.79f, 0.84f);
            Color headlightCol = new Color(1.00f, 0.96f, 0.74f);
            Color taillightCol = new Color(0.95f, 0.18f, 0.20f);

            // Chunky lower chassis & upper cabin roof
            CreateLocalBox("CarChassis", car, new Vector3(0f, 0.68f, 0f), new Vector3(2.15f, 0.76f, 4.40f), bodyColor, 0f, 0.72f, 0.18f);
            CreateLocalBox("CarCabin", car, new Vector3(0f, 1.32f, -0.15f), new Vector3(1.88f, 0.64f, 2.30f), bodyColor, 0f, 0.72f, 0.18f);
            CreateLocalBox("CarWindows", car, new Vector3(0f, 1.32f, -0.15f), new Vector3(1.94f, 0.48f, 2.02f), cabinGlass, 0.15f, 0.90f);
            CreateLocalBox("CarBumperF", car, new Vector3(0f, 0.42f, 2.24f), new Vector3(2.20f, 0.22f, 0.18f), bumperCol, 0f, 0.65f, 0.65f);
            CreateLocalBox("CarBumperR", car, new Vector3(0f, 0.42f, -2.24f), new Vector3(2.20f, 0.22f, 0.18f), bumperCol, 0f, 0.65f, 0.65f);

            // Headlights & taillights
            CreateLocalBox("HeadlightL", car, new Vector3(-0.72f, 0.74f, 2.22f), new Vector3(0.42f, 0.22f, 0.08f), headlightCol, 0.55f);
            CreateLocalBox("HeadlightR", car, new Vector3(0.72f, 0.74f, 2.22f), new Vector3(0.42f, 0.22f, 0.08f), headlightCol, 0.55f);
            CreateLocalBox("TaillightL", car, new Vector3(-0.72f, 0.74f, -2.22f), new Vector3(0.42f, 0.22f, 0.08f), taillightCol, 0.45f);
            CreateLocalBox("TaillightR", car, new Vector3(0.72f, 0.74f, -2.22f), new Vector3(0.42f, 0.22f, 0.08f), taillightCol, 0.45f);

            // 4 chunky cartoon wheels
            CreateLocalBox("WheelFL", car, new Vector3(-1.05f, 0.36f, 1.32f), new Vector3(0.30f, 0.68f, 0.68f), tireCol);
            CreateLocalBox("WheelFR", car, new Vector3(1.05f, 0.36f, 1.32f), new Vector3(0.30f, 0.68f, 0.68f), tireCol);
            CreateLocalBox("WheelRL", car, new Vector3(-1.05f, 0.36f, -1.32f), new Vector3(0.30f, 0.68f, 0.68f), tireCol);
            CreateLocalBox("WheelRR", car, new Vector3(1.05f, 0.36f, -1.32f), new Vector3(0.30f, 0.68f, 0.68f), tireCol);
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
            pane.transform.localPosition = new Vector3(cx, 2.54f, 0f);
            pane.transform.localScale = new Vector3(leafW - 0.18f, 4.56f, 0.09f);
            var col = pane.GetComponent<Collider>();
            if (col != null) Destroy(col);
            pane.GetComponent<MeshRenderer>().sharedMaterial = glassMat;

            // Metallic aluminum frame rails & stiles
            CreateLocalBox("TopRail", pivot, new Vector3(cx, 4.90f, 0f), new Vector3(leafW, 0.24f, 0.16f), aluminum, 0f, 0.68f, 0.80f);
            CreateLocalBox("KickPlate", pivot, new Vector3(cx, 0.26f, 0f), new Vector3(leafW, 0.46f, 0.18f), aluminum, 0f, 0.68f, 0.80f);
            CreateLocalBox("HingeStile", pivot, new Vector3(dirSign * 0.09f, 2.54f, 0f), new Vector3(0.18f, 4.96f, 0.16f), aluminum, 0f, 0.68f, 0.80f);
            CreateLocalBox("MeetingStile", pivot, new Vector3(dirSign * (leafW - 0.09f), 2.54f, 0f), new Vector3(0.18f, 4.96f, 0.16f), aluminum, 0f, 0.68f, 0.80f);

            // Horizontal brushed-steel panic push-bar across waist height
            CreateLocalBox("AluminumPushBar", pivot, new Vector3(cx, 1.50f, 0f), new Vector3(leafW * 0.80f, 0.14f, 0.30f), new Color(0.84f, 0.88f, 0.94f), 0f, 0.78f, 0.85f);
            return pivot;
        }

        public bool OpenGlassDoor(int index)
        {
            if (index < 0 || index >= GlassDoors.Count) return false;
            var door = GlassDoors[index];
            if (door.IsOpen) return false;

            door.IsOpen = true;
            // Disable zombie-blocking WallBox so zombies pour inside — PlayerOnlyWalls threshold stays PERMANENTLY active!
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
            if (door.ExtraLeftLeafPivots != null)
            {
                for (int i = 0; i < door.ExtraLeftLeafPivots.Count; i++)
                    if (door.ExtraLeftLeafPivots[i] != null)
                        door.ExtraLeftLeafPivots[i].localRotation = Quaternion.Euler(0f, -108f, 0f);
            }
            if (door.ExtraRightLeafPivots != null)
            {
                for (int i = 0; i < door.ExtraRightLeafPivots.Count; i++)
                    if (door.ExtraRightLeafPivots[i] != null)
                        door.ExtraRightLeafPivots[i].localRotation = Quaternion.Euler(0f, 108f, 0f);
            }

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
            while (cursor + 15f < zEnd)
            {
                float len = Mathf.Min(zEnd - cursor, rng.Next(16, 22));
                float depth = rng.Next(14, 19);
                float xA = wallX, xB = wallX + dirX * depth;
                slots.Add(new InlineStoreSlot
                {
                    MinX = Mathf.Min(xA, xB),
                    MaxX = Mathf.Max(xA, xB),
                    MinZ = cursor + 0.5f,
                    MaxZ = cursor + len - 0.5f,
                    DoorSide = dirX > 0 ? 0 : 1,
                    WingId = wingId
                });
                cursor += len;
            }
        }

        private void CollectWingStoresX(float xStart, float xEnd, float wallZ, int dirZ, int wingId, System.Random rng, List<InlineStoreSlot> slots)
        {
            float cursor = xStart;
            while (cursor + 15f < xEnd)
            {
                float len = Mathf.Min(xEnd - cursor, rng.Next(16, 22));
                float depth = rng.Next(14, 19);
                float zA = wallZ, zB = wallZ + dirZ * depth;
                slots.Add(new InlineStoreSlot
                {
                    MinX = cursor + 0.5f,
                    MaxX = cursor + len - 0.5f,
                    MinZ = Mathf.Min(zA, zB),
                    MaxZ = Mathf.Max(zA, zB),
                    DoorSide = dirZ > 0 ? 2 : 3,
                    WingId = wingId
                });
                cursor += len;
            }
        }

        private struct StorePersonalityProfile
        {
            public string StoreName;
            public Color ThemeColor;
            public Color AwningColor;
            public Color FloorColor;
            public Color GroutColor;
            public Color WallColor;
            public Color PointLightColor;
            public float FloorSmoothness;
            public float TileScale;
            public float LightIntensity;
            public StoreLightStyle LightStyle;
        }

        private StorePersonalityProfile GetStorePersonality(StoreArchetype archetype, System.Random rng, string gatedNameOverride)
        {
            switch (archetype)
            {
                case StoreArchetype.Arcade:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "ARCADE 99" : "PIXEL PALACE",
                        ThemeColor = new Color(0.14f, 0.94f, 1.00f),       // Electric cyan
                        AwningColor = new Color(0.92f, 0.16f, 0.82f),      // Neon magenta
                        FloorColor = new Color(0.15f, 0.13f, 0.28f),       // Dark neon indigo arcade carpet
                        GroutColor = new Color(0.28f, 0.18f, 0.48f),
                        WallColor = new Color(0.20f, 0.18f, 0.30f),
                        PointLightColor = new Color(0.55f, 0.78f, 1.00f),
                        FloorSmoothness = 0.28f,
                        TileScale = 0.85f,
                        LightIntensity = 2.25f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };

                case StoreArchetype.ToyStore:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "TOY PLANET" : "KIDZ ZONE",
                        ThemeColor = new Color(1.00f, 0.82f, 0.12f),       // Sunny yellow
                        AwningColor = new Color(0.96f, 0.24f, 0.22f),      // Cheerful toy red
                        FloorColor = new Color(0.96f, 0.92f, 0.78f),       // Bright cheerful checkerboard cream-yellow
                        GroutColor = new Color(0.86f, 0.38f, 0.32f),
                        WallColor = new Color(0.95f, 0.92f, 0.84f),
                        PointLightColor = BrightWhiteLightColor,
                        FloorSmoothness = 0.86f,
                        TileScale = 0.64f,
                        LightIntensity = 2.15f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };

                case StoreArchetype.Clothing:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "THREADS BOUTIQUE" : "DENIM CO.",
                        ThemeColor = new Color(0.96f, 0.44f, 0.56f),       // Boutique coral-rose
                        AwningColor = new Color(0.30f, 0.36f, 0.48f),      // Denim slate
                        FloorColor = new Color(0.84f, 0.74f, 0.60f),       // Warm boutique wood-cream
                        GroutColor = new Color(0.52f, 0.43f, 0.33f),
                        WallColor = new Color(0.92f, 0.88f, 0.82f),
                        PointLightColor = WarmWhiteLightColor,
                        FloorSmoothness = 0.78f,
                        TileScale = 0.72f,
                        LightIntensity = 2.05f,
                        LightStyle = StoreLightStyle.WarmWhite
                    };

                case StoreArchetype.Bookstore:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "PAGES & BREW" : "BOOK NOOK",
                        ThemeColor = new Color(0.16f, 0.56f, 0.34f),       // Rich forest green
                        AwningColor = new Color(0.56f, 0.16f, 0.22f),      // Classic burgundy
                        FloorColor = new Color(0.48f, 0.32f, 0.20f),       // Warm walnut hardwood
                        GroutColor = new Color(0.30f, 0.20f, 0.12f),
                        WallColor = new Color(0.86f, 0.81f, 0.72f),
                        PointLightColor = WarmWhiteLightColor,
                        FloorSmoothness = 0.62f,
                        TileScale = 0.80f,
                        LightIntensity = 1.95f,
                        LightStyle = StoreLightStyle.WarmWhite
                    };

                case StoreArchetype.RecordShop:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "VINYL VAULT" : "SOUND WAVE",
                        ThemeColor = new Color(0.68f, 0.30f, 0.96f),       // Retro purple
                        AwningColor = new Color(0.98f, 0.64f, 0.14f),      // Warm vinyl amber
                        FloorColor = new Color(0.28f, 0.24f, 0.34f),       // Dark retro slate-plum
                        GroutColor = new Color(0.46f, 0.36f, 0.54f),
                        WallColor = new Color(0.36f, 0.30f, 0.42f),
                        PointLightColor = new Color(1.00f, 0.84f, 0.64f),
                        FloorSmoothness = 0.68f,
                        TileScale = 0.72f,
                        LightIntensity = 2.05f,
                        LightStyle = StoreLightStyle.WarmWhite
                    };

                case StoreArchetype.Sports:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "MALL SPORTS" : "PRO GEAR",
                        ThemeColor = new Color(0.18f, 0.82f, 0.42f),       // Crisp athletic emerald
                        AwningColor = new Color(0.96f, 0.78f, 0.18f),      // Varsity gold
                        FloorColor = new Color(0.78f, 0.89f, 0.79f),       // Crisp green-white sports court
                        GroutColor = new Color(0.36f, 0.54f, 0.40f),
                        WallColor = new Color(0.88f, 0.92f, 0.89f),
                        PointLightColor = BrightWhiteLightColor,
                        FloorSmoothness = 0.88f,
                        TileScale = 0.60f,
                        LightIntensity = 2.15f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };

                case StoreArchetype.Hardware:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "HARDWARE PLUS" : "TOOL DEPOT",
                        ThemeColor = new Color(0.98f, 0.44f, 0.10f),       // Industrial safety orange
                        AwningColor = new Color(0.28f, 0.32f, 0.38f),      // Steel gray
                        FloorColor = new Color(0.58f, 0.60f, 0.63f),       // Brushed warehouse concrete
                        GroutColor = new Color(0.36f, 0.38f, 0.41f),
                        WallColor = new Color(0.78f, 0.80f, 0.82f),
                        PointLightColor = BrightWhiteLightColor,
                        FloorSmoothness = 0.40f,
                        TileScale = 0.52f,
                        LightIntensity = 2.05f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };

                case StoreArchetype.Pharmacy:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "MALL PHARMACY" : "HEALTH PLUS",
                        ThemeColor = new Color(0.22f, 0.88f, 0.72f),       // Clinical mint
                        AwningColor = new Color(0.94f, 0.98f, 0.98f),      // Crisp white
                        FloorColor = new Color(0.89f, 0.97f, 0.94f),       // Crisp mint-white clinical tile
                        GroutColor = new Color(0.54f, 0.70f, 0.66f),
                        WallColor = new Color(0.93f, 0.97f, 0.96f),
                        PointLightColor = new Color(0.92f, 0.99f, 1.00f),
                        FloorSmoothness = 0.92f,
                        TileScale = 0.78f,
                        LightIntensity = 2.30f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };

                default: // GatedGunArmory
                    return new StorePersonalityProfile
                    {
                        StoreName = !string.IsNullOrEmpty(gatedNameOverride) ? gatedNameOverride : "GUNS & AMMO",
                        ThemeColor = HazardAmberColor,
                        AwningColor = HazardBlackColor,
                        FloorColor = new Color(0.26f, 0.29f, 0.34f),       // Tactical dark slate
                        GroutColor = new Color(0.46f, 0.40f, 0.22f),       // Subtle amber-slate grout
                        WallColor = new Color(0.34f, 0.37f, 0.42f),
                        PointLightColor = new Color(1.00f, 0.88f, 0.64f),
                        FloorSmoothness = 0.74f,
                        TileScale = 0.66f,
                        LightIntensity = 2.25f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };
            }
        }

        private void BuildInlineStore(float minX, float maxX, float minZ, float maxZ, int doorSide, System.Random rng, ref int idx, StoreArchetype archetype, bool isGated = false, string gatedStoreName = null)
        {
            var profile = GetStorePersonality(archetype, rng, gatedStoreName);
            Color theme = profile.ThemeColor;
            string storeName = profile.StoreName;
            StoreLightStyle lightStyle = profile.LightStyle;
            idx++;

            float t = 0.85f, h = 7.8f, doorW = 6.2f;
            Color wallCol = profile.WallColor;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;

            // Per-archetype custom floor, lighting color temperature & ceiling light strips
            CreateFloorBox("StoreFloor",
                new Vector3(midX, 0.03f, midZ),
                new Vector3(maxX - minX - 0.5f, 0.04f, maxZ - minZ - 0.5f),
                profile.FloorColor, profile.PointLightColor,
                smoothness: profile.FloorSmoothness, tileScale: profile.TileScale,
                ceilingStripIntensity: archetype == StoreArchetype.Arcade ? 0.35f : 0.72f,
                groutColor: profile.GroutColor);

            CreateStorePointLight($"{storeName}_StoreLight", new Vector3(midX, 6.2f, midZ), profile.PointLightColor, range: 24f, intensity: profile.LightIntensity);
            BuildStoreCeilingLightStrips(minX + t + 0.30f, maxX - t - 0.30f, minZ + t + 0.30f, maxZ - t - 0.30f, h - 0.20f, profile.PointLightColor, isAnchor: false);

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
                    CreateBox("StoreNeonSign", new Vector3(minX - 0.12f, h + 0.56f, midZ), new Vector3(0.46f, 0.96f, maxZ - minZ - 0.7f), theme, 0.90f);
                    CreateBox("StoreAwningTrim", new Vector3(minX - 0.42f, h - 0.24f, midZ), new Vector3(0.95f, 0.34f, maxZ - minZ - 0.4f), profile.AwningColor, 0.25f);
                }
                doorPos = new Vector3(minX, 0f, midZ);
                chestPos = new Vector3(maxX - 3.6f, 0f, midZ);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(maxX - 5.6f, 0f, midZ - latZ));
                    bonusChests.Add(new Vector3(maxX - 5.6f, 0f, midZ + latZ));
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
                    CreateBox("StoreNeonSign", new Vector3(maxX + 0.12f, h + 0.56f, midZ), new Vector3(0.46f, 0.96f, maxZ - minZ - 0.7f), theme, 0.90f);
                    CreateBox("StoreAwningTrim", new Vector3(maxX + 0.42f, h - 0.24f, midZ), new Vector3(0.95f, 0.34f, maxZ - minZ - 0.4f), profile.AwningColor, 0.25f);
                }
                doorPos = new Vector3(maxX, 0f, midZ);
                chestPos = new Vector3(minX + 3.6f, 0f, midZ);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(minX + 5.6f, 0f, midZ - latZ));
                    bonusChests.Add(new Vector3(minX + 5.6f, 0f, midZ + latZ));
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
                    CreateBox("StoreNeonSign", new Vector3(midX, h + 0.56f, minZ - 0.12f), new Vector3(maxX - minX - 0.7f, 0.96f, 0.46f), theme, 0.90f);
                    CreateBox("StoreAwningTrim", new Vector3(midX, h - 0.24f, minZ - 0.42f), new Vector3(maxX - minX - 0.4f, 0.34f, 0.95f), profile.AwningColor, 0.25f);
                }
                doorPos = new Vector3(midX, 0f, minZ);
                chestPos = new Vector3(midX, 0f, maxZ - 3.6f);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(midX - latX, 0f, maxZ - 5.6f));
                    bonusChests.Add(new Vector3(midX + latX, 0f, maxZ - 5.6f));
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
                    CreateBox("StoreNeonSign", new Vector3(midX, h + 0.56f, maxZ + 0.12f), new Vector3(maxX - minX - 0.7f, 0.96f, 0.46f), theme, 0.90f);
                    CreateBox("StoreAwningTrim", new Vector3(midX, h - 0.24f, maxZ + 0.42f), new Vector3(maxX - minX - 0.4f, 0.34f, 0.95f), profile.AwningColor, 0.25f);
                }
                doorPos = new Vector3(midX, 0f, maxZ);
                chestPos = new Vector3(midX, 0f, minZ + 3.6f);
                if (isGated)
                {
                    bonusChests.Add(new Vector3(midX - latX, 0f, minZ + 5.6f));
                    bonusChests.Add(new Vector3(midX + latX, 0f, minZ + 5.6f));
                }
            }

            // Build unmistakable themed procedural interior props hugged cleanly to side/back walls (zero player snag!)
            BuildStorePersonalityProps(archetype, minX, maxX, minZ, maxZ, doorSide, profile);

            Stores.Add(new StoreRoomInfo
            {
                StoreName = storeName,
                Archetype = archetype,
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

        private void BuildStorePersonalityProps(StoreArchetype archetype, float minX, float maxX, float minZ, float maxZ, int doorSide, StorePersonalityProfile profile)
        {
            // Local coordinate frame centered in the store where +Z points INTO the store (from doorway toward back wall)
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;
            Vector3 inwardDir;
            float roomWidth, roomDepth;
            if (doorSide == 0) { inwardDir = Vector3.right; roomWidth = maxZ - minZ; roomDepth = maxX - minX; }
            else if (doorSide == 1) { inwardDir = Vector3.left; roomWidth = maxZ - minZ; roomDepth = maxX - minX; }
            else if (doorSide == 2) { inwardDir = Vector3.forward; roomWidth = maxX - minX; roomDepth = maxZ - minZ; }
            else { inwardDir = Vector3.back; roomWidth = maxX - minX; roomDepth = maxZ - minZ; }

            var root = new GameObject($"StoreProps_{archetype}").transform;
            root.SetParent(_mallRoot.transform, false);
            root.position = new Vector3(midX, 0f, midZ);
            root.rotation = Quaternion.LookRotation(inwardDir, Vector3.up);

            float halfW = roomWidth * 0.5f - 1.55f;
            float halfD = roomDepth * 0.5f - 1.65f;
            if (halfW < 2.2f || halfD < 2.2f) return;

            switch (archetype)
            {
                case StoreArchetype.Arcade:
                {
                    // Rows of glowing arcade cabinets with bright colored screens & joystick decks along both side walls!
                    Color[] cabCols = { new Color(0.95f, 0.22f, 0.45f), new Color(0.18f, 0.88f, 1.00f), new Color(1.00f, 0.80f, 0.14f), new Color(0.68f, 0.28f, 1.00f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int k = -1; k <= 1; k++)
                        {
                            float z = k * Mathf.Min(2.4f, halfD * 0.55f);
                            float x = side * halfW;
                            Color c = cabCols[(k + 2 + (side > 0 ? 1 : 0)) % cabCols.Length];
                            CreateLocalBox("ArcadeCabBody", root, new Vector3(x, 1.15f, z), new Vector3(1.05f, 2.30f, 1.20f), new Color(0.12f, 0.13f, 0.20f));
                            CreateLocalBox("ArcadeCabScreen", root, new Vector3(x - side * 0.54f, 1.48f, z), new Vector3(0.08f, 0.72f, 0.88f), c, 1.35f);
                            CreateLocalBox("ArcadeCabMarquee", root, new Vector3(x - side * 0.52f, 2.12f, z), new Vector3(0.10f, 0.24f, 1.05f), c, 1.15f);
                            CreateLocalBox("ArcadeControlDeck", root, new Vector3(x - side * 0.62f, 0.96f, z), new Vector3(0.40f, 0.14f, 1.00f), new Color(0.24f, 0.26f, 0.34f));
                        }
                    }
                    break;
                }

                case StoreArchetype.ToyStore:
                {
                    // Chunky colorful toy shelves + giant stacked alphabet/toy blocks in the back corners!
                    Color toyRed = new Color(0.96f, 0.24f, 0.24f);
                    Color toyBlue = new Color(0.20f, 0.64f, 0.98f);
                    Color toyYellow = new Color(1.00f, 0.84f, 0.16f);
                    Color toyGreen = new Color(0.28f, 0.86f, 0.42f);

                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("ToyShelfFrame", root, new Vector3(x, 1.30f, -0.4f), new Vector3(0.95f, 2.60f, halfD * 1.1f), toyYellow);
                        CreateLocalBox("ToyBoxRow1", root, new Vector3(x - side * 0.28f, 0.85f, -1.2f), new Vector3(0.55f, 0.55f, 1.4f), toyRed);
                        CreateLocalBox("ToyBoxRow2", root, new Vector3(x - side * 0.28f, 1.65f, 0.6f), new Vector3(0.55f, 0.55f, 1.4f), toyBlue);
                        CreateLocalBox("ToyBoxRow3", root, new Vector3(x - side * 0.28f, 2.25f, -0.4f), new Vector3(0.55f, 0.45f, 1.2f), toyGreen);
                    }
                    // Giant stacked cartoon toy blocks in back-left & back-right corners
                    CreateLocalBox("GiantBlockBaseL", root, new Vector3(-halfW + 0.4f, 0.65f, halfD - 0.3f), new Vector3(1.3f, 1.3f, 1.3f), toyRed);
                    CreateLocalBox("GiantBlockTopL", root, new Vector3(-halfW + 0.4f, 1.75f, halfD - 0.3f), new Vector3(0.95f, 0.95f, 0.95f), toyYellow);
                    CreateLocalBox("GiantBlockBaseR", root, new Vector3(halfW - 0.4f, 0.65f, halfD - 0.3f), new Vector3(1.3f, 1.3f, 1.3f), toyBlue);
                    CreateLocalBox("GiantBlockTopR", root, new Vector3(halfW - 0.4f, 1.75f, halfD - 0.3f), new Vector3(0.95f, 0.95f, 0.95f), toyGreen);
                    break;
                }

                case StoreArchetype.Clothing:
                {
                    // Chrome boutique clothing racks with colorful hanging garments & folded-shirt display tables
                    Color chrome = new Color(0.84f, 0.88f, 0.92f);
                    Color oak = new Color(0.74f, 0.56f, 0.36f);
                    Color[] garmentCols = { new Color(0.94f, 0.34f, 0.50f), new Color(0.24f, 0.50f, 0.86f), new Color(0.96f, 0.78f, 0.28f), new Color(0.32f, 0.76f, 0.64f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * (halfW - 0.2f);
                        CreateLocalBox("ClothingBarTop", root, new Vector3(x, 1.75f, 0f), new Vector3(0.14f, 0.14f, halfD * 1.2f), chrome, 0f, 0.80f, 0.85f);
                        CreateLocalBox("ClothingBarPostA", root, new Vector3(x, 0.88f, -halfD * 0.55f), new Vector3(0.14f, 1.75f, 0.14f), chrome, 0f, 0.80f, 0.85f);
                        CreateLocalBox("ClothingBarPostB", root, new Vector3(x, 0.88f, halfD * 0.55f), new Vector3(0.14f, 1.75f, 0.14f), chrome, 0f, 0.80f, 0.85f);
                        for (int g = -1; g <= 1; g++)
                        {
                            CreateLocalBox("HangingGarments", root, new Vector3(x, 1.24f, g * 1.6f), new Vector3(0.58f, 0.92f, 1.15f), garmentCols[(g + 2 + (side > 0 ? 1 : 0)) % garmentCols.Length]);
                        }
                    }
                    // Folded-shirt boutique display table near back corner
                    CreateLocalBox("FoldedTable", root, new Vector3(-halfW * 0.55f, 0.44f, halfD - 0.5f), new Vector3(2.2f, 0.88f, 1.2f), oak);
                    CreateLocalBox("FoldedStackA", root, new Vector3(-halfW * 0.55f - 0.45f, 1.02f, halfD - 0.5f), new Vector3(0.65f, 0.30f, 0.65f), garmentCols[0]);
                    CreateLocalBox("FoldedStackB", root, new Vector3(-halfW * 0.55f + 0.45f, 1.02f, halfD - 0.5f), new Vector3(0.65f, 0.36f, 0.65f), garmentCols[1]);
                    break;
                }

                case StoreArchetype.Bookstore:
                {
                    // Tall warm walnut bookshelves lined with colorful book spines + cozy reading table
                    Color walnut = new Color(0.42f, 0.26f, 0.14f);
                    Color[] bookCols = { new Color(0.76f, 0.20f, 0.22f), new Color(0.18f, 0.48f, 0.32f), new Color(0.24f, 0.38f, 0.68f), new Color(0.86f, 0.66f, 0.24f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("BookshelfUnit", root, new Vector3(x, 1.75f, 0f), new Vector3(0.95f, 3.50f, halfD * 1.35f), walnut);
                        for (int row = 0; row < 3; row++)
                        {
                            float ry = 0.72f + row * 0.95f;
                            CreateLocalBox($"BookRow_{row}", root, new Vector3(x - side * 0.32f, ry, 0f), new Vector3(0.46f, 0.52f, halfD * 1.22f), bookCols[(row + (side > 0 ? 1 : 0)) % bookCols.Length]);
                        }
                    }
                    CreateLocalBox("ReadingTable", root, new Vector3(halfW * 0.52f, 0.42f, halfD - 0.55f), new Vector3(2.2f, 0.84f, 1.4f), walnut);
                    CreateLocalBox("OpenBookProp", root, new Vector3(halfW * 0.52f, 0.90f, halfD - 0.55f), new Vector3(0.72f, 0.10f, 0.52f), new Color(0.96f, 0.94f, 0.86f));
                    break;
                }

                case StoreArchetype.RecordShop:
                {
                    // Vinyl listening-bin crate tables + retro poster wall panels
                    Color binWood = new Color(0.56f, 0.38f, 0.22f);
                    Color[] albumCols = { new Color(0.96f, 0.32f, 0.22f), new Color(0.24f, 0.86f, 0.96f), new Color(1.00f, 0.76f, 0.16f), new Color(0.78f, 0.36f, 1.00f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * (halfW - 0.15f);
                        CreateLocalBox("VinylBinTable", root, new Vector3(x, 0.55f, 0f), new Vector3(1.25f, 1.10f, halfD * 1.25f), binWood);
                        for (int s = -2; s <= 2; s++)
                        {
                            CreateLocalBox("AlbumSleeve", root, new Vector3(x, 1.24f, s * 1.15f), new Vector3(0.92f, 0.42f, 0.14f), albumCols[(s + 4) % albumCols.Length]);
                        }
                        // Retro poster wall panels above bins
                        CreateLocalBox("MusicPosterA", root, new Vector3(side * (halfW + 0.42f), 2.85f, -1.8f), new Vector3(0.10f, 1.55f, 1.20f), albumCols[0], 0.45f);
                        CreateLocalBox("MusicPosterB", root, new Vector3(side * (halfW + 0.42f), 2.85f, 1.8f), new Vector3(0.10f, 1.55f, 1.20f), albumCols[1], 0.45f);
                    }
                    break;
                }

                case StoreArchetype.Sports:
                {
                    // Sports gear racks & basketball/equipment display islands
                    Color steel = new Color(0.24f, 0.28f, 0.34f);
                    Color ballOrange = new Color(0.96f, 0.46f, 0.12f);
                    Color turfGreen = new Color(0.20f, 0.72f, 0.34f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("SportsRackFrame", root, new Vector3(x, 1.35f, 0f), new Vector3(0.90f, 2.70f, halfD * 1.25f), steel);
                        for (int b = -1; b <= 1; b++)
                        {
                            CreateLocalBox("BasketballProp", root, new Vector3(x - side * 0.35f, 1.25f, b * 1.6f), new Vector3(0.55f, 0.55f, 0.55f), ballOrange);
                        }
                    }
                    CreateLocalBox("SportsDisplayIsland", root, new Vector3(-halfW * 0.52f, 0.35f, halfD - 0.5f), new Vector3(2.2f, 0.70f, 1.4f), turfGreen);
                    break;
                }

                case StoreArchetype.Hardware:
                {
                    // Tall industrial orange warehouse steel racking with boxed tools!
                    Color indOrange = new Color(0.98f, 0.44f, 0.08f);
                    Color boxTan = new Color(0.76f, 0.62f, 0.42f);
                    Color steelGray = new Color(0.32f, 0.36f, 0.42f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("RackPostA", root, new Vector3(x, 2.1f, -halfD * 0.62f), new Vector3(0.95f, 4.2f, 0.24f), indOrange);
                        CreateLocalBox("RackPostB", root, new Vector3(x, 2.1f, halfD * 0.62f), new Vector3(0.95f, 4.2f, 0.24f), indOrange);
                        CreateLocalBox("RackShelf1", root, new Vector3(x, 1.25f, 0f), new Vector3(1.05f, 0.16f, halfD * 1.35f), indOrange);
                        CreateLocalBox("RackShelf2", root, new Vector3(x, 2.65f, 0f), new Vector3(1.05f, 0.16f, halfD * 1.35f), indOrange);
                        CreateLocalBox("ToolCrateA", root, new Vector3(x, 1.72f, -1.4f), new Vector3(0.86f, 0.76f, 1.4f), boxTan);
                        CreateLocalBox("ToolCrateB", root, new Vector3(x, 1.72f, 1.4f), new Vector3(0.86f, 0.76f, 1.4f), steelGray);
                        CreateLocalBox("ToolCrateC", root, new Vector3(x, 3.12f, 0f), new Vector3(0.86f, 0.76f, 2.2f), boxTan);
                    }
                    break;
                }

                case StoreArchetype.Pharmacy:
                {
                    // Crisp white medicine aisles + pharmacy counter with glowing green cross sign!
                    Color clinWhite = new Color(0.96f, 0.98f, 0.99f);
                    Color mintTrim = new Color(0.22f, 0.88f, 0.68f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("MedGondola", root, new Vector3(x, 1.15f, -0.3f), new Vector3(0.90f, 2.30f, halfD * 1.15f), clinWhite);
                        CreateLocalBox("MedTrimBand", root, new Vector3(x - side * 0.46f, 2.18f, -0.3f), new Vector3(0.08f, 0.20f, halfD * 1.15f), mintTrim, 0.65f);
                    }
                    // Glowing clinical cross on back wall
                    CreateLocalBox("PharmCrossH", root, new Vector3(0f, 3.6f, halfD + 0.55f), new Vector3(1.6f, 0.42f, 0.16f), mintTrim, 1.15f);
                    CreateLocalBox("PharmCrossV", root, new Vector3(0f, 3.6f, halfD + 0.55f), new Vector3(0.42f, 1.6f, 0.16f), mintTrim, 1.15f);
                    break;
                }

                case StoreArchetype.GatedGunArmory:
                {
                    // Tactical dark slate & amber display counters + wall-mounted weapon racks!
                    Color slateDark = new Color(0.18f, 0.20f, 0.24f);
                    Color gunmetal = new Color(0.30f, 0.34f, 0.40f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("ArmoryCounter", root, new Vector3(x, 0.58f, -0.8f), new Vector3(1.05f, 1.16f, halfD * 1.0f), slateDark);
                        CreateLocalBox("ArmoryCounterAmber", root, new Vector3(x - side * 0.54f, 1.04f, -0.8f), new Vector3(0.08f, 0.14f, halfD * 1.0f), HazardAmberColor, 0.90f);
                        CreateLocalBox("WeaponPegboard", root, new Vector3(side * (halfW + 0.42f), 2.55f, -0.8f), new Vector3(0.12f, 1.65f, halfD * 1.0f), gunmetal);
                    }
                    break;
                }
            }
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
            float smoothness = 0.92f,
            float tileScale = 0.55f,
            float ceilingStripIntensity = 0.82f,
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
                if (mat.HasProperty("_GroutWidth")) mat.SetFloat("_GroutWidth", 0.044f);
                if (mat.HasProperty("_BevelWidth")) mat.SetFloat("_BevelWidth", 0.12f);
                if (mat.HasProperty("_BevelStrength")) mat.SetFloat("_BevelStrength", 0.36f);
                if (mat.HasProperty("_CeilingStripIntensity")) mat.SetFloat("_CeilingStripIntensity", ceilingStripIntensity);
                if (mat.HasProperty("_StripSpacing")) mat.SetFloat("_StripSpacing", 11.5f);
                if (mat.HasProperty("_AtriumHalfSize")) mat.SetFloat("_AtriumHalfSize", WellHalf);
                if (groutColor.HasValue && mat.HasProperty("_GroutColor")) mat.SetColor("_GroutColor", groutColor.Value);
            }
            else
            {
                // Fallback to glossy URP Lit floor parameters
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.06f);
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

        /// <summary>
        /// Player & Segway wall resolution enforcing ALL mall walls PLUS permanent one-way exterior
        /// door threshold blockers so the player can NEVER exit the mall even when all 4 doors are wide open!
        /// </summary>
        public Vector2 ResolvePlayerWallsXZ(float x, float z, float radius, float currentY = 0f)
        {
            Vector2 pos = ResolveWallsXZ(x, z, radius, currentY, false, false, out _, out _);
            x = pos.x;
            z = pos.y;

            // 1. Resolve against permanent PlayerOnlyWalls at every exterior glass entrance threshold
            for (int i = 0; i < PlayerOnlyWalls.Count; i++)
            {
                var w = PlayerOnlyWalls[i];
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

            // 2. Explicit mathematical one-way clamp at every exterior glass entrance door (bulletproof!)
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);
                float relX = x - door.DoorCenter.x;
                float relZ = z - door.DoorCenter.z;
                float lat = Mathf.Abs(relX * tangent.x + relZ * tangent.z);
                if (lat <= door.DoorWidth * 0.5f + 3.0f)
                {
                    float outProj = relX * outward.x + relZ * outward.z;
                    float maxAllowedOut = -0.85f - radius;
                    if (outProj > maxAllowedOut)
                    {
                        float pushBack = outProj - maxAllowedOut;
                        x -= outward.x * pushBack;
                        z -= outward.z * pushBack;
                    }
                }
            }

            // 3. Final indoor corridor ceiling clamp so player/Segway can never leave the mall footprint
            float maxIndoor = CorridorLength - 0.85f - radius;
            x = Mathf.Clamp(x, -maxIndoor, maxIndoor);
            z = Mathf.Clamp(z, -maxIndoor, maxIndoor);

            return new Vector2(x, z);
        }

        public ExteriorDoorDebugInfo[] BuildExteriorDoorDebugInfo()
        {
            if (GlassDoors == null || GlassDoors.Count == 0)
                return System.Array.Empty<ExteriorDoorDebugInfo>();

            var result = new ExteriorDoorDebugInfo[GlassDoors.Count];
            for (int i = 0; i < GlassDoors.Count; i++)
            {
                var d = GlassDoors[i];
                result[i] = new ExteriorDoorDebugInfo
                {
                    Index = i,
                    DoorName = d.DoorName,
                    DoorCenter = d.DoorCenter,
                    InwardNormal = d.InwardNormal,
                    DoorWidth = d.DoorWidth,
                    IsOpen = d.IsOpen,
                    PlayerThresholdLimit = d.PlayerThresholdLimit,
                    PlayerBlockedFromExit = true
                };
            }
            return result;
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

            float clamped = HalfExtent - 1.5f - radius;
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
            // Low Hoppable Mall Planters/Benches (MinY = 0f, MaxY = 0.78f) spaced along all 4 long 176u corridors
            // Clear of doorways (+/-12), side Anchor archways, mezzanine (<=31), and full-width exterior doors (176)!
            float[] stops = { 56f, 106f, 148f };
            for (int i = 0; i < stops.Length; i++)
            {
                float d = stops[i];
                if (d > CorridorLength - 18f) continue;
                BuildPlanterBench(new Vector3(0f, 0f, d), alongZ: true);
                BuildPlanterBench(new Vector3(0f, 0f, -d), alongZ: true);
                BuildPlanterBench(new Vector3(d, 0f, 0f), alongZ: false);
                BuildPlanterBench(new Vector3(-d, 0f, 0f), alongZ: false);
            }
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

