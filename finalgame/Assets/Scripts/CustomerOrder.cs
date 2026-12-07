using UnityEngine;

namespace BrewRush
{
    public sealed class CustomerOrder
    {
        private readonly ItemDefinition[] items;
        private readonly bool[] delivered;
        private int deliveredCount;
        private bool resolved;

        public int Count => items.Length;
        public bool IsComplete => deliveredCount == Count;

        internal CustomerOrder(ItemDefinition[] items)
        {
            this.items = items;
            delivered = new bool[items.Length];
        }

        public ItemDefinition ItemAt(int index) => items[index];
        public bool IsDelivered(int index) => delivered[index];

        internal bool CanFulfill(ItemDefinition item) => FindPendingItem(item) >= 0;

        internal bool TryFulfill(ItemDefinition item)
        {
            int index = FindPendingItem(item);
            if (index < 0)
                return false;
            delivered[index] = true;
            deliveredCount++;
            return true;
        }

        internal bool TryResolve(bool served)
        {
            if (resolved || served != IsComplete)
                return false;
            resolved = true;
            return true;
        }

        private int FindPendingItem(ItemDefinition item)
        {
            if (resolved || item == null)
                return -1;
            for (int i = 0; i < Count; i++)
            {
                if (items[i] == item && !delivered[i])
                    return i;
            }
            return -1;
        }

        internal static CustomerOrder Generate(ItemDefinition[] menu, float twoItemChance)
        {
            var items = new ItemDefinition[(twoItemChance >= 1f ||
                (twoItemChance > 0f && Random.value < twoItemChance)) ? 2 : 1];
            for (int i = 0; i < items.Length; i++)
                items[i] = menu[Random.Range(0, menu.Length)];
            return new CustomerOrder(items);
        }
    }
}
