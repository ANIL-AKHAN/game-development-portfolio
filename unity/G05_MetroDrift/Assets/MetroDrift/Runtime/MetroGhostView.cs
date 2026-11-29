using UnityEngine;
namespace MetroDrift
{
    public sealed class MetroGhostView:MonoBehaviour
    {
        public Transform Rider,Body,Board;
        public Transform[] Bones;
        public SkinnedMeshRenderer Skin;
        public MeshRenderer BoardRenderer;
        public bool OverlappingPlayer {get;private set;}
        public void Show(MetroGhostData data,MetroRun run,MetroPresentation view)
        {
            OverlappingPlayer=false;
            if(data==null||data.Frames.Count==0||run.Time<data.Frames[0].Time-.001f||run.Time>data.Frames[data.Frames.Count-1].Time+.001f||run.Phase==RunPhase.Ready)
            {gameObject.SetActive(false);return;}
            int index=data.FrameAt(run.Time);var a=data.Frames[index];var b=data.Frames[Mathf.Min(index+1,data.Frames.Count-1)];
            float t=b.Time>a.Time?Mathf.Clamp01((run.Time-a.Time)/(b.Time-a.Time)):0;
            // Never morph across two paths; wait for the next compatible recorded sample.
            bool samePath=a.Path==run.ActiveBranchPath&&(a.Path==0||a.BranchChunk==run.ActiveBranchChunk);
            if(!samePath||b.Path!=a.Path&&t>.001f){gameObject.SetActive(false);return;}
            float ghostDistance=Mathf.Lerp(a.Distance,b.Distance,t);
            OverlappingPlayer=Mathf.Abs(Mathf.Lerp(a.X,b.X,t)-run.X)<.30f&&Mathf.Abs(Mathf.Lerp(a.Y,b.Y,t)-run.Y)<.25f&&Mathf.Abs(ghostDistance-run.Distance)<.8f;
            if(OverlappingPlayer){gameObject.SetActive(false);return;}
            gameObject.SetActive(true);
            transform.localPosition=new Vector3(0,0,(ghostDistance-run.Distance)*view.distanceScale);transform.localRotation=Quaternion.identity;
            MetroGhostTransform.Lerp(a.Rider,b.Rider,t).Apply(Rider);MetroGhostTransform.Lerp(a.Body,b.Body,t).Apply(Body);MetroGhostTransform.Lerp(a.Board,b.Board,t).Apply(Board);
            for(int i=0;i<Bones.Length;i++)MetroGhostTransform.Lerp(a.Bones[i],b.Bones[i],t).Apply(Bones[i]);
        }
    }
}
