using Eremite.Services;
using HarmonyLib;
namespace Reman.ExpandedPostgame
{
    // Extra choices have no annual reward table: native reroll/extend would use a missing table.
    internal static class OutpostChoices
    {
        internal static bool Current => GameIntegration.Ready && GameIntegration.State != null &&
            GameIntegration.G.CornerstonesService.GetCurrentPick() != null &&
            GameIntegration.State.OutpostChoiceIds.Contains(GameIntegration.G.CornerstonesService.GetCurrentPick().id);
    }
    [HarmonyPatch(typeof(CornerstonesService), "GetRerollsLeft")]
    internal static class OutpostRerollCount { static void Postfix(ref int __result) { if (OutpostChoices.Current) __result = 0; } }
    [HarmonyPatch(typeof(CornerstonesService), "CanExtend")]
    internal static class OutpostCanExtend { static void Postfix(ref bool __result) { if (OutpostChoices.Current) __result = false; } }
    [HarmonyPatch(typeof(CornerstonesService), "Reroll")]
    internal static class OutpostReroll { static bool Prefix() => !OutpostChoices.Current; }
    [HarmonyPatch(typeof(CornerstonesService), "Extend")]
    internal static class OutpostExtend { static bool Prefix() => !OutpostChoices.Current; }
}
