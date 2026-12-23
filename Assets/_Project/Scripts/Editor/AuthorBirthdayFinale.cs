using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using BirthdayFinale;
using static BirthdayFinale.Beat;
using static BirthdayFinale.Spot;
using static BirthdayFinale.Who;

public static class AuthorBirthdayFinale
{
    public const string Home="Assets/_Project/Scenes/home.unity";
    const string Art="Assets/_Project/Art/Sprites/", Data="Assets/_Project/Data/BirthdayFinale", Audio="Assets/_Project/Audio/BirthdayFinale/";
    static T Load<T>(string path) where T:UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new Exception(path);
    static Sprite Picture(string key)=>Load<Sprite>(Art+key+".png");
    static AudioClip Clip(string key)=>Load<AudioClip>(Audio+key+".ogg");

    [MenuItem("Tools/Wissgame/Author Birthday Finale")]
    public static void Author()
    {
        var scene=SceneManager.GetSceneByName("home");
        if(!scene.isLoaded) scene=EditorSceneManager.OpenScene(Home,OpenSceneMode.Additive);
        if(Application.isPlaying || scene.isDirty) throw new Exception("Save home in Edit mode first.");
        var paths=System.IO.Directory.GetFiles(Art+"BirthdayFinale","*.png").OrderBy(x=>x).ToArray();
        foreach(var path in paths)
        {
            var t=(TextureImporter)AssetImporter.GetAtPath(path);
            t.textureType=TextureImporterType.Sprite;
            t.spriteImportMode=SpriteImportMode.Single;
            t.spritePixelsPerUnit=16;
            t.filterMode=FilterMode.Point;
            t.textureCompression=TextureImporterCompression.Uncompressed;
            t.mipmapEnabled=false;
            t.SaveAndReimport();
        }
        if(!AssetDatabase.IsValidFolder(Data))AssetDatabase.CreateFolder("Assets/_Project/Data","BirthdayFinale");
        string asset=Data+"/Party.asset";
        var s=AssetDatabase.LoadAssetAtPath<FinaleScript>(asset);
        if(!s){s=ScriptableObject.CreateInstance<FinaleScript>();AssetDatabase.CreateAsset(s,asset);}
        s.lettering=Load<Font>("Assets/TextMesh Pro/Fonts/Font_Timberfall.ttf");
        s.props=paths.Select(Load<Sprite>).ToArray();
        Sprite[] Sheet(string path)=>AssetDatabase.LoadAllAssetsAtPath(Art+path+".png").OfType<Sprite>().OrderBy(x=>x.name).ToArray();
        s.cow=Sheet("MilkMoon/CowSheet");
        s.firefly=Sheet("MilkMoon/Firefly")[0];
        s.poses=new[]{"chicken","Cocoa forager","Roof keeper"}.Select(n=>Load<Honeywick.VillagePoses>(Art+"VillagePoses/"+n+".asset")).ToArray();
        s.portraits=new Sprite[]{null,Picture("BirthdayFinale/HenRest"),Picture("CocoaCave/ForagerPortrait"),Picture("StormRoofRun/VillagerPortrait"),Picture("MilkMoon/CowPortrait")};
        s.dialogue=new NpcDialogue[]{null,Load<NpcDialogue>("Assets/_Project/Data/Dialogue/SO_Chicken.asset"),null,null,null};
        s.voices=new[]{"mew","cluck","hum","whistle","moo"}.Select(Clip).ToArray();
        s.room=Clip("room");s.tick=Clip("tick");
        s.shots=Story(s);
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssets();
        var root=scene.GetRootGameObjects().FirstOrDefault(g=>g.name=="Birthday finale");
        if(!root){root=new GameObject("Birthday finale",typeof(StageMarkers),typeof(FinaleDirector));SceneManager.MoveGameObjectToScene(root,scene);}
        var director=root.GetComponent<FinaleDirector>();
        director.opening=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<BirthdayMorning>()).Single();
        director.script=s;
        director.furniture=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Tilemap>()).Single(t=>t.name=="collision");
        director.cupboard=scene.GetRootGameObjects().Single(g=>g.name=="Empty cupboard").GetComponent<SpriteRenderer>();
        var m=director.markers=root.GetComponent<StageMarkers>();
        m.approaches=new Transform[Enum.GetValues(typeof(Spot)).Length];
        void Mark(Spot id,float x,float y,float ax,float ay)
        {
            var t=root.transform.Find(id.ToString());
            if(!t){t=new GameObject(id.ToString()).transform;t.parent=root.transform;new GameObject("Anchor").transform.parent=t;}
            t.position=new Vector3(ax,ay);
            t.GetChild(0).position=new Vector3(x,y);
            m.approaches[(int)id]=t;
        }
        Mark(FURNACE,-2.04f,.74f,-2.04f,.74f);
        Mark(TABLE,1.5f,.5f,1.5f,-1.49f);
        Mark(CAKE_SPOT,1.5f,.52f,1.5f,-1.49f);
        Mark(CHAIR_S,1.5f,-.34f,1.5f,-1.49f);
        Mark(CHAIR_W,.46f,.69f,-.5f,.5f);
        Mark(CHAIR_N,1.5f,1.72f,1.5f,2.2f);
        Mark(CHAIR_E,2.56f,.81f,3.5f,.5f);
        Mark(COW_SPOT,3.8f,-.66f,3.8f,-.66f);
        Mark(DOOR,.5f,-3.88f,.5f,-3);
        Mark(DOORSTEP,.5f,-4.26f,.5f,-3.68f);
        Mark(SHELF,-.38f,3.45f,-.38f,1.4f);
        Mark(PHOTO_SPOT,1.48f,2.97f,1.48f,2.4f);
        // Pixel positions on the illustrated set, indexed by Spot.
        m.frame=new Vector2[m.approaches.Length];
        void Pin(Spot id,int x,int y)=>m.frame[(int)id]=new Vector2(x,y);
        Pin(FURNACE,48,104);
        Pin(TABLE,165,105);
        Pin(CAKE_SPOT,165,97);
        Pin(CHAIR_W,86,100);
        Pin(CHAIR_N,165,62);
        Pin(CHAIR_E,242,98);
        Pin(CHAIR_S,165,131);
        Pin(COW_SPOT,305,94);
        Pin(DOOR,185,139);
        Pin(DOORSTEP,176,137);
        Pin(SHELF,278,24);
        Pin(PHOTO_SPOT,245,54);
        EditorUtility.SetDirty(director);EditorUtility.SetDirty(m);
        CheckBirthdayFinale.Check(director);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }

    static FinaleShot[] Story(FinaleScript script)
    {
        var shots=new List<FinaleShot>();
        Line Say(Who who,string text,bool bubble=false)=>new(){speaker=who,text=text,bubble=bubble};
        Line Think(string text)=>Say(Cat,text);
        FinaleShot shot=null;
        void Shot(Beat id,float seconds,params Line[] lines)
        {
            shots.Add(shot=new FinaleShot{beat=id,seconds=seconds,lines=lines,sounds=Array.Empty<Sound>()});
        }
        void Sfx(float at,string key,string caption="")
        {
            shot.sounds=shot.sounds.Append(new Sound{at=at,clip=Clip(key),caption=caption}).ToArray();
        }
        void Gift(string key,string text)
        {
            shot.icon=script.Get(key);
            shot.gift=text;
            Sfx(shot.seconds*.18f,"rustle","*rustle*");
            Sfx(shot.seconds*.45f,"sparkle");
        }

        Shot(A1,3.3f,Think("There. Just as I imagined it."));
        shot.music=Clip("cake_theme");
        Sfx(.65f,"chime","*ding*");
        Shot(A2,2.75f);
        for(int i=0;i<7;i++) Sfx(.18f+i*.37f,"step");
        Shot(A3,3.1f,Think("One cake. Four chairs."));
        Sfx(1.63f,"clink","*clink*");
        Shot(A4,3.4f,Think("I wish someone would start the tune."));
        shot.silence=true;
        Sfx(.48f,"photo");
        Shot(A5,2.4f,Think("...Was that the door?"));
        Sfx(.1f,"knock","*knock knock knock*");
        Shot(A6,2.1f,Think("Hello...?"));
        Sfx(.22f,"step"); Sfx(.61f,"step"); Sfx(1,"step");
        Shot(A7,2.2f);
        Sfx(.45f,"creak","*creak*"); Sfx(1.58f,"chime");
        Shot(A8,5.1f,Say(All,"Happy birthday!"),Say(Cow,"Moo!"),Think("You came!"));
        shot.music=Clip("party_theme");
        Sfx(.1f,"cheer","*cheers*");
        Shot(B1,3.1f,Say(Hen,"Of course we came. Scoot over!"));
        Sfx(1.85f,"scrape","*scritch*");
        Shot(B2,2.7f,Say(Villager,"Mind the doorframe, dear."));
        for(int i=0;i<5;i++) Sfx(.38f+i*.38f,"step");
        Shot(B3,2.1f);
        Sfx(.42f,"scrape","*chairs scoot*");
        Shot(B4,4.9f,Say(Cow,"Mmmmoo."),Say(Villager,"She likes the view from up there."));
        Sfx(.28f,"scrape");
        Shot(B5,2.8f,Think("Not a single empty chair."));
        Shot(C0,2.2f,Say(Hen,"Presents first! Hen’s rules."));
        Shot(C1,8.2f,Say(Hen,"Remember those eggs you kept warm?"),Say(Hen,"This one’s been asking for you."),Think("Hello, Sunny."));
        Gift("Sunny0","A tiny chick named Sunny");
        Sfx(4.15f,"peep","*peep peep*");
        Shot(C2,9.8f,Say(Forager,"I brought you a little light."),Think("You went back into the cave?"),Say(Forager,"Just a little way. It was easier this time."));
        Gift("Lantern0","A glow-cap lantern");
        Shot(C3,8.6f,Say(Villager,"Every roof held, thanks to you."),Say(Villager,"I saved a plank for this."),Say(Villager,"And some seeds for spring."));
        Gift("Sign","A carved sign and spring seeds");
        Shot(C4,10.8f,Say(Cow,"Moooo."),Say(Villager,"She’s been saving moonlight all season."),Say(Forager,"She says, “Sweet dreams, kind friend.”"));
        Gift("Bottle","A bottle of Moon Milk");
        Sfx(6.4f,"chime","*tiny bells*");
        Shot(C5,4,Think("I don’t know what to say."),Say(Hen,"Say ‘cake’!"));
        Shot(D1,3.1f,Say(Villager,"One candle for each friend."));
        Sfx(.34f,"scratch","*scratch*"); Sfx(.72f,"whoosh","*whoosh*");
        Shot(D2,1.8f);
        Shot(D3,4.2f,Think("I wish for more days like this one."));
        Sfx(.82f,"photo");
        Shot(D4,3.3f);
        Sfx(.96f,"puff","*puff*"); Sfx(1.25f,"puff","*huff*"); Sfx(2.22f,"cheer","*cheers*");
        Shot(D5,4.8f);
        Sfx(.36f,"cut","*slice*");
        for(int i=0;i<4;i++) Sfx(1.48f+.93f*i,"clink",i==0?"*clink*":"");
        Shot(D6,3.7f,Think("A friend to share the first slice... turns out, four."));

        Shot(E1,4,Say(Hen,"Ahem! I’ll start us off.",true));
        shot.music=Clip("birthday");
        Shot(E2,6,Say(Hen,"Is that first slice mine?",true),Say(Cat,"I saved it for you.",true));
        Shot(E3,6,Say(Forager,"Can we do this again?",true),Say(Cat,"You mean next year?",true));
        Shot(E4,6,Say(Villager,"I was thinking tomorrow.",true),Say(Hen,"I’ll bring the eggs!",true));
        Shot(E5,6,Say(Cow,"Moooo!",true),Say(Forager,"She’ll bring the milk.",true),Say(Cat,"Then it’s a date!",true));
        Shot(E6,2.9f,Say(All,"Hooray!",true));
        shot.music=Clip("party_theme"); Sfx(.16f,"pop","*pop*"); Sfx(.48f,"cheer","*cheers*");
        Shot(F1,5.7f);
        Sfx(1.84f,"clink","*clink*"); Sfx(3.52f,"peep","*peep*");
        Shot(F2,5.2f,Think("Four chairs... every one of them full."),Think("Best birthday ever."));
        Shot(F3,5);
        Sfx(.72f,"photo");
        Shot(F4,4.6f);
        shot.music=Clip("end_sting");
        Shot(G,7.5f);
        shot.silence=true;
        Sfx(4,"peep","*peep*");
        foreach(var cue in shots)
        {
            var beat=cue.beat;
            cue.bunting=beat>=E1 && beat<=F3;
            cue.fireflies=beat>=C4 && beat<=F3;
            cue.confetti=beat>=E6 && beat<=F3;
            if(beat>=C1 && beat<=C4)
                cue.giftProp=beat==C1 ? script.Get("Basket") : cue.icon;
            string pose=beat switch {
                A1=>"Lift", C4=>"Tears",
                D3=>"Wish", D4=>"Blow", D5=>"Cut", E6=>"Cheer", _=>null
            };
            if(pose!=null) cue.catPose=script.Get("Cat"+pose);
            cue.poseStart=beat==C4?.66f:0;
        }
        return shots.ToArray();
    }
}
