// FlowLab - SceneHud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Authoring;
using FlowLab.Input;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.App.Ui;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Screens.Authoring;

public class SceneHud(GameServiceContainer appServices, Scene scene)
    : UiScreen(appServices, true, true)
{
    private readonly GameServiceContainer _appServices = appServices;
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();
    private int _lastBakeCount;

    public override void Initialize()
    {
        _screenManager.EffectEnabled = false;

        var contentProvider = _appServices.GetService<ContentProvider>();
        var defaultFont = contentProvider.Get<SpriteFont>("defaultFont");

        AddInspector(defaultFont);
        AddActionBar(contentProvider);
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
            scene.SceneEditor.SetMode(SceneEditor.TransformationMode.Translation);
        if (inputHandler.HasAction((byte)ActionTypes.SelectRotation))
            scene.SceneEditor.SetMode(SceneEditor.TransformationMode.Rotation);
        if (inputHandler.HasAction((byte)ActionTypes.SelectScale))
            scene.SceneEditor.SetMode(SceneEditor.TransformationMode.Scale);
        if (inputHandler.HasAction((byte)ActionTypes.SwitchTransformationState))
            scene.SceneEditor.CycleTransformationMode();

        if (inputHandler.HasAction((byte)ActionTypes.IncreaseX))
            scene.SceneEditor.Move(SceneEditor.Axis.X, 1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseX))
            scene.SceneEditor.Move(SceneEditor.Axis.X, -1);
        if (inputHandler.HasAction((byte)ActionTypes.IncreaseY))
            scene.SceneEditor.Move(SceneEditor.Axis.Y, 1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseY))
            scene.SceneEditor.Move(SceneEditor.Axis.Y, -1);
        if (inputHandler.HasAction((byte)ActionTypes.IncreaseZ))
            scene.SceneEditor.Move(SceneEditor.Axis.Z, 1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseZ))
            scene.SceneEditor.Move(SceneEditor.Axis.Z, -1);

        if (inputHandler.HasAction((byte)ActionTypes.IncreaseScale))
            scene.SceneEditor.ScaleUniform(1);
        if (inputHandler.HasAction((byte)ActionTypes.DecreaseScale))
            scene.SceneEditor.ScaleUniform(-1);
    }

    public override void Dispose()
    {
        _screenManager.EffectEnabled = true;
        base.Dispose();
    }

    private MeshRecipe SelectedBlueprint()
    {
        return scene.SceneEditor.TryGetSelected(out var blueprint) ? blueprint : null;
    }

    private static string VectorText(Vector3 vector)
    {
        return $"({vector.X:0.#}, {vector.Y:0.#}, {vector.Z:0.#})";
    }

    private void AddInspector(SpriteFont font)
    {
        var panel = new UiContainer
        {
            RelX = .76f,
            RelY = .04f,
            RelWidth = .22f,
            RelHeight = .36f,
            BackgroundColor = new Color(30, 30, 55, 220),
        };
        Root.Add(panel);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = 1,
            RelHeight = 1,
            Gap = .02f,
        };
        panel.Add(content);

        content.Add(
            new UiText(font, "Inspector")
            {
                LayoutWeight = .18f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .15f,
                Color = Color.White,
            }
        );

        AddReadout(
            content,
            font,
            () =>
                SelectedBlueprint() is { } b
                    ? $"Translation  {VectorText(b.Translation)}"
                    : "Translation  -"
        );
        AddReadout(
            content,
            font,
            () =>
                SelectedBlueprint() is { } b
                    ? $"Rotation     {VectorText(b.Rotation)}"
                    : "Rotation     -"
        );
        AddReadout(
            content,
            font,
            () =>
                SelectedBlueprint() is { } b
                    ? $"Scale        {VectorText(b.Scale)}"
                    : "Scale        -"
        );
        AddReadout(
            content,
            font,
            () => SelectedBlueprint() is { } b ? $"Type         {b.ParticleType}" : "Type         -"
        );
        AddReadout(
            content,
            font,
            () =>
                SelectedBlueprint() is { } b
                    ? $"RestDensity  {b.RestDensity:0.##}"
                    : "RestDensity  -"
        );

        var cycleTypeButton = new UiButton(null, font, "Cycle type")
        {
            LayoutWeight = .22f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.White,
        };
        cycleTypeButton.Clicked += _ => scene.SceneEditor.CycleSelectedParticleType();
        content.Add(cycleTypeButton);
    }

    private static void AddReadout(UiBox content, SpriteFont font, Func<string> provider)
    {
        content.Add(
            new UiText(font)
            {
                LayoutWeight = 1f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .13f,
                Color = Color.White,
                TextProvider = provider,
            }
        );
    }

    private void AddActionBar(ContentProvider contentProvider)
    {
        var bar = new UiBox(UiOrientation.Horizontal)
        {
            RelX =  .03f,
            RelY = .9f,
            RelWidth = .94f,
            RelHeight = .08f,
            Gap = .02f,
        };
        Root.Add(bar);

        bar.Add(
            IconButton(
                contentProvider.Get<Texture2D>("add"),
                () => _screenManager.AddScreen(new RecipeScreen(_appServices, scene))
            )
        );
        bar.Add(
            IconButton(contentProvider.Get<Texture2D>("minus"), scene.SceneEditor.RemoveSelected)
        );
        bar.Add(
            IconButton(contentProvider.Get<Texture2D>("arrowL"), scene.SceneEditor.PrevSelection)
        );
        bar.Add(
            IconButton(contentProvider.Get<Texture2D>("arrowR"), scene.SceneEditor.NextSelection)
        );
        bar.Add(
            IconButton(contentProvider.Get<Texture2D>("build"), () => _lastBakeCount = scene.Bake())
        );
        bar.Add(IconButton(contentProvider.Get<Texture2D>("eraser"), scene.ClearBake));
    }

    private static UiButton IconButton(Texture2D texture, Action onClick)
    {
        var button = new UiButton(texture)
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        button.Clicked += _ => onClick();
        return button;
    }

    private void AddHintLine(SpriteFont font)
    {
        Root.Add(
            new UiText(font)
            {
                RelY = .85f,
                AlignH = UiAlign.Center,
                Scale = .12f,
                Color = new Color(255, 255, 255, 130),
                TextProvider = () =>
                    "1/2/3 or RightCtrl: mode - Left/Right: X - PgUp/PgDn: Y - Up/Down: Z - I/K: scale - WASD/QE: camera - Esc: back",
            }
        );
    }
}
