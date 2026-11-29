using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    public static class G03PositionAnalysisChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static void Check(bool ok,string message){if(!ok)throw new Exception("Position analysis: "+message);checks.Add(message);}
        private static ModernMatch Fixture(string id="open-play")
        {
            var m=new ModernMatch();Check(m.StartFixture(new ScenarioFixture{Id=id,Seed=7,Weather=WeatherKind.Rain}),"Legal fixture starts "+id);
            m.Advance(1.6);Check(m.FirstTouch(0),"Actual first control "+id);m.Advance(.16);return m;
        }
        private static void Commit(ModernMatch m,bool pass=false)
        {
            if(pass)Check(m.SelectPass(true),"Actual pass option selected");
            double target=pass?m.TeammateX:.39,depth=m.AimDepth,pullY=.22;
            double pullX=(m.BallX-target)*pullY*(1-m.BallZ)/(1.35*Math.Max(.1,depth-m.BallZ));
            Check(m.Fire(pullX,pullY)&&m.Strike(.1,.25),"Legal input commits actual "+(pass?"pass":"shot"));
        }
        private static void Finish(ModernMatch m)
        {
            for(int i=0;i<2400&&m.Phase!=ModernPhase.Result;i++)
            {
                if(m.Phase==ModernPhase.Aim&&!m.Controlling&&!m.Dribbling)Commit(m);
                m.Advance(ModernMatch.Step);
            }
            Check(m.Phase==ModernPhase.Result,"Real simulation reaches its own result");
        }
        public static string[] RunRules()
        {
            checks.Clear();
            double clear=ModernPositionAnalysis.CorridorClearance(0,0,0,1,0,.5,true,.5,.5,false);
            Check(clear==0,"Opponent physically on segment blocks ground corridor");
            Check(ModernPositionAnalysis.CorridorClearance(0,0,0,1,0,-.1,true,0,1.1,true)==10,"Opponents behind ball or beyond recipient do not occupy segment");
            Check(Math.Abs(ModernPositionAnalysis.CorridorClearance(0,0,0,1,.2,.5,true,0,.5,false)-.2)<1e-12,"Disabled opponent excluded and measured lateral distance retained");
            Check(Math.Abs(ModernPositionAnalysis.CorridorClearance(0,0,0,1,.01,.5,false,.3,.5,true)-.3)<1e-12,"Second opponent participates independently");
            Check(ModernPositionAnalysis.SeparationDegrees(0,0,0,1,0,.8)==0&&ModernPositionAnalysis.SeparationDegrees(0,0,.5,1,-.5,1)>50,"Keeper angular separation uses observed direction");
            var m=Fixture();Check(m.PositionAnalyses.Length==0,"No invented analysis before first release");
            double ballX=m.BallX,ballZ=m.BallZ,mateX=m.TeammateX,defX=m.Defender1X,keeperX=m.KeeperX;Commit(m);
            var a=m.LastPositionAnalysis;
            Check(a!=null&&a.ballX==ballX&&a.ballZ==ballZ&&a.mateX==mateX&&a.defender1X==defX&&a.keeperX==keeperX,"Sample copies actual release geometry rather than end-of-flight geometry");
            Check(a.power==m.Power&&a.contactX==m.ContactX&&a.contactY==m.ContactY&&!a.pass&&!a.resolved,"Committed contact and chosen action sampled before outcome");
            a.mateX=99;a.outcome="tamper";Check(m.LastPositionAnalysis.mateX==mateX&&m.LastPositionAnalysis.outcome!="tamper","Public last sample is detached");
            var samples=m.PositionAnalyses;samples[0].targetX=99;Check(m.LastPositionAnalysis.targetX!=99,"Public sample array contains detached elements");
            var transient=m.Capture();Check(ModernMatch.Valid(transient),"Decision record validates during flight");
            var restarted=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(transient)));
            Check(restarted.Phase==ModernPhase.Receive&&restarted.PositionAnalyses.Length==0,"Restarted opportunity drops its obsolete transient geometry");
            Finish(m);a=m.LastPositionAnalysis;
            Check(a.resolved&&a.outcome==m.Result&&ModernPositionAnalysis.Valid(a),"Outcome attaches to actual selected action without resampling its geometry");
            Check(a.ballX==ballX&&a.mateX==mateX&&a.defender1X==defX,"Opponent movement does not rewrite decision geometry");
            var record=m.Capture();var restored=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(record)));
            Check(restored.LastPositionAnalysis.outcome==a.outcome&&restored.LastPositionAnalysis.mateX==mateX,"Resolved decision survives actual record JSON roundtrip");
            var bad=m.Capture();bad.positionAnalyses[0].keeperX=Double.NaN;Check(!ModernMatch.Valid(bad),"Nonfinite persisted geometry rejected");
            bad=m.Capture();bad.positionAnalyses[0].sequence=7;Check(!ModernMatch.Valid(bad),"Out-of-order persisted decision rejected");
            bad=m.Capture();bad.positionAnalysisVersion=9;Check(!ModernMatch.Valid(bad),"Unknown analysis schema rejected");
            var old=m.Capture();old.positionAnalysisVersion=0;old.positionAnalyses=null;Check(ModernMatch.Valid(old)&&ModernMatch.Restore(old).PositionAnalyses.Length==0,"Old record without analysis remains loadable");
            Check(m.Next()&&m.Phase==ModernPhase.Summary,"Fixture reaches actual summary");
            var result=ModernPresentationResult.Create(m,null,"ANTRENMAN");Check(ModernPresentationResult.Valid(result)&&result.positionAnalyses.Length>0,"Summary snapshot includes actual measured decisions");
            result=JsonUtility.FromJson<ModernPresentationResult>(JsonUtility.ToJson(result));Check(ModernPresentationResult.Valid(result)&&result.positionAnalyses[0].mateX==mateX,"Persisted phone-result copy retains immutable decision context");
            result.positionAnalyses=null;Check(ModernPresentationResult.Valid(result),"Old presentation result missing optional analysis still validates");
            int coins=m.Profile.coins,matches=m.Profile.matches,goals=m.Profile.goals;string before=JsonUtility.ToJson(m.Capture());
            var measured=m.LastPositionAnalysis;Check(measured.Recommendation.Length>20&&measured.ShortObservation.Length>20&&measured.PassObservation.Length>20,"Analysis explains the measured decision without executing another attempt");
            Check(before==JsonUtility.ToJson(m.Capture())&&m.Profile.coins==coins&&m.Profile.matches==matches&&m.Profile.goals==goals,"Repeated analysis reads never change rewards, career, or match");
            var penalty=Fixture("set-penalty");Commit(penalty);Check(!penalty.LastPositionAnalysis.passAvailable&&!penalty.LastPositionAnalysis.PassCorridorBlocked,"Penalty analysis never invents an unavailable pass option");
            var passMatch=Fixture("open-play");Commit(passMatch,true);Check(passMatch.LastPositionAnalysis.pass&&passMatch.LastPositionAnalysis.ActionLabel=="PAS","Actual pass action distinguished from shot");Finish(passMatch);Check(passMatch.LastPositionAnalysis.resolved,"Actual pass outcome resolves its captured decision");
            FullCareerMoments();
            return checks.ToArray();
        }
        private static void FullCareerMoments()
        {
            var career=new ModernMatch();Check(career.Start(),"Actual three-moment career starts");
            for(int moment=0;moment<2;moment++)
            {
                Check(career.Position==moment&&career.Phase==ModernPhase.Receive,"Career attack begins in legal moment "+moment);
                career.Advance(1.6);Check(career.FirstTouch(0),"Career control accepted in moment "+moment);career.Advance(.16);
                Commit(career);Finish(career);Check(career.LastPositionAnalysis.position==moment,"Decision retains actual attack moment "+moment);
                Check(career.Next(),"Career advances from actual attack result "+moment);
            }
            Check(career.Position==2&&career.Phase==ModernPhase.Defend,"Third career moment is defense rather than a third shot");
            string prior=JsonUtility.ToJson(new Samples{values=career.PositionAnalyses});int count=career.PositionAnalyses.Length;
            var original=career.PositionAnalyses;
            var restored=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(career.Capture())));
            var report=CompareSamples(original,restored.PositionAnalyses);report.beforePhase=career.Phase.ToString();report.afterPhase=restored.Phase.ToString();report.beforePosition=career.Position;report.afterPosition=restored.Position;
            string output=Path.GetFullPath(Path.Combine(Application.dataPath,"../Tools/ClarityReplayQA"));Directory.CreateDirectory(output);File.WriteAllText(Path.Combine(output,"position-analysis-roundtrip.json"),JsonUtility.ToJson(report,true));
            Check(restored.Position==2&&restored.Phase==ModernPhase.Defend&&report.equal,"Both attack samples survive persistence into actual defense moment");
            career.Advance(1.65);Check(career.DefendDirectional(career.DefenseDirectionX*.12,career.DefenseDirectionY*.12),"Actual third-moment defensive action resolves");
            Check(career.PositionAnalyses.Length==count&&JsonUtility.ToJson(new Samples{values=career.PositionAnalyses})==prior,"Defense does not invent a launch sample or rewrite the previous shot outcome");
            Check(career.Next()&&career.Phase==ModernPhase.Summary&&career.Position==3,"Three real moments reach career summary");
            var result=ModernPresentationResult.Create(career,null,"LİG");Check(ModernPresentationResult.Valid(result)&&JsonUtility.ToJson(new Samples{values=result.positionAnalyses})==prior,"Career summary retains both actual attack decisions after defense");
            career.LastPresentationResult=result;Check(career.Finish(),"Career result commits its actual reward once");int coins=career.Profile.coins;
            restored=ModernMatch.Restore(JsonUtility.FromJson<ModernRecord>(JsonUtility.ToJson(career.Capture())));
            Check(restored.Phase==ModernPhase.Home&&restored.LastPresentationResult!=null&&CompareSamples(original,restored.LastPresentationResult.positionAnalyses).equal&&restored.Profile.coins==coins,"Finished career reload keeps prior decision snapshots without granting another reward");
            Check(!restored.Finish()&&restored.Profile.coins==coins,"Reading finished analysis cannot recommit the league reward");
        }
        [Serializable] private sealed class Samples{public ModernPositionAnalysis[] values;}
        [Serializable] private sealed class RoundtripReport
        {
            public bool equal=true,jsonTextEqual;public double maxNumericDelta;public int beforePosition,afterPosition,comparedFields;
            public string beforePhase,afterPhase;public string[] differences;public ModernPositionAnalysis[] before,after;
        }
        private static RoundtripReport CompareSamples(ModernPositionAnalysis[] expected,ModernPositionAnalysis[] actual)
        {
            var result=new RoundtripReport{before=expected,after=actual,jsonTextEqual=JsonUtility.ToJson(new Samples{values=expected})==JsonUtility.ToJson(new Samples{values=actual})};
            var differences=new List<string>();
            if(expected==null||actual==null||expected.Length!=actual.Length){result.equal=false;differences.Add("Sample count/null differs");}
            else for(int i=0;i<expected.Length;i++)
            {
                if(expected[i]==null||actual[i]==null){result.equal=false;differences.Add("Null sample "+i);continue;}
                foreach(var field in typeof(ModernPositionAnalysis).GetFields(BindingFlags.Public|BindingFlags.Instance))
                {
                    object a=field.GetValue(expected[i]),b=field.GetValue(actual[i]);result.comparedFields++;
                    if(field.FieldType==typeof(double))
                    {
                        double x=(double)a,y=(double)b,delta=Math.Abs(x-y);result.maxNumericDelta=Math.Max(result.maxNumericDelta,delta);
                        if(x!=y)differences.Add(i+"."+field.Name+": "+x.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" -> "+y.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+" (delta "+delta.ToString("R",System.Globalization.CultureInfo.InvariantCulture)+")");
                        if(Double.IsNaN(delta)||delta>1e-10)result.equal=false;
                    }
                    else if(!System.Object.Equals(a,b)){result.equal=false;differences.Add(i+"."+field.Name+": "+a+" -> "+b);}
                }
            }
            result.differences=differences.ToArray();return result;
        }
        public static string[] Run(ModernApplication app)
        {
            RunRules();var m=Fixture();Commit(m);Finish(m);m.Next();app.SetFixture(m);app.OpenPositionAnalysis();
            Check(app.DisplayedPositionAnalysis!=null&&G03ClubChecks.HasText(app,"POZİSYON ANALİZİ"),"Summary opens actual analysis modal");
            Check(G03ClubChecks.HasTextContaining(app,"Düz koridorlar")&&G03ClubChecks.HasTextContaining(app,"uçuş tahmini değildir"),"Diagram explicitly distinguishes decision geometry from flight prediction");
            Check(app.GetComponentsInChildren<ModernAnalysisDiagram>(true).Length==1,"Analysis contains the actual tactical drawing");
            string before=JsonUtility.ToJson(m.Capture());G03ClubChecks.Click(app,"GERİ DÖN");
            Check(m.Phase==ModernPhase.Summary&&before==JsonUtility.ToJson(m.Capture()),"Actual analysis close button preserves summary and career transaction");
            var saved=ModernPresentationResult.Create(m,null,"ANTRENMAN");var home=new ModernMatch();home.LastPresentationResult=saved;app.SetFixture(home,"Telefon");app.OpenPositionAnalysis();
            Check(app.DisplayedPositionAnalysis!=null&&app.DisplayedPositionAnalysis.outcome==saved.positionAnalyses[saved.positionAnalyses.Length-1].outcome,"Phone analysis opens persisted previous result rather than next fixture geometry");
            G03ClubChecks.Click(app,"GERİ DÖN");return checks.ToArray();
        }
    }
}
