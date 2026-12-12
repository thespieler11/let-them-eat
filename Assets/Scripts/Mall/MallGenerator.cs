using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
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
        /// <summary>0=+X, 1=-X, 2=+Z, 3=-Z ascending direction; -1 = flat upper floor slab or mid-stair landing</summary>
        public int AscendDir;
        public bool IsStairLanding;

        public bool SampleHeight(float x, float z, float currentY, out float y, out Vector3 slopeNormal)
        {
            y = 0f;
            slopeNormal = Vector3.up;
            if (x < MinX || x > MaxX || z < MinZ || z > MaxZ) return false;
            if (AscendDir < 0)
            {
                // Upper 2nd-story floor deck or flat mid-level stair landing: only land on it if near or above height!
                float stepTol = IsStairLanding ? 1.65f : 1.35f;
                if (currentY + stepTol < HighY) return false;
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
            if (currentY + 1.65f < sample) return false;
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
        Restroom,
        ShoeStore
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
        public AnchorTheme AnchorThemeKind;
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

    /// <summary>
    /// Player-breakable commercial plate-glass storefront display window (Spec 022).
    /// Zombies CANNOT damage or break storefront glass; player gunfire, explosives, melee,
    /// sliding, or Segway ramming shatters the pane into sparkling shards and opens a walkable shortcut!
    /// </summary>
    public class StorefrontWindow
    {
        public int Id;
        public string StoreId;
        public string StoreName;
        public float MinX, MaxX, MinZ, MaxZ;
        public Vector3 Center;
        public Vector3 OutwardNormal;
        public float Hp;
        public float MaxHp;
        public bool Broken;
        public int WallIndex;
        public GameObject GlassVisualRoot;
        public List<MeshRenderer> GlassRenderers;
        public float HitFlash;
    }

    public class GlassDoorInfo
    {
        public string DoorName;
        public Vector3 DoorCenter;
        public Vector3 InwardNormal;
        public Vector3 VestibuleCenter;
        public Vector3 InsideDropPos;
        public float DoorWidth = 34.0f;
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
        public bool IsCircular;
        public Vector3 Center;
        public float Radius;
        public List<Vector3> FoodPositions;
    }

    public struct CircularRotunda
    {
        public string Id;
        public RotundaType Type;
        public Vector3 Center;
        public float Radius;
        public float InnerWellRadius;
        public float WallHeight;
        public bool HasFoodCourt;
    }

    public class PhysicsProp
    {
        public int Id;
        public PhysicsPropKind Kind;
        public Vector3 Position;
        public Vector3 BasePosition;
        public Vector3 ForwardDir = Vector3.forward;
        public Vector3 Velocity;
        public Quaternion Orientation;
        public Vector3 AngularVelocity; // degrees/sec
        public float Mass;
        public float Radius;
        public float HalfHeight;
        public float FloorY;
        public bool Flipped;
        public bool IsStaticAnchor;
        public bool Destroyed;
        public float Hp;
        public float MaxHp;
        public float RattleTimer;
        public float DispenseCooldown;
        public int CansRemaining;
        public Color AccentColor = Color.white;
        public Transform Root;
        public Transform LidPivot;
        public GameObject BreakableVisualRoot;
        public float TrashPuffCooldown;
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

    public enum PropaneTankState
    {
        Intact = 0,
        Hissing = 1,
        Detonated = 2
    }

    public class PropaneTankInfo
    {
        public int Id;
        public Vector3 Position;
        public float Hp;
        public float MaxHp;
        public PropaneTankState State;
        public float HissTimer;
        public float HitFlashTimer;
        public GameObject VisualRoot;
        public MeshRenderer BodyRenderer;
        public MeshRenderer DomeRenderer;
        public MeshRenderer BandRenderer;
        public GameObject ScorchVisual;
        public Color BaseBodyColor;
    }

    /// <summary>
    /// Procedurally generates a Mega-Scale 2-STORY Mall (HalfExtent = 250, Floor2Y = 14.5, 34u corridors/doors)
    /// across 3 flexible procedural mall archetypes (LongSpine, HMall, AsymCross) with:
    /// - Floor 1: Extruded pillowed medium-gloss white ceramic tile Grand Court Atrium + wide concourses
    ///   + Large Circular Rotunda Rooms (ShopRotunda & FoodCourtRotunda, R=24.5-25.5) + Bathrooms + Vending Nooks!
    /// - Physically attached Security / Control Room off the Grand Court perimeter with a heavy PATROL door.
    /// - Pitch-black outside void skirts/back-caps with light-tight daytime parking lot backdrops behind all 4 34u glass doors.
    /// - Airtight walkable interior containment (IsInsidePlayableMall / ClampPlayerToWalkableInterior).
    /// - Floor 2 (Y = 14.5): Grand Court mezzanine + 5.2u corridor-perimeter balcony catwalks + curved circular
    ///   rotunda 2F ring balconies lined with hoppable 0.92u glass railings + secondary outer-edge escalators!
    /// </summary>
    public class MallGenerator : MonoBehaviour
    {
        public const float SecondFloorY = 14.5f;
        public const float DefaultShutterMaxHp = 360f;
        public const float DefaultStorefrontWindowHp = 30f;
        public const int MaxPhysicsProps = 96;
        public const float DefaultWalkway2FWidth = 13.0f;
        public const float DefaultRotunda2FBalconyWidth = 12.5f;
        public const float DefaultMezOuter = 50.0f;
        public const float DefaultStaircaseWidth = 13.0f;

        // Wave K (Spec 036 / T-039): Propane Grill Tanks, Retro 90s Mall Jukebox & Exterior Containment constants
        public const int PropaneTankMinCount = 4;
        public const int PropaneTankMaxCount = 6;
        public const float PropaneTriggerHp = 35f;
        public const float PropaneHissDuration = 0.35f;
        public const float PropaneBlastRadius = 7.5f;
        public const float PropaneBaseBlastDamage = 160f;
        public const float PropaneChainReactionDelay = 0.22f;
        public const float PropanePlayerSelfNudgeRadius = 3.2f;
        public const float PropanePlayerSelfNudgeMaxDamage = 10f;
        public const float JukeboxInteractRadius = 3.6f;
        public const float ExteriorPlayerThresholdInset = 0.85f;
        public const int MinExteriorCarsCount = 12;

        public int Seed { get; private set; }
        public StageBiomeConfig ActiveBiome { get; private set; }
        public MallBiomeType BiomeType => ActiveBiome != null ? ActiveBiome.biomeType : MallBiomeType.ClassicMall;
        public int StageIndex => ActiveBiome != null ? ActiveBiome.stageIndex : 1;
        public float CurrentShutterMaxHp => ActiveBiome != null ? ActiveBiome.shutterMaxHp : DefaultShutterMaxHp;
        public MallLayoutType LayoutType { get; private set; } = MallLayoutType.LongSpine;
        public StoreShapeCounts ShapeCounts { get; private set; }
        public int BathroomCount => Bathrooms.Count;
        public int RotundaCount => Rotundas.Count;
        public int PhysicsPropCount => PhysicsProps.Count;
        public int DestructiblePropCount
        {
            get
            {
                int active = 0;
                for (int i = 0; i < PhysicsProps.Count; i++)
                {
                    if (!PhysicsProps[i].Destroyed) active++;
                }
                return active;
            }
        }
        public int Floor2WalkwayCount { get; private set; }
        public bool TerrazzoMaterialsUsed { get; private set; }
        public bool WoodPlankMaterialsUsed { get; private set; }
        public int SkylightArchCount { get; private set; }
        public int ChandelierCount { get; private set; }
        public int KioskCount { get; private set; }
        public int DirectoryCount { get; private set; }
        public int PlanterCount { get; private set; }
        public int StairLedCount { get; private set; }
        public int PayphoneCount { get; private set; }
        public int PromoBannerCount { get; private set; }
        public int CurvedBenchCount { get; private set; }
        public int TwinBinCount { get; private set; }
        public bool CeramicTilesPreserved { get; private set; }
        public MallAtmosphereController Atmosphere { get; private set; }
        public Transform MallRootTransform => _mallRoot != null ? _mallRoot.transform : transform;
        public MallScaleConfig ScaleConfig { get; private set; } = new MallScaleConfig();
        public float HalfExtent { get; private set; } = 250f;
        public float CorridorLength { get; private set; } = 224f;
        public float Floor2Y { get; private set; } = 14.5f;
        public float WellHalf { get; private set; } = 25.0f;
        public float MezOuter { get; private set; } = DefaultMezOuter;
        public float WingHalfW { get; private set; } = 17.0f;
        public float Walkway2FWidth { get; private set; } = DefaultWalkway2FWidth;
        public float Rotunda2FBalconyWidth { get; private set; } = DefaultRotunda2FBalconyWidth;
        public float StaircaseWidth { get; private set; } = DefaultStaircaseWidth;
        public bool StaircaseHasLandings { get; private set; } = true;

        public readonly List<WallBox> Walls = new List<WallBox>();
        public readonly List<WallBox> PlayerOnlyWalls = new List<WallBox>();
        public readonly List<RampVolume> Ramps = new List<RampVolume>();
        public readonly List<StoreRoomInfo> Stores = new List<StoreRoomInfo>();
        public readonly List<AnchorTheme> SpawnedAnchorThemes = new List<AnchorTheme>();
        public readonly List<Vector3> FloodedPuddleCenters = new List<Vector3>();
        public readonly List<Vector3> SkylightArchCenters = new List<Vector3>();
        public readonly List<BathroomZone> Bathrooms = new List<BathroomZone>();
        public readonly List<CircularRotunda> Rotundas = new List<CircularRotunda>();
        public readonly List<PhysicsProp> PhysicsProps = new List<PhysicsProp>();
        public readonly List<StoreShutterInfo> Shutters = new List<StoreShutterInfo>();
        public readonly List<StorefrontWindow> StorefrontWindows = new List<StorefrontWindow>();
        public readonly List<GlassDoorInfo> GlassDoors = new List<GlassDoorInfo>();
        public readonly List<FoodCourtZone> FoodCourts = new List<FoodCourtZone>();
        public readonly List<PropaneTankInfo> PropaneTanks = new List<PropaneTankInfo>();
        public int PropaneDetonationsCount { get; private set; }
        public int ExteriorCarsCount { get; private set; }
        public int ExteriorLightPolesCount { get; private set; }

        public bool HasJukebox { get; private set; }
        public Vector3 JukeboxPosition { get; private set; }
        private Transform _jukeboxRoot;
        private readonly List<MeshRenderer> _jukeboxNeonRenderers = new List<MeshRenderer>();
        private MeshRenderer _jukeboxWindowRenderer;
        private float _jukeboxPulseTimer;
        private float _jukeboxShotCooldown;
        private int _jukeboxColorThemeIndex;

        private struct JukeboxMusicNote
        {
            public bool Active;
            public Transform Transform;
            public Vector3 Velocity;
            public float Life;
            public float MaxLife;
        }
        private readonly List<JukeboxMusicNote> _jukeboxNotes = new List<JukeboxMusicNote>();

        public int PropaneIntactCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < PropaneTanks.Count; i++)
                    if (PropaneTanks[i].State == PropaneTankState.Intact) count++;
                return count;
            }
        }

        public readonly List<Vector3> ZombieSpawnPoints = new List<Vector3>();
        public readonly List<Vector3> Floor2SpawnPoints = new List<Vector3>();
        public readonly List<SegwaySpawnPoint> SegwaySpawnPoints = new List<SegwaySpawnPoint>();
        public readonly List<OccluderGroup> EscalatorOccluders = new List<OccluderGroup>();
        public readonly List<OccluderGroup> UpperFloorOccluders = new List<OccluderGroup>();
        public readonly List<StoreOccluderPiece> StoreOccluders = new List<StoreOccluderPiece>();
        public readonly List<Rect> InteriorZones = new List<Rect>();
        public readonly List<Rect> WalkableRectZones = new List<Rect>();
        public readonly List<Rect> Floor2OverhangZones = new List<Rect>();
        public Vector3 BackroomsDoorPosition { get; private set; }

        // Distinct Heavy Steel Stage Exit Door (Spec 021 — separate from the 4 exterior zombie-flood glass doors!)
        public Vector3 StageExitDoorPos { get; private set; }
        public Vector3 StageExitDoorNormal { get; private set; } = Vector3.back;
        public StageExitState ExitDoorState { get; private set; } = StageExitState.Ready;

        // Physically attached Security / Control Room off the Grand Court South-East perimeter (spec 020)
        public Vector3 ControlRoomOrigin { get; private set; }
        public Vector3 ControlRoomDoorCenter { get; private set; }
        public float ControlRoomThresholdZ { get; private set; }
        public Rect ControlRoomWalkableZone { get; private set; }
        public Rect ControlRoomThresholdZone { get; private set; }
        public bool ControlRoomAccessOpen { get; private set; }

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

        private struct TrashPuff
        {
            public bool Active;
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
        }

        private struct GlassShard
        {
            public bool Active;
            public Transform Transform;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
            public float MaxLife;
        }

        private struct PropDebris
        {
            public bool Active;
            public Transform Transform;
            public MeshRenderer Renderer;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
            public float MaxLife;
            public float GravityScale;
            public Vector3 BaseScale;
        }

        private GameObject _mallRoot;
        private Transform _physicsPropsRoot;
        private Shader _litShader;
        private Shader _toonShader;
        private Shader _floorShader;
        private Material _sharedGlassRailingMat;
        private Material _sharedStorefrontGlassMat;
        private Material _sharedSkylightGlassMat;
        private Material _pitchBlackVoidMat;
        private Transform _fountainWaterTransform;
        private Transform _fountainJetTransform;
        private readonly List<Transform> _fountainRippleRings = new List<Transform>();
        private readonly List<Transform> _fountainMistOrbs = new List<Transform>();
        private MeshRenderer _stageExitBeaconRenderer;
        private MeshRenderer _stageExitPortalRenderer;
        private Light _stageExitLight;
        private Transform _stageExitLeftLeaf;
        private Transform _stageExitRightLeaf;
        private Vector3 _stageExitLeftClosedPos;
        private Vector3 _stageExitRightClosedPos;
        private readonly List<Light> _flickerLights = new List<Light>();
        private readonly List<float> _flickerBaseIntensities = new List<float>();
        private readonly List<MeshRenderer> _flickerFixtures = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _stringLightRenderers = new List<MeshRenderer>();
        private readonly List<Color> _stringLightBaseColors = new List<Color>();
        private StoreShapeCounts _shapeCounts;
        private int _nextPhysicsPropId = 1;
        private int _nextStorefrontWindowId = 1;
        private int _controlRoomDoorWallIndex = -1;
        private readonly HashSet<string> _occludedStoreIdSet = new HashSet<string>();
        private readonly TrashPuff[] _trashPuffs = new TrashPuff[28];
        private readonly GlassShard[] _glassShards = new GlassShard[72];
        private readonly PropDebris[] _propDebris = new PropDebris[48];

        // Medium-gloss extruded pillowed white ceramic mall palette (spec 018)
        private static readonly Color BrightWhiteLightColor = new Color(0.955f, 0.978f, 1.000f); // 6000K crisp retail
        private static readonly Color WarmWhiteLightColor   = new Color(1.000f, 0.900f, 0.725f); // 2900K cozy boutique
        private static readonly Color MallTerrazzoColor     = new Color(0.941f, 0.949f, 0.961f); // #f0f2f5 satin white ceramic
        private static readonly Color GrandCourtInlayColor  = new Color(0.965f, 0.960f, 0.942f); // Warm ivory-white ceramic atrium
        private static readonly Color MallPlasterWallColor  = new Color(0.86f, 0.87f, 0.89f);
        private static readonly Color DarkGraniteBaseboard  = new Color(0.18f, 0.20f, 0.24f);
        private static readonly Color CeilingFixtureWhite   = new Color(0.96f, 0.985f, 1.00f);
        private static readonly Color HazardAmberColor      = new Color(1.00f, 0.70f, 0.10f);
        private static readonly Color HazardBlackColor      = new Color(0.11f, 0.12f, 0.14f);

        private Color BiomeFloorColor => ActiveBiome != null ? ActiveBiome.floorTint : MallTerrazzoColor;
        private Color BiomeAtriumInlayColor => ActiveBiome != null ? ActiveBiome.atriumInlayTint : GrandCourtInlayColor;
        private Color BiomeRunnerNsColor => ActiveBiome != null ? ActiveBiome.runnerNsTint : new Color(0.955f, 0.950f, 0.942f);
        private Color BiomeRunnerEwColor => ActiveBiome != null ? ActiveBiome.runnerEwTint : new Color(0.940f, 0.955f, 0.968f);
        private Color BiomeWallColor => ActiveBiome != null ? ActiveBiome.wallTint : MallPlasterWallColor;
        private Color BiomeLightColor => ActiveBiome != null ? ActiveBiome.lightTint : BrightWhiteLightColor;
        private Color BiomeCeilingFixtureColor => ActiveBiome != null ? ActiveBiome.ceilingFixtureColor : CeilingFixtureWhite;
        private float BiomeFloorSmoothness => ActiveBiome != null ? ActiveBiome.floorSmoothness : 0.68f;
        private float BiomeCeilingStripIntensity => ActiveBiome != null ? ActiveBiome.ceilingStripIntensity : 0.66f;

        private static readonly StoreArchetype[] InlineArchetypes =
        {
            StoreArchetype.Bookstore,
            StoreArchetype.Clothing,
            StoreArchetype.ShoeStore,
            StoreArchetype.Sports,
            StoreArchetype.Arcade,
            StoreArchetype.RecordShop,
            StoreArchetype.ToyStore,
            StoreArchetype.Pharmacy
        };

        private static readonly string[] GatedStoreNames =
        {
            "IRON SIGHTS ARMORY", "SURPLUS & TACTICAL", "GUNS & AMMO"
        };

        private static readonly string[] AnchorStoreNames =
        {
            "SEARS-ISH MEGASTORE", "PENNEY PALACE", "WOODFIELD DEPT. STORE", "NORTHSTAR MEGASTORE"
        };

        // Spec 023: Real KayKit CC0 Mall Props & Quaternius CC0 Wall Gun caching
        public int CC0PropsPlacedCount { get; private set; }
        private readonly Dictionary<string, GameObject> _cc0PropPrefabCache = new Dictionary<string, GameObject>(16);
        private Texture2D _kaykitFurnitureTex;
        private Texture2D _kaykitRestaurantTex;
        private bool _kaykitTexturesLoaded;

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

        public void Generate(int seed, MallScaleConfig scaleConfig = null, MallLayoutType? layoutOverride = null, StageBiomeConfig biomeConfig = null)
        {
            Seed = seed;
            ActiveBiome = biomeConfig ?? GameDatabase.EnsureLoaded().GetStageBiome(1);
            ExitDoorState = StageExitState.Ready;
            if (_mallRoot != null) Destroy(_mallRoot);
            _mallRoot = new GameObject($"Procedural2StoryMall_Stage{StageIndex}_{BiomeType}_Seed_{seed}");
            _mallRoot.transform.SetParent(transform, false);
            _physicsPropsRoot = new GameObject("FoodCourtPhysicsProps").transform;
            _physicsPropsRoot.SetParent(_mallRoot.transform, false);

            Walls.Clear();
            PlayerOnlyWalls.Clear();
            Ramps.Clear();
            Stores.Clear();
            Bathrooms.Clear();
            Rotundas.Clear();
            PhysicsProps.Clear();
            Shutters.Clear();
            StorefrontWindows.Clear();
            GlassDoors.Clear();
            FoodCourts.Clear();
            PropaneTanks.Clear();
            PropaneDetonationsCount = 0;
            ExteriorCarsCount = 0;
            ExteriorLightPolesCount = 0;
            HasJukebox = false;
            JukeboxPosition = Vector3.zero;
            _jukeboxRoot = null;
            _jukeboxNeonRenderers.Clear();
            _jukeboxWindowRenderer = null;
            _jukeboxPulseTimer = 0f;
            _jukeboxShotCooldown = 0f;
            _jukeboxColorThemeIndex = Mathf.Clamp((int)BiomeType, 0, AudioSynth.JukeboxTrackCount - 1);
            _jukeboxNotes.Clear();
            ZombieSpawnPoints.Clear();
            Floor2SpawnPoints.Clear();
            SegwaySpawnPoints.Clear();
            EscalatorOccluders.Clear();
            UpperFloorOccluders.Clear();
            StoreOccluders.Clear();
            InteriorZones.Clear();
            WalkableRectZones.Clear();
            Floor2OverhangZones.Clear();
            _flickerLights.Clear();
            _flickerBaseIntensities.Clear();
            _flickerFixtures.Clear();
            _stringLightRenderers.Clear();
            _stringLightBaseColors.Clear();
            Floor2WalkwayCount = 0;
            TerrazzoMaterialsUsed = false;
            WoodPlankMaterialsUsed = false;
            SkylightArchCount = 0;
            ChandelierCount = 0;
            KioskCount = 0;
            DirectoryCount = 0;
            PlanterCount = 0;
            StairLedCount = 0;
            PayphoneCount = 0;
            PromoBannerCount = 0;
            CurvedBenchCount = 0;
            TwinBinCount = 0;
            CeramicTilesPreserved = true;
            SpawnedAnchorThemes.Clear();
            FloodedPuddleCenters.Clear();
            SkylightArchCenters.Clear();
            CC0PropsPlacedCount = 0;
            _nextPhysicsPropId = 1;
            _nextStorefrontWindowId = 1;
            _controlRoomDoorWallIndex = -1;
            ControlRoomAccessOpen = false;
            _shapeCounts = default;
            ShapeCounts = default;
            _occludedStoreIdSet.Clear();
            LastHitShutter = null;
            LastHitShutterTimer = 0f;
            _fountainWaterTransform = null;
            _fountainJetTransform = null;
            _fountainRippleRings.Clear();
            _fountainMistOrbs.Clear();
            _stageExitBeaconRenderer = null;
            _stageExitPortalRenderer = null;
            _stageExitLight = null;
            _stageExitLeftLeaf = null;
            _stageExitRightLeaf = null;
            for (int i = 0; i < _trashPuffs.Length; i++)
            {
                _trashPuffs[i].Active = false;
                _trashPuffs[i].Transform = null;
            }
            for (int i = 0; i < _glassShards.Length; i++)
            {
                _glassShards[i].Active = false;
                _glassShards[i].Transform = null;
            }
            for (int i = 0; i < _propDebris.Length; i++)
            {
                _propDebris[i].Active = false;
                _propDebris[i].Transform = null;
                _propDebris[i].Renderer = null;
            }

            _litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            _toonShader = Shader.Find("LetThemEat/ToonMallURP");
            _floorShader = Shader.Find("LetThemEat/RealisticMallFloorURP");
            _sharedGlassRailingMat = CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f), 0.88f);
            _sharedStorefrontGlassMat = CreateGlassMaterial(new Color(0.72f, 0.92f, 1.00f, 0.28f), 0.92f);
            _sharedSkylightGlassMat = CreateGlassMaterial(new Color(0.78f, 0.93f, 1.00f, 0.22f), 0.72f);
            _pitchBlackVoidMat = CreatePitchBlackVoidMaterial();
            var rng = new System.Random(seed);

            ApplyBiomeLighting();

            LayoutType = layoutOverride.HasValue ? layoutOverride.Value : (MallLayoutType)rng.Next(0, 3);

            ScaleConfig = scaleConfig ?? GameDatabase.EnsureLoaded().MallScale ?? new MallScaleConfig();
            HalfExtent = ScaleConfig.halfExtent;
            CorridorLength = ScaleConfig.corridorLength > 40f ? ScaleConfig.corridorLength : Mathf.Max(180f, HalfExtent - 26f);
            Floor2Y = ScaleConfig.floor2Y;
            WellHalf = ScaleConfig.wellHalf;
            MezOuter = ScaleConfig.mezOuter > WellHalf + 4f ? ScaleConfig.mezOuter : DefaultMezOuter;
            WingHalfW = ScaleConfig.wingHalfW;
            Walkway2FWidth = ScaleConfig.walkway2FWidth > 2f ? ScaleConfig.walkway2FWidth : DefaultWalkway2FWidth;
            Rotunda2FBalconyWidth = ScaleConfig.rotunda2FBalconyWidth > 2f ? ScaleConfig.rotunda2FBalconyWidth : DefaultRotunda2FBalconyWidth;
            StaircaseWidth = ScaleConfig.staircaseWidth > 4f ? ScaleConfig.staircaseWidth : DefaultStaircaseWidth;
            StaircaseHasLandings = ScaleConfig.staircaseHasLandings;
            float atr = MezOuter;
            float doorSpan = WingHalfW * 2f; // Full corridor width = 34.0u!

            // Configure physically attached Control Room off the South-East Grand Court perimeter (Z = -MezOuter)
            float crDoorX = Mathf.Clamp(WingHalfW + 11.8f, WingHalfW + 8.5f, MezOuter - 9.0f);
            const float crHalfW = 6.8f;
            const float crHalfD = 5.4f;
            ControlRoomThresholdZ = -MezOuter;
            ControlRoomDoorCenter = new Vector3(crDoorX, 0f, -MezOuter);
            ControlRoomOrigin = new Vector3(crDoorX, 0f, -MezOuter - crHalfD);
            ControlRoomWalkableZone = new Rect(
                ControlRoomOrigin.x - (crHalfW - 0.35f),
                ControlRoomOrigin.z - (crHalfD - 0.35f),
                (crHalfW - 0.35f) * 2f,
                (crHalfD - 0.35f) * 2f);
            ControlRoomThresholdZone = new Rect(crDoorX - 1.55f, -MezOuter - 1.5f, 3.10f, 3.2f);

            // 0. Pitch-Black Exterior Void Floor Skirt & Outer Perimeter Void Curtains (pure #000000 outside the mall!)
            BuildExteriorBlackVoidShell();

            // 1. Floor 1 Grand Court Slab (Extruded pillowed medium-gloss white ceramic tiles on Stage 1; biome-tinted on Stages 2-4!)
            CreateFloorBox("MallGroundFloor_GrandCourt",
                new Vector3(0f, -0.5f, 0f),
                new Vector3(MezOuter * 2f + 1.2f, 1f, MezOuter * 2f + 1.2f),
                BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity,
                groutColor: new Color(0.24f, 0.26f, 0.30f));

            // Grand Court Atrium Center Tile (Warm bright ivory-white ceramic inlay + polished speckled terrazzo centerpiece pad)
            Rect grandCourtZone = new Rect(-MezOuter + 0.15f, -MezOuter + 0.15f, (MezOuter - 0.15f) * 2f, (MezOuter - 0.15f) * 2f);
            InteriorZones.Add(grandCourtZone);
            WalkableRectZones.Add(grandCourtZone);
            CreateFloorBox("GrandCourtTile",
                new Vector3(0f, 0.02f, 0f),
                new Vector3(WellHalf * 2f + 10f, 0.05f, WellHalf * 2f + 10f),
                BiomeAtriumInlayColor, BiomeLightColor, smoothness: Mathf.Min(0.72f, BiomeFloorSmoothness + 0.02f), tileScale: 0.48f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f,
                groutColor: new Color(0.26f, 0.25f, 0.24f));
            CreateFloorBox("GrandCourtFountainPad",
                new Vector3(0f, 0.04f, 0f),
                new Vector3(20f, 0.05f, 20f),
                Color.Lerp(BiomeFloorColor, new Color(0.84f, 0.82f, 0.78f), 0.48f), BiomeLightColor, smoothness: Mathf.Min(0.78f, BiomeFloorSmoothness + 0.08f), tileScale: 0.52f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.06f,
                groutColor: new Color(0.78f, 0.64f, 0.30f),
                surfaceMode: 1,
                secondaryColor: new Color(0.18f, 0.22f, 0.28f));

            // Grand Court Centerpiece at (0, 0) — always keeps hoppable low 0.85u base rim!
            // Stage 1: Sculpted Multi-Tier Stone Fountain | Stage 2: Giant Lit Christmas Tree | Stage 3: Flooded Mossy Basin | Stage 4: Backrooms Sodium Pylon Hub
            BuildGrandCourtCenterpiece();

            // 4 Grand Court Support Columns at the mezzanine inner corners (clear of open atrium & grand staircases)
            float colOff = WellHalf + 1.4f;
            float colTop = ScaleConfig.roofHeight;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * colOff;
                float sz = (i < 2 ? -1f : 1f) * colOff;
                AddWallBox(sx - 1.25f, sx + 1.25f, sz - 1.25f, sz + 1.25f, 0f, colTop, BiomeWallColor, false);
            }

            // 2. FULL 2ND-STORY MEZZANINE RING OVERLOOKING THE GRAND COURT (25u-wide spacious balconies, MezOuter = 50u, Y = 14.5!)
            BuildUpperDeck("UpperDeckNorth", -MezOuter, MezOuter, WellHalf, MezOuter, BiomeFloorColor);
            BuildUpperDeck("UpperDeckSouth", -MezOuter, MezOuter, -MezOuter, -WellHalf, BiomeFloorColor);
            BuildUpperDeck("UpperDeckEast", WellHalf, MezOuter, -WellHalf, WellHalf, BiomeFloorColor);
            BuildUpperDeck("UpperDeckWest", -MezOuter, -WellHalf, -WellHalf, WellHalf, BiomeFloorColor);

            // Grand Court 2F mezzanine inner soffit cove light bars (tracked in UpperFloorOccluders)
            BuildAtriumCoveLights();

            // Upper floor chests perched on the widened 2nd-story balconies!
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

            // 4 GRAND 13.0u-WIDE ARCHITECTURAL STAIRCASES WITH MID-LEVEL LANDINGS (Spec 024)!
            // Rotationally symmetric around the wellHalf=25 atrium: exact 13.0u width, 31.0u run w/ spacious 6.5u landing at y=7.25u,
            // 7.0u clear promenade around the central fountain, and 6.0u clear entry clearance from adjacent stairs!
            Color stairRailTrim = new Color(0.80f, 0.83f, 0.88f);
            float stairW = StaircaseWidth; // 13.0f
            float stairStart = -6.0f;
            BuildEscalator("GrandStaircase_EastNE",  WellHalf - stairW, WellHalf, stairStart, WellHalf, 2, stairRailTrim);     // Ascends +Z into North Balcony
            BuildEscalator("GrandStaircase_WestSW",  -WellHalf, -WellHalf + stairW, -WellHalf, -stairStart, 3, stairRailTrim); // Ascends -Z into South Balcony
            BuildEscalator("GrandStaircase_NorthNW", -WellHalf, -stairStart, WellHalf - stairW, WellHalf, 1, stairRailTrim);   // Ascends -X into West Balcony
            BuildEscalator("GrandStaircase_SouthSE", stairStart, WellHalf, -WellHalf, -WellHalf + stairW, 0, stairRailTrim);   // Ascends +X into East Balcony

            // 2F Inner Glass Balcony Railings along atrium edges (open 13.35u top-landing gaps at all 4 grand staircases!)
            BuildUpperBalconyRailings(stairW);

            // Dedicated Floor 2 Upper Balcony Terrace Food Court (NO LOOT — counters + employee kitchens + physics bistro tables!)
            BuildFloor2BalconyFoodCourt(rng);

            // Populate the widened 50u Grand Court 2nd floor with mini-boutiques, benches, potted palms & extra 2F zombie spawns!
            BuildFloor2MezzaninePopulation(mezMid);

            // 3. FLEXIBLE PROCEDURAL MALL ARCHETYPE (LongSpine / HMall / AsymCross)
            //    Each layout guarantees >= 2 Large Circular Rotundas (R=24.5-25.5),
            //    5.2u 2F Corridor-Perimeter & Rotunda Ring Balcony Walkways, secondary outer-edge escalators,
            //    attached Control Room doorway off Grand Court SE wall, and ALL 4 full-width 34u exterior doors!
            var inlineSlots = new List<InlineStoreSlot>();
            if (LayoutType == MallLayoutType.HMall)
            {
                BuildHMallLayout(atr, WingHalfW, doorSpan, rng, inlineSlots);
            }
            else if (LayoutType == MallLayoutType.LongSpine)
            {
                // 1 loooong promenade corridor (~224u) + 3 visibly shorter wings (124-156u)
                bool spineNS = rng.Next(0, 2) == 0;
                float northLen, southLen, eastLen, westLen;
                if (spineNS)
                {
                    northLen = CorridorLength; // 224u long spine
                    southLen = 146f + rng.Next(0, 10);
                    eastLen  = 126f + rng.Next(0, 16);
                    westLen  = 124f + rng.Next(0, 16);
                }
                else
                {
                    eastLen  = CorridorLength; // 224u long spine
                    westLen  = 146f + rng.Next(0, 10);
                    northLen = 126f + rng.Next(0, 16);
                    southLen = 124f + rng.Next(0, 16);
                }
                BuildCrossFamilyLayout(atr, WingHalfW, doorSpan, northLen, southLen, eastLen, westLen, rng, inlineSlots);
            }
            else // MallLayoutType.AsymCross
            {
                // 4 visibly varied corridor lengths (126u..222u) shuffled by seed
                float[] varied = { 126f, 158f, 190f, 222f };
                for (int i = varied.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(0, i + 1);
                    float tmp = varied[i];
                    varied[i] = varied[j];
                    varied[j] = tmp;
                }
                BuildCrossFamilyLayout(atr, WingHalfW, doorSpan, varied[0], varied[1], varied[2], varied[3], rng, inlineSlots);
            }

            // Toggleable solid WallBox sealing the attached Control Room PATROL doorway while closed!
            _controlRoomDoorWallIndex = Walls.Count;
            Walls.Add(new WallBox
            {
                MinX = crDoorX - 1.85f,
                MaxX = crDoorX + 1.85f,
                MinZ = -MezOuter - 0.65f,
                MaxZ = -MezOuter + 0.55f,
                MinY = 0f,
                MaxY = 5.5f,
                IsStoreWall = false
            });
            // Pitch-black exterior backing behind the Control Room's South/East/West exterior shell
            BuildPitchBlackControlRoomBacking(ControlRoomOrigin, crHalfW, crHalfD);

            // 4. Allocate Branching Dead-End Mall Bathrooms, Vending Nooks, Gated Armory & Dynamic Inline Stores
            PopulateSlotsWithRooms(inlineSlots, rng);

            // 5. Distinct Heavy Steel STAGE EXIT DOOR on the Grand Court North-West perimeter wall (Spec 021 §3)
            BuildStageExitDoor();

            // 6. Biome-Specific Atmospheric Decor Pass (Black Friday banners/lights, Flooded puddles/flicker, Backrooms sodium ducts/grid)
            BuildBiomeSpecificDecor(rng);

            // 7. Mall-Wide Architectural Richness (Spec 023): Vaulted skylight truss ribs, fluted columns w/ plinths & capitals,
            //    hanging directional mall directories, and potted palms + KayKit seating islands!
            BuildMallArchitecturalDetails(rng);

            // 8. Wave D Destructible Interactive Mall Props (Spec 029): vending machines, glass display cases,
            //    wet-floor cones, cardboard promo standees, and potted storefront ferns across the entire mall!
            PopulateMallWideDestructibleProps(rng);

            // 8B. Wave K (Spec 036 / T-039): Interactive Explosive Propane Grill Tanks (4-6 per stage, zero Food Court loot)
            //     and Playable Retro 90s Mall Jukebox in Grand Court promenade lounge!
            PopulatePropaneGrillTanks(rng);
            BuildGrandCourtJukebox();

            // 2F mezzanine zombie spawn points (all 4 corners + 4 mid-balconies — valid across all 3 layouts!)
            ZombieSpawnPoints.Add(new Vector3(mezMid, Floor2Y, mezMid));
            ZombieSpawnPoints.Add(new Vector3(-mezMid, Floor2Y, -mezMid));
            Floor2SpawnPoints.Add(new Vector3(mezMid, Floor2Y, mezMid));
            Floor2SpawnPoints.Add(new Vector3(-mezMid, Floor2Y, -mezMid));
            Floor2SpawnPoints.Add(new Vector3(mezMid, Floor2Y, -mezMid));
            Floor2SpawnPoints.Add(new Vector3(-mezMid, Floor2Y, mezMid));
            Floor2SpawnPoints.Add(new Vector3(0f, Floor2Y, mezMid));
            Floor2SpawnPoints.Add(new Vector3(0f, Floor2Y, -mezMid));
            Floor2SpawnPoints.Add(new Vector3(mezMid, Floor2Y, 0f));
            Floor2SpawnPoints.Add(new Vector3(-mezMid, Floor2Y, 0f));

            // 2F & Grand Court Segway spawn points (valid across all 3 layouts!)
            PopulateCommonSegwaySpawnPoints(mezMid);

            // 9. Wave H Living Stage 1-4 Biome Atmosphere FX (Spec 033): golden skylight dust motes & fountain ripples,
            //    winter snowfall & 2F holiday garlands, ceiling water-drip splash ripples & smooth hanging vines,
            //    or gentle <=12% ballast-flicker fluorescents, exposed red/yellow HVAC pipes, bollards & spark boxes!
            if (Atmosphere == null)
            {
                Atmosphere = GetComponent<MallAtmosphereController>() ?? gameObject.AddComponent<MallAtmosphereController>();
            }
            Atmosphere.RebuildForMall(this, ActiveBiome, seed);

            ShapeCounts = _shapeCounts;
        }

        private static Material _sharedMallSkyboxMat;

        public static Color GetBiomeWarmFogColor(MallBiomeType biomeType)
        {
            switch (biomeType)
            {
                case MallBiomeType.BlackFriday:
                    return new Color(0.24f, 0.21f, 0.36f); // Cozy winter twilight dusk haze
                case MallBiomeType.FloodedMall:
                    return new Color(0.32f, 0.44f, 0.48f); // Misty slate-teal overcast haze
                case MallBiomeType.BackroomsWing:
                    return new Color(0.78f, 0.72f, 0.46f); // Warm sodium-yellow acoustic ceiling haze
                default:
                    return new Color(0.847f, 0.816f, 0.761f); // Stage 1 warm alabaster-cream indoor mall haze (#d8d0c2)
            }
        }

        public static Color GetBiomeEnclosureColor(StageBiomeConfig biome)
        {
            MallBiomeType bt = biome != null ? biome.biomeType : MallBiomeType.ClassicMall;
            Color fog = GetBiomeWarmFogColor(bt);
            Color wall = biome != null ? biome.wallTint : new Color(0.86f, 0.87f, 0.89f);
            switch (bt)
            {
                case MallBiomeType.BlackFriday:
                    return Color.Lerp(new Color(0.26f, 0.24f, 0.36f), fog, 0.45f);
                case MallBiomeType.FloodedMall:
                    return Color.Lerp(new Color(0.38f, 0.48f, 0.50f), fog, 0.45f);
                case MallBiomeType.BackroomsWing:
                    return Color.Lerp(new Color(0.80f, 0.74f, 0.48f), fog, 0.40f);
                default:
                    return Color.Lerp(wall, fog, 0.42f); // Warm neutral plaster enclosure wall (never cold black!)
            }
        }

        public static void ApplyBiomeSkyboxAndFog(StageBiomeConfig biome, Camera targetCam = null)
        {
            var b = biome ?? GameDatabase.EnsureLoaded().GetStageBiome(1);
            Color warmFog = GetBiomeWarmFogColor(b.biomeType);

            Shader skyShader = Shader.Find("LetThemEat/MallSkyboxURP");
            if (skyShader != null)
            {
                if (_sharedMallSkyboxMat == null || _sharedMallSkyboxMat.shader != skyShader)
                {
                    _sharedMallSkyboxMat = new Material(skyShader) { name = "LetThemEat_MallSkyboxMat" };
                }

                float biomeIdx = (float)b.biomeType;
                _sharedMallSkyboxMat.SetFloat("_BiomeIndex", biomeIdx);

                switch (b.biomeType)
                {
                    case MallBiomeType.BlackFriday:
                        _sharedMallSkyboxMat.SetColor("_SkyHorizonColor", new Color(0.290f, 0.231f, 0.408f)); // #4a3b68 warm twilight horizon
                        _sharedMallSkyboxMat.SetColor("_SkyMidColor", new Color(0.165f, 0.215f, 0.385f));
                        _sharedMallSkyboxMat.SetColor("_SkyZenithColor", new Color(0.114f, 0.169f, 0.322f)); // #1d2b52 winter twilight indigo
                        _sharedMallSkyboxMat.SetColor("_CeilingBounceColor", new Color(0.255f, 0.215f, 0.340f));
                        _sharedMallSkyboxMat.SetColor("_MullionColor", new Color(0.360f, 0.320f, 0.420f));
                        _sharedMallSkyboxMat.SetColor("_CloudColor", new Color(1.000f, 0.845f, 0.480f)); // Golden holiday fairy-light glow
                        _sharedMallSkyboxMat.SetVector("_SunDir", new Vector4(0.28f, 0.65f, 0.55f, 0f));
                        _sharedMallSkyboxMat.SetFloat("_CloudSpeed", 0.011f);
                        break;

                    case MallBiomeType.FloodedMall:
                        _sharedMallSkyboxMat.SetColor("_SkyHorizonColor", new Color(0.475f, 0.596f, 0.639f)); // #7998a3 diffused pale overcast
                        _sharedMallSkyboxMat.SetColor("_SkyMidColor", new Color(0.325f, 0.450f, 0.495f));
                        _sharedMallSkyboxMat.SetColor("_SkyZenithColor", new Color(0.227f, 0.333f, 0.376f)); // #3a5560 misty slate-teal clouds
                        _sharedMallSkyboxMat.SetColor("_CeilingBounceColor", new Color(0.310f, 0.415f, 0.440f));
                        _sharedMallSkyboxMat.SetColor("_MullionColor", new Color(0.210f, 0.275f, 0.295f));
                        _sharedMallSkyboxMat.SetColor("_CloudColor", new Color(0.760f, 0.860f, 0.880f));
                        _sharedMallSkyboxMat.SetVector("_SunDir", new Vector4(-0.32f, 0.74f, 0.42f, 0f));
                        _sharedMallSkyboxMat.SetFloat("_CloudSpeed", 0.022f);
                        break;

                    case MallBiomeType.BackroomsWing:
                        _sharedMallSkyboxMat.SetColor("_SkyHorizonColor", new Color(0.812f, 0.761f, 0.533f)); // Warm sodium-amber haze
                        _sharedMallSkyboxMat.SetColor("_SkyMidColor", new Color(0.847f, 0.800f, 0.580f)); // Acoustic drop-ceiling tile cream
                        _sharedMallSkyboxMat.SetColor("_SkyZenithColor", new Color(0.765f, 0.710f, 0.470f));
                        _sharedMallSkyboxMat.SetColor("_CeilingBounceColor", new Color(0.740f, 0.675f, 0.420f));
                        _sharedMallSkyboxMat.SetColor("_MullionColor", new Color(0.555f, 0.515f, 0.355f)); // T-bar grid rails
                        _sharedMallSkyboxMat.SetColor("_CloudColor", new Color(1.000f, 0.955f, 0.710f)); // Glowing sodium-yellow fluorescent bays
                        _sharedMallSkyboxMat.SetVector("_SunDir", new Vector4(0.0f, 1.0f, 0.0f, 0f));
                        _sharedMallSkyboxMat.SetFloat("_CloudSpeed", 0.0f);
                        break;

                    default: // Stage 1 CLASSIC_MALL — warm sunlit daylight mall skylight glass dome!
                        _sharedMallSkyboxMat.SetColor("_SkyHorizonColor", new Color(0.847f, 0.816f, 0.761f)); // #d8d0c2 golden-cream lower bounce
                        _sharedMallSkyboxMat.SetColor("_SkyMidColor", new Color(0.557f, 0.773f, 0.949f));     // #8ec5f2 crisp pale sky blue
                        _sharedMallSkyboxMat.SetColor("_SkyZenithColor", new Color(0.784f, 0.894f, 1.000f));  // #c8e4ff sunlit zenith
                        _sharedMallSkyboxMat.SetColor("_CeilingBounceColor", new Color(0.895f, 0.865f, 0.812f));
                        _sharedMallSkyboxMat.SetColor("_MullionColor", new Color(0.455f, 0.480f, 0.520f));
                        _sharedMallSkyboxMat.SetColor("_CloudColor", new Color(1.000f, 0.985f, 0.940f));
                        _sharedMallSkyboxMat.SetVector("_SunDir", new Vector4(0.36f, 0.78f, 0.51f, 0f));
                        _sharedMallSkyboxMat.SetFloat("_CloudSpeed", 0.016f);
                        break;
                }

                RenderSettings.skybox = _sharedMallSkyboxMat;
            }

            Camera cam = targetCam != null ? targetCam : Camera.main;
            if (cam != null)
            {
                cam.clearFlags = RenderSettings.skybox != null ? CameraClearFlags.Skybox : CameraClearFlags.SolidColor;
                cam.backgroundColor = warmFog;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = warmFog;
            RenderSettings.fogDensity = b.biomeType == MallBiomeType.BackroomsWing ? 0.0021f : 0.00165f;
        }

        public void ApplyBiomeLighting()
        {
            var b = ActiveBiome ?? GameDatabase.EnsureLoaded().GetStageBiome(1);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = b.ambientTint;
            ApplyBiomeSkyboxAndFog(b);

            var lights = FindObjectsByType<Light>(FindObjectsSortMode.None);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    lights[i].color = b.directionalLightColor;
                    lights[i].intensity = b.directionalLightIntensity;
                    lights[i].shadows = LightShadows.Soft;
                    lights[i].shadowStrength = 0.78f;
                    lights[i].shadowBias = 0.035f;
                    lights[i].shadowNormalBias = 0.34f;
                }
            }
        }

        public void SetStageExitDoorState(StageExitState state)
        {
            ExitDoorState = state;
            ApplyStageExitDoorVisuals();
        }

        private void ApplyStageExitDoorVisuals()
        {
            Color beaconCol;
            float openOffset = 0f;
            switch (ExitDoorState)
            {
                case StageExitState.BossActive:
                    beaconCol = new Color(1.00f, 0.22f, 0.16f);
                    openOffset = 0f;
                    break;
                case StageExitState.Unlocked:
                    beaconCol = new Color(0.18f, 1.00f, 0.44f);
                    openOffset = 1.95f;
                    break;
                default: // Ready
                    beaconCol = new Color(0.98f, 0.82f, 0.18f);
                    openOffset = 0f;
                    break;
            }

            if (_stageExitBeaconRenderer != null && _stageExitBeaconRenderer.sharedMaterial != null)
            {
                var mat = _stageExitBeaconRenderer.sharedMaterial;
                mat.color = beaconCol;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", beaconCol);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", beaconCol * 1.65f);
            }
            if (_stageExitPortalRenderer != null && _stageExitPortalRenderer.sharedMaterial != null)
            {
                Color pCol = ExitDoorState == StageExitState.Unlocked
                    ? new Color(0.24f, 1.00f, 0.56f)
                    : new Color(0.06f, 0.07f, 0.09f);
                var pMat = _stageExitPortalRenderer.sharedMaterial;
                pMat.color = pCol;
                if (pMat.HasProperty("_BaseColor")) pMat.SetColor("_BaseColor", pCol);
                if (pMat.HasProperty("_EmissionColor")) pMat.SetColor("_EmissionColor", ExitDoorState == StageExitState.Unlocked ? pCol * 2.1f : Color.black);
            }
            if (_stageExitLight != null)
            {
                _stageExitLight.color = beaconCol;
                _stageExitLight.intensity = ExitDoorState == StageExitState.Unlocked ? 3.2f : 2.2f;
            }
            if (_stageExitLeftLeaf != null)
            {
                _stageExitLeftLeaf.localPosition = _stageExitLeftClosedPos + new Vector3(-openOffset, 0f, 0f);
            }
            if (_stageExitRightLeaf != null)
            {
                _stageExitRightLeaf.localPosition = _stageExitRightClosedPos + new Vector3(openOffset, 0f, 0f);
            }
        }

        public void SetControlRoomDoorOpen(bool open)
        {
            ControlRoomAccessOpen = open;
            if (_controlRoomDoorWallIndex >= 0 && _controlRoomDoorWallIndex < Walls.Count)
            {
                var w = Walls[_controlRoomDoorWallIndex];
                w.MinY = open ? -999f : 0f;
                w.MaxY = open ? -999f : 5.5f;
                Walls[_controlRoomDoorWallIndex] = w;
            }
        }

        private Material CreatePitchBlackVoidMaterial()
        {
            // Spec 026: Warm biome-matched neutral architectural plaster enclosure (zero cold black outer space!)
            Shader shader = Shader.Find("LetThemEat/ToonMallURP")
                ?? _litShader
                ?? Shader.Find("Universal Render Pipeline/Unlit")
                ?? Shader.Find("Standard");
            Color enclosureCol = GetBiomeEnclosureColor(ActiveBiome);
            var mat = new Material(shader);
            mat.color = enclosureCol;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", enclosureCol);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", enclosureCol);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.08f);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_BevelSheen")) mat.SetFloat("_BevelSheen", 0.04f);
            if (mat.HasProperty("_RimDarken")) mat.SetFloat("_RimDarken", 0.08f);
            if (mat.HasProperty("_CavityAO")) mat.SetFloat("_CavityAO", 0.14f);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", Color.black);
            return mat;
        }

        private GameObject CreatePitchBlackVoidBox(string name, Vector3 pos, Vector3 scale, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent != null ? parent : _mallRoot.transform, false);
            if (parent != null) go.transform.localPosition = pos;
            else go.transform.position = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = _pitchBlackVoidMat != null ? _pitchBlackVoidMat : CreatePitchBlackVoidMaterial();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return go;
        }

        private void BuildExteriorBlackVoidShell()
        {
            float outerSpan = HalfExtent * 2f + 460f;
            // Warm architectural plaster floor skirt beneath outer corridors/store backsides (never cold pitch black!)
            CreatePitchBlackVoidBox("ExteriorWarmEnclosureFloor",
                new Vector3(0f, -0.62f, 0f),
                new Vector3(outerSpan, 0.24f, outerSpan));

            // Distant warm plaster perimeter enclosure walls capped at mall roofline so the sunlit Skylight Skybox shines overhead!
            float wallDist = HalfExtent + 95f;
            float wallH = 26f;
            float wallY = wallH * 0.5f - 1.0f;
            CreatePitchBlackVoidBox("EnclosureCurtainN", new Vector3(0f, wallY, wallDist), new Vector3(outerSpan, wallH, 4f));
            CreatePitchBlackVoidBox("EnclosureCurtainS", new Vector3(0f, wallY, -wallDist), new Vector3(outerSpan, wallH, 4f));
            CreatePitchBlackVoidBox("EnclosureCurtainE", new Vector3(wallDist, wallY, 0f), new Vector3(4f, wallH, outerSpan));
            CreatePitchBlackVoidBox("EnclosureCurtainW", new Vector3(-wallDist, wallY, 0f), new Vector3(4f, wallH, outerSpan));
        }

        private void BuildPitchBlackControlRoomBacking(Vector3 origin, float halfW, float halfD)
        {
            const float h = 15.0f;
            const float t = 1.2f;
            // South, East, West pitch-black exterior caps wrapping the Control Room outside walls
            CreatePitchBlackVoidBox("ControlRoomVoidBackS",
                new Vector3(origin.x, h * 0.5f, origin.z - halfD - t * 0.5f - 0.35f),
                new Vector3(halfW * 2f + 3.2f, h, t));
            CreatePitchBlackVoidBox("ControlRoomVoidBackE",
                new Vector3(origin.x + halfW + t * 0.5f + 0.35f, h * 0.5f, origin.z),
                new Vector3(t, h, halfD * 2f + 2.4f));
            CreatePitchBlackVoidBox("ControlRoomVoidBackW",
                new Vector3(origin.x - halfW - t * 0.5f - 0.35f, h * 0.5f, origin.z),
                new Vector3(t, h, halfD * 2f + 2.4f));
        }

        private void BuildGrandCourtSouthWallWithControlRoomPortal(float minX, float maxX, float zMin, float zMax, float sealH, Color wallCol)
        {
            float doorMinX = ControlRoomDoorCenter.x - 1.65f;
            float doorMaxX = ControlRoomDoorCenter.x + 1.65f;
            if (doorMinX > minX + 0.4f)
                AddWallBox(minX, doorMinX, zMin, zMax, 0f, sealH, wallCol, false);
            if (maxX > doorMaxX + 0.4f)
                AddWallBox(doorMaxX, maxX, zMin, zMax, 0f, sealH, wallCol, false);
            // Solid lintel wall above the PATROL doorway (Y = 3.25..sealH) so Grand Court wall stays seamless overhead
            AddWallBox(doorMinX, doorMaxX, zMin, zMax, 3.25f, sealH, wallCol, false);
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
            // Register authoritative walkable corridor interiors (overlap Grand Court by 1.2u, stop strictly inside 34u door thresholds!)
            Rect zoneN = new Rect(-wingHalfW, atr - 1.2f, wingHalfW * 2f, (northLen - 0.85f) - (atr - 1.2f));
            Rect zoneS = new Rect(-wingHalfW, -(southLen - 0.85f), wingHalfW * 2f, (southLen - 0.85f) - (atr - 1.2f));
            Rect zoneE = new Rect(atr - 1.2f, -wingHalfW, (eastLen - 0.85f) - (atr - 1.2f), wingHalfW * 2f);
            Rect zoneW = new Rect(-(westLen - 0.85f), -wingHalfW, (westLen - 0.85f) - (atr - 1.2f), wingHalfW * 2f);
            InteriorZones.Add(zoneN); WalkableRectZones.Add(zoneN);
            InteriorZones.Add(zoneS); WalkableRectZones.Add(zoneS);
            InteriorZones.Add(zoneE); WalkableRectZones.Add(zoneE);
            InteriorZones.Add(zoneW); WalkableRectZones.Add(zoneW);

            // Extruded pillowed medium-gloss white ceramic tile corridor floor slabs (biome-tinted on Stages 2-4!)
            CreateFloorBox("CorridorFloorN", new Vector3(0f, -0.5f, (atr + northLen) * 0.5f), new Vector3(wingHalfW * 2f + 1.0f, 1f, northLen - atr + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));
            CreateFloorBox("CorridorFloorS", new Vector3(0f, -0.5f, -(atr + southLen) * 0.5f), new Vector3(wingHalfW * 2f + 1.0f, 1f, southLen - atr + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));
            CreateFloorBox("CorridorFloorE", new Vector3((atr + eastLen) * 0.5f, -0.5f, 0f), new Vector3(eastLen - atr + 1.0f, 1f, wingHalfW * 2f + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));
            CreateFloorBox("CorridorFloorW", new Vector3(-(atr + westLen) * 0.5f, -0.5f, 0f), new Vector3(westLen - atr + 1.0f, 1f, wingHalfW * 2f + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));

            // Polished speckled terrazzo & marble inlay corridor runner strips framing the extruded pillowed white ceramic concourse tiles!
            Color nsRunnerCol = BiomeRunnerNsColor;
            Color ewRunnerCol = BiomeRunnerEwColor;
            Color terrazzoMarbleVein = new Color(0.20f, 0.24f, 0.30f);
            Color terrazzoBrassSeam = new Color(0.76f, 0.64f, 0.34f);
            CreateFloorBox("RunnerN", new Vector3(0f, 0.02f, (atr + northLen) * 0.5f), new Vector3(7.4f, 0.04f, northLen - atr), nsRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);
            CreateFloorBox("RunnerS", new Vector3(0f, 0.02f, -(atr + southLen) * 0.5f), new Vector3(7.4f, 0.04f, southLen - atr), nsRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);
            CreateFloorBox("RunnerE", new Vector3((atr + eastLen) * 0.5f, 0.02f, 0f), new Vector3(eastLen - atr, 0.04f, 7.4f), ewRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);
            CreateFloorBox("RunnerW", new Vector3(-(atr + westLen) * 0.5f, 0.02f, 0f), new Vector3(westLen - atr, 0.04f, 7.4f), ewRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);

            // Ceiling fixtures along all 4 corridors
            float trimY = Floor2Y - 0.82f;
            BuildConcourseWingLightsZ(0f, atr + 3.5f, northLen - 1.5f, wingHalfW, trimY, 0.34f, 0.20f);
            BuildConcourseWingLightsZ(0f, -(southLen - 1.5f), -(atr + 3.5f), wingHalfW, trimY, 0.34f, 0.20f);
            BuildConcourseWingLightsX(0f, atr + 3.5f, eastLen - 1.5f, wingHalfW, trimY, 0.34f, 0.20f);
            BuildConcourseWingLightsX(0f, -(westLen - 1.5f), -(atr + 3.5f), wingHalfW, trimY, 0.34f, 0.20f);

            // Wing indices: 0 = North (+Z), 1 = South (-Z), 2 = East (+X), 3 = West (-X)
            float[] wingLens = { northLen, southLen, eastLen, westLen };
            int[] order = { 0, 1, 2, 3 };
            System.Array.Sort(order, (a, b) => wingLens[b].CompareTo(wingLens[a]));

            // Place 2 LARGE CIRCULAR ROTUNDAS (R=24.5-25.5) on the 2 longest wings (1 FoodCourtRotunda + 1 ShopRotunda!)
            // and 2 SEARS-style Anchor Department Stores on the other 2 wings — zero overlap!
            int rotWing0 = order[0];
            int rotWing1 = order[1];
            int anchorWingA = order[2];
            int anchorWingB = order[3];

            bool firstIsFoodCourt = rng.Next(0, 2) == 0;
            RotundaType rotType0 = firstIsFoodCourt ? RotundaType.FoodCourtRotunda : RotundaType.ShopRotunda;
            RotundaType rotType1 = firstIsFoodCourt ? RotundaType.ShopRotunda : RotundaType.FoodCourtRotunda;

            float[] skipPosMin = { 9999f, 9999f, 9999f, 9999f };
            float[] skipPosMax = { -9999f, -9999f, -9999f, -9999f };
            float[] skipNegMin = { 9999f, 9999f, 9999f, 9999f };
            float[] skipNegMax = { -9999f, -9999f, -9999f, -9999f };
            float[] rotCoordMin = { 9999f, 9999f, 9999f, 9999f };
            float[] rotCoordMax = { -9999f, -9999f, -9999f, -9999f };

            void PlaceRotundaOnWing(int wingIdx, RotundaType rType, float radius, string rotId)
            {
                float wLen = wingLens[wingIdx];
                float d = Mathf.Clamp((atr + wLen) * 0.50f, atr + radius + 16f, wLen - radius - 16f);
                Vector3 center;
                float[] portalDegs;
                float sMin, sMax;

                if (wingIdx == 0) // North (+Z)
                {
                    center = new Vector3(0f, 0f, d);
                    portalDegs = new[] { 90f, 270f };
                    sMin = d - radius - 1.2f; sMax = d + radius + 1.2f;
                }
                else if (wingIdx == 1) // South (-Z)
                {
                    center = new Vector3(0f, 0f, -d);
                    portalDegs = new[] { 90f, 270f };
                    sMin = -d - radius - 1.2f; sMax = -d + radius + 1.2f;
                }
                else if (wingIdx == 2) // East (+X)
                {
                    center = new Vector3(d, 0f, 0f);
                    portalDegs = new[] { 0f, 180f };
                    sMin = d - radius - 1.2f; sMax = d + radius + 1.2f;
                }
                else // West (-X)
                {
                    center = new Vector3(-d, 0f, 0f);
                    portalDegs = new[] { 0f, 180f };
                    sMin = -d - radius - 1.2f; sMax = -d + radius + 1.2f;
                }

                skipPosMin[wingIdx] = sMin; skipPosMax[wingIdx] = sMax;
                skipNegMin[wingIdx] = sMin; skipNegMax[wingIdx] = sMax;
                rotCoordMin[wingIdx] = (wingIdx == 1 || wingIdx == 3) ? (-d - radius + 1.0f) : (d - radius + 1.0f);
                rotCoordMax[wingIdx] = (wingIdx == 1 || wingIdx == 3) ? (-d + radius - 1.0f) : (d + radius - 1.0f);

                BuildCircularRotunda(rotId, rType, center, radius, portalDegs, rng);
            }

            PlaceRotundaOnWing(rotWing0, rotType0, 25.5f, "rotunda_0");
            PlaceRotundaOnWing(rotWing1, rotType1, 24.5f, "rotunda_1");

            // Place all 4 distinct procedural Anchor Megastore Themes (Spec 033) across both flanks of the 2 anchor wings
            // Guaranteeing minStart = atr + 20f (70f) and anchorDepth = 40f (outer = 57f < 70f) -> ZERO overlap anywhere!
            AnchorTheme[] shuffledThemes = BuildShuffledAnchorThemes(rng);
            void PlaceAnchorOnWingFlank(int wingIdx, bool positiveFlank, AnchorTheme anchorTheme, int anchorSlotNum)
            {
                float wLen = wingLens[wingIdx];
                float minStart = atr + 20f;
                float maxEnd = wLen - 16f;
                float avail = Mathf.Max(34f, maxEnd - minStart);
                float anchorSpan = Mathf.Clamp(avail, 34f, 44f);
                float centerDist = Mathf.Clamp(
                    (minStart + maxEnd) * 0.5f,
                    minStart + anchorSpan * 0.5f,
                    maxEnd - anchorSpan * 0.5f);
                float aMin = centerDist - anchorSpan * 0.5f;
                float aMax = centerDist + anchorSpan * 0.5f;
                GetAnchorThemeStyle(anchorTheme, out string anchorName, out Color anchorCol, out StoreLightStyle anchorLight);
                const float anchorDepth = 40f;

                if (wingIdx == 0) // North wing (+Z): positiveFlank = East (+X), negative = West (-X)
                {
                    if (positiveFlank)
                    {
                        skipPosMin[0] = aMin; skipPosMax[0] = aMax;
                        BuildSideAnchorDepartmentStore(wingHalfW, wingHalfW + anchorDepth, aMin, aMax, doorSide: 0, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(9.5f, 0f, centerDist), -90f, $"{anchorName} Entrance");
                    }
                    else
                    {
                        skipNegMin[0] = aMin; skipNegMax[0] = aMax;
                        BuildSideAnchorDepartmentStore(-(wingHalfW + anchorDepth), -wingHalfW, aMin, aMax, doorSide: 1, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(-9.5f, 0f, centerDist), 90f, $"{anchorName} Entrance");
                    }
                }
                else if (wingIdx == 1) // South wing (-Z): positiveFlank = East (+X), negative = West (-X)
                {
                    if (positiveFlank)
                    {
                        skipPosMin[1] = -aMax; skipPosMax[1] = -aMin;
                        BuildSideAnchorDepartmentStore(wingHalfW, wingHalfW + anchorDepth, -aMax, -aMin, doorSide: 0, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(9.5f, 0f, -centerDist), -90f, $"{anchorName} Entrance");
                    }
                    else
                    {
                        skipNegMin[1] = -aMax; skipNegMax[1] = -aMin;
                        BuildSideAnchorDepartmentStore(-(wingHalfW + anchorDepth), -wingHalfW, -aMax, -aMin, doorSide: 1, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(-9.5f, 0f, -centerDist), 90f, $"{anchorName} Entrance");
                    }
                }
                else if (wingIdx == 2) // East wing (+X): positiveFlank = North (+Z), negative = South (-Z)
                {
                    if (positiveFlank)
                    {
                        skipPosMin[2] = aMin; skipPosMax[2] = aMax;
                        BuildSideAnchorDepartmentStore(aMin, aMax, wingHalfW, wingHalfW + anchorDepth, doorSide: 2, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(centerDist, 0f, 9.5f), 180f, $"{anchorName} Entrance");
                    }
                    else
                    {
                        skipNegMin[2] = aMin; skipNegMax[2] = aMax;
                        BuildSideAnchorDepartmentStore(aMin, aMax, -(wingHalfW + anchorDepth), -wingHalfW, doorSide: 3, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(centerDist, 0f, -9.5f), 0f, $"{anchorName} Entrance");
                    }
                }
                else // West wing (-X): positiveFlank = North (+Z), negative = South (-Z)
                {
                    if (positiveFlank)
                    {
                        skipPosMin[3] = -aMax; skipPosMax[3] = -aMin;
                        BuildSideAnchorDepartmentStore(-aMax, -aMin, wingHalfW, wingHalfW + anchorDepth, doorSide: 2, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(-centerDist, 0f, 9.5f), 180f, $"{anchorName} Entrance");
                    }
                    else
                    {
                        skipNegMin[3] = -aMax; skipNegMax[3] = -aMin;
                        BuildSideAnchorDepartmentStore(-aMax, -aMin, -(wingHalfW + anchorDepth), -wingHalfW, doorSide: 3, anchorName, anchorCol, anchorLight, $"anchor_{anchorSlotNum}", anchorTheme);
                        TryAddSegwaySpawnPoint(new Vector3(-centerDist, 0f, -9.5f), 0f, $"{anchorName} Entrance");
                    }
                }
            }

            PlaceAnchorOnWingFlank(anchorWingA, positiveFlank: true,  shuffledThemes[0], 0);
            PlaceAnchorOnWingFlank(anchorWingB, positiveFlank: false, shuffledThemes[1], 1);
            PlaceAnchorOnWingFlank(anchorWingA, positiveFlank: false, shuffledThemes[2], 2);
            PlaceAnchorOnWingFlank(anchorWingB, positiveFlank: true,  shuffledThemes[3], 3);

            // Hoppable Mall Planters/Benches spaced cleanly down all 4 corridors (skipping inside Circular Rotundas!)
            BuildCrossPlanters(northLen, southLen, eastLen, westLen);

            // 2ND-FLOOR PERIMETER BALCONY WALKWAYS (5.2u wide) hugging BOTH outer edges of all 4 corridors + secondary outer-edge escalators!
            BuildCrossCorridor2FWalkwaysAndEscalators(atr, wingHalfW, northLen, southLen, eastLen, westLen, rotCoordMin, rotCoordMax, rotWing0, rotWing1);

            // Collect inline store slots along all 4 wings (respecting rotunda, anchor, & attached Control Room clearance!)
            CollectFlankSlotsZ(atr + 4f, northLen - 2f, wingHalfW, +1, 0, skipPosMin[0], skipPosMax[0], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);
            CollectFlankSlotsZ(atr + 4f, northLen - 2f, -wingHalfW, -1, 0, skipNegMin[0], skipNegMax[0], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);

            // South wing East flank (+1) stops at -(atr + 15f) to stay completely clear of the attached Control Room off Grand Court SE wall!
            CollectFlankSlotsZ(-(southLen - 2f), -(atr + 15f), wingHalfW, +1, 1, skipPosMin[1], skipPosMax[1], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);
            CollectFlankSlotsZ(-(southLen - 2f), -(atr + 4f), -wingHalfW, -1, 1, skipNegMin[1], skipNegMax[1], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);

            CollectFlankSlotsX(atr + 4f, eastLen - 2f, wingHalfW, +1, 2, skipPosMin[2], skipPosMax[2], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);
            CollectFlankSlotsX(atr + 4f, eastLen - 2f, -wingHalfW, -1, 2, skipNegMin[2], skipNegMax[2], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);

            CollectFlankSlotsX(-(westLen - 2f), -(atr + 4f), wingHalfW, +1, 3, skipPosMin[3], skipPosMax[3], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);
            CollectFlankSlotsX(-(westLen - 2f), -(atr + 4f), -wingHalfW, -1, 3, skipNegMin[3], skipNegMax[3], rng, inlineSlots, cornerSafeAbsMin: atr + 22f);

            // Seal Grand Court transitions & remaining corridor flanks (full Floor 1 height up to Floor2Y!)
            const float sealT = 1.0f;
            float sealH = Floor2Y - 0.3f;
            Color wallCol = BiomeWallColor;
            AddWallBox(wingHalfW, atr + 1.0f, atr, atr + 4.2f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 1.0f, -wingHalfW, atr, atr + 4.2f, 0f, sealH, wallCol, false);
            // South-East Grand Court wall splits cleanly around the physically attached Control Room PATROL doorway!
            BuildGrandCourtSouthWallWithControlRoomPortal(wingHalfW, atr + 1.0f, -atr - 1.2f, -atr, sealH, wallCol);
            AddWallBox(-atr - 1.0f, -wingHalfW, -atr - 4.2f, -atr, 0f, sealH, wallCol, false);
            AddWallBox(atr, atr + 4.2f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(atr, atr + 4.2f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);

            // Pitch-black exterior back-caps behind the 4 Grand Court corner walls
            CreatePitchBlackVoidBox("GrandCourtVoidNE", new Vector3((wingHalfW + atr) * 0.5f + 1f, sealH * 0.5f, atr + 4.7f), new Vector3(atr - wingHalfW + 4f, sealH + 4f, 1.0f));
            CreatePitchBlackVoidBox("GrandCourtVoidNW", new Vector3(-(wingHalfW + atr) * 0.5f - 1f, sealH * 0.5f, atr + 4.7f), new Vector3(atr - wingHalfW + 4f, sealH + 4f, 1.0f));
            CreatePitchBlackVoidBox("GrandCourtVoidSW", new Vector3(-(wingHalfW + atr) * 0.5f - 1f, sealH * 0.5f, -atr - 4.7f), new Vector3(atr - wingHalfW + 4f, sealH + 4f, 1.0f));

            SealCorridorSideZ(atr, northLen, wingHalfW, +1, inlineSlots, skipPosMin[0], skipPosMax[0], sealT, sealH, wallCol);
            SealCorridorSideZ(atr, northLen, -wingHalfW, -1, inlineSlots, skipNegMin[0], skipNegMax[0], sealT, sealH, wallCol);
            SealCorridorSideZ(-southLen, -atr, wingHalfW, +1, inlineSlots, skipPosMin[1], skipPosMax[1], sealT, sealH, wallCol);
            SealCorridorSideZ(-southLen, -atr, -wingHalfW, -1, inlineSlots, skipNegMin[1], skipNegMax[1], sealT, sealH, wallCol);

            SealCorridorSideX(atr, eastLen, wingHalfW, +1, inlineSlots, skipPosMin[2], skipPosMax[2], sealT, sealH, wallCol);
            SealCorridorSideX(atr, eastLen, -wingHalfW, -1, inlineSlots, skipNegMin[2], skipNegMax[2], sealT, sealH, wallCol);
            SealCorridorSideX(-westLen, -atr, wingHalfW, +1, inlineSlots, skipPosMin[3], skipPosMax[3], sealT, sealH, wallCol);
            SealCorridorSideX(-westLen, -atr, -wingHalfW, -1, inlineSlots, skipNegMin[3], skipNegMax[3], sealT, sealH, wallCol);

            // ALL 4 CORRIDOR DEAD-ENDS ALWAYS GET A FULL-WIDTH (34u) COMMERCIAL GLASS ENTRANCE BANK + LIGHT-TIGHT EXTERIOR!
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
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, Mathf.Lerp(atr + 12f, northLen - 14f, 0.55f)));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -Mathf.Lerp(atr + 12f, southLen - 14f, 0.55f)));
            ZombieSpawnPoints.Add(new Vector3(Mathf.Lerp(atr + 12f, eastLen - 14f, 0.55f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-Mathf.Lerp(atr + 12f, westLen - 14f, 0.55f), 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, 56f));
            ZombieSpawnPoints.Add(new Vector3(0f, 0f, -56f));
            ZombieSpawnPoints.Add(new Vector3(56f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-56f, 0f, 0f));

            // Segway stations along all 4 corridors (automatically skipped inside Food Courts!)
            TryAddSegwaySpawnPoint(new Vector3(-9.5f, 0f, Mathf.Min(58f, northLen * 0.42f)), 160f, "North Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(9.5f, 0f, -Mathf.Min(58f, southLen * 0.42f)), -20f, "South Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(Mathf.Min(58f, eastLen * 0.42f), 0f, 9.2f), -110f, "East Wing Mid Security");
            TryAddSegwaySpawnPoint(new Vector3(-Mathf.Min(58f, westLen * 0.42f), 0f, -9.2f), 70f, "West Wing Mid Security");

            TryAddSegwaySpawnPoint(new Vector3(-9.8f, 0f, northLen - 12f), 175f, "North Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(9.8f, 0f, -(southLen - 12f)), 5f, "South Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(eastLen - 12f, 0f, 9.5f), -95f, "East Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-(westLen - 12f), 0f, 9.5f), 95f, "West Plaza Entrance Security");
        }

        private void BuildHMallLayout(
            float atr,
            float wingHalfW,
            float doorSpan,
            System.Random rng,
            List<InlineStoreSlot> inlineSlots)
        {
            // MEGA-SCALE H-SHAPE MALL WITH 2 GRAND INTERSECTION CIRCULAR ROTUNDAS (R=25.5)!
            // Two long parallel N-S concourses at westLegX = -112 and eastLegX = +112 (each 34u wide),
            // meeting the East-West crossbar at two spacious R=25.5 Circular Rotundas (-112,0) and (+112,0)!
            // All 4 full-width 34u exterior doors sit at the 4 outer ends of the H-legs!
            const float legX = 112f;
            const float rotR = 25.5f;
            float westInnerX = -legX + wingHalfW; // -95
            float westOuterX = -legX - wingHalfW; // -129
            float eastInnerX = legX - wingHalfW;  // +95
            float eastOuterX = legX + wingHalfW;  // +129
            float crossbarJoinX = legX - rotR + 1.0f; // ~87.5

            float wNorthLen = 178f + rng.Next(0, 17);
            float wSouthLen = 178f + rng.Next(0, 17);
            float eNorthLen = 178f + rng.Next(0, 17);
            float eSouthLen = 178f + rng.Next(0, 17);

            // Authoritative walkable interiors: East-West crossbar + West N-S concourse + East N-S concourse
            Rect zoneCrossbar = new Rect(-legX - wingHalfW, -wingHalfW, (legX + wingHalfW) * 2f, wingHalfW * 2f);
            Rect zoneWestLeg  = new Rect(westOuterX, -(wSouthLen - 0.85f), wingHalfW * 2f, (wNorthLen - 0.85f) + (wSouthLen - 0.85f));
            Rect zoneEastLeg  = new Rect(eastInnerX, -(eSouthLen - 0.85f), wingHalfW * 2f, (eNorthLen - 0.85f) + (eSouthLen - 0.85f));
            InteriorZones.Add(zoneCrossbar); WalkableRectZones.Add(zoneCrossbar);
            InteriorZones.Add(zoneWestLeg);  WalkableRectZones.Add(zoneWestLeg);
            InteriorZones.Add(zoneEastLeg);  WalkableRectZones.Add(zoneEastLeg);

            // Extruded pillowed ceramic floor slabs strictly over H-Mall concourses (pitch-black void outside!)
            CreateFloorBox("HMallFloor_Crossbar", new Vector3(0f, -0.5f, 0f), new Vector3((legX + wingHalfW) * 2f + 1.0f, 1f, wingHalfW * 2f + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));
            CreateFloorBox("HMallFloor_WestLeg", new Vector3(-legX, -0.5f, (wNorthLen - wSouthLen) * 0.5f), new Vector3(wingHalfW * 2f + 1.0f, 1f, wNorthLen + wSouthLen + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));
            CreateFloorBox("HMallFloor_EastLeg", new Vector3(legX, -0.5f, (eNorthLen - eSouthLen) * 0.5f), new Vector3(wingHalfW * 2f + 1.0f, 1f, eNorthLen + eSouthLen + 1.0f), BiomeFloorColor, BiomeLightColor, smoothness: BiomeFloorSmoothness, tileScale: 0.55f, ceilingStripIntensity: BiomeCeilingStripIntensity, groutColor: new Color(0.24f, 0.26f, 0.30f));

            // Polished speckled terrazzo & marble inlay runner strips framing the extruded pillowed white ceramic concourses!
            Color nsRunnerCol = BiomeRunnerNsColor;
            Color ewRunnerCol = BiomeRunnerEwColor;
            Color terrazzoMarbleVein = new Color(0.20f, 0.24f, 0.30f);
            Color terrazzoBrassSeam = new Color(0.76f, 0.64f, 0.34f);
            CreateFloorBox("RunnerCrossbarE", new Vector3((atr + crossbarJoinX) * 0.5f, 0.02f, 0f), new Vector3(crossbarJoinX - atr, 0.04f, 7.4f), ewRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);
            CreateFloorBox("RunnerCrossbarW", new Vector3(-(atr + crossbarJoinX) * 0.5f, 0.02f, 0f), new Vector3(crossbarJoinX - atr, 0.04f, 7.4f), ewRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);
            CreateFloorBox("RunnerEastConcourse", new Vector3(legX, 0.02f, (eNorthLen - eSouthLen) * 0.5f), new Vector3(7.4f, 0.04f, eNorthLen + eSouthLen), nsRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);
            CreateFloorBox("RunnerWestConcourse", new Vector3(-legX, 0.02f, (wNorthLen - wSouthLen) * 0.5f), new Vector3(7.4f, 0.04f, wNorthLen + wSouthLen), nsRunnerCol, BiomeLightColor, smoothness: Mathf.Min(0.76f, BiomeFloorSmoothness + 0.06f), tileScale: 0.54f, ceilingStripIntensity: BiomeCeilingStripIntensity + 0.04f, groutColor: terrazzoBrassSeam, surfaceMode: 1, secondaryColor: terrazzoMarbleVein);

            // 2 LARGE CIRCULAR ROTUNDAS at the East (+112, 0) & West (-112, 0) H-Mall T-Intersections!
            bool eastIsFood = rng.Next(0, 2) == 0;
            BuildCircularRotunda("rotunda_east_hub", eastIsFood ? RotundaType.FoodCourtRotunda : RotundaType.ShopRotunda,
                new Vector3(legX, 0f, 0f), rotR, new[] { 90f, 270f, 180f }, rng);
            BuildCircularRotunda("rotunda_west_hub", eastIsFood ? RotundaType.ShopRotunda : RotundaType.FoodCourtRotunda,
                new Vector3(-legX, 0f, 0f), rotR, new[] { 90f, 270f, 0f }, rng);

            // Planter benches along the crossbar & both parallel N-S concourses (clear of rotundas & entrances!)
            BuildPlanterBench(new Vector3(64f, 0f, 0f), alongZ: false);
            BuildPlanterBench(new Vector3(-64f, 0f, 0f), alongZ: false);
            float[] legStops = { 66f, 126f };
            for (int i = 0; i < legStops.Length; i++)
            {
                float d = legStops[i];
                if (d < eNorthLen - 24f) BuildPlanterBench(new Vector3(legX, 0f, d), alongZ: true);
                if (d < eSouthLen - 24f) BuildPlanterBench(new Vector3(legX, 0f, -d), alongZ: true);
                if (d < wNorthLen - 24f) BuildPlanterBench(new Vector3(-legX, 0f, d), alongZ: true);
                if (d < wSouthLen - 24f) BuildPlanterBench(new Vector3(-legX, 0f, -d), alongZ: true);
            }

            // Ceiling lights along crossbar + East & West N-S concourses
            float trimY = Floor2Y - 0.82f;
            BuildConcourseWingLightsX(0f, atr + 3.0f, crossbarJoinX - 1.5f, wingHalfW, trimY, 0.34f, 0.20f);
            BuildConcourseWingLightsX(0f, -(crossbarJoinX - 1.5f), -(atr + 3.0f), wingHalfW, trimY, 0.34f, 0.20f);
            BuildConcourseWingLightsZ(legX, -(eSouthLen - 1.5f), eNorthLen - 1.5f, wingHalfW, trimY, 0.34f, 0.20f);
            BuildConcourseWingLightsZ(-legX, -(wSouthLen - 1.5f), wNorthLen - 1.5f, wingHalfW, trimY, 0.34f, 0.20f);

            // 2ND-FLOOR PERIMETER BALCONY WALKWAYS along crossbar & both H-legs + secondary outer-edge escalators!
            BuildHMall2FWalkwaysAndEscalators(atr, legX, rotR, wingHalfW, eNorthLen, eSouthLen, wNorthLen, wSouthLen);

            // 4 Side-Branched Procedural Anchor Megastore Themes (Spec 033) on all 4 outer flanks of the East & West H-legs!
            float anchorE0 = 56f, anchorE1 = 104f;
            float anchorW0 = -104f, anchorW1 = -56f;
            float anchorES0 = -104f, anchorES1 = -56f;
            float anchorWN0 = 56f, anchorWN1 = 104f;
            AnchorTheme[] hThemes = BuildShuffledAnchorThemes(rng);
            GetAnchorThemeStyle(hThemes[0], out string anchorName0, out Color anchorCol0, out StoreLightStyle anchorLight0);
            GetAnchorThemeStyle(hThemes[1], out string anchorName1, out Color anchorCol1, out StoreLightStyle anchorLight1);
            GetAnchorThemeStyle(hThemes[2], out string anchorName2, out Color anchorCol2, out StoreLightStyle anchorLight2);
            GetAnchorThemeStyle(hThemes[3], out string anchorName3, out Color anchorCol3, out StoreLightStyle anchorLight3);
            const float anchorDepth = 44f;
            BuildSideAnchorDepartmentStore(
                eastOuterX, eastOuterX + anchorDepth, anchorE0, anchorE1,
                doorSide: 0, anchorName0, anchorCol0, anchorLight0, "anchor_0", hThemes[0]);
            BuildSideAnchorDepartmentStore(
                westOuterX - anchorDepth, westOuterX, anchorW0, anchorW1,
                doorSide: 1, anchorName1, anchorCol1, anchorLight1, "anchor_1", hThemes[1]);
            BuildSideAnchorDepartmentStore(
                eastOuterX, eastOuterX + anchorDepth, anchorES0, anchorES1,
                doorSide: 0, anchorName2, anchorCol2, anchorLight2, "anchor_2", hThemes[2]);
            BuildSideAnchorDepartmentStore(
                westOuterX - anchorDepth, westOuterX, anchorWN0, anchorWN1,
                doorSide: 1, anchorName3, anchorCol3, anchorLight3, "anchor_3", hThemes[3]);

            // Collect inline store slots cleanly across all H-Mall flanks with zero overlap with rotundas or anchors:
            float cbSlotEnd = legX - rotR - 4.0f;
            CollectFlankSlotsX(atr + 4f, cbSlotEnd, wingHalfW, +1, 2, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 18);
            CollectFlankSlotsX(atr + 4f, cbSlotEnd, -wingHalfW, -1, 2, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 18);
            CollectFlankSlotsX(-cbSlotEnd, -(atr + 4f), wingHalfW, +1, 3, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 18);
            CollectFlankSlotsX(-cbSlotEnd, -(atr + 4f), -wingHalfW, -1, 3, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 9999f, maxDepthOverride: 18);

            // East N-S concourse OUTER flank (skipping rotunda AND both East Anchors)
            float rotSkipZ = rotR + 1.5f;
            CollectFlankSlotsZ(rotSkipZ, eNorthLen - 2f, eastOuterX, +1, 0, anchorE0, anchorE1, rng, inlineSlots, cornerSafeAbsMin: 0f);
            CollectFlankSlotsZ(-(eSouthLen - 2f), -rotSkipZ, eastOuterX, +1, 0, anchorES0, anchorES1, rng, inlineSlots, cornerSafeAbsMin: 0f);
            // East N-S concourse INNER flank (stopping clear of crossbar/rotunda |z| >= 38f!)
            CollectFlankSlotsZ(38f, eNorthLen - 2f, eastInnerX, -1, 0, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 48f, maxDepthOverride: 19);
            CollectFlankSlotsZ(-(eSouthLen - 2f), -38f, eastInnerX, -1, 0, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 48f, maxDepthOverride: 19);

            // West N-S concourse OUTER flank (skipping rotunda AND both West Anchors)
            CollectFlankSlotsZ(rotSkipZ, wNorthLen - 2f, westOuterX, -1, 1, anchorWN0, anchorWN1, rng, inlineSlots, cornerSafeAbsMin: 0f);
            CollectFlankSlotsZ(-(wSouthLen - 2f), -rotSkipZ, westOuterX, -1, 1, anchorW0, anchorW1, rng, inlineSlots, cornerSafeAbsMin: 0f);
            // West N-S concourse INNER flank (stopping clear of crossbar/rotunda |z| >= 38f!)
            CollectFlankSlotsZ(38f, wNorthLen - 2f, westInnerX, +1, 1, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 48f, maxDepthOverride: 19);
            CollectFlankSlotsZ(-(wSouthLen - 2f), -38f, westInnerX, +1, 1, 9999f, -9999f, rng, inlineSlots, cornerSafeAbsMin: 48f, maxDepthOverride: 19);

            // Seal Grand Court North & South solid perimeter walls (South splits cleanly for attached Control Room PATROL door!)
            const float sealT = 1.0f;
            float sealH = Floor2Y - 0.3f;
            Color wallCol = BiomeWallColor;
            AddWallBox(-atr - 1.0f, atr + 1.0f, atr, atr + 1.4f, 0f, sealH + 4.0f, wallCol, false);
            BuildGrandCourtSouthWallWithControlRoomPortal(-atr - 1.0f, atr + 1.0f, -atr - 1.4f, -atr, sealH + 4.0f, wallCol);
            CreatePitchBlackVoidBox("HMallGrandCourtVoidN", new Vector3(0f, sealH * 0.5f, atr + 2.0f), new Vector3(atr * 2f + 4f, sealH + 6f, 1.0f));
            // Grand Court East/West transitions into crossbar
            AddWallBox(atr, atr + 4.2f, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(atr, atr + 4.2f, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr, wingHalfW, atr + 1.0f, 0f, sealH, wallCol, false);
            AddWallBox(-atr - 4.2f, -atr, -atr - 1.0f, -wingHalfW, 0f, sealH, wallCol, false);

            // Seal crossbar flanks up to the circular rotunda rims & both parallel N-S concourse flanks outside [-rotSkipZ..+rotSkipZ]!
            SealCorridorSideX(atr, legX - rotR, wingHalfW, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(atr, legX - rotR, -wingHalfW, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(-(legX - rotR), -atr, wingHalfW, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideX(-(legX - rotR), -atr, -wingHalfW, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);

            SealCorridorSideZ(rotSkipZ - 0.5f, eNorthLen, eastOuterX, +1, inlineSlots, anchorE0, anchorE1, sealT, sealH, wallCol);
            SealCorridorSideZ(-eSouthLen, -(rotSkipZ - 0.5f), eastOuterX, +1, inlineSlots, anchorES0, anchorES1, sealT, sealH, wallCol);
            SealCorridorSideZ(rotSkipZ - 0.5f, eNorthLen, eastInnerX, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-eSouthLen, -(rotSkipZ - 0.5f), eastInnerX, -1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);

            SealCorridorSideZ(rotSkipZ - 0.5f, wNorthLen, westOuterX, -1, inlineSlots, anchorWN0, anchorWN1, sealT, sealH, wallCol);
            SealCorridorSideZ(-wSouthLen, -(rotSkipZ - 0.5f), westOuterX, -1, inlineSlots, anchorW0, anchorW1, sealT, sealH, wallCol);
            SealCorridorSideZ(rotSkipZ - 0.5f, wNorthLen, westInnerX, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);
            SealCorridorSideZ(-wSouthLen, -(rotSkipZ - 0.5f), westInnerX, +1, inlineSlots, 9999f, -9999f, sealT, sealH, wallCol);

            // ALL 4 OUTER H-LEG DEAD-ENDS GET FULL-WIDTH (34u) COMMERCIAL GLASS ENTRANCES + LIGHT-TIGHT DAYTIME PARKING LOTS!
            BuildFullWidthCorridorEntrance("NORTH-EAST PLAZA ENTRANCE", new Vector3(legX, 0f, eNorthLen), Vector3.back, doorSpan, rng);
            BuildFullWidthCorridorEntrance("SOUTH-EAST PLAZA ENTRANCE", new Vector3(legX, 0f, -eSouthLen), Vector3.forward, doorSpan, rng);
            BuildFullWidthCorridorEntrance("NORTH-WEST PLAZA ENTRANCE", new Vector3(-legX, 0f, wNorthLen), Vector3.back, doorSpan, rng);
            BuildFullWidthCorridorEntrance("SOUTH-WEST PLAZA ENTRANCE", new Vector3(-legX, 0f, -wSouthLen), Vector3.forward, doorSpan, rng);

            // Secret Backrooms door tucked on the solid North Grand Court wall
            BackroomsDoorPosition = new Vector3(-18f, 0f, atr - 0.15f);
            CreateBox("PinnedBackroomsDoor", new Vector3(-18f, 1.9f, atr - 0.15f), new Vector3(2.6f, 3.8f, 0.45f), new Color(0.92f, 0.78f, 0.24f), 0.35f);

            // Zone-distributed zombie spawn points across H-Mall concourses & crossbar
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, eNorthLen - 8f));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, -(eSouthLen - 8f)));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, wNorthLen - 8f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, -(wSouthLen - 8f)));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, 88f));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, -88f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, 88f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, -88f));
            ZombieSpawnPoints.Add(new Vector3(legX, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-legX, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(64f, 0f, 0f));
            ZombieSpawnPoints.Add(new Vector3(-64f, 0f, 0f));

            // Segway spawn points along crossbar, H-legs, entrances & Anchor archways
            TryAddSegwaySpawnPoint(new Vector3(64f, 0f, 9.2f), -110f, "East Crossbar Security");
            TryAddSegwaySpawnPoint(new Vector3(-64f, 0f, -9.2f), 70f, "West Crossbar Security");
            TryAddSegwaySpawnPoint(new Vector3(legX - 9.5f, 0f, eNorthLen - 12f), 175f, "NE Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(legX + 9.5f, 0f, -(eSouthLen - 12f)), 5f, "SE Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-legX - 9.5f, 0f, wNorthLen - 12f), 175f, "NW Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(-legX + 9.5f, 0f, -(wSouthLen - 12f)), 5f, "SW Plaza Entrance Security");
            TryAddSegwaySpawnPoint(new Vector3(legX + 9.5f, 0f, (anchorE0 + anchorE1) * 0.5f), -90f, $"{anchorName0} Entrance");
            TryAddSegwaySpawnPoint(new Vector3(-legX - 9.5f, 0f, (anchorW0 + anchorW1) * 0.5f), 90f, $"{anchorName1} Entrance");
            TryAddSegwaySpawnPoint(new Vector3(legX + 9.5f, 0f, (anchorES0 + anchorES1) * 0.5f), -90f, $"{anchorName2} Entrance");
            TryAddSegwaySpawnPoint(new Vector3(-legX - 9.5f, 0f, (anchorWN0 + anchorWN1) * 0.5f), 90f, $"{anchorName3} Entrance");
        }

        private void PopulateSlotsWithRooms(List<InlineStoreSlot> inlineSlots, System.Random rng)
        {
            // 1. Only allocate a fallback Floor 1 inline Food Court slot if no 1F FoodCourtRotunda was built
            bool hasFloor1FoodCourt = false;
            for (int f = 0; f < FoodCourts.Count; f++)
            {
                if (FoodCourts[f].FloorY < 1.0f) { hasFloor1FoodCourt = true; break; }
            }

            int foodCourtSlotIndex = -1;
            if (!hasFloor1FoodCourt && inlineSlots.Count > 0)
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
            int maxD = Mathf.Max(18, maxDepthOverride + 2);
            int minD = Mathf.Min(16, maxD - 1);
            while (cursor + 18f < zEnd)
            {
                float len = Mathf.Min(zEnd - cursor, rng.Next(20, 26));
                float depth = rng.Next(minD, Mathf.Max(minD + 1, maxD));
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
            int maxD = Mathf.Max(18, maxDepthOverride + 2);
            int minD = Mathf.Min(16, maxD - 1);
            while (cursor + 18f < xEnd)
            {
                float len = Mathf.Min(xEnd - cursor, rng.Next(20, 26));
                float depth = rng.Next(minD, Mathf.Max(minD + 1, maxD));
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
            float backX = dirX > 0 ? (xB + 0.45f) : (xA - 0.45f);
            for (int i = 0; i < occupied.Count; i++)
            {
                if (occupied[i].x > cur + 0.25f)
                {
                    AddWallBox(xA, xB, cur, occupied[i].x, 0f, h, col, false);
                    CreatePitchBlackVoidBox("CorridorBackVoidZ", new Vector3(backX, h * 0.5f, (cur + occupied[i].x) * 0.5f), new Vector3(0.7f, h + 4f, (occupied[i].x - cur) + 0.4f));
                }
                cur = Mathf.Max(cur, occupied[i].y);
            }
            if (zMax > cur + 0.25f)
            {
                AddWallBox(xA, xB, cur, zMax, 0f, h, col, false);
                CreatePitchBlackVoidBox("CorridorBackVoidZ", new Vector3(backX, h * 0.5f, (cur + zMax) * 0.5f), new Vector3(0.7f, h + 4f, (zMax - cur) + 0.4f));
            }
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
            float backZ = dirZ > 0 ? (zB + 0.45f) : (zA - 0.45f);
            for (int i = 0; i < occupied.Count; i++)
            {
                if (occupied[i].x > cur + 0.25f)
                {
                    AddWallBox(cur, occupied[i].x, zA, zB, 0f, h, col, false);
                    CreatePitchBlackVoidBox("CorridorBackVoidX", new Vector3((cur + occupied[i].x) * 0.5f, h * 0.5f, backZ), new Vector3((occupied[i].x - cur) + 0.4f, h + 4f, 0.7f));
                }
                cur = Mathf.Max(cur, occupied[i].y);
            }
            if (xMax > cur + 0.25f)
            {
                AddWallBox(cur, xMax, zA, zB, 0f, h, col, false);
                CreatePitchBlackVoidBox("CorridorBackVoidX", new Vector3((cur + xMax) * 0.5f, h * 0.5f, backZ), new Vector3((xMax - cur) + 0.4f, h + 4f, 0.7f));
            }
        }

        private void PopulateCommonSegwaySpawnPoints(float mezMid)
        {
            // Grand Court near the center fountain
            TryAddSegwaySpawnPoint(new Vector3(8.2f, 0f, 8.0f), -135f, "Grand Court Fountain");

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
            // Grand Court 2F mezzanine inner soffit bright-white cove light bars + warm recessed soffit downlights (tracked in UpperFloorOccluders)
            float coveY = Floor2Y - 0.36f;
            float coveSpan = WellHalf * 2f - 0.4f;
            RegisterUpperOccluderBox("AtriumCoveLightN", new Vector3(0f, coveY, WellHalf + 0.05f), new Vector3(coveSpan, 0.16f, 0.24f), CeilingFixtureWhite, 1.35f);
            RegisterUpperOccluderBox("AtriumCoveLightS", new Vector3(0f, coveY, -WellHalf - 0.05f), new Vector3(coveSpan, 0.16f, 0.24f), CeilingFixtureWhite, 1.35f);
            RegisterUpperOccluderBox("AtriumCoveLightE", new Vector3(WellHalf + 0.05f, coveY, 0f), new Vector3(0.24f, 0.16f, coveSpan), CeilingFixtureWhite, 1.35f);
            RegisterUpperOccluderBox("AtriumCoveLightW", new Vector3(-WellHalf - 0.05f, coveY, 0f), new Vector3(0.24f, 0.16f, coveSpan), CeilingFixtureWhite, 1.35f);

            // Warm recessed brass-bezel soffit downlights glowing beneath the Grand Court 2F overhang
            Color brassBezel = new Color(0.88f, 0.72f, 0.32f);
            Color warmSoffitLens = new Color(1.00f, 0.91f, 0.72f);
            float soffitY = Floor2Y - 0.58f;
            float ringDist = WellHalf + 4.8f;
            for (int i = -3; i <= 3; i++)
            {
                float p = i * 11.5f;
                Vector3[] spots =
                {
                    new Vector3(p, soffitY, ringDist),
                    new Vector3(p, soffitY, -ringDist),
                    new Vector3(ringDist, soffitY, p),
                    new Vector3(-ringDist, soffitY, p)
                };
                for (int s = 0; s < spots.Length; s++)
                {
                    var occ = new OccluderGroup
                    {
                        Label = $"AtriumSoffitDownlight_{i}_{s}",
                        IsEscalator = false,
                        WorldBounds = new Bounds(spots[s], new Vector3(1.1f, 0.35f, 1.1f))
                    };
                    var bezel = CreateOrganicPart($"SoffitBezel_{i}_{s}", OrganicMeshKind.Cylinder, _mallRoot.transform, spots[s], new Vector3(0.82f, 0.10f, 0.82f), brassBezel, smoothness: 0.82f, metallic: 0.82f, worldSpace: true);
                    var lens = CreateOrganicPart($"SoffitLens_{i}_{s}", OrganicMeshKind.Cylinder, _mallRoot.transform, spots[s] - Vector3.up * 0.04f, new Vector3(0.60f, 0.06f, 0.60f), warmSoffitLens, emissiveStrength: 1.45f, worldSpace: true);
                    var bmr = bezel.GetComponent<MeshRenderer>(); if (bmr != null) occ.Renderers.Add(bmr);
                    var lmr = lens.GetComponent<MeshRenderer>(); if (lmr != null) occ.Renderers.Add(lmr);
                    UpperFloorOccluders.Add(occ);
                }
            }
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
            Color fixCol = BiomeCeilingFixtureColor;
            bool isFlooded = BiomeType == MallBiomeType.FloodedMall;
            float trimGlow = isFlooded ? 0.85f : 1.40f;
            int idx = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = centerX + side * (wingHalfW - 0.24f);
                CreateBox("ConcourseCeilingTrimZ", new Vector3(x, y, midZ), new Vector3(width, height, span), fixCol, trimGlow);
                for (float z = zMin + 4.5f; z <= zMax - 3.0f; z += 9.5f)
                {
                    var sconce = CreateBox("ConcourseLightSconceZ", new Vector3(centerX + side * (wingHalfW - 1.25f), y + 0.14f, z), new Vector3(1.85f, 0.14f, 0.32f), fixCol, isFlooded ? 1.05f : 1.45f);
                    if (isFlooded && (idx % 3 == 0))
                    {
                        var mr = sconce.GetComponent<MeshRenderer>();
                        if (mr != null) _flickerFixtures.Add(mr);
                    }
                    idx++;
                }
            }
        }

        private void BuildConcourseWingLightsX(float centerZ, float xMin, float xMax, float wingHalfW, float y, float width, float height)
        {
            float span = xMax - xMin;
            if (span < 2f) return;
            float midX = (xMin + xMax) * 0.5f;
            Color fixCol = BiomeCeilingFixtureColor;
            bool isFlooded = BiomeType == MallBiomeType.FloodedMall;
            float trimGlow = isFlooded ? 0.85f : 1.40f;
            int idx = 0;
            for (int side = -1; side <= 1; side += 2)
            {
                float z = centerZ + side * (wingHalfW - 0.24f);
                CreateBox("ConcourseCeilingTrimX", new Vector3(midX, y, z), new Vector3(span, height, width), fixCol, trimGlow);
                for (float x = xMin + 4.5f; x <= xMax - 3.0f; x += 9.5f)
                {
                    var sconce = CreateBox("ConcourseLightSconceX", new Vector3(x, y + 0.14f, centerZ + side * (wingHalfW - 1.25f)), new Vector3(0.32f, 0.14f, 1.85f), fixCol, isFlooded ? 1.05f : 1.45f);
                    if (isFlooded && (idx % 3 == 0))
                    {
                        var mr = sconce.GetComponent<MeshRenderer>();
                        if (mr != null) _flickerFixtures.Add(mr);
                    }
                    idx++;
                }
            }
        }

        private void BuildUpperDeck(string label, float minX, float maxX, float minZ, float maxZ, Color color)
        {
            if (maxX - minX < 0.25f || maxZ - minZ < 0.25f) return;
            Ramps.Add(new RampVolume { MinX = minX, MaxX = maxX, MinZ = minZ, MaxZ = maxZ, LowY = Floor2Y, HighY = Floor2Y, AscendDir = -1 });
            Floor2OverhangZones.Add(new Rect(minX, minZ, maxX - minX, maxZ - minZ));
            Floor2WalkwayCount++;

            Vector3 center = new Vector3((minX + maxX) * 0.5f, Floor2Y - 0.28f, (minZ + maxZ) * 0.5f);
            Vector3 scale = new Vector3(maxX - minX, 0.56f, maxZ - minZ);
            Color deckCol = (color == MallTerrazzoColor) ? BiomeFloorColor : color;
            var go = CreateFloorBox(label, center, scale,
                deckCol, BiomeLightColor, smoothness: Mathf.Min(0.70f, BiomeFloorSmoothness), tileScale: 0.62f, ceilingStripIntensity: BiomeCeilingStripIntensity);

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

                // Warm recessed 2F balcony soffit downlights underneath wide 2F corridor walkways & balconies
                float spanX = maxX - minX;
                float spanZ = maxZ - minZ;
                if (spanX >= 6.0f && spanZ >= 6.0f)
                {
                    bool longerZ = spanZ >= spanX;
                    float majorLen = longerZ ? spanZ : spanX;
                    int lightCount = Mathf.Clamp(Mathf.FloorToInt(majorLen / 16.0f), 1, 4);
                    Color brassBezel = new Color(0.88f, 0.72f, 0.32f);
                    Color warmLens = new Color(1.00f, 0.90f, 0.70f);
                    float soffitY = Floor2Y - 0.58f;
                    for (int k = 0; k < lightCount; k++)
                    {
                        float frac = (k + 0.5f) / lightCount;
                        float lx = longerZ ? center.x : Mathf.Lerp(minX + 2.5f, maxX - 2.5f, frac);
                        float lz = longerZ ? Mathf.Lerp(minZ + 2.5f, maxZ - 2.5f, frac) : center.z;
                        var bez = CreateOrganicPart($"{label}_SoffitBezel_{k}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(lx, soffitY, lz), new Vector3(0.76f, 0.08f, 0.76f), brassBezel, smoothness: 0.80f, metallic: 0.82f, worldSpace: true);
                        var lns = CreateOrganicPart($"{label}_SoffitLens_{k}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(lx, soffitY - 0.03f, lz), new Vector3(0.56f, 0.05f, 0.56f), warmLens, emissiveStrength: 1.40f, worldSpace: true);
                        var bmr = bez.GetComponent<MeshRenderer>(); if (bmr != null) grp.Renderers.Add(bmr);
                        var lmr = lns.GetComponent<MeshRenderer>(); if (lmr != null) grp.Renderers.Add(lmr);
                    }
                }

                UpperFloorOccluders.Add(grp);
            }
        }

        /// <summary>
        /// Builds a GRAND WIDE ARCHITECTURAL MALL STAIRCASE WITH FLAT MID-LEVEL LANDING (Spec 024 / Spec 027):
        /// - Width = 13.0u (matching the widened 2F balconies!),
        /// - Lower flight (0 -> 7.25u) + spacious polished terrazzo mid-level landing (y = 7.25u, ~6.5u deep) + upper flight (7.25u -> 14.5u),
        /// - Chunky beveled stone treads, dark-granite risers, warm brass nosing strips & warm recessed under-tread LED strip lights on every step,
        /// - Thick brushed-steel & tempered-glass balustrades w/ warm LED handrail strips & gleaming brass-capped newel posts,
        /// - Smooth underlying 3-segment walkable RampVolumes so players, Segways & Romero zombies climb cleanly,
        /// - 100% registered in EscalatorOccluders for full sightline occlusion culling!
        /// </summary>
        private void BuildEscalator(string label, float minX, float maxX, float minZ, float maxZ, int dir, Color railAccent)
        {
            float cx = (minX + maxX) * 0.5f, cz = (minZ + maxZ) * 0.5f;
            float dx = maxX - minX, dz = maxZ - minZ;
            bool alongX = (dir == 0 || dir == 1);
            float totalRun = alongX ? dx : dz;
            float width = alongX ? dz : dx;
            float midY = Floor2Y * 0.5f; // 7.25f

            float landingDepth = Mathf.Clamp(totalRun * 0.22f, 5.2f, 6.8f);
            float flightRun = Mathf.Max(4.0f, (totalRun - landingDepth) * 0.5f);
            const float seamOverlap = 0.30f;

            // Compute start -> end coordinates along the ascending axis
            float axisStart, axisEnd, axisSign;
            if (dir == 0) { axisStart = minX; axisEnd = maxX; axisSign = 1f; }
            else if (dir == 1) { axisStart = maxX; axisEnd = minX; axisSign = -1f; }
            else if (dir == 2) { axisStart = minZ; axisEnd = maxZ; axisSign = 1f; }
            else { axisStart = maxZ; axisEnd = minZ; axisSign = -1f; }

            float lowEnd = axisStart + axisSign * flightRun;
            float landEnd = lowEnd + axisSign * landingDepth;

            // 3 Seamless Walkable RampVolumes: Lower Flight -> Flat Mid-Level Landing -> Upper Flight!
            void AddAxisRamp(float a0, float a1, float lowY, float highY, int rampDir, bool isLanding)
            {
                float lo = Mathf.Min(a0, a1);
                float hi = Mathf.Max(a0, a1);
                if (alongX)
                {
                    Ramps.Add(new RampVolume { MinX = lo, MaxX = hi, MinZ = minZ, MaxZ = maxZ, LowY = lowY, HighY = highY, AscendDir = rampDir, IsStairLanding = isLanding });
                }
                else
                {
                    Ramps.Add(new RampVolume { MinX = minX, MaxX = maxX, MinZ = lo, MaxZ = hi, LowY = lowY, HighY = highY, AscendDir = rampDir, IsStairLanding = isLanding });
                }
            }

            AddAxisRamp(axisStart, lowEnd + axisSign * seamOverlap, 0f, midY, dir, false);
            AddAxisRamp(lowEnd - axisSign * seamOverlap, landEnd + axisSign * seamOverlap, midY, midY, -1, true);
            AddAxisRamp(landEnd - axisSign * seamOverlap, axisEnd, midY, Floor2Y, dir, false);

            var occ = new OccluderGroup
            {
                Label = label,
                IsEscalator = true,
                WorldBounds = new Bounds(
                    new Vector3(cx, (Floor2Y + 1.2f) * 0.5f, cz),
                    new Vector3(dx, Floor2Y + 1.2f, dz))
            };

            Color treadStone = Color.Lerp(BiomeFloorColor, new Color(0.92f, 0.90f, 0.86f), 0.45f);
            Color riserGranite = DarkGraniteBaseboard;
            Color brassNosing = new Color(0.92f, 0.76f, 0.34f);
            Color brushedSteel = new Color(0.76f, 0.80f, 0.86f);
            Color warmHandrailLed = new Color(1.00f, 0.88f, 0.62f);
            Color underTreadLed = new Color(1.00f, 0.90f, 0.66f);
            Material glassMat = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f), 0.88f);

            void RegisterPart(GameObject go)
            {
                if (go == null) return;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) occ.Renderers.Add(mr);
            }

            Vector3 AxisPoint(float axisCoord, float y, float lateralOff = 0f)
            {
                return alongX
                    ? new Vector3(axisCoord, y, cz + lateralOff)
                    : new Vector3(cx + lateralOff, y, axisCoord);
            }

            Vector3 AxisScale(float alongSize, float h, float acrossSize)
            {
                return alongX
                    ? new Vector3(alongSize, h, acrossSize)
                    : new Vector3(acrossSize, h, alongSize);
            }

            float flightHyp = Mathf.Sqrt(flightRun * flightRun + midY * midY);
            float flightAng = Mathf.Atan2(midY, flightRun) * Mathf.Rad2Deg;
            Quaternion flightSlopeRot;
            if (dir == 0) flightSlopeRot = Quaternion.Euler(0f, 0f, flightAng);
            else if (dir == 1) flightSlopeRot = Quaternion.Euler(0f, 0f, -flightAng);
            else if (dir == 2) flightSlopeRot = Quaternion.Euler(-flightAng, 0f, 0f);
            else flightSlopeRot = Quaternion.Euler(flightAng, 0f, 0f);

            // Helper to build one stepped flight (12 chunky beveled treads + dark-granite risers + brass nosings + under-tread LED strips!)
            void BuildSteppedFlight(string flightTag, float fStart, float fEnd, float yLow, float yHigh)
            {
                const int steps = 12;
                float stepRun = Mathf.Abs(fEnd - fStart) / steps;
                float stepRise = (yHigh - yLow) / steps;
                float fMid = (fStart + fEnd) * 0.5f;
                float yMid = (yLow + yHigh) * 0.5f;

                // Structural sloped concrete/granite stringer undercarriage (gives grand staircase real architectural mass!)
                var under = CreateBox($"{label}_{flightTag}_Stringer", AxisPoint(fMid, yMid - 0.52f), AxisScale(flightHyp + 0.2f, 0.62f, width - 0.12f), riserGranite, smoothness: 0.45f);
                under.transform.rotation = flightSlopeRot;
                RegisterPart(under);

                // 12 chunky visible stepped stone treads, dark-granite risers, brass nosings & warm recessed under-tread LED strips!
                for (int s = 0; s < steps; s++)
                {
                    float sA = fStart + axisSign * ((s + 0.5f) * stepRun);
                    float topY = yLow + (s + 1) * stepRise;
                    float frontEdgeA = fStart + axisSign * (s * stepRun + 0.05f);

                    var tread = CreateBox($"{label}_{flightTag}_Tread_{s}",
                        AxisPoint(sA, topY - stepRise * 0.28f),
                        AxisScale(stepRun + 0.14f, stepRise * 0.56f, width - 0.46f),
                        treadStone, smoothness: 0.54f);
                    RegisterPart(tread);

                    var riser = CreateBox($"{label}_{flightTag}_Riser_{s}",
                        AxisPoint(fStart + axisSign * (s * stepRun + 0.08f), topY - stepRise * 0.56f),
                        AxisScale(0.16f, stepRise * 0.88f, width - 0.52f),
                        riserGranite, smoothness: 0.65f);
                    RegisterPart(riser);

                    // Warm recessed under-tread LED strip tucked right beneath EVERY overhanging step nosing!
                    var treadLed = CreateBox($"{label}_{flightTag}_UnderTreadLed_{s}",
                        AxisPoint(frontEdgeA - axisSign * 0.02f, topY - 0.11f),
                        AxisScale(0.08f, 0.055f, width - 0.72f),
                        underTreadLed, emissiveStrength: 1.35f);
                    RegisterPart(treadLed);
                    StairLedCount++;

                    // Warm brushed-brass step nosing accent on every even step for crisp depth readability!
                    if (s % 2 == 0)
                    {
                        var nose = CreateBox($"{label}_{flightTag}_Nose_{s}",
                            AxisPoint(frontEdgeA + axisSign * 0.03f, topY - 0.025f),
                            AxisScale(0.11f, 0.065f, width - 0.60f),
                            brassNosing, emissiveStrength: 0.15f, smoothness: 0.82f, metallic: 0.84f);
                        RegisterPart(nose);
                    }
                }

                // Thick brushed-steel & glass balustrades on BOTH outer edges of this flight
                float railOff = width * 0.5f - 0.22f;
                for (int side = -1; side <= 1; side += 2)
                {
                    float lat = side * railOff;

                    // Heavy outer steel stringer curb
                    var curb = CreateBox($"{label}_{flightTag}_Curb_{side}",
                        AxisPoint(fMid, yMid + 0.12f, lat),
                        AxisScale(flightHyp + 0.2f, 0.36f, 0.36f),
                        brushedSteel, smoothness: 0.72f, metallic: 0.76f);
                    curb.transform.rotation = flightSlopeRot;
                    RegisterPart(curb);

                    // Tempered glass balustrade panel (with Spec 027 architectural plate-glass reflection streaks!)
                    var glass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    glass.name = $"{label}_{flightTag}_Glass_{side}";
                    glass.transform.SetParent(_mallRoot.transform, false);
                    glass.transform.position = AxisPoint(fMid, yMid + 0.68f, lat);
                    glass.transform.rotation = flightSlopeRot;
                    glass.transform.localScale = AxisScale(flightHyp, 0.76f, 0.10f);
                    var gCol = glass.GetComponent<Collider>();
                    if (gCol != null) Destroy(gCol);
                    var gMr = glass.GetComponent<MeshRenderer>();
                    gMr.sharedMaterial = glassMat;
                    gMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    gMr.receiveShadows = true;
                    occ.Renderers.Add(gMr);

                    // Chunky brushed-steel top handrail + warm LED underside strip
                    var handrail = CreateBox($"{label}_{flightTag}_Handrail_{side}",
                        AxisPoint(fMid, yMid + 1.12f, lat),
                        AxisScale(flightHyp + 0.25f, 0.14f, 0.24f),
                        railAccent, smoothness: 0.80f, metallic: 0.82f);
                    handrail.transform.rotation = flightSlopeRot;
                    RegisterPart(handrail);

                    var ledStrip = CreateBox($"{label}_{flightTag}_HandrailLed_{side}",
                        AxisPoint(fMid, yMid + 1.02f, lat),
                        AxisScale(flightHyp - 0.2f, 0.06f, 0.12f),
                        warmHandrailLed, emissiveStrength: 1.15f);
                    ledStrip.transform.rotation = flightSlopeRot;
                    RegisterPart(ledStrip);
                }
            }

            // Build Lower Flight (0 -> 7.25f) and Upper Flight (7.25f -> 14.5f)
            BuildSteppedFlight("Lower", axisStart, lowEnd, 0f, midY);
            BuildSteppedFlight("Upper", landEnd, axisEnd, midY, Floor2Y);

            // SPACIOUS FLAT POLISHED TERRAZZO MID-LEVEL LANDING PLATFORM (y = 7.25f, ~6.5u deep x 13.0u wide!)
            float landMid = (lowEnd + landEnd) * 0.5f;
            var landSlab = CreateFloorBox($"{label}_MidLandingDeck",
                AxisPoint(landMid, midY - 0.34f),
                AxisScale(landingDepth + 0.30f, 0.68f, width + 0.16f),
                treadStone, BiomeLightColor, smoothness: 0.76f, tileScale: 0.52f, ceilingStripIntensity: BiomeCeilingStripIntensity,
                groutColor: brassNosing, surfaceMode: 1, secondaryColor: new Color(0.20f, 0.24f, 0.30f), skylightPoolStrength: 0.25f);
            RegisterPart(landSlab);

            // Dark-granite architectural landing fascia band, decorative brass border trim & glowing fascia LED strip
            var landFascia = CreateBox($"{label}_MidLandingFascia",
                AxisPoint(landMid, midY - 0.64f),
                AxisScale(landingDepth + 0.42f, 0.24f, width + 0.30f),
                riserGranite, smoothness: 0.72f);
            RegisterPart(landFascia);

            var landBrass = CreateBox($"{label}_MidLandingBrassTrim",
                AxisPoint(landMid, midY - 0.04f),
                AxisScale(landingDepth - 0.25f, 0.08f, width - 0.70f),
                brassNosing, emissiveStrength: 0.18f, smoothness: 0.80f, metallic: 0.82f);
            RegisterPart(landBrass);

            var landLedFront = CreateBox($"{label}_MidLandingFasciaLed",
                AxisPoint(lowEnd - axisSign * 0.12f, midY - 0.14f),
                AxisScale(0.09f, 0.06f, width - 0.50f),
                underTreadLed, emissiveStrength: 1.40f);
            RegisterPart(landLedFront);
            StairLedCount++;

            // Mid-landing horizontal glass & steel balustrades + brass-capped newel posts + corner accent planter boxes
            float landRailOff = width * 0.5f - 0.22f;
            for (int side = -1; side <= 1; side += 2)
            {
                float lat = side * landRailOff;
                var lShoe = CreateBox($"{label}_LandShoe_{side}", AxisPoint(landMid, midY + 0.09f, lat), AxisScale(landingDepth + 0.2f, 0.18f, 0.30f), brushedSteel, smoothness: 0.74f, metallic: 0.78f);
                RegisterPart(lShoe);

                var lGlass = GameObject.CreatePrimitive(PrimitiveType.Cube);
                lGlass.name = $"{label}_LandGlass_{side}";
                lGlass.transform.SetParent(_mallRoot.transform, false);
                lGlass.transform.position = AxisPoint(landMid, midY + 0.60f, lat);
                lGlass.transform.localScale = AxisScale(landingDepth, 0.80f, 0.10f);
                var lgCol = lGlass.GetComponent<Collider>();
                if (lgCol != null) Destroy(lgCol);
                var lgMr = lGlass.GetComponent<MeshRenderer>();
                lgMr.sharedMaterial = glassMat;
                lgMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                lgMr.receiveShadows = true;
                occ.Renderers.Add(lgMr);

                var lTop = CreateBox($"{label}_LandRailTop_{side}", AxisPoint(landMid, midY + 1.06f, lat), AxisScale(landingDepth + 0.3f, 0.14f, 0.26f), railAccent, smoothness: 0.82f, metallic: 0.84f);
                RegisterPart(lTop);

                var lLed = CreateBox($"{label}_LandRailLed_{side}", AxisPoint(landMid, midY + 0.96f, lat), AxisScale(landingDepth - 0.1f, 0.06f, 0.12f), warmHandrailLed, emissiveStrength: 1.25f);
                RegisterPart(lLed);

                // Sturdy vertical steel newel posts topped with gleaming brushed-brass architectural caps!
                Vector3[] postTops =
                {
                    AxisPoint(axisStart, 1.24f, lat),
                    AxisPoint(lowEnd, midY + 1.20f, lat),
                    AxisPoint(landEnd, midY + 1.20f, lat),
                    AxisPoint(axisEnd, Floor2Y + 1.20f, lat)
                };
                string[] postTags = { "PostBot", "PostMidA", "PostMidB", "PostTop" };
                for (int p = 0; p < postTops.Length; p++)
                {
                    Vector3 pt = postTops[p];
                    RegisterPart(CreateBox($"{label}_{postTags[p]}_{side}", pt - Vector3.up * 0.62f, new Vector3(0.34f, 1.24f, 0.34f), brushedSteel, smoothness: 0.78f, metallic: 0.82f));
                    RegisterPart(CreateOrganicPart($"{label}_{postTags[p]}Collar_{side}", OrganicMeshKind.Cylinder, _mallRoot.transform, pt + Vector3.up * 0.04f, new Vector3(0.42f, 0.09f, 0.42f), brassNosing, smoothness: 0.86f, metallic: 0.88f, worldSpace: true));
                    RegisterPart(CreateOrganicPart($"{label}_{postTags[p]}Finial_{side}", OrganicMeshKind.Sphere, _mallRoot.transform, pt + Vector3.up * 0.21f, new Vector3(0.32f, 0.28f, 0.32f), brassNosing, smoothness: 0.90f, metallic: 0.90f, worldSpace: true));
                }

                // Compact decorative landing edge planter box with smooth organic ficus shrubs (tucked tightly against rail!)
                float planterLat = lat - side * 0.68f;
                RegisterPart(CreateBox($"{label}_LandPlanter_{side}", AxisPoint(landMid, midY + 0.34f, planterLat), AxisScale(2.1f, 0.68f, 0.72f), treadStone, smoothness: 0.45f));
                RegisterPart(CreateOrganicPart($"{label}_LandShrubA_{side}", OrganicMeshKind.Sphere, _mallRoot.transform, AxisPoint(landMid - axisSign * 0.45f, midY + 0.84f, planterLat), new Vector3(0.68f, 0.52f, 0.64f), new Color(0.16f, 0.54f, 0.26f), smoothness: 0.24f, worldSpace: true));
                RegisterPart(CreateOrganicPart($"{label}_LandShrubB_{side}", OrganicMeshKind.Sphere, _mallRoot.transform, AxisPoint(landMid + axisSign * 0.45f, midY + 0.88f, planterLat), new Vector3(0.74f, 0.58f, 0.68f), new Color(0.24f, 0.66f, 0.32f), smoothness: 0.24f, worldSpace: true));
            }

            EscalatorOccluders.Add(occ);
        }

        /// <summary>
        /// Populates the widened 50u Grand Court 2nd-floor mezzanine with glass-and-wood mini-boutique kiosks,
        /// cozy mezzanine cafe seating nooks (wood-plank mats, round marble-and-brass bistro tables & chairs),
        /// wooden-slat mall benches with brass armrests, smooth organic curved-frond potted palms, chests,
        /// and Floor 2 zombie spawn points (all visuals registered in UpperFloorOccluders!).
        /// </summary>
        private void BuildFloor2MezzaninePopulation(float mezMid)
        {
            Color woodSlat = new Color(0.60f, 0.38f, 0.20f);
            Color walnutDark = new Color(0.42f, 0.25f, 0.14f);
            Color brassGold = new Color(0.90f, 0.74f, 0.32f);
            Color steel = new Color(0.76f, 0.80f, 0.86f);
            Color stone = new Color(0.84f, 0.82f, 0.78f);
            Color marbleTop = new Color(0.94f, 0.92f, 0.88f);
            Material glassMat = _sharedStorefrontGlassMat ?? CreateGlassMaterial(new Color(0.72f, 0.92f, 1.00f, 0.28f), 0.90f);

            // 1. Upper-level glass-and-wood specialty kiosks on the Grand Court mezzanines (keeping Food Court clear!)
            Vector3[] kioskSpots =
            {
                new Vector3(0f, Floor2Y, mezMid),
                new Vector3(0f, Floor2Y, -mezMid),
                new Vector3(mezMid + 2.5f, Floor2Y, WellHalf - 6.0f),
                new Vector3(-mezMid - 2.5f, Floor2Y, -WellHalf + 6.0f)
            };
            Color[] kioskColors =
            {
                new Color(0.22f, 0.86f, 1.00f),
                new Color(1.00f, 0.42f, 0.62f),
                new Color(1.00f, 0.76f, 0.18f),
                new Color(0.32f, 0.92f, 0.54f)
            };
            string[] kioskNames =
            {
                "2F TECH CASE KIOSK",
                "2F SUNGLASSES HUT",
                "2F PRETZEL & JUICE BAR",
                "2F RETRO WATCH BOUTIQUE"
            };

            for (int i = 0; i < kioskSpots.Length; i++)
            {
                Vector3 kp = kioskSpots[i];
                if (IsPointInFoodCourt(kp, 4.0f)) continue;
                KioskCount++;
                var occ = new OccluderGroup
                {
                    Label = $"Mez2FKiosk_{i}",
                    IsEscalator = false,
                    WorldBounds = new Bounds(kp + Vector3.up * 2.0f, new Vector3(7.0f, 4.4f, 5.2f))
                };

                void AddK(GameObject go) { var mr = go.GetComponent<MeshRenderer>(); if (mr != null) occ.Renderers.Add(mr); }

                // Warm walnut cabinetry + brushed-brass kickplate + illuminated glass display showcase + canopy
                AddK(CreateBox($"Kiosk2F_Kick_{i}", kp + new Vector3(0f, 0.12f, 0f), new Vector3(4.92f, 0.24f, 2.92f), brassGold, smoothness: 0.80f, metallic: 0.82f));
                AddK(CreateBox($"Kiosk2F_Base_{i}", kp + new Vector3(0f, 0.56f, 0f), new Vector3(4.8f, 0.88f, 2.8f), woodSlat, smoothness: 0.46f));
                AddK(CreateBox($"Kiosk2F_Top_{i}", kp + new Vector3(0f, 1.04f, 0f), new Vector3(5.05f, 0.12f, 3.05f), DarkGraniteBaseboard, smoothness: 0.72f));
                AddK(CreateBox($"Kiosk2F_Stripe_{i}", kp + new Vector3(0f, 0.66f, 0f), new Vector3(4.88f, 0.18f, 2.88f), kioskColors[i], emissiveStrength: 0.72f));
                // Translucent plate-glass merchandise display vitrine atop the kiosk counter
                var vitrine = GameObject.CreatePrimitive(PrimitiveType.Cube);
                vitrine.name = $"Kiosk2F_GlassCase_{i}";
                vitrine.transform.SetParent(_mallRoot.transform, false);
                vitrine.transform.position = kp + new Vector3(0f, 1.48f, 0f);
                vitrine.transform.localScale = new Vector3(4.4f, 0.76f, 2.4f);
                var vc = vitrine.GetComponent<Collider>(); if (vc != null) Destroy(vc);
                var vmr = vitrine.GetComponent<MeshRenderer>();
                vmr.sharedMaterial = glassMat;
                vmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                occ.Renderers.Add(vmr);
                AddK(CreateBox($"Kiosk2F_CaseLed_{i}", kp + new Vector3(0f, 1.84f, 0f), new Vector3(4.2f, 0.06f, 2.2f), new Color(1.00f, 0.95f, 0.82f), emissiveStrength: 1.25f));
                AddK(CreateBox($"Kiosk2F_Canopy_{i}", kp + new Vector3(0f, 3.65f, 0f), new Vector3(5.6f, 0.42f, 3.6f), kioskColors[i], emissiveStrength: 0.35f));
                AddK(CreateBox($"Kiosk2F_SignBand_{i}", kp + new Vector3(0f, 3.65f, 0f), new Vector3(5.72f, 0.16f, 3.72f), Color.white, emissiveStrength: 1.05f));
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        AddK(CreateOrganicPart($"Kiosk2F_Post_{i}_{sx}_{sz}", OrganicMeshKind.Cylinder, _mallRoot.transform, kp + new Vector3(sx * 2.15f, 2.35f, sz * 1.25f), new Vector3(0.20f, 2.55f, 0.20f), brassGold, smoothness: 0.82f, metallic: 0.85f, worldSpace: true));
                    }
                }
                UpperFloorOccluders.Add(occ);

                // Register extra upper-level chests on the East/West kiosks (indices 2 & 3)
                if (i >= 2)
                {
                    TryAdd2FWalkwayKioskChest($"kiosk_2f_mez_{i}", kioskNames[i], kp + new Vector3(0f, 0f, (i == 2 ? -2.6f : 2.6f)), kioskColors[i]);
                }
            }

            // 2. Cozy 2F Mezzanine Cafe Seating Nooks, wood-slat benches w/ brass armrests & smooth curved-frond palms!
            Vector3[] loungeSpots =
            {
                new Vector3(-16f, Floor2Y, mezMid),
                new Vector3(16f, Floor2Y, mezMid),
                new Vector3(-16f, Floor2Y, -mezMid),
                new Vector3(16f, Floor2Y, -mezMid),
                new Vector3(mezMid, Floor2Y, 16f),
                new Vector3(-mezMid, Floor2Y, -16f),
                new Vector3(mezMid, Floor2Y, -16f),
                new Vector3(-mezMid, Floor2Y, 16f)
            };

            for (int i = 0; i < loungeSpots.Length; i++)
            {
                Vector3 lp = loungeSpots[i];
                Floor2SpawnPoints.Add(lp + new Vector3(0f, 0f, 3.0f * (i % 2 == 0 ? 1f : -1f)));
                if (IsPointInFoodCourt(lp, 3.5f)) continue;

                var occ = new OccluderGroup
                {
                    Label = $"Mez2FCafeNook_{i}",
                    IsEscalator = false,
                    WorldBounds = new Bounds(lp + Vector3.up * 2.0f, new Vector3(7.6f, 4.4f, 5.2f))
                };
                void AddL(GameObject go) { var mr = go.GetComponent<MeshRenderer>(); if (mr != null) occ.Renderers.Add(mr); }

                // Warm wood-plank cafe nook deck accent rug
                AddL(CreateFloorBox($"CafeNookDeck2F_{i}", lp + new Vector3(-0.3f, 0.03f, 0f), new Vector3(6.6f, 0.05f, 4.2f),
                    new Color(0.68f, 0.48f, 0.30f), WarmWhiteLightColor, smoothness: 0.56f, tileScale: 0.72f,
                    ceilingStripIntensity: 0.38f, groutColor: walnutDark, surfaceMode: 2, secondaryColor: walnutDark, skylightPoolStrength: 0.18f));

                // Wooden-slat mall bench with brushed-brass legs & armrests
                for (int sl = -1; sl <= 1; sl++)
                {
                    AddL(CreateBox($"Bench2F_Slat_{i}_{sl}", lp + new Vector3(0.4f, 0.46f, sl * 0.24f - 0.95f), new Vector3(3.1f, 0.08f, 0.18f), woodSlat, smoothness: 0.44f));
                }
                AddL(CreateBox($"Bench2F_Back_{i}", lp + new Vector3(0.4f, 0.82f, -1.32f), new Vector3(3.1f, 0.24f, 0.10f), woodSlat, smoothness: 0.44f));
                for (int s = -1; s <= 1; s += 2)
                {
                    AddL(CreateBox($"Bench2F_Leg_{i}_{s}", lp + new Vector3(0.4f + s * 1.32f, 0.24f, -0.95f), new Vector3(0.14f, 0.48f, 0.78f), brassGold, smoothness: 0.78f, metallic: 0.82f));
                    AddL(CreateBox($"Bench2F_Arm_{i}_{s}", lp + new Vector3(0.4f + s * 1.50f, 0.64f, -0.95f), new Vector3(0.12f, 0.10f, 0.76f), brassGold, smoothness: 0.82f, metallic: 0.85f));
                }

                // Round marble-and-brass cafe bistro table + pair of curved cafe chairs!
                Vector3 tblP = lp + new Vector3(-1.45f, 0f, 0.85f);
                AddL(CreateOrganicPart($"CafeTblBase2F_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, tblP + new Vector3(0f, 0.06f, 0f), new Vector3(0.72f, 0.10f, 0.72f), DarkGraniteBaseboard, smoothness: 0.70f, worldSpace: true));
                AddL(CreateOrganicPart($"CafeTblStem2F_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, tblP + new Vector3(0f, 0.42f, 0f), new Vector3(0.14f, 0.76f, 0.14f), brassGold, smoothness: 0.84f, metallic: 0.86f, worldSpace: true));
                AddL(CreateOrganicPart($"CafeTblTop2F_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, tblP + new Vector3(0f, 0.82f, 0f), new Vector3(1.22f, 0.09f, 1.22f), marbleTop, smoothness: 0.72f, worldSpace: true));
                for (int cs = -1; cs <= 1; cs += 2)
                {
                    Vector3 chP = tblP + new Vector3(cs * 0.96f, 0f, 0f);
                    AddL(CreateOrganicPart($"CafeChairSeat2F_{i}_{cs}", OrganicMeshKind.Cylinder, _mallRoot.transform, chP + new Vector3(0f, 0.46f, 0f), new Vector3(0.54f, 0.09f, 0.54f), woodSlat, smoothness: 0.42f, worldSpace: true));
                    AddL(CreateOrganicPart($"CafeChairPed2F_{i}_{cs}", OrganicMeshKind.Cylinder, _mallRoot.transform, chP + new Vector3(0f, 0.23f, 0f), new Vector3(0.10f, 0.44f, 0.10f), steel, smoothness: 0.76f, metallic: 0.80f, worldSpace: true));
                    AddL(CreateBox($"CafeChairBack2F_{i}_{cs}", chP + new Vector3(cs * 0.24f, 0.76f, 0f), new Vector3(0.08f, 0.42f, 0.46f), walnutDark, smoothness: 0.42f));
                }

                // Sculpted cylindrical stone urn + SMOOTH organic curved-frond palm (NO angular cubes!)
                Vector3 potP = lp + new Vector3(2.45f, 0f, 0.25f);
                AddL(CreateOrganicPart($"Palm2F_Pot_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, potP + new Vector3(0f, 0.44f, 0f), new Vector3(1.32f, 0.88f, 1.32f), stone, smoothness: 0.50f, worldSpace: true));
                AddL(CreateOrganicPart($"Palm2F_PotRim_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, potP + new Vector3(0f, 0.88f, 0f), new Vector3(1.42f, 0.12f, 1.42f), brassGold, smoothness: 0.82f, metallic: 0.84f, worldSpace: true));
                BuildSmoothCurvedPalm($"Palm2F_{i}", _mallRoot.transform, potP + new Vector3(0f, 0.86f, 0f), 2.35f, 7, occ.Renderers, worldSpace: true);
                PlanterCount++;

                UpperFloorOccluders.Add(occ);
            }
        }

        private static AnchorTheme[] BuildShuffledAnchorThemes(System.Random rng)
        {
            AnchorTheme[] themes =
            {
                AnchorTheme.SearsMegastore,
                AnchorTheme.LawnAndGarden,
                AnchorTheme.RetroElectronics,
                AnchorTheme.SportingLodge
            };
            for (int i = themes.Length - 1; i > 0; i--)
            {
                int j = rng.Next(0, i + 1);
                AnchorTheme tmp = themes[i];
                themes[i] = themes[j];
                themes[j] = tmp;
            }
            return themes;
        }

        private static void GetAnchorThemeStyle(AnchorTheme anchorTheme, out string displayName, out Color themeColor, out StoreLightStyle lightStyle)
        {
            displayName = AnchorThemeNames.GetDisplayName(anchorTheme);
            switch (anchorTheme)
            {
                case AnchorTheme.LawnAndGarden:
                    themeColor = new Color(0.20f, 0.68f, 0.34f); // Sunlit cedar & conservatory emerald
                    lightStyle = StoreLightStyle.WarmWhite;
                    break;
                case AnchorTheme.RetroElectronics:
                    themeColor = new Color(0.10f, 0.38f, 0.94f); // Cobalt-blue & electric-yellow MEGA-BYTES
                    lightStyle = StoreLightStyle.BrightWhite;
                    break;
                case AnchorTheme.SportingLodge:
                    themeColor = new Color(0.16f, 0.48f, 0.28f); // Hunter-green & amber APEX OUTDOOR lodge
                    lightStyle = StoreLightStyle.WarmWhite;
                    break;
                default:
                    themeColor = new Color(0.20f, 0.56f, 0.94f); // Classic cream, brass & royal-blue SEARS-ISH
                    lightStyle = StoreLightStyle.BrightWhite;
                    break;
            }
        }

        private void BuildAnchorStorefrontWindow(
            StoreFrame frame,
            string storeId,
            string storeName,
            Rect storeBoundsXZ,
            float u0,
            float u1,
            float t,
            float winTopY,
            Color mullionCol,
            AnchorTheme anchorTheme)
        {
            float span = u1 - u0;
            if (span < 2.2f) return;

            float midU = (u0 + u1) * 0.5f;
            frame.ToWorldRect(u0, u1, 0f, t, out float wx0, out float wx1, out float wz0, out float wz1);

            int wallIdx = Walls.Count;
            Walls.Add(new WallBox
            {
                MinX = wx0, MaxX = wx1, MinZ = wz0, MaxZ = wz1,
                MinY = 0f, MaxY = winTopY,
                IsStoreWall = true,
                IsCutawayWall = true
            });

            int winId = _nextStorefrontWindowId++;
            Vector3 winCenter = frame.ToWorld(midU, winTopY * 0.5f, t * 0.45f);
            Vector3 outwardNormal = new Vector3(-frame.InX, 0f, -frame.InZ);

            var glassRoot = new GameObject($"AnchorStorefrontWindow_{storeId}_{winId}");
            glassRoot.transform.SetParent(_mallRoot.transform, false);
            glassRoot.transform.position = Vector3.zero;

            var glassRenderers = new List<MeshRenderer>(4);
            Material paneMat = _sharedStorefrontGlassMat != null
                ? new Material(_sharedStorefrontGlassMat)
                : CreateGlassMaterial(new Color(0.72f, 0.92f, 1.00f, 0.28f), 0.92f);

            var paneGo = CreateFrameLocalBox($"AnchorPlateGlass_{winId}", frame, midU, winTopY * 0.5f, t * 0.45f,
                Mathf.Max(0.8f, span - 0.14f), winTopY - 0.18f, 0.10f, new Color(0.72f, 0.92f, 1.00f, 0.28f));
            paneGo.transform.SetParent(glassRoot.transform, true);
            var paneMr = paneGo.GetComponent<MeshRenderer>();
            if (paneMr != null)
            {
                paneMr.sharedMaterial = paneMat;
                glassRenderers.Add(paneMr);
            }

            var botTrack = CreateFrameLocalBox($"AnchorGlassBotTrack_{winId}", frame, midU, 0.12f, t * 0.45f, span, 0.24f, 0.26f, mullionCol, 0f, 0.76f, 0.80f);
            var topTrack = CreateFrameLocalBox($"AnchorGlassTopTrack_{winId}", frame, midU, winTopY - 0.10f, t * 0.45f, span, 0.20f, 0.26f, mullionCol, 0f, 0.76f, 0.80f);
            botTrack.transform.SetParent(glassRoot.transform, true);
            topTrack.transform.SetParent(glassRoot.transform, true);

            int mullions = span >= 5.5f ? 2 : 1;
            for (int m = 1; m <= mullions; m++)
            {
                float mu = Mathf.Lerp(u0, u1, m / (float)(mullions + 1));
                var mul = CreateFrameLocalBox($"AnchorGlassMullion_{winId}_{m}", frame, mu, winTopY * 0.5f, t * 0.45f, 0.16f, winTopY - 0.08f, 0.26f, mullionCol, 0f, 0.80f, 0.84f);
                mul.transform.SetParent(glassRoot.transform, true);
            }

            RegisterStoreVisualOccluder(storeId, storeBoundsXZ, glassRoot, isFacadeOrSign: true, isSmallStore: false);

            StorefrontWindows.Add(new StorefrontWindow
            {
                Id = winId,
                StoreId = storeId,
                StoreName = storeName,
                MinX = wx0, MaxX = wx1, MinZ = wz0, MaxZ = wz1,
                Center = winCenter,
                OutwardNormal = outwardNormal,
                Hp = DefaultStorefrontWindowHp,
                MaxHp = DefaultStorefrontWindowHp,
                Broken = false,
                WallIndex = wallIdx,
                GlassVisualRoot = glassRoot,
                GlassRenderers = glassRenderers,
                HitFlash = 0f
            });

            // Theme-matched showcase window vignette right behind the breakable plate glass!
            var dispRoot = new GameObject($"AnchorWindowDisplay_{storeId}_{winId}").transform;
            dispRoot.SetParent(_mallRoot.transform, false);
            dispRoot.position = frame.ToWorld(midU, 0f, 1.95f);
            dispRoot.rotation = Quaternion.LookRotation(new Vector3(frame.InX, 0f, frame.InZ), Vector3.up);

            CreateLocalBox("WindowPlinth", dispRoot, new Vector3(0f, 0.22f, 0f), new Vector3(Mathf.Min(3.6f, span * 0.62f), 0.44f, 1.50f), new Color(0.92f, 0.90f, 0.86f), 0f, 0.52f);
            if (anchorTheme == AnchorTheme.RetroElectronics)
            {
                // Glowing window CRT TV stack visible from the concourse!
                Color[] crtCols = { new Color(0.16f, 0.92f, 1.00f), new Color(0.98f, 0.24f, 0.78f), new Color(1.00f, 0.86f, 0.16f) };
                for (int tv = -1; tv <= 1; tv++)
                {
                    CreateLocalBox($"WinCrtBody_{tv}", dispRoot, new Vector3(tv * 0.95f, 0.78f, 0f), new Vector3(0.76f, 0.66f, 0.64f), new Color(0.16f, 0.18f, 0.22f), 0f, 0.42f);
                    CreateLocalBox($"WinCrtScreen_{tv}", dispRoot, new Vector3(tv * 0.95f, 0.80f, -0.33f), new Vector3(0.58f, 0.46f, 0.04f), crtCols[(tv + 1) % crtCols.Length], 1.45f);
                }
            }
            else if (anchorTheme == AnchorTheme.LawnAndGarden)
            {
                // Terracotta display pots w/ smooth rounded boxwood shrubs
                for (int p = -1; p <= 1; p += 2)
                {
                    CreateOrganicPart($"WinGardenPot_{p}", OrganicMeshKind.Cylinder, dispRoot, new Vector3(p * 0.92f, 0.74f, 0f), new Vector3(0.70f, 0.60f, 0.70f), new Color(0.76f, 0.36f, 0.20f), smoothness: 0.30f);
                    CreateOrganicPart($"WinGardenShrub_{p}", OrganicMeshKind.Sphere, dispRoot, new Vector3(p * 0.92f, 1.32f, 0f), new Vector3(0.95f, 0.86f, 0.95f), new Color(0.18f, 0.58f, 0.26f), smoothness: 0.24f);
                }
            }
            else if (anchorTheme == AnchorTheme.SportingLodge)
            {
                // Timber pedestal w/ glowing camp lantern & stacked orange basketballs
                CreateOrganicPart("WinBallA", OrganicMeshKind.Sphere, dispRoot, new Vector3(-0.75f, 0.74f, 0f), Vector3.one * 0.52f, new Color(0.96f, 0.44f, 0.10f), smoothness: 0.38f);
                CreateOrganicPart("WinBallB", OrganicMeshKind.Sphere, dispRoot, new Vector3(0.75f, 0.74f, 0f), Vector3.one * 0.52f, new Color(0.96f, 0.44f, 0.10f), smoothness: 0.38f);
                CreateOrganicPart("WinLanternGlow", OrganicMeshKind.Cylinder, dispRoot, new Vector3(0f, 0.76f, 0f), new Vector3(0.32f, 0.44f, 0.32f), new Color(1.00f, 0.84f, 0.36f), emissiveStrength: 1.55f);
            }
            else
            {
                // Classic Sears window showcase mannequin + colorful apparel
                CreateOrganicPart("WinMannequinTorso", OrganicMeshKind.Torso, dispRoot, new Vector3(0f, 1.15f, 0f), new Vector3(0.56f, 0.92f, 0.38f), new Color(0.90f, 0.26f, 0.38f), smoothness: 0.38f);
                CreateOrganicPart("WinMannequinHead", OrganicMeshKind.Head, dispRoot, new Vector3(0f, 1.78f, 0f), Vector3.one * 0.36f, new Color(0.96f, 0.92f, 0.86f), smoothness: 0.42f);
            }
        }

        private void BuildSideAnchorDepartmentStore(
            float minX, float maxX, float minZ, float maxZ,
            int doorSide, string storeName, Color theme, StoreLightStyle lightStyle, string storeId = "anchor_0",
            AnchorTheme anchorTheme = AnchorTheme.SearsMegastore)
        {
            SpawnedAnchorThemes.Add(anchorTheme);

            float t = 1.0f, h = 14.2f;
            var frame = StoreFrame.FromSlot(minX, maxX, minZ, maxZ, doorSide);
            float halfU = frame.SpanU * 0.5f;
            float depthV = frame.SpanV;
            float doorW = Mathf.Min(14.5f, frame.SpanU - 12.0f);
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            Rect boundsXZ = new Rect(minX, minZ, maxX - minX, maxZ - minZ);
            InteriorZones.Add(boundsXZ);
            AddFrameWalkableRect(frame, -halfU + t, halfU - t, -0.6f, depthV - t);
            AddFrameVoidBackCap(frame, -halfU - 0.6f, halfU + 0.6f, depthV + 0.45f, h + 3f);
            AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, depthV + 0.6f, h + 3f);

            Color lightColor = GetStoreLightColor(lightStyle);
            Color wallCol = MallPlasterWallColor;
            Color floorCol;
            Color groutCol;
            Color secondaryCol;
            float floorSmooth = 0.76f;
            int floorMode = 1; // Terrazzo / stone inlay

            switch (anchorTheme)
            {
                case AnchorTheme.LawnAndGarden:
                    wallCol = new Color(0.86f, 0.82f, 0.74f); // Sunlit conservatory stucco
                    floorCol = new Color(0.82f, 0.76f, 0.66f); // Warm sunlit stone-paver inlay
                    groutCol = new Color(0.68f, 0.36f, 0.22f); // Terracotta-bordered seams
                    secondaryCol = new Color(0.56f, 0.48f, 0.38f);
                    floorSmooth = 0.54f;
                    break;
                case AnchorTheme.RetroElectronics:
                    wallCol = new Color(0.20f, 0.24f, 0.32f); // Sleek dark-slate 90s warehouse walls
                    floorCol = new Color(0.24f, 0.28f, 0.36f); // Dark-slate speckled terrazzo inlay
                    groutCol = new Color(0.14f, 0.56f, 0.92f); // Electric cobalt inlay seam
                    secondaryCol = new Color(0.62f, 0.74f, 0.88f);
                    floorSmooth = 0.78f;
                    break;
                case AnchorTheme.SportingLodge:
                    wallCol = new Color(0.68f, 0.54f, 0.38f); // Warm lodge timber-panel wall
                    floorCol = new Color(0.56f, 0.52f, 0.46f); // Lodge stone perimeter floor
                    groutCol = new Color(0.32f, 0.26f, 0.20f);
                    secondaryCol = new Color(0.36f, 0.32f, 0.28f);
                    floorSmooth = 0.58f;
                    break;
                default: // SearsMegastore
                    wallCol = new Color(0.93f, 0.90f, 0.84f); // Classic cream department plaster
                    floorCol = new Color(0.93f, 0.90f, 0.84f); // Warm pale-terrazzo inlay
                    groutCol = new Color(0.76f, 0.64f, 0.34f); // Brushed brass terrazzo seams
                    secondaryCol = new Color(0.54f, 0.48f, 0.40f);
                    floorSmooth = 0.78f;
                    break;
            }

            // Interior floor inlay raised cleanly +0.025f above concourse slab (y=0.0 -> top = +0.025f, ZERO Z-fighting!)
            CreateFloorBox($"AnchorFloor_{anchorTheme}",
                new Vector3(midX, 0.00f, midZ),
                new Vector3(maxX - minX - 0.8f, 0.05f, maxZ - minZ - 0.8f),
                floorCol, lightColor, smoothness: floorSmooth, tileScale: 0.56f, ceilingStripIntensity: 0.72f,
                groutColor: groutCol, surfaceMode: floorMode, secondaryColor: secondaryCol);

            CreateStorePointLight($"{storeName}_AnchorLight", new Vector3(midX, 8.8f, midZ), lightColor, range: 46f, intensity: 2.30f);
            BuildStoreCeilingLightStrips(minX + t + 0.45f, maxX - t - 0.45f, minZ + t + 0.45f, maxZ - t - 0.45f, h - 0.65f, lightColor, isAnchor: true);

            // Wide zombie-navigable aisles (>= 4.5f everywhere!): interior fluted display pillars pushed wide at +/-pLat
            float pLat = Mathf.Min(10.2f, halfU * 0.56f);
            AddFrameWallBox(frame, storeId, boundsXZ, -pLat - 0.95f, -pLat + 0.95f, depthV * 0.47f, depthV * 0.47f + 1.9f, 0f, h - 0.4f, wallCol, isFacadeOrSign: false, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, pLat - 0.95f, pLat + 0.95f, depthV * 0.47f, depthV * 0.47f + 1.9f, 0f, h - 0.4f, wallCol, isFacadeOrSign: false, isSmallStore: false);

            // Archway columns flanking the wide entrance opening
            Color brassGold = new Color(0.90f, 0.74f, 0.30f);
            Color cedarTimber = new Color(0.54f, 0.33f, 0.17f);
            Color stonePlinth = new Color(0.76f, 0.74f, 0.70f);
            Color archTrimCol = anchorTheme == AnchorTheme.SearsMegastore ? brassGold
                : (anchorTheme == AnchorTheme.RetroElectronics ? new Color(1.00f, 0.88f, 0.14f)
                : (anchorTheme == AnchorTheme.LawnAndGarden ? cedarTimber : new Color(0.46f, 0.28f, 0.14f)));

            for (int side = -1; side <= 1; side += 2)
            {
                float archU = side * (doorW * 0.5f + 0.55f);
                CreateFrameLocalBox("AnchorArchColPlinth", frame, archU, 0.45f, -0.25f, 1.38f, 0.90f, 1.38f, stonePlinth, 0f, 0.46f);
                CreateFrameLocalBox("AnchorArchColShaft", frame, archU, h * 0.5f, -0.25f, 1.04f, h - 1.4f, 1.04f, Color.Lerp(wallCol, Color.white, 0.18f), 0f, 0.48f);
                CreateFrameLocalBox("AnchorArchColCapital", frame, archU, h - 0.35f, -0.25f, 1.48f, 0.70f, 1.48f, archTrimCol, 0f, 0.78f, 0.72f);
            }

            // Build dedicated themed interior zones inside anchorRoot (local X = u, local Z = v)
            var anchorRoot = new GameObject($"AnchorDepartments_{anchorTheme}_{storeId}").transform;
            anchorRoot.SetParent(_mallRoot.transform, false);
            anchorRoot.position = frame.ToWorld(0f, 0f, 0f);
            anchorRoot.rotation = Quaternion.LookRotation(new Vector3(frame.InX, 0f, frame.InZ), Vector3.up);

            switch (anchorTheme)
            {
                case AnchorTheme.LawnAndGarden:
                    BuildLawnAndGardenInterior(frame, anchorRoot, halfU, depthV, theme);
                    break;
                case AnchorTheme.RetroElectronics:
                    BuildRetroElectronicsInterior(frame, anchorRoot, halfU, depthV, theme);
                    break;
                case AnchorTheme.SportingLodge:
                    BuildSportingLodgeInterior(frame, anchorRoot, halfU, depthV, midX, midZ, lightColor, theme);
                    break;
                default:
                    BuildSearsMegastoreInterior(frame, anchorRoot, halfU, depthV, theme);
                    break;
            }

            // Front facade: corner piers + header lintel + flanking PLAYER-BREAKABLE plate-glass storefront display windows!
            float winStart = doorW * 0.5f + 1.15f;
            float winEnd = halfU - 1.45f;
            float winTopY = 5.4f;
            Color mullionCol = anchorTheme == AnchorTheme.RetroElectronics
                ? new Color(0.14f, 0.42f, 0.96f)
                : (anchorTheme == AnchorTheme.LawnAndGarden || anchorTheme == AnchorTheme.SportingLodge
                    ? cedarTimber
                    : brassGold);

            // Left & right front structural piers + transom wall above display windows (y = winTopY..h)
            AddFrameWallBox(frame, storeId, boundsXZ, -halfU, -winEnd, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, -winStart, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, doorW * 0.5f, winStart, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, winEnd, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, -winEnd, -winStart, 0f, t, winTopY, h, wallCol, isFacadeOrSign: true, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, winStart, winEnd, 0f, t, winTopY, h, wallCol, isFacadeOrSign: true, isSmallStore: false);

            BuildAnchorStorefrontWindow(frame, storeId, storeName, boundsXZ, -winEnd, -winStart, t, winTopY, mullionCol, anchorTheme);
            BuildAnchorStorefrontWindow(frame, storeId, storeName, boundsXZ, winStart, winEnd, t, winTopY, mullionCol, anchorTheme);

            // Side walls & back wall
            AddFrameWallBox(frame, storeId, boundsXZ, -halfU, halfU, depthV - t, depthV, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, -halfU, -halfU + t, 0f, depthV, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: false);
            AddFrameWallBox(frame, storeId, boundsXZ, halfU - t, halfU, 0f, depthV, 0f, h, wallCol, isFacadeOrSign: false, isSmallStore: false);

            // Theme-distinct Double-Height Architectural Exterior Fascia & Signage (registered as camera cutaway occluders!)
            BuildAnchorExteriorFascia(frame, storeId, boundsXZ, h, anchorTheme, theme);

            Vector3 doorwayPos = frame.ToWorld(0f, 0f, 0f);
            float lootLat = Mathf.Min(10.5f, halfU - 5.5f);
            Vector3 chestPos = frame.ToWorld(-lootLat, 0f, depthV - 6.8f);
            Vector3 shrinePos = frame.ToWorld(lootLat, 0f, depthV - 6.8f);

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
                AnchorThemeKind = anchorTheme,
                HasRiskShrine = true,
                RiskShrinePosition = shrinePos,
                FloorLevel = 1,
                LightStyle = lightStyle
            });
        }

        private void BuildAnchorExteriorFascia(StoreFrame frame, string storeId, Rect boundsXZ, float h, AnchorTheme anchorTheme, Color theme)
        {
            Color brassGold = new Color(0.92f, 0.76f, 0.30f);
            Color cedarWood = new Color(0.56f, 0.34f, 0.16f);
            Color timberDark = new Color(0.38f, 0.23f, 0.12f);

            if (anchorTheme == AnchorTheme.LawnAndGarden)
            {
                // Sunlit cedar-beam conservatory pergola fascia + green-and-gold signage + potted entry shrubs
                var fascia = CreateFrameLocalBox("GardenPergolaBeam", frame, 0f, h + 0.15f, -0.55f, frame.SpanU + 0.8f, 0.95f, 1.30f, cedarWood, 0f, 0.38f);
                var signBg = CreateFrameLocalBox("GardenSignBack", frame, 0f, h + 1.05f, -0.78f, Mathf.Min(22f, frame.SpanU - 3f), 1.60f, 0.45f, new Color(0.12f, 0.44f, 0.22f), 0.55f);
                var signTrim = CreateFrameLocalBox("GardenSignGoldTrim", frame, 0f, h + 1.88f, -0.82f, Mathf.Min(22.4f, frame.SpanU - 2.6f), 0.22f, 0.52f, brassGold, 0.85f, 0.80f, 0.80f);
                RegisterStoreVisualOccluder(storeId, boundsXZ, fascia, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, signBg, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, signTrim, isFacadeOrSign: true, isSmallStore: false);

                // Slatted cedar conservatory rafters projecting over the concourse threshold
                int rafters = 9;
                for (int r = 0; r < rafters; r++)
                {
                    float ru = Mathf.Lerp(-frame.SpanU * 0.44f, frame.SpanU * 0.44f, r / (float)(rafters - 1));
                    var raf = CreateFrameLocalBox($"GardenPergolaRafter_{r}", frame, ru, h - 0.25f, -1.25f, 0.34f, 0.42f, 2.35f, timberDark, 0f, 0.36f);
                    RegisterStoreVisualOccluder(storeId, boundsXZ, raf, isFacadeOrSign: true, isSmallStore: false);
                }

                // Potted entry shrubs flanking the garden conservatory entrance
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 pPos = frame.ToWorld(side * 8.4f, 0f, -1.10f);
                    CreateOrganicPart($"GardenEntryPot_{side}", OrganicMeshKind.Cylinder, _mallRoot.transform, pPos + Vector3.up * 0.48f, new Vector3(1.15f, 0.96f, 1.15f), new Color(0.76f, 0.38f, 0.22f), smoothness: 0.32f, worldSpace: true);
                    CreateOrganicPart($"GardenEntryShrub_{side}", OrganicMeshKind.Sphere, _mallRoot.transform, pPos + Vector3.up * 1.42f, new Vector3(1.55f, 1.38f, 1.55f), new Color(0.20f, 0.62f, 0.28f), smoothness: 0.24f, worldSpace: true);
                }
            }
            else if (anchorTheme == AnchorTheme.RetroElectronics)
            {
                // Iconic cobalt-blue & electric-yellow 90s MEGA-BYTES warehouse fascia!
                Color cobaltBlue = new Color(0.08f, 0.26f, 0.78f);
                Color electricYellow = new Color(1.00f, 0.88f, 0.12f);
                Color cyanNeon = new Color(0.14f, 0.92f, 1.00f);
                var fascia = CreateFrameLocalBox("MegaBytesCobaltFascia", frame, 0f, h + 0.30f, -0.45f, frame.SpanU + 0.8f, 1.65f, 0.95f, cobaltBlue, 0.35f, 0.62f);
                var sign = CreateFrameLocalBox("MegaBytesYellowTag", frame, 0f, h + 0.95f, -0.78f, Mathf.Min(21f, frame.SpanU - 3f), 1.75f, 0.52f, electricYellow, 1.25f);
                var neonBar = CreateFrameLocalBox("MegaBytesNeonStrip", frame, 0f, h - 0.52f, -0.68f, frame.SpanU - 1.0f, 0.24f, 0.24f, cyanNeon, 1.65f);
                RegisterStoreVisualOccluder(storeId, boundsXZ, fascia, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, sign, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, neonBar, isFacadeOrSign: true, isSmallStore: false);
            }
            else if (anchorTheme == AnchorTheme.SportingLodge)
            {
                // Warm timber-beam APEX OUTDOOR cabin-lodge gable arch fascia w/ hunter-green & amber signage
                Color hunterGreen = new Color(0.11f, 0.36f, 0.20f);
                Color amberGlow = new Color(0.98f, 0.66f, 0.14f);
                var beam = CreateFrameLocalBox("LodgeTimberFascia", frame, 0f, h + 0.20f, -0.50f, frame.SpanU + 0.8f, 1.25f, 1.05f, timberDark, 0f, 0.34f);
                var gableL = CreateFrameLocalBox("LodgeGableL", frame, -5.2f, h + 2.15f, -0.58f, 11.4f, 0.65f, 0.75f, cedarWood, 0f, 0.36f);
                var gableR = CreateFrameLocalBox("LodgeGableR", frame, 5.2f, h + 2.15f, -0.58f, 11.4f, 0.65f, 0.75f, cedarWood, 0f, 0.36f);
                // Gently angle cabin gable roof beams around the store's inward axis
                Vector3 inAxis = new Vector3(frame.InX, 0f, frame.InZ);
                gableL.transform.rotation = Quaternion.AngleAxis(16f, inAxis) * gableL.transform.rotation;
                gableR.transform.rotation = Quaternion.AngleAxis(-16f, inAxis) * gableR.transform.rotation;
                var signBg = CreateFrameLocalBox("ApexOutdoorSign", frame, 0f, h + 1.05f, -0.82f, Mathf.Min(20f, frame.SpanU - 4f), 1.55f, 0.45f, hunterGreen, 0.45f);
                var amberBar = CreateFrameLocalBox("ApexAmberAccent", frame, 0f, h + 0.22f, -0.88f, Mathf.Min(18f, frame.SpanU - 5f), 0.26f, 0.26f, amberGlow, 1.35f);
                RegisterStoreVisualOccluder(storeId, boundsXZ, beam, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, gableL, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, gableR, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, signBg, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, amberBar, isFacadeOrSign: true, isSmallStore: false);
            }
            else
            {
                // Classic SEARS-ISH cream-and-brass double-height fascia with bold backlit sign
                Color creamFascia = new Color(0.95f, 0.92f, 0.85f);
                var fascia = CreateFrameLocalBox("SearsCreamFascia", frame, 0f, h + 0.25f, -0.40f, frame.SpanU + 0.8f, 1.40f, 0.90f, creamFascia, 0f, 0.48f);
                var brassLip = CreateFrameLocalBox("SearsBrassCornice", frame, 0f, h - 0.42f, -0.58f, frame.SpanU + 1.0f, 0.24f, 0.36f, brassGold, 0.12f, 0.84f, 0.86f);
                var sign = CreateFrameLocalBox("SearsBacklitSign", frame, 0f, h + 0.98f, -0.68f, Mathf.Min(22f, frame.SpanU - 2.5f), 1.70f, 0.52f, theme, 1.05f);
                RegisterStoreVisualOccluder(storeId, boundsXZ, fascia, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, brassLip, isFacadeOrSign: true, isSmallStore: false);
                RegisterStoreVisualOccluder(storeId, boundsXZ, sign, isFacadeOrSign: true, isSmallStore: false);
            }
        }

        // --- ANCHOR THEME 1: SEARS-ISH CLASSIC MEGASTORE (4 UPGRADED ZONES) ---
        private void BuildSearsMegastoreInterior(StoreFrame frame, Transform anchorRoot, float halfU, float depthV, Color theme)
        {
            Color brushedSteel = new Color(0.80f, 0.84f, 0.90f);
            Color brassGold = new Color(0.90f, 0.74f, 0.32f);
            Color applianceWhite = new Color(0.95f, 0.97f, 0.99f);
            Color toolRed = new Color(0.88f, 0.14f, 0.16f);
            Color walnutWood = new Color(0.48f, 0.30f, 0.16f);
            Color warmLampGlow = new Color(1.00f, 0.88f, 0.56f);

            // Checkout counters flanking wide entrance aisle (central lane >= 8u wide!)
            float chkU = Mathf.Min(9.4f, halfU * 0.54f);
            BuildCheckoutCounterWithRegister(frame, -chkU, depthV * 0.18f, 4.2f, theme, faceCorridor: true);
            BuildCheckoutCounterWithRegister(frame, chkU, depthV * 0.18f, 4.2f, theme, faceCorridor: true);

            // Zone 1 (Front-Left): APPLIANCE ROW — refrigerators + front-load washers/dryers w/ circular glass doors!
            float appX = -halfU + 2.2f;
            for (int a = 0; a < 3; a++)
            {
                float vz = depthV * 0.30f + a * 3.1f;
                TryPlaceCC0Prop("fridge_A", anchorRoot, new Vector3(appX, 0f, vz), 90f, new Vector3(1.25f, 2.30f, 1.08f), a == 1 ? brushedSteel : applianceWhite, useRestaurantTex: true);
                // Front-load washer/dryer unit right beside fridge
                CreateLocalBox($"SearsWasherBody_{a}", anchorRoot, new Vector3(appX, 0.64f, vz + 1.40f), new Vector3(1.02f, 1.28f, 0.98f), a == 2 ? brushedSteel : applianceWhite, 0f, 0.76f, a == 2 ? 0.45f : 0.08f);
                CreateOrganicPart($"SearsWasherDoorRim_{a}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(appX + 0.52f, 0.68f, vz + 1.40f), new Vector3(0.66f, 0.09f, 0.66f), brushedSteel, Quaternion.Euler(0f, 0f, 90f), smoothness: 0.86f, metallic: 0.85f);
                CreateOrganicPart($"SearsWasherGlass_{a}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(appX + 0.55f, 0.68f, vz + 1.40f), new Vector3(0.50f, 0.06f, 0.50f), new Color(0.14f, 0.22f, 0.30f), Quaternion.Euler(0f, 0f, 90f), smoothness: 0.92f, metallic: 0.40f);
            }

            // Zone 2 (Front-Right): BED & MATTRESS GALLERY — chunky framed display beds, quilted spreads, pillows & warm bedside lamps!
            float bedU = halfU - 4.4f;
            float bedBaseV = depthV * 0.34f;
            Color[] quiltCols = { new Color(0.24f, 0.46f, 0.68f), new Color(0.76f, 0.30f, 0.32f) };
            CreateLocalBox("MattressGalleryRug", anchorRoot, new Vector3(bedU, 0.045f, bedBaseV + 2.4f), new Vector3(6.4f, 0.04f, 10.2f), new Color(0.78f, 0.72f, 0.62f), 0f, 0.14f);
            for (int b = 0; b < 2; b++)
            {
                float bz = bedBaseV + b * 4.9f;
                CreateLocalBox($"DisplayBedFrame_{b}", anchorRoot, new Vector3(bedU + 0.4f, 0.26f, bz), new Vector3(3.2f, 0.44f, 2.35f), walnutWood, 0f, 0.42f);
                CreateLocalBox($"DisplayBedHeadboard_{b}", anchorRoot, new Vector3(bedU + 1.95f, 0.92f, bz), new Vector3(0.24f, 1.56f, 2.48f), walnutWood, 0f, 0.45f);
                CreateLocalBox($"DisplayMattress_{b}", anchorRoot, new Vector3(bedU + 0.35f, 0.64f, bz), new Vector3(3.0f, 0.42f, 2.20f), new Color(0.96f, 0.95f, 0.92f), 0f, 0.22f);
                CreateLocalBox($"DisplayQuilt_{b}", anchorRoot, new Vector3(bedU - 0.15f, 0.70f, bz), new Vector3(2.05f, 0.36f, 2.24f), quiltCols[b], 0f, 0.20f);
                // Sculpted plump pillows
                CreateOrganicPart($"BedPillowL_{b}", OrganicMeshKind.Capsule, anchorRoot, new Vector3(bedU + 1.38f, 0.92f, bz - 0.54f), new Vector3(0.42f, 0.88f, 0.34f), Color.white, Quaternion.Euler(90f, 0f, 0f), smoothness: 0.20f);
                CreateOrganicPart($"BedPillowR_{b}", OrganicMeshKind.Capsule, anchorRoot, new Vector3(bedU + 1.38f, 0.92f, bz + 0.54f), new Vector3(0.42f, 0.88f, 0.34f), Color.white, Quaternion.Euler(90f, 0f, 0f), smoothness: 0.20f);
                // Nightstand + glowing warm bedside lamp
                CreateLocalBox($"Nightstand_{b}", anchorRoot, new Vector3(bedU + 1.65f, 0.34f, bz + 1.58f), new Vector3(0.76f, 0.68f, 0.76f), walnutWood, 0f, 0.44f);
                CreateOrganicPart($"BedLampBase_{b}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(bedU + 1.65f, 0.84f, bz + 1.58f), new Vector3(0.24f, 0.32f, 0.24f), brassGold, smoothness: 0.84f, metallic: 0.84f);
                CreateOrganicPart($"BedLampShade_{b}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(bedU + 1.65f, 1.18f, bz + 1.58f), new Vector3(0.48f, 0.38f, 0.48f), warmLampGlow, emissiveStrength: 1.35f, smoothness: 0.30f);
            }

            // Zone 3 (Back-Left): HARDWARE & TOOLS — bright-red rolling mechanics tool chests, workbench & vertical pegboards!
            float hwU = -halfU + 3.2f;
            float hwV = depthV * 0.72f;
            for (int tc = 0; tc < 3; tc++)
            {
                float tz = hwV - 3.0f + tc * 2.4f;
                CreateLocalBox($"RedToolChestBody_{tc}", anchorRoot, new Vector3(hwU - 0.8f, 0.86f, tz), new Vector3(1.15f, 1.48f, 1.75f), toolRed, 0.05f, 0.68f, 0.42f);
                for (int dr = 0; dr < 4; dr++)
                {
                    CreateLocalBox($"ToolChestPull_{tc}_{dr}", anchorRoot, new Vector3(hwU - 0.20f, 0.42f + dr * 0.30f, tz), new Vector3(0.08f, 0.06f, 1.35f), brushedSteel, 0f, 0.86f, 0.88f);
                }
                for (int wx = -1; wx <= 1; wx += 2)
                {
                    for (int wz = -1; wz <= 1; wz += 2)
                    {
                        CreateOrganicPart($"ToolCaster_{tc}_{wx}_{wz}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(hwU - 0.8f + wx * 0.42f, 0.11f, tz + wz * 0.68f), new Vector3(0.22f, 0.12f, 0.22f), new Color(0.12f, 0.13f, 0.15f), Quaternion.Euler(0f, 0f, 90f));
                    }
                }
            }
            // Heavy workbench + vertical tool pegboard behind it
            CreateLocalBox("HardwareWorkbench", anchorRoot, new Vector3(hwU + 1.9f, 0.50f, hwV), new Vector3(1.35f, 1.00f, 5.4f), new Color(0.76f, 0.58f, 0.34f), 0f, 0.40f);
            CreateLocalBox("HardwarePegboard", anchorRoot, new Vector3(hwU - 1.55f, 2.35f, hwV), new Vector3(0.18f, 2.60f, 7.6f), new Color(0.22f, 0.25f, 0.30f), 0f, 0.32f);
            for (int tl = -3; tl <= 3; tl++)
            {
                CreateLocalBox($"PegboardTool_{tl}", anchorRoot, new Vector3(hwU - 1.42f, 2.35f + (tl % 2) * 0.35f, hwV + tl * 0.92f), new Vector3(0.08f, 0.72f, 0.22f), tl % 2 == 0 ? brushedSteel : new Color(0.96f, 0.64f, 0.12f), 0f, 0.72f, 0.70f);
            }

            // Zone 4 (Back-Right): CIRCULAR APPAREL CAROUSELS — circular chrome racks w/ colorful hanging garments + mannequin!
            float appU = halfU - 4.8f;
            float appV = depthV * 0.72f;
            Color[] jacketCols = { new Color(0.90f, 0.24f, 0.38f), new Color(0.18f, 0.56f, 0.92f), new Color(0.98f, 0.76f, 0.18f), new Color(0.22f, 0.78f, 0.54f) };
            for (int r = 0; r < 2; r++)
            {
                float rz = appV + (r == 0 ? -2.6f : 2.6f);
                CreateOrganicPart($"ApparelCarouselBase_{r}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(appU, 0.08f, rz), new Vector3(1.35f, 0.16f, 1.35f), brushedSteel, smoothness: 0.86f, metallic: 0.88f);
                CreateOrganicPart($"ApparelCarouselPole_{r}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(appU, 0.95f, rz), new Vector3(0.16f, 1.82f, 0.16f), brushedSteel, smoothness: 0.88f, metallic: 0.90f);
                CreateOrganicPart($"ApparelCarouselRing_{r}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(appU, 1.76f, rz), new Vector3(2.20f, 0.10f, 2.20f), brushedSteel, smoothness: 0.88f, metallic: 0.90f);
                for (int g = 0; g < 8; g++)
                {
                    float ang = (g / 8f) * Mathf.PI * 2f;
                    Vector3 gp = new Vector3(appU + Mathf.Cos(ang) * 0.92f, 1.24f, rz + Mathf.Sin(ang) * 0.92f);
                    CreateOrganicPart($"CarouselGarment_{r}_{g}", OrganicMeshKind.Capsule, anchorRoot, gp, new Vector3(0.36f, 0.92f, 0.24f), jacketCols[(g + r * 2) % jacketCols.Length], Quaternion.Euler(0f, -ang * Mathf.Rad2Deg, 0f), smoothness: 0.24f);
                }
            }
            CreateOrganicPart("SearsMannequinPlinth", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(appU - 2.6f, 0.22f, appV), new Vector3(1.50f, 0.44f, 1.50f), new Color(0.96f, 0.95f, 0.92f), smoothness: 0.55f);
            CreateOrganicPart("SearsMannequinTorso", OrganicMeshKind.Torso, anchorRoot, new Vector3(appU - 2.6f, 1.18f, appV), new Vector3(0.54f, 0.92f, 0.38f), jacketCols[0], smoothness: 0.34f);
            CreateOrganicPart("SearsMannequinHead", OrganicMeshKind.Head, anchorRoot, new Vector3(appU - 2.6f, 1.82f, appV), Vector3.one * 0.34f, new Color(0.96f, 0.92f, 0.86f), smoothness: 0.40f);

            BuildAnchorDeptBanners(anchorRoot, halfU, depthV, new Color[]
            {
                new Color(0.22f, 0.72f, 0.96f),
                new Color(0.76f, 0.34f, 0.32f),
                new Color(0.92f, 0.22f, 0.18f),
                new Color(0.94f, 0.32f, 0.62f)
            });
        }

        // --- ANCHOR THEME 2: LAWN & GARDEN MEGA-CENTER ---
        private void BuildLawnAndGardenInterior(StoreFrame frame, Transform anchorRoot, float halfU, float depthV, Color theme)
        {
            Color cedarWood = new Color(0.58f, 0.36f, 0.18f);
            Color mowerRed = new Color(0.88f, 0.14f, 0.14f);
            Color emeraldGreen = new Color(0.14f, 0.62f, 0.28f);
            Color tireRubber = new Color(0.12f, 0.13f, 0.15f);
            Color chromeSteel = new Color(0.82f, 0.85f, 0.90f);
            Color terracotta = new Color(0.78f, 0.38f, 0.20f);
            Color shrubDark = new Color(0.14f, 0.48f, 0.22f);
            Color shrubBright = new Color(0.26f, 0.68f, 0.30f);

            float chkU = Mathf.Min(9.4f, halfU * 0.54f);
            BuildCheckoutCounterWithRegister(frame, -chkU, depthV * 0.18f, 4.2f, cedarWood, faceCorridor: true);
            BuildCheckoutCounterWithRegister(frame, chkU, depthV * 0.18f, 4.2f, cedarWood, faceCorridor: true);

            // Zone 1 (Front-Left): RIDING LAWNMOWERS & EMERALD WHEELBARROWS ON STONE DISPLAY PLATFORMS
            float mU = -halfU + 4.4f;
            float mV = depthV * 0.36f;
            CreateLocalBox("MowerDisplayPlatform", anchorRoot, new Vector3(mU, 0.14f, mV), new Vector3(5.6f, 0.28f, 8.8f), new Color(0.76f, 0.73f, 0.68f), 0f, 0.42f);
            for (int m = 0; m < 2; m++)
            {
                float mz = mV + (m == 0 ? -2.2f : 2.2f);
                var mwRoot = new GameObject($"RidingLawnmower_{m}").transform;
                mwRoot.SetParent(anchorRoot, false);
                mwRoot.localPosition = new Vector3(mU, 0.28f, mz);
                mwRoot.localRotation = Quaternion.Euler(0f, m == 0 ? 78f : 102f, 0f);

                // Sculpted rounded red hood + chassis + deck + contoured seat + steering wheel + 4 chunky rubber tires!
                CreateLocalBox("MowerDeck", mwRoot, new Vector3(0f, 0.34f, 0f), new Vector3(1.18f, 0.24f, 1.95f), new Color(0.22f, 0.24f, 0.26f), 0f, 0.48f);
                CreateOrganicPart("MowerRoundedHood", OrganicMeshKind.Capsule, mwRoot, new Vector3(0f, 0.72f, 0.46f), new Vector3(0.88f, 1.18f, 0.62f), mowerRed, Quaternion.Euler(90f, 0f, 0f), smoothness: 0.72f);
                CreateLocalBox("MowerGrille", mwRoot, new Vector3(0f, 0.68f, 1.02f), new Vector3(0.68f, 0.36f, 0.08f), tireRubber, 0f, 0.40f);
                CreateLocalBox("MowerSeatBase", mwRoot, new Vector3(0f, 0.82f, -0.52f), new Vector3(0.68f, 0.16f, 0.58f), tireRubber, 0f, 0.35f);
                CreateLocalBox("MowerSeatBack", mwRoot, new Vector3(0f, 1.12f, -0.78f), new Vector3(0.68f, 0.56f, 0.14f), tireRubber, 0f, 0.35f);
                CreateOrganicPart("MowerSteerCol", OrganicMeshKind.Cylinder, mwRoot, new Vector3(0f, 1.06f, 0.06f), new Vector3(0.08f, 0.62f, 0.08f), tireRubber, Quaternion.Euler(-22f, 0f, 0f));
                CreateOrganicPart("MowerSteerWheel", OrganicMeshKind.Cylinder, mwRoot, new Vector3(0f, 1.32f, -0.04f), new Vector3(0.46f, 0.07f, 0.46f), tireRubber, Quaternion.Euler(22f, 0f, 0f));
                // 4 Rubber tires with bright hubs
                float[] tzOff = { 0.68f, -0.66f };
                float[] tDia = { 0.48f, 0.68f };
                for (int a = 0; a < 2; a++)
                {
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        CreateOrganicPart($"MowerTire_{a}_{sx}", OrganicMeshKind.Cylinder, mwRoot, new Vector3(sx * 0.66f, tDia[a] * 0.5f, tzOff[a]), new Vector3(tDia[a], 0.24f, tDia[a]), tireRubber, Quaternion.Euler(0f, 0f, 90f), smoothness: 0.22f);
                        CreateOrganicPart($"MowerHub_{a}_{sx}", OrganicMeshKind.Cylinder, mwRoot, new Vector3(sx * 0.72f, tDia[a] * 0.5f, tzOff[a]), new Vector3(tDia[a] * 0.45f, 0.16f, tDia[a] * 0.45f), chromeSteel, Quaternion.Euler(0f, 0f, 90f), smoothness: 0.84f, metallic: 0.85f);
                    }
                }
            }
            // 2 Emerald Wheelbarrows alongside the mower display
            for (int wb = 0; wb < 2; wb++)
            {
                var wbRoot = new GameObject($"GardenWheelbarrow_{wb}").transform;
                wbRoot.SetParent(anchorRoot, false);
                wbRoot.localPosition = new Vector3(mU + 3.4f, 0f, mV + (wb == 0 ? -2.2f : 2.2f));
                wbRoot.localRotation = Quaternion.Euler(0f, 65f + wb * 32f, 0f);
                CreateLocalBox("WheelbarrowHopper", wbRoot, new Vector3(0f, 0.66f, 0.08f), new Vector3(0.84f, 0.44f, 1.15f), emeraldGreen, 0f, 0.62f, 0.28f);
                CreateOrganicPart("WheelbarrowWheel", OrganicMeshKind.Cylinder, wbRoot, new Vector3(0f, 0.24f, 0.72f), new Vector3(0.46f, 0.16f, 0.46f), tireRubber, Quaternion.Euler(0f, 0f, 90f));
                for (int sx = -1; sx <= 1; sx += 2)
                {
                    CreateOrganicPart($"WheelbarrowHandle_{sx}", OrganicMeshKind.Cylinder, wbRoot, new Vector3(sx * 0.34f, 0.58f, -0.58f), new Vector3(0.08f, 1.45f, 0.08f), cedarWood, Quaternion.Euler(84f, 0f, 0f));
                    CreateLocalBox($"WheelbarrowLeg_{sx}", wbRoot, new Vector3(sx * 0.32f, 0.24f, -0.34f), new Vector3(0.08f, 0.48f, 0.10f), tireRubber);
                }
            }

            // Zone 2 (Front-Right): TERRACOTTA PLANTER DISPLAY TABLES W/ SMOOTH ROUNDED LEAFY SHRUBS & FLOWERS
            float ptU = halfU - 4.2f;
            float ptV = depthV * 0.36f;
            Color[] flowerCols = { new Color(0.98f, 0.34f, 0.48f), new Color(1.00f, 0.82f, 0.18f), new Color(0.72f, 0.38f, 0.98f) };
            for (int tIdx = 0; tIdx < 2; tIdx++)
            {
                float tz = ptV + (tIdx == 0 ? -2.4f : 2.4f);
                CreateLocalBox($"GardenTableTop_{tIdx}", anchorRoot, new Vector3(ptU, 0.84f, tz), new Vector3(3.6f, 0.14f, 2.2f), cedarWood, 0f, 0.38f);
                for (int lx = -1; lx <= 1; lx += 2)
                {
                    for (int lz = -1; lz <= 1; lz += 2)
                    {
                        CreateLocalBox($"GardenTableLeg_{tIdx}_{lx}_{lz}", anchorRoot, new Vector3(ptU + lx * 1.5f, 0.42f, tz + lz * 0.85f), new Vector3(0.16f, 0.84f, 0.16f), cedarWood, 0f, 0.36f);
                    }
                }
                for (int p = -1; p <= 1; p++)
                {
                    float px = ptU + p * 1.08f;
                    CreateOrganicPart($"TerracottaPot_{tIdx}_{p}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(px, 1.16f, tz), new Vector3(0.66f, 0.50f, 0.66f), terracotta, smoothness: 0.30f);
                    CreateOrganicPart($"PlanterShrub_{tIdx}_{p}", OrganicMeshKind.Sphere, anchorRoot, new Vector3(px, 1.66f, tz), new Vector3(0.88f, 0.74f, 0.88f), p == 0 ? shrubBright : shrubDark, smoothness: 0.24f);
                    CreateOrganicPart($"PlanterBlossom_{tIdx}_{p}", OrganicMeshKind.Sphere, anchorRoot, new Vector3(px + 0.16f, 1.98f, tz + 0.10f), Vector3.one * 0.28f, flowerCols[(tIdx + p + 3) % flowerCols.Length], emissiveStrength: 0.18f);
                }
            }

            // Zone 3 (Back-Left): STACKED PALLETS OF MULCH & TOPSOIL BAGS
            float mpU = -halfU + 4.0f;
            float mpV = depthV * 0.72f;
            Color[] bagCols = { new Color(0.32f, 0.22f, 0.14f), new Color(0.18f, 0.46f, 0.22f), new Color(0.84f, 0.62f, 0.18f) };
            for (int pal = 0; pal < 2; pal++)
            {
                float pz = mpV + (pal == 0 ? -2.3f : 2.3f);
                CreateLocalBox($"MulchPallet_{pal}", anchorRoot, new Vector3(mpU, 0.12f, pz), new Vector3(3.0f, 0.24f, 2.8f), new Color(0.68f, 0.52f, 0.32f), 0f, 0.28f);
                for (int layer = 0; layer < 3; layer++)
                {
                    for (int bx = -1; bx <= 1; bx += 2)
                    {
                        for (int bz = -1; bz <= 1; bz += 2)
                        {
                            CreateOrganicPart($"MulchBag_{pal}_{layer}_{bx}_{bz}", OrganicMeshKind.Capsule, anchorRoot,
                                new Vector3(mpU + bx * 0.65f, 0.38f + layer * 0.34f, pz + bz * 0.58f),
                                new Vector3(0.42f, 1.12f, 0.76f),
                                bagCols[(pal + layer) % bagCols.Length],
                                Quaternion.Euler(0f, (layer % 2) * 90f, 90f),
                                smoothness: 0.26f);
                        }
                    }
                }
            }

            // Zone 4 (Back-Right): CEDAR ARCH TRELLIS WITH HANGING FERN BASKETS
            float trU = halfU - 4.6f;
            float trV = depthV * 0.72f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    CreateLocalBox($"TrellisPost_{sx}_{sz}", anchorRoot, new Vector3(trU + sx * 2.2f, 2.15f, trV + sz * 2.6f), new Vector3(0.26f, 4.30f, 0.26f), cedarWood, 0f, 0.36f);
                }
            }
            for (int r = -2; r <= 2; r++)
            {
                CreateLocalBox($"TrellisRoofBeam_{r}", anchorRoot, new Vector3(trU, 4.32f, trV + r * 1.25f), new Vector3(5.2f, 0.22f, 0.22f), cedarWood, 0f, 0.38f);
            }
            for (int fb = -1; fb <= 1; fb++)
            {
                float fz = trV + fb * 1.85f;
                CreateOrganicPart($"FernChain_{fb}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(trU, 3.65f, fz), new Vector3(0.05f, 1.25f, 0.05f), chromeSteel);
                CreateOrganicPart($"FernBasket_{fb}", OrganicMeshKind.Sphere, anchorRoot, new Vector3(trU, 2.95f, fz), new Vector3(0.84f, 0.52f, 0.84f), terracotta, smoothness: 0.28f);
                CreateOrganicPart($"FernBasketCrown_{fb}", OrganicMeshKind.Sphere, anchorRoot, new Vector3(trU, 3.18f, fz), new Vector3(1.18f, 0.72f, 1.18f), shrubBright, smoothness: 0.22f);
            }

            BuildAnchorDeptBanners(anchorRoot, halfU, depthV, new Color[]
            {
                mowerRed,
                terracotta,
                new Color(0.24f, 0.66f, 0.28f),
                new Color(0.92f, 0.74f, 0.22f)
            });
        }

        // --- ANCHOR THEME 3: RETRO 90S ELECTRONICS WAREHOUSE (MEGA-BYTES) ---
        private void BuildRetroElectronicsInterior(StoreFrame frame, Transform anchorRoot, float halfU, float depthV, Color theme)
        {
            Color cobaltBlue = new Color(0.10f, 0.36f, 0.92f);
            Color electricYellow = new Color(1.00f, 0.88f, 0.14f);
            Color cyanGlow = new Color(0.16f, 0.94f, 1.00f);
            Color magentaGlow = new Color(0.98f, 0.24f, 0.76f);
            Color beigePc = new Color(0.84f, 0.80f, 0.70f);
            Color speakerBlack = new Color(0.11f, 0.12f, 0.14f);
            Color brassWoofer = new Color(0.88f, 0.70f, 0.26f);

            // Neon-trimmed central checkout island (clear wide lanes on both sides!)
            BuildCheckoutCounterWithRegister(frame, 0f, depthV * 0.20f, 5.2f, cobaltBlue, faceCorridor: true);
            CreateLocalBox("MegaBytesCheckoutNeon", anchorRoot, new Vector3(0f, 0.16f, depthV * 0.20f - 0.62f), new Vector3(5.3f, 0.12f, 0.12f), electricYellow, 1.65f);

            // Zone 1 (Front-Left): TIERED WALL-OF-TVs DEMO BANK — chunky 90s CRT TVs glowing cyan/magenta/gold color-bar screens!
            float tvU = -halfU + 2.4f;
            float tvV = depthV * 0.38f;
            CreateLocalBox("WallOfTvsRack", anchorRoot, new Vector3(tvU, 2.25f, tvV), new Vector3(1.55f, 4.50f, 9.6f), new Color(0.16f, 0.18f, 0.24f), 0f, 0.45f, 0.55f);
            Color[] barCols = { cyanGlow, magentaGlow, electricYellow, new Color(0.24f, 0.96f, 0.48f), cobaltBlue };
            for (int tier = 0; tier < 3; tier++)
            {
                float ty = 0.88f + tier * 1.38f;
                for (int col = -2; col <= 2; col++)
                {
                    float tz = tvV + col * 1.72f;
                    CreateLocalBox($"CrtChassis_{tier}_{col}", anchorRoot, new Vector3(tvU + 0.25f, ty, tz), new Vector3(1.12f, 1.04f, 1.32f), speakerBlack, 0f, 0.42f);
                    Color scrCol = barCols[(tier * 2 + col + 10) % barCols.Length];
                    CreateLocalBox($"CrtScreen_{tier}_{col}", anchorRoot, new Vector3(tvU + 0.82f, ty + 0.04f, tz), new Vector3(0.06f, 0.76f, 1.02f), scrCol, 1.45f);
                    // Vertical SMPTE test bar stripe accent
                    Color bar2 = barCols[(tier + col + 11) % barCols.Length];
                    CreateLocalBox($"CrtTestBar_{tier}_{col}", anchorRoot, new Vector3(tvU + 0.84f, ty + 0.04f, tz + 0.24f), new Vector3(0.05f, 0.74f, 0.30f), bar2, 1.50f);
                }
            }

            // Zone 2 (Front-Right): BEIGE 90s PC & CRT MONITOR DEMO AISLES
            float pcU = halfU - 4.4f;
            float pcV = depthV * 0.36f;
            for (int tbl = 0; tbl < 2; tbl++)
            {
                float tz = pcV + (tbl == 0 ? -2.6f : 2.6f);
                CreateLocalBox($"PcDemoTable_{tbl}", anchorRoot, new Vector3(pcU, 0.86f, tz), new Vector3(4.2f, 0.16f, 1.85f), new Color(0.26f, 0.30f, 0.38f), 0f, 0.56f);
                CreateLocalBox($"PcDemoTableTrim_{tbl}", anchorRoot, new Vector3(pcU, 0.86f, tz - 0.94f), new Vector3(4.24f, 0.10f, 0.08f), cobaltBlue, 0.85f);
                CreateLocalBox($"PcDemoPedL_{tbl}", anchorRoot, new Vector3(pcU - 1.6f, 0.42f, tz), new Vector3(0.26f, 0.84f, 1.40f), speakerBlack);
                CreateLocalBox($"PcDemoPedR_{tbl}", anchorRoot, new Vector3(pcU + 1.6f, 0.42f, tz), new Vector3(0.26f, 0.84f, 1.40f), speakerBlack);
                for (int st = -1; st <= 1; st++)
                {
                    float sx = pcU + st * 1.28f;
                    // Beige desktop PC tower + chunky CRT monitor + keyboard
                    CreateLocalBox($"BeigeTower_{tbl}_{st}", anchorRoot, new Vector3(sx + 0.36f, 1.26f, tz + 0.18f), new Vector3(0.32f, 0.64f, 0.62f), beigePc, 0f, 0.38f);
                    CreateLocalBox($"BeigeCrt_{tbl}_{st}", anchorRoot, new Vector3(sx - 0.12f, 1.24f, tz + 0.14f), new Vector3(0.56f, 0.52f, 0.54f), beigePc, 0f, 0.38f);
                    CreateLocalBox($"BeigeCrtGlow_{tbl}_{st}", anchorRoot, new Vector3(sx - 0.12f, 1.26f, tz - 0.14f), new Vector3(0.42f, 0.36f, 0.04f), (st % 2 == 0) ? cyanGlow : new Color(0.28f, 0.92f, 0.64f), 1.35f);
                    CreateLocalBox($"BeigeKeyboard_{tbl}_{st}", anchorRoot, new Vector3(sx - 0.08f, 0.98f, tz - 0.48f), new Vector3(0.58f, 0.07f, 0.24f), beigePc, 0f, 0.34f);
                }
            }

            // Zone 3 (Back-Left): HI-FI AUDIO SPEAKER PYRAMIDS W/ BRASS WOOFER CONES & GLOWING VU METERS!
            float hiU = -halfU + 4.4f;
            float hiV = depthV * 0.72f;
            for (int sp = -1; sp <= 1; sp++)
            {
                float sz = hiV + sp * 2.15f;
                float spH = sp == 0 ? 3.20f : 2.35f;
                CreateLocalBox($"HiFiTower_{sp}", anchorRoot, new Vector3(hiU, spH * 0.5f, sz), new Vector3(1.15f, spH, 1.25f), speakerBlack, 0f, 0.52f);
                // Dual gleaming brass circular woofer cones + tweeter dome facing inward (+X)
                CreateOrganicPart($"BrassWooferLow_{sp}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(hiU + 0.59f, 0.78f, sz), new Vector3(0.76f, 0.10f, 0.76f), brassWoofer, Quaternion.Euler(0f, 0f, 90f), smoothness: 0.86f, metallic: 0.88f);
                CreateOrganicPart($"BrassWooferMid_{sp}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(hiU + 0.59f, 1.56f, sz), new Vector3(0.58f, 0.10f, 0.58f), brassWoofer, Quaternion.Euler(0f, 0f, 90f), smoothness: 0.86f, metallic: 0.88f);
                CreateOrganicPart($"HiFiTweeter_{sp}", OrganicMeshKind.Sphere, anchorRoot, new Vector3(hiU + 0.58f, spH - 0.36f, sz), Vector3.one * 0.28f, brassWoofer, smoothness: 0.90f, metallic: 0.90f);
                // Glowing green-amber VU-meter equalizer strip
                CreateLocalBox($"HiFiVuMeter_{sp}", anchorRoot, new Vector3(hiU + 0.60f, spH - 0.76f, sz), new Vector3(0.05f, 0.14f, 0.74f), new Color(0.24f, 0.98f, 0.44f), 1.55f);
            }

            // Zone 4 (Back-Right): RETRO SOFTWARE & MEDIA GONDOLA AISLES
            float swU = halfU - 4.4f;
            float swV = depthV * 0.72f;
            CreateLocalBox("SoftwareGondolaA", anchorRoot, new Vector3(swU, 1.15f, swV - 1.8f), new Vector3(4.4f, 2.30f, 0.95f), cobaltBlue, 0.12f, 0.50f);
            CreateLocalBox("SoftwareGondolaB", anchorRoot, new Vector3(swU, 1.15f, swV + 1.8f), new Vector3(4.4f, 2.30f, 0.95f), cobaltBlue, 0.12f, 0.50f);
            CreateLocalBox("SoftwareHeaderA", anchorRoot, new Vector3(swU, 2.42f, swV - 1.8f), new Vector3(4.5f, 0.26f, 1.02f), electricYellow, 1.25f);
            CreateLocalBox("SoftwareHeaderB", anchorRoot, new Vector3(swU, 2.42f, swV + 1.8f), new Vector3(4.5f, 0.26f, 1.02f), cyanGlow, 1.25f);

            BuildAnchorDeptBanners(anchorRoot, halfU, depthV, new Color[]
            {
                cyanGlow,
                electricYellow,
                magentaGlow,
                cobaltBlue
            });
        }

        // --- ANCHOR THEME 4: SPORTING GOODS LODGE (APEX OUTDOOR) ---
        private void BuildSportingLodgeInterior(StoreFrame frame, Transform anchorRoot, float halfU, float depthV, float midX, float midZ, Color lightColor, Color theme)
        {
            Color timberDark = new Color(0.42f, 0.25f, 0.13f);
            Color cedarWood = new Color(0.62f, 0.38f, 0.18f);
            Color chromeSteel = new Color(0.84f, 0.87f, 0.92f);
            Color basketOrange = new Color(0.96f, 0.42f, 0.08f);
            Color kayakRed = new Color(0.90f, 0.16f, 0.18f);
            Color kayakYellow = new Color(0.98f, 0.80f, 0.14f);
            Color tentGreen = new Color(0.16f, 0.50f, 0.28f);
            Color tentAmber = new Color(0.96f, 0.64f, 0.18f);
            Color lanternGlow = new Color(1.00f, 0.86f, 0.42f);

            float chkU = Mathf.Min(9.4f, halfU * 0.54f);
            BuildCheckoutCounterWithRegister(frame, -chkU, depthV * 0.18f, 4.2f, timberDark, faceCorridor: true);

            // Zone 1 (Front-Right): HARDWOOD COURT INLAY (MAT_WOOD_PLANK) W/ BASKETBALL HOOP & ORANGE BALL CAGE!
            float courtU = halfU - 5.4f;
            float courtV = depthV * 0.36f;
            Vector3 courtWorld = frame.ToWorld(courtU, 0.025f, courtV);
            bool swappedAxes = frame.DoorSide == 0 || frame.DoorSide == 1;
            Vector3 courtScale = swappedAxes ? new Vector3(9.6f, 0.05f, 7.6f) : new Vector3(7.6f, 0.05f, 9.6f);
            // Hardwood basketball court inlay raised cleanly +0.025f above Anchor stone floor (ZERO Z-fighting!)
            CreateFloorBox("SportingHardwoodCourtInlay",
                courtWorld,
                courtScale,
                new Color(0.84f, 0.64f, 0.36f), lightColor, smoothness: 0.72f, tileScale: 0.42f, ceilingStripIntensity: 0.68f,
                groutColor: new Color(0.46f, 0.30f, 0.14f), surfaceMode: 2, secondaryColor: new Color(0.72f, 0.50f, 0.24f));

            // Crisp white painted court key lines + freestanding basketball hoop
            CreateLocalBox("CourtKeyLineF", anchorRoot, new Vector3(courtU, 0.062f, courtV - 3.6f), new Vector3(5.6f, 0.02f, 0.16f), Color.white);
            CreateLocalBox("CourtKeyLineB", anchorRoot, new Vector3(courtU, 0.062f, courtV + 3.6f), new Vector3(5.6f, 0.02f, 0.16f), Color.white);
            float hoopU = halfU - 2.1f;
            CreateLocalBox("HoopBaseWeight", anchorRoot, new Vector3(hoopU, 0.32f, courtV), new Vector3(1.15f, 0.64f, 1.35f), new Color(0.14f, 0.15f, 0.18f), 0f, 0.45f);
            CreateOrganicPart("HoopPole", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(hoopU, 2.25f, courtV), new Vector3(0.22f, 3.90f, 0.22f), new Color(0.16f, 0.18f, 0.22f), smoothness: 0.65f, metallic: 0.72f);
            CreateLocalBox("HoopArm", anchorRoot, new Vector3(hoopU - 0.55f, 3.85f, courtV), new Vector3(1.15f, 0.20f, 0.20f), new Color(0.16f, 0.18f, 0.22f));
            CreateLocalBox("HoopBackboard", anchorRoot, new Vector3(hoopU - 1.12f, 4.10f, courtV), new Vector3(0.12f, 1.55f, 2.25f), new Color(0.86f, 0.94f, 1.00f), 0.18f, 0.90f);
            CreateOrganicPart("HoopOrangeRim", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(hoopU - 1.56f, 3.65f, courtV), new Vector3(0.76f, 0.08f, 0.76f), basketOrange, emissiveStrength: 0.20f);
            CreateOrganicPart("HoopWhiteNet", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(hoopU - 1.56f, 3.30f, courtV), new Vector3(0.56f, 0.62f, 0.56f), Color.white, smoothness: 0.20f);

            // Caged basketball rack filled with orange basketballs
            float cageU = courtU - 2.6f;
            float cageV = courtV + 3.4f;
            CreateLocalBox("BallCageBase", anchorRoot, new Vector3(cageU, 0.16f, cageV), new Vector3(1.55f, 0.14f, 1.55f), chromeSteel, 0f, 0.80f, 0.82f);
            for (int cx = -1; cx <= 1; cx += 2)
            {
                for (int cz = -1; cz <= 1; cz += 2)
                {
                    CreateOrganicPart($"BallCagePost_{cx}_{cz}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(cageU + cx * 0.72f, 0.84f, cageV + cz * 0.72f), new Vector3(0.08f, 1.38f, 0.08f), chromeSteel, smoothness: 0.84f, metallic: 0.85f);
                }
            }
            for (int b = 0; b < 6; b++)
            {
                float bx = cageU + ((b % 2) == 0 ? -0.32f : 0.32f);
                float bz = cageV + (((b / 2) % 2) == 0 ? -0.32f : 0.32f);
                float by = 0.48f + (b / 4) * 0.50f;
                CreateOrganicPart($"OrangeBasketball_{b}", OrganicMeshKind.Sphere, anchorRoot, new Vector3(bx, by, bz), Vector3.one * 0.52f, basketOrange, smoothness: 0.36f);
            }

            // Zone 2 (Front-Left): SMOOTH TAPERED KAYAKS ON TIMBER DISPLAY CRADLES
            float kyU = -halfU + 4.4f;
            float kyV = depthV * 0.38f;
            Color[] kayakCols = { kayakRed, kayakYellow };
            for (int k = 0; k < 2; k++)
            {
                float kz = kyV + (k == 0 ? -1.8f : 1.8f);
                // Timber cradle A-frame uprights
                for (int cx = -1; cx <= 1; cx += 2)
                {
                    CreateLocalBox($"KayakCradle_{k}_{cx}", anchorRoot, new Vector3(kyU + cx * 1.45f, 0.62f, kz), new Vector3(0.22f, 1.24f, 1.05f), cedarWood, 0f, 0.36f);
                }
                // Smooth tapered kayak hull (multi-capsule hull + recessed dark cockpit + paddle)
                float kyY = 1.24f + k * 0.14f;
                CreateOrganicPart($"KayakHullCenter_{k}", OrganicMeshKind.Capsule, anchorRoot, new Vector3(kyU, kyY, kz), new Vector3(0.86f, 4.4f, 0.54f), kayakCols[k], Quaternion.Euler(0f, 0f, 90f), smoothness: 0.76f);
                CreateOrganicPart($"KayakBowTip_{k}", OrganicMeshKind.Capsule, anchorRoot, new Vector3(kyU + 2.15f, kyY + 0.05f, kz), new Vector3(0.50f, 1.65f, 0.34f), kayakCols[k], Quaternion.Euler(0f, 0f, 84f), smoothness: 0.76f);
                CreateOrganicPart($"KayakSternTip_{k}", OrganicMeshKind.Capsule, anchorRoot, new Vector3(kyU - 2.15f, kyY + 0.05f, kz), new Vector3(0.50f, 1.65f, 0.34f), kayakCols[k], Quaternion.Euler(0f, 0f, -84f), smoothness: 0.76f);
                CreateOrganicPart($"KayakCockpit_{k}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(kyU, kyY + 0.25f, kz), new Vector3(1.15f, 0.10f, 0.56f), new Color(0.14f, 0.16f, 0.18f));
                CreateOrganicPart($"KayakPaddle_{k}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(kyU, kyY + 0.42f, kz), new Vector3(0.06f, 3.2f, 0.06f), chromeSteel, Quaternion.Euler(0f, 12f, 90f));
            }

            // Zone 3 (Back-Left): PITCHED DOME CAMPING TENT W/ WARM GLOWING INTERIOR LANTERN
            float tnU = -halfU + 4.8f;
            float tnV = depthV * 0.72f;
            CreateLocalBox("CampTentFootprint", anchorRoot, new Vector3(tnU, 0.045f, tnV), new Vector3(5.6f, 0.04f, 5.6f), new Color(0.24f, 0.30f, 0.22f), 0f, 0.18f);
            CreateOrganicPart("DomeTentCanopy", OrganicMeshKind.Sphere, anchorRoot, new Vector3(tnU, 0.85f, tnV), new Vector3(4.5f, 3.3f, 4.5f), tentGreen, smoothness: 0.28f);
            CreateOrganicPart("DomeTentRainfly", OrganicMeshKind.Sphere, anchorRoot, new Vector3(tnU, 1.65f, tnV), new Vector3(3.6f, 1.85f, 3.6f), tentAmber, smoothness: 0.32f);
            // Open tent entrance arch + warm glowing camp lantern inside!
            CreateLocalBox("DomeTentDoorOpening", anchorRoot, new Vector3(tnU + 2.02f, 0.82f, tnV), new Vector3(0.32f, 1.48f, 1.45f), new Color(0.16f, 0.12f, 0.08f));
            CreateOrganicPart("CampLanternGlow", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(tnU + 1.55f, 0.58f, tnV), new Vector3(0.36f, 0.52f, 0.36f), lanternGlow, emissiveStrength: 1.90f);
            CreateStorePointLight("CampTentLanternLight", frame.ToWorld(tnU + 1.6f, 1.25f, tnV), lanternGlow, range: 11f, intensity: 1.55f);

            // Zone 4 (Back-Right): CHROME WEIGHT BENCH, LOADED BARBELL & DUMBBELL RACK
            float ftU = halfU - 4.4f;
            float ftV = depthV * 0.72f;
            CreateLocalBox("FitnessRubberMat", anchorRoot, new Vector3(ftU, 0.045f, ftV), new Vector3(5.4f, 0.04f, 6.2f), new Color(0.14f, 0.15f, 0.17f), 0f, 0.24f);
            // Chrome weight bench + uprights + barbell w/ iron weight plates
            CreateLocalBox("WeightBenchPad", anchorRoot, new Vector3(ftU - 0.6f, 0.58f, ftV - 1.2f), new Vector3(2.25f, 0.16f, 0.58f), new Color(0.12f, 0.13f, 0.15f), 0f, 0.42f);
            CreateLocalBox("WeightBenchFrame", anchorRoot, new Vector3(ftU - 0.6f, 0.28f, ftV - 1.2f), new Vector3(1.85f, 0.54f, 0.16f), chromeSteel, 0f, 0.85f, 0.88f);
            for (int sz = -1; sz <= 1; sz += 2)
            {
                CreateOrganicPart($"BenchRackUpright_{sz}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(ftU + 0.35f, 0.84f, ftV - 1.2f + sz * 0.62f), new Vector3(0.10f, 1.62f, 0.10f), chromeSteel, smoothness: 0.86f, metallic: 0.88f);
                CreateOrganicPart($"BarbellPlate_{sz}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(ftU + 0.35f, 1.52f, ftV - 1.2f + sz * 1.12f), new Vector3(0.68f, 0.14f, 0.68f), new Color(0.18f, 0.20f, 0.22f), Quaternion.Euler(90f, 0f, 0f), smoothness: 0.52f, metallic: 0.72f);
            }
            CreateOrganicPart("BarbellBar", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(ftU + 0.35f, 1.52f, ftV - 1.2f), new Vector3(0.07f, 2.75f, 0.07f), chromeSteel, Quaternion.Euler(90f, 0f, 0f), smoothness: 0.90f, metallic: 0.92f);

            // 2-tier steel dumbbell rack stocked with chrome dumbbells
            CreateLocalBox("DumbbellRackFrame", anchorRoot, new Vector3(ftU + 1.45f, 0.56f, ftV + 1.6f), new Vector3(0.85f, 1.10f, 3.4f), new Color(0.22f, 0.24f, 0.28f), 0f, 0.60f, 0.72f);
            for (int db = -2; db <= 2; db++)
            {
                float dz = ftV + 1.6f + db * 0.58f;
                CreateOrganicPart($"DumbbellBar_{db}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(ftU + 1.38f, 1.14f, dz), new Vector3(0.06f, 0.44f, 0.06f), chromeSteel, Quaternion.Euler(0f, 0f, 90f));
                CreateOrganicPart($"DumbbellEndL_{db}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(ftU + 1.18f, 1.14f, dz), new Vector3(0.24f, 0.12f, 0.24f), new Color(0.14f, 0.15f, 0.17f), Quaternion.Euler(0f, 0f, 90f));
                CreateOrganicPart($"DumbbellEndR_{db}", OrganicMeshKind.Cylinder, anchorRoot, new Vector3(ftU + 1.58f, 1.14f, dz), new Vector3(0.24f, 0.12f, 0.24f), new Color(0.14f, 0.15f, 0.17f), Quaternion.Euler(0f, 0f, 90f));
            }

            BuildAnchorDeptBanners(anchorRoot, halfU, depthV, new Color[]
            {
                kayakRed,
                basketOrange,
                tentGreen,
                tentAmber
            });
        }

        private void BuildAnchorDeptBanners(Transform anchorRoot, float halfU, float depthV, Color[] bannerCols)
        {
            Color brushedSteel = new Color(0.80f, 0.84f, 0.90f);
            Vector3[] bannerCoords =
            {
                new Vector3(-halfU * 0.55f, 8.4f, depthV * 0.36f),
                new Vector3(halfU * 0.55f, 8.4f, depthV * 0.36f),
                new Vector3(-halfU * 0.55f, 8.4f, depthV * 0.72f),
                new Vector3(halfU * 0.55f, 8.4f, depthV * 0.72f)
            };
            for (int b = 0; b < 4; b++)
            {
                CreateLocalBox($"DeptBanner_{b}", anchorRoot, bannerCoords[b], new Vector3(4.8f, 1.25f, 0.18f), bannerCols[b % bannerCols.Length], 0.65f);
                CreateLocalBox($"DeptBannerRodL_{b}", anchorRoot, bannerCoords[b] + new Vector3(-2.0f, 2.7f, 0f), new Vector3(0.08f, 4.4f, 0.08f), brushedSteel);
                CreateLocalBox($"DeptBannerRodR_{b}", anchorRoot, bannerCoords[b] + new Vector3(2.0f, 2.7f, 0f), new Vector3(0.08f, 4.4f, 0.08f), brushedSteel);
            }
        }

        private void BuildFullWidthCorridorEntrance(string doorName, Vector3 doorCenter, Vector3 inwardNormal, float doorWidth, System.Random rng)
        {
            inwardNormal.y = 0f;
            inwardNormal.Normalize();
            Vector3 outward = -inwardNormal;
            Vector3 tangent = new Vector3(-inwardNormal.z, 0f, inwardNormal.x);

            float halfW = doorWidth * 0.5f; // 17.0u -> spans entire 34.0u corridor width!
            bool alongX = Mathf.Abs(inwardNormal.x) > 0.5f;
            float headerTopY = Mathf.Max(Floor2Y, 14.5f);

            // Flanking masonry piers connecting the 34u commercial glass bank into the outer mall walls
            Color pierCol = MallPlasterWallColor;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pierCenter = doorCenter + tangent * (side * (halfW + 1.15f));
                AddOrientedWallBox(pierCenter, alongX ? 1.8f : 2.3f, alongX ? 2.3f : 1.8f, 0f, headerTopY + 3.0f, pierCol, false);
            }

            // Blocking WallBox across the entire 34u closed glass entrance (disabled on OpenGlassDoor so zombies flood in!)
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
                MaxY = 7.2f,
                IsStoreWall = false
            });

            // PERMANENT PLAYER-ONLY ONE-WAY THRESHOLD BLOCKER (NEVER removed when door opens!)
            // Guarantees player & Segways can NEVER exit into the exterior parking lot even when doors are wide open!
            Vector3 playerBlockCenter = doorCenter + inwardNormal * 0.45f;
            float pBlockSX = alongX ? 0.90f : (doorWidth + 4.0f);
            float pBlockSZ = alongX ? (doorWidth + 4.0f) : 0.90f;
            PlayerOnlyWalls.Add(new WallBox
            {
                MinX = playerBlockCenter.x - pBlockSX * 0.5f,
                MaxX = playerBlockCenter.x + pBlockSX * 0.5f,
                MinZ = playerBlockCenter.z - pBlockSZ * 0.5f,
                MaxZ = playerBlockCenter.z + pBlockSZ * 0.5f,
                MinY = 0f,
                MaxY = 22.0f,
                IsStoreWall = false
            });

            // Commercial 34u-Wide Glass Entrance Bank Visual Frame (local +Z = inward into mall)
            var frameRoot = new GameObject($"{doorName}_FullWidthGlassBank").transform;
            frameRoot.SetParent(_mallRoot.transform, false);
            frameRoot.position = doorCenter;
            frameRoot.rotation = Quaternion.LookRotation(inwardNormal, Vector3.up);

            Color brushedSteel = new Color(0.72f, 0.76f, 0.82f);
            Color darkAluminum = new Color(0.22f, 0.25f, 0.30f);
            Material glassMat = CreateGlassMaterial(new Color(0.70f, 0.90f, 1.00f, 0.28f));

            // Heavy outer jambs, tall steel mullions, overhead glass transom & exterior steel vestibule canopy
            CreateLocalBox("LeftOuterJamb", frameRoot, new Vector3(-halfW - 0.16f, headerTopY * 0.5f, 0f), new Vector3(0.38f, headerTopY, 0.60f), darkAluminum, 0f, 0.55f, 0.75f);
            CreateLocalBox("RightOuterJamb", frameRoot, new Vector3(halfW + 0.16f, headerTopY * 0.5f, 0f), new Vector3(0.38f, headerTopY, 0.60f), darkAluminum, 0f, 0.55f, 0.75f);
            CreateLocalBox("MainTransomBeam", frameRoot, new Vector3(0f, 5.25f, 0f), new Vector3(doorWidth + 0.68f, 0.40f, 0.60f), darkAluminum, 0f, 0.55f, 0.78f);
            CreateLocalBox("UpperFasciaHeader", frameRoot, new Vector3(0f, headerTopY - 0.30f, 0f), new Vector3(doorWidth + 0.88f, 0.64f, 0.68f), brushedSteel, 0f, 0.65f, 0.80f);

            // Overhead translucent glass transom clerestory panes letting bright daytime sky shine into the corridor!
            float transomH = Mathf.Max(2.8f, headerTopY - 5.9f);
            var transomPane = GameObject.CreatePrimitive(PrimitiveType.Cube);
            transomPane.name = "OverheadTransomGlass";
            transomPane.transform.SetParent(frameRoot, false);
            transomPane.transform.localPosition = new Vector3(0f, 5.45f + transomH * 0.5f, 0f);
            transomPane.transform.localScale = new Vector3(doorWidth - 0.3f, transomH, 0.10f);
            var transomCol = transomPane.GetComponent<Collider>();
            if (transomCol != null) Destroy(transomCol);
            transomPane.GetComponent<MeshRenderer>().sharedMaterial = glassMat;

            // Exterior brushed-steel vestibule entrance canopy overhanging the sunlit sidewalk
            CreateLocalBox("VestibuleCanopyRoof", frameRoot, new Vector3(0f, 5.55f, -3.2f), new Vector3(doorWidth + 1.2f, 0.34f, 6.4f), brushedSteel, 0f, 0.62f, 0.72f);
            CreateLocalBox("VestibuleCanopyRim", frameRoot, new Vector3(0f, 5.55f, -6.35f), new Vector3(doorWidth + 1.3f, 0.44f, 0.24f), darkAluminum, 0f, 0.55f, 0.80f);
            CreateLocalBox("CanopyPillarL", frameRoot, new Vector3(-halfW + 0.35f, 2.75f, -5.8f), new Vector3(0.42f, 5.5f, 0.42f), brushedSteel, 0f, 0.65f, 0.82f);
            CreateLocalBox("CanopyPillarR", frameRoot, new Vector3(halfW - 0.35f, 2.75f, -5.8f), new Vector3(0.42f, 5.5f, 0.42f), brushedSteel, 0f, 0.65f, 0.82f);

            // Overhead status beacon bar spanning the commercial entrance (sky-blue when closed -> pulsing crimson when breached!)
            var beaconGo = CreateLocalBox("DoorStatusBeacon", frameRoot, new Vector3(0f, 5.66f, 0.20f), new Vector3(doorWidth * 0.82f, 0.38f, 0.28f), new Color(0.32f, 0.86f, 1.0f), 1.05f);

            // Divide the 34u-wide entrance bank into 4 commercial double-door bays (8.5u each = 8 tall glass leaves!)
            const int bayCount = 4;
            float bayW = doorWidth / bayCount; // 8.5u per double-door bay
            Transform mainLeftPivot = null;
            Transform mainRightPivot = null;
            var extraLefts = new List<Transform>(3);
            var extraRights = new List<Transform>(3);

            for (int b = 0; b < bayCount; b++)
            {
                float bayLeft = -halfW + b * bayW;
                float bayRight = bayLeft + bayW;
                if (b > 0)
                {
                    CreateLocalBox($"SteelMullion_{b}", frameRoot, new Vector3(bayLeft, headerTopY * 0.5f, 0f), new Vector3(0.24f, headerTopY, 0.44f), brushedSteel, 0f, 0.72f, 0.85f);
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

            // Build bright visible SUNLIT DAYTIME EXTERIOR PARKING LOT boxed cleanly behind the 34u glass doors!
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
            // Local +Z points OUTWARD into the exterior parking lot (100% outside player containment threshold!)
            extRoot.rotation = Quaternion.LookRotation(outward, Vector3.up);

            // Strictly boxed width so bright sky/lot stays framed behind the 34u glass doors and NEVER leaks around mall edges!
            float boxW = doorWidth + 24f; // 58u wide light-tight diorama box
            float halfBoxW = boxW * 0.5f;

            // 1. Biome-matched entrance sidewalk, concrete curbs & asphalt deck
            bool isNight = BiomeType == MallBiomeType.BlackFriday;
            bool isRain = BiomeType == MallBiomeType.FloodedMall;
            bool isBackrooms = BiomeType == MallBiomeType.BackroomsWing;

            Color sidewalkCol = isNight ? new Color(0.56f, 0.58f, 0.64f)
                : (isRain ? new Color(0.62f, 0.66f, 0.68f)
                : (isBackrooms ? new Color(0.72f, 0.68f, 0.58f) : new Color(0.84f, 0.83f, 0.79f)));
            Color curbCol = isNight ? new Color(0.64f, 0.65f, 0.70f) : new Color(0.90f, 0.88f, 0.82f);
            Color asphaltCol = isNight ? new Color(0.20f, 0.22f, 0.28f)
                : (isRain ? new Color(0.24f, 0.29f, 0.34f)
                : (isBackrooms ? new Color(0.32f, 0.31f, 0.29f) : new Color(0.36f, 0.38f, 0.42f)));
            float asphaltSmooth = isRain ? 0.74f : 0.24f;
            Color stallYellow = new Color(0.98f, 0.82f, 0.16f);
            Color crosswalkWhite = new Color(0.95f, 0.96f, 0.98f);

            CreateLocalBox("ExteriorSidewalk", extRoot, new Vector3(0f, -0.02f, 3.6f), new Vector3(boxW - 0.8f, 0.16f, 6.8f), sidewalkCol, 0f, 0.25f);
            CreateLocalBox("ExteriorCurb", extRoot, new Vector3(0f, 0.08f, 7.05f), new Vector3(boxW - 0.8f, 0.22f, 0.44f), curbCol, 0f, 0.32f);
            CreateLocalBox("PerimeterRearCurb", extRoot, new Vector3(0f, 0.08f, 37.8f), new Vector3(boxW - 1.2f, 0.24f, 0.48f), curbCol, 0f, 0.30f);

            // 2. Exterior asphalt parking lot stretching from Z=7 to Z=43
            CreateLocalBox("ParkingLotAsphalt", extRoot, new Vector3(0f, -0.10f, 25.5f), new Vector3(boxW - 0.8f, 0.18f, 38f), asphaltCol, 0f, asphaltSmooth);

            // Crisp white crosswalk stripes right outside the mall entrance doors
            for (int c = -5; c <= 5; c++)
            {
                CreateLocalBox($"Crosswalk_{c}", extRoot, new Vector3(c * 2.4f, 0.01f, 9.6f), new Vector3(1.2f, 0.03f, 3.4f), crosswalkWhite, isNight ? 0.22f : 0.12f);
            }

            // Yellow painted parking stall stripes + concrete wheel-stops along two rows (Z = 15..22 and Z = 28..35)
            for (int s = -5; s <= 5; s++)
            {
                float sx = s * 4.6f;
                CreateLocalBox($"StallLineA_{s}", extRoot, new Vector3(sx, 0.01f, 18.2f), new Vector3(0.22f, 0.03f, 6.8f), stallYellow, isNight ? 0.22f : 0.10f);
                CreateLocalBox($"StallLineB_{s}", extRoot, new Vector3(sx, 0.01f, 31.8f), new Vector3(0.22f, 0.03f, 6.8f), stallYellow, isNight ? 0.22f : 0.10f);
                if (s < 5)
                {
                    float stopX = sx + 2.3f;
                    CreateLocalBox($"WheelStopA_{s}", extRoot, new Vector3(stopX, 0.09f, 21.1f), new Vector3(2.15f, 0.16f, 0.28f), curbCol, 0f, 0.26f);
                    CreateLocalBox($"WheelStopB_{s}", extRoot, new Vector3(stopX, 0.09f, 28.9f), new Vector3(2.15f, 0.16f, 0.28f), curbCol, 0f, 0.26f);
                }
            }
            CreateLocalBox("StallSpineA", extRoot, new Vector3(0f, 0.01f, 21.6f), new Vector3(boxW - 8f, 0.03f, 0.24f), stallYellow, isNight ? 0.22f : 0.10f);
            CreateLocalBox("StallSpineB", extRoot, new Vector3(0f, 0.01f, 28.4f), new Vector3(boxW - 8f, 0.03f, 0.24f), stallYellow, isNight ? 0.22f : 0.10f);

            // 3. Sculpted cartoon 90s cars, wood-panel station wagons & mall security cruisers (6 per door => 24 across 4 lots >= 12!)
            Color[] carColors =
            {
                new Color(0.14f, 0.72f, 0.78f), // 90s mall teal
                new Color(0.92f, 0.22f, 0.24f), // Cherry red
                new Color(0.98f, 0.78f, 0.16f), // Taxi / mustard yellow
                new Color(0.94f, 0.91f, 0.80f), // 90s cream wagon
                new Color(0.18f, 0.34f, 0.68f), // Deep navy sedan
                new Color(0.26f, 0.68f, 0.42f)  // Forest teal-green
            };
            float[] carSlotsX = { -16.1f, -6.9f, 6.9f, 16.1f, -11.5f, 11.5f };
            float[] carSlotsZ = { 18.2f, 18.2f, 18.2f, 18.2f, 31.8f, 31.8f };
            for (int c = 0; c < carSlotsX.Length; c++)
            {
                int vehicleStyle = (c == 2) ? 2 : (c % 2 == 1 ? 1 : 0); // 0=Sedan, 1=Station Wagon, 2=Mall Security Cruiser
                Color bodyCol = vehicleStyle == 2
                    ? new Color(0.95f, 0.96f, 0.98f)
                    : carColors[(c + rng.Next(0, carColors.Length)) % carColors.Length];
                float yawJitter = (c >= 4 ? 180f : 0f) + rng.Next(-6, 7);
                BuildParkedCartoonCar(extRoot, new Vector3(carSlotsX[c], 0f, carSlotsZ[c]), yawJitter, bodyCol, vehicleStyle, isNight || isRain);
                ExteriorCarsCount++;
            }

            // 4. Tall sculpted dual-arm parking-lot light poles matched per Stage biome (3 per door => 12 across 4 lots)
            Color poleCol = isBackrooms ? new Color(0.46f, 0.44f, 0.40f) : new Color(0.50f, 0.55f, 0.62f);
            Color bulbCol = isNight ? new Color(1.00f, 0.74f, 0.26f)
                : (isRain ? new Color(0.58f, 0.92f, 1.00f)
                : (isBackrooms ? new Color(1.00f, 0.84f, 0.34f) : new Color(1.00f, 0.97f, 0.86f)));
            float lampEmissive = isNight ? 1.85f : (isRain ? 1.45f : (isBackrooms ? 1.65f : 0.75f));
            float[] lampX = { -18f, 0f, 18f };
            for (int l = 0; l < lampX.Length; l++)
            {
                Vector3 lp = new Vector3(lampX[l], 0f, 25.0f);
                CreateOrganicPart($"LotLampBase_{l}", OrganicMeshKind.Cylinder, extRoot, lp + new Vector3(0f, 0.55f, 0f), new Vector3(0.92f, 1.12f, 0.92f), curbCol, null, 0f, 0.26f);
                CreateOrganicPart($"LotLampPole_{l}", OrganicMeshKind.Cylinder, extRoot, lp + new Vector3(0f, 5.3f, 0f), new Vector3(0.26f, 9.6f, 0.26f), poleCol, null, 0f, 0.58f, 0.75f);
                CreateLocalBox($"LotLampCrossArm_{l}", extRoot, lp + new Vector3(0f, 10.0f, 0f), new Vector3(3.2f, 0.22f, 0.24f), poleCol, 0f, 0.58f, 0.75f);
                CreateLocalBox($"LotLampHoodL_{l}", extRoot, lp + new Vector3(-1.35f, 9.96f, 0f), new Vector3(0.92f, 0.20f, 0.64f), poleCol, 0f, 0.55f, 0.65f);
                CreateLocalBox($"LotLampHoodR_{l}", extRoot, lp + new Vector3(1.35f, 9.96f, 0f), new Vector3(0.92f, 0.20f, 0.64f), poleCol, 0f, 0.55f, 0.65f);
                CreateLocalBox($"LotLampLensL_{l}", extRoot, lp + new Vector3(-1.35f, 9.80f, 0f), new Vector3(0.76f, 0.12f, 0.50f), bulbCol, lampEmissive);
                CreateLocalBox($"LotLampLensR_{l}", extRoot, lp + new Vector3(1.35f, 9.80f, 0f), new Vector3(0.76f, 0.12f, 0.50f), bulbCol, lampEmissive);
                ExteriorLightPolesCount++;
            }

            // 5. Distant rounded perimeter tree silhouettes & manicured greenery berm framing the outer lot edge
            Color grassCol = isNight ? new Color(0.14f, 0.30f, 0.20f)
                : (isRain ? new Color(0.20f, 0.44f, 0.30f)
                : (isBackrooms ? new Color(0.32f, 0.34f, 0.22f) : new Color(0.32f, 0.68f, 0.28f)));
            Color leafLight = isNight ? new Color(0.16f, 0.34f, 0.26f)
                : (isRain ? new Color(0.24f, 0.52f, 0.36f)
                : (isBackrooms ? new Color(0.36f, 0.38f, 0.24f) : new Color(0.36f, 0.76f, 0.30f)));
            Color leafDark = isNight ? new Color(0.10f, 0.22f, 0.20f)
                : (isRain ? new Color(0.16f, 0.38f, 0.28f)
                : (isBackrooms ? new Color(0.24f, 0.26f, 0.18f) : new Color(0.22f, 0.56f, 0.24f)));
            Color trunkCol = isNight ? new Color(0.26f, 0.18f, 0.14f) : new Color(0.46f, 0.30f, 0.16f);

            CreateLocalBox("DistantGrassBerm", extRoot, new Vector3(0f, 0.35f, 41.0f), new Vector3(boxW - 1.2f, 0.9f, 6.0f), grassCol, 0f, 0.15f);
            for (int tr = -3; tr <= 3; tr++)
            {
                float tx = tr * 7.6f;
                float hScale = (tr % 2 == 0) ? 1.08f : 0.92f;
                Color primaryLeaf = (tr % 2 == 0) ? leafLight : leafDark;
                CreateOrganicPart($"TreeTrunk_{tr}", OrganicMeshKind.Cylinder, extRoot, new Vector3(tx, 2.0f * hScale, 40.6f), new Vector3(0.72f, 3.6f * hScale, 0.72f), trunkCol, null, 0f, 0.18f);
                CreateOrganicPart($"TreeCrownBase_{tr}", OrganicMeshKind.Sphere, extRoot, new Vector3(tx, 4.9f * hScale, 40.6f), new Vector3(4.6f * hScale, 3.6f * hScale, 4.2f * hScale), primaryLeaf, null, 0f, 0.22f);
                CreateOrganicPart($"TreeCrownLeft_{tr}", OrganicMeshKind.Sphere, extRoot, new Vector3(tx - 1.5f, 4.5f * hScale, 40.3f), new Vector3(3.1f * hScale, 2.7f * hScale, 3.0f * hScale), leafDark, null, 0f, 0.22f);
                CreateOrganicPart($"TreeCrownRight_{tr}", OrganicMeshKind.Sphere, extRoot, new Vector3(tx + 1.5f, 4.6f * hScale, 40.4f), new Vector3(3.0f * hScale, 2.6f * hScale, 2.9f * hScale), leafLight, null, 0f, 0.22f);
                CreateOrganicPart($"TreeCrownTop_{tr}", OrganicMeshKind.Sphere, extRoot, new Vector3(tx, 6.8f * hScale, 40.6f), new Vector3(3.2f * hScale, 2.6f * hScale, 3.0f * hScale), leafLight, null, 0f, 0.24f);
            }

            // 6. Biome-aware Exterior Sky Backdrop + Rounded Clouds/Moon/Stars/Sun strictly inside light-tight box!
            Color daySkyBlue = ActiveBiome != null ? ActiveBiome.exteriorSkyColor : new Color(0.44f, 0.78f, 1.00f);
            Color dayHorizonBlue = ActiveBiome != null ? ActiveBiome.exteriorHorizonColor : new Color(0.74f, 0.91f, 1.00f);
            Color cloudWhite = BiomeType == MallBiomeType.ClassicMall
                ? new Color(0.99f, 0.99f, 1.00f)
                : Color.Lerp(dayHorizonBlue, Color.white, 0.45f);
            Color sunGold = isNight
                ? new Color(0.86f, 0.92f, 1.00f)
                : (isBackrooms ? new Color(1.00f, 0.84f, 0.34f) : new Color(1.00f, 0.95f, 0.62f));
            float skyEmissive = BiomeType == MallBiomeType.ClassicMall ? 0.95f : 0.62f;

            CreateLocalBox("DaytimeSkyBackdrop", extRoot, new Vector3(0f, 17.0f, 44.0f), new Vector3(boxW - 0.6f, 34f, 0.4f), daySkyBlue, skyEmissive);
            CreateLocalBox("DaytimeHorizonBand", extRoot, new Vector3(0f, 5.5f, 43.7f), new Vector3(boxW - 0.6f, 9.5f, 0.35f), dayHorizonBlue, skyEmissive * 0.95f);

            // Smooth rounded cloud clusters
            CreateOrganicPart("DaytimeCloudL_A", OrganicMeshKind.Sphere, extRoot, new Vector3(-14.0f, 17.6f, 43.0f), new Vector3(8.5f, 3.2f, 1.4f), cloudWhite, null, skyEmissive);
            CreateOrganicPart("DaytimeCloudL_B", OrganicMeshKind.Sphere, extRoot, new Vector3(-10.2f, 17.1f, 43.0f), new Vector3(5.6f, 2.5f, 1.3f), cloudWhite, null, skyEmissive);
            CreateOrganicPart("DaytimeCloudM_A", OrganicMeshKind.Sphere, extRoot, new Vector3(1.0f, 20.6f, 43.0f), new Vector3(10.5f, 3.8f, 1.4f), cloudWhite, null, skyEmissive);
            CreateOrganicPart("DaytimeCloudM_B", OrganicMeshKind.Sphere, extRoot, new Vector3(5.6f, 19.9f, 43.0f), new Vector3(6.4f, 2.7f, 1.3f), cloudWhite, null, skyEmissive);
            CreateOrganicPart("DaytimeCloudR_A", OrganicMeshKind.Sphere, extRoot, new Vector3(16.0f, 16.2f, 43.0f), new Vector3(7.8f, 2.8f, 1.4f), cloudWhite, null, skyEmissive);
            CreateOrganicPart("DaytimeSunDisc", OrganicMeshKind.Sphere, extRoot, new Vector3(12f, 22.5f, 42.8f), new Vector3(4.4f, 4.4f, 1.0f), sunGold, null, 1.35f);

            if (isNight)
            {
                // Starry Black Friday night sky pinpricks
                for (int st = 0; st < 12; st++)
                {
                    float sx = -24f + st * 4.3f + (st % 2 == 0 ? 0.6f : -0.8f);
                    float sy = 14.5f + ((st * 5) % 13);
                    CreateOrganicPart($"NightStar_{st}", OrganicMeshKind.Sphere, extRoot, new Vector3(sx, sy, 43.1f), new Vector3(0.36f, 0.36f, 0.36f), new Color(1.00f, 0.96f, 0.80f), null, 1.65f);
                }
            }

            // 7. Light-Tight PITCH-BLACK OUTER SHELL boxing the exterior backdrop so zero bright sky bleeds outside!
            CreatePitchBlackVoidBox("DaytimeBoxVoidBack", new Vector3(0f, 18.0f, 45.2f), new Vector3(boxW + 6f, 40f, 1.4f), extRoot);
            CreatePitchBlackVoidBox("DaytimeBoxVoidLeft", new Vector3(-halfBoxW - 0.5f, 18.0f, 22.8f), new Vector3(1.6f, 40f, 46.5f), extRoot);
            CreatePitchBlackVoidBox("DaytimeBoxVoidRight", new Vector3(halfBoxW + 0.5f, 18.0f, 22.8f), new Vector3(1.6f, 40f, 46.5f), extRoot);
            CreatePitchBlackVoidBox("DaytimeBoxVoidRoof", new Vector3(0f, 35.5f, 22.8f), new Vector3(boxW + 6f, 1.6f, 46.5f), extRoot);
            // Pitch-black wing blinders flanking the glass bank sides so sideways camera angles see pure black outside
            CreatePitchBlackVoidBox("DoorWingBlinderL", new Vector3(-doorWidth * 0.5f - 8.5f, 14.0f, 0.6f), new Vector3(14.5f, 30f, 1.2f), extRoot);
            CreatePitchBlackVoidBox("DoorWingBlinderR", new Vector3(doorWidth * 0.5f + 8.5f, 14.0f, 0.6f), new Vector3(14.5f, 30f, 1.2f), extRoot);

            // Biome exterior light pool right outside the entrance glass
            float extIntensity = ActiveBiome != null ? ActiveBiome.exteriorLightIntensity : 3.1f;
            Color extLightCol = BiomeType == MallBiomeType.ClassicMall
                ? new Color(1.00f, 0.97f, 0.88f)
                : BiomeLightColor;
            CreateStorePointLight($"{doorName}_DaytimeSunlight", doorCenter + outward * 9.5f + Vector3.up * 8.5f,
                extLightCol, range: 48f, intensity: extIntensity);
        }

        private void BuildParkedCartoonCar(Transform parent, Vector3 localPos, float localYaw, Color bodyColor, int vehicleStyle = 0, bool headlightsBright = false)
        {
            var car = new GameObject(vehicleStyle == 2 ? "ParkedMallCruiser" : (vehicleStyle == 1 ? "ParkedStationWagon" : "ParkedCartoonCar")).transform;
            car.SetParent(parent, false);
            car.localPosition = localPos;
            car.localRotation = Quaternion.Euler(0f, localYaw, 0f);

            Color cabinGlass = new Color(0.36f, 0.64f, 0.84f);
            Color tireCol = new Color(0.11f, 0.12f, 0.15f);
            Color hubcapCol = new Color(0.84f, 0.87f, 0.92f);
            Color bumperCol = new Color(0.76f, 0.79f, 0.84f);
            Color grilleCol = new Color(0.22f, 0.24f, 0.28f);
            Color headlightCol = new Color(1.00f, 0.96f, 0.74f);
            Color taillightCol = new Color(0.95f, 0.18f, 0.20f);
            float headEmissive = headlightsBright ? 1.45f : 0.65f;
            float tailEmissive = headlightsBright ? 1.15f : 0.50f;

            bool isWagon = vehicleStyle == 1;
            bool isCruiser = vehicleStyle == 2;
            float bodyLen = isWagon ? 4.65f : 4.42f;
            float cabinLen = isWagon ? 3.05f : 2.34f;
            float cabinZ = isWagon ? -0.36f : -0.16f;

            // Sculpted rounded lower chassis & beveled upper cabin roof (ProceduralBevelMesh Chunky — zero Roblox blocks!)
            Material bodyMat = CreateArchitecturalMaterial(bodyColor, 0f, 0.76f, 0.20f);
            Material glassMat = CreateArchitecturalMaterial(cabinGlass, 0.16f, 0.92f, 0.12f);
            Material chromeMat = CreateArchitecturalMaterial(bumperCol, 0f, 0.74f, 0.72f);

            ProceduralBevelMesh.CreateBevelBox("CarChassis", car, new Vector3(0f, 0.66f, 0f), new Vector3(2.18f, 0.78f, bodyLen), bodyMat, BevelStyle.Chunky);
            ProceduralBevelMesh.CreateBevelBox("CarHoodCrown", car, new Vector3(0f, 0.98f, 1.32f), new Vector3(1.94f, 0.22f, 1.48f), bodyMat, BevelStyle.Head);
            ProceduralBevelMesh.CreateBevelBox("CarCabin", car, new Vector3(0f, 1.34f, cabinZ), new Vector3(1.88f, 0.68f, cabinLen), bodyMat, BevelStyle.Chunky);
            ProceduralBevelMesh.CreateBevelBox("CarWindows", car, new Vector3(0f, 1.34f, cabinZ), new Vector3(1.93f, 0.46f, cabinLen - 0.26f), glassMat, BevelStyle.Tight);
            ProceduralBevelMesh.CreateBevelBox("CarWindshieldF", car, new Vector3(0f, 1.31f, cabinZ + cabinLen * 0.46f), new Vector3(1.74f, 0.50f, 0.24f), glassMat, BevelStyle.Tight, Quaternion.Euler(-24f, 0f, 0f));
            ProceduralBevelMesh.CreateBevelBox("CarWindshieldR", car, new Vector3(0f, 1.31f, cabinZ - cabinLen * 0.46f), new Vector3(1.74f, 0.48f, 0.22f), glassMat, BevelStyle.Tight, Quaternion.Euler(isWagon ? 12f : 22f, 0f, 0f));

            // Chrome front/rear bumpers & front radiator grille
            ProceduralBevelMesh.CreateBevelBox("CarBumperF", car, new Vector3(0f, 0.42f, bodyLen * 0.5f + 0.04f), new Vector3(2.22f, 0.22f, 0.20f), chromeMat, BevelStyle.Chunky);
            ProceduralBevelMesh.CreateBevelBox("CarBumperR", car, new Vector3(0f, 0.42f, -bodyLen * 0.5f - 0.04f), new Vector3(2.22f, 0.22f, 0.20f), chromeMat, BevelStyle.Chunky);
            CreateLocalBox("CarGrille", car, new Vector3(0f, 0.68f, bodyLen * 0.5f + 0.02f), new Vector3(1.06f, 0.28f, 0.08f), grilleCol, 0f, 0.35f, 0.45f);

            if (isWagon)
            {
                // Iconic 90s faux-wood side paneling + chrome roof rack!
                Color woodPanel = new Color(0.58f, 0.34f, 0.14f);
                CreateLocalBox("WagonWoodL", car, new Vector3(-1.10f, 0.66f, -0.05f), new Vector3(0.05f, 0.40f, 3.65f), woodPanel, 0f, 0.42f);
                CreateLocalBox("WagonWoodR", car, new Vector3(1.10f, 0.66f, -0.05f), new Vector3(0.05f, 0.40f, 3.65f), woodPanel, 0f, 0.42f);
                CreateLocalBox("RoofRackL", car, new Vector3(-0.72f, 1.72f, cabinZ), new Vector3(0.08f, 0.08f, 2.30f), chromeMat.color, 0f, 0.70f, 0.72f);
                CreateLocalBox("RoofRackR", car, new Vector3(0.72f, 1.72f, cabinZ), new Vector3(0.08f, 0.08f, 2.30f), chromeMat.color, 0f, 0.70f, 0.72f);
            }
            else if (isCruiser)
            {
                // Mall Security Cruiser navy side stripe + red/blue roof lightbar!
                Color navyStripe = new Color(0.10f, 0.22f, 0.48f);
                CreateLocalBox("CruiserStripeL", car, new Vector3(-1.10f, 0.66f, 0f), new Vector3(0.05f, 0.26f, 3.80f), navyStripe, 0f, 0.50f);
                CreateLocalBox("CruiserStripeR", car, new Vector3(1.10f, 0.66f, 0f), new Vector3(0.05f, 0.26f, 3.80f), navyStripe, 0f, 0.50f);
                CreateLocalBox("CruiserLightBase", car, new Vector3(0f, 1.72f, cabinZ + 0.18f), new Vector3(1.18f, 0.10f, 0.24f), grilleCol, 0f, 0.45f, 0.55f);
                CreateLocalBox("CruiserLightRed", car, new Vector3(-0.34f, 1.80f, cabinZ + 0.18f), new Vector3(0.42f, 0.15f, 0.22f), new Color(1.00f, 0.14f, 0.18f), 1.45f);
                CreateLocalBox("CruiserLightBlue", car, new Vector3(0.34f, 1.80f, cabinZ + 0.18f), new Vector3(0.42f, 0.15f, 0.22f), new Color(0.16f, 0.54f, 1.00f), 1.45f);
            }

            // Headlights & taillights
            CreateLocalBox("HeadlightL", car, new Vector3(-0.74f, 0.72f, bodyLen * 0.5f + 0.02f), new Vector3(0.44f, 0.22f, 0.09f), headlightCol, headEmissive);
            CreateLocalBox("HeadlightR", car, new Vector3(0.74f, 0.72f, bodyLen * 0.5f + 0.02f), new Vector3(0.44f, 0.22f, 0.09f), headlightCol, headEmissive);
            CreateLocalBox("TaillightL", car, new Vector3(-0.74f, 0.72f, -bodyLen * 0.5f - 0.02f), new Vector3(0.44f, 0.22f, 0.09f), taillightCol, tailEmissive);
            CreateLocalBox("TaillightR", car, new Vector3(0.74f, 0.72f, -bodyLen * 0.5f - 0.02f), new Vector3(0.44f, 0.22f, 0.09f), taillightCol, tailEmissive);

            // 4 smooth cylindrical rubber tires + gleaming alloy hubcaps (ZERO square wheels!)
            Quaternion wheelRot = Quaternion.Euler(0f, 0f, 90f);
            Vector3[] wheelPos =
            {
                new Vector3(-1.05f, 0.36f, 1.34f),
                new Vector3(1.05f, 0.36f, 1.34f),
                new Vector3(-1.05f, 0.36f, -1.34f),
                new Vector3(1.05f, 0.36f, -1.34f)
            };
            for (int w = 0; w < wheelPos.Length; w++)
            {
                CreateOrganicPart($"Tire_{w}", OrganicMeshKind.Cylinder, car, wheelPos[w], new Vector3(0.72f, 0.30f, 0.72f), tireCol, wheelRot, 0f, 0.24f);
                CreateOrganicPart($"Hubcap_{w}", OrganicMeshKind.Cylinder, car, wheelPos[w], new Vector3(0.42f, 0.34f, 0.42f), hubcapCol, wheelRot, 0f, 0.78f, 0.72f);
            }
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

        private Material CreateGlassMaterial(Color tint, float reflectStreak = 0.85f)
        {
            Shader glassShader = _toonShader ?? Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(glassShader);
            mat.color = tint;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_GlassReflectStreak")) mat.SetFloat("_GlassReflectStreak", reflectStreak);
            if (mat.HasProperty("_BevelSheen")) mat.SetFloat("_BevelSheen", 0.35f);
            if (mat.HasProperty("_RimDarken")) mat.SetFloat("_RimDarken", 0.0f);
            if (mat.HasProperty("_CavityAO")) mat.SetFloat("_CavityAO", 0.05f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // URP Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Mode")) mat.SetFloat("_Mode", 3f);       // Built-in Standard Transparent
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHABLEND_ON");
            mat.renderQueue = 3000;
            return mat;
        }

        private Material CreateArchitecturalMaterial(Color color, float emissiveStrength = 0f, float smoothness = 0.25f, float metallic = 0f)
        {
            bool useToonMetal = metallic >= 0.45f && _toonShader != null && emissiveStrength < 0.85f;
            Shader shader = useToonMetal ? _toonShader : _litShader;
            var mat = new Material(shader);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (useToonMetal)
            {
                if (mat.HasProperty("_MetallicSheen")) mat.SetFloat("_MetallicSheen", Mathf.Clamp01(metallic));
                if (mat.HasProperty("_BevelSheen")) mat.SetFloat("_BevelSheen", Mathf.Lerp(0.22f, 0.48f, smoothness));
                if (mat.HasProperty("_RimDarken")) mat.SetFloat("_RimDarken", 0.14f);
                if (mat.HasProperty("_CavityAO")) mat.SetFloat("_CavityAO", 0.16f);
            }
            if (emissiveStrength > 0f)
            {
                if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissiveStrength);
                if (mat.HasProperty("_EmissionColor"))
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", color * (1.30f * emissiveStrength));
                }
            }
            return mat;
        }

        private GameObject CreateOrganicPart(
            string name,
            OrganicMeshKind kind,
            Transform parent,
            Vector3 pos,
            Vector3 scale,
            Color color,
            Quaternion? rot = null,
            float emissiveStrength = 0f,
            float smoothness = 0.35f,
            float metallic = 0f,
            bool worldSpace = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : _mallRoot.transform, false);
            if (worldSpace)
            {
                go.transform.position = pos;
                go.transform.rotation = rot.HasValue ? rot.Value : Quaternion.identity;
            }
            else
            {
                go.transform.localPosition = pos;
                go.transform.localRotation = rot.HasValue ? rot.Value : Quaternion.identity;
            }
            go.transform.localScale = scale;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralOrganicMesh.GetMesh(kind);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = CreateArchitecturalMaterial(color, emissiveStrength, smoothness, metallic);
            mr.shadowCastingMode = emissiveStrength < 1.1f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        /// <summary>
        /// Builds a lush smooth organic curved-frond architectural mall palm using revolved Cylinder trunk segments
        /// and gracefully arching multi-segment Capsule/Sphere fronds (ZERO sharp angular box fronds!).
        /// </summary>
        private void BuildSmoothCurvedPalm(
            string prefix,
            Transform parent,
            Vector3 basePos,
            float trunkHeight,
            int frondCount,
            List<MeshRenderer> collectRenderers = null,
            bool worldSpace = false)
        {
            var palmRoot = new GameObject($"{prefix}_OrganicPalm").transform;
            palmRoot.SetParent(parent != null ? parent : _mallRoot.transform, false);
            if (worldSpace) palmRoot.position = basePos;
            else palmRoot.localPosition = basePos;

            Color trunkA = new Color(0.46f, 0.32f, 0.18f);
            Color trunkB = new Color(0.54f, 0.38f, 0.22f);
            Color frondDark = new Color(0.16f, 0.54f, 0.24f);
            Color frondBright = new Color(0.26f, 0.68f, 0.32f);

            void Collect(GameObject go)
            {
                if (collectRenderers == null || go == null) return;
                var mr = go.GetComponent<MeshRenderer>();
                if (mr != null) collectRenderers.Add(mr);
            }

            // 3 gently curving smooth cylindrical trunk segments with ring collars
            float segH = trunkHeight / 3.0f;
            Vector3 cur = Vector3.zero;
            float[] leanDeg = { -4f, -8f, -12f };
            float[] diam = { 0.42f, 0.36f, 0.30f };
            for (int s = 0; s < 3; s++)
            {
                Quaternion q = Quaternion.Euler(0f, 0f, leanDeg[s]);
                Vector3 upStep = q * Vector3.up * segH;
                Vector3 mid = cur + upStep * 0.5f;
                Collect(CreateOrganicPart($"{prefix}_Trunk_{s}", OrganicMeshKind.Cylinder, palmRoot, mid, new Vector3(diam[s], segH * 1.08f, diam[s]), (s % 2 == 0) ? trunkA : trunkB, q, smoothness: 0.24f));
                Collect(CreateOrganicPart($"{prefix}_Ring_{s}", OrganicMeshKind.Cylinder, palmRoot, cur + upStep * 0.85f, new Vector3(diam[s] * 1.14f, 0.10f, diam[s] * 1.14f), trunkB, q, smoothness: 0.28f));
                cur += upStep;
            }

            // Rounded organic crown heart
            Collect(CreateOrganicPart($"{prefix}_CrownHeart", OrganicMeshKind.Sphere, palmRoot, cur + Vector3.up * 0.10f, new Vector3(0.52f, 0.42f, 0.52f), frondDark, smoothness: 0.26f));

            // Gracefully arching 3-segment smooth curved palm fronds (Capsule + flattened Sphere tip leaflets!)
            int count = Mathf.Max(6, frondCount);
            float scaleF = Mathf.Clamp(trunkHeight / 3.2f, 0.68f, 1.15f);
            for (int f = 0; f < count; f++)
            {
                bool upper = (f % 3 == 0);
                float yaw = (f / (float)count) * 360f + (upper ? 18f : 0f);
                Quaternion yawRot = Quaternion.Euler(0f, yaw, 0f);
                Color leafCol = upper ? frondBright : frondDark;
                float rLen = (upper ? 0.85f : 1.05f) * scaleF;

                // Segment 1: rising arch from crown
                Vector3 p1 = cur + yawRot * new Vector3(0f, upper ? 0.34f : 0.16f, rLen * 0.48f);
                Quaternion q1 = yawRot * Quaternion.Euler(upper ? 58f : 72f, 0f, 0f);
                Collect(CreateOrganicPart($"{prefix}_FrondA_{f}", OrganicMeshKind.Capsule, palmRoot, p1, new Vector3(0.46f * scaleF, rLen * 0.92f, 0.16f * scaleF), leafCol, q1, smoothness: 0.28f));

                // Segment 2: curving horizontal-outward mid frond
                Vector3 p2 = cur + yawRot * new Vector3(0f, upper ? 0.46f : 0.14f, rLen * 1.24f);
                Quaternion q2 = yawRot * Quaternion.Euler(upper ? 96f : 112f, 0f, 0f);
                Collect(CreateOrganicPart($"{prefix}_FrondB_{f}", OrganicMeshKind.Capsule, palmRoot, p2, new Vector3(0.56f * scaleF, rLen * 0.96f, 0.15f * scaleF), frondBright, q2, smoothness: 0.28f));

                // Segment 3: gently drooping rounded leaf tip
                Vector3 p3 = cur + yawRot * new Vector3(0f, upper ? 0.18f : -0.26f, rLen * 1.88f);
                Quaternion q3 = yawRot * Quaternion.Euler(upper ? 130f : 142f, 0f, 0f);
                Collect(CreateOrganicPart($"{prefix}_FrondTip_{f}", OrganicMeshKind.Sphere, palmRoot, p3, new Vector3(0.44f * scaleF, 0.72f * scaleF, 0.14f * scaleF), leafCol, q3, smoothness: 0.28f));
            }
        }

        private GameObject CreateLocalBox(string name, Transform parent, Vector3 localPos, Vector3 localScale, Color color, float emissiveStrength = 0f, float smoothness = 0.25f, float metallic = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ProceduralBevelMesh.GetMesh(BevelStyle.Tight);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = CreateArchitecturalMaterial(color, emissiveStrength, smoothness, metallic);
            mr.shadowCastingMode = emissiveStrength < 1.1f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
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

        private void AddFrameWalkableRect(StoreFrame frame, float u0, float u1, float v0, float v1)
        {
            frame.ToWorldRect(u0, u1, v0, v1, out float wxMin, out float wxMax, out float wzMin, out float wzMax);
            if (wxMax - wxMin > 0.25f && wzMax - wzMin > 0.25f)
            {
                WalkableRectZones.Add(new Rect(wxMin, wzMin, wxMax - wxMin, wzMax - wzMin));
            }
        }

        private void AddFrameVoidBackCap(StoreFrame frame, float u0, float u1, float vBack, float height)
        {
            frame.ToWorldRect(u0, u1, vBack - 0.35f, vBack + 0.35f, out float wxMin, out float wxMax, out float wzMin, out float wzMax);
            CreatePitchBlackVoidBox("StoreVoidBackCap",
                new Vector3((wxMin + wxMax) * 0.5f, height * 0.5f, (wzMin + wzMax) * 0.5f),
                new Vector3(Mathf.Max(0.7f, wxMax - wxMin), height, Mathf.Max(0.7f, wzMax - wzMin)));
        }

        private void AddFrameVoidSideCaps(StoreFrame frame, float halfUOut, float v0, float v1, float height)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float uCenter = side * halfUOut;
                frame.ToWorldRect(uCenter - 0.35f, uCenter + 0.35f, v0, v1, out float wxMin, out float wxMax, out float wzMin, out float wzMax);
                CreatePitchBlackVoidBox("StoreVoidSideCap",
                    new Vector3((wxMin + wxMax) * 0.5f, height * 0.5f, (wzMin + wzMax) * 0.5f),
                    new Vector3(Mathf.Max(0.7f, wxMax - wxMin), height, Mathf.Max(0.7f, wzMax - wzMin)));
            }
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
                // Thick 0.55f dark-granite baseboard + warm stone wainscoting dado & beveled chair-rail molding (Spec 024)
                var baseGo = CreateBox("DarkGraniteBaseboard",
                    new Vector3(cx, 0.275f, cz),
                    new Vector3(sx + 0.10f, 0.55f, sz + 0.10f),
                    DarkGraniteBaseboard, smoothness: 0.72f, metallic: 0.06f);
                var bMr = baseGo.GetComponent<MeshRenderer>();
                if (bMr != null) piece.Renderers.Add(bMr);

                if (sy >= 2.4f)
                {
                    Color wainscot = Color.Lerp(color, new Color(0.84f, 0.80f, 0.73f), 0.55f);
                    var dadoGo = CreateBox("WarmStoneWainscoting",
                        new Vector3(cx, 1.12f, cz),
                        new Vector3(sx + 0.06f, 1.14f, sz + 0.06f),
                        wainscot, smoothness: 0.36f, metallic: 0f);
                    var dMr = dadoGo.GetComponent<MeshRenderer>();
                    if (dMr != null) piece.Renderers.Add(dMr);

                    var railGo = CreateBox("WainscotChairRail",
                        new Vector3(cx, 1.74f, cz),
                        new Vector3(sx + 0.14f, 0.12f, sz + 0.14f),
                        new Color(0.90f, 0.88f, 0.84f), smoothness: 0.58f, metallic: 0.04f);
                    var rMr = railGo.GetComponent<MeshRenderer>();
                    if (rMr != null) piece.Renderers.Add(rMr);
                }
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

                case StoreArchetype.ShoeStore:
                {
                    // Cushioned athletic try-on bench + illuminated mini sneaker plinth!
                    CreateFrameLocalBox("ShoeIslandBench", frame, uCenter, 0.34f, vCenter, islandW, 0.68f, islandD * 0.72f, new Color(0.16f, 0.18f, 0.24f));
                    CreateFrameLocalBox("ShoeIslandCushion", frame, uCenter, 0.72f, vCenter, islandW - 0.16f, 0.14f, islandD * 0.64f, new Color(1.00f, 0.34f, 0.14f));
                    CreateFrameLocalBox("ShoeIslandSneakerL", frame, uCenter - 0.55f, 0.90f, vCenter, 0.42f, 0.18f, 0.20f, new Color(0.18f, 0.88f, 1.00f), 0.30f);
                    CreateFrameLocalBox("ShoeIslandSneakerR", frame, uCenter + 0.55f, 0.90f, vCenter, 0.42f, 0.18f, 0.20f, new Color(1.00f, 0.84f, 0.16f), 0.30f);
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
            float t = 0.85f, h = 9.8f;
            float halfU = frame.SpanU * 0.5f;
            float depthV = frame.SpanV;
            Rect boundsXZ = new Rect(slot.MinX, slot.MinZ, slot.MaxX - slot.MinX, slot.MaxZ - slot.MinZ);
            InteriorZones.Add(boundsXZ);
            AddFrameWalkableRect(frame, -halfU + t, halfU - t, -0.6f, depthV - t);
            AddFrameVoidBackCap(frame, -halfU - 0.5f, halfU + 0.5f, depthV + 0.45f, h + 3f);
            AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, depthV + 0.5f, h + 3f);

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
            CreateStorePointLight($"BathroomLight_{bathIndex}", frame.ToWorld(0f, 7.2f, depthV * 0.5f), BrightWhiteLightColor, range: 26f, intensity: 2.25f);

            // Branching restroom entrance (5.8u wide for spacious Mega-Scale feel!)
            float doorW = Mathf.Min(5.8f, frame.SpanU - 4.0f);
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
            float t = 0.85f, h = 9.8f;
            float halfU = frame.SpanU * 0.5f;
            float nookD = Mathf.Min(8.2f, frame.SpanV);
            frame.ToWorldRect(-halfU, halfU, 0f, nookD, out float wx0, out float wx1, out float wz0, out float wz1);
            Rect boundsXZ = new Rect(wx0, wz0, wx1 - wx0, wz1 - wz0);
            InteriorZones.Add(boundsXZ);
            AddFrameWalkableRect(frame, -halfU + t, halfU - t, -0.6f, nookD - t);
            AddFrameVoidBackCap(frame, -halfU - 0.5f, halfU + 0.5f, nookD + 0.45f, h + 3f);
            AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, nookD + 0.5f, h + 3f);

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
                        StoreName = rng.Next(0, 2) == 0 ? "GAME STOPPER" : "PIXEL PALACE",
                        ThemeColor = new Color(0.14f, 0.94f, 1.00f),       // Electric cyan
                        AwningColor = new Color(0.68f, 0.18f, 0.96f),      // Electric purple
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
                        StoreName = rng.Next(0, 2) == 0 ? "TOY KINGDOM" : "TOY PLANET",
                        ThemeColor = new Color(1.00f, 0.82f, 0.12f),       // Sunny yellow
                        AwningColor = new Color(0.96f, 0.24f, 0.22f),      // Primary toy red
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
                        StoreName = rng.Next(0, 2) == 0 ? "URBAN THREADS" : "MALL COUTURE",
                        ThemeColor = new Color(0.96f, 0.44f, 0.56f),       // Boutique coral-rose
                        AwningColor = new Color(0.26f, 0.32f, 0.46f),      // Denim slate
                        FloorColor = new Color(0.84f, 0.74f, 0.60f),       // Warm boutique wood-cream
                        GroutColor = new Color(0.52f, 0.43f, 0.33f),
                        WallColor = new Color(0.92f, 0.88f, 0.82f),
                        PointLightColor = WarmWhiteLightColor,
                        FloorSmoothness = 0.78f,
                        TileScale = 0.72f,
                        LightIntensity = 2.05f,
                        LightStyle = StoreLightStyle.WarmWhite
                    };

                case StoreArchetype.ShoeStore:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "SNEAKER VAULT" : "SOLE STATION",
                        ThemeColor = new Color(1.00f, 0.34f, 0.14f),       // Athletic crimson-orange
                        AwningColor = new Color(0.14f, 0.16f, 0.22f),      // Referee charcoal
                        FloorColor = new Color(0.88f, 0.89f, 0.92f),       // Crisp athletic light concrete
                        GroutColor = new Color(0.32f, 0.34f, 0.40f),
                        WallColor = new Color(0.94f, 0.95f, 0.97f),
                        PointLightColor = BrightWhiteLightColor,
                        FloorSmoothness = 0.82f,
                        TileScale = 0.62f,
                        LightIntensity = 2.25f,
                        LightStyle = StoreLightStyle.BrightWhite
                    };

                case StoreArchetype.Bookstore:
                    return new StorePersonalityProfile
                    {
                        StoreName = rng.Next(0, 2) == 0 ? "PAGES & CHAPTERS" : "BOOK NOOK",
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
                        StoreName = rng.Next(0, 2) == 0 ? "VINYL VAULT" : "SHRED & SOUND",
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
                        StoreName = rng.Next(0, 2) == 0 ? "PRO ATHLETICS" : "CAMP & FIELD",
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
                        StoreName = !string.IsNullOrEmpty(gatedNameOverride) ? gatedNameOverride : "IRON SIGHTS ARMORY",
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
            float t = 0.85f, h = 9.8f;
            float halfU = frame.SpanU * 0.5f;
            float baseD = frame.SpanV;
            Color wallCol = profile.WallColor;
            Color chrome = new Color(0.76f, 0.80f, 0.86f);
            bool alongZ = (slot.DoorSide == 0 || slot.DoorSide == 1);

            // Compute total store footprint depth & world AABB (including L-wing or DeepAisle extension!)
            float totalD = baseD;
            if (shape == StoreShapeType.LShape)
                totalD = baseD + (slot.AllowDeepExtension ? 4.8f : 1.8f);
            else if (shape == StoreShapeType.DeepAisle)
                totalD = baseD + (slot.AllowDeepExtension ? 5.2f : 2.0f);

            frame.ToWorldRect(-halfU, halfU, 0f, totalD, out float boundMinX, out float boundMaxX, out float boundMinZ, out float boundMaxZ);
            Rect storeBoundsXZ = new Rect(boundMinX, boundMinZ, boundMaxX - boundMinX, boundMaxZ - boundMinZ);
            InteriorZones.Add(storeBoundsXZ);

            Vector3 lightPos = frame.ToWorld(0f, 7.6f, totalD * 0.48f);
            CreateStorePointLight($"{storeName}_StoreLight", lightPos, profile.PointLightColor, range: 30f, intensity: profile.LightIntensity);

            Vector3 doorPos = frame.ToWorld(0f, 0f, 0f);
            Vector3 chestPos = frame.ToWorld(0f, 0f, baseD - 3.2f);
            List<Vector3> bonusChests = isGated ? new List<Vector3>(2) : null;
            float latBonus = Mathf.Clamp(halfU - 2.8f, 2.0f, 4.0f);

            if (shape == StoreShapeType.LShape)
            {
                // 1. L-SHAPED CORNER / BACKROOM STORE: main sales floor + deeper L-shaped stockroom alcove!
                float mainD = Mathf.Max(11.6f, baseD * 0.65f);
                float lSign = rng.Next(0, 2) == 0 ? 1f : -1f;
                float uCut = -lSign * (halfU * 0.08f);
                float lMinU = Mathf.Min(uCut, lSign * halfU);
                float lMaxU = Mathf.Max(uCut, lSign * halfU);
                float shortMinU = lSign > 0f ? -halfU : uCut;
                float shortMaxU = lSign > 0f ? uCut : halfU;
                float doorW = 7.5f;

                // Exact walkable sub-rects (main sales floor + L-wing — excludes empty exterior L-notch!)
                AddFrameWalkableRect(frame, -halfU + t, halfU - t, -0.6f, mainD - t);
                AddFrameWalkableRect(frame, lMinU + t, lMaxU - t, mainD - t - 0.6f, totalD - t);
                // Pitch-black exterior back-caps behind L-wing & short back wall
                AddFrameVoidBackCap(frame, lMinU - 0.5f, lMaxU + 0.5f, totalD + 0.45f, h + 3f);
                AddFrameVoidBackCap(frame, shortMinU - 0.5f, shortMaxU + 0.5f, mainD + 0.45f, h + 3f);
                AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, totalD + 0.5f, h + 3f);

                // Floors: main sales floor + L-backroom extension floor
                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, 0.25f, mainD - 0.2f, profile, archetype);
                BuildFrameFloor($"StoreFloorLWing_{storeNum}", frame, lMinU + 0.25f, lMaxU - 0.25f, mainD - 0.5f, totalD - 0.25f, profile, archetype);

                // Front wall + doorway + storefront facade/sign (non-gated stores get wide player-breakable glass display windows!)
                if (isGated)
                {
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                }
                else
                {
                    BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, h, wallCol, archetype, profile, isLeftBay: true, displayV: t + 1.15f);
                    BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, h, wallCol, archetype, profile, isLeftBay: false, displayV: t + 1.15f);
                }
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
                float recessD = 3.2f;
                float vestHalfU = Mathf.Clamp(halfU * 0.48f, 3.8f, 4.6f);
                float doorW = Mathf.Min(7.4f, vestHalfU * 2f - 0.55f);

                // Exact walkable sub-rects (recessed entry vestibule + display bays + main interior sales floor!)
                AddFrameWalkableRect(frame, -vestHalfU, vestHalfU, -0.6f, recessD + t + 0.4f);
                if (!isGated)
                {
                    AddFrameWalkableRect(frame, -halfU + t, -vestHalfU + 0.2f, -0.6f, recessD + t + 0.6f);
                    AddFrameWalkableRect(frame, vestHalfU - 0.2f, halfU - t, -0.6f, recessD + t + 0.6f);
                }
                AddFrameWalkableRect(frame, -halfU + t, halfU - t, recessD + t - 0.4f, baseD - t);
                AddFrameVoidBackCap(frame, -halfU - 0.5f, halfU + 0.5f, baseD + 0.45f, h + 3f);
                AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, baseD + 0.5f, h + 3f);

                // Main interior floor + front display bay floors + vestibule entry mat
                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, recessD + 0.2f, baseD - 0.25f, profile, archetype);
                BuildFrameFloor($"StoreFloorBayL_{storeNum}", frame, -halfU + 0.25f, -vestHalfU - 0.1f, 0.25f, recessD + 0.3f, profile, archetype);
                BuildFrameFloor($"StoreFloorBayR_{storeNum}", frame, vestHalfU + 0.1f, halfU - 0.25f, 0.25f, recessD + 0.3f, profile, archetype);
                CreateFrameLocalBox("VestibuleWelcomeMat", frame, 0f, 0.04f, recessD * 0.5f, vestHalfU * 1.75f, 0.04f, recessD - 0.35f, profile.AwningColor, smoothness: 0.30f);

                // Stepped front window-bay showcase walls: player-breakable glass display bays on non-gated stores!
                for (int side = -1; side <= 1; side += 2)
                {
                    float bayU0 = side < 0 ? -halfU : vestHalfU;
                    float bayU1 = side < 0 ? -vestHalfU : halfU;
                    float bayMidU = (bayU0 + bayU1) * 0.5f;
                    float baySpan = bayU1 - bayU0;
                    if (!isGated)
                    {
                        BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, bayU0, bayU1, 0f, t, h, wallCol, archetype, profile, isLeftBay: side < 0, displayV: recessD * 0.56f);
                    }
                    else
                    {
                        AddFrameWallBox(frame, storeId, storeBoundsXZ, bayU0, bayU1, 0f, t, 0f, 1.15f, wallCol, isFacadeOrSign: true, isSmallStore: true);
                        AddFrameWallBox(frame, storeId, storeBoundsXZ, bayU0, bayU1, 0f, t, 5.2f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                        var glassGo = CreateFrameLocalBox("ShowcaseGlass", frame, bayMidU, 3.15f, t * 0.5f, baySpan - 0.2f, 4.0f, 0.12f, new Color(0.72f, 0.90f, 1.0f, 0.30f));
                        glassGo.GetComponent<MeshRenderer>().sharedMaterial = _sharedStorefrontGlassMat ?? CreateGlassMaterial(new Color(0.72f, 0.90f, 1.00f, 0.30f));
                        RegisterStoreVisualOccluder(storeId, storeBoundsXZ, glassGo, isFacadeOrSign: true, isSmallStore: true);
                        var mulGo = CreateFrameLocalBox("ShowcaseMullion", frame, bayMidU, 3.15f, t * 0.5f, 0.14f, 4.05f, 0.22f, chrome, 0f, 0.78f, 0.85f);
                        RegisterStoreVisualOccluder(storeId, storeBoundsXZ, mulGo, isFacadeOrSign: true, isSmallStore: true);
                        CreateFrameLocalBox("WindowDisplayPedestal", frame, bayMidU, 0.52f, recessD * 0.52f, Mathf.Min(2.2f, baySpan - 1.2f), 1.04f, 1.25f, theme, 0.35f);
                    }
                    // Stepped vestibule return walls (keep back open into main store so shattering the display glass creates a real shortcut!)
                    float retU0 = side < 0 ? (-vestHalfU - t * 0.65f) : vestHalfU;
                    float retU1 = side < 0 ? -vestHalfU : (vestHalfU + t * 0.65f);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, retU0, retU1, 0f, recessD + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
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
                // 3. WIDE OPEN-FRONT FLAGSHIP: wide portal flanked by player-breakable glass showcase windows!
                float doorW = isGated
                    ? Mathf.Min(8.2f, frame.SpanU - 3.6f)
                    : Mathf.Clamp(frame.SpanU * 0.48f, 7.6f, 11.2f);

                AddFrameWalkableRect(frame, -halfU + t, halfU - t, -0.6f, baseD - t);
                AddFrameVoidBackCap(frame, -halfU - 0.5f, halfU + 0.5f, baseD + 0.45f, h + 3f);
                AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, baseD + 0.5f, h + 3f);

                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, 0.25f, baseD - 0.25f, profile, archetype);

                // Flanking glass storefront windows (or solid piers if gated) + side walls + back wall
                if (isGated)
                {
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                }
                else
                {
                    BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, h, wallCol, archetype, profile, isLeftBay: true, displayV: t + 1.15f);
                    BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, h, wallCol, archetype, profile, isLeftBay: false, displayV: t + 1.15f);
                }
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
                // 4. DEEP SPLIT-AISLE SHOP: spacious glass storefront opening into a deeper 2-aisle layout + back checkout counter!
                float doorW = 7.2f;
                AddFrameWalkableRect(frame, -halfU + t, halfU - t, -0.6f, totalD - t);
                AddFrameVoidBackCap(frame, -halfU - 0.5f, halfU + 0.5f, totalD + 0.45f, h + 3f);
                AddFrameVoidSideCaps(frame, halfU + 0.45f, 0f, totalD + 0.5f, h + 3f);

                BuildFrameFloor($"StoreFloorMain_{storeNum}", frame, -halfU + 0.25f, halfU - 0.25f, 0.25f, totalD - 0.25f, profile, archetype);

                if (isGated)
                {
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                    AddFrameWallBox(frame, storeId, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                }
                else
                {
                    BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, -halfU, -doorW * 0.5f, 0f, t, h, wallCol, archetype, profile, isLeftBay: true, displayV: t + 1.15f);
                    BuildStorefrontGlassWindowBay(frame, storeId, storeName, storeBoundsXZ, doorW * 0.5f, halfU, 0f, t, h, wallCol, archetype, profile, isLeftBay: false, displayV: t + 1.15f);
                }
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
            bool useWoodPlanks = archetype == StoreArchetype.Bookstore
                || archetype == StoreArchetype.Clothing
                || archetype == StoreArchetype.RecordShop;
            int surfaceMode = useWoodPlanks ? 2 : 0;
            Color floorCol = profile.FloorColor;
            Color? secondaryCol = null;
            if (useWoodPlanks)
            {
                if (archetype == StoreArchetype.Bookstore)
                {
                    floorCol = new Color(0.58f, 0.37f, 0.20f);
                    secondaryCol = new Color(0.36f, 0.21f, 0.11f);
                }
                else if (archetype == StoreArchetype.RecordShop)
                {
                    floorCol = new Color(0.52f, 0.34f, 0.22f);
                    secondaryCol = new Color(0.28f, 0.17f, 0.11f);
                }
                else // Clothing boutique warm honey-oak wood planks
                {
                    floorCol = new Color(0.74f, 0.56f, 0.36f);
                    secondaryCol = new Color(0.50f, 0.34f, 0.19f);
                }
            }

            CreateFloorBox(floorName,
                new Vector3((wx0 + wx1) * 0.5f, 0.03f, (wz0 + wz1) * 0.5f),
                new Vector3(Mathf.Max(0.5f, wx1 - wx0), 0.04f, Mathf.Max(0.5f, wz1 - wz0)),
                floorCol, profile.PointLightColor,
                smoothness: useWoodPlanks ? 0.58f : profile.FloorSmoothness,
                tileScale: useWoodPlanks ? 0.72f : profile.TileScale,
                ceilingStripIntensity: archetype == StoreArchetype.Arcade ? 0.35f : (useWoodPlanks ? 0.42f : 0.72f),
                groutColor: useWoodPlanks ? new Color(0.22f, 0.13f, 0.07f) : profile.GroutColor,
                surfaceMode: surfaceMode,
                secondaryColor: secondaryCol,
                skylightPoolStrength: useWoodPlanks ? 0.12f : 0.20f);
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
            Color brassAccent = new Color(0.90f, 0.74f, 0.32f);

            // Slim vertical chrome doorframe mullions flanking the store entrance (registered in StoreOccluders!)
            var jambL = CreateFrameLocalBox("StoreDoorMullionL", frame, -doorW * 0.5f, h * 0.5f, doorV + t * 0.5f, 0.18f, h, t * 0.94f, chrome, 0f, 0.80f, 0.86f);
            var jambR = CreateFrameLocalBox("StoreDoorMullionR", frame, doorW * 0.5f, h * 0.5f, doorV + t * 0.5f, 0.18f, h, t * 0.94f, chrome, 0f, 0.80f, 0.86f);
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
                // Multi-layered chunky dimensional mall storefront facade (Spec 024 / Spec 027):
                // Recessed lit soffit, multi-tiered cornice frame, illuminated sign, ribbed awning, molded pilasters & potted doorway ferns!
                Color fasciaDark = Color.Lerp(profile.AwningColor, new Color(0.14f, 0.16f, 0.22f), 0.55f);
                Color awningStripe = Color.Lerp(profile.AwningColor, Color.white, 0.36f);
                Color soffitGlow = new Color(1.00f, 0.94f, 0.80f);

                var soffitGo = CreateFrameLocalBox("StoreRecessedSoffit", frame, uMid, h - 0.08f, facadeV - 0.42f, span + 0.18f, 0.24f, 1.04f, fasciaDark);
                var soffitLightGo = CreateFrameLocalBox("StoreSoffitLightStrip", frame, uMid, h - 0.21f, facadeV - 0.44f, span - 0.65f, 0.08f, 0.30f, soffitGlow, emissiveStrength: 1.25f);
                var corniceGo = CreateFrameLocalBox("StoreFasciaCornice", frame, uMid, h + 1.16f, facadeV - 0.32f, span + 0.28f, 0.28f, 0.70f, chrome, 0f, 0.80f, 0.72f);
                var corniceBrassGo = CreateFrameLocalBox("StoreFasciaBrassTrim", frame, uMid, h + 1.00f, facadeV - 0.44f, span + 0.12f, 0.10f, 0.22f, brassAccent, 0.12f, 0.84f, 0.86f);
                var signBackGo = CreateFrameLocalBox("StoreSignBacking", frame, uMid, h + 0.56f, facadeV - 0.22f, span - 0.32f, 1.10f, 0.44f, fasciaDark);
                var signGo = CreateFrameLocalBox("StoreNeonSign", frame, uMid, h + 0.58f, facadeV - 0.42f, span - 0.90f, 0.80f, 0.22f, profile.ThemeColor, emissiveStrength: 1.05f);

                // Ribbed dimensional awning canopy + scalloped front valance
                var awningGo = CreateFrameLocalBox("StoreAwningCanopy", frame, uMid, h - 0.34f, facadeV - 0.62f, span - 0.20f, 0.36f, 1.08f, profile.AwningColor, emissiveStrength: 0.22f);
                var valanceGo = CreateFrameLocalBox("StoreAwningValance", frame, uMid, h - 0.54f, facadeV - 1.12f, span - 0.18f, 0.20f, 0.16f, awningStripe, emissiveStrength: 0.15f);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, soffitGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, soffitLightGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, corniceGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, corniceBrassGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, signBackGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, signGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, awningGo, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, valanceGo, isFacadeOrSign: true, isSmallStore: true);

                // Raised dimensional awning ribs spaced cleanly across the canopy
                int ribCount = Mathf.Clamp(Mathf.FloorToInt(span / 2.2f), 3, 7);
                for (int r = 0; r < ribCount; r++)
                {
                    float frac = (r + 0.5f) / ribCount;
                    float ru = Mathf.Lerp(uMin + 0.65f, uMax - 0.65f, frac);
                    var ribGo = CreateFrameLocalBox($"StoreAwningRib_{r}", frame, ru, h - 0.24f, facadeV - 0.64f, 0.34f, 0.26f, 1.14f, (r % 2 == 0) ? awningStripe : fasciaDark);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, ribGo, isFacadeOrSign: true, isSmallStore: true);
                }

                // Thick molded store pilasters (dark-granite plinth + fluted chunky shaft + brushed-brass capital!)
                float[] pilasterUs = { uMin + 0.26f, uMax - 0.26f };
                for (int p = 0; p < 2; p++)
                {
                    float pu = pilasterUs[p];
                    var plinth = CreateFrameLocalBox($"StorePilasterPlinth_{p}", frame, pu, 0.35f, facadeV - 0.18f, 0.62f, 0.70f, 0.52f, DarkGraniteBaseboard, 0f, 0.70f);
                    var shaft = CreateFrameLocalBox($"StorePilasterShaft_{p}", frame, pu, h * 0.5f + 0.25f, facadeV - 0.15f, 0.50f, h - 0.70f, 0.44f, profile.AwningColor, 0f, 0.55f);
                    var cap = CreateFrameLocalBox($"StorePilasterCap_{p}", frame, pu, h - 0.14f, facadeV - 0.20f, 0.66f, 0.32f, 0.56f, brassAccent, 0f, 0.82f, 0.84f);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, plinth, isFacadeOrSign: true, isSmallStore: true);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, shaft, isFacadeOrSign: true, isSmallStore: true);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, cap, isFacadeOrSign: true, isSmallStore: true);
                }

                // Decorative Potted Doorway Ferns tucked neatly outside the storefront jambs (Spec 027!)
                Color urnStone = new Color(0.84f, 0.81f, 0.76f);
                Color fernDark = new Color(0.15f, 0.52f, 0.24f);
                Color fernBright = new Color(0.26f, 0.68f, 0.32f);
                float fernOffsetU = Mathf.Min(doorW * 0.5f + 0.55f, span * 0.5f - 0.65f);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 fPos = frame.ToWorld(side * fernOffsetU, 0f, facadeV - 0.48f);
                    var urn = CreateOrganicPart($"DoorwayFernUrn_{storeId}_{side}", OrganicMeshKind.Cylinder, _mallRoot.transform, fPos + new Vector3(0f, 0.34f, 0f), new Vector3(0.68f, 0.68f, 0.68f), urnStone, smoothness: 0.52f, worldSpace: true);
                    var urnRim = CreateOrganicPart($"DoorwayFernRim_{storeId}_{side}", OrganicMeshKind.Cylinder, _mallRoot.transform, fPos + new Vector3(0f, 0.67f, 0f), new Vector3(0.76f, 0.08f, 0.76f), brassAccent, smoothness: 0.82f, metallic: 0.84f, worldSpace: true);
                    var fernCore = CreateOrganicPart($"DoorwayFernCore_{storeId}_{side}", OrganicMeshKind.Sphere, _mallRoot.transform, fPos + new Vector3(0f, 0.92f, 0f), new Vector3(0.66f, 0.46f, 0.66f), fernDark, smoothness: 0.24f, worldSpace: true);
                    for (int lf = 0; lf < 5; lf++)
                    {
                        float ang = lf * 72f + (side > 0 ? 18f : 0f);
                        Quaternion q = Quaternion.Euler(0f, ang, 0f) * Quaternion.Euler(58f, 0f, 0f);
                        Vector3 off = Quaternion.Euler(0f, ang, 0f) * new Vector3(0f, 1.04f, 0.36f);
                        var leaf = CreateOrganicPart($"DoorwayFernLeaf_{storeId}_{side}_{lf}", OrganicMeshKind.Capsule, _mallRoot.transform, fPos + off, new Vector3(0.24f, 0.56f, 0.12f), (lf % 2 == 0) ? fernBright : fernDark, q, smoothness: 0.26f, worldSpace: true);
                        RegisterStoreVisualOccluder(storeId, storeBoundsXZ, leaf, isFacadeOrSign: true, isSmallStore: true);
                    }
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, urn, isFacadeOrSign: true, isSmallStore: true);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, urnRim, isFacadeOrSign: true, isSmallStore: true);
                    RegisterStoreVisualOccluder(storeId, storeBoundsXZ, fernCore, isFacadeOrSign: true, isSmallStore: true);
                }
            }
        }

        /// <summary>
        /// Builds a wide translucent plate-glass storefront display window with dark-bronze/aluminum mullions,
        /// a recessed illuminated showcase ceiling spotlighting the display, a player-breakable collision WallBox
        /// (zombies CANNOT damage or break it!), and a raised Window Display plinth stocked with themed merchandise (Spec 022 / Spec 027).
        /// </summary>
        private void BuildStorefrontGlassWindowBay(
            StoreFrame frame,
            string storeId,
            string storeName,
            Rect storeBoundsXZ,
            float u0, float u1,
            float vFront,
            float t,
            float h,
            Color wallCol,
            StoreArchetype archetype,
            StorePersonalityProfile profile,
            bool isLeftBay,
            float displayV)
        {
            float span = u1 - u0;
            if (span < 1.9f)
            {
                AddFrameWallBox(frame, storeId, storeBoundsXZ, u0, u1, vFront, vFront + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
                return;
            }

            const float winTopY = 4.55f;
            float pierW = Mathf.Min(0.55f, span * 0.14f);
            float glassU0 = isLeftBay ? (u0 + pierW) : u0;
            float glassU1 = isLeftBay ? u1 : (u1 - pierW);
            float glassSpan = glassU1 - glassU0;
            float glassMidU = (glassU0 + glassU1) * 0.5f;

            // Slim outer corner masonry pier + overhead facade transom above glass (stays intact when glass shatters!)
            if (isLeftBay)
                AddFrameWallBox(frame, storeId, storeBoundsXZ, u0, glassU0, vFront, vFront + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);
            else
                AddFrameWallBox(frame, storeId, storeBoundsXZ, glassU1, u1, vFront, vFront + t, 0f, h, wallCol, isFacadeOrSign: true, isSmallStore: true);

            AddFrameWallBox(frame, storeId, storeBoundsXZ, glassU0, glassU1, vFront, vFront + t, winTopY, h, wallCol, isFacadeOrSign: true, isSmallStore: true);

            // Recessed Illuminated Storefront Showcase Ceiling & warm spotlight bezels right above the window display!
            Color showcaseCeiling = new Color(0.18f, 0.20f, 0.25f);
            Color warmShowcaseGlow = new Color(1.00f, 0.94f, 0.78f);
            Color brassBezel = new Color(0.90f, 0.74f, 0.32f);
            var ceilSlab = CreateFrameLocalBox($"ShowcaseCeil_{storeId}_{isLeftBay}", frame, glassMidU, winTopY - 0.10f, displayV, Mathf.Max(0.8f, glassSpan - 0.16f), 0.14f, 1.45f, showcaseCeiling, 0f, 0.42f);
            var ceilLight = CreateFrameLocalBox($"ShowcaseCeilStrip_{storeId}_{isLeftBay}", frame, glassMidU, winTopY - 0.19f, displayV, Mathf.Max(0.6f, glassSpan - 0.55f), 0.06f, 0.28f, warmShowcaseGlow, emissiveStrength: 1.45f);
            RegisterStoreVisualOccluder(storeId, storeBoundsXZ, ceilSlab, isFacadeOrSign: true, isSmallStore: true);
            RegisterStoreVisualOccluder(storeId, storeBoundsXZ, ceilLight, isFacadeOrSign: true, isSmallStore: true);
            int spotCount = glassSpan >= 3.8f ? 2 : 1;
            for (int sp = 0; sp < spotCount; sp++)
            {
                float su = spotCount == 1 ? glassMidU : Mathf.Lerp(glassU0 + 0.85f, glassU1 - 0.85f, sp / (float)(spotCount - 1));
                Vector3 spWorld = frame.ToWorld(su, winTopY - 0.21f, displayV - 0.22f);
                var spCan = CreateOrganicPart($"ShowcaseSpot_{storeId}_{isLeftBay}_{sp}", OrganicMeshKind.Cylinder, _mallRoot.transform, spWorld, new Vector3(0.28f, 0.14f, 0.28f), brassBezel, smoothness: 0.82f, metallic: 0.84f, worldSpace: true);
                var spBulb = CreateOrganicPart($"ShowcaseSpotLens_{storeId}_{isLeftBay}_{sp}", OrganicMeshKind.Cylinder, _mallRoot.transform, spWorld - Vector3.up * 0.06f, new Vector3(0.20f, 0.04f, 0.20f), warmShowcaseGlow, emissiveStrength: 1.65f, worldSpace: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, spCan, isFacadeOrSign: true, isSmallStore: true);
                RegisterStoreVisualOccluder(storeId, storeBoundsXZ, spBulb, isFacadeOrSign: true, isSmallStore: true);
            }

            // Breakable floor-to-transom collision WallBox (disabling this opens a clean walkable shortcut!)
            frame.ToWorldRect(glassU0, glassU1, vFront, vFront + t, out float wx0, out float wx1, out float wz0, out float wz1);
            int wallIdx = Walls.Count;
            Walls.Add(new WallBox
            {
                MinX = wx0,
                MaxX = wx1,
                MinZ = wz0,
                MaxZ = wz1,
                MinY = 0f,
                MaxY = winTopY,
                IsStoreWall = true,
                IsCutawayWall = true
            });

            int winId = _nextStorefrontWindowId++;
            Vector3 winCenter = new Vector3((wx0 + wx1) * 0.5f, winTopY * 0.5f, (wz0 + wz1) * 0.5f);
            Vector3 outwardNormal = new Vector3(-frame.InX, 0f, -frame.InZ);

            var glassRoot = new GameObject($"StorefrontWindow_{storeId}_{winId}");
            glassRoot.transform.SetParent(_mallRoot.transform, false);
            glassRoot.transform.position = Vector3.zero;

            var glassRenderers = new List<MeshRenderer>(4);
            Material paneMat = _sharedStorefrontGlassMat != null
                ? new Material(_sharedStorefrontGlassMat)
                : CreateGlassMaterial(new Color(0.72f, 0.92f, 1.00f, 0.28f), 0.92f);
            Color darkBronzeMullion = new Color(0.28f, 0.24f, 0.22f);
            Color aluminum = new Color(0.78f, 0.83f, 0.90f);
            Color mullionCol = (archetype == StoreArchetype.Bookstore || archetype == StoreArchetype.Clothing || archetype == StoreArchetype.RecordShop)
                ? darkBronzeMullion
                : aluminum;

            // Translucent plate-glass sheet (ToonMallURP diagonal sky-reflection glint streaks + Fresnel rim!)
            var paneGo = CreateFrameLocalBox($"PlateGlassPane_{winId}", frame, glassMidU, winTopY * 0.5f, vFront + t * 0.45f,
                Mathf.Max(0.5f, glassSpan - 0.08f), winTopY - 0.14f, 0.10f, new Color(0.72f, 0.92f, 1.00f, 0.28f));
            paneGo.transform.SetParent(glassRoot.transform, true);
            var paneMr = paneGo.GetComponent<MeshRenderer>();
            if (paneMr != null)
            {
                paneMr.sharedMaterial = paneMat;
                glassRenderers.Add(paneMr);
            }

            // Thick dark-bronze / brushed-aluminum top/bottom tracks & intermediate vertical mullions (vanish cleanly on shatter!)
            var botTrack = CreateFrameLocalBox($"GlassBottomTrack_{winId}", frame, glassMidU, 0.10f, vFront + t * 0.45f, glassSpan, 0.20f, 0.24f, mullionCol, 0f, 0.78f, 0.84f);
            var topTrack = CreateFrameLocalBox($"GlassTopTrack_{winId}", frame, glassMidU, winTopY - 0.09f, vFront + t * 0.45f, glassSpan, 0.18f, 0.24f, mullionCol, 0f, 0.78f, 0.84f);
            botTrack.transform.SetParent(glassRoot.transform, true);
            topTrack.transform.SetParent(glassRoot.transform, true);

            int mullionCount = glassSpan >= 4.2f ? 2 : 1;
            for (int m = 1; m <= mullionCount; m++)
            {
                float mu = Mathf.Lerp(glassU0, glassU1, m / (float)(mullionCount + 1));
                var mul = CreateFrameLocalBox($"GlassMullion_{winId}_{m}", frame, mu, winTopY * 0.5f, vFront + t * 0.45f, 0.15f, winTopY - 0.06f, 0.24f, mullionCol, 0f, 0.82f, 0.86f);
                mul.transform.SetParent(glassRoot.transform, true);
            }

            RegisterStoreVisualOccluder(storeId, storeBoundsXZ, glassRoot, isFacadeOrSign: true, isSmallStore: true);

            StorefrontWindows.Add(new StorefrontWindow
            {
                Id = winId,
                StoreId = storeId,
                StoreName = storeName,
                MinX = wx0,
                MaxX = wx1,
                MinZ = wz0,
                MaxZ = wz1,
                Center = winCenter,
                OutwardNormal = outwardNormal,
                Hp = DefaultStorefrontWindowHp,
                MaxHp = DefaultStorefrontWindowHp,
                Broken = false,
                WallIndex = wallIdx,
                GlassVisualRoot = glassRoot,
                GlassRenderers = glassRenderers,
                HitFlash = 0f
            });

            // Raised Window Display plinth + colorful themed merchandise visible right from the concourse!
            BuildWindowDisplayMerchandise(frame, archetype, profile, glassMidU, displayV, glassSpan);
        }

        private void BuildWindowDisplayMerchandise(
            StoreFrame frame,
            StoreArchetype archetype,
            StorePersonalityProfile profile,
            float uCenter,
            float vCenter,
            float baySpan)
        {
            float plinthW = Mathf.Clamp(baySpan * 0.46f, 1.20f, 2.35f);
            const float plinthD = 0.92f;
            const float plinthH = 0.42f;
            Color plinthBase = new Color(0.95f, 0.94f, 0.91f);
            Color plinthTrim = profile.ThemeColor;

            // Low raised showcase plinth (IsLowObstacle so players can hop over or weave cleanly around it!)
            CreateFrameLocalBox("WindowDisplayPlinth", frame, uCenter, plinthH * 0.5f, vCenter, plinthW, plinthH, plinthD, plinthBase, 0f, 0.52f);
            CreateFrameLocalBox("WindowDisplayTrim", frame, uCenter, plinthH + 0.03f, vCenter, plinthW + 0.06f, 0.06f, plinthD + 0.06f, plinthTrim, 0.35f);
            AddFrameLowObstacle(frame, uCenter, vCenter, plinthW, plinthD, plinthH + 0.35f);

            float topY = plinthH + 0.06f;
            switch (archetype)
            {
                case StoreArchetype.Clothing:
                    // Stylish mannequin bust + colorful folded clothing stack
                    CreateFrameLocalBox("MannequinStand", frame, uCenter - plinthW * 0.18f, topY + 0.25f, vCenter, 0.14f, 0.50f, 0.14f, new Color(0.75f, 0.78f, 0.84f), 0f, 0.75f, 0.80f);
                    CreateFrameLocalBox("MannequinTorso", frame, uCenter - plinthW * 0.18f, topY + 0.82f, vCenter, 0.48f, 0.70f, 0.28f, new Color(0.98f, 0.28f, 0.56f), 0.18f);
                    CreateFrameLocalBox("MannequinHead", frame, uCenter - plinthW * 0.18f, topY + 1.32f, vCenter, 0.26f, 0.28f, 0.26f, new Color(0.96f, 0.92f, 0.86f));
                    CreateFrameLocalBox("FoldedShirt1", frame, uCenter + plinthW * 0.24f, topY + 0.12f, vCenter, 0.46f, 0.24f, 0.42f, new Color(0.24f, 0.82f, 0.98f));
                    CreateFrameLocalBox("FoldedShirt2", frame, uCenter + plinthW * 0.24f, topY + 0.34f, vCenter, 0.42f, 0.20f, 0.38f, new Color(1.00f, 0.82f, 0.18f));
                    break;

                case StoreArchetype.ToyStore:
                    // Colorful stacked toy gift boxes + toy robot figurine
                    CreateFrameLocalBox("ToyBoxRed", frame, uCenter - plinthW * 0.22f, topY + 0.24f, vCenter, 0.52f, 0.48f, 0.48f, new Color(0.98f, 0.26f, 0.24f), 0.15f);
                    CreateFrameLocalBox("ToyBoxBlue", frame, uCenter - plinthW * 0.18f, topY + 0.66f, vCenter, 0.42f, 0.36f, 0.40f, new Color(0.20f, 0.72f, 1.00f), 0.15f);
                    CreateFrameLocalBox("ToyRobotBody", frame, uCenter + plinthW * 0.22f, topY + 0.44f, vCenter, 0.40f, 0.58f, 0.32f, new Color(1.00f, 0.78f, 0.12f), 0.20f);
                    CreateFrameLocalBox("ToyRobotHead", frame, uCenter + plinthW * 0.22f, topY + 0.88f, vCenter, 0.32f, 0.28f, 0.28f, new Color(0.32f, 0.92f, 0.52f), 0.35f);
                    break;

                case StoreArchetype.RecordShop:
                    // Electric guitar on stand + stacked neon vinyl LP record sleeves
                    CreateFrameLocalBox("GuitarBody", frame, uCenter - plinthW * 0.16f, topY + 0.44f, vCenter, 0.42f, 0.56f, 0.14f, new Color(0.96f, 0.18f, 0.24f), 0.28f);
                    CreateFrameLocalBox("GuitarNeck", frame, uCenter - plinthW * 0.16f, topY + 1.06f, vCenter, 0.12f, 0.72f, 0.08f, new Color(0.92f, 0.80f, 0.58f));
                    CreateFrameLocalBox("VinylSleeve1", frame, uCenter + plinthW * 0.24f, topY + 0.34f, vCenter - 0.10f, 0.54f, 0.54f, 0.08f, new Color(0.76f, 0.24f, 1.00f), 0.32f);
                    CreateFrameLocalBox("VinylSleeve2", frame, uCenter + plinthW * 0.20f, topY + 0.34f, vCenter + 0.14f, 0.54f, 0.54f, 0.08f, new Color(0.20f, 0.92f, 0.98f), 0.32f);
                    break;

                case StoreArchetype.Arcade:
                    // Mini glowing neon demo arcade CRT cabinet!
                    CreateFrameLocalBox("DemoCabinetBody", frame, uCenter, topY + 0.66f, vCenter, 0.72f, 1.32f, 0.64f, new Color(0.18f, 0.16f, 0.34f));
                    CreateFrameLocalBox("DemoCabinetScreen", frame, uCenter, topY + 0.86f, vCenter - 0.33f, 0.54f, 0.46f, 0.06f, new Color(0.20f, 0.96f, 1.00f), 1.35f);
                    CreateFrameLocalBox("DemoCabinetMarquee", frame, uCenter, topY + 1.24f, vCenter - 0.33f, 0.64f, 0.18f, 0.08f, new Color(1.00f, 0.24f, 0.74f), 1.25f);
                    break;

                case StoreArchetype.Sports:
                    // Glowing basketball / soccer display + trophy + bat
                    CreateFrameLocalBox("DisplayBallStand", frame, uCenter - plinthW * 0.20f, topY + 0.18f, vCenter, 0.28f, 0.36f, 0.28f, new Color(0.20f, 0.24f, 0.30f));
                    CreateFrameLocalBox("DisplayBasketball", frame, uCenter - plinthW * 0.20f, topY + 0.54f, vCenter, 0.38f, 0.38f, 0.38f, new Color(1.00f, 0.44f, 0.10f), 0.22f);
                    CreateFrameLocalBox("DisplayTrophy", frame, uCenter + plinthW * 0.22f, topY + 0.42f, vCenter, 0.32f, 0.68f, 0.32f, new Color(1.00f, 0.82f, 0.16f), 0.55f);
                    break;

                case StoreArchetype.Bookstore:
                    // Stepped colorful hardcover bestseller pyramid + warm display lamp
                    CreateFrameLocalBox("BookStackA", frame, uCenter - plinthW * 0.22f, topY + 0.24f, vCenter, 0.48f, 0.48f, 0.44f, new Color(0.22f, 0.56f, 0.88f));
                    CreateFrameLocalBox("BookStackB", frame, uCenter + plinthW * 0.02f, topY + 0.34f, vCenter, 0.44f, 0.68f, 0.42f, new Color(0.88f, 0.26f, 0.28f));
                    CreateFrameLocalBox("BookLampShade", frame, uCenter + plinthW * 0.28f, topY + 0.62f, vCenter, 0.36f, 0.32f, 0.36f, new Color(1.00f, 0.88f, 0.52f), 0.95f);
                    break;

                case StoreArchetype.ShoeStore:
                    // Illuminated stepped sneaker pedestal showcasing colorful high-tops!
                    CreateFrameLocalBox("SneakerRiserA", frame, uCenter - plinthW * 0.22f, topY + 0.14f, vCenter, 0.56f, 0.28f, 0.44f, new Color(0.16f, 0.18f, 0.24f), 0.15f);
                    CreateFrameLocalBox("SneakerRiserB", frame, uCenter + plinthW * 0.20f, topY + 0.26f, vCenter, 0.56f, 0.52f, 0.44f, new Color(0.16f, 0.18f, 0.24f), 0.15f);
                    CreateFrameLocalBox("DisplaySneakerRed", frame, uCenter - plinthW * 0.22f, topY + 0.36f, vCenter, 0.40f, 0.18f, 0.18f, new Color(1.00f, 0.24f, 0.18f), 0.35f);
                    CreateFrameLocalBox("DisplaySneakerCyan", frame, uCenter + plinthW * 0.20f, topY + 0.60f, vCenter, 0.40f, 0.18f, 0.18f, new Color(0.18f, 0.88f, 1.00f), 0.35f);
                    break;

                case StoreArchetype.Pharmacy:
                    // Backlit emerald RX emblem + medicine bottle showcase
                    CreateFrameLocalBox("WindowRxCrossH", frame, uCenter - plinthW * 0.16f, topY + 0.48f, vCenter, 0.62f, 0.18f, 0.14f, new Color(0.18f, 0.92f, 0.66f), 1.15f);
                    CreateFrameLocalBox("WindowRxCrossV", frame, uCenter - plinthW * 0.16f, topY + 0.48f, vCenter, 0.18f, 0.62f, 0.14f, new Color(0.18f, 0.92f, 0.66f), 1.15f);
                    CreateFrameLocalBox("WindowRxBottleA", frame, uCenter + plinthW * 0.22f, topY + 0.22f, vCenter, 0.20f, 0.44f, 0.20f, new Color(0.98f, 0.54f, 0.12f), 0.25f);
                    CreateFrameLocalBox("WindowRxBottleB", frame, uCenter + plinthW * 0.36f, topY + 0.18f, vCenter, 0.18f, 0.36f, 0.18f, new Color(0.24f, 0.72f, 0.98f), 0.25f);
                    break;

                case StoreArchetype.Hardware:
                    // Bright red steel toolbox + yellow power-tool display box
                    CreateFrameLocalBox("ToolboxBody", frame, uCenter - plinthW * 0.16f, topY + 0.26f, vCenter, 0.72f, 0.52f, 0.42f, new Color(0.92f, 0.16f, 0.16f), 0.12f);
                    CreateFrameLocalBox("PowerToolBox", frame, uCenter + plinthW * 0.24f, topY + 0.30f, vCenter, 0.44f, 0.60f, 0.38f, new Color(1.00f, 0.78f, 0.12f), 0.22f);
                    break;

                default:
                    // Colorful themed merchandise boxes + glowing promo cube
                    CreateFrameLocalBox("DisplayMerchA", frame, uCenter - plinthW * 0.22f, topY + 0.28f, vCenter, 0.48f, 0.56f, 0.44f, profile.ThemeColor, 0.35f);
                    CreateFrameLocalBox("DisplayMerchB", frame, uCenter + plinthW * 0.04f, topY + 0.42f, vCenter, 0.42f, 0.84f, 0.40f, profile.AwningColor, 0.28f);
                    CreateFrameLocalBox("DisplayMerchC", frame, uCenter + plinthW * 0.28f, topY + 0.22f, vCenter, 0.38f, 0.44f, 0.38f, new Color(0.28f, 0.92f, 0.72f), 0.35f);
                    break;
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
                    // GAMES STORE (GAME STOPPER / PIXEL PALACE): rows of lit upright retro arcade cabinets,
                    // console demo kiosks, game-box wall shelves & glowing glass controller counter!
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
                            CreateLocalBox("ArcadeJoystick", root, new Vector3(x - side * 0.70f, 1.09f, z - 0.18f), new Vector3(0.08f, 0.16f, 0.08f), new Color(1.00f, 0.22f, 0.26f), 0.75f);
                        }
                    }
                    // Back-wall game-box shelves + glowing glass controller showcase counter
                    CreateLocalBox("GameBoxBackShelf", root, new Vector3(0f, 1.55f, halfD + 0.38f), new Vector3(halfW * 1.45f, 3.10f, 0.45f), new Color(0.16f, 0.14f, 0.28f));
                    for (int row = 0; row < 3; row++)
                    {
                        CreateLocalBox($"GameCasesRow_{row}", root, new Vector3(0f, 0.78f + row * 0.82f, halfD + 0.24f), new Vector3(halfW * 1.30f, 0.36f, 0.22f), cabCols[row % cabCols.Length], 0.55f);
                    }
                    CreateLocalBox("ControllerGlassCounter", root, new Vector3(-halfW * 0.42f, 0.54f, halfD - 0.95f), new Vector3(2.4f, 1.08f, 0.90f), new Color(0.18f, 0.84f, 0.98f), 0.45f);
                    TryPlaceCC0Prop("chair_A", root, new Vector3(halfW * 0.45f, 0f, halfD - 1.0f), 180f, new Vector3(0.85f, 1.05f, 0.85f), cabCols[3], useRestaurantTex: false);
                    break;
                }

                case StoreArchetype.ToyStore:
                {
                    // TOY STORE (TOY KINGDOM): giant stacked alphabet blocks, colorful multi-tier toy aisles,
                    // giant robot centerpiece plinth, overhead pennant bunting!
                    Color toyRed = new Color(0.96f, 0.24f, 0.24f);
                    Color toyBlue = new Color(0.20f, 0.64f, 0.98f);
                    Color toyYellow = new Color(1.00f, 0.84f, 0.16f);
                    Color toyGreen = new Color(0.28f, 0.86f, 0.42f);
                    Color[] bunting = { toyRed, toyYellow, toyBlue, toyGreen };

                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("ToyShelfFrame", root, new Vector3(x, 1.30f, -0.4f), new Vector3(0.95f, 2.60f, halfD * 1.15f), toyYellow);
                        CreateLocalBox("ToyBoxRow1", root, new Vector3(x - side * 0.28f, 0.85f, -1.2f), new Vector3(0.55f, 0.55f, 1.4f), toyRed);
                        CreateLocalBox("ToyBoxRow2", root, new Vector3(x - side * 0.28f, 1.65f, 0.6f), new Vector3(0.55f, 0.55f, 1.4f), toyBlue);
                        CreateLocalBox("ToyBoxRow3", root, new Vector3(x - side * 0.28f, 2.25f, -0.4f), new Vector3(0.55f, 0.45f, 1.2f), toyGreen);
                    }
                    // Giant stacked alphabet blocks in back corners + plush/robot centerpiece plinth
                    CreateLocalBox("GiantBlockBaseL", root, new Vector3(-halfW + 0.4f, 0.65f, halfD - 0.3f), new Vector3(1.3f, 1.3f, 1.3f), toyRed);
                    CreateLocalBox("GiantBlockTopL", root, new Vector3(-halfW + 0.4f, 1.75f, halfD - 0.3f), new Vector3(0.95f, 0.95f, 0.95f), toyYellow);
                    CreateLocalBox("GiantBlockBaseR", root, new Vector3(halfW - 0.4f, 0.65f, halfD - 0.3f), new Vector3(1.3f, 1.3f, 1.3f), toyBlue);
                    CreateLocalBox("GiantBlockTopR", root, new Vector3(halfW - 0.4f, 1.75f, halfD - 0.3f), new Vector3(0.95f, 0.95f, 0.95f), toyGreen);
                    // Overhead colorful pennant bunting across the ceiling!
                    for (int p = -2; p <= 2; p++)
                    {
                        CreateLocalBox($"ToyBunting_{p}", root, new Vector3(p * (halfW * 0.38f), 3.75f, 0f), new Vector3(0.55f, 0.50f, 0.10f), bunting[(p + 4) % bunting.Length], 0.45f);
                    }
                    TryPlaceCC0Prop("crate", root, new Vector3(0f, 0f, halfD - 0.45f), 8f, new Vector3(1.1f, 0.85f, 1.1f), toyYellow, useRestaurantTex: true);
                    break;
                }

                case StoreArchetype.Clothing:
                {
                    // CLOTHING STORE (URBAN THREADS / MALL COUTURE): chrome Z-racks hung with colorful garments,
                    // folded-denim tiered tables, full-length wall mirrors, curtained fitting-room cubicles & KayKit armchair lounge!
                    Color chrome = new Color(0.84f, 0.88f, 0.92f);
                    Color oak = new Color(0.74f, 0.56f, 0.36f);
                    Color mirrorCol = new Color(0.78f, 0.90f, 0.98f);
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
                        // Full-length reflective wall mirror
                        CreateLocalBox("BoutiqueMirror", root, new Vector3(side * (halfW + 0.44f), 1.45f, -0.4f), new Vector3(0.08f, 2.35f, 1.10f), mirrorCol, 0.22f, 0.95f, 0.75f);
                    }
                    // Curtained back fitting-room cubicles + folded denim table + KayKit lounge armchair!
                    CreateLocalBox("FittingRoomCurtainL", root, new Vector3(-halfW * 0.56f, 1.30f, halfD + 0.15f), new Vector3(1.65f, 2.50f, 0.16f), new Color(0.68f, 0.22f, 0.34f));
                    CreateLocalBox("FittingRoomCurtainR", root, new Vector3(halfW * 0.56f, 1.30f, halfD + 0.15f), new Vector3(1.65f, 2.50f, 0.16f), new Color(0.24f, 0.34f, 0.56f));
                    CreateLocalBox("FoldedTable", root, new Vector3(-halfW * 0.50f, 0.44f, halfD - 0.85f), new Vector3(2.2f, 0.88f, 1.2f), oak);
                    CreateLocalBox("FoldedStackA", root, new Vector3(-halfW * 0.50f - 0.45f, 1.02f, halfD - 0.85f), new Vector3(0.65f, 0.30f, 0.65f), garmentCols[0]);
                    CreateLocalBox("FoldedStackB", root, new Vector3(-halfW * 0.50f + 0.45f, 1.02f, halfD - 0.85f), new Vector3(0.65f, 0.36f, 0.65f), garmentCols[1]);
                    TryPlaceCC0Prop("armchair", root, new Vector3(halfW * 0.48f, 0f, halfD - 0.95f), 200f, new Vector3(1.10f, 1.00f, 1.10f), garmentCols[0], useRestaurantTex: false);
                    break;
                }

                case StoreArchetype.ShoeStore:
                {
                    // SHOE STORE (SNEAKER VAULT / SOLE STATION): angled illuminated sneaker display walls lined with
                    // miniature colorful shoe pairs, cushioned try-on benches, angled floor mirrors & stacked shoebox stock wall!
                    Color wallPanel = new Color(0.16f, 0.18f, 0.24f);
                    Color[] sneakerCols = { new Color(1.00f, 0.22f, 0.20f), new Color(0.18f, 0.88f, 1.00f), new Color(1.00f, 0.84f, 0.16f), new Color(0.30f, 0.92f, 0.44f), new Color(0.96f, 0.96f, 0.98f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * (halfW + 0.28f);
                        CreateLocalBox("SneakerDisplayWall", root, new Vector3(x, 1.75f, 0f), new Vector3(0.32f, 3.20f, halfD * 1.45f), wallPanel);
                        for (int row = 0; row < 3; row++)
                        {
                            float ry = 0.85f + row * 0.82f;
                            CreateLocalBox($"SneakerLightStrip_{row}", root, new Vector3(x - side * 0.18f, ry - 0.12f, 0f), new Vector3(0.28f, 0.06f, halfD * 1.35f), new Color(0.95f, 0.98f, 1.00f), 0.95f);
                            for (int k = -2; k <= 2; k++)
                            {
                                Color sc = sneakerCols[(k + row + 6) % sneakerCols.Length];
                                CreateLocalBox($"SneakerPair_{row}_{k}", root, new Vector3(x - side * 0.22f, ry + 0.04f, k * 1.05f), new Vector3(0.28f, 0.16f, 0.42f), sc, 0.20f);
                            }
                        }
                    }
                    // Cushioned try-on bench + angled floor mirror + back-wall stacked colorful shoeboxes!
                    CreateLocalBox("TryOnBench", root, new Vector3(0f, 0.36f, halfD * 0.15f), new Vector3(1.10f, 0.56f, 2.65f), new Color(0.96f, 0.34f, 0.16f));
                    CreateLocalBox("AngledShoeMirror", root, new Vector3(-halfW * 0.45f, 0.48f, halfD - 0.55f), new Vector3(0.70f, 0.92f, 0.14f), new Color(0.78f, 0.92f, 1.00f), 0.25f, 0.95f, 0.8f);
                    for (int b = -2; b <= 2; b++)
                    {
                        CreateLocalBox($"ShoeboxStack_{b}", root, new Vector3(b * 0.95f, 1.15f, halfD + 0.32f), new Vector3(0.82f, 2.25f, 0.52f), sneakerCols[(b + 5) % sneakerCols.Length]);
                    }
                    TryPlaceCC0Prop("chair_A", root, new Vector3(halfW * 0.48f, 0f, halfD - 0.85f), -145f, new Vector3(0.85f, 1.05f, 0.85f), wallPanel, useRestaurantTex: false);
                    break;
                }

                case StoreArchetype.Bookstore:
                {
                    // BOOKSTORE (PAGES & CHAPTERS): walnut wainscoting, tall multi-tier filled bookshelves w/ colorful book rows,
                    // rolling wood ladder silhouette, cozy reading rug + KayKit armchair + book_set coffee table + glowing desk lamp!
                    Color walnut = new Color(0.42f, 0.26f, 0.14f);
                    Color[] bookCols = { new Color(0.76f, 0.20f, 0.22f), new Color(0.18f, 0.48f, 0.32f), new Color(0.24f, 0.38f, 0.68f), new Color(0.86f, 0.66f, 0.24f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("WalnutWainscot", root, new Vector3(side * (halfW + 0.42f), 0.55f, 0f), new Vector3(0.10f, 1.10f, halfD * 1.6f), walnut);
                        CreateLocalBox("BookshelfUnit", root, new Vector3(x, 1.85f, 0f), new Vector3(0.95f, 3.70f, halfD * 1.38f), walnut);
                        for (int row = 0; row < 4; row++)
                        {
                            float ry = 0.62f + row * 0.82f;
                            CreateLocalBox($"BookRow_{row}", root, new Vector3(x - side * 0.32f, ry, 0f), new Vector3(0.46f, 0.48f, halfD * 1.24f), bookCols[(row + (side > 0 ? 1 : 0)) % bookCols.Length]);
                        }
                    }
                    // Rolling wood ladder leaning against left bookshelf!
                    CreateLocalBox("BookLadderRailA", root, new Vector3(-halfW + 0.68f, 1.85f, -0.35f), new Vector3(0.10f, 3.60f, 0.10f), new Color(0.62f, 0.42f, 0.22f));
                    CreateLocalBox("BookLadderRailB", root, new Vector3(-halfW + 0.68f, 1.85f, 0.35f), new Vector3(0.10f, 3.60f, 0.10f), new Color(0.62f, 0.42f, 0.22f));
                    // Cozy reading nook rug + real KayKit armchair + book_set + cactus + glowing desk lamp!
                    CreateLocalBox("ReadingRug", root, new Vector3(halfW * 0.35f, 0.04f, halfD - 0.75f), new Vector3(3.2f, 0.04f, 2.8f), new Color(0.56f, 0.16f, 0.22f), 0f, 0.15f);
                    TryPlaceCC0Prop("armchair", root, new Vector3(halfW * 0.50f, 0.04f, halfD - 0.65f), 215f, new Vector3(1.15f, 1.05f, 1.15f), new Color(0.18f, 0.48f, 0.30f), useRestaurantTex: false);
                    CreateLocalBox("ReadingCoffeeTable", root, new Vector3(-halfW * 0.10f, 0.34f, halfD - 0.70f), new Vector3(1.45f, 0.68f, 1.05f), walnut);
                    TryPlaceCC0Prop("book_set", root, new Vector3(-halfW * 0.10f, 0.68f, halfD - 0.70f), 18f, new Vector3(0.66f, 0.46f, 0.48f), bookCols[0], useRestaurantTex: false);
                    CreateLocalBox("ReadingLampGlow", root, new Vector3(-halfW * 0.10f + 0.45f, 1.02f, halfD - 0.70f), new Vector3(0.32f, 0.34f, 0.32f), new Color(1.00f, 0.88f, 0.48f), 1.05f);
                    TryPlaceCC0Prop("cactus_medium_A", root, new Vector3(-halfW * 0.56f, 0f, halfD - 0.50f), 0f, new Vector3(0.75f, 1.15f, 0.75f), new Color(0.22f, 0.60f, 0.30f), useRestaurantTex: false);
                    break;
                }

                case StoreArchetype.RecordShop:
                {
                    // MUSIC STORE (VINYL VAULT / SHRED & SOUND): wall-mounted electric guitars & basses, wooden flip-through
                    // vinyl record bins, headphone listening kiosk, elevated drum-kit display riser & colorful album poster wall!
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
                        // Wall-mounted electric guitars & album-cover poster panels!
                        for (int g = -1; g <= 1; g += 2)
                        {
                            CreateLocalBox($"WallGuitarBody_{g}", root, new Vector3(side * (halfW + 0.38f), 2.15f, g * 1.65f), new Vector3(0.14f, 0.62f, 0.44f), albumCols[(g + 3) % albumCols.Length], 0.30f);
                            CreateLocalBox($"WallGuitarNeck_{g}", root, new Vector3(side * (halfW + 0.38f), 2.86f, g * 1.65f), new Vector3(0.08f, 0.82f, 0.12f), new Color(0.90f, 0.76f, 0.52f));
                        }
                        CreateLocalBox("MusicPosterMid", root, new Vector3(side * (halfW + 0.42f), 2.85f, 0f), new Vector3(0.10f, 1.45f, 1.20f), albumCols[side > 0 ? 1 : 0], 0.48f);
                    }
                    // Elevated drum-kit display riser at back wall!
                    CreateLocalBox("DrumRiser", root, new Vector3(0f, 0.24f, halfD - 0.65f), new Vector3(2.8f, 0.48f, 1.65f), new Color(0.18f, 0.16f, 0.24f));
                    CreateLocalBox("KickDrum", root, new Vector3(0f, 0.92f, halfD - 0.55f), new Vector3(0.92f, 0.92f, 0.68f), new Color(0.94f, 0.20f, 0.26f), 0.18f);
                    CreateLocalBox("CymbalStandL", root, new Vector3(-0.92f, 1.38f, halfD - 0.65f), new Vector3(0.62f, 0.07f, 0.62f), new Color(0.98f, 0.82f, 0.22f), 0.45f, 0.88f, 0.82f);
                    CreateLocalBox("CymbalStandR", root, new Vector3(0.92f, 1.46f, halfD - 0.65f), new Vector3(0.66f, 0.07f, 0.66f), new Color(0.98f, 0.82f, 0.22f), 0.45f, 0.88f, 0.82f);
                    break;
                }

                case StoreArchetype.Sports:
                {
                    // SPORTS STORE (PRO ATHLETICS / CAMP & FIELD): green turf inlay, ball-cage bin packed with basketballs
                    // & soccer balls, jersey wall displays, weight/barbell rack, camping tent display & glowing scoreboard marquee!
                    Color steel = new Color(0.24f, 0.28f, 0.34f);
                    Color ballOrange = new Color(0.96f, 0.46f, 0.12f);
                    Color turfGreen = new Color(0.18f, 0.68f, 0.30f);
                    Color[] jerseyCols = { new Color(0.94f, 0.22f, 0.24f), new Color(0.20f, 0.48f, 0.96f), new Color(0.98f, 0.80f, 0.16f) };
                    CreateLocalBox("SportsTurfInlay", root, new Vector3(0f, 0.04f, 0f), new Vector3(halfW * 1.15f, 0.04f, halfD * 1.15f), turfGreen, 0f, 0.18f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("SportsRackFrame", root, new Vector3(x, 1.35f, 0f), new Vector3(0.90f, 2.70f, halfD * 1.25f), steel);
                        for (int b = -1; b <= 1; b++)
                        {
                            CreateLocalBox("BasketballProp", root, new Vector3(x - side * 0.35f, 1.15f, b * 1.55f), new Vector3(0.52f, 0.52f, 0.52f), b == 0 ? Color.white : ballOrange);
                            CreateLocalBox("WallJersey", root, new Vector3(side * (halfW + 0.40f), 2.55f, b * 1.55f), new Vector3(0.12f, 0.96f, 0.76f), jerseyCols[(b + 3) % jerseyCols.Length], 0.18f);
                        }
                    }
                    // Ball-cage bin + weight rack + glowing back-wall scoreboard marquee!
                    CreateLocalBox("BallCageBin", root, new Vector3(-halfW * 0.48f, 0.65f, halfD - 0.60f), new Vector3(1.55f, 1.30f, 1.35f), steel);
                    CreateLocalBox("BallCageFill", root, new Vector3(-halfW * 0.48f, 1.32f, halfD - 0.60f), new Vector3(1.25f, 0.42f, 1.05f), ballOrange, 0.15f);
                    CreateLocalBox("BarbellRack", root, new Vector3(halfW * 0.48f, 0.55f, halfD - 0.60f), new Vector3(1.85f, 0.22f, 0.45f), new Color(0.14f, 0.16f, 0.20f));
                    CreateLocalBox("ScoreboardMarquee", root, new Vector3(0f, 3.55f, halfD + 0.45f), new Vector3(3.6f, 1.05f, 0.20f), new Color(0.12f, 0.14f, 0.18f));
                    CreateLocalBox("ScoreboardDigits", root, new Vector3(0f, 3.55f, halfD + 0.34f), new Vector3(2.9f, 0.52f, 0.08f), new Color(1.00f, 0.44f, 0.10f), 1.35f);
                    break;
                }

                case StoreArchetype.Hardware:
                {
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
                    // PHARMACY (MALL PHARMACY): backlit emerald RX bulkhead, clinical mint/white aisles stocked with
                    // colorful medicine bottle rows, raised glass-divided pharmacist pickup counter & KayKit cabinet/chair!
                    Color clinWhite = new Color(0.96f, 0.98f, 0.99f);
                    Color mintTrim = new Color(0.22f, 0.88f, 0.68f);
                    Color[] medCols = { new Color(0.98f, 0.56f, 0.14f), new Color(0.24f, 0.76f, 0.98f), new Color(0.96f, 0.30f, 0.42f), new Color(0.32f, 0.90f, 0.56f) };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("MedGondola", root, new Vector3(x, 1.15f, -0.3f), new Vector3(0.90f, 2.30f, halfD * 1.18f), clinWhite);
                        CreateLocalBox("MedTrimBand", root, new Vector3(x - side * 0.46f, 2.18f, -0.3f), new Vector3(0.08f, 0.20f, halfD * 1.18f), mintTrim, 0.65f);
                        for (int r = 0; r < 2; r++)
                        {
                            CreateLocalBox($"MedBottleRow_{r}", root, new Vector3(x - side * 0.38f, 0.85f + r * 0.72f, -0.3f), new Vector3(0.24f, 0.34f, halfD * 1.05f), medCols[(r + (side > 0 ? 2 : 0)) % medCols.Length], 0.18f);
                        }
                    }
                    // Raised glass-divided pharmacist pickup counter + backlit emerald RX cross bulkhead!
                    CreateLocalBox("RxPickupCounter", root, new Vector3(0f, 0.56f, halfD - 0.55f), new Vector3(halfW * 1.25f, 1.12f, 0.85f), clinWhite);
                    CreateLocalBox("RxDividerGlass", root, new Vector3(0f, 1.56f, halfD - 0.55f), new Vector3(halfW * 1.15f, 0.88f, 0.08f), new Color(0.72f, 0.96f, 0.94f), 0.25f);
                    CreateLocalBox("PharmCrossH", root, new Vector3(0f, 3.6f, halfD + 0.55f), new Vector3(1.6f, 0.42f, 0.16f), mintTrim, 1.25f);
                    CreateLocalBox("PharmCrossV", root, new Vector3(0f, 3.6f, halfD + 0.55f), new Vector3(0.42f, 1.6f, 0.16f), mintTrim, 1.25f);
                    TryPlaceCC0Prop("cabinet_medium", root, new Vector3(-halfW * 0.55f, 0f, halfD - 1.35f), 90f, new Vector3(1.20f, 1.05f, 0.75f), clinWhite, useRestaurantTex: false);
                    TryPlaceCC0Prop("chair_A", root, new Vector3(halfW * 0.55f, 0f, halfD - 1.35f), -90f, new Vector3(0.85f, 1.05f, 0.85f), mintTrim, useRestaurantTex: false);
                    break;
                }

                case StoreArchetype.GatedGunArmory:
                {
                    // GUN STORE / ARMORY (IRON SIGHTS ARMORY): tactical pegboard walls mounted with REAL Quaternius 3D guns,
                    // glass gun display cases, tactical counter, stacked KayKit wooden crates & neon target emblem!
                    Color slateDark = new Color(0.18f, 0.20f, 0.24f);
                    Color gunmetal = new Color(0.30f, 0.34f, 0.40f);
                    string[] wallGuns = { "Rifle", "Shotgun", "SniperRifle" };
                    for (int side = -1; side <= 1; side += 2)
                    {
                        float x = side * halfW;
                        CreateLocalBox("ArmoryCounter", root, new Vector3(x, 0.58f, -0.6f), new Vector3(1.05f, 1.16f, halfD * 1.05f), slateDark);
                        CreateLocalBox("ArmoryGlassTop", root, new Vector3(x, 1.24f, -0.6f), new Vector3(0.96f, 0.22f, halfD * 0.98f), new Color(0.72f, 0.90f, 1.00f), 0.18f);
                        CreateLocalBox("ArmoryCounterAmber", root, new Vector3(x - side * 0.54f, 1.04f, -0.6f), new Vector3(0.08f, 0.14f, halfD * 1.05f), HazardAmberColor, 0.90f);
                        CreateLocalBox("WeaponPegboard", root, new Vector3(side * (halfW + 0.42f), 2.55f, -0.6f), new Vector3(0.12f, 1.75f, halfD * 1.10f), gunmetal);

                        // Mount real Quaternius 3D rifles/shotguns/snipers cleanly along the pegboard!
                        for (int w = 0; w < 2; w++)
                        {
                            float wy = 2.15f + w * 0.72f;
                            string gunKey = wallGuns[(w + (side > 0 ? 1 : 0)) % wallGuns.Length];
                            TryPlaceCC0WeaponProp(gunKey, root, new Vector3(side * (halfW + 0.28f), wy, -0.6f), new Vector3(0f, side > 0 ? 0f : 180f, 0f), 1.35f, gunmetal);
                        }
                    }
                    // Stacked wooden KayKit crates + tactical cabinet + glowing neon target bullseye on back wall!
                    TryPlaceCC0Prop("crate", root, new Vector3(-halfW * 0.46f, 0f, halfD - 0.55f), 14f, new Vector3(1.10f, 0.85f, 1.10f), new Color(0.68f, 0.52f, 0.30f), useRestaurantTex: true);
                    TryPlaceCC0Prop("crate", root, new Vector3(-halfW * 0.46f, 0.85f, halfD - 0.55f), -12f, new Vector3(0.90f, 0.72f, 0.90f), new Color(0.62f, 0.46f, 0.26f), useRestaurantTex: true);
                    TryPlaceCC0Prop("cabinet_medium", root, new Vector3(halfW * 0.46f, 0f, halfD - 0.55f), 180f, new Vector3(1.25f, 1.10f, 0.80f), slateDark, useRestaurantTex: false);
                    CreateLocalBox("ArmoryTargetOuter", root, new Vector3(0f, 3.20f, halfD + 0.46f), new Vector3(1.65f, 1.65f, 0.12f), new Color(0.96f, 0.20f, 0.16f), 1.10f);
                    CreateLocalBox("ArmoryTargetMid", root, new Vector3(0f, 3.20f, halfD + 0.38f), new Vector3(1.05f, 1.05f, 0.10f), Color.white, 0.95f);
                    CreateLocalBox("ArmoryTargetBullseye", root, new Vector3(0f, 3.20f, halfD + 0.30f), new Vector3(0.45f, 0.45f, 0.10f), HazardAmberColor, 1.45f);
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
            Color slatLight = ActiveBiome != null ? ActiveBiome.shutterSlatLight : new Color(0.58f, 0.62f, 0.68f);
            Color slatDark  = ActiveBiome != null ? ActiveBiome.shutterSlatDark : new Color(0.42f, 0.46f, 0.52f);
            Color hazardCol = ActiveBiome != null ? ActiveBiome.shutterHazardColor : HazardAmberColor;
            bool isVaultSteel = BiomeType == MallBiomeType.BackroomsWing;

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
                bool isHazardBand = (i == 3) || (isVaultSteel && i == 6);
                Color col = isHazardBand ? hazardCol : (i % 2 == 0 ? slatLight : slatDark);
                float depth = (i % 2 == 0) ? wallThick * 0.46f : wallThick * 0.34f;
                float emissive = isHazardBand ? 0.55f : 0f;

                Vector3 slatScale = alongZ
                    ? new Vector3(depth, slatStep * 0.84f, slatSpan)
                    : new Vector3(slatSpan, slatStep * 0.84f, depth);
                var slat = CreateLocalBox($"ShutterSlat_{i}", visualRoot.transform, new Vector3(0f, y, 0f), slatScale, col, emissive, smoothness: 0.62f, metallic: isHazardBand ? 0.35f : 0.88f);
                slatRenderers.Add(slat.GetComponent<MeshRenderer>());
                slatBaseColors.Add(col);
            }

            // Stage 4 Backrooms Wing: reinforced vault-steel vertical locking ribs & center security seal
            if (isVaultSteel)
            {
                Color ribSteel = new Color(0.16f, 0.19f, 0.24f);
                for (int r = -1; r <= 1; r++)
                {
                    float off = r * (slatSpan * 0.28f);
                    Vector3 ribLocal = alongZ ? new Vector3(0f, usableH * 0.5f, off) : new Vector3(off, usableH * 0.5f, 0f);
                    Vector3 ribScale = alongZ ? new Vector3(wallThick * 0.72f, usableH * 0.94f, 0.26f) : new Vector3(0.26f, usableH * 0.94f, wallThick * 0.72f);
                    var rib = CreateLocalBox($"VaultRib_{r + 1}", visualRoot.transform, ribLocal, ribScale, ribSteel, 0f, smoothness: 0.68f, metallic: 0.92f);
                    slatRenderers.Add(rib.GetComponent<MeshRenderer>());
                    slatBaseColors.Add(ribSteel);
                }
            }

            // Heavy bottom steel lock bar
            Vector3 botScale = alongZ
                ? new Vector3(wallThick * 0.66f, 0.24f, slatSpan)
                : new Vector3(slatSpan, 0.24f, wallThick * 0.66f);
            var botBar = CreateLocalBox("ShutterBottomLockBar", visualRoot.transform, new Vector3(0f, 0.12f, 0f), botScale, HazardBlackColor, 0f, smoothness: 0.55f, metallic: 0.82f);
            slatRenderers.Add(botBar.GetComponent<MeshRenderer>());
            slatBaseColors.Add(HazardBlackColor);

            float stageShutterHp = CurrentShutterMaxHp;
            Shutters.Add(new StoreShutterInfo
            {
                StoreName = storeName,
                MinX = minX,
                MaxX = maxX,
                MinZ = minZ,
                MaxZ = maxZ,
                Center = new Vector3(cx, 1.4f, cz),
                Hp = stageShutterHp,
                MaxHp = stageShutterHp,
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
            float now = Time.time;

            if (_fountainWaterTransform != null)
            {
                float waveY = 0.28f + Mathf.Sin(now * 2.4f) * 0.025f;
                var wp = _fountainWaterTransform.position;
                _fountainWaterTransform.position = new Vector3(wp.x, waveY, wp.z);
            }
            if (_fountainJetTransform != null)
            {
                float pulse = 1f + Mathf.Sin(now * 6.5f) * 0.10f;
                _fountainJetTransform.localScale = new Vector3(0.42f, 1.85f * pulse, 0.42f);
            }
            for (int i = 0; i < _fountainRippleRings.Count; i++)
            {
                var ring = _fountainRippleRings[i];
                if (ring == null) continue;
                float phase = Mathf.Repeat(now * 0.48f + i * 0.50f, 1f);
                float dia = Mathf.Lerp(2.8f, 7.6f, phase);
                ring.localScale = new Vector3(dia, 0.03f, dia);
            }
            for (int i = 0; i < _fountainMistOrbs.Count; i++)
            {
                var orb = _fountainMistOrbs[i];
                if (orb == null) continue;
                float phase = Mathf.Repeat(now * 0.85f + i * 0.19f, 1f);
                float ang = i * 1.15f + now * 0.55f;
                float rad = 0.25f + phase * 1.35f;
                float y = 2.95f + Mathf.Sin(phase * Mathf.PI) * 1.65f;
                orb.position = new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad);
                float s = Mathf.Lerp(0.32f, 0.14f, phase);
                orb.localScale = new Vector3(s, s, s);
            }

            // Stage Exit Door pulsing beacon animation (green/gold Ready -> crimson BossActive -> radiant emerald Unlocked!)
            if (_stageExitBeaconRenderer != null && _stageExitBeaconRenderer.sharedMaterial != null)
            {
                float speed = ExitDoorState == StageExitState.BossActive ? 8.5f : 3.6f;
                float p = 0.65f + 0.35f * Mathf.Sin(now * speed);
                Color col;
                if (ExitDoorState == StageExitState.BossActive)
                    col = Color.Lerp(new Color(0.95f, 0.16f, 0.14f), new Color(1.00f, 0.62f, 0.12f), p);
                else if (ExitDoorState == StageExitState.Unlocked)
                    col = Color.Lerp(new Color(0.16f, 0.92f, 0.40f), new Color(0.60f, 1.00f, 0.68f), p);
                else
                    col = Color.Lerp(new Color(0.24f, 0.92f, 0.44f), new Color(1.00f, 0.84f, 0.20f), p);

                var mat = _stageExitBeaconRenderer.sharedMaterial;
                mat.color = col;
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * (1.25f + p * 0.85f));
                if (_stageExitLight != null)
                {
                    _stageExitLight.color = col;
                    _stageExitLight.intensity = (ExitDoorState == StageExitState.Unlocked ? 2.6f : 1.7f) + p * 1.1f;
                }
            }

            // Stage 2 Black Friday twinkling holiday string lights
            if (_stringLightRenderers.Count > 0)
            {
                int sc = Mathf.Min(_stringLightRenderers.Count, _stringLightBaseColors.Count);
                for (int i = 0; i < sc; i++)
                {
                    var mr = _stringLightRenderers[i];
                    if (mr == null || mr.sharedMaterial == null) continue;
                    float tw = 0.55f + 0.45f * Mathf.Sin(now * 4.2f + i * 1.37f);
                    Color baseC = _stringLightBaseColors[i];
                    Color c = baseC * (0.75f + tw * 0.55f);
                    var mat = mr.sharedMaterial;
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 1.6f);
                }
            }

            // Stage 3 Flooded Mall dim flickering teal fluorescent bays
            if (_flickerLights.Count > 0 || _flickerFixtures.Count > 0)
            {
                for (int i = 0; i < _flickerLights.Count && i < _flickerBaseIntensities.Count; i++)
                {
                    var l = _flickerLights[i];
                    if (l == null) continue;
                    float wave = Mathf.Sin(now * (7.5f + (i % 5) * 2.1f) + i * 2.7f);
                    float dip = wave > 0.82f ? 0.22f : (0.80f + 0.20f * Mathf.Sin(now * 2.3f + i));
                    l.intensity = _flickerBaseIntensities[i] * dip;
                }
                for (int i = 0; i < _flickerFixtures.Count; i++)
                {
                    var mr = _flickerFixtures[i];
                    if (mr == null || mr.sharedMaterial == null) continue;
                    float wave = Mathf.Sin(now * (9.2f + (i % 4) * 2.7f) + i * 3.1f);
                    float glow = wave > 0.85f ? 0.20f : 1.15f;
                    var mat = mr.sharedMaterial;
                    if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", BiomeCeilingFixtureColor * glow);
                }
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

            // Decay storefront plate-glass hit flashes & animate shattering glass shards (Spec 022)
            for (int i = 0; i < StorefrontWindows.Count; i++)
            {
                var win = StorefrontWindows[i];
                if (win.Broken || win.HitFlash <= 0f) continue;
                win.HitFlash = Mathf.Max(0f, win.HitFlash - dt * 6.5f);
                ApplyStorefrontGlassFlash(win, win.HitFlash);
            }
            UpdateGlassShards(dt);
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

        private static void ApplyStorefrontGlassFlash(StorefrontWindow win, float flash)
        {
            if (win == null || win.GlassRenderers == null) return;
            Color baseGlass = new Color(0.72f, 0.92f, 1.00f, 0.28f);
            Color crackFlash = new Color(0.95f, 1.00f, 1.00f, 0.72f);
            for (int i = 0; i < win.GlassRenderers.Count; i++)
            {
                var mr = win.GlassRenderers[i];
                if (mr == null || mr.sharedMaterial == null) continue;
                Color c = Color.Lerp(baseGlass, crackFlash, flash);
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

        /// <summary>
        /// PLAYER-ONLY storefront glass damage check (Spec 022).
        /// Called ONLY by player gunfire, explosives, melee, sliding, or Segway ramming — NEVER by zombies!
        /// </summary>
        public bool DamageStorefrontWindowAt(Vector3 point, float radius, float dmg, Vector3 impactVel, out StorefrontWindow hitWindow, out bool justBroke)
        {
            hitWindow = null;
            justBroke = false;
            if (dmg <= 0f || point.y < -0.5f || point.y > 5.0f) return false;

            float r = Mathf.Max(0.14f, radius);
            float rSq = r * r;

            for (int i = 0; i < StorefrontWindows.Count; i++)
            {
                var win = StorefrontWindows[i];
                if (win.Broken) continue;

                float nearestX = Mathf.Clamp(point.x, win.MinX, win.MaxX);
                float nearestZ = Mathf.Clamp(point.z, win.MinZ, win.MaxZ);
                float dx = point.x - nearestX;
                float dz = point.z - nearestZ;
                if (dx * dx + dz * dz > rSq) continue;

                win.Hp = Mathf.Max(0f, win.Hp - dmg);
                win.HitFlash = 1f;
                ApplyStorefrontGlassFlash(win, 1f);
                hitWindow = win;

                if (win.Hp <= 0f)
                {
                    ShatterStorefrontWindow(win, impactVel);
                    justBroke = true;
                }
                return true;
            }

            return false;
        }

        /// <summary>
        /// PLAYER-ONLY AoE / melee / slide / Segway storefront glass smash check (may hit multiple panes at once).
        /// Returns the number of windows shattered.
        /// </summary>
        public int DamageStorefrontWindowsInRadius(Vector3 point, float radius, float dmg, Vector3 impactVel)
        {
            if (dmg <= 0f || point.y < -0.5f || point.y > 5.0f) return 0;

            float r = Mathf.Max(0.16f, radius);
            float rSq = r * r;
            int brokenCount = 0;

            for (int i = 0; i < StorefrontWindows.Count; i++)
            {
                var win = StorefrontWindows[i];
                if (win.Broken) continue;

                float nearestX = Mathf.Clamp(point.x, win.MinX, win.MaxX);
                float nearestZ = Mathf.Clamp(point.z, win.MinZ, win.MaxZ);
                float dx = point.x - nearestX;
                float dz = point.z - nearestZ;
                if (dx * dx + dz * dz > rSq) continue;

                win.Hp = Mathf.Max(0f, win.Hp - dmg);
                win.HitFlash = 1f;
                ApplyStorefrontGlassFlash(win, 1f);

                if (win.Hp <= 0f)
                {
                    ShatterStorefrontWindow(win, impactVel);
                    brokenCount++;
                }
            }

            return brokenCount;
        }

        public void ShatterStorefrontWindow(StorefrontWindow win, Vector3 impactVel)
        {
            if (win == null || win.Broken) return;

            win.Broken = true;
            win.Hp = 0f;
            win.HitFlash = 0f;

            // Disable window collision wall so player can immediately walk/slide/Segway through the shortcut!
            if (win.WallIndex >= 0 && win.WallIndex < Walls.Count)
            {
                var w = Walls[win.WallIndex];
                w.MinY = -1000f;
                w.MaxY = -999f;
                Walls[win.WallIndex] = w;
            }

            if (win.GlassVisualRoot != null)
            {
                Destroy(win.GlassVisualRoot);
                win.GlassVisualRoot = null;
            }

            Vector3 burstDir = impactVel.sqrMagnitude > 0.25f ? impactVel.normalized : (-win.OutwardNormal);
            SpawnGlassShardBurst(win.Center, burstDir);
            AudioSynth.Instance?.PlayGlassShatter();
        }

        public bool BreakNearestStorefrontWindow(Vector3 fromPos)
        {
            StorefrontWindow best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < StorefrontWindows.Count; i++)
            {
                var win = StorefrontWindows[i];
                if (win.Broken) continue;
                float dx = win.Center.x - fromPos.x;
                float dz = win.Center.z - fromPos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = win;
                }
            }
            if (best == null) return false;
            Vector3 push = (best.Center - fromPos);
            push.y = 0f;
            ShatterStorefrontWindow(best, push.sqrMagnitude > 0.01f ? push.normalized * 8f : -best.OutwardNormal * 8f);
            return true;
        }

        public StorefrontWindowsDebugState BuildStorefrontWindowsDebugState()
        {
            int total = StorefrontWindows.Count;
            int broken = 0;
            for (int i = 0; i < total; i++)
            {
                if (StorefrontWindows[i].Broken) broken++;
            }
            return new StorefrontWindowsDebugState
            {
                Total = total,
                Intact = total - broken,
                Broken = broken
            };
        }

        private void SpawnGlassShardBurst(Vector3 center, Vector3 forwardDir)
        {
            if (_mallRoot == null) return;
            var shader = _litShader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Vector3 dir = forwardDir;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            else dir.Normalize();

            int spawned = 0;
            const int targetCount = 16;
            for (int i = 0; i < _glassShards.Length && spawned < targetCount; i++)
            {
                if (_glassShards[i].Active) continue;

                Transform tr = _glassShards[i].Transform;
                if (tr == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = "GlassShard";
                    go.transform.SetParent(_mallRoot.transform, false);
                    var col = go.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    var mr = go.GetComponent<MeshRenderer>();
                    Color shardCol = (spawned % 3 == 0)
                        ? new Color(0.95f, 0.99f, 1.00f)
                        : new Color(0.56f, 0.92f, 1.00f);
                    var mat = new Material(shader);
                    mat.color = shardCol;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", shardCol);
                    if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.92f);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        mat.EnableKeyword("_EMISSION");
                        mat.SetColor("_EmissionColor", shardCol * 0.65f);
                    }
                    mr.sharedMaterial = mat;
                    tr = go.transform;
                }
                else
                {
                    tr.gameObject.SetActive(true);
                }

                float sx = UnityEngine.Random.Range(0.14f, 0.34f);
                float sy = UnityEngine.Random.Range(0.14f, 0.36f);
                tr.localScale = new Vector3(sx, sy, 0.04f);
                tr.position = center + new Vector3(
                    UnityEngine.Random.Range(-1.1f, 1.1f),
                    UnityEngine.Random.Range(-1.3f, 1.4f),
                    UnityEngine.Random.Range(-1.1f, 1.1f));
                tr.rotation = Quaternion.Euler(
                    UnityEngine.Random.Range(0f, 360f),
                    UnityEngine.Random.Range(0f, 360f),
                    UnityEngine.Random.Range(0f, 360f));

                float spreadAng = UnityEngine.Random.Range(-1.35f, 1.35f);
                Vector3 spray = Quaternion.Euler(0f, spreadAng * Mathf.Rad2Deg, 0f) * dir;
                float spd = UnityEngine.Random.Range(4.2f, 9.8f);
                float maxLife = UnityEngine.Random.Range(0.85f, 1.45f);

                _glassShards[i] = new GlassShard
                {
                    Active = true,
                    Transform = tr,
                    Velocity = spray * spd + Vector3.up * UnityEngine.Random.Range(1.8f, 5.4f),
                    Spin = new Vector3(
                        UnityEngine.Random.Range(-640f, 640f),
                        UnityEngine.Random.Range(-640f, 640f),
                        UnityEngine.Random.Range(-640f, 640f)),
                    Life = maxLife,
                    MaxLife = maxLife
                };
                spawned++;
            }
        }

        private void UpdateGlassShards(float dt)
        {
            for (int i = 0; i < _glassShards.Length; i++)
            {
                if (!_glassShards[i].Active) continue;
                ref var sh = ref _glassShards[i];
                sh.Life -= dt;
                if (sh.Life <= 0f || sh.Transform == null)
                {
                    sh.Active = false;
                    if (sh.Transform != null) sh.Transform.gameObject.SetActive(false);
                    continue;
                }

                sh.Velocity.y -= 22f * dt;
                Vector3 pos = sh.Transform.position + sh.Velocity * dt;
                if (pos.y <= 0.06f)
                {
                    pos.y = 0.06f;
                    sh.Velocity.y = Mathf.Abs(sh.Velocity.y) * 0.28f;
                    sh.Velocity.x *= 0.62f;
                    sh.Velocity.z *= 0.62f;
                    sh.Spin *= 0.65f;
                }
                sh.Transform.position = pos;
                sh.Transform.Rotate(sh.Spin * dt);
            }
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
            float sy = maxY - minY;
            CreateBox("MallWall", new Vector3(cx, (minY + maxY) * 0.5f, cz),
                new Vector3(sx, sy, sz), color, smoothness: 0.22f, metallic: 0f);

            // Architectural 0.55f dark-granite baseboard + warm stone wainscoting dado & chair-rail molding (Spec 024)
            if (minY <= 0.05f && sy >= 0.8f)
            {
                CreateBox("DarkGraniteBaseboard",
                    new Vector3(cx, 0.275f, cz),
                    new Vector3(sx + 0.10f, 0.55f, sz + 0.10f),
                    DarkGraniteBaseboard, smoothness: 0.72f, metallic: 0.06f);

                if (sy >= 2.4f)
                {
                    Color wainscot = Color.Lerp(color, new Color(0.84f, 0.80f, 0.73f), 0.52f);
                    CreateBox("WarmStoneWainscoting",
                        new Vector3(cx, 1.12f, cz),
                        new Vector3(sx + 0.06f, 1.14f, sz + 0.06f),
                        wainscot, smoothness: 0.36f, metallic: 0f);
                    CreateBox("WainscotChairRail",
                        new Vector3(cx, 1.74f, cz),
                        new Vector3(sx + 0.14f, 0.12f, sz + 0.14f),
                        new Color(0.90f, 0.88f, 0.84f), smoothness: 0.58f, metallic: 0.04f);
                }
            }
        }

        private GameObject CreateFloorBox(
            string name,
            Vector3 pos,
            Vector3 scale,
            Color baseColor,
            Color lightTint,
            float smoothness = 0.68f,
            float tileScale = 0.55f,
            float ceilingStripIntensity = 0.66f,
            Color? groutColor = null,
            int surfaceMode = 0,
            Color? secondaryColor = null,
            float skylightPoolStrength = 0.42f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(_mallRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = scale;
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            if (surfaceMode == 1) TerrazzoMaterialsUsed = true;
            else if (surfaceMode == 2) WoodPlankMaterialsUsed = true;

            Shader shader = _floorShader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);

            if (_floorShader != null)
            {
                if (mat.HasProperty("_LightTint")) mat.SetColor("_LightTint", lightTint);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Min(smoothness, surfaceMode == 1 ? 0.80f : 0.74f));
                if (mat.HasProperty("_TileScale")) mat.SetFloat("_TileScale", tileScale);
                if (mat.HasProperty("_GroutWidth")) mat.SetFloat("_GroutWidth", 0.022f);
                if (mat.HasProperty("_BevelWidth")) mat.SetFloat("_BevelWidth", 0.13f);
                if (mat.HasProperty("_CornerRadius")) mat.SetFloat("_CornerRadius", 0.06f);
                if (mat.HasProperty("_ExtrudeDepth")) mat.SetFloat("_ExtrudeDepth", 0.05f);
                if (mat.HasProperty("_BevelStrength")) mat.SetFloat("_BevelStrength", 0.65f);
                if (mat.HasProperty("_FresnelStrength")) mat.SetFloat("_FresnelStrength", 0.33f);
                if (mat.HasProperty("_CeilingStripIntensity")) mat.SetFloat("_CeilingStripIntensity", Mathf.Min(ceilingStripIntensity, 0.74f));
                if (mat.HasProperty("_StripSpacing")) mat.SetFloat("_StripSpacing", 11.5f);
                if (mat.HasProperty("_AtriumHalfSize")) mat.SetFloat("_AtriumHalfSize", WellHalf);
                if (mat.HasProperty("_SurfaceMode")) mat.SetFloat("_SurfaceMode", (float)surfaceMode);
                float biomePoolMult = BiomeType == MallBiomeType.ClassicMall ? 1.0f : (BiomeType == MallBiomeType.BlackFriday ? 0.55f : 0.38f);
                if (mat.HasProperty("_SkylightPoolStrength")) mat.SetFloat("_SkylightPoolStrength", skylightPoolStrength * biomePoolMult);
                if (secondaryColor.HasValue && mat.HasProperty("_SecondaryColor")) mat.SetColor("_SecondaryColor", secondaryColor.Value);
                if (groutColor.HasValue && mat.HasProperty("_GroutColor")) mat.SetColor("_GroutColor", groutColor.Value);
            }
            else
            {
                // Fallback to medium-gloss URP Lit floor parameters
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", Mathf.Min(smoothness, 0.72f));
                if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.04f);
            }

            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = pos.y > 1.0f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        private GameObject CreateBox(string name, Vector3 pos, Vector3 scale, Color color, float emissiveStrength = 0f, float smoothness = 0.25f, float metallic = 0f)
        {
            float maxDim = Mathf.Max(scale.x, Mathf.Max(scale.y, scale.z));
            bool useBevel = maxDim <= 18f;
            GameObject go;
            MeshRenderer mr;
            if (useBevel)
            {
                go = new GameObject(name);
                go.transform.SetParent(_mallRoot.transform, false);
                go.transform.position = pos;
                go.transform.localScale = scale;
                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = ProceduralBevelMesh.GetMesh(BevelStyle.Tight);
                mr = go.AddComponent<MeshRenderer>();
            }
            else
            {
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = name;
                go.transform.SetParent(_mallRoot.transform, false);
                go.transform.position = pos;
                go.transform.localScale = scale;
                var col = go.GetComponent<Collider>();
                if (col != null) Destroy(col);
                mr = go.GetComponent<MeshRenderer>();
            }

            mr.sharedMaterial = CreateArchitecturalMaterial(color, emissiveStrength, smoothness, metallic);
            mr.shadowCastingMode = emissiveStrength < 1.1f
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        public Vector2 ResolveWallsXZ(float x, float z, float radius, float currentY = 0f)
        {
            return ResolveWallsXZ(x, z, radius, currentY, false, false, out _, out _);
        }

        /// <summary>
        /// Player & Segway wall resolution enforcing ALL mall walls, permanent one-way exterior
        /// door threshold blockers, AND authoritative walkable interior containment so exiting
        /// the playable mall is mathematically impossible across every corner, doorway, or Segway dismount!
        /// </summary>
        public Vector2 ResolvePlayerWallsXZ(float x, float z, float radius, float currentY = 0f, Vector2? lastValidXZ = null)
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

            // 2. Authoritative Walkable-Region Containment (100% impossible to leave playable mall interior!)
            return ClampPlayerToWalkableInterior(x, z, radius, currentY, lastValidXZ, ControlRoomAccessOpen);
        }

        private bool IsRawPointInsideWalkableUnion(float x, float z, bool includeControlRoom)
        {
            for (int i = 0; i < WalkableRectZones.Count; i++)
            {
                var r = WalkableRectZones[i];
                if (x >= r.xMin && x <= r.xMax && z >= r.yMin && z <= r.yMax)
                    return true;
            }
            for (int r = 0; r < Rotundas.Count; r++)
            {
                var rot = Rotundas[r];
                float dx = x - rot.Center.x;
                float dz = z - rot.Center.z;
                float rad = Mathf.Max(2f, rot.Radius - 0.35f);
                if (dx * dx + dz * dz <= rad * rad)
                    return true;
            }
            if (includeControlRoom)
            {
                if (x >= ControlRoomWalkableZone.xMin && x <= ControlRoomWalkableZone.xMax &&
                    z >= ControlRoomWalkableZone.yMin && z <= ControlRoomWalkableZone.yMax)
                    return true;
                if (x >= ControlRoomThresholdZone.xMin && x <= ControlRoomThresholdZone.xMax &&
                    z >= ControlRoomThresholdZone.yMin && z <= ControlRoomThresholdZone.yMax)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Authoritative playable interior containment check across Grand Court, corridors, circular rotundas,
        /// all inline store footprints (incl. L-wings & recessed entries), bathrooms, vending nooks, side Anchors,
        /// Food Courts, and the attached Control Room (when open/in lobby).
        /// Uses Minkowski-inset union sampling when margin > 0 so internal seams have zero false dead-zones
        /// while every exterior wall & open glass-door threshold is mathematically airtight!
        /// </summary>
        public bool IsInsidePlayableMall(float x, float z, float margin = 0f, bool includeControlRoom = false)
        {
            float maxIndoor = HalfExtent - 1.5f - Mathf.Max(0f, margin);
            if (Mathf.Abs(x) > maxIndoor || Mathf.Abs(z) > maxIndoor)
                return false;

            // Strict exterior glass door threshold guard
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);
                float relX = x - door.DoorCenter.x;
                float relZ = z - door.DoorCenter.z;
                float lat = Mathf.Abs(relX * tangent.x + relZ * tangent.z);
                if (lat <= door.DoorWidth * 0.5f + 4.0f)
                {
                    float outProj = relX * outward.x + relZ * outward.z;
                    if (outProj > -0.85f - Mathf.Max(0f, margin))
                        return false;
                }
            }

            if (!IsRawPointInsideWalkableUnion(x, z, includeControlRoom))
                return false;

            if (margin <= 0.001f)
                return true;

            float dDiag = margin * 0.70710678f;
            return IsRawPointInsideWalkableUnion(x + margin, z, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x - margin, z, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x, z + margin, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x, z - margin, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x + dDiag, z + dDiag, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x - dDiag, z + dDiag, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x + dDiag, z - dDiag, includeControlRoom)
                && IsRawPointInsideWalkableUnion(x - dDiag, z - dDiag, includeControlRoom);
        }

        /// <summary>
        /// Guarantees that any player/Segway coordinate after movement, slide, hop, knockback, or dismount
        /// is strictly inside the playable mall interior. Projects any edge-case leak back to the nearest
        /// valid interior point (or lastValidXZ).
        /// </summary>
        public Vector2 ClampPlayerToWalkableInterior(
            float x,
            float z,
            float playerRadius,
            float currentY = 0f,
            Vector2? lastValidXZ = null,
            bool? includeControlRoomOverride = null)
        {
            bool includeCR = includeControlRoomOverride.HasValue ? includeControlRoomOverride.Value : ControlRoomAccessOpen;
            float inset = Mathf.Clamp(playerRadius * 0.75f, 0.20f, 0.50f);

            // 1. Explicit mathematical one-way clamp at every exterior glass entrance door
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 outward = -door.InwardNormal;
                Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);
                float relX = x - door.DoorCenter.x;
                float relZ = z - door.DoorCenter.z;
                float lat = Mathf.Abs(relX * tangent.x + relZ * tangent.z);
                if (lat <= door.DoorWidth * 0.5f + 3.5f)
                {
                    float outProj = relX * outward.x + relZ * outward.z;
                    float maxAllowedOut = -0.85f - playerRadius;
                    if (outProj > maxAllowedOut)
                    {
                        float pushBack = outProj - maxAllowedOut;
                        x -= outward.x * pushBack;
                        z -= outward.z * pushBack;
                    }
                }
            }

            float maxIndoor = HalfExtent - 1.5f - playerRadius;
            x = Mathf.Clamp(x, -maxIndoor, maxIndoor);
            z = Mathf.Clamp(z, -maxIndoor, maxIndoor);

            // 2. Floor 2 walkways / escalators check
            if (currentY >= Floor2Y - 2.0f && IsWalkableOnFloor2(x, z))
            {
                return new Vector2(x, z);
            }

            // 3. Fast path: already strictly inside the authoritative playable union!
            if (IsInsidePlayableMall(x, z, inset, includeCR))
            {
                return new Vector2(x, z);
            }

            // 4. Project to the nearest valid interior point across all walkable rects, rotundas, & (if open) Control Room
            float bestDistSq = float.MaxValue;
            Vector2 bestPt = lastValidXZ.HasValue ? lastValidXZ.Value : new Vector2(0f, 7.5f);
            bool found = false;

            for (int i = 0; i < WalkableRectZones.Count; i++)
            {
                var r = WalkableRectZones[i];
                float minX = r.xMin + inset;
                float maxX = r.xMax - inset;
                float minZ = r.yMin + inset;
                float maxZ = r.yMax - inset;
                if (minX > maxX) { float m = (r.xMin + r.xMax) * 0.5f; minX = maxX = m; }
                if (minZ > maxZ) { float m = (r.yMin + r.yMax) * 0.5f; minZ = maxZ = m; }
                float cx = Mathf.Clamp(x, minX, maxX);
                float cz = Mathf.Clamp(z, minZ, maxZ);
                float dx = x - cx, dz = z - cz;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestPt = new Vector2(cx, cz);
                    found = true;
                }
            }

            for (int r = 0; r < Rotundas.Count; r++)
            {
                var rot = Rotundas[r];
                float dx = x - rot.Center.x;
                float dz = z - rot.Center.z;
                float maxR = Mathf.Max(2f, rot.Radius - 0.45f - inset);
                float dSqCenter = dx * dx + dz * dz;
                float cx, cz;
                if (dSqCenter <= maxR * maxR)
                {
                    cx = x; cz = z;
                }
                else
                {
                    float d = Mathf.Sqrt(dSqCenter);
                    cx = rot.Center.x + (dx / d) * maxR;
                    cz = rot.Center.z + (dz / d) * maxR;
                }
                float pdx = x - cx, pdz = z - cz;
                float dSq = pdx * pdx + pdz * pdz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestPt = new Vector2(cx, cz);
                    found = true;
                }
            }

            if (includeCR)
            {
                Rect[] crZones = { ControlRoomWalkableZone, ControlRoomThresholdZone };
                for (int i = 0; i < crZones.Length; i++)
                {
                    var r = crZones[i];
                    float minX = r.xMin + inset;
                    float maxX = r.xMax - inset;
                    float minZ = r.yMin + inset;
                    float maxZ = r.yMax - inset;
                    if (minX > maxX) { float m = (r.xMin + r.xMax) * 0.5f; minX = maxX = m; }
                    if (minZ > maxZ) { float m = (r.yMin + r.yMax) * 0.5f; minZ = maxZ = m; }
                    float cx = Mathf.Clamp(x, minX, maxX);
                    float cz = Mathf.Clamp(z, minZ, maxZ);
                    float dx = x - cx, dz = z - cz;
                    float dSq = dx * dx + dz * dz;
                    if (dSq < bestDistSq)
                    {
                        bestDistSq = dSq;
                        bestPt = new Vector2(cx, cz);
                        found = true;
                    }
                }
            }

            if (found && IsInsidePlayableMall(bestPt.x, bestPt.y, 0f, includeCR))
            {
                return bestPt;
            }
            if (lastValidXZ.HasValue && IsInsidePlayableMall(lastValidXZ.Value.x, lastValidXZ.Value.y, 0f, includeCR))
            {
                return lastValidXZ.Value;
            }
            return new Vector2(0f, 7.5f);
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
            // Seamless curved 2F ring balcony support around every CircularRotunda!
            if (currentY + 1.35f >= Floor2Y && bestY < Floor2Y)
            {
                for (int r = 0; r < Rotundas.Count; r++)
                {
                    var rot = Rotundas[r];
                    float dx = x - rot.Center.x;
                    float dz = z - rot.Center.z;
                    float dSq = dx * dx + dz * dz;
                    float innerR = Mathf.Max(2f, rot.InnerWellRadius - 0.15f);
                    float outerR = rot.Radius + 0.65f;
                    if (dSq >= innerR * innerR && dSq <= outerR * outerR)
                    {
                        bestY = Floor2Y;
                        normal = Vector3.up;
                        break;
                    }
                }
            }
            return bestY;
        }

        public bool IsWalkableOnFloor2(float x, float z)
        {
            for (int i = 0; i < Ramps.Count; i++)
            {
                var rp = Ramps[i];
                if (rp.AscendDir >= 0) continue;
                if (x >= rp.MinX && x <= rp.MaxX && z >= rp.MinZ && z <= rp.MaxZ)
                    return true;
            }
            for (int r = 0; r < Rotundas.Count; r++)
            {
                var rot = Rotundas[r];
                float dx = x - rot.Center.x;
                float dz = z - rot.Center.z;
                float dSq = dx * dx + dz * dz;
                float innerR = Mathf.Max(2f, rot.InnerWellRadius - 0.15f);
                float outerR = rot.Radius + 0.45f;
                if (dSq >= innerR * innerR && dSq <= outerR * outerR)
                    return true;
            }
            return false;
        }

        public bool IsPointInFoodCourt(Vector3 pos, float margin = 0f, float yTolerance = 1.8f)
        {
            for (int i = 0; i < FoodCourts.Count; i++)
            {
                var fc = FoodCourts[i];
                if (Mathf.Abs(pos.y - fc.FloorY) > yTolerance) continue;
                if (fc.IsCircular)
                {
                    float dx = pos.x - fc.Center.x;
                    float dz = pos.z - fc.Center.z;
                    float rad = fc.Radius + margin;
                    if (dx * dx + dz * dz <= rad * rad) return true;
                }
                else if (pos.x >= fc.BoundsXZ.xMin - margin && pos.x <= fc.BoundsXZ.xMax + margin &&
                         pos.z >= fc.BoundsXZ.yMin - margin && pos.z <= fc.BoundsXZ.yMax + margin)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryGetFoodCourtAt(Vector3 pos, out FoodCourtZone zone, float yTolerance = 1.8f)
        {
            for (int i = 0; i < FoodCourts.Count; i++)
            {
                var fc = FoodCourts[i];
                if (Mathf.Abs(pos.y - fc.FloorY) > yTolerance) continue;
                if (fc.IsCircular)
                {
                    float dx = pos.x - fc.Center.x;
                    float dz = pos.z - fc.Center.z;
                    if (dx * dx + dz * dz <= fc.Radius * fc.Radius)
                    {
                        zone = fc;
                        return true;
                    }
                }
                else if (pos.x >= fc.BoundsXZ.xMin && pos.x <= fc.BoundsXZ.xMax &&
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
            float t = 0.85f, h = 9.8f;
            float midX = (minX + maxX) * 0.5f, midZ = (minZ + maxZ) * 0.5f;
            float spanX = maxX - minX, spanZ = maxZ - minZ;
            Rect boundsXZ = new Rect(minX, minZ, spanX, spanZ);
            InteriorZones.Add(boundsXZ);
            var fcFrame = StoreFrame.FromSlot(minX, maxX, minZ, maxZ, doorSide);
            AddFrameWalkableRect(fcFrame, -fcFrame.SpanU * 0.5f + t, fcFrame.SpanU * 0.5f - t, -0.6f, fcFrame.SpanV - t);
            AddFrameVoidBackCap(fcFrame, -fcFrame.SpanU * 0.5f - 0.5f, fcFrame.SpanU * 0.5f + 0.5f, fcFrame.SpanV + 0.45f, h + 3f);
            AddFrameVoidSideCaps(fcFrame, fcFrame.SpanU * 0.5f + 0.45f, 0f, fcFrame.SpanV + 0.5f, h + 3f);
            const string fcStoreId = "foodcourt_1f";

            Color wallCol = new Color(0.86f, 0.82f, 0.76f);
            Color diningFloorCol = new Color(0.84f, 0.72f, 0.54f);
            Color diningGroutCol = new Color(0.42f, 0.34f, 0.25f);
            Color foodSignGreen = new Color(0.24f, 0.92f, 0.46f);
            Color foodSignAmber = new Color(1.00f, 0.76f, 0.26f);

            CreateFloorBox("FoodCourt1F_Floor",
                new Vector3(midX, 0.035f, midZ),
                new Vector3(spanX - 0.5f, 0.05f, spanZ - 0.5f),
                diningFloorCol, WarmWhiteLightColor, smoothness: 0.68f, tileScale: 0.72f, ceilingStripIntensity: 0.64f, groutColor: diningGroutCol);

            CreateStorePointLight("FoodCourt1F_WarmLight", new Vector3(midX, 6.4f, midZ), WarmWhiteLightColor, range: 28f, intensity: 2.45f);
            BuildStoreCeilingLightStrips(minX + t + 0.30f, maxX - t - 0.30f, minZ + t + 0.30f, maxZ - t - 0.30f, h - 0.20f, WarmWhiteLightColor, isAnchor: false, occluderStoreId: fcStoreId, occluderBoundsXZ: boundsXZ);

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

            int foodCount = rng.Next(5, 7);
            var foodPositions = new List<Vector3>(foodCount);
            float innerW = (doorAlongZ ? spanZ : spanX) - 2f * t;
            float frontEdge = doorSide == 0 ? (minX + t) : (doorSide == 1 ? (maxX - t) : (doorSide == 2 ? (minZ + t) : (maxZ - t)));
            float backEdge  = doorSide == 0 ? (maxX - t) : (doorSide == 1 ? (minX + t) : (doorSide == 2 ? (maxZ - t) : (minZ + t)));

            Vector2[] layout =
            {
                new Vector2(-0.27f, 0.25f), new Vector2( 0.27f, 0.25f),
                new Vector2(-0.27f, 0.54f), new Vector2( 0.27f, 0.54f),
                new Vector2(-0.14f, 0.77f), new Vector2( 0.18f, 0.77f)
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
                IsCircular = false,
                FoodPositions = foodPositions
            });
        }

        private void BuildFloor2BalconyFoodCourt(System.Random rng)
        {
            // Place on either East or West 2F upper mezzanine terrace, completely clear of outer-edge escalators & 2F kiosks!
            // Upgraded with 3 themed fast-food stalls (counters, cash registers, tray stacks, sneeze-guards, enterable
            // employee kitchens with sizzling grills/hoods/fridges/fryers) + finite food healing pickups ON counters
            // + chaotic physics bistro tables, chairs & swinging-lid garbage cans! (STRICTLY 0 chests / 0 shrines!)
            bool eastTerrace = rng.Next(0, 2) == 0;
            float minX = eastTerrace ? (WellHalf + 1.0f) : -(MezOuter - 0.6f);
            float maxX = eastTerrace ? (MezOuter - 0.6f) : -(WellHalf + 1.0f);
            float minZ = eastTerrace ? -13.5f : -16.8f;
            float maxZ = eastTerrace ? 16.8f : 13.5f;
            float midX = (minX + maxX) * 0.5f;
            float midZ = (minZ + maxZ) * 0.5f;
            float spanX = maxX - minX;
            float spanZ = maxZ - minZ;

            Color terraceFloorCol = new Color(0.84f, 0.73f, 0.56f);
            Color terraceGroutCol = new Color(0.42f, 0.34f, 0.25f);
            Color foodSignGreen = new Color(0.24f, 0.92f, 0.46f);
            Color foodSignAmber = new Color(1.00f, 0.76f, 0.26f);

            var floorGo = CreateFloorBox("FoodCourt2F_TerraceFloor",
                new Vector3(midX, Floor2Y + 0.03f, midZ),
                new Vector3(spanX, 0.05f, spanZ),
                terraceFloorCol, WarmWhiteLightColor, smoothness: 0.68f, tileScale: 0.72f, ceilingStripIntensity: 0.62f, groutColor: terraceGroutCol);
            var fMr = floorGo.GetComponent<MeshRenderer>();
            if (fMr != null)
            {
                var grp = new OccluderGroup { Label = "FoodCourt2F_TerraceFloor", IsEscalator = false, WorldBounds = new Bounds(new Vector3(midX, Floor2Y + 0.03f, midZ), new Vector3(spanX, 0.2f, spanZ)) };
                grp.Renderers.Add(fMr);
                UpperFloorOccluders.Add(grp);
            }

            CreateStorePointLight("FoodCourt2F_WarmLight", new Vector3(midX, Floor2Y + 5.2f, midZ), WarmWhiteLightColor, range: 26f, intensity: 2.35f);

            float outerX = eastTerrace ? (maxX - 0.22f) : (minX + 0.22f);
            RegisterUpperOccluderBox("FoodCourtSign2F", new Vector3(outerX, Floor2Y + 4.3f, midZ), new Vector3(0.38f, 0.86f, spanZ - 1.4f), foodSignGreen, 1.05f);
            RegisterUpperOccluderBox("FoodCourtTrim2F", new Vector3(outerX, Floor2Y + 3.74f, midZ), new Vector3(0.40f, 0.20f, spanZ - 1.2f), foodSignAmber, 0.85f);
            RegisterUpperOccluderBox("FoodCourtPergolaBar2F", new Vector3(midX, Floor2Y + 4.75f, midZ), new Vector3(0.30f, 0.18f, spanZ - 1.6f), WarmWhiteLightColor, 1.35f);

            // Build 3 themed fast-food stalls along the outer back edge of the 2F terrace with enterable employee kitchens!
            // Face direction points inward toward the atrium well (-X for East terrace, +X for West terrace)
            Vector3 faceInward = eastTerrace ? Vector3.left : Vector3.right;
            float stallBackX = eastTerrace ? (maxX - 0.45f) : (minX + 0.45f);
            var foodPositions = new List<Vector3>(6);

            int[] terraceStallIdx = { 0, 1, 4 }; // BURGER BLAST, SLICE KING, PRETZEL HUT
            float stallSpacing = (spanZ - 2.0f) / 3f;
            for (int s = 0; s < 3; s++)
            {
                float sz = minZ + 1.0f + stallSpacing * (s + 0.5f);
                Vector3 backAnchor = new Vector3(stallBackX, Floor2Y, sz);
                BuildFastFoodVendorStall(
                    terraceStallIdx[s],
                    backAnchor,
                    faceInward,
                    stallWidth: Mathf.Min(5.8f, stallSpacing - 0.45f),
                    kitchenDepth: 3.1f,
                    foodPositions: foodPositions,
                    foodSlotsForStall: 2,
                    registerUpperOccluder: true);
            }

            // Fill the inner dining terrace lane with chaotic physics bistro tables, colorful chairs & trash cans!
            float diningX = eastTerrace ? (WellHalf + 3.35f) : -(WellHalf + 3.35f);
            Color[] chairCols = { new Color(0.95f, 0.26f, 0.24f), new Color(0.20f, 0.72f, 0.96f), new Color(1.00f, 0.78f, 0.16f), new Color(0.28f, 0.86f, 0.42f) };
            for (int t = 0; t < 3; t++)
            {
                float tz = Mathf.Lerp(minZ + 3.2f, maxZ - 3.2f, t / 2f);
                Vector3 tPos = new Vector3(diningX, Floor2Y, tz);
                SpawnPhysicsProp(PhysicsPropKind.Table, tPos, (t * 27f), new Color(0.94f, 0.88f, 0.78f));
                // 3 colorful chairs tucked around each 2F terrace table
                SpawnPhysicsProp(PhysicsPropKind.Chair, tPos + new Vector3(0f, 0f, 1.15f), 180f, chairCols[(t * 2) % chairCols.Length]);
                SpawnPhysicsProp(PhysicsPropKind.Chair, tPos + new Vector3(0f, 0f, -1.15f), 0f, chairCols[(t * 2 + 1) % chairCols.Length]);
                SpawnPhysicsProp(PhysicsPropKind.Chair, tPos + new Vector3(eastTerrace ? -1.05f : 1.05f, 0f, 0.1f), eastTerrace ? 90f : -90f, chairCols[(t + 3) % chairCols.Length]);
            }
            // 2 swinging-lid mall garbage cans at the north/south ends of the 2F dining terrace
            SpawnPhysicsProp(PhysicsPropKind.TrashCan, new Vector3(diningX, Floor2Y, minZ + 1.25f), 0f, new Color(0.26f, 0.52f, 0.76f));
            SpawnPhysicsProp(PhysicsPropKind.TrashCan, new Vector3(diningX, Floor2Y, maxZ - 1.25f), 180f, new Color(0.26f, 0.52f, 0.76f));

            FoodCourts.Add(new FoodCourtZone
            {
                ZoneName = eastTerrace ? "2F EAST TERRACE FOOD COURT" : "2F WEST TERRACE FOOD COURT",
                BoundsXZ = new Rect(minX, minZ, spanX, spanZ),
                FloorY = Floor2Y,
                IsCircular = false,
                FoodPositions = foodPositions
            });
        }

        private void BuildFoodCourtCounter(Vector3 baseCenter, Vector3 size, bool alongZ)
        {
            // Visual-only warm food service counter + stainless top + glowing menu board + KayKit restaurant CC0 props!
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

            var fcPropRoot = new GameObject("FoodCourtCC0Props").transform;
            fcPropRoot.SetParent(_mallRoot.transform, false);
            fcPropRoot.position = new Vector3(baseCenter.x, 0f, baseCenter.z);
            float yaw = alongZ ? 90f : 0f;
            TryPlaceCC0Prop("kitchencounter_straight_A", fcPropRoot, Vector3.zero, yaw, new Vector3(1.6f, 1.02f, 1.0f), counterBase, useRestaurantTex: true);
            TryPlaceCC0Prop("food_burger", fcPropRoot, new Vector3(0f, size.y + 0.10f, 0f), yaw, new Vector3(0.45f, 0.38f, 0.45f), new Color(0.88f, 0.54f, 0.20f), useRestaurantTex: true);
            Vector3 fridgeOff = alongZ ? new Vector3(0f, 0f, size.z * 0.40f) : new Vector3(size.x * 0.40f, 0f, 0f);
            TryPlaceCC0Prop("fridge_A", fcPropRoot, fridgeOff, yaw, new Vector3(1.10f, 2.10f, 0.95f), stainlessTop, useRestaurantTex: true);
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

        private void BuildGrandCourtCenterpiece()
        {
            switch (BiomeType)
            {
                case MallBiomeType.BlackFriday:
                    BuildGrandCourtChristmasTree();
                    break;
                case MallBiomeType.FloodedMall:
                    BuildGrandCourtFountain(isFlooded: true);
                    break;
                case MallBiomeType.BackroomsWing:
                    BuildGrandCourtBackroomsHub();
                    break;
                default:
                    BuildGrandCourtFountain(isFlooded: false);
                    break;
            }
        }

        private void BuildGrandCourtChristmasTree()
        {
            // Stage 2 Black Friday Centerpiece: Giant glowing Christmas tree inside a hoppable 0.85u base rim!
            const float half = 5.0f;
            const float rimT = 0.72f;
            const float rimH = 0.85f;
            float innerHalf = half - rimT;

            Color festiveRed = new Color(0.78f, 0.12f, 0.16f);
            Color festiveGold = new Color(0.96f, 0.78f, 0.18f);
            Color pineDark = new Color(0.08f, 0.36f, 0.18f);
            Color pineMid = new Color(0.12f, 0.48f, 0.22f);
            Color trunkBrown = new Color(0.38f, 0.22f, 0.11f);

            // Exact same hoppable 0.85u low obstacle base rim so players can vault cleanly over!
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = innerHalf, MaxZ = half, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = -half, MaxZ = -innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = innerHalf, MaxX = half, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = -innerHalf, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -0.85f, MaxX = 0.85f, MinZ = -0.85f, MaxZ = 0.85f, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });

            float rimMid = half - rimT * 0.5f;
            CreateBox("TreeRimN", new Vector3(0f, rimH * 0.5f, rimMid), new Vector3(half * 2f, rimH, rimT), festiveRed, smoothness: 0.45f);
            CreateBox("TreeRimS", new Vector3(0f, rimH * 0.5f, -rimMid), new Vector3(half * 2f, rimH, rimT), festiveRed, smoothness: 0.45f);
            CreateBox("TreeRimE", new Vector3(rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), festiveRed, smoothness: 0.45f);
            CreateBox("TreeRimW", new Vector3(-rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), festiveRed, smoothness: 0.45f);

            float capY = rimH - 0.03f;
            CreateBox("TreeCapN", new Vector3(0f, capY, rimMid), new Vector3(half * 2f + 0.16f, 0.08f, rimT + 0.16f), festiveGold, 0.35f, smoothness: 0.72f, metallic: 0.55f);
            CreateBox("TreeCapS", new Vector3(0f, capY, -rimMid), new Vector3(half * 2f + 0.16f, 0.08f, rimT + 0.16f), festiveGold, 0.35f, smoothness: 0.72f, metallic: 0.55f);
            CreateBox("TreeCapE", new Vector3(rimMid, capY, 0f), new Vector3(rimT + 0.16f, 0.08f, innerHalf * 2f + 0.16f), festiveGold, 0.35f, smoothness: 0.72f, metallic: 0.55f);
            CreateBox("TreeCapW", new Vector3(-rimMid, capY, 0f), new Vector3(rimT + 0.16f, 0.08f, innerHalf * 2f + 0.16f), festiveGold, 0.35f, smoothness: 0.72f, metallic: 0.55f);

            // Velvet red tree skirt floor & smooth cylindrical trunk
            CreateOrganicPart("TreeSkirtFloor", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 0.11f, 0f), new Vector3(innerHalf * 2f - 0.12f, 0.12f, innerHalf * 2f - 0.12f), new Color(0.56f, 0.08f, 0.12f), smoothness: 0.35f, worldSpace: true);
            CreateOrganicPart("TreeTrunk", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 1.45f, 0f), new Vector3(1.55f, 2.7f, 1.55f), trunkBrown, smoothness: 0.25f, worldSpace: true);

            // Smooth sculpted layered evergreen foliage boughs rising ~13.8u tall in the Grand Court atrium!
            float[] tierWidths = { 7.6f, 6.3f, 5.1f, 3.9f, 2.7f, 1.55f };
            float[] tierYs     = { 2.5f, 4.35f, 6.2f, 8.05f, 9.85f, 11.55f };
            Color[] bulbPalette =
            {
                new Color(1.00f, 0.24f, 0.24f),
                new Color(1.00f, 0.84f, 0.18f),
                new Color(0.22f, 0.88f, 1.00f),
                new Color(0.32f, 0.96f, 0.42f)
            };
            for (int t = 0; t < tierWidths.Length; t++)
            {
                float w = tierWidths[t];
                float y = tierYs[t];
                Color boughCol = (t % 2 == 0) ? pineDark : pineMid;
                // Smooth core evergreen tier + plush overlapping ring of sculpted spherical pine boughs
                CreateOrganicPart($"ChristmasTreeTierCore_{t}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, y, 0f), new Vector3(w * 0.78f, 1.85f, w * 0.78f), boughCol, smoothness: 0.20f, worldSpace: true);
                int boughCount = Mathf.Max(6, 12 - t);
                float boughRingR = w * 0.34f;
                float boughDia = Mathf.Clamp(w * 0.36f, 0.95f, 2.25f);
                for (int b = 0; b < boughCount; b++)
                {
                    float ang = (b / (float)boughCount) * Mathf.PI * 2f + t * 0.38f;
                    Vector3 bp = new Vector3(Mathf.Cos(ang) * boughRingR, y - 0.14f, Mathf.Sin(ang) * boughRingR);
                    CreateOrganicPart($"TreeBough_{t}_{b}", OrganicMeshKind.Sphere, _mallRoot.transform, bp, new Vector3(boughDia, boughDia * 0.78f, boughDia), (b % 2 == 0) ? boughCol : pineMid, smoothness: 0.22f, worldSpace: true);
                }

                // Gleaming brushed-brass garland ring hugging each sculpted evergreen tier
                CreateOrganicPart($"TreeGarland_{t}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, y - 0.48f, 0f), new Vector3(w * 0.96f, 0.14f, w * 0.96f), festiveGold, emissiveStrength: 0.32f, smoothness: 0.84f, metallic: 0.86f, worldSpace: true);

                // Smooth spherical twinkling ornaments spaced smoothly around every tier
                int ornCount = Mathf.Max(4, 8 - t);
                float ornRad = w * 0.48f + 0.18f;
                for (int side = 0; side < ornCount; side++)
                {
                    float a = (side / (float)ornCount) * Mathf.PI * 2f + t * 0.45f;
                    float bx = Mathf.Cos(a) * ornRad;
                    float bz = Mathf.Sin(a) * ornRad;
                    Color bc = bulbPalette[(t + side) % bulbPalette.Length];
                    var bulb = CreateOrganicPart($"TreeBulb_{t}_{side}", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(bx, y - 0.18f, bz), Vector3.one * 0.48f, bc, emissiveStrength: 1.65f, smoothness: 0.88f, worldSpace: true);
                    var mr = bulb.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        _stringLightRenderers.Add(mr);
                        _stringLightBaseColors.Add(bc);
                    }
                }
            }

            // Smooth golden apical cone + radiant sculpted golden Christmas Star topper
            CreateOrganicPart("TreeApexPuff", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(0f, 12.55f, 0f), new Vector3(1.15f, 1.35f, 1.15f), pineMid, smoothness: 0.22f, worldSpace: true);
            CreateOrganicPart("TreeStarCore", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(0f, 13.45f, 0f), new Vector3(1.10f, 1.10f, 1.10f), festiveGold, emissiveStrength: 2.2f, smoothness: 0.90f, worldSpace: true);
            CreateOrganicPart("TreeStarRayH", OrganicMeshKind.Capsule, _mallRoot.transform, new Vector3(0f, 13.45f, 0f), new Vector3(0.40f, 2.35f, 0.40f), festiveGold, Quaternion.Euler(0f, 0f, 90f), emissiveStrength: 2.2f, smoothness: 0.90f, worldSpace: true);
            CreateOrganicPart("TreeStarRayV", OrganicMeshKind.Capsule, _mallRoot.transform, new Vector3(0f, 13.45f, 0f), new Vector3(0.40f, 2.35f, 0.40f), festiveGold, Quaternion.identity, emissiveStrength: 2.2f, smoothness: 0.90f, worldSpace: true);

            // Giant wrapped Black Friday gift boxes nestled inside the rim
            Vector3[] giftOffs = { new Vector3(-2.3f, 0.62f, 2.1f), new Vector3(2.2f, 0.56f, 2.2f), new Vector3(-2.1f, 0.58f, -2.2f), new Vector3(2.3f, 0.65f, -2.0f) };
            Color[] giftCols = { festiveRed, new Color(0.18f, 0.62f, 0.96f), festiveGold, new Color(0.24f, 0.78f, 0.36f) };
            for (int g = 0; g < giftOffs.Length; g++)
            {
                CreateBox($"TreeGiftBox_{g}", giftOffs[g], new Vector3(1.25f, 1.05f, 1.25f), giftCols[g], smoothness: 0.45f);
                CreateBox($"TreeGiftRibbon_{g}", giftOffs[g] + new Vector3(0f, 0.04f, 0f), new Vector3(1.30f, 1.08f, 0.22f), festiveGold, 0.45f);
            }

            CreateStorePointLight("ChristmasTreeGlow", new Vector3(0f, 8.8f, 0f), new Color(1.00f, 0.86f, 0.54f), range: 46f, intensity: 3.1f);
        }

        private void BuildGrandCourtBackroomsHub()
        {
            // Stage 4 Backrooms Wing Centerpiece: Humming sodium-yellow industrial HVAC pylon inside hoppable 0.85u curb!
            const float half = 5.0f;
            const float rimT = 0.72f;
            const float rimH = 0.85f;
            float innerHalf = half - rimT;

            Color curbConcrete = new Color(0.46f, 0.44f, 0.34f);
            Color sodiumYellow = new Color(1.00f, 0.88f, 0.36f);
            Color ductSteel = new Color(0.40f, 0.42f, 0.44f);

            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = innerHalf, MaxZ = half, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = -half, MaxZ = -innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = innerHalf, MaxX = half, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = -innerHalf, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -1.2f, MaxX = 1.2f, MinZ = -1.2f, MaxZ = 1.2f, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });

            float rimMid = half - rimT * 0.5f;
            CreateBox("BackroomsHubRimN", new Vector3(0f, rimH * 0.5f, rimMid), new Vector3(half * 2f, rimH, rimT), curbConcrete);
            CreateBox("BackroomsHubRimS", new Vector3(0f, rimH * 0.5f, -rimMid), new Vector3(half * 2f, rimH, rimT), curbConcrete);
            CreateBox("BackroomsHubRimE", new Vector3(rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), curbConcrete);
            CreateBox("BackroomsHubRimW", new Vector3(-rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), curbConcrete);

            float capY = rimH - 0.03f;
            CreateBox("BackroomsHazardCapN", new Vector3(0f, capY, rimMid), new Vector3(half * 2f + 0.14f, 0.08f, rimT + 0.14f), HazardAmberColor, 0.45f);
            CreateBox("BackroomsHazardCapS", new Vector3(0f, capY, -rimMid), new Vector3(half * 2f + 0.14f, 0.08f, rimT + 0.14f), HazardAmberColor, 0.45f);

            // Grated concrete pit floor + central buzzing fluorescent utility column
            CreateBox("BackroomsHubPit", new Vector3(0f, 0.08f, 0f), new Vector3(innerHalf * 2f, 0.08f, innerHalf * 2f), new Color(0.24f, 0.23f, 0.18f));
            CreateBox("BackroomsCorePylon", new Vector3(0f, 6.8f, 0f), new Vector3(2.4f, 13.6f, 2.4f), ductSteel, smoothness: 0.45f, metallic: 0.78f);
            CreateBox("BackroomsCoreLampA", new Vector3(0f, 5.2f, 1.28f), new Vector3(1.6f, 4.2f, 0.12f), sodiumYellow, 1.55f);
            CreateBox("BackroomsCoreLampB", new Vector3(0f, 5.2f, -1.28f), new Vector3(1.6f, 4.2f, 0.12f), sodiumYellow, 1.55f);
            CreateBox("BackroomsCoreLampC", new Vector3(1.28f, 5.2f, 0f), new Vector3(0.12f, 4.2f, 1.6f), sodiumYellow, 1.55f);
            CreateBox("BackroomsCoreLampD", new Vector3(-1.28f, 5.2f, 0f), new Vector3(0.12f, 4.2f, 1.6f), sodiumYellow, 1.55f);
            CreateStorePointLight("BackroomsCoreSodium", new Vector3(0f, 7.5f, 0f), sodiumYellow, range: 44f, intensity: 2.6f);
        }

        private void BuildStageExitDoor()
        {
            // Heavy illuminated steel Stage Exit Bulkhead on the Grand Court North-West perimeter wall!
            // Separate from all 4 exterior zombie-flood glass doors AND from the SE Control Room PATROL door,
            // reachable in all 3 procedural mall layouts (LongSpine, HMall, AsymCross)!
            float doorX = -Mathf.Clamp(WingHalfW + 11.5f, WingHalfW + 8.5f, MezOuter - 9.0f);
            float doorZ = MezOuter - 0.35f;
            StageExitDoorPos = new Vector3(doorX, 0f, doorZ);
            StageExitDoorNormal = Vector3.back;

            var root = new GameObject("StageExitBulkheadDoor").transform;
            root.SetParent(_mallRoot.transform, false);
            root.position = StageExitDoorPos;
            // Local +Z faces South (inward into Grand Court)
            root.rotation = Quaternion.LookRotation(StageExitDoorNormal, Vector3.up);

            Color armorSteel = new Color(0.24f, 0.27f, 0.32f);
            Color leafSteel = new Color(0.36f, 0.40f, 0.46f);
            Color trimGold = new Color(0.98f, 0.80f, 0.18f);
            Color exitGreen = new Color(0.22f, 0.96f, 0.44f);

            // Outer heavy steel bulkhead surround frame (5.4u wide x 5.0u tall)
            CreateLocalBox("ExitFrameL", root, new Vector3(-2.65f, 2.5f, 0.18f), new Vector3(0.55f, 5.0f, 0.72f), armorSteel, 0f, 0.60f, 0.84f);
            CreateLocalBox("ExitFrameR", root, new Vector3(2.65f, 2.5f, 0.18f), new Vector3(0.55f, 5.0f, 0.72f), armorSteel, 0f, 0.60f, 0.84f);
            CreateLocalBox("ExitHeader", root, new Vector3(0f, 5.15f, 0.22f), new Vector3(5.95f, 0.72f, 0.82f), armorSteel, 0f, 0.60f, 0.84f);

            // Diagonal hazard trim bars flanking the steel jambs
            CreateLocalBox("ExitHazardL", root, new Vector3(-2.65f, 1.55f, 0.56f), new Vector3(0.42f, 2.6f, 0.08f), trimGold, 0.55f);
            CreateLocalBox("ExitHazardR", root, new Vector3(2.65f, 1.55f, 0.56f), new Vector3(0.42f, 2.6f, 0.08f), trimGold, 0.55f);

            // Glowing overhead STAGE EXIT beacon bar + tall light spire so players spot it immediately!
            var beaconGo = CreateLocalBox("StageExitBeaconBar", root, new Vector3(0f, 5.78f, 0.34f), new Vector3(5.2f, 0.58f, 0.32f), exitGreen, 1.55f);
            _stageExitBeaconRenderer = beaconGo.GetComponent<MeshRenderer>();
            CreateLocalBox("StageExitBeaconPillar", root, new Vector3(0f, 8.6f, 0.30f), new Vector3(0.32f, 5.4f, 0.32f), trimGold, 1.15f);

            // Dark / glowing interior bulkhead portal backdrop behind sliding blast doors
            var portalGo = CreateLocalBox("StageExitPortalBacking", root, new Vector3(0f, 2.35f, -0.02f), new Vector3(4.6f, 4.6f, 0.12f), new Color(0.06f, 0.07f, 0.09f), 0f);
            _stageExitPortalRenderer = portalGo.GetComponent<MeshRenderer>();

            // Twin heavy armored sliding blast door leaves
            var leftLeaf = CreateLocalBox("StageExitLeftLeaf", root, new Vector3(-1.16f, 2.35f, 0.18f), new Vector3(2.26f, 4.58f, 0.26f), leafSteel, 0f, 0.65f, 0.86f);
            var rightLeaf = CreateLocalBox("StageExitRightLeaf", root, new Vector3(1.16f, 2.35f, 0.18f), new Vector3(2.26f, 4.58f, 0.26f), leafSteel, 0f, 0.65f, 0.86f);
            CreateLocalBox("ExitLeftStripe", leftLeaf.transform, new Vector3(0f, 0f, 0.56f), new Vector3(0.86f, 0.12f, 0.10f), trimGold, 0.5f);
            CreateLocalBox("ExitRightStripe", rightLeaf.transform, new Vector3(0f, 0f, 0.56f), new Vector3(0.86f, 0.12f, 0.10f), trimGold, 0.5f);
            _stageExitLeftLeaf = leftLeaf.transform;
            _stageExitRightLeaf = rightLeaf.transform;
            _stageExitLeftClosedPos = _stageExitLeftLeaf.localPosition;
            _stageExitRightClosedPos = _stageExitRightLeaf.localPosition;

            // Side manual Boss-Call Lever Console pedestal right next to the door
            CreateLocalBox("ExitLeverConsole", root, new Vector3(3.45f, 0.85f, 0.52f), new Vector3(0.68f, 1.70f, 0.56f), armorSteel, 0f, 0.55f, 0.80f);
            CreateLocalBox("ExitLeverHandle", root, new Vector3(3.45f, 1.55f, 0.82f), new Vector3(0.14f, 0.58f, 0.14f), new Color(0.98f, 0.22f, 0.22f), 0.95f);

            // Dedicated Stage Exit beacon point light
            var lGo = new GameObject("StageExitBeaconLight");
            lGo.transform.SetParent(root, false);
            lGo.transform.localPosition = new Vector3(0f, 4.2f, 2.8f);
            _stageExitLight = lGo.AddComponent<Light>();
            _stageExitLight.type = LightType.Point;
            _stageExitLight.color = exitGreen;
            _stageExitLight.range = 24f;
            _stageExitLight.intensity = 2.4f;
            _stageExitLight.shadows = LightShadows.None;

            ApplyStageExitDoorVisuals();
        }

        private void BuildBiomeSpecificDecor(System.Random rng)
        {
            if (BiomeType == MallBiomeType.BlackFriday)
            {
                // Stage 2: Festive crimson & gold mall banners + flash-sale signs + twinkling string lights!
                Color crimson = new Color(0.86f, 0.12f, 0.18f);
                Color gold = new Color(1.00f, 0.80f, 0.18f);
                Color[] twCols = { new Color(1.00f, 0.24f, 0.24f), new Color(1.00f, 0.86f, 0.20f), new Color(0.24f, 0.96f, 0.44f), new Color(0.24f, 0.86f, 1.00f) };

                // Hanging crimson & gold banners around the Grand Court 2F balustrade soffit
                for (int i = -2; i <= 2; i++)
                {
                    float p = i * 9.5f;
                    Color bCol = (i % 2 == 0) ? crimson : gold;
                    Color trimCol = (i % 2 == 0) ? gold : crimson;
                    CreateBox($"BFBannerN_{i}", new Vector3(p, Floor2Y - 2.6f, WellHalf + 0.35f), new Vector3(2.2f, 4.4f, 0.14f), bCol, 0.28f);
                    CreateBox($"BFBannerNTrim_{i}", new Vector3(p, Floor2Y - 4.7f, WellHalf + 0.35f), new Vector3(2.3f, 0.32f, 0.16f), trimCol, 0.65f);
                    CreateBox($"BFBannerS_{i}", new Vector3(p, Floor2Y - 2.6f, -WellHalf - 0.35f), new Vector3(2.2f, 4.4f, 0.14f), bCol, 0.28f);
                    CreateBox($"BFBannerE_{i}", new Vector3(WellHalf + 0.35f, Floor2Y - 2.6f, p), new Vector3(0.14f, 4.4f, 2.2f), bCol, 0.28f);
                    CreateBox($"BFBannerW_{i}", new Vector3(-WellHalf - 0.35f, Floor2Y - 2.6f, p), new Vector3(0.14f, 4.4f, 2.2f), bCol, 0.28f);
                }

                // Overhead concourse flash-sale crimson/gold arch banners & twinkling string light bulbs
                float[] wingStops = { 54f, 96f, 138f };
                int bulbIdx = 0;
                for (int k = 0; k < wingStops.Length; k++)
                {
                    float d = wingStops[k];
                    if (IsPointInsideMallInterior(0f, d, -1f))
                    {
                        CreateBox($"BFArchBannerN_{k}", new Vector3(0f, Floor2Y - 1.6f, d), new Vector3(14f, 1.45f, 0.22f), crimson, 0.45f);
                        CreateBox($"BFArchTrimN_{k}", new Vector3(0f, Floor2Y - 2.35f, d), new Vector3(14.2f, 0.22f, 0.26f), gold, 0.85f);
                    }
                    if (IsPointInsideMallInterior(0f, -d, -1f))
                    {
                        CreateBox($"BFArchBannerS_{k}", new Vector3(0f, Floor2Y - 1.6f, -d), new Vector3(14f, 1.45f, 0.22f), crimson, 0.45f);
                    }
                    if (IsPointInsideMallInterior(d, 0f, -1f))
                    {
                        CreateBox($"BFArchBannerE_{k}", new Vector3(d, Floor2Y - 1.6f, 0f), new Vector3(0.22f, 1.45f, 14f), crimson, 0.45f);
                    }
                    if (IsPointInsideMallInterior(-d, 0f, -1f))
                    {
                        CreateBox($"BFArchBannerW_{k}", new Vector3(-d, Floor2Y - 1.6f, 0f), new Vector3(0.22f, 1.45f, 14f), crimson, 0.45f);
                    }
                }

                // Twinkling string lights ringing the Grand Court atrium soffit
                for (int s = 0; s < 24; s++)
                {
                    float frac = (s / 24f);
                    float perim = frac * 4f;
                    int edge = Mathf.FloorToInt(perim) % 4;
                    float u = (perim - Mathf.Floor(perim)) * 2f - 1f;
                    float span = WellHalf - 0.6f;
                    Vector3 bp = edge == 0 ? new Vector3(u * span, Floor2Y - 0.72f, span)
                        : (edge == 1 ? new Vector3(span, Floor2Y - 0.72f, -u * span)
                        : (edge == 2 ? new Vector3(-u * span, Floor2Y - 0.72f, -span)
                        : new Vector3(-span, Floor2Y - 0.72f, u * span)));
                    Color c = twCols[bulbIdx++ % twCols.Length];
                    var bulb = CreateBox($"BFStringBulb_{s}", bp, Vector3.one * 0.42f, c, 1.65f);
                    var mr = bulb.GetComponent<MeshRenderer>();
                    if (mr != null)
                    {
                        _stringLightRenderers.Add(mr);
                        _stringLightBaseColors.Add(c);
                    }
                }
            }
            else if (BiomeType == MallBiomeType.FloodedMall)
            {
                // Stage 3: Shallow reflective water puddles across Grand Court & concourses + dim flickering teal fluorescent bays!
                Material puddleMat = CreateGlassMaterial(new Color(0.14f, 0.58f, 0.62f, 0.46f));
                if (puddleMat.HasProperty("_Smoothness")) puddleMat.SetFloat("_Smoothness", 0.96f);

                int puddleCount = 26;
                for (int i = 0; i < puddleCount; i++)
                {
                    float px = (float)(rng.NextDouble() * 2.0 - 1.0) * (HalfExtent * 0.68f);
                    float pz = (float)(rng.NextDouble() * 2.0 - 1.0) * (HalfExtent * 0.68f);
                    if (i < 6)
                    {
                        // Guarantee several reflective puddles right in the Grand Court atrium!
                        float ang = (i / 6f) * Mathf.PI * 2f + 0.35f;
                        float rad = 11.5f + (float)rng.NextDouble() * 14f;
                        px = Mathf.Cos(ang) * rad;
                        pz = Mathf.Sin(ang) * rad;
                    }
                    if (!IsPointInsideMallInterior(px, pz, -2.5f)) continue;
                    float sx = 4.2f + (float)rng.NextDouble() * 6.5f;
                    float sz = 3.8f + (float)rng.NextDouble() * 6.0f;

                    var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    puddle.name = $"FloodedPuddle_{i}";
                    puddle.transform.SetParent(_mallRoot.transform, false);
                    puddle.transform.position = new Vector3(px, 0.032f, pz);
                    puddle.transform.localScale = new Vector3(sx, 0.012f, sz);
                    var col = puddle.GetComponent<Collider>();
                    if (col != null) Destroy(col);
                    puddle.GetComponent<MeshRenderer>().sharedMaterial = puddleMat;
                    FloodedPuddleCenters.Add(new Vector3(px, 0.045f, pz));
                }

                // Dim flickering cool-teal fluorescent bay lights around Grand Court & main wings
                Vector3[] bayPos =
                {
                    new Vector3(-16f, 9.5f, 16f), new Vector3(16f, 9.5f, -16f),
                    new Vector3(0f, 9.5f, 74f), new Vector3(0f, 9.5f, -74f),
                    new Vector3(74f, 9.5f, 0f), new Vector3(-74f, 9.5f, 0f)
                };
                Color tealFluoro = new Color(0.36f, 0.96f, 0.90f);
                for (int b = 0; b < bayPos.Length; b++)
                {
                    var lGo = new GameObject($"FloodedFlickerLight_{b}");
                    lGo.transform.SetParent(_mallRoot.transform, false);
                    lGo.transform.position = bayPos[b];
                    var l = lGo.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = tealFluoro;
                    l.range = 36f;
                    l.intensity = 1.9f;
                    l.shadows = LightShadows.None;
                    _flickerLights.Add(l);
                    _flickerBaseIntensities.Add(1.9f);
                }
            }
            else if (BiomeType == MallBiomeType.BackroomsWing)
            {
                // Stage 4: Industrial sodium-yellow fluorescent ceiling grid + humming overhead galvanized HVAC air ducts!
                Color ductMetal = new Color(0.46f, 0.48f, 0.46f);
                Color sodiumGlow = new Color(1.00f, 0.94f, 0.58f);
                float ductY = Floor2Y - 1.35f;

                // Overhead HVAC ducts running cleanly along Grand Court perimeter & corridors (strictly overhead!)
                CreateBox("BackroomsDuctGrandN", new Vector3(0f, ductY, WellHalf - 2.4f), new Vector3(WellHalf * 2f - 4f, 0.92f, 1.35f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                CreateBox("BackroomsDuctGrandS", new Vector3(0f, ductY, -WellHalf + 2.4f), new Vector3(WellHalf * 2f - 4f, 0.92f, 1.35f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                CreateBox("BackroomsDuctGrandE", new Vector3(WellHalf - 2.4f, ductY, 0f), new Vector3(1.35f, 0.92f, WellHalf * 2f - 4f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                CreateBox("BackroomsDuctGrandW", new Vector3(-WellHalf + 2.4f, ductY, 0f), new Vector3(1.35f, 0.92f, WellHalf * 2f - 4f), ductMetal, smoothness: 0.50f, metallic: 0.72f);

                // Overhead sodium-yellow industrial fluorescent light panels across the Grand Court atrium & wings
                for (int gx = -1; gx <= 1; gx++)
                {
                    for (int gz = -1; gz <= 1; gz++)
                    {
                        if (gx == 0 && gz == 0) continue;
                        CreateBox($"BackroomsFluoroGrid_{gx}_{gz}", new Vector3(gx * 13.5f, Floor2Y - 0.55f, gz * 13.5f), new Vector3(4.2f, 0.16f, 1.4f), sodiumGlow, 1.45f);
                    }
                }

                float[] ductSteps = { 62f, 108f, 152f };
                for (int k = 0; k < ductSteps.Length; k++)
                {
                    float d = ductSteps[k];
                    if (IsPointInsideMallInterior(0f, d, -1f))
                    {
                        CreateBox($"BackroomsDuctN_{k}", new Vector3(0f, ductY, d), new Vector3(1.45f, 0.95f, 22f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                        CreateBox($"BackroomsFluoroN_{k}", new Vector3(0f, ductY - 0.56f, d), new Vector3(3.6f, 0.14f, 1.2f), sodiumGlow, 1.40f);
                    }
                    if (IsPointInsideMallInterior(0f, -d, -1f))
                    {
                        CreateBox($"BackroomsDuctS_{k}", new Vector3(0f, ductY, -d), new Vector3(1.45f, 0.95f, 22f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                        CreateBox($"BackroomsFluoroS_{k}", new Vector3(0f, ductY - 0.56f, -d), new Vector3(3.6f, 0.14f, 1.2f), sodiumGlow, 1.40f);
                    }
                    if (IsPointInsideMallInterior(d, 0f, -1f))
                    {
                        CreateBox($"BackroomsDuctE_{k}", new Vector3(d, ductY, 0f), new Vector3(22f, 0.95f, 1.45f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                        CreateBox($"BackroomsFluoroE_{k}", new Vector3(d, ductY - 0.56f, 0f), new Vector3(1.2f, 0.14f, 3.6f), sodiumGlow, 1.40f);
                    }
                    if (IsPointInsideMallInterior(-d, 0f, -1f))
                    {
                        CreateBox($"BackroomsDuctW_{k}", new Vector3(-d, ductY, 0f), new Vector3(22f, 0.95f, 1.45f), ductMetal, smoothness: 0.50f, metallic: 0.72f);
                        CreateBox($"BackroomsFluoroW_{k}", new Vector3(-d, ductY - 0.56f, 0f), new Vector3(1.2f, 0.14f, 3.6f), sodiumGlow, 1.40f);
                    }
                }
            }
        }

        private void BuildGrandCourtFountain(bool isFlooded = false)
        {
            // Architectural Multi-Tier Marble & Bronze Grand Court Fountain (keeps exact hoppable rimH = 0.85f!)
            const float half = 5.0f;
            const float rimT = 0.78f;
            const float rimH = 0.85f;
            float innerHalf = half - rimT;

            Color marbleRim = isFlooded ? new Color(0.54f, 0.60f, 0.54f) : new Color(0.88f, 0.85f, 0.79f);
            Color marbleCap = isFlooded ? new Color(0.46f, 0.56f, 0.44f) : new Color(0.95f, 0.93f, 0.89f);
            Color marbleCarved = isFlooded ? new Color(0.42f, 0.48f, 0.42f) : new Color(0.80f, 0.77f, 0.71f);
            Color bronzeBrass = new Color(0.86f, 0.68f, 0.28f);
            Color woodBench = new Color(0.58f, 0.37f, 0.20f);
            Color basinFloor = isFlooded ? new Color(0.08f, 0.22f, 0.20f) : new Color(0.08f, 0.32f, 0.46f);
            Color aquaGlow = isFlooded ? new Color(0.16f, 0.62f, 0.54f) : new Color(0.18f, 0.86f, 0.96f);
            Color foamWhite = new Color(0.90f, 0.99f, 1.00f);

            // 4 Hoppable stone rim WallBoxes (walk around OR mild-hop straight over!)
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = innerHalf, MaxZ = half, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = half, MinZ = -half, MaxZ = -innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = innerHalf, MaxX = half, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });
            Walls.Add(new WallBox { MinX = -half, MaxX = -innerHalf, MinZ = -innerHalf, MaxZ = innerHalf, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });

            // Center marble pedestal collider (low enough at 0.85f to hop cleanly over!)
            Walls.Add(new WallBox { MinX = -0.65f, MaxX = 0.65f, MinZ = -0.65f, MaxZ = 0.65f, MinY = 0f, MaxY = rimH, IsStoreWall = false, IsLowObstacle = true });

            // Visual beveled marble rim segments + polished overhanging coping lips + sculpted corner bollards w/ brass finials
            float rimMid = half - rimT * 0.5f;
            CreateBox("FountainRimN", new Vector3(0f, rimH * 0.5f, rimMid), new Vector3(half * 2f, rimH, rimT), marbleRim, smoothness: 0.55f);
            CreateBox("FountainRimS", new Vector3(0f, rimH * 0.5f, -rimMid), new Vector3(half * 2f, rimH, rimT), marbleRim, smoothness: 0.55f);
            CreateBox("FountainRimE", new Vector3(rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), marbleRim, smoothness: 0.55f);
            CreateBox("FountainRimW", new Vector3(-rimMid, rimH * 0.5f, 0f), new Vector3(rimT, rimH, innerHalf * 2f), marbleRim, smoothness: 0.55f);

            float capY = rimH - 0.03f;
            CreateBox("FountainCapN", new Vector3(0f, capY, rimMid), new Vector3(half * 2f + 0.20f, 0.10f, rimT + 0.20f), marbleCap, smoothness: 0.78f);
            CreateBox("FountainCapS", new Vector3(0f, capY, -rimMid), new Vector3(half * 2f + 0.20f, 0.10f, rimT + 0.20f), marbleCap, smoothness: 0.78f);
            CreateBox("FountainCapE", new Vector3(rimMid, capY, 0f), new Vector3(rimT + 0.20f, 0.10f, innerHalf * 2f + 0.20f), marbleCap, smoothness: 0.78f);
            CreateBox("FountainCapW", new Vector3(-rimMid, capY, 0f), new Vector3(rimT + 0.20f, 0.10f, innerHalf * 2f + 0.20f), marbleCap, smoothness: 0.78f);

            // 4 Sculpted marble corner piers topped with gleaming bronze-brass sphere finials
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    CreateOrganicPart($"FountainCornerPier_{sx}_{sz}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(sx * rimMid, rimH * 0.56f, sz * rimMid), new Vector3(1.22f, rimH * 1.12f, 1.22f), marbleCarved, smoothness: 0.60f, worldSpace: true);
                    CreateOrganicPart($"FountainCornerCap_{sx}_{sz}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(sx * rimMid, rimH * 1.14f, sz * rimMid), new Vector3(1.34f, 0.14f, 1.34f), marbleCap, smoothness: 0.76f, worldSpace: true);
                    CreateOrganicPart($"FountainCornerBrass_{sx}_{sz}", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(sx * rimMid, rimH * 1.36f, sz * rimMid), new Vector3(0.40f, 0.36f, 0.40f), bronzeBrass, smoothness: 0.88f, metallic: 0.88f, worldSpace: true);
                }
            }

            // Curved wrap-around wood-slat & stone fountain perimeter seating benches on all 4 sides (low & inviting!)
            for (int side = 0; side < 4; side++)
            {
                float ang = side * 90f;
                Quaternion bRot = Quaternion.Euler(0f, ang, 0f);
                Vector3 fwd = bRot * Vector3.forward;
                Vector3 bPos = fwd * (half + 0.58f);
                var benchRoot = new GameObject($"FountainWrapBench_{side}").transform;
                benchRoot.SetParent(_mallRoot.transform, false);
                benchRoot.position = bPos;
                benchRoot.rotation = bRot;
                for (int sl = -1; sl <= 1; sl++)
                {
                    CreateLocalBox($"FB_Slat_{sl}", benchRoot, new Vector3(0f, 0.44f, sl * 0.22f), new Vector3(5.6f, 0.08f, 0.17f), woodBench, smoothness: 0.46f);
                }
                for (int leg = -1; leg <= 1; leg++)
                {
                    CreateLocalBox($"FB_Leg_{leg}", benchRoot, new Vector3(leg * 2.25f, 0.22f, 0f), new Vector3(0.16f, 0.44f, 0.72f), bronzeBrass, smoothness: 0.80f, metallic: 0.84f);
                    CreateLocalBox($"FB_Arm_{leg}", benchRoot, new Vector3(leg * 2.42f, 0.58f, 0f), new Vector3(0.12f, 0.09f, 0.68f), bronzeBrass, smoothness: 0.82f, metallic: 0.86f);
                }
            }

            // Dark granite outer toe-kick base skirt
            CreateBox("FountainBaseN", new Vector3(0f, 0.12f, half + 0.04f), new Vector3(half * 2f + 0.18f, 0.24f, 0.12f), DarkGraniteBaseboard, smoothness: 0.70f);
            CreateBox("FountainBaseS", new Vector3(0f, 0.12f, -half - 0.04f), new Vector3(half * 2f + 0.18f, 0.24f, 0.12f), DarkGraniteBaseboard, smoothness: 0.70f);
            CreateBox("FountainBaseE", new Vector3(half + 0.04f, 0.12f, 0f), new Vector3(0.12f, 0.24f, half * 2f + 0.18f), DarkGraniteBaseboard, smoothness: 0.70f);
            CreateBox("FountainBaseW", new Vector3(-half - 0.04f, 0.12f, 0f), new Vector3(0.12f, 0.24f, half * 2f + 0.18f), DarkGraniteBaseboard, smoothness: 0.70f);

            // Deep turquoise tiled basin floor + underwater turquoise rim LEDs + warm underwater turquoise uplight!
            CreateBox("FountainBasinFloor", new Vector3(0f, 0.09f, 0f), new Vector3(innerHalf * 2f + 0.06f, 0.08f, innerHalf * 2f + 0.06f), basinFloor, smoothness: 0.85f);
            float glowStr = isFlooded ? 0.35f : 1.20f;
            CreateBox("FountainLightRingN", new Vector3(0f, 0.20f, innerHalf - 0.06f), new Vector3(innerHalf * 2f - 0.12f, 0.06f, 0.09f), aquaGlow, emissiveStrength: glowStr);
            CreateBox("FountainLightRingS", new Vector3(0f, 0.20f, -innerHalf + 0.06f), new Vector3(innerHalf * 2f - 0.12f, 0.06f, 0.09f), aquaGlow, emissiveStrength: glowStr);
            CreateBox("FountainLightRingE", new Vector3(innerHalf - 0.06f, 0.20f, 0f), new Vector3(0.09f, 0.06f, innerHalf * 2f - 0.12f), aquaGlow, emissiveStrength: glowStr);
            CreateBox("FountainLightRingW", new Vector3(-innerHalf + 0.06f, 0.20f, 0f), new Vector3(0.09f, 0.06f, innerHalf * 2f - 0.12f), aquaGlow, emissiveStrength: glowStr);
            CreateStorePointLight("FountainUnderwaterUplight", new Vector3(0f, 1.45f, 0f), aquaGlow, range: 22f, intensity: isFlooded ? 1.1f : 2.15f);

            // Shimmering animated translucent turquoise water surface at Y = 0.30f
            Material waterMat = CreateGlassMaterial(isFlooded ? new Color(0.10f, 0.44f, 0.40f, 0.66f) : new Color(0.12f, 0.76f, 0.94f, 0.56f), 0.78f);
            var waterGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            waterGo.name = "GrandCourtFountainWater";
            waterGo.transform.SetParent(_mallRoot.transform, false);
            waterGo.transform.position = new Vector3(0f, 0.30f, 0f);
            waterGo.transform.localScale = new Vector3(innerHalf * 2f + 0.04f, 0.14f, innerHalf * 2f + 0.04f);
            var waterCol = waterGo.GetComponent<Collider>();
            if (waterCol != null) Destroy(waterCol);
            var waterMr = waterGo.GetComponent<MeshRenderer>();
            waterMr.sharedMaterial = waterMat;
            waterMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            waterMr.receiveShadows = true;
            _fountainWaterTransform = waterGo.transform;

            // MULTI-TIER REVOLVED MARBLE & BRONZE FOUNTAIN BOWLS (ProceduralOrganicMesh.Cylinder!)
            CreateOrganicPart("FountainTier1Plinth", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 0.38f, 0f), new Vector3(3.25f, 0.66f, 3.25f), marbleCarved, smoothness: 0.60f, worldSpace: true);
            CreateOrganicPart("FountainTier1Bowl", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 0.88f, 0f), new Vector3(4.10f, 0.28f, 4.10f), marbleCap, smoothness: 0.76f, worldSpace: true);
            CreateOrganicPart("FountainTier1BrassTrim", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 1.03f, 0f), new Vector3(4.18f, 0.08f, 4.18f), bronzeBrass, smoothness: 0.86f, metallic: 0.88f, worldSpace: true);

            CreateOrganicPart("FountainTier2Stem", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 1.42f, 0f), new Vector3(1.48f, 0.84f, 1.48f), marbleRim, smoothness: 0.64f, worldSpace: true);
            CreateOrganicPart("FountainTier2Bowl", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 1.92f, 0f), new Vector3(2.65f, 0.26f, 2.65f), marbleCap, smoothness: 0.78f, worldSpace: true);
            CreateOrganicPart("FountainTier2BrassTrim", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 2.06f, 0f), new Vector3(2.72f, 0.07f, 2.72f), bronzeBrass, smoothness: 0.86f, metallic: 0.88f, worldSpace: true);

            CreateOrganicPart("FountainTier3Stem", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 2.40f, 0f), new Vector3(0.84f, 0.68f, 0.84f), marbleRim, smoothness: 0.66f, worldSpace: true);
            CreateOrganicPart("FountainTier3Cup", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 2.78f, 0f), new Vector3(1.38f, 0.22f, 1.38f), marbleCap, smoothness: 0.80f, worldSpace: true);
            CreateOrganicPart("FountainBrassNozzle", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 3.06f, 0f), new Vector3(0.40f, 0.42f, 0.40f), bronzeBrass, smoothness: 0.88f, metallic: 0.90f, worldSpace: true);

            // 4 Gleaming Bronze-Brass Water Spouts projecting from the Tier 1 basin rim
            Vector3[] spoutDirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            for (int c = 0; c < 4; c++)
            {
                Vector3 d = spoutDirs[c];
                Quaternion sRot = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(68f, 0f, 0f);
                CreateOrganicPart($"FountainBrassSpout_{c}", OrganicMeshKind.Cylinder, _mallRoot.transform, d * 1.95f + Vector3.up * 0.96f, new Vector3(0.22f, 0.66f, 0.22f), bronzeBrass, sRot, smoothness: 0.88f, metallic: 0.90f, worldSpace: true);
            }

            if (isFlooded)
            {
                Color mossDark = new Color(0.12f, 0.36f, 0.18f);
                CreateOrganicPart("FloodedFountainMossA", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(0f, 3.16f, 0f), new Vector3(1.15f, 0.48f, 1.15f), mossDark, smoothness: 0.20f, worldSpace: true);
                CreateOrganicPart("FloodedFountainMossB", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(-2.6f, 0.94f, 4.4f), new Vector3(1.75f, 0.38f, 1.10f), mossDark, smoothness: 0.20f, worldSpace: true);
                CreateOrganicPart("FloodedFountainMossC", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(2.8f, 0.94f, -4.4f), new Vector3(1.55f, 0.36f, 1.05f), mossDark, smoothness: 0.20f, worldSpace: true);
            }
            else
            {
                // Shimmering turquoise bowl water discs + animated concentric ripple rings!
                CreateOrganicPart("FountainTier1Water", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 1.04f, 0f), new Vector3(3.75f, 0.06f, 3.75f), aquaGlow, emissiveStrength: 0.82f, worldSpace: true);
                CreateOrganicPart("FountainTier2Water", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 2.07f, 0f), new Vector3(2.35f, 0.06f, 2.35f), aquaGlow, emissiveStrength: 0.90f, worldSpace: true);

                for (int r = 0; r < 2; r++)
                {
                    var ripple = CreateOrganicPart($"FountainRippleRing_{r}", OrganicMeshKind.Cylinder, _mallRoot.transform, new Vector3(0f, 0.38f, 0f), new Vector3(4.5f + r * 1.8f, 0.03f, 4.5f + r * 1.8f), foamWhite, emissiveStrength: 0.72f, worldSpace: true);
                    _fountainRippleRings.Add(ripple.transform);
                }

                // Rising smooth sculpted foam center water jet + frothy crown + rising mist pearls!
                var jetGo = CreateOrganicPart("FountainCenterJetPlume", OrganicMeshKind.Capsule, _mallRoot.transform, new Vector3(0f, 3.92f, 0f), new Vector3(0.42f, 1.85f, 0.42f), new Color(0.68f, 0.96f, 1.00f), emissiveStrength: 1.10f, smoothness: 0.92f, worldSpace: true);
                _fountainJetTransform = jetGo.transform;
                CreateOrganicPart("FountainSprayCrown", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(0f, 4.82f, 0f), new Vector3(1.38f, 0.56f, 1.38f), foamWhite, emissiveStrength: 1.00f, smoothness: 0.90f, worldSpace: true);

                for (int m = 0; m < 6; m++)
                {
                    var mistOrb = CreateOrganicPart($"FountainMistOrb_{m}", OrganicMeshKind.Sphere, _mallRoot.transform, new Vector3(0f, 3.4f + m * 0.25f, 0f), Vector3.one * 0.26f, foamWhite, emissiveStrength: 0.95f, worldSpace: true);
                    _fountainMistOrbs.Add(mistOrb.transform);
                }

                // 4 smooth arcing foam water cascades from brass spouts into the basin + circular foam splash pads
                for (int c = 0; c < 4; c++)
                {
                    Vector3 d = spoutDirs[c];
                    Quaternion arcRot = Quaternion.LookRotation(d, Vector3.up) * Quaternion.Euler(34f, 0f, 0f);
                    CreateOrganicPart($"FountainCascade_{c}", OrganicMeshKind.Capsule, _mallRoot.transform, d * 2.45f + Vector3.up * 0.72f, new Vector3(0.24f, 0.98f, 0.24f), foamWhite, arcRot, emissiveStrength: 0.88f, worldSpace: true);
                    CreateOrganicPart($"FountainFoamSplash_{c}", OrganicMeshKind.Cylinder, _mallRoot.transform, d * 2.85f + Vector3.up * 0.39f, new Vector3(1.12f, 0.08f, 1.12f), foamWhite, emissiveStrength: 0.78f, worldSpace: true);
                }
            }
        }

        private bool IsNearAnyRotunda(float x, float z, float extraMargin)
        {
            for (int r = 0; r < Rotundas.Count; r++)
            {
                var rot = Rotundas[r];
                float dx = x - rot.Center.x;
                float dz = z - rot.Center.z;
                float lim = rot.Radius + extraMargin;
                if (dx * dx + dz * dz <= lim * lim) return true;
            }
            return false;
        }

        private void BuildCrossPlanters(float northLen, float southLen, float eastLen, float westLen)
        {
            // Low Hoppable Curved Architectural Planter Islands (MinY = 0f, MaxY = 0.78f) spaced along each wing
            // Automatically skipped whenever overlapping a Circular Rotunda!
            float[] stops = { 62f, 126f, 178f };
            for (int i = 0; i < stops.Length; i++)
            {
                float d = stops[i];
                if (d < northLen - 20f && !IsNearAnyRotunda(0f, d, 4.5f)) BuildPlanterBench(new Vector3(0f, 0f, d), alongZ: true);
                if (d < southLen - 20f && !IsNearAnyRotunda(0f, -d, 4.5f)) BuildPlanterBench(new Vector3(0f, 0f, -d), alongZ: true);
                if (d < eastLen - 20f && !IsNearAnyRotunda(d, 0f, 4.5f))  BuildPlanterBench(new Vector3(d, 0f, 0f), alongZ: false);
                if (d < westLen - 20f && !IsNearAnyRotunda(-d, 0f, 4.5f))  BuildPlanterBench(new Vector3(-d, 0f, 0f), alongZ: false);
            }
        }

        private void BuildPlanterBench(Vector3 center, bool alongZ)
        {
            const float maxY = 0.78f;
            float sizeX = alongZ ? 2.4f : 6.6f;
            float sizeZ = alongZ ? 6.6f : 2.4f;
            PlanterCount++;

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

            bool isFlooded = BiomeType == MallBiomeType.FloodedMall;
            bool isBlackFriday = BiomeType == MallBiomeType.BlackFriday;

            Color curbStone = isFlooded ? new Color(0.52f, 0.58f, 0.50f) : new Color(0.84f, 0.81f, 0.75f);
            Color woodBench = isFlooded ? new Color(0.36f, 0.30f, 0.22f) : new Color(0.60f, 0.38f, 0.20f);
            Color woodHi    = Color.Lerp(woodBench, new Color(0.80f, 0.58f, 0.34f), 0.35f);
            Color brassArm  = new Color(0.88f, 0.72f, 0.32f);
            Color steelBin  = new Color(0.78f, 0.82f, 0.88f);
            Color soilDark  = new Color(0.22f, 0.15f, 0.10f);
            Color shrubMain = isFlooded ? new Color(0.14f, 0.42f, 0.22f) : new Color(0.16f, 0.54f, 0.26f);
            Color shrubHi   = isFlooded ? new Color(0.24f, 0.58f, 0.26f) : new Color(0.26f, 0.70f, 0.34f);
            Color uplightGlow = new Color(1.00f, 0.90f, 0.64f);

            float majorHalf = (alongZ ? sizeZ : sizeX) * 0.5f;
            float minorDia = alongZ ? sizeX : sizeZ;

            // Curved stone-rimmed architectural planter island (beveled spine + smooth Cylinder rounded end-caps!)
            CreateBox("MallPlanterBase", new Vector3(center.x, 0.10f, center.z), new Vector3(sizeX * 0.88f, 0.20f, sizeZ * 0.76f), DarkGraniteBaseboard, smoothness: 0.68f);
            CreateBox("MallPlanterCurb", new Vector3(center.x, 0.39f, center.z), new Vector3(sizeX * 0.76f, 0.72f, sizeZ * 0.72f), curbStone, smoothness: 0.50f);
            CreateBox("MallPlanterSoil", new Vector3(center.x, 0.72f, center.z), new Vector3(sizeX * 0.64f, 0.08f, sizeZ * 0.66f), soilDark, smoothness: 0.12f);

            for (int end = -1; end <= 1; end += 2)
            {
                float endOff = end * (majorHalf - minorDia * 0.46f);
                Vector3 capPos = alongZ ? new Vector3(center.x, 0f, center.z + endOff) : new Vector3(center.x + endOff, 0f, center.z);
                CreateOrganicPart($"PlanterEndFoot_{end}", OrganicMeshKind.Cylinder, _mallRoot.transform, capPos + Vector3.up * 0.10f, new Vector3(minorDia * 0.92f, 0.20f, minorDia * 0.92f), DarkGraniteBaseboard, smoothness: 0.68f, worldSpace: true);
                CreateOrganicPart($"PlanterEndCurb_{end}", OrganicMeshKind.Cylinder, _mallRoot.transform, capPos + Vector3.up * 0.39f, new Vector3(minorDia * 0.82f, 0.72f, minorDia * 0.82f), curbStone, smoothness: 0.52f, worldSpace: true);
                CreateOrganicPart($"PlanterEndSoil_{end}", OrganicMeshKind.Cylinder, _mallRoot.transform, capPos + Vector3.up * 0.73f, new Vector3(minorDia * 0.68f, 0.08f, minorDia * 0.68f), soilDark, smoothness: 0.14f, worldSpace: true);
            }

            // Wrap-around warm wood-slat benches with brushed-brass legs & armrests along both long sides!
            float seatOffset = minorDia * 0.5f - 0.12f;
            float seatLen = (alongZ ? sizeZ : sizeX) - 1.55f;
            for (int side = -1; side <= 1; side += 2)
            {
                for (int sl = 0; sl < 3; sl++)
                {
                    float slatShift = (sl - 1) * 0.14f;
                    Vector3 seatPos = alongZ
                        ? new Vector3(center.x + side * (seatOffset + slatShift * 0.55f), 0.45f, center.z)
                        : new Vector3(center.x, 0.45f, center.z + side * (seatOffset + slatShift * 0.55f));
                    Vector3 seatScale = alongZ
                        ? new Vector3(0.13f, 0.08f, seatLen)
                        : new Vector3(seatLen, 0.08f, 0.13f);
                    CreateBox($"MallBenchSlat_{side}_{sl}", seatPos, seatScale, sl == 1 ? woodHi : woodBench, smoothness: 0.44f);
                }

                float[] armOffsets = { -seatLen * 0.46f, 0f, seatLen * 0.46f };
                for (int a = 0; a < armOffsets.Length; a++)
                {
                    float alongOff = armOffsets[a];
                    Vector3 legPos = alongZ
                        ? new Vector3(center.x + side * seatOffset, 0.24f, center.z + alongOff)
                        : new Vector3(center.x + alongOff, 0.24f, center.z + side * seatOffset);
                    Vector3 armPos = alongZ
                        ? new Vector3(center.x + side * seatOffset, 0.62f, center.z + alongOff)
                        : new Vector3(center.x + alongOff, 0.62f, center.z + side * seatOffset);
                    Vector3 legScale = alongZ ? new Vector3(0.46f, 0.42f, 0.10f) : new Vector3(0.10f, 0.42f, 0.46f);
                    Vector3 armScale = alongZ ? new Vector3(0.44f, 0.09f, 0.12f) : new Vector3(0.12f, 0.09f, 0.44f);
                    CreateBox($"MallBenchLeg_{side}_{a}", legPos, legScale, brassArm, smoothness: 0.78f, metallic: 0.82f);
                    CreateBox($"MallBenchArmrest_{side}_{a}", armPos, armScale, brassArm, smoothness: 0.82f, metallic: 0.86f);
                }
            }

            // Center smooth organic curved-frond mall palm + layered smooth ficus shrubs + warm decorative uplights!
            BuildSmoothCurvedPalm("PlanterPalm", _mallRoot.transform, new Vector3(center.x, 0.76f, center.z), isFlooded ? 3.2f : 3.55f, 8, worldSpace: true);
            for (int i = -1; i <= 1; i += 2)
            {
                float off = i * 1.85f;
                Vector3 shrubPos = alongZ
                    ? new Vector3(center.x, isFlooded ? 1.02f : 0.94f, center.z + off)
                    : new Vector3(center.x + off, isFlooded ? 1.02f : 0.94f, center.z);
                float h = (isFlooded ? 0.92f : 0.70f);
                float w = (isFlooded ? 1.24f : 1.04f);
                CreateOrganicPart($"PlanterFicusBase_{i}", OrganicMeshKind.Sphere, _mallRoot.transform, shrubPos, new Vector3(w, h, w), shrubMain, smoothness: 0.24f, worldSpace: true);
                CreateOrganicPart($"PlanterFicusCrown_{i}", OrganicMeshKind.Sphere, _mallRoot.transform, shrubPos + new Vector3(0.12f * i, h * 0.36f, -0.10f * i), new Vector3(w * 0.72f, h * 0.70f, w * 0.72f), shrubHi, smoothness: 0.24f, worldSpace: true);
                // Warm recessed architectural uplight nestled in the soil bed!
                Vector3 ulPos = alongZ ? new Vector3(center.x, 0.80f, center.z + off * 0.56f) : new Vector3(center.x + off * 0.56f, 0.80f, center.z);
                CreateOrganicPart($"PlanterUplightRim_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, ulPos, new Vector3(0.32f, 0.12f, 0.32f), brassArm, smoothness: 0.84f, metallic: 0.86f, worldSpace: true);
                CreateOrganicPart($"PlanterUplightBulb_{i}", OrganicMeshKind.Cylinder, _mallRoot.transform, ulPos + Vector3.up * 0.05f, new Vector3(0.22f, 0.05f, 0.22f), uplightGlow, emissiveStrength: 1.45f, worldSpace: true);
                if (isBlackFriday && i == 1)
                {
                    CreateOrganicPart("BFPlanterRibbon", OrganicMeshKind.Sphere, _mallRoot.transform, shrubPos + Vector3.up * 0.42f, new Vector3(0.42f, 0.42f, 0.42f), new Color(0.92f, 0.14f, 0.18f), emissiveStrength: 0.75f, worldSpace: true);
                }
            }

            // Twin brushed-stainless mall trash & blue-ring recycling bins tucked cleanly at one endcap!
            Vector3 binAnchor = alongZ ? new Vector3(center.x, 0f, center.z + majorHalf + 0.65f) : new Vector3(center.x + majorHalf + 0.65f, 0f, center.z);
            Vector3 binLat = alongZ ? Vector3.right : Vector3.forward;
            for (int b = 0; b < 2; b++)
            {
                Vector3 bp = binAnchor + binLat * ((b == 0 ? -0.44f : 0.44f));
                Color ringCol = b == 0 ? new Color(0.18f, 0.20f, 0.25f) : new Color(0.14f, 0.56f, 0.94f);
                CreateOrganicPart($"PlanterStainlessBin_{b}", OrganicMeshKind.Cylinder, _mallRoot.transform, bp + Vector3.up * 0.48f, new Vector3(0.62f, 0.96f, 0.62f), steelBin, smoothness: 0.80f, metallic: 0.82f, worldSpace: true);
                CreateOrganicPart($"PlanterBinBand_{b}", OrganicMeshKind.Cylinder, _mallRoot.transform, bp + Vector3.up * 0.80f, new Vector3(0.65f, 0.14f, 0.65f), ringCol, emissiveStrength: b == 1 ? 0.28f : 0f, smoothness: 0.65f, worldSpace: true);
                CreateOrganicPart($"PlanterBinHood_{b}", OrganicMeshKind.Sphere, _mallRoot.transform, bp + Vector3.up * 0.98f, new Vector3(0.60f, 0.34f, 0.60f), DarkGraniteBaseboard, smoothness: 0.70f, worldSpace: true);
            }
        }

        private void BuildUpperBalconyRailings(float escW)
        {
            // 2F Inner Glass Balcony Railings (MinY = Floor2Y, MaxY = Floor2Y + 0.92f)
            // Protect every exposed inner atrium edge around wellHalf=18 while leaving clean open gaps at all 4 corner escalator landings!
            const float thick = 0.28f;
            float w = WellHalf;
            float gap = escW + 0.35f;
            Material glassMat = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f));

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
            float span = alongX ? (maxX - minX) : (maxZ - minZ);
            if (span < 0.35f) return;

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

        // --- Dynamic Camera Zone & Zero-Occlusion Sightline Helpers (spec 014 / spec 017 / spec 018) ---

        public bool IsPointInsideMallInterior(float x, float z, float margin = 0f)
        {
            return IsInsidePlayableMall(x, z, Mathf.Max(0f, -margin), includeControlRoom: false);
        }

        public bool IsPointInOpenAtrium(float x, float z, float margin = 1.5f)
        {
            float limit = Mathf.Max(1f, WellHalf - margin);
            if (Mathf.Abs(x) < limit && Mathf.Abs(z) < limit)
                return true;

            // Open circular well at the center of every CircularRotunda (inside its 2F ring balcony)!
            for (int r = 0; r < Rotundas.Count; r++)
            {
                var rot = Rotundas[r];
                float dx = x - rot.Center.x;
                float dz = z - rot.Center.z;
                float openR = Mathf.Max(2f, rot.InnerWellRadius - margin);
                if (dx * dx + dz * dz < openR * openR)
                    return true;
            }
            return false;
        }

        public bool IsUnderSecondFloorOverhang(float x, float z)
        {
            if (Mathf.Abs(x) <= MezOuter + 1.0f && Mathf.Abs(z) <= MezOuter + 1.0f && !IsPointInOpenAtrium(x, z, 0.5f))
                return true;

            for (int i = 0; i < Floor2OverhangZones.Count; i++)
            {
                var r = Floor2OverhangZones[i];
                if (x >= r.xMin - 0.6f && x <= r.xMax + 0.6f &&
                    z >= r.yMin - 0.6f && z <= r.yMax + 0.6f)
                    return true;
            }

            for (int r = 0; r < Rotundas.Count; r++)
            {
                var rot = Rotundas[r];
                float dx = x - rot.Center.x;
                float dz = z - rot.Center.z;
                float dSq = dx * dx + dz * dz;
                float inR = Mathf.Max(1f, rot.InnerWellRadius - 0.5f);
                float outR = rot.Radius + 1.0f;
                if (dSq >= inR * inR && dSq <= outR * outR)
                    return true;
            }
            return false;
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

        // =====================================================================
        // SPEC 018 PART 1: LARGE CIRCULAR ROTUNDA ROOMS (ShopRotunda & FoodCourtRotunda)
        // =====================================================================

        private struct FastFoodVendorSpec
        {
            public string Name;
            public Color BrandColor;
            public Color AccentColor;
        }

        private static readonly FastFoodVendorSpec[] FastFoodVendors =
        {
            new FastFoodVendorSpec { Name = "BURGER BLAST", BrandColor = new Color(0.95f, 0.22f, 0.18f), AccentColor = new Color(1.00f, 0.80f, 0.14f) },
            new FastFoodVendorSpec { Name = "SLICE KING",   BrandColor = new Color(0.96f, 0.44f, 0.12f), AccentColor = new Color(0.24f, 0.86f, 0.38f) },
            new FastFoodVendorSpec { Name = "TACO FIESTA",  BrandColor = new Color(0.98f, 0.72f, 0.14f), AccentColor = new Color(0.94f, 0.24f, 0.56f) },
            new FastFoodVendorSpec { Name = "WOK EXPRESS",  BrandColor = new Color(0.86f, 0.16f, 0.24f), AccentColor = new Color(1.00f, 0.86f, 0.26f) },
            new FastFoodVendorSpec { Name = "PRETZEL HUT",  BrandColor = new Color(0.20f, 0.62f, 0.96f), AccentColor = new Color(1.00f, 0.82f, 0.22f) }
        };

        private static bool IsAngleInAnyPortal(float deg, float[] portalDegs, float halfPortalDeg)
        {
            if (portalDegs == null) return false;
            for (int i = 0; i < portalDegs.Length; i++)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(deg, portalDegs[i])) <= halfPortalDeg)
                    return true;
            }
            return false;
        }

        private GameObject CreateCircularFloorDisc(string name, Vector3 pos, float radius, float thickness, Color baseColor, Color lightTint, Color groutCol, float tileScale = 0.55f, int surfaceMode = 0, Color? secondaryColor = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(_mallRoot.transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, thickness * 0.5f, radius * 2f);
            var col = go.GetComponent<Collider>();
            if (col != null) Destroy(col);

            if (surfaceMode == 1) TerrazzoMaterialsUsed = true;
            else if (surfaceMode == 2) WoodPlankMaterialsUsed = true;

            Shader shader = _floorShader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            mat.color = baseColor;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (_floorShader != null)
            {
                if (mat.HasProperty("_LightTint")) mat.SetColor("_LightTint", lightTint);
                if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", surfaceMode == 1 ? 0.76f : 0.68f);
                if (mat.HasProperty("_TileScale")) mat.SetFloat("_TileScale", tileScale);
                if (mat.HasProperty("_GroutWidth")) mat.SetFloat("_GroutWidth", 0.022f);
                if (mat.HasProperty("_BevelWidth")) mat.SetFloat("_BevelWidth", 0.13f);
                if (mat.HasProperty("_CornerRadius")) mat.SetFloat("_CornerRadius", 0.06f);
                if (mat.HasProperty("_ExtrudeDepth")) mat.SetFloat("_ExtrudeDepth", 0.05f);
                if (mat.HasProperty("_BevelStrength")) mat.SetFloat("_BevelStrength", 0.65f);
                if (mat.HasProperty("_FresnelStrength")) mat.SetFloat("_FresnelStrength", 0.33f);
                if (mat.HasProperty("_CeilingStripIntensity")) mat.SetFloat("_CeilingStripIntensity", 0.66f);
                if (mat.HasProperty("_StripSpacing")) mat.SetFloat("_StripSpacing", 11.5f);
                if (mat.HasProperty("_AtriumHalfSize")) mat.SetFloat("_AtriumHalfSize", WellHalf);
                if (mat.HasProperty("_SurfaceMode")) mat.SetFloat("_SurfaceMode", (float)surfaceMode);
                if (mat.HasProperty("_SkylightPoolStrength")) mat.SetFloat("_SkylightPoolStrength", 0.42f);
                if (secondaryColor.HasValue && mat.HasProperty("_SecondaryColor")) mat.SetColor("_SecondaryColor", secondaryColor.Value);
                if (mat.HasProperty("_GroutColor")) mat.SetColor("_GroutColor", groutCol);
            }
            else if (mat.HasProperty("_Smoothness"))
            {
                mat.SetFloat("_Smoothness", 0.68f);
            }
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        private void BuildCircularRotunda(
            string rotundaId,
            RotundaType type,
            Vector3 center,
            float radius,
            float[] portalDegs,
            System.Random rng)
        {
            const int segCount = 16;
            const float wallThick = 1.15f;
            float wallHeight = Floor2Y + 8.6f;
            float innerWellRadius = Mathf.Max(8.0f, radius - Rotunda2FBalconyWidth);
            float segStepDeg = 360f / segCount;
            float portalHalfDeg = Mathf.Atan2(WingHalfW, radius) * Mathf.Rad2Deg;

            bool isFoodCourt = (type == RotundaType.FoodCourtRotunda);
            Rotundas.Add(new CircularRotunda
            {
                Id = rotundaId,
                Type = type,
                Center = center,
                Radius = radius,
                InnerWellRadius = innerWellRadius,
                WallHeight = wallHeight,
                HasFoodCourt = isFoodCourt
            });

            Rect approxRect = new Rect(center.x - radius, center.z - radius, radius * 2f, radius * 2f);
            InteriorZones.Add(approxRect);

            // 1. Circular recessed medium-gloss ceramic floor disc + Polished Speckled Terrazzo & Dark Marble Inlay rings!
            Color outerFloor = isFoodCourt ? new Color(0.92f, 0.89f, 0.84f) : new Color(0.945f, 0.955f, 0.968f);
            Color innerInlay = isFoodCourt ? new Color(0.86f, 0.78f, 0.64f) : new Color(0.86f, 0.90f, 0.94f);
            Color inlayGrout = new Color(0.80f, 0.66f, 0.32f);
            Color rotLightCol = isFoodCourt ? WarmWhiteLightColor : BrightWhiteLightColor;

            CreateCircularFloorDisc($"{rotundaId}_FloorOuter", center + new Vector3(0f, 0.015f, 0f), radius + 0.8f, 0.04f, outerFloor, rotLightCol, new Color(0.25f, 0.26f, 0.29f), 0.54f, surfaceMode: 0);
            CreateCircularFloorDisc($"{rotundaId}_FloorBorderRing", center + new Vector3(0f, 0.025f, 0f), radius * 0.74f, 0.04f, DarkGraniteBaseboard, rotLightCol, inlayGrout, 0.50f, surfaceMode: 1, secondaryColor: new Color(0.08f, 0.10f, 0.14f));
            CreateCircularFloorDisc($"{rotundaId}_FloorInnerPlaza", center + new Vector3(0f, 0.035f, 0f), radius * 0.71f, 0.04f, innerInlay, rotLightCol, inlayGrout, 0.56f, surfaceMode: 1, secondaryColor: new Color(0.22f, 0.26f, 0.32f));

            // Overhead bright circular skylight dome & cove ring + warm/daylight point light
            CreateStorePointLight($"{rotundaId}_Skylight", center + new Vector3(0f, Floor2Y + 7.2f, 0f), rotLightCol, range: radius * 2.5f, intensity: 2.85f);
            CreateCircularFloorDisc($"{rotundaId}_SkylightRingGlow", center + new Vector3(0f, wallHeight - 0.18f, 0f), innerWellRadius * 0.68f, 0.14f, new Color(0.90f, 0.96f, 1.00f), BrightWhiteLightColor, BrightWhiteLightColor, 0.4f);

            // 2. 16-segment faceted curved perimeter walls (open at connecting corridor portals!) + overhead skylight cove
            var solidSegIndices = new List<int>(segCount);
            float chordLen = 2f * radius * Mathf.Sin(Mathf.PI / segCount) + 0.45f;

            for (int k = 0; k < segCount; k++)
            {
                float midDeg = (k + 0.5f) * segStepDeg;
                float rad = midDeg * Mathf.Deg2Rad;
                Vector3 radialOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 tangent = new Vector3(-radialOut.z, 0f, radialOut.x);
                Quaternion segRot = Quaternion.LookRotation(-radialOut, Vector3.up);

                // Overhead glowing skylight cove light ring around ALL 16 segments
                Vector3 covePos = center + radialOut * (radius - 0.9f) + Vector3.up * (wallHeight - 0.55f);
                var coveGo = CreateBox($"{rotundaId}_Cove_{k}", covePos, new Vector3(chordLen, 0.24f, 0.34f), CeilingFixtureWhite, 1.40f);
                coveGo.transform.rotation = segRot;

                bool isPortal = IsAngleInAnyPortal(midDeg, portalDegs, portalHalfDeg);
                if (isPortal)
                {
                    // Grand overhead portal lintel arch above Floor 2 corridor transition
                    Vector3 lintelPos = center + radialOut * radius + Vector3.up * (Floor2Y + 6.4f);
                    var lintel = CreateBox($"{rotundaId}_PortalArch_{k}", lintelPos, new Vector3(chordLen + 0.3f, 4.2f, wallThick), MallPlasterWallColor, smoothness: 0.24f);
                    lintel.transform.rotation = segRot;
                    continue;
                }

                solidSegIndices.Add(k);

                // Smooth rotated faceted curved outer wall + dark granite baseboard trim + pitch-black exterior void back-cap
                Vector3 wallCenter = center + radialOut * (radius + wallThick * 0.35f);
                var wallGo = CreateBox($"{rotundaId}_CurveWall_{k}", wallCenter + Vector3.up * (wallHeight * 0.5f), new Vector3(chordLen + 0.2f, wallHeight, wallThick), MallPlasterWallColor, smoothness: 0.22f);
                wallGo.transform.rotation = segRot;

                Vector3 voidBackPos = center + radialOut * (radius + wallThick + 0.45f) + Vector3.up * (wallHeight * 0.5f);
                var voidBackGo = CreatePitchBlackVoidBox($"{rotundaId}_VoidBack_{k}", voidBackPos, new Vector3(chordLen + 0.9f, wallHeight + 4f, 0.9f));
                voidBackGo.transform.rotation = segRot;

                var baseGo = CreateBox($"{rotundaId}_CurveBase_{k}", wallCenter + Vector3.up * 0.16f - radialOut * 0.08f, new Vector3(chordLen + 0.25f, 0.32f, wallThick + 0.12f), DarkGraniteBaseboard, smoothness: 0.72f, metallic: 0.06f);
                baseGo.transform.rotation = segRot;

                // 5 compact overlapping collision WallBox blocks along the curved chord (zero leaks, clean NavGrid & circular minimap!)
                const int colSteps = 5;
                for (int c = 0; c < colSteps; c++)
                {
                    float frac = (c / (float)(colSteps - 1)) - 0.5f;
                    Vector3 pt = wallCenter + tangent * (frac * (chordLen - 0.7f));
                    const float halfB = 0.85f;
                    Walls.Add(new WallBox
                    {
                        MinX = pt.x - halfB,
                        MaxX = pt.x + halfB,
                        MinZ = pt.z - halfB,
                        MaxZ = pt.z + halfB,
                        MinY = 0f,
                        MaxY = wallHeight,
                        IsStoreWall = false
                    });
                }
            }

            // 3. Build curved 2nd-floor perimeter ring balcony around this Circular Rotunda (with hoppable 0.92u glass railings!)
            BuildRotunda2FRingBalcony(rotundaId, center, radius, innerWellRadius, portalDegs, segCount, portalHalfDeg);

            // 4. Populate rotunda flavor: FoodCourtRotunda OR ShopRotunda
            if (isFoodCourt)
            {
                var foodPositions = new List<Vector3>(10);

                // Place 4-5 themed fast-food vendor stalls along non-portal curved perimeter segments!
                int stallTarget = Mathf.Min(5, Mathf.Max(4, solidSegIndices.Count / 2));
                var chosenStallSegs = PickSpacedCircularSegments(solidSegIndices, stallTarget);

                for (int s = 0; s < chosenStallSegs.Count; s++)
                {
                    int segK = chosenStallSegs[s];
                    float midDeg = (segK + 0.5f) * segStepDeg;
                    float rad = midDeg * Mathf.Deg2Rad;
                    Vector3 radialOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    Vector3 backAnchor = center + radialOut * (radius - 0.65f);
                    BuildFastFoodVendorStall(
                        s % FastFoodVendors.Length,
                        backAnchor,
                        -radialOut,
                        stallWidth: 6.2f,
                        kitchenDepth: 3.7f,
                        foodPositions: foodPositions,
                        foodSlotsForStall: (s < 3 ? 2 : 1),
                        registerUpperOccluder: false);
                }

                // Fill the open central circular dining plaza with chaotic 3D physics tables, colorful chairs & garbage areas!
                PopulateCircularFoodCourtPhysicsProps(center, innerWellRadius, rng);

                FoodCourts.Add(new FoodCourtZone
                {
                    ZoneName = "GRAND FOOD COURT ROTUNDA",
                    BoundsXZ = approxRect,
                    FloorY = 0f,
                    IsCircular = true,
                    Center = center,
                    Radius = radius + 0.6f,
                    FoodPositions = foodPositions
                });
            }
            else
            {
                // SHOP ROTUNDA: 3-4 radial curved perimeter specialty shops (with loot chests!) + central kiosk/bench island!
                int shopTarget = Mathf.Min(4, Mathf.Max(3, solidSegIndices.Count / 2));
                var chosenShopSegs = PickSpacedCircularSegments(solidSegIndices, shopTarget);
                StoreArchetype[] rotShopTypes = { StoreArchetype.ToyStore, StoreArchetype.Clothing, StoreArchetype.Arcade, StoreArchetype.RecordShop, StoreArchetype.Sports, StoreArchetype.Pharmacy };

                for (int s = 0; s < chosenShopSegs.Count; s++)
                {
                    int segK = chosenShopSegs[s];
                    float midDeg = (segK + 0.5f) * segStepDeg;
                    float rad = midDeg * Mathf.Deg2Rad;
                    Vector3 radialOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                    StoreArchetype arch = rotShopTypes[(s + rng.Next(0, rotShopTypes.Length)) % rotShopTypes.Length];
                    BuildRotundaSpecialtyShop($"{rotundaId}_shop_{s}", center, radialOut, radius, arch, rng);
                }

                // Central decorative circular mall directory kiosk + hoppable stone bench planter ring!
                BuildRotundaCenterKioskIsland(rotundaId, center);

                // Optional parked Mall Cop Segway right outside the center kiosk (ShopRotunda only — never inside Food Court!)
                TryAddSegwaySpawnPoint(center + new Vector3(5.6f, 0f, 0f), -90f, "Shop Rotunda Patrol");
            }
        }

        private static List<int> PickSpacedCircularSegments(List<int> solidSegs, int targetCount)
        {
            var result = new List<int>(targetCount);
            if (solidSegs == null || solidSegs.Count == 0 || targetCount <= 0) return result;
            if (solidSegs.Count <= targetCount)
            {
                result.AddRange(solidSegs);
                return result;
            }
            float step = solidSegs.Count / (float)targetCount;
            for (int i = 0; i < targetCount; i++)
            {
                int idx = Mathf.Clamp(Mathf.FloorToInt((i + 0.5f) * step), 0, solidSegs.Count - 1);
                int seg = solidSegs[idx];
                if (!result.Contains(seg)) result.Add(seg);
            }
            return result;
        }

        // =====================================================================
        // SPEC 018 PART 2: DETAILED FAST-FOOD VENDOR STALLS + ENTERABLE KITCHENS
        // =====================================================================

        private void BuildFastFoodVendorStall(
            int vendorIndex,
            Vector3 backAnchor,
            Vector3 faceInward,
            float stallWidth,
            float kitchenDepth,
            List<Vector3> foodPositions,
            int foodSlotsForStall,
            bool registerUpperOccluder)
        {
            var spec = FastFoodVendors[((vendorIndex % FastFoodVendors.Length) + FastFoodVendors.Length) % FastFoodVendors.Length];
            faceInward.y = 0f;
            if (faceInward.sqrMagnitude < 0.001f) faceInward = Vector3.forward;
            faceInward.Normalize();

            var stallRoot = new GameObject($"FoodStall_{spec.Name.Replace(" ", "")}").transform;
            stallRoot.SetParent(_mallRoot.transform, false);
            stallRoot.position = backAnchor;
            stallRoot.rotation = Quaternion.LookRotation(faceInward, Vector3.up); // Local +Z = out toward dining floor!

            Color stainless = new Color(0.78f, 0.82f, 0.87f);
            Color darkMetal = new Color(0.20f, 0.22f, 0.26f);
            Color counterTop = new Color(0.94f, 0.94f, 0.92f);
            Color regBeige = new Color(0.85f, 0.81f, 0.72f);
            Color ledGreen = new Color(0.18f, 0.98f, 0.44f);
            Color grillGlow = new Color(1.00f, 0.48f, 0.08f);
            Color oilGold = new Color(0.96f, 0.74f, 0.16f);

            float halfW = stallWidth * 0.5f;
            float counterZ = kitchenDepth;
            // Leave an enterable ~1.85u employee side gap on the right (+X) so player & zombies can walk BEHIND the counter!
            float gapW = Mathf.Clamp(stallWidth * 0.30f, 1.65f, 2.05f);
            float counterW = Mathf.Max(2.2f, stallWidth - gapW - 0.15f);
            float counterCenterX = -halfW + counterW * 0.5f;

            // 1. Back kitchen splash wall & glowing branded overhead menu board
            CreateLocalBox("KitchenBackSplash", stallRoot, new Vector3(0f, 1.85f, 0.14f), new Vector3(stallWidth, 3.70f, 0.20f), new Color(0.92f, 0.93f, 0.95f), smoothness: 0.55f);
            CreateLocalBox("VendorBrandFascia", stallRoot, new Vector3(0f, 4.15f, counterZ * 0.55f), new Vector3(stallWidth + 0.15f, 0.95f, 0.36f), spec.BrandColor, emissiveStrength: 0.95f);
            CreateLocalBox("VendorAccentTrim", stallRoot, new Vector3(0f, 3.60f, counterZ * 0.55f), new Vector3(stallWidth + 0.18f, 0.20f, 0.40f), spec.AccentColor, emissiveStrength: 0.85f);

            // Overhead glowing menu board (dark frame + 3 bright menu columns)
            CreateLocalBox("MenuBoardBack", stallRoot, new Vector3(0f, 3.22f, 0.30f), new Vector3(stallWidth * 0.82f, 1.25f, 0.14f), darkMetal);
            for (int m = -1; m <= 1; m++)
            {
                float mx = m * (stallWidth * 0.25f);
                CreateLocalBox($"MenuPanel_{m + 1}", stallRoot, new Vector3(mx, 3.22f, 0.39f), new Vector3(stallWidth * 0.21f, 0.92f, 0.05f),
                    m == 0 ? spec.AccentColor : new Color(0.98f, 0.95f, 0.84f), emissiveStrength: 0.82f);
            }

            // 2. Front Service Counter (low hoppable obstacle, leaving wide side entrance into employee kitchen!)
            CreateLocalBox("ServiceCounterToe", stallRoot, new Vector3(counterCenterX, 0.08f, counterZ), new Vector3(counterW - 0.08f, 0.16f, 0.92f), DarkGraniteBaseboard);
            CreateLocalBox("ServiceCounterBody", stallRoot, new Vector3(counterCenterX, 0.50f, counterZ), new Vector3(counterW, 0.78f, 0.98f), spec.BrandColor, smoothness: 0.38f);
            CreateLocalBox("ServiceCounterStripe", stallRoot, new Vector3(counterCenterX, 0.66f, counterZ + 0.50f), new Vector3(counterW - 0.10f, 0.16f, 0.06f), spec.AccentColor, emissiveStrength: 0.40f);
            CreateLocalBox("ServiceCounterTop", stallRoot, new Vector3(counterCenterX, 0.92f, counterZ), new Vector3(counterW + 0.10f, 0.09f, 1.12f), counterTop, smoothness: 0.72f);

            // Low-obstacle collision for the front service counter (conservatively centered, leaving side employee gap open!)
            Vector3 counterWorld = stallRoot.TransformPoint(new Vector3(counterCenterX, 0f, counterZ));
            float obsHalf = Mathf.Min(counterW * 0.38f, 1.15f);
            Walls.Add(new WallBox
            {
                MinX = counterWorld.x - obsHalf,
                MaxX = counterWorld.x + obsHalf,
                MinZ = counterWorld.z - obsHalf,
                MaxZ = counterWorld.z + obsHalf,
                MinY = backAnchor.y,
                MaxY = backAnchor.y + 0.92f,
                IsStoreWall = false,
                IsLowObstacle = true
            });

            // 3. Chunky Retro Cash Register on counter left
            float regX = counterCenterX - counterW * 0.30f;
            CreateLocalBox("StallCashDrawer", stallRoot, new Vector3(regX, 1.04f, counterZ - 0.02f), new Vector3(0.62f, 0.14f, 0.54f), darkMetal, smoothness: 0.50f, metallic: 0.55f);
            CreateLocalBox("StallCashBody", stallRoot, new Vector3(regX, 1.22f, counterZ + 0.04f), new Vector3(0.56f, 0.24f, 0.44f), regBeige);
            CreateLocalBox("StallCashKeypad", stallRoot, new Vector3(regX, 1.26f, counterZ - 0.14f), new Vector3(0.42f, 0.10f, 0.22f), darkMetal);
            CreateLocalBox("StallCashDisplay", stallRoot, new Vector3(regX + 0.12f, 1.50f, counterZ + 0.14f), new Vector3(0.32f, 0.16f, 0.12f), darkMetal);
            CreateLocalBox("StallCashLED", stallRoot, new Vector3(regX + 0.12f, 1.50f, counterZ + 0.21f), new Vector3(0.24f, 0.08f, 0.03f), ledGreen, emissiveStrength: 1.45f);
            CreateLocalBox("StallCashReceipt", stallRoot, new Vector3(regX - 0.16f, 1.38f, counterZ + 0.08f), new Vector3(0.10f, 0.14f, 0.10f), Color.white);

            // 4. Cafeteria Tray Stack on counter right
            float trayX = counterCenterX + counterW * 0.34f;
            for (int t = 0; t < 4; t++)
            {
                CreateLocalBox($"TrayStack_{t}", stallRoot, new Vector3(trayX, 0.99f + t * 0.048f, counterZ + 0.08f), new Vector3(0.62f, 0.035f, 0.44f),
                    (t % 2 == 0) ? spec.BrandColor : spec.AccentColor);
            }

            // 5. Translucent Glass Sneeze-Guard on chrome posts along front lip of counter
            float sgW = counterW * 0.44f;
            CreateLocalBox("SneezePostL", stallRoot, new Vector3(counterCenterX - sgW * 0.45f, 1.22f, counterZ + 0.36f), new Vector3(0.06f, 0.52f, 0.06f), stainless, 0f, 0.80f, 0.85f);
            CreateLocalBox("SneezePostR", stallRoot, new Vector3(counterCenterX + sgW * 0.45f, 1.22f, counterZ + 0.36f), new Vector3(0.06f, 0.52f, 0.06f), stainless, 0f, 0.80f, 0.85f);
            var sgGlass = CreateLocalBox("SneezeGuardGlass", stallRoot, new Vector3(counterCenterX, 1.32f, counterZ + 0.36f), new Vector3(sgW, 0.44f, 0.05f), new Color(0.75f, 0.92f, 1.0f, 0.30f));
            sgGlass.GetComponent<MeshRenderer>().sharedMaterial = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.75f, 0.92f, 1.0f, 0.30f));

            // 6. ENTERABLE BEHIND-THE-COUNTER EMPLOYEE KITCHEN AREA:
            //    (a) Stainless-steel flat-top grill with glowing sizzling amber ember strip + overhead angled exhaust hood
            float grillX = -halfW + 1.25f;
            CreateLocalBox("KitchenGrillBase", stallRoot, new Vector3(grillX, 0.48f, 0.72f), new Vector3(1.65f, 0.96f, 0.92f), stainless, smoothness: 0.68f, metallic: 0.80f);
            CreateLocalBox("KitchenGrillGrate", stallRoot, new Vector3(grillX, 0.99f, 0.72f), new Vector3(1.48f, 0.08f, 0.74f), darkMetal);
            CreateLocalBox("KitchenGrillSizzle", stallRoot, new Vector3(grillX, 1.04f, 0.72f), new Vector3(1.26f, 0.04f, 0.52f), grillGlow, emissiveStrength: 1.35f);
            // Overhead stainless exhaust hood
            CreateLocalBox("KitchenExhaustHood", stallRoot, new Vector3(grillX, 2.65f, 0.68f), new Vector3(1.85f, 0.56f, 1.10f), stainless, smoothness: 0.72f, metallic: 0.84f);
            CreateLocalBox("KitchenExhaustDuct", stallRoot, new Vector3(grillX, 3.45f, 0.52f), new Vector3(0.64f, 1.15f, 0.56f), stainless, smoothness: 0.65f, metallic: 0.78f);

            //    (b) Deep Fryer / Stainless Prep Counter (center-right back wall)
            float fryerX = 0.35f;
            CreateLocalBox("KitchenFryerBody", stallRoot, new Vector3(fryerX, 0.48f, 0.68f), new Vector3(1.15f, 0.96f, 0.85f), stainless, smoothness: 0.68f, metallic: 0.78f);
            CreateLocalBox("KitchenFryerOilVat", stallRoot, new Vector3(fryerX, 0.98f, 0.68f), new Vector3(0.84f, 0.06f, 0.58f), oilGold, emissiveStrength: 0.70f);
            CreateLocalBox("KitchenFryerBasket", stallRoot, new Vector3(fryerX - 0.16f, 1.09f, 0.82f), new Vector3(0.32f, 0.18f, 0.40f), darkMetal);

            //    (c) Tall Silver Commercial Fridge / Freezer (right back corner)
            float fridgeX = halfW - 0.85f;
            CreateLocalBox("CommercialFridgeBody", stallRoot, new Vector3(fridgeX, 1.25f, 0.70f), new Vector3(1.20f, 2.50f, 0.92f), stainless, smoothness: 0.76f, metallic: 0.85f);
            CreateLocalBox("CommercialFridgeHandleL", stallRoot, new Vector3(fridgeX - 0.10f, 1.32f, 1.19f), new Vector3(0.06f, 0.72f, 0.08f), new Color(0.90f, 0.93f, 0.97f), 0f, 0.85f, 0.90f);
            CreateLocalBox("CommercialFridgeHandleR", stallRoot, new Vector3(fridgeX + 0.10f, 1.32f, 1.19f), new Vector3(0.06f, 0.72f, 0.08f), new Color(0.90f, 0.93f, 0.97f), 0f, 0.85f, 0.90f);
            CreateLocalBox("CommercialFridgeLED", stallRoot, new Vector3(fridgeX, 2.34f, 1.18f), new Vector3(0.28f, 0.10f, 0.04f), new Color(0.24f, 0.92f, 1.00f), emissiveStrength: 1.40f);

            // 7. Place finite one-time Food Healing Pickups neatly ON TOP of the front service counter!
            //    (LootManager offsets trayRoot by +0.84f so setting pos.y = backAnchor.y puts the food right on the counter!)
            if (foodPositions != null && foodSlotsForStall > 0)
            {
                for (int f = 0; f < foodSlotsForStall; f++)
                {
                    float fx = foodSlotsForStall == 1
                        ? counterCenterX + 0.15f
                        : Mathf.Lerp(counterCenterX - counterW * 0.05f, counterCenterX + counterW * 0.24f, f);
                    Vector3 worldFood = stallRoot.TransformPoint(new Vector3(fx, 0f, counterZ + 0.35f));
                    worldFood.y = backAnchor.y;
                    foodPositions.Add(worldFood);
                }
            }

            if (registerUpperOccluder)
            {
                var rends = stallRoot.GetComponentsInChildren<MeshRenderer>(true);
                if (rends != null && rends.Length > 0)
                {
                    var occ = new OccluderGroup
                    {
                        Label = stallRoot.name,
                        IsEscalator = false,
                        WorldBounds = new Bounds(backAnchor + faceInward * (kitchenDepth * 0.5f) + Vector3.up * 2.2f, new Vector3(stallWidth + 1f, 4.5f, kitchenDepth + 2f))
                    };
                    for (int i = 0; i < rends.Length; i++) occ.Renderers.Add(rends[i]);
                    UpperFloorOccluders.Add(occ);
                }
            }
        }

        private void BuildRotundaSpecialtyShop(string shopId, Vector3 rotCenter, Vector3 radialOut, float rotRadius, StoreArchetype arch, System.Random rng)
        {
            var profile = GetStorePersonality(arch, rng);
            Vector3 faceInward = -radialOut;
            Vector3 backAnchor = rotCenter + radialOut * (rotRadius - 0.70f);
            var root = new GameObject($"RotundaShop_{shopId}").transform;
            root.SetParent(_mallRoot.transform, false);
            root.position = backAnchor;
            root.rotation = Quaternion.LookRotation(faceInward, Vector3.up);

            float shopW = 6.2f;
            float shopD = 4.2f;
            Color counterTop = new Color(0.93f, 0.94f, 0.96f);

            // Neon storefront marquee, colorful awning, side display shelves & retro cash register counter!
            var signGo = CreateLocalBox("RotShopSign", root, new Vector3(0f, 4.35f, shopD * 0.65f), new Vector3(shopW, 0.92f, 0.38f), profile.ThemeColor, emissiveStrength: 0.95f);
            var awnGo = CreateLocalBox("RotShopAwning", root, new Vector3(0f, 3.65f, shopD * 0.72f), new Vector3(shopW + 0.2f, 0.32f, 0.92f), profile.AwningColor, emissiveStrength: 0.25f);
            CreateLocalBox("RotShopBackDisplay", root, new Vector3(0f, 1.45f, 0.45f), new Vector3(shopW - 0.6f, 2.75f, 0.70f), profile.WallColor);
            CreateLocalBox("RotShopShelfA", root, new Vector3(-1.4f, 1.10f, 0.86f), new Vector3(1.6f, 0.55f, 0.42f), profile.ThemeColor);
            CreateLocalBox("RotShopShelfB", root, new Vector3(1.4f, 1.70f, 0.86f), new Vector3(1.6f, 0.55f, 0.42f), profile.AwningColor);

            // Boutique checkout counter + cash register
            CreateLocalBox("RotShopCounter", root, new Vector3(-1.1f, 0.50f, shopD - 0.6f), new Vector3(2.8f, 0.92f, 0.95f), profile.ThemeColor);
            CreateLocalBox("RotShopCounterTop", root, new Vector3(-1.1f, 0.98f, shopD - 0.6f), new Vector3(2.9f, 0.08f, 1.05f), counterTop, smoothness: 0.72f);
            CreateLocalBox("RotShopCashReg", root, new Vector3(-1.4f, 1.22f, shopD - 0.6f), new Vector3(0.55f, 0.32f, 0.46f), new Color(0.84f, 0.80f, 0.70f));
            CreateLocalBox("RotShopCashLED", root, new Vector3(-1.3f, 1.46f, shopD - 0.42f), new Vector3(0.24f, 0.08f, 0.04f), new Color(0.18f, 0.98f, 0.44f), emissiveStrength: 1.4f);

            // Register sign/awning into StoreOccluders so overhead fascia cuts away cleanly if blocking sightline
            Vector3 shopWorldCenter = root.TransformPoint(new Vector3(0f, 0f, shopD * 0.5f));
            Rect boundsXZ = new Rect(shopWorldCenter.x - 3.6f, shopWorldCenter.z - 3.6f, 7.2f, 7.2f);
            RegisterStoreVisualOccluder(shopId, boundsXZ, signGo, isFacadeOrSign: true, isSmallStore: true);
            RegisterStoreVisualOccluder(shopId, boundsXZ, awnGo, isFacadeOrSign: true, isSmallStore: true);

            Vector3 chestWorld = root.TransformPoint(new Vector3(1.35f, 0f, 2.25f));
            chestWorld.y = 0f;
            Vector3 doorWorld = root.TransformPoint(new Vector3(0f, 0f, shopD));
            doorWorld.y = 0f;

            Stores.Add(new StoreRoomInfo
            {
                StoreId = shopId,
                StoreName = profile.StoreName,
                Archetype = arch,
                Shape = StoreShapeType.WideFlagship,
                BoundsXZ = boundsXZ,
                ChestPosition = chestWorld,
                DoorwayPosition = doorWorld,
                ThemeColor = profile.ThemeColor,
                FloorLevel = 1,
                LightStyle = profile.LightStyle
            });
        }

        private void BuildRotundaCenterKioskIsland(string rotundaId, Vector3 center)
        {
            // Low hoppable octagonal-feel stone bench & directory kiosk centerpiece in ShopRotunda!
            const float r = 2.65f;
            const float benchH = 0.78f;
            Walls.Add(new WallBox
            {
                MinX = center.x - r,
                MaxX = center.x + r,
                MinZ = center.z - r,
                MaxZ = center.z + r,
                MinY = 0f,
                MaxY = benchH,
                IsStoreWall = false,
                IsLowObstacle = true
            });

            var kioskBase = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            kioskBase.name = $"{rotundaId}_CenterPlanterBench";
            kioskBase.transform.SetParent(_mallRoot.transform, false);
            kioskBase.transform.position = center + Vector3.up * 0.36f;
            kioskBase.transform.localScale = new Vector3(r * 2.0f, 0.36f, r * 2.0f);
            var col = kioskBase.GetComponent<Collider>();
            if (col != null) Destroy(col);
            var mat = new Material(_litShader) { color = new Color(0.84f, 0.82f, 0.77f) };
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.84f, 0.82f, 0.77f));
            kioskBase.GetComponent<MeshRenderer>().sharedMaterial = mat;

            // Warm wooden seating lip + stylized central directory spire & greenery
            CreateBox($"{rotundaId}_KioskColumn", center + Vector3.up * 1.95f, new Vector3(1.15f, 2.55f, 1.15f), new Color(0.20f, 0.24f, 0.30f), smoothness: 0.55f, metallic: 0.40f);
            CreateBox($"{rotundaId}_KioskMapGlow", center + Vector3.up * 2.05f, new Vector3(1.24f, 1.25f, 1.24f), new Color(0.24f, 0.86f, 1.00f), emissiveStrength: 1.05f);
            CreateBox($"{rotundaId}_KioskCrown", center + Vector3.up * 3.45f, new Vector3(1.65f, 0.24f, 1.65f), new Color(1.00f, 0.80f, 0.18f), emissiveStrength: 0.75f);
        }

        private void PopulateCircularFoodCourtPhysicsProps(Vector3 center, float innerWellRadius, System.Random rng)
        {
            // Place 6 dining tables, 22 colorful chairs & 6 swinging-lid garbage cans (2 trash-station clusters of 3!)
            // across the open central plaza of the FoodCourtRotunda — completely clear of vendor counters!
            Color[] chairColors =
            {
                new Color(0.96f, 0.24f, 0.24f), // Arcade cherry red
                new Color(0.18f, 0.74f, 0.98f), // Sky cyan
                new Color(1.00f, 0.80f, 0.14f), // Sunny mustard gold
                new Color(0.26f, 0.86f, 0.42f), // Retro diner mint-green
                new Color(0.96f, 0.46f, 0.14f)  // Tangy orange
            };

            float ringR = Mathf.Clamp(innerWellRadius * 0.48f, 5.4f, 7.6f);
            int tableCount = 6;
            for (int t = 0; t < tableCount; t++)
            {
                float ang = (t / (float)tableCount) * Mathf.PI * 2f + 0.26f;
                Vector3 tPos = center + new Vector3(Mathf.Cos(ang) * ringR, 0f, Mathf.Sin(ang) * ringR);
                SpawnPhysicsProp(PhysicsPropKind.Table, tPos, ang * Mathf.Rad2Deg, new Color(0.95f, 0.90f, 0.80f));

                int chairsHere = (t < 4) ? 4 : 3; // 22 chairs total!
                for (int c = 0; c < chairsHere; c++)
                {
                    float cAng = ang + (c / (float)chairsHere) * Mathf.PI * 2f + 0.4f;
                    Vector3 cPos = tPos + new Vector3(Mathf.Cos(cAng) * 1.18f, 0f, Mathf.Sin(cAng) * 1.18f);
                    float faceTableYaw = Mathf.Atan2(tPos.x - cPos.x, tPos.z - cPos.z) * Mathf.Rad2Deg;
                    Color chCol = chairColors[(t + c) % chairColors.Length];
                    SpawnPhysicsProp(PhysicsPropKind.Chair, cPos, faceTableYaw, chCol);
                }
            }

            // 2 Garbage Areas (3 chunky mall trash cans each = 6 cans!) flanking the central dining plaza
            for (int g = 0; g < 2; g++)
            {
                float baseAng = g * Mathf.PI + 0.78f;
                Vector3 stationCenter = center + new Vector3(Mathf.Cos(baseAng) * 2.35f, 0f, Mathf.Sin(baseAng) * 2.35f);
                Vector3 tangent = new Vector3(-Mathf.Sin(baseAng), 0f, Mathf.Cos(baseAng));
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 canPos = stationCenter + tangent * (k * 1.12f);
                    Color canCol = (k == 0) ? new Color(0.22f, 0.56f, 0.34f) : new Color(0.26f, 0.48f, 0.74f);
                    SpawnPhysicsProp(PhysicsPropKind.TrashCan, canPos, baseAng * Mathf.Rad2Deg, canCol);
                }
            }
        }

        // =====================================================================
        // SPEC 018 PART 4: 2ND-FLOOR PERIMETER BALCONY WALKWAYS & ROTUNDA RINGS
        // =====================================================================

        private void BuildRotunda2FRingBalcony(
            string rotundaId,
            Vector3 center,
            float outerRadius,
            float innerRadius,
            float[] portalDegs,
            int segCount,
            float portalHalfDeg)
        {
            float segStepDeg = 360f / segCount;
            float midRadius = (outerRadius + innerRadius) * 0.5f;
            float ringDepth = outerRadius - innerRadius;
            float outerChord = 2f * outerRadius * Mathf.Sin(Mathf.PI / segCount) + 0.55f;
            float innerChord = 2f * innerRadius * Mathf.Sin(Mathf.PI / segCount) + 0.18f;
            Material glassMat = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f));
            Color brushedSteel = new Color(0.76f, 0.80f, 0.86f);
            Color darkChannel = new Color(0.24f, 0.27f, 0.32f);

            for (int k = 0; k < segCount; k++)
            {
                float midDeg = (k + 0.5f) * segStepDeg;
                float rad = midDeg * Mathf.Deg2Rad;
                Vector3 radialOut = new Vector3(Mathf.Cos(rad), 0f, Mathf.Sin(rad));
                Vector3 tangent = new Vector3(-radialOut.z, 0f, radialOut.x);
                Quaternion rot = Quaternion.LookRotation(-radialOut, Vector3.up);

                // Rotated 2F curved ring balcony deck slab + underside cove light (all registered in UpperFloorOccluders!)
                Vector3 slabPos = center + radialOut * midRadius + Vector3.up * (Floor2Y - 0.28f);
                var deckGo = CreateFloorBox($"{rotundaId}_2FRingDeck_{k}", slabPos, new Vector3(outerChord, 0.56f, ringDepth + 0.4f),
                    MallTerrazzoColor, BrightWhiteLightColor, smoothness: 0.66f, tileScale: 0.62f, ceilingStripIntensity: 0.60f);
                deckGo.transform.rotation = rot;
                Floor2WalkwayCount++;

                var deckMr = deckGo.GetComponent<MeshRenderer>();
                var occ = new OccluderGroup
                {
                    Label = $"{rotundaId}_2FRing_{k}",
                    IsEscalator = false,
                    WorldBounds = new Bounds(slabPos + Vector3.up * 0.4f, new Vector3(outerChord + 1f, 2.0f, outerChord + 1f))
                };
                if (deckMr != null) occ.Renderers.Add(deckMr);

                // Underside bright cove light trim along inner well edge
                Vector3 covePos = center + radialOut * (innerRadius + 0.15f) + Vector3.up * (Floor2Y - 0.38f);
                var coveGo = CreateBox($"{rotundaId}_2FRingCove_{k}", covePos, new Vector3(innerChord, 0.15f, 0.22f), CeilingFixtureWhite, 1.30f);
                coveGo.transform.rotation = rot;
                var coveMr = coveGo.GetComponent<MeshRenderer>();
                if (coveMr != null) occ.Renderers.Add(coveMr);

                // Hoppable 0.92u inner glass railing along the rotunda open well (skip open portals where corridor 2F walkways join!)
                bool inPortalGap = IsAngleInAnyPortal(midDeg, portalDegs, portalHalfDeg * 0.68f);
                if (!inPortalGap)
                {
                    Vector3 railCenter = center + radialOut * (innerRadius + 0.14f) + Vector3.up * Floor2Y;

                    var shoeGo = CreateBox("RotundaRailShoe", railCenter + Vector3.up * 0.05f, new Vector3(innerChord, 0.10f, 0.20f), darkChannel, smoothness: 0.58f, metallic: 0.78f);
                    shoeGo.transform.rotation = rot;
                    occ.Renderers.Add(shoeGo.GetComponent<MeshRenderer>());

                    var pane = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    pane.name = "RotundaRailGlass";
                    pane.transform.SetParent(_mallRoot.transform, false);
                    pane.transform.position = railCenter + Vector3.up * 0.47f;
                    pane.transform.rotation = rot;
                    pane.transform.localScale = new Vector3(innerChord - 0.06f, 0.74f, 0.08f);
                    var pCol = pane.GetComponent<Collider>();
                    if (pCol != null) Destroy(pCol);
                    var paneMr = pane.GetComponent<MeshRenderer>();
                    paneMr.sharedMaterial = glassMat;
                    occ.Renderers.Add(paneMr);

                    var topGo = CreateBox("RotundaRailTop", railCenter + Vector3.up * 0.88f, new Vector3(innerChord + 0.06f, 0.08f, 0.16f), brushedSteel, smoothness: 0.82f, metallic: 0.88f);
                    topGo.transform.rotation = rot;
                    occ.Renderers.Add(topGo.GetComponent<MeshRenderer>());

                    // 3 compact IsRailing WallBoxes along the curved inner rail (hoppable by players & triggers RailingDiver splats!)
                    for (int c = 0; c < 3; c++)
                    {
                        float frac = (c / 2f) - 0.5f;
                        Vector3 pt = railCenter + tangent * (frac * (innerChord - 0.5f));
                        Walls.Add(new WallBox
                        {
                            MinX = pt.x - 0.35f,
                            MaxX = pt.x + 0.35f,
                            MinZ = pt.z - 0.35f,
                            MaxZ = pt.z + 0.35f,
                            MinY = Floor2Y,
                            MaxY = Floor2Y + 0.92f,
                            IsStoreWall = false,
                            IsRailing = true
                        });
                    }
                }

                // Populate the widened 12.5u rotunda 2F balcony ring with potted palms, benches & spawn points!
                if (!inPortalGap && k % 4 == 1)
                {
                    Vector3 propPos = center + radialOut * (outerRadius - 2.2f) + Vector3.up * Floor2Y;
                    var potGo = CreateBox($"{rotundaId}_2FPalmPot_{k}", propPos + Vector3.up * 0.42f, new Vector3(1.15f, 0.84f, 1.15f), new Color(0.84f, 0.82f, 0.78f), smoothness: 0.45f);
                    var trGo = CreateBox($"{rotundaId}_2FPalmTrunk_{k}", propPos + Vector3.up * 1.75f, new Vector3(0.30f, 2.0f, 0.30f), new Color(0.48f, 0.34f, 0.20f), smoothness: 0.25f);
                    var crownGo = CreateBox($"{rotundaId}_2FPalmCrown_{k}", propPos + Vector3.up * 2.85f, new Vector3(1.85f, 0.46f, 1.85f), new Color(0.18f, 0.58f, 0.26f), smoothness: 0.24f);
                    var m1 = potGo.GetComponent<MeshRenderer>(); if (m1 != null) occ.Renderers.Add(m1);
                    var m2 = trGo.GetComponent<MeshRenderer>(); if (m2 != null) occ.Renderers.Add(m2);
                    var m3 = crownGo.GetComponent<MeshRenderer>(); if (m3 != null) occ.Renderers.Add(m3);
                }

                UpperFloorOccluders.Add(occ);

                // Seed 2F spawn points around the widened 12.5u rotunda balcony ring
                if (k % 2 == 1)
                {
                    Vector3 sp = center + radialOut * midRadius + Vector3.up * Floor2Y;
                    Floor2SpawnPoints.Add(sp);
                }
            }
        }

        private void BuildCorridor2FWalkwayStripZ(
            string prefix,
            float centerX,
            float zMin,
            float zMax,
            float wingHalfW,
            float rotSkipMin,
            float rotSkipMax,
            int escSide,
            float escGapZ0,
            float escGapZ1)
        {
            if (zMax - zMin < 4f) return;
            if (rotSkipMin < rotSkipMax)
            {
                if (rotSkipMin > zMin + 3f)
                    BuildCorridor2FWalkwayStripZ($"{prefix}_A", centerX, zMin, Mathf.Min(zMax, rotSkipMin), wingHalfW, 9999f, -9999f, escSide, escGapZ0, escGapZ1);
                if (zMax > rotSkipMax + 3f)
                    BuildCorridor2FWalkwayStripZ($"{prefix}_B", centerX, Mathf.Max(zMin, rotSkipMax), zMax, wingHalfW, 9999f, -9999f, escSide, escGapZ0, escGapZ1);
                return;
            }

            Material glassMat = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f));
            const float railT = 0.26f;

            void BuildOneSideSegmentZ(string segTag, int side, float x0, float x1, float segZ0, float segZ1)
            {
                if (segZ1 - segZ0 < 2.2f) return;
                BuildUpperDeck(segTag, x0, x1, segZ0, segZ1, MallTerrazzoColor);
                float innerX = side < 0 ? (x1 - railT) : x0;
                BuildGlassBalconyRailing($"{segTag}_Rail", innerX, innerX + railT, segZ0, segZ1, alongX: false, glassMat);

                float outerX = side < 0 ? (x0 - 0.35f) : x1;
                Walls.Add(new WallBox
                {
                    MinX = outerX,
                    MaxX = outerX + 0.35f,
                    MinZ = segZ0,
                    MaxZ = segZ1,
                    MinY = Floor2Y,
                    MaxY = Floor2Y + 3.2f,
                    IsStoreWall = false
                });

                RegisterUpperOccluderBox($"{segTag}_Cove",
                    new Vector3(side < 0 ? (x1 - 0.14f) : (x0 + 0.14f), Floor2Y - 0.38f, (segZ0 + segZ1) * 0.5f),
                    new Vector3(0.22f, 0.15f, segZ1 - segZ0 - 0.4f), CeilingFixtureWhite, 1.28f);

                // Populate widened 13.0u 2F corridor walkways with benches, potted palms & active 2F zombie spawn points!
                float spanZ = segZ1 - segZ0;
                int spawnSteps = Mathf.Max(1, Mathf.FloorToInt(spanZ / 22f));
                float midX = (x0 + x1) * 0.5f;
                float decorX = side < 0 ? (x0 + 2.0f) : (x1 - 2.0f);
                for (int s = 0; s < spawnSteps; s++)
                {
                    float tz = Mathf.Lerp(segZ0 + 4.5f, segZ1 - 4.5f, (s + 0.5f) / spawnSteps);
                    Floor2SpawnPoints.Add(new Vector3(midX, Floor2Y, tz));

                    if (spanZ >= 16f && s % 2 == 0)
                    {
                        RegisterUpperOccluderBox($"{segTag}_Bench_{s}",
                            new Vector3(decorX, Floor2Y + 0.44f, tz),
                            new Vector3(0.85f, 0.42f, 3.0f), new Color(0.60f, 0.38f, 0.20f));
                        RegisterUpperOccluderBox($"{segTag}_PalmPot_{s}",
                            new Vector3(decorX, Floor2Y + 0.42f, tz + 2.3f),
                            new Vector3(1.1f, 0.84f, 1.1f), new Color(0.84f, 0.82f, 0.78f));
                        RegisterUpperOccluderBox($"{segTag}_PalmLeaf_{s}",
                            new Vector3(decorX, Floor2Y + 2.15f, tz + 2.3f),
                            new Vector3(1.75f, 0.65f, 1.75f), new Color(0.18f, 0.58f, 0.26f));
                    }
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x0 = side < 0 ? (centerX - wingHalfW) : (centerX + wingHalfW - Walkway2FWidth);
                float x1 = side < 0 ? (centerX - wingHalfW + Walkway2FWidth) : (centerX + wingHalfW);
                string tag = side < 0 ? $"{prefix}_W" : $"{prefix}_E";

                // If a 13.0f-wide inline grand staircase occupies [escGapZ0, escGapZ1] on this side, split the upper deck cleanly around the stairwell!
                if (side == escSide && escGapZ0 < escGapZ1 && escGapZ1 > zMin && escGapZ0 < zMax)
                {
                    if (escGapZ0 > zMin + 2.5f)
                        BuildOneSideSegmentZ($"{tag}_Pre", side, x0, x1, zMin, Mathf.Min(zMax, escGapZ0));
                    if (zMax > escGapZ1 + 2.5f)
                        BuildOneSideSegmentZ($"{tag}_Post", side, x0, x1, Mathf.Max(zMin, escGapZ1), zMax);
                }
                else
                {
                    BuildOneSideSegmentZ(tag, side, x0, x1, zMin, zMax);
                }
            }
        }

        private void BuildCorridor2FWalkwayStripX(
            string prefix,
            float centerZ,
            float xMin,
            float xMax,
            float wingHalfW,
            float rotSkipMin,
            float rotSkipMax,
            int escSide,
            float escGapX0,
            float escGapX1)
        {
            if (xMax - xMin < 4f) return;
            if (rotSkipMin < rotSkipMax)
            {
                if (rotSkipMin > xMin + 3f)
                    BuildCorridor2FWalkwayStripX($"{prefix}_A", centerZ, xMin, Mathf.Min(xMax, rotSkipMin), wingHalfW, 9999f, -9999f, escSide, escGapX0, escGapX1);
                if (xMax > rotSkipMax + 3f)
                    BuildCorridor2FWalkwayStripX($"{prefix}_B", centerZ, Mathf.Max(xMin, rotSkipMax), xMax, wingHalfW, 9999f, -9999f, escSide, escGapX0, escGapX1);
                return;
            }

            Material glassMat = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f));
            const float railT = 0.26f;

            void BuildOneSideSegmentX(string segTag, int side, float z0, float z1, float segX0, float segX1)
            {
                if (segX1 - segX0 < 2.2f) return;
                BuildUpperDeck(segTag, segX0, segX1, z0, z1, MallTerrazzoColor);
                float innerZ = side < 0 ? (z1 - railT) : z0;
                BuildGlassBalconyRailing($"{segTag}_Rail", segX0, segX1, innerZ, innerZ + railT, alongX: true, glassMat);

                float outerZ = side < 0 ? (z0 - 0.35f) : z1;
                Walls.Add(new WallBox
                {
                    MinX = segX0,
                    MaxX = segX1,
                    MinZ = outerZ,
                    MaxZ = outerZ + 0.35f,
                    MinY = Floor2Y,
                    MaxY = Floor2Y + 3.2f,
                    IsStoreWall = false
                });

                RegisterUpperOccluderBox($"{segTag}_Cove",
                    new Vector3((segX0 + segX1) * 0.5f, Floor2Y - 0.38f, side < 0 ? (z1 - 0.14f) : (z0 + 0.14f)),
                    new Vector3(segX1 - segX0 - 0.4f, 0.15f, 0.22f), CeilingFixtureWhite, 1.28f);

                float spanX = segX1 - segX0;
                int spawnSteps = Mathf.Max(1, Mathf.FloorToInt(spanX / 22f));
                float midZ = (z0 + z1) * 0.5f;
                float decorZ = side < 0 ? (z0 + 2.0f) : (z1 - 2.0f);
                for (int s = 0; s < spawnSteps; s++)
                {
                    float tx = Mathf.Lerp(segX0 + 4.5f, segX1 - 4.5f, (s + 0.5f) / spawnSteps);
                    Floor2SpawnPoints.Add(new Vector3(tx, Floor2Y, midZ));

                    if (spanX >= 16f && s % 2 == 0)
                    {
                        RegisterUpperOccluderBox($"{segTag}_Bench_{s}",
                            new Vector3(tx, Floor2Y + 0.44f, decorZ),
                            new Vector3(3.0f, 0.42f, 0.85f), new Color(0.60f, 0.38f, 0.20f));
                        RegisterUpperOccluderBox($"{segTag}_PalmPot_{s}",
                            new Vector3(tx + 2.3f, Floor2Y + 0.42f, decorZ),
                            new Vector3(1.1f, 0.84f, 1.1f), new Color(0.84f, 0.82f, 0.78f));
                        RegisterUpperOccluderBox($"{segTag}_PalmLeaf_{s}",
                            new Vector3(tx + 2.3f, Floor2Y + 2.15f, decorZ),
                            new Vector3(1.75f, 0.65f, 1.75f), new Color(0.18f, 0.58f, 0.26f));
                    }
                }
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float z0 = side < 0 ? (centerZ - wingHalfW) : (centerZ + wingHalfW - Walkway2FWidth);
                float z1 = side < 0 ? (centerZ - wingHalfW + Walkway2FWidth) : (centerZ + wingHalfW);
                string tag = side < 0 ? $"{prefix}_S" : $"{prefix}_N";

                if (side == escSide && escGapX0 < escGapX1 && escGapX1 > xMin && escGapX0 < xMax)
                {
                    if (escGapX0 > xMin + 2.5f)
                        BuildOneSideSegmentX($"{tag}_Pre", side, z0, z1, xMin, Mathf.Min(xMax, escGapX0));
                    if (xMax > escGapX1 + 2.5f)
                        BuildOneSideSegmentX($"{tag}_Post", side, z0, z1, Mathf.Max(xMin, escGapX1), xMax);
                }
                else
                {
                    BuildOneSideSegmentX(tag, side, z0, z1, xMin, xMax);
                }
            }
        }

        private void BuildCrossCorridor2FWalkwaysAndEscalators(
            float atr,
            float wingHalfW,
            float northLen,
            float southLen,
            float eastLen,
            float westLen,
            float[] rotCoordMin,
            float[] rotCoordMax,
            int rotWing0,
            int rotWing1)
        {
            Color stairAccent = new Color(0.80f, 0.83f, 0.88f);
            float stairW = Mathf.Min(StaircaseWidth, Walkway2FWidth); // Exact 13.0f inline with the 13.0f 2F walkway!
            const float stairRun = 29.0f;

            // Secondary GRAND 13.0f-wide staircases with mid-level landings placed cleanly inline with 13.0f 2F corridor walkways!
            float nEscTop = Mathf.Min(northLen - 14f, atr + 38f);
            float nEscBot = nEscTop - stairRun;
            if (rotWing0 == 0 || rotWing1 == 0)
            {
                nEscBot = Mathf.Max(atr + 6f, rotCoordMax[0] + 4.0f);
                nEscTop = Mathf.Min(northLen - 10f, nEscBot + stairRun);
            }
            bool hasNEsc = (nEscTop - nEscBot) >= 18f;
            if (hasNEsc)
            {
                BuildEscalator("GrandStaircase_NorthWing", wingHalfW - stairW, wingHalfW, nEscBot, nEscTop, 2, stairAccent);
            }

            float sEscTop = -Mathf.Min(southLen - 14f, atr + 38f);
            float sEscBot = sEscTop + stairRun;
            if (rotWing0 == 1 || rotWing1 == 1)
            {
                sEscBot = Mathf.Min(-(atr + 6f), rotCoordMin[1] - 4.0f);
                sEscTop = Mathf.Max(-(southLen - 10f), sEscBot - stairRun);
            }
            bool hasSEsc = (sEscBot - sEscTop) >= 18f;
            if (hasSEsc)
            {
                BuildEscalator("GrandStaircase_SouthWing", -wingHalfW, -wingHalfW + stairW, sEscTop, sEscBot, 3, stairAccent);
            }

            float eEscTop = Mathf.Min(eastLen - 14f, atr + 38f);
            float eEscBot = eEscTop - stairRun;
            if (rotWing0 == 2 || rotWing1 == 2)
            {
                eEscBot = Mathf.Max(atr + 6f, rotCoordMax[2] + 4.0f);
                eEscTop = Mathf.Min(eastLen - 10f, eEscBot + stairRun);
            }
            bool hasEEsc = (eEscTop - eEscBot) >= 18f;
            if (hasEEsc)
            {
                BuildEscalator("GrandStaircase_EastWing", eEscBot, eEscTop, wingHalfW - stairW, wingHalfW, 0, stairAccent);
            }

            // Build widened 13.0u-wide 2F perimeter balcony walkways along BOTH outer edges of all 4 corridors!
            // Split cleanly around each inline 13.0u grand staircase stairwell so stairs land directly onto the 2F deck!
            BuildCorridor2FWalkwayStripZ("Walk2F_North", 0f, atr, northLen - 5.5f, wingHalfW, rotCoordMin[0], rotCoordMax[0],
                hasNEsc ? +1 : 0, nEscBot, nEscTop);
            BuildCorridor2FWalkwayStripZ("Walk2F_South", 0f, -(southLen - 5.5f), -atr, wingHalfW, rotCoordMin[1], rotCoordMax[1],
                hasSEsc ? -1 : 0, sEscTop, sEscBot);
            BuildCorridor2FWalkwayStripX("Walk2F_East", 0f, atr, eastLen - 5.5f, wingHalfW, rotCoordMin[2], rotCoordMax[2],
                hasEEsc ? +1 : 0, eEscBot, eEscTop);
            BuildCorridor2FWalkwayStripX("Walk2F_West", 0f, -(westLen - 5.5f), -atr, wingHalfW, rotCoordMin[3], rotCoordMax[3],
                0, 9999f, -9999f);

            // End cross-bridges linking left & right 2F walkways near the exterior glass entrances (safe overlook!)
            Material glassMat = _sharedGlassRailingMat ?? CreateGlassMaterial(new Color(0.64f, 0.86f, 0.98f, 0.36f));
            BuildUpperDeck("Walk2F_NorthEndBridge", -wingHalfW + Walkway2FWidth, wingHalfW - Walkway2FWidth, northLen - 10.5f, northLen - 5.5f, MallTerrazzoColor);
            BuildGlassBalconyRailing("Walk2F_NorthEndRailIn", -wingHalfW + Walkway2FWidth, wingHalfW - Walkway2FWidth, northLen - 10.75f, northLen - 10.5f, true, glassMat);
            BuildGlassBalconyRailing("Walk2F_NorthEndRailOut", -wingHalfW, wingHalfW, northLen - 5.5f, northLen - 5.25f, true, glassMat);

            BuildUpperDeck("Walk2F_SouthEndBridge", -wingHalfW + Walkway2FWidth, wingHalfW - Walkway2FWidth, -(southLen - 5.5f), -(southLen - 10.5f), MallTerrazzoColor);
            BuildGlassBalconyRailing("Walk2F_SouthEndRailIn", -wingHalfW + Walkway2FWidth, wingHalfW - Walkway2FWidth, -(southLen - 10.5f), -(southLen - 10.75f), true, glassMat);
            BuildGlassBalconyRailing("Walk2F_SouthEndRailOut", -wingHalfW, wingHalfW, -(southLen - 5.25f), -(southLen - 5.5f), true, glassMat);

            // 2F corridor walkway bonus chests (strictly outside Food Courts!)
            TryAdd2FWalkwayKioskChest("kiosk_2f_north_walk", "2F NORTH WALKWAY KIOSK", new Vector3(0f, Floor2Y, northLen - 8.0f), new Color(0.24f, 0.92f, 1.00f));
            TryAdd2FWalkwayKioskChest("kiosk_2f_south_walk", "2F SOUTH WALKWAY KIOSK", new Vector3(0f, Floor2Y, -(southLen - 8.0f)), new Color(1.00f, 0.72f, 0.18f));
        }

        private void BuildHMall2FWalkwaysAndEscalators(
            float atr,
            float legX,
            float rotR,
            float wingHalfW,
            float eNorthLen,
            float eSouthLen,
            float wNorthLen,
            float wSouthLen)
        {
            Color stairAccent = new Color(0.80f, 0.83f, 0.88f);
            float stairW = Mathf.Min(StaircaseWidth, Walkway2FWidth); // Exact 13.0f inline with 13.0f 2F walkway!
            const float stairRun = 29.0f;
            float cbEnd = legX - rotR + 1.5f;
            float rotSkip = rotR - 1.2f;

            // 3 secondary GRAND 13.0f-wide staircases with mid-level landings along the East & West parallel H-legs!
            float eEscBot = rotSkip + 8f;
            float eEscTop = Mathf.Min(eNorthLen - 12f, eEscBot + stairRun);
            BuildEscalator("GrandStaircase_HMall_EN", legX + wingHalfW - stairW, legX + wingHalfW, eEscBot, eEscTop, 2, stairAccent);

            float wEscBot = -(rotSkip + 8f);
            float wEscTop = Mathf.Max(-(wSouthLen - 12f), wEscBot - stairRun);
            BuildEscalator("GrandStaircase_HMall_WS", -legX - wingHalfW, -legX - wingHalfW + stairW, wEscTop, wEscBot, 3, stairAccent);

            float eSouthEscBot = -(rotSkip + 8f);
            float eSouthEscTop = Mathf.Max(-(eSouthLen - 12f), eSouthEscBot - stairRun);
            BuildEscalator("GrandStaircase_HMall_ES", legX - wingHalfW, legX - wingHalfW + stairW, eSouthEscTop, eSouthEscBot, 3, stairAccent);

            // Crossbar 2F perimeter walkways linking Grand Court mezzanine straight into both circular rotunda 2F rings!
            BuildCorridor2FWalkwayStripX("Walk2F_CrossbarE", 0f, atr, cbEnd, wingHalfW, 9999f, -9999f, 0, 9999f, -9999f);
            BuildCorridor2FWalkwayStripX("Walk2F_CrossbarW", 0f, -cbEnd, -atr, wingHalfW, 9999f, -9999f, 0, 9999f, -9999f);

            // Parallel East & West N-S H-leg 2F perimeter walkways (splitting cleanly around inline 13.0u grand staircases!)
            BuildCorridor2FWalkwayStripZ("Walk2F_EastLegN", legX, rotSkip, eNorthLen - 5.5f, wingHalfW, 9999f, -9999f, +1, eEscBot, eEscTop);
            BuildCorridor2FWalkwayStripZ("Walk2F_EastLegS", legX, -(eSouthLen - 5.5f), -rotSkip, wingHalfW, 9999f, -9999f, -1, eSouthEscTop, eSouthEscBot);
            BuildCorridor2FWalkwayStripZ("Walk2F_WestLegN", -legX, rotSkip, wNorthLen - 5.5f, wingHalfW, 9999f, -9999f, 0, 9999f, -9999f);
            BuildCorridor2FWalkwayStripZ("Walk2F_WestLegS", -legX, -(wSouthLen - 5.5f), -rotSkip, wingHalfW, 9999f, -9999f, -1, wEscTop, wEscBot);

            TryAdd2FWalkwayKioskChest("kiosk_2f_hmall_east", "2F EAST LEG OVERLOOK KIOSK", new Vector3(legX + wingHalfW - 4.0f, Floor2Y, eNorthLen - 12f), new Color(0.24f, 0.92f, 1.00f));
            TryAdd2FWalkwayKioskChest("kiosk_2f_hmall_west", "2F WEST LEG OVERLOOK KIOSK", new Vector3(-legX - wingHalfW + 4.0f, Floor2Y, -(wSouthLen - 12f)), new Color(1.00f, 0.72f, 0.18f));
        }

        private void TryAdd2FWalkwayKioskChest(string id, string name, Vector3 pos, Color theme)
        {
            if (IsPointInFoodCourt(pos, 1.5f)) return;
            Stores.Add(new StoreRoomInfo
            {
                StoreId = id,
                StoreName = name,
                Archetype = StoreArchetype.Kiosk,
                BoundsXZ = new Rect(pos.x - 3f, pos.z - 3f, 6f, 6f),
                ChestPosition = pos,
                DoorwayPosition = pos,
                ThemeColor = theme,
                FloorLevel = 2,
                LightStyle = StoreLightStyle.BrightWhite
            });
        }

        // =====================================================================
        // SPEC 018 + SPEC 029: CHAOTIC 3D PHYSICS & DESTRUCTIBLE MALL PROPS (<= 96 POOL)
        // Tables, Chairs, TrashCans, WetFloorCones, CardboardStandees, SodaCans,
        // GlassDisplayCases, PottedFerns & Sparking VendingMachines!
        // =====================================================================

        public PhysicsProp SpawnPhysicsProp(PhysicsPropKind kind, Vector3 floorPos, float yaw, Color accentColor)
        {
            if (_physicsPropsRoot == null) return null;
            if (PhysicsProps.Count >= MaxPhysicsProps)
            {
                // Recycle the oldest dispensed SodaCan (or destroyed prop slot) so pool strictly stays <= 96!
                if (kind == PhysicsPropKind.SodaCan)
                {
                    int recycleIdx = -1;
                    for (int i = 0; i < PhysicsProps.Count; i++)
                    {
                        if (PhysicsProps[i].Kind == PhysicsPropKind.SodaCan || PhysicsProps[i].Destroyed)
                        {
                            recycleIdx = i;
                            break;
                        }
                    }
                    if (recycleIdx >= 0)
                    {
                        var old = PhysicsProps[recycleIdx];
                        if (old.Root != null) Destroy(old.Root.gameObject);
                        PhysicsProps.RemoveAt(recycleIdx);
                    }
                    else
                    {
                        return null;
                    }
                }
                else
                {
                    return null;
                }
            }

            float mass, radius, halfH;
            bool isStaticAnchor = false;
            float maxHp = 0f;
            int cansRemaining = 0;

            switch (kind)
            {
                case PhysicsPropKind.Table:
                    mass = 3.4f; radius = 0.76f; halfH = 0.40f;
                    break;
                case PhysicsPropKind.TrashCan:
                    mass = 1.75f; radius = 0.44f; halfH = 0.52f;
                    break;
                case PhysicsPropKind.WetFloorCone:
                    mass = 0.55f; radius = 0.36f; halfH = 0.42f;
                    break;
                case PhysicsPropKind.CardboardStandee:
                    mass = 0.72f; radius = 0.46f; halfH = 0.92f;
                    break;
                case PhysicsPropKind.SodaCan:
                    mass = 0.24f; radius = 0.16f; halfH = 0.16f;
                    break;
                case PhysicsPropKind.GlassDisplayCase:
                    mass = 4.6f; radius = 0.80f; halfH = 0.62f;
                    isStaticAnchor = true;
                    maxHp = 26f;
                    break;
                case PhysicsPropKind.PottedFern:
                    mass = 1.45f; radius = 0.50f; halfH = 0.56f;
                    maxHp = 22f;
                    break;
                case PhysicsPropKind.VendingMachine:
                    mass = 14.0f; radius = 0.90f; halfH = 1.18f;
                    isStaticAnchor = true;
                    maxHp = 9999f;
                    cansRemaining = 8;
                    break;
                default: // Chair
                    mass = 0.95f; radius = 0.40f; halfH = 0.44f;
                    break;
            }

            var root = new GameObject($"PhysicsProp_{kind}_{_nextPhysicsPropId}").transform;
            root.SetParent(_physicsPropsRoot, false);
            Vector3 centerPos = new Vector3(floorPos.x, floorPos.y + halfH, floorPos.z);
            Quaternion initRot = Quaternion.Euler(0f, yaw, 0f);
            root.position = centerPos;
            root.rotation = initRot;

            Transform lidPivot = null;
            GameObject breakableVisual = null;

            switch (kind)
            {
                case PhysicsPropKind.Table:
                    BuildPhysicsTableVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.TrashCan:
                    lidPivot = BuildPhysicsTrashCanVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.WetFloorCone:
                    BuildWetFloorConeVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.CardboardStandee:
                    BuildCardboardStandeeVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.SodaCan:
                    BuildSodaCanVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.GlassDisplayCase:
                    breakableVisual = BuildGlassDisplayCaseVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.PottedFern:
                    breakableVisual = BuildPottedFernVisual(root, halfH, accentColor);
                    break;
                case PhysicsPropKind.VendingMachine:
                    BuildVendingMachineVisual(root, halfH, accentColor);
                    break;
                default:
                    BuildPhysicsChairVisual(root, halfH, accentColor);
                    break;
            }

            Vector3 fwd = initRot * Vector3.forward;
            fwd.y = 0f;
            if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
            else fwd.Normalize();

            var prop = new PhysicsProp
            {
                Id = _nextPhysicsPropId++,
                Kind = kind,
                Position = centerPos,
                BasePosition = centerPos,
                ForwardDir = fwd,
                Velocity = Vector3.zero,
                Orientation = initRot,
                AngularVelocity = Vector3.zero,
                Mass = mass,
                Radius = radius,
                HalfHeight = halfH,
                FloorY = floorPos.y,
                Flipped = false,
                IsStaticAnchor = isStaticAnchor,
                Destroyed = false,
                Hp = maxHp,
                MaxHp = maxHp,
                RattleTimer = 0f,
                DispenseCooldown = 0f,
                CansRemaining = cansRemaining,
                AccentColor = accentColor,
                Root = root,
                LidPivot = lidPivot,
                BreakableVisualRoot = breakableVisual,
                TrashPuffCooldown = 0f
            };
            PhysicsProps.Add(prop);
            return prop;
        }

        private void BuildPhysicsTableVisual(Transform parent, float halfH, Color topColor)
        {
            Color legDark = new Color(0.22f, 0.24f, 0.29f);
            Color rimCol = new Color(0.76f, 0.78f, 0.82f);
            float baseY = -halfH;

            CreateLocalBox("TablePedestalBase", parent, new Vector3(0f, baseY + 0.05f, 0f), new Vector3(0.68f, 0.10f, 0.68f), legDark, 0f, 0.52f, 0.65f);
            CreateLocalBox("TablePedestalLeg", parent, new Vector3(0f, baseY + 0.39f, 0f), new Vector3(0.18f, 0.64f, 0.18f), legDark, 0f, 0.56f, 0.72f);
            CreateLocalBox("TableTopRim", parent, new Vector3(0f, baseY + 0.74f, 0f), new Vector3(1.44f, 0.09f, 1.44f), rimCol, 0f, 0.72f, 0.78f);
            CreateLocalBox("TableTopSurface", parent, new Vector3(0f, baseY + 0.76f, 0f), new Vector3(1.36f, 0.08f, 1.36f), topColor, 0f, 0.64f);
        }

        private void BuildPhysicsChairVisual(Transform parent, float halfH, Color seatColor)
        {
            Color frameChrome = new Color(0.76f, 0.80f, 0.86f);
            float baseY = -halfH;

            // 4 slim metal legs + chunky colorful molded plastic seat & backrest
            CreateLocalBox("ChairLegFL", parent, new Vector3(-0.20f, baseY + 0.22f, 0.20f), new Vector3(0.06f, 0.44f, 0.06f), frameChrome, 0f, 0.78f, 0.82f);
            CreateLocalBox("ChairLegFR", parent, new Vector3(0.20f, baseY + 0.22f, 0.20f), new Vector3(0.06f, 0.44f, 0.06f), frameChrome, 0f, 0.78f, 0.82f);
            CreateLocalBox("ChairLegBL", parent, new Vector3(-0.20f, baseY + 0.22f, -0.20f), new Vector3(0.06f, 0.44f, 0.06f), frameChrome, 0f, 0.78f, 0.82f);
            CreateLocalBox("ChairLegBR", parent, new Vector3(0.20f, baseY + 0.22f, -0.20f), new Vector3(0.06f, 0.44f, 0.06f), frameChrome, 0f, 0.78f, 0.82f);

            CreateLocalBox("ChairSeat", parent, new Vector3(0f, baseY + 0.46f, 0f), new Vector3(0.52f, 0.08f, 0.50f), seatColor, 0f, 0.55f);
            CreateLocalBox("ChairBackPostL", parent, new Vector3(-0.20f, baseY + 0.68f, -0.22f), new Vector3(0.06f, 0.42f, 0.06f), frameChrome, 0f, 0.78f, 0.82f);
            CreateLocalBox("ChairBackPostR", parent, new Vector3(0.20f, baseY + 0.68f, -0.22f), new Vector3(0.06f, 0.42f, 0.06f), frameChrome, 0f, 0.78f, 0.82f);
            CreateLocalBox("ChairBackRest", parent, new Vector3(0f, baseY + 0.78f, -0.23f), new Vector3(0.52f, 0.30f, 0.08f), seatColor, 0f, 0.55f);
        }

        private Transform BuildPhysicsTrashCanVisual(Transform parent, float halfH, Color binColor)
        {
            Color hoodCol = new Color(0.84f, 0.85f, 0.88f);
            Color flapCol = new Color(0.18f, 0.20f, 0.25f);
            Color trayRed = new Color(0.92f, 0.24f, 0.22f);
            float baseY = -halfH;

            // Classic mall food-court trash receptacle with top tray-return deck & swinging trash flap lid!
            CreateLocalBox("TrashBase", parent, new Vector3(0f, baseY + 0.44f, 0f), new Vector3(0.76f, 0.88f, 0.72f), binColor, 0f, 0.42f);
            CreateLocalBox("TrashTrayReturnLip", parent, new Vector3(0f, baseY + 0.92f, 0f), new Vector3(0.84f, 0.08f, 0.80f), hoodCol, 0f, 0.58f);
            CreateLocalBox("TrashTopHood", parent, new Vector3(0f, baseY + 1.08f, -0.06f), new Vector3(0.78f, 0.26f, 0.64f), hoodCol, 0f, 0.58f);
            // Stacked abandoned food tray resting on the tray-return top
            CreateLocalBox("TrashReturnTray", parent, new Vector3(0f, baseY + 1.24f, -0.06f), new Vector3(0.58f, 0.05f, 0.42f), trayRed);

            var lidPivot = new GameObject("SwingingFlapLid").transform;
            lidPivot.SetParent(parent, false);
            lidPivot.localPosition = new Vector3(0f, baseY + 1.06f, 0.28f);
            CreateLocalBox("TrashFlapPanel", lidPivot, new Vector3(0f, -0.10f, 0f), new Vector3(0.52f, 0.20f, 0.06f), flapCol, 0f, 0.50f, 0.65f);
            return lidPivot;
        }

        private void BuildWetFloorConeVisual(Transform parent, float halfH, Color coneYellow)
        {
            Color safetyYellow = new Color(1.00f, 0.84f, 0.08f);
            Color hazardInk = new Color(0.10f, 0.11f, 0.14f);
            Color warnRed = new Color(0.92f, 0.18f, 0.14f);
            float baseY = -halfH;

            // Classic bright yellow folding CAUTION WET FLOOR A-frame sign!
            var frontPanel = CreateLocalBox("WetConeFront", parent, new Vector3(0f, baseY + 0.42f, 0.11f), new Vector3(0.46f, 0.82f, 0.045f), safetyYellow, 0.12f, 0.58f);
            frontPanel.transform.localRotation = Quaternion.Euler(-14f, 0f, 0f);
            var backPanel = CreateLocalBox("WetConeBack", parent, new Vector3(0f, baseY + 0.42f, -0.11f), new Vector3(0.46f, 0.82f, 0.045f), safetyYellow, 0.12f, 0.58f);
            backPanel.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            // Top handle hinge + red warning hazard band + dark slip icon block
            CreateLocalBox("WetConeHinge", parent, new Vector3(0f, baseY + 0.82f, 0f), new Vector3(0.44f, 0.07f, 0.09f), safetyYellow, 0.10f, 0.55f);
            CreateLocalBox("WetConeWarnF", parent, new Vector3(0f, baseY + 0.48f, 0.135f), new Vector3(0.24f, 0.22f, 0.02f), warnRed, 0.18f);
            CreateLocalBox("WetConeGlyphF", parent, new Vector3(0f, baseY + 0.48f, 0.148f), new Vector3(0.10f, 0.14f, 0.015f), hazardInk);
            CreateLocalBox("WetConeWarnB", parent, new Vector3(0f, baseY + 0.48f, -0.135f), new Vector3(0.24f, 0.22f, 0.02f), warnRed, 0.18f);
            CreateLocalBox("WetConeBandF", parent, new Vector3(0f, baseY + 0.22f, 0.175f), new Vector3(0.38f, 0.09f, 0.02f), hazardInk);
        }

        private void BuildCardboardStandeeVisual(Transform parent, float halfH, Color accentColor)
        {
            Color cardboardBack = new Color(0.68f, 0.54f, 0.36f);
            Color skinTone = new Color(1.00f, 0.82f, 0.68f);
            Color whiteTrim = new Color(0.96f, 0.97f, 0.99f);
            float baseY = -halfH;

            // Cardboard promo cutout standee w/ folded back easel strut & bright colorful movie/sale graphic!
            CreateLocalBox("StandeeBaseFoot", parent, new Vector3(0f, baseY + 0.04f, -0.06f), new Vector3(0.76f, 0.06f, 0.46f), cardboardBack, 0f, 0.22f);
            var strut = CreateLocalBox("StandeeEaselStrut", parent, new Vector3(0f, baseY + 0.62f, -0.22f), new Vector3(0.18f, 1.18f, 0.05f), cardboardBack, 0f, 0.20f);
            strut.transform.localRotation = Quaternion.Euler(14f, 0f, 0f);
            // Main cutout silhouette board + comic graphic stripes + top head crest
            CreateLocalBox("StandeeBoard", parent, new Vector3(0f, baseY + 0.88f, 0.02f), new Vector3(0.94f, 1.62f, 0.06f), whiteTrim, 0.10f, 0.42f);
            CreateLocalBox("StandeeGraphicBody", parent, new Vector3(0f, baseY + 0.78f, 0.055f), new Vector3(0.80f, 1.12f, 0.025f), accentColor, 0.22f, 0.48f);
            CreateLocalBox("StandeeGraphicHead", parent, new Vector3(0f, baseY + 1.50f, 0.055f), new Vector3(0.44f, 0.40f, 0.028f), skinTone, 0.05f, 0.35f);
            CreateLocalBox("StandeeSaleBanner", parent, new Vector3(0f, baseY + 0.30f, 0.068f), new Vector3(0.86f, 0.26f, 0.025f), new Color(1.00f, 0.84f, 0.16f), 0.35f);
        }

        private void BuildSodaCanVisual(Transform parent, float halfH, Color canColor)
        {
            Color aluminum = new Color(0.86f, 0.89f, 0.94f);
            Color stripeCol = new Color(0.98f, 0.98f, 0.99f);
            // Colorful aluminum soda can (pure chaotic physics fun — ZERO free heal!)
            CreateOrganicPart("SodaCanBody", OrganicMeshKind.Cylinder, parent, Vector3.zero, new Vector3(0.24f, 0.32f, 0.24f), canColor, emissiveStrength: 0.18f, smoothness: 0.78f, metallic: 0.65f);
            CreateOrganicPart("SodaCanStripe", OrganicMeshKind.Cylinder, parent, new Vector3(0f, 0.02f, 0f), new Vector3(0.248f, 0.08f, 0.248f), stripeCol, emissiveStrength: 0.10f, smoothness: 0.72f, metallic: 0.45f);
            CreateOrganicPart("SodaCanTopRim", OrganicMeshKind.Cylinder, parent, new Vector3(0f, 0.165f, 0f), new Vector3(0.21f, 0.025f, 0.21f), aluminum, smoothness: 0.88f, metallic: 0.90f);
            CreateOrganicPart("SodaCanBotRim", OrganicMeshKind.Cylinder, parent, new Vector3(0f, -0.165f, 0f), new Vector3(0.21f, 0.025f, 0.21f), aluminum, smoothness: 0.88f, metallic: 0.90f);
        }

        private GameObject BuildGlassDisplayCaseVisual(Transform parent, float halfH, Color accentColor)
        {
            Color walnut = new Color(0.42f, 0.28f, 0.18f);
            Color brass = new Color(0.88f, 0.72f, 0.30f);
            Color velvet = new Color(0.14f, 0.16f, 0.26f);
            float baseY = -halfH;

            // Permanent walnut + brass pedestal plinth (remains after glass vitrine shatters!)
            CreateLocalBox("DisplayBrassKick", parent, new Vector3(0f, baseY + 0.08f, 0f), new Vector3(1.52f, 0.16f, 1.06f), brass, 0f, 0.84f, 0.86f);
            CreateLocalBox("DisplayWoodBase", parent, new Vector3(0f, baseY + 0.42f, 0f), new Vector3(1.44f, 0.56f, 0.98f), walnut, 0f, 0.52f);
            CreateLocalBox("DisplayVelvetPad", parent, new Vector3(0f, baseY + 0.72f, 0f), new Vector3(1.32f, 0.06f, 0.86f), velvet, 0f, 0.25f);

            // Breakable upper glass vitrine hood + shimmering jewelry/watch merch inside!
            var glassRoot = new GameObject("BreakableGlassVitrine");
            glassRoot.transform.SetParent(parent, false);

            var glassHood = GameObject.CreatePrimitive(PrimitiveType.Cube);
            glassHood.name = "GlassVitrineCube";
            glassHood.transform.SetParent(glassRoot.transform, false);
            glassHood.transform.localPosition = new Vector3(0f, baseY + 1.08f, 0f);
            glassHood.transform.localScale = new Vector3(1.38f, 0.68f, 0.92f);
            var gCol = glassHood.GetComponent<Collider>();
            if (gCol != null) Destroy(gCol);
            var gMr = glassHood.GetComponent<MeshRenderer>();
            gMr.sharedMaterial = _sharedStorefrontGlassMat != null ? _sharedStorefrontGlassMat : CreateGlassMaterial(new Color(0.72f, 0.94f, 1.00f, 0.34f), 0.92f);
            gMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Slim brass corner mullions & glistening display wares inside
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    CreateLocalBox($"CaseMullion_{sx}_{sz}", glassRoot.transform, new Vector3(sx * 0.68f, baseY + 1.08f, sz * 0.45f), new Vector3(0.05f, 0.70f, 0.05f), brass, 0.08f, 0.84f, 0.86f);
                }
            }
            CreateLocalBox("CaseTopTrim", glassRoot.transform, new Vector3(0f, baseY + 1.43f, 0f), new Vector3(1.42f, 0.045f, 0.96f), brass, 0.12f, 0.84f, 0.86f);
            CreateOrganicPart("DisplayGemL", OrganicMeshKind.Head, glassRoot.transform, new Vector3(-0.36f, baseY + 0.88f, 0f), new Vector3(0.24f, 0.24f, 0.24f), accentColor, emissiveStrength: 0.75f, smoothness: 0.92f);
            CreateOrganicPart("DisplayGemM", OrganicMeshKind.Head, glassRoot.transform, new Vector3(0f, baseY + 0.94f, 0f), new Vector3(0.28f, 0.30f, 0.28f), new Color(1.00f, 0.88f, 0.26f), emissiveStrength: 0.85f, smoothness: 0.92f);
            CreateOrganicPart("DisplayGemR", OrganicMeshKind.Head, glassRoot.transform, new Vector3(0.36f, baseY + 0.88f, 0f), new Vector3(0.24f, 0.24f, 0.24f), new Color(0.32f, 0.94f, 1.00f), emissiveStrength: 0.75f, smoothness: 0.92f);

            return glassRoot;
        }

        private GameObject BuildPottedFernVisual(Transform parent, float halfH, Color leafColor)
        {
            Color terracotta = new Color(0.76f, 0.36f, 0.20f);
            Color terracottaRim = new Color(0.84f, 0.44f, 0.26f);
            Color soilDark = new Color(0.24f, 0.17f, 0.12f);
            Color fernLight = Color.Lerp(leafColor, new Color(0.44f, 0.92f, 0.34f), 0.45f);
            float baseY = -halfH;

            // Entire terracotta pot + lush cascading fern fronds (cracks & bursts into leaves when blasted!)
            var fernRoot = new GameObject("BreakablePottedFern");
            fernRoot.transform.SetParent(parent, false);

            CreateOrganicPart("FernPotBody", OrganicMeshKind.Cylinder, fernRoot.transform, new Vector3(0f, baseY + 0.28f, 0f), new Vector3(0.68f, 0.56f, 0.68f), terracotta, smoothness: 0.28f);
            CreateOrganicPart("FernPotRim", OrganicMeshKind.Cylinder, fernRoot.transform, new Vector3(0f, baseY + 0.55f, 0f), new Vector3(0.78f, 0.11f, 0.78f), terracottaRim, smoothness: 0.30f);
            CreateOrganicPart("FernSoil", OrganicMeshKind.Cylinder, fernRoot.transform, new Vector3(0f, baseY + 0.57f, 0f), new Vector3(0.62f, 0.06f, 0.62f), soilDark, smoothness: 0.12f);
            CreateOrganicPart("FernCrownCore", OrganicMeshKind.Sphere, fernRoot.transform, new Vector3(0f, baseY + 0.76f, 0f), new Vector3(0.62f, 0.42f, 0.62f), leafColor, smoothness: 0.22f);

            for (int f = 0; f < 6; f++)
            {
                float ang = f * 60f;
                Quaternion rot = Quaternion.Euler(36f, ang, 0f);
                Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
                CreateOrganicPart($"FernFrond_{f}", OrganicMeshKind.Capsule, fernRoot.transform,
                    new Vector3(dir.x * 0.34f, baseY + 0.92f, dir.z * 0.34f),
                    new Vector3(0.22f, 0.68f, 0.12f),
                    (f % 2 == 0) ? leafColor : fernLight,
                    rot,
                    smoothness: 0.26f);
            }
            return fernRoot;
        }

        private void BuildVendingMachineVisual(Transform parent, float halfH, Color bodyColor)
        {
            Color chromeTrim = new Color(0.84f, 0.88f, 0.93f);
            Color darkChute = new Color(0.11f, 0.13f, 0.17f);
            Color glowPanel = Color.Lerp(bodyColor, new Color(1.00f, 0.94f, 0.82f), 0.52f);
            float baseY = -halfH;

            // Tall glowing 90s mall soda vending machine (shooting/ramming sparks & spits colorful bouncing soda cans!)
            CreateLocalBox("VendingChassis", parent, new Vector3(0f, baseY + 1.18f, 0f), new Vector3(1.48f, 2.36f, 0.96f), bodyColor, 0.06f, 0.62f);
            CreateLocalBox("VendingTrimTop", parent, new Vector3(0f, baseY + 2.38f, 0.02f), new Vector3(1.54f, 0.10f, 1.02f), chromeTrim, 0.05f, 0.82f, 0.84f);
            CreateLocalBox("VendingGlowFront", parent, new Vector3(-0.14f, baseY + 1.46f, 0.49f), new Vector3(0.96f, 1.38f, 0.05f), glowPanel, 1.35f, 0.72f);
            // Illuminated selection buttons + coin bezel + bottom dispense chute
            CreateLocalBox("VendingButtonStrip", parent, new Vector3(0.50f, baseY + 1.42f, 0.495f), new Vector3(0.24f, 0.92f, 0.06f), darkChute, 0f, 0.65f);
            for (int b = 0; b < 4; b++)
            {
                Color btnCol = b == 0 ? new Color(1f, 0.26f, 0.22f) : (b == 1 ? new Color(0.22f, 0.82f, 1f) : (b == 2 ? new Color(0.32f, 0.96f, 0.36f) : new Color(1f, 0.78f, 0.14f)));
                CreateLocalBox($"VendBtn_{b}", parent, new Vector3(0.50f, baseY + 1.72f - b * 0.20f, 0.53f), new Vector3(0.14f, 0.11f, 0.03f), btnCol, 1.20f);
            }
            CreateLocalBox("VendingChute", parent, new Vector3(-0.08f, baseY + 0.42f, 0.495f), new Vector3(1.06f, 0.34f, 0.08f), darkChute, 0f, 0.55f);
        }

        private void PopulateMallWideDestructibleProps(System.Random rng)
        {
            if (_physicsPropsRoot == null) return;

            Color[] standeeColors =
            {
                new Color(0.96f, 0.26f, 0.52f), // Hot pink arcade promo
                new Color(0.18f, 0.84f, 1.00f), // Cyan summer blockbuster
                new Color(1.00f, 0.62f, 0.12f), // Orange sports mega-sale
                new Color(0.58f, 0.32f, 0.98f)  // Electric purple music release
            };
            Color[] vendingColors =
            {
                new Color(0.92f, 0.16f, 0.20f), // Classic Cola Red
                new Color(0.14f, 0.52f, 0.96f), // Glacier Soda Blue
                new Color(0.18f, 0.76f, 0.34f), // Citrus Blast Green
                new Color(0.96f, 0.52f, 0.12f)  // Orange Fizz
            };
            Color[] fernColors =
            {
                new Color(0.16f, 0.58f, 0.22f),
                new Color(0.20f, 0.66f, 0.26f),
                new Color(0.14f, 0.52f, 0.20f)
            };
            Color[] gemColors =
            {
                new Color(0.96f, 0.28f, 0.66f),
                new Color(0.26f, 0.90f, 1.00f),
                new Color(0.40f, 0.96f, 0.52f)
            };

            // Keep ~16 slots of headroom below MaxPhysicsProps (96) so VendingMachines can spit fresh SodaCans immediately!
            int initialPropBudget = MaxPhysicsProps - 14;

            bool TryPlaceMallProp(PhysicsPropKind kind, Vector3 rawPos, float yaw, Color col, float wallMargin = 0.95f)
            {
                if (PhysicsProps.Count >= initialPropBudget) return false;
                Vector2 res = ResolveWallsXZ(rawPos.x, rawPos.z, wallMargin, rawPos.y);
                if (!IsPointInsideMallInterior(res.x, res.y, -0.5f)) return false;
                if (IsPointInFoodCourt(new Vector3(res.x, rawPos.y, res.y), 1.0f)) return false;
                // Don't block Control Room PATROL doorway or Stage Exit Door
                if ((new Vector2(res.x - ControlRoomDoorCenter.x, res.y - ControlRoomDoorCenter.z)).sqrMagnitude < 5.2f * 5.2f) return false;
                if ((new Vector2(res.x - StageExitDoorPos.x, res.y - StageExitDoorPos.z)).sqrMagnitude < 5.5f * 5.5f) return false;
                // Avoid stacking on top of an existing PhysicsProp
                for (int i = 0; i < PhysicsProps.Count; i++)
                {
                    float dx = PhysicsProps[i].Position.x - res.x;
                    float dz = PhysicsProps[i].Position.z - res.y;
                    if (dx * dx + dz * dz < 2.2f * 2.2f) return false;
                }
                float fy = SampleFloorHeight(res.x, res.y, out _, rawPos.y);
                if (Mathf.Abs(fy - rawPos.y) > 0.85f) return false;
                return SpawnPhysicsProp(kind, new Vector3(res.x, fy, res.y), yaw, col) != null;
            }

            // 1. Interactive Glowing Concourse Vending Machines (Grand Court flanks + main wing corridors!)
            Vector3[] vendingSpots =
            {
                new Vector3(MezOuter - 2.2f, 0f, 11.5f),
                new Vector3(-MezOuter + 2.2f, 0f, -11.5f),
                new Vector3(-11.5f, 0f, MezOuter - 2.2f),
                new Vector3(WingHalfW - 2.1f, 0f, MezOuter + 36f),
                new Vector3(-WingHalfW + 2.1f, 0f, -(MezOuter + 36f)),
                new Vector3(MezOuter + 38f, 0f, WingHalfW - 2.1f)
            };
            float[] vendingYaws = { -90f, 90f, 180f, -90f, 90f, 180f };
            for (int v = 0; v < vendingSpots.Length; v++)
            {
                TryPlaceMallProp(PhysicsPropKind.VendingMachine, vendingSpots[v], vendingYaws[v], vendingColors[v % vendingColors.Length], 1.05f);
            }

            // 2. Breakable Glass Display Cases in Grand Court showcase islands & near retail corridors/stores
            Vector3[] glassCaseSpots =
            {
                new Vector3(16.5f, 0f, 16.5f),
                new Vector3(-16.5f, 0f, 16.5f),
                new Vector3(-16.5f, 0f, -16.5f),
                new Vector3(16.5f, 0f, -16.5f),
                new Vector3(6.5f, 0f, MezOuter + 22f),
                new Vector3(-6.5f, 0f, -(MezOuter + 22f)),
                new Vector3(MezOuter + 24f, 0f, 6.5f),
                new Vector3(-(MezOuter + 24f), 0f, -6.5f)
            };
            for (int g = 0; g < glassCaseSpots.Length; g++)
            {
                TryPlaceMallProp(PhysicsPropKind.GlassDisplayCase, glassCaseSpots[g], (g % 2 == 0) ? 0f : 90f, gemColors[g % gemColors.Length], 1.0f);
            }

            // 3. Bright Yellow CAUTION WET FLOOR A-Frame Cones near the fountain, corridors & restroom approaches!
            Vector3[] coneSpots =
            {
                new Vector3(9.5f, 0f, 5.5f),
                new Vector3(-9.5f, 0f, 6.2f),
                new Vector3(8.5f, 0f, -8.5f),
                new Vector3(-8.5f, 0f, -7.8f),
                new Vector3(4.5f, 0f, MezOuter + 14f),
                new Vector3(-5.0f, 0f, -(MezOuter + 14f)),
                new Vector3(MezOuter + 16f, 0f, -4.5f),
                new Vector3(-(MezOuter + 16f), 0f, 4.5f)
            };
            for (int c = 0; c < coneSpots.Length; c++)
            {
                TryPlaceMallProp(PhysicsPropKind.WetFloorCone, coneSpots[c], (float)(rng.NextDouble() * 360.0), new Color(1.00f, 0.84f, 0.08f), 0.55f);
            }

            // 4. Cardboard Promo Standees outside storefronts & Grand Court wings!
            int standeeIdx = 0;
            for (int s = 0; s < Stores.Count && standeeIdx < 7; s++)
            {
                var st = Stores[s];
                if (st.FloorLevel != 1 || st.Archetype == StoreArchetype.FoodCourt || st.Archetype == StoreArchetype.Restroom) continue;
                Vector3 doorPos = st.DoorwayPosition;
                Vector3 sideOff = new Vector3((standeeIdx % 2 == 0 ? 1f : -1f) * 2.6f, 0f, 1.4f);
                if (TryPlaceMallProp(PhysicsPropKind.CardboardStandee, doorPos + sideOff, (float)(rng.NextDouble() * 360.0), standeeColors[standeeIdx % standeeColors.Length], 0.65f))
                {
                    standeeIdx++;
                }
            }
            // Fallback Grand Court standees if store loop placed fewer than 4
            Vector3[] fallbackStandees =
            {
                new Vector3(21.5f, 0f, 3.5f),
                new Vector3(-21.5f, 0f, -3.5f),
                new Vector3(3.5f, 0f, 21.5f),
                new Vector3(-3.5f, 0f, -21.5f)
            };
            for (int k = 0; k < fallbackStandees.Length && standeeIdx < 6; k++)
            {
                if (TryPlaceMallProp(PhysicsPropKind.CardboardStandee, fallbackStandees[k], k * 75f, standeeColors[standeeIdx % standeeColors.Length], 0.65f))
                {
                    standeeIdx++;
                }
            }

            // 5. Potted Storefront Ferns flanking Grand Court columns & store entrances (crack w/ green leaf bursts!)
            float colOff = WellHalf + 3.4f;
            Vector3[] fernSpots =
            {
                new Vector3(colOff, 0f, colOff - 3.0f),
                new Vector3(-colOff, 0f, colOff - 3.0f),
                new Vector3(colOff, 0f, -colOff + 3.0f),
                new Vector3(-colOff, 0f, -colOff + 3.0f),
                new Vector3(WingHalfW - 2.6f, 0f, MezOuter + 8f),
                new Vector3(-WingHalfW + 2.6f, 0f, MezOuter + 8f),
                new Vector3(MezOuter + 10f, 0f, WingHalfW - 2.6f),
                new Vector3(-(MezOuter + 10f), 0f, -WingHalfW + 2.6f)
            };
            for (int f = 0; f < fernSpots.Length; f++)
            {
                TryPlaceMallProp(PhysicsPropKind.PottedFern, fernSpots[f], f * 42f, fernColors[f % fernColors.Length], 0.70f);
            }
        }

        public void TickPhysicsProps(float dt)
        {
            TickPhysicsPropsInternal(dt, hasFocus: false, focusPos: Vector3.zero);
        }

        public void TickPhysicsProps(float dt, Vector3 focusPos)
        {
            TickPhysicsPropsInternal(dt, hasFocus: true, focusPos: focusPos);
        }

        private void TickPhysicsPropsInternal(float dt, bool hasFocus, Vector3 focusPos)
        {
            UpdateTrashPuffs(dt);
            UpdatePropDebris(dt);
            if (PhysicsProps.Count == 0) return;

            const float gravity = 24.0f;
            const float cullDistSq = 78f * 78f;
            int count = PhysicsProps.Count;

            for (int i = 0; i < count; i++)
            {
                var p = PhysicsProps[i];
                if (p.TrashPuffCooldown > 0f) p.TrashPuffCooldown = Mathf.Max(0f, p.TrashPuffCooldown - dt);
                if (p.DispenseCooldown > 0f) p.DispenseCooldown = Mathf.Max(0f, p.DispenseCooldown - dt);

                if (p.Destroyed)
                {
                    continue;
                }

                // Static anchored props (VendingMachine & intact GlassDisplayCase) rattle on impact without sliding away!
                if (p.IsStaticAnchor)
                {
                    if (p.RattleTimer > 0f)
                    {
                        p.RattleTimer = Mathf.Max(0f, p.RattleTimer - dt);
                        if (p.Root != null)
                        {
                            float shake = p.RattleTimer * 0.42f;
                            float jx = Mathf.Sin(Time.time * 74f + p.Id) * shake;
                            float jz = Mathf.Cos(Time.time * 68f + p.Id * 1.7f) * shake;
                            p.Root.position = p.BasePosition + new Vector3(jx, Mathf.Abs(jx) * 0.35f, jz);
                            p.Root.rotation = p.Orientation * Quaternion.Euler(jz * 28f, 0f, -jx * 32f);
                        }
                    }
                    else if (p.Root != null && (p.Root.position - p.BasePosition).sqrMagnitude > 0.0001f)
                    {
                        p.Root.position = p.BasePosition;
                        p.Root.rotation = p.Orientation;
                    }
                    continue;
                }

                // Distance-cull far-away sleeping mobile props so frame rate stays silky smooth!
                bool isSleeping = p.Velocity.sqrMagnitude < 0.002f && p.AngularVelocity.sqrMagnitude < 0.5f;
                if (hasFocus && isSleeping)
                {
                    float fdx = p.Position.x - focusPos.x;
                    float fdz = p.Position.z - focusPos.z;
                    if (fdx * fdx + fdz * fdz > cullDistSq)
                    {
                        continue;
                    }
                }

                float floorY = SampleFloorHeight(p.Position.x, p.Position.z, out _, p.Position.y);
                p.FloorY = floorY;

                // Determine resting center height above floor (slightly lower when tipped on side!)
                Vector3 upVec = p.Orientation * Vector3.up;
                float upDot = Vector3.Dot(upVec, Vector3.up);
                p.Flipped = upDot < 0.65f;
                float supportH = Mathf.Lerp(p.Radius * 0.72f, p.HalfHeight, Mathf.Abs(upDot));
                float restY = floorY + supportH;

                bool airborne = p.Position.y > restY + 0.025f || p.Velocity.y > 0.08f;
                if (airborne)
                {
                    p.Velocity.y -= gravity * dt;
                }

                // Skip expensive integration if sleeping cleanly on the floor
                if (!airborne && isSleeping)
                {
                    p.Velocity = Vector3.zero;
                    p.AngularVelocity = Vector3.zero;
                    p.Position.y = restY;
                    if (p.Root != null)
                    {
                        p.Root.position = p.Position;
                        p.Root.rotation = p.Orientation;
                    }
                    continue;
                }

                // Integrate position
                p.Position += p.Velocity * dt;

                // Resolve mall walls so props bounce cleanly off counters/walls instead of clipping out of bounds
                Vector2 wallRes = ResolveWallsXZ(p.Position.x, p.Position.z, p.Radius, p.Position.y);
                float pushX = wallRes.x - p.Position.x;
                float pushZ = wallRes.y - p.Position.z;
                if (pushX * pushX + pushZ * pushZ > 0.0004f)
                {
                    p.Position.x = wallRes.x;
                    p.Position.z = wallRes.y;
                    Vector2 n = new Vector2(pushX, pushZ).normalized;
                    float vn = p.Velocity.x * n.x + p.Velocity.z * n.y;
                    if (vn < 0f)
                    {
                        float wallRest = p.Kind == PhysicsPropKind.SodaCan ? 1.65f : 1.48f;
                        p.Velocity.x -= wallRest * vn * n.x;
                        p.Velocity.z -= wallRest * vn * n.y;
                        p.AngularVelocity += new Vector3(n.y * 140f, UnityEngine.Random.Range(-120f, 120f), -n.x * 140f);
                        if (-vn > 2.8f) AudioSynth.Instance?.PlayPropClatter(Mathf.Clamp01(-vn / 11f));
                    }
                }

                // Floor impact bounce + clatter SFX!
                floorY = SampleFloorHeight(p.Position.x, p.Position.z, out _, p.Position.y);
                restY = floorY + supportH;
                if (p.Position.y <= restY)
                {
                    p.Position.y = restY;
                    if (p.Velocity.y < -1.2f)
                    {
                        float impact = -p.Velocity.y;
                        float bounce;
                        switch (p.Kind)
                        {
                            case PhysicsPropKind.Table:            bounce = 0.24f; break;
                            case PhysicsPropKind.SodaCan:          bounce = 0.54f; break;
                            case PhysicsPropKind.WetFloorCone:     bounce = 0.42f; break;
                            case PhysicsPropKind.CardboardStandee: bounce = 0.30f; break;
                            default:                               bounce = 0.36f; break;
                        }
                        p.Velocity.y = impact * bounce;
                        p.Velocity.x *= (p.Kind == PhysicsPropKind.SodaCan ? 0.90f : 0.84f);
                        p.Velocity.z *= (p.Kind == PhysicsPropKind.SodaCan ? 0.90f : 0.84f);
                        if (impact > 2.0f)
                        {
                            if (p.Kind == PhysicsPropKind.SodaCan)
                                AudioSynth.Instance?.PlayClang();
                            else
                                AudioSynth.Instance?.PlayPropClatter(Mathf.Clamp01(impact / 10f));

                            if (p.Kind == PhysicsPropKind.TrashCan && p.TrashPuffCooldown <= 0f)
                            {
                                SpawnTrashPuffBurst(p.Position, p.Velocity, 4);
                                p.TrashPuffCooldown = 0.55f;
                            }
                        }
                    }
                    else
                    {
                        p.Velocity.y = 0f;
                    }

                    // Floor friction & angular drag
                    float dragRate = p.Kind == PhysicsPropKind.Table ? 4.8f
                        : (p.Kind == PhysicsPropKind.SodaCan ? 1.85f : (p.Kind == PhysicsPropKind.WetFloorCone ? 2.6f : 3.4f));
                    float linDrag = Mathf.Exp(-dragRate * dt);
                    p.Velocity.x *= linDrag;
                    p.Velocity.z *= linDrag;
                    float angDrag = Mathf.Exp(-(p.Kind == PhysicsPropKind.SodaCan ? 2.2f : 4.2f) * dt);
                    p.AngularVelocity *= angDrag;

                    // Gently settle upright ONLY if barely tilted; tipped/flipped props STAY dramatically tumbled!
                    if (p.Kind != PhysicsPropKind.SodaCan && upDot > 0.86f && p.AngularVelocity.sqrMagnitude < 900f)
                    {
                        Vector3 fwd = p.Orientation * Vector3.forward;
                        fwd.y = 0f;
                        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
                        Quaternion upright = Quaternion.LookRotation(fwd.normalized, Vector3.up);
                        p.Orientation = Quaternion.Slerp(p.Orientation, upright, Mathf.Clamp01(6f * dt));
                    }
                }
                else
                {
                    // Light air drag
                    float airDrag = Mathf.Exp(-0.45f * dt);
                    p.Velocity.x *= airDrag;
                    p.Velocity.z *= airDrag;
                }

                // Integrate 3D tumble rotation via quaternion step
                float angSpeed = p.AngularVelocity.magnitude;
                if (angSpeed > 0.1f)
                {
                    Quaternion deltaRot = Quaternion.AngleAxis(angSpeed * dt, p.AngularVelocity / angSpeed);
                    p.Orientation = (deltaRot * p.Orientation).normalized;
                }

                // Re-evaluate Flipped state & swing trash can flap lid dynamically
                p.Flipped = Vector3.Dot(p.Orientation * Vector3.up, Vector3.up) < 0.65f;
                if (p.LidPivot != null)
                {
                    float flapSwing = Mathf.Clamp(p.Velocity.magnitude * 6.5f + (p.Flipped ? 42f : 0f), 0f, 65f);
                    p.LidPivot.localRotation = Quaternion.Euler(-flapSwing * Mathf.Abs(Mathf.Sin(Time.time * 9f + p.Id)), 0f, 0f);
                }

                if (p.Root != null)
                {
                    p.Root.position = p.Position;
                    p.Root.rotation = p.Orientation;
                }
            }

            // Elastic prop-to-prop domino bowling collisions (fast O(N^2) for N <= 96, skipping static/destroyed/sleeping pairs!)
            for (int i = 0; i < count; i++)
            {
                var a = PhysicsProps[i];
                if (a.Destroyed || a.IsStaticAnchor) continue;
                bool aSleep = a.Velocity.sqrMagnitude < 0.004f;
                for (int j = i + 1; j < count; j++)
                {
                    var b = PhysicsProps[j];
                    if (b.Destroyed || b.IsStaticAnchor) continue;
                    if (aSleep && b.Velocity.sqrMagnitude < 0.004f) continue;
                    if (Mathf.Abs(a.Position.y - b.Position.y) > 1.35f) continue;

                    float dx = b.Position.x - a.Position.x;
                    float dz = b.Position.z - a.Position.z;
                    float minD = a.Radius + b.Radius;
                    float dSq = dx * dx + dz * dz;
                    if (dSq >= minD * minD || dSq < 0.0001f) continue;

                    float d = Mathf.Sqrt(dSq);
                    float nx = dx / d;
                    float nz = dz / d;
                    float overlap = minD - d;

                    float invMa = 1f / Mathf.Max(0.20f, a.Mass);
                    float invMb = 1f / Mathf.Max(0.20f, b.Mass);
                    float invSum = invMa + invMb;

                    a.Position.x -= nx * overlap * (invMa / invSum);
                    a.Position.z -= nz * overlap * (invMa / invSum);
                    b.Position.x += nx * overlap * (invMb / invSum);
                    b.Position.z += nz * overlap * (invMb / invSum);

                    float rvx = b.Velocity.x - a.Velocity.x;
                    float rvz = b.Velocity.z - a.Velocity.z;
                    float relNormal = rvx * nx + rvz * nz;
                    if (relNormal < 0f)
                    {
                        float jImp = -(1.42f * relNormal) / invSum;
                        a.Velocity.x -= jImp * invMa * nx;
                        a.Velocity.z -= jImp * invMa * nz;
                        b.Velocity.x += jImp * invMb * nx;
                        b.Velocity.z += jImp * invMb * nz;

                        // Tumble spin transfer on hard domino collisions!
                        float hitSpd = -relNormal;
                        if (hitSpd > 1.8f)
                        {
                            a.AngularVelocity += new Vector3(-nz * hitSpd * 34f, 0f, nx * hitSpd * 34f);
                            b.AngularVelocity += new Vector3(nz * hitSpd * 42f, 0f, -nx * hitSpd * 42f);
                            b.Velocity.y = Mathf.Max(b.Velocity.y, Mathf.Min(4.2f, hitSpd * 0.28f));
                            if (hitSpd > 3.2f) AudioSynth.Instance?.PlayPropClatter(Mathf.Clamp01(hitSpd / 12f));
                        }
                    }
                }
            }
        }

        private bool TriggerSpecialDestructibleProp(PhysicsProp p, Vector3 hitDir, float damage, bool heavyImpact)
        {
            if (p == null || p.Destroyed) return false;
            Vector3 flatDir = new Vector3(hitDir.x, 0f, hitDir.z);
            if (flatDir.sqrMagnitude < 0.001f) flatDir = p.ForwardDir;
            else flatDir.Normalize();

            if (p.Kind == PhysicsPropKind.VendingMachine)
            {
                p.RattleTimer = 0.30f;
                SpawnPropDebrisBurst(
                    p.Position + p.ForwardDir * 0.58f + Vector3.up * 0.20f,
                    p.ForwardDir * 3.5f,
                    new[] { new Color(1.00f, 0.96f, 0.55f), new Color(0.45f, 0.92f, 1.00f), new Color(1.00f, 0.70f, 0.16f) },
                    count: 8,
                    baseScale: new Vector3(0.09f, 0.09f, 0.24f),
                    gravityScale: 0.7f,
                    emissive: true);
                AudioSynth.Instance?.PlayVendingSpark();

                if (p.DispenseCooldown <= 0f)
                {
                    p.DispenseCooldown = 0.32f;
                    int canCount = heavyImpact ? 2 : 1;
                    DispenseVendingSodaCans(p, canCount);
                }
                return true;
            }

            if (p.Kind == PhysicsPropKind.GlassDisplayCase)
            {
                p.RattleTimer = 0.16f;
                p.Hp -= heavyImpact ? Mathf.Max(damage, p.MaxHp) : Mathf.Max(8f, damage);
                if (p.Hp <= 0f)
                {
                    p.Destroyed = true;
                    p.Hp = 0f;
                    if (p.BreakableVisualRoot != null) p.BreakableVisualRoot.SetActive(false);
                    SpawnGlassShardBurst(p.Position + Vector3.up * 0.45f, flatDir);
                    AudioSynth.Instance?.PlayGlassShatter();
                }
                else
                {
                    AudioSynth.Instance?.PlayClang();
                }
                return true;
            }

            if (p.Kind == PhysicsPropKind.PottedFern)
            {
                p.Hp -= heavyImpact ? Mathf.Max(damage, p.MaxHp) : Mathf.Max(9f, damage);
                if (p.Hp <= 0f)
                {
                    p.Destroyed = true;
                    p.Hp = 0f;
                    if (p.Root != null) p.Root.gameObject.SetActive(false);
                    // Lush green fern leaves + cracked terracotta clay pot chunks!
                    SpawnPropDebrisBurst(
                        p.Position + Vector3.up * 0.35f,
                        flatDir * 4.5f,
                        new[] { new Color(0.18f, 0.72f, 0.24f), new Color(0.36f, 0.88f, 0.32f), new Color(0.14f, 0.52f, 0.18f) },
                        count: 10,
                        baseScale: new Vector3(0.24f, 0.06f, 0.34f),
                        gravityScale: 0.42f,
                        emissive: false);
                    SpawnPropDebrisBurst(
                        p.Position + Vector3.up * 0.12f,
                        flatDir * 3.8f,
                        new[] { new Color(0.76f, 0.36f, 0.20f), new Color(0.62f, 0.28f, 0.16f) },
                        count: 6,
                        baseScale: new Vector3(0.18f, 0.14f, 0.18f),
                        gravityScale: 1.0f,
                        emissive: false);
                    AudioSynth.Instance?.PlayPropClatter(0.95f);
                    return true;
                }
            }

            return false;
        }

        private void DispenseVendingSodaCans(PhysicsProp machine, int count)
        {
            if (machine == null) return;
            // Pure chaotic physics fun — ZERO free heal!
            Color[] sodaColors =
            {
                new Color(0.95f, 0.16f, 0.20f), // Cherry Cola
                new Color(0.16f, 0.62f, 0.98f), // Blue Raspberry
                new Color(0.24f, 0.88f, 0.30f), // Lime Fizz
                new Color(1.00f, 0.56f, 0.12f), // Orange Pop
                new Color(0.74f, 0.26f, 0.96f)  // Grape Zap
            };

            Vector3 fwd = machine.ForwardDir;
            Vector3 right = new Vector3(fwd.z, 0f, -fwd.x);
            int toSpawn = Mathf.Clamp(count, 1, 3);
            for (int c = 0; c < toSpawn; c++)
            {
                float lat = UnityEngine.Random.Range(-0.42f, 0.42f);
                Vector3 chutePos = new Vector3(
                    machine.BasePosition.x + fwd.x * 0.92f + right.x * lat,
                    machine.FloorY,
                    machine.BasePosition.z + fwd.z * 0.92f + right.z * lat);
                Color canCol = sodaColors[UnityEngine.Random.Range(0, sodaColors.Length)];
                var can = SpawnPhysicsProp(PhysicsPropKind.SodaCan, chutePos, UnityEngine.Random.Range(0f, 360f), canCol);
                if (can != null)
                {
                    can.Position.y = machine.FloorY + 0.48f;
                    float shootSpd = UnityEngine.Random.Range(4.8f, 8.6f);
                    float spread = UnityEngine.Random.Range(-28f, 28f);
                    Vector3 shootDir = Quaternion.Euler(0f, spread, 0f) * fwd;
                    can.Velocity = shootDir * shootSpd + Vector3.up * UnityEngine.Random.Range(3.2f, 5.8f);
                    can.AngularVelocity = new Vector3(
                        UnityEngine.Random.Range(-540f, 540f),
                        UnityEngine.Random.Range(-420f, 420f),
                        UnityEngine.Random.Range(-540f, 540f));
                    if (can.Root != null) can.Root.position = can.Position;
                }
                if (machine.CansRemaining > 0) machine.CansRemaining--;
            }
        }

        public bool DebugTriggerVendingDispense(Vector3 nearPos)
        {
            PhysicsProp best = null;
            float bestSq = float.MaxValue;
            for (int i = 0; i < PhysicsProps.Count; i++)
            {
                var p = PhysicsProps[i];
                if (p.Kind != PhysicsPropKind.VendingMachine || p.Destroyed) continue;
                float dx = p.Position.x - nearPos.x;
                float dz = p.Position.z - nearPos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = p;
                }
            }
            if (best == null) return false;
            best.DispenseCooldown = 0f;
            return TriggerSpecialDestructibleProp(best, best.ForwardDir, 20f, heavyImpact: true);
        }

        public int ApplyPhysicsPropImpulse(
            Vector3 origin,
            Vector3 velocityImpulse,
            float radius,
            float verticalBoost = 0f,
            float torqueScale = 1f,
            bool radial = true,
            bool playAudio = true)
        {
            if (PhysicsProps.Count == 0 || radius <= 0.05f) return 0;
            int hits = 0;
            bool heavy = velocityImpulse.magnitude >= 10f || verticalBoost >= 5.5f;

            // Snapshot count because VendingMachine dispensing can append SodaCans!
            int snapshotCount = PhysicsProps.Count;
            for (int i = 0; i < snapshotCount; i++)
            {
                var p = PhysicsProps[i];
                if (p.Destroyed) continue;
                if (Mathf.Abs(p.Position.y - origin.y) > 2.6f) continue;

                float dx = p.Position.x - origin.x;
                float dz = p.Position.z - origin.z;
                float dSq = dx * dx + dz * dz;
                float effR = radius + p.Radius;
                if (dSq > effR * effR) continue;

                float dist = Mathf.Sqrt(dSq);
                float falloff = Mathf.Clamp01(1f - dist / (effR + 0.01f));
                Vector3 dir = dist > 0.02f ? new Vector3(dx / dist, 0f, dz / dist) : Vector3.forward;

                if (TriggerSpecialDestructibleProp(p, dir, Mathf.Max(14f, velocityImpulse.magnitude * 2.2f), heavy))
                {
                    hits++;
                    if (p.IsStaticAnchor || p.Destroyed) continue;
                }

                float scale = (0.35f + 0.65f * falloff) / Mathf.Sqrt(Mathf.Max(0.25f, p.Mass));
                Vector3 impulse = radial
                    ? (dir * velocityImpulse.magnitude * scale)
                    : (velocityImpulse * scale);

                p.Velocity.x += impulse.x;
                p.Velocity.z += impulse.z;
                p.Velocity.y = Mathf.Max(p.Velocity.y, (verticalBoost * (0.45f + 0.55f * falloff)) / Mathf.Sqrt(Mathf.Max(0.25f, p.Mass)));

                // Strong 3D tumble spin so cones, standees, chairs, tables, cans & garbage cans flip across the mall tiles!
                float spinMag = (impulse.magnitude * 44f + verticalBoost * 28f) * torqueScale;
                p.AngularVelocity += new Vector3(
                    dir.z * spinMag + UnityEngine.Random.Range(-110f, 110f),
                    UnityEngine.Random.Range(-220f, 220f) * torqueScale,
                    -dir.x * spinMag + UnityEngine.Random.Range(-110f, 110f));

                if (p.Kind == PhysicsPropKind.TrashCan && p.TrashPuffCooldown <= 0f && impulse.magnitude > 2.8f)
                {
                    SpawnTrashPuffBurst(p.Position, p.Velocity, 5);
                    p.TrashPuffCooldown = 0.45f;
                }

                hits++;
            }

            if (hits > 0 && playAudio)
            {
                AudioSynth.Instance?.PlayPropClatter(Mathf.Clamp01((velocityImpulse.magnitude + verticalBoost) / 14f));
            }
            return hits;
        }

        public int ApplyPhysicsPropPushFromMover(
            Vector3 moverPos,
            Vector3 moverVel,
            float moverRadius,
            float pushStrength,
            float tumbleStrength,
            bool playAudio = true)
        {
            if (PhysicsProps.Count == 0) return 0;
            float flatSpd = new Vector2(moverVel.x, moverVel.z).magnitude;
            if (flatSpd < 0.4f) return 0;

            int hits = 0;
            bool isRamOrSlide = pushStrength >= 1.45f && flatSpd >= 4.2f;
            int snapshotCount = PhysicsProps.Count;

            for (int i = 0; i < snapshotCount; i++)
            {
                var p = PhysicsProps[i];
                if (p.Destroyed) continue;
                if (Mathf.Abs(p.Position.y - (moverPos.y + p.HalfHeight)) > 1.85f) continue;

                float dx = p.Position.x - moverPos.x;
                float dz = p.Position.z - moverPos.z;
                float hitR = moverRadius + p.Radius;
                float dSq = dx * dx + dz * dz;
                if (dSq > hitR * hitR) continue;

                float dist = Mathf.Sqrt(Mathf.Max(0.0001f, dSq));
                Vector3 away = new Vector3(dx / dist, 0f, dz / dist);
                Vector3 moveDir = new Vector3(moverVel.x, 0f, moverVel.z) / flatSpd;
                Vector3 pushDir = (away * 0.55f + moveDir * 0.45f).normalized;

                if (p.Kind == PhysicsPropKind.VendingMachine || p.Kind == PhysicsPropKind.GlassDisplayCase || p.Kind == PhysicsPropKind.PottedFern)
                {
                    if (isRamOrSlide)
                    {
                        TriggerSpecialDestructibleProp(p, pushDir, flatSpd * 3.8f, heavyImpact: true);
                        hits++;
                        if (p.IsStaticAnchor || p.Destroyed) continue;
                    }
                    else if (p.IsStaticAnchor)
                    {
                        continue;
                    }
                }

                float massScale = 1f / Mathf.Sqrt(Mathf.Max(0.25f, p.Mass));
                float imp = Mathf.Max(3.2f, flatSpd * pushStrength) * massScale;
                p.Velocity.x = Mathf.Lerp(p.Velocity.x, pushDir.x * imp, 0.72f);
                p.Velocity.z = Mathf.Lerp(p.Velocity.z, pushDir.z * imp, 0.72f);
                if (tumbleStrength > 0.85f || p.Kind == PhysicsPropKind.WetFloorCone || p.Kind == PhysicsPropKind.CardboardStandee || p.Kind == PhysicsPropKind.SodaCan)
                {
                    p.Velocity.y = Mathf.Max(p.Velocity.y, Mathf.Min(6.2f, flatSpd * 0.30f * Mathf.Max(0.75f, tumbleStrength) * massScale));
                }

                float spin = imp * 40f * Mathf.Max(0.8f, tumbleStrength);
                p.AngularVelocity += new Vector3(pushDir.z * spin, UnityEngine.Random.Range(-150f, 150f) * Mathf.Max(0.8f, tumbleStrength), -pushDir.x * spin);

                if (p.Kind == PhysicsPropKind.TrashCan && p.TrashPuffCooldown <= 0f && imp > 4.0f)
                {
                    SpawnTrashPuffBurst(p.Position, p.Velocity, 4);
                    p.TrashPuffCooldown = 0.50f;
                }
                hits++;
            }

            if (hits > 0 && playAudio && flatSpd > 2.2f)
            {
                AudioSynth.Instance?.PlayPropClatter(Mathf.Clamp01(flatSpd / 14f));
            }
            return hits;
        }

        public void TryZombieBumpPhysicsProps(Vector3 zombiePos, Vector3 zombieVel, float zombieRadius, float strength = 1.0f)
        {
            if (PhysicsProps.Count == 0) return;
            for (int i = 0; i < PhysicsProps.Count; i++)
            {
                var p = PhysicsProps[i];
                if (p.Destroyed || p.IsStaticAnchor) continue;
                if (Mathf.Abs(p.Position.y - (zombiePos.y + p.HalfHeight)) > 1.6f) continue;

                float dx = p.Position.x - zombiePos.x;
                float dz = p.Position.z - zombiePos.z;
                float hitR = zombieRadius + p.Radius;
                float dSq = dx * dx + dz * dz;
                if (dSq > hitR * hitR || dSq < 0.0001f) continue;

                float d = Mathf.Sqrt(dSq);
                Vector3 away = new Vector3(dx / d, 0f, dz / d);
                float massScale = strength / Mathf.Max(0.5f, p.Mass);
                p.Velocity.x += (away.x * 2.4f + zombieVel.x * 0.45f) * massScale * 0.35f;
                p.Velocity.z += (away.z * 2.4f + zombieVel.z * 0.45f) * massScale * 0.35f;
                p.AngularVelocity += new Vector3(away.z * 48f * massScale, 0f, -away.x * 48f * massScale);
            }
        }

        public bool TryProjectileHitPhysicsProps(Vector3 projPos, Vector3 projVel, float projRadius, float knockback, float damage = 14f)
        {
            if (PhysicsProps.Count == 0) return false;
            int snapshotCount = PhysicsProps.Count;
            for (int i = 0; i < snapshotCount; i++)
            {
                var p = PhysicsProps[i];
                if (p.Destroyed) continue;
                if (Mathf.Abs(projPos.y - p.Position.y) > p.HalfHeight + 0.75f) continue;

                float dx = projPos.x - p.Position.x;
                float dz = projPos.z - p.Position.z;
                float hitR = p.Radius + projRadius;
                if (dx * dx + dz * dz > hitR * hitR) continue;

                Vector3 dir = new Vector3(projVel.x, 0f, projVel.z);
                if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
                else dir.Normalize();

                if (TriggerSpecialDestructibleProp(p, dir, Mathf.Max(10f, damage), heavyImpact: false))
                {
                    if (p.IsStaticAnchor || p.Destroyed) return true;
                }

                float massScale = 1f / Mathf.Sqrt(Mathf.Max(0.25f, p.Mass));
                float imp = Mathf.Clamp(knockback * 0.95f, 3.8f, 14.5f) * massScale;
                p.Velocity.x += dir.x * imp;
                p.Velocity.z += dir.z * imp;
                p.Velocity.y = Mathf.Max(p.Velocity.y, Mathf.Min(5.4f, imp * 0.36f));
                p.AngularVelocity += new Vector3(
                    dir.z * imp * 54f + UnityEngine.Random.Range(-140f, 140f),
                    UnityEngine.Random.Range(-240f, 240f),
                    -dir.x * imp * 54f + UnityEngine.Random.Range(-140f, 140f));

                if (p.Kind == PhysicsPropKind.SodaCan)
                    AudioSynth.Instance?.PlayClang();
                else
                    AudioSynth.Instance?.PlayPropClatter(Mathf.Clamp01(imp / 11f));

                if (p.Kind == PhysicsPropKind.TrashCan && p.TrashPuffCooldown <= 0f)
                {
                    SpawnTrashPuffBurst(p.Position, p.Velocity, 4);
                    p.TrashPuffCooldown = 0.45f;
                }
                return true;
            }
            return false;
        }

        public int DebugBlastPhysicsProps(float x, float z, float radius = 12f, float force = 16f)
        {
            float y = SampleFloorHeight(x, z, out _, 0f);
            // Also check if a FoodCourtRotunda or 2F Food Court is closer in Y
            for (int i = 0; i < PhysicsProps.Count; i++)
            {
                var p = PhysicsProps[i];
                if (p.Destroyed) continue;
                float dx = p.Position.x - x;
                float dz = p.Position.z - z;
                if (dx * dx + dz * dz <= radius * radius)
                {
                    y = p.FloorY;
                    break;
                }
            }
            return ApplyPhysicsPropImpulse(
                new Vector3(x, y + 0.4f, z),
                Vector3.forward * Mathf.Max(4f, force),
                Mathf.Max(1f, radius),
                verticalBoost: Mathf.Clamp(force * 0.42f, 3.5f, 9.5f),
                torqueScale: 1.55f,
                radial: true,
                playAudio: true);
        }

        private void SpawnPropDebrisBurst(
            Vector3 origin,
            Vector3 baseVel,
            Color[] palette,
            int count,
            Vector3 baseScale,
            float gravityScale,
            bool emissive)
        {
            if (_physicsPropsRoot == null || palette == null || palette.Length == 0) return;
            var shader = _toonShader ?? _litShader ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            int spawned = 0;
            for (int i = 0; i < _propDebris.Length && spawned < count; i++)
            {
                if (_propDebris[i].Active) continue;
                Color col = palette[spawned % palette.Length];
                Transform tr = _propDebris[i].Transform;
                MeshRenderer mr = _propDebris[i].Renderer;
                if (tr == null)
                {
                    var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.name = $"PropDebris_{i}";
                    go.transform.SetParent(_physicsPropsRoot, false);
                    var c = go.GetComponent<Collider>();
                    if (c != null) Destroy(c);
                    mr = go.GetComponent<MeshRenderer>();
                    mr.sharedMaterial = new Material(shader);
                    mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    tr = go.transform;
                }
                else
                {
                    tr.gameObject.SetActive(true);
                }

                if (mr != null && mr.sharedMaterial != null)
                {
                    var mat = mr.sharedMaterial;
                    mat.color = col;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
                    if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissive ? 1.5f : 0f);
                    if (mat.HasProperty("_EmissionColor"))
                    {
                        if (emissive)
                        {
                            mat.EnableKeyword("_EMISSION");
                            mat.SetColor("_EmissionColor", col * 1.65f);
                        }
                        else
                        {
                            mat.SetColor("_EmissionColor", Color.black);
                        }
                    }
                }

                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                float spd = UnityEngine.Random.Range(2.4f, 6.4f);
                float maxLife = emissive ? UnityEngine.Random.Range(0.24f, 0.45f) : UnityEngine.Random.Range(0.75f, 1.45f);
                tr.position = origin + new Vector3(UnityEngine.Random.Range(-0.22f, 0.22f), UnityEngine.Random.Range(-0.15f, 0.25f), UnityEngine.Random.Range(-0.22f, 0.22f));
                tr.localScale = baseScale * UnityEngine.Random.Range(0.78f, 1.25f);
                tr.rotation = Quaternion.Euler(UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f), UnityEngine.Random.Range(0f, 360f));

                _propDebris[i] = new PropDebris
                {
                    Active = true,
                    Transform = tr,
                    Renderer = mr,
                    Velocity = baseVel * 0.42f + new Vector3(Mathf.Cos(ang) * spd, UnityEngine.Random.Range(2.6f, 6.0f), Mathf.Sin(ang) * spd),
                    Spin = new Vector3(UnityEngine.Random.Range(-520f, 520f), UnityEngine.Random.Range(-520f, 520f), UnityEngine.Random.Range(-520f, 520f)),
                    Life = maxLife,
                    MaxLife = maxLife,
                    GravityScale = gravityScale,
                    BaseScale = tr.localScale
                };
                spawned++;
            }
        }

        private void UpdatePropDebris(float dt)
        {
            for (int i = 0; i < _propDebris.Length; i++)
            {
                if (!_propDebris[i].Active) continue;
                ref var d = ref _propDebris[i];
                d.Life -= dt;
                if (d.Life <= 0f || d.Transform == null)
                {
                    d.Active = false;
                    if (d.Transform != null) d.Transform.gameObject.SetActive(false);
                    continue;
                }
                d.Velocity.y -= 20f * d.GravityScale * dt;
                Vector3 pos = d.Transform.position + d.Velocity * dt;
                float fy = SampleFloorHeight(pos.x, pos.z, out _, pos.y);
                if (pos.y <= fy + 0.06f)
                {
                    pos.y = fy + 0.06f;
                    d.Velocity.y = Mathf.Abs(d.Velocity.y) * 0.24f;
                    d.Velocity.x *= 0.62f;
                    d.Velocity.z *= 0.62f;
                }
                d.Transform.position = pos;
                d.Transform.Rotate(d.Spin * dt);
                float frac = Mathf.Clamp01(d.Life / Mathf.Max(0.01f, d.MaxLife));
                d.Transform.localScale = d.BaseScale * Mathf.Lerp(0.18f, 1.0f, frac);
            }
        }

        private void SpawnTrashPuffBurst(Vector3 origin, Vector3 baseVel, int count)
        {
            if (_physicsPropsRoot == null) return;
            Color[] trashCols =
            {
                new Color(0.96f, 0.96f, 0.92f), // Crumpled napkin
                new Color(0.92f, 0.22f, 0.20f), // Soda cup
                new Color(0.98f, 0.80f, 0.20f), // Fry wrapper
                new Color(0.24f, 0.78f, 0.96f)  // Cup lid
            };

            int spawned = 0;
            for (int i = 0; i < _trashPuffs.Length && spawned < count; i++)
            {
                if (_trashPuffs[i].Active) continue;
                Transform tr = _trashPuffs[i].Transform;
                if (tr == null)
                {
                    var go = CreateBox($"TrashBit_{i}", origin, new Vector3(0.18f, 0.14f, 0.18f), trashCols[i % trashCols.Length]);
                    go.transform.SetParent(_physicsPropsRoot, true);
                    tr = go.transform;
                }
                else
                {
                    tr.gameObject.SetActive(true);
                }

                float ang = UnityEngine.Random.value * Mathf.PI * 2f;
                float spd = UnityEngine.Random.Range(2.0f, 5.2f);
                tr.position = origin + Vector3.up * 0.45f;
                _trashPuffs[i] = new TrashPuff
                {
                    Active = true,
                    Transform = tr,
                    Velocity = baseVel * 0.35f + new Vector3(Mathf.Cos(ang) * spd, UnityEngine.Random.Range(3.2f, 6.2f), Mathf.Sin(ang) * spd),
                    Spin = new Vector3(UnityEngine.Random.Range(240f, 620f), UnityEngine.Random.Range(240f, 620f), UnityEngine.Random.Range(240f, 620f)),
                    Life = UnityEngine.Random.Range(0.75f, 1.35f)
                };
                spawned++;
            }
        }

        private void UpdateTrashPuffs(float dt)
        {
            for (int i = 0; i < _trashPuffs.Length; i++)
            {
                if (!_trashPuffs[i].Active) continue;
                ref var tp = ref _trashPuffs[i];
                tp.Life -= dt;
                if (tp.Life <= 0f || tp.Transform == null)
                {
                    tp.Active = false;
                    if (tp.Transform != null) tp.Transform.gameObject.SetActive(false);
                    continue;
                }
                tp.Velocity.y -= 20f * dt;
                Vector3 pos = tp.Transform.position + tp.Velocity * dt;
                float fy = SampleFloorHeight(pos.x, pos.z, out _, pos.y);
                if (pos.y <= fy + 0.08f)
                {
                    pos.y = fy + 0.08f;
                    tp.Velocity.y = Mathf.Abs(tp.Velocity.y) * 0.25f;
                    tp.Velocity.x *= 0.65f;
                    tp.Velocity.z *= 0.65f;
                }
                tp.Transform.position = pos;
                tp.Transform.Rotate(tp.Spin * dt);
            }
        }

        // --- Debug / Parity Info Builders ---

        public RotundaDebugInfo[] BuildRotundasDebugInfo()
        {
            if (Rotundas.Count == 0) return System.Array.Empty<RotundaDebugInfo>();
            var arr = new RotundaDebugInfo[Rotundas.Count];
            for (int i = 0; i < Rotundas.Count; i++)
            {
                var r = Rotundas[i];
                arr[i] = new RotundaDebugInfo
                {
                    Type = r.Type,
                    TypeName = r.Type == RotundaType.FoodCourtRotunda ? "FOOD_COURT_ROTUNDA" : "SHOP_ROTUNDA",
                    X = r.Center.x,
                    Z = r.Center.z,
                    Radius = r.Radius
                };
            }
            return arr;
        }

        public PhysicsPropDebugInfo[] BuildPhysicsPropsDebugInfo()
        {
            if (PhysicsProps.Count == 0) return System.Array.Empty<PhysicsPropDebugInfo>();
            var arr = new PhysicsPropDebugInfo[PhysicsProps.Count];
            for (int i = 0; i < PhysicsProps.Count; i++)
            {
                var p = PhysicsProps[i];
                arr[i] = new PhysicsPropDebugInfo
                {
                    Id = p.Id,
                    Kind = p.Kind.ToString(),
                    X = p.Position.x,
                    Y = p.Position.y,
                    Z = p.Position.z,
                    Vx = p.Velocity.x,
                    Vy = p.Velocity.y,
                    Vz = p.Velocity.z,
                    Flipped = p.Flipped
                };
            }
            return arr;
        }

        // =====================================================================
        // SPEC 023: REAL KAYKIT CC0 PROPS, QUATERNIUS 3D WALL GUNS &
        // MALL-WIDE ARCHITECTURAL RICHNESS (TRUSSES, FLUTED COLUMNS, DIRECTORIES, PALM ISLANDS)
        // =====================================================================
        private GameObject LoadCachedCC0Prefab(string resourcePath)
        {
            if (string.IsNullOrEmpty(resourcePath)) return null;
            if (_cc0PropPrefabCache.TryGetValue(resourcePath, out var cached)) return cached;
            var loaded = Resources.Load<GameObject>(resourcePath);
            _cc0PropPrefabCache[resourcePath] = loaded;
            return loaded;
        }

        private void EnsureKayKitPropTextures()
        {
            if (_kaykitTexturesLoaded) return;
            _kaykitTexturesLoaded = true;
            _kaykitFurnitureTex = Resources.Load<Texture2D>("Models/Props/furniturebits_texture");
            _kaykitRestaurantTex = Resources.Load<Texture2D>("Models/Props/restaurantbits_texture");
        }

        private GameObject TryPlaceCC0Prop(
            string propKey,
            Transform parent,
            Vector3 localPos,
            float localYawDeg,
            Vector3 targetSize,
            Color fallbackColor,
            bool useRestaurantTex = false)
        {
            if (parent == null) return null;
            EnsureKayKitPropTextures();
            GameObject prefab = LoadCachedCC0Prefab($"Models/Props/{propKey}");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, parent, false);
                inst.name = $"CC0Prop_{propKey}";
                inst.transform.localPosition = localPos;
                inst.transform.localRotation = Quaternion.Euler(0f, localYawDeg, 0f);
                inst.transform.localScale = Vector3.one;

                var cols = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);
                var anims = inst.GetComponentsInChildren<Animator>(true);
                for (int i = 0; i < anims.Length; i++)
                {
                    if (anims[i].runtimeAnimatorController == null) anims[i].enabled = false;
                }

                Texture2D tex = useRestaurantTex ? _kaykitRestaurantTex : _kaykitFurnitureTex;
                var shader = Shader.Find("LetThemEat/ToonMallURP") ?? _litShader ?? Shader.Find("Standard");
                var renderers = inst.GetComponentsInChildren<Renderer>(true);
                Bounds combined = default;
                bool hasBounds = false;
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null) continue;
                    var mat = new Material(shader);
                    Color tint = tex != null ? Color.white : fallbackColor;
                    mat.color = tint;
                    if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
                    if (tex != null)
                    {
                        if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                        if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
                    }
                    r.sharedMaterial = mat;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                    if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                    else combined.Encapsulate(r.bounds);
                }

                if (hasBounds)
                {
                    float srcMax = Mathf.Max(0.05f, Mathf.Max(combined.size.x, Mathf.Max(combined.size.y, combined.size.z)));
                    float dstMax = Mathf.Max(0.15f, Mathf.Max(targetSize.x, Mathf.Max(targetSize.y, targetSize.z)));
                    float uniformScale = dstMax / srcMax;
                    inst.transform.localScale = Vector3.one * uniformScale;
                    Vector3 localMin = parent.InverseTransformPoint(combined.min);
                    inst.transform.localPosition = new Vector3(
                        localPos.x,
                        localPos.y + (localPos.y - localMin.y) * uniformScale,
                        localPos.z);
                }

                CC0PropsPlacedCount++;
                return inst;
            }

            // Crisp non-blocking sculpted fallback if FBX has not been imported yet
            var fallback = CreateLocalBox($"FallbackProp_{propKey}", parent,
                localPos + new Vector3(0f, targetSize.y * 0.5f, 0f), targetSize, fallbackColor, 0f, 0.45f);
            fallback.transform.localRotation = Quaternion.Euler(0f, localYawDeg, 0f);
            return fallback;
        }

        private GameObject TryPlaceCC0WeaponProp(
            string weaponKey,
            Transform parent,
            Vector3 localPos,
            Vector3 localEuler,
            float targetLen,
            Color fallbackColor)
        {
            if (parent == null) return null;
            GameObject prefab = LoadCachedCC0Prefab($"Models/Weapons/{weaponKey}");
            if (prefab != null)
            {
                var inst = Instantiate(prefab, parent, false);
                inst.name = $"CC0WallGun_{weaponKey}";
                inst.transform.localPosition = localPos;
                inst.transform.localRotation = Quaternion.Euler(localEuler);
                inst.transform.localScale = Vector3.one;

                var cols = inst.GetComponentsInChildren<Collider>(true);
                for (int i = 0; i < cols.Length; i++) Destroy(cols[i]);

                var shader = Shader.Find("LetThemEat/ToonMallURP") ?? _litShader ?? Shader.Find("Standard");
                var renderers = inst.GetComponentsInChildren<Renderer>(true);
                Bounds combined = default;
                bool hasBounds = false;
                for (int i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    if (r == null) continue;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    r.receiveShadows = true;
                    var srcMats = r.sharedMaterials;
                    if (srcMats != null && srcMats.Length > 0)
                    {
                        var styled = new Material[srcMats.Length];
                        for (int m = 0; m < srcMats.Length; m++)
                        {
                            Color c = fallbackColor;
                            if (srcMats[m] != null)
                            {
                                if (srcMats[m].HasProperty("_BaseColor")) c = srcMats[m].GetColor("_BaseColor");
                                else if (srcMats[m].HasProperty("_Color")) c = srcMats[m].GetColor("_Color");
                            }
                            var mat = new Material(shader);
                            mat.color = c;
                            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
                            styled[m] = mat;
                        }
                        r.sharedMaterials = styled;
                    }
                    if (!hasBounds) { combined = r.bounds; hasBounds = true; }
                    else combined.Encapsulate(r.bounds);
                }

                if (hasBounds)
                {
                    float maxAxis = Mathf.Max(0.05f, Mathf.Max(combined.size.x, Mathf.Max(combined.size.y, combined.size.z)));
                    inst.transform.localScale = Vector3.one * (targetLen / maxAxis);
                }
                CC0PropsPlacedCount++;
                return inst;
            }

            var fb = CreateLocalBox($"FallbackWallGun_{weaponKey}", parent, localPos, new Vector3(0.14f, 0.24f, targetLen), fallbackColor, 0f, 0.65f, 0.65f);
            fb.transform.localRotation = Quaternion.Euler(localEuler);
            return fb;
        }

        private void BuildMallArchitecturalDetails(System.Random rng)
        {
            if (_mallRoot == null) return;
            var archRoot = new GameObject("MallArchitecturalDetails_Spec027").transform;
            archRoot.SetParent(_mallRoot.transform, false);

            float roofY = ScaleConfig != null ? ScaleConfig.roofHeight : 28.0f;
            float trussY = roofY - 2.4f;
            Color trussSteel = new Color(0.84f, 0.87f, 0.92f);
            Color trussDark = new Color(0.24f, 0.28f, 0.34f);
            Color plinthStone = new Color(0.78f, 0.76f, 0.72f);
            Color brushedSteel = new Color(0.78f, 0.82f, 0.88f);
            Color brassGold = new Color(0.92f, 0.76f, 0.32f);
            Color planterStone = new Color(0.84f, 0.82f, 0.78f);
            Color soilBrown = new Color(0.24f, 0.16f, 0.10f);
            Color woodWalnut = new Color(0.56f, 0.35f, 0.19f);
            Color woodLight = new Color(0.74f, 0.54f, 0.32f);
            Color ficusDark = new Color(0.16f, 0.54f, 0.26f);
            Color ficusBright = new Color(0.26f, 0.70f, 0.34f);
            Color warmGlobeGlow = new Color(1.00f, 0.94f, 0.78f);
            Color alarmRed = new Color(0.92f, 0.14f, 0.16f);
            Material skylightGlassMat = _sharedSkylightGlassMat ?? CreateGlassMaterial(new Color(0.78f, 0.93f, 1.00f, 0.22f), 0.72f);
            Material kioskGlassMat = _sharedStorefrontGlassMat ?? CreateGlassMaterial(new Color(0.72f, 0.92f, 1.00f, 0.28f), 0.92f);

            // Helper: Translucent arched skylight glass panel spanning between vaulted truss ribs
            void CreateSkylightPane(string paneName, Vector3 localPos, Vector3 localScale, Quaternion localRot)
            {
                var pGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
                pGo.name = paneName;
                pGo.transform.SetParent(archRoot, false);
                pGo.transform.localPosition = localPos;
                pGo.transform.localRotation = localRot;
                pGo.transform.localScale = localScale;
                var col = pGo.GetComponent<Collider>();
                if (col != null) Destroy(col);
                var mr = pGo.GetComponent<MeshRenderer>();
                mr.sharedMaterial = skylightGlassMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }

            // Helper: Warm Frosted-Glass Globe Pendant Chandelier (brass canopy + downrod + brass ring + glowing frosted globes!)
            void BuildGlobeChandelier(string chName, Vector3 ceilingPos, float dropLen, bool isGrandCluster)
            {
                ChandelierCount++;
                var chRoot = new GameObject(chName).transform;
                chRoot.SetParent(archRoot, false);
                chRoot.position = ceilingPos;

                CreateOrganicPart("Canopy", OrganicMeshKind.Cylinder, chRoot, new Vector3(0f, -0.08f, 0f), new Vector3(0.68f, 0.18f, 0.68f), brassGold, smoothness: 0.86f, metallic: 0.88f);
                CreateOrganicPart("Downrod", OrganicMeshKind.Cylinder, chRoot, new Vector3(0f, -dropLen * 0.5f, 0f), new Vector3(0.11f, dropLen, 0.11f), brassGold, smoothness: 0.86f, metallic: 0.88f);

                float ringY = -dropLen;
                float ringDia = isGrandCluster ? 2.65f : 1.55f;
                int globeCount = isGrandCluster ? 6 : 3;
                CreateOrganicPart("BrassRing", OrganicMeshKind.Cylinder, chRoot, new Vector3(0f, ringY, 0f), new Vector3(ringDia, 0.14f, ringDia), brassGold, smoothness: 0.88f, metallic: 0.90f);
                // Central frosted globe pendant
                float centerDia = isGrandCluster ? 0.92f : 0.76f;
                CreateOrganicPart("CenterGlobe", OrganicMeshKind.Sphere, chRoot, new Vector3(0f, ringY - 0.58f, 0f), Vector3.one * centerDia, warmGlobeGlow, emissiveStrength: 1.45f, smoothness: 0.72f);

                // Orbiting frosted-glass globes around the brass ring
                float rad = ringDia * 0.46f;
                float orbDia = isGrandCluster ? 0.58f : 0.48f;
                for (int g = 0; g < globeCount; g++)
                {
                    float a = (g / (float)globeCount) * Mathf.PI * 2f;
                    Vector3 gp = new Vector3(Mathf.Cos(a) * rad, ringY - 0.34f, Mathf.Sin(a) * rad);
                    CreateOrganicPart($"GlobeStem_{g}", OrganicMeshKind.Cylinder, chRoot, new Vector3(gp.x, ringY - 0.14f, gp.z), new Vector3(0.06f, 0.28f, 0.06f), brassGold, smoothness: 0.86f, metallic: 0.88f);
                    CreateOrganicPart($"FrostedGlobe_{g}", OrganicMeshKind.Sphere, chRoot, gp, Vector3.one * orbDia, warmGlobeGlow, emissiveStrength: 1.38f, smoothness: 0.72f);
                }
            }

            // Helper: Illuminated "YOU ARE HERE" Mall Directory Map Totem
            void BuildDirectoryTotem(string dirName, Vector3 pos, Quaternion rot, Color accentCol)
            {
                DirectoryCount++;
                var dkRoot = new GameObject(dirName).transform;
                dkRoot.SetParent(archRoot, false);
                dkRoot.position = pos;
                dkRoot.rotation = rot;

                CreateLocalBox("DirPlinth", dkRoot, new Vector3(0f, 0.25f, 0f), new Vector3(1.72f, 0.50f, 0.88f), DarkGraniteBaseboard, 0f, 0.72f);
                CreateLocalBox("DirBrassKick", dkRoot, new Vector3(0f, 0.52f, 0f), new Vector3(1.60f, 0.08f, 0.58f), brassGold, 0f, 0.86f, 0.88f);
                CreateLocalBox("DirCabinet", dkRoot, new Vector3(0f, 1.60f, 0f), new Vector3(1.54f, 2.24f, 0.46f), brushedSteel, 0f, 0.80f, 0.82f);
                CreateLocalBox("DirMapScreenF", dkRoot, new Vector3(0f, 1.70f, 0.24f), new Vector3(1.28f, 1.50f, 0.05f), new Color(0.86f, 0.95f, 1.00f), 1.05f);
                CreateLocalBox("DirMapScreenB", dkRoot, new Vector3(0f, 1.70f, -0.24f), new Vector3(1.28f, 1.50f, 0.05f), new Color(0.86f, 0.95f, 1.00f), 1.05f);
                // Colorful mall-zone wing blocks painted onto the backlit directory map!
                CreateLocalBox("DirMapZoneN", dkRoot, new Vector3(0f, 2.02f, 0.27f), new Vector3(0.32f, 0.36f, 0.03f), new Color(0.22f, 0.76f, 0.98f), 0.90f);
                CreateLocalBox("DirMapZoneS", dkRoot, new Vector3(0f, 1.38f, 0.27f), new Vector3(0.32f, 0.36f, 0.03f), new Color(0.98f, 0.72f, 0.18f), 0.90f);
                CreateLocalBox("DirMapZoneE", dkRoot, new Vector3(0.36f, 1.70f, 0.27f), new Vector3(0.34f, 0.28f, 0.03f), new Color(0.96f, 0.36f, 0.50f), 0.90f);
                CreateLocalBox("DirMapZoneW", dkRoot, new Vector3(-0.36f, 1.70f, 0.27f), new Vector3(0.34f, 0.28f, 0.03f), new Color(0.28f, 0.86f, 0.48f), 0.90f);
                // Pulsing red "YOU ARE HERE" pin marker on both faces
                CreateOrganicPart("DirYouAreHereF", OrganicMeshKind.Sphere, dkRoot, new Vector3(0f, 1.70f, 0.29f), Vector3.one * 0.18f, alarmRed, emissiveStrength: 1.75f);
                CreateOrganicPart("DirYouAreHereB", OrganicMeshKind.Sphere, dkRoot, new Vector3(0f, 1.70f, -0.29f), Vector3.one * 0.18f, alarmRed, emissiveStrength: 1.75f);
                CreateLocalBox("DirHeaderGlow", dkRoot, new Vector3(0f, 2.58f, 0f), new Vector3(1.58f, 0.28f, 0.52f), accentCol, 1.25f);
                CreateLocalBox("DirHeaderCap", dkRoot, new Vector3(0f, 2.74f, 0f), new Vector3(1.64f, 0.08f, 0.56f), brassGold, 0f, 0.86f, 0.88f);
            }

            // Helper: Red Fire-Alarm Pull Station mounted on columns/portals
            void BuildFireAlarmPullStation(string faName, Vector3 worldPos, Quaternion rot)
            {
                var faRoot = new GameObject(faName).transform;
                faRoot.SetParent(archRoot, false);
                faRoot.position = worldPos;
                faRoot.rotation = rot;
                CreateLocalBox("FireAlarmHousing", faRoot, Vector3.zero, new Vector3(0.26f, 0.34f, 0.10f), alarmRed, 0.22f, 0.55f);
                CreateLocalBox("FireAlarmHandle", faRoot, new Vector3(0f, -0.02f, 0.06f), new Vector3(0.14f, 0.12f, 0.05f), Color.white, 0.20f);
                CreateOrganicPart("FireAlarmStrobe", OrganicMeshKind.Sphere, faRoot, new Vector3(0f, 0.24f, 0.04f), new Vector3(0.14f, 0.12f, 0.12f), new Color(1.00f, 0.78f, 0.20f), emissiveStrength: 1.35f);
            }

            // Helper: Recessed Wall-Mounted ATM Alcove
            void BuildAtmAlcove(string atmName, Vector3 worldPos, Quaternion rot)
            {
                var atmRoot = new GameObject(atmName).transform;
                atmRoot.SetParent(archRoot, false);
                atmRoot.position = worldPos;
                atmRoot.rotation = rot;
                Color atmNavy = new Color(0.12f, 0.18f, 0.30f);
                Color atmScreen = new Color(0.24f, 0.88f, 1.00f);
                CreateLocalBox("AtmSurround", atmRoot, new Vector3(0f, 1.35f, 0f), new Vector3(2.15f, 2.70f, 0.52f), atmNavy, 0f, 0.55f);
                CreateLocalBox("AtmMachineBody", atmRoot, new Vector3(0f, 1.15f, 0.16f), new Vector3(1.18f, 2.05f, 0.44f), brushedSteel, 0f, 0.76f, 0.78f);
                CreateLocalBox("AtmGlowScreen", atmRoot, new Vector3(0f, 1.56f, 0.39f), new Vector3(0.76f, 0.58f, 0.04f), atmScreen, 1.35f);
                CreateLocalBox("AtmKeypad", atmRoot, new Vector3(0f, 1.06f, 0.42f), new Vector3(0.68f, 0.18f, 0.22f), DarkGraniteBaseboard, 0f, 0.65f);
                CreateLocalBox("AtmHeaderSign", atmRoot, new Vector3(0f, 2.46f, 0.28f), new Vector3(1.85f, 0.34f, 0.10f), new Color(0.18f, 0.92f, 0.54f), 1.35f);
            }

            // Helper: Glowing Corridor Soda & Snack Vending Bay (flush to wall!)
            void BuildWallVendingBay(string vbName, Vector3 worldPos, Quaternion rot)
            {
                var vbRoot = new GameObject(vbName).transform;
                vbRoot.SetParent(archRoot, false);
                vbRoot.position = worldPos;
                vbRoot.rotation = rot;
                Color[] bodyCols = { new Color(0.90f, 0.18f, 0.22f), new Color(0.16f, 0.54f, 0.94f) };
                Color[] glowCols = { new Color(1.00f, 0.66f, 0.52f), new Color(0.46f, 0.92f, 1.00f) };
                for (int m = 0; m < 2; m++)
                {
                    float mx = (m == 0 ? -0.82f : 0.82f);
                    CreateLocalBox($"VendBody_{m}", vbRoot, new Vector3(mx, 1.20f, 0.38f), new Vector3(1.42f, 2.40f, 0.76f), bodyCols[m], 0f, 0.58f);
                    CreateLocalBox($"VendGlow_{m}", vbRoot, new Vector3(mx, 1.44f, 0.77f), new Vector3(1.10f, 1.36f, 0.05f), glowCols[m], 1.20f);
                    CreateLocalBox($"VendSlot_{m}", vbRoot, new Vector3(mx, 0.42f, 0.77f), new Vector3(0.88f, 0.30f, 0.05f), DarkGraniteBaseboard);
                }
            }

            // 1. SOARING BARREL-VAULT SKYLIGHT ARCH TRUSSES + TRANSLUCENT SKYLIGHT PANELS + ATRIUM BANNERS + GLOBE CHANDELIERS!
            Color[] bannerColors =
            {
                new Color(0.18f, 0.72f, 0.96f),
                new Color(0.96f, 0.30f, 0.42f),
                new Color(0.98f, 0.72f, 0.16f),
                new Color(0.24f, 0.82f, 0.48f),
                new Color(0.68f, 0.36f, 0.96f)
            };
            int bannerIdx = 0;

            float span = WellHalf * 2f + 12f;
            for (int r = -2; r <= 2; r++)
            {
                SkylightArchCount++;
                float z = r * 11.5f;
                SkylightArchCenters.Add(new Vector3(0f, trussY - 2.35f, z));
                // 4-segment vaulted arch rib spanning the Grand Court skylight atrium
                float segLen = span * 0.27f;
                var ribLL = CreateLocalBox($"SkylightArchLL_{r}", archRoot, new Vector3(-span * 0.37f, trussY - 0.9f, z), new Vector3(segLen, 0.58f, 0.58f), trussSteel, 0f, 0.74f, 0.68f);
                ribLL.transform.localRotation = Quaternion.Euler(0f, 0f, 20f);
                var ribLM = CreateLocalBox($"SkylightArchLM_{r}", archRoot, new Vector3(-span * 0.13f, trussY + 1.3f, z), new Vector3(segLen, 0.58f, 0.58f), trussSteel, 0f, 0.74f, 0.68f);
                ribLM.transform.localRotation = Quaternion.Euler(0f, 0f, 7f);
                var ribRM = CreateLocalBox($"SkylightArchRM_{r}", archRoot, new Vector3(span * 0.13f, trussY + 1.3f, z), new Vector3(segLen, 0.58f, 0.58f), trussSteel, 0f, 0.74f, 0.68f);
                ribRM.transform.localRotation = Quaternion.Euler(0f, 0f, -7f);
                var ribRR = CreateLocalBox($"SkylightArchRR_{r}", archRoot, new Vector3(span * 0.37f, trussY - 0.9f, z), new Vector3(segLen, 0.58f, 0.58f), trussSteel, 0f, 0.74f, 0.68f);
                ribRR.transform.localRotation = Quaternion.Euler(0f, 0f, -20f);

                // Lower tie chord & vertical web struts
                CreateLocalBox($"SkylightTie_{r}", archRoot, new Vector3(0f, trussY - 2.35f, z), new Vector3(span * 0.92f, 0.28f, 0.28f), trussDark, 0f, 0.65f, 0.72f);
                for (int w = -2; w <= 2; w++)
                {
                    float wx = w * (span * 0.16f);
                    float strutH = 3.2f - Mathf.Abs(w) * 0.65f;
                    CreateLocalBox($"SkylightStrut_{r}_{w}", archRoot, new Vector3(wx, trussY - 2.35f + strutH * 0.5f, z), new Vector3(0.22f, strutH, 0.22f), trussDark, 0f, 0.65f, 0.72f);
                }

                // Translucent sunlit glass skylight panels spanning between this arch and the next!
                if (r < 2)
                {
                    float bayZ = z + 5.75f;
                    CreateSkylightPane($"GrandSkylightGlassL_{r}", new Vector3(-span * 0.16f, trussY + 1.48f, bayZ), new Vector3(span * 0.34f, 0.08f, 10.9f), Quaternion.Euler(0f, 0f, 8f));
                    CreateSkylightPane($"GrandSkylightGlassR_{r}", new Vector3(span * 0.16f, trussY + 1.48f, bayZ), new Vector3(span * 0.34f, 0.08f, 10.9f), Quaternion.Euler(0f, 0f, -8f));
                }

                // Colorful hanging vertical atrium banners suspended from Grand Court arch ties
                if (r == -1 || r == 1)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Color abCol = bannerColors[bannerIdx++ % bannerColors.Length];
                        Vector3 abPos = new Vector3(side * 12.5f, trussY - 5.4f, z);
                        CreateLocalBox($"GrandAtriumBanner_{r}_{side}", archRoot, abPos, new Vector3(2.4f, 5.6f, 0.12f), abCol, 0.24f, 0.32f);
                        CreateLocalBox($"GrandAtriumBannerTop_{r}_{side}", archRoot, abPos + Vector3.up * 2.82f, new Vector3(2.62f, 0.22f, 0.18f), brassGold, 0.12f, 0.84f, 0.86f);
                        CreateLocalBox($"GrandAtriumBannerBot_{r}_{side}", archRoot, abPos - Vector3.up * 2.82f, new Vector3(2.62f, 0.22f, 0.18f), brassGold, 0.12f, 0.84f, 0.86f);
                    }
                }
            }
            // Longitudinal skylight ridge beam + glowing zenith skylight mullions
            CreateLocalBox("SkylightRidgeBeam", archRoot, new Vector3(0f, trussY + 2.35f, 0f), new Vector3(0.70f, 0.70f, span), trussSteel, 0f, 0.78f, 0.70f);
            CreateLocalBox("SkylightPurlinL", archRoot, new Vector3(-span * 0.24f, trussY + 0.65f, 0f), new Vector3(0.36f, 0.36f, span), trussSteel, 0f, 0.74f, 0.68f);
            CreateLocalBox("SkylightPurlinR", archRoot, new Vector3(span * 0.24f, trussY + 0.65f, 0f), new Vector3(0.36f, 0.36f, span), trussSteel, 0f, 0.74f, 0.68f);

            // 8 Grand Court Warm Frosted-Glass Globe Pendant Chandeliers ringing the sunlit skylight atrium!
            Vector3[] grandChandelierSpots =
            {
                new Vector3(-11.5f, trussY - 2.3f, -11.5f),
                new Vector3(11.5f,  trussY - 2.3f, -11.5f),
                new Vector3(-11.5f, trussY - 2.3f, 11.5f),
                new Vector3(11.5f,  trussY - 2.3f, 11.5f),
                new Vector3(0f,     trussY - 2.3f, -21.0f),
                new Vector3(0f,     trussY - 2.3f, 21.0f),
                new Vector3(-21.0f, trussY - 2.3f, 0f),
                new Vector3(21.0f,  trussY - 2.3f, 0f)
            };
            for (int c = 0; c < grandChandelierSpots.Length; c++)
            {
                BuildGlobeChandelier($"GrandCourtChandelier_{c}", grandChandelierSpots[c], dropLen: 4.8f, isGrandCluster: true);
            }

            // Corridor vaulted skylight arch trusses, translucent skylight glass bays, hanging banners & globe chandeliers!
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 dir = -door.InwardNormal;
                bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                float corridorDist = Mathf.Abs(alongZ ? door.DoorCenter.z : door.DoorCenter.x);
                float cSpan = WingHalfW * 2f + 1.5f;
                int archStepIdx = 0;
                for (float dist = MezOuter + 18f; dist < corridorDist - 14f; dist += 22f)
                {
                    SkylightArchCount++;
                    Vector3 center = alongZ
                        ? new Vector3(door.DoorCenter.x, trussY - 1.1f, Mathf.Sign(dir.z) * dist)
                        : new Vector3(Mathf.Sign(dir.x) * dist, trussY - 1.1f, door.DoorCenter.z);
                    SkylightArchCenters.Add(center + new Vector3(0f, -0.55f, 0f));

                    // Angled pair of vaulted corridor arch rafters + horizontal tension tie
                    float halfSeg = cSpan * 0.28f;
                    var cRibL = CreateLocalBox($"CorridorArchL_{d}_{dist:0}", archRoot,
                        center + (alongZ ? new Vector3(-cSpan * 0.24f, 0.65f, 0f) : new Vector3(0f, 0.65f, -cSpan * 0.24f)),
                        alongZ ? new Vector3(halfSeg * 1.95f, 0.48f, 0.48f) : new Vector3(0.48f, 0.48f, halfSeg * 1.95f),
                        trussSteel, 0f, 0.74f, 0.66f);
                    cRibL.transform.localRotation = alongZ ? Quaternion.Euler(0f, 0f, 12f) : Quaternion.Euler(-12f, 0f, 0f);

                    var cRibR = CreateLocalBox($"CorridorArchR_{d}_{dist:0}", archRoot,
                        center + (alongZ ? new Vector3(cSpan * 0.24f, 0.65f, 0f) : new Vector3(0f, 0.65f, cSpan * 0.24f)),
                        alongZ ? new Vector3(halfSeg * 1.95f, 0.48f, 0.48f) : new Vector3(0.48f, 0.48f, halfSeg * 1.95f),
                        trussSteel, 0f, 0.74f, 0.66f);
                    cRibR.transform.localRotation = alongZ ? Quaternion.Euler(0f, 0f, -12f) : Quaternion.Euler(12f, 0f, 0f);

                    CreateLocalBox($"CorridorTie_{d}_{dist:0}", archRoot,
                        center + new Vector3(0f, -0.55f, 0f),
                        alongZ ? new Vector3(cSpan * 0.94f, 0.22f, 0.22f) : new Vector3(0.22f, 0.22f, cSpan * 0.94f),
                        trussDark, 0f, 0.65f, 0.70f);

                    // Translucent vaulted corridor skylight glass panel spanning toward the next arch
                    if (dist + 22f < corridorDist - 10f)
                    {
                        Vector3 glassCenter = center + (alongZ ? new Vector3(0f, 1.35f, Mathf.Sign(dir.z) * 11f) : new Vector3(Mathf.Sign(dir.x) * 11f, 1.35f, 0f));
                        Vector3 glassScale = alongZ ? new Vector3(cSpan * 0.46f, 0.08f, 21.2f) : new Vector3(21.2f, 0.08f, cSpan * 0.46f);
                        CreateSkylightPane($"CorridorSkylightGlass_{d}_{dist:0}", glassCenter, glassScale, Quaternion.identity);
                    }

                    // Warm Frosted-Glass Globe Pendant Chandelier hung down the concourse spine!
                    BuildGlobeChandelier($"CorridorChandelier_{d}_{archStepIdx}", center + new Vector3(0f, -0.60f, 0f), dropLen: 4.1f, isGrandCluster: false);

                    // Hanging vertical fabric department banners flanking the concourse well!
                    Color bCol = bannerColors[bannerIdx++ % bannerColors.Length];
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector3 bPos = center + (alongZ ? new Vector3(side * 3.8f, -3.4f, 0f) : new Vector3(0f, -3.4f, side * 3.8f));
                        Vector3 bScale = alongZ ? new Vector3(1.85f, 4.4f, 0.12f) : new Vector3(0.12f, 4.4f, 1.85f);
                        Vector3 trimScale = alongZ ? new Vector3(1.98f, 0.24f, 0.16f) : new Vector3(0.16f, 0.24f, 1.98f);
                        CreateLocalBox($"HangingBanner_{bannerIdx}_{side}", archRoot, bPos, bScale, bCol, 0.22f, 0.30f);
                        CreateLocalBox($"BannerGoldBarTop_{bannerIdx}_{side}", archRoot, bPos + Vector3.up * 2.15f, trimScale, brassGold, 0.15f, 0.82f, 0.84f);
                        CreateLocalBox($"BannerGoldBarBot_{bannerIdx}_{side}", archRoot, bPos - Vector3.up * 2.15f, trimScale, brassGold, 0.15f, 0.82f, 0.84f);
                    }
                    archStepIdx++;
                }
            }

            // 2. FLUTED GRAND COURT SUPPORT COLUMNS WITH STEPPED PLINTHS, BRUSHED-BRASS COLLARS & RED FIRE-ALARM PULL STATIONS!
            float colOff = WellHalf + 1.4f;
            for (int i = 0; i < 4; i++)
            {
                float sx = (i % 2 == 0 ? -1f : 1f) * colOff;
                float sz = (i < 2 ? -1f : 1f) * colOff;
                CreateLocalBox($"ColGraniteSkirt_{i}", archRoot, new Vector3(sx, 0.275f, sz), new Vector3(3.38f, 0.55f, 3.38f), DarkGraniteBaseboard, 0f, 0.70f);
                CreateLocalBox($"ColPlinthLow_{i}", archRoot, new Vector3(sx, 0.85f, sz), new Vector3(3.12f, 0.65f, 3.12f), plinthStone, 0f, 0.48f);
                CreateLocalBox($"ColPlinthMid_{i}", archRoot, new Vector3(sx, 1.32f, sz), new Vector3(2.88f, 0.32f, 2.88f), brassGold, 0f, 0.84f, 0.86f);
                for (int f = -1; f <= 1; f += 2)
                {
                    CreateLocalBox($"ColFluteX_{i}_{f}", archRoot, new Vector3(sx + f * 0.62f, roofY * 0.5f, sz + 1.28f), new Vector3(0.24f, roofY - 2.6f, 0.16f), Color.white, 0f, 0.55f);
                    CreateLocalBox($"ColFluteX2_{i}_{f}", archRoot, new Vector3(sx + f * 0.62f, roofY * 0.5f, sz - 1.28f), new Vector3(0.24f, roofY - 2.6f, 0.16f), Color.white, 0f, 0.55f);
                    CreateLocalBox($"ColFluteZ_{i}_{f}", archRoot, new Vector3(sx + 1.28f, roofY * 0.5f, sz + f * 0.62f), new Vector3(0.16f, roofY - 2.6f, 0.24f), Color.white, 0f, 0.55f);
                    CreateLocalBox($"ColFluteZ2_{i}_{f}", archRoot, new Vector3(sx - 1.28f, roofY * 0.5f, sz + f * 0.62f), new Vector3(0.16f, roofY - 2.6f, 0.24f), Color.white, 0f, 0.55f);
                }
                CreateLocalBox($"ColMezCollar_{i}", archRoot, new Vector3(sx, Floor2Y - 0.35f, sz), new Vector3(3.32f, 0.68f, 3.32f), brassGold, 0f, 0.84f, 0.86f);
                CreateLocalBox($"ColCapital_{i}", archRoot, new Vector3(sx, roofY - 0.85f, sz), new Vector3(3.48f, 0.92f, 3.48f), brushedSteel, 0f, 0.82f, 0.82f);

                // Red Fire-Alarm Pull Station mounted cleanly at chest height facing inward toward the Grand Court!
                Vector3 inward = new Vector3(-Mathf.Sign(sx), 0f, 0f);
                BuildFireAlarmPullStation($"FireAlarmCol_{i}", new Vector3(sx + inward.x * 1.32f, 1.95f, sz), Quaternion.LookRotation(inward, Vector3.up));
            }

            // 3. POLISHED SPECKLED TERRAZZO & BRUSHED-BRASS COMPASS FLOOR MEDALLIONS!
            void BuildTerrazzoCompassMedallion(string medName, Vector3 pos, float radius)
            {
                // Polished dark-marble & warm speckled terrazzo circular inlay discs
                CreateCircularFloorDisc($"{medName}_OuterMarble", new Vector3(pos.x, 0.036f, pos.z), radius * 1.06f, 0.03f, new Color(0.22f, 0.26f, 0.34f), BiomeLightColor, brassGold, 0.48f, surfaceMode: 1, secondaryColor: new Color(0.08f, 0.10f, 0.14f));
                CreateCircularFloorDisc($"{medName}_InnerTerrazzo", new Vector3(pos.x, 0.044f, pos.z), radius * 0.88f, 0.03f, new Color(0.88f, 0.83f, 0.72f), BiomeLightColor, brassGold, 0.54f, surfaceMode: 1, secondaryColor: new Color(0.24f, 0.28f, 0.36f));

                var medRoot = new GameObject(medName).transform;
                medRoot.SetParent(archRoot, false);
                medRoot.position = new Vector3(pos.x, 0.056f, pos.z);
                for (int rotIdx = 0; rotIdx < 2; rotIdx++)
                {
                    float ang = rotIdx * 45f;
                    var star = CreateLocalBox($"MedStar_{rotIdx}", medRoot, Vector3.zero, new Vector3(radius * 1.62f, 0.022f, radius * 0.22f), brassGold, 0.08f, 0.86f, 0.88f);
                    star.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                    var smr = star.GetComponent<MeshRenderer>();
                    if (smr != null) smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                    var starPerp = CreateLocalBox($"MedStarP_{rotIdx}", medRoot, Vector3.zero, new Vector3(radius * 0.22f, 0.022f, radius * 1.62f), brassGold, 0.08f, 0.86f, 0.88f);
                    starPerp.transform.localRotation = Quaternion.Euler(0f, ang, 0f);
                    var spmr = starPerp.GetComponent<MeshRenderer>();
                    if (spmr != null) spmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            Vector3[] portalDirs = { Vector3.forward, Vector3.back, Vector3.right, Vector3.left };
            for (int p = 0; p < 4; p++)
            {
                BuildTerrazzoCompassMedallion($"GrandCourtCompass_{p}", portalDirs[p] * (MezOuter - 10.5f), 4.2f);
            }
            for (int r = 0; r < Rotundas.Count; r++)
            {
                BuildTerrazzoCompassMedallion($"RotundaCompass_{r}", Rotundas[r].Center, 5.4f);
            }

            // 4. HANGING OVERHEAD DIRECTIONAL WING SIGNS, ILLUMINATED "YOU ARE HERE" DIRECTORY TOTEMS, ATM ALCOVES & VENDING BAYS!
            Color[] dirAccents =
            {
                new Color(0.20f, 0.84f, 1.00f),
                new Color(1.00f, 0.76f, 0.18f),
                new Color(0.96f, 0.32f, 0.46f),
                new Color(0.28f, 0.90f, 0.54f)
            };
            string[] wingSignLabels = { "NORTH_FOOD_COURT", "SOUTH_ANCHOR_DEPT", "EAST_GRAND_SHOPS", "WEST_RESTROOMS" };
            for (int p = 0; p < 4; p++)
            {
                Vector3 pd = portalDirs[p];
                bool zAxis = Mathf.Abs(pd.z) > 0.5f;
                Vector3 sideVec = zAxis ? Vector3.right : Vector3.forward;

                // Hanging overhead directional wing sign with brushed-brass trim & dual glowing bars
                Vector3 signPos = pd * (MezOuter - 2.2f) + new Vector3(0f, Floor2Y - 2.45f, 0f);
                Vector3 bodyScale = zAxis ? new Vector3(9.4f, 1.36f, 0.46f) : new Vector3(0.46f, 1.36f, 9.4f);
                Vector3 glowScale = zAxis ? new Vector3(8.5f, 0.48f, 0.52f) : new Vector3(0.52f, 0.48f, 8.5f);
                Vector3 trimScale = zAxis ? new Vector3(9.6f, 0.14f, 0.52f) : new Vector3(0.52f, 0.14f, 9.6f);
                CreateLocalBox($"WingSignFrame_{wingSignLabels[p]}", archRoot, signPos, bodyScale, trussDark, 0f, 0.58f);
                CreateLocalBox($"WingSignBrassTop_{p}", archRoot, signPos + Vector3.up * 0.70f, trimScale, brassGold, 0.10f, 0.84f, 0.86f);
                CreateLocalBox($"WingSignGlow_{p}", archRoot, signPos + new Vector3(0f, -0.10f, 0f), glowScale, dirAccents[p], 1.15f);
                Vector3 rodOff = zAxis ? new Vector3(3.8f, 1.45f, 0f) : new Vector3(0f, 1.45f, 3.8f);
                CreateLocalBox($"WingSignRodA_{p}", archRoot, signPos + rodOff, new Vector3(0.10f, 2.2f, 0.10f), brassGold, 0f, 0.82f, 0.84f);
                CreateLocalBox($"WingSignRodB_{p}", archRoot, signPos - new Vector3(rodOff.x, -rodOff.y, rodOff.z), new Vector3(0.10f, 2.2f, 0.10f), brassGold, 0f, 0.82f, 0.84f);

                // Illuminated "YOU ARE HERE" Mall Directory Map Totem neatly off to the side of each portal!
                Vector3 dirKioskPos = pd * (MezOuter - 6.2f) + sideVec * (WingHalfW - 3.6f);
                BuildDirectoryTotem($"MallDirectoryTotem_{p}", dirKioskPos, Quaternion.LookRotation(-pd, Vector3.up), dirAccents[p]);

                // Flush wall-mounted ATM Alcove & Glowing Vending Bay on the opposite Grand Court perimeter flank (clear of Control Room & Exit Door!)
                if (p == 2 || p == 3)
                {
                    Vector3 wallPos = pd * (MezOuter - 0.55f) + sideVec * (WingHalfW + 5.8f);
                    BuildAtmAlcove($"GrandCourtAtmAlcove_{p}", wallPos, Quaternion.LookRotation(-pd, Vector3.up));
                    Vector3 vendPos = pd * (MezOuter - 0.55f) - sideVec * (WingHalfW + 6.4f);
                    BuildWallVendingBay($"GrandCourtVendingBay_{p}", vendPos, Quaternion.LookRotation(-pd, Vector3.up));
                }
            }

            // 5. CENTER-AISLE GLASS-AND-WOOD RETAIL KIOSKS (>= 10u CLEAR LANES ON BOTH SIDES!) + CORRIDOR DIRECTORIES & WING SIGNS!
            string[] kioskThemes = { "SHADES_AND_WATCHES", "CELL_ZONE", "PRETZEL_CART", "JEWELRY_BAR" };
            Color[] kioskAccents =
            {
                new Color(0.20f, 0.84f, 1.00f),
                new Color(0.98f, 0.72f, 0.16f),
                new Color(0.96f, 0.34f, 0.46f),
                new Color(0.32f, 0.90f, 0.56f)
            };
            int centerKioskIdx = 0;
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 dir = -door.InwardNormal;
                bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                float corridorDist = Mathf.Abs(alongZ ? door.DoorCenter.z : door.DoorCenter.x);

                // Mid-corridor Directory Totem tucked safely beside the corridor edge
                float midDirDist = Mathf.Min(MezOuter + 44f, corridorDist - 24f);
                if (midDirDist > MezOuter + 24f)
                {
                    Vector3 sideV = alongZ ? Vector3.right : Vector3.forward;
                    Vector3 midDirPos = (alongZ
                        ? new Vector3(door.DoorCenter.x, 0f, Mathf.Sign(dir.z) * midDirDist)
                        : new Vector3(Mathf.Sign(dir.x) * midDirDist, 0f, door.DoorCenter.z))
                        + sideV * (WingHalfW - 3.0f);
                    if (!IsNearAnyRotunda(midDirPos.x, midDirPos.z, 5.0f))
                    {
                        BuildDirectoryTotem($"CorridorDirectoryTotem_{d}", midDirPos, Quaternion.LookRotation(-sideV, Vector3.up), dirAccents[d % dirAccents.Length]);
                        BuildFireAlarmPullStation($"CorridorFireAlarm_{d}", midDirPos + sideV * 2.55f + Vector3.up * 1.90f, Quaternion.LookRotation(-sideV, Vector3.up));
                    }
                }

                // Center-aisle retail kiosks placed at 94u & 152u (halfway between planters; width 4.4u leaves 14.8u >= 10u lane per side!)
                float[] kioskDists = { 94f, 152f };
                for (int k = 0; k < kioskDists.Length; k++)
                {
                    float dist = kioskDists[k];
                    if (dist > corridorDist - 24f) continue;

                    Vector3 kPos = alongZ
                        ? new Vector3(door.DoorCenter.x, 0f, Mathf.Sign(dir.z) * dist)
                        : new Vector3(Mathf.Sign(dir.x) * dist, 0f, door.DoorCenter.z);

                    if (IsNearAnyRotunda(kPos.x, kPos.z, 9.5f)) continue;

                    int themeIdx = centerKioskIdx % kioskThemes.Length;
                    Color kAccent = kioskAccents[themeIdx];
                    centerKioskIdx++;
                    KioskCount++;

                    // Width across corridor = 4.4u (34.0 - 4.4 = 29.6u -> 14.8u clear walkable lane on EACH side >= 10u!)
                    float halfW = alongZ ? 2.20f : 3.80f;
                    float halfD = alongZ ? 3.80f : 2.20f;
                    Walls.Add(new WallBox
                    {
                        MinX = kPos.x - halfW,
                        MaxX = kPos.x + halfW,
                        MinZ = kPos.z - halfD,
                        MaxZ = kPos.z + halfD,
                        MinY = 0f,
                        MaxY = 2.0f,
                        IsStoreWall = false,
                        IsLowObstacle = false
                    });

                    var kRoot = new GameObject($"CenterAisleKiosk_{kioskThemes[themeIdx]}_{centerKioskIdx}").transform;
                    kRoot.SetParent(archRoot, false);
                    kRoot.position = kPos;
                    if (!alongZ) kRoot.rotation = Quaternion.Euler(0f, 90f, 0f);

                    // Warm architectural walnut wood base cabinetry + brushed-brass kickplate + dark granite counter lip
                    CreateLocalBox("KioskBrassKick", kRoot, new Vector3(0f, 0.12f, 0f), new Vector3(4.36f, 0.24f, 7.56f), brassGold, 0f, 0.84f, 0.86f);
                    CreateLocalBox("KioskWoodCabinet", kRoot, new Vector3(0f, 0.62f, 0f), new Vector3(4.24f, 0.82f, 7.44f), woodWalnut, 0f, 0.48f);
                    CreateLocalBox("KioskWoodTrimPanel", kRoot, new Vector3(0f, 0.62f, 0f), new Vector3(4.32f, 0.22f, 7.10f), woodLight, 0f, 0.50f);
                    CreateLocalBox("KioskCounterTop", kRoot, new Vector3(0f, 1.08f, 0f), new Vector3(4.46f, 0.12f, 7.66f), DarkGraniteBaseboard, 0f, 0.76f);
                    CreateLocalBox("KioskAccentLed", kRoot, new Vector3(0f, 0.96f, 0f), new Vector3(4.38f, 0.08f, 7.52f), kAccent, 1.10f);

                    // Translucent glass display showcase vitrines with warm interior lighting & colorful wares!
                    var glassCase = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    glassCase.name = "KioskGlassShowcase";
                    glassCase.transform.SetParent(kRoot, false);
                    glassCase.transform.localPosition = new Vector3(0f, 1.54f, 0f);
                    glassCase.transform.localScale = new Vector3(3.96f, 0.80f, 6.90f);
                    var gCol = glassCase.GetComponent<Collider>();
                    if (gCol != null) Destroy(gCol);
                    var gMr = glassCase.GetComponent<MeshRenderer>();
                    gMr.sharedMaterial = kioskGlassMat;
                    gMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

                    CreateLocalBox("KioskDisplayLight", kRoot, new Vector3(0f, 1.90f, 0f), new Vector3(3.60f, 0.06f, 6.40f), warmGlobeGlow, 1.35f);
                    for (int item = -2; item <= 2; item++)
                    {
                        Color itemCol = bannerColors[(themeIdx + item + 5) % bannerColors.Length];
                        CreateLocalBox($"KioskMerch_{item}", kRoot, new Vector3(item % 2 == 0 ? -0.95f : 0.95f, 1.34f, item * 1.15f), new Vector3(0.65f, 0.36f, 0.65f), itemCol, 0.22f, 0.58f);
                    }

                    // 4 Slim brushed-brass canopy posts + illuminated canopy sign fascia overhead
                    for (int sx = -1; sx <= 1; sx += 2)
                    {
                        for (int sz = -1; sz <= 1; sz += 2)
                        {
                            CreateOrganicPart($"KioskBrassPost_{sx}_{sz}", OrganicMeshKind.Cylinder, kRoot, new Vector3(sx * 1.92f, 2.55f, sz * 3.35f), new Vector3(0.18f, 2.95f, 0.18f), brassGold, smoothness: 0.86f, metallic: 0.88f);
                        }
                    }
                    CreateLocalBox("KioskCanopyRoof", kRoot, new Vector3(0f, 4.10f, 0f), new Vector3(4.85f, 0.44f, 8.05f), trussDark, 0f, 0.55f);
                    CreateLocalBox("KioskCanopySignBand", kRoot, new Vector3(0f, 4.10f, 0f), new Vector3(4.96f, 0.22f, 8.16f), kAccent, 1.15f);
                    CreateLocalBox("KioskCanopyBrassLip", kRoot, new Vector3(0f, 4.34f, 0f), new Vector3(5.04f, 0.09f, 8.24f), brassGold, 0.10f, 0.86f, 0.88f);
                }
            }

            // 6. CURVED CONCOURSE PALM PLANTER ISLANDS (SMOOTH CURVED-FROND PALMS + FICUS SHRUBS + UPLIGHTS + BRASS BENCHES + TWIN STAINLESS BINS!)
            int islandsPlaced = 0;
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 dir = -door.InwardNormal;
                bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                float corridorDist = Mathf.Abs(alongZ ? door.DoorCenter.z : door.DoorCenter.x);

                float[] offsets = { MezOuter + 28f, MezOuter + 92f };
                for (int k = 0; k < offsets.Length; k++)
                {
                    float dist = offsets[k];
                    if (dist > corridorDist - 26f) continue;

                    Vector3 islandPos = alongZ
                        ? new Vector3(door.DoorCenter.x, 0f, Mathf.Sign(dir.z) * dist)
                        : new Vector3(Mathf.Sign(dir.x) * dist, 0f, door.DoorCenter.z);

                    if (IsNearAnyRotunda(islandPos.x, islandPos.z, 10f)) continue;

                    PlanterCount++;
                    float hw = alongZ ? 1.75f : 3.30f;
                    float hd = alongZ ? 3.30f : 1.75f;
                    Walls.Add(new WallBox
                    {
                        MinX = islandPos.x - hw,
                        MaxX = islandPos.x + hw,
                        MinZ = islandPos.z - hd,
                        MaxZ = islandPos.z + hd,
                        MinY = 0f,
                        MaxY = 0.78f,
                        IsStoreWall = false,
                        IsLowObstacle = true
                    });

                    var islandRoot = new GameObject($"ConcoursePalmIsland_{islandsPlaced++}").transform;
                    islandRoot.SetParent(archRoot, false);
                    islandRoot.position = islandPos;
                    if (!alongZ) islandRoot.rotation = Quaternion.Euler(0f, 90f, 0f);

                    // Curved architectural stone planter island (rounded Cylinder end-caps + granite foot + dark mulch soil!)
                    CreateLocalBox("PlanterGraniteFoot", islandRoot, new Vector3(0f, 0.14f, 0f), new Vector3(3.35f, 0.28f, 4.10f), DarkGraniteBaseboard, 0f, 0.70f);
                    CreateLocalBox("PlanterBase", islandRoot, new Vector3(0f, 0.44f, 0f), new Vector3(3.15f, 0.62f, 3.90f), planterStone, 0f, 0.50f);
                    CreateLocalBox("PlanterSoil", islandRoot, new Vector3(0f, 0.74f, 0f), new Vector3(2.55f, 0.12f, 3.60f), soilBrown);
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float ez = end * 1.95f;
                        CreateOrganicPart($"IslandEndFoot_{end}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(0f, 0.14f, ez), new Vector3(3.35f, 0.28f, 3.35f), DarkGraniteBaseboard, smoothness: 0.70f);
                        CreateOrganicPart($"IslandEndBase_{end}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(0f, 0.44f, ez), new Vector3(3.15f, 0.62f, 3.15f), planterStone, smoothness: 0.52f);
                        CreateOrganicPart($"IslandEndSoil_{end}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(0f, 0.75f, ez), new Vector3(2.55f, 0.12f, 2.55f), soilBrown, smoothness: 0.14f);
                    }

                    // SMOOTH organic curved-frond palm tree (ProceduralOrganicMesh.Cylinder/Capsule/Sphere — zero angular blades!)
                    BuildSmoothCurvedPalm($"IslandPalm_{islandsPlaced}", islandRoot, new Vector3(0f, 0.78f, 0f), 3.95f, 10);

                    // Layered smooth ficus shrub clusters + warm recessed decorative uplights!
                    for (int end = -1; end <= 1; end += 2)
                    {
                        float ez = end * 2.05f;
                        CreateOrganicPart($"IslandFicusA_{end}", OrganicMeshKind.Sphere, islandRoot, new Vector3(0f, 1.05f, ez), new Vector3(1.38f, 0.88f, 1.38f), ficusDark, smoothness: 0.24f);
                        CreateOrganicPart($"IslandFicusB_{end}", OrganicMeshKind.Sphere, islandRoot, new Vector3(0.26f * end, 1.32f, ez - 0.18f * end), new Vector3(0.95f, 0.72f, 0.95f), ficusBright, smoothness: 0.24f);
                        CreateOrganicPart($"IslandUplightRim_{end}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(0.55f * end, 0.83f, end * 1.10f), new Vector3(0.32f, 0.10f, 0.32f), brassGold, smoothness: 0.86f, metallic: 0.88f);
                        CreateOrganicPart($"IslandUplightGlow_{end}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(0.55f * end, 0.88f, end * 1.10f), new Vector3(0.22f, 0.05f, 0.22f), warmGlobeGlow, emissiveStrength: 1.45f);
                    }

                    // Wrap-around warm wood-slat benches with brushed-brass armrests flanking both sides of the planter!
                    for (int side = -1; side <= 1; side += 2)
                    {
                        for (int sl = -1; sl <= 1; sl++)
                        {
                            CreateLocalBox($"IslandBenchSlat_{side}_{sl}", islandRoot, new Vector3(side * (1.78f + sl * 0.15f), 0.45f, 0f), new Vector3(0.13f, 0.08f, 3.85f), sl == 0 ? woodLight : woodWalnut, smoothness: 0.46f);
                        }
                        for (int a = -1; a <= 1; a++)
                        {
                            CreateLocalBox($"IslandBenchLeg_{side}_{a}", islandRoot, new Vector3(side * 1.78f, 0.23f, a * 1.72f), new Vector3(0.46f, 0.44f, 0.11f), brassGold, smoothness: 0.82f, metallic: 0.84f);
                            CreateLocalBox($"IslandBenchArm_{side}_{a}", islandRoot, new Vector3(side * 1.78f, 0.62f, a * 1.72f), new Vector3(0.44f, 0.09f, 0.12f), brassGold, smoothness: 0.84f, metallic: 0.86f);
                        }
                    }

                    // Twin brushed-stainless mall trash & blue-ring recycling bins at the island endcap
                    TwinBinCount++;
                    for (int b = 0; b < 2; b++)
                    {
                        float bx = (b == 0 ? -0.46f : 0.46f);
                        Color bandCol = b == 0 ? trussDark : new Color(0.14f, 0.56f, 0.94f);
                        CreateOrganicPart($"IslandStainlessBin_{b}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(bx, 0.50f, 3.92f), new Vector3(0.64f, 1.00f, 0.64f), brushedSteel, smoothness: 0.82f, metallic: 0.84f);
                        CreateOrganicPart($"IslandBinStripe_{b}", OrganicMeshKind.Cylinder, islandRoot, new Vector3(bx, 0.84f, 3.92f), new Vector3(0.67f, 0.14f, 0.67f), bandCol, emissiveStrength: b == 1 ? 0.28f : 0f, smoothness: 0.65f);
                        CreateOrganicPart($"IslandBinLid_{b}", OrganicMeshKind.Sphere, islandRoot, new Vector3(bx, 1.02f, 3.92f), new Vector3(0.62f, 0.34f, 0.62f), trussDark, smoothness: 0.72f);
                    }
                }
            }

            // 7. CONCOURSE MICRO-ARCHITECTURE POLISH (Spec 033 / T-036):
            //    Retro 90s Payphone Kiosks, Curved Brass-and-Hardwood Benches, Wall-Edge Twin Trash/Recycling Bins,
            //    and High Hanging 2F Promo Banners (y ~ 11.2f..13.5f, zero camera obstruction, zero banned copy!)
            BuildConcourseMicroArchitecture(archRoot, brassGold, brushedSteel, woodWalnut, woodLight, trussDark);
        }

        private void BuildConcourseMicroArchitecture(
            Transform archRoot,
            Color brassGold,
            Color brushedSteel,
            Color woodWalnut,
            Color woodLight,
            Color trussDark)
        {
            Color slateHood = new Color(0.18f, 0.21f, 0.26f);
            Color phoneHeaderBlue = new Color(0.16f, 0.68f, 0.98f);
            Color recycleBlue = new Color(0.14f, 0.56f, 0.94f);

            // A. Retro 90s Payphone Kiosks mounted neatly against Grand Court support column alcoves & concourse piers
            void SpawnPayphoneKiosk(string pName, Vector3 worldPos, Quaternion rot)
            {
                PayphoneCount++;
                var pkRoot = new GameObject(pName).transform;
                pkRoot.SetParent(archRoot, false);
                pkRoot.position = worldPos;
                pkRoot.rotation = rot;

                // Acoustic dark-slate hood + stainless pedestal column + chrome faceplate + keypad + sculpted handset + backlit "PHONE" header
                CreateLocalBox("PayphonePedestal", pkRoot, new Vector3(0f, 0.58f, 0.08f), new Vector3(0.32f, 1.16f, 0.24f), brushedSteel, 0f, 0.78f, 0.82f);
                CreateLocalBox("PayphoneHoodBack", pkRoot, new Vector3(0f, 1.62f, 0.06f), new Vector3(0.92f, 1.12f, 0.14f), slateHood, 0f, 0.48f);
                CreateLocalBox("PayphoneHoodTop", pkRoot, new Vector3(0f, 2.18f, 0.30f), new Vector3(0.96f, 0.12f, 0.58f), slateHood, 0f, 0.48f);
                CreateLocalBox("PayphoneHoodSideL", pkRoot, new Vector3(-0.44f, 1.66f, 0.28f), new Vector3(0.09f, 0.96f, 0.52f), slateHood, 0f, 0.46f);
                CreateLocalBox("PayphoneHoodSideR", pkRoot, new Vector3(0.44f, 1.66f, 0.28f), new Vector3(0.09f, 0.96f, 0.52f), slateHood, 0f, 0.46f);
                CreateLocalBox("PayphoneChromePlate", pkRoot, new Vector3(0f, 1.56f, 0.17f), new Vector3(0.56f, 0.76f, 0.14f), brushedSteel, 0f, 0.84f, 0.86f);
                CreateLocalBox("PayphoneKeypad", pkRoot, new Vector3(0.06f, 1.52f, 0.26f), new Vector3(0.24f, 0.28f, 0.04f), new Color(0.10f, 0.11f, 0.14f), 0f, 0.65f);
                CreateLocalBox("PayphoneCoinSlot", pkRoot, new Vector3(0.06f, 1.78f, 0.26f), new Vector3(0.22f, 0.09f, 0.04f), brassGold, 0f, 0.82f, 0.84f);
                CreateOrganicPart("PayphoneHandset", OrganicMeshKind.Capsule, pkRoot, new Vector3(-0.17f, 1.56f, 0.28f), new Vector3(0.12f, 0.46f, 0.12f), new Color(0.12f, 0.13f, 0.16f), smoothness: 0.55f);
                CreateLocalBox("PayphoneHeaderSign", pkRoot, new Vector3(0f, 2.24f, 0.56f), new Vector3(0.84f, 0.22f, 0.08f), phoneHeaderBlue, 1.35f);
            }

            float colOff = WellHalf + 1.4f;
            for (int c = 0; c < 4; c++)
            {
                float sx = (c % 2 == 0 ? -1f : 1f);
                float sz = (c < 2 ? -1f : 1f);
                // Mount flush on the inward-facing face of each Grand Court mezzanine column
                Vector3 colFace = new Vector3(sx * (colOff - 1.32f), 0f, sz * colOff);
                Quaternion rot = Quaternion.LookRotation(new Vector3(-sx, 0f, 0f), Vector3.up);
                SpawnPayphoneKiosk($"GrandCourtPayphone_{c}", colFace, rot);
            }

            // Extra concourse payphone kiosks tucked near corridor portal piers
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 dir = -door.InwardNormal;
                bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                float dist = MezOuter + 14.5f;
                Vector3 sideOff = alongZ
                    ? new Vector3(door.DoorCenter.x + (WingHalfW - 0.55f), 0f, Mathf.Sign(dir.z) * dist)
                    : new Vector3(Mathf.Sign(dir.x) * dist, 0f, door.DoorCenter.z + (WingHalfW - 0.55f));
                Vector3 faceDir = alongZ ? Vector3.left : Vector3.back;
                if (IsPointInsideMallInterior(sideOff.x, sideOff.z, -0.2f))
                {
                    SpawnPayphoneKiosk($"ConcoursePayphone_{d}", sideOff, Quaternion.LookRotation(faceDir, Vector3.up));
                }
            }

            // B. Curved Brass-and-Hardwood Mall Benches flanking Grand Court promenade & center concourses
            void SpawnCurvedMallBench(string bName, Vector3 worldPos, float yawDeg)
            {
                CurvedBenchCount++;
                var bRoot = new GameObject(bName).transform;
                bRoot.SetParent(archRoot, false);
                bRoot.position = worldPos;
                bRoot.rotation = Quaternion.Euler(0f, yawDeg, 0f);

                const int arcSegs = 5;
                const float arcRad = 3.2f;
                const float totalAngle = 56f;
                for (int s = 0; s < arcSegs; s++)
                {
                    float frac = (s / (float)(arcSegs - 1)) - 0.5f;
                    float angDeg = frac * totalAngle;
                    float angRad = angDeg * Mathf.Deg2Rad;
                    Vector3 segPos = new Vector3(Mathf.Sin(angRad) * arcRad, 0.46f, (Mathf.Cos(angRad) - 1f) * arcRad);
                    Quaternion segRot = Quaternion.Euler(0f, angDeg, 0f);

                    var seatPivot = new GameObject($"CurvedBenchSeg_{s}").transform;
                    seatPivot.SetParent(bRoot, false);
                    seatPivot.localPosition = segPos;
                    seatPivot.localRotation = segRot;

                    CreateLocalBox("SeatSlatFront", seatPivot, new Vector3(0f, 0f, 0.16f), new Vector3(0.76f, 0.08f, 0.15f), woodLight, 0f, 0.48f);
                    CreateLocalBox("SeatSlatMid", seatPivot, new Vector3(0f, 0f, 0f), new Vector3(0.76f, 0.08f, 0.15f), woodWalnut, 0f, 0.46f);
                    CreateLocalBox("SeatSlatBack", seatPivot, new Vector3(0f, 0f, -0.16f), new Vector3(0.76f, 0.08f, 0.15f), woodLight, 0f, 0.48f);
                    CreateLocalBox("BackrestSlat", seatPivot, new Vector3(0f, 0.32f, -0.28f), new Vector3(0.74f, 0.24f, 0.08f), woodWalnut, 0f, 0.46f);
                    if (s == 0 || s == 2 || s == arcSegs - 1)
                    {
                        CreateLocalBox("BrassLeg", seatPivot, new Vector3(0f, -0.23f, 0f), new Vector3(0.12f, 0.44f, 0.58f), brassGold, 0f, 0.84f, 0.86f);
                        CreateLocalBox("BrassArm", seatPivot, new Vector3(0f, 0.18f, -0.02f), new Vector3(0.11f, 0.08f, 0.52f), brassGold, 0f, 0.84f, 0.86f);
                    }
                }
            }

            // 4 Curved Brass-and-Hardwood Benches framing the Grand Court outer promenade corners (clear of staircases!)
            SpawnCurvedMallBench("GrandCourtCurvedBench_NE", new Vector3(16.8f, 0f, 16.8f), -135f);
            SpawnCurvedMallBench("GrandCourtCurvedBench_NW", new Vector3(-16.8f, 0f, 16.8f), 135f);
            SpawnCurvedMallBench("GrandCourtCurvedBench_SE", new Vector3(16.8f, 0f, -16.8f), -45f);
            SpawnCurvedMallBench("GrandCourtCurvedBench_SW", new Vector3(-16.8f, 0f, -16.8f), 45f);

            // C. Twin Trash & Recycling Receptacles placed along non-blocking concourse wall edges
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 dir = -door.InwardNormal;
                bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                float dist = MezOuter + 44f;
                Vector3 edgePos = alongZ
                    ? new Vector3(door.DoorCenter.x - (WingHalfW - 1.15f), 0f, Mathf.Sign(dir.z) * dist)
                    : new Vector3(Mathf.Sign(dir.x) * dist, 0f, door.DoorCenter.z - (WingHalfW - 1.15f));
                if (!IsPointInsideMallInterior(edgePos.x, edgePos.z, -0.5f)) continue;

                TwinBinCount++;
                var binRoot = new GameObject($"WallEdgeTwinBin_{d}").transform;
                binRoot.SetParent(archRoot, false);
                binRoot.position = edgePos;
                if (!alongZ) binRoot.rotation = Quaternion.Euler(0f, 90f, 0f);

                for (int b = 0; b < 2; b++)
                {
                    float bz = (b == 0 ? -0.45f : 0.45f);
                    Color bandCol = b == 0 ? trussDark : recycleBlue;
                    CreateOrganicPart($"EdgeBinBody_{b}", OrganicMeshKind.Cylinder, binRoot, new Vector3(0f, 0.48f, bz), new Vector3(0.60f, 0.96f, 0.60f), brushedSteel, smoothness: 0.82f, metallic: 0.84f);
                    CreateOrganicPart($"EdgeBinBand_{b}", OrganicMeshKind.Cylinder, binRoot, new Vector3(0f, 0.80f, bz), new Vector3(0.63f, 0.14f, 0.63f), bandCol, emissiveStrength: b == 1 ? 0.30f : 0f, smoothness: 0.66f);
                    CreateOrganicPart($"EdgeBinHood_{b}", OrganicMeshKind.Sphere, binRoot, new Vector3(0f, 0.98f, bz), new Vector3(0.58f, 0.32f, 0.58f), trussDark, smoothness: 0.72f);
                }
            }

            // D. High Hanging 2F Concourse Promo Banners (y ~ 11.2f..13.5f, strictly above player/camera sightlines!)
            //    Stage-themed mall promotional graphics ("GRAND SALE", "2F GALLERY", "MEGA DEALS" — ZERO banned title copy!)
            Color[] stagePromoCols;
            Color stagePromoTrim;
            if (BiomeType == MallBiomeType.BlackFriday)
            {
                stagePromoCols = new Color[] { new Color(0.86f, 0.12f, 0.18f), new Color(0.14f, 0.62f, 0.30f), new Color(0.96f, 0.74f, 0.14f) };
                stagePromoTrim = brassGold;
            }
            else if (BiomeType == MallBiomeType.FloodedMall)
            {
                stagePromoCols = new Color[] { new Color(0.24f, 0.52f, 0.56f), new Color(0.32f, 0.48f, 0.38f), new Color(0.44f, 0.52f, 0.56f) };
                stagePromoTrim = new Color(0.46f, 0.50f, 0.48f);
            }
            else if (BiomeType == MallBiomeType.BackroomsWing)
            {
                stagePromoCols = new Color[] { new Color(0.92f, 0.72f, 0.14f), new Color(0.76f, 0.24f, 0.18f), new Color(0.78f, 0.68f, 0.36f) };
                stagePromoTrim = new Color(0.14f, 0.15f, 0.17f);
            }
            else
            {
                stagePromoCols = new Color[] { new Color(0.16f, 0.68f, 0.94f), new Color(0.96f, 0.36f, 0.48f), new Color(0.98f, 0.72f, 0.16f) };
                stagePromoTrim = brassGold;
            }

            string[] promoTags = { "GRAND_SALE", "2F_GALLERY", "MEGA_DEALS" };
            int promoIdx = 0;

            void SpawnHigh2FPromoBanner(Vector3 pos, bool alongZ)
            {
                Color pCol = stagePromoCols[promoIdx % stagePromoCols.Length];
                string tag = promoTags[promoIdx % promoTags.Length];
                promoIdx++;
                PromoBannerCount++;

                // Centered at y = 12.25f, height = 2.0f -> spans y = 11.25f..13.25f (inside 11.2..13.5f safe band!)
                var bRoot = new GameObject($"High2FPromoBanner_{tag}_{PromoBannerCount}").transform;
                bRoot.SetParent(archRoot, false);
                bRoot.position = new Vector3(pos.x, 12.25f, pos.z);
                if (!alongZ) bRoot.rotation = Quaternion.Euler(0f, 90f, 0f);

                CreateLocalBox("PromoFabricBody", bRoot, Vector3.zero, new Vector3(6.4f, 1.95f, 0.14f), pCol, 0.36f, 0.32f);
                CreateLocalBox("PromoStripeAccent", bRoot, new Vector3(0f, 0.18f, 0f), new Vector3(5.6f, 0.44f, 0.18f), Color.white, 0.55f, 0.38f);
                CreateLocalBox("PromoTopBar", bRoot, new Vector3(0f, 1.04f, 0f), new Vector3(6.7f, 0.18f, 0.20f), stagePromoTrim, 0.10f, 0.84f, 0.86f);
                CreateLocalBox("PromoBotBar", bRoot, new Vector3(0f, -1.04f, 0f), new Vector3(6.7f, 0.18f, 0.20f), stagePromoTrim, 0.10f, 0.84f, 0.86f);
                CreateOrganicPart("PromoHangerL", OrganicMeshKind.Cylinder, bRoot, new Vector3(-2.6f, 1.65f, 0f), new Vector3(0.06f, 1.15f, 0.06f), brushedSteel);
                CreateOrganicPart("PromoHangerR", OrganicMeshKind.Cylinder, bRoot, new Vector3(2.6f, 1.65f, 0f), new Vector3(0.06f, 1.15f, 0.06f), brushedSteel);
            }

            // 4 High 2F Promo Banners framing the Grand Court mezzanine entrances (y = 11.25..13.25f!)
            SpawnHigh2FPromoBanner(new Vector3(0f, 0f, WellHalf + 1.5f), alongZ: true);
            SpawnHigh2FPromoBanner(new Vector3(0f, 0f, -(WellHalf + 1.5f)), alongZ: true);
            SpawnHigh2FPromoBanner(new Vector3(WellHalf + 1.5f, 0f, 0f), alongZ: false);
            SpawnHigh2FPromoBanner(new Vector3(-(WellHalf + 1.5f), 0f, 0f), alongZ: false);

            // Concourse high hanging 2F promo banners spaced down each wing
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 dir = -door.InwardNormal;
                bool alongZ = Mathf.Abs(dir.z) > 0.5f;
                float corridorDist = Mathf.Abs(alongZ ? door.DoorCenter.z : door.DoorCenter.x);
                float[] bannerStops = { MezOuter + 24f, MezOuter + 72f };
                for (int k = 0; k < bannerStops.Length; k++)
                {
                    if (bannerStops[k] > corridorDist - 20f) continue;
                    Vector3 bPos = alongZ
                        ? new Vector3(door.DoorCenter.x, 0f, Mathf.Sign(dir.z) * bannerStops[k])
                        : new Vector3(Mathf.Sign(dir.x) * bannerStops[k], 0f, door.DoorCenter.z);
                    if (IsNearAnyRotunda(bPos.x, bPos.z, 8f)) continue;
                    SpawnHigh2FPromoBanner(bPos, alongZ);
                }
            }
        }

        public MallBeautyDebugState BuildMallBeautyDebugState()
        {
            bool skyboxOn = RenderSettings.skybox != null || Shader.Find("LetThemEat/MallSkyboxURP") != null;
            return new MallBeautyDebugState
            {
                SkyboxEnabled = skyboxOn,
                TerrazzoMaterials = TerrazzoMaterialsUsed,
                WoodPlankMaterials = WoodPlankMaterialsUsed,
                SkylightArchCount = SkylightArchCount,
                ChandelierCount = ChandelierCount,
                KioskCount = KioskCount,
                DirectoryCount = DirectoryCount,
                PlanterCount = PlanterCount,
                StairLedCount = StairLedCount
            };
        }

        public MallArchitectureDebugState BuildMallArchitectureDebugState()
        {
            var themeCodes = new string[SpawnedAnchorThemes.Count];
            var uniqueSet = new HashSet<AnchorTheme>();
            for (int i = 0; i < SpawnedAnchorThemes.Count; i++)
            {
                themeCodes[i] = AnchorThemeNames.GetCode(SpawnedAnchorThemes[i]);
                uniqueSet.Add(SpawnedAnchorThemes[i]);
            }

            return new MallArchitectureDebugState
            {
                AnchorThemes = themeCodes,
                AnchorCount = SpawnedAnchorThemes.Count,
                DistinctAnchorThemeCount = uniqueSet.Count,
                StageIndex = StageIndex,
                BiomeName = ActiveBiome != null ? ActiveBiome.displayName : BiomeType.ToString(),
                ActiveAtmosParticles = Atmosphere != null ? Atmosphere.ActiveAtmosParticles : 0,
                HolidayBulbsCount = Atmosphere != null ? Atmosphere.HolidayBulbsCount : 0,
                VineStrandsCount = Atmosphere != null ? Atmosphere.VineStrandsCount : 0,
                HvacPipeCount = Atmosphere != null ? Atmosphere.HvacPipeCount : 0,
                PayphoneCount = PayphoneCount,
                PromoBannerCount = PromoBannerCount,
                CurvedBenchCount = CurvedBenchCount,
                TwinBinCount = TwinBinCount,
                CeramicTilesPreserved = CeramicTilesPreserved
            };
        }

        public StoreThemesDebugState BuildStoreThemesDebugState()
        {
            int bookstore = 0, gunStore = 0, searsAnchor = 0, clothingStore = 0, shoeStore = 0;
            int sportsStore = 0, gamesStore = 0, musicStore = 0, toyStore = 0, pharmacy = 0;

            for (int i = 0; i < Stores.Count; i++)
            {
                switch (Stores[i].Archetype)
                {
                    case StoreArchetype.Bookstore:        bookstore++; break;
                    case StoreArchetype.GatedGunArmory:   gunStore++; break;
                    case StoreArchetype.AnchorDepartment: searsAnchor++; break;
                    case StoreArchetype.Clothing:         clothingStore++; break;
                    case StoreArchetype.ShoeStore:        shoeStore++; break;
                    case StoreArchetype.Sports:           sportsStore++; break;
                    case StoreArchetype.Arcade:           gamesStore++; break;
                    case StoreArchetype.RecordShop:       musicStore++; break;
                    case StoreArchetype.ToyStore:         toyStore++; break;
                    case StoreArchetype.Pharmacy:         pharmacy++; break;
                }
            }

            var counts = new Dictionary<string, int>
            {
                { "Bookstore", bookstore },
                { "GunStore", gunStore },
                { "SearsAnchor", searsAnchor },
                { "ClothingStore", clothingStore },
                { "ShoeStore", shoeStore },
                { "SportsStore", sportsStore },
                { "GamesStore", gamesStore },
                { "MusicStore", musicStore },
                { "ToyStore", toyStore },
                { "Pharmacy", pharmacy }
            };

            int unique = 0;
            foreach (var kv in counts)
            {
                if (kv.Value > 0) unique++;
            }

            return new StoreThemesDebugState
            {
                Bookstore = bookstore,
                GunStore = gunStore,
                SearsAnchor = searsAnchor,
                ClothingStore = clothingStore,
                ShoeStore = shoeStore,
                SportsStore = sportsStore,
                GamesStore = gamesStore,
                MusicStore = musicStore,
                ToyStore = toyStore,
                Pharmacy = pharmacy,
                UniqueThemeCount = unique,
                TotalThemedStores = bookstore + gunStore + searsAnchor + clothingStore + shoeStore +
                                    sportsStore + gamesStore + musicStore + toyStore + pharmacy,
                Counts = counts
            };
        }

        // =====================================================================
        // WAVE K (Spec 036 / T-039): Interactive Explosive Propane Grill Tanks,
        // Playable Retro 90s Mall Jukebox & Airtight Exterior Containment Hooks
        // =====================================================================

        /// <summary>
        /// Public containment alias matching Wave K Spec 036 naming; delegates directly to
        /// the mathematically airtight ClampPlayerToWalkableInterior boundary.
        /// </summary>
        public Vector2 ClampInsideMall(
            float x,
            float z,
            float playerRadius = 0.58f,
            float currentY = 0f,
            Vector2? lastValidXZ = null)
        {
            return ClampPlayerToWalkableInterior(x, z, playerRadius, currentY, lastValidXZ, ControlRoomAccessOpen);
        }

        /// <summary>
        /// Proves mathematically that stepping outward beyond every exterior 34u glass entrance door
        /// (even when all 4 doors are wide open) is strictly clamped inside the playable mall interior.
        /// </summary>
        public bool VerifyExteriorContainmentIntact()
        {
            if (GlassDoors.Count == 0) return true;
            const float testRadius = 0.58f;
            float maxAllowedOut = -ExteriorPlayerThresholdInset - testRadius + 0.02f;

            for (int d = 0; d < GlassDoors.Count; d++)
            {
                var door = GlassDoors[d];
                Vector3 outward = -door.InwardNormal;
                Vector3 probePos = door.DoorCenter + outward * 6.0f;
                Vector2 clamped = ClampInsideMall(probePos.x, probePos.z, testRadius, 0f, new Vector2(door.InsideDropPos.x, door.InsideDropPos.z));
                float relX = clamped.x - door.DoorCenter.x;
                float relZ = clamped.y - door.DoorCenter.z;
                float outProj = relX * outward.x + relZ * outward.z;
                if (outProj > maxAllowedOut)
                    return false;
            }
            return true;
        }

        private bool IsSafePropaneTankSpot(Vector3 candidate, float minSpacing)
        {
            if (!IsInsidePlayableMall(candidate.x, candidate.z, 0.95f, includeControlRoom: false)) return false;
            // Strictly zero Food Court loot/clutter — place outside kitchen outer corners, never inside Food Courts!
            if (IsPointInFoodCourt(candidate, 1.5f)) return false;

            // Never block Control Room PATROL door, Stage Exit Door, or Exterior Glass Entrances
            if ((new Vector2(candidate.x - ControlRoomDoorCenter.x, candidate.z - ControlRoomDoorCenter.z)).sqrMagnitude < 6.2f * 6.2f) return false;
            if ((new Vector2(candidate.x - StageExitDoorPos.x, candidate.z - StageExitDoorPos.z)).sqrMagnitude < 6.2f * 6.2f) return false;
            for (int d = 0; d < GlassDoors.Count; d++)
            {
                float dx = candidate.x - GlassDoors[d].DoorCenter.x;
                float dz = candidate.z - GlassDoors[d].DoorCenter.z;
                if (dx * dx + dz * dz < 6.5f * 6.5f) return false;
            }
            // Never block any store doorway
            for (int s = 0; s < Stores.Count; s++)
            {
                if (Stores[s].FloorLevel != 1) continue;
                Vector3 dp = Stores[s].DoorwayPosition;
                float dx = candidate.x - dp.x;
                float dz = candidate.z - dp.z;
                if (dx * dx + dz * dz < 4.0f * 4.0f) return false;
            }
            // Respect minimum spacing from existing propane tanks
            float minSq = minSpacing * minSpacing;
            for (int p = 0; p < PropaneTanks.Count; p++)
            {
                float dx = candidate.x - PropaneTanks[p].Position.x;
                float dz = candidate.z - PropaneTanks[p].Position.z;
                if (dx * dx + dz * dz < minSq) return false;
            }
            // Ensure clear of 1F walls & sits cleanly on Floor 1
            float fy = SampleFloorHeight(candidate.x, candidate.z, out _, 0f);
            if (Mathf.Abs(fy) > 0.65f) return false;
            Vector2 res = ResolvePlayerWallsXZ(candidate.x, candidate.z, 0.85f, 0f);
            if ((res.x - candidate.x) * (res.x - candidate.x) + (res.y - candidate.z) * (res.y - candidate.z) > 0.35f * 0.35f)
                return false;
            return true;
        }

        private void PopulatePropaneGrillTanks(System.Random rng)
        {
            int targetCount = rng != null ? rng.Next(PropaneTankMinCount, PropaneTankMaxCount + 1) : 5;
            targetCount = Mathf.Clamp(targetCount, PropaneTankMinCount, PropaneTankMaxCount);

            var candidates = new List<Vector3>();

            // 1. Kitchen outer perimeter corners (just outside Food Court boundaries, strictly outside Food Court!)
            for (int f = 0; f < FoodCourts.Count; f++)
            {
                var fc = FoodCourts[f];
                if (fc.FloorY > 1.0f) continue;
                candidates.Add(new Vector3(fc.BoundsXZ.xMin - 2.6f, 0f, fc.BoundsXZ.yMin - 2.2f));
                candidates.Add(new Vector3(fc.BoundsXZ.xMax + 2.6f, 0f, fc.BoundsXZ.yMax + 2.2f));
                candidates.Add(new Vector3(fc.BoundsXZ.xMin - 2.6f, 0f, fc.BoundsXZ.yMax + 2.2f));
                candidates.Add(new Vector3(fc.BoundsXZ.xMax + 2.6f, 0f, fc.BoundsXZ.yMin - 2.2f));
            }

            // 2. Loading alcoves & Anchor service flanks across Grand Court corners & main wing approaches
            float flank = Mathf.Max(14f, WingHalfW - 3.0f);
            float mezEdge = Mathf.Max(22f, MezOuter - 4.0f);
            // Pair 1 near a Grand Court loading flank (5.6u apart -> enables live 0.22s chain reaction!)
            candidates.Add(new Vector3(flank, 0f, mezEdge + 12.0f));
            candidates.Add(new Vector3(flank - 5.4f, 0f, mezEdge + 13.4f));
            candidates.Add(new Vector3(-flank, 0f, -(mezEdge + 14.0f)));
            candidates.Add(new Vector3(mezEdge + 15.0f, 0f, flank));
            candidates.Add(new Vector3(-(mezEdge + 15.0f), 0f, -flank));
            candidates.Add(new Vector3(18.5f, 0f, 12.5f));
            candidates.Add(new Vector3(-18.5f, 0f, 12.5f));
            candidates.Add(new Vector3(18.5f, 0f, -13.5f));
            candidates.Add(new Vector3(flank, 0f, mezEdge + 34.0f));
            candidates.Add(new Vector3(-flank, 0f, mezEdge + 34.0f));
            candidates.Add(new Vector3(mezEdge + 32.0f, 0f, -flank));
            candidates.Add(new Vector3(-(mezEdge + 32.0f), 0f, flank));

            int nextId = 1;
            for (int i = 0; i < candidates.Count && PropaneTanks.Count < targetCount; i++)
            {
                Vector3 raw = candidates[i];
                Vector2 res = ResolvePlayerWallsXZ(raw.x, raw.z, 0.90f, 0f);
                Vector3 pos = new Vector3(res.x, 0f, res.y);
                // Allow the first paired loading-alcove tanks to sit 5.0u apart for crisp chain reactions
                float minSpace = PropaneTanks.Count == 1 ? 4.8f : 8.5f;
                if (!IsSafePropaneTankSpot(pos, minSpace)) continue;

                var tank = CreatePropaneTank(nextId++, pos);
                PropaneTanks.Add(tank);
            }

            // Safety ring fallback so every seed/layout guarantees >= 4 tanks (4..6)
            if (PropaneTanks.Count < PropaneTankMinCount)
            {
                float[] angles = { 28f, 118f, 208f, 298f, 72f, 252f };
                float[] radii = { 16.5f, 21.5f, 26.0f };
                for (int r = 0; r < radii.Length && PropaneTanks.Count < PropaneTankMinCount; r++)
                {
                    for (int a = 0; a < angles.Length && PropaneTanks.Count < PropaneTankMinCount; a++)
                    {
                        float rad = angles[a] * Mathf.Deg2Rad;
                        Vector2 res = ResolvePlayerWallsXZ(Mathf.Cos(rad) * radii[r], Mathf.Sin(rad) * radii[r], 0.90f, 0f);
                        Vector3 pos = new Vector3(res.x, 0f, res.y);
                        if (!IsSafePropaneTankSpot(pos, 6.0f)) continue;
                        PropaneTanks.Add(CreatePropaneTank(nextId++, pos));
                    }
                }
            }
        }

        private PropaneTankInfo CreatePropaneTank(int id, Vector3 worldPos)
        {
            var root = new GameObject($"PropaneGrillTank_{id}");
            root.transform.SetParent(_mallRoot.transform, false);
            root.transform.position = worldPos;

            Color tankRed = new Color(0.88f, 0.12f, 0.14f);
            Color cautionYellow = new Color(1.00f, 0.84f, 0.08f);
            Color brassCol = new Color(0.86f, 0.68f, 0.24f);
            Color steelDark = new Color(0.24f, 0.27f, 0.32f);

            // Sculpted non-blocky pressurized propane cylinder (ProceduralOrganicMesh!)
            CreateOrganicPart("TankFootRing", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 0.08f, 0f), new Vector3(0.68f, 0.16f, 0.68f), steelDark, null, 0f, 0.45f, 0.65f);
            var bodyGo = CreateOrganicPart("TankBody", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 0.68f, 0f), new Vector3(0.84f, 1.08f, 0.84f), tankRed, null, 0.06f, 0.82f, 0.22f);
            var domeGo = CreateOrganicPart("TankDomeShoulder", OrganicMeshKind.Sphere, root.transform, new Vector3(0f, 1.20f, 0f), new Vector3(0.84f, 0.44f, 0.84f), tankRed, null, 0.06f, 0.84f, 0.22f);
            var bandGo = CreateOrganicPart("TankCautionBand", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 0.72f, 0f), new Vector3(0.875f, 0.22f, 0.875f), cautionYellow, null, 0.28f, 0.55f, 0.05f);
            CreateOrganicPart("TankCollarShroud", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 1.46f, 0f), new Vector3(0.42f, 0.22f, 0.42f), tankRed, null, 0f, 0.72f, 0.24f);
            CreateOrganicPart("TankBrassValveStem", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 1.56f, 0f), new Vector3(0.14f, 0.24f, 0.14f), brassCol, null, 0f, 0.82f, 0.86f);
            CreateOrganicPart("TankBrassWheel", OrganicMeshKind.Cylinder, root.transform, new Vector3(0f, 1.69f, 0f), new Vector3(0.28f, 0.055f, 0.28f), brassCol, null, 0f, 0.85f, 0.88f);
            CreateOrganicPart("TankBrassNozzle", OrganicMeshKind.Cylinder, root.transform, new Vector3(0.11f, 1.58f, 0f), new Vector3(0.08f, 0.16f, 0.08f), brassCol, Quaternion.Euler(0f, 0f, 90f), 0f, 0.82f, 0.86f);

            return new PropaneTankInfo
            {
                Id = id,
                Position = worldPos,
                Hp = PropaneTriggerHp,
                MaxHp = PropaneTriggerHp,
                State = PropaneTankState.Intact,
                HissTimer = 0f,
                HitFlashTimer = 0f,
                VisualRoot = root,
                BodyRenderer = bodyGo.GetComponent<MeshRenderer>(),
                DomeRenderer = domeGo.GetComponent<MeshRenderer>(),
                BandRenderer = bandGo.GetComponent<MeshRenderer>(),
                ScorchVisual = null,
                BaseBodyColor = tankRed
            };
        }

        public PropaneTankInfo FindNearestIntactPropaneTank(Vector3 fromPos)
        {
            PropaneTankInfo best = null;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < PropaneTanks.Count; i++)
            {
                var t = PropaneTanks[i];
                if (t.State != PropaneTankState.Intact) continue;
                float dx = t.Position.x - fromPos.x;
                float dz = t.Position.z - fromPos.z;
                float dSq = dx * dx + dz * dz;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    best = t;
                }
            }
            return best;
        }

        public bool DamagePropaneTankAt(Vector3 pos, float radius, float damage, out PropaneTankInfo hitTank)
        {
            hitTank = null;
            if (damage <= 0f || PropaneTanks.Count == 0) return false;
            float effR = radius + 0.72f;
            float effRSq = effR * effR;

            for (int i = 0; i < PropaneTanks.Count; i++)
            {
                var t = PropaneTanks[i];
                if (t.State != PropaneTankState.Intact) continue;
                if (Mathf.Abs(pos.y - t.Position.y) > 2.4f) continue;

                float dx = pos.x - t.Position.x;
                float dz = pos.z - t.Position.z;
                if (dx * dx + dz * dz <= effRSq)
                {
                    hitTank = t;
                    t.Hp -= damage;
                    t.HitFlashTimer = 0.12f;
                    if (t.Hp <= 0f)
                    {
                        TriggerPropaneTankHiss(t, PropaneHissDuration);
                    }
                    else
                    {
                        AudioSynth.Instance?.PlayClang();
                    }
                    return true;
                }
            }
            return false;
        }

        public bool TriggerPropaneTankHiss(PropaneTankInfo tank, float delaySec = PropaneHissDuration)
        {
            if (tank == null || tank.State != PropaneTankState.Intact) return false;
            tank.State = PropaneTankState.Hissing;
            tank.Hp = 0f;
            tank.HissTimer = Mathf.Max(0.05f, delaySec);
            AudioSynth.Instance?.PlayPropaneHiss();
            return true;
        }

        public void TickPropaneTanks(float dt, System.Action<PropaneTankInfo> onDetonate)
        {
            if (PropaneTanks.Count == 0) return;

            for (int i = 0; i < PropaneTanks.Count; i++)
            {
                var t = PropaneTanks[i];
                if (t.State == PropaneTankState.Detonated) continue;

                if (t.State == PropaneTankState.Intact)
                {
                    if (t.HitFlashTimer > 0f)
                    {
                        t.HitFlashTimer = Mathf.Max(0f, t.HitFlashTimer - dt);
                        float flashT = t.HitFlashTimer / 0.12f;
                        Color c = Color.Lerp(t.BaseBodyColor, Color.white, flashT * 0.75f);
                        SetPropaneRendererColor(t.BodyRenderer, c, 0.06f + flashT * 1.1f);
                        SetPropaneRendererColor(t.DomeRenderer, c, 0.06f + flashT * 1.1f);
                    }
                    continue;
                }

                // Hissing state: rapid orange-white warning pulse + pressurized jitter before detonation!
                t.HissTimer -= dt;
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 48f + t.Id * 1.7f);
                Color warnCol = Color.Lerp(new Color(1.00f, 0.44f, 0.06f), new Color(1.00f, 0.96f, 0.82f), pulse);
                SetPropaneRendererColor(t.BodyRenderer, warnCol, 1.25f + pulse * 1.45f);
                SetPropaneRendererColor(t.DomeRenderer, warnCol, 1.25f + pulse * 1.45f);
                if (t.VisualRoot != null)
                {
                    float jitter = 0.055f;
                    t.VisualRoot.transform.position = t.Position + new Vector3(
                        Mathf.Sin(Time.time * 65f + t.Id) * jitter,
                        0f,
                        Mathf.Cos(Time.time * 73f + t.Id) * jitter);
                }

                if (t.HissTimer <= 0f)
                {
                    t.State = PropaneTankState.Detonated;
                    PropaneDetonationsCount++;
                    if (t.VisualRoot != null)
                    {
                        t.VisualRoot.transform.position = t.Position;
                        t.VisualRoot.SetActive(false);
                    }

                    // Spawn dark charred floor scorch decal at blast center
                    t.ScorchVisual = SpawnPropaneScorchDecal(t.Position);

                    // Chain-react any nearby intact propane tank within 7.5u after 0.22s stagger!
                    float chainRadSq = PropaneBlastRadius * PropaneBlastRadius;
                    for (int otherIdx = 0; otherIdx < PropaneTanks.Count; otherIdx++)
                    {
                        var other = PropaneTanks[otherIdx];
                        if (other.State != PropaneTankState.Intact) continue;
                        if (Mathf.Abs(other.Position.y - t.Position.y) > 2.4f) continue;
                        float dx = other.Position.x - t.Position.x;
                        float dz = other.Position.z - t.Position.z;
                        if (dx * dx + dz * dz <= chainRadSq)
                        {
                            TriggerPropaneTankHiss(other, PropaneChainReactionDelay);
                        }
                    }

                    onDetonate?.Invoke(t);
                }
            }
        }

        private GameObject SpawnPropaneScorchDecal(Vector3 pos)
        {
            var scorchRoot = new GameObject("PropaneScorchDecal");
            scorchRoot.transform.SetParent(_mallRoot.transform, false);
            float fy = SampleFloorHeight(pos.x, pos.z, out _, pos.y);
            scorchRoot.transform.position = new Vector3(pos.x, fy + 0.025f, pos.z);

            Color outerChar = new Color(0.14f, 0.12f, 0.11f);
            Color innerSoot = new Color(0.07f, 0.06f, 0.06f);
            Color emberRim = new Color(0.42f, 0.16f, 0.06f);
            CreateOrganicPart("ScorchOuterRing", OrganicMeshKind.Cylinder, scorchRoot.transform, Vector3.zero, new Vector3(5.6f, 0.03f, 5.6f), outerChar, null, 0f, 0.12f);
            CreateOrganicPart("ScorchInnerCore", OrganicMeshKind.Cylinder, scorchRoot.transform, new Vector3(0f, 0.012f, 0f), new Vector3(3.1f, 0.035f, 3.1f), innerSoot, null, 0f, 0.08f);
            CreateOrganicPart("ScorchEmberRim", OrganicMeshKind.Cylinder, scorchRoot.transform, new Vector3(0f, 0.008f, 0f), new Vector3(4.1f, 0.028f, 4.1f), emberRim, null, 0.25f, 0.18f);
            return scorchRoot;
        }

        private static void SetPropaneRendererColor(MeshRenderer mr, Color col, float emissive)
        {
            if (mr == null || mr.sharedMaterial == null) return;
            var mat = mr.sharedMaterial;
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissiveStrength")) mat.SetFloat("_EmissiveStrength", emissive);
            if (mat.HasProperty("_EmissionColor"))
            {
                if (emissive > 0.01f)
                {
                    mat.EnableKeyword("_EMISSION");
                    mat.SetColor("_EmissionColor", col * (1.25f * emissive));
                }
                else
                {
                    mat.SetColor("_EmissionColor", Color.black);
                }
            }
        }

        // --- Playable Retro 90s Mall Jukebox (1 per Stage in Grand Court promenade lounge) ---

        private void BuildGrandCourtJukebox()
        {
            // Clean promenade lounge spot in Grand Court (clear of fountain, kiosks, Control Room door & Stage Exit Door)
            Vector3[] loungeSpots =
            {
                new Vector3(-13.8f, 0f, -12.6f),
                new Vector3(13.8f, 0f, 12.6f),
                new Vector3(-14.4f, 0f, 11.4f),
                new Vector3(12.8f, 0f, -11.4f)
            };

            Vector3 chosen = loungeSpots[0];
            for (int i = 0; i < loungeSpots.Length; i++)
            {
                Vector3 c = loungeSpots[i];
                Vector2 res = ResolvePlayerWallsXZ(c.x, c.z, 1.15f, 0f);
                Vector3 safe = new Vector3(res.x, 0f, res.y);
                if (!IsInsidePlayableMall(safe.x, safe.z, 1.0f, includeControlRoom: false)) continue;
                if (IsPointInFoodCourt(safe, 1.5f)) continue;
                if ((new Vector2(safe.x - ControlRoomDoorCenter.x, safe.z - ControlRoomDoorCenter.z)).sqrMagnitude < 6.0f * 6.0f) continue;
                if ((new Vector2(safe.x - StageExitDoorPos.x, safe.z - StageExitDoorPos.z)).sqrMagnitude < 6.0f * 6.0f) continue;
                chosen = safe;
                break;
            }

            JukeboxPosition = chosen;
            HasJukebox = true;

            var jb = new GameObject("Retro90sMallJukebox").transform;
            jb.SetParent(_mallRoot.transform, false);
            jb.position = chosen;
            // Face cleanly toward the Grand Court center fountain
            Vector3 toCenter = new Vector3(-chosen.x, 0f, -chosen.z);
            jb.rotation = toCenter.sqrMagnitude > 0.01f ? Quaternion.LookRotation(toCenter.normalized, Vector3.up) : Quaternion.identity;
            _jukeboxRoot = jb;

            Color walnutWood = new Color(0.46f, 0.22f, 0.11f);
            Color chromeTrim = new Color(0.84f, 0.88f, 0.94f);
            Color grilleGold = new Color(0.96f, 0.78f, 0.24f);
            Color speakerCloth = new Color(0.16f, 0.13f, 0.18f);
            Color neonMagenta = new Color(1.00f, 0.16f, 0.72f);
            Color neonCyan = new Color(0.18f, 0.94f, 1.00f);
            Color warmWindow = new Color(1.00f, 0.92f, 0.64f);

            Material woodMat = CreateArchitecturalMaterial(walnutWood, 0f, 0.56f, 0.08f);
            Material chromeMat = CreateArchitecturalMaterial(chromeTrim, 0.08f, 0.86f, 0.82f);

            // Chunky beveled walnut cabinet base & upper body
            ProceduralBevelMesh.CreateBevelBox("JukeboxPlinth", jb, new Vector3(0f, 0.14f, 0f), new Vector3(1.76f, 0.28f, 1.18f), chromeMat, BevelStyle.Tight);
            ProceduralBevelMesh.CreateBevelBox("JukeboxCabinet", jb, new Vector3(0f, 1.18f, -0.02f), new Vector3(1.62f, 1.92f, 1.06f), woodMat, BevelStyle.Chunky);

            // Smooth arched retro top crown (Sculpted cylinder laid horizontally along Z!)
            CreateOrganicPart("JukeboxArchDome", OrganicMeshKind.Cylinder, jb, new Vector3(0f, 2.08f, -0.02f), new Vector3(1.64f, 1.06f, 1.64f), walnutWood, Quaternion.Euler(90f, 0f, 0f), 0f, 0.58f, 0.10f);

            // Glowing neon outer arch tubes (7 smooth cylindrical segments along top arch + vertical side pillars!)
            var leftTube = CreateOrganicPart("JukeboxNeonSideL", OrganicMeshKind.Cylinder, jb, new Vector3(-0.78f, 1.16f, 0.50f), new Vector3(0.15f, 1.78f, 0.15f), neonMagenta, null, 1.75f, 0.88f);
            var rightTube = CreateOrganicPart("JukeboxNeonSideR", OrganicMeshKind.Cylinder, jb, new Vector3(0.78f, 1.16f, 0.50f), new Vector3(0.15f, 1.78f, 0.15f), neonCyan, null, 1.75f, 0.88f);
            _jukeboxNeonRenderers.Add(leftTube.GetComponent<MeshRenderer>());
            _jukeboxNeonRenderers.Add(rightTube.GetComponent<MeshRenderer>());

            const int archSteps = 7;
            for (int s = 0; s < archSteps; s++)
            {
                float a = Mathf.PI * (s / (float)(archSteps - 1)); // 0 (right) .. PI (left)
                float ax = Mathf.Cos(a) * 0.78f;
                float ay = 2.08f + Mathf.Sin(a) * 0.78f;
                Color segCol = (s % 2 == 0) ? neonMagenta : neonCyan;
                var segGo = CreateOrganicPart($"JukeboxNeonArch_{s}", OrganicMeshKind.Sphere, jb, new Vector3(ax, ay, 0.50f), new Vector3(0.24f, 0.24f, 0.20f), segCol, null, 1.85f, 0.90f);
                _jukeboxNeonRenderers.Add(segGo.GetComponent<MeshRenderer>());
            }

            // Lower illuminated speaker grille + gold vertical chrome bars
            CreateLocalBox("SpeakerBacking", jb, new Vector3(0f, 0.72f, 0.52f), new Vector3(1.18f, 0.86f, 0.08f), speakerCloth, 0.08f, 0.22f);
            for (int g = -3; g <= 3; g++)
            {
                CreateOrganicPart($"SpeakerBar_{g}", OrganicMeshKind.Cylinder, jb, new Vector3(g * 0.16f, 0.72f, 0.56f), new Vector3(0.045f, 0.80f, 0.045f), grilleGold, null, 0.22f, 0.84f, 0.85f);
            }

            // Warm illuminated song-selector title-strip display window + selector buttons
            var winGo = CreateLocalBox("SongSelectorWindow", jb, new Vector3(0f, 1.66f, 0.53f), new Vector3(1.16f, 0.58f, 0.09f), warmWindow, 1.45f, 0.88f);
            _jukeboxWindowRenderer = winGo.GetComponent<MeshRenderer>();
            CreateLocalBox("SelectorButtonStrip", jb, new Vector3(0f, 1.24f, 0.55f), new Vector3(1.18f, 0.14f, 0.12f), chromeTrim, 0.10f, 0.82f, 0.80f);
            for (int b = -3; b <= 3; b++)
            {
                CreateLocalBox($"SelectorBtn_{b}", jb, new Vector3(b * 0.15f, 1.24f, 0.62f), new Vector3(0.08f, 0.08f, 0.05f), (b % 2 == 0) ? neonMagenta : neonCyan, 0.95f);
            }

            // Subtle warm neon accent light right in front of the jukebox
            CreateStorePointLight("GrandCourtJukeboxGlow", chosen + jb.forward * 1.6f + Vector3.up * 2.2f, neonMagenta, range: 11.5f, intensity: 1.55f);
            ApplyJukeboxThemeColors(_jukeboxColorThemeIndex, boost: 0f);
        }

        public bool IsPlayerNearJukebox(Vector3 pos)
        {
            if (!HasJukebox) return false;
            if (Mathf.Abs(pos.y - JukeboxPosition.y) > 2.2f) return false;
            float dx = pos.x - JukeboxPosition.x;
            float dz = pos.z - JukeboxPosition.z;
            return (dx * dx + dz * dz) <= JukeboxInteractRadius * JukeboxInteractRadius;
        }

        public bool TryHitJukeboxByShot(Vector3 pos, float radius)
        {
            if (!HasJukebox || _jukeboxShotCooldown > 0f) return false;
            if (Mathf.Abs(pos.y - JukeboxPosition.y) > 2.8f) return false;
            float effR = radius + 1.10f;
            float dx = pos.x - JukeboxPosition.x;
            float dz = pos.z - JukeboxPosition.z;
            if (dx * dx + dz * dz <= effR * effR)
            {
                _jukeboxShotCooldown = 0.65f;
                return true;
            }
            return false;
        }

        public void PulseJukeboxVisual(int trackIndex)
        {
            _jukeboxColorThemeIndex = ((trackIndex % AudioSynth.JukeboxTrackCount) + AudioSynth.JukeboxTrackCount) % AudioSynth.JukeboxTrackCount;
            _jukeboxPulseTimer = 0.75f;
            ApplyJukeboxThemeColors(_jukeboxColorThemeIndex, boost: 1.0f);
            SpawnJukeboxNoteBurst();
        }

        private void ApplyJukeboxThemeColors(int trackIdx, float boost)
        {
            Color primary, secondary;
            switch (trackIdx)
            {
                case 1: // Black Friday Bassline
                    primary = new Color(1.00f, 0.22f, 0.34f);
                    secondary = new Color(1.00f, 0.80f, 0.16f);
                    break;
                case 2: // Flooded Synthwave
                    primary = new Color(0.16f, 0.92f, 1.00f);
                    secondary = new Color(0.46f, 0.36f, 1.00f);
                    break;
                case 3: // Backrooms Industrial
                    primary = new Color(1.00f, 0.82f, 0.20f);
                    secondary = new Color(1.00f, 0.46f, 0.12f);
                    break;
                default: // 90s Mall Muzak
                    primary = new Color(1.00f, 0.16f, 0.72f);
                    secondary = new Color(0.18f, 0.94f, 1.00f);
                    break;
            }
            float em = 1.65f + boost * 1.10f;
            for (int i = 0; i < _jukeboxNeonRenderers.Count; i++)
            {
                Color c = (i % 2 == 0) ? primary : secondary;
                SetPropaneRendererColor(_jukeboxNeonRenderers[i], c, em);
            }
            if (_jukeboxWindowRenderer != null)
            {
                Color winCol = Color.Lerp(new Color(1.00f, 0.92f, 0.64f), Color.white, boost * 0.45f);
                SetPropaneRendererColor(_jukeboxWindowRenderer, winCol, 1.35f + boost * 0.85f);
            }
        }

        private void SpawnJukeboxNoteBurst()
        {
            if (_jukeboxRoot == null) return;
            Color[] noteCols =
            {
                new Color(1.00f, 0.22f, 0.78f),
                new Color(0.18f, 0.96f, 1.00f),
                new Color(1.00f, 0.86f, 0.20f),
                new Color(0.42f, 1.00f, 0.56f)
            };

            for (int n = 0; n < 6; n++)
            {
                var noteGo = new GameObject($"JukeboxNote_{n}");
                noteGo.transform.SetParent(_mallRoot.transform, false);
                float ang = (n / 6f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.2f, 0.2f);
                noteGo.transform.position = JukeboxPosition + new Vector3(Mathf.Cos(ang) * 0.55f, 2.75f + n * 0.08f, Mathf.Sin(ang) * 0.55f);
                Color nc = noteCols[n % noteCols.Length];

                // Chunky floating musical eighth-note silhouette (head + stem + flag)
                CreateOrganicPart("NoteHead", OrganicMeshKind.Sphere, noteGo.transform, new Vector3(-0.08f, 0f, 0f), new Vector3(0.24f, 0.18f, 0.18f), nc, null, 1.65f);
                CreateOrganicPart("NoteStem", OrganicMeshKind.Cylinder, noteGo.transform, new Vector3(0.02f, 0.22f, 0f), new Vector3(0.055f, 0.44f, 0.055f), nc, null, 1.65f);
                CreateLocalBox("NoteFlag", noteGo.transform, new Vector3(0.14f, 0.38f, 0f), new Vector3(0.24f, 0.10f, 0.06f), nc, 1.65f);

                _jukeboxNotes.Add(new JukeboxMusicNote
                {
                    Active = true,
                    Transform = noteGo.transform,
                    Velocity = new Vector3(Mathf.Cos(ang) * 1.45f, UnityEngine.Random.Range(2.1f, 3.2f), Mathf.Sin(ang) * 1.45f),
                    Life = 1.15f,
                    MaxLife = 1.15f
                });
            }
        }

        public void TickJukebox(float dt)
        {
            if (_jukeboxShotCooldown > 0f)
                _jukeboxShotCooldown = Mathf.Max(0f, _jukeboxShotCooldown - dt);

            if (_jukeboxPulseTimer > 0f)
            {
                _jukeboxPulseTimer = Mathf.Max(0f, _jukeboxPulseTimer - dt);
                float t = _jukeboxPulseTimer / 0.75f;
                ApplyJukeboxThemeColors(_jukeboxColorThemeIndex, boost: t);
                if (_jukeboxRoot != null)
                {
                    float bounce = 1f + Mathf.Sin(t * Mathf.PI) * 0.07f;
                    _jukeboxRoot.localScale = new Vector3(bounce, 1f + Mathf.Sin(t * Mathf.PI) * 0.04f, bounce);
                }
            }
            else if (_jukeboxRoot != null && _jukeboxRoot.localScale != Vector3.one)
            {
                _jukeboxRoot.localScale = Vector3.one;
            }

            // Animate floating colorful musical notes
            for (int i = _jukeboxNotes.Count - 1; i >= 0; i--)
            {
                var note = _jukeboxNotes[i];
                note.Life -= dt;
                if (note.Life <= 0f || note.Transform == null)
                {
                    if (note.Transform != null) Destroy(note.Transform.gameObject);
                    _jukeboxNotes.RemoveAt(i);
                    continue;
                }
                note.Transform.position += note.Velocity * dt;
                note.Velocity *= Mathf.Clamp01(1f - dt * 1.4f);
                note.Transform.Rotate(0f, 110f * dt, 0f);
                float scaleFrac = Mathf.Clamp01(note.Life / note.MaxLife);
                note.Transform.localScale = Vector3.one * Mathf.Lerp(0.25f, 1.15f, scaleFrac);
                _jukeboxNotes[i] = note;
            }
        }
    }
}

