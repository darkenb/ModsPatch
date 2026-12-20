# Changelog

## 1.0.23

- LaserClearing skips beams blocked by the planet, stops on disable and retires abandoned mining beams after loading.

## 1.0.22

- New DSPMultiDistributor 0.0.3 module: closing a distributor window in the star map no longer throws a NullReferenceException; each pair is added once instead of on every refresh; the game's own rematch now also accepts slot filters, so these pairs are no longer dropped and their bots recalled when a partner distributor is built, removed or changed. Soil pile is never paired. BUG_DeliveryItemChain 1.0.6 hooks this check for chain items.

## 1.0.21

- New DSPAutoSorter 1.2.12 module: opening the mecha window (C) no longer throws a NullReferenceException. The fuel chamber sort still runs.
- New DSPBigMechaStorage 1.0.6 module: loading a save no longer replaces the mecha's fuel chamber and warp storage with empty ones. The loaded items are kept and the storage is only grown.
- New DSP Mod Save 1.2.2 module: mod save data is written to a temporary file and swapped in when complete. A failed save keeps the previous `.moddsv` instead of cutting it short.
- New AutoLogisticsDroneSetup 1.8.1 module: a new station or dispenser only takes the drones, vessels and bots it is missing; ones already in it are kept.

## 1.0.20

- New StorageSnapshotSize module: no more "Index was outside the bounds of the array" from `UIStorageGrid.TakeSnapshot` when the inventory has grown, for example at the start of a new game.
- Astral: read Galactic Scale's ForceRare setting without a HarmonyX "Could not find field" warning on every read.

## 1.0.19

- Bind the inventory limits after DeliverySlotsTweaks initializes its settings in Start. Merge the final partial stack after a series of full base-size fragments.

## 1.0.18

- Keep DeliverySlotsTweaks stack limits in the player inventory with Astral. Recombine full base-size fragments on load without changing filters, quantities or proliferator points.

## 1.0.17

- Apply Multifunction all handcraft to active Astral recipes and their intermediates, including after Astral synchronizes a loaded save. Keep factory tiers and research requirements intact.

## 1.0.16

- When Astral is present, keep retired recipes and factory-only tiers out of the Multifunction handcraft cache.

## 1.0.15

- Give They Come From Void 3.4.26 separate research IDs when used with Astral 1.0.0, so both catalogs load and the technology tree opens.

## 1.0.14

- New game module **ThrowAllItems** (always on, toggle under `[Modules]`): the game drops at most 500 stacks per throw and silently deletes the rest. With bigger inventory stacks (for example DeliverySlotsTweaks `StackMultiplier`) Delete on a held slot could delete millions of items. Delete now drops one full throw (500 stacks) and puts the rest back in the inventory; other large throws are split so nothing is lost.

## 1.0.13

- **Multifunction**: updated verified target to `4.0.10` (upstream now also raises the station storage limit in the control panel, `UIControlPanelStationStorage.GetAdditionStorage`; the rest is a recompile; all 5 runtime patches remain valid and unchanged).

## 1.0.12

- **PlanetFinder**: updated verified target to `1.3.3` (upstream changed mined vein counting to scan `minerPool`, split bottom result counts into columns, and replaced the Pin label with a pushpin icon; all 7 runtime patches remain valid and unchanged).

## 1.0.11

- **Multifunction**: updated verified target to `4.0.9` (upstream fixed the 4-argument `PlanetReformAll(..., reformTool.keepVeges)` call; all 5 runtime patches remain valid and unchanged).
- **DSPReplicatorPlus**: added `[ReplicatorPlus] MultiRecipeChain` config option (`true` by default). Single clicks on `MAX` and amount buttons (`1, 5, 10, 50, 100, 500`, both `to end` and `to head`) now queue across up to 64 sequential `MechaForge.AddTask` rounds (refreshing `extraItems` after each round), draining alternative chain recipes (`BUG_BasicModPack`) and sub-recipe byproducts in one click while keeping head tasks independent of existing trailing queue leftovers and guarding direct input/output `int` multiplication overflow.

## 1.0.10

- Fixed **DSPAllPlanetInfo** patch parameter binding (`__state` shadowed Harmony's reserved parameter name on a static target instead of binding to the target's `ref int __state` / `int __state` parameter).
- Added per-module `[Modules]` config toggles (all default `true`, including `UnlimitedPlanetaryShield`), `OnDestroy()` cleanup, `alreadyFixed()` exception guarding, version-mismatch warning logs, and soft dependencies on `CommonAPI`, `BuildToolOpt.CAPIcompat`, and `GalacticScale`.
- Split **BuildToolOpt**'s CommonAPI blueprint swapper into its own `BuildToolOptBlueprintSwap` module so missing `CommonAPI` no longer skips core station-replace fixes; clamped replaced station energy to `energyMax` and added null/bounds checks.
- **Auxilaryfunction**: capped station warper auto-fill to `warperMaxCount` (and stellar stations only), skipped orbital/vein collectors in `AddDroneShipToStation`, and added null/bounds checks on inventory, dispenser, miner, and power-consumer pools.
- **DSPReplicatorPlus**: guarded null recipe/forge states, simulated "to head" `MAX` cleanly in `try/finally` without leaving queue/surplus dirtied on errors.
- **BlueprintTweaks / BuildToolOpt swapper**: gated GenesisBook building families and recipe types on GenesisBook being loaded, cached per-inspector click delegates to fix listener leaks, cleared recipes when swapping to non-assemblers, and checked `short.MaxValue` bounds.
- **DSPBigInventory / Multifunction**: set `ScreenLimits.Active` only after patching succeeds, respected `defaultSetting` on save load/new game, capped growth when `DSPBigInventory` is absent, checked `itemId != 0` on shrink, and eliminated legacy `AccessTools.TypeByName` warning logs.
- **LSTM**: restored default item icon when an item is missing and kept the station reset button visible (`#gid`) for removed stations.
- **MoreMegaStructure**: rejected negative `factoryIndex` and cached proxy `PlanetFactory` instances with zero per-tick reflection/allocation.
- **RebindBuildBar**: tracked press category alongside slot index and checked child bar active state.
- **UnlimitedPlanetaryShield**: reused selection scratch buffers and prioritized strongly charged generators (`>= 50%` of max charge) when at least 80 exist so barely ramping distant generators cannot evict fully charged ones.

