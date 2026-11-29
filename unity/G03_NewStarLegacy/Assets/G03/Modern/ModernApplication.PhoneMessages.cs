using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private void PhoneMessages()
        {
            PhoneHeader("MESAJLAR",()=>OpenPhoneApp("Home"));
            var story=ModernStories.Current(Match.Profile);bool pending=ModernStories.CanChoose(Match.Profile);
            Label(page,"KULÜP SOHBETLERİ",.05f,.155f,.90f,.033f,13,Gold,TextAnchor.MiddleLeft);
            var contact=Button(page,"",.05f,.218f,.90f,.147f,()=>OpenPhoneApp("Chat"),false,20);contact.name="Mesajlar aktif sohbet";
            PhoneContactAvatar(contact.transform,story.Sender,.035f,.18f,.17f,.60f);
            Label(contact.transform,story.Sender,.24f,.12f,.69f,.26f,21,Ink,TextAnchor.MiddleLeft);
            Label(contact.transform,pending?story.Body.Replace("\n"," "):ModernStories.LastChoice(Match.Profile),.24f,.46f,.69f,.40f,15,Muted,TextAnchor.MiddleLeft);
            Label(page,pending?"1 YENİ MESAJ":"TÜM MESAJLAR OKUNDU",.05f,.403f,.90f,.028f,12,pending?Gold:Muted,TextAnchor.MiddleLeft);
            bool rivalry=Match.Profile.expansionEnabled;
            var note=Card(page,"Message context",.05f,.489f,.90f,rivalry?.10f:.178f,new Color(Surface.r,Surface.g,Surface.b,.94f));
            PhoneAppIcon(note,"Messages",.055f,.15f,.14f,.35f,Gold);
            Label(note,"Bir seçim. Sahada gerçek etkisi.",.24f,.12f,.70f,.31f,20,Ink,TextAnchor.MiddleLeft);
            Label(note,rivalry?"Yeni rekabet mesajın aşağıda.":"Kulüp çevrenden gelen mesajlar kariyerine göre değişir. Yeni sohbetler sonraki maç haftalarında gelir.",.055f,.55f,.89f,.36f,rivalry?13:15,Muted,TextAnchor.MiddleLeft);
            if(rivalry)Button(page,"REKABET MESAJI · "+ModernExpansionCareer.RivalName(Match.Profile),.05f,.607f,.90f,.075f,RivalPanel,false,14);
            Button(page,"MENAJER · SÖZLEŞME / KARAR",.05f,.70f,.90f,.075f,CareerDecisionPanel,true,17);
            Button(page,"TELEFONA DÖN",.05f,.796f,.90f,.075f,()=>OpenPhoneApp("Home"),false,18);
        }
        private void RenderPhoneConversation()
        {
            var story=ModernStories.Current(Match.Profile);bool pending=ModernStories.CanChoose(Match.Profile);
            PhoneHeader("MESAJLAR",()=>OpenPhoneApp("Messages"));
            var contact=Card(page,"Conversation contact",.05f,.132f,.90f,.108f,new Color(Surface.r,Surface.g,Surface.b,.96f));
            PhoneContactAvatar(contact,story.Sender,.03f,.14f,.15f,.72f);
            Label(contact,story.Sender,.22f,.14f,.72f,.35f,22,Ink,TextAnchor.MiddleLeft);
            Label(contact,"KULÜP SOHBETİ  ·  HAFTA "+ModernCareer.Week(Match.Profile),.22f,.62f,.73f,.22f,11,Muted,TextAnchor.MiddleLeft);
            Label(page,"BU HAFTA",.05f,.262f,.90f,.025f,11,Muted);
            var incoming=Card(page,"Incoming phone message",.05f,.305f,.84f,.172f,Raised);
            Label(incoming,story.Body,.055f,.09f,.89f,.76f,21,Ink,TextAnchor.MiddleLeft);
            Label(incoming,"ALINDI",.05f,.86f,.89f,.10f,9,Muted,TextAnchor.MiddleRight);
            if(pending)
            {
                var owner=Match;int week=Match.Profile.matches,storyId=story.Id;
                Label(page,"NASIL YANITLAYACAKSIN?",.05f,.537f,.90f,.027f,12,Gold,TextAnchor.MiddleLeft);
                ChoiceButton(story.OptionA,story.EffectA(Match.Profile),.05f,.594f,.90f,.108f,()=>ChoosePhoneStory(owner,week,storyId,true),true);
                ChoiceButton(story.OptionB,story.EffectB(Match.Profile),.05f,.724f,.90f,.108f,()=>ChoosePhoneStory(owner,week,storyId,false),false);
            }
            else
            {
                var outgoing=Card(page,"Outgoing phone reply",.15f,.511f,.80f,.133f,Gold);
                Label(outgoing,ModernStories.LastChoice(Match.Profile),.055f,.12f,.89f,.67f,21,Bg,TextAnchor.MiddleLeft);
                Label(outgoing,"GÖNDERİLDİ  ✓✓",.055f,.81f,.89f,.12f,9,Bg,TextAnchor.MiddleRight);
                var response=Card(page,"Phone contact response",.05f,.677f,.84f,.113f,Raised);
                Label(response,ModernStories.Response(Match.Profile),.06f,.12f,.88f,.72f,19,Ink,TextAnchor.MiddleLeft);
                Label(page,"Bu haftanın kararı kaydedildi.",.05f,.826f,.90f,.028f,13,Muted);
            }
        }
        private void ChoosePhoneStory(ModernMatch owner,int week,int id,bool first)
        {
            if(!ReferenceEquals(Match,owner)||Tab!="Telefon"||PhoneApp!="Chat"||Match.Profile.matches!=week||ModernStories.Current(Match.Profile).Id!=id)return;
            ChooseStory(first);
        }
        private void PhoneContactAvatar(Transform parent,string sender,float x,float y,float w,float h)
        {
            if(sender.Contains("HOCA"))Artwork(parent,"Coach chat avatar",x,y,w,h,"coach");
            else
            {
                var avatar=Card(parent,"Contact monogram",x,y,w,h,Raised);
                Label(avatar,sender.Substring(0,1),0,0,1,1,25,Gold);
            }
        }
    }
}
