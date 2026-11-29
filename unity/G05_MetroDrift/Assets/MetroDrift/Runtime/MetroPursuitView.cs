using UnityEngine;
namespace MetroDrift
{
    public sealed class MetroPursuitView:MonoBehaviour
    {
        public Transform Drone;
        public Transform[] Rotors=System.Array.Empty<Transform>();
        Renderer[] droneRenderers;
        Vector3 authoredScale;
        bool framingInitialized;
        public int ActiveDroneCount=>Drone&&Drone.gameObject.activeSelf?1:0;
        public void Sync(MetroRun run,MetroPresentation view)
        {
            if(!Drone)return;
            bool active=(run.Mode==MetroMode.Career||run.Mode==MetroMode.Endless||run.Mode==MetroMode.Daily)&&run.Phase==RunPhase.Running;
            Drone.gameObject.SetActive(active);if(!active)return;
            float pressure=run.PursuitPressure;
            if(!framingInitialized)
            {
                authoredScale=Drone.localScale;
                droneRenderers=Drone.GetComponentsInChildren<Renderer>(true);
                framingInitialized=true;
            }
            // The physical drone follows the camera's outer corridor. Its old world
            // height crossed the rider's head whenever the board rose onto a rail.
            // Pressure still changes depth, without obscuring the central action.
            var camera=view.followCamera;
            Drone.localScale=authoredScale;
            Drone.position=camera.ViewportToWorldPoint(new Vector3(.13f,.73f,Mathf.Lerp(4.8f,6.2f,pressure)));
            Drone.rotation=Quaternion.Euler(0,0,view.ReducedCameraMotion?0:Mathf.Sin(run.Time*2)*3);
            foreach(var rotor in Rotors)rotor.localRotation=Quaternion.Euler(0,run.Time*1800,0);
            float minX=1,maxX=0,minY=1,maxY=0;
            foreach(var renderer in droneRenderers)
            {
                if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                var bounds=renderer.bounds;
                for(int corner=0;corner<8;corner++)
                {
                    var point=camera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,
                        new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));
                    minX=Mathf.Min(minX,point.x);maxX=Mathf.Max(maxX,point.x);
                    minY=Mathf.Min(minY,point.y);maxY=Mathf.Max(maxY,point.y);
                }
            }
            float fit=Mathf.Min(1,Mathf.Min(.18f/Mathf.Max(.001f,maxX-minX),.10f/Mathf.Max(.001f,maxY-minY)));
            Drone.localScale=authoredScale*fit;
        }
    }
}
