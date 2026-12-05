# Changelog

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
