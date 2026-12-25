using System;
using UnityEngine;

namespace SunriseNest
{
    public sealed class SunriseLibrary : ScriptableObject
    {
        public RoundDefinition[] rounds;
        public Briefings.BriefingContent briefing;
        public Texture2D[] textures;
        public AudioClip[] clips;
        public MilkMoon.MilkMoonAssets shared;
        public Material lightMaterial;
        public int eggId=1;
        public int[] rewards={1,2,3,4};
        public float reach=1.4f,repeatDelay=.35f,repeatRate=4;
        public Item Egg=>Array.Find(shared.catalog,i=>i&&i.itemID==eggId);
        public bool Ready=>shared&&shared.font&&Egg&&lightMaterial&&rounds?.Length==3&&Array.TrueForAll(rounds,r=>r)
            &&textures?.Length==25&&Array.TrueForAll(textures,t=>t)&&clips?.Length==19&&Array.TrueForAll(clips,c=>c);
    }
}
