using UnityEngine;

// The real player stays at the home entrance so a pause or quit never saves a staged pose.
public sealed class BirthdayMorning : MonoBehaviour
{
    public Camera room;
    public SpriteRenderer player;
    public LevelLoader exit;
    public Sprite sleeping;
    public Sprite[] steps; // Four frames each, down, up, left, right.

    public static bool ShouldPlay => !GameSession.Data.birthdayOpeningSeen;

    enum Pose { Sleep, Wake, Still, Walk, Droop, Hop }
    readonly struct Shot
    {
        public readonly float seconds, zoom;
        public readonly Vector2 end, focus;
        public readonly int row;
        public readonly Pose pose;
        public readonly string thought;
        public Shot(float time, Pose action, float x, float y, int direction,
            float cx, float cy, float size, string line = "")
        {
            seconds = time;
            pose = action;
            end = new Vector2(x,y);
            row = direction;
            focus = new Vector2(cx,cy);
            zoom = size;
            thought = line;
        }
    }

    static readonly Shot[] Story =
    {
        new(2.6f, Pose.Sleep, 4.50f,2.79f,0, 3.65f,2.4f,1.48f, "Mmm... five more minutes."),
        new(2.7f, Pose.Wake, 3.03f,2.48f,0, 3.42f,2.32f,1.62f, "Wait. It's my birthday!"),
        new(1.9f, Pose.Walk, .89f,2.48f,2, 1.24f,2.13f,2.12f, "Chocolate cake for breakfast!"),
        new(.82f, Pose.Walk, .66f,1.43f,0, .28f,1.99f,1.84f),
        new(3.4f, Pose.Still, .66f,1.43f,2, .08f,1.98f,1.57f, "No milk. No eggs. Not a speck of cocoa."),
        new(1.65f, Pose.Walk, -2.04f,.74f,2, -1.93f,1.58f,2.17f),
        new(3.4f, Pose.Still, -2.04f,.74f,1, -2.04f,1.61f,2.04f, "The stove's cold. I'll need firewood, too."),
        new(1.5f, Pose.Walk, -.36f,-1.49f,0, .47f,-.24f,2.84f),
        new(1.45f, Pose.Walk, 1.5f,-1.49f,3, 1.5f,-.24f,2.89f, "Four chairs..."),
        new(2.8f, Pose.Still, 1.5f,-1.49f,1, 1.5f,-.24f,2.89f, "One for me. Three for..."),
        new(3.1f, Pose.Droop, 1.5f,-1.49f,0, 1.5f,-1.29f,1.65f, "I wish I had someone to sing with."),
        new(3.6f, Pose.Still, 1.5f,-1.49f,2, .88f,-.84f,3.46f, "Wheat, milk, an egg, cocoa and sugar..."),
        new(1.05f, Pose.Walk, .5f,-1.49f,2, .67f,-1.35f,3.1f),
        new(2.5f, Pose.Still, .5f,-1.49f,0, .5f,-1.49f,1.84f, "Where do I even start?"),
        new(2.9f, Pose.Hop, .5f,-1.49f,0, .5f,-1.49f,1.65f, "Oh! The village bulletin board!"),
        new(3.8f, Pose.Still, .5f,-1.49f,0, .5f,-2.03f,2.45f, "The neighbors pin up notes when they need a hand."),
        new(1.45f, Pose.Walk, .5f,-3.48f,0, .5f,-2.57f,2.54f),
        new(3.5f, Pose.Still, .5f,-3.48f,0, .5f,-3.12f,1.86f, "I could earn ingredients and coins for sugar!"),
        // Look back at the empty chairs before heading outside.
        new(3.4f, Pose.Still, .5f,-3.48f,1, 1.06f,-1.62f,4.15f, "And invite someone over for the first slice!"),
        new(2.3f, Pose.Still, .5f,-3.48f,0, .5f,-3.12f,2.28f, "First stop, the bulletin board!"),
        new(.86f, Pose.Walk, .5f,-4.25f,0, .5f,-3.31f,2.28f)
    };

    SpriteRenderer actor;
    Vector3 originalCamera;
    float originalSize, elapsed;
    int index;
    bool playing, leaving;
    GUIStyle subtitle, hint;
    Shot Current => Story[index];

    void Start()
    {
        if (!ShouldPlay || BirthdayFinale.BirthdayFinale.Preview) return;
        playing = GameplayState.ModalOpen = true;
        originalCamera = room.transform.position;
        originalSize = room.orthographicSize;
        player.enabled = false;
        actor = new GameObject("Birthday kitten").AddComponent<SpriteRenderer>();
        actor.transform.SetParent(transform);
        actor.sortingLayerID = player.sortingLayerID;
        actor.sortingOrder = player.sortingOrder + 10;
        Stage();
    }

