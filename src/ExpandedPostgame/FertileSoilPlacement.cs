using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Buildings;
using Eremite.Controller;
using Eremite.View.HUD;
using Eremite.View.HUD.Construction;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    // Reuse the native road drag planner, but construct a paid soil job on each valid tile.
    internal sealed class FertileSoilRequest : GroupRequest
    {
        private readonly BuildingModel model;
        public override BuildingModel Model => model;
        internal FertileSoilRequest(BuildingModel model,RoadPlanner planner,Action finished):base(planner,finished){this.model=model;}
        protected override void Spawn(List<Vector2Int> positions)
        {
            var creator=new BuildingCreator();
            foreach(var field in positions.Distinct())
            {
                if(!MapService.InBounds(field)||!model.allowedTerrains.Contains(MapService.GetField(field).Type)
                    ||!MapService.IsFieldEmpty(field)||GladesService.IsGlade(field)||OreService.HasOre(field))continue;
                var building=creator.CreateBuilding(model);
                building.SetPosition(field.ToWorld());
                if(!building.CanBePlaced()){UnityEngine.Object.Destroy(building.gameObject);continue;}
                building.ManualPlacingFinished();
            }
        }
    }
    [HarmonyPatch(typeof(BuildingsPanel),"CreateRequest")]
    internal static class FertileSoilDragPlacement
    {
        private static bool Prefix(BuildingsPanel __instance,BuildingModel model,RoadPlanner ___roadPlanner,ref IBuildingRequest __result)
        {
            if(model.Name!=ExperimentalBlueprints.SoilName)return true;
            __result=new FertileSoilRequest(model,___roadPlanner,()=>GameIntegration.Call(__instance,"PlacingFinished"));
            return false;
        }
    }
}
