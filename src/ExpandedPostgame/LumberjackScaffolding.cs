using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using Eremite.Buildings;
using Eremite.Buildings.Scaffoldings;
using HarmonyLib;
namespace Reman.ExpandedPostgame
{
    // Native tracing stops after 20 unit edges, truncating the grove's irregular perimeter.
    [HarmonyPatch(typeof(ScaffoldingConstructionAnimator),"Prepare")]
    internal static class LumberjackScaffoldingScope
    {
        [ThreadStatic] private static int limit;
        internal static int EdgeLimit()=>limit>0?limit:20;
        private static void Prefix(Building building,out int __state)
        {
            __state=limit;
            limit=building.ModelName==LumberjackHut.Name?Math.Max(20,4*building.BuildingModel.size.x*building.BuildingModel.size.y+1):20;
        }
        private static void Finalizer(int __state){limit=__state;}
    }
    [HarmonyPatch(typeof(BuildingEdgesCalculator),"Continiue")]
    internal static class LumberjackScaffoldingPerimeter
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            bool replaced=false;
            foreach(var instruction in instructions)
            {
                if(instruction.LoadsConstant(20))
                {
                    instruction.opcode=OpCodes.Call;
                    instruction.operand=AccessTools.Method(typeof(LumberjackScaffoldingScope),"EdgeLimit");
                    replaced=true;
                }
                yield return instruction;
            }
            if(!replaced)throw new InvalidOperationException("Native scaffolding edge limit was not found.");
        }
    }
}
