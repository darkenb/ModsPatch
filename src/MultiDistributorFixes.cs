using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using Distributor = DSPMultiDistributor.Main;

namespace ModsPatch
{
    // DSPMultiDistributor 0.0.3 (Thunderstore). A distributor with no main filter pairs with every distributor whose filter
    // matches one of its slot filters.
    // - Closing a distributor window refreshed the local planet's factory, which is null in the star map: NullReferenceException.
    //   Now the window's own planet is refreshed.
    // - Every refresh added its pairs again, so the same pair was listed many times.
    // - The game's own rematch (OnRematchPairs) only knows main filters, so it dropped these pairs and recalled their bots
    //   whenever a partner distributor was built, removed or changed. Its three filter checks now also accept slot filters.
    // - Soil pile (1099) is never paired by the game; slot filters with it are skipped.
    // BUG_DeliveryItemChain hooks FiltersMatch here to keep chain trips paired.
    public static class MultiDistributorFixes
    {
        public const string Target = "Appun.DSP.plugin.MultiDistributor";
        const int SoilPile = 1099;

        public static bool AlreadyFixed() => false;  // no release with these fixes exists

        public static bool FiltersMatch(DispenserComponent left, DispenserComponent right)
        {
            if (left.filter > 0 && left.filter == right.filter) return true;
            var open = left.filter == 0 ? left : right.filter == 0 ? right : null;
            int item = left.filter > 0 ? left.filter : right.filter;
            if (open?.storage == null || item <= 0 || item == SoilPile) return false;
            for (int i = 0; i < open.storage.size; i++)
                if (open.storage.grids[i].filter == item) return true;
            return false;
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(DispenserComponent), nameof(DispenserComponent.OnRematchPairs))]
        static IEnumerable<CodeInstruction> RematchBySlotFilters(IEnumerable<CodeInstruction> instructions)
        {
            var list = new List<CodeInstruction>(instructions);
            var mode = AccessTools.Field(typeof(DispenserComponent), nameof(DispenserComponent.storageMode));
            var filter = AccessTools.Field(typeof(DispenserComponent), nameof(DispenserComponent.filter));
            int found = 0;
            // ldarg.0 storageMode ... storageMode ... filter ... filter ... filter beq: replace the filter compare with FiltersMatch(this, other)
            for (int i = 0; i + 16 < list.Count; i++)
            {
                if (list[i].opcode != OpCodes.Ldarg_0 || !list[i + 1].LoadsField(mode) || !list[i + 5].LoadsField(mode)
                    || !list[i + 9].LoadsField(filter) || !list[i + 13].LoadsField(filter) || !list[i + 15].LoadsField(filter)
                    || list[i + 16].opcode != OpCodes.Beq) continue;
                list[i + 9].opcode = list[i + 4].opcode;  // load the partner again
                list[i + 9].operand = list[i + 4].operand;
                list[i + 10].opcode = OpCodes.Call;
                list[i + 10].operand = AccessTools.Method(typeof(MultiDistributorFixes), nameof(FiltersMatch));
                list[i + 11].opcode = OpCodes.Brtrue;
                list[i + 11].operand = list[i + 16].operand;
                for (int j = 12; j <= 16; j++) { list[i + j].opcode = OpCodes.Nop; list[i + j].operand = null; }
                found++;
            }
            if (found != 3) throw new InvalidOperationException("game dispenser rematch filter checks changed: " + found);
            return list;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Distributor), nameof(Distributor.UIDispenserWindow_OnClose_Prefix2))]
        static bool WindowClosed(UIDispenserWindow __0)
        {
            __0.transport?.RefreshDispenserTraffic(0);
            return false;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(Distributor), nameof(Distributor.PlanetTransport_RefreshDispenserTraffic_Postfix))]
        static bool Refreshed(PlanetTransport __0, int keyId)
        {
            Refresh(__0, keyId);
            return false;
        }

        static void Refresh(PlanetTransport transport, int keyId)
        {
            if (GameMain.history == null || transport.dispenserPool == null) return;
            var pool = transport.dispenserPool;
            for (int i = 1; i < transport.dispenserCursor; i++)
            {
                var d = pool[i];
                if (d == null || d.storage == null || d.id != i || d.filter != 0) continue;
                bool supplies = d.storageMode == EStorageDeliveryMode.Supply;
                if (supplies || d.storageMode == EStorageDeliveryMode.Demand)
                    for (int s = 0; s < d.storage.size; s++)
                    {
                        int item = d.storage.grids[s].filter;
                        if (item <= 0 || item == SoilPile) continue;
                        for (int k = 1; k < transport.dispenserCursor; k++)
                        {
                            var other = pool[k];
                            if (other == null || other.id != k || other.filter != item
                                || other.storageMode != (supplies ? EStorageDeliveryMode.Demand : EStorageDeliveryMode.Supply)) continue;
                            int supply = supplies ? i : k, demand = supplies ? k : i;
                            AddPairIfMissing(d, supply, demand);
                            AddPairIfMissing(other, supply, demand);
                        }
                    }
                d.OnRematchPairs(transport.factory, pool, keyId, GameMain.history.logisticCourierCarries);
            }
        }

        public static void AddPairIfMissing(DispenserComponent d, int supply, int demand)
        {
            for (int i = 0; i < d.pairCount; i++)
            {
                var p = d.pairs[i];
                if (p.supplyId == supply && p.supplyIndex == 0 && p.demandId == demand && p.demandIndex == 0) return;
            }
            d.AddPair(supply, 0, demand, 0);
        }
    }
}
