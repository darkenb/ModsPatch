using System;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace ModsPatch
{
    // Astral treats stacks above the base catalog limit as legacy overflow.
    // DeliverySlotsTweaks deliberately raises that limit only for player storage.
    public static class AstralInventory
    {
        public const string Delivery = "starfi5h.plugin.DeliverySlotsTweaks";
        static ConfigEntry<int> fixedSize, multiplier;
        static Harmony hooks;

        internal static void Attach()
        {
            if (!Chainloader.PluginInfos.TryGetValue(AstralVoidTech.Astral, out var astral) ||
                !Chainloader.PluginInfos.TryGetValue(Delivery, out var delivery)) return;
            var h = new Harmony(Plugin.Guid + ".AstralInventory");
            try
            {
                BindDelivery(h, delivery.Instance.GetType());
                Install(h, astral.Instance.GetType().Assembly);
                hooks = h;
            }
            catch (Exception e)
            {
                h.UnpatchSelf();
                Plugin.Log.LogWarning("Astral inventory compatibility skipped: " + e);
            }
        }

        // BepInEx orders Awake, but DeliverySlotsTweaks binds these entries in Start.
        // Hook its actual completion and also support an already initialized plugin.
        static FieldInfo sizeField, factorField;
        public static void BindDelivery(Harmony h, Type type)
        {
            sizeField = type.GetField("PlayerPackageStackSize");
            factorField = type.GetField("PlayerPackageStackMultiplier");
            if (sizeField?.FieldType != typeof(ConfigEntry<int>) || factorField?.FieldType != typeof(ConfigEntry<int>))
                throw new MissingFieldException("DeliverySlotsTweaks player stack settings");
            h.Patch(AccessTools.DeclaredMethod(type, "InitConfig"),
                postfix: new HarmonyMethod(typeof(AstralInventory), nameof(ReadSettings)));
            ReadSettings();
        }

        static void ReadSettings()
        {
            fixedSize = (ConfigEntry<int>)sizeField.GetValue(null);
            multiplier = (ConfigEntry<int>)factorField.GetValue(null);
            if (fixedSize != null && multiplier != null)
                Plugin.Log?.LogInfo($"Astral inventory: DeliverySlotsTweaks size={fixedSize.Value}, multiplier={multiplier.Value}");
        }

        public static void Install(Harmony h, Assembly astral)
        {
            var limits = astral.GetType("ModJoseGenesisTest.SafeStackLimits43", true);
            var stacks = astral.GetType("ModJoseGenesisTest.StackSizes16", true);
            h.Patch(AccessTools.Method(limits, "Capacity"), prefix: new HarmonyMethod(typeof(AstralInventory), nameof(Capacity)));
            h.Patch(AccessTools.Method(limits, "Changed"), prefix: new HarmonyMethod(typeof(AstralInventory), nameof(Changed)));
            h.Patch(AccessTools.Method(stacks, "RefreshStorage"), postfix: new HarmonyMethod(typeof(AstralInventory), nameof(Refresh)));
            h.Patch(AccessTools.Method(typeof(Player), "Import"), postfix: new HarmonyMethod(typeof(AstralInventory), nameof(Loaded)) { priority = Priority.Last });
        }

        static bool Active(StorageComponent s) => s != null && s.isPlayerInventory && s.grids != null &&
            fixedSize != null && multiplier != null && (fixedSize.Value > 0 || multiplier.Value > 0);

        static bool Changed(StorageComponent __0) => !Active(__0);

        static bool Capacity(StorageComponent __0, int __1, ref int __result)
        {
            if (!Active(__0)) return true;
            var cell = __0.grids[__1];
            int id = cell.itemId > 0 ? cell.itemId : cell.filter;
            if (id <= 0) return true;
            __result = Limit(id, cell.count, cell.stackSize, StorageComponent.itemStackCount, fixedSize.Value, multiplier.Value);
            return false;
        }

        static int Limit(int id, int count, int old, int[] sizes, int size, int factor)
        {
            if (size > 0) return Math.Max(count, size);
            if (sizes == null || id >= sizes.Length || sizes[id] <= 0 || factor <= 0) return Math.Max(count, old);
            return Math.Max(count, (int)Math.Min(int.MaxValue, (long)sizes[id] * factor));
        }

        static void Refresh(StorageComponent __0)
        {
            if (Active(__0)) Repair(__0, false);
        }

        static void Loaded(Player __instance)
        {
            if (fixedSize == null || multiplier == null) ReadSettings();
            if (Active(__instance.package)) Repair(__instance.package, true);
            else if (fixedSize == null || multiplier == null) Plugin.Log?.LogWarning("Astral inventory: settings unavailable at player import");
        }

        static void Repair(StorageComponent storage, bool merge)
        {
            int freed = Restore(storage.grids, storage.size, StorageComponent.itemStackCount, fixedSize.Value, multiplier.Value, merge);
            storage.ResetOptimizationFlags();
            storage.changed = true;
            if (merge) Plugin.Log?.LogInfo($"Astral inventory: consolidated {freed} fragmented slots out of {storage.size}");
        }

        public static int Restore(StorageComponent.GRID[] cells, int length, int[] sizes, int size, int factor, bool merge)
        {
            int freed = 0;
            var fragmented = merge ? new System.Collections.Generic.HashSet<int>() : null;
            for (int i = 0; i < Math.Min(length, cells.Length); i++)
            {
                ref var src = ref cells[i];
                int id = src.itemId > 0 ? src.itemId : src.filter;
                if (id <= 0) continue;
                src.stackSize = Limit(id, src.count, src.stackSize, sizes, size, factor);
                // A stream of base-sized fragments may end in one partial remainder.
                // Keep unrelated partial stacks, filtered slots and item ordering intact.
                if (!merge || src.filter != 0 || src.itemId <= 0 || src.count <= 0 || src.inc < 0 ||
                    sizes == null || id >= sizes.Length || src.count > sizes[id] || src.stackSize <= src.count) continue;
                if (src.count != sizes[id] && !fragmented.Contains(id)) continue;
                for (int j = 0; j < i; j++)
                {
                    ref var dst = ref cells[j];
                    if (dst.itemId != id || dst.filter != 0 || dst.count <= 0 ||
                        dst.stackSize - dst.count < src.count || dst.inc > int.MaxValue - src.inc) continue;
                    dst.count += src.count;
                    dst.inc += src.inc;
                    if (src.count == sizes[id]) fragmented.Add(id);
                    else fragmented.Remove(id);
                    src = default;
                    freed++;
                    break;
                }
            }
            return freed;
        }

        internal static void Detach() { hooks?.UnpatchSelf(); hooks = null; }
    }
}
