using System;
using System.Linq;
using System.Threading.Tasks;
using CocoaCave;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Honeywick
{
    // Run in EnterLobby with a fresh /tmp/wiss-sugar-*.json test save and the opening skipped.
    public static class PlayCheckMarket
    {
        static void Require(bool ok, string message)
        {
            if (!ok) throw new Exception(message);
        }

        public static async Task<string> Run()
        {
            Require(Application.isPlaying && GameSession.SavePath.StartsWith("/tmp/wiss-sugar-"), "Use an isolated save");
            var counters = Object.FindObjectsByType<MarketCounter>();
            var stall = counters.Single(c => !c.bakery);
            var baker = counters.Single(c => c.bakery);
            var bag = Object.FindAnyObjectByType<InventoryController>();
            var saver = Object.FindAnyObjectByType<SaveController>();
            var catalog = MilkMoon.MilkMoonAssets.Load();
            int Count(int id) => bag.Model.Count(id);
            async Task Click(MarketCounter shop, int index)
            {
                if (!shop.panel.IsOpen) shop.Interact();
                await Task.Delay(80);
                Require(shop.panel.IsOpen && shop.panel.buttons[index].gameObject.activeSelf, "Missing market row");
                shop.panel.buttons[index].onClick.Invoke();
            }

            const int sugar = MarketCounter.Sugar;
            GameSession.SetCoins(4);
            await Click(stall, 0);
            Require(Count(sugar) == 0 && GameSession.Coins == 4, "Insufficient coins");
            Require(stall.panel.labels[0].text.Contains("sugar") && stall.panel.labels[1].text == "Leave" &&
                    !stall.panel.buttons[2].gameObject.activeSelf, "Only sugar should be for sale");
            var full = new InventoryModel(bag.slotCount);
            int limit = catalog.StackLimit(4);
            Require(full.TryAdd(4, bag.slotCount * limit, limit), "Fill bag");
            bag.SetInventoryItems(full.Snapshot());
            GameSession.SetCoins(5);
            await Click(stall, 0);
            Require(GameSession.Coins == 5 && Count(sugar) == 0, "Full bag");
            stall.panel.Close();

            var ingredients = new InventoryModel(bag.slotCount);
            foreach (int id in new[]{ 1, 2, 3, 4, 5, 6, 7 })
                Require(ingredients.TryAdd(id, 2, catalog.StackLimit(id)), "Ingredient " + id);
            bag.SetInventoryItems(ingredients.Snapshot());
            GameSession.SetCoins(0);
            CocoaCaveSession.Data.quest = ForagerCocoaQuest.Active;
            await Click(baker, 4);
            Require(Count(6) == 2 && GameSession.Coins == 0, "Quest pods");
            CocoaCaveSession.Data.quest = ForagerCocoaQuest.Complete;
            var ids = new[]{ 4, 1, 2, 5, 6, 7 };
            var prices = new[]{ 2, 3, 3, 5, 5, 5 };
            for (int i = 0; i < ids.Length; i++)
            {
                int before = GameSession.Coins;
                await Click(baker, i);
                Require(Count(ids[i]) == 1 && GameSession.Coins == before + prices[i], "Sale " + ids[i]);
            }
            await Click(baker, 4);
            await Click(baker, 5);
            Require(Count(6) == 0 && Count(7) == 1, "Keep last chocolate");
            baker.panel.Close();

            GameSession.SetCoins(5);
            await Click(stall, 0);
            stall.panel.Close();
            saver.LoadGame();
            Require(Count(sugar) == 1 && GameSession.Coins == 0 && Count(1) == 1, "Sugar purchase after reload");
            Object.FindAnyObjectByType<LevelLoader>().LoadScene("home");
            double deadline = Time.realtimeSinceStartupAsDouble + 12;
            while (GameplayState.Transitioning || !Object.FindAnyObjectByType<CakeFurnace>())
            {
                Require(Time.realtimeSinceStartupAsDouble < deadline, "Home travel");
                await Task.Delay(100);
            }
            var furnace = Object.FindAnyObjectByType<CakeFurnace>();
            var saved = GameSession.Data.inventoryItems;
            GameSession.Data.inventoryItems = saved.Where(i => i.itemID != sugar).ToList();
            furnace.Interact();
            Require(GameSession.Data.cakeReadyUtcTicks == 0 && MilkMoon.MilkMoonRewards.Count(1) == 1, "Missing sugar");
            GameSession.Data.inventoryItems.Add(saved.Single(i => i.itemID == sugar));
            var cocoa = GameSession.Data.inventoryItems.Single(i => i.itemID == CocoaCaveSession.Chocolate);
            cocoa.itemID = CocoaCaveSession.Pod;
            CocoaCaveSession.Data.quest = ForagerCocoaQuest.Active;
            furnace.Interact();
            Require(!Object.FindAnyObjectByType<HearthKitchen>() && !GameplayState.ModalOpen &&
                MilkMoon.MilkMoonRewards.Count(CocoaCaveSession.Pod) == 1, "Quest pod cannot open the recipe");
            cocoa.itemID = CocoaCaveSession.Chocolate;
            furnace.Interact();
            var kitchen = Object.FindAnyObjectByType<HearthKitchen>();
            Require(kitchen && MilkMoon.MilkMoonRewards.Count(sugar) == 1, "Chocolate still works during the quest");
            deadline = Time.realtimeSinceStartupAsDouble + 15;
            for (int i = 0; i <= 5; i++)
            {
                if (i < 5) kitchen.Add(i);
                else kitchen.Stir(4);
                while (kitchen.Busy)
                {
                    Require(Time.realtimeSinceStartupAsDouble < deadline, "Kitchen timeout");
                    await Task.Delay(40);
                }
            }
            kitchen.Bake();
            kitchen.Leave();
            Require(GameSession.Reload() && GameSession.Data.cakeReadyUtcTicks > DateTime.UtcNow.Ticks &&
                    MilkMoon.MilkMoonRewards.Count(sugar) == 0, "Baking consumes sugar");
            return "Six sales, quest protection, full bag, insufficient funds, sugar-only purchase, reload and baking passed";
        }
    }
}
