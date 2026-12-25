using System;
using System.Linq;
using Briefings;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static CocoaCave.CocoaCaveSession;
using Object = UnityEngine.Object;

namespace CocoaCave
{
    // All exercise positions are relative to the entrance. No live pickup positions are read.
    internal sealed class CaveLesson : Briefing
    {
        readonly CaveGameManager game;
        readonly BriefingContent plan;
        readonly GameObject props, layer;
        readonly GraphicRaycaster raycaster;
        readonly Transform walker;
        readonly Animator animator;
        readonly PlayerLight light;
        readonly CocoaPod pod;
        readonly GlowMushroom mushroom;
        readonly SpriteRenderer shadow, firefly;
        readonly Vector3 origin, cameraHome;
        readonly BoxCollider2D door;
        readonly float speed;
        readonly bool raw;
        readonly LightMeter meter = new LightMeter();
        const string MushroomPrompt = "Walk to the mushroom\nto brighten your light.";
        float age, charging, hintTime;
        int stage;
        bool done, waitRelease;
        Vector3 target;
        string Action => Step.target;

        public static bool Available(CaveGameManager game)
        {
            var shared = MilkMoon.MilkMoonAssets.Load();
            var steps = game.briefing.steps;
            return shared && shared.card && shared.font && steps != null &&
                steps.Select(s => s.target).SequenceEqual(new[]{"light","walk","pod","refill","exit","ready"}) &&
                steps[0].kind == BriefingContent.Kind.Look && steps[5].kind == BriefingContent.Kind.Ready &&
                steps.Skip(1).Take(4).All(s => s.kind == BriefingContent.Kind.Try);
        }

        static BriefingContent Plan(BriefingContent content)
        {
            if (Data.Count < Goal && Data.quest != ForagerCocoaQuest.Complete) return content;
            var shorter = Object.Instantiate(content);
            shorter.steps = content.steps.Where(s => s.target != "pod").ToArray();
            return shorter;
        }

        static TutorialView Overlay(CaveGameManager game, int count)
        {
            var canvas = game.hud.count.canvas;
            var go = new GameObject("Cave lesson", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
            go.transform.SetParent(canvas.transform, false);
            var layer = go.GetComponent<Canvas>();
            layer.overrideSorting = true;
            layer.sortingOrder = 1;
            if (!EventSystem.current)
            {
                go.AddComponent<EventSystem>();
                go.AddComponent<InputSystemUIInputModule>();
            }
            var shared = MilkMoon.MilkMoonAssets.Load();
            var view = new TutorialView((RectTransform)go.transform, shared.font, shared.card, count);
            // The live counter occupies the usual top-right slot.
            ((RectTransform)view.Root.Find("Skip tutorial")).anchoredPosition = new Vector2(88,117);
            view.Text(view.Root,"Mode",-85,113,64,14,7,new Color32(255,211,99,255)).text = "PRACTICE";
            return view;
        }

        public CaveLesson(CaveGameManager game, bool raw, bool help, Action start, Action back)
            :this(game, raw, help, start, back, Plan(game.briefing)) { }

        CaveLesson(CaveGameManager game, bool raw, bool help, Action start, Action back, BriefingContent plan)
            :base(plan, Overlay(game,plan.steps.Length), help ? "Done" : "Start exploring", help, help ? back : start, back)
        {
            this.game = game;
            this.raw = raw;
            this.plan = plan;
            origin = game.cat.position;
            cameraHome = game.view.position;
            door = game.exit.GetComponents<BoxCollider2D>().First(c => c.isTrigger);
            speed = game.cat.GetComponent<CatMovement>().Speed;
            layer = View.Root.parent.gameObject;
            raycaster = layer.GetComponent<GraphicRaycaster>();
            props = new GameObject("Entrance practice");
            walker = Copy(game.cat.GetComponent<SpriteRenderer>(),"Practice cat").transform;
            animator = walker.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = game.cat.GetComponent<Animator>().runtimeAnimatorController;
            light = new PlayerLight { glow = Copy(game.lantern.glow,"Practice lantern",walker) };
            if (plan.steps.Any(s => s.target == "pod"))
            {
                var sample = game.pods[0];
                pod = new CocoaPod { shell = Copy(sample.shell,"Practice cocoa") };
                pod.glint = Copy(sample.glint,"Practice glint",pod.shell.transform);
                pod.glint.transform.localPosition = sample.glint.transform.localPosition;
            }
            var cap = game.mushrooms[0];
            mushroom = new GlowMushroom { cap = Copy(cap.cap,"Practice mushroom"), frames = cap.frames };
            mushroom.glow = Copy(cap.glow,"Practice halo",mushroom.cap.transform);
            shadow = Copy(game.patches[0].shadow,"Practice shadow");
            firefly = Copy(game.motes[0].mote,"Practice firefly");
            game.hud.Count(Data.Count,Goal);
            Begin();
        }

        SpriteRenderer Copy(SpriteRenderer source, string name, Transform parent = null)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(parent ? parent : props.transform,false);
            sr.sprite = source.sprite;
            sr.color = source.color;
            sr.sharedMaterial = source.sharedMaterial;
            sr.sortingLayerID = source.sortingLayerID;
            sr.sortingOrder = source.sortingOrder;
            sr.transform.localScale = source.transform.localScale;
            return sr;
        }

