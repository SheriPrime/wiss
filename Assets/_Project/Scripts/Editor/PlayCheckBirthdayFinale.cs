using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using BirthdayFinale;

[InitializeOnLoad]
public static class PlayCheckBirthdayFinale
{
    const string Preview="Wiss.FinalePreview", PathKey="Wissgame.TestSavePath", Start="Wiss.FinaleStart";
    static PlayCheckBirthdayFinale()
    {
        EditorApplication.playModeStateChanged+=change=>{
            if(change!=PlayModeStateChange.EnteredEditMode || !SessionState.GetBool(Start,false))return;
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(SessionState.GetString(Start+"Old",""));
            SessionState.EraseBool(Start);
            SessionState.EraseBool(Preview);
            SessionState.EraseString(PathKey);
        };
    }

    [MenuItem("Tools/Wissgame/Play Birthday Finale")]
    public static void Play()=>Launch(true);
    public static void Launch(bool preview)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new Exception("Exit Play Mode first");
        SessionState.SetString(Start+"Old",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
        SessionState.SetBool(Start,true);
        SessionState.SetBool(Preview,preview);
        string path=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"wiss-finale-"+Guid.NewGuid(),"save.json");
        SessionState.SetString(PathKey,path);
        if(!preview && !SaveFileStore.Write(path,new SaveData{birthdayOpeningSeen=true,cakeReadyUtcTicks=1})) throw new Exception("Test save");
        EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(AuthorBirthdayFinale.Home);
        EditorApplication.EnterPlaymode();
    }
    public static void Collect()
    {
        if(!Application.isPlaying || !SessionState.GetBool(Start,false) || SessionState.GetBool(Preview,false)) throw new Exception("Launch(false) first");
        UnityEngine.Object.FindAnyObjectByType<CakeFurnace>().Interact();
        var d=UnityEngine.Object.FindAnyObjectByType<FinaleDirector>();
        if(!d.Playing || !SaveFileStore.TryRead(GameSession.SavePath,out var data) || data.birthdayFinaleSeen ||
            !data.inventoryItems.Exists(i=>i.itemID==9)) throw new Exception("Collection or interruption checkpoint");
    }
    // Run from the Editor after Launch(false). Exercise the same timer and input
    // path as Update, then allow the photo, title and epilogue to run in real time.
    public static void CheckSkip()
    {
        Collect();
        var d=UnityEngine.Object.FindAnyObjectByType<FinaleDirector>();
        var advance=(Action<float,bool,bool>)Delegate.CreateDelegate(typeof(Action<float,bool,bool>),d,"Advance");
        advance(.15f,true,false);
        advance(.1f,false,false);
        if(d.Current!=Beat.A1 || GameSession.Data.birthdayFinaleSeen)throw new Exception("Short tap skipped");
        advance(.01f,false,true);
        if(d.Current!=Beat.A2)throw new Exception("Advance failed");
        foreach(var shot in d.script.shots)
        {
            if(d.Current==Beat.C4)break;
            advance(d.script.shots[(int)d.Current].seconds,false,false);
        }
        if(d.Current!=Beat.C4)throw new Exception("Missing gift");
        advance(.95f,true,false);
        if(GameSession.Data.birthdayFinaleSeen)throw new Exception("Early skip");
        advance(.06f,true,false);
        if(d.Current!=Beat.F3 || !GameSession.Data.birthdayFinaleSeen)throw new Exception("Missing photo or completion");
        var clock=GameSession.Data.worldClock.cycleSeconds;
        SessionState.SetString("Wiss.FinaleCheck","Running");
        double deadline=EditorApplication.timeSinceStartup+45;
        void WaitForMenu()
        {
            if(Application.isPlaying && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="menu" &&
                EditorApplication.timeSinceStartup<deadline)return;
            EditorApplication.update-=WaitForMenu;
            SessionState.SetString("Wiss.FinaleCheck","Failed");
            Verify();
            if(GameSession.Data.worldClock.cycleSeconds!=clock)throw new Exception("Clock advanced");
            SessionState.SetString("Wiss.FinaleCheck","Passed");
        }
        EditorApplication.update+=WaitForMenu;
    }

    public static void Verify()
    {
        if(!SessionState.GetBool(Start,false) || !SaveFileStore.TryRead(GameSession.SavePath,out var data) ||
            !data.birthdayFinaleSeen || data.inventoryItems.Exists(i=>i.itemID==9) || GameSession.CanContinue ||
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name!="menu") throw new Exception("Final state");
    }
}
