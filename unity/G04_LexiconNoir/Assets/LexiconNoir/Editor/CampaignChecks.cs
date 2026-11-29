using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    /// <summary>Resources-loaded data and deterministic campaign/session tests. No scene rebuild or player save.</summary>
    public static class CampaignChecks
    {
        [Serializable]sealed class Report
        {
            public bool success;
            public string editor,environment;
            public int assertions,cases,narratives,people,sessionPaths,defeatPools,wonLevels;
            public string[] checks,errors;
        }
        static readonly List<string> checks=new List<string>(),errors=new List<string>();
        static int assertions,sessionPaths,defeatPools,wonLevels;
        static void Expect(bool ok,string message){assertions++;if(!ok)throw new Exception("FAIL: "+message);}
        static void Reject<T>(Action action,string message)where T:Exception
        {
            bool rejected=false;
            try{action();}catch(Exception e){if(e is T)rejected=true;else throw;}
            Expect(rejected,message);
        }
        static string[] WrongIds(CaseDefinition c)=>c.suspects.Where(s=>s.id!=c.culpritId).Select(s=>s.id).ToArray();
        static CaseSession Lose(CaseDefinition c)
        {
            var s=new CaseSession(c);var wrong=WrongIds(c);
            Expect(s.Submit(wrong[0],"wrong-1")==GuessResult.Wrong,c.id+" first wrong");
            Expect(s.Submit(wrong[1],"wrong-2")==GuessResult.Defeat,c.id+" second wrong");
            Expect(s.AttemptsLeft==0&&s.Outcome==CaseOutcome.Lost&&s.DefeatMessage=="Zanlı kaçtı",c.id+" exact loss and zero rights");
            return s;
        }
        public static void Run()
        {
            int caseCount=0,narrativeCount=0,people=0;
            try
            {
                var catalog=CaseCatalog.LoadAll();var all=catalog.cases;
                var narrativeCatalog=CaseNarrativeCatalog.Load();var narratives=narrativeCatalog.cases;
                caseCount=all.Length;narrativeCount=narratives.Length;
                Expect(caseCount==100,"100 case definitions loaded through Unity Resources");
                Expect(narrativeCount==100,"100 narrative definitions loaded through Unity Resources");
                Expect(all.Select(c=>c.id).Distinct().Count()==100,"unique case IDs");
                Expect(narratives.Select(n=>n.caseId).Distinct().Count()==100,"unique narrative IDs");
                Expect(new HashSet<string>(all.Select(c=>c.id)).SetEquals(narratives.Select(n=>n.caseId)),"case/narrative coverage exact");
                var nById=narratives.ToDictionary(n=>n.caseId,StringComparer.Ordinal);
                var entityIds=new HashSet<string>(StringComparer.Ordinal);var names=new HashSet<string>(StringComparer.Ordinal);
                foreach(var c in all)
                {
                    string id=c.id;var n=nById[id];
                    Expect(c.level>=1&&c.level<=50,id+" valid level");
                    Expect(c.suspects!=null&&c.suspects.Length==CampaignRules.SuspectCount(c.level),id+" suspect band");
                    Expect(Math.Abs(c.difficultyPoints-CampaignRules.Difficulty(c.level))<.001,id+" difficulty score");
                    Expect(c.isTutorial==(c.level<=3),id+" tutorial flag");
                    Expect(!string.IsNullOrWhiteSpace(c.title)&&!string.IsNullOrWhiteSpace(c.summary)&&!string.IsNullOrWhiteSpace(c.solution),id+" case prose");
                    Expect(c.suspects.Select(s=>s.id).Distinct().Count()==c.suspects.Length,id+" unique local suspect IDs");
                    Expect(c.suspects.Count(s=>s.id==c.culpritId)==1,id+" exactly one roster culprit");
                    foreach(var s in c.suspects)
                    {
                        Expect(entityIds.Add(s.id),id+" global person ID "+s.id);
                        Expect(!string.IsNullOrWhiteSpace(s.name)&&names.Add(s.name),id+" unique person name "+s.name);
                        Expect(!string.IsNullOrWhiteSpace(s.role),id+" role "+s.id);
                        people++;
                    }
                    Expect(c.subject!=null&&!string.IsNullOrWhiteSpace(c.subject.id)&&entityIds.Add(c.subject.id),id+" unique subject ID");
                    Expect(!string.IsNullOrWhiteSpace(c.subject.name)&&names.Add(c.subject.name),id+" unique subject name");people++;
                    int expectedEvidence=id=="LN-02-A"||id=="LN-03-A"||id=="LN-01-B"?4:3;
                    Expect(c.evidence!=null&&c.evidence.Length==expectedEvidence,id+" approved evidence count");
                    var eids=new HashSet<string>(c.evidence.Select(e=>e.id),StringComparer.Ordinal);
                    var sids=new HashSet<string>(c.suspects.Select(s=>s.id),StringComparer.Ordinal);
                    Expect(eids.Count==expectedEvidence,id+" unique local evidence IDs");
                    foreach(var e in c.evidence)
                    {
                        Expect(e.id.StartsWith(id+"-",StringComparison.Ordinal),id+" local evidence namespace");
                        Expect(e.matchingSuspectIds!=null&&e.matchingSuspectIds.Length>0&&e.matchingSuspectIds.All(sids.Contains),id+" evidence roster references");
                        Expect(e.matchingSuspectIds.Contains(c.culpritId),id+" culprit compatible with evidence "+e.id);
                    }
                    Expect(c.requiredEvidenceIds!=null&&c.requiredEvidenceIds.Length>0&&c.requiredEvidenceIds.All(eids.Contains),id+" required evidence references");
                    Expect(CampaignRules.ConsistentSuspects(c,c.requiredEvidenceIds).SequenceEqual(new[]{c.culpritId}),id+" one required-evidence solution");
                    ValidateNarrative(c,n,eids,sids);
                    checks.Add(id+": data, identity, narrative links and deduction validated");
                    ValidateSession(c,all.First(x=>x.id!=c.id));sessionPaths++;
                }
                Expect(people==610,"510 distinct suspects and 100 distinct subjects");
                checks.Add("100 two-attempt session paths: duplicate, reload, second-correct, defeat, cross-case rejection");
                for(int level=1;level<=50;level++)
                {
                    var variants=all.Where(c=>c.level==level).OrderBy(c=>c.id,StringComparer.Ordinal).ToArray();
                    Expect(variants.Length==2&&variants[0].id.EndsWith("-A",StringComparison.Ordinal)&&variants[1].id.EndsWith("-B",StringComparison.Ordinal),"level "+level+" main and alternate");
                    Expect(variants[0].title!=variants[1].title&&variants[0].summary!=variants[1].summary&&variants[0].solution!=variants[1].solution,"level "+level+" alternate changes actual scenario");
                    Expect(variants[0].culpritId!=variants[1].culpritId,"level "+level+" alternate changes culprit");
                    ValidateDefeatPool(all,variants[0],variants[1]);defeatPools++;
                }
                ValidateWinCampaign(all);ValidateInvalidStates(all);
                checks.Add("No scene, source art, player save or build changed by this test runner");
            }
            catch(Exception e){errors.Add(e.ToString());}
            var root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));Directory.CreateDirectory(Path.Combine(root,"Tools"));
            var report=new Report{success=errors.Count==0,editor=Application.unityVersion,environment="Unity Edit Mode / Resources data and deterministic C# rules; no real device or Play Mode UI",assertions=assertions,cases=caseCount,narratives=narrativeCount,people=people,sessionPaths=sessionPaths,defeatPools=defeatPools,wonLevels=wonLevels,checks=checks.ToArray(),errors=errors.ToArray()};
            File.WriteAllText(Path.Combine(root,"Tools/campaign-results.json"),JsonUtility.ToJson(report,true));
            Debug.Log("CAMPAIGN_QA_"+(report.success?"PASS":"FAIL")+": "+assertions+" assertions");
            EditorApplication.Exit(report.success?0:1);
        }
        static void ValidateNarrative(CaseDefinition c,CaseNarrative n,HashSet<string> eids,HashSet<string> sids)
        {
            string id=c.id;
            Expect(n.interviews!=null&&n.interviews.Length==sids.Count&&sids.SetEquals(n.interviews.Select(i=>i.suspectId)),id+" interviews cover roster");
            foreach(var i in n.interviews)
            {
                Expect(!string.IsNullOrWhiteSpace(i.roleAnswer)&&!string.IsNullOrWhiteSpace(i.timeAnswer),id+" role and alibi responses "+i.suspectId);
                Expect(i.evidenceAnswers!=null&&i.evidenceAnswers.Length==eids.Count&&eids.SetEquals(i.evidenceAnswers.Select(a=>a.evidenceId)),id+" interview evidence coverage "+i.suspectId);
                foreach(var a in i.evidenceAnswers)
                {
                    Expect(!string.IsNullOrWhiteSpace(a.answer)&&!string.IsNullOrWhiteSpace(a.followUpQuestion)&&!string.IsNullOrWhiteSpace(a.followUpAnswer),id+" evidence and follow-up prose");
                    Expect(a.requiredEvidenceIds!=null&&a.requiredEvidenceIds.Length>0&&a.requiredEvidenceIds.All(eids.Contains),id+" follow-up evidence gates local");
                }
            }
            Expect(n.evidenceReadouts!=null&&n.evidenceReadouts.Length==eids.Count&&eids.SetEquals(n.evidenceReadouts.Select(r=>r.evidenceId)),id+" readable records cover clues");
            foreach(var r in n.evidenceReadouts)
            {
                Expect(!string.IsNullOrWhiteSpace(r.recordText)&&r.requiredEvidenceIds!=null&&r.requiredEvidenceIds.Contains(r.evidenceId)&&r.requiredEvidenceIds.All(eids.Contains),id+" readout discovery gate");
                var clue=c.evidence.Single(e=>e.id==r.evidenceId);
                Expect(r.matchingSuspectIds!=null&&new HashSet<string>(r.matchingSuspectIds).SetEquals(clue.matchingSuspectIds),id+" readable record agrees with clue profiles");
            }
            Expect(n.timeline!=null&&n.timeline.Length>0,id+" timeline exists");
            foreach(var t in n.timeline)
            {
                Expect(!string.IsNullOrWhiteSpace(t.id)&&!string.IsNullOrWhiteSpace(t.label)&&!string.IsNullOrWhiteSpace(t.time),id+" timeline display fields");
                Expect(t.sourceEvidenceIds!=null&&t.sourceEvidenceIds.Length>0&&t.sourceEvidenceIds.All(eids.Contains),id+" timeline discovery gates local");
                Expect(n.evidenceReadouts.Any(r=>t.sourceEvidenceIds.Contains(r.evidenceId)&&r.recordText.Contains(t.time)),id+" displayed timeline time supported by readable source");
            }
            Expect(n.hints!=null&&n.hints.Length==3&&n.hints.All(h=>!string.IsNullOrWhiteSpace(h)),id+" three optional hints");
            string culpritName=c.suspects.Single(s=>s.id==c.culpritId).name;
            Expect(n.hints.All(h=>!h.Contains(culpritName)&&!h.Contains(c.culpritId)),id+" hints do not directly name culprit");
            Expect(n.resolution!=null&&n.resolution.culpritId==c.culpritId&&!string.IsNullOrWhiteSpace(n.resolution.summary),id+" resolution agrees with culprit");
            Expect(n.resolution.steps!=null&&eids.SetEquals(n.resolution.steps.Select(s=>s.evidenceId)),id+" resolution explains each clue");
        }
        static void ValidateSession(CaseDefinition c,CaseDefinition another)
        {
            var fresh=new CaseSession(c);var wrong=WrongIds(c);
            Expect(fresh.AttemptsLeft==2&&fresh.Outcome==CaseOutcome.Active,c.id+" starts with two attempts");
            Expect(fresh.Submit("unknown", "invalid")==GuessResult.Invalid&&fresh.AttemptsLeft==2,c.id+" unknown suspect not charged");
            Expect(fresh.Submit(wrong[0],"one")==GuessResult.Wrong&&fresh.AttemptsLeft==1,c.id+" one wrong costs one");
            Expect(fresh.Submit(wrong[0],"one")==GuessResult.Duplicate&&fresh.Submit(wrong[0],"different-command")==GuessResult.Duplicate&&fresh.AttemptsLeft==1,c.id+" rapid repeat not charged");
            var restored=CaseSession.Restore(c,fresh.Serialize());
            Expect(restored.AttemptsLeft==1&&restored.Rejected(wrong[0]),c.id+" reload does not refund rights");
            Expect(restored.Submit(c.culpritId,"two")==GuessResult.Victory&&restored.Outcome==CaseOutcome.Won&&restored.AttemptsLeft==0,c.id+" second attempt correct wins");
            Expect(restored.Submit(wrong[1],"after-close")==GuessResult.Closed,c.id+" closed case immutable");
            Expect(CaseSession.Restore(c,restored.Serialize()).Outcome==CaseOutcome.Won,c.id+" won state survives reload");
            var lost=Lose(c);Expect(CaseSession.Restore(c,lost.Serialize()).Outcome==CaseOutcome.Lost,c.id+" lost state survives reload");
            Reject<FormatException>(()=>CaseSession.Restore(another,fresh.Serialize()),c.id+" session cannot migrate to different case");
        }
        static void ValidateDefeatPool(CaseDefinition[] all,CaseDefinition main,CaseDefinition alt)
        {
            string id=main.id;var campaign=new CampaignProgress(all,main.id);
            Expect(campaign.CurrentCaseId==main.id&&campaign.CurrentLevel==main.level,id+" explicit starting case");
            Expect(campaign.Continue()==CampaignAdvanceResult.Rejected,id+" cannot advance active case");
            Expect(!campaign.RecordOutcome(new CaseSession(main))&&!campaign.RecordOutcome(null),id+" no outcome from active/null session");
            Expect(campaign.ReplayExhaustedLevel(true)==CampaignAdvanceResult.Rejected,id+" active level cannot be replayed");
            var initialReload=CampaignProgress.Restore(all,campaign.Serialize());
            Expect(initialReload.CurrentCaseId==main.id&&initialReload.Current.culpritId==main.culpritId&&!initialReload.AwaitingTransition,id+" initial reload fixes scenario and culprit");
            var mainLoss=Lose(main);var altLoss=Lose(alt);
            Expect(!campaign.RecordOutcome(altLoss),id+" closed result from another case ignored");
            Expect(!campaign.AwaitingTransition&&campaign.FailedCaseIds.Length==0,id+" rejected cross-case result does not alter history");
            Expect(campaign.RecordOutcome(mainLoss),id+" first main defeat recorded");
            Expect(!campaign.RecordOutcome(mainLoss),id+" defeat recorded once");
            Expect(campaign.CurrentCaseId==main.id&&campaign.AwaitingTransition,id+" no scenario change before explicit continue");
            var afterLoss=CampaignProgress.Restore(all,campaign.Serialize());
            Expect(afterLoss.CurrentCaseId==main.id&&afterLoss.LastOutcome=="Lost"&&afterLoss.AwaitingTransition,id+" pending defeat reload stable");
            Expect(CaseSession.Restore(main,mainLoss.Serialize()).AttemptsLeft==0,id+" pending defeat reload does not refund rights");
            Expect(afterLoss.Continue()==CampaignAdvanceResult.Advanced,id+" main defeat advances to alternate");
            Expect(afterLoss.CurrentCaseId==alt.id&&afterLoss.CurrentLevel==main.level,id+" alternate stays in same level");
            Expect(afterLoss.Current.culpritId!=main.culpritId,id+" alternate culprit differs");
            Expect(new CaseSession(afterLoss.Current).AttemptsLeft==2,id+" different case gets fresh two attempts");
            Expect(afterLoss.PlayedCaseIds.Contains(main.id)&&afterLoss.PlayedCaseIds.Contains(alt.id)&&afterLoss.FailedCaseIds.Contains(main.id),id+" switch preserves seen/failed history");
            Expect(afterLoss.RecordOutcome(altLoss),id+" alternate defeat recorded");
            string exhaustedSave=afterLoss.Serialize();
            Expect(afterLoss.Continue()==CampaignAdvanceResult.PoolExhausted&&afterLoss.PoolExhausted,id+" finite pool exhausted after two actual losses");
            Expect(afterLoss.Serialize()==exhaustedSave,id+" exhausted continue neither rerolls nor resets");
            Expect(afterLoss.ReplayExhaustedLevel(false)==CampaignAdvanceResult.Rejected&&afterLoss.Serialize()==exhaustedSave,id+" canceled replay leaves state intact");
            var exhaustedReload=CampaignProgress.Restore(all,exhaustedSave);
            Expect(exhaustedReload.PoolExhausted&&exhaustedReload.CurrentCaseId==alt.id,id+" exhausted pool survives restart");
            Expect(exhaustedReload.ReplayExhaustedLevel(true)==CampaignAdvanceResult.Advanced,id+" explicit replay acknowledged");
            Expect(exhaustedReload.CurrentCaseId==main.id&&exhaustedReload.Current.culpritId!=alt.culpritId,id+" acknowledged replay picks other story and culprit");
            Expect(!exhaustedReload.AwaitingTransition&&new CaseSession(exhaustedReload.Current).AttemptsLeft==2,id+" replay creates active fresh case only after consent");
            Expect(exhaustedReload.FailedCaseIds.Contains(main.id)&&exhaustedReload.FailedCaseIds.Contains(alt.id),id+" replay preserves all-time failure history");
            checks.Add("Level "+main.level+": A loss -> B loss -> exhausted -> cancel -> reload -> acknowledged other-case replay");
        }
        static void ValidateWinCampaign(CaseDefinition[] all)
        {
            var campaign=new CampaignProgress(all);
            for(int level=1;level<=50;level++)
            {
                Expect(campaign.CurrentLevel==level&&!campaign.AwaitingTransition,"winning route level "+level+" active");
                var session=new CaseSession(campaign.Current);Expect(session.AttemptsLeft==2,"winning route new level has two rights");
                Expect(session.Submit(campaign.Current.culpritId,"win-"+level)==GuessResult.Victory,"winning route correct culprit");
                Expect(campaign.RecordOutcome(session),"winning route records closed result");
                var restored=CampaignProgress.Restore(all,campaign.Serialize());
                Expect(restored.AwaitingTransition&&restored.CurrentCaseId==campaign.CurrentCaseId,"winning pending transition survives reload");
                var result=restored.Continue();
                Expect(result==(level==50?CampaignAdvanceResult.Completed:CampaignAdvanceResult.Advanced),"winning route transition result "+level);
                Expect(restored.HighestUnlockedLevel==(level==50?50:level+1),"highest unlocked level "+level);
                campaign=restored;wonLevels++;
            }
            Expect(campaign.IsComplete&&campaign.SolvedCaseIds.Length==50&&campaign.CurrentLevel==50,"50-level campaign complete");
            Expect(campaign.Continue()==CampaignAdvanceResult.Rejected,"completed campaign cannot advance twice");
            Expect(CampaignProgress.Restore(all,campaign.Serialize()).IsComplete,"campaign completion persists");
            checks.Add("50 consecutive wins advance through all levels and persist completion");
        }
        static void ValidateInvalidStates(CaseDefinition[] all)
        {
            Reject<ArgumentNullException>(()=>new CampaignProgress(null),"null catalog rejected");
            Reject<ArgumentException>(()=>new CampaignProgress(Array.Empty<CaseDefinition>()),"empty catalog rejected");
            Reject<ArgumentException>(()=>new CampaignProgress(new CaseDefinition[]{null}),"null definition rejected as invalid argument");
            Reject<ArgumentException>(()=>new CampaignProgress(new[]{all[0],all[0]}),"duplicate catalog ID rejected");
            Reject<ArgumentException>(()=>new CampaignProgress(all,"UNKNOWN"),"unknown initial case rejected");
            Reject<FormatException>(()=>CampaignProgress.Restore(all,"{broken"),"malformed campaign JSON rejected");
            var initial=new CampaignProgress(all);string raw=initial.Serialize();
            Action<string,Action<CampaignProgressSave>> invalid=(name,mutate)=>{var data=JsonUtility.FromJson<CampaignProgressSave>(raw);mutate(data);Reject<FormatException>(()=>CampaignProgress.Restore(all,JsonUtility.ToJson(data)),name);};
            invalid("unsupported campaign version",s=>s.version=99);
            invalid("unknown current ID",s=>s.currentCaseId="UNKNOWN");
            invalid("mismatched level",s=>s.currentLevel=2);
            invalid("unlocked level below current",s=>s.highestUnlockedLevel=0);
            invalid("duplicate played IDs",s=>s.playedCaseIds=new[]{s.currentCaseId,s.currentCaseId});
            invalid("unknown history ID",s=>s.failedCaseIds=new[]{"UNKNOWN"});
            invalid("missing current from played",s=>s.playedCaseIds=Array.Empty<string>());
            invalid("pending transition without outcome",s=>s.awaitingTransition=true);
            invalid("outcome without pending transition",s=>s.lastOutcome="Lost");
            invalid("complete before final win",s=>s.isComplete=true);
            var case0=all[0];var session0=new CaseSession(case0);string sessionRaw=session0.Serialize();
            Action<string,Action<CaseSessionSave>> invalidSession=(name,mutate)=>{var data=JsonUtility.FromJson<CaseSessionSave>(sessionRaw);mutate(data);Reject<FormatException>(()=>CaseSession.Restore(case0,JsonUtility.ToJson(data)),name);};
            invalidSession("culprit cannot be a rejected suspect",s=>s.wrongSuspectIds=new[]{case0.culpritId});
            invalidSession("repeated wrong suspect cannot consume two rights",s=>s.wrongSuspectIds=new[]{WrongIds(case0)[0],WrongIds(case0)[0]});
            invalidSession("won state cannot have two previous mistakes",s=>{s.wrongSuspectIds=WrongIds(case0).Take(2).ToArray();s.won=true;});
            var incomplete=new CampaignProgress(all.Where(c=>c.level!=2));
            var win=new CaseSession(incomplete.Current);win.Submit(incomplete.Current.culpritId,"win-missing-next");incomplete.RecordOutcome(win);
            string beforeMissingNext=incomplete.Serialize();
            Reject<InvalidOperationException>(()=>incomplete.Continue(),"missing next level does not fake completion");
            Expect(incomplete.Serialize()==beforeMissingNext,"missing next level preserves completed current case and history");
            checks.Add("Invalid catalog and save inputs rejected without writing player state");
        }
    }
}
