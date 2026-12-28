using System;
using GameHub.ModRuntime;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Buffs;

namespace GameHub.Stardew.TractorMod;

/// <summary>
/// GameHub Mod entrypoint for Tractor Mod (Stardew Valley 1.6.15).
/// Zero SMAPI dependencies — implements GameHub.ModRuntime.IGameHubMod directly.
/// </summary>
public sealed class TractorMod : IGameHubMod
{
    private const string SpeedBuffId = "com.gamehub.stardew.tractor_mod.speed";

    private IGameHubHost _host = null!;
    private TractorConfig _config = new();
    private GhButton _summonButton = GhButton.Backspace;
    private GhButton _holdButton = GhButton.None;
    private bool _isActive;

    public void Initialize(IGameHubHost host)
    {
        _host = host ?? throw new ArgumentNullException(nameof(host));
        ModI18n.Initialize(host.ModDirectory);
        LoadConfig();

        _host.Events.ButtonPressed += OnButtonPressed;
        _host.Events.UpdateTicked += OnUpdateTicked;
        _host.Events.RenderedWorld += OnRenderedWorld;
        _host.Events.RenderedHud += OnRenderedHud;
        _host.Events.ReturnedToTitle += OnReturnedToTitle;
        _host.Events.DayEnding += OnDayEnding;

        RegisterConsoleCommands();
        _host.Log.Info($"TractorMod initialized (Distance={_config.Distance}, Speed=+{_config.TractorSpeed:0.#}, SummonKey={_summonButton}).");
    }

    public void Shutdown()
    {
        SetTractorMode(false, announce: false);

        if (_host != null)
        {
            _host.Events.ButtonPressed -= OnButtonPressed;
            _host.Events.UpdateTicked -= OnUpdateTicked;
            _host.Events.RenderedWorld -= OnRenderedWorld;
            _host.Events.RenderedHud -= OnRenderedHud;
            _host.Events.ReturnedToTitle -= OnReturnedToTitle;
            _host.Events.DayEnding -= OnDayEnding;
        }
    }

    private void LoadConfig()
    {
        try
        {
            _config = _host.Config.Read<TractorConfig>() ?? new TractorConfig();
        }
        catch (Exception ex)
        {
            _host.Log.Warn($"Failed to read config.json, falling back to defaults: {ex.Message}");
            _config = new TractorConfig();
        }

        _config.Distance = Math.Clamp(_config.Distance, 0, 15);
        _config.TractorSpeed = Math.Clamp(_config.TractorSpeed, 0f, 15f);
        _config.TicksBetweenSweeps = Math.Clamp(_config.TicksBetweenSweeps, 1, 120);

        if (!Enum.TryParse(_config.SummonKey, ignoreCase: true, out _summonButton) || _summonButton == GhButton.None)
            _summonButton = GhButton.Backspace;

        if (!Enum.TryParse(_config.HoldToActivateKey, ignoreCase: true, out _holdButton))
            _holdButton = GhButton.None;

        try
        {
            _host.Config.Write(_config);
        }
        catch (Exception ex)
        {
            _host.Log.Warn($"Could not persist config.json: {ex.Message}");
        }
    }

