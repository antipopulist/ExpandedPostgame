using System;
using System.Linq;
using Reman.ExpandedPostgame;

int checks = 0;
void Eq<T>(T expected, T actual, string label) {
    checks++;
    if (!Equals(expected, actual)) throw new Exception($"{label}: expected {expected}, got {actual}");
}
void Near(double expected, double actual, string label) {
    checks++;
    if (Math.Abs(expected - actual) > 1e-8) throw new Exception($"{label}: expected {expected}, got {actual}");
}
void Throws(Action action, string label) {
    checks++;
    try { action(); } catch (ArgumentException) { return; } catch (InvalidOperationException) { return; }
    throw new Exception(label + " did not reject invalid operation");
}
Near(1, Rules.ExtraCycleYears(4,25,3), "7 normal + 4 postgame advances cycle by 8 total");
Near(3, Rules.ExtraCycleYears(20,25,3), "20 postgame years capped at 3");
Near(0, Rules.ExtraCycleYears(20,0,3), "cycle cost disabled");
Near(2, Rules.ExtraCycleYears(2,100,3), "full rate");
Near(0, Rules.ExtraCycleYears(1,25,3), "fractional years discarded");
Near(1, Rules.ExtraCycleYears(7.6,25,3), "partial second year rounded down");
Near(0, Rules.ExtraCycleYears(3.99,25,3), "under one full year adds zero");
Eq(true, Rules.IsDefaultStormMystery("[SSE] [BIOME] Storm Penalty"), "Looming Darkness deferred");
Eq(true, Rules.IsDefaultStormMystery("[SSE] [BIOME] Tut 1 Storm Penalty"), "tutorial Looming Darkness deferred");
Eq(false, Rules.IsDefaultStormMystery("[SSE] Resolve Fast Drop in Storm"), "other storm mysteries remain eligible");
Near(0, Rules.ExtraCycleYears(-1,25,3), "negative elapsed clamped");
Throws(()=>Rules.ExtraCycleYears(double.NaN,25,3), "invalid time");
for(int stage=0;stage<=4;stage++) Near(stage*.1, Rules.ShieldReduction(stage,4,10), "four of ten glades");
Near(1, Rules.ShieldReduction(4,10,10), "fully calmed forest");
Near(1, Rules.ShieldReduction(4,0,0), "map without dangerous or forbidden glades");
Throws(()=>Rules.ShieldReduction(4,11,10), "cannot overcount glades");
Eq(0, Rules.CalmedHostility(999999,1), "full shield neutralizes future increases");
Eq(90, Rules.CalmedHostility(100,.1), "partial shield");
Eq(0, Rules.CalmedHostility(-100,.4), "no negative hostility");
foreach(var price in new[]{25,50,100,150}) {
 Eq(price,Rules.Price(price,0),"first purchase");
 Eq(price*2,Rules.Price(price,10),"price capped");
 Eq(price*2,Rules.Price(price,int.MaxValue),"large purchase counter safe");
}
Eq(28,Rules.Price(25,1),"fractional amber rounded up");
Eq(150,Rules.Price(150,0,true),"first wildcard");
Eq(225,Rules.Price(150,1,true),"second wildcard");
Eq(300,Rules.Price(150,2,true),"third wildcard");
Eq(300,Rules.Price(150,20,true),"wildcard cap");
Eq(100,Rules.TradeSlotPrice(0),"first trade slot");
Eq(300,Rules.TradeSlotPrice(1),"second trade slot");
Throws(()=>Rules.TradeSlotPrice(2),"third trade slot blocked");
Eq(0,Rules.ScaledReward(5,0,18,true),"no progress no rewards");
Eq(2,Rules.ScaledReward(5,9,18,true),"partial fragments rounded down");
Eq(5,Rules.ScaledReward(5,18,18,true),"complete fragments");
Eq(5,Rules.ScaledReward(5,999,18,true),"rewards capped");
Eq(0,Rules.ScaledReward(5,18,18,false),"rewards toggle");
var milestones=Rules.Milestones(18);
Eq("1,2,3,4,5,6,8,10,13",string.Join(",",milestones.Select(x=>x.Reputation)),"18-point schedule has no 16/18 rewards");
Eq("1,2,3,4,5,6,7,8,9",string.Join(",",Rules.Milestones(12).Select(x=>x.Reputation)),"12-point schedule");
Eq("1,2,3,4,5,6,7,8,11",string.Join(",",Rules.Milestones(14).Select(x=>x.Reputation)),"14-point schedule");
foreach(var cap in Enumerable.Range(1,36)) {
 var rewards=Rules.Milestones(cap);
 Eq(9,rewards.Length,"all reward choices retained at cap " + cap);
 Eq(9,rewards.Select(x=>x.Id).Distinct().Count(),"stable unique reward IDs");
 Eq(true,rewards.All(x=>x.Reputation>=1 && x.Reputation<=cap),"all milestones reachable");
 Eq(1,rewards.Count(x=>x.Reward==RewardKind.WildcardBlueprint),"only original wildcard remains");
 Eq(1,rewards.Count(x=>x.Reward==RewardKind.StormforgedChoice),"only original Stormforged remains");
 if(cap>=12) {
  Eq(9,rewards.Select(x=>x.Reputation).Distinct().Count(),"distinct thresholds for standard difficulties");
  Eq(true,rewards.Last().Reputation<cap,"no extra cap reward");
 }
}
Eq(0,Rules.VisibleMilestones(null).Length,"no markers without settlement");
var preview=new PostgameState{ReputationTarget=18};
Eq(0,Rules.VisibleMilestones(preview).Length,"no markers before postgame");
preview.Started=true;
Eq(9,Rules.VisibleMilestones(preview).Length,"markers after launching postgame");
preview.Departed=true;
Eq(0,Rules.VisibleMilestones(preview).Length,"no markers after departure");
Eq(4,Enum.GetValues<RewardKind>().Select(Rules.RewardColor).Distinct().Count(),"wildcard and legendary share gold");
Eq(Rules.RewardColor(RewardKind.LegendaryCornerstoneChoice),Rules.RewardColor(RewardKind.WildcardBlueprint),"gold wildcard");
Eq("#F22E29",Rules.RewardColor(RewardKind.StormforgedChoice),"red Stormforged");
foreach(var text in new[]{"TODO NAME","TODO DESC",">Missing key<","",null}) Eq(false,Rules.IsPublishedRewardText(text),"reject unfinished reward text");
Eq(true,Rules.IsPublishedRewardText("Woodcutters work 15% faster."),"allow published text");
var state=new PostgameState();
Eq(false,state.CompleteStage(ShieldStage.Hearths),"no pre-victory claims");
state.Started=true;
foreach(var stage in new[]{ShieldStage.TradeSupplies,ShieldStage.ForbiddenGlades,ShieldStage.SettlementSupplies,ShieldStage.Hearths}) {
 Eq(true,state.CompleteStage(stage),"any-order stage completion");
 Eq(false,state.CompleteStage(stage),"stage completion idempotent");
}
Eq(true,state.CanSendExpedition,"all four stages unlock expeditions");
state.StartExpedition(300);
Throws(()=>state.StartExpedition(300),"only one expedition");
Eq(false,state.AdvanceExpedition(0),"paused timer");
Eq(false,state.AdvanceExpedition(299),"timer not finished");
Eq(true,state.AdvanceExpedition(1),"five-minute timer");
Eq(false,state.CanSendExpedition,"must commit replacement before next expedition");
state.CommitExpedition("negative-a","positive-a");
Throws(()=>state.CommitExpedition("negative-a","positive-a"),"cannot double-complete expedition");
Eq(1,state.ExpeditionsCompleted,"one completed expedition");
state.Departed=true;
Eq(false,state.CanSendExpedition,"no expedition after departure");
// Save-shaped field serialization checks: timers, ledgers and price counters survive reload.
state.Departed=false; state.ReputationTarget=18; state.Reputation=6.5;
state.Purchases["wildcard"]=2; state.ClaimedMilestones.Add(6); state.OutpostChoiceIds.Add(1234);
state.StartExpedition(300); state.AdvanceExpedition(123);
state.SelectedMilestones.Add(1); state.MilestoneCornerstones[6]=1234; state.MilestoneBlueprints[4]=3; state.BlueprintSelections=1; state.PendingWildcardMilestones.Add(2);
state.DeliveryFuel="coal-test";state.DeliveryFood=null;state.DeliveryLuxury=true;
var jsonOptions=new System.Text.Json.JsonSerializerOptions { IncludeFields=true };
var saved=System.Text.Json.JsonSerializer.Serialize(state,jsonOptions);
var restored=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(saved,jsonOptions)!;
Near(177,restored.ExpeditionSecondsRemaining,"saved expedition remaining time");
Eq(false,restored.CanSendExpedition,"reload cannot dispatch overlapping expedition");
Eq(300,Rules.Price(150,restored.Purchases["wildcard"],true),"saved purchase price cap");
Eq(true,restored.ClaimedMilestones.Contains(6),"saved reward ledger");
Eq(true,restored.OutpostChoiceIds.Contains(1234),"saved custom choice identity");
Eq(false,restored.CompleteStage(ShieldStage.Hearths),"reload cannot reclaim stage");
Near(6.5,restored.Reputation,"saved reputation");
Eq(true,restored.SelectedMilestones.Contains(1),"selected milestone survives reload");
Eq(false,restored.SelectedMilestones.Contains(6),"earned but unselected reward stays visible");
Eq(1234,restored.MilestoneCornerstones[6],"cornerstone choice identity survives reload");
Eq(3,restored.MilestoneBlueprints[4],"blueprint queue position survives reload");
Eq(true,restored.PendingWildcardMilestones.Contains(2),"unselected wildcard survives reload");
Eq("coal-test",restored.DeliveryFuel,"chosen fuel survives reload");
Eq<string>(null,restored.DeliveryFood,"mixed food survives reload");
Eq(true,restored.DeliveryLuxury,"luxury pack choice survives reload");
var debugExpedition = new PostgameState { Started=true };
Eq(false,debugExpedition.CanSendExpedition,"expedition initially locked");
debugExpedition.DebugExpeditionsUnlocked=true;
Eq(true,debugExpedition.CanSendExpedition,"debug unlock bypasses only rite gate");
Eq(0,debugExpedition.Stages.Count,"debug unlock completes no rites");
debugExpedition.StartExpedition(300);
debugExpedition.AdvanceExpedition(297);
Near(3,debugExpedition.ExpeditionSecondsRemaining,"99 percent expedition advance");
Eq(false,debugExpedition.CanSendExpedition,"debug unlock prevents overlapping expedition");
foreach(var multiplier in new[]{.5,1,2,3,5,10})
{
    Eq((int)(50*multiplier),Rules.ScaledCost(50,multiplier),"expedition and offering multiplier");
    Eq((int)(40*multiplier),Rules.ScaledCost(40,multiplier),"relic multiplier");
    Eq((int)(300*multiplier),Rules.ScaledCost(300,multiplier),"trade and wildcard multiplier");
}
Eq(13,Rules.ScaledCost(25,.5),"half luxury packs round up");
Eq(22,Rules.ScaledCost(Rules.Price(40,1,false),.5),"multiplier preserves price escalation");
var markerState=new PostgameState();
markerState.MilestoneBlueprints[1]=1;markerState.MilestoneBlueprints[4]=2;
markerState.SelectedMilestones.Add(2); // Wildcard chosen before either normal blueprint.
markerState.ReconcileBlueprintMarkers(2);
Eq(false,markerState.SelectedMilestones.Contains(1),"wildcard does not consume normal blueprint marker");
markerState.ReconcileBlueprintMarkers(1);
Eq(true,markerState.SelectedMilestones.Contains(1),"first normal blueprint marker consumed");
Eq(false,markerState.SelectedMilestones.Contains(4),"second marker stays while queued");
markerState.ReconcileBlueprintMarkers(0);
Eq(true,markerState.SelectedMilestones.Contains(4),"second normal blueprint marker consumed");
Near(.25,Rules.FractionalCycleYears(1,25,3),"cycle progress shows quarter year");
Near(1.75,Rules.FractionalCycleYears(7,25,3),"cycle progress preserves fraction");
Near(1,Rules.ExtraCycleYears(7,25,3),"cycle payment still rounds down");
Near(3,Rules.FractionalCycleYears(20,25,3),"cycle progress capped");
Near(0,Rules.FractionalCycleYears(7,0,3),"cycle progress disabled");
Eq(156,Rules.CalmedHostility(249,.375),"screenshot hostility total includes calming");
Eq(300,Rules.CalmedHostilityWithReductions(1000,-200,.5),"calming uses positive hostility");
Eq(100,Rules.CalmedHostilityWithReductions(1000,-400,.5),"other reductions remain full strength");
Eq(0,Rules.CalmedHostilityWithReductions(1554,-1305,.375),"screenshot positive-first calming floors final total");
Eq(800,Rules.CalmedHostilityWithReductions(1000,-200,0),"no rites preserves other reductions");
Eq(0,Rules.CalmedHostilityWithReductions(1000,-200,1),"full calming remains zero");
foreach(var target in new[]{12,14,18})
{
    var clock=new PostgameState{Started=true,ReputationTarget=target,Reputation=target-1};
    clock.AdvanceCycleTime(360,720);
    Near(.5,clock.ElapsedYears,"cycle clock advances before completion");
    clock.Reputation=target;clock.AdvanceCycleTime(7200,720);
    Near(.5,clock.ElapsedYears,"full gold reputation freezes cycle time");
    var reloadedClock=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(clock,jsonOptions),jsonOptions)!;
    reloadedClock.AdvanceCycleTime(720,720);
    Near(.5,reloadedClock.ElapsedYears,"completed cycle clock remains frozen after reload");
}
var experimentalQueue=new PostgameState();
experimentalQueue.QueueBlueprint(true,1);
Eq(false,experimentalQueue.ExperimentalBlueprintQueue[0],"existing ordinary choice remains first");
Eq(true,experimentalQueue.ExperimentalBlueprintQueue[1],"experimental follows ordinary choice");
experimentalQueue.ConsumeQueuedBlueprint();
Eq(true,experimentalQueue.ExperimentalBlueprintQueue[0],"experimental selected after ordinary consumed");
experimentalQueue.QueueBlueprint(false,1);
var restoredExperimental=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(experimentalQueue,jsonOptions),jsonOptions)!;
Eq(true,restoredExperimental.ExperimentalBlueprintQueue[0],"experimental queue survives reload");
restoredExperimental.ConsumeQueuedBlueprint();
Eq(false,restoredExperimental.ExperimentalBlueprintQueue[0],"ordinary choice behind experimental survives reload");
Eq(150,Rules.Price(150,0,false),"experimental initial price");
Eq(165,Rules.Price(150,1,false),"experimental second price");
Eq(180,Rules.Price(150,2,false),"experimental third price");
Eq(300,Rules.Price(150,10,false),"experimental cap at ten purchases");
Eq(300,Rules.Price(150,20,false),"experimental price stays capped");
var grove=new PostgameState();
Eq(false,grove.RecordLumberjackHarvest(1,"oak",2),"tree perks wait for full charges");
Eq(false,grove.RecordLumberjackHarvest(2,"oak",2),"separate huts retain separate trees");
Eq(false,grove.RecordLumberjackHarvest(1,"pine",3),"biome tree charges remain separate");
var reloadedGrove=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(grove,jsonOptions),jsonOptions)!;
Eq(true,reloadedGrove.RecordLumberjackHarvest(1,"oak",2),"partial tree survives reload");
Eq(false,reloadedGrove.RecordLumberjackHarvest(1,"oak",2),"next tree starts a fresh cycle");
Eq(true,reloadedGrove.RecordLumberjackHarvest(2,"oak",2),"second hut resumes its own progress");
Eq(true,reloadedGrove.RecordLumberjackHarvest(3,"single",1),"single charge tree triggers once");
foreach(double radius in new[]{3.0,4.0,5.5,6.0})
foreach(var entrance in new[]{(1.5,-.5),(1.5,2.5),(-.5,1.5),(2.5,1.5)})
{
    var groveLayout=new LumberjackGroveLayout(radius,2,2,entrance.Item1,entrance.Item2);
    Eq((int)Math.Ceiling(radius)*2,groveLayout.Side,"grove bounds contain radius");
    Eq(true,groveLayout.Trees.Count(t=>t)>20,"grove has many decorative tree tiles");
    var corridor=new List<(int x,int y)>();
    for(int y=0;y<groveLayout.Side;y++)for(int x=0;x<groveLayout.Side;x++)
    {
        int index=y*groveLayout.Side+x;
        if(groveLayout.Trees[index])
        {
            Eq(false,groveLayout.InCore(x,y),"trees do not overlap central hut");
            Eq(false,groveLayout.Passage[index],"tree tiles never obstruct exit");
            double dx=x+.5-groveLayout.Side/2.0,dy=y+.5-groveLayout.Side/2.0;
            Eq(true,dx*dx+dy*dy<radius*radius,"trees remain inside requested radius");
        }
        if(groveLayout.Passage[index])corridor.Add((x,y));
    }
    Eq(true,corridor.Any(c=>c.x==0||c.y==0||c.x==groveLayout.Side-1||c.y==groveLayout.Side-1),"corridor reaches outside boundary");
    Eq(true,corridor.Select(c=>c.x).Distinct().Count()==1||corridor.Select(c=>c.y).Distinct().Count()==1,"corridor is one tile wide");
    Eq(corridor.Count-1,corridor.Max(c=>c.x)-corridor.Min(c=>c.x)+corridor.Max(c=>c.y)-corridor.Min(c=>c.y),"corridor has no gaps");
}
var treeSelection=new PostgameState();treeSelection.LumberjackTreeChoices[17]="local-tree-b";
var savedTreeSelection=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(treeSelection,jsonOptions),jsonOptions)!;
Eq("local-tree-b",savedTreeSelection.LumberjackTreeChoices[17],"chosen tree persists per hut");
foreach(var pair in new[]{(0,0),(1,1),(2,2),(3,2),(4,3),(5,3),(6,4)})
    Eq(pair.Item2,Rules.ForbiddenRequired(pair.Item1),"forbidden majority "+pair.Item1);
