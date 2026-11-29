using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        [UnityTest] public IEnumerator ProfileEditCareerAndStudioUseRealEmptyProgress()
        {
            Click("Profilim");yield return null;Assert.AreEqual(CentreScreen.Profile,centre.ScreenState);Assert.AreEqual(0,centre.Career.Data.completed);Assert.AreEqual(0,centre.Career.Data.xp);
            yield return Capture("g02-profile-b-empty",480,900,true);yield return Capture("g02-profile-b-compact",480,720,true);
            Click("Düzenle");yield return null;var input=root.GetComponentInChildren<InputField>();input.text="<b>AD</b>";Click("KAYDET");yield return null;Assert.AreEqual(CentreScreen.EditProfile,centre.ScreenState);
            input.text="Deniz Işık";Click("Robot");yield return null;yield return Capture("g02-profile-edit",480,900);yield return Capture("g02-profile-edit-keyboard-area",480,540);Assert.AreEqual("Deniz Işık",root.GetComponentInChildren<InputField>().text);
            Click("KAYDET");yield return null;Assert.AreEqual("DENİZ IŞIK",centre.Career.Data.name);Assert.AreEqual(2,centre.Career.Data.avatar);
            Click("KARİYER YOLUM");yield return null;Assert.AreEqual(CentreScreen.Career,centre.ScreenState);Assert.AreEqual(4,root.GetComponentsInChildren<Button>().Count(b=>b.name.Contains("KİLİTLİ")&&!b.interactable));
            yield return Capture("g02-career-b",480,900,true);yield return Capture("g02-career-b-compact",480,720,true);
            Click("YARIŞMAYA KATIL");yield return null;Assert.AreEqual(CentreScreen.Playing,centre.ScreenState);Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(t=>t.text.Contains("SIRADA SEN VARSIN")&&t.text.Contains("DENİZ IŞIK")));Assert.AreEqual(GamePacing.BotThinkSeconds,centre.GameView.BotDelay);
            // Use the established gameplay renderer for the full native studio screenshot.
            yield return CaptureStudio("g02-studio-a-turn",480,900);
        }
        private IEnumerator CaptureStudio(string name,int width,int height,Action verify=null)
        {
            centre.GameView.enabled=false;var gameCanvas=centre.GameView.GetComponentInChildren<Canvas>();var scale=gameCanvas.GetComponent<CanvasScaler>();var camera=Camera.main;var target=new RenderTexture(width,height,24);target.Create();camera.targetTexture=target;gameCanvas.renderMode=RenderMode.ScreenSpaceCamera;gameCanvas.worldCamera=camera;gameCanvas.planeDistance=1;scale.enabled=false;gameCanvas.scaleFactor=1;var safe=(RectTransform)gameCanvas.transform.Find("Safe area");safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;safe.offsetMin=safe.offsetMax=Vector2.zero;Canvas.ForceUpdateCanvases();yield return null;typeof(SoloGameView).GetMethod("Refresh",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(centre.GameView,null);typeof(SoloGameView).GetMethod("TickStudio",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(centre.GameView,null);Canvas.ForceUpdateCanvases();yield return null;
            verify?.Invoke();
            camera.Render();var prior=RenderTexture.active;RenderTexture.active=target;var image=new Texture2D(width,height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,width,height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(Application.dataPath,"../Tests/results/"+name+".png"),image.EncodeToPNG());RenderTexture.active=prior;camera.targetTexture=null;gameCanvas.renderMode=RenderMode.ScreenSpaceOverlay;scale.enabled=true;centre.GameView.enabled=true;target.Release();UnityEngine.Object.Destroy(target);UnityEngine.Object.Destroy(image);yield return null;
        }
        private IEnumerator NewPersistentCentre(string directory)
        {
            UnityEngine.Object.Destroy(root);yield return null;root=new GameObject("Career Persistence QA");root.SetActive(false);centre=root.AddComponent<CompetitionCentre>();centre.PersistenceEnabled=true;centre.PreferencesEnabled=false;centre.SavePath=Path.Combine(directory,"match.json");centre.CareerPath=Path.Combine(directory,"career.json");root.SetActive(true);yield return null;yield return null;
        }
        private void DeleteCareerFixture(string directory)
        {centre.PersistenceEnabled=false;if(Directory.Exists(directory))Directory.Delete(directory,true);}
        [UnityTest] public IEnumerator ReducedMotionKeepsTurnInformationWithoutPanelPulse()
        {
            centre.PersistenceEnabled=true;typeof(CompetitionCentre).GetMethod("Draw",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(centre,null);yield return null;Click("Ayarlar");yield return null;Click("Hareket: Normal");yield return null;Click("Ana menü");yield return null;Click("BOTLARLA DENE");yield return null;yield return null;Assert.IsTrue(centre.GameView.StudioMotionReduced);var state=centre.GameView.transform.Find("G02 Studio Canvas/Safe area/State message");Assert.AreEqual(Vector3.one,state.localScale);Assert.IsTrue(state.GetComponentInChildren<Text>().text.Contains("SIRADA SEN VARSIN"));centre.PersistenceEnabled=false;
        }
        [UnityTest] public IEnumerator CareerAwardPersistsAndResultReplayCannotDuplicateXp()
        {
            string directory=Path.Combine(Application.temporaryCachePath,"g02-career-qa-"+Guid.NewGuid());Directory.CreateDirectory(directory);yield return NewPersistentCentre(directory);
            Click("BOTLARLA DENE");yield return null;centre.GameView.AttachMatch(FinishedMatch(false,true));yield return null;yield return null;Assert.AreEqual(1,centre.Career.Data.completed);Assert.AreEqual(80,centre.Career.Data.xp);Assert.AreEqual(100,centre.Match.Session.PlayerBank(0));Guid id=centre.Match.MatchId;
            yield return Capture("g02-career-c-result",480,900);yield return Capture("g02-career-c-result-compact",480,720);Assert.AreEqual(80,centre.Career.Data.xp);Click("Ana menü");yield return null;
            Click("Profilim");yield return null;yield return Capture("g02-profile-b-after-win",480,900,true);Click("Ana menü");yield return null;centre.SaveProgress();
            yield return NewPersistentCentre(directory);Assert.AreEqual(1,centre.Career.Data.completed);Assert.AreEqual(80,centre.Career.Data.xp);Click("DEVAM ET");yield return null;Click("Devam et");yield return null;Assert.AreEqual(id,centre.Match.MatchId);Assert.AreEqual(CentreScreen.Results,centre.ScreenState);Assert.AreEqual(80,centre.Career.Data.xp);Assert.AreEqual(1,centre.Career.Data.records.Count);DeleteCareerFixture(directory);
        }
        [UnityTest] public IEnumerator FailedCareerWriteDoesNotGrantXpUntilRetrySucceeds()
        {
            string directory=Path.Combine(Application.temporaryCachePath,"g02-career-lock-"+Guid.NewGuid());Directory.CreateDirectory(directory);new CareerStore(Path.Combine(directory,"career.json")).Write(new CareerProgress());yield return NewPersistentCentre(directory);Click("BOTLARLA DENE");yield return null;
            using(var locked=new FileStream(Path.Combine(directory,"career.json"),FileMode.Open,FileAccess.ReadWrite,FileShare.None)){
                LogAssert.Expect(LogType.Warning,new Regex("G02 kariyer:.*"));centre.GameView.AttachMatch(FinishedMatch(false,true));yield return null;yield return null;Assert.AreEqual(0,centre.Career.Data.xp);Assert.AreEqual(0,centre.Career.Data.completed);
            }
            Click("Kaydı yeniden dene");yield return null;Assert.AreEqual(80,centre.Career.Data.xp);Assert.AreEqual(1,centre.Career.Data.completed);Assert.AreEqual(80,new CareerStore(Path.Combine(directory,"career.json")).Read().Data.xp);DeleteCareerFixture(directory);
        }

        [UnityTest]
        public IEnumerator UnpreparedFinalInCompletedSaveOpensFinalAfterResume()
        {
            string directory = Path.Combine(Application.temporaryCachePath, "g02-final-restore-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            var completed = FinishedMatch(false, true, true);
            Assert.That(completed.Final, Is.Null);
            new MatchStore(Path.Combine(directory, "match.json")).Write(new SavedGame { match = completed.Capture() });

            yield return NewPersistentCentre(directory);
            Click("DEVAM ET");
            yield return null;
            Click("Devam et");
            yield return null;

            Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.Final));
            Assert.That(centre.Match.Final.State, Is.EqualTo(FinalPhase.Category));
            Assert.That(centre.Career.Data.completed, Is.Zero);
            DeleteCareerFixture(directory);
        }

        [UnityTest]
        public IEnumerator FailedCareerResultSurvivesCancelledReplacementAndIsRetriedFromLobby()
        {
            string directory = Path.Combine(Application.temporaryCachePath, "g02-career-replace-" + Guid.NewGuid());
            Directory.CreateDirectory(directory);
            string careerPath = Path.Combine(directory, "career.json");
            string matchPath = Path.Combine(directory, "match.json");
            new CareerStore(careerPath).Write(new CareerProgress());
            yield return NewPersistentCentre(directory);
            Click("BOTLARLA DENE");
            yield return null;

            var completed = FinishedMatch(false, true);
            using (var locked = new FileStream(careerPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                var warning = new Regex("G02 kariyer:.*");
                LogAssert.Expect(LogType.Warning, warning);
                centre.GameView.AttachMatch(completed);
                yield return null;
                yield return null;

                LogAssert.Expect(LogType.Warning, warning);
                Click("YENİDEN YARIŞ");
                yield return null;
                Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.ConfirmNew));
                Assert.That(centre.Match, Is.SameAs(completed));
                Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(text => text.text.Contains("XP ve kariyer ilerlemesi kaybolacak")));

                LogAssert.Expect(LogType.Warning, warning);
                Click("Vazgeç");
                yield return null;
                Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.Results));
                Click("Ana menü");
                yield return null;
                Assert.That(new MatchStore(matchPath).Read().match.id, Is.EqualTo(completed.MatchId.ToString()));

                LogAssert.Expect(LogType.Warning, warning);
                Click("BOTLARLA DENE");
                yield return null;
                Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.ConfirmNew));
                Assert.IsTrue(root.GetComponentsInChildren<Text>().Any(text => text.text.Contains("XP ve kariyer ilerlemesi kaybolacak")));
                Click("Vazgeç");
                yield return null;
                Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.Lobby));
            }

            Click("BOTLARLA DENE");
            yield return null;
            Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.ConfirmNew));
            Assert.That(new CareerStore(careerPath).Read().Data.xp, Is.EqualTo(80));
            Click("YENİ MAÇ");
            yield return null;
            Assert.That(centre.ScreenState, Is.EqualTo(CentreScreen.Playing));
            Assert.That(centre.Match.MatchId, Is.Not.EqualTo(completed.MatchId));
            Assert.That(centre.Career.Data.completed, Is.EqualTo(1));
            DeleteCareerFixture(directory);
        }
    }
}
