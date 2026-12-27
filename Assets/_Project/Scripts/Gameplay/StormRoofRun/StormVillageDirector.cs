using UnityEngine;
using static StormRoofRun.StormCanvas;

namespace StormRoofRun
{
    public sealed class StormVillageDirector : MonoBehaviour, IInteractable
    {
        public StormLibrary library;
        public Honeywick.HoneywickLife village;
        public LevelLoader loader;
        public SpriteRenderer neighbour;
        public Vector2 roamRange=new Vector2(30,40);
        InventoryController bag;
        ChoppingSystem chopping;
        StormCanvas view;
        StormSound sound;
        float threshold,elapsed,film,held;
        bool ready,playing,leaving,focused=true,ownsModal;
        float sway;
        Vector3 decorOrigin;
        Transform decor;
        internal static bool StartRejected;
        StormSave Data => GameSession.Data.storm;

        void OnEnable()=>SaveController.Restored+=Restore;
        void OnDisable()
        {
            SaveController.Restored-=Restore;
            if(bag) bag.Changed-=Refill;
            if(ownsModal) GameplayState.ModalOpen=false;
            if(decor)decor.localPosition=decorOrigin;
        }
        void Restore(SaveController saver)
        {
            if(saver.gameObject.scene!=gameObject.scene)return;
            if(bag)bag.Changed-=Refill;
            bag=FindAnyObjectByType<InventoryController>();
            if(!bag)return;
            bag.Changed+=Refill;
            if(Data.pending>0)
            {
                Deliver(false);
                GameSession.Save();
                if(Data.pending>0)
                    ItemPickupUIController.instance?.ShowPopup(bag.Model.Count(StormSave.Seeds)>0
                        ? "Extra seeds saved for later planting."
                        : "Seeds saved! Make room in your bag.",library.seeds);
            }
            if(StartRejected)
            {
                StartRejected=false;
                ItemPickupUIController.instance?.ShowPopup("Roof Run unavailable. Please try again.",null);
            }
            neighbour.gameObject.SetActive(Data.introduced);
            ready=true;
        }
        // Changed can fire mid-plant. The next world save captures seeds and crops together.
        void Refill()=>Deliver(true);
        void Deliver(bool refill)
        {
            int n=Data.Deliver(bag,refill);
            if(n==0)return;
            ItemPickupUIController.instance?.ShowPopup("Wheat Seeds x"+n,library.seeds);
            sound?.Play("seeds_gain");
        }
        void Awake()
        {
            StormOptions.Load();
            neighbour.sortingLayerName="player";
            neighbour.sprite=library.keeper;
            neighbour.transform.localScale=Vector3.one*.55f;
            neighbour.GetComponent<BoxCollider2D>().size=Vector2.one*4.6f;
            threshold=Random.Range(roamRange.x,roamRange.y);
            chopping=FindAnyObjectByType<ChoppingSystem>();
            var layer=village ? village.transform.Find("Wind garden")?.gameObject : GameObject.Find("decor");
            if(layer&&!layer.GetComponent<Collider2D>())
            {
                decor=layer.transform;
                decorOrigin=decor.localPosition;
            }
            view=StormCanvas.Create(transform,library.atlas,library.map,Draw);
            sound=new StormSound(gameObject,library,true);
            if(Data.introduced||village)sound.Mix(0,0,0);
            neighbour.gameObject.SetActive(Data.introduced);
        }
        public string GetInteractPrompt()=>Data.introduced?"E  Thanks, friend! Fix roofs again?":"";
        public void Interact()
        {
            if(Data.introduced&&!GameplayState.WorldInputBlocked) Travel();
        }
        void Travel()
        {
            if(leaving||GameplayState.Transitioning)return;
            // The story survives backing out of the tutorial. This handoff does not.
            bool introduced=Data.introduced;
            Data.introduced=true;
            RoofRunGameManager.FromVillage=true;
            loader.LoadScene("RoofRun");
            leaving=GameplayState.Transitioning;
            if(leaving)
            {
                loader.transition.GetComponentInParent<Canvas>().sortingOrder=300;
                sound.Mix(0,0,0);
            }
            else
            {
                RoofRunGameManager.FromVillage=false;
                Data.introduced=introduced;
                playing=ownsModal=GameplayState.ModalOpen=false;
                elapsed=film=held=0;
            }
        }
        void OnApplicationFocus(bool active)=>focused=active;
        void Update()
        {
            if(!ready||leaving||Data.introduced||!focused)return;
            if(!playing&&village&&!village.Visiting)
            {
                if(view.enabled)
                {
                    view.enabled=false;
                    sound.Mix(0,0,0);
                    if(decor)decor.localPosition=decorOrigin;
                }
                return;
            }
            if(!view.enabled)view.enabled=true;
            if(!playing&&(GameplayState.WorldInputBlocked||(chopping&&chopping.IsChopping)))return;
            if(Input.GetKeyDown(KeyCode.F1))StormOptions.Toggle(0);
            if(Input.GetKeyDown(KeyCode.F2))StormOptions.Toggle(1);
            float dt=Time.deltaTime;
            sway+=dt;
            if(!playing)
            {
                elapsed+=dt;
                if(elapsed>=threshold)
                {
                    playing=ownsModal=GameplayState.ModalOpen=true;
                    sound.Play("hurricane_cutscene_swell");
                    sound.Play("distant_thunder_a");
                }
            }
            else
            {
                bool skip=Input.GetKey(KeyCode.Space);
#if ENABLE_INPUT_SYSTEM
                skip|=UnityEngine.InputSystem.Keyboard.current?.spaceKey.isPressed==true;
#endif
                if(AdvanceFilm(dt,skip)){Travel();return;}
            }
            float buildup=Mathf.InverseLerp(threshold*.7f,threshold,elapsed);
            float hush=Ease(Launch,Launch+.55f,film)*(1-Ease(Landing-.45f,Landing,film));
            sound.Mix(hush,(buildup*.55f+Mathf.Min(.45f,film))*(1-.6f*hush),1);
            if(buildup>0||playing)
            {
                if(decor)decor.localPosition=decorOrigin+Vector3.right*(Mathf.Round(Mathf.Sin(sway*7)*buildup*2)/16);
                view.SetVerticesDirty();
            }
        }
        const float Cut=4.4f, Launch=5.55f, Landing=7.15f, End=8f;
        static float Ease(float start,float end,float time) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(start,end,time));

