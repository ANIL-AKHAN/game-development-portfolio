using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace MetroDrift.Editor
{
    // Off-Assets U6 tests. No live profile or scene is touched.
    public static partial class MetroGhostChecks
    {
        public static IEnumerable<string> Storage()
        {
            var results=new List<string>();
            void Check(bool value,string label){if(!value)throw new InvalidOperationException("Ghost storage: "+label);results.Add(label);}
            void Reject(byte[] bytes,string label)
            {
                bool rejected=false;try{MetroGhostStore.Decode(bytes);}catch(Exception e)when(e is InvalidDataException||e is IOException||e is ArgumentException||e is OverflowException){rejected=true;}
                Check(rejected,label);
            }
            var data=StorageFixture();var bytes=MetroGhostStore.Encode(data);var restored=MetroGhostStore.Decode(bytes);
            Check(restored.BoneNames.Length==13&&restored.Frames.Count==2&&restored.Frames[1].Bones.Length==13&&restored.Compatibility==data.Compatibility,"13-bone replay round trip preserves poses and compatibility");
            Check(restored.ScoreAtDistance(5.99f)==5&&restored.ScoreAtDistance(6)==26&&restored.ScoreAtDistance(12)==32,"Exact-distance score lookup uses final same-distance event without 8Hz estimation");
            Check(restored.FrameAt(.5f)==0&&restored.FrameAt(1)==1,"Pose lookup returns actual preceding sample");
            var flipped=(byte[])bytes.Clone();flipped[8]^=1;Reject(flipped,"Checksum byte flip rejected");
            Reject(WrapRaw(StorageRaw(data),StorageRaw(data).Length-1),"Gzip expansion beyond declared raw length rejected");
            Reject(WrapRaw(new byte[8],MetroGhostStore.MaxBytes+1),"Oversized expanded header rejected before allocation");
            Reject(WrapRaw(new byte[MetroGhostStore.MaxBytes+1],MetroGhostStore.MaxBytes),"Compressed payload cannot expand beyond the bounded4MiB header");
            Reject(WrapRaw(StorageRaw(data,version:MetroGhostData.Version+1)),"Unsupported binary version rejected");
            Reject(WrapRaw(StorageRaw(data,boneCount:int.MaxValue)),"Huge bone count rejected before allocation");
            Reject(WrapRaw(StorageRaw(data,frameCount:int.MaxValue)),"Huge pose count rejected before allocation");
            var invalid=StorageFixture();invalid.Frames[1].Path=3;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid invalid path enum rejected");
            invalid=StorageFixture();invalid.Mode=(MetroMode)99;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid invalid mode enum rejected");
            invalid=StorageFixture();invalid.Frames[1].X=float.NaN;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid NaN position rejected");
            invalid=StorageFixture();invalid.Frames[1].Body.Rotation=new Quaternion(0,0,0,0);Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid degenerate quaternion rejected");
            invalid=StorageFixture();invalid.Frames[1].BranchChunk=-2;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid invalid negative branch chunk rejected");
            invalid=StorageFixture();invalid.Frames[0].Distance=-.5f;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid first negative pose distance rejected");
            invalid=StorageFixture();invalid.Scores[0]=new MetroGhostScore(-.5f,10);Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid first negative score distance rejected");
            invalid=StorageFixture();invalid.FinalScore++;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid inconsistent final score rejected");
            invalid=StorageFixture();invalid.Frames[1].Distance=11;Reject(WrapRaw(StorageRaw(invalid)),"Checksum-valid non-truncated final pose mismatch rejected");
            invalid=StorageFixture();invalid.Frames[1].Time=MetroGhostData.MaxSeconds+.125f;Reject(WrapRaw(StorageRaw(invalid)),"Pose time beyond600 active seconds rejected");
            Reject(WrapRaw(StorageRaw(data,boneCount:MetroGhostData.MaxBones+1)),"Bone array beyond sixteen rejected");

            var capped=StorageFixture();capped.Scores.Clear();capped.Frames.Clear();
            for(int i=0;i<MetroGhostData.MaxFrames;i++)capped.Frames.Add(StorageFrame(i*MetroGhostData.SampleInterval,i*1.5f));
            capped.FinalDistance=(MetroGhostData.MaxFrames-1)*1.5f;capped.FinalScore=(int)capped.FinalDistance;
            Check(MetroGhostStore.Decode(MetroGhostStore.Encode(capped)).Frames.Count==4801,"All4801 poses through600s round trip within bounded file size");
            capped.Frames.Add(StorageFrame(600.125f,capped.FinalDistance+1.5f));Reject(WrapRaw(StorageRaw(capped)),"4802nd pose rejected");
            capped=StorageFixture();capped.Scores.Clear();
            for(int i=0;i<MetroGhostData.MaxEvents;i++)capped.Scores.Add(new MetroGhostScore(6,i));capped.FinalScore=12+MetroGhostData.MaxEvents-1;
            Check(MetroGhostStore.Decode(MetroGhostStore.Encode(capped)).Scores.Count==4096,"All4096 exact score events round trip");
            capped.Scores.Add(new MetroGhostScore(6,4096));capped.FinalScore++;Reject(WrapRaw(StorageRaw(capped)),"4097th score event rejected");
            var partial=StorageFixture();partial.Truncated=true;partial.FinalDistance=100;partial.FinalScore=120;
            Check(MetroGhostStore.Decode(MetroGhostStore.Encode(partial)).Truncated,"Explicit truncated recording preserves honest actual final result");

            string tempBase=Path.GetFullPath(Path.GetTempPath());string leaf="MetroDriftGhostQA-"+Guid.NewGuid().ToString("N");string directory=Path.GetFullPath(Path.Combine(tempBase,leaf));
            try
            {
                var store=new MetroGhostStore(directory);var slots=new HashSet<string>();
                for(int i=0;i<12;i++){slots.Add(store.SlotPath(MetroMode.Career,i));Check(store.Load(MetroMode.Career,i)==null,"Fresh career slot"+i+" load is read-only");}
                slots.Add(store.SlotPath(MetroMode.Endless,-1));Check(store.Load(MetroMode.Endless,-1)==null&&slots.Count==13&&!Directory.Exists(directory),"Thirteen bounded slots load without creating profile directory");
                for(int index=9;index<12;index++)
                {
                    var final=StorageFixture();final.Mode=MetroMode.Career;final.CareerIndex=index;final.DefinitionId=MetroProductCatalog.LevelId(index);
                    var roundTrip=MetroGhostStore.Decode(MetroGhostStore.Encode(final));
                    Check(roundTrip.CareerIndex==index&&roundTrip.DefinitionId==final.DefinitionId&&roundTrip.Mode==MetroMode.Career,
                        "Final career"+index+" binary round trip retains canonical slot identity");
                    Check(store.SaveBest(final)&&store.Load(MetroMode.Career,index).DefinitionId==final.DefinitionId&&
                        new FileInfo(store.SlotPath(MetroMode.Career,index)).Length<=MetroGhostStore.MaxBytes,
                        "Final career"+index+" saves and reloads its bounded isolated replay slot");
                }
                Check(store.SaveBest(data),"First personal replay saves to explicit temporary QA directory");
                var lower=StorageFixture();lower.Seed=999;lower.Fingerprint=new string('b',64);lower.FinalScore=31;lower.Scores[1]=new MetroGhostScore(6,19);
                Check(!store.SaveBest(lower)&&store.Load(MetroMode.Endless,-1).Seed==data.Seed,"Lower record from a different seed preserves best with same compatibility");
                var better=StorageFixture();better.Seed=1000;better.Fingerprint=new string('d',64);better.FinalDistance=13;better.FinalScore=33;better.Frames[1].Distance=13;
                Check(store.SaveBest(better)&&store.Load(MetroMode.Endless,-1).Seed==1000&&File.Exists(store.SlotPath(MetroMode.Endless,-1)+".bak"),"Better different-seed record atomically replaces with previous backup");
                var revision=StorageFixture();revision.Compatibility=new string('e',64);revision.Fingerprint=new string('f',64);revision.FinalScore=30;revision.Scores[1]=new MetroGhostScore(6,18);
                Check(store.SaveBest(revision)&&store.Load(MetroMode.Endless,-1).Compatibility==revision.Compatibility,"New incompatible content revision replaces stale record with backup");
                var broken=File.ReadAllBytes(store.SlotPath(MetroMode.Endless,-1));broken[0]^=1;File.WriteAllBytes(store.SlotPath(MetroMode.Endless,-1),broken);
                Check(store.Load(MetroMode.Endless,-1).Fingerprint==better.Fingerprint,"Corrupt primary falls back to validated previous record");
                var named=StorageFixture();named.DefinitionId="../../outside\\escape";named.Compatibility=new string('a',64);store.SaveBest(named);
                string actual=Path.GetFullPath(store.SlotPath(named.Mode,named.CareerIndex));
                Check(actual.StartsWith(Path.GetFullPath(store.DirectoryPath)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&Path.GetFileName(actual)=="endless.mghost","Untrusted definition text cannot change bounded slot filename");
                bool badSlot=false;try{store.SlotPath(MetroMode.Career,12);}catch(ArgumentOutOfRangeException){badSlot=true;}Check(badSlot,"Thirteenth career slot rejected");
                var outside=StorageFixture();outside.Mode=MetroMode.Career;outside.CareerIndex=12;
                Reject(WrapRaw(StorageRaw(outside)),"Checksum-valid career index12 rejected by replay decoder");
            }
            finally
            {
                // Only this generated GUID directory is eligible; never enumerate or
                // remove sibling/profile paths during cleanup.
                string expected=Path.GetFullPath(Path.Combine(tempBase,leaf));
                if(directory!=expected||!directory.StartsWith(tempBase,StringComparison.OrdinalIgnoreCase)||Path.GetFileName(directory)!=leaf)throw new InvalidOperationException("Unsafe QA cleanup target");
                if(Directory.Exists(directory))Directory.Delete(directory,true);
            }
            return results;
        }
        static MetroGhostData StorageFixture()
        {
            var data=new MetroGhostData{DefinitionId="endless-kadikoy",Fingerprint=new string('a',64),Compatibility=new string('c',64),Mode=MetroMode.Endless,CareerIndex=-1,Seed=31,FinalDistance=12,FinalScore=32,BoneNames=new string[13]};
            for(int i=0;i<13;i++)data.BoneNames[i]="Bone"+i;
            data.Frames.Add(StorageFrame(0,0));data.Frames.Add(StorageFrame(1,12));data.Scores.Add(new MetroGhostScore(6,10));data.Scores.Add(new MetroGhostScore(6,20));return data;
        }
        static MetroGhostFrame StorageFrame(float time,float distance)
        {
            var pose=new MetroGhostTransform{Position=Vector3.zero,Rotation=Quaternion.identity};var frame=new MetroGhostFrame{Time=time,Distance=distance,Body=pose,Board=pose,Rider=pose,Bones=new MetroGhostTransform[13]};for(int i=0;i<13;i++)frame.Bones[i]=pose;return frame;
        }
        // Deliberately bypass Encode.Validate to exercise checksum-valid malformed files.
        static byte[] StorageRaw(MetroGhostData d,int? version=null,int? boneCount=null,int? frameCount=null)
        {
            using(var stream=new MemoryStream())using(var w=new BinaryWriter(stream,Encoding.UTF8,true))
            {
                void Text(string text){var utf=Encoding.UTF8.GetBytes(text);w.Write(utf.Length);w.Write(utf);}
                void Pose(MetroGhostTransform p){w.Write(p.Position.x);w.Write(p.Position.y);w.Write(p.Position.z);w.Write(p.Rotation.x);w.Write(p.Rotation.y);w.Write(p.Rotation.z);w.Write(p.Rotation.w);}
                w.Write(version??MetroGhostData.Version);Text(d.DefinitionId);Text(d.Fingerprint);Text(d.Compatibility);w.Write((int)d.Mode);w.Write(d.CareerIndex);w.Write(d.Seed);w.Write(d.FinalScore);w.Write(d.FinalDistance);w.Write(d.Won);w.Write(d.Truncated);
                w.Write(boneCount??d.BoneNames.Length);foreach(string name in d.BoneNames)Text(name);w.Write(frameCount??d.Frames.Count);
                foreach(var f in d.Frames){w.Write(f.Time);w.Write(f.Distance);w.Write(f.X);w.Write(f.Y);w.Write(f.Path);w.Write(f.BranchChunk);Pose(f.Body);Pose(f.Board);Pose(f.Rider);foreach(var bone in f.Bones)Pose(bone);}
                w.Write(d.Scores.Count);foreach(var e in d.Scores){w.Write(e.Distance);w.Write(e.Extra);}w.Flush();return stream.ToArray();
            }
        }
        static byte[] WrapRaw(byte[] raw,int? declaredLength=null)
        {
            using(var stream=new MemoryStream())
            {
                using(var writer=new BinaryWriter(stream,Encoding.UTF8,true))using(var sha=SHA256.Create()){writer.Write(0x4d444748);writer.Write(declaredLength??raw.Length);writer.Write(sha.ComputeHash(raw));}
                using(var gzip=new GZipStream(stream,System.IO.Compression.CompressionLevel.Optimal,true))gzip.Write(raw,0,raw.Length);return stream.ToArray();
            }
        }
    }
}
