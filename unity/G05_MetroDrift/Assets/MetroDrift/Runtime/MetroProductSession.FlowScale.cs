using UnityEngine;
namespace MetroDrift
{
    // These new menus use dp on Android and raster pixels on desktop. No player
    // preference is read or written, and Java resources are queried only on demand.
    static class MetroFlowTouchScale
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static float cached,retryAfter;
        static int cachedDpi=-1;
        static bool Valid(float value)=>float.IsFinite(value)&&value>=.5f&&value<=16;
#endif
        public static float Density
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                int dpi=Mathf.RoundToInt(Screen.dpi);
                if(cached>0&&dpi==cachedDpi&&Time.realtimeSinceStartup<retryAfter)return cached;
                cachedDpi=dpi;
                try
                {
                    // Unity owns this activity wrapper; do not dispose it.
                    var activity=UnityEngine.Android.AndroidApplication.currentActivity;
                    if(activity!=null)
                    using(var resources=activity.Call<AndroidJavaObject>("getResources"))
                    using(var metrics=resources?.Call<AndroidJavaObject>("getDisplayMetrics"))
                    {
                        float value=metrics==null?0:metrics.Get<float>("density");
                        if(Valid(value)){cached=value;retryAfter=float.PositiveInfinity;return cached;}
                    }
                }
                catch(AndroidJavaException){ }
                // Unity Android reports logical densityDpi here. Unknown metrics
                // use a conservative narrow-screen fallback and are retried later.
                float fallback=Screen.dpi/160f;
                cached=Valid(fallback)?fallback:Mathf.Clamp(Mathf.Min(Screen.width,Screen.height)/320f,.75f,6);
                retryAfter=Time.realtimeSinceStartup+2;
                return cached;
#else
                return 1;
#endif
            }
        }
    }
    public partial class MetroProductSession
    {
#if UNITY_EDITOR
        float flowQaTouchDensity;
        public bool UseFlowTouchDensityForTests(float value)
        {
            if(!game||!game.QaMode||!UsesTestStore||!float.IsFinite(value)||value<.5f||value>16)return false;
            flowQaTouchDensity=value;return true;
        }
        public void ClearFlowTouchDensityForTests(){if(game&&game.QaMode)flowQaTouchDensity=0;}
#endif
        public float MenuTouchDensity
        {
            get
            {
#if UNITY_EDITOR
                if(flowQaTouchDensity>0)return flowQaTouchDensity;
#endif
                return MetroFlowTouchScale.Density;
            }
        }
        bool FlowMenuMeasure(GameObject view,out float width,out float height,out float scale)
        {
            if(!CityMenuMeasure(view,out width,out height,out scale))return false;
            float density=MenuTouchDensity;width/=density;height/=density;scale/=density;return true;
        }
    }
}
