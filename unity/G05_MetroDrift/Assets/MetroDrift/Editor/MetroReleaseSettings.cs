using UnityEditor;

namespace MetroDrift.Editor
{
    public static class MetroReleaseSettings
    {
        public static void Apply()
        {
            PlayerSettings.bundleVersion="1.5.0";
            PlayerSettings.Android.bundleVersionCode=7;
            PlayerSettings.Android.optimizedFramePacing=true;
            AssetDatabase.SaveAssets();
        }
    }
}
