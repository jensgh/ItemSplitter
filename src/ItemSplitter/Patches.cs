using HarmonyLib;

namespace ItemSplitter
{
    // Valheim handles inventory clicks on mouse-down: InventoryGrid.OnRightDown / OnLeftDown
    // (both private). Names are strings because the old reference package used in CI does not
    // have these methods.

    [HarmonyPatch(typeof(InventoryGrid), "OnRightDown")]
    internal static class InventoryGrid_OnRightDown_Patch
    {
        private static bool Prefix(InventoryGrid __instance, UIInputHandler element)
        {
            if (!Plugin.Enabled.Value) return true;

            // While the menu is open, the grid ignores clicks.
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

    [HarmonyPatch(typeof(InventoryGrid), "OnLeftDown")]
    internal static class InventoryGrid_OnLeftDown_Patch
    {
        private static bool Prefix() => !Plugin.Menu.IsOpen;
    }
}
