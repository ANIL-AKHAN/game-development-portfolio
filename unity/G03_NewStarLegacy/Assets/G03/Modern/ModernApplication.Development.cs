using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private void DevelopmentPanel()
        {
            if(Match.Phase!=ModernPhase.Home||standalone)return;
            var p=Match.Profile;ModernCareer.Normalize(p);CloseModal();
            modal=Rect("Player development",safe,0,0,1,1);
            var generation=modal;var owner=Match;int week=p.matches;
            bool Current(){return generation==modal&&ReferenceEquals(owner,Match)&&week==p.matches&&Match.Phase==ModernPhase.Home&&!Match.Paused;}
            Panel(modal,"Development shade",0,0,1,1,new Color(0,0,0,.90f));Card(modal,"Development card",.035f,.12f,.93f,.77f);
            Label(modal,"OYUNCU KİMLİĞİ / GELİŞİM",.08f,.15f,.84f,.045f,23,Gold);
            Label(modal,ModernPlayerDevelopment.Identity(p)+" · PUAN "+p.developmentPoints,.08f,.205f,.84f,.04f,16,Ink);
            if(!p.identityChosen)
            {
                Label(modal,"Ayak ve rol seçimi kalıcıdır. Her maç 1 gelişim puanı.",.08f,.26f,.84f,.055f,14,Muted);
                string[] roles={"BİTİRİCİ · ŞUT","OYUN KURUCU · PAS","KANAT · KONTROL"};
                for(int a=0;a<3;a++)for(int f=0;f<2;f++)
                {
                    int role=a,foot=f;
                    Button(modal,(f==0?"SAĞ · ":"SOL · ")+roles[a],.07f+f*.44f,.335f+a*.12f,.42f,.10f,()=>{if(!Current())return;if(ModernPlayerDevelopment.ChooseIdentity(p,foot,role))Save();DevelopmentPanel();},false,14);
                }
            }
            else
            {
                int[] levels={p.finishingLevel,p.passingLevel,p.controlLevel};string[] names={"BİTİRİŞ","PAS","KONTROL"};
                for(int i=0;i<3;i++)
                {
                    int skill=i;
                    Button(modal,names[i]+" "+levels[i]+" / 3 · +1",.08f,.28f+i*.095f,.84f,.08f,()=>{if(!Current())return;if(ModernPlayerDevelopment.Upgrade(p,skill))Save();DevelopmentPanel();},i==0,19);
                }
                Label(modal,"Şut +%"+System.Math.Round((ModernPlayerDevelopment.ShotPower(p)-1)*100)+" · Pas +%"+System.Math.Round(ModernPlayerDevelopment.PassAccuracy(p)*100)+" · Kontrol +%"+System.Math.Round(ModernPlayerDevelopment.ControlBonus(p)*100),.08f,.575f,.84f,.035f,15,Muted);
                Button(modal,p.jointTrainingMatch==p.matches?"EFE İLE ANTRENMAN TAMAM":"EFE İLE ÇALIŞ · KİMYA +3",.08f,.635f,.84f,.075f,()=>{if(!Current())return;if(ModernPlayerDevelopment.JointTraining(p))Save();DevelopmentPanel();},false,18);
                Label(modal,ModernPlayerDevelopment.ComboReady(p)?"ÖZEL DUVAR PASI HAZIR":"Kombo: kimya 65 + ortak antrenman + Efe'ye takım yanıtı",.08f,.725f,.84f,.045f,13,Muted);
            }
            Button(modal,"TAMAM",.08f,.795f,.84f,.075f,()=>{CloseModal();Render();},true,20);
        }
        private void CareerDecisionPanel()
        {
            if(Match.Phase!=ModernPhase.Home||standalone)return;
            var p=Match.Profile;CloseModal();modal=Rect("Career decisions",safe,0,0,1,1);
            Panel(modal,"Career shade",0,0,1,1,new Color(0,0,0,.90f));Card(modal,"Contract card",.035f,.12f,.93f,.77f);
            Label(modal,"MENAJER / KARİYER",.08f,.15f,.84f,.05f,24,Gold);
            Label(modal,ModernPlayerDevelopment.Club(p)+" · #"+p.shirtNumber+" · "+p.contractWeeks+" MAÇ SÖZLEŞME",.08f,.22f,.84f,.055f,17,Ink);
            string[] names={p.captain?"KAPTANLIK KABUL EDİLDİ":"KAPTANLIK · 4 MAÇ / GÜVEN 70 / KİMYA 65","KIYI SK · TRANSFER +150","KULÜBÜMLE 8 MAÇ YENİLE","7 NUMARAYI SEÇ","10 NUMARAYI SEÇ"};
            for(int i=0;i<names.Length;i++)
            {
                int decision=i;var owner=Match;int week=p.matches;var generation=modal;
                Button(modal,names[i],.08f,.31f+i*.085f,.84f,.075f,()=>{if(generation!=modal||!ReferenceEquals(owner,Match)||week!=p.matches||Match.Phase!=ModernPhase.Home||Match.Paused)return;if(ModernPlayerDevelopment.DecideCareer(p,decision))Save();CareerDecisionPanel();},false,i==0?13:17);
            }
            Label(modal,p.careerDecisionMatch==p.matches?"Bu haftanın kararı kaydedildi.":"Haftada bir karar. Transfer / yenileme: son 2 maç; transfer güven 60.",.08f,.75f,.84f,.04f,12,Muted);
            Button(modal,"TAMAM",.08f,.805f,.84f,.075f,()=>{CloseModal();Render();},true,19);
        }
    }
}
