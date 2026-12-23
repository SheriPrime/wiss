using UnityEngine;
using UnityEngine.SceneManagement;

namespace BirthdayFinale
{
    public sealed partial class FinaleDirector : MonoBehaviour
    {
        public BirthdayMorning opening;
        public StageMarkers markers;
        public FinaleScript script;
        public SpriteRenderer cupboard;
        public UnityEngine.Tilemaps.Tilemap furniture;
        public bool Playing { get; private set; }
        public Beat Current => shot.beat;
        public float Elapsed => elapsed;
        FinaleShot shot;
        Line line;
        float elapsed, clock, held, length, originalSize;
        Vector3 originalCamera;
        bool unfocused, suspended, paused, options, failed;
        GameObject stage;
        FinaleAudio sound;
        Camera Room => opening.room;
        int index;
        bool reduced, large, slow;
        Sprite originalShelf;

        void Start()
        {
            if (BirthdayFinale.Preview || (!BirthdayMorning.ShouldPlay && BirthdayFinale.Pending))
                BirthdayFinale.TryBegin();
        }

        internal void Begin()
        {
            Playing = GameplayState.ModalOpen = true;
            originalCamera = Room.transform.position;
            originalSize = Room.orthographicSize;
            originalShelf = cupboard.sprite;
            var player = opening.player;
            player.enabled = false;
            var body = player.GetComponentInParent<Rigidbody2D>();
            if (body)
            {
                body.linearVelocity = Vector2.zero;
                body.position = markers.approaches[(int)Spot.DOOR].position;
                body.transform.position = new Vector3(body.position.x,body.position.y,body.transform.position.z);
            }
            stage = new GameObject("Birthday party");
            sound = new FinaleAudio(stage,script);
            reduced = PlayerPrefs.GetInt("Finale.reduce",MilkMoon.MilkMoonSettings.ReduceGlow ? 1 : 0)!=0;
            large = PlayerPrefs.GetInt("Finale.large")!=0;
            slow = PlayerPrefs.GetInt("Finale.slow")!=0;
            Enter(0);
            SyncPause();
        }

        void Enter(int next)
        {
            index = next;
            shot = script.shots[index];
            length = shot.seconds * (slow && shot.lines.Length>0 ? 1.5f : 1);
            elapsed = 0;
            sound.Enter(shot,slow);
            line = shot.lines.Length>0 ? shot.lines[0] : null;
            if (Current == Beat.G) cupboard.sprite = script.Get("Full");
            DrawStage();
        }

        void OnApplicationFocus(bool focus) { unfocused = !focus; SyncPause(); }
        void OnApplicationPause(bool value) { suspended = value; SyncPause(); }
        void SyncPause()
        {
            bool stop = unfocused || suspended || options || failed || GameplayState.MenuOpen || Time.timeScale==0;
            if (!Playing || paused == stop) return;
            paused = stop;
            held = 0;
            sound.Pause(stop);
        }

        void Update()
        {
            if (!Playing) return;
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.Tab)) options = !options;
            SyncPause();
            if (paused) return;
            Advance(Mathf.Min(.08f,Time.unscaledDeltaTime), Input.GetKey(KeyCode.Escape),
                Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter));
        }

        void Advance(float dt, bool escape, bool advance)
        {
            clock += dt;
            elapsed += dt;
            if (Current < Beat.F3)
            {
                float previous = held;
                held = escape ? held+dt : 0;
                if ((int)(previous*4) < (int)(held*4)) sound.Tick();
                if (held >= 1)
                {
                    held = 0;
                    if (!BirthdayFinale.Complete()) { failed = true; SyncPause(); return; }
                    Enter(System.Array.FindIndex(script.shots,s=>s.beat==Beat.F3));
                }
                else if (advance && shot.lines.Length>0)
                {
                    float interval = length/shot.lines.Length;
                    elapsed = (Mathf.Floor(elapsed/interval)+1)*interval;
                }
            }
            if (elapsed >= length)
            {
                if (index+1 == script.shots.Length)
                {
                    if (!BirthdayFinale.Complete()) { failed = true; SyncPause(); return; }
                    enabled = false;
#if UNITY_EDITOR
                    if (BirthdayFinale.Preview) { UnityEditor.EditorApplication.isPlaying = false; return; }
#endif
                    SceneManager.LoadScene("menu");
                    return;
                }
                Enter(index+1);
            }
            int count = shot.lines.Length;
            line = count==0 ? null : shot.lines[Mathf.Min(count-1,(int)(elapsed/length*count))];
            sound.Update(shot,line,elapsed,dt,Current==Beat.G && elapsed>length-1);
            DrawStage();
        }

        void OnDisable()
        {
            if (!Playing) return;
            Playing = GameplayState.ModalOpen = false;
            if (opening && opening.player) opening.player.enabled = true;
            if (opening && Room) { Room.transform.position = originalCamera; Room.orthographicSize = originalSize; }
            if (cupboard) cupboard.sprite = originalShelf;
            if (stage) Destroy(stage);
            if (photoSprite) Destroy(photoSprite);
            if (photo) Destroy(photo);
            pool.Clear();
        }
    }
}
