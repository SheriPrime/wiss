using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using MilkMoon;
public static class CheckMilkMoon
{
    static int count;
    static void Require(bool value,string name){if(!value)throw new Exception(name);count++;}
    static SongPattern Single(float hold=0){var song=ScriptableObject.CreateInstance<SongPattern>();song.notes.Add(new NoteEvent{hitTime=2,holdSeconds=hold,dir=Direction.Up});return song;}
    public static string Core()
    {
        count=0;var a=MilkMoonAssets.Load();Require(a!=null,"Asset library");Require(a.song.Validate()==null,"Valid authored chart");
        Require(a.song.notes.Count==70&&a.song.notes.Count(n=>n.holdSeconds>0)==6,"70 heads / 6 holds");
        foreach(bool relaxed in new[]{false,true})
        {
            float perfect=relaxed?.105f:.07f,good=relaxed?.225f:.15f;
            foreach(double delta in new[]{-(double)good,-perfect,0,perfect,good})
            {
                var song=Single();var judge=new HitJudge(song,1,relaxed,false);judge.Step(2+delta,1);
                Require(judge.ResolvedHeads==1,"Boundary press accepted");Require(Math.Abs(judge.Calm.Value-(15+(Math.Abs(delta)<=perfect+1e-7?1.2:.5)))<.001,"Boundary grade");UnityEngine.Object.DestroyImmediate(song);
            }
            var earlySong=Single();var early=new HitJudge(earlySong,1,relaxed,false);early.Step(2-good-.001,1);Require(early.ResolvedHeads==0&&early.Calm.Value==15,"Early ignored");early.Step(2+good+.001,0);Require(early.ResolvedHeads==1&&early.Combo.Combo==0,"Expire once");early.Step(9,15);Require(Math.Abs(early.Calm.Value-14.7)<.001,"Expired keys no duplicate");UnityEngine.Object.DestroyImmediate(earlySong);
        }
        foreach(bool tap in new[]{false,true})foreach(int wheat in new[]{1,2,3})
        {
            var all=new HitJudge(a.song,wheat,false,tap);
            Simulate(all,false);Require(all.Complete&&Math.Abs(all.Calm.Value-100)<.01&&all.Combo.MaxCombo==70,"All Perfect");
            var typical=new HitJudge(a.song,wheat,false,tap);Simulate(typical,true);Require(Math.Abs(typical.Calm.Value-(71.45+wheat*5))<.01,"Typical fixture");
            var none=new HitJudge(a.song,wheat,false,tap);none.Step(81,0);Require(none.Complete&&Math.Abs(none.Calm.Value-Math.Max(0,10+5*wheat-21))<.01&&MilkMoonRewards.MilkFor(none.Calm.Value)==1,"No input still milk");
        }
        foreach(double release in new[]{2.01,2.8,2.95,3.0,4.0})
        {
            var s=Single(1);var j=new HitJudge(s,1,false,false);j.Step(2,1);j.Step(release,0);Require(j.Complete&&j.Combo.Combo==1&&j.Calm.Value>=16.45f-.001f,"Tail completes gently");j.Step(5,0);Require(j.ResolvedHeads==1,"Tail no second head");UnityEngine.Object.DestroyImmediate(s);
        }
        var h=Single(1);var held=new HitJudge(h,1,false,false);held.Step(2,1);held.Resume(2.4,0);Require(held.Complete&&Math.Abs(held.Calm.Value-16.45)<.001,"Pause released hold Good");UnityEngine.Object.DestroyImmediate(h);
        var m=new InventoryModel(3);m.TryAdd(4,7,3);var before=m.Snapshot();Require(!m.TryRemoveItem(4,8)&&m.Count(4)==7,"Atomic insufficient wheat");Require(m.TryRemoveItem(4,5)&&m.Count(4)==2,"Remove wheat across stacks");
        foreach(var n in a.song.notes){var r=new Vector3(1,2,0);Require(Vector3.Distance(Firefly.Position(n,r,a.song.Approach(n.hitTime),n.hitTime),r)<.00001,"Bezier exact arrival");}
        foreach(var pair in new[]{(44.999f,1),(45f,2),(74.999f,2),(75f,3),(95f,3)})Require(MilkMoonRewards.MilkFor(pair.Item1)==pair.Item2,"Reward threshold");
        Require(MilkMoonRewards.MoonMilkFor(94.999f)==0 && MilkMoonRewards.MoonMilkFor(95)==1, "Moon Milk threshold");
        Require(SaveFileStore.TryDeserialize("{\"version\":2,\"coins\":1,\"inventoryItems\":[],\"scenes\":[]}",out var old)&&old.version==new SaveData().version&&old.milkMoon!=null,"Version 2 migration");
        return count+" core assertions passed";
    }
    static void Simulate(HitJudge judge,bool typical)
    {
        var events=new List<(double time,int direction,bool down)>();int[] grades={0,0,1,0,1,0,0,1,0,2};
        for(int i=0;i<judge.Song.notes.Count;i++)
        {
            var n=judge.Song.notes[i];int grade=typical?grades[i%10]:0;if(grade==2)continue;
            double hit=n.hitTime+(grade==1?.1:0);events.Add((hit,(int)n.dir,true));
            double release=n.holdSeconds>0&&!judge.TapOnly?n.hitTime+n.holdSeconds-(grade==1?.12:0):hit+.01;
            events.Add((release,(int)n.dir,false));
        }
        events.Sort((x,y)=>x.time.CompareTo(y.time));int held=0;
        foreach(var e in events){if(e.down)held|=1<<e.direction;else held&=~(1<<e.direction);judge.Step(e.time,held);}judge.Step(81,0);
    }
    public static string Persistence()
    {
        string original=SessionState.GetString("Wissgame.TestSavePath","");string path=Path.Combine(Path.GetTempPath(),"milkmoon-journal-"+Guid.NewGuid().ToString("N")+".json");
        var reset=typeof(GameSession).GetMethod("Reset",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
        int before=count;
        try
        {
            SessionState.SetString("Wissgame.TestSavePath",path);reset.Invoke(null,null);MilkMoonRewards.Reset();MilkMoonSession.Preview=false;
            var a=MilkMoonAssets.Load();GameSession.Data.inventoryItems.Add(new InventorySaveData{itemID=4,quantity=3,slotIndex=0});
            var run=MilkMoonRewards.Begin(3,"EnterLobby",new Vector3(3,0),a);Require(run!=null&&MilkMoonRewards.Count(4)==0,"Charge 3 wheat");
            MilkMoonRewards.Complete(run,96,70,a);MilkMoonRewards.Complete(run,96,70,a);Require(MilkMoonRewards.Data.results.Count==1&&MilkMoonRewards.PendingCount==4,"Exactly once rewards");
            Require(GameSession.Reload()&&MilkMoonRewards.PendingCount==4,"Pending rewards survive disk reload");
            Require(MilkMoonRewards.Unacknowledged()?.runId==run.runId,"Result survives restart");
            MilkMoonRewards.Return(MilkMoonRewards.Data.results[0]);Require(MilkMoonRewards.Data.returnPending&&MilkMoonRewards.Unacknowledged()==null,"Acknowledged return");
            GameSession.Data.inventoryItems.Add(new InventorySaveData{itemID=4,quantity=1,slotIndex=0});var interrupted=MilkMoonRewards.Begin(1,"EnterLobby",Vector3.zero,a);MilkMoonSession.runId=null;MilkMoonRewards.Reset();MilkMoonRewards.Recover(a);MilkMoonRewards.Recover(a);
            Require(MilkMoonRewards.Data.active==null&&MilkMoonRewards.Data.pending.Count(p=>p.originRunId==interrupted.runId)==1&&MilkMoonRewards.PendingCount==5,"Interrupted run refunded once");
            Require(SaveFileStore.TryRead(path,out var loaded)&&loaded.version==new SaveData().version&&loaded.milkMoon.pending.Sum(p=>p.remainingQuantity)==5,"Journal serialized");
            GameSession.Data.inventoryItems.Add(new InventorySaveData{itemID=4,quantity=1,slotIndex=0});
            var cancelled=MilkMoonRewards.Begin(1,"EnterLobby",Vector3.zero,a);MilkMoonRewards.Return(cancelled);MilkMoonRewards.Return(cancelled);
            Require(MilkMoonRewards.PendingCount==5&&MilkMoonRewards.Data.active==null,"Intentional cancellation grants no reward or refund");
            string blocked=path+".blocked";Directory.CreateDirectory(blocked);SessionState.SetString("Wissgame.TestSavePath",blocked);
            Require(!MilkMoonRewards.Save()&&!MilkMoonRewards.LastSaveSucceeded&&MilkMoonRewards.PendingCount==5,"Failed save retains in-memory journal");
            Directory.Delete(blocked);SessionState.SetString("Wissgame.TestSavePath",path);
            Require(MilkMoonRewards.Save()&&GameSession.Reload()&&MilkMoonRewards.PendingCount==5,"Retry save retains exactly-once journal");
            if(File.Exists(blocked+".tmp"))File.Delete(blocked+".tmp");
            return (count-before)+" persistence assertions passed";
        }
        finally
        {
            SessionState.SetString("Wissgame.TestSavePath",original);reset.Invoke(null,null);MilkMoonRewards.Reset();MilkMoonSession.runId=null;MilkMoonSession.Preview=false;
            foreach(string suffix in new[]{"",".bak",".tmp"})if(File.Exists(path+suffix))File.Delete(path+suffix);
        }
    }
}
