using UnityEngine;

namespace TerraRush
{
    public static class TerraBootstrap
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoBoot()
        {
            if (Object.FindFirstObjectByType<ExpeditionRaceDirector>() != null) return;
            var host = new GameObject("TerraRush_ExpeditionCore");
            Object.DontDestroyOnLoad(host);
            host.AddComponent<ExpeditionRaceDirector>();
            host.AddComponent<TerraLinkUI>();
        }
    }
}
