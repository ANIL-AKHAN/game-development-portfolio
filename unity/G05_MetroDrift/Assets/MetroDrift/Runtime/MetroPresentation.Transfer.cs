using UnityEngine;
namespace MetroDrift
{
    // A contact-ready pop, never a free kickflip inside a linked transfer.
    public partial class MetroPresentation
    {
        public float TransferPoseEnvelope {get;private set;}
        void ApplyTransferBoardPose(MetroRun run)
        {
            TransferPoseEnvelope=run.TransferAirborne?Mathf.Sin(Mathf.Clamp01(run.TransferProgress)*Mathf.PI):0;
            if(!run.TransferAirborne)return;
            float amount=TransferPoseEnvelope*(ReducedCameraMotion?.55f:1);
            var weight=body.localPosition;weight.y=bodyRest.y-.025f-.02f*amount;
            weight.z=bodyRest.z-.02f*amount;body.localPosition=weight;
            board.localPosition=boardRest+Vector3.up*(.025f*amount);
            board.localRotation=Quaternion.Euler(-12*amount,run.TransferSourceLane*8*amount,run.TransferSourceLane*4*amount);
        }
        void ApplyTransferUpperPose(MetroRun run)
        {
            if(!run.TransferAirborne)return;
            float amount=TransferPoseEnvelope,side=run.TransferSourceLane;
            if(bones.TryGetValue("Spine",out var spine))spine.localRotation*=Quaternion.Euler(-6*amount,side*10*amount,-side*4*amount);
            if(bones.TryGetValue("Head",out var head))head.localRotation*=Quaternion.Euler(3*amount,-side*5*amount,0);
            if(bones.TryGetValue("UpperArmL",out var left))left.localRotation*=Quaternion.Euler(5*amount,0,-8*amount);
            if(bones.TryGetValue("UpperArmR",out var right))right.localRotation*=Quaternion.Euler(-5*amount,0,8*amount);
        }
    }
}
