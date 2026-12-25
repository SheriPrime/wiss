using System;
using Briefings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static StormRoofRun.StormCanvas;

namespace StormRoofRun
{
    public sealed partial class RoofRunGameManager
    {
        // Coordinates stay in the same top-left 480 by 270 space as StormCanvas.
        sealed class RoofLesson : Briefing
        {
            readonly RoofRunGameManager game;
            readonly RunRules rules;
            readonly bool help;
            readonly RoofEvent first=new RoofEvent(),second=new RoofEvent();
            readonly RectTransform layer;
            readonly GraphicRaycaster raycaster;
            RoofPicture frame;
            float age,motion,hintUntil;
            bool started,done;
            int stage,active,score;
            string scoreLabel,windowHint;
            string Target=>Step.target;
            static readonly Key[] NailKeys={Key.A,Key.S,Key.D,Key.F};

            public static bool Available(RoofRunGameManager game)
            {
                var content=game.library.briefing;
                var shared=MilkMoon.MilkMoonAssets.Load();
                if(!content || content.steps?.Length!=6 || !shared || !shared.font || !shared.card)return false;
                var steps=content.steps;
                return steps[0].target=="route" && steps[1].target=="lane" && steps[2].target=="gap" &&
                    steps[3].target=="nails" && steps[4].target=="score" && steps[5].target=="ready" &&
                    steps[5].kind==BriefingContent.Kind.Ready;
            }

            static TutorialView Overlay(RoofRunGameManager game)
            {
                var go=new GameObject("Roof lesson",typeof(RectTransform),typeof(Canvas));
                go.transform.SetParent(game.transform,false);
                var canvas=go.GetComponent<Canvas>();
                canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder=250;
                var scaler=go.AddComponent<CanvasScaler>();
                scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution=new Vector2(480,270);
                scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
                go.AddComponent<GraphicRaycaster>();
                if(!EventSystem.current)
                {
                    go.AddComponent<EventSystem>();
                    go.AddComponent<InputSystemUIInputModule>();
                }
                var shared=MilkMoon.MilkMoonAssets.Load();
                return new TutorialView((RectTransform)go.transform,shared.font,shared.card,game.library.briefing.steps.Length);
            }

            public RoofLesson(RoofRunGameManager game,bool help)
                :base(game.library.briefing,Overlay(game),help?"Return to pause":"Start run",
                    help,help?game.CloseLesson:game.StartVisit,game.CloseLesson)
            {
                this.game=game;
                this.help=help;
                rules=game.rules;
                layer=(RectTransform)View.Root.parent;
                raycaster=layer.GetComponent<GraphicRaycaster>();
                raycaster.enabled=!game.waitForRelease;
                frame.events=new[]{first,second};
                frame.circles=new Vector2[4];
                frame.swing=new float[4];
                Begin();
            }

            public void ReleaseSkip()=>raycaster.enabled=true;

            protected override void PrepareStep()
            {
                age=motion=hintUntil=0;
                stage=-1;
                active=0;
                started=done=false;
                score=0;
                scoreLabel="0";
                frame.state=Phase.Running;
                frame.distance=frame.worldTime=frame.elapsed=frame.finish=frame.slow=0;
                frame.laneX=frame.air=frame.dust=0;
                frame.repair=null;
                frame.count=0;
                Array.Clear(frame.swing,0,frame.swing.Length);
                first.Done=false;
                first.length=0;
                first.lane=0;
                View.Say(Step.prompt);
                switch(Target)
                {
                    case "route":
                        first.type=Hazard.Gap;
                        first.start=9;
                        first.length=RoofCourse.FirstGap;
                        frame.count=1;
                        break;
                    case "lane":
                        first.type=Hazard.Chimney;
                        first.start=5;
                        frame.count=1;
                        View.Say(Step.prompt,"A","LEFT");
                        break;
                    case "gap":
                        first.type=Hazard.Gap;
                        first.start=8;
                        first.length=RoofCourse.FirstGap;
                        second.type=Hazard.Plank;
                        second.start=first.End+6;
                        frame.count=2;
                        View.Say("Watch the roof edge...");
                        break;
                    case "nails":
                        first.type=Hazard.Repair;
                        first.start=0;
                        first.count=NailKeys.Length;
                        first.lane=2;
                        for(int i=0;i<first.count;i++)first.hits[i]=first.required[i]=RoofCourse.MinTaps;
                        first.length=RoofCourse.Length(first.Window(true))-8;
                        frame.window=frame.remaining=first.Window(StormOptions.Long);
                        frame.state=Phase.Repair;
                        frame.repair=first;
                        frame.count=1;
                        // Hold this section in view indefinitely once slow motion settles.
                        frame.distance=RoofCourse.RepairTravel(frame.window)-1.25f;
                        windowHint=$"In a run  {frame.window:0.0}s";
                        NailPrompt();
                        break;
                    case "ready":
                        View.Say((help?"ESC pauses the run.":Step.prompt)+
                            $"\nGoal  {rules.target} points\n{rules.limit:0} seconds max.");
                        break;
                }
                Practice(0,null);
            }

