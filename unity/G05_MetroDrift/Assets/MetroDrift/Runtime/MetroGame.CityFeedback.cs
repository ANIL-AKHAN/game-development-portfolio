namespace MetroDrift
{
    public partial class MetroGame
    {
        MetroCityFeedback cityFeedback;
        // Main-thread transition boundary: invalidate queued UI work and stop only
        // the four new sources before publishing a different run/phase.
        public void CancelCityFeedback()
        {
            if(!cityFeedback)cityFeedback=GetComponent<MetroCityFeedback>();
            if(cityFeedback)cityFeedback.Suspend();
            if(presentation&&presentation.SkateEffects)presentation.SkateEffects.Suspend();
        }
    }
}
