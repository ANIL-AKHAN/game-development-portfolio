using UnityEngine;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private void FootballMomentsPanel()
        {
            if(Match.Phase!=ModernPhase.Home||Match.Paused||standalone)return;
            CloseModal();modal=Rect("Football moments",safe,0,0,1,1);
            var generation=modal;var owner=Match;
            Panel(modal,"Moments shade",0,0,1,1,new Color(0,0,0,.90f));
            Card(modal,"Moments card",.035f,.12f,.93f,.77f);
            Label(modal,"YENİ SAHA ANLARI",.08f,.15f,.84f,.05f,25,Gold);
            Label(modal,"Ücretsiz tekrar · Kariyer ilerlemeni değiştirmez.",.08f,.215f,.84f,.045f,15,Muted);
            var scenarios=ModernScenarioCatalog.DepthScenarios;
            for(int i=0;i<scenarios.Length;i++)
            {
                var scenario=scenarios[i];
                Button(modal,scenario.Name,.08f,.28f+i*.082f,.84f,.075f,()=>
                {
                    if(generation!=modal||!ReferenceEquals(owner,Match)||Match.Phase!=ModernPhase.Home||Match.Paused||standalone)return;
                    CloseModal();
                    StartStandalone(new ModernChallenge("practice-depth-"+scenario.Id,scenario.Name,scenario.Objective,scenario.Id,2,WeatherKind.Sunny,scenario.FailureHint,true),true);
                },i==0,18);
            }
            Button(modal,"GERİ",.08f,.80f,.84f,.075f,CloseModal,false,20);
        }
    }
}
