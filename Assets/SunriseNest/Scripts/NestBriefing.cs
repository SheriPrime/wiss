using System;
using Briefings;
using UnityEngine;
using UnityEngine.InputSystem;
using Object=UnityEngine.Object;

namespace SunriseNest
{
    public sealed class NestBriefing : Briefing
    {
        readonly SunriseNestGameManager game;
        readonly RoundDefinition round;
        readonly RoundLayout layout;
        readonly bool[] visible;
        readonly bool shadow,help,practice;
        readonly PuzzleSupply supply;
        readonly Board board;
        readonly Trace trace=new Trace(2);
        readonly NestCues cues;
        readonly Camera camera;
        readonly Vector2 mirrorSpot,jarSpot,upper,lower;
        readonly float solved;
        readonly Animator animator;
        readonly float animationSpeed;
        const float Sun=-90;
        // Only the marked teaching spots snap. Live placement still uses full precision.
        const float Snap=.91f;
        int piece;
        float age,warmth,clock,hintUntil;
        bool complete,mouseDrag;
        Vector2 offset;
        string Target=>Step.target;
        bool Placement=>Target=="mirror"||Target=="jar";
        protected override bool UsesTab=>Placement||Target=="warm";
        Vector2 Goal=>piece==0?mirrorSpot:jarSpot;
        Transform Piece=>piece==0?layout.mirrors[0].transform:layout.jars[0];

        public static bool Ready(SunriseNestGameManager g)
        {
            if(!g.library || !g.library.Ready || !g.cat || !g.cat.GetComponent<Animator>())return false;
            var content=g.library.briefing;
            if(!content || content.steps?.Length!=6 || !Camera.main || !g.view || !g.hud ||
                !g.view.origin || g.view.rounds?.Length!=3 || !g.view.rounds[0])return false;
            // An unknown exercise would have no completion condition.
            var steps=content.steps;
            if(steps[0].target!="eggs" || steps[1].target!="mirror" || steps[2].target!="turn" ||
                steps[3].target!="jar" || steps[4].target!="warm" || steps[5].target!="ready" ||
                steps[5].kind!=BriefingContent.Kind.Ready)return false;
            foreach(var layout in g.view.rounds)
            {
                if(!layout || layout.mirrors==null || layout.jars==null ||
                    Array.Exists(layout.mirrors,m=>!m||!m.plate||!m.outline||!m.GetComponent<Collider2D>()) ||
                    Array.Exists(layout.jars,j=>!j||!j.GetComponent<Collider2D>()))return false;
            }
            var r=g.view.rounds[0];
            return r.nests?.Length==2 && Array.TrueForAll(r.nests,n=>n!=null&&n.target&&n.bird&&n.glow) &&
                r.mirrors.Length==1 && r.jars.Length==1 && r.glints?.Length==1 && r.glints[0] &&
                g.library.rounds[0].jars?.Length==1;
        }

        public NestBriefing(SunriseNestGameManager game,bool help,bool practice,Action finish,Action cancel)
            :base(game.library.briefing,new TutorialView((RectTransform)game.panel.overlay.transform.parent,
                game.library.shared.font,game.library.shared.card,game.library.briefing.steps.Length),
                game.Paused?"Return to pause":help?"Done":"Start warming",help,finish,cancel)
        {
            this.game=game;
            this.help=help;
            this.practice=practice;
            round=game.library.rounds[0];
            camera=Camera.main;
            var view=game.view;
            visible=Array.ConvertAll(view.rounds,r=>r.gameObject.activeSelf);
            foreach(var r in view.rounds)r.gameObject.SetActive(false);
            shadow=view.shadow.enabled;
            view.shadow.enabled=false;
            game.hud.gameObject.SetActive(false);
            animator=game.cat.GetComponent<Animator>();
            animationSpeed=animator.speed;
            animator.speed=0;

            // Even when help opens halfway through round one, start from the authored shelf.
            layout=Object.Instantiate(view.rounds[0]);
            layout.name="Practice nest";
            layout.mirrors[0].transform.position=game.FirstShelf(0);
            layout.jars[0].position=game.FirstShelf(1);
            foreach(var collider in layout.GetComponentsInChildren<Collider2D>(true))collider.enabled=false;
            layout.gameObject.SetActive(true);
            supply=new PuzzleSupply(layout,camera,game.cat.transform);
            board=layout.Layout(round,view.origin);
            supply.Bind(board);
            cues=new NestCues(View,game.library.shared.card);

            // A vertical ray hits a diagonal mirror. Leave the cat's side clear in pause help.
            mirrorSpot=new Vector2(board.window.x,-2.15f);
            float side=game.cat.transform.position.x>mirrorSpot.x?-1:1;
            solved=side>0?135:45;
            jarSpot=mirrorSpot+Vector2.right*(side*4);
            Vector2 split=jarSpot-Vector2.right*(side*board.jarRadius);
            float angle=board.splits[0]*Mathf.Deg2Rad;
            Vector2 branch=new Vector2(side*Mathf.Cos(angle),Mathf.Sin(angle))*5;
            upper=split+branch;
            lower=split+new Vector2(branch.x,-branch.y);
            Begin();
        }

