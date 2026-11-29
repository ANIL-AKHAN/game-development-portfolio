using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace MetroDrift.Editor
{
    // U6 scene/input callbacks are Editor evidence, not device input.
    public static partial class MetroGhostChecks
    {
        static void SceneCheck(bool ok,string message){if(!ok)throw new InvalidOperationException("Ghost scene: "+message);}
        static void GhostSceneSync(MetroGame game){game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();}
        static void GhostSceneTo(MetroGame game,float distance)
        {
            int guard=120*60;while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<distance&&guard-->0){game.Advance(1f/120);GhostSceneSync(game);}
            SceneCheck(guard>0&&game.Run.Phase==RunPhase.Running,"Actual fixture traversal failed at "+game.Run.Distance+" "+game.Run.Reason);
        }
        static int SceneTriangleCount(Mesh mesh)=>mesh?mesh.triangles.Length:0;
        static void CheckDuelViewport(MetroGame game,MetroGhostView ghost)
        {
            SceneCheck(ghost&&ghost.gameObject.activeInHierarchy,"Duel framing fixture has no visible reference rider");
            var camera=game.presentation.followCamera;int playerCount=0,ghostCount=0;
            float originalAspect=camera.aspect;
            try
            {
            camera.aspect=390f/844f;game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            void Point(Vector3 world,string actor)
            {
                var point=camera.WorldToViewportPoint(world);
                SceneCheck(point.z>0&&point.x>=.01f&&point.x<=.99f&&point.y>=.01f&&point.y<=.99f,"Duel camera clips "+actor+" viewport="+point+" target="+game.Run.Target+" aspect="+camera.aspect);
            }
            foreach(var skin in game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(skin=>MetroGhostController.VisibleSourceRenderer(skin,game.presentation.body)))
                foreach(var world in MetroChecks.SkinnedWorldVertices(skin)){Point(world,"player skin");playerCount++;}
            foreach(var root in new[]{game.presentation.body,game.presentation.board})
                foreach(var filter in root.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),root)))
                    foreach(var vertex in filter.sharedMesh.vertices){Point(filter.transform.TransformPoint(vertex),"player clothing/board");playerCount++;}
            foreach(var world in MetroChecks.SkinnedWorldVertices(ghost.Skin)){Point(world,"ghost skin");ghostCount++;}
            var board=ghost.BoardRenderer.GetComponent<MeshFilter>();foreach(var vertex in board.sharedMesh.vertices){Point(board.transform.TransformPoint(vertex),"ghost board");ghostCount++;}
            SceneCheck(playerCount>0&&ghostCount>0,"Duel framing checked no actual rendered vertices");
            }
            finally
            {
                camera.aspect=originalAspect;game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
            }
        }
        static void VerifyGhostRig(MetroGame game)
        {
            var ghost=game.Ghost.Template;SceneCheck(ghost&&ghost.Bones.Length==13&&ghost.Skin.bones.Length==13,"Saved ghost template has no thirteen-bone skin");
            var source=MetroGhostController.FindSkin(game.presentation);
            foreach(var bone in ghost.Bones)SceneCheck(bone&&bone.IsChildOf(ghost.Body)&&!source.bones.Contains(bone),"Ghost aliases a live player bone");
            SceneCheck(ghost.Skin.rootBone&&ghost.Skin.rootBone.IsChildOf(ghost.Body)&&ghost.Skin.sharedMesh.bindposes.Length==13,"Ghost root/bindposes are not private");
            var renderers=ghost.GetComponentsInChildren<Renderer>(true);
            SceneCheck(renderers.Length==2&&ghost.Skin.sharedMesh.subMeshCount==1&&ghost.BoardRenderer.GetComponent<MeshFilter>().sharedMesh.subMeshCount==1,"Ghost renderer/submesh budget differs from skin+board");
            var material=ghost.Skin.sharedMaterial;
            SceneCheck(material&&ghost.BoardRenderer.sharedMaterial==material&&material.shader.name=="MetroDrift/PersonalGhost"&&material.color.a>0&&material.color.a<.5f&&material.renderQueue>=3000,"Ghost has no shared real translucent shader");
            SceneCheck(!source.sharedMaterials.Contains(material),"Ghost modified the player's material");
            SceneCheck(ghost.GetComponentsInChildren<Collider>(true).Length==0&&ghost.GetComponentsInChildren<Rigidbody>(true).Length==0&&ghost.GetComponentsInChildren<Joint>(true).Length==0&&
                ghost.GetComponentsInChildren<AudioSource>(true).Length==0&&ghost.GetComponentsInChildren<AudioListener>(true).Length==0&&ghost.GetComponentsInChildren<Animator>(true).Length==0&&
                ghost.GetComponentsInChildren<Animation>(true).Length==0&&ghost.GetComponentsInChildren<Light>(true).Length==0&&ghost.GetComponentsInChildren<MonoBehaviour>(true).All(component=>component==ghost),"Ghost copied gameplay/audio/physics behaviours");
            int triangles=game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(skin=>MetroGhostController.VisibleSourceRenderer(skin,game.presentation.body)).Sum(skin=>SceneTriangleCount(skin.sharedMesh))+
                game.presentation.body.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),game.presentation.body)).Sum(filter=>SceneTriangleCount(filter.sharedMesh));
            int boardTriangles=game.presentation.board.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),game.presentation.board)).Sum(filter=>SceneTriangleCount(filter.sharedMesh));
            int boardVertices=game.presentation.board.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),game.presentation.board)).Sum(filter=>filter.sharedMesh.vertexCount);
            SceneCheck(ghost.BoardRenderer.GetComponent<MeshFilter>().sharedMesh.vertexCount==boardVertices,"Ghost board duplicated visible source vertices while merging submeshes");
            SceneCheck(SceneTriangleCount(ghost.Skin.sharedMesh)==triangles&&SceneTriangleCount(ghost.BoardRenderer.GetComponent<MeshFilter>().sharedMesh)==boardTriangles,
                "Ghost omitted source clothing/accessory/board submesh triangles");
            VerifyGhostPosedGeometry(game,ghost,source);
        }
        static void VerifyGhostPosedGeometry(MetroGame game,MetroGhostView template,SkinnedMeshRenderer primary)
        {
            var clone=UnityEngine.Object.Instantiate(template);var expected=new List<Vector3>();
            try
            {
                new MetroGhostTransform(game.presentation.rider).Apply(clone.Rider);new MetroGhostTransform(game.presentation.body).Apply(clone.Body);new MetroGhostTransform(game.presentation.board).Apply(clone.Board);
                for(int i=0;i<13;i++){SceneCheck(clone.Bones[i].name==primary.bones[i].name,"Ghost bone order differs from source");new MetroGhostTransform(primary.bones[i]).Apply(clone.Bones[i]);}
                foreach(var skin in game.presentation.body.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(skin=>MetroGhostController.VisibleSourceRenderer(skin,game.presentation.body)))
                {
                    var vertices=MetroChecks.SkinnedWorldVertices(skin).ToArray();
                    foreach(int index in skin.sharedMesh.triangles)expected.Add(game.presentation.body.InverseTransformPoint(vertices[index]));
                }
                foreach(var filter in game.presentation.body.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),game.presentation.body)))
                {var vertices=filter.sharedMesh.vertices;foreach(int index in filter.sharedMesh.triangles)expected.Add(game.presentation.body.InverseTransformPoint(filter.transform.TransformPoint(vertices[index])));}
                var actual=MetroChecks.SkinnedWorldVertices(clone.Skin).ToArray();var triangles=clone.Skin.sharedMesh.triangles;SceneCheck(expected.Count==triangles.Length,"Posed ghost lost clothing triangles");
                for(int i=0;i<triangles.Length;i++)SceneCheck(Vector3.Distance(expected[i],clone.Body.InverseTransformPoint(actual[triangles[i]]))<.003f,"Actual posed ghost clothing geometry differs from live source at triangle vertex"+i);
                expected.Clear();
                foreach(var filter in game.presentation.board.GetComponentsInChildren<MeshFilter>(true).Where(filter=>MetroGhostController.VisibleSourceRenderer(filter.GetComponent<Renderer>(),game.presentation.board)))
                {var vertices=filter.sharedMesh.vertices;foreach(int index in filter.sharedMesh.triangles)expected.Add(game.presentation.board.InverseTransformPoint(filter.transform.TransformPoint(vertices[index])));}
                var board=clone.BoardRenderer.GetComponent<MeshFilter>();actual=board.sharedMesh.vertices;triangles=board.sharedMesh.triangles;SceneCheck(expected.Count==triangles.Length,"Ghost board lost source triangles");
                for(int i=0;i<triangles.Length;i++)SceneCheck(Vector3.Distance(expected[i],clone.Board.InverseTransformPoint(board.transform.TransformPoint(actual[triangles[i]])))<.003f,"Actual ghost board geometry differs from approved source");
            }
            finally{UnityEngine.Object.DestroyImmediate(clone.gameObject);}
        }
        public static IEnumerable<string> Scene(MetroGame game,Action<string> capture)
        {
            var results=new List<string>();var product=game.Product;var controller=game.Ghost;SceneCheck(controller,"Actual scene controller is missing");
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-QA-"+Guid.NewGuid().ToString("N"));bool wasQa=game.QaMode;
            try
            {
                game.QaMode=true;product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");
                SceneCheck(controller.UsesTestStore,"Product QA store did not explicitly isolate ghost IO");VerifyGhostRig(game);
                var definition=MetroProductCatalog.Career(game.route,0);
                game.StartProductRun(definition);GhostSceneSync(game);game.EndProductRun();GhostSceneSync(game);
                SceneCheck(!controller.SavedNewBest&&controller.LoadReference(MetroMode.Career,0,true)==null,"Empty0m run saved a new ghost");
                game.StartProductRun(definition);GhostSceneSync(game);GhostSceneTo(game,4);game.EndProductRun();GhostSceneSync(game);
                SceneCheck(!controller.SavedNewBest&&controller.LoadReference(MetroMode.Career,0,true)==null,"Sub5m run bypassed the minimum distance save guard");
                game.StartProductRun(definition);GhostSceneSync(game);GhostSceneTo(game,8);
                game.Pause();int count=controller.Recording.Frames.Count;float time=game.Run.Time;
                for(int i=0;i<120;i++){game.Advance(1f/120);GhostSceneSync(game);}
                SceneCheck(game.Run.Time==time&&controller.Recording.Frames.Count==count,"Paused observer sampled duplicate frames");
                game.Action();for(int i=0;i<365;i++)game.Advance(1f/120);GhostSceneSync(game);
                // Real card checkpoint uses the normal observer with an isolated scene definition.
                var cardDefinition=new MetroRunDefinition("qa-ghost-cards","QA ghost cards",MetroMode.Career,0,0,80,0,Array.Empty<RouteItem>(),new[]{12f});
                game.StartProductRun(cardDefinition);GhostSceneSync(game);while(game.Run.Phase==RunPhase.Running){game.Advance(1f/120);GhostSceneSync(game);}
                SceneCheck(game.Run.Phase==RunPhase.PowerChoice,"Ghost fixture missed actual card checkpoint");count=controller.Recording.Frames.Count;time=game.Run.Time;
                for(int i=0;i<120;i++){game.Advance(1f/120);GhostSceneSync(game);}
                SceneCheck(controller.Recording.Frames.Count==count&&game.Run.Time==time,"Power choice sampled ghost poses while time was frozen");
                game.powerButtons[0].onClick.Invoke();

                game.StartProductRun(definition);GhostSceneSync(game);var expectedScores=new SortedDictionary<float,int>();
                Action<MetroRunEvent> observe=value=>expectedScores[game.Run.Distance]=game.Run.Score;
                game.Run.EventRaised+=observe;GhostSceneTo(game,25);game.Run.EventRaised-=observe;
                int score=game.Run.Score,chipCount=game.Run.Chips;game.EndProductRun();GhostSceneSync(game);
                var recorded=controller.Recording;
                SceneCheck(controller.SavedNewBest&&recorded.Frames.Count>1&&recorded.Scores.Count>0&&recorded.BoneNames.Length==13&&recorded.FinalScore==score,"Actual posed/earned run was not saved");
                var finalFrame=recorded.Frames[recorded.Frames.Count-1];var playerSkin=MetroGhostController.FindSkin(game.presentation);
                for(int i=0;i<13;i++)SceneCheck(Vector3.Distance(finalFrame.Bones[i].Position,playerSkin.bones[i].localPosition)<.0001f&&Quaternion.Angle(finalFrame.Bones[i].Rotation,playerSkin.bones[i].localRotation)<.06f,"Final stored bone pose was sampled before actual presentation");
                foreach(var pair in expectedScores)SceneCheck(recorded.ScoreAtDistance(pair.Key)==pair.Value,"Recorded same-distance score differs from actual run event score");
                SceneCheck(recorded.Frames.Count<=Mathf.CeilToInt(game.Run.Time/MetroGhostData.SampleInterval)+1,"Observer exceeded its real8Hz pose budget");
                var restored=MetroGhostStore.ForCurrentContent(directory).Load(MetroMode.Career,0);
                SceneCheck(restored!=null&&restored.FinalScore==score&&restored.Seed==definition.Seed,"Real ghost file did not survive a fresh store instance");
                int walletAfterRecording=product.Profile.Wallet;
                product.OpenHome();product.HomeGhostButton.onClick.Invoke();
                SceneCheck(product.GhostScreen.activeInHierarchy&&product.GhostRaceButtons[1].interactable,"Real record menu did not expose saved career0");
                capture?.Invoke("u6-record-menu.png");product.GhostRaceButtons[1].onClick.Invoke();GhostSceneSync(game);
                SceneCheck(controller.Reference!=null&&game.Run.Definition.Seed==restored.Seed&&game.Run.Definition.Id==restored.DefinitionId,"Menu race did not restart the stored seed/definition");
                SceneCheck(product.Profile.Wallet==walletAfterRecording,"Opening/restarting a personal record paid duplicate chips");
                GhostSceneTo(game,8);SceneCheck(controller.ComparisonAvailable&&controller.ScoreDelta==game.Run.Score-restored.ScoreAtDistance(game.Run.Distance),"Live score delta estimates pose score instead of exact-distance score");
                var live=game.presentation.GetComponentsInChildren<MetroGhostView>(true).Single(view=>view!=controller.Template);
                SceneCheck(live.OverlappingPlayer&&!live.gameObject.activeSelf,"Coincident replay obscures the actual player");
                SceneCheck(game.Run.Move(1),"Reference race lane separation rejected");GhostSceneTo(game,11);GhostSceneSync(game);
                SceneCheck(live.gameObject.activeInHierarchy,"Separated compatible ghost never became visible");CheckDuelViewport(game,live);game.SendMessage("UpdateUI");capture?.Invoke("u6-personal-ghost.png");
                for(int lane=0;lane>=-1;lane--)
                {
                    SceneCheck(game.Run.Move(-1),"Actual duel left-lane transition was rejected");int guard=120;
                    while(Mathf.Abs(game.Run.X-game.Run.Target)>.001f&&game.Run.Phase==RunPhase.Running&&guard-->0){game.Advance(1f/120);GhostSceneSync(game);}
                    SceneCheck(guard>0&&game.Run.Target==lane,"Actual duel left-lane transition did not settle");
                }
                CheckDuelViewport(game,live);capture?.Invoke("u6-duel-left-lane.png");
                var frame=restored.Frames[restored.FrameAt(game.Run.Time)];int savedPath=frame.Path;long savedChunk=frame.BranchChunk;
                try{frame.Path=2;frame.BranchChunk=99;live.Show(restored,game.Run,game.presentation);SceneCheck(!live.gameObject.activeSelf,"Mismatched branch displayed a misleading avatar");}
                finally{frame.Path=savedPath;frame.BranchChunk=savedChunk;}
                SceneCheck(controller.ScoreDelta==game.Run.Score-restored.ScoreAtDistance(game.Run.Distance),"Hiding branch geometry corrupted honest score comparison");
                controller.Reference.Truncated=true;GhostSceneTo(game,26);game.SendMessage("UpdateUI");
                SceneCheck(!controller.ComparisonAvailable&&!live.gameObject.activeSelf&&product.GhostComparison.text.Contains("KAYIT SINIRINA")&&!product.GhostComparison.text.Contains("SKOR FARKI"),
                    "Past a truncated pose limit, UI invented a live score advantage or avatar");
                controller.Reference.Truncated=false;

                game.StartProductRun(MetroProductCatalog.Endless(game.route,24680));GhostSceneSync(game);GhostSceneTo(game,6);game.EndProductRun();GhostSceneSync(game);
                SceneCheck(controller.SavedNewBest,"Real nondefault-seed Endless run did not save");
                product.OpenHome();product.HomeGhostButton.onClick.Invoke();SceneCheck(product.GhostRaceButtons[0].interactable,"Endless record slot is not available");
                product.GhostRaceButtons[0].onClick.Invoke();GhostSceneSync(game);
                SceneCheck(game.Run.Mode==MetroMode.Endless&&game.Run.Definition.Seed==24680&&controller.Reference!=null,"Actual Endless menu restart discarded the recorded nondefault seed");

                // Observer attached/detached equivalence uses identical real game input.
                int[] attached=null;
                foreach(bool observing in new[]{true,false})
                {
                    game.StartProductRun(definition);if(!observing)controller.Begin(null,game.presentation,null,true);
                    GhostSceneSync(game);GhostSceneTo(game,25);int[] state={game.Run.Score,game.Run.Chips,game.Run.Jumps,game.Run.ShieldBlocks,game.Run.HazardClears};
                    if(attached==null)attached=state;else SceneCheck(attached.SequenceEqual(state),"Ghost observer changed actual gameplay rewards/collisions");
                }
                string blocked=Path.Combine(directory,"blocked-profile");File.WriteAllText(blocked,"not a directory");controller.ConfigureDirectory(blocked,true);
                game.StartProductRun(definition);controller.ConfigureDirectory(blocked,true);GhostSceneSync(game);GhostSceneTo(game,8);game.EndProductRun();GhostSceneSync(game);
                SceneCheck(game.Run.Phase==RunPhase.Result&&!controller.SavedNewBest&&controller.Status.Contains("kaydedilemedi"),"Ghost IO failure crashed/rewarded the actual game instead of reporting a nonfatal save failure");
                string forbidden=Path.Combine(directory,"qa-guard");controller.ConfigureDirectory(forbidden,false);
                game.StartProductRun(definition);controller.ConfigureDirectory(forbidden,false);GhostSceneSync(game);GhostSceneTo(game,8);game.EndProductRun();GhostSceneSync(game);
                SceneCheck(!Directory.Exists(forbidden)&&controller.LoadReference(MetroMode.Career,0,true)==null,"QaMode bypassed explicit test-store disk guard");
                if(Application.isBatchMode)SceneCheck(AudioListener.volume==0,"Ghost observation escaped batch silence");
                results.Add("Real private13-bone translucent ghost preserves source triangles, records bounded poses/exact score events, freezes in pause/cards and restarts from actual menu with saved seed");
                results.Add("Overlapping/other-branch avatars hide honestly; attached/detached observers preserve actual game results; empty runs and failed/unguarded disk writes remain nonfatal (Unity Editor, not device)");
            }
            finally
            {
                game.QaMode=wasQa;product.RestoreDefaultStore();game.StartRun();
                string full=Path.GetFullPath(directory),temp=Path.GetFullPath(Path.GetTempPath()).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
                if(full.StartsWith(temp,StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(full).StartsWith("MetroDrift-QA-",StringComparison.Ordinal)&&Directory.Exists(full))Directory.Delete(full,true);
            }
            return results;
        }
    }
}
