using CommonAPI.Systems;
using HarmonyLib;
using Patches = RebindBuildBar.Patches;
using UnityEngine;

namespace ModsPatch
{
    // Rebind Build Bar 1.0.7 (Thunderstore).
    // "Clear Build Bar item" fires when its key is released over a bar slot. Its default key is the middle mouse button,
    // which is also the game's camera rotate button: rotating the view and letting go with the cursor over the bar
    // emptied that slot and saved it to the config, with no message. A slot is now cleared only by a click: the key goes
    // down and up over the same slot without the mouse moving away.
    public static class RebindBuildBarFixes
    {
        public const string Target = "org.kremnev8.plugin.RebindBuildBar";

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        public const float MaxMove = 8f;  // screen pixels a click may wander; a camera drag moves far more
        static int pressSlot = -1, pressCategory = -1;
        static Vector3 pressAt;

        // The mod's Update runs the clear first and returns; skipping it for one frame only delays its reassign check.
        [HarmonyPrefix, HarmonyPatch(typeof(Patches), nameof(Patches.Update))]
        static bool Update()
        {
            UIBuildMenu menu = Patches.buildMenu;
            if (menu == null || menu.childButtons == null) return true;
            if (menu.childGroup == null || !menu.childGroup.gameObject.activeSelf || menu.currentCategory < 1 || menu.currentCategory >= 9)
            {
                pressSlot = -1;
                pressCategory = -1;
                return true;
            }
            PressKeyBind clear = CustomKeyBindSystem.GetKeyBind("ClearBuildBar");
            if (clear == null || clear.defaultBind.id < 0 || clear.defaultBind.id >= VFInput.override_keys.Length) return true;
            CombineKey key = VFInput.override_keys[clear.defaultBind.id].IsNull() ? clear.defaultBind.key : VFInput.override_keys[clear.defaultBind.id];
            if (key.GetKeyDown())
            {
                pressSlot = Hovered(menu);
                pressCategory = menu.currentCategory;
                pressAt = Input.mousePosition;
            }
            if (!clear.keyValue) return true;
            bool click = pressCategory == menu.currentCategory && IsClick(pressSlot, Hovered(menu), pressAt, Input.mousePosition);
            pressSlot = -1;
            pressCategory = -1;
            return click;
        }

        public static bool IsClick(int pressSlot, int releaseSlot, Vector3 pressAt, Vector3 releaseAt) =>
            pressSlot > 0 && pressSlot == releaseSlot && (releaseAt - pressAt).sqrMagnitude <= MaxMove * MaxMove;

        // The slot under the cursor, 1-10 as the mod counts them, or -1.
        static int Hovered(UIBuildMenu menu)
        {
            for (int i = 1; i <= 10 && i < menu.childButtons.Length; i++)
                if (menu.childButtons[i] != null && menu.childButtons[i].isPointerEnter) return i;
            return -1;
        }
    }
}
