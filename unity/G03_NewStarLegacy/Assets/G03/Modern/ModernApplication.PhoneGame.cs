using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        private ModernPhoneReflex phoneReflex=new ModernPhoneReflex();
        private int phoneReflexBest;
        private UnityEngine.UI.Text phoneReflexTimer,phoneReflexScore,phoneReflexHint,phoneReflexBestLabel;
        private UnityEngine.UI.Button phoneReflexTarget,phoneReflexAction;
        public ModernPhoneReflex PhoneReflex {get{return phoneReflex;}}
        public int PhoneReflexBest {get{return phoneReflexBest;}}

        private void PhoneGame()
        {
            PhoneHeader("REFLEKS 30",()=>OpenPhoneApp("Home"));
            var bar=Card(page,"Reflex scoreboard",.055f,.145f,.89f,.085f);
            Label(bar,"SÜRE",.045f,.10f,.22f,.25f,10,Muted,TextAnchor.MiddleLeft);
            phoneReflexTimer=Label(bar,"",.045f,.39f,.30f,.50f,27,Ink,TextAnchor.MiddleLeft);
            Label(bar,"SKOR",.56f,.10f,.39f,.25f,10,Muted,TextAnchor.MiddleRight);
            phoneReflexScore=Label(bar,"",.56f,.39f,.39f,.50f,27,Gold,TextAnchor.MiddleRight);

            var field=Card(page,"Reflex playing field",.055f,.251f,.89f,.399f);
            Artwork(field,"Reflex turf",.008f,.008f,.984f,.984f,"grass").color=new Color(.58f,.68f,.51f,1);
            var lines=Rect("Reflex pitch markings",field,.035f,.035f,.93f,.93f).gameObject.AddComponent<ModernReflexPitchGraphic>();
            lines.color=new Color(.82f,.90f,.79f,.55f);lines.raycastTarget=false;
            phoneReflexTarget=Button(field,"Reflex target",.40f,.40f,.20f,.20f,()=>{},true,10);
            phoneReflexTarget.GetComponentInChildren<UnityEngine.UI.Text>().text="";
            Icon(phoneReflexTarget.transform,ClubIcon.Football,.17f,.17f,.66f,.66f,Bg);
            phoneReflexHint=Label(page,"",.065f,.674f,.87f,.058f,19,Ink);
            phoneReflexBestLabel=Label(page,"",.065f,.738f,.87f,.027f,12,Muted);
            phoneReflexAction=Button(page,"",.065f,.791f,.87f,.086f,PhoneReflexPrimary,true,22);
            Label(page,"Kariyer ödülü yok · Kısa bir mola",.065f,.879f,.87f,.015f,9,Muted);
            RefreshPhoneGame();
        }
        private void PhoneReflexPrimary()
        {
            if(PhoneApp!="Game"||Tab!="Telefon")return;
            if(phoneReflex.State==ModernPhoneReflexState.Playing)phoneReflex.Pause();
            else if(phoneReflex.State==ModernPhoneReflexState.Paused)phoneReflex.Resume();
            else phoneReflex.Start();
            RefreshPhoneGame();
        }
        private void TickPhoneGame(float dt)
        {
            phoneReflex.Advance(dt);
            if(phoneReflex.State==ModernPhoneReflexState.Finished)phoneReflexBest=Mathf.Max(phoneReflexBest,phoneReflex.Score);
            RefreshPhoneGame();
        }
        private void PausePhoneGame()
        {phoneReflex.Pause();RefreshPhoneGame();}
        private void HitPhoneReflexTarget(int expected)
        {
            if(PhoneApp!="Game"||Tab!="Telefon"||!phoneReflex.TryHit(phoneReflex.TargetX,phoneReflex.TargetY,expected))return;
            Play(touchSound);RefreshPhoneGame();
        }
        private void RefreshPhoneGame()
        {
            if(!phoneReflexTimer||!phoneReflexScore||!phoneReflexHint||!phoneReflexTarget||!phoneReflexAction)return;
            phoneReflexTimer.text="00:"+Mathf.CeilToInt((float)phoneReflex.Remaining).ToString("00");
            phoneReflexScore.text=phoneReflex.Score.ToString();
            phoneReflexBestLabel.text="OTURUM REKORU  "+phoneReflexBest;
            bool playing=phoneReflex.State==ModernPhoneReflexState.Playing;
            phoneReflexTarget.gameObject.SetActive(playing);
            var targetRect=(RectTransform)phoneReflexTarget.transform;
            // Model coordinates are top-down just like the app layout helpers.
            float x=(float)phoneReflex.TargetX,y=(float)phoneReflex.TargetY;
            targetRect.anchorMin=new Vector2(x-.10f,1-y-.10f);targetRect.anchorMax=new Vector2(x+.10f,1-y+.10f);targetRect.offsetMin=targetRect.offsetMax=Vector2.zero;
            phoneReflexTarget.onClick.RemoveAllListeners();int version=phoneReflex.TargetVersion;
            phoneReflexTarget.onClick.AddListener(()=>HitPhoneReflexTarget(version));
            string action;
            if(playing){phoneReflexHint.text="Topun üstüne dokun. Her isabet +10.";action="DURAKLAT";}
            else if(phoneReflex.State==ModernPhoneReflexState.Paused){phoneReflexHint.text="Mola verdin. Süren korunuyor.";action="DEVAM ET";}
            else if(phoneReflex.State==ModernPhoneReflexState.Finished){phoneReflexHint.text="Süre bitti! Skorun: "+phoneReflex.Score;action="TEKRAR OYNA";}
            else{phoneReflexHint.text="30 saniyede kaç topa dokunabilirsin?";action="BAŞLA";}
            phoneReflexAction.GetComponentInChildren<UnityEngine.UI.Text>().text=action;
        }
    }

    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class ModernReflexPitchGraphic : UnityEngine.UI.MaskableGraphic
    {
        protected override void OnPopulateMesh(UnityEngine.UI.VertexHelper vh)
        {
            vh.Clear();var r=rectTransform.rect;
            Line(vh,r,new Vector2(0,0),new Vector2(1,0));Line(vh,r,new Vector2(1,0),new Vector2(1,1));
            Line(vh,r,new Vector2(1,1),new Vector2(0,1));Line(vh,r,new Vector2(0,1),new Vector2(0,0));Line(vh,r,new Vector2(0,.5f),new Vector2(1,.5f));
            for(int i=0;i<40;i++){float a=i*Mathf.PI*2/40,b=(i+1)*Mathf.PI*2/40;Line(vh,r,new Vector2(.5f+Mathf.Cos(a)*.19f,.5f+Mathf.Sin(a)*.19f),new Vector2(.5f+Mathf.Cos(b)*.19f,.5f+Mathf.Sin(b)*.19f));}
            Box(vh,r,.23f,0,.54f,.16f);Box(vh,r,.23f,.84f,.54f,.16f);
        }
        private void Box(UnityEngine.UI.VertexHelper vh,Rect r,float x,float y,float w,float h)
        {Line(vh,r,new Vector2(x,y),new Vector2(x+w,y));Line(vh,r,new Vector2(x+w,y),new Vector2(x+w,y+h));Line(vh,r,new Vector2(x+w,y+h),new Vector2(x,y+h));Line(vh,r,new Vector2(x,y+h),new Vector2(x,y));}
        private void Line(UnityEngine.UI.VertexHelper vh,Rect r,Vector2 a,Vector2 b)
        {
            a=new Vector2(r.xMin+a.x*r.width,r.yMin+a.y*r.height);b=new Vector2(r.xMin+b.x*r.width,r.yMin+b.y*r.height);
            Vector2 perpendicular=new Vector2(-(b-a).y,(b-a).x).normalized*.9f;int start=vh.currentVertCount;
            vh.AddVert(a-perpendicular,color,Vector2.zero);vh.AddVert(a+perpendicular,color,Vector2.zero);vh.AddVert(b+perpendicular,color,Vector2.zero);vh.AddVert(b-perpendicular,color,Vector2.zero);
            vh.AddTriangle(start,start+1,start+2);vh.AddTriangle(start,start+2,start+3);
        }
    }
}
