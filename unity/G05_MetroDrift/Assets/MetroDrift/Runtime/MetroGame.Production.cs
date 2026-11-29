using System;
using UnityEngine;
namespace MetroDrift
{
    public partial class MetroGame
    {
        public MetroProductSession Product {get;private set;}
        void InitializeProduct()
        {
            Product=GetComponent<MetroProductSession>();if(!Product)Product=gameObject.AddComponent<MetroProductSession>();
            Product.Initialize(this);
        }
        public void StartProductRun(MetroRunDefinition definition,DateTime? utcNow=null)
        {
            if(definition==null||(definition.Mode!=MetroMode.Career&&definition.Mode!=MetroMode.Endless&&definition.Mode!=MetroMode.Daily))
                throw new ArgumentException("A paid product run must be Career, Endless or Daily");
            if(!Product)InitializeProduct();
            if(definition.Mode==MetroMode.Career&&!Product.Profile.IsUnlocked(definition.CareerIndex))return;
            var candidate=new MetroRun(route,definition);
            Product.IssueDefinitionTicket(candidate.Id,definition,utcNow??DateTime.UtcNow);
            CancelCityFeedback();
            HoldManualEnd(true);
            Run=candidate;
            Run.Phase=RunPhase.Running;accumulator=0;finger=-1;consumed=false;pickupUntil=0;pickupNotice="";
            SnapshotMoveStyle();presentation.ResetRun();Product.RunStarted();BeginGhost();UpdateUI();
        }
        public void EndProductRun()
        {
            if(Run!=null&&Run.Mode!=MetroMode.Legacy)
            {
                CancelCityFeedback();
                if(Run.Phase!=RunPhase.Result)Run.Abort();
                if(!Run.Paid)Settle();
            }
            UpdateUI();
        }
        bool SettleProduct()
        {
            if(SettleTraining())return true;
            if(Run.Mode==MetroMode.Legacy)return false;
            if(Product){Product.Complete(Run.CreateSummary());Wallet=Product.Profile.Wallet;
                Best=Run.Mode==MetroMode.Endless?Product.Profile.EndlessBest:Run.Mode==MetroMode.Daily?Product.Profile.DailyBestScoreFor(Product.Profile.DailyDay,Run.Definition.RouteRevision):Product.Profile.Level(Run.Definition.CareerIndex).BestScore;}
            Run.Paid=true;
            return true;
        }
    }
}
