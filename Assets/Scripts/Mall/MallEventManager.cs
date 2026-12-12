using System;
using System.Collections.Generic;
using UnityEngine;
using LetThemEat.Core;
using LetThemEat.Data;
using LetThemEat.Horde;
using LetThemEat.Player;

namespace LetThemEat.Mall
{
    /// <summary>
    /// Spec 031: Dynamic 90s Mall PA Announcements & Timed Flash-Sale Events!
    /// - Cadence: 75-90s first trigger, then 105-130s thereafter (max 4 per stage).
    /// - Automatically suppressed during Stage Boss fights & 10:00 Overtime.
    /// - STRICT Non-Food-Court Invariant: crates ONLY spawn at Retail Shops / Anchor Stores / Kiosks,
    ///   NEVER inside any Food Court zone!
    /// - Rewards: Guaranteed High-Rarity Draft (Good/Nice/Oh wow.) + instant persisted +25..45 Mall Bucks jackpot.
    /// - Full Solo & 2P Co-op support ([F] P1 / [H] or Gamepad X P2 -> opens P1 host draft).
    /// </summary>
    public class MallEventManager : MonoBehaviour
    {
        public const float FlashSaleDurationSec = 55.0f;
        public const float FlashSaleInteractRange = 3.6f;
        public const float PaBannerDurationSec = 3.8f;
        public const int MaxFlashSalesPerStage = 4;
        public const float SpotlightPillarHeight = 18.0f;

        private struct JackpotBillParticle
        {
            public bool Active;
            public GameObject Go;
            public Vector3 Velocity;
            public Vector3 Spin;
            public float Life;
        }

        public bool HasActiveFlashSale { get; private set; }
        public string ActiveStoreName { get; private set; } = "";
        public Vector3 ActiveCratePosition { get; private set; }
        public float ActiveTimeRemaining { get; private set; }
        public int FlashSalesTriggeredThisStage { get; private set; }
        public int FlashSalesCompleted { get; private set; }
        public bool IsPlayerNearCrate { get; private set; }
        public bool IsP1NearCrate { get; private set; }
        public bool IsP2NearCrate { get; private set; }

        public bool ActiveFlashSaleInFoodCourt =>
            HasActiveFlashSale && _mall != null && _mall.IsPointInFoodCourt(ActiveCratePosition, 0.5f, 3.0f);

        // Hand-inked comic PA Banner state (non-blocking, auto-dismiss 3.8s, zero banned copy!)
        public bool PaBannerActive => PaBannerTimer > 0f;
        public string PaBannerHeader { get; private set; } = "";
        public string PaBannerBody { get; private set; } = "";
        public float PaBannerTimer { get; private set; }
        public bool PaBannerIsEnding { get; private set; }
        public bool PaBannerIsClaimed { get; private set; }

        public event Action<string, int> OnFlashSaleClaimed; // storeName, mallBucksJackpot

        private MallGenerator _mall;
        private PlayerController _player;
        private CoopPartnerController _coopPartner;
        private HordeManager _horde;
        private RunStats _stats;
        private MetaProgression _meta;

        private float _nextFlashSaleTimer = 82f;
        private string _lastStoreName = "";

        private GameObject _crateVisualRoot;
        private Transform _priceTagPivot;
        private Transform _beaconBeamTransform;
        private Transform _haloRingTransform;
        private static Texture2D _priceTag75Texture;

        private readonly List<JackpotBillParticle> _jackpotParticles = new List<JackpotBillParticle>(24);
        private Transform _vfxRoot;

        public void SetCoopPartner(CoopPartnerController partner)
        {
            _coopPartner = partner;
        }

