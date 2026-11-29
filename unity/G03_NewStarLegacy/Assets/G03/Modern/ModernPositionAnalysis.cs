using System;
using System.Collections.Generic;

namespace G03.Modern
{
    // A detached decision-time sample. Distances describe straight ground corridors,
    // not success probabilities or a prediction of a curved/lifted flight.
    [Serializable]
    public sealed class ModernPositionAnalysis
    {
        public string scenarioId="",scenarioName="",outcome="";
        public int sequence,position,finish;
        public bool pass,passAvailable,defender1Active,defender2Active,resolved,goal;
        public double ballX,ballZ,playerX,playerZ,mateX,mateZ,defender1X,defender1Z,defender2X,defender2Z,keeperX,keeperZ,targetX,targetZ;
        public double passClearance,chosenClearance,keeperSeparationDegrees,power,contactX,contactY;
        public ModernPositionAnalysis Copy(){return (ModernPositionAnalysis)MemberwiseClone();}
        public string ActionLabel=>pass?"PAS":finish==(int)FootballFinish.Header?"KAFA":finish==(int)FootballFinish.Volley?"GELİŞİNE":finish==(int)FootballFinish.Chip?"AŞIRTMA":"ŞUT";
        public bool PassCorridorBlocked=>passAvailable&&passClearance<=.065;
        public bool ChosenCorridorBlocked=>chosenClearance<=.065;
        public string PassObservation=>!passAvailable?"Bu vuruşta pas seçeneği açık değildi.":PassCorridorBlocked?"Efe'ye düz yerden pas yolunda rakip vardı.":passClearance<.12?"Efe'nin düz pas koridoruna rakip yakındı.":"Efe'ye düz pas koridorunda o anda rakip yoktu.";
        public string Recommendation
        {
            get
            {
                if(goal)return "Gol oldu. Aynı kararı değerlendirirken rakiplerin vuruş anındaki konumunu izle.";
                if(pass&&ChosenCorridorBlocked)return "Seçtiğin düz pas çizgisi kapalıydı. Kontrolü yana alarak koridor açmayı dene.";
                if(!pass&&ChosenCorridorBlocked&&passAvailable&&!PassCorridorBlocked)return "Şut çizgisinde rakip varken Efe'nin pas koridorunda rakip yoktu. Önce pası değerlendirebilirdin.";
                if(!pass&&ChosenCorridorBlocked)return "Düz şut çizgisinde rakip vardı. Vuruştan önce açıyı değiştir veya yüksekliği değerlendir.";
                if(!pass&&keeperSeparationDegrees<5)return "Seçtiğin hedef, kalecinin vuruş anındaki yönüne yakındı. Farklı köşeyi değerlendirebilirsin.";
                if(pass)return "Pas anında koşu hedefi ve topun temasını birlikte değerlendir. Açık koridor, pasın tamamlanacağı garantisi değildir.";
                return "Düz koridor açıktı. Sonucu temas, yükseklik, falso ve sonradan hareket eden rakiplerle birlikte değerlendir.";
            }
        }
        public string ShortObservation=>ChosenCorridorBlocked?"Seçtiğin düz koridorda rakip vardı.":!pass&&keeperSeparationDegrees<5?"Hedefin kalecinin yönüne yakındı.":passAvailable&&!PassCorridorBlocked?"Efe'nin düz pas koridorunda rakip yoktu.":"Vuruş anındaki hedef ve rakip konumları kaydedildi.";
        public static bool Valid(ModernPositionAnalysis a)
        {
            if(a==null||String.IsNullOrEmpty(a.scenarioId)||a.scenarioId.Length>80||a.scenarioName==null||a.scenarioName.Length>120||a.outcome==null||a.outcome.Length>200||a.sequence<0||a.sequence>=8||a.position<0||a.position>1||a.finish<0||a.finish>3)return false;
            foreach(double n in new[]{a.ballX,a.ballZ,a.playerX,a.playerZ,a.mateX,a.mateZ,a.defender1X,a.defender1Z,a.defender2X,a.defender2Z,a.keeperX,a.keeperZ})if(!In(n,-3,3))return false;
            return In(a.targetX,-100,100)&&In(a.targetZ,-3,3)&&In(a.passClearance,0,10)&&In(a.chosenClearance,0,10)&&In(a.keeperSeparationDegrees,0,180)&&In(a.power,0,1)&&In(a.contactX,-1,1)&&In(a.contactY,-1,1)&&a.contactX*a.contactX+a.contactY*a.contactY<=1.000001;
        }
        public static bool ValidArray(ModernPositionAnalysis[] values)
        {
            if(values==null)return true; // Old careers do not contain decision samples.
            if(values.Length>8)return false;
            for(int i=0;i<values.Length;i++)if(!Valid(values[i])||values[i].sequence!=i)return false;
            return true;
        }
        public static ModernPositionAnalysis[] Copies(ModernPositionAnalysis[] values)
        {if(values==null)return null;var result=new ModernPositionAnalysis[values.Length];for(int i=0;i<result.Length;i++)result[i]=values[i]?.Copy();return result;}
        private static bool In(double n,double a,double b){return !Double.IsNaN(n)&&!Double.IsInfinity(n)&&n>=a&&n<=b;}
        public static double CorridorClearance(double x,double z,double tx,double tz,double d1x,double d1z,bool active1,double d2x,double d2z,bool active2)
        {
            double a=active1?SegmentDistance(x,z,tx,tz,d1x,d1z):10,b=active2?SegmentDistance(x,z,tx,tz,d2x,d2z):10;
            return Math.Min(a,b);
        }
        private static double SegmentDistance(double x,double z,double tx,double tz,double px,double pz)
        {
            double dx=tx-x,dz=tz-z,length=dx*dx+dz*dz;
            if(length<1e-12)return 10;
            double t=((px-x)*dx+(pz-z)*dz)/length;
            if(t<=0||t>=1)return 10; // An opponent behind the ball/recipient does not occupy this lane.
            return Math.Min(10,Math.Sqrt(Math.Pow(px-x-dx*t,2)+Math.Pow(pz-z-dz*t,2)));
        }
        public static double SeparationDegrees(double x,double z,double tx,double tz,double kx,double kz)
        {
            double a=Math.Atan2(tx-x,tz-z),b=Math.Atan2(kx-x,kz-z),delta=Math.Abs(a-b);
            if(delta>Math.PI)delta=2*Math.PI-delta;
            return delta*180/Math.PI;
        }
    }
    public sealed partial class ModernRecord
    {
        public int positionAnalysisVersion;
        public ModernPositionAnalysis[] positionAnalyses;
    }
    public sealed partial class ModernMatch
    {
        private readonly List<ModernPositionAnalysis> positionAnalyses=new List<ModernPositionAnalysis>(8);
        public ModernPositionAnalysis[] PositionAnalyses=>ModernPositionAnalysis.Copies(positionAnalyses.ToArray());
        public ModernPositionAnalysis LastPositionAnalysis=>positionAnalyses.Count==0?null:positionAnalyses[positionAnalyses.Count-1].Copy();
        private void CapturePositionAnalysis()
        {
            if(positionAnalyses.Count>=8)return;
            var a=new ModernPositionAnalysis{scenarioId=ScenarioId,scenarioName=ScenarioName,sequence=positionAnalyses.Count,position=Position,finish=(int)SelectedFinish,
                pass=launchedPass,passAvailable=!firstTimeStrike&&ScenarioId!="set-penalty"&&(!PassCompleted||IsChainAttack&&ChainPasses<2),
                ballX=LaunchX,ballZ=LaunchZ,playerX=PlayerX,playerZ=PlayerZ,mateX=TeammateX,mateZ=TeammateZ,
                defender1X=Defender1X,defender1Z=Defender1Z,defender2X=Defender2X,defender2Z=Defender2Z,defender1Active=Defender1Active,defender2Active=Defender2Active,
                keeperX=KeeperX,keeperZ=KeeperZ,targetX=TargetX,targetZ=TargetZ,power=Power,contactX=ContactX,contactY=ContactY};
            a.passClearance=ModernPositionAnalysis.CorridorClearance(a.ballX,a.ballZ,a.mateX,a.mateZ,a.defender1X,a.defender1Z,a.defender1Active,a.defender2X,a.defender2Z,a.defender2Active);
            a.chosenClearance=ModernPositionAnalysis.CorridorClearance(a.ballX,a.ballZ,a.targetX,a.targetZ,a.defender1X,a.defender1Z,a.defender1Active,a.defender2X,a.defender2Z,a.defender2Active);
            a.keeperSeparationDegrees=ModernPositionAnalysis.SeparationDegrees(a.ballX,a.ballZ,a.targetX,a.targetZ,a.keeperX,a.keeperZ);
            if(ModernPositionAnalysis.Valid(a))positionAnalyses.Add(a);
        }
        private void CompletePositionAnalysis(string reason)
        {
            if(positionAnalyses.Count==0)return;var a=positionAnalyses[positionAnalyses.Count-1];
            if(a.resolved||a.position!=Position)return;
            a.resolved=true;a.outcome=reason??"";a.goal=a.outcome.StartsWith("GOOOL",StringComparison.Ordinal);
        }
        private void RestorePositionAnalyses(ModernRecord r,bool restarted)
        {
            positionAnalyses.Clear();if(r.positionAnalysisVersion!=1||r.positionAnalyses==null)return;
            foreach(var a in r.positionAnalyses)
            {
                if(restarted&&a.position==Position)continue;
                var copy=a.Copy();copy.sequence=positionAnalyses.Count;positionAnalyses.Add(copy);
            }
        }
    }
}
