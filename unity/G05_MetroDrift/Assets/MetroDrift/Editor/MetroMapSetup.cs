using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static class MetroMapSetup
    {
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();
            var product=game.GetComponent<MetroProductSession>();product.BuildMapUI(game);product.BuildGhostUI(game);
            EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
