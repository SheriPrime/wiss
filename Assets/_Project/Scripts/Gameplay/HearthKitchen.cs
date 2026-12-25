using UnityEngine;
using UnityEngine.InputSystem;
using static HearthView;

public sealed class HearthKitchen : MonoBehaviour
{
    enum Step { Ingredients, Stir, Pan, Baking, Ready }
    const float PourTime = .64f;
    const float FillTime = .85f;
    const int RoseCount = 6;
    const int BowlX = 237, BowlY = 133;
    static readonly string[] Icons = { "egg", "milk", "wheat", "sugar", "chocolate" };
    static readonly string[] Names = { "Egg", "Milk", "Wheat", "Sugar", "Chocolate" };
    static readonly string[] Fires = { "fire0", "fire1", "fire2" };
    static readonly string[] Swirls = { "swirl0", "swirl1", "swirl2", "swirl3" };
    static readonly Key[] Numbers = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5 };
    readonly bool[] added = new bool[5];
    HearthView view;
    HearthAssets art;
    CakeFurnace furnace;
    AudioSource effects;
    Step step;
    int selected, count, pouring = -1, dragging = -1, openFrame;
    string timeLabel;
    int displayedSeconds = -1;
    float age, elapsed, pour, mix, panTravel, squeeze, error;
    bool pod, ownsModal, dragPan, turning, piped, piping;
    Vector2 cursor, start, lastCursor;

    public bool Busy => pouring >= 0 || (step == Step.Pan && elapsed < FillTime);
    static int Slot(int i) => 64 + i*88;
    static bool Near(Vector2 p,float x,float y,float dx,float dy) =>
        Mathf.Abs(p.x-x)<=dx && Mathf.Abs(p.y-y)<=dy;
    static bool Oven(Vector2 p) => Near(p,381,79,70,54);

    internal void Open(CakeFurnace owner, bool baking, bool usePod)
    {
        furnace = owner;
        pod = usePod;
        art = Resources.Load<HearthAssets>("HearthAssets");
        view = new HearthView(gameObject, art);
        effects = gameObject.AddComponent<AudioSource>();
        effects.playOnAwake = false;
        GameplayState.ModalOpen = ownsModal = true;
        openFrame = Time.frameCount;
        step = baking ? Step.Baking : Step.Ingredients;
        Sound(baking ? art.clink : art.rustle);
        Paint();
    }

    void Sound(AudioClip clip) => effects.PlayOneShot(clip,.55f);

    void OnDisable()
    {
        if (ownsModal) GameplayState.ModalOpen = ownsModal = false;
    }

    public void Leave()
    {
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void Next(Step to)
    {
        step = to;
        elapsed = 0;
    }

    public void Add(int index)
    {
        if (step != Step.Ingredients || Busy || index<0 || index>=added.Length || added[index]) return;
        start = dragging == index ? cursor : new Vector2(Slot(index),188);
        dragging = -1;
        selected = pouring = index;
        pour = 0;
        Sound(index == 2 || index == 3 ? art.rustle : art.whoosh);
    }

    void AdvancePour(float dt)
    {
        pour += dt / PourTime;
        if (pour >= .64f && !added[pouring])
        {
            added[pouring] = true;
            count++;
            Sound(pouring == 1 ? art.clink : art.pop);
        }
        if (pour < 1) return;
        pouring = -1;
        if (count == added.Length) Next(Step.Stir);
        else Select(1);
    }

    void Select(int direction)
    {
        do selected = (selected+direction+added.Length)%added.Length;
        while (added[selected]);
    }

    public void Stir(float turns)
    {
        if (step != Step.Stir || turns<=0) return;
        int before = (int)mix;
        mix = Mathf.Min(4,mix+turns);
        if (before != (int)mix) Sound(mix==4 ? art.chime : art.scrape);
        if (mix<4) return;
        Next(Step.Pan);
    }

    public void Bake()
    {
        if (step != Step.Pan || Busy) return;
        if (!furnace.StartBake(pod))
        {
            error = 3;
            return;
        }
        Sound(art.whoosh);
        Next(Step.Baking);
        panTravel = dragPan ? .15f : 1;
    }

    // Read after the world's Update, so a close key cannot also open the pause menu.
    void LateUpdate()
    {
        if (Time.frameCount == openFrame) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime,.1f);
        age += dt;
        elapsed += dt;
        error -= dt;
        var keys = Keyboard.current;
        var pointer = Pointer.current;
        bool press = pointer != null && pointer.press.wasPressedThisFrame;
        bool held = pointer != null && pointer.press.isPressed;
        lastCursor = cursor;
        if (pointer != null) cursor = view.ToBench(pointer.position.ReadValue());
        bool action = keys != null && (keys.spaceKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame);
        bool hold = keys != null && (keys.spaceKey.isPressed || keys.enterKey.isPressed);
        if ((keys != null && keys.escapeKey.wasPressedThisFrame) || (press && Near(cursor,433,254,44,15)))
        {
            Leave();
            return;
        }
        switch (step)
        {
            case Step.Ingredients:
                if (Busy) AdvancePour(dt);
                else Pick(keys,press,held,action);
                break;
            case Step.Stir:
                if (press) turning = Near(cursor,BowlX,BowlY,74,55) || Near(cursor,240,204,126,29);
                if (!held) turning = false;
                if (hold || turning)
                {
                    var center = new Vector2(BowlX,BowlY);
                    float turn = turning && !press ? Vector2.Angle(lastCursor-center,cursor-center)/360f : 0;
                    Stir(Mathf.Max(dt*1.25f,turn));
                }
                break;
            case Step.Pan:
                if (Busy) break;
                if (press) dragPan = Near(cursor,237,146,53,30);
                if (action || (press && (Oven(cursor) || Near(cursor,240,204,117,19))) ||
                    (dragPan && !held && Oven(cursor))) Bake();
                if (!held) dragPan = false;
                break;
            case Step.Baking:
                if (CakeFurnace.SecondsLeft<=0)
                {
                    Next(Step.Ready);
                    Sound(art.sparkle);
                }
                else if (panTravel>0)
                {
                    panTravel = Mathf.Max(0,panTravel-dt*1.6f);
                    if (panTravel==0) Sound(art.clink);
                }
                else
                {
                    if (press) piping = Near(cursor,240,176,142,60);
                    if (!held) piping = false;
                    Pipe(hold || piping,dt);
                }
                break;
            case Step.Ready:
                if ((keys != null && keys.eKey.wasPressedThisFrame) ||
                    (press && (Near(cursor,240,203,105,21) || Near(cursor,247,137,55,39))))
                {
                    Leave();
                    furnace.Interact();
                    return;
                }
                break;
        }
        Paint();
    }

    void Pick(Keyboard keys, bool press, bool held, bool action)
    {
        int hover = Mathf.RoundToInt((cursor.x-64)/88);
        if (hover<0 || hover>=added.Length || added[hover] || !Near(cursor,Slot(hover),201,41,34))
            hover = -1;
        if (press && hover>=0) dragging = selected = hover;
        if (dragging>=0)
        {
            if (held) return;
            if (dragging==hover || Near(cursor,BowlX,BowlY,60,35)) Add(dragging);
            dragging = -1;
            return;
        }
        if (hover>=0 && lastCursor!=cursor) selected = hover;
        if (keys==null) return;
        if (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame) Select(-1);
        if (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame) Select(1);
        for (int i=0;i<Numbers.Length;i++)
            if (keys[Numbers[i]].wasPressedThisFrame) Add(i);
        if (action) Add(selected);
    }

    void Pipe(bool held, float dt)
    {
        if (!held)
        {
            squeeze = 0;
            piped = false;
        }
        if (!held || piped || furnace.Roses >= RoseCount) return;
        squeeze = Mathf.Min(1,squeeze+dt*1.6f);
        if (squeeze<1) return;
        furnace.Roses++;
        piped = true;
        Sound(furnace.Roses==RoseCount ? art.sparkle : art.pop);
    }

    void Paint()
    {
        view.Begin();
        view.Draw(DayNight.WorldClock.IsNight ? "night" : "day",240,135);
        view.Draw("sign",210,25,136,33);
        view.Text(step == Step.Ready ? "Cake ready!" : "Birthday cake",210,24,12);
        view.Draw("ember",381,114,136,44+5*Mathf.Sin(age*7));
        view.Draw(Fires[(int)(age*9)%3],381,121);
        if ((step == Step.Pan && !Busy) || step == Step.Baking)
        {
            view.Draw("ember",381,85,102,38);
            if (step == Step.Pan)
            {
                view.Draw("arrow",381,72+Mathf.Sin(age*6)*3,19,14);
                view.Draw("star",346,92);
                view.Draw("star",418,92);
            }
        }
        view.Draw("book",157,107);
        view.Draw("cake",175,99,28,20);
        for (int i=0;i<added.Length;i++)
            if (added[i] || step == Step.Baking || step == Step.Ready)
                view.Draw("tick",131,90+6*i);

        switch (step)
        {
            case Step.Ingredients:
                Bowl();
                Pantry();
                Footer("A / D   Choose       SPACE   Add       or drag to bowl");
                break;
            case Step.Stir:
                Bowl();
                Panel("Stir the batter",198);
                Meter(240,222,186,mix/4);
                Footer("Hold SPACE or stir in circles over the bowl");
                break;
            case Step.Pan:
                view.Draw("shadow",237,159,96,14);
                if (Busy)
                {
                    FillPan(elapsed/FillTime);
                    Footer("Pouring the batter");
                    break;
                }
                view.Draw("pan",dragPan?cursor.x:237,dragPan?cursor.y:144);
                Panel(error>0 ? "Check your bag and try again" : "Into the oven!",204);
                Footer("SPACE   Bake       or slide the pan into the oven");
                break;
            case Step.Baking:
                OvenTray();
                break;
            case Step.Ready:
                Serve();
                Panel("E   Collect cake",204);
                Footer("Your birthday cake is ready");
                break;
        }
        view.End();
    }

    void Panel(string caption,int y)
    {
        view.Draw("sign",240,y,228,34);
        view.Text(caption,240,y-1,12,Gold);
    }

    void Footer(string hint)
    {
        view.Text(hint,198,254,11);
        view.Draw("tag1",433,254);
        view.Text("ESC Back",433,253,10,Ink);
    }

    void Meter(int x,int y,int width,float t)
    {
        view.Box(x,y,width+4,8,Ink);
        view.Box(x,y,width,4,new Color32(118,57,52,255));
        if (t>0) view.Box(x-width*(1-t)/2,y,width*t,4,Gold);
    }

    void Pantry()
    {
        for (int i=0;i<added.Length;i++)
        {
            int x = Slot(i);
            bool active = selected == i && !Busy;
            view.Draw("shadow",x,209);
            view.Draw(active?"plate1":"plate0",x,202);
            view.Draw(active?"tag1":"tag0",x,225);
            view.Text(i == 4 && pod ? "Cocoa" : Names[i],x,224,10,active?Ink:Cream);
            if (added[i]) view.Draw("check",x,198);
            else if (dragging!=i && pouring!=i)
            {
                view.Draw(Icon(i),x,active?185:189);
                if (active) view.Draw("arrow",x-26,180+2*Mathf.Sin(age*5));
            }
        }
        if (dragging>=0) view.Draw(Icon(dragging),cursor.x,cursor.y);
        if (!Busy) return;

        float t = Mathf.Clamp01(pour/.65f);
        var pos = Vector2.Lerp(start,new Vector2(BowlX, BowlY-9),t);
        if (t<1)
        {
            pos.y -= Mathf.Sin(t*Mathf.PI)*62;
            float size = 1-Mathf.Pow(t,5);
            view.Draw(Icon(pouring),pos.x,pos.y,40*size,38*size,-120*t);
        }
        if (pour>.53f)
        {
            float p = (pour-.53f)/.47f;
            for (int i=-3;i<=3;i++)
            {
                float y = BowlY-5-(18+i*i*2)*Mathf.Sin(p*Mathf.PI);
                view.Box(BowlX+i*11*p,y,3,3,i%2==0?Cream:Gold);
            }
        }
    }

    string Icon(int index) => index==4 && pod ? "pod" : Icons[index];

    void Bowl()
    {
        view.Draw("shadow",BowlX,164,113,13);
        view.Draw("bowl",BowlX,142);
        if (added[1]) view.Draw("milkPool",BowlX,134);
        if (mix<2)
        {
            if (added[2]) view.Draw("pile0",220,128);
            if (added[3]) view.Draw("pile1",252,128);
            if (added[0]) view.Draw("yolk",218,135);
            if (added[4]) view.Draw("pile2",255,135);
        }
        if (step == Step.Stir)
        {
            float a = mix*Mathf.PI*2;
            float offset = Mathf.Sin(a);
            if (mix>0)
            {
                view.Draw(mix<2.5f?"dough":"batter",BowlX,134,tint:new Color(1,1,1,Mathf.Min(1,mix*.5f)));
                view.Draw(Swirls[(int)(mix*8)%4],BowlX,133);
            }
            view.Draw("spoon",BowlX+12+offset*25,110-Mathf.Cos(a)*4,angle:-26-offset*8);
        }
        view.Draw("lip",BowlX,142);
    }

    void FillPan(float t)
    {
        float rise = Mathf.SmoothStep(0,1,t*3);
        float tilt = 55*rise;
        view.Draw("empty",237,144);
        if (t>.25f)
        {
            float fill = Mathf.Clamp01((t-.25f)*1.65f);
            view.Draw("batter",237,137,77*fill,11*fill);
        }
        // The far rim tips down to the centre of the tin.
        if (t>.24f && t<.85f)
        {
            float length = Mathf.Clamp01((t-.24f)*8);
            view.Draw("stream",239,105+16*length,9,33*length);
        }
        float scale = Mathf.Clamp01((1-t)*6);
        view.Draw("pouring",237-31*rise,136-48*rise,68*scale,50*scale,-tilt);
    }

    void OvenTray()
    {
        float t = CakeFurnace.BakeProgress;
        float h = 2+t*29;
        if (panTravel==0)
        {
            view.Draw("sponge",381,92-h/2,62,h);
            if (t>.5f)
                for (int i=-1;i<=1;i++)
                    view.Draw("star",381+24*i,67-h/3+3*Mathf.Sin(age*4+i*3),5,5);
        }
        float f = Mathf.SmoothStep(0,1,panTravel);
        view.Draw("pan",381-144*f,94+50*f-23*Mathf.Sin(f*Mathf.PI),68+18*f,18+12*f);
        if (panTravel>0)
        {
            Footer("Baking");
            return;
        }
        int seconds = Mathf.CeilToInt(CakeFurnace.SecondsLeft);
        if (seconds != displayedSeconds)
        {
            displayedSeconds = seconds;
            timeLabel = $"{seconds}s";
        }
        view.Draw("tag0",297,71,66,30);
        view.Text(timeLabel,297,66,11,Gold);
        Meter(297,78,49,t);
        view.Draw("paper",240,199);
        int roses = furnace.Roses;
        for (int i=0;i<roses;i++) view.Draw("rose",135+i*42,197);
        if (roses<RoseCount)
        {
            int x = 135+roses*42;
            if (!piped && squeeze>0) view.Draw("rose",x,208-12*squeeze,26*squeeze,24*squeeze);
            view.Draw("bag",x+10,172-(piped?0:squeeze*18),angle:-21);
            Footer(piped ? "Release to move to the next swirl" : "Hold SPACE or press the tray to pipe icing");
        }
        else
        {
            for (int i=0;i<6;i++) view.Draw("star",141+i*42,178+3*Mathf.Sin(age*4+i),6,6);
            Footer("Icing ready!   You can step away while it bakes");
        }
    }

    void Serve()
    {
        float appear = Mathf.Clamp01(elapsed*2.6f);
        float lift = Mathf.Sin(appear*Mathf.PI)*9;
        view.Draw("shadow",249,167,110,14);
        view.Draw("cake",249,137-lift);
        for (int i=0;i<furnace.Roses;i++)
            view.Draw("rose",216+13*i,125-lift-Mathf.Abs(2.5f-i),12,11);
        for (int i=0;i<8;i++)
        {
            float a = age*1.5f+i*Mathf.PI/4;
            view.Draw("star",249+62*Mathf.Cos(a),135+43*Mathf.Sin(a),7,7);
        }
    }
}