        public void Initialize(
            MallGenerator mall,
            PlayerController player,
            HordeManager horde,
            RunStats stats,
            MetaProgression meta,
            bool resetCompletedCounter = false)
        {
            _mall = mall;
            _player = player;
            _horde = horde;
            _stats = stats;
            _meta = meta;

            ClearActiveCrateVisual();
            ClearJackpotParticles();

            HasActiveFlashSale = false;
            ActiveStoreName = "";
            ActiveCratePosition = Vector3.zero;
            ActiveTimeRemaining = 0f;
            FlashSalesTriggeredThisStage = 0;
            if (resetCompletedCounter) FlashSalesCompleted = 0;
            IsPlayerNearCrate = false;
            IsP1NearCrate = false;
            IsP2NearCrate = false;

            PaBannerHeader = "";
            PaBannerBody = "";
            PaBannerTimer = 0f;
            PaBannerIsEnding = false;
            PaBannerIsClaimed = false;
            _lastStoreName = "";

            // First Flash Sale triggers around 75-90s into the stage!
            _nextFlashSaleTimer = UnityEngine.Random.Range(75.0f, 90.0f);

            if (_vfxRoot == null)
            {
                _vfxRoot = new GameObject("MallEventVfxRoot").transform;
                _vfxRoot.SetParent(transform, false);
            }
        }

        public void Tick(float dt, ref bool interactConsumed)
        {
            if (PaBannerTimer > 0f)
            {
                PaBannerTimer = Mathf.Max(0f, PaBannerTimer - Time.unscaledDeltaTime);
            }

            UpdateJackpotParticles(dt);

            if (_mall == null || _player == null || _stats == null) return;

            bool suppressed = (_horde != null && (_horde.IsStageBossAlive || _horde.IsOvertime));

            if (HasActiveFlashSale)
            {
                ActiveTimeRemaining = Mathf.Max(0f, ActiveTimeRemaining - dt);
                AnimateActiveCrateVisual(dt);
                UpdateProximityAndInteract(ref interactConsumed);

                if (HasActiveFlashSale && ActiveTimeRemaining <= 0f)
                {
                    ExpireActiveFlashSale();
                }
                return;
            }

            IsPlayerNearCrate = false;
            IsP1NearCrate = false;
            IsP2NearCrate = false;

            // Pause cadence automatically while a Stage Boss is active or during 10:00 Overtime
            if (suppressed || FlashSalesTriggeredThisStage >= MaxFlashSalesPerStage)
            {
                return;
            }

            _nextFlashSaleTimer -= dt;
            if (_nextFlashSaleTimer <= 0f)
            {
                if (!TriggerFlashSale(forceDebug: false))
                {
                    // Retry shortly if no eligible store was ready
                    _nextFlashSaleTimer = 15f;
                }
            }
        }

        private void UpdateProximityAndInteract(ref bool interactConsumed)
        {
            IsP1NearCrate = false;
            IsP2NearCrate = false;

            float rSq = FlashSaleInteractRange * FlashSaleInteractRange;
            if (_player != null && !_player.IsDowned)
            {
                Vector3 p1 = _player.transform.position;
                if (Mathf.Abs(p1.y - ActiveCratePosition.y) < 2.4f)
                {
                    float dx = p1.x - ActiveCratePosition.x;
                    float dz = p1.z - ActiveCratePosition.z;
                    if (dx * dx + dz * dz <= rSq) IsP1NearCrate = true;
                }
            }

            if (_coopPartner != null && _coopPartner.IsActive && !_coopPartner.IsDowned)
            {
                Vector3 p2 = _coopPartner.transform.position;
                if (Mathf.Abs(p2.y - ActiveCratePosition.y) < 2.4f)
                {
                    float dx = p2.x - ActiveCratePosition.x;
                    float dz = p2.z - ActiveCratePosition.z;
                    if (dx * dx + dz * dz <= rSq) IsP2NearCrate = true;
                }
            }

            IsPlayerNearCrate = IsP1NearCrate || IsP2NearCrate;

            if (interactConsumed || !IsPlayerNearCrate) return;

            bool p1Press = IsP1NearCrate && ControlInput.InteractDown;
            bool p2Press = IsP2NearCrate && ControlInput.P2InteractDown;
            if (p1Press || p2Press)
            {
                interactConsumed = true;
                ClaimActiveFlashSale();
            }
        }

