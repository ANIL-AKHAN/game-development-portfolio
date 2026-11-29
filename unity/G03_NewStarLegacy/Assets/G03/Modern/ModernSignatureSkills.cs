using System;

namespace G03.Modern
{
    public enum SignatureSkill { None, OutsideFoot, PlacedShot, OneTouch }
    public static class ModernSignatureSkills
    {
        public static string Name(SignatureSkill skill){return new[]{"BOŞ YUVA","DIŞ AYAK","PLASE","TEK PAS"}[Math.Max(0,Math.Min(3,(int)skill))];}
        public static string Requirement(SignatureSkill skill)
        {
            return skill==SignatureSkill.OutsideFoot?"Yeni kariyer paketinde 3 gol":skill==SignatureSkill.PlacedShot?"Yeni pakette 5 gollü vuruş":skill==SignatureSkill.OneTouch?"Yeni kariyer paketinde 4 başarılı pas":"Bir yuvayı boşalt";
        }
        public static string Effect(SignatureSkill skill)
        {
            return skill==SignatureSkill.OutsideFoot?"Falso etkisi %12 artar":skill==SignatureSkill.PlacedShot?"Şut hızı %3, falso sapması %10 azalır":skill==SignatureSkill.OneTouch?"Pas hızı %5 artar":"Etki yok";
        }
        public static bool Unlocked(ModernProfile p,SignatureSkill skill){return skill==SignatureSkill.None||(int)skill>=1&&(int)skill<=3&&(p.signatureMask&(1<<((int)skill-1)))!=0;}
        public static void Refresh(ModernProfile p)
        {
            if(!p.expansionEnabled)return;
            if(p.expansionGoals>=3)p.signatureMask|=1;
            if(p.expansionGoodShots>=5)p.signatureMask|=2;
            if(p.expansionPasses>=4)p.signatureMask|=4;
        }
        public static bool ValidSlots(ModernProfile p)
        {
            if(p.signatureSlotA<0||p.signatureSlotA>3||p.signatureSlotB<0||p.signatureSlotB>3)return false;
            if(p.signatureSlotA!=0&&p.signatureSlotA==p.signatureSlotB)return false;
            return Unlocked(p,(SignatureSkill)p.signatureSlotA)&&Unlocked(p,(SignatureSkill)p.signatureSlotB);
        }
        public static bool Equip(ModernProfile p,int slot,SignatureSkill skill)
        {
            if(!p.expansionEnabled||slot<0||slot>1||!Unlocked(p,skill))return false;
            int value=(int)skill;
            if(value!=0&&(slot==0?p.signatureSlotB:p.signatureSlotA)==value)return false;
            if((slot==0?p.signatureSlotA:p.signatureSlotB)==value)return false;
            if(slot==0)p.signatureSlotA=value;else p.signatureSlotB=value;return true;
        }
        public static bool Active(ModernProfile p,SignatureSkill skill){return p.expansionEnabled&&skill!=SignatureSkill.None&&Unlocked(p,skill)&&(p.signatureSlotA==(int)skill||p.signatureSlotB==(int)skill);}
        public static double CurveMultiplier(ModernProfile p,bool pass){return pass?1:(Active(p,SignatureSkill.OutsideFoot)?1.12:1)*(Active(p,SignatureSkill.PlacedShot)?.90:1);}
        public static double PassSpeedMultiplier(ModernProfile p){return Active(p,SignatureSkill.OneTouch)?1.05:1;}
        public static double ShotSpeedMultiplier(ModernProfile p){return Active(p,SignatureSkill.PlacedShot)?.97:1;}
    }
}
