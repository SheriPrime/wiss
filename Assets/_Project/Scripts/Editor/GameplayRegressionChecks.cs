using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Runs in the actual Editor against Unity serialization and the runtime data model.
// Uses a temporary save directory; never touches the player's savefile.json.
[InitializeOnLoad]
public static class GameplayRegressionChecks
{
    static GameplayRegressionChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode)
                SessionState.EraseString("Wissgame.TestSavePath");
        };
    }
    public static string PlayResult { get; private set; } = "Not run";

    public static void StartPlayChecks()
    {
        if (!EditorApplication.isPlaying) throw new InvalidOperationException("Enter Play Mode first.");
        PlayResult = "Running";
        UnityEngine.Object.FindAnyObjectByType<InventoryController>().StartCoroutine(GuardPlayChecks());
    }

    static System.Collections.IEnumerator GuardPlayChecks()
    {
        var checks = PlayChecks();
        while (true)
        {
            object next;
            try
            {
                if (!checks.MoveNext()) { PlayResult = "Passed"; Debug.Log("Wissgame Play Mode checks passed."); yield break; }
                next = checks.Current;
            }
            catch (Exception error) { PlayResult = error.Message; Debug.LogException(error); yield break; }
            yield return next;
        }
    }

    static System.Collections.IEnumerator PlayChecks()
    {
        var inventory = UnityEngine.Object.FindAnyObjectByType<InventoryController>();
        Require(inventory.Model.Capacity == 24 && inventory.GetInventoryItems().Count == 0, "Fresh inventory initialized");
        Require(inventory.AddItem(1, 2), "Fresh inventory accepts pickup");
        var saved = inventory.GetInventoryItems();
        inventory.SetInventoryItems(saved); inventory.SetInventoryItems(saved);
        yield return null;
        Require(inventory.Model.Get(0).quantity == 2 && inventory.inventoryUI.GetComponentsInChildren<Slot>(true).Length == 24, "Reload keeps slots and items");
        inventory.SwapSlots(0, 2);
        Require(inventory.Model.Get(2).quantity == 2 && inventory.Model.Get(0) == null, "Swap into empty slot");

        var farming = UnityEngine.Object.FindAnyObjectByType<TilemapFarming>();
        var cell = Vector3Int.zero;
        bool foundSoil = false;
        foreach (var position in farming.soilTilemap.cellBounds.allPositionsWithin)
            if (farming.soilTilemap.HasTile(position)) { cell = position; foundSoil = true; break; }
        Require(foundSoil, "Soil exists for farming check");
        var player = farming.player;
        var playerBody = player.GetComponent<Rigidbody2D>();
        playerBody.position = farming.soilTilemap.GetCellCenterWorld(cell);
        player.position = playerBody.position;
        var mature = new List<CropSaveData> { new CropSaveData { cell = cell, cropId = farming.wheatCrop.cropId, stage = farming.wheatCrop.growthTiles.Length - 1 } };
        farming.Restore(mature);
        inventory.SetInventoryItems(new List<InventorySaveData>());
        Require(inventory.AddItem(1, 24 * 99), "Fill inventory");
        farming.TryInteract();
        Require(farming.Capture().Count == 1, "Full inventory preserves mature crop");
        inventory.SetInventoryItems(new List<InventorySaveData>());
        farming.TryInteract();
        Require(farming.Capture().Count == 0 && inventory.Model.Get(0).itemID == farming.wheatCrop.harvestItemId, "Harvest awards wheat");
        farming.Restore(mature);

        var npc = UnityEngine.Object.FindObjectsByType<NPC>().First(n => n.dialogue != null);
        npc.Interact();
        Require(NPC.Active == npc && GameplayState.WorldInputBlocked, "Dialogue blocks world input");
        var otherNpc = UnityEngine.Object.FindObjectsByType<NPC>().FirstOrDefault(n => n != npc);
        (otherNpc != null ? otherNpc : npc).closeButton();
        yield return new WaitForSecondsRealtime(0.2f);
        Require(NPC.Active == null && !npc.dialogueUI.activeSelf && npc.dialogueText.text == "", "Close cancels typing");

        var chop = player.GetComponent<ChoppingSystem>();
        Require(player.GetComponents<ChoppingSystem>().Length == 1 && player.GetComponents<CatMovement>().Length == 1, "No duplicate player components");
        var tree = chop.trees.First(t => t.cells.Length == 4);
        var bottom = tree.cells.OrderBy(c => c.y).ThenBy(c => c.x).First();
        Vector3 approach = chop.treeTilemap.GetCellCenterWorld(bottom) + Vector3.down * 0.8f;
        player.position = approach; playerBody.position = approach;
        typeof(CatMovement).GetField("<Facing>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(player.GetComponent<CatMovement>(), Vector2.up);
        Physics2D.SyncTransforms();
        int RewardCount() => inventory.GetInventoryItems().Where(i => i.itemID == 3).Sum(i => i.quantity) + UnityEngine.Object.FindObjectsByType<Item>().Where(i => i.itemID == 3).Sum(i => i.quantity);
        int before = RewardCount();
        chop.TryChop(); Require(chop.IsChopping, "Chop acquires lock");
        yield return new WaitForSeconds(0.6f);
        chop.TryChop(); Require(chop.IsChopping, "Repeated chop stays locked");
        yield return new WaitForSeconds(0.6f);
        Require(!chop.IsChopping && chop.Capture().Count == 1 && RewardCount() == before + 1, "One tree produces one reward");
        var removed = chop.Capture();
        chop.Restore(new List<string>());
        Require(tree.cells.All(c => chop.treeTilemap.HasTile(c)), "Tree reset restores tiles");
        chop.Restore(removed);
        Require(tree.cells.All(c => !chop.treeTilemap.HasTile(c)), "Removed tree persists");

        var saver = UnityEngine.Object.FindAnyObjectByType<SaveController>();
        saver.SaveGame();
        var expected = inventory.GetInventoryItems();
        inventory.SetInventoryItems(new List<InventorySaveData>()); farming.Restore(new List<CropSaveData>());
        saver.LoadGame();
        // Check the restored snapshot before physics can pick up nearby dropped wood.
        Require(inventory.GetInventoryItems().Count == expected.Count && farming.Capture().Count == 1 && chop.Capture().Count == 1, "Save/load restores inventory and world together");
        yield return null;
        Require(RewardCount() == before + 1, "Reload keeps one wood across pickups and inventory");
        CheckSeedOverflow(inventory, farming, saver);
        CheckTravelSaveFailure();
    }

    static void CheckTravelSaveFailure()
    {
        const string key = "Wissgame.TestSavePath";
        string previous = SessionState.GetString(key, "");
        Require(!string.IsNullOrEmpty(previous), "Use an isolated Play Mode save");
        string path = Path.Combine(Path.GetTempPath(), "wiss-travel-" + Guid.NewGuid().ToString("N") + ".json");
        const string future = "{\"version\":999,\"inventoryItems\":[]}";
        var current = GameSession.Data;
        try
        {
            // Simulate a newer game replacing the primary after this session loaded.
            File.WriteAllText(path, future);
            File.WriteAllText(path + ".bak", JsonUtility.ToJson(new SaveData { coins = 37 }));
            SessionState.SetString(key, path);
            var loader = UnityEngine.Object.FindAnyObjectByType<LevelLoader>();
            float scale = Time.timeScale;
            loader.LoadScene("home");
            Require(!GameplayState.WorldInputBlocked && Time.timeScale == scale, "Failed travel leaves input and clock alone");
            Require(!GameSession.Reload() && GameSession.NewerSave && !GameSession.CanContinue &&
                ReferenceEquals(current, GameSession.Data), "Newer primary blocks backup fallback");
            Require(!GameSession.Save() && File.ReadAllText(path) == future, "Reload and autosave preserve newer primary");
        }
        finally
        {
            SessionState.SetString(key, previous);
            GameSession.Reload();
            File.Delete(path);
            File.Delete(path + ".bak");
        }
    }

    static void CheckSeedOverflow(InventoryController bag, TilemapFarming farm, SaveController saver)
    {
        const int seeds = StormRoofRun.StormSave.Seeds;
        int total = bag.Model.Capacity * 99;
        int SeedCount() => bag.Model.Count(seeds) + GameSession.Data.storm.pending;
        bag.SetInventoryItems(new List<InventorySaveData>());
        GameSession.Data.storm.pending = total;
        GameSession.Data.storm.Deliver(bag);
        Require(bag.GetInventoryItems().Count == bag.Model.Capacity - 6 && SeedCount() == total,
            "Seed rewards keep space for the furnace ingredients");

        // Simulate an old save with every stack occupied and every plot planted.
        GameSession.Data.storm.pending = 0;
        bag.SetInventoryItems(new List<InventorySaveData>());
        Require(bag.AddItem(seeds, total), "Fill legacy bag with seeds");
        farm.Restore(null);
        foreach (var cell in farm.soilTilemap.cellBounds.allPositionsWithin)
        {
            if (!farm.soilTilemap.HasTile(cell)) continue;
            farm.player.position = farm.soilTilemap.GetCellCenterWorld(cell);
            Require(farm.TryInteract(), "Plant legacy plot");
        }
        var planted = farm.Capture();
        Require(planted.Count > 0 && SeedCount() == total - planted.Count, "One seed per plot");
        foreach (var crop in planted) crop.stage = farm.wheatCrop.growthTiles.Length - 1;
        farm.Restore(planted);
        Require(saver.TrySaveGame(), "Save saturated seed bag");
        saver.LoadGame();
        saver.LoadGame();
        Require(SeedCount() == total - planted.Count && GameSession.Data.storm.pending > 0, "Recover seeds once");
        farm.player.position = farm.soilTilemap.GetCellCenterWorld(planted[0].cell);
        Require(farm.TryInteract() && bag.Model.Count(farm.wheatCrop.harvestItemId) == farm.wheatCrop.harvestYield,
            "Harvest from a recovered seed bag");
        Require(bag.AddItem(3) && bag.AddItem(1) && bag.AddItem(2) && bag.AddItem(Honeywick.MarketCounter.Sugar)
            && bag.AddItem(CocoaCave.CocoaCaveSession.Pod), "All remaining ingredients fit alongside wheat");
        int pending = GameSession.Data.storm.pending;
        Require(bag.TryRemoveItem(seeds, 99) && GameSession.Data.storm.pending == pending - 99,
            "Refill an emptied seed stack from stored rewards");
        Require(saver.TrySaveGame(), "Save recovered inventory");
        saver.LoadGame();
        Require(SeedCount() == total - planted.Count - 99 && farm.Capture().Count == planted.Count - 1,
            "Reload preserves seed and crop totals");
    }

    [MenuItem("Tools/Wissgame/Run Regression Checks")]
    public static void Run()
    {
        CheckInventory();
        CheckSaveMigration();
        CheckBackupRecovery();
        CheckWorldClock();
        CheckSunriseNest();
        CheckFinale();
        CheckDialogue();
        CheckAssets();
        Debug.Log("Wissgame regression checks passed: inventory capacity/atomicity/swaps/restore, legacy saves, backup recovery, dialogue migration, asset wiring.");
    }

    public static void CheckFinale()
    {
        var old = new SaveData { version = 5 };
        old.sunrise.completed.Add("nest");
        old.inventoryItems.Add(new InventorySaveData { itemID = 9, quantity = 2 });
        Require(SaveFileStore.TryDeserialize(JsonUtility.ToJson(old), out var data) &&
            data.version == 6 && !data.birthdayFinaleSeen && data.sunrise.completed.Contains("nest"), "Finale migration");
        BirthdayFinale.BirthdayFinale.Apply(data);
        BirthdayFinale.BirthdayFinale.Apply(data);
        Require(data.birthdayFinaleSeen && data.inventoryItems.Single().quantity == 1, "Exactly one cake");
        var empty = new SaveData();
        BirthdayFinale.BirthdayFinale.Apply(empty);
        Require(empty.birthdayFinaleSeen, "Missing cake at completion");
    }

    public static void CheckSunriseNest()
    {
        for(int version=0;version<5;version++)
        {
            string json="{\"version\":"+version+",\"inventoryItems\":[]}";
            Require(SaveFileStore.TryDeserialize(json,out var old) && old.version==6 &&
                    old.sunrise.lastRewardDay==-1 && old.sunrise.completed.Count==0, "Hen save migration "+version);
        }
        var save=new SaveData();
        var record=save.sunrise;
        int[] tiers={1,2,3,4};
        for(int i=0;i<=9;i++)
            Require(record.Complete("test"+i,i,9,i,false,tiers)==i/3+1,"Hatch tier "+i);
        Require(record.Complete("test9",9,9,10,false,tiers)==0 &&
                record.Complete("other",9,9,9,false,tiers)==0 &&
                record.Complete("practice",9,9,10,true,tiers)==0 && record.lastRewardDay==9,"Exactly one gift per morning");
        var model=new InventoryModel(1);
        model.TryAdd(1,99,99);
        Require(record.Fits(model,1,99)==0,"Full bag keeps eggs pending");
        model.TryRemoveItem(1,2);
        Require(record.Fits(model,1,99)==2,"Partial stack delivery");
        Require(SaveFileStore.TryDeserialize(JsonUtility.ToJson(save),out var copy) &&
                copy.sunrise.pending==record.pending && copy.sunrise.completed.Count==10 && copy.sunrise.bestHatched==9,"Hen save round trip");
        Require(EditorBuildSettings.scenes.Any(s=>s.enabled && s.path.EndsWith("/SunriseNest.unity")) &&
                !EditorBuildSettings.scenes.Any(s=>s.path.Contains("FlappyBird")) &&
                !File.ReadAllText("Assets/_Project/Scenes/EnterLobby.unity").Contains("sceneToLoad: FlappyBird") &&
                typeof(NPC).Assembly.GetType("movementChicken")==null,"Village hen scene replacement");
    }

    public static void CheckWorldClock()
    {
        Require(SaveFileStore.TryDeserialize("{\"version\":3,\"inventoryItems\":[]}", out var old)
            && old.version == 6 && old.worldClock.started && old.worldClock.day == 0
            && old.worldClock.cycleSeconds == 20 && old.worldClock.lastMoonNight == -1, "Version 3 clock migration");
        old.worldClock.day = old.worldClock.lastMoonNight = 3;
        old.worldClock.cowHintShown = true;
        old.worldClock.cycleSeconds = 393.25f;
        Require(SaveFileStore.TryDeserialize(JsonUtility.ToJson(old), out var saved)
            && saved.worldClock.cowHintShown && saved.worldClock.lastMoonNight == 3
            && saved.worldClock.cycleSeconds == 393.25f, "Sleeping cow and night round trip");
    }

    public static void CheckInventory()
    {
        var inventory = new InventoryModel(2);
        Require(inventory.TryAdd(1, 4, 3), "Add across two stacks");
        Require(inventory.Get(0).quantity == 3 && inventory.Get(1).quantity == 1, "Stack quantities");
        Require(!inventory.TryAdd(2, 1, 3), "Full inventory rejects new item");
        Require(!inventory.TryAdd(1, 3, 3) && inventory.Get(1).quantity == 1, "Rejected add is atomic");
        Require(inventory.Swap(0, 1) && inventory.Get(0).quantity == 1, "Swap occupied slots");
        var snapshot = inventory.Snapshot();
        Require(inventory.TryRemove(0, 1) && inventory.Get(0) == null, "Remove empties stack");
        Require(snapshot[0].quantity == 1, "Snapshot is independent");
        inventory.Restore(snapshot, _ => 3);
        inventory.Restore(snapshot, _ => 3);
        Require(inventory.Snapshot().Count == 2 && inventory.Get(1).quantity == 3, "Repeated restore preserves items");
        inventory.Restore(new List<InventorySaveData> {
            new InventorySaveData { itemID = 1, slotIndex = -1 },
            new InventorySaveData { itemID = 99, slotIndex = 0 },
            new InventorySaveData { itemID = 1, slotIndex = 0, quantity = 2 },
            new InventorySaveData { itemID = 2, slotIndex = 0 },
            new InventorySaveData { itemID = 1, slotIndex = 1, quantity = 4 }
        }, id => id == 99 ? 0 : 3);
        Require(inventory.Snapshot().Count == 1 && inventory.Get(0).itemID == 1, "Invalid/duplicate entries rejected");
        Require(!inventory.TryAdd(1, int.MaxValue, 3) && !inventory.TryAdd(1, -1, 3), "Invalid or overflowing quantities rejected");
    }

    static void CheckSaveMigration()
    {
        const string legacy = "{\"playerPosition\":{\"x\":2,\"y\":3,\"z\":0},\"mapBoundary\":\"Farm\",\"inventoryItems\":[{\"itemID\":3,\"slotIndex\":0}]}";
        Require(SaveFileStore.TryDeserialize(legacy, out var data), "Legacy save loads");
        Require(data.version == 6 && data.inventoryItems[0].quantity == 1, "Legacy quantity migrates");
        Require(data.scenes[0].scene == "EnterLobby" && data.scenes[0].playerPosition.x == 2, "Legacy location migrates");
        Require(!SaveFileStore.TryDeserialize("{}", out _), "Incomplete save rejected");
        Require(!SaveFileStore.TryDeserialize("{\"version\":999,\"inventoryItems\":[]}", out _), "Future schema protected");
        data.scenes[0].crops.Add(new CropSaveData { cell = new Vector3Int(2, 4, 0), cropId = "wheat", stage = 2, secondsRemaining = 3 });
        data.scenes[0].removedTrees.Add("tree-a");
        data.scenes[0].pickups.Add(new WorldPickupData { itemID = 3, quantity = 1, position = Vector3.one });
        Require(SaveFileStore.TryDeserialize(JsonUtility.ToJson(data), out var restored), "Current save round trip");
        Require(restored.scenes[0].crops[0].stage == 2 && restored.scenes[0].removedTrees[0] == "tree-a" && restored.scenes[0].pickups[0].itemID == 3, "World state round trip");
    }

    static void CheckBackupRecovery()
    {
        string directory = Path.Combine(Path.GetTempPath(), "wissgame-check-" + Guid.NewGuid().ToString("N"));
        string path = Path.Combine(directory, "save.json");
        try
        {
            var data = new SaveData { coins = 5 };
            Require(SaveFileStore.Write(path, data), "First save write");
            data.coins = 10;
            Require(SaveFileStore.Write(path, data), "Atomic replacement");
            Require(SaveFileStore.TryRead(path + ".bak", out var backup) && backup.coins == 5, "Backup retains previous valid save");
            File.WriteAllText(path, "broken");
            Require(!SaveFileStore.TryRead(path, out _), "Corrupt primary rejected");
            Require(SaveFileStore.Write(path, data), "Repair primary");
            Require(SaveFileStore.TryRead(path + ".bak", out backup) && backup.coins == 5, "Corrupt primary does not replace backup");
            string originalBackup = File.ReadAllText(path + ".bak");
            const string future = "{\"version\":999,\"newBag\":{}}";
            File.WriteAllText(path, future);
            Require(!SaveFileStore.TryRead(path, out _, out bool newer) && newer, "Recognize future save without legacy inventory");
            Require(!SaveFileStore.Write(path, data) && !File.Exists(path + ".tmp") &&
                File.ReadAllText(path) == future && File.ReadAllText(path + ".bak") == originalBackup,
                "Protect newer primary and backup from stale writes");
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    static void CheckDialogue()
    {
        var dialogue = ScriptableObject.CreateInstance<NpcDialogue>();
        try
        {
            dialogue.dialogueLines = new[] { "Hello", "Goodbye" };
            dialogue.speakers = new[] { NpcDialogue.Speaker.Player };
            dialogue.MigrateLines();
            Require(dialogue.LineCount == 2 && dialogue.GetLine(1).speaker == NpcDialogue.Speaker.NPC, "Mismatched legacy dialogue arrays migrate safely");
            Require(dialogue.GetLine(2) == null, "Dialogue bounds guarded");
        }
        finally { UnityEngine.Object.DestroyImmediate(dialogue); }
    }

    static void CheckAssets()
    {
        var crop = AssetDatabase.LoadAssetAtPath<CropDefinition>("Assets/_Project/Data/Crops/SO_Wheat.asset");
        var wheat = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Items/Wheat.prefab");
        Require(crop != null && wheat != null && crop.harvestItemId == wheat.GetComponent<Item>().itemID, "Wheat reward wired");
        var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Characters/Player.prefab");
        Require(player.GetComponents<CatMovement>().Length == 1 && player.GetComponents<ChoppingSystem>().Length == 1, "Player has one movement/chopping component");
        Require(EditorBuildSettings.scenes.Length > 0 && EditorBuildSettings.scenes[0].path == "Assets/_Project/Scenes/menu.unity", "Menu is build entry");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException("Regression failed: " + message);
    }
}
