using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ModsPatch
{
    [HarmonyPatch]
    public static class AstralVoidTech
    {
        public const string Astral = "com.jose.modjose.genesistest", Void = "com.ckcz123.DSP_Battle";

        internal static bool AlreadyFixed() =>
            !Chainloader.PluginInfos.TryGetValue(Astral, out var astral) || astral.Metadata.Version.ToString() != "1.0.0" ||
            Chainloader.PluginInfos[Void].Metadata.Version.ToString() != "3.4.26";

        // Keep every TCFV read/write on the same IDs as its registration. Astral's IDs are used
        // throughout its catalogue and must stay intact. The three IDs below stay on the main tech page.
        public static IEnumerable<MethodBase> Targets(Assembly assembly)
        {
            yield return Resolve(assembly, "BattleProtos", "AddNormalProtos");
            yield return Resolve(assembly, "DropletFleetPatchers", "OpenConfigPanelPostPatch");
            yield return Resolve(assembly, "Rank", "CatchExpTechWhenDequeue");
            yield return Resolve(assembly, "Rank", "CheckExpTechUploadHash");
            yield return Resolve(assembly, "Relic", "AddRelic");
            yield return Resolve(assembly, "UIPlanetBombing", "OnUpdate");
        }

        static MethodBase Resolve(Assembly assembly, string type, string method) =>
            AccessTools.DeclaredMethod(assembly.GetType("DSP_Battle." + type, throwOnError: true), method)
            ?? throw new MissingMethodException(type, method);

        [HarmonyTargetMethods]
        static IEnumerable<MethodBase> TargetMethods() => Targets(Chainloader.PluginInfos[Void].Instance.GetType().Assembly).ToArray();

        [HarmonyTranspiler]
        public static IEnumerable<CodeInstruction> Remap(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
        {
            int replaced = 0;
            foreach (var instruction in instructions)
            {
                if (instruction.opcode == OpCodes.Ldc_I4 && instruction.operand is int id && id >= 1997 && id <= 1999)
                {
                    instruction.operand = id - 150;
                    replaced++;
                }
                yield return instruction;
            }
            int expected = __originalMethod.Name == "AddNormalProtos" ? 3 :
                __originalMethod.Name == "CheckExpTechUploadHash" ? 6 : 1;
            Il.Require(replaced == expected, __originalMethod.Name + " technology constants: " + replaced + " of " + expected);
        }
    }
}
