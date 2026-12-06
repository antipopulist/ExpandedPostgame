using System;
using System.Collections.Generic;
using System.Linq;
using ATS_API.Localization;
using Eremite.Buildings;
using Eremite.Characters;
using Eremite.Characters.Behaviours;
using Eremite.Model;
using Eremite.Services;
using Eremite.WorldMap;
using HarmonyLib;
using UnityEngine;
using UniRx;
namespace Reman.ExpandedPostgame
{
    internal sealed class SustainableCamps : Serviceable
    {
        internal sealed class Kind
        {
            internal string Name,Title;internal string[] Sources;internal GathererHutModel Model;
            internal Kind(string id,string title,params string[] sources){Name=GameIntegration.Id+"_"+id;Title=title;Sources=sources;}
        }
        internal static readonly Kind[] Kinds={
            new Kind("WildlifeLodge","Wildlife Lodge","Trapper's Camp","Fishing Hut"),
            new Kind("ForagersGarden","Forager's Garden","Forager's Camp","Herbalist's Camp"),
            new Kind("MaterialsYard","Materials Yard","Stonecutter's Camp","Harvester Camp")};
        private static readonly Dictionary<string,ResourceDepositModel> adapters=new Dictionary<string,ResourceDepositModel>();
        private static readonly Dictionary<string,ResourceModel[]> pools=new Dictionary<string,ResourceModel[]>();
        private static BiomeModel cachedBiome;
        internal static readonly Subject<Unit> NodeDepleted=new Subject<Unit>();
        internal static Kind For(Building b)=>b==null?null:Kinds.FirstOrDefault(k=>k.Name==b.ModelName);
        internal static bool Is(Building b)=>For(b)!=null;
        internal static bool Is(Actor a)=>a!=null&&a.HasWorkplace()&&Is(a.GetWorkplace());
        internal static IEnumerable<string> Sources(string name)=>Kinds.FirstOrDefault(k=>k.Name==name)?.Sources??Array.Empty<string>();
        internal static void Register()
        {
            foreach(var kind in Kinds)
            {
                if(Settings.Buildings.Any(b=>b.Name==kind.Name))continue;
                var source=(GathererHutModel)Settings.GetBuilding(kind.Sources[0]);
                var model=UnityEngine.Object.Instantiate(source);model.name=kind.Name;
                model.initiallyEssential=false;model.canBePicked=false;model.replaces=null;model.maxAmount=0;model.dlc=DLCType.None;
                model.displayName=LocalizationManager.ToLocaText(GameIntegration.Id,kind.Name,"name",kind.Title,SystemLanguage.English);
                AccessTools.Field(typeof(BuildingModel),"description").SetValue(model,LocalizationManager.ToLocaText(GameIntegration.Id,kind.Name,"description","Sustainably gathers the local biome's large resource nodes. Choose which resource to gather.",SystemLanguage.English));
                var recipes=new List<GathererHutRecipeModel>();
                foreach(var original in kind.Sources.Select(Settings.GetBuilding))
                {
                    if(original is GathererHutModel gatherer)recipes.AddRange(gatherer.recipes);
                    if(original is FishingHutModel fishing)
                        foreach(var fish in fishing.recipes)
                        {
                            var recipe=UnityEngine.Object.Instantiate(source.recipes[0]);recipe.name=kind.Name+"_"+fish.Name;
                            recipe.refGood=fish.refGood;recipe.productionTime=fish.productionTime;recipe.grade=fish.grade;recipe.gradeDesc=fish.gradeDesc;recipe.tags=fish.tags.Concat(source.recipes[0].tags).Distinct().ToArray();
                            recipes.Add(recipe);Settings.gatherersHutsRecipes=Settings.gatherersHutsRecipes.Concat(new[]{recipe}).ToArray();Settings.recipes=Settings.recipes.Concat(new RecipeModel[]{recipe}).ToArray();
                        }
                }
                model.tags=kind.Sources.Select(Settings.GetBuilding).SelectMany(b=>b.tags).Distinct().ToArray();
                model.recipes=recipes.GroupBy(x=>x.GetProducedGood()).Select(g=>g.OrderByDescending(x=>x.grade.level).First()).ToArray();
                var holder=new GameObject(kind.Title+" Prefab");holder.transform.SetParent(Plugin.Instance.transform,false);holder.SetActive(false);
                model.prefab=UnityEngine.Object.Instantiate(source.prefab,holder.transform);model.prefab.model=model;
                SustainableCampArt.Configure(model,source);
                LumberjackArt.Recolor(model.prefab.gameObject);model.icon=LumberjackArt.CyanIcon(source.icon);
                kind.Model=model;Settings.Buildings=Settings.Buildings.Concat(new BuildingModel[]{model}).ToArray();ResetCache("buildingsCache");
            }
            ResetCache("gatherersHutsRecipesCache");ResetCache("recipesCache");
            foreach(var biome in Settings.biomes.Where(b=>!b.isTutorialBiome&&b.gladesDeposits!=null))
                Plugin.Instance.Log("Sustainable camp options in "+biome.Name+": "+string.Join(", ",Kinds.Select(k=>k.Title+"="+Pool(biome,k).Length)));
        }
        private static void ResetCache(string name){var c=AccessTools.Field(typeof(Settings),name).GetValue(Settings);AccessTools.Field(c.GetType(),"cache").SetValue(c,null);}
        private static ResourceModel[] Pool(BiomeModel biome,Kind kind)
        {
            if(kind.Model==null||biome.gladesDeposits==null)return Array.Empty<ResourceModel>();
            return biome.gladesDeposits.levels.SelectMany(l=>l.chances).Where(c=>c.amount>0&&c.deposit!=null).Select(c=>c.deposit)
                .Where(n=>n.isActive&&(n.type==ResourceSize.Large||(n.type==ResourceSize.Gigantic&&biome.Name=="The Marshlands"))
                    &&kind.Model.recipes.Any(r=>r.GetProducedGood()==n.GoodName&&r.grade.level>=n.minGradeToCollect.level))
                .Distinct().OrderBy(n=>n.Name,StringComparer.Ordinal).ToArray();
        }
        internal static ResourceModel[] Nodes(Kind kind)
        {
            if(!ReferenceEquals(cachedBiome,Biome)){cachedBiome=Biome;pools.Clear();}
            if(!pools.TryGetValue(kind.Name,out var result)){result=Pool(Biome,kind);pools[kind.Name]=result;}return result;
        }
        internal static ResourceModel[] Nodes(GathererHut hut)=>Nodes(For(hut));
        internal static ResourceModel Selected(GathererHut hut)
        {
            var nodes=Nodes(hut);string selected;
            if(GameIntegration.State!=null&&GameIntegration.State.SustainableNodeChoices.TryGetValue(hut.Id,out selected))return nodes.FirstOrDefault(n=>n.Name==selected)??nodes.FirstOrDefault();
            return nodes.FirstOrDefault();
        }
        internal static void Next(GathererHut hut)
        {
            var nodes=Nodes(hut);if(nodes.Length<2||GameIntegration.State==null)return;
            GameIntegration.State.SustainableNodeChoices[hut.Id]=nodes[(Array.IndexOf(nodes,Selected(hut))+1)%nodes.Length].Name;
            SustainableCampArt.Decorate(hut);
            OutpostWindow.PlayUpgradeButtonSound();
        }
        internal static GathererHutRecipeModel Recipe(GathererHut hut,ResourceModel node)=>hut.model.recipes.First(r=>r.GetProducedGood()==node.GoodName);
        internal static ResourceModel Resource(string name)=>Settings.ResourcesDeposits.Cast<ResourceModel>().Concat(Settings.Lakes).First(n=>n.Name==name);
        internal static void Harvested(GathererHut hut,CampProductionState production)
        {
            var saved=GameIntegration.State;if(saved==null)return;
            var node=Resource(production.resourceModel);int charges=node.charges;
            if(node is ResourceDepositModel)charges+=EffectsService.GetRawDepositsChargesBonus(node.type);
            if(node is ResourceDepositModel)StateService.Stats.depositsChargesUsed++;
            if(!saved.RecordSustainableHarvest(hut.Id,node.Name,charges))return;
            if(node is LakeModel){StateService.Stats.lakesRemoved++;return;}
            StateService.Stats.depositsRemoved++;int count;StateService.Stats.depositsDepleted.TryGetValue(node.Name,out count);StateService.Stats.depositsDepleted[node.Name]=count+1;
            NodeDepleted.OnNext(Unit.Default);
        }
        internal static ResourceDepositModel Deposit(ResourceModel node)
        {
            if(node is ResourceDepositModel deposit)return deposit;
            if(!adapters.TryGetValue(node.Name,out var result))
            {
                result=ScriptableObject.CreateInstance<ResourceDepositModel>();result.name=node.Name;result.production=node.production;result.extraProduction=node.extraProduction;
                result.charges=node.charges;result.type=node.type;result.displayName=node.displayName;result.size=node.size;result.minGradeToCollect=node.minGradeToCollect;
                adapters.Add(node.Name,result);
            }
            return result;
        }
    }
    internal sealed class EnterSustainableCamp : GoToWorkplace
    {
        private GathererHut hut;
        public override ActorTaskType Type=>ActorTaskType.GoToDeposit;
        protected override void OnSetUp(){base.OnSetUp();hut=actor.HasWorkplace()?GetWorkplace() as GathererHut:null;}
        protected override void OnCancel()
        {
            // Unassignment clears ActorState.workId before cancelling tasks. Retain the original owner.
            base.OnCancel();if(hut==null)return;
            var p=hut.state.production.FirstOrDefault(job=>job!=null&&job.worker==Id);if(p!=null&&hut.HasProduction(p))hut.ProductionBreaked(p);
        }
    }
    internal sealed class GatherInsideCamp : ActorTask
    {
        private GathererHut hut;private CampProductionState production;
        public override ActorTaskType Type=>ActorTaskType.HarvestDeposit;
        protected override void OnInitFields(){hut=(GathererHut)GetWorkplace();production=hut.GetProductionFor(Id);}
        protected override void OnStart(){hut.StartProduction(production,SustainableCamps.Deposit(SustainableCamps.Resource(production.resourceModel)));HideActor();}
        protected override void OnRestore(){HideActor();}
        protected override void OnUpdate(){if(production.IsFinished)SetAsCompleted();}
        protected override void OnComplete(){SetCarriedGood(production.mainProduct*production.multiplier);hut.GatheringCompleted(production);SustainableCamps.Harvested(hut,production);}
        protected override void OnCancel(){if(production!=null&&hut.HasProduction(production))hut.ProductionBreaked(production);}
        protected override void OnEnd(){ShowActor();}
        public override string GetDescription()=>"Gather resources";
        public override Sprite GetIcon()=>Config.productionIcon;
        public override Good GetGoodToShow()=>production?.mainProduct??Good.None;
        public override float GetProgress()=>production?.progress??0;
    }
    [HarmonyPatch(typeof(GatherDeposits),"GetTasks")]
    internal static class SustainableTasks
    {
        private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GatherDeposits,ActorTask[]> tasks=new System.Runtime.CompilerServices.ConditionalWeakTable<GatherDeposits,ActorTask[]>();
        private static void Postfix(GatherDeposits __instance,Actor ___actor,ref ActorTask[] __result){if(SustainableCamps.Is(___actor))__result=tasks.GetValue(__instance,_=>new ActorTask[]{new EnterSustainableCamp(),new GatherInsideCamp(),new ReturnToStore()});}
    }
    [HarmonyPatch(typeof(GatherDeposits),"CreateProduction")]
    internal static class SustainableCreateProduction
    {
        private static bool Prefix(GathererHut ___hut,Actor ___actor,ref CampProductionState ___production)
        {
            if(!SustainableCamps.Is(___hut))return true;
            ___production=___hut.CreateNewProduction(___actor);___production.resource=___hut.Field;return false;
        }
    }
    [HarmonyPatch(typeof(GathererHut),"CreateProduction",new[]{typeof(Actor)})]
    internal static class SustainableProductionRecipe
    {
        private static bool Prefix(GathererHut __instance,Actor actor,ref CampProductionState __result)
        {
            if(!SustainableCamps.Is(__instance))return true;
            var node=SustainableCamps.Selected(__instance);var recipe=SustainableCamps.Recipe(__instance,node);
            __result=new CampProductionState{index=__instance.GetIndexOf(actor),worker=actor.Id,recipe=recipe.Name,refGood=recipe.refGood.ToGood(),resourceModel=node.Name};return false;
        }
    }
    [HarmonyPatch(typeof(GathererHut),"CanStartProduction")]
    internal static class SustainableResourcesAvailable{private static bool Prefix(GathererHut __instance,ref bool __result){if(!SustainableCamps.Is(__instance))return true;__result=SustainableCamps.Nodes(__instance).Length>0;return false;}}
    [HarmonyPatch(typeof(GathererHut),"GetDepositModel")]
    internal static class SustainableLakeOutput{private static bool Prefix(GathererHut __instance,CampProductionState production,ref ResourceDepositModel __result){if(!SustainableCamps.Is(__instance))return true;__result=SustainableCamps.Deposit(SustainableCamps.Resource(production.resourceModel));return false;}}
    [HarmonyPatch(typeof(GathererHut),"GetPossibleProducts")]
    internal static class SustainableStorage
    {
        private static bool Prefix(GathererHut __instance,ref IEnumerable<string> __result){if(!SustainableCamps.Is(__instance))return true;__result=SustainableCamps.Nodes(__instance).SelectMany(n=>n.extraProduction.Select(g=>g.Name).Prepend(n.GoodName)).Distinct();return false;}
    }
    [HarmonyPatch(typeof(GathererHut),"SetUp")]
    internal static class SustainableDecorations
    {
        private static void Postfix(GathererHut __instance)
        {
            if(!SustainableCamps.Is(__instance))return;
            if(__instance.GetComponent<SustainableCampDecorationSync>()==null)__instance.gameObject.AddComponent<SustainableCampDecorationSync>();
            SustainableCampArt.Decorate(__instance);
        }
    }
    [HarmonyPatch(typeof(GathererHut),"OnFinished")]
    internal static class SustainableFinishedDecorations
    {
        private static void Postfix(GathererHut __instance){if(SustainableCamps.Is(__instance))SustainableCampArt.Decorate(__instance);}
    }
    [HarmonyPatch(typeof(Eremite.Services.Monitors.GathererHutsMonitor),"HasNoDeposits")]
    internal static class SustainableNoDepositAlert{private static bool Prefix(GathererHut hut,ref bool __result){if(!SustainableCamps.Is(hut))return true;__result=SustainableCamps.Nodes(hut).Length==0;return false;}}
    [HarmonyPatch]
    internal static class SustainableNoWorldRange
    {
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods(){yield return AccessTools.Method(typeof(GathererHutView),"RequestArea");yield return AccessTools.Method(typeof(GathererHutView),"RequestHighlight");}
        private static bool Prefix(GathererHut hut)=>!SustainableCamps.Is(hut);
    }
    [HarmonyPatch(typeof(GathererHutPlanOverlay),"Highlight")]
    internal static class SustainableNoWorldHighlight{private static bool Prefix(GathererHut ___hut)=>!SustainableCamps.Is(___hut);}
}
