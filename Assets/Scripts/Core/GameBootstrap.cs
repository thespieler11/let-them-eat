using UnityEngine;
using LetThemEat.Combat;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Player;
using LetThemEat.UI;
using LetThemEat.Vehicles;

namespace LetThemEat.Core
{
    /// <summary>
    /// Zero-Setup Runtime Bootstrapper for Let. Them. Eat.
    /// Drop this component on a single empty GameObject in any scene (or use MainMall.unity)
    /// and press Play — it creates the lighting, camera, procedural mall, GPU-instanced horde,
    /// player controller, weapon system, loot crates, Mall Cop Segways, synth audio, and HUD automatically!
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        private void Start()
        {
            Application.targetFrameRate = 120;

            // Camera
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black; // Pure pitch-black exterior void (spec 020)
            cam.fieldOfView = 62f;
            cam.farClipPlane = 620f;

            // Bright Clean Realistic White Mall Overhead Ceiling Light w/ Real-Time Soft Shadows (Spec 024)
            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                var lightGo = new GameObject("MallOverheadCeilingLight");
                sun = lightGo.AddComponent<Light>();
            }
            sun.type = LightType.Directional;
            sun.color = new Color(0.97f, 0.985f, 1.00f);
            sun.intensity = 1.24f;
            sun.transform.rotation = Quaternion.Euler(54f, 34f, 0f);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.78f;
            sun.shadowBias = 0.035f;
            sun.shadowNormalBias = 0.34f;
            sun.shadowNearPlane = 0.2f;
            sun.shadowResolution = UnityEngine.Rendering.LightShadowResolution.VeryHigh;

            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;
            QualitySettings.shadowDistance = 128f;

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.44f, 0.47f, 0.52f); // Clean balanced indoor mall ambient
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = Color.black; // Pure pitch-black distance void fog (spec 020)
            RenderSettings.fogDensity = 0.0020f;

            // Core Systems
            gameObject.AddComponent<AudioSynth>();
            var mall = new GameObject("MallGenerator").AddComponent<MallGenerator>();
            var player = new GameObject("PlayerSurvivor").AddComponent<PlayerController>();
            var horde = new GameObject("HordeManager").AddComponent<HordeManager>();
            var weapons = new GameObject("WeaponSystem").AddComponent<WeaponSystem>();
            var loot = new GameObject("LootManager").AddComponent<LootManager>();
            var segways = new GameObject("SegwayManager").AddComponent<SegwayManager>();
            var lobby = new GameObject("SecurityRoomLobby").AddComponent<SecurityRoomLobby>();
            var gm = gameObject.AddComponent<GameManager>();
            var hud = gameObject.AddComponent<GameHUD>();

            gm.WireSystems(cam, mall, player, horde, weapons, loot, segways, lobby);
            hud.Initialize(gm);
        }
    }
}
