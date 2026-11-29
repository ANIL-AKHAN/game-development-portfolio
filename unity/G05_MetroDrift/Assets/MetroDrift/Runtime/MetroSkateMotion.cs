using UnityEngine;

namespace MetroDrift
{
    // Presentation-only timing. Jump height, collision and lane speed remain in MetroRun.
    public static class MetroSkateMotion
    {
        public struct Pose
        {
            public float Pop,Tuck,Turn,Catch,Landing,BodyLift,BoardLift,FootLift,Flick,Push,Crouch;
            public Vector3 PushOffset;
        }
        static float Ease(float from,float to,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,to,t));
        public static Pose Sample(MetroRun run)
        {
            var p=new Pose();float t=run.JumpElapsed*.74f/(run.TrickActive?PredictedFlight(run):2*run.Route.jumpSpeed/run.Route.gravity);
            p.Landing=run.Landing>0?Mathf.Sin(Mathf.PI*Mathf.Clamp01(run.Landing/.26f)):0;
            if(run.TrickActive){
                p.Pop=t<.12f?Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.12f)):0;
                p.Turn=Ease(.10f,.54f,t);p.Catch=Ease(.54f,.68f,t);
                p.Tuck=Ease(.06f,.22f,t)*(1-p.Catch);p.FootLift=.32f*p.Tuck;
                p.Flick=t>=.06f&&t<.26f?Mathf.Sin(Mathf.PI*(t-.06f)/.20f):0;
                p.BodyLift=-.035f*p.Pop+.075f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/.68f));
                p.BoardLift=-.025f*Ease(.08f,.22f,t)*(1-Ease(.48f,.62f,t));
            }else if(run.Grounded&&run.Landing<=0&&Mathf.Abs(run.Slope)<.01f){
                float phase=Mathf.Repeat(run.Time,1.85f)/1.85f,u=(phase-.18f)/.54f;
                if(u>0&&u<1){p.Push=Ease(0,.20f,u)*(1-Ease(.65f,1,u));
                    // PULSE propulsion needs a stance adjustment, not a foot scraping the
                    // platform. Keep a visible rear-foot rock and weight transfer on deck.
                    float side=.07f*Ease(0,.22f,u)*(1-Ease(.75f,1,u));
                    float y=-.026f*Ease(0,.20f,u)*(1-Ease(.68f,.82f,u))+.028f*Mathf.Sin(Mathf.PI*Ease(.68f,1,u));
                    float z=.025f*Ease(0,.22f,u)-.085f*Ease(.22f,.68f,u)+.060f*Ease(.68f,1,u);
                    p.PushOffset=new Vector3(side,y,z);
                }
            }
            p.Crouch = run.Crouch;
            if(run.Grinding){p.Push=0;p.PushOffset=Vector3.zero;p.BodyLift=-.035f+Mathf.Sin(run.Time*3)*.006f;}
            if(run.WallRiding){p=new Pose{Catch=1,BodyLift=-.025f};}
            if(run.Manualing){p.Push=0;p.PushOffset=Vector3.zero;p.BodyLift=-.045f;p.Catch=1;}
            p.Push *= 1 - p.Crouch;
            p.PushOffset *= 1 - p.Crouch;
            p.BodyLift -= p.Landing * .075f + p.Push * .035f;
            if(run.Grounded)p.BodyLift+=Mathf.Sin(run.Time*2.4f)*.003f*(1-p.Push);
            p.BodyLift = Mathf.Lerp(p.BodyLift, -.47f, p.Crouch);
            return p;
        }
        public static float Steering(MetroRun run){float d=run.Target-run.X;return Mathf.Sin(Mathf.PI*Mathf.Clamp01(Mathf.Abs(d)))*Mathf.Sign(d);}
        public static float PredictedFlight(MetroRun run)
        {
            run.SurfaceAt(run.X,run.Distance,out float height,out _,out _);float remaining=0;
            for(int i=0;i<5;i++){
                remaining=Mathf.Max(.001f,(run.VelocityY+Mathf.Sqrt(Mathf.Max(0,run.VelocityY*run.VelocityY+2*run.Route.gravity*(run.Y-height))))/run.Route.gravity);
                float until=Mathf.Max(0,(run.Route.accelerationAt-run.Distance)/run.Route.firstSpeed);
                float z=run.Distance+(run.Distance>=run.Route.accelerationAt?remaining*run.Route.secondSpeed:Mathf.Min(until,remaining)*run.Route.firstSpeed+Mathf.Max(0,remaining-until)*run.Route.secondSpeed);
                if(run.Mode==MetroMode.Endless)z=run.Distance+remaining*run.CurrentSpeed;
                float x=Mathf.MoveTowards(run.X,run.Target,remaining/run.Route.laneSeconds);run.SurfaceAt(x,z,out height,out _,out _);
            }
            return Mathf.Max(.01f,run.JumpElapsed+remaining);
        }
    }
}
