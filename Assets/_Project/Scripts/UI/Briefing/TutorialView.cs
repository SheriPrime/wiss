using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Button = UnityEngine.UI.Button;
using Image = UnityEngine.UI.Image;

namespace Briefings
{
    // All coordinates are relative to the centre of the game's logical pixel canvas.
    public sealed class TutorialView
    {
        static readonly Color Cream = new Color32(255, 246, 224, 255);
        static readonly Color Ink = new Color32(77, 44, 40, 255);
        static readonly Color Gold = new Color32(255, 211, 99, 255);
        static readonly Color Navy = new Color32(27, 29, 63, 255);
        readonly TMP_FontAsset font;
        readonly RectTransform root, bubble, tail;
        readonly TutorialSpotlight shade;
        readonly TMP_Text prompt, keyHint, orLabel, caption;
        readonly Image[] dots, prizes;
        readonly Button[] keys;
        readonly Button primary, retry, previous, exit, skip;
        readonly List<Button> actions = new List<Button>();
        readonly Camera camera;
        readonly EventSystem events;
        readonly bool navigation;
        int selected;
        public bool PointerHeld { get; private set; }
        public bool InExercise => selected < 0;
        public bool PointerPressed { get; private set; }

        public TutorialView(RectTransform parent, TMP_FontAsset font, Sprite card, int count)
        {
            this.font = font;
            camera = Camera.main;
            events = EventSystem.current;
            if (events)
            {
                navigation = events.sendNavigationEvents;
                events.sendNavigationEvents = false;
                events.SetSelectedGameObject(null);
            }
            root = Rect("Guided tutorial",parent,0,0,480,270);
            shade = Rect("Spotlight",root,0,0,480,270).gameObject.AddComponent<TutorialSpotlight>();
            dots = new Image[count];
            for (int i=0; i<count; i++)
                dots[i] = Box("Step",root,(i-(count-1)*.5f)*11,114,5,5,Cream);

            var background = Box("Speech bubble",root,0,0,166,68,Color.white);
            background.sprite = card;
            background.type = Image.Type.Sliced;
            bubble = background.rectTransform;
            tail = Rect("Pointer",bubble,0,0,1,1);
            for (int i=0; i<5; i++) Box("Tip",tail,i*2,0,2,18-i*4,Cream);
            prompt = Text(bubble,"Prompt",0,0,154,46,10,Ink);
            keyHint = Text(bubble,"Key hint",-52,-12,42,20,10,Ink);
            orLabel = Text(bubble,"Or",13,-12,18,20,9,Ink);
            keys = new Button[2];
            for (int i=0; i<2; i++)
            {
                var key = Control(bubble,"Key "+i,i==0?-15:45,-12,i==0?30:36,20);
                key.image.color = Gold;
                key.GetComponentInChildren<TMP_Text>().color = Ink;
                var trigger = key.gameObject.AddComponent<EventTrigger>();
                var down = new EventTrigger.Entry { eventID=EventTriggerType.PointerDown };
                down.callback.AddListener(_ => { PointerHeld = PointerPressed = true; selected = -1; Highlight(); });
                var up = new EventTrigger.Entry { eventID=EventTriggerType.PointerUp };
                up.callback.AddListener(_ => PointerHeld=false);
                trigger.triggers.Add(down);
                trigger.triggers.Add(up);
                keys[i] = key;
            }
            prizes = new Image[4];
            for (int i=0;i<prizes.Length;i++)
                prizes[i] = Box("Milk",bubble,0,-12,20,20,Color.white);
            caption = Text(root,"Focus hint",0,99,170,12,7,Cream);
            exit = Control(root,"Back",-202,-116,56,19);
            previous = Control(root,"Previous",-133,-116,72,19);
            primary = Control(root,"Next",102,-116,112,19);
            retry = Control(root,"Try again",0,-116,72,19);
            skip = Control(root,"Skip tutorial",180,117,94,19);
        }

        public RectTransform Root => root;
        public RectTransform Marker(string name, float width, float height)
        {
            var marker=Rect(name,root,0,0,width,height);
            marker.SetSiblingIndex(bubble.GetSiblingIndex());
            return marker;
        }

        static RectTransform Rect(string name, Transform parent, float x,float y,float w,float h)
        {
            var rt = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rt.SetParent(parent,false);
            rt.anchoredPosition = new Vector2(x,y);
            rt.sizeDelta = new Vector2(w,h);
            return rt;
        }

