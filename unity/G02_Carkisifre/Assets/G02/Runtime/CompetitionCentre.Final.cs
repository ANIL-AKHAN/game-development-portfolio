using System;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

namespace G02
{
    public sealed partial class CompetitionCentre
    {
        private CentreScreen pausedFrom=CentreScreen.Playing;
        private bool applicationPaused;
        private string finalDraft="",finalCategory="";
        private long finalHumanSequence;
        private FinalSession lastFinal;
        private int finalVersion;
        private FinalPhase displayedPhase;
        private InputField finalInput;
        private Text finalTimer,finalMessage;
        private bool awaitingFinalReady;
        private int finalAnchor,finalFocus;
        private bool preserveFinalSelection,restoreFinalSelection;

        private void RememberFinalSelection()
        {
            if(restoreFinalSelection){preserveFinalSelection=true;return;}
            preserveFinalSelection=ScreenState==CentreScreen.Final&&finalInput!=null&&finalInput.isFocused;
            if(preserveFinalSelection){finalAnchor=finalInput.selectionAnchorPosition;finalFocus=finalInput.selectionFocusPosition;}
        }

        private void OnApplicationPause(bool value)
        {applicationPaused=value;if(Match!=null)Match.SetPaused(value||ScreenState==CentreScreen.Paused||ScreenState==CentreScreen.ConfirmExit);if(value)SaveProgress();}
        private bool HumanFinal(FinalAction action,char letter='\0',string text=null,FinalSession expected=null)
        {
            if(ScreenState!=CentreScreen.Final||Match==null||Match.Final==null||Match.Paused||Match.Stopped)return false;
            var f=Match.Final;if(expected!=null&&expected!=f)return false;bool accepted=f.Apply(new FinalCommand{Final=f.Id,Actor=0,Sequence=++finalHumanSequence,Action=action,Letter=letter,Text=text});
            if(accepted&&action==FinalAction.Submit)finalDraft="";
            return accepted;
        }
        private void UpdateFinal()
        {
            if(ScreenState!=CentreScreen.Final||Match==null||Match.Final==null||applicationPaused)return;
            var f=Match.Final;
            Match.Advance(Time.unscaledDeltaTime);
            if(lastFinal!=f){lastFinal=f;finalVersion=-1;finalDraft="";finalCategory="";}
            if(finalVersion!=f.Version){
                if(displayedPhase!=f.State||f.State!=FinalPhase.Solution)Draw();
                else if(finalMessage!=null)finalMessage.text=f.Message;
                finalVersion=f.Version;
            }
            if(finalTimer!=null){finalTimer.text=TimeSpan.FromSeconds(Math.Ceiling(f.Remaining)).ToString(@"mm\:ss");finalTimer.color=f.Remaining<=5?MatchTheme.Metal:MatchTheme.Mint;}
            if(f.State==FinalPhase.Solution&&f.Finalist==0&&finalInput!=null&&finalInput.isFocused&&Keyboard.current!=null&&(Keyboard.current.enterKey.wasPressedThisFrame||Keyboard.current.numpadEnterKey.wasPressedThisFrame))SubmitFinal();
        }
        private void FinalViewReady()
        {
            if(ScreenState!=CentreScreen.Final||Match==null||Match.Paused||finalInput==null||!finalInput.isFocused)return;
            if(restoreFinalSelection){finalInput.selectionAnchorPosition=Mathf.Clamp(finalAnchor,0,finalInput.text.Length);finalInput.selectionFocusPosition=Mathf.Clamp(finalFocus,0,finalInput.text.Length);restoreFinalSelection=false;}
            if(awaitingFinalReady){HumanFinal(FinalAction.Ready);awaitingFinalReady=false;}
        }
        private void SubmitFinal()
        {
            if(HumanFinal(FinalAction.Submit,text:finalDraft)&&Match.Final.State==FinalPhase.Solution){if(finalInput!=null)finalInput.text="";}
        }
        private void DrawFinal(float w,float h)
        {
            if(Match==null||Match.Final==null){Show(CentreScreen.Results);return;}
            var f=Match.Final;lastFinal=f;finalVersion=f.Version;displayedPhase=f.State;finalTimer=null;finalInput=null;finalMessage=null;awaitingFinalReady=false;
            if(f.State==FinalPhase.Solution||f.State==FinalPhase.Ready){DrawFinalSolution(w,h,f);return;}
            DrawCentreLogo("Final Brand", 24, 12, w - 48, 48);
            var tag = Box("Final Badge", w * .5f - 118, 69, 236, 32, MatchTheme.Raised, MatchTheme.Surface, MatchTheme.Edge, 14);
            TextAt(tag, "BÜYÜK FİNAL", 0, 0, 236, 32, 19, MatchTheme.Lavender, true);
            if(f.State==FinalPhase.Category)DrawFinalCategories(w,h,f);
            else if(f.State==FinalPhase.Letters)DrawFinalLetters(w,h,f);
            else DrawFinalResult(w,h,f);
        }
        private void DrawFinalCategories(float w,float h,FinalSession f)
        {
            bool bot=f.Finalist!=0;bool compact=h<800;
            TextAt(content,bot?Match.Session.PlayerName(f.Finalist)+" kategorisini seçiyor":"Kategorini seç",24,120,w-48,52,27,MatchTheme.Text,true);
            string[] categories=f.Categories;float gap=compact?94:120,y=compact?184:214;
            for(int i=0;i<categories.Length&&i<3;i++){
                string category=categories[i];bool selected=finalCategory==category;
                var button=ActionButton((selected?"✓ ":"")+category,24,y+i*gap,w-48,gap-14,()=>{if(ScreenState==CentreScreen.Final&&Match.Final==f&&!f.Stopped&&f.State==FinalPhase.Category&&f.Finalist==0){finalCategory=category;Draw();}},false,24);
                button.interactable = !bot;
                if (button.targetGraphic is StudioPanel categoryFace)
                {
                    categoryFace.Edge = selected ? MatchTheme.Lavender : MatchTheme.Edge;
                    categoryFace.SetVerticesDirty();
                }
            }
            TextAt(content,"Kategori seçerken süre işlemez.",24,h-204,w-48,30,17,MatchTheme.Muted);
            TextAt(content,"Ana maç kasası "+Match.Session.PlayerBank(f.Finalist).ToString("N0",TurkishCulture)+"   ·   Final bonusu +500",24,h-164,w-48,32,17,MatchTheme.Text,true);
            var next=ActionButton(bot?"Sonuca geç":"DEVAM ET",24,h-100,w-48,64,()=>{if(Match.Final!=f)return;if(bot)Match.FastForwardFinal();else if(HumanFinal(FinalAction.Category,text:finalCategory,expected:f))Draw();},true,26);
            next.interactable=bot||!String.IsNullOrEmpty(finalCategory);
        }
        private void FinalBoard(float x,float y,float width,float height,string board)
        {
            var panel=Box("Final Letter Board",x,y,width,height,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,20);
            string[] words=board.Split(' ');int rows=0,max=1;
            foreach(string word in words){rows+=(word.Length+10)/11;max=Mathf.Max(max,Mathf.Min(11,word.Length));}
            float size=Mathf.Min(46,(height-16)/Mathf.Max(1,rows)-5,(width-24-(max-1)*4)/max);int row=0,offset=0;
            foreach(string word in words){for(int start=0;start<word.Length;start+=11){int count=Mathf.Min(11,word.Length-start);float rowWidth=count*size+(count-1)*4;
                for(int i=0;i<count;i++){char c=word[start+i];var cell=Node("Final Cell "+(offset+start+i),panel);Place(cell,(width-rowWidth)*.5f+i*(size+4),8+row*(size+5),size,size);Color tile = c == '_' ? MatchTheme.Background : MatchTheme.Lavender;
                    Panel(cell, tile, tile, c == '_' ? MatchTheme.Edge : MatchTheme.Lavender, 6, 1);
                    if(c!='_')TextAt(cell,c.ToString(),0,0,size,size,Mathf.RoundToInt(size*.6f),MatchTheme.Background,true);}
                row++;}offset+=word.Length+1;}
        }
        private void DrawFinalLetters(float w,float h,FinalSession f)
        {
            bool compact=h<800;float boardHeight=compact?120:180;
            FinalBoard(24,112,w-48,boardHeight,f.Board);
            TextAt(content,"Verilen: A · E · R  —  Süre başlamadı",24,114+boardHeight,w-48,28,16,MatchTheme.Muted);
            float trayY=112+boardHeight+34;
            var consonants=new StringBuilder();var vowels=new StringBuilder();foreach(char c in f.SelectedLetters){if(Turkish.IsVowel(c))vowels.Append(c);else consonants.Append(c+" ");}
            var left=Box("Final Consonant Slots",24,trayY,(w-60)*.7f,60,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,15);
            TextAt(left,"Sessiz "+f.Consonants+"/3\n"+(consonants.Length==0?"— — —":consonants.ToString()),0,0,(w-60)*.7f,60,18,MatchTheme.Text,true);
            var right=Box("Final Vowel Slot",36+(w-60)*.7f,trayY,(w-60)*.3f,60,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,15);
            TextAt(right,"Sesli "+f.Vowels+"/1\n"+(vowels.Length==0?"—":vowels.ToString()),0,0,(w-60)*.3f,60,18,MatchTheme.Text,true);
            float gridY=trayY+92,footer=h-82,cellHeight=Mathf.Min(54,(footer-8-gridY)/5-6),cw=(w-88)/6;
            TextAt(content,"3 sessiz + 1 sesli seç",24,trayY+62,w-48,26,17,MatchTheme.Text,true);
            for(int i=0;i<Turkish.Alphabet.Length;i++){
                char letter=Turkish.Alphabet[i];bool selected=f.Selected(letter);
                var button=ActionButton("Final Harf "+letter,24+(i%6)*(cw+8),gridY+(i/6)*(cellHeight+6),cw,cellHeight,()=>{if(HumanFinal(FinalAction.ToggleLetter,letter,expected:f))Draw();},selected,20);
                button.GetComponentInChildren<Text>().text=letter+(selected?" ✓":"");button.interactable=f.Finalist==0&&f.CanSelect(letter);
            }
            var reveal=ActionButton(f.Finalist==0?"HARFLERİ AÇ":"Sonuca geç",24,footer,w-48,58,()=>{if(Match.Final!=f)return;if(f.Finalist!=0)Match.FastForwardFinal();else if(HumanFinal(FinalAction.Reveal,expected:f))Draw();},true,25);
            reveal.interactable=f.Finalist!=0||f.CanReveal;
        }
        private void DrawFinalSolution(float w,float h,FinalSession f)
        {
            DrawCentreLogo("Final Solution Logo", 24, 8, w - 145, 42);
            TextAt(content, "FİNAL", w - 115, 8, 91, 42, 20, MatchTheme.Lavender, true);
            var category=Box("Final Category",24,64,120,56,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,15);TextAt(category,f.Category,4,0,112,56,17,MatchTheme.Text,true);
            var clock=Box("Final Clock",154,64,w-248,56,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,15);
            TextAt(clock,"KALAN SÜRE",0,0,w-248,20,12,MatchTheme.Muted,true);
            finalTimer=TextAt(clock,"00:30",0,18,w-248,38,27,MatchTheme.Mint,true);
            var pause=ActionButton("Duraklat",w-78,70,54,44,PauseMatch,false,24);pause.GetComponentInChildren<Text>().text="II";
            float boardHeight=Mathf.Clamp((h-280)*.45f,84,184);FinalBoard(24,134,w-48,boardHeight,f.Board);
            float inputY=134+boardHeight+24;var input=Box("Final Solution Input",24,inputY,w-48,56,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,13);input.GetComponent<StudioPanel>().raycastTarget=true;
            TextAt(content,"Çözümün",26,inputY-24,w-52,24,16,MatchTheme.Text,true,TextAnchor.MiddleLeft);
            finalInput=input.gameObject.AddComponent<InputField>();finalInput.targetGraphic=input.GetComponent<StudioPanel>();
            var text=TextAt(input,"",12,0,w-72,56,22,MatchTheme.Text,false,TextAnchor.MiddleLeft);finalInput.textComponent=text;finalInput.characterLimit=180;finalInput.lineType=InputField.LineType.SingleLine;finalInput.text=finalDraft;finalInput.interactable=f.Finalist==0;
            var placeholder=TextAt(input,"Çözümünü yaz…",12,0,w-72,56,21,MatchTheme.Muted,false,TextAnchor.MiddleLeft);finalInput.placeholder=placeholder;
            var send=ActionButton(f.Finalist==0?"GÖNDER":"Sonuca geç",24,inputY+70,w-48,58,()=>{if(Match.Final!=f)return;if(f.Finalist==0)SubmitFinal();else Match.FastForwardFinal();},true,26);
            send.interactable=f.Finalist!=0||!String.IsNullOrWhiteSpace(finalDraft);
            finalInput.onValueChanged.AddListener(value=>{finalDraft=value;send.interactable=f.Finalist==0&&!String.IsNullOrWhiteSpace(value)&&!Match.Paused;});
            finalInput.onEndEdit.AddListener(value=>{if(finalInput!=null&&finalInput.touchScreenKeyboard!=null&&finalInput.touchScreenKeyboard.status==TouchScreenKeyboard.Status.Done)SubmitFinal();});
            finalMessage=TextAt(content,f.State==FinalPhase.Ready?"Süre ekran hazır olduğunda başlayacak.":f.Message,24,inputY+134,w-48,40,16,MatchTheme.Muted);
            if(f.Finalist==0){if(!preserveFinalSelection)finalAnchor=finalFocus=finalDraft.Length;restoreFinalSelection=true;Canvas.ForceUpdateCanvases();finalInput.ActivateInputField();awaitingFinalReady=f.State==FinalPhase.Ready;}
        }
        private void DrawFinalResult(float w,float h,FinalSession f)
        {
            TextAt(content,f.Won?"FİNAL ÇÖZÜLDÜ!":"FİNAL TAMAMLANDI",24,140,w-48,64,29,MatchTheme.Lavender,true);
            var answer=Box("Final Revealed Answer",24,224,w-48,112,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,20);TextAt(answer,f.Answer,12,8,w-72,96,25,MatchTheme.Text,true);
            TextAt(content,Match.Session.PlayerName(f.Finalist)+" · Ana maç kazananı",24,356,w-48,42,22,MatchTheme.Text,true);
            TextAt(content,"Ana maç kasası "+Match.Session.PlayerBank(f.Finalist).ToString("N0",TurkishCulture)+"\nFinal bonusu +"+f.Bonus,24,414,w-48,80,25,MatchTheme.Text,true);
            TextAt(content,f.Won?"Bonus yalnızca bir kez verildi.":"Ana maç kasası korunur.",24,h-164,w-48,40,18,MatchTheme.Muted);
            ActionButton("PODYUMA DÖN",24,h-100,w-48,64,()=>{if(ScreenState==CentreScreen.Final&&f.State==FinalPhase.Result)Show(CentreScreen.Results);},true,25);
        }
    }
}
