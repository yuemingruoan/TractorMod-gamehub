namespace GameHub.Stardew.TractorMod;

/// <summary>
/// Persisted configuration for TractorMod-gamehub (stored in config.json via IGameHubConfig).
/// </summary>
public sealed class TractorConfig
{
    /// <summary>
    /// Number of tiles in each direction around the player (1 = 3x3 grid, 2 = 5x5 grid).
    /// </summary>
    public int Distance { get; set; } = 1;

    /// <summary>
    /// Movement speed bonus granted while Tractor Mode is active.
    /// </summary>
    public float TractorSpeed { get; set; } = 4.0f;

    /// <summary>
    /// Keyboard button used to toggle Tractor Mode (matches GameHub.ModRuntime.GhButton names).
    /// </summary>
    public string SummonKey { get; set; } = "Backspace";

    /// <summary>
    /// Optional hold-to-activate button (set to "None" to disable). When held, sweeps tools without toggling Tractor Mode.
    /// </summary>
    public string HoldToActivateKey { get; set; } = "None";

    /// <summary>
    /// Whether gamepad LeftShoulder + ControllerB toggles Tractor Mode.
    /// </summary>
    public bool EnableGamepadShortcut { get; set; } = true;

    /// <summary>
    /// Update ticks between automatic tool sweeps (default 15 ticks = 4 sweeps per second at 60 FPS).
    /// </summary>
    public int TicksBetweenSweeps { get; set; } = 15;

    /// <summary>
    /// Automatically keep the Watering Can full while Tractor Mode is active.
    /// </summary>
    public bool InfiniteWateringCan { get; set; } = true;

    /// <summary>
    /// Automatically harvest ready crops when holding a Scythe or Melee Weapon.
    /// </summary>
    public bool AutoHarvestCrops { get; set; } = true;

    /// <summary>
    /// Automatically clear weeds, twigs, stones, grass, dead crops, and saplings/stumps with matching tools.
    /// </summary>
    public bool ClearDebris { get; set; } = true;

    /// <summary>
    /// Allow the Axe to chop full-grown live trees (disabled by default to protect farm trees).
    /// </summary>
    public bool ChopLiveTrees { get; set; } = false;

    /// <summary>
    /// Allow the Axe and Pickaxe to clear stumps, hollow logs, boulders, meteorites, and giant crops.
    /// </summary>
    public bool ClearResourceClumps { get; set; } = true;

    /// <summary>
    /// Allow the Pickaxe to un-till empty HoeDirt tiles.
    /// </summary>
    public bool ClearTilledDirt { get; set; } = true;

    /// <summary>
    /// Allow the Hoe to till diggable ground and dig artifact/seed spots.
    /// </summary>
    public bool TillDirtAndDigSpots { get; set; } = true;

    /// <summary>
    /// Allow Scythe / Melee Weapons to pick up spawned forage, shake fruit trees, and harvest berry/tea bushes.
    /// </summary>
    public bool HarvestForageAndBushes { get; set; } = true;

    /// <summary>
    /// Allow seeds and fertilizers to be planted/applied across tilled dirt tiles in radius.
    /// </summary>
    public bool PlantSeedsAndFertilizer { get; set; } = true;

    /// <summary>
    /// Render the subtle on-screen Tractor Mode badge and active tile grid highlight.
    /// </summary>
    public bool ShowActiveIndicator { get; set; } = true;
}
