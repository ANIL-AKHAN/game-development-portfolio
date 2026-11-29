using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
namespace MetroDrift.Editor
{
    public static partial class MetroCityFeedbackChecks
    {
        [Serializable] sealed class RuleReport{public string utc,unityVersion,scope;public bool success;public string[] checks,errors;}
        public static void RunRules()
        {
            var checks=new List<string>();var errors=new List<string>();
            try{checks.AddRange(Rules());}catch(Exception error){errors.Add(error.ToString());}
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA","p7-feedback-rules-results.json"));Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path,JsonUtility.ToJson(new RuleReport{utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,scope="P7 pure queue/profile/policy and real decoded PCM; not hardware audio/haptics",success=errors.Count==0,checks=checks.ToArray(),errors=errors.ToArray()},true));
            if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);else if(errors.Count>0)throw new InvalidOperationException(errors[0]);
        }
    }
}
