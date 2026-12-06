using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Buildings;
using Eremite.Characters.Villagers;
using Eremite.Controller.Effects;
using Eremite.Model.Effects;
using Eremite.Services;
using HarmonyLib;
using UniRx;
namespace Reman.ExpandedPostgame
{
    [HarmonyPatch(typeof(ProductionCalculator),"GetBuildingProductionBonus")]
    internal static class HutYieldBonus
    {
        private static void Postfix(ProductionCalculator __instance,string building,ref float __result){if(LumberjackHut.IsName(building))__result+=__instance.GetBuildingProductionBonus(LumberjackHut.Original);}
    }
    [HarmonyPatch(typeof(ProductionCalculator),"GetBuildingExtraProductionBonus")]
    internal static class HutSecondaryYieldBonus
    {
        private static void Postfix(Building building,bool isExtra,ref float __result)
        {
            float value;if(isExtra&&LumberjackHut.Is(building)&&GameIntegration.G.StateService.Effects.buildingPercentageExtraProductionBonus.TryGetValue(LumberjackHut.Original,out value))__result+=value;
        }
    }
    [HarmonyPatch(typeof(EffectsService),"GetBuildingRawProductionRate")]
    internal static class HutSpeedBonus
    {
        // Native clamping still happens after adding the inherited modifier.
        private static void Prefix(ref BuildingModel buildingModel){if(LumberjackHut.IsName(buildingModel.Name))buildingModel=GameIntegration.Models.GetBuilding(LumberjackHut.Original);}
    }
    [HarmonyPatch(typeof(EffectsService),"GetBuildingStorageCapacity")]
    internal static class HutStorageBonus
    {
        private static void Postfix(string building,ref int __result){int value;if(LumberjackHut.IsName(building)&&GameIntegration.G.StateService.Effects.buildingRawStorageBonus.TryGetValue(LumberjackHut.Original,out value))__result+=value;}
    }
    [HarmonyPatch(typeof(EffectsService),"GrantBuildingStorageCapacity")]
    internal static class HutRefreshStorage
    {
        private static void Postfix(string building){if(building==LumberjackHut.Original)foreach(var camp in GameIntegration.G.BuildingsService.Camps.Values.Where(LumberjackHut.Is))GameIntegration.Call(camp.ProductionStorage,"RecalculateCapacity");}
    }
    [HarmonyPatch(typeof(EffectsService),"GetPerksFor")]
    internal static class HutBuildingPerks
    {
        private static void Postfix(EffectsService __instance,BuildingModel building,ref List<string> __result)
        {
            if(!LumberjackHut.IsName(building.Name))return;
            __result=(__result??new List<string>()).Concat(__instance.GetPerksFor(GameIntegration.Models.GetBuilding(LumberjackHut.Original))??new List<string>()).ToList();
        }
    }
    [HarmonyPatch]
    internal static class HutLiveBuildingPerks
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(BuildingPerkEffectModel),"OnApply");yield return AccessTools.Method(typeof(BuildingPerkEffectModel),"OnRemove");}
        private static void Postfix(BuildingPerkEffectModel __instance,System.Reflection.MethodBase __originalMethod)
        {
            if(__instance.building.Name!=LumberjackHut.Original)return;
            foreach(var camp in GameIntegration.G.BuildingsService.Camps.Values.Where(c=>LumberjackHut.Is(c)&&c.IsFinished()).ToArray())
                if(__originalMethod.Name=="OnApply")__instance.perk.Apply(camp);else __instance.perk.Remove(camp);
        }
    }
    [HarmonyPatch(typeof(WorkplacesService),"GetPerksFor",new[]{typeof(string)})]
    internal static class HutWorkplacePerks
    {
        private static void Postfix(WorkplacesService __instance,string building,ref List<string> __result)
        {
            if(LumberjackHut.IsName(building))__result=__result.Concat(__instance.GetPerksFor(LumberjackHut.Original)).ToList();
        }
    }
    [HarmonyPatch]
    internal static class HutLiveWorkplacePerks
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(WorkplacesService),"AddPerk",new[]{typeof(BuildingModel),typeof(VillagerPerkModel)});yield return AccessTools.Method(typeof(WorkplacesService),"RemovePerk",new[]{typeof(BuildingModel),typeof(VillagerPerkModel)});}
        private static void Postfix(WorkplacesService __instance,BuildingModel building,VillagerPerkModel perk,System.Reflection.MethodBase __originalMethod)
        {
            if(building.Name!=LumberjackHut.Original)return;
            foreach(var villager in GameIntegration.G.VillagersService.Villagers.Values.Where(LumberjackHut.Is).ToArray())
                GameIntegration.Call(__instance,__originalMethod.Name=="AddPerk"?"ApplyVillagerPerk":"RemoveVillagerPerk",villager,perk);
        }
    }
    [HarmonyPatch(typeof(NaturalResourceDepletedHooksMonitor),"AddHandle")]
    internal static class HutTreeCornerstones
    {
        private static void Postfix(NaturalResourceDepletedTracker tracker){tracker.handle.Add(LumberjackHut.TreeFelled.Subscribe(_=>tracker.Update(null)));}
    }
    [HarmonyPatch(typeof(Eremite.Services.Monitors.CampsMonitor),"HasNoResources")]
    internal static class HutNoMissingTreesAlert
    {
        private static bool Prefix(Camp camp,ref bool __result){if(!LumberjackHut.Is(camp))return true;__result=false;return false;}
    }
    [HarmonyPatch(typeof(Eremite.Services.Monitors.NoTreesMarkedMonitor),"HaveAnyCamps")]
    internal static class HutDoesNotNeedTreeMarking
    {
        private static void Postfix(ref bool __result){if(__result)__result=GameIntegration.G.BuildingsService.Camps.Values.Any(c=>!LumberjackHut.Is(c)&&c.IsFinished());}
    }

}