        internal static Image Box(string name,Transform parent,float x,float y,float w,float h,Color color)
        {
            var image = Rect(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
            image.color=color;
            image.raycastTarget=false;
            return image;
        }

        internal TMP_Text Text(Transform parent,string name,float x,float y,float w,float h,int size,Color color)
        {
            var label = Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=font;
            label.fontSize=size;
            label.wordSpacing=20;
            label.alignment=TextAlignmentOptions.Center;
            label.color=color;
            label.raycastTarget=false;
            return label;
        }

        Button Control(Transform parent,string name,float x,float y,float w,float h)
        {
            var image=Box(name,parent,x,y,w,h,Navy);
            image.raycastTarget=true;
            var button=image.gameObject.AddComponent<Button>();
            button.targetGraphic=image;
            button.navigation=new Navigation { mode=Navigation.Mode.None };
            var outline=image.gameObject.AddComponent<UnityEngine.UI.Outline>();
            outline.effectColor=new Color32(147,139,160,255);
            outline.effectDistance=new Vector2(1,-1);
            Text(image.transform,"Label",0,0,w-2,h,9,Cream).text=name;
            return button;
        }

        static void Resize(Button button, float x, float width)
        {
            var rect=(RectTransform)button.transform;
            rect.anchoredPosition=new Vector2(x,rect.anchoredPosition.y);
            rect.sizeDelta=new Vector2(width,rect.sizeDelta.y);
            button.GetComponentInChildren<TMP_Text>(true).rectTransform.sizeDelta=rect.sizeDelta-Vector2.right*2;
        }

        void Add(Button button,string label,Action action)
        {
            button.gameObject.SetActive(action!=null);
            button.onClick.RemoveAllListeners();
            if (action==null) return;
            button.GetComponentInChildren<TMP_Text>().text=label;
            button.onClick.AddListener(()=>action());
            actions.Add(button);
        }

        public void Controls(int step, bool practice, string mainLabel, Action main, Action repeat,
            Action prev, Action leave, Action jump, bool help)
        {
            ReleasePointer();
            for(int i=0;i<dots.Length;i++)
            {
                dots[i].color=i==step?Cream:i<step?Gold:new Color32(133,136,173,255);
                var rt=dots[i].rectTransform;
                rt.localEulerAngles=new Vector3(0,0,i==step?45:0);
                rt.sizeDelta=Vector2.one*(i==step?7:4);
            }
            actions.Clear();
            Add(primary,mainLabel,main);
            Add(retry,"Try again",repeat);
            Add(previous,"Previous",prev);
            Resize(primary, step==dots.Length-1?88:102, step==dots.Length-1?144:112);
            Resize(exit,help?-187:-202,help?86:56);
            Resize(previous,help?-102:-133,72);
            Add(exit,help?"Exit tutorial":"Back",leave);
            Add(skip,"Skip tutorial",jump);
            selected=practice?-1:0;
            caption.text=practice?"SHIFT + TAB   Controls":"";
            Highlight();
        }

        void Highlight()
        {
            for (int i=0;i<actions.Count;i++)
            {
                bool focused=i==selected;
                var b=actions[i];
                b.image.color=focused?Gold:Navy;
                b.GetComponentInChildren<TMP_Text>().color=focused?Ink:Cream;
                b.GetComponent<UnityEngine.UI.Outline>().effectColor=focused?Cream:new Color32(147,139,160,255);
            }
        }

        public void Move(int direction, bool practice)
        {
            int min=practice?-1:0;
            selected+=direction;
            if(selected<min) selected=actions.Count-1;
            if(selected>=actions.Count) selected=min;
            Highlight();
        }

        public void Confirm() { if(selected>=0) actions[selected].onClick.Invoke(); }
        public void ReleasePointer() => PointerHeld=PointerPressed=false;
        public void ClearPress() => PointerPressed=false;

        public Vector2 Project(Vector3 position)
        {
            var p=camera.WorldToViewportPoint(position);
            return new Vector2(Mathf.Round((p.x-.5f)*480),Mathf.Round((p.y-.5f)*270));
        }

        // The caller can request a vertical pointer to keep an approach lane clear.
        public void Aim(Vector2 point, Vector2 radius, bool above=false, float lift=0, bool compact=false, int side=0, float gap=0)
        {
            shade.Aim(point,radius);
            float halfHeight=compact?23:34;
            bubble.sizeDelta=new Vector2(166,halfHeight*2);
            if (above && point.y+radius.y+2*halfHeight+12<112)
            {
                float dx=point.x>0 ? 18 : -9;
                float bx=Mathf.Clamp(point.x+dx,-151,151);
                bubble.anchoredPosition=new Vector2(bx,point.y+radius.y+halfHeight+13);
                tail.anchoredPosition=new Vector2(Mathf.Clamp(point.x-bx,-66,66),3-halfHeight);
                tail.localEulerAngles=new Vector3(0,0,-90);
                return;
            }
            float sign=side!=0?side:point.x<=0 && point.y>-80?1:-1;
            float x=Mathf.Clamp(point.x+sign*(radius.x+100+gap),-151,151);
            float y=Mathf.Clamp(point.y+lift,-102+halfHeight,100-halfHeight);
            bubble.anchoredPosition=new Vector2(x,y);
            tail.anchoredPosition=new Vector2(-sign*80,Mathf.Clamp(point.y-y,13-halfHeight,halfHeight-13));
            tail.localEulerAngles=new Vector3(0,0,sign>0?180:0);
        }

        public void PressKey(bool active)
        {
            foreach(var key in keys) key.image.color=active?new Color32(255,158,104,255):Gold;
        }

        public void Say(string text, string key=null, string arrow=null, bool held=false)
        {
            prompt.text=text;
            PressKey(false);
            prompt.rectTransform.anchoredPosition=new Vector2(0,key==null?0:12);
            keyHint.text=key==null?"":held?"Hold":"Press";
            orLabel.text=key==null?"":"or";
            for(int i=0;i<keys.Length;i++)
            {
                keys[i].gameObject.SetActive(key!=null);
                if(key!=null) keys[i].GetComponentInChildren<TMP_Text>().text=i==0?key:arrow;
            }
            foreach(var image in prizes) image.gameObject.SetActive(false);
        }

        public void Reward(string text, Sprite milk, int amount, Sprite moon, int bonus)
        {
            Say(text);
            prompt.rectTransform.anchoredPosition=new Vector2(0,12);
            int count=amount+bonus;
            for(int i=0;i<Mathf.Min(count,prizes.Length);i++)
            {
                var item=prizes[i];
                item.gameObject.SetActive(true);
                item.sprite=i<amount?milk:moon;
                item.preserveAspect=true;
                item.rectTransform.anchoredPosition=new Vector2((i-(count-1)*.5f)*24,-12);
            }
        }

        public void Dispose()
        {
            if (events) events.sendNavigationEvents=navigation;
            if (!root) return;
            root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}
