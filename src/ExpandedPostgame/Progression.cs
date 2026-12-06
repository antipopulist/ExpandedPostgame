using System;
using System.Linq;
using System.Collections.Generic;
using ATS_API.SaveLoading;
using Cysharp.Threading.Tasks;
using Eremite.Model;
using Eremite.Model.State;
using Eremite.Services;
using Eremite.View.HUD.Result;
using Eremite.View.HUD.SeasonConditions;
using Eremite.View.Popups;
using HarmonyLib;
using UnityEngine;

namespace Reman.ExpandedPostgame
{
    internal sealed class Progression : Serviceable
    {
        private static IGameServices G => GameIntegration.G;
        private static PostgameState State => GameIntegration.State;
        private static readonly System.Random random = new System.Random();
        private static bool leaving;
        internal static bool Busy => leaving;

        internal static void CaptureVictory()
        {
            if (State == null || State.VictoryCaptured) return;
            State.VictoryCaptured = true;
            State.BaseXp = new GameExpCalculator().CalculateFullExp();
            foreach(var reward in G.StateService.Conditions.rewards)
                State.BaseCurrencies[reward.name] = (State.BaseCurrencies.TryGetValue(reward.name,out var count) ? count : 0) + reward.amount;
        }
        internal static double FractionalExtraYears => Rules.FractionalCycleYears(State.ElapsedYears,Plugin.Setting<float>("Cycle","Postgame time percentage"),Plugin.Setting<float>("Cycle","Maximum added years"));
        internal static string CycleProgress => State.Reputation>=State.ReputationTarget?"Cycle time stopped - postgame complete":Plugin.Setting<float>("Cycle","Postgame time percentage")<=0?"Cycle time disabled":FractionalExtraYears>=Plugin.Setting<float>("Cycle","Maximum added years")?"Cycle-time cap reached":$"Next year: {FractionalExtraYears-Math.Floor(FractionalExtraYears):0.00} / 1.00";
        internal static string CycleRate => $"Rate: {Plugin.Setting<float>("Cycle","Postgame time percentage"):0}% - 1 postgame year adds {Plugin.Setting<float>("Cycle","Postgame time percentage")/100f:0.##} years";
        internal static double ExtraYears => Rules.ExtraCycleYears(State.ElapsedYears,Plugin.Setting<float>("Cycle","Postgame time percentage"),Plugin.Setting<float>("Cycle","Maximum added years"));
        internal static bool RewardsEnabled => !G.ConditionsService.IsNotRegularGame() && Plugin.Setting<bool>("Rewards","Enable extra rewards");
        internal static double ResourcePercent => RewardsEnabled ? Rules.Completion(State.Reputation,State.ReputationTarget)*Plugin.Setting<float>("Rewards","Additional Citadel rewards percentage") : 0;
        internal static int Reward(int full) => Rules.ScaledReward(full,State.Reputation,State.ReputationTarget,RewardsEnabled);
        internal static int Fragments => Reward(Plugin.Setting<int>("Rewards","Seal fragments"));
        internal static int Embarkation => Reward(Plugin.Setting<int>("Rewards","Reserve embarkation points"));
        internal static int ExtraXp => Reward((int)Math.Floor(State.BaseXp*Plugin.Setting<float>("Rewards","Additional Citadel rewards percentage")/100));

