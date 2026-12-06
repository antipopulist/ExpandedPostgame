using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Buildings;
using Eremite.Characters.Villagers;
using Eremite.Controller.Effects;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Services;
using HarmonyLib;
using UniRx;
namespace Reman.ExpandedPostgame
{
    internal static class SustainableBonusSource
    {
        [ThreadStatic] internal static string Current;
        internal static string For(string name,RecipeModel recipe)
        {
            var sources=SustainableCamps.Sources(name).ToArray();if(sources.Length==0)return null;
            return sources.FirstOrDefault(n=>{
                var b=GameIntegration.Models.GetBuilding(n);
                if(b is GathererHutModel g)return g.recipes.Any(r=>r.GetProducedGood()==recipe?.GetProducedGood());
                if(b is FishingHutModel f)return f.recipes.Any(r=>r.GetProducedGood()==recipe?.GetProducedGood());
                return false;
            })??sources[0];
        }
    }
    [HarmonyPatch(typeof(ProductionCalculator),"GetResult",new[]{typeof(Building),typeof(Good),typeof(RecipeModel),typeof(bool)})]
    internal static class SustainableYieldContext
    {
        private static void Prefix(Building building,RecipeModel recipe,out string __state){__state=SustainableBonusSource.Current;SustainableBonusSource.Current=SustainableBonusSource.For(building.ModelName,recipe);}
        private static void Finalizer(string __state){SustainableBonusSource.Current=__state;}
    }
    [HarmonyPatch(typeof(ProductionCalculator),"GetBuildingProductionBonus")]
    internal static class SustainableYieldBonus
    {
        private static void Postfix(ProductionCalculator __instance,string building,ref float __result){if(SustainableCamps.Sources(building).Any()&&SustainableBonusSource.Current!=null)__result+=__instance.GetBuildingProductionBonus(SustainableBonusSource.Current);}
    }
    [HarmonyPatch(typeof(ProductionCalculator),"GetBuildingExtraProductionBonus")]
    internal static class SustainableExtraBonus
    {
        private static void Postfix(Building building,bool isExtra,ref float __result){float value;if(isExtra&&SustainableCamps.Is(building)&&SustainableBonusSource.Current!=null&&GameIntegration.G.StateService.Effects.buildingPercentageExtraProductionBonus.TryGetValue(SustainableBonusSource.Current,out value))__result+=value;}
    }
    [HarmonyPatch(typeof(EffectsService),"GetBuildingRawProductionRate")]
    internal static class SustainableSpeedBonus
    {
        private static void Prefix(ref BuildingModel buildingModel,RecipeModel recipe){var source=SustainableBonusSource.For(buildingModel.Name,recipe);if(source!=null)buildingModel=GameIntegration.Models.GetBuilding(source);}
    }
    [HarmonyPatch(typeof(EffectsService),"GetBuildingStorageCapacity")]
    internal static class SustainableCapacityBonus
    {
        private static void Postfix(string building,ref int __result){var effects=GameIntegration.G.StateService.Effects;__result+=SustainableCamps.Sources(building).Select(n=>effects.buildingRawStorageBonus.TryGetValue(n,out var v)?v:0).DefaultIfEmpty(0).Max();}
    }
    [HarmonyPatch(typeof(EffectsService),"GrantBuildingStorageCapacity")]
    internal static class SustainableRefreshStorage
    {
        private static void Postfix(string building){foreach(var camp in GameIntegration.G.BuildingsService.GathererHuts.Values.Where(c=>SustainableCamps.Sources(c.ModelName).Contains(building)))GameIntegration.Call(camp.ProductionStorage,"RecalculateCapacity");}
    }
    [HarmonyPatch(typeof(EffectsService),"GetPerksFor")]
    internal static class SustainableBuildingPerks
    {
        private static void Postfix(EffectsService __instance,BuildingModel building,ref List<string> __result)
        {
            if(!SustainableCamps.Sources(building.Name).Any())return;
            __result=(__result??new List<string>()).Concat(SustainableCamps.Sources(building.Name).SelectMany(n=>__instance.GetPerksFor(GameIntegration.Models.GetBuilding(n))??new List<string>())).Distinct().ToList();
        }
    }
    [HarmonyPatch]
    internal static class SustainableLiveBuildingPerks
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(BuildingPerkEffectModel),"OnApply");yield return AccessTools.Method(typeof(BuildingPerkEffectModel),"OnRemove");}
        private static void Postfix(BuildingPerkEffectModel __instance,System.Reflection.MethodBase __originalMethod)
        {
            if(!SustainableCamps.Kinds.Any(k=>k.Sources.Contains(__instance.building.Name)))return;
            foreach(var camp in GameIntegration.G.BuildingsService.GathererHuts.Values.Where(c=>SustainableCamps.Sources(c.ModelName).Contains(__instance.building.Name)&&c.IsFinished()).ToArray())
                if(__originalMethod.Name=="OnApply")__instance.perk.Apply(camp);else __instance.perk.Remove(camp);
        }
    }
    [HarmonyPatch(typeof(WorkplacesService),"GetPerksFor",new[]{typeof(string)})]
    internal static class SustainableWorkplacePerks
    {
        private static void Postfix(WorkplacesService __instance,string building,ref List<string> __result)
        {
            if(SustainableCamps.Sources(building).Any())__result=__result.Concat(SustainableCamps.Sources(building).SelectMany(__instance.GetPerksFor)).Distinct().ToList();
        }
    }
    [HarmonyPatch]
    internal static class SustainableLiveWorkplacePerks
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(WorkplacesService),"AddPerk",new[]{typeof(BuildingModel),typeof(VillagerPerkModel)});yield return AccessTools.Method(typeof(WorkplacesService),"RemovePerk",new[]{typeof(BuildingModel),typeof(VillagerPerkModel)});}
        private static void Postfix(WorkplacesService __instance,BuildingModel building,VillagerPerkModel perk,System.Reflection.MethodBase __originalMethod)
        {
            if(!SustainableCamps.Kinds.Any(k=>k.Sources.Contains(building.Name)))return;
            foreach(var villager in GameIntegration.G.VillagersService.Villagers.Values.Where(v=>SustainableCamps.Is(v)&&SustainableCamps.Sources(v.GetWorkplace().ModelName).Contains(building.Name)).ToArray())
                GameIntegration.Call(__instance,__originalMethod.Name=="AddPerk"?"ApplyVillagerPerk":"RemoveVillagerPerk",villager,perk);
        }
    }
    [HarmonyPatch(typeof(DepositDepletedMonitor),"AddHandle")]
    internal static class SustainableDepletionPerks
    {
        private static void Postfix(DepositDepletedTracker tracker){tracker.handle.Add(SustainableCamps.NodeDepleted.Subscribe(_=>tracker.Update(null)));}
    }
}
