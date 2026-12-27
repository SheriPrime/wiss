using System.Collections.Generic;

namespace StormRoofRun
{
    [System.Serializable]
    public sealed class StormSave
    {
        public const int Seeds = 8;
        public const int GoalSeeds=5, BonusSeeds=7, BonusPercent=90;
        // The furnace needs wood, wheat, egg, milk, sugar and cocoa or chocolate.
        const int IngredientSlots = 6;
        public bool introduced;
        public int pending;
        public List<string> completed = new List<string>();

        public int Complete(string id, bool won, int fixedRoofs, int total)
        {
            if (string.IsNullOrEmpty(id) || completed.Contains(id)) return 0;
            int reward = !won ? 2 : total > 0 && fixedRoofs * 100 >= total * BonusPercent ? BonusSeeds : GoalSeeds;
            completed.Add(id);
            pending += reward;
            return reward;
        }

        internal void ReserveIngredientSlots(InventoryController bag)
        {
            // Older saves can have seeds in every slot. Keep the other items in place.
            int kept = 0;
            var items = bag.GetInventoryItems();
            int excess = 0;
            items.RemoveAll(item =>
            {
                if (item.itemID != Seeds || ++kept <= bag.Model.Capacity - IngredientSlots) return false;
                excess += item.quantity;
                return true;
            });
            if (excess == 0 || pending > int.MaxValue - excess) return;

            pending += excess;
            bag.SetInventoryItems(items);
            GameSession.Data.inventoryItems = items;
        }

        public int Deliver(InventoryController bag, bool refill = false)
        {
            if (pending <= 0 || !bag) return 0;
            int limit = MilkMoon.MilkMoonAssets.Load().StackLimit(Seeds);
            int empty = 0, stacks = 0, space = 0;
            for (int i = 0; i < bag.Model.Capacity; i++)
            {
                var stack = bag.Model.Get(i);
                if (stack == null) empty++;
                else if (stack.itemID == Seeds)
                {
                    stacks++;
                    space += limit - stack.quantity;
                }
            }
            int newStacks = System.Math.Min(empty, bag.Model.Capacity - IngredientSlots - stacks);
            // Refill when a stack opens up, without a pickup popup for every seed planted.
            if (refill && newStacks <= 0) return 0;
            int amount = System.Math.Min(pending, space + System.Math.Max(0, newStacks) * limit);
            if (amount <= 0 || !bag.AddItem(Seeds, amount)) return 0;
            pending -= amount;
            GameSession.Data.inventoryItems = bag.GetInventoryItems();
            return amount;
        }
    }
}
