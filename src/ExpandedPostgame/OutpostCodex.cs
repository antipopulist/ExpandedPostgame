using Eremite.Buildings;
using Eremite.Buildings.UI;
using Eremite.View.UI.Wiki;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace Reman.ExpandedPostgame
{
    // Own a separate copy of the native simple preview so visiting the Outpost
    // cannot hide fields in another building's Codex entry.
    internal sealed class OutpostCodexPreview : MonoBehaviour
    {
        internal SimplePreview Preview;
    }

    [HarmonyPatch(typeof(WikiBuildingsPanel), "ShowPreviewFor")]
    internal static class OutpostCodex
    {
        private static readonly System.Reflection.FieldInfo Description = AccessTools.Field(typeof(BuildingPreview), "descText");
        private static readonly System.Reflection.FieldInfo Specialization = AccessTools.Field(typeof(BuildingPreview), "specializationText");

        private static bool Prefix(WikiBuildingsPanel __instance, BuildingModel model,
            SimplePreview ___simplePreview, ref Component ___currentPreview)
        {
            if (model == null || model.Name != GameIntegration.OutpostName) return true;

            var owned = __instance.GetComponent<OutpostCodexPreview>();
            if (owned == null) owned = __instance.gameObject.AddComponent<OutpostCodexPreview>();
            if (owned.Preview == null)
            {
                owned.Preview = Object.Instantiate(___simplePreview, ___simplePreview.transform.parent, false);
                owned.Preview.name = "Citadel Outpost Codex Description";
                owned.Preview.gameObject.SetActive(false);
            }

            var preview = owned.Preview;
            preview.Show(model);
            ((TMP_Text)Description.GetValue(preview)).text = model.Description;
            ((Component)Specialization.GetValue(preview)).gameObject.SetActive(false);
            if (___currentPreview != null && ___currentPreview != preview)
                ___currentPreview.gameObject.SetActive(false);
            ___currentPreview = preview;
            preview.gameObject.SetActive(true);
            preview.UpdateLayouts();
            return false;
        }
    }
}
