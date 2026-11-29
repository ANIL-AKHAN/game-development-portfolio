using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroWindowsBuild
    {
        [Serializable] class Result { public string unityVersion,version,utc,path,result,staging,backup,error;public bool promoted;public ulong bytes;public int errors,warnings;public double seconds; }
        [MenuItem("Metro Drift/Build/Windows executable")]
        public static void Build()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string builds=Path.GetFullPath(Path.Combine(root,"Builds"));
            string folder=Path.GetFullPath(Path.Combine(builds,"Windows-1.5.0"));
            string token=Guid.NewGuid().ToString("N");
            string staging=Path.GetFullPath(Path.Combine(builds,".windows-1.5.0-stage-"+token));
            string backup=Path.GetFullPath(Path.Combine(builds,".windows-1.5.0-backup-"+token));
            string reportPath=Path.Combine(root,"QA","e4-windows-1.5.0-build.json");
            var result=new Result{unityVersion=Application.unityVersion,utc=DateTime.UtcNow.ToString("O"),
                path=Path.Combine(folder,"MetroDrift.exe"),staging=staging,backup=backup,result=BuildResult.Failed.ToString()};
            ScriptingImplementation backend=default;
            bool strip=false,resizable=false,background=false,snapshotReady=false;
            string product=null;FullScreenMode display=default;int width=0,height=0;
            try
            {
                backend=PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone);
                strip=PlayerSettings.stripEngineCode;resizable=PlayerSettings.resizableWindow;background=PlayerSettings.runInBackground;
                product=PlayerSettings.productName;display=PlayerSettings.fullScreenMode;
                width=PlayerSettings.defaultScreenWidth;height=PlayerSettings.defaultScreenHeight;snapshotReady=true;
                MetroReleaseSettings.Apply();result.version=PlayerSettings.bundleVersion;
                RequireChild(builds,folder);RequireChild(builds,staging);RequireChild(builds,backup);
                if(Directory.Exists(staging)||Directory.Exists(backup))throw new IOException("Unique Windows staging/backup path already exists");
                Directory.CreateDirectory(staging);
                PlayerSettings.productName="Metro Drift";PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
                PlayerSettings.defaultScreenWidth=430;PlayerSettings.defaultScreenHeight=860;
                PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=false;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                PlayerSettings.stripEngineCode=false;
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                    scenes=new[]{MetroProjectSetup.ScenePath},locationPathName=Path.Combine(staging,"MetroDrift.exe"),
                    target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4|BuildOptions.DetailedBuildReport
                });
                var summary=report.summary;result.bytes=summary.totalSize;result.errors=summary.totalErrors;
                result.warnings=summary.totalWarnings;result.seconds=summary.totalTime.TotalSeconds;
                if(summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Metro Drift Windows build failed: "+summary.result);
                VerifyPlayer(staging);
                bool movedPrevious=false;
                try
                {
                    if(Directory.Exists(folder)){MoveWithin(builds,folder,backup);movedPrevious=true;}
                    MoveWithin(builds,staging,folder);
                }
                catch(Exception promotionError)
                {
                    if(movedPrevious)
                    {
                        try{MoveWithin(builds,backup,folder);}
                        catch(Exception rollbackError){throw new AggregateException("Windows promotion and rollback failed; previous build remains at backup path",promotionError,rollbackError);}
                    }
                    throw;
                }
                result.promoted=true;result.result=BuildResult.Succeeded.ToString();
                Debug.Log("METRO_WINDOWS_READY "+result.path);
            }
            catch(Exception error)
            {result.result=BuildResult.Failed.ToString();result.errors=Math.Max(result.errors,1);result.error=error.ToString();throw;}
            finally
            {
                try
                {
                    if(snapshotReady)
                    {
                    PlayerSettings.productName=product;PlayerSettings.fullScreenMode=display;
                    PlayerSettings.defaultScreenWidth=width;PlayerSettings.defaultScreenHeight=height;
                    PlayerSettings.resizableWindow=resizable;PlayerSettings.runInBackground=background;
                    PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone,backend);PlayerSettings.stripEngineCode=strip;
                    AssetDatabase.SaveAssets();
                    }
                }
                catch(Exception restoreError)
                {result.result=BuildResult.Failed.ToString();result.errors=Math.Max(result.errors,1);result.error+="\nSettings restoration: "+restoreError;throw;}
                finally
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                    File.WriteAllText(reportPath,JsonUtility.ToJson(result,true));
                }
            }
        }
        static void VerifyPlayer(string directory)
        {
            foreach(string name in new[]{"MetroDrift.exe","UnityPlayer.dll"})
                if(!File.Exists(Path.Combine(directory,name))||new FileInfo(Path.Combine(directory,name)).Length==0)
                    throw new InvalidOperationException("Incomplete staged Windows player: "+name);
            string data=Path.Combine(directory,"MetroDrift_Data");
            if(!Directory.Exists(data)||Directory.GetFileSystemEntries(data).Length==0)
                throw new InvalidOperationException("Incomplete staged Windows player data directory");
        }
        static void RequireChild(string builds,string path)
        {
            string parent=Path.GetFullPath(builds).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
            string resolved=Path.GetFullPath(path);
            if(!resolved.StartsWith(parent,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Windows build path is outside project Builds: "+resolved);
        }
        static void MoveWithin(string builds,string source,string destination)
        {
            RequireChild(builds,source);RequireChild(builds,destination);
            Directory.Move(source,destination);
        }
    }
}
