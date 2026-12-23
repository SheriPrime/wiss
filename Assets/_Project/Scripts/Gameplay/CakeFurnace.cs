using System;
using System.Collections.Generic;
using CocoaCave;
using MilkMoon;
using UnityEngine;

public sealed class CakeFurnace : MonoBehaviour, IInteractable
{
    const int Egg = 1, Wood = 3, Cake = 9;
    const int BakeSeconds = 30;
    public Animator flames;
    public Sprite cold;
    MilkMoonAssets catalog;
    bool nearby;
    string message;
    float messageUntil;

    static SaveData Data => GameSession.Data;
    static bool Baking => Data.cakeReadyUtcTicks > DateTime.UtcNow.Ticks;
    static bool Ready => Data.cakeReadyUtcTicks != 0 && !Baking;

    void Awake() => catalog = MilkMoonAssets.Load();

    void Update()
    {
        bool burning = Data.furnaceLit && !Ready;
        if (flames.enabled == burning) return;
        flames.enabled = burning;
        if (!burning) GetComponent<SpriteRenderer>().sprite = cold;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerInteraction>()) nearby = true;
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerInteraction>()) nearby = false;
    }

    public string GetInteractPrompt()
    {
        if (Ready) return "Cake ready!   E  Collect";
        if (Baking)
        {
            var left = TimeSpan.FromTicks(Data.cakeReadyUtcTicks - DateTime.UtcNow.Ticks);
            return $"Baking chocolate cake...  {Math.Ceiling(left.TotalSeconds)}s";
        }
        return Data.furnaceLit ? "E  Bake chocolate cake" : "E  Light furnace with 1 wood";
    }

    public void Interact()
    {
        if (GameplayState.WorldInputBlocked || Baking) return;
        // Home has no inventory canvas. Use the same saved bag as the mini-games.
        var bag = new InventoryModel(MilkMoonRewards.Data.inventoryCapacity);
        bag.Restore(Data.inventoryItems, catalog.StackLimit);
        bool collected = Ready;
        if (collected)
        {
            if (!bag.TryAdd(Cake, 1, catalog.StackLimit(Cake)))
            {
                Show("Cake ready! Make room in your bag.");
                return;
            }
            Data.cakeReadyUtcTicks = 0;
            Data.furnaceLit = false;
            Show("Chocolate cake added to your bag!");
        }
        else
        {
            if (!Data.furnaceLit && !bag.TryRemoveItem(Wood, 1))
            {
                Show("Bring 1 wood to light the furnace.");
                return;
            }
            Data.furnaceLit = true;
            int cocoa = bag.Count(CocoaCaveSession.Chocolate) > 0
                ? CocoaCaveSession.Chocolate : CocoaCaveSession.Pod;
            var missing = new List<string>();
            if (bag.Count(Egg) == 0) missing.Add("egg");
            if (bag.Count(catalog.milkId) == 0) missing.Add("milk");
            if (bag.Count(catalog.wheatId) == 0) missing.Add("wheat");
            if (bag.Count(Honeywick.MarketCounter.Sugar) == 0) missing.Add("sugar (5 coins at the farm stall)");
            if (bag.Count(cocoa) == 0) missing.Add("cocoa or chocolate");
            if (missing.Count > 0)
                Show("Still need " + string.Join(", ", missing));
            else
            {
                bag.TryRemoveItem(Egg, 1);
                bag.TryRemoveItem(catalog.milkId, 1);
                bag.TryRemoveItem(catalog.wheatId, 1);
                bag.TryRemoveItem(cocoa, 1);
                bag.TryRemoveItem(Honeywick.MarketCounter.Sugar, 1);
                Data.cakeReadyUtcTicks = DateTime.UtcNow.AddSeconds(BakeSeconds).Ticks;
                messageUntil = 0;
            }
        }
        Data.inventoryItems = bag.Snapshot();
        SaveController.SaveBeforeTravel();
        // Provisional finale hook. The collected cake is durable before staging.
        if (collected) BirthdayFinale.BirthdayFinale.TryBegin();
    }

    void Show(string text)
    {
        message = text;
        messageUntil = Time.unscaledTime + 4;
    }

    void OnGUI()
    {
        if (GameplayState.WorldInputBlocked || (!nearby && !Data.furnaceLit)) return;
        var style = new GUIStyle(GUI.skin.box) {
            alignment = TextAnchor.MiddleCenter, wordWrap = true,
            fontSize = Mathf.Clamp(Screen.height / 32, 14, 32)
        };
        style.normal.textColor = new Color(1, .94f, .81f);
        string label = nearby && Time.unscaledTime < messageUntil ? message : GetInteractPrompt();
        if (!nearby && !Baking) label = Ready ? "Your chocolate cake is ready!" : "Furnace lit";
        float width = Mathf.Min(Screen.width * .95f, style.fontSize * 26);
        GUI.Box(new Rect((Screen.width - width) / 2, Screen.height * .05f, width, style.fontSize * 3), label, style);
    }
}
