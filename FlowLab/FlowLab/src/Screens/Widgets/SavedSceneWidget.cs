// FlowLab - SavedSceneWidget.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Configs;
using FlowLab.Core.Scenes;
using FlowLab.Rendering;
using FlowLab.Scenes;
using FlowLab.Screens.Authoring;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Widgets;

public class SavedSceneWidget : IDisposable
{
    private const int RowHeightPx = 60;

    private readonly GameServiceContainer _appServices;
    private readonly ContentProvider _contentProvider;
    private readonly SpriteFont _font;
    private readonly Texture2D _panelTexture;
    private readonly Texture2D _rowTexture;
    private readonly SceneLibrary _sceneLibrary;
    private readonly UiScrollArea _sceneList;
    private readonly ScreenManager _screenManager;

    public SavedSceneWidget(GameServiceContainer appServices, out UiContainer panel)
    {
        _appServices = appServices;
        _sceneLibrary = appServices.GetService<SceneLibrary>();
        _contentProvider = appServices.GetService<ContentProvider>();
        _screenManager = appServices.GetService<ScreenManager>();
        var graphics = _appServices.GetService<GraphicsDevice>();
        _font = _contentProvider.Get<SpriteFont>("defaultFont");

        _sceneLibrary.OnRefresh += BuildSceneList;

        _panelTexture = ProceduralTextures.RoundedRect(graphics, 600, 900, 12);
        _rowTexture = ProceduralTextures.RoundedRect(graphics, 580, RowHeightPx, 12);
        panel = new UiContainer
        {
            BackgroundTexture = _panelTexture,
            Width = 600,
            Height = 900,
            BackgroundColor = ScreenConfig.PanelLayer2,
        };

        var panelContent = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = .95f,
            RelHeight = .95f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        panel.Add(panelContent);

        var titleBox = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .1f };
        panelContent.Add(titleBox);

        titleBox.Add(
            new UiText(_font, "Scenes")
            {
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Start,
                Scale = .3f,
                Color = Color.WhiteSmoke,
            }
        );

        var addTexture = _contentProvider.Get<Texture2D>("add");
        var addButton = new UiButton(addTexture)
        {
            LayoutWeight = .1f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Start,
        };
        addButton.Clicked += _ => _screenManager.AddScreen(new NewSceneScreen(appServices));
        titleBox.Add(addButton);

        _sceneList = new UiScrollArea
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
        };
        panelContent.Add(_sceneList);

        BuildSceneList();
    }

    public void Dispose()
    {
        _rowTexture.Dispose();
        _panelTexture.Dispose();
        _sceneLibrary.OnRefresh -= BuildSceneList;
    }

    public void BuildSceneList()
    {
        _sceneList.Clear();
        var entries = _sceneLibrary.Entries;

        if (entries.Count == 0)
        {
            _sceneList.Add(
                new UiText(_font, "No saved scenes yet")
                {
                    AlignH = UiAlign.Start,
                    AlignV = UiAlign.Start,
                    Scale = .15f,
                    Color = Color.LightGray,
                }
            );
            return;
        }

        var rows = new UiBox(UiOrientation.Vertical)
        {
            Height = entries.Count * RowHeightPx,
            AlignH = UiAlign.Center,
            Gap = 0.1f,
        };
        _sceneList.Add(rows);

        foreach (var entry in entries)
            rows.Add(MakeSceneRow(entry));
    }

    private UiBox MakeSceneRow(SceneLibrary.Entry entry)
    {
        var data = entry.Data;
        var hBox = new UiBox(UiOrientation.Horizontal)
        {
            RelWidth = .9f,
            RelHeight = .9f,
            BackgroundColor = ScreenConfig.PanelLayer3,
            BackgroundTexture = _rowTexture,
            Gap = .05f,
        };

        var nameText = new UiText(_font, $"{data.Name}")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Scale = .2f,
            Color = Color.WhiteSmoke,
        };
        hBox.Add(nameText);

        var createText = new UiText(_font, $"{data.ModifiedAt:yyyy-MM-dd HH:mm}")
        {
            LayoutWeight = .4f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            Scale = .12f,
            Color = Color.WhiteSmoke,
        };
        hBox.Add(createText);

        var missingMTexture = _contentProvider.Get<Texture2D>("missingMeshes");
        var missingSprite = new UiButton(missingMTexture)
        {
            Visible = !entry.AllMeshesResolved,
            LayoutWeight = .4f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            TextureIdleColor = new Color(255, 200, 0),
        };
        missingSprite.Clicked += _ =>
            MessageBox.Show(
                "Missing meshes",
                $"{string.Join(", ", entry.MissingMeshIds)} could not be found.",
                ["OK"]
            );
        hBox.Add(missingSprite);

        var deleteTexture = _contentProvider.Get<Texture2D>("trash");
        var deleteButton = new UiButton(deleteTexture)
        {
            LayoutWeight = .15f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        deleteButton.Clicked += _ => _sceneLibrary.Delete(entry.Data);
        hBox.Add(deleteButton);

        var openTexture = _contentProvider.Get<Texture2D>("open");
        var openButton = new UiButton(openTexture)
        {
            LayoutWeight = .15f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        openButton.Clicked += _ => _screenManager.AddScreen(new SceneScreen(_appServices, data));
        hBox.Add(openButton);

        return hBox;
    }
}
