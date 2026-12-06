using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Eremite.View.HUD.Result;
using Eremite.View.Popups;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Reman.ExpandedPostgame
{
    // Localization components can overwrite labels on enable; pin only these custom buttons.
    internal sealed class FixedPostgameLabels : MonoBehaviour
    {
        private Button first,second; private string a,b;
        internal void Set(Button one,string oneText,Button two,string twoText) {first=one;second=two;a=oneText;b=twoText;LateUpdate();}
        private void LateUpdate() {Write(first,a);Write(second,b);}
        private static void Write(Button button,string value) {if(button!=null)foreach(var label in button.GetComponentsInChildren<TMP_Text>(true))label.text=value;}
    }
    internal sealed class PostgameCompletion : MonoBehaviour
    {
        internal static bool Requested;
        private static GameResultPopup screen;
        private static PostgameCompletion instance;
        private bool showing;
        private object game;
        private RectTransform rewardContent;
        private RectTransform rewardArea;
        private readonly Vector3[] panelCorners=new Vector3[4];
        private ScrollRect rewardScroll;
        private ProgressionSlot rewardTemplate;
        private Coroutine reveal;
        private readonly List<GameObject> rewardRows=new List<GameObject>();
        private void Awake() {instance=this;}
        private static T Field<T>(object obj,string name) => (T)AccessTools.Field(obj.GetType(),name).GetValue(obj);
        internal static void Capture(GameResultPopup original)
        {
            if(screen!=null || instance==null) return;
            var holder=new GameObject("Postgame result template"); holder.transform.SetParent(original.transform.parent,false);holder.SetActive(false);
            screen=Instantiate(original,holder.transform);screen.name="Postgame completion";screen.enabled=false;
            screen.gameObject.SetActive(false);
            screen.transform.SetParent(original.transform.parent,false);
            Destroy(holder);
            // Never run GameResultPopup's normal victory/reward transaction on this copy.
            Field<GameProgressionPanel>(screen,"progressionPanel").gameObject.SetActive(false);
            var menu=Field<Button>(screen,"menuButton");var keep=Field<Button>(screen,"continueButton");
            menu.onClick=new Button.ButtonClickedEvent();keep.onClick=new Button.ButtonClickedEvent();
            menu.onClick.AddListener(()=>instance.Depart());keep.onClick.AddListener(()=>instance.Close());
            menu.interactable=true;keep.interactable=true;keep.gameObject.SetActive(true);
            screen.gameObject.AddComponent<FixedPostgameLabels>().Set(menu,"BACK TO WORLD MAP",keep,"KEEP PLAYING");
            var region=Field<RectTransform>(screen,"rewardsRect");
            region.gameObject.SetActive(false);
            var area=PostgameHud.NewRect("Postgame reward list",Field<RectTransform>(screen,"content"));
            instance.rewardArea=area;
            area.pivot=new Vector2(0,1);
            var hitArea=area.gameObject.AddComponent<Image>();hitArea.color=Color.clear;hitArea.raycastTarget=true;
            area.gameObject.AddComponent<RectMask2D>();
            instance.rewardScroll=area.gameObject.AddComponent<ScrollRect>();
            instance.rewardScroll.horizontal=false;instance.rewardScroll.movementType=ScrollRect.MovementType.Clamped;
            instance.rewardScroll.viewport=area;
            instance.rewardContent=PostgameHud.NewRect("Rewards",area);
            instance.rewardContent.anchorMin=new Vector2(0,1);instance.rewardContent.anchorMax=Vector2.one;
            instance.rewardContent.pivot=new Vector2(.5f,1);instance.rewardContent.sizeDelta=Vector2.zero;
            instance.rewardScroll.content=instance.rewardContent;
            var source=Field<List<GoalProgressionSlot>>(Field<GameProgressionPanel>(screen,"progressionPanel"),"goalsSlots")[0];
            var template=Instantiate(source.gameObject,screen.transform,false);template.SetActive(false);
            var old=template.GetComponent<GoalProgressionSlot>();
            var icon=Field<Image>(old,"icon");var amount=Field<TMP_Text>(old,"amountText");
            var particle=(Component)AccessTools.Field(typeof(ProgressionSlot),"unlockParticle").GetValue(old);
            var nativeParticleScale=particle!=null?particle.transform.localScale:Vector3.one;
            float iconScale=42f/Mathf.Max(1f,Mathf.Max(icon.rectTransform.rect.width,icon.rectTransform.rect.height));
            var border=template.GetComponentsInChildren<Image>(true).FirstOrDefault(i=>i!=icon&&i.sprite!=null);
            var borderSprite=border?.sprite;
            // The original deed slot is a tall card; use its artwork in a horizontal row.
            foreach(Transform child in template.transform)child.gameObject.SetActive(false);
            foreach(var layout in template.GetComponents<LayoutGroup>())layout.enabled=false;
            foreach(var fitter in template.GetComponents<ContentSizeFitter>())fitter.enabled=false;
            var iconRect=PostgameHud.NewRect("Reward icon",template.transform);
            iconRect.anchorMin=iconRect.anchorMax=new Vector2(0,.5f);iconRect.pivot=new Vector2(0,.5f);
            iconRect.sizeDelta=new Vector2(42,42);iconRect.anchoredPosition=new Vector2(4,0);
            icon=iconRect.gameObject.AddComponent<Image>();icon.preserveAspect=true;icon.raycastTarget=false;
            if(borderSprite!=null)
            {
                var frame=PostgameHud.NewRect("Frame",iconRect);frame.anchorMin=Vector2.zero;frame.anchorMax=Vector2.one;
                frame.offsetMin=new Vector2(-2,-2);frame.offsetMax=new Vector2(2,2);
                var art=frame.gameObject.AddComponent<Image>();art.sprite=borderSprite;art.raycastTarget=false;
            }
            var labelRect=PostgameHud.NewRect("Reward label",template.transform);
            labelRect.anchorMin=Vector2.zero;labelRect.anchorMax=Vector2.one;
            labelRect.offsetMin=new Vector2(62,0);labelRect.offsetMax=new Vector2(-8,0);
            var label=labelRect.gameObject.AddComponent<TextMeshProUGUI>();label.font=amount.font;
            label.fontSize=22;label.enableAutoSizing=false;label.alignment=TextAlignmentOptions.MidlineLeft;label.raycastTarget=false;
            amount=label;
            if(particle!=null)
            {
                particle.transform.SetParent(iconRect,false);
                // The icon has a left-edge pivot; its local origin is not its center.
                particle.transform.localPosition=iconRect.rect.center;
                // Preserve the native particle calibration instead of resetting it to full scale.
                particle.transform.localScale=nativeParticleScale*iconScale;particle.gameObject.SetActive(true);
            }
            DestroyImmediate(old);
            instance.rewardTemplate=template.AddComponent<ProgressionSlot>();
            AccessTools.Field(typeof(ProgressionSlot),"icon").SetValue(instance.rewardTemplate,icon);
            AccessTools.Field(typeof(ProgressionSlot),"amountText").SetValue(instance.rewardTemplate,amount);
            AccessTools.Field(typeof(ProgressionSlot),"unlockParticle").SetValue(instance.rewardTemplate,particle);
        }
        private void Update()
        {
            if(!GameIntegration.Ready) {if(showing) Close();game=null;Requested=false;return;}
            if(!ReferenceEquals(game,GameIntegration.G)) {game=GameIntegration.G;showing=false;}
            if(screen==null)
            {
                var original=UnityEngine.Object.FindObjectsOfType<GameResultPopup>(true).FirstOrDefault(p=>p.enabled);
                if(original!=null)Capture(original);
            }
            if(Requested && GameIntegration.Active && screen!=null) {Requested=false;Open();}
            if(showing) {SetTexts();LayoutRewards();}
        }
        private void Open()
        {
            showing=true;screen.gameObject.SetActive(true);
            // Use native popup sizing, frame, blend and animation, but no native payout code.
            AccessTools.Method(typeof(Popup),"AnimateShow",new[]{typeof(bool)}).Invoke(screen,new object[]{false});
            GameIntegration.G.TimeScaleService.Lock(this,()=>{});
            SetTexts();
            Canvas.ForceUpdateCanvases();LayoutRewards();
            GameIntegration.Call(screen,"PlayResultSound");
            if(reveal!=null)StopCoroutine(reveal);
            reveal=StartCoroutine(RevealRewards());
        }
        private void LayoutRewards()
        {
            // Align to the actual native score panel, not the full-screen popup canvas.
            var score=(RectTransform)Field<RectTransform>(screen,"content").Find("RightPanel");
            score.GetWorldCorners(panelCorners);
            var parent=(RectTransform)rewardArea.parent;
            var bottom=parent.InverseTransformPoint(panelCorners[0]);
            var top=parent.InverseTransformPoint(panelCorners[2]);
            float width=(top.x-bottom.x)*1.85f;
            rewardArea.anchorMin=rewardArea.anchorMax=parent.pivot;
            rewardArea.sizeDelta=new Vector2(width,top.y-bottom.y-16);
            rewardArea.localPosition=new Vector3(bottom.x-width-30,top.y-8,0);
        }
        private void SetTexts()
        {
            Field<TMP_Text>(screen,"headerText").text="POSTGAME COMPLETE";
            Field<TMP_Text>(screen,"descText").text="Your city has earned its full postgame rewards. Move on to collect them, or keep playing.";
        }
        private System.Collections.IEnumerator RevealRewards()
        {
            foreach(var row in rewardRows)Destroy(row);rewardRows.Clear();
            float y=0;
            var state=GameIntegration.State;
            var entries=new List<Tuple<string,Sprite,bool>>();
            void Header(string label)=>entries.Add(Tuple.Create(label,(Sprite)null,true));
            void Reward(string label,Sprite icon)=>entries.Add(Tuple.Create(label,icon,false));
            Header("SETTLEMENT REWARDS");
            Reward($"Citadel XP: {state.BaseXp}",CityOrderIcons.Sprite("Icon_UI_Experience"));
            foreach(var pair in state.VictoryPresentationCaptured?state.VictoryCurrencies:state.BaseCurrencies)
            {var currency=GameIntegration.Models.GetMetaCurrency(pair.Key);if(pair.Value>0)Reward($"{currency.DisplayName}: {pair.Value}",currency.Icon);}
            int seals=state.VictoryPresentationCaptured?state.VictorySealFragments:
                GameIntegration.G.ConditionsService.IsNotRegularGame()?0:GameIntegration.G.BiomeService.Difficulty.sealFramentsForWin;
            if(seals>0)Reward($"Seal fragments: {seals}",CityOrderIcons.Sprite("Icon_WorldMap_SealFragment"));
            foreach(var name in state.VictoryGoals)
            {var goal=GameIntegration.Models.GetGoal(name);Reward(goal.displayName.Text,goal.icon);}
            foreach(var name in state.VictoryUnlocks)
            {var reward=GameIntegration.Models.GetMetaReward(name);Reward(reward.DisplayName,reward.Icon);}
            Header("POSTGAME REWARDS");
            Reward($"Citadel XP: +{Progression.ExtraXp}",CityOrderIcons.Sprite("Icon_UI_Experience"));
            foreach(var pair in state.BaseCurrencies)
            {
                int amount=Progression.Reward((int)Math.Floor(pair.Value*Plugin.Setting<float>("Rewards","Additional Citadel rewards percentage")/100));
                var currency=GameIntegration.Models.GetMetaCurrency(pair.Key);Reward($"{currency.DisplayName}: +{amount}",currency.Icon);
            }
            Reward($"Seal fragments: +{Progression.Fragments}",CityOrderIcons.Sprite("Icon_WorldMap_SealFragment"));
            Reward($"Reserve embarkation points: +{Progression.Embarkation}",CityOrderIcons.Sprite("Icon_MetaReward_EmbarkationPoints"));
            Header(Progression.RewardsEnabled?"Postgame rewards collected when moving on.":"Extra rewards disabled.");
            Header($"Additional cycle time: {Progression.ExtraYears:0} years (rounded down)");
            yield return new WaitForSecondsRealtime(.5f);
            foreach(var entry in entries)
            {
                if(!showing)yield break;
                RectTransform rect;
                if(entry.Item3)
                {
                    rect=PostgameHud.NewRect("Reward heading",rewardContent);
                    var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
                    label.font=Field<TMP_Text>(screen,"descText").font;label.fontSize=22;label.alignment=TextAlignmentOptions.MidlineLeft;label.color=new Color(1,.81f,.43f);label.text=entry.Item1;label.raycastTarget=false;
                }
                else
                {
                    var slot=Instantiate(rewardTemplate,rewardContent,false);rect=(RectTransform)slot.transform;
                    rect.sizeDelta=new Vector2(0,48);
                    slot.Show(entry.Item2,entry.Item1);
                }
                rect.anchorMin=new Vector2(0,1);rect.anchorMax=new Vector2(1,1);rect.pivot=new Vector2(.5f,1);
                rect.sizeDelta=new Vector2(0,48);rect.anchoredPosition=new Vector2(0,-y);rect.localScale=Vector3.one;
                rewardRows.Add(rect.gameObject);y+=52;rewardContent.sizeDelta=new Vector2(0,y);
                Canvas.ForceUpdateCanvases();rewardScroll.verticalNormalizedPosition=0;
                yield return new WaitForSecondsRealtime(.5f);
            }
            reveal=null;
        }
        private void Close()
        {
            if(!showing)return;showing=false;
            if(reveal!=null){StopCoroutine(reveal);reveal=null;}
            if(screen!=null){screen.Hide();screen.gameObject.SetActive(false);}
            if(GameIntegration.Ready)GameIntegration.G.TimeScaleService.Release(this);
        }
        private void Depart(){Close();Progression.Leave().Forget();}
        private void OnDestroy(){Close();if(screen!=null)Destroy(screen.gameObject);screen=null;instance=null;}
    }
}

