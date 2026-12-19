using UnityEngine;
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using Unity.Cinemachine;
using Object=UnityEngine.Object;

namespace Honeywick
{
    public static class CheckHoneywick
    {
        static void Require(bool ok,string message){if(!ok)throw new Exception(message);}
        static T Find<T>() where T:Component=>Object.FindAnyObjectByType<T>();
        public static string Routes()
        {
            Require(Application.isPlaying,"Enter Play Mode");
            var player=Find<CatMovement>();
            var shape=player.GetComponent<CapsuleCollider2D>();
            var found=new HashSet<Vector2Int>();var visited=new HashSet<Vector2Int>();
            var queue=new Queue<Vector2Int>();
            var buffer=new Collider2D[16];
            var filter=new ContactFilter2D{useTriggers=false};
            queue.Enqueue(new Vector2Int(-12,-7));
            var steps=new[]{Vector2Int.right,Vector2Int.left,Vector2Int.up,Vector2Int.down};
            while(queue.Count>0)
            {
                var p=queue.Dequeue();
                if(p.x< -18||p.x>108||p.y< -43||p.y>17||!visited.Add(p))continue;
                var pos=(Vector2)p/2+shape.offset;
                int n=Physics2D.OverlapCapsule(pos,shape.size,shape.direction,0,filter,buffer);
                bool blocked=false;
                for(int i=0;i<n;i++)if(buffer[i]!=shape&&!buffer[i].isTrigger){blocked=true;break;}
                if(blocked)continue;
                found.Add(p);
                foreach(var d in steps)queue.Enqueue(p+d);
            }
            var life=Find<HoneywickLife>();
            string missing="";
            foreach(var b in life.GetComponentsInChildren<BoxCollider2D>().Where(c=>c.isTrigger))
                if(!found.Any(p=>b.OverlapPoint((Vector2)p/2)))missing+=b.name+", ";
            foreach(var t in life.transform.Cast<Transform>().Where(t=>new[]{"mill","inn","post","bakery","cottage","flowers","hall","hearth"}.Contains(t.name)))
            {
                var point=new Vector2(t.position.x,t.GetComponent<BoxCollider2D>().bounds.min.y-1);
                if(!found.Any(p=>Vector2.Distance((Vector2)p/2,point)<.9f))missing+=t.name+" front door, ";
            }
            foreach(int x in new[]{15,16})foreach(int y in new[]{-8,-7,-6})
                if(!found.Contains(new Vector2Int(x*2+1,y*2+1)))missing+="plot "+x+","+y+"; ";
            Require(found.Contains(new Vector2Int(64,-9)),"No passage from home to fountain, east reach "+found.Max(p=>p.x)/2f);
            Require(!found.Contains(new Vector2Int(22,1))&&!found.Contains(new Vector2Int(100,-4)),"Walkable water");
            Require(missing.Length==0,"Inaccessible: "+missing);
            return found.Count+" reachable samples. Bridge, all interactions, doorsteps and plots reachable.";
        }
        public static async Task<string> Loop()
        {
            Require(Application.isPlaying&&GameSession.SavePath.StartsWith("/tmp/cocoa-milkmoon-storm-"),"Isolated test only");
            var body=Find<CatMovement>().GetComponent<Rigidbody2D>();
            var life=Find<HoneywickLife>();var storm=Find<StormRoofRun.StormVillageDirector>();
            storm.SendMessage("OnApplicationFocus",true);
            var clock=typeof(StormRoofRun.StormVillageDirector).GetField("elapsed",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
            var camera=Find<CinemachineConfiner2D>();
            var driver=body.GetComponent<CatActionController>();
            var move=body.GetComponent<CatMovement>();
            var input=typeof(CatMovement).GetField("input",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            body.position=new Vector2(7.75f,3);
            driver.enabled=false;
            try
            {
                await Task.Delay(150);
                float then=(float)clock.GetValue(storm);
                await Task.Delay(180);
                Require(then==(float)clock.GetValue(storm),"Storm outside village");
                input.SetValue(move,Vector2.right);
                float started=Time.time;while(body.position.x<15.2f&&Time.time-started<6)await Task.Delay(40);
                Require(life.Visiting&&camera.BoundingShape2D.name=="Honeywick bounds","East crossing "+body.position);
                storm.SendMessage("OnApplicationFocus",true);await Task.Delay(170);
                Require((float)clock.GetValue(storm)>then,"Village countdown");
                input.SetValue(move,Vector2.left);
                started=Time.time;while(body.position.x>5.7f&&Time.time-started<7)await Task.Delay(40);
                Require(!life.Visiting&&camera.BoundingShape2D.name=="t1","West crossing "+body.position+" "+camera.BoundingShape2D.name);
            }
            finally{move.StopMovement();driver.enabled=true;}
            foreach(var n in life.GetComponentsInChildren<NPC>())
            {
                body.position=(Vector2)n.transform.position+(n.name=="Ferry timetable"?Vector2.left:Vector2.down)*.99f;
                await Task.Delay(125);
                Require(body.GetComponent<PlayerInteraction>().eKeyPrompt.activeSelf,"Prompt: "+n.name);
                n.Interact();Require(NPC.Active==n&&n.dialogueUI.activeSelf,"Dialogue "+n.name);
                n.closeButton();
            }
            var bag=Find<InventoryController>();
            var stalls=life.GetComponentsInChildren<MarketCounter>().OrderByDescending(s=>s.bakery).ToArray();
            int coins=GameSession.Coins;
            bag.AddItem(4,1);bag.AddItem(1,1);int count=bag.Model.Count(MarketCounter.Sugar);
            foreach(var counter in stalls)
            {
                body.position=(Vector2)counter.transform.position+Vector2.down*.62f;
                await Task.Delay(125);
                Require(body.GetComponent<PlayerInteraction>().eKeyPrompt.activeSelf,"Counter prompt");
                counter.Interact();await Task.Delay(100);
                Require(counter.panel.IsOpen,"Market");counter.panel.buttons[0].onClick.Invoke();
                if(counter.bakery){await Task.Delay(100);counter.panel.buttons[1].onClick.Invoke();}
                counter.panel.Close();
            }
            Require(bag.Model.Count(MarketCounter.Sugar)==count+1&&GameSession.Coins==coins,"Trading");
            body.position=new Vector2(15.5f,-6.5f);
            await Task.Delay(120);
            var farm=Find<TilemapFarming>();
            Require(bag.AddItem(8,1),"Planting test seed");
            Require(farm.TryInteract()&&farm.Capture().Any(c=>c.cell.x==15),"Planting");
            Find<SaveController>().SaveGame();body.position=Vector2.zero;Find<SaveController>().LoadGame();
            await Task.Delay(150);
            Require(life.Visiting&&camera.BoundingShape2D.name=="Honeywick bounds"&&farm.Capture().Any(c=>c.cell.x==15),"Save and restore");
            return "Passed both crossings, camera, countdown, five residents, directory, trades, planting, save reload.";
        }
    }
}
