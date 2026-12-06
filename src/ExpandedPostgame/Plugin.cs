using System;
using ATS_API.Helpers;
using ATS_API.SaveLoading;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using BepInEx;
using BepInEx.Configuration;

namespace Reman.ExpandedPostgame
{
    [BepInPlugin("reman.expandedpostgame", "Expanded Postgame", "0.1.0")]
    [BepInDependency("API", "3.7.0")]
    public sealed class Plugin : BaseUnityPlugin
    {
        internal static Plugin Instance;
        private Harmony harmony;
        private bool failed;
        internal bool Failed => failed;
        private void LoadedSave(ModSaveData data, SaveFileState status) { GameIntegration.ResetBinding(); }
        internal void Error(Exception error) => Logger.LogError(error);
        internal void Log(string message) => Logger.LogInfo(message);
        internal static int OptionsRevision;
        internal static float Multiplier(string key) => (float)Instance.Config[new ConfigDefinition("Multipliers",key)].BoxedValue;
        internal static int Scale(int amount,string key) => Rules.ScaledCost(amount,Multiplier(key));
        internal static int StageCost(int amount) => Scale(amount,"Hostility stage cost");
        internal static T Setting<T>(string section,string key)
        {
            object value;
            if(section=="Rewards" && key!="Enable extra rewards")
                value=key=="Additional Citadel rewards percentage"?(object)50f:key=="Seal fragments"?5:2;
            else if(section=="Expedition")
                value=key=="Duration in seconds"?(object)(300f*Multiplier("Forest expedition time")):Scale(key=="Purging fire cost"?20:50,"Forest expedition cost");
            else value=Instance.Config[new ConfigDefinition(section,key)].BoxedValue;
            return (T)value;
        }
        private void Awake()
        {
            Config.Bind("Cycle", "Postgame time percentage", 25f,
                new ConfigDescription("Percentage of postgame years added to the cycle when moving on. Rounded down to whole years per settlement; less than one year adds 0. Fractions do not carry over.", new AcceptableValueRange<float>(0, 100)));
            Config.Bind("Cycle", "Maximum added years", 3f,
                new ConfigDescription("Maximum additional cycle years per settlement. The final amount is rounded down to whole years.", new AcceptableValueRange<float>(0, 6)));
            Config.Bind("Rewards", "Enable extra rewards", true, "Grant additional Citadel and cycle rewards for postgame reputation.");
            foreach(var key in new[]{"Hostility stage cost","Forest expedition cost","Forest expedition time","Relic cost","Blueprint cost","Trade upgrade cost"})
                Config.Bind("Multipliers",key,1f,new ConfigDescription("Multiplier of the normal "+key.ToLowerInvariant()+". Resource amounts round up to whole goods.",new AcceptableValueRange<float>(.5f,10f)));
            Instance = this;
            SteppedOptions.Normalize();
            Config.SettingChanged += (_,__)=>{SteppedOptions.Normalize();OptionsRevision++;};
            ModdedSaveManager.ListenForLoadedSaveData(GameIntegration.Id, LoadedSave);
            gameObject.AddComponent<OutpostWindow>();
            gameObject.AddComponent<PostgameCompletion>();
            EventBus.OnInitReferences.AddListener(GameIntegration.RegisterOutpost);
            harmony = new Harmony(GameIntegration.Id);
            harmony.PatchAll(typeof(Plugin).Assembly);
            Logger.LogInfo("Expanded Postgame development build loaded.");
        }
        private void Update()
        {
            if (failed) return;
            try
            {
                GameIntegration.Tick();
                
            }
            catch (Exception exception)
            {
                failed = true;
                Logger.LogError(exception);
                GameIntegration.WindowOpen = false;
            }
        }
        private void OnDestroy()
        {
            EventBus.OnInitReferences.RemoveListener(GameIntegration.RegisterOutpost);
            ModdedSaveManager.StopListeningForLoadedSaveData(GameIntegration.Id, LoadedSave);
            harmony?.UnpatchSelf();
        }
    }
}
