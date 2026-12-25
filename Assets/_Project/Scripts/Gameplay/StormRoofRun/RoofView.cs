using UnityEngine;
using static StormRoofRun.StormCanvas;

namespace StormRoofRun
{
    public sealed partial class RoofRunGameManager
    {
        static readonly string[] textures={null,"chimney","roof_vent","tile_pile","fallen_plank","barrel_lid","tarp_flap"};
        static readonly string[] cracks={"crack_set_a","crack_set_b","crack_set_c"};
        static readonly string[] patched={"crack_patched_a","crack_patched_b","crack_patched_c"};
        static readonly string[] badges={"1 A","2 S","3 D","4 F"};
        static readonly string[] counts={"","x1","x2","x3","x4"};
        static readonly string[] progress={"0","1","2","3","4"};
        struct FloatText { public Vector2 pos; public float life; public string text; public Color color; }
        readonly FloatText[] floats=new FloatText[12];
        int nextFloat;
        void Award(int amount,Vector2 at=default)
        {
            Add(amount);
            if(amount>0)sound.Play("score_tick");
            floats[nextFloat++%floats.Length]=new FloatText{
                pos=at==default?new Vector2(240+laneX*108,164):at,
                life=.8f,text=amount>0?"+"+amount:amount.ToString(),color=amount<0?Color.white:amount==rules.nail?Mint:Gold};
        }
        // The lesson and the live run use the same perspective, sprites and tap positions.
        // The renderer never advances a clock or mutates the course.
        struct RoofPicture
        {
            public RoofEvent[] events;
            public int count;
            public Phase state;
            public float distance,worldTime,elapsed,finish,slow,laneX,air,stumble,scramble,dust;
            public RoofEvent repair;
            public float remaining,window;
            public Vector2[] circles;
            public float[] swing;
            float shake;

            public static float Scale(float z)=>8/(8+z);
            public static float Y(float z)=>93+137*Scale(z);
            float X(float laneIndex,float z)=>240+shake+laneIndex*112*Scale(z);
            static Color Shade(float z)=>Color.Lerp(Color.white,new Color(.50f,.64f,.73f),Mathf.Clamp01(z/39));

