using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private void PhoneSocial(){Social();}
        private void Social()
        {
            if(Tab=="Telefon")PhoneHeader("Sosyal",()=>OpenPhoneApp("Home"));
            else Header("KULÜP AKIŞI  /  HAFTA "+Compact(Match.Profile.matches+1),"SOSYAL",ClubIcon.Mail);
            Avatar(page,.04f,.117f,.10f,.056f,0,true,true);
            Label(page,ModernPlayerDevelopment.Club(Match.Profile),.17f,.115f,.52f,.031f,19,Ink,TextAnchor.MiddleLeft);
            Label(page,"@martisk  ·  MAÇ GÜNÜ",.17f,.148f,.55f,.023f,11,Muted,TextAnchor.MiddleLeft);
            Label(page,Compact(Match.Profile.followers),.72f,.122f,.24f,.031f,21,Gold,TextAnchor.MiddleRight);
            Label(page,"TAKİPÇİ",.72f,.156f,.24f,.018f,10,Muted,TextAnchor.MiddleRight);
            Panel(page,"Club editorial background",.035f,.186f,.93f,.250f,Surface).raycastTarget=false;
            Avatar(page,.28f,.186f,.44f,.250f,Match.Profile.outfit,true,true);
            Shade(page,.035f,.335f,.93f,.101f,0,.80f);
            Label(page,"BİZİM FORMAMIZ. BİZİM HİKÂYEMİZ.",.06f,.393f,.88f,.034f,19,Ink,TextAnchor.MiddleLeft);
            string summary=Match.Profile.matches==0?"Yeni hafta. Yeni hedef. 10 numaramız hazır.":ModernCareer.LastMatchSummary(Match.Profile);
            Label(page,summary,.04f,.453f,.92f,.055f,16,Ink,TextAnchor.MiddleLeft);
            Panel(page,"Social divider",.04f,.520f,.92f,.001f,Border).raycastTarget=false;
            Label(page,"TRİBÜN SESİ",.04f,.536f,.92f,.025f,11,Gold,TextAnchor.MiddleLeft);
            var fan=Card(page,"Fan social post",.04f,.560f,.92f,.090f);
            Label(fan,"@martitribun",.035f,.09f,.92f,.25f,12,Muted,TextAnchor.MiddleLeft);
            Label(fan,ModernPlayerDevelopment.FanReaction(Match.Profile),.035f,.37f,.92f,.58f,15,Ink,TextAnchor.MiddleLeft);
            bool posted=Match.Profile.lastSocialMatch==Match.Profile.matches;
            if(!posted)
            {
                Label(page,"HİKÂYENİ NASIL PAYLAŞACAKSIN?",.04f,.666f,.92f,.025f,12,Muted,TextAnchor.MiddleLeft);
                ChoiceButton("TAKIMI ÖNE ÇIKAR","Güven +"+CappedGain(Match.Profile.trust,2)+" · Kimya +"+CappedGain(Match.Profile.chemistry,3)+" · Takipçi +"+Mathf.Min(25,1000000000-Match.Profile.followers),.04f,.708f,.92f,.080f,()=>ShareSocial(true),true);
                ChoiceButton("BENİM ANIM","Takipçi +"+Mathf.Min(60,1000000000-Match.Profile.followers)+" · Odak −"+Mathf.Min(3,Match.Profile.focus),.04f,.807f,.92f,.080f,()=>ShareSocial(false),false);
            }
            else
            {
                string playerPost=Match.Profile.socialChoice==1?"Bu forma için birlikte. Efe ve tüm takıma teşekkürler!":"Işıklar açık. Sıradaki an benim. #10Numara";
                var response=Card(page,"Player social post",.04f,.678f,.92f,.111f);
                Label(response,"SEN · @deniz10   /   PAYLAŞILDI",.035f,.08f,.93f,.21f,11,Gold,TextAnchor.MiddleLeft);
                Label(response,playerPost,.035f,.36f,.93f,.53f,17,Ink,TextAnchor.MiddleLeft);
                Label(page,Match.Profile.socialChoice==1?"Efe: “Takım ruhu budur!”":"Tribün: “Şimdi sahada göster!”",.04f,.809f,.92f,.042f,18,Ink,TextAnchor.MiddleLeft);
                Label(page,"Yeni paylaşım bir sonraki maç haftasında.",.04f,.865f,.92f,.023f,11,Muted,TextAnchor.MiddleLeft);
            }
        }

        private void ShareSocial(bool team)
        {
            if(!Match.PostSocial(team))return;
            Play(touchSound);Save();Render();
        }

        private void SocialCard(string name,string author,string body,string footer,float y,float height,bool club)
        {
            var card=Card(page,name,.025f,y,.95f,height);
            Icon(card,club?ClubIcon.Shirt:ClubIcon.Football,.035f,.10f,.062f,.19f,Gold);
            Label(card,author,.12f,.075f,.83f,height<.1f?.26f:.19f,height<.1f?10:11,Ink,TextAnchor.MiddleLeft);
            Label(card,body,.04f,height<.1f?.37f:.30f,.92f,height<.1f?.58f:.47f,height<.1f?12:17,Ink,TextAnchor.MiddleLeft);
            if(height>=.1f)Label(card,footer,.04f,.81f,.92f,.14f,9,Muted,TextAnchor.MiddleLeft);
        }
    }
}