        protected override void PrepareStep()
        {
            age = charging = hintTime = 0;
            stage = 0;
            done = false;
            waitRelease = Direction(Keyboard.current) != Vector2.zero;
            game.view.position = cameraHome;
            walker.position = origin;
            CatMovement.Animate(animator,Vector2.zero);
            StopCues();
            game.sparks.Clear();
            if (pod != null) pod.shell.gameObject.SetActive(Action == "pod");
            mushroom.cap.gameObject.SetActive(Action == "refill");
            firefly.enabled = shadow.enabled = false;
            meter.Add(100);
            light.Tick(meter.Value,false,1);
            game.hud.Light(meter.Value);
            View.Say(Step.prompt);
            switch (Action)
            {
                case "light":
                    if (pod == null) View.Say("Your lantern lights\nthe way.");
                    break;
                case "walk":
                    target = origin + Vector3.up;
                    break;
                case "pod":
                    target = pod.shell.transform.position = origin + Vector3.right * 1.95f;
                    game.sound.hint.Play();
                    break;
                case "refill":
                    target = mushroom.cap.transform.position = origin + Vector3.left * 3;
                    shadow.transform.position = origin;
                    shadow.enabled = true;
                    game.sound.hum.Play();
                    break;
                case "exit":
                    walker.position += Vector3.up * 1.2f;
                    target = door.bounds.center + Vector3.up * .45f;
                    break;
                case "ready":
                    int left = Goal - Data.Count;
                    string reward = raw ? "pods" : "Chocolate";
                    if (Data.quest == ForagerCocoaQuest.Complete) View.Say("Enjoy the cave!\nE at the door takes\nyou back outside.");
                    else if (left == 0) View.Say("All pods found!\nSee the forager\nfor "+Reward+" "+reward+".");
                    else View.Say(Step.prompt+"\n"+left+(left==1?" pod":" pods")+" left to find.\nTrade for "+Reward+" "+reward+".");
                    break;
            }
            Practice(0,null);
        }

        static Vector2 Direction(Keyboard k)
        {
            if (k == null) return Vector2.zero;
            int x = (k.dKey.isPressed || k.rightArrowKey.isPressed ? 1 : 0) - (k.aKey.isPressed || k.leftArrowKey.isPressed ? 1 : 0);
            int y = (k.wKey.isPressed || k.upArrowKey.isPressed ? 1 : 0) - (k.sKey.isPressed || k.downArrowKey.isPressed ? 1 : 0);
            return new Vector2(x,y).normalized;
        }

        void Move(float dt, Keyboard keyboard)
        {
            var direction = Direction(keyboard);
            if (waitRelease && Direction(Keyboard.current) == Vector2.zero) waitRelease = false;
            if (waitRelease || charging > 0) direction = Vector2.zero;
            if (Demonstrating && charging == 0)
                direction = age < .55f ? Vector2.zero : (Vector2)(target - walker.position).normalized;
            var offset = walker.position - origin + (Vector3)direction * (speed * dt);
            offset.x = Mathf.Clamp(offset.x,-3.4f,3.4f);
            offset.y = Mathf.Clamp(offset.y,-.7f,2);
            var previous = walker.position;
            walker.position = origin + offset;
            CatMovement.Animate(animator,walker.position - previous);
            // Follow gently and keep the entrance visible. Match the live pixel grid.
            game.view.position = cameraHome + new Vector3(Mathf.Round(offset.x*8),Mathf.Round(offset.y*8))/16;
            if (keyboard != null && keyboard.anyKey.wasPressedThisFrame && direction == Vector2.zero &&
                !(Action == "exit" && keyboard.eKey.isPressed) && charging == 0 && !Demonstrating)
            {
                hintTime = age + 1;
                View.Say("Try WASD or\nthe arrow keys.");
            }
            if (hintTime > 0 && age >= hintTime)
            {
                hintTime = 0;
                if (Action == "exit") stage = 0;
                View.Say(Action == "refill" ? MushroomPrompt : Step.prompt);
            }
        }

