using System;
using System.Collections.Generic;
using System.Linq;
using ATS_API.Localization;
using Eremite.Buildings;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Services;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal sealed class GeyserBlueprints : Serviceable
    {
        internal static readonly List<string> Names=new List<string>();
        private static void SetUpPreview(SpawnerModel model,SpringModel spring)
        {
            var content=model.prefab.transform.Find("ToRotate/Content");
            if(content==null)throw new InvalidOperationException("Geyser construction prefab has no visual content root.");
            // Retain the native construction animation target, replacing only its grass visuals.
            foreach(Transform child in content)child.gameObject.SetActive(false);
            var native=spring.prefabs[0];
            var container=native.transform.Find("Container");
            if(container==null)throw new InvalidOperationException("Geyser prefab has no visual container: "+spring.Name);
            // Container includes the native 2x2 offsets, rocks, water, and seasonal particles.
            // Do not clone the Spring component: the preview must never register a real geyser.
            var visual=UnityEngine.Object.Instantiate(container,content,false);
            visual.name="Geyser Preview";visual.gameObject.SetActive(true);
            var rotating=visual.Find("ToRotate");if(rotating!=null)rotating.gameObject.SetActive(true);
            foreach(var behaviour in visual.GetComponentsInChildren<MonoBehaviour>(true))UnityEngine.Object.DestroyImmediate(behaviour);
            var ui=model.prefab.view.UIParent;
            ui.localPosition=new Vector3(spring.size.x*.5f,ui.localPosition.y,spring.size.y*.5f);
            // The borrowed grass construction scaffolding is one tile; resize its private clone.
            var animator=model.prefab.GetComponent<SimpleConstructionAnimator>();
            var field=AccessTools.Field(typeof(SimpleConstructionAnimator),"scaffoldingPrefab");
            var scaffold=(GameObject)field.GetValue(animator);
            if(scaffold!=null)
            {
                var copy=UnityEngine.Object.Instantiate(scaffold,model.prefab.transform.parent,false);
                copy.name=spring.Name+" Construction Scaffolding";
                copy.transform.localScale=Vector3.Scale(scaffold.transform.localScale,new Vector3(spring.size.x,1,spring.size.y));
                field.SetValue(animator,copy);
            }
        }
        internal static void Register()
        {
            var source=(SpawnerModel)Settings.GetBuilding("Biome Grass Spawner");
            int menuOrder=Settings.Buildings.Where(b=>b.category==source.category).Max(b=>b.Order)+1;
            foreach(var season in new[]{"Drizzle","Clearance","Storm"})
            {
                string name=GameIntegration.Id+"_"+season+"Geyser";
                if(Settings.Buildings.Any(b=>b.Name==name)){if(!Names.Contains(name))Names.Add(name);continue;}
                var spring=Settings.Springs.Single(s=>s.isActive && s.water.good.Name.IndexOf(season,StringComparison.OrdinalIgnoreCase)>=0);
                var model=UnityEngine.Object.Instantiate(source);model.name=name;
                AccessTools.Field(typeof(BuildingModel),"order").SetValue(model,menuOrder++);
                model.initiallyEssential=false;model.canBePicked=false;model.dlc=DLCType.None;model.maxAmount=0;
                model.requiredGoods=new[]{new GoodRef{good=GameIntegration.Good("Simple Tools"),amount=15}};
                model.blockRequiredGoodsScaling=true;model.constructionPerSec=1f/30f;model.maxBuilders=1;
                model.allowedTerrains=new[]{FieldType.Sand,FieldType.Grass};model.size=spring.size;
                model.footprintMap=new FootprintMap{width=spring.size.x,height=spring.size.y,
                    fields=Enumerable.Repeat(FieldType.Sand,spring.size.x*spring.size.y).ToArray()};
                model.canRotate=false;model.canBeMirrored=false;model.traversable=false;model.repeatable=true;
                model.highlightFarms=false;model.icon=spring.Icon;
                model.displayName=LocalizationManager.ToLocaText(GameIntegration.Id,season+"Geyser","displayName",season+" Geyser",SystemLanguage.English);
                AccessTools.Field(typeof(BuildingModel),"description").SetValue(model,
                    LocalizationManager.ToLocaText(GameIntegration.Id,season+"Geyser","description","Create a permanent "+season.ToLowerInvariant()+" geyser. Build a Geyser Pump on it to collect rainwater.",SystemLanguage.English));
                var effect=ScriptableObject.CreateInstance<CreateGeyserEffect>();effect.name=name+"_Create";effect.Spring=spring;
                model.effects=new EffectModel[]{effect};
                var holder=new GameObject(season+" Geyser Construction Prefab");holder.transform.SetParent(Plugin.Instance.transform,false);holder.SetActive(false);
                model.prefab=UnityEngine.Object.Instantiate(source.prefab,holder.transform);model.prefab.model=model;
                SetUpPreview(model,spring);
                Settings.Buildings=Settings.Buildings.Concat(new BuildingModel[]{model}).ToArray();
                Names.Add(name);
                var buildingCache=AccessTools.Field(typeof(Settings),"buildingsCache").GetValue(Settings);
                AccessTools.Field(buildingCache.GetType(),"cache").SetValue(buildingCache,null);
                Plugin.Instance.Log("Registered experimental "+season+" geyser: "+spring.Name+", footprint "+spring.size);
            }
            var cache=AccessTools.Field(typeof(Settings),"buildingsCache").GetValue(Settings);
            AccessTools.Field(cache.GetType(),"cache").SetValue(cache,null);
        }
    }
    // Spawner removes its construction site before applying this field-context effect.
    // Native creation registers both the map object and persistent world spring state.
    public sealed class CreateGeyserEffect : BaseSpawnOnEffectModel
    {
        public SpringModel Spring;
        protected override bool CanSpawnOn(Vector2Int field)=>GameIntegration.G.SpringsService.CanCreateNewSpring(Spring,field);
        protected override void SpawnOn(Vector2Int field)=>GameIntegration.G.SpringsService.CreateNewSpring(Spring,field);
    }
}
