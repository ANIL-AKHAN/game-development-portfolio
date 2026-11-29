using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        RectTransform originalWorld,sceneWorld;
        Texture2D scenePainting,scenePlate,sceneMotionPlate;
        readonly List<SceneProp> sceneProps=new List<SceneProp>();
        readonly List<RectTransform> sceneTargets=new List<RectTransform>();
        readonly List<Sprite> sceneSprites=new List<Sprite>();
        static readonly string[] MainRoomCycle = { "Study", "Notary", "Theatre", "Cinema" };
        static readonly string[] AlternateRoomCycle = { "Cinema", "Theatre", "Study", "Notary" };
        public string CurrentRoomId{get;private set;}="study";
        public RectTransform ActiveRoomRoot=>linkedActiveWorld?linkedActiveWorld:sceneWorld?sceneWorld:originalWorld;
        public IReadOnlyList<SceneProp> SceneProps=>sceneProps;

        public static string RoomKeyForCase(CaseDefinition definition)
        {
            var expanded = ExpandedRoomCatalog.Find(definition.id);
            if (expanded != null) return expanded.id;
            var cycle = definition.id.EndsWith("-B", StringComparison.Ordinal) ? AlternateRoomCycle : MainRoomCycle;
            return cycle[(definition.level - 1) % cycle.Length];
        }

        public RectTransform GetEvidenceTarget(int index) =>
            index >= 0 && index < sceneTargets.Count ? sceneTargets[index] : null;

        public Sprite GetEvidenceArt(int index) =>
            index >= 0 && index < sceneSprites.Count ? sceneSprites[index] : null;

        void SetupSceneRoom()
        {
            if(!originalWorld)originalWorld=app.gesture.world;
            string key=RoomKeyForCase(Case);
            if(sceneWorld){sceneWorld.gameObject.SetActive(false);Destroy(sceneWorld.gameObject);sceneWorld=null;}
            sceneProps.Clear();
            var expanded = ExpandedRoomCatalog.Find(Case.id);
            if (expanded != null)
            {
                SetupExpandedRoom(expanded);
                return;
            }
            if(key=="Study"){CurrentRoomId="study";originalWorld.gameObject.SetActive(true);app.gesture.world=originalWorld;LayoutSceneRoom();return;}
            scenePainting=Resources.Load<Texture2D>("SceneRooms/"+key);scenePlate=Resources.Load<Texture2D>("SceneRooms/"+key+"Plate");sceneMotionPlate=Resources.Load<Texture2D>("SceneRooms/"+key+"MotionPlate");
            if(!scenePainting||!scenePlate)throw new InvalidOperationException("Oda çizimi eksik: "+key);
            CurrentRoomId=key.ToLowerInvariant();originalWorld.gameObject.SetActive(false);
            float h=key=="Notary"?706:key=="Cinema"?696:704;
            sceneWorld=Rect(app.gesture.transform,key+" — Layered Room",1536,h);
            sceneWorld.anchorMin=sceneWorld.anchorMax=new Vector2(0,1);sceneWorld.pivot=new Vector2(0,1);sceneWorld.anchoredPosition=Vector2.zero;
            var art=Rect(sceneWorld,"Approved room painting");Stretch(art);var image=art.gameObject.AddComponent<RawImage>();image.texture=scenePainting;image.uvRect=new Rect(0,1-h/1024f,1,h/1024f);image.raycastTarget=false;
            app.gesture.world=sceneWorld;
            LayoutSceneRoom();
            if(key=="Notary")BuildNotary();else if(key=="Theatre")BuildTheatre();else BuildCinema();
        }

        void SetupExpandedRoom(ExpandedRoomDefinition definition)
        {
            scenePainting = Resources.Load<Texture2D>(definition.resource);
            if (!scenePainting) throw new InvalidOperationException("Olay yeri çizimi eksik: " + definition.name);
            scenePlate = null;
            sceneMotionPlate = null;
            CurrentRoomId = definition.id;
            originalWorld.gameObject.SetActive(false);
            sceneWorld = Rect(app.gesture.transform, definition.name + " — Olay yeri", definition.width, definition.height);
            sceneWorld.anchorMin = sceneWorld.anchorMax = new Vector2(0, 1);
            sceneWorld.pivot = new Vector2(0, 1);
            sceneWorld.anchoredPosition = Vector2.zero;
            var art = Rect(sceneWorld, "Approved room painting");
            Stretch(art);
            var image = art.gameObject.AddComponent<RawImage>();
            image.texture = scenePainting;
            image.raycastTarget = false;
            app.gesture.world = sceneWorld;
            LayoutSceneRoom();
            ExpandedRoomMotion.Build(this, sceneWorld, definition);
        }
        void LayoutSceneRoom()
        {
            if(!app || !app.gesture)return;
            // The painting covers the full canvas. Safe-area padding belongs to the
            // floating HUD, never to the room viewport (including the original study).
            var view=(RectTransform)app.gesture.transform;
            view.offsetMin=view.offsetMax=Vector2.zero;
        }
        static Vector2[] Polygon(params float[] xy){var p=new Vector2[xy.Length/2];for(int i=0;i<p.Length;i++)p[i]=new Vector2(xy[i*2],xy[i*2+1]);return p;}
        ScenePieceGraphic Piece(string name,Texture2D texture,Vector2[] polygon,Vector2 pivot,bool hit)
        {
            var r=Rect(sceneWorld,name,1536,sceneWorld.rect.height);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(pivot.x/1536,1-pivot.y/sceneWorld.rect.height);r.anchoredPosition=new Vector2(pivot.x,-pivot.y);
            var g=r.gameObject.AddComponent<ScenePieceGraphic>();g.painting=texture;g.outline=polygon;g.origin=pivot;g.raycastTarget=hit;g.SetAllDirty();return g;
        }
        SceneProp AddSceneProp(string id,string label,SceneMotion motion,Vector2 pivot,Vector2[] outline)
        {
            Piece(id+" clean background",scenePlate,outline,pivot,false);
            var g=Piece(id,scenePainting,outline,pivot,true);var p=g.gameObject.AddComponent<SceneProp>();p.id=id;p.label=label;p.motion=motion;p.moving=g.rectTransform;p.Initialize();p.clicked=()=>Notify(label+" · İncelendi");sceneProps.Add(p);return p;
        }
        void AddFurniture(string id, string label, SceneFurnitureGraphic.PieceKind kind,
            Vector2 center, Vector2 hitSize, Vector2[] cleanRegion = null)
        {
            if (cleanRegion != null)
                Piece(id + " fixed backdrop", scenePlate, cleanRegion, center, false);

            var root = Rect(sceneWorld, id, hitSize.x, hitSize.y);
            root.anchorMin = root.anchorMax = new Vector2(0, 1);
            root.anchoredPosition = new Vector2(center.x, -center.y);
            var graphic = root.gameObject.AddComponent<SceneFurnitureGraphic>();
            graphic.Initialize(scenePainting, kind, center);
            var prop = root.gameObject.AddComponent<SceneProp>();
            prop.id = id;
            prop.label = label;
            prop.motion = kind == SceneFurnitureGraphic.PieceKind.InvitationBox ? SceneMotion.Hinge : SceneMotion.Slide;
            prop.duration = prop.motion == SceneMotion.Hinge ? .32f : .36f;
            prop.moving = Rect(root, "Moving edge", 14, 14);
            Vector2 edge = graphic.MovingEdge - center;
            prop.moving.anchoredPosition = new Vector2(edge.x, -edge.y);
            prop.InitializeFurniture(graphic);
            prop.clicked = () => Notify(label + " · İncelendi");
            sceneProps.Add(prop);
        }
        void BuildNotary()
        {
            AddSceneProp("notaryLamp","Noterlik lambası",SceneMotion.Rock,new Vector2(251,404),Polygon(236,242,272,242,285,249,289,258,309,260,324,270,335,286,340,305,338,311,221,320,248,326,256,338,256,350,268,353,269,362,259,367,260,376,269,382,292,388,295,402,280,410,232,411,217,403,218,391,233,383,239,374,240,366,235,360,238,351,238,339,233,333,213,327,203,318,196,305,196,287,202,273,210,260,222,250));
            AddSceneProp("notaryFolder","Açık dosya",SceneMotion.Hinge,new Vector2(373,432),Polygon(275,412,496,378,589,444,341,490));
            AddSceneProp("notaryCup","Fincan",SceneMotion.Rock,new Vector2(340,391),Polygon(320,346,342,343,360,348,361,351,372,350,377,357,372,370,361,378,377,379,376,386,355,395,331,397,306,389,304,382,318,375));
            AddNotaryInteractions();
        }
        void BuildTheatre()
        {
            AddSceneProp("stageCurtain","Sahne perdesi",SceneMotion.Cloth,new Vector2(0,20),Polygon(0,0,204,0,186,55,154,105,118,162,79,218,61,241,59,263,67,279,48,302,28,326,21,365,9,409,0,436));
            AddSceneProp("stageLamp","Projektör başlığı",SceneMotion.Rock,new Vector2(600,200),Polygon(538,126,573,109,606,120,620,135,649,139,673,154,693,175,695,207,680,239,657,254,624,251,590,236,568,226,542,216,525,189,521,158));
            AddFurniture("serviceDrawer", "Servis çekmecesi", SceneFurnitureGraphic.PieceKind.ServiceDrawer,
                new Vector2(960, 480), new Vector2(270, 124), Polygon(826,459,931,415,1085,425,1063,524,1046,551,827,525));
            AddTheatreInteractions();
        }
        void BuildCinema()
        {
            AddSceneProp("cinemaLamp","Gişe lambası",SceneMotion.Rock,new Vector2(90,523),Polygon(49,285,78,277,107,282,116,296,145,300,184,315,211,345,226,371,222,384,141,391,142,445,130,456,123,482,146,495,159,511,158,532,133,543,83,549,37,542,12,527,12,509,39,492,73,478,79,454,78,390,54,385,39,377,34,363,42,348,51,336,44,322,44,301));
            AddSceneProp("ticketRoll","Bilet rulosu",SceneMotion.Roll,new Vector2(1009,278),Polygon(994,247,1025,247,1037,260,1039,283,1028,303,1024,321,1001,338,971,336,982,316,991,301,978,288,977,266));
            AddFurniture("invitationLid", "Davetiye kutusu kapağı", SceneFurnitureGraphic.PieceKind.InvitationBox,
                new Vector2(830, 303), new Vector2(126, 90), Polygon(794,244,840,238,855,242,902,245,898,306,889,311,786,310));
            AddCinemaInteractions();
        }
    }
}
