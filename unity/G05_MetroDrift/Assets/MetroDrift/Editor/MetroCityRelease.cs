using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    // Validate the accepted scene and assets; never rerun their authoring passes.
    public static class MetroCityRelease
    {
        public const string ReportPath="QA/e4-release-prepare.json";
        [Serializable] sealed class Receipt
        {
            public string utc,unityVersion,version,scene,sceneBefore,sceneAfter,error;
            public int versionCode,bones,boardVertices,cityMaterials,cues,setpieces,pcmClips;
            public bool success;
        }
        [MenuItem("Metro Drift/Release/Validate accepted city release")]
        public static void Prepare()
        {
            string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));
            string scenePath=MetroProjectSetup.ScenePath;
            var receipt=new Receipt{utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,scene=scenePath};
            try
            {
                receipt.sceneBefore=Digest(scenePath);
                EditorSceneManager.OpenScene(scenePath);
                var game=Object.FindAnyObjectByType<MetroGame>();
                Require(game&&game.presentation&&game.route,"Existing MetroStation game and saved route required");
                var view=game.presentation;
                Require(view.rider&&view.body&&view.board,"Approved rider and PULSE board references required");
                var skin=MetroGhostController.FindSkin(view);
                Require(skin&&skin.sharedMesh&&skin.bones.Length==13,"Approved thirteen-bone character required");
                receipt.bones=skin.bones.Length;
                var materials=new HashSet<Material>();
                foreach(var renderer in view.rider.GetComponentsInChildren<Renderer>(true))
                    foreach(var material in renderer.sharedMaterials)
                        if(material&&AssetDatabase.GetAssetPath(material).StartsWith(MetroCityLookSetup.Folder,StringComparison.Ordinal))materials.Add(material);
                receipt.cityMaterials=materials.Count;Require(materials.Count>=5,"Accepted B CityLook bindings are missing");
                foreach(var filter in view.board.GetComponentsInChildren<MeshFilter>(true))
                    if(filter.sharedMesh&&MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),view.board))receipt.boardVertices+=filter.sharedMesh.vertexCount;
                Require(receipt.boardVertices>1000,"Accepted detailed PULSE C board required");
                Require(view.courseObjects!=null&&view.courseObjects.Length==game.route.items.Count,"Route/template binding must remain intact");
                for(int i=0;i<game.route.items.Count;i++)
                {
                    var kind=game.route.items[i].kind;
                    if(kind!=ItemKind.Barrier&&kind!=ItemKind.LuggageCart&&kind!=ItemKind.Tunnel&&kind!=ItemKind.Overhead)continue;
                    var cue=view.courseObjects[i].Find(MetroCityCueSetup.CueName);
                    var silhouette=cue?cue.Find("Action silhouette"):null;
                    var filter=silhouette?silhouette.GetComponent<MeshFilter>():null;
                    Require(filter&&filter.sharedMesh&&filter.sharedMesh.vertexCount>0,"Saved geometric jump/duck cue missing at template "+i);
                    receipt.cues++;
                }
                Require(receipt.cues>0,"Accepted route cues required");
                var pieces=view.GetComponent<MetroCitySetpieceView>();
                Require(pieces&&pieces.Templates!=null&&pieces.Templates.Length==3,"Three serialized city setpiece templates required");
                for(int i=0;i<3;i++)
                {
                    var template=pieces.Templates[i];
                    Require(template&&AssetDatabase.GetAssetPath(template)=="Assets/MetroDrift/Art/Production/CitySetpieces/Setpiece-"+i+".prefab","Unexpected setpiece template binding "+i);
                    Require(template.GetComponentsInChildren<Collider>(true).Length==0,"Decoration cannot create collision support");
                    Require(template.GetComponentsInChildren<MeshFilter>(true).Length>0,"Setpiece geometry required");receipt.setpieces++;
                }
                foreach(string name in new[]{"Station","Metal","Pier"})
                {
                    string path="Assets/MetroDrift/Resources/MetroCityAudio/"+name+".wav";
                    var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);var importer=AssetImporter.GetAtPath(path) as AudioImporter;
                    Require(clip&&importer&&clip.channels==1&&clip.frequency==44100&&clip.samples==88200,"Accepted two-second mono PCM loop missing: "+name);
                    var settings=importer.defaultSampleSettings;
                    Require(settings.compressionFormat==AudioCompressionFormat.PCM&&settings.loadType==AudioClipLoadType.DecompressOnLoad&&settings.preloadAudioData,"Surface PCM import settings changed: "+name);
                    receipt.pcmClips++;
                }
                receipt.sceneAfter=Digest(scenePath);Require(receipt.sceneBefore==receipt.sceneAfter,"Release validation changed the saved scene");
                MetroReleaseSettings.Apply();receipt.version=PlayerSettings.bundleVersion;receipt.versionCode=PlayerSettings.Android.bundleVersionCode;
                Require(receipt.version=="1.5.0"&&receipt.versionCode==7,"City release version settings mismatch");receipt.success=true;
            }
            catch(Exception error){receipt.error=error.ToString();throw;}
            finally
            {
                string report=Path.Combine(root,ReportPath);Directory.CreateDirectory(Path.GetDirectoryName(report));
                File.WriteAllText(report,JsonUtility.ToJson(receipt,true));
            }
        }
        static void Require(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
        static string Digest(string path)
        {using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-","").ToLowerInvariant();}
    }
}
