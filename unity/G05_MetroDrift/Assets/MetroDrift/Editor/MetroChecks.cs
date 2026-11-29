using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    [InitializeOnLoad] public static class MetroChecks
    {
        const string Key="MetroDrift.QA.Active";
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        static double started;
        static int stage,frame;
        static string PathRoot=>System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"..","QA"));
        [Serializable] class Report {public string unityVersion,mode,utc;public bool success;public string[] checks,errors;}
        static MetroChecks()
        {
            // Batch QA still exercises real audio sources, but must not play through the speakers.
            // Reapply after Play Mode domain reload; interactive play keeps its normal volume.
            if(Application.isBatchMode)AudioListener.volume=0f;
            if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach;
        }
        static void Expect(bool condition,string name){if(!condition)throw new Exception(name);checks.Add(name);}
        static MetroRun Fresh(MetroRoute route){var s=new MetroRun(route);s.Phase=RunPhase.Running;return s;}
        static void To(MetroRun s,float z,int hz=120){int guard=0;while(s.Distance<z&&s.Phase==RunPhase.Running&&guard++<100000)s.Step(1f/hz);}
        public static void RunEdit()
        {
            checks.Clear();errors.Clear();try{
                var route=AssetDatabase.LoadAssetAtPath<MetroRoute>(MetroProjectSetup.Root+"Settings/StationRoute.asset");Expect(route!=null,"Editable route asset imported");checks.AddRange(MetroMotionChecks.Core(route));checks.AddRange(MetroSkateQualityChecks.Core(route));
                checks.AddRange(MetroChallengeChecks.Rules(route));checks.AddRange(MetroTransitionChecks.Rules(route));checks.AddRange(MetroProductionChecks.Rules(route));checks.AddRange(MetroProductionChecks.EndlessRules(route));checks.AddRange(MetroProgressionChecks.Rules(route));checks.AddRange(MetroStationChecks.Rules(route));checks.AddRange(MetroBetaChecks.Rules(route));checks.AddRange(MetroExpansionChecks.U1Rules(route));checks.AddRange(MetroExpansionChecks.U2Rules(route));checks.AddRange(MetroExpansionChecks.U3Rules(route));checks.AddRange(MetroExpansionChecks.U4Rules(route));checks.AddRange(MetroGhostChecks.Storage());
                var s=Fresh(route);To(s,45);Expect(s.Grounded&&Mathf.Abs(s.Y-1.05f)<.001f&&s.RoofDistance>14,"Ramp ascent and rooftop riding");Expect(!s.TrickActive,"Riding roof does not trigger tricks");To(s,50);s.Jump();float top=s.Y;while(!s.Grounded&&s.Phase==RunPhase.Running){s.Step(1f/120);top=Mathf.Max(top,s.Y);}Expect(top>2.3f&&s.Grounded&&s.PlatformLandings==1,"Jump from roof and land back");To(s,64);Expect(!s.Grounded&&!s.TrickActive,"Roof edge falls without a trick");To(s,70);Expect(s.Grounded&&s.Y==0,"Gravity lands on floor");
                s=Fresh(route);s.Distance=45;s.X=1;s.Target=0;To(s,48);Expect(s.Phase==RunPhase.Result&&!s.Won,"Solid raised platform sides");
                s=Fresh(route);s.Distance=42;s.X=s.Target=1;s.Jump();for(int i=0;i<20;i++)s.Step(1f/120);s.Move(-1);To(s,51);Expect(s.Phase==RunPhase.Running&&s.Grounded&&Mathf.Abs(s.Y-1.05f)<.001f,"Jump sideways onto roof");
                s=Fresh(route);s.Items.Clear();s.Items.Add(new RouteItem{kind=ItemKind.Power,power=PowerKind.Double,z=1});s.Items.Add(new RouteItem{kind=ItemKind.Coin,z=2});To(s,3);Expect(s.Chips==2&&s.Pickups[1]==1,"Legacy double pickup and one-time chip collection");s.Phase=RunPhase.Paused;float timer=s.Effects[1];s.Step(2);Expect(s.Effects[1]==timer,"Pause freezes powers");s.Phase=RunPhase.Running;To(s,104);Expect(s.Phase==RunPhase.Running&&s.Effects[1]==0&&s.Chips==2,"Power expiration without repeated coins");
                s=Fresh(route);s.Items.Clear();s.Items.Add(new RouteItem{kind=ItemKind.Power,power=PowerKind.Shield,z=1});s.Items.Add(new RouteItem{kind=ItemKind.Block,z=4,height=2.5f});s.Items.Add(new RouteItem{kind=ItemKind.Block,z=24,height=2.5f});To(s,10);Expect(s.Phase==RunPhase.Running&&!s.Shield,"One-hit shield");To(s,30);Expect(s.Phase==RunPhase.Result,"Second impact ends run");
                int chips=-1;foreach(int hz in new[]{30,60,120}){s=Fresh(route);int guard=0;while(s.Phase!=RunPhase.Result&&guard++<40*hz){if(s.Phase==RunPhase.PowerChoice)s.SelectPower((PowerKind)s.ChoicesMade);MetroQaDrive.Drive(s);s.Step(1f/hz);}Expect(s.Won&&s.Distance==360,"Complete 360m route at "+hz+" Hz: "+s.Reason);if(chips<0)chips=s.Chips;Expect(s.Chips==chips&&s.ChoicesMade==2&&s.Pickups.SequenceEqual(new[]{1,1,0}),"Equivalent chips and two choices at "+hz+" Hz");}
                Expect(route.items.All(o=>!o.collected),"Runs never mutate route asset");
                var fbx=AssetDatabase.LoadAssetAtPath<GameObject>(MetroProjectSetup.Root+"Art/Character/metro_skater.fbx");Expect(fbx&&fbx.GetComponentsInChildren<SkinnedMeshRenderer>().Any(r=>r.bones.Length==13),"Real 13-bone FBX imported");
                Expect(File.Exists(MetroProjectSetup.ScenePath)&&AssetDatabase.LoadAssetAtPath<GameObject>(MetroProjectSetup.Root+"Prefabs/MetroSkater.prefab"),"Saved editable scene and skater prefab");
                EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);var game=Object.FindAnyObjectByType<MetroGame>();int modules=game.presentation.stationModules.Length;MetroProjectSetup.RebuildRoute();
                Expect(game.presentation.courseObjects.Length==route.items.Count&&game.presentation.courseObjects.All(t=>t),"Route rebuild menu produces all editable route objects");
                Expect(game.presentation.stationModules.Length==modules&&game.presentation.rider,"Route rebuild preserves station and character");
                if (game.presentation.neonTheme)
                    Expect(game.presentation.stationModules.SelectMany(module => module.GetComponentsInChildren<MeshRenderer>())
                        .Any(renderer => renderer.enabled && renderer.gameObject.activeInHierarchy &&
                                         renderer.sharedMaterials.Any(MetroMotionChecks.IsEmissive)),
                        "Route rebuild preserves active neon emissive environment");
                Write("edit",true);EditorApplication.Exit(0);
            }catch(Exception e){errors.Add(e.ToString());Write("edit",false);EditorApplication.Exit(1);}
        }
        public static void RunPlay()
        {
            SessionState.SetBool("MetroDrift.QA.PolishOnly",false);
            SessionState.SetBool("MetroDrift.QA.HighlightsOnly",false);
            SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();
        }
        public static void RunPolishPlay()
        {
            SessionState.SetBool("MetroDrift.QA.HighlightsOnly",false);
            SessionState.SetBool("MetroDrift.QA.PolishOnly",true);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();
        }
        public static void RunHighlightsPlay()
        {
            SessionState.SetBool("MetroDrift.QA.PolishOnly",false);SessionState.SetBool("MetroDrift.QA.HighlightsOnly",true);SessionState.SetBool(Key,true);EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);EditorApplication.EnterPlaymode();Attach();
        }
        static void Attach(){EditorApplication.update-=Tick;EditorApplication.update+=Tick;Application.logMessageReceived-=Log;Application.logMessageReceived+=Log;started=EditorApplication.timeSinceStartup;}
        static void Log(string condition,string stack,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(condition+"\n"+stack);}
        static void Tick()
        {
            if(!EditorApplication.isPlaying){if(EditorApplication.timeSinceStartup-started>90)Complete(false,"Play Mode startup timed out");return;}
            if(EditorApplication.timeSinceStartup-started>120){Complete(false,"Play Mode timed out");return;}
            try{
                var g=Object.FindAnyObjectByType<MetroGame>();if(!g)return;
                if(stage==0 && Application.isBatchMode)Expect(AudioListener.volume==0f,"Batch QA speaker output is muted after Play Mode reload");
                if(stage==0){g.QaMode=true;g.actionButton.onClick.Invoke();Expect(g.Run.Phase==RunPhase.Running,"Actual uGUI start callback starts run");Expect(g.presentation.rider.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0,"Skinned character exists in Play Mode");frame=Time.frameCount;stage++;return;}
                if(stage==1&&SessionState.GetBool("MetroDrift.QA.PolishOnly",false)){
                    checks.AddRange(MetroStreetChecks.WardrobeScene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroStreetChecks.PolishScene(g,name=>RenderWithHud(g,name)));
                    if(Application.isBatchMode)Expect(AudioListener.volume==0,"Focused visual QA remains batch-muted");Expect(errors.Count==0,"Focused visual QA has no runtime error");Complete(true,null);return;
                }
                if(stage==1&&SessionState.GetBool("MetroDrift.QA.HighlightsOnly",false)){
                    checks.AddRange(MetroStreetChecks.HighlightsScene(g,name=>RenderWithHud(g,name)));if(Application.isBatchMode)Expect(AudioListener.volume==0,"Focused replay QA remains batch-muted");Expect(errors.Count==0,"Focused replay QA has no runtime error");Complete(true,null);return;
                }
                if(stage==1){if(Time.frameCount<frame+3)return;Expect(g.Run.Distance==0,"QA isolates simulation and player save");checks.AddRange(MetroMotionChecks.Play(g,name=>Render(g.presentation.followCamera,name)));checks.AddRange(MetroSkateQualityChecks.Play(g,name=>Render(g.presentation.followCamera,name)));for(int i=0;i<450;i++)g.Advance(1f/120);g.presentation.Sync(g.Run);Expect(g.Run.Y>1&&g.Run.Grounded,"Ramp ascent in actual Play Mode scene");g.Jump();for(int i=0;i<40;i++)g.Advance(1f/120);g.presentation.Sync(g.Run);Expect(g.Run.TrickActive&&Quaternion.Angle(g.presentation.board.localRotation,Quaternion.identity)>30,"3D board rotates on rooftop jump");Expect(g.presentation.MaxFootError()<.01f,"Both feet follow IK targets during trick");Render(g.presentation.followCamera,"Unity-roof-kickflip.png");g.Pause();float d=g.Run.Distance,power=g.Run.Effects[0];for(int i=0;i<120;i++)g.Advance(1f/120);Expect(g.Run.Distance==d&&g.Run.Effects[0]==power,"Pause freezes movement and timer in scene");g.actionButton.onClick.Invoke();for(int i=0;i<365;i++)g.Advance(1f/120);Expect(g.Run.Phase==RunPhase.Running,"Resume countdown returns to running");stage++;return;}
                if(stage==2){checks.AddRange(MetroChallengeChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroTransitionChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroPowerVisualChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroAudioChecks.Play(g));checks.AddRange(MetroProductionChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroProductionChecks.EndlessScene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroProgressionChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroStationChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroBetaChecks.Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroExpansionChecks.U1Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroExpansionChecks.U2Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroExpansionChecks.U3Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroExpansionChecks.U4Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroLivingChecks.U5Scene(g,name=>RenderWithHud(g,name)));checks.AddRange(MetroGhostChecks.Scene(g,name=>RenderWithHud(g,name)));g.StartRun();DriveTo(g,360);Expect(g.Run.Won&&g.Run.Distance==360&&g.Run.Paid,"Complete 360m and settle once in Play Mode: "+g.Run.Reason);Expect(g.Run.ChoicesMade==2&&g.Run.Pickups.SequenceEqual(new[]{1,1,0}),"Two power cards selected across the route");g.actionButton.onClick.Invoke();Expect(g.Run.Distance==0&&g.Run.Chips==0&&g.Run.ChoicesMade==0&&g.Run.Effects.All(t=>t==0),"UI restart resets route, chips and timers");CheckCamera(g);stage++;return;}
                if(stage==3){
                    checks.AddRange(MetroStreetChecks.WallrideScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.ManualScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.PursuitScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.S4Scene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.MapScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.WardrobeScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.DailyScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.HighlightsScene(g,name=>RenderWithHud(g,name)));
                    checks.AddRange(MetroStreetChecks.PolishScene(g,name=>RenderWithHud(g,name)));
                    if(Application.isBatchMode)Expect(AudioListener.volume==0f,"Batch QA speaker output stays muted after gameplay and audio checks");
                    Expect(errors.Count==0,"No Unity runtime error or exception");Complete(true,null);
                }
            }catch(Exception e){Complete(false,e.ToString());}
        }
        static void CheckCamera(MetroGame g)
        {
            foreach(float aspect in new[]{320f/568,390f/844,320f/900}){
                var cam=g.presentation.followCamera;cam.aspect=aspect;
                foreach(int lane in new[]{-1,0,1}){var s=Fresh(g.route);s.X=s.Target=lane;g.presentation.Sync(s);CheckBounds(g.presentation,cam);s.Jump();for(int i=0;i<48;i++){s.Step(1f/120);g.presentation.Sync(s);}CheckBounds(g.presentation,cam);}
                foreach(int direction in new[]{-1,1}){var s=Fresh(g.route);g.presentation.Sync(s);s.Move(direction);for(int i=0;i<24;i++){s.Step(1f/120);g.presentation.Sync(s);CheckBounds(g.presentation,cam);}}
                checks.Add("Full character/board camera bounds, three lanes and transitions at aspect "+aspect);
            }
            var shot=Fresh(g.route);shot.Distance=45;shot.Y=1.05f;shot.Surface=0;g.presentation.followCamera.aspect=390f/844;g.presentation.Sync(shot);Render(g.presentation.followCamera,"Unity-roof-running.png");
            shot=Fresh(g.route);shot.Distance=70;g.presentation.Sync(shot);Render(g.presentation.followCamera,"Unity-art01-ground.png");
            var camera=g.presentation.followCamera;camera.transform.position=g.presentation.rider.position+new Vector3(1.6f,1.5f,3.5f);camera.transform.LookAt(g.presentation.rider.position+Vector3.up);Render(camera,"Unity-art01-character.png");
            camera.transform.position=g.presentation.board.position+new Vector3(1.8f,1.2f,-2.0f);
            camera.transform.LookAt(g.presentation.board.position+Vector3.up*.02f);
            Render(camera,"neon-pulse-board-closeup.png");
            // A real simulated run, including the live HUD; no player save is written in QA mode.
            g.StartRun();bool jumped=false;while(g.Run.Distance<70&&g.Run.Phase==RunPhase.Running){if(!jumped&&g.Run.Distance>=42){g.Jump();jumped=true;}g.Advance(1f/120);}
            g.presentation.Sync(g.Run);typeof(MetroGame).GetMethod("UpdateUI",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(g,null);
            var canvas=g.safeArea.GetComponentInParent<Canvas>();var mode=canvas.renderMode;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;
            Render(camera,"Unity-art01-gameplay.png");canvas.renderMode=mode;
            g.StartRun();DriveTo(g,285);g.presentation.Sync(g.Run);typeof(MetroGame).GetMethod("UpdateUI",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(g,null);canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;Render(camera,"Motion02-unalan.png");canvas.renderMode=mode;
        }
        static void CheckBounds(MetroPresentation view,Camera cam)
        {
            foreach(var r in view.rider.GetComponentsInChildren<Renderer>()){if(!r.enabled||r.transform==view.shield)continue;
                if(r is SkinnedMeshRenderer sk){
                    foreach (var world in SkinnedWorldVertices(sk)) CheckPoint(cam,world,r.name);
                }else{var mf=r.GetComponent<MeshFilter>();if(mf)foreach(var v in mf.sharedMesh.vertices)CheckPoint(cam,r.transform.TransformPoint(v),r.name);}
            }
        }
        internal static IEnumerable<Vector3> SkinnedWorldVertices(SkinnedMeshRenderer skin)
        {
            var mesh = skin.sharedMesh;
            var vertices = mesh.vertices;
            var weights = mesh.boneWeights;
            var bind = mesh.bindposes;
            var matrices = skin.bones.Select((bone, i) => bone.localToWorldMatrix * bind[i]).ToArray();
            for (int i = 0; i < vertices.Length; i++)
            {
                var weight = weights[i];
                var vertex = vertices[i];
                yield return matrices[weight.boneIndex0].MultiplyPoint3x4(vertex) * weight.weight0 +
                             matrices[weight.boneIndex1].MultiplyPoint3x4(vertex) * weight.weight1 +
                             matrices[weight.boneIndex2].MultiplyPoint3x4(vertex) * weight.weight2 +
                             matrices[weight.boneIndex3].MultiplyPoint3x4(vertex) * weight.weight3;
            }
        }
        static void CheckPoint(Camera cam,Vector3 world,string name){Vector3 p=cam.WorldToViewportPoint(world);if(p.z<=0||p.x<.01f||p.x>.99f||p.y<.01f||p.y>.99f)throw new Exception("Camera clips "+name+" at "+p+" aspect "+cam.aspect);}

        static void Render(Camera camera,string name)
        {
            int scale = name.StartsWith("art04-", StringComparison.Ordinal) ||
                        name.StartsWith("neon-", StringComparison.Ordinal) ||
                        name.StartsWith("power-vfx-", StringComparison.Ordinal) ? 2 : 1;
            int width = 390 * scale, height = 844 * scale;
            var old = camera.targetTexture;
            var active = RenderTexture.active;
            var rt = new RenderTexture(width, height, 24);
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            try
            {
                camera.targetTexture = rt;
                Canvas.ForceUpdateCanvases();
                camera.Render();
                RenderTexture.active = rt;
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply();
                if(name.StartsWith("s9-",StringComparison.Ordinal)){
                    var pixels=image.GetPixels32();var first=pixels[0];bool varied=false;
                    for(int i=17;i<pixels.Length;i+=97)if(Mathf.Abs(pixels[i].r-first.r)+Mathf.Abs(pixels[i].g-first.g)+Mathf.Abs(pixels[i].b-first.b)>30){varied=true;break;}
                    Expect(varied,"Inspection capture contains visible scene detail: "+name);
                }
                Directory.CreateDirectory(PathRoot);
                File.WriteAllBytes(System.IO.Path.Combine(PathRoot, name), image.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture = old;
                RenderTexture.active = active;
                rt.Release();
                Object.DestroyImmediate(rt);
                Object.DestroyImmediate(image);
            }
        }
        static void DriveTo(MetroGame game, float distance)
        {
            for (int i = 0; i < 5000 && game.Run.Phase != RunPhase.Result && game.Run.Distance < distance; i++)
            {
                if (game.Run.Phase == RunPhase.PowerChoice) game.powerButtons[game.Run.ChoicesMade].onClick.Invoke();
                MetroQaDrive.Drive(game.Run);
                game.Advance(1f / 120);
            }
        }
        static void RenderWithHud(MetroGame game, string name)
        {
            var camera = game.presentation.followCamera;
            float aspect = camera.aspect;
            camera.aspect = 390f / 844f;
            game.presentation.Sync(game.Run);
            game.SyncGhostAfterPresentation();
            game.SendMessage("UpdateUI");
            if (game.presentation.neonTheme)
            {
                if (name == "art04-tunnel-approach.png")
                {
                    Expect(game.Run.Distance == 66 && game.journeyText.text.Contains("39 m"),
                           "Neon approach HUD shows 39m to the 105m power checkpoint");
                    CheckNeonCountdownPause(game);
                    name = "neon-66m-approach.png";
                }
                else if (name == "art04-tunnel-crouch.png") name = "neon-73m-crouch.png";
                else if (name == "art04-power-choice.png")
                {
                    CheckNeonPowerCards(game);
                    name = "neon-105m-cards.png";
                }
            }
            var savedPosition=camera.transform.position;var savedRotation=camera.transform.rotation;
            bool inspection=name.StartsWith("s9-face-",StringComparison.Ordinal)||name.StartsWith("s9-manual-side-",StringComparison.Ordinal);
            if(name.StartsWith("s9-face-",StringComparison.Ordinal)){
                var head=MetroGhostController.FindSkin(game.presentation).bones.First(bone=>bone.name=="Head");
                var center=head.position+Vector3.up*.11f;var rider=game.presentation.rider;
                camera.transform.position=center+rider.forward*.85f+rider.right*(name.Contains("quarter")?.55f:0)+Vector3.up*.035f;camera.transform.LookAt(center);
            }
            if(name.StartsWith("s9-manual-side-",StringComparison.Ordinal)){
                var center=game.presentation.rider.position+Vector3.up*.85f;camera.transform.position=center+new Vector3(-3.2f,.35f,-1.6f);camera.transform.LookAt(center);
            }
            if(name=="u5-passenger-closeup.png"){var living=game.presentation.GetComponent<MetroLivingStation>();var center=living.Passengers[0].Root.position+Vector3.up*.8f;camera.transform.position=center+new Vector3(1.7f,1.2f,-2.8f);camera.transform.LookAt(center);}
            var canvas = game.safeArea.GetComponentInParent<Canvas>();
            var mode = canvas.renderMode;
            bool canvasEnabled=canvas.enabled;if(inspection)canvas.enabled=false;
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = .5f;
            try{Render(camera, name);}finally{
                canvas.enabled=canvasEnabled;canvas.renderMode=mode;camera.aspect=aspect;
                camera.transform.SetPositionAndRotation(savedPosition,savedRotation);
                // Camera-relative actors must be restored with the original projection,
                // too; a capture must not leave a different drone pose at frozen time.
                game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            }
        }
        static void CheckNeonPowerCards(MetroGame game)
        {
            var sprites = new HashSet<Sprite>();
            foreach (var button in game.powerButtons)
            {
                var icon = button.transform.Find("Neon icon")?.GetComponent<UnityEngine.UI.Image>();
                Expect(icon && icon.gameObject.activeInHierarchy && icon.sprite && icon.preserveAspect &&
                       !icon.raycastTarget && icon.rectTransform.rect.width > 0 && icon.rectTransform.rect.height > 0,
                       "Power card has a visible neon sprite inside the clickable card");
                sprites.Add(icon.sprite);
                var explanation = button.transform.Find("Effect area");
                var symbol = button.transform.Find("Symbol area");
                Expect((!explanation || !explanation.gameObject.activeInHierarchy) &&
                       (!symbol || !symbol.gameObject.activeInHierarchy),
                       "Power card hides explanation and former text symbol");
            }
            Expect(sprites.Count == 3, "Three different neon power images are assigned");
            var materials = game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>()
                                .SelectMany(renderer => renderer.sharedMaterials).Distinct().ToArray();
            var skin = materials.First(material => material.name.Contains("Skin_Warm"));
            var tint = skin.GetColor("_Color");
            Expect(tint.r > .9f && tint.g > .75f && tint.b > .65f,
                   "Character skin uses a light warm tone in the assigned material");
            Expect(materials.Any(material => material.name.Contains("Jacket_") &&
                                            material.HasProperty("_PatternStrength") &&
                                            material.GetFloat("_PatternStrength") > 0 &&
                                            material.GetTexture("_PatternTex")),
                   "Worn jacket uses an emissive neon detail texture");
        }
        static void CheckNeonCountdownPause(MetroGame game)
        {
            float distance = game.Run.Distance;
            string label = game.journeyText.text;
            game.Pause();
            game.Advance(1);
            game.SendMessage("UpdateUI");
            Expect(game.Run.Distance == distance && game.journeyText.text == label,
                   "Neon distance countdown remains frozen while paused");
            game.Action();
            game.Advance(1);
            game.SendMessage("UpdateUI");
            Expect(game.Run.Phase == RunPhase.Countdown && game.Run.Distance == distance &&
                   game.journeyText.text == label,
                   "Neon distance countdown remains frozen during resume countdown");
            for (int i = 0; i < 260; i++) game.Advance(1f / 120);
            game.SendMessage("UpdateUI");
            Expect(game.Run.Phase == RunPhase.Running && game.Run.Distance > distance &&
                   game.journeyText.text != label,
                   "Neon distance countdown advances after running resumes");
            game.Run.Distance = distance;
            game.presentation.Sync(game.Run);
            game.SyncGhostAfterPresentation();
            game.SendMessage("UpdateUI");
        }
        static void Complete(bool success,string error){bool polish=SessionState.GetBool("MetroDrift.QA.PolishOnly",false),highlights=SessionState.GetBool("MetroDrift.QA.HighlightsOnly",false);SessionState.SetBool(Key,false);SessionState.SetBool("MetroDrift.QA.PolishOnly",false);SessionState.SetBool("MetroDrift.QA.HighlightsOnly",false);EditorApplication.update-=Tick;Application.logMessageReceived-=Log;if(error!=null)errors.Add(error);Write(highlights?"highlights-play":polish?"polish-play":"play",success&&errors.Count==0);EditorApplication.Exit(success&&errors.Count==0?0:1);}
        static void Write(string mode,bool success){Directory.CreateDirectory(PathRoot);File.WriteAllText(System.IO.Path.Combine(PathRoot,mode+"-results.json"),JsonUtility.ToJson(new Report{unityVersion=Application.unityVersion,mode=mode,utc=DateTime.UtcNow.ToString("o"),success=success,checks=checks.ToArray(),errors=errors.ToArray()},true));}
    }
}
