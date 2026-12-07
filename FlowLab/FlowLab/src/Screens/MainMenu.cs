// FlowLab - MainMenu.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Configs;
using FlowLab.Screens.Widgets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens;

public class MainMenu(GameServiceContainer appServices) : UiScreen(appServices)
{
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();
    private ContentProvider _contentProvider;
    private SpriteFont _defaultFont;
    private SavedRecordingsWidget _recordingsWidget;
    private SavedSceneWidget _sceneWidget;
    private TopBarWidget _topBar;

    public override void Initialize()
    {
        _contentProvider = appServices.GetService<ContentProvider>();
        _defaultFont = _contentProvider.Get<SpriteFont>("defaultFont");

        Root.BackgroundColor = ScreenConfig.PanelLayer1;

        _topBar = new TopBarWidget(appServices, out var topBar);
        Root.Add(topBar);

        _topBar.AddButton("Exit", () => _screenManager.Exit());
        _topBar.AddButton(
            "Settings",
            () => _screenManager.AddScreen(new SettingsScreen(appServices))
        );
        _topBar.AddSpacer(17f);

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

        _recordingsWidget = new SavedRecordingsWidget(appServices, out var recordingsPanel);
        contentBox.Add(recordingsPanel);

        _sceneWidget = new SavedSceneWidget(appServices, out var panel);
        _sceneWidget.BuildSceneList();
        contentBox.Add(panel);
    }

    public override void Dispose()
    {
        _topBar.Dispose();
        _recordingsWidget.Dispose();
        _sceneWidget.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }
}
