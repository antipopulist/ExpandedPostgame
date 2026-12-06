using System.Linq;
using Eremite.Buildings;
using Eremite.View.HUD.Hostility;
using HarmonyLib;
using TMPro;
using UnityEngine;
namespace Reman.ExpandedPostgame
{
    [HarmonyPatch(typeof(Relic),"Resolve")]
    internal static class UpdateCalmingOnResolution
    {
        private static void Postfix(){if(GameIntegration.Active)OutpostActions.Refresh();}
    }
    [HarmonyPatch(typeof(HostilityTooltip),"SetUpSlots")]
    internal static class CalmingTooltipRow
    {
        private static void Postfix(HostilityTooltip __instance)
        {
            var slots=(System.Collections.Generic.List<HostilitySourceSlot>)AccessTools.Field(typeof(HostilityTooltip),"slots").GetValue(__instance);
            if(slots.Count==0)return;
            var parent=slots[0].transform.parent;
            var existing=parent.Find("Calming the Forest row");
            bool active=GameIntegration.Active;
            if(!active){if(existing!=null)existing.gameObject.SetActive(false);return;}
            var row=existing!=null?existing.GetComponent<HostilitySourceSlot>():Object.Instantiate(slots[0],parent,false);
            row.name="Calming the Forest row";row.gameObject.SetActive(true);row.transform.SetAsLastSibling();
            var label=(TMP_Text)AccessTools.Field(typeof(HostilitySourceSlot),"label").GetValue(row);
            var count=(TMP_Text)AccessTools.Field(typeof(HostilitySourceSlot),"counter").GetValue(row);
            label.text=$"Calming the Forest ({OutpostActions.Reduction:P0})";
            count.text="−"+OutpostActions.CalmingPoints;
            count.color=(Color)AccessTools.Field(typeof(HostilitySourceSlot),"positiveColor").GetValue(slots[0]);
            AccessTools.Method(typeof(HostilityTooltip),"SetUpHeight").Invoke(__instance,new object[]{slots.Count(s=>s.gameObject.activeSelf)+1});
        }
    }
}
