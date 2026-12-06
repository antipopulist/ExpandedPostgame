using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Buildings;
using Eremite.Buildings.UI;
using Eremite.Model;
using Eremite.View;
using Eremite.View.UI;
using Eremite.View.HUD;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed class SustainableCampPanel : MonoBehaviour
    {
        private RectTransform root,outputs;
        private TMP_Text treeName,timeText;
        private GameObject arrows;
        private Image treeImage;
        private Sprite normalTreeSprite,normalArrowSprite,grayTreeSprite,grayArrowSprite;
        private CanvasGroup oneTreeNotice;
        private float noticeStarted;
        private ActivationLock recipeLock;
        private Button treeButton;
        private GathererHut camp;
        private string shownTree;
        private float nextRefresh;
        private TMP_FontAsset font;
        private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=min;rect.anchorMax=max;rect.pivot=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        private TMP_Text Text(string name,Transform parent,string text,Vector2 min,Vector2 max,Vector2 position,Vector2 size,float fontSize,TextAlignmentOptions alignment)
        {
            var label=Rect(name,parent,min,max,position,size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=font;label.fontSize=fontSize;label.text=text;label.color=new Color(.85f,.85f,.8f);label.alignment=alignment;
            label.textWrappingMode=TextWrappingModes.NoWrap;label.overflowMode=TextOverflowModes.Ellipsis;label.raycastTarget=false;return label;
        }
        private static Image Icon(string name,Transform parent,Sprite sprite,Vector2 position,Vector2 size)
        {
            var image=Rect(name,parent,Vector2.zero,Vector2.one,position,size).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private static void Feedback(Button button)
        {
            var colors=button.colors;colors.normalColor=Color.white;colors.highlightedColor=new Color(1,.88f,.55f);colors.pressedColor=new Color(.6f,.48f,.3f);colors.disabledColor=Color.white;colors.fadeDuration=.08f;button.colors=colors;
        }
        internal void Show(GathererHut value,Transform settings)
        {
            HideNotice();
            camp=value;bool hut=SustainableCamps.Is(camp);
            // Keep a separate owner lock: returning to the native main tab must not reveal these controls.
            settings.GetComponent<ActivationLock>().SwitchLock(this,hut);
            if(!hut){if(recipeLock!=null)recipeLock.SwitchLock(this,true);return;}
            if(root==null)Build(settings);
            recipeLock.SwitchLock(this,false);shownTree=null;nextRefresh=0;Refresh();
            GetComponent<GathererHutPanel>().UpdateLayouts();
        }
        private void Build(Transform settings)
        {
            var template=Resources.FindObjectsOfTypeAll<GathererHutRecipeSlot>().FirstOrDefault();
            var name=template==null?null:(TMP_Text)AccessTools.Field(typeof(BaseRecipeSlot),"nameText").GetValue(template);
            font=name!=null?name.font:GetComponentInChildren<TMP_Text>(true).font;
            // GathererHutPanel's native VerticalLayoutGroup does not control child widths.
            // Its panels have an explicit 460-unit width, not stretch anchors plus a preferred width.
            var settingsRect=(RectTransform)settings;
            float width=settingsRect.rect.width>0?settingsRect.rect.width:460f;
            root=Rect("Sustainable Recipes",settings.parent,Vector2.zero,Vector2.zero,Vector2.zero,new Vector2(width,204));root.pivot=new Vector2(.5f,1);
            root.SetSiblingIndex(settings.GetSiblingIndex()+1);
            recipeLock=root.gameObject.AddComponent<ActivationLock>();
            var settingsLock=settings.GetComponent<ActivationLock>();
            var tabsPanel=GetComponentInChildren<AnimatedTabsPanel>(true);
            var current=(AnimatedTab)AccessTools.Field(typeof(AnimatedTabsPanel),"current").GetValue(tabsPanel);
            foreach(var tab in tabsPanel.GetComponentsInChildren<AnimatedTab>(true))
            {
                var field=AccessTools.Field(typeof(AnimatedTab),"toEnable");
                var targets=(ActivationLock[])field.GetValue(tab);
                if(!targets.Contains(settingsLock))continue;
                field.SetValue(tab,targets.Concat(new[]{recipeLock}).ToArray());
                recipeLock.SwitchLock(tab,tab!=current);
            }
            var layout=root.gameObject.AddComponent<LayoutElement>();layout.minWidth=width;layout.preferredWidth=width;layout.flexibleWidth=0;layout.minHeight=204;layout.preferredHeight=204;
            Text("Recipe",root,"Gather resources",new Vector2(0,1),new Vector2(1,1),new Vector2(-28,-23),new Vector2(-88,28),20,TextAlignmentOptions.Left);
            timeText=Text("Time",root,"",new Vector2(1,1),new Vector2(1,1),new Vector2(-38,-23),new Vector2(65,25),16,TextAlignmentOptions.Right);
            var choice=Rect("Tree choice",root,new Vector2(0,1),new Vector2(0,1),new Vector2(36,-80),new Vector2(52,52));
            var hitArea=choice.gameObject.AddComponent<Image>();hitArea.color=Color.clear;
            var treeSprite=Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s=>s.name=="Icon_Spec_Forest_64x64")??GameIntegration.Good("Wood").icon;
            var image=Icon("Tree symbol",choice,treeSprite,Vector2.zero,new Vector2(-24,-24));
            treeImage=image;normalTreeSprite=treeSprite;grayTreeSprite=GraySprite(treeSprite);
            treeButton=choice.gameObject.AddComponent<Button>();treeButton.targetGraphic=image;Feedback(treeButton);
            var arrowSprite=Resources.FindObjectsOfTypeAll<Sprite>().FirstOrDefault(s=>s.name=="FRAME_Swap");arrows=Icon("Change tree",choice,arrowSprite,Vector2.zero,Vector2.zero).gameObject;
            normalArrowSprite=arrowSprite;grayArrowSprite=GraySprite(arrowSprite);
            treeButton.onClick.AddListener(()=>
            {
                if(SustainableCamps.Nodes(camp).Length==1){ShowNotice();return;}
                HideNotice();SustainableCamps.Next(camp);shownTree=null;nextRefresh=0;Refresh();
            });
            choice.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>SustainableCamps.Selected(camp)?.displayName.Text??"Tree",()=>"Choose which node to gather. Current jobs finish before switching.");
            treeName=Text("Tree",root,"",new Vector2(0,1),new Vector2(1,1),new Vector2(34,-80),new Vector2(-92,32),18,TextAlignmentOptions.Left);
            outputs=Rect("Tree outputs",root,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-151),new Vector2(-20,60));
            var line=Rect("Divider",root,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-48),new Vector2(-20,1)).gameObject.AddComponent<Image>();line.color=new Color(.45f,.35f,.17f);line.raycastTarget=false;
        }
        private static Sprite GraySprite(Sprite source)
        {
            if(source==null)return null;
            var previous=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(source.texture.width,source.texture.height,0,RenderTextureFormat.ARGB32);
            try
            {
                Graphics.Blit(source.texture,rt);RenderTexture.active=rt;var rect=source.textureRect;
                var texture=new Texture2D((int)rect.width,(int)rect.height,TextureFormat.RGBA32,false);
                texture.ReadPixels(rect,0,0);var pixels=texture.GetPixels();
                for(int i=0;i<pixels.Length;i++){float gray=pixels[i].grayscale;pixels[i]=new Color(gray,gray,gray,pixels[i].a);}
                texture.SetPixels(pixels);texture.Apply();
                return Sprite.Create(texture,new Rect(0,0,texture.width,texture.height),new Vector2(.5f,.5f),source.pixelsPerUnit);
            }
            finally{RenderTexture.active=previous;RenderTexture.ReleaseTemporary(rt);}
        }
        private void ShowNotice()
        {
            if(oneTreeNotice==null)
            {
                var rect=Rect("Single tree notice",root,new Vector2(0,1),new Vector2(1,1),new Vector2(0,-113),new Vector2(-20,36));
                var background=rect.gameObject.AddComponent<Image>();background.color=new Color(.035f,.065f,.025f,.97f);background.raycastTarget=false;
                var border=rect.gameObject.AddComponent<Outline>();border.effectColor=new Color(.45f,.35f,.17f);border.effectDistance=new Vector2(1,1);
                oneTreeNotice=rect.gameObject.AddComponent<CanvasGroup>();oneTreeNotice.blocksRaycasts=false;oneTreeNotice.interactable=false;
                Text("Message",rect,"Only one node type in this biome!",Vector2.zero,Vector2.one,Vector2.zero,new Vector2(-12,-4),18,TextAlignmentOptions.Center);
            }
            oneTreeNotice.transform.SetAsLastSibling();oneTreeNotice.gameObject.SetActive(true);oneTreeNotice.alpha=0;noticeStarted=Time.unscaledTime;
        }
        private void HideNotice(){if(oneTreeNotice!=null)oneTreeNotice.gameObject.SetActive(false);}
        private void OnDisable(){HideNotice();}
        private void Update()
        {
            if(oneTreeNotice==null||!oneTreeNotice.gameObject.activeSelf)return;
            float elapsed=Time.unscaledTime-noticeStarted;
            if(root==null||!root.gameObject.activeInHierarchy||elapsed>=4f){HideNotice();return;}
            oneTreeNotice.alpha=Mathf.Min(Mathf.Clamp01(elapsed/.15f),Mathf.Clamp01((4f-elapsed)/.6f));
        }
        internal void Refresh()
        {
            if(root==null||!root.gameObject.activeInHierarchy||camp==null||Time.unscaledTime<nextRefresh)return;nextRefresh=Time.unscaledTime+.2f;
            var tree=SustainableCamps.Selected(camp);if(tree==null){treeName.text="No eligible nodes in this biome";treeButton.interactable=false;return;}
            var recipe=SustainableCamps.Recipe(camp,tree);
            float seconds=GameIntegration.G.EffectsService.GetBuildingProductionTime(camp,recipe,recipe.productionTime);
            timeText.text=TimeSpan.FromSeconds(seconds).ToString("mm\\:ss");
            if(shownTree==tree.Name)return;shownTree=tree.Name;treeName.text=tree.displayName.Text;
            bool single=SustainableCamps.Nodes(camp).Length==1;
            // Remain clickable so a single-tree biome can explain why switching is unavailable.
            treeButton.interactable=true;arrows.SetActive(true);
            treeImage.sprite=tree.Icon;treeImage.color=single?new Color(.4f,.4f,.4f):Color.white;
            var arrowImage=arrows.GetComponent<Image>();arrowImage.sprite=single?grayArrowSprite:normalArrowSprite;
            var colors=treeButton.colors;
            colors.normalColor=single?new Color(.55f,.55f,.55f):Color.white;
            colors.highlightedColor=single?new Color(.65f,.65f,.65f):new Color(1,.88f,.55f);
            colors.pressedColor=single?new Color(.4f,.4f,.4f):new Color(.6f,.48f,.3f);
            treeButton.colors=colors;arrowImage.color=single?new Color(.55f,.55f,.55f):Color.white;
            foreach(Transform child in outputs){child.gameObject.SetActive(false);Destroy(child.gameObject);}
            var goods=new List<GoodRefChance>{new GoodRefChance{good=tree.production.good,amount=tree.production.amount,chance=1}};goods.AddRange(tree.extraProduction);
            for(int i=0;i<goods.Count;i++)
            {
                var good=goods[i];float spacing=Mathf.Min(54f,Mathf.Max(1,outputs.rect.width)/goods.Count);
                float x=(i-(goods.Count-1)*.5f)*spacing;
                var cell=Rect("Output",outputs,new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(x,0),new Vector2(spacing,60));
                var frameRect=Rect("Resource frame",cell,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(0,-22),new Vector2(44,44));
                RenewableResourceFrame.Apply(frameRect);
                var iconRect=Rect("Good",frameRect,new Vector2(.5f,.5f),new Vector2(.5f,.5f),Vector2.zero,new Vector2(34,34));
                var icon=iconRect.gameObject.AddComponent<Image>();icon.sprite=good.good.icon;icon.preserveAspect=true;
                Text("Amount",iconRect,good.amount.ToString(),Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,14,TextAlignmentOptions.BottomRight);
                Text("Chance",cell,good.chance.ToString("P0"),new Vector2(0,0),new Vector2(1,0),new Vector2(0,5),new Vector2(0,20),14,TextAlignmentOptions.Center);
                iconRect.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>good.DisplayName,()=>$"{good.amount} per harvest / {good.chance:P0} chance");
            }
        }
    }
    [HarmonyPatch(typeof(GathererHutPanel),"SetUpRecipes")]
    internal static class SustainableHideNativeRecipes{private static bool Prefix(GathererHut ___hut)=>!SustainableCamps.Is(___hut);}
    [HarmonyPatch(typeof(GathererHutPanel),"Show")]
    internal static class ShowSustainableRecipe
    {
        private static void Postfix(GathererHutPanel __instance,GathererHut gathererHut)
        {
            var panel=__instance.GetComponent<SustainableCampPanel>()??__instance.gameObject.AddComponent<SustainableCampPanel>();panel.Show(gathererHut,__instance.transform.Find("Content/RecipesPanel"));
        }
    }
    [HarmonyPatch(typeof(GathererHutPanel),"OnUpdate")]
    internal static class RefreshSustainableRecipe{private static void Postfix(GathererHutPanel __instance){__instance.GetComponent<SustainableCampPanel>()?.Refresh();}}
}
