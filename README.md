# Tractor Mod (GameHub)

A native GameHub Runtime adaptation of **Tractor Mod** for **Stardew Valley 1.6.15** (`steam:413150`), inspired by [Pathoschild's Tractor Mod](https://github.com/Pathoschild/StardewMods). Built directly against `GameHub.ModRuntime.IGameHubMod` with **zero SMAPI dependency**.

## Features

- **Toggle Tractor Mode**: Press `Backspace` (or gamepad `LeftShoulder + ControllerB`, or hold an optional activation key) to toggle Tractor Mode on/off with a speed buff, HUD notification, tile-radius grid highlight, and compact HUD badge.
- **Automatic Radius Tool Sweeps**: Every 15 ticks (configurable), applies your currently equipped tool or item across a `(2 * Distance + 1)` grid around the farmer:
  - **Hoe**: Tills diggable dirt, digs artifact spots & 1.6 seed spots, and digs forage crops (such as ginger).
  - **Watering Can**: Waters `HoeDirt` and `IndoorPot` tiles in radius (with optional infinite watering can refill or automatic water-tile refill).
  - **Pickaxe**: Breaks stones, weeds, boulders/meteorites, clears dead crops, and un-tills empty dirt while protecting player machines and chests.
  - **Axe**: Clears twigs, weeds, stumps, saplings, hollow logs, giant crops, and optionally full-grown live trees.
  - **Scythe / Melee Weapon**: Harvests ready crops (including `IndoorPot`s), collects spawned forage, cuts grass & weeds, and shakes fruit trees / berry & tea bushes.
  - **Seeds & Fertilizer**: Plants seeds and applies fertilizers across tilled dirt tiles in radius.

## Configuration (`config.json`)

| Key | Default | Description |
| :--- | :--- | :--- |
| `Distance` | `1` | Tile radius around the player (`1` = 3x3, `2` = 5x5, max `15`). |
| `TractorSpeed` | `4.0` | Movement speed bonus while Tractor Mode is active. |
| `SummonKey` | `"Backspace"` | Primary toggle button (`GameHub.ModRuntime.GhButton`). |
| `HoldToActivateKey` | `"None"` | Optional button to sweep tools only while held. |
| `EnableGamepadShortcut` | `true` | Enable `LeftShoulder + ControllerB` toggle chord. |
| `TicksBetweenSweeps` | `15` | Ticks between tool sweeps. |
| `InfiniteWateringCan` | `true` | Keep the watering can filled while active. |
| `AutoHarvestCrops` | `true` | Auto-harvest mature crops with scythe/weapon. |
| `ClearDebris` | `true` | Clear weeds, twigs, stones, grass, stumps, and dead crops. |
| `ChopLiveTrees` | `false` | Allow Axe to chop full-grown untappped live trees. |
| `ShowActiveIndicator` | `true` | Render the active tile footprint and HUD badge. |

## Build

```powershell
dotnet build src/TractorMod.csproj -c Release -m
```

Outputs `TractorMod.ghmod.dll` at the package root.

## License

MIT License. See [LICENSE](LICENSE).
