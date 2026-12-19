# Better Belt Stacking

Experimental BepInEx plugin for Dyson Sphere Program. Increases the maximum number of items in a conveyor cargo from 4 to 8 or 16 without changing belt speed, cargo structure, or the save format. Built against DSP 0.10.35.29659 API references. Runtime validation is still required.

## Installation

1. Install BepInEx 5.
2. Back up your game saves; use a separate test save first.
3. Extract the release archive and copy `BetterBeltStacking.dll` into `BepInEx/plugins/BetterBeltStacking/`. Do not install multiple copies of the plugin.
4. Launch the game once to generate the config. Restart after changing it.

Configuration: `BepInEx/config/com.sebastianjaworowicz.dsp.betterbeltstacking.cfg`.

```ini
[BeltStacking]
MaxStackSize = 8
EnableStationStacking = true
EnablePileSorterStacking = true
EnableAutomaticPilerStacking = true
RequireFullStacks = true
EnableAllSorterStacking = true
```

Set `MaxStackSize` to 16 for larger stacks, or 4 to disable all patches. Configuration is read at startup; changing it while playing is unsupported.

## Scope of v0.2.0

- Automatic Piler: merges cargo up to the configured limit, including proportional proliferator distribution.
- Production outputs (assemblers, smelters, chemical plants, refineries and matrix labs -> conveyor): Mk.I–III sorters wait for 4 items and Pile Sorters wait for the configured 8/16. The production-output setting deliberately grants these batch sizes regardless of researched sorter stacking technology. **Full batches have no timeout**: if a producer stops, a partial batch stays in the sorter until production resumes. If the recipe or filter changes so it cannot complete the held product, or an earlier save already has cargo in the insertion stage, the remainder may be released instead.
- `RequireFullStacks = false` restores v0.1.0 sorter behavior. `EnableAllSorterStacking = false` limits new production batching to Pile Sorters; `EnablePileSorterStacking = false` disables all sorter patches. MaxStackSize=4 still disables all patches.
- Belt-to-belt sorter stacking retains v0.1.0 behavior and research requirements. Belt-to-building inputs, storage and fuel transfer are not affected by production batching. No global recipe, production buffer, tech, or sorter-speed changes.
- Full batches use the normal single-cargo insertion API rather than partially merging with nearby cargo. A blocked belt does not consume any part of the batch.
- PLS/ILS: expands automatic output after maximum vanilla research. Select **Use technology** in the station UI. Explicit manual station settings and the vanilla slider remain 1–4.
- No new item IDs, buildings, research nodes or assets. BetterMachines is not a dependency; throughput depends on belt speed and whether full stacks can be produced.
- The plugin does not change rendering, Sandbox traffic monitor spawn limits, fractionator logic, or splitter storage output behavior.
- Do not use AutoStackedProduct or other mods that alter the same cargo/stacking methods in the initial tests. Compatibility has not yet been verified.

The plugin validates the expected IL patterns and rejects mismatched or ambiguous patterns; if installation fails, it attempts to roll back all its patches. Check the BepInEx log for a successful activation message before loading a save.

## Save compatibility and limitations

The current cargo structure stores stack and total proliferator points in byte fields, and the game serializes these fields directly. 8/16 fit with Mk.III proliferator (32/64 points respectively). No new save sections are introduced. This is not a guarantee of backward compatibility for existing cargo: do not remove the mod or lower the limit while larger stacks are present, as unmodified consumers may have assumptions about stack height. Back up saves. Visual stack height (shader/mesh behavior), downstream consumption, and mixed stacks require in-game testing.

## Building

Use .NET SDK 8 (Windows or a machine with .NET Framework reference assemblies). The project uses NuGet game references, not a local game DLL.

```sh
dotnet build BetterBeltStacking.csproj -c Release
dotnet run --project tests/BetterBeltStacking.Tests.csproj -c Release
```

The tests cover limit policy, targeted IL-rewrite patterns and game-facing batching decisions with small game API stubs, including blocked output and inc conservation. They do not execute the game. GitHub Actions creates a package from the compiled DLL and runs tests before publishing a prerelease.

## In-game test checklist

- Vanilla limit 4, then 8 and 16 in separate sessions, with a clean save.
- Automatic Piler: merge 4+4, 8+8, uneven pairs, partially filled stacks and different item IDs; conserve total items and inc points.
- Test all sorter grades with a slow/high-purity silicon smelter and white, green and yellow matrix labs. Verify actual 4/8/16 counts, no release of a partial product, continued production, recipe/filter change and blocked output. Test all three update paths and saves containing partial cargo.
- Fully researched pile sorter: belt-to-belt and belt-to-building remain unchanged, including partial merges.
- PLS/ILS automatic output: check the exact count on the belt, then check manual overrides still behave as in vanilla.
- Mixed proliferated/unproliferated items, storage, fractionator and splitter paths. Check the physical rendering and actual count, not just apparent stack height.
- Save/reload at the expanded limit and compare inventory counts and BepInEx logs.
- Test BetterMachines separately after passing the vanilla cases.
