// FlowLab - SceneScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Authoring;
using FlowLab.Core.Configs;
using FlowLab.Geometry;
using FlowLab.Geometry.Meshes;
using FlowLab.Input;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Core.IO;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.Game;
using MonoKit.Game.Screens;

namespace FlowLab.Screens.Authoring;

public class SceneScreen : GameScreen
{
    private static readonly SimConfig Config = new(1);

    private readonly Scene _scene;
    private readonly GameServiceContainer _services;

    public SceneScreen(GameServiceContainer services)
        : base(services, RuntimeDimension.ThreeD)
    {
        var graphics = services.GetService<GraphicsDevice>();
        var pathService = services.GetService<PathService>();
        var contentProvider = services.GetService<ContentProvider>();
        
        _scene = new Scene(graphics, Host.World, Config, new SceneData("Test Scene"));
        _services = services;
        
        var world = Host.World;
        var camera3D = Host.Camera3D!;
        var particleShader = contentProvider.Get<Effect>("ParticleShader");
        world.AddSystem(new ParticleRenderingSystem(camera3D, graphics, particleShader));
        camera3D.AddBehaviour(new ZoomByMouse(1));
        camera3D.AddBehaviour(new MoveByMouse());

        var geometryModule = new MeshManager(pathService.GetPath(AppPaths.Models)).LoadContent();
        Host.Services.AddService(geometryModule);
        Host.Services.AddService(_scene);
    }

    public override void Initialize()
    {
        base.Initialize();
        var screenManager = _services.GetService<ScreenManager>();
        screenManager.AddScreen(new Hud(_services, Host.Services));
    }

    public override void Update(double elapsedMs, InputHandler inputHandler, float uiScale)
    {
        if (inputHandler.HasAction((byte)ActionTypes.Escape))
            _services.GetService<ScreenManager>().PopScreenAndAbove(this);

        base.Update(elapsedMs, inputHandler, uiScale);
        _scene.Update(Host.Camera3D!);
    }

    public override void Draw(SpriteBatch spriteBatch, GraphicsDevice graphicsDevice)
    {
        base.Draw(spriteBatch, graphicsDevice);

        var camera3D = Host.Camera3D!;
        _scene.Draw(camera3D);
    }

    public override void Dispose()
    {
        base.Dispose();
        _scene.Dispose();
    }
}
