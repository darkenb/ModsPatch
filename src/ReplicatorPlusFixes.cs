using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using DSPReplicatorPlus;
using HarmonyLib;

namespace ModsPatch
{
    // DSPReplicatorPlus 0.0.3 (Thunderstore).
    public static class ReplicatorPlusFixes
    {
        public const string Target = "Appun.DSP.plugin.DSPReplicatorPlus";
        public const int MostBatches = 99999;  // same as BUG_UIFix ReplicatorCountFix.MostBatches
        public const int MaxRounds = 64;

        internal static ConfigEntry<bool> MultiRecipeChain;
        internal static bool ModuleActive;

        public static bool MultiRecipeEnabled => MultiRecipeChain == null || MultiRecipeChain.Value;
        // Checked quietly by BUG_UIFix so displayed counts and button states stay aligned with actual queueing.
        public static bool MultiRecipeActive => ModuleActive && MultiRecipeEnabled;

        public static bool AlreadyFixed() => typeof(Main).Assembly.GetType("DSPReplicatorPlus.QueueEdit") != null;

        // "To end" amount buttons: when MultiRecipeChain is enabled, split a click across sequential AddTask rounds so
        // leftover sub-recipe byproducts and alternative chain recipes (BUG_BasicModPack) are drained in a single click.
        [HarmonyPrefix, HarmonyPatch(typeof(UI), nameof(UI.mechaForgeAddTask))]
        static bool AddTaskEnd(int __0)
        {
            if (!MultiRecipeEnabled) return true;
            var window = UIRoot.instance?.uiGame?.replicator;
            if (window?.mechaForge == null || window.selectedRecipe == null) return false;
            if (GameMain.sandboxToolsEnabled && window.isInstantItem) return true;
            AddMultiRound(window.mechaForge, window.selectedRecipe.ID, __0);
            return false;
        }

        // "To head" empties the queue and adds the new recipe, but the forge's surplus cache still holds what the old
        // tasks will make later. The new head was planned on those items, which only reach tasks after their maker:
        // the head waited for them forever and the queue stopped. The cache is cleared first, so only the inventory counts.
        [HarmonyPrefix, HarmonyPatch(typeof(UI), nameof(UI.mechaForgeAddTaskHead))]
        static bool AddTaskHead(int count)
        {
            var window = UIRoot.instance?.uiGame?.replicator;
            if (window?.mechaForge == null || window.selectedRecipe == null) return false;
            if (GameMain.sandboxToolsEnabled && window.isInstantItem) return true;
            return AddAtHead(window.mechaForge, window.selectedRecipe.ID, count);
        }

        // MAX added the game's ">999" as 1000 batches, a number never shown; it now adds the real most (up to MostBatches),
        // across all alternative chain recipes and leftover byproducts when MultiRecipeChain is enabled.
        [HarmonyPrefix, HarmonyPatch(typeof(UI), nameof(UI.onClickEndMax))]
        static bool EndMax() => AddMost(false);
        [HarmonyPrefix, HarmonyPatch(typeof(UI), nameof(UI.onClickHeadMax))]
        static bool HeadMax() => AddMost(true);

        static bool AddMost(bool atHead)
        {
            var window = UIRoot.instance?.uiGame?.replicator;
            if (window == null || window.selectedRecipe == null || window.mechaForge == null) return false;
            if (GameMain.sandboxToolsEnabled && window.isInstantItem) return true;
            int recipeId = window.selectedRecipe.ID;
            if (MultiRecipeEnabled)
            {
                if (atHead) AddAtHead(window.mechaForge, recipeId, MostBatches);
                else AddMultiRound(window.mechaForge, recipeId, MostBatches);
                return false;
            }
            if (atHead)
            {
                int n = PredictAtHead(window.mechaForge, recipeId, MostBatches);
                if (n > 0) UI.mechaForgeAddTaskHead(n);
            }
            else
            {
                int n = PredictRound(window.mechaForge, recipeId, MostBatches);
                if (n > 0) UI.mechaForgeAddTask(n);
            }
            return false;
        }

