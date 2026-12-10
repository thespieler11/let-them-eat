using UnityEngine;
using LetThemEat.Combat;
using LetThemEat.Horde;
using LetThemEat.Mall;
using LetThemEat.Player;
using LetThemEat.UI;

namespace LetThemEat.Core
{
    /// <summary>
    /// Zero-Setup Runtime Bootstrapper for Let. Them. Eat.
    /// Drop this component on a single empty GameObject in any scene (or use MainMall.unity)
    /// and press Play — it creates the lighting, camera, procedural mall, GPU-instanced horde,
    /// player controller, weapon system, loot crates, synth audio, and HUD automatically!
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
            cam.backgroundColor = new Color(0.16f, 0.20f, 0.30f); // Twilight dusk slate sky
            cam.fieldOfView = 62f;
            cam.farClipPlane = 220f;

            // Warm Late-Evening Mall Skylight Directional Light
            Light sun = FindFirstObjectByType<Light>();
            if (sun == null)
            {
                var lightGo = new GameObject("MallSkylightSun");
                sun = lightGo.AddComponent<Light>();
            }
            sun.type = LightType.Directional;
            sun.color = new Color(1.00f, 0.90f, 0.76f);
            sun.intensity = 1.08f;
            sun.transform.rotation = Quaternion.Euler(54f, 36f, 0f);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.30f, 0.35f, 0.46f); // Cool twilight bounce
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.18f, 0.22f, 0.32f); // Dusk haze
            RenderSettings.fogDensity = 0.0052f;

            // Core Systems
            gameObject.AddComponent<AudioSynth>();
            var mall = new GameObject("MallGenerator").AddComponent<MallGenerator>();
            var player = new GameObject("PlayerSurvivor").AddComponent<PlayerController>();
            var horde = new GameObject("HordeManager").AddComponent<HordeManager>();
            var weapons = new GameObject("WeaponSystem").AddComponent<WeaponSystem>();
            var loot = new GameObject("LootManager").AddComponent<LootManager>();
            var gm = gameObject.AddComponent<GameManager>();
            var hud = gameObject.AddComponent<GameHUD>();

            gm.WireSystems(cam, mall, player, horde, weapons, loot);
            hud.Initialize(gm);
        }
    }
}
