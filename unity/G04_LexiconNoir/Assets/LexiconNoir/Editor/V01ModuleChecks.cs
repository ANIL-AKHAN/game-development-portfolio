using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using LexiconNoir.V01;

namespace LexiconNoir.Editor
{
    public static class V01ModuleChecks
    {
        [Serializable]sealed class Report {public bool success;public string editor;public int cases,suspects,people,assertions;public string[] checks,errors;}
        static readonly List<string> checks=new List<string>();static int assertions;
        static void Expect(bool condition,string why){assertions++;if(!condition)throw new Exception(why);}
        static void Invalid(Action action,string why){bool failed=false;try{action();}catch(FormatException){failed=true;}Expect(failed,why);}
        public static void Run()
        {
            var report=new Report{editor=Application.unityVersion};
            try{
                var catalog=CaseCatalog.Load();Expect(catalog.schemaVersion==1&&catalog.cases.Length==50,"50 vaka ve desteklenen şema");
                var ids=new HashSet<string>();var names=new HashSet<string>();var caseTitles=new HashSet<string>();int suspects=0;
                for(int index=0;index<50;index++){
                    var c=catalog.cases[index];Expect(c.level==index+1,"Bölüm sırası: "+c.id);Expect(ids.Add(c.id)&&caseTitles.Add(c.title),"Tekil vaka: "+c.id);Expect(c.suspects.Length==CampaignRules.SuspectCount(c.level),"Zanlı sınırı: "+c.id);Expect(Math.Abs(c.difficultyPoints-CampaignRules.Difficulty(c.level))<.00011,"Zorluk formülü: "+c.id);Expect(c.isTutorial==(c.level<=3),"Öğretici sınırı");
                    Expect(ids.Add(c.subject.id)&&names.Add(c.subject.name),"Tekil mağdur/başvurucu");
                    foreach(var s in c.suspects){Expect(ids.Add(s.id)&&names.Add(s.name),"Tekil zanlı: "+s.name);Expect(!string.IsNullOrWhiteSpace(s.bio)&&!string.IsNullOrWhiteSpace(s.visualBrief),"Karakter briefi");suspects++;}
                    foreach(var e in c.evidence){Expect(ids.Add(e.id),"Tekil delil");Expect(e.matchingSuspectIds.Length>0&&e.matchingSuspectIds.All(id=>c.suspects.Any(s=>s.id==id)),"Geçerli delil adayları");foreach(var s in c.suspects)Expect(s.verifiedFacts.Single(f=>f.axis==e.axis).matches==e.matchingSuspectIds.Contains(s.id),"Delil ve doğrulanmış profil eşleşmesi");}
                    Expect(CampaignRules.ConsistentSuspects(c,c.requiredEvidenceIds).SequenceEqual(new[]{c.culpritId}),"Tek model çözümü: "+c.id);
                    Expect(CampaignRules.Alternative(catalog,c)==null,"Yalnız ana katalog görünümü alternatif içermemeli");
                    var wrong=c.suspects.Where(s=>s.id!=c.culpritId).Select(s=>s.id).ToArray();
                    var session=new CaseSession(c);Expect(session.AttemptsLeft==2,"Başlangıç 2 hak");Expect(session.Submit("unknown","a")==GuessResult.Invalid&&session.AttemptsLeft==2,"Geçersiz zanlı hak tüketmez");Expect(session.Submit(wrong[0],"a")==GuessResult.Wrong&&session.AttemptsLeft==1,"İlk yanlış 1 hak");Expect(session.Submit(wrong[0],"b")==GuessResult.Duplicate&&session.AttemptsLeft==1,"Aynı zanlı tekrar hak tüketmez");Expect(session.Submit(wrong[1],"a")==GuessResult.Duplicate&&session.AttemptsLeft==1,"Duble komut idempotent");
                    var restored=CaseSession.Restore(c,session.Serialize());Expect(restored.AttemptsLeft==1,"Yeniden yükleme can yenilemez");Expect(restored.Submit(c.culpritId,"c")==GuessResult.Victory&&restored.Outcome==CaseOutcome.Won&&restored.AttemptsLeft==0,"İkinci hakta doğru cevap kazanır");Expect(restored.Submit(wrong[1],"d")==GuessResult.Closed,"Kazanılan vaka tekrar işlenmez");Expect(CaseSession.Restore(c,restored.Serialize()).Outcome==CaseOutcome.Won,"Zafer korunur");
                    Expect(session.Submit(wrong[1],"c")==GuessResult.Defeat&&session.AttemptsLeft==0&&session.DefeatMessage=="Zanlı kaçtı","İkinci yanlış yenilgi");Expect(session.Submit(c.culpritId,"d")==GuessResult.Closed,"Yenilgiden sonra eski vaka cevap kabul etmez");Expect(CaseSession.Restore(c,session.Serialize()).Outcome==CaseOutcome.Lost,"Yenilgi korunur");var direct=new CaseSession(c);Expect(direct.Submit(c.culpritId,"win")==GuessResult.Victory&&direct.AttemptsLeft==1,"İlk hakta kazanma");
                    Invalid(()=>CaseSession.Restore(c,"{bad"),"Bozuk oturum canları sıfırlamamalı");Invalid(()=>CaseSession.Restore(c,"{\"version\":1,\"caseId\":\"other\",\"wrongSuspectIds\":[],\"commandIds\":[]}"),"Başka vaka kaydı reddi");
                }
                Expect(suspects==255&&names.Count==305,"255 zanlı + 50 ayrı mağdur/başvurucu");Expect(catalog.cases.Select(c=>c.summary).Distinct().Count()==50&&catalog.cases.Select(c=>c.solution).Distinct().Count()==50,"50 ayrı açılış ve çözüm metni");
                foreach(int boundary in new[]{1,5,6,15,16,25,26,50})Expect(catalog.cases[boundary-1].suspects.Length==CampaignRules.SuspectCount(boundary),"Bölüm sınırı "+boundary);
                checks.Add("50 vaka Resources üzerinden Unity JsonUtility ile yüklendi; bölüm sıraları ve 3/4/5/6 sınırları geçti.");checks.Add("255 zanlı ve 50 mağdur/başvurucu adı ile kimliği tekil; açılış/çözüm metinleri ayrı.");checks.Add("150 delil kuralı ve profil eşleşmesi doğrulandı; her vaka için gerekli kanıtların kesişimi tek doğru zanlı.");checks.Add("50 vakada 2 hak, çift komut, tekrarlı zanlı, ilk/ikinci hak zaferi, ikinci yanlış yenilgisi ve kayıt geri yükleme geçti.");checks.Add("İlk 3 eğitim, 4=100 ve sonrasında x1.10 puan formülü geçti.");checks.Add("Bu test yalnız 50 ana katalog görünümünü kullanır; birleşik 100 vaka ve alternatif havuz CampaignChecks ile ayrı doğrulanır.");
                report.success=true;report.cases=50;report.suspects=suspects;report.people=names.Count;report.errors=Array.Empty<string>();
            }catch(Exception e){report.success=false;report.errors=new[]{e.ToString()};}
            report.assertions=assertions;report.checks=checks.ToArray();string root=Path.GetFullPath(Path.Combine(Application.dataPath,".."));File.WriteAllText(Path.Combine(root,"Tools/v01-module01-results.json"),JsonUtility.ToJson(report,true));Debug.Log("V01_MODULE01_"+(report.success?"PASS":"FAIL"));EditorApplication.Exit(report.success?0:1);
        }
    }
}
