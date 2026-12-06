using System.Collections.Generic;
using System.Linq;
using ATS_API.SaveLoading;
using Eremite.Model;
using Eremite.Model.State;
using Eremite.Services;
using HarmonyLib;
namespace Reman.ExpandedPostgame
{
    internal static class GladeHistory
    {
        internal static List<GladeState> All=new List<GladeState>();
        private static string Key(GladeState g)=>g.fields.Count==0?g.model:g.fields[0].x+":"+g.fields[0].y;
        internal static void Bind()
        {
            var save=ModdedSaveManager.GetSaveData(GameIntegration.Id).CurrentSettlement;
            All=SavedValueReader.Read<List<GladeState>>(save.GetValue("gladeHistory"));
            // Replace unopened records with the live game objects so reveal state stays current.
            foreach(var g in GameIntegration.G.StateService.World.glades)Capture(g);
            foreach(var e in GameIntegration.G.StateService.World.gladesExploration)Capture(e.glade);
            save.SetValue("gladeHistory",All);
        }
        internal static void Capture(GladeState g)
        {
            int index=All.FindIndex(old=>Key(old)==Key(g));
            if(index>=0)All[index]=g;else All.Add(g);
        }
        internal static void AddLegacyCounts(ref int total,ref int done,ref int forbidden,ref int forbiddenDone)
        {
            // Older saves have no location history; native discovery/completion stats survive.
            var stats=GameIntegration.G.StateService.Stats;
            foreach(var level in new[]{DangerLevel.Dangerous,DangerLevel.Forbidden})
            {
                int known=All.Count(g=>g.wasDiscovered&&g.dangerLevel==level);
                int missing=System.Math.Max(0,stats.gladesDiscovered.Count(g=>g.level==level)-known);
                if(missing==0)continue;
                int resolved=stats.relicsResolved.Count(r=>r.isGladeEvent&&GameIntegration.Models.GetRelic(r.model).dangerLevel==level);
                int knownResolved=All.Where(g=>g.wasDiscovered&&g.dangerLevel==level).Sum(g=>g.relics.Count(r=>!r.blocked&&OutpostActions.IsCalmingEvent(GameIntegration.Models.GetRelic(r.name))&&!GameIntegration.G.BuildingsService.Relics.Values.Any(b=>b.state.field==r.field&&!b.state.investigationFinished)));
                int recovered=System.Math.Min(missing,System.Math.Max(0,resolved-knownResolved));
                total+=missing;done+=recovered;
                if(level==DangerLevel.Forbidden){forbidden+=missing;forbiddenDone+=recovered;}
            }
        }
    }
    [HarmonyPatch(typeof(GladesService),"RevealGlade")]
    internal static class RetainRevealedGlades
    {
        private static void Postfix(GladeState glade){if(GameIntegration.State!=null)GladeHistory.Capture(glade);}
    }
}
