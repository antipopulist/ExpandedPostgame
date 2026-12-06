using System;
using System.Collections.Generic;
using System.Linq;
using ATS_API.Localization;
using Eremite.Buildings;
using Eremite.Characters;
using Eremite.Characters.Behaviours;
using Eremite.Model;
using Eremite.Services;
using HarmonyLib;
using UniRx;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal sealed class LumberjackHut : Serviceable
    {
        internal const string Name=GameIntegration.Id+"_LumberjackHutGrove";
        internal const string Original="Woodcutters Camp";
        internal static CampModel Model;
        internal static readonly Subject<Unit> TreeFelled=new Subject<Unit>();
        internal static bool IsName(string name)=>name==Name;
        internal static bool Is(Building b)=>b!=null&&IsName(b.ModelName);
        internal static bool Is(Actor a)=>a!=null&&a.HasWorkplace()&&Is(a.GetWorkplace());
        internal static void Register()
        {
            if(Model!=null)return;
            var source=(CampModel)Settings.GetBuilding(Original);
            Model=UnityEngine.Object.Instantiate(source);Model.name=Name;
            Model.initiallyEssential=false;Model.canBePicked=false;Model.maxAmount=0;Model.replaces=null;
            Model.dlc=DLCType.None;
            Model.displayName=LocalizationManager.ToLocaText(GameIntegration.Id,"LumberjackHut","displayName","Lumberjack Hut",SystemLanguage.English);
            AccessTools.Field(typeof(BuildingModel),"description").SetValue(Model,LocalizationManager.ToLocaText(GameIntegration.Id,"LumberjackHut","description","Cuts renewable trees inside the hut. Produces wood and the local trees' bonus resources. Benefits from Woodcutters' Camp bonuses.",SystemLanguage.English));
            var holder=new GameObject("Lumberjack Hut Prefab");holder.transform.SetParent(Plugin.Instance.transform,false);holder.SetActive(false);
            Model.prefab=UnityEngine.Object.Instantiate(source.prefab,holder.transform);Model.prefab.model=Model;
            try{LumberjackArt.Recolor(Model.prefab.gameObject);}
            catch(Exception ex){Plugin.Instance.Log("Lumberjack Hut recoloring failed: "+ex);}
            Model.icon=LumberjackArt.CyanIcon(source.icon);
            LumberjackGrove.Configure(Model,source);
            Settings.Buildings=Settings.Buildings.Concat(new BuildingModel[]{Model}).ToArray();
            var cache=AccessTools.Field(typeof(Settings),"buildingsCache").GetValue(Settings);AccessTools.Field(cache.GetType(),"cache").SetValue(cache,null);
            Plugin.Instance.Log("Registered Lumberjack Hut with native woodcutting recipes, profession, and upgrades.");
        }
        private static object cachedBiome;
        private static NaturalResourceModel[] cachedTrees;
        internal static NaturalResourceModel[] Trees()
        {
            if(!ReferenceEquals(cachedBiome,Biome))
            {
                cachedBiome=Biome;
                cachedTrees=Biome.mapResources.resourcesRules.Select(r=>r.resource)
                    .Where(r=>r!=null&&Model.recipes.Any(recipe=>recipe.RefGood==r.RefGoodName)).Distinct().ToArray();
            }
            return cachedTrees;
        }
        internal static NaturalResourceModel SelectedTree(Camp camp)
        {
            var trees=Trees();string name;
            if(GameIntegration.State!=null&&GameIntegration.State.LumberjackTreeChoices.TryGetValue(camp.Id,out name))
                return trees.FirstOrDefault(t=>t.Name==name)??trees.FirstOrDefault();
            return trees.FirstOrDefault();
        }
        internal static void NextTree(Camp camp)
        {
            var trees=Trees();if(trees.Length<2||GameIntegration.State==null)return;
            var next=trees[(Array.IndexOf(trees,SelectedTree(camp))+1)%trees.Length];
            GameIntegration.State.LumberjackTreeChoices[camp.Id]=next.Name;
            LumberjackArt.Decorate(camp);
            OutpostWindow.PlayUpgradeButtonSound();
        }
        internal static void Harvested(Camp camp,CampProductionState production)
        {
            var resource=Settings.GetNaturalResource(production.resourceModel);
            var saved=GameIntegration.State;
            if(saved==null)return;
            if(saved.RecordLumberjackHarvest(camp.Id,resource.Name,resource.charges))
            {
                StateService.Stats.resourcesRemoved++;
                TreeFelled.OnNext(Unit.Default);
            }
        }
    }
    // Preserve native task IDs so jobs restore through the game's normal save system.
    internal sealed class GoIntoLumberjackHut : GoToWorkplace
    {
        private Camp camp;
        public override ActorTaskType Type=>ActorTaskType.GoToTree;
        protected override void OnSetUp(){base.OnSetUp();camp=actor.HasWorkplace()?GetWorkplace() as Camp:null;}
        protected override void OnCancel()
        {
            base.OnCancel();if(camp==null)return;var p=camp.state.production.FirstOrDefault(job=>job!=null&&job.worker==Id);
            if(p!=null&&camp.HasProudction(p))camp.ProductionBreaked(p);
        }
    }
    internal sealed class CutTreeInsideHut : ActorTask
    {
        private Camp camp;private CampProductionState production;
        public override ActorTaskType Type=>ActorTaskType.HarvestTree;
        protected override void OnInitFields(){camp=(Camp)GetWorkplace();production=camp.GetProductionFor(Id);}
        protected override void OnStart(){camp.StartProduction(production,LumberjackHut.SelectedTree(camp));HideActor();}
        protected override void OnRestore(){HideActor();}
        protected override void OnUpdate(){if(production.IsFinished)SetAsCompleted();}
        protected override void OnComplete()
        {
            SetCarriedGood(production.mainProduct*production.multiplier);
            camp.GatheringCompleted(production);LumberjackHut.Harvested(camp,production);
        }
        protected override void OnCancel(){if(production!=null&&camp.HasProudction(production))camp.ProductionBreaked(production);}
        protected override void OnEnd(){ShowActor();}
        public override string GetDescription()=>"Cut Tree";
        public override Sprite GetIcon()=>Config.productionIcon;
        public override Good GetGoodToShow()=>production?.mainProduct??Good.None;
        public override float GetProgress()=>production?.progress??0;
    }
    [HarmonyPatch]
    internal static class LumberjackTasks
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<CutTrees,ActorTask[]> tasks=new System.Runtime.CompilerServices.ConditionalWeakTable<CutTrees,ActorTask[]>();
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(CutTrees),"GetTasks");yield return AccessTools.Method(typeof(CutTreesInBatches),"GetTasks");}
        private static void Postfix(CutTrees __instance,Actor ___actor,ref ActorTask[] __result)
        {
            if(!LumberjackHut.Is(___actor))return;
            __result=tasks.GetValue(__instance,t=>t is CutTreesInBatches?new ActorTask[]{new GoIntoLumberjackHut(),new CutTreeInsideHut()}:new ActorTask[]{new GoIntoLumberjackHut(),new CutTreeInsideHut(),new ReturnToStore()});
        }
    }
    [HarmonyPatch(typeof(CutTrees),"CreateProduction")]
    internal static class LumberjackCreateProduction
    {
        private static bool Prefix(Camp ___camp,Actor ___actor,ref CampProductionState ___production)
        {
            if(!LumberjackHut.Is(___camp))return true;
            ___production=___camp.CreateNewProduction(___actor);___production.resource=___camp.Field;return false;
        }
    }
    [HarmonyPatch(typeof(CampResourceFinder),"AnyResourceAvailable")]
    internal static class LumberjackResources
    {
        private static bool Prefix(Camp ___camp,ref bool __result)
        {
            if(!LumberjackHut.Is(___camp))return true;
            __result=LumberjackHut.Trees().Length>0;return false;
        }
    }
    [HarmonyPatch(typeof(CampResourceFinder),"GetRandomPossibleRecipe")]
    internal static class LumberjackRecipe
    {
        private static bool Prefix(Camp ___camp,ref CampRecipeModel __result)
        {
            if(!LumberjackHut.Is(___camp))return true;
            __result=___camp.GetRecipeModel(___camp.state.recipes.First());return false;
        }
    }
    [HarmonyPatch(typeof(Camp),"OnFinished")]
    internal static class LumberjackFinishedDecorations{private static void Postfix(Camp __instance){if(LumberjackHut.Is(__instance))LumberjackArt.Decorate(__instance);}}
    [HarmonyPatch(typeof(Camp),"SetUp")]
    internal static class LumberjackDecorations{private static void Postfix(Camp __instance){if(LumberjackHut.Is(__instance)){foreach(var recipe in __instance.state.recipes)recipe.active=true;if(__instance.GetComponent<LumberjackDecorationSync>()==null)__instance.gameObject.AddComponent<LumberjackDecorationSync>();LumberjackArt.Decorate(__instance);}}}
    [HarmonyPatch(typeof(CampView),"ShowArea")]
    internal static class LumberjackNoWorldRange{private static bool Prefix(Camp camp)=>!LumberjackHut.Is(camp);}
    [HarmonyPatch(typeof(Camp),"SwitchProductionOf")]
    internal static class LumberjackAlwaysCuts
    {
        private static bool Prefix(Camp __instance,RecipeState recipe)
        {
            if(!LumberjackHut.Is(__instance))return true;
            recipe.active=true;return false;
        }
    }

}
