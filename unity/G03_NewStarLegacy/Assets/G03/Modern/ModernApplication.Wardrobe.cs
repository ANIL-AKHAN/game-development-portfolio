using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private void Style()
        {
            Header("MAÇ ÖNCESİ  /  FORMA KOLEKSİYONU","STİL",ClubIcon.Shirt);
            Avatar(page,0,.102f,1,.303f,Match.Profile.outfit);
            Shade(page,0,.225f,1,.180f,0,1);
            Label(page,"SAHADAKİ FORMAN",.045f,.312f,.90f,.024f,11,Muted,TextAnchor.MiddleLeft);
            Label(page,ModernCosmetics.All[Match.Profile.outfit].Name.ToUpperInvariant(),.045f,.345f,.90f,.049f,29,Ink,TextAnchor.MiddleLeft);
            for(int i=0;i<ModernCosmetics.All.Length;i++)
            {
                int index=i;var cosmetic=ModernCosmetics.All[i];bool owned=ModernCosmetics.Owns(Match.Profile,index);
                bool selected=Match.Profile.outfit==i;
                var item=Button(page,cosmetic.Name,.04f,.425f+i*.091f,.92f,.080f,()=>{if(!ModernCosmetics.Owns(Match.Profile,index)&&!ModernCosmetics.Buy(Match.Profile,index))return;if(ModernCosmetics.Select(Match.Profile,index)){Play(touchSound);Save();Render();}},false,19);
                item.GetComponent<UnityEngine.UI.Image>().color=selected?Raised:Surface;
                item.interactable=owned||ModernCosmetics.CanBuy(Match.Profile,index);
                PlaceButtonLabel(item,.20f,.12f,.64f,.42f,TextAnchor.MiddleLeft);
                Avatar(item.transform,.018f,.08f,.145f,.84f,i);
                string cost=owned?(index<3?"ÜCRETSİZ":"KOLEKSİYONUNDA"):Match.Profile.followers<cosmetic.RequiredFollowers?cosmetic.RequiredFollowers+" TAKİPÇİ GEREKİR":cosmetic.Price+" JETON · KOZMETİK";
                Label(item.transform,cost,.20f,.60f,.64f,.25f,11,Muted,TextAnchor.MiddleLeft);
                Icon(item.transform,selected?ClubIcon.Check:ClubIcon.Shirt,.88f,.29f,.075f,.42f,selected?Gold:Muted);
                if(selected)Panel(item.transform,"Equipped accent",0,.10f,.007f,.80f,Gold).raycastTarget=false;
            }
            Label(page,"Forma renkleri kozmetiktir · Vuruş gücü değişmez",.04f,.884f,.92f,.020f,10,Muted);
        }
    }
}
