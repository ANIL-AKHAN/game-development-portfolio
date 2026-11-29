using System;
using System.Collections.Generic;
using System.IO;
using G03.Modern;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace G03.Editor
{
    public static class G03ClubChecks
    {
        private static readonly List<string> passed=new List<string>();
        private static readonly List<string> frames=new List<string>();
        private static string Root {get{return Path.GetFullPath(Path.Combine(Application.dataPath,".."));}}
        private static void Check(bool ok,string name){if(!ok)throw new Exception("Club UI: "+name);passed.Add(name);}
        public static void Run(ModernApplication app)
        {
            passed.Clear();frames.Clear();
            Check(Resources.Load<Texture2D>("G03ProArt/hero")!=null,"Production career hero imported");
            Check(Resources.Load<Texture2D>("G03ProArt/tunnel")!=null,"Production club tunnel artwork imported");
            var match=new ModernMatch();match.Paused=true;app.SetFixture(match);
            Click(app,"TELEFON");Check(app.Tab=="Telefon","Navigation phone accepts uGUI raycast");
            app.OpenPhoneApp("Chat");
            var firstStory=ModernStories.Current(match.Profile);match.Paused=false;
            Click(app,firstStory.OptionA);Check(match.Profile.chemistry==58&&match.Profile.trust==50&&match.Profile.focus==52&&match.Profile.storyChosenId==firstStory.Id,"First Efe story applies displayed team choice once");
            app.Render();Check(!ModernStories.CanChoose(match.Profile)&&!HasButton(app,firstStory.OptionB),"Answered message cannot grant a second choice");
            app.OpenPhoneApp("Home");Click(app,"Telefon geri");Click(app,"STİL");Check(app.Tab=="Stil","Phone exits to career and wardrobe accepts uGUI raycast");
            string[] outfits={"Kulüp Forması","Deplasman Forması","Gece Forması"};
            for(int i=0;i<3;i++){Click(app,outfits[i]);Check(match.Profile.outfit==i,"Outfit selection "+i);}
            Click(app,"KARİYER");Check(app.Tab=="Kariyer","Navigation career accepts uGUI raycast");
            Click(app,"MAÇA BAŞLA");EnterPreparedMatch(app);Check(match.Phase==ModernPhase.Receive,"Career primary button and shared preparation start match");
            match.Paused=false;match.Advance(1.6);match.FirstTouch(.1);app.Render();
            var receivingPitch=app.Pitch;var passDuringControl=Find(app,"PAS");var shotDuringControl=Find(app,"ŞUT");
            Check(!passDuringControl.interactable&&!shotDuringControl.interactable,"Control animation temporarily disables pass and shot selectors");
            match.Advance(.16);
            typeof(ModernApplication).GetMethod("RefreshLabels",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).Invoke(app,null);
            Check(app.Pitch==receivingPitch&&passDuringControl.interactable&&shotDuringControl.interactable,"Per-frame HUD refresh enables existing controls when physical first touch completes");
            Check(Find(app,"PAS").interactable==match.CanPass&&Find(app,"ŞUT").interactable,"Aim controls reflect legal pass and shot actions");
            Click(app,"PAS");Check(match.PassSelected,"Pass selector responds to uGUI raycast");
            Click(app,"ŞUT");Check(!match.PassSelected,"Shot selector clears pass mode through uGUI raycast");
            match.Paused=true;app.Render();Capture(app,"aim-controls-small",360,640);Capture(app,"aim-controls-notched",390,844,true);
            match.Paused=false;match.Fire(-.04,.23);match.Paused=true;app.Render();
            Capture(app,"contact-controls-small",360,640);Capture(app,"contact-controls-notched",390,844,true);
            var solo=new ModernMatch(new ModernProfile{chemistry=70});solo.Paused=true;app.SetFixture(solo,"Telefon");
            app.OpenPhoneApp("Chat");
            var soloStory=ModernStories.Current(solo.Profile);solo.Paused=false;
            Click(app,soloStory.OptionB);Check(solo.Profile.chemistry==70&&solo.Profile.focus==55&&solo.Profile.followers==135&&solo.Profile.storyChosenOption==2,"Solo response remains distinct even above duo threshold");
            Check(HasTextContaining(app,ModernStories.Response(solo.Profile))&&HasTextContaining(app,soloStory.OptionB)&&ModernStories.LastChoice(solo.Profile)==soloStory.OptionB,"Chat response corresponds to persisted choice above duo threshold");
            app.SetFixture(solo,"Telefon");app.OpenPhoneApp("Chat");Check(HasTextContaining(app,ModernStories.Response(solo.Profile))&&!HasButton(app,soloStory.OptionA),"Loaded story retains the chosen response and weekly lock");
            var done=Summary();int coins=done.Profile.coins,played=done.Profile.matches,reward=done.Reward;app.SetFixture(done);
            var finish=Find(app,"TELEFONA DÖN");Click(app,"TELEFONA DÖN");finish.onClick.Invoke();
            Check(done.Profile.coins==coins+reward&&done.Profile.matches==played+1&&done.Phase==ModernPhase.Home,"Summary commits reward once on repeated input");
            SocialActions(app);

            foreach(int width in new[]{430,360})
            {
                int height=width==430?860:640;
                foreach(var tab in new[]{"Kariyer","Telefon","Sosyal","Stil"})
                {var fixture=new ModernMatch(new ModernProfile{matches=1,outfit=1});fixture.Paused=true;app.SetFixture(fixture,tab);Capture(app,tab+"-"+width,width,height);}
                var answered=new ModernMatch();ModernStories.Choose(answered.Profile,true);answered.Paused=true;app.SetFixture(answered,"Telefon");app.OpenPhoneApp("Chat");Capture(app,"phone-answered-"+width,width,height);
                app.SetFixture(Summary());Capture(app,"summary-"+width,width,height);
            }
            var high=new ModernMatch(new ModernProfile{coins=1000000,followers=1000000,matches=1000,goals=999,chemistry=100});high.Paused=true;app.SetFixture(high);Capture(app,"career-tall-large-values",430,932);
            foreach(var tab in new[]{"Kariyer","Telefon","Sosyal","Stil"})
            {var fixture=new ModernMatch();fixture.Paused=true;app.SetFixture(fixture,tab);Capture(app,tab+"-notched",390,844,true);}
            var settings=new ModernMatch();settings.Paused=true;app.SetFixture(settings);
            Click(app,"Ayarlar");Check(HasButton(app,"SES"),"Header settings opens through uGUI raycast");Capture(app,"settings-small",360,640);
            Click(app,"SES");Check(Find(app,"SES").GetComponentInChildren<Text>().text.Contains("KAPALI"),"Settings sound changes through raycast");
            Click(app,"HAREKET");Check(Find(app,"HAREKET").GetComponentInChildren<Text>().text.Contains("AZALTILMIŞ"),"Settings reduced motion changes through raycast");
            Click(app,"TAMAM");Check(!HasButton(app,"TAMAM"),"Settings close removes modal hit target");
            File.WriteAllText(Path.Combine(Root,"Tools/modern-club-results.json"),JsonUtility.ToJson(new Results{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=passed.ToArray(),screenshots=frames.ToArray()},true));
        }
        private static ModernMatch Summary()
        {var m=new ModernMatch();m.Start();m.Advance(20);m.Next();m.Advance(20);m.Next();m.Advance(1.65);m.Intercept();m.Next();m.Paused=true;return m;}
        private static void SocialActions(ModernApplication app)
        {
            // Home posting is intentionally unpaused; each fixture uses the isolated QA store.
            var team=new ModernMatch();app.SetFixture(team);
            Click(app,"SOSYAL");Check(app.Tab=="Sosyal","Fourth social tab accepts uGUI navigation raycast");
            var oldTeamButton=Find(app,"TAKIMI ÖNE ÇIKAR");Click(app,"TAKIMI ÖNE ÇIKAR");
            Check(team.Profile.trust==52&&team.Profile.chemistry==57&&team.Profile.followers==145&&team.Profile.focus==50&&team.Profile.socialChoice==1,
                "Team social choice applies announced career values through raycast");
            oldTeamButton.onClick.Invoke();
            Check(team.Profile.trust==52&&team.Profile.chemistry==57&&team.Profile.followers==145&&!team.CanPostSocial&&!HasButton(app,"BENİM ANIM"),
                "Repeated social callback cannot reward or select a second post in the same week");
            var restored=app.Store.Load();app.SetFixture(restored,"Sosyal");
            Check(restored.Profile.lastSocialMatch==restored.Profile.matches&&restored.Profile.socialChoice==1&&restored.Profile.followers==145&&!restored.CanPostSocial&&!HasButton(app,"TAKIMI ÖNE ÇIKAR"),
                "Social post and once-per-week lock survive actual store reload");
            Capture(app,"social-team-post-430",430,860);Capture(app,"social-team-post-360",360,640);
            var solo=new ModernMatch();app.SetFixture(solo,"Sosyal");Click(app,"BENİM ANIM");
            Check(solo.Profile.followers==180&&solo.Profile.focus==47&&solo.Profile.trust==50&&solo.Profile.chemistry==54&&solo.Profile.socialChoice==2,
                "Personal social choice trades focus for followers without team bonuses");
            Capture(app,"social-personal-post-430",430,860);Capture(app,"social-personal-post-360",360,640);
            Click(app,"KARİYER");Check(app.Tab=="Kariyer"&&solo.Phase==ModernPhase.Home,"Social feed returns to playable career through raycast");
        }
        internal static Button Find(ModernApplication app,string prefix)
        {
            foreach(var b in app.GetComponentsInChildren<Button>())if(b.isActiveAndEnabled){var t=b.GetComponentInChildren<Text>();if(b.name.Equals(prefix,StringComparison.OrdinalIgnoreCase)||(t&&t.text.Replace('İ','I').Replace('ı','i').StartsWith(prefix.Replace('İ','I').Replace('ı','i'),StringComparison.OrdinalIgnoreCase)))return b;}
            throw new Exception("Club UI missing button "+prefix);
        }
        internal static bool HasButton(ModernApplication app,string prefix){try{Find(app,prefix);return true;}catch{return false;}}
        internal static void EnterPreparedMatch(ModernApplication app)
        {
            if(app.PreparationContext==null||app.Match.Phase!=ModernPhase.Home)return;
            Click(app,"SAHAYA ÇIK");
            if(!app.MatchTransitionActive)throw new Exception("Shared preparation did not enter presentation");
            app.SkipMatchTransition();
        }
        internal static bool HasText(ModernApplication app,string value){foreach(var text in app.GetComponentsInChildren<Text>())if(text.isActiveAndEnabled&&text.text==value)return true;return false;}
        internal static bool HasTextContaining(ModernApplication app,string value){foreach(var text in app.GetComponentsInChildren<Text>())if(text.isActiveAndEnabled&&text.text.Contains(value))return true;return false;}
        internal static void Click(ModernApplication app,string prefix)
        {
            var b=Find(app,prefix);var canvas=app.GetComponentInChildren<Canvas>();var camera=Camera.main;
            var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldTarget=camera.targetTexture;int mask=camera.cullingMask;float plane=canvas.planeDistance;
            var target=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32);
            try
            {
                // Render the newly built page once: overlay graphics otherwise retain depth -1
                // inside this single Editor.update callback and cannot receive a raycast yet.
                target.Create();camera.targetTexture=target;camera.cullingMask=-1;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;
                foreach(var fade in app.GetComponentsInChildren<ModernPanelFade>())fade.Advance(1);Canvas.ForceUpdateCanvases();BringButtonIntoView(b);foreach(var view in app.GetComponentsInChildren<ModernPitch>())view.Prepare3D();foreach(var portrait in app.GetComponentsInChildren<ModernPortrait>())portrait.Prepare3D();foreach(var backdrop in app.GetComponentsInChildren<ModernClubBackdrop>())backdrop.Prepare3D();camera.Render();var rect=(RectTransform)b.transform;
                var point=RectTransformUtility.WorldToScreenPoint(camera,rect.TransformPoint(rect.rect.center));
                var evt=new PointerEventData(EventSystem.current){position=point,pointerId=-1,button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(evt,hits);
                if(hits.Count==0||hits[0].gameObject.GetComponentInParent<Button>()!=b)throw new Exception("Blocked button raycast: "+prefix+" depth="+b.targetGraphic.depth+" point="+point+" hit "+(hits.Count==0?"none":hits[0].gameObject.name));
                ExecuteEvents.Execute(b.gameObject,evt,ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(b.gameObject,evt,ExecuteEvents.pointerUpHandler);
                ExecuteEvents.Execute(b.gameObject,evt,ExecuteEvents.pointerClickHandler);
            }
            finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.targetTexture=oldTarget;camera.cullingMask=mask;target.Release();UnityEngine.Object.DestroyImmediate(target);}
        }
        private static void BringButtonIntoView(Button button)
        {
            foreach(var scroll in button.GetComponentsInParent<ScrollRect>())
            {
                if(!scroll.isActiveAndEnabled||!scroll.content||!scroll.viewport||!button.transform.IsChildOf(scroll.content))continue;
                var bounds=RectTransformUtility.CalculateRelativeRectTransformBounds(scroll.viewport,button.transform);
                var position=scroll.content.anchoredPosition;scroll.StopMovement();
                if(scroll.vertical)position.y=Mathf.Clamp(position.y+scroll.viewport.rect.center.y-bounds.center.y,0,Mathf.Max(0,scroll.content.rect.height-scroll.viewport.rect.height));
                if(scroll.horizontal)position.x=Mathf.Clamp(position.x+scroll.viewport.rect.center.x-bounds.center.x,-Mathf.Max(0,scroll.content.rect.width-scroll.viewport.rect.width),0);
                scroll.content.anchoredPosition=position;Canvas.ForceUpdateCanvases();
            }
        }
        internal static void Capture(ModernApplication app,string name,int width,int height,bool notched=false,Action<bool,string> report=null)
        {
            var canvas=app.GetComponentInChildren<Canvas>();var scaler=canvas.GetComponent<CanvasScaler>();var camera=Camera.main;
            var safe=(RectTransform)app.transform.Find("Modern Canvas/Safe area");
            Vector2 min=safe.anchorMin,max=safe.anchorMax;
            var target=new RenderTexture(width,height,24,RenderTextureFormat.ARGB32);var previous=RenderTexture.active;var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;var oldTarget=camera.targetTexture;int mask=camera.cullingMask;float scale=canvas.scaleFactor;bool enabled=scaler.enabled;Texture2D texture=null;
            try
            {
                target.Create();camera.targetTexture=target;camera.cullingMask=-1;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=10;scaler.enabled=false;canvas.scaleFactor=Mathf.Sqrt(width/430f*height/860f);
                safe.anchorMin=notched?new Vector2(0,24f/height):Vector2.zero;safe.anchorMax=notched?new Vector2(1,1-44f/height):Vector2.one;
                foreach(var fade in app.GetComponentsInChildren<ModernPanelFade>())fade.Advance(1);Canvas.ForceUpdateCanvases();foreach(var view in app.GetComponentsInChildren<ModernPitch>())view.Prepare3D();foreach(var portrait in app.GetComponentsInChildren<ModernPortrait>())portrait.Prepare3D();foreach(var backdrop in app.GetComponentsInChildren<ModernClubBackdrop>())backdrop.Prepare3D();camera.Render();
                var issues=new List<string>();
                foreach(var label in app.GetComponentsInChildren<Text>())if(label.isActiveAndEnabled&&!label.resizeTextForBestFit&&label.preferredHeight>label.rectTransform.rect.height+.1f)
                    issues.Add("Text overflow: "+label.text.Replace("\n"," /")+" preferred="+label.preferredHeight+" available="+label.rectTransform.rect.height);
                foreach(var b in app.GetComponentsInChildren<Button>())if(b.isActiveAndEnabled)
                {
                    var r=(RectTransform)b.transform;var size=r.rect.size*canvas.scaleFactor;
                    if(size.x<47.5f||size.y<47.5f)issues.Add("Small target: "+b.name+" "+size);
                    Rect visible=VisibleSafeRect(r,safe);
                    if(visible.width>0&&visible.height>0&&(visible.xMin<safe.rect.xMin-1||visible.xMax>safe.rect.xMax+1||visible.yMin<safe.rect.yMin-1||visible.yMax>safe.rect.yMax+1))issues.Add("Outside safe area: "+b.name);
                }
                RenderTexture.active=target;texture=new Texture2D(width,height,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
                string file="modern-club-"+name+".png";File.WriteAllBytes(Path.Combine(Root,"Tools/"+file),texture.EncodeToPNG());
                if(report==null){frames.Add(file);Check(issues.Count==0,name+" layout "+string.Join("; ",issues));}
                else report(issues.Count==0,name+" layout "+string.Join("; ",issues));
            }
            finally{safe.anchorMin=min;safe.anchorMax=max;RenderTexture.active=previous;canvas.renderMode=mode;canvas.worldCamera=oldCamera;camera.targetTexture=oldTarget;camera.cullingMask=mask;scaler.enabled=enabled;canvas.scaleFactor=scale;if(texture)UnityEngine.Object.DestroyImmediate(texture);target.Release();UnityEngine.Object.DestroyImmediate(target);}
        }
        // Scroll content may legitimately extend outside the viewport. Only its
        // actually visible portion must lie inside safe bounds; full target-size
        // and own text-height checks above still apply to every child.
        internal static Rect VisibleSafeRect(RectTransform target,RectTransform safe)
        {
            Rect result=BoundsIn(target,safe);
            foreach(var mask in target.GetComponentsInParent<RectMask2D>())
            {
                if(!mask.isActiveAndEnabled)continue;
                Rect clip=BoundsIn(mask.rectTransform,safe);
                float left=Mathf.Max(result.xMin,clip.xMin),right=Mathf.Min(result.xMax,clip.xMax),bottom=Mathf.Max(result.yMin,clip.yMin),top=Mathf.Min(result.yMax,clip.yMax);
                if(right<=left||top<=bottom)return Rect.zero;
                result=Rect.MinMaxRect(left,bottom,right,top);
            }
            return result;
        }
        private static Rect BoundsIn(RectTransform target,RectTransform safe)
        {
            var corners=new Vector3[4];target.GetWorldCorners(corners);Vector2 low=new Vector2(float.PositiveInfinity,float.PositiveInfinity),high=new Vector2(float.NegativeInfinity,float.NegativeInfinity);
            foreach(var corner in corners){Vector2 point=safe.InverseTransformPoint(corner);low=Vector2.Min(low,point);high=Vector2.Max(high,point);}
            return Rect.MinMaxRect(low.x,low.y,high.x,high.y);
        }
        [Serializable]private sealed class Results{public bool success;public string timestampUtc;public string[] checks;public string[] screenshots;}
    }
}



