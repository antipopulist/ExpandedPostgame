using System;
using System.Collections.Generic;
using System.Linq;
using ATS_API.Localization;
using Eremite.Buildings;
using Eremite.Characters;
using Eremite.MapObjects;
using Eremite.Model;
using Eremite.Services;
using Eremite.View;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal sealed class DeepMine : Serviceable
    {
        internal const string Name=GameIntegration.Id+"_DeepMine";
        internal const string Original="Mine";
        internal static MineModel Model;
        private static AutomatonBuildingPerkModel driller;
        internal static bool Is(Building building)=>building!=null&&building.ModelName==Name;
        internal static bool Is(Eremite.Characters.Actor actor)=>actor!=null&&actor.HasWorkplace()&&Is(actor.GetWorkplace());
        private static LocaText Text(string key,string value)=>LocalizationManager.ToLocaText(GameIntegration.Id,"DeepMine",key,value,SystemLanguage.English);
        internal static void Register()
        {
            if(Model!=null)return;
            var source=(MineModel)Settings.GetBuilding(Original);
            var robot=UnityEngine.Object.Instantiate(Settings.Automatons.First(a=>a.behaviour==ActorTaskType.CollectorWorkerAutomaton&&a.occupiesWorkplace));
            robot.name=Name+"_Automaton";robot.displayName=Text("automatonName","Mining Automaton");robot.description=Text("automatonDesc","Works continuously in the Deep Mine without breaks.");
            Settings.Automatons=Settings.Automatons.Concat(new[]{robot}).ToArray();ResetCache("automatonsCache");
            driller=ScriptableObject.CreateInstance<AutomatonBuildingPerkModel>();driller.name=Name+"_Driller";driller.model=robot;driller.amount=1;driller.icon=robot.icon;
            AccessTools.Field(typeof(BuildingPerkModel),"displayName").SetValue(driller,Text("drillerName","Automated Excavation"));
            AccessTools.Field(typeof(BuildingPerkModel),"description").SetValue(driller,Text("drillerDesc","Adds one Mining Automaton to a worker slot."));driller.formatDescription=false;
            Model=UnityEngine.Object.Instantiate(source);Model.name=Name;
            Model.initiallyEssential=false;Model.canBePicked=false;Model.maxAmount=0;Model.replaces=null;Model.dlc=DLCType.None;
            Model.displayName=Text("displayName","Deep Mine");
            AccessTools.Field(typeof(BuildingModel),"description").SetValue(Model,Text("description","Extracts renewable resources from deep underground. Choose which resource to mine; no deposit required."));
            Model.recipes=source.recipes.ToArray();
            Model.levels=source.levels.Select(l=>new BuildingLevelModel{requiredGoods=l.requiredGoods,options=l.options.Select(Upgrade).ToArray()}).ToArray();
            var holder=new GameObject("Deep Mine Prefab");holder.transform.SetParent(Plugin.Instance.transform,false);holder.SetActive(false);
            Model.prefab=UnityEngine.Object.Instantiate(source.prefab,holder.transform);Model.prefab.model=Model;
            try{DeepMineArt.Recolor(Model.prefab.gameObject);Model.icon=DeepMineArt.CyanIcon(source.icon);}catch(Exception ex){Plugin.Instance.Log("Deep Mine recoloring: "+ex);}
            Settings.Buildings=Settings.Buildings.Concat(new BuildingModel[]{Model}).ToArray();ResetCache("buildingsCache");
            Plugin.Instance.Log("Registered Deep Mine with "+Model.recipes.Length+" resources and "+Model.levels.Length+" upgrade levels.");
        }
        private static void ResetCache(string name){var cache=AccessTools.Field(typeof(Settings),name).GetValue(Settings);AccessTools.Field(cache.GetType(),"cache").SetValue(cache,null);}
        private static IEnumerable<BuildingPerkModel> WithoutCharges(BuildingPerkModel perk)
        {
            if(perk is MineChargesBuildingPerkModel)yield break;
            if(perk is CompositeBuildingPerkModel composite){foreach(var child in composite.nestedPerks.SelectMany(WithoutCharges))yield return child;}
            else yield return perk;
        }
        private static BuildingPerkModel Upgrade(BuildingPerkModel perk)
        {
            var remaining=WithoutCharges(perk).ToArray();
            if(remaining.Length==0)return driller;
            if(!(perk is CompositeBuildingPerkModel))return perk;
            var result=ScriptableObject.CreateInstance<DeepMineUpgrade>();result.name=Name+"_"+perk.Name;result.Perks=remaining;result.icon=perk.icon;
            AccessTools.Field(typeof(BuildingPerkModel),"displayName").SetValue(result,AccessTools.Field(typeof(BuildingPerkModel),"displayName").GetValue(perk));
            return result;
        }
        internal static RecipeState Selected(Mine mine)=>mine.state.recipes.FirstOrDefault(r=>r.active)??mine.state.recipes.First();
        internal static void Normalize(Mine mine){var selected=Selected(mine);foreach(var recipe in mine.state.recipes)recipe.active=ReferenceEquals(recipe,selected);}
        internal static void Next(Mine mine){var list=mine.state.recipes;if(list.Count<2)return;int next=(list.IndexOf(Selected(mine))+1)%list.Count;for(int i=0;i<list.Count;i++)list[i].active=i==next;OutpostWindow.PlayUpgradeButtonSound();}
    }
    public sealed class DeepMineUpgrade : BuildingPerkModel
    {
        public BuildingPerkModel[] Perks;
        public override bool IsPositive=>true;
        public override bool IsGlobal=>Perks.Any(p=>p.IsGlobal);
        protected override string GetFormatedDescription(Building building)=>string.Join("\n",Perks.Select(p=>p.GetDescription(building)));
        public override string GetAmountText()=>Perks.FirstOrDefault()?.GetAmountText();
        protected override void OnApply(Building building){foreach(var perk in Perks)perk.Apply(building);}
        protected override void OnRemove(Building building){foreach(var perk in Perks)perk.Remove(building);}
        public override void PreviewStart(Building building){foreach(var perk in Perks)perk.PreviewStart(building);}
        public override void PreviewEnd(Building building){foreach(var perk in Perks)perk.PreviewEnd(building);}
    }
    [HarmonyPatch(typeof(Mine),"SetUp")]
    internal static class DeepMineSelection{private static void Postfix(Mine __instance){if(DeepMine.Is(__instance))DeepMine.Normalize(__instance);}}
    [HarmonyPatch(typeof(Mine),"IsOnRequiredOre")]
    internal static class DeepMinePlacement{private static bool Prefix(Mine __instance,ref bool __result){if(!DeepMine.Is(__instance))return true;__result=true;return false;}}
    [HarmonyPatch(typeof(Mine),"GetOreUnderMine")]
    internal static class DeepMineNoDeposits{private static bool Prefix(Mine __instance,ref Ore[] __result){if(!DeepMine.Is(__instance))return true;__result=Array.Empty<Ore>();return false;}}
    [HarmonyPatch(typeof(Mine),"RemoveCharges")]
    internal static class DeepMineRenewable{private static bool Prefix(Mine __instance)=>!DeepMine.Is(__instance);}
    [HarmonyPatch]
    internal static class DeepMineCharges
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(Mine),"GetChargesLeft");yield return AccessTools.Method(typeof(Mine),"GetMaxCharges");}
        private static bool Prefix(Mine __instance,ref int __result){if(!DeepMine.Is(__instance))return true;__result=int.MaxValue;return false;}
    }
    [HarmonyPatch(typeof(Mine),"CanGather",new[]{typeof(RecipeState)})]
    internal static class DeepMineVisibleRecipe{private static bool Prefix(Mine __instance,RecipeState recipe,ref bool __result){if(!DeepMine.Is(__instance))return true;__result=ReferenceEquals(recipe,DeepMine.Selected(__instance));return false;}}
    [HarmonyPatch(typeof(Mine),"SwitchProductionOf")]
    internal static class DeepMineSwitch{private static bool Prefix(Mine __instance){if(!DeepMine.Is(__instance))return true;DeepMine.Next(__instance);return false;}}
    [HarmonyPatch(typeof(Mine),"GetPossibleProducts")]
    internal static class DeepMineStoredProducts
    {
        private static bool Prefix(Mine __instance,ref IEnumerable<string> __result){if(!DeepMine.Is(__instance))return true;__result=__instance.model.recipes.SelectMany(r=>r.extraProduction.Select(g=>g.Name).Prepend(r.producedGood.Name)).Distinct();return false;}
    }
    [HarmonyPatch(typeof(Eremite.Services.Monitors.MinesMonitor),"HasNoOres")]
    internal static class DeepMineNoMissingOreAlert{private static bool Prefix(Mine mine,ref bool __result){if(!DeepMine.Is(mine))return true;__result=false;return false;}}
    [HarmonyPatch(typeof(MinePlanOverlay),"IsCorrectFreeOre",new[]{typeof(Field)})]
    internal static class DeepMineNoOreHighlight{private static bool Prefix(Mine ___mine,ref bool __result){if(!DeepMine.Is(___mine))return true;__result=false;return false;}}
}
