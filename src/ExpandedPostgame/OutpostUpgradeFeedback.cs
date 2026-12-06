using System;
using System.Linq;
using Eremite.Buildings.UI;
using Eremite.Sound;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal sealed partial class OutpostWindow
    {
        private static ButtonSound upgradeSound;
        internal static void PlayUpgradeButtonSound()
        {
            if(upgradeSound==null)
            {
                var panel=Resources.FindObjectsOfTypeAll<BuildingUpgradesPanel>().FirstOrDefault();
                var button=panel==null?null:AccessTools.Field(typeof(BuildingUpgradesPanel),"upgradeButton").GetValue(panel) as Button;
                if(button!=null)upgradeSound=button.GetComponent<ButtonSound>();
            }
            if(upgradeSound!=null)AccessTools.Method(upgradeSound.GetType(),"PlayClickSound").Invoke(upgradeSound,null);
        }
        private void AddCompletedMarker(Button button,Func<bool> completed)
        {
            var marker=PostgameHud.NewRect("Completed upgrade frame",button.transform);
            marker.anchorMin=marker.anchorMax=new Vector2(.5f,.5f);marker.pivot=new Vector2(.5f,.5f);
            // Align the artwork opening with the resource icon, not the full sprite bounds.
            marker.sizeDelta=new Vector2(70,70f*90f/78f);marker.anchoredPosition=new Vector2(0,-7);
            var image=marker.gameObject.AddComponent<Image>();image.sprite=UiIcon("Upgrade Frame Completed","Amber");
            image.preserveAspect=true;image.raycastTarget=false;
            marker.gameObject.SetActive(completed());refresh.Add(()=>marker.gameObject.SetActive(completed()));
        }

    }
    public static class PostgameDebugCommands
    {
        [QFSW.QC.Command("postgame.unlockOrders")]
        public static string UnlockOrders() => PostgameOrders.UnlockOrders();
        [QFSW.QC.Command("postgame.cash")]
        public static string Cash()
        {
            if(!GameIntegration.Ready)return "Load a settlement first.";
            var amber=GameIntegration.Good("Amber");
            GameIntegration.G.StorageService.Store(new Eremite.Model.Good(amber.Name,5000),Eremite.Model.StorageOperationType.Other);
            return "Added 5,000 amber.";
        }
        [QFSW.QC.Command("postgame.unlockExpeditions")]
        public static string UnlockExpeditions()
        {
            if(!GameIntegration.Active)return "Enter postgame first.";
            GameIntegration.State.DebugExpeditionsUnlocked=true;
            return "Expeditions unlocked for this settlement. Rites and hostility unchanged.";
        }
        [QFSW.QC.Command("postgame.advanceExpedition")]
        public static string AdvanceExpedition(float percent=99)
        {
            if(!GameIntegration.Active || !GameIntegration.State.ExpeditionRunning)return "Send an expedition first.";
            if(float.IsNaN(percent)||float.IsInfinity(percent)||percent<0||percent>100)return "Use a percentage from 0 to 100.";
            Progression.TickExpedition((float)(GameIntegration.State.ExpeditionSecondsRemaining*percent/100));
            return $"Advanced {percent}% of the remaining expedition time.";
        }
    }
}
