#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LowFiArena.Editor
{
    /// <summary>
    /// Editor utility to prepare standalone ship/build settings and ensure DuelArena is registered in Build Settings.
    /// </summary>
    public static class ArenaShipBuilder
    {
        private const string ScenePath = "Assets/Scenes/DuelArena.unity";

        [MenuItem("LowFi Arena/Prepare Ship Build Settings")]
        public static void PrepareShipBuild()
        {
            if (!Directory.Exists("Assets/Scenes"))
                Directory.CreateDirectory("Assets/Scenes");

            if (!File.Exists(ScenePath))
            {
                var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
                EditorSceneManager.SaveScene(scene, ScenePath);
            }

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            PlayerSettings.productName = "Low-Fi Arena 1v1";
            PlayerSettings.runInBackground = true;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;

            AssetDatabase.SaveAssets();
            EditorWindow.GetWindow(System.Type.GetType("UnityEditor.BuildPlayerWindow,UnityEditor"));
            Debug.Log("[LowFiArena] Ship build settings configured & DuelArena.unity added to Build Settings.");
        }
    }
}
#endif
