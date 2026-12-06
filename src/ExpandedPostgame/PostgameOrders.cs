using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Model.Orders;
using Eremite.Services;
using HarmonyLib;
using UniRx;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    internal sealed class PostgameOrders : Serviceable
    {
        internal static CityOrdersState State=>GameIntegration.State.CityOrders;
        internal static readonly List<OrderState> Views=new List<OrderState>();
        private static CityOrdersState bound;
        private static IDisposable salesSubscription;
        private static double updateDelta;
        internal static int Revision;
        internal static double YearLength=>GameIntegration.G.CalendarService.GetDuration(Season.Drizzle)+GameIntegration.G.CalendarService.GetDuration(Season.Clearance)+GameIntegration.G.CalendarService.GetDuration(Season.Storm);
        internal static void Bind()
        {
            salesSubscription?.Dispose();salesSubscription=null;bound=null;Views.Clear();updateDelta=0;Revision++;
            salesSubscription=GameIntegration.G.TradeService.OnWaresSold.Subscribe(value=>{
                if(GameIntegration.Active&&value>0)State.Sales+=value;
            });
        }
        internal static void Spend(int amount){if(GameIntegration.Active&&amount>0)State.Shopping+=amount;}
        internal static void Tick(float delta)
        {
            if(bound!=State)
            {
                bound=State;
                if(State.Orders.Count==0&&State.Seconds==0&&GameIntegration.State.ElapsedYears>0)
                {State.Years=GameIntegration.State.ElapsedYears;State.Seconds=State.Years*YearLength;}
                State.Initialize(GameIntegration.G.StateService.Conditions.seed);
                Views.Clear();
                for(int i=0;i<State.Orders.Count;i++)Views.Add(new OrderState{id=-210000-i,tierModel=Settings.ordersTiers.First().Name,objectives=new[]{new ObjectiveState()},picks=new List<OrderPickState>()});
                Sync();Revision++;
            }
            int unlocked=State.Orders.Count(o=>o.Unlocked);
            State.Advance(Math.Max(0,delta),YearLength);
            if(State.Orders.Count(o=>o.Unlocked)!=unlocked){Sync();Revision++;Notify();SoundsManager.PlaySoundEffect(Sounds.OrderStarted);}
            updateDelta+=Math.Max(0,delta);
            if(updateDelta<.25)return;
            Observe(updateDelta);updateDelta=0;Sync();
        }
        internal static bool HasNewOrders=>GameIntegration.Active&&State.Orders.Any(o=>o.Unlocked&&!o.Seen);
        internal static void Notify()
        {
            foreach(var button in UnityEngine.Object.FindObjectsOfType<Eremite.View.HUD.OrdersPopupButton>())GameIntegration.Call(button,"UpdateView");
        }
        internal static void RefreshHud()
        {
            foreach(var hud in UnityEngine.Object.FindObjectsOfType<Eremite.View.HUD.Orders.OrdersHUD>())GameIntegration.Call(hud,"UpdateSlots");
        }
        internal static bool Owns(OrderState order)=>order!=null&&Views.Contains(order);
        internal static void Pick(OrderState order,OrderPickState pick)
        {
            if(!GameIntegration.Active)return;
            int slot=Views.IndexOf(order);if(slot<0)return;
            var record=State.Orders[slot];
            int index=record.Choices.FindIndex(kind=>PostgameOrdersModels.Models[kind].Name==pick.model);
            if(!State.Pick(slot,index))return;
            updateDelta=0;Observe(0);Sync();Revision++;RefreshHud();
        }
        internal static void Sync()
        {
            for(int i=0;i<Views.Count;i++)
            {
                var record=State.Orders[i];var view=Views[i];
                view.startTime=GameTime+(float)State.Until(i,YearLength);view.started=record.Unlocked;
                record.Seen|=view.seen;view.seen=record.Seen;
                view.tracked=record.Tracked;view.picked=record.Selection>=0;view.completed=record.Completed;
                var kind=view.picked?record.Selected:record.Choices[0];var model=PostgameOrdersModels.Models[kind];
                view.model=model.Name;view.setIndex=0;view.rewards=PostgameOrdersModels.Rewards[(int)kind];
                view.picks=record.Choices.Select(k=>new OrderPickState{model=PostgameOrdersModels.Models[k].Name,setIndex=0,rewards=PostgameOrdersModels.Rewards[(int)k]}).ToList();
                if(view.objectives.Length!=model.GetLogics(0).Length)view.objectives=model.GetLogics(0).Select(_=>new ObjectiveState()).ToArray();
                if(view.objectives.Length>1){view.objectives[1].floatAmount=(float)record.SecondaryAmount;view.objectives[1].completed=record.ConditionMet;}
                var objective=view.objectives[0];objective.floatAmount=(float)record.Amount;objective.amount=(int)record.Amount;
                objective.complyTime=(float)record.HeldSeconds;objective.completed=record.ConditionMet;
            }
        }
        internal static void Observe(double delta)
        {
            var g=GameIntegration.G;
            var people=g.VillagersService.Villagers.Values.Where(v=>v.IsAlive()).ToArray();
            foreach(var record in State.Orders.Where(o=>o.Selection>=0&&!o.Completed))
            {
                double amount=0;bool met=false;
                switch(record.Selected)
                {
                    case CityOrder.Outpost:amount=g.BuildingsService.Institutions.Values.Any(b=>b.ModelName==GameIntegration.OutpostName&&b.IsFinished())?1:0;met=amount>=1;break;
                    case CityOrder.Calm:amount=OutpostActions.Reduction*100;met=amount>=30-1e-5;break;
                    case CityOrder.Rites:amount=GameIntegration.State.Stages.Distinct().Count();met=amount>=4;break;
                    case CityOrder.Housing:
                        amount=people.Length==0?0:100d*people.Count(v=>v.GetHouse()!=null&&v.raceModel.needs.Any(n=>n.Name.EndsWith(" Housing")&&n.Name!="Any Housing"&&v.GetHouse().HasRecipeFor(n)))/people.Length;
                        met=people.Length>0&&amount>=100;break;
                    case CityOrder.Population:amount=people.Length;met=amount>=100;break;
                    case CityOrder.FoodNeeds:
                    case CityOrder.Services:
                    case CityOrder.Clothing:
                        int required=record.Selected==CityOrder.FoodNeeds?2:1;
                        amount=people.Length==0?0:100d*people.Count(v=>v.raceModel.needs.Count(n=>NeedMatches(n,record.Selected)&&v.IsNeedFulfilled(n))>=required)/people.Length;
                        met=people.Length>0&&amount>=100;break;
                    case CityOrder.Standing4:
                    case CityOrder.Standing6:
                        var towns=g.StateService.Trade.tradeTowns;amount=towns.Count==0?0:towns.Min(t=>t.standingLevel);
                        met=towns.Count>0&&amount>=CityOrdersData.Target(record.Selected);break;
                    case CityOrder.Packs:
                        int luxury=g.StorageService.GetAmount(GameIntegration.Good("Pack of Luxury Goods").Name);
                        int trade=g.StorageService.GetAmount(GameIntegration.Good("Pack of Trade Goods").Name);
                        amount=luxury;record.SecondaryAmount=trade;met=luxury>=50&&trade>=100;break;
                    case CityOrder.Sales:amount=Math.Max(0,State.Sales-record.Baseline);met=amount>=1500;break;
                    case CityOrder.Shopping:amount=Math.Max(0,State.Shopping-record.Baseline);met=amount>=1000;break;
                    case CityOrder.FoodStock:amount=Settings.Goods.Where(good=>good.eatable||good.Name.StartsWith("[Food Raw] ")||good.Name.StartsWith("[Food Processed] ")).Sum(good=>g.StorageService.GetAmount(good.Name));met=amount>2000;break;
                    case CityOrder.Hostility:amount=g.HostilityService.Points.Value;met=amount<100;break;
                    case CityOrder.Resolve:amount=people.Length==0?0:people.Select(v=>v.Race).Distinct().Min(r=>g.ResolveService.GetRoundedResolveFor(r));met=people.Length>0&&amount>=40;break;
                    case CityOrder.Mysteries:amount=g.StateService.SeasonalEffects.effects.Values.Count(e=>!e.isPositive);met=amount==0;break;
                }
                record.Observe(amount,met,delta);
            }
        }
        private static bool NeedMatches(NeedModel need,CityOrder kind)=>kind==CityOrder.Services?need.requiresInstitution:
            kind==CityOrder.Clothing?(need.category?.Name=="Clothing"||need.Name=="Clothes"||need.Name=="Boots"):
            need.referenceGood!=null&&need.referenceGood.Name.StartsWith("[Food Processed] ",StringComparison.OrdinalIgnoreCase);
        internal static void Complete(OrderState view)
        {
            if(!GameIntegration.Active)return;
            int slot=Views.IndexOf(view);if(slot<0)return;
            var record=State.Orders[slot];
            if(record.Completed||record.Selection<0||!record.Unlocked)return;
            Observe(0);if(!record.ConditionMet&&!record.DeliveryPaid)return;
            var model=PostgameOrdersModels.Models[record.Selected];
            if(!record.DeliveryPaid)
            {
                if(record.Selected==CityOrder.Packs)
                {
                    GameIntegration.G.StorageService.Remove(new Good(GameIntegration.Good("Pack of Luxury Goods").Name,50),StorageOperationType.OrderLogic);
                    GameIntegration.G.StorageService.Remove(new Good(GameIntegration.Good("Pack of Trade Goods").Name,100),StorageOperationType.OrderLogic);
                }
                record.DeliveryPaid=true;
            }
            var rewards=PostgameOrdersModels.Rewards[(int)record.Selected].Select(Settings.GetEffect).Concat(new[]{model.reputationReward}).ToArray();
            while(record.RewardsPaid<rewards.Length)
            {
                rewards[record.RewardsPaid].ConsumeAsNonPerk(EffectContextType.Order,model.Name,view.id);
                record.RewardsPaid++;
            }
            record.Completed=true;Sync();Revision++;RefreshHud();
            SoundsManager.PlaySoundEffect(Sounds.OrderCompleted);
        }

        public static string UnlockOrders()
        {
            if(!GameIntegration.Active)return "Enter postgame first.";
            Tick(0);foreach(var order in State.Orders)order.Unlocked=true;
            Sync();Revision++;Notify();return "All five postgame orders are available. Objectives are unchanged.";
        }
    }
    [HarmonyPatch(typeof(OrdersService),nameof(OrdersService.OrderPicked))]
    internal static class PickCityOrderPatch
    {
        private static bool Prefix(OrderState order,OrderPickState pick){if(!PostgameOrders.Owns(order))return true;PostgameOrders.Pick(order,pick);return false;}
    }
    [HarmonyPatch(typeof(OrdersService),nameof(OrdersService.CompleteOrder))]
    internal static class CompleteCityOrderPatch
    {
        private static bool Prefix(OrderState state){if(!PostgameOrders.Owns(state))return true;PostgameOrders.Complete(state);return false;}
    }
}
