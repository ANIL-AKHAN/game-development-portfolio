using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace LexiconNoir.Editor
{
    // Optional bridge inspection: no compile-time dependency on a successfully resolved MCP package.
    public static class McpVerification
    {
        const string HostType="MCPForUnity.Editor.Services.Transport.Transports.StdioBridgeHost";
        [Serializable]sealed class Report
        {
            public string editor,projectPath,scenePath,packageName,packageVersion,sourceTagCommit,note,error;
            public bool packageAssemblyLoaded,stdioListenerRunning,clientRoundTripVerified;
            public int port;
        }
        static Type FindHost()=>AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(HostType,false)).FirstOrDefault(t=>t!=null);
        public static void OpenAndConnect(){ProjectSetup.Open();StartStdio();}
        public static void WriteStatus()=>Write(null);
        public static void StartStdio()
        {
            var host=FindHost();
            if(host==null){Write("MCP Editor package assembly not loaded.");throw new InvalidOperationException("MCP package was not resolved/compiled; see Tools/mcp-editor-status.json.");}
            // Public v10.3.0 API; its TCP hop binds IPAddress.Loopback. No security settings are changed.
            try
            {
                var boot=host.Assembly.GetType("MCPForUnity.Editor.McpCiBoot",true);
                // Package-supported session pin survives domain reload without changing global EditorPrefs.
                boot.GetMethod("StartStdioForCi",BindingFlags.Public|BindingFlags.Static).Invoke(null,null);Write(null);
            }
            catch(Exception e){Write(e.ToString());throw;}
        }
        static void Write(string error)
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));var host=FindHost();
            var report=new Report {editor=Application.unityVersion,projectPath=root,scenePath=SceneManager.GetActiveScene().path,
                packageName="com.coplaydev.unity-mcp",sourceTagCommit="ba6881930eadb2a9006d28bff3325ce03b4bfd8a",packageAssemblyLoaded=host!=null,
                clientRoundTripVerified=false,error=error};
            if(host!=null)
            {
                var package=UnityEditor.PackageManager.PackageInfo.FindForAssembly(host.Assembly);report.packageVersion=package?.version;
                report.stdioListenerRunning=(bool)host.GetProperty("IsRunning",BindingFlags.Public|BindingFlags.Static).GetValue(null);
                report.port=(int)host.GetMethod("GetCurrentPort",BindingFlags.Public|BindingFlags.Static).Invoke(null,null);
            }
            report.note="Listener state is not an MCP client round-trip. Verify the selected project and read its actual scene using the configured unity_mobile tools while this Editor remains open.";
            Directory.CreateDirectory(Path.Combine(root,"Tools"));File.WriteAllText(Path.Combine(root,"Tools/mcp-editor-status.json"),JsonUtility.ToJson(report,true));
            Debug.Log("LEXICON_MCP_EDITOR_STATUS: loaded="+report.packageAssemblyLoaded+", listening="+report.stdioListenerRunning+", port="+report.port);
        }
    }
}
