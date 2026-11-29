using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private int phoneGalleryFilter;
        private int phoneGallerySelected=-1;
        private int goalMemorySelected=-1;
        private static readonly string[] PhonePhotoKeys={"social","tunnel","hero","outfit-0","outfit-1","outfit-2"};
        private static readonly string[] PhonePhotoNames={"Maç forması","Çapraz görünüm","Sırt numarası","Kulüp forması","Deplasman forması","Gece forması"};
        public int PhoneGalleryFilter {get{return phoneGalleryFilter;}}
        public int PhoneGallerySelected {get{return phoneGallerySelected;}}
        public void SetPhoneGalleryFilter(int filter)
        {phoneGalleryFilter=Mathf.Clamp(filter,0,3);phoneGallerySelected=-1;goalMemorySelected=-1;if(Tab=="Telefon"&&PhoneApp=="Gallery")Render();}
        public void OpenPhonePhoto(int index)
        {if(index<0||index>=PhonePhotoKeys.Length)return;phoneGallerySelected=index;OpenPhoneApp("Gallery");}
        private void PhoneGallery()
        {
            if(goalMemorySelected>=0&&goalMemorySelected<Match.Profile.goalMemories.Length)
            {
                PhoneHeader("GOL KAYDI",()=>{goalMemorySelected=-1;Render();});
                var memory=Match.Profile.goalMemories[goalMemorySelected];
                var card=Card(page,"Real goal metadata",.055f,.18f,.89f,.42f);
                Label(card,"MAÇ "+memory.match+" · "+memory.opponent,.05f,.08f,.9f,.15f,22,Gold);
                Label(card,memory.home+" : "+memory.away+" · "+memory.goals+" GOL",.05f,.30f,.9f,.20f,30,Ink);
                Label(card,"MAÇ ÖZETİ\nGerçek kariyer maçından sonuç kaydı.",.05f,.6f,.9f,.28f,16,Muted);
                if(ModernGoalMedia.HasClip(Store.DirectoryPath,memory.matchId))Button(page,"GOL TEKRARINI İZLE",.055f,.66f,.89f,.09f,()=>ViewGoalReplay(memory.matchId),true,20);
                else Label(page,"Bu maç için görüntü kaydı bulunmuyor.",.055f,.66f,.89f,.08f,16,Muted);
                return;
            }
            if(phoneGallerySelected>=0)
            {
                PhoneHeader("FOTOĞRAF",()=>{phoneGallerySelected=-1;Render();});
                var frame=Rect("Gallery photo frame",page,.055f,.17f,.89f,.57f);
                Panel(frame,"Gallery portrait backdrop",0,0,1,1,Surface).raycastTarget=false;
                Avatar(frame,0,0,1,1,phoneGallerySelected<3?Match.Profile.outfit:phoneGallerySelected-3,phoneGallerySelected<3,true,phoneGallerySelected<3?phoneGallerySelected:0,true);
                Label(page,PhonePhotoNames[phoneGallerySelected],.07f,.755f,.86f,.047f,23,Ink);
                Label(page,"GÜNCEL FORMA GÖRÜNÜMÜ  ·  "+(phoneGallerySelected+1)+" / "+PhonePhotoKeys.Length,.07f,.813f,.86f,.026f,11,Muted);
                return;
            }
            PhoneHeader("GALERİ",()=>OpenPhoneApp("Home"));
            string[] filters={"Tümü","Maç","Stil","Goller"};
            for(int i=0;i<4;i++)
            {
                int selected=i;
                Button(page,filters[i],.055f+i*.227f,.135f,.212f,.084f,()=>SetPhoneGalleryFilter(selected),phoneGalleryFilter==i,16);
            }
            if(phoneGalleryFilter==3)
            {
                var memories=Match.Profile.goalMemories;
                if(memories.Length==0)Label(page,"İlk kariyer golünden sonra maç kaydın burada.",.065f,.30f,.87f,.15f,20,Muted);
                for(int i=0;i<System.Math.Min(6,memories.Length);i++)
                {
                    int index=i;var memory=memories[i];
                    Button(page,"MAÇ "+memory.match+" · "+memory.opponent+" · "+memory.home+":"+memory.away,.055f,.245f+i*.095f,.89f,.08f,()=>OpenGoalMemory(index),false,16);
                }
                Label(page,"SON 6 GOLLÜ MAÇ · SONUÇ VE VARSA GERÇEK TEKRAR",.055f,.855f,.89f,.03f,10,Muted);return;
            }
            var indices=phoneGalleryFilter==1?new[]{0,1,2}:phoneGalleryFilter==2?new[]{3,4,5}:new[]{0,1,2,3,4,5};
            for(int n=0;n<indices.Length;n++)
            {
                int index=indices[n];float x=.055f+(n%2)*.46f,y=.244f+(n/2)*.205f;
                var tile=Button(page,"Fotoğraf: "+PhonePhotoNames[index],x,y,.43f,.185f,()=>OpenPhonePhoto(index),false,12);
                var text=tile.GetComponentInChildren<UnityEngine.UI.Text>();text.text="";
                Panel(tile.transform,"Photo thumbnail background",.012f,.015f,.976f,.97f,Surface).raycastTarget=false;
                var viewport=Rect("Current kit portrait viewport",tile.transform,.012f,.015f,.976f,.97f);
                viewport.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
                // Frame the actual head and chest of the same current player; the kit colors stay visible.
                Avatar(viewport,0,0,1,1,index<3?Match.Profile.outfit:index-3,index<3,true,index<3?index:0,true);
                Shade(tile.transform,.012f,.57f,.976f,.415f,0,.87f);
                Label(tile.transform,PhonePhotoNames[index],.065f,.72f,.87f,.22f,14,Ink,TextAnchor.MiddleLeft);
            }
            Label(page,"GÜNCEL FUTBOLCU VE FORMA PORTRELERİ",.06f,.862f,.88f,.023f,10,Muted);
        }
        public void OpenGoalMemory(int index)
        {
            if(index<0||index>=Match.Profile.goalMemories.Length)return;
            phoneGallerySelected=-1;goalMemorySelected=index;OpenPhoneApp("Gallery");
        }
        private static void FitPhonePhoto(ModernArtwork art)
        {
            var fitter=art.gameObject.AddComponent<UnityEngine.UI.AspectRatioFitter>();
            var texture=art.mainTexture;fitter.aspectMode=UnityEngine.UI.AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio=texture?texture.width/(float)texture.height:2f/3;
        }
    }
}
