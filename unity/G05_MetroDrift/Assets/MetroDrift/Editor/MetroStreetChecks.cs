using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MetroDrift.Editor
{
    // Independent street-expansion acceptance. Root owns invocation; no player save touched.
    public static partial class MetroStreetChecks
    {
        [Serializable] sealed class Report
        {
            public string unityVersion,mode,utc;
            public bool success;
            public string[] checks,errors;
        }
        static readonly List<string> streetChecks=new List<string>();
        static void Require(bool condition,string message)
        { if(!condition)throw new InvalidOperationException(message); }
        static void Check(bool condition,string message)
        { Require(condition,message);streetChecks.Add(message); }
        public static void RunEdit()
        {
            streetChecks.Clear();
            var errors=new List<string>();
            try
            {
                var route=AssetDatabase.LoadAssetAtPath<MetroRoute>(MetroProjectSetup.Root+"Settings/StationRoute.asset");
                Require(route,"Street checks require the real imported route");
                WallrideRules(route);
                ManualRules(route);ManualHoldRules();
                PursuitRules(route);
                OutdoorsRules(route);
                FinalsRules(route);
                WardrobeRules(route);
                DailyRules(route);
                WallManualTimingRules(route);
            }
            catch(Exception exception){errors.Add(exception.ToString());Debug.LogException(exception);}
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"..","QA"));
            Directory.CreateDirectory(directory);
            File.WriteAllText(Path.Combine(directory,"street-edit-results.json"),JsonUtility.ToJson(new Report
            {
                unityVersion=Application.unityVersion,mode="Edit Mode / deterministic street rules",
                utc=DateTime.UtcNow.ToString("O"),success=errors.Count==0,
                checks=streetChecks.ToArray(),errors=errors.ToArray()
            },true));
            if(Application.isBatchMode)EditorApplication.Exit(errors.Count==0?0:1);
            else if(errors.Count>0)throw new InvalidOperationException(errors[0]);
        }
    }
}
