// Six repeatable lessons use real run rules without persistent rewards.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetroDrift
{
    public enum MetroLesson { Jump, Duck, Grind, WallRide, Manual, Chain }
    public readonly struct MetroTrainingLesson
    {
        public readonly MetroLesson Id;
        public readonly string Title, Instruction;
        public MetroTrainingLesson(MetroLesson id, string title, string instruction)
        { Id=id;Title=title;Instruction=instruction; }
    }
    public static class MetroTrainingCatalog
    {
        public const int Count = 6;
        static readonly MetroTrainingLesson[] lessons = {
            new MetroTrainingLesson(MetroLesson.Jump,"ZIPLAMA","Bariyer yaklaşınca yukarı kaydır."),
            new MetroTrainingLesson(MetroLesson.Duck,"EĞİLME","Alçak tünelden önce aşağı kaydır."),
            new MetroTrainingLesson(MetroLesson.Grind,"GRIND","Raya yaklaşırken zıpla, üzerine in ve sonundan temiz ayrıl."),
            new MetroTrainingLesson(MetroLesson.WallRide,"DUVAR SÜRÜŞÜ","İşaretli duvara zıplayarak yaklaş, sonra temiz in."),
            new MetroTrainingLesson(MetroLesson.Manual,"MANUAL","Raydan temiz indikten sonra basılı tut; en az3m sonra bırak."),
            new MetroTrainingLesson(MetroLesson.Chain,"AKIŞ ZİNCİRİ","Eğil → işaretli duvara zıpla → inişte manual → bariyeri atla.")
        };
        public static MetroTrainingLesson At(int index)
        { if(index<0||index>=Count)throw new ArgumentOutOfRangeException(nameof(index));return lessons[index]; }
        public static int Index(MetroRunDefinition definition)
        {
            if(definition==null||definition.Mode!=MetroMode.Training)return -1;
            for(int i=0;i<Count;i++)if(definition.Id=="training-v1-"+i)return i;
            return -1;
        }
        public static MetroRunDefinition Create(MetroRoute route,int index)
        {
            var lesson=At(index);if(!route)throw new ArgumentNullException(nameof(route));
            var items=new List<RouteItem>();
            void Add(ItemKind kind,int lane,float z,float height=0,float length=0)
            {
                RouteItem item;
                int template=route.items.FindIndex(source=>source.kind==kind);
                if(kind==ItemKind.WallRide||kind==ItemKind.GrindRail)
                    item=new RouteItem{kind=kind,lane=lane,z=z,height=height,length=length};
                else
                {
                    if(template<0)throw new InvalidOperationException("Saved training template missing: "+kind);
                    item=route.items[template].Copy();item.lane=lane;item.z=z;
                }
                item.templateIndex=template;item.instanceId=910000+(index+1)*100+items.Count+1;
                item.collected=item.passed=item.hit=item.grindUsed=item.wallRideUsed=false;items.Add(item);
            }
            switch(lesson.Id)
            {
                case MetroLesson.Jump:Add(ItemKind.Barrier,0,38);break;
                case MetroLesson.Duck:Add(ItemKind.Tunnel,0,32);break;
                case MetroLesson.Grind:
                case MetroLesson.Manual:Add(ItemKind.GrindRail,0,32,.55f,18);break;
                case MetroLesson.WallRide:Add(ItemKind.WallRide,1,32,.8f,22);break;
                case MetroLesson.Chain:
                    Add(ItemKind.Tunnel,1,28);Add(ItemKind.WallRide,1,38,.8f,14);Add(ItemKind.Barrier,1,76);break;
            }
            items.Sort((a,b)=>a.z.CompareTo(b.z));
            return new MetroRunDefinition("training-v1-"+index,lesson.Title,MetroMode.Training,-1,0,
                108,0,items.ToArray(),Array.Empty<float>());
        }
        // Evaluate after Step, never from raw Land/TrickLanded events: those can be
        // followed by another collision within the same simulation step.
        public static bool Succeeded(MetroRun run,int index)
        {
            if(run==null||run.Mode!=MetroMode.Training||Index(run.Definition)!=index||
                run.Phase!=RunPhase.Result||run.EndReason!=MetroEndReason.Completed||run.ShieldBlocks!=0)return false;
            switch(At(index).Id)
            {
                case MetroLesson.Jump:return run.Jumps>0&&run.HazardClears>0&&run.Tricks>0;
                case MetroLesson.Duck:return run.Ducks>0&&run.HazardClears>0;
                case MetroLesson.Grind:return run.CleanGrindLandings>0;
                case MetroLesson.WallRide:return run.CleanWallRideLandings>0;
                case MetroLesson.Manual:return run.CleanGrindLandings>0&&run.CleanManuals>0;
                case MetroLesson.Chain:return run.Ducks>0&&run.CleanWallRideLandings>0&&run.CleanManuals>0&&run.HazardClears>=2;
                default:return false;
            }
        }
        public static string Feedback(MetroRun run,int index)
        {
            if(Succeeded(run,index))return "TEMİZ TAMAMLADIN · Bir kez daha dene veya sonraki harekete geç.";
            if(run!=null&&run.EndReason==MetroEndReason.Collision)return run.Reason;
            if(run!=null&&run.EndReason==MetroEndReason.Abandoned)return "Ders yarıda kaldı. Aynı parkuru hemen tekrar deneyebilirsin.";
            switch(At(index).Id)
            {
                case MetroLesson.Jump:return "Bariyeri aynı şeritte zıplayarak geç ve temiz in.";
                case MetroLesson.Duck:return "Tüneli aynı şeritte eğilerek geç.";
                case MetroLesson.Grind:return "Rayın üzerine havadan in; en az3m sürüp yere temiz in.";
                case MetroLesson.WallRide:return "İşaretli duvarı havadan yakala; en az3m sürüp temiz in.";
                case MetroLesson.Manual:return "Raydan temiz inişten sonraki kısa pencerede tut;3m sürünce bırak.";
                default:return "Tünel, duvar, manual ve bariyeri aynı koşuda temiz tamamla.";
            }
        }
        // One contextual instruction at a time. No auto input, hidden invulnerability
        // or persistent progression is granted to make a lesson look successful.
        public static string Cue(MetroRun run,int index)
        {
            if(run==null)return At(index).Instruction;
            var lesson=At(index).Id;
            if(lesson==MetroLesson.Manual)
            {
                if(run.Manualing)return run.CurrentManualDistance>=3?"BIRAK · MANUAL TAMAMLANSIN":"BASILI TUT · DENGENİ KORU";
                if(run.ManualAvailable)return "ŞİMDİ BASILI TUT";
                if(run.CleanManuals>0)return "TEMİZ MANUAL · BİTİŞE SÜR";
                return run.Grinding?"RAYIN SONUNDAN TEMİZ İN":"RAYA ZIPLA · ÜZERİNE İN";
            }
            if(lesson==MetroLesson.Chain)
            {
                if(run.Distance<33)return "İŞARETLİ TÜNELDEN ÖNCE AŞAĞI KAYDIR";
                if(run.WallRiding)return "DUVARDA KAL · SONUNDAN TEMİZ İN";
                if(run.Manualing)return run.CurrentManualDistance>=3?"MANUALİ BIRAK":"BASILI TUT · DENGE";
                if(run.ManualAvailable&&run.CleanManuals==0)return "TEMİZ İNDİN · ŞİMDİ BASILI TUT";
                if(run.CleanManuals>0&&run.Distance<77)return "BARİYER YAKLAŞINCA YUKARI KAYDIR";
                return run.CleanWallRideLandings==0?"İŞARETLİ DUVARA ZIPLAYARAK YAKLAŞ":"BİTİŞE TEMİZ SÜR";
            }
            return At(index).Instruction;
        }
    }
}