        void Aim(Vector3 point, float radius, int side = 1)
        {
            View.Aim(View.Project(point),Vector2.one*radius,side:side);
        }
        void Success(string text)
        {
            done = true;
            StopCues();
            CatMovement.Animate(animator,Vector2.zero);
            View.Say(text);
            Succeed();
        }
        protected override void Practice(float dt, Keyboard keyboard)
        {
            age += dt;
            game.sparks.Tick(dt);
            if (done)
            {
                if (firefly.enabled) firefly.sprite = game.moteFrames[(int)(age*2)%2];
                return;
            }
            if (Action == "light")
            {
                Aim(walker.position,light.Radius*16+2);
                return;
            }
            if (Action == "ready")
            {
                View.Aim(game.hud.count.rectTransform.anchoredPosition+Vector2.left*10,new Vector2(44,17),side:-1);
                return;
            }
            if (Action != "refill" || stage > 0) Move(dt,keyboard);
            Vector3 point = walker.position;
            float distance = Vector2.Distance(point,target);
            switch (Action)
            {
                case "walk":
                    Aim(point,light.Radius*16+2);
                    if (Vector2.Distance(point,origin) >= .95f || point.y <= origin.y - .69f) Success("Your light follows\nyou!");
                    break;
                case "pod":
                    bool extra = Data.nudge && age >= CocoaPod.NudgeDelay && age % CocoaPod.NudgeDelay < CocoaPod.NudgeDuration;
                    pod.Draw(distance,light.Radius,age%2.5f<1.4f,extra,age);
                    // Enlarge the single-pixel sample while retaining the configured size ratio.
                    if (pod.glint.enabled) pod.glint.transform.localScale *= 3;
                    game.sound.Mix(distance,float.MaxValue,false,dt);
                    Aim(target,15);
                    if (CocoaPod.InReach(distance,light.Radius))
                    {
                        pod.shell.gameObject.SetActive(false);
                        game.sparks.Burst(target,10);
                        Aim(point,25);
                        Success("Got the practice pod!");
                    }
                    break;
                case "refill":
                    Refill(dt,point);
                    break;
                case "exit":
                    bool near = door.OverlapPoint(point);
                    Aim(game.exit.transform.position,29);
                    if (near && stage == 0) { stage = 1; View.Say("Press E here to leave\nwith your finds."); }
                    if (!near && stage == 1) { stage = 0; View.Say(Step.prompt); }
                    if (Demonstrating ? distance < .06f : keyboard?.eKey.wasPressedThisFrame == true)
                    {
                        if (near) Success("That's it! Your finds\ncome with you.");
                        else View.Say("Move closer to\nthe doorway first.");
                    }
                    break;
            }
        }

        void AimMeter() => View.Aim(game.hud.fill.rectTransform.anchoredPosition+Vector2.up*6,
            new Vector2(59,18),side:1,lift:-45,compact:true);

        void Refill(float dt, Vector3 point)
        {
            bool near = mushroom.Tick(point,age);
            if (stage == 0)
            {
                // Fast-forward only the sample meter, using the real shadow and recharge rates.
                meter.Tick(Mathf.Clamp(1.3f - (age-dt),0,dt)*14,true,false);
                light.Tick(meter.Value,true,dt);
                AimMeter();
                if (age >= 1.9f)
                {
                    stage = 1;
                    shadow.enabled = false;
                    View.Say(MushroomPrompt);
                }
            }
            else
            {
                if (!near) Aim(target,20,-1);
                else
                {
                    if (stage == 1)
                    {
                        stage = 2;
                        hintTime = 0;
                        View.Say("Brighter already!");
                    }
                    charging += dt;
                    meter.Tick(dt*22,false,true);
                    game.sound.Mix(float.MaxValue,float.MaxValue,true,dt);
                    AimMeter();
                    if (meter.Value >= 100)
                    {
                        firefly.transform.position = point + Vector3.right * 1.6f + Vector3.up * .5f;
                        firefly.sprite = game.moteFrames[0];
                        firefly.enabled = true;
                        Aim(firefly.transform.position,15);
                        Success("Each sleeping firefly\nhelps once, too!");
                    }
                }
                light.Tick(meter.Value,false,dt);
            }
            game.hud.Light(meter.Value);
        }

        public void Focus(bool active)
        {
            raycaster.enabled = active;
            animator.speed = active ? 1 : 0;
            if (active) { game.sound.hint.UnPause(); game.sound.hum.UnPause(); }
            else
            {
                Suspend();
                waitRelease = true;
                game.sound.hint.Pause();
                game.sound.hum.Pause();
            }
        }

        void StopCues()
        {
            Reset(game.sound.hint);
            Reset(game.sound.hum);
            static void Reset(AudioSource source)
            {
                if (!source) return;
                source.Stop();
                source.volume = 0;
                source.pitch = 1;
            }
        }

        protected override void CleanUp()
        {
            StopCues();
            if (game.sparks && game.sparks.particles.All(p => p)) game.sparks.Clear();
            if (game.view) game.view.position = cameraHome;
            if (plan != game.briefing) Object.Destroy(plan);
            if (props) { props.SetActive(false); Object.Destroy(props); }
            if (layer) { layer.SetActive(false); Object.Destroy(layer); }
        }
    }
}
