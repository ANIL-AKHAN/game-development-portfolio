using UnityEngine;
using Button=UnityEngine.UI.Button;
using Text=UnityEngine.UI.Text;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public Button Fps30Button,Fps60Button,ReducedMotionButton,ReducedEffectsButton,HapticsButton;
        MetroProfileV2 settingsProfile;
        int displayedFps;
        bool displayedMotion,displayedEffects,displayedHaptics;

        public void BuildSettingsUI(MetroGame target)
        {
            game=target;font=target.titleText.font;
            var score=target.safeArea.Find("Score");if(score){var image=score.GetComponent<UnityEngine.UI.Image>();if(image)panelSprite=image.sprite;}
            if(!SettingsScreen)return;
            if(!Fps30Button)
            {
            var title=SettingsScreen.transform.Find("Settings title");Move(title,.08f,.84f,.92f,.94f);
            if(title){var text=title.GetComponent<Text>();if(text){text.text="AYARLAR";text.fontSize=34;}}
            Move(SettingsScreen.transform.Find("Music title"),.08f,.74f,.77f,.79f);Move(MusicValue.transform,.77f,.74f,.92f,.79f);
            Move(MusicSlider.transform,.08f,.66f,.92f,.73f);
            Move(SettingsScreen.transform.Find("SFX title"),.08f,.58f,.77f,.63f);Move(SfxValue.transform,.77f,.58f,.92f,.63f);
            Move(SfxSlider.transform,.08f,.50f,.92f,.57f);
            Move(SettingsBackButton.transform,.08f,.05f,.92f,.125f);
            if(HomeSettingsButton){var label=HomeSettingsButton.GetComponentInChildren<Text>(true);if(label)label.text="AYARLAR";}
            Label(SettingsScreen.transform,"Frame rate label","HEDEF KARE HIZI",11,.08f,.445f,.92f,.49f,Hex("d3cce4"),true,TextAnchor.MiddleLeft);
            Fps30Button=Action(SettingsScreen.transform,"30 FPS","30 FPS",.08f,.36f,.47f,.435f,false);
            Fps60Button=Action(SettingsScreen.transform,"60 FPS","60 FPS",.53f,.36f,.92f,.435f,false);
            ReducedMotionButton=Action(SettingsScreen.transform,"Reduced motion","HAREKETİ AZALT · KAPALI",.08f,.255f,.92f,.335f,false);
            ReducedEffectsButton=Action(SettingsScreen.transform,"Reduced effects","EFEKTLERİ AZALT · KAPALI",.08f,.155f,.92f,.235f,false);
            ReducedMotionButton.GetComponentInChildren<Text>(true).fontSize=14;ReducedEffectsButton.GetComponentInChildren<Text>(true).fontSize=14;
            }
            if(!HapticsButton)HapticsButton=Action(SettingsScreen.transform,"Haptics preference","TİTREŞİM · AÇIK",.08f,.15f,.92f,.23f,false);
            BuildCitySettingsLayout(target,HapticsButton);
        }
        void BindSettingsUI()
        {
            Wire(HapticsButton,()=>SetHapticsEnabled(!Profile.HapticsEnabled));
            Wire(Fps30Button,()=>SetTargetFrameRate(30));Wire(Fps60Button,()=>SetTargetFrameRate(60));
            Wire(ReducedMotionButton,()=>SetReducedMotion(!Profile.ReducedMotion));Wire(ReducedEffectsButton,()=>SetReducedEffects(!Profile.ReducedEffects));
        }
        public bool SetHapticsEnabled(bool enabled)
        {
            if(game)game.CancelCityFeedback();
            return ProgressionTransaction(()=>{if(Profile.HapticsEnabled==enabled)return false;Profile.HapticsEnabled=enabled;return true;},"Titreşim tercihi kaydedildi.");
        }
        public bool SetTargetFrameRate(int fps)
        {
            if(fps!=30&&fps!=60)return false;
            return ProgressionTransaction(()=>{if(Profile.TargetFrameRate==fps)return false;Profile.TargetFrameRate=fps;return true;},"Kare hızı hedefi kaydedildi.");
        }
        public bool SetReducedMotion(bool reduced)=>ProgressionTransaction(()=>{if(Profile.ReducedMotion==reduced)return false;Profile.ReducedMotion=reduced;return true;},"Hareket tercihi kaydedildi.");
        public bool SetReducedEffects(bool reduced)=>ProgressionTransaction(()=>{if(Profile.ReducedEffects==reduced)return false;Profile.ReducedEffects=reduced;return true;},"Efekt tercihi kaydedildi.");

        void RenderSettingsUI()
        {
            if(!game||Profile==null||!Fps30Button)return;
            ApplyCitySettingsLayout();
            bool changed=settingsProfile!=Profile||displayedFps!=Profile.TargetFrameRate||displayedMotion!=Profile.ReducedMotion||displayedEffects!=Profile.ReducedEffects||displayedHaptics!=Profile.HapticsEnabled;
            if(!changed)return;
            if(Application.isPlaying)
            {
                var accessibility=game.GetComponent<MetroAccessibility>();if(!accessibility)accessibility=game.gameObject.AddComponent<MetroAccessibility>();
                accessibility.Apply(game,Profile);
            }
            Fps30Button.interactable=Profile.TargetFrameRate!=30;Fps60Button.interactable=Profile.TargetFrameRate!=60;
            ReducedMotionButton.GetComponentInChildren<Text>(true).text="HAREKETİ AZALT · "+(Profile.ReducedMotion?"AÇIK":"KAPALI");
            ReducedEffectsButton.GetComponentInChildren<Text>(true).text="EFEKTLERİ AZALT · "+(Profile.ReducedEffects?"AÇIK":"KAPALI");
            HapticsButton.GetComponentInChildren<Text>(true).text="TİTREŞİM · "+(Profile.HapticsEnabled?"AÇIK":"KAPALI");
            displayedHaptics=Profile.HapticsEnabled;
            settingsProfile=Profile;displayedFps=Profile.TargetFrameRate;displayedMotion=Profile.ReducedMotion;displayedEffects=Profile.ReducedEffects;
        }
    }
}
