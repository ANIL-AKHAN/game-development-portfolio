using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;

namespace G03.Editor
{
    public static class G03PhoneChecks
    {
        private static readonly List<string> checks=new List<string>(),layouts=new List<string>(),frames=new List<string>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static void Check(bool ok,string label){if(!ok)throw new Exception("Phone QA: "+label);checks.Add(label);}
        private static void Click(ModernApplication app,string name)=>G03ClubChecks.Click(app,name);
        private static void Invoke(ModernApplication app,string method,object value=null)
        {typeof(ModernApplication).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(app,value==null?null:new[]{value});}
        private static void Capture(ModernApplication app,string name)
        {
            foreach(var size in new[]{new Vector2Int(430,860),new Vector2Int(360,640),new Vector2Int(390,844)})
            {
                string id="phone-"+name+"-"+size.x;
                G03ClubChecks.Capture(app,id,size.x,size.y,size.x==390,(ok,label)=>{if(!ok)layouts.Add(label);});frames.Add("modern-club-"+id+".png");
            }
        }
        public static void Run(ModernApplication app)
        {
            checks.Clear();layouts.Clear();frames.Clear();Model();
            var m=new ModernMatch(new ModernProfile{matches=1,coins=1525,followers=545});app.SetFixture(m,"Telefon");
            Check(app.PhoneApp=="Home"&&app.Tab=="Telefon","Phone opens on selected B widget home");Capture(app,"home");
            int docks=0;foreach(var t in app.GetComponentsInChildren<Transform>())if(t.name=="Phone app dock")docks++;
            Check(docks==1,"Phone owns exactly one app dock, without external game navigation");
            string initial=JsonUtility.ToJson(m.Profile);
            Click(app,"Telefon Mesajlar");Check(app.PhoneApp=="Messages","Real dock raycast opens message list");Capture(app,"messages");
            Click(app,"Mesajlar aktif sohbet");Check(app.PhoneApp=="Chat","Real contact opens current career conversation");Capture(app,"chat");
            var story=ModernStories.Current(m.Profile);var stale=G03ClubChecks.Find(app,story.OptionA);
            Click(app,story.OptionA);string answered=JsonUtility.ToJson(m.Profile);stale.onClick.Invoke();
            Check(!ModernStories.CanChoose(m.Profile)&&JsonUtility.ToJson(m.Profile)==answered,"Chat reward commits once despite repeated old callback");
            Check(G03ClubChecks.HasTextContaining(app,ModernStories.LastChoice(m.Profile))&&G03ClubChecks.HasTextContaining(app,ModernStories.Response(m.Profile)),"Sent reply and actual story response are displayed");Capture(app,"reply");
            Click(app,"Telefon geri");Check(app.PhoneApp=="Messages","Chat back returns to messages");
            Click(app,"Telefon geri");Check(app.PhoneApp=="Home","Message list back returns to phone");
            var reload=app.Store.Load();app.SetFixture(reload,"Telefon");app.OpenPhoneApp("Chat");
            Check(reload.Profile.storyChosenId==story.Id&&!ModernStories.CanChoose(reload.Profile),"Reply choice survives actual isolated JSON save and reload");
            var fresh=new ModernMatch(new ModernProfile{matches=2});app.SetFixture(fresh,"Telefon");app.OpenPhoneApp("Chat");
            string freshBefore=JsonUtility.ToJson(fresh.Profile);stale.onClick.Invoke();
            Check(JsonUtility.ToJson(fresh.Profile)==freshBefore,"Old conversation callback cannot answer another week or fixture");
            app.SetFixture(new ModernMatch(new ModernProfile{matches=1}),"Telefon");
            Click(app,"Telefon Sosyal");Check(app.PhoneApp=="Social"&&app.Tab=="Telefon","Social opens inside phone shell");Capture(app,"social");
            Click(app,"TAKIMI ÖNE ÇIKAR");Check(app.Match.Profile.socialChoice==1,"Phone social post applies real existing career choice");
            Click(app,"Telefon geri");Check(app.PhoneApp=="Home"&&app.Tab=="Telefon","Social back stays in phone");
            string socialSnapshot=JsonUtility.ToJson(app.Match.Profile);
            Click(app,"Telefon Galeri");Check(app.PhoneApp=="Gallery","Gallery dock opens gallery");Capture(app,"gallery");
            Click(app,"Maç");Check(app.PhoneGalleryFilter==1,"Gallery match filter is selectable");Capture(app,"gallery-match");
            Click(app,"Fotoğraf: Maç forması");Check(app.PhoneGallerySelected==0&&app.GetComponentInChildren<ModernPortrait>().UsesCanonicalRig,"Real thumbnail opens the canonical player's full portrait");Capture(app,"photo");
            Click(app,"Telefon geri");Check(app.PhoneGallerySelected==-1&&app.PhoneApp=="Gallery","Full photo back returns to filtered gallery");
            Click(app,"Stil");Check(app.PhoneGalleryFilter==2,"Gallery style filter is selectable");Capture(app,"gallery-style");
            Click(app,"Telefon Mini Oyun");Check(app.PhoneApp=="Game","Mini game is separate from gallery");Capture(app,"game-ready");
            Click(app,"BAŞLA");Check(app.PhoneReflex.State==ModernPhoneReflexState.Playing,"Mini game starts through real uGUI button");
            Click(app,"Reflex target");Check(app.PhoneReflex.Score==10,"Actual displayed target raycast scores a hit");Capture(app,"game-playing");
            Invoke(app,"TickPhoneGame",2f);double remaining=app.PhoneReflex.Remaining;
            Invoke(app,"OnApplicationFocus",false);Invoke(app,"TickPhoneGame",5f);
            Check(app.PhoneReflex.State==ModernPhoneReflexState.Paused&&app.PhoneReflex.Remaining==remaining,"Focus loss freezes target and remaining time");Capture(app,"game-paused");
            Click(app,"DEVAM ET");Invoke(app,"TickPhoneGame",31f);
            Check(app.PhoneReflex.State==ModernPhoneReflexState.Finished&&app.PhoneReflex.Score==10&&app.PhoneReflexBest>=10,"Timer expiry ends game and records session best");Capture(app,"game-finished");
            Click(app,"TEKRAR OYNA");Check(app.PhoneReflex.Score==0&&app.PhoneReflex.Remaining==30,"Retry starts clean score and full duration");
            Click(app,"Telefon Sosyal");double exited=app.PhoneReflex.Remaining;Invoke(app,"TickPhoneGame",3f);
            Check(app.PhoneReflex.State==ModernPhoneReflexState.Paused&&app.PhoneReflex.Remaining==exited,"Leaving mini game freezes it");
            Check(JsonUtility.ToJson(app.Match.Profile)==socialSnapshot,"Gallery and mini game do not change career profile, money or week");
            app.OpenPhoneApp("Home");Click(app,"Telefon geri");Check(app.Tab=="Kariyer","Dedicated exit returns to career");
            app.SwitchTab("Telefon");Check(app.PhoneApp=="Home"&&app.PhoneGallerySelected==-1,"Re-entering phone starts on home without stale gallery selection");
            foreach(var definition in ModernStories.All)
            {
                // Real condition-based story selection is exercised by core tests;
                // sample all available weeks here for text/layout, without inventing history.
                var week=new ModernMatch(new ModernProfile{matches=definition.Id,lastGoals=1});app.SetFixture(week,"Telefon");app.OpenPhoneApp("Chat");
                G03ClubChecks.Capture(app,"phone-story-week-"+definition.Id,360,640,false,(ok,label)=>{if(!ok)layouts.Add(label);});
            }
            File.WriteAllText(Path.Combine(Root,"Tools/PhoneQA/layout-issues.txt"),string.Join("\n",layouts));
            Check(layouts.Count==0,"Compact, portrait and notched phone frames preserve text/targets/safe area: "+string.Join("; ",layouts));
            File.WriteAllText(Path.Combine(Root,"Tools/PhoneQA/results.json"),JsonUtility.ToJson(new Report{success=true,timestampUtc=DateTime.UtcNow.ToString("o"),checks=checks.ToArray(),screenshots=frames.ToArray(),scope="Isolated model and Unity Play Mode/offscreen uGUI raycast/render. Not physical phone or visible desktop proof."},true));
        }
        private static void Model()
        {
            foreach(int rate in new[]{30,60,120})
            {
                var m=new ModernPhoneReflex();m.Start();for(int i=0;i<30*rate;i++)m.Advance(1d/rate);
                Check(m.State==ModernPhoneReflexState.Finished&&m.Remaining==0,"Exactly thirty seconds ends at "+rate+" fps");
                Check(!m.TryHit(m.TargetX,m.TargetY,m.TargetVersion),"Expired game rejects hit at "+rate+" fps");
            }
            var a=new ModernPhoneReflex(17);var b=new ModernPhoneReflex(17);a.Start();b.Start();
            for(int i=0;i<100;i++)
            {
                Check(a.TargetX==b.TargetX&&a.TargetY==b.TargetY&&a.TargetX>=.16&&a.TargetX<=.84&&a.TargetY>=.16&&a.TargetY<=.84,"Seeded targets stay in playable area "+i);
                int old=a.TargetVersion;Check(a.TryHit(a.TargetX,a.TargetY,old)&&!a.TryHit(a.TargetX,a.TargetY,old),"One target cannot reward stale event twice "+i);b.TryHit(b.TargetX,b.TargetY,b.TargetVersion);
            }
            Check(!a.TryHit(-1,-1,a.TargetVersion)&&!a.TryHit(double.NaN,a.TargetY,a.TargetVersion),"Miss and invalid position cannot score");
            double time=a.Remaining;a.Advance(-1);a.Advance(double.NaN);a.Advance(double.PositiveInfinity);Check(a.Remaining==time,"Invalid delta cannot change time");
            int version=a.TargetVersion;a.Pause();a.Advance(10);Check(a.Remaining==time&&!a.TryHit(a.TargetX,a.TargetY,version),"Paused model rejects time and hits");
            a.Resume();a.Advance(29.99);Check(a.TryHit(a.TargetX,a.TargetY,a.TargetVersion),"Final valid instant still accepts hit");a.Advance(.01);
            Check(a.State==ModernPhoneReflexState.Finished&&!a.TryHit(a.TargetX,a.TargetY,a.TargetVersion),"Deadline closes score window");
            int stale=a.TargetVersion;a.Start();Check(a.Score==0&&a.Remaining==30&&a.TargetVersion!=stale&&!a.TryHit(a.TargetX,a.TargetY,stale),"Restart invalidates previous round events");
        }
        [Serializable]private sealed class Report{public bool success;public string timestampUtc,scope;public string[] checks,screenshots;}
    }
}

