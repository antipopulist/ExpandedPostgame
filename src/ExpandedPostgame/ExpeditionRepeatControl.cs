using Eremite.View.HUD;
using Eremite.Buildings.UI;
using HarmonyLib;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed partial class OutpostWindow
    {
        private BaseRecipeSlot repeatTemplate;
        private void AutoRepeatControl(bool prestige=false)
        {
            var row=PostgameHud.NewRect("Auto-repeat",body);PlaceRow(row,34);
            var hit=row.gameObject.AddComponent<Image>();hit.color=Color.clear;
            var toggle=row.gameObject.AddComponent<Toggle>();toggle.toggleTransition=Toggle.ToggleTransition.None;
            var box=PostgameHud.NewRect("Checkbox",row);box.anchorMin=box.anchorMax=new Vector2(0,.5f);box.pivot=new Vector2(0,.5f);box.sizeDelta=new Vector2(24,24);
            var background=box.gameObject.AddComponent<Image>();background.color=new Color(.05f,.08f,.04f);background.raycastTarget=false;
            var border=box.gameObject.AddComponent<Outline>();border.effectColor=new Color(.5f,.4f,.2f);border.effectDistance=new Vector2(1,1);
            var mark=PostgameHud.NewRect("Check",box);mark.anchorMin=Vector2.zero;mark.anchorMax=Vector2.one;mark.offsetMin=mark.offsetMax=Vector2.zero;
            if(repeatTemplate==null)repeatTemplate=Resources.FindObjectsOfTypeAll<BaseRecipeSlot>().FirstOrDefault();
            var template=repeatTemplate;
            var nativeMark=template==null?null:AccessTools.Field(typeof(BaseRecipeSlot),"toggleCheckmark").GetValue(template) as GameObject;
            var nativeImage=nativeMark==null?null:nativeMark.GetComponentInChildren<Image>(true);
            if(nativeImage!=null&&nativeImage.sprite!=null)
            {
                var check=mark.gameObject.AddComponent<Image>();check.sprite=nativeImage.sprite;check.preserveAspect=true;check.raycastTarget=false;toggle.graphic=check;
            }
            else
            {
                var check=Text(mark,"\u2713",23);check.color=new Color(.1f,.75f,1);check.alignment=TextAlignmentOptions.Center;check.raycastTarget=false;toggle.graphic=check;
            }
            toggle.targetGraphic=background;
            var label=PostgameHud.NewRect("Label",row);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=new Vector2(34,0);label.offsetMax=Vector2.zero;
            Text(label,"Auto-repeat",18).raycastTarget=false;
            System.Func<bool> enabled=()=>prestige?State.AutoRepeatPrestigeExpeditions:State.AutoRepeatExpeditions;
            System.Func<bool> available=()=>prestige?PrestigeExpeditions.Available:Progression.ExpeditionAvailable;
            toggle.SetIsOnWithoutNotify(enabled());
            toggle.onValueChanged.AddListener(value=>{if(prestige)State.AutoRepeatPrestigeExpeditions=value;else State.AutoRepeatExpeditions=value;});
            row.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>"Auto-repeat",()=>"Launch another expedition when one returns. Stops when supplies or eligible targets run out.");
            refresh.Add(()=>{toggle.SetIsOnWithoutNotify(enabled());toggle.interactable=enabled()||(Operational&&available());});
        }
    }
}
