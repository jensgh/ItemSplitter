using UnityEngine;

namespace ItemSplitter
{
    internal static class InputHelper
    {
        /// <summary>True when every configured modifier key is held.</summary>
        public static bool ModifiersHeld()
        {
            return IsHeld(Plugin.Modifier1.Value) && IsHeld(Plugin.Modifier2.Value);
        }

        private static bool IsHeld(KeyCode key)
        {
            switch (key)
            {
                case KeyCode.None:
                    return true;
                case KeyCode.LeftControl:
                case KeyCode.RightControl:
                    return Get(KeyCode.LeftControl) || Get(KeyCode.RightControl);
                case KeyCode.LeftShift:
                case KeyCode.RightShift:
                    return Get(KeyCode.LeftShift) || Get(KeyCode.RightShift);
                case KeyCode.LeftAlt:
                case KeyCode.RightAlt:
                    return Get(KeyCode.LeftAlt) || Get(KeyCode.RightAlt);
                default:
                    return Get(key);
            }
        }

        // BepInEx's UnityInput works with both the legacy and the new Unity Input System.
        private static bool Get(KeyCode key) => BepInEx.UnityInput.Current.GetKey(key);
    }
}
