using System;
using System.Collections.Generic;
using System.Linq;
using Eremite.Model;
using Eremite.Model.Effects;
using Eremite.Services;
using HarmonyLib;

namespace Reman.ExpandedPostgame
{
    internal sealed class PrestigeExpeditions : Serviceable
    {
        private static PostgameState State => GameIntegration.State;
        internal static int Level => GameIntegration.G.BiomeService.Difficulty.isAscension
            ? GameIntegration.G.BiomeService.Difficulty.ascensionIndex+1 : 0;
        internal static bool Available => State.NextPrestigeLevels(Level).Length>0;
        internal static string NextLabel => string.Join(" + ",State.NextPrestigeLevels(Level).Select(n=>"P"+n));
        internal static string Description => "Deactivate the two highest remaining prestige modifiers."
            +(Available?"\nNext: "+NextLabel:"")+"\nCompleted: "+State.PrestigeExpeditionsCompleted;

        private static EffectModel[] EffectsFor(int level)
        {
            if(level<=1)return Array.Empty<EffectModel>();
            var current=Settings.difficulties.FirstOrDefault(d=>d.isAscension&&d.ascensionIndex==level-1);
            var previous=Settings.difficulties.FirstOrDefault(d=>d.isAscension&&d.ascensionIndex==level-2);
            if(current==null||previous==null)throw new InvalidOperationException("Missing prestige tier "+level);
            var prior=new HashSet<string>(previous.modifiers.Select(m=>m.Name));
            var effects=current.modifiers.Where(m=>!prior.Contains(m.Name)).Select(m=>m.effect).ToArray();
            if(effects.Length==0)throw new InvalidOperationException("No effects found for prestige tier "+level);
            return effects;
        }

        internal static bool IsDisabled(EffectModel effect)
        {
            return effect!=null && GameIntegration.Active && State.RemovedPrestigeLevels
                .Where(level=>level>1).Any(level=>EffectsFor(level).Any(candidate=>candidate.Name==effect.Name));
        }

        internal static void ValidateNext()
        {
            foreach(int level in State.NextPrestigeLevels(Level))foreach(var effect in EffectsFor(level))Validate(effect);
        }
        private static void Validate(EffectModel effect)
        {
            if(effect is CompositeEffectModel composite){foreach(var child in composite.rewards)Validate(child);return;}
            if(effect is HookedEffectModel hooked){foreach(var child in hooked.instantEffects)Validate(child);return;}
            if(effect is ExtraReputationPickEffectModel pick&&pick.remove)return;
            var method=AccessTools.Method(effect.GetType(),"OnRemove");
            if(method==null||method.DeclaringType==typeof(EffectModel))
                throw new InvalidOperationException("Prestige effect has no reversal: "+effect.Name+" ("+effect.GetType().Name+")");
        }
        internal static void Complete()
        {
            foreach(int level in State.PendingPrestigeLevels)
            {
                foreach(var effect in EffectsFor(level))Reverse(effect,"P"+level+"/"+effect.Name,EffectContextType.None,null);
                ReverseConditions(level);
            }
            var removed=string.Join(" + ",State.PendingPrestigeLevels.Select(n=>"P"+n));
            State.CommitPrestigeExpedition();
            Plugin.Instance.Log("Prestige expedition completed: "+removed);
            GameIntegration.Message="";
        }
        private static void ReverseConditions(int level)
        {
            // Blight difficulty is copied into Conditions at map creation, not applied by the empty P11 effect.
            string receipt="P"+level+"/conditions";
            if(level<=1||State.ReversedPrestigeEffects.Contains(receipt))return;
            var current=Settings.difficulties.First(d=>d.isAscension&&d.ascensionIndex==level-1);
            var previous=Settings.difficulties.First(d=>d.isAscension&&d.ascensionIndex==level-2);
            var conditions=GameIntegration.G.StateService.Conditions;
            if(current.blightFootprintRate!=previous.blightFootprintRate&&current.blightFootprintRate>0)
                conditions.blightFootprintRate*=previous.blightFootprintRate/current.blightFootprintRate;
            if(current.blightCorruptionRate!=previous.blightCorruptionRate&&current.blightCorruptionRate>0)
                conditions.blightCorruptionRate*=previous.blightCorruptionRate/current.blightCorruptionRate;
            State.ReversedPrestigeEffects.Add(receipt);
        }
        private static void Reverse(EffectModel effect,string receipt,EffectContextType context,string model)
        {
            if(State.ReversedPrestigeEffects.Contains(receipt))return;
            if(effect is CompositeEffectModel composite)
            {
                for(int i=0;i<composite.rewards.Length;i++)Reverse(composite.rewards[i],receipt+"/"+i,
                    composite.GetNestedContextType(context),composite.GetNestedContextModel(context,model));
            }
            else if(effect is HookedEffectModel hooked)
            {
                for(int i=0;i<hooked.instantEffects.Length;i++)Reverse(hooked.instantEffects[i],receipt+"/instant/"+i,
                    hooked.GetNestedContextType(context),hooked.GetNestedContextModel(context,model));
                GameIntegration.G.StateService.HookedEffects.toRemove.Add(new KeyValuePair<string,int>(effect.Name,0));
            }
            else if(effect is ExtraReputationPickEffectModel pick&&pick.remove)
                OutpostActions.Grant(RewardKind.BlueprintChoice);
            else
            {
                Validate(effect);
                // Prestige effects were consumed as non-perks. Reverse their state without touching player perks.
                AccessTools.Method(effect.GetType(),"OnRemove").Invoke(effect,new object[]{context,model,0});
            }
            State.ReversedPrestigeEffects.Add(receipt);
        }
    }
}
