using UnityEditor;
using UnityEngine;

namespace MetroDrift.Editor
{
    [InitializeOnLoad]
    public static class MetroBatchAudioGuard
    {
        static MetroBatchAudioGuard()
        {
            if(!Application.isBatchMode)return;
            MetroAudioPolicy.EnforceBatchSilence();
            EditorApplication.update+=MetroAudioPolicy.EnforceBatchSilence;
            EditorApplication.playModeStateChanged+=OnPlayMode;
        }
        static void OnPlayMode(PlayModeStateChange state)=>MetroAudioPolicy.EnforceBatchSilence();
    }
}
