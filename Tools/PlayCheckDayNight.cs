using System;
using System.Linq;
using System.Threading.Tasks;
using DayNight;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class PlayCheckDayNight
{
    static void Check(bool ok,string message) { if(!ok) throw new Exception(message); }
    static async Task Until(Func<bool> ok)
    {
        var end=DateTime.UtcNow.AddSeconds(18);
        while(!ok()){if(DateTime.UtcNow>end)throw new Exception("Timeout in "+SceneManager.GetActiveScene().name+" at "+WorldClock.Current);await Task.Delay(30);}
    }
    static T Find<T>() where T:Component => Object.FindAnyObjectByType<T>();
    public static async Task<string> Run()
    {
        Check(Application.isPlaying && GameSession.SavePath.Contains("daynight-") && Find<NightCow>(),"Use isolated daynight- save in village");
        var c=WorldClock.Data;
        float start=c.cycleSeconds;
        await Task.Delay(150);
        Check(!c.started && start==c.cycleSeconds,"Opening gate");
        GameSession.Data.birthdayOpeningSeen=c.started=true;
        var cow=Find<NightCow>();
        float listenerZ=Find<AudioListener>().transform.position.z;
        Check(Mathf.Abs(cow.hum.transform.position.z-listenerZ)<.1f && Mathf.Abs(cow.chime.transform.position.z-listenerZ)<.1f,"Cow audio depth");
        var world=Find<DayNightController>();
        Check(!cow.solid.enabled && !cow.area.enabled && !cow.cow.enabled && !cow.art.enabled,"Hidden day");
        cow.cow.Interact();
        Check(!cow.cow.panel.IsOpen,"Day blocked");
        foreach(string name in new[]{"menu","CocoaCave","StormRoofRun","MilkMoon"})
            Check(!WorldClock.CanTick(name),"Frozen "+name);
        GameplayState.ModalOpen=true;
        float hold=c.cycleSeconds;
        await Task.Delay(150);
        Check(hold==c.cycleSeconds,"Modal freeze");
        GameplayState.ModalOpen=false;
        Time.timeScale=0;
        try { await Task.Delay(100); Check(hold==c.cycleSeconds,"Pause freeze"); }
        finally { Time.timeScale=1; }
        GameplayState.MenuOpen=true;
        Check(!WorldClock.CanTick("home"),"Menu freeze");
        GameplayState.MenuOpen=false;
        GameplayState.Transitioning=true;
        Check(!WorldClock.CanTick("EnterLobby"),"Fade freeze");
        GameplayState.Transitioning=false;
        int day=c.day;
        try
        {
            WorldClock.Speed=60;
            await Until(()=>WorldClock.Current==Phase.Dusk);
            await Until(()=>WorldClock.IsNight);
            await Until(()=>cow.Presence==NightCow.State.Awake);
            Check(cow.solid.enabled && cow.area.enabled && c.cowHintShown && world.lamps.All(l=>l.lightSource.enabled),"Arrival, popup and lamps");
            cow.cow.Interact();
            Check(cow.cow.panel.IsOpen,"Feeding");
            hold=c.cycleSeconds;
            await Task.Delay(120);
            Check(hold==c.cycleSeconds,"Feeding freezes clock");
            cow.cow.panel.Close();
            await Until(()=>WorldClock.Current==Phase.Dawn);
            Check(!cow.solid.enabled && !cow.area.enabled && !cow.cow.enabled,"Departure disables interaction");
            await Until(()=>c.day>day);
            Check(c.day==day+1 && !cow.art.enabled,"Wrap");
        }
        finally { WorldClock.Speed=1; }
        Find<LevelLoader>().LoadScene("home");
        await Until(()=>Find<RestInteractable>() && !GameplayState.Transitioning);
        var bed=Find<RestInteractable>();
        var player=GameObject.FindGameObjectWithTag("Player");
        player.GetComponent<Rigidbody2D>().position=new Vector2(3.25f,2.5f);
        await Task.Delay(300);
        Check(ReferenceEquals(player.GetComponent<PlayerInteraction>().Selected,bed),"Reachable bed trigger");
        var furnace=Find<CakeFurnace>();
        var catalog=MilkMoon.MilkMoonAssets.Load();
        var bag=new InventoryModel(MilkMoon.MilkMoonRewards.Data.inventoryCapacity);
        foreach(int id in new[]{1,3,catalog.milkId,catalog.wheatId,CocoaCave.CocoaCaveSession.Pod,Honeywick.MarketCounter.Sugar})
            Check(bag.TryAdd(id,1,catalog.StackLimit(id)),"Baking ingredients");
        GameSession.Data.inventoryItems=bag.Snapshot();
        furnace.Interact();
        var kitchen=Find<HearthKitchen>();
        Check(kitchen && GameplayState.ModalOpen,"Pod recipe opened");
        for(int i=0;i<5;i++)
        {
            kitchen.Add(i);
            await Until(()=>!kitchen.Busy);
        }
        kitchen.Stir(4);
        await Until(()=>!kitchen.Busy);
        // A stale recipe must still respect the quest when the pan goes in.
        var cocoa=CocoaCave.CocoaCaveSession.Data;
        var originalQuest=cocoa.quest;
        cocoa.quest=CocoaCave.ForagerCocoaQuest.Active;
        kitchen.Bake();
        Check(GameSession.Data.cakeReadyUtcTicks==0 && MilkMoon.MilkMoonRewards.Count(CocoaCave.CocoaCaveSession.Pod)==1,
            "Baking cannot consume a reserved pod");
        cocoa.quest=originalQuest;
        kitchen.Bake();
        kitchen.Leave();
        Check(MilkMoon.MilkMoonRewards.Count(CocoaCave.CocoaCaveSession.Pod)==0,"Pod consumed");
        long deadline=GameSession.Data.cakeReadyUtcTicks;
        Check(deadline>DateTime.UtcNow.Ticks && GameSession.Data.furnaceLit,"Baking started");
        bed.Interact(); bed.Rest();
        await Until(()=>!GameplayState.Transitioning);
        Check(WorldClock.IsNight && GameSession.Data.cakeReadyUtcTicks==deadline,"Night rest and furnace");
        Check(SaveFileStore.TryRead(GameSession.SavePath,out var saved) && saved.worldClock.cycleSeconds==330,"Rest saved exactly at night");
        bed.Interact(); bed.Rest();
        await Until(()=>!GameplayState.Transitioning);
        Check(WorldClock.Current==Phase.Day && c.day==day+2,"Morning rest");
        WorldClock.SetPhase(Phase.Dawn);
        bed.Interact(); bed.Rest();
        await Until(()=>!GameplayState.Transitioning);
        Check(WorldClock.IsNight && c.day==day+3,"Dawn rest");
        Check(GameSession.Data.cakeReadyUtcTicks==deadline,"Rest preserves baking timer");
        GameSession.Data.cakeReadyUtcTicks=DateTime.UtcNow.AddSeconds(-1).Ticks;
        furnace.Interact();
        Check(MilkMoon.MilkMoonRewards.Count(9)==1 && !GameSession.Data.furnaceLit && GameSession.Data.cakeReadyUtcTicks==0,"Cake collected");
        bed.fade.LoadScene("EnterLobby");
        await Until(()=>Find<NightCow>() && !GameplayState.Transitioning);
        Check(Find<NightCow>().Presence==NightCow.State.Awake,"Night return");
        return "PASS full accelerated cycle, arrival, departure, hint, freeze gates, bed reachability, three rest jumps, furnace and return";
    }
}