Eq(100,Rules.StandingPrice(0),"first standing cost");
Eq(200,Rules.StandingPrice(1),"second standing cost");
Eq(300,Rules.StandingPrice(2),"third standing cost");
Eq(0,Rules.StandingExtensions(0,5,6),"native standing cap");
Eq(3,Rules.StandingExtensions(3,5,6),"three purchased standing tiers");
Eq(3,Rules.StandingExtensions(0,8,6),"high saved standing before mod state binds");
var repeat=new PostgameState{Started=true,DebugExpeditionsUnlocked=true,AutoRepeatExpeditions=true};
Eq(true,repeat.CanRepeatExpedition(true,true,true),"repeat ready");
repeat.StartExpedition(1);
Eq(false,repeat.CanRepeatExpedition(true,true,true),"no concurrent auto expedition");
repeat.AdvanceExpedition(1);repeat.CommitExpedition("negative","positive");
Eq(true,repeat.CanRepeatExpedition(true,true,true),"repeat after committed replacement");
Eq(false,repeat.CanRepeatExpedition(true,true,false),"repeat stops without supplies");
Eq(false,repeat.CanRepeatExpedition(true,false,true),"repeat stops without eligible mysteries");
Eq(false,repeat.CanRepeatExpedition(false,true,true),"repeat needs outpost");
var restoredRepeat=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(repeat,jsonOptions),jsonOptions)!;
Eq(true,restoredRepeat.AutoRepeatExpeditions,"repeat setting survives reload");
repeat.AutoRepeatExpeditions=false;
Eq(false,repeat.CanRepeatExpedition(true,true,true),"manual repeat off");
var renewable=new PostgameState();renewable.SustainableNodeChoices[9]="large-roots";
Eq(false,renewable.RecordSustainableHarvest(9,"large-roots",2),"renewable depletion waits for node charges");
Eq(false,renewable.RecordSustainableHarvest(9,"large-berries",3),"changing node retains separate depletion counts");
var renewableReload=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(renewable,jsonOptions),jsonOptions)!;
Eq("large-roots",renewableReload.SustainableNodeChoices[9],"renewable node choice survives save");
Eq(true,renewableReload.RecordSustainableHarvest(9,"large-roots",2),"renewable depletion resumes after reload");
Eq(false,renewableReload.RecordSustainableHarvest(9,"large-roots",2),"renewable depletion resets for next node");
Eq(false,renewableReload.RecordSustainableHarvest(10,"large-roots",2),"renewable buildings track independent charges");
// Every difficulty removes tiers top-down, two per shared expedition, and survives reload.
for(int difficulty=0;difficulty<=20;difficulty++)
{
    var expedition=new PostgameState{Started=true,DebugExpeditionsUnlocked=true,AutoRepeatPrestigeExpeditions=true};
    int remaining=difficulty;
    while(remaining>0)
    {
        var next=expedition.NextPrestigeLevels(difficulty);
        Eq(remaining,next[0],"highest prestige tier first");
        Eq(Math.Min(2,remaining),next.Length,"two tiers per expedition");
        expedition.StartPrestigeExpedition(300,difficulty);
        Throws(()=>expedition.StartExpedition(300),"forest cannot overlap prestige");
        Throws(()=>expedition.StartPrestigeExpedition(300,difficulty),"prestige cannot overlap prestige");
        Throws(()=>expedition.CommitPrestigeExpedition(),"cannot complete early");
        expedition.AdvanceExpedition(150);
        expedition=System.Text.Json.JsonSerializer.Deserialize<PostgameState>(System.Text.Json.JsonSerializer.Serialize(expedition,jsonOptions),jsonOptions)!;
        Eq(true,expedition.PrestigeExpedition,"saved expedition kind");
        Eq(true,expedition.AutoRepeatPrestigeExpeditions,"saved prestige repeat");
        Eq(string.Join(",",next),string.Join(",",expedition.PendingPrestigeLevels),"saved exact targets");
        Near(150,expedition.ExpeditionSecondsRemaining,"saved shared timer");
        expedition.AdvanceExpedition(150);
        Throws(()=>expedition.CommitExpedition("a","b"),"prestige cannot commit mystery");
        expedition.CommitPrestigeExpedition();
        Throws(()=>expedition.CommitPrestigeExpedition(),"prestige cannot commit twice");
        remaining-=next.Length;
    }
    Eq(difficulty,expedition.RemovedPrestigeLevels.Distinct().Count(),"all tiers handled once");
    Eq((difficulty+1)/2,expedition.PrestigeExpeditionsCompleted,"prestige expedition total");
    Throws(()=>expedition.StartPrestigeExpedition(300,difficulty),"no remaining tiers or non-prestige difficulty");
    Eq(false,expedition.ExpeditionRunning,"exhausted request leaves slot free");
    expedition.StartExpedition(300);
    Eq(false,expedition.PrestigeExpedition,"forest resets kind after prestige");
    Throws(()=>expedition.StartPrestigeExpedition(300,20),"prestige cannot overlap forest");
    expedition.AdvanceExpedition(300);
    Throws(()=>expedition.CommitPrestigeExpedition(),"forest cannot commit prestige");
    expedition.CommitExpedition("a","b");
}
var legacy=System.Text.Json.JsonSerializer.Deserialize<PostgameState>("{\"Started\":true,\"ExpeditionRunning\":true,\"ExpeditionSecondsRemaining\":42}",jsonOptions)!;
Eq(false,legacy.PrestigeExpedition,"legacy saves retain forest expedition");
Eq(0,legacy.RemovedPrestigeLevels.Count,"legacy saves initialize prestige ledger");
// Postgame order schedules and choices are deterministic and independent of cycle-time caps.
for(int seed=0;seed<100;seed++)
{
    var city=new CityOrdersState();city.Initialize(seed);
    Eq(5,city.Orders.Count,"exactly five postgame orders");
    Eq(1,city.Orders[0].Choices.Count,"intro has one choice");
    Eq(CityOrder.Outpost,city.Orders[0].Choices[0],"intro always Outpost");
    Eq(4,city.Orders.Skip(1).Take(2).SelectMany(o=>o.Choices).Distinct().Count(),"unique medium choices");
    Eq(true,city.Orders.Skip(1).Take(2).SelectMany(o=>o.Choices).All(k=>CityOrdersData.Tier(k)==1),"medium pool only");
    Eq(4,city.Orders.Skip(3).SelectMany(o=>o.Choices).Distinct().Count(),"unique hard choices");
    Eq(true,city.Orders.Skip(3).SelectMany(o=>o.Choices).All(k=>CityOrdersData.Tier(k)==2),"hard pool only");
    city.Initialize(seed+1);Eq(5,city.Orders.Count,"reload never rerolls or appends");
    Eq(false,city.Pick(0,0),"locked order cannot be picked");
    city.Advance(29,720);Eq(false,city.Orders[0].Unlocked,"intro not early");
    city.Advance(1,720);Eq(true,city.Orders[0].Unlocked,"intro at 30 seconds");
    Eq(true,city.Pick(0,0),"intro accepts its single choice");Eq(false,city.Pick(0,0),"cannot repick");
    city.Advance(689,720);Eq(false,city.Orders[1].Unlocked,"medium not early");
    city.Advance(1,720);Eq(true,city.Orders[1].Unlocked&&city.Orders[2].Unlocked,"two medium at one year");
    Eq(false,city.Orders[3].Unlocked,"hard still locked");
    city.Advance(720,720);Eq(true,city.Orders[3].Unlocked&&city.Orders[4].Unlocked,"two hard at two years");
    var reloaded=System.Text.Json.JsonSerializer.Deserialize<CityOrdersState>(System.Text.Json.JsonSerializer.Serialize(city,jsonOptions),jsonOptions)!;
    Eq(string.Join(",",city.Orders.SelectMany(o=>o.Choices)),string.Join(",",reloaded.Orders.SelectMany(o=>o.Choices)),"saved exact choices");
    Near(2,reloaded.Years,"saved arrival clock");Eq(0,reloaded.Orders[0].Selection,"saved selected option");
}
foreach(var kind in new[]{CityOrder.Population,CityOrder.FoodNeeds,CityOrder.Hostility,CityOrder.Services,CityOrder.Clothing,CityOrder.Resolve})
{
    var order=new CityOrderRecord{Choices=new System.Collections.Generic.List<CityOrder>{kind},Unlocked=true,Selection=0};
    double duration=CityOrdersData.Duration(kind);
    order.Observe(100,true,duration-1);Eq(false,order.ConditionMet,"timed order needs full duration");
    order.Observe(100,false,1);Near(0,order.HeldSeconds,"broken condition resets consecutive time");
    order.Observe(100,true,duration/2);
    order=System.Text.Json.JsonSerializer.Deserialize<CityOrderRecord>(System.Text.Json.JsonSerializer.Serialize(order,jsonOptions),jsonOptions)!;
    order.Observe(100,true,duration/2);Eq(true,order.ConditionMet,"timed progress persists through reload");
    order.Observe(0,false,1);Eq(true,order.ConditionMet,"earned timed completion remains claimable");
}
var costs=new CityOrdersState{Sales=200,Shopping=300};costs.Initialize(8);
costs.Orders[3].Choices=new System.Collections.Generic.List<CityOrder>{CityOrder.Sales,CityOrder.Shopping};costs.Orders[3].Unlocked=true;
costs.Pick(3,1);Near(300,costs.Orders[3].Baseline,"shop objective starts from acceptance");
var delivery=new CityOrderRecord{Choices=new System.Collections.Generic.List<CityOrder>{CityOrder.Packs},Selection=0};
delivery.Observe(50,true,0);delivery.DeliveryPaid=true;delivery.RewardsPaid=2;
delivery.Observe(0,false,0);Eq(true,delivery.ConditionMet,"paid delivery stays claimable after partial reward failure");
delivery=System.Text.Json.JsonSerializer.Deserialize<CityOrderRecord>(System.Text.Json.JsonSerializer.Serialize(delivery,jsonOptions),jsonOptions)!;
Eq(true,delivery.DeliveryPaid,"delivery payment persists");Eq(2,delivery.RewardsPaid,"reward receipt persists");
var firstRewards=CityOrderRewards.For(CityOrder.Outpost);
Eq("Amber",firstRewards[0].Good,"intro amber reward");Eq(75,firstRewards[0].Amount,"intro amber halved");
Eq("Simple Tools",firstRewards[1].Good,"intro tools reward");Eq(25,firstRewards[1].Amount,"intro tools halved");
Eq(RewardKind.BlueprintChoice,firstRewards[2].Choice.Value,"intro normal choice, not wildcard");
Eq(1,CityOrderRewards.Reputation,"all orders grant exactly one reputation");
foreach(CityOrder kind in Enum.GetValues(typeof(CityOrder)))
{
    var rewards=CityOrderRewards.For(kind);Eq(3,rewards.Length,"three visible rewards per order");
    Eq(true,rewards.Take(2).All(r=>!string.IsNullOrEmpty(r.Good)&&r.Amount>0),"positive goods rewards");
    Eq(true,rewards[2].Choice.HasValue,"one choice reward");
    Eq(false,rewards.Any(r=>r.Choice==RewardKind.WildcardBlueprint),"no arbitrary blueprint rewards");
}
Eq(17,Enum.GetValues(typeof(CityOrder)).Cast<CityOrder>().Select(k=>string.Join("|",CityOrderRewards.For(k).Select(r=>r.Good+":"+r.Amount+":"+r.Choice))).Distinct().Count(),"each objective has a distinct thematic reward package");
Eq(200,CityOrderRewards.For(CityOrder.Packs)[0].Amount,"medium amber reduced");
Eq(50,CityOrderRewards.For(CityOrder.Packs)[1].Amount,"medium tools reduced");
Eq(100,CityOrderRewards.For(CityOrder.Housing)[0].Amount,"housing planks unchanged");
Eq(75,CityOrderRewards.For(CityOrder.Housing)[1].Amount,"housing bricks unchanged");
Eq(250,CityOrderRewards.For(CityOrder.Sales)[0].Amount,"hard sales amber halved");
Eq(300,CityOrderRewards.For(CityOrder.Standing6)[0].Amount,"hard standing amber halved");
Eq(true,new CityOrderRecord().Tracked,"new orders tracked by default");
delivery.Tracked=false;
var trackedCopy=System.Text.Json.JsonSerializer.Deserialize<CityOrderRecord>(System.Text.Json.JsonSerializer.Serialize(delivery,jsonOptions),jsonOptions)!;
Eq(false,trackedCopy.Tracked,"tracking preference persists");
var staleBlueprints=new PostgameState();
staleBlueprints.ExperimentalBlueprintQueue.AddRange(new[]{false,true});
staleBlueprints.ReconcileBlueprintQueue(1);
Eq(1,staleBlueprints.ExperimentalBlueprintQueue.Count,"stale consumed entries removed");
Eq(true,staleBlueprints.ExperimentalBlueprintQueue[0],"pending experimental survives repair");
staleBlueprints.QueueBlueprint(true,0);
Eq(1,staleBlueprints.ExperimentalBlueprintQueue.Count,"new purchase after empty native queue");
Eq(true,staleBlueprints.ExperimentalBlueprintQueue[0],"experimental purchase is next when no rolls pending");
staleBlueprints.QueueBlueprint(false,1);
Eq(false,staleBlueprints.ExperimentalBlueprintQueue[1],"normal purchase keeps its own type");
Console.WriteLine($"PASS: {checks} Expanded Postgame core checks.");
