using System;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using TMPro;
using CocoaCave;

namespace CocoaCave
{
    public static class AuthorCocoaCave
    {
        const string Root=ProjectAssetPaths.Root, ScenePath=Root+"Scenes/CocoaCave.unity";
        static readonly System.Random rng = new System.Random(302);
        static Material unlit;
        static CaveGameManager game;
        static T Load<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(path);
        static Sprite S(string name) => Load<Sprite>(ProjectAssetPaths.Art("CocoaCave", name));
        static Sprite[] Frames(string name) => AssetDatabase.LoadAllAssetsAtPath(ProjectAssetPaths.Art("CocoaCave", name)).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        static GameObject G(string name,Transform parent=null,float x=0,float y=0)
        {
            var g=new GameObject(name);
            g.transform.SetParent(parent,false);
            g.transform.localPosition=new Vector3(x,y);
            return g;
        }
        static SpriteRenderer Draw(string name,Sprite sprite,Transform parent,float x,float y,int order)
        {
            var sr=G(name,parent,x,y).AddComponent<SpriteRenderer>();
            sr.sharedMaterial=unlit;
            sr.sprite=sprite;
            sr.sortingOrder=order;
            return sr;
        }
        static void Trigger(GameObject g,float w,float h)
        {
            var box=g.AddComponent<BoxCollider2D>();
            box.isTrigger=true;
            box.size=new Vector2(w,h);
        }
        static GameObject Prefab(string path) => (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(path));
        public static string Author()
        {
            if(EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty) throw new Exception("Save edits before authoring.");
            unlit=Load<Material>("Assets/_Project/Art/Materials/Mat_PixelSprites.mat");
            if(!unlit || Frames("cave_wall_tiles").Length!=24) throw new Exception("Check sprite imports");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            game=G("Glowing Cave of Cocoa").AddComponent<CaveGameManager>();
            game.briefing=Load<Briefings.BriefingContent>(Root+"Data/Briefing/CocoaCave.asset");
            if(!game.briefing)throw new Exception("Missing cave tutorial");
            Terrain();
            Features();
            Player();
            Hud();
            EditorSceneManager.SaveScene(scene,ScenePath);
            var scenes=EditorBuildSettings.scenes.ToList();
            if(!scenes.Any(s=>s.path==ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath,true));
            EditorBuildSettings.scenes=scenes.ToArray();
            var moon=MilkMoon.MilkMoonAssets.Load();
            var items=new[]{ItemPrefab("Cocoa Pod",6,"ui_pod_counter_icon"),ItemPrefab("Chocolate",7,"chocolate")};
            moon.catalog=moon.catalog.Where(i=>i.itemID!=6 && i.itemID!=7).Concat(items).ToArray();
            EditorUtility.SetDirty(moon);
            foreach(string name in new[]{"home","EnterLobby"})
            {
                var world=EditorSceneManager.OpenScene(Root+"Scenes/"+name+".unity");
                foreach(var dict in UnityEngine.Object.FindObjectsByType<ItemDictionary>(FindObjectsInactive.Include))
                {
                    foreach(var item in items) if(!dict.itemPrefabs.Any(i=>i.itemID==item.itemID)) dict.itemPrefabs.Add(item);
                    EditorUtility.SetDirty(dict);
                }
                if(name=="EnterLobby")
                {
                    var camera=Camera.main;
                    var original=camera.transform.position;
                    Village();
                    camera.transform.position=original;
                }
                EditorSceneManager.SaveScene(world);
            }
            AssetDatabase.SaveAssets();
            return "CocoaCave saved";
        }
        static Item ItemPrefab(string name,int id,string sprite)
        {
            string path=Root+"Prefabs/Items/"+name.Replace(" ", "")+".prefab";
            var existing=Load<GameObject>(path);
            if(existing) return existing.GetComponent<Item>();
            var obj=Prefab("Assets/_Project/Prefabs/Items/Milk.prefab");
            obj.name=name;
            var item=obj.GetComponent<Item>();
            item.itemID=id;item.itemName=name;item.maxStack=99;item.quantity=1;
            if(obj.TryGetComponent<Image>(out var ui))ui.sprite=S(sprite);
            if(obj.TryGetComponent<SpriteRenderer>(out var render))render.sprite=S(sprite);
            var result=PrefabUtility.SaveAsPrefabAsset(obj,path);
            UnityEngine.Object.DestroyImmediate(obj);
            return result.GetComponent<Item>();
        }
        static void Village()
        {
            var prior=UnityEngine.Object.FindAnyObjectByType<ForagerInteractable>();
            if(prior)
            {
                prior.face.sortingOrder=-2;
                UnityEngine.Object.FindAnyObjectByType<CaveEntrance>().transform.Find("Dropped lantern").GetComponent<SpriteRenderer>().sortingOrder=-1;
                return;
            }
            var cow=UnityEngine.Object.FindAnyObjectByType<MilkMoon.CowInteractable>();
            var f=G("Cocoa forager",null,-25.5f,15.25f).AddComponent<ForagerInteractable>();
            f.face=Draw("Forager",S("forager"),f.transform,0,.125f,-2);
            f.face.sortingLayerName="player";
            f.face.transform.localScale=Vector3.one*.5f;
            Trigger(f.gameObject,2,2);
            var body=f.gameObject.AddComponent<CapsuleCollider2D>();
            body.size=new Vector2(.78f,1.04f);body.offset=Vector2.up*.125f;
            VillageRoamerEditor.Configure(f.gameObject,GameObject.FindWithTag("Player").transform);
            var menus=Prefab("Assets/_Project/Prefabs/UI/MilkMoonMenus.prefab");
            menus.transform.SetParent(cow.panel.transform.parent.parent,false);
            f.panel=menus.GetComponentInChildren<MilkMoon.ModalPanel>(true);
            f.panel.portrait.sprite=S("forager_portrait");
            f.panel.message.fontSize=7;
            PrefabUtility.RecordPrefabInstancePropertyModifications(f.panel.portrait);
            PrefabUtility.RecordPrefabInstancePropertyModifications(f.panel.message);
            var door=G("Old cave",null,-22.5f,17.5f).AddComponent<CaveEntrance>();
            door.forager=f;door.loader=cow.loader;
            Trigger(door.gameObject,1.9f,1.5f);
            door.GetComponent<BoxCollider2D>().offset=Vector2.down*.9f;
            var mouth=Draw("Cave mouth",S("cave_mouth"),door.transform,0,.89f,-1);
            mouth.sortingLayerName="player";
            mouth.gameObject.AddComponent<BoxCollider2D>().size=new Vector2(2.875f,2.375f);
            Draw("Dropped lantern",S("lantern"),door.transform,.95f,-.32f,-1).sortingLayerName="player";
        }
        static void Player()
        {
            var p=Prefab("Assets/_Project/Prefabs/Characters/Player.prefab");
            game.cat=p.transform;
            p.transform.position=new Vector3(0,-14);
            var sr=p.GetComponent<SpriteRenderer>();
            sr.sortingLayerName="Default";sr.sortingOrder=20;sr.sharedMaterial=unlit;
            PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
            PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
            var glow=Draw("Firefly light",S("cat_light_mask"),p.transform,0,0,8);
            game.lantern=new PlayerLight{glow=glow};
            var cam=G("Main Camera").AddComponent<Camera>();
            game.view=cam.transform;
            cam.transform.position=new Vector3(0,-14,-10);
            cam.tag="MainCamera";cam.orthographic=true;cam.orthographicSize=8.4375f;
            cam.backgroundColor=new Color32(11,7,18,255);cam.clearFlags=CameraClearFlags.SolidColor;
            cam.allowHDR=cam.allowMSAA=false;
            cam.gameObject.AddComponent<AudioListener>();
            var pp=cam.gameObject.AddComponent<PixelPerfectCamera>();
            pp.assetsPPU=16;pp.refResolutionX=480;pp.refResolutionY=270;
            pp.cropFrame=PixelPerfectCamera.CropFrame.Windowbox;
            pp.gridSnapping=PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            var loader=Prefab("Assets/_Project/Prefabs/UI/MilkMoonFade.prefab").GetComponent<LevelLoader>();
            var door=Draw("Return to daylight",S("cave_mouth"),null,0,-16.4f,4);
            game.exit=door.gameObject.AddComponent<Door>();
            game.exit.levelLoader=loader;game.exit.sceneToLoad="EnterLobby";Trigger(door.gameObject,2.4f,1.2f);
            door.GetComponent<BoxCollider2D>().offset=Vector2.up*1.35f;
            door.gameObject.AddComponent<BoxCollider2D>().size=new Vector2(2.875f,2.375f);
            Draw("Left lantern",S("lantern"),door.transform,-1,0,5);
            Draw("Right lantern",S("lantern"),door.transform,1,0,5);
            var daylight=Draw("Daylight",S("cat_light_mask"),door.transform,0,0,6);
            daylight.color=new Color(1,1,1,.38f);
            daylight.transform.localScale=Vector3.one*.67f;
        }
        static void Terrain()
        {
            var grid=G("Chambers").AddComponent<Grid>();
            var tiles=Frames("cave_wall_tiles").Select((s,i)=>{
                string path=Root+"Art/Tilemaps/Tiles/CaveWall/CaveWall_"+i.ToString("D2")+".asset";
                var tile=Load<Tile>(path);
                if(!tile){tile=ScriptableObject.CreateInstance<Tile>();AssetDatabase.CreateAsset(tile,path);}
                tile.sprite=s;tile.colliderType=Tile.ColliderType.Grid;
                EditorUtility.SetDirty(tile);return tile;
            }).ToArray();
            Tilemap Map(string name,int order)
            {
                var map=G(name,grid.transform).AddComponent<Tilemap>();
                var render=map.gameObject.AddComponent<TilemapRenderer>();
                render.sharedMaterial=unlit;render.sortingOrder=order;
                return map;
            }
            var bg=Map("Background",-12);
            var walls=Map("Cave walls",-9);
            var floor=Map("Floor and rubble",-5);
            var front=Map("Overhangs",30);
            var collision=Map("Collision",-20);
            collision.GetComponent<TilemapRenderer>().enabled=false;
            var body=collision.gameObject.AddComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Static;
            collision.gameObject.AddComponent<TilemapCollider2D>();
            bool Solid(int x,int y)
            {
                float a=Mathf.Abs(x+.5f),b=Mathf.Abs(y+.5f);
                if(a>32 || b>18 || a+b>45+Mathf.Sin(x))return true;
                // Broken shelves and pockets along the four rim walls.
                if(b>16 && a>4 && (Mathf.Sin(x*.76f)+Mathf.Cos(x*.34f)>(18-b)*.9f))return true;
                if(a>30 && b>2 && Mathf.Cos(y*.95f)>(32-a)*.52f)return true;
                if(b>11 && b<14 && Mathf.Abs(a-16)<1.5f && x*y<0)return true;
                if(a>3 && a<7 && b>2 && b<4 && x*y>0)return true;
                if(a<2 && b<12 && Mathf.Abs(b-8)>2)return true;
                if(b<1.5f && Mathf.Abs(a-15)>3 && a<27)return true;
                if(a>9 && a<12 && b>4 && b<11 && (x*y>0 || b>7))return true;
                if(a>21 && a<24 && b>10 && b<16)return true;
                return a>25 && a<29 && b>4 && b<6;
            }
            for(int x=-34;x<34;x++)for(int y=-20;y<20;y++)
            {
                var cell=new Vector3Int(x,y,0);
                if(Solid(x,y))
                {
                    collision.SetTile(cell,tiles[0]);
                    if(!Solid(x,y-1)||!Solid(x+1,y)||!Solid(x-1,y)||!Solid(x,y+1))
                    {
                        walls.SetTile(cell,tiles[rng.Next(8,16)]);
                        if(!Solid(x,y-1)&&rng.Next(3)>0) front.SetTile(cell+Vector3Int.down,tiles[rng.Next(16,20)]);
                    }
                }
                else
                {
                    bg.SetTile(cell,tiles[rng.Next(8)]);
                    if(rng.Next(16)==0 || (Solid(x,y-1) && rng.Next(2)==0))
                        floor.SetTile(cell,tiles[rng.Next(20,24)]);
                }
            }
        }
        static void Features()
        {
            var pods=G("Hidden cocoa").transform;
            var rubble=Frames("cave_wall_tiles");
            game.pods=new[]{(-8,-11),(-25,-12),(-29,-3),(5,-16),(20,-13),(29,-6),(-8,10),(-25,13),(13,5),(26,15)}.Select((p,i)=>{
                var shell=Draw("Pod "+i,S("cocoa_pod_cave"),pods,p.Item1,p.Item2,10);
                shell.enabled=false;
                Draw("Broken shale",rubble[20+i%4],shell.transform,-.32f,-.23f,11);
                Draw("Shale",rubble[20+(i+2)%4],shell.transform,.42f,.23f,9);
                var glint=Draw("Glint",S("glint_pixel"),shell.transform,-.06f,.13f,12);
                glint.enabled=false;
                return new CocoaPod{shell=shell,glint=glint};
            }).ToArray();
            var fungi=G("Glow mushrooms").transform;
            var mask=S("cat_light_mask");
            game.mushrooms=new[]{(-4,-13),(-10,-4),(-18,-14),(-27,-11),(-26,-2),(7,-13),(15,-5),(19,-15),(28,-9),(5,-4),(-4,6),(-9,12),(-17,4),(-19,15),(-28,9),(5,13),(14,6),(19,13),(28,14),(27,3)}.Select((p,i)=>{
                bool teal=i%2==0;
                var frames=Frames("glow_mushroom_"+(teal?"teal":"lilac")).Skip(i%3==1?3:0).Take(3).ToArray();
                var cap=Draw("Glowcap",frames[0],fungi,p.Item1,p.Item2,1);
                var glow=Draw("Halo",mask,cap.transform,0,0,0);
                glow.color=teal?new Color32(95,208,188,100):new Color32(176,123,219,100);
                glow.transform.localScale=Vector3.one*.58f;
                return new GlowMushroom{cap=cap,glow=glow,frames=frames};
            }).ToArray();
            var patches=G("Deep shadows").transform;
            game.patches=new[]{(-6,-7),(-16,-3),(-21,-8),(11,-13),(22,-5),(6,8),(17,2),(23,8),(-18,10),(-27,3)}.Select(p=>{
                var pool=G("Shadow",patches,p.Item1,p.Item2).AddComponent<CircleCollider2D>();
                pool.isTrigger=true;pool.radius=1.85f;
                var shadow=Draw("Swirl",S("dark_patch"),pool.transform,0,0,5);
                shadow.transform.localScale=Vector3.one*.62f;
                return new DarkPatch{pool=pool,shadow=shadow};
            }).ToArray();
            game.moteFrames=Frames("firefly_mote_dormant");
            game.motes=new[]{(-15,-8),(28,-2),(-6,15),(16,10),(-25,6)}.Select(p=>new FireflyMote{mote=Draw("Sleeping firefly",game.moteFrames[0],null,p.Item1,p.Item2,6)}).ToArray();
            var spores=G("Drifting spores").transform;
            game.spores=Enumerable.Range(0,112).Select(i=>{
                var anchor=G("Drift",spores,rng.Next(-31,32),rng.Next(-17,18));
                var dot=Draw("Spore",S("spore_particle"),anchor.transform,0,0,3);
                dot.transform.localScale=Vector3.one*(i%3+1)*.25f;
                return dot;
            }).ToArray();
            game.sparks=G("Gather sparkles").AddComponent<MilkMoon.SparklePool>();
            game.sparks.particles=Enumerable.Range(0,24).Select(i=>Draw("Spark",S("glint_pixel"),game.sparks.transform,0,0,35)).ToArray();
            AudioClip Clip(string name)=>Load<AudioClip>(ProjectAssetPaths.Audio("CocoaCave", name));
            AudioSource Loop(string name,float volume=0)
            {
                var source=G(name).AddComponent<AudioSource>();
                source.playOnAwake=false;source.clip=Clip(name);source.loop=true;source.volume=volume;return source;
            }
            game.ambience=Loop("cave_ambience_loop",.35f);
            game.sound=new HintAudio{hint=Loop("pod_hint_chime_loop"),hum=Loop("mushroom_recharge_hum"),effects=game.gameObject.AddComponent<AudioSource>(),pickup=Clip("pod_collect_chime"),low=Clip("low_light_cue"),finish=MilkMoon.MilkMoonAssets.Load().complete};
        }
        static void Hud()
        {
            var canvas=G("Cave HUD").AddComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=-1;canvas.pixelPerfect=true;
            canvas.gameObject.AddComponent<MilkMoon.PixelCanvas>().canvas=canvas;
            var font=MilkMoon.MilkMoonAssets.Load().font;
            RectTransform Rect(string name,float x,float y,float w,float h)
            {
                var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
                r.SetParent(canvas.transform,false);r.anchoredPosition=new Vector2(x,y);r.sizeDelta=new Vector2(w,h);return r;
            }
            Image Pic(string sprite,float x,float y,float w,float h)
            {
                var image=Rect(sprite,x,y,w,h).gameObject.AddComponent<Image>();
                image.sprite=S(sprite);image.raycastTarget=false;
                if(sprite.EndsWith("frame")) {image.type=Image.Type.Sliced;image.pixelsPerUnitMultiplier=6.25f;}
                return image;
            }
            TMP_Text Label(string value,float x,float y,float w,int size)
            {
                var t=Rect(value,x,y,w,18).gameObject.AddComponent<TextMeshProUGUI>();
                t.font=font;t.fontSize=size;t.text=value;t.color=new Color32(255,248,238,255);t.alignment=TextAlignmentOptions.Center;
                t.raycastTarget=false;return t;
            }
            game.hud=new HudController();
            game.hud.vignette=Pic("vignette",0,0,480,270);
            Pic("ui_light_bar_frame",-176,111,108,30);
            game.hud.percent=Label("LIGHT  100%",-176,116,104,8);
            game.hud.fill=Pic("ui_light_bar_fill",-176,105,92,4);
            game.hud.fill.type=Image.Type.Filled;game.hud.fill.fillMethod=Image.FillMethod.Horizontal;
            Pic("ui_light_bar_frame",191,113,78,26);
            Pic("ui_pod_counter_icon",166,113,16,16);
            game.hud.count=Label("0 / 10",201,113,53,8);
            game.hud.intro=Label("Something glints at the edge of your light.",-105,-117,260,7);
        }
    }
}
