// FlowLab - RecordingScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Components;
using FlowLab.Core.Recordings;
using FlowLab.Core.Systems;
using FlowLab.Input;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.Game;
using MonoKit.Game.Screens;

namespace FlowLab.Screens.Recordings;

/// <summary>Plays back a recording in a loop; no HUD for now.</summary>
public class RecordingScreen : GameScreen
{
    private readonly GameServiceContainer _services;
    private readonly GridRenderer _gridRenderer;
    private readonly PlaybackSystem _playback;

    /// <summary>The playback driving this screen; used by the HUD.</summary>
    public PlaybackSystem Playback => _playback;

    public RecordingScreen(GameServiceContainer services, Recording recording)
        : base(services, RuntimeDimension.ThreeD, false, false)
    {
        _services = services;
        var graphics = services.GetService<GraphicsDevice>();
        var contentProvider = services.GetService<ContentProvider>();

        var camera3D = Host.Camera3D!;
        camera3D.Position = new Vector3(0, 80, 160);
        camera3D.AddBehaviour(new ZoomByMouse(1));
        camera3D.AddBehaviour(new MoveByMouse());

        var world = Host.World;
        _playback = new PlaybackSystem(
            recording,
            recording.Header.ParticleSize,
            components => components.Add(new ParticleShaderData(recording.Header.ParticleSize, 0))
        );
        world.AddSystem(_playback);
        world.AddSystem(
            new ParticleRenderingSystem(
                Host.Camera3D!,
                graphics,
                contentProvider.Get<Effect>("ParticleShader")
            )
        );

        _gridRenderer = new GridRenderer(graphics);
        _playback.Play();
        services.GetService<ScreenManager>().EffectEnabled = false;
    }

    public override void Initialize()
    {
        _services.GetService<ScreenManager>().AddScreen(new RecordingHud(_services, this));
        base.Initialize();
    }

    public override void Update(double elapsedMs, InputHandler inputHandler, float uiScale)
    {
        base.Update(elapsedMs, inputHandler, uiScale);

        // Loop: restart the recording when playback runs out.
        if (_playback.IsFinished)
            _playback.Play();
    }

    public override void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        base.Draw(spriteBatch, graphicsDevice);
        _gridRenderer.Draw(Host.Camera3D!);
    }

    public override void Dispose()
    {
        _services.GetService<ScreenManager>().EffectEnabled = true;
        _gridRenderer.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }
}