            void Success(string text)
            {
                done=true;
                View.Say(text);
                Succeed();
            }

            void Runner()
            {
                Aim(240+112*frame.laneX,192-JumpHeight(frame.air)*38,36,39,side:frame.laneX>0?-1:1);
            }

            protected override void Practice(float dt,Keyboard keyboard)
            {
                age+=dt;
                if(done)
                {
                    if(Target=="nails")
                    {
                        for(int i=0;i<first.count;i++)frame.swing[i]-=dt;
                        FixedRoof();
                    }
                    else Runner();
                    return;
                }
                switch(Target)
                {
                    case "route": Aim(240,177,55,60,side:1); break;
                    case "lane": Lane(dt,keyboard); break;
                    case "gap": Jump(dt,keyboard); break;
                    case "nails": Repair(dt,keyboard); break;
                    case "score": PreviewScore(); break;
                    default: Runner();break;
                }
            }

            void Aim(float x,float y,float w,float h,bool above=false,int side=0,bool compact=false)
            {
                View.Aim(new Vector2(x-240,135-y),new Vector2(w,h),above:above,side:side,compact:compact);
            }

            static bool Pressed(Keyboard keyboard,Key key)=>keyboard?[key].wasPressedThisFrame==true;
            void Lane(float dt,Keyboard keyboard)
            {
                if(!started)
                {
                    Aim(192,184,91,57,above:true);
                    started=Demonstrating?age>.7f:View.PointerPressed||Pressed(keyboard,Key.A)||Pressed(keyboard,Key.LeftArrow);
                    if(!started)
                    {
                        if(keyboard!=null && keyboard.anyKey.wasPressedThisFrame)
                            View.Say("Try the left lane.","A","LEFT");
                        return;
                    }
                    View.Say(Step.prompt,"A","LEFT");
                    View.PressKey(true);
                }
                // Slow the demonstration, using the same lane interpolation and running speed.
                motion+=dt*.65f;
                frame.worldTime=motion;
                frame.distance=motion*RoofCourse.Speed(0);
                frame.laneX=Mathf.SmoothStep(0,-1,motion/LaneSeconds);
                Aim(184,184,99,57,above:true);
                if(frame.distance>first.start+2)Success("Clear! D or RIGHT\nmoves you back.");
            }

            void Jump(float dt,Keyboard keyboard)
            {
                float speed=RoofCourse.Speed(0);
                const float lead=1.25f;
                float edge=first.start-lead;
                if(!started)
                {
                    frame.distance=Mathf.Min(edge,frame.distance+dt*speed*.52f);
                    frame.worldTime=frame.distance/speed;
                    Aim(240,RoofPicture.Y(first.start-frame.distance)-22,62,41,side:1);
                    bool press=View.PointerPressed || Pressed(keyboard,Key.Space) ||
                        Pressed(keyboard,Key.UpArrow) || Pressed(keyboard,Key.W);
                    if(frame.distance<edge)
                    {
                        if(press)View.Say("Almost! Wait for the edge.");
                        return;
                    }
                    if(stage<0)
                    {
                        stage=0;
                        View.Say(Step.prompt,"W","UP");
                    }
                    if(Demonstrating?age<edge/(speed*.52f)+.6f:!press)
                    {
                        if(keyboard!=null && keyboard.anyKey.wasPressedThisFrame)
                            View.Say("Try SPACE to jump!","W","UP");
                        return;
                    }
                    started=true;
                    View.PressKey(true);
                }
                motion+=dt*.62f;
                frame.worldTime=edge/speed+motion;
                frame.distance=edge+motion*speed;
                float next=(second.start-edge)/speed-.21f;
                float jump=motion<next?motion:motion-next;
                frame.air=Mathf.Max(0,JumpSeconds-jump);
                frame.dust=Mathf.Clamp(.2f+JumpSeconds-jump,0,.2f);
                if(motion>=JumpSeconds && stage==0)
                {
                    stage=1;
                    View.Say("You can jump low\nplanks too. Watch!");
                }
                Runner();
                if(motion>=next+JumpSeconds)Success("Safe landing!");
            }

            void FixedRoof()=>Aim(240,155,177,59,above:true,compact:true);

            void NailPrompt()
            {
                View.Say(Step.prompt+"\nTap or press "+NailKeys[active]+".");
            }

