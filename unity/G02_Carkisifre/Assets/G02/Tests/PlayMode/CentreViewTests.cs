using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.TestTools;

namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        private GameObject root;
        private CompetitionCentre centre;
        private Button Button(string name){return root.GetComponentsInChildren<Button>().Single(b=>b.name==name);}
        private void Click(string name)
        {
            var button=Button(name);Assert.IsTrue(button.interactable,name);Canvas.ForceUpdateCanvases();
            var rect=(RectTransform)button.transform;var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,position=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center))};
            var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.IsNotEmpty(hits,name);
            Assert.AreEqual(button,hits[0].gameObject.GetComponentInParent<Button>(),"Topmost target: "+name);
            ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
        }
        [UnitySetUp] public IEnumerator SetUp(){root=new GameObject("Centre Test");root.SetActive(false);centre=root.AddComponent<CompetitionCentre>();centre.PersistenceEnabled=false;centre.PreferencesEnabled=false;root.SetActive(true);yield return null;yield return null;}
        [UnityTearDown] public IEnumerator TearDown(){UnityEngine.Object.Destroy(root);yield return null;}

        [UnityTest] public IEnumerator LobbyRulesStartAndDoubleTapCreateOnlyOneMatch()
        {
            Assert.AreEqual(CentreScreen.Lobby,centre.ScreenState);Assert.IsNull(centre.GameView);
            Assert.AreEqual(3,root.GetComponentsInChildren<StudioPanel>().Count(p=>p.name.StartsWith("Lobby Seat ")));
            Click("Nasıl oynanır");yield return null;Assert.AreEqual(CentreScreen.Rules,centre.ScreenState);
            Assert.AreEqual(4,root.GetComponentsInChildren<StudioPanel>().Count(p=>p.name.StartsWith("Rule ")));
            var stale=Button("ANLADIM, BAŞLA");Click("ANLADIM, BAŞLA");Guid id=centre.Match.Session.RoundId;stale.onClick.Invoke();yield return null;
            Assert.AreEqual(id,centre.Match.Session.RoundId);Assert.AreEqual(1,root.GetComponentsInChildren<BotGameView>().Length);Assert.AreEqual(CentreScreen.Playing,centre.ScreenState);
        }
        [UnityTest] public IEnumerator PauseBlocksUnderlyingCommandsAndExitStopsOldMatch()
        {
            Click("BOTLARLA DENE");yield return null;
            var puzzle=new Puzzle("pause","Test","BAR");centre.GameView.AttachMatch(new MatchController(new[]{puzzle},new RoundSession(puzzle,true,()=>0)));
            yield return null;Canvas.ForceUpdateCanvases();
            var wheel = root.GetComponentInChildren<WheelSpinInput>();
            var pointer = BeginWheelPress(wheel, Vector2.zero);
            ExecuteEvents.Execute(pointer.pointerPress, pointer, ExecuteEvents.pointerUpHandler);
            Assert.AreEqual(Phase.Spinning, centre.Match.Session.State);
            yield return null;Click("Duraklat");yield return null;
            var old=centre.Match;float progress=old.SpinProgress;int token=old.Session.PendingSpinToken;
            Button("Çöz").onClick.Invoke();yield return new WaitForSecondsRealtime(1);
            Assert.AreEqual(progress,old.SpinProgress,.001);Assert.AreEqual(token,old.Session.PendingSpinToken);Assert.AreEqual(Phase.Spinning,old.Session.State);
            Click("Devam et");yield return new WaitForSecondsRealtime(GamePacing.SpinSeconds+.2f);Assert.AreEqual(Phase.Consonant,old.Session.State);
            Click("Duraklat");yield return null;Click("Ana menü");yield return null;Assert.AreEqual(CentreScreen.ConfirmExit,centre.ScreenState);
            Click("Vazgeç");yield return null;Assert.IsTrue(old.Paused);Click("Ana menü");yield return null;Click("Maçı bitir");yield return null;
            Assert.IsTrue(old.Stopped);Assert.IsNull(centre.GameView);Assert.AreEqual(CentreScreen.Lobby,centre.ScreenState);
            Click("BOTLARLA DENE");yield return null;Assert.AreNotEqual(old.Session.RoundId,centre.Match.Session.RoundId);
            Assert.IsFalse(old.Human(MatchAction.Guess,'B'));Assert.AreEqual(1,centre.Match.Session.RoundNumber);Assert.AreEqual(0,centre.Match.Session.PlayerBank(0));
        }
        private MatchController FinishedMatch(bool botWins,bool humanWins=false,bool withFinal=false)
        {
            var puzzle=new Puzzle("main-test","Test","BAR");var match=new MatchController(new[]{puzzle},new RoundSession(puzzle,true,()=>0),withFinal:withFinal,finals:FinalUiContent);long seq=100;
            for(int seat=0;seat<3;seat++){
                if((botWins&&seat==1)||(humanWins&&seat==0)){Send(match,seat,++seq,MatchAction.Spin);match.Advance(GamePacing.SpinSeconds+.01f);Send(match,seat,++seq,MatchAction.Guess,'B');}
                Send(match,seat,++seq,MatchAction.OpenSolution);Send(match,seat,++seq,MatchAction.Submit,text:"BAR");
                if(seat<2)Assert.IsTrue(match.Human(MatchAction.NextRound));
            }return match;
        }
        private void Send(MatchController m,int actor,long seq,MatchAction action,char letter='\0',string text=null)
        {Assert.IsTrue(m.Apply(new MatchCommand{Round=m.Session.RoundId,Turn=m.Session.TurnId,Actor=actor,Sequence=seq,Action=action,Letter=letter,Text=text}));}
        [UnityTest] public IEnumerator ResultPodiumUsesBotWinnerAndRestartClearsMatch()
        {
            Click("BOTLARLA DENE");yield return null;centre.GameView.AttachMatch(FinishedMatch(true));yield return null;yield return null;
            Assert.AreEqual(CentreScreen.Results,centre.ScreenState);Assert.AreEqual(3,root.GetComponentsInChildren<StudioPanel>().Count(p=>p.name.StartsWith("Podium Seat ")));
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t=>t.text=="ADA KAZANDI!"));
            var podium=root.GetComponentsInChildren<StudioPanel>().Single(p=>p.name=="Podium Seat 1");Assert.IsTrue(podium.GetComponentsInChildren<Text>().Any(t=>t.text=="100"));
            yield return Capture("g0207-results-bot-win",480,900);
            Click("YENİDEN YARIŞ");yield return null;Assert.AreEqual(CentreScreen.Playing,centre.ScreenState);Assert.AreEqual(0,centre.Match.Session.PlayerBank(1));
            centre.GameView.AttachMatch(FinishedMatch(false,true));yield return null;yield return null;
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t=>t.text=="SEN KAZANDIN!"));
            yield return Capture("g0207-results-human-win",480,900);
            yield return Capture("g0207-results-human-win-compact",480,720);
        }
        [UnityTest] public IEnumerator CentreScreensRenderAtTallAndCompactSizes()
        {
            yield return Capture("g0207-menu",480,900);yield return Capture("g0207-menu-compact",480,720);
            Click("Nasıl oynanır");yield return null;yield return Capture("g0207-rules",480,900);yield return Capture("g0207-rules-compact",480,720);
            Click("ANLADIM, BAŞLA");yield return null;Click("Duraklat");yield return null;yield return Capture("g0207-pause",480,900);yield return Capture("g0207-pause-compact",480,720);
            Click("Devam et");yield return null;centre.GameView.AttachMatch(FinishedMatch(false));yield return null;yield return null;
            Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t=>t.text.StartsWith("BERABERE")));
            yield return Capture("g0207-results",480,900);yield return Capture("g0207-results-compact",480,720);
            Click("Ana menü");yield return null;Assert.IsNull(centre.GameView);Assert.AreEqual(CentreScreen.Lobby,centre.ScreenState);
        }
        private IEnumerator Capture(string file,int width,int height,bool scrollAware=false)
        {
            var canvas=root.GetComponentsInChildren<Canvas>().Single(c=>c.name=="Centre Canvas");var scaler=canvas.GetComponent<CanvasScaler>();var camera=Camera.main;
            var safe=(RectTransform)canvas.transform.Find("Centre Safe Area");var target=new RenderTexture(width,height,24){antiAliasing=4};target.Create();
            centre.enabled=false;scaler.enabled=false;camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;canvas.scaleFactor=1;
            safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();yield return null;
            typeof(CompetitionCentre).GetMethod("Draw",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(centre,null);Canvas.ForceUpdateCanvases();yield return null;
            var bounds=new Vector3[4];safe.GetWorldCorners(bounds);
            foreach(var button in canvas.GetComponentsInChildren<Button>()){
                if(scrollAware&&button.GetComponentInParent<ScrollRect>()!=null)continue;
                var corners=new Vector3[4];((RectTransform)button.transform).GetWorldCorners(corners);
                Assert.GreaterOrEqual(corners[0].x,bounds[0].x-.01f,button.name);Assert.LessOrEqual(corners[2].x,bounds[2].x+.01f,button.name);
                Assert.GreaterOrEqual(corners[0].y,bounds[0].y-.01f,button.name);Assert.LessOrEqual(corners[2].y,bounds[2].y+.01f,button.name);
            }
            foreach(var text in canvas.GetComponentsInChildren<Text>().Where(t=>t.enabled&&!String.IsNullOrEmpty(t.text))){
                if(scrollAware&&text.GetComponentInParent<ScrollRect>()!=null&&text.canvasRenderer.cull)continue;
                Assert.Greater(text.cachedTextGenerator.vertexCount,0,"Text clipped: "+text.text);
                Assert.LessOrEqual(text.preferredHeight,text.rectTransform.rect.height+1,"Text height: "+text.text);
            }
            camera.Render();var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(Application.dataPath,"../Tests/results/"+file+".png"),image.EncodeToPNG());
            RenderTexture.active=prior;camera.targetTexture=null;canvas.renderMode=RenderMode.ScreenSpaceOverlay;scaler.enabled=true;centre.enabled=true;target.Release();UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(image);
            yield return null;yield return null;
        }
    }
}
