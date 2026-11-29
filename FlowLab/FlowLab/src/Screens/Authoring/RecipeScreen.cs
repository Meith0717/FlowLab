// FlowLab - RecipeScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using FlowLab.Authoring;
using FlowLab.Core;
using FlowLab.Geometry.Meshes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Authoring;

public class RecipeScreen(GameServiceContainer appServices, Scene scene)
    : UiScreen(appServices, false, true)
{
    private readonly MeshManager _meshManager = appServices.GetService<MeshManager>();
    private readonly SceneEditor _sceneEditor = scene.SceneEditor;
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();

    public override void Initialize()
    {
        _screenManager.EffectEnabled = true;

        var contentProvider = appServices.GetService<ContentProvider>();
        var font = contentProvider.Get<SpriteFont>("defaultFont");
        var leftArrow = contentProvider.Get<Texture2D>("arrowL");
        var rightArrow = contentProvider.Get<Texture2D>("arrowR");

        // Dim the scene behind the dialog.
        Root.BackgroundColor = new Color(0, 0, 0, 120);

        var dialog = new UiContainer
        {
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Width = 560,
            Height = 360,
            BackgroundColor = new Color(50, 50, 75),
        };
        Root.Add(dialog);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = 1,
            RelHeight = 1,
            Gap = .04f,
        };
        dialog.Add(content);

        content.Add(
            new UiText(font, "Add Blueprint")
            {
                LayoutWeight = .16f,
                AlignH = UiAlign.Center,
                AlignV = UiAlign.Center,
                Scale = .3f,
                Color = Color.White,
            }
        );

        var particleTypeSelector = new UiVariableSelector<ParticleType>(
            leftArrow,
            rightArrow,
            font,
            Enum.GetValues<ParticleType>()
        )
        {
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
            ArrowScale = .9f,
            LabelScale = .15f,
            LabelColor = Color.White,
        };
        content.Add(Row(font, "Particle Type:", particleTypeSelector));

        var meshSelector = new UiVariableSelector<string>(
            leftArrow,
            rightArrow,
            font,
            [.. _meshManager.LoadedMeshes]
        )
        {
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
            ArrowScale = .9f,
            LabelScale = .15f,
            LabelColor = Color.White,
        };
        content.Add(Row(font, "Mesh:", meshSelector));

        content.Add(new UiContainer { LayoutWeight = 1f }); // spacer pushes the buttons to the bottom

        var buttons = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .18f, Gap = .05f };
        content.Add(buttons);

        var cancelButton = new UiButton(null, font, "Cancel")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        cancelButton.Clicked += _ => _screenManager.PopScreen();
        buttons.Add(cancelButton);

        var addButton = new UiButton(null, font, "Add")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            LabelColor = Color.WhiteSmoke,
        };
        addButton.Clicked += _ =>
        {
            _sceneEditor.AddBlueprint(meshSelector.Value, particleTypeSelector.Value);
            _screenManager.PopScreen();
        };
        buttons.Add(addButton);
    }

    public override void Dispose()
    {
        _screenManager.EffectEnabled = false;
        base.Dispose();
    }

    /// <summary>Row with a left-aligned label taking a third of the width and the control filling the rest.</summary>
    private static UiBox Row(SpriteFont font, string label, UiElement control)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .16f, Gap = .04f };
        row.Add(
            new UiText(font, label)
            {
                LayoutWeight = 1f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .15f,
                Color = Color.White,
            }
        );
        control.LayoutWeight = 2f;
        row.Add(control);
        return row;
    }
}
