using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G02.Editor
{
    public static class BatchSetup
    {
        private const string BotScenePath = "Assets/G02/Scenes/G02Bots.unity";
        public static void CreateScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("G02 Solo", typeof(SoloGameView));
            if (!AssetDatabase.IsValidFolder("Assets/G02/Scenes"))
                AssetDatabase.CreateFolder("Assets/G02", "Scenes");
            const string path = "Assets/G02/Scenes/G02Solo.unity";
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), path);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
            PlayerSettings.companyName = "G02 Demo";
            PlayerSettings.productName = "Çarkışifre Solo";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            AssetDatabase.SaveAssets();
            Debug.Log("G02_SETUP_OK " + path);
        }
        [MenuItem("G02/Create Bot Demo Scene")]
        public static void CreateBotScene()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("G02 Competition Centre", typeof(CompetitionCentre));
            if (!AssetDatabase.IsValidFolder("Assets/G02/Scenes")) AssetDatabase.CreateFolder("Assets/G02", "Scenes");
            const string path=BotScenePath;
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),path);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(path,true),new EditorBuildSettingsScene("Assets/G02/Scenes/G02Solo.unity",true)};
            PlayerSettings.productName="Çarkışifre Botlu Deneme";
            AssetDatabase.SaveAssets(); Debug.Log("G02_BOT_SCENE_OK "+path);
        }
        private static void PrepareBotBuild()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(BotScenePath) == null)
                CreateBotScene();
            PlayerSettings.productName = "Çarkışifre Botlu Deneme";
        }

        public static void BuildBotsWindows()
        {
            PrepareBotBuild();
            if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,BuildTarget.StandaloneWindows64))
                throw new System.InvalidOperationException("Windows build support bulunamadı.");
            PlayerSettings.defaultScreenWidth=480;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
            const string output="Builds/G02Bots-DX11/G02Bots.exe";
            System.IO.Directory.CreateDirectory("Builds/G02Bots-DX11");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{BotScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)
                throw new System.InvalidOperationException("Bot demo build failed: "+report.summary.result);
            Debug.Log("G02_BOTS_BUILD_OK "+output+" bytes="+report.summary.totalSize);
        }
        public static void BuildBotsAndroid()
        {
            PrepareBotBuild();
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android,"com.demooyun.carkisifre");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevel36;
            PlayerSettings.Android.forceInternetPermission=true;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.Portrait;
            EditorUserBuildSettings.buildAppBundle=false;
            const string output="Builds/Android/G02-Carkisifre-Deneme.apk";
            System.IO.Directory.CreateDirectory("Builds/Android");
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{BotScenePath},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.Development});
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new System.InvalidOperationException("Android build failed: "+report.summary.result);
            Debug.Log("G02_ANDROID_BUILD_OK "+output+" bytes="+report.summary.totalSize);
        }
    }
}
