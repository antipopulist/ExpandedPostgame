using System;
using System.Collections.Generic;
using Eremite.Buildings;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal sealed class LumberjackDecorationSync : MonoBehaviour
    {
        private Camp camp;private float nextCheck;
        private void Awake(){camp=GetComponent<Camp>();}
        private void Update()
        {
            if(camp==null||camp.model==null||Time.unscaledTime<nextCheck)return;
            nextCheck=Time.unscaledTime+.5f;LumberjackArt.Decorate(camp);
        }
    }
    internal static class LumberjackArt
    {
        private static readonly Dictionary<Material,Material> materials=new Dictionary<Material,Material>();
        private static Color Cyan(Color color)
        {
            float h,s,v;Color.RGBToHSV(color,out h,out s,out v);
            if((h<.095f||h>.97f)&&s>.38f&&v>.28f){var result=Color.HSVToRGB(.50f,s,v);result.a=color.a;return result;}return color;
        }
        private static Texture RecolorTexture(Texture original)=>PackagedTextures.Get(original,"GatheringCyan-v1");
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
                        material=new Material(source);material.name=source.name+" Lumberjack Cyan";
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
            catch(Exception ex){Plugin.Instance.Log("Lumberjack icon uses the original sprite: "+ex.Message);return source;}
            finally{RenderTexture.active=previous;if(rt!=null)RenderTexture.ReleaseTemporary(rt);}
        }
        private static bool VisibleBranch(Transform child,Transform root)
        {
            for(var t=child;t!=null&&t!=root;t=t.parent)if(!t.gameObject.activeSelf)return false;
            return true;
        }
        private static Bounds TreeBounds(Transform prefab,Quaternion facing)
        {
            bool any=false;var result=new Bounds(Vector3.zero,Vector3.zero);
            foreach(var mesh in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                var renderer=mesh.GetComponent<MeshRenderer>();
                if(renderer==null||!renderer.enabled||mesh.sharedMesh==null||!VisibleBranch(mesh.transform,prefab))continue;
                var bounds=mesh.sharedMesh.bounds;var matrix=Matrix4x4.Rotate(facing)*prefab.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
                for(int corner=0;corner<8;corner++)
                {
                    var point=matrix.MultiplyPoint3x4(bounds.center+Vector3.Scale(bounds.extents,new Vector3((corner&1)==0?-1:1,(corner&2)==0?-1:1,(corner&4)==0?-1:1)));
                    if(!any){result=new Bounds(point,Vector3.zero);any=true;}else result.Encapsulate(point);
                }
            }
            return any?result:new Bounds(new Vector3(.5f,0,.5f),Vector3.one);
        }
        internal static void Decorate(Camp camp)
        {
            var parent=(Transform)AccessTools.Field(typeof(BuildingView),"rotationParent").GetValue(camp.view);
            if(parent==null)parent=camp.transform;
            var existing=parent.Find("Lumberjack Grove");
            var model=camp.IsFinished()&&!camp.IsRemoved.Value?LumberjackHut.SelectedTree(camp):null;
            if(model!=null&&existing!=null&&existing.childCount>0&&existing.GetChild(0).name=="Decorative "+model.Name)return;
            if(existing!=null)
            {
                existing.gameObject.SetActive(false);existing.name="Retired Lumberjack Grove";
                UnityEngine.Object.Destroy(existing.gameObject);
            }
            if(model==null||model.prefabs.Length==0)return;
            var grove=new GameObject("Lumberjack Grove").transform;grove.SetParent(parent,false);
            float w=camp.model.size.x,h=camp.model.size.y;
            var positions=new System.Collections.Generic.List<Vector3>();
            if(camp.ModelName==LumberjackHut.Name)
            {
                var layout=LumberjackGrove.Layout;
                for(int y=0;y<layout.Side;y++)for(int x=0;x<layout.Side;x++)if(layout.Trees[y*layout.Side+x])positions.Add(new Vector3(x,0,y));
            }
            else positions.AddRange(new[]{new Vector3(.15f,0,.2f),new Vector3(w-.45f,0,.2f),new Vector3(.15f,0,h-.5f)});
            var occupied=new HashSet<Vector2Int>();
            var rng=new System.Random(camp.Id);
            for(int i=0;i<positions.Count;i++)
            {
                var prefab=model.prefabs[(camp.Id+i)%model.prefabs.Length];
                var facing=Quaternion.Euler(0,(float)rng.NextDouble()*360f,0);
                float scale=camp.ModelName==LumberjackHut.Name?1f:.55f;var position=positions[i];
                // Ordinary trees intentionally interlock their canopies on the native one-tile grid.
                // Only the Sealed Forest family needs the oversized-tree packing rule.
                bool sealedTree=model.Name=="Last Biome 1"||model.Name=="Last Biome 2"||model.Name=="Last Biome 3"||model.Name=="Last Biome 4";
                if(camp.ModelName==LumberjackHut.Name&&sealedTree)
                {
                    var bounds=TreeBounds(prefab.transform,facing);
                    // Keep large trees recognizable, but fit their canopy in at most a 3x3 patch.
                    scale=Mathf.Min(1f,2.8f/Mathf.Max(.01f,Mathf.Max(bounds.size.x,bounds.size.z)));
                    int wide=Mathf.Max(1,Mathf.CeilToInt(bounds.size.x*scale+.1f));
                    int deep=Mathf.Max(1,Mathf.CeilToInt(bounds.size.z*scale+.1f));
                    int startX=(int)position.x,startY=(int)position.z;var layout=LumberjackGrove.Layout;bool fits=true;
                    for(int y=0;y<deep;y++)for(int x=0;x<wide;x++)
                    {
                        int tx=startX+x,ty=startY+y;
                        if(tx>=layout.Side||ty>=layout.Side||!layout.Trees[ty*layout.Side+tx]||occupied.Contains(new Vector2Int(tx,ty)))fits=false;
                    }
                    if(!fits)continue;
                    for(int y=0;y<deep;y++)for(int x=0;x<wide;x++)occupied.Add(new Vector2Int(startX+x,startY+y));
                    position+=new Vector3(wide*.5f-bounds.center.x*scale,0,deep*.5f-bounds.center.z*scale);
                }
                else
                {
                    // Rotate ordinary trees around their tile center, not the prefab's corner.
                    var center=new Vector3(.5f,0,.5f)*scale;position+=center-facing*center;
                }
                var tree=new GameObject("Decorative "+model.Name).transform;tree.SetParent(grove,false);tree.localPosition=position;tree.localRotation=facing;tree.localScale=Vector3.one*scale;
                foreach(var mesh in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var source=mesh.GetComponent<MeshRenderer>();if(source==null||!source.enabled||mesh.sharedMesh==null||!VisibleBranch(mesh.transform,prefab.transform))continue;
                    var visual=new GameObject(mesh.name);visual.layer=source.gameObject.layer;visual.transform.SetParent(tree,false);
                    var matrix=prefab.transform.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
                    visual.transform.localPosition=matrix.GetColumn(3);visual.transform.localRotation=matrix.rotation;visual.transform.localScale=matrix.lossyScale;
                    visual.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;
                    var renderer=visual.AddComponent<MeshRenderer>();renderer.sharedMaterials=source.sharedMaterials;renderer.shadowCastingMode=source.shadowCastingMode;renderer.receiveShadows=source.receiveShadows;
                }
            }
        }
    }
}
