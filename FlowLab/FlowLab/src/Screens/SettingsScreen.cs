// FlowLab - SettingsScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Globalization;
using FlowLab.Configs;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Display;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens;

public class SettingsScreen(GameServiceContainer appServices) : UiScreen(appServices, false, true)
{
    private static readonly string[] WindowModes = ["Windowed", "Borderless", "FullScreen"];
    private static readonly string[] FpsCaps = ["30", "60", "120", "144", "Uncapped"];
    private static readonly string[] UiScales = ["0.5", "1", "1.5", "2"];

    private readonly GameServiceContainer _appServices = appServices;
    private readonly ContentProvider _contentProvider = appServices.GetService<ContentProvider>();
    private readonly DisplayController _display = appServices.GetService<DisplayController>();
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();
    private readonly UserConfigStore _userConfigStore = appServices.GetService<UserConfigStore>();
    private Texture2D _bgTexture;

    public override void Initialize()
    {
        var font = _contentProvider.Get<SpriteFont>("defaultFont");
        var arrowL = _contentProvider.Get<Texture2D>("arrowL");
        var arrowR = _contentProvider.Get<Texture2D>("arrowR");
        var graphics = _appServices.GetService<GraphicsDevice>();
        _bgTexture = ProceduralTextures.RoundedRect(graphics, 460, 300, 12);

        var dialog = new UiContainer
        {
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Width = 460,
            Height = 300,
            BackgroundColor = ScreenConfig.PanelLayer3,
            BackgroundTexture = _bgTexture,
            Draggable = true,
        };
        Root.Add(dialog);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = .9f,
            RelHeight = .9f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Gap = .05f,
        };
        dialog.Add(content);

        content.Add(
            new UiText(font, "Settings")
            {
                LayoutWeight = .25f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .3f,
                Color = Color.White,
            }
        );

        var config = _userConfigStore.Config;
        AddSelectorRow(
            content,
            arrowL,
            arrowR,
            font,
            "Window",
            WindowModes,
            config.WindowMode.ToString(),
            ApplyWindowMode
        );
        AddSelectorRow(
            content,
            arrowL,
            arrowR,
            font,
            "FPS",
            FpsCaps,
            config.FpsCap > 0 ? config.FpsCap.ToString() : "Uncapped",
            ApplyFpsCap
        );
        AddSelectorRow(
            content,
            arrowL,
            arrowR,
            font,
            "UI Scale",
            UiScales,
            config.UiScale.ToString("0.#", CultureInfo.InvariantCulture),
            ApplyUiScale
        );

        var closeButton = new UiButton(null, font, "Close")
        {
            LayoutWeight = .2f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        closeButton.Clicked += _ => _screenManager.PopScreen();
        content.Add(closeButton);
    }

    private void ApplyWindowMode(string label)
    {
        if (!Enum.TryParse<WindowMode>(label, out var mode))
            return;
        _userConfigStore.Config.WindowMode = mode;
        _display.ApplyMode(mode);
        _userConfigStore.Save();
    }

    private void ApplyFpsCap(string label)
    {
        var fps =
            label == "Uncapped" ? 0
            : int.TryParse(label, out var value) ? value
            : -1;
        if (fps < 0)
            return;
        _userConfigStore.Config.FpsCap = fps;
        _display.ApplyRefreshRate(fps, false);
        _userConfigStore.Save();
    }

    private void ApplyUiScale(string label)
    {
        if (
            !float.TryParse(label, NumberStyles.Float, CultureInfo.InvariantCulture, out var scale)
            || scale <= 0
        )
            return;
        _userConfigStore.Config.UiScale = scale;
        _display.SetVirtualResolution(
            ScreenConfig.UiBaseWidth / scale,
            ScreenConfig.UiBaseHeight / scale
        );
        _userConfigStore.Save();
    }

    private void AddSelectorRow(
        UiBox content,
        Texture2D arrowL,
        Texture2D arrowR,
        SpriteFont font,
        string label,
        string[] items,
        string value,
        Action<string> onChanged
    )
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .2f, Gap = .04f };
        row.Add(
            new UiText(font, label)
            {
                LayoutWeight = 1f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .15f,
                Color = Color.WhiteSmoke,
            }
        );

        var selector = new UiVariableSelector<string>(arrowL, arrowR, font, items)
        {
            LayoutWeight = 2f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            ArrowScale = .9f,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
            Value = value,
        };
        selector.ValueChanged += item => onChanged(item);
        row.Add(selector);
        content.Add(row);
    }

    public override void Dispose()
    {
        _bgTexture?.Dispose();
        base.Dispose();
    }
}
