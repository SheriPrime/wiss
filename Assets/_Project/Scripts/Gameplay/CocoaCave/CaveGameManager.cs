using UnityEngine;
using System.Linq;
using Briefings;
using static CocoaCave.CocoaCaveSession;

namespace CocoaCave
{
    public class CaveGameManager : MonoBehaviour
    {
        public enum Phase { Entering, Exploring, Complete, Tutorial, Leaving }
        public Phase State { get; private set; }
        public Transform cat, view;
        public Door exit;
        public PlayerLight lantern;
        public DarkPatch[] patches;
        public GlowMushroom[] mushrooms;
        public FireflyMote[] motes;
        public Sprite[] moteFrames;
        public CocoaPod[] pods;
        public HintAudio sound;
        public HudController hud;
        public MilkMoon.SparklePool sparks;
        public SpriteRenderer[] spores;
        public readonly LightMeter Meter = new LightMeter();
        CocoaPodTracker tracker;
        float entered, lastFind, nudgeUntil;

        public BriefingContent briefing;
        public AudioSource ambience;
        Invitation request;
        CaveLesson lesson;
        public bool Teaching => lesson != null;
        bool focused = true;
        LevelLoader loader;
        bool Ready => cat && cat.GetComponent<CatMovement>() && cat.GetComponent<SpriteRenderer>() &&
            cat.GetComponent<Animator>() && view && exit && exit.GetComponents<BoxCollider2D>().Any(c => c.isTrigger) &&
            lantern.glow && ambience && sound.hint && sound.hum && hud.count && hud.fill && hud.intro &&
            pods.Length == Goal && pods.All(p => p.shell && p.glint) &&
            mushrooms.Length > 0 && mushrooms.All(m => m.cap && m.glow && m.frames.Length >= 3) &&
            patches.Length > 0 && patches.All(p => p.pool && p.shadow) &&
            motes.Length > 0 && motes.All(m => m.mote) && moteFrames.Length >= 2;

        void Awake()
        {
            request = Incoming;
            Incoming = null;
            if (request == null) return;
            State = Phase.Tutorial;
            loader = exit && exit.levelLoader ? exit.levelLoader : FindAnyObjectByType<LevelLoader>();
            if (!Ready) return;
            exit.levelLoader = loader;
            exit.sceneToLoad = request.village;
            foreach (var canvas in loader.GetComponentsInChildren<Canvas>(true)) canvas.sortingOrder = 300;
            foreach (var graphic in loader.GetComponentsInChildren<UnityEngine.UI.Graphic>(true))
                graphic.raycastTarget = false;
            // Hide whole objects, including the shale and glint children.
            SetWorld(false);
            hud.intro.alpha = 0;
        }
        void SetWorld(bool active)
        {
            cat.gameObject.SetActive(active);
            exit.enabled = active;
            foreach (var pod in pods) pod.shell.gameObject.SetActive(active);
            foreach (var mushroom in mushrooms) mushroom.cap.gameObject.SetActive(active);
            foreach (var mote in motes) mote.mote.gameObject.SetActive(active);
            foreach (var patch in patches) patch.pool.gameObject.SetActive(active);
        }
        void Start()
        {
            if (request == null) { Explore(); return; }
            if (GameplayState.Transitioning) return;
            Open();
        }
        void Open()
        {
            if (!loader || !Ready || !briefing) { Return(true); return; }
            if (!request.Help && briefing.Seen) { StartVisit(); return; }
            if (!CaveLesson.Available(this)) { Return(true); return; }
            lesson = new CaveLesson(this, request.raw, request.Help, StartVisit, () => Return(false));
        }
        void Return(bool rejected)
        {
            lesson = null;
            State = Phase.Leaving;
            request.rejected = rejected;
            Returning = request;
            if (loader) loader.LoadSceneWithRetry(request.village);
            else UnityEngine.SceneManagement.SceneManager.LoadScene(request.village);
        }
        void StartVisit()
        {
            lesson = null;
            if (!Ready || !briefing || !BeginVisit(request)) { Return(true); return; }
            SetWorld(true);
            Explore();
            if (!briefing.Seen) briefing.MarkStarted();
        }
        void OnDestroy() => lesson?.Dispose();
        void OnApplicationFocus(bool active)
        {
            focused = active;
            lesson?.Focus(active);
        }
        void OnApplicationPause(bool paused) => OnApplicationFocus(!paused);

