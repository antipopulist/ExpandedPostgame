using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal static class StartupTiming
    {
        internal static void Run(string label,Action action)
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            try{action();}finally{Plugin.Instance.Log("Startup: "+label+" took "+timer.ElapsedMilliseconds+" ms");}
        }
    }
    internal static class PackagedTextures
    {
        private static readonly System.Collections.Generic.Dictionary<string,string> files=new System.Collections.Generic.Dictionary<string,string>();
        private static readonly System.Collections.Generic.Dictionary<string,Texture> loaded=new System.Collections.Generic.Dictionary<string,Texture>();
        private static bool initialized;
        private static readonly string folder=Path.Combine(Path.GetDirectoryName(typeof(Plugin).Assembly.Location),"assets","textures");
        private static string Key(string palette,string name,int width,int height)=>palette+"|"+name+"|"+width+"x"+height;
        private static void Initialize()
        {
            if(initialized)return;initialized=true;
            var manifest=Path.Combine(folder,"manifest.tsv");
            if(!File.Exists(manifest)){Plugin.Instance.Log("Packaged textures missing; using original game textures.");return;}
            foreach(var line in File.ReadAllLines(manifest))
            {
                var parts=line.Split('\t');if(parts.Length!=5)continue;
                string name=Encoding.UTF8.GetString(Convert.FromBase64String(parts[1]));
                files[Key(parts[0],name,int.Parse(parts[2]),int.Parse(parts[3]))]=parts[4];
            }
        }
        internal static Texture Get(Texture source,string palette)
        {
            Initialize();string key=Key(palette,source.name,source.width,source.height);
            if(loaded.TryGetValue(key,out var cached))return cached;
            Texture2D result=null;
            try
            {
                if(!files.TryGetValue(key,out var filename))
                {
                    Plugin.Instance.Log("No packaged texture for "+source.name+" ("+palette+"); keeping original.");
                    return loaded[key]=source;
                }
                if(filename=="-")return loaded[key]=source;
                using(var stream=File.OpenRead(Path.Combine(folder,filename)))
                using(var gzip=new System.IO.Compression.GZipStream(stream,System.IO.Compression.CompressionMode.Decompress))
                using(var reader=new BinaryReader(gzip))
                {
                    if(Encoding.ASCII.GetString(reader.ReadBytes(4))!="EPT1")throw new InvalidDataException("Invalid texture header");
                    int width=reader.ReadInt32(),height=reader.ReadInt32(),mips=reader.ReadInt32();
                    if(width!=source.width||height!=source.height||mips<1||mips>16)throw new InvalidDataException("Texture dimensions mismatch");
                    int bytes=0,w=width,h=height,levels=0;
                    do{bytes=checked(bytes+Math.Max(1,(w+3)/4)*Math.Max(1,(h+3)/4)*16);levels++;if(w==1&&h==1)break;w=Math.Max(1,w/2);h=Math.Max(1,h/2);}while(true);
                    if(mips!=levels)throw new InvalidDataException("Incomplete mip chain");
                    var data=reader.ReadBytes(bytes);if(data.Length!=bytes||reader.Read()!=-1)throw new InvalidDataException("Texture data length mismatch");
                    result=new Texture2D(width,height,TextureFormat.DXT5,true);
                    result.LoadRawTextureData(data);result.Apply(false,true);
                    result.wrapMode=source.wrapMode;result.filterMode=source.filterMode;result.anisoLevel=source.anisoLevel;
                    result.name=source.name+" "+palette;
                    return loaded[key]=result;
                }
            }
            catch(Exception ex)
            {
                if(result!=null)UnityEngine.Object.Destroy(result);
                Plugin.Instance.Log("Packaged texture unavailable for "+source.name+": "+ex.Message);
                return loaded[key]=source;
            }
        }
    }
}
