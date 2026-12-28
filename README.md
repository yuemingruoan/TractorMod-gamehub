# Tractor Mod (GameHub) / 拖拉机模组

A native GameHub Runtime adaptation of **Tractor Mod** for **Stardew Valley 1.6.15** (`steam:413150`), inspired by [Pathoschild's Tractor Mod](https://github.com/Pathoschild/StardewMods). Built directly against `GameHub.ModRuntime.IGameHubMod` with **zero SMAPI dependency**.

## 快速上手 / How to Summon & Use

> **无需提前建造拖拉机车库！/ No Tractor Garage required!**
>
> - **键盘（Keyboard）**：进入存档后，在可自由移动状态下按 **`Backspace`（退格键）** 即可随时开启 / 关闭「拖拉机模式」。
> - **手柄（Gamepad）**：同时按下 **`LB + B`**（左肩键 `LeftShoulder` + `B` 键）即可随时开启 / 关闭。
> - **触屏 / 虚拟按键（Mobile Touch）**：可在 GameHub 虚拟键位中映射 **`Backspace`** 或手柄组合键 **`LB + B`**。
> - **生效效果**：开启后屏幕左上角显示「拖拉机模式已开启 3x3」标识并高亮绿色作业范围，获得移动速度加成（默认 `+4`），角色手持**锄头、水壶、镐子、斧头、镰刀/武器、种子或肥料**走过地块即可自动在 `3x3`（可在 `config.json` 调整 `Distance` 扩大范围）内连续作业。

## Features / 核心功能

- **Toggle Tractor Mode**: Press `Backspace` (or gamepad `LB + B` / `LeftShoulder + ControllerB`, or hold an optional activation key) to toggle Tractor Mode on/off with a speed buff, HUD notification, tile-radius grid highlight, and compact HUD badge — no need to buy a Tractor Garage from Robin first.
- **Automatic Localization**: Automatically displays Simplified Chinese HUD badges and notifications when Stardew Valley is set to Chinese (`i18n/zh.json`), and English otherwise (`i18n/default.json`).
- **Automatic Radius Tool Sweeps**: Every 15 ticks (configurable), applies your currently equipped tool or item across a `(2 * Distance + 1)` grid around the farmer:
  - **Hoe（锄头）**: Tills diggable dirt, digs artifact spots & 1.6 seed spots, and digs forage crops (such as ginger).
  - **Watering Can（水壶）**: Waters `HoeDirt` and `IndoorPot` tiles in radius (with optional infinite watering can refill or automatic water-tile refill).
  - **Pickaxe（镐子）**: Breaks stones, weeds, boulders/meteorites, clears dead crops, and un-tills empty dirt while protecting player machines and chests.
  - **Axe（斧头）**: Clears twigs, weeds, stumps, saplings, hollow logs, giant crops, and optionally full-grown live trees.
  - **Scythe / Melee Weapon（镰刀 / 武器）**: Harvests ready crops (including `IndoorPot`s), collects spawned forage, cuts grass & weeds, and shakes fruit trees / berry & tea bushes.
  - **Seeds & Fertilizer（种子与肥料）**: Plants seeds and applies fertilizers across tilled dirt tiles in radius.

## Configuration (`config.json`)

| Key | Default | Description |
| :--- | :--- | :--- |
| `Distance` | `1` | Tile radius around the player (`1` = 3x3, `2` = 5x5, max `15`). |
| `TractorSpeed` | `4.0` | Movement speed bonus while Tractor Mode is active. |
| `SummonKey` | `"Backspace"` | Primary toggle button (`GameHub.ModRuntime.GhButton`). |
| `HoldToActivateKey` | `"None"` | Optional button to sweep tools only while held. |
| `EnableGamepadShortcut` | `true` | Enable `LeftShoulder + ControllerB` (`LB + B`) toggle chord. |
| `TicksBetweenSweeps` | `15` | Ticks between tool sweeps. |
| `InfiniteWateringCan` | `true` | Keep the watering can filled while active. |
| `AutoHarvestCrops` | `true` | Auto-harvest mature crops with scythe/weapon. |
| `ClearDebris` | `true` | Clear weeds, twigs, stones, grass, stumps, and dead crops. |
| `ChopLiveTrees` | `false` | Allow Axe to chop full-grown untapped live trees. |
| `ShowActiveIndicator` | `true` | Render the active tile footprint and HUD badge. |

## Build

```powershell
dotnet build src/TractorMod.csproj -c Release -m
```

Outputs `TractorMod.ghmod.dll` at the package root.

## License

MIT License. See [LICENSE](LICENSE).
