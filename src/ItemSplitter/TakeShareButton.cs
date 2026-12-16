using System;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSplitter
{
    /// <summary>
    /// Adds a "Take 1/N" button just below the chest panel by copying the game's "Take all" button.
    /// It reads "Resume share" while the open chest has an unfinished share.
    /// </summary>
    [HarmonyPatch(typeof(InventoryGui), "Awake")]
    internal static class TakeShareButton
    {
        private const string ButtonName = "ItemSplitter_TakeShare";
        private const string LabelTake = "Take 1/N";
        private const string LabelResume = "Resume share";
        private const float GapBelowPanel = 6f;

        private static Button _button;
        private static TMP_Text _labelText;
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
            Button takeAll = gui.m_takeAllButton;
            RectTransform panel = gui.m_container;
            if (takeAll == null || panel == null)
            {
                Plugin.LogWarning("Take all button or chest panel not found; Take 1/N button disabled");
                return;
            }

            GameObject clone = UnityEngine.Object.Instantiate(takeAll.gameObject, panel);
            clone.name = ButtonName;

            // Drop localization (would overwrite our label) and gamepad bindings
            // (pressing the gamepad's "take all" button would also trigger the copy).
            foreach (Component c in clone.GetComponentsInChildren<Component>(true))
            {
                if (c == null) continue;
                string typeName = c.GetType().Name;
                if (typeName == "Localize" || typeName == "UIGamePad")
                    UnityEngine.Object.DestroyImmediate(c);
            }

            // Place it under the panel's bottom edge, lined up with Take all's left edge.
            var src = (RectTransform)takeAll.transform;
            var corners = new Vector3[4];
            src.GetWorldCorners(corners);
            float left = panel.InverseTransformPoint(corners[0]).x - panel.rect.xMin;

            var rt = (RectTransform)clone.transform;
            rt.anchorMin = rt.anchorMax = Vector2.zero;
            rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = src.rect.size;
            rt.anchoredPosition = new Vector2(left, -GapBelowPanel) + Plugin.TakeShareButtonNudge.Value;

            _button = clone.GetComponent<Button>();
            _button.onClick = new Button.ButtonClickedEvent(); // drop Take all's own listener
            _button.onClick.AddListener(OnClick);
            _labelText = clone.GetComponentInChildren<TMP_Text>(true);
            if (_labelText == null)
            {
                // Without a label we can change, the copy would read "Take all" but do Take 1/N.
                Plugin.LogWarning("Take all button has no TextMeshPro label; Take 1/N button disabled");
                UnityEngine.Object.Destroy(clone);
                _button = null;
                return;
            }
            _label = null;
            RefreshLabel();
        }

        /// <summary>Shows "Resume share" while the open chest has an unfinished share.</summary>
        internal static void RefreshLabel()
        {
            if (_button == null || _labelText == null) return;

            var gui = InventoryGui.instance;
            Container container = gui != null ? gui.m_currentContainer : null;
            string label = ShareLogic.PlanFor(container) != null ? LabelResume : LabelTake;
            if (label == _label) return;

            _label = label;
            _labelText.text = label;
        }

        private static void OnClick()
        {
            var gui = InventoryGui.instance;
            if (gui == null || gui.m_currentContainer == null || Player.m_localPlayer == null) return;

            Plugin.Menu.OpenTakeShare(gui.m_currentContainer, Player.m_localPlayer.GetInventory());
        }
    }
}
