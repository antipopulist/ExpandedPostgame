using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Eremite.Buildings;
using Eremite.Buildings.UI;
using Eremite.Model;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    // Lives in the selected institution's native panel; no separate canvas or input blocker.
    internal sealed partial class OutpostWindow : MonoBehaviour
    {
        internal static OutpostWindow Instance;
        private RectTransform root, body, nav, hostRect;
        private Vector2 oldHostSize, oldAnchorMin, oldAnchorMax, oldPivot, oldPosition;
        private float rowY, panelHeaderHeight;
        private Image sectionStyle;
        private readonly List<Behaviour> layoutDrivers = new List<Behaviour>();
        private InstitutionPanel panel;
        private Institution building;
        private Image buttonStyle, backgroundStyle, squareStyle, choiceStyle;

        private InstitutionPanel styledPanel;
        private Image tabStyle;
        private bool expeditionUnlocked;
        private TMP_Text fontStyle;
        private readonly List<KeyValuePair<GameObject,bool>> hidden = new List<KeyValuePair<GameObject,bool>>();
        private readonly List<Action> refresh = new List<Action>();
        private readonly List<Button> tabs = new List<Button>();
        private float nextRefresh;
        private int page;

        private static readonly Color Gold = new Color(1,.81f,.43f);
        private PostgameState State => GameIntegration.State;
        private bool Operational => GameIntegration.HasOutpost && building != null && building.IsFinished() && !building.state.isSleeping;
        private void Awake() { Instance=this; }

        internal void Restore()
        {
            foreach(var entry in hidden) if(entry.Key!=null) entry.Key.SetActive(entry.Value);
            hidden.Clear(); refresh.Clear(); tabs.Clear();
            foreach(var driver in layoutDrivers) if(driver!=null) driver.enabled=true;
            layoutDrivers.Clear();
            if(hostRect!=null) { hostRect.anchorMin=oldAnchorMin; hostRect.anchorMax=oldAnchorMax; hostRect.pivot=oldPivot; hostRect.sizeDelta=oldHostSize; hostRect.anchoredPosition=oldPosition; }
            if(nav!=null) { nav.gameObject.SetActive(false); Destroy(nav.gameObject); }
            nav=null;
            if(root!=null) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
            root=null; body=null; building=null; hostRect=null;
        }

        internal void Show(InstitutionPanel native, Institution selected)
        {
            Restore(); panel=native; building=selected;
            // Keep native title, description, move/sleep controls, construction and close behavior.
            if(!selected.IsFinished())
            {
                // Retain vanilla construction progress, materials and priority controls,
                // but omit institution sections that do not belong to this building.
                var content=(GameObject)AccessTools.Field(typeof(PreviewPanel),"content").GetValue(native);
                foreach(var name in new[]{"RecipesPanel","ActiveEffectsPanel","IngredientsStoragePanel","TabsPanel"})
                    Hide(content.transform.Find(name));
                return;
            }
            var host=(GameObject)AccessTools.Field(typeof(PreviewPanel),"content").GetValue(native);
            if(styledPanel!=native || fontStyle==null || buttonStyle==null || tabStyle==null)
            {
            fontStyle=native.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t=>t.font!=null);
            buttonStyle=native.GetComponentsInChildren<Button>(true).Select(b=>b.targetGraphic as Image).FirstOrDefault(i=>i!=null && i.sprite!=null && (i.type==Image.Type.Sliced || i.sprite.border.sqrMagnitude>0));
            var upgrades=Resources.FindObjectsOfTypeAll<BuildingUpgradesPanel>().FirstOrDefault();
            var upgradeButton=upgrades==null?null:AccessTools.Field(typeof(BuildingUpgradesPanel),"upgradeButton").GetValue(upgrades) as Button;
            if(upgradeButton!=null)buttonStyle=upgradeButton.targetGraphic as Image;
            var storage=(Component)AccessTools.Field(typeof(InstitutionPanel),"storagePanel").GetValue(native);
            backgroundStyle=storage.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i.sprite!=null && i.type==Image.Type.Sliced);
            var slot=native.GetComponentsInChildren<Eremite.View.HUD.GoodsSetSlot>(true).FirstOrDefault();
            squareStyle=slot==null ? null : (Image)AccessTools.Field(typeof(Eremite.View.HUD.GoodsSetSlot),"lockedFrame").GetValue(slot);
            choiceStyle=slot==null ? null : (Image)AccessTools.Field(typeof(Eremite.View.HUD.GoodsSetSlot),"activeFrame").GetValue(slot);
            var nativeTabs=(Component)AccessTools.Field(typeof(InstitutionPanel),"tabsPanel").GetValue(native);
            tabStyle=nativeTabs.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i.sprite!=null && (i.type==Image.Type.Sliced || i.sprite.border.sqrMagnitude>0));
                styledPanel=native;
            }
            var tabImage=tabStyle;
            hostRect=(RectTransform)host.transform; oldHostSize=hostRect.sizeDelta;
            oldAnchorMin=hostRect.anchorMin;oldAnchorMax=hostRect.anchorMax;oldPivot=hostRect.pivot;oldPosition=hostRect.anchoredPosition;
            var main=host.transform.Find("MainPanel") as RectTransform;
            if(main==null) throw new InvalidOperationException("Native building header missing.");
            // The native content uses its own resizing components, not a Unity vertical layout.
            // Hide all service-only sections and explicitly size this building's replacement body.
            foreach(Transform child in host.transform) if(child!=main && !child.name.StartsWith("BG_") && !child.name.ToLowerInvariant().Contains("background") && !child.name.ToLowerInvariant().Contains("border") && !child.name.ToLowerInvariant().Contains("frame")) Hide(child);
            foreach(var driver in host.GetComponents<Behaviour>())
                if(driver.enabled && (driver is LayoutGroup || driver is ContentSizeFitter || driver.GetType().Name.Contains("Resizer")))
                { driver.enabled=false; layoutDrivers.Add(driver); }
            float headerHeight=Math.Max(150,main.rect.height);panelHeaderHeight=headerHeight;
            sectionStyle=host.transform.Find("RecipesPanel/Header")?.GetComponentInChildren<Image>(true);
            // Keep native horizontal geometry; only detach vertical stretching for page sizing.
            hostRect.anchorMin=new Vector2(oldAnchorMin.x,1);hostRect.anchorMax=new Vector2(oldAnchorMax.x,1);hostRect.pivot=new Vector2(oldPivot.x,1);
            hostRect.anchoredPosition=new Vector2(oldPosition.x,0);
            hostRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,headerHeight+440);
            Plugin.Instance.Log("Outpost panel opened with fixed content height " + hostRect.rect.height);
            root=PostgameHud.NewRect("Citadel Outpost pages",host.transform);
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            root.anchorMin=new Vector2(0,1);root.anchorMax=Vector2.one;root.pivot=new Vector2(.5f,1);
            root.offsetMin=new Vector2(16,-headerHeight-428);root.offsetMax=new Vector2(-16,-headerHeight-8);
            body=PostgameHud.NewRect("Page content",root);
            body.anchorMin=Vector2.zero;body.anchorMax=Vector2.one;body.offsetMin=new Vector2(10,8);body.offsetMax=new Vector2(-10,-8);
            nav=PostgameHud.NewRect("Outpost icon tabs",host.transform);
            nav.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
            nav.anchorMin=new Vector2(0,1);nav.anchorMax=Vector2.one;nav.pivot=new Vector2(.5f,0);
            nav.sizeDelta=new Vector2(-24,55);nav.anchoredPosition=new Vector2(0,0);
            var names=new[]{"Hostility","Expeditions","Rewards","Trade","Departure"};
            var icons=new[]{"Wood","Simple Tools","Amber","Pack of Trade Goods","Planks"};
            for(int i=0;i<names.Length;i++)
            {
                int index=i;
                var button=MakeButton(nav,"",()=>{if(page!=index){OutpostActions.PlayTabSound();OpenPage(index);}});tabs.Add(button);
                var rect=(RectTransform)button.transform;
                rect.anchorMin=new Vector2(i/(float)names.Length,0);rect.anchorMax=new Vector2((i+1)/(float)names.Length,1);
                rect.offsetMin=new Vector2(2,0);rect.offsetMax=new Vector2(-2,0);
                if(tabImage!=null) CopyStyle(tabImage,button.GetComponent<Image>());
                var icon=PostgameHud.NewRect(names[i],rect);icon.anchorMin=icon.anchorMax=new Vector2(.5f,.5f);icon.sizeDelta=i==0?new Vector2(36,36):new Vector2(27,27);
                var graphic=icon.gameObject.AddComponent<Image>();graphic.sprite=i==0?HostilityTabIcon():i==1?UiIcon("Icon_Spec_Forest_64x64","Wood"):i==4?UiIcon("FRAME_Swap","Planks"):GameIntegration.Good(icons[i]).icon;graphic.preserveAspect=true;graphic.raycastTarget=false;
                var tip=button.gameObject.AddComponent<Eremite.View.HUD.SimpleTooltipRemoteTrigger>();string title=names[i];tip.SetUp(()=>title);
            }

            OpenPage(page);
        }

        private void Hide(Component component)
        {
            if(component==null) return;
            hidden.Add(new KeyValuePair<GameObject,bool>(component.gameObject,component.gameObject.activeSelf));
            component.gameObject.SetActive(false);
        }
        private int optionsRevision=-1;
        private void Update()
        {
            if(root==null)
            {
                // The native panel does not call Show again after construction finishes.
                if(building!=null && panel!=null && GameIntegration.Active &&
                    BuildingPanel.currentBuilding==building && building.IsFinished())
                    Show(panel,building);
                return;
            }
            for(int i=0;i<tabs.Count;i++)
            {
                var rect=(RectTransform)tabs[i].transform;
                // Raise only the top edge: the tab's base stays attached to the panel.
                var top=rect.offsetMax;top.y=Mathf.Lerp(top.y,i==page?8f:0f,1-Mathf.Exp(-18f*Time.unscaledDeltaTime));rect.offsetMax=top;
                var bottom=rect.offsetMin;bottom.y=0;rect.offsetMin=bottom;
            }
            bool visible=GameIntegration.Active && BuildingPanel.currentBuilding==building;
            root.gameObject.SetActive(visible); if(nav!=null) nav.gameObject.SetActive(visible);
            if(!visible || !root.gameObject.activeInHierarchy || Time.unscaledTime<nextRefresh) return;
            foreach(var entry in hidden) if(entry.Key!=null && entry.Key.activeSelf) entry.Key.SetActive(false);
            if(page==1 && expeditionUnlocked!=State.ExpeditionsUnlocked) { OpenPage(1); return; }
            if(optionsRevision!=Plugin.OptionsRevision){optionsRevision=Plugin.OptionsRevision;OpenPage(page);return;}
            nextRefresh=Time.unscaledTime+.2f;
            foreach(var callback in refresh) callback();
        }
        private void OpenPage(int index)
        {
            optionsRevision=Plugin.OptionsRevision;
            page=index; rowY=0; refresh.Clear(); GameIntegration.Message="";
            foreach(Transform child in body) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
            for(int i=0;i<tabs.Count;i++) tabs[i].GetComponent<Image>().color=i==page?Color.white:new Color(.7f,.7f,.7f);
            switch(page)
            {
                case 0:
                    BuildForest();
                    break;
                case 1:
                    BuildExpeditions();
                    break;
                case 2:
                    BuildRewardShop();
                    break;
                case 3:
                    BuildTradeCards();
                    break;
                case 4:
                    BuildDepartureCards();
                    break;
            }
            Label(()=>GameIntegration.Message??"",16,Gold,36);
            foreach(var callback in refresh) callback();
            ResizePage();
        }
        private void Stage(ShieldStage stage,Func<string> text,Func<bool> eligible,Action action)
            =>Action(()=>State.Stages.Contains(stage)?"Completed":text(),()=>Operational&&!State.Stages.Contains(stage)&&eligible(),action);
        private void Shop(string key,int price,string name,RewardKind? reward,EffectRarity rarity=EffectRarity.None)
            =>Action(()=>$"{name} choice — {OutpostActions.Price(key,price,key=="wildcard")} amber",()=>Operational,()=>OutpostActions.BuyChoice(key,price,reward,rarity));
        private void PlaceRow(RectTransform rect,float height)
        {
            rect.anchorMin=new Vector2(0,1);rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,1);
            rect.offsetMin=new Vector2(0,-rowY-height);rect.offsetMax=new Vector2(0,-rowY);
            rowY+=height+7;
        }
        private void Label(Func<string> value,int size=20,Color? color=null,float height=30)
        {
            var rect=PostgameHud.NewRect("Label",body);PlaceRow(rect,height);
            var text=Text(rect,value(),size);text.color=color??Color.white;refresh.Add(()=>text.text=value());
        }
        private void Action(Func<string> label,Func<bool> enabled,Action action)
        {
            var button=MakeButton(body,label(),action);
            var rect=(RectTransform)button.transform;PlaceRow(rect,48);
            rect.anchorMin=new Vector2(.17f,1);rect.anchorMax=new Vector2(.83f,1);
            button.GetComponent<Image>().color=Color.white;
            var colors=button.colors;
            colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.85f,.55f);
            colors.pressedColor=new Color(.63f,.48f,.3f);colors.selectedColor=Color.white;
            colors.disabledColor=new Color(.4f,.4f,.4f);colors.fadeDuration=0;
            button.colors=colors;button.transition=Selectable.Transition.ColorTint;
            button.interactable=enabled();button.gameObject.AddComponent<OutpostPressFeedback>();
            var text=button.GetComponentInChildren<TMP_Text>();refresh.Add(()=>{text.text=label();button.interactable=enabled();});
        }
        private Button MakeButton(Transform parent,string label,Action action)
        {
            var rect=PostgameHud.NewRect("Action",parent);
            var image=rect.gameObject.AddComponent<Image>();CopyStyle(buttonStyle,image);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;
            var textRect=PostgameHud.NewRect("Label",rect);textRect.anchorMin=Vector2.zero;textRect.anchorMax=Vector2.one;
            textRect.offsetMin=new Vector2(5,2);textRect.offsetMax=new Vector2(-5,-2);
            Text(textRect,label,18).alignment=TextAlignmentOptions.Center;
            button.onClick.AddListener(()=>{try{action();}catch(Exception e){Plugin.Instance.Error(e);GameIntegration.Message="Action failed; check the log.";}});
            return button;
        }
        private TMP_Text Text(RectTransform rect,string label,int size)
        {
            var text=rect.gameObject.AddComponent<TextMeshProUGUI>();
            if(fontStyle!=null){text.font=fontStyle.font;text.fontSharedMaterial=fontStyle.fontSharedMaterial;}
            text.text=label;text.fontSize=size;text.enableAutoSizing=false;text.raycastTarget=false;
            text.alignment=TextAlignmentOptions.MidlineLeft;return text;
        }
        private static void CopyStyle(Image source,Image target)
        {
            if(source!=null){target.sprite=source.sprite;target.type=source.type;target.color=source.color;target.pixelsPerUnitMultiplier=source.pixelsPerUnitMultiplier;}
            else target.color=new Color(.08f,.12f,.08f,.98f);
        }
        private void OnDestroy(){if(hostilityTabIcon!=null)Destroy(hostilityTabIcon);Restore();if(Instance==this)Instance=null;}
    }
}
