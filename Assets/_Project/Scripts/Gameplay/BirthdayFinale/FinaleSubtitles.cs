using UnityEngine;
using static global::BirthdayFinale.Beat;

namespace BirthdayFinale
{
    public sealed partial class FinaleDirector
    {
        Texture2D photo;
        Sprite photoSprite;
        GUIStyle label;
        static readonly Color Ink = new(.145f,.092f,.133f), Cream = new(1,.97f,.86f), Gold = new(.97f,.76f,.43f);
        static readonly Color Cocoa = new(.25f,.14f,.15f);
        static readonly Color[] Colors = {Cream,new(1,.61f,.62f),new(.68f,.86f,.65f),Gold,new(.98f,.89f,.71f),Gold,Cream};
        static float W => Screen.width;
        static float H => Screen.height;
        float Unit => FrameHeight*FrameScale;

        Rect Box(float x,float y,float width,float height) =>
            new(W/2+(x-176)*FrameScale,H/2+(y-96)*FrameScale,width*FrameScale,height*FrameScale);

        static void Fill(Rect area,Color color)
        {
            var old=GUI.color;
            GUI.color=color*old;
            GUI.DrawTexture(area,Texture2D.whiteTexture);
            GUI.color=old;
        }

        void Text(Rect area,string value,float size,Color color,TextAnchor align=TextAnchor.MiddleCenter,bool scriptFont=false)
        {
            label ??= new GUIStyle(GUI.skin.label){wordWrap=true,padding=new RectOffset()};
            label.alignment=align;
            label.font=scriptFont ? script.lettering : GUI.skin.font;
            label.fontSize=Mathf.Max(9,Mathf.RoundToInt(FrameScale*size));
            label.normal.textColor=color;
            GUI.Label(area,value,label);
        }

        static void Icon(Sprite s,Rect box)
        {
            if(!s) return;
            var r=s.rect;
            var tex=s.texture;
            GUI.DrawTextureWithTexCoords(box,tex,new Rect(r.x/tex.width,r.y/tex.height,r.width/tex.width,r.height/tex.height));
        }

        void Panel(float x,float y,float w,float h,Color color)
        {
            Fill(Box(x+2,y,w-4,h),color);
            Fill(Box(x+1,y+1,w-2,h-2),color);
            Fill(Box(x,y+2,w,h-4),color);
        }

        void OnGUI()
        {
            if(!Playing) return;
            GUI.depth=-500;
            var old=GUI.color;
            GUI.color=Color.white;
            var full=new Rect(0,0,W,H);
            var frame=Box(0,0,352,192);
            if(frame.y>.01f)
            {
                Fill(new Rect(0,0,W,frame.y),Ink);
                Fill(new Rect(0,frame.yMax,W,frame.y),Ink);
            }
            if(frame.x>.01f)
            {
                Fill(new Rect(0,0,frame.x,H),Ink);
                Fill(new Rect(frame.xMax,0,frame.x,H),Ink);
            }
            if(Current<=F3 || Current==G)
            {
                Fill(Box(0,155,352,37),Ink);
                Fill(Box(0,155,352,.72f),new Color(.73f,.45f,.3f));
                Fill(Box(0,156,352,.8f),Cocoa);
            }
            if(Current<F3)
            {
                if(line!=null && line.bubble) Bubble();
                else if(line!=null) Dialogue();
                if(!string.IsNullOrEmpty(sound.Caption) && line==null)
                    Text(Box(6,158,340,30),sound.Caption,large?9:7.5f,Gold);
                else if(!string.IsNullOrEmpty(sound.Caption) && Current!=E6)
                {
                    Panel(7,6,79,14,Cocoa);
                    Text(Box(8,6,77,14),sound.Caption,large?6.7f:5.9f,Cream);
                }
                if(shot.icon && elapsed>length-2) GiftCard();
                // Fade away control hints after the establishing shot. Holding
                // Escape always makes the ring visible again.
                if(clock<5 || held>0)
                {
                    GUI.color=new Color(1,1,1,held>0?1:1-During(clock,3.6f,5));
                    Panel(242,5,104,13,Cocoa);
                    Text(Box(244,5,88,13),"Tab  Options     Hold Esc  Skip",5.3f,Cream);
                    for(int i=0;i<24;i++)
                    {
                        float a=i*Mathf.PI/12;
                        Fill(Box(338+3.4f*Mathf.Sin(a),11-3.4f*Mathf.Cos(a),1,1),held*24>i?Gold:Color.gray);
                    }
                    GUI.color=Color.white;
                }
            }
            if(Current==F3) Photo(full);
            if(Current==F4)
            {
                Fill(full,Ink);
                GUI.color=new Color(1,1,1,During(T,0,.23f)*(1-During(T,.76f,1)));
                Icon(script.Get("Heart"),Box(170,41,12,12));
                Text(Box(5,49,342,60),"Wiss",49,Gold,TextAnchor.MiddleCenter,true);
                Text(Box(5,104,342,18),"A Recipe for Friends",11,Cream);
                Text(Box(5,140,342,14),"The End",7.5f,Gold);
                GUI.color=Color.white;
            }
            if(Current==G)
            {
                Fill(full,new Color(Ink.r,Ink.g,Ink.b,1-During(elapsed,1.4f,2.5f)));
                if(elapsed<2) Text(Box(0,75,352,42),"Later that evening...",12,Cream);
                if(elapsed>=2.5f) Text(Box(3,158,346,31),"Home sweet home.",large?10:8.4f,Cream);
                Fill(full,new Color(0,0,0,During(T,.84f,1)));
            }
            float fade=Current switch
            {
                A1=>1-During(elapsed,.05f,.7f),
                A6 or B1 or F3=>1-During(length-elapsed,.02f,.58f),
                A7 or B2=>1-During(elapsed,0,.52f),
                _=>0
            };
            if(fade>0) Fill(full,new Color(Ink.r,Ink.g,Ink.b,fade));
            if(options || failed) Options(full);
            GUI.color=old;
        }

