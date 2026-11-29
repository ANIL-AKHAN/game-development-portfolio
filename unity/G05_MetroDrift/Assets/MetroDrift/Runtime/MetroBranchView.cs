using UnityEngine;
namespace MetroDrift
{
    public sealed class MetroBranchView:MonoBehaviour
    {
        public Transform DecisionMarker;
        public void Sync(MetroRun run,RouteItem item)
        {
            if(DecisionMarker)DecisionMarker.gameObject.SetActive(run.Distance<=item.z+1);
        }
    }
}
