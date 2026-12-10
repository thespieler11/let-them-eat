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
            cam.backgroundColor = new Color(0.55f, 0.80f, 0.96f); // Sunny retro mall skylight sky!
            cam.fieldOfView = 62f;
            cam.farClipPlane = 220f;

            // Sunny Mall Skylight Directional Light
            if (FindFirstObjectByType<Light>() == null)
            {
                var lightGo = new GameObject("MallSkylightSun");
                var sun = lightGo.AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = new Color(1.00f, 0.96f, 0.88f);
                sun.intensity = 1.25f;
                lightGo.transform.rotation = Quaternion.Euler(52f, 34f, 0f);
            }
            RenderSettings.ambientLight = new Color(0.52f, 0.56f, 0.64f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.68f, 0.84f, 0.95f);
            RenderSettings.fogDensity = 0.0055f;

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