            void Hammer(int i)
            {
                if(first.hits[i]==0)return;
                first.hits[i]--;
                frame.swing[i]=.24f;
                if(first.Left==0)
                {
                    first.Done=true;
                    Success("Roof secured!");
                    return;
                }
                while(first.hits[active]==0)active++;
                hintUntil=0;
                NailPrompt();
            }

            void Tap(Vector2 screen)
            {
                Vector2 point=game.view.Pointer(screen);
                for(int i=0;i<first.count;i++)
                    if(Vector2.Distance(point,frame.Circle(i))<=CircleRadius+8){Hammer(i);return;}
            }

            void Repair(float dt,Keyboard keyboard)
            {
                frame.slow=Mathf.Min(1,age/.25f);
                frame.elapsed=age;
                frame.worldTime+=dt*Pace(frame.slow);
                for(int i=0;i<first.count;i++)frame.swing[i]-=dt;
                if(hintUntil>0 && age>=hintUntil){hintUntil=0;NailPrompt();}
                if(Demonstrating)
                {
                    if(age>=motion+.53f){motion=age;Hammer(active);}
                }
                else if(dt>0)
                {
                    bool pressed=false;
                    for(int i=0;i<first.count && !done;i++)
                        if(Pressed(keyboard,NailKeys[i])){pressed=true;Hammer(i);}
                    if(!pressed && keyboard!=null && keyboard.anyKey.wasPressedThisFrame)
                    {
                        hintUntil=age+1;
                        View.Say("Try the gold circle.\nTap or press "+NailKeys[active]+".");
                    }
                    if(!done && Mouse.current?.leftButton.wasPressedThisFrame==true)
                        Tap(Mouse.current.position.ReadValue());
                    if(Touchscreen.current!=null)
                        foreach(var touch in Touchscreen.current.touches)
                            if(!done && touch.press.wasPressedThisFrame)Tap(touch.position.ReadValue());
                }
                if(done){FixedRoof();return;}
                Vector2 center=frame.Circle(active);
                // Raise the lower row’s bubble clear of the neighbouring key badges.
                float height=active%2==0 ? 53 : CircleRadius+19;
                Aim(center.x,center.y,CircleRadius+12,height,above:true,compact:true);
            }

            void PreviewScore()
            {
                int next=Mathf.Min(4,(int)(age/1.65f));
                if(stage!=next)
                {
                    stage=next;
                    int subtotal=NailKeys.Length*rules.nail;
                    if(stage==0){score=rules.nail;View.Say($"One circle\n+{rules.nail} points");}
                    else if(stage==1){score=subtotal+rules.roof;View.Say($"All circles fixed!\n+{rules.roof} roof bonus");}
                    else if(stage==2){score=rules.target;View.Say(Step.prompt);}
                    else if(stage==3)View.Say($"{rules.target} points can\nend the run early!");
                    else View.Say($"Reach the goal and fix\n{StormSave.BonusPercent}% of roofs for\n{StormSave.BonusSeeds} seeds instead of {StormSave.GoalSeeds}.");
                    scoreLabel=score.ToString();
                }
                frame.finish=Mathf.Clamp(age-3.3f,0,1.5f);
                Aim(53,stage<2?24:61,51,22,side:1);
            }

            public void Draw(StormCanvas c)
            {
                frame.Paint(c);
                if(Target=="nails")
                {
                    frame.Nails(c);
                    c.Panel(8,29,98,26,Night);
                    c.Text("No time limit",57,33,Color.white);
                    c.Text(windowHint,57,44,Gold);
                }
                if(Target=="lane"&&!started)
                {
                    // A bright floor chevron marks the open lane beside the chimney.
                    for(int i=0;i<9;i++)
                    {
                        c.Box(130+i,191-i,4,4,Gold);
                        c.Box(130+i,191+i,4,4,Gold);
                    }
                    c.Box(131,191,27,4,Gold);
                }
                if(Target=="score")
                {
                    c.Panel(8,8,90,31,Night);
                    c.Text("Practice score",53,12,Gold);
                    c.Text(scoreLabel,53,23,Color.white,2);
                    c.Panel(8,45,90,31,Night);
                    c.Text("Storm relief",53,50,Color.white);
                    c.Box(16,63,73,6,Sky);
                    c.Box(16,63,73*Mathf.Clamp01(score/(float)rules.target),6,Mint);
                }
                else if(Target!="ready")
                {
                    c.Panel(8,10,80,17,Night);
                    c.Text("PRACTICE",48,15,Gold);
                }
            }

            protected override void CleanUp()
            {
                if(!layer)return;
                layer.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(layer.gameObject);
            }
        }
    }
}
