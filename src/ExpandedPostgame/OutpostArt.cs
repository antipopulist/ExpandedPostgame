using System;
using System.Collections.Generic;
using Eremite.Buildings;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal static class OutpostArt
    {
        private static readonly Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
        private static Color Cyan(Color color)
        {
            float h,s,v;Color.RGBToHSV(color,out h,out s,out v);
            if((h<.095f||h>.5f)&&s>.38f&&v>.28f){var result=Color.HSVToRGB(.46f,s,v);result.a=color.a;return result;}return color;
        }
        private static Texture RecolorTexture(Texture original)=>PackagedTextures.Get(original,"OutpostTeal-v1");
        internal static void Recolor(GameObject root)
        {
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var list=renderer.sharedMaterials;
                for(int i=0;i<list.Length;i++)
                {
                    var source=list[i];if(source==null)continue;Material material;
                    if(!materials.TryGetValue(source,out material))
                    {
                        material=new Material(source);material.name=source.name+" Citadel Outpost Teal";
                        foreach(var prop in source.GetTexturePropertyNames())
                            if((prop.ToLowerInvariant().Contains("albedo")||prop=="_MainTex"||prop=="_BaseMap"||prop.ToLowerInvariant().Contains("diffuse"))&&source.GetTexture(prop)!=null)material.SetTexture(prop,RecolorTexture(source.GetTexture(prop)));
                        foreach(var prop in new[]{"_Color","_BaseColor"})if(material.HasProperty(prop))material.SetColor(prop,Cyan(material.GetColor(prop)));
                        materials[source]=material;
                    }
                    list[i]=material;
                }
                renderer.sharedMaterials=list;
            }
        }
        internal static Sprite CyanIcon(Sprite source)
        {
            if(source==null)return null;
            var previous=RenderTexture.active;RenderTexture rt=null;
            try
            {
                var rect=source.textureRect;
                rt=RenderTexture.GetTemporary(source.texture.width,source.texture.height,0,RenderTextureFormat.ARGB32);
                Graphics.Blit(source.texture,rt);RenderTexture.active=rt;
                var texture=new Texture2D((int)rect.width,(int)rect.height,TextureFormat.RGBA32,false);
                texture.ReadPixels(rect,0,0);var pixels=texture.GetPixels();
                for(int i=0;i<pixels.Length;i++)pixels[i]=Cyan(pixels[i]);
                texture.SetPixels(pixels);texture.Apply();
                return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),source.pixelsPerUnit);
            }
            catch(Exception ex){Plugin.Instance.Log("Citadel Outpost icon uses the original sprite: "+ex.Message);return source;}
            finally{RenderTexture.active=previous;if(rt!=null)RenderTexture.ReleaseTemporary(rt);}
        }
    }
}
