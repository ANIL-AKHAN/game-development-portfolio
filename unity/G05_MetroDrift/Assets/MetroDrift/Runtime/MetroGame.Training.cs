// Training owns an ephemeral run; it never opens a profile transaction.
using System;
namespace MetroDrift
{
    public partial class MetroGame
    {
        public bool StartTrainingRun(int lesson)
        {
            if((uint)lesson>=MetroTrainingCatalog.Count)return false;
            if(!Product)InitializeProduct();
            if(!Product.CanStartTraining)return false;
            var definition=MetroTrainingCatalog.Create(route,lesson);
            var candidate=new MetroRun(route,definition);
            // Candidate validation first; the training branch never opens a profile
            // transaction, writes a ticket or relies on QaMode for isolation.
            CancelCityFeedback();
            HoldManualEnd(true);
            Product.BeginTrainingAttempt(lesson);
            Run=candidate;Run.Phase=RunPhase.Running;
            accumulator=0;finger=-1;consumed=false;pickupUntil=0;pickupNotice="";
            SnapshotMoveStyle();presentation.ResetRun();Product.RunStarted();
            // Begin resets/detaches prior ghost/highlight state. Required explicit
            // mode allow-lists make both components reject Training without disk I/O.
            BeginGhost();UpdateUI();return true;
        }
        bool SettleTraining()
        {
            if(Run==null||Run.Mode!=MetroMode.Training)return false;
            if(!Run.Paid&&Product)Product.CompleteTraining(Run);
            Run.Paid=true;return true;
        }
    }
}
