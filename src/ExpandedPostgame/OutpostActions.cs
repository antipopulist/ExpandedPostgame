using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Buildings;
using Eremite.Model;
using Eremite.Model.State;
using Eremite.Model.Configs;
using Eremite.Services;
using HarmonyLib;
using UniRx;
using UnityEngine;

namespace Reman.ExpandedPostgame
{
    internal sealed class OutpostActions : Serviceable
    {
        internal static void PlayTabSound() => SoundsManager.PlayButtonSound();
        private static IGameServices G => GameIntegration.G;
        private static PostgameState State => GameIntegration.State;
        internal static int RequiredForbidden => Rules.ForbiddenRequired(TotalForbidden);
        internal static int CompletedGlades, TotalGlades, CompletedForbidden, TotalForbidden, MaxHearths;
        internal static double Reduction;
        private static readonly System.Random random = new System.Random();
        private static TradeRoutesConfig extendedTrade;
        private static object tradeGame;

        internal static void Refresh()
        {
            var glades = GladeHistory.All.Where(g => g.dangerLevel == DangerLevel.Dangerous || g.dangerLevel == DangerLevel.Forbidden).ToArray();
            TotalGlades = glades.Length;
            CompletedGlades = glades.Count(IsCleared);
            var forbidden = glades.Where(g => g.dangerLevel == DangerLevel.Forbidden).ToArray();
            TotalForbidden = forbidden.Length; CompletedForbidden = forbidden.Count(IsCleared);
            GladeHistory.AddLegacyCounts(ref TotalGlades,ref CompletedGlades,ref TotalForbidden,ref CompletedForbidden);
            State.ReconcileBlueprintMarkers(G.StateService.ReputationRewards.wildPicksLeft);
            MaxHearths = G.BuildingsService.Hearths.Values.Count(h => h.IsFinished() && h.state.hubIndex >= Settings.hubsTiers.Length - 1);
            Reduction = Rules.ShieldReduction(State.Stages.Count, CompletedGlades, TotalGlades);
            G.HostilityService.ChangePoints(0); // Prefix reconciles final total from the original sources.
            if (!ReferenceEquals(tradeGame, G)) { extendedTrade = null; tradeGame = G; }
            if (Count("standing") > 0) PrepareExtraStanding();
            foreach (var milestone in Rules.Milestones(State.ReputationTarget))
            {
                if (State.Reputation < milestone.Reputation || State.ClaimedMilestones.Contains(milestone.Id)) continue;
                if (!Grant(milestone.Reward, milestone.Id)) continue;
                State.ClaimedMilestones.Add(milestone.Id);
            }
        }

        internal static bool IsCalmingEvent(RelicModel model) => model.isGladeEvent && model.dangerLevel>=DangerLevel.Dangerous;
        internal static int PositiveHostility => G.StateService.Hostility.sources.Values.Sum(s=>Math.Max(0,s.points));
        internal static int NegativeHostility => G.StateService.Hostility.sources.Values.Sum(s=>Math.Min(0,s.points));
        internal static int CalmingPoints => PositiveHostility-Rules.CalmedHostility(PositiveHostility,Reduction);
        private static bool IsCleared(GladeState glade)
        {
            if (!glade.wasDiscovered) return false;
            foreach (var relic in glade.relics)
            {
                if (relic.blocked || !IsCalmingEvent(Settings.GetRelic(relic.name))) continue;
                var existing = G.BuildingsService.Relics.Values.FirstOrDefault(r => r.state.field == relic.field);
                if (existing != null && !existing.state.investigationFinished) return false;
            }
            return true;
        }

        internal static int CurrentHostility()
        {
            int total = G.HostilityService.Points.Value;
            for (int i = 0; i < G.HostilityService.Level.Value; i++) total += G.BiomeService.Hostility.levels[i].pointsToLeave;
            return total;
        }
        internal static int DesiredHostility() => Rules.CalmedHostilityWithReductions(PositiveHostility,NegativeHostility,Reduction);

        internal static void ClaimCondition(ShieldStage stage)
        {
            if (!GameIntegration.HasOutpost) return;
            if (stage == ShieldStage.ForbiddenGlades && CompletedForbidden >= RequiredForbidden || stage == ShieldStage.Hearths && MaxHearths >= 3)
                if(State.CompleteStage(stage)) OutpostWindow.PlayUpgradeButtonSound();
            Refresh();
        }

