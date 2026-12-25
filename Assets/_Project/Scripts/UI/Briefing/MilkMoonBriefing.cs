using System;
using System.Collections.Generic;
using Briefings;
using UnityEngine;
using UnityEngine.InputSystem;
using static MilkMoon.MilkMoonRewards;
using Object = UnityEngine.Object;

namespace MilkMoon
{
    public sealed class MilkMoonBriefing : Briefing
    {
        readonly MilkMoonGameManager game;
        readonly bool tapOnly, help;
        readonly Firefly fly;
        readonly SparklePool sparkles;
        readonly NoteSpot pulse;
        readonly float priorFill;
        readonly bool[] keyVisibility;
        readonly float[] keyOpacity;
        readonly string priorPercent, priorCaption;
        readonly List<GameObject> hidden = new List<GameObject>();
        readonly int[] thresholds = { 0, MiddleCalm, HighCalm, BonusCalm };
        readonly Direction[] tour = { Direction.Left, Direction.Down, Direction.Right, Direction.Up };
        HudController Hud => game.hud;
        NoteSpot Spot(Direction d) => game.spawner.spots[(int)d];
        NoteEvent note;
        float elapsed, held, hintUntil;
        bool caught, holding;
        int shown;
        readonly float approach, trailLength;

        public MilkMoonBriefing(MilkMoonGameManager game, bool tapOnly, bool help, string finishLabel,
            Action finish, Action cancel) : base(game.assets.briefing,
            new TutorialView((RectTransform)game.hud.transform, game.assets.font, game.assets.card,
                game.assets.briefing.steps.Length), finishLabel, help, finish, cancel)
        {
            this.game=game;
            this.tapOnly=tapOnly;
            this.help=help;
            var song=game.assets.song;
            approach=song.Approach(song.notes[0].hitTime);
            trailLength=song.notes.Find(n=>n.holdSeconds>0).holdSeconds;
            keyVisibility=Array.ConvertAll(Hud.keys,key=>key.gameObject.activeSelf);
            keyOpacity=Array.ConvertAll(Hud.keys,key=>key.alpha);
            foreach (var key in Hud.keys) key.alpha=1;
            priorFill=Hud.calmFill.fillAmount;
            priorPercent=Hud.percent.text;
            priorCaption=Hud.tierCaption.text;
            Hud.tierCaption.text="PRACTICE";
            Hide(Hud.intro);
            Hide(Hud.status);
            Hide(Hud.hint);
            foreach(var hit in Hud.hitText) Hide(hit);
            foreach(var live in game.spawner.pool) Hide(live);
            Hide(game.sparkles);
            // These copies use the scene's renderers without touching the live pool or hit history.
            fly=Object.Instantiate(game.spawner.pool[0]);
            sparkles=Object.Instantiate(game.sparkles);
            sparkles.gameObject.SetActive(true);
            pulse=Object.Instantiate(Spot(Direction.Up));
            pulse.ring.enabled=false;
            var arrow=pulse.transform.Find("Arrow");
            if (arrow) arrow.gameObject.SetActive(false);
            Begin();
        }

        void Hide(Component part)
        {
            if (!part.gameObject.activeSelf) return;
            hidden.Add(part.gameObject);
            part.gameObject.SetActive(false);
        }

        void ResetMeter()
        {
            Hud.calmFill.fillAmount=priorFill;
            Hud.percent.text=priorPercent;
        }

        protected override void PrepareStep()
        {
            elapsed=held=hintUntil=0;
            caught=holding=false;
            shown=-1;
            fly.gameObject.SetActive(false);
            sparkles.Clear();
            pulse.ResetPulse();
            ResetMeter();
            foreach (var label in Hud.keys) label.gameObject.SetActive(Step.target!="rings");
            View.Say(Step.prompt);
            if (Step.kind==BriefingContent.Kind.Try)
            {
                bool trail=Step.target=="trail";
                note = new NoteEvent
                {
                    dir=trail?Direction.Left:Direction.Up,
                    spawnEdge=trail?SpawnEdge.Left:SpawnEdge.Top,
                    hitTime=approach, holdSeconds=trail?trailLength:0, curveBend=.25f
                };
                fly.gameObject.SetActive(true);
                pulse.transform.position=Spot(note.dir).transform.position;
                Instruction("Watch the firefly...");
            }
            if (Step.kind==BriefingContent.Kind.Ready && help) View.Say("You're all set.\nPress ESC to pause a song.");
            Practice(0,null);
        }

        protected override void Practice(float dt, Keyboard keys)
        {
            elapsed+=dt;
            switch(Step.target)
            {
                case "rings":
                    int index=Mathf.Min(tour.Length-1,(int)(elapsed/1.35f));
                    var dir=tour[index];
                    Ring(dir);
                    if (shown!=index)
                    {
                        shown=index;
                        View.Say(Step.prompt+"\n"+Hud.keys[(int)dir].text);
                    }
                    break;
                case "catch":
                case "trail":
                    Ring(note.dir);
                    TryNote(dt,keys);
                    break;
                case "calm":
                    View.Aim((Vector2)Hud.calmFill.rectTransform.anchoredPosition+Vector2.right*2,new Vector2(90,13));
                    Rewards(dt);
                    break;
                default:
                    View.Aim(View.Project(game.atmosphere.cow.transform.position)+Vector2.up*3,new Vector2(66,36),lift:44,compact:true);
                    break;
            }
        }

