#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using LetThemEat.Core;

namespace LetThemEat.Editor
{
    public static class SceneSetupUtility
    {
        [MenuItem("Let Them Eat/Create Playable MainMall Scene")]
        public static void CreateMainMallScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("LetThemEat_Bootstrap");
            root.AddComponent<GameBootstrap>();

            System.IO.Directory.CreateDirectory("Assets/Scenes");
            string path = "Assets/Scenes/MainMall.unity";
            EditorSceneManager.SaveScene(scene, path);
            AssetDatabase.Refresh();
            Debug.Log("[Let. Them. Eat.] Created playable scene at " + path + " — Press Play to start!");
        }
    }
}
#endif
