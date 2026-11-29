// Screen-local settings geometry; preference and audio mutations remain in their owners.
using System;
using UnityEngine;
using UnityEngine.UI;
namespace MetroDrift
{
    public partial class MetroProductSession
    {
        RectTransform citySettingsViewport,citySettingsContent;
        ScrollRect citySettingsScroll;
        Button citySettingsHaptics;
        RectTransform citySettingsTitle,citySettingsMusicTitle,citySettingsSfxTitle,citySettingsFpsTitle;
        float citySettingsHeight=-1,citySettingsWidth=-1,citySettingsScale=-1;
        public bool CitySettingsUsesScroll=>citySettingsScroll&&citySettingsScroll.vertical;

        // Root passes the ONE newly authored haptics button. Its click handler is
        // bound by the existing Settings owner, never by this layout component.
        public void BuildCitySettingsLayout(MetroGame target,Button hapticsButton)
        {
            if(!target||!SettingsScreen||!hapticsButton||!MusicSlider||!SfxSlider||!Fps30Button||!Fps60Button)
                throw new InvalidOperationException("Settings controls must exist before city layout");
            game=target;citySettingsHaptics=hapticsButton;
            if(!citySettingsViewport)
            {
                citySettingsTitle=(RectTransform)SettingsScreen.transform.Find("Settings title");
                citySettingsMusicTitle=(RectTransform)SettingsScreen.transform.Find("Music title");
                citySettingsSfxTitle=(RectTransform)SettingsScreen.transform.Find("SFX title");
                citySettingsFpsTitle=(RectTransform)SettingsScreen.transform.Find("Frame rate label");
                if(!citySettingsTitle||!citySettingsMusicTitle||!citySettingsSfxTitle||!citySettingsFpsTitle)
                    throw new InvalidOperationException("Saved settings labels are missing");
                citySettingsViewport=Rect("Settings controls viewport",SettingsScreen.transform,.08f,.15f,.92f,.84f);
                var background=citySettingsViewport.gameObject.AddComponent<Image>();
                background.color=Color.clear;background.raycastTarget=true;
                citySettingsViewport.gameObject.AddComponent<RectMask2D>();
                citySettingsContent=Rect("Settings controls content",citySettingsViewport,0,1,1,1);
                citySettingsContent.pivot=new Vector2(.5f,1);
                citySettingsScroll=citySettingsViewport.gameObject.AddComponent<ScrollRect>();
                citySettingsScroll.viewport=citySettingsViewport;citySettingsScroll.content=citySettingsContent;
                citySettingsScroll.horizontal=false;citySettingsScroll.vertical=false;
                citySettingsScroll.inertia=false;citySettingsScroll.movementType=ScrollRect.MovementType.Clamped;
            }
            ToCitySettingsContent(citySettingsMusicTitle);ToCitySettingsContent(MusicValue.transform);
            ToCitySettingsContent(MusicSlider.transform);ToCitySettingsContent(citySettingsSfxTitle);
            ToCitySettingsContent(SfxValue.transform);ToCitySettingsContent(SfxSlider.transform);
            ToCitySettingsContent(citySettingsFpsTitle);ToCitySettingsContent(Fps30Button.transform);
            ToCitySettingsContent(Fps60Button.transform);ToCitySettingsContent(ReducedMotionButton.transform);
            ToCitySettingsContent(ReducedEffectsButton.transform);ToCitySettingsContent(citySettingsHaptics.transform);
            // Slider handle/track visuals may remain narrower. The ROOT raycast
            // image owns the complete49raster interaction row, not just its rail.
            foreach(var slider in new[]{MusicSlider,SfxSlider})
            {
                var hit=slider.GetComponent<Image>();
                if(!hit)throw new InvalidOperationException("Slider needs its existing root hit Image");
                hit.raycastTarget=true;
            }
            citySettingsHeight=citySettingsWidth=citySettingsScale=-1;
        }
        void ToCitySettingsContent(Transform control)
        {if(!control)throw new InvalidOperationException("Missing settings layout control");if(control.parent!=citySettingsContent)control.SetParent(citySettingsContent,false);}

