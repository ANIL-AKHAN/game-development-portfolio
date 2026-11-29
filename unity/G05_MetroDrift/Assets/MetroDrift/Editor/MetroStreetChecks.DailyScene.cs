using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MetroDrift.Editor
{
    // OFF-ASSETS S7 scene draft. Public API names follow current DailyUI contract.
    public static partial class MetroStreetChecks
    {
        public static IEnumerable<string> DailyScene(MetroGame game,Action<string> capture)
        {
            var checks=new List<string>();var product=game.Product;
            string directory=Path.Combine(Path.GetTempPath(),"MetroDrift-Daily-Scene-QA-"+Guid.NewGuid().ToString("N"));
            try
            {
                product.UseTestStore(directory,"{\"wallet\":19,\"best\":88}");product.OpenHome();product.HomeDailyButton.onClick.Invoke();
                Require(product.DailyScreen.activeInHierarchy&&product.DailyDateLabel.text.Contains("UTC")&&product.DailyStatusLabel.text.Contains("3 / 3")&&
                    product.DailyBestLabel.text.Contains("YEREL REKOR")&&product.DailyStartButton.interactable,"Actual daily menu lacks date/local-record/three-attempt state");
                capture("s7-daily-menu.png");product.DailyStartButton.onClick.Invoke();
                Require(game.Run.Mode==MetroMode.Daily&&game.Run.Phase==RunPhase.Running&&game.Run.FinishDistance==1440&&product.Profile.DailyAttempts==1&&
                    game.Run.Definition.Id==MetroDailyRoute.Id(product.Profile.DailyDay)&&game.Run.Definition.Seed==MetroDailyRoute.Seed(product.Profile.DailyDay),
                    "Actual daily start callback did not publish reserved finite route");
                var first=game.Run;product.StartDaily();
                Require(game.Run==first&&product.Profile.DailyAttempts==1,"Repeated daily start produced another run/attempt");
                var ghost=game.GetComponent<MetroGhostController>();
                Require(ghost&&ghost.Recording==null&&ghost.Reference==null&&(!ghost.LiveView||!ghost.LiveView.gameObject.activeSelf),"Daily run retained ghost recording/reference/view");
                int guard=120*30;
                while(game.Run.Phase==RunPhase.Running&&game.Run.Distance<106&&guard-->0){DailySafe(game.Run);SceneAdvance(game);}
                Require(guard>0&&game.Run.Phase==RunPhase.PowerChoice,"Actual daily drive failed first readable power gate");
                game.powerButtons[(int)PowerKind.Double].onClick.Invoke();
                Require(game.Run.Phase==RunPhase.Running&&game.Run.ChoicesMade==1&&game.Run.Items.Count<=96,"Actual daily power card did not resume bounded play");
                capture("s7-daily-play.png");game.EndProductRun();
                Require(product.LastSummary.Mode==MetroMode.Daily&&product.LastSummary.EndReason==MetroEndReason.Abandoned&&product.LastSettlement.Applied&&
                    product.LastSettlement.FirstClearReward==0&&product.Profile.DailyAttempts==1&&product.Profile.LegacyBest==88&&product.Profile.EndlessBest==0,
                    "Actual daily abandon failed isolated settlement or refunded attempt");
                capture("s7-daily-result.png");
                for(int attempt=2;attempt<=3;attempt++)
                {
                    game.SendMessage("UpdateUI");Require(product.RetryButton.interactable,"Daily retry disabled before third attempt");product.RetryButton.onClick.Invoke();
                    Require(game.Run.Mode==MetroMode.Daily&&game.Run.Phase==RunPhase.Running&&product.Profile.DailyAttempts==attempt,"Actual retry failed daily attempt reservation");
                    for(int i=0;i<120;i++){DailySafe(game.Run);SceneAdvance(game);}game.EndProductRun();
                }
                game.SendMessage("UpdateUI");Require(!product.RetryButton.interactable,"Daily result retry remained enabled after three attempts");
                var exhausted=game.Run;product.RetryButton.onClick.Invoke();Require(game.Run==exhausted&&product.Profile.DailyAttempts==3,"Disabled daily retry callback escaped hard limit");
                product.OpenDaily();Require(!product.DailyStartButton.interactable&&product.DailyStatusLabel.text.Contains("0 / 3"),"Exhausted daily menu still offers attempts");
                capture("s7-daily-exhausted.png");
                Require(!Directory.Exists(new MetroGhostStore(directory).DirectoryPath)&&!Directory.Exists(MetroGhostStore.ForCurrentContent(directory).DirectoryPath),"Daily runs wrote personal career/endless ghost storage");
                var restored=new MetroProfileStore(directory).Load();Require(restored.DailyAttempts==3&&restored.DailyDay==product.Profile.DailyDay,"Three-attempt UI limit failed actual reload");
                checks.Add("Actual UTC daily menu/start/cards/abandon and two Retry callbacks consume exactly three saved attempts; hard limit and local-record isolation persist without ghost disk access");

                string failureDirectory=Path.Combine(Path.GetTempPath(),"MetroDrift-Daily-Save-QA-"+Guid.NewGuid().ToString("N"));
                product.UseTestStore(failureDirectory,"{\"wallet\":19,\"best\":88}");product.OpenHome();
                var failureStore=new MetroProfileStore(failureDirectory);string blocked=failureStore.PrimaryPath+".tmp";Directory.CreateDirectory(blocked);
                string before=product.Profile.ToJson();var previous=game.Run;DateTime now=DateTime.UtcNow;
                product.StartDaily(now);
                Require(game.Run==previous&&product.Profile.ToJson()==before&&product.Profile.DailyAttempts==0,"Failed daily save published candidate or consumed attempt");
                product.StartCareer(0);
                Require(game.Run==previous&&product.Profile.ToJson()==before,"Failed ordinary ticket changed published run/profile");
                Require(Path.GetDirectoryName(Path.GetFullPath(blocked))==Path.GetFullPath(failureDirectory),"Unexpected isolated daily write-failure path");Directory.Delete(blocked);
                product.StartDaily(now);
                Require(game.Run!=previous&&game.Run.Mode==MetroMode.Daily&&product.Profile.DailyAttempts==1&&product.Profile.DailyReservedRunId==game.Run.Id&&
                    product.Profile.DailyReservedDay==MetroDailyRoute.DayKey(now),"Ordinary save failure wedged ticket or successful daily retry consumed wrong attempt/day");
                game.EndProductRun();
                Require(new MetroProfileStore(failureDirectory).Load().DailyAttempts==1,"Recovered daily reservation did not save exactly once");
                if(Application.isBatchMode)Require(AudioListener.volume==0,"Daily scene broke batch silence");
                checks.Add("Real daily and ordinary-ticket write failures preserve profile/current run; removing obstruction permits one atomic injected-UTC daily reservation and silent saved result");
            }
            finally{product.RestoreDefaultStore();game.StartRun();}
            return checks;
        }
    }
}