        static Vec2 V(Vector2 p)=>new Vec2(p.x,p.y);
        void SetEgg(int i,Vector2 point)
        {
            layout.nests[i].target.position=point;
            board.eggs[i]=V(point);
        }
        void SetPiece(int i,Vector2 point)
        {
            if(i==0){layout.mirrors[0].transform.position=point;board.mirrors[0]=V(point);}
            else {layout.jars[0].position=point;board.jars[0]=V(point);}
        }

        const string DragHint="Drag to the gold mark.\nRelease to set it down.";
        const string KeyHint="Arrows or WASD to move.\nLEFT SHIFT slows you.\nENTER sets it down.";

        protected override void PrepareStep()
        {
            age=warmth=hintUntil=0;
            complete=mouseDrag=false;
            supply.Reset();
            piece=Target=="jar"?1:0;
            foreach(var n in layout.nests)n.hatched=n.pulse=-10;
            bool placed=Target=="turn"||Target=="jar"||Target=="warm";
            SetPiece(0,placed?mirrorSpot:supply.Shelf(0));
            SetPiece(1,Target=="warm"?jarSpot:supply.Shelf(1));
            board.angles[0]=Target=="warm"||Target=="jar"?solved:solved+15;
            SetEgg(0,Target=="turn"||Target=="jar"?new Vector2(upper.x,mirrorSpot.y):upper);
            SetEgg(1,lower);
            View.Say(Step.prompt);
            if(Target=="ready")
            {
                if(practice)View.Say("Practice visit.\nNo eggs this time.");
                else View.Reward(help?"More chicks, more eggs!":Step.prompt,
                    game.library.Egg.Icon,game.library.rewards[3],null,0);
            }
            Practice(0,null);
        }

        protected override bool CancelAction()
        {
            if(!supply.Holding)return false;
            Drop(true);
            View.Say(Step.prompt);
            return true;
        }
        void Drop(bool cancel)
        {
            supply.Drop(cancel);
            // Practice pieces are visual only. Never register them with PlayerInteraction.
            Piece.GetComponent<Collider2D>().enabled=false;
            mouseDrag=false;
        }

        void Done(string message)
        {
            complete=true;
            View.Say(message);
            Succeed();
        }
        void Hint(string message)
        {
            hintUntil=age+1.5f;
            View.Say(message);
        }

        void MovePiece(float dt,Keyboard keys)
        {
            var mouse=Mouse.current;
            Vector2 cursor=mouse==null?Vector2.zero:camera.ScreenToWorldPoint(mouse.position.ReadValue());
            if(Demonstrating)
            {
                if(age<.4f)return;
                if(!supply.Holding)supply.Take(piece,false);
                supply.Move(Vector2.Lerp(supply.Shelf(piece),Goal,Mathf.SmoothStep(0,1,age-.4f)));
                if(age<1.45f)return;
            }
            else
            {
                if(keys!=null && keys.tabKey.wasPressedThisFrame)
                {
                    if(supply.Holding)Drop(true);
                    if(Target=="warm")piece=1-piece;
                    supply.Take(piece,true);
                    mouseDrag=false;
                    hintUntil=0;
                    View.Say(KeyHint);
                }
                if(mouse!=null && mouse.leftButton.wasPressedThisFrame)
                {
                    int hit=supply.Pick(cursor);
                    if(hit<0)return;
                    if(Target!="warm" && hit!=piece){Hint("Try the marked piece.");return;}
                    if(supply.Holding)Drop(true);
                    piece=hit;
                    mouseDrag=true;
                    offset=(Vector2)Piece.position-cursor;
                    supply.Take(piece,false);
                    hintUntil=0;
                    View.Say(DragHint);
                }
                if(!supply.Holding)return;
                if(mouseDrag)
                {
                    if(mouse==null){CancelAction();return;}
                    supply.Move(cursor+offset);
                    if(mouse.leftButton.isPressed)return;
                }
                else
                {
                    if(keys==null)return;
                    float x=(keys.rightArrowKey.isPressed||keys.dKey.isPressed?1:0)-(keys.leftArrowKey.isPressed||keys.aKey.isPressed?1:0);
                    float y=(keys.upArrowKey.isPressed||keys.wKey.isPressed?1:0)-(keys.downArrowKey.isPressed||keys.sKey.isPressed?1:0);
                    supply.Nudge(new Vector2(x,y),dt,keys.leftShiftKey.isPressed);
                    if(!keys.enterKey.wasPressedThisFrame)return;
                }
            }
            if(supply.Invalid || Vector2.Distance(Goal,Piece.position)>Snap)
            {
                Hint(supply.Invalid?"That spot is blocked.\nTry the gold mark.":"Aim for the gold mark.");
                if(mouseDrag)Drop(true);
                return;
            }
            supply.Move(Goal);
            Drop(false);
            if(Target=="mirror")Done("Well placed!\nThe mirror bends light.");
            else if(Target=="warm")View.Say(Step.prompt);
        }

