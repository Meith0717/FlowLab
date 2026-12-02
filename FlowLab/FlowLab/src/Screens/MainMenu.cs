// FlowLab - MainMenu.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using FlowLab.Configs;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens;

public class MainMenu(GameServiceContainer appServices) : UiScreen(appServices)
{
    private ContentProvider _contentProvider;
    private SpriteFont _defaultFont;
    private SavedSceneWidget _sceneWidget;
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();

    public override void Initialize()
    {
        _contentProvider = appServices.GetService<ContentProvider>();
        _defaultFont = _contentProvider.Get<SpriteFont>("defaultFont");

        Root.BackgroundColor = ScreenConfig.PanelLayer1;

        var topBar = new UiBox(UiOrientation.Horizontal)
        {
            BackgroundColor = ScreenConfig.TopBarColor,
            AlignV = UiAlign.Start,
            AlignH = UiAlign.Start,
            Height = ScreenConfig.TopBarHeight,
            RelWidth = 1f,
        };
        Root.Add(topBar);

        var exitButton = new UiButton(null, _defaultFont, "Exit")
        {
            LayoutWeight = .08f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        exitButton.Clicked += _ => _screenManager.Exit();
        topBar.Add(exitButton);

        var settingsButton = new UiButton(null, _defaultFont, "Settings")
        {
            LayoutWeight = .08f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        settingsButton.Clicked += _ => _screenManager.AddScreen(new SettingsScreen(appServices));
        topBar.Add(settingsButton);

        topBar.Add(new UiContainer { LayoutWeight = 1f });

        var rootBox = new UiBox(UiOrientation.Vertical)
        {
            Y = 30,
            RelWidth = .97f,
            RelHeight = .95f,
            AlignH = UiAlign.Center,
        };
        Root.Add(rootBox);

        rootBox.Add(
            new UiText(_defaultFont, "Flow Lab")
            {
                LayoutWeight = .09f,
                AlignV = UiAlign.Start,
                AlignH = UiAlign.Start,
                Scale = .5f,
                Color = Color.WhiteSmoke,
            }
        );

        var contentBox = new UiBox(UiOrientation.Horizontal)
        {
            RelWidth = .97f,
            RelHeight = .97f,
            AlignV = UiAlign.Stretch,
            AlignH = UiAlign.Stretch,
        };
        rootBox.Add(contentBox);

        _sceneWidget = new SavedSceneWidget(appServices, out var panel);
        _sceneWidget.BuildSceneList();
        contentBox.Add(panel);
    }

    public override void Dispose()
    {
        _sceneWidget.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }
}
