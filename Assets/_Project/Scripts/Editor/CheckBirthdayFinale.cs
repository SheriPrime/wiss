using System;
using System.Linq;
using BirthdayFinale;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;

public static class CheckBirthdayFinale
{
    [MenuItem("Tools/Wissgame/Check Birthday Finale")]
    public static void Run()=>Check(UnityEngine.Object.FindAnyObjectByType<FinaleDirector>());
    public static void Check(FinaleDirector d)
    {
        if(!d || !d.script || !d.opening || !d.cupboard || !d.markers || !d.furniture) throw new Exception("Open authored home");
        var maps=d.gameObject.scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Tilemap>());
        var floor=maps.Single(t=>t.name=="ground");
        var collision=maps.Single(t=>t.name=="collision");
        if(d.markers.GetComponentsInChildren<Transform>().Count(t=>t.name.StartsWith("CHAIR_"))!=4)throw new Exception("Expected four chairs");
        foreach(Spot id in Enum.GetValues(typeof(Spot)))
        {
            var t=d.markers.approaches[(int)id];
            if(!t || t.name!=id.ToString() || t.childCount!=1 || !floor.HasTile(floor.WorldToCell(t.position)) ||
               collision.HasTile(collision.WorldToCell(t.position))) throw new Exception("Invalid approach "+id);
        }
        var s=d.script;
        if(!s.lettering || d.markers.frame.Length!=12 || s.props.Length<90 || s.cow.Length<4 || !s.firefly || s.props.Any(x=>!x || x.pixelsPerUnit!=16 || x.texture.filterMode!=FilterMode.Point) ||
            s.voices.Any(x=>!x) || s.poses.Any(x=>!x) || s.portraits.Skip(1).Any(x=>!x)) throw new Exception("Missing art or audio");
        if(s.portraits[(int)Who.Hen]!=s.Get("HenRest"))throw new Exception("Hen portrait differs from stage");
        foreach(var point in d.markers.frame)
            if(point.x<12 || point.x>340 || point.y<12 || point.y>140)
                throw new Exception("Anchor outside composition "+point);
        foreach(string name in new[]{"Supper","Porch","Evening","Shutter","Stand","Frame","Streamers","Feast","Patina","Seat","Shade","KeeperBack","KeeperBackOffer","KeeperBackCheer"})
            if(!s.props.Any(p=>p.name==name))throw new Exception("Missing scenery "+name);
        foreach(string actor in new[]{"Keeper","Scout","Hen"})
            foreach(string action in new[]{"Rest","Offer","Speak","Blink","Laugh"})
                if(!s.props.Any(p=>p.name==actor+action))throw new Exception("Missing pose "+actor+action);
        if(!s.shots.Select(x=>x.beat).SequenceEqual(Enum.GetValues(typeof(Beat)).Cast<Beat>()))throw new Exception("Shot order");
        foreach(var shot in s.shots)
            if(shot.seconds<=0 || shot.sounds.Any(c=>!c.clip || c.at>=shot.seconds) ||
                shot.lines.Any(l=>string.IsNullOrWhiteSpace(l.text)) || (!string.IsNullOrEmpty(shot.gift) && (!shot.icon || !shot.giftProp)))
                throw new Exception("Invalid shot "+shot.beat);
    }
}
