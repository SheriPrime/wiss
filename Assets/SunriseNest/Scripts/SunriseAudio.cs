using System.Collections.Generic;
using UnityEngine;
using M=MilkMoon.MilkMoonSettings;

namespace SunriseNest
{
    public sealed class SunriseAudio : MonoBehaviour
    {
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        public AudioSource effects;
        public AudioSource[] loops;
        public void Begin(SunriseLibrary library)
        {
            foreach(var clip in library.clips)clips.Add(clip.name,clip);
            double start=AudioSettings.dspTime+.15;
            foreach(var source in loops)source.PlayScheduled(start);
        }
        public void Play(string name,float gain=.65f)=>effects.PlayOneShot(clips[name],M.Sfx*gain);
        public void Freeze(bool frozen)
        {
            foreach(var source in loops)
                if(frozen)source.Pause();else source.UnPause();
            if(frozen)effects.Pause();else effects.UnPause();
        }
        public void Mix(int score,bool paused)
        {
            for(int i=0;i<loops.Length;i++)
            {
                float target=i==3?M.Ambience*.32f:M.Music*(i==0?.55f:i==1?Mathf.Clamp01(score/3f)*.42f:Mathf.Clamp01((score-3)/4f)*.34f);
                loops[i].volume=Mathf.MoveTowards(loops[i].volume,paused?target*.35f:target,Time.unscaledDeltaTime*.4f);
            }
        }
    }
}
