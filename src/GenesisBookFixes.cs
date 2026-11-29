using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace ModsPatch
{
    // GenesisBook 3.2.3 (Thunderstore).
    // GenesisBook turns vanilla assembler and smelter tiers into parallel specialized facilities (same speed, distinct
    // recipe types) that each upgrade to one universal tier-2 building (2318 Re-composing Assembler, 2319 Negentropy
    // Smelter), and leaves 2318/2319 with empty Upgrades arrays. As a result, the game's downgrade tool could not
    // select or downgrade 2318/2319 at all.
    // This module lets 2318 and 2319 be downgraded back to the specialized tier-1 facility that matches their current
    // recipe type (or the base facility when no recipe is set). A 2318 running a recipe type that does not belong to
    // 2303/2304/2305 (such as Chemical, Refine, Particle or Research) is left untouched so its footprint and recipe
    // stay valid.
    public static class GenesisBookFixes
    {
        public const string Target = "org.LoShin.GenesisBook";

        public static bool AlreadyFixed() => false;  // no release with this fix exists

        // Captured objId between BuildTool.GetItemProto(objId) and ItemProto.Upgrades.Length inside DeterminePreviews.
        static int previewObjId;

        // Maps a GenesisBook tier-2 universal facility and its current recipe type (0 = no recipe) to the matching
        // tier-1 facility of the same footprint, or 0 when the building cannot be downgraded safely.
        public static int DowngradeTarget(int protoId, int recipeType)
        {
            if (protoId == 2318)
            {
                switch (recipeType)
                {
                    case 0:
                    case 4:  // ERecipeType.Assemble -> Basic Assembler
                        return 2303;
                    case 9:  // Standard Manufacturing -> Standard Manufacturing Unit
                        return 2304;
                    case 10: // High-Precision Processing -> High-Precision Assembly Line
                        return 2305;
                    default:
                        return 0;
                }
            }
            if (protoId == 2319)
            {
                switch (recipeType)
                {
                    case 0:
                    case 1:  // ERecipeType.Smelt -> Arc Smelter
                        return 2302;
                    case 11: // Standard Smelting -> Plasma Smelter
                        return 6230;
                    case 13: // High-Temperature Smelting -> Plane Smelter
                        return 2315;
                    default:
                        return 0;
                }
            }
            return 0;
        }

        static int ObjectRecipeType(PlanetFactory factory, int objId)
        {
            if (factory == null || objId == 0) return 0;
            int recipeId = 0;
            int fallbackType = 0;
            if (objId > 0)
            {
                if (factory.entityPool == null || objId >= factory.entityPool.Length || factory.entityPool[objId].id != objId) return 0;
                int asmId = factory.entityPool[objId].assemblerId;
                if (asmId <= 0 || factory.factorySystem?.assemblerPool == null || asmId >= factory.factorySystem.assemblerPool.Length) return 0;
                ref AssemblerComponent asm = ref factory.factorySystem.assemblerPool[asmId];
                recipeId = asm.recipeId;
                fallbackType = recipeId > 0 ? (int)asm.recipeType : 0;
            }
            else
            {
                int preId = -objId;
                if (factory.prebuildPool == null || preId >= factory.prebuildPool.Length || factory.prebuildPool[preId].id != preId) return 0;
                recipeId = factory.prebuildPool[preId].recipeId;
            }
            if (recipeId <= 0) return 0;
            RecipeProto recipe = LDB.recipes?.Select(recipeId);
            return recipe != null ? (int)recipe.Type : fallbackType;
        }

        static int DowngradeTarget(PlanetFactory factory, int objId, int protoId) =>
            protoId == 2318 || protoId == 2319 ? DowngradeTarget(protoId, ObjectRecipeType(factory, objId)) : 0;

        static ItemProto CaptureItemProto(BuildTool tool, int objId)
        {
            previewObjId = objId;
            return tool.GetItemProto(objId);
        }

        static int EffectiveUpgradeLength(ItemProto item, BuildTool_Upgrade tool)
        {
            if (item == null) return 0;
            if (item.Upgrades != null && item.Upgrades.Length > 0) return item.Upgrades.Length;
            if (tool != null && tool.upgradeLevel < 0 && DowngradeTarget(tool.factory, previewObjId, item.ID) != 0) return 1;
            return 0;
        }

        static bool CanUpgrade(ItemProto item, PlayerAction_Build actionBuild, int objId, int upgrade)
        {
            if (item == null) return false;
            if (item.canUpgrade) return true;
            return upgrade < 0 && actionBuild != null && DowngradeTarget(actionBuild.factory, objId, item.ID) != 0;
        }

        static ItemProto ResolveUpgradeItem(ItemProto item, GameHistoryData history, int upgrade, PlayerAction_Build actionBuild, int objId)
        {
            if (item != null && upgrade < 0 && (item.Upgrades == null || item.Upgrades.Length == 0) && actionBuild != null)
            {
                int targetId = DowngradeTarget(actionBuild.factory, objId, item.ID);
                if (targetId != 0)
                {
                    ItemProto target = LDB.items?.Select(targetId);
                    if (target != null) return target;
                }
            }
            return item.GetUpgradeItem(history, upgrade);
        }

        // Lets BuildTool_Upgrade highlight 2318/2319 in downgrade mode (single and area cursor) without duplicating
        // preview, range or cursor-size code, so UXAssist's transpilers on this method continue to apply.
        [HarmonyTranspiler, HarmonyPatch(typeof(BuildTool_Upgrade), nameof(BuildTool_Upgrade.DeterminePreviews))]
        static IEnumerable<CodeInstruction> DeterminePreviews(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            MethodInfo getItemProto = AccessTools.Method(typeof(BuildTool), nameof(BuildTool.GetItemProto), new[] { typeof(int) });
            FieldInfo upgradesField = AccessTools.Field(typeof(ItemProto), nameof(ItemProto.Upgrades));
            MethodInfo capture = AccessTools.Method(typeof(GenesisBookFixes), nameof(CaptureItemProto));
            MethodInfo effLen = AccessTools.Method(typeof(GenesisBookFixes), nameof(EffectiveUpgradeLength));
            int captured = 0, lengths = 0;
            for (int i = 0; i < code.Count; i++)
            {
                if ((code[i].opcode == OpCodes.Call || code[i].opcode == OpCodes.Callvirt) && Equals(code[i].operand, getItemProto))
                {
                    code[i].opcode = OpCodes.Call;
                    code[i].operand = capture;
                    captured++;
                }
                else if (i + 1 < code.Count && code[i].LoadsField(upgradesField) && code[i + 1].opcode == OpCodes.Ldlen)
                {
                    // Rewrite in place so branch labels on code[i] stay intact.
                    code[i].opcode = OpCodes.Ldarg_0;
                    code[i].operand = null;
                    code[i + 1].opcode = OpCodes.Call;
                    code[i + 1].operand = effLen;
                    lengths++;
                }
            }
            Il.Require(captured == 2, "BuildTool_Upgrade.DeterminePreviews GetItemProto (" + captured + ")");
            Il.Require(lengths == 2, "BuildTool_Upgrade.DeterminePreviews Upgrades.Length (" + lengths + ")");
            return code;
        }

        // Routes downgrade of 2318/2319 through DoUpgradeObject so hand items, inventory, DeliverySlotsTweaks,
        // refunds and UpgradeFinally all run through the game's own path.
        [HarmonyTranspiler, HarmonyPatch(typeof(PlayerAction_Build), nameof(PlayerAction_Build.DoUpgradeObject))]
        static IEnumerable<CodeInstruction> DoUpgradeObject(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            MethodInfo getCanUpgrade = AccessTools.PropertyGetter(typeof(ItemProto), nameof(ItemProto.canUpgrade));
            MethodInfo getUpgradeItem = AccessTools.Method(typeof(ItemProto), nameof(ItemProto.GetUpgradeItem), new[] { typeof(GameHistoryData), typeof(int) });
            MethodInfo canUpgrade = AccessTools.Method(typeof(GenesisBookFixes), nameof(CanUpgrade));
            MethodInfo resolveUpgrade = AccessTools.Method(typeof(GenesisBookFixes), nameof(ResolveUpgradeItem));
            int canCount = 0, resolveCount = 0;
            for (int i = 0; i < code.Count; i++)
            {
                if ((code[i].opcode == OpCodes.Call || code[i].opcode == OpCodes.Callvirt) && Equals(code[i].operand, getCanUpgrade))
                {
                    var labels = new List<Label>(code[i].labels);
                    code[i].labels.Clear();
                    code[i].opcode = OpCodes.Call;
                    code[i].operand = canUpgrade;
                    var ld0 = new CodeInstruction(OpCodes.Ldarg_0);
                    ld0.labels.AddRange(labels);
                    code.InsertRange(i, new[] { ld0, new CodeInstruction(OpCodes.Ldarg_1), new CodeInstruction(OpCodes.Ldarg_3) });
                    i += 3;
                    canCount++;
                }
                else if ((code[i].opcode == OpCodes.Call || code[i].opcode == OpCodes.Callvirt) && Equals(code[i].operand, getUpgradeItem))
                {
                    var labels = new List<Label>(code[i].labels);
                    code[i].labels.Clear();
                    code[i].opcode = OpCodes.Call;
                    code[i].operand = resolveUpgrade;
                    var ld0 = new CodeInstruction(OpCodes.Ldarg_0);
                    ld0.labels.AddRange(labels);
                    code.InsertRange(i, new[] { ld0, new CodeInstruction(OpCodes.Ldarg_1) });
                    i += 2;
                    resolveCount++;
                }
            }
            Il.Require(canCount == 1, "PlayerAction_Build.DoUpgradeObject canUpgrade (" + canCount + ")");
            Il.Require(resolveCount == 1, "PlayerAction_Build.DoUpgradeObject GetUpgradeItem (" + resolveCount + ")");
            return code;
        }
    }
}
