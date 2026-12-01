// FlowLab - SceneHud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using System.Globalization;
using FlowLab.Authoring;
using FlowLab.Core;
using FlowLab.Geometry.Meshes;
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
    private readonly MeshManager _meshManager = appServices.GetService<MeshManager>();
    private readonly Dictionary<SceneEditor.TransformationMode, UiButton> _modeButtons = [];

    private ContentProvider _contentProvider;
    private SpriteFont _font;
    private UiVariableSelector<string> _meshSelector;
    private UiVariableSelector<ParticleType> _typeSelector;
    private UiTextEntry _densityEntry;
    private int _lastSelectedIndex = -2;

    private int _lastBakeCount;

    public override void Initialize()
    {
        _screenManager.EffectEnabled = false;

        _contentProvider = _appServices.GetService<ContentProvider>();
        _font = _contentProvider.Get<SpriteFont>("defaultFont");

        AddSidePanel(_font, _contentProvider);
        AddModeButtons(_font, _contentProvider);
    }

    public override void Update(
        double elapsedMilliseconds,
        InputHandler inputHandler,
        float uiScale
    )
    {
        base.Update(elapsedMilliseconds, inputHandler, uiScale);

        foreach (var (mode, button) in _modeButtons)
            button.LabelColor = mode == scene.SceneEditor.Mode ? Color.Orange : Color.WhiteSmoke;

        if (scene.SceneEditor.SelectedIndex != _lastSelectedIndex)
        {
            _lastSelectedIndex = scene.SceneEditor.SelectedIndex;
            RefreshSelectionControls();
        }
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

    private void AddSidePanel(SpriteFont font, ContentProvider contentProvider)
    {
        var panel = new UiContainer
        {
            RelX = .74f,
            RelY = .04f,
            RelWidth = .24f,
            RelHeight = .88f,
            BackgroundColor = new Color(30, 30, 55, 220),
        };
        Root.Add(panel);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = .95f,
            RelHeight = .95f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Gap = .02f,
        };
        panel.Add(content);

        content.Add(SectionLabel(font, "Available Meshes"));
        AddMeshPickerRow(content, font, contentProvider);

        content.Add(SectionLabel(font, "Placed Meshes"));
        AddSelectionNavRow(content, font, contentProvider);
        content.Add(SelectionLabel(font));
        AddTypeRow(content, font, contentProvider);
        AddDensityRow(content, font);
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
        AddStatsLabel(content, font);

        content.Add(SectionLabel(font, "Sampling"));
        AddSamplingRow(content, font, contentProvider);
    }

    private void AddMeshPickerRow(UiBox content, SpriteFont font, ContentProvider contentProvider)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f, Gap = .04f };
        content.Add(row);

        _meshSelector = new UiVariableSelector<string>(
            contentProvider.Get<Texture2D>("arrowL"),
            contentProvider.Get<Texture2D>("arrowR"),
            font,
            [.. _meshManager.LoadedMeshes]
        )
        {
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .13f,
            LabelColor = Color.WhiteSmoke,
        };
        row.Add(_meshSelector);

        var addButton = new UiButton(contentProvider.Get<Texture2D>("add"))
        {
            LayoutWeight = .12f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        addButton.Clicked += _ =>
            scene.SceneEditor.AddBlueprint(_meshSelector.Value, ParticleType.Fluid);
        row.Add(addButton);
    }

    private void AddSelectionNavRow(UiBox content, SpriteFont font, ContentProvider contentProvider)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f, Gap = .04f };
        content.Add(row);

        row.Add(
            IconButton(contentProvider.Get<Texture2D>("arrowL"), scene.SceneEditor.PrevSelection)
        );
        row.Add(
            IconButton(contentProvider.Get<Texture2D>("arrowR"), scene.SceneEditor.NextSelection)
        );
        row.Add(
            IconButton(contentProvider.Get<Texture2D>("trash"), scene.SceneEditor.RemoveSelected)
        );
    }

    private UiText SelectionLabel(SpriteFont font)
    {
        return new UiText(font)
        {
            LayoutWeight = .06f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            Scale = .13f,
            Color = Color.WhiteSmoke,
            TextProvider = () =>
                SelectedBlueprint() is { } blueprint
                    ? $"Selected: {blueprint.MeshId}  ({scene.SceneEditor.SelectedIndex + 1}/{scene.Data.RecipesCount})"
                    : "Nothing selected",
        };
    }

    private void AddTypeRow(UiBox content, SpriteFont font, ContentProvider contentProvider)
    {
        _typeSelector = new UiVariableSelector<ParticleType>(
            contentProvider.Get<Texture2D>("arrowL"),
            contentProvider.Get<Texture2D>("arrowR"),
            font,
            Enum.GetValues<ParticleType>()
        )
        {
            ArrowScale = .9f,
            LabelScale = .13f,
            LabelColor = Color.WhiteSmoke,
        };
        _typeSelector.ValueChanged += type =>
        {
            if (scene.SceneEditor.TryGetSelected(out var blueprint))
                blueprint.ParticleType = type;
        };
        content.Add(Row(font, "Type", _typeSelector));
    }

    private void AddDensityRow(UiBox content, SpriteFont font)
    {
        _densityEntry = new UiTextEntry(font)
        {
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            Scale = .13f,
            TextColor = Color.WhiteSmoke,
            Padding = 6,
        };
        _densityEntry.TextChanged += text =>
        {
            if (
                !float.TryParse(text, CultureInfo.InvariantCulture, out var density)
                || density <= 0
            )
                return;
            if (scene.SceneEditor.TryGetSelected(out var blueprint))
                blueprint.RestDensity = density;
        };
        content.Add(Row(font, "Density", _densityEntry));
    }

    private void AddStatsLabel(UiBox content, SpriteFont font)
    {
        content.Add(
            new UiText(font)
            {
                LayoutWeight = .06f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .13f,
                Color = new Color(255, 255, 255, 160),
                TextProvider = () =>
                    $"Blueprints: {scene.Data.RecipesCount}   Particles: {FormatCount(_lastBakeCount)}",
            }
        );
    }

    private void AddSamplingRow(UiBox content, SpriteFont font, ContentProvider contentProvider)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f, Gap = .04f };
        content.Add(row);

        var sampleButton = new UiButton(contentProvider.Get<Texture2D>("build"))
        {
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            LabelColor = Color.White,
        };
        sampleButton.Clicked += _ => _lastBakeCount = scene.Bake();
        row.Add(sampleButton);

        var clearButton = new UiButton(contentProvider.Get<Texture2D>("eraser"))
        {
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        clearButton.Clicked += _ =>
        {
            scene.ClearBake();
            _lastBakeCount = 0;
        };
        row.Add(clearButton);
    }

    private void RefreshSelectionControls()
    {
        if (!scene.SceneEditor.TryGetSelected(out var blueprint))
        {
            _typeSelector.Disabled = true;
            return;
        }

        _typeSelector.Disabled = false;
        _typeSelector.Value = blueprint.ParticleType;
        _densityEntry.Text = blueprint.RestDensity.ToString("0.##", CultureInfo.InvariantCulture);
    }

    private static UiBox Row(SpriteFont font, string label, UiElement control)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f, Gap = .04f };
        row.Add(
            new UiText(font, label)
            {
                LayoutWeight = 1f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .13f,
                Color = Color.WhiteSmoke,
            }
        );
        control.LayoutWeight = 2f;
        row.Add(control);
        return row;
    }

    private static UiText SectionLabel(SpriteFont font, string text)
    {
        return new UiText(font, text)
        {
            LayoutWeight = .06f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Center,
            Scale = .21f,
            Color = Color.White,
        };
    }

    private static void AddReadout(UiBox content, SpriteFont font, Func<string> provider)
    {
        content.Add(
            new UiText(font)
            {
                LayoutWeight = .06f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .13f,
                Color = Color.White,
                TextProvider = provider,
            }
        );
    }

    private static string FormatCount(int count)
    {
        return count switch
        {
            >= 1_000_000 => $"{count / 1_000_000.0:0.#}M",
            >= 1_000 => $"{count / 1_000.0:0.#}k",
            _ => count.ToString(),
        };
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

    private void AddModeButtons(SpriteFont font, ContentProvider contentProvider)
    {
        var row = new UiBox(UiOrientation.Horizontal)
        {
            RelX = .03f,
            RelY = .9f,
            RelWidth = .2f,
            RelHeight = .05f,
            Gap = .02f,
        };
        Root.Add(row);

        AddModeButton(
            row,
            font,
            contentProvider,
            "Move",
            SceneEditor.TransformationMode.Translation
        );
        AddModeButton(
            row,
            font,
            contentProvider,
            "Rotate",
            SceneEditor.TransformationMode.Rotation
        );
        AddModeButton(row, font, contentProvider, "Scale", SceneEditor.TransformationMode.Scale);
    }

    private void AddModeButton(
        UiBox row,
        SpriteFont font,
        ContentProvider contentProvider,
        string label,
        SceneEditor.TransformationMode mode
    )
    {
        var button = new UiButton(contentProvider.Get<Texture2D>("button"), font, label)
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            TextureScale = .75f,
            LabelColor = Color.WhiteSmoke,
        };
        button.Clicked += _ => scene.SceneEditor.SetMode(mode);
        _modeButtons[mode] = button;
        row.Add(button);
    }
}
