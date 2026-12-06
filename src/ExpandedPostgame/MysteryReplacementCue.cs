using System.Linq;
using Eremite.Model;
using Eremite.View.HUD.SeasonConditions;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed class MysteryReplacementCue : MonoBehaviour
    {
        private float started;
        private Image arrow;
        internal static void Show(string modelName)
        {
            foreach(var old in Object.FindObjectsOfType<MysteryReplacementCue>())Object.Destroy(old.gameObject);
            var slot=Object.FindObjectsOfType<SeasonSimpleEffectSlot>().FirstOrDefault(s=>(AccessTools.Field(typeof(SeasonSimpleEffectSlot),"model").GetValue(s) as SimpleSeasonalEffectModel)?.Name==modelName);
            if(slot==null)return;
            var rect=PostgameHud.NewRect("New forest mystery",slot.transform);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);rect.pivot=new Vector2(.5f,1);
            rect.anchoredPosition=new Vector2(0,-6);rect.sizeDelta=new Vector2(24,28);
            var cue=rect.gameObject.AddComponent<MysteryReplacementCue>();
            cue.arrow=rect.gameObject.AddComponent<Image>();
            cue.arrow.sprite=Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s=>s.name=="Indicator Arrow Up");
            cue.arrow.preserveAspect=true;cue.arrow.raycastTarget=false;
            cue.started=Time.unscaledTime;cue.arrow.color=new Color(1,.85f,.3f,0);
        }
        private void Update()
        {
            float age=Time.unscaledTime-started;
            if(age>=5){Destroy(gameObject);return;}
            float alpha=Mathf.SmoothStep(0,1,Mathf.Min(age/.4f,(5-age)/.7f));
            arrow.color=new Color(1,.85f,.3f,alpha);
        }
    }
}
