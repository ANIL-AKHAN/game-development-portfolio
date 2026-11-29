using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G03.Editor
{
    public static class G03ProjectSetup
    {
        [MenuItem("G03/İlk sahneyi ve mobil ayarları hazırla")]
        public static void Prepare()
        {
            const string path = "Assets/G03/Scenes/G03.unity";
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(path)) EditorSceneManager.OpenScene(path);
            else
            {
                Directory.CreateDirectory("Assets/G03/Scenes");
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("G03 Entry — runtime bootstrap");
                EditorSceneManager.SaveScene(scene, path);
            }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            PlayerSettings.companyName = "Demo Oyun";
            PlayerSettings.productName = "New Star Legacy";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.defaultScreenWidth = 430;
            PlayerSettings.defaultScreenHeight = 860;
            PlayerSettings.runInBackground = false;
            // Both allows the project to import before the Input System backend restart.
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            if (assets.Length > 0)
            {
                var settings = new SerializedObject(assets[0]);
                var input = settings.FindProperty("activeInputHandler");
                if (input != null) { input.intValue = 2; settings.ApplyModifiedProperties(); }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("G03 hazır. Game görünümünü 430x860 yap; Play ile başlat. Mobil derleme modülleri ayrıca gerekir.");
        }
    }
}