            public void Paint(StormCanvas c)
            {
                shake=StormOptions.Still?0:Mathf.Clamp01((stumble-.4f)*5)*Mathf.Sin(worldTime*156)*3;
                float calm=Mathf.Clamp01(finish/1.5f);
                c.Box(-600,-500,1680,1270,Night);
                c.Box(0,0,480,270,Color.Lerp(Sky,new Color(.95f,.78f,.55f),calm));
                for(int i=0;i<2;i++)
                {
                    float shift=Mathf.Repeat(worldTime*(i+1)*7,480);
                    string name=i==0?"cloud_layer_b":"cloud_layer_a";
                    for(int k=0;k<2;k++)c.Pic(name,480*k-shift,-9*i,480,91,tint:Fade(Color.white,1-calm*.7f));
                }
                c.Pic("far_village",0,47,480,109);
                c.Box(0,138,480,132,Night);
                for(int j=9;j>=0;j--)
                {
                    float z=j*5-Mathf.Repeat(distance,5);
                    float s=Scale(z);
                    for(int side=-1;side<=1;side+=2)
                    {
                        float x=X(side*2.36f,z);
                        c.Pic("house",x-103*s,98+16*s+(side==1?14:0),206*s,220*s,tint:Shade(z+8));
                    }
                }
                // Split at every gap boundary so the street never covers a valid landing.
                float last=44;
                for(int i=count-1;i>=0&&state<Phase.Finishing;i--)
                {
                    var e=events[i];
                    float z=e.start-distance;
                    if(z>44||e.type!=Hazard.Gap||z+e.length<=-2)continue;
                    float far=Mathf.Min(44,z+e.length);
                    Road(c,far,last);
                    Surface(c,"gap_dark",Mathf.Max(-2,z),far,Color.white);
                    c.Pic("roof_edge",X(-1.5f,far),Y(far),336*Scale(far),Mathf.Min(30*Scale(far),Y(Mathf.Max(-2,z))-Y(far)));
                    last=Mathf.Max(-2,z);
                }
                Road(c,-2,last);
                if(state<Phase.Finishing)
                    for(int i=count-1;i>=0;i--)
                    {
                        var e=events[i];
                        float z=e.Position(distance)-distance;
                        if(z>44||z+e.length< -2)continue;
                        if(e.type==Hazard.Repair)Damage(c,e,z);
                        else if(e.type==Hazard.Gap)
                        {
                            if(z>0&&elapsed<20&&z<19)c.Text("GAP",240,Y(z)-11,Gold);
                        }
                        else
                        {
                            float s=Scale(z),w=(e.type==Hazard.Chimney?56:52)*s;
                            float h=e.type==Hazard.Chimney?92*s:e.type==Hazard.Plank?19*s:39*s;
                            float x=X(e.lane,z)-w/2,y=Y(z);
                            c.Panel(x-3,y-5,w+6,8*s,Fade(Night,.55f));
                            bool tarp=e.type==Hazard.Tarp;
                            c.Pic(textures[(int)e.type],x,y-h,w,h,tarp?(int)(worldTime*9)%3:0,tarp?3:1,Fade(Shade(z),Mathf.InverseLerp(44,38,z)));
                        }
                    }
                if(slow>0)
                {
                    c.Box(0,0,480,270,Fade(Sky,.29f*slow));
                    for(int j=0;j<10;j++)
                    {
                        Color edge=Fade(Night,(StormOptions.Reduced?.02f:.055f)*slow);
                        c.Box(j*4,0,4,270,edge);c.Box(476-j*4,0,4,270,edge);
                        c.Box(0,j*3,480,3,edge);c.Box(0,267-j*3,480,3,edge);
                    }
                }
                if(!StormOptions.Still && state==Phase.Running)
                    for(int j=0;j<12;j++)
                    {
                        float t=Mathf.Repeat(worldTime*1.6f+j*.17f,1);
                        float x=(j%2==0?1:-1)*(155+85*t);
                        c.Box(240+x,136+t*120,1,5+t*16,Fade(Color.white,.24f*t*(1-slow)));
                    }
                Cat(c);
                c.Weather(worldTime,1-calm,slow,!StormOptions.Reduced);
            }
            void Surface(StormCanvas c,string pic,float near,float far,Color tint,float top=0,float height=1)
            {
                if(far<=near)return;
                c.Strip(pic,X(-1.5f,far),Y(far),336*Scale(far),X(-1.5f,near),Y(near),336*Scale(near),tint,top,height);
            }
            void Road(StormCanvas c,float near,float far)
            {
                while(far>near+.0001f)
                {
                    float tile=Mathf.Ceil((distance+far)/4-.00001f)*4-distance;
                    float start=Mathf.Max(near,Mathf.Max(tile-4,far-(far<8?.5f:far<18?1:2)));
                    Surface(c,far>23?"roof_far_strip":"roof_plain_strip",start,far,Shade(far),(tile-far)*.25f,(far-start)*.25f);
                    far=start;
                }
            }
            static int NailLane(RoofEvent e,int i)
            {
                if(e.count==3)return i-1;
                int side=e.count==4?i/2:i;
                return e.lane==0?side-1:e.lane==1?side:side*2-1;
            }
            float NailDepth(RoofEvent e,int i)
            {
                // Put the closest nail beyond the maximum distance travelled in the window.
                float travel=RoofCourse.RepairTravel(e.Window(StormOptions.Long))+1.4f;
                float offset=e.count==4?(i%2==0?0:4):i*2;
                return e.start-distance+travel+offset;
            }
            void Damage(StormCanvas c,RoofEvent e,float z)
            {
                float end=z+e.length;
                for(float a=z;a<end;a+=4)
                {
                    float b=Mathf.Min(a+4,end);
                    if(b<=-2)continue;
                    float n=Mathf.Max(a,-2);
                    Surface(c,"roof_damaged_base",n,b,Shade(b),0,(b-n)/4);
                    Surface(c,e.Done&&e.Left==0?patched[e.variant]:cracks[e.variant],n,b,Shade(b),0,(b-n)/4);
                }
                for(int i=0;i<e.count;i++)
                {
                    float depth=NailDepth(e,i);
                    if(depth>44)continue;
                    if(depth< -2)continue;
                    float x=X(NailLane(e,i),depth),y=Y(depth),s=Scale(depth);
                    if(e.hits[i]==0)c.Pic("patch",x-23*s,y-9*s,46*s,18*s);
                    else if(e!=repair)c.Pic("spark",x-6*s,y-6*s,12*s,12*s,tint:Fade(Gold,.7f+.3f*Mathf.Sin(worldTime*7+i)));
                    int stage=3- Mathf.CeilToInt(3f*e.hits[i]/e.required[i]);
                    c.Pic("nail_states",x-6*s,y-9*s,12*s,12*s,stage,4);
                }
            }
            void Cat(StormCanvas c)
            {
                float x=X(laneX,0),y=230-JumpHeight(air)*38;
                c.Panel(x-19,220,38,9,Fade(Night,.45f));
                if(scramble>0){y+=scramble*35;c.Pic("cat_scramble_back",x-36,y-65,72,72,Mathf.Min(3,(int)((.8f-scramble)*5)),4);}
                else if(stumble>0)c.Pic("cat_stumble_back",x-36,y-65,72,72,(int)(worldTime*10)%3,3);
                else if(air>0)c.Pic("cat_jump_back",x-36,y-65,72,72,air>.42f?0:air>.12f?1:2,3);
                else c.Pic("cat_run_back",x-36,y-65,72,72,(int)(worldTime*13)%6,6);
                if(dust>0)for(int i=-1;i<=1;i+=2)c.Pic("dust_puff",x+i*(30-80*dust)-6,218,12,12,Mathf.Min(2,(int)((.2f-dust)*15)),3);
            }
            public Vector2 Circle(int i)
            {
                float y=Y(Mathf.Max(-1,NailDepth(repair,i)));
                return new Vector2(240+(i-(repair.count-1)*.5f)*84,
                    Mathf.Clamp(y-12+(i%2==0?19:-15),92,170));
            }
            public void Nails(StormCanvas c)
            {
                float r=CircleRadius;
                int n=repair.count;
                for(int i=0;i<n;i++)
                {
                    float depth=Mathf.Max(-1,NailDepth(repair,i));
                    float x=X(NailLane(repair,i),depth), y=Y(depth);
                    // Fan crowded prompts into a stable left-to-right order with short leaders.
                    Vector2 center=Circle(i);
                    float cx=center.x,cy=center.y;
                    for(int j=1;j<12;j++)
                    {
                        float k=j/12f;
                        c.Box(Mathf.Lerp(x,cx,k),Mathf.Lerp(y,cy,k),2,2,Gold);
                    }
                    circles[i]=new Vector2(cx,cy);
                    bool done=repair.hits[i]==0;
                    if(repair.Done&&!done)continue;
                    c.Panel(cx-r+2,cy-r+2,2*r-4,2*r-4,Fade(Night,.94f));
                    c.Pic("nail_ring",cx-r-1,cy-r-1,r*2+2,r*2+2);
                    if(done)c.Pic("nail_check",cx-10,cy-10,20,20);
                    else
                    {
                        float outer=r+3+Mathf.Sin(elapsed*4.49f)*2;
                        c.Pic("nail_pulse_ring",cx-outer,cy-outer,outer*2,outer*2,tint:Fade(Color.white,.55f));
                        float urgency=r+2+Mathf.Clamp01(remaining/window)*8;
                        c.Pic("nail_urgency_ring",cx-urgency,cy-urgency,urgency*2,urgency*2);
                        c.Text(counts[repair.hits[i]],cx,cy-7,Color.white,2);
                        if(StormOptions.Keys)
                        {
                            c.Panel(cx-12,cy-r-14,24,11,Night);
                            c.Text(badges[i],cx,cy-r-12,Gold);
                        }
                    }
                    if(swing[i]>0)
                    {
                        float t=.24f-swing[i];
                        if(t<.12f)c.Pic("cat_hammer_overlay",cx-7,cy-35,46,46,Mathf.Min(3,(int)(t*33)),4);
                        for(int j=0;j<4;j++)c.Pic("spark",cx+Mathf.Cos(j*1.57f)*t*130-3,cy+Mathf.Sin(j*1.57f)*t*130-3,6,6);
                    }
                }
            }
        }

