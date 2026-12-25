using UnityEngine;
using M=MilkMoon.MilkMoonSettings;

namespace SunriseNest
{
    public sealed class SunriseView : MonoBehaviour
    {
        public Transform origin;
        public RoundLayout[] rounds;
        public SpriteRenderer room,sky,disc,hen,shadow,pool;
        public SpriteRenderer[] beams,dust,dots;
        public Sprite[] eggs,chicks,plates,edges,sparkles,puffs;
        public Honeywick.VillagePoses henPoses;
        public Vector2 sunTravel=new Vector2(2.25f,1.2f);
        Vector3 discStart;
        RoundLayout active;
        RoundLayout.Nest[] nests=>active.nests;
        static Vector2 V(Vec2 p)=>new Vector2(p.x,p.y);
        void Awake()=>discStart=disc.transform.localPosition;

        public Board Load(int index,RoundDefinition definition)
        {
            active=rounds[index];
            foreach(var layout in rounds)layout.gameObject.SetActive(layout==active);
            foreach(var n in nests)n.hatched=n.pulse=-10;
            return active.Layout(definition,origin);
        }
        public void Touch(int i)=>nests[i].pulse=Time.time;
        public void Hatch(int i)=>nests[i].hatched=Time.time;
        static void Alpha(SpriteRenderer s,float a)=>s.color=new Color(1,1,1,a);
        public void Draw(SunriseNestGameManager game,Mirror selected,Trace prior,Trace trace,float exposure,float progress,int count)
        {
            float t=Time.time,elapsed=game.Elapsed;
            bool reduce=M.ReduceGlow;
            float gain=reduce?.35f:1;
            Board board=game.Board;
            float sunlight=game.Round.Sun(elapsed);
            room.color=Color.Lerp(new Color(1,.91f,.9f),new Color(1,.96f,.8f),progress)*(.78f+.22f*sunlight);
            Alpha(sky,progress);
            Alpha(pool,gain*.32f*sunlight);
            disc.transform.localPosition=discStart+(Vector3)(sunTravel*progress);
            bool happy=count==nests.Length||game.State==SunriseNestGameManager.Phase.Result;
            // Peck while waiting, watch the lit eggs, then shuffle in celebration.
            int idle=(count==0&&t%2.6f<1.1f?1:0)+(t%3.7f<.14f?2:0);
            hen.sprite=happy?henPoses.side[(int)(t*9)%henPoses.side.Length]:henPoses.idle[idle];
            shadow.enabled=false;
            foreach(var cloud in game.Round.cloudEvents)
            {
                float local=elapsed-cloud.start;
                if(local< -cloud.warnSeconds||local>cloud.duration)continue;
                shadow.enabled=true;
                shadow.transform.position=new Vector2(Mathf.Lerp(-29,0,1+local/cloud.warnSeconds),-2);
                Alpha(shadow,.46f*(1-Mathf.SmoothStep(0,1,local/cloud.duration)));
            }
            DrawPieces(active,board,selected,trace,exposure,t,game.Round.minLight,game.Index==0&&elapsed<1.6f,elapsed);
            DrawLight(board,prior,trace,t,reduce);
        }
        public void DrawPieces(RoundLayout layout,Board board,Mirror selected,Trace trace,float exposure,
            float t,float minLight,bool pulseFirst=false,float elapsed=0)
        {
            bool reduce=M.ReduceGlow;
            float gain=reduce?.35f:1;
            var nests=layout.nests;
            for(int i=0;i<layout.mirrors.Length;i++)
            {
                int f=(int)board.angles[i]/15;
                var mirror=layout.mirrors[i];
                mirror.plate.sprite=plates[f];
                mirror.outline.sprite=edges[f];
                bool pulse=i==0&&pulseFirst;
                mirror.outline.enabled=pulse||(selected&&selected.index==i);
                Alpha(mirror.outline,pulse?.62f+.37f*gain*Mathf.Sin(elapsed*3.93f):1);
            }
            foreach(var g in layout.glints){g.enabled=trace.split&&g.transform.position.y<board.max.y;g.sprite=sparkles[(int)(t*5)%4];}
            for(int i=0;i<nests.Length;i++)
            {
                var n=nests[i];
                float w=exposure,age=t-n.hatched;
                bool lit=trace.light[i]>=minLight;
                bool done=w>=1;
                n.bird.sprite=done?chicks[(int)(age*3)%4]:eggs[!lit?0:w<.3?1:w<.85?2:w<.92?3:w<.96?4:5];
                n.bird.transform.localPosition=Vector2.up*(done?.14f+.6f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/.55f)):0);
                n.glow.transform.localScale=Vector3.one*(.5f+w*.75f);
                Alpha(n.glow,gain*((done?.07f:lit?.18f+w*.25f:0)+.42f*Mathf.Clamp01(1-(t-n.pulse)*2)));
                n.puff.enabled=!reduce&&age<.65f;
                if(n.puff.enabled)n.puff.sprite=puffs[(int)(age*7.5f)];
            }
        }
        public void DrawLight(Board board,Trace prior,Trace trace,float t,bool reduce)
        {
            float blend=Mathf.Clamp01((t-Time.fixedTime)/Time.fixedDeltaTime);
            int used=0;
            bool guide=SunriseSettings.Guide;
            int boardTargets=board.mirrors.Length+board.jars.Length;
            for(int i=0;i<beams.Length;i++)
            {
                var beam=beams[i];
                beam.enabled=i<trace.count;
                if(!beam.enabled)continue;
                var line=trace.lines[i];
                Vector2 a=V(line.a),b=V(line.b);
                if(i<prior.count&&prior.lines[i].hit==line.hit)
                {
                    a=Vector2.Lerp(V(prior.lines[i].a),a,blend);
                    b=Vector2.Lerp(V(prior.lines[i].b),b,blend);
                }
                var d=b-a;
                beam.transform.position=(a+b)/2;
                beam.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
                beam.transform.localScale=new Vector3(d.magnitude*2,reduce?.42f:.85f,1);
                Alpha(beam,(reduce?.54f:.92f)*Mathf.Sqrt(line.intensity));
                if(!guide)continue;
                // A nest absorbs light. Continue only the dotted guide to the next obstacle.
                if(line.hit>=0&&line.hit<boardTargets)continue;
                if(line.hit>=boardTargets&&line.hit<boardTargets+board.eggs.Length)
                {
                    var direction=d.normalized;
                    a=b;
                    var next=BeamMath.Closest(board,line.b,new Vec2(direction.x,direction.y),0,line.hit);
                    d=V(next.b)-a;
                }
                for(float along=.4f;along<d.magnitude&&used<dots.Length;along+=.62f)
                {
                    var dot=dots[used++];
                    dot.enabled=true;
                    dot.transform.position=a+d.normalized*along;
                    Alpha(dot,.72f);
                }
            }
            for(;used<dots.Length;used++)dots[used].enabled=false;
            for(int i=0;i<dust.Length;i++)
            {
                var mote=dust[i];
                mote.enabled=!reduce&&trace.count>0;
                if(!mote.enabled)continue;
                var line=trace.lines[i%trace.count];
                float f=Mathf.Repeat(t*(.06f+i*.004f)+i*.387f,1);
                mote.transform.position=Vector2.Lerp(V(line.a),V(line.b),f)+new Vector2(Mathf.Cos(t+i),Mathf.Sin(t+i*2))*.38f;
                Alpha(mote,.65f*Mathf.Sin(Mathf.PI*f)*line.intensity);
            }
        }
    }
}
