using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
namespace G02
{
    public sealed class CareerStore
    {
        private readonly string path;public string Notice{get;private set;}public bool CanWrite{get;private set;}=true;
        private bool preserveBackup;
        public CareerStore(string file){path=file;}
        private static string Hash(string value){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(value)));}
        public CareerProgress Read()
        {
            preserveBackup = false;
            bool damaged = false;
            foreach (string file in new[] { path, path + ".bak" })
            {
                if (!File.Exists(file)) continue;
                try
                {
                    if (new FileInfo(file).Length > 8388608) throw new InvalidDataException();
                    var envelope = JsonUtility.FromJson<SaveEnvelope>(File.ReadAllText(file));
                    if (envelope == null || envelope.schema != 1 || envelope.payload == null || envelope.checksum != Hash(envelope.payload))
                        throw new InvalidDataException();
                    var progress = new CareerProgress(JsonUtility.FromJson<CareerData>(envelope.payload));
                    CanWrite = true;
                    // Replacing the damaged primary must keep the verified backup.
                    preserveBackup = file != path;
                    Notice = preserveBackup ? "Profil yedekten kurtarıldı." : "";
                    return progress;
                }
                catch (Exception e) when (e is IOException || e is InvalidDataException || e is ArgumentException || e is FormatException || e is NullReferenceException || e is OverflowException || e is UnauthorizedAccessException)
                {
                    damaged = true;
                }
            }
            CanWrite=!damaged;Notice=damaged?"Profil okunamadı. Kayıtlar korundu; kariyer kaydı bekliyor.":"";return new CareerProgress();
        }
        public void Write(CareerProgress progress)
        {
            if(!CanWrite)throw new IOException("Okunamayan profilin üzerine yazılmadı.");
            var validated=progress.Copy();string payload=JsonUtility.ToJson(validated.Data);string json=JsonUtility.ToJson(new SaveEnvelope{payload=payload,checksum=Hash(payload)});
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));string temp=path+".tmp";
            using(var stream=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){byte[] bytes=Encoding.UTF8.GetBytes(json);stream.Write(bytes,0,bytes.Length);stream.Flush(true);}
            if (File.Exists(path))
                File.Replace(temp, path, preserveBackup ? null : path + ".bak");
            else
                File.Move(temp, path);
            preserveBackup = false;
            Notice = "Profil ve kariyer kaydedildi.";
        }
    }
}
