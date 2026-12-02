// FlowLab - FlowLab.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.IO;
using FlowLab.Configs;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Effects;
using FlowLab.Input;
using FlowLab.Scenes;
using FlowLab.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App;
using MonoKit.App.Content;
using MonoKit.App.Core.IO;
using MonoKit.App.Display;
using MonoKit.App.Display;
using MonoKit.App.Input.Listeners;

namespace FlowLab;

public class FlowLab : Game
{
    private readonly AppHost _appHost;
    private SpriteBatch _spriteBatch;

    public FlowLab()
    {
        var graphics = new GraphicsDeviceManager(this);
        graphics.PreferredBackBufferHeight = 1080;
        graphics.PreferredBackBufferWidth = 1920;

        _appHost = new AppHost(this, graphics)
        {
            PathService = new PathService("FlowLab", Environment.SpecialFolder.MyDocuments),
        };

        Content.RootDirectory = "Content";
        IsMouseVisible = true;
    }

    protected override void Initialize()
    {
        var pathService = _appHost.PathService;
        pathService.RegisterPath(AppPaths.Models, "Models");
        pathService.RegisterPath(AppPaths.Scenes, "Scenes");
        pathService.RegisterPath(AppPaths.Config, "Config");

        var meshManager = new MeshManager(pathService.GetPath(AppPaths.Models)).LoadContent();
        Services.AddService(meshManager);
        Services.AddService(new SceneLibrary(pathService.GetPath(AppPaths.Scenes), meshManager));

        var userConfigStore = new UserConfigStore(
            Path.Combine(pathService.GetPath(AppPaths.Config), "userconfig.json")
        );
        Services.AddService(userConfigStore);
        var userConfig = userConfigStore.Config;
        _appHost.DisplayController.ApplySettings(
            new DisplaySettings(userConfig.WindowMode, userConfig.FpsCap, false)
        );
        _appHost.DisplayController.SetVirtualResolution(
            ScreenConfig.UiBaseWidth / userConfig.UiScale,
            ScreenConfig.UiBaseHeight / userConfig.UiScale
        );

        var inputHandler = _appHost.InputHandler;
        inputHandler
            .RegisterDevice(new MouseListener(InputBindings.MouseBindings))
            .RegisterDevice(new KeyboardListener(InputBindings.KeyBindings));

        base.Initialize();

        _appHost.Initialize(GraphicsDevice);

        var gaussianBlurShader = _appHost.ContentProvider.Get<Effect>("GaussianBlur");
        _appHost.ScreenManager.PostProcessingEffect = new BlurEffect(gaussianBlurShader);
        _appHost.ScreenManager.AddScreen(new MainMenu(Services));
    }

    protected override void LoadContent()
    {
        _spriteBatch = new SpriteBatch(GraphicsDevice);
        ContentLoader // TODO add content
            .Create(Content)
            .RegisterContentDirectory<Effect>(ContentLayout.Effects)
            .RegisterContentDirectory<SpriteFont>(ContentLayout.Fonts)
            .RegisterContentDirectory<Texture2D>(ContentLayout.Textures)
            .LoadAll(_appHost.ContentProvider);
    }

    protected override void Update(GameTime gameTime)
    {
        _appHost.Update(gameTime, GraphicsDevice);
        if (_appHost.InputHandler.HasAction((byte)ActionTypes.Escape))
            _appHost.ScreenManager.Exit();
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.DodgerBlue);
        _appHost.Draw(gameTime, GraphicsDevice, _spriteBatch);
        base.Draw(gameTime);
    }
}
