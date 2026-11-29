using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TestTools;

namespace G02.Tests
{
    public sealed partial class CentreViewTests
    {
        private static Puzzle[] FinalUiContent {get{return new[]{new Puzzle("ui-nature","Doğa","Bahar bahçesi"),new Puzzle("ui-daily","Günlük yaşam","Sabah gazetesi"),new Puzzle("ui-art","Kültür ve sanat","Tiyatro sahnesi")};}}
        private IEnumerator EnterHumanFinal()
        {Click("BOTLARLA DENE");yield return null;centre.GameView.AttachMatch(FinishedMatch(false,true,true));yield return null;yield return null;Assert.AreEqual(CentreScreen.Final,centre.ScreenState);}
        private IEnumerator SelectFinalLetters()
        {
            Click("Doğa");yield return null;Click("DEVAM ET");yield return null;
            foreach(char c in "BHÇİ"){Click("Final Harf "+c);yield return null;}
        }
        private IEnumerator BeginFinalSolution()
        {
            Click("HARFLERİ AÇ");float deadline=Time.realtimeSinceStartup+3;
            while(centre.Match.Final.State==FinalPhase.Ready&&Time.realtimeSinceStartup<deadline)yield return null;
            Assert.AreEqual(FinalPhase.Solution,centre.Match.Final.State);yield return null;yield return null;
        }
        [UnityTest] public IEnumerator HumanFinalFlowsFromCategoryToSingleBonusAndPodium()
        {
            yield return EnterHumanFinal();Assert.IsFalse(Button("DEVAM ET").interactable);
            yield return SelectFinalLetters();var final=centre.Match.Final;Assert.AreEqual("_A_AR _A__E__",final.Board);Assert.AreEqual(30,final.Remaining);
            yield return BeginFinalSolution();Assert.AreEqual("BAHAR BAHÇE_İ",final.Board);Assert.IsFalse(Button("GÖNDER").interactable);
            var input=root.GetComponentInChildren<InputField>();input.text="yanlış";float before=final.Remaining;Click("GÖNDER");yield return null;
            Assert.AreEqual(FinalPhase.Solution,final.State);Assert.LessOrEqual(final.Remaining,before);input.text="bahar bahçesi";Click("GÖNDER");yield return null;yield return null;
            Assert.AreEqual(500,final.Bonus);Assert.AreEqual(100,centre.Match.Session.PlayerBank(0));
            Click("PODYUMA DÖN");yield return null;Assert.AreEqual(CentreScreen.Results,centre.ScreenState);
            Click("YENİDEN YARIŞ");yield return null;Assert.IsTrue(final.Stopped);Assert.IsNull(centre.Match.Final);Assert.AreEqual(0,centre.Match.Session.PlayerBank(0));
        }
        [UnityTest] public IEnumerator FinalPauseAndExitFreezeTimeAndInvalidateOldSession()
        {
            yield return EnterHumanFinal();yield return SelectFinalLetters();yield return BeginFinalSolution();var final=centre.Match.Final;
            Click("Duraklat");yield return null;float remaining=final.Remaining;yield return new WaitForSecondsRealtime(.5f);Assert.AreEqual(remaining,final.Remaining,.001f);
            Click("Ana menü");yield return null;Click("Vazgeç");yield return null;Click("Devam et");yield return null;Assert.AreEqual(CentreScreen.Final,centre.ScreenState);
            Click("Duraklat");yield return null;Click("Ana menü");yield return null;Click("Maçı bitir");yield return null;
            Assert.IsTrue(final.Stopped);Assert.AreEqual(0,final.Bonus);Assert.AreEqual(CentreScreen.Lobby,centre.ScreenState);
        }
        [UnityTest] public IEnumerator BotFinalCanFastForwardAndShowResult()
        {
            Click("BOTLARLA DENE");yield return null;centre.GameView.AttachMatch(FinishedMatch(true,false,true));yield return null;yield return null;
            Assert.AreEqual(1,centre.Match.Final.Finalist);Click("Sonuca geç");yield return null;yield return null;
            Assert.AreEqual(FinalPhase.Result,centre.Match.Final.State);Click("PODYUMA DÖN");yield return null;Assert.AreEqual(CentreScreen.Results,centre.ScreenState);
        }
        [UnityTest] public IEnumerator FinalBScreensRenderAtPortraitCompactAndKeyboardAreaSizes()
        {
            yield return EnterHumanFinal();yield return Capture("g0211-category",480,900);yield return Capture("g0211-category-compact",480,720);
            yield return SelectFinalLetters();yield return Capture("g0211-letters",480,900);yield return Capture("g0211-letters-compact",480,720);
            yield return BeginFinalSolution();root.GetComponentInChildren<InputField>().text="bahar bahçe";
            yield return Capture("g0211-solution",480,900);yield return Capture("g0211-solution-compact",480,720);
            // Capture temporarily disables the centre's LateUpdate; let focus restoration settle.
            yield return null;yield return null;
            Assert.IsTrue(root.GetComponentInChildren<InputField>().isFocused);
            root.GetComponentInChildren<InputField>().caretPosition=4;yield return null;
            Assert.AreEqual(4,root.GetComponentInChildren<InputField>().caretPosition,"Caret before layout rebuild");
            yield return Capture("g0211-solution-keyboard-area",480,500);yield return null;yield return null;
            Assert.AreEqual(4,root.GetComponentInChildren<InputField>().caretPosition,"Caret survived layout rebuild");
            root.GetComponentInChildren<InputField>().text="bahar bahçesi";Click("GÖNDER");yield return null;yield return null;
            yield return Capture("g0211-bonus",480,900);yield return Capture("g0211-bonus-compact",480,720);
        }
    }
}
