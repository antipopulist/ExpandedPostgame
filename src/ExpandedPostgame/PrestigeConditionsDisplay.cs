using System.Collections.Generic;
using Eremite.Model;
using Eremite.View.HUD;
using Eremite.View.HUD.Conditions;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    // Presentation only: do not alter shared effects or difficulty definitions.
    [HarmonyPatch(typeof(ConditionsHUD), "SetUpEffects")]
    internal static class PrestigeConditionsDisplay
    {
        private static void Postfix(List<EffectSlot> ___effectsSlots)
        {
            foreach(var slot in ___effectsSlots)
            {
                if(slot==null || !slot.gameObject.activeSelf)continue;
                var model=(EffectModel)AccessTools.Field(typeof(EffectSlot),"model").GetValue(slot);
                bool disabled=PrestigeExpeditions.IsDisabled(model);
                slot.SetDimmed(disabled);
                if(!disabled)continue;
                foreach(var name in new[]{"frame","glow"})
                {
                    var image=AccessTools.Field(typeof(EffectSlot),name).GetValue(slot) as Image;
                    if(image!=null)image.color=new Color(.45f,.45f,.45f,image.color.a);
                }
            }
        }
    }

    [HarmonyPatch(typeof(EffectTooltip),nameof(EffectTooltip.Show))]
    internal static class PrestigeConditionsTooltip
    {
        private static void Prefix(RectTransform target,EffectModel model,ref string footnote)
        {
            if(target==null || target.GetComponentInParent<ConditionsHUD>()==null || !PrestigeExpeditions.IsDisabled(model))return;
            var original=string.IsNullOrEmpty(footnote)?model.GetTooltipFootnote():footnote;
            footnote=(string.IsNullOrEmpty(original)?"":original+"\n\n")+"Disabled by expedition effect";
        }
    }
}
