using System.Collections.Generic;
using System.Linq;

namespace ItemSplitter
{
    internal static class ShareLogic
    {
        /// <summary>
        /// Moves 1/<paramref name="people"/> of every item type (same item + quality) from the
        /// container into the player's inventory, rounded down. Returns a message for the player.
        /// </summary>
        public static string TakeShare(Inventory container, Inventory player, int people)
        {
            if (container == null || player == null || people < 2) return null;

            var groups = container.GetAllItems()
                .GroupBy(i => (i.m_shared.m_name, i.m_quality))
                .ToList();

            int typesTaken = 0, typesTooFew = 0;
            bool full = false;

            foreach (var group in groups)
            {
                int total = group.Sum(i => i.m_stack);
                int remaining = total / people;
                if (remaining == 0)
                {
                    typesTooFew++;
                    continue;
                }

                bool tookAny = false;
                // Take from the smallest stacks first so the chest keeps tidy full stacks.
                foreach (var item in group.OrderBy(i => i.m_stack).ToList())
                {
                    if (remaining == 0) break;
                    int take = System.Math.Min(remaining, item.m_stack);

                    if (!player.CanAddItem(item, take))
                    {
                        full = true;
                        break;
                    }

                    ItemDrop.ItemData copy = item.Clone();
                    copy.m_stack = take;
                    if (!player.AddItem(copy))
                    {
                        full = true;
                        break;
                    }
                    container.RemoveItem(item, take);
                    remaining -= take;
                    tookAny = true;
                }

                if (tookAny) typesTaken++;
                if (full) break;
            }

            var parts = new List<string> { $"Took 1/{people} of {typesTaken} item type(s)" };
            if (typesTooFew > 0) parts.Add($"{typesTooFew} type(s) had fewer than {people} and were left");
            if (full) parts.Add("your inventory is full");
            return string.Join("\n", parts);
        }
    }
}
