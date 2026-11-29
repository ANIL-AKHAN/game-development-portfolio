using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public enum CaseOutcome { Active,Won,Lost }
    public enum GuessResult { Invalid,Duplicate,Closed,Wrong,Victory,Defeat }
    [Serializable]public sealed class CaseSessionSave {public int version=1;public string caseId;public string[] wrongSuspectIds,commandIds;public bool won;}
    public sealed class CaseSession
    {
        readonly CaseDefinition definition;readonly HashSet<string> wrong=new HashSet<string>(),commands=new HashSet<string>();
        public string CaseId=>definition.id;
        public int AttemptsLeft=>CampaignRules.InitialAttempts-wrong.Count-(Outcome==CaseOutcome.Won?1:0);
        public CaseOutcome Outcome{get;private set;}
        public bool Rejected(string suspectId)=>wrong.Contains(suspectId);
        public string DefeatMessage=>Outcome==CaseOutcome.Lost?CampaignRules.DefeatText:string.Empty;
        public CaseSession(CaseDefinition data){if(data==null||data.suspects==null||data.suspects.Length!=CampaignRules.SuspectCount(data.level)||!data.suspects.Any(s=>s.id==data.culpritId))throw new ArgumentException("Geçersiz vaka tanımı.");definition=data;}
        public GuessResult Submit(string suspectId,string commandId){if(Outcome!=CaseOutcome.Active)return GuessResult.Closed;if(string.IsNullOrWhiteSpace(commandId)||!definition.suspects.Any(s=>s.id==suspectId))return GuessResult.Invalid;if(commands.Contains(commandId)||wrong.Contains(suspectId))return GuessResult.Duplicate;commands.Add(commandId);if(suspectId==definition.culpritId){Outcome=CaseOutcome.Won;return GuessResult.Victory;}wrong.Add(suspectId);if(wrong.Count==CampaignRules.InitialAttempts){Outcome=CaseOutcome.Lost;return GuessResult.Defeat;}return GuessResult.Wrong;}
        public string Serialize()=>JsonUtility.ToJson(new CaseSessionSave{caseId=CaseId,wrongSuspectIds=wrong.OrderBy(x=>x).ToArray(),commandIds=commands.OrderBy(x=>x).ToArray(),won=Outcome==CaseOutcome.Won});
        public static CaseSession Restore(CaseDefinition definition,string json){CaseSessionSave data;try{data=JsonUtility.FromJson<CaseSessionSave>(json);}catch(ArgumentException e){throw new FormatException("Oturum kaydı okunamadı.",e);}if(data==null||data.version!=1||data.caseId!=definition.id||data.wrongSuspectIds==null||data.commandIds==null)throw new FormatException("Oturum sürümü veya vaka kimliği geçersiz.");var s=new CaseSession(definition);foreach(var id in data.wrongSuspectIds)if(id==definition.culpritId||!definition.suspects.Any(x=>x.id==id)||!s.wrong.Add(id))throw new FormatException("Yanlış tahmin kaydı geçersiz.");if(s.wrong.Count>2||data.won&&s.wrong.Count>1)throw new FormatException("Tahmin sayısı geçersiz.");foreach(var id in data.commandIds)if(string.IsNullOrWhiteSpace(id)||!s.commands.Add(id))throw new FormatException("Komut kaydı geçersiz.");s.Outcome=data.won?CaseOutcome.Won:s.wrong.Count==2?CaseOutcome.Lost:CaseOutcome.Active;return s;}
    }
}
