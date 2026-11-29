using System;
using System.Collections.Generic;

namespace G03.Modern
{
    // Actual sampled action data in normalized pitch coordinates. No random grading or renderer dependency.
    [Serializable]
    public sealed class ModernCoachAttempt
    {
        public string scenarioId="",outcome="",feedback="";
        public double touchTimingError,targetError,heightError,supportDistance,contactX,contactY;
        public int sequence,position;
        public bool pass,goal,weakFoot,resolved;
        public ModernCoachAttempt Copy(){return (ModernCoachAttempt)MemberwiseClone();}
        public static bool Valid(ModernCoachAttempt a)
        {
            return a!=null&&ModernScenarioCatalog.Find(a.scenarioId,1)!=null&&a.sequence>=0&&a.sequence<8&&a.position>=0&&a.position<2&&
                a.outcome!=null&&a.outcome.Length<=200&&a.feedback!=null&&a.feedback.Length<=200&&
                In(a.touchTimingError,-3,15)&&In(a.targetError,0,100)&&In(a.heightError,0,10)&&In(a.supportDistance,0,5)&&
                In(a.contactX,-1,1)&&In(a.contactY,-1,1)&&a.contactX*a.contactX+a.contactY*a.contactY<=1.000001;
        }
        private static bool In(double n,double a,double b){return !Double.IsNaN(n)&&!Double.IsInfinity(n)&&n>=a&&n<=b;}
    }
    public sealed partial class ModernRecord
    {
        public int expansionActionVersion,contextHomeGoals,chainPasses;
        public ModernCoachAttempt[] coachAttempts;
    }
    public sealed partial class ModernMatch
    {
        private readonly List<ModernCoachAttempt> coachAttempts=new List<ModernCoachAttempt>();
        private double touchTimingError,dribbleElapsed,dribbleStartX,dribbleStartZ,dribbleEndX,dribbleEndZ;
        private bool dribbleUsed,dribbleWon;
        public int ContextHomeGoals {get;private set;}
        public int TeamHomeScore {get{return Goals+ContextHomeGoals;}}
        public bool IsExpansion {get{return ModernScenarioCatalog.IsExpansion(ScenarioId);}}
        public bool IsChainAttack {get{return ScenarioId=="chain-attack";}}
        public bool IsStationarySetPiece {get{return ScenarioId=="set-free-kick"||ScenarioId=="set-penalty";}}
        public int ChainPasses {get;private set;}
        public int ChainStage {get{return ChainPasses;}}
        public bool Dribbling {get;private set;}
        public int DribbleSide {get;private set;}
        public bool DribbleSuccess {get{return dribbleUsed&&!Dribbling&&dribbleWon;}}
        public double DribbleProgress {get{return Clamp(dribbleElapsed/.58,0,1);}}
        public bool CanDribble {get{return IsExpansion&&(ScenarioId=="duel-dribble"||IsChainAttack)&&
            Phase==ModernPhase.Aim&&!Paused&&!Controlling&&!Dribbling&&!dribbleUsed&&!PassSelected;}}
        // The same height is consumed by the real blocking calculation and the stadium presentation.
        public double WallJumpHeight {get{return ScenarioId=="set-free-kick"&&(Phase==ModernPhase.Kick||Phase==ModernPhase.Flight)?
            Math.Max(0,Math.Sin(Math.Min(1,(Phase==ModernPhase.Kick?Time:Time+.30)/.8)*Math.PI))*.055:0;}}
        public ModernCoachAttempt[] CoachAttempts {get {var a=new ModernCoachAttempt[coachAttempts.Count];for(int i=0;i<a.Length;i++)a[i]=coachAttempts[i].Copy();return a;}}
        public ModernCoachAttempt LastAttempt {get{return coachAttempts.Count==0?null:coachAttempts[coachAttempts.Count-1].Copy();}}
        public string CoachFeedback {get{return coachAttempts.Count==0?"Bir vuruş yap; zamanlama, temas ve hedef sapmasını birlikte inceleyelim.":coachAttempts[coachAttempts.Count-1].feedback;}}

