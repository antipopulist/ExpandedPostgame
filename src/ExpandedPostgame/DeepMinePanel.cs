using System.Linq;
using Eremite.Buildings;
using Eremite.Buildings.UI;
using Eremite.View.HUD;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed class DeepMineRecipeSelector : MonoBehaviour
    {
        private RectTransform choice;
        private Image symbol;
        private Mine mine;
        internal void Show(Mine value,Button nativeToggle)
        {
            mine=value;bool deep=DeepMine.Is(mine);
            nativeToggle.gameObject.SetActive(!deep);
            if(!deep){if(choice!=null)choice.gameObject.SetActive(false);return;}
            if(choice==null)
            {
                var original=(RectTransform)nativeToggle.transform;
                choice=new GameObject("Deep Mine Resource",typeof(RectTransform),typeof(Image),typeof(Button)).GetComponent<RectTransform>();choice.SetParent(original.parent,false);
                choice.anchorMin=original.anchorMin;choice.anchorMax=original.anchorMax;choice.pivot=original.pivot;choice.anchoredPosition=original.anchoredPosition;choice.sizeDelta=new Vector2(40,40);
                choice.GetComponent<Image>().color=Color.clear;
                symbol=Image("Resource",choice,-20);symbol.preserveAspect=true;
                var arrows=Image("Change resource",choice,0);arrows.sprite=Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s=>s.name=="FRAME_Swap");arrows.preserveAspect=true;
                var button=choice.GetComponent<Button>();button.targetGraphic=arrows;
                var colors=button.colors;colors.highlightedColor=new Color(1,.88f,.55f);colors.pressedColor=new Color(.6f,.48f,.3f);colors.fadeDuration=.08f;button.colors=colors;
                button.onClick.AddListener(()=>DeepMine.Next(mine));
                choice.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>"Choose resource",()=>"Choose which resource to mine. Current jobs finish before switching.");
            }
            choice.gameObject.SetActive(true);symbol.sprite=mine.GetRecipeModel(DeepMine.Selected(mine)).producedGood.good.icon;
        }
        private static Image Image(string name,Transform parent,float inset)
        {
            var image=new GameObject(name,typeof(RectTransform),typeof(Image)).GetComponent<Image>();var rect=image.rectTransform;rect.SetParent(parent,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.sizeDelta=new Vector2(inset,inset);image.raycastTarget=false;return image;
        }
    }
    [HarmonyPatch(typeof(MineRecipeSlot),"SetUp",new[]{typeof(Mine),typeof(RecipeState)})]
    internal static class DeepMineRecipePresentation
    {
        private static void Postfix(MineRecipeSlot __instance,Mine mine,Button ___toggleButton,TMP_Text ___progressText,Slider ___progressBar)
        {
            var selector=__instance.GetComponent<DeepMineRecipeSelector>()??__instance.gameObject.AddComponent<DeepMineRecipeSelector>();
            selector.Show(mine,___toggleButton);
            if(DeepMine.Is(mine)){___progressBar.value=___progressBar.maxValue;___progressText.text="Unlimited";}
        }
    }
}
