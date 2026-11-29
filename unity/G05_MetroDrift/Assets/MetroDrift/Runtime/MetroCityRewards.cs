// Six cosmetic-only rewards append after the original eleven wardrobe entries.
using UnityEngine;
namespace MetroDrift
{
    public static class MetroCityRewards
    {
        public const int Count=6;
        // Values reuse the approved cyan/magenta/ivory/carbon roles, not a new theme.
        static readonly Color Carbon=new Color(.20f,.23f,.30f),Ivory=new Color(.95f,.91f,.82f),
            Cyan=new Color(.04f,.86f,1),Magenta=new Color(1,.035f,.58f);
        static readonly MetroWardrobeItem[] items={
            new MetroWardrobeItem("jacket-city-flow","AKIŞ CEKETİ",MetroWardrobeSlot.Jacket,0,Ivory,Cyan),
            new MetroWardrobeItem("shoes-city-flow","AKIŞ",MetroWardrobeSlot.Shoes,0,Cyan,Ivory),
            new MetroWardrobeItem("jacket-city-tech","TEKNİK CEKET",MetroWardrobeSlot.Jacket,0,Carbon,Magenta),
            new MetroWardrobeItem("shoes-city-tech","TEKNİK",MetroWardrobeSlot.Shoes,0,Magenta,Carbon),
            new MetroWardrobeItem("head-city-risk","CESARET KASKI",MetroWardrobeSlot.Head,0,Carbon,Cyan),
            new MetroWardrobeItem("neon-city-risk","PULSE USTALIK IŞIĞI",MetroWardrobeSlot.Neon,0,Magenta,Cyan)
        };
        public static MetroWardrobeItem At(int index)=>items[index];
        public static bool UnlockOnly(string id)
        {foreach(var item in items)if(item.Id==id)return true;return false;}
        public static bool UsesHelmet(string id)=>id=="head-helmet"||id=="head-city-risk";
    }
}
