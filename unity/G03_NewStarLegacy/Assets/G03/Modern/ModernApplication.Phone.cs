using System;
using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        public string PhoneApp { get; private set; }="Home";
        private static readonly string[] PhoneApps={"Messages","Social","Gallery","Game"};
        private static readonly string[] PhoneNames={"Mesajlar","Sosyal","Galeri","Mini Oyun"};

        private void ResetPhoneNavigation(){PhoneApp="Home";phoneGallerySelected=-1;phoneGalleryFilter=0;goalMemorySelected=-1;}
        public void OpenPhoneApp(string app)
        {
            if(Match==null||Match.Phase!=ModernPhase.Home||transitionActive||resultCommitPending)return;
            if(app!="Home"&&app!="Messages"&&app!="Chat"&&app!="Social"&&app!="Gallery"&&app!="Game")return;
            if(PhoneApp=="Game"&&app!="Game")PausePhoneGame();
            CloseModal();PhoneApp=app;Tab="Telefon";Render();
        }
        private void RenderPhone()
        {
            Artwork(page,"Phone stadium wallpaper",0,0,1,1,"tunnel").color=new Color(.52f,.66f,.59f,1);
            Shade(page,0,0,1,1,.42f,.90f);
            switch(PhoneApp)
            {
                case "Messages":PhoneMessages();break;
                case "Chat":StoryPhone();break;
                case "Social":PhoneSocial();break;
                case "Gallery":PhoneGallery();break;
                case "Game":PhoneGame();break;
                default:PhoneApp="Home";PhoneHome();break;
            }
            PhoneDock();
        }
        private string PhoneClock {get{return new[]{"15:00","20:45","21:00","18:30"}[(int)Match.Weather];}}
        private void PhoneHeader(string title,Action back)
        {
            Panel(page,"Phone status surface",0,0,1,.116f,new Color(Bg.r,Bg.g,Bg.b,.94f)).raycastTarget=false;
            Label(page,"CLUB PHONE",.055f,.008f,.65f,.025f,13,Muted,TextAnchor.MiddleLeft);
            var goBack=Button(page,"",.025f,.034f,.15f,.082f,()=>back(),false,16);goBack.name="Telefon geri";
            goBack.GetComponent<UnityEngine.UI.Image>().color=Color.clear;
            Icon(goBack.transform,ClubIcon.Arrow,.28f,.28f,.44f,.44f,Ink);
            goBack.transform.GetChild(goBack.transform.childCount-1).localRotation=Quaternion.Euler(0,0,180);
            Label(page,title,.20f,.049f,.74f,.052f,26,Ink,TextAnchor.MiddleLeft);
        }
        private void PhoneHome()
        {
            PhoneHeader("DENİZ'İN TELEFONU",()=>SwitchTab("Kariyer"));
            var identity=Card(page,"Phone identity",.05f,.135f,.90f,.105f);
            Avatar(identity,.02f,.02f,.19f,.96f,Match.Profile.outfit,true,true);
            Label(identity,"DENİZ YILMAZ",.24f,.13f,.71f,.36f,25,Ink,TextAnchor.MiddleLeft);
            Label(identity,ModernPlayerDevelopment.Club(Match.Profile)+" · #"+Match.Profile.shirtNumber+(Match.Profile.captain?" · KAPTAN":""),.24f,.59f,.71f,.24f,14,Muted,TextAnchor.MiddleLeft);
            bool hasResult=ModernPresentationResult.Valid(LastPresentationResult);
            if(hasResult)PhoneLastResult(LastPresentationResult,.258f,.238f);
            float fixtureY=hasResult?.512f:.264f;
            var fixture=Button(page,"",.05f,fixtureY,.90f,.145f,()=>BeginMatchPreparation("Telefon"),false,18);fixture.name="Telefon maç kartı";
            Label(fixture.transform,"SIRADAKİ MAÇ  /  "+ModernCareer.Week(Match.Profile)+". HAFTA",.055f,.08f,.72f,.20f,13,Gold,TextAnchor.MiddleLeft);
            Label(fixture.transform,ModernCareer.Opponent(Match.Profile),.055f,.34f,.68f,.27f,24,Ink,TextAnchor.MiddleLeft);
            Label(fixture.transform,ModernPlayerDevelopment.Club(Match.Profile)+" · Hazırlığa geç ›",.055f,.68f,.71f,.21f,14,Muted,TextAnchor.MiddleLeft);
            var weather=Rect("Phone match weather",fixture.transform,.79f,.16f,.13f,.36f).gameObject.AddComponent<WeatherIcon>();weather.Kind=Match.Weather;weather.raycastTarget=false;
            Label(fixture.transform,MatchWeather.Temperature(Match.Weather),.75f,.63f,.20f,.22f,16,Ink);
            var story=ModernStories.Current(Match.Profile);bool unread=ModernStories.CanChoose(Match.Profile);
            float messageY=hasResult?.674f:.432f;
            var message=Button(page,"",.05f,messageY,.90f,.100f,()=>OpenPhoneApp("Chat"),false,18);message.name="Telefon son mesaj";
            PhoneAppIcon(message.transform,"Messages",.035f,.20f,.13f,.54f,Gold);
            Label(message.transform,story.Sender,.20f,.13f,.65f,.28f,19,Ink,TextAnchor.MiddleLeft);
            string preview=unread?story.Body.Replace("\n"," "):"Sen: "+ModernStories.LastChoice(Match.Profile);
            if(preview.Length>34)preview=preview.Substring(0,31)+"…";
            Label(message.transform,preview,.20f,.53f,.70f,.24f,13,Muted,TextAnchor.MiddleLeft);
            if(unread)Label(message.transform,"1",.87f,.15f,.09f,.28f,16,Gold);
            if(!hasResult)
            {
                Label(page,"KULÜP ALBÜMÜ",.055f,.553f,.76f,.027f,13,Muted,TextAnchor.MiddleLeft);
                PhonePhotoTile("tunnel",.05f,.595f,.435f,.174f,"Maç günü");
                PhonePhotoTile("social",.515f,.595f,.435f,.174f,"Deniz · #"+Match.Profile.shirtNumber);
            }
            Button(page,"MAÇ HAZIRLIĞI",.05f,.798f,.90f,.078f,()=>BeginMatchPreparation("Telefon"),true,23);
        }
        private void PhonePhotoTile(string asset,float x,float y,float width,float height,string label)
        {
            var button=Button(page,"",x,y,width,height,()=>OpenPhoneApp("Gallery"),false,15);button.name="Telefon fotoğraf "+asset;
            Panel(button.transform,"Phone photo background",.02f,.03f,.96f,.94f,Surface).raycastTarget=false;
            Avatar(button.transform,.02f,.03f,.96f,.94f,Match.Profile.outfit,true,true);
            Shade(button.transform,.02f,.54f,.96f,.43f,0,.9f);
            Label(button.transform,label,.07f,.72f,.86f,.21f,14,Ink,TextAnchor.MiddleLeft);
        }
        private static void PhoneAppIcon(Transform parent,string app,float x,float y,float w,float h,Color tint)
        {
            var glyph=Rect("Phone icon "+app,parent,x,y,w,h).gameObject.AddComponent<ModernPhoneIcons>();glyph.App=app;glyph.color=tint;glyph.raycastTarget=false;
        }
        private void PhoneDock()
        {
            var dock=Card(page,"Phone app dock",.025f,.90f,.95f,.085f,new Color(.065f,.14f,.11f,.98f));
            for(int i=0;i<4;i++)
            {
                string app=PhoneApps[i];bool selected=PhoneApp==app||(app=="Messages"&&PhoneApp=="Chat");
                var button=Button(dock,PhoneNames[i],.015f+i*.247f,.025f,.232f,.95f,()=>OpenPhoneApp(app),false,12);button.name="Telefon "+PhoneNames[i];
                button.GetComponent<UnityEngine.UI.Image>().color=selected?Raised:new Color(0,0,0,0);
                PlaceButtonLabel(button,.01f,.62f,.98f,.30f,TextAnchor.MiddleCenter);
                button.GetComponentInChildren<UnityEngine.UI.Text>().color=selected?Gold:Ink;
                PhoneAppIcon(button.transform,app,.25f,.04f,.50f,.53f,selected?Gold:Ink);
                if(app=="Messages"&&ModernStories.CanChoose(Match.Profile))
                {
                    var dot=Panel(button.transform,"Unread message badge",.73f,.04f,.17f,.21f,Gold);dot.sprite=ModernProUI.Rounded;dot.type=UnityEngine.UI.Image.Type.Sliced;dot.raycastTarget=false;
                    Label(dot.transform,"1",0,0,1,1,10,Bg);
                }
            }

        }
    }
}
