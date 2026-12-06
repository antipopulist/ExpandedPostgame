using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Services;
using Eremite.Model.Orders;
using Eremite.View;
using Eremite.View.HUD;
using Eremite.View.HUD.Orders;
using Eremite.View.Popups;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed class PostgameOrdersUi : MonoBehaviour
    {
        private OrdersPopup popup;
        private Button toggle;
        private TMP_Text text;
        private List<OrderSlot> slots;
        private readonly Dictionary<OrderSlot,Vector3> scales=new Dictionary<OrderSlot,Vector3>();
        internal bool ShowingPostgame;
        private int revision=-1;
        private bool wasActive;
        private RectTransform ordersTab;
        internal static T Field<T>(object owner,string name)=>(T)AccessTools.Field(owner.GetType(),name).GetValue(owner);
        internal void Bind(OrdersPopup owner)
        {
            popup=owner;slots=Field<List<OrderSlot>>(owner,"slots");
            var template=Field<Button>(Field<OrderActiveSlot>(slots[0],"active"),"completeButton");
            var content=Field<RectTransform>(owner,"content");
            toggle=Instantiate(template,content,false);toggle.name="Postgame orders switch";
            toggle.onClick=new Button.ButtonClickedEvent();toggle.onClick.AddListener(()=>{ShowingPostgame=!ShowingPostgame;GameIntegration.Call(popup,"SetUpSlots");});
            var rect=(RectTransform)toggle.transform;rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
            rect.sizeDelta=new Vector2(180,28);rect.anchoredPosition=new Vector2(30,-100);rect.localScale=Vector3.one;
            text=toggle.GetComponentInChildren<TMP_Text>(true);text.fontSize=18;text.text="Postgame orders";
            toggle.interactable=true;toggle.gameObject.SetActive(GameIntegration.Active);
            foreach(var slot in slots)scales[slot]=slot.transform.localScale;
        }
        internal bool Render()
        {
            if(!GameIntegration.Active||!ShowingPostgame)return false;
            PostgameOrders.Tick(0);
            for(int i=0;i<slots.Count;i++)
            {
                if(i<PostgameOrders.Views.Count)slots[i].SetUp(popup,PostgameOrders.Views[i]);
                else slots[i].gameObject.SetActive(false);
            }
            Field<Eremite.View.GridLayout>(popup,"layout").Rebuild(slots);
            return true;
        }
        internal void FinishLayout()
        {
            if(toggle==null)return;
            bool active=GameIntegration.Active;toggle.gameObject.SetActive(active);
            text.text=ShowingPostgame?"Vanilla orders":"Postgame orders";
            foreach(var slot in slots)
            {
                if(!scales.TryGetValue(slot,out var original))scales[slot]=original=slot.transform.localScale;
                slot.transform.localScale=original;
            }
            if(ShowingPostgame&&active)PostgameOrders.Sync();
            PlaceSwitch();
            toggle.transform.SetAsLastSibling();revision=PostgameOrders.Revision;wasActive=active;
        }
        private void PlaceSwitch()
        {
            if(ordersTab==null)
            {
                var candidates=popup.GetComponentsInChildren<SimpleOrdersPopupButton>(true);
                var tab=candidates.FirstOrDefault()??Resources.FindObjectsOfTypeAll<SimpleOrdersPopupButton>()
                    .Where(b=>b.gameObject.activeInHierarchy&&b.transform.root==popup.transform.root)
                    .OrderBy(b=>Vector3.Distance(b.transform.position,Field<RectTransform>(popup,"content").position)).FirstOrDefault();
                if(tab!=null)ordersTab=(RectTransform)Field<Button>(tab,"button").transform;
            }
            if(ordersTab==null)return;
            var rect=(RectTransform)toggle.transform;
            // Follow the real Orders tab, including its popup/canvas animation and scale.
            if(rect.parent!=ordersTab)rect.SetParent(ordersTab,false);
            rect.anchorMin=new Vector2(0,0);rect.anchorMax=new Vector2(1,0);rect.pivot=new Vector2(.5f,1);
            rect.sizeDelta=new Vector2(0,40);rect.anchoredPosition=new Vector2(0,0);rect.localScale=Vector3.one;
        }
        private void LateUpdate()
        {
            // The cloned native button localizes itself on Start; restore our label afterwards.
            if(text!=null)text.text=ShowingPostgame?"Vanilla orders":"Postgame orders";
        }
        private void OnDisable(){if(toggle!=null)toggle.gameObject.SetActive(false);}
        private void OnDestroy(){if(toggle!=null)Destroy(toggle.gameObject);}
        private void Update()
        {
            if(popup==null||toggle==null)return;
            bool visible=Field<RectTransform>(popup,"content").gameObject.activeInHierarchy;
            toggle.gameObject.SetActive(GameIntegration.Active&&visible);
            if(!visible)return;
            if(wasActive!=GameIntegration.Active||(ShowingPostgame&&revision!=PostgameOrders.Revision))GameIntegration.Call(popup,"SetUpSlots");
        }
    }
    [HarmonyPatch(typeof(OrdersPopup),"SetUpSlots")]
    internal static class CityOrdersPagePatch
    {
        private static bool Prefix(OrdersPopup __instance)
        {
            var ui=__instance.GetComponent<PostgameOrdersUi>();
            if(ui==null&&GameIntegration.Active){ui=__instance.gameObject.AddComponent<PostgameOrdersUi>();ui.Bind(__instance);}
            return ui==null||!ui.Render();
        }
        private static void Postfix(OrdersPopup __instance)=>__instance.GetComponent<PostgameOrdersUi>()?.FinishLayout();
    }
    [HarmonyPatch(typeof(OrderToPickSlot),"IsLocked")]
    internal static class CityOrderPickLockPatch
    {
        private static bool Prefix(OrderToPickSlot __instance,ref bool __result)
        {
            if(!PostgameOrders.Owns(PostgameOrdersUi.Field<OrderState>(__instance,"state")))return true;
            __result=false;return false;
        }
    }
    [HarmonyPatch(typeof(OrderActiveSlot),nameof(OrderActiveSlot.Show))]
    internal static class CityOrderTrackingPatch
    {
        private static void Postfix(OrderActiveSlot __instance,OrderState state)
            =>PostgameOrdersUi.Field<Toggle>(__instance,"trackToggle").gameObject.SetActive(true);
    }
    [HarmonyPatch(typeof(OrdersService),nameof(OrdersService.IsAnyOrderUnseen))]
    internal static class CityOrderNoticePatch
    {
        private static void Postfix(ref bool __result)
        {if(GameIntegration.Active)__result|=PostgameOrders.Views.Any(o=>o.started&&!o.seen);}
    }

    [HarmonyPatch(typeof(OrdersPopup),"Show",new[]{typeof(bool)})]
    internal static class OpenNewCityOrdersPatch
    {
        private static void Prefix(OrdersPopup __instance)
        {
            if(!GameIntegration.Active)return;
            PostgameOrders.Tick(0);
            if(!PostgameOrders.HasNewOrders)return;
            var ui=__instance.GetComponent<PostgameOrdersUi>();
            if(ui==null){ui=__instance.gameObject.AddComponent<PostgameOrdersUi>();ui.Bind(__instance);}
            ui.ShowingPostgame=true;
        }
    }
    [HarmonyPatch(typeof(OrderPickPopup),"PickFirst")]
    internal static class SingleCityOrderChoicePatch
    {
        private static bool Prefix(OrderPickPopup __instance,OrderState order)
        {
            if(!PostgameOrders.Owns(order))return true;
            GameIntegration.Call(__instance,"Show",order);return false;
        }
    }
    [HarmonyPatch(typeof(OrdersPopupButton),"SelfUpdate")]
    internal static class CityOrderLightPatch
    {
        private static void Postfix(OrdersPopupButton __instance)
        {if(GameIntegration.Active)GameIntegration.Call(__instance,"UpdateAnimator");}
    }

    [HarmonyPatch(typeof(OrdersHUD),"SetUpSlots")]
    internal static class CityOrdersHudPatch
    {
        private static void Prefix(ref List<OrderState> orders)
        {
            if(GameIntegration.Active)orders=orders.Concat(PostgameOrders.Views).Distinct().ToList();
        }
    }
    [HarmonyPatch(typeof(OrdersService),nameof(OrdersService.SwitchOrderTracking))]
    internal static class CityOrdersTrackSavePatch
    {
        private static void Prefix(OrderState state,bool shouldTrack)
        {
            int index=PostgameOrders.Views.IndexOf(state);
            if(index>=0)PostgameOrders.State.Orders[index].Tracked=shouldTrack;
        }
    }

}
