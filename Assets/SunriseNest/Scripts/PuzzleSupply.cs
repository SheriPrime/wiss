using UnityEngine;

namespace SunriseNest
{
    // The shelves and all pieces are authored in the scene. Nothing is spawned.
    public sealed class PuzzleSupply
    {
        readonly RoundLayout layout;
        readonly Vector2[] shelf;
        readonly Transform[] pieces;
        readonly Camera camera;
        readonly Transform cat;
        readonly int mirrors;
        Board board;
        int selected=-1,last=-1;
        bool keyboard;
        Vector2 original,offset;
        float angle;
        public Vector2 Shelf(int index)=>shelf[index];
        public bool Holding=>selected>=0;
        public bool Invalid {get;private set;}
        public bool Turning=>Holding&&selected<mirrors;

        public PuzzleSupply(RoundLayout layout,Camera camera,Transform cat)
        {
            this.layout=layout;
            this.camera=camera;
            this.cat=cat;
            mirrors=layout.mirrors.Length;
            pieces=new Transform[mirrors+layout.jars.Length];
            shelf=new Vector2[pieces.Length];
            for(int i=0;i<pieces.Length;i++)
            {
                pieces[i]=i<mirrors?layout.mirrors[i].transform:layout.jars[i-mirrors];
                shelf[i]=pieces[i].position;
            }
        }
        public void Reset()
        {
            selected=last=-1;
            Invalid=false;
            for(int i=0;i<pieces.Length;i++)
            {
                pieces[i].position=shelf[i];
                pieces[i].GetComponent<Collider2D>().enabled=false;
            }
        }
        public void Bind(Board b)=>board=b;
        public int Pick(Vector2 p)
        {
            int best=-1;
            float distance=1.1f;
            for(int i=0;i<pieces.Length;i++)
            {
                float d=Vector2.Distance(p,pieces[i].position);
                if(d<distance){best=i;distance=d;}
            }
            return best;
        }
        public void Take(int index,bool keys)
        {
            selected=last=index;
            keyboard=keys;
            original=pieces[index].position;
            if(Turning)angle=board.angles[index];
            pieces[index].GetComponent<Collider2D>().enabled=false;
            if(keys)Move(original.y>board.max.y?(Vector2)cat.position+Vector2.right*1.5f:original);
        }
        bool Fits(Vector2 p)
        {
            if(Mathf.Abs(p.x)>13.4f||p.y< -6.7f||p.y>1.65f)return false;
            if(!Turning&&Vector2.Distance(p,cat.position)<1.15f)return false;
            for(int i=0;i<pieces.Length;i++)
                if(i!=selected&&Vector2.Distance(p,pieces[i].position)<1.55f)return false;
            foreach(var n in layout.nests)
                if(Vector2.Distance(p,n.target.position)<1.65f)return false;
            foreach(var b in layout.blockers)
                if(Vector2.Distance(p,b.ClosestPoint(p))<.8f)return false;
            return true;
        }
        void Position(Vector2 p)
        {
            pieces[selected].position=p;
            var v=new Vec2(p.x,p.y);
            if(Turning)board.mirrors[selected]=v;
            else board.jars[selected-mirrors]=v;
        }
        public void Move(Vector2 p)
        {
            Position(p);
            Invalid=!Fits(p);
        }
        public void Drop(bool cancel=false)
        {
            if(!Holding)return;
            if(cancel||Invalid)
            {
                Position(original);
                if(Turning)board.angles[selected]=angle;
            }
            pieces[selected].GetComponent<Collider2D>().enabled=pieces[selected].position.y<board.max.y;
            selected=-1;
            Invalid=false;
        }
        public void Turn(int index,int steps) => board.angles[index]=(board.angles[index]+360+steps*15)%360;

        public void Nudge(Vector2 dir,float dt,bool fine)
        {
            Vector2 p=(Vector2)pieces[selected].position+dir*dt*(fine?1:6);
            Move(new Vector2(Mathf.Clamp(p.x,-13.4f,13.4f),Mathf.Clamp(p.y,-6.7f,1.65f)));
        }

        public bool Handle()
        {
            Vector2 cursor=camera.ScreenToWorldPoint(Input.mousePosition);
            if(Input.GetKeyDown(KeyCode.Tab))
            {
                Drop(true);
                Take((last+1)%pieces.Length,true);
            }
            if(!Holding)
            {
                int hit=Pick(cursor);
                if(hit<0)return false;
                if(Input.GetMouseButtonDown(1)&&hit<mirrors)
                {
                    Turn(hit,-1);
                    return true;
                }
                if(!Input.GetMouseButtonDown(0))return false;
                Take(hit,false);
                offset=original-cursor;
            }
            if(Input.GetKeyDown(KeyCode.Escape)){Drop(true);return true;}
            if(Turning)
            {
                Turn(selected,Input.GetKeyDown(KeyCode.Q)?1:Input.GetKeyDown(KeyCode.E)||Input.GetMouseButtonDown(1)?-1:0);
            }
            if(keyboard)
            {
                Vector2 dir=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
                Nudge(dir,Time.deltaTime,Input.GetKey(KeyCode.LeftShift));
                if(Input.GetKeyDown(KeyCode.Return)&&!Invalid)Drop();
            }
            else
            {
                Move(cursor+offset);
                if(!Input.GetMouseButton(0))Drop();
            }
            return true;
        }
        public void Highlight()
        {
            if(!Holding)return;
            if(Turning)layout.mirrors[selected].outline.enabled=true;
            else layout.glints[selected-mirrors].enabled=true;
        }
    }
}
