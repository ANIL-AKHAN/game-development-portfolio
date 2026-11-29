using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
namespace G02
{
    public sealed partial class CompetitionCentre
    {
        public CareerProgress Career{get;private set;}
        public string CareerPath;
        private CareerStore careerStore;private string careerNotice="",profileDraft="";private int avatarDraft;
        private bool careerFailure,reducedMotion;private int selectedCareerLevel=1;
        private InputField profileInput;private Text profileError;
        private bool profileRestore;private int profileAnchor,profileFocus;
        private CareerRecord resultReceipt;private Guid resultMatch;private float resultAnimation;
        private Text animatedXp;private Image animatedXpFill;private Sprite careerFillSprite;
        private void SetupCareer()
        {
            Career=new CareerProgress();
            if(PersistenceEnabled){careerStore=new CareerStore(String.IsNullOrEmpty(CareerPath)?Path.Combine(String.IsNullOrEmpty(SavePath)?Application.persistentDataPath:Path.GetDirectoryName(Path.GetFullPath(SavePath)),"g02-career-v1.json"):CareerPath);Career=careerStore.Read();careerNotice=careerStore.Notice;}
            reducedMotion=PreferencesEnabled&&PlayerPrefs.GetInt("G02.ReducedMotion",0)!=0;selectedCareerLevel=Career.Level;
        }
        private void TickCareer()
        {
            if(Match!=null&&Match.Session.MatchComplete){
                if(resultMatch!=Match.MatchId){resultMatch=Match.MatchId;resultReceipt=null;resultAnimation=0;}
                if(resultReceipt==null&&!careerFailure)SettleCareer();
                if(ScreenState==CentreScreen.Results&&!applicationPaused)resultAnimation+=Time.unscaledDeltaTime;
                if(animatedXp!=null&&resultReceipt!=null){float p=reducedMotion?1:Mathf.Clamp01(resultAnimation/.8f);long xp=(long)Math.Round(Mathf.Lerp((float)resultReceipt.xpBefore,(float)resultReceipt.xpAfter,p));animatedXp.text=XpCaption(xp);if(animatedXpFill!=null)animatedXpFill.fillAmount=CareerProgress.LevelAt(xp)==5?1:(xp%500)/500f;}
            }
            if(Match!=null&&GameView!=null)GameView.ConfigureStudio(Career.Data.name,reducedMotion);
        }
        private void SettleCareer() { SettleCareer(Match); }

        private void SettleCareer(MatchController match)
        {
            if(Career==null||match==null)return;
            if(resultReceipt!=null&&resultReceipt.matchId==match.MatchId.ToString())return;
            try{
                var next=Career.Copy();var receipt=next.Complete(match,DateTime.UtcNow.ToString("o"));if(receipt==null)return;
                bool already=Career.Find(match.MatchId)!=null;
                if(!already&&careerStore!=null)careerStore.Write(next);
                Career=next;resultReceipt=receipt;careerFailure=false;careerNotice="";if(!already)audioCues.Cue("win");
            }catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is OverflowException){careerFailure=true;careerNotice="Kariyer kaydedilemedi. Yeniden dene; maç ödülü çoğaltılmaz.";Debug.LogWarning("G02 kariyer: "+e.Message);}
        }

