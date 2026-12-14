#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LowFiArena.Editor
{
    public static class CreateArenaScene
    {
        [MenuItem("LowFi Arena/Create & Open Duel Scene")]
        public static void BuildAndOpenScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject mapGo = new GameObject("DuelArenaMap");
            ArenaMapBuilder builder = mapGo.AddComponent<ArenaMapBuilder>();
            builder.BuildArena();

            GameObject netGo = new GameObject("Net1v1Manager");
            netGo.AddComponent<Net1v1Manager>();

            GameObject mgrGo = new GameObject("ArenaMatchManager");
            ArenaMatchManager mgr = mgrGo.AddComponent<ArenaMatchManager>();
            mgr.mapBuilder = builder;

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.07f, 0.11f);
            camGo.transform.position = new Vector3(0f, 12f, -28f);
            camGo.transform.LookAt(Vector3.zero);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<LowFiCameraEffect>();

            string scenesDir = Path.Combine(Application.dataPath, "Scenes");
            if (!Directory.Exists(scenesDir))
                Directory.CreateDirectory(scenesDir);

            string scenePath = "Assets/Scenes/DuelArena.unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            AssetDatabase.Refresh();
            Debug.Log("[LowFi Arena] Created and opened " + scenePath);
        }
    }
}
#endif
