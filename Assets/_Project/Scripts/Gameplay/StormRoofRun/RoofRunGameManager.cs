using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace StormRoofRun
{
    public sealed partial class RoofRunGameManager : MonoBehaviour
    {
        public StormLibrary library;
        public LevelLoader loader;
        public RunRules rules=new RunRules();
        public enum Phase { Running, Repair, Finishing, Result, Leaving, Tutorial }
        public Phase State { get; private set; }
        public bool Paused { get; private set; }
        public float Elapsed { get; private set; }
        public int Score => Mathf.FloorToInt(points);
        public int Seed { get; private set; }
        public int Repairs { get; private set; }
        public int Attempted { get; private set; }
        readonly RoofCourse course=new RoofCourse();
        readonly Vector2[] circles=new Vector2[4];
        readonly float[] swing=new float[4];
        static readonly KeyCode[] keys={KeyCode.A,KeyCode.S,KeyCode.D,KeyCode.F};
        static readonly string[] hammers={"hammer_hit_a","hammer_hit_b","hammer_hit_c"};
        StormSound sound;
        StormCanvas view;
        RoofEvent repair;
        string runId,caption,scoreLabel,resultLine,summary;
        int cursor,lane,queuedLane,streak,best,reward,menuRow;
        float lastThunder,points,worldTime,distance,finish,window,remaining,slow,baseStep,baseScale;
        float laneFrom,laneX,laneTime,laneBuffer,jumpBuffer,air,stumble,scramble,immune,dust,notice;
        bool won,saved,focused=true;
        const float LaneSeconds=.12f, JumpSeconds=.55f;
        static float CircleRadius=>StormOptions.Large?20.8f:16;
        float Radius=>CircleRadius;
        static float JumpHeight(float timeLeft)=>timeLeft<=0?0:6.4f*(timeLeft/JumpSeconds)*(1-timeLeft/JumpSeconds);
        static float Pace(float amount)=>Mathf.Lerp(1,RoofCourse.RepairSpeed,amount);
        internal static bool FromVillage;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetTravel()=>FromVillage=StormVillageDirector.StartRejected=false;
        RoofLesson lesson;
        public bool Teaching=>lesson!=null;
        bool waitForRelease,helpUnavailable;
        int ignoreFrame=-1;

        void ApplyWindowOption()
        {
            if(State!=Phase.Repair)return;
            float fraction=remaining/window;
            window=repair.Window(StormOptions.Long);
            remaining=fraction*window;
        }
        void Awake()
        {
            baseStep=Time.fixedDeltaTime; baseScale=Time.timeScale;
            StormOptions.Load();
            view=StormCanvas.Create(transform,library.atlas,library.map,Draw);
            foreach(var layer in loader.GetComponentsInChildren<Canvas>(true))layer.sortingOrder=300;
            foreach(var fade in loader.GetComponentsInChildren<Animator>(true))fade.updateMode=AnimatorUpdateMode.UnscaledTime;
            // The wipes are visual. Their transparent images must not intercept the lesson.
            foreach(var graphic in loader.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))graphic.raycastTarget=false;
            bool invited=FromVillage;
            FromVillage=false;
            if(!invited){Restart();return;} // Direct Editor preview never records a first visit.
            State=Phase.Tutorial;
            if(library.briefing && library.briefing.Seen)StartVisit();
            else OpenLesson();
        }
        void OpenLesson()
        {
            if(Teaching)return;
            if(!RoofLesson.Available(this))
            {
                if(Paused)helpUnavailable=true;
                else RejectVisit();
                return;
            }
            waitForRelease=SpaceHeld;
            lesson=new RoofLesson(this,Paused);
            view.SetVerticesDirty();
        }
        static bool SpaceHeld=>Input.GetKey(KeyCode.Space) || Keyboard.current?.spaceKey.isPressed==true;
        void CloseLesson()
        {
            lesson=null;
            ignoreFrame=Time.frameCount;
            if(Paused)
            {
                menuRow=HelpRow;
                view.SetVerticesDirty();
            }
            else Back();
        }
        void RejectVisit()
        {
            StormVillageDirector.StartRejected=true;
            Back();
        }
        void StartVisit()
        {
            lesson=null;
            if(!GameSession.Data.storm.introduced || !library.briefing || rules.target<=0 || rules.limit<=0)
            {
                RejectVisit();
                return;
            }
            Restart();
            if(!library.briefing.Seen)library.briefing.MarkStarted();
        }
        public void Restart()
        {
            if(Teaching||State==Phase.Leaving)return;
            ignoreFrame=Time.frameCount;
            sound??=new StormSound(gameObject,library,false);
            runId=Guid.NewGuid().ToString("N");
            Seed=runId.GetHashCode();
            course.Generate(Seed);
#if UNITY_EDITOR
            Debug.Log("RoofRun seed "+Seed);
#endif
            State=Phase.Running; Paused=false; won=false;
            cursor=lane=queuedLane=streak=best=Repairs=Attempted=reward=menuRow=0;
            lastThunder=0;
            points=Elapsed=worldTime=distance=finish=remaining=slow=laneFrom=laneX=laneBuffer=jumpBuffer=air=0;
            stumble=scramble=immune=dust=notice=0; laneTime=LaneSeconds;
            repair=null; scoreLabel="0";
            Array.Clear(floats,0,floats.Length);
            sound.Reset();sound.Mix(0);Clock();
            view.SetVerticesDirty();
        }
        void Clock()
        {
            float scale=Pace(slow);
            Time.timeScale=Paused?0:scale;
            Time.fixedDeltaTime=baseStep*scale;
        }
        void RestoreClock() { Time.timeScale=baseScale;Time.fixedDeltaTime=baseStep; }
        void OnDisable()=>RestoreClock();
        void OnDestroy()=>lesson?.Dispose();
        void OnApplicationFocus(bool active)
        {
            focused=active;
            if(!active)
            {
                if(Teaching)lesson.Suspend();
                else Pause(true);
            }
        }
        void OnApplicationPause(bool suspended)=>OnApplicationFocus(!suspended);
        public void Pause(bool pause)
        {
            if(Teaching||State>=Phase.Finishing||Paused==pause)return;
            Paused=pause;menuRow=0;
            sound.Pause(pause);Clock();view.SetVerticesDirty();
        }
        public void Back()
        {
            if(Teaching||State==Phase.Leaving)return;
            State=Phase.Leaving;RestoreClock();
            sound?.Mix(0,0,0); loader.LoadSceneWithRetry("EnterLobby");
        }
        void Update()
        {
            if(State==Phase.Leaving||!focused||Time.frameCount==ignoreFrame)return;
            if(Teaching)
            {
                if(waitForRelease)
                {
                    if(!SpaceHeld){waitForRelease=false;lesson.ReleaseSkip();}
                    return;
                }
                lesson.Tick();
                view.SetVerticesDirty();
                return;
            }
            if(State==Phase.Tutorial)return;
            if(Input.GetKeyDown(KeyCode.Escape)&&State<Phase.Finishing){Pause(!Paused);return;}
            if(Paused||State==Phase.Result){MenuInput();return;}
            float dt=Time.unscaledDeltaTime;
            if(State==Phase.Running) ReadMovement();
            else if(State==Phase.Repair) ReadNails();
            // Bound integration steps so a dropped frame cannot skip a ledge or obstacle.
            while(dt>0 && State<Phase.Result)
            {
                float step=Mathf.Min(dt,1f/60);
                Tick(step);dt-=step;
            }
            Clock();
            view.SetVerticesDirty();
        }
        void Tick(float dt)
        {
            bool fixing=State==Phase.Repair;
            slow=Mathf.MoveTowards(slow,fixing?1:0,dt/(fixing?.25f:.3f));
            float scaled=dt*(Pace(slow));
            worldTime+=scaled; notice-=dt;dust-=scaled;
            for(int i=0;i<swing.Length;i++)swing[i]-=dt;
            for(int i=0;i<floats.Length;i++)floats[i].life-=dt;
            if(State==Phase.Finishing)
            {
                finish+=dt;
                distance+=scaled*10*Mathf.Clamp01(1-finish/1.4f);
                sound.Mix(slow,Mathf.Max(0,1-finish),.36f);
                if(finish>=2)Result();
                return;
            }
            if(worldTime-lastThunder>=8)
            {
                sound.Play((int)(worldTime/8)%2==0?"distant_thunder_a":"distant_thunder_b");
                lastThunder=worldTime;
            }
            sound.Mix(slow);
            Elapsed+=dt;
            float speed=RoofCourse.Speed(Elapsed);
            if(!fixing)MoveCat(scaled);
            float before=distance;
            float pace=stumble>0?Mathf.Lerp(1,.5f,stumble/.6f):1;
            if(scramble>0)pace=Mathf.Clamp01(1-scramble/.3f);
            distance+=scaled*speed*pace;
            Add((distance-before)*rules.distanceRate/9);
            if(fixing)
            {
                remaining-=dt;
                if(remaining<=0||distance>=repair.End)EndRepair();
            }
            else Resolve(before);
            if(Elapsed>=rules.limit)
            {
                if(State==Phase.Repair)EndRepair();
                Finish();
            }
            else if(won&&State==Phase.Running&&air<=0&&scramble<=0&&stumble<=0)Finish();
        }
        void ReadMovement()
        {
            bool left=Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.LeftArrow);
            bool right=Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.RightArrow);
            if(left||right){queuedLane=left?-1:1;laneBuffer=.1f;}
            if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.UpArrow))jumpBuffer=.1f;
        }
        void MoveCat(float dt)
        {
            immune-=dt;stumble-=dt;scramble-=dt;
            if(air>0)
            {
                air-=dt;
                if(air<=0){dust=.2f;sound.Play("land_soft");}
            }
            if(scramble<=0&&laneBuffer>0&&laneTime>=LaneSeconds)
            {
                laneFrom=lane;lane=Mathf.Clamp(lane+queuedLane,-1,1);
                laneBuffer=0;laneTime=0;
                if(lane!=laneFrom)sound.Play("lane_swish");
            }
            laneTime+=dt;laneBuffer-=dt;
            laneX=Mathf.SmoothStep(laneFrom,lane,laneTime/LaneSeconds);
            if(scramble<=0&&jumpBuffer>0&&air<=0)
            {
                air=JumpSeconds;jumpBuffer=0;sound.Play("jump");
            }
            jumpBuffer-=dt;
        }
        void Resolve(float before)
        {
            if(cursor>=course.count)return;
            var e=course.events[cursor];
            if(distance<e.Position(distance))return;
            if(e.type==Hazard.Gap)
            {
                if(before<e.start)sound.Play("gap_whoosh");
                if(air<=0)
                {
                    scramble=.8f;distance=e.End;streak=0;sound.Play("scramble");
                    Award(-rules.fall);Hint("Up you go!");
                }
                else if(distance<e.End)return;
                else {Award(rules.hop);Clean();}
            }
            else if(e.type==Hazard.Repair)
            {
                State=Phase.Repair;repair=e;Attempted++;
                remaining=window=e.Window(StormOptions.Long);
                laneX=laneFrom=lane;laneTime=LaneSeconds;
                air=jumpBuffer=laneBuffer=0;
                Array.Clear(swing,0,swing.Length);
                sound.Play("wood_creak");
            }
            else if(immune<=0&&Mathf.Abs(laneX-e.lane)<.5f&&(e.type==Hazard.Chimney||Height<.48f))
            {
                stumble=.6f;immune=1;streak=0;Award(-rules.bump);sound.Play("stumble_thud");
            }
            else Clean();
            cursor++;
        }
        float Height=>JumpHeight(air);
        void Clean(){best=Mathf.Max(best,++streak);}
        void Add(float delta)
        {
            int old=Score;points=Mathf.Max(0,points+delta);
            if(Score!=old)scoreLabel=Score.ToString();
            if(Score>=rules.target)won=true;
        }
        void Hint(string text){caption=text;notice=1.3f;}
        void ReadNails()
        {
            for(int i=0;i<repair.count&&State==Phase.Repair;i++)if(Input.GetKeyDown(keys[i]))Hit(i);
            if(Input.touchCount==0&&Input.GetMouseButtonDown(0))Tap(view.Pointer(Input.mousePosition));
            for(int i=0;i<Input.touchCount;i++)
            {
                var touch=Input.GetTouch(i);
                if(touch.phase==UnityEngine.TouchPhase.Began)Tap(view.Pointer(touch.position));
            }
        }
        void Tap(Vector2 p)
        {
            if(State!=Phase.Repair)return;
            for(int i=0;i<repair.count;i++)
                if(repair.hits[i]>0&&Vector2.Distance(p,circles[i])<=Radius+8){Hit(i);return;}
        }
        void Hit(int i)
        {
            if(State!=Phase.Repair||repair.hits[i]==0)return;
            int left=--repair.hits[i];
            swing[i]=.24f;
            sound.Play(hammers[UnityEngine.Random.Range(0,3)],1+.04f*(repair.required[i]-left-1)+UnityEngine.Random.Range(-.02f,.02f));
            sound.Play("nail_sink");
            if(left>0)return;
            Award(rules.nail,circles[i]);sound.Play("ding_done");
            if(repair.Left==0)EndRepair();
        }
        void EndRepair()
        {
            repair.Done=true;
            if(repair.Left==0)
            {
                Repairs++;Clean();Award(rules.roof);Hint("Roof secured!");sound.Play("roof_secured_chime");
            }
            else
            {
                for(int i=0;i<repair.count;i++)if(repair.hits[i]>0)Award(-rules.miss,circles[i]);
                streak=0;Hint("Almost! Next roof!");
            }
            State=Phase.Running;
        }
        void Finish()
        {
            State=Phase.Finishing;finish=0;air=scramble=stumble=0;
            sound.Play("success_sting");Hint(won?"Roofs secured!":"The sky is clearing!");
        }
        void Result()
        {
            if(State!=Phase.Finishing)return;
            State=Phase.Result;menuRow=0;
            reward=GameSession.Data.storm.Complete(runId,won,Repairs,Attempted);
            saved=GameSession.Save();
            resultLine="+"+reward+" Wheat Seeds";
            summary=Repairs+" / "+Attempted+" roofs fixed    Best streak "+best;
            sound.Play("seeds_gain");
        }
    }
}
