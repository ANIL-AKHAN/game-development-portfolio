namespace MetroDrift.Editor
{
    public static class MetroRevisionR2
    {
        public static void Apply()
        {
            MetroTransitionChecks.ApplyRoute();
            MetroNeonTheme.Apply();
            MetroBoardReview.Capture();
        }
    }
}
