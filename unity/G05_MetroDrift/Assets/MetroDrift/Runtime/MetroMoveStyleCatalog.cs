using UnityEngine;
namespace MetroDrift
{
    public static class MetroMoveStyleCatalog
    {
        public const string Automatic="auto",Tail="tail-press",Nose="nose-press",Slash="slash-revert";
        public const int Count=4;
        public static string Id(int index)=>index==1?Tail:index==2?Nose:index==3?Slash:Automatic;
        public static string Title(int index)=>index==1?"TAIL PRESS":index==2?"NOSE PRESS":index==3?"SLASH / REVERT":"OTOMATİK";
        public static bool Valid(string id)=>id==Automatic||id==Tail||id==Nose||id==Slash;
        public static string Sanitize(string id)=>Valid(id)?id:Automatic;
        public static int Variant(string id,int automatic)=>id==Tail?0:id==Nose?1:id==Slash?2:automatic;
        public static Vector3 Euler(int variant,float travel,float envelope,int side)
        {
            if(variant==0)return new Vector3(-7,side*3,side*1.5f)*envelope;
            if(variant==1)return new Vector3(7,-side*3,-side*1.5f)*envelope;
            return new Vector3(-2,side*12*Mathf.Sin(travel*.35f),side*2)*envelope;
        }
    }
}
