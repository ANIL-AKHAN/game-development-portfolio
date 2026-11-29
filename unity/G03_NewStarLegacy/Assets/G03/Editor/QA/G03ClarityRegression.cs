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
    // Opt-in, background-only Editor entry. No runtime probe or player save directory is used.
    [InitializeOnLoad]
    public static class G03ClarityRegression
    {
        private const string Key="G03.ClarityReplay.QA";
        private static double started;
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static string Output=>Path.Combine(Root,"Tools/ClarityReplayQA");
        static G03ClarityRegression(){if(SessionState.GetBool(Key,false))Attach();}

        public static void Run()
        {
            Directory.CreateDirectory(Output);
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Clarity QA must not replace an already running Play session");
            G03VisualFlowRegression.RequireJerseyShader();
            G03ModernChecks.Core();
            EditorSceneManager.OpenScene("Assets/G03/Scenes/G03ModernDemo.unity");
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;Attach();
        }
        public static void RunFocused()
        {SessionState.SetBool("G03.ClarityReplay.Focused",true);Run();}
        public static void RunReplayOnly()
        {SessionState.SetBool("G03.ClarityReplay.ReplayOnly",true);Run();}
        private static void Attach()
        {started=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(EditorApplication.isCompiling||!EditorApplication.isPlaying)return;
            var app=UnityEngine.Object.FindAnyObjectByType<ModernApplication>();
            if(!app&&EditorApplication.timeSinceStartup-started<90)return;
            SessionState.SetBool(Key,false);EditorApplication.update-=Tick;
            var rows=new List<Suite>();
            try
            {
                if(!app)throw new Exception("G03 Modern runtime bootstrap did not become ready");
                app.enabled=false;
                typeof(ModernApplication).GetField("<Store>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic)
                    .SetValue(app,new ModernStore(Path.Combine(Root,"Library/G03QA/clarity-"+Guid.NewGuid().ToString("N"))));
                bool focused=SessionState.GetBool("G03.ClarityReplay.Focused",false);SessionState.SetBool("G03.ClarityReplay.Focused",false);
                bool replayOnly=SessionState.GetBool("G03.ClarityReplay.ReplayOnly",false);SessionState.SetBool("G03.ClarityReplay.ReplayOnly",false);
                var selected=replayOnly?new[]{"G03ReplayControlChecks"}:focused?new[]{"G03ReplayControlChecks","G03PositionAnalysisChecks","G03AnalysisLayoutChecks"}:new[]{"G03ClarityChecks","G03ReplayControlChecks","G03PositionAnalysisChecks","G03VisualFlowChecks"};
                foreach(string name in selected)
                {
                    try
                    {
                        app.SetFixture(new ModernMatch());
                        var type=typeof(G03ClarityRegression).Assembly.GetType("G03.Editor."+name,true);
                        var method=type.GetMethod("Run",BindingFlags.Public|BindingFlags.Static,null,new[]{typeof(ModernApplication)},null);
                        if(method==null)throw new MissingMethodException(name,"Run(ModernApplication)");
                        var returned=method.Invoke(null,new object[]{app}) as IEnumerable<string>;
                        rows.Add(new Suite{name=name,success=true,checks=returned==null?new string[0]:new List<string>(returned).ToArray()});
                    }
                    catch(Exception exception)
                    {
                        var error=exception is TargetInvocationException&&exception.InnerException!=null?exception.InnerException:exception;
                        rows.Add(new Suite{name=name,error=error.ToString()});
                        Debug.LogError("G03 clarity suite failed: "+name+" / "+error);
                    }
                }
                bool success=rows.Count==selected.Length&&rows.TrueForAll(row=>row.success);
                Save(success,rows,null);
                Debug.Log("G03 clarity/replay/analysis regression "+(success?"PASS":"FAIL"));
                EditorApplication.Exit(success?0:1);
            }
            catch(Exception exception)
            {
                Save(false,rows,exception.ToString());Debug.LogException(exception);EditorApplication.Exit(1);
            }
        }
        private static void Save(bool success,List<Suite> suites,string error)
        {
            Directory.CreateDirectory(Output);
            File.WriteAllText(Path.Combine(Output,"regression-results.json"),JsonUtility.ToJson(new Report{
                success=success,timestampUtc=DateTime.UtcNow.ToString("o"),editorVersion=Application.unityVersion,
                scope="New clarity, interactive replay and decision analysis suites in isolated Unity Play Mode. Not physical device, human input, OS DPI or performance acceptance.",
                suites=suites.ToArray(),error=error},true));
        }
        [Serializable]private sealed class Suite{public string name,error;public bool success;public string[] checks;}
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,editorVersion,scope,error;public Suite[] suites;}
    }
}
