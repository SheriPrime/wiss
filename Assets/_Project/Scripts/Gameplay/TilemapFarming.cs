using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TilemapFarming : MonoBehaviour
{
    public Tilemap soilTilemap;
    public Tilemap cropTilemap;
    public CropDefinition wheatCrop;
    public Transform player;
    public KeyCode interactKey = KeyCode.E;
    public bool verboseLogs;
    private InventoryController inventory;
    private float nextGrowthTick;
    private readonly Dictionary<Vector3Int, CropState> crops = new Dictionary<Vector3Int, CropState>();
    private sealed class CropState { public CropDefinition definition; public int stage; public float nextStageTime; }
    void Start() => inventory = FindAnyObjectByType<InventoryController>();
    void Update()
    {
        if (Time.time < nextGrowthTick) return;
        nextGrowthTick = Time.time + 0.25f;
        foreach (var entry in crops)
        {
            var state = entry.Value;
            if (!Valid(state.definition) || cropTilemap == null) continue;
            int last = state.definition.growthTiles.Length - 1;
            if (state.stage >= last || Time.time < state.nextStageTime) continue;
            float interval = Mathf.Max(0.1f, state.definition.secondsPerStage);
            int steps = Mathf.Min(last - state.stage, 1 + Mathf.FloorToInt((Time.time - state.nextStageTime) / interval));
            state.stage += steps;
            state.nextStageTime += steps * interval;
            cropTilemap.SetTile(entry.Key, state.definition.growthTiles[state.stage]);
        }
    }
    static bool Valid(CropDefinition definition) => definition != null && definition.growthTiles != null && definition.growthTiles.Length > 0;
    public bool TryInteract()
    {
        if (GameplayState.WorldInputBlocked || soilTilemap == null || cropTilemap == null || player == null || !Valid(wheatCrop)) return false;
        var cell = soilTilemap.WorldToCell(player.position);
        if (!soilTilemap.HasTile(cell)) return false;
        if (!crops.TryGetValue(cell, out var state))
        {
            if (inventory == null || !inventory.TryRemoveItem(StormRoofRun.StormSave.Seeds, 1))
            {
                ItemPickupUIController.instance?.ShowPopup(GameSession.Data.storm.introduced
                    ? "Need seeds? Help fix roofs in the village!"
                    : "You’ll need Wheat Seeds to plant here.", null);
                return true;
            }
            crops[cell] = new CropState { definition = wheatCrop, stage = 0, nextStageTime = Time.time + Mathf.Max(0.1f, wheatCrop.secondsPerStage) };
            cropTilemap.SetTile(cell, wheatCrop.growthTiles[0]);
            return true;
        }
        if (state.stage < state.definition.growthTiles.Length - 1) return true;
        if (inventory == null) inventory = FindAnyObjectByType<InventoryController>();
        if (inventory == null || !inventory.AddItem(state.definition.harvestItemId, state.definition.harvestYield))
        {
            if (ItemPickupUIController.instance != null) ItemPickupUIController.instance.ShowPopup("Inventory full — crop kept", null);
            return true;
        }
        if (ItemPickupUIController.instance != null)
            ItemPickupUIController.instance.ShowPopup($"{state.definition.cropId} x{state.definition.harvestYield}", cropTilemap.GetSprite(cell));
        cropTilemap.SetTile(cell, null);
        crops.Remove(cell);
        return true;
    }
    public List<CropSaveData> Capture()
    {
        var saved = new List<CropSaveData>();
        foreach (var entry in crops)
            saved.Add(new CropSaveData { cell = entry.Key, cropId = entry.Value.definition.cropId, stage = entry.Value.stage, secondsRemaining = Mathf.Max(0, entry.Value.nextStageTime - Time.time) });
        return saved;
    }
    public void Restore(List<CropSaveData> saved)
    {
        if (cropTilemap == null || soilTilemap == null) return;
        foreach (var cell in crops.Keys) cropTilemap.SetTile(cell, null);
        crops.Clear();
        if (saved == null || !Valid(wheatCrop)) return;
        foreach (var entry in saved)
        {
            if (entry == null || entry.cropId != wheatCrop.cropId || !soilTilemap.HasTile(entry.cell) || float.IsNaN(entry.secondsRemaining) || float.IsInfinity(entry.secondsRemaining)) continue;
            int stage = Mathf.Clamp(entry.stage, 0, wheatCrop.growthTiles.Length - 1);
            crops[entry.cell] = new CropState { definition = wheatCrop, stage = stage, nextStageTime = Time.time + Mathf.Clamp(entry.secondsRemaining, 0, Mathf.Max(0.1f, wheatCrop.secondsPerStage)) };
            cropTilemap.SetTile(entry.cell, wheatCrop.growthTiles[stage]);
        }
    }
}
