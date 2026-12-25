using System.Collections.Generic;

namespace StormRoofRun
{
    [System.Serializable]
    public sealed class StormSave
    {
        public const int Seeds = 8;
        public const int GoalSeeds=5, BonusSeeds=7, BonusPercent=90;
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

        public int Deliver(InventoryController bag)
        {
            int amount = pending;
            if (amount <= 0 || !bag) return 0;
            int space = 0;
            for (int i = 0; i < bag.Model.Capacity; i++)
            {
                var stack = bag.Model.Get(i);
                if (stack == null) space += 99;
                else if (stack.itemID == Seeds) space += 99 - stack.quantity;
            }
            amount = System.Math.Min(amount, space);
            if (amount <= 0 || !bag.AddItem(Seeds, amount)) return 0;
            pending -= amount;
            GameSession.Data.inventoryItems = bag.GetInventoryItems();
            return amount;
        }
    }
}
