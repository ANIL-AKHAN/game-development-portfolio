using UnityEditor;
using UnityEditor.SceneManagement;

namespace G02.Editor
{
    // Optional explicit launcher; does not auto-run on normal project startup.
    public static class PreviewLaunch
    {
        public static void Open()
        {
            EditorSceneManager.OpenScene("Assets/G02/Scenes/G02Solo.unity");
            var gameViewType=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if(gameViewType!=null){var game=EditorWindow.GetWindow(gameViewType);game.maximized=true;game.Focus();}
            EditorApplication.delayCall+=delegate{EditorApplication.isPlaying=true;};
        }
        [MenuItem("G02/Play Bot Demo")]
        public static void OpenBots()
        {
            if(EditorApplication.isPlaying)return;
            EditorSceneManager.OpenScene("Assets/G02/Scenes/G02Bots.unity");
            var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            if(type!=null){var game=EditorWindow.GetWindow(type);game.maximized=true;game.Focus();}
            EditorApplication.delayCall+=delegate{EditorApplication.isPlaying=true;};
        }
    }
}
