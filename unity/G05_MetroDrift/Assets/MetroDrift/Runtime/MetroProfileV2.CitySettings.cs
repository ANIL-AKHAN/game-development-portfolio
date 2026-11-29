namespace MetroDrift
{
    public sealed partial class MetroProfileV2
    {
        public int HapticPreferenceRevision;
        public bool HapticsEnabled;
        void NormalizeCitySettings()
        {
            // Old JsonUtility v2 saves have neither field. Revision distinguishes
            // their missing bool from an explicitly saved false preference.
            if(HapticPreferenceRevision<=0){HapticsEnabled=true;HapticPreferenceRevision=1;}
        }
    }
}
