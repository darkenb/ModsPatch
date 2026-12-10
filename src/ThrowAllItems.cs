using System;
using HarmonyLib;

namespace ModsPatch
{
    // Always-active game fix.
    // TrashSystem.AddTrash drops at most 500 stacks of the item's StackSize and silently deletes the rest. With bigger
    // inventory stacks (DeliverySlotsTweaks StackMultiplier, BigInventory, ...) one slot can hold far more, so Delete on
    // a hand-held slot lost most of it. Large throws are split into 500-stack calls so everything lands as trash.
    public static class ThrowAllItems
    {
        public static bool AlreadyFixed() => false;

        const int MaxStacksPerCall = 500;  // the game's own loop limit in AddTrash
        static bool splitting;

        // Proficiency points of a part, in proportion; the last part takes the remainder so none is lost.
        public static int PartInc(int inc, int part, int count) => part >= count ? inc : (int)((long)inc * part / count);

        // Delete on a hand stack: drop one full throw (500 stacks) and put the rest back in the inventory, instead of
        // splitting millions into tens of thousands of trash objects. Whatever does not fit goes through AddTrash below.
        [HarmonyPrefix, HarmonyPatch(typeof(Player), nameof(Player.ThrowHandItems))]
        static bool ThrowHandPart(Player __instance)
        {
            int itemId = __instance.inhandItemId, count = __instance.inhandItemCount, inc = __instance.inhandItemInc;
            var proto = itemId > 0 && count > 0 ? LDB.items?.Select(itemId) : null;
            if (proto == null || proto.StackSize <= 0 || count <= (long)MaxStacksPerCall * proto.StackSize) return true;
            int part = MaxStacksPerCall * proto.StackSize;
            int partInc = PartInc(inc, part, count);
            VFAudio.Create("knock-0", null, __instance.position, true, 3, -1, -1L);
            __instance.controller.gameData.trashSystem.AddTrash(itemId, part, partInc, 0);
            __instance.SetHandItemId_Unsafe(0);
            __instance.SetHandItemCount_Unsafe(0);
            __instance.SetHandItemInc_Unsafe(0);
            __instance.TryAddItemToPackage(itemId, count - part, inc - partInc, true);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(TrashSystem), nameof(TrashSystem.AddTrash))]
        static bool SplitLargeThrow(TrashSystem __instance, int itemId, int count, int inc, int objId, int life)
        {
            if (splitting) return true;
            var proto = LDB.items?.Select(itemId);
            if (proto == null || proto.StackSize <= 0) return true;
            long cap = (long)MaxStacksPerCall * proto.StackSize;
            if (count <= cap) return true;
            splitting = true;
            try
            {
                while (count > 0)
                {
                    int part = (int)Math.Min(count, cap);
                    int partInc = PartInc(inc, part, count);
                    __instance.AddTrash(itemId, part, partInc, objId, life);
                    count -= part;
                    inc -= partInc;
                }
            }
            finally { splitting = false; }
            return false;
        }
    }
}
