using System;
using System.Collections.Generic;
using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernStadium3D
    {
        private readonly List<ModernReplayFrame> replayFrames=new List<ModernReplayFrame>(82);
        private string replayMatchId="";
        private int replayPosition=-1;
        private float replaySample=-1,replayCursor;
        private ModernReplayClip playback;
        public ModernReplayClip LastGoalReplay {get;private set;}
        // Active means the recorded presentation owns the field, even while paused or at its end.
        public bool IsReplayPlaying {get;private set;}
        public bool ReplayPaused {get;private set;}
        public float ReplaySpeed {get;private set;}=.5f;
        public int ReplayCameraMode {get;private set;}
        public float ReplayDuration=>playback==null?0:playback.Duration;
        public float ReplayTime=>replayCursor;
        public bool ReplayEnded=>IsReplayPlaying&&replayCursor>=ReplayDuration;
        public float ReplayProgress=>playback==null||playback.Duration<=0?0:Mathf.Clamp01(replayCursor/playback.Duration);
        private Vector3 replaySidePosition;
        private Quaternion replaySideRotation;
        private float replaySideAspect=-1;
        private void ObserveReplay()
        {
            if(match==null||!match.OnPitch||IsReplayPlaying)return;
            if(replayMatchId!=match.MatchId||replayPosition!=match.Position)
            {replayFrames.Clear();replayMatchId=match.MatchId;replayPosition=match.Position;replaySample=-1;LastGoalReplay=null;}
            if(match.Phase!=ModernPhase.Kick&&match.Phase!=ModernPhase.Flight&&match.Phase!=ModernPhase.ReturnPass&&match.Phase!=ModernPhase.Rebound&&match.Phase!=ModernPhase.Result)return;
            float clock=(float)match.MotionTime;
            bool goal=match.Phase==ModernPhase.Result&&match.Result.StartsWith("GOOOL",StringComparison.Ordinal);
            if(match.Phase==ModernPhase.Result&&(!goal||LastGoalReplay!=null))return;
            if(replaySample>=0&&clock-replaySample<.049f&&!goal)return;
            replaySample=clock;
            var poses=new ModernActorPose[actors.Length];for(int i=0;i<actors.Length;i++)poses[i]=actors[i].CaptureReplayPose();
            replayFrames.Add(new ModernReplayFrame{time=clock,actors=poses,ball=Ball.localPosition,ballRotation=Ball.localRotation,camera=SceneCamera.transform.localPosition,cameraRotation=SceneCamera.transform.localRotation,fov=SceneCamera.fieldOfView});
            while(replayFrames.Count>80)replayFrames.RemoveAt(0);
            // Aim can last several seconds without sampling. Keep the actual recent time
            // window as well as the frame bound, so a long chain still yields a valid clip.
            while(replayFrames.Count>1&&replayFrames[0].time<clock-4f)replayFrames.RemoveAt(0);
            if(goal&&replayFrames.Count>1)
            {
                var clip=new ModernReplayClip{matchId=match.MatchId,position=match.Position,scenario=match.ScenarioId,weather=(int)match.Weather,shirtNumber=profile==null?10:profile.shirtNumber,outfit=profile==null?0:profile.outfit,identityVersion=1,clubId=profile==null?0:profile.clubId,frames=replayFrames.ToArray()};
                if(clip.Valid())LastGoalReplay=clip;
            }
        }
        public bool StartReplay(ModernReplayClip clip=null)
        {
            clip=clip??LastGoalReplay;
            if(clip==null||!clip.Valid()||actors==null)return false;
            foreach(var frame in clip.frames)for(int i=0;i<actors.Length;i++)if(frame.actors[i].positions.Length!=actors[i].SourceBoneCount)return false;
            playback=clip;replayCursor=0;ReplayPaused=false;ReplaySpeed=.5f;ReplayCameraMode=0;IsReplayPlaying=true;
            replaySideAspect=-1;ConfigureReplaySideCamera();ApplyReplay();return true;
        }
        public void StopReplay(){IsReplayPlaying=false;ReplayPaused=false;playback=null;replayCursor=0;cameraReady=false;presentationReady=false;}
        public bool SeekReplay(float normalized)
        {
            if(!IsReplayPlaying||!ModernActorPose.Good(normalized))return false;
            replayCursor=Mathf.Clamp01(normalized)*ReplayDuration;ReplayPaused=true;ApplyReplay();return true;
        }
        public void SetReplayPaused(bool paused)
        {
            if(!IsReplayPlaying)return;
            if(!paused&&ReplayEnded)replayCursor=0;
            ReplayPaused=paused;
        }
        public bool SetReplaySpeed(float speed)
        {
            if(!IsReplayPlaying||(speed!=.25f&&speed!=.5f&&speed!=1f))return false;
            ReplaySpeed=speed;return true;
        }
        public bool SetReplayCamera(int mode)
        {
            if(!IsReplayPlaying||mode<0||mode>1)return false;
            ReplayCameraMode=mode;ApplyReplay();return true;
        }
        public bool TickReplay(float dt)
        {
            if(!IsReplayPlaying)return false;
            if(ReplayPaused||float.IsNaN(dt)||float.IsInfinity(dt)||dt<0)return true;
            replayCursor=Mathf.Min(ReplayDuration,replayCursor+Mathf.Min(.1f,dt)*ReplaySpeed);
            if(ReplayEnded)ReplayPaused=true;
            return true;
        }
        private void ConfigureReplaySideCamera()
        {
            if(Mathf.Approximately(replaySideAspect,SceneCamera.aspect))return;
            replaySideAspect=SceneCamera.aspect;
            // A stable second camera sees the same recorded skeletons and ball, never a resimulation.
            // Fit the clip's real extents once, including the goal mouth and each active actor's head.
            var bounds=new Bounds(playback.frames[0].ball,Vector3.one*.4f);
            float goalWidth=(float)ModernMatch.GoalHalfWidth*WorldWidthScale;
            float goalHeight=(float)ModernMatch.GoalHeight*WorldHeightScale;
            bounds.Encapsulate(new Vector3(-goalWidth,0,WorldDepthScale));
            bounds.Encapsulate(new Vector3(goalWidth,goalHeight,WorldDepthScale));
            foreach(var frame in playback.frames)
            {
                bounds.Encapsulate(frame.ball+Vector3.one*.2f);bounds.Encapsulate(frame.ball-Vector3.one*.2f);
                foreach(var pose in frame.actors)if(pose.active)
                {bounds.Encapsulate(pose.rootPosition);bounds.Encapsulate(pose.rootPosition+Vector3.up*1.95f);}
            }
            // The stadium's finished home end is behind the goal. Keep this elevated angle
            // looking into that end rather than exposing the unbuilt open touchline.
            Vector3 focus=bounds.center,forward=new Vector3(.20f,-.36f,.91f).normalized;
            replaySideRotation=Quaternion.LookRotation(forward,Vector3.up);
            float tangent=Mathf.Tan(52*Mathf.Deg2Rad*.5f),aspect=Mathf.Max(.2f,SceneCamera.aspect),distance=6;
            Quaternion inverse=Quaternion.Inverse(replaySideRotation);
            for(int i=0;i<8;i++)
            {
                Vector3 corner=bounds.center+Vector3.Scale(bounds.extents,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
                Vector3 local=inverse*(corner-focus);
                distance=Mathf.Max(distance,Mathf.Abs(local.x)*1.12f/(tangent*aspect)-local.z,Mathf.Abs(local.y)*1.12f/tangent-local.z);
            }
            replaySidePosition=focus-forward*(distance+.35f);
        }
        private void ApplyReplay()
        {
            if(playback==null)return;
            float time=playback.frames[0].time+replayCursor;
            var a=playback.frames[0];var b=a;
            foreach(var frame in playback.frames){b=frame;if(frame.time>=time)break;a=frame;}
            float blend=b.time>a.time?Mathf.Clamp01((time-a.time)/(b.time-a.time)):0;
            for(int i=0;i<actors.Length;i++)actors[i].ApplyReplayPose(a.actors[i],b.actors[i],blend);
            Ball.localPosition=Vector3.Lerp(a.ball,b.ball,blend);Ball.localRotation=Quaternion.Slerp(a.ballRotation,b.ballRotation,blend);
            if(ReplayCameraMode==0)
            {SceneCamera.transform.localPosition=Vector3.Lerp(a.camera,b.camera,blend);SceneCamera.transform.localRotation=Quaternion.Slerp(a.cameraRotation,b.cameraRotation,blend);SceneCamera.fieldOfView=Mathf.Lerp(a.fov,b.fov,blend);}
            else
            {ConfigureReplaySideCamera();SceneCamera.transform.localPosition=replaySidePosition;SceneCamera.transform.localRotation=replaySideRotation;SceneCamera.fieldOfView=52;}
        }
    }
}