        void Rotate(Keyboard keys)
        {
            var mouse=Mouse.current;
            bool right=mouse!=null && mouse.rightButton.wasPressedThisFrame &&
                supply.Pick(camera.ScreenToWorldPoint(mouse.position.ReadValue()))==0;
            int delta=Demonstrating?(age>=1?-1:0):
                keys?.qKey.wasPressedThisFrame==true?1:keys?.eKey.wasPressedThisFrame==true||right?-1:0;
            if(delta==0)return;
            supply.Turn(0,delta);
            Hint("Keep turning.\nQ or E, or right-click.");
        }

        protected override void Practice(float dt,Keyboard keys)
        {
            age+=dt;
            clock+=dt;
            if(hintUntil>0 && age>=hintUntil && !complete)
            {
                if(supply.Holding)
                    View.Say(mouseDrag?DragHint:KeyHint);
                else View.Say(Step.prompt);
                hintUntil=0;
            }
            if(Target=="jar")
            {
                // Move the first nest into the fork, leaving the second in place.
                SetEgg(0,new Vector2(upper.x,Mathf.SmoothStep(mirrorSpot.y,upper.y,age/.55f)));
            }
            if(!complete && dt>0)
            {
                if(Placement || (Target=="warm"&&!Demonstrating))MovePiece(dt,keys);
                if(Target=="turn" || (Target=="warm"&&!Demonstrating&&!supply.Holding))Rotate(keys);
            }
            BeamMath.Cast(board,trace,Sun);
            int lit=BeamMath.LitCount(trace.light,round.minLight);
            if(Target=="eggs")
            {
                if(age<2.7f)trace.light[0]=1;
                else if(age-dt<2.7f)View.Say("One lit egg can't\nwarm the whole nest.");
            }
            if(!complete && Target=="turn" && lit==1)
                Done("One egg is lit!");
            if(!complete && Target=="jar" && !supply.Holding && trace.split && lit==2)
                Done("The jar splits the light.\nBoth eggs glow!");
            if(!complete && Target=="warm")
            {
                float before=warmth;
                warmth=BeamMath.Hold(warmth,supply.Holding?0:lit,board.eggs.Length,dt,1,round.warmSeconds);
                if(before==0 && warmth>0)
                {
                    hintUntil=0;
                    View.Say(Step.prompt);
                }
                if(before>0 && warmth==0)
                    Hint(supply.Holding?"Picked up a piece!\nSet it down to restart.":"Light both eggs again.\nTurn with Q or E.");
                if(warmth>=1)
                {
                    foreach(var n in layout.nests)n.hatched=clock;
                    Done("They hatched together!");
                }
            }
            game.view.DrawPieces(layout,board,Target=="turn"?layout.mirrors[0]:null,trace,warmth,clock,round.minLight);
            game.view.DrawLight(board,trace,trace,clock,MilkMoon.MilkMoonSettings.ReduceGlow);
            supply.Highlight();
            Aim();
        }

        void Aim()
        {
            Vector2? mark=!complete && (Placement||supply.Holding)?Goal:null;
            cues.Draw(layout,trace,round.minLight,Target=="eggs"||Target=="ready",mark,Target=="turn"&&!complete,warmth,Target=="ready");
            int away=upper.x>0?-1:1;
            if(Target=="warm"&&!complete&&!supply.Holding)
                View.Aim(cues.Meter,new Vector2(59,19),lift:-56,compact:true);
            else if(Target=="eggs" || Target=="ready" || complete&&Target!="mirror")
                View.Aim(View.Project((upper+lower)/2),new Vector2(34,61),above:true,compact:Target!="ready");
            else
            {
                bool shelf=Placement&&!supply.Holding&&!complete;
                var point=shelf?(Vector2)Piece.position:Goal;
                View.Aim(View.Project(point),new Vector2(24,23),lift:shelf?-19:-16,
                    side:shelf?0:away,gap:!shelf && piece==1?64:0);
            }
        }

        protected override void CleanUp()
        {
            if(layout){layout.gameObject.SetActive(false);Object.Destroy(layout.gameObject);}
            if(animator)animator.speed=animationSpeed;
            if(game.hud)game.hud.gameObject.SetActive(true);
            if(!game.view)return;
            if(game.view.shadow)game.view.shadow.enabled=shadow;
            for(int i=0;i<visible.Length;i++)
                if(game.view.rounds[i])game.view.rounds[i].gameObject.SetActive(visible[i]);
        }
    }
}
