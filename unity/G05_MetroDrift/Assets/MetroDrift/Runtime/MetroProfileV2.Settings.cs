namespace MetroDrift
{
    public sealed partial class MetroProfileV2
    {
        public int TargetFrameRate=60;
        public bool ReducedMotion,ReducedEffects;
        void NormalizeAccessibility(){TargetFrameRate=TargetFrameRate==30?30:60;NormalizeCitySettings();}
    }
}
