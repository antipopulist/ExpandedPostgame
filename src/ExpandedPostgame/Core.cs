using System;
using System.Collections.Generic;
using System.Linq;

namespace Reman.ExpandedPostgame
{
    public enum ShieldStage { ForbiddenGlades, Hearths, TradeSupplies, SettlementSupplies }
    public enum RewardKind { BlueprintChoice, WildcardBlueprint, EpicCornerstoneChoice, LegendaryCornerstoneChoice, StormforgedChoice }
    public sealed class Milestone
    {
        public int Id;
        public int Reputation;
        public RewardKind Reward;
        public Milestone(int reputation, RewardKind reward) { Id = reputation; Reputation = reputation; Reward = reward; }
    }

    // Contains no Unity objects, asset IDs, global state, or save writes.
    public static class Rules
    {
        public static int ForbiddenRequired(int total)=>total<=0?0:total/2+1;
        public static int StandingPrice(int purchased)=>100*(Math.Max(0,Math.Min(2,purchased))+1);
        public static int StandingExtensions(int purchased,int highestSaved,int baseCount)=>Math.Max(Math.Max(0,purchased),Math.Max(0,highestSaved-baseCount+1));
        public static int Price(int basePrice, int priorPurchases, bool wildcard = false)
        {
            if (basePrice < 0 || priorPurchases < 0) throw new ArgumentOutOfRangeException();
            int step = wildcard ? 50 : 10;
            int percent = 100 + Math.Min(100, Math.Min(priorPurchases, 100 / step) * step);
            return checked((int)(((long)basePrice * percent + 99) / 100));
        }

        public static double ExtraCycleYears(double postgameYears, double percentage, double cap)
        {
            return Math.Floor(FractionalCycleYears(postgameYears,percentage,cap));
        }
        public static double FractionalCycleYears(double postgameYears,double percentage,double cap)
        {
            RequireFinite(postgameYears); RequireFinite(percentage); RequireFinite(cap);
            return Math.Min(Math.Max(0,cap),Math.Max(0,postgameYears)*Math.Max(0,Math.Min(100,percentage))/100);
        }

        public static int ScaledCost(int amount,double multiplier)
        {
            RequireFinite(multiplier);
            if(amount<0 || multiplier<0)throw new ArgumentOutOfRangeException();
            return checked((int)Math.Ceiling(amount*multiplier));
        }
        public static bool IsDefaultStormMystery(string model) =>
            model == "[SSE] [BIOME] Storm Penalty" || model == "[SSE] [BIOME] Tut 1 Storm Penalty";

        // Individual completed glades, not event counts: multiple events in one glade cannot overcount.
        public static double ShieldReduction(int completedStages, int completedGlades, int totalGlades)
        {
            if (totalGlades < 0 || completedGlades < 0 || completedGlades > totalGlades)
                throw new ArgumentOutOfRangeException();
            double cleared = totalGlades == 0 ? 1 : (double)completedGlades / totalGlades;
            return Math.Max(0, Math.Min(4, completedStages)) / 4.0 * cleared;
        }

        public static int CalmedHostility(int original, double reduction)
        {
            RequireFinite(reduction);
            return (int)Math.Ceiling(Math.Max(0, original) * (1 - Math.Max(0, Math.Min(1, reduction))));
        }

        public static int CalmedHostilityWithReductions(int positive,int negative,double reduction)
        {
            return Math.Max(0,CalmedHostility(positive,reduction)+Math.Min(0,negative));
        }

        public static double Completion(double reputation, int target)
        {
            RequireFinite(reputation);
            if (target <= 0) throw new ArgumentOutOfRangeException(nameof(target));
            return Math.Max(0, Math.Min(1, reputation / target));
        }

        public static int ScaledReward(int maximum, double reputation, int target, bool enabled)
        {
            if (maximum < 0) throw new ArgumentOutOfRangeException(nameof(maximum));
            return enabled ? (int)Math.Floor(maximum * Completion(reputation, target) + 1e-9) : 0;
        }

        public static Milestone[] Milestones(int target)
        {
            if (target <= 0) throw new ArgumentOutOfRangeException(nameof(target));
            var points = new[] {
                new Milestone(1, RewardKind.BlueprintChoice),
                new Milestone(2, RewardKind.WildcardBlueprint),
                new Milestone(3, RewardKind.StormforgedChoice),
                new Milestone(4, RewardKind.BlueprintChoice),
                new Milestone(5, RewardKind.EpicCornerstoneChoice),
                new Milestone(6, RewardKind.LegendaryCornerstoneChoice),
                new Milestone(8, RewardKind.BlueprintChoice),
                new Milestone(10, RewardKind.EpicCornerstoneChoice),
                new Milestone(13, RewardKind.LegendaryCornerstoneChoice)
            };
            int previous = 0;
            foreach (var point in points)
            {
                // Preserve distinct whole-point thresholds where the cap permits them.
                // Tiny custom caps may group rewards, but stable IDs prevent lost claims.
                int scaled = (int)Math.Ceiling(point.Reputation * (double)target / 18);
                point.Reputation = Math.Min(target, Math.Max(previous + 1, scaled));
                previous = point.Reputation;
            }
            return points;
        }

