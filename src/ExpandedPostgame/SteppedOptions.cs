using System;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
namespace Reman.ExpandedPostgame
{
    internal static class SteppedOptions
    {
        private static bool normalizing;
        internal static float[] Values(ConfigEntryBase entry) => entry.Definition.Section=="Multipliers"?new[]{.5f,1,2,3,5,10}:entry.Definition.Key=="Postgame time percentage"?new[]{0f,10,25,50,100}:new[]{0f,1,2,3,4,5,6};
        internal static bool Own(ConfigEntryBase entry) => Plugin.Instance!=null && ReferenceEquals(entry.ConfigFile,Plugin.Instance.Config);
        internal static void Normalize()
        {
            if(normalizing)return;normalizing=true;
            try{foreach(var pair in Plugin.Instance.Config)
                if(pair.Value.SettingType==typeof(float))
                {
                    var value=(float)pair.Value.BoxedValue;
                    pair.Value.BoxedValue=Values(pair.Value).OrderBy(v=>Math.Abs(v-value)).First();
                }}finally{normalizing=false;}
        }
    }
    [HarmonyPatch(typeof(global::ModMenuTab),"AddFloatSlider")]
    internal static class SteppedOptionsPatch
    {
        private static bool Prefix(GameObject sliderTemplate,GameObject modSection,ConfigEntryBase entry)
        {
            if(!SteppedOptions.Own(entry))return true;
            var row=UnityEngine.Object.Instantiate(sliderTemplate,modSection.transform);row.name=entry.Definition.Key;
            AccessTools.Method(typeof(global::ModMenuTab),"PopulateToolTip").Invoke(null,new object[]{row,entry});
            var labelTransform=row.transform.Find("Label");
            var localization=labelTransform.GetComponent<Eremite.View.LocalizationText>();
            if(localization!=null){localization.enabled=false;UnityEngine.Object.Destroy(localization);}
            var label=labelTransform.GetComponent<TMP_Text>();
            var slider=row.GetComponentInChildren<Slider>(true);
            slider.onValueChanged.RemoveAllListeners();slider.minValue=0;slider.maxValue=SteppedOptions.Values(entry).Length-1;slider.wholeNumbers=true;
            var controller=row.AddComponent<SteppedOptionRow>();controller.SetUp(entry,slider,label);
            row.SetActive(true);return false;
        }
    }
    internal sealed class SteppedOptionRow : MonoBehaviour
    {
        private ConfigEntryBase entry;private Slider slider;private TMP_Text label;private float[] values;
        private string Format(float value)=>entry.Definition.Section=="Multipliers"?value.ToString("0.#")+"×":entry.Definition.Key=="Postgame time percentage"?value.ToString("0")+"%":value.ToString("0");
        internal void SetUp(ConfigEntryBase config,Slider control,TMP_Text text)
        {
            entry=config;slider=control;label=text;values=SteppedOptions.Values(entry);
            var track=slider.handleRect!=null?slider.handleRect.parent:slider.transform;
            for(int i=0;i<values.Length;i++)
            {
                var notch=PostgameHud.NewRect("Notch "+i,track);
                notch.anchorMin=notch.anchorMax=new Vector2(i/(float)(values.Length-1),.5f);notch.sizeDelta=new Vector2(2,12);
                var image=notch.gameObject.AddComponent<Image>();image.color=new Color(.7f,.58f,.3f);image.raycastTarget=false;
                notch.SetAsFirstSibling();
            }
            slider.onValueChanged.AddListener(index=>{entry.BoxedValue=values[(int)index];Refresh();});Refresh();
        }
        private void OnEnable(){if(entry!=null)Refresh();}
        private void Refresh(){slider.SetValueWithoutNotify(Array.IndexOf(values,(float)entry.BoxedValue));label.text=entry.Definition.Key+" ("+Format((float)entry.BoxedValue)+")";}
    }
}
