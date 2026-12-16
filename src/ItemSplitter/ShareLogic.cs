using System;
using System.Collections.Generic;
using System.Linq;

namespace ItemSplitter
{
    /// <summary>
    /// "Take 1/N of a chest". The share is worked out once, when N is picked, and remembered
    /// as a plan. Taking then moves what fits; anything that doesn't fit stays owed and can be
    /// taken later with "Resume share" without being shared again.
    /// Only one plan is kept, in memory: starting a new share or logging out forgets it.
    /// </summary>
    internal static class ShareLogic
    {
        internal sealed class OwedItem
        {
            public string Name;        // m_shared.m_name token
            public int Quality;
            public string DisplayName; // localized, for messages
            public int Amount;
        }

        internal sealed class SharePlan
        {
            public Inventory Container;
            public Player Player;
            public int People;
            public List<OwedItem> Owed = new List<OwedItem>();
            public int TotalOwed => Owed.Sum(o => o.Amount);
        }

        private const int MaxNamesInMessage = 4;

        public static SharePlan Active { get; private set; }

        /// <summary>The unfinished plan for this chest, or null.</summary>
        public static SharePlan PlanFor(Inventory container)
        {
            SharePlan plan = Active;
            if (plan == null || container == null) return null;
            if (plan.Container != container || plan.Player != Player.m_localPlayer || plan.TotalOwed == 0)
                return null;
            return plan;
        }

        /// <summary>Works out a new 1/<paramref name="people"/> share of the chest and takes what fits.</summary>
        public static string StartShare(Inventory container, Inventory player, int people)
        {
            if (container == null || player == null || people < 2) return null;

            var plan = new SharePlan { Container = container, Player = Player.m_localPlayer, People = people };
            int typesTooFew = 0;

            foreach (var group in container.GetAllItems().GroupBy(i => (i.m_shared.m_name, i.m_quality)))
            {
                int share = group.Sum(i => i.m_stack) / people;
                if (share == 0)
                {
                    typesTooFew++;
                    continue;
                }

                plan.Owed.Add(new OwedItem
                {
                    Name = group.Key.Item1,
                    Quality = group.Key.Item2,
                    DisplayName = Localize(group.Key.Item1),
                    Amount = share,
                });
            }

            Active = plan;

            if (plan.Owed.Count == 0)
            {
                Active = null;
                return $"Nothing to share: every item type has fewer than {people}";
            }

            string msg = Take(plan, player);
            if (typesTooFew > 0)
                msg += $"\n{typesTooFew} item type(s) had fewer than {people} and were left";
            return msg;
        }

        /// <summary>Takes what is still owed from the chest's unfinished plan.</summary>
        public static string Resume(Inventory container, Inventory player)
        {
            SharePlan plan = PlanFor(container);
            return plan == null ? null : Take(plan, player);
        }

        /// <summary>Short text listing what is still owed, e.g. "8 Wood, 2 Iron and 3 more".</summary>
        public static string DescribeOwed(SharePlan plan) => Describe(plan.Owed.Where(o => o.Amount > 0)
            .Select(o => (o.DisplayName, o.Amount)).ToList());

        private static string Take(SharePlan plan, Inventory player)
        {
            var missing = new List<(string, int)>();

            foreach (OwedItem owed in plan.Owed)
            {
                if (owed.Amount == 0) continue;
                bool blocked = false; // this type stopped because the player's inventory is full

                // Smallest stacks first so the chest keeps tidy full stacks.
                List<ItemDrop.ItemData> stacks = plan.Container.GetAllItems()
                    .Where(i => i.m_shared.m_name == owed.Name && i.m_quality == owed.Quality)
                    .OrderBy(i => i.m_stack)
                    .ToList();

                foreach (ItemDrop.ItemData item in stacks)
                {
                    if (owed.Amount == 0) break;

                    int wanted = Math.Min(owed.Amount, item.m_stack);
                    int fits = MaxThatFits(player, item, wanted);
                    if (fits > 0)
                    {
                        if (!MoveToPlayer(plan.Container, player, item, fits))
                        {
                            blocked = true;
                            break;
                        }
                        owed.Amount -= fits;
                    }

                    if (fits < wanted)
                    {
                        blocked = true;
                        break;
                    }
                }

                // Not blocked by a full inventory, yet still owed: the chest no longer has them.
                if (!blocked && owed.Amount > 0)
                {
                    missing.Add((owed.DisplayName, owed.Amount));
                    owed.Amount = 0;
                }
            }

            var lines = new List<string>();
            if (plan.TotalOwed == 0)
            {
                lines.Add($"Took your 1/{plan.People} share");
                Active = null;
            }
            else
            {
                lines.Add($"Inventory full. Still owed: {DescribeOwed(plan)}");
                lines.Add("Make room and press \"Resume share\"");
            }

            if (missing.Count > 0)
                lines.Add($"No longer in the chest: {Describe(missing)}");

            return string.Join("\n", lines);
        }

        /// <summary>Largest amount, up to <paramref name="wanted"/>, of this item the player can carry.</summary>
        private static int MaxThatFits(Inventory player, ItemDrop.ItemData item, int wanted)
        {
            if (player.CanAddItem(item, wanted)) return wanted;

            int lo = 0, hi = wanted - 1; // binary search for the largest amount that fits
            while (lo < hi)
            {
                int mid = (lo + hi + 1) / 2;
                if (player.CanAddItem(item, mid)) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }

        private static bool MoveToPlayer(Inventory container, Inventory player, ItemDrop.ItemData item, int amount)
        {
            ItemDrop.ItemData copy = item.Clone();
            copy.m_stack = amount;
            if (!player.AddItem(copy)) return false;
            container.RemoveItem(item, amount);
            return true;
        }

        private static string Describe(List<(string name, int amount)> items)
        {
            string shown = string.Join(", ", items.Take(MaxNamesInMessage).Select(i => $"{i.amount} {i.name}"));
            int more = items.Count - MaxNamesInMessage;
            return more > 0 ? $"{shown} and {more} more" : shown;
        }

        private static string Localize(string token) =>
            Localization.instance != null ? Localization.instance.Localize(token) : token;
    }
}
