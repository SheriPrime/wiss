using CocoaCave;
using Honeywick;
using MilkMoon;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IngredientMenu
{
    const string Root = "Tools/Wissgame/Give Ingredient/";

    [MenuItem(Root + "Egg")] static void Egg() => Give(1);
    [MenuItem(Root + "Milk")] static void Milk() => Give(MilkMoonAssets.Load().milkId);
    [MenuItem(Root + "Wheat")] static void Wheat() => Give(MilkMoonAssets.Load().wheatId);
    [MenuItem(Root + "Sugar")] static void Sugar() => Give(MarketCounter.Sugar);
    [MenuItem(Root + "Cocoa Pod")] static void Pod() => Give(CocoaCaveSession.Pod);
    [MenuItem(Root + "Chocolate")] static void Chocolate() => Give(CocoaCaveSession.Chocolate);
    [MenuItem(Root + "Moon Milk")] static void MoonMilk() => Give(MilkMoonAssets.Load().moonMilkId);
    [MenuItem(Root + "Wood (Furnace)")] static void Wood() => Give(3);

    [MenuItem(Root + "Egg", true)]
    [MenuItem(Root + "Milk", true)]
    [MenuItem(Root + "Wheat", true)]
    [MenuItem(Root + "Sugar", true)]
    [MenuItem(Root + "Cocoa Pod", true)]
    [MenuItem(Root + "Chocolate", true)]
    [MenuItem(Root + "Moon Milk", true)]
    [MenuItem(Root + "Wood (Furnace)", true)]
    static bool CanGive() => EditorApplication.isPlaying && SceneManager.GetActiveScene().name != "menu";

    static void Give(int id)
    {
        if (!CanGive()) return;
        var inventory = Object.FindAnyObjectByType<InventoryController>();
        if (inventory != null)
        {
            if (inventory.AddItem(id))
            {
                MilkMoonRewards.SyncInventory(inventory);
                return;
            }
        }
        else
        {
            // Home and mini-games use the session bag without an inventory UI.
            var catalog = MilkMoonAssets.Load();
            var bag = new InventoryModel(MilkMoonRewards.Data.inventoryCapacity);
            bag.Restore(GameSession.Data.inventoryItems, catalog.StackLimit);
            if (bag.TryAdd(id, 1, catalog.StackLimit(id)))
            {
                GameSession.Data.inventoryItems = bag.Snapshot();
                return;
            }
        }
        Debug.LogWarning($"Could not give item {id}. Check inventory space and the item catalog.");
    }
}
