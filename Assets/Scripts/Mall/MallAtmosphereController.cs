using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Data;

namespace LetThemEat.Mall
{
    /// <summary>
    /// Living Stage 1-4 Biome Atmosphere & Lighting FX Controller (Spec 033 / T-036).
    /// Lightweight GPU-friendly pooled atmosphere systems (pool <= 40 animated particles per stage, zero per-frame allocs):
    /// - Stage 1 (Classic 90s Mall): Golden skylight dust motes (~28) + expanding turquoise Grand Court fountain ripple rings.
    /// - Stage 2 (Black Friday Night): Drifting winter snowfall (~36) + twinkling multi-color holiday string garlands along 2F brass railings.
    /// - Stage 3 (Abandoned Flooded Mall): Animated ceiling water-drip drops splashing expanding white ripple rings (~18) +
    ///   sculpted smooth hanging moss/vine tendrils from 2F railings & skylight arches + subtle slow overcast storm shimmer.
    /// - Stage 4 (Employees-Only Backrooms Wing): Subtle ballast-flicker overhead fluorescent fixtures (<= 12% amplitude),
    ///   exposed red/yellow overhead HVAC ductwork pipes, black-and-yellow caution bollards, and sparking electrical junction boxes.
    /// </summary>
    public class MallAtmosphereController : MonoBehaviour
    {
        public MallBiomeType ActiveBiomeType { get; private set; } = MallBiomeType.ClassicMall;
        public int ActiveStageIndex { get; private set; } = 1;
        public int ActiveAtmosParticles { get; private set; }
        public int HolidayBulbsCount { get; private set; }
        public int VineStrandsCount { get; private set; }
        public int HvacPipeCount { get; private set; }
        public int FluorescentFixtureCount { get; private set; }
        public int CautionBollardCount { get; private set; }
        public int SparkBoxCount { get; private set; }
        public int FountainRippleCount { get; private set; }

        private struct DustMote
        {
            public Transform Transform;
            public Vector3 BasePos;
            public float Phase;
            public float Speed;
            public float RadiusXZ;
            public float DriftY;
            public float BaseScale;
        }

        private struct FountainRipple
        {
            public Transform Transform;
            public Material Material;
            public float PhaseOffset;
            public float Speed;
            public Color BaseColor;
        }

        private struct SnowFlake
        {
            public Transform Transform;
            public Vector3 OriginXZ;
            public float Y;
            public float MinY;
            public float MaxY;
            public float FallSpeed;
            public float SwayPhase;
            public float SwayAmp;
            public float Scale;
            public int DoorIndex;
        }

        private struct WaterDrip
        {
            public Transform DropTransform;
            public Transform RippleTransform;
            public Material RippleMaterial;
            public Vector3 PuddlePos;
            public float CeilingY;
            public float DropY;
            public float FallSpeed;
            public float WaitTimer;
            public float RippleAge;
            public float RippleDuration;
            public bool RippleActive;
        }

        private struct VineTendril
        {
            public Transform Root;
            public Quaternion BaseRot;
            public float Phase;
            public float SwayDeg;
        }

        private struct SparkParticle
        {
            public Transform Transform;
            public Vector3 Pos;
            public Vector3 Vel;
            public float Life;
            public float MaxLife;
            public bool Active;
        }

        private GameObject _atmosRoot;
        private MallGenerator _mall;
        private Shader _toonShader;
        private Shader _litShader;

        // Stage 1
        private readonly List<DustMote> _dustMotes = new List<DustMote>(32);
        private readonly List<FountainRipple> _fountainRipples = new List<FountainRipple>(6);

        // Stage 2
        private readonly List<SnowFlake> _snowFlakes = new List<SnowFlake>(40);
        private readonly List<Material> _holidayBulbMats = new List<Material>(4);
        private readonly List<Color> _holidayBulbBaseCols = new List<Color>(4);

        // Stage 3
        private readonly List<WaterDrip> _waterDrips = new List<WaterDrip>(20);
        private readonly List<VineTendril> _vineTendrils = new List<VineTendril>(48);
        private Color _stage3BaseCloudCol = new Color(0.760f, 0.860f, 0.880f);

        // Stage 4
        private readonly List<Material> _ballastFluoroMats = new List<Material>(4);
        private readonly List<Color> _ballastBaseColors = new List<Color>(4);
        private readonly List<Vector3> _sparkBoxOrigins = new List<Vector3>(8);
        private readonly List<SparkParticle> _sparkPool = new List<SparkParticle>(16);
        private float _sparkBurstTimer;
        private int _sparkCursor;
        private int _sparkBoxCursor;

        public void RebuildForMall(MallGenerator mall, StageBiomeConfig biomeConfig, int seed)
        {
            _mall = mall;
            ActiveBiomeType = biomeConfig != null ? biomeConfig.biomeType : MallBiomeType.ClassicMall;
            ActiveStageIndex = biomeConfig != null ? biomeConfig.stageIndex : 1;

            ClearCurrentAtmosphere();

            if (mall == null) return;

            _toonShader = Shader.Find("LetThemEat/ToonMallURP");
            _litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            _atmosRoot = new GameObject($"MallLivingAtmosphere_Stage{ActiveStageIndex}_{ActiveBiomeType}");
            Transform parent = mall.MallRootTransform != null ? mall.MallRootTransform : transform;
            _atmosRoot.transform.SetParent(parent, false);

            var rng = new System.Random(seed ^ (ActiveStageIndex * 4099));

            switch (ActiveBiomeType)
            {
                case MallBiomeType.BlackFriday:
                    BuildStage2BlackFridayAtmosphere(mall, rng);
                    break;
                case MallBiomeType.FloodedMall:
                    BuildStage3FloodedAtmosphere(mall, rng);
                    break;
                case MallBiomeType.BackroomsWing:
                    BuildStage4BackroomsAtmosphere(mall, rng);
                    break;
                default:
                    BuildStage1ClassicAtmosphere(mall, rng);
                    break;
            }
        }

        private void ClearCurrentAtmosphere()
        {
            if (_atmosRoot != null)
            {
                Destroy(_atmosRoot);
                _atmosRoot = null;
            }
            _dustMotes.Clear();
            _fountainRipples.Clear();
            _snowFlakes.Clear();
            _holidayBulbMats.Clear();
            _holidayBulbBaseCols.Clear();
            _waterDrips.Clear();
            _vineTendrils.Clear();
            _ballastFluoroMats.Clear();
            _ballastBaseColors.Clear();
            _sparkBoxOrigins.Clear();
            _sparkPool.Clear();

            ActiveAtmosParticles = 0;
            HolidayBulbsCount = 0;
            VineStrandsCount = 0;
            HvacPipeCount = 0;
            FluorescentFixtureCount = 0;
            CautionBollardCount = 0;
            SparkBoxCount = 0;
            FountainRippleCount = 0;
            _sparkBurstTimer = 0.75f;
            _sparkCursor = 0;
            _sparkBoxCursor = 0;
        }

