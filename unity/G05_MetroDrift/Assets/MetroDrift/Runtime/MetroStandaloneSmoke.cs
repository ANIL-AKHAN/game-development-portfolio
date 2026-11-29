#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift
{
    // Opt-in packaged-player check. Normal launches create no test component or report.
    public class MetroStandaloneSmoke : MonoBehaviour
    {
        readonly List<string> checks=new List<string>(),errors=new List<string>();
        MetroGame game;
        string reportPath;
        [Serializable] class Result { public string unityVersion,utc,platform;public bool success;public string[] checks,errors; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(!Application.isBatchMode)return;
            var args=Environment.GetCommandLineArgs();int i=Array.IndexOf(args,"--metro-smoke-report");if(i<0||i+1>=args.Length)return;
            Application.targetFrameRate=60;
            var g=UnityEngine.Object.FindAnyObjectByType<MetroGame>();if(g)g.QaMode=true;
            var smoke=new GameObject("Packaged player check").AddComponent<MetroStandaloneSmoke>();smoke.game=g;smoke.reportPath=Path.GetFullPath(args[i+1]);
        }
        IEnumerator Start()
        {
            Application.logMessageReceived+=Log;
            for(int i=0;i<4;i++)yield return null;
            try{
                Expect(game!=null&&Application.version=="1.5.0","Packaged1.5.0 main scene loads");Expect(game.presentation.rider.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.bones.Length==13),"Packaged 13-bone character loads");
                game.actionButton.onClick.Invoke();Expect(game.Run.Phase==RunPhase.Running,"Native player start button callback");
                Vector3 bodyStart=Vector3.zero,footStart=Vector3.zero;float maxFootError=0;
                for(int i=0;i<120;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);maxFootError=Mathf.Max(maxFootError,game.presentation.MaxFootError());if(i==48){bodyStart=game.presentation.body.localPosition;footStart=game.presentation.PushingFoot.position;}if(i==90)Expect(Vector3.Distance(bodyStart,game.presentation.body.localPosition)>.01f&&Vector3.Distance(footStart,game.presentation.PushingFoot.position)>.04f,"Native body and rear foot animate during riding");}
                Expect(maxFootError<.012f,"Native ground push keeps feet reachable");
                game.Run.Distance=11.99f/game.presentation.distanceScale;game.presentation.Sync(game.Run);
                var visible = game.presentation.stationModules[2].GetComponentsInChildren<MeshRenderer>()
                    .First(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                          (!game.presentation.neonTheme || renderer.sharedMaterials.Any(IsEmissive)));
                float moduleZ=visible.transform.position.z;
                var exit=game.presentation.neonTheme?null:game.presentation.stationFlow.landmarks[0];
                float exitZ=exit?exit.position.z:0;
                game.Advance(1f/120);game.presentation.Sync(game.Run);
                Expect(Mathf.Abs(visible.transform.position.z-moduleZ+.14f)<.002f&&visible.enabled&&visible.gameObject.activeInHierarchy&&
                       (!exit||Mathf.Abs(exit.position.z-exitZ+.14f)<.002f),
                       game.presentation.neonTheme?"Native active neon arch crosses 12m boundary continuously":"Native signs and exit cross 12m boundary without resets");
                Expect(game.presentation.stationFlow.StationName(100)=="Ayrılık Çeşmesi"&&game.presentation.stationFlow.StationName(300)=="Ünalan","Native route contains new stops");game.StartRun();
                for(int i=0;i<102;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);}Vector3 plantedFoot=game.presentation.rider.InverseTransformPoint(game.presentation.PushingFoot.position),plantedBody=game.presentation.body.localPosition;game.Jump();game.Advance(1f/120);game.presentation.Sync(game.Run);Expect(Vector3.Distance(plantedFoot,game.presentation.rider.InverseTransformPoint(game.presentation.PushingFoot.position))<.05f&&Vector3.Distance(plantedBody,game.presentation.body.localPosition)<.04f,"Native jump blends from a planted push");game.StartRun();
                for(int i=0;i<450;i++)game.Advance(1f/120);game.presentation.Sync(game.Run);Expect(game.Run.Grounded&&game.Run.Y>1,"Native player reaches raised platform");
                game.Jump();for(int i=0;i<40;i++)game.Advance(1f/120);game.presentation.Sync(game.Run);Expect(game.Run.TrickActive&&Quaternion.Angle(game.presentation.board.localRotation,Quaternion.identity)>30,"Packaged skateboard trick rotates");Expect(game.presentation.MaxFootError()<.01f,"Packaged rig foot targets hold");
                Capture();game.Pause();float before=game.Run.Distance,power=game.Run.Effects[0];for(int i=0;i<120;i++)game.Advance(1f/120);Expect(game.Run.Distance==before&&game.Run.Effects[0]==power,"Native pause freezes run and power");
                game.actionButton.onClick.Invoke();for(int i=0;i<365;i++)game.Advance(1f/120);Expect(game.Run.Phase==RunPhase.Running,"Native resume countdown completes");
                bool caught=false;while(!game.Run.Grounded&&game.Run.Phase==RunPhase.Running){game.Advance(1f/120);game.presentation.Sync(game.Run);if(!game.Run.Grounded&&game.presentation.Motion.Catch>.99f&&Quaternion.Angle(game.presentation.board.localRotation,Quaternion.identity)<1)caught=true;}Expect(caught&&game.Run.Grounded,"Native board is caught flat before touchdown");for(int i=0;i<14;i++){game.Advance(1f/120);game.presentation.Sync(game.Run);}Expect(game.presentation.Motion.Landing>.7f&&game.presentation.MaxFootError()<.012f,"Native landing bends knees with planted feet");
                if (game.presentation.neonTheme)
                    Expect(game.presentation.stationModules.SelectMany(module => module.GetComponentsInChildren<MeshRenderer>())
                        .Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sharedMaterials.Any(IsEmissive)),
                        "Native active neon arches retain real emissive shader variants");
                else
                {
                    var diffuser=game.presentation.stationModules[0].GetComponentsInChildren<Renderer>().First(r=>r.name=="Lamp").sharedMaterial;
                    Expect(IsEmissive(diffuser),"Native ceiling lamps retain real emission shader variant");
                }
                game.StartRun();
                game.Run.Distance = 68;
                game.Run.X = game.Run.Target = -1;
                game.presentation.Sync(game.Run);
                game.Duck();
                for (int i = 0; i < 52; i++) { game.Advance(1f / 120); game.presentation.Sync(game.Run); }
                Expect(game.Run.Phase == RunPhase.Running && game.presentation.Motion.Crouch > .95f &&
                       game.presentation.MaxFootError() < .025f, "Native skater ducks under the tunnel with feet on board");
                Capture("-duck");
                game.StartRun(); game.Run.Distance=68; game.Run.X=game.Run.Target=-1; game.Duck();
                while(game.Run.Distance<86 && game.Run.Phase==RunPhase.Running) game.Advance(1f/120);
                int jumpsBefore=game.Run.Jumps; game.Jump();
                Expect(game.Run.Jumps==jumpsBefore+1,"Native upward input works after duck recovery in the same lane");
                while(game.Run.Distance<94 && game.Run.Phase==RunPhase.Running) game.Advance(1f/120);
                Expect(game.Run.Phase==RunPhase.Running && game.Run.Target==-1,
                       "Native skater clears tunnel then next jump obstacle without changing lane");
                Capture("-duck-jump-clear");
                Expect(game.route.powerDistances.SequenceEqual(new[] { 105f, 235f }),
                       "Packaged route has two checkpoints 130m apart");
                game.StartRun();
                game.Run.Distance = 104.9f;
                game.Advance(1f / 30);
                Expect(game.Run.Phase == RunPhase.PowerChoice && game.powerChoiceDistance.text == "105 m",
                       "Packaged shield card is available at the first checkpoint");
                game.powerButtons[(int)PowerKind.Shield].onClick.Invoke();
                Expect(game.Run.Shield && game.Run.Pickups[(int)PowerKind.Shield] == 1 &&
                       game.Run.Phase == RunPhase.Running, "Packaged shield card activates shield and resumes");
                game.StartRun();
                for (int i = 0; i < 5000 && game.Run.Phase != RunPhase.Result; i++)
                {
                    if (game.Run.Phase == RunPhase.PowerChoice)
                    {
                        int choice = game.Run.ChoicesMade;
                        Expect(game.Run.Distance == game.route.powerDistances[choice] && game.powerChoice.activeInHierarchy,
                               "Packaged route freezes with three cards at " + game.Run.Distance + "m");
                        if (choice == 0) Capture("-choice");
                        game.powerButtons[choice].onClick.Invoke();
                        game.presentation.Sync(game.Run);
                        var field = game.presentation.PowerVisuals;
                        Expect(field && (choice == 0 ? field.MagnetVisible : field.DoubleVisible) &&
                               field.transform.Find("Board power fields").GetComponentsInChildren<LineRenderer>().Any(line => line.enabled) &&
                               field.transform.Find("Board power fields").GetComponentsInChildren<LineRenderer>().Where(line => line.enabled)
                                   .All(line => line.sharedMaterial.shader.isSupported),
                               "Packaged power field and shader render after card " + choice);
                        Capture(choice == 0 ? "-magnet" : "-double");
                    }
                    MetroQaDrive.Drive(game.Run);
                    game.Advance(1f / 120);
                }
                Expect(game.Run.Won&&game.Run.Distance==360&&game.Run.Paid,"Packaged run completes 360m: "+game.Run.Reason);
                Expect(game.Run.ChoicesMade == 2 && game.Run.Pickups.SequenceEqual(new[] { 1, 1, 0 }),
                       "Two packaged checkpoints grant magnet and double chips through actual card buttons");
                game.actionButton.onClick.Invoke();Expect(game.Run.Distance==0&&game.Run.Chips==0&&game.Run.ChoicesMade==0&&game.Run.Effects.All(t=>t==0),"Native restart resets session");
                Expect(errors.Count==0,"No native player errors or exceptions");
            }catch(Exception e){errors.Add(e.ToString());}
            Application.logMessageReceived-=Log;Directory.CreateDirectory(Path.GetDirectoryName(reportPath));File.WriteAllText(reportPath,JsonUtility.ToJson(new Result{unityVersion=Application.unityVersion,utc=DateTime.UtcNow.ToString("o"),platform=Application.platform.ToString(),success=errors.Count==0,checks=checks.ToArray(),errors=errors.ToArray()},true));Application.Quit(errors.Count==0?0:1);
        }
        void Expect(bool condition,string name){if(!condition)throw new Exception(name);checks.Add(name);}
        static bool IsEmissive(Material material)
        {
            return material && material.IsKeywordEnabled("_EMISSION") && material.HasProperty("_EmissionColor") &&
                   material.GetColor("_EmissionColor").maxColorComponent > .01f &&
                   (material.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack) == 0;
        }
        void Log(string condition,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(condition+"\n"+stack);}
        void Capture(string suffix = "")
        {
            game.presentation.Sync(game.Run);
            game.SendMessage("UpdateUI");var canvas=game.safeArea.GetComponentInParent<Canvas>();var mode=canvas.renderMode;var camera=game.presentation.followCamera;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;camera.aspect=430f/860;var old=camera.targetTexture;var active=RenderTexture.active;var rt=new RenderTexture(430,860,24);camera.targetTexture=rt;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=rt;
            var image=new Texture2D(430,860,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,430,860),0,0);image.Apply();Directory.CreateDirectory(Path.GetDirectoryName(reportPath));File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(reportPath),Path.GetFileNameWithoutExtension(reportPath)+suffix+".png"),image.EncodeToPNG());camera.targetTexture=old;RenderTexture.active=active;rt.Release();Destroy(rt);Destroy(image);canvas.renderMode=mode;
        }
    }
}
#endif
