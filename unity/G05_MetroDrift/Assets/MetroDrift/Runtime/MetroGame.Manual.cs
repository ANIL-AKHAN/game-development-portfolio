using UnityEngine;
namespace MetroDrift
{
    public partial class MetroGame
    {
        readonly MetroHoldGesture manualGesture=new MetroHoldGesture();
        bool keyboardBoardslideHold;
        bool transferHoldBlocked;
        void ReadManualKey()
        {
            if(Input.GetKeyDown(KeyCode.M))
            {
                keyboardBoardslideHold=Run.Grinding&&finger==-1&&Input.touchCount==0;
                if(keyboardBoardslideHold)HoldManualBegin(Vector2.zero,false);
                else Run.BeginManual();
            }
            if(keyboardBoardslideHold&&Input.GetKey(KeyCode.M))
            {
                if(finger==-1&&Input.touchCount==0)HoldManualUpdate(Vector2.zero);
                else keyboardBoardslideHold=false;
            }
            if(Input.GetKeyUp(KeyCode.M))
            {
                if(keyboardBoardslideHold)HoldManualEnd();else Run.EndManual();
                keyboardBoardslideHold=false;
            }
        }
        public void HoldManualBegin(Vector2 position,bool overUI)=>HoldManualBegin(position,overUI,Time.unscaledTime);
        public void HoldManualBegin(Vector2 position,bool overUI,float realtime)
        {transferHoldBlocked=Run!=null&&Run.TransferActive;bool blocked=overUI||Run==null||Run.Phase!=RunPhase.Running||transferHoldBlocked;manualGesture.Begin(position,realtime,blocked);if(!blocked){pointerStart=position;consumed=false;}}
        public void HoldManualUpdate(Vector2 position)=>HoldManualUpdate(position,Time.unscaledTime);
        public void HoldManualUpdate(Vector2 position,float realtime)
        {
            if(Run==null||Run.Phase!=RunPhase.Running){HoldManualEnd(true);return;}
            if(Run.TransferActive){transferHoldBlocked=true;keyboardBoardslideHold=false;manualGesture.Cancel();return;}
            // An old held pointer cannot become a boardslide/manual after the
            // transfer ends, or enter the cancelled-gesture synthetic Swipe path.
            if(transferHoldBlocked)return;
            // A gesture requests exactly once. Consuming it for a boardslide never
            // carries a hold into the landing's newly available manual window.
            if(manualGesture.Update(position,realtime,Mathf.Max(8,Screen.width/430f*12)))
            {if(Run.Grinding)Run.BeginBoardslide();else Run.BeginManual();}
            if(manualGesture.Cancelled){Run.CancelBoardslide();Run.EndManual(MetroManualExit.Interrupted);Swipe(position);}
        }
        public void HoldManualEnd(bool cancelled=false)
        {keyboardBoardslideHold=false;transferHoldBlocked=false;manualGesture.Cancel();if(Run!=null){Run.CancelBoardslide();Run.EndManual(cancelled?MetroManualExit.FocusLost:MetroManualExit.Release);}}
    }
}
