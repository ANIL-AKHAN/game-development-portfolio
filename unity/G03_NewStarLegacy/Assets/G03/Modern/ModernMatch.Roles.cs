using System;

namespace G03.Modern
{
    // Zero is an additive-save compatibility value; the preparation UI offers the three named roles.
    public enum ModernMatchRole { None, Runner, WallPasser, Finisher }

    public static class ModernMatchRoles
    {
        public static bool Valid(ModernMatchRole role)=>(int)role>=0&&(int)role<=3;
        public static string Name(ModernMatchRole role)
        {
            switch(role){case ModernMatchRole.Runner:return "ARKAYA KOŞUCU";case ModernMatchRole.WallPasser:return "DUVAR PASÇISI";case ModernMatchRole.Finisher:return "BİTİRİCİ";default:return "STANDART";}
        }
        public static string Description(ModernMatchRole role)
        {
            switch(role)
            {
                case ModernMatchRole.Runner:return "Geriden hızlan, ileriye servis al. Efe boşluğa destek koşusu yapar.";
                case ModernMatchRole.WallPasser:return "Yakın destekle kısa pas ara. Kimya, verkaç uyumunu belirlemeye devam eder.";
                case ModernMatchRole.Finisher:return "Kaleye yakın servis al. Efe genişte pas açısı oluşturur.";
                default:return "Mevcut pozisyon ve koşu düzeni.";
            }
        }
        public static bool EligibleScenario(string id)
        {
            var definition=ModernScenarioCatalog.Find(id,1);
            return definition!=null&&!definition.IsDefense&&!definition.IsWall&&!id.StartsWith("set-",StringComparison.Ordinal);
        }
    }

    public sealed partial class ModernRecord
    {
        public int roleVersion,selectedRole,activeRole;
    }

