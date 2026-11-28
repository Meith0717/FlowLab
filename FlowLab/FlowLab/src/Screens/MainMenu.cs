// FlowLab - MainMenu.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Authoring;
using FlowLab.Screens.Authoring;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens;

public class MainMenu(GameServiceContainer appServices) : UiScreen(appServices)
{
    private const float RowHeight = .12f;
    private const float RowGap = .02f;

    private UiScrollArea _sceneList = null!;
    private SpriteFont _defaultFont = null!;
    private Texture2D _buttonTexture = null!;
    private ScreenManager _screenManager = null!;

    public override void Initialize()
    {
        var contentProvider = appServices.GetService<ContentProvider>();
        _defaultFont = contentProvider.Get<SpriteFont>("defaultFont");
        _buttonTexture = contentProvider.Get<Texture2D>("button");
        _screenManager = appServices.GetService<ScreenManager>();

        UiRoot.Color = new Color(50, 50, 75);

        var title = new UiText(_defaultFont, "Flow Lab")
        {
            Align = Align.NW,
            HSpace = 20,
            VSpace = 20,
            Color = Color.WhiteSmoke,
            Scale = .75f,
        };
        UiRoot.Add(title);

        var createNewSceneButton = new UiButton.Text
        {
            Align = Align.SW,
            HSpace = 20,
            VSpace = 20,
            UiText = new UiText(_defaultFont, "Create new Scene")
            {
                Align = Align.Center,
                Scale = .2f,
            },
            OnClickAction = () => _screenManager.AddScreen(new ConfigScreen(appServices)),
        };
        UiRoot.Add(createNewSceneButton);

        var sceneListPanel = new UiContainer
        {
            Align = Align.E,
            HSpace = 20,
            VSpace = 20,
            Width = 800,
            Height = 1000,
            Color = new Color(40, 40, 65),
        };
        UiRoot.Add(sceneListPanel);

        var sceneListTitle = new UiText(_defaultFont, "Saved Scenes")
        {
            RelX = .05f,
            RelY = .04f,
            Scale = .3f,
            Color = Color.WhiteSmoke,
        };
        sceneListPanel.Add(sceneListTitle);

        _sceneList = new UiScrollArea
        {
            RelX = .05f,
            RelY = .18f,
            RelWidth = .9f,
            RelHeight = .72f,
        };
        sceneListPanel.Add(_sceneList);

        var refreshButton = new UiButton.Text
        {
            Align = Align.SW,
            HSpace = 10,
            VSpace = 10,
            UiText = new UiText(_defaultFont, "Refresh") { Align = Align.Center, Scale = .15f },
            OnClickAction = RebuildSceneList,
        };
        sceneListPanel.Add(refreshButton);

        RebuildSceneList();
    }

    private void RebuildSceneList()
    {
        _sceneList.Clear();
        var entries = appServices.GetService<SceneLibrary>().Entries;

        if (entries.Count == 0)
        {
            _sceneList.Add(
                new UiText(_defaultFont, "No saved scenes yet")
                {
                    RelY = .1f,
                    HSpace = 10,
                    Scale = .15f,
                    Color = new Color(150, 150, 170),
                }
            );
            return;
        }

        for (var i = 0; i < entries.Count; i++)
            AddSceneRow(entries[i], i);
    }

    private void AddSceneRow(SceneLibrary.Entry entry, int index)
    {
        var data = entry.Data;
        var label =
            $"{data.Name}  |  created {data.CreatedAt:yyyy-MM-dd HH:mm}  |  edited {data.ModifiedAt:yyyy-MM-dd HH:mm}";
        if (!entry.AllMeshesResolved)
            label += $"  |  {entry.MissingMeshIds.Count} mesh(es) not found";

        var row = new UiButton.Text
        {
            RelY = index * (RowHeight + RowGap) + RowGap,
            RelWidth = 1,
            RelHeight = RowHeight,
            UiText = new UiText(_defaultFont, label)
            {
                Align = Align.Center,
                Scale = .15f,
                Color = entry.AllMeshesResolved ? Color.WhiteSmoke : Color.Orange,
            },
            OnClickAction = () => _screenManager.AddScreen(new SceneScreen(appServices, data)),
        };
        _sceneList.Add(row);
    }
}
