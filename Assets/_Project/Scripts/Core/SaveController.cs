using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

public class SaveController : MonoBehaviour
{
    private InventoryController inventory;
    public static event System.Action<SaveController> Restored;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetEvents() => Restored = null;
    private bool ready;
    void Start()
    {
        inventory = FindAnyObjectByType<InventoryController>();
        Apply(GameSession.Data);
        ready = true;
        Restored?.Invoke(this);
    }
    public void SaveGame() => TrySaveGame();

    public bool TrySaveGame()
    {
        try
        {
            return TryCapture() && GameSession.Save();
        }
        catch (System.Exception error)
        {
            Debug.LogException(error, this);
            return false;
        }
    }

    private bool savedForQuit;
    public bool TrySaveForQuit() => savedForQuit = TrySaveGame();
    public void LoadGame() { if (GameSession.Reload()) { Apply(GameSession.Data); Restored?.Invoke(this); } }
    public static bool SaveBeforeTravel()
    {
        try
        {
            foreach (var controller in FindObjectsByType<SaveController>())
                if (!controller.TryCapture()) return false;
            return GameSession.Save();
        }
        catch (System.Exception error)
        {
            Debug.LogException(error);
            return false;
        }
    }
    void OnApplicationPause(bool paused) { if (paused && ready) SaveGame(); }
    void OnApplicationQuit() { if (ready && !savedForQuit) SaveGame(); }

    public void Capture() => TryCapture();

    private bool TryCapture()
    {
        if (!ready) return false;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return false;
        var state = new SceneSaveData { scene = gameObject.scene.name, playerPosition = player.transform.position };
        var confiner = FindAnyObjectByType<CinemachineConfiner2D>();
        if (confiner != null && confiner.BoundingShape2D != null)
        {
            var boundary = confiner.BoundingShape2D.gameObject;
            state.boundaryId = boundary.GetComponent<StableSceneId>()?.Id ?? boundary.name;
        }
        var farming = FindAnyObjectByType<TilemapFarming>();
        if (farming != null) state.crops = farming.Capture();
        var chopping = FindAnyObjectByType<ChoppingSystem>();
        if (chopping != null) state.removedTrees = chopping.Capture();
        var catalog = FindAnyObjectByType<ItemDictionary>();
        state.hasWorldSnapshot = catalog != null;
        if (state.hasWorldSnapshot)
            foreach (var item in FindObjectsByType<Item>())
                if (item.gameObject.scene == gameObject.scene && item.GetComponentInParent<Canvas>() == null)
                    state.pickups.Add(new WorldPickupData { itemID = item.itemID, quantity = item.quantity, position = item.transform.position });
        var data = GameSession.Data;
        data.scenes.RemoveAll(s => s.scene == state.scene);
        data.scenes.Add(state);
        if (inventory != null) data.inventoryItems = inventory.GetInventoryItems();
        return true;
    }

    // The farm hill is enclosed. Older saves can be inside it or in its cliff tiles.
    static bool OnFarmHill(Vector3 position)
    {
        if (position.x < 0 || position.x >= 8 || position.y < -4 || position.y > 1) return false;
        if (position.y < -3) return position.x >= 2;
        if (position.y < -1) return position.x >= 1;
        if (position.y > 0) return position.x < 6;
        return true;
    }

    void Apply(SaveData data)
    {
        if (inventory != null)
        {
            inventory.SetInventoryItems(data.inventoryItems);
            // Recover space before any Restored listener tries to deliver pending ingredients.
            data.storm.ReserveIngredientSlots(inventory);
        }
        var state = data.scenes.Find(s => s.scene == gameObject.scene.name);
        if (state == null) return;
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player != null)
        {
            var spawn = state.playerPosition;
            if (state.scene == "EnterLobby" && OnFarmHill(spawn))
                spawn = new Vector3(3.5f, 3f, spawn.z);

            player.transform.position = spawn;
            if (player.TryGetComponent<Rigidbody2D>(out var body)) { body.position = spawn; body.linearVelocity = Vector2.zero; }
        }
        var confiner = FindAnyObjectByType<CinemachineConfiner2D>();
        if (confiner != null && !string.IsNullOrEmpty(state.boundaryId))
            foreach (var boundary in FindObjectsByType<PolygonCollider2D>(FindObjectsInactive.Include))
                if (boundary.gameObject.scene == gameObject.scene && (boundary.GetComponent<StableSceneId>()?.Id == state.boundaryId || boundary.name == state.boundaryId))
                { confiner.BoundingShape2D = boundary; break; }
        FindAnyObjectByType<TilemapFarming>()?.Restore(state.crops);
        FindAnyObjectByType<ChoppingSystem>()?.Restore(state.removedTrees);
        var catalog = FindAnyObjectByType<ItemDictionary>();
        if (!state.hasWorldSnapshot || catalog == null) return;
        foreach (var item in FindObjectsByType<Item>())
            if (item.gameObject.scene == gameObject.scene && item.GetComponentInParent<Canvas>() == null)
            { item.gameObject.SetActive(false); Destroy(item.gameObject); }
        foreach (var saved in state.pickups)
        {
            if (saved == null || saved.quantity <= 0 || !SaveFileStore.Finite(saved.position)) continue;
            var prefab = catalog.GetItemPrefab(saved.itemID);
            if (prefab == null) continue;
            var item = Instantiate(prefab, saved.position, Quaternion.identity).GetComponent<Item>();
            item.quantity = saved.quantity;
        }
    }
}
