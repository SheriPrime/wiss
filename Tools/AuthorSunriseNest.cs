using System;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace SunriseNest
{
    // One-time migration of the original coop shell. No scene construction in Play Mode.
    public sealed class AuthorSunriseNest
    {
        const string Root="Assets/SunriseNest/";
        readonly Dictionary<string,Sprite[]> sprites=new Dictionary<string,Sprite[]>();
        SunriseNestGameManager game;
        SunriseView view;
        Material ray;
        MilkMoon.MilkMoonAssets shared;
        readonly Color ink=new Color32(74,47,39,255);
        Transform root;
        public static string Main()
        {
            var scene=SceneManager.GetActiveScene();
            if(Application.isPlaying||scene.isDirty||scene.name!="SunriseNest")throw new Exception("Open the saved SunriseNest scene first");
            var game=Object.FindAnyObjectByType<SunriseNestGameManager>();
            if(game.view) return "Already authored. Edit the existing round groups directly.";
            new AuthorSunriseNest{game=game,shared=game.library.shared}.Populate();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save SunriseNest");
            return "Saved three editable layouts, coop, actors, effects, audio and HUD";
        }
        public static void AssignHen(SunriseNestGameManager game,SunriseView view)
        {
            view.henPoses=AssetDatabase.LoadAssetAtPath<Honeywick.VillagePoses>(VillageRoamerEditor.PosePath("chicken"));
            view.hen.sprite=view.henPoses.idle[0];
            view.hen.flipX=true;
            view.hen.transform.localScale=Vector3.one*2.5f;
            game.panel.portrait.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/Art/Sprites/Characters/Chicken/FacesetWhite.png");
        }

        public static void UpdateHen()
        {
            var scene=SceneManager.GetActiveScene();
            if(Application.isPlaying||scene.isDirty||scene.name!="SunriseNest")throw new Exception("Open saved SunriseNest");
            var game=Object.FindAnyObjectByType<SunriseNestGameManager>();
            AssignHen(game,game.view);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        void Import()
        {
            var factory=new SpriteDataProviderFactories();
            factory.Init();
            foreach(var t in game.library.textures)
            {
                var name=t.name;
                string path=AssetDatabase.GetAssetPath(t);
                int count=name switch {
                    "egg_sheet" or "hen_sheet"=>6,"chick_sheet" or "jar_glint"=>4,
                    "mirror_sheet" or "mirror_outline_sheet"=>24,"hatch_puff"=>5,"dust_mote"=>2,"feather"=>3,_=>1};
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                var settings=new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType=SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                if(count>1)
                {
                    importer.spriteImportMode=SpriteImportMode.Multiple;
                    var provider=factory.GetSpriteEditorDataProviderFromObject(importer);
                    provider.InitSpriteEditorDataProvider();
                    var old=provider.GetSpriteRects();
                    var frames=new SpriteRect[count];
                    int w=t.width/count;
                    for(int i=0;i<count;i++)
                    {
                        string key=name+"_"+i.ToString("D2");
                        var prior=old.FirstOrDefault(r=>r.name==key);
                        frames[i]=new SpriteRect{name=key,rect=new Rect(i*w,0,w,t.height),alignment=SpriteAlignment.Center,
                            pivot=Vector2.one*.5f,spriteID=prior!=null?prior.spriteID:GUID.Generate()};
                    }
                    provider.SetSpriteRects(frames);
                    provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(frames.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));
                    provider.Apply();
                }
                importer.SaveAndReimport();
                var loaded=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.rect.x).ToArray();
                if(loaded.Length!=count)throw new Exception("Sprite count for "+name+": "+loaded.Length);
                sprites[name]=loaded;
            }
            string mat=Root+"Art/DirectBeam.mat";
            ray=AssetDatabase.LoadAssetAtPath<Material>(mat);
            if(!ray)
            {
                ray=new Material(game.library.lightMaterial);
                ray.SetFloat("_Ray",1);
                AssetDatabase.CreateAsset(ray,mat);
            }
        }
        Sprite Frame(string name)=>sprites[name][0];
        Transform Group(string name,Transform parent=null,float x=0,float y=0)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=new Vector3(x,y,0);
            return t;
        }
        SpriteRenderer Place(Transform parent,string name,string art,int order,float x=0,float y=0,bool light=false)
        {
            var s=Group(name,parent,x,y).gameObject.AddComponent<SpriteRenderer>();
            s.sortingOrder=order;
            s.sprite=Frame(art);
            if(light)s.sharedMaterial=art=="beam_tile"?ray:game.library.lightMaterial;
            return s;
        }
        BoxCollider2D Solid(Transform t,float w,float h,float y=0)
        {
            var box=t.gameObject.AddComponent<BoxCollider2D>();
            box.size=new Vector2(w,h);
            box.offset=new Vector2(0,y);
            return box;
        }
        void Populate()
        {
            Import();
            view=game.view=game.gameObject.AddComponent<SunriseView>();
            view.eggs=sprites["egg_sheet"];view.chicks=sprites["chick_sheet"];
            view.plates=sprites["mirror_sheet"];view.edges=sprites["mirror_outline_sheet"];
            view.sparkles=sprites["jar_glint"];view.puffs=sprites["hatch_puff"];
            var coop=Group("Coop");
            view.room=Place(coop,"Floor, straw and rafters","coop_room",-30);
            view.room.color=new Color(1,.91f,.9f);
            var window=Group("Window",coop,-.6f,4.75f);
            Place(window,"Dawn sky","window_sky_cool",-29).transform.localScale=new Vector3(90,1,1);
            view.sky=Place(window,"Golden sky","window_sky_gold",-28);
            view.sky.transform.localScale=new Vector3(90,1,1);
            view.sky.color=new Color(1,1,1,.12f);
            view.disc=Place(window,"Sun","sun_disc",-27,-.85f,-1.05f);
            Place(window,"Window frame","window_frame",-26);
            view.origin=Group("Beam origin",window,0,-2.25f);
            view.pool=Place(window,"Morning glow","window_light_pool",-24,0,-2.35f,true);
            view.pool.transform.localScale=new Vector3(2.6f,1.6f,1);
            view.pool.color=new Color(1,1,1,.32f);
            view.hen=Place(coop,"Hen","hen_sheet",5,10.6f,1);
            AssignHen(game,view);
            var walls=Group("Walls",coop);
            Solid(Group("North",walls,0,3.1f),31,1);
            Solid(Group("South",walls,0,-8.6f),31,1);
            Solid(Group("West",walls,-14.8f,-2),1,14);
            Solid(Group("East",walls,14.8f,-2),1,14);
            game.cat.transform.position=new Vector3(-1.7f,.75f,0);
            PrefabUtility.RecordPrefabInstancePropertyModifications(game.cat.transform);
            var layouts=Group("Rounds");
            view.rounds=game.library.rounds.Select((r,i)=>Layout(layouts,r,i)).ToArray();
            var effects=Group("Light and effects");
            view.shadow=Place(effects,"Cloud shadow","cloud_shadow",25);
            view.shadow.transform.localScale=new Vector3(4,3,1);
            view.shadow.enabled=false;
            SpriteRenderer[] Pool(string name,string id,int count,int order,bool glow)
            {
                var group=Group(name,effects);
                return Enumerable.Range(0,count).Select(i=>{
                    string art=id=="dust_mote"&&glow&&i%5==0?"feather":id;
                    var sprite=Place(group,art+" "+(i+1),art,order,0,0,glow);
                    sprite.enabled=false;
                    return sprite;
                }).ToArray();
            }
            view.beams=Pool("Sunbeams","beam_tile",64,20,true);
            view.dust=Pool("Dust and feathers","dust_mote",12,23,true);
            view.dots=Pool("Beam assist","dust_mote",32,21,false);
            var sound=game.sound=Group("Music and sounds").gameObject.AddComponent<SunriseAudio>();
            AudioSource Source(string name)
            {
                var source=Group(name,sound.transform).gameObject.AddComponent<AudioSource>();
                source.playOnAwake=false;
                return source;
            }
            sound.effects=Source("Effects");
            sound.loops=new[]{"sn_morning_base","sn_morning_pad","sn_morning_chimes","coop_morning_loop"}.Select(name=>{
                var source=Source(name);
                source.clip=game.library.clips.Single(c=>c.name==name);
                source.loop=true;
                source.volume=0;
                return source;
            }).ToArray();
            foreach(var button in game.panel.buttons)
            {
                button.image.sprite=shared.card;
                button.image.color=new Color32(255,221,148,255);
                button.image.pixelsPerUnitMultiplier=4;
            }
            Hud();
            game.panel.transform.root.name="Pause, settings and results";
            game.loader.name="Scene transition";
            SunriseSceneEditor.Preview(game,1,true);
            AssetDatabase.SaveAssets();
        }
        RoundLayout Layout(Transform parent,RoundDefinition r,int index)
        {
            var group=Group("Round "+(index+1)+" - "+r.title,parent);
            var layout=group.gameObject.AddComponent<RoundLayout>();
            layout.mirrors=r.mirrors.Select((p,i)=>{
                var plate=Place(group,"Mirror "+(i+1),"mirror_sheet",4,p.position.x,p.position.y);
                var mirror=plate.gameObject.AddComponent<Mirror>();
                mirror.game=game;mirror.index=i;mirror.startStep=p.startAngle/15;
                mirror.plate=plate;
                mirror.outline=Place(plate.transform,"Highlight","mirror_outline_sheet",3);
                mirror.outline.enabled=false;
                plate.sprite=view.plates[mirror.startStep];
                var trigger=plate.gameObject.AddComponent<CircleCollider2D>();
                trigger.radius=game.library.reach-.3f;trigger.isTrigger=true;
                return mirror;
            }).ToArray();
            layout.jars=r.jars.Select(j=>{
                var jar=Place(group,"Prism jar","prism_jar",3,j.position.x,j.position.y);
                Solid(jar.transform,1.4f,1.6f);
                return jar.transform;
            }).ToArray();
            layout.glints=layout.jars.Select(j=>Place(j,"Glint","jar_glint",22,0,.25f,true)).ToArray();
            layout.blockers=r.blockers.Select(b=>{
                var block=Place(group,"Hay bale","hay_bale",4,b.center.x,b.center.y);
                block.transform.localScale=new Vector3(b.width/2,b.height/1.5f,1);
                return Solid(block.transform,2,1.5f);
            }).ToArray();
            layout.nests=r.eggs.Select((p,i)=>{
                var t=Group("Nest "+(i+1),group,p.x,p.y);
                Place(t,"Straw bed","nest",-4,0,-.38f);
                Place(t,"Front straw","nest_front",2,0,-.38f);
                Solid(t,2.65f,1.4f,-.38f);
                var nest=new RoundLayout.Nest{target=t,bird=Place(t,"Egg and chick","egg_sheet",0),
                    glow=Place(t,"Warmth","window_light_pool",19,0,0,true),puff=Place(t,"Hatching","hatch_puff",22)};
                nest.puff.enabled=false;
                nest.glow.color=new Color(1,1,1,0);
                return nest;
            }).ToArray();
            return layout;
        }
        RectTransform Rect(string name,Transform parent,float x,float y,float w,float h)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);
            r.sizeDelta=new Vector2(w,h);
            r.anchoredPosition=new Vector2(x,y);
            return r;
        }
        Image ImageAt(string name,Sprite sprite,float x,float y,float w,float h)
        {
            var image=Rect(name,root,x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.sprite=sprite;
            if(sprite==shared.card)
            {
                image.type=Image.Type.Sliced;
                image.pixelsPerUnitMultiplier=4;
                var edge=image.gameObject.AddComponent<Outline>();
                edge.effectColor=ink;
                edge.effectDistance=new Vector2(1,-1);
            }
            return image;
        }
        TMP_Text Label(string name,Transform parent,float x,float y,float w,float h,float size)
        {
            var t=Rect(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font=shared.font;
            t.fontSize=size;
            t.wordSpacing=15;
            t.color=ink;
            t.raycastTarget=false;
            t.alignment=TextAlignmentOptions.Center;
            t.textWrappingMode=TextWrappingModes.NoWrap;
            t.text=name;
            return t;
        }
        TMP_Text Card(string label,float x,float y,float w,float h,float size)
            =>Label(label,ImageAt(label,shared.card,x,y,w,h).transform,0,0,w,h,size);
        void Hud()
        {
            var canvas=new GameObject("Gameplay HUD",typeof(RectTransform)).AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=Camera.main;
            canvas.sortingOrder=40;
            var rect=(RectTransform)canvas.transform;
            rect.sizeDelta=new Vector2(480,270);
            rect.localScale=Vector3.one/16;
            rect.position=Vector3.back*2;
            root=rect;
            var hud=game.hud=canvas.gameObject.AddComponent<SunriseHud>();
            ImageAt("Morning",shared.card,-189,113,92,34);
            ImageAt("Sun",Frame("sun_disc"),-220,113,16,16);
            ImageAt("Daylight",Frame("ui_sun_bar_frame"),-180,119,58,5);
            hud.bar=ImageAt("Progress",Frame("ui_sun_bar_fill"),-180,119,58,5);
            hud.bar.type=Image.Type.Filled;
            hud.bar.fillMethod=Image.FillMethod.Horizontal;
            hud.clock=Label("1:00",root,-181,106,54,13,10);
            hud.title=Card("ROUND 1",0,119,80,24,10);
            ImageAt("Hatched",shared.card,204,118,62,26);
            ImageAt("Egg",Frame("ui_egg_icon"),188,118,12,12);
            hud.score=Label("0 / 2",root,212,118,36,20,10);
            hud.hint=Label("Turn the mirrors (E) so every egg sits in the sunbeam.",ImageAt("Hint",null,-89,-122,302,18).transform,0,0,298,18,8);
            hud.hint.transform.parent.GetComponent<Image>().color=new Color32(74,47,39,224);
            hud.hint.color=new Color32(255,248,238,255);
            hud.prompt=Card("E  Turn mirror",0,0,88,18,7);
            hud.fade=ImageAt("Fade",null,0,0,480,270);
            hud.caption=Card("",0,18,190,32,10);
        }
    }
}