        public static int SafeBatchCap(RecipeProto recipe, int limit)
        {
            if (limit <= 0) return 0;
            int cap = Math.Min(limit, MostBatches);
            if (recipe == null) return cap;
            if (recipe.ItemCounts != null)
                for (int i = 0; i < recipe.ItemCounts.Length; i++)
                    if (recipe.ItemCounts[i] > 0) cap = Math.Min(cap, int.MaxValue / recipe.ItemCounts[i]);
            if (recipe.ResultCounts != null)
                for (int i = 0; i < recipe.ResultCounts.Length; i++)
                    if (recipe.ResultCounts[i] > 0) cap = Math.Min(cap, int.MaxValue / recipe.ResultCounts[i]);
            return cap;
        }

        public static int PlanRounds(int requested, Func<int, int> predictNext, Func<int, bool> commit, int maxRounds = MaxRounds)
        {
            if (requested <= 0 || predictNext == null || commit == null || maxRounds <= 0) return 0;
            int added = 0;
            int remaining = Math.Min(requested, MostBatches);
            for (int round = 0; round < maxRounds && remaining > 0; round++)
            {
                int n = Math.Min(predictNext(remaining), remaining);
                if (n <= 0) break;
                if (!commit(n)) break;
                added += n;
                remaining -= n;
            }
            return added;
        }

        static int PredictRound(MechaForge forge, int recipeId, int remaining)
        {
            if (forge == null || remaining <= 0) return 0;
            int stepCap = SafeBatchCap(LDB.recipes?.Select(recipeId), remaining);
            if (stepCap <= 0) return 0;
            if (stepCap == 1) return forge.TryAddTask(recipeId, 1) ? 1 : 0;
            return Math.Min(forge.PredictTaskCount(recipeId, stepCap - 1), stepCap);
        }

        public static int AddMultiRound(MechaForge forge, int recipeId, int requested)
        {
            if (forge == null || requested <= 0) return 0;
            int want = Math.Min(requested, MostBatches);
            if (!MultiRecipeEnabled)
                return forge.AddTask(recipeId, want) != null ? want : 0;
            var marks = forge.bottleneckItems != null ? new HashSet<int>(forge.bottleneckItems) : null;
            int added = 0;
            try
            {
                added = PlanRounds(
                    want,
                    rem => PredictRound(forge, recipeId, rem),
                    n =>
                    {
                        if (forge.AddTask(recipeId, n) == null) return false;
                        forge.CalculateExtra();
                        return true;
                    });
            }
            finally
            {
                if (added > 0 && marks != null)
                {
                    forge.bottleneckItems.Clear();
                    forge.bottleneckItems.UnionWith(marks);
                }
            }
            return added;
        }

        public static int PredictAtHead(MechaForge forge, int recipeId, int cap)
        {
            if (forge == null || cap <= 0) return 0;
            if (forge.tasks.Count == 0) return PredictRound(forge, recipeId, cap);
            var previous = new List<ForgeTask>(forge.tasks);
            forge.tasks.Clear();
            try
            {
                forge.CalculateExtra();
                return PredictRound(forge, recipeId, cap);
            }
            finally
            {
                forge.tasks.Clear();
                forge.tasks.AddRange(previous);
                forge.CalculateExtra();
            }
        }

        public static bool AddAtHead(MechaForge forge, int recipeId, int count)
        {
            if (forge == null || count <= 0) return false;
            if (forge.tasks.Count == 0) { AddMultiRound(forge, recipeId, count); return false; }
            var previous = new List<ForgeTask>(forge.tasks);
            forge.tasks.Clear();
            try
            {
                forge.CalculateExtra();
                AddMultiRound(forge, recipeId, count);
            }
            finally
            {
                int shift = forge.tasks.Count;
                if (shift > 0)
                    foreach (ForgeTask task in previous)
                        if (task.parentTaskIndex >= 0) task.parentTaskIndex += shift;
                forge.tasks.AddRange(previous);
                forge.CalculateExtra();  // the cache again covers the whole queue, for the next addition
            }
            return false;
        }
    }
}
