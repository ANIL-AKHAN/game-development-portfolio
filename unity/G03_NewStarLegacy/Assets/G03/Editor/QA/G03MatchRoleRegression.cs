using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G03.Editor
{
    [InitializeOnLoad]
    public static class G03MatchRoleRegression
    {
        private const string Key="G03.MatchRoles.QA";
        private static double started;
        private static int dependencyIndex,waitFrame;
        private static bool dependencyStarted;
        private static readonly List<Dependency> dependencies=new List<Dependency>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static string Output=>Path.Combine(Root,"Tools/MatchRolesQA");
        static G03MatchRoleRegression(){if(SessionState.GetBool(Key,false))Attach();}
        public static void Run()
        {
            Directory.CreateDirectory(Output);
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Role QA cannot replace an existing Play session");
            G03VisualFlowRegression.RequireJerseyShader();G03ModernChecks.Core();
            EditorSceneManager.OpenScene("Assets/G03/Scenes/G03ModernDemo.unity");
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;Attach();
        }
        public static void RunDependencies(){SessionState.SetBool("G03.MatchRoles.Dependencies",true);Run();}
        public static void RunExpansionOnly(){SessionState.SetBool("G03.MatchRoles.ExpansionOnly",true);RunDependencies();}
        public static void RunCameraOnly(){SessionState.SetBool("G03.MatchRoles.CameraOnly",true);RunDependencies();}
        private static void Attach(){started=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(EditorApplication.isCompiling||!EditorApplication.isPlaying)return;
            var app=UnityEngine.Object.FindAnyObjectByType<ModernApplication>();
            if(!app&&EditorApplication.timeSinceStartup-started<90)return;
            if(app&&SessionState.GetBool("G03.MatchRoles.Dependencies",false)){DependencyTick(app);return;}
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
            try
            {
                if(!app)throw new Exception("G03 modern runtime bootstrap was not ready");
                app.enabled=false;
                typeof(ModernApplication).GetField("<Store>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)
                    .SetValue(app,new ModernStore(Path.Combine(Root,"Library/G03QA/roles-"+Guid.NewGuid().ToString("N"))));
                var checks=G03MatchRoleChecks.Run(app);
                File.WriteAllText(Path.Combine(Output,"regression-results.json"),JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray()},true));
                Debug.Log("G03 match role regression PASS: "+checks.Count);EditorApplication.Exit(0);
            }
            catch(Exception error)
            {
                File.WriteAllText(Path.Combine(Output,"regression-results.json"),JsonUtility.ToJson(new Report{success=false,timestampUtc=DateTime.UtcNow.ToString("o"),error=error.ToString()},true));
                Debug.LogException(error);EditorApplication.Exit(1);
            }
        }
        private static void DependencyTick(ModernApplication app)
        {
            if(!dependencyStarted)
            {
                app.enabled=false;dependencyStarted=true;dependencyIndex=0;waitFrame=-1;dependencies.Clear();
                typeof(ModernApplication).GetField("<Store>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,new ModernStore(Path.Combine(Root,"Library/G03QA/roles-dependencies-"+Guid.NewGuid().ToString("N"))));
            }
            if(Time.frameCount<=waitFrame)return;
            string[] names=SessionState.GetBool("G03.MatchRoles.CameraOnly",false)?new[]{"RoleCamera"}:SessionState.GetBool("G03.MatchRoles.ExpansionOnly",false)?new[]{"RoleEndings","Expansion"}:new[]{"MaskPolicy","Polish","Depth","Expansion","Flow"};
            if(dependencyIndex>=names.Length)
            {
                bool success=dependencies.TrueForAll(d=>d.success);SessionState.SetBool(Key,false);SessionState.SetBool("G03.MatchRoles.Dependencies",false);SessionState.SetBool("G03.MatchRoles.ExpansionOnly",false);SessionState.SetBool("G03.MatchRoles.CameraOnly",false);EditorApplication.update-=Tick;
                File.WriteAllText(Path.Combine(Output,"dependency-results.json"),JsonUtility.ToJson(new DependencyReport{success=success,timestampUtc=DateTime.UtcNow.ToString("o"),suites=dependencies.ToArray()},true));
                Debug.Log("G03 match role dependency regression "+(success?"PASS":"FAIL"));EditorApplication.Exit(success?0:1);return;
            }
            string name=names[dependencyIndex];var row=new Dependency{name=name};
            try
            {
                app.SetFixture(new ModernMatch());
                switch(name)
                {
                    case "MaskPolicy":row.checks=G03MatchRoleChecks.RunMaskPolicy(app).ToArray();break;
                    case "RoleEndings":row.checks=G03MatchRoleChecks.RunEndings().ToArray();break;
                    case "RoleCamera":row.checks=G03MatchRoleCameraChecks.Run(app).ToArray();break;
                    case "Polish":G03PolishChecks.Run(app);break;
                    case "Depth":G03DepthChecks.Run(app);break;
                    case "Expansion":G03ExpansionChecks.Run(app);break;
                    case "Flow":G03VisualFlowChecks.Run(app);break;
                }
                row.success=true;Debug.Log("G03 role dependency PASS: "+name);
                string relative=name=="Polish"?"Tools/PolishQA/results.json":name=="Depth"?"Tools/DepthQA/results.json":name=="Expansion"?"Tools/ExpansionQA/results.json":name=="Flow"?"Tools/VisualFlowQA/flow-results.json":null;
                if(relative!=null&&File.Exists(Path.Combine(Root,relative))){Directory.CreateDirectory(Path.Combine(Output,"DependencyEvidence"));File.Copy(Path.Combine(Root,relative),Path.Combine(Output,"DependencyEvidence",name+".json"),true);}
            }
            catch(Exception error){row.error=error.ToString();Debug.LogError("G03 role dependency failed: "+name+" / "+error);}
            dependencies.Add(row);dependencyIndex++;
            app.SetFixture(new ModernMatch());waitFrame=Time.frameCount;
        }
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,error;public string[] checks;public string scope="Isolated Unity Play Mode: actual role rules, trajectories, save/reload, preparation controls and compact UI. Not physical phone, OS DPI or performance acceptance.";}
        [Serializable]private sealed class Dependency{public string name,error;public bool success;public string[] checks;}
        [Serializable]private sealed class DependencyReport{public bool success;public string timestampUtc;public Dependency[] suites;public string scope="Fresh targeted movement/save/UI dependencies after role feature. Each group waits for a real Unity frame before the next group, allowing deferred resources to be released. No physical device/FPS claim.";}
    }
}