        void Ring(Direction direction) =>
            View.Aim(View.Project(Spot(direction).transform.position),new Vector2(23,23),
                above:direction==Direction.Left || direction==Direction.Right,
                compact:Step.target=="rings", lift:direction==Direction.Up?4:0);

        void Instruction(string message)
        {
            bool left=note.dir==Direction.Left;
            View.Say(message,left?"A":"W",left?"LEFT":"UP",left && !tapOnly);
        }

        string Prompt => tapOnly && note.holdSeconds>0 ? Step.tapOnlyPrompt : Step.prompt;

        void TryNote(float dt, Keyboard keys)
        {
            if (caught)
            {
                pulse.Tick(dt);
                sparkles.Tick(dt);
                return;
            }
            bool needsHold=note.holdSeconds>0 && !tapOnly;
            var point=pulse.transform.position;
            var position=point+(note.dir==Direction.Up?Vector3.up:Vector3.left)*.92f;
            // Shorten the trail towards contact without moving its tip past the ring.
            var sample=note;
            sample.holdSeconds-=held;
            fly.Render(sample,(byte)(holding?1:0),0,Mathf.Min(elapsed,approach),
                position,approach,game.assets,tapOnly);
            fly.arrow.enabled=false;
            fly.body.transform.localScale=Vector3.one*1.6f;
            var key=note.dir==Direction.Up?keys?.wKey:keys?.aKey;
            var arrow=note.dir==Direction.Up?keys?.upArrowKey:keys?.leftArrowKey;
            bool down=View.PointerPressed || key?.wasPressedThisFrame==true || arrow?.wasPressedThisFrame==true;
            bool pressed=View.PointerHeld || key?.isPressed==true || arrow?.isPressed==true;
            if (elapsed<approach)
            {
                if (down && !Demonstrating) Instruction("Wait for the ring...");
                return;
            }
            if (shown<0 || (hintUntil>0 && elapsed>=hintUntil))
            {
                shown=0;
                hintUntil=0;
                Instruction(Prompt);
                if (Demonstrating) View.PressKey(true);
            }
            if (!holding)
            {
                if (Demonstrating ? elapsed<approach+.55f : !down)
                {
                    if (!Demonstrating && keys!=null && keys.anyKey.wasPressedThisFrame)
                    {
                        Instruction("Try the matching key.");
                        hintUntil=elapsed+1;
                    }
                    return;
                }
                if (needsHold) { holding=true; Instruction("Keep holding..."); }
            }
            if (needsHold)
            {
                if (!pressed && !Demonstrating)
                {
                    holding=false;
                    held=0;
                    Instruction("Almost! Hold to the end.");
                    return;
                }
                View.PressKey(true);
                held+=dt;
                if (held<note.holdSeconds) return;
            }

            caught=true;
            fly.gameObject.SetActive(false);
            pulse.Hit(Grade.Perfect,elapsed);
            if (!MilkMoonSettings.ReduceGlow) sparkles.Burst(point,8);
            View.Say(needsHold?"Perfect!\nYou can let go.":"Perfect!\nYou caught it!");
            Succeed();
        }

        void Rewards(float dt)
        {
            int index=Mathf.Min(thresholds.Length-1,(int)(elapsed/1.55f));
            if (shown==index) return;
            float target=index==0?Mathf.Min(priorFill*100,MiddleCalm-1):thresholds[index];
            float value=index==0?target:Mathf.MoveTowards(Hud.calmFill.fillAmount*100,target,dt*85);
            Hud.calmFill.fillAmount=value/100;
            Hud.percent.SetText("{0}%",Mathf.RoundToInt(value));
            if (!Mathf.Approximately(target,value)) return;
            shown=index;
            float goal=thresholds[index];
            string text=index==0?Step.prompt:$"{goal}% calm   {MilkFor(goal)} Milk";
            if (index==thresholds.Length-1) text=$"{goal}% calm   +{MoonMilkFor(goal)} Moon Milk";
            View.Reward(text,game.assets.milk,MilkFor(goal),game.assets.moonMilk,MoonMilkFor(goal));
        }

        protected override void CleanUp()
        {
            if (Hud)
            {
                ResetMeter();
                Hud.tierCaption.text=priorCaption;
                for(int i=0;i<Hud.keys.Length;i++)
                {
                    Hud.keys[i].alpha=keyOpacity[i];
                    Hud.keys[i].gameObject.SetActive(keyVisibility[i]);
                }
            }
            foreach(var obj in hidden) if(obj) obj.SetActive(true);
            if (fly) Object.Destroy(fly.gameObject);
            if (sparkles) Object.Destroy(sparkles.gameObject);
            if (pulse) Object.Destroy(pulse.gameObject);
        }
    }
}