        void Explore()
        {
#if UNITY_EDITOR
            // Direct scene previews use the editor's isolated save.
            if (request == null && Data.quest == ForagerCocoaQuest.NotStarted) Data.quest = ForagerCocoaQuest.Active;
#endif
            State = Data.Count == Goal ? Phase.Complete : Phase.Exploring;
            if (ambience) ambience.Play();
            sound.hint.Play();
            sound.hum.Play();
            lantern.Tick(Meter.Value,false,0);
            entered = lastFind = Time.time;
            tracker = new CocoaPodTracker();
            exit.sceneToLoad = Data.returnScene;
            for (int i=0; i<pods.Length; i++) pods[i].Init(Data.quest != ForagerCocoaQuest.Active || (Data.pods & (1<<i)) != 0);
            for (int i=0; i<motes.Length; i++) motes[i].mote.enabled = (Data.motes & (1<<i)) == 0;
            hud.Count(Data.Count,Goal);
            hud.Light(Meter.Value);
            tracker.OnPodCollected += hud.Count;
            Meter.OnLightChanged += hud.Light;
            Meter.OnLowLight += low => { if (low) sound.effects.PlayOneShot(sound.low,.34f); };
        }

        void Update()
        {
            if (State == Phase.Leaving) return;
            if (State == Phase.Tutorial)
            {
                if (!focused || GameplayState.Transitioning) return;
                if (lesson == null) Open();
                else lesson.Tick();
                return;
            }
            float dt = Time.deltaTime, t = Time.time;
            Vector2 point = cat.position;
            hud.intro.alpha = Mathf.Clamp01(6 - (t - entered));
            sparks.Tick(dt);
            for (int i=0; i<spores.Length; i++)
            {
                float a = t * .36f + i * 2.4f;
                spores[i].transform.localPosition = new Vector3(Mathf.Sin(a),Mathf.Cos(a*.7f),0) * .65f;
                spores[i].color = new Color(1,1,1,.28f + .18f * Mathf.Sin(a));
            }
            if (GameplayState.WorldInputBlocked) return;
            State = Data.Count == Goal ? Phase.Complete : Phase.Exploring;
            bool dark = false, charging = false;
            foreach (var patch in patches) dark |= patch.Tick(point,t);
            foreach (var cap in mushrooms) charging |= cap.Tick(point,t);
            Meter.Tick(dt,dark,charging);
            for (int i=0; i<motes.Length; i++)
                if (motes[i].Tick(point,i,moteFrames))
                {
                    Meter.Add(15);
                    sparks.Burst(motes[i].mote.transform.position,6);
                    sound.effects.PlayOneShot(sound.pickup,.16f);
                }
            lantern.Tick(Meter.Value,dark,dt);
            float first = float.MaxValue, second = float.MaxValue;
            int nearest = -1;
            for (int i=0; i<pods.Length; i++)
            {
                var pod = pods[i];
                if (pod.Taken) continue;
                float d = Vector2.Distance(point,pod.shell.transform.position);
                if (CocoaPod.InReach(d,lantern.Radius) && tracker.Collect(i))
                {
                    lastFind = t;
                    nudgeUntil = 0;
                    pod.Init(true);
                    sparks.Burst(pod.shell.transform.position,10);
                    sound.effects.PlayOneShot(sound.pickup,.42f);
                    if (Data.Count == Goal)
                    {
                        State = Phase.Complete;
                        sound.effects.PlayOneShot(sound.finish,.32f);
                        lantern.Flare();
                    }
                    continue;
                }
                if (d < first) { second = first; first = d; nearest = i; }
                else if (d < second) second = d;
                pod.Show(d,lantern.Radius,false);
            }
            if (nearest >= 0 && Data.nudge && first <= lantern.Radius)
            {
                if (t-lastFind >= CocoaPod.NudgeDelay) { nudgeUntil = t + CocoaPod.NudgeDuration; lastFind = t; }
                if (t < nudgeUntil) pods[nearest].Show(first,lantern.Radius,true);
            }
            sound.Mix(first,second,charging,dt);
        }

        void LateUpdate()
        {
            if (State == Phase.Tutorial || State == Phase.Leaving) return;
            var p = cat.position;
            view.position = new Vector3(Mathf.Round(p.x*16)/16,Mathf.Round(p.y*16)/16,-10);
        }
    }
}
