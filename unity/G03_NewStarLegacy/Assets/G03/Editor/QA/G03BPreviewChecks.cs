using System;
using System.IO;
using System.Reflection;
using System.Collections.Generic;
using G03.Modern;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace G03.Editor
{
    [InitializeOnLoad]
    public static class G03BPreviewChecks
    {
        private const string Key="G03.B.Rebuild.Preview";
        private static double started;
        private static readonly List<string> layoutIssues=new List<string>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        static G03BPreviewChecks(){if(SessionState.GetBool(Key,false))Attach();}
        public static void RunVisual()
        {
            G03FootballerImporter.Prepare();G03ProAssets.Prepare();
            EditorSceneManager.OpenScene("Assets/G03/Scenes/G03ModernDemo.unity");
            SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;Attach();
        }
        private static void Attach(){started=EditorApplication.timeSinceStartup;EditorApplication.update-=Tick;EditorApplication.update+=Tick;}
        private static void Tick()
        {
            if(!EditorApplication.isPlaying||EditorApplication.isCompiling)return;
            var app=UnityEngine.Object.FindAnyObjectByType<ModernApplication>();
            if(!app&&EditorApplication.timeSinceStartup-started<60)return;
            EditorApplication.update-=Tick;SessionState.SetBool(Key,false);
            try
            {
                if(!app)throw new Exception("B runtime application missing");
                layoutIssues.Clear();
                typeof(ModernApplication).GetField("<Store>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,new ModernStore(Path.Combine(Root,"Library/G03QA/b-rebuild-"+Guid.NewGuid().ToString("N"))));
                foreach(var tab in new[]{"Kariyer","Sosyal","Telefon","Stil"})
                {
                    var match=new ModernMatch(new ModernProfile{matches=1,coins=1525,followers=545,trust=63,chemistry=62});match.Paused=true;app.SetFixture(match,tab);
                    Capture(app,tab+"-430",430,860);Capture(app,tab+"-360",360,640);
                }
                for(int w=0;w<4;w++)
                {
                    var match=new ModernMatch(new ModernProfile{chemistry=65});match.StartFixture(new ScenarioFixture{Id="open-play",Seed=2,Weather=(WeatherKind)w});
                    match.Advance(1.6);match.FirstTouch(0);match.Advance(.16);match.Paused=true;app.SetFixture(match);
                    Capture(app,"pitch-"+(WeatherKind)w,430,860);
                }
                G03BRebuildChecks.Run(app);
                if(layoutIssues.Count>0)throw new Exception(string.Join("\n",layoutIssues));
                File.WriteAllText(Path.Combine(Root,"Tools/b-preview-results.json"),"{\"success\":true,\"timestampUtc\":\""+DateTime.UtcNow.ToString("o")+"\",\"scope\":\"Unity offscreen draft for strict visual review, not visual acceptance\"}");
                EditorApplication.Exit(0);
            }
            catch(Exception e)
            {
                Debug.LogException(e);File.WriteAllText(Path.Combine(Root,"Tools/b-preview-results.json"),JsonUtility.ToJson(new Failure{success=false,error=e.ToString(),timestampUtc=DateTime.UtcNow.ToString("o")},true));EditorApplication.Exit(1);
            }
        }
        private static void Capture(ModernApplication app,string name,int w,int h)
        {G03ClubChecks.Capture(app,"b-"+name,w,h,false,(ok,label)=>{if(!ok)layoutIssues.Add(label);});}
        [Serializable]private sealed class Failure{public bool success;public string error,timestampUtc;}
    }
}
