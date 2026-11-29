#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift
{
    // Packaged-player product acceptance. No component, I/O or automation on normal boot.
    public sealed class MetroProductSmoke : MonoBehaviour
    {
        readonly List<string> checks=new List<string>(),errors=new List<string>();
        MetroGame game;
        string reportPath,profileDirectory;
        int careerCompleted,peakActiveItems,peakViews;
        float endlessDistance,endlessSeconds;
        [Serializable] sealed class Report
        {
            public string unityVersion,utc,platform,ProfileDirectory;
            public bool success,batchMode,beforeSceneMuteApplied;
            public int careerCompleted,peakActiveItems,peakViews;
            public float endlessDistance,endlessSeconds;
            public string[] checks,errors;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            if(!Application.isBatchMode)return;
            var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"--metro-product-smoke-report");
            if(index<0||index+1>=args.Length)return;
            Application.runInBackground=true;Application.targetFrameRate=60;
            if(Application.isBatchMode)AudioListener.volume=0;
            var game=UnityEngine.Object.FindAnyObjectByType<MetroGame>();if(game)game.QaMode=true;
            var smoke=new GameObject("Packaged product acceptance").AddComponent<MetroProductSmoke>();
            smoke.game=game;smoke.reportPath=Path.GetFullPath(args[index+1]);
        }
        IEnumerator Start()
        {
            Application.logMessageReceived+=Log;
            for(int frame=0;frame<4;frame++)yield return null;
            try
            {
                Expect(game&&game.Product&&Application.version=="1.5.0","Packaged1.5.0 product session and saved scene load");
                Silent();
                profileDirectory=Path.Combine(Path.GetTempPath(),"MetroDrift-PlayerQA-"+Guid.NewGuid().ToString("N"));
                var product=game.Product;
                product.UseTestStore(profileDirectory,"{\"best\":88,\"wallet\":19,\"lastRun\":\"legacy-paid\"}");
                product.OpenHome();Flush();
                Expect(product.CurrentPage=="Home"&&product.Profile.LegacyBest==88&&product.Profile.Wallet==19,
                    "Native product uses an isolated migrated profile and real home page");
                product.HomeCareerButton.onClick.Invoke();Flush();
                Expect(product.CurrentPage=="Map"&&product.MapButtons.Length==12,"Native home career entry opens the saved twelve-station map");
                product.MapListButton.onClick.Invoke();Flush();
                Expect(product.CurrentPage=="Career"&&product.CareerButtons.Length==MetroProductCatalog.CareerCount&&
                    product.CareerButtons[0].interactable&&!product.CareerButtons[1].interactable,
                    "Native career menu exposes twelve saved rows with correct initial unlocks");
                int expectedWallet=19;
                for(int index=0;index<9;index++)
                {
                    if(index==0)product.CareerButtons[0].onClick.Invoke();else product.NextButton.onClick.Invoke();
                    Expect(game.Run.Mode==MetroMode.Career&&game.Run.Definition.CareerIndex==index&&game.Run.Phase==RunPhase.Running,
                        "Actual native career/next button starts level "+(index+1));
                    DriveCareerToResult(index);
                    Flush();
                    var summary=product.LastSummary;
                    Expect(game.Run.Won&&game.Run.Paid&&summary!=null&&summary.GoalCompleted&&summary.Stars>=1&&
                        product.LastSettlement.Applied&&product.SaveConfirmed,
                        "Packaged career "+(index+1)+" reaches its real goal and saves its earned result");
                    expectedWallet+=summary.Chips+MetroProductCatalog.FirstClearReward(index);
                    var saved=new MetroProfileStore(profileDirectory).Load();
                    Expect(saved.Wallet==expectedWallet&&saved.Level(index).Completed&&saved.Level(index).Stars==summary.Stars&&
                        (index+1==MetroProductCatalog.CareerCount||saved.IsUnlocked(index+1)),
                        "Native career "+(index+1)+" reward, stars and next unlock survive disk reload");
                    int wallet=product.Profile.Wallet;
                    product.Complete(summary);Flush();
                    Expect(!product.LastSettlement.Applied&&product.Profile.Wallet==wallet&&
                        new MetroProfileStore(profileDirectory).Load().Wallet==wallet,
                        "Repeated native result settlement cannot pay career "+(index+1)+" twice");
                    careerCompleted++;
                    if(index==0||index==3||index==6)Capture("-career-result-family-"+(index/3));
                    Silent();
                }
                product.ResultHomeButton.onClick.Invoke();Flush();
                Expect(product.CurrentPage=="Home","Actual native result home button returns to mode selection");
                product.HomeEndlessButton.onClick.Invoke();Flush();
                Expect(game.Run.Mode==MetroMode.Endless&&game.Run.Phase==RunPhase.Running,
                    "Actual native endless button starts seeded production content");
                int beforeEndlessWallet=product.Profile.Wallet;
                int poolAtWarmup=-1,choices=0;bool paused=false,captured=false;
                for(int tick=0;tick<120*700&&game.Run.Time<600&&game.Run.Phase!=RunPhase.Result;tick++)
                {
                    if(game.Run.Phase==RunPhase.PowerChoice)
                    {
                        Flush();float time=game.Run.Time,distance=game.Run.Distance;
                        game.Advance(1);Flush();
                        if(game.Run.Time!=time||game.Run.Distance!=distance)throw new Exception("Native power choice advances simulation.");
                        var selected=(PowerKind)(choices%3);
                        game.powerButtons[(int)selected].onClick.Invoke();Flush();
                        if(game.Run.Phase!=RunPhase.Running||game.Run.Effects[(int)selected]<=0)
                            throw new Exception("Actual native power card did not activate its distinct effect.");
                        if(selected==PowerKind.Magnet||selected==PowerKind.Double)
                        {
                            var field=game.presentation.PowerVisuals;
                            var active=field.transform.Find("Board power fields").GetComponentsInChildren<LineRenderer>()
                                .Where(line=>line.enabled&&line.gameObject.activeInHierarchy).ToArray();
                            if(active.Length==0||active.Any(line=>!line.sharedMaterial.shader.isSupported))
                                throw new Exception("Packaged active board field has no supported shader.");
                        }
                        choices++;
                    }
                    if(!paused&&game.Run.Time>8)
                    {
                        game.Pause();Flush();float time=game.Run.Time,distance=game.Run.Distance;
                        var effects=(float[])game.Run.Effects.Clone();
                        for(int frame=0;frame<120;frame++)game.Advance(1f/120);
                        Flush();
                        Expect(game.Run.Phase==RunPhase.Paused&&game.Run.Time==time&&game.Run.Distance==distance&&
                            game.Run.Effects.SequenceEqual(effects),"Native product pause freezes movement and all powers");
                        game.actionButton.onClick.Invoke();
                        Expect(game.Run.Phase==RunPhase.Countdown,"Native product resume invokes the real countdown button");
                        for(int frame=0;frame<365;frame++)game.Advance(1f/120);
                        Expect(game.Run.Phase==RunPhase.Running&&game.Run.Time<time+.1f,
                            "Native three-second countdown resumes without charging paused time");
                        paused=true;
                    }
                    DriveEndless(game.Run);game.Advance(1f/120);
                    if(tick%8==0)
                    {
                        Flush();var run=game.Run;var pool=game.presentation.RoutePool;
                        if(run.Items.Count>MetroChunkCatalog.MaxActiveItems||pool.ActiveCount!=run.Items.Count||
                            run.Items.Select(item=>item.instanceId).Distinct().Count()!=run.Items.Count)
                            throw new Exception("Native endless source/view budget or stable identity failed.");
                        peakActiveItems=Math.Max(peakActiveItems,run.Items.Count);peakViews=Math.Max(peakViews,pool.ActiveCount);
                        if(run.Time>=300&&poolAtWarmup<0)poolAtWarmup=pool.CreatedCount;
                        if(!captured&&run.Time>30){Capture("-endless");captured=true;}
                    }
                }
                Flush();
                Expect(game.Run.Phase!=RunPhase.Result&&game.Run.Time>=600&&choices>=10&&
                    game.Run.CurrentSpeed<=18.001f,"Native endless survives ten active simulated minutes with recurring real card choices");
                Expect(poolAtWarmup>=0&&game.presentation.RoutePool.CreatedCount==poolAtWarmup,
                    "Packaged endless view pool remains stable after its five-minute simulation warmup");
                endlessDistance=game.Run.Distance;endlessSeconds=game.Run.Time;
                game.Pause();Flush();product.PauseHomeButton.onClick.Invoke();Flush();
                Expect(game.Run.Phase==RunPhase.Result&&game.Run.EndReason==MetroEndReason.Abandoned&&game.Run.Paid&&
                    product.CurrentPage=="Home"&&product.SaveConfirmed&&product.LastSettlement.Applied,
                    "Actual native pause-home button ends and settles endless before navigating home");
                var finalProfile=new MetroProfileStore(profileDirectory).Load();
                Expect(finalProfile.Wallet==beforeEndlessWallet+game.Run.Chips&&finalProfile.EndlessBest==game.Run.Score&&
                    finalProfile.EndlessDistance>=endlessDistance-.01f&&finalProfile.LegacyBest==88&&
                    Enumerable.Range(0,9).All(index=>finalProfile.Level(index).Completed),
                    "Native endless settlement reload preserves wallet, distinct rekor and all career progress");
                VerifyProgressionMenus();
                Silent();Expect(errors.Count==0,"No packaged product errors or exceptions");
            }
            catch(Exception exception){errors.Add(exception.ToString());}
            Application.logMessageReceived-=Log;
            // Keep the isolated profile until AFTER process exit: quit/suspend saving may
            // still run. The parent checks this GUID temp path before post-process cleanup.
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath,JsonUtility.ToJson(new Report{unityVersion=Application.unityVersion,
                utc=DateTime.UtcNow.ToString("o"),platform=Application.platform.ToString(),ProfileDirectory=profileDirectory,
                success=errors.Count==0,batchMode=Application.isBatchMode,beforeSceneMuteApplied=MetroAudioPolicy.BatchBeforeSceneLoadApplied,careerCompleted=careerCompleted,peakActiveItems=peakActiveItems,peakViews=peakViews,
                endlessDistance=endlessDistance,endlessSeconds=endlessSeconds,checks=checks.ToArray(),errors=errors.ToArray()},true));
            Application.Quit(errors.Count==0?0:1);
        }
        void DriveCareerToResult(int index)
        {
            bool captured=false;
            for(int tick=0;tick<120*180&&game.Run.Phase!=RunPhase.Result;tick++)
            {
                if(game.Run.Phase==RunPhase.PowerChoice)game.powerButtons[(int)PowerKind.Double].onClick.Invoke();
                DriveCareer(game.Run,index,game.route.finish);game.Advance(1f/120);
                if(tick%8!=0)continue;
                Flush();
                if(!captured&&game.Run.Distance>50&&(index==0||index==3||index==6))
                {Capture("-career-family-"+(index/3));captured=true;}
            }
            if(!game.Run.Won)throw new Exception("Packaged career "+index+" failed at "+game.Run.Distance+": "+game.Run.Reason+
                " goal="+game.Run.GoalProgress+"/"+game.Run.GoalTarget);
        }
        static void DriveCareer(MetroRun run,int index,float repeatLength)
        {
            int lane;float local;
            if(index<2)
            {
                local=run.Distance%repeatLength;
                lane=local<64?0:local<87?-1:local<122?1:local<151?0:local<188?-1:local<216?1:local<259?0:local<287?-1:local<326?1:-1;
                if(local>=75.5f&&local<87)lane=0;if(local>=124&&local<134)lane=-1;if(local>=264&&local<276)lane=0;
                if(index==1&&run.Distance<repeatLength)lane=-lane;
            }
            else
            {
                var patterns=MetroProductCatalog.CareerPatterns(index);
                int pattern=patterns[Math.Min(patterns.Count-1,(int)(run.Distance/MetroChunkCatalog.Length))];
                local=run.Distance%MetroChunkCatalog.Length;lane=MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(local);
                if(run.Definition.Goal==MetroCareerGoal.RoofDistance)
                {if(pattern==2)lane=0;if(pattern==5)lane=1;if(pattern==8)lane=local<72?1:0;}
                if(run.Definition.Goal==MetroCareerGoal.HazardClears)
                {if(pattern==1||pattern==8)lane=-1;if(pattern==3)lane=0;if(pattern==6)lane=1;}
            }
            Move(run,lane);
            foreach(var item in run.Items)
            {
                if(item.lane!=lane)continue;float ahead=item.z-run.Distance;
                float duckLead=index<2?2:run.CurrentSpeed*.20f;
                if((item.kind==ItemKind.Tunnel||item.kind==ItemKind.Overhead)&&ahead<=duckLead&&ahead>(index<2?1:duckLead-.6f))run.Duck();
                float jumpLead=index<2?3:run.CurrentSpeed*.30f;
                if((item.kind==ItemKind.Barrier||item.kind==ItemKind.LuggageCart)&&ahead<=jumpLead&&ahead>.9f)run.Jump();
            }
        }
        static void DriveEndless(MetroRun run)
        {
            float local=run.Distance%MetroChunkCatalog.Length;
            int pattern=run.CurrentChunkPattern;
            Move(run,MetroChunkCatalog.Descriptor(pattern).SafeLaneAt(local));
        }
        static void Move(MetroRun run,int lane)
        {if(Mathf.Abs(run.X-run.Target)<.001f&&run.Target!=lane)run.Move(lane>run.Target?1:-1);}
        void VerifyProgressionMenus()
        {
            var product=game.Product;
            product.HomeMissionsButton.onClick.Invoke();Flush();
            Expect(product.CurrentPage=="Missions"&&product.MissionClaimButtons.Length==3,
                "Actual native mission menu exposes three persisted mission slots");
            int slot=Array.FindIndex(product.MissionClaimButtons,button=>button.interactable);
            if(slot<0)throw new Exception("No real mission became claimable after actual career/endless progress.");
            int before=product.Profile.Wallet;
            product.MissionClaimButtons[slot].onClick.Invoke();Flush();int after=product.Profile.Wallet;
            product.MissionClaimButtons[slot].onClick.Invoke();Flush();
            Expect(after>before&&product.Profile.Wallet==after&&new MetroProfileStore(profileDirectory).Load().Wallet==after,
                "Native mission reward button pays once and saves the real wallet");
            product.MissionBackButton.onClick.Invoke();product.HomeGarageButton.onClick.Invoke();Flush();
            Expect(product.CurrentPage=="Garage"&&product.GaragePreviews.Length==3&&product.GaragePreviews.All(image=>image&&image.sprite),
                "Native garage loads all three packaged neon board previews");
            string board=MetroBoardCatalog.Id(1);
            product.GarageButtons[1].onClick.Invoke();Flush();product.GarageButtons[1].onClick.Invoke();Flush();
            var saved=new MetroProfileStore(profileDirectory).Load();
            Expect(saved.OwnedBoards.Contains(board)&&saved.EquippedBoardId==board,
                "Actual native garage purchase/equip buttons persist cosmetic ownership and selection");
            product.GarageBackButton.onClick.Invoke();product.HomeSettingsButton.onClick.Invoke();Flush();
            Expect(product.CurrentPage=="Settings"&&product.MusicSlider&&product.SfxSlider,
                "Native settings menu opens without changing the player's audio preferences");
            Capture("-settings");product.SettingsBackButton.onClick.Invoke();Flush();
        }
        void Flush(){game.presentation.Sync(game.Run);game.SendMessage("UpdateUI");Canvas.ForceUpdateCanvases();}
        void Expect(bool condition,string name){if(!condition)throw new Exception(name);checks.Add(name);}
        static void Silent(){if(!Application.isBatchMode||!MetroAudioPolicy.BatchBeforeSceneLoadApplied||AudioListener.volume!=0)throw new Exception("Native acceptance requires batch mode with muted output; interactive audio is never changed.");}
        void Log(string condition,string stack,LogType type)
        {if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)errors.Add(condition+"\n"+stack);}
        void Capture(string suffix)
        {
            Flush();var camera=game.presentation.followCamera;var canvas=game.safeArea.GetComponentInParent<Canvas>();
            var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance,aspect=camera.aspect;
            var old=camera.targetTexture;var active=RenderTexture.active;var texture=new RenderTexture(430,860,24);
            var bitmap=new Texture2D(430,860,TextureFormat.RGB24,false);
            try
            {
                canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=.5f;camera.aspect=.5f;
                camera.targetTexture=texture;Canvas.ForceUpdateCanvases();camera.Render();RenderTexture.active=texture;
                bitmap.ReadPixels(new Rect(0,0,430,860),0,0);bitmap.Apply();Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
                File.WriteAllBytes(Path.Combine(Path.GetDirectoryName(reportPath),Path.GetFileNameWithoutExtension(reportPath)+suffix+".png"),bitmap.EncodeToPNG());
            }
            finally
            {
                camera.targetTexture=old;RenderTexture.active=active;texture.Release();Destroy(texture);Destroy(bitmap);
                canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.aspect=aspect;
            }
        }
    }
}
#endif