        internal static bool ExpeditionAvailable => Negatives().Any() && Positives().Any();
        internal static Good[] ExpeditionCost => new[]{
            new Good(GameIntegration.Good("Pack of Provisions").Name,Plugin.Setting<int>("Expedition","Provision packs")),
            new Good(GameIntegration.Good("Coats").Name,Plugin.Setting<int>("Expedition","Coats cost")),
            new Good(GameIntegration.Good("Boots").Name,Plugin.Setting<int>("Expedition","Boots cost")),
            new Good(GameIntegration.Good("Blight Fuel").Name,Plugin.Setting<int>("Expedition","Purging fire cost"))};
        internal static bool ExpeditionSupplies => ExpeditionCost.All(g=>G.StorageService.GetAmount(g.name)>=g.amount);
        internal static bool ForestPacified => !Negatives().Any();
        internal static void SendExpedition() => SendExpedition(false);
        internal static void SendExpedition(bool prestige)
        {
            if (!GameIntegration.HasOutpost || !State.CanSendExpedition) return;
            if (prestige ? !PrestigeExpeditions.Available : !ExpeditionAvailable) return;
            if(prestige)PrestigeExpeditions.ValidateNext();
            var cost=ExpeditionCost;
            if(cost.Any(g=>G.StorageService.GetAmount(g.name)<g.amount)) { GameIntegration.Message="Not enough expedition supplies."; return; }
            foreach(var good in cost) G.StorageService.Remove(good,StorageOperationType.Other);
            var duration=Plugin.Setting<float>("Expedition","Duration in seconds");
            if(prestige)State.StartPrestigeExpedition(duration,PrestigeExpeditions.Level);
            else State.StartExpedition(duration);
            SoundsManager.PlaySoundEffect(Sounds.RelicStartWithWorkingEffects);
            GameIntegration.Message="";
        }
        internal static void RepeatExpedition()
        {
            // Prefer the type that just returned; the other queue may take over when it is exhausted.
            bool preferred=State.PrestigeExpedition;
            foreach(bool prestige in new[]{preferred,!preferred})
            {
                bool repeat=prestige?State.AutoRepeatPrestigeExpeditions:State.AutoRepeatExpeditions;
                if(!repeat)continue;
                bool available=prestige?PrestigeExpeditions.Available:ExpeditionAvailable;
                if(!available||!ExpeditionSupplies||!GameIntegration.HasOutpost)
                {
                    if(prestige)State.AutoRepeatPrestigeExpeditions=false;else State.AutoRepeatExpeditions=false;
                    continue;
                }
                if(State.CanSendExpedition)SendExpedition(prestige);
                if(State.ExpeditionRunning)return;
            }
        }
        private static SeasonalEffectState[] Negatives()=>G.StateService.SeasonalEffects.effects.Values.Where(e=>!e.isPositive).ToArray();
        private static SimpleSeasonalEffectModel[] Positives()=>Settings.simpleSeasonalEffects.Where(e=>e.IsPositive && e.isInCustomMode &&
            e.effect.HasAccessTo() && e.effect.IsUnlocked() && !G.StateService.SeasonalEffects.effects.ContainsKey(e.Name)).ToArray();
        internal static void TickExpedition(float delta)
        {
            if(!State.ExpeditionRunning || !State.AdvanceExpedition(Math.Max(0,delta))) return;
            if(State.PrestigeExpedition)
            {
                PrestigeExpeditions.Complete();
                PlayExpeditionFinished();
                RepeatExpedition();
                return;
            }
            var negatives=Negatives(); var positives=Positives();
            if(negatives.Length==0 || positives.Length==0) { State.AutoRepeatExpeditions=false; GameIntegration.Message="Expedition awaiting an eligible mystery replacement."; return; }
            var candidates=negatives.Where(e=>!Rules.IsDefaultStormMystery(e.model)).ToArray();
            if(candidates.Length==0)candidates=negatives;
            var old=candidates[random.Next(candidates.Length)];
            var replacement=positives[random.Next(positives.Length)];
            // Reverse active effects through the same native processor used on season changes.
            if(old.isActive) GameIntegration.Call(G.SeasonEffectsService,"Deactivate",old);
            G.StateService.SeasonalEffects.effects.Remove(old.model);
            G.StateService.Conditions.seasonalEffects.RemoveAll(e=>e.name==old.model);
            var fresh=(SeasonalEffectState)GameIntegration.Call(G.SeasonEffectsService,"CreateEffectStateFromSimple",replacement.Name);
            G.StateService.SeasonalEffects.effects.Add(replacement.Name,fresh);
            G.StateService.Conditions.seasonalEffects.Add(new SeasonalEffect(replacement.Name,fresh.type));
            GameIntegration.Call(G.HostilityService,"CacheAllEffects");
            GameIntegration.Call(G.HostilityService,"RecalculateEffectsFor",G.HostilityService.Level.Value);
            foreach(var display in UnityEngine.Object.FindObjectsOfType<SeasonEffectsHUD>()) GameIntegration.Call(display,"SetUpSlots");
            State.CommitExpedition(old.model,replacement.Name);
            PlayExpeditionFinished();
            MysteryReplacementCue.Show(replacement.Name);
            GameIntegration.Message="Expedition returned: " + replacement.DisplayName + ".";
            RepeatExpedition();
        }

