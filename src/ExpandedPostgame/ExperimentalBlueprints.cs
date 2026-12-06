using System;
using System.Collections.Generic;
using System.Linq;
using ATS_API.Localization;
using Eremite.Buildings;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Model.State;
using Eremite.Services;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal sealed class ExperimentalBlueprints : Serviceable
    {
        internal const string SoilName=GameIntegration.Id+"_FertileSoil";
        internal static bool Granting;
        private static readonly System.Random random=new System.Random();
        internal static bool Current
        {
            get
            {
                if(!GameIntegration.Active)return false;
                var rewards=GameIntegration.G.StateService.ReputationRewards;
                GameIntegration.State.ReconcileBlueprintQueue(rewards.wildPicksLeft);
                return rewards.currentPick?.isWild==true&&GameIntegration.State.ExperimentalBlueprintQueue.FirstOrDefault();
            }
        }
        internal static void Register()
        {
            if(Settings.Buildings.Any(b=>b.Name==SoilName))return;
            var source=(SpawnerModel)Settings.GetBuilding("Biome Grass Spawner");
            var model=UnityEngine.Object.Instantiate(source);model.name=SoilName;
            model.initiallyEssential=false;model.canBePicked=false;model.dlc=DLCType.None;model.maxAmount=0;
            model.requiredGoods=new[]{new GoodRef{good=GameIntegration.Good("Dye"),amount=10}};
            model.blockRequiredGoodsScaling=true;model.constructionPerSec=1f/30f;model.maxBuilders=1;
            model.allowedTerrains=new[]{FieldType.Sand};model.size=Vector2Int.one;model.repeatable=true;
            var soil=ScriptableObject.CreateInstance<SpawnFertileSoilOnEffectModel>();soil.name=SoilName+"_Grow";
            model.effects=new EffectModel[]{soil};
            model.displayName=LocalizationManager.ToLocaText(GameIntegration.Id,"FertileSoil","displayName","Fertile Soil",SystemLanguage.English);
            AccessTools.Field(typeof(BuildingModel),"description").SetValue(model,LocalizationManager.ToLocaText(GameIntegration.Id,"FertileSoil","description","Enrich one tile with dye to create permanent fertile soil. Requires a farm field to grow crops.",SystemLanguage.English));
            var holder=new GameObject("Fertile Soil Prefab");holder.transform.SetParent(Plugin.Instance.transform,false);holder.SetActive(false);
            model.prefab=UnityEngine.Object.Instantiate(source.prefab,holder.transform);model.prefab.model=model;
            Settings.Buildings=Settings.Buildings.Concat(new BuildingModel[]{model}).ToArray();
            var cache=AccessTools.Field(typeof(Settings),"buildingsCache").GetValue(Settings);
            AccessTools.Field(cache.GetType(),"cache").SetValue(cache,null);
        }
        private static readonly string[] pool={"Homestead","Rainpunk Foundry","Finesmith",SoilName,LumberjackHut.Name,DeepMine.Name};
        private static IEnumerable<BuildingModel> Eligible => Settings.Buildings.Where(b=>pool.Contains(b.Name)||GeyserBlueprints.Names.Contains(b.Name)||SustainableCamps.Kinds.Any(k=>k.Name==b.Name&&SustainableCamps.Nodes(k).Length>0))
            .Where(b=>b.HasAccessTo()&&!GameIntegration.G.GameContentService.IsUnlocked(b));
        internal static bool Available => Eligible.Any();
        internal static List<ReputationReward> Roll()
        {
            return Eligible.OrderBy(_=>random.Next()).Take(3).Select(b=>new ReputationReward{building=b.Name,set="Experimental"}).ToList();
        }
        internal static void Buy()
        {
            if(!GameIntegration.HasOutpost)return;
            var state=GameIntegration.State;int price=OutpostActions.Price("experimental",150);
            var amber=GameIntegration.Good("Amber");
            if(GameIntegration.G.StorageService.GetAmount(amber.Name)<price){GameIntegration.Message="Not enough amber.";return;}
            if(!Available)return;
            Granting=true;
            try{GameIntegration.G.ReputationRewardsService.GrantWildPick();}finally{Granting=false;}
            GameIntegration.G.StorageService.Remove(new Good(amber.Name,price),StorageOperationType.Other);
            PostgameOrders.Spend(price);
            state.Purchases["experimental"]=OutpostActions.Count("experimental")+1;
            SoundsManager.PlaySoundEffect(Sounds.TraderTransactionCompleted);
        }
    }
    [HarmonyPatch(typeof(ReputationRewardsService),"GrantWildPick")]
    internal static class TrackExperimentalGrant
    {
        private static void Prefix()
        {
            if(!GameIntegration.Active)return;
            GameIntegration.State.QueueBlueprint(ExperimentalBlueprints.Granting,GameIntegration.G.StateService.ReputationRewards.wildPicksLeft);
        }
    }
    [HarmonyPatch(typeof(ReputationRewardsService),"CreateNextPicks")]
    internal static class GenerateExperimentalPick
    {
        private static bool Prefix(ReputationRewardsService __instance,ref ReputationPickState __result)
        {
            if(!GameIntegration.Active)return true;
            GameIntegration.State.ReconcileBlueprintQueue(GameIntegration.G.StateService.ReputationRewards.wildPicksLeft);
            if(!GameIntegration.State.ExperimentalBlueprintQueue.FirstOrDefault())return true;
            if((int)GameIntegration.Call(__instance,"CountRegularRewardsToCollect")>0)return true;
            __result=(ReputationPickState)GameIntegration.Call(__instance,"CreatePickWith",ExperimentalBlueprints.Roll(),true);return false;
        }
    }
    [HarmonyPatch(typeof(ReputationRewardsService),"SetRewardAsPicked")]
    internal static class ConsumeExperimentalPick
    {
        private static void Prefix(out bool __state){__state=GameIntegration.Active&&GameIntegration.G.StateService.ReputationRewards.currentPick?.isWild==true;}
        private static void Postfix(bool __state){if(__state&&GameIntegration.State.ExperimentalBlueprintQueue.Count>0)GameIntegration.State.ConsumeQueuedBlueprint();}
    }
    [HarmonyPatch(typeof(ReputationRewardsService),"CanAffordReroll")]
    internal static class ExperimentalNoReroll{private static void Postfix(ref bool __result){if(ExperimentalBlueprints.Current)__result=false;}}
    [HarmonyPatch(typeof(ReputationRewardsService),"Reroll")]
    internal static class ExperimentalRerollGuard{private static bool Prefix()=>!ExperimentalBlueprints.Current;}
    [HarmonyPatch(typeof(ReputationRewardsService),"CanExtend")]
    internal static class ExperimentalNoExtend{private static void Postfix(ref bool __result){if(ExperimentalBlueprints.Current)__result=false;}}
    [HarmonyPatch(typeof(ReputationRewardsService),"Extend")]
    internal static class ExperimentalExtendGuard{private static bool Prefix()=>!ExperimentalBlueprints.Current;}
    [HarmonyPatch(typeof(ReputationRewardsService),"ValidateCurrentOptions")]
    internal static class ValidateExperimentalOptions
    {
        private static bool Prefix()
        {
            if(!ExperimentalBlueprints.Current)return true;
            var pick=GameIntegration.G.StateService.ReputationRewards.currentPick;
            pick.options.RemoveAll(r=>r.set!="Experimental"||GameIntegration.G.GameContentService.IsUnlocked(GameIntegration.Models.GetBuilding(r.building)));
            foreach(var option in ExperimentalBlueprints.Roll())
                if(pick.options.Count<3&&!pick.options.Any(r=>r.building==option.building))pick.options.Add(option);
            return false;
        }
    }
}
