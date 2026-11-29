#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G02.Editor
{
    public static class G02SceneMenu
    {
        [MenuItem("G02/Create Solo Demo Scene")]
        private static void Create()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("G02 Solo", typeof(SoloGameView));
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = GameObject.Find("G02 Solo");
        }
    }
}
#endif
