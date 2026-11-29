using System;
using CommonAPI.Systems;
using UnityEngine;

namespace ModsPatch
{
    // Shared building-swap logic for blueprint inspector component icons (used by BlueprintTweaksFixes and BuildToolOptFixes).
    // Original code filtered candidates with `proto.Upgrades?.Contains(itemId)`:
    //  1) one-way Upgrades arrays (such as GenesisBook's 2303 -> 2318 where 2318.Upgrades is empty) hid the upgrade target,
    //  2) same-footprint alternative facilities (GenesisBook's parallel assemblers, smelters, chemical plants and mega
    //     assemblers) had separate or empty Upgrades arrays, so a recipe-less template blueprint could not be swapped to
    //     another building of the same kind.
    public static class BlueprintBuildingSwap
    {
        // Same-footprint, same-slot building families whose members can replace one another in a blueprint.
        static readonly int[][] Families =
        {
            new[] { 2303, 2304, 2305, 2318 },              // assemblers (3x3, 12 inserter slots)
            new[] { 2302, 6230, 2315, 2319 },              // smelters (3x3, 12 inserter slots)
            new[] { 2309, 2317 },                          // chemical plants
            new[] { 6257, 6258, 6259, 6260, 6264, 6265 },  // GenesisBook mega assemblers (PLS footprint, 12 belt slots)
            new[] { 2106, 6229 },                          // storage tank / quantum storage tank
            new[] { 2102, 6231 },                          // storage Mk.II / quantum storage
            new[] { 2210, 6261 },                          // artificial star / O-type artificial star
        };

        public static bool SameFamily(int a, int b)
        {
            for (int i = 0; i < Families.Length; i++)
                if (Array.IndexOf(Families[i], a) >= 0 && Array.IndexOf(Families[i], b) >= 0) return true;
            return false;
        }

        public static bool CanSwap(ItemProto source, ItemProto candidate)
        {
            if (source == null || candidate == null) return false;
            if (candidate.Upgrades != null && Array.IndexOf(candidate.Upgrades, source.ID) >= 0) return true;
            if (source.Upgrades != null && Array.IndexOf(source.Upgrades, candidate.ID) >= 0) return true;
            return SameFamily(source.ID, candidate.ID);
        }

        // Mirrors vanilla equality plus GenesisBook's multi-type buildings (MegaAssemblerPatches.ContainsRecipeType).
        public static bool RecipeFits(int buildingRecipeType, int recipeType)
        {
            switch (buildingRecipeType)
            {
                case 17: // all chemical (Mega Chemical Plant 6259)
                    return recipeType == 2 || recipeType == 3 || recipeType == 16;
                case 19: // all smelting (Negentropy Smelter 2319, Mega Smelter 6258)
                    return recipeType == 1 || recipeType == 11 || recipeType == 13;
                case 18: // composite manufacturing (Skyline Assembler 6257)
                    return recipeType == 4 || recipeType == 9;
                case 12: // all manufacturing (Re-composing Assembler 2318)
                    return recipeType == 2 || recipeType == 3 || recipeType == 4 || recipeType == 5
                        || recipeType == 9 || recipeType == 10 || recipeType == 15 || recipeType == 16;
                default:
                    return buildingRecipeType == recipeType;
            }
        }

        public static Action<int> CreateAction(UIBlueprintInspector inspector)
        {
            return itemId =>
            {
                ItemProto source = LDB.items?.Select(itemId);
                UIItemPickerExtension.Popup(new Vector2(-300f, 238f), proto =>
                {
                    if (proto != null) SwapBuildings(inspector, itemId, proto);
                }, proto => CanSwap(source, proto));
            };
        }

        public static void SwapBuildings(UIBlueprintInspector inspector, int oldItemId, ItemProto newItem)
        {
            if (inspector?.blueprint?.buildings == null || newItem == null || newItem.ID == oldItemId) return;
            bool isAssembler = newItem.prefabDesc != null && newItem.prefabDesc.isAssembler;
            int buildingRecipeType = isAssembler ? (int)newItem.prefabDesc.assemblerRecipeType : 0;
            BlueprintBuilding[] buildings = inspector.blueprint.buildings;
            for (int i = 0; i < buildings.Length; i++)
            {
                BlueprintBuilding b = buildings[i];
                if (b == null || b.itemId != oldItemId) continue;
                b.itemId = (short)newItem.ID;
                b.modelIndex = (short)newItem.ModelIndex;
                if (b.recipeId > 0 && isAssembler)
                {
                    RecipeProto recipe = LDB.recipes?.Select(b.recipeId);
                    if (recipe != null && !RecipeFits(buildingRecipeType, (int)recipe.Type))
                        b.recipeId = 0;
                }
            }
            if (inspector.usage == UIBlueprintInspector.EUsage.Paste && inspector.pasteBuildTool != null)
                inspector.pasteBuildTool.ResetStates();
            inspector.Refresh(true, true, true, false);
        }
    }
}