        private Material CreateEmissiveMat(Color color, float emissiveStrength, float smoothness = 0.45f, float metallic = 0f)
        {
            Shader s = _toonShader ?? _litShader;
            var mat = new Material(s);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (emissiveStrength > 0.001f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", color * emissiveStrength);
            }
            return mat;
        }

        private Material CreateTranslucentMat(Color color, float emissiveStrength = 0.25f)
        {
            Shader s = _litShader ?? _toonShader;
            var mat = new Material(s);
            mat.color = color;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.85f);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            mat.renderQueue = 3000;
            if (emissiveStrength > 0.001f && mat.HasProperty("_EmissionColor"))
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(color.r, color.g, color.b, 1f) * emissiveStrength);
            }
            return mat;
        }

        // =========================================================================
        // STAGE 1: CLASSIC 90S MALL — GOLDEN DUST MOTES + FOUNTAIN RIPPLE RINGS
        // =========================================================================
        private void BuildStage1ClassicAtmosphere(MallGenerator mall, System.Random rng)
        {
            var stage1Root = new GameObject("Stage1_GoldenAtriumFX").transform;
            stage1Root.SetParent(_atmosRoot.transform, false);

            Material moteMat = CreateTranslucentMat(new Color(1.00f, 0.90f, 0.58f, 0.62f), emissiveStrength: 1.45f);
            float well = Mathf.Max(14f, mall.WellHalf - 3.5f);

            const int moteCount = 28;
            for (int i = 0; i < moteCount; i++)
            {
                Vector3 basePos;
                if (i < 20)
                {
                    // Drifting through Grand Court skylight sunbeams
                    float mx = (float)(rng.NextDouble() * 2.0 - 1.0) * well;
                    float mz = (float)(rng.NextDouble() * 2.0 - 1.0) * well;
                    float my = 2.6f + (float)rng.NextDouble() * (mall.Floor2Y + 1.5f);
                    basePos = new Vector3(mx, my, mz);
                }
                else
                {
                    // Drifting in corridor skylight pools
                    int wing = i % 4;
                    float dist = mall.MezOuter + 14f + (float)rng.NextDouble() * 54f;
                    float lat = (float)(rng.NextDouble() * 2.0 - 1.0) * (mall.WingHalfW * 0.45f);
                    float my = 3.2f + (float)rng.NextDouble() * 9.5f;
                    if (wing == 0) basePos = new Vector3(lat, my, dist);
                    else if (wing == 1) basePos = new Vector3(lat, my, -dist);
                    else if (wing == 2) basePos = new Vector3(dist, my, lat);
                    else basePos = new Vector3(-dist, my, lat);
                }

                float sc = 0.09f + (float)rng.NextDouble() * 0.08f;
                var moteGo = ProceduralOrganicMesh.CreatePart(
                    $"GoldenDustMote_{i}",
                    OrganicMeshKind.Sphere,
                    stage1Root,
                    basePos,
                    Vector3.one * sc,
                    moteMat,
                    castShadows: false);

                _dustMotes.Add(new DustMote
                {
                    Transform = moteGo.transform,
                    BasePos = basePos,
                    Phase = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    Speed = 0.32f + (float)rng.NextDouble() * 0.40f,
                    RadiusXZ = 0.55f + (float)rng.NextDouble() * 1.15f,
                    DriftY = 0.40f + (float)rng.NextDouble() * 0.85f,
                    BaseScale = sc
                });
            }

            // 4 Expanding translucent turquoise water ripple rings around Grand Court fountain jets
            Color rippleCol = new Color(0.32f, 0.94f, 0.98f, 0.48f);
            const int rippleCount = 4;
            for (int r = 0; r < rippleCount; r++)
            {
                Material rMat = CreateTranslucentMat(rippleCol, emissiveStrength: 0.75f);
                var ringGo = ProceduralOrganicMesh.CreatePart(
                    $"AtmosFountainRipple_{r}",
                    OrganicMeshKind.Cylinder,
                    stage1Root,
                    new Vector3(0f, 0.34f + r * 0.003f, 0f),
                    new Vector3(2.2f, 0.018f, 2.2f),
                    rMat,
                    castShadows: false);

                _fountainRipples.Add(new FountainRipple
                {
                    Transform = ringGo.transform,
                    Material = rMat,
                    PhaseOffset = r / (float)rippleCount,
                    Speed = 0.34f,
                    BaseColor = rippleCol
                });
            }

            FountainRippleCount = _fountainRipples.Count;
            ActiveAtmosParticles = _dustMotes.Count + _fountainRipples.Count;
        }

        // =========================================================================
        // STAGE 2: BLACK FRIDAY NIGHT — SNOWFALL + TWINKLING 2F HOLIDAY GARLANDS
        // =========================================================================
        private void BuildStage2BlackFridayAtmosphere(MallGenerator mall, System.Random rng)
        {
            var stage2Root = new GameObject("Stage2_BlackFridayAtmosphereFX").transform;
            stage2Root.SetParent(_atmosRoot.transform, false);

            // 1. Drifting winter snowfall specks (~36 particles beneath vaulted skylights & exterior doorways)
            Material snowMat = CreateTranslucentMat(new Color(0.92f, 0.97f, 1.00f, 0.82f), emissiveStrength: 0.85f);
            float well = Mathf.Max(14f, mall.WellHalf - 2.0f);
            const int snowCount = 36;
            for (int i = 0; i < snowCount; i++)
            {
                Vector3 originXZ;
                float minY = 0.5f;
                float maxY = 22.0f;
                int doorIdx = -1;

                if (i < 24 || mall.GlassDoors.Count == 0)
                {
                    // Beneath starry Grand Court vaulted skylight
                    originXZ = new Vector3(
                        (float)(rng.NextDouble() * 2.0 - 1.0) * well,
                        0f,
                        (float)(rng.NextDouble() * 2.0 - 1.0) * well);
                }
                else
                {
                    // Drifting gently inside exterior mall plaza doorways
                    doorIdx = (i - 24) % mall.GlassDoors.Count;
                    var door = mall.GlassDoors[doorIdx];
                    Vector3 tangent = new Vector3(-door.InwardNormal.z, 0f, door.InwardNormal.x);
                    float lat = (float)(rng.NextDouble() * 2.0 - 1.0) * (door.DoorWidth * 0.40f);
                    float depth = 1.5f + (float)rng.NextDouble() * 14.0f;
                    originXZ = door.DoorCenter + tangent * lat + door.InwardNormal * depth;
                    originXZ.y = 0f;
                    maxY = 12.8f;
                }

                float startY = minY + (float)rng.NextDouble() * (maxY - minY);
                float sc = 0.10f + (float)rng.NextDouble() * 0.08f;
                var flakeGo = ProceduralOrganicMesh.CreatePart(
                    $"WinterSnowflake_{i}",
                    OrganicMeshKind.Sphere,
                    stage2Root,
                    new Vector3(originXZ.x, startY, originXZ.z),
                    Vector3.one * sc,
                    snowMat,
                    castShadows: false);

                _snowFlakes.Add(new SnowFlake
                {
                    Transform = flakeGo.transform,
                    OriginXZ = originXZ,
                    Y = startY,
                    MinY = minY,
                    MaxY = maxY,
                    FallSpeed = 1.05f + (float)rng.NextDouble() * 0.75f,
                    SwayPhase = (float)(rng.NextDouble() * Mathf.PI * 2.0),
                    SwayAmp = 0.45f + (float)rng.NextDouble() * 0.70f,
                    Scale = sc,
                    DoorIndex = doorIdx
                });
            }

            // 2. Twinkling Holiday String Garlands draped cleanly along 2F mezzanine brass railings
            Color[] bulbPalette =
            {
                new Color(1.00f, 0.82f, 0.22f), // Warm gold
                new Color(0.96f, 0.18f, 0.24f), // Festive crimson
                new Color(0.18f, 0.90f, 0.44f), // Emerald
                new Color(0.28f, 0.86f, 1.00f)  // Ice blue
            };
            for (int c = 0; c < bulbPalette.Length; c++)
            {
                _holidayBulbBaseCols.Add(bulbPalette[c]);
                _holidayBulbMats.Add(CreateEmissiveMat(bulbPalette[c], 1.65f, smoothness: 0.78f));
            }
            Material pineGarlandMat = CreateEmissiveMat(new Color(0.10f, 0.34f, 0.16f), 0.05f, smoothness: 0.22f);

            float railY = mall.Floor2Y + 0.88f;
            float span = mall.WellHalf - 0.35f;
            const int swagsPerSide = 4;
            const int bulbsPerSwag = 4;
            int bulbGlobalIdx = 0;

            for (int side = 0; side < 4; side++)
            {
                for (int sw = 0; sw < swagsPerSide; sw++)
                {
                    float t0 = -1f + (sw / (float)swagsPerSide) * 2f;
                    float t1 = -1f + ((sw + 1) / (float)swagsPerSide) * 2f;

                    Vector3 prevPt = Vector3.zero;
                    for (int b = 0; b <= bulbsPerSwag; b++)
                    {
                        float frac = b / (float)bulbsPerSwag;
                        float u = Mathf.Lerp(t0, t1, frac) * span;
                        float sag = Mathf.Sin(frac * Mathf.PI) * 0.56f;
                        float y = railY - sag;

                        Vector3 pt;
                        if (side == 0) pt = new Vector3(u, y, span);
                        else if (side == 1) pt = new Vector3(span, y, -u);
                        else if (side == 2) pt = new Vector3(-u, y, -span);
                        else pt = new Vector3(-span, y, u);

                        if (b > 0)
                        {
                            // Smooth draped evergreen garland strand connecting bulb anchors
                            Vector3 mid = (prevPt + pt) * 0.5f;
                            Vector3 delta = pt - prevPt;
                            float segLen = delta.magnitude;
                            if (segLen > 0.05f)
                            {
                                Quaternion segRot = Quaternion.FromToRotation(Vector3.up, delta.normalized);
                                ProceduralOrganicMesh.CreatePart(
                                    $"HolidayGarlandStrand_{side}_{sw}_{b}",
                                    OrganicMeshKind.Capsule,
                                    stage2Root,
                                    mid,
                                    new Vector3(0.22f, segLen * 1.06f, 0.22f),
                                    pineGarlandMat,
                                    segRot,
                                    castShadows: false);
                            }
                        }

                        if (b < bulbsPerSwag)
                        {
                            int ch = bulbGlobalIdx++ % _holidayBulbMats.Count;
                            ProceduralOrganicMesh.CreatePart(
                                $"HolidayGarlandBulb_{bulbGlobalIdx}",
                                OrganicMeshKind.Sphere,
                                stage2Root,
                                pt - Vector3.up * 0.14f,
                                Vector3.one * 0.28f,
                                _holidayBulbMats[ch],
                                castShadows: false);
                            HolidayBulbsCount++;
                        }

                        prevPt = pt;
                    }
                }
            }

            ActiveAtmosParticles = _snowFlakes.Count;
        }

        // =========================================================================
        // STAGE 3: ABANDONED FLOODED MALL — CEILING DRIP RIPPLES + HANGING VINES
        // =========================================================================
        private void BuildStage3FloodedAtmosphere(MallGenerator mall, System.Random rng)
        {
            var stage3Root = new GameObject("Stage3_FloodedRuinFX").transform;
            stage3Root.SetParent(_atmosRoot.transform, false);

            // 1. Animated ceiling water-drip drops splashing expanding white ripple rings (~18 active pairs)
            Material dropMat = CreateTranslucentMat(new Color(0.76f, 0.96f, 1.00f, 0.85f), emissiveStrength: 0.70f);
            Color rippleCol = new Color(0.88f, 0.98f, 1.00f, 0.72f);

            var targets = new List<Vector3>(20);
            if (mall.FloodedPuddleCenters != null)
            {
                for (int i = 0; i < mall.FloodedPuddleCenters.Count && targets.Count < 18; i++)
                {
                    targets.Add(mall.FloodedPuddleCenters[i]);
                }
            }
            // Guarantee 18 drip locations even if puddle list was smaller
            while (targets.Count < 18)
            {
                int idx = targets.Count;
                float ang = (idx / 18f) * Mathf.PI * 2f;
                float rad = 9.0f + (idx % 3) * 5.2f;
                targets.Add(new Vector3(Mathf.Cos(ang) * rad, 0.045f, Mathf.Sin(ang) * rad));
            }

            for (int i = 0; i < targets.Count; i++)
            {
                Vector3 p = targets[i];
                float ceilY = (Mathf.Abs(p.x) < mall.WellHalf && Mathf.Abs(p.z) < mall.WellHalf)
                    ? 21.5f
                    : (mall.Floor2Y - 0.65f);
                float startY = Mathf.Lerp(p.y + 1.0f, ceilY, (float)rng.NextDouble());

                var dropGo = ProceduralOrganicMesh.CreatePart(
                    $"CeilingWaterDrop_{i}",
                    OrganicMeshKind.Capsule,
                    stage3Root,
                    new Vector3(p.x, startY, p.z),
                    new Vector3(0.085f, 0.34f, 0.085f),
                    dropMat,
                    castShadows: false);

                Material rMat = CreateTranslucentMat(rippleCol, emissiveStrength: 0.55f);
                var rippleGo = ProceduralOrganicMesh.CreatePart(
                    $"PuddleSplashRipple_{i}",
                    OrganicMeshKind.Cylinder,
                    stage3Root,
                    new Vector3(p.x, 0.052f, p.z),
                    new Vector3(0.18f, 0.016f, 0.18f),
                    rMat,
                    castShadows: false);
                rippleGo.SetActive(false);

                _waterDrips.Add(new WaterDrip
                {
                    DropTransform = dropGo.transform,
                    RippleTransform = rippleGo.transform,
                    RippleMaterial = rMat,
                    PuddlePos = new Vector3(p.x, 0.052f, p.z),
                    CeilingY = ceilY,
                    DropY = startY,
                    FallSpeed = 9.5f + (float)rng.NextDouble() * 4.5f,
                    WaitTimer = (float)rng.NextDouble() * 1.4f,
                    RippleAge = 0f,
                    RippleDuration = 0.95f,
                    RippleActive = false
                });
            }

            // 2. Sculpted smooth hanging moss & vine tendrils from 2F railings & vaulted skylight arches (ZERO blocky cubes!)
            Material vineDarkMat = CreateEmissiveMat(new Color(0.14f, 0.38f, 0.20f), 0.04f, smoothness: 0.24f);
            Material vineSageMat = CreateEmissiveMat(new Color(0.24f, 0.50f, 0.28f), 0.06f, smoothness: 0.22f);

            void SpawnSmoothVineTendril(string vName, Vector3 anchorPos, float totalLen, int segs, System.Random localRng)
            {
                var vRoot = new GameObject(vName).transform;
                vRoot.SetParent(stage3Root, false);
                vRoot.position = anchorPos;

                // Moss cushion crown right at the railing/arch attachment point
                ProceduralOrganicMesh.CreatePart(
                    "MossCrown",
                    OrganicMeshKind.Sphere,
                    vRoot,
                    new Vector3(0f, -0.05f, 0f),
                    new Vector3(0.46f, 0.28f, 0.46f),
                    vineSageMat,
                    castShadows: false);

                float segLen = totalLen / Mathf.Max(2, segs);
                float curX = 0f, curY = 0f, curZ = 0f;
                for (int s = 0; s < segs; s++)
                {
                    float t = s / (float)segs;
                    float radius = Mathf.Lerp(0.15f, 0.055f, t);
                    float dx = ((float)localRng.NextDouble() - 0.5f) * 0.22f;
                    float dz = ((float)localRng.NextDouble() - 0.5f) * 0.22f;
                    Vector3 segMid = new Vector3(curX + dx * 0.5f, curY - segLen * 0.5f, curZ + dz * 0.5f);
                    Quaternion tilt = Quaternion.Euler(dz * 22f, 0f, -dx * 22f);

                    ProceduralOrganicMesh.CreatePart(
                        $"VineSeg_{s}",
                        OrganicMeshKind.Capsule,
                        vRoot,
                        segMid,
                        new Vector3(radius * 2f, segLen * 1.12f, radius * 2f),
                        (s % 2 == 0) ? vineDarkMat : vineSageMat,
                        tilt,
                        castShadows: false);

                    if (s % 2 == 1)
                    {
                        float tuft = Mathf.Lerp(0.32f, 0.16f, t);
                        ProceduralOrganicMesh.CreatePart(
                            $"LeafCluster_{s}",
                            OrganicMeshKind.Sphere,
                            vRoot,
                            segMid + new Vector3(dx * 0.4f, 0f, dz * 0.4f),
                            new Vector3(tuft, tuft * 0.85f, tuft),
                            vineSageMat,
                            castShadows: false);
                    }

                    curX += dx;
                    curY -= segLen;
                    curZ += dz;
                }

                _vineTendrils.Add(new VineTendril
                {
                    Root = vRoot,
                    BaseRot = vRoot.localRotation,
                    Phase = (float)(localRng.NextDouble() * Mathf.PI * 2.0),
                    SwayDeg = 2.2f + (float)localRng.NextDouble() * 2.5f
                });
                VineStrandsCount++;
            }

            // 20 hanging vine tendrils draped along 2F Grand Court balcony railings
            float railSpan = mall.WellHalf - 0.35f;
            float railEdgeY = mall.Floor2Y + 0.15f;
            for (int side = 0; side < 4; side++)
            {
                for (int v = 0; v < 5; v++)
                {
                    float u = Mathf.Lerp(-railSpan + 3.5f, railSpan - 3.5f, v / 4f);
                    // Skip center staircase entry cutouts cleanly
                    if (Mathf.Abs(u) < 4.5f && (side == 0 || side == 2)) continue;
                    Vector3 anchor;
                    if (side == 0) anchor = new Vector3(u, railEdgeY, railSpan);
                    else if (side == 1) anchor = new Vector3(railSpan, railEdgeY, u);
                    else if (side == 2) anchor = new Vector3(u, railEdgeY, -railSpan);
                    else anchor = new Vector3(-railSpan, railEdgeY, u);

                    float len = 2.6f + (float)rng.NextDouble() * 3.4f;
                    SpawnSmoothVineTendril($"RailingVine_{side}_{v}", anchor, len, 4, rng);
                }
            }

            // 12 longer hanging vine tendrils draped from vaulted skylight arches
            float archY = (mall.ScaleConfig != null ? mall.ScaleConfig.roofHeight : 28.0f) - 4.7f;
            for (int a = 0; a < 12; a++)
            {
                Vector3 anchor;
                if (mall.SkylightArchCenters != null && a < mall.SkylightArchCenters.Count)
                {
                    Vector3 c = mall.SkylightArchCenters[a];
                    float jitterX = ((float)rng.NextDouble() - 0.5f) * 6.0f;
                    float jitterZ = ((float)rng.NextDouble() - 0.5f) * 4.0f;
                    anchor = new Vector3(c.x + jitterX, c.y - 0.4f, c.z + jitterZ);
                }
                else
                {
                    float ang = (a / 12f) * Mathf.PI * 2f;
                    anchor = new Vector3(Mathf.Cos(ang) * 14f, archY, Mathf.Sin(ang) * 14f);
                }
                float len = 4.2f + (float)rng.NextDouble() * 3.8f;
                SpawnSmoothVineTendril($"SkylightArchVine_{a}", anchor, len, 5, rng);
            }

            ActiveAtmosParticles = _waterDrips.Count;
        }

        // =========================================================================
        // STAGE 4: BACKROOMS WING — BALLAST FLUORESCENTS + HVAC PIPES + BOLLARDS + SPARK BOXES
        // =========================================================================
        private void BuildStage4BackroomsAtmosphere(MallGenerator mall, System.Random rng)
        {
            var stage4Root = new GameObject("Stage4_BackroomsAtmosphereFX").transform;
            stage4Root.SetParent(_atmosRoot.transform, false);

            Material housingMat = CreateEmissiveMat(new Color(0.28f, 0.30f, 0.28f), 0f, smoothness: 0.45f, metallic: 0.65f);
            Material hvacRedMat = CreateEmissiveMat(new Color(0.76f, 0.19f, 0.16f), 0.04f, smoothness: 0.52f, metallic: 0.62f);
            Material hvacYellowMat = CreateEmissiveMat(new Color(0.88f, 0.68f, 0.14f), 0.05f, smoothness: 0.52f, metallic: 0.58f);
            Material flangeMat = CreateEmissiveMat(new Color(0.24f, 0.25f, 0.26f), 0f, smoothness: 0.58f, metallic: 0.78f);
            Material hazardYellowMat = CreateEmissiveMat(new Color(0.96f, 0.74f, 0.10f), 0.12f, smoothness: 0.48f);
            Material hazardBlackMat = CreateEmissiveMat(new Color(0.10f, 0.11f, 0.13f), 0f, smoothness: 0.42f);
            Material junctionSteelMat = CreateEmissiveMat(new Color(0.36f, 0.39f, 0.40f), 0f, smoothness: 0.55f, metallic: 0.72f);
            Material amberLedMat = CreateEmissiveMat(new Color(1.00f, 0.62f, 0.10f), 1.65f, smoothness: 0.70f);
            Material sparkMat = CreateEmissiveMat(new Color(1.00f, 0.80f, 0.24f), 2.40f, smoothness: 0.90f);

            // 1. Subtle Ballast-Flicker Overhead Fluorescent Fixtures (4 channels, <= 12% amplitude modulation!)
            Color[] tubeCols =
            {
                new Color(1.00f, 0.95f, 0.68f),
                new Color(0.98f, 0.92f, 0.62f),
                new Color(1.00f, 0.96f, 0.72f),
                new Color(0.96f, 0.90f, 0.58f)
            };
            for (int ch = 0; ch < tubeCols.Length; ch++)
            {
                _ballastBaseColors.Add(tubeCols[ch]);
                _ballastFluoroMats.Add(CreateEmissiveMat(tubeCols[ch], 1.40f, smoothness: 0.65f));
            }

            float fixtureY = mall.Floor2Y - 0.56f;
            int fixIdx = 0;

            void SpawnFluorescentTrough(string fName, Vector3 pos, bool alongZ)
            {
                int ch = fixIdx++ % _ballastFluoroMats.Count;
                Vector3 housingScale = alongZ ? new Vector3(1.15f, 0.22f, 4.6f) : new Vector3(4.6f, 0.22f, 1.15f);
                Vector3 tubeScale = alongZ ? new Vector3(0.86f, 0.10f, 4.2f) : new Vector3(4.2f, 0.10f, 0.86f);
                ProceduralBevelMesh.CreateBevelBox(fName + "_Housing", stage4Root, pos, housingScale, housingMat, BevelStyle.Tight, castShadows: false);
                ProceduralBevelMesh.CreateBevelBox(fName + "_Tube", stage4Root, pos - Vector3.up * 0.10f, tubeScale, _ballastFluoroMats[ch], BevelStyle.Tight, castShadows: false);
                FluorescentFixtureCount++;
            }

            // Perimeter Grand Court service fluorescent troughs
            float fRing = mall.WellHalf - 5.5f;
            for (int i = -1; i <= 1; i++)
            {
                float off = i * 14.0f;
                SpawnFluorescentTrough($"BallastFluoroN_{i}", new Vector3(off, fixtureY, fRing), alongZ: false);
                SpawnFluorescentTrough($"BallastFluoroS_{i}", new Vector3(off, fixtureY, -fRing), alongZ: false);
                SpawnFluorescentTrough($"BallastFluoroE_{i}", new Vector3(fRing, fixtureY, off), alongZ: true);
                SpawnFluorescentTrough($"BallastFluoroW_{i}", new Vector3(-fRing, fixtureY, off), alongZ: true);
            }
            // Corridor overhead fluorescent troughs
            float[] corStops = { mall.MezOuter + 24f, mall.MezOuter + 66f };
            for (int k = 0; k < corStops.Length; k++)
            {
                float d = corStops[k];
                if (mall.IsPointInsideMallInterior(0f, d, -2f)) SpawnFluorescentTrough($"BallastCorN_{k}", new Vector3(0f, fixtureY, d), alongZ: true);
                if (mall.IsPointInsideMallInterior(0f, -d, -2f)) SpawnFluorescentTrough($"BallastCorS_{k}", new Vector3(0f, fixtureY, -d), alongZ: true);
                if (mall.IsPointInsideMallInterior(d, 0f, -2f)) SpawnFluorescentTrough($"BallastCorE_{k}", new Vector3(d, fixtureY, 0f), alongZ: false);
                if (mall.IsPointInsideMallInterior(-d, 0f, -2f)) SpawnFluorescentTrough($"BallastCorW_{k}", new Vector3(-d, fixtureY, 0f), alongZ: false);
            }

            // 2. Exposed Red & Industrial-Yellow Overhead HVAC Ductwork Pipes (strictly overhead, never blocking sightlines!)
            void SpawnOverheadHvacPipe(string pName, Vector3 center, float length, bool alongZ, bool isRed, float diameter)
            {
                Quaternion rot = alongZ ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, 0f, 90f);
                Material pipeMat = isRed ? hvacRedMat : hvacYellowMat;
                ProceduralOrganicMesh.CreatePart(
                    pName,
                    OrganicMeshKind.Cylinder,
                    stage4Root,
                    center,
                    new Vector3(diameter, length, diameter),
                    pipeMat,
                    rot,
                    castShadows: false);

                // Flanged steel collar couplings along pipe run
                int rings = Mathf.Max(2, Mathf.FloorToInt(length / 10f));
                for (int r = 0; r < rings; r++)
                {
                    float frac = (r + 0.5f) / rings - 0.5f;
                    Vector3 offset = alongZ ? new Vector3(0f, 0f, frac * length) : new Vector3(frac * length, 0f, 0f);
                    ProceduralOrganicMesh.CreatePart(
                        $"{pName}_Flange_{r}",
                        OrganicMeshKind.Cylinder,
                        stage4Root,
                        center + offset,
                        new Vector3(diameter * 1.24f, 0.24f, diameter * 1.24f),
                        flangeMat,
                        rot,
                        castShadows: false);
                }
                HvacPipeCount++;
            }

            float pipeYRed = mall.Floor2Y - 1.15f;
            float pipeYYel = mall.Floor2Y - 1.68f;
            float grandRun = mall.WellHalf * 2f - 4.0f;
            float pipeEdge = mall.WellHalf - 1.4f;

            // Twin red + yellow exposed HVAC pipes ringing the Grand Court soffit perimeter
            SpawnOverheadHvacPipe("HvacPipeGrandRed_N", new Vector3(0f, pipeYRed, pipeEdge), grandRun, alongZ: false, isRed: true, diameter: 0.62f);
            SpawnOverheadHvacPipe("HvacPipeGrandYel_N", new Vector3(0f, pipeYYel, pipeEdge + 0.75f), grandRun, alongZ: false, isRed: false, diameter: 0.48f);
            SpawnOverheadHvacPipe("HvacPipeGrandRed_S", new Vector3(0f, pipeYRed, -pipeEdge), grandRun, alongZ: false, isRed: true, diameter: 0.62f);
            SpawnOverheadHvacPipe("HvacPipeGrandYel_S", new Vector3(0f, pipeYYel, -pipeEdge - 0.75f), grandRun, alongZ: false, isRed: false, diameter: 0.48f);
            SpawnOverheadHvacPipe("HvacPipeGrandRed_E", new Vector3(pipeEdge, pipeYRed, 0f), grandRun, alongZ: true, isRed: true, diameter: 0.62f);
            SpawnOverheadHvacPipe("HvacPipeGrandYel_E", new Vector3(pipeEdge + 0.75f, pipeYYel, 0f), grandRun, alongZ: true, isRed: false, diameter: 0.48f);
            SpawnOverheadHvacPipe("HvacPipeGrandRed_W", new Vector3(-pipeEdge, pipeYRed, 0f), grandRun, alongZ: true, isRed: true, diameter: 0.62f);
            SpawnOverheadHvacPipe("HvacPipeGrandYel_W", new Vector3(-pipeEdge - 0.75f, pipeYYel, 0f), grandRun, alongZ: true, isRed: false, diameter: 0.48f);

            // Exposed red & yellow HVAC ductwork extending along all 4 concourses
            float corPipeOff = mall.WingHalfW - 2.6f;
            float[] corPipeDists = { mall.MezOuter + 32f, mall.MezOuter + 78f };
            for (int k = 0; k < corPipeDists.Length; k++)
            {
                float d = corPipeDists[k];
                if (mall.IsPointInsideMallInterior(0f, d, -2f))
                {
                    SpawnOverheadHvacPipe($"HvacCorN_Red_{k}", new Vector3(corPipeOff, pipeYRed, d), 28f, alongZ: true, isRed: true, diameter: 0.56f);
                    SpawnOverheadHvacPipe($"HvacCorN_Yel_{k}", new Vector3(-corPipeOff, pipeYYel, d), 28f, alongZ: true, isRed: false, diameter: 0.46f);
                }
                if (mall.IsPointInsideMallInterior(0f, -d, -2f))
                {
                    SpawnOverheadHvacPipe($"HvacCorS_Red_{k}", new Vector3(corPipeOff, pipeYRed, -d), 28f, alongZ: true, isRed: true, diameter: 0.56f);
                    SpawnOverheadHvacPipe($"HvacCorS_Yel_{k}", new Vector3(-corPipeOff, pipeYYel, -d), 28f, alongZ: true, isRed: false, diameter: 0.46f);
                }
                if (mall.IsPointInsideMallInterior(d, 0f, -2f))
                {
                    SpawnOverheadHvacPipe($"HvacCorE_Red_{k}", new Vector3(d, pipeYRed, corPipeOff), 28f, alongZ: false, isRed: true, diameter: 0.56f);
                    SpawnOverheadHvacPipe($"HvacCorE_Yel_{k}", new Vector3(d, pipeYYel, -corPipeOff), 28f, alongZ: false, isRed: false, diameter: 0.46f);
                }
                if (mall.IsPointInsideMallInterior(-d, 0f, -2f))
                {
                    SpawnOverheadHvacPipe($"HvacCorW_Red_{k}", new Vector3(-d, pipeYRed, corPipeOff), 28f, alongZ: false, isRed: true, diameter: 0.56f);
                    SpawnOverheadHvacPipe($"HvacCorW_Yel_{k}", new Vector3(-d, pipeYYel, -corPipeOff), 28f, alongZ: false, isRed: false, diameter: 0.46f);
                }
            }

            // 3. Black-and-Yellow Striped Caution Bollards near service corners (tight to columns, non-blocking!)
            float colOff = mall.WellHalf + 1.4f;
            for (int c = 0; c < 4; c++)
            {
                float sx = (c % 2 == 0 ? -1f : 1f);
                float sz = (c < 2 ? -1f : 1f);
                Vector3 colPos = new Vector3(sx * colOff, 0f, sz * colOff);
                Vector3[] offsets =
                {
                    new Vector3(-sx * 1.95f, 0f, -sz * 0.85f),
                    new Vector3(-sx * 0.85f, 0f, -sz * 1.95f)
                };
                for (int b = 0; b < offsets.Length; b++)
                {
                    Vector3 bp = colPos + offsets[b];
                    var bRoot = new GameObject($"CautionBollard_{c}_{b}").transform;
                    bRoot.SetParent(stage4Root, false);
                    bRoot.position = bp;

                    ProceduralOrganicMesh.CreatePart("BollardBase", OrganicMeshKind.Cylinder, bRoot, new Vector3(0f, 0.06f, 0f), new Vector3(0.46f, 0.12f, 0.46f), hazardBlackMat, castShadows: false);
                    ProceduralOrganicMesh.CreatePart("BollardPost", OrganicMeshKind.Cylinder, bRoot, new Vector3(0f, 0.56f, 0f), new Vector3(0.30f, 0.96f, 0.30f), hazardYellowMat, castShadows: true);
                    ProceduralOrganicMesh.CreatePart("BollardStripeA", OrganicMeshKind.Cylinder, bRoot, new Vector3(0f, 0.42f, 0f), new Vector3(0.315f, 0.16f, 0.315f), hazardBlackMat, castShadows: false);
                    ProceduralOrganicMesh.CreatePart("BollardStripeB", OrganicMeshKind.Cylinder, bRoot, new Vector3(0f, 0.76f, 0f), new Vector3(0.315f, 0.16f, 0.315f), hazardBlackMat, castShadows: false);
                    ProceduralOrganicMesh.CreatePart("BollardCap", OrganicMeshKind.Sphere, bRoot, new Vector3(0f, 1.04f, 0f), new Vector3(0.30f, 0.22f, 0.30f), hazardYellowMat, castShadows: false);
                    CautionBollardCount++;
                }

                // 4. Humming Electrical Junction Box mounted on each Grand Court service column!
                Vector3 jPos = colPos + new Vector3(-sx * 1.32f, 2.35f, 0f);
                Quaternion jRot = Quaternion.LookRotation(new Vector3(-sx, 0f, 0f), Vector3.up);
                var jRoot = new GameObject($"ElectricalJunctionBox_{c}").transform;
                jRoot.SetParent(stage4Root, false);
                jRoot.position = jPos;
                jRoot.rotation = jRot;

                ProceduralBevelMesh.CreateBevelBox("JunctionCabinet", jRoot, Vector3.zero, new Vector3(0.84f, 1.12f, 0.36f), junctionSteelMat, BevelStyle.Tight, castShadows: false);
                ProceduralBevelMesh.CreateBevelBox("JunctionHazardBadge", jRoot, new Vector3(0f, 0.06f, 0.19f), new Vector3(0.42f, 0.36f, 0.04f), hazardYellowMat, BevelStyle.Tight, castShadows: false);
                ProceduralOrganicMesh.CreatePart("JunctionConduitUp", OrganicMeshKind.Cylinder, jRoot, new Vector3(-0.22f, 2.4f, 0f), new Vector3(0.10f, 3.8f, 0.10f), flangeMat, castShadows: false);
                ProceduralOrganicMesh.CreatePart("JunctionConduitSide", OrganicMeshKind.Cylinder, jRoot, new Vector3(0.22f, 2.4f, 0f), new Vector3(0.08f, 3.8f, 0.08f), flangeMat, castShadows: false);
                ProceduralOrganicMesh.CreatePart("JunctionLed", OrganicMeshKind.Sphere, jRoot, new Vector3(0.26f, 0.38f, 0.20f), Vector3.one * 0.11f, amberLedMat, castShadows: false);

                _sparkBoxOrigins.Add(jPos + new Vector3(-sx * 0.25f, -0.35f, 0f));
                SparkBoxCount++;
            }

            // Lightweight spark puff pool (12 tiny warm-amber spheres)
            const int sparkPoolSize = 12;
            for (int s = 0; s < sparkPoolSize; s++)
            {
                var spGo = ProceduralOrganicMesh.CreatePart(
                    $"JunctionSpark_{s}",
                    OrganicMeshKind.Sphere,
                    stage4Root,
                    new Vector3(0f, -50f, 0f),
                    Vector3.one * 0.10f,
                    sparkMat,
                    castShadows: false);
                spGo.SetActive(false);

                _sparkPool.Add(new SparkParticle
                {
                    Transform = spGo.transform,
                    Active = false
                });
            }

            ActiveAtmosParticles = _sparkPool.Count;
        }

        private void Update()
        {
            if (_atmosRoot == null) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            float now = Time.time;

            switch (ActiveBiomeType)
            {
                case MallBiomeType.ClassicMall:
                    UpdateStage1(now);
                    break;
                case MallBiomeType.BlackFriday:
                    UpdateStage2(now, dt);
                    break;
                case MallBiomeType.FloodedMall:
                    UpdateStage3(now, dt);
                    break;
                case MallBiomeType.BackroomsWing:
                    UpdateStage4(now, dt);
                    break;
            }
        }

        private void UpdateStage1(float now)
        {
            for (int i = 0; i < _dustMotes.Count; i++)
            {
                var m = _dustMotes[i];
                if (m.Transform == null) continue;
                float t = now * m.Speed + m.Phase;
                m.Transform.position = new Vector3(
                    m.BasePos.x + Mathf.Sin(t) * m.RadiusXZ,
                    m.BasePos.y + Mathf.Sin(t * 0.73f + 0.8f) * m.DriftY,
                    m.BasePos.z + Mathf.Cos(t * 0.88f) * m.RadiusXZ);
                float twinkle = 0.78f + 0.32f * Mathf.Sin(now * 2.1f + m.Phase * 2.0f);
                m.Transform.localScale = Vector3.one * (m.BaseScale * twinkle);
            }

            for (int i = 0; i < _fountainRipples.Count; i++)
            {
                var r = _fountainRipples[i];
                if (r.Transform == null) continue;
                float phase = Mathf.Repeat(now * r.Speed + r.PhaseOffset, 1f);
                float dia = Mathf.Lerp(2.1f, 8.2f, phase);
                r.Transform.localScale = new Vector3(dia, 0.018f, dia);
                if (r.Material != null)
                {
                    float alpha = Mathf.Sin(phase * Mathf.PI) * r.BaseColor.a;
                    Color c = new Color(r.BaseColor.r, r.BaseColor.g, r.BaseColor.b, alpha);
                    r.Material.color = c;
                    if (r.Material.HasProperty("_BaseColor")) r.Material.SetColor("_BaseColor", c);
                }
            }
        }

        private void UpdateStage2(float now, float dt)
        {
            for (int i = 0; i < _snowFlakes.Count; i++)
            {
                var f = _snowFlakes[i];
                if (f.Transform == null) continue;
                f.Y -= f.FallSpeed * dt;
                if (f.Y < f.MinY) f.Y = f.MaxY;
                float swayX = Mathf.Sin(now * 1.15f + f.SwayPhase) * f.SwayAmp;
                float swayZ = Mathf.Cos(now * 0.92f + f.SwayPhase * 1.3f) * f.SwayAmp;
                f.Transform.position = new Vector3(f.OriginXZ.x + swayX, f.Y, f.OriginXZ.z + swayZ);
                _snowFlakes[i] = f;
            }

            int matCount = Mathf.Min(_holidayBulbMats.Count, _holidayBulbBaseCols.Count);
            for (int c = 0; c < matCount; c++)
            {
                var mat = _holidayBulbMats[c];
                if (mat == null) continue;
                // Gentle alternating festive twinkle across the 4 bulb color channels
                float tw = 0.65f + 0.35f * Mathf.Sin(now * 3.4f + c * 1.57f);
                Color col = _holidayBulbBaseCols[c] * (1.05f + tw * 0.95f);
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col);
            }
        }

        private void UpdateStage3(float now, float dt)
        {
            for (int i = 0; i < _waterDrips.Count; i++)
            {
                var d = _waterDrips[i];
                if (d.DropTransform == null) continue;

                if (d.WaitTimer > 0f)
                {
                    d.WaitTimer -= dt;
                    if (d.DropTransform.gameObject.activeSelf) d.DropTransform.gameObject.SetActive(false);
                }
                else
                {
                    if (!d.DropTransform.gameObject.activeSelf) d.DropTransform.gameObject.SetActive(true);
                    d.DropY -= d.FallSpeed * dt;
                    if (d.DropY <= d.PuddlePos.y)
                    {
                        // Splash impact! Trigger expanding white puddle ripple ring
                        d.DropY = d.CeilingY;
                        d.WaitTimer = 0.55f + (i % 5) * 0.24f;
                        d.DropTransform.gameObject.SetActive(false);
                        d.RippleActive = true;
                        d.RippleAge = 0f;
                        if (d.RippleTransform != null)
                        {
                            d.RippleTransform.gameObject.SetActive(true);
                            d.RippleTransform.position = d.PuddlePos;
                            d.RippleTransform.localScale = new Vector3(0.20f, 0.016f, 0.20f);
                        }
                    }
                    else
                    {
                        d.DropTransform.position = new Vector3(d.PuddlePos.x, d.DropY, d.PuddlePos.z);
                    }
                }

                if (d.RippleActive && d.RippleTransform != null)
                {
                    d.RippleAge += dt;
                    float frac = d.RippleAge / Mathf.Max(0.2f, d.RippleDuration);
                    if (frac >= 1f)
                    {
                        d.RippleActive = false;
                        d.RippleTransform.gameObject.SetActive(false);
                    }
                    else
                    {
                        float dia = Mathf.Lerp(0.22f, 2.35f, frac);
                        d.RippleTransform.localScale = new Vector3(dia, 0.016f, dia);
                        if (d.RippleMaterial != null)
                        {
                            float alpha = (1f - frac) * 0.72f;
                            Color c = new Color(0.90f, 0.98f, 1.00f, alpha);
                            d.RippleMaterial.color = c;
                            if (d.RippleMaterial.HasProperty("_BaseColor")) d.RippleMaterial.SetColor("_BaseColor", c);
                        }
                    }
                }

                _waterDrips[i] = d;
            }

            // Gentle breeze sway on hanging vine tendrils
            for (int v = 0; v < _vineTendrils.Count; v++)
            {
                var vt = _vineTendrils[v];
                if (vt.Root == null) continue;
                float sway = Mathf.Sin(now * 0.85f + vt.Phase) * vt.SwayDeg;
                vt.Root.localRotation = vt.BaseRot * Quaternion.Euler(sway * 0.5f, 0f, sway);
            }

            // Subtle slow overcast storm shimmer in skylight skybox (gentle <= 8% modulation, never harsh strobe!)
            var sky = RenderSettings.skybox;
            if (sky != null && sky.HasProperty("_CloudColor"))
            {
                float shimmer = 1.0f + 0.04f * Mathf.Sin(now * 0.42f) + 0.04f * Mathf.Sin(now * 1.13f);
                sky.SetColor("_CloudColor", _stage3BaseCloudCol * shimmer);
            }
        }

        private void UpdateStage4(float now, float dt)
        {
            // Subtle ballast-flicker fluorescent modulation strictly clamped to <= 12% amplitude (0.88..1.00)!
            int chCount = Mathf.Min(_ballastFluoroMats.Count, _ballastBaseColors.Count);
            for (int c = 0; c < chCount; c++)
            {
                var mat = _ballastFluoroMats[c];
                if (mat == null) continue;
                float waveA = Mathf.Sin(now * (5.2f + c * 1.3f) + c * 2.1f);
                float waveB = Mathf.Sin(now * (11.8f + c * 2.4f) + c * 0.9f);
                float dip01 = Mathf.Clamp01(0.5f + 0.30f * waveA + 0.20f * waveB);
                float mult = Mathf.Lerp(0.88f, 1.00f, dip01); // Max 12% brightness modulation!
                Color baseCol = _ballastBaseColors[c];
                if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", baseCol * (1.40f * mult));
            }

            // Periodic tiny warm-amber spark puffs from electrical junction boxes
            if (_sparkBoxOrigins.Count > 0 && _sparkPool.Count > 0)
            {
                _sparkBurstTimer -= dt;
                if (_sparkBurstTimer <= 0f)
                {
                    _sparkBurstTimer = 1.85f + ((_sparkBoxCursor % 3) * 0.65f);
                    Vector3 origin = _sparkBoxOrigins[_sparkBoxCursor % _sparkBoxOrigins.Count];
                    _sparkBoxCursor++;

                    for (int k = 0; k < 4; k++)
                    {
                        int idx = _sparkCursor++ % _sparkPool.Count;
                        var sp = _sparkPool[idx];
                        if (sp.Transform == null) continue;
                        float ang = (k / 4f) * Mathf.PI * 2f + now * 1.7f;
                        sp.Pos = origin;
                        sp.Vel = new Vector3(Mathf.Cos(ang) * 1.8f, 1.2f + (k % 2) * 0.9f, Mathf.Sin(ang) * 1.8f);
                        sp.Life = 0f;
                        sp.MaxLife = 0.42f + (k % 3) * 0.12f;
                        sp.Active = true;
                        sp.Transform.position = sp.Pos;
                        sp.Transform.localScale = Vector3.one * 0.11f;
                        sp.Transform.gameObject.SetActive(true);
                        _sparkPool[idx] = sp;
                    }
                }

                for (int s = 0; s < _sparkPool.Count; s++)
                {
                    var sp = _sparkPool[s];
                    if (!sp.Active || sp.Transform == null) continue;
                    sp.Life += dt;
                    if (sp.Life >= sp.MaxLife)
                    {
                        sp.Active = false;
                        sp.Transform.gameObject.SetActive(false);
                    }
                    else
                    {
                        sp.Vel.y -= 9.2f * dt;
                        sp.Pos += sp.Vel * dt;
                        float remain = 1f - (sp.Life / sp.MaxLife);
                        sp.Transform.position = sp.Pos;
                        sp.Transform.localScale = Vector3.one * (0.11f * remain);
                    }
                    _sparkPool[s] = sp;
                }
            }
        }
    }
}
