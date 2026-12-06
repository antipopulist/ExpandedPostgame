using System.Linq;
using Eremite.Buildings;
using Eremite.Model;
using Eremite.Services;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal static class LumberjackGrove
    {
        internal static LumberjackGroveLayout Layout;
        internal static FootprintMap Passage;
        internal static void Configure(CampModel model,CampModel original)
        {
            var rotator=(Transform)AccessTools.Field(typeof(BuildingView),"rotationParent").GetValue(model.prefab.view);
            var entrance=(Transform)AccessTools.Field(typeof(Building),"entrance").GetValue(model.prefab);
            var local=rotator.InverseTransformPoint(entrance.position);
            Layout=new LumberjackGroveLayout(original.maxDistance-3,original.size.x,original.size.y,local.x,local.z);
            var fields=new FieldType[Layout.Side*Layout.Side];var path=new FieldType[fields.Length];
            for(int y=0;y<Layout.Side;y++)for(int x=0;x<Layout.Side;x++)
            {
                int i=y*Layout.Side+x;
                fields[i]=Layout.InCore(x,y)?original.footprintMap.Get(x-Layout.OffsetX,y-Layout.OffsetY,0,false):Layout.Trees[i]?FieldType.Sand:FieldType.None;
                if(Layout.Passage[i])fields[i]=FieldType.None;
                path[i]=Layout.Passage[i]?FieldType.Sand:FieldType.None;
            }
            model.size=new Vector2Int(Layout.Side,Layout.Side);model.traversable=false;
            model.footprintMap=new FootprintMap{width=Layout.Side,height=Layout.Side,fields=fields};
            Passage=new FootprintMap{width=Layout.Side,height=Layout.Side,fields=path};
            var shift=new Vector3(Layout.OffsetX,0,Layout.OffsetY);
            foreach(Transform child in rotator)child.localPosition+=shift;
            // Construction writes Content.localPosition every update; shift its saved endpoints too.
            // Keep hierarchy paths intact for the native animation clips and upgrade parts.
            foreach(var animator in model.prefab.GetComponentsInChildren<ConstructionAnimator>(true))
            {
                var parentField=AccessTools.Field(animator.GetType(),"buildingParent");
                var animated=parentField?.GetValue(animator) as Transform;
                if(animated==null||animated.parent!=rotator)continue;
                foreach(var name in new[]{"unconstructedPosition","constructedPosition"})
                {
                    var field=AccessTools.Field(animator.GetType(),name);
                    if(field!=null)field.SetValue(animator,(Vector3)field.GetValue(animator)+shift);
                }
            }
            Plugin.Instance.Log($"Lumberjack grove radius {Layout.Radius}, footprint {Layout.Side}x{Layout.Side}, {Layout.Trees.Count(t=>t)} tree tiles.");
        }
    }
    [HarmonyPatch(typeof(ConstructionService),"CanPlaceOnGrid")]
    internal static class LumberjackClearExit
    {
        private static void Postfix(Building mapObject,ref bool __result)
        {
            if(!__result||mapObject.ModelName!=LumberjackHut.Name)return;
            var map=GameIntegration.G.MapService;
            for(int y=0;y<mapObject.Size.y;y++)for(int x=0;x<mapObject.Size.x;x++)
            {
                if(LumberjackGrove.Passage.Get(x,y,mapObject.Rotation,mapObject.IsMirrored)==FieldType.None)continue;
                var pos=mapObject.Field+new Vector2Int(x,y);
                if(!map.InBounds(pos)||!mapObject.BuildingModel.allowedTerrains.Contains(map.GetField(pos).Type)||GameIntegration.G.GladesService.IsGlade(pos)) {__result=false;return;}
                var obstacle=map.GetObjectOn(pos);
                if(!ReferenceEquals(obstacle,mapObject)&&!map.IsTraversable(pos)){__result=false;return;}
            }
        }
    }

}
