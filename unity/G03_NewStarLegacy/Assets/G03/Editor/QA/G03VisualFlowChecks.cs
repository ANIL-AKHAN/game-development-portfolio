using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using G03.Modern;
using UnityEngine;
using UnityEngine.UI;

namespace G03.Editor
{
    // Runs only from the Editor QA harness. Never uses the player's persistent directory.
    public static class G03VisualFlowChecks
    {
        private static readonly List<string> checks=new List<string>();
        private static readonly List<string> screenshots=new List<string>();
        private static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,".."));
        private static string Output=>Path.Combine(Root,"Tools/VisualFlowQA");
        private static string runDirectory;
        private static void Check(bool valid,string name)
        {if(!valid)throw new Exception("Visual flow: "+name);checks.Add(name);}
        private static void SetStore(ModernApplication app,ModernStore store)
        {typeof(ModernApplication).GetField("<Store>k__BackingField",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(app,store);}
        private static ModernStore FreshStore(ModernApplication app,string name)
        {var store=new ModernStore(Path.Combine(runDirectory,name));SetStore(app,store);return store;}
        public static void Run(ModernApplication app)
        {
            G03VisualFlowRegression.RequireJerseyShader();
            checks.Clear();screenshots.Clear();Directory.CreateDirectory(Output);
            runDirectory=Path.Combine(Root,"Library/G03QA/visual-flow-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(runDirectory);
            var previousStore=app.Store;bool enabled=app.enabled;app.enabled=false;
            var motionField=typeof(ModernApplication).GetField("motion",BindingFlags.Instance|BindingFlags.NonPublic);
            bool previousMotion=(bool)motionField.GetValue(app);motionField.SetValue(app,true);
            var suspendedField=typeof(ModernApplication).GetField("presentationSuspended",BindingFlags.Instance|BindingFlags.NonPublic);
            bool previousSuspended=(bool)suspendedField.GetValue(app);suspendedField.SetValue(app,false);
            try
            {
                foreach(bool expansion in new[]{false,true})foreach(string origin in new[]{"Kariyer","Telefon"})Routes(app,expansion,origin);
                ReducedMotion(app);PresentationLifecycle(app);
                foreach(int weather in new[]{0,1,2,3})ResultLoop(app,weather);
                FailedSaveRetry(app);
                SeparateModes(app);
                CanonicalIdentity(app);GalleryIdentity(app);Layout(app);LargeText(app);
                File.WriteAllText(Path.Combine(Output,"flow-results.json"),JsonUtility.ToJson(new Report{success=true,checks=checks.ToArray(),screenshots=screenshots.ToArray(),timestampUtc=DateTime.UtcNow.ToString("o"),scope="Isolated Unity actual uGUI raycasts, presentation clock, league/cup/practice ownership, disk failure/retry and reload. Offscreen layouts are not physical dp/pt or human/device acceptance."},true));
                Debug.Log("G03 visual flow PASS: "+checks.Count);
            }
            finally{SetStore(app,previousStore);motionField.SetValue(app,previousMotion);suspendedField.SetValue(app,previousSuspended);app.enabled=enabled;}
        }
        private static void Routes(ModernApplication app,bool expansion,string origin)
        {
            FreshStore(app,"route-"+expansion+"-"+origin);
            var profile=new ModernProfile{matches=2,coins=421};var m=new ModernMatch(profile);profile.shirtNumber=17;profile.clubId=1;
            if(expansion)ModernExpansionCareer.Activate(profile);
            app.SetFixture(m,origin);
            if(origin=="Telefon")app.OpenPhoneApp("Home");
            string label=origin=="Telefon"?"MAÇ HAZIRLIĞI":"MAÇA BAŞLA";
            G03ClubChecks.Click(app,label);
            Check(m.Phase==ModernPhase.Home&&G03ClubChecks.HasButton(app,"SAHAYA ÇIK"),"Actual "+origin+" entry reaches preparation without starting match / expansion="+expansion);
            var context=app.PreparationContext;
            Check(context!=null&&context.Weather==m.Weather&&context.Opponent==ModernCareer.Opponent(profile)&&context.Week==ModernCareer.Week(profile)&&context.ShirtNumber==17&&context.ClubId==1&&context.Wallet==421,"Preparation snapshots the actual owner, fixture and identity / "+origin+expansion);
            app.CancelMatchPreparation();
            Check(app.Tab==origin&&m.Phase==ModernPhase.Home&&!app.MatchTransitionActive,"Cancel returns to the entry screen / "+origin+expansion);
            if(origin=="Telefon")Check(app.PhoneApp=="Home","Phone cancel preserves phone home / "+expansion);
            app.BeginMatchPreparation(origin);var start=G03ClubChecks.Find(app,"SAHAYA ÇIK");G03ClubChecks.Click(app,"SAHAYA ÇIK");
            Check(app.MatchTransitionActive&&m.Phase==ModernPhase.Home,"Short presentation precedes Receive / "+origin+expansion);
            var activeContext=app.PreparationContext;app.BeginMatchPreparation(origin=="Telefon"?"Kariyer":"Telefon");app.CancelMatchPreparation();
            Check(app.MatchTransitionActive&&ReferenceEquals(activeContext,app.PreparationContext),"Stale entry/back callbacks cannot replace an active presentation context / "+origin+expansion);
            app.AdvanceMatchPresentation(float.NaN);app.AdvanceMatchPresentation(float.PositiveInfinity);app.AdvanceMatchPresentation(-1);
            Check(m.Phase==ModernPhase.Home&&app.MatchTransitionActive,"Invalid presentation clock input cannot start a match / "+origin+expansion);
            m.Advance(15);app.AdvanceMatchPresentation(.14f);
            Check(m.Phase==ModernPhase.Home&&m.Time==0,"Presentation cannot consume the first-touch timing window / "+origin+expansion);
            app.SkipMatchTransition();string id=m.MatchId;
            Check(!app.MatchTransitionActive&&m.Phase==ModernPhase.Receive&&m.Time==0&&!String.IsNullOrEmpty(id),"Skip starts one fresh Receive window / "+origin+expansion);
            start.onClick.Invoke();app.SkipMatchTransition();app.AdvanceMatchPresentation(1);
            Check(m.MatchId==id&&m.Time==0&&m.Phase==ModernPhase.Receive,"Repeated start/skip callback cannot create another match / "+origin+expansion);
            Check(context.Weather==m.Weather&&context.Opponent==ModernCareer.Opponent(profile),"Pre-match snapshot remains unchanged at kickoff / "+origin+expansion);
        }
        private static void PresentationLifecycle(ModernApplication app)
        {
            FreshStore(app,"presentation-lifecycle");var m=new ModernMatch();app.SetFixture(m);app.BeginMatchPreparation("Kariyer");G03ClubChecks.Click(app,"SAHAYA ÇIK");
            var focus=typeof(ModernApplication).GetMethod("OnApplicationFocus",BindingFlags.Instance|BindingFlags.NonPublic);
            focus.Invoke(app,new object[]{false});app.AdvanceMatchPresentation(1);app.SkipMatchTransition();
            Check(m.Phase==ModernPhase.Home&&m.Time==0&&app.MatchTransitionActive,"Focus loss suspends presentation and blocks hidden kickoff");
            focus.Invoke(app,new object[]{true});app.AdvanceMatchPresentation(.31f);
            Check(m.Phase==ModernPhase.Receive&&m.Time==0,"Focus return resumes presentation with a fresh first-touch window");
            var pause=typeof(ModernApplication).GetMethod("OnApplicationPause",BindingFlags.Instance|BindingFlags.NonPublic);
            double time=m.Time;pause.Invoke(app,new object[]{true});m.Advance(5);
            Check(m.Paused&&m.Time==time,"Background event after kickoff pauses actual football time");
            pause.Invoke(app,new object[]{false});G03ClubChecks.Click(app,"DEVAM ET");
            Check(!m.Paused&&m.Time==time,"Explicit resume returns without consuming football time");
        }
        private static void ReducedMotion(ModernApplication app)
        {
            FreshStore(app,"reduced-motion");
            var motion=typeof(ModernApplication).GetField("motion",BindingFlags.Instance|BindingFlags.NonPublic);bool previous=(bool)motion.GetValue(app);
            try
            {
                foreach(bool reduced in new[]{false,true})
                {
                    motion.SetValue(app,!reduced);var m=new ModernMatch();app.SetFixture(m);app.BeginMatchPreparation("Kariyer");G03ClubChecks.Click(app,"SAHAYA ÇIK");
                    app.AdvanceMatchPresentation(reduced?.04f:.14f);
                    Check(m.Phase==ModernPhase.Home,"Presentation retains a readable pre-start stage / reduced="+reduced);
                    app.AdvanceMatchPresentation(reduced?.07f:.17f);
                    Check(m.Phase==ModernPhase.Receive&&m.Time==0&&!app.MatchTransitionActive,"Deterministic presentation completes at requested duration without football elapsed time / reduced="+reduced);
                    m.Advance(1.6);Check(m.FirstTouch(.1),"First-touch rule is unchanged by reduced motion / "+reduced);
                }
            }
            finally{motion.SetValue(app,previous);}
        }
        private static ModernMatch CompleteLeague(int weather)
        {
            var m=new ModernMatch(new ModernProfile{matches=weather,coins=421});m.Start();Complete(m);return m;
        }
        private static void Complete(ModernMatch m)
        {
            m.Paused=false;
            for(int i=0;i<8&&m.Phase!=ModernPhase.Summary;i++)
            {if(m.Phase==ModernPhase.Result)m.Next();else m.Advance(60);}
            if(m.Phase!=ModernPhase.Summary)throw new Exception("QA match did not reach Summary: "+m.Phase);
        }
        private static void ResultLoop(ModernApplication app,int weather)
        {
            var store=FreshStore(app,"result-"+weather);var m=CompleteLeague(weather);app.SetFixture(m);
            int played=m.Profile.matches,coins=m.Profile.coins,reward=m.Reward,goals=m.Goals,home=m.TeamHomeScore,away=m.OpponentGoals;double rating=m.PlayerRating;
            string id=m.MatchId,opponent=ModernCareer.Opponent(m.Profile);var oldWeather=m.Weather;
            Check(G03ClubChecks.HasButton(app,"TELEFONA DÖN"),"League summary offers direct phone continuation / "+oldWeather);
            var finish=G03ClubChecks.Find(app,"TELEFONA DÖN");G03ClubChecks.Click(app,"TELEFONA DÖN");
            var result=app.LastPresentationResult;
            Check(m.Phase==ModernPhase.Home&&app.Tab=="Telefon"&&app.PhoneApp=="Home"&&m.Profile.matches==played+1&&m.Profile.coins==coins+reward,"Summary commits once and returns to phone / "+oldWeather);
            Check(result!=null&&result.matchId==id&&result.mode=="LİG"&&result.home==home&&result.away==away&&result.goals==goals&&Math.Abs(result.rating-rating)<1e-8&&result.weather==(int)oldWeather&&result.opponent==opponent,"Phone result contains the actual played match, not next fixture / "+oldWeather);
            Check(m.Weather==MatchWeather.ForMatch(played+1)&&m.Weather!=oldWeather,"Next weather advances separately from played weather / "+oldWeather);
            finish.onClick.Invoke();app.ContinueMatchResult();
            Check(m.Profile.matches==played+1&&m.Profile.coins==coins+reward&&m.Profile.lastReward==id,"Repeated result continuation cannot grant a second reward / "+oldWeather);
            var reloaded=store.Load();
            Check(reloaded.Profile.matches==played+1&&reloaded.Profile.coins==coins+reward&&reloaded.LastPresentationResult!=null&&reloaded.LastPresentationResult.matchId==id&&reloaded.LastPresentationResult.weather==(int)oldWeather,"Result and reward survive actual isolated disk reload / "+oldWeather);
            app.SetFixture(reloaded,"Telefon");app.OpenPhoneApp("Home");
            Check(G03ClubChecks.HasTextContaining(app,home+" : "+away)&&G03ClubChecks.HasButton(app,"MAÇ HAZIRLIĞI"),"Reloaded phone shows actual result and a separate next-match action / "+oldWeather);
        }
        private static void FailedSaveRetry(ModernApplication app)
        {
            var m=CompleteLeague(1);app.SetFixture(m);int played=m.Profile.matches,coins=m.Profile.coins,reward=m.Reward;string id=m.MatchId;
            string blocker=Path.Combine(runDirectory,"blocked-parent");File.WriteAllText(blocker,"QA intentionally blocks directory creation");SetStore(app,new ModernStore(blocker));
            app.ContinueMatchResult();
            Check(m.Profile.matches==played+1&&m.Profile.coins==coins+reward,"Save failure keeps the single committed reward in memory");
            Check(G03ClubChecks.HasButton(app,"KAYDI YENİDEN DENE")&&G03ClubChecks.HasTextContaining(app,"Kayıt"),"Disk write failure is visible and exposes retry");
            app.ContinueMatchResult();
            Check(m.Profile.matches==played+1&&m.Profile.coins==coins+reward,"Repeated failed save does not repeat Finish");
            var store=FreshStore(app,"recovered-write");G03ClubChecks.Click(app,"KAYDI YENİDEN DENE");
            var restored=store.Load();
            Check(restored.Profile.lastReward==id&&restored.Profile.matches==played+1&&restored.Profile.coins==coins+reward&&restored.LastPresentationResult!=null&&restored.LastPresentationResult.matchId==id,"Actual retry writes the pending result once and survives reload");
            Check(app.Tab=="Telefon"&&!G03ClubChecks.HasButton(app,"KAYDI YENİDEN DENE"),"Successful retry leaves pending state and reaches phone");
        }
        private static void SeparateModes(ModernApplication app)
        {
            FreshStore(app,"practice");var owner=new ModernMatch(new ModernProfile{matches=3,coins=425,goals=2});owner.Profile.clubId=1;owner.Profile.shirtNumber=17;app.SetFixture(owner);
            int played=owner.Profile.matches,goals=owner.Profile.goals,coins=owner.Profile.coins;
            Check(app.StartStandalone(ModernChallenges.Practice[0],true),"Practice starts through actual application route");
            Check(ReferenceEquals(app.Match,owner)&&app.PreparationContext!=null&&app.PreparationContext.Mode=="ANTRENMAN","Practice enters the shared owner preparation before creating an isolated fixture");
            G03ClubChecks.Click(app,"SAHAYA ÇIK");app.SkipMatchTransition();Complete(app.Match);app.Render();app.ContinueMatchResult();
            Check(ReferenceEquals(app.Match,owner)&&owner.Profile.matches==played&&owner.Profile.goals==goals&&owner.Profile.coins==coins,"Practice result returns owner without league progress or coins");
            Check(app.LastPresentationResult!=null&&app.LastPresentationResult.mode=="ANTRENMAN","Phone distinguishes actual practice result from a league match");
            FreshStore(app,"cup");owner=new ModernMatch(new ModernProfile{matches=3,coins=425,goals=2});owner.Profile.clubId=1;owner.Profile.shirtNumber=17;ModernExpansionCareer.Activate(owner.Profile);ModernExpansionCareer.EnterTournament(owner.Profile,0);app.SetFixture(owner);
            played=owner.Profile.matches;goals=owner.Profile.goals;app.StartTournamentMatch();
            Check(ReferenceEquals(app.Match,owner)&&app.PreparationContext!=null&&app.PreparationContext.Mode=="KUPA"&&app.PreparationContext.Wallet==425,"Cup enters the shared preparation with the actual owner wallet");
            G03ClubChecks.Click(app,"SAHAYA ÇIK");app.SkipMatchTransition();Complete(app.Match);app.Render();
            Check(G03ClubChecks.HasText(app,"425"),"Cup summary displays career owner wallet instead of fixture clone");app.ContinueMatchResult();
            Check(ReferenceEquals(app.Match,owner)&&owner.Profile.matches==played&&owner.Profile.goals==goals,"Cup result cannot advance league week or league goals");
            Check(app.LastPresentationResult!=null&&app.LastPresentationResult.mode=="KUPA","Phone labels cup result separately");
        }
        private static void Capture(ModernApplication app,string name,int width,int height,bool notch=false)
        {
            foreach(var fade in app.GetComponentsInChildren<ModernPanelFade>())fade.Advance(1);
            string key="visual-flow-"+name+"-"+width+"x"+height+(notch?"-notch":"");
            G03ClubChecks.Capture(app,key,width,height,notch,Check);string file="modern-club-"+key+".png";
            File.Copy(Path.Combine(Root,"Tools",file),Path.Combine(Output,file),true);screenshots.Add(file);
        }
        private static string MeshSignature(ModernFootballer3D actor)
        {
            var parts=new List<string>();
            foreach(var skin in actor.ClipBindingRoot.GetComponentsInChildren<SkinnedMeshRenderer>())if(skin.sharedMesh)parts.Add(skin.sharedMesh.name+":"+skin.sharedMesh.vertexCount);
            parts.Sort(StringComparer.Ordinal);return String.Join(";",parts);
        }
        private static void CanonicalIdentity(ModernApplication app)
        {
            FreshStore(app,"canonical-identity");var m=new ModernMatch();m.Profile.shirtNumber=17;m.Profile.clubId=1;app.SetFixture(m);
            var portrait=app.GetComponentInChildren<ModernPortrait>();Check(portrait!=null,"Career renders a canonical character portrait rather than an unrelated hero photograph");
            portrait.Prepare3D();var actor=portrait.CanonicalActor;
            Check(actor!=null&&actor.UsesSkinnedHuman&&actor.SourceBoneCount>=24,"Career portrait uses the actual skinned footballer rig");
            PrintSurface(actor);
            Check(actor.ShirtNumber==17&&actor.ClubId==1,"Career portrait displays actual owner number and club");
            string signature=MeshSignature(actor);int bones=actor.SourceBoneCount;
            Capture(app,"identity-career",430,860);m.Start();app.Render();Canvas.ForceUpdateCanvases();app.Pitch.Prepare3D();var field=app.Pitch.Stadium.Player;
            Check(field.UsesSkinnedHuman&&field.SourceBoneCount==bones&&MeshSignature(field)==signature,"Pitch and career use the same skinned geometry and bone set");
            Check(field.ShirtNumber==17&&field.ClubId==1,"Pitch preserves the same number and club as the portrait");
            Capture(app,"identity-field",430,860);Complete(m);app.Render();app.ContinueMatchResult();
            portrait=app.GetComponentInChildren<ModernPortrait>();portrait.Prepare3D();actor=portrait.CanonicalActor;
            Check(actor.ShirtNumber==17&&actor.ClubId==1&&MeshSignature(actor)==signature,"Post-match phone retains the same actual footballer identity");Capture(app,"identity-phone",430,860);
            m.Profile.shirtNumber=7;m.Profile.clubId=0;app.Render();portrait=app.GetComponentInChildren<ModernPortrait>();portrait.Prepare3D();actor=portrait.CanonicalActor;
            Check(actor.ShirtNumber==7&&actor.ClubId==0,"A changed club or shirt number reaches a newly rendered phone portrait");
        }
        private static void Layout(ModernApplication app)
        {
            FreshStore(app,"layout");
            foreach(var size in new[]{new Vector2Int(360,640),new Vector2Int(430,860),new Vector2Int(430,932)})
            {
                bool notch=size.y==932;var m=new ModernMatch();m.Profile.shirtNumber=17;m.Profile.clubId=1;app.SetFixture(m);Capture(app,"career",size.x,size.y,notch);
                app.BeginMatchPreparation("Kariyer");Capture(app,"preparation",size.x,size.y,notch);app.CancelMatchPreparation();
                app.OpenPhoneApp("Home");Capture(app,"phone-before",size.x,size.y,notch);
                m=CompleteLeague(1);app.SetFixture(m);Capture(app,"summary",size.x,size.y,notch);app.ContinueMatchResult();Capture(app,"phone-result",size.x,size.y,notch);
            }
        }
        private static void GalleryIdentity(ModernApplication app)
        {
            FreshStore(app,"gallery-identity");var m=new ModernMatch();m.Profile.shirtNumber=17;m.Profile.clubId=1;
            app.SetFixture(m);app.OpenPhoneApp("Gallery");
            var portraits=app.GetComponentsInChildren<ModernPortrait>();
            Check(portraits.Length==6,"Gallery contains six current canonical views rather than unrelated photographs");
            var views=new HashSet<int>();var uniforms=new HashSet<int>();
            foreach(var portrait in portraits)
            {
                portrait.Prepare3D();views.Add(portrait.View);uniforms.Add(portrait.Outfit);
                Check(portrait.KitPreview&&portrait.CanonicalActor.ShirtNumber==17&&portrait.CanonicalActor.ClubId==1,"Gallery view exposes the actual current shirt and club / view="+portrait.View+" outfit="+portrait.Outfit);
            }
            Check(views.Count==3&&uniforms.Count==3,"Gallery has front, quarter and back views plus three actual shirt variants");
            Capture(app,"gallery-current-views",430,860);Capture(app,"gallery-current-views",360,640);
            app.OpenPhonePhoto(2);Capture(app,"gallery-back-number",430,860);
        }
        private static bool Same<T>(T[] a,T[] b)
        {if(a.Length!=b.Length)return false;for(int i=0;i<a.Length;i++)if(!EqualityComparer<T>.Default.Equals(a[i],b[i]))return false;return true;}
        private static void PrintSurface(ModernFootballer3D actor)
        {
            Check(actor.UsesSurfaceJerseyPrint,"Shirt identity is rendered on the actual skinned jersey surface");
            Check(actor.GetComponentsInChildren<TextMesh>().Length==0,"Shirt name and number have no detached text geometry");
            var source=actor.JerseyOriginalMesh;var mesh=actor.JerseySurfaceRenderer.sharedMesh;
            Check(source&&mesh&&source!=mesh&&source.isReadable,"Runtime jersey projection owns a readable clone rather than mutating the source asset");
            Check(Same(source.vertices,mesh.vertices)&&Same(source.normals,mesh.normals)&&Same(source.tangents,mesh.tangents),"Identity UV3 leaves every source vertex, normal and tangent unchanged");
            Check(Same(source.boneWeights,mesh.boneWeights)&&Same(source.bindposes,mesh.bindposes),"Identity UV3 preserves all original bone weights and bind poses");
            bool topology=source.subMeshCount==mesh.subMeshCount;
            for(int i=0;topology&&i<source.subMeshCount;i++)topology=source.GetTopology(i)==mesh.GetTopology(i)&&Same(source.GetIndices(i),mesh.GetIndices(i));
            Check(topology,"Identity UV3 preserves original submesh topology and every index");
            var uv=new List<Vector4>();mesh.GetUVs(2,uv);
            Check(uv.Count==source.vertexCount&&uv.Exists(p=>p.sqrMagnitude>0),"Every jersey vertex carries a neutral surface projection coordinate");
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");int rebuilds=0;
            Action<Font> rebuilt=f=>{if(f==font)rebuilds++;};Font.textureRebuilt+=rebuilt;
            try
            {
                foreach(int size in new[]{96,144,192})
                {font.RequestCharactersInTexture("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789ÇĞİÖŞÜçğıöşü",size,FontStyle.Italic);if(rebuilds>0)break;}
                Check(rebuilds>0,"Font stress actually rebuilds the shared atlas rather than assuming a callback occurred");
                CharacterInfo unchangedOne,unchangedSeven;
                Material unchangedInk=null;foreach(var material in actor.JerseySurfaceRenderer.sharedMaterials)if(material.shader.name=="G03/JerseyIdentity"){unchangedInk=material;break;}
                var unchangedRectangles=unchangedInk==null?new Vector4[0]:unchangedInk.GetVectorArray("_GlyphRect");
                Check(actor.ShirtNumber==17&&font.GetCharacterInfo('1',out unchangedOne,192,FontStyle.Bold)&&font.GetCharacterInfo('7',out unchangedSeven,192,FontStyle.Bold)&&unchangedInk&&unchangedInk.GetTexture("_GlyphAtlas")==font.material.mainTexture&&unchangedRectangles.Length==10&&unchangedRectangles[0].z>0&&unchangedRectangles[1].z>0,"Unchanged shirt 17 survives an actual atlas rebuild without requiring a number toggle");
                actor.SetShirtNumber(7);actor.SetShirtNumber(17);
                CharacterInfo one,seven;
                Check(font.GetCharacterInfo('1',out one,192,FontStyle.Bold)&&font.GetCharacterInfo('7',out seven,192,FontStyle.Bold),"Jersey glyphs remain ready after unrelated dynamic-font atlas pressure and number changes");
                Material ink=null;foreach(var material in actor.JerseySurfaceRenderer.sharedMaterials)if(material.shader.name=="G03/JerseyIdentity"){ink=material;break;}
                var rectangles=ink==null?new Vector4[0]:ink.GetVectorArray("_GlyphRect");
                Check(ink&&ink.GetTexture("_GlyphAtlas")==font.material.mainTexture&&rectangles.Length==10&&rectangles[0].z>0&&rectangles[1].z>0&&rectangles[7].z>0&&rectangles[8].z>0,"Surface ink keeps a current atlas and both front/back digits after font rebuild");
            }
            finally{Font.textureRebuilt-=rebuilt;}
        }
        private static void LargeText(ModernApplication app)
        {
            FreshStore(app,"large-text");
            app.SetFixture(new ModernMatch());app.BeginMatchPreparation("Kariyer");
            var panel=(RectTransform)typeof(ModernApplication).GetField("modal",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app);
            foreach(var label in panel.GetComponentsInChildren<Text>())
            {label.fontSize=Mathf.CeilToInt(label.fontSize*1.3f);label.resizeTextForBestFit=false;}
            Capture(app,"preparation-text130",360,640);app.CancelMatchPreparation();
            var done=CompleteLeague(1);app.SetFixture(done);
            foreach(var label in app.GetComponentsInChildren<Text>())
            {label.fontSize=Mathf.CeilToInt(label.fontSize*1.3f);label.resizeTextForBestFit=false;}
            Capture(app,"summary-text130",360,640);
        }
        [Serializable]private sealed class Report
        {public bool success;public string timestampUtc,scope;public string[] checks,screenshots;}
    }
}
