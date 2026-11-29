using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernStadium3D
    {
        private bool lastRolePassGroup;
        private bool RolePassGroup => match!=null&&match.OnPitch&&match.ActiveRole!=ModernMatchRole.None&&
            (match.Phase==ModernPhase.ReturnPass||match.PassSelected&&(match.Phase==ModernPhase.Aim||match.Phase==ModernPhase.Contact||match.Phase==ModernPhase.Kick||match.Phase==ModernPhase.Flight));

        // Retain the player's shot composition. A wide pass gets just enough
        // extra distance to fit both complete actors, the real ball and goal.
        private float RolePassRetreat(Vector3 eye,Quaternion rotation)
        {
            Quaternion inverse=Quaternion.Inverse(rotation);
            float vertical=Mathf.Tan(36*Mathf.Deg2Rad)*.88f;
            float horizontal=vertical*Mathf.Max(.1f,SceneCamera.aspect),retreat=0;
            for(int actor=0;actor<2;actor++)
            {
                Bounds bounds=actors[actor].PresentationBounds;
                for(int i=0;i<8;i++)
                {
                    Vector3 point=new Vector3((i&1)==0?bounds.min.x:bounds.max.x,(i&2)==0?bounds.min.y:bounds.max.y,(i&4)==0?bounds.min.z:bounds.max.z);
                    IncludeRolePoint(sceneRoot.InverseTransformPoint(point),eye,inverse,horizontal,vertical,ref retreat);
                }
            }
            for(int i=0;i<4;i++)IncludeRolePoint(new Vector3((float)ModernMatch.GoalHalfWidth*WorldWidthScale*((i&1)==0?-1:1),(i&2)==0?0:(float)ModernMatch.GoalHeight*WorldHeightScale,WorldDepthScale),eye,inverse,horizontal,vertical,ref retreat);
            for(int i=0;i<8;i++)IncludeRolePoint(Ball.localPosition+new Vector3((i&1)==0?-BallRadius:BallRadius,(i&2)==0?-BallRadius:BallRadius,(i&4)==0?-BallRadius:BallRadius),eye,inverse,horizontal,vertical,ref retreat);
            return Mathf.Max(0,retreat);
        }
        private static void IncludeRolePoint(Vector3 point,Vector3 eye,Quaternion inverse,float horizontal,float vertical,ref float retreat)
        {
            Vector3 local=inverse*(point-eye);
            retreat=Mathf.Max(retreat,Mathf.Max(Mathf.Abs(local.x)/horizontal-local.z,Mathf.Max(Mathf.Abs(local.y)/vertical-local.z,.08f-local.z)));
        }
    }
}
