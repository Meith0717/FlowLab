// FlowLab - TopBarWidget.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Configs;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Widgets;

/// <summary>App-menu bar. AddButton appends left-aligned text buttons; AddSpacer pushes the rest.</summary>
public class TopBarWidget : IDisposable
{
    private readonly ContentProvider _contentProvider;
    private readonly GraphicsDevice _graphicsDevice;
    private readonly Texture2D _itemTexture;
    private readonly UiBox _bar;

    public TopBarWidget(GameServiceContainer appServices, out UiBox bar)
    {
        _contentProvider = appServices.GetService<ContentProvider>();
        _graphicsDevice = appServices.GetService<GraphicsDevice>();
        _itemTexture = ProceduralTextures.RoundedRect(_graphicsDevice, 90, 20, 5);
        _bar = new UiBox(UiOrientation.Horizontal)
        {
            RelX = 0,
            RelY = 0,
            RelWidth = 1,
            Height = ScreenConfig.TopBarHeight,
            BackgroundColor = ScreenConfig.TopBarColor,
            Gap = .01f,
        };
        bar = _bar;
    }

    public UiButton AddButton(string label, Action onClick)
    {
        var font = _contentProvider.Get<SpriteFont>("defaultFont");
        var button = new UiButton(_itemTexture, font, label)
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
            TextureIdleColor = ScreenConfig.PanelLayer2,
        };
        button.Clicked += _ => onClick();
        _bar.Add(button);
        return button;
    }

    /// <summary>Adds a dropdown menu with the bar's item styling; populate via AddEntry.</summary>
    public UiMenu AddMenu(string label)
    {
        var font = _contentProvider.Get<SpriteFont>("defaultFont");
        var menu = new UiMenu(_itemTexture, font, label)
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            OptionLabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
            HeaderIdleColor = ScreenConfig.PanelLayer2,
            EntryTexture = _itemTexture,
            OptionIdleColor = ScreenConfig.PanelLayer2,
            OptionBgColor = ScreenConfig.PanelLayer1,
            OptionHoverColor = ScreenConfig.PanelLayer4,
        };
        _bar.Add(menu);
        return menu;
    }

    public void AddSpacer(float weight)
    {
        _bar.Add(new UiContainer { LayoutWeight = weight });
    }

    public void Dispose()
    {
        _itemTexture.Dispose();
        GC.SuppressFinalize(this);
    }
}