        /// <summary>
        /// Triggers a timed 55s Flash-Sale event at a non-Food-Court retail store, anchor store, or kiosk.
        /// </summary>
        public bool TriggerFlashSale(bool forceDebug = false)
        {
            if (_mall == null) return false;
            if (!forceDebug)
            {
                if (HasActiveFlashSale) return false;
                if (FlashSalesTriggeredThisStage >= MaxFlashSalesPerStage) return false;
                if (_horde != null && (_horde.IsStageBossAlive || _horde.IsOvertime)) return false;
            }
            else if (HasActiveFlashSale)
            {
                ClearActiveCrateVisual();
                HasActiveFlashSale = false;
            }

            if (!TryPickFlashSaleLocation(out string storeName, out Vector3 cratePos))
            {
                return false;
            }

            // Final defensive non-Food-Court guard (strict invariant: ZERO loot in Food Courts!)
            if (_mall.IsPointInFoodCourt(cratePos, 0.5f, 3.0f))
            {
                return false;
            }

            HasActiveFlashSale = true;
            ActiveStoreName = storeName;
            ActiveCratePosition = cratePos;
            ActiveTimeRemaining = FlashSaleDurationSec;
            FlashSalesTriggeredThisStage++;
            _lastStoreName = storeName;
            _nextFlashSaleTimer = UnityEngine.Random.Range(105.0f, 130.0f);

            BuildFlashSaleCrateVisual(cratePos);

            // Spawn Flash-Sale ambush pack: 6-9 mall-shopper zombies (+2 in 2P Co-op) + 1 random Mall Elite!
            bool coopActive = _coopPartner != null && _coopPartner.IsActive;
            _horde?.SpawnFlashSaleAmbush(cratePos, coopActive);

            // Crackling 90s Mall PA Intercom 3-note chime + non-blocking comic PA banner (3.8s)!
            AudioSynth.Instance?.PlayPaChime(descending: false);
            ShowPaBanner(
                header: "MALL PA \u00B7 FLASH SALE",
                body: $"FLASH SALE AT {storeName.ToUpperInvariant()}! {Mathf.RoundToInt(FlashSaleDurationSec)}S LEFT!",
                isEnding: false,
                isClaimed: false);

            return true;
        }

        public bool OpenActiveFlashSale()
        {
            if (!HasActiveFlashSale) return false;
            ClaimActiveFlashSale();
            return true;
        }

        private void ClaimActiveFlashSale()
        {
            if (!HasActiveFlashSale) return;

            string storeName = ActiveStoreName;
            Vector3 cratePos = ActiveCratePosition;

            HasActiveFlashSale = false;
            ActiveTimeRemaining = 0f;
            IsPlayerNearCrate = false;
            IsP1NearCrate = false;
            IsP2NearCrate = false;
            FlashSalesCompleted++;
            ClearActiveCrateVisual();

            // Instant Account Mall Bucks Jackpot (+25..45 persisted immediately to MetaProgression!)
            int jackpot = UnityEngine.Random.Range(25, 46);
            if (_meta != null)
            {
                _meta.GrantMallBucks(jackpot, persist: true);
            }

            SpawnJackpotBurst(cratePos);
            AudioSynth.Instance?.PlayCashRegister();
            AudioSynth.Instance?.PlayCrateOpen();

            ShowPaBanner(
                header: "MALL PA \u00B7 SOLD!",
                body: $"FLASH SALE CLAIMED AT {storeName.ToUpperInvariant()}! +${jackpot} MALL BUCKS!",
                isEnding: false,
                isClaimed: true);

            OnFlashSaleClaimed?.Invoke(storeName, jackpot);
        }

