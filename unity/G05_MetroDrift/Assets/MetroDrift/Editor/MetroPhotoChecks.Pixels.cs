using System;
using System.IO;
using System.Linq;
using UnityEngine;
using Object=UnityEngine.Object;

namespace MetroDrift.Editor
{
    public static partial class MetroPhotoChecks
    {
        static readonly byte[] PngSignature={137,80,78,71,13,10,26,10};
        static int BigEndian32(byte[] value,int offset)=>value[offset]<<24|value[offset+1]<<16|value[offset+2]<<8|value[offset+3];
        static Color32[] ActualPng(string path,int width,int height,string evidenceName)
        {
            Require(File.Exists(path),"Saved photo does not exist: "+path);
            byte[] bytes=File.ReadAllBytes(path);
            Require(bytes.Length>=64&&bytes.Length<=12*1024*1024&&PngSignature.Select((value,index)=>bytes[index]==value).All(value=>value),
                "Saved photo lacks a bounded real PNG signature");
            Require(BigEndian32(bytes,8)==13&&bytes[12]==73&&bytes[13]==72&&bytes[14]==68&&bytes[15]==82,
                "Saved photo has no valid first IHDR chunk");
            Require(BigEndian32(bytes,16)==width&&BigEndian32(bytes,20)==height&&bytes[24]==8&&(bytes[25]==2||bytes[25]==6),
                "Saved photo dimensions/8-bit RGB(A) differ from the promised output");
            var image=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                Require(ImageConversion.LoadImage(image,bytes)&&image.width==width&&image.height==height,
                    "Saved PNG cannot be decoded to its promised dimensions");
                var pixels=image.GetPixels32();int min=255,max=0,cyan=0,magenta=0,light=0;
                for(int i=0;i<pixels.Length;i+=7)
                {
                    var pixel=pixels[i];min=Math.Min(min,Math.Min(pixel.r,Math.Min(pixel.g,pixel.b)));max=Math.Max(max,Math.Max(pixel.r,Math.Max(pixel.g,pixel.b)));
                    if(pixel.g>80&&pixel.b>90&&pixel.r+25<pixel.b)cyan++;
                    if(pixel.r>70&&pixel.b>50&&pixel.g+20<pixel.r)magenta++;
                    if(pixel.r>95&&pixel.g>95&&pixel.b>95)light++;
                }
                Check(max-min>70&&cyan>30&&magenta>20&&light>20,
                    "Actual decoded720x1280 photo contains the lit B-neon world and light rider pixels; not a blank/linear-black PNG");
                if(!string.IsNullOrEmpty(evidenceName))
                {File.Copy(path,Path.Combine(Output,evidenceName),true);images.Add(evidenceName);}
                return pixels;
            }
            finally{Object.DestroyImmediate(image);}
        }
        static int PixelDifference(Color32[] first,Color32[] second,int threshold=5)
        {
            Require(first.Length==second.Length,"Compared actual image dimensions differ");int changed=0;
            for(int i=0;i<first.Length;i++)
                if(Math.Max(Math.Abs(first[i].r-second[i].r),Math.Max(Math.Abs(first[i].g-second[i].g),Math.Abs(first[i].b-second[i].b)))>threshold)changed++;
            return changed;
        }
    }
}
