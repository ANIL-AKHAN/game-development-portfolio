using UnityEngine;
namespace MetroDrift
{
    public partial class MetroGame
    {
        MetroGhostController ghostController;
        float duelBlend,duelAimX,duelDistance,duelPreviousTime;
        public MetroGhostController Ghost
        {get{if(!ghostController)ghostController=GetComponent<MetroGhostController>();return ghostController;}}
        void BeginGhost()
        {
            duelBlend=0;duelPreviousTime=Run.Time;
            BeginHighlights();
            var reference=Product?Product.ConsumeGhostReference():null;
            if(Ghost)Ghost.Begin(Run,presentation,reference,QaMode);
        }
        public void SyncGhostAfterPresentation()
        {
            if(Highlights)Highlights.SyncAfterPresentation();
            if(!Ghost)return;
            Ghost.SyncAfterPresentation();
            float elapsed=Mathf.Clamp(Run.Time-duelPreviousTime,0,.1f);duelPreviousTime=Run.Time;
            var reference=Ghost.LiveView;var camera=presentation.followCamera;
            bool visible=Ghost.Reference!=null&&reference&&reference.gameObject.activeInHierarchy;
            if(visible)
            {
                duelBlend=1;duelAimX=(presentation.rider.position.x+reference.Rider.position.x)*.5f;
                float halfSpan=Mathf.Abs(presentation.rider.position.x-reference.Rider.position.x)*.5f+.95f;
                float halfFrustum=Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f)*Mathf.Max(.1f,camera.aspect);
                duelDistance=Mathf.Max(-camera.transform.position.z,halfSpan/halfFrustum);
            }
            else duelBlend=Mathf.MoveTowards(duelBlend,0,elapsed*3);
            if(duelBlend<=0)return;
            var position=camera.transform.position;
            float aimX=Mathf.Lerp(position.x+.12f,duelAimX,duelBlend);
            float distance=Mathf.Lerp(-position.z,duelDistance,duelBlend);
            float aimY=presentation.cameraAimHeight+position.y-presentation.cameraHeight;
            camera.transform.position=new Vector3(aimX-.12f,position.y,-distance);
            camera.transform.LookAt(new Vector3(aimX,aimY,presentation.cameraLookAhead));
        }
    }
}
