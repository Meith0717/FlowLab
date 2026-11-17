// FlowLab - Hud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using FlowLab.Authoring;
using FlowLab.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.App.Ui;
using MonoKit.Game.Gameplay;

namespace FlowLab.Screens.Authoring;

public class Hud(GameServiceContainer appServices, RuntimeContainer gameServices)
    : UiScreen(appServices, true, true)
{
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();
    private readonly GameServiceContainer _appServices = appServices;
    private readonly SceneEditor _sceneEditor = gameServices.Get<SceneEditor>();
    private readonly SceneBaker _sceneBaker = gameServices.Get<SceneBaker>();

    public override void Initialize()
    {
        _screenManager.EffectEnabled = false;

        var contentProvider = _appServices.GetService<ContentProvider>();
        var defaultFont = contentProvider.Get<SpriteFont>("defaultFont");
        var lastBakeCount = 0;

        var modeText = new UiText(defaultFont)
        {
            Y = 10,
            Scale = .15f,
            Align = Align.N,
            Color = Color.White,
        };
        modeText.TextProvider = () => $"Mode: {_sceneEditor.Mode}";
        UiRoot.Add(modeText);

        var feedbackText = new UiText(defaultFont)
        {
            Y = 35,
            Scale = .13f,
            Align = Align.N,
            Color = Color.White,
        };
        feedbackText.TextProvider = () =>
            lastBakeCount > 0 ? $"Baked {lastBakeCount} particles" : "";
        UiRoot.Add(feedbackText);

        var newMeshButton = new UiButton.Text()
        {
            UiText = new UiText(defaultFont, "Add") { Scale = .15f, Align = Align.Center },
            Align = Align.SW,
            HSpace = 20,
            VSpace = 20,
            OnClickAction = () =>
                _screenManager.AddScreen(new AddBlueprintScreen(_appServices, gameServices)),
        };
        UiRoot.Add(newMeshButton);

        var selectNextButton = new UiButton.Text()
        {
            UiText = new UiText(defaultFont, "Select next") { Scale = .15f, Align = Align.Center },
            Align = Align.S,
            HSpace = 20,
            VSpace = 20,
            OnClickAction = _sceneEditor.NextSelection,
        };
        UiRoot.Add(selectNextButton);

        var sampleButton = new UiButton.Text()
        {
            UiText = new UiText(defaultFont, "Sample") { Scale = .15f, Align = Align.Center },
            Align = Align.SE,
            HSpace = 20,
            VSpace = 20,
            OnClickAction = () =>
                lastBakeCount = _sceneBaker.Bake(_sceneEditor.Blueprints),
        };
        UiRoot.Add(sampleButton);
    }

    public override void Update(
        double elapsedMilliseconds,
        InputHandler inputHandler,
        float uiScale
    )
    {
        base.Update(elapsedMilliseconds, inputHandler, uiScale);

        if (inputHandler.HasAction((byte)ActionTypes.SwitchTransformationState))
            _sceneEditor.CycleTransformationMode();

        if (inputHandler.HasAction((byte)ActionTypes.IncreaseX))
            _sceneEditor.Move(SceneEditor.Axis.X, 1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseX))
            _sceneEditor.Move(SceneEditor.Axis.X, -1);
        if (inputHandler.HasAction((byte)ActionTypes.IncreaseY))
            _sceneEditor.Move(SceneEditor.Axis.Y, 1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseY))
            _sceneEditor.Move(SceneEditor.Axis.Y, -1);
        if (inputHandler.HasAction((byte)ActionTypes.IncreaseZ))
            _sceneEditor.Move(SceneEditor.Axis.Z, 1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseZ))
            _sceneEditor.Move(SceneEditor.Axis.Z, -1);

        if (inputHandler.HasAction((byte)ActionTypes.IncreaseScale))
            _sceneEditor.ScaleUniform(1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseScale))
            _sceneEditor.ScaleUniform(-1);
    }

    public override void Dispose()
    {
        _screenManager.EffectEnabled = true;
        base.Dispose();
    }
}
