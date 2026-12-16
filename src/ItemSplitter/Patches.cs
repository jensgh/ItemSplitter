using HarmonyLib;

namespace ItemSplitter
{
    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.OnRightClick))]
    internal static class InventoryGrid_OnRightClick_Patch
    {
        private static bool Prefix(InventoryGrid __instance, UIInputHandler element)
        {
            if (!Plugin.Enabled.Value) return true;

            // While the split menu is open, the grid ignores clicks.
            if (Plugin.Menu.IsOpen) return false;

            if (!InputHelper.ModifiersHeld()) return true;

            var gui = InventoryGui.instance;
            if (gui != null && gui.m_dragItem != null) return true;

            Inventory inventory = __instance.GetInventory();
            if (inventory == null || element == null) return true;

            Vector2i pos = __instance.GetButtonPos(element.gameObject);
            ItemDrop.ItemData item = inventory.GetItemAt(pos.x, pos.y);
            if (!SplitLogic.CanSplit(item)) return true;

            Plugin.Menu.OpenSplit(inventory, item);
            return false; // swallow the vanilla right-click (use/equip)
        }
    }

    [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.OnLeftClick))]
    internal static class InventoryGrid_OnLeftClick_Patch
    {
        private static bool Prefix() => !Plugin.Menu.IsOpen;
    }
}
