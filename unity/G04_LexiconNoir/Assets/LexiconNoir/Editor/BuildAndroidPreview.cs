using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LexiconNoir.Editor
{
    // Run in a dedicated batch Editor with -buildTarget Android. No device install or store upload.
    public static class BuildAndroidPreview
    {
        [Serializable] sealed class SettingsSnapshot
        {
            public string editor,activeTarget,applicationIdentifier;
            public int scriptingBackend,architectures,targetSdk,minSdk;
            public bool useCustomKeystore,buildAppBundle,exportProject;
        }
        [Serializable] sealed class Result
        {
            public bool success,settingsRestored;
            public string editor,output,result,error,packageIdentifier,signing;
            public int targetSdk,minSdk,errors,warnings;
            public long bytes;
            public double seconds;
        }
        static SettingsSnapshot Snapshot()=>new SettingsSnapshot
        {
            editor=Application.unityVersion,
            activeTarget=EditorUserBuildSettings.activeBuildTarget.ToString(),
            applicationIdentifier=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android),
            scriptingBackend=(int)PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android),
            architectures=(int)PlayerSettings.Android.targetArchitectures,
            targetSdk=(int)PlayerSettings.Android.targetSdkVersion,
            minSdk=(int)PlayerSettings.Android.minSdkVersion,
            useCustomKeystore=PlayerSettings.Android.useCustomKeystore,
            buildAppBundle=EditorUserBuildSettings.buildAppBundle,
            exportProject=EditorUserBuildSettings.exportAsGoogleAndroidProject
        };
        static void Restore(SettingsSnapshot s)
        {
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,s.applicationIdentifier);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,(ScriptingImplementation)s.scriptingBackend);
            PlayerSettings.Android.targetArchitectures=(AndroidArchitecture)s.architectures;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)s.targetSdk;
            PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)s.minSdk;
            PlayerSettings.Android.useCustomKeystore=s.useCustomKeystore;
            EditorUserBuildSettings.buildAppBundle=s.buildAppBundle;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=s.exportProject;
        }
        public static void Build()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string tools=Path.Combine(root,"Tools");Directory.CreateDirectory(tools);
            string output=Path.Combine(root,"Builds","Android","LexiconNoir-preview.apk");
            var before=Snapshot();
            // No keystore passwords or signing secrets are read or written to this snapshot.
            File.WriteAllText(Path.Combine(tools,"android-preview-settings-before.json"),JsonUtility.ToJson(before,true));
            var result=new Result {editor=Application.unityVersion,output=output,packageIdentifier="com.akhan.lexiconnoir.preview",signing="Unity default debug keystore; not a release upload",targetSdk=36,minSdk=before.minSdk};
            Exception failure=null;
            try
            {
                if(!File.Exists(ProjectSetup.ScenePath))throw new FileNotFoundException("Existing StudyRoom scene missing; scene is not rebuilt.",ProjectSetup.ScenePath);
                if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)throw new InvalidOperationException("Start the batch Editor with -buildTarget Android; run Windows QA/build afterward with -buildTarget Win64.");
                if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android))throw new InvalidOperationException("Android Build Support is unavailable.");
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,result.packageIdentifier);
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
                PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
                // Preserve the project's chosen minimum; do not silently widen/narrow supported devices.
                PlayerSettings.Android.useCustomKeystore=false;
                EditorUserBuildSettings.buildAppBundle=false;
                EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
                Directory.CreateDirectory(Path.GetDirectoryName(output));
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes=new[]{ProjectSetup.ScenePath},locationPathName=output,target=BuildTarget.Android,
                    options=BuildOptions.Development
                });
                var summary=report.summary;result.result=summary.result.ToString();result.success=summary.result==BuildResult.Succeeded;
                result.bytes=(long)summary.totalSize;result.seconds=summary.totalTime.TotalSeconds;
                result.errors=(int)summary.totalErrors;result.warnings=(int)summary.totalWarnings;
                if(!result.success)throw new InvalidOperationException("Android preview build failed: "+result.result);
            }
            catch(Exception e){failure=e;result.success=false;result.error=e.ToString();}
            finally
            {
                try
                {
                    Restore(before);AssetDatabase.SaveAssets();var after=Snapshot();
                    result.settingsRestored=JsonUtility.ToJson(before)==JsonUtility.ToJson(after);
                    File.WriteAllText(Path.Combine(tools,"android-preview-settings-after.json"),JsonUtility.ToJson(after,true));
                }
                catch(Exception e){result.settingsRestored=false;result.success=false;result.error+=("\nSettings restore failed: "+e);if(failure==null)failure=e;}
                File.WriteAllText(Path.Combine(tools,"android-preview-build.json"),JsonUtility.ToJson(result,true));
            }
            if(!result.settingsRestored)throw new InvalidOperationException("Android preview settings were not restored; inspect before/after snapshots.");
            if(failure!=null)throw new InvalidOperationException("Android preview was not completed; see Tools/android-preview-build.json",failure);
            Debug.Log("LEXICON_ANDROID_PREVIEW_PASS: "+output);
        }
    }
}
