using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    // Original vector glyphs; no external messaging, photo or social service logos.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ModernPhoneIcons : MaskableGraphic
    {
        public string App="Messages";
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            var m=new ProIconMesh(vh,rectTransform.rect,color);
            switch(App)
            {
                case "Messages":case "Chat":
                    m.Ring(.50f,.55f,.32f,.065f);m.Path(.065f,.25f,.32f,.19f,.13f,.41f,.24f);
                    m.Disc(.36f,.55f,.035f);m.Disc(.50f,.55f,.035f);m.Disc(.64f,.55f,.035f);break;
                case "Social":
                    m.Ring(.39f,.67f,.12f,.055f);m.Ring(.72f,.64f,.095f,.05f);
                    m.Path(.06f,.13f,.22f,.18f,.39f,.31f,.47f,.47f,.47f,.60f,.39f,.65f,.22f);
                    m.Path(.055f,.63f,.45f,.79f,.43f,.87f,.32f,.90f,.22f);break;
                case "Gallery":
                    m.Outline(.12f,.17f,.76f,.67f,.055f);m.Disc(.69f,.66f,.075f);
                    m.Path(.055f,.17f,.24f,.40f,.53f,.56f,.35f,.66f,.46f,.84f,.23f);break;
                case "Game":
                    m.Ring(.50f,.50f,.34f,.055f);m.Polygon(.50f,.50f,.12f,5);
                    for(int i=0;i<5;i++){float a=i*Mathf.PI*2/5+.3f;m.Line(.5f+Mathf.Cos(a)*.13f,.5f+Mathf.Sin(a)*.13f,.5f+Mathf.Cos(a)*.31f,.5f+Mathf.Sin(a)*.31f,.045f);}break;
            }
        }
    }
}
