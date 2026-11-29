using UnityEngine;

namespace MetroDrift
{
    // Process-local silence is deliberately separate from the player's saved music/SFX choices.
    public static class MetroAudioPolicy
    {
        public static bool BatchBeforeSceneLoadApplied { get; private set; }
        public static float ListenerGainForProcess(float currentGain,bool batch)=>batch?0:currentGain;
        public static bool ShouldPersistUserAudioPreferences(bool batch,bool requested,bool qa)=>!batch&&requested&&!qa;
        public static void EnforceBatchSilence()
        {
            if(Application.isBatchMode && AudioListener.volume!=0)AudioListener.volume=0;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void BeforeScene()
        {
            EnforceBatchSilence();BatchBeforeSceneLoadApplied=Application.isBatchMode;
        }
    }
}