        private static Good Item(string suffix, int count) => new Good(GameIntegration.Good(suffix).Name, suffix=="Amber"?count:Plugin.StageCost(count));
        internal static int Count(string key) => State.Purchases.TryGetValue(key, out var count) ? count : 0;
        internal static int Price(string key, int basePrice, bool wildcard = false) => Plugin.Scale(Rules.Price(basePrice, Count(key), wildcard),key=="blueprint"||key=="wildcard"||key=="experimental"?"Blueprint cost":"Relic cost");
        internal static int TradePrice(string key) => Plugin.Scale(key=="routes"?Rules.TradeSlotPrice(Count(key)):key=="standing"?Rules.StandingPrice(Count(key)):100,"Trade upgrade cost");

        private static bool CanPay(IEnumerable<Good> goods) => goods.All(g => G.StorageService.GetAmount(g.name) >= g.amount);
        private static void Pay(IEnumerable<Good> goods)
        {
            foreach (var good in goods) G.StorageService.Remove(good, StorageOperationType.Other);
        }

        internal static void DeliverTrade(bool luxury)
        {
            if (!GameIntegration.HasOutpost || State.Stages.Contains(ShieldStage.TradeSupplies)) return;
            var goods = new[] { Item("Pack of Building Materials",50), Item("Pack of Crops",50), Item("Pack of Provisions",50), Item(luxury ? "Pack of Luxury Goods" : "Pack of Trade Goods", luxury ? 25 : 50) };
            if (!CanPay(goods)) { GameIntegration.Message = "Not enough packs in storage."; return; }
            Pay(goods); State.CompleteStage(ShieldStage.TradeSupplies); OutpostWindow.PlayUpgradeButtonSound(); Refresh();
        }

        internal static GoodModel[] DeliveryModels(bool fuel) => Settings.Goods.Where(g=>g.isActive &&
            (fuel ? g.canBeBurned && g != GameIntegration.Good("Wood") : g.Name.StartsWith("[Food Processed] ",StringComparison.OrdinalIgnoreCase))).OrderBy(g=>g.Name).ToArray();
        internal static GoodModel DisplayDelivery(bool fuel)
        {
            string chosen=fuel?State.DeliveryFuel:State.DeliveryFood;
            return DeliveryModels(fuel).FirstOrDefault(g=>g.Name==chosen) ?? DeliveryModels(fuel).OrderByDescending(g=>G.StorageService.GetAmount(g.Name)).First();
        }
        internal static int DeliveryStock(bool fuel)
        {
            string chosen=fuel?State.DeliveryFuel:State.DeliveryFood;
            return DeliveryModels(fuel).Where(g=>string.IsNullOrEmpty(chosen)||g.Name==chosen).Sum(g=>G.StorageService.GetAmount(g.Name));
        }
        internal static void ChooseGoods(RectTransform anchor,GoodRef[] choices,Action<GoodRef> selected)
            => TooltipsService.Get<Eremite.View.HUD.GoodsMenu>().Show(anchor,choices,new HashSet<string>(),selected);
        internal static bool TradeReady(bool luxury) => CanPay(new[]{Item("Pack of Building Materials",50),Item("Pack of Crops",50),Item("Pack of Provisions",50),Item(luxury?"Pack of Luxury Goods":"Pack of Trade Goods",luxury?25:50)});
        internal static bool SettlementReady => DeliveryStock(true)>=Plugin.StageCost(100) && DeliveryStock(false)>=Plugin.StageCost(200) && G.StorageService.GetAmount(GameIntegration.Good("Simple Tools").Name)>=Plugin.StageCost(50);
        private static bool CollectCategory(List<Good> payment, IEnumerable<GoodModel> models, int needed)
        {
            foreach (var model in models.OrderByDescending(g => G.StorageService.GetAmount(g.Name)).ThenBy(g => g.Name))
            {
                int count = Math.Min(needed, G.StorageService.GetAmount(model.Name));
                if (count <= 0) continue;
                payment.Add(new Good(model.Name,count)); needed -= count;
                if (needed == 0) return true;
            }
            return needed == 0;
        }
        internal static void DeliverSettlement()
        {
            if (!GameIntegration.HasOutpost || State.Stages.Contains(ShieldStage.SettlementSupplies)) return;
            var goods = new List<Good> { Item("Simple Tools",50) };
            bool fuel = CollectCategory(goods, DeliveryModels(true).Where(g=>string.IsNullOrEmpty(State.DeliveryFuel) || g.Name==State.DeliveryFuel),Plugin.StageCost(100));
            bool food = CollectCategory(goods, DeliveryModels(false).Where(g=>string.IsNullOrEmpty(State.DeliveryFood) || g.Name==State.DeliveryFood),Plugin.StageCost(200));
            if (!fuel || !food || !CanPay(goods)) { GameIntegration.Message = "Not enough of the selected supplies."; return; }
            Pay(goods); State.CompleteStage(ShieldStage.SettlementSupplies); OutpostWindow.PlayUpgradeButtonSound(); Refresh();
        }

