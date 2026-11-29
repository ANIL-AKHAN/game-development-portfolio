using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Diagnostics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;

namespace MetroDrift.Editor
{
    // Draft: promote this file only to Editor. No Runtime instrumentation required.
    public static partial class MetroCityChecks
    {
        public static void RunReplayPerfBefore() { ReplayPerfRunner.Begin(false); }
        public static void RunReplayPerfAfter() { ReplayPerfRunner.Begin(true); }

        [Serializable] sealed class ReplayPerfSeries
        {
            public string scenario;
            public int calls, changedTransforms, gc0, gc1, gc2;
            public long allocatedBytes;
            public double totalMilliseconds, meanMicroseconds, p95Microseconds, p99Microseconds;
            public double[] callMicroseconds;
        }
        [Serializable] sealed class ReplayPerfReport
        {
            public bool success, after, batchMode, development, profilerEnabled, deepProfiling;
            public string utc, unityVersion, os, cpu, gpu, graphicsApi, mode, clipHash, poseHash, vertexHash, sourceHash;
            public int screenWidth, screenHeight, replayWidth, replayHeight, warmupCalls, callsPerSeries;
            public long stopwatchFrequency, managedMemoryBefore, managedMemoryAfter, unityMemoryBefore, unityMemoryAfter;
            public double runSeconds, positiveMeanRatio, zeroMeanRatio;
            public ReplayPerfSeries positiveDelta, zeroDelta;
            public string[] checks, images, errors;
        }
        sealed class ReplayPerfPose
        {
            public Transform[] nodes;
            public Vector3[] position, scale;
            public Quaternion[] rotation;
            public Matrix4x4 projection;
            public float near, far, fov, aspect;
            public ReplayPerfPose(MetroHighlightView replay)
            {
                nodes=new[]{replay.Rider,replay.Body,replay.Board}.Concat(replay.Bones).Concat(new[]{replay.ReplayCamera.transform}).ToArray();
                position=nodes.Select(t=>t.localPosition).ToArray();rotation=nodes.Select(t=>t.localRotation).ToArray();scale=nodes.Select(t=>t.localScale).ToArray();
                var c=replay.ReplayCamera;projection=c.projectionMatrix;near=c.nearClipPlane;far=c.farClipPlane;fov=c.fieldOfView;aspect=c.aspect;
            }
            public void ResetFlags() { foreach(var t in nodes)t.hasChanged=false; }
            public int Changed() { int count=0;foreach(var t in nodes)if(t.hasChanged)count++;return count; }
            public void Verify(MetroHighlightView replay)
            {
                for(int i=0;i<nodes.Length;i++)Require(nodes[i].localPosition.Equals(position[i])&&nodes[i].localRotation.Equals(rotation[i])&&nodes[i].localScale.Equals(scale[i]),"Replay hold changed exact actor/bone/camera transform "+i);
                var c=replay.ReplayCamera;
                Require(c.projectionMatrix.Equals(projection)&&c.nearClipPlane==near&&c.farClipPlane==far&&c.fieldOfView==fov&&c.aspect==aspect,"Replay hold changed camera/frustum");
            }
        }