        void Dialogue()
        {
            int id=(int)line.speaker;
            if(id==0)
            {
                Icon(script.Get("Star"),Box(12,170,7,7));
                Icon(script.Get("Star"),Box(333,170,7,7));
                Text(Box(23,158,306,31),line.text,large?10.3f:8.5f,Cream);
                return;
            }
            bool portrait=id<script.portraits.Length && script.portraits[id];
            if(portrait)
            {
                Panel(19,160,28,28,Cocoa);
                if(line.speaker==Who.Hen)
                {
                    // Match the same body, hat and proportions as the porch sprite.
                    Icon(script.portraits[id],Box(24,168,18,18));
                    Icon(script.Get("Hat"),Box(30,160,10.5f,10.5f));
                }
                else Icon(script.portraits[id],Box(20,161,26,26));
            }
            float left=portrait?55:25;
            Text(Box(left,157,276,11),line.speaker.ToString(),large?7.6f:6.6f,Colors[id],TextAnchor.MiddleLeft);
            Text(Box(left,166,338-left,23),line.text,large?9.3f:8.2f,Cream,TextAnchor.MiddleLeft);
        }

        void Bubble()
        {
            int id=(int)line.speaker;
            float anchor=line.speaker switch
            {
                Who.Hen=>At(Spot.CHAIR_W).x,
                Who.Villager=>At(Spot.CHAIR_S).x,
                Who.Forager=>At(Spot.CHAIR_E).x,
                Who.Cow=>At(Spot.COW_SPOT).x-20,
                _=>At(Spot.CHAIR_N).x
            };
            float w=Mathf.Clamp(line.text.Length*(large?5.1f:4.4f)+22,72,162);
            bool near=line.speaker==Who.Villager;
            float x=near?anchor+19:Mathf.Clamp(anchor-w/2,6,346-w);
            float y=near?119:id==0 || id==6?8:27;
            float h=large?29:25;
            Panel(x-1,y-1,w+2,h+3,Ink);
            Panel(x,y,w,h,Cream);
            if(near)
            {
                for(int i=0;i<7;i++) Fill(Box(x-7+i,y+h/2-i*.55f,1.2f,1+i*1.2f),Cream);
            }
            else if(id!=6)
            {
                for(int i=0;i<7;i++) Fill(Box(anchor-6+i,y+h+i,12-i*1.6f,1.15f),Cream);
            }
            Text(Box(x+3,y,w-6,h),line.text,large?9.1f:8,Ink);
            Text(Box(0,159,352,13),line.speaker.ToString(),7,Colors[id]);
            Text(Box(0,172,352,13),Current==E6?"*cheers*":"*a birthday tune plays*",6.5f,Cream);
        }

