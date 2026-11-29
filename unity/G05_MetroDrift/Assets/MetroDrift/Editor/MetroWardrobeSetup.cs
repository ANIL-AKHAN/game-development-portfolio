using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static class MetroWardrobeSetup
    {
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();var product=game.GetComponent<MetroProductSession>();
            product.BuildWardrobeUI(game);EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