        void Draw(StormCanvas c)
        {
            if(lesson!=null)lesson.Draw(c);
            else if(State!=Phase.Tutorial && State!=Phase.Leaving)DrawRun(c);
            else c.Box(0,0,480,270,Night);
            // Letterbox extra viewport area, including world quads crossing the edges.
            c.Box(-600,-500,600,1270,Night);c.Box(480,-500,600,1270,Night);
            c.Box(0,-500,480,500,Night);c.Box(0,270,480,500,Night);
        }
        void DrawRun(StormCanvas c)
        {
            var picture=new RoofPicture
            {
                events=course.events,count=course.count,state=State,worldTime=worldTime,
                elapsed=Elapsed,finish=finish,distance=distance,slow=slow,laneX=laneX,air=air,
                stumble=stumble,scramble=scramble,dust=dust,repair=repair,window=window,
                remaining=remaining,circles=circles,swing=swing
            };
            picture.Paint(c);
            if(State!=Phase.Result)
            {
                Hud(c);
                if(repair!=null&&(State==Phase.Repair||slow>0&&State==Phase.Running))picture.Nails(c);
                foreach(var f in floats)if(f.life>0)
                {
                    float y=f.pos.y-26-(.8f-f.life)*32;
                    c.Panel(f.pos.x-15,y-2,30,11,Fade(Night,.75f));
                    c.Text(f.text,f.pos.x,y,f.color);
                }
            }
            if(Paused||State==Phase.Result)Menu(c);
        }
    }
}
