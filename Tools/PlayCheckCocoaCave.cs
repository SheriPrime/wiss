using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static CocoaCave.CocoaCaveSession;

namespace CocoaCave
{
    public static class PlayCheckCocoaCave
    {
        static T Find<T>() where T:Component => UnityEngine.Object.FindAnyObjectByType<T>();
        static void Check(bool test,string why) { if (!test) throw new Exception(why); }
        static async Task Wait(Func<bool> check)
        {
            double deadline=Time.realtimeSinceStartupAsDouble+25;
            while(!check()) { Check(Time.realtimeSinceStartupAsDouble<deadline,"Timed out waiting for "+check.Method.Name);await Task.Delay(40); }
        }
        static Vector2 Approach(Component door)
        {
            var boxes=door.GetComponentsInChildren<BoxCollider2D>();
            var trigger=boxes.Single(c=>c.isTrigger);
            var rock=boxes.Single(c=>!c.isTrigger);
            Vector2 direction=door is Door ? Vector2.down : Vector2.up;
            Vector2 point=(Vector2)trigger.bounds.center-direction*.5f;
            Check(trigger.OverlapPoint(point) && !rock.OverlapPoint(point),"Clear approach to "+door.name);
            Check(Physics2D.CapsuleCastAll(point,new Vector2(.8f,1.06f),CapsuleDirection2D.Vertical,0,direction,1f)
                .Any(hit=>hit.collider==rock && hit.distance>0),"Solid cave wall at "+door.name);
            return point;
        }
        static int Reachable(CaveGameManager g)
        {
            var collider=Find<TilemapCollider2D>();
            Check(collider.shapeCount>0,"Missing collision");
            var queue=new Queue<Vector2Int>();
            var visited=new HashSet<Vector2Int>();
            var start=new Vector2Int(0,-28);
            queue.Enqueue(start);
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                if(visited.Contains(p)||Math.Abs(p.x)>64||Math.Abs(p.y)>36)continue;
                if(Physics2D.OverlapBoxAll((Vector2)p*.5f,new Vector2(.82f,1.14f),0)
                    .Any(c=>!c.isTrigger && c.attachedRigidbody==null || c==collider))continue;
                visited.Add(p);
                queue.Enqueue(p+Vector2Int.up);queue.Enqueue(p+Vector2Int.down);
                queue.Enqueue(p+Vector2Int.left);queue.Enqueue(p+Vector2Int.right);
            }
            foreach(var t in g.pods.Select(p=>p.shell.transform).Concat(g.motes.Select(m=>m.mote.transform)))
                Check(visited.Any(v=>Vector2.Distance((Vector2)v*.5f,t.position)<.65f),"Unreachable collectible");
            var exit=Approach(g.exit);
            Check(visited.Any(v=>Vector2.Distance((Vector2)v*.5f,exit)<.5f),"Unreachable cave exit");
            return visited.Count;
        }
        const string Seen="tutorial_seen_cocoa_cave";
        static CaveGameManager Game=>Find<CaveGameManager>();
        static ForagerInteractable Npc=>Find<ForagerInteractable>();
        static CaveEntrance Gate=>Find<CaveEntrance>();
        static Transform Overlay=>GameObject.Find("Guided tutorial").transform;
        static string Prompt=>Overlay.Find("Speech bubble/Prompt").GetComponent<TMPro.TMP_Text>().text;
        static int Dots=>Overlay.Cast<Transform>().Count(t=>t.name=="Step");
        static string Snapshot()=>JsonUtility.ToJson(Data)+"|"+string.Join(",",GameSession.Data.inventoryItems
            .Select(i=>i.slotIndex+"-"+i.itemID+"-"+i.quantity));
        static async Task Dialogue(string name)
        {
            await Task.Delay(100);
            var panel=Npc.panel;
            int i=Array.FindIndex(panel.labels,l=>l.gameObject.activeInHierarchy&&l.text==name);
            Check(panel.IsOpen&&i>=0,"Missing dialogue button "+name);
            panel.buttons[i].onClick.Invoke();
        }
        static async Task Choose(string name)
        {
            await Task.Delay(90);
            var button=Overlay.GetComponentsInChildren<UnityEngine.UI.Button>()
                .FirstOrDefault(b=>b.GetComponentInChildren<TMPro.TMP_Text>().text==name);
            Check(button,"Missing tutorial control "+name+" at "+Prompt);
            button.onClick.Invoke();
        }
        static async Task KeyPress(Key key,int ms=80)
        {
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));
            try { await Task.Delay(ms); }
            finally { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); }
            await Task.Delay(85);
        }
        static async Task HoldUntil(Key key,string response)
        {
            InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));
            try { await Wait(()=>Prompt.Contains(response)); }
            finally { InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState()); }
            await Task.Delay(100);
        }
        static async Task Click(float x,float y)
        {
            var pixel=new Vector2(Screen.width,Screen.height)/2+new Vector2(x-240,135-y)*Game.hud.count.canvas.scaleFactor;
            foreach(ushort b in new ushort[]{0,1,0})
            {
                InputSystem.QueueStateEvent(Mouse.current,new MouseState{position=pixel,buttons=b});
                await Task.Delay(60);
            }
        }
        static async Task Arrive()
        {
            await Wait(()=>Game&&!GameplayState.Transitioning);
            Game.SendMessage("OnApplicationFocus",true);
            await Wait(()=>Game.Teaching);
            await Task.Delay(180);
            Check(!Game.ambience.isPlaying&&!Game.sound.hint.isPlaying&&!Game.sound.hum.isPlaying,"No live loops");
            Check(UnityEngine.Object.FindObjectsByType<UnityEngine.EventSystems.EventSystem>().Length==1,"EventSystem");
            Isolated();
        }
        static void Isolated()
        {
            Check(Game.Teaching&&Game.Meter.Value==100&&!Game.cat.gameObject.activeSelf&&!Game.exit.enabled&&
                Game.pods.All(p=>!p.shell.gameObject.activeSelf&&!p.glint.gameObject.activeInHierarchy)&&
                Game.motes.All(m=>!m.mote.gameObject.activeInHierarchy)&&
                Game.mushrooms.All(m=>!m.cap.gameObject.activeInHierarchy)&&GameplayState.ModalOpen,"Live cave isolated");
        }
        static async Task Village()
        {
            await Wait(()=>Npc&&!GameplayState.Transitioning);
            await Task.Delay(180);
        }
        static async Task Go()
        {
            var p=GameObject.FindWithTag("Player");
            p.GetComponent<Rigidbody2D>().position=Approach(Gate);
            await Task.Delay(200);
            Check(p.GetComponent<PlayerInteraction>().eKeyPrompt.activeSelf,"Entrance trigger");
            Gate.Interact();
            if(!Data.hesitated)
            {
                Check(Npc.face.flipX&&Npc.panel.portrait.rectTransform.localScale.x<0,"Hesitation portrait");
                await Dialogue("Take a breath");
                Check(Npc.panel.portrait.rectTransform.localScale.x>0,"Portrait restored");
                await Dialogue("Go inside");
            }
        }
        static async Task Help(bool full)
        {
            string text=Npc.panel.message.text, before=Snapshot();
            int seen=PlayerPrefs.GetInt(Seen,-1);
            bool flip=Npc.face.flipX;
            var portrait=Npc.panel.portrait.rectTransform.localScale;
            await Dialogue("How to play");
            await Arrive();
            bool shorter=Data.Count==Goal||Data.quest==ForagerCocoaQuest.Complete;
            Check(Dots==(shorter?5:6)&&!Overlay.Find("Skip tutorial").gameObject.activeSelf,"Help length");
            Check(!shorter||!GameObject.Find("Entrance practice").transform.Find("Practice cocoa"),"No sample after goal");
            if(full)
            {
                await Choose("Next");
                foreach(string expected in shorter ? new[]{"follows","firefly","finds"} : new[]{"follows","practice pod","firefly","finds"})
                {
                    await Choose("Show me");
                    await Wait(()=>Prompt.Contains(expected)&&Overlay.Find("Next").GetComponentInChildren<TMPro.TMP_Text>().text=="Continue");
                    await Choose("Continue");
                }
                Check(Data.quest==ForagerCocoaQuest.Complete ? !Prompt.Contains("Trade")&&!Prompt.Contains("Chocolate") :
                    Data.Count==Goal ? Prompt.Contains("forager") : Prompt.Contains((Goal-Data.Count)+" pods left"),"Context-sensitive Ready");
                await Task.Delay(340);
                await Choose("Done");
            }
            else await Choose("Exit tutorial");
            await Village();
            Check(Npc.panel.IsOpen&&Npc.panel.message.text==text&&Npc.panel.buttons[2].transform.Find("Focus").gameObject.activeSelf&&
                flip==Npc.face.flipX&&portrait==Npc.panel.portrait.rectTransform.localScale,"Restore exact dialogue");
            Check(before==Snapshot()&&seen==PlayerPrefs.GetInt(Seen,-1),"Help cannot trade, deliver or change progress");
            await Dialogue("Back");
        }
        static async Task Practice()
        {
            var spawn=Game.cat.position;
            string before=Snapshot();
            var bytes=System.IO.File.ReadAllBytes(GameSession.SavePath);
            await Click(342,251);
            await KeyPress(Key.Q);
            Check(Prompt.Contains("Try"),"Wrong input");
            await Choose("Previous");
            Check(Prompt.Contains("lantern"),"Previous");
            await KeyPress(Key.Enter);
            await KeyPress(Key.Tab);
            await KeyPress(Key.Enter);
            await Wait(()=>Prompt.Contains("follows"));
            await Task.Delay(2000);
            Check(Prompt.Contains("follows"),"Demonstration waits for input");
            await Choose("Try again");
            var cat=GameObject.Find("Practice cat").transform;
            Check(cat.position==spawn,"Retry reset");
            await HoldUntil(Key.W,"follows");
            Check(Prompt.Contains("follows")&&cat.position!=spawn&&Game.cat.position==spawn,"Practice movement");
            await Choose("Continue");
            await Task.Delay(300);
            Check(Game.sound.hint.isPlaying&&Game.sound.hint.volume>0&&GameObject.Find("Practice glint").GetComponent<SpriteRenderer>().enabled,"Sample hints");
            Game.SendMessage("OnApplicationFocus",false);
            var pos=cat.position;
            await KeyPress(Key.RightArrow,300);
            Check(!Game.sound.hint.isPlaying&&cat.position==pos,"Focus loss");
            Game.SendMessage("OnApplicationFocus",true);
            await Task.Delay(120);
            await HoldUntil(Key.RightArrow,"practice pod");
            Check(Prompt.Contains("practice pod")&&!Game.sound.hint.isPlaying&&Game.hud.count.text=="0 / 10","Isolated pickup");
            await Choose("Continue");
            await Wait(()=>Prompt.Contains("mushroom"));
            var glow=GameObject.Find("Practice lantern").transform;
            float small=glow.localScale.x;
            Check(Game.hud.fill.fillAmount<.3f,"Practice light reduced");
            await HoldUntil(Key.A,"Brighter");
            await Wait(()=>Prompt.Contains("firefly"));
            Check(glow.localScale.x>small&&Game.hud.fill.fillAmount==1,"Practice recharge");
            await Choose("Continue");
            await KeyPress(Key.E);
            Check(Prompt.Contains("closer"),"Early E");
            await HoldUntil(Key.DownArrow,"Press E");
            Check(Prompt.Contains("Press E"),"At door");
            await KeyPress(Key.E);
            Check(Prompt.Contains("finds")&&!GameplayState.Transitioning,"Practice exit");
            Isolated();
            await Choose("Continue");
            Check(Prompt.Contains("2 Chocolate")&&cat.position==spawn&&Game.cat.position==spawn,"Ready state");
            Check(before==Snapshot()&&bytes.SequenceEqual(System.IO.File.ReadAllBytes(GameSession.SavePath))&&!PlayerPrefs.HasKey(Seen),
                "Teaching changed the save, inventory or preference");
            await Task.Delay(330);
            await Choose("Start exploring");
            Check(Game.cat.position==spawn&&Game.cat.gameObject.activeSelf&&Game.exit.enabled&&Game.Meter.Value==100&&
                Game.ambience.isPlaying&&Game.State==CaveGameManager.Phase.Exploring&&!Game.Teaching&&!GameplayState.ModalOpen&&
                !GameObject.Find("Entrance practice")&&Data.hesitated&&Data.visits==1&&PlayerPrefs.GetInt(Seen)==1,"Clean start");
        }
        // Each entry point needs a fresh EnterLobby session with an isolated save.
        public static Task<string> Loop()=>Run(Partial);
        public static Task<string> Single()=>Run(OneVisit);
        public static Task<string> Delivery()=>Run(Pending);
        static async Task<string> Run(Func<Task<string>> scenario)
        {
            Check(Application.isPlaying && GameSession.SavePath.StartsWith("/tmp/cocoa-")&&Npc&&Data.quest==ForagerCocoaQuest.NotStarted,
                "Use fresh isolated EnterLobby Play Mode");
            var original=new[]{Seen,"briefing_seen_cocoa_cave","briefing_skip_cocoa_cave"}
                .ToDictionary(k=>k,k=>PlayerPrefs.HasKey(k)?(int?)PlayerPrefs.GetInt(k):null);
            var others=new[]{"milk_moon","sunrise_nest","storm_roof_run"}.ToDictionary(k=>k,k=>PlayerPrefs.GetInt("tutorial_seen_"+k,-1));
            try
            {
                PlayerPrefs.DeleteKey(Seen);
                PlayerPrefs.SetInt("briefing_seen_cocoa_cave",1);
                PlayerPrefs.SetInt("briefing_skip_cocoa_cave",1);
                GameSession.Data.birthdayOpeningSeen=true;
                Gate.Interact();
                Check(!GameplayState.Transitioning&&Npc.panel.IsOpen&&Npc.panel.message.text.Contains("lantern"),"Locked gate");
                await Dialogue("Back");
                Npc.Interact();
                await Task.Delay(200);
                Check(!Npc.panel.message.isTextOverflowing&&Npc.panel.message.text.Contains("Would you go"),"Quest offer");
                await Dialogue("Maybe later");
                Check(Data.quest==ForagerCocoaQuest.NotStarted&&!Npc.panel.IsOpen,"Decline");
                Npc.Interact();
                await Dialogue("I'll go");
                Check(Data.quest==ForagerCocoaQuest.Active&&Npc.panel.message.text.Contains("ten pods"),"Accepted");
                await Help(false);
                var result=await scenario();
                Check(others.All(p=>PlayerPrefs.GetInt("tutorial_seen_"+p.Key,-1)==p.Value),"Other flags changed");
                return result;
            }
            finally
            {
                foreach(var pair in original)
                    if(pair.Value.HasValue)PlayerPrefs.SetInt(pair.Key,pair.Value.Value);
                    else PlayerPrefs.DeleteKey(pair.Key);
                PlayerPrefs.Save();
            }
        }
        static async Task<string> Pending()
        {
            // Fill the inventory and carry a recovered ten-pod delivery across help and cancellation.
            var bag=Find<InventoryController>();
            Check(bag.AddItem(1,bag.slotCount*99),"Fill inventory");
            // An older save spent one of the ten collected pods before the trade.
            Data.pending=Goal-1;
            Data.pods=(1<<Goal)-1;
            Data.motes=1;
            Data.visits=1;
            Data.singleVisit=Data.hesitated=true;
            SaveController.SaveBeforeTravel();
            Npc.Interact();
            Check(Data.pending==Goal && Npc.panel.message.text.Contains("room"),"Restore only the missing quest pod");
            await Help(true);
            string before=Snapshot();
            await Go();
            await Arrive();
            await Choose("Skip tutorial");
            Check(Prompt.Contains("forager"),"Direct player to trade");
            await Choose("Back");
            await Village();
            Check(before==Snapshot()&&!PlayerPrefs.HasKey(Seen),"Preserve pending delivery and single visit");
            await Go();
            await Arrive();
            await Choose("Skip tutorial");
            await Task.Delay(350);
            var write=typeof(GameSession).GetField("canWrite",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static);
            var original=write.GetValue(null);
            try
            {
                write.SetValue(null,false);
                await Choose("Start exploring");
            }
            finally { write.SetValue(null,original); }
            Check(Game.State==CaveGameManager.Phase.Leaving && !GameplayState.Transitioning,
                "Rejected visit waits for a successful save before returning");
            // The retry prompt is IMGUI, outside the Input System events used by these checks.
            var loader=Find<LevelLoader>();
            var target=(string)typeof(LevelLoader).GetField("retryScene",System.Reflection.BindingFlags.NonPublic |
                System.Reflection.BindingFlags.Instance).GetValue(loader);
            Check(target=="EnterLobby","Village retry available");
            loader.LoadSceneWithRetry(target);
            await Village();
            Check(before==Snapshot()&&!PlayerPrefs.HasKey(Seen)&&ItemPickupUIController.instance
                .GetComponentsInChildren<TMPro.TMP_Text>().Any(t=>t.text.Contains("unavailable")),"Rejected visit rollback");
            bag=Find<InventoryController>();
            Check(bag.RemoveItem(0,99)&&Data.pending==0&&bag.Model.Count(Pod)==Goal,"Pending delivered once");
            Npc.Interact();
            Check(Data.quest==ForagerCocoaQuest.Complete&&bag.Model.Count(Chocolate)==Reward&&Data.singleVisit,"Trade after rejection");
            return "PASS pending help, shorter lesson, cancellation, rejection, delivery and trade";
        }
        static async Task<string> OneVisit()
        {
            Npc.returnRawPods=true;
            await Go();
            await Arrive();
            await Click(328,18);
            Check(Prompt.Contains("2 pods"),"Raw reward preview");
            await KeyPress(Key.Enter);
            Check(Game.Teaching&&Data.visits==0,"Double confirmation");
            await Task.Delay(330);
            await Click(328,251);
            Check(Data.visits==1&&Data.hesitated&&PlayerPrefs.GetInt(Seen)==1,"Skip then start");
            foreach(var pod in Game.pods)
            {
                Game.cat.GetComponent<Rigidbody2D>().position=pod.shell.transform.position;
                await Task.Delay(150);
            }
            Check(Data.singleVisit&&Data.Count==Goal,"Single-visit eligibility");
            Game.exit.Interact();
            await Village();
            Npc.returnRawPods=true;
            Npc.Interact();
            Check(Npc.panel.message.text.Contains("one trip")&&Find<InventoryController>().Model.Count(Pod)==2&&
                Find<InventoryController>().Model.Count(Chocolate)==0&&Data.quest==ForagerCocoaQuest.Complete,"Raw trade");
            await Help(false);
            Check(Data.visits==1&&Data.singleVisit&&Find<InventoryController>().Model.Count(Pod)==2,"No second trade");
            return "PASS skipped start, single visit, raw trade and help";
        }
        static async Task<string> Partial()
        {
            await Go();
            await Arrive();
            await Choose("Next");
            await KeyPress(Key.W,200);
            await KeyPress(Key.Escape);
            await Village();
            Check(Data.quest==ForagerCocoaQuest.Active&&!Data.hesitated&&Data.visits==0&&!PlayerPrefs.HasKey(Seen)&&
                !Npc.panel.IsOpen&&Vector2.Distance(GameObject.FindWithTag("Player").transform.position,Approach(Gate))<.25f,"Cancel at entrance");
            await Go();
            await Arrive();
            await Choose("Skip tutorial");
            await Choose("Back");
            await Village();
            Check(!Data.hesitated&&Data.visits==0&&!PlayerPrefs.HasKey(Seen),"Back at Ready");
            await Go();
            await Arrive();
            await Practice();
            var g=Find<CaveGameManager>();
            Check(g && Data.Count==0 && Data.quest==ForagerCocoaQuest.Active,"Start at first cave entry");
            int cells=Reachable(g);
            await Task.Delay(1200);
            int frames=Time.frameCount;
            double time=Time.realtimeSinceStartupAsDouble;
            await Task.Delay(5000);
            double fps=(Time.frameCount-frames)/(Time.realtimeSinceStartupAsDouble-time);
            void Move(Transform t) => g.cat.GetComponent<Rigidbody2D>().position=t.position;
            Move(g.patches[0].pool.transform);
            float before=g.Meter.Value;
            await Wait(()=>g.Meter.Value<before-4&&g.lantern.Radius<1.5f);
            Check(g.Meter.Value<before-4 && g.lantern.Radius<1.5f,"Shadow drain");
            g.Meter.Add(-100);
            await Task.Delay(120);
            Check(g.lantern.Radius==.9f,"Light floor");
            Move(g.mushrooms[0].cap.transform);
            await Wait(()=>g.Meter.Value>2&&g.lantern.Radius>.9f);
            Check(g.Meter.Value>2 && g.lantern.Radius>.9f,"Recharge");
            Move(g.motes[0].mote.transform);
            await Task.Delay(170);
            Check(g.Meter.Value>15 && Data.motes==1,"Mote refill");
            for(int i=0;i<Goal;i++)
            {
                Move(g.pods[i].shell.transform);
                await Task.Delay(160);
                Check(Data.Count==i+1 && g.pods[i].Taken,"Missing pod "+i);
                if(i!=2)continue;
                g.cat.GetComponent<Rigidbody2D>().position=Approach(g.exit);
                await Task.Delay(120);
                Check(g.cat.GetComponent<PlayerInteraction>().eKeyPrompt.activeSelf,"Door prompt");
                g.exit.Interact();
                await Wait(()=>Find<ForagerInteractable>() && !GameplayState.Transitioning);
                var f=Find<ForagerInteractable>();
                f.Interact();
                Check(f.panel.message.text.Contains("start") && Find<InventoryController>().Model.Count(Pod)==3,"Partial delivery");
                await Help(true);
                Check(Data.visits==1&&Data.motes==1&&Data.Count==3,"Partial help");
                Find<CaveEntrance>().Interact();
                await Wait(()=>Find<CaveGameManager>() && !GameplayState.Transitioning);
                g=Find<CaveGameManager>();
                Check(!g.Teaching&&Data.visits==2&&g.pods.Take(3).All(p=>p.Taken) && !g.motes[0].mote.enabled,"Persistence");
            }
            Check(!Data.singleVisit&&g.State==CaveGameManager.Phase.Complete,"Completion");
            g.exit.Interact();
            await Wait(()=>Find<ForagerInteractable>() && !GameplayState.Transitioning);
            var npc=Find<ForagerInteractable>();
            npc.Interact();
            var inventory=Find<InventoryController>().Model;
            Check(inventory.Count(Pod)==0 && inventory.Count(Chocolate)==2 && Data.quest==ForagerCocoaQuest.Complete,"Trade");
            await Help(true);
            npc=Npc;
            inventory=Find<InventoryController>().Model;
            npc.Interact();npc.panel.Close();
            Check(inventory.Count(Chocolate)==2 && GameSession.Reload() && Data.quest==ForagerCocoaQuest.Complete,"Duplicate or missing reward");
            Find<CaveEntrance>().Interact();
            await Wait(()=>Find<CaveGameManager>() && !GameplayState.Transitioning);
            Check(Data.visits==3&&!Game.Teaching&&Find<CaveGameManager>().pods.All(p=>p.Taken),"Respawn");
            return $"5s average {fps:F1} FPS at {Screen.width}x{Screen.height}. Reachable half-unit positions: "+cells+". Light, pickups, partial exit, delivery, save reload and revisit passed.";
        }
    }
}