        private static void PlayExpeditionFinished()
        {
            var resolved=Settings.Relics.Where(r=>r.isGladeEvent && r.resolvedSound!=null).Select(r=>r.resolvedSound).FirstOrDefault();
            if(resolved!=null)SoundsManager.PlaySoundEffect(resolved.GetNext());
        }

        internal static async UniTask Leave()
        {
            if(leaving || !GameIntegration.Active) return;
            leaving=true;
            try
            {
                ApplyPayout();
                MetaStateService.Gameplay.hasActiveGame=false;
                await G.StateService.SaveState();
                MetaStateService.SaveState(); WorldStateService.SaveState();
                ModdedSaveManager.SaveModdedData(GameIntegration.Id);
                GameIntegration.WindowOpen=false;
                await Controller.LoadWorldMap();
            }
            catch(Exception exception) { State.Departed=false; MetaStateService.Gameplay.hasActiveGame=true; Plugin.Instance.Error(exception); GameIntegration.WindowOpen=true; GameIntegration.Message="Departure failed. Retry moving on; already-applied rewards will not be granted again in this session."; }
            finally { leaving=false; }
        }

        private static void ApplyPayout()
        {
            if(State.Departed) return;
            var mod=ModdedSaveManager.GetSaveData(GameIntegration.Id);
            string receipt="payout:"+G.StateService.Engine.startTime+":"+G.StateService.Conditions.seed;
            if(mod.CurrentCycle.GetValueAsObject(receipt,false)) { State.Departed=true; return; }
            bool regular=!G.ConditionsService.IsNotRegularGame();
            if(regular)
            {
                WorldStateService.Cycle.year+=(int)ExtraYears;
                // Discard legacy fractional carryover; each settlement rounds down independently.
                mod.CurrentCycle.SetValue("fractionalYears",0d);
                WorldStateService.Cycle.sealFragments+=Fragments;
                WorldStateService.Cycle.totalSealFragments+=Fragments;
                WorldStateService.CycleEffects.bonusPreparationPoints+=Embarkation;
                foreach(var reward in State.BaseCurrencies)
                {
                    int maximum=(int)Math.Floor(reward.Value*Plugin.Setting<float>("Rewards","Additional Citadel rewards percentage")/100);
                    int amount=Reward(maximum);
                    if(amount>0) MetaEconomyService.Add(new MetaCurrency(reward.Key,amount));
                }
                AddExperience(ExtraXp);
            }
            mod.CurrentCycle.SetValue(receipt,true);
            State.Departed=true;
        }

        private static void AddExperience(int amount)
        {
            var level=MetaStateService.Level;
            var config=IronmanService.MetaConfig;
            while(amount>0 && !MetaEconomyService.IsLastLevel(level))
            {
                int used=Math.Min(amount,level.targetExp-level.exp);
                level.exp+=used; amount-=used;
                MetaStateService.Economy.currentCycleExp+=used;
                if(level.exp==level.targetExp)
                {
                    var previous=config.levels[level.level];
                    level.level++; level.exp=0; level.targetExp=config.levels[level.level].expCeiling;
                    foreach(var reward in previous.rewards) reward.Consume();
                }
            }
        }
    }

    [HarmonyPatch(typeof(ReputationService),"GameWon")]
    internal static class CaptureVictoryPatch
    {
        private static void Postfix() { if(GameIntegration.Ready) Progression.CaptureVictory(); }
    }
    [HarmonyPatch(typeof(GameMenuPopup),"MoveOn")]
    internal static class PostgameMoveOnPatch
    {
        private static bool Prefix()
        {
            if(!GameIntegration.Active) return true;
            Progression.Leave().Forget();
            return false;
        }
    }
}
