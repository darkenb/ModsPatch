using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace ModsPatch
{
    // Always-active game feature.
    // Removes the 80-building cap on Planetary Shield Generators (click build and blueprint paste) and updates the
    // placement counter to "{0} / ∞". Because the game's PlanetATField compute and display shaders declare fixed
    // 80-entry uniform arrays (_GeneratorMatrix[80]), when more than 80 generators exist on a planet this module also
    // selects up to 80 powered, spatially spread-out representatives for PlanetATField.UpdateGeneratorMatrix (cached
    // until generators are added, removed, or toggle power) so every region stays covered and GalacticScale's reach
    // postfix continues to apply cleanly.
    public static class UnlimitedPlanetaryShield
    {
        public static bool AlreadyFixed() => false;

        sealed class SelectionCache
        {
            public readonly int[] SelectedIds = new int[PlanetATField.MAX_GENERATOR_COUNT];
            public readonly List<int> PoweredScratch = new List<int>();
            public readonly List<int> StrongScratch = new List<int>();
            public bool[] ChosenScratch = new bool[0];
            public float[] MinDistScratch = new float[0];
            public int SelectedCount;
            public int ValidCount;
            public int PoweredCount;
            public int Cursor;
            public uint Signature;
            public bool Valid;
        }

        static readonly ConditionalWeakTable<PlanetATField, SelectionCache> Caches = new ConditionalWeakTable<PlanetATField, SelectionCache>();

        static bool IsFieldGeneratorLimitCheck(List<CodeInstruction> code, int i, FieldInfo conditionField)
        {
            if (!code[i].LoadsConstant(PlanetATField.MAX_GENERATOR_COUNT)) return false;
            if (i + 1 >= code.Count) return false;
            OpCode br = code[i + 1].opcode;
            if (br != OpCodes.Blt && br != OpCodes.Blt_S) return false;
            int end = Math.Min(code.Count - 2, i + 5);
            for (int j = i + 2; j <= end; j++)
            {
                if (code[j].LoadsConstant((int)EBuildCondition.ExceededMaximum) && code[j + 1].StoresField(conditionField))
                    return true;
            }
            return false;
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(BuildTool_Click), nameof(BuildTool_Click.CheckBuildConditions))]
        static IEnumerable<CodeInstruction> ClickCheckBuildConditions(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            FieldInfo conditionField = AccessTools.Field(typeof(BuildPreview), nameof(BuildPreview.condition));
            int limitCount = 0, labelCount = 0;
            for (int i = 0; i < code.Count; i++)
            {
                if (IsFieldGeneratorLimitCheck(code, i, conditionField))
                {
                    code[i].opcode = OpCodes.Ldc_I4;
                    code[i].operand = int.MaxValue;
                    limitCount++;
                }
                else if (code[i].opcode == OpCodes.Ldstr && Equals(code[i].operand, "{0} / 80"))
                {
                    code[i].operand = "{0} / ∞";
                    labelCount++;
                }
            }
            Il.Require(limitCount == 1, "BuildTool_Click.CheckBuildConditions field generator limit (" + limitCount + ")");
            Il.Require(labelCount == 1, "BuildTool_Click.CheckBuildConditions field generator counter (" + labelCount + ")");
            return code;
        }

        [HarmonyTranspiler, HarmonyPatch(typeof(BuildTool_BlueprintPaste), nameof(BuildTool_BlueprintPaste.CheckBuildConditions))]
        static IEnumerable<CodeInstruction> BlueprintPasteCheckBuildConditions(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            FieldInfo conditionField = AccessTools.Field(typeof(BuildPreview), nameof(BuildPreview.condition));
            int limitCount = 0;
            for (int i = 0; i < code.Count; i++)
            {
                if (IsFieldGeneratorLimitCheck(code, i, conditionField))
                {
                    code[i].opcode = OpCodes.Ldc_I4;
                    code[i].operand = int.MaxValue;
                    limitCount++;
                }
            }
            Il.Require(limitCount == 1, "BuildTool_BlueprintPaste.CheckBuildConditions field generator limit (" + limitCount + ")");
            return code;
        }

        // Selects up to output.Length generator pool IDs from buffer[1..cursor-1], prioritizing powered generators
        // (holder.w > 0) and using deterministic farthest-point sampling when more than output.Length are powered.
        // Output IDs are sorted ascending for stable index-by-index comparison in CheckChangesForRecalculatePhysics.
        public static int SelectRepresentativeIds(FieldGeneratorComponent[] buffer, int cursor, int[] output) =>
            SelectRepresentativeIds(buffer, cursor, output, null);

        static int SelectRepresentativeIds(FieldGeneratorComponent[] buffer, int cursor, int[] output, SelectionCache scratch)
        {
            if (buffer == null || output == null || output.Length == 0) return 0;
            int limit = Math.Min(cursor, buffer.Length);
            int maxOut = output.Length;
            var powered = scratch != null ? scratch.PoweredScratch : new List<int>();
            powered.Clear();
            float maxW = 0f;
            for (int i = 1; i < limit; i++)
            {
                if (buffer[i].id == i && buffer[i].holder.w > 0f)
                {
                    powered.Add(i);
                    if (buffer[i].holder.w > maxW) maxW = buffer[i].holder.w;
                }
            }
            if (powered.Count == 0)
            {
                int n = 0;
                for (int i = 1; i < limit && n < maxOut; i++)
                {
                    if (buffer[i].id == i) output[n++] = i;
                }
                return n;
            }
            if (powered.Count <= maxOut)
            {
                for (int i = 0; i < powered.Count; i++) output[i] = powered[i];
                return powered.Count;
            }
            // Prefer substantially charged generators (>= 50% of strongest) when at least maxOut exist,
            // so a newly placed 0.001-charge generator cannot evict a fully charged generator and open a shield hole.
            List<int> candidates = powered;
            float strongThreshold = maxW * 0.5f;
            var strong = scratch != null ? scratch.StrongScratch : new List<int>();
            strong.Clear();
            for (int i = 0; i < powered.Count; i++)
                if (buffer[powered[i]].holder.w >= strongThreshold) strong.Add(powered[i]);
            if (strong.Count >= maxOut) candidates = strong;

            int candCount = candidates.Count;
            bool[] chosen;
            float[] minDistSq;
            if (scratch != null)
            {
                if (scratch.ChosenScratch.Length < candCount) scratch.ChosenScratch = new bool[candCount];
                if (scratch.MinDistScratch.Length < candCount) scratch.MinDistScratch = new float[candCount];
                chosen = scratch.ChosenScratch;
                minDistSq = scratch.MinDistScratch;
                Array.Clear(chosen, 0, candCount);
            }
            else
            {
                chosen = new bool[candCount];
                minDistSq = new float[candCount];
            }
            for (int i = 0; i < candCount; i++) minDistSq[i] = float.MaxValue;

            int pick = 0;
            for (int k = 0; k < maxOut; k++)
            {
                chosen[pick] = true;
                int pickedId = candidates[pick];
                output[k] = pickedId;
                if (k == maxOut - 1) break;

                Vector4 p = buffer[pickedId].holder;
                int nextPick = -1;
                float bestDist = -1f;
                for (int j = 0; j < candCount; j++)
                {
                    if (chosen[j]) continue;
                    Vector4 q = buffer[candidates[j]].holder;
                    float dx = q.x - p.x;
                    float dy = q.y - p.y;
                    float dz = q.z - p.z;
                    float d2 = dx * dx + dy * dy + dz * dz;
                    if (d2 < minDistSq[j]) minDistSq[j] = d2;
                    if (minDistSq[j] > bestDist)
                    {
                        bestDist = minDistSq[j];
                        nextPick = j;
                    }
                }
                if (nextPick < 0)
                {
                    Array.Sort(output, 0, k + 1);
                    return k + 1;
                }
                pick = nextPick;
            }
            Array.Sort(output, 0, maxOut);
            return maxOut;
        }

        [HarmonyPrefix, HarmonyPatch(typeof(PlanetATField), nameof(PlanetATField.UpdateGeneratorMatrix))]
        static bool UpdateGeneratorMatrix(PlanetATField __instance)
        {
            var fieldGenerators = __instance?.defense?.fieldGenerators;
            if (fieldGenerators == null || fieldGenerators.count <= PlanetATField.MAX_GENERATOR_COUNT) return true;

            const int max = PlanetATField.MAX_GENERATOR_COUNT;
            __instance.generatorCount = 0;
            if (__instance.generatorMatrix == null || __instance.generatorMatrix.Length < max) __instance.generatorMatrix = new Vector4[max];
            if (__instance.generatorMatrixPresent == null || __instance.generatorMatrixPresent.Length < max) __instance.generatorMatrixPresent = new Vector4[max];
            Array.Clear(__instance.generatorMatrix, 0, max);

            FieldGeneratorComponent[] buffer = fieldGenerators.buffer;
            int cursor = fieldGenerators.cursor;
            if (buffer == null) return false;
            int limit = Math.Min(cursor, buffer.Length);

            float maxW = 0f;
            for (int i = 1; i < limit; i++)
                if (buffer[i].id == i && buffer[i].holder.w > maxW) maxW = buffer[i].holder.w;
            float strongThreshold = maxW * 0.5f;

            int validCount = 0, poweredCount = 0;
            uint sig = 2166136261u;
            unchecked
            {
                for (int i = 1; i < limit; i++)
                {
                    if (buffer[i].id != i) continue;
                    validCount++;
                    Vector4 h = buffer[i].holder;
                    bool powered = h.w > 0f;
                    bool strong = powered && h.w >= strongThreshold;
                    if (powered) poweredCount++;
                    sig = (sig ^ (uint)((i << 2) | (powered ? 1 : 0) | (strong ? 2 : 0))) * 16777619u;
                    sig = (sig ^ (uint)(int)(h.x * 16f)) * 16777619u;
                    sig = (sig ^ (uint)(int)(h.y * 16f)) * 16777619u;
                    sig = (sig ^ (uint)(int)(h.z * 16f)) * 16777619u;
                }
            }

            SelectionCache cache = Caches.GetOrCreateValue(__instance);
            if (!cache.Valid || cache.ValidCount != validCount || cache.PoweredCount != poweredCount || cache.Cursor != cursor || cache.Signature != sig)
            {
                cache.SelectedCount = SelectRepresentativeIds(buffer, limit, cache.SelectedIds, cache);
                cache.ValidCount = validCount;
                cache.PoweredCount = poweredCount;
                cache.Cursor = cursor;
                cache.Signature = sig;
                cache.Valid = true;
            }

            int outCount = 0;
            for (int k = 0; k < cache.SelectedCount; k++)
            {
                int id = cache.SelectedIds[k];
                if (id > 0 && id < limit && buffer[id].id == id)
                {
                    __instance.generatorMatrix[outCount++] = buffer[id].holder;
                }
            }
            __instance.generatorCount = outCount;
            return false;
        }
    }
}
