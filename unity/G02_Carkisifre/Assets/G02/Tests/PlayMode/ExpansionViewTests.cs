using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        [UnityTest] public IEnumerator SavedMatchRestartsAtPauseAndNewGameRequiresConfirmation()
        {
            string path=Path.Combine(Application.temporaryCachePath,"G02-qa-"+Guid.NewGuid()+".json");
            UnityEngine.Object.Destroy(root);yield return null;
            root=new GameObject("Persistence Test");root.SetActive(false);centre=root.AddComponent<CompetitionCentre>();centre.PersistenceEnabled=true;centre.PreferencesEnabled=false;centre.CareerPath=path+".career";centre.SavePath=path;root.SetActive(true);yield return null;yield return null;
            Click("BOTLARLA DENE");yield return null;centre.Match.Human(MatchAction.Spin);centre.Match.Advance(.7f);centre.PauseMatch();centre.SaveProgress();Guid id=centre.Match.MatchId;var round=centre.Match.Session.RoundId;float progress=centre.Match.SpinProgress;
            UnityEngine.Object.Destroy(root);yield return null;
            root=new GameObject("Restored Persistence Test");root.SetActive(false);centre=root.AddComponent<CompetitionCentre>();centre.PersistenceEnabled=true;centre.PreferencesEnabled=false;centre.CareerPath=path+".career";centre.SavePath=path;root.SetActive(true);yield return null;yield return null;
            Click("BOTLARLA DENE");yield return null;Assert.AreEqual(CentreScreen.ConfirmNew,centre.ScreenState);Click("Vazgeç");yield return null;
            Click("DEVAM ET");yield return null;Assert.AreEqual(CentreScreen.Paused,centre.ScreenState);Assert.AreEqual(id,centre.Match.MatchId);Assert.AreEqual(round,centre.Match.Session.RoundId);Assert.AreEqual(progress,centre.Match.SpinProgress);centre.Match.Advance(5);Assert.AreEqual(progress,centre.Match.SpinProgress);
            Click("Devam et");yield return null;Assert.AreEqual(CentreScreen.Playing,centre.ScreenState);Assert.IsFalse(centre.Match.Paused);
            centre.PersistenceEnabled=false;foreach(var file in new[]{path,path+".bak",path+".tmp"})if(File.Exists(file))File.Delete(file);
        }
        [UnityTest] public IEnumerator ExpansionOptionsAndRoomRenderWithTouchTargets()
        {
            centre.PersistenceEnabled=true;
            typeof(CompetitionCentre).GetMethod("Draw",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(centre,null);yield return null;
            Click("Ayarlar");yield return null;Click("Botlar: Normal");yield return null;Click("Ses: Açık");yield return null;
            Assert.IsTrue(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Botlar: Zor"));Assert.IsTrue(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Ses: Kapalı"));
            yield return Capture("g02-expansion-options",480,900);yield return Capture("g02-expansion-options-compact",480,720);
            Click("Arkadaş odası · Yerel ağ");yield return null;
            yield return Capture("g02-expansion-room",480,900);yield return Capture("g02-expansion-room-compact",480,720);
            Click("ODA OLUŞTUR");float until=Time.realtimeSinceStartup+4;while(!root.GetComponentsInChildren<Button>().Any(b=>b.name=="MAÇI BAŞLAT")&&Time.realtimeSinceStartup<until)yield return null;
            Assert.IsTrue(root.GetComponentsInChildren<Button>().Any(b=>b.name=="MAÇI BAŞLAT"));yield return null;yield return null;yield return Capture("g02-expansion-room-waiting",480,900);Click("MAÇI BAŞLAT");yield return new WaitForSecondsRealtime(.25f);Assert.IsTrue(root.GetComponentsInChildren<Button>().Any(b=>b.name=="Çarkı çevir"));
            yield return Capture("g02-expansion-room-playing",480,900);Click("Çarkı çevir");yield return new WaitForSecondsRealtime(.25f);Assert.IsTrue(root.GetComponentsInChildren<WheelGraphic>().Any(wheel=>wheel.name=="Room Live Wheel"));
            var wheelRect=root.GetComponentsInChildren<WheelGraphic>().Single(wheel=>wheel.name=="Room Live Wheel").transform;var rotation=wheelRect.localRotation;yield return null;Assert.AreNotEqual(rotation,wheelRect.localRotation);
            yield return Capture("g02-expansion-room-spinning",480,900);Click("Odadan çık");yield return null;Assert.AreEqual(CentreScreen.Lobby,centre.ScreenState);centre.PersistenceEnabled=false;
        }
    }
}
