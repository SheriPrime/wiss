using CocoaCave;
using UnityEngine;

namespace Honeywick
{
    public sealed class MarketCounter : MonoBehaviour, IInteractable
    {
        public MilkMoon.ModalPanel panel;
        public bool bakery;
        InventoryController bag;

        public const int Sugar = 10, SugarPrice = 5;
        static readonly (int id, string name, int price)[] Offers =
        {
            (4, "wheat", 2),
            (1, "egg", 3),
            (2, "milk", 3),
            (5, "Moon Milk", 5),
            (CocoaCaveSession.Pod, "cocoa pod", 5),
            (CocoaCaveSession.Chocolate, "chocolate", 5)
        };

        public string GetInteractPrompt() => bakery ? "E  Sell ingredients" : "E  Buy sugar";

        public void Interact()
        {
            if (GameplayState.WorldInputBlocked) return;
            bag = FindAnyObjectByType<InventoryController>();
            if (bag) Show(bakery ? "Sell your spare ingredients here." : "Need coins? Sell ingredients at the bakery.");
        }

        void Show(string message, int selected = 0)
        {
            if (!bakery)
            {
                panel.Show("FARM STALL", $"{message}\n{GameSession.Coins} coins   /   {bag.Model.Count(Sugar)} sugar", 2, panel.Close);
                panel.Row(0, $"Buy 1 sugar for {SugarPrice} coins", () => Show(BuySugar(bag)));
                panel.Row(1, "Leave", panel.Close);
                return;
            }

            panel.Show("BAKER'S COUNTER", $"{message}\n{GameSession.Coins} coins   /   Sugar costs {SugarPrice} at the farm stall.", Offers.Length + 1, panel.Close);
            for (int i = 0; i < Offers.Length; i++)
            {
                int index = i;
                var offer = Offers[i];
                panel.Row(i, $"Sell 1 {offer.name} for {offer.price} coins   ({bag.Model.Count(offer.id)} held)", () => Sell(index));
            }
            panel.Row(Offers.Length, "Leave", panel.Close);
            panel.Select(selected);
        }

        public static string BuySugar(InventoryController inventory)
        {
            if (GameSession.Coins < SugarPrice) return "Sell ingredients at the bakery to earn 5 coins.";
            return Trade(inventory, Sugar, -SugarPrice, "Bought 1 sugar.");
        }

        void Sell(int index)
        {
            var (id, name, price) = Offers[index];
            string message;
            if (bag.Model.Count(id) == 0)
                message = $"You have no {name} to sell.";
            else if (id == CocoaCaveSession.Pod && CocoaCaveSession.Data.quest == ForagerCocoaQuest.Active)
                message = "The forager needs all 10 pods. Bring them back first.";
            else if ((id == CocoaCaveSession.Pod || id == CocoaCaveSession.Chocolate) &&
                     bag.Model.Count(CocoaCaveSession.Pod) + bag.Model.Count(CocoaCaveSession.Chocolate) == 1)
                message = "Keep the last one for your cake.";
            else if (GameSession.Coins > int.MaxValue - price)
                message = "Your coin purse is full.";
            else
                message = Trade(bag, id, price, $"Sold 1 {name} for {price} coins.");
            Show(message, index);
        }

        static string Trade(InventoryController inventory, int id, int coins, string receipt)
        {
            const string failed = "Could not save. Nothing traded. Try again.";
            var saver = FindAnyObjectByType<SaveController>();
            if (!saver || GameplayState.Transitioning) return failed;
            var catalog = MilkMoon.MilkMoonAssets.Load();
            var next = new InventoryModel(inventory.slotCount);
            next.Restore(inventory.GetInventoryItems(), catalog.StackLimit);
            if (coins < 0)
            {
                if (!next.TryAdd(id, 1, catalog.StackLimit(id))) return "Make room in your bag for sugar.";
            }
            else if (!next.TryRemoveItem(id, 1)) return failed;

            // Commit coins and inventory together before notifying pending reward listeners.
            saver.Capture();
            var data = GameSession.Data;
            var previous = data.inventoryItems;
            data.inventoryItems = next.Snapshot();
            data.coins += coins;
            if (!GameSession.Save())
            {
                data.inventoryItems = previous;
                data.coins -= coins;
                return failed;
            }
            inventory.SetInventoryItems(data.inventoryItems, notify: true);
            GameSession.SetCoins(data.coins);
            return receipt;
        }
    }
}
