using System.Collections.Generic;
using UnityEngine;

namespace StormRoofRun
{
    public sealed class StormLibrary : ScriptableObject
    {
        public Briefings.BriefingContent briefing;
        public Texture2D atlas;
        public TextAsset map;
        public AudioClip[] clips;
        public Sprite seeds,keeper;
    }

    public static class StormOptions
    {
        public static readonly string[] names={"Reduce flashing","Reduce shake","Larger circles","Longer window","Keyboard assist"};
        static readonly bool[] values=new bool[5];
        public static bool Reduced => values[0];
        public static bool Still => values[1];
        public static bool Large => values[2];
        public static bool Long => values[3];
        public static bool Keys => values[4];
        public static bool Get(int i)=>values[i];
        public static void Load()
        {
            for(int i=0;i<values.Length;i++) values[i]=PlayerPrefs.GetInt("Storm."+names[i],i==4?1:0)!=0;
        }
        public static void Toggle(int i)
        {
            values[i]=!values[i];
            PlayerPrefs.SetInt("Storm."+names[i],values[i]?1:0);
            PlayerPrefs.Save();
        }
    }

    public sealed class StormSound
    {
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        readonly AudioSource music,rain,wind;
        readonly AudioSource[] fx=new AudioSource[10];
        readonly AudioLowPassFilter filter;
        int next;
        public StormSound(GameObject owner,StormLibrary lib,bool village)
        {
            foreach(var clip in lib.clips) clips.Add(clip.name,clip);
            AudioSource Source(string key=null)
            {
                var source=new GameObject(key??"Storm effect").AddComponent<AudioSource>();
                source.transform.SetParent(owner.transform,false);
                source.playOnAwake=false;
                if(key!=null) { source.loop=true;source.clip=clips[key];source.volume=0;source.Play(); }
                return source;
            }
            music=Source(village?"village_storm_intro_loop":"storm_run_loop");
            filter=music.gameObject.AddComponent<AudioLowPassFilter>();
            rain=Source("rain_loop");wind=Source("wind_loop");
            for (int i=0;i<fx.Length;i++) fx[i]=Source();
        }
        public void Mix(float slow,float weather=1,float level=1)
        {
            music.pitch=1-.15f*slow;
            filter.cutoffFrequency=Mathf.Lerp(22000,3000,slow);
            music.volume=.48f*level;
            rain.pitch=wind.pitch=1-.36f*slow;
            rain.volume=.36f*weather;
            wind.volume=.5f*weather;
        }
        public void Play(string name,float pitch=1)
        {
            var s=fx[next++%fx.Length];s.pitch=pitch;s.clip=clips[name];s.Play();
        }
        public void Reset()
        {
            foreach(var s in fx)s.Stop();
            music.Play();rain.Play();wind.Play();
        }
        public void Pause(bool pause)
        {
            void Toggle(AudioSource s) { if(pause)s.Pause();else s.UnPause(); }
            Toggle(music);Toggle(rain);Toggle(wind);
            foreach(var s in fx) Toggle(s);
        }
    }
}
