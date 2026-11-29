using System;
using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernStadium3D
    {
        private Mesh goalNetMesh;
        private Vector3[] goalNetRest,goalNetWork;
        private bool netDeformed;
        private void UpdateGoalPresentation()
        {
            bool goal=!IsReplayPlaying&&match!=null&&match.Phase==ModernPhase.Result&&match.Result.StartsWith("GOOOL",StringComparison.Ordinal)&&resultElapsed<1.8f;
            if(!goal&&!netDeformed)return;
            if(goalNetRest==null)
            {
                var net=sceneRoot.Find("Tensioned woven goal net");if(!net)return;
                goalNetMesh=net.GetComponent<MeshFilter>().sharedMesh;goalNetRest=goalNetMesh.vertices;goalNetWork=new Vector3[goalNetRest.Length];
                var bounds=goalNetMesh.bounds;bounds.Expand(.7f);goalNetMesh.bounds=bounds;goalNetMesh.MarkDynamic();
            }
            float ripple=goal?Mathf.Sin(resultElapsed*22)*Mathf.Exp(-resultElapsed*3.3f)*.22f:0;
            float impact=(float)(match==null?0:match.BallX)*WorldWidthScale;
            for(int i=0;i<goalNetRest.Length;i++)
            {
                var p=goalNetRest[i];float free=Mathf.Clamp01((p.z-WorldDepthScale)/1.5f);
                p.z+=ripple*free*Mathf.Exp(-Mathf.Abs(p.x-impact)*.45f);goalNetWork[i]=p;
            }
            goalNetMesh.vertices=goalNetWork;netDeformed=goal;
        }
    }
}
