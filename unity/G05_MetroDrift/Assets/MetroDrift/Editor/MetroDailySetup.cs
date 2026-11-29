using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static class MetroDailySetup
    {
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();var product=game.GetComponent<MetroProductSession>();product.BuildDailyUI(game);
            EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
