using System.Linq;
using Eremite.View.HUD;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal static class RenewableResourceFrame
    {
        private static Image style;
        internal static void Apply(RectTransform rect)
        {
            if(style==null)
                style=Resources.FindObjectsOfTypeAll<GoodsSetSlot>()
                    .Select(s=>AccessTools.Field(typeof(GoodsSetSlot),"lockedFrame").GetValue(s) as Image)
                    .FirstOrDefault(i=>i!=null&&i.sprite!=null);
            var frame=rect.gameObject.AddComponent<Image>();frame.raycastTarget=false;
            if(style!=null){frame.sprite=style.sprite;frame.type=style.type;frame.color=style.color;frame.material=style.material;frame.pixelsPerUnitMultiplier=style.pixelsPerUnitMultiplier;}
            else
            {
                frame.color=new Color(.035f,.045f,.025f);
                var outline=rect.gameObject.AddComponent<Outline>();outline.effectColor=new Color(.45f,.35f,.17f);outline.effectDistance=new Vector2(1,1);
            }
        }
    }
}
