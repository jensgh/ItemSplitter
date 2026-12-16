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
        public const string PluginVersion = "0.1.1";

        internal static Plugin Instance { get; private set; }

        internal static ConfigEntry<bool> Enabled;
        internal static ConfigEntry<KeyCode> Modifier1;
        internal static ConfigEntry<KeyCode> Modifier2;
        internal static ConfigEntry<bool> SplitInPlace;
        internal static ConfigEntry<bool> TakeShareButtonEnabled;
        internal static ConfigEntry<Vector2> TakeShareButtonNudge;
        internal static ConfigEntry<int> MaxSharePeople;

        internal static SplitMenu Menu { get; private set; }

        private Harmony _harmony;

        private void Awake()
        {
            Instance = this;

            Enabled = Config.Bind("General", "Enabled", true, "Enable or disable the mod.");
            Modifier1 = Config.Bind("Controls", "Modifier1", KeyCode.LeftControl,
                "First key to hold while right-clicking an item to open the split dialog. " +
                "Left/right variants count as the same key. Set to None to not require it.");
            Modifier2 = Config.Bind("Controls", "Modifier2", KeyCode.LeftShift,
                "Second key to hold while right-clicking an item. Set to None to not require it.");
            SplitInPlace = Config.Bind("Split", "SplitInPlace", true,
                "The \"Split into the chest / inventory\" checkbox in the split dialog. true = split the stack " +
                "into N stacks where it is. false = pick up 1/N of the stack on the cursor. The checkbox changes this.");

            TakeShareButtonEnabled = Config.Bind("Chest", "TakeShareButton", true,
                "Add a \"Take 1/N\" button below the chest panel that takes 1/N of every item type in the chest. " +
                "Requires a restart to take effect.");
            TakeShareButtonNudge = Config.Bind("Chest", "TakeShareButtonNudge", Vector2.zero,
                "Move the Take 1/N button this many pixels (x right, y up) from its place below the chest panel. " +
                "Requires a restart.");
            MaxSharePeople = Config.Bind("Chest", "MaxSharePeople", 10,
                new ConfigDescription("Highest number of people on the Take 1/N slider.",
                    new AcceptableValueRange<int>(2, 50)));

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
