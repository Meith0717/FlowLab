// FlowLab - MainMenu.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Ui;

namespace FlowLab.Screens;

public class MainMenu(GameServiceContainer appServices) : UiScreen(appServices)
{
    private ContentProvider _contentProvider;
    private SpriteFont _defaultFont;
    private SavedSceneWidget _sceneWidget;

    public override void Initialize()
    {
        _contentProvider = appServices.GetService<ContentProvider>();
        _defaultFont = _contentProvider.Get<SpriteFont>("defaultFont");

        Root.BackgroundColor = new Color(50, 50, 75);

        // Title in the top-left corner; X/Y are honored because alignment defaults to Stretch.
        Root.Add(
            new UiText(_defaultFont, "Flow Lab")
            {
                X = 20,
                Y = 20,
                Scale = .75f,
                Color = Color.WhiteSmoke,
            }
        );

        _sceneWidget = new SavedSceneWidget(appServices, out var panel);
        _sceneWidget.BuildSceneList();
        Root.Add(panel);
    }

    public override void Dispose()
    {
        _sceneWidget.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }
}