        private void ExpireActiveFlashSale()
        {
            string storeName = ActiveStoreName;
            HasActiveFlashSale = false;
            ActiveTimeRemaining = 0f;
            IsPlayerNearCrate = false;
            IsP1NearCrate = false;
            IsP2NearCrate = false;
            ClearActiveCrateVisual();

            AudioSynth.Instance?.PlayPaChime(descending: true);
            ShowPaBanner(
                header: "MALL PA \u00B7 SALE OVER",
                body: $"FLASH SALE ENDED AT {storeName.ToUpperInvariant()}!",
                isEnding: true,
                isClaimed: false);
        }

        private void ShowPaBanner(string header, string body, bool isEnding, bool isClaimed)
        {
            PaBannerHeader = header ?? "MALL PA";
            PaBannerBody = body ?? "";
            PaBannerTimer = PaBannerDurationSec;
            PaBannerIsEnding = isEnding;
            PaBannerIsClaimed = isClaimed;
        }

        private bool TryPickFlashSaleLocation(out string storeName, out Vector3 worldPos)
        {
            storeName = "MALL CONCOURSE";
            worldPos = Vector3.zero;
            if (_mall == null || _mall.Stores == null || _mall.Stores.Count == 0) return false;

            Vector3 pPos = _player != null ? _player.transform.position : Vector3.zero;
            var preferred = new List<(string name, Vector3 pos)>(24);
            var fallback = new List<(string name, Vector3 pos)>(24);

            for (int i = 0; i < _mall.Stores.Count; i++)
            {
                var st = _mall.Stores[i];
                // STRICT Non-Food-Court & Non-Restroom filter!
                if (st.Archetype == StoreArchetype.FoodCourt || st.Archetype == StoreArchetype.Restroom)
                    continue;
                // Skip gated armory/shuttered rooms whose door might still be locked
                if (st.IsGatedStore)
                    continue;
                if (string.IsNullOrEmpty(st.StoreName))
                    continue;

                // Spawn directly at the store entrance/front interior (never overlapping any Food Court!)
                Vector3 candidate = st.DoorwayPosition.sqrMagnitude > 0.01f ? st.DoorwayPosition : st.ChestPosition;
                Vector2 safeXZ = _mall.ResolveWallsXZ(candidate.x, candidate.z, 0.9f, candidate.y);
                float safeY = _mall.SampleFloorHeight(safeXZ.x, safeXZ.y, out _, candidate.y);
                Vector3 finalPos = new Vector3(safeXZ.x, safeY, safeXZ.y);

                // Strictly verify ZERO overlap with any Food Court (with generous 2.2u margin!)
                if (_mall.IsPointInFoodCourt(finalPos, 2.2f, 3.0f))
                    continue;

                float dx = finalPos.x - pPos.x;
                float dz = finalPos.z - pPos.z;
                float dSq = dx * dx + dz * dz;
                bool differentStore = !string.Equals(st.StoreName, _lastStoreName, StringComparison.OrdinalIgnoreCase);

                if (differentStore && dSq >= 22f * 22f && dSq <= 140f * 140f)
                {
                    preferred.Add((st.StoreName, finalPos));
                }
                else
                {
                    fallback.Add((st.StoreName, finalPos));
                }
            }

            if (preferred.Count > 0)
            {
                var pick = preferred[UnityEngine.Random.Range(0, preferred.Count)];
                storeName = pick.name;
                worldPos = pick.pos;
                return true;
            }
            if (fallback.Count > 0)
            {
                var pick = fallback[UnityEngine.Random.Range(0, fallback.Count)];
                storeName = pick.name;
                worldPos = pick.pos;
                return true;
            }
            return false;
        }

        private void ClearActiveCrateVisual()
        {
            if (_crateVisualRoot != null)
            {
                Destroy(_crateVisualRoot);
                _crateVisualRoot = null;
            }
            _priceTagPivot = null;
            _beaconBeamTransform = null;
            _haloRingTransform = null;
        }

