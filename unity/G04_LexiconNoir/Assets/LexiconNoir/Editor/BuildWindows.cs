using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LexiconNoir.Editor
{
    public static class BuildWindows
    {
        [Serializable] sealed class Result { public bool success; public string editor,output,result; public long bytes; public double seconds; public int errors,warnings; }
        [MenuItem("Lexicon Noir/Windows oynanabilir sürüm oluştur")]
        public static void Build()
        {
            if(!File.Exists(ProjectSetup.ScenePath))throw new InvalidOperationException("Kayıtlı StudyRoom sahnesi bulunamadı; otomatik yeniden oluşturulmadı.");
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            var buildDirectory=Environment.GetEnvironmentVariable("LEXICON_WINDOWS_BUILD_DIR");
            var output=Path.Combine(root,"Builds",string.IsNullOrEmpty(buildDirectory)?"Windows":buildDirectory,"LexiconNoir.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;
            PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=false;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes=new[]{ProjectSetup.ScenePath},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None });
            var summary=report.summary;
            var result=new Result {success=summary.result==BuildResult.Succeeded,editor=Application.unityVersion,output=output,result=summary.result.ToString(),bytes=(long)summary.totalSize,seconds=summary.totalTime.TotalSeconds,errors=(int)summary.totalErrors,warnings=(int)summary.totalWarnings};
            File.WriteAllText(Path.Combine(root,"Tools","windows-build.json"),JsonUtility.ToJson(result,true));
            if(!result.success)throw new InvalidOperationException("Windows build başarısız: "+summary.result);
            Debug.Log("LEXICON_WINDOWS_BUILD_PASS: "+output);
        }
    }
}
