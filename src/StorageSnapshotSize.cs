using System;
using HarmonyLib;

namespace ModsPatch
{
    // Always-active game fix.
    // UIStorageGrid.TakeSnapshot walks storage.size but reads snapshot[], which keeps the size the storage had when it
    // was taken. When a storage grows without the window rearranging it (new game, inventory upgrades), opening or
    // transferring throws IndexOutOfRangeException. The arrays are grown (or shrunk) to the storage size first.
    public static class StorageSnapshotSize
    {
        public static bool AlreadyFixed() => false;

        [HarmonyPrefix, HarmonyPatch(typeof(UIStorageGrid), "TakeSnapshot")]
        static void Fit(StorageComponent ___storage, ref StorageComponent.GRID[] ___snapshot, ref StorageComponent.GRID[] ___ignoreGridList)
        {
            if (___storage?.grids == null) return;
            Fit(ref ___snapshot, ___storage.size);
            Fit(ref ___ignoreGridList, ___storage.size);
        }

        public static void Fit<T>(ref T[] array, int size)
        {
            if (array != null && array.Length != size) Array.Resize(ref array, size);
        }
    }
}
