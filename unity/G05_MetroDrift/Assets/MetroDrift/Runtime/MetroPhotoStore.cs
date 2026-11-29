using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MetroDrift
{
    public sealed class PhotoEntry
    {
        public string Name,FullPath;
        public int Width,Height;
        public DateTime Utc;
        public bool Valid=>Width>0&&Height>0;
    }

    // App-owned PNGs only. Constructor/read operations never create a directory.
    public sealed class MetroPhotoStore
    {
        public const int Capacity=24,MaxBytes=8*1024*1024,MaxDimension=2048,MaxPixels=2097152;
        const string Prefix="metro-photo-";
        static readonly uint[] CrcTable=CreateCrcTable();
        public readonly string DirectoryPath;
        public MetroPhotoStore(string directory)
        {
            if(string.IsNullOrWhiteSpace(directory))throw new ArgumentException("Photo directory required",nameof(directory));
            DirectoryPath=Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar);
            if(string.IsNullOrEmpty(Path.GetDirectoryName(DirectoryPath)))throw new ArgumentException("Photo directory cannot be a volume root",nameof(directory));
        }
        public bool IsFull=>OwnedFiles().Count>=Capacity;
        static bool OwnedName(string name)
        {
            return name!=null&&name.Length==Prefix.Length+32+4&&name.StartsWith(Prefix,StringComparison.Ordinal)&&
                name.EndsWith(".png",StringComparison.Ordinal)&&Guid.TryParseExact(name.Substring(Prefix.Length,32),"N",out _);
        }
        string OwnedPath(string name)
        {
            if(!OwnedName(name))return null;
            string result=Path.GetFullPath(Path.Combine(DirectoryPath,name));
            return string.Equals(Path.GetDirectoryName(result),DirectoryPath,StringComparison.Ordinal)?result:null;
        }
        List<string> OwnedFiles()
        {
            var files=new List<string>();
            if(!Directory.Exists(DirectoryPath))return files;
            int inspected=0;
            foreach(string path in Directory.EnumerateFiles(DirectoryPath,Prefix+"*.png",SearchOption.TopDirectoryOnly))
            {
                if(++inspected>1024)break;
                if(OwnedName(Path.GetFileName(path)))files.Add(path);
            }
            return files;
        }
        public PhotoEntry[] List()
        {
            var entries=new List<PhotoEntry>();
            foreach(string path in OwnedFiles())
            {
                var entry=new PhotoEntry{Name=Path.GetFileName(path),FullPath=path};
                try
                {
                    entry.Utc=File.GetLastWriteTimeUtc(path);
                    using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                    {
                        var header=new byte[33];int count=stream.Read(header,0,header.Length);
                        if(stream.Length<=MaxBytes&&count==header.Length&&Header(header,out int width,out int height))
                        {entry.Width=width;entry.Height=height;}
                    }
                }
                catch(IOException){ }
                catch(UnauthorizedAccessException){ }
                // Invalid owned photos remain deletable in the album; never decode them.
                entries.Add(entry);
            }
            entries.Sort((a,b)=>{int order=b.Utc.CompareTo(a.Utc);return order!=0?order:string.CompareOrdinal(a.Name,b.Name);});
            if(entries.Count>Capacity)entries.RemoveRange(Capacity,entries.Count-Capacity);
            return entries.ToArray();
        }
        public PhotoEntry Save(byte[] png)
        {
            if(png==null||png.Length>MaxBytes||!Header(png,out int width,out int height)||!CompletePng(png))
                throw new InvalidDataException("Geçersiz veya çok büyük PNG.");
            if(IsFull)throw new IOException("Oyun albümü dolu. Bir fotoğrafı seçip silerek yer aç.");
            string name=Prefix+Guid.NewGuid().ToString("N")+".png";
            string final=OwnedPath(name),temporary=final+".pending";
            Directory.CreateDirectory(DirectoryPath);
            try
            {
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {stream.Write(png,0,png.Length);stream.Flush(true);}
                File.Move(temporary,final);
                return new PhotoEntry{Name=name,FullPath=final,Width=width,Height=height,Utc=File.GetLastWriteTimeUtc(final)};
            }
            finally
            {
                if(File.Exists(temporary))File.Delete(temporary);
            }
        }
        public Texture2D TryLoad(PhotoEntry entry)
        {
            string path=entry==null?null:OwnedPath(entry.Name);
            if(path==null)return null;
            Texture2D texture=null;
            try
            {
                if(!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return null;
                byte[] bytes;
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    if(stream.Length<33||stream.Length>MaxBytes)return null;
                    var header=new byte[33];
                    if(stream.Read(header,0,header.Length)!=header.Length||!Header(header,out _,out _))return null;
                    stream.Position=0;bytes=new byte[(int)stream.Length];int read=0;
                    while(read<bytes.Length){int count=stream.Read(bytes,read,bytes.Length-read);if(count<=0)return null;read+=count;}
                }
                if(!CompletePng(bytes))return null;
                texture=new Texture2D(2,2,TextureFormat.RGB24,false){name="Owned photo "+entry.Name};
                if(!ImageConversion.LoadImage(texture,bytes,true)){Release(texture);return null;}
                return texture;
            }
            catch(IOException){if(texture)Release(texture);return null;}
            catch(UnauthorizedAccessException){if(texture)Release(texture);return null;}
            catch(ArgumentException){if(texture)Release(texture);return null;}
        }
        public bool Delete(string name)
        {
            string path=OwnedPath(name);
            if(path==null||!File.Exists(path)||(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)return false;
            File.Delete(path);return true;
        }
        static bool Header(byte[] data,out int width,out int height)
        {
            width=height=0;
            if(data.Length<33||data[0]!=137||data[1]!=80||data[2]!=78||data[3]!=71||data[4]!=13||data[5]!=10||data[6]!=26||data[7]!=10||
                data[8]!=0||data[9]!=0||data[10]!=0||data[11]!=13||data[12]!=73||data[13]!=72||data[14]!=68||data[15]!=82)return false;
            uint w=Read32(data,16),h=Read32(data,20);
            if(w==0||h==0||w>MaxDimension||h>MaxDimension||(long)w*h>MaxPixels||data[24]!=8||
                (data[25]!=2&&data[25]!=6)||data[26]!=0||data[27]!=0||data[28]>1)return false;
            width=(int)w;height=(int)h;return true;
        }
        static uint Read32(byte[] data,int at)=>((uint)data[at]<<24)|((uint)data[at+1]<<16)|((uint)data[at+2]<<8)|data[at+3];
        static bool CompletePng(byte[] data)
        {
            // Reject truncation/CRC failures before invoking Unity's native decoder.
            int at=8;bool imageData=false;
            while(at<=data.Length-12)
            {
                uint size=Read32(data,at);
                if(size>(uint)(data.Length-at-12))return false;
                int length=(int)size,end=at+8+length;
                uint crc=0xffffffff;
                for(int i=at+4;i<end;i++)crc=CrcTable[(crc^data[i])&255]^(crc>>8);
                if((crc^0xffffffff)!=Read32(data,end))return false;
                bool idat=data[at+4]==73&&data[at+5]==68&&data[at+6]==65&&data[at+7]==84;
                bool iend=data[at+4]==73&&data[at+5]==69&&data[at+6]==78&&data[at+7]==68;
                if(idat&&length>0)imageData=true;
                if(iend)return imageData&&length==0&&end+4==data.Length;
                at=end+4;
            }
            return false;
        }
        static uint[] CreateCrcTable()
        {
            var values=new uint[256];
            for(uint i=0;i<values.Length;i++)
            {uint c=i;for(int bit=0;bit<8;bit++)c=(c&1)!=0?0xedb88320^(c>>1):c>>1;values[i]=c;}
            return values;
        }
        static void Release(Texture2D texture){if(Application.isPlaying)UnityEngine.Object.Destroy(texture);else UnityEngine.Object.DestroyImmediate(texture);}
    }
}
