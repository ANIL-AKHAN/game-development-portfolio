using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    [Serializable] public struct MetroGhostTransform
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public MetroGhostTransform(Transform source){Position=source.localPosition;Rotation=source.localRotation;}
        public void Apply(Transform target){target.localPosition=Position;target.localRotation=Rotation;}
        public static MetroGhostTransform Lerp(MetroGhostTransform a,MetroGhostTransform b,float t)=>new MetroGhostTransform{Position=Vector3.Lerp(a.Position,b.Position,t),Rotation=Quaternion.Slerp(a.Rotation,b.Rotation,t)};
    }
    [Serializable] public sealed class MetroGhostFrame
    {
        public float Time,Distance,X,Y;
        public int Path;
        public long BranchChunk=-1;
        public MetroGhostTransform Body,Board,Rider;
        public MetroGhostTransform[] Bones=Array.Empty<MetroGhostTransform>();
    }
    [Serializable] public struct MetroGhostScore
    {
        public float Distance;
        public int Extra;
        public MetroGhostScore(float distance,int extra){Distance=distance;Extra=extra;}
    }
    public sealed class MetroGhostData
    {
        public const int Version=1,MaxFrames=4801,MaxEvents=4096,MaxBones=16;
        public const float MaxSeconds=600,SampleInterval=.125f;
        public string DefinitionId="",Fingerprint="",Compatibility="";
        public MetroMode Mode;
        public int CareerIndex=-1,Seed,FinalScore;
        public float FinalDistance;
        public bool Won,Truncated;
        public string[] BoneNames=Array.Empty<string>();
        public readonly List<MetroGhostFrame> Frames=new List<MetroGhostFrame>();
        public readonly List<MetroGhostScore> Scores=new List<MetroGhostScore>();
        public int ScoreAtDistance(float distance)
        {
            int lo=0,hi=Scores.Count-1,extra=0;
            while(lo<=hi){int mid=(lo+hi)/2;if(Scores[mid].Distance<=distance+.00001f){extra=Scores[mid].Extra;lo=mid+1;}else hi=mid-1;}
            return (int)Math.Min(int.MaxValue,Math.Floor(Math.Min(distance,FinalDistance))+(long)extra);
        }
        public int FrameAt(float activeTime)
        {
            int lo=0,hi=Frames.Count-1,best=0;
            while(lo<=hi){int mid=(lo+hi)/2;if(Frames[mid].Time<=activeTime){best=mid;lo=mid+1;}else hi=mid-1;}
            return best;
        }
        public bool BetterThan(MetroGhostData old)
        {
            if(old==null)return true;
            if(Mode==MetroMode.Career&&Won!=old.Won)return Won;
            if(Mode==MetroMode.Endless&&Math.Abs(FinalDistance-old.FinalDistance)>.01f)return FinalDistance>old.FinalDistance;
            return FinalScore>old.FinalScore;
        }
    }
}
