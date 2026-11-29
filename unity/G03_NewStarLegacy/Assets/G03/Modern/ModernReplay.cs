using System;
using System.IO;
using UnityEngine;

namespace G03.Modern
{
    [Serializable]
    public sealed class ModernActorPose
    {
        public bool active;
        public Vector3 rootPosition,bodyPosition;
        public Quaternion rootRotation,bodyRotation;
        public Vector3[] positions;
        public Quaternion[] rotations;
        public bool Valid()
        {
            if(!Finite(rootPosition)||!Finite(bodyPosition)||!Finite(rootRotation)||!Finite(bodyRotation)||positions==null||rotations==null||positions.Length!=rotations.Length||positions.Length<1||positions.Length>80)return false;
            for(int i=0;i<positions.Length;i++)if(!Finite(positions[i])||!Finite(rotations[i]))return false;
            return true;
        }
        internal static bool Finite(Vector3 p)=>Good(p.x)&&Good(p.y)&&Good(p.z)&&p.sqrMagnitude<100000000;
        internal static bool Finite(Quaternion q)=>Good(q.x)&&Good(q.y)&&Good(q.z)&&Good(q.w)&&q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w>.5f&&q.x*q.x+q.y*q.y+q.z*q.z+q.w*q.w<1.5f;
        internal static bool Good(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
    }
    [Serializable]
    public sealed class ModernReplayFrame
    {
        public float time,fov;
        public Vector3 ball,camera;
        public Quaternion ballRotation,cameraRotation;
        public ModernActorPose[] actors;
        public bool Valid()
        {
            if(!ModernActorPose.Good(time)||time<0||!ModernActorPose.Good(fov)||fov<20||fov>100||!ModernActorPose.Finite(ball)||!ModernActorPose.Finite(camera)||!ModernActorPose.Finite(ballRotation)||!ModernActorPose.Finite(cameraRotation)||actors==null||actors.Length!=5)return false;
            foreach(var pose in actors)if(pose==null||!pose.Valid())return false;
            return true;
        }
    }
    [Serializable]
    public sealed class ModernReplayClip
    {
        public int version=1,weather,shirtNumber=10,outfit;
        // Optional identity extension. Old clips have identityVersion=0 and retain legacy fallback.
        public int identityVersion,clubId;
        public string matchId="",scenario="";
        public int position;
        public ModernReplayFrame[] frames;
        public float Duration=>frames==null||frames.Length<2||frames[0]==null||frames[frames.Length-1]==null?0:frames[frames.Length-1].time-frames[0].time;
        public bool Valid()
        {
            if(version!=1||weather<0||weather>3||outfit<0||outfit>4||shirtNumber<1||shirtNumber>99||position<0||position>2||!ModernGoalMedia.ValidId(matchId)||frames==null||frames.Length<2||frames.Length>82)return false;
            if(identityVersion<0||identityVersion>1||(identityVersion==1&&(clubId<0||clubId>1)))return false;
            float previous=-1;
            foreach(var frame in frames){if(frame==null||!frame.Valid()||frame.time<previous)return false;previous=frame.time;}
            return Duration>0&&Duration<=4.5f;
        }
    }
    public static class ModernGoalMedia
    {
        public static bool ValidId(string id)
        {if(id==null||id.Length!=32)return false;foreach(char c in id)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')||(c>='A'&&c<='F')))return false;return true;}
        private static string Folder(string directory)=>Path.Combine(directory,"goal-replays-v1");
        public static bool HasClip(string directory,string matchId)=>LoadLatest(directory,matchId)!=null;
        public static bool Save(string directory,ModernReplayClip clip)
        {
            if(string.IsNullOrEmpty(directory)||clip==null||!clip.Valid())return false;
            bool saved=false;
            try
            {
                string folder=Folder(directory);Directory.CreateDirectory(folder);
                string path=Path.Combine(folder,"goal-"+clip.matchId+"-"+clip.position+".json"),temp=path+".tmp";
                string json=JsonUtility.ToJson(clip);if(json.Length>8000000)return false;
                File.WriteAllText(temp,json);
                if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);
                saved=true;
                var files=new DirectoryInfo(folder).GetFiles("goal-*.json");Array.Sort(files,(a,b)=>b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc));
                for(int i=6;i<files.Length;i++)
                {string stem=Path.GetFileNameWithoutExtension(files[i].Name);if(stem.Length==39&&ValidId(stem.Substring(5,32))&&stem[37]=='-'&&stem[38]>='0'&&stem[38]<='2')files[i].Delete();}
            }
            catch(IOException e){Debug.LogWarning("Goal replay save: "+e.Message);}
            catch(UnauthorizedAccessException e){Debug.LogWarning("Goal replay save: "+e.Message);}
            return saved;
        }
        public static ModernReplayClip LoadLatest(string directory,string matchId)
        {
            if(string.IsNullOrEmpty(directory)||!ValidId(matchId))return null;
            try
            {
                for(int position=2;position>=0;position--)
                {
                    string path=Path.Combine(Folder(directory),"goal-"+matchId+"-"+position+".json");
                    if(!File.Exists(path)||new FileInfo(path).Length>8000000)continue;
                    var clip=JsonUtility.FromJson<ModernReplayClip>(File.ReadAllText(path));
                    if(clip!=null&&clip.matchId==matchId&&clip.position==position&&clip.Valid())return clip;
                }
            }
            catch(IOException){ }
            catch(UnauthorizedAccessException){ }
            catch(ArgumentException){ }
            return null;
        }
    }
}
