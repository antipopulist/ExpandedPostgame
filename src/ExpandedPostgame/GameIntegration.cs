using System;
using System.Linq;
using System.Collections.Generic;
using ATS_API.Buildings;
using ATS_API.Helpers;
using ATS_API.SaveLoading;
using Eremite.Buildings;
using Eremite.Buildings.UI;
using Eremite.Controller;
using Eremite.Model;
using Eremite.Model.State;
using Eremite.Services;
using Eremite.View.HUD.Orders;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    internal sealed class GameIntegration : Serviceable
    {
        internal const string Id = "reman.expandedpostgame";
        internal const string OutpostName = Id + "_CitadelOutpost";
        internal static IGameServices G => Eremite.Controller.GameController.IsGameActive ? Eremite.Controller.GameController.Instance?.GameServices : null;
        internal static bool Ready => G?.Loaded == true;
        internal static PostgameState State;
        internal static InstitutionModel Outpost;
        internal static bool WindowOpen;
        internal static string Message;
        private static GameState boundGame;
        private static ModSaveData save;
        private static PostgameHud hud;
        private static float refreshAt;
        internal static void ResetBinding() { boundGame = null; State = null; }
        internal static bool Active => Plugin.Instance != null && !Plugin.Instance.Failed && Ready && State?.Started == true && !State.Departed;
        internal static bool HasOutpost => Active && G.BuildingsService.Institutions.Values.Any(b => b.ModelName == OutpostName && b.IsFinished() && !b.state.isSleeping);
        internal static Settings Models => Settings;
        internal static Material Greyscale => Prefabs.UIGreyscaleMaterial;

        internal static void RegisterOutpost()
        {
            if (Outpost != null) return;
            var source = Settings.Institutions.First(m => m.Name == "Academy");
            Outpost = UnityEngine.Object.Instantiate(source);
            Outpost.workplaces = new WorkplaceModel[0];
            Outpost.recipes = new InstitutionRecipeModel[0];
            Outpost.activeEffects = new InstitutionEffectModel[0];
            Outpost.levels = new BuildingLevelModel[0];
            Outpost.initiallyEssential = false;
            Outpost.canBePicked = false;
            Outpost.maxAmount = 1;
            Outpost.canBeRuined = false;
            Outpost.replaces = null;
            AccessTools.Field(typeof(InstitutionModel), "needsCache").SetValue(Outpost, null);
            AccessTools.Field(typeof(InstitutionModel), "goodsCache").SetValue(Outpost, null);
            var holder = new GameObject("Expanded Postgame Prefab");
            holder.transform.SetParent(Plugin.Instance.transform, false);
            holder.SetActive(false);
            Outpost.prefab = UnityEngine.Object.Instantiate(source.prefab, holder.transform);
            Outpost.prefab.model = Outpost;
            if (!OutpostModel.Install(Outpost))
            {
                OutpostArt.Recolor(Outpost.prefab.gameObject);
                Outpost.icon=OutpostArt.CyanIcon(source.icon);
            }
            BuildingManager.AddBuilding(Id, "CitadelOutpost", Outpost, BuildingBehaviourTypes.Institution);
            var builder = new InstitutionBuildingBuilder(Outpost);
            builder.SetDisplayName("Citadel Outpost");
            builder.SetDescription("A permanent link to the Smoldering City, available after victory. Coordinate forest-calming rites and expeditions, improve trade, and spend amber on blueprints and cornerstones to build a lasting settlement.");
            Outpost.requiredGoods = new[] { Required("Planks", 60), Required("Bricks", 30), Required("Fabric", 30) };
            StartupTiming.Run("Lumberjack Hut",LumberjackHut.Register);
            StartupTiming.Run("Experimental blueprints",ExperimentalBlueprints.Register);
            // Existing saved blueprints must be registered before optional new additions.
            try{StartupTiming.Run("Geysers",GeyserBlueprints.Register);}catch(Exception ex){Plugin.Instance.Error(ex);}
            try{StartupTiming.Run("Deep Mine",DeepMine.Register);}catch(Exception ex){Plugin.Instance.Error(ex);}
            try{StartupTiming.Run("Renewable camps",SustainableCamps.Register);}catch(Exception ex){Plugin.Instance.Error(ex);}
            StartupTiming.Run("Postgame orders",PostgameOrdersModels.Register);
            Plugin.Instance.Log("Registered Citadel Outpost.");
        }

        private static GoodRef Required(string suffix, int amount) => new GoodRef { good = Good(suffix), amount = amount };
        internal static GoodModel Good(string suffix)
        {
            var matches = Settings.Goods.Where(g => g.Name.Equals(suffix, StringComparison.OrdinalIgnoreCase) ||
                g.Name.EndsWith("] " + suffix, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length != 1) throw new InvalidOperationException("Cannot uniquely identify good: " + suffix);
            return matches[0];
        }

        internal static void Tick()
        {
            if (!Ready) { boundGame = null; State = null; WindowOpen = false; return; }
            if (!ReferenceEquals(boundGame, G.StateService.State))
            {
                save = ModdedSaveManager.GetSaveData(Id);
                State = save.CurrentSettlement.GetValueAsObject("postgame", new PostgameState());
                boundGame = G.StateService.State;
                GladeHistory.Bind();
                PostgameOrders.Bind();
                save.CurrentSettlement.SetValue("postgame", State);
                WindowOpen = false;
                if (hud != null) UnityEngine.Object.Destroy(hud);
                hud = null;
                refreshAt = 0;
            }
            // The normal victory screen must finish its own reward transaction before launch.
            if (!State.Started && G.StateService.GameObjectives.hasWon && G.StateService.GameObjectives.finished && Eligible())
            {
                Progression.CaptureVictory();
                State.Started = true;
                State.ReputationTarget = G.ReputationService.GetReputationToWin();
                State.Reputation = 0;
                WindowOpen = false;
                Message = "Postgame launched. Build the Citadel Outpost to begin.";
                Plugin.Instance.Log("Postgame launched; reputation target " + State.ReputationTarget);
            }
            if (!Active) { if(Outpost != null && G.GameContentService.IsUnlocked(Outpost)) G.GameContentService.Lock(Outpost); return; }
            float delta = G.GameTimeService.DeltaTime;
            Progression.TickExpedition(delta);
            PostgameOrders.Tick(delta);
            double yearDuration = G.CalendarService.GetDuration(Season.Drizzle) + G.CalendarService.GetDuration(Season.Clearance) + G.CalendarService.GetDuration(Season.Storm);
            State.AdvanceCycleTime(delta,yearDuration);
            if (Time.unscaledTime < refreshAt) return;
            refreshAt = Time.unscaledTime + .25f;
            if (Outpost != null && !G.GameContentService.IsUnlocked(Outpost)) G.GameContentService.Unlock(Outpost);
            OutpostActions.Refresh();
            if (hud == null)
            {
                var bar = UnityEngine.Object.FindObjectOfType<ReputationBar>();
                if (bar != null)
                {
                    hud = bar.gameObject.AddComponent<PostgameHud>();
                    hud.Bind((Slider)AccessTools.Field(typeof(ReputationBar), "positiveFill").GetValue(bar), State);
                }
            }
        }

        internal static bool Eligible() => !IsIronman && !G.GameSealService.IsSealedBiome() && !TutorialService.IsAnyTutorial(Biome);

        internal static void GainReputation(float amount)
        {
            if (!Active || float.IsNaN(amount) || float.IsInfinity(amount) || amount <= 0) return;
            bool wasComplete = State.Reputation >= State.ReputationTarget;
            State.Reputation = Math.Min(State.ReputationTarget, State.Reputation + amount);
            if (!wasComplete && State.Reputation >= State.ReputationTarget)
            {
                WindowOpen = false;
                Message = "Postgame reputation complete. Your city has earned its full additional rewards.";
                PostgameCompletion.Requested = true;
            }
        }

        internal static object Call(object instance, string method, params object[] args)
        {
            var target = AccessTools.Method(instance.GetType(), method);
            if (target == null) throw new MissingMethodException(instance.GetType().FullName, method);
            return target.Invoke(instance, args);
        }
    }

    [HarmonyPatch(typeof(InstitutionPanel), nameof(InstitutionPanel.Show))]
    internal static class OpenOutpostPatch
    {
        private static void Prefix() => OutpostWindow.Instance?.Restore();
        private static void Postfix(InstitutionPanel __instance, Institution gathererHut)
        {
            if (gathererHut.ModelName == GameIntegration.OutpostName && GameIntegration.Active)
                OutpostWindow.Instance?.Show(__instance, gathererHut);
        }
    }

    [HarmonyPatch(typeof(ReputationService), nameof(ReputationService.AddReputationPoints))]
    internal static class PostgameReputationPatch
    {
        private static bool Prefix(float amount)
        {
            if (!GameIntegration.Active) return true;
            GameIntegration.GainReputation(amount);
            return false;
        }
    }

    [HarmonyPatch(typeof(ReputationService), nameof(ReputationService.IsValidReputationGain))]
    internal static class ValidPostgameGainPatch
    {
        private static void Postfix(float amount, ref bool __result)
        {
            if (GameIntegration.Active) __result = amount > 0 && GameIntegration.State.Reputation < GameIntegration.State.ReputationTarget;
        }
    }

    // Only the resolve calculator sees an unfinished game. Normal victory, loss,
    // impatience and cycle-reward consumers retain the native finished state.
    [HarmonyPatch]
    internal static class ResolveContextPatch
    {
        [ThreadStatic] internal static bool InResolve;
        private static IEnumerable<System.Reflection.MethodBase> TargetMethods() => AccessTools.GetDeclaredMethods(typeof(ResolveReputationCalculator))
            .Where(m => m.Name == "Update" || m.Name == "GetDisplayableReputationChange");
        private static void Prefix(out bool __state) { __state = InResolve; InResolve = GameIntegration.Active; }
        private static void Finalizer(bool __state) { InResolve = __state; }
    }

    [HarmonyPatch(typeof(ReputationService), nameof(ReputationService.IsGameFinished))]
    internal static class ResolveAfterVictoryPatch
    {
        private static void Postfix(ref bool __result)
        {
            if (ResolveContextPatch.InResolve && GameIntegration.Active) __result = false;
        }
    }
}
