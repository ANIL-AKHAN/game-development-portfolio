using UnityEngine;

namespace G03.Modern
{
    public enum ModernGraphicsQuality { Economy, Balanced, High }

    /// <summary>Local render budget. Screen pixels, not reference-resolution UI units.</summary>
    public static class ModernRenderQuality
    {
        public static ModernGraphicsQuality Current {get;set;} = Application.isMobilePlatform ? ModernGraphicsQuality.Balanced : ModernGraphicsQuality.High;
        public static int RequestedSamples => Current==ModernGraphicsQuality.High?4:2;
        public static string Label => Current==ModernGraphicsQuality.Economy?"EKONOMİK":Current==ModernGraphicsQuality.Balanced?"DENGELİ":"YÜKSEK";
        public static Vector2 PhysicalSize(RectTransform rect,Canvas canvas,Vector3[] corners)
        {
            rect.GetWorldCorners(corners);
            Camera camera=canvas&&canvas.renderMode!=RenderMode.ScreenSpaceOverlay?canvas.worldCamera:null;
            Vector2 bottomLeft=RectTransformUtility.WorldToScreenPoint(camera,corners[0]);
            Vector2 topLeft=RectTransformUtility.WorldToScreenPoint(camera,corners[1]);
            Vector2 bottomRight=RectTransformUtility.WorldToScreenPoint(camera,corners[3]);
            return new Vector2(Vector2.Distance(bottomLeft,bottomRight),Vector2.Distance(bottomLeft,topLeft));
        }
        public static Vector2Int Fit(Vector2 physicalSize,ModernGraphicsQuality quality,bool portrait=false)
        {
            if(float.IsNaN(physicalSize.x)||float.IsInfinity(physicalSize.x)||float.IsNaN(physicalSize.y)||float.IsInfinity(physicalSize.y)||physicalSize.x<1||physicalSize.y<1)return new Vector2Int(128,128);
            float scale=quality==ModernGraphicsQuality.High?1.5f:quality==ModernGraphicsQuality.Balanced?1.15f:1f;
            float maxWidth=quality==ModernGraphicsQuality.High?1440:quality==ModernGraphicsQuality.Balanced?1080:720;
            float maxHeight=quality==ModernGraphicsQuality.High?2160:quality==ModernGraphicsQuality.Balanced?1920:1280;
            float budget=quality==ModernGraphicsQuality.High?2500000:quality==ModernGraphicsQuality.Balanced?1800000:900000;
            if(portrait){maxWidth=Mathf.Min(maxWidth,1280);maxHeight=Mathf.Min(maxHeight,1600);budget=Mathf.Min(budget,1600000);}
            float w=physicalSize.x*scale,h=physicalSize.y*scale;
            float fit=Mathf.Min(1,Mathf.Min(maxWidth/w,maxHeight/h));
            fit=Mathf.Min(fit,Mathf.Sqrt(budget/(w*h)));w*=fit;h*=fit;
            // Stable integer dimensions avoid reallocations for subpixel layout noise.
            return new Vector2Int(Mathf.Max(32,Mathf.FloorToInt(w/8)*8),Mathf.Max(32,Mathf.FloorToInt(h/8)*8));
        }
        public static Vector2Int PortraitTarget(Vector2 physical,bool bust,ModernGraphicsQuality quality)
        {
            float aspect=bust?1f:.75f;
            float width=Mathf.Max(physical.x,physical.y*aspect);
            return Fit(new Vector2(width,width/aspect),quality,true);
        }
        public static int SupportedSamples(int width,int height,RenderTextureFormat format)
        {
            var descriptor=new RenderTextureDescriptor(width,height,format,24){msaaSamples=RequestedSamples};
            return Mathf.Max(1,SystemInfo.GetRenderTextureSupportedMSAASampleCount(descriptor));
        }
    }
}
