using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static class MetroStreetPolishSetup
    {
        public static void Apply()
        {
            MetroOutdoorSetup.Apply();
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();var product=game.GetComponent<MetroProductSession>();
            product.BuildMapUI(game);product.BuildWardrobeUI(game);product.BuildDailyUI(game);product.BuildHighlightUI(game);product.ApplyStreetLayout();
            EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
