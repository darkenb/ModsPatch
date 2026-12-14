using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ModsPatch
{
    // Override only the two handcraft tier checks. The forge still checks unlocks,
    // available stock and recursion. Factories continue to use Astral's unmodified tiers.
    public static class AstralForge
    {
        static Harmony hooks;
        static Action<bool> updateChain;
        static HashSet<int> retired;
        public static bool Enabled { get; private set; }

        internal static void Attach()
        {
            if (!Chainloader.PluginInfos.TryGetValue(AstralVoidTech.Astral, out var mod) || mod.Instance == null) return;
            var h = new Harmony(Plugin.Guid + ".AstralForge");
            try
            {
                var plugin = mod.Instance.GetType();
                var tiers = plugin.Assembly.GetType("ModJoseGenesisTest.TierAccess35B", true);
                retired = (HashSet<int>)AccessTools.Field(plugin, "RetiredRecipes").GetValue(null);
                PatchGuards(h, tiers);
                h.Patch(AccessTools.DeclaredMethod(plugin, "Sync", Type.EmptyTypes),
                    prefix: new HarmonyMethod(typeof(AstralForge), nameof(BeforeSync)),
                    postfix: new HarmonyMethod(typeof(AstralForge), nameof(AfterSync)));
                hooks = h;
                Plugin.Log.LogInfo("Astral forge linked to Multifunction all handcraft");
            }
            catch (Exception e)
            {
                h.UnpatchSelf();
                Plugin.Log.LogWarning("Astral handcraft override unavailable: " + e);
            }
        }

        public static void PatchGuards(Harmony harmony, Type tiers)
        {
            var result = typeof(bool).MakeByRefType();
            harmony.Patch(AccessTools.DeclaredMethod(tiers, "BeforeHand", new[] { typeof(int), result }),
                prefix: new HarmonyMethod(typeof(AstralForge), nameof(Direct)));
            harmony.Patch(AccessTools.DeclaredMethod(tiers, "BeforeHandNested", new[] { typeof(RecipeProto), result }),
                prefix: new HarmonyMethod(typeof(AstralForge), nameof(Nested)));
        }

        static bool Direct(int __0, ref bool __result)
        {
            if (!Enabled || __0 <= 0 || retired.Contains(__0)) return true;
            __result = true; // Astral's prefix should let the original game method run.
            return false;
        }

        static bool Nested(RecipeProto __0, ref bool __result) =>
            __0 == null || Direct(__0.ID, ref __result);

        internal static void ApplyMode(bool allHandcraft)
        {
            if (hooks == null) return;
            if (updateChain == null && Chainloader.PluginInfos.TryGetValue("bug.dsp.basicmodpack", out var pack) && pack.Instance != null)
            {
                var api = pack.Instance.GetType().Assembly.GetType("BasicModPack.AstralHandcraft");
                var set = api?.GetMethod("SetAllHandcraft", new[] { typeof(bool) });
                if (set != null) updateChain = (Action<bool>)Delegate.CreateDelegate(typeof(Action<bool>), set);
            }
            Enabled = allHandcraft;
            updateChain?.Invoke(Enabled);
        }

        // Astral performs a second catalog pass after the game-begin event. Restore only
        // recipes actually enabled before that pass, preserving other mods' exclusions.
        static void BeforeSync(out List<RecipeProto> __state)
        {
            __state = null;
            if (!Enabled || LDB.recipes?.dataArray == null) return;
            __state = new List<RecipeProto>();
            foreach (var r in LDB.recipes.dataArray)
                if (r != null && r.Handcraft && !retired.Contains(r.ID)) __state.Add(r);
        }

        static void AfterSync(List<RecipeProto> __state)
        {
            if (!Enabled || __state == null) return;
            try
            {
                int restored = 0;
                foreach (var r in __state)
                {
                    if (r.Handcraft || retired.Contains(r.ID) || LDB.recipes.Select(r.ID) != r) continue;
                    r.Handcraft = true;
                    restored++;
                }
                if (restored == 0) return;
                updateChain?.Invoke(true);
                MultifunctionFixes.RebuildHandcraftCache();
                Plugin.Log.LogInfo("Astral sync: restored " + restored + " handcraft recipes");
            }
            catch (Exception e) { Plugin.Log.LogWarning("Astral handcraft refresh: " + e); }
        }

        internal static void Detach()
        {
            if (hooks == null) return;
            Enabled = false;
            updateChain = null;
            hooks.UnpatchSelf();
            hooks = null;
        }
    }
}
