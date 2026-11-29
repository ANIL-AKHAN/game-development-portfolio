using UnityEngine;

namespace DemoTools
{
    // Keep automatic batch runs silent without changing saved player sound preferences.
    public static class BatchAudioPolicy
    {
        public static float ForCurrentMode(float requestedVolume)
            => Application.isBatchMode ? 0f : requestedVolume;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            if (Application.isBatchMode) AudioListener.volume = 0f;
        }

#if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        static void OnEditorLoaded() => Apply();
#endif
    }
}
