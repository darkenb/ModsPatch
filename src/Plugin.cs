using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;

[assembly: AssemblyVersion("1.0.22.0")]
[assembly: AssemblyFileVersion("1.0.22.0")]
[assembly: AssemblyInformationalVersion("1.0.22")]

namespace ModsPatch
{
    // Fixes for other mods, applied to their original Thunderstore releases at runtime. No mod file is changed.
    // Each target mod is one module: it is patched completely or not at all, only when enabled in config and installed.
    // Game modules (guid == null) apply when enabled in config.
    [BepInPlugin(Guid, "BUG_ModsPatch", "1.0.22")]
    [BepInDependency(UXAssistFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LaserClearingFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(PlanetFinderFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(BuildToolOptFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(BuildToolOptBlueprintFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AuxilaryfunctionFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(MultifunctionFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(MoreMegaStructureFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AllPlanetInfoFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(BigInventoryFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(MassRecipePasteFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(LSTMFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ReplicatorPlusFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(RebindBuildBarFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(GenesisBookFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(BlueprintTweaksFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("dsp.common-api.CommonAPI", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency("dsp.galactic-scale.2", BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AstralInventory.Delivery, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AstralVoidTech.Astral, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AstralVoidTech.Void, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AutoSorterFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(BigMechaStorageFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(ModSaveFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(AutoLogisticsDroneSetupFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    [BepInDependency(MultiDistributorFixes.Target, BepInDependency.DependencyFlags.SoftDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "bug.dsp.modspatch";
        internal static ManualLogSource Log;

        internal static readonly Module[] Modules =
        {
            new Module("UXAssist", UXAssistFixes.Target, "1.6.5", UXAssistFixes.AlreadyFixed, typeof(UXAssistFixes)),
            new Module("LaserClearing", LaserClearingFixes.Target, "1.0.8", LaserClearingFixes.AlreadyFixed, typeof(LaserClearingFixes)),
            new Module("PlanetFinder", PlanetFinderFixes.Target, "1.3.3", PlanetFinderFixes.AlreadyFixed, typeof(PlanetFinderFixes)),
            new Module("BuildToolOpt", BuildToolOptFixes.Target, "1.2.0", BuildToolOptFixes.AlreadyFixed, typeof(BuildToolOptFixes)),
            new Module("BuildToolOptBlueprintSwap", BuildToolOptBlueprintFixes.Target, "1.2.0", BuildToolOptBlueprintFixes.AlreadyFixed, typeof(BuildToolOptBlueprintFixes)),
            new Module("Auxilaryfunction", AuxilaryfunctionFixes.Target, "3.1.2", AuxilaryfunctionFixes.AlreadyFixed, typeof(AuxilaryfunctionFixes)),
            new Module("Multifunction", MultifunctionFixes.Target, "4.0.10", MultifunctionFixes.AlreadyFixed, typeof(MultifunctionFixes)),
            new Module("MoreMegaStructure", MoreMegaStructureFixes.Target, "2.0.4", MoreMegaStructureFixes.AlreadyFixed, typeof(MoreMegaStructureFixes)),
            new Module("AllPlanetInfo", AllPlanetInfoFixes.Target, "1.1.14", AllPlanetInfoFixes.AlreadyFixed, typeof(AllPlanetInfoFixes)),
            new Module("BigInventory", BigInventoryFixes.Target, "1.0.8", BigInventoryFixes.AlreadyFixed, typeof(BigInventoryFixes), active => BigInventory.ScreenLimits.Active = active),
            new Module("MassRecipePaste", MassRecipePasteFixes.Target, "1.1.3", MassRecipePasteFixes.AlreadyFixed, typeof(MassRecipePasteFixes)),
            new Module("LSTM", LSTMFixes.Target, "0.9.6", LSTMFixes.AlreadyFixed, typeof(LSTMFixes)),
            new Module("ReplicatorPlus", ReplicatorPlusFixes.Target, "0.0.3", ReplicatorPlusFixes.AlreadyFixed, typeof(ReplicatorPlusFixes), active => ReplicatorPlusFixes.ModuleActive = active),
            new Module("RebindBuildBar", RebindBuildBarFixes.Target, "1.0.7", RebindBuildBarFixes.AlreadyFixed, typeof(RebindBuildBarFixes)),
            new Module("GenesisBook", GenesisBookFixes.Target, "3.2.3", GenesisBookFixes.AlreadyFixed, typeof(GenesisBookFixes)),
            new Module("BlueprintTweaks", BlueprintTweaksFixes.Target, "1.6.13", BlueprintTweaksFixes.AlreadyFixed, typeof(BlueprintTweaksFixes)),
            new Module("UnlimitedPlanetaryShield", null, null, UnlimitedPlanetaryShield.AlreadyFixed, typeof(UnlimitedPlanetaryShield)),
            new Module("ThrowAllItems", null, null, ThrowAllItems.AlreadyFixed, typeof(ThrowAllItems)),
            new Module("StorageSnapshotSize", null, null, StorageSnapshotSize.AlreadyFixed, typeof(StorageSnapshotSize)),
            new Module("AstralVoidTech", AstralVoidTech.Void, "3.4.26", AstralVoidTech.AlreadyFixed, typeof(AstralVoidTech)),
            new Module("AutoSorter", AutoSorterFixes.Target, "1.2.12", AutoSorterFixes.AlreadyFixed, typeof(AutoSorterFixes)),
            new Module("BigMechaStorage", BigMechaStorageFixes.Target, "1.0.6", BigMechaStorageFixes.AlreadyFixed, typeof(BigMechaStorageFixes)),
            new Module("ModSave", ModSaveFixes.Target, "1.2.2", ModSaveFixes.AlreadyFixed, typeof(ModSaveFixes)),
            new Module("AutoLogisticsDroneSetup", AutoLogisticsDroneSetupFixes.Target, "1.8.1", AutoLogisticsDroneSetupFixes.AlreadyFixed, typeof(AutoLogisticsDroneSetupFixes)),
            new Module("MultiDistributor", MultiDistributorFixes.Target, "0.0.3", MultiDistributorFixes.AlreadyFixed, typeof(MultiDistributorFixes)),
        };

        void Awake()
        {
            Log = Logger;
            bool prevSave = Config.SaveOnConfigSet;
            Config.SaveOnConfigSet = false;
            try
            {
                ReplicatorPlusFixes.MultiRecipeChain = Config.Bind("ReplicatorPlus", "MultiRecipeChain", true,
                    "Queue across multiple alternative chain recipes and leftover byproducts in a single click (MAX and amount buttons).");
                if (Config.Bind("Modules", "AstralInventory", true, "Keep DeliverySlotsTweaks player stack sizes with Astral.").Value)
                    AstralInventory.Attach();
                if (Config.Bind("Modules", "AstralForceRare", true, "Read Astral's GalacticScale ForceRare setting without a HarmonyX warning on every read.").Value)
                    AstralForceRare.Attach();
                foreach (var module in Modules)
                {
                    var enabled = Config.Bind("Modules", module.Name, true, "Enable " + module.Name + " module (restart required).");
                    if (!enabled.Value) { Log.LogInfo(module.Name + " disabled in config"); continue; }
                    module.Apply();
                    if (module.Active && module.Name == "Multifunction") AstralForge.Attach();
                }
            }
            finally
            {
                Config.SaveOnConfigSet = prevSave;
                Config.Save();
            }
        }

        void OnDestroy()
        {
            AstralInventory.Detach();
            AstralForceRare.Detach();
            AstralForge.Detach();
            foreach (var module in Modules) module.Unpatch();
        }
    }

    internal sealed class Module
    {
        internal readonly string Name;
        readonly string guid, version;
        readonly Func<bool> alreadyFixed;
        readonly Type patches;
        readonly Action<bool> onActiveChanged;
        Harmony harmony;
        internal bool Active;

        internal Module(string name, string guid, string version, Func<bool> alreadyFixed, Type patches, Action<bool> onActiveChanged = null)
        {
            Name = name; this.guid = guid; this.version = version; this.alreadyFixed = alreadyFixed; this.patches = patches; this.onActiveChanged = onActiveChanged;
        }

        internal void Apply()
        {
            string installed = null;
            if (guid != null)
            {
                if (!Chainloader.PluginInfos.TryGetValue(guid, out var info)) return;
                installed = info.Metadata.Version.ToString();
            }
            string label = installed != null ? Name + " " + installed : Name;
            if (version != null && installed != null && installed != version)
                Plugin.Log.LogWarning(label + ": patches were verified for " + version + "; attempting to apply");
            Harmony instance = null;
            try
            {
                if (alreadyFixed())
                {
                    Plugin.Log.LogInfo(label + " already contains these fixes, nothing patched");
                    return;
                }
                instance = new Harmony(Plugin.Guid + "." + Name);
                instance.PatchAll(patches);
                harmony = instance;
                Active = true;
                onActiveChanged?.Invoke(true);
                Plugin.Log.LogInfo(label + " patched");
            }
            catch (Exception e)
            {
                // All or nothing: half of a mod's fixes could leave it inconsistent.
                string targetNote = version != null ? " (fixes written for " + version + ")" : "";
                Plugin.Log.LogError(label + " could not be patched" + targetNote + "; it is left as it is. " + e);
                onActiveChanged?.Invoke(false);
                Active = false;
                harmony = null;
                // Removing patches rebuilds the methods, which can fail as well; that must not stop the other modules.
                if (instance != null)
                {
                    try { instance.UnpatchSelf(); } catch (Exception undo) { Plugin.Log.LogError(Name + ": removing the partial patches failed: " + undo.Message); }
                }
            }
        }

        internal void Unpatch()
        {
            if (harmony == null) return;
            try { harmony.UnpatchSelf(); } catch { }
            harmony = null;
            Active = false;
            onActiveChanged?.Invoke(false);
        }
    }

    internal static class Il
    {
        // Transpiler helper: fails the whole module when a pattern is missing, instead of patching half.
        internal static void Require(bool found, string what)
        {
            if (!found) throw new InvalidOperationException("pattern not found: " + what);
        }

        internal static int Count(List<CodeInstruction> code, Func<CodeInstruction, bool> match)
        {
            int n = 0;
            foreach (var c in code) if (match(c)) n++;
            return n;
        }
    }
}
