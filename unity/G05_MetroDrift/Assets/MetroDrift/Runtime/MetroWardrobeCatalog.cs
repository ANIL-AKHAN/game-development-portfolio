// Cosmetic IDs are stable and never encode gameplay strength.
using System;
using UnityEngine;
namespace MetroDrift
{
    public enum MetroWardrobeSlot { Jacket, Shoes, Head, Neon }
    public readonly struct MetroWardrobeItem {
        public readonly string Id,Title; public readonly MetroWardrobeSlot Slot;public readonly int Price;
        public readonly Color Primary,Secondary;
        public MetroWardrobeItem(string id,string title,MetroWardrobeSlot slot,int price,Color primary,Color secondary) {
            Id=id;Title=title;Slot=slot;Price=price;Primary=primary;Secondary=secondary;
        }
    }
    public static class MetroWardrobeCatalog {
        public const int Count=17;
        static readonly MetroWardrobeItem[] items={
            new MetroWardrobeItem("jacket-original","ORİJİNAL CEKET",MetroWardrobeSlot.Jacket,0,Color.white,Color.white),
            new MetroWardrobeItem("jacket-carbon","KARBON CEKET",MetroWardrobeSlot.Jacket,250,new Color(.20f,.23f,.30f),new Color(.30f,.40f,.46f)),
            new MetroWardrobeItem("jacket-ice","BUZ CEKET",MetroWardrobeSlot.Jacket,400,new Color(.90f,.97f,1),new Color(.43f,.66f,.76f)),
            new MetroWardrobeItem("shoes-coral","MERCAN AYAKKABI",MetroWardrobeSlot.Shoes,0,Color.white,Color.white),
            new MetroWardrobeItem("shoes-ivory","FİLDİŞİ AYAKKABI",MetroWardrobeSlot.Shoes,180,new Color(.95f,.91f,.82f),new Color(.92f,.94f,.96f)),
            new MetroWardrobeItem("shoes-carbon","KARBON AYAKKABI",MetroWardrobeSlot.Shoes,300,new Color(.14f,.17f,.22f),new Color(.31f,.35f,.40f)),
            new MetroWardrobeItem("head-cap","ORİJİNAL ŞAPKA",MetroWardrobeSlot.Head,0,Color.white,Color.white),
            new MetroWardrobeItem("head-helmet","PULSE KASK",MetroWardrobeSlot.Head,350,new Color(.07f,.10f,.16f),new Color(.13f,.18f,.25f)),
            new MetroWardrobeItem("neon-original","CYAN / MAGENTA",MetroWardrobeSlot.Neon,0,new Color(.04f,.86f,1),new Color(1,.035f,.58f)),
            new MetroWardrobeItem("neon-cyan","BUZ IŞIĞI",MetroWardrobeSlot.Neon,200,new Color(.10f,.94f,1),new Color(.33f,.54f,1)),
            new MetroWardrobeItem("neon-gold","ALTIN IŞIK",MetroWardrobeSlot.Neon,300,new Color(1,.76f,.13f),new Color(1,.25f,.08f))
        };
        public static MetroWardrobeItem At(int index) {
            if(index<0||index>=Count)throw new ArgumentOutOfRangeException(nameof(index));
            return index<items.Length?items[index]:MetroCityRewards.At(index-items.Length);
        }
        public static bool TryGet(string id,out MetroWardrobeItem item) {
            for(int index=0;index<Count;index++){var entry=At(index);if(entry.Id==id){item=entry;return true;}}
            item=default;return false;
        }
        public static string DefaultId(MetroWardrobeSlot slot) {
            switch(slot){case MetroWardrobeSlot.Jacket:return "jacket-original";case MetroWardrobeSlot.Shoes:return "shoes-coral";
                case MetroWardrobeSlot.Head:return "head-cap";case MetroWardrobeSlot.Neon:return "neon-original";
                default:throw new ArgumentOutOfRangeException(nameof(slot));}
        }
        public static MetroWardrobeItem Resolve(string id,MetroWardrobeSlot slot) {
            if(TryGet(id,out var result)&&result.Slot==slot)return result;
            TryGet(DefaultId(slot),out result);return result;
        }
    }
}
