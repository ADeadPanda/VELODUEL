using UnityEngine;

namespace LowFiArena
{
    /// <summary>
    /// Automatically bootstraps the Low-Fi 1v1 Arena when hitting Play in any scene,
    /// so the project is immediately playable without manual scene wiring.
    /// </summary>
    public static class ArenaBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnAfterSceneLoad()
        {
            Application.runInBackground = true;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            ArenaMatchManager existing = ArenaMatchManager.Instance != null
                ? ArenaMatchManager.Instance
                : Object.FindObjectOfType<ArenaMatchManager>();
            if (existing == null)
            {
                GameObject mgrGo = new GameObject("ArenaMatchManager");
                existing = mgrGo.AddComponent<ArenaMatchManager>();
            }

            existing.SetupWorld();
        }
    }
}