        void GiftCard()
        {
            float a=During(elapsed,length-2,length-1.7f)*(1-During(elapsed,length-.28f,length));
            GUI.color=new Color(1,1,1,a);
            Panel(9,7,126,23,Ink);
            Panel(10,8,124,20,Cream);
            float h=16*shot.icon.rect.height/shot.icon.rect.width;
            Icon(shot.icon,Box(13,18-h/2,16,h));
            Text(Box(31,8,100,20),shot.gift,large?7:6.4f,Cocoa);
            GUI.color=Color.white;
        }

        void LateUpdate()
        {
            if(!Playing || Current!=F3 || paused || photo || elapsed<.72f) return;
            // Exact 3x print from the isolated room, independent of screen aspect
            // and overlays. Only the bottom dialogue gutter is cropped out.
            var previous=RenderTexture.active;
            var target=Room.targetTexture;
            float size=Room.orthographicSize;
            var rt=RenderTexture.GetTemporary(1056,576,24);
            try
            {
                Room.targetTexture=rt;
                Room.orthographicSize=6;
                Room.Render();
                RenderTexture.active=rt;
                photo=new Texture2D(1020,459,TextureFormat.RGB24,false);
                photo.ReadPixels(new Rect(18,114,1020,459),0,0);
                photo.Apply();
                photoSprite=Sprite.Create(photo,new Rect(0,0,1020,459),Vector2.one*.5f,16);
            }
            finally
            {
                Room.orthographicSize=size;
                Room.targetTexture=target;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(rt);
            }
        }

        void Photo(Rect full)
        {
            if(!photo) return;
            float t=During(elapsed,.72f,1.85f);
            float settle=During(elapsed,2.85f,4.45f);
            Fill(full,new Color(Ink.r,Ink.g,Ink.b,During(elapsed,.72f,1.07f)*(1-During(settle,.74f,1))));
            Vector2 p=Vector2.Lerp(V(176,Mathf.Lerp(77.5f,86,t)),At(Spot.PHOTO_SPOT),settle);
            float w=Mathf.Lerp(Mathf.Lerp(340,229,t),39,settle);
            float h=w*photo.height/photo.width;
            GUI.color=new Color(1,1,1,During(elapsed,.72f,1));
            Fill(Box(p.x-w*.526f,p.y-h*.55f,w*1.052f,h*1.25f),Cream);
            GUI.color=Color.white;
            GUI.DrawTexture(Box(p.x-w/2,p.y-h/2,w,h),photo);
            if(settle<.68f && t>.24f) Text(Box(p.x-w/2,p.y+h*.5f,w,h*.19f),"Happy Birthday!",w*.064f,Ink,TextAnchor.MiddleCenter,true);
            Fill(full,new Color(1,.97f,.89f,(reduced?.08f:.3f)*(1-During(elapsed,.72f,1.12f))));
        }

        void Options(Rect full)
        {
            Fill(full,new Color(.1f,.06f,.13f,.94f));
            Text(new Rect(0,H*.14f,W,H*.14f),failed?"Could not save. Check available space.":"Birthday intermission",.045f,Cream);
            var style=new GUIStyle(GUI.skin.button){fontSize=(int)(Unit*.034f)};
            bool Button(int n,string text)=>GUI.Button(new Rect(W*.23f,H*(.31f+n*.11f),W*.54f,H*.09f),text,style);
            void Toggle(int n,string key,string name,ref bool value)
            {
                if(!Button(n,name+(value?"   On":"   Off")))return;
                value=!value;
                if(!BirthdayFinale.Preview) PlayerPrefs.SetInt("Finale."+key,value?1:0);
            }
            if(failed)
            {
                if(Button(1,"Retry save") && BirthdayFinale.Complete())
                {
                    failed=false;
                    if(Current<F3) Enter((int)F3);
                }
                return;
            }
            Toggle(0,"reduce","Reduce confetti and glow",ref reduced);
            Toggle(1,"large","Larger text",ref large);
            Toggle(2,"slow","Longer dialogue pauses",ref slow);
            Text(new Rect(0,H*.77f,W,H*.09f),"Space / Enter   Next line      •      Hold Esc   Skip",.027f,Cream);
            if(Button(3,"Resume")) options=false;
        }
    }
}
