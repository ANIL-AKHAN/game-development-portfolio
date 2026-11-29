using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable] public sealed class CaseNarrativeCatalog
    {
        public int schemaVersion; public CaseNarrative[] cases;
        public static CaseNarrativeCatalog Load()
        {
            var result=new List<CaseNarrative>();
            foreach(var path in new[]{"Cases/case-narratives-v01","Cases/case-narratives-alternates-v01"})
            {
                var asset=Resources.Load<TextAsset>(path);
                if(!asset)throw new InvalidOperationException("Vaka anlatımı eksik: "+path);
                var part=JsonUtility.FromJson<CaseNarrativeCatalog>(asset.text);
                if(part==null||part.schemaVersion!=1||part.cases==null)throw new FormatException("Anlatım şeması geçersiz.");
                result.AddRange(part.cases);
            }
            if(result.Select(c=>c.caseId).Distinct().Count()!=result.Count)throw new FormatException("Tekrar anlatım kimliği.");
            return new CaseNarrativeCatalog{schemaVersion=1,cases=result.ToArray()};
        }
    }
    [Serializable] public sealed class CaseNarrative
    {
        public string caseId,synopsis,incidentWindow,method,motive;
        public Interview[] interviews; public EvidenceReadout[] evidenceReadouts;
        public TimelineEntry[] timeline; public Deduction[] deductions; public string[] hints; public CaseResolution resolution;
    }
    [Serializable] public sealed class Interview {public string suspectId,roleAnswer,timeAnswer; public EvidenceAnswer[] evidenceAnswers;}
    [Serializable] public sealed class EvidenceAnswer {public string evidenceId,answer,unlocksQuestion,followUpQuestion,followUpAnswer;public string[] requiredEvidenceIds;public bool contradictsOpeningAlibi;}
    [Serializable] public sealed class EvidenceReadout {public string evidenceId,observation,recordTitle,recordText;public string[] matchingSuspectIds,requiredEvidenceIds;}
    [Serializable] public sealed class TimelineEntry {public string id,label,time;public string[] sourceEvidenceIds;}
    [Serializable] public sealed class Deduction {public string id,statement;public string[] evidenceIds,suspectIds;}
    [Serializable] public sealed class CaseResolution {public string culpritId,summary,motive;public ResolutionStep[] steps;public string[] minimumEvidenceIds;}
    [Serializable] public sealed class ResolutionStep {public string evidenceId,explanation;public string[] compatibleSuspectIds;}
}
