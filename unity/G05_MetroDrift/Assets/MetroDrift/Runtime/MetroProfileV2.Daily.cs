// Daily reservation and revision-specific records; file I/O belongs to the session.
using System;

namespace MetroDrift
{
    public sealed partial class MetroProfileV2
    {
        public int DailyRevision=MetroDailyRoute.Revision,DailyDay,DailyAttempts,DailyBestScore;
        public float DailyBestDistance;
        public int DailyCityBestDay,DailyCityBestScore,DailyReservedRevision;
        public float DailyCityBestDistance;
        public int DailyBestScoreFor(int utcDay,int revision)=>revision==1?(utcDay==DailyDay?DailyBestScore:0):revision==2&&utcDay==DailyCityBestDay?DailyCityBestScore:0;
        public float DailyBestDistanceFor(int utcDay,int revision)=>revision==1?(utcDay==DailyDay?DailyBestDistance:0):revision==2&&utcDay==DailyCityBestDay?DailyCityBestDistance:0;
        int ReservationRevision()
        {
            if(!MetroDailyRoute.ValidDay(DailyReservedDay))return 0;
            for(int revision=1;revision<=MetroDailyRoute.Revision;revision++)
                if((DailyReservedRevision==0||DailyReservedRevision==revision)&&
                    DailyReservedDefinition==MetroDailyRoute.Id(DailyReservedDay,revision)&&
                    DailyReservedSeed==MetroDailyRoute.Seed(DailyReservedDay,revision))return revision;
            return 0;
        }
        public long DailyReservedTicket;
        public int DailyReservedDay,DailyReservedSeed;
        public string DailyReservedRunId="",DailyReservedDefinition="";

        public int DailyAttemptsLeft(int utcDay) {
            if(!MetroDailyRoute.ValidDay(utcDay)||utcDay<DailyDay)return 0;
            return utcDay==DailyDay?Math.Max(0,MetroDailyRoute.AttemptsPerDay-DailyAttempts):MetroDailyRoute.AttemptsPerDay;
        }
        public void ClearDailyReservation() {
            DailyReservedTicket=0;DailyReservedDay=DailyReservedSeed=DailyReservedRevision=0;
            DailyReservedRunId=DailyReservedDefinition="";
        }
        // BeginRun integration must clear prior reservation. Reserve sets the new one AFTER BeginRun.
        public long ReserveDaily(MetroRunDefinition definition,string runId,int utcDay) {
            NormalizeDaily();
            if(definition==null||definition.Mode!=MetroMode.Daily||string.IsNullOrEmpty(runId)||
                definition.RouteRevision!=MetroDailyRoute.Revision||definition.Id!=MetroDailyRoute.Id(utcDay)||definition.Seed!=MetroDailyRoute.Seed(utcDay)||
                Math.Abs(definition.Length-MetroDailyRoute.Length)>.001f||DailyAttemptsLeft(utcDay)<=0)
                throw new InvalidOperationException("Daily reservation rejected");
            long reserved=BeginRun(runId);
            if(DailyDay!=utcDay){DailyDay=utcDay;DailyAttempts=DailyBestScore=0;DailyBestDistance=0;}
            DailyAttempts++;
            DailyRevision=MetroDailyRoute.Revision;DailyReservedTicket=reserved;DailyReservedDay=utcDay;
            DailyReservedRevision=definition.RouteRevision;DailyReservedSeed=definition.Seed;DailyReservedRunId=runId;DailyReservedDefinition=definition.Id;
            return reserved;
        }
        public bool ValidDailySettlement(MetroRunSummary summary,long issuedTicket) {
            return summary!=null&&summary.Mode==MetroMode.Daily&&issuedTicket==DailyReservedTicket&&issuedTicket>0&&
                issuedTicket==IssuedSequence&&issuedTicket>SettledSequence&&
                summary.RunId==ActiveRunId&&summary.RunId==DailyReservedRunId&&
                summary.DefinitionId==DailyReservedDefinition&&summary.Seed==DailyReservedSeed&&
                summary.CareerIndex==-1&&ReservationRevision()>0&&MetroDailyRoute.ValidDay(DailyReservedDay)&&
                summary.Distance>=0&&!float.IsNaN(summary.Distance)&&!float.IsInfinity(summary.Distance)&&
                summary.Distance<=MetroDailyRoute.Length+.01f&&summary.Score>=0&&summary.Chips>=0&&
                summary.EndReason!=MetroEndReason.None&&(!summary.Won||
                    (summary.EndReason==MetroEndReason.Completed&&summary.Distance>=MetroDailyRoute.Length-.01f));
        }
        // Called once inside Settle, AFTER its rejection guards, BEFORE clearing ActiveRunId/SettledSequence.
        void RecordDailySettlement(MetroRunSummary summary,long issuedTicket) {
            if(!ValidDailySettlement(summary,issuedTicket))throw new InvalidOperationException("Unreserved daily result");
            int revision=ReservationRevision();
            if(revision==2)
            {
                if(DailyCityBestDay!=DailyReservedDay){DailyCityBestDay=DailyReservedDay;DailyCityBestScore=0;DailyCityBestDistance=0;}
                if(summary.Score>DailyCityBestScore||(summary.Score==DailyCityBestScore&&summary.Distance>DailyCityBestDistance))
                {DailyCityBestScore=summary.Score;DailyCityBestDistance=summary.Distance;}
            }
            else if(DailyReservedDay==DailyDay)
            {
                if(summary.Score>DailyBestScore||(summary.Score==DailyBestScore&&summary.Distance>DailyBestDistance))
                {DailyBestScore=summary.Score;DailyBestDistance=summary.Distance;}
            }
            ClearDailyReservation();
        }
        void NormalizeDaily() {
            if(!MetroDailyRoute.ValidDay(DailyDay)){DailyDay=0;DailyAttempts=DailyBestScore=0;DailyBestDistance=0;}
            DailyAttempts=Math.Max(0,Math.Min(MetroDailyRoute.AttemptsPerDay,DailyAttempts));
            DailyBestScore=Math.Max(0,DailyBestScore);
            if(float.IsNaN(DailyBestDistance)||float.IsInfinity(DailyBestDistance))DailyBestDistance=0;
            DailyBestDistance=Math.Max(0,Math.Min(MetroDailyRoute.Length,DailyBestDistance));
            if(DailyReservedTicket<=0||DailyReservedTicket!=IssuedSequence||DailyReservedTicket<=SettledSequence||
                DailyReservedDay!=DailyDay||DailyAttempts<1||
                DailyReservedRunId!=ActiveRunId||!MetroDailyRoute.ValidDay(DailyReservedDay)||
                ReservationRevision()==0)
                ClearDailyReservation();
            DailyCityBestScore=Math.Max(0,DailyCityBestScore);
            if(float.IsNaN(DailyCityBestDistance)||float.IsInfinity(DailyCityBestDistance))DailyCityBestDistance=0;
            DailyCityBestDistance=Math.Max(0,Math.Min(MetroDailyRoute.Length,DailyCityBestDistance));
            // Never reset attempts because of a process restart or content revision.
        }
    }
}
