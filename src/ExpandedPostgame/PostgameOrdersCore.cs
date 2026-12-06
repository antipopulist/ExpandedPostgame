using System;
using System.Collections.Generic;
using System.Linq;
namespace Reman.ExpandedPostgame
{
    public enum CityOrder { Outpost, Calm, Rites, Housing, Population, FoodNeeds, Standing4, Packs,
        Sales, Shopping, FoodStock, Hostility, Services, Clothing, Resolve, Standing6, Mysteries }
    public sealed class CityOrderRecord
    {
        public List<CityOrder> Choices=new List<CityOrder>();
        public int Selection=-1;
        public bool Tracked=true;
        public bool Unlocked,Completed,ConditionMet,DeliveryPaid,Seen;
        public double HeldSeconds,Amount,SecondaryAmount,Baseline;
        public int RewardsPaid;
        internal CityOrder Selected=>Choices[Selection];
        public void Observe(double amount,bool condition,double delta)
        {
            if(Selection<0||Completed||DeliveryPaid)return;
            Amount=amount;
            double duration=CityOrdersData.Duration(Selected);
            if(duration>0)
            {
                if(!ConditionMet)HeldSeconds=condition?Math.Min(duration,HeldSeconds+Math.Max(0,delta)):0;
                if(HeldSeconds>=duration)ConditionMet=true;
            }
            else ConditionMet=condition;
        }
    }
    public sealed class CityOrdersState
    {
        public double Seconds,Years,Sales,Shopping;
        public List<CityOrderRecord> Orders=new List<CityOrderRecord>();
        public void Initialize(int seed)
        {
            if(Orders.Count>0)return;
            var rng=new Random(seed);
            Orders.Add(new CityOrderRecord{Choices=new List<CityOrder>{CityOrder.Outpost}});
            foreach(var pool in new[]{Enumerable.Range(1,7),Enumerable.Range(8,9)})
            {
                var choices=pool.OrderBy(_=>rng.Next()).Take(4).Select(i=>(CityOrder)i).ToArray();
                for(int i=0;i<4;i+=2)Orders.Add(new CityOrderRecord{Choices=new List<CityOrder>{choices[i],choices[i+1]}});
            }
        }
        public void Advance(double delta,double yearLength)
        {
            if(double.IsNaN(delta)||double.IsInfinity(delta)||delta<0||yearLength<=0||double.IsNaN(yearLength)||double.IsInfinity(yearLength))return;
            Seconds+=delta;Years+=delta/yearLength;
            for(int i=0;i<Orders.Count;i++)if(i==0?Seconds>=30:Years+1e-9>=(i<=2?1:2))Orders[i].Unlocked=true;
        }
        public double Until(int slot,double yearLength)=>Orders[slot].Unlocked?0:Math.Max(0,slot==0?30-Seconds:((slot<=2?1:2)-Years)*yearLength);
        public bool Pick(int slot,int choice)
        {
            if(slot<0||slot>=Orders.Count)return false;
            var order=Orders[slot];
            if(!order.Unlocked||order.Selection>=0||choice<0||choice>=order.Choices.Count)return false;
            order.Selection=choice;order.Baseline=order.Selected==CityOrder.Sales?Sales:order.Selected==CityOrder.Shopping?Shopping:0;
            return true;
        }
    }
    internal static class CityOrdersData
    {
        internal static int Tier(CityOrder kind)=>(int)kind==0?0:(int)kind<=7?1:2;
        internal static double Duration(CityOrder kind)=>kind==CityOrder.Hostility?300:
            kind==CityOrder.Population||kind==CityOrder.FoodNeeds||kind==CityOrder.Services||kind==CityOrder.Clothing||kind==CityOrder.Resolve?60:0;
        internal static string Name(CityOrder kind)=>new[]{"A Foothold Beyond the Storm","A Forest at Peace","The Fourfold Covenant","A Home for Every Hearth",
            "A Hundred Souls","A Table for Every Kin","Friends Beyond the Forest","Treasures for the Citadel","The Amber Road","Patrons of Progress",
            "Granaries Without End","A Quiet Kingdom","The Art of Living","Clothed Against the Storm","Hearts Unbowed","A League of Trusted Cities","The Forest Reborn"}[(int)kind];
        internal static string Description(CityOrder kind)=>new[]{"Build the Citadel Outpost.","Reach 30% Calmed Forest.","Complete all four forest-calming rites.",
            "House every inhabitant in species housing.","Maintain at least 100 inhabitants for 60 seconds.","Fulfill at least two complex food needs for every inhabitant for 60 seconds.",
            "Reach standing 4 with every trading town.","Deliver 50 packs of luxury goods and 100 packs of trade goods.",
            "Sell 1,500 amber worth of goods after accepting this order.","Spend 1,000 amber on blueprints or relics at the Outpost after accepting this order.",
            "Stockpile more than 2,000 food.","Keep hostility below 100 for 300 seconds.","Fulfill a service need for every inhabitant for 60 seconds.",
            "Fulfill a clothing need for every inhabitant for 60 seconds.","Keep every species at 40 or more resolve for 60 seconds.",
            "Reach standing 6 with every trading town.","Remove every negative forest mystery."}[(int)kind];
        internal static string Good(CityOrder kind)=>new[]{"Planks","Wood","Pack of Trade Goods","Planks","Amber","Biscuits","Pack of Trade Goods","Pack of Luxury Goods",
            "Amber","Amber","Biscuits","Wood","Ale","Coats","Ale","Pack of Trade Goods","Wood"}[(int)kind];
        internal static double Target(CityOrder kind)=>new double[]{1,30,4,100,100,100,4,100,1500,1000,2001,100,100,100,40,6,0}[(int)kind];
    }
    internal sealed class CityOrderRewardSpec
    {
        internal string Good;
        internal int Amount;
        internal RewardKind? Choice;
        internal CityOrderRewardSpec(string good,int amount){Good=good;Amount=amount;}
        internal CityOrderRewardSpec(RewardKind choice){Choice=choice;Amount=1;}
    }
    internal static class CityOrderRewards
    {
        internal static CityOrderRewardSpec[] For(CityOrder kind)
        {
            string a,b;int x,y;
            switch(kind)
            {
                case CityOrder.Outpost:a="Amber";x=75;b="Simple Tools";y=25;break;
                case CityOrder.Calm:a="Coal";x=150;b="Oil";y=100;break;
                case CityOrder.Rites:a="Blight Fuel";x=75;b="Simple Tools";y=75;break;
                case CityOrder.Housing:a="Planks";x=100;b="Bricks";y=75;break;
                case CityOrder.Population:a="Biscuits";x=150;b="Pie";y=150;break;
                case CityOrder.FoodNeeds:a="Flour";x=200;b="Oil";y=100;break;
                case CityOrder.Standing4:a="Amber";x=200;b="Pack of Trade Goods";y=60;break;
                case CityOrder.Packs:a="Amber";x=400;b="Simple Tools";y=100;break;
                case CityOrder.Sales:a="Amber";x=500;b="Pack of Trade Goods";y=100;break;
                case CityOrder.Shopping:a="Simple Tools";x=150;b="Parts";y=20;break;
                case CityOrder.FoodStock:a="Flour";x=300;b="Grain";y=300;break;
                case CityOrder.Hostility:a="Coal";x=250;b="Blight Fuel";y=100;break;
                case CityOrder.Services:a="Ale";x=200;b="Wine";y=200;break;
                case CityOrder.Clothing:a="Coats";x=200;b="Boots";y=200;break;
                case CityOrder.Resolve:a="Biscuits";x=250;b="Training Gear";y=150;break;
                case CityOrder.Standing6:a="Amber";x=600;b="Pack of Luxury Goods";y=100;break;
                default:a="Blight Fuel";x=150;b="Oil";y=250;break;
            }
            if(CityOrdersData.Tier(kind)==1&&kind!=CityOrder.Housing){x=(x+1)/2;y=(y+1)/2;}
            if(CityOrdersData.Tier(kind)==2){if(a=="Amber")x/=2;if(b=="Amber")y/=2;}
            var choice=kind==CityOrder.Outpost||kind==CityOrder.Housing?RewardKind.BlueprintChoice:
                CityOrdersData.Tier(kind)==1?RewardKind.EpicCornerstoneChoice:RewardKind.LegendaryCornerstoneChoice;
            return new[]{new CityOrderRewardSpec(a,x),new CityOrderRewardSpec(b,y),new CityOrderRewardSpec(choice)};
        }
        internal static int Reputation=>1;
    }

}