        bool AdvanceFilm(float dt,bool skip)
        {
            float previous=film;
            film+=dt;
            held=skip?held+dt:0;
            if(held>=1||film>=End)return true;
            if(previous<1.3f&&film>=1.3f)sound.Play("wood_creak");
            if(previous<Cut&&film>=Cut)sound.Play("lane_swish",.76f);
            if(previous<Launch&&film>=Launch)sound.Play("jump");
            if(previous<Landing&&film>=Landing)sound.Play("land_soft");
            return false;
        }
        void Draw(StormCanvas c)
        {
            if(!ready||Data.introduced&&!playing)return;
            float t=Mathf.InverseLerp(threshold*.7f,threshold,elapsed);
            float intensity=Mathf.Clamp01(film);
            c.Box(-500,-500,1480,1270,Fade(Night,t*.36f+intensity*.39f));
            for(int i=0;i<14*t;i++)
                c.Pic("leaf_debris",Mathf.Repeat(i*59-(elapsed+film)*68,480),25+i*17+6*Mathf.Sin(elapsed*4+i),5,5,i%3,3);
            if(!playing)
            {
                if(t>0)
                {
                    c.Panel(88,242,304,18,Night);
                    c.Text(StormOptions.Reduced?"F1  Flashes off":"F1  Reduce flashing",169,247,Color.white);
                    c.Text(StormOptions.Still?"F2  Shake off":"F2  Reduce shake",317,247,Color.white);
                }
                return;
            }
            float reveal=Ease(0,.55f,film);
            c.Box(0,0,480,270,Fade(Sky,reveal));
            c.Box(0,169,480,101,Fade(Night,reveal));
            float air=Mathf.InverseLerp(Launch,Landing,film);
            float pan=film<Cut?film*6:26+22*(film-Cut)+66*air;
            float lift=27*Ease(0,.55f,air)-16*Ease(.67f,1,air);
            var white=Fade(Color.white,reveal);
            c.Pic("cloud_layer_b",-pan*.25f,12+lift*.3f,550,88,tint:white);
            c.Pic("far_village",-pan*.44f,66+lift*.5f,580,120,tint:white);
            Funnel(c,reveal,pan,lift);
            c.Pic("cloud_layer_a",-pan*.68f,-20+lift*.4f,620,74,tint:white);
            if(film<Cut) VillageShot(c,pan,white);
            else LeapShot(c,air,lift);
            c.Weather(film,reveal,air*(1-air)*2,false);
            if(!StormOptions.Reduced&&film>=1.3f&&film<1.54f)
                c.Box(0,0,480,270,Fade(Color.white,.24f*(1-Ease(1.3f,1.54f,film))));

            // Mask overscan on displays wider or taller than the reference frame.
            c.Box(-500,-500,500,1270,Night);c.Box(480,-500,500,1270,Night);
            c.Box(0,-500,480,519,Night);c.Box(0,247,480,523,Night);
            if(film>=1.68f&&film<Cut)
            {
                float y=174+70*(1-Ease(1.68f,1.94f,film)+Ease(4.18f,Cut,film));
                c.Panel(61,y,358,60,Brown);c.Panel(63,y+2,354,56,Night);
                c.Pic("villager_portrait",70,y+5,48,48);
                c.Text("Honeywick villager",126,y+12,Gold,1,false);
                c.Text("The tiles are flying off!",126,y+27,Color.white,1,false);
                c.Text("Please, help us fix the roofs!",126,y+39,Color.white,1,false);
            }
            c.Text("Hold SPACE to skip",406,255,Color.white);
            c.Box(352,265,108*held,2,Gold);
        }

