using UnityEngine;
using UnityEngine.UI;

namespace G03.Modern
{
    public sealed partial class ModernApplication
    {
        public ModernMatchRole PendingMatchRole {get;private set;}
        public bool PreparationRoleSelectionAvailable=>PreparationContext!=null&&(preparationKind==0||preparationKind==1);
        public ScrollRect PreparationScroll {get;private set;}
        private ModernMatchRole preparationLockedRole;
        private float preparationScrollPosition=1;

        private void ResetPreparationRole()
        {
            preparationScrollPosition=1;PreparationScroll=null;preparationLockedRole=ModernMatchRole.None;
            PendingMatchRole=preparationKind==0||preparationKind==1?(Match.SelectedRole==ModernMatchRole.None?ModernMatchRole.Finisher:Match.SelectedRole):ModernMatchRole.None;
        }
        private void ClearPreparationRole()
        {PendingMatchRole=preparationLockedRole=ModernMatchRole.None;PreparationScroll=null;preparationScrollPosition=1;}
        public bool SelectPreparationRole(ModernMatchRole role)
        {
            if(!HomeReady||transitionActive||!PreparationRoleSelectionAvailable||!ReferenceEquals(preparationOwner,Match)||role==ModernMatchRole.None||!ModernMatchRoles.Valid(role))return false;
            if(PreparationScroll)preparationScrollPosition=PreparationScroll.verticalNormalizedPosition;
            PendingMatchRole=role;PreparationContext=PreparationContext.WithRole(role);RenderMatchPreparation();return true;
        }
        private void LockPreparationRole()
        {
            preparationLockedRole=PreparationRoleSelectionAvailable?PendingMatchRole:ModernMatchRole.None;
            PreparationContext=PreparationContext.WithRole(preparationLockedRole);
        }
        private void RenderPreparationDetails()
        {
            var p=Match.Profile;var c=PreparationContext;
            var reading=Rect("Match preparation details",modal,.08f,.267f,.84f,.445f);
            PreparationScroll=reading.gameObject.AddComponent<ScrollRect>();PreparationScroll.horizontal=false;PreparationScroll.vertical=true;
            PreparationScroll.movementType=ScrollRect.MovementType.Clamped;PreparationScroll.scrollSensitivity=28;
            var viewport=Panel(reading,"Preparation viewport",0,0,1,1,Surface).rectTransform;viewport.gameObject.AddComponent<RectMask2D>();
            var content=new GameObject("Preparation content",typeof(RectTransform),typeof(VerticalLayoutGroup),typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            content.SetParent(viewport,false);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=new Vector2(-8,0);
            var group=content.GetComponent<VerticalLayoutGroup>();group.spacing=12;group.childControlWidth=true;group.childControlHeight=true;group.childForceExpandWidth=true;group.childForceExpandHeight=false;
            content.GetComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
            PreparationScroll.content=content;PreparationScroll.viewport=viewport;

            var fixture=PreparationRow(content,"Prepared fixture",150);
            var fixtureFill=Panel(fixture,"Fixture surface",0,0,1,1,Raised);fixtureFill.raycastTarget=false;
            fixtureFill.sprite=ModernProUI.Rounded;fixtureFill.type=UnityEngine.UI.Image.Type.Sliced;
            Crest(fixture,.045f,.20f,.14f,.44f,Gold,"M");
            Label(fixture,c.Club,.23f,.10f,.72f,.27f,23,Ink,TextAnchor.MiddleLeft);
            Label(fixture,c.Opponent,.23f,.43f,.72f,.24f,18,Ink,TextAnchor.MiddleLeft);
            var weather=Rect("Prepared weather",fixture,.045f,.73f,.07f,.20f).gameObject.AddComponent<WeatherIcon>();weather.Kind=c.Weather;weather.raycastTarget=false;
            Label(fixture,MatchWeather.Name(c.Weather)+" · "+MatchWeather.Temperature(c.Weather),.15f,.72f,.80f,.22f,14,Muted,TextAnchor.MiddleLeft);
            Label(content,c.Objective,0,0,1,1,17,Ink,TextAnchor.MiddleLeft);
            if(PreparationRoleSelectionAvailable)
            {
                Label(content,"ROLÜNÜ SEÇ · KAYDIR",0,0,1,1,13,Gold,TextAnchor.MiddleLeft);
                foreach(var value in new[]{ModernMatchRole.Runner,ModernMatchRole.WallPasser,ModernMatchRole.Finisher})
                {
                    var role=value;bool selected=role==PendingMatchRole;var generation=modal;
                    var row=PreparationRow(content,"Role choice "+role,104);
                    var button=Button(row,ModernMatchRoles.Name(role),0,0,1,1,()=>{if(generation==modal)SelectPreparationRole(role);},false,18);
                    button.gameObject.name="Role · "+ModernMatchRoles.Name(role);
                    button.GetComponent<UnityEngine.UI.Image>().color=selected?Border:Raised;
                    PlaceButtonLabel(button,.10f,.04f,.85f,.34f,TextAnchor.MiddleLeft);
                    Label(button.transform,selected?"✓":"",.025f,.04f,.055f,.34f,15,Gold);
                    Label(button.transform,ModernMatchRoles.Description(role),.10f,.40f,.85f,.56f,14,selected?Ink:Muted,TextAnchor.MiddleLeft);
                }
                Label(content,"Rol hücum koşularını ve ligdeki servisleri değiştirir. Duran toplar ve savunma kendi düzenini korur.",0,0,1,1,14,Muted,TextAnchor.MiddleLeft);
            }
            else Label(content,"Bu çalışma sabit pozisyon kullanır. Rol seçimi lig ve kupa maçlarında yapılır.",0,0,1,1,16,Muted,TextAnchor.MiddleLeft);
            Label(content,MatchWeather.Effect(c.Weather),0,0,1,1,15,Muted,TextAnchor.MiddleLeft);
            if(preparationKind==0&&p.expansionEnabled)
            {
                Label(content,"TAKIMIN MAÇ PLANI · ROLDEN AYRI",0,0,1,1,13,Gold,TextAnchor.MiddleLeft);
                var plansRow=PreparationRow(content,"Team match plan",68);string[] plans={"DENGELİ","RİSK AL","OYUNU TUT"};
                for(int i=0;i<3;i++)
                {
                    int plan=i;bool selected=p.matchPlan==i;var generation=modal;
                    var button=Button(plansRow,(selected?"✓ ":"")+plans[i],i*.344f,0,.312f,1,()=>
                    {
                        if(generation!=modal||transitionActive||!ReferenceEquals(preparationOwner,Match)||!HomeReady)return;
                        if(PreparationScroll)preparationScrollPosition=PreparationScroll.verticalNormalizedPosition;
                        if(ModernExpansionCareer.ChoosePlan(p,plan))Save();RenderMatchPreparation();
                    },false,15);
                    button.gameObject.name=plans[i];button.GetComponent<UnityEngine.UI.Image>().color=selected?Border:Raised;button.interactable=p.planChosenMatch!=p.matches;
                }
                Label(content,p.planChosenMatch==p.matches?"PLAN KAYDEDİLDİ · Bu haftanın seçimi tamamlandı.":"Risk: zincir / çalım. Oyunu tut: paslı çıkış / frikik.",0,0,1,1,14,Muted,TextAnchor.MiddleLeft);
            }
            else if(preparationKind!=0)Label(content,"Lig haftan, lig gollerin ve maç kazancın değişmez.",0,0,1,1,14,Muted,TextAnchor.MiddleLeft);
            Canvas.ForceUpdateCanvases();PreparationScroll.verticalNormalizedPosition=preparationScrollPosition;
        }
        private static RectTransform PreparationRow(Transform parent,string name,float height)
        {
            var row=Rect(name,parent,0,0,1,1);var layout=row.gameObject.AddComponent<LayoutElement>();layout.minHeight=layout.preferredHeight=height;layout.flexibleHeight=0;return row;
        }
        private void RenderFieldMatchRole()
        {
            if(Match==null||Match.ActiveRole==ModernMatchRole.None)return;
            var pill=Panel(page,"Frozen match role",.045f,.150f,.60f,.031f,new Color(Bg.r,Bg.g,Bg.b,.94f));pill.raycastTarget=false;
            Label(pill.transform,ModernMatchRoles.Name(Match.ActiveRole),.025f,0,.95f,1,13,Gold,TextAnchor.MiddleLeft);
        }
    }
}
