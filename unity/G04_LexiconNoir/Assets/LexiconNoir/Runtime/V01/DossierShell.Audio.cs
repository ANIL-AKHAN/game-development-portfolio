using UnityEngine;

namespace LexiconNoir.V01
{
    public sealed partial class DossierShell
    {
        AudioSource menuAudio;
        AudioClip menuClick;

        void ApplySoundPreference()
        {
            AudioListener.volume = DemoTools.BatchAudioPolicy.ForCurrentMode(Preferences.soundEnabled ? 1f : 0f);
        }

        public void SetSoundEnabled(bool value)
        {
            Preferences.soundEnabled = value;
            ApplySoundPreference();
            SavePreferences();
            UpdateSettingsLabels();
            if (value) PlayMenuSound();
        }

        void PrepareMenuSound()
        {
            if (!UnityEngine.Object.FindAnyObjectByType<AudioListener>() && Camera.main)
                Camera.main.gameObject.AddComponent<AudioListener>();
            menuAudio = gameObject.AddComponent<AudioSource>();
            menuAudio.playOnAwake = false;
            menuAudio.spatialBlend = 0;
            menuAudio.volume = .13f;
            const int rate = 22050, count = 1102;
            var samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                samples[i] = Mathf.Sin(2 * Mathf.PI * 620 * t) * Mathf.Exp(-t * 90) * Mathf.Min(1, i / 50f);
            }
            menuClick = AudioClip.Create("MenuClick", count, 1, rate, false);
            menuClick.SetData(samples, 0);
        }

        void PlayMenuSound()
        {
            if (Preferences != null && Preferences.soundEnabled && menuAudio && menuClick)
                menuAudio.PlayOneShot(menuClick);
        }

        void DisposeMenuSound()
        {
            if (menuClick) Destroy(menuClick);
        }
    }
}