        private bool TrySettleCareerBeforeReplacement()
        {
            var previous = Match;
            if (previous == null && saved?.match?.round?.phase == (int)Phase.Result)
                previous = MatchController.Restore(saved.match);

            if (previous == null || !previous.Session.MatchComplete || Career.Find(previous.MatchId) != null)
                return true;

            previous.PrepareFinal();
            if (previous.Final != null && previous.Final.State != FinalPhase.Result)
                return true;

            SettleCareer(previous);
            return Career.Find(previous.MatchId) != null;
        }
        private static string XpCaption(long xp){return CareerProgress.LevelAt(xp)==5?"USTALIK · "+xp+" XP":(xp%500)+" / 500 XP";}
        private void OpenProfile(){if(ScreenState!=CentreScreen.Lobby)return;Show(CentreScreen.Profile);}
        private void OpenCareer(){selectedCareerLevel=Career.Level;Show(CentreScreen.Career);}
        private void BeginEdit(){profileDraft=Career.Data.name;avatarDraft=Career.Data.avatar;Show(CentreScreen.EditProfile);}
        private void SaveProfile()
        {
            var next=Career.Copy();if(!next.Edit(profileDraft,avatarDraft)){profileError.text="2–16 Türkçe harf, rakam veya boşluk kullan.";return;}
            try{if(careerStore!=null)careerStore.Write(next);Career=next;careerNotice="";Show(CentreScreen.Profile);}
            catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException){profileError.text="Profil kaydedilemedi; kayıt dosyası korundu.";}
        }
        private RectTransform CareerBody(float w,float h,float height,out RectTransform outer)
        {
            outer=content;var viewport=Node("Career Scroll",outer);Place(viewport,18,178,w-36,Mathf.Max(180,h-332));viewport.gameObject.AddComponent<RectMask2D>();viewport.gameObject.AddComponent<Image>().color=Color.clear;
            var body=Node("Career Body",viewport);Place(body,0,0,w-36,height);var scroll=viewport.gameObject.AddComponent<ScrollRect>();scroll.viewport=viewport;scroll.content=body;scroll.horizontal=false;scroll.movementType=ScrollRect.MovementType.Clamped;content=body;return body;
        }
        private void CareerHeading(string title,float w)
        {Header(w,false);TextAt(content,title,24,128,w-48,42,27,MatchTheme.Lavender,true);}
        private void Avatar(Transform parent,float x,float y,float size,int avatar)
        {
            var medallion=Node("Profile Avatar "+avatar,parent);Place(medallion,x,y,size,size);Panel(medallion,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,size/2,2);
            if(avatar==0)Star(medallion,size*.2f,size*.2f,size*.6f,MatchTheme.Lavender);
            else if(avatar<3)DrawSeatIcon(medallion,(size-56)/2,(size-56)/2,56,avatar==2);
            else
            {
                var disc = Node("Avatar Wheel", medallion);
                Place(disc, 6, 6, size - 12, size - 12);
                var wheel = disc.gameObject.AddComponent<WheelGraphic>();
                wheel.CasinoStyle = true;
                wheel.raycastTarget = false;
                if(SapphireWheelArtwork.Hub!=null){float hubSize=(size-12)*SapphireWheelArtwork.HubDiameter;var hub=Node("Avatar Wheel Hub",disc);Place(hub,(size-12-hubSize)*.5f,(size-12-hubSize)*.5f,hubSize,hubSize);hub.gameObject.AddComponent<WheelHubGraphic>().raycastTarget=false;}
            }
        }
        private void XpBar(float x,float y,float w,long xp,out Text label,out Image fill)
        {
            var rect=Box("XP Track",x,y,w,36,MatchTheme.Muted,MatchTheme.Muted,MatchTheme.Edge,18);
            rect.gameObject.AddComponent<Mask>().showMaskGraphic=true;
            var f=Node("XP Fill",rect);Stretch(f);f.offsetMin=new Vector2(3,3);f.offsetMax=new Vector2(-3,-3);fill=f.gameObject.AddComponent<Image>();fill.color=MatchTheme.MintShade;if(careerFillSprite==null)careerFillSprite=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,1,1),new Vector2(.5f,.5f));fill.sprite=careerFillSprite;fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillAmount=CareerProgress.LevelAt(xp)==5?1:(xp%500)/500f;fill.raycastTarget=false;
            label=TextAt(rect,XpCaption(xp),0,0,w,36,19,MatchTheme.Background,true);
        }
        private void DrawProfile(float w,float h)
        {
            CareerHeading("PROFİLİM",w);RectTransform outer;CareerBody(w,h,570,out outer);float bw=w-36;
            var id=Box("Player Identity",6,4,bw-12,104,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,20);Avatar(id,12,14,76,Career.Data.avatar);
            TextAt(id,Career.Data.name,100,10,bw-184,35,23,MatchTheme.Text,true,TextAnchor.MiddleLeft);TextAt(id,"SEVİYE "+Career.Level+" · "+CareerProgress.Titles[Career.Level-1],100,48,bw-118,38,15,MatchTheme.Lavender,true,TextAnchor.MiddleLeft);
            ActionButton("Düzenle",bw-84,12,72,44,BeginEdit,false,14);
            var progress=Box("Career Progress",6,124,bw-12,96,MatchTheme.Surface,MatchTheme.Surface,MatchTheme.Edge,18);TextAt(progress,Career.Level==5?"En yüksek unvana ulaştın":"Bir sonraki seviyeye",0,6,bw-12,32,20,MatchTheme.Text,true);
            Text unused;Image unusedFill;XpBar(20,170,bw-40,Career.Data.xp,out unused,out unusedFill);
            float cw=(bw-36)/3;string[] values={Career.Data.completed.ToString(),Career.Data.wins.ToString(),Career.Data.bestBank.ToString("N0",TurkishCulture)};string[] labels={"Maç","Galibiyet","Rekor kasa"};
            for(int i=0;i<3;i++){var card=Box("Profile Stat "+i,6+i*(cw+12),236,cw,92,MatchTheme.ScoreTop,MatchTheme.ScoreBottom,MatchTheme.ScoreEdge,16);TextAt(card,values[i],2,8,cw-4,38,26,MatchTheme.ScoreInk,true);TextAt(card,labels[i],2,50,cw-4,30,15,MatchTheme.ScoreMuted);}
            int latest=-1;for(int i=Career.Data.records.Count-1;i>=0&&latest<0;i--)if(Career.Data.records[i].newBadges!=0)for(int b=0;b<6;b++)if((Career.Data.records[i].newBadges&(1<<b))!=0){latest=b;break;}
            var success=Box("Latest Achievement",6,344,bw-12,76,MatchTheme.Surface,MatchTheme.Surface,MatchTheme.Edge,18);Star(success,16,18,40,MatchTheme.Metal);TextAt(success,latest<0?"İlk başarın seni bekliyor":"Son başarı · "+CareerProgress.Badges[latest],70,8,bw-100,58,20,MatchTheme.Text,true,TextAnchor.MiddleLeft);
            var history=Box("Match History",6,436,bw-12,126,MatchTheme.Surface,MatchTheme.Background,MatchTheme.Edge,18);TextAt(history,"Maç geçmişi",0,4,bw-12,34,20,MatchTheme.Text,true);
            if(Career.Data.records.Count==0)TextAt(history,String.IsNullOrEmpty(careerNotice)?"Tamamlanan maçların burada görünür.":careerNotice,16,46,bw-44,60,18,MatchTheme.Muted);
            else{int count=Math.Min(3,Career.Data.records.Count);for(int i=0;i<count;i++){var r=Career.Data.records[Career.Data.records.Count-1-i];TextAt(history,(r.result==1?"Galibiyet":r.result==2?"Berabere":"Mağlubiyet")+" · Kasa "+r.bank.ToString("N0",TurkishCulture)+" · +"+r.Award+" XP",12,42+i*26,bw-36,26,16,MatchTheme.Text);}}
            content=outer;
            Footer(w,h,"KARİYER YOLUM",OpenCareer,"Ana menü",()=>Show(CentreScreen.Lobby));
        }
        private void DrawCareer(float w,float h)
        {
            CareerHeading("KARİYER YOLU",w);RectTransform outer;CareerBody(w,h,570,out outer);float bw=w-36;
            TextAt(content,"Seviye "+Career.Level+" / 5 · "+Career.Data.xp+" toplam XP",6,2,bw-12,38,21,MatchTheme.Mint,true);
            Box("Career Path Spine",34,82,4,304,MatchTheme.Lavender,MatchTheme.Edge,MatchTheme.Edge,2);
            for(int i=0;i<5;i++){int level=i+1;bool current=level==selectedCareerLevel,locked=level>Career.Level;
                var row=ActionButton(CareerProgress.Titles[i]+(locked?" · KİLİTLİ":level<Career.Level?" · ✓":" · ŞİMDİ"),76,52+i*76,bw-82,62,()=>{selectedCareerLevel=level;Draw();},current,18);
                if (current && row.targetGraphic is StudioPanel face)
                {
                    face.Top = face.Bottom = face.Edge = MatchTheme.Lavender;
                    face.SetVerticesDirty();
                }
                var medal=Box("Career Level "+level,6,52+i*76,62,62,current?MatchTheme.Lavender:MatchTheme.Raised,current?MatchTheme.Lavender:MatchTheme.Surface,MatchTheme.Edge,31);TextAt(medal,level.ToString(),0,0,62,62,30,current?MatchTheme.Background:MatchTheme.Text,true);
                if(locked)row.interactable=false;
            }
            int badgeCount=0;for(int b=0;b<6;b++)if((Career.BadgeMask&(1<<b))!=0)badgeCount++;
            var detail=Box("Career Level Detail",6,448,bw-12,112,MatchTheme.Surface,MatchTheme.Surface,MatchTheme.Edge,18);TextAt(detail,CareerProgress.Titles[selectedCareerLevel-1],4,4,bw-20,34,23,MatchTheme.Text,true);TextAt(detail,"Seviye eşiği: "+((selectedCareerLevel-1)*500)+" XP\n"+badgeCount+" / 6 başarı · "+Career.Data.ties+" beraberlik",12,42,bw-36,62,17,MatchTheme.Text);
            content=outer;Footer(w,h,"YARIŞMAYA KATIL",StartMatch,"Profilim",()=>Show(CentreScreen.Profile));
        }
        private void DrawEditProfile(float w,float h)
        {
            bool keyboardForm=h<700;
            if(keyboardForm)TextAt(content,"PROFİLİ DÜZENLE",24,12,w-48,44,26,MatchTheme.Lavender,true);else CareerHeading("PROFİLİ DÜZENLE",w);
            var field=Box("Profile Name",24,keyboardForm?70:196,w-48,60,MatchTheme.Surface,MatchTheme.Surface,MatchTheme.Edge,16);var panel=field.GetComponent<StudioPanel>();panel.raycastTarget=true;profileInput=field.gameObject.AddComponent<InputField>();profileInput.targetGraphic=panel;profileInput.textComponent=TextAt(field,"",14,0,w-76,60,24,MatchTheme.Text,false,TextAnchor.MiddleLeft);profileInput.characterLimit=16;profileInput.text=profileDraft;profileInput.onValueChanged.AddListener(v=>profileDraft=v);
            if(!keyboardForm){
            TextAt(content,"Avatarını seç",24,284,w-48,38,22,MatchTheme.Text,true);
            string[] names={"Yıldız","Yarışmacı","Robot","Çark"};float cw=(w-84)/4;
            for(int i=0;i<4;i++){int chosen=i;var button=ActionButton(names[i]+(avatarDraft==i?" ✓":""),24+i*(cw+12),412,cw,54,()=>{avatarDraft=chosen;Draw();},avatarDraft==i,14);Avatar(content,24+i*(cw+12)+(cw-68)/2,330,68,i);}
            }
            profileError=TextAt(content,keyboardForm?"Avatarını klavyeyi kapatınca değiştirebilirsin.\nAdın bu cihazda saklanır.":"Adın yalnızca bu cihazda saklanır.",24,keyboardForm?146:486,w-48,keyboardForm?52:76,18,MatchTheme.Muted);
            Footer(w,h,"KAYDET",SaveProfile,"Vazgeç",()=>Show(CentreScreen.Profile));
            if(profileRestore){profileRestore=false;profileInput.ActivateInputField();StartCoroutine(RestoreProfileFocus(profileInput));}
        }
        private void RememberProfileFocus(){if(ScreenState==CentreScreen.EditProfile&&profileInput!=null&&profileInput.isFocused){profileRestore=true;profileAnchor=profileInput.selectionAnchorPosition;profileFocus=profileInput.selectionFocusPosition;}}
        private System.Collections.IEnumerator RestoreProfileFocus(InputField expected){yield return null;if(ScreenState!=CentreScreen.EditProfile||profileInput!=expected||expected==null)yield break;expected.selectionAnchorPosition=Mathf.Clamp(profileAnchor,0,expected.text.Length);expected.selectionFocusPosition=Mathf.Clamp(profileFocus,0,expected.text.Length);}
        private void DrawCareerResult(float w,float y)
        {
            animatedXp=null;animatedXpFill=null;
            if(resultReceipt==null){TextAt(content,String.IsNullOrEmpty(careerNotice)?"Kariyer sonucu hazırlanıyor…":careerNotice,24,y,w-48,52,16,MatchTheme.Text);if(careerFailure)ActionButton("Kaydı yeniden dene",24,y+56,w-48,48,()=>{careerFailure=false;SettleCareer();Draw();},true,18);return;}
            var box=Box("Result Career XP",24,y,w-48,96,MatchTheme.Raised,MatchTheme.Surface,MatchTheme.Edge,18);box.GetComponent<StudioPanel>().raycastTarget=true;box.gameObject.AddComponent<Button>().onClick.AddListener(()=>resultAnimation=.8f);TextAt(box,"KARİYER",16,4,(w-48)/2,34,20,MatchTheme.Text,true,TextAnchor.MiddleLeft);TextAt(box,"+"+resultReceipt.Award+" XP",w/2-20,4,w/2-48,34,23,MatchTheme.Mint,true);
            XpBar(38,y+48,w-76,resultReceipt.xpAfter,out animatedXp,out animatedXpFill);
            string badges="";for(int b=0;b<6;b++)if((resultReceipt.newBadges&(1<<b))!=0)badges+=(badges.Length==0?"":" · ")+CareerProgress.Badges[b];
            if(badges.Length>0){var achievement=Box("New Career Achievement",24,y+108,w-48,62,MatchTheme.Surface,MatchTheme.Surface,MatchTheme.Edge,16);Star(achievement,12,14,34,MatchTheme.Metal);TextAt(achievement,"YENİ BAŞARI · "+badges,58,4,w-118,54,17,MatchTheme.Text,true,TextAnchor.MiddleLeft);}
        }
    }
}
