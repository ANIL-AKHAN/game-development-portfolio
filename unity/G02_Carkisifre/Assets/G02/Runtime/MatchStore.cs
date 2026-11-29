using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace G02
{
    [Serializable] public sealed class SavedGame {public MatchData match;public string mainDraft,finalDraft,category;public long finalSequence;}
    [Serializable] internal sealed class SaveEnvelope {public int schema=1;public string payload,checksum;}
    public sealed class MatchStore
    {
        private readonly string path;
        private bool preserveBackup;
        public string Notice {get;private set;}
        public MatchStore(string file){path=file;}
        private static string Hash(string data){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(data)));}
        public void Write(SavedGame game)
        {
            MatchController.Restore(game.match);string payload=JsonUtility.ToJson(game);
            string json=JsonUtility.ToJson(new SaveEnvelope{payload=payload,checksum=Hash(payload)});
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            string temp=path+".tmp";using(var file=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){byte[] bytes=Encoding.UTF8.GetBytes(json);file.Write(bytes,0,bytes.Length);file.Flush(true);}
            if (File.Exists(path))
                File.Replace(temp, path, preserveBackup ? null : path + ".bak");
            else
                File.Move(temp, path);
            preserveBackup = false;
            Notice = "Maç kaydedildi.";
        }
        public SavedGame Read()
        {
            preserveBackup = false;
            bool invalid = false;
            foreach (string file in new[] { path, path + ".bak" })
            {
                if (!File.Exists(file)) continue;
                try
                {
                    if (new FileInfo(file).Length > 1048576) throw new InvalidDataException();
                    var envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(file));
                    if (envelope == null || envelope.schema != 1 || envelope.payload == null || envelope.checksum != Hash(envelope.payload))
                        throw new InvalidDataException();
                    var game = JsonUtility.FromJson<SavedGame>(envelope.payload);
                    MatchController.Restore(game.match);
                    // Replacing the damaged primary must keep the verified backup.
                    preserveBackup = file != path;
                    Notice = preserveBackup ? "Yedek kayıt kurtarıldı." : "Kayıt hazır.";
                    return game;
                }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is NullReferenceException || e is FormatException || e is OverflowException || e is UnauthorizedAccessException)
                {
                    invalid = true;
                }
            }
            Notice=invalid?"Kayıt okunamadı; dosya korunuyor.":"";return null;
        }
    }
}
