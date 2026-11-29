using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03BRebuildChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static readonly List<Framing> framing=new List<Framing>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static void Check(bool ok,string label){if(!ok)throw new Exception("B rebuild: "+label);checks.Add(label);}
        public static void Run(ModernApplication app)
        {
            checks.Clear();framing.Clear();ArtEvidence(app);RigEvidence(app);KeeperAnchorsEvidence(app);FramingEvidence(app);
            File.WriteAllText(Path.Combine(Root,"Tools/b-rebuild-acceptance.json"),JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),framing=framing.ToArray(),scope="Unity source/skin deformation/input/framing evidence. Visual approval is a separate comparison with selected B."},true));
        }
        private static void Prepare(ModernApplication app)
        {Canvas.ForceUpdateCanvases();foreach(var p in app.GetComponentsInChildren<ModernPitch>())p.Prepare3D();}
        private static void ArtEvidence(ModernApplication app)
        {
            app.SetFixture(new ModernMatch(new ModernProfile{coins=1500,followers=1500}),"Kariyer");Prepare(app);
            Check(app.Pitch==null,"Career is the selected cinematic layout rather than a miniature pitch preview");
            var portrait=app.GetComponentInChildren<ModernPortrait>();portrait.Prepare3D();
            Check(portrait.UsesCanonicalRig&&portrait.mainTexture is RenderTexture,"Career portrait renders the same actual skinned rig as the field");
            bool bound=false;
            foreach(var art in app.GetComponentsInChildren<ModernArtwork>())
            {
                Check(art.GetComponent<CanvasRenderer>()&&art.HasArtwork,"Visible UI artwork is bound to an actual image and CanvasRenderer");
                if(art is ModernPortrait&&art.mainTexture is RenderTexture)bound=true;
            }
            Check(bound,"Career uses a canonical live rig portrait rather than a different illustrated player");
            foreach(var text in app.GetComponentsInChildren<Text>())if(text.isActiveAndEnabled&&!string.IsNullOrEmpty(text.text))
                Check(text.font&&text.font.name.IndexOf("Barlow",StringComparison.OrdinalIgnoreCase)>=0,"Authored font renders career text: "+text.text.Replace("\n"," / "));
            var variants=new HashSet<Color>();
            for(int i=0;i<5;i++){portrait.Outfit=i;portrait.Prepare3D();Check(portrait.UsesCanonicalRig&&portrait.Actor.ShirtNumber==app.Match.Profile.shirtNumber,"Outfit keeps the actual player and shirt number "+i);variants.Add(ModernFootballer3D.ShirtColor(i));}
            Check(variants.Count==5,"Five outfit palettes remain distinct on the shared actual player");
            foreach(var name in new[]{"social","coach","tunnel","crowd","grass"})
            {var t=Resources.Load<Texture2D>("G03ProArt/"+name);Check(t&&Mathf.Max(t.width,t.height)>=1024,"Production artwork loaded: "+name);}
        }
        private static ModernMatch Fixture(ModernScenario definition,int side)
        {
            var m=new ModernMatch(new ModernProfile{chemistry=65});Check(m.StartFixture(new ScenarioFixture{Id=definition.Id,Version=definition.Version,Seed=2,Weather=WeatherKind.Rain}),"Scenario starts for real camera/rig proof: "+definition.Id+" "+side);
            if(!definition.IsDefense){m.Advance(1.6);Check(m.FirstTouch(side*.2),"Legal first control direction "+definition.Id+" "+side);m.Advance(.16);}
            m.Paused=true;return m;
        }
        private static void RigEvidence(ModernApplication app)
        {
            var m=Fixture(ModernScenarioCatalog.All[0],1);app.SetFixture(m);Prepare(app);var s=app.Pitch.Stadium;
            Check(s.ActorCount==5,"The live field contains five actual football actors");
            var clips=Resources.LoadAll<AnimationClip>("G03ProModel/Footballer");bool walk=false,run=false;
            foreach(var c in clips){if(c.name.ToLowerInvariant().Contains("walk"))walk=c.legacy&&c.length>.3f;if(c.name.ToLowerInvariant().Contains("run"))run=c.legacy&&c.length>.3f;}
            Check(walk&&run,"Imported skinned model carries real walk and run clips");
            foreach(var actor in s.GetComponentsInChildren<ModernFootballer3D>())
            {Check(actor.UsesSkinnedHuman&&actor.SourceBoneCount>=20,"Live actor uses the detailed deformable human rig: "+actor.name);}
            var player=s.Player;SkinnedMeshRenderer main=null;
            foreach(var r in player.GetComponentsInChildren<SkinnedMeshRenderer>())if(main==null||r.sharedMesh.vertexCount>main.sharedMesh.vertexCount)main=r;
            Check(main&&main.sharedMesh.vertexCount>10000,"Foreground athlete is a detailed skinned mesh rather than compound primitives");
            bool pbr=false;
            foreach(var material in main.sharedMaterials)
            {
                var a=material.mainTexture as Texture2D;var n=material.GetTexture("_BumpMap") as Texture2D;
                if(a&&n&&a.width>=1024&&n.width>=1024)pbr=true;
                if(material.name.IndexOf("Real Skin",StringComparison.OrdinalIgnoreCase)>=0)
                    Check(a==Resources.Load<Texture2D>("G03ProModel/BaseColor"),"Natural skin/hair uses the original human albedo, not garment recolor patches");
            }
            Check(pbr,"The actual field player has high resolution albedo and normal maps");
            string snapshot=JsonUtility.ToJson(m.Capture());double time=m.Time,motion=m.MotionTime;
            player.Pose(.11f,new Vector2(0,.55f),0,0,0,1,0);var a1=BakedWorld(main);
            player.Pose(.38f,new Vector2(0,.55f),0,0,0,1,0);var a2=BakedWorld(main);
            player.Pose(.61f,new Vector2(0,.55f),0,0,0,1,0);var a3=BakedWorld(main);
            Check(Deformation(a1,a2)>.01f&&Deformation(a2,a3)>.01f,"Imported run visibly deforms skin at three nonaliased times");
            player.Pose(.2f,Vector2.zero,.12f,0,0,1,0);var prepare=BakedWorld(main);
            player.Pose(.3f,Vector2.zero,.48f,0,0,1,0);var contact=BakedWorld(main);
            player.Pose(.4f,Vector2.zero,.86f,0,0,1,0);var follow=BakedWorld(main);
            Check(Deformation(prepare,contact)>.02f&&Deformation(contact,follow)>.02f,"Preparation, contact and follow-through deform the real footballer's skin");
            Check(JsonUtility.ToJson(m.Capture())==snapshot&&m.Time==time&&m.MotionTime==motion,"Skeletal presentation does not rewrite the match or physics clocks");
            s.RenderFrame(2,false);
        }
        private static Vector3[] BakedWorld(SkinnedMeshRenderer r)
        {var mesh=new Mesh();r.BakeMesh(mesh);var v=mesh.vertices;for(int i=0;i<v.Length;i++)v[i]=r.transform.TransformPoint(v[i]);UnityEngine.Object.DestroyImmediate(mesh);return v;}
        private static float Deformation(Vector3[] a,Vector3[] b)
        {float value=0;for(int i=0;i<a.Length;i+=Mathf.Max(1,a.Length/2000))value=Mathf.Max(value,Vector3.Distance(a[i],b[i]));return value;}
        private static void KeeperAnchorsEvidence(ModernApplication app)
        {
            var m=new ModernMatch();m.Start();m.Advance(1.6);m.FirstTouch(0);m.Advance(.16);app.SetFixture(m);Prepare(app);
            Check(m.Fire(0,.23)&&m.Strike(0,0),"Keeper anchor regression uses a legal centre shot");
            var s=app.Pitch.Stadium;float worst=0;int samples=0;
            while(m.Phase!=ModernPhase.Result&&samples<180)
            {
                m.Advance(.04);s.RenderFrame((float)m.MotionTime,false);
                worst=Mathf.Min(worst,KeeperFloorClearance(s));samples++;
            }
            Check(m.Phase==ModernPhase.Result&&m.Result.StartsWith("KURTARIŞ",StringComparison.Ordinal),"Keeper anchor regression reaches an actual physical save");
            Check(worst>=-.025f,"Actual skinned keeper vertices stay above turf during flight/dive: "+worst);
            m.Paused=true;app.Render();app.Pitch.VisualTime=20;s.RenderFrame(20,false);
            string snapshot=JsonUtility.ToJson(m.Capture());
            foreach(float elapsed in new[]{0f,.5f,1.4f})
            {
                app.Pitch.VisualTime=20+elapsed;Prepare(app);s.RenderFrame(20+elapsed,false);
                Check(KeeperFloorClearance(s)>=-.025f,"Actual skinned keeper stays above turf during catch/recovery "+elapsed);
                Transform left=null,right=null;
                foreach(var bone in s.Keeper.GetComponentsInChildren<Transform>())
                {if(bone.name=="LeftHand")left=bone;if(bone.name=="RightHand")right=bone;}
                Check(left&&right,"Catch uses the actual left and right hand bones "+elapsed);
                var palms=(left.position+right.position)*.5f;
                Check(Vector3.Distance(s.Ball.position,palms)<.21f,"Saved ball is within a palm/ball radius of both real hands "+elapsed);
                Check(Vector3.Distance(left.position,right.position)<.45f,"Both hands close around the saved ball "+elapsed);
                var head=s.SceneCamera.WorldToViewportPoint(s.Keeper.Head.position);
                Check(head.z>0&&head.y>.05f&&head.y<.95f,"Saved keeper remains in the actual camera viewport "+elapsed);
                Check(s.Keeper.Head.position.y-s.ModelToWorld(0,1).y<2.8f,"Floor constraint does not launch the keeper above the pitch "+elapsed);
                G03ClubChecks.Capture(app,"b-keeper-anchored-"+Mathf.RoundToInt(elapsed*100),430,860,false,Check);
            }
            Check(JsonUtility.ToJson(m.Capture())==snapshot,"Catch/recovery presentation preserves the resolved physical match");
            foreach(double side in new[]{-.05,.05})
            {
                var shot=new ModernMatch();shot.Start();shot.Advance(1.6);shot.FirstTouch(.1);shot.Advance(.16);
                app.SetFixture(shot);Prepare(app);var field=app.Pitch.Stadium;
                Check(shot.Fire(side,.22)&&shot.Strike(0,-.35),"Angled keeper floor regression uses legal shot "+side);
                float lowest=0;int count=0;
                while(shot.Phase!=ModernPhase.Result&&count++<180)
                {shot.Advance(.04);field.RenderFrame((float)shot.MotionTime,false);lowest=Mathf.Min(lowest,KeeperFloorClearance(field));}
                Check(shot.Phase==ModernPhase.Result&&lowest>=-.025f,"Skinned diving keeper stays above turf for angled shot "+side+": "+lowest);
                shot.Paused=true;app.Render();G03ClubChecks.Capture(app,"b-keeper-angle-"+(side<0?"left":"right"),430,860,false,Check);
            }
        }
        private static float KeeperFloorClearance(ModernStadium3D s)
        {
            float floor=s.ModelToWorld(0,1).y,min=float.PositiveInfinity;
            foreach(var renderer in s.Keeper.GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach(var vertex in BakedWorld(renderer))min=Mathf.Min(min,vertex.y-floor);
            return min;
        }
        public static void DebugKeeper(ModernApplication app)
        {
            var rows=new List<string>();
            foreach(double aim in new[]{0.0,-.05,.05})
            {
                var m=new ModernMatch();m.Start();m.Advance(1.6);m.FirstTouch(.1);m.Advance(.16);app.SetFixture(m);Prepare(app);var s=app.Pitch.Stadium;
                Action<string> sample=name=>
                {
                    G03ClubChecks.Capture(app,"debug-keeper-"+aim+"-"+name,430,860,false,(ok,label)=>{});
                    var k=s.Keeper;rows.Add(name+" aim="+aim+" phase="+m.Phase+" root="+k.Root.position+" body="+k.Body.position+" head="+k.Head.position+" palm="+k.HeldBallAnchor+" headViewport="+s.SceneCamera.WorldToViewportPoint(k.Head.position)+" floor="+s.ModelToWorld(0,1).y+" skinmin="+KeeperFloorClearance(s));
                    foreach(var r in k.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {var verts=BakedWorld(r);Vector3 min=Vector3.one*float.PositiveInfinity,max=Vector3.one*float.NegativeInfinity;foreach(var v in verts){min=Vector3.Min(min,v);max=Vector3.Max(max,v);}rows.Add(r.name+" lossy="+r.transform.lossyScale+" bakedMin="+min+" bakedMax="+max+" rendererBounds="+r.bounds+" localBounds="+r.localBounds);}
                };
                sample("aim");m.Fire(aim,.22);m.Strike(0,-.35);
                foreach(float t in new[]{.3f,.5f,.25f}){m.Advance(t);app.Render();sample("time-"+m.Time);}
                m.Advance(5);app.Render();sample("result");
            }
            File.WriteAllLines(Path.Combine(Root,"Tools/b-keeper-diagnostic.txt"),rows);
        }
        private static void FramingEvidence(ModernApplication app)
        {
            foreach(var definition in ModernScenarioCatalog.All)
            foreach(int side in definition.IsDefense?new[]{0}:new[]{-1,1})
            {
                var m=Fixture(definition,side);app.SetFixture(m);Prepare(app);
                G03ClubChecks.Capture(app,"b-framing-"+definition.Id+"-"+side,430,860,false,Check);
                var s=app.Pitch.Stadium;
                var feet=s.SceneCamera.WorldToViewportPoint(s.Player.Root.position);
                var head=s.SceneCamera.WorldToViewportPoint(s.Player.Head.position+s.Player.Root.up*.25f);
                var left=s.WorldToViewport(-ModernMatch.GoalHalfWidth,1,0);var right=s.WorldToViewport(ModernMatch.GoalHalfWidth,1,0);
                var ball=s.WorldToViewport(m.BallX,m.BallZ,m.BallHeight);
                Check(feet.z>0&&head.z>0&&feet.x>=0&&feet.x<=1&&feet.y>=0&&feet.y<=1&&head.x>=0&&head.x<=1&&head.y>=0&&head.y<=1,"Player head and feet are visible: "+definition.Id+" "+side);
                if(!definition.IsDefense)Check(ball.x>.02f&&ball.x<.98f&&ball.y>.02f&&ball.y<.98f,"Controlled ball remains reachable onscreen: "+definition.Id+" "+side);
                framing.Add(new Framing{scenario=definition.Id,side=side,playerHeight01=Mathf.Abs(head.y-feet.y),goalWidth01=right.x-left.x,fov=s.SceneCamera.fieldOfView,renderWidth=s.TargetTexture.width,renderHeight=s.TargetTexture.height});
            }
            Check(framing.Count==22,"All twenty two direction/defense camera cases have measured composition evidence");
        }
        [Serializable]private sealed class Framing{public string scenario;public int side,renderWidth,renderHeight;public float playerHeight01,goalWidth01,fov;}
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks;public Framing[] framing;}
    }
}
