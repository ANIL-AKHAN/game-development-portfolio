using UnityEngine;

namespace MetroDrift
{
    // Template component cached once by its pool Binding, never a scene search.
    public sealed class MetroDynamicView : MonoBehaviour
    {
        public Transform Panel,WarningMarker;
        public float BaseHeight,BaseLength;
        public Transform[] Wheels=System.Array.Empty<Transform>();
        public void Sync(MetroRun run,RouteItem item,MetroPresentation view)
        {
            var pose=MetroDynamicCatalog.Pose(run,item,run.Time);
            transform.position=new Vector3(pose.X*view.laneWidth,0,(pose.Z-run.Distance)*view.distanceScale);
            transform.localScale=new Vector3(1,BaseHeight>0?pose.Height/BaseHeight:1,BaseLength>0?pose.Length/BaseLength:1);transform.localRotation=Quaternion.identity;
            if(Panel)Panel.localPosition=new Vector3(0,pose.Bottom*view.heightScale,0);
            if(WarningMarker)WarningMarker.gameObject.SetActive(MetroDynamicCatalog.WarningVisible(run,item,run.Time));
            foreach(var wheel in Wheels)if(wheel)wheel.localRotation=Quaternion.AngleAxis(run.Time*180,Vector3.right)*Quaternion.Euler(0,0,90);
        }
    }
}
