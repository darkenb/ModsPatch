# BUG_ModsPatch

Fixes for other mods, applied while the game runs. No mod file is changed: removing this mod gives you the plain mods back.

Each mod is patched separately and only when it is installed, and every module (including `UnlimitedPlanetaryShield`, `ThrowAllItems` and `StorageSnapshotSize`) can be toggled under `[Modules]` in `bug.dsp.modspatch.cfg` (all enabled by default). The fixes are written for the versions listed below, but they are not tied to them: on another version they are applied as long as every patched method is still found (a warning is logged when the version differs). If one is missing, all of that mod's fixes are removed again and the mod runs as it is; if the mod already contains the fixes, nothing is patched. The BepInEx log says which of these happened. Layout and display fixes for these mods are in [BUG_UIFix](https://thunderstore.io/c/dyson-sphere-program/p/BUG/BUG_UIFix/).

This mod contains no files of the mods it fixes; it does not replace or install them. It also includes always-active game patches listed below.

## Astral and DeliverySlotsTweaks

With both mods loaded, the player inventory uses the configured fixed stack size or multiplier. On load, full base-size fragments and a trailing remainder can join an earlier matching stack without moving filtered slots. Item and spray totals are preserved. Disable AstralInventory under Modules to opt out.

Astral reads Galactic Scale's ForceRare setting in a way that writes a HarmonyX "Could not find field ... ForceRare" warning to the log on every read, thousands of times per session. ModsPatch reads the same value without the warning. Disable AstralForceRare under Modules to opt out.

## Works without the fixed mods

Each mod fix works as a patch on its own mod only; you do not need all of these mods. Install BUG_ModsPatch with any of them, all of them or none: the fixes for each installed mod are applied to that mod, the others are skipped, and the log shows each mod as patched, skipped or not installed. Nothing in your game or saves changes for a mod you do not have. Always-active game patches apply directly to the game.

## At a glance

| Mod (version) | What is fixed / changed |
|---|---|
| Game (toggleable) | Unlimited Planetary Shield Generators per planet (removes the 80-building cap) |
| UXAssist 1.6.5 | Logistics info switch with Auxilaryfunction 3.1; auto-fill of new stations from the inventory |
| LaserClearing 1.0.8 | Lasers with a full inventory, energy use, double targeting, drops, vegetation collection; null error |
| PlanetFinder 1.3.3 | Ocean liquids and gases on every planet, errors on empty stars, negative totals, modded collectors |
| BuildToolOpt 1.2.0 | Station replace keeps its drones, ships and warpers; refunds after a failed replace; blueprint building swapper |
| Auxilaryfunction 3.1.2 | Auto-fill only on your own planet and within capacity; hand and logistic slots used; any star fuel |
| Multifunction 4.0.10 | Inventory shrink never deletes items; recipe changes undone correctly; handcraft of intermediates |
| MoreMegaStructure 2.0.4 | Interstellar assembly statistics no longer drop a tick of all statistics |
| DSPAllPlanetInfo 1.1.14 | Stars no longer stay fully revealed after a panel error |
| DSPBigInventory 1.0.8 | Loading never deletes items; cells keep their place; research upgrades work again |
| MassRecipePaste 1.1.3 | No error from messages shown outside a loaded game |
| LSTM 0.9.6 | Traffic log station filters pick the right side; removed or rebuilt stations no longer break the log window |
| DSPReplicatorPlus 0.0.3 | "To head" no longer stops the replicator queue; MAX adds the real most; single-click multi-round chaining across alternative recipes |
| Rebind Build Bar 1.0.7 | Rotating the camera no longer empties build bar slots |
| DSPAutoSorter 1.2.12 | Opening the mecha window (C) no longer throws an error; the fuel chamber sort still runs |
| DSPBigMechaStorage 1.0.6 | Loading a save no longer empties the mecha's fuel chamber and warp storage |
| DSP Mod Save 1.2.2 | A failed save no longer cuts the `.moddsv` file short: it is written to a temporary file first, the previous file is kept on error |
| DSPMultiDistributor 0.0.3 | Closing a distributor window in the star map no longer throws an error; pairs are no longer added again on every refresh; the game no longer drops slot-filter pairs and recalls their bots when a partner distributor changes |
| AutoLogisticsDroneSetup 1.8.1 | A new station or dispenser only gets the drones, vessels and bots it is missing; ones already in it are no longer overwritten and lost |
| GenesisBook 3.2.3 | Smart downgrade of Re-composing Assemblers and Negentropy Smelters back to the tier-1 building matching their recipe |
| BlueprintTweaks 1.6.13 | Blueprint inspector building picker swaps across same-footprint facility families and one-way upgrade links |

