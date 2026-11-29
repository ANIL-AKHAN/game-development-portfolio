using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MetroDrift.Editor
{
    public static class MetroBuildAudit
    {
        [Serializable] sealed class Message { public string step,type,content; }
        [Serializable] sealed class Audit { public string utc,path,result;public int warningCount,errorCount;public Message[] messages; }
        public static void Export()
        {
            var report=BuildReport.GetLatestReport();if(!report)throw new InvalidOperationException("No saved build report");
            var messages=new List<Message>();
            foreach(var step in report.steps)foreach(var message in step.messages)
                if(message.type==LogType.Warning||message.type==LogType.Error||message.type==LogType.Exception)
                    messages.Add(new Message{step=step.name,type=message.type.ToString(),content=message.content});
            string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../QA/build-audit.json"));
            File.WriteAllText(path,JsonUtility.ToJson(new Audit{utc=DateTime.UtcNow.ToString("o"),path=report.summary.outputPath,result=report.summary.result.ToString(),
                warningCount=report.summary.totalWarnings,errorCount=report.summary.totalErrors,messages=messages.ToArray()},true));
        }
    }
}
