using UnityEngine;

namespace MetroDrift
{
    public sealed class MetroExpansionViews : MonoBehaviour
    {
        public Transform RailTemplate,TrainTemplate,GateTemplate,MovingCartTemplate,DividerTemplate,BranchPlatformTemplate,WallRideTemplate;
        public const float RailHeight=.55f,RailLength=24;
        public Transform Template(ItemKind kind)=>kind==ItemKind.WallRide?WallRideTemplate:kind==ItemKind.GrindRail?RailTemplate:kind==ItemKind.MovingTrain?TrainTemplate:kind==ItemKind.TimedGate?GateTemplate:kind==ItemKind.MovingCart?MovingCartTemplate:kind==ItemKind.BranchDivider?DividerTemplate:null;
        public static int Key(RouteItem item)=>item.templateIndex==MetroBranchCatalog.PlatformTemplateKey?MetroBranchCatalog.PlatformTemplateKey:item.kind>=ItemKind.GrindRail?-(int)item.kind-1:item.templateIndex;
    }
}
