using System.Collections.Generic;
using UnityEngine;
using static global::BirthdayFinale.Beat;
using static global::BirthdayFinale.Spot;

namespace BirthdayFinale
{
    public sealed partial class FinaleDirector
    {
        // The two illustrated sets share a 352 x 192 composition, measured from the
        // upper left. The physical home (including all colliders) stays untouched.
        const int FrameWidth = 352, FrameHeight = 192;
        readonly List<SpriteRenderer> pool = new();
        int used;
        float T => Mathf.Clamp01(elapsed / length);
        float FrameScale => Mathf.Min(Screen.width / (float)FrameWidth, Screen.height / (float)FrameHeight);
        static Vector2 V(float x, float y) => new(x,y);
        static float Ease(float t) => Mathf.SmoothStep(0,1,t);
        static float During(float t,float start,float end) => Ease((t-start)/(end-start));
        static float Jump(float t) => t<=0 || t>=1 ? 0 : 4*t*(1-t);
        static Vector2 Move(Vector2 a,Vector2 b,float t) => Vector2.Lerp(a,b,Ease(t));
        Vector2 At(Spot spot) => markers.frame[(int)spot];

        // Reserve a strip well outside the playable room. All art uses the same
        // fixed camera, including the door reveal and the captured keepsake.
        const float Origin = 1024;
        SpriteRenderer Place(Sprite sprite,Vector2 p,float width,float opacity=1,bool mirror=false)
        {
            if (used==pool.Count)
            {
                var child = new GameObject("Illustration");
                child.transform.SetParent(stage.transform);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sortingLayerID = opening.player.sortingLayerID;
                renderer.sortingOrder = 100+used;
                pool.Add(renderer);
            }
            var r=pool[used++];
            r.enabled=true;
            r.sprite=sprite;
            r.flipX=mirror;
            r.color=new Color(1,1,1,opacity);
            // Snap to display pixels, not whole tiles. This keeps outlines stable
            // while walking at fractional Game view scale.
            float scale=FrameScale;
            r.transform.position=new Vector3(Origin+Mathf.Round((p.x-176)*scale)/(16*scale),
                Mathf.Round((96-p.y)*scale)/(16*scale),0);
            r.transform.localScale=Vector3.one*(width/(sprite.bounds.size.x*16));
            return r;
        }

        SpriteRenderer Art(string key,Vector2 p,float width,float opacity=1,bool mirror=false) =>
            Place(script.Get(key),p,width,opacity,mirror);

        void Shadow(Vector2 p,float width) => Art("Shade",p,width,.32f);
        void Light(Vector2 p,float width,float amount,bool cool=false)
        {
            var glow=Art("Glow",p,width);
            var tint=cool ? new Color(.35f,1,1) : new Color(1,.81f,.52f);
            tint.a=amount*(reduced?.38f:1);
            glow.color=tint;
        }

        void DrawStage()
        {
            used=0;
            Room.transform.position=new Vector3(Origin,0,originalCamera.z);
            Room.orthographicSize=Mathf.Max(6,11/Room.aspect);
            if(Current>=A7 && Current<=B1) Porch();
            else Kitchen();
            Art("Patina",V(176,96),352);
            for(int i=used;i<pool.Count;i++) pool[i].enabled=false;
        }