        private void BuildFlashSaleCrateVisual(Vector3 pos)
        {
            ClearActiveCrateVisual();

            var toonShader = Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var unlitShader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? toonShader;

            Material MakeMat(Color c, float emissive = 0f, bool transparent = false)
            {
                var m = new Material(transparent ? unlitShader : toonShader);
                m.color = c;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                if (emissive > 0f)
                {
                    if (m.HasProperty("_EmissiveStrength")) m.SetFloat("_EmissiveStrength", emissive);
                    if (m.HasProperty("_EmissionColor"))
                    {
                        m.EnableKeyword("_EMISSION");
                        m.SetColor("_EmissionColor", c * emissive);
                    }
                }
                if (transparent)
                {
                    if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                    if (m.HasProperty("_SrcBlend")) m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    if (m.HasProperty("_DstBlend")) m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    if (m.HasProperty("_ZWrite")) m.SetInt("_ZWrite", 0);
                    m.renderQueue = 3000;
                }
                return m;
            }

            _crateVisualRoot = new GameObject("FlashSaleRegisterCrate");
            _crateVisualRoot.transform.SetParent(transform, false);
            _crateVisualRoot.transform.position = pos;

            Color goldRich = new Color(1.00f, 0.78f, 0.14f);
            Color goldBright = new Color(1.00f, 0.92f, 0.42f);
            Color magentaHot = new Color(0.96f, 0.14f, 0.54f);
            Color inkDark = new Color(0.11f, 0.10f, 0.16f);
            Color chromeMat = new Color(0.86f, 0.90f, 0.95f);

            // 1. Chunky glossy gold-and-magenta checkout register chest (ProceduralBevelMesh + ProceduralOrganicMesh!)
            ProceduralBevelMesh.CreateBevelBox("RegisterDrawerBase", _crateVisualRoot.transform,
                new Vector3(0f, 0.34f, 0f), new Vector3(1.56f, 0.64f, 1.32f), MakeMat(goldRich, 0.25f), BevelStyle.Chunky);
            ProceduralBevelMesh.CreateBevelBox("MagentaSaleBand", _crateVisualRoot.transform,
                new Vector3(0f, 0.36f, 0f), new Vector3(1.62f, 0.20f, 1.38f), MakeMat(magentaHot, 0.35f), BevelStyle.Tight);
            ProceduralBevelMesh.CreateBevelBox("DrawerFrontHandle", _crateVisualRoot.transform,
                new Vector3(0f, 0.22f, 0.69f), new Vector3(0.58f, 0.12f, 0.10f), MakeMat(chromeMat), BevelStyle.Tight);
            // Slanted retro cash-register keybed & top display hood
            ProceduralBevelMesh.CreateBevelBox("RegisterUpperBody", _crateVisualRoot.transform,
                new Vector3(0f, 0.84f, -0.10f), new Vector3(1.30f, 0.56f, 0.96f), MakeMat(goldRich, 0.28f), BevelStyle.Chunky);
            ProceduralBevelMesh.CreateBevelBox("RegisterKeyPad", _crateVisualRoot.transform,
                new Vector3(0f, 0.78f, 0.36f), new Vector3(0.98f, 0.14f, 0.46f), MakeMat(inkDark), BevelStyle.Tight, Quaternion.Euler(26f, 0f, 0f));
            ProceduralBevelMesh.CreateBevelBox("RegisterTopScreen", _crateVisualRoot.transform,
                new Vector3(0f, 1.24f, -0.26f), new Vector3(0.86f, 0.26f, 0.22f), MakeMat(goldBright, 0.95f), BevelStyle.Tight);

            // 2. Pulsing golden floor halo ring
            var halo = ProceduralOrganicMesh.CreatePart("GoldenFloorHalo", OrganicMeshKind.Cylinder, _crateVisualRoot.transform,
                new Vector3(0f, 0.04f, 0f), new Vector3(3.4f, 0.04f, 3.4f), MakeMat(new Color(1.00f, 0.82f, 0.16f, 0.45f), 1.0f, transparent: true), castShadows: false);
            _haloRingTransform = halo.transform;

            // 3. Tall 18u translucent golden spotlight beacon pillar (visible down long mall corridors!)
            var beam = ProceduralOrganicMesh.CreatePart("GoldenSpotlightPillar", OrganicMeshKind.Cylinder, _crateVisualRoot.transform,
                new Vector3(0f, SpotlightPillarHeight * 0.5f, 0f), new Vector3(1.15f, SpotlightPillarHeight, 1.15f),
                MakeMat(new Color(1.00f, 0.84f, 0.20f, 0.24f), 1.4f, transparent: true), castShadows: false);
            _beaconBeamTransform = beam.transform;

            // Inner gleaming core ray
            ProceduralOrganicMesh.CreatePart("GoldenSpotlightCore", OrganicMeshKind.Cylinder, _crateVisualRoot.transform,
                new Vector3(0f, SpotlightPillarHeight * 0.5f, 0f), new Vector3(0.42f, SpotlightPillarHeight, 0.42f),
                MakeMat(new Color(1.00f, 0.96f, 0.65f, 0.42f), 1.8f, transparent: true), castShadows: false);

            // 4. Floating rotating chunky "75% OFF" retail price tag!
            var tagRoot = new GameObject("Spinning75OffPriceTag").transform;
            tagRoot.SetParent(_crateVisualRoot.transform, false);
            tagRoot.localPosition = new Vector3(0f, 2.55f, 0f);
            _priceTagPivot = tagRoot;

            ProceduralBevelMesh.CreateBevelBox("TagFrame", tagRoot,
                Vector3.zero, new Vector3(1.66f, 0.94f, 0.18f), MakeMat(inkDark), BevelStyle.Chunky, castShadows: false);
            ProceduralBevelMesh.CreateBevelBox("TagBody", tagRoot,
                Vector3.zero, new Vector3(1.52f, 0.80f, 0.21f), MakeMat(magentaHot, 0.65f), BevelStyle.Tight, castShadows: false);
            ProceduralOrganicMesh.CreatePart("TagStringRing", OrganicMeshKind.Cylinder, tagRoot,
                new Vector3(-0.62f, 0.24f, 0f), new Vector3(0.18f, 0.26f, 0.18f), MakeMat(goldBright, 0.8f), Quaternion.Euler(90f, 0f, 0f), castShadows: false);

            // Paint crisp "75% OFF" texture onto front & back faces of the rotating tag!
            Texture2D tex = EnsurePriceTag75Texture();
            var labelMat = new Material(unlitShader);
            labelMat.mainTexture = tex;
            if (labelMat.HasProperty("_BaseMap")) labelMat.SetTexture("_BaseMap", tex);
            if (labelMat.HasProperty("_BaseColor")) labelMat.SetColor("_BaseColor", Color.white);

            for (int side = 0; side < 2; side++)
            {
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = side == 0 ? "TagLabelFront" : "TagLabelBack";
                Destroy(q.GetComponent<Collider>());
                q.transform.SetParent(tagRoot, false);
                q.transform.localPosition = new Vector3(0f, 0f, side == 0 ? -0.115f : 0.115f);
                q.transform.localRotation = side == 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                q.transform.localScale = new Vector3(1.42f, 0.72f, 1f);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = labelMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void AnimateActiveCrateVisual(float dt)
        {
            if (_crateVisualRoot == null) return;
            float t = Time.time;
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5.2f);
            if (_priceTagPivot != null)
            {
                _priceTagPivot.Rotate(0f, 95f * dt, 0f, Space.World);
                _priceTagPivot.localPosition = new Vector3(0f, 2.55f + Mathf.Sin(t * 3.4f) * 0.22f, 0f);
            }
            if (_beaconBeamTransform != null)
            {
                float w = 1.05f + pulse * 0.24f;
                _beaconBeamTransform.localScale = new Vector3(w, SpotlightPillarHeight, w);
            }
            if (_haloRingTransform != null)
            {
                float r = 3.15f + pulse * 0.55f;
                _haloRingTransform.localScale = new Vector3(r, 0.04f, r);
            }
        }

        private void SpawnJackpotBurst(Vector3 origin)
        {
            if (_vfxRoot == null)
            {
                _vfxRoot = new GameObject("MallEventVfxRoot").transform;
                _vfxRoot.SetParent(transform, false);
            }
            var shader = Shader.Find("LetThemEat/ToonMallURP") ?? Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material billMat = new Material(shader) { color = new Color(0.24f, 0.84f, 0.36f) };
            if (billMat.HasProperty("_BaseColor")) billMat.SetColor("_BaseColor", new Color(0.24f, 0.84f, 0.36f));
            Material coinMat = new Material(shader) { color = new Color(1.00f, 0.84f, 0.16f) };
            if (coinMat.HasProperty("_BaseColor")) coinMat.SetColor("_BaseColor", new Color(1.00f, 0.84f, 0.16f));

            for (int i = 0; i < 16; i++)
            {
                bool isBill = (i % 2 == 0);
                float ang = (i / 16f) * Mathf.PI * 2f + UnityEngine.Random.Range(-0.18f, 0.18f);
                float spd = UnityEngine.Random.Range(3.2f, 7.6f);
                GameObject go = isBill
                    ? ProceduralBevelMesh.CreateBevelBox("MallBuckBill", _vfxRoot, origin + Vector3.up * 0.9f, new Vector3(0.46f, 0.04f, 0.24f), billMat, BevelStyle.Tight, castShadows: false)
                    : ProceduralOrganicMesh.CreatePart("MallJackpotCoin", OrganicMeshKind.Cylinder, _vfxRoot, origin + Vector3.up * 0.9f, new Vector3(0.26f, 0.06f, 0.26f), coinMat, castShadows: false);

                _jackpotParticles.Add(new JackpotBillParticle
                {
                    Active = true,
                    Go = go,
                    Velocity = new Vector3(Mathf.Cos(ang) * spd, UnityEngine.Random.Range(5.4f, 9.2f), Mathf.Sin(ang) * spd),
                    Spin = new Vector3(UnityEngine.Random.Range(-420f, 420f), UnityEngine.Random.Range(-520f, 520f), UnityEngine.Random.Range(-360f, 360f)),
                    Life = UnityEngine.Random.Range(0.85f, 1.35f)
                });
            }
        }

        private void UpdateJackpotParticles(float dt)
        {
            for (int i = _jackpotParticles.Count - 1; i >= 0; i--)
            {
                var p = _jackpotParticles[i];
                p.Life -= dt;
                if (p.Life <= 0f || p.Go == null)
                {
                    if (p.Go != null) Destroy(p.Go);
                    _jackpotParticles.RemoveAt(i);
                    continue;
                }
                p.Velocity.y -= 16.5f * dt;
                p.Go.transform.position += p.Velocity * dt;
                p.Go.transform.Rotate(p.Spin * dt, Space.Self);
                if (p.Life < 0.35f)
                {
                    p.Go.transform.localScale *= Mathf.Clamp01(1f - dt * 2.4f);
                }
                _jackpotParticles[i] = p;
            }
        }

        private void ClearJackpotParticles()
        {
            for (int i = 0; i < _jackpotParticles.Count; i++)
            {
                if (_jackpotParticles[i].Go != null) Destroy(_jackpotParticles[i].Go);
            }
            _jackpotParticles.Clear();
        }

        /// <summary>
        /// Builds a procedural 128x64 comic retail "75% OFF" sign texture (zero external image files needed!).
        /// </summary>
        private static Texture2D EnsurePriceTag75Texture()
        {
            if (_priceTag75Texture != null) return _priceTag75Texture;
            const int w = 128;
            const int h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, mipChain: false);
            tex.filterMode = FilterMode.Point;

            Color bg = new Color(0.96f, 0.14f, 0.54f, 1f);
            Color border = new Color(1.00f, 0.84f, 0.16f, 1f);
            Color ink = new Color(0.08f, 0.07f, 0.11f, 1f);
            Color cream = new Color(1.00f, 0.98f, 0.88f, 1f);

            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool outer = x < 4 || x >= w - 4 || y < 4 || y >= h - 4;
                    bool inner = x < 7 || x >= w - 7 || y < 7 || y >= h - 7;
                    pixels[y * w + x] = outer ? ink : (inner ? border : bg);
                }
            }

