using System;
using System.Collections.Generic;
using UnityEngine;

namespace SunriseNest
{
    [Serializable]
    public sealed class SunriseSave
    {
        public bool introduced;
        public int pending,bestHatched,lastRewardDay=-1;
        public List<string> completed=new List<string>();

        public int Complete(string id,int hatched,int total,int day,bool practice,int[] tiers)
        {
            if(practice||day<=lastRewardDay||string.IsNullOrEmpty(id)||completed.Contains(id)||total<=0)return 0;
            completed.Add(id);
            bestHatched=Math.Max(bestHatched,hatched);
            lastRewardDay=day;
            int reward=tiers[Math.Clamp(3*hatched/total,0,3)];
            pending+=reward;
            return reward;
        }
        public int Fits(InventoryModel model,int id,int max)
        {
            int space=0;
            for(int i=0;i<model.Capacity;i++)
            {
                var stack=model.Get(i);
                if(stack==null)space+=max;
                else if(stack.itemID==id)space+=max-stack.quantity;
            }
            return Math.Min(space,pending);
        }
        public int Deliver(InventoryController bag,Item egg)
        {
            if(!bag||!egg||pending<=0)return 0;
            int n=Fits(bag.Model,egg.itemID,egg.maxStack);
            if(n<=0||!bag.AddItem(egg.itemID,n))return 0;
            pending-=n;
            GameSession.Data.inventoryItems=bag.GetInventoryItems();
            return n;
        }
    }

    // Travel context only. Never stored in SunriseSave or counted as a visit.
    public sealed class NestInvitation
    {
        public readonly int morning=SunriseSession.Morning;
        public readonly bool practice=SunriseSession.Resting;
        public readonly bool help;
        public NestInvitation(bool help) => this.help=help;
        public bool Valid => SunriseSession.Available && morning==SunriseSession.Morning &&
            practice==SunriseSession.Resting;
    }

    public static class SunriseSession
    {
        public static NestInvitation invitation, returning;
        public static bool Available => DayNight.WorldClock.Current==DayNight.Phase.Dawn ||
            DayNight.WorldClock.Current==DayNight.Phase.Day;
        public static string id;
        public static bool practice;
        // Dawn belongs to the following morning even though the village rolls over at Day.
        public static int Morning=>DayNight.WorldClock.Data.day+(DayNight.WorldClock.Current==DayNight.Phase.Dawn?1:0);
        public static bool Resting=>GameSession.Data.sunrise.lastRewardDay>=Morning;
        public static void Begin()
        {
            id=Guid.NewGuid().ToString("N");
            practice=Resting;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset(){id=null;practice=true;invitation=returning=null;}
    }
}
