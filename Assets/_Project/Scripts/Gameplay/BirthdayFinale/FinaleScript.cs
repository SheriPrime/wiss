using System;
using System.Collections.Generic;
using UnityEngine;

namespace BirthdayFinale
{
    public enum Beat { A1,A2,A3,A4,A5,A6,A7,A8,B1,B2,B3,B4,B5,C0,C1,C2,C3,C4,C5,D1,D2,D3,D4,D5,D6,E1,E2,E3,E4,E5,E6,F1,F2,F3,F4,G }
    public enum Who { Cat, Hen, Forager, Villager, Cow, Sunny, All }
    [Serializable] public class Line
    {
        public Who speaker;
        public string text;
        public bool bubble;
    }
    [Serializable] public class Sound
    {
        public float at;
        public AudioClip clip;
        public string caption;
    }
    [Serializable] public class FinaleShot
    {
        public Beat beat;
        [Min(.1f)] public float seconds;
        public Line[] lines;
        public Sound[] sounds;
        public AudioClip music;
        public bool silence;
        public string gift;
        public Sprite icon;
        [Header("Staging")]
        public Sprite catPose;
        [Range(0,1)] public float poseStart;
        public Sprite giftProp;
        [Range(0,1)] public float handoffStart = .22f;
        public bool bunting, fireflies, confetti;
    }
    public sealed class FinaleScript : ScriptableObject
    {
        public FinaleShot[] shots;
        public Font lettering;
        public Sprite firefly;
        public Sprite[] props, portraits, cow;
        public Honeywick.VillagePoses[] poses;
        public AudioClip[] voices;
        public AudioClip room, tick;
        public NpcDialogue[] dialogue;
        [NonSerialized] Dictionary<string,Sprite> byName;
        void OnValidate() => byName = null;
        public Sprite Get(string key)
        {
            if (byName == null)
            {
                byName = new Dictionary<string,Sprite>();
                foreach (var sprite in props) byName.Add(sprite.name,sprite);
            }
            return byName[key];
        }
    }
}
