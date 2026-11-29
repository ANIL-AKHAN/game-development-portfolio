using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using G03.Core;
using UnityEngine;

namespace G03.Runtime
{
    public sealed class SaveStore
    {
        [Serializable] private sealed class Record { public string payload; public string checksum; }
        private readonly string path;
        public string Notice { get; private set; }
        public SaveStore(string directory) { path = Path.Combine(directory, "g03-career-v1.json"); Notice = ""; }

        public CareerSession Load()
        {
            SaveEnvelope data;
            if (TryRead(path, out data)) return CareerSession.Restore(data);
            if (TryRead(path + ".tmp", out data))
            {
                Notice = "Kesilen kayıt işlemi kurtarıldı.";
                return CareerSession.Restore(data);
            }
            if (TryRead(path + ".bak", out data))
            {
                Notice = "Son kayıt okunamadı; yedek kayıt açıldı.";
                return CareerSession.Restore(data);
            }
            if (File.Exists(path) || File.Exists(path + ".bak"))
            {
                Notice = "Kayıt okunamadı; yeni kariyer açıldı. Eski dosya saklandı.";
                try { File.Copy(File.Exists(path) ? path : path + ".bak", path + ".unreadable-" + DateTime.UtcNow.Ticks, false); }
                catch (Exception e) { Debug.LogWarning("G03 save quarantine: " + e.Message); }
            }
            return new CareerSession(new CareerProfile());
        }

        public bool Save(CareerSession session)
        {
            try
            {
                string payload = JsonUtility.ToJson(session.Capture());
                string text = JsonUtility.ToJson(new Record { payload = payload, checksum = Hash(payload) });
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string temp = path + ".tmp";
                using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(text);
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                SaveEnvelope valid;
                // Preserve the last known valid backup rather than copying a corrupt primary over it.
                if (TryRead(path, out valid)) File.Copy(path, path + ".bak", true);
                if (File.Exists(path)) File.Delete(path);
                File.Move(temp, path);
                Notice = "";
                return true;
            }
            catch (Exception e)
            {
                Notice = "Kayıt yazılamadı; oturum açıkken ilerlemen korunuyor.";
                Debug.LogWarning("G03 save failed: " + e.Message);
                return false;
            }
        }

        private static string Hash(string text)
        {
            using (var sha = SHA256.Create())
                return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(text)));
        }

        private static bool TryRead(string file, out SaveEnvelope data)
        {
            data = null;
            try
            {
                if (!File.Exists(file) || new FileInfo(file).Length > 1024 * 1024) return false;
                Record record = JsonUtility.FromJson<Record>(File.ReadAllText(file, Encoding.UTF8));
                if (record == null || String.IsNullOrEmpty(record.payload) || record.checksum != Hash(record.payload)) return false;
                data = JsonUtility.FromJson<SaveEnvelope>(record.payload);
                return CareerSession.IsValid(data);
            }
            catch { return false; }
        }
    }
}
