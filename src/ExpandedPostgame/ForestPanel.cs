using System;
using System.Linq;
using Eremite.Model;
using Eremite.View.HUD;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    // A neutral diamond mesh avoids multiplying the baked blue of vanilla's sprite.
    public sealed class RewardDiamond : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=rectTransform.rect;var center=rect.center;
            Diamond(mesh,center,rect.width*.5f,rect.height*.5f,new Color(.08f,.06f,.025f));
            Diamond(mesh,center,rect.width*.41f,rect.height*.41f,new Color(.7f,.55f,.26f));
            Diamond(mesh,center,rect.width*.29f,rect.height*.29f,color);
        }
        private static void Diamond(VertexHelper mesh,Vector2 center,float x,float y,Color tint)
        {
            int start=mesh.currentVertCount;
            foreach(var point in new[]{new Vector2(0,y),new Vector2(x,0),new Vector2(0,-y),new Vector2(-x,0)})
                mesh.AddVert(center+point,tint,Vector2.zero);
            mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
        }
    }
    internal sealed class ResetDeliverySelection : MonoBehaviour,IPointerClickHandler
    {
        internal Action Reset;
        public void OnPointerClick(PointerEventData data){if(data.button==PointerEventData.InputButton.Right)Reset?.Invoke();}
    }
    internal sealed partial class OutpostWindow
    {
        private ShieldStage selectedStage;
        private bool hasSelectedStage;
        private static string StageName(ShieldStage stage)
        {
            switch(stage)
            {
                case ShieldStage.ForbiddenGlades:return "Beyond the Veil";
                case ShieldStage.Hearths:return "Three Sacred Flames";
                case ShieldStage.TradeSupplies:return "Citadel Covenant";
                default:return "Offering of Plenty";
            }
        }
        private Sprite forbiddenStageIcon;
        private Sprite StageIcon(ShieldStage stage)
        {
            switch(stage)
            {
                case ShieldStage.ForbiddenGlades:
                    if(forbiddenStageIcon==null)
                    {
                        var marker=Resources.FindObjectsOfTypeAll<Eremite.Glades.Controller.GladeMarker>().FirstOrDefault();
                        forbiddenStageIcon=(marker!=null?HarmonyLib.AccessTools.Field(typeof(Eremite.Glades.Controller.GladeMarker),"forbiddenSprite").GetValue(marker) as Sprite:null) ?? UiIcon("ForbiddenMark Icon","Simple Tools");
                    }
                    return forbiddenStageIcon;
                case ShieldStage.Hearths:return GameIntegration.Models.hubsTiers.Last().effect.GetIcon();
                case ShieldStage.TradeSupplies:return GameIntegration.Good("Pack of Trade Goods").icon;
                default:return GameIntegration.Good("Biscuits").icon;
            }
        }
        private bool ReadyStage(ShieldStage stage)
        {
            switch(stage)
            {
                case ShieldStage.ForbiddenGlades:return OutpostActions.CompletedForbidden>=OutpostActions.RequiredForbidden;
                case ShieldStage.Hearths:return OutpostActions.MaxHearths>=3;
                case ShieldStage.TradeSupplies:return OutpostActions.TradeReady(State.DeliveryLuxury);
                default:return OutpostActions.SettlementReady;
            }
        }
        private string StageDetail(ShieldStage stage)
        {
            string requirement;
            switch(stage)
            {
                case ShieldStage.ForbiddenGlades:requirement=$"Resolve a majority of forbidden glades.\nProgress: {OutpostActions.CompletedForbidden}/{OutpostActions.RequiredForbidden}";break;
                case ShieldStage.Hearths:requirement=$"Raise three hearths to their highest level.\nProgress: {OutpostActions.MaxHearths}/3";break;
                case ShieldStage.TradeSupplies:requirement=$"Deliver {Plugin.StageCost(50)} packs each of building materials, crops and provisions, plus {Plugin.StageCost(50)} trade-goods packs or {Plugin.StageCost(25)} luxury-goods packs.";break;
                default:requirement=$"Deliver {Plugin.StageCost(100)} non-wood fuel, {Plugin.StageCost(200)} complex food and {Plugin.StageCost(50)} tools. Choose goods below; fuel and food can also use mixed stocks.";break;
            }
            return requirement;
        }
        private void BuildForest()
        {
            ProgressRow(()=>OutpostActions.Reduction,()=>$"Calmed forest: {OutpostActions.Reduction:P0}",new Color(.35f,.65f,.3f));
            ProgressRow(()=>OutpostActions.TotalGlades>0?(double)OutpostActions.CompletedGlades/OutpostActions.TotalGlades:0,()=>$"Glades resolved: {OutpostActions.CompletedGlades}/{OutpostActions.TotalGlades}",new Color(.35f,.65f,.3f));
            var strip=PostgameHud.NewRect("Forest stages",body);PlaceRow(strip,100);
            var stages=new[]{ShieldStage.ForbiddenGlades,ShieldStage.Hearths,ShieldStage.TradeSupplies,ShieldStage.SettlementSupplies};
            for(int i=0;i<stages.Length;i++)
            {
                var stage=stages[i];
                var button=Square(strip,i,4,()=>StageIcon(stage),()=>
                    State.Stages.Contains(stage)?"":stage==ShieldStage.ForbiddenGlades?$"{OutpostActions.CompletedForbidden}/{OutpostActions.RequiredForbidden}":stage==ShieldStage.Hearths?$"{OutpostActions.MaxHearths}/3":"",()=>{if(State.Stages.Contains(stage))return;selectedStage=stage;hasSelectedStage=true;OpenPage(0);});
                AddSelectionMarker(button,()=>hasSelectedStage&&stage==selectedStage&&!State.Stages.Contains(stage));
                AddCompletedMarker(button,()=>State.Stages.Contains(stage));
                refresh.Add(()=>button.interactable=!State.Stages.Contains(stage));
                var tooltip=button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>();tooltip.SetUp(()=>StageName(stage),()=>StageDetail(stage));
                // Selection uses the native orange frame; completion keeps the blue check mark.
            }
            if(!hasSelectedStage || State.Stages.Contains(selectedStage))
            {
                hasSelectedStage=false;
                SectionHeading(()=>"Forest-calming rites");
                if(stages.All(stage=>State.Stages.Contains(stage)))
                {
                    Label(()=>OutpostActions.Reduction>=1
                        ? "The forest is completely calmed and will generate no more hostility."
                        : "All four rites are complete. Resolve more glades to calm the forest further.",20,null,100);
                }
                else
                {
                    Label(()=>"Pick a rite",20,null,100);
                    Action(()=>"Complete stage",()=>false,()=>{});
                }
                return;
            }
            SectionHeading(()=>StageName(selectedStage));
            var row=PostgameHud.NewRect("Required offerings",body);PlaceRow(row,100);
            switch(selectedStage)
            {
                case ShieldStage.TradeSupplies:
                    FixedGood(row,0,4,"Pack of Building Materials",50);
                    FixedGood(row,1,4,"Pack of Crops",50);
                    FixedGood(row,2,4,"Pack of Provisions",50);
                    TradeChoice(row,3,4);
                    break;
                case ShieldStage.SettlementSupplies:
                    CategoryChoice(row,0,3,true);CategoryChoice(row,1,3,false);FixedGood(row,2,3,"Simple Tools",50);
                    break;
                default:
                    var icon=Square(row,0,1,()=>StageIcon(selectedStage),()=>selectedStage==ShieldStage.Hearths?$"{OutpostActions.MaxHearths}/3":$"{OutpostActions.CompletedForbidden}/{OutpostActions.RequiredForbidden}",()=>{});
                    icon.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>StageName(selectedStage),()=>StageDetail(selectedStage));
                    break;
            }
            Action(()=>State.Stages.Contains(selectedStage)?"Completed":selectedStage==ShieldStage.TradeSupplies||selectedStage==ShieldStage.SettlementSupplies?"Deliver offering":"Complete stage",
                ()=>Operational&&!State.Stages.Contains(selectedStage)&&ReadyStage(selectedStage),()=>
                {
                    if(selectedStage==ShieldStage.TradeSupplies)OutpostActions.DeliverTrade(State.DeliveryLuxury);
                    else if(selectedStage==ShieldStage.SettlementSupplies)OutpostActions.DeliverSettlement();
                    else OutpostActions.ClaimCondition(selectedStage);
                    if(State.Stages.Contains(selectedStage)){hasSelectedStage=false;OpenPage(0);}
                });
        }
        private Button Square(RectTransform parent,int index,int count,Func<Sprite> icon,Func<string> counter,Action click)
        {
            var button=MakeButton(parent,"",click);var rect=(RectTransform)button.transform;
            rect.anchorMin=rect.anchorMax=new Vector2((index+.5f)/count,.5f);rect.sizeDelta=new Vector2(60,60);rect.anchoredPosition=new Vector2(0,6);
            var frame=button.GetComponent<Image>();CopyStyle(squareStyle,frame);
            // Use a square outline, never stretch a red tab background around a resource icon.
            if(squareStyle==null){frame.sprite=null;frame.color=new Color(.35f,.28f,.14f);}
            var imageRect=PostgameHud.NewRect("Icon",rect);imageRect.anchorMin=new Vector2(.12f,.12f);imageRect.anchorMax=new Vector2(.88f,.88f);imageRect.offsetMin=imageRect.offsetMax=Vector2.zero;
            var image=imageRect.gameObject.AddComponent<Image>();image.sprite=icon();image.preserveAspect=true;image.raycastTarget=false;
            var textRect=PostgameHud.NewRect("Count",rect);textRect.anchorMin=new Vector2(-.1f,-.22f);textRect.anchorMax=new Vector2(1.1f,.18f);textRect.offsetMin=textRect.offsetMax=Vector2.zero;
            var text=Text(textRect,counter(),16);text.alignment=TextAlignmentOptions.Center;
            refresh.Add(()=>{image.sprite=icon();text.text=counter();});return button;
        }
        private void FixedGood(RectTransform row,int index,int count,string suffix,int amount)
        {
            if(page==0)amount=Plugin.StageCost(amount);
            var good=GameIntegration.Good(suffix);
            var button=Square(row,index,count,()=>good.icon,()=>$"{GameIntegration.G.StorageService.GetAmount(good.Name)}/{amount}",()=>{});
            refresh.Add(()=>button.transform.Find("Count").GetComponent<TMP_Text>().color=GameIntegration.G.StorageService.GetAmount(good.Name)>=amount?Color.white:new Color(1,.4f,.3f));
            button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>good.displayName.Text,()=>$"Required: {amount}\nIn storage: {GameIntegration.G.StorageService.GetAmount(good.Name)}");
        }
        private void TradeChoice(RectTransform row,int index,int count)
        {
            Func<GoodModel> good=()=>GameIntegration.Good(State.DeliveryLuxury?"Pack of Luxury Goods":"Pack of Trade Goods");
            Button button=null;
            button=Square(row,index,count,()=>good().icon,()=>$"{GameIntegration.G.StorageService.GetAmount(good().Name)}/{(Plugin.StageCost(State.DeliveryLuxury?25:50))}",()=>
            {
                if(State.Stages.Contains(ShieldStage.TradeSupplies))return;
                OutpostActions.ChooseGoods((RectTransform)button.transform,new[]{new GoodRef{good=GameIntegration.Good("Pack of Trade Goods"),amount=Plugin.StageCost(50)},new GoodRef{good=GameIntegration.Good("Pack of Luxury Goods"),amount=Plugin.StageCost(25)}},picked=>{State.DeliveryLuxury=picked.good==GameIntegration.Good("Pack of Luxury Goods");});
            });
            UseChoiceFrame(button);
            button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>good().displayName.Text,()=>$"Click to choose {Plugin.StageCost(50)} trade-goods packs or {Plugin.StageCost(25)} luxury-goods packs.");
        }
        private void CategoryChoice(RectTransform row,int index,int count,bool fuel)
        {
            int amount=Plugin.StageCost(fuel?100:200);
            Func<string> choice=()=>fuel?State.DeliveryFuel:State.DeliveryFood;
            Button button=null;
            button=Square(row,index,count,()=>OutpostActions.DisplayDelivery(fuel).icon,()=>$"{OutpostActions.DeliveryStock(fuel)}/{amount}",()=>
            {
                if(State.Stages.Contains(ShieldStage.SettlementSupplies))return;
                OutpostActions.ChooseGoods((RectTransform)button.transform,OutpostActions.DeliveryModels(fuel).Select(g=>new GoodRef{good=g,amount=amount}).ToArray(),picked=>
                {if(fuel)State.DeliveryFuel=picked.Name;else State.DeliveryFood=picked.Name;});
            });
            UseChoiceFrame(button);
            button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>fuel?"Fuel offering":"Food offering",()=>
                $"Required: {amount}\nUsing: {(string.IsNullOrEmpty(choice())?"mixed stocks":OutpostActions.DisplayDelivery(fuel).displayName.Text)}\nClick to choose a good. Right-click to allow mixed stocks.");
            button.gameObject.AddComponent<ResetDeliverySelection>().Reset=()=>
            {if(State.Stages.Contains(ShieldStage.SettlementSupplies))return;if(fuel)State.DeliveryFuel=null;else State.DeliveryFood=null;};

        }
    }
}
