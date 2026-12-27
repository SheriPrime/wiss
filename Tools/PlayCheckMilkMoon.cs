using System;
using UnityEngine.InputSystem;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.LowLevel;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using MilkMoon;
public static class PlayCheckMilkMoon
{
    static void Check(bool b,string message){if(!b)throw new Exception(message);}
    static async Task Until(Func<bool> test,double seconds=15)
    {double deadline=EditorApplication.timeSinceStartup+seconds;while(!test()){if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timed out in "+SceneManager.GetActiveScene().name+" waiting for "+test.Method.Name+" at frame "+Time.frameCount+" (focused "+Application.isFocused+")");await Task.Delay(30);}}
    static void AdvanceToEnd(MilkMoonGameManager m)
    {
        m.Resume();typeof(RhythmConductor).GetField("start",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(m.conductor,AudioSettings.dspTime-80.5);
    }
    const string Seen="tutorial_seen_milk_moon";
    static MilkMoonGameManager Manager => UnityEngine.Object.FindAnyObjectByType<MilkMoonGameManager>();
    static CowInteractable Cow => UnityEngine.Object.FindAnyObjectByType<CowInteractable>();
    static Transform Lesson => Manager.hud.transform.Find("Guided tutorial");
    static string Prompt => Lesson.Find("Speech bubble/Prompt").GetComponent<TMPro.TMP_Text>().text;

    static async Task Click(ModalPanel panel, string label)
    {
        await Task.Delay(70);
        int i=Array.FindIndex(panel.labels,l=>l.gameObject.activeInHierarchy && l.text.StartsWith(label));
        Check(i>=0,"Missing panel action "+label);
        panel.buttons[i].onClick.Invoke();
    }
    static async Task Choose(string label)
    {
        await Task.Delay(80);
        var action=Lesson.GetComponentsInChildren<UnityEngine.UI.Button>()
            .FirstOrDefault(b=>b.GetComponentInChildren<TMPro.TMP_Text>().text.StartsWith(label));
        Check(action!=null,"Missing tutorial action "+label+" at "+Prompt);
        action.onClick.Invoke();
    }
    static async Task Pointer(string name,int duration=65)
    {
        await Task.Delay(80);
        var rect=(RectTransform)Lesson.Find(name);
        var canvas=rect.GetComponentInParent<Canvas>().rootCanvas;
        var camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
        var events=EventSystem.current;
        var data=new PointerEventData(events)
        {
            position=RectTransformUtility.WorldToScreenPoint(camera,rect.position),
            button=PointerEventData.InputButton.Left
        };
        var hits=new System.Collections.Generic.List<RaycastResult>();
        // The scene fade owns the pointer until the meadow has appeared.
        await Until(()=>
        {
            events.RaycastAll(data,hits);
            return hits.Count>0 && hits[0].gameObject==rect.gameObject;
        },3);
        var target=hits[0].gameObject;
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerDownHandler);
        await Task.Delay(duration);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerClickHandler);
        await Task.Delay(90);
    }

    static async Task Press(Key key,int ms=80)
    {
        var keyboard=Keyboard.current;
        Check(keyboard!=null,"Keyboard available");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        try { await Task.Delay(ms); }
        finally { InputSystem.QueueStateEvent(keyboard,new KeyboardState()); }
        await Task.Delay(100);
    }
    static async Task OpenLesson(string label)
    {
        await Click(Cow.panel,label);
        await Until(()=>Manager && Manager.Teaching && !GameplayState.Transitioning);
        Check(!Manager.assets.briefing.Seen && Manager.Judge==null && Manager.Run==null,"No live song during instruction");
        Check(!DayNight.WorldClock.Used && !Manager.conductor.layers.Any(l=>l.isPlaying),"No payment or audio during instruction");
    }
    static async Task ReturnToFeed(int wheat,int focus)
    {
        await Until(()=>Cow && Cow.panel.IsOpen && !GameplayState.Transitioning);
        Check(Cow.panel.labels[0].text.Contains(wheat.ToString()),"Wheat selection restored");
        Check(Cow.panel.buttons[focus].transform.Find("Focus").gameObject.activeSelf,"Focus restored");
        Check(GameplayState.WorldInputBlocked && !DayNight.WorldClock.Used && MilkMoonRewards.Count(4)==3,"Cancel preserves eligibility");
        Check(!Cow.assets.briefing.Seen,"Help and cancellation never count");
    }
    static async Task Exercise()
    {
        await Choose("Next");
        await Choose("Next");
        await Until(()=>Prompt.Contains("Catch"));
        await Press(Key.D);
        Check(!Prompt.Contains("Perfect"),"Wrong key leaves the exercise open");
        await Press(Key.W);
        Check(Prompt.Contains("Perfect"),"Practice catch");
        await Choose("Continue");
        await Until(()=>Prompt.Contains("Hold until"));
        await Press(Key.A);
        Check(Prompt.Contains("Almost"),"Early release retries");
        await Press(Key.LeftArrow,1550);
        Check(Prompt.Contains("Perfect"),"Hold completes");
        await Choose("Continue");
        await Until(()=>Manager.hud.calmFill.fillAmount>=.949f);
        Check(MilkMoonRewards.PendingCount==0 && Manager.Judge==null,"Simulated milk only");
        await Choose("Next");
        Check(Manager.hud.percent.text=="15%","Real starting calm restored");
        await Task.Delay(350);
    }
    public static Task<string> Loop() => WithPreferences(RunLoop);
    public static Task<string> Variants() => WithPreferences(RunVariants);

    static async Task<string> WithPreferences(Func<Task<string>> test)
    {
        Check(Application.isPlaying && GameSession.SavePath.Contains("milkmoon"),"Use isolated village Play Mode");
        var prefs=new[]{Seen,"briefing_seen_milk_moon","briefing_skip_milk_moon","mm_tap_only"}
            .ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k)?(int?)PlayerPrefs.GetInt(k):null);
        try
        {
            PlayerPrefs.DeleteKey(Seen);
            PlayerPrefs.SetInt("briefing_seen_milk_moon",1);
            PlayerPrefs.SetInt("briefing_skip_milk_moon",1);
            MilkMoonSettings.TapOnly=false;
            return await test();
        }
        finally
        {
            foreach(var pair in prefs)
                if(pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key,pair.Value.Value);
                else PlayerPrefs.DeleteKey(pair.Key);
            PlayerPrefs.Save();
        }
    }
    static async Task<string> RunVariants()
    {
        GameSession.Data.birthdayOpeningSeen=true;
        DayNight.WorldClock.Data.started=true;
        MilkMoonSettings.TapOnly=true;
        for (int amount=2; amount<=3; amount++)
        {
            PlayerPrefs.DeleteKey(Seen);
            DayNight.WorldClock.SetPhase(DayNight.Phase.Day);
            DayNight.WorldClock.SetPhase(DayNight.Phase.Night);
            await Until(()=>Cow && Cow.enabled && !GameplayState.Transitioning);
            var inventory=UnityEngine.Object.FindAnyObjectByType<InventoryController>();
            inventory.SetInventoryItems(new System.Collections.Generic.List<InventorySaveData>());
            Check(inventory.AddItem(4,3),"Wheat catalog");
            Cow.Interact();
            for (int i=1;i<amount;i++) await Click(Cow.panel,"Wheat");
            await OpenLesson("Feed and sing");
            if (amount==2)
            {
                await Choose("Skip tutorial");
                await Choose("Start lullaby");
                Check(Manager.Teaching && Manager.Judge==null,"Rapid second press cannot start a song");
                await Task.Delay(340);
                var bag=GameSession.Data.inventoryItems;
                GameSession.Data.inventoryItems=new System.Collections.Generic.List<InventorySaveData>();
                try
                {
                    await Choose("Start lullaby");
                    Check(!DayNight.WorldClock.Used && Manager.Run==null && !Manager.assets.briefing.Seen
                        && Manager.panel.IsOpen && MilkMoonRewards.Data.active==null,"Rejected payment");
                }
                finally { GameSession.Data.inventoryItems=bag; }
                await Click(Manager.panel,"Back");
                await ReturnToFeed(amount,1);
                await OpenLesson("Feed and sing");
                await Choose("Skip tutorial");
            }
            else
            {
                await Press(Key.Enter);
                await Press(Key.Space);
                Manager.SendMessage("OnApplicationFocus",false);
                try
                {
                    await Task.Delay(1650);
                    Check(Prompt.Contains("Watch"),"Focus loss freezes practice");
                }
                finally { Manager.SendMessage("OnApplicationFocus",true); }
                await Press(Key.W,2100);
                Check(Prompt.Contains("Catch"),"A held early press cannot collect the note");
                await Press(Key.UpArrow);
                await Until(()=>Prompt.Contains("Tap once"));
                await Choose("Show me");
                await Until(()=>Prompt.Contains("Perfect"));
                await Pointer("Try again");
                await Until(()=>Prompt.Contains("Tap once"));
                await Pointer("Speech bubble/Key 0");
                Check(Prompt.Contains("Perfect"),"Tap-only long note");
                await Until(()=>Prompt.Contains("More calm"));
                await Choose("Next");
            }
            await Task.Delay(350);
            await Choose("Start lullaby");
            Check(Manager.assets.briefing.Seen && DayNight.WorldClock.Used && !Manager.Teaching
                && Manager.Run.wheatFed==amount && MilkMoonRewards.Count(4)==3-amount
                && Manager.Judge.TapOnly && Manager.Judge.ResolvedHeads==0
                && Manager.Judge.Calm.Value==10+5*amount,"Paid start at "+amount);
            if (amount==2)
            {
                Manager.Pause();
                string run=Manager.Run.runId;
                await Click(Manager.panel,"Sing again");
                Check(!Manager.Teaching && Manager.Run.runId!=run && Manager.Judge.Calm.Value==15
                    && MilkMoonRewards.Count(4)==0,"Pause retry");
            }
            Manager.Pause();
            var paid = Manager.Run;
            var judge = Manager.Judge;
            double position = Manager.conductor.SongTime;
            await Click(Manager.panel,"Sing again");
            Check(!GameplayState.Transitioning && Manager.State==MoonState.Paused && Manager.panel.IsOpen &&
                Manager.Run==paid && MilkMoonRewards.Data.active==paid && paid.status=="active" &&
                Manager.Judge==judge && Math.Abs(Manager.conductor.SongTime-position)<.00001 &&
                MilkMoonRewards.Count(4)==0 && MilkMoonSession.ReturnNotice==null &&
                Manager.panel.message.text.Contains("wheat") && Manager.panel.buttons[0].transform.Find("Focus").gameObject.activeSelf,
                "Unaffordable retry keeps the paid song paused and selects Resume");
            await Click(Manager.panel,"Resume");
            Check(Manager.State!=MoonState.Paused && Manager.Run==paid && !Manager.panel.IsOpen,
                "Resume after declining an unaffordable retry");
            Manager.Back();
            await Until(()=>Cow && !GameplayState.Transitioning);
            await Task.Delay(250);
        }
        return "PASS: 2 and 3 wheat, rejected start, double confirmation, skipped start, focus, held key, Tap-only, Show me, retry exercise, auto advance, paid retry and resume without wheat.";
    }

    static async Task<string> RunLoop()
    {
        var inventory=UnityEngine.Object.FindAnyObjectByType<InventoryController>();var cow=UnityEngine.Object.FindAnyObjectByType<CowInteractable>();Check(cow!=null&&inventory!=null,"Village wiring");
        GameSession.Data.birthdayOpeningSeen=true;
        DayNight.WorldClock.Data.started=true;
        DayNight.WorldClock.SetPhase(DayNight.Phase.Night);
        await Until(()=>cow.enabled);
        inventory.SetInventoryItems(new System.Collections.Generic.List<InventorySaveData>());cow.Interact();Check(cow.panel.IsOpen&&cow.panel.message.text.Contains("hungry"),"Zero-wheat prompt");cow.panel.Close();
        Check(inventory.AddItem(4,3),"Wheat catalog");cow.Interact();Check(GameplayState.WorldInputBlocked,"Feeding blocks world input");
        await Click(cow.panel,"Wheat");
        await OpenLesson("How to play");
        await Choose("Next");
        await Pointer("Previous");
        await Choose("Exit");
        await ReturnToFeed(2,3);
        await Click(Cow.panel,"Wheat");
        await OpenLesson("Feed and sing");
        await Choose("Next");
        await Choose("Next");
        await Until(()=>Prompt.Contains("Catch"));
        await Press(Key.UpArrow);
        Check(Prompt.Contains("Perfect"),"Arrow catch");
        await Choose("Back");
        await ReturnToFeed(3,1);
        await OpenLesson("Feed and sing");
        await Choose("Skip tutorial");
        Check(MilkMoonRewards.Count(4)==3 && Manager.Run==null,"Skip stops at Ready");
        await Press(Key.Escape);
        await ReturnToFeed(3,1);
        await Click(Cow.panel,"Back");
        Cow.Interact();
        await OpenLesson("Feed and sing");
        float night=DayNight.WorldClock.Data.cycleSeconds;
        await Exercise();
        Check(night==DayNight.WorldClock.Data.cycleSeconds,"World clock frozen during practice");
        await Choose("Start lullaby");
        Check(Manager.assets.briefing.Seen && DayNight.WorldClock.Used && Manager.Judge.ResolvedHeads==0,"Start commits once");
        await Until(()=>SceneManager.GetActiveScene().name=="MilkMoon");await Until(()=>UnityEngine.Object.FindAnyObjectByType<MilkMoonGameManager>()?.Judge!=null);
        float frozen=DayNight.WorldClock.Data.cycleSeconds;
        var m=UnityEngine.Object.FindAnyObjectByType<MilkMoonGameManager>();m.Resume();Check(!MilkMoonSession.Preview&&MilkMoonRewards.Count(4)==2,"One wheat consumed on confirmed start");Check(Math.Abs(m.Judge.Calm.Value-15)<.01,"Entry calm");
        Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length==1,"One EventSystem");
        await Until(()=>m.State==MoonState.Playing);
        m.Pause();
        double paused=m.conductor.SongTime;
        float calm=m.Judge.Calm.Value;
        var id=m.Run.runId;
        MilkMoonSettings.TapOnly=true;
        await Click(m.panel,"How to play");
        await Choose("Next");
        await Choose("Next");
        await Choose("Show me");
        await Until(()=>Prompt.Contains("Perfect"));
        await Choose("Continue");
        await Until(()=>Prompt.Contains("Hold until"));
        await Choose("Exit");
        Check(m.State==MoonState.Paused && m.panel.IsOpen && m.Run.runId==id && m.Judge.Calm.Value==calm,"Pause help preserves song and active mode");
        MilkMoonSettings.TapOnly=false;
        await Task.Delay(200);Check(Math.Abs(m.conductor.SongTime-paused)<.00001,"Pause freezes DSP-derived clock");m.Resume();await Task.Delay(200);Check(m.conductor.SongTime>paused+.1,"Resume advances transport");
        Check(frozen==DayNight.WorldClock.Data.cycleSeconds,"Village clock frozen during song");
        // Jump transport, not score: ordinary manager Update expires every head and finalizes the no-input result.
        AdvanceToEnd(m);await Until(()=>m.State==MoonState.Finale||m.State==MoonState.Result);Check(m.Run.milkEarned==1&&m.Judge.Complete,"No-input finale reward");
        await Until(()=>m.State==MoonState.Result);Check(m.panel.IsOpen&&m.Run.maxCombo==0,"Result appears");
        await Click(m.panel,"Sing again");Check(!m.Teaching && MilkMoonRewards.Count(4)==1&&Math.Abs(m.Judge.Calm.Value-15)<.01&&m.Judge.ResolvedHeads==0,"Retry charges once and resets");
        // Exercise help with a real hold in progress, leaving the first no-input run untouched.
        var note=m.assets.song.notes.Find(n=>n.holdSeconds>0);
        typeof(RhythmConductor).GetField("start",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance)
            .SetValue(m.conductor,AudioSettings.dspTime-note.hitTime);
        m.Judge.Step(note.hitTime,1<<(int)note.dir);
        m.Pause();
        var statuses=m.Judge.Status.ToArray();
        int combo=m.Judge.Combo.Combo;
        Check(statuses.Contains((byte)1) && combo>0,"A hold is active");
        await Click(m.panel,"How to play");
        await Pointer("Next");
        await Press(Key.Escape);
        Check(m.State==MoonState.Paused && !m.Teaching && statuses.SequenceEqual(m.Judge.Status)
            && m.Judge.Combo.Combo==combo,"Held note and combo preserved");
        AdvanceToEnd(m);await Until(()=>m.State==MoonState.Finale||m.State==MoonState.Result);Check(MilkMoonRewards.PendingCount==2,"Both completed runs retained");
        m.Back();await Until(()=>SceneManager.GetActiveScene().name=="EnterLobby");await Task.Delay(200);
        inventory=UnityEngine.Object.FindAnyObjectByType<InventoryController>();cow=UnityEngine.Object.FindAnyObjectByType<CowInteractable>();
        Check(inventory.Model.Count(2)==2&&inventory.Model.Count(4)==1&&MilkMoonRewards.PendingCount==0,"Milk delivered after return");
        var player=GameObject.FindGameObjectWithTag("Player");Check(Vector3.Distance(player.transform.position,cow.returnAnchor.position)<.1,"Return anchor wins after restore");
        Check(DayNight.WorldClock.Used && DayNight.WorldClock.IsNight,"Used night after return");
        cow.Interact();Check(cow.panel.message.text.Contains("asleep"),"Sleeping cow");cow.panel.Close();
        DayNight.WorldClock.SetPhase(DayNight.Phase.Day);
        DayNight.WorldClock.SetPhase(DayNight.Phase.Night);
        await Until(()=>cow.enabled);
        cow.Interact();await Click(cow.panel,"Feed and sing");await Until(()=>SceneManager.GetActiveScene().name=="MilkMoon");await Until(()=>UnityEngine.Object.FindAnyObjectByType<MilkMoonGameManager>()?.Judge!=null);
        m=UnityEngine.Object.FindAnyObjectByType<MilkMoonGameManager>();m.Resume();AdvanceToEnd(m);await Until(()=>m.State==MoonState.Finale||m.State==MoonState.Result);
        Check(MilkMoonRewards.Count(4)==0,"Last wheat consumed");m.Retry();await Until(()=>SceneManager.GetActiveScene().name=="EnterLobby");await Task.Delay(200);
        inventory=UnityEngine.Object.FindAnyObjectByType<InventoryController>();cow=UnityEngine.Object.FindAnyObjectByType<CowInteractable>();
        Check(inventory.Model.Count(2)==3&&MilkMoonRewards.PendingCount==0,"No-wheat retry returns and retains earned milk");
        // Full bag: completion stays pending; freeing one stack triggers partial delivery automatically.
        inventory.SetInventoryItems(new System.Collections.Generic.List<InventorySaveData>());Check(inventory.AddItem(1,24*99),"Fill bag");MilkMoonRewards.SyncInventory(inventory);
        var run=new RunRecord{runId=Guid.NewGuid().ToString("N"),wheatFed=1};MilkMoonRewards.Complete(run,96,70,cow.assets);MilkMoonRewards.Deliver(inventory,cow.assets);Check(MilkMoonRewards.PendingCount==4,"Full bag retains rewards");
        inventory.RemoveItem(0,99);Check(inventory.Model.Count(2)==3&&MilkMoonRewards.PendingCount==1,"Partial delivery retains Moon Milk");
        inventory.RemoveItem(1,99);Check(inventory.Model.Count(cow.assets.moonMilkId)==1&&MilkMoonRewards.PendingCount==0,"Moon Milk delivered when space opens");
        MilkMoonRewards.Return(run);MilkMoonRewards.Save();Check(GameSession.Reload()&&MilkMoonRewards.PendingCount==0,"Delivered journal reload");
        return "PASS: help, cancel, skip to Ready, catch, long note, reward preview, pause help, zero-wheat prompt, paid feed/fade, clock pause/resume, no-input finale/result, paid retry, retained rewards, no-wheat retry, return anchor, full bag and partial Moon Milk delivery.";
    }
}
