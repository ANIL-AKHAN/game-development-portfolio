using System;
using System.IO;

namespace LexiconNoir.V01
{
    public static class AtomicGameFile
    {
        public static void Write(string path,string contents)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string transaction=Guid.NewGuid().ToString("N");
            string temp=path+"."+transaction+".tmp",backup=path+"."+transaction+".bak";
            try
            {
                File.WriteAllText(temp,contents);
                // A scanner holding the old .bak must not prevent committing current
                // progress. Replace atomically into a fresh backup name each time.
                if(File.Exists(path))File.Replace(temp,path,backup);else File.Move(temp,path);
                if(File.Exists(backup))
                {
                    try{File.Copy(backup,path+".bak",true);File.Delete(backup);}
                    catch(IOException){/* Commit succeeded; keep the uniquely named prior version. */}
                    catch(UnauthorizedAccessException){/* Preserve the prior version if backup rotation is blocked. */}
                }
            }
            finally
            {
                if(File.Exists(temp))try{File.Delete(temp);}catch(IOException){}
            }
        }
    }
}
