using System;
using UnityEngine;
using Button=UnityEngine.UI.Button;
using Text=UnityEngine.UI.Text;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public GameObject MapScreen,StoryScreen;
        public Button MapBackButton,MapListButton,StoryBackButton,StoryStartButton;
        public Button[] MapButtons=Array.Empty<Button>();
        public Text StoryTitle,StoryBody,StoryGoal;
        int selectedStation=-1;bool mapDirty=true;
        public void BuildMapUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            if(CareerButtons.Length<MetroProductCatalog.CareerCount)
            {
                int old=CareerButtons.Length;Array.Resize(ref CareerButtons,MetroProductCatalog.CareerCount);
                for(int i=old;i<CareerButtons.Length;i++)CareerButtons[i]=Action(CareerContent,"Career "+i,"",0,1,1,1,false);
            }
            if(!MapScreen)
            {
                MapScreen=Screen("Station map");StoryScreen=Screen("Station story");
                Label(MapScreen.transform,"Map heading","İSTANBUL\nGECE HATTI",32,.08f,.80f,.92f,.94f,Color.white,true,TextAnchor.MiddleLeft);
                string[] families={"KADIKÖY","AYRILIK","ÜNALAN"};
                MapButtons=new Button[MetroProductCatalog.CareerCount];
                for(int col=0;col<3;col++)
                {
                    float x=.08f+col*.29f;
                    Label(MapScreen.transform,"Line "+col,families[col],11,x,.735f,x+.26f,.79f,Hex("66dfef"),true);
                    var line=Panel("Line route "+col,MapScreen.transform,x+.125f,.245f,x+.135f,.74f,Hex("65527f"));line.raycastTarget=false;
                    for(int row=0;row<4;row++)
                    {
                        int index=row<3?col*3+row:9+col;float top=.72f-row*.145f;
                        MapButtons[index]=Action(MapScreen.transform,"Map station "+index,"",x,top-.105f,x+.26f,top,false);
                        MapButtons[index].GetComponentInChildren<Text>().fontSize=12;
                    }
                }
                MapListButton=Action(MapScreen.transform,"List view","BÖLÜM LİSTESİ",.08f,.115f,.92f,.185f,false);
                MapBackButton=Action(MapScreen.transform,"Map home","← ANA MENÜ",.08f,.025f,.92f,.095f,false);
                StoryTitle=Label(StoryScreen.transform,"Story title","",32,.08f,.72f,.92f,.93f,Color.white,true,TextAnchor.MiddleLeft);
                StoryBody=Label(StoryScreen.transform,"Short story","",18,.08f,.53f,.92f,.70f,Hex("beb5d0"),false,TextAnchor.MiddleLeft);
                StoryGoal=Label(StoryScreen.transform,"Skill target","",16,.08f,.35f,.92f,.52f,Hex("66dfef"),true,TextAnchor.MiddleLeft);
                StoryStartButton=Action(StoryScreen.transform,"Start selected station","SÜRÜŞE BAŞLA →",.08f,.21f,.92f,.30f,true);
                StoryBackButton=Action(StoryScreen.transform,"Back to map","← HARİTA",.08f,.10f,.92f,.18f,false);
                MapScreen.SetActive(false);StoryScreen.SetActive(false);
            }
            HomeCareerButton.GetComponentInChildren<Text>().text="İSTASYON HARİTASI →";
            BindMapUI();mapDirty=true;
        }
        void BindMapUI()
        {
            Wire(HomeCareerButton,OpenMap);Wire(MapBackButton,PublicOpenHome);Wire(MapListButton,OpenCareer);Wire(StoryBackButton,OpenMap);
            Wire(StoryStartButton,()=>{if(selectedStation>=0&&BetweenRuns())StartCareer(selectedStation);});
            for(int i=0;i<MapButtons.Length;i++){int index=i;Wire(MapButtons[i],()=>OpenStationStory(index));}
            for(int i=0;i<CareerButtons.Length;i++){int index=i;Wire(CareerButtons[i],()=>StartCareer(index));}
        }
        public void OpenMap(){if(!BetweenRuns())return;legacy=false;page=ProductPage.Map;mapDirty=dirty=true;MenuSound();Render();}
        public void OpenStationStory(int index)
        {
            if(!BetweenRuns()||!Profile.IsUnlocked(index))return;
            selectedStation=index;var definition=MetroProductCatalog.Career(game.route,index);
            StoryTitle.text=definition.Title.ToUpperInvariant();
            StoryBody.text=index>=9?MetroCareerFinals.Story(index):index<3?"Vapur sesleri geride kaldı. Kadıköy'ün ışıkları yeni bir sürüşe yol açıyor.":index<6?"Bakım ekibi çekildi. İki hattı birleştiren geçitte kendi ritmini bul.":"Son aktarmaya az kaldı. Şehrin gece akışını kesmeden hattı tamamla.";
            StoryGoal.text=index>=9?MetroCareerFinals.Tutorial(index):definition.ObjectiveLabel+"\n"+definition.StarHint;
            if(!Application.isMobilePlatform&&index==10)StoryGoal.text=StoryGoal.text.Replace("basılı tut","M tuşunu basılı tut");
            page=ProductPage.Story;dirty=true;MenuSound();Render();
        }
        void RenderMapUI()
        {
            if(!MapScreen)return;
            MapScreen.SetActive(!legacy&&page==ProductPage.Map);StoryScreen.SetActive(!legacy&&page==ProductPage.Story);
            if(page!=ProductPage.Map||legacy)return;
            if(!mapDirty)return;mapDirty=false;
            for(int i=0;i<MapButtons.Length;i++)
            {
                var level=Profile.Level(i);MapButtons[i].interactable=level.Unlocked;
                string name=i>=9?new[]{"DUVAR FİNALİ","MANUAL FİNALİ","PULSE FİNALİ"}[i-9]:new[]{"İLK AKIŞ","UZUN HAT","ÇİP ROTASI","GEÇİŞ RİTMİ","ÜST HAT","AKTARMA","SERVİS","YÜKSEK ROTA","SON AKIŞ"}[i];
                MapButtons[i].GetComponentInChildren<Text>().text=(i+1).ToString("00")+" · "+name+"\n"+(level.Completed?new string('★',level.Stars):level.Unlocked?"BAŞLA →":"KİLİTLİ");
            }
        }
    }
}