    private void RegisterConsoleCommands()
    {
        _host.Console.RegisterCommand(
            "tractor_toggle",
            "Toggle Tractor Mode on or off.",
            (_, _) =>
            {
                if (!IsWorldReady())
                {
                    _host.Log.Info("Load a save first to toggle Tractor Mode.");
                    return;
                }
                SetTractorMode(!_isActive, announce: true);
            });

        _host.Console.RegisterCommand(
            "tractor_radius",
            "Get or set Tractor Mode tile radius (0-15). Usage: tractor_radius [distance]",
            (_, args) =>
            {
                if (args.Length >= 1 && int.TryParse(args[0], out int dist))
                {
                    _config.Distance = Math.Clamp(dist, 0, 15);
                    _host.Config.Write(_config);
                    int grid = _config.Distance * 2 + 1;
                    _host.Log.Info($"Tractor radius set to {_config.Distance} ({grid}x{grid} grid).");
                }
                else
                {
                    int grid = _config.Distance * 2 + 1;
                    _host.Log.Info($"Current tractor radius: {_config.Distance} ({grid}x{grid} grid).");
                }
            });

        _host.Console.RegisterCommand(
            "tractor_speed",
            "Get or set Tractor Mode speed bonus (0-15). Usage: tractor_speed [bonus]",
            (_, args) =>
            {
                if (args.Length >= 1 && float.TryParse(args[0], out float speed))
                {
                    _config.TractorSpeed = Math.Clamp(speed, 0f, 15f);
                    _host.Config.Write(_config);
                    if (_isActive && Game1.player != null)
                        ApplySpeedBuff(Game1.player);
                    _host.Log.Info($"Tractor speed bonus set to +{_config.TractorSpeed:0.#}.");
                }
                else
                {
                    _host.Log.Info($"Current tractor speed bonus: +{_config.TractorSpeed:0.#}.");
                }
            });
    }

    private void OnButtonPressed(object? sender, GhButtonEventArgs e)
    {
        if (!IsWorldReady())
            return;

        bool keyMatch = e.Button == _summonButton;
        bool gamepadMatch = _config.EnableGamepadShortcut
                            && ((e.Button == GhButton.ControllerB && _host.Input.IsDown(GhButton.LeftShoulder))
                                || (e.Button == GhButton.LeftShoulder && _host.Input.IsDown(GhButton.ControllerB)));

        if (!keyMatch && !gamepadMatch)
            return;

        _host.Input.Suppress(e.Button);
        SetTractorMode(!_isActive, announce: true);
    }

    private void OnUpdateTicked(object? sender, GhUpdateTickedEventArgs e)
    {
        if (!IsWorldReady())
            return;

        Farmer player = Game1.player;
        GameLocation location = Game1.currentLocation;

        bool holdActive = _holdButton != GhButton.None && _host.Input.IsDown(_holdButton);
        bool sweeping = _isActive || holdActive;

        if (_isActive)
        {
            if (_config.TractorSpeed > 0f && !player.hasBuff(SpeedBuffId))
                ApplySpeedBuff(player);
        }
        else if (player.hasBuff(SpeedBuffId))
        {
            player.buffs.Remove(SpeedBuffId);
        }

        if (!sweeping)
            return;

        uint interval = (uint)Math.Max(1, _config.TicksBetweenSweeps);
        if (!e.IsMultipleOf(interval))
            return;

        try
        {
            TractorToolApplier.ApplyEquippedInRadius(location, player, _config);
        }
        catch (Exception ex)
        {
            _host.Log.Error("Error applying tractor tool sweep", ex);
        }
    }

