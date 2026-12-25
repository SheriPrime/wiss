using System;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Threading.Tasks;
using UnityEngine;
using UnityEditor;
using Object=UnityEngine.Object;

namespace SunriseNest
{
    // Run in EnterLobby Play Mode with an isolated, fresh /tmp/wiss-sunrise-* save.
    public static class PlayCheckSunriseNest
    {
        const string StatusKey="Wissgame.SunriseCheck";
        static void Check(bool ok,string reason){if(!ok)throw new Exception(reason);}
        static T Find<T>() where T:Component=>Object.FindAnyObjectByType<T>();
        static async Task Until(Func<bool> ready,string label)
        {
            double end=Time.realtimeSinceStartupAsDouble+35;
            while(!ready())
            {
                Check(Application.isPlaying&&Time.realtimeSinceStartupAsDouble<end,"Timed out at "+label);
                await Task.Delay(25);
            }
        }
        static Vector2[] Route(int round)
        {
            var center=new Vector2(-.6f,.85f);
            var right=new Vector2(1.15f,-1.581f);
            var leftMirror=new Vector2(-2.1f,-1.148f);
            var farMirror=new Vector2(4.6f,-3.226f);
            if(round==0)return new[]{leftMirror,center};
            if(round==1)return new[]{leftMirror,farMirror,center,right};
            return new[]{new Vector2(-5.8f,-3.226f),new Vector2(.85f,-3.65f),farMirror,center,new Vector2(-2.35f,-1.581f),right};
        }
        const string Seen="tutorial_seen_sunrise_nest";
        static SunriseNestGameManager Game=>Find<SunriseNestGameManager>();
        static HenInteractable Hen=>Find<HenInteractable>();
        static Transform Overlay=>Game.panel.overlay.transform.parent.Find("Guided tutorial");
        static string Prompt=>Overlay.Find("Speech bubble/Prompt").GetComponent<TMPro.TMP_Text>().text;
        static RoundLayout Exercise=>GameObject.Find("Practice nest").GetComponent<RoundLayout>();
        static float Warmth=>((RectTransform)Overlay.Find("Practice warmth/Warmth")).rect.width;
        static async Task Menu(MilkMoon.ModalPanel panel,string name)
        {
            await Task.Delay(100);
            int i=Array.FindIndex(panel.labels,t=>t.gameObject.activeInHierarchy&&t.text==name);
            Check(i>=0,"Missing menu action "+name);
            panel.buttons[i].onClick.Invoke();
        }
        static async Task Choose(string label)
        {
            await Task.Delay(100);
            var button=Overlay.GetComponentsInChildren<UnityEngine.UI.Button>().FirstOrDefault(b=>
                b.GetComponentInChildren<TMPro.TMP_Text>().text==label);
            Check(button!=null,"Missing "+label+" at "+Prompt);
            button.onClick.Invoke();
        }
        static async Task Press(params Key[] keys)
        {
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));
            await Task.Delay(80);
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
            await Task.Delay(100);
        }
        static async Task Move(Transform piece,Key key,Func<Vector3,bool> reached)
        {
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));
            try { await Until(()=>reached(piece.position),"moving "+piece.name+" with "+key); }
            finally { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); }
            await Task.Delay(100);
        }
        static async Task MouseAt(Vector2 p,ushort buttons)
        {
            InputSystem.QueueStateEvent(Mouse.current,new MouseState{
                position=Camera.main.WorldToScreenPoint(p),buttons=buttons});
            await Task.Delay(120);
        }
        static async Task Drag(Transform piece,Vector2 goal)
        {
            await MouseAt(piece.position,1);
            await MouseAt(goal,1);
            await MouseAt(goal,0);
        }
        static async Task Open(string action)
        {
            await Menu(Hen.panel,action);
            await Until(()=>Game&&Game.Teaching&&!GameplayState.Transitioning,"tutorial from "+action);
            await Task.Delay(600);
            Check(Game.Board==null && Game.Elapsed==0 && Game.Hatched==0 && Game.Exposure==0 &&
                SunriseSession.id==null && Game.sound.loops.All(a=>!a.isPlaying),"No live game or music while learning");
        }
        static async Task Returned(int focus)
        {
            await Until(()=>Hen&&Hen.panel.IsOpen&&!GameplayState.Transitioning,"return to hen");
            Check(Hen.panel.buttons[focus].transform.Find("Focus").gameObject.activeSelf,"Return focus");
            Check(!GameSession.Data.sunrise.introduced&&!PlayerPrefs.HasKey(Seen)&&!SunriseSession.Resting
                &&GameSession.Data.sunrise.completed.Count==0&&GameSession.Data.sunrise.pending==0,"No visit or reward");
        }
        static async Task MouseLesson()
        {
            await Open("How to play");
            await Choose("Next");
            await Choose("Previous");
            await Choose("Next");
            await Choose("Show me");
            await Until(()=>Prompt.Contains("Well placed"),"placement demo");
            await Choose("Try again");
            var layout=Exercise;
            var mirror=layout.mirrors[0].transform;
            await Drag(mirror,layout.nests[0].target.position);
            Check(Prompt.Contains("blocked")&&mirror.position.y>2.55f,"Blocked floor");
            await Drag(mirror,new Vector2(-.6f,-2.15f));
            Check(Prompt.Contains("Well placed"),"Mirror drag");
            await Choose("Continue");
            await MouseAt(mirror.position,2);
            await MouseAt(mirror.position,0);
            Check(Prompt.Contains("One egg"),"Right click rotation");
            await Choose("Continue");
            await Drag(layout.jars[0],new Vector2(3.4f,-2.15f));
            await Until(()=>Prompt.Contains("Both eggs glow"),"Prism split");
            await Choose("Continue");
            await Until(()=>Warmth>12,"warming");
            await MouseAt(layout.jars[0].position,1);
            Check(Warmth==0,"Pickup resets warmth");
            await MouseAt(layout.jars[0].position,0);
            await Until(()=>Warmth>10,"second exposure");
            await MouseAt(mirror.position,2);
            await MouseAt(mirror.position,0);
            Check(Warmth==0,"Breaking light resets warmth");
            await Choose("Show me");
            await Until(()=>Prompt.Contains("hatched"),"simultaneous hatch");
            Check(layout.nests[0].hatched>0&&layout.nests[0].hatched==layout.nests[1].hatched&&Game.Hatched==0,"Only practice eggs hatch");
            await Choose("Continue");
            await Task.Delay(360);
            await Choose("Done");
            await Returned(2);
        }
        static async Task KeyboardLesson()
        {
            await Open("Help the hen");
            var seconds=DayNight.WorldClock.Data.cycleSeconds;
            await Press(Key.Enter);
            await Press(Key.Tab);
            await Press(Key.Escape);
            Check(Game.Teaching&&Exercise.mirrors[0].transform.position.y>2.55f,"Escape returns held piece");
            await Press(Key.Escape);
            await Returned(0);
            await Open("Help the hen");
            await Choose("Skip tutorial");
            await Choose("Start warming");
            Check(Game.Teaching && !GameSession.Data.sunrise.introduced,"Skip or double click cannot start");
            await Press(Key.Escape);
            await Returned(0);
            await Open("Help the hen");
            await Press(Key.Space);
            await Press(Key.Tab);
            var mirror=Exercise.mirrors[0].transform;
            await Press(Key.LeftShift,Key.RightArrow);
            await Move(mirror,Key.D,p=>p.x>=-.78f);
            await Move(mirror,Key.DownArrow,p=>p.y<=-2f);
            await Press(Key.Enter);
            Check(Prompt.Contains("Well placed"),"Keyboard mirror placement");
            await Press(Key.Enter);
            await Press(Key.Q);
            Check(Prompt.Contains("Keep turning"),"Incorrect rotation retries");
            await Press(Key.E);
            await Press(Key.E);
            Check(Prompt.Contains("One egg"),"E rotation");
            await Press(Key.Enter);
            await Press(Key.Tab);
            var jar=Exercise.jars[0];
            await Move(jar,Key.RightArrow,p=>p.x>=3.25f);
            await Move(jar,Key.S,p=>p.y<=-2f);
            await Press(Key.Enter);
            await Until(()=>Prompt.Contains("Both eggs glow"),"Keyboard split");
            await Until(()=>Warmth>12,"auto advance");
            await Press(Key.Tab);
            Check(Warmth==0,"Held keyboard piece");
            await Press(Key.Escape);
            await Until(()=>Prompt.Contains("hatched"),"keyboard hatch");
            Check(Game.Hatched==0 && GameSession.Data.sunrise.pending==0 && DayNight.WorldClock.Data.cycleSeconds==seconds,"No practice effects");
            await Press(Key.Enter);
            await Task.Delay(380);
            await Press(Key.Enter);
            Check(!Game.Teaching && Game.Board!=null && Game.Elapsed==0 && Game.Hatched==0 && Game.Exposure==0 &&
                Game.Board.mirrors[0].y>Game.Board.max.y && Game.Board.jars[0].y>Game.Board.max.y &&
                Game.Lit==0 && !SunriseSession.practice && PlayerPrefs.GetInt(Seen)==1 && GameSession.Data.sunrise.introduced,"Clean first start");
        }
        static async Task PauseHelp(SunriseNestGameManager g)
        {
            g.Pause();
            var board=g.Board;
            var mirrors=board.mirrors.ToArray();
            var jars=board.jars.ToArray();
            var angles=board.angles.ToArray();
            int index=g.Index,count=g.Hatched;
            float sun=g.Elapsed,exposure=g.Exposure;
            var disc=g.view.disc.transform.position;
            var id=SunriseSession.id;
            await Menu(g.panel,"How to play");
            await Choose("Next");
            await Press(Key.Tab);
            await Press(Key.Escape);
            await Press(Key.Escape);
            Check(g.Paused&&g.panel.IsOpen&&Time.timeScale==0&&g.Index==index&&g.Elapsed==sun&&g.Hatched==count&&
                g.Exposure==exposure&&g.Board==board&&angles.SequenceEqual(board.angles)&&mirrors.SequenceEqual(board.mirrors)&&
                jars.SequenceEqual(board.jars)&&g.view.disc.transform.position==disc&&SunriseSession.id==id,"Exact pause restore");
            await Menu(g.panel,"Resume");
        }
        static async Task ClickAt(string name)
        {
            await Task.Delay(120);
            var button=Overlay.Find(name).gameObject;
            var system=UnityEngine.EventSystems.EventSystem.current;
            var data=new UnityEngine.EventSystems.PointerEventData(system)
            {
                position=RectTransformUtility.WorldToScreenPoint(null,button.transform.position)
            };
            var hits=new System.Collections.Generic.List<UnityEngine.EventSystems.RaycastResult>();
            system.RaycastAll(data,hits);
            Check(hits.Count>0&&hits[0].gameObject==button,"Pointer reaches "+name);
            UnityEngine.EventSystems.ExecuteEvents.Execute(button,data,UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(button,data,UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
            UnityEngine.EventSystems.ExecuteEvents.Execute(button,data,UnityEngine.EventSystems.ExecuteEvents.pointerClickHandler);
        }

        public static async Task<string> Variants()
        {
            Check(Application.isPlaying&&GameSession.SavePath.StartsWith("/tmp/wiss-sunrise-")&&Hen,"Use fresh isolated village");
            var prefs=new[]{Seen,"mm_reduce_glow","sn_guide","sn_long","sn_slow"}
                .ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k)?(int?)PlayerPrefs.GetInt(k):null);
            try
            {
                PlayerPrefs.DeleteKey(Seen);
                PlayerPrefs.SetInt("sn_long",1);
                PlayerPrefs.SetInt("sn_slow",1);
                PlayerPrefs.SetInt("sn_guide",1);
                PlayerPrefs.SetInt("mm_reduce_glow",1);
                GameSession.Data.birthdayOpeningSeen=true;
                DayNight.WorldClock.Data.started=true;
                DayNight.WorldClock.SetPhase(DayNight.Phase.Day);
                Hen.Interact();
                await Open("Help the hen");
                await Task.Delay(550);
                await ClickAt("Next");
                await Press(Key.Tab);
                Game.SendMessage("OnApplicationFocus",false);
                try
                {
                    await Press(Key.Enter);
                    Check(Game.Teaching&&Exercise.mirrors[0].transform.position.y>2.55f,"Focus cancels pickup");
                }
                finally { Game.SendMessage("OnApplicationFocus",true); }
                await ClickAt("Skip tutorial");
                await Task.Delay(350);
                var save=GameSession.Data.sunrise;
                int prior=save.lastRewardDay;
                save.lastRewardDay=SunriseSession.Morning;
                try
                {
                    await ClickAt("Next");
                    Check(Game.panel.IsOpen&&!Game.Teaching&&Game.Board==null&&!save.introduced&&
                        !PlayerPrefs.HasKey(Seen)&&SunriseSession.id==null,"Stale invitation rejected");
                }
                finally {save.lastRewardDay=prior;}
                await Menu(Game.panel,"Back");
                await Returned(0);
                await Menu(Hen.panel,"Back");
                save.lastRewardDay=SunriseSession.Morning;
                Hen.Interact();
                await Open("Practice anyway");
                await Choose("Skip tutorial");
                Check(Prompt.Contains("No eggs"),"Practice cost explained");
                await Task.Delay(380);
                await Choose("Start warming");
                await Task.Delay(200);
                Check(Game.Board!=null&&Game.Lit==0&&Game.Hatched==0&&SunriseSession.practice&&
                    PlayerPrefs.GetInt(Seen)==1&&Game.hud.clock.text=="1:30"&&save.pending==0,"Skipped practice starts clean with longer rounds");
                return "PASS pointer navigation, focus, rejection, practice eligibility, skip and accessible start";
            }
            finally
            {
                foreach(var pair in prefs)
                    if(pair.Value.HasValue)PlayerPrefs.SetInt(pair.Key,pair.Value.Value);
                    else PlayerPrefs.DeleteKey(pair.Key);
                PlayerPrefs.Save();
            }
        }
        public static string Run()
        {
            Check(Application.isPlaying&&GameSession.SavePath.StartsWith("/tmp/wiss-sunrise-"),"Use a fresh isolated test save");
            Check(!SunriseSession.Resting&&Find<HenInteractable>()&&Find<InventoryController>().Model.Count(1)==0,"Expected fresh village");
            SessionState.SetString(StatusKey,"Running");
            Loop();
            return "Read SessionState.GetString(\"Wissgame.SunriseCheck\",\"\") for result";
        }
        static async void Loop()
        {
            var prefs=new[]{Seen,"briefing_seen_sunrise_nest","briefing_skip_sunrise_nest"}
                .ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k)?(int?)PlayerPrefs.GetInt(k):null);
            try
            {
                PlayerPrefs.DeleteKey(Seen);
                PlayerPrefs.SetInt("briefing_seen_sunrise_nest",1);
                PlayerPrefs.SetInt("briefing_skip_sunrise_nest",1);
                GameSession.Data.birthdayOpeningSeen=true;
                DayNight.WorldClock.Data.started=true;
                var hen=Find<HenInteractable>();
                var player=Find<CatMovement>();
                Vector2 start=(Vector2)hen.transform.position+Vector2.down*.8f;
                player.GetComponent<Rigidbody2D>().position=start;
                await Until(()=>player.GetComponent<PlayerInteraction>().Selected is HenInteractable,"hen trigger");
                foreach(var phase in new[]{DayNight.Phase.Dusk,DayNight.Phase.Night})
                {
                    DayNight.WorldClock.SetPhase(phase);
                    hen.Interact();
                    Check(hen.panel.message.text=="She is roosting. Come back in the morning.","Roosting");
                    hen.panel.Close();
                }
                DayNight.WorldClock.SetPhase(DayNight.Phase.Dawn);
                Check(SunriseSession.Morning==DayNight.WorldClock.Data.day+1,"Dawn eligibility");
                hen.Interact();
                Check(hen.panel.IsOpen,"Hen invitation");
                await MouseLesson();
                await KeyboardLesson();
                await Until(()=>Find<SunriseNestGameManager>()!=null,"coop");
                var g=Find<SunriseNestGameManager>();
                await Until(()=>g.State==SunriseNestGameManager.Phase.Playing,"first round");
                g.Pause();
                float clock=g.Elapsed;
                await Task.Delay(180);
                Check(clock==g.Elapsed&&GameplayState.ModalOpen&&Time.timeScale==0,"Pause");
                g.Resume();
                await Task.Delay(100);
                var interaction=g.cat.GetComponent<PlayerInteraction>();
                async Task Aim(int index,int angle)
                {
                    Vector2 p=g.view.rounds[g.Index].mirrors[index].transform.position;
                    g.cat.GetComponent<Rigidbody2D>().position=p+(Vector2.left);
                    await Until(()=>interaction.Selected is Mirror m&&m.index==index,"mirror "+index);
                    var plate=(Mirror)interaction.Selected;
                    for(int i=0;i<12&&(int)g.Board.angles[index]%180!=angle;i++)
                    {
                        int diff=(angle-(int)g.Board.angles[index]+360)%180;
                        if(diff>90)plate.Interact();else g.Turn(plate,1);
                        await Task.Delay(65);
                    }
                    Check((int)g.Board.angles[index]%180==angle,"Rotate");
                }
                int expected=0;
                for(int i=0;i<3;i++)
                {
                    await Until(()=>g.Index==i&&g.State==SunriseNestGameManager.Phase.Playing,"round "+i);
                    Check(g.Lit==0&&g.Exposure==0,"Empty floor");
                    var positions=Route(i);
                    for(int j=positions.Length-1;j>=0;j--)
                    {
                        g.Supply.Take(j,false);
                        g.Supply.Move(positions[j]);
                        Check(!g.Supply.Invalid,"Illegal placement "+i+"/"+j);
                        g.Supply.Drop();
                    }
                    var goals=new[]{new[]{45},new[]{30,135},new[]{0,120,0}}[i];
                    for(int j=0;j<goals.Length;j++)
                    {
                        await Aim(j,goals[j]);
                        if(j<goals.Length-1)Check(g.Hatched==expected&&g.Exposure==0,"No partial credit");
                    }
                    await Until(()=>g.Exposure>.2f,"all nests lit");
                    if(i==0)
                    {
                        await Aim(0,60);
                        await Until(()=>g.Exposure==0,"Interruption resets exposure");
                        await Aim(0,45);
                    }
                    if(i==1)await PauseHelp(g);
                    if(i==1)ScreenCapture.CaptureScreenshot("/tmp/wiss-sunrise-all.png");
                    expected+=i+2;
                    await Until(()=>g.Hatched==expected,"simultaneous hatch "+i);
                    Time.timeScale=1;
                }
                await Until(()=>g.State==SunriseNestGameManager.Phase.Result,"result");
                Check(g.Hatched==9&&g.Earned==4&&GameSession.Data.sunrise.pending==4,"Reward");
                await Menu(g.panel,"Warm them again");
                Check(SunriseSession.practice&&g.Hatched==0&&g.Lit==0&&g.Board.jars[0].y>g.Board.max.y,"Practice replay");
                g.Pause();
                g.Leave();
                await Until(()=>Find<InventoryController>()&&Find<InventoryController>().Model.Count(1)==4,"return delivery");
                Check(GameSession.Data.sunrise.pending==0&&Time.timeScale==1&&SunriseSession.Resting,"Cooldown and delivery");
                Check(Vector2.Distance(Find<CatMovement>().transform.position,start)<1.5f,"Return position");
                await Until(()=>!GameplayState.Transitioning,"village fade");
                DayNight.WorldClock.SetPhase(DayNight.Phase.Day);
                Check(SunriseSession.Resting,"Dawn shares the day reward");
                Hen.Interact();
                await Menu(Hen.panel,"How to play");
                await Until(()=>Game&&Game.Teaching&&!GameplayState.Transitioning,"repeat help");
                await Choose("Exit tutorial");
                await Until(()=>Hen&&Hen.panel.IsOpen&&!GameplayState.Transitioning,"repeat invitation");
                Check(Hen.panel.buttons[1].transform.Find("Focus").gameObject.activeSelf,"Practice help returns to help");
                await Menu(Hen.panel,"Practice anyway");
                await Until(()=>Game&&Game.Board!=null&&!GameplayState.Transitioning,"practice bypass");
                Check(SunriseSession.practice&&!Game.Teaching,"Seen and practice");
                Game.Pause();
                await Menu(Game.panel,"How to play");
                await Choose("Next");
                for(int i=0;i<4;i++)
                {
                    await Choose("Show me");
                    await Until(()=>Overlay.Find("Next/Label").GetComponent<TMPro.TMP_Text>().text=="Continue","demo "+i);
                    await Choose("Continue");
                }
                Check(Prompt.Contains("No eggs"),"Practice visit messaging");
                await Task.Delay(350);
                await Choose("Return to pause");
                Check(Game.Paused&&Game.Hatched==0&&GameSession.Data.sunrise.pending==0,"Practice stays paused");
                SessionState.SetString(StatusKey,"PASS dawn, roost, help, both control paths, cancellation, warming reset, clean board, exact pause, 9 chicks, 4 eggs, replay, delivery and practice");
            }
            catch(Exception ex){SessionState.SetString(StatusKey,ex.ToString());}
            finally
            {
                foreach(var pair in prefs)
                    if(pair.Value.HasValue)PlayerPrefs.SetInt(pair.Key,pair.Value.Value);
                    else PlayerPrefs.DeleteKey(pair.Key);
                PlayerPrefs.Save();
                if(Application.isPlaying&&Game&&Game.Paused&&!Game.Teaching)Game.Resume();
            }
        }
    }
}
