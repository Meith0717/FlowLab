// FlowLab - MainMenu.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Linq;
using FlowLab.Authoring;
using FlowLab.Screens.Authoring;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;
using MessageBox = Microsoft.Xna.Framework.Input.MessageBox;

namespace FlowLab.Screens;

public class MainMenu(GameServiceContainer appServices) : UiScreen(appServices)
{
    private const int RowHeightPx = 60;
    private ContentProvider _contentProvider;
    private SpriteFont _defaultFont;

    private UiScrollArea _sceneList;
    private ScreenManager _screenManager;
    private SceneLibrary _sceneLibrary;

    public override void Initialize()
    {
        _contentProvider = appServices.GetService<ContentProvider>();
        _defaultFont = _contentProvider.Get<SpriteFont>("defaultFont");
        _screenManager = appServices.GetService<ScreenManager>();
        _sceneLibrary = appServices.GetService<SceneLibrary>();
        _sceneLibrary.OnRefresh += RebuildSceneList;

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

        // Saved-scenes panel docked to the right side.
        var panel = new UiContainer
        {
            RelX = .64f,
            RelY = .05f,
            RelWidth = .34f,
            RelHeight = .9f,
            BackgroundColor = Color.Transparent,
        };
        Root.Add(panel);

        var panelContent = new UiVBox
        {
            RelWidth = 1,
            RelHeight = 1,
            Gap = .03f,
        };
        panel.Add(panelContent);

        panelContent.Add(
            new UiText(_defaultFont, "Saved Scenes")
            {
                LayoutWeight = .08f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .3f,
                Color = Color.WhiteSmoke,
            }
        );

        _sceneList = new UiScrollArea
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
        };
        panelContent.Add(_sceneList);

        var refreshButton = new UiButton(null, _defaultFont, "Refresh")
        {
            LayoutWeight = .1f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        refreshButton.Clicked += _ => RebuildSceneList();
        panelContent.Add(refreshButton);

        // Bottom bar holding the create button, left-aligned.
        var bottomBar = new UiHBox
        {
            RelY = .9f,
            RelWidth = 1,
            RelHeight = .08f,
        };
        Root.Add(bottomBar);

        var createButton = new UiButton(null, _defaultFont, "Create new Scene")
        {
            LayoutWeight = .25f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            LabelScale = .2f,
            LabelColor = Color.WhiteSmoke,
        };
        createButton.Clicked += _ => _screenManager.AddScreen(new NewSceneScreen(appServices));
        bottomBar.Add(createButton);

        RebuildSceneList();
    }

    public override void Dispose()
    {
        _sceneLibrary.OnRefresh -= RebuildSceneList;
        GC.SuppressFinalize(this);
        base.Dispose();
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
                    RelX = .05f,
                    RelY = .1f,
                    Scale = .15f,
                    Color = new Color(150, 150, 170),
                }
            );
            return;
        }

        var rows = new UiBox(UiOrientation.Vertical)
        {
            Height = entries.Count * RowHeightPx,
            RelWidth = .95f,
            AlignH = UiAlign.Center,
        };
        _sceneList.Add(rows);

        foreach (var entry in entries)
            rows.Add(MakeSceneRow(entry));
    }

    private UiContainer MakeSceneRow(SceneLibrary.Entry entry)
    {
        var data = entry.Data;
        var hBox = new UiBox(UiOrientation.Horizontal) { RelWidth = .9f, RelHeight = .9f };

        var nameText = new UiText(_defaultFont, $"{data.Name}")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            Scale = .2f,
            Color = Color.WhiteSmoke,
        };
        hBox.Add(nameText);

        var createText = new UiText(_defaultFont, $"{data.ModifiedAt:yyyy-MM-dd HH:mm}")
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
        openButton.Clicked += _ => _screenManager.AddScreen(new SceneScreen(appServices, data));
        hBox.Add(openButton);

        return hBox;
    }
}