    void Update()
    {
        if (!playing || leaving) return;
        elapsed += Time.unscaledDeltaTime;
        bool skip = Input.GetKeyDown(KeyCode.Escape);
        if (skip || elapsed >= Current.seconds)
        {
            if (skip || index == Story.Length - 1)
            {
                GameSession.Data.birthdayOpeningSeen = true;
                GameSession.Data.worldClock.started = true;
                exit.LoadScene("EnterLobby");
                leaving = GameplayState.Transitioning;
                if (!leaving) enabled = false;
                return;
            }
            index++;
            elapsed = 0;
        }
        Stage();
    }

    void Stage()
    {
        Shot shot = Current;
        Shot last = Story[Mathf.Max(0,index-1)];
        float t = elapsed / shot.seconds;
        float pan = Mathf.SmoothStep(0,1,t * 1.35f);
        Vector2 focus = Vector2.Lerp(last.focus,shot.focus,pan);
        room.transform.position = new Vector3(focus.x,focus.y,originalCamera.z);
        room.orthographicSize = Mathf.Lerp(last.zoom,shot.zoom,pan) * Mathf.Max(1,1.25f / room.aspect);

        bool asleep = shot.pose == Pose.Sleep || (shot.pose == Pose.Wake && elapsed < .28f);
        int frame = shot.pose == Pose.Walk ? (int)(elapsed * 9) % 4 : 0;
        actor.sprite = asleep ? sleeping : steps[shot.row * 4 + frame];
        Vector2 pos = Vector2.Lerp(last.end,shot.end,t);
        Vector3 scale = player.transform.localScale;
        if (asleep)
        {
            pos = Story[0].end;
            scale.y *= 1 + .05f * Mathf.Sin(elapsed * 4);
        }
        else if (shot.pose == Pose.Wake || shot.pose == Pose.Hop)
        {
            float jump = Mathf.Clamp01((elapsed - (shot.pose == Pose.Wake ? .28f : .12f)) / .55f);
            pos = Vector2.Lerp(last.end,shot.end,jump);
            pos.y += .54f * 4 * jump * (1 - jump);
        }
        else if (shot.pose == Pose.Droop)
        {
            float dip = .15f * Mathf.SmoothStep(0,1,t * 3);
            scale.y -= dip;
            pos.y -= dip * .5f;
        }
        actor.transform.position = pos;
        actor.transform.localScale = scale;
    }

    void OnDisable()
    {
        if (!playing) return;
        playing = GameplayState.ModalOpen = false;
        if (player) player.enabled = true;
        if (actor) Destroy(actor.gameObject);
        if (room)
        {
            room.transform.position = originalCamera;
            room.orthographicSize = originalSize;
        }
    }

    static void Fill(Rect area, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(area,Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (!playing || Event.current.type != EventType.Repaint) return;
        float w = Screen.width, h = Screen.height;
        var ink = new Color(.105f,.067f,.14f);
        var gold = new Color(1,.76f,.45f);
        var saved = GUI.color;
        if (leaving)
        {
            Fill(new Rect(0,0,w,h), Color.black);
            GUI.color = saved;
            return;
        }
        Fill(new Rect(0,0,w,h*.07f),ink);
        Fill(new Rect(0,h*.83f,w,h*.17f),ink);
        Fill(new Rect(w*.45f,h*.83f,w*.1f,Mathf.Max(2,h*.004f)),gold);
        subtitle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true };
        hint ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleRight };
        subtitle.fontSize = Mathf.RoundToInt(Mathf.Min(h*.044f,w*.032f));
        subtitle.normal.textColor = new Color(1,.94f,.81f);
        hint.fontSize = Mathf.RoundToInt(h*.025f);
        hint.normal.textColor = gold;
        GUI.Label(new Rect(0,0,w*.975f,h*.07f),"Esc   Skip",hint);
        GUI.Label(new Rect(w*.04f,h*.84f,w*.92f,h*.14f),Current.thought,subtitle);
        float fade = index == 0 ? 1 - elapsed / 1.35f :
            index == Story.Length-1 ? 1 - (Current.seconds-elapsed)/.58f : 0;
        if (fade > 0) Fill(new Rect(0,0,w,h),new Color(0,0,0,fade));
        GUI.color = saved;
    }
}