        public static Milestone[] VisibleMilestones(PostgameState state)
        {
            if (state == null || !state.Started || state.Departed || state.ReputationTarget <= 0)
                return new Milestone[0];
            return Milestones(state.ReputationTarget);
        }

        public static string RewardLabel(RewardKind kind)
        {
            switch (kind)
            {
                case RewardKind.BlueprintChoice: return "Blueprint choice";
                case RewardKind.WildcardBlueprint: return "Wildcard blueprint";
                case RewardKind.EpicCornerstoneChoice: return "Cornerstone choice";
                case RewardKind.LegendaryCornerstoneChoice: return "Legendary cornerstone";
                case RewardKind.StormforgedChoice: return "Stormforged choice";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static string RewardColor(RewardKind kind)
        {
            switch (kind)
            {
                case RewardKind.BlueprintChoice: return "#55B9FF";
                case RewardKind.WildcardBlueprint: return "#FFD166";
                case RewardKind.EpicCornerstoneChoice: return "#BC8CFF";
                case RewardKind.LegendaryCornerstoneChoice: return "#FFD166";
                case RewardKind.StormforgedChoice: return "#F22E29";
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static int TradeSlotPrice(int priorPurchases)
        {
            if (priorPurchases == 0) return 100;
            if (priorPurchases == 1) return 300;
            throw new InvalidOperationException("Both additional trade route slots are already unlocked.");
        }

        public static bool IsPublishedRewardText(string text) => !string.IsNullOrWhiteSpace(text) && text.IndexOf("missing key", StringComparison.OrdinalIgnoreCase) < 0 && text.IndexOf("TODO", StringComparison.OrdinalIgnoreCase) < 0;
        private static void RequireFinite(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value)) throw new ArgumentOutOfRangeException(nameof(value));
        }
    }

    [Serializable]
    public sealed class PostgameState
    {
        public int SchemaVersion = 1;
        public string DeliveryFuel;
        public string DeliveryFood;
        public bool DeliveryLuxury;
        public bool VictoryCaptured;
        public bool VictoryPresentationCaptured;
        public Dictionary<string,int> VictoryCurrencies=new Dictionary<string,int>();
        public List<string> VictoryGoals=new List<string>();
        public int VictorySealFragments;
        public List<string> VictoryUnlocks=new List<string>();
        public int BaseXp;
        public Dictionary<string,int> BaseCurrencies = new Dictionary<string,int>();
        public CityOrdersState CityOrders = new CityOrdersState();
        public bool Started;
        public bool Departed;
        public int ReputationTarget;
        public double Reputation;
        public double ElapsedYears;
        public void AdvanceCycleTime(double seconds,double yearDuration)
        {
            if(Started && !Departed && ReputationTarget>0 && Reputation<ReputationTarget && seconds>0 && yearDuration>0)
                ElapsedYears+=seconds/yearDuration;
        }
        public double ExpeditionSecondsRemaining;
        public bool ExpeditionRunning;
        public bool PrestigeExpedition;
        public bool AutoRepeatPrestigeExpeditions;
        public int PrestigeExpeditionsCompleted;
        public List<int> RemovedPrestigeLevels = new List<int>();
        public List<int> PendingPrestigeLevels = new List<int>();
        public List<string> ReversedPrestigeEffects = new List<string>();
        public int[] NextPrestigeLevels(int originalLevel) => Enumerable.Range(1,Math.Max(0,originalLevel))
            .Where(level=>!RemovedPrestigeLevels.Contains(level)).OrderByDescending(level=>level).Take(2).ToArray();
        public void StartPrestigeExpedition(double seconds,int originalLevel)
        {
            var levels=NextPrestigeLevels(originalLevel);
            if(levels.Length==0)throw new InvalidOperationException("No prestige modifiers remain.");
            StartExpedition(seconds);
            PrestigeExpedition=true;
            PendingPrestigeLevels=levels.ToList();
        }
        public void CommitPrestigeExpedition()
        {
            if(!ExpeditionRunning||!PrestigeExpedition||Departed||ExpeditionSecondsRemaining>0||PendingPrestigeLevels.Count==0)
                throw new InvalidOperationException("No completed prestige expedition to commit.");
            foreach(int level in PendingPrestigeLevels)if(!RemovedPrestigeLevels.Contains(level))RemovedPrestigeLevels.Add(level);
            PendingPrestigeLevels.Clear();
            ExpeditionRunning=false;
            PrestigeExpeditionsCompleted++;
        }
        public bool AutoRepeatExpeditions;
        public int ExpeditionsCompleted;
        public List<ShieldStage> Stages = new List<ShieldStage>();
        public List<int> SelectedMilestones = new List<int>();
        public Dictionary<int,int> MilestoneCornerstones = new Dictionary<int,int>();
        public Dictionary<int,int> MilestoneBlueprints = new Dictionary<int,int>();
        public int BlueprintSelections;
        public List<bool> ExperimentalBlueprintQueue=new List<bool>();
        public Dictionary<string,int> LumberjackHarvests=new Dictionary<string,int>();
        public Dictionary<string,int> SustainableHarvests=new Dictionary<string,int>();
        public bool RecordSustainableHarvest(int camp,string resource,int charges)
        {
            string key=camp+"|"+resource;int count;SustainableHarvests.TryGetValue(key,out count);
            count++;bool depleted=count>=Math.Max(1,charges);SustainableHarvests[key]=depleted?0:count;return depleted;
        }
        public Dictionary<int,string> SustainableNodeChoices=new Dictionary<int,string>();
        public Dictionary<int,string> LumberjackTreeChoices=new Dictionary<int,string>();
        public bool RecordLumberjackHarvest(int camp,string resource,int charges)
        {
            string key=camp+"|"+resource;int count;LumberjackHarvests.TryGetValue(key,out count);
            count++;bool felled=count>=Math.Max(1,charges);
            LumberjackHarvests[key]=felled?count-Math.Max(1,charges):count;
            return felled;
        }
        public void QueueBlueprint(bool experimental,int existingPending)
        {
            ReconcileBlueprintQueue(existingPending);
            ExperimentalBlueprintQueue.Add(experimental);
        }
        public void ReconcileBlueprintQueue(int pending)
        {
            pending=Math.Max(0,pending);
            // Native charges are authoritative; stale front entries belong to consumed picks.
            if(ExperimentalBlueprintQueue.Count>pending)
                ExperimentalBlueprintQueue.RemoveRange(0,ExperimentalBlueprintQueue.Count-pending);
            while(ExperimentalBlueprintQueue.Count<pending)ExperimentalBlueprintQueue.Add(false);
        }
        public void ConsumeQueuedBlueprint()
        {
            if(ExperimentalBlueprintQueue.Count>0)ExperimentalBlueprintQueue.RemoveAt(0);
        }
        public void ReconcileBlueprintMarkers(int pending)
        {
            if(MilestoneBlueprints.Count==0)return;
            BlueprintSelections=Math.Max(BlueprintSelections,MilestoneBlueprints.Values.Max()-Math.Max(0,pending));
            foreach(var pair in MilestoneBlueprints)
                if(pair.Value<=BlueprintSelections&&!SelectedMilestones.Contains(pair.Key))SelectedMilestones.Add(pair.Key);
        }

        public List<int> PendingWildcardMilestones = new List<int>();
        public List<int> OutpostChoiceIds = new List<int>();
        public List<int> ClaimedMilestones = new List<int>();
        public Dictionary<string, int> Purchases = new Dictionary<string, int>();
        public Dictionary<string, int> DeliveredGoods = new Dictionary<string, int>();
        public List<string> RemovedMysteries = new List<string>();
        public List<string> AddedMysteries = new List<string>();

        public bool CompleteStage(ShieldStage stage)
        {
            if (!Started || Departed || !Enum.IsDefined(typeof(ShieldStage), stage) || Stages.Contains(stage)) return false;
            Stages.Add(stage);
            return true;
        }

        public bool DebugExpeditionsUnlocked;
        public bool ExpeditionsUnlocked => DebugExpeditionsUnlocked || Stages.Distinct().Count() == 4;
        public bool CanSendExpedition => Started && !Departed && ExpeditionsUnlocked && !ExpeditionRunning;

        public bool CanRepeatExpedition(bool operational,bool eligible,bool supplies)=>AutoRepeatExpeditions&&CanSendExpedition&&operational&&eligible&&supplies;
        public void StartExpedition(double seconds)
        {
            if (!CanSendExpedition || double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0)
                throw new InvalidOperationException("An expedition cannot start now.");
            PrestigeExpedition = false;
            ExpeditionRunning = true;
            ExpeditionSecondsRemaining = seconds;
        }

        // The adapter passes game-time delta, so pause/speed controls behave like native events.
        // A completed timer stays running at zero until mystery replacement commits successfully.
        public bool AdvanceExpedition(double gameSeconds)
        {
            if (double.IsNaN(gameSeconds) || double.IsInfinity(gameSeconds) || gameSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(gameSeconds));
            if (!ExpeditionRunning || Departed) return false;
            ExpeditionSecondsRemaining = Math.Max(0, ExpeditionSecondsRemaining - gameSeconds);
            return ExpeditionSecondsRemaining == 0;
        }

        public void CommitExpedition(string removedMystery, string addedMystery)
        {
            if (!ExpeditionRunning || PrestigeExpedition || Departed || ExpeditionSecondsRemaining > 0 || string.IsNullOrEmpty(removedMystery) || string.IsNullOrEmpty(addedMystery))
                throw new InvalidOperationException("No completed expedition to commit.");
            RemovedMysteries.Add(removedMystery); AddedMysteries.Add(addedMystery);
            ExpeditionRunning = false;
            ExpeditionsCompleted++;
        }
    }
}
