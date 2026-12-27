using UnityEngine;
using MilkMoon;

namespace SunriseNest
{
    public sealed class SunriseNestGameManager : MonoBehaviour
    {
        public SunriseLibrary library;
        public ModalPanel panel;
        public LevelLoader loader;
        public CatMovement cat;
        public enum Phase { Intro, Playing, RoundClear, Result, Tutorial }
        public Phase State {get;private set;}
        public Board Board {get;private set;}
        public int Index {get;private set;}
        public int Hatched {get;private set;}
        public float Elapsed {get;private set;}
        public int Earned {get;private set;}
        public bool Paused {get;private set;}
        public RoundDefinition Round=>library.rounds[Index];
        PlayerInteraction player;
        public SunriseView view;
        public SunriseAudio sound;
        public SunriseHud hud;
        Vector2 spawn;
        PuzzleSupply[] supplies;
        public PuzzleSupply Supply=>supplies[Index];
        public Vector2 FirstShelf(int index)=>supplies[0].Shelf(index);
        public float Exposure {get;private set;}
        public int Lit {get;private set;}
        float phaseTime,length,repeat;
        int count,total,held;
        bool slow,split;
        string caption;
        Trace trace,previous;
        Mirror heldMirror;
        int resumed;
        static readonly string[] Notes={"harp_c4","harp_d4","harp_e4","harp_g4","harp_a4"};

        NestInvitation entry;
        NestBriefing lesson;
        public bool Teaching => lesson!=null;
        bool suspended;
        float priorScale;

