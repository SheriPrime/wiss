using UnityEngine;
using UnityEngine.InputSystem;
using static StormRoofRun.StormCanvas;

namespace StormRoofRun
{
    public sealed partial class RoofRunGameManager
    {
        const int HelpRow=2;
        static readonly string[] pauseLabels={"Resume","Restart run","How to play","Back to village"};
        int RowCount=>Paused?pauseLabels.Length+StormOptions.names.Length:saved?2:3;
        void Hud(StormCanvas c)
        {
            c.Panel(8,8,89,31,Night);c.Text("Score",16,13,Gold,1,false);c.Text(scoreLabel,16,22,Color.white,2,false);
            c.Panel(383,8,89,31,Night);c.Text("Storm relief",428,14,Color.white);
            c.Box(391,26,73,6,Sky);c.Box(391,26,73*Mathf.Clamp01(points/rules.target),6,Mint);
            if(State==Phase.Repair)
            {
                c.Panel(119,8,242,31,Night);
                c.Text("Nailing the roof",182,15,Gold);
                c.Text(progress[repair.count-repair.Left],257,15,Color.white);
                c.Text("/",268,15,Color.white);c.Text(progress[repair.count],279,15,Color.white);
                c.Text("fixed",307,15,Color.white);
                c.Box(130,27,220,5,Sky);c.Box(130,27,220*remaining/window,5,Gold);
                c.Panel(8,42,104,13,Night);c.Text("Missed nail -150",60,45,Color.white);
                c.Panel(120,245,240,17,Night);
                c.Text("Tap each circle or press A S D F",240,250,Color.white);
            }
            else if(State==Phase.Running)
            {
                c.Panel(111,10,258,24,Fade(Pink,.85f));
                c.Text("Hurricane tearing through the village",240,19,Brown);
                if(Elapsed<4){c.Panel(91,50,298,28,Night);c.Text("Keep the village roofs safe!",240,60,Gold);}
                if(Elapsed<15)
                {
                    c.Panel(76,246,328,17,Night);
                    c.Text(Elapsed<5?"A / D   change lanes      SPACE / W   jump":Elapsed<9?"Dodge chimneys by changing lanes":"Jump the gap just before the edge",240,251,Color.white);
                }
            }
            if(notice>0){c.Panel(144,60,192,21,Night);c.Text(caption,240,67,Gold);}
        }
        Rect Row(int i)
        {
            if(Paused)return i<pauseLabels.Length?new Rect(132,43+20*i,216,18):
                new Rect(132,139+19*(i-pauseLabels.Length),216,17);
            return new Rect(131,166+i*25,218,21);
        }
        void Menu(StormCanvas c)
        {
            c.Box(0,0,480,270,Fade(Night,.69f));
            if(Paused)
            {
                c.Panel(104,12,272,246,Brown);c.Panel(107,15,266,240,Night);
                c.Text("A little rest",240,24,Gold,2);
                c.Text("Accessibility",240,126,Color.white);
                c.Text(helpUnavailable?"Help unavailable. Esc to resume":"Arrows + Enter   /   Esc to resume",240,240,Color.white);
            }
            else
            {
                c.Panel(96,31,288,208,Brown);c.Panel(99,34,282,202,Color.white);
                c.Pic("villager_portrait",114,45,46,46);
                c.Text("Thank you!",263,53,Brown,2);
                c.Text(won?"The roofs are safe!":"Every little repair helps!",263,77,Brown);
                c.Text(summary,240,103,Brown);
                c.Panel(149,120,182,28,Brown);c.Pic("icon_seeds",159,123,22,22);
                c.Text(resultLine,253,130,Gold);
                if(!saved)c.Text("Save unavailable - try again",240,153,Brown);
            }
            int rows=RowCount;
            for(int i=0;i<rows;i++)
            {
                var rect=Row(i);
                bool selected=i==menuRow;
                c.Panel(rect.x,rect.y,rect.width,rect.height,selected?Gold:Sky);
                Color fg=selected?Brown:Color.white;
                if(Paused&&i>=pauseLabels.Length)
                {
                    c.Text(StormOptions.names[i-pauseLabels.Length],rect.x+8,rect.y+6,fg,1,false);
                    c.Text(StormOptions.Get(i-pauseLabels.Length)?"On":"Off",rect.xMax-18,rect.y+6,fg);
                }
                else c.Text(Paused?pauseLabels[i]:i==0?"Run again":i==1?"Back to village":"Retry saving",240,rect.y+6,fg);
            }
        }
        void MenuInput()
        {
            int rows=RowCount;
            var keyboard=Keyboard.current;
            if(keyboard?.downArrowKey.wasPressedThisFrame==true)menuRow=(menuRow+1)%rows;
            if(keyboard?.upArrowKey.wasPressedThisFrame==true)menuRow=(menuRow+rows-1)%rows;
            bool choose=keyboard?.enterKey.wasPressedThisFrame==true||keyboard?.spaceKey.wasPressedThisFrame==true;
            var pointer=Pointer.current;
            if(pointer?.press.wasPressedThisFrame==true)
            {
                Vector2 p=view.Pointer(pointer.position.ReadValue());
                for(int i=0;i<rows;i++)if(Row(i).Contains(p)){menuRow=i;choose=true;break;}
            }
            if(choose)
            {
                if(!Paused||menuRow!=HelpRow)sound.Play("ui_click");
                if(Paused)
                {
                    if(menuRow==0)Pause(false);
                    else if(menuRow==1)Restart();
                    else if(menuRow==HelpRow)OpenLesson();
                    else if(menuRow==3)Back();
                    else
                    {
                        int option=menuRow-pauseLabels.Length;
                        StormOptions.Toggle(option);
                        if(option==3)ApplyWindowOption();
                    }
                }
                else if(menuRow==0)Restart();
                else if(menuRow==1)Back();
                else {saved=GameSession.Save();menuRow=0;}
            }
            view.SetVerticesDirty();
        }
    }
}
