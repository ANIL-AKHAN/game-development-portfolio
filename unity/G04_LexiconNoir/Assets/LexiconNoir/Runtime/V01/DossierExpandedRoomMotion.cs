namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        public ExpandedRoomMotion ExpandedMotion => sceneWorld ? sceneWorld.GetComponent<ExpandedRoomMotion>() : null;
    }
}