        void Start()
        {
            // A pause during the opening wipe must not leave the coop covered.
            foreach(var fade in loader.GetComponentsInChildren<Animator>())
                fade.updateMode=AnimatorUpdateMode.UnscaledTime;
            entry=SunriseSession.invitation;
            SunriseSession.invitation=null;
            if(entry!=null && !NestBriefing.Ready(this))
            {
                State=Phase.Tutorial;
                Notice("The lesson isn't ready. Let's go back.");
                return;
            }
            player=cat.GetComponent<PlayerInteraction>();
            spawn=cat.transform.position;
            supplies=System.Array.ConvertAll(view.rounds,r=>new PuzzleSupply(r,Camera.main,cat.transform));
            if(entry==null) BeginGame(); // Direct Editor preview stays unrewarded.
            else
            {
                State=Phase.Tutorial;
                if(!entry.help && library.briefing && library.briefing.Seen) StartVisit();
                else OpenLesson();
            }
        }
        void BeginGame()
        {
            sound.Begin(library);
            foreach(var button in panel.buttons)
                button.onClick.AddListener(()=>sound.Play("ui_click",.32f));
            BeginRound(0);
        }
        void StartVisit()
        {
            lesson=null;
            if(entry==null || entry.help)return;
            if(!entry.Valid || !NestBriefing.Ready(this))
            {
                Notice("The morning has changed. Let's check with the hen.");
                return;
            }
            SunriseSession.Begin();
            GameSession.Data.sunrise.introduced=true;
            GameSession.Save();
            entry=null;
            BeginGame();
            if(!library.briefing.Seen)library.briefing.MarkStarted();
        }
        void Notice(string message)
        {
            panel.Show("A LITTLE REST",message,1,CloseLesson);
            panel.Row(0,"Back",CloseLesson);
        }
        void OpenLesson()
        {
            if(Teaching)return;
            bool help=Paused || entry.help;
            if(Paused && !NestBriefing.Ready(this))
            {
                Notice("The lesson isn't ready. Let's go back.");
                return;
            }
            if(Paused)
            {
                panel.Close();
                sound.Freeze(true);
            }
            lesson=new NestBriefing(this,help,Paused?SunriseSession.practice:entry.practice,
                help?CloseLesson:StartVisit,CloseLesson);
        }
        void CloseLesson()
        {
            lesson=null;
            if(panel.IsOpen)panel.Close();
            if(Paused)
            {
                sound.Freeze(false);
                Pause();
                panel.Select(2);
                return;
            }
            if(entry==null || GameplayState.Transitioning)return;
            SunriseSession.returning=entry;
            loader.LoadScene("EnterLobby");
            if(!GameplayState.Transitioning)
            {
                SunriseSession.returning=null;
                Notice("The path back isn't ready. Please try again.");
            }
        }
        void BeginRound(int index)
        {
            Index=index;
            State=Phase.Intro;
            count=held=0;
            heldMirror=null;
            split=false;
            Elapsed=phaseTime=0;
            Supply.Reset();
            Board=view.Load(index,Round);
            Supply.Bind(Board);
            length=Round.seconds*(SunriseSettings.Longer?1.5f:1);
            slow=SunriseSettings.Slower;
            Exposure=0;
            total+=Board.eggs.Length;
            trace=new Trace(Board.eggs.Length);
            previous=new Trace(Board.eggs.Length);
            BeamMath.Cast(Board,trace,Round.baseAngle);
            BeamMath.Cast(Board,previous,Round.baseAngle);
            Lit=BeamMath.LitCount(trace.light,Round.minLight);
            caption=Round.title;
            hud.Round(index);
            cat.GetComponent<Rigidbody2D>().position=spawn;
            cat.StopMovement();
        }
        public void Turn(Mirror mirror,int direction)
        {
            if(State!=Phase.Playing||Supply.Holding||GameplayState.WorldInputBlocked||!ReferenceEquals(player.Selected,mirror)||Time.frameCount==resumed)return;
            int i=mirror.index;
            Supply.Turn(i,direction);
            sound.Play("mirror_turn",.36f);
        }
        void Update()
        {
            if(Teaching){if(!suspended)lesson.Tick();return;}
            if(State==Phase.Tutorial)return;
            sound.Mix(Hatched,Paused);
            if(GameplayState.WorldInputBlocked||Time.frameCount==resumed)return;
            if(State==Phase.Playing&&Supply.Handle()){held=0;cat.StopMovement();return;}
            if(Input.GetKeyDown(KeyCode.Escape)&&State!=Phase.Result){Pause();return;}
            if(State!=Phase.Playing)return;
            cat.HandleMovement();
            var mirror=player.Selected as Mirror;
            if(Input.GetKeyDown(KeyCode.Q)||Input.GetKeyDown(KeyCode.E))
            {
                held=Input.GetKeyDown(KeyCode.Q)?1:-1;
                heldMirror=mirror;
                repeat=library.repeatDelay;
                if(held==1&&mirror)Turn(mirror,held);
            }
            else if(held!=0&&mirror&&mirror==heldMirror&&Input.GetKey(held==1?KeyCode.Q:KeyCode.E))
            {
                repeat-=Time.deltaTime;
                if(repeat<=0){Turn(mirror,held);repeat=1/library.repeatRate;}
            }
            else held=0;
        }
        void FixedUpdate()
        {
            if(Paused||GameplayState.Transitioning||State==Phase.Result||State==Phase.Tutorial)return;
            float dt=Time.fixedDeltaTime;
            if(State!=Phase.Playing)
            {
                phaseTime+=dt;
                if(phaseTime<2)return;
                if(State==Phase.Intro){State=Phase.Playing;caption=null;}
                else if(Index+1<library.rounds.Length)BeginRound(Index+1);
                else Result();
                return;
            }
            Elapsed+=dt;
            (previous,trace)=(trace,previous);
            float sunlight=Round.Sun(Elapsed);
            BeamMath.Cast(Board,trace,Round.Angle(Elapsed/length,slow),sunlight);
            if(trace.split&&!split)sound.Play("prism_split",.36f);
            split=trace.split;
            foreach(var c in Round.cloudEvents)
                if(Elapsed>=c.start-c.warnSeconds&&Elapsed-dt<c.start-c.warnSeconds)sound.Play("cloud_whoosh",.3f);
            Lit=BeamMath.LitCount(trace.light,Round.minLight);
            for(int i=0;i<trace.light.Length;i++)
            {
                if(trace.light[i]<Round.minLight||previous.light[i]>=Round.minLight)continue;
                sound.Play(Notes[i]);
                view.Touch(i);
            }
            float old=Exposure;
            Exposure=BeamMath.Hold(old,Supply.Holding?0:Lit,trace.light.Length,dt,sunlight,Round.warmSeconds);
            if(old<.92f&&Exposure>=.92f)sound.Play("egg_crack",.28f);
            if(Exposure>=1)
            {
                count=trace.light.Length;
                Hatched+=count;
                for(int i=0;i<count;i++)view.Hatch(i);
                sound.Play("hatch_chime");
                sound.Play(Index%2==0?"chick_peep_a":"chick_peep_b",.4f);
            }
            else if(Elapsed<length)return;
            State=Phase.RoundClear;
            cat.StopMovement();
            sound.Play("round_clear",.44f);
            caption=count==0?"A quiet morning.":"All snug together!";
            phaseTime=0;
        }
        void LateUpdate()
        {
            if(Teaching||State==Phase.Tutorial)return;
            bool active=State==Phase.Playing&&!GameplayState.WorldInputBlocked;
            var selected=active&&!Supply.Holding?player.Selected as Mirror:null;
            float fade=State==Phase.Intro?Mathf.Clamp01(1-phaseTime*2):State==Phase.RoundClear?Mathf.Clamp01((phaseTime-1.65f)*3):0;
            hud.Draw(Elapsed,length,Lit,Board.eggs.Length,selected,caption,fade,active,Exposure,Supply);
            view.Draw(this,selected,previous,trace,Exposure,Elapsed/length,count);
            Supply.Highlight();
        }
        void Result()
        {
            State=Phase.Result;
            sound.Play("ui_confirm",.45f);
            caption=null;
            Earned=GameSession.Data.sunrise.Complete(SunriseSession.id,Hatched,total,SunriseSession.Morning,SunriseSession.practice,library.rewards);
            if(Earned>0)GameSession.Save();
            string thanks=Hatched==total?"Cosy! Every nest is warm.":Hatched<3?"She is grateful for the company.":"Lovely, thank you!";
            string reward=Earned==0?"Practice visit":$"Eggs earned  {Earned}";
            panel.Show("SUNRISE NEST",$"{thanks}\nChicks  {Hatched} / {total}     {reward}",2,Leave,true);
            panel.Row(0,"Back to village",Leave);
            panel.Row(1,"Warm them again",Replay);
        }
        public void Replay()
        {
            if(Teaching||State!=Phase.Result)return;
            panel.Close();
            if(SunriseSession.id!=null)SunriseSession.Begin();
            Hatched=total=Earned=0;
            BeginRound(0);
        }
        void OnApplicationPause(bool paused)=>OnApplicationFocus(!paused);
        void OnApplicationFocus(bool focus)
        {
            suspended=!focus;
            if(Teaching){if(!focus)lesson.Suspend();return;}
            if(State==Phase.Tutorial)return;
            if(!focus&&supplies!=null&&!Paused&&State!=Phase.Result&&!GameplayState.Transitioning)Pause();
        }
        public void Pause()
        {
            if(Teaching || State==Phase.Tutorial)return;
            if(!Paused)priorScale=Time.timeScale;
            cat.StopMovement();
            Supply.Drop(true);
            Paused=true;
            Time.timeScale=0;
            held=0;
            panel.Show("A LITTLE REST","The sunlight will wait for you.",4,Resume);
            panel.Row(0,"Resume",Resume);
            panel.Row(1,"Settings",()=>SunriseSettings.Show(panel,Pause));
            panel.Row(2,"How to play",OpenLesson);
            panel.Row(3,"Back to village",Leave);
        }
        public void Resume()
        {
            if(Teaching||!Paused)return;
            resumed=Time.frameCount;
            panel.Close();
            Paused=false;
            Time.timeScale=priorScale;
        }
        public void Leave()
        {
            if(Teaching||State==Phase.Tutorial||GameplayState.Transitioning)return;
            loader.LoadScene("EnterLobby");
            if(!GameplayState.Transitioning)return;
            if(Paused)Resume();else panel.Close();
            SunriseSession.Reset();
        }
        void OnDestroy()
        {
            lesson?.Dispose();
            if(Paused)Time.timeScale=priorScale;
        }
    }
}
