// FlowLab - Hud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Numerics;
using FlowLab.Authoring;
using FlowLab.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.App.Ui;
using MonoKit.Game.Gameplay;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Screens.Authoring;

public class Hud(GameServiceContainer appServices, RuntimeContainer gameServices)
    : UiScreen(appServices, true, true)
{
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();
    private readonly GameServiceContainer _appServices = appServices;
    private readonly SceneEditor _sceneEditor = gameServices.Get<SceneEditor>();
    private readonly SceneBaker _sceneBaker = gameServices.Get<SceneBaker>();
    private int _lastBakeCount;

    public override void Initialize()
    {
        _screenManager.EffectEnabled = false;

        var contentProvider = _appServices.GetService<ContentProvider>();
        var defaultFont = contentProvider.Get<SpriteFont>("defaultFont");

        AddInfoBar(defaultFont);
        AddActionBar(defaultFont, contentProvider);
        AddHintLine(defaultFont);
    }

    public override void Update(
        double elapsedMilliseconds,
        InputHandler inputHandler,
        float uiScale
    )
    {
        base.Update(elapsedMilliseconds, inputHandler, uiScale);

        if (inputHandler.HasAction((byte)ActionTypes.SelectTranslation))
            _sceneEditor.SetMode(SceneEditor.TransformationMode.Translation);
        if (inputHandler.HasAction((byte)ActionTypes.SelectRotation))
            _sceneEditor.SetMode(SceneEditor.TransformationMode.Rotation);
        if (inputHandler.HasAction((byte)ActionTypes.SelectScale))
            _sceneEditor.SetMode(SceneEditor.TransformationMode.Scale);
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

    private Blueprint SelectedBlueprint() =>
        _sceneEditor.TryGetSelected(out var blueprint) ? blueprint : null;

    private static string VectorText(Vector3 vector) =>
        $"({vector.X:0.#}, {vector.Y:0.#}, {vector.Z:0.#})";

    private void AddInfoBar(SpriteFont font)
    {
        var modeText = new UiText(font)
        {
            Y = 10,
            Scale = .15f,
            Align = Align.NW,
            HSpace = 15,
            Color = Color.White,
        };
        modeText.TextProvider = () => $"Mode: {_sceneEditor.Mode}";
        UiRoot.Add(modeText);

        var selectionText = new UiText(font)
        {
            Y = 35,
            Scale = .15f,
            Align = Align.NW,
            HSpace = 15,
            Color = Color.White,
        };
        selectionText.TextProvider = () =>
            _sceneEditor.TryGetSelected(out var blueprint)
                ? $"Selected: {blueprint.MeshId} ({_sceneEditor.SelectedIndex + 1}/{_sceneEditor.Blueprints.Count}) · {blueprint.ParticleType}"
                : "No selection - add a blueprint";
        UiRoot.Add(selectionText);

        var bakeText = new UiText(font)
        {
            Y = 10,
            Scale = .15f,
            Align = Align.N,
            Color = Color.White,
        };
        bakeText.TextProvider = () => _lastBakeCount > 0 ? $"Baked {_lastBakeCount} particles" : "";
        UiRoot.Add(bakeText);
    }

    private void AddInspector(SpriteFont font)
    {
        var panel = new UiContainer
        {
            Width = 240,
            Height = 240,
            Align = Align.E,
            HSpace = 10,
            Color = new Color(30, 30, 55),
        };
        UiRoot.Add(panel);

        var title = new UiText(font, "Inspector")
        {
            Scale = .15f,
            Align = Align.NW,
            HSpace = 15,
            VSpace = 15,
            Color = Color.White,
        };
        panel.Add(title);

        AddReadout(
            panel,
            font,
            45,
            () =>
                SelectedBlueprint() is { } b
                    ? $"Translation  {VectorText(b.Translation)}"
                    : "Translation  -"
        );
        AddReadout(
            panel,
            font,
            70,
            () =>
                SelectedBlueprint() is { } b
                    ? $"Rotation     {VectorText(b.Rotation)}"
                    : "Rotation     -"
        );
        AddReadout(
            panel,
            font,
            95,
            () =>
                SelectedBlueprint() is { } b
                    ? $"Scale        {VectorText(b.Scale)}"
                    : "Scale        -"
        );
        AddReadout(
            panel,
            font,
            125,
            () => SelectedBlueprint() is { } b ? $"Type         {b.ParticleType}" : "Type         -"
        );
        AddReadout(
            panel,
            font,
            150,
            () =>
                SelectedBlueprint() is { } b
                    ? $"RestDensity  {b.RestDensity:0.##}"
                    : "RestDensity  -"
        );

        var cycleTypeButton = new UiButton.Text()
        {
            UiText = new UiText(font, "Cycle type") { Scale = .15f, Align = Align.Center },
            Align = Align.SW,
            HSpace = 15,
            VSpace = 15,
            OnClickAction = _sceneEditor.CycleSelectedParticleType,
        };
        panel.Add(cycleTypeButton);
    }

    private static void AddReadout(UiContainer panel, SpriteFont font, int y, Func<string> provider)
    {
        var readout = new UiText(font)
        {
            Y = y,
            Scale = .13f,
            Align = Align.NW,
            HSpace = 15,
            Color = Color.White,
        };
        readout.TextProvider = provider;
        panel.Add(readout);
    }

    private void AddActionBar(SpriteFont font, ContentProvider contentProvider)
    {
        var bar = new UiContainer
        {
            Align = Align.S,
            RelWidth = .9f,
            Height = 45,
            VSpace = 45,
        };
        UiRoot.Add(bar);

        var row = new UiHBox()
        {
            RelWidth = 1,
            RelHeight = 1,
            Gap = 0.02f,
        };

        var addButton = contentProvider.Get<Texture2D>("add");
        var minusButton = contentProvider.Get<Texture2D>("minus");
        var arrowLButton = contentProvider.Get<Texture2D>("arrowL");
        var arrowRButton = contentProvider.Get<Texture2D>("arrowR");
        var buildButton = contentProvider.Get<Texture2D>("build");
        var eraseButton = contentProvider.Get<Texture2D>("eraser");

        row.Add(
            new UiButton.Sprite(addButton)
            {
                OnClickAction = () =>
                    _screenManager.AddScreen(new AddBlueprintScreen(_appServices, gameServices)),
            }
        );
        row.Add(new UiButton.Sprite(minusButton) { OnClickAction = _sceneEditor.RemoveSelected });
        row.Add(new UiButton.Sprite(arrowLButton) { OnClickAction = _sceneEditor.PrevSelection });
        row.Add(new UiButton.Sprite(arrowRButton) { OnClickAction = _sceneEditor.NextSelection });
        row.Add(
            new UiButton.Sprite(buildButton)
            {
                OnClickAction = () => _lastBakeCount = _sceneBaker.Bake(_sceneEditor.Blueprints),
            }
        );
        row.Add(new UiButton.Sprite(eraseButton) { OnClickAction = _sceneBaker.Clear });

        bar.Add(row);
    }

    private void AddHintLine(SpriteFont font)
    {
        var hint = new UiText(font)
        {
            Scale = .12f,
            Align = Align.S,
            VSpace = 12,
            Color = new Color(255, 255, 255, 130),
        };
        hint.TextProvider = () =>
            "1/2/3 or RightCtrl: mode - Left/Right: X - PgUp/PgDn: Y - Up/Down: Z - I/K: scale - WASD/QE: camera - Esc: back";
        UiRoot.Add(hint);
    }
}