        [InitializeOnLoad] static class ReplayPerfRunner
        {
            const string Key="MetroDrift.QA.ReplayPerf",AfterKey=Key+".After";
            const int Warmup=12,Calls=96;
            static double began;
            static bool running;
            static ReplayPerfReport report;
            static ReplayPerfRunner() { if(SessionState.GetBool(Key,false))EditorApplication.delayCall+=Attach; }
            public static void Begin(bool after)
            {
                Require(!EditorApplication.isPlaying,"Run benchmark in a fresh Editor session");
                SessionState.SetBool(Key,true);SessionState.SetBool(AfterKey,after);
                EditorSceneManager.OpenScene(MetroProjectSetup.ScenePath);Attach();EditorApplication.EnterPlaymode();
            }
            static void Attach()
            {
                began=EditorApplication.timeSinceStartup;running=false;
                EditorApplication.update-=Update;EditorApplication.update+=Update;
                Application.logMessageReceived-=LogError;Application.logMessageReceived+=LogError;
            }
            static void LogError(string message,string stack,LogType type)
            { if(type==LogType.Error||type==LogType.Assert||type==LogType.Exception)Errors.Add(message+"\n"+stack); }
            static void Update()
            {
                if(running)return;
                if(EditorApplication.timeSinceStartup-began>180){Complete(new TimeoutException("Replay benchmark Play startup timeout"));return;}
                if(!EditorApplication.isPlaying)return;
                var game=UnityEngine.Object.FindAnyObjectByType<MetroGame>();if(!game||!game.presentation||game.Product==null)return;
                running=true;Checks.Clear();Images.Clear();Errors.Clear();
                try { Measure(game);Complete(null); }catch(Exception error){Complete(error);}
            }
            static void Measure(MetroGame game)
            {
                report=new ReplayPerfReport {
                    after=SessionState.GetBool(AfterKey,false),utc=DateTime.UtcNow.ToString("O"),unityVersion=Application.unityVersion,
                    os=SystemInfo.operatingSystem,cpu=SystemInfo.processorType,gpu=SystemInfo.graphicsDeviceName,graphicsApi=SystemInfo.graphicsDeviceType.ToString(),
                    batchMode=Application.isBatchMode,development=UnityEngine.Debug.isDebugBuild,profilerEnabled=Profiler.enabled,deepProfiling=UnityEditorInternal.ProfilerDriver.deepProfiling,
                    mode="Editor Play Mode CPU Tick microbenchmark; not render-frame/GPU/mobile FPS",screenWidth=Screen.width,screenHeight=Screen.height,
                    replayWidth=512,replayHeight=768,warmupCalls=Warmup,callsPerSeries=Calls,stopwatchFrequency=Stopwatch.Frequency,
                    sourceHash=Hash(File.ReadAllBytes(Path.Combine(Application.dataPath,"MetroDrift/Runtime/MetroHighlightView.cs")))
                };
                Require(!report.profilerEnabled&&!report.deepProfiling,"Disable Profiler and Deep Profiling for paired call-cost measurements");
                bool previousQa=game.QaMode;game.QaMode=true;
                string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-ReplayPerf-"+Guid.NewGuid().ToString("N"));
                try
                {
                    if(Application.isBatchMode)Check(AudioListener.volume==0,"Replay benchmark batch audio starts muted");
                    game.Product.UseTestStore(directory,"{\"wallet\":5000,\"best\":11}");game.Product.OpenHome();
                    CityStart(game,true);CityHighEntry(game,120);
                    int guard=2400;while(!game.Run.Grounded&&guard-->0)CityStep(game,120);
                    Require(guard>0&&game.Run.CleanCity180s==1,"Replay benchmark requires real high-ramp180 clean landing");
                    CityUntil(game,110,120);game.EndProductRun();game.presentation.Sync(game.Run);game.SyncGhostAfterPresentation();
                    var clip=game.Highlights;Require(clip&&clip.Available&&clip.ClipCount>2,"Real P4 recorded clip unavailable");
                    string profile=game.Product.Profile.ToJson(),record=ClipHash(clip);int score=game.Run.Score,bonus=game.Run.CityTrickBonusScore;
                    game.Product.ResultHighlightButton.onClick.Invoke();var replay=game.Product.HighlightView;
                    Require(replay&&replay.Playing&&replay.Bones.Length==13,"Real replay UI did not open13-bone clone");
                    replay.ApplySample(clip.EndTime);report.clipHash=record;
                    var pose=new ReplayPerfPose(replay);report.poseHash=PoseHash(pose);report.vertexHash=VertexHash(replay);
                    replay.RenderNow();CaptureReplayTarget(replay,"p7-replay-perf-"+(report.after?"after":"before")+"-start.png","P7 real final pose before measurement");
                    report.managedMemoryBefore=GC.GetTotalMemory(false);report.unityMemoryBefore=Profiler.GetTotalAllocatedMemoryLong();
                    report.positiveDelta=Series(replay,pose,1f/60,"EndTime Tick(1/60)");
                    report.zeroDelta=Series(replay,pose,0,"EndTime Tick(0)");
                    report.managedMemoryAfter=GC.GetTotalMemory(false);report.unityMemoryAfter=Profiler.GetTotalAllocatedMemoryLong();
                    pose.Verify(replay);Require(replay.PlaybackTime==clip.EndTime,"EndTime hold advanced recording time");
                    Require(report.vertexHash==VertexHash(replay),"Hold changed actual drawn world vertices or triangle indices");
                    if(report.after)Require(report.positiveDelta.changedTransforms==0&&report.zeroDelta.changedTransforms==0,"Optimized unchanged-time Tick still writes transforms");
                    replay.RenderNow();CaptureReplayTarget(replay,"p7-replay-perf-"+(report.after?"after":"before")+"-end.png","P7 real final pose after measurement");
                    Check(record==ClipHash(clip)&&profile==game.Product.Profile.ToJson()&&score==game.Run.Score&&bonus==game.Run.CityTrickBonusScore,"Measured hold preserves entire recorded clip, profile, score and bonus");
                    // Moving control is outside measurement: held-time optimization must retain real playback.
                    replay.ApplySample((clip.StartTime+clip.EndTime)*.5f);float time=replay.PlaybackTime;
                    var moving=new ReplayPerfPose(replay);moving.ResetFlags();replay.Tick(.04f);
                    Require(replay.PlaybackTime>time&&moving.Changed()>0,"Moving playback stopped after hold optimization");CheckReplayGeometry(replay,"P7 moving playback control");
                    game.Product.HighlightCloseButton.onClick.Invoke();
                    Check(!replay.Playing&&record==ClipHash(clip)&&profile==game.Product.Profile.ToJson(),"Actual close UI ends replay without modifying clip/profile");
                    if(Application.isBatchMode)Check(AudioListener.volume==0,"Replay benchmark batch audio ends muted");
                    if(report.after)Compare();
                }
                finally { game.Product.RestoreDefaultStore();game.QaMode=previousQa; }
            }
            static ReplayPerfSeries Series(MetroHighlightView replay,ReplayPerfPose pose,float delta,string scenario)
            {
                // All arrays/objects, JIT/API warmup and flag inspection are outside measured calls.
                var result=new ReplayPerfSeries{scenario=scenario,calls=Calls,callMicroseconds=new double[Calls]};
                var ticks=new long[Calls];GC.GetAllocatedBytesForCurrentThread();Stopwatch.GetTimestamp();
                for(int i=0;i<Warmup;i++)replay.Tick(delta);
                pose.Verify(replay);pose.ResetFlags();replay.Tick(delta);result.changedTransforms=pose.Changed();
                int g0=GC.CollectionCount(0),g1=GC.CollectionCount(1),g2=GC.CollectionCount(2);
                long bytes=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<Calls;i++) { long start=Stopwatch.GetTimestamp();replay.Tick(delta);ticks[i]=Stopwatch.GetTimestamp()-start; }
                result.allocatedBytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
                result.gc0=GC.CollectionCount(0)-g0;result.gc1=GC.CollectionCount(1)-g1;result.gc2=GC.CollectionCount(2)-g2;
                for(int i=0;i<Calls;i++){result.callMicroseconds[i]=ticks[i]*1e6/Stopwatch.Frequency;result.totalMilliseconds+=ticks[i]*1000.0/Stopwatch.Frequency;}
                result.meanMicroseconds=result.totalMilliseconds*1000/Calls;
                var sorted=(double[])result.callMicroseconds.Clone();Array.Sort(sorted);
                result.p95Microseconds=sorted[(int)Math.Ceiling(Calls*.95)-1];result.p99Microseconds=sorted[(int)Math.Ceiling(Calls*.99)-1];
                pose.Verify(replay);return result;
            }
            static void Compare()
            {
                string path=Path.Combine(Output,"p7-replay-perf-before-results.json");Require(File.Exists(path),"Archived baseline report required");
                var before=JsonUtility.FromJson<ReplayPerfReport>(File.ReadAllText(path));
                Require(before.success&&!before.after&&before.unityVersion==report.unityVersion&&before.os==report.os&&before.cpu==report.cpu&&before.gpu==report.gpu&&before.graphicsApi==report.graphicsApi&&
                    before.screenWidth==report.screenWidth&&before.screenHeight==report.screenHeight&&before.batchMode==report.batchMode&&before.development==report.development&&
                    before.warmupCalls==Warmup&&before.callsPerSeries==Calls&&before.clipHash==report.clipHash&&before.poseHash==report.poseHash&&before.vertexHash==report.vertexHash,"Before/after environments or actual recorded/final poses differ");
                Require(!before.profilerEnabled&&!before.deepProfiling,"Baseline profiler overhead differs");
                report.positiveMeanRatio=report.positiveDelta.meanMicroseconds/before.positiveDelta.meanMicroseconds;
                report.zeroMeanRatio=report.zeroDelta.meanMicroseconds/before.zeroDelta.meanMicroseconds;
                Check(true,"Paired Editor call CPU/GC evidence recorded; ratios are measurements, not mobile FPS or frame-time acceptance");
            }
            static void Complete(Exception error)
            {
                SessionState.SetBool(Key,false);EditorApplication.update-=Update;Application.logMessageReceived-=LogError;
                if(error!=null)Errors.Add(error.ToString());
                if(report==null)report=new ReplayPerfReport{after=SessionState.GetBool(AfterKey,false),utc=DateTime.UtcNow.ToString("O")};
                report.runSeconds=EditorApplication.timeSinceStartup-began;report.success=Errors.Count==0;
                report.checks=Checks.ToArray();report.images=Images.ToArray();report.errors=Errors.ToArray();Directory.CreateDirectory(Output);
                File.WriteAllText(Path.Combine(Output,"p7-replay-perf-"+(report.after?"after":"before")+"-results.json"),JsonUtility.ToJson(report,true));
                if(Application.isBatchMode)EditorApplication.Exit(report.success?0:1);else { EditorApplication.ExitPlaymode();if(error!=null)UnityEngine.Debug.LogException(error); }
            }
            static string Hash(byte[] bytes) { using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-",""); }
            static void Write(BinaryWriter writer,MetroGhostTransform t)
            { writer.Write(t.Position.x);writer.Write(t.Position.y);writer.Write(t.Position.z);writer.Write(t.Rotation.x);writer.Write(t.Rotation.y);writer.Write(t.Rotation.z);writer.Write(t.Rotation.w); }
            static string ClipHash(MetroRunHighlights clip)
            {
                using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
                {
                    writer.Write(clip.Available);writer.Write(clip.ClipCount);writer.Write(clip.StartTime);writer.Write(clip.EndTime);writer.Write((int)clip.BestAction);
                    for(int i=0;i<clip.ClipCount;i++){var s=clip.ClipSample(i);writer.Write(s.Time);writer.Write(s.Distance);Write(writer,s.Rider);Write(writer,s.Body);Write(writer,s.Board);foreach(var b in s.Bones)Write(writer,b);}
                    writer.Flush();return Hash(stream.ToArray());
                }
            }
            static string PoseHash(ReplayPerfPose pose)
            {
                using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
                {
                    for(int i=0;i<pose.nodes.Length;i++){Write(writer,new MetroGhostTransform{Position=pose.position[i],Rotation=pose.rotation[i]});writer.Write(pose.scale[i].x);writer.Write(pose.scale[i].y);writer.Write(pose.scale[i].z);}
                    for(int i=0;i<16;i++)writer.Write(pose.projection[i]);writer.Write(pose.near);writer.Write(pose.far);writer.Write(pose.fov);writer.Write(pose.aspect);writer.Flush();return Hash(stream.ToArray());
                }
            }
            static string VertexHash(MetroHighlightView replay)
            {
                // Independent CPU skin oracle; this expensive validation is never timed.
                using(var stream=new MemoryStream())using(var writer=new BinaryWriter(stream))
                {
                    foreach(var renderer in replay.Rider.GetComponentsInChildren<Renderer>(true))
                    {
                        if(!renderer.enabled||!renderer.gameObject.activeInHierarchy)continue;
                        Vector3[] world;Mesh mesh;
                        if(renderer is SkinnedMeshRenderer skin){mesh=skin.sharedMesh;world=MetroChecks.SkinnedWorldVertices(skin).ToArray();}
                        else {var filter=renderer.GetComponent<MeshFilter>();if(!filter||!filter.sharedMesh)continue;mesh=filter.sharedMesh;world=mesh.vertices.Select(renderer.transform.TransformPoint).ToArray();}
                        writer.Write(renderer.name);var indices=mesh.triangles;writer.Write(indices.Length);foreach(int index in indices)writer.Write(index);
                        foreach(int index in indices.Distinct()){var v=world[index];writer.Write(index);writer.Write(v.x);writer.Write(v.y);writer.Write(v.z);}
                    }
                    writer.Flush();return Hash(stream.ToArray());
                }
            }
        }
    }
}
