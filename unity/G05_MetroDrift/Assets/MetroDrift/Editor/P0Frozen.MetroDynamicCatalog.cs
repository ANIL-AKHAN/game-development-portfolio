// Frozen P0 archive oracle: namespace relocation only, not current Runtime.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift.Editor.P0Frozen
{
    public readonly struct MetroDynamicPose
    {
        public readonly float X,Z,Bottom,Height,Length,HalfWidth,Phase;
        public MetroDynamicPose(float x,float z,float bottom,float height,float length,float halfWidth,float phase)
        {X=x;Z=z;Bottom=bottom;Height=height;Length=length;HalfWidth=halfWidth;Phase=phase;}
    }

    // Every position is in canonical route units, never scene/world units.
    public static class MetroDynamicCatalog
    {
        public const float TrainSpeed=6,TrainTravel=36,TrainBodyLength=14,TrainWarningApproach=60;
        public const float WarningDistance=90,RequiredWarningSeconds=2.2f,GatePeriod=8,GateLift=2.4f,GateHeight=1.8f,GatePanelLength=.30f;
        public static bool IsDynamic(ItemKind kind)=>kind==ItemKind.MovingTrain||kind==ItemKind.TimedGate||kind==ItemKind.MovingCart;

        public static void AddToChunk(MetroRoute route,int pattern,long chunk,List<RouteItem> items)
        {
            float origin=chunk*MetroChunkCatalog.Length;
            long key=checked((chunk+1)*1000);
            if(pattern==7)
            {
                // Preserve the authored safe lane1. The old cart is replaced, not doubled.
                items.RemoveAll(item=>item.kind==ItemKind.LuggageCart&&item.lane==-1&&Mathf.Abs(item.z-origin-76)<.01f);
                items.Add(new RouteItem{kind=ItemKind.MovingTrain,lane=-1,z=origin+40,height=2.8f,length=50,templateIndex=-1,instanceId=key+810});
                items.Add(new RouteItem{kind=ItemKind.MovingCart,lane=-1,z=origin+76,height=.60f,length=1.4f,templateIndex=-1,instanceId=key+811});
            }
            if(pattern==9)
                items.Add(new RouteItem{kind=ItemKind.TimedGate,lane=0,z=origin+58,height=GateHeight,length=1.2f,templateIndex=-1,instanceId=key+812});
        }

        public static float ArrivalTime(MetroRun run,float distance)
        {
            double d=Math.Max(0,distance),first=Math.Max(1,run.Route.firstSpeed);
            if(run.Mode==MetroMode.Endless)
            {
                double cap=Math.Max(1,run.Definition.SpeedCap>0?run.Definition.SpeedCap:MetroChunkCatalog.MaxSpeed);
                if(cap<=first)return (float)(d/cap);
                double rampEnd=(cap-first)*600;
                if(d<=rampEnd)return (float)(600*Math.Log((first+d/600)/first));
                return (float)(600*Math.Log(cap/first)+(d-rampEnd)/cap);
            }
            double acceleration=Math.Max(0,run.Route.accelerationAt),second=Math.Max(1,run.Route.secondSpeed);
            return (float)(Math.Min(d,acceleration)/first+Math.Max(0,d-acceleration)/second);
        }

        static float SeedPhase(MetroRun run,RouteItem item)
        {
            uint bits=unchecked((uint)run.Definition.Seed*0x9e3779b9u^(uint)item.instanceId*0x85ebca6bu^(uint)(item.instanceId>>32));
            bits^=bits>>16;return (bits&65535)/65536f;
        }
        public static MetroDynamicPose Pose(MetroRun run,RouteItem item,float activeTime)
        {
            float phase=SeedPhase(run,item),time=Mathf.Max(0,activeTime);
            if(item.kind==ItemKind.MovingTrain)
            {
                float start=ArrivalTime(run,item.z-TrainWarningApproach);
                float travel=Mathf.Clamp((time-start)*TrainSpeed,0,TrainTravel);
                return new MetroDynamicPose(item.lane,item.z+TrainTravel-travel,0,item.height,TrainBodyLength,.60f,travel/TrainTravel);
            }
            if(item.kind==ItemKind.MovingCart)
            {
                float angle=time*(Mathf.PI/2)+phase*Mathf.PI*2;
                return new MetroDynamicPose(-.5f+.5f*Mathf.Sin(angle),item.z,0,item.height,item.length,.48f,Mathf.Repeat(angle/(Mathf.PI*2),1));
            }
            if(item.kind==ItemKind.TimedGate)
            {
                float cycle=Mathf.Repeat(time+phase*GatePeriod,GatePeriod);
                float lift=cycle<3?1:cycle<4?4-cycle:cycle<6?0:cycle<7?cycle-6:1;
                return new MetroDynamicPose(item.lane,item.z,lift*GateLift,GateHeight,GatePanelLength,.55f,cycle/GatePeriod);
            }
            throw new ArgumentException("A dynamic route item is required",nameof(item));
        }

        public static float ConservativeWarningSeconds(MetroRun run,RouteItem item,float time)
        {
            var pose=Pose(run,item,time);
            float relative=run.CurrentSpeed+(item.kind==ItemKind.MovingTrain?TrainSpeed:0);
            return Mathf.Max(0,(pose.Z-run.Distance)/Mathf.Max(1,relative));
        }
        public static bool WarningVisible(MetroRun run,RouteItem item,float time)
        {
            float ahead=Pose(run,item,time).Z-run.Distance;
            return run.Phase!=RunPhase.Ready&&run.Phase!=RunPhase.Result&&ahead>=-.55f&&ahead<=WarningDistance;
        }
    }
}
