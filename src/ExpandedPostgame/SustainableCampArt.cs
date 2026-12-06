using System;
using System.Linq;
using Eremite.Buildings;
using Eremite.Model;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    // Reconcile after save data binds as well as construction completion, without rebuilding unchanged visuals.
    internal sealed class SustainableCampDecorationSync : MonoBehaviour
    {
        private GathererHut hut;private float nextCheck;
        private void Awake(){hut=GetComponent<GathererHut>();}
        private void Update()
        {
            if(hut==null||hut.model==null||Time.unscaledTime<nextCheck)return;
            nextCheck=Time.unscaledTime+.5f;SustainableCampArt.Decorate(hut);
        }
    }
    internal static class SustainableCampArt
    {
        // Two front-side nodes and three rear nodes surround the front-center 2x2 camp.
        internal static readonly Vector2Int[] Slots={new Vector2Int(0,0),new Vector2Int(4,0),new Vector2Int(0,2),new Vector2Int(2,2),new Vector2Int(4,2)};
        internal static void Configure(GathererHutModel model,GathererHutModel original)
        {
            var rotator=(Transform)AccessTools.Field(typeof(BuildingView),"rotationParent").GetValue(model.prefab.view);
            var scale=new Vector3(2f/original.size.x,1,2f/original.size.y);var shift=new Vector3(2,0,0);
            foreach(Transform child in rotator){child.localPosition=Vector3.Scale(child.localPosition,scale)+shift;child.localScale=Vector3.Scale(child.localScale,scale);}
            foreach(var animator in model.prefab.GetComponentsInChildren<ConstructionAnimator>(true))
            {
                var field=AccessTools.Field(animator.GetType(),"buildingParent");var animated=field?.GetValue(animator) as Transform;
                if(animated==null||animated.parent!=rotator)continue;
                foreach(var name in new[]{"unconstructedPosition","constructedPosition"})
                {
                    var endpoint=AccessTools.Field(animator.GetType(),name);if(endpoint!=null)endpoint.SetValue(animator,Vector3.Scale((Vector3)endpoint.GetValue(animator),scale)+shift);
                }
            }
            model.size=new Vector2Int(6,4);model.traversable=false;
            model.footprintMap=new FootprintMap{width=6,height=4,fields=Enumerable.Repeat(FieldType.Sand,24).ToArray()};
            // Worker entrance remains on the front-center camp; decorations cannot block its approach.
            var entrance=(Transform)AccessTools.Field(typeof(Building),"entrance").GetValue(model.prefab);
            entrance.localPosition=new Vector3(3,entrance.localPosition.y,.25f);
        }
        internal static void Decorate(GathererHut hut)
        {
            var rotator=(Transform)AccessTools.Field(typeof(BuildingView),"rotationParent").GetValue(hut.view);
            var existing=rotator.Find("Renewable Nodes");
            var node=hut.IsFinished()&&!hut.IsRemoved.Value?SustainableCamps.Selected(hut):null;
            if(node!=null&&existing!=null&&existing.childCount==Slots.Length&&existing.GetChild(0).name==node.Name)return;
            if(existing!=null)
            {
                existing.gameObject.SetActive(false);existing.name="Retired Renewable Nodes";
                UnityEngine.Object.Destroy(existing.gameObject);
            }
            if(node==null)return;
            var root=new GameObject("Renewable Nodes").transform;root.SetParent(rotator,false);
            var rng=new System.Random(hut.Id);
            foreach(var slot in Slots)
            {
                Transform prefab=node is ResourceDepositModel deposit?deposit.prefabs[rng.Next(deposit.prefabs.Length)].transform:((LakeModel)node).prefabs[rng.Next(((LakeModel)node).prefabs.Length)].transform;
                var visual=new GameObject(node.Name).transform;visual.SetParent(root,false);
                float angle=(float)rng.NextDouble()*360f;var facing=Quaternion.Euler(0,angle,0);
                float cosine=Mathf.Abs(Mathf.Cos(angle*Mathf.Deg2Rad)),sine=Mathf.Abs(Mathf.Sin(angle*Mathf.Deg2Rad));
                float width=cosine*node.size.x+sine*node.size.y,depth=sine*node.size.x+cosine*node.size.y;
                float factor=2f/Mathf.Max(1,Mathf.Max(width,depth));
                var center=new Vector3(node.size.x*.5f,0,node.size.y*.5f);
                visual.localPosition=new Vector3(slot.x+1,0,slot.y+1)-facing*(center*factor);
                visual.localRotation=facing;visual.localScale=Vector3.one*factor;
                foreach(var mesh in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var source=mesh.GetComponent<MeshRenderer>();if(source==null||!source.enabled||mesh.sharedMesh==null||!Visible(mesh.transform,prefab))continue;
                    var part=new GameObject(mesh.name);part.layer=source.gameObject.layer;part.transform.SetParent(visual,false);
                    var matrix=prefab.worldToLocalMatrix*mesh.transform.localToWorldMatrix;
                    part.transform.localPosition=matrix.GetColumn(3);part.transform.localRotation=matrix.rotation;part.transform.localScale=matrix.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh=mesh.sharedMesh;var renderer=part.AddComponent<MeshRenderer>();renderer.sharedMaterials=source.sharedMaterials;renderer.shadowCastingMode=source.shadowCastingMode;renderer.receiveShadows=source.receiveShadows;
                }
            }
        }
        private static bool Visible(Transform child,Transform root){for(var t=child;t!=null&&t!=root;t=t.parent)if(!t.gameObject.activeSelf)return false;return true;}
    }
}
