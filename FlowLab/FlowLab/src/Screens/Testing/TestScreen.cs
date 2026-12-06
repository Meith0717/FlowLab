// FlowLab - TestScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Components;
using FlowLab.Core.Configs;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Scenes;
using FlowLab.Core.Systems;
using FlowLab.Input;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.Game;
using MonoKit.Game.Camera;
using MonoKit.Game.Screens;

namespace FlowLab.Screens.Testing;

public class TestScreen : GameScreen
{
    private static readonly SimConfig Config = new(1);

    private readonly GameServiceContainer _services;
    private readonly GridRenderer _gridRenderer;
    private readonly MeshManager _meshManager;
    private readonly SampledSceneReader _reader;
    private readonly SceneData _scene;
    private double _simTime;

    public TestScreen(GameServiceContainer services, SceneData scene, Camera3D editorCamera)
        : base(services, RuntimeDimension.ThreeD, false, false)
    {
        var graphics = services.GetService<GraphicsDevice>();
        var contentProvider = services.GetService<ContentProvider>();
        _meshManager = services.GetService<MeshManager>();

        var camera3D = Host.Camera3D!;
        camera3D.Position = editorCamera.Position;
        camera3D.AddBehaviour(new ZoomByMouse(1));

        var pitch = float.Asin(float.Clamp(editorCamera.Forward.Y, -1, 1));
        var yaw = float.Atan2(editorCamera.Forward.X, editorCamera.Forward.Z);
        camera3D.AddBehaviour(new MoveByMouse(yaw, pitch));

        var world = Host.World;
        world.AddSystem(new CachingAndDensitySystem(Config));
        world.AddSystem(new NonPressureSystem(Config));
        world.AddSystem(new WcPressureSystem(Config));
        world.AddSystem(new PressureAccelerationSystem(Config));
        world.AddSystem(new MovementSystem(Config));
        world.AddSystem(
            new ParticleRenderingSystem(
                camera3D,
                graphics,
                contentProvider.Get<Effect>("ParticleShader")
            )
        );
        _reader = new SampledSceneReader(world);

        _scene = scene;
        SpawnScene();

        _gridRenderer = new GridRenderer(graphics);
        _services = services;
    }

    public override void Initialize()
    {
        _services.GetService<ScreenManager>().AddScreen(new TestHud(_services, this));
        base.Initialize();
    }

    public double SimTime => _simTime;

    public void Reset()
    {
        SpawnScene();
    }

    public override void Update(double elapsedMs, InputHandler inputHandler, float uiScale)
    {
        base.Update(elapsedMs, inputHandler, uiScale);
        _simTime += Config.DeltaT;
    }

    public override void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        base.Draw(spriteBatch, graphicsDevice);
        _gridRenderer.Draw(Host.Camera3D!);
    }

    public override void Dispose()
    {
        _gridRenderer.Dispose();
        GC.SuppressFinalize(this);
        base.Dispose();
    }

    private void SpawnScene()
    {
        var sampled = new SceneBaker(_meshManager).Bake(_scene, Config.MaxParticleSize);
        _reader.Read(
            sampled,
            Config.MaxParticleSize,
            components => components.Add(new ParticleShaderData(Config.MaxParticleSize, 0))
        );
        _simTime = 0;
    }
}
