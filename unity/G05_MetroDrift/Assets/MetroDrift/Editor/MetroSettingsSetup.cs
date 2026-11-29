using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroSettingsSetup
    {
        [MenuItem("Metro Drift/Product/Build display and accessibility settings")]
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();var product=game.GetComponent<MetroProductSession>();
            if(!product)throw new System.InvalidOperationException("Product session missing.");
            product.BuildSettingsUI(game);EditorUtility.SetDirty(product);EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
