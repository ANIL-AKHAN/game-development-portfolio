using System;
using System.IO;
using UnityEngine;

namespace LexiconNoir.V01
{
    [Serializable]
    public sealed class GamePreferences
    {
        public int version = 1;
        public bool soundEnabled = true;
        public bool largeReadingText;

        public static GamePreferences Read(string path)
        {
            try
            {
                if (!File.Exists(path)) return new GamePreferences();
                var value = JsonUtility.FromJson<GamePreferences>(File.ReadAllText(path));
                if (value == null || value.version != 1) throw new FormatException("Ayar sürümü desteklenmiyor.");
                return value;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Ayarlar okunamadı; varsayılanlar kullanılıyor: " + error.Message);
                return new GamePreferences();
            }
        }

        public bool Write(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                AtomicGameFile.Write(path, JsonUtility.ToJson(this, true));
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Ayarlar yazılamadı: " + error.Message);
                return false;
            }
        }
    }
}
