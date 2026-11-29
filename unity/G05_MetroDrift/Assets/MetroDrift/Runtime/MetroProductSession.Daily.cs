// OFF-ASSETS DRAFT. Calls existing private session helpers via partial class.
using System;
using System.IO;

namespace MetroDrift
{
    public partial class MetroProductSession
    {
        public void StartDaily()=>StartDaily(DateTime.UtcNow);
        public void StartDaily(DateTime utcNow) {
            if(!BetweenRuns()||ticket!=0)return;
            int day=MetroDailyRoute.DayKey(utcNow);
            if(Profile.DailyAttemptsLeft(day)<=0){status="Bugünkü denemelerin tamamlandı.";dirty=true;Render();return;}
            try { game.StartProductRun(MetroDailyRoute.Create(game.route,day),utcNow); }
            catch(Exception error) when(error is IOException||error is UnauthorizedAccessException||error is InvalidOperationException) {
                status="Günlük rota başlatılamadı. Tarihi ve kayıt alanını kontrol et.";dirty=true;Render();
            }
        }
        // Game prepares a candidate Run, calls this, and only then assigns Run and resets presentation.
        // Injectable UTC value is used by isolated QA. Production invokes with DateTime.UtcNow.
        public long IssueDefinitionTicket(string runId,MetroRunDefinition definition,DateTime utcNow) {
            if(definition==null||(definition.Mode!=MetroMode.Career&&definition.Mode!=MetroMode.Endless&&definition.Mode!=MetroMode.Daily))
                throw new ArgumentException("Only Career, Endless or Daily may reserve a product ticket",nameof(definition));
            if(definition.Mode!=MetroMode.Daily)return IssueTicket(runId);
            if(!BetweenRuns()||ticket!=0)throw new InvalidOperationException("Another run owns the active ticket");
            string snapshot=Profile.ToJson();long previousTicket=ticket;
            try {
                long issued=Profile.ReserveDaily(definition,runId,MetroDailyRoute.DayKey(utcNow));
                SaveProfile(); // One snapshot contains attempt + issued sequence + run ID + daily reservation.
                ticket=issued;SaveConfirmed=false;LastSummary=null;LastSettlement=null;
                displaySettlement=null;memorySettledRun="";status="";dirty=true;
                return issued;
            }
            catch(Exception error) when(error is IOException||error is UnauthorizedAccessException||error is InvalidOperationException) {
                Profile=MetroProfileV2.FromJson(snapshot,null);ticket=previousTicket;
                status="Günlük rota kaydedilemedi. Tekrar dene.";dirty=true;throw;
            }
        }
    }
}