        void Funnel(StormCanvas c,float reveal,float pan,float lift)
        {
            for(int i=0;i<22;i++)
            {
                float x=241-pan*.8f+24*Mathf.Sin(film*1.5f+i*.09f);
                float w=18+155*Mathf.Pow(1-i/22f,2);
                float y=25+i*5+lift*.55f;
                float spin=film*7+i*.55f;
                c.Strip("white",x-w*.5f,y,w,x-w*.46f,y+7,w*.94f,
                    Fade(Color.Lerp(Night,Sky,.18f+.12f*Mathf.Sin(spin)),reveal*.95f));
                c.Box(x+Mathf.Cos(spin)*w*.33f-w*.1f,y,w*.2f,2,Fade(Sky,reveal));
            }
        }

        void VillageShot(StormCanvas c,float pan,Color white)
        {
            float shock=StormOptions.Still?0:Mathf.Sin(film*41)*3*(1-Ease(1.3f,1.75f,film))*Ease(1.25f,1.3f,film);
            for(int i=0;i<5;i++)
            {
                float x=i*115-27-pan+shock, y=89+13*(i%2)-film*2;
                c.Pic("house",x,y,122,152,tint:white);
                float age=film-1.3f-.12f*Mathf.Abs(i-2);
                if(age<=0)continue;
                c.Pic(i%2==0?"crack_set_b":"crack_set_c",x+17,y+17,89,35);
                for(int j=0;j<9;j++)
                {
                    float a=Mathf.Repeat(age*.84f+j*.111f,1);
                    c.Pic("thatch_piece",x+69-a*165,y+37-a*135+9*Mathf.Sin(j+a*9),12,9,j%3,3);
                }
            }
        }

        void LeapShot(StormCanvas c,float air,float lift)
        {
            float since=film-Landing;
            float impact=StormOptions.Still?0:3*Mathf.Sin(since*30)*Ease(-.03f,0,since)*(1-Ease(0,.3f,since));
            float dx=-22*Ease(Cut,Launch,film)-81*Ease(0,1,air);
            float dy=lift+impact;
            for(int i=0;i<6;i++)
                c.Pic("house",i*116+dx*.6f,135+dy*.55f+12*(i%2),116,142,tint:new Color(.58f,.69f,.78f));

            // The eaves and launch platform move together as the camera follows the cat.
            c.Strip("house",252+dx,188+dy,336,252+dx,402+dy,336,Color.white,.44f,.56f);
            c.Strip("roof_plain_strip",298+dx,102+dy,244,247+dx,170+dy,348,Color.white);
            c.Pic("roof_edge",247+dx,169+dy,348,26);
            c.Pic("chimney",478+dx,58+dy,38,76);
            c.Pic("crack_set_a",410+dx,112+dy,78,49);
            c.Strip("roof_plain_strip",dx-46,209+dy,251,dx-76,233+dy,310,Color.white);
            c.Pic("roof_edge",dx-76,232+dy,310,44);

            for(int i=0;i<7;i++)
            {
                float a=Mathf.Repeat(film*.72f+i*.143f,1);
                c.Pic("thatch_piece",440+dx-250*a,138+dy-142*a+12*Mathf.Sin(i+7*a),13,9,i%3,3);
            }

            float run=Mathf.InverseLerp(Cut,Launch-.2f,film);
            float crouch=Ease(Launch-.2f,Launch,film)*(1-Ease(Launch,Launch+.08f,film));
            float settle=Ease(-.04f,.06f,since)*(1-Ease(.06f,.26f,since));
            float stride=Ease(.24f,End-Landing,since);
            float x=69+118*run+159*air+9*stride+dx;
            float feet=225-78*air-4*78*air*(1-air)-19*stride+dy;
            float size=100-16*air-10*stride;
            float h=size*(1-.24f*crouch-.19f*settle);
            float shadow=1-3.8f*air*(1-air);
            if(air<.14f||air>.69f)
                c.Panel(x-23*shadow,(air<.14f?223:145-19*stride)+dy,46*shadow,5,Fade(Night,.65f*shadow));
            if(film>=Launch&&since<.2f)
                c.Pic("cat_jump_back",x-size*.5f,feet-h*.88f,size,h,air<.27f?0:air<.76f?1:2,3);
            else
                c.Pic("cat_run_back",x-size*.5f,feet-h*.88f,size,h,(int)(run*12+stride*9)%6,6);

            float burst=since>=0?since:film-Launch;
            if(burst>=0&&burst<.3f)
                for(int i=-1;i<=1;i+=2)
                    c.Pic("dust_puff",(since>=0?346:187)+dx+i*(17+burst*93)-9,
                        (since>=0?139:217)+dy-burst*36,18,18,(int)(burst*10),3);
        }
    }
}
