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
    internal static class DeepMineYieldBonus
    {
        private static void Postfix(ProductionCalculator __instance,string building,ref float __result){if(building==DeepMine.Name)__result+=__instance.GetBuildingProductionBonus(DeepMine.Original);}
    }
    [HarmonyPatch(typeof(ProductionCalculator),"GetBuildingExtraProductionBonus")]
    internal static class DeepMineSecondaryYieldBonus
    {
        private static void Postfix(Building building,bool isExtra,ref float __result)
        {
            float value;if(isExtra&&DeepMine.Is(building)&&GameIntegration.G.StateService.Effects.buildingPercentageExtraProductionBonus.TryGetValue(DeepMine.Original,out value))__result+=value;
        }
    }
    [HarmonyPatch(typeof(EffectsService),"GetBuildingRawProductionRate")]
    internal static class DeepMineSpeedBonus
    {
        // Native clamping still happens after adding the inherited modifier.
        private static void Prefix(ref BuildingModel buildingModel){if(buildingModel.Name==DeepMine.Name)buildingModel=GameIntegration.Models.GetBuilding(DeepMine.Original);}
    }
    [HarmonyPatch(typeof(EffectsService),"GetBuildingStorageCapacity")]
    internal static class DeepMineStorageBonus
    {
        private static void Postfix(string building,ref int __result){int value;if(building==DeepMine.Name&&GameIntegration.G.StateService.Effects.buildingRawStorageBonus.TryGetValue(DeepMine.Original,out value))__result+=value;}
    }
    [HarmonyPatch(typeof(EffectsService),"GrantBuildingStorageCapacity")]
    internal static class DeepMineRefreshStorage
    {
        private static void Postfix(string building){if(building==DeepMine.Original)foreach(var camp in GameIntegration.G.BuildingsService.Mines.Values.Where(DeepMine.Is))GameIntegration.Call(camp.ProductionStorage,"RecalculateCapacity");}
    }
    [HarmonyPatch(typeof(EffectsService),"GetPerksFor")]
    internal static class DeepMineBuildingPerks
    {
        private static void Postfix(EffectsService __instance,BuildingModel building,ref List<string> __result)
        {
            if(building.Name!=DeepMine.Name)return;
            __result=(__result??new List<string>()).Concat(__instance.GetPerksFor(GameIntegration.Models.GetBuilding(DeepMine.Original))??new List<string>()).ToList();
        }
    }
    [HarmonyPatch]
    internal static class DeepMineLiveBuildingPerks
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(BuildingPerkEffectModel),"OnApply");yield return AccessTools.Method(typeof(BuildingPerkEffectModel),"OnRemove");}
        private static void Postfix(BuildingPerkEffectModel __instance,System.Reflection.MethodBase __originalMethod)
        {
            if(__instance.building.Name!=DeepMine.Original)return;
            foreach(var camp in GameIntegration.G.BuildingsService.Mines.Values.Where(c=>DeepMine.Is(c)&&c.IsFinished()).ToArray())
                if(__originalMethod.Name=="OnApply")__instance.perk.Apply(camp);else __instance.perk.Remove(camp);
        }
    }
    [HarmonyPatch(typeof(WorkplacesService),"GetPerksFor",new[]{typeof(string)})]
    internal static class DeepMineWorkplacePerks
    {
        private static void Postfix(WorkplacesService __instance,string building,ref List<string> __result)
        {
            if(building==DeepMine.Name)__result=__result.Concat(__instance.GetPerksFor(DeepMine.Original)).ToList();
        }
    }
    [HarmonyPatch]
    internal static class DeepMineLiveWorkplacePerks
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(WorkplacesService),"AddPerk",new[]{typeof(BuildingModel),typeof(VillagerPerkModel)});yield return AccessTools.Method(typeof(WorkplacesService),"RemovePerk",new[]{typeof(BuildingModel),typeof(VillagerPerkModel)});}
        private static void Postfix(WorkplacesService __instance,BuildingModel building,VillagerPerkModel perk,System.Reflection.MethodBase __originalMethod)
        {
            if(building.Name!=DeepMine.Original)return;
            foreach(var villager in GameIntegration.G.VillagersService.Villagers.Values.Where(DeepMine.Is).ToArray())
                GameIntegration.Call(__instance,__originalMethod.Name=="AddPerk"?"ApplyVillagerPerk":"RemoveVillagerPerk",villager,perk);
        }
    }
 }