        void ApplyCitySettingsLayout()
        {
            if(!SettingsScreen||!SettingsScreen.activeInHierarchy||!citySettingsScroll||!citySettingsHaptics)return;
            // Reuse the P5 camera/overlay-aware measurement and shared corner buffer.
            if(!CityMenuMeasure(SettingsScreen,out float width,out float height,out float scale))return;
            if(Mathf.Abs(height-citySettingsHeight)<.1f&&Mathf.Abs(width-citySettingsWidth)<.1f&&Mathf.Abs(scale-citySettingsScale)<.0001f)return;
            citySettingsHeight=height;citySettingsWidth=width;citySettingsScale=scale;
            int labelFont=Mathf.Max(12,Mathf.CeilToInt(12/scale));
            int buttonFont=Mathf.Max(12,Mathf.CeilToInt(14/scale));
            int titleFont=Mathf.Max(12,Mathf.CeilToInt(26/scale));
            float labelHeight=Mathf.Max(20,Mathf.Ceil(labelFont*scale*1.35f));
            float hitHeight=Mathf.Max(49,Mathf.Ceil(buttonFont*scale*2.4f+8));
            float titleHeight=Mathf.Max(42,Mathf.Ceil(titleFont*scale*1.3f));
            float viewportBottom=10+hitHeight+13,viewportTop=height-titleHeight-22;
            float viewportHeight=Mathf.Max(1,viewportTop-viewportBottom);
            float contentHeight=3*labelHeight+6*hitHeight+59;
            Move(citySettingsTitle,.08f,(height-titleHeight-10)/height,.92f,(height-10)/height);
            StyleCitySettingsText(citySettingsTitle.GetComponent<Text>(),titleFont,TextAnchor.MiddleLeft);
            Move(SettingsBackButton.transform,.08f,10/height,.92f,(10+hitHeight)/height);
            StyleCitySettingsText(SettingsBackButton.GetComponentInChildren<Text>(true),buttonFont);
            Move(citySettingsViewport,.08f,viewportBottom/height,.92f,viewportTop/height);
            citySettingsContent.anchorMin=new Vector2(0,1);citySettingsContent.anchorMax=new Vector2(1,1);
            citySettingsContent.pivot=new Vector2(.5f,1);
            citySettingsContent.sizeDelta=new Vector2(0,Mathf.Max(viewportHeight,contentHeight)/scale);
            float y=0;
            CitySettingsRow(citySettingsMusicTitle,0,.82f,y,labelHeight,scale);
            CitySettingsRow(MusicValue.transform,.82f,1,y,labelHeight,scale);
            y+=labelHeight+3;CitySettingsRow(MusicSlider.transform,0,1,y,hitHeight,scale);y+=hitHeight+10;
            CitySettingsRow(citySettingsSfxTitle,0,.82f,y,labelHeight,scale);
            CitySettingsRow(SfxValue.transform,.82f,1,y,labelHeight,scale);
            y+=labelHeight+3;CitySettingsRow(SfxSlider.transform,0,1,y,hitHeight,scale);y+=hitHeight+10;
            CitySettingsRow(citySettingsFpsTitle,0,1,y,labelHeight,scale);y+=labelHeight+3;
            CitySettingsRow(Fps30Button.transform,0,.47f,y,hitHeight,scale);
            CitySettingsRow(Fps60Button.transform,.53f,1,y,hitHeight,scale);y+=hitHeight+10;
            CitySettingsRow(ReducedMotionButton.transform,0,1,y,hitHeight,scale);y+=hitHeight+10;
            CitySettingsRow(ReducedEffectsButton.transform,0,1,y,hitHeight,scale);y+=hitHeight+10;
            CitySettingsRow(citySettingsHaptics.transform,0,1,y,hitHeight,scale);
            StyleCitySettingsText(citySettingsMusicTitle.GetComponent<Text>(),labelFont,TextAnchor.MiddleLeft);
            StyleCitySettingsText(citySettingsSfxTitle.GetComponent<Text>(),labelFont,TextAnchor.MiddleLeft);
            StyleCitySettingsText(citySettingsFpsTitle.GetComponent<Text>(),labelFont,TextAnchor.MiddleLeft);
            StyleCitySettingsText(MusicValue,labelFont);StyleCitySettingsText(SfxValue,labelFont);
            StyleCitySettingsText(Fps30Button.GetComponentInChildren<Text>(true),buttonFont);
            StyleCitySettingsText(Fps60Button.GetComponentInChildren<Text>(true),buttonFont);
            StyleCitySettingsText(ReducedMotionButton.GetComponentInChildren<Text>(true),buttonFont);
            StyleCitySettingsText(ReducedEffectsButton.GetComponentInChildren<Text>(true),buttonFont);
            StyleCitySettingsText(citySettingsHaptics.GetComponentInChildren<Text>(true),buttonFont);
            citySettingsScroll.vertical=contentHeight>viewportHeight+.1f;
            citySettingsScroll.scrollSensitivity=24/scale;
            citySettingsScroll.StopMovement();citySettingsContent.anchoredPosition=Vector2.zero;
            // A dimension change returns this scoped list to the top; subsequent
            // stable frames do not rewrite the user's current scroll position.
        }
        static void CitySettingsRow(Transform target,float left,float right,float top,float height,float scale)
        {
            var rect=(RectTransform)target;rect.anchorMin=new Vector2(left,1);rect.anchorMax=new Vector2(right,1);
            rect.pivot=new Vector2(.5f,1);rect.offsetMin=new Vector2(0,-(top+height)/scale);rect.offsetMax=new Vector2(0,-top/scale);
        }
        static void StyleCitySettingsText(Text text,int size,TextAnchor alignment=TextAnchor.MiddleCenter)
        {
            if(!text)return;text.fontSize=size;text.resizeTextForBestFit=false;text.alignment=alignment;
            text.horizontalOverflow=HorizontalWrapMode.Wrap;text.verticalOverflow=VerticalWrapMode.Truncate;
        }
    }
}
