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
    static bool PodsReserved => CocoaCaveSession.Data.quest == ForagerCocoaQuest.Active;
    internal int Roses { get; set; }
    internal static float SecondsLeft => Mathf.Clamp(
        (float)TimeSpan.FromTicks(Data.cakeReadyUtcTicks - DateTime.UtcNow.Ticks).TotalSeconds, 0, BakeSeconds);
    internal static float BakeProgress => 1 - SecondsLeft / BakeSeconds;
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
        if (Baking) return $"E  Check cake   {Mathf.CeilToInt(SecondsLeft)}s";
        return Data.furnaceLit ? "E  Make chocolate cake" : "E  Light furnace with 1 wood";
    }

    InventoryModel Bag()
    {
        // Home has no inventory canvas. Use the same saved bag as the mini-games.
        var bag = new InventoryModel(MilkMoonRewards.Data.inventoryCapacity);
        bag.Restore(Data.inventoryItems, catalog.StackLimit);
        return bag;
    }

    public void Interact()
    {
        if (GameplayState.WorldInputBlocked) return;
        if (Baking)
        {
            OpenKitchen(true, false);
            return;
        }
        var bag = Bag();
        if (Ready)
        {
            if (!bag.TryAdd(Cake, 1, catalog.StackLimit(Cake)))
            {
                Show("Cake ready! Make room in your bag.");
                return;
            }
            if (!SaveFurnace(bag, false, 0)) return;
            Show("Chocolate cake added to your bag!");
            // The collected cake is durable before staging.
            BirthdayFinale.BirthdayFinale.TryBegin();
            return;
        }

        if (!Data.furnaceLit)
        {
            if (!bag.TryRemoveItem(Wood, 1))
            {
                Show("Bring 1 wood to light the furnace.");
                return;
            }
            if (!SaveFurnace(bag, true, 0)) return;
        }

        int cocoa = bag.Count(CocoaCaveSession.Chocolate) > 0
            ? CocoaCaveSession.Chocolate : CocoaCaveSession.Pod;
        var missing = new List<string>();
        if (bag.Count(Egg) == 0) missing.Add("egg");
        if (bag.Count(catalog.milkId) == 0) missing.Add("milk");
        if (bag.Count(catalog.wheatId) == 0) missing.Add("wheat");
        if (bag.Count(Honeywick.MarketCounter.Sugar) == 0) missing.Add("sugar (5 coins at the farm stall)");
        if (cocoa == CocoaCaveSession.Pod && PodsReserved)
            missing.Add("cocoa from the forager (bring 10 pods)");
        else if (bag.Count(cocoa) == 0) missing.Add("cocoa or chocolate");
        if (missing.Count > 0)
            Show("Still need " + string.Join(", ", missing));
        else
            OpenKitchen(false, cocoa == CocoaCaveSession.Pod);
    }

    void OpenKitchen(bool baking, bool pod)
    {
        messageUntil = 0;
        var root = new GameObject("Baking bench", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        root.AddComponent<HearthKitchen>().Open(this, baking, pod);
    }

    internal bool StartBake(bool pod)
    {
        // Prep is a preview. Charge the displayed recipe once, only when the pan goes in.
        if (!Data.furnaceLit || Data.cakeReadyUtcTicks != 0 || (pod && PodsReserved)) return false;
        var bag = Bag();
        int cocoa = pod ? CocoaCaveSession.Pod : CocoaCaveSession.Chocolate;
        foreach (int id in new[] { Egg, catalog.milkId, catalog.wheatId, cocoa, Honeywick.MarketCounter.Sugar })
            if (!bag.TryRemoveItem(id, 1)) return false;
        if (!SaveFurnace(bag, true, DateTime.UtcNow.AddSeconds(BakeSeconds).Ticks)) return false;
        Roses = 0;
        return true;
    }

    bool SaveFurnace(InventoryModel bag, bool lit, long ready)
    {
        var previous = (Data.inventoryItems, Data.furnaceLit, Data.cakeReadyUtcTicks);
        Data.inventoryItems = bag.Snapshot();
        Data.furnaceLit = lit;
        Data.cakeReadyUtcTicks = ready;
        if (SaveController.SaveBeforeTravel()) return true;
        (Data.inventoryItems, Data.furnaceLit, Data.cakeReadyUtcTicks) = previous;
        Show("Could not save. Please try again.");
        return false;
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
        if (!nearby) label = Baking ? $"Cake baking   {Mathf.CeilToInt(SecondsLeft)}s"
            : Ready ? "Your chocolate cake is ready!" : "Furnace lit";
        bool timer = Baking;
        float width = Mathf.Min(Screen.width * .95f, style.fontSize * (timer ? 12 : 26));
        GUI.Box(new Rect((Screen.width - width) / 2, Screen.height * .05f, width, style.fontSize * 3), label, style);
        if (timer)
        {
            var old = GUI.color;
            GUI.color = HearthView.Gold;
            GUI.DrawTexture(new Rect((Screen.width-width)/2, Screen.height*.05f+style.fontSize*3,
                width*BakeProgress, Mathf.Max(2,style.fontSize/6)), Texture2D.whiteTexture);
            GUI.color = old;
        }
    }
}
