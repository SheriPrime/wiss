using UnityEngine;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using System.Threading.Tasks;
using static StormRoofRun.RoofRunGameManager;

namespace StormRoofRun
{
    public static class PlayCheckStormRoofRun
    {
        static T Find<T>() where T:Component=>UnityEngine.Object.FindAnyObjectByType<T>();
        static void Check(bool ok,string reason) { if(!ok)throw new Exception(reason); }
        static async Task Until(Func<bool> ready)
        {
            double stop=Time.realtimeSinceStartupAsDouble+15;
            while(!ready()){Check(Time.realtimeSinceStartupAsDouble<stop,"Timed out");await Task.Delay(30);}
        }
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        static FieldInfo Field(object o,string name)=>o.GetType().GetField(name,flags);
        static void Set(object o,string name,object value)=>Field(o,name).SetValue(o,value);
        static T Get<T>(object o,string name)=>(T)Field(o,name).GetValue(o);
        static void Call(object o,string name,params object[] args)=>o.GetType().GetMethod(name,flags).Invoke(o,args);
        const string Seen="tutorial_seen_storm_roof_run";
        static RoofRunGameManager Game=>Find<RoofRunGameManager>();
        static GameObject Overlay=>GameObject.Find("Guided tutorial");
        static string Prompt=>Overlay.transform.Find("Speech bubble/Prompt").GetComponent<TMPro.TMP_Text>().text;
        static async Task Choose(string label)
        {
            await Task.Delay(75);
            var button=Overlay.GetComponentsInChildren<UnityEngine.UI.Button>()
                .FirstOrDefault(b=>b.GetComponentInChildren<TMPro.TMP_Text>().text==label);
            Check(button,"Missing "+label+" at "+Prompt);
            button.onClick.Invoke();
        }
        static async Task Press(params Key[] keys)
        {
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));
            await Task.Delay(75);
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
            await Task.Delay(80);
        }
        static Vector2 Pixel(float x,float y)=>new Vector2(Screen.width*.5f,Screen.height*.5f)+
            new Vector2(x-240,135-y)*Mathf.Min(Screen.width/480f,Screen.height/270f);
        static async Task Click(float x,float y)
        {
            foreach(ushort b in new ushort[]{0,1,0})
            {
                InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=Pixel(x,y),buttons=b});
                await Task.Delay(65);
            }
        }
        static async Task Touch(float x,float y)
        {
            bool create=Touchscreen.current==null;
            var device=create?InputSystem.AddDevice<Touchscreen>():Touchscreen.current;
            try
            {
                foreach(var phase in new[]{UnityEngine.InputSystem.TouchPhase.Began,UnityEngine.InputSystem.TouchPhase.Ended})
                {
                    InputSystem.QueueStateEvent(device,new TouchState{phase=phase,touchId=1,position=Pixel(x,y)});
                    await Task.Delay(90);
                }
            }
            finally { if(create)InputSystem.RemoveDevice(device); }
        }
        static void NoRun()
        {
            var g=Game;
            Check(g.Teaching&&g.State==Phase.Tutorial&&!g.Paused&&g.Seed==0&&Get<string>(g,"runId")==null&&
                Get<StormSound>(g,"sound")==null&&Get<RoofCourse>(g,"course").count==0&&
                g.Elapsed==0&&Get<float>(g,"distance")==0&&Get<float>(g,"points")==0&&g.Repairs==0&&g.Attempted==0&&
                !PlayerPrefs.HasKey(Seen)&&GameSession.Data.storm.completed.Count==0&&GameSession.Data.storm.pending==0,
                "No real run or reward during teaching");
        }
        static async Task Arrive()
        {
            await Until(()=>Game&&!GameplayState.Transitioning);
            await Task.Delay(240);
            NoRun();
            Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length==1,"One EventSystem");
        }
        static async Task Return(int seeds)
        {
            await Until(()=>Find<StormVillageDirector>()&&!GameplayState.Transitioning);
            var d=Find<StormVillageDirector>();
            Check(d.neighbour.gameObject.activeInHierarchy&&GameSession.Data.storm.introduced&&!GameplayState.WorldInputBlocked&&
                Find<InventoryController>().Model.Count(8)==seeds&&!PlayerPrefs.HasKey(Seen),"Story only, villager ready");
            var saved=GameSession.Data.scenes.First(s=>s.scene=="EnterLobby").playerPosition;
            Check(Vector2.Distance(saved,Find<TilemapFarming>().player.position)<.25f,"Village position restored");
        }
        public static Task<string> Loop()=>Isolated(false);
        public static Task<string> Skip()=>Isolated(true);
        static async Task<string> Isolated(bool skip)
        {
            Check(Application.isPlaying&&GameSession.SavePath.StartsWith("/tmp/cocoa-milkmoon-storm-"),"Isolate save first");
            var keys=StormOptions.names.Select(name=>"Storm."+name)
                .Concat(new[]{Seen,"briefing_seen_storm_roof_run","briefing_skip_storm_roof_run"});
            var saved=keys.ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k)?(int?)PlayerPrefs.GetInt(k):null);
            var others=new[]{"tutorial_seen_milk_moon","tutorial_seen_sunrise_nest","tutorial_seen_cocoa_cave"}
                .ToDictionary(k=>k,k=>PlayerPrefs.GetInt(k,-1));
            try
            {
                GameSession.Data.birthdayOpeningSeen=true;
                PlayerPrefs.DeleteKey(Seen);
                PlayerPrefs.SetInt("briefing_skip_storm_roof_run",1);
                PlayerPrefs.SetInt("briefing_seen_storm_roof_run",1);
                var result=skip?await HeldSkip():await Story();
                Check(others.All(p=>PlayerPrefs.GetInt(p.Key,-1)==p.Value),"Other games untouched");
                return result;
            }
            finally
            {
                InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
                foreach(var p in saved)
                    if(p.Value.HasValue)PlayerPrefs.SetInt(p.Key,p.Value.Value);
                    else PlayerPrefs.DeleteKey(p.Key);
                PlayerPrefs.Save();
                StormOptions.Load();
            }
        }
        static async Task<string> HeldSkip()
        {
            var d=Find<StormVillageDirector>();
            var player=Find<TilemapFarming>().player;
            player.position=new Vector3(18,3,0);
            player.GetComponent<Rigidbody2D>().position=player.position;
            d.SendMessage("OnApplicationFocus",true);
            Set(d,"threshold",.05f);
            await Until(()=>Get<bool>(d,"playing"));
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(Key.Space));
            await Arrive();
            Check(Get<bool>(Game,"waitForRelease")&&Prompt.Contains("cross"),"Held cutscene skip");
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
            await Until(()=>!Get<bool>(Game,"waitForRelease"));
            await Click(420,18);
            Check(Prompt.Contains("Ready"),"Click Skip tutorial");
            await Press(Key.Enter);
            NoRun(); // rapid second activation cannot also start the run
            await Task.Delay(320);
            Game.rules.limit=0;
            await Choose("Start run");
            await Return(0);
            Check(ItemPickupUIController.instance.GetComponentsInChildren<TMPro.TMP_Text>()
                .Any(t=>t.text.Contains("unavailable")),"Rejected start explained");
            Find<StormVillageDirector>().Interact();
            await Arrive();
            await Choose("Skip tutorial");
            await Task.Delay(350);
            await Click(328,251);
            Check(!Game.Teaching&&Game.State==Phase.Running&&PlayerPrefs.GetInt(Seen)==1,"Skipped and started once");
            Game.Pause(true);
            for(int i=0;i<5;i++)
            {
                bool previous=StormOptions.Get(i);
                await Click(240,147+19*i);
                Check(Get<int>(Game,"menuRow")==4+i&&StormOptions.Get(i)!=previous,StormOptions.names[i]);
            }
            await Click(240,92);
            Check(Game.Teaching&&Game.Paused,"Clicked help");
            await Choose("Exit tutorial");
            Check(Game.Paused&&!Game.Teaching&&Get<int>(Game,"menuRow")==2,"Exit tutorial");
            await Click(240,112);
            await Until(()=>Find<StormVillageDirector>()&&!GameplayState.Transitioning);
            Check(Find<InventoryController>().Model.Count(8)==0,"No reward from help or abandonment");
            return "PASS held skip, double confirmation, rejection, fresh skip, pointer menu and all five options.";
        }
        static async Task Practice()
        {
            await Arrive();
            await Press(Key.Enter);
            await Press(Key.D);
            Check(Prompt.Contains("left"),"Wrong lane retry");
            await Choose("Previous");
            Check(Prompt.Contains("cross"),"Previous");
            await Click(342,251);
            await Press(Key.Tab);
            await Press(Key.Enter);
            await Until(()=>Prompt.Contains("Clear!"));
            await Task.Delay(1900);
            Check(Prompt.Contains("Clear!"),"Demo waits");
            await Choose("Try again");
            await Press(Key.LeftArrow);
            await Until(()=>Prompt.Contains("Clear!"));
            NoRun();
            await Press(Key.Escape);
            await Return(5);
            Find<StormVillageDirector>().Interact();
            await Arrive();
            await Choose("Skip tutorial");
            NoRun();
            await Choose("Back");
            await Return(5);
            Find<StormVillageDirector>().Interact();
            await Arrive();
            await Choose("Next");
            await Press(Key.A);
            await Until(()=>Prompt.Contains("Clear!"));
            await Choose("Continue");
            await Press(Key.Space);
            Check(Prompt.Contains("Wait"),"Early jump");
            await Until(()=>Prompt.Contains("SPACE"));
            await Press(Key.Space);
            await Until(()=>Prompt.Contains("planks"));
            await Until(()=>Prompt.Contains("landing"));
            await Choose("Continue");
            var nails=Get<RoofEvent>(Get<object>(Game,"lesson"),"first");
            await Press(Key.W);
            Check(Prompt.Contains("gold")&&nails.Left==4,"Wrong repair input");
            await Click(114,170);
            Check(nails.hits[0]==1,"Mouse hammer");
            await Touch(114,170);
            Check(nails.hits[0]==0,"Touch hammer");
            await Choose("Show me");
            await Until(()=>Prompt.Contains("secured"));
            await Choose("Try again");
            Check(nails.hits.All(n=>n==2),"Nail replay reset");
            foreach(var k in new[]{Key.A,Key.S,Key.D,Key.F}){await Press(k);await Press(k);}
            Check(nails.Left==0&&Prompt.Contains("secured"),"Keyboard repair");
            NoRun();
            await Choose("Continue");
            await Until(()=>Prompt.Contains("seeds"));
            NoRun();
            await Choose("Next");
            await Task.Delay(400);
            await Choose("Start run");
            Check(Game.State==Phase.Running&&!Game.Teaching&&Game.Elapsed==0&&Game.Score==0&&Game.Attempted==0&&
                PlayerPrefs.GetInt(Seen)==1&&Get<RoofCourse>(Game,"course").count>0,"Clean start");
        }
        static async Task<string> Story()
        {
            var d=Find<StormVillageDirector>();
            var bag=Find<InventoryController>();
            Check(bag.Model.Count(8)==0,"Fresh game starts without seeds");
            Check(Get<float>(d,"threshold")>=30&&Get<float>(d,"threshold")<=40,"Countdown range");
            GameplayState.ModalOpen=true;
            float paused=Get<float>(d,"elapsed");
            await Task.Delay(180);
            GameplayState.ModalOpen=false;
            Check(paused==Get<float>(d,"elapsed"),"Modal countdown");
            var farm=Find<TilemapFarming>();
            Vector3 initial=farm.player.position;
            foreach(var cell in farm.soilTilemap.cellBounds.allPositionsWithin)
                if(farm.soilTilemap.HasTile(cell)){farm.player.position=farm.soilTilemap.GetCellCenterWorld(cell);break;}
            Check(bag.AddItem(8,2),"Planting test seeds");
            Check(farm.TryInteract()&&bag.Model.Count(8)==1,"One seed");
            farm.TryInteract();
            Check(bag.Model.Count(8)==1,"Growing crop");
            farm.Restore(new List<CropSaveData>());
            bag.SetInventoryItems(new List<InventorySaveData>());
            farm.TryInteract();Check(farm.Capture().Count==0,"No free planting");
            string LastNotice()=>ItemPickupUIController.instance.GetComponentsInChildren<TMPro.TMP_Text>().Last().text;
            Check(LastNotice()=="You’ll need Wheat Seeds to plant here."&&d.GetInteractPrompt()=="","No spoilers");
            GameSession.Data.storm.introduced=true;
            Check(farm.TryInteract()&&LastNotice()=="Need seeds? Help fix roofs in the village!","Post-story hint");
            GameSession.Data.storm.introduced=false;
            farm.player.position=initial;
            Check(bag.AddItem(1,bag.slotCount*99),"Fill bag");
            GameSession.Data.storm.pending=5;
            Check(GameSession.Data.storm.Deliver(bag)==0,"Full bag");
            bag.RemoveItem(0,99);
            Check(bag.Model.Count(8)==5&&GameSession.Data.storm.pending==0,"Deferred delivery");
            Find<SaveController>().SaveGame();Find<SaveController>().LoadGame();
            Check(bag.Model.Count(8)==5,"No duplicate reward on load");
            if(d.village)
            {
                farm.player.position=new Vector3(18,3,0);
                farm.player.GetComponent<Rigidbody2D>().position=new Vector2(18,3);
                await Until(()=>d.village.Visiting);
                d.SendMessage("OnApplicationFocus",true);
            }
            Set(d,"threshold",Get<float>(d,"elapsed")+.05f);
            await Until(()=>Get<bool>(d,"playing"));
            Set(d,"film",4f);
            await Task.Delay(250);
            Check(Find<StormCanvas>().canvasRenderer.GetMesh().vertexCount>300,"Cutscene visible");
            var advance=d.GetType().GetMethod("AdvanceFilm",flags);
            bool Hold(float dt,bool down)=>(bool)advance.Invoke(d,new object[]{dt,down});
            Check(!Hold(.6f,true)&&!Hold(.01f,false)&&!Hold(.7f,true)&&Hold(.31f,true),"Continuous one-second skip");
            Set(d,"held",0f);
            Set(d,"film",5.4f);
            await Until(()=>Get<float>(d,"film")>=6.35f);
            Check(!GameplayState.Transitioning&&Find<StormCanvas>().canvasRenderer.GetMesh().vertexCount>300,"Cat leap before fade");
            await Until(()=>Get<float>(d,"film")>=7.3f);
            Check(!GameplayState.Transitioning,"Show landing before travel");
            await Practice();
            var g=Game;
            var seed=g.Seed;
            g.Pause(true);
            await Press(Key.DownArrow);
            await Press(Key.Enter);
            Check(seed!=g.Seed&&GameSession.Data.storm.pending==0,"Restart");
            int frames=Time.frameCount;
            double start=Time.realtimeSinceStartupAsDouble;
            await Task.Delay(3000);
            double fps=(Time.frameCount-frames)/(Time.realtimeSinceStartupAsDouble-start);
            Check(Find<StormCanvas>().canvasRenderer.GetMesh().vertexCount>300,"Runner visible");
            var course=Get<RoofCourse>(g,"course");
            Set(g,"laneBuffer",.1f);Set(g,"queuedLane",1);
            await Task.Delay(200);
            Check(Get<float>(g,"laneX")==1,"Lane move");
            Set(g,"distance",64.95f);
            await Until(()=>Get<int>(g,"cursor")==1);
            Check(Get<float>(g,"stumble")<=0,"Chimney dodge");
            Set(g,"distance",127.7f);Set(g,"jumpBuffer",.1f);
            await Until(()=>Get<int>(g,"cursor")==2);
            Check(Get<float>(g,"scramble")<=0,"Clean gap");
            int index=Array.FindIndex(course.events,e=>e.type==Hazard.Repair);
            var roof=course.events[index];
            Set(g,"cursor",index);Set(g,"distance",roof.start-.04f);
            await Until(()=>g.State==Phase.Repair&&Time.timeScale<.21f);
            Call(g,"Hit",0);
            Call(g,"OnApplicationFocus",false);
            float left=Get<float>(g,"remaining");
            await Task.Delay(120);
            Check(g.Paused&&Time.timeScale==0&&Get<float>(g,"remaining")==left,"Pause freezes window");
            var options=(bool[])typeof(StormOptions).GetField("values",BindingFlags.NonPublic|BindingFlags.Static).GetValue(null);
            bool[] previous=(bool[])options.Clone();
            try
            {
                for(int i=0;i<5;i++)options[i]=true;
                Call(g,"ApplyWindowOption");
                Check(Mathf.Abs(Get<float>(g,"window")-1.5f*roof.Window(false))<.001f,"Longer window");
                Check((float)g.GetType().GetProperty("Radius",flags).GetValue(g)>20,"Larger circles");
                Check(StormOptions.Reduced&&StormOptions.Still&&StormOptions.Keys,"Accessibility settings");
            }
            finally { previous.CopyTo(options,0);Call(g,"ApplyWindowOption"); }
            Call(g,"OnApplicationFocus",true);
            // The accessibility test rescales the remaining fraction twice. Snapshot help separately.
            Check(Mathf.Abs(Get<float>(g,"remaining")-left)<.00001f,"Longer window round trip");
            left=Get<float>(g,"remaining");
            var hits=(int[])roof.hits.Clone();
            float step=Time.fixedDeltaTime,scale=Get<float>(g,"slow"),clock=g.Elapsed,
                window=Get<float>(g,"window"),position=Get<float>(g,"distance");
            var id=Get<string>(g,"runId");
            int score=g.Score;
            var layout=course.events[index].start;
            await Press(Key.DownArrow);
            await Press(Key.DownArrow);
            await Press(Key.Enter);
            Check(g.Teaching&&g.Paused&&g.State==Phase.Repair,"Mid-repair walkthrough");
            await Choose("Next");
            await Choose("Show me");
            Call(g,"OnApplicationFocus",false);
            var lesson=Get<object>(g,"lesson");
            float age=Get<float>(lesson,"age");
            await Task.Delay(240);
            Check(Get<float>(lesson,"age")==age,"Help focus loss");
            Call(g,"OnApplicationFocus",true);
            await Until(()=>Prompt.Contains("Clear!"));
            await Press(Key.Escape);
            Check(g.Paused&&!g.Teaching&&Time.timeScale==0&&Get<int>(g,"menuRow")==2,"Return focus");
            void Unchanged()
            {
                Check(g.State==Phase.Repair&&g.Elapsed==clock&&g.Score==score&&Get<float>(g,"remaining")==left&&
                    Get<float>(g,"window")==window&&Get<float>(g,"slow")==scale&&Time.fixedDeltaTime==step&&
                    Get<float>(g,"distance")==position&&Get<string>(g,"runId")==id&&Get<int>(g,"cursor")==index+1&&
                    Get<RoofCourse>(g,"course")==course&&course.events[index]==roof&&layout==course.events[index].start&&
                    hits.SequenceEqual(roof.hits)&&g.Attempted==1&&g.Repairs==0,"Repair state survived help");
            }
            Unchanged();
            await Press(Key.Enter);
            await Choose("Next");
            await Choose("Show me");
            await Until(()=>Prompt.Contains("Clear!"));
            await Choose("Continue");
            await Choose("Show me");
            await Until(()=>Prompt.Contains("landing"));
            await Choose("Continue");
            await Choose("Show me");
            await Until(()=>Prompt.Contains("secured"));
            await Choose("Continue");
            await Choose("Next");
            await Task.Delay(310);
            await Choose("Return to pause");
            Check(g.Paused&&!g.Teaching&&Time.timeScale==0,"Help cannot resume the run");
            Unchanged();
            g.Pause(false);
            Unchanged();
            Check(Mathf.Abs(Time.timeScale-.2f)<.01f,"Resume slow motion");
            var circles=Get<Vector2[]>(g,"circles");
            for(int i=0;i<roof.count;i++)
            {
                if(i>0)Check(circles[i].x-circles[i-1].x>58,"Circle separation");
                for(int j=roof.hits[i];j>0;j--)Call(g,"Tap",circles[i]);
            }
            Check(g.Repairs==1&&g.State==Phase.Running,"Repair");
            await Until(()=>Time.timeScale==1);
            Check(g.rules.target==1200,"Roof Run target");
            Set(g,"points",(float)g.rules.target);
            await Until(()=>g.State==Phase.Result);
            Check(GameSession.Data.storm.pending==7,"Bonus");
            Check(g.Elapsed<g.rules.limit,"Early finish");
            await Press(Key.Enter);
            Check(g.State==Phase.Running&&!g.Teaching&&Get<string>(g,"runId")!=id,"Run again");
            index=Array.FindIndex(course.events,e=>e.type==Hazard.Repair);
            roof=course.events[index];
            Set(g,"cursor",index);Set(g,"distance",roof.start-.04f);
            await Until(()=>g.State==Phase.Repair);
            Set(g,"points",1000f);Set(g,"remaining",.001f);
            await Until(()=>g.State==Phase.Running);
            Check(g.Repairs==0&&Math.Abs(g.Score-(1000-150*roof.count))<4,"Miss penalties");
            Check(g.rules.limit==150,"Original timeout");
            Set(g,"<Elapsed>k__BackingField",g.rules.limit-.15f);
            await Until(()=>g.State==Phase.Result);
            Check(GameSession.Data.storm.pending==9,"Partial result");
            g.Back();
            await Until(()=>Find<StormVillageDirector>()&&!GameplayState.Transitioning);
            Check(Find<InventoryController>().Model.Count(8)==14&&GameSession.Data.storm.pending==0,"Returned seeds");
            Check(Time.timeScale==1&&Math.Abs(Time.fixedDeltaTime-.02f)<.0001f,"Restored clock");
            Find<StormVillageDirector>().Interact();
            await Until(()=>Find<RoofRunGameManager>()&&!GameplayState.Transitioning);
            Check(Game.State==Phase.Running&&!Game.Teaching,"Returning villager bypasses tutorial");
            Game.Back();
            await Until(()=>Find<StormVillageDirector>()&&!GameplayState.Transitioning);
            Check(Find<InventoryController>().Model.Count(8)==14,"Abandonment");
            return $"PASS: village, farming, deferred delivery, cutscene, practice, cancellation, runner, pause help, repair, results, replay. Runner {fps:F1} FPS over 3s.";
        }
    }
}
