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

                if (!inventory.AddItem(item, amounts[i], slot.x, slot.y))
                {
                    Plugin.LogWarning($"Could not place stack at {slot.x},{slot.y}");
                    break;
                }
                inventory.RemoveItem(item, amounts[i]);
                made++;
            }

            return made;
        }
    }
}
