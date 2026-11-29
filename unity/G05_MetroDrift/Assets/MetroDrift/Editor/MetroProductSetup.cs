using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroProductSetup
    {
        [MenuItem("Metro Drift/Product/Build product screens")]
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game=Object.FindAnyObjectByType<MetroGame>();
            var product=game.GetComponent<MetroProductSession>();if(!product)product=game.gameObject.AddComponent<MetroProductSession>();
            product.BuildUI(game);product.BuildProgressionUI(game);EditorUtility.SetDirty(product);EditorUtility.SetDirty(game);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        }
    }
}
