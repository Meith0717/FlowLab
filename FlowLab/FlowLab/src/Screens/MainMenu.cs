// FlowLab - MainMenu.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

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
    private const int RowHeightPx = 44;

    private UiScrollArea _sceneList = null!;
    private SpriteFont _defaultFont = null!;
    private ScreenManager _screenManager = null!;

    public override void Initialize()
    {
        var contentProvider = appServices.GetService<ContentProvider>();
        _defaultFont = contentProvider.Get<SpriteFont>("defaultFont");
        _screenManager = appServices.GetService<ScreenManager>();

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
            BackgroundColor = new Color(40, 40, 65),
        };
        Root.Add(panel);

        var panelContent = new UiVBox { RelWidth = 1, RelHeight = 1, Gap = .03f };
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
        var bottomBar = new UiHBox { RelY = .9f, RelWidth = 1, RelHeight = .08f };
        Root.Add(bottomBar);

        var createButton = new UiButton(null, _defaultFont, "Create new Scene")
        {
            LayoutWeight = .25f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            LabelScale = .2f,
            LabelColor = Color.WhiteSmoke,
        };
        createButton.Clicked += _ => _screenManager.AddScreen(new ConfigScreen(appServices));
        bottomBar.Add(createButton);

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
                    RelX = .05f,
                    RelY = .1f,
                    Scale = .15f,
                    Color = new Color(150, 150, 170),
                }
            );
            return;
        }

        // One tall column inside the scroll area; each row gets an equal-weight cell,
        // so rows span the full width regardless of their label length.
        var rows = new UiVBox { Height = entries.Count * RowHeightPx };
        _sceneList.Add(rows);

        foreach (var entry in entries)
            rows.Add(MakeSceneRow(entry));
    }

    private UiButton MakeSceneRow(SceneLibrary.Entry entry)
    {
        var data = entry.Data;
        var label =
            $"{data.Name}  |  created {data.CreatedAt:yyyy-MM-dd HH:mm}  |  edited {data.ModifiedAt:yyyy-MM-dd HH:mm}";
        if (!entry.AllMeshesResolved)
            label += $"  |  {entry.MissingMeshIds.Count} mesh(es) not found";

        var row = new UiButton(null, _defaultFont, label)
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
            LabelScale = .15f,
            LabelColor = entry.AllMeshesResolved ? Color.WhiteSmoke : Color.Orange,
        };
        row.Clicked += _ => _screenManager.AddScreen(new SceneScreen(appServices, data));
        return row;
    }
}
