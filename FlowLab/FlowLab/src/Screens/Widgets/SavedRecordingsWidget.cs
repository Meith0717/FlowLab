// FlowLab - SavedRecordingsWidget.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Configs;
using FlowLab.Core;
using FlowLab.Core.Recordings;
using FlowLab.Screens.Recordings;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using FlowLab.Screens.Recordings;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Widgets;

public class SavedRecordingsWidget : IDisposable
{
    private const int RowHeightPx = 60;

    private readonly GameServiceContainer _appServices;
    private readonly ContentProvider _contentProvider;
    private readonly ScreenManager _screenManager;
    private readonly SpriteFont _font;
    private readonly Texture2D _panelTexture;
    private readonly Texture2D _rowTexture;
    private readonly RecordingLibrary _recordingLibrary;
    private readonly UiScrollArea _recordingList;

    public SavedRecordingsWidget(GameServiceContainer appServices, out UiContainer panel)
    {
        _appServices = appServices;
        _contentProvider = appServices.GetService<ContentProvider>();
        _screenManager = appServices.GetService<ScreenManager>();
        var graphics = _appServices.GetService<GraphicsDevice>();
        _font = _contentProvider.Get<SpriteFont>("defaultFont");

        _recordingLibrary = new RecordingLibrary(DataPaths.PathService.GetPath(DataPaths.Recordings));
        _recordingLibrary.OnRefresh += BuildRecordingList;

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

        panelContent.Add(
            new UiText(_font, "Recordings")
            {
                LayoutWeight = .1f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Start,
                Scale = .3f,
                Color = Color.WhiteSmoke,
            }
        );

        _recordingList = new UiScrollArea
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
        };
        panelContent.Add(_recordingList);

        BuildRecordingList();
    }

    public void Dispose()
    {
        _rowTexture.Dispose();
        _panelTexture.Dispose();
        _recordingLibrary.OnRefresh -= BuildRecordingList;
    }

    public void BuildRecordingList()
    {
        _recordingList.Clear();
        var entries = _recordingLibrary.Entries;

        if (entries.Count == 0)
        {
            _recordingList.Add(
                new UiText(_font, "No recordings yet")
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
        _recordingList.Add(rows);

        foreach (var entry in entries)
            rows.Add(MakeRecordingRow(entry));
    }

    private UiBox MakeRecordingRow(RecordingLibrary.Entry entry)
    {
        var header = entry.Header;
        var duration = TimeSpan.FromSeconds(header.FrameCount * header.RecordInterval);

        var hBox = new UiBox(UiOrientation.Horizontal)
        {
            RelWidth = .9f,
            RelHeight = .9f,
            BackgroundColor = ScreenConfig.PanelLayer3,
            BackgroundTexture = _rowTexture,
            Gap = .05f,
        };

        hBox.Add(
            new UiText(_font, header.SceneName)
            {
                LayoutWeight = 1f,
                AlignH = UiAlign.Center,
                AlignV = UiAlign.Center,
                Scale = .2f,
                Color = Color.WhiteSmoke,
            }
        );

        hBox.Add(
            new UiText(
                _font,
                $"{header.RecordingStart.ToLocalTime():yyyy-MM-dd HH:mm}  {duration:hh\\:mm\\:ss}"
            )
            {
                LayoutWeight = .6f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .12f,
                Color = Color.WhiteSmoke,
            }
        );

        var deleteTexture = _contentProvider.Get<Texture2D>("trash");
        var deleteButton = new UiButton(deleteTexture)
        {
            LayoutWeight = .15f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        deleteButton.Clicked += _ => _recordingLibrary.Delete(entry);
        hBox.Add(deleteButton);

        var openTexture = _contentProvider.Get<Texture2D>("open");
        var openButton = new UiButton(openTexture)
        {
            LayoutWeight = .15f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        openButton.Clicked += _ =>
            _appServices
                .GetService<ScreenManager>()
                .AddScreen(new RecordingScreen(_appServices, entry.Open()));
        hBox.Add(openButton);

        return hBox;
    }
}