        private bool PrepareStationaryBall()
        {
            // These are dead balls: a setup swipe must never reposition the awarded kick.
            touchTimingError=0;TouchQuality=TouchEscapeQuality=1;
            finish=FootballFinish.Ground;firstTimeStrike=false;
            BallX=controlStartX=controlEndX=ReceiveX;BallZ=controlStartZ=controlEndZ=ReceiveZ;
            BallHeight=controlStartHeight=0;controlElapsed=.14;
            Phase=ModernPhase.Aim;Time=accumulator=0;Result="TOP SABİT · Hedefi seç, çek ve bırak.";return true;
        }
        private void ResetExpansionMatch(){coachAttempts.Clear();positionAnalyses.Clear();ContextHomeGoals=0;}
        private void ResetExpansionOpportunity()
        {
            dribbleElapsed=0;dribbleUsed=dribbleWon=Dribbling=false;DribbleSide=0;ChainPasses=0;touchTimingError=0;
        }
        public bool Dribble(int side)
        {
            if(!CanDribble||(side!=-1&&side!=1))return false;
            dribbleUsed=true;Dribbling=true;DribbleSide=side;dribbleElapsed=0;
            dribbleStartX=BallX;dribbleStartZ=BallZ;
            dribbleEndX=Clamp(BallX+side*.24,-.82,.82);dribbleEndZ=Math.Min(.76,BallZ+.17);
            // The defender's currently visible body position decides which side is occupied.
            // A second defender can close the exit even if the first was beaten.
            double nearestX=Defender1Active?Defender1X:Defender2X;
            double nearestZ=Defender1Active?Defender1Z:Defender2Z;
            if(Defender2Active&&(!Defender1Active||Distance(BallX,BallZ,Defender2X,Defender2Z)<Distance(BallX,BallZ,nearestX,nearestZ)))
            {nearestX=Defender2X;nearestZ=Defender2Z;}
            bool pressure=Distance(BallX,BallZ,nearestX,nearestZ)<.39;
            int occupied=nearestX>=BallX?1:-1;
            double exit=RunClearance(dribbleEndX,dribbleEndZ);
            dribbleWon=(!pressure||side!=occupied)&&exit>.115;
            Result="VÜCUT ÇALIMI · "+(side<0?"SOLA":"SAĞA");return true;
        }
        private static double Distance(double x,double z,double a,double b){return Math.Sqrt((x-a)*(x-a)+(z-b)*(z-b));}
        private void AdvanceDribble()
        {
            double oldX=BallX,oldZ=BallZ;
            dribbleElapsed=Math.Min(.58,dribbleElapsed+Step);
            double f=DribbleProgress;f=f*f*(3-2*f);
            BallX=dribbleStartX+(dribbleEndX-dribbleStartX)*f;
            BallZ=dribbleStartZ+(dribbleEndZ-dribbleStartZ)*f;
            BallHeight=Math.Sin(DribbleProgress*Math.PI)*.008;
            double hit=0;
            if(!dribbleWon&&((Defender1Active&&Swept(oldX-oldDefender1X,oldZ-oldDefender1Z,BallX-Defender1X,BallZ-Defender1Z,.085,out hit))||
                (Defender2Active&&Swept(oldX-oldDefender2X,oldZ-oldDefender2Z,BallX-Defender2X,BallZ-Defender2Z,.085,out hit))))
            {
                // Stop at the actual swept tackle contact, never carry the ball through the defender.
                BallX=oldX+(BallX-oldX)*hit;BallZ=oldZ+(BallZ-oldZ)*hit;BallHeight=0;Dribbling=false;
                Resolve("TOP KAYBI! Rakibin kapattığı tarafa sürdün.");return;
            }
            if(dribbleElapsed>=.58-1e-10)
            {
                Dribbling=false;BallHeight=0;
                if(!dribbleWon){Resolve("TOP KAYBI! Rakibin kapattığı tarafa sürdün.");return;}
                // A beaten defender remains physically behind; no teleported goal or automatic success.
                TouchEscapeQuality=Math.Max(TouchEscapeQuality,.85);Time=0;
                Result="RAKİBİ GEÇTİN! Pas veya bitiriş senin kararın.";
            }
        }
        private void ExpansionPlayerTarget(ref double x,ref double z)
        {
            // Prepare beside the awarded dead ball. Only the player changes position; the kick spot
            // remains fixed. Contact/Kick retain the normal bounded approach into the actual strike.
            if(IsStationarySetPiece&&(Phase==ModernPhase.Receive||Phase==ModernPhase.Aim))
            {x=ReceiveX+(Profile.strongFoot==1?.10:-.10);z=ReceiveZ-.11;}
            if(Dribbling){x=BallX;z=BallZ-.055;}
        }
        private void ExpansionDefenderTarget(ref double x,ref double z,double baseX,double baseZ)
        {
            if(ScenarioId=="set-free-kick")
            {x=baseX+Math.Sin(MotionTime*1.8)*.065;z=baseZ;}
            else if(ScenarioId=="duel-dribble"&&(Phase==ModernPhase.Receive||Phase==ModernPhase.Aim))
            {
                // Visible weight shifts before the choice; held while the dribble is executed.
                if(!dribbleUsed){x=baseX+Math.Sin(MotionTime*1.25)*.055;z=baseZ;}
                else {x=baseX;z=baseZ;}
            }
        }
        private void CompleteChainReturn()
        {
            // Every return opens a fresh controllable decision, up to two completed passes.
            // Efe runs into the opposite supporting lane instead of disappearing/resetting the attack.
            teammateBaseX=Clamp(BallX+(BallX>=0?-.36:.36),-.70,.70);
            teammateBaseZ=Math.Min(.82,BallZ+.20);
            Result=ChainPasses<2?"AKAN HÜCUM · Yeniden pas, çalım veya bitiriş seç.":"SON BOŞLUK · İki pas tamam; şimdi bitir!";
        }
        private void CaptureCoachAttempt()
        {
            CapturePositionAnalysis();
            if(!IsExpansion&&!(Profile.expansionEnabled&&!IsFixture))return;
            if(coachAttempts.Count>=8)return;
            var a=new ModernCoachAttempt{scenarioId=ScenarioId,sequence=coachAttempts.Count,position=Position,
                touchTimingError=touchTimingError,contactX=ContactX,contactY=ContactY,pass=launchedPass,
                targetError=0,heightError=0,supportDistance=Distance(BallX,BallZ,PlayerX,PlayerZ+.055),weakFoot=UsingWeakFoot,
                feedback="Vuruş uçuşta; sonucu bekle."};
            coachAttempts.Add(a);
        }
        private void CompleteCoachAttempt(string result)
        {
            CompletePositionAnalysis(result);
            if(coachAttempts.Count==0)return;
            var a=coachAttempts[coachAttempts.Count-1];if(a.resolved)return;
            a.resolved=true;a.outcome=result;a.goal=result.StartsWith("GOOOL",StringComparison.Ordinal);
            a.targetError=Clamp(a.pass?Distance(BallX,BallZ,TeammateX,TeammateZ):Math.Abs(BallX-TargetX),0,100);
            a.heightError=Clamp(Math.Max(0,BallHeight-(a.pass?.15:GoalHeight)),0,10);
            if(a.goal)a.feedback="İSABETLİ BİTİRİŞ · Temas ve hedef seçimin gole dönüştü.";
            else if(a.pass&&result.StartsWith("PAS TAMAM",StringComparison.Ordinal))a.feedback="PAS TAMAM · Efe'nin koşu yolunu buldun.";
            else if(a.heightError>.015)a.feedback="TOP YÜKSELDİ · Daha merkezden temas et veya gücü azalt.";
            else if(result.Contains("BLOK")||result.Contains("KESİLDİ"))a.feedback="KORİDOR KAPALI · Rakibin dışından pas veya falso dene.";
            else if(Math.Abs(a.touchTimingError)>.35)a.feedback="İLK KONTROL GEÇ/ERKEN · Top yaklaşırken zamanlamanı düzelt.";
            else if(a.weakFoot)a.feedback="ZAYIF AYAK · Kontrolü baskın ayağına almayı dene.";
            else if(a.targetError>.13)a.feedback="HEDEF SAPTI · Falsoyu azalt veya hedefi eğime göre ayarla.";
            else a.feedback="KALECİ HAZIRDI · Uzak köşe veya farklı bir vuruş yüksekliği dene.";
        }
        private void CaptureExpansion(ModernRecord r)
        {r.expansionActionVersion=1;r.contextHomeGoals=ContextHomeGoals;r.chainPasses=IsChainAttack?ChainPasses:0;r.coachAttempts=CoachAttempts;r.positionAnalysisVersion=1;r.positionAnalyses=PositionAnalyses;}
        private static bool ValidExpansionRecord(ModernRecord r)
        {
            if(r.positionAnalysisVersion<0||r.positionAnalysisVersion>1||!ModernPositionAnalysis.ValidArray(r.positionAnalyses)||r.positionAnalysisVersion==0&&r.positionAnalyses!=null&&r.positionAnalyses.Length>0)return false;
            if(r.expansionActionVersion==0)return r.contextHomeGoals==0;
            if(r.expansionActionVersion!=1||r.contextHomeGoals<0||r.contextHomeGoals>1||r.contextHomeGoals>0&&(!r.profile.expansionEnabled||r.isFixture)||r.coachAttempts==null||r.coachAttempts.Length>8)return false;
            if(r.chainPasses<0||r.chainPasses>2||r.chainPasses>r.completedPasses||(r.scenarioId!="chain-attack"&&r.chainPasses!=0))return false;
            for(int i=0;i<r.coachAttempts.Length;i++)if(!ModernCoachAttempt.Valid(r.coachAttempts[i])||r.coachAttempts[i].sequence!=i)return false;
            return true;
        }
        private void RestoreExpansion(ModernRecord r)
        {
            ContextHomeGoals=r.contextHomeGoals;coachAttempts.Clear();
            bool restarted=Phase==ModernPhase.Receive;
            RestorePositionAnalyses(r,restarted);
            if(IsChainAttack)
            {
                // Restoring transient physics restarts this entire opportunity, so roll back only its
                // already counted passes. Completed earlier opportunities keep their genuine totals.
                if(restarted){CompletedPasses-=r.chainPasses;PassCompleted=false;ChainPasses=0;}
                else ChainPasses=r.chainPasses;
            }
            if(r.coachAttempts==null)return;
            foreach(var a in r.coachAttempts)
            {
                // Transient physics restores restart the opportunity. Do not retain its stale measurements.
                if(restarted&&a.position==Position)continue;
                var copy=a.Copy();copy.sequence=coachAttempts.Count;coachAttempts.Add(copy);
            }
        }
    }
}