    private void OnRenderedWorld(object? sender, GhRenderedEventArgs e)
    {
        if (!_config.ShowActiveIndicator || !IsWorldReady())
            return;

        bool holdActive = _holdButton != GhButton.None && _host.Input.IsDown(_holdButton);
        if (!_isActive && !holdActive)
            return;

        if (e.SpriteBatch is not SpriteBatch spriteBatch || Game1.staminaRect == null)
            return;

        int distance = Math.Clamp(_config.Distance, 0, 15);
        Point origin = Game1.player.TilePoint;
        int tileSize = Game1.tileSize;

        Vector2 topLeftWorld = new((origin.X - distance) * tileSize, (origin.Y - distance) * tileSize);
        Vector2 topLeftScreen = Game1.GlobalToLocal(Game1.viewport, topLeftWorld);
        int spanPixels = (distance * 2 + 1) * tileSize;

        Rectangle areaRect = new((int)topLeftScreen.X, (int)topLeftScreen.Y, spanPixels, spanPixels);
        Color fillColor = new Color(90, 210, 110) * 0.14f;
        Color borderColor = new Color(110, 240, 130) * 0.65f;
        const int borderThickness = 3;

        spriteBatch.Draw(Game1.staminaRect, areaRect, fillColor);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(areaRect.X, areaRect.Y, areaRect.Width, borderThickness), borderColor);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(areaRect.X, areaRect.Bottom - borderThickness, areaRect.Width, borderThickness), borderColor);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(areaRect.X, areaRect.Y, borderThickness, areaRect.Height), borderColor);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(areaRect.Right - borderThickness, areaRect.Y, borderThickness, areaRect.Height), borderColor);
    }

    private void OnRenderedHud(object? sender, GhRenderedEventArgs e)
    {
        if (!_isActive || !_config.ShowActiveIndicator || !IsWorldReady())
            return;

        if (e.SpriteBatch is not SpriteBatch spriteBatch || Game1.staminaRect == null || Game1.smallFont == null)
            return;

        int gridSize = Math.Clamp(_config.Distance, 0, 15) * 2 + 1;
        string label = ModI18n.Format("hud.badge", "TRACTOR ON  {0}x{0}", gridSize);
        Vector2 textSize = Game1.smallFont.MeasureString(label);

        const int padX = 12;
        const int padY = 6;
        Rectangle badge = new(16, 16, (int)textSize.X + padX * 2, (int)textSize.Y + padY * 2);

        Color bg = new Color(24, 54, 32) * 0.85f;
        Color border = new Color(120, 235, 135) * 0.95f;

        spriteBatch.Draw(Game1.staminaRect, badge, bg);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(badge.X, badge.Y, badge.Width, 2), border);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(badge.X, badge.Bottom - 2, badge.Width, 2), border);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(badge.X, badge.Y, 2, badge.Height), border);
        spriteBatch.Draw(Game1.staminaRect, new Rectangle(badge.Right - 2, badge.Y, 2, badge.Height), border);

        Utility.drawTextWithShadow(
            spriteBatch,
            label,
            Game1.smallFont,
            new Vector2(badge.X + padX, badge.Y + padY),
            new Color(225, 255, 230));
    }

    private void OnReturnedToTitle(object? sender, GhReturnedToTitleEventArgs e)
    {
        SetTractorMode(false, announce: false);
    }

    private void OnDayEnding(object? sender, GhDayEndingEventArgs e)
    {
        SetTractorMode(false, announce: false);
    }

    private void SetTractorMode(bool enabled, bool announce)
    {
        _isActive = enabled;
        Farmer? player = Game1.player;

        if (player != null)
        {
            if (enabled && _config.TractorSpeed > 0f)
                ApplySpeedBuff(player);
            else
                player.buffs.Remove(SpeedBuffId);
        }

        if (announce && Game1.hasLoadedGame)
        {
            int gridSize = Math.Clamp(_config.Distance, 0, 15) * 2 + 1;
            string speedText = _config.TractorSpeed.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
            string message = enabled
                ? ModI18n.Format("hud.toast.on", "Tractor Mode ON ({0}x{0}, +{1} speed)", gridSize, speedText)
                : ModI18n.Get("hud.toast.off", "Tractor Mode OFF");

            Game1.addHUDMessage(new HUDMessage(message) { noIcon = true, timeLeft = 2200f });
            Game1.playSound(enabled ? "bigSelect" : "bigDeSelect");
            _host.Log.Info(message);
        }
    }

    private void ApplySpeedBuff(Farmer player)
    {
        var effects = new BuffEffects();
        effects.Speed.Value = _config.TractorSpeed;

        string speedText = _config.TractorSpeed.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        var buff = new Buff(
            id: SpeedBuffId,
            source: "TractorMod",
            displaySource: ModI18n.Get("buff.source", "Tractor Mode"),
            duration: Buff.ENDLESS,
            iconTexture: null,
            iconSheetIndex: -1,
            effects: effects,
            isDebuff: false,
            displayName: ModI18n.Get("buff.name", "Tractor Mode"),
            description: ModI18n.Format("buff.description", "Tractor active (+{0} speed)", speedText))
        {
            visible = false
        };

        player.applyBuff(buff);
    }

    private static bool IsWorldReady()
    {
        return Game1.hasLoadedGame
               && Game1.player != null
               && Game1.currentLocation != null
               && !Game1.paused
               && !Game1.eventUp
               && Game1.activeClickableMenu == null
               && Game1.player.CanMove;
    }
}