            void DrawBlock(int x0, int y0, int bw, int bh, Color col)
            {
                for (int yy = y0; yy < y0 + bh; yy++)
                {
                    if (yy < 0 || yy >= h) continue;
                    for (int xx = x0; xx < x0 + bw; xx++)
                    {
                        if (xx < 0 || xx >= w) continue;
                        pixels[yy * w + xx] = col;
                    }
                }
            }

            // Crisp bold pixel-bitmap "75%" in top/center-left gold & "OFF" ribbon in bottom-right cream!
            // '7'
            DrawBlock(14, 44, 18, 5, border);
            DrawBlock(27, 22, 5, 24, border);
            // '5'
            DrawBlock(38, 44, 18, 5, border);
            DrawBlock(38, 33, 5, 13, border);
            DrawBlock(38, 33, 18, 5, border);
            DrawBlock(51, 22, 5, 13, border);
            DrawBlock(38, 22, 18, 5, border);
            // '%'
            DrawBlock(62, 42, 6, 6, cream);
            DrawBlock(74, 22, 6, 6, cream);
            for (int s = 0; s < 18; s++) DrawBlock(63 + s, 23 + s, 4, 4, cream);
            // "OFF" compact badge on right
            DrawBlock(86, 22, 30, 26, ink);
            DrawBlock(88, 24, 26, 22, border);
            // Simple bold "O F F" stripes inside the gold badge
            DrawBlock(91, 28, 6, 14, ink); DrawBlock(93, 30, 2, 10, border);
            DrawBlock(99, 28, 6, 14, ink); DrawBlock(101, 28, 4, 5, border); DrawBlock(101, 35, 4, 4, border);
            DrawBlock(107, 28, 6, 14, ink); DrawBlock(109, 28, 4, 5, border); DrawBlock(109, 35, 4, 4, border);

            // Bottom gold price-tag accent stripe
            DrawBlock(12, 11, 104, 5, cream);

            tex.SetPixels(pixels);
            tex.Apply();
            _priceTag75Texture = tex;
            return _priceTag75Texture;
        }

        public MallEventsDebugState BuildDebugState()
        {
            ActiveElitesDebugCounts elites = _horde != null
                ? _horde.GetActiveElitesCounts()
                : default;

            return new MallEventsDebugState
            {
                ActiveFlashSale = HasActiveFlashSale,
                FlashSaleStoreName = HasActiveFlashSale ? ActiveStoreName : "",
                FlashSaleTimeLeft = HasActiveFlashSale ? ActiveTimeRemaining : 0f,
                FlashSalesCompleted = FlashSalesCompleted,
                FlashSaleInFoodCourt = ActiveFlashSaleInFoodCourt,
                ActiveElites = elites,
                ActiveGreasePools = _horde != null ? _horde.ActiveGreasePoolsCount : 0,
                ActiveRollingCarts = _horde != null ? _horde.ActiveRollingCartsCount : 0
            };
        }
    }
}
