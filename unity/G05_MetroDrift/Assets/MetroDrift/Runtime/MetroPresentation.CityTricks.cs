using UnityEngine;

namespace MetroDrift
{
    // Contextual motion layers on the canonical root and deck before leg IK.
    public partial class MetroPresentation
    {
        float citySlidePose;
        float cityDisplayYaw;
        bool city180PresentationFlight;
        void ApplyCityTrickRootPose(MetroRun run)
        {
            float baseYaw=run.CitySwitchStance?180:0;
            if(snapPose){cityDisplayYaw=baseYaw;city180PresentationFlight=false;}
            if(run.City180Active)
            {
                cityDisplayYaw=baseYaw+180*Mathf.SmoothStep(0,1,run.City180Progress);
                city180PresentationFlight=true;
            }
            else
            {
                // A cancelled turn recovers on simulation time. Pause never snaps
                // the partially turned pose, and a clean180 ends at its new stance.
                cityDisplayYaw=Mathf.MoveTowardsAngle(cityDisplayYaw,baseYaw,
                    Mathf.Max(0,poseDelta)*(180/.14f));
                if(run.Grounded)city180PresentationFlight=false;
            }
            // Rotation only: world position, canonical lane and collision stay unchanged.
            // Multiplication uses the existing street bank's local up, including wallride.
            rider.rotation*=Quaternion.Euler(0,cityDisplayYaw,0);
        }
        void ApplyCityTrickBoardPose(MetroRun run)
        {
            if (snapPose) citySlidePose=run.Boardsliding?1:0;
            else citySlidePose=Mathf.MoveTowards(citySlidePose,run.Boardsliding?1:0,
                Mathf.Max(0,poseDelta)/.12f);
            // A 180 is the whole rider+deck turning together, replacing the automatic flip.
            if (run.City180Active||city180PresentationFlight) board.localRotation=Quaternion.identity;
            else if (citySlidePose>0)
                board.localRotation=Quaternion.Slerp(board.localRotation,
                    Quaternion.Euler(0,90,0),Mathf.SmoothStep(0,1,citySlidePose));
        }
    }
}
