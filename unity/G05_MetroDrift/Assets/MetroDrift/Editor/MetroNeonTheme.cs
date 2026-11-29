using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static class MetroNeonTheme
    {
        public const string Marker = "NEON — approved tunnel theme";

        [MenuItem("Metro Drift/Art/Apply neon tunnel")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);
            var game = Object.FindAnyObjectByType<MetroGame>();
            var view = game.presentation;
            view.neonTheme = true;
            if (!GameObject.Find(Marker)) new GameObject(Marker);
            MetroNeonStation.Apply(view);
            MetroNeonRider.Apply(view);
            MetroPulseBoard.Apply(view);
            MetroNeonPowerCards.Apply(game);
            view.followCamera.backgroundColor = new Color(.018f, .006f, .05f);
            view.followCamera.clearFlags = CameraClearFlags.SolidColor;
            var finish = view.followCamera.GetComponent<MetroImageFinish>();
            finish.bloom = .23f;
            finish.exposure = 1.06f;
            finish.vignette = .12f;
            view.followCamera.allowHDR = true;
            view.followCamera.allowMSAA = true;
            game.journeyText.fontSize = 13;
            game.journeyText.verticalOverflow = VerticalWrapMode.Overflow;
            game.journeyText.rectTransform.offsetMin = new Vector2(8, 12);
            game.journeyText.rectTransform.offsetMax = new Vector2(-8, -3);
            if (game.stationText)
            {
                game.stationText.fontSize = 9;
                game.stationText.color = new Color(.6f, .79f, .93f);
            }
            EditorUtility.SetDirty(game);
            EditorUtility.SetDirty(view);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
        }
    }
}
