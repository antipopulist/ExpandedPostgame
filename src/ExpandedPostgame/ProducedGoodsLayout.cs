using System.Collections.Generic;
using System.Linq;
using Eremite.Buildings;
using Eremite.Buildings.UI;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    // Keep native storage slots (counts, delivery controls and tooltips); only change their arrangement.
    internal sealed class ProducedGoodsLayout : MonoBehaviour
    {
        private RectTransform panel,row;
        private HorizontalLayoutGroup nativeLayout;
        private float originalHeight,originalRowHeight;
        private Vector2 originalRowMin,originalRowMax,originalRowPivot,originalRowPosition;
        private bool originalEnabled,wrapping;
        private int lastCount=-1;private float lastWidth=-1;
        internal void Configure(bool useWrap,List<BuildingStorageProductSlot> slots)
        {
            if(panel==null&&slots.Count>0)
            {
                panel=(RectTransform)transform;row=(RectTransform)slots[0].transform.parent;
                nativeLayout=row.GetComponent<HorizontalLayoutGroup>();
                originalHeight=panel.sizeDelta.y;originalRowHeight=row.sizeDelta.y;
                originalRowMin=row.anchorMin;originalRowMax=row.anchorMax;originalRowPivot=row.pivot;originalRowPosition=row.anchoredPosition;
                originalEnabled=nativeLayout!=null&&nativeLayout.enabled;
            }
            if(panel==null)return;
            wrapping=useWrap;lastCount=-1;
            if(nativeLayout!=null)nativeLayout.enabled=useWrap?false:originalEnabled;
            if(!useWrap)
            {
                panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,originalHeight);
                row.anchorMin=originalRowMin;row.anchorMax=originalRowMax;row.pivot=originalRowPivot;row.anchoredPosition=originalRowPosition;
                row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,originalRowHeight);
                LayoutRebuilder.MarkLayoutForRebuild(panel);
            }
            else Refresh(slots);
        }
        internal void Refresh(List<BuildingStorageProductSlot> slots)
        {
            if(!wrapping||panel==null)return;
            int count=slots.Count(s=>s.gameObject.activeSelf);float width=panel.rect.width;
            if(count==lastCount&&Mathf.Abs(width-lastWidth)<.5f)return;
            lastCount=count;lastWidth=width;
            // Native icon is 40x40. Its frame reaches 4px left and the storage-bar frame
            // reaches about 14px right, so reserve a full 64px pitch rather than stretching the icon.
            const float cellWidth=40,cellHeight=40,gap=24,rowGap=14;
            const float visualWidth=58,visualCenterOffset=5;
            int columns=Mathf.Max(1,Mathf.FloorToInt((width-40-visualWidth)/(cellWidth+gap)+1));
            int rows=Mathf.Max(1,Mathf.CeilToInt((float)count/columns));
            float height=cellHeight+(rows-1)*(cellHeight+rowGap);
            panel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,originalHeight+(rows-1)*(cellHeight+rowGap));
            // The native single-row slot container has an offset/top pivot. Reusing it lets
            // added rows grow down past the frame. Center the whole grid in the padded Content area.
            row.anchorMin=new Vector2(0,.5f);row.anchorMax=new Vector2(1,.5f);
            row.pivot=new Vector2(.5f,.5f);row.anchoredPosition=Vector2.zero;
            row.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,height);
            int index=0;
            foreach(var slot in slots.Where(s=>s.gameObject.activeSelf))
            {
                int r=index/columns,c=index%columns,n=Mathf.Min(columns,count-r*columns);
                var rect=(RectTransform)slot.transform;
                rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(.5f,.5f);
                rect.sizeDelta=new Vector2(cellWidth,cellHeight);
                rect.anchoredPosition=new Vector2((c-(n-1)*.5f)*(cellWidth+gap)-visualCenterOffset,((rows-1)*.5f-r)*(cellHeight+rowGap));
                index++;
            }
            LayoutRebuilder.MarkLayoutForRebuild(panel);
            if(panel.parent is RectTransform parent)LayoutRebuilder.MarkLayoutForRebuild(parent);
        }
    }
    [HarmonyPatch(typeof(BuildingStoragePanel),"SetUp")]
    internal static class ConfigureProducedGoodsLayout
    {
        private static void Postfix(BuildingStoragePanel __instance,BuildingStorage storage,List<BuildingStorageProductSlot> ___slots)
        {
            bool renewable=SustainableCamps.Is(storage.Owner)||LumberjackHut.Is(storage.Owner)||DeepMine.Is(storage.Owner);
            var layout=__instance.GetComponent<ProducedGoodsLayout>();
            if(layout==null&&!renewable)return;
            if(layout==null)layout=__instance.gameObject.AddComponent<ProducedGoodsLayout>();
            layout.Configure(renewable,___slots);
        }
    }
    [HarmonyPatch(typeof(BuildingStoragePanel),"UpdateSlots")]
    internal static class RefreshProducedGoodsLayout
    {
        private static void Postfix(BuildingStoragePanel __instance,List<BuildingStorageProductSlot> ___slots){__instance.GetComponent<ProducedGoodsLayout>()?.Refresh(___slots);}
    }
}
