using System;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        public int PositionAnalysisIndex {get;private set;}=-1;
        public ModernPositionAnalysis DisplayedPositionAnalysis {get;private set;}
        private ModernPositionAnalysis[] AvailablePositionAnalyses()
        {
            if(Match==null)return new ModernPositionAnalysis[0];
            if(Match.Phase!=ModernPhase.Home)return Match.PositionAnalyses;
            var saved=LastPresentationResult;
            return saved!=null&&ModernPositionAnalysis.ValidArray(saved.positionAnalyses)?ModernPositionAnalysis.Copies(saved.positionAnalyses)??new ModernPositionAnalysis[0]:new ModernPositionAnalysis[0];
        }
        public void PositionAnalysisSummary(Transform parent,float y,float height)
        {
            var samples=AvailablePositionAnalyses();
            var button=Button(parent,"POZİSYON ANALİZİ  →",.04f,y,.92f,height,()=>OpenPositionAnalysis(),false,17);
            button.interactable=samples.Length>0;
            if(samples.Length==0)button.GetComponentInChildren<Text>().text="ANALİZ · KAYITLI VURUŞ YOK";
            else
            {
                PlaceButtonLabel(button,.04f,0,.92f,.50f,TextAnchor.MiddleLeft);
                Label(button.transform,samples[samples.Length-1].ShortObservation,.04f,.52f,.92f,.46f,12,Muted,TextAnchor.MiddleLeft);
            }
        }
        public void OpenPositionAnalysis(int index=-1)
        {
            if(Match==null||transitionActive||resultCommitPending||ReplayActive||Match.Phase!=ModernPhase.Home&&Match.Phase!=ModernPhase.Summary&&Match.Phase!=ModernPhase.Result)return;
            var samples=AvailablePositionAnalyses();if(samples.Length==0)return;
            PositionAnalysisIndex=Mathf.Clamp(index<0?samples.Length-1:index,0,samples.Length-1);
            var a=samples[PositionAnalysisIndex];DisplayedPositionAnalysis=a.Copy();
            ExpansionModal("POZİSYON ANALİZİ",(PositionAnalysisIndex+1)+" / "+samples.Length+"  ·  "+a.scenarioName+"  ·  "+a.ActionLabel);
            var map=Rect("Decision time pitch",modal,.08f,.267f,.84f,.20f);
            var diagram=map.gameObject.AddComponent<ModernAnalysisDiagram>();diagram.Sample=a.Copy();diagram.raycastTarget=false;
            AnalysisMarker(map,"D",a.ballX,a.ballZ,Gold);
            if(a.passAvailable)AnalysisMarker(map,"E",a.mateX,a.mateZ,Ink);
            if(a.defender1Active)AnalysisMarker(map,"1",a.defender1X,a.defender1Z,Muted);
            if(a.defender2Active)AnalysisMarker(map,"2",a.defender2X,a.defender2Z,Muted);
            AnalysisMarker(map,"K",a.keeperX,a.keeperZ,Ink);
            Label(modal,"D: top / Deniz · E: Efe · 1–2: rakip · K: kaleci",.08f,.470f,.84f,.030f,12,Muted,TextAnchor.MiddleLeft);
            Label(modal,"Vuruş anı · Yeşil: seçimin · Açık çizgi: pas seçeneği\nDüz koridorlar; falso ve uçuş tahmini değildir.",.08f,.505f,.84f,.050f,12,Muted,TextAnchor.MiddleLeft);
            AnalysisReading(a);
            var before=Button(modal,"← ÖNCEKİ",.08f,.780f,.40f,.075f,()=>OpenPositionAnalysis(PositionAnalysisIndex-1),false,15);before.interactable=PositionAnalysisIndex>0;
            var next=Button(modal,"SONRAKİ →",.52f,.780f,.40f,.075f,()=>OpenPositionAnalysis(PositionAnalysisIndex+1),false,15);next.interactable=PositionAnalysisIndex<samples.Length-1;
            Button(modal,"GERİ DÖN",.08f,.865f,.84f,.075f,CloseModal,true,18);
        }
        private void AnalysisReading(ModernPositionAnalysis sample)
        {
            var reading=Rect("Analysis reading",modal,.08f,.565f,.84f,.205f);
            var scroll=reading.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;
            var viewport=Panel(reading,"Analysis notes viewport",0,0,1,1,Surface).rectTransform;
            viewport.gameObject.AddComponent<RectMask2D>();scroll.viewport=viewport;
            var content=new GameObject("Analysis notes content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport,false);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(-8,0);
            var group=content.GetComponent<VerticalLayoutGroup>();group.spacing=8;group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandWidth=true;group.childForceExpandHeight=false;
            content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            scroll.content=content;scroll.scrollSensitivity=24;
            Label(content,"ANALİZ NOTLARI · KAYDIR",0,0,1,1,10,Muted,TextAnchor.MiddleLeft);
            Label(content,sample.PassObservation,0,0,1,1,17,Ink,TextAnchor.MiddleLeft);
            Label(content,sample.Recommendation,0,0,1,1,17,Ink,TextAnchor.MiddleLeft);
            Label(content,sample.resolved?sample.outcome:"Vuruşun sonucu henüz oluşmadı.",0,0,1,1,13,Gold,TextAnchor.MiddleLeft);
        }
        private static void AnalysisMarker(Transform map,string text,double x,double z,Color tint)
        {
            Vector2 p=ModernAnalysisDiagram.Project(x,z);
            Label(map,text,p.x-.035f,1-p.y-.08f,.07f,.16f,12,tint);
        }
    }

    // Deliberately a top-down tactical diagram, never an invented replay trajectory.
    public sealed class ModernAnalysisDiagram : MaskableGraphic
    {
        public ModernPositionAnalysis Sample;
        public static Vector2 Project(double x,double z)=>new Vector2(Mathf.Clamp(.5f+(float)x*.39f,.055f,.945f),Mathf.Clamp(.08f+(float)z*.82f,.055f,.945f));
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();if(!ModernPositionAnalysis.Valid(Sample))return;
            var r=rectTransform.rect;
            Vector2 ll=new Vector2(r.xMin,r.yMin),size=r.size;
            DrawLine(mesh,ll+size*.05f,ll+new Vector2(size.x*.95f,size.y*.05f),1,ModernApplication.Border);
            DrawLine(mesh,ll+new Vector2(size.x*.05f,size.y*.95f),ll+size*.95f,1,ModernApplication.Border);
            DrawLine(mesh,ll+size*.05f,ll+new Vector2(size.x*.05f,size.y*.95f),1,ModernApplication.Border);
            DrawLine(mesh,ll+new Vector2(size.x*.95f,size.y*.05f),ll+size*.95f,1,ModernApplication.Border);
            Vector2 ball=Point(r,Sample.ballX,Sample.ballZ),target=Point(r,Sample.targetX,Sample.targetZ);
            if(Sample.passAvailable)DrawLine(mesh,ball,Point(r,Sample.mateX,Sample.mateZ),2,ModernApplication.Muted);
            DrawLine(mesh,Point(r,-ModernMatch.GoalHalfWidth,1),Point(r,ModernMatch.GoalHalfWidth,1),3,ModernApplication.Ink);
            DrawLine(mesh,ball,target,3,ModernApplication.Gold);
            Vector2 direction=(target-ball).normalized,side=new Vector2(-direction.y,direction.x);
            DrawLine(mesh,target,target-direction*9+side*5,2,ModernApplication.Gold);DrawLine(mesh,target,target-direction*9-side*5,2,ModernApplication.Gold);
            Ring(mesh,ball,10,ModernApplication.Gold);
            if(Sample.passAvailable)Ring(mesh,Point(r,Sample.mateX,Sample.mateZ),10,ModernApplication.Ink);
            if(Sample.defender1Active)Ring(mesh,Point(r,Sample.defender1X,Sample.defender1Z),10,ModernApplication.Muted);
            if(Sample.defender2Active)Ring(mesh,Point(r,Sample.defender2X,Sample.defender2Z),10,ModernApplication.Muted);
            Ring(mesh,Point(r,Sample.keeperX,Sample.keeperZ),10,ModernApplication.Ink);
        }
        private static Vector2 Point(Rect r,double x,double z){var p=Project(x,z);return r.min+Vector2.Scale(r.size,p);}
        private static void Ring(VertexHelper mesh,Vector2 p,float radius,Color tint)
        {for(int i=0;i<20;i++){float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;DrawLine(mesh,p+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*radius,p+new Vector2(Mathf.Cos(b),Mathf.Sin(b))*radius,1.5f,tint);}}
        private static void DrawLine(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color tint)
        {
            Vector2 d=b-a;if(d.sqrMagnitude<.0001f)return;Vector2 n=new Vector2(-d.y,d.x).normalized*width*.5f;int start=mesh.currentVertCount;
            mesh.AddVert(a-n,tint,Vector2.zero);mesh.AddVert(a+n,tint,Vector2.zero);mesh.AddVert(b+n,tint,Vector2.zero);mesh.AddVert(b-n,tint,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
}
