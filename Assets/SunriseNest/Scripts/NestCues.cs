using Briefings;
using TMPro;
using UnityEngine;
using Image=UnityEngine.UI.Image;

namespace SunriseNest
{
    // Pixel corners remain readable when glow is reduced or the floor is dimmed.
    sealed class NestCues
    {
        static readonly Color Gold=new Color32(255,211,88,255);
        static readonly Color Ivory=new Color32(255,250,220,255);
        static readonly Color Ink=new Color32(68,39,42,255);
        readonly TutorialView view;
        readonly RectTransform[] eggs;
        readonly RectTransform target,turn;
        readonly Image progress;
        readonly TMP_Text label;
        readonly RectTransform meter;
        public Vector2 Meter=>meter.anchoredPosition;

        public NestCues(TutorialView view,Sprite card)
        {
            this.view=view;
            eggs=new[]{Brackets("Egg 1",13,Ivory),Brackets("Egg 2",13,Ivory)};
            target=Brackets("Set down here",17,Gold);
            TutorialView.Box("Centre",target,0,0,9,3,Gold);
            TutorialView.Box("Centre",target,0,0,3,9,Gold);
            turn=view.Marker("Turn clockwise",1,1);
            for(int i=0;i<12;i++)
            {
                float a=(155-i*10)*Mathf.Deg2Rad;
                TutorialView.Box("Arc",turn,21*Mathf.Cos(a),21*Mathf.Sin(a),4,3,Gold);
            }
            for(int i=0;i<5;i++)TutorialView.Box("Arrow",turn,15+i,11+i,10-i*2,2,Gold);

            meter=view.Marker("Practice warmth",104,31);
            meter.anchoredPosition=new Vector2(-178,112);
            var bg=TutorialView.Box("Frame",meter,0,0,104,31,Color.white);
            bg.sprite=card;
            bg.type=Image.Type.Sliced;
            label=view.Text(meter,"Status",0,4,98,14,8,Ink);
            TutorialView.Box("Track",meter,0,-6,80,6,Ink);
            progress=TutorialView.Box("Warmth",meter,0,-6,78,4,Gold);
            progress.rectTransform.pivot=new Vector2(0,.5f);
            progress.rectTransform.anchoredPosition=new Vector2(-39,-6);
        }

        RectTransform Brackets(string name,float size,Color color)
        {
            var marker=view.Marker(name,1,1);
            for(int x=-1;x<=1;x+=2)
            for(int y=-1;y<=1;y+=2)
            {
                TutorialView.Box("Edge",marker,x*(size-3),y*size,9,4,Ink);
                TutorialView.Box("Edge",marker,x*size,y*(size-3),4,9,Ink);
                TutorialView.Box("Edge",marker,x*(size-3),y*size,8,2,color);
                TutorialView.Box("Edge",marker,x*size,y*(size-3),2,8,color);
            }
            return marker;
        }

        public void Draw(RoundLayout layout,Trace trace,float threshold,bool showEggs,
            Vector2? destination,bool rotating,float warmth,bool ready)
        {
            meter.gameObject.SetActive(!ready);
            progress.rectTransform.sizeDelta=new Vector2(Mathf.Round(78*warmth),4);
            label.text=warmth>=1?"Hatched!":"Practice warmth";
            target.gameObject.SetActive(destination.HasValue);
            if(destination.HasValue)target.anchoredPosition=view.Project(destination.Value);
            turn.gameObject.SetActive(rotating);
            if(rotating)turn.anchoredPosition=view.Project(layout.mirrors[0].transform.position);
            for(int i=0;i<eggs.Length;i++)
            {
                eggs[i].gameObject.SetActive(showEggs || trace.light[i]>=threshold);
                eggs[i].anchoredPosition=view.Project(layout.nests[i].target.position);
            }
        }
    }
}
