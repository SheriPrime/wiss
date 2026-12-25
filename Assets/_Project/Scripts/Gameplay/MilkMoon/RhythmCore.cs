using System;
using UnityEngine;
namespace MilkMoon
{
    public sealed class CalmMeter
    {
        public float Value {get;private set;}
        public int Tier => Value>=80?3:Value>=55?2:Value>=30?1:0;
        public event Action<float> OnCalmChanged;
        public event Action<int> OnTierChanged;
        public CalmMeter(float start) { Value=Mathf.Clamp(start,0,100); }
        public void Add(float amount) { int old=Tier;Value=Mathf.Clamp(Value+amount,0,100);OnCalmChanged?.Invoke(Value);if(old!=Tier)OnTierChanged?.Invoke(Tier); }
    }
    public sealed class ComboCounter
    {
        public int Combo {get;private set;} public int MaxCombo {get;private set;}
        public void Apply(Grade grade) { Combo=grade==Grade.Miss?0:Combo+1; MaxCombo=Math.Max(MaxCombo,Combo); }
    }
    public struct Judgement { public int index; public Direction direction; public Grade grade; public bool tail; }
    // Deterministic scoring model; input, audio and rendering are adapters, not clocks.
    public sealed class HitJudge
    {
        public readonly SongPattern Song;
        public readonly CalmMeter Calm;
        public readonly ComboCounter Combo=new ComboCounter();
        public readonly byte[] Status; // 0 pending, 1 holding, 2 complete, 3 missed
        public readonly double[] ResolvedAt;
        public readonly float PerfectWindow, GoodWindow;
        public readonly bool TapOnly;
        public int ResolvedHeads {get;private set;}
        public event Action<Judgement> Judged;
        int previousHeld;
        public HitJudge(SongPattern song,int wheat,bool relaxed,bool tapOnly)
        { Song=song; Calm=new CalmMeter(StartingCalm(wheat)); Status=new byte[song.notes.Count];ResolvedAt=new double[Status.Length];PerfectWindow=relaxed?.105f:.070f;GoodWindow=relaxed?.225f:.150f;TapOnly=tapOnly; }
        public bool Complete {get { if(ResolvedHeads!=Status.Length)return false;for(int i=0;i<Status.Length;i++)if(Status[i]==1)return false;return true; } }
        public static float StartingCalm(int wheat) => 10+5*Mathf.Clamp(wheat,1,3);
        public static float Gain(Grade grade) => grade==Grade.Perfect?1.2f:grade==Grade.Good?.5f:-.3f;
        public void Step(double now,int held)
        {
            int pressed=held & ~previousHeld;
            int released=previousHeld & ~held;
            for(int i=0;i<Status.Length;i++)
            {
                var n=Song.notes[i];
                if(Status[i]==0 && now>n.hitTime+GoodWindow+1e-7) Head(i,Grade.Miss,now);
                if(Status[i]==1)
                {
                    double end=n.hitTime+n.holdSeconds;
                    if(now>=end) Tail(i,Grade.Perfect,now);
                    else if((released&(1<<(int)n.dir))!=0) Tail(i,end-now<=PerfectWindow+1e-7?Grade.Perfect:Grade.Good,now);
                }
            }
            for(int d=0;d<4;d++) if((pressed&(1<<d))!=0)
                for(int i=0;i<Status.Length;i++)
                {
                    var n=Song.notes[i]; double delta=Math.Abs(now-n.hitTime);
                    if(Status[i]==0 && (int)n.dir==d && delta<=GoodWindow+1e-7) { Head(i,delta<=PerfectWindow+1e-7?Grade.Perfect:Grade.Good,now);break; }
                }
            previousHeld=held;
        }
        void Head(int i,Grade grade,double now)
        {
            var n=Song.notes[i]; bool holding=n.holdSeconds>0 && grade!=Grade.Miss;
            Status[i]=grade==Grade.Miss?(byte)3:holding?(byte)1:(byte)2;ResolvedAt[i]=grade==Grade.Miss?n.hitTime+GoodWindow:now;ResolvedHeads++;
            Calm.Add(Gain(grade));Combo.Apply(grade);Judged?.Invoke(new Judgement{index=i,direction=n.dir,grade=grade});
            if(holding&&TapOnly)Tail(i,grade,now);
        }
        void Tail(int i,Grade grade,double now)
        {
            if(Status[i]!=1)return;
            Status[i]=2;ResolvedAt[i]=now;Calm.Add(Gain(grade)*.5f);Judged?.Invoke(new Judgement{index=i,direction=Song.notes[i].dir,grade=grade,tail=true});
        }
        public void Resume(double now,int held) { for(int i=0;i<Status.Length;i++) if(Status[i]==1 && (held&(1<<(int)Song.notes[i].dir))==0)Tail(i,Grade.Good,now);previousHeld=held; }
    }
    public static class RhythmInput
    {
        public static int Held => (Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0) | (Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?2:0) | (Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?4:0) | (Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?8:0);
    }
}
