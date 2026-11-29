using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MetroDrift
{
    // Separate, bounded personal replay files. Constructing/loading never creates a directory.
    public sealed class MetroGhostStore
    {
        public const int MaxBytes=4*1024*1024;
        const int Magic=0x4d444748;
        readonly string directory;
        public string DirectoryPath=>directory;
        public const int CurrentNamespaceRevision=2;
        public const int LatestNamespaceRevision=3;
        public int NamespaceRevision {get;}
        public MetroGhostStore(string profileDirectory):this(profileDirectory,1){}
        public static MetroGhostStore ForCurrentContent(string profileDirectory)=>new MetroGhostStore(profileDirectory,CurrentNamespaceRevision);
        // The stable r2 family still owns current Career and retained r1/r2 routes.
        // A new transfer route must never replace a personal record in that family.
        public static MetroGhostStore ForRouteRevision(string profileDirectory,int routeRevision)
        {
            if(routeRevision<1||routeRevision>MetroTransferChunks.Revision)throw new ArgumentOutOfRangeException(nameof(routeRevision));
            return new MetroGhostStore(profileDirectory,routeRevision==MetroTransferChunks.Revision?LatestNamespaceRevision:CurrentNamespaceRevision);
        }
        public static MetroGhostStore ForDefinition(string profileDirectory,MetroRunDefinition definition)
        {
            if(definition==null)throw new ArgumentNullException(nameof(definition));
            return ForRouteRevision(profileDirectory,definition.RouteRevision);
        }
        MetroGhostStore(string profileDirectory,int namespaceRevision)
        {
            if(namespaceRevision<1||namespaceRevision>LatestNamespaceRevision)throw new ArgumentOutOfRangeException(nameof(namespaceRevision));
            NamespaceRevision=namespaceRevision;directory=Path.Combine(profileDirectory,namespaceRevision==1?"ghosts-v1":namespaceRevision==2?"ghosts-r2":"ghosts-r3");
        }
        public string SlotPath(MetroMode mode,int career)
        {
            if(mode!=MetroMode.Endless&&(mode!=MetroMode.Career||career<0||career>=MetroProductCatalog.CareerCount))throw new ArgumentOutOfRangeException(nameof(career));
            return Path.Combine(directory,mode==MetroMode.Endless?"endless.mghost":"career-"+career+".mghost");
        }
        public MetroGhostData Load(MetroMode mode,int career,string fingerprint=null)
        {
            var path=SlotPath(mode,career);
            foreach(var candidate in new[]{path,path+".bak"})
            {
                try
                {
                    if(!File.Exists(candidate)||new FileInfo(candidate).Length>MaxBytes)continue;
                    var data=Decode(File.ReadAllBytes(candidate));
                    if(data.Mode==mode&&(mode==MetroMode.Endless||data.CareerIndex==career)&&(fingerprint==null||data.Fingerprint==fingerprint))return data;
                }
                catch(Exception error)when(error is IOException||error is InvalidDataException||error is ArgumentException||error is OverflowException||error is UnauthorizedAccessException){ }
            }
            return null;
        }
        public bool SaveBest(MetroGhostData data)
        {
            Validate(data);var old=Load(data.Mode,data.CareerIndex);
            if(old!=null&&old.Compatibility==data.Compatibility&&!data.BetterThan(old))return false;
            var bytes=Encode(data);var path=SlotPath(data.Mode,data.CareerIndex);Directory.CreateDirectory(directory);
            var temp=path+".tmp";File.WriteAllBytes(temp,bytes);
            if(File.Exists(path))
            {
                try{File.Replace(temp,path,path+".bak");}
                catch(PlatformNotSupportedException){Fallback(temp,path);}
                catch(IOException){Fallback(temp,path);}
            }
            else File.Move(temp,path);
            return true;
        }
        static void Fallback(string temp,string path)
        {
            // Filesystems without Replace still keep the last verified backup.
            bool valid=false;
            try{if(File.Exists(path)&&new FileInfo(path).Length<=MaxBytes){Decode(File.ReadAllBytes(path));valid=true;}}
            catch(Exception e)when(e is IOException||e is InvalidDataException||e is ArgumentException||e is UnauthorizedAccessException||e is OverflowException){ }
            if(valid)File.Copy(path,path+".bak",true);
            if(File.Exists(path))File.Delete(path);
            File.Move(temp,path);
        }
        public static byte[] Encode(MetroGhostData data)
        {
            Validate(data);byte[] raw;
            using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream,Encoding.UTF8,true))
            {
                writer.Write(MetroGhostData.Version);WriteText(writer,data.DefinitionId);WriteText(writer,data.Fingerprint);WriteText(writer,data.Compatibility);
                writer.Write((int)data.Mode);writer.Write(data.CareerIndex);writer.Write(data.Seed);writer.Write(data.FinalScore);writer.Write(data.FinalDistance);writer.Write(data.Won);writer.Write(data.Truncated);
                writer.Write(data.BoneNames.Length);foreach(var name in data.BoneNames)WriteText(writer,name);
                writer.Write(data.Frames.Count);
                foreach(var f in data.Frames){writer.Write(f.Time);writer.Write(f.Distance);writer.Write(f.X);writer.Write(f.Y);writer.Write(f.Path);writer.Write(f.BranchChunk);WritePose(writer,f.Body);WritePose(writer,f.Board);WritePose(writer,f.Rider);foreach(var bone in f.Bones)WritePose(writer,bone);}
                writer.Write(data.Scores.Count);foreach(var score in data.Scores){writer.Write(score.Distance);writer.Write(score.Extra);}
                writer.Flush();if(stream.Length>MaxBytes)throw new InvalidDataException("Ghost raw size limit");raw=stream.ToArray();
            }
            byte[] hash;using(var sha=SHA256.Create())hash=sha.ComputeHash(raw);
            using(var output=new MemoryStream())
            {
                using(var writer=new BinaryWriter(output,Encoding.UTF8,true)){writer.Write(Magic);writer.Write(raw.Length);writer.Write(hash);}
                using(var gzip=new GZipStream(output,System.IO.Compression.CompressionLevel.Optimal,true))gzip.Write(raw,0,raw.Length);
                if(output.Length>MaxBytes)throw new InvalidDataException("Ghost compressed size limit");return output.ToArray();
            }
        }
        public static MetroGhostData Decode(byte[] bytes)
        {
            if(bytes==null||bytes.Length<40||bytes.Length>MaxBytes)throw new InvalidDataException("Ghost file size");
            byte[] raw,expected;
            using(var input=new MemoryStream(bytes))using(var reader=new BinaryReader(input,Encoding.UTF8,true))
            {
                if(reader.ReadInt32()!=Magic)throw new InvalidDataException("Ghost magic");
                int length=reader.ReadInt32();if(length<1||length>MaxBytes)throw new InvalidDataException("Ghost expanded size");expected=reader.ReadBytes(32);raw=new byte[length];
                using(var gzip=new GZipStream(input,CompressionMode.Decompress,true))
                {
                    int offset=0;while(offset<length){int count=gzip.Read(raw,offset,length-offset);if(count==0)throw new InvalidDataException("Ghost truncated");offset+=count;}
                    if(gzip.ReadByte()!=-1)throw new InvalidDataException("Ghost expansion overflow");
                }
            }
            using(var sha=SHA256.Create()){var actual=sha.ComputeHash(raw);for(int i=0;i<32;i++)if(expected[i]!=actual[i])throw new InvalidDataException("Ghost checksum");}
            var data=new MetroGhostData();
            using(var stream=new MemoryStream(raw))using(var reader=new BinaryReader(stream))
            {
                if(reader.ReadInt32()!=MetroGhostData.Version)throw new InvalidDataException("Ghost version");
                data.DefinitionId=ReadText(reader);data.Fingerprint=ReadText(reader);data.Compatibility=ReadText(reader);data.Mode=(MetroMode)reader.ReadInt32();data.CareerIndex=reader.ReadInt32();data.Seed=reader.ReadInt32();data.FinalScore=reader.ReadInt32();data.FinalDistance=reader.ReadSingle();data.Won=reader.ReadBoolean();data.Truncated=reader.ReadBoolean();
                int bones=Count(reader,MetroGhostData.MaxBones);if(bones==0)throw new InvalidDataException("Ghost rig empty");data.BoneNames=new string[bones];for(int i=0;i<bones;i++)data.BoneNames[i]=ReadText(reader);
                int frames=Count(reader,MetroGhostData.MaxFrames);
                for(int i=0;i<frames;i++){var f=new MetroGhostFrame{Time=reader.ReadSingle(),Distance=reader.ReadSingle(),X=reader.ReadSingle(),Y=reader.ReadSingle(),Path=reader.ReadInt32(),BranchChunk=reader.ReadInt64(),Body=ReadPose(reader),Board=ReadPose(reader),Rider=ReadPose(reader),Bones=new MetroGhostTransform[bones]};for(int b=0;b<bones;b++)f.Bones[b]=ReadPose(reader);data.Frames.Add(f);}
                int scores=Count(reader,MetroGhostData.MaxEvents);for(int i=0;i<scores;i++)data.Scores.Add(new MetroGhostScore(reader.ReadSingle(),reader.ReadInt32()));
                if(stream.Position!=stream.Length)throw new InvalidDataException("Ghost trailing data");
            }
            Validate(data);return data;
        }
        static int Count(BinaryReader r,int limit){int value=r.ReadInt32();if(value<0||value>limit)throw new InvalidDataException("Ghost count");return value;}
        static void WriteText(BinaryWriter w,string value){var bytes=Encoding.UTF8.GetBytes(value??"");if(bytes.Length>256)throw new InvalidDataException("Ghost text length");w.Write(bytes.Length);w.Write(bytes);}
        static string ReadText(BinaryReader r){int count=Count(r,256);var bytes=r.ReadBytes(count);if(bytes.Length!=count)throw new InvalidDataException("Ghost text truncated");return new UTF8Encoding(false,true).GetString(bytes);}
        static void WritePose(BinaryWriter w,MetroGhostTransform p){w.Write(p.Position.x);w.Write(p.Position.y);w.Write(p.Position.z);w.Write(p.Rotation.x);w.Write(p.Rotation.y);w.Write(p.Rotation.z);w.Write(p.Rotation.w);}
        static MetroGhostTransform ReadPose(BinaryReader r)=>new MetroGhostTransform{Position=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle()),Rotation=new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle())};
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static void PoseValid(MetroGhostTransform p)
        {
            if(!Finite(p.Position.x)||!Finite(p.Position.y)||!Finite(p.Position.z)||p.Position.sqrMagnitude>10000||!Finite(p.Rotation.x)||!Finite(p.Rotation.y)||!Finite(p.Rotation.z)||!Finite(p.Rotation.w)||Quaternion.Dot(p.Rotation,p.Rotation)<.8f||Quaternion.Dot(p.Rotation,p.Rotation)>1.2f)throw new InvalidDataException("Ghost invalid pose");
        }
        public static void Validate(MetroGhostData d)
        {
            if(d==null||d.Mode==MetroMode.Legacy||d.Mode<MetroMode.Legacy||d.Mode>MetroMode.Endless||d.Mode==MetroMode.Career&&(d.CareerIndex<0||d.CareerIndex>=MetroProductCatalog.CareerCount)||d.Mode==MetroMode.Endless&&d.CareerIndex!=-1||string.IsNullOrEmpty(d.DefinitionId)||string.IsNullOrEmpty(d.Fingerprint)||string.IsNullOrEmpty(d.Compatibility)||d.BoneNames.Length<1||d.BoneNames.Length>MetroGhostData.MaxBones||d.Frames.Count<1||d.Frames.Count>MetroGhostData.MaxFrames||d.Scores.Count>MetroGhostData.MaxEvents||!Finite(d.FinalDistance)||d.FinalDistance<0||d.FinalScore<0)throw new InvalidDataException("Ghost invalid header");
            var names=new System.Collections.Generic.HashSet<string>();foreach(var n in d.BoneNames)if(string.IsNullOrEmpty(n)||n.Length>64||!names.Add(n))throw new InvalidDataException("Ghost invalid bone name");
            float time=-1,distance=-1;
            foreach(var f in d.Frames)
            {
                if(f==null||!Finite(f.Time)||!Finite(f.Distance)||!Finite(f.X)||!Finite(f.Y)||f.Time<0||f.Time>MetroGhostData.MaxSeconds+.001f||f.Time<time||f.Distance<0||f.Distance<distance||f.Distance>d.FinalDistance+.1f||Math.Abs(f.X)>1.1f||Math.Abs(f.Y)>10||f.Path<0||f.Path>2||f.BranchChunk< -1||f.Bones.Length!=d.BoneNames.Length)throw new InvalidDataException("Ghost invalid frame");
                PoseValid(f.Body);PoseValid(f.Board);PoseValid(f.Rider);foreach(var b in f.Bones)PoseValid(b);time=f.Time;distance=f.Distance;
            }
            distance=-1;int extra=-1;foreach(var score in d.Scores){if(!Finite(score.Distance)||score.Distance<0||score.Distance<distance||score.Distance>d.FinalDistance+.1f||score.Extra<extra||score.Extra<0||score.Extra>d.FinalScore)throw new InvalidDataException("Ghost invalid score event");distance=score.Distance;extra=score.Extra;}
            if(!d.Truncated&&(Math.Abs(d.Frames[d.Frames.Count-1].Distance-d.FinalDistance)>.01f||(long)Math.Floor(d.FinalDistance)+Math.Max(0,extra)!=d.FinalScore))throw new InvalidDataException("Ghost inconsistent final result");
        }
    }
}
