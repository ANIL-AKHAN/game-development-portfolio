using UnityEngine;
namespace MetroDrift
{
    // Intent only: simulation decides whether the current landing permits a manual.
    public sealed class MetroHoldGesture
    {
        public const float HoldSeconds=.22f;
        public bool Active {get;private set;}
        public bool Cancelled {get;private set;}
        Vector2 origin;float started;bool requested;
        public void Begin(Vector2 position,float realtime,bool blocked)
        {origin=position;started=realtime;requested=false;Cancelled=blocked;Active=!blocked;}
        public bool Update(Vector2 position,float realtime,float movementThreshold)
        {
            if(!Active)return false;
            Vector2 delta=position-origin;
            if(Mathf.Max(Mathf.Abs(delta.x),Mathf.Abs(delta.y))>=movementThreshold){Cancel();return false;}
            if(requested||realtime-started<HoldSeconds)return false;
            requested=true;return true;
        }
        public void Cancel(){Active=false;Cancelled=true;}
    }
}
