using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace ItemSplitter
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    [BepInProcess("valheim.exe")]
    [BepInProcess("valheim.x86_64")]
    public class Plugin : BaseUnityPlugin
    {
        public const string PluginGuid = "jensgh.ItemSplitter";
        public const string PluginName = "ItemSplitter";
        public const string PluginVersion = "0.1.2";

        internal static Plugin Instance { get; private set; }

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<KeyCode> Modifier1;
        internal static ConfigEntry<KeyCode> Modifier2;
        internal static ConfigEntry<int> MaxQuickButtons;
        internal static ConfigEntry<float> UiScale;
        internal static ConfigEntry<bool> TakeShareButtonEnabled;
        internal static ConfigEntry<Vector2> TakeShareButtonOffset;

        internal static SplitMenu Menu { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;

            Enabled = Config.Bind("General", "Enabled", true, "Enable or disable the mod.");
            Modifier1 = Config.Bind("Controls", "Modifier1", KeyCode.LeftControl,
                "First key to hold while right-clicking an item to open the split menu. " +
                "Left/right variants count as the same key. Set to None to not require it.");
            Modifier2 = Config.Bind("Controls", "Modifier2", KeyCode.LeftShift,
                "Second key to hold while right-clicking an item. Set to None to not require it.");
            MaxQuickButtons = Config.Bind("UI", "MaxQuickButtons", 10,
                new ConfigDescription("Highest stack count shown as a quick-pick button. Larger counts can be typed in.",
                    new AcceptableValueRange<int>(2, 32)));
            UiScale = Config.Bind("UI", "Scale", 0f,
                "Scale of the split menu. 0 = automatic, based on screen height.");

            TakeShareButtonEnabled = Config.Bind("Chest", "TakeShareButton", true,
                "Add a \"Take 1/N\" button to the chest panel that takes 1/N of every item type in the chest. " +
                "Requires a restart to take effect.");
            TakeShareButtonOffset = Config.Bind("Chest", "TakeShareButtonOffset", new Vector2(0f, -1.15f),
                "Position of the Take 1/N button relative to the vanilla Take all button, " +
                "in multiples of that button's width (x) and height (y). Requires a restart.");

            Menu = gameObject.AddComponent<SplitMenu>();

            _harmony = new Harmony(PluginGuid);
            _harmony.PatchAll(typeof(Plugin).Assembly);

            Logger.LogInfo($"{PluginName} {PluginVersion} loaded");
        }

        private void Update()
        {
            TakeShareButton.RefreshLabel();
        }

        private void OnDestroy()
        {
            _harmony?.UnpatchSelf();
        }

        internal static void LogWarning(string msg) => Instance?.Logger.LogWarning(msg);
    }
}
