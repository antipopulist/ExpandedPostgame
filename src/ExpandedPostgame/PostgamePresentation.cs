using System.Linq;
using Eremite.Buildings;
using Eremite.Model;
using Eremite.Services;
using Eremite.View;
using Eremite.View.HUD;
using Eremite.View.HUD.Orders;
using Eremite.View.HUD.Result;
using HarmonyLib;
using TMPro;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    [HarmonyPatch(typeof(GameContentService),nameof(GameContentService.Unlock))]
    internal static class OutpostUnlockGate
    {
        static bool Prefix(BuildingModel building) => building.Name!=GameIntegration.OutpostName || GameIntegration.Active;
    }
    [HarmonyPatch(typeof(GameResultPopup),"SetUpDynamicTexts")]
    internal static class PostgameEntryText
    {
        internal static DecisionPopup Entry;
        static void Postfix(GameResultPopup __instance,bool hasWon)
        {
            if(!hasWon || !GameIntegration.Eligible()) return;
            var button=(Button)AccessTools.Field(typeof(GameResultPopup),"continueButton").GetValue(__instance);
            foreach(var text in button.GetComponentsInChildren<TMP_Text>(true)) text.text="POSTGAME SETTLEMENT";
            ((TMP_Text)AccessTools.Field(typeof(GameResultPopup),"descText").GetValue(__instance)).text="Victory secured. Return to the world map, or enter postgame to build a lasting city and earn additional rewards.";
            Entry=(DecisionPopup)AccessTools.Field(typeof(GameResultPopup),"decisionPopup").GetValue(__instance);
            PostgameCompletion.Capture(__instance);
        }
    }
    [HarmonyPatch(typeof(DecisionPopup),"SetTexts")]
    internal static class PostgameEntryNotice
    {
        static void Prefix(DecisionPopup __instance,ref string title,ref string desc)
        {
            if(__instance!=PostgameEntryText.Entry || !GameIntegration.Eligible()) return;
            title="ENTERING POSTGAME";
            desc="Build the Citadel Outpost, calm the forest, and earn gold reputation for additional rewards. Postgame time advances the cycle at the rate set in the mod options.";
            var confirm=(Button)AccessTools.Field(typeof(DecisionPopup),"confirmButton").GetValue(__instance);
            foreach(var text in confirm.GetComponentsInChildren<TMP_Text>(true)) text.text="ENTER POSTGAME";
            var cancel=(Button)AccessTools.Field(typeof(DecisionPopup),"cancelButton").GetValue(__instance);
            cancel.gameObject.SetActive(true);
            var labels=__instance.gameObject.GetComponent<FixedPostgameLabels>() ?? __instance.gameObject.AddComponent<FixedPostgameLabels>();
            labels.Set(confirm,"ENTER POSTGAME",cancel,"CANCEL");
        }
    }
    [HarmonyPatch(typeof(ReputationBarTooltipTrigger),"GetPositiveHeader")]
    internal static class GoldReputationTooltip
    {
        static bool Prefix(ref string __result)
        {
            if(!GameIntegration.Active) return true;
            __result=$"{GameIntegration.State.Reputation:0.##}/{GameIntegration.State.ReputationTarget}";return false;
        }
    }
    [HarmonyPatch(typeof(ReputationBarTooltipTrigger),"GetDesc")]
    internal static class GoldReputationDescription
    {
        static bool Prefix(ReputationBarTooltipTrigger __instance,ref string __result)
        {
            if(!GameIntegration.Active || !(bool)AccessTools.Field(typeof(ReputationBarTooltipTrigger),"positive").GetValue(__instance)) return true;
            __result=$"Postgame reputation\n+{GameIntegration.G.ResolveService.GetDisplayableReputationChange()*60:0.00} per minute from resolve";return false;
        }
    }
    [HarmonyPatch(typeof(CornerstonesService),nameof(CornerstonesService.Pick))]
    internal static class SelectedCornerstoneMarker
    {
        static void Prefix(out int __state) { __state=GameIntegration.Active ? GameIntegration.G.CornerstonesService.GetCurrentPick()?.id ?? -1 : -1; }
        static void Postfix(int __state)
        {
            if(!GameIntegration.Active || __state<0) return;
            foreach(var pair in GameIntegration.State.MilestoneCornerstones.Where(p=>p.Value==__state))
                if(!GameIntegration.State.SelectedMilestones.Contains(pair.Key)) GameIntegration.State.SelectedMilestones.Add(pair.Key);
        }
    }
    [HarmonyPatch(typeof(ReputationRewardsService),"SetRewardAsPicked")]
    internal static class SelectedBlueprintMarker
    {
        static void Prefix(out bool __state) { __state=GameIntegration.Active && GameIntegration.G.StateService.ReputationRewards.currentPick?.isWild==true; }
        static void Postfix(bool __state)
        {
            if(!__state || !GameIntegration.Active) return;
            var state=GameIntegration.State;state.BlueprintSelections++;
            foreach(var pair in state.MilestoneBlueprints.Where(p=>p.Value<=state.BlueprintSelections))
                if(!state.SelectedMilestones.Contains(pair.Key))state.SelectedMilestones.Add(pair.Key);
        }
    }
    [HarmonyPatch(typeof(WildcardPopup),"Confirm")]
    internal static class SelectedWildcardMarker
    {
        static void Postfix()
        {
            if(!GameIntegration.Active) return;
            var state=GameIntegration.State;
            foreach(int id in state.PendingWildcardMilestones) if(!state.SelectedMilestones.Contains(id))state.SelectedMilestones.Add(id);
            state.PendingWildcardMilestones.Clear();
        }
    }
}
