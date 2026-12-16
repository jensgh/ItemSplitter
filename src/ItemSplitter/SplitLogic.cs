using System;

namespace ItemSplitter
{
    internal static class SplitLogic
    {
        /// <summary>
        /// Divides <paramref name="total"/> into <paramref name="count"/> stacks as evenly as possible.
        /// The first stacks get the remainder, e.g. 10 into 3 = [4, 3, 3].
        /// </summary>
        public static int[] ComputeAmounts(int total, int count)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            if (count > total) count = total;

            var amounts = new int[count];
            int baseAmount = total / count;
            int remainder = total % count;
            for (int i = 0; i < count; i++)
                amounts[i] = baseAmount + (i < remainder ? 1 : 0);
            return amounts;
        }

        public static string Preview(int total, int count)
        {
            int[] amounts = ComputeAmounts(total, count);
            int hi = amounts[0], lo = amounts[amounts.Length - 1];
            return hi == lo ? $"{count} stacks of {hi}" : $"{count} stacks of {lo}-{hi}";
        }

        public static bool CanSplit(ItemDrop.ItemData item)
        {
            return item != null && item.m_stack > 1 && item.m_shared.m_maxStackSize > 1;
        }

        /// <summary>Largest number of stacks this item can be split into in this inventory.</summary>
        public static int MaxStacks(Inventory inventory, ItemDrop.ItemData item)
        {
            if (inventory == null || !CanSplit(item)) return 1;
            return Math.Min(item.m_stack, inventory.GetEmptySlots() + 1);
        }

        /// <summary>
        /// Splits <paramref name="item"/> into <paramref name="count"/> stacks, placing the new stacks
        /// in empty slots of the same inventory. Returns the number of stacks that exist afterwards.
        /// </summary>
        public static int Split(Inventory inventory, ItemDrop.ItemData item, int count)
        {
            count = Math.Min(count, MaxStacks(inventory, item));
            if (count < 2) return 1;

            int[] amounts = ComputeAmounts(item.m_stack, count);
            int made = 1;

            // amounts[0] stays in the original slot; move the rest out.
            for (int i = 1; i < amounts.Length; i++)
            {
                Vector2i slot = inventory.FindEmptySlot(inventory.TopFirst(item));
                if (slot.x < 0 || slot.y < 0) break;

                PlaceNewStack(inventory, item, amounts[i], slot);
                made++;
            }

            return made;
        }

        /// <summary>
        /// Puts a copy of <paramref name="item"/> with <paramref name="amount"/> units in an empty slot and
        /// takes the same amount off the original.
        /// Done by hand on purpose: Inventory.AddItem(item, amount, x, y) is private, its signature changed
        /// between game versions, and in current versions it already reduces the source stack.
        /// </summary>
        private static void PlaceNewStack(Inventory inventory, ItemDrop.ItemData item, int amount, Vector2i slot)
        {
            ItemDrop.ItemData copy = item.Clone();
            copy.m_stack = amount;
            copy.m_gridPos = slot;
            copy.m_equipped = false; // only the original stays equipped (e.g. equipped arrows)
            inventory.m_inventory.Add(copy);
            inventory.RemoveItem(item, amount); // reduces the original stack and notifies listeners
        }
    }
}