    public sealed partial class ModernMatch
    {
        public ModernMatchRole SelectedRole {get;private set;}
        public ModernMatchRole ActiveRole {get;private set;}
        public bool RoleAffectsCurrentOpportunity=>ActiveRole!=ModernMatchRole.None&&ModernMatchRoles.EligibleScenario(ScenarioId);
        public bool SelectMatchRole(ModernMatchRole role)
        {
            if(Phase!=ModernPhase.Home||Paused||!ModernMatchRoles.Valid(role))return false;
            SelectedRole=role;return true;
        }
        private void LockMatchRole(){ActiveRole=SelectedRole;}
        private string RoleOpportunity(string fallback,int slot)
        {
            if(ActiveRole==ModernMatchRole.None||!ModernMatchRoles.EligibleScenario(fallback))return fallback;
            // Team risk/hold plans take precedence over personal role weighting. Geometry remains role-driven.
            if(Profile.expansionEnabled&&Profile.matchPlan!=0)return fallback;
            string[] pool;
            switch(ActiveRole)
            {
                case ModernMatchRole.Runner:pool=new[]{"through-run","through-run","run-through","keeper-rush","wing-cross","open-play"};break;
                case ModernMatchRole.WallPasser:pool=new[]{"wall-one-two","wall-one-two","split-pass","screened-pass",Profile.expansionEnabled?"chain-attack":"wall-one-two","open-play"};break;
                case ModernMatchRole.Finisher:pool=new[]{"first-time-volley","keeper-rush","keeper-chip","high-cross-header","comeback-final","open-play"};break;
                default:return fallback;
            }
            int index=(Math.Max(0,Profile.matches)*3+slot*2)%8;
            return index==7?fallback:pool[index%pool.Length];
        }
        private void ApplyRoleStartingGeometry()
        {
            if(!RoleAffectsCurrentOpportunity)return;
            double side=scenario.ReceiveX>=0?1:-1;
            switch(ActiveRole)
            {
                case ModernMatchRole.Runner:
                    ReceiveZ=Clamp(scenario.ReceiveZ+.07,.12,.66);
                    PlayerX=Clamp(ReceiveX-side*.14,-.82,.82);PlayerZ=ReceiveZ-.36;
                    teammateBaseX=Clamp(ReceiveX-side*.38,-.72,.72);teammateBaseZ=Clamp(ReceiveZ+.27,.30,.74);break;
                case ModernMatchRole.WallPasser:
                    ReceiveZ=Clamp(scenario.ReceiveZ+.015,.10,.66);
                    PlayerX=Clamp(ReceiveX-side*.04,-.82,.82);PlayerZ=ReceiveZ-.10;
                    teammateBaseX=Clamp(ReceiveX-side*.26,-.72,.72);teammateBaseZ=Clamp(ReceiveZ+.18,.28,.80);break;
                case ModernMatchRole.Finisher:
                    ReceiveZ=Clamp(scenario.ReceiveZ+.17,.28,.70);
                    PlayerX=Clamp(ReceiveX+side*.08,-.82,.82);PlayerZ=ReceiveZ-.18;
                    teammateBaseX=-side*.58;teammateBaseZ=Clamp(ReceiveZ+.16,.35,.84);break;
            }
            TeammateX=teammateBaseX;TeammateZ=teammateBaseZ;
        }
        private void RolePlayerTarget(ref double x,ref double z)
        {
            if(!RoleAffectsCurrentOpportunity||Phase!=ModernPhase.Receive)return;
            double side=scenario.ReceiveX>=0?1:-1,p=Clamp(MotionTime/1.55,0,1);
            if(ActiveRole==ModernMatchRole.Runner)
            {x=ReceiveX-side*.08*Math.Sin(p*Math.PI);z=ReceiveZ-.06-.12*(1-p);}
            else if(ActiveRole==ModernMatchRole.WallPasser)
            {x=ReceiveX-side*.04*Math.Sin(p*Math.PI);z=ReceiveZ-.06;}
            else if(ActiveRole==ModernMatchRole.Finisher)
            {x=ReceiveX+side*.06*Math.Sin(p*Math.PI);z=ReceiveZ-.06-.04*Math.Sin(p*Math.PI);}
        }
        private void RoleMateTarget(ref double x,ref double z)
        {
            if(!RoleAffectsCurrentOpportunity||(Phase!=ModernPhase.Receive&&Phase!=ModernPhase.Aim))return;
            double side=scenario.ReceiveX>=0?1:-1;
            if(ActiveRole==ModernMatchRole.Runner)
            {double progress=Clamp((MotionTime-.3)/1.8,0,1);x=teammateBaseX+side*.07*Math.Sin(progress*Math.PI);z=teammateBaseZ+.10*progress;}
            else if(ActiveRole==ModernMatchRole.WallPasser)
            {x=Clamp(PlayerX-side*.26+Math.Sin(MotionTime*.9)*.025,-.76,.76);z=Clamp(Math.Max(ReceiveZ+.18,BallZ+.16),.28,.84);}
            else if(ActiveRole==ModernMatchRole.Finisher)
            {x=teammateBaseX+Math.Sin(MotionTime*.7)*.035;z=teammateBaseZ+Math.Sin(MotionTime*.5)*.02;}
        }
        private void RoleReturnTarget()
        {
            if(!RoleAffectsCurrentOpportunity||!launchedPass)return;
            double side=BallX>TeammateX?1:-1;
            double lateral=ActiveRole==ModernMatchRole.Runner?.22:ActiveRole==ModernMatchRole.WallPasser?.10:.12;
            returnX=Clamp(BallX+side*lateral,-.76,.76);
            returnZ=Math.Min(ActiveRole==ModernMatchRole.Runner?.70:ActiveRole==ModernMatchRole.WallPasser?.66:.76,
                BallZ+(ActiveRole==ModernMatchRole.Runner?.27:ActiveRole==ModernMatchRole.WallPasser?.14:.22));
        }
        private void CaptureRole(ModernRecord record)
        {record.roleVersion=1;record.selectedRole=(int)SelectedRole;record.activeRole=(int)ActiveRole;}
        private static bool ValidRole(ModernRecord record)
        {
            if(record.roleVersion==0)return record.selectedRole==0&&record.activeRole==0;
            if(record.roleVersion!=1||!ModernMatchRoles.Valid((ModernMatchRole)record.selectedRole)||!ModernMatchRoles.Valid((ModernMatchRole)record.activeRole))return false;
            return record.phase==(int)ModernPhase.Home?record.activeRole==0:record.activeRole==record.selectedRole;
        }
        private void RestoreRole(ModernRecord record)
        {SelectedRole=record.roleVersion==1?(ModernMatchRole)record.selectedRole:ModernMatchRole.None;ActiveRole=record.roleVersion==1?(ModernMatchRole)record.activeRole:ModernMatchRole.None;}
    }
}
