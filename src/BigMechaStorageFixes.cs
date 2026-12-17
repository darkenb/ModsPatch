using HarmonyLib;
using Big = DSPBigMechaStorage.DSPBigMechaStorage;

namespace ModsPatch
{
    // DSPBigMechaStorage 1.0.6 (Thunderstore).
    // Its Mecha.Import postfix replaced the fuel chamber and warp storage the game had just loaded with new, empty
    // storages (without their Fuel/Filtered type): every load deleted the mecha's fuel and warpers. The loaded storages
    // are now kept and only grown to the mod's size; new warp slots get the game's warper filter.
    public static class BigMechaStorageFixes
    {
        public const string Target = "Appun.DSP.plugin.BigMechaStorage";
        public const int Warper = 1210, WarperFilterStack = 20;  // as Mecha.Init sets the first warp slot

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        // The target is static with a parameter named __instance, so the mecha is __0 here.
        [HarmonyPrefix, HarmonyPatch(typeof(Big), nameof(Big.Mecha_Import_Postfix))]
        static bool KeepLoadedStorage(Mecha __0)
        {
            if (__0 == null || Big.defaultSetting == null || Big.defaultSetting.Value) return false;  // default size: keep what was loaded
            Grow(__0.reactorStorage, Big.reactorStorageSize);
            var warp = __0.warpStorage;
            int old = warp?.size ?? 0;
            Grow(warp, Big.warpStorageSize);
            for (int i = old; warp != null && i < warp.size; i++) warp.SetFilterDirect(i, Warper, WarperFilterStack);
            return false;
        }

        // Only grows: StorageComponent.SetSize keeps every existing slot when the size increases.
        public static void Grow(StorageComponent storage, int size)
        {
            if (storage != null && storage.size < size) storage.SetSize(size);
        }
    }
}
