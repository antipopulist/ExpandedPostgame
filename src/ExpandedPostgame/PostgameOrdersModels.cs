using System;
using System.Collections.Generic;
using System.Linq;
using ATS_API.Orders;
using ATS_API.Effects;
using ATS_API.Localization;
using Eremite.Buildings;
using Eremite.WorldMap;
using Eremite.Services;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Model.Orders;
using HarmonyLib;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal static class PostgameOrdersModels
    {
        internal static readonly Dictionary<CityOrder,OrderModel> Models=new Dictionary<CityOrder,OrderModel>();
        internal static readonly Dictionary<int,List<string>> Rewards=new Dictionary<int,List<string>>();
        internal static LocaText Text(string key,string value)=>LocalizationManager.ToLocaText(GameIntegration.Id,"Orders",key,value,SystemLanguage.English);
        internal static bool Owns(string model)=>model!=null&&model.StartsWith(GameIntegration.Id+"_CityOrder_");
        internal static void Register()
        {
            if(Models.Count>0)return;
            foreach(CityOrder kind in Enum.GetValues(typeof(CityOrder)))
            {
                var rewards=new List<string>();
                for(int part=0;part<3;part++)
                {
                    var effect=(CityOrderReward)EffectManager.CreateEffect<CityOrderReward>(GameIntegration.Id,"CityOrderRewardV2_"+kind+"_"+part).EffectModel;
                    effect.Kind=kind;effect.Part=part;
                    effect.label=GameIntegration.Models.effects.OfType<GoodsEffectModel>().First(e=>e.label!=null).label;
                    AccessTools.Field(typeof(EffectModel),"displayName").SetValue(effect,effect.RewardName);
                    AccessTools.Field(typeof(EffectModel),"description").SetValue(effect,Text("RewardDescV2"+kind+"_"+part,effect.RewardDescription));
                    effect.formatDescription=false;rewards.Add(effect.Name);
                }
                Rewards[(int)kind]=rewards;
                var model=OrdersManager.New(GameIntegration.Id,"CityOrder_"+kind).Model;
                model.displayName=Text(kind.ToString(),CityOrdersData.Name(kind));
                model.hasCustomDeliverText=true;
                model.customDeliverText=Text("Complete"+kind,kind==CityOrder.Packs?"Deliver":"Complete");
                model.isActive=false;model.tiers=Array.Empty<OrderTierModel>();model.excludeOnBiomes=Array.Empty<BiomeModel>();
                model.logicsSets=new[]{new OrderLogicsSet{difficulty=OrderDifficulty.Medium,logics=kind==CityOrder.Packs?new OrderLogic[]{new CityOrderLogic{Kind=kind},new CityOrderLogic{Kind=kind,Component=1}}:new OrderLogic[]{new CityOrderLogic{Kind=kind}}}};
                model.reputationReward=GameIntegration.Models.effects.OfType<ReputationEffectModel>().First(e=>e.amount==CityOrderRewards.Reputation&&e.source==ReputationChangeSource.Order);
                Models[kind]=model;
            }
            OrdersManager.Tick();EffectManager.Tick();
        }
    }
    [Serializable]
    public sealed class CityOrderLogic : OrderLogic
    {
        public CityOrder Kind;
        public int Component;
        private double Target=>Kind==CityOrder.Packs?(Component==0?50:100):CityOrdersData.Target(Kind);
        public override OrderLogicType Type=>OrderLogicType.None;
        public override bool Timed=>CityOrdersData.Duration(Kind)>0;
        public override Sprite Icon=>CityOrderIcons.For(Kind,Component);
        public override Sprite TypeIcon=>null;
        public override string DisplayName=>CityOrdersData.Name(Kind);
        public override string Description=>Kind==CityOrder.Packs?(Component==0?"Deliver 50 packs of luxury goods.":"Deliver 100 packs of trade goods."):CityOrdersData.Description(Kind);
        private string Unit=>Kind==CityOrder.Calm||Kind==CityOrder.Housing?"%":Kind==CityOrder.Rites?" rites":"";
        public override string GetAmountText()=>Timed?CityOrdersData.Duration(Kind)+"s":
            Kind==CityOrder.Standing4||Kind==CityOrder.Standing6?"Level "+Target:Target+Unit;
        public override string GetAmountText(ObjectiveState state)=>state.completed?"Done":Timed?$"{state.complyTime:0}/{CityOrdersData.Duration(Kind):0}s":
            Kind==CityOrder.Hostility?$"{state.floatAmount:0}/<100":Kind==CityOrder.Mysteries?$"{state.floatAmount:0} left":$"{state.floatAmount:0}/{Target:0}{Unit}";
        public override void InitState(ObjectiveState state){}
        public override bool IsCompleted(ObjectiveState state)=>state.completed;
        public override bool CanBePicked()=>false;
        public override string GetObjectiveText(ObjectiveState state)=>Description+"\nProgress: "+GetAmountText(state);
    }
    public sealed class CityOrderReward : EffectModel
    {
        public CityOrder Kind;
        public int Part;
        private CityOrderRewardSpec Spec=>CityOrderRewards.For(Kind)[Part];
        public override bool IsPerk=>false;
        public override bool IsPositive=>true;
        private int Fallback=>Kind==CityOrder.Outpost?75:CityOrdersData.Tier(Kind)==1?150:300;
        // Registration runs before TextsService: keep the native localization reference unresolved.
        internal LocaText RewardName=>!Spec.Choice.HasValue?GameIntegration.Good(Spec.Good).displayName:
            PostgameOrdersModels.Text("RewardNameV2"+Kind+"_"+Part,Title);
        internal string Title=>!Spec.Choice.HasValue?Spec.Good:
            Spec.Choice==RewardKind.BlueprintChoice?"Normal blueprint choice":Spec.Choice==RewardKind.EpicCornerstoneChoice?"Epic relic choice":"Legendary relic choice";
        internal string RewardDescription=>!Spec.Choice.HasValue?$"Receive {Spec.Amount} {Title.ToLowerInvariant()}.":
            "Choose one from a random selection. If none remain, receive "+Fallback+" amber instead.";
        public override string GetAmountText()=>Spec.Amount.ToString();
        protected override Sprite GetDefaultIcon()=>!Spec.Choice.HasValue?GameIntegration.Good(Spec.Good).icon:
            CityOrderIcons.Sprite(Spec.Choice==RewardKind.BlueprintChoice?"Monitor_Icon_Blueprint":"Icon_MetaReward_CornerstoneReroll");
        protected override Color GetTypeColor()=>Spec.Choice==RewardKind.EpicCornerstoneChoice?new Color(.75f,.4f,1):
            Spec.Choice==RewardKind.LegendaryCornerstoneChoice?Color.yellow:Spec.Choice==RewardKind.BlueprintChoice?new Color(.35f,.7f,1):Settings.RewardColorRawGood;
        public override bool HasImpactOn(BuildingModel building)=>false;
        protected override void OnApply(EffectContextType contextType,string contextModel,int contextId)
        {
            if(!Spec.Choice.HasValue)GameIntegration.G.StorageService.Store(new Good(GameIntegration.Good(Spec.Good).Name,Spec.Amount),StorageOperationType.Other);
            else
            {
                bool available=Spec.Choice!=RewardKind.BlueprintChoice||GameIntegration.G.BiomeService.Blueprints.wildcards.Any(b=>new BuildingConditionChecker().CanBePicked(b.building));
                if(!(available&&OutpostActions.Grant(Spec.Choice.Value)))GameIntegration.G.StorageService.Store(new Good(GameIntegration.Good("Amber").Name,Fallback),StorageOperationType.Other);
            }
        }
    }
    internal static class CityOrderIcons
    {
        private static readonly Dictionary<string,Sprite> icons=new Dictionary<string,Sprite>();
        internal static Sprite Sprite(string name)
        {
            if(!icons.TryGetValue(name,out var value)||value==null)
                icons[name]=value=Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s=>s.name==name)??GameIntegration.Outpost.icon;
            return value;
        }
        internal static Sprite For(CityOrder kind,int component)
        {
            if(kind==CityOrder.Outpost)return GameIntegration.Outpost.icon;
            if(kind==CityOrder.Packs)return GameIntegration.Good(component==0?"Pack of Luxury Goods":"Pack of Trade Goods").icon;
            string icon;
            switch(kind)
            {
                case CityOrder.Calm:case CityOrder.Hostility:icon="HUD_HostilityIcon";break;
                case CityOrder.Rites:icon="Icon_UI_OrderUpgradeBuilding";break;
                case CityOrder.Housing:icon="Housing";break;
                case CityOrder.Population:icon="Icon_UI_OrderWelcomePeople";break;
                case CityOrder.FoodNeeds:icon="Icon_UI_CategoryFood";break;
                case CityOrder.Standing4:case CityOrder.Standing6:icon="Icon_UI_OrderStanding";break;
                case CityOrder.Sales:icon="Icon_UI_OrderTrade";break;
                case CityOrder.Shopping:icon="Monitor_Icon_Blueprint";break;
                case CityOrder.FoodStock:icon="Icon_UI_OrderKeepGoods";break;
                case CityOrder.Services:icon="Icon_UI_Services";break;
                case CityOrder.Clothing:icon="Icon_UI_OrderClothing";break;
                case CityOrder.Resolve:icon="Icon_UI_OrderResolve";break;
                default:icon="Icon_UI_OrderConvertEvent";break;
            }
            return Sprite(icon);
        }
    }
}
