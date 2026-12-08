// FlowLab - RecordingHud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Configs;
using FlowLab.Core.Recordings;
using FlowLab.Core.Systems;
using FlowLab.Rendering;
using FlowLab.Screens.Widgets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Recordings;

public class RecordingHud(GameServiceContainer appServices, RecordingScreen recordingScreen)
    : UiScreen(appServices, true, true)
{
    private readonly GameServiceContainer _appServices = appServices;
    private readonly PlaybackSystem _playback = recordingScreen.Playback;
    private readonly UiSlider _frameSlider = new() { Height = 8 };
    private readonly ContentProvider _contentProvider = appServices.GetService<ContentProvider>();
    private readonly Texture2D _playTexture = appServices
        .GetService<ContentProvider>()
        .Get<Texture2D>("play");
    private readonly Texture2D _pauseTexture = appServices
        .GetService<ContentProvider>()
        .Get<Texture2D>("pause");
    private readonly Texture2D _panelTexture = ProceduralTextures.RoundedRect(
        appServices.GetService<GraphicsDevice>(),
        600,
        60,
        12
    );
    private TopBarWidget _topBar;
    private UiButton _pauseButton;

    public override void Initialize()
    {
        _topBar = new TopBarWidget(_appServices, out var bar);
        Root.Add(bar);

        _topBar.AddButton(
            "Close",
            () => _appServices.GetService<ScreenManager>().PopScreenAndAbove(recordingScreen)
        );
        _topBar.AddSpacer(25);

        // Bottom-centered playback panel: pause + scrub slider.
        var controlPanel = new UiContainer
        {
            BackgroundTexture = _panelTexture,
            Width = 600,
            Height = 60,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.End,
            Y = -10,
            BackgroundColor = ScreenConfig.PanelLayer2,
        };
        Root.Add(controlPanel);

        var controlContent = new UiBox(UiOrientation.Horizontal)
        {
            RelWidth = .92f,
            RelHeight = .8f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Gap = .04f,
        };
        controlPanel.Add(controlContent);

        _pauseButton = new UiButton(_pauseTexture)
        {
            LayoutWeight = .15f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        _pauseButton.Clicked += _ => TogglePlay();
        controlContent.Add(_pauseButton);

        controlContent.Add(_frameSlider);

        _frameSlider.ValueChanged += OnSliderInput;
    }

    private void TogglePlay()
    {
        if (_playback.IsPlaying)
        {
            _playback.Pause();
            _pauseButton.Texture = _playTexture;
        }
        else
        {
            _playback.Play();
            _pauseButton.Texture = _pauseTexture;
        }
    }

    private void OnSliderInput(float value)
    {
        var frames = _playback.Header.FrameCount;
        if (frames < 2)
            return;
        _playback.SeekTo((int)MathF.Round(value * (frames - 1)));
    }

    public override void Update(double elapsedMs, InputHandler inputHandler, float uiScale)
    {
        base.Update(elapsedMs, inputHandler, uiScale);

        var frames = _playback.Header.FrameCount;
        if (frames < 2)
            return;

        // While the user scrubs, the slider drives playback; otherwise it mirrors it.
        if (_frameSlider.IsHeld)
            return;
        _frameSlider.Value = (float)_playback.Frame / (frames - 1);
    }

    public override void Dispose()
    {
        _panelTexture.Dispose();
        _topBar.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }
}
