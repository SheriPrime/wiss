using Briefings;
using UnityEngine;
namespace MilkMoon
{
    public enum MoonState { Intro,Playing,Resolving,Finale,Result,Paused,Tutorial }
    public class MilkMoonGameManager:MonoBehaviour
    {
        public MilkMoonAssets assets;
        public RhythmConductor conductor;
        public AudioFeedback feedback;
        public NoteSpawner spawner;
        public SceneAtmosphere atmosphere;
        public HudController hud;
        public ModalPanel panel;
        public SparklePool sparkles;
        public LevelLoader loader;
        public HitJudge Judge {get;private set;}
        public MoonState State {get;private set;}
        public RunRecord Run {get;private set;}
        MoonState previous;
        float finaleTime,visualTime;
        int tierSeen,skipInputFrame;
        bool scheduled, suspended;
        MoonInvitation invitation;
        Briefing tutorial;
        public bool Teaching => tutorial != null;
#if UNITY_EDITOR || DEBUG
        // Optional deterministic trace for standalone acceptance runs; ordinary play always reads the keyboard.
        public System.Func<double,int> InputTrace;
        public long LastTickAllocatedBytes {get;private set;}
#endif
        void Start()
        {
            Application.runInBackground=true;
            invitation = MilkMoonSession.Invitation;
            MilkMoonSession.Invitation = null;
            if (invitation != null)
            {
                State = MoonState.Tutorial;
                if (!invitation.help && assets.briefing && assets.briefing.Seen) StartVisit();
                else OpenTutorial();
                return;
            }
            MilkMoonRewards.Recover(assets);
            Run=MilkMoonSession.Preview?null:MilkMoonRewards.Unacknowledged();
            if(Run!=null){MilkMoonSession.Preview=false;Initialize(Run.wheatFed);Judge.Calm.Add(Run.finalCalm-Judge.Calm.Value);atmosphere.ResetCalm(Run.finalCalm);atmosphere.Tick(Run.finalCalm,0,4);hud.ResetCalm(Run.finalCalm);hud.Tick(Judge,assets.song.durationSeconds,0,false,4);ShowResult();return;}
            Run=MilkMoonSession.Preview?null:MilkMoonRewards.Data.active;
            if(Run==null||Run.runId!=MilkMoonSession.runId){MilkMoonSession.Preview=true;Run=new RunRecord{runId="preview",wheatFed=1};}
            BeginSong();
        }

        void BeginSong()
        {
            Initialize(Run.wheatFed);
            conductor.Begin(assets.song,3);
            scheduled=true;
        }

        void StartVisit()
        {
            tutorial=null;
            var request=invitation;
            if (request==null || request.help) return;
            if (DayNight.WorldClock.IsNight && !DayNight.WorldClock.Used &&
                request.night==DayNight.WorldClock.Data.day && assets.song && assets.song.Validate()==null)
                Run=MilkMoonRewards.Begin(request.wheat,request.village,request.anchor,assets,villageEntry:true);
            if (Run==null)
            {
                Notice("The night or your wheat has changed. Let's head back.");
                return;
            }
            invitation=null;
            atmosphere.cow.Pause(false);
            BeginSong();
            if (!assets.briefing.Seen) assets.briefing.MarkStarted();
        }

        void Notice(string text)
        {
            panel.Show("A LITTLE REST",text,1,LeaveTutorial);
            panel.Row(0,"Back",LeaveTutorial);
        }

        void OpenTutorial()
        {
            bool paused=State==MoonState.Paused;
            bool help=paused || invitation.help;
            var content=assets.briefing;
            if (!content || content.steps==null || content.steps.Length==0 ||
                content.steps[content.steps.Length-1].kind!=BriefingContent.Kind.Ready ||
                !assets.song || assets.song.Validate()!=null || !assets.song.notes.Exists(n=>n.holdSeconds>0) ||
                !Camera.main || !hud || !atmosphere || !atmosphere.cow || !sparkles || !spawner ||
                hud.keys==null || hud.keys.Length!=4 || System.Array.Exists(hud.keys,k=>!k) ||
                !hud.calmFill || !hud.percent || spawner.spots==null || spawner.spots.Length!=4 ||
                System.Array.Exists(spawner.spots, s=>!s) || spawner.pool==null || spawner.pool.Length==0 || !spawner.pool[0])
            {
                Notice("The lesson isn't ready just yet.");
                return;
            }
            if (paused) panel.Close();
            else
            {
                float calm=HitJudge.StartingCalm(invitation.wheat);
                atmosphere.ResetCalm(calm);
                atmosphere.Tick(calm,0);
                atmosphere.cow.Pause(true);
                spawner.ResetPool();
                hud.ResetCalm(calm);
                hud.calmFill.fillAmount=calm/100;
                hud.percent.text=$"{calm}%";
            }
            string label=paused?"Return to pause":help?"Done":$"Start lullaby / {invitation.wheat} wheat";
            tutorial=new MilkMoonBriefing(this,paused?Judge.TapOnly:MilkMoonSettings.TapOnly,
                help,label,help?LeaveTutorial:StartVisit,LeaveTutorial);
        }

