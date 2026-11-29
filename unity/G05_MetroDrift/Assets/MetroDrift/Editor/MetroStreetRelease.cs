using UnityEditor;
namespace MetroDrift.Editor
{
    public static class MetroStreetRelease
    {
        public static void Prepare(){MetroStreetPolishSetup.Apply();MetroReleaseSettings.Apply();AssetDatabase.SaveAssets();}
    }
}
