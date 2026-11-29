namespace MetroDrift
{
    public partial class MetroGame
    {
        MetroRunHighlights highlights;
        public MetroRunHighlights Highlights {get{if(!highlights)highlights=GetComponent<MetroRunHighlights>();return highlights;}}
        void BeginHighlights()
        {if(!highlights)highlights=GetComponent<MetroRunHighlights>();if(!highlights)highlights=gameObject.AddComponent<MetroRunHighlights>();highlights.Begin(Run,presentation);}
    }
}
