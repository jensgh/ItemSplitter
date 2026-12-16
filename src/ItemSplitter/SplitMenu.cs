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
            bool toHand = Plugin.TakeToHand.Value;
            int previous = Value;

            _title.text = $"{Localize(item.m_shared.m_name)} x{item.m_stack}";
            _mode.gameObject.SetActive(true);
            _modeLabel.text = toHand ? "Mode: take 1/N to hand" : "Mode: split into stacks";
            _okLabel.text = toHand ? "Take" : "Split";
            _cancelLabel.text = "Cancel";
            _stillValid = () => inventory.ContainsItem(item) && SplitLogic.CanSplit(item);
            _onCancel = Close;
            _onMode = () =>
            {
                Plugin.TakeToHand.Value = !Plugin.TakeToHand.Value;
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
                    ? $"Take 1/{n}: {item.m_stack / n} to your hand"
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

        /// <summary>Picks up 1/N of the stack on the cursor, like Valheim's own split.</summary>
        private static void TakeToHand(Inventory inventory, ItemDrop.ItemData item, int n)
        {
            var gui = InventoryGui.instance;
            int amount = item.m_stack / n;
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
            _title.text = "Take 1/N of this chest";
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
            _title = copy.m_splitIconName;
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

            _okLabel = _ok.GetComponentInChildren<TMP_Text>(true);
            _cancelLabel = _cancel.GetComponentInChildren<TMP_Text>(true);
            _modeLabel = _mode.GetComponentInChildren<TMP_Text>(true);
            return true;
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
