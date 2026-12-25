using UnityEngine;
using TMPro;
namespace MilkMoon
{
    [CreateAssetMenu(menuName="Milk Moon/Assets")]
    public class MilkMoonAssets:ScriptableObject
    {
        public SongPattern song;
        public Briefings.BriefingContent briefing;
        public TMP_FontAsset font;
        public Sprite[] cow, firefly, fireflyBig, ringsHit, ripples, stars, grass, buckets, arrows;
        public Sprite ring, moon, moonGlow, sky, calmSky, farHill, nearHill, sparkle, trail, holdTrail, bucketGlow, milkDrop, milk, moonMilk, card, button, barFrame, barFill, portrait;
        public AudioClip[] notesPerfect,notesGood;
        public AudioClip miss,tier,sigh,fill,complete,click,confirm,hold,crickets,breeze;
        public Item[] catalog;
        public int milkId=2,wheatId=4,moonMilkId=5;
        public int StackLimit(int id) {foreach(var item in catalog)if(item!=null&&item.itemID==id)return Mathf.Max(1,item.maxStack);return 0;}
        public static MilkMoonAssets Load()=>Resources.Load<MilkMoonAssets>("MilkMoonAssets");
    }
}
