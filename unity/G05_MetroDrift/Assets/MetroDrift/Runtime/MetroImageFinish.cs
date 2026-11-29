using UnityEngine;

namespace MetroDrift
{
    [ExecuteAlways, RequireComponent(typeof(Camera))]
    public class MetroImageFinish : MonoBehaviour
    {
        [Range(0,1)] public float bloom=.16f;
        [Range(.7f,1.4f)] public float exposure=1.04f;
        [Range(0,.4f)] public float vignette=.10f;
        [Range(0,.5f)] public float detail=.28f;
        public Shader finishShader;
        Material material;
        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            if(!finishShader){Graphics.Blit(source,destination);return;}
            if(!material)material=new Material(finishShader){hideFlags=HideFlags.HideAndDontSave};
            bool srgb=GL.sRGBWrite;
            RenderTexture a=null,b=null;
            try
            {
                a=RenderTexture.GetTemporary(Mathf.Max(1,source.width/2),Mathf.Max(1,source.height/2),0,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
                b=RenderTexture.GetTemporary(a.width,a.height,0,RenderTextureFormat.DefaultHDR,RenderTextureReadWrite.Linear);
                GL.sRGBWrite=false;
                Graphics.Blit(source,a,material,0);Graphics.Blit(a,b,material,1);Graphics.Blit(b,a,material,2);
                material.SetTexture("_BloomTex",a);material.SetFloat("_Bloom",bloom);material.SetFloat("_Exposure",exposure);material.SetFloat("_Vignette",vignette);
                material.SetFloat("_Detail",Mathf.Clamp(detail,0,.5f));
                GL.sRGBWrite=QualitySettings.activeColorSpace==ColorSpace.Linear&&(destination==null||destination.sRGB);Graphics.Blit(source,destination,material,3);
            }
            finally
            {
                GL.sRGBWrite=srgb;
                if(a)RenderTexture.ReleaseTemporary(a);
                if(b)RenderTexture.ReleaseTemporary(b);
            }
        }
        void OnDisable(){if(material){if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}}
    }
}
