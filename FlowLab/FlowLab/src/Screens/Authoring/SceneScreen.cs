// FlowLab - SceneScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using FlowLab.Authoring;
using FlowLab.Core.Configs;
using FlowLab.Geometry.Meshes;
using FlowLab.Input;
using FlowLab.Rendering;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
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
    private readonly ScreenManager _screenManager;

    public SceneScreen(GameServiceContainer services)
        : base(services, RuntimeDimension.ThreeD)
    {
        var graphics = services.GetService<GraphicsDevice>();
        var contentProvider = services.GetService<ContentProvider>();
        var meshManager = services.GetService<MeshManager>();
        meshManager.LoadContent();

        _scene = new Scene(graphics, Host.World, Config, meshManager, new SceneData("Test Scene"));
        _screenManager = services.GetService<ScreenManager>();
        _services = services;

        var world = Host.World;
        var camera3D = Host.Camera3D!;
        var particleShader = contentProvider.Get<Effect>("ParticleShader");
        world.AddSystem(new ParticleRenderingSystem(camera3D, graphics, particleShader));
        camera3D.AddBehaviour(new ZoomByMouse(1));
        camera3D.AddBehaviour(new MoveByMouse());
    }

    public override void Initialize()
    {
        base.Initialize();
        _screenManager.AddScreen(new Hud(_services, _scene));
    }

    public override void Update(double elapsedMs, InputHandler inputHandler, float uiScale)
    {
        if (inputHandler.HasAction((byte)ActionTypes.Escape))
            _screenManager.PopScreenAndAbove(this);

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
