using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G03.Editor
{
    public static class G03ModernBuild
    {
        [MenuItem("G03/Modern Retro/Windows demosunu derle")]
        public static void Build()
        {BuildAt(false);}
        public static void BuildVisualProof(){BuildAt(true);}
        private static void BuildAt(bool visualProof)
        {
            G03FootballerImporter.Prepare();
            G03ProAssets.Prepare();
            G03VisualFlowRegression.RequireJerseyShader();
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            Directory.CreateDirectory(Path.Combine(root,"Tools"));
            string scene="Assets/G03/Scenes/G03ModernDemo.unity";
            if(!File.Exists(Path.Combine(root,scene))) {var s=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorSceneManager.SaveScene(s,scene);}
            G03ModernChecks.Core();
            PlayerSettings.productName="New Star Legacy";
            PlayerSettings.defaultScreenWidth=540;PlayerSettings.defaultScreenHeight=1080;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.resizableWindow=true;
            PlayerSettings.windowsGamepadBackendHint=WindowsGamepadBackendHint.WindowsGamepadBackendHintXInput;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
            string relativeDirectory=visualProof?"Builds/BVisualProof":"Builds/ModernWindows";
            string directory=Path.Combine(root,relativeDirectory);Directory.CreateDirectory(directory);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scene},target=BuildTarget.StandaloneWindows64,locationPathName=Path.Combine(directory,"G03_NewStarLegacy.exe"),options=BuildOptions.None,extraScriptingDefines=visualProof?new[]{"G03_NATIVE_VISUAL_QA"}:new string[0]});
            var sreport=report.summary;
            File.WriteAllText(Path.Combine(root,visualProof?"Tools/b-native-proof-build-results.json":"Tools/modern-build-results.json"),"{\"result\":\""+sreport.result+"\",\"errors\":"+sreport.totalErrors+",\"warnings\":"+sreport.totalWarnings+",\"seconds\":"+sreport.totalTime.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)+"}");
            if(sreport.result!=BuildResult.Succeeded)throw new Exception("Modern build failed");
            string csc=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Microsoft.NET/Framework64/v4.0.30319/csc.exe");
            var process=System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo{
                FileName=csc,WorkingDirectory=root,Arguments="/nologo /target:winexe /r:System.Windows.Forms.dll /out:"+relativeDirectory.Replace('/','\\')+"\\NewStarLegacyLauncher.exe Tools\\G03WindowsLauncher.cs",UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true});
            string output=process.StandardOutput.ReadToEnd(),error=process.StandardError.ReadToEnd();
            process.WaitForExit();File.WriteAllText(Path.Combine(root,"Tools/modern-launcher-build.log"),output+error);
            if(process.ExitCode!=0)throw new Exception("Modern launcher compilation failed: "+output+error);
            string licenseDirectory=Path.Combine(directory,"Licenses");Directory.CreateDirectory(licenseDirectory);
            File.Copy(Path.Combine(root,"Assets/G03/Resources/G03ProArt/Fonts/OFL.txt"),Path.Combine(licenseDirectory,"Barlow-OFL.txt"),true);
            File.Copy(Path.Combine(root,"Assets/G03/ThirdPartyLicenses/Grab3D-CC0.txt"),Path.Combine(licenseDirectory,"Grab3D-CC0.txt"),true);
            Debug.Log("G03 modern build PASS: "+directory);
        }
    }
}
