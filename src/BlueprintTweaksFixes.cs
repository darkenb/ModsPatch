using System;
using BlueprintTweaks;
using HarmonyLib;

namespace ModsPatch
{
    // BlueprintTweaks 1.6.13 (Thunderstore).
    // Clicking a building icon in the blueprint inspector only offered items whose own Upgrades array listed the
    // clicked building. With GenesisBook's specialized facilities and one-way upgrade arrays, template blueprints
    // could not swap between same-kind buildings (or even upgrade 2303/2302 to 2318/2319).
    public static class BlueprintTweaksFixes
    {
        public const string Target = "org.kremnev8.plugin.BlueprintTweaks";

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        [HarmonyPrefix, HarmonyPatch(typeof(UIBlueprintComponentItemPatch), nameof(UIBlueprintComponentItemPatch.GetAction))]
        static bool GetAction(UIBlueprintInspector inspector, ref Action<int> __result)
        {
            __result = BlueprintBuildingSwap.CreateAction(inspector);
            return false;
        }
    }
}
