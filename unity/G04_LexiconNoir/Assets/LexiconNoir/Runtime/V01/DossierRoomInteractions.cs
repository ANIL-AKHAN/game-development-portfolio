using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        // Original painting pixels remain the visible artwork. Only the vacated silhouette
        // reveals a clean plate; furniture, walls and unrelated props never move together.
        SceneProp Detail(string id,string label,SceneMotion motion,float px,float py,params float[] points)
        {
            var shape=Polygon(points);var pivot=new Vector2(px,py);
            Piece(id+" clean background",sceneMotionPlate?sceneMotionPlate:scenePlate,shape,pivot,false);
            var g=Piece(id,scenePainting,shape,pivot,true);var p=g.gameObject.AddComponent<SceneProp>();p.id=id;p.label=label;p.motion=motion;p.moving=g.rectTransform;p.amplitude=.9f;p.travel=new Vector2(0,-3);p.Initialize();p.clicked=()=>Notify(label+" · İncelendi");sceneProps.Add(p);return p;
        }
        SceneProp GroupDetail(string id,string label,float px,float py,params Vector2[][] shapes)
        {
            var pivot=new Vector2(px,py);foreach(var shape in shapes)Piece(id+" clean part",sceneMotionPlate,shape,pivot,false);
            var holder=Rect(sceneWorld,id,1536,sceneWorld.rect.height);holder.anchorMin=holder.anchorMax=new Vector2(0,1);holder.pivot=new Vector2(px/1536,1-py/sceneWorld.rect.height);holder.anchoredPosition=new Vector2(px,-py);
            foreach(var shape in shapes){var graphic=Piece(id+" joined part",scenePainting,shape,pivot,true);graphic.rectTransform.SetParent(holder,true);}
            var prop=holder.gameObject.AddComponent<SceneProp>();prop.id=id;prop.label=label;prop.motion=SceneMotion.Rock;prop.moving=holder;prop.amplitude=.65f;prop.duration=.34f;prop.Initialize();prop.clicked=()=>Notify(label+" · İncelendi");sceneProps.Add(prop);return prop;
        }
        void LampSwitch(string id,Vector2 source,Vector2 end,float width)
        {
            var p=sceneProps.First(x=>x.id==id);p.motion=SceneMotion.Switch;
            var r=Rect(sceneWorld,id+" shade light",1536,sceneWorld.rect.height);r.anchorMin=r.anchorMax=new Vector2(0,1);r.pivot=new Vector2(0,1);r.anchoredPosition=Vector2.zero;r.SetSiblingIndex(p.transform.GetSiblingIndex());
            var glow=r.gameObject.AddComponent<SceneLightGraphic>();glow.source=source;glow.end=end;glow.width=width;glow.raycastTarget=false;p.effect=r.gameObject;p.effect.SetActive(false);
        }
        void AddNotaryInteractions()
        {
            LampSwitch("notaryLamp",new Vector2(272,315),new Vector2(307,419),125);
            Detail("notaryFlowers","Pencere çiçekleri",SceneMotion.Rock,100,284,40,258,47,221,68,205,91,213,108,198,126,219,151,231,150,264,129,286,87,288,66,276);
            Detail("notaryLandscape","Duvar tablosu",SceneMotion.Rock,371,73,320,73,416,68,423,184,326,191);
            Detail("notaryIvy","Sarmaşık",SceneMotion.Cloth,475,0,420,0,565,0,551,55,534,72,543,115,521,148,511,198,488,240,465,214,480,165,458,120,440,75);
            Detail("notaryPencils","Kalemler",SceneMotion.Rock,409,337,383,289,390,286,407,324,419,287,425,288,419,327,433,294,438,296,425,340,398,342);
            Detail("notaryPaperBundle","Bağlı evraklar",SceneMotion.Press,157,421,100,367,204,364,222,414,184,435,96,424);
            Detail("notaryRedBook","Kayıt defteri",SceneMotion.Rock,200,482,136,429,221,417,267,438,265,474,206,491,138,470);
            Detail("notaryLoosePaper","Masa üzerindeki kâğıt",SceneMotion.Press,288,518,216,501,314,479,369,512,267,538);
            Detail("notaryEnvelope","Mühürlü zarf",SceneMotion.Press,649,421,588,405,688,389,722,414,624,436);
            Detail("notaryStamps","Noter kaşeleri",SceneMotion.Press,569,375,530,340,540,319,557,318,563,345,577,345,583,319,598,321,606,353,609,372,532,380);
            Detail("notaryBackPapers","Arşiv evrakları",SceneMotion.Press,870,279,829,246,844,223,897,227,917,263,903,286,830,279);
            Detail("notaryBinders","Arşiv klasörleri",SceneMotion.Rock,977,282,918,216,931,201,1013,197,1039,208,1040,277,926,286);
            Detail("notaryBalance","Terazi",SceneMotion.Rock,1130,293,1079,210,1120,202,1124,189,1141,190,1146,203,1177,211,1178,265,1152,271,1142,257,1145,287,1163,291,1164,299,1108,299,1110,288,1122,284,1121,257,1103,270,1080,264);
            Detail("notaryVase","Dallı vazo",SceneMotion.Rock,1203,296,1158,177,1173,164,1195,187,1216,171,1231,182,1212,213,1217,250,1228,266,1222,298,1180,302,1177,270,1193,251,1193,210);
            Detail("notaryPendulum","Saat sarkacı",SceneMotion.Pendulum,1076,115,1073,115,1081,115,1082,148,1090,151,1091,163,1079,169,1068,163,1068,153,1074,147);
            Detail("notaryShelfPlant","Raf bitkisi",SceneMotion.Rock,1254,147,1156,88,1169,49,1203,41,1224,28,1263,37,1294,28,1328,51,1366,89,1343,135,1301,155,1288,176,1233,173,1220,149,1181,135);
            Detail("notaryCopierLid","Fotokopi kapağı",SceneMotion.Hinge,1374,232,1378,222,1459,204,1464,206,1464,214,1380,236,1368,233);
            GroupDetail("notaryChair","Noterlik sandalyesi",699,652,
                Polygon(716,484,729,428,746,390,775,365,825,347,852,346,865,357,866,376,847,434,826,500,810,554,804,573,784,586,752,596,692,601,621,594,579,584,558,574,554,562,561,543,582,529,614,516,623,543,625,573,640,582,650,573,650,551,641,521,640,510,675,510,701,499),
                Polygon(603,489,608,479,622,472,642,474,670,481,707,480,727,471,727,492,708,501,677,508,647,502,636,499,646,519,652,548,650,573,639,584,624,577,626,552,622,531,614,512,608,506,603,498),
                Polygon(676,601,705,601,706,628,693,640,675,631),
                Polygon(683,627,701,629,677,682,676,701,663,707,656,700,660,682),
                Polygon(687,629,693,645,595,663,590,675,580,676,575,668,580,648),
                Polygon(698,632,765,651,786,669,802,677,800,691,790,698,780,690,779,679,696,649),
                Polygon(699,624,776,628,786,633,786,641,781,648,770,650,766,640,704,642));
        }
        void AddTheatreInteractions()
        {
            Detail("stageValance","Üst perde",SceneMotion.Cloth,190,40,108,39,353,40,353,83,324,107,285,97,245,112,209,92,176,107,143,86,118,91);
            Detail("stageCables","Asılı kablolar",SceneMotion.Rock,492,60,444,55,537,55,568,123,562,246,539,322,503,342,465,322,441,246,449,169,458,97);
            Detail("stageRopes","Sahne halatları",SceneMotion.Rock,779,52,751,50,791,38,824,66,814,143,815,232,789,287,752,290,732,257,730,176,743,121);
            Detail("stageCaseLid","Ekipman sandığı kapağı",SceneMotion.Hinge,831,332,748,267,886,249,930,271,920,333,759,335);
            Detail("stageEnvelope","Servis zarfı",SceneMotion.Press,1010,380,953,363,1043,340,1082,367,997,392);
            Detail("stageClipboard","Görev panosu",SceneMotion.Press,1140,382,1080,320,1169,291,1209,364,1116,393);
            Detail("stagePencils","Kalemler",SceneMotion.Rock,1253,336,1226,290,1234,286,1250,321,1259,284,1266,288,1260,322,1276,292,1281,295,1269,336,1241,337);
            Detail("stagePendant","Tavan lambası",SceneMotion.Rock,1104,0,1099,0,1107,0,1107,73,1137,79,1167,99,1186,122,1165,128,1047,128,1032,117,1053,94,1082,79,1099,73);
            Detail("stageNoticeLeft","Duyuru kâğıdı",SceneMotion.Rock,894,150,850,149,931,155,928,249,849,244);
            Detail("stageNoticeRight","Teknik liste",SceneMotion.Rock,992,153,949,153,1039,160,1034,252,944,247);
            Detail("stageRolledCloth","Rulo sahne kumaşı",SceneMotion.Roll,1293,58,1198,20,1220,2,1356,0,1383,12,1397,42,1383,66,1212,72,1195,59);
        }
        void AddCinemaInteractions()
        {
            LampSwitch("cinemaLamp",new Vector2(151,388),new Vector2(220,530),160);
            Detail("cinemaCurtainLeft","Sol perde",SceneMotion.Cloth,0,0,0,0,187,0,172,73,149,145,110,233,65,290,0,330);
            Detail("cinemaCurtainRight","Sağ perde",SceneMotion.Cloth,590,0,536,0,622,0,617,371,585,366,567,291,576,234,565,135);
            Detail("cinemaCup","Kahve fincanı",SceneMotion.Rock,216,532,181,456,217,452,239,461,244,470,258,466,267,476,264,492,245,503,253,519,233,535,190,540,173,529,180,514);
            Detail("cinemaBook","Gişe kayıt defteri",SceneMotion.Rock,124,632,0,553,146,547,242,583,243,623,143,662,0,617);
            Detail("cinemaInk","Mürekkep şişesi",SceneMotion.Rock,391,480,371,435,401,432,404,448,423,458,425,479,383,487,362,477,363,459,374,450);
            Detail("cinemaPencils","Gişe kalemleri",SceneMotion.Rock,461,456,434,400,441,394,458,432,469,392,475,395,469,435,486,405,492,409,477,459,449,458);
            Detail("cinemaBell","Gişe zili",SceneMotion.Press,532,474,499,468,507,446,523,438,525,430,538,430,540,438,555,447,564,469,555,480,507,478);
            Detail("cinemaTicketStack","Bilet destesi",SceneMotion.Press,327,528,285,507,336,494,371,513,364,532,315,539,285,525);
            AddFurniture("cinemaCashDrawer", "Kasa çekmecesi", SceneFurnitureGraphic.PieceKind.CashDrawer,
                new Vector2(625, 422), new Vector2(144, 86));
            Detail("cinemaFlowers","Gişe çiçekleri",SceneMotion.Rock,727,289,664,225,678,192,705,177,727,192,753,180,773,204,789,229,780,263,752,292,706,290,679,267);
            Detail("cinemaSmallBox","Küçük kutu",SceneMotion.Press,679,333,652,317,691,312,711,325,706,337,661,340);
            Detail("cinemaTicketBundles","Yedek biletler",SceneMotion.Press,989,358,903,342,1035,331,1078,346,1070,365,928,368);
            Detail("cinemaClipboard","Seans listesi",SceneMotion.Press,1134,360,1080,313,1162,285,1183,343,1114,372);
            Detail("cinemaPosterLeft","Sol film afişi",SceneMotion.Rock,836,85,787,86,884,84,888,244,790,243);
            Detail("cinemaPosterMiddle","Orta film afişi",SceneMotion.Rock,951,79,900,79,1005,77,1006,242,900,244);
            Detail("cinemaPosterRight","Sağ film afişi",SceneMotion.Rock,1073,77,1013,76,1133,74,1137,242,1016,244);
            Detail("cinemaFloorCard","Yerdeki karton",SceneMotion.Press,1460,502,1420,482,1476,476,1502,502,1446,516);
            Detail("cinemaPosterRolls","Rulo afişler",SceneMotion.Roll,992,443,937,397,1006,389,1046,444,1030,465,959,463,931,414);
            GroupDetail("cinemaChair","Gişe sandalyesi",747,659,
                Polygon(744,493,752,465,782,442,825,424,855,422,876,432,888,454,891,478,878,491,863,486,855,468,837,461,810,468,785,485,765,509,752,512,745,505),
                Polygon(752,505,774,491,762,630,747,638,741,633),Polygon(795,481,809,475,792,620,777,628),
                Polygon(825,474,842,467,817,615,801,623),Polygon(854,476,874,482,848,603,831,613),
                Polygon(620,577,641,562,686,553,746,557,742,631,780,626,823,612,849,597,852,621,837,638,793,653,718,663,659,652,619,637,613,616,615,596),
                Polygon(632,646,652,652,639,696,619,696),Polygon(726,664,748,661,757,696,732,696),
                Polygon(814,645,837,636,854,696,833,696));
        }
    }
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SceneLightGraphic:MaskableGraphic
    {
        public Vector2 source,end;public float width;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var a=new Vector3(source.x,-source.y);var b=new Vector3(end.x-width/2,-end.y);var c=new Vector3(end.x+width/2,-end.y);
            vh.AddVert(a,new Color(1,.91f,.48f,.25f),Vector2.zero);vh.AddVert(b,new Color(1,.89f,.40f,0),Vector2.zero);vh.AddVert(c,new Color(1,.89f,.40f,0),Vector2.zero);vh.AddTriangle(0,1,2);
        }
    }
}
