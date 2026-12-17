using HarmonyLib;
using Setup = DSP_Mods.AutoLogisticsDroneSetup;

namespace ModsPatch
{
    // AutoLogisticsDroneSetup 1.8.1 (Thunderstore).
    // When a station or dispenser is built it takes the configured number of drones/vessels/bots from the player and
    // then SETS the idle count to what it took: any already in the building (put there by another mod or a building
    // swap) were overwritten, and those items were gone. It now takes only what is missing up to the configured
    // number and adds that to what is already there.
    public static class AutoLogisticsDroneSetupFixes
    {
        public const string Target = "gimbalhawk.dsp.autoshuttlesetup";

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        // How many to take: the mod's own clamp (below 0 or above the max means the max), minus what is already there.
        public static int Missing(int desired, int max, int present)
        {
            if (desired < 0 || desired > max) desired = max;
            return desired - present;
        }

        // __state: the idle count to add back after the mod's call, or -1 when nothing is to be taken.
        [HarmonyPrefix, HarmonyPatch(typeof(Setup), "AddDrones")]
        static bool Drones(StationComponent station, PrefabDesc desc, ref int desiredAmount, out int __state)
        {
            __state = -1;
            if (station == null || desc == null || desc.stationMaxDroneCount <= 0) return true;
            desiredAmount = Missing(desiredAmount, desc.stationMaxDroneCount, station.idleDroneCount + station.workDroneCount);
            if (desiredAmount <= 0) return false;
            __state = station.idleDroneCount;
            station.idleDroneCount = 0;
            return true;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Setup), "AddDrones")]
        static void DronesAdded(StationComponent station, int __state)
        {
            if (__state > 0) station.idleDroneCount += __state;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Setup), "AddShips")]
        static bool Ships(StationComponent station, PrefabDesc desc, ref int desiredAmount, out int __state)
        {
            __state = -1;
            if (station == null || desc == null || desc.stationMaxShipCount <= 0) return true;
            desiredAmount = Missing(desiredAmount, desc.stationMaxShipCount, station.idleShipCount + station.workShipCount);
            if (desiredAmount <= 0) return false;
            __state = station.idleShipCount;
            station.idleShipCount = 0;
            return true;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Setup), "AddShips")]
        static void ShipsAdded(StationComponent station, int __state)
        {
            if (__state > 0) station.idleShipCount += __state;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Setup), "AddBots")]
        static bool Bots(DispenserComponent dispenser, PrefabDesc desc, ref int desiredAmount, out int __state)
        {
            __state = -1;
            if (dispenser == null || desc == null || desc.dispenserMaxCourierCount <= 0) return true;
            desiredAmount = Missing(desiredAmount, desc.dispenserMaxCourierCount, dispenser.idleCourierCount + dispenser.workCourierCount);
            if (desiredAmount <= 0) return false;
            __state = dispenser.idleCourierCount;
            dispenser.idleCourierCount = 0;
            return true;
        }

        [HarmonyPostfix, HarmonyPatch(typeof(Setup), "AddBots")]
        static void BotsAdded(DispenserComponent dispenser, int __state)
        {
            if (__state > 0) dispenser.idleCourierCount += __state;
        }
    }
}
