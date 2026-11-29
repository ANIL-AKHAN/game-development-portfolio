using System;
using UnityEngine;

namespace MetroDrift
{
    // Explicitly called after the real live pose. No disk, audio or simulation ownership.
    public sealed class MetroRunHighlights : MonoBehaviour
    {
        public const int RingCapacity=145, ClipCapacity=81, MarkerCapacity=64, BoneCount=13;
        public const float Interval=1f/12f, PreSeconds=3, PostSeconds=3;
        public sealed class Sample
        {
            public float Time,Distance;
            public MetroGhostTransform Rider,Body,Board;
            public readonly MetroGhostTransform[] Bones=new MetroGhostTransform[BoneCount];
            public void Copy(Sample source)
            { Time=source.Time;Distance=source.Distance;Rider=source.Rider;Body=source.Body;Board=source.Board;Array.Copy(source.Bones,Bones,BoneCount); }
        }
        public struct Marker { public float Time;public MetroPulseAction Action;public int Rank; }
        readonly Sample[] recent=Allocate(RingCapacity),clip=Allocate(ClipCapacity);
        readonly Marker[] markers=new Marker[MarkerCapacity];
        Transform[] bones;
        MetroRun run;MetroPresentation view;
        int head,count,markerHead,markerCount,clipCount,bestRank,pendingRank;
        float nextSample,clipUntil,pendingTime;
        MetroPulseAction pendingAction;
        bool finalized;
        public int RecentCount=>count;
        public int ClipCount=>clipCount;
        public int MarkerCount=>markerCount;
        public bool Available=>finalized&&clipCount>=2;
        public float StartTime=>clipCount==0?0:clip[0].Time;
        public float EndTime=>clipCount==0?0:clip[clipCount-1].Time;
        public MetroPulseAction BestAction {get;private set;}
        public Sample ClipSample(int index)
        {if(index<0||index>=clipCount)throw new ArgumentOutOfRangeException(nameof(index));return clip[index];}
        public Marker RecentMarker(int index)
        {if(index<0||index>=markerCount)throw new ArgumentOutOfRangeException(nameof(index));return markers[(markerHead-markerCount+index+MarkerCapacity)%MarkerCapacity];}
        static Sample[] Allocate(int capacity){var values=new Sample[capacity];for(int i=0;i<capacity;i++)values[i]=new Sample();return values;}
        public bool Begin(MetroRun value,MetroPresentation presentation)
        {
            Detach();run=value;view=presentation;head=count=markerHead=markerCount=clipCount=bestRank=pendingRank=0;
            nextSample=-1;clipUntil=-1;finalized=false;bones=null;
            if(run==null||!view||(run.Mode!=MetroMode.Career&&run.Mode!=MetroMode.Endless&&run.Mode!=MetroMode.Daily))return false;
            var skin=MetroGhostController.FindSkin(view);
            if(!skin||skin.bones.Length!=BoneCount)return false;
            bones=skin.bones;run.EventRaised+=OnEvent;return true;
        }
        void OnEvent(MetroRunEvent value)
        {
            // PulseChanged is emitted AFTER collision validation and clean action commit.
            // Raw Land/TrickLanded may be followed by a collision within the same step.
            if(value.Amount<=0||finalized)return;
            var action=value.Kind==MetroRunEventKind.City180Landed?MetroPulseAction.City180Landing:
                value.Kind==MetroRunEventKind.BoardslideLanded?MetroPulseAction.BoardslideLanding:run.PulseLastAction;
            if(value.Kind!=MetroRunEventKind.PulseChanged&&value.Kind!=MetroRunEventKind.City180Landed&&
                value.Kind!=MetroRunEventKind.BoardslideLanded)return;
            int baseRank;
            switch(action)
            {
                case MetroPulseAction.TrickLanding:baseRank=100;break;
                case MetroPulseAction.ManualCompleted:baseRank=200;break;
                case MetroPulseAction.GrindLanding:baseRank=300;break;
                case MetroPulseAction.WallRideLanding:baseRank=400;break;
                case MetroPulseAction.City180Landing:baseRank=500;break;
                case MetroPulseAction.BoardslideLanding:baseRank=450;break;
                case MetroPulseAction.TransferLanding:baseRank=600;break;
                default:return;
            }
            // Later equal-rank actions win; progression is bounded and cannot overflow.
            int rank=baseRank+Math.Min(99,Math.Max(0,run.PulseChain));
            markers[markerHead]=new Marker{Time=value.Time,Action=action,Rank=rank};
            markerHead=(markerHead+1)%MarkerCapacity;markerCount=Math.Min(MarkerCapacity,markerCount+1);
            if(rank<bestRank||rank<pendingRank)return;
            pendingRank=rank;pendingTime=value.Time;pendingAction=action;
        }
        public void SyncAfterPresentation()
        {
            if(run==null||!view||bones==null||finalized)return;
            bool final=run.Phase==RunPhase.Result;
            if(run.Time+0.00001f>=nextSample||final)
            {
                bool duplicate=count>0&&Mathf.Abs(Recent(count-1).Time-run.Time)<.00001f;
                var sample=duplicate?Recent(count-1):recent[head];
                sample.Time=run.Time;sample.Distance=run.Distance;
                sample.Rider=new MetroGhostTransform(view.rider);sample.Body=new MetroGhostTransform(view.body);sample.Board=new MetroGhostTransform(view.board);
                for(int i=0;i<BoneCount;i++)sample.Bones[i]=new MetroGhostTransform(bones[i]);
                if(!duplicate){head=(head+1)%RingCapacity;count=Math.Min(RingCapacity,count+1);}
                // Sample the ACTUAL presented pose once; never synthesize missed 12Hz poses
                // by backfilling multiple timestamps with this same visual frame.
                nextSample=run.Time+Interval;
                if(pendingRank>0)
                {
                    bestRank=pendingRank;BestAction=pendingAction;clipCount=0;clipUntil=pendingTime+PostSeconds;
                    for(int i=0;i<count;i++)
                    {
                        var old=Recent(i);
                        if(old.Time>=pendingTime-PreSeconds-.001f&&old.Time<=clipUntil+.001f)Append(old);
                    }
                    pendingRank=0;
                }
                else if(clipCount>0&&sample.Time<=clipUntil+.001f)Append(sample);
            }
            if(final){finalized=true;pendingRank=0;Detach();}
        }
        Sample Recent(int index)=>recent[(head-count+index+RingCapacity)%RingCapacity];
        void Append(Sample sample)
        {
            if(clipCount>0&&sample.Time<=clip[clipCount-1].Time+.00001f)return;
            if(clipCount<ClipCapacity)clip[clipCount++].Copy(sample);
        }
        void Detach(){if(run!=null)run.EventRaised-=OnEvent;}
        void OnDestroy(){Detach();}
    }
}
