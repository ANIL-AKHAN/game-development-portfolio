using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable]public sealed class CaseCatalog {public int schemaVersion;public string contentVersion,language,notes;public CaseDefinition[] cases;
        public static CaseCatalog Load(){var asset=Resources.Load<TextAsset>("Cases/cases-v01");if(!asset)throw new InvalidOperationException("v0.1 vaka verisi bulunamadı.");return JsonUtility.FromJson<CaseCatalog>(asset.text);}
        public static CaseCatalog LoadAll(){var main=Load();var asset=Resources.Load<TextAsset>("Cases/cases-alternates-v01");if(!asset)throw new InvalidOperationException("Alternatif vaka verisi bulunamadı.");var alternate=JsonUtility.FromJson<CaseCatalog>(asset.text);var all=main.cases.Concat(alternate.cases).OrderBy(c=>c.level).ThenBy(c=>c.id,StringComparer.Ordinal).ToArray();if(all.Length!=100||all.Select(c=>c.id).Distinct().Count()!=100)throw new InvalidOperationException("100 tekil vaka gerekli.");return new CaseCatalog{schemaVersion=1,contentVersion="0.1-100",language="tr",cases=all};}
    }
    [Serializable]public sealed class CaseDefinition {public string id,title,crimeType,location,roomTheme,caseObject,summary,solution,culpritId,status,tutorialFocus,difficultyCalibration;public int level;public double difficultyPoints;public bool isTutorial;public Subject subject;public Suspect[] suspects;public Evidence[] evidence;public string[] requiredEvidenceIds,alternativeCaseIds;}
    [Serializable]public sealed class Subject {public string id,name,role;}
    [Serializable]public sealed class Suspect {public string id,name,role,bio,visualBrief,openingStatement,privateConcern;public ProfileFact[] verifiedFacts;}
    [Serializable]public sealed class ProfileFact {public string axis,source;public bool matches;}
    [Serializable]public sealed class Evidence {public string id,title,observation,axis,interpretation,scenePlacementBrief,collectMode;public string[] matchingSuspectIds;}
    public static class CampaignRules
    {
        public const int LevelCount=50,InitialAttempts=2;
        public const string DefeatText="Zanlı kaçtı";
        public static int SuspectCount(int level){CheckLevel(level);return level<=5?3:level<=15?4:level<=25?5:6;}
        public static double Difficulty(int level){CheckLevel(level);return level==1?30:level==2?55:level==3?80:100*Math.Pow(1.1,level-4);}
        static void CheckLevel(int level){if(level<1||level>50)throw new ArgumentOutOfRangeException(nameof(level));}
        public static string[] ConsistentSuspects(CaseDefinition c,IEnumerable<string> evidenceIds){var possible=new HashSet<string>(c.suspects.Select(s=>s.id));foreach(var id in evidenceIds){var e=Array.Find(c.evidence,x=>x.id==id);if(e==null)throw new ArgumentException("Bilinmeyen delil: "+id);possible.IntersectWith(e.matchingSuspectIds);}return possible.OrderBy(x=>x).ToArray();}
        // Aynı seviyede alternatif yoksa aynı vakayı farklı isimle döndürme.
        public static CaseDefinition Alternative(CaseCatalog catalog,CaseDefinition current,ISet<string> recent=null){return catalog.cases.FirstOrDefault(c=>c.level==current.level&&c.id!=current.id&&c.culpritId!=current.culpritId&&(recent==null||!recent.Contains(c.id)));}
    }
}
