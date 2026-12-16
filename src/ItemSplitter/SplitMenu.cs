using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ItemSplitter
{
    /// <summary>
    /// The ItemSplitter dialog. It is a copy of Valheim's own split dialog (Shift+click),
    /// so it looks like the game: item icon and name, a slider, and OK / Cancel buttons.
    /// Used to split a stack, to take 1/N of a stack to the cursor, and for Take 1/N of a chest.
    /// (An earlier IMGUI version with an always-present OnGUI froze Valheim at the splash screen.)
    /// </summary>
    internal class SplitMenu : MonoBehaviour
    {
        private const float TypingTimeoutSeconds = 1.5f;

        // Cloned UI
        private GameObject _root;
        private Slider _slider;
        private TMP_Text _amount;
        private TMP_Text _title;
        private Image _icon;
        private Button _ok;
        private Button _cancel;
        private Button _mode;
        private TMP_Text _okLabel;
        private TMP_Text _cancelLabel;
        private TMP_Text _modeLabel;
        private GameObject _tick;      // shown when the checkbox is checked; null if no box could be built

        // Current use of the dialog
        private Func<int, string> _describe;
        private Action<int> _onOk;
        private Action _onCancel;
        private Action _onMode;
        private Func<bool> _stillValid;
        private bool _okEnabled;
        private int _openedFrame;

        private string _typed = "";
        private float _lastTyped;

        public bool IsOpen => _root != null && _root.activeSelf;

        // ------------------------------------------------------------------ split a stack

        /// <summary>Opens the dialog to split <paramref name="item"/> or take 1/N of it to the cursor.</summary>
        public void OpenSplit(Inventory inventory, ItemDrop.ItemData item)
        {
            if (!EnsureUi()) return;

            SetIcon(item.GetIcon());
            ShowSplitMode(inventory, item, keepValue: false);
        }

        private void ShowSplitMode(Inventory inventory, ItemDrop.ItemData item, bool keepValue)
        {
            bool inPlace = Plugin.SplitInPlace.Value;
            bool toHand = !inPlace;
            int previous = Value;
            bool isPlayerInventory = Player.m_localPlayer != null && Player.m_localPlayer.GetInventory() == inventory;

            _title.text = $"{Localize(item.m_shared.m_name)} x{item.m_stack}";
            _mode.gameObject.SetActive(true);
            SetCheckbox(inPlace, isPlayerInventory ? "Split into inventory" : "Split into the chest");
            _okLabel.text = toHand ? "Take" : "Split";
            _cancelLabel.text = "Cancel";
            _stillValid = () => inventory.ContainsItem(item) && SplitLogic.CanSplit(item);
            _onCancel = Close;
            _onMode = () =>
            {
                Plugin.SplitInPlace.Value = !Plugin.SplitInPlace.Value;
                ShowSplitMode(inventory, item, keepValue: true);
            };

            int max = toHand ? item.m_stack : SplitLogic.MaxStacks(inventory, item);
            if (max < 2)
            {
                SetSlider(0, 0, 0, visible: false);
                _describe = _ => "No free slots to split into";
                _onOk = null;
                SetOkEnabled(false);
            }
            else
            {
                SetSlider(2, max, keepValue ? previous : 2, visible: true);
                _describe = n => toHand
                    ? TakePreview(item.m_stack, n)
                    : SplitLogic.Preview(item.m_stack, n);
                _onOk = n =>
                {
                    Close();
                    if (toHand) TakeToHand(inventory, item, n);
                    else SplitStack(inventory, item, n);
                };
                SetOkEnabled(true);
            }

            Show();
        }

        private static void SplitStack(Inventory inventory, ItemDrop.ItemData item, int n)
        {
            int made = SplitLogic.Split(inventory, item, n);
            if (made < n) ShowMessage($"Only room for {made} stacks");
        }

        /// <summary>E.g. 50 and 3: "Take 1/3 (16-17): 17 to your hand".</summary>
        private static string TakePreview(int total, int n)
        {
            int[] amounts = SplitLogic.ComputeAmounts(total, n);
            int hi = amounts[0], lo = amounts[amounts.Length - 1];
            string range = hi == lo ? "" : $" ({lo}-{hi})";
            return $"Take 1/{n}{range}: {hi} to your hand";
        }

        /// <summary>
        /// Picks up 1/N of the stack on the cursor, like Valheim's own split. When it doesn't divide
        /// evenly you get the larger share, the same way Valheim's split rounds up.
        /// </summary>
        private static void TakeToHand(Inventory inventory, ItemDrop.ItemData item, int n)
        {
            var gui = InventoryGui.instance;
            int amount = SplitLogic.ComputeAmounts(item.m_stack, n)[0];
            if (gui == null || amount < 1) return;
            gui.SetupDragItem(item, inventory, amount);
        }

        // ------------------------------------------------------------------ take 1/N of a chest

        /// <summary>
        /// Opens the dialog for Take 1/N of the open chest. If this chest has an unfinished share,
        /// it first offers to resume it, with "New share" to start over instead.
        /// </summary>
        public void OpenTakeShare(Container container, Inventory player)
        {
            if (!EnsureUi()) return;

            Piece piece = container.GetComponent<Piece>();
            SetIcon(piece != null ? piece.m_icon : null);

            if (ShareLogic.PlanFor(container) != null) ShowResumeMode(container, player);
            else ShowShareMode(container, player);
        }

        private void ShowShareMode(Container container, Inventory player)
        {
            _title.text = "Take 1/N";
            _mode.gameObject.SetActive(false);
            _okLabel.text = "Take";
            _cancelLabel.text = "Cancel";
            _stillValid = () => IsCurrentContainer(container);
            _onCancel = Close;
            _onMode = null;

            SetSlider(2, Plugin.MaxSharePeople.Value, 2, visible: true);
            _describe = n => $"Your 1/{n} of each item type";
            _onOk = n =>
            {
                Close();
                ShowMessage(ShareLogic.StartShare(container, player, n));
            };
            SetOkEnabled(true);
            Show();
        }

        private void ShowResumeMode(Container container, Inventory player)
        {
            ShareLogic.SharePlan plan = ShareLogic.PlanFor(container);
            _title.text = "Resume share";
            _mode.gameObject.SetActive(false);
            _okLabel.text = "Resume";
            _cancelLabel.text = "New share";
            _stillValid = () => IsCurrentContainer(container);
            _onCancel = () => ShowShareMode(container, player);
            _onMode = null;

            SetSlider(0, 0, 0, visible: false);
            _describe = _ => $"Still owed: {ShareLogic.DescribeOwed(plan)}";
            _onOk = _ =>
            {
                Close();
                ShowMessage(ShareLogic.Resume(container, player));
            };
            SetOkEnabled(true);
            Show();
        }

        private static bool IsCurrentContainer(Container container) =>
            InventoryGui.instance != null && InventoryGui.instance.m_currentContainer == container;

        // ------------------------------------------------------------------ dialog plumbing

        public void Close()
        {
            if (_root != null) _root.SetActive(false);
            _onOk = null;
            _onCancel = null;
            _onMode = null;
            _stillValid = null;
        }

        private void Show()
        {
            _typed = "";
            _openedFrame = Time.frameCount;
            _root.transform.SetAsLastSibling();
            _root.SetActive(true);
            UpdateText();
        }

        private void SetSlider(int min, int max, int value, bool visible)
        {
            _slider.gameObject.SetActive(visible);
            if (!visible) return;
            _slider.wholeNumbers = true;
            _slider.minValue = min;
            _slider.maxValue = max;
            _slider.SetValueWithoutNotify(Mathf.Clamp(value, min, max));
        }

        private void SetOkEnabled(bool enabled)
        {
            _okEnabled = enabled;
            _ok.interactable = enabled;
        }

        private void SetCheckbox(bool on, string text)
        {
            if (_tick != null)
            {
                _tick.SetActive(on);
                _modeLabel.text = text;
            }
            else
            {
                _modeLabel.text = (on ? "[x] " : "[  ] ") + text; // fallback if no box could be built
            }
        }

        private void SetIcon(Sprite sprite)
        {
            _icon.sprite = sprite;
            _icon.enabled = sprite != null;
        }

        private int Value => _slider != null ? Mathf.RoundToInt(_slider.value) : 0;

        private void UpdateText()
        {
            if (_describe != null) _amount.text = _describe(Value);
        }

        private void Ok()
        {
            if (_okEnabled) _onOk?.Invoke(Value);
        }

        private void Cancel() => _onCancel?.Invoke();

        private void Update()
        {
            if (!IsOpen) return;

            if (!InventoryGui.IsVisible() || _stillValid == null || !_stillValid())
            {
                Close();
                return;
            }

            // Ignore keys from the frame the dialog opened in.
            if (Time.frameCount <= _openedFrame) return;

            if (ZInput.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (ZInput.GetKeyDown(KeyCode.Return) || ZInput.GetKeyDown(KeyCode.KeypadEnter)) { Ok(); return; }

            if (!_slider.gameObject.activeInHierarchy) return;

            if (ZInput.GetKeyDown(KeyCode.LeftArrow)) _slider.value = Mathf.Max(_slider.minValue, _slider.value - 1);
            if (ZInput.GetKeyDown(KeyCode.RightArrow)) _slider.value = Mathf.Min(_slider.maxValue, _slider.value + 1);

            // Type a number, like Valheim's own split dialog.
            for (int i = 0; i < 10; i++)
            {
                if (!ZInput.GetKeyDown(KeyCode.Alpha0 + i) && !ZInput.GetKeyDown(KeyCode.Keypad0 + i)) continue;

                if (Time.unscaledTime - _lastTyped > TypingTimeoutSeconds) _typed = "";
                _lastTyped = Time.unscaledTime;
                _typed += i;
                if (int.TryParse(_typed, out int n))
                    _slider.value = Mathf.Clamp(n, _slider.minValue, _slider.maxValue);
            }
        }

        /// <summary>Builds our dialog by copying Valheim's split dialog the first time it is needed.</summary>
        private bool EnsureUi()
        {
            if (_root != null) return true;

            var gui = InventoryGui.instance;
            SplitDialog source = gui != null ? gui.m_splitDialog : null;
            if (source == null)
            {
                Plugin.LogWarning("Valheim's split dialog not found; cannot show the ItemSplitter dialog");
                return false;
            }

            _root = Instantiate(source.gameObject, source.transform.parent);
            _root.name = "ItemSplitter_Dialog";
            _root.SetActive(false);

            // Take the references from the copy, then remove the game's logic from it.
            SplitDialog copy = _root.GetComponent<SplitDialog>();
            _slider = copy.m_splitSlider;
            _amount = copy.m_splitAmount;
            _title = copy.m_splitIconName; // replaced by the header below when it can be found
            _icon = copy.m_splitIcon;
            _ok = copy.m_splitOkButton;
            _cancel = copy.m_splitCancelButton;
            RectTransform panel = copy.m_panel;
            if (copy.m_panelNormalPosition != null) panel.anchoredPosition = copy.m_panelNormalPosition.anchoredPosition;
            DestroyImmediate(copy);

            foreach (Component c in _root.GetComponentsInChildren<Component>(true))
            {
                if (c != null && c.GetType().Name == "Localize") DestroyImmediate(c);
            }

            _slider.onValueChanged = new Slider.SliderEvent();
            _slider.onValueChanged.AddListener(_ => UpdateText());

            _ok.onClick = new Button.ButtonClickedEvent();
            _ok.onClick.AddListener(Ok);
            _cancel.onClick = new Button.ButtonClickedEvent();
            _cancel.onClick.AddListener(Cancel);

            // Mode toggle: a copy of the Cancel button, just under the panel.
            GameObject modeGo = Instantiate(_cancel.gameObject, panel);
            modeGo.name = "ItemSplitter_Mode";
            foreach (Component c in modeGo.GetComponentsInChildren<Component>(true))
            {
                if (c != null && c.GetType().Name == "UIGamePad") DestroyImmediate(c);
            }
            var modeRt = (RectTransform)modeGo.transform;
            var cancelRt = (RectTransform)_cancel.transform;
            modeRt.anchorMin = modeRt.anchorMax = new Vector2(0.5f, 0f);
            modeRt.pivot = new Vector2(0.5f, 1f);
            modeRt.sizeDelta = new Vector2(Mathf.Max(cancelRt.rect.width * 2f, 220f), cancelRt.rect.height);
            modeRt.anchoredPosition = new Vector2(0f, -6f);
            _mode = modeGo.GetComponent<Button>();
            _mode.onClick = new Button.ButtonClickedEvent();
            _mode.onClick.AddListener(() => _onMode?.Invoke());

            _modeLabel = _mode.GetComponentInChildren<TMP_Text>(true);
            BuildCheckbox(modeRt);

            // Use the big header ("Split stack") as our title; the item-name text is not shown in this layout.
            TMP_Text iconName = _title;
            foreach (TMP_Text t in _root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (t == _amount || t.transform.IsChildOf(_ok.transform) || t.transform.IsChildOf(_cancel.transform)
                    || t.transform.IsChildOf(modeRt) || t == iconName) continue;
                if (t.text != null && t.text.IndexOf("split", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    _title = t;
                    break;
                }
            }

            _okLabel = _ok.GetComponentInChildren<TMP_Text>(true);
            _cancelLabel = _cancel.GetComponentInChildren<TMP_Text>(true);
            return true;
        }

        /// <summary>
        /// Draws a checkbox at the left of the toggle button, using the slider's own track (the box)
        /// and handle (the tick) so it matches Valheim's style.
        /// </summary>
        private void BuildCheckbox(RectTransform button)
        {
            Image handle = _slider.handleRect != null ? _slider.handleRect.GetComponent<Image>() : null;
            Image track = null;
            foreach (Image img in _slider.GetComponentsInChildren<Image>(true))
            {
                if (img == handle || img.gameObject == _slider.gameObject) continue;
                if (_slider.handleRect != null && img.transform.IsChildOf(_slider.handleRect)) continue;
                if (_slider.fillRect != null && img.transform.IsChildOf(_slider.fillRect)) continue;
                track = img;
                break;
            }
            if (handle == null || track == null) return;

            const float size = 22f;
            Image box = NewImage("ItemSplitter_CheckBox", button, track);
            var boxRt = box.rectTransform;
            boxRt.anchorMin = boxRt.anchorMax = new Vector2(0f, 0.5f);
            boxRt.pivot = new Vector2(0f, 0.5f);
            boxRt.sizeDelta = new Vector2(size, size);
            boxRt.anchoredPosition = new Vector2(14f, 0f);

            // The tick: a solid square in the slider handle's orange, filling most of the box.
            Image tick = NewImage("ItemSplitter_CheckTick", boxRt, track);
            tick.color = new Color(0.93f, 0.58f, 0.13f, 1f);
            var tickRt = tick.rectTransform;
            tickRt.anchorMin = tickRt.anchorMax = new Vector2(0.5f, 0.5f);
            tickRt.sizeDelta = new Vector2(size - 8f, size - 8f);
            tickRt.anchoredPosition = Vector2.zero;
            _tick = tick.gameObject;

            if (_modeLabel != null) _modeLabel.margin = new Vector4(size + 12f, 0f, 0f, 0f);
        }

        private static Image NewImage(string name, Transform parent, Image like)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.sprite = like.sprite;
            img.type = like.type == Image.Type.Filled ? Image.Type.Simple : like.type;
            img.color = like.color;
            img.material = like.material;
            img.raycastTarget = false;
            return img;
        }

        private static string Localize(string token) =>
            Localization.instance != null ? Localization.instance.Localize(token) : token;

        private static void ShowMessage(string msg)
        {
            if (!string.IsNullOrEmpty(msg) && Player.m_localPlayer != null)
                Player.m_localPlayer.Message(MessageHud.MessageType.Center, msg);
        }
    }
}