        void LeaveTutorial()
        {
            tutorial=null;
            if (State==MoonState.Paused)
            {
                ShowPause();
                panel.Select(3);
                return;
            }
            if (invitation==null || GameplayState.Transitioning) return;
            if (panel.IsOpen) panel.Close();
            MilkMoonSession.ReturnToFeed=invitation;
            loader.LoadScene(invitation.village);
            if (!GameplayState.Transitioning)
            {
                MilkMoonSession.ReturnToFeed=null;
                Notice("The way back isn't ready. Please try again.");
            }
        }
        void Initialize(int wheat)
        {
            Judge=new HitJudge(assets.song,wheat,MilkMoonSettings.Relaxed,MilkMoonSettings.TapOnly);Judge.Judged+=OnJudged;
            State=MoonState.Intro;finaleTime=visualTime=0;tierSeen=0;spawner.ResetPool();foreach(var spot in spawner.spots)spot.ResetPulse();sparkles.Clear();atmosphere.ResetCalm(Judge.Calm.Value);hud.ResetCalm(Judge.Calm.Value);panel.Close();
            hud.status.text=MilkMoonSession.Preview?"PREVIEW  /  No inventory changes":"ESC  A moment to rest";
        }
        void OnJudged(Judgement j)
        {
            var spot=spawner.spots[(int)j.direction];spot.Hit(j.grade,visualTime);feedback.Judge(j);hud.Hit(j,spot.transform.position);
            if(j.grade!=Grade.Miss)sparkles.Burst(spot.transform.position,j.tail?4:j.grade==Grade.Perfect?8:4);
            int tier=Judge.Calm.Tier;if(tier>tierSeen){tierSeen=tier;feedback.Play(assets.tier,.55f);atmosphere.Tier();}
        }
        void Update()
        {
#if UNITY_EDITOR || DEBUG
            long before=System.GC.GetAllocatedBytesForCurrentThread();
            try{Tick();}finally{LastTickAllocatedBytes=System.GC.GetAllocatedBytesForCurrentThread()-before;}
#else
            Tick();
#endif
        }
        void Tick()
        {
            if (tutorial!=null) { if (!suspended) tutorial.Tick(); return; }
            if(Judge==null || Time.frameCount==skipInputFrame)return;
            if(State!=MoonState.Paused&&State!=MoonState.Result&&Input.GetKeyDown(KeyCode.Escape)){Pause();return;}
            if(State==MoonState.Paused||State==MoonState.Result)return;
            float dt=Time.unscaledDeltaTime;visualTime+=dt;double now=conductor.SongTime;
            if(State==MoonState.Intro&&conductor.TransportTime>=0)State=MoonState.Playing;
            if(State==MoonState.Playing||State==MoonState.Resolving)
            {
                int held=RhythmInput.Held;
#if UNITY_EDITOR || DEBUG
                if(InputTrace!=null)held=InputTrace(now);
#endif
                Judge.Step(now,held);
                if(conductor.TransportTime>=assets.song.durationSeconds)State=MoonState.Resolving;
                if(State==MoonState.Resolving&&Judge.Complete){Run=MilkMoonRewards.Complete(Run,Judge.Calm.Value,Judge.Combo.MaxCombo,assets);State=MoonState.Finale;finaleTime=0;feedback.Play(assets.sigh,.7f);feedback.Play(assets.fill,.6f);}
            }
            if(State==MoonState.Intro||State==MoonState.Playing||State==MoonState.Resolving)spawner.Tick(Judge,now);
            if(State==MoonState.Finale){finaleTime+=dt;if(finaleTime>=4||Input.GetKeyDown(KeyCode.Return)){feedback.Play(assets.complete,.6f);ShowResult();return;}}
            bool holding=false;for(int i=0;i<Judge.Status.Length;i++)if(Judge.Status[i]==1)holding=true;feedback.Hold(holding);
            atmosphere.Tick(Judge.Calm.Value,dt,State==MoonState.Finale?finaleTime:-1);hud.Tick(Judge,now,dt,State==MoonState.Intro,State==MoonState.Finale?finaleTime:-1);
            foreach(var spot in spawner.spots)spot.Tick(dt);sparkles.Tick(dt);conductor.Mix(Judge.Calm.Tier,dt);
        }
        public void Pause()
        {
            if(Teaching || Judge==null || State==MoonState.Paused||State==MoonState.Result)return;previous=State;State=MoonState.Paused;conductor.Pause();feedback.Pause();atmosphere.cow.Pause(true);ShowPause();
        }
        static string RetryLabel => $"Sing again  /  {MilkMoonRewards.RetryWheat} wheat";
        void ShowPause()
        {
            panel.Show("A MOMENT TO REST",Judge.PerfectWindow>.08f?"Relaxed timing  /  Take your time.":"Your lullaby will wait for you.",5,Resume);
            panel.Row(0, "Resume", Resume);
            panel.Row(1, RetryLabel, Retry);
            panel.Row(2, "Settings", () => panel.Settings(ShowPause));
            panel.Row(3, "How to play", OpenTutorial);
            panel.Row(4, "Back to village", Back);
        }
        public void Resume()
        {if(Teaching || State!=MoonState.Paused)return;panel.Close();State=previous;conductor.Resume();feedback.Resume();atmosphere.cow.Pause(false);Judge.Resume(conductor.SongTime,RhythmInput.Held);skipInputFrame=Time.frameCount;}
        void ShowResult()
        {
            State=MoonState.Result;feedback.Hold(false);spawner.ResetPool();
            string text=Run.milkEarned==3?"Sweet dreams! A full bucket of milk.":Run.milkEarned==2?"Nice and calm. Plenty of milk.":"She gave a little milk. Want to sing again?";
            text+="\n"+Run.milkEarned+" Milk   /   Best combo "+Run.maxCombo;
            if(Run.moonMilk>0)text+="\nShe left a shimmering gift: Moon Milk.";
            if(!MilkMoonRewards.LastSaveSucceeded)text+="\nSaving is unavailable for this visit.";
            panel.Show("SWEET LITTLE DREAMS",text,MilkMoonRewards.LastSaveSucceeded?3:4,Back,true);
            panel.Row(0,RetryLabel,Retry);panel.Row(1,"Back to village",Back);panel.Row(2,"Settings",()=>panel.Settings(ShowResult));
            if(!MilkMoonRewards.LastSaveSucceeded)panel.Row(3,"Retry saving",()=>{MilkMoonRewards.Save();ShowResult();});panel.Select(1);
        }
        public void Retry()
        {
            if (Teaching || Run==null) return;
            if(!MilkMoonSession.Preview)
            {
                var next=MilkMoonRewards.Begin(MilkMoonRewards.RetryWheat,Run.returnScene,Run.returnSpawnPoint,assets);
                if(next==null)
                {
                    if(Run.status=="active")
                    {
                        // Back would cancel the song the player already paid for.
                        Pause();
                        panel.message.text=$"You need {MilkMoonRewards.RetryWheat} wheat to restart. Resume to keep singing.";
                        panel.Select(0);
                        return;
                    }
                    MilkMoonSession.ReturnNotice="Let's bring her some more wheat.";
                    Back();
                    return;
                }
                Run=next;
            }
            else Run=new RunRecord{runId="preview",wheatFed=MilkMoonRewards.RetryWheat};
            conductor.Stop();feedback.Stop();atmosphere.cow.Pause(false);Initialize(Run.wheatFed);conductor.Begin(assets.song,3);scheduled=true;
        }
        public void Back()
        {
            if(Teaching || Run==null || GameplayState.Transitioning)return;MilkMoonRewards.Return(Run);conductor.Stop();feedback.Stop();panel.Close();
            string target=string.IsNullOrEmpty(Run.returnScene)?"EnterLobby":Run.returnScene;MilkMoonSession.Preview=false;loader.LoadSceneWithRetry(target);
        }
        void OnApplicationFocus(bool focus) => Suspend(!focus);
        void OnApplicationPause(bool paused) => Suspend(paused);
        void Suspend(bool value)
        {
            suspended=value;
            if (!value) return;
            if (Teaching) tutorial.Suspend();
            else if (scheduled) Pause();
        }
        void OnDestroy(){tutorial?.Dispose();GameplayState.ModalOpen=false;}
    }
}
