using BepInEx.Configuration;
using HarmonyLib;
using Sorter = DSPAutoSorter.DSPAutoSorter;

namespace ModsPatch
{
    // DSPAutoSorter 1.2.12 (Thunderstore).
    // Its UIMechaWindow._OnOpen postfix looks up "panel-bg/btn-box", which the current mecha window does not have, and
    // calls .gameObject on the null result before doing anything: opening the mecha window (C) threw a
    // NullReferenceException. The object was never used; the postfix now only does its real work, the fuel chamber sort.
    public static class AutoSorterFixes
    {
        public const string Target = "Appun.DSP.plugin.AutoSorter";

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        [HarmonyPrefix, HarmonyPatch(typeof(Sorter), nameof(Sorter.UIMechaWindow_OnOpen_Postfix))]
        static bool MechaWindowOpened()
        {
            var sortFuel = (ConfigEntry<bool>)AccessTools.Field(typeof(Sorter), "enableSortInFuelChamber").GetValue(null);
            if (sortFuel != null && sortFuel.Value) GameMain.mainPlayer?.mecha?.reactorStorage?.Sort(true);
            return false;
        }
    }
}
