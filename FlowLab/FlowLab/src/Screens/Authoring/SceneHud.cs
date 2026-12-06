// FlowLab - SceneHud.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using System;
using System.Collections.Generic;
using System.Globalization;
using FlowLab.Configs;
using FlowLab.Core;
using FlowLab.Core.Geometry.Meshes;
using FlowLab.Core.Scenes;
using FlowLab.Rendering;
using FlowLab.Scenes;
using FlowLab.Screens.Testing;
using FlowLab.Screens.Widgets;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Input;
using MonoKit.App.Screens;
using MonoKit.App.Ui;
using Vector3 = System.Numerics.Vector3;

namespace FlowLab.Screens.Authoring;

public class SceneHud(
    GameServiceContainer appServices,
    SceneHost sceneHost,
    SceneScreen sceneScreen
) : UiScreen(appServices, true, true)
{
    private readonly GameServiceContainer _appServices = appServices;
    private readonly MeshManager _meshManager = appServices.GetService<MeshManager>();
    private readonly Dictionary<SceneEditor.TransformationMode, UiButton> _modeButtons = [];
    private readonly SceneLibrary _sceneLibrary = appServices.GetService<SceneLibrary>();
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();

    private ContentProvider _contentProvider;
    private UiTextEntry _densityEntry;
    private SpriteFont _font;

    private int _lastBakeCount;
    private int _lastSelectedIndex = -2;
    private UiVariableSelector<string> _meshSelector;
    private Texture2D _panelTexture;
    private TopBarWidget _topBar;
    private UiVariableSelector<ParticleType> _typeSelector;

    public override void Initialize()
    {
        _screenManager.EffectEnabled = false;

        _contentProvider = _appServices.GetService<ContentProvider>();
        _font = _contentProvider.Get<SpriteFont>("defaultFont");
        var graphics = _appServices.GetService<GraphicsDevice>();
        _panelTexture = ProceduralTextures.RoundedRect(graphics, 350, 700, 12);

        _topBar = new TopBarWidget(_appServices, out var bar);
        Root.Add(bar);

        var fileMenu = _topBar.AddMenu("Scene");
        fileMenu.AddEntry("Save", () => _sceneLibrary.Save(sceneHost.Data));
        fileMenu.AddEntry(
            "Settings",
            () => _screenManager.AddScreen(new SettingsScreen(_appServices))
        );
        fileMenu.AddEntry("Close", () => _screenManager.PopScreenAndAbove(sceneScreen));

        var particleMenu = _topBar.AddMenu("Particles");
        particleMenu.AddEntry("Build", () => _lastBakeCount = sceneHost.Bake());
        particleMenu.AddEntry(
            "Clear",
            () =>
            {
                sceneHost.ClearBake();
                _lastBakeCount = 0;
            }
        );
        particleMenu.AddEntry(
            "Test",
            () =>
                _screenManager.AddScreen(
                    new TestScreen(_appServices, sceneHost.Data, sceneScreen.Host.Camera3D!)
                )
        );

        _topBar.AddSpacer(17f);
        AddSidePanel(_font, _contentProvider);
    }

    public override void Update(
        double elapsedMilliseconds,
        InputHandler inputHandler,
        float uiScale
    )
    {
        base.Update(elapsedMilliseconds, inputHandler, uiScale);

        foreach (var (mode, button) in _modeButtons)
            button.TextureIdleColor =
                mode == sceneHost.SceneEditor.Mode ? Color.Orange : Color.White;

        if (sceneHost.SceneEditor.SelectedIndex == _lastSelectedIndex)
            return;

        _lastSelectedIndex = sceneHost.SceneEditor.SelectedIndex;
        RefreshSelectionControls();
    }

    public override void Dispose()
    {
        _topBar.Dispose();
        _panelTexture.Dispose();
        _screenManager.EffectEnabled = true;
        base.Dispose();
    }

    private SceneObject SelectedBlueprint()
    {
        return sceneHost.SceneEditor.TryGetSelected(out var blueprint) ? blueprint : null;
    }

    private static string VectorText(Vector3 vector)
    {
        return $"({vector.X:0.#}, {vector.Y:0.#}, {vector.Z:0.#})";
    }

    private void AddSidePanel(SpriteFont font, ContentProvider contentProvider)
    {
        var panel = new UiContainer
        {
            BackgroundTexture = _panelTexture,
            X = 5,
            AlignV = UiAlign.Center,
            Width = 300,
            Height = 600,
            Draggable = true,
            BackgroundColor = new Color(ScreenConfig.PanelLayer1, 220),
        };
        Root.Add(panel);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = .9f,
            RelHeight = .95f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Gap = .02f,
        };
        panel.Add(content);

        content.Add(SectionLabel(font, "Available Meshes"));
        AddMeshPickerRow(content, font, contentProvider);

        content.Add(SectionLabel(font, "Placed Meshes"));
        AddSelectionNavRow(content, contentProvider);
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
        AddModeButtons(content, contentProvider);
        AddStatsLabel(content, font);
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
            sceneHost.SceneEditor.AddBlueprint(_meshSelector.Value, ParticleType.Fluid);
        row.Add(addButton);
    }

    private void AddSelectionNavRow(UiBox content, ContentProvider contentProvider)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f, Gap = .04f };
        content.Add(row);

        row.Add(
            IconButton(
                contentProvider.Get<Texture2D>("arrowL"),
                sceneHost.SceneEditor.PrevSelection
            )
        );
        row.Add(
            IconButton(
                contentProvider.Get<Texture2D>("trash"),
                sceneHost.SceneEditor.RemoveSelected
            )
        );
        row.Add(
            IconButton(
                contentProvider.Get<Texture2D>("arrowR"),
                sceneHost.SceneEditor.NextSelection
            )
        );
    }

    private void AddTypeRow(UiBox content, SpriteFont font, ContentProvider contentProvider)
    {
        _typeSelector = new UiVariableSelector<ParticleType>(
            contentProvider.Get<Texture2D>("arrowL"),
            contentProvider.Get<Texture2D>("arrowR"),
            font,
            [ParticleType.Fluid, ParticleType.StaticBoundary]
        )
        {
            LayoutWeight = 5f,
            LabelScale = .13f,
            LabelColor = Color.WhiteSmoke,
        };
        _typeSelector.ValueChanged += type =>
        {
            if (sceneHost.SceneEditor.TryGetSelected(out var blueprint))
                blueprint.ParticleType = type;
        };
        content.Add(Row(font, "Type", _typeSelector));
    }

    private void AddDensityRow(UiBox content, SpriteFont font)
    {
        _densityEntry = new UiTextEntry(font)
        {
            LayoutWeight = 2f,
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
            if (sceneHost.SceneEditor.TryGetSelected(out var blueprint))
                blueprint.RestDensity = density;
        };
        content.Add(Row(font, "Density:", _densityEntry));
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
                    $"Blueprints: {sceneHost.Data.ObjectsCount}   Particles: {FormatCount(_lastBakeCount)}",
            }
        );
    }

    private void RefreshSelectionControls()
    {
        if (!sceneHost.SceneEditor.TryGetSelected(out var blueprint))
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
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f };
        row.Add(
            new UiText(font, label)
            {
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .13f,
                Color = Color.WhiteSmoke,
            }
        );
        row.Add(control);
        return row;
    }

    private static UiText SectionLabel(SpriteFont font, string text)
    {
        return new UiText(font, text)
        {
            LayoutWeight = .06f,
            AlignH = UiAlign.Start,
            AlignV = UiAlign.Start,
            Scale = .2f,
            Color = Color.WhiteSmoke,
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

    private void AddModeButtons(UiBox content, ContentProvider contentProvider)
    {
        var row = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .12f, Gap = .04f };
        content.Add(row);

        AddModeButton(
            row,
            contentProvider,
            "translate",
            SceneEditor.TransformationMode.Translation
        );
        AddModeButton(row, contentProvider, "rotate", SceneEditor.TransformationMode.Rotation);
        AddModeButton(row, contentProvider, "scale", SceneEditor.TransformationMode.Scale);
    }

    private void AddModeButton(
        UiBox row,
        ContentProvider contentProvider,
        string texture,
        SceneEditor.TransformationMode mode
    )
    {
        var button = new UiButton(contentProvider.Get<Texture2D>(texture))
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
        };
        button.Clicked += _ => sceneHost.SceneEditor.SetMode(mode);
        _modeButtons[mode] = button;
        row.Add(button);
    }
}