        private static EffectModel[] Pool(EffectRarity rarity, bool stormforged)
        {
            // Only published reward sources, not every effect asset (which includes prototypes).
            var annual = Biome.seasons.SeasonRewards.Where(t=>t.effectsTable!=null).SelectMany(t=>t.effectsTable.GetAllEffects());
            var trader = Settings.traders.Where(t=>t.isActive).SelectMany(t=>t.merchandise).Where(d=>d.Chance>0).Select(d=>d.reward);
            IEnumerable<EffectModel> source = stormforged ? Settings.altarEffects.Where(a => a.isActive && a.CanBeDrawn()).Select(a => a.upgradedEffect) : annual.Concat(trader).Where(e=>e!=null && (e.rarity==rarity || (rarity==EffectRarity.Uncommon && e.rarity==EffectRarity.Rare)));
            return source.Where(e => e != null && e.IsPositive && e.IsPerk && e.CanBeDrawn() && HasPublishedText(e)).Distinct().ToArray();
        }
        private static bool HasPublishedText(EffectModel effect)
        {
            try { return Rules.IsPublishedRewardText(effect.DisplayName) && Rules.IsPublishedRewardText(effect.Description); }
            catch(Exception) { return false; }
        }
        private static bool ValidText(string text) => !string.IsNullOrWhiteSpace(text) &&
            text.IndexOf("missing key",StringComparison.OrdinalIgnoreCase)<0 && text.IndexOf("TODO",StringComparison.OrdinalIgnoreCase)<0;
        private static bool CornerstoneChoice(EffectRarity rarity, bool stormforged = false, int milestone = 0)
        {
            var pool = Pool(rarity,stormforged).OrderBy(e => random.Next()).Take(3).ToArray();
            if (pool.Length == 0) return false;
            int choiceId = TwitchService.GetUniqueTwitchId();
            State.OutpostChoiceIds.Add(choiceId);
            if(milestone>0) State.MilestoneCornerstones[milestone]=choiceId;
            G.StateService.Cornerstones.currentPicks.Add(new RewardPickState {
                date = G.CalendarService.GameDate, seed = random.Next(), isExtra = true,
                id = choiceId, options = pool.Select(e => e.Name).ToList()
            });
            G.CornerstonesService.OnPicksChanged.OnNext(Unit.Default);
            return true;
        }
        internal static bool Grant(RewardKind reward, int milestone = 0)
        {
            switch (reward)
            {
                case RewardKind.BlueprintChoice:
                    if(milestone>0) State.MilestoneBlueprints[milestone]=State.BlueprintSelections+G.StateService.ReputationRewards.wildPicksLeft+1;
                    G.ReputationRewardsService.GrantWildPick(); return true;
                case RewardKind.WildcardBlueprint:
                    if(milestone>0) State.PendingWildcardMilestones.Add(milestone);
                    G.EffectsService.GrantWildcardPick(1); return true;
                case RewardKind.EpicCornerstoneChoice: return CornerstoneChoice(EffectRarity.Epic,false,milestone);
                case RewardKind.LegendaryCornerstoneChoice: return CornerstoneChoice(EffectRarity.Legendary,false,milestone);
                case RewardKind.StormforgedChoice: return CornerstoneChoice(EffectRarity.Mythic,true,milestone);
                default: return false;
            }
        }
        internal static void BuyChoice(string key, int basePrice, RewardKind? reward, EffectRarity rarity = EffectRarity.None)
        {
            if (!GameIntegration.HasOutpost) return;
            var goods = new[] { Item("Amber",Price(key,basePrice,key=="wildcard")) };
            if (!CanPay(goods)) { GameIntegration.Message = "Not enough amber."; return; }
            if (reward == RewardKind.BlueprintChoice || reward == RewardKind.WildcardBlueprint)
            {
                var checker = new BuildingConditionChecker();
                if (!G.BiomeService.Blueprints.wildcards.Any(b => checker.CanBePicked(b.building)))
                { GameIntegration.Message = "All available blueprints are already unlocked."; return; }
            }
            bool granted = reward.HasValue ? Grant(reward.Value) : CornerstoneChoice(rarity);
            if (!granted) { GameIntegration.Message = "No eligible rewards remain in this category."; return; }
            Pay(goods); State.Purchases[key] = Count(key)+1;
            PostgameOrders.Spend(goods[0].amount);
            SoundsManager.PlaySoundEffect(Sounds.TraderTransactionCompleted);
            GameIntegration.Message = "";
        }

