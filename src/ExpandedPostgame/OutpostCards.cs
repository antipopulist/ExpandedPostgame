using System;
using System.Linq;
using Eremite.Model;
using Eremite.View.HUD;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace Reman.ExpandedPostgame
{
    internal sealed partial class OutpostWindow
    {
        private void UseChoiceFrame(Button button)
        {
            button.GetComponent<Image>().color=Color.clear;
            var maskRect=PostgameHud.NewRect("Circular ingredient mask",button.transform);
            maskRect.anchorMin=maskRect.anchorMax=new Vector2(.5f,.5f);maskRect.sizeDelta=new Vector2(46,46);
            maskRect.gameObject.AddComponent<IngredientCircle>().raycastTarget=false;
            maskRect.gameObject.AddComponent<Mask>().showMaskGraphic=false;
            var icon=(RectTransform)button.transform.Find("Icon");icon.SetParent(maskRect,false);
            icon.anchorMin=Vector2.zero;icon.anchorMax=Vector2.one;icon.offsetMin=icon.offsetMax=Vector2.zero;
            var arrows=PostgameHud.NewRect("Ingredient circular arrows",button.transform);
            arrows.anchorMin=Vector2.zero;arrows.anchorMax=Vector2.one;arrows.offsetMin=arrows.offsetMax=Vector2.zero;
            var arrowImage=arrows.gameObject.AddComponent<Image>();arrowImage.sprite=UiIcon("FRAME_Swap","Amber");arrowImage.preserveAspect=true;arrowImage.raycastTarget=false;

        }
        private readonly System.Collections.Generic.Dictionary<string,Sprite> uiIcons=new System.Collections.Generic.Dictionary<string,Sprite>();
        private Sprite hostilityTabIcon;
        private Sprite UiIcon(string name,string fallback)
        {
            if(!uiIcons.TryGetValue(name,out var icon) || icon==null)
            {
                // Index the loaded sprites together instead of scanning every asset per icon.
                foreach(var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
                    if(!uiIcons.TryGetValue(sprite.name,out var cached) || cached==null)uiIcons[sprite.name]=sprite;
                if(!uiIcons.TryGetValue(name,out icon) || icon==null)
                    uiIcons[name]=icon=GameIntegration.Good(fallback).icon;
            }
            return icon;
        }
        private Sprite HostilityTabIcon()
        {
            if(hostilityTabIcon!=null)return hostilityTabIcon;
            var source=UiIcon("HUD_HostilityIcon","Wood");
            var rect=source.textureRect;
            // Keep the red eye at the center and omit the circular HUD bezel.
            rect=new Rect(rect.x+rect.width*.23f,rect.y+rect.height*.23f,rect.width*.54f,rect.height*.54f);
            return hostilityTabIcon=Sprite.Create(source.texture,rect,new Vector2(.5f,.5f),source.pixelsPerUnit);
        }
        private bool prestigeExpeditionSelected;
        private void BuildExpeditions()
        {
            expeditionUnlocked=State.ExpeditionsUnlocked;
            SectionHeading(()=>"Expeditions");
            if(!expeditionUnlocked)
            {
                var card=PostgameHud.NewRect("Expedition unlock card",body);PlaceRow(card,215);
                var background=card.gameObject.AddComponent<Image>();CopyStyle(backgroundStyle,background);
                var locked=UiIcon("Icon_Lock","Coal");
                var icon=Square(card,0,1,()=>locked,()=>$"{State.Stages.Count}/4",()=>{});
                icon.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>"Forest expeditions locked",()=>"Complete all four forest-calming rites to unlock expeditions.");
                Label(()=>"Calm the forest",22,Gold);
                Action(()=>"View forest-calming rites",()=>true,()=>OpenPage(0));
                return;
            }
            var emblemRow=PostgameHud.NewRect("Expedition types",body);PlaceRow(emblemRow,85);
            var forest=Square(emblemRow,0,2,()=>UiIcon("Icon_Spec_Forest_64x64","Wood"),()=>$"{State.ExpeditionsCompleted}",()=>{prestigeExpeditionSelected=false;OpenPage(1);});
            forest.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>"Forest expedition",()=>"Replace one negative forest mystery with a positive one.\nCompleted: "+State.ExpeditionsCompleted);
            var prestige=Square(emblemRow,1,2,()=>UiIcon("Icon_PrestigeMod_PrestigiousExpedition","Amber"),()=>$"{State.PrestigeExpeditionsCompleted}",()=>{prestigeExpeditionSelected=true;OpenPage(1);});
            prestige.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>"Prestige expedition",()=>PrestigeExpeditions.Level<1?"Requires Prestige difficulty.":PrestigeExpeditions.Description);
            refresh.Add(()=>{
                prestige.interactable=PrestigeExpeditions.Level>=1;
                prestige.transform.Find("Icon").GetComponent<Image>().color=PrestigeExpeditions.Available?Color.white:Color.gray;
                forest.transform.Find("Icon").GetComponent<Image>().color=Progression.ExpeditionAvailable?Color.white:Color.gray;
                forest.GetComponent<Image>().color=Color.white;
                prestige.GetComponent<Image>().color=Color.white;
            });
            AddSelectionMarker(forest,()=>!prestigeExpeditionSelected);
            AddSelectionMarker(prestige,()=>prestigeExpeditionSelected);
            SectionHeading(()=>prestigeExpeditionSelected?"Prestige expedition":"Forest expedition");
            Label(()=>prestigeExpeditionSelected?(PrestigeExpeditions.Available?"Next: "+PrestigeExpeditions.NextLabel:"No prestige modifiers remain")
                :"Replace a negative forest mystery",18,null,26);
            ProgressRow(()=>State.ExpeditionRunning?1-State.ExpeditionSecondsRemaining/Plugin.Setting<float>("Expedition","Duration in seconds"):0,
                ()=>State.ExpeditionRunning?$"{(State.PrestigeExpedition?"Prestige":"Forest")}: {TimeSpan.FromSeconds(State.ExpeditionSecondsRemaining):mm\\:ss}"
                :$"Journey: {TimeSpan.FromSeconds(Plugin.Setting<float>("Expedition","Duration in seconds")):mm\\:ss}",Gold);
            var goods=PostgameHud.NewRect("Expedition supplies",body);PlaceRow(goods,90);
            FixedGood(goods,0,4,"Pack of Provisions",Plugin.Setting<int>("Expedition","Provision packs"));
            FixedGood(goods,1,4,"Coats",Plugin.Setting<int>("Expedition","Coats cost"));
            FixedGood(goods,2,4,"Boots",Plugin.Setting<int>("Expedition","Boots cost"));
            FixedGood(goods,3,4,"Blight Fuel",Plugin.Setting<int>("Expedition","Purging fire cost"));
            AutoRepeatControl(prestigeExpeditionSelected);
            Func<bool> available=()=>prestigeExpeditionSelected?PrestigeExpeditions.Available:Progression.ExpeditionAvailable;
            Action(()=>State.ExpeditionRunning?"Expedition underway":!available()?"Completed":!Progression.ExpeditionSupplies?"Awaiting supplies":"Send expedition",
                ()=>Operational&&State.CanSendExpedition&&available()&&Progression.ExpeditionSupplies,()=>Progression.SendExpedition(prestigeExpeditionSelected));
        }
        private void AmberBalance()
        {
            var balance=PostgameHud.NewRect("Amber balance",body);PlaceRow(balance,32);
            var icon=PostgameHud.NewRect("Amber icon",balance);
            icon.anchorMin=icon.anchorMax=new Vector2(0,.5f);icon.pivot=new Vector2(0,.5f);icon.sizeDelta=new Vector2(25,25);
            var image=icon.gameObject.AddComponent<Image>();image.sprite=GameIntegration.Good("Amber").icon;image.preserveAspect=true;image.raycastTarget=false;
            var label=PostgameHud.NewRect("Available amber",balance);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;
            label.offsetMin=new Vector2(34,0);label.offsetMax=Vector2.zero;
            var amount=Text(label,"",19);
            refresh.Add(()=>amount.text=$"Amber: {GameIntegration.G.StorageService.GetAmount(GameIntegration.Good("Amber").Name)}");
        }
        private void BuildRewardShop()
        {
            AmberBalance();
            SectionHeading(()=>"Relics");
            var relics=PostgameHud.NewRect("Relic choices",body);PlaceRow(relics,130);
            var relicIcon=UiIcon("Icon_MetaReward_CornerstoneReroll","Amber");
            PurchaseCard(relics,0,3,"common",40,"Uncommon / Rare",relicIcon,null,EffectRarity.Uncommon,new Color(.3f,.9f,.35f));
            PurchaseCard(relics,1,3,"rare",50,"Epic",relicIcon,null,EffectRarity.Epic,new Color(.75f,.4f,1));
            PurchaseCard(relics,2,3,"epic",100,"Legendary",relicIcon,null,EffectRarity.Legendary,Gold);
            var divider=PostgameHud.NewRect("Relics and blueprints divider",body);PlaceRow(divider,2);
            divider.gameObject.AddComponent<Image>().color=new Color(.55f,.43f,.22f,.9f);
            SectionHeading(()=>"Blueprints");
            var blueprints=PostgameHud.NewRect("Blueprint choices",body);PlaceRow(blueprints,130);
            PurchaseCard(blueprints,0,3,"blueprint",50,"Blueprint choice",UiIcon("Monitor_Icon_Blueprint","Planks"),RewardKind.BlueprintChoice,EffectRarity.None,new Color(.35f,.7f,1));
            PurchaseCard(blueprints,1,3,"wildcard",150,"Wildcard",UiIcon("Icon_MetaReward_BlueprintChoice","Planks"),RewardKind.WildcardBlueprint,EffectRarity.None,Gold);
            PurchaseCard(blueprints,2,3,"experimental",150,"Experimental",UiIcon("Icon_MetaReward_BlueprintChoice","Planks"),RewardKind.BlueprintChoice,EffectRarity.None,new Color(.5f,.9f,.8f));
        }
        private Image PriceBelowIcon(Button button)
        {
            ((RectTransform)button.transform).anchoredPosition=new Vector2(0,18);
            var count=(RectTransform)button.transform.Find("Count");
            count.anchorMin=new Vector2(-.1f,-.38f);count.anchorMax=new Vector2(1.1f,-.08f);
            count.offsetMin=count.offsetMax=Vector2.zero;
            var rect=PostgameHud.NewRect("Amber",button.transform);
            rect.anchorMin=rect.anchorMax=new Vector2(.05f,-.23f);rect.sizeDelta=new Vector2(14,14);
            var image=rect.gameObject.AddComponent<Image>();image.sprite=GameIntegration.Good("Amber").icon;
            image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private void PurchaseCard(RectTransform row,int index,int count,string key,int basis,string title,Sprite icon,RewardKind? reward,EffectRarity rarity,Color tint)
        {
            Func<int> price=()=>OutpostActions.Price(key,basis,key=="wildcard");
            var button=Square(row,index,count,()=>icon,()=>price().ToString(),()=>{if(key=="experimental")ExperimentalBlueprints.Buy();else OutpostActions.BuyChoice(key,basis,reward,rarity);});
            button.GetComponent<Image>().color=Color.white;
            AddColorBorder((RectTransform)button.transform,tint);
            PriceBelowIcon(button);
            var caption=PostgameHud.NewRect("Name",button.transform);caption.anchorMin=new Vector2(-.65f,-.82f);caption.anchorMax=new Vector2(1.65f,-.48f);caption.offsetMin=caption.offsetMax=Vector2.zero;
            Text(caption,title,16).alignment=TextAlignmentOptions.Center;
            button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>title,()=>
                key=="experimental"?"Choose from a selection of powerful blueprints.":key=="wildcard"?"Choose any eligible blueprint.":reward.HasValue?"Choose from a random selection of blueprints.":"Choose from a random selection of "+title.ToLowerInvariant()+" relics.");
            refresh.Add(()=>{button.interactable=Operational&&(key!="experimental"||ExperimentalBlueprints.Available)&&GameIntegration.G.StorageService.GetAmount(GameIntegration.Good("Amber").Name)>=price();SetAffordableIcon(button,button.interactable);});
        }
    }
}
