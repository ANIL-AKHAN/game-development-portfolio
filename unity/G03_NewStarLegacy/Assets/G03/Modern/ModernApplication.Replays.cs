using System;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private ModernPitch galleryReplayPitch;
        private string persistedReplayKey="";
        private float nextReplaySaveAttempt;
        private Slider replayTimeline;
        private Text replayClock,replayPauseText,replayCameraText;
        private RectTransform replayFieldFrame;
        private Vector2 replayFieldAnchorMin;
        private ModernStadium3D ActiveReplayStadium=>galleryReplayPitch?galleryReplayPitch.Stadium:Pitch?Pitch.Stadium:null;
        private bool ReplayActive=>ActiveReplayStadium&&ActiveReplayStadium.IsReplayPlaying;
        private void SaveGoalReplay()
        {
            if(!Pitch||!Pitch.Stadium||Match.IsFixture)return;
            var clip=Pitch.Stadium.LastGoalReplay;if(clip==null)return;
            string key=clip.matchId+":"+clip.position;
            if(persistedReplayKey==key)return;
            if(Time.unscaledTime<nextReplaySaveAttempt)return;nextReplaySaveAttempt=Time.unscaledTime+.75f;
            if(ModernGoalMedia.Save(Store.DirectoryPath,clip))persistedReplayKey=key;
        }
        private void PlayCurrentGoal()
        {
            if(Match.Phase!=ModernPhase.Result||!Pitch||!Pitch.Stadium)return;
            Pitch.Cancel();if(Pitch.Stadium.StartReplay()){FieldControls();RefreshLabels();}
        }
        private void StopGoalReplay()
        {
            var stadium=ActiveReplayStadium;if(stadium)stadium.StopReplay();
            if(replayFieldFrame){replayFieldFrame.anchorMin=replayFieldAnchorMin;replayFieldFrame=null;}
            replayTimeline=null;replayClock=replayPauseText=replayCameraText=null;
            if(galleryReplayPitch){CloseModal();galleryReplayPitch=null;}
            else if(Pitch&&Match.OnPitch){FieldControls();Pitch.Prepare3D();RefreshLabels();}
        }
        private void PauseGoalReplay()
        {var stadium=ActiveReplayStadium;if(stadium&&stadium.IsReplayPlaying){stadium.SetReplayPaused(true);RefreshReplayControls();}}
        public void ViewGoalReplay(string matchId)
        {
            if(Match.Phase!=ModernPhase.Home||Match.Paused)return;
            var clip=ModernGoalMedia.LoadLatest(Store.DirectoryPath,matchId);if(clip==null)return;
            CloseModal();modal=Rect("Goal replay",safe,0,0,1,1);
            Panel(modal,"Replay shade",0,0,1,1,Bg);
            Label(modal,"GALERİ / GOL TEKRARI",.05f,.035f,.9f,.06f,23,Gold);
            var fixture=new ModernMatch(new ModernProfile());
            fixture.StartFixture(new ScenarioFixture{Id="open-play",Seed=2,Weather=(WeatherKind)clip.weather});fixture.Paused=true;
            var rect=Rect("Recorded goal field",modal,.025f,.13f,.95f,.50f);
            galleryReplayPitch=rect.gameObject.AddComponent<ModernPitch>();galleryReplayPitch.Preview=true;galleryReplayPitch.Match=fixture;
            Canvas.ForceUpdateCanvases();galleryReplayPitch.Prepare3D();
            if(!galleryReplayPitch.Stadium.StartReplay(clip)){CloseModal();galleryReplayPitch=null;return;}
            galleryReplayPitch.Prepare3D();
            var controls=Rect("Gallery replay controls",modal,.025f,.66f,.95f,.30f);
            Panel(controls,"Replay controls background",0,0,1,1,Surface);
            ReplayControls(controls,true);
        }
        private void ReplayControls(Transform parent,bool gallery)
        {
            if(!gallery)
            {
                // More room only during replay: the lower panel has two rows of reachable controls.
                var rect=parent as RectTransform;
                if(rect){rect.anchorMin=new Vector2(0,.01f);rect.anchorMax=new Vector2(1,.31f);rect.offsetMin=rect.offsetMax=Vector2.zero;}
                if(Pitch)
                {
                    var frame=Pitch.rectTransform.parent as RectTransform;
                    if(frame&&replayFieldFrame!=frame){replayFieldFrame=frame;replayFieldAnchorMin=frame.anchorMin;}
                    if(replayFieldFrame)replayFieldFrame.anchorMin=new Vector2(replayFieldFrame.anchorMin.x,.33f);
                }
                if(status)status.gameObject.SetActive(false);
            }
            replayClock=Label(parent,"",.05f,.015f,.90f,.105f,12,Muted);
            var track=Rect("Replay timeline",parent,.05f,.13f,.90f,.25f);
            var target=Panel(track,"Seek target",0,0,1,1,Surface);target.raycastTarget=true;
            var rail=Panel(track,"Timeline rail",0,.45f,1,.10f,Border);rail.raycastTarget=false;
            var fillArea=Rect("Timeline fill area",track,0,.45f,1,.10f);
            var fill=Panel(fillArea,"Timeline fill",0,0,1,1,Gold);fill.raycastTarget=false;
            var handleArea=Rect("Handle area",track,0,.31f,1,.38f);
            var handle=Panel(handleArea,"Seek handle",0,0,0,1,Gold);handle.raycastTarget=false;
            handle.rectTransform.sizeDelta=new Vector2(14,0);
            replayTimeline=track.gameObject.AddComponent<Slider>();replayTimeline.minValue=0;replayTimeline.maxValue=1;
            replayTimeline.targetGraphic=target;replayTimeline.fillRect=fill.rectTransform;replayTimeline.handleRect=handle.rectTransform;
            replayTimeline.navigation=new Navigation{mode=Navigation.Mode.None};
            replayTimeline.onValueChanged.AddListener(value=>{var stadium=ActiveReplayStadium;if(stadium&&stadium.SeekReplay(value))RefreshReplayControls();});
            var pause=Button(parent,"DURAKLAT",.05f,.40f,.27f,.25f,()=>{var stadium=ActiveReplayStadium;if(stadium){stadium.SetReplayPaused(!stadium.ReplayPaused);RefreshReplayControls();}},true,14);
            replayPauseText=pause.GetComponentInChildren<Text>();
            Button(parent,"0,25×",.34f,.40f,.19f,.25f,()=>ChangeReplaySpeed(.25f),false,14);
            Button(parent,"0,5×",.55f,.40f,.19f,.25f,()=>ChangeReplaySpeed(.5f),false,14);
            Button(parent,"1×",.76f,.40f,.19f,.25f,()=>ChangeReplaySpeed(1),false,14);
            var camera=Button(parent,"",.05f,.69f,.43f,.25f,()=>{var stadium=ActiveReplayStadium;if(stadium){stadium.SetReplayCamera(1-stadium.ReplayCameraMode);RefreshReplayControls();}},false,14);
            replayCameraText=camera.GetComponentInChildren<Text>();
            Button(parent,gallery?"GALERİYE DÖN":"TEKRARI BİTİR",.50f,.69f,.45f,.25f,StopGoalReplay,false,14);
            RefreshReplayControls();
        }
        private void ChangeReplaySpeed(float speed)
        {var stadium=ActiveReplayStadium;if(stadium&&stadium.SetReplaySpeed(speed))RefreshReplayControls();}
        private void RefreshReplayControls()
        {
            var stadium=ActiveReplayStadium;if(!stadium||!stadium.IsReplayPlaying)return;
            if(replayTimeline)replayTimeline.SetValueWithoutNotify(stadium.ReplayProgress);
            if(replayPauseText)replayPauseText.text=stadium.ReplayEnded?"BAŞTAN":stadium.ReplayPaused?"DEVAM ET":"DURAKLAT";
            if(replayCameraText)replayCameraText.text=stadium.ReplayCameraMode==0?"KAMERA · SAHA":"KAMERA · TRİBÜN";
            if(replayClock)replayClock.text=stadium.ReplayTime.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" / "+stadium.ReplayDuration.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture)+" sn  ·  "+stadium.ReplaySpeed.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"×"+(stadium.ReplayPaused?"  ·  DURDU":"");
        }
        private bool TickGoalReplay(float delta)
        {
            if(!ReplayActive)return false;
            if(presentationSuspended||Match.Paused)ActiveReplayStadium.SetReplayPaused(true);
            bool playing=ActiveReplayStadium.TickReplay(delta);
            RefreshReplayControls();
            if(!playing)
            {
                if(galleryReplayPitch){CloseModal();galleryReplayPitch=null;}
                else {FieldControls();RefreshLabels();}
            }
            return true;
        }
    }
}
