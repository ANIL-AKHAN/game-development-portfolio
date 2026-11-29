using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    // Diagnostic grouping keeps independent suite failures visible in one background run.
    // Any failed suite still fails the whole run; the original strict full entry remains unchanged.
    public static class G03VisualFlowRegression
    {
        public static void FinalPresentation(ModernApplication app)
        {
            RequireJerseyShader();
            G03Pro3DChecks.Run(app);
            G03BRebuildChecks.Run(app);
            G03PolishChecks.Run(app);
            G03PhoneChecks.Run(app);
            G03VisualFlowChecks.Run(app);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/VisualFlowQA/presentation-regression.json")),
                JsonUtility.ToJson(new PresentationReport{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),scope="Post-gate printing and gallery changes: actual 3D/rig, contact/locomotion/keeper, phone and unified visual-flow suites. The earlier full 3155 run remains separate evidence; repeated checks are not added again."},true));
        }
        public static void RequireJerseyShader()
        {
            foreach(var surface in Resources.LoadAll<Shader>("G03ProShaders"))
            {
                if(!surface.isSupported)throw new Exception("Stadium surface shader is unsupported: "+surface.name);
                foreach(var issue in UnityEditor.ShaderUtil.GetShaderMessages(surface))
                    if(issue.severity.ToString().Equals("Error",StringComparison.OrdinalIgnoreCase))
                        throw new Exception("Stadium surface shader compilation failed: "+surface.name+" / "+issue.message);
            }
            var shader=Resources.Load<Shader>("G03ProModel/JerseyIdentity");
            if(!shader||!shader.isSupported)throw new Exception("Jersey identity shader is missing or unsupported");
            foreach(var message in UnityEditor.ShaderUtil.GetShaderMessages(shader))
                if(message.severity.ToString().Equals("Error",StringComparison.OrdinalIgnoreCase))
                    throw new Exception("Jersey identity shader compilation failed: "+message.message);
        }
        public static void Run(ModernApplication app)
        {
            var rows=new List<Suite>();
            string directory=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/VisualFlowQA"));
            Action<string,Action> run=(name,body)=>
            {
                try {app.SetFixture(new ModernMatch());body();rows.Add(new Suite{name=name,success=true});}
                catch(Exception e){rows.Add(new Suite{name=name,error=e.ToString()});Debug.Log("G03 suite failed: "+name+" / "+e.Message);}
            };
            run("3D",()=>G03Pro3DChecks.Run(app));
            run("Rig",()=>G03BRebuildChecks.Run(app));
            run("Club",()=>G03ClubChecks.Run(app));
            run("Modules",()=>G03ModulesUIChecks.Run(app));
            run("Phone",()=>G03PhoneChecks.Run(app));
            run("Polish",()=>G03PolishChecks.Run(app));
            run("Depth",()=>G03DepthChecks.Run(app));
            run("Expansion",()=>G03ExpansionChecks.Run(app));
            run("VisualFlow",()=>G03VisualFlowChecks.Run(app));
            bool success=rows.TrueForAll(r=>r.success);
            File.WriteAllText(Path.Combine(directory,"regression-attempt.json"),JsonUtility.ToJson(new Report{success=success,timestampUtc=DateTime.UtcNow.ToString("o"),suites=rows.ToArray()},true));
            if(!success)throw new Exception("G03 grouped regression contains failed suites; see regression-attempt.json");
        }
        [Serializable]private sealed class Suite{public string name,error;public bool success;}
        [Serializable]private sealed class Report{public bool success;public string timestampUtc;public Suite[] suites;}
        [Serializable]private sealed class PresentationReport{public bool success;public string timestampUtc,scope;}
    }
}
