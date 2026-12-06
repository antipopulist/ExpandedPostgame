using System;
using System.Linq;
using Cysharp.Threading.Tasks;
using Eremite.View.HUD;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    internal sealed partial class OutpostWindow
    {
        private void ResizePage()
        {
            float height=Mathf.Max(220,rowY+12);
            hostRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,panelHeaderHeight+height+32);
            root.offsetMin=new Vector2(16,-panelHeaderHeight-height-16);
        }
        private void SectionHeading(Func<string> title)
        {
            var rect=PostgameHud.NewRect("Section header",body);PlaceRow(rect,32);
            var image=rect.gameObject.AddComponent<Image>();CopyStyle(sectionStyle,image);image.raycastTarget=false;
            var label=PostgameHud.NewRect("Title",rect);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=new Vector2(12,0);label.offsetMax=new Vector2(-12,0);
            var text=Text(label,title(),20);text.alignment=TextAlignmentOptions.Center;
            refresh.Add(()=>text.text=title());
        }
        private void ProgressRow(Func<double> fraction,Func<string> caption,Color tint)
        {
            var rect=PostgameHud.NewRect("Progress",body);PlaceRow(rect,30);
            var bg=rect.gameObject.AddComponent<Image>();bg.color=new Color(.035f,.045f,.025f,.9f);bg.raycastTarget=false;
            var fill=PostgameHud.NewRect("Fill",rect);fill.anchorMin=Vector2.zero;fill.offsetMin=new Vector2(2,2);fill.offsetMax=new Vector2(-2,-2);
            var graphic=fill.gameObject.AddComponent<Image>();graphic.color=new Color(tint.r,tint.g,tint.b,.35f);graphic.raycastTarget=false;graphic.enabled=false;
            var label=PostgameHud.NewRect("Progress label",rect);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=label.offsetMax=Vector2.zero;
            var text=Text(label,caption(),17);text.alignment=TextAlignmentOptions.Center;
            refresh.Add(()=>{float progress=Mathf.Clamp01((float)fraction());fill.anchorMax=new Vector2(progress,1);graphic.enabled=progress>0;text.text=caption();});
        }
        private void BuildTradeCards()
        {
            AmberBalance();
            SectionHeading(()=>"Trade network");
            var row=PostgameHud.NewRect("Trade upgrades",body);PlaceRow(row,140);
            TradeCard(row,0,"routes","Trade routes","Icon_MetaReward_MoreTradeRoutes",2,()=>OutpostActions.TradePrice("routes"),"Unlock another simultaneous trade route.");
            TradeCard(row,1,"standing","Standing","Icon_UI_OrderStanding",3,()=>OutpostActions.TradePrice("standing"),"Allow every trading town to gain one additional standing level.");
            TradeCard(row,2,"offers","Offers","Icon_TradeRoutesButton",1,()=>OutpostActions.TradePrice("offers"),"Add one more offer per trading town.");
        }
        private void TradeCard(RectTransform row,int index,string key,string title,string sprite,int limit,Func<int> price,string detail)
        {
            var icon=UiIcon(sprite,"Pack of Trade Goods");
            var button=Square(row,index,3,()=>icon,()=>OutpostActions.Count(key)>=limit?"":price().ToString(),()=>OutpostActions.BuyTrade(key));
            AddCompletedMarker(button,()=>OutpostActions.Count(key)>=limit);
            var amber=PriceBelowIcon(button);
            refresh.Add(()=>amber.enabled=OutpostActions.Count(key)<limit);
            var caption=PostgameHud.NewRect("Upgrade name",button.transform);caption.anchorMin=new Vector2(-.55f,-.82f);caption.anchorMax=new Vector2(1.55f,-.48f);caption.offsetMin=caption.offsetMax=Vector2.zero;
            Text(caption,title,16).alignment=TextAlignmentOptions.Center;
            button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>title,()=>detail);
            refresh.Add(()=>{bool complete=OutpostActions.Count(key)>=limit;button.interactable=Operational&&!complete&&GameIntegration.G.StorageService.GetAmount(GameIntegration.Good("Amber").Name)>=price();button.GetComponent<Image>().color=complete?new Color(.5f,1,.5f):Color.white;SetAffordableIcon(button,button.interactable||complete);});
        }
        private void BuildDepartureCards()
        {
            SectionHeading(()=>"Departure rewards");
            ProgressRow(()=>Rules.Completion(State.Reputation,State.ReputationTarget),()=>$"Gold reputation: {State.Reputation:0.##}/{State.ReputationTarget}",Gold);
            var summary=PostgameHud.NewRect("Extra rewards",body);PlaceRow(summary,90);
            SummaryIcon(summary,0,3,UiIcon("Icon_WorldMap_SealFragment","Amber"),()=>Progression.Fragments,"Seal fragments","Additional seal fragments awarded when moving on.");
            SummaryIcon(summary,1,3,UiIcon("Icon_MetaReward_EmbarkationPoints","Pack of Provisions"),()=>Progression.Embarkation,"Reserve embarkation points","Additional reserve embarkation points awarded when moving on.");
            SummaryIcon(summary,2,3,UiIcon("Icon_UI_Experience","Amber"),()=>Progression.ExtraXp,"Citadel experience","Additional Citadel XP awarded when moving on.");
            SectionHeading(()=>"Citadel resources");
            var resources=PostgameHud.NewRect("Resource rewards",body);PlaceRow(resources,80);
            var currencies=State.BaseCurrencies.ToArray();
            for(int i=0;i<currencies.Length;i++)
            {
                var pair=currencies[i];var model=GameIntegration.Models.GetMetaCurrency(pair.Key);
                SummaryIcon(resources,i,currencies.Length,model.Icon,()=>Progression.Reward((int)Math.Floor(pair.Value*Plugin.Setting<float>("Rewards","Additional Citadel rewards percentage")/100)),model.DisplayName,"Additional resources awarded when moving on.");
            }
            Label(()=>$"Cycle time: +{Progression.ExtraYears:0} years",18);
            Label(()=>Progression.CycleProgress,17);
            Label(()=>Progression.CycleRate,15,null,42);
            Label(()=>"Only whole years are charged when leaving.",15,null,26);
        }
        private void SummaryIcon(RectTransform row,int index,int count,Sprite icon,Func<int> amount,string title,string description)
        {
            var button=Square(row,index,count,()=>icon,()=>"+"+amount(),()=>{});
            button.gameObject.AddComponent<SimpleTooltipRemoteTrigger>().SetUp(()=>title,()=>description+"\nCurrent reward: "+amount());
        }
    }
}
