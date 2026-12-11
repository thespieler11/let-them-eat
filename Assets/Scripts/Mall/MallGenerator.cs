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
        public bool IsCutawayWall;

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
        Kiosk,
        Restroom
    }

    public struct StoreRoomInfo
    {
        public string StoreId;
        public string StoreName;
        public StoreArchetype Archetype;
        public StoreShapeType Shape;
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

    public struct BathroomZone
    {
        public string BathroomId;
        public string ZoneName;
        public Rect BoundsXZ;
        public Vector3 EntrancePos;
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
    /// Tracks structural walls, front mullions, awnings, and overhead marquee/signs of a store or bathroom
    /// so the dynamic camera cuts away occluding store geometry without hiding floors, shelves, counters,
    /// cash registers, shutters, chests, or zombies (spec 017).
    /// </summary>
    public class StoreOccluderPiece
    {
        public string StoreId;
        public string Label;
        public Bounds WorldBounds;
        public Rect StoreBoundsXZ;
        public bool IsFacadeOrSign;
        public bool IsSmallStore;
        public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>();
        public bool CurrentlyOccluding;
        public float KeepHiddenTimer;
    }

    /// <summary>
    /// Procedurally generates a Dead Rising 1 (Willamette Parkview) inspired 2-STORY Mega-Mall (HalfExtent = 196)
    /// across 3 flexible procedural mall archetypes (LongSpine, HMall, AsymCross) with:
    /// - Floor 1: Chunky beveled glossy white ceramic tile Grand Court Atrium (36x36 open well) + flexible concourses
    ///   plus branching dead-end Mall Bathrooms (Restrooms) and vending nooks!
    /// - 4 ALWAYS-PRESENT full-width (24u) commercial glass entrance banks at all 4 outer concourse ends with visible
    ///   sunlit DAYTIME exterior parking lots and a STRICT ONE-WAY player/Segway threshold blocker.
    /// - Floor 2 (Y = 8.8): Wrap-around 13u-wide upper mezzanine balcony walkways overlooking the Grand Court,
    ///   connected by 4 outer-edge brushed-steel escalators.
    /// - 2 Massive SEARS-style Anchor Department Stores branching off corridor sides with crimson Risk Shrines.
    /// - 4 Dynamic Store Shapes (LShape, RecessedEntry, WideFlagship, DeepAisle) with walkable free-standing
    ///   gondola shelves, checkout counters + chunky retro cash registers, store-themed islands, and StoreOccluders cutaway.
    /// - 2 Dedicated No-Loot Food Court Healing Zones (1F dining alcove + 2F balcony terrace) with finite food.
    /// </summary>
    public class MallGenerator : MonoBehaviour
    {
        public const float SecondFloorY = 8.8f;
        public const float DefaultShutterMaxHp = 360f;

        public int Seed { get; private set; }
        public MallLayoutType LayoutType { get; private set; } = MallLayoutType.LongSpine;
        public StoreShapeCounts ShapeCounts { get; private set; }
        public int BathroomCount => Bathrooms.Count;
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
        public readonly List<BathroomZone> Bathrooms = new List<BathroomZone>();
        public readonly List<StoreShutterInfo> Shutters = new List<StoreShutterInfo>();
        public readonly List<GlassDoorInfo> GlassDoors = new List<GlassDoorInfo>();
        public readonly List<FoodCourtZone> FoodCourts = new List<FoodCourtZone>();
        public readonly List<Vector3> ZombieSpawnPoints = new List<Vector3>();
        public readonly List<SegwaySpawnPoint> SegwaySpawnPoints = new List<SegwaySpawnPoint>();
        public readonly List<OccluderGroup> EscalatorOccluders = new List<OccluderGroup>();
        public readonly List<OccluderGroup> UpperFloorOccluders = new List<OccluderGroup>();
        public readonly List<StoreOccluderPiece> StoreOccluders = new List<StoreOccluderPiece>();
        public readonly List<Rect> InteriorZones = new List<Rect>();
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
        private StoreShapeCounts _shapeCounts;
        private readonly HashSet<string> _occludedStoreIdSet = new HashSet<string>();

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

        private enum SlotKind
        {
            InlineStore,
            Bathroom,
            VendingNook
        }

        private struct InlineStoreSlot
        {
            public float MinX, MaxX, MinZ, MaxZ;
            public int DoorSide;
            public int WingId;
            public bool AllowDeepExtension;
            public SlotKind Kind;
        }

        private struct StoreFrame
        {
            public float OriginX, OriginZ;
            public float InX, InZ;
            public float RightX, RightZ;
            public float SpanU;
            public float SpanV;
            public int DoorSide;

            public static StoreFrame FromSlot(float minX, float maxX, float minZ, float maxZ, int doorSide)
            {
                float midX = (minX + maxX) * 0.5f;
                float midZ = (minZ + maxZ) * 0.5f;
                switch (doorSide)
                {
                    case 0: // Front at minX, inward +X, Right = Cross(Up, +X) = -Z
                        return new StoreFrame
                        {
                            OriginX = minX, OriginZ = midZ,
                            InX = 1f, InZ = 0f,
                            RightX = 0f, RightZ = -1f,
                            SpanU = maxZ - minZ, SpanV = maxX - minX,
                            DoorSide = 0
                        };
                    case 1: // Front at maxX, inward -X, Right = Cross(Up, -X) = +Z
                        return new StoreFrame
                        {
                            OriginX = maxX, OriginZ = midZ,
                            InX = -1f, InZ = 0f,
                            RightX = 0f, RightZ = 1f,
                            SpanU = maxZ - minZ, SpanV = maxX - minX,
                            DoorSide = 1
                        };
                    case 2: // Front at minZ, inward +Z, Right = Cross(Up, +Z) = +X
                        return new StoreFrame
                        {
                            OriginX = midX, OriginZ = minZ,
                            InX = 0f, InZ = 1f,
                            RightX = 1f, RightZ = 0f,
                            SpanU = maxX - minX, SpanV = maxZ - minZ,
                            DoorSide = 2
                        };
                    default: // Front at maxZ, inward -Z, Right = Cross(Up, -Z) = -X
                        return new StoreFrame
                        {
                            OriginX = midX, OriginZ = maxZ,
                            InX = 0f, InZ = -1f,
                            RightX = -1f, RightZ = 0f,
                            SpanU = maxX - minX, SpanV = maxZ - minZ,
                            DoorSide = 3
                        };
                }
            }

            public Vector3 ToWorld(float u, float y, float v)
            {
                return new Vector3(
                    OriginX + RightX * u + InX * v,
                    y,
                    OriginZ + RightZ * u + InZ * v);
            }

            public void ToWorldRect(float u0, float u1, float v0, float v1,
                out float wxMin, out float wxMax, out float wzMin, out float wzMax)
            {
                Vector3 a = ToWorld(u0, 0f, v0);
                Vector3 b = ToWorld(u1, 0f, v1);
                wxMin = Mathf.Min(a.x, b.x);
                wxMax = Mathf.Max(a.x, b.x);
                wzMin = Mathf.Min(a.z, b.z);
                wzMax = Mathf.Max(a.z, b.z);
            }
        }

        public void Generate(int seed, MallScaleConfig scaleConfig = null, MallLayoutType? layoutOverride = null)
        {
            Seed = seed;
            if (_mallRoot != null) Destroy(_mallRoot);
            _mallRoot = new GameObject($"Procedural2StoryMall_Seed_{seed}");
            _mallRoot.transform.SetParent(transform, false);

            Walls.Clear();
            PlayerOnlyWalls.Clear();
            Ramps.Clear();
            Stores.Clear();
            Bathrooms.Clear();
            Shutters.Clear();
            GlassDoors.Clear();
            FoodCourts.Clear();
            ZombieSpawnPoints.Clear();
            SegwaySpawnPoints.Clear();
            EscalatorOccluders.Clear();
            UpperFloorOccluders.Clear();
            StoreOccluders.Clear();
            InteriorZones.Clear();
            _shapeCounts = default;
            ShapeCounts = default;
            _occludedStoreIdSet.Clear();
            LastHitShutter = null;
            LastHitShutterTimer = 0f;
            _fountainWaterTransform = null;
            _fountainJetTransform = null;

            _litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _floorShader = Shader.Find("LetThemEat/RealisticMallFloorURP");
            var rng = new System.Random(seed);

            LayoutType = layoutOverride.HasValue ? layoutOverride.Value : (MallLayoutType)rng.Next(0, 3);

            ScaleConfig = scaleConfig ?? GameDatabase.EnsureLoaded().MallScale ?? new MallScaleConfig();
            HalfExtent = ScaleConfig.halfExtent;
            CorridorLength = ScaleConfig.corridorLength > 40f ? ScaleConfig.corridorLength : Mathf.Max(140f, HalfExtent - 20f);
            Floor2Y = ScaleConfig.floor2Y;
            WellHalf = ScaleConfig.wellHalf;
            MezOuter = ScaleConfig.mezOuter;
            WingHalfW = ScaleConfig.wingHalfW;
            float atr = MezOuter;
            float doorSpan = WingHalfW * 2f; // Full corridor width = 24.0u!

            // 1. Floor 1 Ground Slab (Chunky beveled glossy white ceramic tiles across the sprawling footprint)
            CreateFloorBox("MallGroundFloor",
                new Vector3(0f, -0.5f, 0f),
                new Vector3(HalfExtent * 2f + 16f, 1f, HalfExtent * 2f + 16f),
                MallTerrazzoColor, BrightWhiteLightColor, smoothness: 0.93f, tileScale: 0.52f, ceilingStripIntensity: 0.84f,
                groutColor: new Color(0.34f, 0.36f, 0.40f));

            // Grand Court Atrium Center Tile (Warm bright ivory-white ceramic inlay + glossy centerpiece pad)
            InteriorZones.Add(new Rect(-MezOuter, -MezOuter, MezOuter * 2f, MezOuter * 2f));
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

            // Grand Court 2F mezzanine inner soffit bright-white cove light bars (tracked in UpperFloorOccluders)
            BuildAtriumCoveLights();

            // Upper floor chests perched on the 2nd-story balconies!
            float mezMid = (WellHalf + MezOuter) * 0.5f;
            Stores.Add(new StoreRoomInfo
            {
                StoreId = "kiosk_2f_north",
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
                StoreId = "kiosk_2f_south",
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

            // Dedicated Floor 2 Upper Balcony Terrace Food Court (NO LOOT — finite healing food pickups only!)
            BuildFloor2BalconyFoodCourt(rng);

            // 3. FLEXIBLE PROCEDURAL MALL ARCHETYPE (LongSpine / HMall / AsymCross)
            var inlineSlots = new List<InlineStoreSlot>();
            if (LayoutType == MallLayoutType.HMall)
            {
                BuildHMallLayout(atr, WingHalfW, doorSpan, rng, inlineSlots);
            }
            else if (LayoutType == MallLayoutType.LongSpine)
            {
                // 1 loooong promenade corridor (~176u) + 3 visibly shorter wings (90-116u)
                bool spineNS = rng.Next(0, 2) == 0;
                float northLen, southLen, eastLen, westLen;
                if (spineNS)
                {
                    northLen = CorridorLength; // 176u long spine
                    southLen = 110f + rng.Next(0, 8);
                    eastLen  = 92f + rng.Next(0, 14);
                    westLen  = 90f + rng.Next(0, 14);
                }
                else
                {
                    eastLen  = CorridorLength; // 176u long spine
                    westLen  = 110f + rng.Next(0, 8);
                    northLen = 92f + rng.Next(0, 14);
                    southLen = 90f + rng.Next(0, 14);
                }
                BuildCrossFamilyLayout(atr, WingHalfW, doorSpan, northLen, southLen, eastLen, westLen, rng, inlineSlots);
            }
            else // MallLayoutType.AsymCross
            {
                // 4 visibly varied corridor lengths (96u..174u) shuffled by seed
                float[] varied = { 96f, 122f, 148f, 174f };
                for (int i = varied.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(0, i + 1);
                    float tmp = varied[i];
                    varied[i] = varied[j];
                    varied[j] = tmp;
                }
                BuildCrossFamilyLayout(atr, WingHalfW, doorSpan, varied[0], varied[1], varied[2], varied[3], rng, inlineSlots);
            }

            // 4. Allocate 1F NO-LOOT Food Court, Branching Dead-End Mall Bathrooms, Vending Nooks, Gated Armory & Dynamic Inline Stores
            PopulateSlotsWithRooms(inlineSlots, rng);

            // 2F mezzanine zombie spawn points (valid across all 3 layouts!)
            ZombieSpawnPoints.Add(new Vector3(mezMid, Floor2Y, mezMid));
            ZombieSpawnPoints.Add(new Vector3(-mezMid, Floor2Y, -mezMid));

            // 2F & Grand Court Segway spawn points (valid across all 3 layouts!)
            PopulateCommonSegwaySpawnPoints(mezMid);

            ShapeCounts = _shapeCounts;
        }

        private void BuildCrossFamilyLayout(
            float atr,
            float wingHalfW,
            float doorSpan,
            float northLen,
            float southLen,
            float eastLen,
            float westLen,
            System.Random rng,
            List<InlineStoreSlot> inlineSlots)
        {
            // Register walkable corridor interiors
            InteriorZones.Add(new Rect(-wingHalfW, atr, wingHalfW * 2f, northLen - atr));
            InteriorZones.Add(new Rect(-wingHalfW, -southLen, wingHalfW * 2f, southLen - atr));
            InteriorZones.Add(new Rect(atr, -wingHalfW, eastLen - atr, wingHalfW * 2f));
            InteriorZones.Add(new Rect(-westLen, -wingHalfW, westLen - atr, wingHalfW * 2f));

            // Glossy white ceramic corridor centerpiece runners
            Color nsRunnerCol = new Color(0.96f, 0.955f, 0.945f);
            Color ewRunnerCol = new Color(0.945f, 0.96f, 0.975f);
            CreateFloorBox("RunnerN", new Vector3(0f, 0.02f, (atr + northLen) * 0.5f), new Vector3(9.2f, 0.04f, northLen - atr), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerS", new Vector3(0f, 0.02f, -(atr + southLen) * 0.5f), new Vector3(9.2f, 0.04f, southLen - atr), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerE", new Vector3((atr + eastLen) * 0.5f, 0.02f, 0f), new Vector3(eastLen - atr, 0.04f, 9.2f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerW", new Vector3(-(atr + westLen) * 0.5f, 0.02f, 0f), new Vector3(westLen - atr, 0.04f, 9.2f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));

            // Hoppable Mall Planters/Benches spaced cleanly down all 4 corridors according to each wing's length
            BuildCrossPlanters(northLen, southLen, eastLen, westLen);

            // Ceiling fixtures along all 4 corridors
            float trimY = Floor2Y - 0.82f;
            BuildConcourseWingLightsZ(0f, atr + 3.5f, northLen - 1.5f, wingHalfW, trimY, 0.30f, 0.18f);
            BuildConcourseWingLightsZ(0f, -(southLen - 1.5f), -(atr + 3.5f), wingHalfW, trimY, 0.30f, 0.18f);
            BuildConcourseWingLightsX(0f, atr + 3.5f, eastLen - 1.5f, wingHalfW, trimY, 0.30f, 0.18f);
            BuildConcourseWingLightsX(0f, -(westLen - 1.5f), -(atr + 3.5f), wingHalfW, trimY, 0.30f, 0.18f);

            // Pick the 2 longest wings for the 2 side-branched SEARS-style Anchor Department Stores!
            // Wing indices: 0 = North (+Z), 1 = South (-Z), 2 = East (+X), 3 = West (-X)
            float[] wingLens = { northLen, southLen, eastLen, westLen };
            int[] order = { 0, 1, 2, 3 };
            System.Array.Sort(order, (a, b) => wingLens[b].CompareTo(wingLens[a]));
            int anchorWingA = order[0];
            int anchorWingB = order[1];

            // Anchor skip intervals per wing/side (default empty: min > max)
            float skipNE0 = 9999f, skipNE1 = -9999f;
            float skipSW0 = 9999f, skipSW1 = -9999f;
            float skipEN0 = 9999f, skipEN1 = -9999f;
            float skipWS0 = 9999f, skipWS1 = -9999f;

            void PlaceAnchorOnWing(int wingIdx, int anchorSlotNum)
            {
                float wLen = wingLens[wingIdx];
                float anchorSpan = Mathf.Min(42f, Mathf.Max(32f, (wLen - atr - 24f) * 0.65f));
                float centerDist = Mathf.Clamp(atr + 16f + anchorSpan * 0.5f, atr + 14f + anchorSpan * 0.5f, wLen - 18f - anchorSpan * 0.5f);
                float aMin = centerDist - anchorSpan * 0.5f;
                float aMax = centerDist + anchorSpan * 0.5f;
                string anchorName = anchorSlotNum == 0 ? AnchorStoreNames[rng.Next(0, 2)] : AnchorStoreNames[2 + rng.Next(0, 2)];
                Color anchorCol = anchorSlotNum == 0 ? new Color(0.20f, 0.58f, 0.98f) : new Color(0.96f, 0.28f, 0.36f);
                StoreLightStyle anchorLight = anchorSlotNum == 0 ? StoreLightStyle.BrightWhite : StoreLightStyle.WarmWhite;

                if (wingIdx == 0) // North wing, East side (+X)
                {
                    skipNE0 = aMin; skipNE1 = aMax;
                    BuildSideAnchorDepartmentStore(wingHalfW, wingHalfW + 40f, aMin, aMax, doorSide: 0, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}");
                    TryAddSegwaySpawnPoint(new Vector3(7.2f, 0f, centerDist), -90f, $"{anchorName} Entrance");
                }
                else if (wingIdx == 1) // South wing, West side (-X)
                {
                    skipSW0 = -aMax; skipSW1 = -aMin;
                    BuildSideAnchorDepartmentStore(-(wingHalfW + 40f), -wingHalfW, -aMax, -aMin, doorSide: 1, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}");
                    TryAddSegwaySpawnPoint(new Vector3(-7.2f, 0f, -centerDist), 90f, $"{anchorName} Entrance");
                }
                else if (wingIdx == 2) // East wing, North side (+Z)
                {
                    skipEN0 = aMin; skipEN1 = aMax;
                    BuildSideAnchorDepartmentStore(aMin, aMax, wingHalfW, wingHalfW + 40f, doorSide: 2, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}");
                    TryAddSegwaySpawnPoint(new Vector3(centerDist, 0f, 7.2f), 180f, $"{anchorName} Entrance");
                }
                else // West wing, South side (-Z)
                {
                    skipWS0 = -aMax; skipWS1 = -aMin;
                    BuildSideAnchorDepartmentStore(-aMax, -aMin, -(wingHalfW + 40f), -wingHalfW, doorSide: 3, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}");
                    TryAddSegwaySpawnPoint(new Vector3(-centerDist, 0f, -7.2f), 0f, $"{anchorName} Entrance");
                }
            }

            PlaceAnchorOnWing(anchorWingA, 0);
            PlaceAnchorOnWing(anchorWingB, 1);

            // Collect inline store slots along all 4 wings (respecting anchor cutouts & junction corner safety!)
            CollectFlankSlotsZ(atr + 4f, northLen - 2f, wingHalfW, +1, 0, skipNE0, skipNE1, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);
            CollectFlankSlotsZ(atr + 4f, northLen - 2f, -wingHalfW, -1, 0, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);

            CollectFlankSlotsZ(-(southLen - 2f), -(atr + 4f), wingHalfW, +1, 1, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);
            CollectFlankSlotsZ(-(southLen - 2f), -(atr + 4f), -wingHalfW, -1, 1, skipSW0, skipSW1, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);

            CollectFlankSlotsX(atr + 4f, eastLen - 2f, wingHalfW, +1, 2, skipEN0, skipEN1, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);
            CollectFlankSlotsX(atr + 4f, eastLen - 2f, -wingHalfW, -1, 2, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);

            CollectFlankSlotsX(-(westLen - 2f), -(atr + 4f), wingHalfW, +1, 3, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);
            CollectFlankSlotsX(-(westLen - 2f), -(atr + 4f), -wingHalfW, -1, 3, skipWS0, skipWS1, rng, inlineSlots, cornerSafeAbsMin: atr + 18f);

            // Seal Grand Court transitions & remaining corridor flanks
            const float sealT = 1.0f;
            const float sealH = 8.4f;
            Color wallCol = MallPlasterWallColor;
            AddWallBox(wingHalfW, atr + 1.0f, atr - 1.0f, atr + 4.2f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 1.0f, -wingHalfW, atr - 1.0f, atr + 4.2f, 0f, sealH, wallCol, false);
            AddWallBox(wingHalfW, atr + 1.0f, -atr - 4.2f, -atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 1.0f, -wingHalfW, -atr - 4.2f, -atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(atr - 1.0f, atr + 4.2f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(atr - 1.0f, atr + 4.2f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr + 1.0f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr + 1.0f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);

            SealCorridorSideZ(atr, northLen, wingHalfW, +1, inlineSlots, skipNE0, skipNE1, sealT, sealH, wallCol);
            SealCorridorSideZ(atr, northLen, -wingHalfW, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-southLen, -atr, wingHalfW, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-southLen, -atr, -wingHalfW, -1, inlineSlots, skipSW0, skipSW1, sealT, sealH, wallCol);

            SealCorridorSideX(atr, eastLen, wingHalfW, +1, inlineSlots, skipEN0, skipEN1, sealT, sealH, wallCol);
            SealCorridorSideX(atr, eastLen, -wingHalfW, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(-westLen, -atr, wingHalfW, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(-westLen, -atr, -wingHalfW, -1, inlineSlots, skipWS0, skipWS1, sealT, sealH, wallCol);

            // ALL 4 CORRIDOR DEAD-ENDS ALWAYS GET A FULL-WIDTH (24u) COMMERCIAL GLASS ENTRANCE BANK + DAYTIME EXTERIOR!
            BuildFullWidthCorridorEntrance("NORTH PLAZA ENTRANCE", new Vector3(0f, 0f, northLen), Vector3.back, doorSpan, rng);
            BuildFullWidthCorridorEntrance("SOUTH PLAZA ENTRANCE", new Vector3(0f, 0f, -southLen), Vector3.forward, doorSpan, rng);
            BuildFullWidthCorridorEntrance("EAST PLAZA ENTRANCE",  new Vector3(eastLen, 0f, 0f), Vector3.left, doorSpan, rng);
            BuildFullWidthCorridorEntrance("WEST PLAZA ENTRANCE",  new Vector3(-westLen, 0f, 0f), Vector3.right, doorSpan, rng);

            // Pinned secret "EMPLOYEES ONLY" maintenance door tucked on the solid West corridor flank
            BackroomsDoorPosition = new Vector3(-westLen + 3.2f, 0f, -wingHalfW + 0.15f);
            CreateBox("PinnedBackroomsDoor", new Vector3(-westLen + 3.2f, 1.9f, -wingHalfW + 0.15f), new Vector3(2.6f, 3.8f, 0.45f), new Color(0.92f, 0.78f, 0.24f), 0.35f);

            // Zone-distributed zombie spawn points across all 4 corridors
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, northLen - 8f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -(southLen - 8f)));
            ZombieSpawnPoints.Add(new Vector3(eastLen - 8f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-(westLen - 8f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, Mathf.Lerp(atr + 10f, northLen - 12f, 0.55f)));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -Mathf.Lerp(atr + 10f, southLen - 12f, 0.55f)));
            ZombieSpawnPoints.Add(new Vector3(Mathf.Lerp(atr + 10f, eastLen - 12f, 0.55f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-Mathf.Lerp(atr + 10f, westLen - 12f, 0.55f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, 54f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -54f));
            ZombieSpawnPoints.Add(new Vector3(54f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-54f, 0f, 0f));

            // Segway stations along all 4 corridors
            TryAddSegwaySpawnPoint(new Vector3(-6.8f, 0f, Mathf.Min(48f, northLen * 0.45f)), 160f, "North Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(6.8f, 0f, -Mathf.Min(48f, southLen * 0.45f)), -20f, "South Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(Mathf.Min(56f, eastLen * 0.48f), 0f, 6.4f), -110f, "East Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(-Mathf.Min(56f, westLen * 0.48f), 0f, -6.4f), 70f, "West Wing Mid Security");

            TryAddSegwaySpawnPoint(new Vector3(-7.0f, 0f, northLen - 12f), 175f, "North Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(7.0f, 0f, -(southLen - 12f)), 5f, "South Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(eastLen - 12f, 0f, 6.8f), -95f, "East Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-(westLen - 12f), 0f, 6.8f), 95f, "West Plaza Entrance Security");
        }

        private void BuildHMallLayout(
            float atr,
            float wingHalfW,
            float doorSpan,
            System.Random rng,
            List<InlineStoreSlot> inlineSlots)
        {
            // H-SHAPE MEGA-MALL:
            // Two long parallel N-S concourses at westLegX = -84 and eastLegX = +84 (each 24u wide),
            // joined by the central East-West Grand Court crossbar bridge (z in [-12, +12])!
            // All 4 full-width 24u daytime exterior doors sit at the 4 outer ends of the H-legs!
            const float legX = 84f;
            float westInnerX = -legX + wingHalfW; // -72
            float westOuterX = -legX - wingHalfW; // -96
            float eastInnerX = legX - wingHalfW;  // +72
            float eastOuterX = legX + wingHalfW;  // +96

            float wNorthLen = 136f + rng.Next(0, 13);
            float wSouthLen = 136f + rng.Next(0, 13);
            float eNorthLen = 136f + rng.Next(0, 13);
            float eSouthLen = 136f + rng.Next(0, 13);

            // Walkable interiors: East-West crossbar + West N-S concourse + East N-S concourse
            InteriorZones.Add(new Rect(-legX - wingHalfW, -wingHalfW, (legX + wingHalfW) * 2f, wingHalfW * 2f));
            InteriorZones.Add(new Rect(westOuterX, -wSouthLen, wingHalfW * 2f, wNorthLen + wSouthLen));
            InteriorZones.Add(new Rect(eastInnerX, -eSouthLen, wingHalfW * 2f, eNorthLen + eSouthLen));

            // Glossy ceramic runners along the East-West crossbar & both N-S concourses
            Color nsRunnerCol = new Color(0.96f, 0.955f, 0.945f);
            Color ewRunnerCol = new Color(0.945f, 0.96f, 0.975f);
            CreateFloorBox("RunnerCrossbarE", new Vector3((atr + eastInnerX) * 0.5f, 0.02f, 0f), new Vector3(eastInnerX - atr, 0.04f, 9.2f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerCrossbarW", new Vector3(-(atr + eastInnerX) * 0.5f, 0.02f, 0f), new Vector3(eastInnerX - atr, 0.04f, 9.2f), ewRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerEastConcourse", new Vector3(legX, 0.02f, (eNorthLen - eSouthLen) * 0.5f), new Vector3(9.2f, 0.04f, eNorthLen + eSouthLen), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));
            CreateFloorBox("RunnerWestConcourse", new Vector3(-legX, 0.02f, (wNorthLen - wSouthLen) * 0.5f), new Vector3(9.2f, 0.04f, wNorthLen + wSouthLen), nsRunnerCol, BrightWhiteLightColor, smoothness: 0.94f, tileScale: 0.60f, ceilingStripIntensity: 0.88f, groutColor: new Color(0.36f, 0.37f, 0.40f));

            // Planter benches along the crossbar & both parallel N-S concourses (clear of T-junctions & entrances!)
            BuildPlanterBench(new Vector3(52f, 0f, 0f), alongZ: false);
            BuildPlanterBench(new Vector3(-52f, 0f, 0f), alongZ: false);
            float[] legStops = { 48f, 96f };
            for (int i = 0; i < legStops.Length; i++)
            {
                float d = legStops[i];
                if (d < eNorthLen - 22f) BuildPlanterBench(new Vector3(legX, 0f, d), alongZ: true);
                if (d < eSouthLen - 22f) BuildPlanterBench(new Vector3(legX, 0f, -d), alongZ: true);
                if (d < wNorthLen - 22f) BuildPlanterBench(new Vector3(-legX, 0f, d), alongZ: true);
                if (d < wSouthLen - 22f) BuildPlanterBench(new Vector3(-legX, 0f, -d), alongZ: true);
            }

            // Ceiling lights along crossbar + East & West N-S concourses
            float trimY = Floor2Y - 0.82f;
            BuildConcourseWingLightsX(0f, atr + 3.0f, eastInnerX - 1.5f, wingHalfW, trimY, 0.30f, 0.18f);
            BuildConcourseWingLightsX(0f, -(eastInnerX - 1.5f), -(atr + 3.0f), wingHalfW, trimY, 0.30f, 0.18f);
            BuildConcourseWingLightsZ(legX, -(eSouthLen - 1.5f), eNorthLen - 1.5f, wingHalfW, trimY, 0.30f, 0.18f);
            BuildConcourseWingLightsZ(-legX, -(wSouthLen - 1.5f), wNorthLen - 1.5f, wingHalfW, trimY, 0.30f, 0.18f);

            // 2 Side-Branched SEARS-style Anchor Department Stores on the outer flanks of the East & West H-legs!
            float anchorE0 = 42f, anchorE1 = 86f;
            float anchorW0 = -86f, anchorW1 = -42f;
            string anchorName0 = AnchorStoreNames[rng.Next(0, 2)];
            string anchorName1 = AnchorStoreNames[2 + rng.Next(0, 2)];
            BuildSideAnchorDepartmentStore(
                eastOuterX, eastOuterX + 40f, anchorE0, anchorE1,
                doorSide: 0, anchorName0, new Color(0.20f, 0.58f, 0.98f), StoreLightStyle.BrightWhite, "anchor_0");
            BuildSideAnchorDepartmentStore(
                westOuterX - 40f, westOuterX, anchorW0, anchorW1,
                doorSide: 1, anchorName1, new Color(0.96f, 0.28f, 0.36f), StoreLightStyle.WarmWhite, "anchor_1");

            // Collect inline store slots cleanly across all H-Mall flanks with zero overlap:
            // Crossbar stores (compact depth <= 16u along x in [35..53] and [-53..-35])
            CollectFlankSlotsX(atr + 4f, eastInnerX - 19f, wingHalfW, +1, 2, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 16);
            CollectFlankSlotsX(atr + 4f, eastInnerX - 19f, -wingHalfW, -1, 2, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 16);
            CollectFlankSlotsX(-(eastInnerX - 19f), -(atr + 4f), wingHalfW, +1, 3, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 16);
            CollectFlankSlotsX(-(eastInnerX - 19f), -(atr + 4f), -wingHalfW, -1, 3, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 16);

            // East N-S concourse OUTER flank (x = eastOuterX, extending +X, full run splitting around East Anchor [42..86])
            CollectFlankSlotsZ(-(eSouthLen - 2f), eNorthLen - 2f, eastOuterX, +1, 0, anchorE0, anchorE1, rng, inlineSlots, cornerSafeAbsMin: 0f);
            // East N-S concourse INNER flank (x = eastInnerX, extending -X, stopping clear of crossbar |z| >= 30f!)
            CollectFlankSlotsZ(30f, eNorthLen - 2f, eastInnerX, -1, 0, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 40f, maxDepthOverride: 17);
            CollectFlankSlotsZ(-(eSouthLen - 2f), -30f, eastInnerX, -1, 0, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 40f, maxDepthOverride: 17);

            // West N-S concourse OUTER flank (x = westOuterX, extending -X, full run splitting around West Anchor [-86..-42])
            CollectFlankSlotsZ(-(wSouthLen - 2f), wNorthLen - 2f, westOuterX, -1, 1, anchorW0, anchorW1, rng, inlineSlots, cornerSafeAbsMin: 0f);
            // West N-S concourse INNER flank (x = westInnerX, extending +X, stopping clear of crossbar |z| >= 30f!)
            CollectFlankSlotsZ(30f, wNorthLen - 2f, westInnerX, +1, 1, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 40f, maxDepthOverride: 17);
            CollectFlankSlotsZ(-(wSouthLen - 2f), -30f, westInnerX, +1, 1, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 40f, maxDepthOverride: 17);

            // Seal Grand Court North & South solid perimeter walls (no N/S corridors off Grand Court in HMall!)
            const float sealT = 1.0f;
            const float sealH = 8.4f;
            Color wallCol = MallPlasterWallColor;
            AddWallBox(-atr - 1.0f, atr + 1.0f, atr, atr + 1.4f, 0f, sealH + 4.0f, wallCol, false);
            AddWallBox(-atr - 1.0f, atr + 1.0f, -atr - 1.4f, -atr, 0f, sealH + 4.0f, wallCol, false);
            // Grand Court East/West transitions into crossbar
            AddWallBox(atr - 1.0f, atr + 4.2f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(atr - 1.0f, atr + 4.2f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr + 1.0f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr + 1.0f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);

            // Seal crossbar flanks & both parallel N-S concourse flanks (leaving T-junctions z in [-wingHalfW, +wingHalfW] wide open!)
            SealCorridorSideX(atr, eastInnerX, wingHalfW, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(atr, eastInnerX, -wingHalfW, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(-eastInnerX, -atr, wingHalfW, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(-eastInnerX, -atr, -wingHalfW, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);

            SealCorridorSideZ(-eSouthLen, eNorthLen, eastOuterX, +1, inlineSlots, anchorE0, anchorE1, sealT, sealH, wallCol);
            SealCorridorSideZ(wingHalfW, eNorthLen, eastInnerX, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-eSouthLen, -wingHalfW, eastInnerX, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);

            SealCorridorSideZ(-wSouthLen, wNorthLen, westOuterX, -1, inlineSlots, anchorW0, anchorW1, sealT, sealH, wallCol);
            SealCorridorSideZ(wingHalfW, wNorthLen, westInnerX, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-wSouthLen, -wingHalfW, westInnerX, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);

            // ALL 4 OUTER H-LEG DEAD-ENDS GET FULL-WIDTH (24u) COMMERCIAL GLASS ENTRANCES + DAYTIME PARKING LOTS!
            BuildFullWidthCorridorEntrance("NORTH-EAST PLAZA ENTRANCE", new Vector3(legX, 0f, eNorthLen), Vector3.back, doorSpan, rng);
            BuildFullWidthCorridorEntrance("SOUTH-EAST PLAZA ENTRANCE", new Vector3(legX, 0f, -eSouthLen), Vector3.forward, doorSpan, rng);
            BuildFullWidthCorridorEntrance("NORTH-WEST PLAZA ENTRANCE", new Vector3(-legX, 0f, wNorthLen), Vector3.back, doorSpan, rng);
            BuildFullWidthCorridorEntrance("SOUTH-WEST PLAZA ENTRANCE", new Vector3(-legX, 0f, -wSouthLen), Vector3.forward, doorSpan, rng);

            // Secret Backrooms door tucked on the solid North Grand Court wall
            BackroomsDoorPosition = new Vector3(-16f, 0f, atr - 0.15f);
            CreateBox("PinnedBackroomsDoor", new Vector3(-16f, 1.9f, atr - 0.15f), new Vector3(2.6f, 3.8f, 0.45f), new Color(0.92f, 0.78f, 0.24f), 0.35f);

            // Zone-distributed zombie spawn points across H-Mall concourses & crossbar
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, eNorthLen - 8f));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, -(eSouthLen - 8f)));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, wNorthLen - 8f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, -(wSouthLen - 8f)));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, 68f));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, -68f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, 68f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, -68f));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(52f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-52f, 0f, 0f));

            // Segway spawn points along crossbar, H-legs, entrances & Anchor archways
            TryAddSegwaySpawnPoint(new Vector3(52f, 0f, 6.4f), -110f, "East Crossbar Security");
            TryAddSegwaySpawnPoint(new Vector3(-52f, 0f, -6.4f), 70f, "West Crossbar Security");
            TryAddSegwaySpawnPoint(new Vector3(legX - 6.8f, 0f, eNorthLen - 12f), 175f, "NE Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(legX + 6.8f, 0f, -(eSouthLen - 12f)), 5f, "SE Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-legX - 6.8f, 0f, wNorthLen - 12f), 175f, "NW Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-legX + 6.8f, 0f, -(wSouthLen - 12f)), 5f, "SW Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(legX + 7.2f, 0f, (anchorE0 + anchorE1) * 0.5f), -90f, $"{anchorName0} Entrance");
            TryAddSegwaySpawnPoint(new Vector3(-legX - 7.2f, 0f, (anchorW0 + anchorW1) * 0.5f), 90f, $"{anchorName1} Entrance");
        }

        private void PopulateSlotsWithRooms(List<InlineStoreSlot> inlineSlots, System.Random rng)
        {
            // 1. Pick a spacious Floor 1 inline slot closer to central mall for the dedicated warm-lit NO-LOOT Dining Court Alcove
            int foodCourtSlotIndex = -1;
            if (inlineSlots.Count > 0)
            {
                float bestScore = -99999f;
                for (int i = 0; i < inlineSlots.Count; i++)
                {
                    var s = inlineSlots[i];
                    float area = (s.MaxX - s.MinX) * (s.MaxZ - s.MinZ);
                    float cx = (s.MinX + s.MaxX) * 0.5f;
                    float cz = (s.MinZ + s.MaxZ) * 0.5f;
                    float dist = Mathf.Sqrt(cx * cx + cz * cz);
                    float score = area - dist * 1.15f;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        foodCourtSlotIndex = i;
                    }
                }
            }

            // 2. Pick 2-3 branching dead-end Mall Bathroom (Restroom) alcoves & 1-2 Vending Nooks spread across corridors!
            var bathroomIndices = new HashSet<int>();
            var vendingIndices = new HashSet<int>();
            var specialCandidates = new List<int>(inlineSlots.Count);
            for (int i = 0; i < inlineSlots.Count; i++)
            {
                if (i == foodCourtSlotIndex) continue;
                specialCandidates.Add(i);
            }
            for (int i = specialCandidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                int tmp = specialCandidates[i];
                specialCandidates[i] = specialCandidates[j];
                specialCandidates[j] = tmp;
            }

            int bathTarget = Mathf.Clamp(inlineSlots.Count / 10, 2, 3);
            var bathWings = new HashSet<int>();
            for (int i = 0; i < specialCandidates.Count && bathroomIndices.Count < bathTarget; i++)
            {
                int slotIdx = specialCandidates[i];
                if (bathWings.Add(inlineSlots[slotIdx].WingId))
                    bathroomIndices.Add(slotIdx);
            }
            for (int i = 0; i < specialCandidates.Count && bathroomIndices.Count < bathTarget; i++)
            {
                bathroomIndices.Add(specialCandidates[i]);
            }

            int vendingTarget = Mathf.Min(2, Mathf.Max(1, inlineSlots.Count / 16));
            for (int i = 0; i < specialCandidates.Count && vendingIndices.Count < vendingTarget; i++)
            {
                int slotIdx = specialCandidates[i];
                if (bathroomIndices.Contains(slotIdx)) continue;
                vendingIndices.Add(slotIdx);
            }

            // 3. Pick 3 Gated Gun/Armory stores spread across remaining wings
            var storeCandidates = new List<int>(inlineSlots.Count);
            for (int i = 0; i < inlineSlots.Count; i++)
            {
                if (i == foodCourtSlotIndex || bathroomIndices.Contains(i) || vendingIndices.Contains(i)) continue;
                storeCandidates.Add(i);
            }
            for (int i = storeCandidates.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                int tmp = storeCandidates[i];
                storeCandidates[i] = storeCandidates[j];
                storeCandidates[j] = tmp;
            }

            int gatedTarget = Mathf.Min(storeCandidates.Count, 3);
            var gatedIndices = new HashSet<int>();
            var usedGatedWings = new HashSet<int>();
            for (int i = 0; i < storeCandidates.Count && gatedIndices.Count < gatedTarget; i++)
            {
                int slotIdx = storeCandidates[i];
                if (usedGatedWings.Add(inlineSlots[slotIdx].WingId))
                    gatedIndices.Add(slotIdx);
            }
            for (int i = 0; i < storeCandidates.Count && gatedIndices.Count < gatedTarget; i++)
            {
                gatedIndices.Add(storeCandidates[i]);
            }

            var shuffledGatedNames = new List<string>(GatedStoreNames);
            for (int i = shuffledGatedNames.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                string tmp = shuffledGatedNames[i];
                shuffledGatedNames[i] = shuffledGatedNames[j];
                shuffledGatedNames[j] = tmp;
            }

            // Balanced shuffled queue of all 8 distinct store archetypes + all 4 dynamic store shapes!
            var archetypeOrder = new List<StoreArchetype>(InlineArchetypes);
            for (int i = archetypeOrder.Count - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                var tmp = archetypeOrder[i];
                archetypeOrder[i] = archetypeOrder[j];
                archetypeOrder[j] = tmp;
            }

            var shapeCycle = new StoreShapeType[]
            {
                StoreShapeType.LShape,
                StoreShapeType.RecessedEntry,
                StoreShapeType.WideFlagship,
                StoreShapeType.DeepAisle
            };
            for (int i = shapeCycle.Length - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                var tmp = shapeCycle[i];
                shapeCycle[i] = shapeCycle[j];
                shapeCycle[j] = tmp;
            }

            int idx = 0;
            int gatedBuilt = 0;
            int bathIdx = 0;
            int vendIdx = 0;
            for (int i = 0; i < inlineSlots.Count; i++)
            {
                var slot = inlineSlots[i];
                if (i == foodCourtSlotIndex)
                {
                    BuildFloor1FoodCourtAlcove(slot, rng);
                    continue;
                }
                if (bathroomIndices.Contains(i))
                {
                    BuildBathroomAlcove(slot, bathIdx++, rng);
                    continue;
                }
                if (vendingIndices.Contains(i))
                {
                    BuildVendingNook(slot, vendIdx++, rng);
                    continue;
                }

                bool isGated = gatedIndices.Contains(i);
                string gatedName = isGated ? shuffledGatedNames[gatedBuilt++ % shuffledGatedNames.Count] : null;
                StoreArchetype arch = isGated
                    ? StoreArchetype.GatedGunArmory
                    : archetypeOrder[idx % archetypeOrder.Count];
                StoreShapeType shape = shapeCycle[idx % shapeCycle.Length];
                BuildInlineStore(slot, rng, ref idx, arch, shape, isGated, gatedName);
            }
        }

        private void CollectFlankSlotsZ(
            float zStart,
            float zEnd,
            float wallX,
            int dirX,
            int wingId,
            float skipMin,
            float skipMax,
            System.Random rng,
            List<InlineStoreSlot> slots,
            float cornerSafeAbsMin,
            int maxDepthOverride = 19)
        {
            if (skipMin < skipMax)
            {
                if (skipMin - 1f > zStart)
                    CollectWingStoresZRange(zStart, skipMin - 1f, wallX, dirX, wingId, rng, slots, cornerSafeAbsMin, maxDepthOverride);
                if (zEnd > skipMax + 1f)
                    CollectWingStoresZRange(skipMax + 1f, zEnd, wallX, dirX, wingId, rng, slots, cornerSafeAbsMin, maxDepthOverride);
            }
            else
            {
                CollectWingStoresZRange(zStart, zEnd, wallX, dirX, wingId, rng, slots, cornerSafeAbsMin, maxDepthOverride);
            }
        }

        private void CollectFlankSlotsX(
            float xStart,
            float xEnd,
            float wallZ,
            int dirZ,
            int wingId,
            float skipMin,
            float skipMax,
            System.Random rng,
            List<InlineStoreSlot> slots,
            float cornerSafeAbsMin,
            int maxDepthOverride = 19)
        {
            if (skipMin < skipMax)
            {
                if (skipMin - 1f > xStart)
                    CollectWingStoresXRange(xStart, skipMin - 1f, wallZ, dirZ, wingId, rng, slots, cornerSafeAbsMin, maxDepthOverride);
                if (xEnd > skipMax + 1f)
                    CollectWingStoresXRange(skipMax + 1f, xEnd, wallZ, dirZ, wingId, rng, slots, cornerSafeAbsMin, maxDepthOverride);
            }
            else
            {
                CollectWingStoresXRange(xStart, xEnd, wallZ, dirZ, wingId, rng, slots, cornerSafeAbsMin, maxDepthOverride);
            }
        }

        private void CollectWingStoresZRange(
            float zStart,
            float zEnd,
            float wallX,
            int dirX,
            int wingId,
            System.Random rng,
            List<InlineStoreSlot> slots,
            float cornerSafeAbsMin,
            int maxDepthOverride)
        {
            float cursor = zStart;
            int minD = Mathf.Min(14, maxDepthOverride - 1);
            while (cursor + 15f < zEnd)
            {
                float len = Mathf.Min(zEnd - cursor, rng.Next(16, 22));
                float depth = rng.Next(minD, Mathf.Max(minD + 1, maxDepthOverride));
                float z0 = cursor + 0.5f;
                float z1 = cursor + len - 0.5f;
                float midAbs = Mathf.Abs((z0 + z1) * 0.5f);
                bool allowDeep = midAbs >= cornerSafeAbsMin && maxDepthOverride >= 18;
                float xA = wallX, xB = wallX + dirX * depth;
                slots.Add(new InlineStoreSlot
                {
                    MinX = Mathf.Min(xA, xB),
                    MaxX = Mathf.Max(xA, xB),
                    MinZ = z0,
                    MaxZ = z1,
                    DoorSide = dirX > 0 ? 0 : 1,
                    WingId = wingId,
                    AllowDeepExtension = allowDeep,
                    Kind = SlotKind.InlineStore
                });
                cursor += len;
            }
        }

        private void CollectWingStoresXRange(
            float xStart,
            float xEnd,
            float wallZ,
            int dirZ,
            int wingId,
            System.Random rng,
            List<InlineStoreSlot> slots,
            float cornerSafeAbsMin,
            int maxDepthOverride)
        {
            float cursor = xStart;
            int minD = Mathf.Min(14, maxDepthOverride - 1);
            while (cursor + 15f < xEnd)
            {
                float len = Mathf.Min(xEnd - cursor, rng.Next(16, 22));
                float depth = rng.Next(minD, Mathf.Max(minD + 1, maxDepthOverride));
                float x0 = cursor + 0.5f;
                float x1 = cursor + len - 0.5f;
                float midAbs = Mathf.Abs((x0 + x1) * 0.5f);
                bool allowDeep = midAbs >= cornerSafeAbsMin && maxDepthOverride >= 18;
                float zA = wallZ, zB = wallZ + dirZ * depth;
                slots.Add(new InlineStoreSlot
                {
                    MinX = x0,
                    MaxX = x1,
                    MinZ = Mathf.Min(zA, zB),
                    MaxZ = Mathf.Max(zA, zB),
                    DoorSide = dirZ > 0 ? 2 : 3,
                    WingId = wingId,
                    AllowDeepExtension = allowDeep,
                    Kind = SlotKind.InlineStore
                });
                cursor += len;
            }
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

        private void SealCorridorSideX(float xMin, float xMax, float wallZ, int dirZ, List<InlineStoreSlot> slots, float skipMin, float skipMax, float t, float h, Color col)
        {
            var occupied = new List<Vector2>();
            if (skipMin < skipMax) occupied.Add(new Vector2(skipMin, skipMax));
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

        private void PopulateCommonSegwaySpawnPoints(float mezMid)
        {
            // Grand Court near the center fountain
            TryAddSegwaySpawnPoint(new Vector3(6.8f, 0f, 6.5f), -135f, "Grand Court Fountain");

            // On 2F near each escalator top (guaranteed outside 2F Food Court terrace!)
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

        private void BuildAtriumCoveLights()
        {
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

        private void BuildConcourseWingLightsZ(float centerX, float zMin, float zMax, float wingHalfW, float y, float width, float height)
        {
            float span = zMax - zMin;
            if (span < 2f) return;
            float midZ = (zMin + zMax) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = centerX + side * (wingHalfW - 0.24f);
                CreateBox("ConcourseCeilingTrimZ", new Vector3(x, y, midZ), new Vector3(width, height, span), CeilingFixtureWhite, 1.40f);
                for (float z = zMin + 4.5f; z <= zMax - 3.0f; z += 9.5f)
                {
                    CreateBox("ConcourseLightSconceZ", new Vector3(centerX + side * (wingHalfW - 1.25f), y + 0.14f, z), new Vector3(1.85f, 0.14f, 0.32f), CeilingFixtureWhite, 1.45f);
                }
            }
        }

        private void BuildConcourseWingLightsX(float centerZ, float xMin, float xMax, float wingHalfW, float y, float width, float height)
        {
            float span = xMax - xMin;
            if (span < 2f) return;
            float midX = (xMin + xMax) * 0.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = centerZ + side * (wingHalfW - 0.24f);
                CreateBox("ConcourseCeilingTrimX", new Vector3(midX, y, z), new Vector3(span, height, width), CeilingFixtureWhite, 1.40f);
                for (float x = xMin + 4.5f; x <= xMax - 3.0f; x += 9.5f)
                {
                    CreateBox("ConcourseLightSconceX", new Vector3(x, y + 0.14f, centerZ + side * (wingHalfW - 1.25f)), new Vector3(0.32f, 0.14f, 1.85f), CeilingFixtureWhite, 1.45f);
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

        private void BuildSideAnchorDepartmentStore(
            float minX, float maxX, float minZ, float maxZ,
            int doorSide, string storeName, Color theme, StoreLightStyle lightStyle, string storeId = "anchor_0")
        {
            float t = 1.0f, h = 12.5f;
            var frame = StoreFrame.FromSlot(minX, maxX, minZ, maxZ, doorSide);
            float halfU = frame.SpanU * 0.5f;
            float depthV = frame.SpanV;
            float doorW = Mathf.Min(14.0f, frame.SpanU - 6.0f);
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            Rect boundsXZ = new Rect(minX, minZ, maxX - minX, maxZ - minZ);
            InteriorZones.Add(boundsXZ);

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

            // Department Store interior display pillars (wide walkable spacing around center)
            float pLat = Mathf.Min(9.8f, halfU * 0.50f);
            AddFrameWallBox(frame, storeId, boundsXZ, -pLat - 1.2f, -pLat + 1.2f, depthV * 0.46f, depthV * 0.46f + 2.4f, 0f, h - 0.4f, wallCol, isFacadeOrSign: false, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, pLat - 1.2f, pLat + 1.2f, depthV * 0.46f, depthV * 0.46f + 2.4f, 0f, h - 0.4f, wallCol, isFacadeOrSign: false, isSmallStore: false);

            // Free-standing department store checkout counter with cash register + twin gondola racks (wide >= 4u aisles!)
            BuildCheckoutCounterWithRegister(frame, -pLat * 0.9f, depthV * 0.24f, 4.4f, theme, faceCorridor: true);
            BuildFreeStandingGondolaShelf(frame, 0f, depthV * 0.50f, 1.3f, 6.2f, theme);

            // Visual department store merchandise racks along both side walls
            Color deptRack = Color.Lerp(theme, new Color(0.25f, 0.28f, 0.34f), 0.55f);
            CreateFrameLocalBox("AnchorMerchSideL", frame, -halfU + 1.8f, 1.4f, depthV * 0.5f, 1.0f, 2.8f, Mathf.Min(18f, depthV * 0.55f), deptRack, smoothness: 0.40f);
            CreateFrameLocalBox("AnchorMerchSideR", frame, halfU - 1.8f, 1.4f, depthV * 0.5f, 1.0f, 2.8f, Mathf.Min(18f, depthV * 0.55f), deptRack, smoothness: 0.40f);

            // Front walls flanking wide 14u archway + side walls + back wall (front walls & marquee cut away cleanly if blocking sightline!)
            AddFrameWallBox(frame, storeId, boundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, -halfU, halfU, depthV - t, depthV, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, -halfU, -halfU + t, 0f, depthV, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, halfU - t, halfU, 0f, depthV, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: false);

            var signGo = CreateFrameLocalBox("AnchorNeonSign", frame, 0f, h + 0.75f, -0.14f, Mathf.Min(22f, frame.SpanU - 2f), 1.6f, 0.6f, theme, emissiveStrength: 0.90f);
            RegisterStoreVisualOccluder(storeId, boundsXZ, signGo, isFacadeOrSign: true, isSmallStore: false);

            Vector3 doorwayPos = frame.ToWorld(0f, 0f, 0f);
            float lootLat = Mathf.Min(10.5f, halfU - 5.5f);
            Vector3 chestPos = frame.ToWorld(-lootLat, 0f, depthV - 8.2f);
            Vector3 shrinePos = frame.ToWorld(lootLat, 0f, depthV - 8.2f);

            Stores.Add(new StoreRoomInfo
            {
                StoreId = storeId,
                StoreName = storeName,
                Archetype = StoreArchetype.AnchorDepartment,
                Shape = StoreShapeType.WideFlagship,
                BoundsXZ = boundsXZ,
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

        private void AddFrameWallBox(
            StoreFrame frame,
            string storeId,
            Rect storeBoundsXZ,
            float u0, float u1,
            float v0, float v1,
            float minY, float maxY,
            Color color,
            bool isFacadeOrSign,
            bool isSmallStore)
        {
            frame.ToWorldRect(u0, u1, v0, v1, out float wxMin, out float wxMax, out float wzMin, out float wzMax);
            AddStoreWallBox(storeId, storeBoundsXZ, wxMin, wxMax, wzMin, wzMax, minY, maxY, color, isFacadeOrSign, isSmallStore);
        }

        private void AddStoreWallBox(
            string storeId,
            Rect storeBoundsXZ,
            float minX, float maxX,
            float minZ, float maxZ,
            float minY, float maxY,
            Color color,
            bool isFacadeOrSign,
            bool isSmallStore)
        {
            if (maxX - minX < 0.15f || maxZ - minZ < 0.15f) return;
            Walls.Add(new WallBox
            {
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                MinY = minY,
                MaxY = maxY,
                IsStoreWall = true,
                IsCutawayWall = isSmallStore
            });

            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float sx = maxX - minX;
            float sz = maxZ - minZ;
            float cy = (minY + maxY) * 0.5f;
            float sy = maxY - minY;

            var wallGo = CreateBox("StoreWall", new Vector3(cx, cy, cz), new Vector3(sx, sy, sz), color, smoothness: 0.22f, metallic: 0f);
            var piece = new StoreOccluderPiece
            {
                StoreId = storeId,
                Label = $"{storeId}_wall",
                WorldBounds = new Bounds(new Vector3(cx, cy, cz), new Vector3(sx, sy, sz)),
                StoreBoundsXZ = storeBoundsXZ,
                IsFacadeOrSign = isFacadeOrSign,
                IsSmallStore = isSmallStore
            };
            var wMr = wallGo.GetComponent<MeshRenderer>();
            if (wMr != null) piece.Renderers.Add(wMr);

            if (minY <= 0.05f && sy >= 0.8f)
            {
                var baseGo = CreateBox("DarkGraniteBaseboard",
                    new Vector3(cx, 0.16f, cz),
                    new Vector3(sx + 0.08f, 0.32f, sz + 0.08f),
                    DarkGraniteBaseboard, smoothness: 0.72f, metallic: 0.06f);
                var bMr = baseGo.GetComponent<MeshRenderer>();
                if (bMr != null) piece.Renderers.Add(bMr);
            }

            StoreOccluders.Add(piece);
        }

        private void RegisterStoreVisualOccluder(string storeId, Rect storeBoundsXZ, GameObject go, bool isFacadeOrSign, bool isSmallStore)
        {
            if (go == null) return;
            var renderers = go.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers == null || renderers.Length == 0) return;

            Bounds b = new Bounds(go.transform.position, go.transform.lossyScale);
            bool hasBounds = false;
            var piece = new StoreOccluderPiece
            {
                StoreId = storeId,
                Label = $"{storeId}_{go.name}",
                StoreBoundsXZ = storeBoundsXZ,
                IsFacadeOrSign = isFacadeOrSign,
                IsSmallStore = isSmallStore
            };
            for (int i = 0; i < renderers.Length; i++)
            {
                var mr = renderers[i];
                if (mr == null) continue;
                piece.Renderers.Add(mr);
                if (!hasBounds)
                {
                    b = mr.bounds;
                    hasBounds = true;
                }
                else
                {
                    b.Encapsulate(mr.bounds);
                }
            }
            piece.WorldBounds = b;
            StoreOccluders.Add(piece);
        }

        private GameObject CreateFrameLocalBox(
            string name,
            StoreFrame frame,
            float uCenter, float yCenter, float vCenter,
            float sizeU, float sizeY, float sizeV,
            Color color,
            float emissiveStrength = 0f,
            float smoothness = 0.25f,
            float metallic = 0f)
        {
            Vector3 worldPos = frame.ToWorld(uCenter, yCenter, vCenter);
            bool swapXZ = (frame.DoorSide == 0 || frame.DoorSide == 1);
            Vector3 worldScale = swapXZ
                ? new Vector3(sizeV, sizeY, sizeU)
                : new Vector3(sizeU, sizeY, sizeV);
            return CreateBox(name, worldPos, worldScale, color, emissiveStrength, smoothness, metallic);
        }

        private void AddFrameLowObstacle(StoreFrame frame, float uCenter, float vCenter, float sizeU, float sizeV, float maxY)
        {
            frame.ToWorldRect(
                uCenter - sizeU * 0.5f, uCenter + sizeU * 0.5f,
                vCenter - sizeV * 0.5f, vCenter + sizeV * 0.5f,
                out float wxMin, out float wxMax, out float wzMin, out float wzMax);
            Walls.Add(new WallBox
            {
                MinX = wxMin,
                MaxX = wxMax,
                MinZ = wzMin,
                MaxZ = wzMax,
                MinY = 0f,
                MaxY = maxY,
                IsStoreWall = false,
                IsLowObstacle = true
            });
        }

        /// <summary>
        /// Builds a walkable free-standing double-sided retail gondola shelf stocked with colorful cartoon merchandise
        /// boxes & bottles (IsLowObstacle = true so flow-field stays clean and players/zombies weave around >= 2.6u aisles).
        /// </summary>
        private void BuildFreeStandingGondolaShelf(StoreFrame frame, float uCenter, float vCenter, float widthU, float lenV, Color accentColor)
        {
            float w = Mathf.Clamp(widthU, 0.95f, 1.45f);
            float l = Mathf.Clamp(lenV, 2.4f, 6.8f);
            AddFrameLowObstacle(frame, uCenter, vCenter, w, l, 1.20f);

            Color frameDark = new Color(0.24f, 0.27f, 0.32f);
            Color shelfCream = new Color(0.88f, 0.87f, 0.82f);
            Color[] merchCols =
            {
                accentColor,
                new Color(0.96f, 0.30f, 0.28f),
                new Color(0.24f, 0.78f, 0.96f),
                new Color(1.00f, 0.82f, 0.18f),
                new Color(0.32f, 0.86f, 0.44f)
            };

            // Central spine & heavy base deck + 2 horizontal shelf tiers + end-cap header strip
            CreateFrameLocalBox("GondolaBase", frame, uCenter, 0.14f, vCenter, w, 0.28f, l, frameDark, smoothness: 0.42f, metallic: 0.45f);
            CreateFrameLocalBox("GondolaSpine", frame, uCenter, 0.96f, vCenter, 0.14f, 1.56f, l - 0.12f, frameDark, smoothness: 0.45f, metallic: 0.55f);
            CreateFrameLocalBox("GondolaShelfMid", frame, uCenter, 0.78f, vCenter, w * 0.94f, 0.08f, l - 0.10f, shelfCream, smoothness: 0.50f);
            CreateFrameLocalBox("GondolaShelfTop", frame, uCenter, 1.38f, vCenter, w * 0.86f, 0.08f, l - 0.10f, shelfCream, smoothness: 0.50f);
            CreateFrameLocalBox("GondolaHeaderCap", frame, uCenter, 1.72f, vCenter, 0.20f, 0.16f, l * 0.88f, accentColor, emissiveStrength: 0.28f);

            // Colorful stocked cartoon merchandise boxes & bottles on both sides across both tiers
            int cols = Mathf.Max(2, Mathf.FloorToInt((l - 0.4f) / 1.15f));
            for (int c = 0; c < cols; c++)
            {
                float frac = cols > 1 ? (c / (float)(cols - 1) - 0.5f) : 0f;
                float vz = vCenter + frac * (l - 1.0f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float ux = uCenter + side * (w * 0.27f);
                    Color colA = merchCols[(c + (side > 0 ? 1 : 0)) % merchCols.Length];
                    Color colB = merchCols[(c + 2 + (side > 0 ? 0 : 1)) % merchCols.Length];
                    CreateFrameLocalBox("MerchBoxLower", frame, ux, 0.48f, vz, w * 0.34f, 0.36f, 0.62f, colA, smoothness: 0.35f);
                    CreateFrameLocalBox("MerchBoxMid", frame, ux, 1.04f, vz, w * 0.32f, 0.38f, 0.56f, colB, smoothness: 0.35f);
                    CreateFrameLocalBox("MerchBottleTop", frame, ux, 1.56f, vz, w * 0.24f, 0.26f, 0.34f, colA, smoothness: 0.60f);
                }
            }
        }

        /// <summary>
        /// Builds a free-standing retail checkout counter with an impulse candy rack AND a chunky retro cash register
        /// (beige/charcoal stepped body, tilted dark keypad, glowing green LED price screen, cash drawer, receipt roll).
        /// </summary>
        private void BuildCheckoutCounterWithRegister(StoreFrame frame, float uCenter, float vCenter, float widthU, Color accentColor, bool faceCorridor)
        {
            float w = Mathf.Clamp(widthU, 2.4f, 4.6f);
            const float d = 1.15f;
            AddFrameLowObstacle(frame, uCenter, vCenter, w, d, 1.05f);

            Color deskWood = new Color(0.68f, 0.52f, 0.34f);
            Color counterTop = new Color(0.92f, 0.93f, 0.95f);
            Color regBeige = new Color(0.84f, 0.80f, 0.70f);
            Color regCharcoal = new Color(0.18f, 0.20f, 0.24f);
            Color priceGreen = new Color(0.16f, 0.98f, 0.42f);
            Color drawerSteel = new Color(0.56f, 0.60f, 0.66f);

            float frontSign = faceCorridor ? -1f : 1f;

            // Checkout desk body, dark toe-kick, glossy laminate counter top, and front accent trim
            CreateFrameLocalBox("CheckoutToeKick", frame, uCenter, 0.08f, vCenter, w - 0.10f, 0.16f, d - 0.14f, DarkGraniteBaseboard);
            CreateFrameLocalBox("CheckoutDeskBody", frame, uCenter, 0.54f, vCenter, w, 0.84f, d, deskWood, smoothness: 0.38f);
            CreateFrameLocalBox("CheckoutCounterTop", frame, uCenter, 0.99f, vCenter, w + 0.12f, 0.09f, d + 0.12f, counterTop, smoothness: 0.72f);
            CreateFrameLocalBox("CheckoutAccentBand", frame, uCenter, 0.78f, vCenter + frontSign * (d * 0.5f + 0.03f), w - 0.12f, 0.14f, 0.06f, accentColor, 0.35f);

            // Small impulse candy/snack rack mounted on the customer-facing front edge
            CreateFrameLocalBox("ImpulseCandyRack", frame, uCenter + w * 0.24f, 0.58f, vCenter + frontSign * (d * 0.5f + 0.16f), 0.85f, 0.46f, 0.22f, new Color(0.96f, 0.28f, 0.34f));
            CreateFrameLocalBox("ImpulseCandyBars", frame, uCenter + w * 0.24f, 0.72f, vCenter + frontSign * (d * 0.5f + 0.22f), 0.72f, 0.16f, 0.14f, new Color(1.00f, 0.84f, 0.18f));

            // CHUNKY RETRO CASH REGISTER sitting proudly on the counter top!
            float regU = uCenter - w * 0.18f;
            CreateFrameLocalBox("CashRegDrawer", frame, regU, 1.12f, vCenter, 0.74f, 0.16f, 0.66f, regCharcoal, smoothness: 0.45f, metallic: 0.50f);
            CreateFrameLocalBox("CashRegDrawerLip", frame, regU, 1.12f, vCenter - frontSign * 0.35f, 0.56f, 0.08f, 0.06f, drawerSteel, smoothness: 0.70f, metallic: 0.75f);
            CreateFrameLocalBox("CashRegBody", frame, regU, 1.32f, vCenter + frontSign * 0.05f, 0.66f, 0.28f, 0.54f, regBeige, smoothness: 0.38f);
            CreateFrameLocalBox("CashRegKeypad", frame, regU, 1.38f, vCenter - frontSign * 0.18f, 0.52f, 0.12f, 0.26f, regCharcoal, smoothness: 0.30f);
            CreateFrameLocalBox("CashRegKeyDots", frame, regU, 1.45f, vCenter - frontSign * 0.18f, 0.40f, 0.03f, 0.18f, new Color(0.95f, 0.95f, 0.92f));
            // Glowing green LED price display pole & screen
            CreateFrameLocalBox("CashRegDisplayNeck", frame, regU + 0.14f, 1.54f, vCenter + frontSign * 0.18f, 0.10f, 0.22f, 0.10f, regCharcoal);
            CreateFrameLocalBox("CashRegDisplayHousing", frame, regU + 0.14f, 1.68f, vCenter + frontSign * 0.18f, 0.38f, 0.18f, 0.14f, regCharcoal);
            CreateFrameLocalBox("CashRegPriceLED", frame, regU + 0.14f, 1.68f, vCenter + frontSign * 0.25f, 0.30f, 0.10f, 0.04f, priceGreen, emissiveStrength: 1.45f);
            // Tiny white receipt tape roll
            CreateFrameLocalBox("CashRegReceipt", frame, regU - 0.20f, 1.50f, vCenter + frontSign * 0.10f, 0.12f, 0.16f, 0.12f, new Color(0.98f, 0.98f, 0.96f));
        }

        /// <summary>
        /// Builds a store-themed free-standing center/floor island (clothing carousel, glass showcase case,
        /// double-sided book stack, central arcade island, vinyl bin table, sports gear island, tool pallet, pharmacy booth).
        /// Always sized compactly so surrounding aisles maintain >= 2.6u walkable clearance!
        /// </summary>
        private void BuildStoreThemedFreeStandingIsland(StoreArchetype archetype, StoreFrame frame, float uCenter, float vCenter, StorePersonalityProfile profile)
        {
            const float islandW = 2.4f;
            const float islandD = 1.9f;
            AddFrameLowObstacle(frame, uCenter, vCenter, islandW, islandD, 1.20f);

            switch (archetype)
            {
                case StoreArchetype.Clothing:
                {
                    Color chrome = new Color(0.84f, 0.88f, 0.94f);
                    Color oak = new Color(0.74f, 0.56f, 0.36f);
                    CreateFrameLocalBox("ClothingIslandTable", frame, uCenter, 0.44f, vCenter, islandW, 0.88f, islandD, oak);
                    CreateFrameLocalBox("ClothingCarouselPole", frame, uCenter, 1.24f, vCenter, 0.14f, 0.96f, 0.14f, chrome, 0f, 0.82f, 0.88f);
                    CreateFrameLocalBox("ClothingCarouselRing", frame, uCenter, 1.68f, vCenter, 1.75f, 0.10f, 1.35f, chrome, 0f, 0.82f, 0.88f);
                    CreateFrameLocalBox("FoldedShirtPileA", frame, uCenter - 0.62f, 1.02f, vCenter, 0.66f, 0.28f, 0.68f, new Color(0.95f, 0.36f, 0.52f));
                    CreateFrameLocalBox("FoldedShirtPileB", frame, uCenter + 0.62f, 1.02f, vCenter, 0.66f, 0.32f, 0.68f, new Color(0.24f, 0.56f, 0.92f));
                    break;
                }

                case StoreArchetype.GatedGunArmory:
                case StoreArchetype.ToyStore:
                {
                    // Glass display showcase case with brightly colored items inside!
                    Color baseCol = archetype == StoreArchetype.GatedGunArmory ? new Color(0.20f, 0.22f, 0.28f) : new Color(0.96f, 0.28f, 0.24f);
                    Color itemCol = archetype == StoreArchetype.GatedGunArmory ? HazardAmberColor : new Color(1.00f, 0.84f, 0.16f);
                    CreateFrameLocalBox("GlassCaseBase", frame, uCenter, 0.34f, vCenter, islandW, 0.68f, islandD, baseCol, smoothness: 0.45f);
                    CreateFrameLocalBox("GlassCaseInnerTray", frame, uCenter, 0.72f, vCenter, islandW - 0.20f, 0.08f, islandD - 0.20f, new Color(0.92f, 0.94f, 0.96f));
                    CreateFrameLocalBox("GlassCaseDisplayA", frame, uCenter - 0.55f, 0.92f, vCenter, 0.56f, 0.30f, 0.52f, itemCol, 0.55f);
                    CreateFrameLocalBox("GlassCaseDisplayB", frame, uCenter + 0.55f, 0.92f, vCenter, 0.56f, 0.30f, 0.52f, profile.ThemeColor, 0.55f);
                    var glassTop = CreateFrameLocalBox("GlassCaseCanopy", frame, uCenter, 0.98f, vCenter, islandW - 0.06f, 0.52f, islandD - 0.06f, new Color(0.72f, 0.92f, 1.0f, 0.34f));
                    glassTop.GetComponent<MeshRenderer>().sharedMaterial = CreateGlassMaterial(new Color(0.72f, 0.92f, 1.0f, 0.32f));
                    break;
                }

                case StoreArchetype.Bookstore:
                {
                    Color walnut = new Color(0.42f, 0.26f, 0.14f);
                    CreateFrameLocalBox("BookIslandBase", frame, uCenter, 0.55f, vCenter, islandW, 1.10f, islandD * 0.78f, walnut);
                    CreateFrameLocalBox("BookIslandStackA", frame, uCenter - 0.56f, 1.24f, vCenter, 0.72f, 0.32f, 0.72f, new Color(0.78f, 0.20f, 0.22f));
                    CreateFrameLocalBox("BookIslandStackB", frame, uCenter + 0.56f, 1.28f, vCenter, 0.72f, 0.40f, 0.72f, new Color(0.18f, 0.52f, 0.34f));
                    break;
                }

                case StoreArchetype.Arcade:
                {
                    // Central back-to-back twin arcade cabinet island!
                    Color cabBody = new Color(0.12f, 0.13f, 0.20f);
                    CreateFrameLocalBox("ArcadeIslandCabA", frame, uCenter - 0.56f, 1.10f, vCenter, 1.05f, 2.20f, 1.55f, cabBody);
                    CreateFrameLocalBox("ArcadeIslandCabB", frame, uCenter + 0.56f, 1.10f, vCenter, 1.05f, 2.20f, 1.55f, cabBody);
                    CreateFrameLocalBox("ArcadeIslandScreenA", frame, uCenter - 0.56f, 1.44f, vCenter - 0.80f, 0.82f, 0.68f, 0.08f, new Color(0.16f, 0.92f, 1.00f), 1.40f);
                    CreateFrameLocalBox("ArcadeIslandScreenB", frame, uCenter + 0.56f, 1.44f, vCenter + 0.80f, 0.82f, 0.68f, 0.08f, new Color(0.98f, 0.24f, 0.78f), 1.40f);
                    break;
                }

                case StoreArchetype.RecordShop:
                {
                    Color binWood = new Color(0.56f, 0.38f, 0.22f);
                    CreateFrameLocalBox("VinylIslandBin", frame, uCenter, 0.52f, vCenter, islandW, 1.04f, islandD, binWood);
                    CreateFrameLocalBox("VinylSleeveA", frame, uCenter - 0.55f, 1.18f, vCenter, 0.82f, 0.36f, 0.16f, new Color(0.98f, 0.64f, 0.14f));
                    CreateFrameLocalBox("VinylSleeveB", frame, uCenter + 0.55f, 1.18f, vCenter, 0.82f, 0.36f, 0.16f, new Color(0.68f, 0.30f, 0.96f));
                    break;
                }

                case StoreArchetype.Sports:
                {
                    CreateFrameLocalBox("SportsTurfIsland", frame, uCenter, 0.34f, vCenter, islandW, 0.68f, islandD, new Color(0.20f, 0.74f, 0.36f));
                    CreateFrameLocalBox("SportsBallRack", frame, uCenter, 0.96f, vCenter, 1.40f, 0.58f, 0.92f, new Color(0.24f, 0.28f, 0.34f));
                    CreateFrameLocalBox("SportsBallA", frame, uCenter - 0.36f, 1.32f, vCenter, 0.44f, 0.44f, 0.44f, new Color(0.96f, 0.46f, 0.12f));
                    CreateFrameLocalBox("SportsBallB", frame, uCenter + 0.36f, 1.32f, vCenter, 0.44f, 0.44f, 0.44f, new Color(0.96f, 0.96f, 0.98f));
                    break;
                }

                case StoreArchetype.Hardware:
                {
                    // Wooden warehouse pallet + stacked orange/yellow paint buckets & tool boxes
                    CreateFrameLocalBox("ToolPalletBase", frame, uCenter, 0.12f, vCenter, islandW, 0.24f, islandD, new Color(0.64f, 0.48f, 0.28f));
                    CreateFrameLocalBox("PaintBucketA", frame, uCenter - 0.56f, 0.56f, vCenter - 0.26f, 0.62f, 0.66f, 0.62f, new Color(0.98f, 0.44f, 0.08f));
                    CreateFrameLocalBox("PaintBucketB", frame, uCenter + 0.56f, 0.56f, vCenter + 0.20f, 0.62f, 0.66f, 0.62f, new Color(0.98f, 0.80f, 0.16f));
                    CreateFrameLocalBox("ToolBoxStack", frame, uCenter, 0.96f, vCenter, 1.10f, 0.48f, 0.74f, new Color(0.88f, 0.20f, 0.20f));
                    break;
                }

                default: // Pharmacy
                {
                    Color clinWhite = new Color(0.96f, 0.98f, 0.99f);
                    Color mintTrim = new Color(0.22f, 0.88f, 0.72f);
                    CreateFrameLocalBox("PharmIslandCounter", frame, uCenter, 0.54f, vCenter, islandW, 1.08f, islandD * 0.82f, clinWhite, smoothness: 0.70f);
                    CreateFrameLocalBox("PharmIslandTrim", frame, uCenter, 1.04f, vCenter, islandW + 0.08f, 0.14f, islandD * 0.86f, mintTrim, 0.75f);
                    break;
                }
            }
        }

        /// <summary>
        /// Builds a branching dead-end Mall Bathroom (Restroom) alcove off a concourse corridor:
        /// tiled cyan-white ceramic floor, privacy toilet stalls with doors & porcelain fixtures,
        /// granite sink vanity counter + reflective mirror + hand dryer, glowing "RESTROOMS" sign,
        /// full StoreOccluders registration, and an occasional cheeky hidden restroom chest!
        /// </summary>
        private void BuildBathroomAlcove(InlineStoreSlot slot, int bathIndex, System.Random rng)
        {
            string bathId = $"bathroom_{bathIndex}";
            var frame = StoreFrame.FromSlot(slot.MinX, slot.MaxX, slot.MinZ, slot.MaxZ, slot.DoorSide);
            float t = 0.85f, h = 7.4f;
            float halfU = frame.SpanU * 0.5f;
            float depthV = frame.SpanV;
            Rect boundsXZ = new Rect(slot.MinX, slot.MinZ, slot.MaxX - slot.MinX, slot.MaxZ - slot.MinZ);
            InteriorZones.Add(boundsXZ);

            Color tileFloor = new Color(0.84f, 0.93f, 0.96f);
            Color tileGrout = new Color(0.46f, 0.64f, 0.74f);
            Color bathWall = new Color(0.88f, 0.93f, 0.96f);
            Color signBlue = new Color(0.16f, 0.68f, 0.98f);
            Color stallTeal = new Color(0.26f, 0.60f, 0.72f);
            Color porcelain = new Color(0.97f, 0.98f, 0.99f);
            Color mirrorGlass = new Color(0.76f, 0.90f, 0.98f);

            Vector3 center = frame.ToWorld(0f, 0.03f, depthV * 0.5f);
            CreateFloorBox($"BathroomFloor_{bathIndex}", center,
                new Vector3(slot.MaxX - slot.MinX - 0.5f, 0.04f, slot.MaxZ - slot.MinZ - 0.5f),
                tileFloor, BrightWhiteLightColor, smoothness: 0.92f, tileScale: 0.90f, ceilingStripIntensity: 0.78f, groutColor: tileGrout);
            CreateStorePointLight($"BathroomLight_{bathIndex}", frame.ToWorld(0f, 5.8f, depthV * 0.5f), BrightWhiteLightColor, range: 22f, intensity: 2.25f);

            // Narrower branching restroom entrance (4.6u wide) with privacy baffle wing wall (>= 3.2u clear passage!)
            float doorW = Mathf.Min(4.8f, frame.SpanU - 4.0f);
            AddFrameWallBox(frame, bathId, boundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, bathWall, isFacadeOrSign: true, isSmallStore: true);
            AddFrameWallBox(frame, bathId, boundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, bathWall, isFacadeOrSign: true, isSmallStore: true);
            AddFrameWallBox(frame, bathId, boundsXZ, -halfU, halfU, depthV - t, depthV, 0f, h, bathWall, isFacadeOrSign: false, isSmallStore: true);
            AddFrameWallBox(frame, bathId, boundsXZ, -halfU, -halfU + t, 0f, depthV, 0f, h, bathWall, isFacadeOrSign: false, isSmallStore: true);
            AddFrameWallBox(frame, bathId, boundsXZ, halfU - t, halfU, 0f, depthV, 0f, h, bathWall, isFacadeOrSign: false, isSmallStore: true);

            // Glowing "RESTROOMS" overhead marquee + men/women placard icons (registered as facade occluders!)
            var signGo = CreateFrameLocalBox("RESTROOMS_Sign", frame, 0f, h + 0.45f, -0.14f, Mathf.Min(8.5f, frame.SpanU - 1.2f), 0.92f, 0.42f, signBlue, emissiveStrength: 1.05f);
            var signBarGo = CreateFrameLocalBox("RESTROOMS_SignBar", frame, 0f, h + 0.45f, -0.38f, Mathf.Min(6.2f, frame.SpanU - 2.6f), 0.24f, 0.08f, porcelain, emissiveStrength: 1.35f);
            var placardGo = CreateFrameLocalBox("RESTROOMS_Placard", frame, -doorW * 0.5f - 0.95f, 2.35f, -0.10f, 1.05f, 0.95f, 0.10f, signBlue, emissiveStrength: 0.75f);
            RegisterStoreVisualOccluder(bathId, boundsXZ, signGo, isFacadeOrSign: true, isSmallStore: true);
            RegisterStoreVisualOccluder(bathId, boundsXZ, signBarGo, isFacadeOrSign: true, isSmallStore: true);
            RegisterStoreVisualOccluder(bathId, boundsXZ, placardGo, isFacadeOrSign: true, isSmallStore: true);

            // Privacy Toilet Stalls along the LEFT wall (-U side): 3 stalls tucked cleanly against wall (leaves >= 6u open center!)
            float stallBackU = -halfU + t + 0.05f;
            float stallDepth = 2.35f;
            int stallCount = 3;
            float stallSpanV = Mathf.Max(2.6f, (depthV - 4.6f) / stallCount);
            for (int s = 0; s < stallCount; s++)
            {
                float vStart = 2.6f + s * stallSpanV;
                float vMid = vStart + stallSpanV * 0.5f;
                // Side divider panel
                CreateFrameLocalBox($"BathroomStallDiv_{s}", frame, stallBackU + stallDepth * 0.5f, 1.35f, vStart, stallDepth, 2.15f, 0.12f, stallTeal, smoothness: 0.55f);
                // Partial front door leaf (slightly ajar look!)
                CreateFrameLocalBox($"BathroomStallDoor_{s}", frame, stallBackU + stallDepth, 1.30f, vMid - 0.15f, 0.10f, 1.95f, stallSpanV * 0.64f, stallTeal, smoothness: 0.55f);
                // Chunky white porcelain toilet tank & bowl inside stall
                CreateFrameLocalBox($"ToiletTank_{s}", frame, stallBackU + 0.34f, 0.76f, vMid, 0.36f, 0.74f, 0.64f, porcelain, smoothness: 0.85f);
                CreateFrameLocalBox($"ToiletBowl_{s}", frame, stallBackU + 0.76f, 0.38f, vMid, 0.58f, 0.44f, 0.52f, porcelain, smoothness: 0.85f);
            }
            // Final closing divider panel
            CreateFrameLocalBox("BathroomStallEnd", frame, stallBackU + stallDepth * 0.5f, 1.35f, 2.6f + stallCount * stallSpanV, stallDepth, 2.15f, 0.12f, stallTeal, smoothness: 0.55f);

            // Granite Vanity Sink Counter + 3 Sink Basins + Tall Mirror + Hand Dryer along the RIGHT wall (+U side)
            float sinkWallU = halfU - t - 0.62f;
            float vanityLen = Mathf.Clamp(depthV - 5.2f, 5.0f, 8.8f);
            float vanityMidV = depthV * 0.52f;
            CreateFrameLocalBox("BathroomSinkCounter", frame, sinkWallU, 0.50f, vanityMidV, 1.05f, 1.00f, vanityLen, new Color(0.32f, 0.36f, 0.42f), smoothness: 0.72f);
            CreateFrameLocalBox("BathroomSinkTop", frame, sinkWallU, 1.02f, vanityMidV, 1.12f, 0.08f, vanityLen + 0.10f, new Color(0.86f, 0.88f, 0.90f), smoothness: 0.84f);
            CreateFrameLocalBox("BathroomMirror", frame, halfU - t - 0.08f, 2.05f, vanityMidV, 0.10f, 1.48f, vanityLen - 0.4f, mirrorGlass, emissiveStrength: 0.32f, smoothness: 0.95f, metallic: 0.78f);
            for (int k = -1; k <= 1; k++)
            {
                float sv = vanityMidV + k * (vanityLen * 0.28f);
                CreateFrameLocalBox($"BathroomSinkBasin_{k + 1}", frame, sinkWallU, 1.08f, sv, 0.56f, 0.08f, 0.70f, porcelain, smoothness: 0.90f);
                CreateFrameLocalBox($"BathroomFaucet_{k + 1}", frame, sinkWallU + 0.36f, 1.20f, sv, 0.16f, 0.20f, 0.10f, new Color(0.80f, 0.84f, 0.90f), 0f, 0.88f, 0.90f);
            }
            // Wall-mounted silver hand dryer near entrance
            CreateFrameLocalBox("BathroomHandDryer", frame, halfU - t - 0.18f, 1.42f, 2.2f, 0.28f, 0.36f, 0.34f, new Color(0.78f, 0.82f, 0.88f), 0f, 0.75f, 0.82f);

            Bathrooms.Add(new BathroomZone
            {
                BathroomId = bathId,
                ZoneName = $"MALL RESTROOMS #{bathIndex + 1}",
                BoundsXZ = boundsXZ,
                EntrancePos = frame.ToWorld(0f, 0f, 0f)
            });

            // Occasional cheeky bathroom chest tucked at the back wall (always on at least the first bathroom!)
            if (bathIndex == 0 || rng.Next(0, 2) == 0)
            {
                Stores.Add(new StoreRoomInfo
                {
                    StoreId = bathId,
                    StoreName = "MALL RESTROOMS",
                    Archetype = StoreArchetype.Restroom,
                    Shape = StoreShapeType.DeepAisle,
                    BoundsXZ = boundsXZ,
                    ChestPosition = frame.ToWorld(0.4f, 0f, depthV - 2.6f),
                    DoorwayPosition = frame.ToWorld(0f, 0f, 0f),
                    ThemeColor = signBlue,
                    FloorLevel = 1,
                    LightStyle = StoreLightStyle.BrightWhite
                });
            }
        }

        /// <summary>
        /// Builds a recessed service/vending alcove off a concourse corridor with glowing cartoon vending machines
        /// and a mall trash bin, with side/back walls registered in StoreOccluders.
        /// </summary>
        private void BuildVendingNook(InlineStoreSlot slot, int vendIndex, System.Random rng)
        {
            string vendId = $"vending_{vendIndex}";
            var frame = StoreFrame.FromSlot(slot.MinX, slot.MaxX, slot.MinZ, slot.MaxZ, slot.DoorSide);
            float t = 0.85f, h = 7.4f;
            float halfU = frame.SpanU * 0.5f;
            float nookD = Mathf.Min(7.2f, frame.SpanV);
            frame.ToWorldRect(-halfU, halfU, 0f, nookD, out float wx0, out float wx1, out float wz0, out float wz1);
            Rect boundsXZ = new Rect(wx0, wz0, wx1 - wx0, wz1 - wz0);
            InteriorZones.Add(boundsXZ);

            CreateFloorBox($"VendingFloor_{vendIndex}", frame.ToWorld(0f, 0.03f, nookD * 0.5f),
                new Vector3(wx1 - wx0 - 0.3f, 0.04f, wz1 - wz0 - 0.3f),
                new Color(0.78f, 0.80f, 0.84f), BrightWhiteLightColor, smoothness: 0.72f, tileScale: 0.72f);

            // Wide open recessed nook (back wall + 2 side walls)
            AddFrameWallBox(frame, vendId, boundsXZ, -halfU, halfU, nookD - t, nookD, 0f, h, MallPlasterWallColor, isFacadeOrSign: false, isSmallStore: true);
            AddFrameWallBox(frame, vendId, boundsXZ, -halfU, -halfU + t, 0f, nookD, 0f, h, MallPlasterWallColor, isFacadeOrSign: false, isSmallStore: true);
            AddFrameWallBox(frame, vendId, boundsXZ, halfU - t, halfU, 0f, nookD, 0f, h, MallPlasterWallColor, isFacadeOrSign: false, isSmallStore: true);

            var nookSign = CreateFrameLocalBox("VendingHeader", frame, 0f, h + 0.38f, -0.10f, frame.SpanU - 1.4f, 0.70f, 0.36f, new Color(0.96f, 0.54f, 0.14f), emissiveStrength: 0.75f);
            RegisterStoreVisualOccluder(vendId, boundsXZ, nookSign, isFacadeOrSign: true, isSmallStore: true);

            // 3 Glowing Retro Soda & Snack Vending Machines lined along the back wall!
            Color[] vmBody = { new Color(0.92f, 0.18f, 0.20f), new Color(0.16f, 0.52f, 0.94f), new Color(0.96f, 0.76f, 0.14f) };
            Color[] vmGlow = { new Color(1.00f, 0.62f, 0.54f), new Color(0.46f, 0.90f, 1.00f), new Color(1.00f, 0.94f, 0.60f) };
            float backV = nookD - t - 0.85f;
            for (int m = -1; m <= 1; m++)
            {
                float mu = m * 2.55f;
                int ci = (m + 1 + rng.Next(0, 3)) % vmBody.Length;
                CreateFrameLocalBox($"VendingMachineBody_{m + 1}", frame, mu, 1.25f, backV, 1.55f, 2.50f, 1.10f, vmBody[ci], smoothness: 0.55f);
                CreateFrameLocalBox($"VendingMachineFront_{m + 1}", frame, mu, 1.48f, backV - 0.57f, 1.18f, 1.38f, 0.08f, vmGlow[ci], emissiveStrength: 1.05f);
                CreateFrameLocalBox($"VendingDispenseSlot_{m + 1}", frame, mu, 0.44f, backV - 0.57f, 0.92f, 0.34f, 0.08f, new Color(0.12f, 0.14f, 0.18f));
            }

            // Mall trash receptacle tucked beside the vending machines
            CreateFrameLocalBox("VendingTrashBin", frame, halfU - t - 1.1f, 0.56f, backV, 0.78f, 1.12f, 0.78f, new Color(0.26f, 0.29f, 0.34f));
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

        private void BuildInlineStore(
            InlineStoreSlot slot,
            System.Random rng,
            ref int idx,
            StoreArchetype archetype,
            StoreShapeType shape,
            bool isGated = false,
            string gatedStoreName = null)
        {
            var profile = GetStorePersonality(archetype, rng, gatedStoreName);
            Color theme = profile.ThemeColor;
            string storeName = profile.StoreName;
            StoreLightStyle lightStyle = profile.LightStyle;
            int storeNum = idx++;
            string storeId = $"store_{storeNum}_{archetype}";

            // Tally procedural store shape counts for DebugGetMallDimensions
            switch (shape)
            {
                case StoreShapeType.LShape:        _shapeCounts.LShape++; break;
                case StoreShapeType.RecessedEntry: _shapeCounts.RecessedEntry++; break;
                case StoreShapeType.WideFlagship:  _shapeCounts.WideFlagship++; break;
                case StoreShapeType.DeepAisle:     _shapeCounts.DeepAisle++; break;
            }

            var frame = StoreFrame.FromSlot(slot.MinX, slot.MaxX, slot.MinZ, slot.MaxZ, slot.DoorSide);
            float t = 0.85f, h = 7.8f;
            float halfU = frame.SpanU * 0.5f;
            float baseD = frame.SpanV;
            Color wallCol = profile.WallColor;
            Color chrome = new Color(0.76f, 0.80f, 0.86f);
            bool alongZ = (slot.DoorSide == 0 || slot.DoorSide == 1);

            // Compute total store footprint depth & world AABB (including L-wing or DeepAisle extension!)
            float totalD = baseD;
            if (shape == StoreShapeType.LShape)
                totalD = baseD + (slot.AllowDeepExtension ? 4.2f : 1.5f);
            else if (shape == StoreShapeType.DeepAisle)
                totalD = baseD + (slot.AllowDeepExtension ? 4.8f : 1.6f);

            frame.ToWorldRect(-halfU, halfU, 0f, totalD, out float boundMinX, out float boundMaxX, out float boundMinZ, out float boundMaxZ);
            Rect storeBoundsXZ = new Rect(boundMinX, boundMinZ, boundMaxX - boundMinX, boundMaxZ - boundMinZ);
            InteriorZones.Add(storeBoundsXZ);

            Vector3 lightPos = frame.ToWorld(0f, 6.2f, totalD * 0.48f);
            CreateStorePointLight($"{storeName}_StoreLight", lightPos, profile.PointLightColor, range: 26f, intensity: profile.LightIntensity);

            Vector3 doorPos = frame.ToWorld(0f, 0f, 0f);
            Vector3 chestPos = frame.ToWorld(0f, 0f, baseD - 3.2f);
            List<Vector3> bonusChests = isGated ? new List<Vector3>(2) : null;
            float latBonus = Mathf.Clamp(halfU - 2.8f, 2.0f, 4.0f);

            if (shape == StoreShapeType.LShape)
            {
                // 1. L-SHAPED CORNER / BACKROOM STORE: main sales floor + deeper L-shaped stockroom alcove!
                float mainD = Mathf.Max(10.6f, baseD * 0.65f);
                float lSign = rng.Next(0, 2) == 0 ? 1f : -1f;
                float uCut = -lSign * (halfU * 0.08f);
                float lMinU = Mathf.Min(uCut, lSign * halfU);
                float lMaxU = Mathf.Max(uCut, lSign * halfU);
                float shortMinU = lSign > 0f ? -halfU : uCut;
                float shortMaxU = lSign > 0f ? uCut : halfU;
                float doorW = 6.2f;

                // Floors: main sales floor + L-backroom extension floor
                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, 0.25f, mainD - 0.2f, profile, archetype);
                BuildFrameFloor($"StoreFloorLWing_{storeNum}", frame, lMinU + 0.25f, lMaxU - 0.25f, mainD - 0.5f, totalD - 0.25f, profile, archetype);

                // Front wall + doorway + storefront facade/sign (all registered in StoreOccluders!)
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                BuildStoreFrontFacadeAndDoor(frame, storeId, storeName, storeBoundsXZ, -halfU, halfU, 0f, doorW, h, t, alongZ, profile, isGated);

                // Outer walls forming the true L-shaped footprint
                if (lSign > 0f)
                {
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, halfU - t, halfU, 0f, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -halfU + t, 0f, mainD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, uCut + t, mainD - t, mainD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, uCut, uCut + t, mainD - t, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    // Partial stockroom archway stub on the outer L-wall (leaves >= 4.6u passage into backroom!)
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, halfU - 2.3f, halfU, mainD - t, mainD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                }
                else
                {
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -halfU + t, 0f, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, halfU - t, halfU, 0f, mainD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, uCut - t, halfU, mainD - t, mainD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, uCut - t, uCut, mainD - t, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -halfU + 2.3f, mainD - t, mainD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                }
                AddFrameWallBox(frame, storeId, storeBoundsXZ, lMinU, lMaxU, totalD - t, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);

                // Free-standing interiors with >= 2.6u walkable aisles:
                // Gondola on L-wing side of main sales floor + checkout counter & cash register on shorter-side back!
                BuildFreeStandingGondolaShelf(frame, lSign * (halfU * 0.36f), mainD * 0.48f, 1.15f, Mathf.Min(4.0f, mainD * 0.38f), theme);
                float shortMidU = (shortMinU + shortMaxU) * 0.5f;
                BuildCheckoutCounterWithRegister(frame, shortMidU, mainD - 2.25f, Mathf.Min(3.4f, (shortMaxU - shortMinU) - 2.4f), theme, faceCorridor: true);
                // Stockroom themed display/pallet tucked neatly inside L-backroom opposite the chest
                float lMidU = (lMinU + lMaxU) * 0.5f;
                BuildFreeStandingGondolaShelf(frame, lMidU, mainD + (totalD - mainD) * 0.38f, 1.05f, Mathf.Min(3.2f, (totalD - mainD) * 0.42f), theme);

                // Hidden chest spot inside the L-shaped backroom alcove!
                chestPos = frame.ToWorld(lMidU, 0f, totalD - 2.4f);
                if (isGated)
                {
                    bonusChests.Add(frame.ToWorld(shortMidU, 0f, mainD * 0.34f));
                    bonusChests.Add(frame.ToWorld(lMidU + lSign * 1.4f, 0f, mainD + 1.8f));
                }
            }
            else if (shape == StoreShapeType.RecessedEntry)
            {
                // 2. RECESSED-ENTRY SHOWCASE STORE: recessed glass vestibule flanked by stepped window display bays!
                float recessD = 3.1f;
                float vestHalfU = Mathf.Clamp(halfU * 0.42f, 3.1f, 3.85f);
                float doorW = Mathf.Min(5.8f, vestHalfU * 2f - 0.55f);

                // Main interior floor + front display bay floors + vestibule entry mat
                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, recessD + 0.2f, baseD - 0.25f, profile, archetype);
                BuildFrameFloor($"StoreFloorBayL_{storeNum}", frame, -halfU + 0.25f, -vestHalfU - 0.1f, 0.25f, recessD + 0.3f, profile, archetype);
                BuildFrameFloor($"StoreFloorBayR_{storeNum}", frame, vestHalfU + 0.1f, halfU - 0.25f, 0.25f, recessD + 0.3f, profile, archetype);
                CreateFrameLocalBox("VestibuleWelcomeMat", frame, 0f, 0.04f, recessD * 0.5f, vestHalfU * 1.75f, 0.04f, recessD - 0.35f, profile.AwningColor, smoothness: 0.30f);

                // Stepped front window-bay showcase walls (low masonry sill + translucent display glass + mullions, all in StoreOccluders!)
                Material winGlass = CreateGlassMaterial(new Color(0.72f, 0.90f, 1.00f, 0.30f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float bayU0 = side < 0 ? -halfU : vestHalfU;
                    float bayU1 = side < 0 ? -vestHalfU : halfU;
                    float bayMidU = (bayU0 + bayU1) * 0.5f;
                    float baySpan = bayU1 - bayU0;
                    // Front window sill wall + overhead fascia transom (keeps display window transparent!)
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, bayU0, bayU1, 0f, t, 0f, 1.15f, wallCol, isFacadeOrSign: true, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, bayU0, bayU1, 0f, t, 5.2f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                    var glassGo = CreateFrameLocalBox("ShowcaseGlass", frame, bayMidU, 3.15f, t * 0.5f, baySpan - 0.2f, 4.0f, 0.12f, new Color(0.72f, 0.90f, 1.0f, 0.30f));
                    glassGo.GetComponent<MeshRenderer>().sharedMaterial = winGlass;
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, glassGo, isFacadeOrSign: true, isSmallStore: true);
                    // Chrome window mullions
                    var mulGo = CreateFrameLocalBox("ShowcaseMullion", frame, bayMidU, 3.15f, t * 0.5f, 0.14f, 4.05f, 0.22f, chrome, 0f, 0.78f, 0.85f);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, mulGo, isFacadeOrSign: true, isSmallStore: true);
                    // Stepped vestibule return walls
                    float retU0 = side < 0 ? (-vestHalfU - t * 0.65f) : vestHalfU;
                    float retU1 = side < 0 ? -vestHalfU : (vestHalfU + t * 0.65f);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, retU0, retU1, 0f, recessD + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                    // Window display pedestal prop visible right behind the showcase glass!
                    CreateFrameLocalBox("WindowDisplayPedestal", frame, bayMidU, 0.52f, recessD * 0.52f, Mathf.Min(2.2f, baySpan - 1.2f), 1.04f, 1.25f, theme, 0.35f);
                }

                // Recessed doorway wall at v = recessD + outer side/back walls
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -vestHalfU, -doorW * 0.5f, recessD, recessD + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, vestHalfU, recessD, recessD + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -halfU + t, 0f, baseD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, halfU - t, halfU, 0f, baseD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, halfU, baseD - t, baseD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);

                // Overhead storefront sign/awning spanning front + shutter (if gated) at recessed door
                BuildStoreFrontFacadeAndDoor(frame, storeId, storeName, storeBoundsXZ, -halfU, halfU, recessD, doorW, h, t, alongZ, profile, isGated, facadeV: 0f);
                doorPos = frame.ToWorld(0f, 0f, recessD);

                // Walkable interior fixtures (>= 2.6u aisles): left gondola + right themed island + back checkout counter!
                float midRoomV = recessD + (baseD - recessD) * 0.44f;
                BuildFreeStandingGondolaShelf(frame, -halfU * 0.38f, midRoomV, 1.15f, Mathf.Min(4.0f, (baseD - recessD) * 0.36f), theme);
                BuildStoreThemedFreeStandingIsland(archetype, frame, halfU * 0.38f, midRoomV, profile);
                BuildCheckoutCounterWithRegister(frame, halfU * 0.30f, baseD - 2.35f, 3.0f, theme, faceCorridor: true);

                chestPos = frame.ToWorld(-halfU * 0.44f, 0f, baseD - 2.6f);
                if (isGated)
                {
                    bonusChests.Add(frame.ToWorld(0f, 0f, baseD - 3.6f));
                    bonusChests.Add(frame.ToWorld(halfU * 0.44f, 0f, recessD + 2.6f));
                }
            }
            else if (shape == StoreShapeType.WideFlagship)
            {
                // 3. WIDE OPEN-FRONT FLAGSHIP: extra-wide double-bay portal + central promotional island + twin checkout counters!
                float doorW = isGated
                    ? Mathf.Min(7.4f, frame.SpanU - 3.6f)
                    : Mathf.Clamp(frame.SpanU * 0.64f, 9.4f, 13.8f);

                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, 0.25f, baseD - 0.25f, profile, archetype);

                // Slim flanking front piers + side walls + back wall
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -halfU + t, 0f, baseD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, halfU - t, halfU, 0f, baseD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, halfU, baseD - t, baseD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);

                // Overhead transom beam & chrome portal mullions framing the extra-wide flagship opening
                var transom = CreateFrameLocalBox("FlagshipPortalBeam", frame, 0f, h - 0.55f, t * 0.5f, doorW + 0.2f, 1.10f, t * 0.9f, wallCol);
                var mullionL = CreateFrameLocalBox("FlagshipMullionL", frame, -doorW * 0.5f + 0.14f, h * 0.5f, t * 0.5f, 0.22f, h, 0.28f, chrome, 0f, 0.80f, 0.88f);
                var mullionR = CreateFrameLocalBox("FlagshipMullionR", frame, doorW * 0.5f - 0.14f, h * 0.5f, t * 0.5f, 0.22f, h, 0.28f, chrome, 0f, 0.80f, 0.88f);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, transom, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, mullionL, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, mullionR, isFacadeOrSign: true, isSmallStore: true);

                BuildStoreFrontFacadeAndDoor(frame, storeId, storeName, storeBoundsXZ, -halfU, halfU, 0f, doorW, h, t, alongZ, profile, isGated);

                // Central promotional store-themed free-standing island + TWIN checkout counters with cash registers!
                BuildStoreThemedFreeStandingIsland(archetype, frame, 0f, baseD * 0.44f, profile);
                float twinU = Mathf.Clamp(halfU * 0.48f, 3.2f, 5.2f);
                BuildCheckoutCounterWithRegister(frame, -twinU, baseD - 2.35f, 2.75f, theme, faceCorridor: true);
                BuildCheckoutCounterWithRegister(frame, twinU, baseD - 2.35f, 2.75f, theme, faceCorridor: true);

                chestPos = frame.ToWorld(0f, 0f, baseD - 2.7f);
                if (isGated)
                {
                    bonusChests.Add(frame.ToWorld(-latBonus, 0f, baseD * 0.44f));
                    bonusChests.Add(frame.ToWorld(latBonus, 0f, baseD * 0.44f));
                }
            }
            else // StoreShapeType.DeepAisle
            {
                // 4. DEEP SPLIT-AISLE SHOP: narrower storefront opening into a deeper 2-aisle layout + back checkout counter!
                float doorW = 5.4f;
                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, 0.25f, totalD - 0.25f, profile, archetype);

                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -halfU + t, 0f, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, halfU - t, halfU, 0f, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, halfU, totalD - t, totalD, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);

                BuildStoreFrontFacadeAndDoor(frame, storeId, storeName, storeBoundsXZ, -halfU, halfU, 0f, doorW, h, t, alongZ, profile, isGated);

                // Two parallel free-standing double-sided gondola shelves creating crisp >= 2.7u central & side aisles!
                float gondolaOffsetU = Mathf.Clamp(halfU * 0.36f, 2.65f, 3.65f);
                float gondolaLen = Mathf.Clamp(totalD * 0.38f, 4.2f, 6.4f);
                BuildFreeStandingGondolaShelf(frame, -gondolaOffsetU, totalD * 0.45f, 1.15f, gondolaLen, theme);
                BuildFreeStandingGondolaShelf(frame, gondolaOffsetU, totalD * 0.45f, 1.15f, gondolaLen, theme);
                // Rear checkout counter with chunky retro cash register at the back of the shop!
                BuildCheckoutCounterWithRegister(frame, halfU * 0.24f, totalD - 2.35f, 3.2f, theme, faceCorridor: true);

                chestPos = frame.ToWorld(-halfU * 0.46f, 0f, totalD - 2.6f);
                if (isGated)
                {
                    bonusChests.Add(frame.ToWorld(0f, 0f, totalD - 4.4f));
                    bonusChests.Add(frame.ToWorld(halfU * 0.48f, 0f, 3.4f));
                }
            }

            // Register slim overhead ceiling light strips in StoreOccluders so cut-away stores don't leave floating bars!
            BuildStoreCeilingLightStrips(boundMinX + t + 0.30f, boundMaxX - t - 0.30f, boundMinZ + t + 0.30f, boundMaxZ - t - 0.30f, h - 0.20f, profile.PointLightColor, isAnchor: false, occluderStoreId: storeId, occluderBoundsXZ: storeBoundsXZ);

            // Build unmistakable themed procedural wall-hugged props inside the base sales zone
            BuildStorePersonalityProps(archetype, slot.MinX, slot.MaxX, slot.MinZ, slot.MaxZ, slot.DoorSide, profile);

            Stores.Add(new StoreRoomInfo
            {
                StoreId = storeId,
                StoreName = storeName,
                Archetype = archetype,
                Shape = shape,
                BoundsXZ = storeBoundsXZ,
                ChestPosition = chestPos,
                DoorwayPosition = doorPos,
                ThemeColor = theme,
                FloorLevel = 1,
                LightStyle = lightStyle,
                IsGatedStore = isGated,
                BonusChestPositions = bonusChests
            });
        }

        private void BuildFrameFloor(
            string floorName,
            StoreFrame frame,
            float u0, float u1,
            float v0, float v1,
            StorePersonalityProfile profile,
            StoreArchetype archetype)
        {
            frame.ToWorldRect(u0, u1, v0, v1, out float wx0, out float wx1, out float wz0, out float wz1);
            CreateFloorBox(floorName,
                new Vector3((wx0 + wx1) * 0.5f, 0.03f, (wz0 + wz1) * 0.5f),
                new Vector3(Mathf.Max(0.5f, wx1 - wx0), 0.04f, Mathf.Max(0.5f, wz1 - wz0)),
                profile.FloorColor, profile.PointLightColor,
                smoothness: profile.FloorSmoothness, tileScale: profile.TileScale,
                ceilingStripIntensity: archetype == StoreArchetype.Arcade ? 0.35f : 0.72f,
                groutColor: profile.GroutColor);
        }

        private void BuildStoreFrontFacadeAndDoor(
            StoreFrame frame,
            string storeId,
            string storeName,
            Rect storeBoundsXZ,
            float uMin, float uMax,
            float doorV,
            float doorW,
            float h,
            float t,
            bool alongZ,
            StorePersonalityProfile profile,
            bool isGated,
            float facadeV = 0f)
        {
            float span = uMax - uMin;
            float uMid = (uMin + uMax) * 0.5f;
            Color chrome = new Color(0.76f, 0.80f, 0.86f);

            // Slim vertical chrome doorframe mullions flanking the store entrance (registered in StoreOccluders!)
            var jambL = CreateFrameLocalBox("StoreDoorMullionL", frame, -doorW * 0.5f, h * 0.5f, doorV + t * 0.5f, 0.16f, h, t * 0.92f, chrome, 0f, 0.78f, 0.84f);
            var jambR = CreateFrameLocalBox("StoreDoorMullionR", frame, doorW * 0.5f, h * 0.5f, doorV + t * 0.5f, 0.16f, h, t * 0.92f, chrome, 0f, 0.78f, 0.84f);
            RegisterStoreVisualOccluder(storeId, storeBoundsXZ, jambL, isFacadeOrSign: true, isSmallStore: true);
            RegisterStoreVisualOccluder(storeId, storeBoundsXZ, jambR, isFacadeOrSign: true, isSmallStore: true);

            if (isGated)
            {
                Vector3 headerCenter = frame.ToWorld(uMid, h + 0.52f, facadeV - 0.14f);
                BuildGatedHazardHeader(headerCenter, span - 0.6f, alongZ, storeId, storeBoundsXZ);
                frame.ToWorldRect(-doorW * 0.5f, doorW * 0.5f, doorV, doorV + t, out float sx0, out float sx1, out float sz0, out float sz1);
                BuildSecurityShutter(storeName, sx0, sx1, sz0, sz1, h, alongZ);
            }
            else
            {
                var signGo = CreateFrameLocalBox("StoreNeonSign", frame, uMid, h + 0.56f, facadeV - 0.12f, span - 0.7f, 0.96f, 0.46f, profile.ThemeColor, emissiveStrength: 0.90f);
                var awningGo = CreateFrameLocalBox("StoreAwningTrim", frame, uMid, h - 0.24f, facadeV - 0.42f, span - 0.4f, 0.34f, 0.95f, profile.AwningColor, emissiveStrength: 0.25f);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, signGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, awningGo, isFacadeOrSign: true, isSmallStore: true);
            }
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

        private void BuildGatedHazardHeader(Vector3 center, float span, bool alongZ, string occluderStoreId = null, Rect? occluderBoundsXZ = null)
        {
            // Dark gunmetal backing signboard
            Vector3 backScale = alongZ ? new Vector3(0.46f, 1.02f, span) : new Vector3(span, 1.02f, 0.46f);
            var backGo = CreateBox("GatedHeaderBacking", center, backScale, HazardBlackColor, smoothness: 0.42f, metallic: 0.55f);

            // Top & bottom glowing amber hazard rails
            Vector3 railScale = alongZ ? new Vector3(0.52f, 0.18f, span + 0.08f) : new Vector3(span + 0.08f, 0.18f, 0.52f);
            var topGo = CreateBox("GatedHeaderTopRail", center + Vector3.up * 0.42f, railScale, HazardAmberColor, emissiveStrength: 1.05f, smoothness: 0.50f);
            var botGo = CreateBox("GatedHeaderBotRail", center - Vector3.up * 0.42f, railScale, HazardAmberColor, emissiveStrength: 1.05f, smoothness: 0.50f);

            StoreOccluderPiece occ = null;
            if (!string.IsNullOrEmpty(occluderStoreId) && occluderBoundsXZ.HasValue)
            {
                occ = new StoreOccluderPiece
                {
                    StoreId = occluderStoreId,
                    Label = $"{occluderStoreId}_GatedHeader",
                    WorldBounds = new Bounds(center, new Vector3(
                        alongZ ? 0.6f : span + 0.2f, 1.15f, alongZ ? span + 0.2f : 0.6f)),
                    StoreBoundsXZ = occluderBoundsXZ.Value,
                    IsFacadeOrSign = true,
                    IsSmallStore = true
                };
                var m0 = backGo.GetComponent<MeshRenderer>(); if (m0 != null) occ.Renderers.Add(m0);
                var m1 = topGo.GetComponent<MeshRenderer>(); if (m1 != null) occ.Renderers.Add(m1);
                var m2 = botGo.GetComponent<MeshRenderer>(); if (m2 != null) occ.Renderers.Add(m2);
            }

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
                var stGo = CreateBox("GatedHazardBlock", stripePos, stripeScale, HazardAmberColor, emissiveStrength: 0.90f, smoothness: 0.45f);
                if (occ != null)
                {
                    var ms = stGo.GetComponent<MeshRenderer>();
                    if (ms != null) occ.Renderers.Add(ms);
                }
            }

            if (occ != null) StoreOccluders.Add(occ);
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

        private void BuildStoreCeilingLightStrips(
            float innerMinX, float innerMaxX, float innerMinZ, float innerMaxZ,
            float stripY, Color lightColor, bool isAnchor,
            string occluderStoreId = null, Rect? occluderBoundsXZ = null)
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
            var gL = CreateBox("StoreCeilingStripL", new Vector3(innerMinX + barW * 0.5f, stripY, midZ), new Vector3(barW, barH, spanZ), lightColor, glow);
            var gR = CreateBox("StoreCeilingStripR", new Vector3(innerMaxX - barW * 0.5f, stripY, midZ), new Vector3(barW, barH, spanZ), lightColor, glow);
            var gB = CreateBox("StoreCeilingStripB", new Vector3(midX, stripY, innerMinZ + barW * 0.5f), new Vector3(spanX, barH, barW), lightColor, glow);
            var gF = CreateBox("StoreCeilingStripF", new Vector3(midX, stripY, innerMaxZ - barW * 0.5f), new Vector3(spanX, barH, barW), lightColor, glow);
            GameObject gC = null;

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
                    gC = CreateBox("StoreCeilingCenterStrip", new Vector3(midX, stripY, midZ), new Vector3(spanX * 0.72f, barH, barW), lightColor, glow);
                else
                    gC = CreateBox("StoreCeilingCenterStrip", new Vector3(midX, stripY, midZ), new Vector3(barW, barH, spanZ * 0.72f), lightColor, glow);
            }

            if (!string.IsNullOrEmpty(occluderStoreId) && occluderBoundsXZ.HasValue)
            {
                var occ = new StoreOccluderPiece
                {
                    StoreId = occluderStoreId,
                    Label = $"{occluderStoreId}_CeilingStrips",
                    WorldBounds = new Bounds(new Vector3(midX, stripY, midZ), new Vector3(spanX, barH + 0.2f, spanZ)),
                    StoreBoundsXZ = occluderBoundsXZ.Value,
                    IsFacadeOrSign = true,
                    IsSmallStore = !isAnchor
                };
                var mL = gL.GetComponent<MeshRenderer>(); if (mL != null) occ.Renderers.Add(mL);
                var mR = gR.GetComponent<MeshRenderer>(); if (mR != null) occ.Renderers.Add(mR);
                var mB = gB.GetComponent<MeshRenderer>(); if (mB != null) occ.Renderers.Add(mB);
                var mF = gF.GetComponent<MeshRenderer>(); if (mF != null) occ.Renderers.Add(mF);
                if (gC != null) { var mC = gC.GetComponent<MeshRenderer>(); if (mC != null) occ.Renderers.Add(mC); }
                StoreOccluders.Add(occ);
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

            // 3. Final indoor footprint safety clamp so player/Segway can never leave the mall bounds across any layout
            float maxIndoor = HalfExtent - 1.5f - radius;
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
            Rect boundsXZ = new Rect(minX, minZ, spanX, spanZ);
            InteriorZones.Add(boundsXZ);
            const string fcStoreId = "foodcourt_1f";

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
            BuildStoreCeilingLightStrips(minX + t + 0.30f, maxX - t - 0.30f, minZ + t + 0.30f, maxZ - t - 0.30f, h - 0.20f, WarmWhiteLightColor, isAnchor: false, occluderStoreId: fcStoreId, occluderBoundsXZ: boundsXZ);

            // Wide open archway on doorSide (no shutter, no loot chests, no risk shrines!)
            bool doorAlongZ = (doorSide == 0 || doorSide == 1);
            float frontSpan = doorAlongZ ? spanZ : spanX;
            float archW = Mathf.Clamp(frontSpan - 2.6f, 7.2f, 11.2f);

            if (doorSide == 0)
            {
                AddStoreWallBox(fcStoreId, boundsXZ, minX, minX + t, minZ, midZ - archW * 0.5f, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, minX + t, midZ + archW * 0.5f, maxZ, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, maxX, minZ, minZ + t, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                var s1 = CreateBox("FoodCourtSign1F", new Vector3(minX - 0.14f, h + 0.56f, midZ), new Vector3(0.48f, 1.05f, spanZ - 0.6f), foodSignGreen, 1.05f);
                var s2 = CreateBox("FoodCourtTrim1F", new Vector3(minX - 0.16f, h + 0.02f, midZ), new Vector3(0.50f, 0.24f, spanZ - 0.4f), foodSignAmber, 0.85f);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s1, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s2, isFacadeOrSign: true, isSmallStore: true);
                BuildFoodCourtCounter(new Vector3(maxX - t - 0.65f, 0f, midZ), new Vector3(1.10f, 1.02f, spanZ - 3.2f), alongZ: true);
            }
            else if (doorSide == 1)
            {
                AddStoreWallBox(fcStoreId, boundsXZ, maxX - t, maxX, minZ, midZ - archW * 0.5f, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, maxX - t, maxX, midZ + archW * 0.5f, maxZ, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, minX + t, minZ, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, maxX, minZ, minZ + t, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                var s1 = CreateBox("FoodCourtSign1F", new Vector3(maxX + 0.14f, h + 0.56f, midZ), new Vector3(0.48f, 1.05f, spanZ - 0.6f), foodSignGreen, 1.05f);
                var s2 = CreateBox("FoodCourtTrim1F", new Vector3(maxX + 0.16f, h + 0.02f, midZ), new Vector3(0.50f, 0.24f, spanZ - 0.4f), foodSignAmber, 0.85f);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s1, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s2, isFacadeOrSign: true, isSmallStore: true);
                BuildFoodCourtCounter(new Vector3(minX + t + 0.65f, 0f, midZ), new Vector3(1.10f, 1.02f, spanZ - 3.2f), alongZ: true);
            }
            else if (doorSide == 2)
            {
                AddStoreWallBox(fcStoreId, boundsXZ, minX, midX - archW * 0.5f, minZ, minZ + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, midX + archW * 0.5f, maxX, minZ, minZ + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, maxX, maxZ - t, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, minX + t, minZ, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                var s1 = CreateBox("FoodCourtSign1F", new Vector3(midX, h + 0.56f, minZ - 0.14f), new Vector3(spanX - 0.6f, 1.05f, 0.48f), foodSignGreen, 1.05f);
                var s2 = CreateBox("FoodCourtTrim1F", new Vector3(midX, h + 0.02f, minZ - 0.16f), new Vector3(spanX - 0.4f, 0.24f, 0.50f), foodSignAmber, 0.85f);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s1, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s2, isFacadeOrSign: true, isSmallStore: true);
                BuildFoodCourtCounter(new Vector3(midX, 0f, maxZ - t - 0.65f), new Vector3(spanX - 3.2f, 1.02f, 1.10f), alongZ: false);
            }
            else
            {
                AddStoreWallBox(fcStoreId, boundsXZ, minX, midX - archW * 0.5f, maxZ - t, maxZ, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, midX + archW * 0.5f, maxX, maxZ - t, maxZ, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, maxX, minZ, minZ + t, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, minX, minX + t, minZ, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                AddStoreWallBox(fcStoreId, boundsXZ, maxX - t, maxX, minZ, maxZ, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: true);
                var s1 = CreateBox("FoodCourtSign1F", new Vector3(midX, h + 0.56f, maxZ + 0.14f), new Vector3(spanX - 0.6f, 1.05f, 0.48f), foodSignGreen, 1.05f);
                var s2 = CreateBox("FoodCourtTrim1F", new Vector3(midX, h + 0.02f, maxZ + 0.16f), new Vector3(spanX - 0.4f, 0.24f, 0.50f), foodSignAmber, 0.85f);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s1, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(fcStoreId, boundsXZ, s2, isFacadeOrSign: true, isSmallStore: true);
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

        private void BuildCrossPlanters(float northLen, float southLen, float eastLen, float westLen)
        {
            // Low Hoppable Mall Planters/Benches (MinY = 0f, MaxY = 0.78f) spaced along each wing's actual length
            float[] stops = { 54f, 102f, 146f };
            for (int i = 0; i < stops.Length; i++)
            {
                float d = stops[i];
                if (d < northLen - 20f) BuildPlanterBench(new Vector3(0f, 0f, d), alongZ: true);
                if (d < southLen - 20f) BuildPlanterBench(new Vector3(0f, 0f, -d), alongZ: true);
                if (d < eastLen - 20f)  BuildPlanterBench(new Vector3(d, 0f, 0f), alongZ: false);
                if (d < westLen - 20f)  BuildPlanterBench(new Vector3(-d, 0f, 0f), alongZ: false);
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

        // --- Dynamic Camera Zone & Zero-Occlusion Sightline Helpers (spec 014 / spec 017) ---

        public bool IsPointInsideMallInterior(float x, float z, float margin = 0f)
        {
            for (int i = 0; i < InteriorZones.Count; i++)
            {
                var r = InteriorZones[i];
                if (x >= r.xMin - margin && x <= r.xMax + margin &&
                    z >= r.yMin - margin && z <= r.yMax + margin)
                    return true;
            }
            return false;
        }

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
                if (w.IsLowObstacle || w.IsRailing || w.IsCutawayWall) continue;
                if (w.MaxY <= w.MinY) continue;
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
            UpdateSightlineOcclusion(
                camPos, playerPos, playerOnFloor1, dt,
                out occludedEscalators, out occludedDeckPieces, out _, null);
        }

        public void UpdateSightlineOcclusion(
            Vector3 camPos,
            Vector3 playerPos,
            bool playerOnFloor1,
            float dt,
            out int occludedEscalators,
            out int occludedDeckPieces,
            out int occludedStores,
            List<string> occludedStoreIds = null)
        {
            occludedEscalators = 0;
            occludedDeckPieces = 0;
            occludedStores = 0;
            _occludedStoreIdSet.Clear();

            Vector3 pHead = playerPos + Vector3.up * 1.15f;
            Vector3 pFeet = playerPos + Vector3.up * 0.35f;

            Vector3 camToPlayerFlat = new Vector3(playerPos.x - camPos.x, 0f, playerPos.z - camPos.z);
            float camToPlayerDistSq = camToPlayerFlat.sqrMagnitude;
            Vector3 camRightFlat = camToPlayerDistSq > 0.001f
                ? new Vector3(-camToPlayerFlat.z, 0f, camToPlayerFlat.x).normalized
                : Vector3.right;
            Vector3 pShoulderL = pHead - camRightFlat * 0.65f;
            Vector3 pShoulderR = pHead + camRightFlat * 0.65f;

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

            // 3. Store Obstruction Cutaway (spec 017): dynamically hide store structural walls, mullions, awnings & overhead signs
            //    intersecting camera->player sightline OR when player is inside/behind a smaller store!
            //    Floors, free-standing shelves, checkout counters, cash registers, shutters, chests & zombies stay 100% visible!
            Vector3 toCamFlat = -camToPlayerFlat;
            for (int i = 0; i < StoreOccluders.Count; i++)
            {
                var piece = StoreOccluders[i];
                bool hideNow = false;

                // (a) Direct camera->player sightline intersection (head, feet, left/right shoulders)
                Vector3 pad = new Vector3(0.35f, 0.25f, 0.35f);
                Vector3 bMin = piece.WorldBounds.min - pad;
                Vector3 bMax = piece.WorldBounds.max + pad;
                if ((SegmentIntersectsAABB(camPos, pHead, bMin, bMax, out float tHead) && tHead > 0.01f && tHead < 0.99f) ||
                    (SegmentIntersectsAABB(camPos, pFeet, bMin, bMax, out float tFeet) && tFeet > 0.01f && tFeet < 0.99f) ||
                    (SegmentIntersectsAABB(camPos, pShoulderL, bMin, bMax, out float tL) && tL > 0.01f && tL < 0.99f) ||
                    (SegmentIntersectsAABB(camPos, pShoulderR, bMin, bMax, out float tR) && tR > 0.01f && tR < 0.99f))
                {
                    hideNow = true;
                }
                else if (playerOnFloor1 && piece.IsSmallStore)
                {
                    Rect sb = piece.StoreBoundsXZ;
                    bool playerInOrAtStore =
                        playerPos.x >= sb.xMin - 1.25f && playerPos.x <= sb.xMax + 1.25f &&
                        playerPos.z >= sb.yMin - 1.25f && playerPos.z <= sb.yMax + 1.25f;

                    if (playerInOrAtStore)
                    {
                        // Player is inside this small store: always cut away facade/signs & camera-side walls!
                        Vector3 toPieceFlat = new Vector3(piece.WorldBounds.center.x - playerPos.x, 0f, piece.WorldBounds.center.z - playerPos.z);
                        if (piece.IsFacadeOrSign || Vector3.Dot(toPieceFlat, toCamFlat) > -0.75f)
                        {
                            hideNow = true;
                        }
                    }
                    else
                    {
                        // Player is directly behind this small store relative to the camera: check XZ sightline vs store box!
                        Vector3 storeMin3 = new Vector3(sb.xMin - 0.45f, -1f, sb.yMin - 0.45f);
                        Vector3 storeMax3 = new Vector3(sb.xMax + 0.45f, 12f, sb.yMax + 0.45f);
                        if (SegmentIntersectsAABB(
                            new Vector3(camPos.x, 1f, camPos.z),
                            new Vector3(playerPos.x, 1f, playerPos.z),
                            storeMin3, storeMax3, out float tStore) && tStore > 0.02f && tStore < 0.96f)
                        {
                            hideNow = true;
                        }
                    }
                }

                if (hideNow)
                {
                    piece.KeepHiddenTimer = 0.12f;
                }
                else if (piece.KeepHiddenTimer > 0f)
                {
                    piece.KeepHiddenTimer = Mathf.Max(0f, piece.KeepHiddenTimer - dt);
                }

                bool shouldHide = piece.KeepHiddenTimer > 0f;
                piece.CurrentlyOccluding = shouldHide;
                if (shouldHide && !string.IsNullOrEmpty(piece.StoreId))
                {
                    if (_occludedStoreIdSet.Add(piece.StoreId) && occludedStoreIds != null)
                        occludedStoreIds.Add(piece.StoreId);
                }
                SetStorePieceRenderersVisible(piece, !shouldHide);
            }

            occludedStores = _occludedStoreIdSet.Count;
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

        private static void SetStorePieceRenderersVisible(StoreOccluderPiece piece, bool visible)
        {
            for (int i = 0; i < piece.Renderers.Count; i++)
            {
                var mr = piece.Renderers[i];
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

