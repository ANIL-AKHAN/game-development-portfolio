// Cosmetic ownership is normalized at the existing profile load/mutation boundary.
using System;
using System.Collections.Generic;
namespace MetroDrift
{
    public sealed partial class MetroProfileV2 {
        public int WardrobeRevision=1;
        public List<string> OwnedWardrobe=new List<string>();
        public string EquippedJacket="jacket-original",EquippedShoes="shoes-coral",EquippedHead="head-cap",EquippedNeon="neon-original";
        public void NormalizeWardrobe() {
            var normalized=new List<string>(MetroWardrobeCatalog.Count);
            foreach(MetroWardrobeSlot slot in Enum.GetValues(typeof(MetroWardrobeSlot)))normalized.Add(MetroWardrobeCatalog.DefaultId(slot));
            if(OwnedWardrobe!=null)foreach(string id in OwnedWardrobe)
                if(MetroWardrobeCatalog.TryGet(id,out _)&&!normalized.Contains(id))normalized.Add(id);
            OwnedWardrobe=normalized;
            EquippedJacket=OwnedOrDefault(EquippedJacket,MetroWardrobeSlot.Jacket);
            EquippedShoes=OwnedOrDefault(EquippedShoes,MetroWardrobeSlot.Shoes);
            EquippedHead=OwnedOrDefault(EquippedHead,MetroWardrobeSlot.Head);
            EquippedNeon=OwnedOrDefault(EquippedNeon,MetroWardrobeSlot.Neon);
            WardrobeRevision=1;
        }
        string OwnedOrDefault(string id,MetroWardrobeSlot slot) =>
            MetroWardrobeCatalog.TryGet(id,out var item)&&item.Slot==slot&&OwnedWardrobe.Contains(id)?id:MetroWardrobeCatalog.DefaultId(slot);
        public bool BuyWardrobe(string id) {
            NormalizeWardrobe();
            if(MetroCityRewards.UnlockOnly(id))return false;
            if(!MetroWardrobeCatalog.TryGet(id,out var item)||OwnedWardrobe.Contains(id)||item.Price<0||Wallet<item.Price)return false;
            Wallet-=item.Price;OwnedWardrobe.Add(id);return true;
        }
        public bool EquipWardrobe(string id) {
            NormalizeWardrobe();if(!MetroWardrobeCatalog.TryGet(id,out var item)||!OwnedWardrobe.Contains(id)||EquippedWardrobe(item.Slot)==id)return false;
            switch(item.Slot){case MetroWardrobeSlot.Jacket:EquippedJacket=id;break;case MetroWardrobeSlot.Shoes:EquippedShoes=id;break;
                case MetroWardrobeSlot.Head:EquippedHead=id;break;case MetroWardrobeSlot.Neon:EquippedNeon=id;break;default:return false;}
            return true;
        }
        public string EquippedWardrobe(MetroWardrobeSlot slot) {
            switch(slot){case MetroWardrobeSlot.Jacket:return EquippedJacket;case MetroWardrobeSlot.Shoes:return EquippedShoes;
                case MetroWardrobeSlot.Head:return EquippedHead;case MetroWardrobeSlot.Neon:return EquippedNeon;default:return "";}
        }
    }
}
