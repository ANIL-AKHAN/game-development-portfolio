using UnityEngine;

namespace MetroDrift
{
    public static class MetroBoardCatalog
    {
        public const int Count=3;
        public const string OriginalId="pulse-original";
        static readonly string[] ids={OriginalId,"pulse-cyan","pulse-gold"};
        static readonly string[] titles={"ORİJİNAL","CYAN İZ","ALTIN İZ"};
        public static string Id(int index)=>ids[index];
        public static bool Exists(string id)=>id==ids[0]||id==ids[1]||id==ids[2];
        public static string Title(string id)=>id==ids[0]?titles[0]:id==ids[1]?titles[1]:id==ids[2]?titles[2]:"";
        public static int Price(string id)=>id==ids[1]?250:id==ids[2]?450:0;
        public static Color Accent(string id)=>id==ids[1]?new Color(.08f,.90f,1):id==ids[2]?new Color(1,.73f,.12f):new Color(1,.08f,.61f);
    }
    // Accent-only property blocks: no mesh replacement, route/physics changes or shared material mutation.
    public sealed class MetroBoardCosmetics : MonoBehaviour
    {
        MaterialPropertyBlock block;
        public string EquippedId { get; private set; }=MetroBoardCatalog.OriginalId;
        public void Apply(MetroPresentation view,string id)
        {
            if(!view||!view.board||!MetroBoardCatalog.Exists(id))return;
            if(block==null)block=new MaterialPropertyBlock();
            foreach(var renderer in view.board.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int slot=0;slot<materials.Length;slot++)
                {
                    if(!materials[slot]||materials[slot].name!="PULSE_Magenta")continue;
                    if(id==MetroBoardCatalog.OriginalId){renderer.SetPropertyBlock(null,slot);continue;}
                    Color accent=MetroBoardCatalog.Accent(id);block.Clear();block.SetColor("_Color",accent);block.SetColor("_EmissionColor",accent*1.25f);
                    renderer.SetPropertyBlock(block,slot);
                }
            }
            EquippedId=id;
        }
    }
}
