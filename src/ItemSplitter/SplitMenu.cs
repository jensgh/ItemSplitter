using System;
using UnityEngine;

namespace ItemSplitter
{
    /// <summary>
    /// Small IMGUI popup that asks for a number (2..max). Used both for splitting a stack
    /// and for taking a 1/N share of a chest.
    /// </summary>
    internal class SplitMenu : MonoBehaviour
    {
        private const int WindowId = 0x57117;
        private const float BaseWidth = 280f;
        private const int ButtonsPerRow = 5;

        private string _title;
        private Func<string> _header;
        private Func<int> _max;
        private Func<int, string> _preview;
        private Action<int> _onPick;
        private Func<bool> _stillValid;
        private Func<string> _extraLabel;
        private Action _onExtra;

        private Rect _rect;
        private string _customText = "";
        private bool _focusText;
        private int _openedFrame;

        public bool IsOpen { get; private set; }

        /// <summary>Opens the picker to split <paramref name="item"/> into several stacks.</summary>
        public void OpenSplit(Inventory inventory, ItemDrop.ItemData item)
        {
            Open(
                title: "Split stack",
                header: () => $"{Localize(item.m_shared.m_name)} x{item.m_stack}\nSplit into how many stacks?",
                max: () => SplitLogic.MaxStacks(inventory, item),
                preview: n => SplitLogic.Preview(item.m_stack, n),
                onPick: n =>
                {
                    int made = SplitLogic.Split(inventory, item, n);
                    if (made < n) ShowMessage($"Only room for {made} stacks");
                },
                stillValid: () => inventory.ContainsItem(item) && SplitLogic.CanSplit(item));
        }

        /// <summary>Opens the picker to take 1/N of everything in the open chest.</summary>
        /// <summary>
        /// Opens the picker to take 1/N of everything in the open chest. If this chest has an
        /// unfinished share, the picker also offers to resume it.
        /// </summary>
        public void OpenTakeShare(Inventory container, Inventory player)
        {
            Open(
                title: "Take a share",
                header: () => "Take 1/N of everything in this chest.\nHow many people are sharing?",
                max: () => 99,
                preview: n => $"You take 1/{n} of each item type (rounded down)",
                onPick: n => ShowMessage(ShareLogic.StartShare(container, player, n)),
                stillValid: () => InventoryGui.instance != null && InventoryGui.instance.m_currentContainer != null
                                  && InventoryGui.instance.m_currentContainer.GetInventory() == container,
                extraLabel: () =>
                {
                    var plan = ShareLogic.PlanFor(container);
                    return plan == null ? null : $"Resume share: {ShareLogic.DescribeOwed(plan)}";
                },
                onExtra: () => ShowMessage(ShareLogic.Resume(container, player)));
        }

        private void Open(string title, Func<string> header, Func<int> max, Func<int, string> preview,
            Action<int> onPick, Func<bool> stillValid, Func<string> extraLabel = null, Action onExtra = null)
        {
            _extraLabel = extraLabel;
            _onExtra = onExtra;
            _title = title;
            _header = header;
            _max = max;
            _preview = preview;
            _onPick = onPick;
            _stillValid = stillValid;
            _customText = "";
            _focusText = true;
            IsOpen = true;
            _openedFrame = Time.frameCount;

            float scale = Scale();
            Vector3 mouse = BepInEx.UnityInput.Current.mousePosition;
            _rect = new Rect(mouse.x / scale + 12f, (Screen.height - mouse.y) / scale, BaseWidth, 0f);
        }

        public void Close()
        {
            IsOpen = false;
            _onPick = null;
            _stillValid = null;
            _extraLabel = null;
            _onExtra = null;
        }

        private void Update()
        {
            if (!IsOpen) return;

            if (!InventoryGui.IsVisible()
                || !_stillValid()
                || BepInEx.UnityInput.Current.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }

        private void OnGUI()
        {
            if (!IsOpen) return;

            float scale = Scale();
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            // Close when clicking outside the window. Ignore the click that opened the menu,
            // which can reach OnGUI in the same or the next frame.
            Event e = Event.current;
            if (e.type == EventType.MouseDown && Time.frameCount > _openedFrame + 1
                && !_rect.Contains(e.mousePosition))
            {
                Close();
                e.Use();
                return;
            }

            _rect = GUILayout.Window(WindowId, _rect, DrawWindow, _title, GUILayout.Width(BaseWidth));
            _rect = ClampToScreen(_rect, scale);
        }

        private void DrawWindow(int id)
        {
            if (!IsOpen) return;

            int max = _max();
            // Optional action shown above the number buttons (e.g. "Resume share").
            string extra = _extraLabel?.Invoke();
            bool extraClicked = !string.IsNullOrEmpty(extra) && GUILayout.Button(extra);

            GUILayout.Label(_header());

            if (max < 2)
            {
                GUILayout.Label("No free slots to split into.");
                if (GUILayout.Button("Close")) Close();
                else if (extraClicked) { var act = _onExtra; Close(); act?.Invoke(); }
                return;
            }

            int chosen = 0;

            int quickMax = Mathf.Min(max, Plugin.MaxQuickButtons.Value);
            for (int start = 2; start <= quickMax; start += ButtonsPerRow)
            {
                GUILayout.BeginHorizontal();
                for (int k = start; k < start + ButtonsPerRow && k <= quickMax; k++)
                {
                    if (GUILayout.Button(new GUIContent(k.ToString(), _preview(k))))
                        chosen = k;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            GUILayout.Label($"Custom (2-{max}):", GUILayout.ExpandWidth(false));
            GUI.SetNextControlName("ItemSplitterCustom");
            _customText = GUILayout.TextField(_customText, 4, GUILayout.Width(50f));
            bool enter = Event.current.type == EventType.KeyDown
                         && (Event.current.keyCode == KeyCode.Return || Event.current.keyCode == KeyCode.KeypadEnter);
            bool valid = int.TryParse(_customText, out int custom) && custom >= 2 && custom <= max;
            GUI.enabled = valid;
            if (GUILayout.Button("OK") || (enter && valid))
                chosen = custom;
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            if (_focusText)
            {
                GUI.FocusControl("ItemSplitterCustom");
                _focusText = false;
            }

            string tip = GUI.tooltip;
            if (string.IsNullOrEmpty(tip) && valid) tip = _preview(custom);
            GUILayout.Label(string.IsNullOrEmpty(tip) ? " " : tip);

            if (GUILayout.Button("Cancel")) Close();

            // Act after the layout is complete so IMGUI groups stay balanced.
            if (extraClicked)
            {
                var act = _onExtra;
                Close();
                act?.Invoke();
            }
            else if (chosen >= 2)
            {
                var pick = _onPick;
                Close();
                pick?.Invoke(chosen);
            }
        }

        private static string Localize(string token) =>
            Localization.instance != null ? Localization.instance.Localize(token) : token;

        private static void ShowMessage(string msg)
        {
            if (!string.IsNullOrEmpty(msg) && Player.m_localPlayer != null)
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
        }

        private static float Scale()
        {
            float s = Plugin.UiScale.Value;
            if (s <= 0f) s = Mathf.Max(1f, Screen.height / 1080f);
            return s;
        }

        private static Rect ClampToScreen(Rect r, float scale)
        {
            float w = Screen.width / scale, h = Screen.height / scale;
            r.x = Mathf.Clamp(r.x, 0f, Mathf.Max(0f, w - r.width));
            r.y = Mathf.Clamp(r.y, 0f, Mathf.Max(0f, h - r.height));
            return r;
        }
    }
}
