using System;
using System.Collections.Generic;
using UnityEngine;
namespace MilkMoon
{
    [Serializable] public class RunRecord
    {
        public string runId, returnScene="EnterLobby", status="active";
        public Vector3 returnSpawnPoint;
        public int wheatFed, milkEarned, moonMilk, maxCombo;
        public float finalCalm;
        public bool resultAcknowledged;
    }
    [Serializable] public class PendingItem
    { public string deliveryId,originRunId; public int itemId,remainingQuantity; }
    [Serializable] public class MoonSaveData
    {
        public RunRecord active;
        public List<RunRecord> results=new List<RunRecord>();
        public List<PendingItem> pending=new List<PendingItem>();
        public bool returnPending;
        public string returnScene="EnterLobby";
        public Vector3 returnPoint;
        public int inventoryCapacity=24;
    }
    // Only survives the scene transition. An invitation is never a paid run or a save record.
    public sealed class MoonInvitation
    {
        public int wheat, night;
        public string village;
        public Vector3 anchor;
        public bool help;
    }
    public static class MilkMoonSession
    {
        public static MoonInvitation Invitation, ReturnToFeed;
        public static string runId;
        public static string ReturnNotice;
        public static bool Preview;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() {Invitation=ReturnToFeed=null;runId=null;ReturnNotice=null;Preview=false;MilkMoonRewards.Reset();}
    }
    public static class MilkMoonRewards
    {
        static bool recovered,delivering;
        public static bool LastSaveSucceeded {get;private set;}=true;
        public static MoonSaveData Data => GameSession.Data.milkMoon ??= new MoonSaveData();
        public static void Reset() {recovered=false;delivering=false;LastSaveSucceeded=true;}
        public static bool Save() {LastSaveSucceeded=GameSession.Save();return LastSaveSucceeded;}
        public const int RetryWheat = 1;
        public const int MiddleCalm = 45, HighCalm = 75, BonusCalm = 95;
        public static int MilkFor(float calm)=>calm>=HighCalm?3:calm>=MiddleCalm?2:1;
        public static int MoonMilkFor(float calm)=>calm>=BonusCalm?1:0;
        public static int Count(int id) {int count=0;foreach(var e in GameSession.Data.inventoryItems) if(e!=null&&e.itemID==id)count+=e.quantity;return count;}
        public static void SyncInventory(InventoryController inventory)
        {if(inventory!=null){Data.inventoryCapacity=inventory.slotCount;GameSession.Data.inventoryItems=inventory.GetInventoryItems();}}
        public static RunRecord Begin(int wheat,string scene,Vector3 point,MilkMoonAssets assets,InventoryController inventory=null,bool villageEntry=false)
        {
            if(MilkMoonSession.Preview)return new RunRecord{runId="preview",wheatFed=wheat,returnSpawnPoint=point};
            SyncInventory(inventory);
            wheat=Mathf.Clamp(wheat,1,3);
            var model=new InventoryModel(Data.inventoryCapacity);model.Restore(GameSession.Data.inventoryItems,assets.StackLimit);
            if(!model.TryRemoveItem(assets.wheatId,wheat))return null;
            if(Data.active!=null)Data.active.status="cancelled";
            foreach(var old in Data.results)old.resultAcknowledged=true;
            var run=new RunRecord{runId=Guid.NewGuid().ToString("N"),wheatFed=wheat,returnScene=scene,returnSpawnPoint=point};
            Data.active=run;GameSession.Data.inventoryItems=model.Snapshot();
            if(inventory!=null)inventory.SetInventoryItems(GameSession.Data.inventoryItems);
            // Deferred village payment uses the inventory captured before travel.
            if ((inventory != null || villageEntry) && DayNight.WorldClock.IsNight) DayNight.WorldClock.MarkCowFed();
            MilkMoonSession.runId=run.runId;Save();return run;
        }
        public static RunRecord Complete(RunRecord run,float calm,int combo,MilkMoonAssets assets)
        {
            if(run==null)return null;
            if(!MilkMoonSession.Preview)
                foreach(var prior in Data.results)if(prior.runId==run.runId)return prior;
            run.status="completed";run.finalCalm=Mathf.Clamp(calm,0,100);run.maxCombo=combo;run.milkEarned=MilkFor(run.finalCalm);run.moonMilk=MoonMilkFor(run.finalCalm);
            if(MilkMoonSession.Preview)return run;
            Data.results.Add(run);Data.active=null;
            Queue(run,assets.milkId,run.milkEarned,"milk");if(run.moonMilk>0)Queue(run,assets.moonMilkId,run.moonMilk,"moon");Save();return run;
        }
        static void Queue(RunRecord run,int id,int amount,string suffix)
        {
            string key=run.runId+"/"+suffix;
            foreach(var item in Data.pending)if(item.deliveryId==key)return;
            Data.pending.Add(new PendingItem{deliveryId=key,originRunId=run.runId,itemId=id,remainingQuantity=amount});
        }
        public static void Recover(MilkMoonAssets assets)
        {
            if(recovered||MilkMoonSession.Preview)return;recovered=true;
            if(Data.active!=null && Data.active.status=="active" && Data.active.runId!=MilkMoonSession.runId)
            {var r=Data.active;Queue(r,assets.wheatId,r.wheatFed,"refund");r.status="cancelled";SetReturn(r);Data.active=null;Save();}
        }
        public static RunRecord Unacknowledged()
        {for(int i=Data.results.Count-1;i>=0;i--)if(!Data.results[i].resultAcknowledged)return Data.results[i];return null;}
        static void SetReturn(RunRecord run) {Data.returnPending=true;Data.returnScene=run.returnScene;Data.returnPoint=run.returnSpawnPoint;}
        public static void Return(RunRecord run)
        {
            if(MilkMoonSession.Preview||run==null)return;
            run.resultAcknowledged=true;
            if(run.status=="active"){run.status="cancelled";Data.active=null;}
            SetReturn(run);Save();
        }
        public static void RefundRejected(RunRecord run,MilkMoonAssets assets)
        {if(run==null||MilkMoonSession.Preview||run.status!="active")return;Queue(run,assets.wheatId,run.wheatFed,"refund");run.status="cancelled";Data.active=null;Save();}
        public static void Deliver(InventoryController inventory,MilkMoonAssets assets)
        {
            if(delivering||inventory==null||assets==null||MilkMoonSession.Preview)return;
            delivering=true;
            try
            {
                bool changed=false;
                foreach(var pending in Data.pending)
                    while(pending.remainingQuantity>0 && inventory.AddItem(pending.itemId)) {pending.remainingQuantity--;changed=true;}
                if(changed){SyncInventory(inventory);Save();}
            }
            finally{delivering=false;}
        }
        public static int PendingCount {get {int n=0;foreach(var item in Data.pending)n+=item.remainingQuantity;return n;}}
    }
}