namespace Reman.ExpandedPostgame
{
    [HarmonyPatch(typeof(GameProgressionPanel),"ShowProgress")]
    internal static class CaptureVictoryPresentation
    {
        private static void Prefix(GameProgressionPanel __instance)
        {
            var state=GameIntegration.State;
            if(state==null||state.VictoryPresentationCaptured)return;
            var currencies=(Dictionary<string,int>)AccessTools.Field(typeof(GameProgressionPanel),"gainedCurrency").GetValue(__instance);
            var goals=(List<string>)AccessTools.Field(typeof(GameProgressionPanel),"completedGoals").GetValue(__instance);
            state.VictoryCurrencies=new Dictionary<string,int>(currencies);
            state.VictoryGoals=new List<string>(goals);
            state.VictorySealFragments=(int)GameIntegration.Call(__instance,"CalculateGainedSealFragments");
            var cached=AccessTools.Field(typeof(GameProgressionPanel),"cachedState").GetValue(__instance);
            var saved=AccessTools.Property(typeof(GameProgressionPanel),"SavedState").GetValue(__instance,null);
            int first=(int)AccessTools.Field(cached.GetType(),"level").GetValue(cached);
            int last=(int)AccessTools.Field(saved.GetType(),"level").GetValue(saved);
            for(int level=first;level<last;level++)
            {
                var model=GameIntegration.Call(__instance,"GetLevelModel",level);
                var rewards=(Eremite.Model.Meta.MetaRewardModel[])AccessTools.Field(model.GetType(),"rewards").GetValue(model);
                state.VictoryUnlocks.AddRange(rewards.Where(r=>r.showUnlocking).Select(r=>r.Name));
            }
            state.VictoryPresentationCaptured=true;
        }
    }
}
