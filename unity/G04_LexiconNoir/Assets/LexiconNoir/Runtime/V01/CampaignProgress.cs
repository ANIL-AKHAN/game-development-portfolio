using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    public enum CampaignAdvanceResult { Rejected, Advanced, PoolExhausted, Completed, LevelSelection }
    public enum CampaignSelectionResult { Rejected, Resumed, Started }

    [Serializable]public sealed class CampaignProgressSave
    {
        public int version=1,currentLevel,highestUnlockedLevel;
        public string currentCaseId,lastOutcome;
        public bool awaitingTransition,isComplete,demoVisit;
        public string[] playedCaseIds,cycleCaseIds,solvedCaseIds,failedCaseIds;
    }

    /// <summary>
    /// Deterministic campaign selection only. Does not reset or persist CaseSession itself.
    /// Caller saves this together with its session and changes screens only after Continue.
    /// No clock/random/global preferences: the same catalog and save select the same case.
    /// </summary>
    public sealed class CampaignProgress
    {
        readonly CaseDefinition[] catalog;
        readonly Dictionary<string,CaseDefinition> byId;
        readonly HashSet<string> played=new HashSet<string>(),cycle=new HashSet<string>(),solved=new HashSet<string>(),failed=new HashSet<string>();
        string lastOutcome;
        public string CurrentCaseId{get;private set;}
        public int CurrentLevel{get;private set;}
        public int HighestUnlockedLevel{get;private set;}
        public bool IsComplete{get;private set;}
        public bool AwaitingTransition{get;private set;}
        public bool IsDemoVisit=>CurrentLevel>HighestUnlockedLevel;
        public CaseDefinition Current=>byId[CurrentCaseId];
        public string LastOutcome=>lastOutcome;
        public bool PoolExhausted=>AwaitingTransition&&lastOutcome=="Lost"&&!Alternatives().Any();
        public string[] PlayedCaseIds=>played.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        public string[] SolvedCaseIds=>solved.OrderBy(x=>x,StringComparer.Ordinal).ToArray();
        public string[] FailedCaseIds=>failed.OrderBy(x=>x,StringComparer.Ordinal).ToArray();

        public CampaignProgress(IEnumerable<CaseDefinition> definitions,string initialCaseId=null)
        {
            if(definitions==null)throw new ArgumentNullException(nameof(definitions));
            var input=definitions.ToArray();
            if(input.Length==0||input.Any(x=>x==null||string.IsNullOrWhiteSpace(x.id)||x.level<1||x.level>50)||input.Select(x=>x.id).Distinct().Count()!=input.Length)
                throw new ArgumentException("Kampanya vaka kimlikleri geçersiz.");
            catalog=input.OrderBy(x=>x.level).ThenBy(x=>x.id,StringComparer.Ordinal).ToArray();
            byId=catalog.ToDictionary(x=>x.id,StringComparer.Ordinal);
            CaseDefinition first;
            if(initialCaseId!=null){if(!byId.TryGetValue(initialCaseId,out first))throw new ArgumentException("Başlangıç vakası katalogda yok.");}
            else{first=catalog.FirstOrDefault(x=>x.level==1);if(first==null)throw new ArgumentException("İlk bölüm bulunamadı.");}
            Start(first);HighestUnlockedLevel=CurrentLevel;
        }

        void Start(CaseDefinition definition)
        {
            CurrentCaseId=definition.id;CurrentLevel=definition.level;
            played.Add(definition.id);cycle.Add(definition.id);
            AwaitingTransition=false;lastOutcome=null;
        }
        IEnumerable<CaseDefinition> Alternatives()=>catalog.Where(x=>x.level==CurrentLevel&&x.id!=CurrentCaseId&&x.culpritId!=Current.culpritId&&!cycle.Contains(x.id));

        public bool HasSolvedLevel(int level)=>solved.Any(id=>byId[id].level==level);
        public bool AllLevelsSolved=>Enumerable.Range(1,CampaignRules.LevelCount).All(HasSolvedLevel);

        /// <summary>Demo access is a presentation policy, not an earned unlock.</summary>
        public bool CanSelectLevel(int level,bool allLevelsOpen)=>level>=1&&level<=CampaignRules.LevelCount&&
            (allLevelsOpen||level<=HighestUnlockedLevel)&&catalog.Any(c=>c.level==level);

        /// <summary>
        /// Resuming the active level never resets its session. A different selection starts
        /// the level's main case; the caller must create its new CaseSession and save both.
        /// Solved, failed and played history is retained. Only the selected level's attempt
        /// cycle is refreshed, so older visits cannot consume the new visit's alternatives.
        /// </summary>
        public CampaignSelectionResult SelectLevel(int level,bool allLevelsOpen)
        {
            if(!CanSelectLevel(level,allLevelsOpen))return CampaignSelectionResult.Rejected;
            if(level==CurrentLevel)
            {
                if(!AwaitingTransition&&!IsComplete)return CampaignSelectionResult.Resumed;
                return RestartCurrentCase(true)==CampaignAdvanceResult.Advanced?CampaignSelectionResult.Started:CampaignSelectionResult.Rejected;
            }
            var selected=catalog.FirstOrDefault(c=>c.level==level&&c.id.EndsWith("-A",StringComparison.Ordinal))??catalog.First(c=>c.level==level);
            cycle.RemoveWhere(id=>byId[id].level==level);
            IsComplete=false;Start(selected);
            return CampaignSelectionResult.Started;
        }

        /// <summary>
        /// Explicit restart never erases campaign history or grants an unlock. A defeated
        /// case switches scenario and culprit; an active or won case restarts itself.
        /// CaseSession, evidence and notebook reset belong to the caller after Advanced.
        /// </summary>
        public CampaignAdvanceResult RestartCurrentCase(bool confirmed)
        {
            if(!confirmed)return CampaignAdvanceResult.Rejected;
            if(AwaitingTransition&&lastOutcome=="Lost")
            {
                var alternative=Alternatives().FirstOrDefault();
                if(alternative==null)return ReplayExhaustedLevel(true);
                IsComplete=false;Start(alternative);return CampaignAdvanceResult.Advanced;
            }
            var current=Current;IsComplete=false;Start(current);
            return CampaignAdvanceResult.Advanced;
        }

        public bool RecordOutcome(CaseSession session)
        {
            if(session==null||session.CaseId!=CurrentCaseId||session.Outcome==CaseOutcome.Active||AwaitingTransition||IsComplete)return false;
            AwaitingTransition=true;lastOutcome=session.Outcome.ToString();
            if(session.Outcome==CaseOutcome.Won)solved.Add(CurrentCaseId);else failed.Add(CurrentCaseId);
            return true;
        }

        public CampaignAdvanceResult Continue()
        {
            if(!AwaitingTransition||IsComplete)return CampaignAdvanceResult.Rejected;
            if(lastOutcome=="Lost")
            {
                var next=Alternatives().FirstOrDefault();
                if(next==null)return CampaignAdvanceResult.PoolExhausted;
                Start(next);return CampaignAdvanceResult.Advanced;
            }
            if(lastOutcome!="Won")return CampaignAdvanceResult.Rejected;
            if(CurrentLevel==CampaignRules.LevelCount)
            {
                // Visiting and solving Vaka 50 in a fully open demo does not mean
                // that all fifty levels have been completed.
                if(!AllLevelsSolved)return CampaignAdvanceResult.LevelSelection;
                IsComplete=true;return CampaignAdvanceResult.Completed;
            }
            var following=catalog.FirstOrDefault(x=>x.level==CurrentLevel+1);
            if(following==null)throw new InvalidOperationException("Sonraki bölüm içeriği eksik; mevcut ilerleme korunuyor.");
            bool earnsNextUnlock=!IsDemoVisit;
            Start(following);if(earnsNextUnlock)HighestUnlockedLevel=Math.Max(HighestUnlockedLevel,CurrentLevel);return CampaignAdvanceResult.Advanced;
        }

        /// <summary>Explicit repeat choice after both finite variants are exhausted. Never automatic.</summary>
        public CampaignAdvanceResult ReplayExhaustedLevel(bool confirmed)
        {
            if(!confirmed||!PoolExhausted)return CampaignAdvanceResult.Rejected;
            // Keep last case excluded so even an acknowledged replay changes scenario and culprit.
            var next=catalog.FirstOrDefault(x=>x.level==CurrentLevel&&x.id!=CurrentCaseId&&x.culpritId!=Current.culpritId);
            if(next==null)return CampaignAdvanceResult.PoolExhausted;
            cycle.RemoveWhere(id=>byId[id].level==CurrentLevel);cycle.Add(CurrentCaseId);
            Start(next);return CampaignAdvanceResult.Advanced;
        }

        public string Serialize()=>JsonUtility.ToJson(new CampaignProgressSave
        {
            version=2,demoVisit=IsDemoVisit,
            currentLevel=CurrentLevel,highestUnlockedLevel=HighestUnlockedLevel,currentCaseId=CurrentCaseId,lastOutcome=lastOutcome,
            awaitingTransition=AwaitingTransition,isComplete=IsComplete,
            playedCaseIds=played.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),cycleCaseIds=cycle.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),
            solvedCaseIds=solved.OrderBy(x=>x,StringComparer.Ordinal).ToArray(),failedCaseIds=failed.OrderBy(x=>x,StringComparer.Ordinal).ToArray()
        });

        public static CampaignProgress Restore(IEnumerable<CaseDefinition> definitions,string json)
        {
            CampaignProgressSave data;
            try{data=JsonUtility.FromJson<CampaignProgressSave>(json);}catch(Exception e)when(e is ArgumentException||e is FormatException){throw new FormatException("Kampanya kaydı okunamadı.",e);}
            if(data==null||(data.version!=1&&data.version!=2)||data.playedCaseIds==null||data.cycleCaseIds==null||data.solvedCaseIds==null||data.failedCaseIds==null||string.IsNullOrWhiteSpace(data.currentCaseId))
                throw new FormatException("Kampanya sürümü veya zorunlu alanları geçersiz.");
            CampaignProgress state;
            try{state=new CampaignProgress(definitions,data.currentCaseId);}catch(ArgumentException e){throw new FormatException("Kayıttaki vaka katalogda bulunamadı.",e);}
            bool demoVisit=data.currentLevel>data.highestUnlockedLevel;
            if(data.currentLevel!=state.CurrentLevel||data.highestUnlockedLevel<1||data.highestUnlockedLevel>50||
                data.version==1&&demoVisit||data.version==2&&data.demoVisit!=demoVisit)
                throw new FormatException("Kampanya bölüm sınırları geçersiz.");
            void Fill(HashSet<string> target,string[] values)
            {
                target.Clear();foreach(var id in values)if(string.IsNullOrWhiteSpace(id)||!state.byId.ContainsKey(id)||!target.Add(id))throw new FormatException("Kampanya geçmişinde bilinmeyen/tekrar kimlik var.");
            }
            Fill(state.played,data.playedCaseIds);Fill(state.cycle,data.cycleCaseIds);Fill(state.solved,data.solvedCaseIds);Fill(state.failed,data.failedCaseIds);
            if(!state.played.Contains(state.CurrentCaseId)||!state.cycle.Contains(state.CurrentCaseId)||!state.cycle.IsSubsetOf(state.played)||!state.solved.IsSubsetOf(state.played)||!state.failed.IsSubsetOf(state.played))
                throw new FormatException("Kampanya geçmişi aktif vaka ile tutarsız.");
            if(data.awaitingTransition&&(data.lastOutcome!="Won"&&data.lastOutcome!="Lost")||!data.awaitingTransition&&!string.IsNullOrEmpty(data.lastOutcome))
                throw new FormatException("Kampanya geçiş durumu geçersiz.");
            if(data.awaitingTransition&&(data.lastOutcome=="Won"?!state.solved.Contains(state.CurrentCaseId):!state.failed.Contains(state.CurrentCaseId)))
                throw new FormatException("Kampanya sonuç geçmişi eksik.");
            if(data.isComplete&&(!data.awaitingTransition||data.currentLevel!=50||data.lastOutcome!="Won"))throw new FormatException("Tamamlanma kaydı geçersiz.");
            if(data.version==2&&data.isComplete&&!state.AllLevelsSolved)throw new FormatException("Bütün bölümler çözülmeden kampanya tamamlanmış sayılamaz.");
            state.HighestUnlockedLevel=data.highestUnlockedLevel;state.AwaitingTransition=data.awaitingTransition;state.lastOutcome=data.lastOutcome;
            // Old v1 accepted a final-case completion flag without requiring the earlier
            // wins. Preserve its complete history, but do not perpetuate a false campaign
            // completion when upgrading that state to v2.
            state.IsComplete=data.isComplete&&state.AllLevelsSolved;
            return state;
        }
    }
}