## 1.0.9

- Updated for UXAssist 1.6.5 and Auxilaryfunction 3.1.2. The fixes are unchanged; the new versions do not touch the code they patch.

## 1.0.8

- New: **Unlimited Planetary Shield** (always active). Removes the 80-building per-planet maximum count limit on Planetary Shield Generators for both manual placement and blueprint paste, and changes the placement cursor counter from `{count} / 80` to `{count} / ∞`. When more than 80 generators are built on a planet, `PlanetATField.UpdateGeneratorMatrix` selects up to 80 powered, spatially spread-out representatives (cached until generators change) so shield coverage and rendering stay within the shader's 80-slot uniform array while remaining compatible with GalacticScale's shield reach scaling.

## 1.0.7

- New: **GenesisBook 3.2.3** fix. Re-composing Assemblers (`2318`) and Negentropy Smelters (`2319`) can now be downgraded with the game's downgrade tool (single and area cursor, entities and prebuilds) back to the tier-1 specialized facility matching their current recipe (`2303`/`2304`/`2305` or `2302`/`6230`/`2315`, or the base facility when no recipe is set). A `2318` running a recipe from a different-footprint building (Chemical, Refine, Particle, Research) is left untouched.
- New: **BlueprintTweaks 1.6.13** fix (and the matching picker in **BuildToolOpt 1.2.0** when used without BlueprintTweaks). Clicking a building icon in the blueprint inspector now accepts symmetric upgrade links and same-footprint building families (assemblers, smelters, chemical plants, GenesisBook mega assemblers, storage tanks, Mk.II/quantum storages, artificial stars), so recipe-less template blueprints can swap freely between alternative facilities; compatible recipes are kept and incompatible recipes are cleared cleanly.

## 1.0.6

- Auto replenish, distributor item from depot and control panel copy/paste moved to [BUG_BasicModPack](https://thunderstore.io/c/dyson-sphere-program/p/BUG/BasicModPack/) 1.2.0: they are new features, not fixes, so this mod only applies fixes again. Switch them on or off in the BasicModPack panel (Ctrl+Shift+B); the `[Game]` section of `bug.dsp.modspatch.cfg` is no longer read.

## 1.0.5

- New: auto replenish (the arrow button on drone, ship and bot slots) is on for every logistics station and distributor: new, copied and loaded. Only the planet you are on is filled, one building after another. Switch: `[Game] AutoReplenishOn`.
- New: a copied distributor placed on a depot that holds items picks its item from the depot instead of keeping the copied one. Switch: `[Game] DistributorItemFromDepot`.
- New: copy/paste button on control panel rows of stations, distributors and advanced mining machines: copies settings, item slots and filters onto other buildings of the same type, one by one; right click on any of these buttons cancels the copy. Switch: `[Game] ControlPanelCopyPaste`.
- UXAssist fixes now target 1.6.4 (the code they fix is unchanged, so the same fixes still apply).

## 1.0.4

- New: Rebind Build Bar 1.0.7 fix. Rotating the camera with the middle mouse button no longer empties the build bar slot under the cursor; a slot is cleared only by a middle click on it.
- MoreMegaStructure fixes now target 2.0.4 (its statistics code is unchanged, so the same fixes still apply).

## 1.0.3

- New: DSPReplicatorPlus 0.0.3 fix. Adding a recipe "to head" no longer counts on items the tasks behind it will make later; the new head used to wait for them forever and the queue stopped.
- DSPReplicatorPlus: MAX adds the real most, up to 99999 batches, the number BUG_UIFix shows above the craft button; it added 1000 when the game showed ">999".

## 1.0.2

- New: LSTM 0.9.6 fixes (traffic log station filters, removed or rebuilt stations, missing star/planet/item names).
- README: explains what happens on other versions of the fixed mods.
- The "already fixed?" checks no longer write "Could not find" warnings to the log.
- MoreMegaStructure fixes now target 2.0.3 (its statistics code is unchanged, so the same fixes still apply).

## 1.0.1

README links to the other BUG mods point to the BUG team on Thunderstore.

## 1.0.0

First release: fixes for UXAssist 1.6.3, LaserClearing 1.0.8, PlanetFinder 1.3.2, BuildToolOpt 1.2.0, Auxilaryfunction 3.1.1, Multifunction 4.0.8, MoreMegaStructure 2.0.2, DSPAllPlanetInfo 1.1.14, DSPBigInventory 1.0.8 and MassRecipePaste 1.1.3. Each fix applies only when its mod is installed.