## Throw All Items

- Enabled by default; disable via `[Modules] ThrowAllItems = false` in `bug.dsp.modspatch.cfg`.
- The game drops at most 500 stacks per throw and silently deletes the rest. With bigger inventory stacks (for example DeliverySlotsTweaks `StackMultiplier`), pressing Delete on a held slot could delete most of it.
- Delete now drops one full throw (500 stacks, the most the game handles at once) and puts the rest back in the inventory. Press Delete again to drop more. Other large throws are split so nothing is lost.

## Storage Snapshot Size

- Enabled by default; disable via `[Modules] StorageSnapshotSize = false` in `bug.dsp.modspatch.cfg`.
- Fixes "Index was outside the bounds of the array" in `UIStorageGrid.TakeSnapshot` when the inventory window opens or items are moved after the inventory has grown (for example at the start of a new game).

## Unlimited Planetary Shield

- Enabled by default; disable via `[Modules] UnlimitedPlanetaryShield = false` in `bug.dsp.modspatch.cfg`.
- Removes the per-planet maximum count limit of 80 Planetary Shield Generators for both click building and blueprint pasting, and shows `{count} / ∞` on the placement cursor. Minimum spacing between generators is unchanged.
- Saves stay vanilla-compatible (the game's `DataPool<FieldGeneratorComponent>` expands and serializes dynamically).
- Because the game's shield shaders use fixed 80-entry uniform arrays, when a planet has more than 80 generators, `PlanetATField.UpdateGeneratorMatrix` caches and feeds up to 80 strongly charged, spatially spread-out representatives into the shader while all generators continue powering and charging the shield.

## UXAssist 1.6.5

- The logistics info panel switch works with Auxilaryfunction 3.1 again. UXAssist looked for Auxilaryfunction's setting in its old place and logged "Failed to get ShowStationInfo".
- Auto-filling new stations and distributors only takes drones, ships and bots from your inventory for buildings on your own planet. It never fills more than the building can hold.

## LaserClearing 1.0.8

- Lasers stop as soon as the inventory is full, not only new ones.
- Laser damage follows the energy the mecha actually has.
- A plant is never targeted by two lasers, and plants are checked again on every pick, so a laser no longer fires at a plant that is already gone.
- Only this mod's own lasers are stopped; other lasers and combat are left alone. Plants killed by enemies keep the game's normal drops.
- Plants removed by the lasers count for the vegetation collection.

## PlanetFinder 1.3.3

- Ocean liquids and atmosphere gases are found on any planet (GenesisBook has atmospheres on rocky planets).
- No more errors on stars without planets, or on star rows in the list.
- Large galaxies no longer show negative resource totals.
- The orbital collector count includes modded collectors, such as GenesisBook's.

## BuildToolOpt 1.2.0

- Replacing a station keeps the drones, ships and warpers already in it and refunds only the real excess (ships capped at 64, like the game).
- If a station replace fails, later dismantles still refund their items.
- No error when many buildings overlap the station being replaced.
- When used with CommonAPI without BlueprintTweaks, the blueprint inspector building picker gets the same family-swap and one-way upgrade fix as BlueprintTweaks below.

## Auxilaryfunction 3.1.2

- Auto-fill acts only on your own planet's buildings and never fills a station or distributor above its capacity (including stellar station `warperMaxCount`, while skipping orbital/vein collectors).
- Auto-fill and "move to unbuilt" also use items in your hand and in the logistics slots.
- Star fuel can be any fuel the generator accepts.

## Multifunction 4.0.10

- Shrinking the inventory never deletes a cell that holds items or a filter; cells keep their row and column. With DSPBigInventory, growing it stays within what fits on screen.
- Recipe changes are undone correctly, also for recipes added or reordered by other mods.
- "All handcraft" also covers intermediate products in the replicator.
- Recipe changes are applied again whenever the replicator opens.
- Bulk foundation adds the removed plants to your vegetation collection.

## MoreMegaStructure 2.0.4

- Interstellar assembly statistics are calculated inside the game's own statistics update. Before, the mod skipped that update for a tick, and the rest of the statistics for that tick were lost.
- A star whose megastructure is no longer an interstellar assembly stops showing its old production speeds.

## DSPAllPlanetInfo 1.1.14

- Opening a star or planet panel no longer leaves every star fully revealed when the panel runs into an error. No error in the main menu either.

## DSPBigInventory 1.0.8

- Loading a save never deletes items. Before, the inventory was cut to exactly the configured size, and the items in the removed cells were lost.
- Cells keep their row and column when the column count changes.
- The config values are minimums: inventory and delivery research work again and can make the inventory bigger.
- The inventory is laid out so the whole window fits the screen. Columns are added before rows are removed, and only empty rows are ever removed.

## MassRecipePaste 1.1.3

- Messages that pop up outside a loaded game (for example on the start-up error screen) no longer cause an error.

## LSTM 0.9.6

- "Filter demand station" and "Filter supply station" in the traffic log pick the right station. Before, for trips that started at the supply station, each picked the other side.
- The traffic log window no longer throws an error when the station it is filtered by has been removed, or when a star, planet or item it shows no longer exists.
- Locate buttons in the traffic log no longer jump to a newer station that took over the number of a removed one on another planet.

## DSPReplicatorPlus 0.0.3

- Adding a recipe "to head" no longer counts on items the tasks behind it will make later. The new head task used to wait for those items forever and the queue stopped.
- MAX adds the real most, up to 99999 batches: the number BUG_UIFix shows above the craft button. When the game showed ">999" it added 1000.
- Multi-round chaining (`[ReplicatorPlus] MultiRecipeChain = true` by default): clicking MAX or any amount button (`1, 5, 10, 50, 100, 500`, both `to end` and `to head`) queues up to 64 sequential `AddTask` rounds so alternative chain recipes (`BUG_BasicModPack`) and sub-recipe byproducts are consumed in a single click, with `int` multiplication overflow guards.

## Rebind Build Bar 1.0.7

- Build bar slots are no longer emptied by rotating the camera. "Clear Build Bar item" uses the middle mouse button, the same button that rotates the camera, so letting go of it with the cursor over the bar emptied that slot for good. Now a slot is cleared only by a middle click on it: pressed and released on the same slot without moving the mouse.
- Slots emptied this way before stay empty: put the item back with the reassign key (Ctrl by default) and a click on the slot, or use the bar's reset button.

## GenesisBook 3.2.3

- Re-composing Assemblers (`2318`) and Negentropy Smelters (`2319`) can now be downgraded with the game's downgrade tool (single and area cursor, built entities and unbuilt ghosts). Each downgrades back to the tier-1 specialized facility matching its current recipe (`2303`/`2304`/`2305` for assemblers, `2302`/`6230`/`2315` for smelters, or the base facility when no recipe is set). A `2318` running a recipe from a different-footprint building (Chemical, Refine, Particle or Research) is left untouched.

## BlueprintTweaks 1.6.13

- Clicking a building icon in the blueprint inspector previously checked only `candidate.Upgrades.Contains(clickedId)`, which hid one-way upgrade targets (such as GenesisBook's `2303 → 2318` and `2302 → 2319`) and prevented swapping template blueprints between same-footprint parallel facilities. It now offers symmetric upgrade links and same-footprint families (assemblers, smelters, chemical plants, GenesisBook mega assemblers, storage tanks, Mk.II/quantum storages, artificial stars). Compatible recipes are kept; recipes that cannot run in the new building are cleared cleanly.

## Licences

BUG_ModsPatch is MIT licensed. It contains no code, DLLs, images or other files of the mods it fixes. Each fix is a Harmony patch that runs while the game runs; where a fix replaces a method, the replacement is written for this mod. The fixed mods stay under their own terms:

- UXAssist (Soar Qin), LaserClearing, BuildToolOpt and MassRecipePaste (starfi5h): MIT
- BlueprintTweaks (kremnev8): MIT
- GenesisBook / ProjectGenesis (Awbugl / HiddenCirno): GPL-3.0-only with additional terms (nothing of it is included; only game upgrade methods are patched at runtime when it is installed)
- Rebind Build Bar (kremnev8): no licence in its Thunderstore package; nothing of it is included, it is only patched at runtime
- PlanetFinder and LSTM (hetima): Unlicense
- Auxilaryfunction and Multifunction (blacksnipebiu), MoreMegaStructure (jinxOAO), DSPAllPlanetInfo, DSPBigInventory and DSPReplicatorPlus (appuns): no licence published; nothing of them is included, they are only patched at runtime

These fixes are not made, reviewed or endorsed by the authors of those mods. Please report problems with them here, not to them.

## Building from source

You need a current .NET SDK and the .NET Framework 4.7.2 targeting pack. The game, Unity and BepInEx assemblies are referenced from your own installation and are not part of this repository.

```text
dotnet build -c Release "-p:DSPGamePath=D:\Games\Dyson Sphere Program" "-p:BepInExCorePath=C:\path\to\BepInEx\core"
```

The output is `bin/Release/net472/BUG_ModsPatch.dll`. Copy it to `BepInEx/plugins/BUG_ModsPatch/`.
