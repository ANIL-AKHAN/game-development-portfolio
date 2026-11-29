using UnityEngine;

namespace G03.Modern
{
    // Built-in render pipeline treatment; no URP package or global project changes.
    [RequireComponent(typeof(Camera))]
    public sealed class ModernStadiumGrade : MonoBehaviour
    {
        private Material material;
        private WeatherKind weather;
        public void Configure(WeatherKind value){weather=value;}
        private void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(!material)
            {
                var shader=Shader.Find("Hidden/G03/StadiumGrade");
                if(!shader){Graphics.Blit(source,destination);return;}
                material=new Material(shader){name="G03 stadium film treatment",hideFlags=HideFlags.HideAndDontSave};
            }
            bool night=MatchWeather.Night(weather);
            material.SetFloat("_Exposure",night?.90f:weather==WeatherKind.Sunset?.95f:1.0f);
            material.SetFloat("_Contrast",night?1.06f:1.04f);
            material.SetColor("_ShadowTint",night?new Color(.86f,.98f,1.08f):weather==WeatherKind.Sunset?new Color(1.07f,.99f,.91f):new Color(.99f,1.01f,1.0f));
            Graphics.Blit(source,destination,material);
        }
        private void OnDestroy()
        {if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}}
    }
}
