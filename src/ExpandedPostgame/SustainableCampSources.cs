using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using Eremite.Buildings;
using Eremite.Model;
using Eremite.MapObjects.UI;
using Eremite.MapObjects.Tooltips;
using HarmonyLib;

namespace Reman.ExpandedPostgame
{
    // Filter a copy only when rendering UI. Node models, recipes and the shared matrix stay intact.
    [HarmonyPatch]
    internal static class SustainableCampSources
    {
        private static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(DepositPanel), "SetUpHuts");
            yield return AccessTools.Method(typeof(ResourceDepositTooltip), "CreateSourcesText");
        }
        private static List<GathererHutModel> VisibleSources(List<GathererHutModel> camps)
            =>camps.Where(camp=>!SustainableCamps.Kinds.Any(kind=>kind.Name==camp.Name)).ToList();
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var lookup=AccessTools.PropertyGetter(typeof(Dictionary<ResourceDepositModel,List<GathererHutModel>>), "Item");
            var filter=AccessTools.Method(typeof(SustainableCampSources),nameof(VisibleSources));
            foreach(var instruction in instructions)
            {
                yield return instruction;
                if(instruction.Calls(lookup))yield return new CodeInstruction(OpCodes.Call,filter);
            }
        }
    }
}
