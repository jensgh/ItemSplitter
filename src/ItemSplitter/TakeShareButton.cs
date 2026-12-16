using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Events;

namespace ItemSplitter
{
    /// <summary>
    /// Adds a "Take 1/N" button to the chest panel by cloning the vanilla "Take all" button.
    /// UI types are touched via reflection so the mod builds without UnityEngine.UI references
    /// and survives Valheim switching between Text and TextMeshPro.
    /// </summary>
    [HarmonyPatch(typeof(InventoryGui), "Awake")]
    internal static class TakeShareButton
    {
        private const string ButtonName = "ItemSplitter_TakeShare";
        private const string LabelTake = "Take 1/N";
        private const string LabelResume = "Resume share";

        private static GameObject _button;
        private static string _label;

        private static void Postfix(InventoryGui __instance)
        {
            if (!Plugin.Enabled.Value || !Plugin.TakeShareButtonEnabled.Value) return;

            try
            {
                Create(__instance);
            }
            catch (Exception ex)
            {
                Plugin.LogWarning($"Could not add Take 1/N button: {ex}");
            }
        }

        private static void Create(InventoryGui gui)
        {
            var takeAll = AccessTools.Field(typeof(InventoryGui), "m_takeAllButton")?.GetValue(gui) as Component;
            if (takeAll == null)
            {
                Plugin.LogWarning("m_takeAllButton not found; Take 1/N button disabled");
                return;
            }

            GameObject clone = UnityEngine.Object.Instantiate(takeAll.gameObject, takeAll.transform.parent);
            clone.name = ButtonName;

            var rt = (RectTransform)clone.transform;
            var src = (RectTransform)takeAll.transform;
            Vector2 offset = Plugin.TakeShareButtonOffset.Value;
            rt.anchoredPosition = src.anchoredPosition + new Vector2(offset.x * src.rect.width, offset.y * src.rect.height);

            // Drop localization (would overwrite our label) and gamepad bindings
            // (pressing the gamepad's "take all" button would also trigger the clone).
            foreach (Component c in clone.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string typeName = c.GetType().Name;
                if (typeName == "Localize" || typeName == "UIGamePad")
                    UnityEngine.Object.DestroyImmediate(c);
            }
            _button = clone;
            _label = null;
            RefreshLabel();

            // Replace the click event (the clone carries "Take all"'s persistent listener).
            Component button = clone.GetComponent(takeAll.GetType());
            PropertyInfo onClickProp = button.GetType().GetProperty("onClick");
            object newEvent = Activator.CreateInstance(onClickProp.PropertyType);
            onClickProp.SetValue(button, newEvent, null);
            UnityAction action = OnClick;
            onClickProp.PropertyType.GetMethod("AddListener").Invoke(newEvent, new object[] { action });
        }

        /// <summary>Shows "Resume share" while the open chest has an unfinished share.</summary>
        internal static void RefreshLabel()
        {
            if (_button == null) return;

            var gui = InventoryGui.instance;
            Inventory container = gui != null && gui.m_currentContainer != null
                ? gui.m_currentContainer.GetInventory()
                : null;
            string label = ShareLogic.PlanFor(container) != null ? LabelResume : LabelTake;
            if (label == _label) return;

            _label = label;
            SetLabel(_button, label);
        }

        private static void SetLabel(GameObject go, string text)
        {
            foreach (Component c in go.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                PropertyInfo p = c.GetType().GetProperty("text", BindingFlags.Public | BindingFlags.Instance);
                if (p != null && p.PropertyType == typeof(string) && p.CanWrite)
                    p.SetValue(c, text, null);
            }
        }

        private static void OnClick()
        {
            var gui = InventoryGui.instance;
            if (gui == null || gui.m_currentContainer == null || Player.m_localPlayer == null) return;

            Plugin.Menu.OpenTakeShare(gui.m_currentContainer.GetInventory(), Player.m_localPlayer.GetInventory());
        }
    }
}
