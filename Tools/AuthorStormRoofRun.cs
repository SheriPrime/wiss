using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace StormRoofRun
{
    public static class AuthorStormRoofRun
    {
        const string Root=ProjectAssetPaths.Root, Path=Root+"Scenes/RoofRun.unity";
        static T Load<T>(string path) where T:Object=>AssetDatabase.LoadAssetAtPath<T>(path);
        public static string Main()
        {
            var village=SceneManager.GetActiveScene();
            if(village.name!="EnterLobby"||village.isDirty||Application.isPlaying)throw new Exception("Open saved EnterLobby first");
            var lib=Load<StormLibrary>(Root+"Data/StormRoofRun/SO_StormLibrary.asset");
            if(!lib)
            {
                lib=ScriptableObject.CreateInstance<StormLibrary>();
                AssetDatabase.CreateAsset(lib,Root+"Data/StormRoofRun/SO_StormLibrary.asset");
            }
            lib.briefing=Load<Briefings.BriefingContent>(Root+"Data/Briefing/StormRoofRun.asset");
            if(!lib.briefing)throw new Exception("Missing Storm Roof Run tutorial");
            lib.atlas=Load<Texture2D>(Root+"Art/Sprites/StormRoofRun/Atlas.png");
            lib.map=Load<TextAsset>(Root+"Data/StormRoofRun/Manifests/Atlas.json");
            lib.seeds=Load<Sprite>(Root+"Art/Sprites/StormRoofRun/IconSeeds.png");
            lib.keeper=Load<Sprite>(Root+"Art/Sprites/StormRoofRun/RoofKeeper.png");
            lib.clips=AssetDatabase.FindAssets("t:AudioClip",new[]{Root+"Audio/SFX/StormRoofRun",Root+"Audio/Music/StormRoofRun"}).Select(g=>Load<AudioClip>(AssetDatabase.GUIDToAssetPath(g))).OrderBy(a=>a.name).ToArray();
            if(!lib.seeds||!lib.map||!lib.atlas||lib.clips.Length!=25)throw new Exception("Missing library assets");
            EditorUtility.SetDirty(lib);
            var moon=MilkMoon.MilkMoonAssets.Load();
            var item=moon.catalog.FirstOrDefault(i=>i.itemID==8);
            if(!item)
            {
                var obj=(GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/_Project/Prefabs/Items/Wheat.prefab"));
                obj.name="Wheat Seeds";
                var seed=obj.GetComponent<Item>();
                seed.itemID=8;seed.quantity=1;seed.itemName=obj.name;seed.maxStack=99;
                if(obj.TryGetComponent<Image>(out var icon))icon.sprite=lib.seeds;
                if(obj.TryGetComponent<SpriteRenderer>(out var sr))sr.sprite=lib.seeds;
                item=PrefabUtility.SaveAsPrefabAsset(obj,Root+"Prefabs/Items/WheatSeeds.prefab").GetComponent<Item>();
                Object.DestroyImmediate(obj);
                moon.catalog=moon.catalog.Append(item).ToArray();EditorUtility.SetDirty(moon);
            }
            if(item.itemName!="Wheat Seeds"||item.Icon!=lib.seeds)throw new Exception("Seed catalog mismatch");
            bool Register(Scene scene)
            {
                bool changed=false;
                foreach(var dict in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<ItemDictionary>(true)))
                {
                    if(dict.itemPrefabs.Contains(item))continue;
                    dict.itemPrefabs.Add(item);EditorUtility.SetDirty(dict);changed=true;
                }
                return changed;
            }
            Register(village);
            var loader=Object.FindAnyObjectByType<LevelLoader>();
            var director=Object.FindAnyObjectByType<StormVillageDirector>();
            if(!director)
            {
                director=new GameObject("Storm neighbour").AddComponent<StormVillageDirector>();
                director.transform.position=new Vector3(-8.5f,-3.5f,0);
                var portrait=new GameObject("Roof keeper").AddComponent<SpriteRenderer>();
                portrait.transform.SetParent(director.transform,false);
                portrait.sprite=Load<Sprite>(Root+"Art/Sprites/StormRoofRun/VillagerPortrait.png");
                portrait.sortingLayerName="player";portrait.sortingOrder=15;
                portrait.transform.localScale=Vector3.one*.72f;
                var trigger=portrait.gameObject.AddComponent<BoxCollider2D>();
                trigger.size=new Vector2(3.5f,3.5f);trigger.isTrigger=true;
                director.neighbour=portrait;
                VillageRoamerEditor.Configure(portrait.gameObject,GameObject.FindWithTag("Player").transform);
            }
            director.library=lib;director.loader=loader;
            EditorSceneManager.MarkSceneDirty(village);EditorSceneManager.SaveScene(village);
            var home=EditorSceneManager.OpenScene("Assets/_Project/Scenes/home.unity",OpenSceneMode.Additive);
            if(Register(home))EditorSceneManager.SaveScene(home);
            EditorSceneManager.CloseScene(home,true);
            var run=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(run);
            var camera=new GameObject("Main Camera").AddComponent<Camera>();
            camera.orthographic=true;camera.orthographicSize=270f/32;camera.tag="MainCamera";
            camera.transform.position=new Vector3(0,0,-10);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=StormCanvas.Night;
            camera.gameObject.AddComponent<AudioListener>();
            var game=new GameObject("Storm Roof Run").AddComponent<RoofRunGameManager>();
            game.loader=Object.Instantiate(loader);game.library=lib;
            if(game.loader.gameObject.scene!=run)SceneManager.MoveGameObjectToScene(game.loader.gameObject,run);
            EditorSceneManager.SaveScene(run,Path);
            SceneManager.SetActiveScene(village);EditorSceneManager.CloseScene(run,true);
            if(!EditorBuildSettings.scenes.Any(s=>s.path==Path))
                EditorBuildSettings.scenes=EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(Path,true)).ToArray();
            AssetDatabase.SaveAssets();
            return "RoofRun, village and seed catalogs wired";
        }
    }
}
