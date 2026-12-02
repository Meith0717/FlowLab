// FlowLab - NewSceneScreen.cs
// Copyright (c) 2026 Thierry Meiers
// All rights reserved.
// AI-assisted development using Mistral Vibe Code;
// all output reviewed and adapted by the author.

using FlowLab.Configs;
using FlowLab.Core.Scenes;
using FlowLab.Rendering;
using FlowLab.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonoKit.App.Content;
using MonoKit.App.Screens;
using MonoKit.App.Ui;

namespace FlowLab.Screens.Authoring;

public class NewSceneScreen(GameServiceContainer appServices) : UiScreen(appServices, false, true)
{
    private readonly GameServiceContainer _appServices = appServices;
    private readonly ContentProvider _contentProvider = appServices.GetService<ContentProvider>();
    private readonly SceneLibrary _sceneLibrary = appServices.GetService<SceneLibrary>();
    private readonly ScreenManager _screenManager = appServices.GetService<ScreenManager>();
    private Texture2D _bgTexture;

    public override void Initialize()
    {
        var font = _contentProvider.Get<SpriteFont>("defaultFont");
        var buttonTexture = _contentProvider.Get<Texture2D>("button");
        var graphics = _appServices.GetService<GraphicsDevice>();
        _bgTexture = ProceduralTextures.RoundedRect(graphics, 550, 250, 12);

        var dialog = new UiContainer
        {
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Width = 520,
            Height = 250,
            BackgroundColor = ScreenConfig.PanelLayer3,
            BackgroundTexture = _bgTexture,
            Draggable = true,
        };
        Root.Add(dialog);

        var content = new UiBox(UiOrientation.Vertical)
        {
            RelWidth = .9f,
            RelHeight = .9f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Gap = .05f,
        };
        dialog.Add(content);

        content.Add(
            new UiText(font, "Create new Scene")
            {
                LayoutWeight = .3f,
                AlignH = UiAlign.Start,
                AlignV = UiAlign.Center,
                Scale = .3f,
                Color = Color.White,
            }
        );

        var nameLine = new UiBox(UiOrientation.Horizontal) { Height = 50, Gap = .05f };
        content.Add(nameLine);

        var nameText = new UiText(font, "Scene name:")
        {
            LayoutWeight = .33f,
            Scale = .15f,
            Color = Color.WhiteSmoke,
        };
        nameLine.Add(nameText);

        var nameEntry = new UiTextEntry(font)
        {
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Stretch,
            Scale = .15f,
            TextColor = Color.WhiteSmoke,
            Text = "Scene1",
            Padding = 8,
        };
        nameLine.Add(nameEntry);

        var infoText = new UiText(font)
        {
            LayoutWeight = .2f,
            AlignH = UiAlign.Center,
            AlignV = UiAlign.Center,
            Scale = .15f,
            Color = Color.Red,
        };
        content.Add(infoText);

        var buttons = new UiBox(UiOrientation.Horizontal) { LayoutWeight = .3f, Gap = .05f };
        content.Add(buttons);

        var cancelButton = new UiButton(buttonTexture, font, "Cancel")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            TextureScale = .5f,
            LabelColor = Color.WhiteSmoke,
        };
        cancelButton.Clicked += _ => _screenManager.PopScreen();
        buttons.Add(cancelButton);

        var startButton = new UiButton(buttonTexture, font, "Start")
        {
            LayoutWeight = 1f,
            AlignH = UiAlign.Stretch,
            AlignV = UiAlign.Center,
            LabelScale = .15f,
            TextureScale = .5f,
            LabelColor = Color.WhiteSmoke,
        };
        startButton.Clicked += _ =>
        {
            if (string.IsNullOrWhiteSpace(nameEntry.Text))
            {
                infoText.Text = "Entry can't be empty.";
                return;
            }

            if (_sceneLibrary.Exists(nameEntry.Text))
            {
                infoText.Text = "Scene with this name already exists.";
                return;
            }

            _screenManager.PopScreen();
            _screenManager.AddScreen(new SceneScreen(_appServices, new SceneData(nameEntry.Text)));
        };
        buttons.Add(startButton);
    }

    public override void Dispose()
    {
        _bgTexture?.Dispose();
        base.Dispose();
    }
}
