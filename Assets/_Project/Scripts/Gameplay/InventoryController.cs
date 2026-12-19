using System.Collections.Generic;
using UnityEngine;

public class InventoryController : MonoBehaviour
{
    public event System.Action Changed;
    public GameObject inventoryUI;
    public GameObject slotPrefab;
    public int slotCount = 24;
    public GameObject[] itemPrefabs;
    private ItemDictionary itemDictionary;
    private InventoryModel model;
    private readonly List<Slot> slots = new List<Slot>();
    public InventoryModel Model { get { Initialize(); return model; } }
    void Awake() => Initialize();

    public void Initialize()
    {
        if (model != null) return;
        itemDictionary = FindAnyObjectByType<ItemDictionary>();
        if (itemDictionary != null) itemDictionary.Rebuild();
        model = new InventoryModel(slotCount);
        if (inventoryUI == null || slotPrefab == null) { Debug.LogError("Inventory UI and slot prefab must be assigned.", this); return; }
        foreach (Transform child in inventoryUI.transform)
            if (child.TryGetComponent<Slot>(out var slot)) slots.Add(slot);
        while (slots.Count < model.Capacity)
        {
            var slot = Instantiate(slotPrefab, inventoryUI.transform).GetComponent<Slot>();
            if (slot == null) { Debug.LogError("Slot prefab has no Slot component.", this); break; }
            slots.Add(slot);
        }
        for (int i = 0; i < slots.Count; i++) slots[i].Bind(this, i);
        Refresh();
    }
    public bool AddItem(GameObject prefab)
    {
        var item = prefab != null ? prefab.GetComponent<Item>() : null;
        return item != null && AddItem(item.itemID, item.quantity);
    }
    public bool AddItem(int itemId, int quantity = 1)
    {
        Initialize();
        var item = itemDictionary != null ? itemDictionary.GetItem(itemId) : null;
        if (item == null || !model.TryAdd(itemId, quantity, Mathf.Max(1, item.maxStack))) return false;
        Refresh();
        return true;
    }
    public bool TryRemoveItem(int itemId, int quantity)
    {
        if (!Model.TryRemoveItem(itemId, quantity)) return false;
        Refresh();
        Changed?.Invoke();
        return true;
    }
    public bool RemoveItem(int index, int quantity = 1)
    {
        if (!Model.TryRemove(index, quantity)) return false;
        Refresh(); Changed?.Invoke(); return true;
    }
    public void SwapSlots(int from, int to) { if (Model.Swap(from, to)) Refresh(); }
    public List<InventorySaveData> GetInventoryItems() => Model.Snapshot();
    public void SetInventoryItems(List<InventorySaveData> saved, bool notify = false)
    {
        Initialize();
        model.Restore(saved, id => itemDictionary != null ? itemDictionary.GetItem(id)?.maxStack ?? 0 : 0);
        Refresh();
        if (notify) Changed?.Invoke();
    }
    void Refresh()
    {
        for (int i = 0; i < slots.Count; i++)
        {
            var entry = model.Get(i);
            slots[i].Render(entry, entry != null && itemDictionary != null ? itemDictionary.GetItem(entry.itemID) : null);
        }
    }
}
