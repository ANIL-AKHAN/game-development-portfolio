using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MetroDrift.Editor
{
    public static partial class MetroStreetChecks
    {
        public static IEnumerable<string> MapScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;var view=game.presentation;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Map-QA-"+Guid.NewGuid().ToString("N"));
            float aspect=view.followCamera.aspect;
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":11}");product.OpenHome();
                product.HomeCareerButton.onClick.Invoke();Canvas.ForceUpdateCanvases();
                Require(product.MapScreen.activeInHierarchy&&product.MapButtons.Length==12&&product.MapButtons[0].interactable&&
                    product.MapButtons.Skip(1).All(button=>!button.interactable),"Actual fresh map did not expose twelve correctly locked stations");
                foreach(var button in product.MapButtons)
                {
                    var rect=button.transform as RectTransform;
                    Require(rect&&rect.rect.width>=48&&rect.rect.height>=48,"Map station touch target is smaller than48 logical units");
                }
                product.MapButtons[9].onClick.Invoke();
                Require(product.MapScreen.activeInHierarchy&&!product.StoryScreen.activeInHierarchy,"Locked final opened its story from actual callback");
                capture("s5-map.png");
                product.MapButtons[0].onClick.Invoke();
                Require(product.StoryScreen.activeInHierarchy&&product.StoryTitle.text.Length>0&&product.StoryBody.text.Length>0&&
                    product.StoryBody.text.Length<180&&product.StoryGoal.text.Length>0&&product.StoryBody.text.Split('\n').Length<=2,
                    "Actual station story lacks concise text and explicit goal");
                product.StoryBackButton.onClick.Invoke();Require(product.MapScreen.activeInHierarchy,"Story back callback did not return to map");
                product.MapListButton.onClick.Invoke();Require(product.CareerScreen.activeInHierarchy&&product.CareerButtons.Length==12,"Map list callback lost twelve-level selector");
                checks.Add("Actual home/map/story/list callbacks expose twelve stations with locks,48-unit targets and concise goal story; locked final cannot start");

                // Explicit prior-progress metadata fixture only. Skill/physics/score counters
                // are never assigned: all three finals below are driven in the actual scene.
                for(int i=0;i<9;i++)
                {var old=product.Profile.Level(i);old.Completed=true;old.Stars=2;old.Unlocked=true;}
                product.OpenMap();Require(product.MapButtons[9].interactable&&!product.MapButtons[10].interactable,"Prior-nine fixture did not unlock only first final");
                for(int index=9;index<12;index++)
                {
                    product.OpenMap();Require(product.MapButtons[index].interactable,"Previous real final did not unlock next map node");
                    product.MapButtons[index].onClick.Invoke();
                    Require(product.StoryScreen.activeInHierarchy&&product.StoryTitle.text.Contains(MetroProductCatalog.Career(game.route,index).Title.ToUpperInvariant())&&
                        product.StoryGoal.text.Length>20,"Final map callback did not open its actual skill story");
                    if(index==9)capture("s5-story.png");
                    product.StoryStartButton.onClick.Invoke();
                    Require(game.Run.Mode==MetroMode.Career&&game.Run.Definition.CareerIndex==index&&game.Run.Phase==RunPhase.Running,
                        "Actual story start callback did not launch selected final");
                    var input=new FinalInput();int guard=120*180;bool captured=false;
                    while(game.Run.Phase!=RunPhase.Result&&guard-->0)
                    {
                        if(game.Run.Phase==RunPhase.PowerChoice)game.powerButtons[(int)PowerKind.Double].onClick.Invoke();
                        input.Drive(game.Run,index);SceneAdvance(game);
                        if(index==9&&!captured&&game.Run.WallRiding&&game.Run.CurrentWallRideDistance>3)
                        {capture("s5-final-play.png");captured=true;}
                    }
                    Require(guard>0&&game.Run.Won&&game.Run.GoalCompleted&&game.Run.Paid&&product.LastSummary!=null&&
                        product.LastSummary.RunId==game.Run.Id&&product.LastSummary.CareerIndex==index&&product.LastSettlement.Applied&&
                        product.LastSettlement.FirstClearReward==MetroProductCatalog.FirstClearReward(index),
                        "Actual final scene failed goal/result/settlement: index="+index+" stage="+input.Stage+" z="+game.Run.Distance+" "+game.Run.Reason);
                    game.SendMessage("UpdateUI");
                    Require(product.ResultScreen.activeInHierarchy&&product.ResultTitle.text.Contains("TAMAMLANDI")&&product.SaveConfirmed,
                        "Actual final result UI did not confirm completed saved run");
                    if(index==9){Require(captured,"Wall final scene never captured actual active ride");capture("s5-final-result.png");}
                    int wallet=product.Profile.Wallet;product.Complete(product.LastSummary);
                    Require(!product.LastSettlement.Applied&&product.Profile.Wallet==wallet,"Repeated actual final result callback paid twice");
                    var restored=new MetroProfileStore(directory).Load();
                    Require(restored.Level(index).Completed&&restored.Wallet==wallet&&restored.RewardClaims.Count(claim=>claim=="first-clear:"+MetroProductCatalog.LevelId(index))==1,
                        "Real final result did not survive disk reload with one first-clear claim");
                    checks.Add("Actual map/story start drives final"+index+" through genuine skill goal, saved result and once-only first-clear payment");
                }
                product.ResultHomeButton.onClick.Invoke();product.HomeCareerButton.onClick.Invoke();
                Require(product.MapScreen.activeInHierarchy&&product.MapButtons.Skip(9).All(button=>button.interactable&&button.GetComponentInChildren<Text>().text.Contains("★")),
                    "Final completions did not appear as earned stars on map");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Final scene broke batch silence");
                checks.Add("Three real completed finals display earned map stars; batch output stays silent");
            }
            finally{view.followCamera.aspect=aspect;product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