        void Porch()
        {
            Art("Porch",V(176,96),352);
            float reveal=Current==A7 ? During(T,.14f,.93f) : 1;
            // Swing the two leaves out of the sight line, without moving the guests.
            Guest(1,V(90,101),false,0,Current==A8?Jump(elapsed/.5f)*6:0);
            Guest(2,V(133,94),false,0,0);
            Guest(3,V(182,92),false,0,0);
            float duck=Current==B1 ? Jump((T-.4f)/.55f) : 0;
            Cow(V(252,94+duck*5),false,duck);
            float width=124*(1-reveal);
            if(width>.5f)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var door=Art("Shutter",V(176+side*(124-width/2),64),128,1,side>0);
                    door.transform.localScale=V(width/128,1);
                }
            }
            Light(V(29,53),64,.46f);
            Light(V(328,53),64,.46f);
            var p=At(DOORSTEP);
            float hop=Current==A8?Jump((elapsed-2.55f)/.57f)*9:0;
            Shadow(p+V(0,14),32);
            Cat(p-V(0,hop),1);
            if(Current==A8 && T>.51f)
                Art("Heart",p+V(15,-21-5*T),11,Jump((T-.51f)/.49f));
        }

        void Kitchen()
        {
            bool later=Current==G;
            bool party=Current>=B2 && !later;
            float candles=Current==D1 ? During(T,.16f,.94f) :
                Current==D2 || Current==D3 ? 1 : Current==D4 ? 1-During(T,.28f,.86f) : 0;
            float hush=Current==C4 ? During(T,.04f,.38f)*(1-During(T,.74f,1)) : 0;
            float shade=1-(reduced?.1f:.32f)*Mathf.Max(candles,hush);
            var set=Art(later?"Evening":"Supper",V(176,96),352);
            set.color=new Color(shade,shade,shade);
            Light(V(104,33),58,.36f);
            Light(V(229,33),58,.36f);
            Light(V(46,70),58,.38f+.035f*Mathf.Sin(clock*3));
            if(shot.bunting)
            {
                float down=Current==E1 ? During(T,0,.48f):1;
                Art("Streamers",V(176,16-27*(1-down)),352);
            }
            var table=At(TABLE);
            Shadow(table+V(0,19),136);
            float pull=Current==B4 ? During(T,0,.33f) : Current==B5 ? 1-During(T,.45f,1) : 0;
            Chair(At(CHAIR_N)+V(13,3)*pull);
            Chair(At(CHAIR_W));
            Chair(At(CHAIR_E));
            Vector2 cat=KittenPosition();
            if(party)
            {
                Company();
                Kitten(cat);
            }
            Art("Feast",table,128);
            Chair(At(CHAIR_S));
            if(later)
            {
                Evening();
                return;
            }

            if(Current>=A3) Dessert(candles);
            if(party && Current>=C1) Presents();
            if(party) SeatedVillager();
            else Kitten(cat);
            if(Current>=C1) Chick(cat);
            if(shot.fireflies) Fireflies();
            if(shot.confetti) Confetti();
        }

        void Chair(Vector2 p)
        {
            Shadow(p+V(0,17),31);
            Art("Seat",p,28);
        }

        Vector2 KittenPosition()
        {
            var stove=At(FURNACE);
            var seat=At(CHAIR_N);
            var waiting=At(CHAIR_S)+V(-34,3);
            var offer=seat+V(20,1);
            switch(Current)
            {
                case A1:return stove;
                case A2:
                    var turn=V(stove.x,waiting.y);
                    return T<.32f?Move(stove,turn,T/.32f):Move(turn,waiting,(T-.32f)/.68f);
                case A6:
                    var bend=waiting+V(-3,5);
                    return T<.28f ? Move(waiting,bend,T/.28f) : Move(bend,At(DOOR),(T-.28f)/.72f);
                case B2:case B3:return offer;
                case B4:return offer+V(13,3)*During(T,0,.33f);
                case B5:return Move(offer+V(13,3),seat+V(13,3),T/.48f)+V(-13,-3)*During(T,.45f,1);
                default:return Current<B2 ? waiting:seat;
            }
        }

        void Cat(Vector2 p,int direction,int walkFrame=0)
        {
            var sprite=opening.steps[direction*4+walkFrame];
            if(Current==A1 && shot.catPose) sprite=shot.catPose;
            if(Current==A5 && T>.31f) sprite=script.Get("CatRight");
            if(Current==B4 && T>=.35f) sprite=script.Get("CatRight");
            Place(sprite,p,84);
        }

        void Kitten(Vector2 p)
        {
            bool sit=Current>B5 || Current==B5 && T>.48f;
            bool walking=Current==A2 || Current==A6 || Current==B5 && T<.48f;
            int row=Current==A2 && T>.32f ? 3 : Current==B5 && walking || Current==B4 && T<.35f ? 2 :
                Current==A3 && T<.76f ? 1 : Current==A6 && T>=.28f && T<.8f ? 3 : 0;
            float hop=Current switch
            {
                A5=>3*Jump((T-.1f)*5),
                B5=>8*Jump((T-.18f)/.37f),
                C4=>5*Jump((T-.77f)*8),
                E6=>10*Jump((elapsed-.32f)/.63f),
                _=>0
            };
            if(!sit) Shadow(p+V(0,14),26);
            var body=p-V(0,hop);
            if(sit) Place(CatReaction(),body,84);
            else Cat(body,row,walking?(int)(clock*8)%4:0);
            if(Current<A3) Art("Cake0",p+V(14,4),23);
            if(Current==A5) Art("Star",p+V(-14,-16),8,Jump(T));
            if(Current==D5)
            {
                float cut=Mathf.Sin(T*5*Mathf.PI);
                Art("Knife",p+V(11,21+cut*3),16,During(T,0,.08f)*(1-During(T,.88f,1)));
            }
            if(Current==D6) Art("Fork",p+V(-12,8-6*Jump(T)),15,During(T,0,.12f)*(1-During(T,.83f,1)));
            if(Current==C4 && T>.65f) Art("Heart",p+V(15,-10-12*(T-.65f)),10,Jump((T-.65f)/.35f));
        }

        // Timed syllable keys, with little rests between phrases. Holding
        // a gesture for the end of a line leaves time for a reaction.
        float LineAge => elapsed % (length/Mathf.Max(1,shot.lines.Length));
        bool Speaking(Who who)
        {
            if(line==null || (line.speaker!=who && line.speaker!=Who.All)) return false;
            if(who==Who.Cat && !line.bubble) return false;
            float t=LineAge;
            return t<Mathf.Min(1.8f,line.text.Length*.065f) &&
                (t<.16f || t>.29f && t<.54f || t>.76f && t<.94f || t>1.19f && t<1.46f);
        }

        Sprite CatReaction()
        {
            if(shot.catPose && T>=shot.poseStart) return shot.catPose;
            if(Speaking(Who.Cat)) return script.Get("CatTalk");
            if(Current==F3 || Current==F2 && T>.45f || Current==C1 && T>.69f) return script.Get("CatSmile");
            if(clock%4.6f<.14f) return script.Get("CatClose");
            if(Current==C1 && T>.25f && T<.42f || Current==C2 && T>.33f && T<.52f) return script.Get("CatReach");
            if(line!=null)
            {
                if(line.speaker==Who.Hen) return script.Get("CatLeft");
                if(line.speaker==Who.Forager || line.speaker==Who.Cow) return script.Get("CatRight");
            }
            return script.Get("CatSit");
        }

        void Company()
        {
            // Independent aisles. Start each turn on a planted foot and finish
            // the last step before the seated pose takes over.
            float walk=Current==B2 ? During(T,.06f,.97f) : 1;
            float sit=Current==B3 ? During(T,.16f,.8f) : Current>B3 ? 1 : 0;
            float offer=Current==B4 ? Jump(T) : 0;
            float nod=Current==B4 ? Jump((T-.16f)/.58f) : Current==C4 ? Jump(T*1.65f) :
                Current==D4 ? Jump((T-.12f)/.47f) : 0;
            Cow(At(COW_SPOT)+V(13*(1-walk)-3*offer,5*(1-walk)+2*nod),walk<1,nod);
            for(int i=1;i<=2;i++)
            {
                var seat=At(i==1?CHAIR_W:CHAIR_E);
                Vector2 approach=i==1?V(-37,19):V(19,30);
                var p=seat+approach*(1-walk)+V(0,i==1?-3:-5)*(1-sit);
                float hop=0;
                if(i==1)
                {
                    if(Current==B3) hop=9*Jump((T-.08f)/.62f);
                    if(Current==C0 || Current==E1) hop=5*Jump((T-.14f)/.35f);
                    if(Current==F1) hop=6*Jump((T-.12f)*4)+4*Jump((T-.39f)*4);
                }
                Guest(i,p,walk<1,i==2?2:3,hop);
                if(Current==F1 && i>1)
                {
                    var hand=p+V(-14,5-4*Jump((T-.04f)/.56f));
                    Art("Cup",hand,14,During(T,0,.1f)*(1-During(T,.62f,.8f)));
                }
            }
        }

        // He approaches from below the table and keeps looking up at the cake.
        // Draw him after the table so the near edge stays behind his shoulders.
        void SeatedVillager()
        {
            var seat=At(CHAIR_S)+V(0,2);
            float approach=Current==B2 ? During(T,.06f,.97f) : 1;
            float settle=Current==B3 ? During(T,.16f,.8f) : Current>B3 ? 1 : 0;
            var p=seat+V(-39,5)*(1-approach)-V(0,3)*(1-settle);
            Shadow(p+V(0,16),27);
            if(approach<1)
            {
                var steps=script.poses[2].side;
                Place(steps[(int)(clock*9)%steps.Length],p,36);
            }
            else
            {
                bool reach=Current==C3 && T>.14f && T<.53f || Current==D1 || Current==F1 && T<.78f;
                bool cheer=Current==E6 && T>.12f && T<.8f;
                p.y-=Speaking(Who.Villager)?1:0;
                Art(cheer?"KeeperBackCheer":reach?"KeeperBackOffer":"KeeperBack",p,43);
            }
            Art("HatGold",p+V(0,-17),12);
            if(Current==F1)
                Art("Cup",p+V(15,-3-3*Jump((T-.04f)/.56f)),14,During(T,0,.1f)*(1-During(T,.62f,.8f)));
        }

        void Guest(int id,Vector2 p,bool walk,int face,float hop)
        {
            var poses=script.poses[id-1];
            bool hen=id==1;
            float top=hen?12:id==2?16:19;
            Shadow(p+V(0,top-1),hen?23:30);
            p.y-=hop;
            if(walk) Place(poses.side[(int)(clock*9)%poses.side.Length],p,hen?36:40,1,face==2);
            else
            {
                bool handing=Current==(Beat)((int)C0+id) && T>.15f && T<.52f ||
                    Current==F1 && id>1 && T<.75f;
                bool happy=Current==F3 || Current==E6 && T>.24f || Current==F1 && T>.46f;
                string pose=handing ? "Offer" :
                    happy ? "Laugh" : Speaking((Who)id) ? "Speak" :
                    (clock+id*1.37f)%4.35f<.17f ? "Blink" : "Rest";
                Art((hen?"Hen":id==2?"Scout":"Keeper")+pose,p,hen?24:48);
            }
            if(hen && hop>1) Art("Wing",p+V(-8,-2),13);
            if(id==2 && Current==C2 && T>.6f)
            {
                float a=Jump((T-.6f)/.4f)*.85f;
                Art("Blush",p+V(-5,0),5,a);
                Art("Blush",p+V(5,0),5,a);
            }
            // The forager wears a broad field hat of his own.
            if(id!=2) Art(hen?"Hat":"HatGold",p+V(hen?3:0,-top-4),14);
        }

        void Cow(Vector2 p,bool walk,float nod)
        {
            Shadow(p+V(0,17),66);
            var sprite=walk ? script.cow[(int)(clock*8)%4] :
                Speaking(Who.Cow) ? script.Get("Moo") :
                clock%5<.22f || nod>.8f || Current==F3 ? script.Get("Blink") : script.cow[0];
            Place(sprite,p,76,1,true);
            Art("HatMint",p+V(-20,-21),15);
            Art("Bell",p+V(-14,6),9);
            if(Current==C4 && T<shot.handoffStart)
                Art("Bottle",p+V(-14,15),12,During(T,0,.1f));
        }

        void Dessert(float light)
        {
            Vector2 p=At(CAKE_SPOT);
            if(Current==A3)
            {
                float t=During(T,0,.55f);
                p=Vector2.Lerp(KittenPosition()+V(14,4),p,t)-V(0,8*Jump(t));
            }
            int cuts=Current<D5?0:Current==D5?Mathf.FloorToInt(T*5.6f):5;
            Shadow(p+V(0,11),34);
            Art("Cake"+cuts,p,Current==A3?Mathf.Lerp(23,32,During(T,0,.55f)):32);
            if(Current==A3) Art("Star",p+V(14,-11),9,Jump((T-.48f)*2));
            if(Current<=D4)
            {
                float visibility=Current==A3?During(T,.55f,.8f):1;
                if(light>0) Light(p-V(0,14),84,.35f*light);
                for(int i=0;i<4;i++)
                {
                    Vector2 wick=p+V(i*5-7.5f,-11-(i%2)*2);
                    Art("Candle",wick,11,visibility);
                    wick.y-=5;
                    if(Current==D1 && T>=.18f+i*.17f || Current==D2 || Current==D3 || Current==D4 && T<.3f+i*.025f)
                    {
                        Art("Flame"+((int)(clock*4)+i)%3,wick,10);
                        Light(wick,22,.4f);
                    }
                    if(Current==D4)
                    {
                        float smoke=(T-.3f-i*.025f)*2;
                        if(smoke>0 && smoke<1)
                        {
                            var pos=wick-V(-3*smoke,19*smoke);
                            Art(smoke<.67f?"Wisp"+(int)(smoke*5):"Star",pos,9,Jump(smoke));
                        }
                    }
                }
                if(Current==D1)
                {
                    float t=During(T,.08f,.8f);
                    Art("Match",p+V(-10+t*21,-16),14,Jump(T));
                }
                if(Current==D3)
                {
                    var star=p+V(15+15*Ease(T),-20-39*Ease(T));
                    Art("Star",star,7,Jump(T));
                    Light(star,19,.44f*Jump(T));
                }
            }
            else
            {
                for(int i=0;i<4;i++)
                {
                    float serve=Current==D5?During(T,.1f+.2f*i,.34f+.2f*i):1;
                    if(serve<=0) continue;
                    var end=i switch {0=>V(-43,3),1=>V(38,4),2=>V(-22,-5),_=>V(56,10)};
                    var pos=p+end*serve;
                    Art("Plate",pos,19,serve);
                    Art("Slice",pos,15,serve);
                    Art(i==3?"Wheat":"Fork",pos+V(6,-1),10,serve);
                }
            }
        }

        void Presents()
        {
            for(int i=0;i<4;i++)
            {
                Beat gift=(Beat)((int)C1+i);
                if(Current<gift) break;
                var data=script.shots[(int)gift];
                var end=i switch {0=>V(113,100),1=>V(212,97),2=>V(202,78),_=>V(221,109)};
                var start=i switch {0=>V(99,94),1=>V(224,100),2=>V(205,117),_=>At(COW_SPOT)+V(-14,17)};
                // The conversation moves on only after the gift has come to rest.
                float t=Current==gift?During(T,data.handoffStart,data.handoffStart+.23f):1;
                float alpha=Current==gift && i!=3 ? During(T,data.handoffStart-.08f,data.handoffStart) : 1;
                if(Current==D1) alpha=1-During(T,0,.38f);
                if(Current>D1 || Current==C4 && i==3 && T<data.handoffStart || alpha<=0) continue;
                var p=Vector2.Lerp(start,end,t)-V(0,Jump(t)*(i==2?5:i==3?-12:3));
                if(i==2)
                {
                    // Small feet brace the sign on the far edge of the cloth.
                    Art("Stand",p+V(0,8),42,alpha*t);
                }
                if(i==1 || i==3) Light(p,34,.54f*alpha,i==1);
                if(i==1) Art("Lantern"+(int)(clock*2%3),p,17,alpha);
                else Place(data.giftProp,p,i==2?48:i==3?13:16,alpha);
                if(i==2) Art("Seeds",p+V(26,3),11,alpha*t);
                if(Current==gift) Art("Star",p+V(8,-9),7,Jump((T-data.handoffStart-.18f)*5));
            }
        }

        void Chick(Vector2 cat)
        {
            if(Current==C1 && T<.48f) return;
            var p=V(127,94);
            if(Current==C1)
            {
                float t=Mathf.Clamp01((T-.48f)*6);
                p=Move(V(113,98),p,t)-V(0,12*Jump(t));
            }
            if(Current>=D5) p.y+=2*Jump((clock%1.6f)*2);
            if(Current>=F1)
            {
                float t=Current==F1?Mathf.Clamp01((T-.36f)/.26f):1;
                p=Move(p,cat-V(0,18),t)-V(0,20*Jump(t));
            }
            Art("Sunny"+(int)(clock*4%4),p,12);
        }

        void Fireflies()
        {
            float rise=Current==C4?During(T,.36f,.87f):1;
            for(int i=0;i<(reduced?3:16);i++)
            {
                float phase=i*2.4f+clock*.59f;
                var rest=V(58+i*83%231,33+i*41%78);
                if(!reduced) rest+=V(9*Mathf.Sin(phase),6*Mathf.Cos(phase));
                var p=Vector2.Lerp(V(221,107),rest,During(rise,i*.018f,1));
                float alpha=rise*(.68f+.22f*Mathf.Sin(phase*2));
                Light(p,13,alpha*.36f);
                Place(script.firefly,p,5,alpha);
            }
        }

        void Confetti()
        {
            float age=Current==E6 ? elapsed : Current==F1 ? elapsed+script.shots[(int)E6].seconds : 20;
            if(age>10) return;
            for(int i=0;i<(reduced?9:48);i++)
            {
                float t=(age-i*.064f)/(3.6f+i%6*.55f);
                if(t<0 || t>1) continue;
                float drift=6*Mathf.Sin(5*t+i);
                Art("Confetti"+i%3,V(44+i*67%260+drift,148*t),8,1-During(t,.74f,1));
            }
        }

        void Evening()
        {
            var photoAt=At(PHOTO_SPOT);
            if(photoSprite)
            {
                Art("Frame",photoAt,44);
                Place(photoSprite,photoAt,38);
            }
            Art("Sign",V(298,13),44);
            Light(At(SHELF),40,.46f,true);
            Art("Lantern0",At(SHELF),16);
            Art("Seeds",V(121,104),13);
            Art("Bottle",At(TABLE),17);
            Place(script.firefly,At(TABLE)+V(10*Mathf.Sin(elapsed),-14+3*Mathf.Cos(elapsed)),6);
            Art("CatSit",At(CHAIR_N),84);
            float t=elapsed*.64f;
            float x=203+Mathf.Cos(t)*16;
            Shadow(V(x,144),13);
            Art("Sunny"+(int)(clock*5%4),V(x,139-3*Jump(elapsed*1.7f%1)),12,1,Mathf.Sin(t)>0);
        }
    }
}