        internal static void BuyTrade(string key)
        {
            if (!GameIntegration.HasOutpost || Count(key) >= (key=="routes" ? 2 : key=="standing" ? 3 : 1)) return;
            int cost = TradePrice(key);
            var goods = new[]{Item("Amber",cost)};
            if (!CanPay(goods)) { GameIntegration.Message="Not enough amber."; return; }
            Pay(goods); State.Purchases[key]=Count(key)+1;
            SoundsManager.PlaySoundEffect(Sounds.TraderTransactionCompleted);
            if (key=="standing") PrepareExtraStanding();
            if (key=="offers") foreach(var town in G.StateService.Trade.tradeTowns) new TradeRoutesGenerator().GenerateMissingOffersFor(town);
        }
        internal static TradeRoutesConfig TradeConfig(TradeRoutesConfig original)
        {
            int purchased=GameIntegration.Active?Count("standing"):0;
            int highest=G?.StateService?.Trade?.tradeTowns?.Select(t=>t.standingLevel).DefaultIfEmpty(-1).Max()??-1;
            int extra=Rules.StandingExtensions(purchased,highest,original.standingLevels.Length);
            if(extra==0)return original;
            if (!ReferenceEquals(tradeGame, G)) { extendedTrade = null; tradeGame = G; }
            if (extendedTrade == null || extendedTrade.standingLevels.Length!=original.standingLevels.Length+extra)
            {
                if(extendedTrade!=null)UnityEngine.Object.Destroy(extendedTrade);
                extendedTrade = UnityEngine.Object.Instantiate(original);
                var tiers=original.standingLevels.ToList();
                int threshold=Math.Max(1,original.standingLevels[Math.Max(0,original.standingLevels.Length-2)].valueToAdvance);
                tiers[tiers.Count-1]=new StandingLevel{valueToAdvance=threshold,label=tiers.Last().label};
                for(int i=0;i<extra;i++)tiers.Add(new StandingLevel{valueToAdvance=threshold,label=tiers.Last().label});
                extendedTrade.standingLevels=tiers.ToArray();
            }
            return extendedTrade;
        }
        private static void PrepareExtraStanding()
        {
            int newMax=TradeConfig(Settings.tradeRoutesConfig).standingLevels.Length-1;
            foreach(var town in G.StateService.Trade.tradeTowns)
                if(town.isMaxStanding && town.standingLevel<newMax)
                {
                    town.isMaxStanding=false;
                    town.valueForLevelUp=Math.Max(1,Settings.tradeRoutesConfig.standingLevels[Math.Max(0,Settings.tradeRoutesConfig.standingLevels.Length-2)].valueToAdvance);
                }
        }
    }

    [HarmonyPatch(typeof(HostilityService),nameof(HostilityService.ChangePoints))]
    internal static class ShieldPatch
    {
        private static void Prefix(ref int amount)
        {
            if(GameIntegration.Active && GameIntegration.State.Stages.Count>0)
                amount=OutpostActions.DesiredHostility()-OutpostActions.CurrentHostility();
        }
    }
    [HarmonyPatch(typeof(EffectsService),nameof(EffectsService.GetTradeRoutesAmount))]
    internal static class ExtraRoutesPatch
    {
        private static void Postfix(ref int __result) { if(GameIntegration.Active) __result+=OutpostActions.Count("routes"); }
    }
    [HarmonyPatch(typeof(TradeRoutesGenerator),"GetOffersAmount")]
    internal static class ExtraOffersPatch
    {
        private static void Postfix(ref int __result) { if(GameIntegration.Active) __result+=OutpostActions.Count("offers"); }
    }
    [HarmonyPatch(typeof(TradeRoutesService),"get_Config")]
    internal static class ExtraStandingPatch
    {
        private static void Postfix(ref TradeRoutesConfig __result) { __result=OutpostActions.TradeConfig(__result); }
    }
    [HarmonyPatch(typeof(TradeRoutesService),nameof(TradeRoutesService.GetStandingLabelFor))]
    internal static class ExtraStandingLabelPatch
    {
        private static bool Prefix(TradeTownState state,ref string __result)
        {
            if(state.standingLevel>=GameIntegration.Models.tradeRoutesConfig.standingLevels.Length)
            { __result="Citadel Partner"; return false; }
            return true;
        }
    }
}
