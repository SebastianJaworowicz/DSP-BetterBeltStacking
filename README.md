# Better Belt Stacking

**Better Belt Stacking** is a BepInEx mod for [Dyson Sphere Program](https://store.steampowered.com/app/1366540/Dyson_Sphere_Program/) that increases conveyor stack capacity and makes production outputs wait for complete stacks.

Build more efficient factories by moving up to 8 or 16 items in a single conveyor cargo, without increasing belt speed.

## Features

| Device | Stack size | Behavior |
| --- | ---: | --- |
| Sorter Mk.I, Mk.II, Mk.III | 4 | Waits for a full batch when moving products from a production building to a belt |
| Pile Sorter (Mk.IV) | 8 or 16 | Waits for a full batch when moving products from a production building to a belt |
| Automatic Piler | Up to 8 or 16 | Combines conveyor cargo up to the configured limit |
| Planetary and Interstellar Logistics Stations | Up to 8 or 16 | Extends automatic output stacking after the final vanilla stacking research |

- Supports assemblers, smelters, chemical plants, refineries and matrix labs.
- Production output batching works independently of sorter stacking research.
- Supports normal and bidirectional Pile Sorter operation, including factories on other planets.
- Preserves items and proliferator points when cargo is transferred.
- Does not add new items, buildings or research, change belt speeds, or modify the save format.
- Configurable features allow individual stacking mechanisms to be enabled or disabled.

Belt-to-belt sorting retains the vanilla research requirements, with the maximum researched output limit extended to the configured stack size. Supplying ingredients to production buildings is unaffected by full-stack batching.

## Installation

### Requirements

- Dyson Sphere Program; built for game version **0.10.35.29659**.
- BepInEx 5 installed in the game directory.

### Install or update

1. Close the game.
2. Open the [latest release](https://github.com/SebastianJaworowicz/DSP-BetterBeltStacking/releases/latest) and download the versioned ZIP archive.
3. Extract the archive and place `BetterBeltStacking.dll` in the following directory, creating the folder if necessary:

   ```text
   Dyson Sphere Program/
     BepInEx/
       plugins/
         BetterBeltStacking/
           BetterBeltStacking.dll
   ```

4. If updating, replace the previous DLL rather than installing a second copy.
5. Disable AutoStackedProduct and any other mod that changes the same sorter stacking behavior.
6. Start the game.

## Configuration

The configuration file is created automatically on the first launch:

```text
BepInEx/config/com.sebastianjaworowicz.dsp.betterbeltstacking.cfg
```

Default settings:

```ini
[BeltStacking]
MaxStackSize = 8
EnableStationStacking = true
EnableFastStationOutput = true
EnablePileSorterStacking = true
EnableAutomaticPilerStacking = true
RequireFullStacks = true
EnableAllSorterStacking = true
```

| Setting | Default | Description |
| --- | --- | --- |
| `MaxStackSize` | `8` | Maximum stack size for Pile Sorters, Automatic Pilers and automatic station output. Set to `16` for larger stacks; `4` disables all mod patches. |
| `EnableStationStacking` | `true` | Extends automatic logistics station output stacking. |
| `EnableFastStationOutput` | `true` | Allows automatic station outputs with stacks above four to fill faster-than-Mk.III belts without the vanilla extra idle tick. Requires `EnableStationStacking`. |
| `EnablePileSorterStacking` | `true` | Enables the sorter patches, including full-stack production output. |
| `EnableAutomaticPilerStacking` | `true` | Increases the Automatic Piler's cargo merge limit. |
| `RequireFullStacks` | `true` | Waits for complete batches on production outputs. Disable to use expanded limits without requiring a full batch. |
| `EnableAllSorterStacking` | `true` | Enables four-item production batches on ordinary Mk.I–III sorters when full-stack batching is active. Disable to restrict this behavior to Pile Sorters. |

Restart the game after changing the configuration.

### Production output batching

With the default settings, ordinary sorters collect four finished products before placing a cargo on the belt, and Pile Sorters collect eight. This also applies to products with slow production cycles, such as matrices and high-purity silicon.

There is no timeout: a partial batch stays in the sorter until enough items are available. If a recipe or filter changes and the held product can no longer be collected, the sorter may release the remainder. Sorters already carrying cargo when the mod is installed may also release that existing cargo.

A blocked conveyor does not consume any part of a complete batch. The sorter waits for a position where the full cargo can be placed.

### Logistics stations

Select **Use technology** in the station's stacking settings. The mod extends the maximum automatically selected stack size after the final vanilla research. Manually selected values and the vanilla slider remain limited to 1–4.

For belts faster than Mk.III (such as BetterMachines Mk.IV), expanded automatic output can use every available simulation tick instead of skipping a tick after each successful cargo. The normal belt-space checks remain in place. Vanilla belts, manually selected stack sizes, and warper output retain their original timing.

## Compatibility and saves

- BetterMachines and GigaStationsUpdated are not required dependencies. Compatibility with additional mods depends on how they modify the game.
- Do not use AutoStackedProduct alongside Better Belt Stacking.
- The display of taller stacks may vary; use actual cargo quantities rather than visual height when checking throughput.
- Fractionator logic, splitter behavior and sandbox traffic monitor spawn limits are not modified.

The mod uses the existing cargo data and save structure. Back up your save before installing or changing stack limits. Before removing the mod or reducing the maximum stack size, clear larger stacks from your factory, including cargo held by sorters and pilers. Loading a save containing oversized stacks without the mod is not guaranteed to be compatible.

## Troubleshooting

If the mod does not load, inspect the BepInEx log (`BepInEx/LogOutput.log`) for Better Belt Stacking messages. Check that the correct DLL is installed, that no duplicate copy exists, and that your game version is supported.

If production output stacks remain too small, verify that full-stack batching is enabled and that the sorter moves finished products directly from a production building onto a belt. For logistics stations, verify the stacking research and **Use technology** setting.

For bug reports or feature requests, open an [issue](https://github.com/SebastianJaworowicz/DSP-BetterBeltStacking/issues). Include your game version, mod version, relevant configuration, other active mods and the BepInEx log.

## Building from source

The project uses the .NET 8 SDK and targets .NET Framework 4.7.2. Game and BepInEx references are retrieved through NuGet; a local copy of the game is not required for compilation.

```sh
dotnet build BetterBeltStacking.csproj -c Release
dotnet run --project tests/BetterBeltStacking.Tests.csproj -c Release
```

GitHub Actions builds the plugin and runs the regression tests before publishing a release. Release notes are maintained in [docs/releases](docs/releases).

## License

See [LICENSE](LICENSE) for license terms.
