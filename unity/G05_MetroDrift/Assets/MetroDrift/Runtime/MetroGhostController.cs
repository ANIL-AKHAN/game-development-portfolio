using System;
using System.IO;
using UnityEngine;

namespace MetroDrift
{
    // Personal replay recording follows live presentation and never drives rules.
    public sealed class MetroGhostController:MonoBehaviour
    {
        public MetroGhostView Template;
        public MetroGhostData Recording {get;private set;}
        public MetroGhostData Reference {get;private set;}
        public MetroGhostView LiveView=>live;
        public string Status {get;private set;}="";
        public int ScoreDelta {get;private set;}
        public bool ComparisonAvailable {get;private set;}
        public bool SavedNewBest {get;private set;}
        public bool UsesTestStore=>explicitQaStore;
        MetroGhostStore store,historicalStore,transferStore;MetroRun run;MetroPresentation presentation;MetroGhostView live;
        Transform[] bones;bool explicitQaStore,runQaRequested,finished,stopped;int lastExtra;
        readonly MetroGhostCosmeticMeshCache cosmeticMesh=new MetroGhostCosmeticMeshCache();
        float lastSample=-100;
        public string StoreDirectoryPath=>store?.DirectoryPath??"";
        public void ConfigureDirectory(string profileDirectory,bool isExplicitQaDirectory=false)
        {
            historicalStore=string.IsNullOrWhiteSpace(profileDirectory)?null:MetroGhostStore.ForCurrentContent(profileDirectory);
            transferStore=string.IsNullOrWhiteSpace(profileDirectory)?null:MetroGhostStore.ForRouteRevision(profileDirectory,MetroTransferChunks.Revision);
            store=historicalStore;explicitQaStore=isExplicitQaDirectory;
        }
        MetroGhostStore StoreForRevision(int revision)
        {
            if(revision<1||revision>MetroTransferChunks.Revision)throw new ArgumentOutOfRangeException(nameof(revision));
            return revision==MetroTransferChunks.Revision?transferStore:historicalStore;
        }
        public MetroGhostData LoadReference(MetroMode mode,int career,bool qaMode=false,int routeRevision=0)
        {
            if((mode!=MetroMode.Career&&mode!=MetroMode.Endless)||!CanAccessDisk(qaMode))return null;
            int revision=routeRevision==0?(mode==MetroMode.Endless?MetroTransferChunks.Revision:MetroCityChunks.Revision):routeRevision;
            return StoreForRevision(revision)?.Load(mode,career);
        }
        bool CanAccessDisk(bool qaRequested)
        {var game=GetComponent<MetroGame>();return store!=null&&(explicitQaStore||!qaRequested&&(!game||!game.QaMode));}
        public void Begin(MetroRun value,MetroPresentation view,MetroGhostData reference=null,bool qaMode=false)
        {
            Detach();run=value;presentation=view;Recording=Reference=null;lastSample=-100;lastExtra=0;finished=stopped=false;SavedNewBest=false;
            Status="";ComparisonAvailable=false;runQaRequested=qaMode;
            if(live)live.gameObject.SetActive(false);
            if(run==null||(run.Mode!=MetroMode.Career&&run.Mode!=MetroMode.Endless)||!Template)return;
            store=StoreForRevision(run.Definition.RouteRevision);
            var skin=FindSkin(view);if(!skin||skin.bones.Length!=13){Status="Rekor izi rig uyumsuz";return;}
            bones=skin.bones;
            var names=new string[bones.Length];for(int n=0;n<bones.Length;n++)names[n]=bones[n].name;
            string fingerprint=MetroGhostFingerprint.Build(run,view,skin);
            Recording=new MetroGhostData{DefinitionId=run.Definition.Id,Fingerprint=fingerprint,Compatibility=MetroGhostFingerprint.BuildCompatibility(run,view,skin),Mode=run.Mode,CareerIndex=run.Definition.CareerIndex,Seed=run.Definition.Seed,BoneNames=names};
            if(reference!=null&&reference.Fingerprint==fingerprint&&reference.Seed==run.Definition.Seed&&reference.DefinitionId==run.Definition.Id&&SameBones(names,reference.BoneNames))Reference=reference;
            else if(reference!=null)Status="Rekor izi bu sürümle uyumsuz";
            run.EventRaised+=OnRunEvent;
            if(!live){live=Instantiate(Template,presentation.transform);live.name="Personal record ghost";}
            cosmeticMesh.Apply(presentation,skin,live,Recording.Compatibility);
            live.gameObject.SetActive(false);
        }
        static bool SameBones(string[] a,string[] b)
        {if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;return true;}
        public static SkinnedMeshRenderer FindSkin(MetroPresentation view)
        {foreach(var skin in view.body.GetComponentsInChildren<SkinnedMeshRenderer>(true))if(skin.bones.Length==13&&VisibleSourceRenderer(skin,view.body))return skin;return null;}
        public static bool VisibleSourceRenderer(Renderer renderer,Transform scope)
        {
            if(!renderer||!renderer.enabled||!scope||renderer.transform!=scope&&!renderer.transform.IsChildOf(scope))return false;
            for(var current=renderer.transform;current;current=current.parent)
            {if(!current.gameObject.activeSelf)return false;if(current==scope)return true;}
            return false;
        }
        void OnRunEvent(MetroRunEvent value){RecordScore();}
        void RecordScore()
        {
            if(Recording==null||stopped)return;
            int extra=Math.Max(0,run.Score-Mathf.FloorToInt(run.Distance));if(extra==lastExtra)return;
            if(run.Time>MetroGhostData.MaxSeconds||Recording.Scores.Count>=MetroGhostData.MaxEvents){StopAtLimit();return;}
            Recording.Scores.Add(new MetroGhostScore(run.Distance,extra));lastExtra=extra;
        }
        void StopAtLimit(){stopped=true;Recording.Truncated=true;Status="Rekor izi sınırlı · ilk600s /4096 skor olayı";}
        public void SyncAfterPresentation()
        {
            if(run==null||Recording==null)return;
            RecordScore();
            if(!finished&&!stopped&&run.Time>MetroGhostData.MaxSeconds)StopAtLimit();
            bool finalPose=run.Phase==RunPhase.Result&&!finished;
            if(!finished&&!stopped&&(finalPose||run.Time>=lastSample+MetroGhostData.SampleInterval-.00001f))
            {
                bool replaceFinal=finalPose&&Recording.Frames.Count>0&&run.Time<lastSample+MetroGhostData.SampleInterval-.00001f;
                if(Recording.Frames.Count>=MetroGhostData.MaxFrames&&!replaceFinal)StopAtLimit();
                else
                {
                    var frame=new MetroGhostFrame{Time=run.Time,Distance=run.Distance,X=run.X,Y=run.Y,Path=run.ActiveBranchPath,BranchChunk=run.ActiveBranchChunk,
                        Rider=new MetroGhostTransform(presentation.rider),Body=new MetroGhostTransform(presentation.body),Board=new MetroGhostTransform(presentation.board),Bones=new MetroGhostTransform[bones.Length]};
                    for(int i=0;i<bones.Length;i++)frame.Bones[i]=new MetroGhostTransform(bones[i]);
                    // Replace the last periodic pose for a sub-interval final frame;
                    // retain the <=8Hz budget without losing the actual collision pose.
                    if(replaceFinal)Recording.Frames[Recording.Frames.Count-1]=frame;
                    else Recording.Frames.Add(frame);
                    lastSample=run.Time;
                }
            }
            ComparisonAvailable=Reference!=null&&Reference.Frames.Count>0&&run.Distance<=Reference.Frames[Reference.Frames.Count-1].Distance+.01f;
            if(ComparisonAvailable)ScoreDelta=run.Score-Reference.ScoreAtDistance(run.Distance);
            if(live)live.Show(Reference,run,presentation);
            if(run.Phase==RunPhase.Result&&!finished)CompleteAfterPresentation();
        }
        public void CompleteAfterPresentation()
        {
            if(finished||Recording==null||run==null||run.Phase!=RunPhase.Result)return;
            finished=true;RecordScore();Recording.FinalDistance=run.Distance;Recording.FinalScore=run.Score;Recording.Won=run.Won;
            if(run.Distance<5){Status="Rekor izi için en az5m ilerle";return;}
            if(Recording.Frames.Count==0){Status="Rekor izi için poz örneği yok";return;}
            if(CanAccessDisk(runQaRequested))try{SavedNewBest=store.SaveBest(Recording);}catch(Exception e)when(e is IOException||e is InvalidDataException||e is UnauthorizedAccessException||e is ArgumentException){Status="Rekor izi kaydedilemedi";}
        }
        void Detach(){if(run!=null)run.EventRaised-=OnRunEvent;}
        void OnDestroy(){Detach();cosmeticMesh.Dispose();}
    }
}
